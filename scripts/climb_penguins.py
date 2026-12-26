#!/usr/bin/env python3
"""The gang of the snow road: three penguins (a round one, a tall one, a broad one) in four poses each, and the sign of their kind.

Small monsters are single pictures which the code moves (`Fx/RoadFoe.cs`), so all twelve have the same canvas, 512 x 480: the ground is at y = 475, the
body's middle at x = 256 (in the air also at y = 250), and one picture can take another's place. A figure is a list of points, one px of the picture
each, bent and turned here and written as SVG only then: the light comes from the upper right, whatever a penguin does.

    python scripts/climb_penguins.py                  all of it into src/assets/art
    python scripts/climb_penguins.py look <folder>    the same into <folder>, with a sheet of all of them (big) and a crowd as in the game
"""
import math
import random
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops

sys.path.insert(0, str(Path(__file__).resolve().parent))
from climb_svg import shoot  # noqa: E402

ART = Path(__file__).resolve().parents[1] / 'src/assets/art'
INK, OUT, LINE = '#1a1322', 13, 5.5             # the line round everything, how thick it is outside and inside
W, H, GROUND, MID, AIR = 512, 480, 475, 256, 250
CELL, OX, OY = 760, 380, 580                    # what a figure is drawn on before it is cut to its canvas
CREAM, CREAMS = '#dad4c1', '#a2a19e'
ORANGE, ORANGES, ORANGEL = '#cf8231', '#8f4e28', '#e6a552'
YELLOW, TOOTH, MOUTH = '#f2c53c', '#e9e0c8', '#35121f'
C = 1                                           # a third value: this point is a corner


def hexc(c): return [int(c[i:i + 2], 16) for i in (1, 3, 5)]
def mix(a, b, t): return '#' + ''.join(f'{round(x + (y - x) * t):02x}' for x, y in zip(hexc(a), hexc(b)))


def path(pts, closed=True):
    """A curve through the points."""
    n = len(pts)

    def way(i):
        if len(pts[i]) > 2 and pts[i][2] or not closed and i in (0, n - 1): return None
        a, b = pts[(i - 1) % n], pts[(i + 1) % n]
        return b[0] - a[0], b[1] - a[1]

    def arm(t, s, at, to, far):
        if t is None: return at[0] + (to[0] - at[0]) * .3, at[1] + (to[1] - at[1]) * .3
        m = math.hypot(*t) or 1
        return at[0] + s * t[0] / m * far * .36, at[1] + s * t[1] / m * far * .36
    d = f'M{pts[0][0]:.1f} {pts[0][1]:.1f}'
    for i in range(n if closed else n - 1):
        p, q = pts[i], pts[(i + 1) % n]
        far = math.hypot(q[0] - p[0], q[1] - p[1]) or 1
        a, b = arm(way(i), 1, p, q, far), arm(way((i + 1) % n), -1, q, p, far)
        d += f'C{a[0]:.1f} {a[1]:.1f} {b[0]:.1f} {b[1]:.1f} {q[0]:.1f} {q[1]:.1f}'
    return d + ('Z' if closed else '')


def turn(pts, deg, at=(0, 0), k=1, sx=1, sy=1):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(p[0] * k * sx * c - p[1] * k * sy * s + at[0], p[0] * k * sx * s + p[1] * k * sy * c + at[1]) + tuple(p[2:]) for p in pts]


class Pen:
    def __init__(self, name, k=1): self.out, self.n, self.name, self.k = [], 0, name, k
    def d(self, pts, closed=True): return path([(OX + (p[0] - OX) * self.k, OY + (p[1] - OY) * self.k) + tuple(p[2:]) for p in pts], closed)
    def add(self, t): self.out.append(t)

    def clip(self, d, rule='nonzero'):
        self.n += 1
        self.add(f'<clipPath id="{self.name}_{self.n}"><path d="{d}" clip-rule="{rule}"/></clipPath>')
        return f'{self.name}_{self.n}'

    def part(self, pts, base, shade, light=None, sh=16, li=6, line=LINE, over=(), cut=None):
        """One solid thing: its colour, a hard shadow at its lower left, a lit edge at its upper right. over: [(points, colour, its shadow)] painted on it."""
        d, all_ = self.d(pts), 'M-3000-3000H6000V6000H-3000Z'
        off = lambda k: self.d([(p[0] + k, p[1] - k * .8) + tuple(p[2:]) for p in pts])
        inside, dark = self.clip(d), self.clip(all_ + off(sh), 'evenodd')
        if cut: self.add(f'<g clip-path="url(#{cut})">')
        self.add(f'<g clip-path="url(#{inside})"><path d="{d}" fill="{base}"/>' + ''.join(f'<path d="{self.d(o)}" fill="{c}"/>' for o, c, _ in over)
                 + f'<g clip-path="url(#{dark})"><path d="{d}" fill="{shade}"/>' + ''.join(f'<path d="{self.d(o)}" fill="{c}"/>' for o, _, c in over) + '</g>'
                 + (f'<path d="{all_ + off(-li)}" fill-rule="evenodd" fill="{light}"/>' if light else '') + '</g>')
        if line: self.add(f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{line}" stroke-linejoin="round"/>')
        if cut: self.add('</g>')

    def flat(self, pts, col, line=0, cut=None):
        self.add(f'<path d="{self.d(pts)}" fill="{col}"' + (f' stroke="{INK}" stroke-width="{line}" stroke-linejoin="round"' if line else '') + (f' clip-path="url(#{cut})"' if cut else '') + '/>')

    def stroke(self, pts, col, w, cut=None):
        self.add(f'<path d="{self.d(pts, False)}" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"' + (f' clip-path="url(#{cut})"' if cut else '') + '/>')

    def rim(self, pieces):
        self.add(''.join(f'<path d="{self.d(p)}" fill="{INK}" stroke="{INK}" stroke-width="{OUT * 2}" stroke-linejoin="round"/>' for p in pieces))


# The three. Points, each figure `k` times as big, the ground's middle is (0, 0), y down. near / far: where the flippers grow, face: the root of the beak.
BUILDS = {
    'round': dict(col='#2c8b88', k=.972, fs=1.42, beak=(1, 1.04), arm=1.36, foot=1.36,
        body=[(-22, -330), (52, -318), (108, -264), (142, -178), (148, -96), (116, -32), (52, -8), (-20, -6), (-92, -18), (-138, -70), (-148, -148), (-132, -232), (-90, -300)],
        belly=[(-220, -160), (-120, -168), (-60, -150), (4, -176, C), (14, -138), (58, -132, C), (62, -88), (78, -40), (40, 30), (-220, 30)],
        face=(-40, -200), near=(112, -184), far=(-116, -178), hips=(-52, 56), tail=(116, -40)),
    'tall': dict(col='#3e72ae', k=.957, fs=1.22, beak=(1.24, .92), arm=1.42, foot=1.3,
        body=[(-28, -404), (28, -396), (66, -354), (72, -296), (72, -238), (96, -168), (104, -98), (82, -34), (30, -8), (-34, -10), (-80, -46), (-96, -118), (-86, -196), (-68, -256), (-76, -314), (-66, -372)],
        belly=[(-170, -212), (-76, -236), (-34, -218), (6, -244, C), (14, -200), (46, -184, C), (50, -130), (58, -66), (34, 20), (-170, 20)],
        face=(-24, -302), near=(68, -226), far=(-70, -222), hips=(-38, 40), tail=(84, -40), ticks=[[(-50, -60), (-42, -48), (-30, -48)]]),
    'broad': dict(col='#686a9e', k=.93, fs=1.3, beak=(1.08, 1.14), arm=1.56, foot=1.5,
        body=[(-52, -332), (14, -328), (58, -296), (112, -276), (170, -228), (188, -150), (164, -70), (104, -14), (40, -6), (-30, -6), (-98, -22), (-148, -84), (-166, -170), (-144, -246), (-118, -290), (-94, -320)],
        belly=[(-230, -112), (-150, -126), (-84, -106), (-30, -130, C), (-14, -100), (36, -116, C), (48, -78), (100, -80, C), (98, -36), (60, 20), (-230, 20)],
        face=(-52, -226), near=(150, -200), far=(-136, -190), hips=(-62, 66), tail=(134, -36)),
}

FLIP = [(-17, -8), (-28, 34), (-27, 82), (-10, 124), (3, 131), (12, 116), (17, 92, C), (6, 84, C), (22, 72, C), (27, 34), (17, -8)]
FLIP0 = [(-17, -8), (-28, 34), (-27, 82), (-10, 124), (3, 131), (15, 113), (25, 76), (27, 34), (17, -8)]
GRAB = [(-17, -8), (-27, 34), (-23, 80), (-24, 112), (-40, 128), (-34, 140), (-8, 138), (14, 118), (25, 76), (27, 34), (17, -8)]        # its end laid round something
STEP = [(17, -22), (-8, -24), (-34, -12), (-66, 0, C), (-48, 5, C), (-52, 13, C), (-26, 10, C), (-22, 15, C), (12, 12), (24, -2)]
SOLE = [(-13, -6), (-20, 18), (-44, 42, C), (-20, 46, C), (-3, 66, C), (13, 47, C), (40, 46, C), (20, 18), (13, -6)]

# Beaks, (0, 0) at the root: upper half, lower half, what is between them, teeth, tongue.
BEAKS = {
    'snarl': dict(up=[(20, 8, C), (12, -22), (-20, -30), (-64, -18), (-98, 12), (-96, 48, C), (-78, 24), (-42, 16), (-8, 20)], low=[(16, 30, C), (-20, 38), (-66, 42, C), (-46, 60), (-8, 58)],
        hole=[(16, 8), (-40, 8), (-82, 18), (-66, 44), (-20, 46), (14, 36)], teeth=[[(-72, 17, C), (-54, 13, C), (-63, 42, C)], [(-42, 12, C), (-24, 13, C), (-34, 39, C)], [(-14, 14, C), (2, 16, C), (-6, 38, C)]]),
    'under': dict(up=[(22, 4, C), (14, -24), (-20, -32), (-62, -20), (-92, 8), (-88, 34, C), (-72, 18), (-40, 10), (-8, 14)], low=[(20, 26, C), (-20, 32), (-62, 30), (-92, 26, C), (-80, 54), (-42, 68), (6, 62)],
        hole=[(18, 4), (-40, 6), (-80, 12), (-84, 32), (-30, 42), (16, 36)], teeth=[[(-84, 30, C), (-66, 32, C), (-76, 2, C)], [(-50, 34, C), (-34, 34, C), (-42, 12, C)], [(-14, 34, C), (2, 32, C), (-6, 14, C)]], front=True),
    'grin': dict(up=[(30, -10, C), (12, -30), (-22, -42), (-66, -40), (-102, -20), (-106, 16, C), (-86, -4), (-44, -8), (-4, 0)], low=[(36, -4, C), (18, 38), (-24, 46), (-72, 34, C), (-60, 62), (-22, 74), (26, 56), (46, 14)],
        hole=[(30, -8), (-20, -14), (-86, -10), (-82, 14), (-70, 40), (-30, 54), (16, 40)], teeth=[[(-80, -9, C), (-60, -12, C), (-71, 20, C)], [(-50, -12, C), (-32, -11, C), (-41, 15, C)], [(-20, -8, C), (-4, -6, C), (-12, 14, C)], [(-60, 42, C), (-44, 46, C), (-56, 20, C)]],
        tongue=[(10, 40), (-14, 20), (-40, 18), (-54, 32), (-42, 46), (-16, 52)]),
    'scream': dict(up=[(26, -8, C), (16, -38), (-18, -56), (-62, -64), (-104, -52), (-118, -20, C), (-94, -34), (-48, -32), (-8, -16)], low=[(30, 6, C), (18, 52), (-16, 80), (-62, 84, C), (-54, 108), (-14, 118), (30, 90), (46, 40)],
        hole=[(26, -10), (-20, -28), (-96, -36), (-84, 10), (-66, 58), (-58, 88), (-10, 90), (24, 54)], teeth=[[(-90, -34, C), (-70, -36, C), (-82, -2, C)], [(-56, -34, C), (-38, -31, C), (-48, -4, C)], [(-58, 82, C), (-42, 86, C), (-54, 56, C)]],
        tongue=[(4, 74), (-6, 34), (-36, 12), (-70, 20), (-92, 46), (-70, 54), (-48, 46), (-36, 66), (-20, 84)], out=True),
    'grit': dict(up=[(24, -2, C), (14, -30), (-20, -38), (-64, -28), (-100, 0), (-100, 36, C), (-84, 14), (-42, 4), (-6, 6)], low=[(28, 30, C), (-20, 42), (-72, 42, C), (-54, 66), (-6, 68)],
        hole=[(22, 0), (-40, 2), (-86, 14), (-76, 46), (-20, 48), (20, 38)], grit=True),
}
BEAKS['howl'] = {**BEAKS['scream'], 'tongue': [(4, 74), (-4, 36), (-34, 12), (-70, 12), (-102, 30), (-134, 20), (-152, 34), (-138, 56), (-100, 62), (-70, 46), (-46, 46), (-32, 66), (-18, 84)]}


def penguin(pen, build, size=1, rot=0, bend=0, squash=(1, 1), near=-20, far=25, nearflip=None, farflip=None, feet=None, sole=None, soles=1.0, arms=(1, 1), beak=None, eyes='angry', face=0, look=(0, 0), wind=0, lift=16, over=None, front=False, tick=True):
    """rot, bend: the whole body, in degrees; near, far: the flippers, 0 hangs down; feet: (x, y, degrees) on the ground, the left one first; sole: degrees of the feet in the air; over: another body (`body`, `belly`, ...) for this pose."""
    b = {**BUILDS[build], **(over or {})}
    col, tall, fs = b['col'], -min(p[1] for p in b['body']), b['fs']
    dark, light, brow = mix(col, '#17133a', .46), mix(col, '#d8efe6', .36), mix(col, '#120e20', .66)
    th = math.radians(bend)

    def place(x, y):
        """Where a point of the straight body is, and how far it is turned there."""
        t, x, far_ = -y / tall, x * squash[0], tall * squash[1]
        if abs(th) < .01: px, py, a = x, y * squash[1], 0
        else:
            a = th * t
            px, py = far_ / th * (1 - math.cos(a)) + x * math.cos(a), -far_ / th * math.sin(a) + x * math.sin(a)
        q = turn([(px, py)], rot)[0]
        return q[0] + OX, q[1] + OY - lift, math.degrees(a) + rot
    on = lambda pts: [place(p[0], p[1])[:2] + tuple(p[2:]) for p in pts]

    def limb(shape, root, deg, k=1, sx=1):
        x, y, a = place(*root)
        return turn(shape, a + deg, (x, y), k, sx)
    body, belly = on(b['body']), on(b['belly'])
    wing_n = limb(nearflip or (FLIP0 if build == 'tall' else FLIP), b['near'], near, b['arm'] * arms[0])
    wing_f = limb([(-p[0],) + tuple(p[1:]) for p in (farflip or FLIP0)], b['far'], far, b['arm'] * arms[1])
    tx, ty = b['tail']
    tail = on(b.get('tailpts') or [(tx - 34, ty - 30), (tx + 14, ty - 12), (tx + 46, ty + 12, C), (tx + 22, ty + 12, C), (tx + 30, ty + 26, C), (tx - 6, ty + 22), (tx - 44, ty + 16)])
    legs = []
    if feet:
        for hip, (x, y, d) in zip(b['hips'], feet):
            hx, hy, _ = place(hip, -24)
            x, y = x + OX, y + OY
            legs.append(([(hx - 18, hy), (hx + 18, hy), (x + 15, y - 20), (x - 15, y - 20)], turn(STEP, d, (x, y - 15 * b['foot'] / 1.36), b['foot'])))
    if sole:
        for hip, d in zip(b['hips'], sole): legs.append((None, limb(SOLE, hip if isinstance(hip, tuple) else (hip, -12), d, b['foot'] * soles)))

    # the crest
    top, crest = b['body'][0], []

    def spike(dx, dy, d, long, wide, torn=False):
        x, y, a = place(top[0] + dx, top[1] + dy)
        shape = [(-wide, 12), (-wide * .8, -long * .45), (long * .2, -long, C), (wide * .9, -long * .4), (wide, 12)]
        if torn: shape = [(-wide, 12), (-wide * .8, -long * .5), (-wide * .2, -long * .82, C), (wide * .1, -long * .55, C), (wide * .9, -long * .74, C), (wide, -long * .3), (wide, 12)]
        crest.append(turn(shape, a + d + wind, (x, y)))
    for s in {'broad': ((-22, 18, -16, 58, 15), (8, 12, 8, 88, 17), (42, 22, 34, 96, 17), (72, 48, 58, 74, 15)), 'tall': ((26, 14, 30, 58, 13), (48, 30, 58, 62, 13, True)), 'round': ((14, 10, 4, 64, 16, True), (46, 16, 46, 68, 14))}[build]: spike(*s)

    # the face, in its own frame
    X, Y, a = place(b['face'][0] + look[0], b['face'][1] + look[1])
    F = lambda pts, at=(0, 0), d=0, sx=1, sy=1: turn(turn(pts, d, at, 1, sx, sy), a + face, (X, Y), fs)
    k = BEAKS[beak or ('under' if build == 'broad' else 'snarl')]
    B = lambda pts: F(pts, (-2, 4), 0, .88 * b['beak'][0], .88 * b['beak'][1])
    kinds = eyes if isinstance(eyes, tuple) else (eyes, eyes)
    BROW = {'shut': [(-34, -22, C), (-26, -40), (8, -44), (38, -30, C), (30, -14), (0, -24)], 'wide': [(-38, -50, C), (-20, -60), (14, -48), (44, -14, C), (28, -20), (4, -34), (-22, -40)]}
    browed = lambda kind: BROW.get(kind, [(-37, 13, C), (-29, -9), (4, -27), (40, -46, C), (34, -20), (2, -1)])
    NEAR, FAR = ((38, -38), 0, 1.26), ((-50, -44), 0, -.9)
    pen.rim([body, tail, F(browed(kinds[1]), *NEAR), *crest, wing_f, wing_n, B(k['up']), B(k['low']), B(k['hole'])] + ([B(k['tongue'])] if k.get('out') else []) + [q for l in legs for q in l if q])

    def leg(l):
        if l[0]: pen.part(l[0], ORANGES, ORANGES, line=LINE)
        pen.part(l[1], ORANGE, ORANGES, ORANGEL, 9, 5)
    pen.part(tail, dark, dark)
    for i, c in enumerate(crest): pen.part(c, *(('#b08a45', '#77562f', '#d3b06a') if build == 'broad' and i in (1, 2) else (mix(col, INK, .3), brow, col)), 6, 4)
    if not front: [leg(l) for l in legs]
    pen.part(wing_f, mix(col, dark, .5), mix(dark, INK, .3), None, 12)
    marks = [(on(o), c, s) for o, c, s in b.get('marks', [])]
    if build == 'tall' and 'marks' not in b: marks = [(on([(20, -262), (50, -300), (60, -262), (40, -218), (6, -206, C)]), '#c79a4c', '#7f6240')]
    pen.part(body, col, dark, light, 22, 8, over=[(belly, CREAM, CREAMS)] + marks)
    if front: [leg(l) for l in legs]
    inside = pen.clip(pen.d(body))

    # eyes: narrow, yellow, a thin upright pupil, cut off by the brow; frightened: open wide, the brow the other way
    def eye(at, sx, kind):
        cut = inside if sx < 0 else None
        if kind == 'shut':
            pen.stroke(F([(-26, -14), (4, 4, C), (-24, 18)], at, 0, -sx), INK, 9, cut)
        elif kind == 'wide':
            e = F([(-24, 0), (-14, -28), (8, -32), (28, -8, C), (20, 18), (0, 26), (-18, 18)], at, 0, sx)
            pen.flat(e, YELLOW, LINE + 1, cut)
            pen.flat(F([(-1, -17), (4, -2), (-1, 13), (-6, -2)], at, 0, sx), INK, 1, cut)
        else:
            low = {'angry': 1, 'strain': .72}[kind]
            e = F([(-26, 8, C), (27, -18, C), (29, 5), (14, 21 * low), (-9, 22 * low)], at, 0, sx)
            pen.flat(e, YELLOW, LINE + 1, cut)
            seen = pen.clip(pen.d(e))
            if cut: pen.add(f'<g clip-path="url(#{cut})">')
            pen.flat(F([(-1, -16), (5, 2), (0, 21 * low), (-6, 2)], at, 0, sx), INK, 1.5, seen)
            if cut: pen.add('</g>')
        pen.flat(F(browed(kind), at, 0, sx), brow, 0, cut)
    eye(FAR[0], FAR[2], kinds[0]); eye(NEAR[0], NEAR[2], kinds[1])
    pale = mix(col, '#ecd2c4', .62)
    if build == 'round':        # a scar over the eye
        pen.stroke(F([(60, -74), (50, -46), (52, -10), (42, 16)]), pale, 7); pen.stroke(F([(38, -4), (60, 3)]), pale, 6)
    if build == 'broad':        # a sewn one across the belly
        z = lambda *p: on([(b['sewn'][0] + x * .74, b['sewn'][1] + y * .7) for x, y in p] if 'sewn' in b else [(-24 + x, -92 + y) for x, y in p])
        pen.stroke(z((0, 0), (32, 18), (60, 52)), '#776f84', 6, inside)
        for t in ((4, 18, 20, -6), (26, 34, 44, 12), (40, 56, 64, 36)): pen.stroke(z(t[:2], t[2:]), '#776f84', 5, inside)
    if tick:
        for p in b.get('ticks', [[(b['near'][0] - 62, b['near'][1] + 6), (b['near'][0] - 52, b['near'][1] + 16), (b['near'][0] - 40, b['near'][1] + 14)]]): pen.stroke(on(p), dark if build != 'tall' else CREAMS, 5)

    # the beak
    pen.flat(B(k['hole']), TOOTH if k.get('grit') else MOUTH, LINE)
    if k.get('grit'):
        for x in (-66, -48, -30, -12, 6): pen.stroke(B([(x, 2), (x + 2, 46)]), INK, 3.5)
    if 'tongue' in k and not k.get('out'): pen.part(B(k['tongue']), '#a54749', '#77303b', None, 6, 0, 0)
    if not k.get('front'):
        for t in k.get('teeth', []): pen.flat(B(t), TOOTH, 2)
    pen.part(B(k['low']), mix(ORANGE, ORANGES, .42), ORANGES, None, 9)
    if k.get('front'):
        for t in k['teeth']: pen.flat(B(t), TOOTH, 3)
    if k.get('out'): pen.part(B(k['tongue']), '#b04f50', '#7d333e', '#cd7470', 7, 4, 4)
    pen.part(B(k['up']), ORANGE, ORANGES, ORANGEL, 11, 6)
    hole = {'grin': (-24, -28), 'scream': (-22, -42), 'howl': (-22, -42), 'grit': (-22, -22)}.get(beak, (-22, -16))
    pen.stroke(B([hole, (hole[0] - 13, hole[1] + 2)]), INK, 5)
    if build == 'tall':         # a plaster across the beak
        x, y = hole[0] - 26, hole[1] + 3
        st = [(x - 12, y - 14, C), (x + 5, y - 18, C), (x + 15, y + 22, C), (x - 3, y + 26, C)]
        up = pen.clip(pen.d(B(k['up'])))
        pen.flat(B(st), '#c9ac8c', 4, up); pen.stroke(B([(x - 1, y + 1), (x + 4, y + 6)]), '#8f7259', 5)

    # the near flipper grows out of the body: no line across its shoulder
    pen.part(wing_n, col, dark, light, 14, 6, 0)
    x, y, _ = place(*b['near'])
    r = 27 * b['arm']
    pen.flat([(x - r, y), (x, y - r), (x + r, y), (x, y + r)], col, 0, pen.clip(pen.d(wing_n)))
    pen.stroke(wing_n[:-1], INK, LINE)
    return [(OX + (p[0] - OX) * pen.k, OY + (p[1] - OY) * pen.k) for p in body]


SLIDE = {
    'round': dict(body=[(-142, -206), (-84, -222), (-20, -204), (50, -204), (118, -170), (162, -112), (164, -54), (112, -14), (24, -4), (-72, -4), (-136, -18), (-178, -70), (-182, -146)],
        belly=[(-260, -60), (-130, -60), (-50, -64), (-4, -88, C), (14, -60), (64, -74, C), (84, -46), (134, -52, C), (190, -20), (190, 40), (-260, 40)], face=(-78, -112), near=(34, -150), far=(-60, -160), hips=[(146, -128), (158, -72)], tailpts=[(140, -150), (190, -148, C), (178, -132, C), (196, -120, C), (160, -100), (130, -110)], ticks=[]),
    'tall': dict(body=[(-154, -190), (-100, -206), (-50, -184), (0, -158), (80, -150), (150, -116), (186, -66), (166, -22), (90, -4), (-10, -4), (-100, -8), (-162, -34), (-190, -88), (-186, -146)],
        belly=[(-260, -44), (-150, -40), (-70, -46), (-20, -72, C), (0, -46), (60, -58, C), (90, -36), (190, -24), (190, 40), (-260, 40)], face=(-92, -106), near=(6, -118), far=(-40, -140), hips=[(162, -98), (174, -50)], tailpts=[(150, -124), (206, -128, C), (194, -112, C), (208, -98, C), (170, -84), (140, -96)],
        marks=[([(-48, -150), (-20, -130), (-24, -90), (-60, -60, C), (-50, -100)], '#c79a4c', '#7f6240')], ticks=[]),
    'broad': dict(body=[(-138, -234), (-78, -250), (-24, -226), (50, -230), (124, -190), (166, -122), (164, -54), (112, -12), (24, -4), (-76, -4), (-140, -20), (-176, -78), (-178, -160)],
        belly=[(-260, -40), (-120, -42), (-60, -66, C), (-34, -42), (20, -76, C), (44, -48), (104, -68, C), (120, -36), (190, -20), (190, 40), (-260, 40)], face=(-76, -124), near=(44, -170), far=(-50, -180), hips=[(148, -134), (160, -74)], tailpts=[(142, -156), (194, -152, C), (180, -136, C), (198, -122, C), (160, -104), (130, -116)], sewn=(14, -62), ticks=[]),
}
POSES = {
    'round': dict(rot=-9, bend=-5, near=-44, far=34, arms=(.95, 1), feet=((-74, 0, 0), (78, -10, -20))),
    'round_slide': dict(over=SLIDE['round'], wind=12, near=-112, far=-148, sole=(-104, -84), beak='grin', lift=0, soles=.86),
    'round_fly': dict(size=.96, over=dict(hips=((-104, -44), (108, -56))), squash=(1.03, .92), rot=-8, near=-128, far=82, arms=(.9, .76), sole=(52, -78), beak='scream', eyes='wide', look=(6, 0)),
    'round_hold': dict(size=.97, lift=44, rot=26, bend=10, near=-54, far=58, arms=(.9, .74), farflip=GRAB, feet=((-96, -4, 20), (0, 0, 4)), beak='grit', eyes='strain', face=-22, wind=-100),
    'round_sign': dict(rot=-6, bend=-4, near=-14, far=12, arms=(.92, .8), feet=((-62, 0, 0), (66, 0, 0)), over=dict(fs=1.66, face=(-36, -190)), tick=False),
    'tall': dict(rot=-8, bend=-12, near=-38, far=44, feet=((-58, 0, 0), (60, -10, -22))),
    'tall_slide': dict(over=SLIDE['tall'], wind=12, near=-106, far=-150, sole=(-104, -84), beak='grin', lift=0, soles=.86),
    'tall_fly': dict(size=.85, over=dict(hips=((-62, -34), (62, -22)), ticks=[]), rot=-75, bend=88, near=-98, far=96, arms=(1, .94), sole=(88, -34), beak='scream', eyes='shut', soles=1.08),
    'tall_hold': dict(size=.95, lift=40, rot=26, bend=16, near=-92, far=58, arms=(.84, .72), farflip=GRAB, feet=((-84, -4, 20), (0, 0, 4)), beak='grit', eyes='strain', face=-32, wind=-100),
    'broad': dict(rot=-6, bend=-5, near=-20, far=22, feet=((-90, 0, 0), (92, -10, -20))),
    'broad_slide': dict(over=SLIDE['broad'], wind=2, near=-116, far=-150, sole=(-104, -84), beak='grin', lift=0, soles=.86),
    'broad_fly': dict(size=.92, over=dict(hips=((-84, -66), (92, -62)), belly=[(-230, -142), (-150, -156), (-84, -136), (-30, -156, C), (-14, -126), (36, -142, C), (56, -104), (110, -104, C), (118, -36), (60, 20), (-230, 20)], sewn=(-30, -130)), front=True, squash=(1.02, .88), rot=10, near=-150, far=140, arms=(.86, .8), sole=(34, -40), soles=1.12, beak='howl', eyes='wide'),
    'broad_hold': dict(size=.95, lift=44, rot=22, bend=10, near=-42, far=50, arms=(.86, .7), farflip=GRAB, feet=((-98, -4, 20), (16, 0, 4)), beak='grit', eyes='strain', face=-20, wind=-90),
}
KEYS = {'round': '', 'tall': '_b', 'broad': '_c'}


def key(pose):
    build, _, what = pose.partition('_')
    return 'mini_cut_penguin' + KEYS[build] + ('_' + what if what else '')


def shot(poses, tmp):
    """Up to four of them in one go: {pose: picture on its canvas}."""
    svg, mids = '', {}
    for i, n in enumerate(poses):
        pen = Pen(n, BUILDS[n.partition('_')[0]]['k'] * POSES[n].get('size', 1))
        b = penguin(pen, n.partition('_')[0], **POSES[n])
        xs, ys = [p[0] for p in b], [p[1] for p in b]
        mids[n] = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        svg += f'<svg x="{i * CELL}" y="0" width="{CELL}" height="{CELL}">{"".join(pen.out)}</svg>'
    f = tmp / f'_{poses[0]}.png'
    shoot(f'<svg xmlns="http://www.w3.org/2000/svg" width="{CELL * len(poses)}" height="{CELL}">{svg}</svg>', f, CELL * len(poses), CELL, 2, True)
    im, out = Image.open(f).convert('RGBA'), {}
    for i, n in enumerate(poses):
        c = im.crop((i * CELL * 2, 0, (i + 1) * CELL * 2, CELL * 2))
        box = c.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
        x = round((mids[n][0] - MID) * 2)
        y = round((mids[n][1] - AIR) * 2) if n.endswith('_fly') else box[3] - GROUND * 2
        if box[0] < x + 4 or box[1] < y + 4 or box[2] > x + W * 2 - 4 or box[3] > y + H * 2 - 4: print('CUT OFF', n, [round(v / 2) for v in (box[0] - x, box[1] - y, box[2] - x, box[3] - y)])
        c = c.crop((x, y, x + W * 2, y + H * 2)).resize((W, H), Image.LANCZOS)
        out[n] = c
        b = c.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
        print(f'{n:12} left {b[0]:3} top {b[1]:3} right {b[2]:3} foot {b[3]:3}   tall {b[3] - b[1]}')
    im.close(); f.unlink()
    return out


def sign(im):
    """400 x 400, one of them so big that its face is still to be read at 32 px."""
    im = im.crop(im.getbbox())
    k = min(396 / im.width, 396 / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    out = Image.new('RGBA', (400, 400))
    out.alpha_composite(im, ((400 - im.width) // 2, (400 - im.height) // 2))
    return out


def save(im, f):
    """What is seen through keeps the ink's colour, or a bright edge shows when it is drawn smaller."""
    a = im.getchannel('A')
    ground = Image.new('RGB', im.size, INK)
    ground.paste(im.convert('RGB'), mask=a.point(lambda v: 255 if v else 0))
    ground.putalpha(a)
    ground.save(f, lossless=True, exact=True, method=6)


SKINS = [(1, 1, 1), (.82, .94, 1.02), (1.1, .93, .84), (.84, .82, .9), (1.03, 1.08, .88)]        # RoadFoe.Skins


def tinted(im, s):
    r, g, b, a = im.split()
    return Image.merge('RGBA', (*[c.point(lambda v, f=f: min(255, round(v * f))) for c, f in zip((r, g, b), s)], a))


def looks(ims, mark, to):
    big = Image.new('RGB', (4 * 470 + 20, 3 * 440 + 90), '#3c4560')
    for i, (n, im) in enumerate(ims.items()):
        im = im.resize((round(W * .9), round(H * .9)), Image.LANCZOS)
        big.paste(im, (10 + i % 4 * 470, 5 + i // 4 * 440), im)
    for j, s in enumerate((32, 48, 80)):
        m = mark.resize((s, s), Image.LANCZOS); big.paste(m, (20 + j * 90, 1325), m)
    for j, (n, im) in enumerate(ims.items()):
        m = im.resize((87, 82), Image.LANCZOS); big.paste(m, (320 + j * 125, 1325), m)
    big.save(to / 'sheet.png'); mark.save(to / 'sign.png')
    for n, im in ims.items(): im.save(to / f'{n}.png')
    rnd = random.Random(3)
    w = Image.new('RGB', (1920, 760), '#3c4560')

    def put(im, x, y, deg=0, s=1.0, skin=(1, 1, 1), foot=True):
        im = tinted(im, skin)
        im = im.rotate(deg, Image.BICUBIC, True) if deg else im
        k = 92 * .96 / H * s
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        w.paste(im, (round(x - im.width / 2), round(y - (im.height if foot else im.height / 2))), im)
    names, who = list(KEYS), 0
    row = [(900 + 74 * (i % 11) + rnd.uniform(-24, 24), 560 + 30 * (i // 11) + rnd.uniform(-10, 10)) for i in range(33)]
    for i, (x, y) in enumerate(sorted(row, key=lambda p: p[1])):
        b, r = names[who * 7 % 3], rnd.random(); who += 1
        pose = b if r < .62 else b + '_slide' if r < .84 else b + '_hold'
        put(ims[pose], x, y, rnd.uniform(-10, 10) if pose == b else 0, .92 + .16 * rnd.randrange(7) / 6, SKINS[rnd.randrange(5)])
    for i in range(22): put(ims[names[i % 3] + '_fly'], 560 + 125 * (i % 11) + rnd.uniform(-30, 30), 110 + 190 * (i // 11) + rnd.uniform(-60, 60), rnd.uniform(0, 360), .92 + .16 * rnd.randrange(7) / 6, SKINS[rnd.randrange(5)], False)
    mate = Image.open(ART / 'mini_cut_tadpole@2x.webp').convert('RGBA').resize((135, 88), Image.LANCZOS)
    w.paste(mate, (330, 540), mate)
    game = to / 'hero.png'       # a hero as the game shows him, cut out of a picture of it
    if game.exists(): h = Image.open(game).convert('RGB'); w.paste(h, (60, 628 - h.height))
    w.save(to / 'crowd.png')
    air = Image.new('RGB', (1840, 700), '#3c4560')
    for j, n in enumerate(names):
        for i in range(8):
            m = ims[n + '_fly'].rotate(i * 45, Image.BICUBIC).resize((256, 240), Image.LANCZOS)
            air.paste(m, (i * 226, j * 232), m)
    air.save(to / 'air.png'); w.resize((960, 380), Image.LANCZOS).save(to / 'crowd_half.png')


def main():
    look = len(sys.argv) > 2 and sys.argv[1] == 'look'
    to = Path(sys.argv[2]) if look else ART
    to.mkdir(parents=True, exist_ok=True)
    poses = sorted(POSES, key=lambda n: n.endswith('_sign'))
    with ThreadPoolExecutor(4) as ex: got = list(ex.map(lambda g: shot(g, to), [poses[i:i + 4] for i in range(0, 13, 4)]))
    ims = {n: im for g in got for n, im in g.items()}
    mark = sign(ims.pop('round_sign'))
    if look: looks(ims, mark, to)
    else:
        for n, im in ims.items(): save(im, ART / f'{key(n)}@2x.webp')
        save(mark, ART / 'ui_foe_12@2x.webp')


if __name__ == '__main__': main()
