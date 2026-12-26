#!/usr/bin/env python3
"""The map on the roadmap page (docs/roadmap/index.html): the game's own old map (climb_cards.py, `map_table`) drawn on up to the release.
What is built stands there in ink and colour, what is still to come only in pencil: the colour ends behind the last fight that is built.

  python scripts/roadmap_map.py 11               eleven fights are built (their faces: FACES)
  python scripts/roadmap_map.py 15 page demo     fifteen are, and the Steam page and the demo are out

Eight lands of the same width, one for each word under the map: wood, fen, mountain, page, place, demo, festival, release.
The page shows them in pairs, map_1.jpg to map_4.jpg, side by side or under each other: nothing that matters stands on a border."""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
import climb_cards as C  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / 'src' / 'assets' / 'art'
OUT = ROOT / 'docs' / 'roadmap' / 'pics'
LANDS = ['wood', 'fen', 'mountain', 'page', 'place', 'demo', 'festival', 'release']
FACES = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 13]       # ui_foe_<number>, the face the game itself shows for fight 1, 2, 3 ... (RoadStop.Face + 1; new fights at the end)
W, H, N = 340, 400, len(LANDS)
TOP, LOW = 32, 372                                # what is kept of the height
FOOT = LOW - 9                                    # nothing that grows stands lower, or the picture's edge cuts it
SEP, SEPL, SEPT = C.SEP, C.SEPL, C.SEPT
PAPER, WATER, RIPPLE = '#e2d2aa', '#a9bba9', '#6d8a80'
PENCIL = '#836a43'
poly, curve, band = C.poly, C.curve, C.band


class Map:
    """The pen, and in which of the two ways it draws just now."""

    def __init__(self, inked):
        self.p, self.r, self.inked, self.ink, self.todo = C.Pen(W * N, H), random.Random(23), inked, True, []

    def at(self, land): self.ink = LANDS[land] in self.inked

    def later(self, y, f):
        ink = self.ink
        def g():
            self.ink = ink
            f()
        self.todo.append((y, g))

    # ------------------------------------------------ the pen's two ways
    def line(self, d, w=1.2, c=SEP, dash=None):
        if not self.ink: c, w = PENCIL, min(w, 1.5) * .9
        self.p.raw(f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w:.2f}"' + (f' stroke-dasharray="{dash}"' if dash else '') + '/>')

    def solid(self, d, mid, dark, w=1.4, s=4, c=SEP, light=None):
        if self.ink: self.p.solid(d, mid, dark, light, w, s, line=c)
        else: self.p.path(d, PAPER, min(w, 1.4), PENCIL)

    def flat(self, d, c, w=0, line=SEP):
        if self.ink: self.p.path(d, c, w, line)
        elif w: self.p.path(d, PAPER, min(w, 1.4), PENCIL)

    # ------------------------------------------------ what stands on the map
    def ridge(self, x, y, w, h, snow=False):
        r = self.r
        a, b = r.uniform(-.16, .04), r.uniform(-.06, .1)
        k = [r.uniform(.8, 1.15) for _ in range(9)]
        def f():
            X, Y = x + w * a, y - h
            left = [(x - w, y), (x - w * .72, y - h * .24 * k[0]), (x - w * .5, y - h * .5 * k[1]), (x - w * .3, y - h * .66 * k[2]), (X, Y)]
            right = [(X, Y), (x + w * .16, y - h * .78 * k[3]), (x + w * .34, y - h * .5 * k[4]), (x + w * .62, y - h * .3 * k[5]), (x + w, y)]
            spine = [(X, Y), (x + w * (b - .1), y - h * .72), (x + w * (b + .06), y - h * .5), (x + w * (b - .06), y - h * .26), (x + w * (b + .08), y)]
            self.flat(poly(left + right[1:]), '#f4ead0' if snow else PAPER, 1.2)
            if self.ink: self.p.path(poly(left + spine[1:]), '#b9b39c' if snow else '#c3ac7a')
            if snow and self.ink:
                # below the snow the rock shows
                self.p.path(poly([(x - w, y), (x - w * .72, y - h * .24 * k[0]), (x - w * .55, y - h * .3), (x - w * .4, y - h * .2), (x - w * .22, y - h * .34), (x - w * .06, y - h * .18), (x + w * .1, y - h * .3), (x + w * .26, y - h * .16), (x + w * .4, y - h * .3), (x + w * .6, y - h * .2), (x + w, y)]), '#c0a877')
            self.line(poly(left + right[1:], False), 1.8)
            self.line(poly(spine[:4], False), 1.2)
            for i in range(9 if self.ink else 4):
                t = (i + .7) / (10 if self.ink else 5)
                sx, sy = x - w * t + (X - x) * (1 - t), y - h * (1 - t) * .93
                self.line(f'M{sx + 2:.1f} {sy + 4:.1f}L{sx + w * .10:.1f} {min(y - 1, sy + h * (.34 - .16 * t)):.1f}', 1, SEPL)
            for t in (.3, .55): self.line(f'M{x + w * t:.1f} {y - h * (.62 - t * .7):.1f}l{w * .08:.1f} {h * .16:.1f}', 1, SEPL)
        self.later(y, f)

    def fir(self, x, y, s, snow=False):
        r = self.r
        q = [r.uniform(.85, 1.15) for _ in range(6)]
        dark = r.random() < .4
        def f():
            self.line(f'M{x - s * .5:.1f} {y + 1:.1f}h{s * .62:.1f}M{x - s * .36:.1f} {y + 3.6:.1f}h{s * .3:.1f}', 1, SEPL)
            self.line(f'M{x:.1f} {y:.1f}v{-s * .3:.1f}', 2.2, SEPT)
            t = [(0, 1.08), (.13 * q[0], .74), (.07, .76), (.22 * q[1], .46), (.12, .48), (.30 * q[2], .15), (.06, .2), (-.05, .14), (-.28 * q[3], .17), (-.14, .47), (-.23 * q[4], .45), (-.08, .75), (-.14 * q[5], .73)]
            m, dk = ('#7f8c62', '#66734f') if dark else ('#94a074', '#7a875e')
            if snow: m, dk = ('#8f9f8a', '#70806f')
            self.solid(poly([(x + a * s, y - b * s) for a, b in t]), m, dk, 1.2, s * .12, SEPT)
            if snow and self.ink:
                for a, b, w in ((0, 1.02, .1), (-.02, .7, .19), (0, .42, .26)):
                    self.p.path(f'M{x + (a - w) * s:.1f} {y - (b - .13) * s:.1f}Q{x + a * s:.1f} {y - (b - .06) * s:.1f} {x + (a + w) * s:.1f} {y - (b - .13) * s:.1f}L{x + a * s:.1f} {y - (b + .02) * s:.1f}Z', '#f4ead0')
        self.later(y, f)

    def oak(self, x, y, s):
        n = 9
        lump = [self.r.uniform(.86, 1.16) for _ in range(n)]
        def f():
            self.line(f'M{x - s * .6:.1f} {y + 1:.1f}h{s * .8:.1f}M{x - s * .4:.1f} {y + 3.6:.1f}h{s * .4:.1f}', 1, SEPL)
            self.line(f'M{x - 2:.1f} {y:.1f}L{x - 1:.1f} {y - s * .34:.1f}L{x - s * .2:.1f} {y - s * .56:.1f}M{x + 1.5:.1f} {y:.1f}V{y - s * .3:.1f}L{x + s * .18:.1f} {y - s * .54:.1f}', 2.2, SEPT)
            ring = [(x + s * .56 * lump[i] * math.cos(2 * math.pi * i / n + .3), y - s * .68 + s * .34 * lump[i] * math.sin(2 * math.pi * i / n + .3)) for i in range(n)]
            d = f'M{ring[0][0]:.1f} {ring[0][1]:.1f}'
            for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
                R = math.dist((ax, ay), (bx, by)) * .56
                d += f'A{R:.1f} {R:.1f} 0 0 1 {bx:.1f} {by:.1f}'
            self.solid(d + 'Z', '#a3a878', '#848c60', 1.2, s * .15, SEPT)
        self.later(y, f)

    def reed(self, x, y, s):
        r = self.r
        k = [(r.uniform(-.36, .36), r.uniform(.55, 1.1), r.random() < .34) for _ in range(r.randint(3, 6))]
        def f():
            for a, b, head in k:
                X, Y = x + a * s * 1.3, y - b * s
                self.line(f'M{x + a * s * .5:.1f} {y:.1f}Q{x + a * s * .6:.1f} {y - b * s * .6:.1f} {X:.1f} {Y:.1f}', 1.3, '#737a52')
                if head: self.line(f'M{X:.1f} {Y:.1f}l{a * 2:.1f} -5', 3, '#77583c')
            self.line(f'M{x - s * .7:.1f} {y + 1.5:.1f}h{s * 1.1:.1f}M{x - s * .3:.1f} {y + 4.5:.1f}h{s * .8:.1f}', 1, SEPL)
        self.later(y, f)

    def pool(self, x, y, w):
        def f():
            h = w * .27
            self.flat(f'M{x - w} {y}Q{x - w * .8} {y - h * 1.2} {x - w * .1} {y - h}Q{x + w * .7} {y - h * 1.2} {x + w} {y - h * .1}Q{x + w * .8} {y + h * 1.1} {x + w * .1} {y + h * .9}Q{x - w * .7} {y + h * 1.2} {x - w} {y}Z', WATER, 1.5)
            self.line(f'M{x - w * .6} {y - h * .2}h{w * .5}M{x - w * .3} {y + h * .35}h{w * .8}M{x + w * .2} {y - h * .45}h{w * .4}', 1.1, RIPPLE)
        self.later(y - 24, f)

    def coin(self, x, y, R=24, face=None, big=False, here=False, pole=50, name=''):
        """A place on the road, with the face of whoever stands there, or the fight's number as long as no face is drawn."""
        def f():
            if not self.ink:
                self.p.raw(f'<circle cx="{x}" cy="{y}" r="{R}" fill="{PAPER}" stroke="{PENCIL}" stroke-width="1.5" stroke-dasharray="4 4"/>')
                return
            if here:
                # the red flag: this far it is built
                self.p.raw(f'<path d="M{x + 3} {y - R}V{y - R - pole}" stroke="{SEP}" stroke-width="3.2" fill="none"/>')
                self.p.solid(f'M{x + 4} {y - R - pole}q12 -6 24 0t24 0l-7 11l7 11q-12 6 -24 0t-24 0Z', '#c23a30', '#8f2620', None, 1.8, 3, line=SEP)
            if big or here:
                self.p.oval(x, y, R + 5, R + 5, '#8f4a38' if not here else '#a8332c', 1.5, SEP)
            self.p.oval(x, y, R, R, '#d2bd8c', 1.8, SEP)
            self.p.oval(x, y, R - 3.4, R - 3.4, '#ecdfba', 1, SEPL)
            if not face and name: self.p.raw(f'<text x="{x}" y="{y + R * .36:.1f}" text-anchor="middle" font-family="Georgia, serif" font-weight="700" font-size="{R}" fill="{SEPT}">{name}</text>')
            if face:
                s = R * 1.86
                self.p.raw(f'<image href="{face.as_uri()}" x="{x - s / 2:.1f}" y="{y - s / 2:.1f}" width="{s:.1f}" height="{s:.1f}"/>')
        self.later(9000, f)

    # ------------------------------------------------ houses, tents, ships
    def town(self, x, y, z=1.0):
        def f():
            p = self.p
            p.raw(f'<g transform="translate({x} {y}) scale({z}) translate(-66 -398)">')
            def house(x, y, w, h, c):
                self.solid(f'M{x} {y}V{y - h}L{x + w * .5} {y - h - w * .7}L{x + w} {y - h}V{y}Z', '#e6d7b0', '#bda67a', 1.4, w * .22)
                self.line(f'M{x - 2.5} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2.5} {y - h + 2}', 5)
                self.line(f'M{x - 2} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2} {y - h + 2}', 2.4, c)
                self.flat(f'M{x + w * .38} {y - h * .35}v{-h * .4}h{w * .24}v{h * .4}Z', SEP)
            self.line('M20 394h100M34 398h80M50 402h40', 1.1, SEPL)
            self.solid('M62 372V292H82V372Z', '#dccba2', '#a8926a', 1.4, 6)
            self.solid('M58 292V284H63V288H69V284H75V288H81V284H86V292Z', '#dccba2', '#a8926a', 1.4, 2)
            self.solid('M61 284L72 256L83 284Z', '#7d6457', '#5a463f', 1.4, 5)
            self.flat('M69 304h5v9h-5ZM69 328h5v9h-5Z', SEP)
            house(32, 380, 24, 26, '#94604a'); house(90, 380, 24, 24, '#94604a'); house(50, 388, 27, 22, '#8a6a48')
            self.solid('M22 394V376H29V381H36V376H43V381H50V394ZM82 394V381H89V376H96V381H103V376H110V394Z', '#cdbc95', '#94805c', 1.4, 3)
            p.raw('</g>')
        self.later(y, f)

    def tree(self, x, y, s):
        """The great tree of the town, small."""
        def f():
            self.line(f'M{x - s * .62:.1f} {y + 2:.1f}h{s * 1.2:.1f}M{x - s * .4:.1f} {y + 5:.1f}h{s * .7:.1f}', 1.1, SEPL)
            self.solid(f'M{x - s * .2:.1f} {y:.1f}Q{x - s * .06:.1f} {y - s * .2:.1f} {x - s * .1:.1f} {y - s * .5:.1f}L{x + s * .1:.1f} {y - s * .5:.1f}Q{x + s * .07:.1f} {y - s * .2:.1f} {x + s * .22:.1f} {y:.1f}Z', '#a07650', '#74543a', 1.4, 3)
            n, d = 13, ''
            ring = [(x + s * .78 * math.cos(2 * math.pi * i / n), y - s * .72 + s * .36 * math.sin(2 * math.pi * i / n) * (1 if math.sin(2 * math.pi * i / n) < 0 else .55)) for i in range(n)]
            for i, ((ax, ay), (bx, by)) in enumerate(zip(ring, ring[1:] + ring[:1])):
                R = math.dist((ax, ay), (bx, by)) * .56
                d += (f'M{ax:.1f} {ay:.1f}' if not i else '') + f'A{R:.1f} {R:.1f} 0 0 1 {bx:.1f} {by:.1f}'
            self.solid(d + 'Z', '#7f9a5c', '#5e7748', 1.6, s * .12, SEPT, '#a3b878')
            for a, b in ((-.4, .86), (-.05, .98), (.32, .84), (.08, .74), (-.24, .7), (.5, .7)):
                if self.ink: self.p.oval(x + a * s, y - b * s, 2.6, 2.6, '#f2dcd2', 1, '#8c4a4a')
        self.later(y, f)

    def tent(self, x, y, w, h, c, d):
        def f():
            self.line(f'M{x - w * .7:.1f} {y + 2:.1f}h{w * 1.4:.1f}', 1, SEPL)
            self.solid(f'M{x - w * .5} {y}L{x - w * .38} {y - h * .56}L{x} {y - h}L{x + w * .38} {y - h * .56}L{x + w * .5} {y}Z', c, d, 1.6, w * .1)
            # stripes from the top, a scalloped hem, the way in
            for a in (-.2, .2): self.line(f'M{x} {y - h}L{x + a * w * .9:.1f} {y - h * .56:.1f}L{x + a * w * 1.24:.1f} {y}', 1.2)
            q = w * .76 / 6
            self.flat(f'M{x - w * .38:.1f} {y - h * .56:.1f}' + ''.join(f'q{q / 2:.1f} {h * .12:.1f} {q:.1f} 0' for _ in range(6)) + 'Z', '#ecdfba', 1.2)
            self.flat(f'M{x - w * .1:.1f} {y}Q{x:.1f} {y - h * .5:.1f} {x + w * .1:.1f} {y}Z', SEP, 1.2)
            self.line(f'M{x} {y - h}v{-h * .24:.1f}', 1.6)
            self.solid(f'M{x} {y - h * 1.24:.1f}l{w * .22:.1f} {h * .06:.1f}l{-w * .22:.1f} {h * .07:.1f}Z', '#a8332c', '#7c2420', 1.2, 1)
        self.later(y, f)

    def stall(self, x, y, s):
        """The shop: a table under a striped cloth, a big sign with a picture on it."""
        def f():
            w, h = s * 1.5, s * .8
            self.line(f'M{x - w * .7:.1f} {y + 2:.1f}h{w * 1.4:.1f}M{x - w * .4:.1f} {y + 6:.1f}h{w * .7:.1f}', 1, SEPL)
            for a in (-.46, .46): self.line(f'M{x + w * a:.1f} {y}V{y - h:.1f}', 3, SEPT)
            self.solid(f'M{x - w * .5:.1f} {y}V{y - h * .42:.1f}H{x + w * .5:.1f}V{y}Z', '#a07650', '#74543a', 1.5, 3)
            self.line(f'M{x - w * .5:.1f} {y - h * .2:.1f}H{x + w * .5:.1f}', 1)
            n = 7
            q = w * 1.12 / n
            X = x - w * .56
            for i in range(n):
                self.solid(f'M{X + i * q + q * .12:.1f} {y - h * 1.28:.1f}H{X + (i + 1) * q - q * .12 + (q * .24 if i < n - 1 else 0):.1f}L{X + (i + 1) * q:.1f} {y - h * .92:.1f}q{-q / 2:.1f} {q * .5:.1f} {-q:.1f} 0Z', '#a8332c' if i % 2 == 0 else '#ecdfba', '#7c2420' if i % 2 == 0 else '#c9b68a', 1.4, 2)
            # what lies on it
            for a in (-.3, 0, .3): self.solid(f'M{x + w * a - 7:.1f} {y - h * .42:.1f}v-9h14v9Z', '#d9b377', '#a8794a', 1.2, 2)
            # the sign over it
            Y = y - h * 1.28
            self.line(f'M{x - s * .3:.1f} {Y:.1f}v-9M{x + s * .3:.1f} {Y:.1f}v-9', 2)
            self.solid(f'M{x - s * .5:.1f} {Y - 9:.1f}v{-s * .52:.1f}h{s:.1f}v{s * .52:.1f}Z', '#cdbc95', '#94805c', 1.6, 3)
            if not self.ink: self.line(f'M{x - s * .3:.1f} {Y - 15:.1f}l{s * .2:.1f} {-s * .24:.1f}l{s * .14:.1f} {s * .14:.1f}l{s * .12:.1f} {-s * .1:.1f}l{s * .16:.1f} {s * .2:.1f}Z', 1.1)
        self.later(y, f)

    def flags(self, x0, y0, x1, y1, n=9):
        def f():
            dip = 14
            q = lambda t: (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + dip * 4 * t * (1 - t))
            self.line(poly([q(i / 20) for i in range(21)], False), 1.2)
            for i in range(n):
                a, b = q((i + .25) / n), q((i + .75) / n)
                self.solid(f'M{a[0]:.1f} {a[1]:.1f}L{b[0]:.1f} {b[1]:.1f}L{(a[0] + b[0]) / 2:.1f} {(a[1] + b[1]) / 2 + 9:.1f}Z', ('#a8332c', '#d9b377', '#5f7f9a')[i % 3], ('#7c2420', '#a8794a', '#44607a')[i % 3], 1, 1)
        self.later(y0 - 200, f)

    def cloud(self, x, y, w, over=0):
        """Over a place nobody has seen yet."""
        k = [self.r.uniform(.9, 1.12) for _ in range(5)]
        def f():
            h = w * .3
            pts = [(-.5, 0, .17), (-.36, -.5, .22), (-.08, -1.0, .27), (.22, -.62, .22), (.42, -.24, .16), (.5, 0, 0)]
            d = f'M{x + pts[0][0] * w:.1f} {y:.1f}'
            for (a, b, q), (c, e, _), j in zip(pts, pts[1:], k):
                R = math.hypot((c - a) * w, (e - b) * h) * .56 * j
                d += f'A{R:.1f} {R:.1f} 0 0 1 {x + c * w:.1f} {y + e * h:.1f}'
            self.p.path(d + 'Z', PAPER, 1.5, PENCIL)
            self.p.raw(f'<path d="M{x - w * .3:.1f} {y - h * .28:.1f}q{w * .1:.1f} {-h * .3:.1f} {w * .2:.1f} 0M{x + w * .06:.1f} {y - h * .4:.1f}q{w * .08:.1f} {-h * .26:.1f} {w * .16:.1f} 0" fill="none" stroke="{PENCIL}" stroke-width="1.2"/>')
        self.later(y + over, f)

    def gate(self, x, y, s):
        """The demo: a gate that stands open for everybody."""
        def f():
            self.line(f'M{x - s * 1.25:.1f} {y + 2:.1f}h{s * 2.5:.1f}M{x - s * .7:.1f} {y + 6:.1f}h{s * 1.3:.1f}', 1, SEPL)
            # the wall between the towers and the way through
            self.solid(f'M{x - s * .62:.1f} {y}V{y - s * 1.02:.1f}H{x + s * .62:.1f}V{y}Z', '#dccba2', '#a8926a', 1.5, 4)
            q = s * 1.24 / 7
            self.solid(f'M{x - s * .62:.1f} {y - s * 1.02:.1f}' + ''.join(f'v{-s * .13:.1f}h{q:.1f}v{s * .13:.1f}' + (f'h{q:.1f}' if i < 3 else '') for i in range(4)) + 'Z', '#dccba2', '#a8926a', 1.4, 2)
            self.flat(f'M{x - s * .34:.1f} {y}V{y - s * .46:.1f}A{s * .34:.1f} {s * .34:.1f} 0 0 1 {x + s * .34:.1f} {y - s * .46:.1f}V{y}Z', '#f0e4c2', 1.6)
            for a in (-1, 1):
                self.solid(f'M{x + a * s * .34:.1f} {y}V{y - s * .46:.1f}Q{x + a * s * .33:.1f} {y - s * .64:.1f} {x + a * s * .24:.1f} {y - s * .7:.1f}L{x + a * s * .16:.1f} {y - s * .5:.1f}V{y + s * .1:.1f}Z', '#a07650', '#74543a', 1.4, 2)
                self.line(f'M{x + a * s * .25:.1f} {y - s * .56:.1f}V{y + s * .04:.1f}', 1)
                X = x + a * s * .82
                self.solid(f'M{X - s * .25:.1f} {y}V{y - s * 1.2:.1f}H{X + s * .25:.1f}V{y}Z', '#dccba2', '#a8926a', 1.6, 5)
                self.solid(f'M{X - s * .32:.1f} {y - s * 1.2:.1f}L{X:.1f} {y - s * 1.74:.1f}L{X + s * .32:.1f} {y - s * 1.2:.1f}Z', '#7d6457', '#5a463f', 1.6, 5)
                self.flat(f'M{X - s * .06:.1f} {y - s * .9:.1f}h{s * .12:.1f}v{s * .2:.1f}h{-s * .12:.1f}Z', SEP, 1)
                self.line(f'M{X:.1f} {y - s * 1.74:.1f}v{-s * .3:.1f}', 1.6)
                self.solid(f'M{X:.1f} {y - s * 2.04:.1f}l{s * .3:.1f} {s * .07:.1f}l{-s * .3:.1f} {s * .09:.1f}Z', '#a8332c', '#7c2420', 1.2, 1)
        self.later(y, f)

    def pole(self, x, y, h):
        self.later(y, lambda: (self.line(f'M{x} {y}V{y - h}', 2.2, SEPT), self.line(f'M{x - 7} {y + 2}h14', 1, SEPL)))

    def ship(self, x, y, s):
        def f():
            p = self.p
            p.raw(f'<g transform="translate({x} {y}) rotate(-3) scale({s})">')
            self.line('M-8 -4V-96M24 -2V-74', 2.4, SEPT)
            for a, b, w, h in ((-8, -92, 30, 34), (-8, -54, 40, 36), (24, -70, 24, 26), (24, -40, 30, 28)):
                self.solid(f'M{a - w * .5} {b}Q{a} {b + 5} {a + w * .5} {b}Q{a + w * .84} {b + h * .5} {a + w * .56} {b + h}Q{a} {b + h * .8} {a - w * .56} {b + h}Q{a - w * .26} {b + h * .5} {a - w * .5} {b}Z', '#ecdfba', '#c3ac7a', 1.5, 4)
            self.solid('M-46 -8Q-40 16 -26 18H36Q52 12 58 -14L44 -8Q10 0 -30 -6Z', '#a07650', '#74543a', 1.8, 4)
            self.line('M-40 2Q8 10 52 -4', 1.1)
            self.line('M56 -13L78 -24', 2)
            self.solid('M-8 -96l20 4l-20 6Z', '#a8332c', '#7c2420', 1.2, 1)
            self.solid('M24 -74l15 3l-15 5Z', '#a8332c', '#7c2420', 1.2, 1)
            self.line('M-58 20q8 -6 16 0t16 0M20 22q8 -6 16 0t16 0t16 0M-30 26q8 -5 16 0t16 0', 1.3, RIPPLE)
            p.raw('</g>')
        self.later(y, f)

    def light_house(self, x, y, h):
        def f():
            self.line(f'M{x - 20} {y + 3}h42', 1, SEPL)
            self.solid(f'M{x - 11} {y}L{x - 7} {y - h}H{x + 7}L{x + 11} {y}Z', '#e6d7b0', '#bda67a', 1.6, 5)
            for a, b in ((.2, .4), (.6, .8)):
                l, m = 11 - 4 * a, 11 - 4 * b
                self.solid(f'M{x - l:.1f} {y - h * a:.1f}L{x - m:.1f} {y - h * b:.1f}H{x + m:.1f}L{x + l:.1f} {y - h * a:.1f}Z', '#a8332c', '#7c2420', 1.3, 4)
            self.solid(f'M{x - 10} {y - h}h20v-4h-20ZM{x - 6} {y - h - 4}v-11h12v11Z', '#ecdfba', '#d9b377', 1.4, 2)
            self.solid(f'M{x - 9} {y - h - 15}L{x} {y - h - 25}L{x + 9} {y - h - 15}Z', '#7d6457', '#5a463f', 1.4, 2)
        self.later(y, f)

    def house(self, x, y, w, h, c='#94604a'):
        def f():
            self.line(f'M{x - 4} {y + 2}h{w + 8}', 1, SEPL)
            self.solid(f'M{x} {y}V{y - h}L{x + w * .5} {y - h - w * .7}L{x + w} {y - h}V{y}Z', '#e6d7b0', '#bda67a', 1.4, w * .22)
            self.line(f'M{x - 2.5} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2.5} {y - h + 2}', 4.4)
            if self.ink: self.line(f'M{x - 2} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2} {y - h + 2}', 2.2, c)
            self.flat(f'M{x + w * .38} {y}v{-h * .5}h{w * .24}v{h * .5}Z', SEP, 1)
        self.later(y, f)


def foe(k): return ART / f'ui_foe_{k}@2x.webp'


def draw(built, inked):
    """`built` fights stand in ink with their faces, and so do the `inked` lands."""
    m = Map(inked)
    p, r = m.p, m.r
    p.raw(f'<rect width="{W * N}" height="{H}" fill="{PAPER}"/>')
    X = lambda land, x=0: land * W + x
    # ---- the land's washes, only where it is in ink
    def wash(land, pts, c):
        if LANDS[land] in inked: p.path(poly(curve([(X(land, x), y) for x, y in pts], 12)), c)
    wash(0, [(-60, 170), (60, 128), (180, 122), (300, 128), (346, 170), (344, 260), (346, 350), (344, 460), (-60, 460)], '#cbbf8c')
    wash(2, [(-14, 200), (60, 130), (230, 118), (336, 160), (338, 290), (318, 460), (-20, 460), (-8, 300)], '#d8d3c0')
    wash(1, [(4, 160), (120, 132), (250, 138), (338, 170), (344, 270), (336, 380), (344, 460), (4, 460), (2, 300)], '#c9c19a')
    # ---- the river between the wood and the fen
    river = curve([(X(1, 14), -20), (X(1, 2), 60), (X(1, 16), 130), (X(1, -4), 200), (X(1, 14), 262), (X(1, 6), 330), (X(1, 18), 430)], 12)
    wide = lambda t: 6 + 6 * t
    p.path(poly(band(river, lambda t: wide(t) + 1.6)), SEP); p.path(poly(band(river, wide)), WATER)
    for i in range(6, len(river) - 4, 9):
        x, y = river[i]
        p.path(f'M{x - 4:.1f} {y - 5:.1f}q3 5 0 10M{x + 4:.1f} {y + 2:.1f}q3 5 0 9', 'none', 1.1, RIPPLE)
    # ---- the sea at the end
    m.at(7)
    shore = curve([(X(7, 176), 420), (X(7, 168), 372), (X(7, 188), 332), (X(7, 176), 296), (X(7, 206), 262), (X(7, 250), 236), (X(7, 262), 196), (X(7, 300), 160), (X(7, 360), 140)], 12)
    if m.ink: p.path(poly(shore + [(W * N + 20, 140), (W * N + 20, 440)]), WATER)
    m.line(poly(shore, False), 2.2)
    for k in range(3):
        pts = [(x + 7 + 7 * k, y + 5 + 6 * k) for x, y in shore][k * 5:]
        for i in range(0, len(pts) - 10, 17 + 6 * k): m.line(poly(pts[i:i + 11 - 2 * k], False), 1.1, RIPPLE)
    # ---- the road through all of it, with its places
    stops = [(X(0, 44), 268), (X(0, 112), 318), (X(0, 170), 246), (X(0, 232), 322), (X(0, 292), 250),
             (X(1, 60), 318), (X(1, 118), 244), (X(1, 176), 322), (X(1, 234), 246), (X(1, 296), 316),
             (X(2, 62), 300), (X(2, 124), 330), (X(2, 180), 282), (X(2, 236), 327), (X(2, 292), 262),
             (X(3, 170), 322),
             (X(4, 48), 320), (X(4, 110), 262), (X(4, 172), 326), (X(4, 234), 264), (X(4, 296), 318),
             (X(5, 170), 330), (X(6, 170), 330), (X(7, 151), 322)]
    lands = [int(x // W) for x, _ in stops]
    fights = [i for i, l in enumerate(lands) if LANDS[l] in ('wood', 'fen', 'mountain', 'place')]
    done = [i for i, l in enumerate(lands) if (fights.index(i) < built if i in fights else LANDS[l] in inked)]
    here = next((i for i in range(len(stops)) if i not in done), len(stops)) - 1      # right before the first place still in pencil
    way = [(-10, 296)] + stops
    road, runs = [(-20, 300), (10, 292)], []
    for i, ((ax, ay), (bx, by)) in enumerate(zip(way, way[1:])):
        k = min(34, abs(bx - ax) * .42)
        seg = [((1 - t) ** 3 * ax + 3 * t * (1 - t) ** 2 * (ax + k) + 3 * t * t * (1 - t) * (bx - k) + t ** 3 * bx,
                (1 - t) ** 3 * ay + 3 * t * (1 - t) ** 2 * ay + 3 * t * t * (1 - t) * by + t ** 3 * by) for t in (j / 24 for j in range(25))]
        runs.append((i, seg)); road += seg
    for i, seg in runs:
        if i in done: p.path(poly(seg, False), 'none', 9, SEPL); p.path(poly(seg, False), 'none', 6.6, '#f0e4c2')
    for i, seg in runs:
        if i in done: p.raw(f'<path d="{poly(seg, False)}" fill="none" stroke="{SEPL}" stroke-width="1.3" stroke-dasharray="6 7"/>')
        else: p.raw(f'<path d="{poly(seg, False)}" fill="none" stroke="{PENCIL}" stroke-width="2.4" stroke-linecap="round" stroke-dasharray="1 9"/>')
    def free(x, y, m_=0):
        if any(math.hypot(x - a, y - b) < 37 + m_ for a, b in stops): return False
        if any(math.hypot(x - a, y - b) < 13 + m_ for a, b in road): return False
        return not any(math.hypot(x - a, y - b) < 19 + m_ for a, b in river[::3])
    # ---- the mountains behind, the great ones in the third land
    def ridges(land, rows, snow=False):
        m.at(land)
        for x, y, w, h in rows: m.ridge(X(land, x), y, w, h, snow)
    ridges(0, ((34, 118, 44, 34), (96, 104, 50, 50), (160, 114, 48, 42), (222, 100, 54, 54), (286, 112, 46, 40)))
    ridges(1, ((60, 116, 42, 26), (118, 106, 48, 36), (182, 114, 42, 28), (300, 112, 46, 40)))
    ridges(2, ((52, 176, 62, 92), (288, 170, 64, 98), (120, 190, 74, 138), (222, 196, 80, 160), (170, 214, 66, 92)), True)
    ridges(3, ((44, 118, 46, 40), (104, 108, 44, 34), (296, 112, 46, 34)))
    ridges(4, ((60, 170, 54, 74), (152, 176, 66, 100), (250, 168, 60, 84)))
    ridges(5, ((40, 112, 42, 28), (300, 108, 44, 32)))
    ridges(6, ((40, 114, 42, 30), (304, 110, 42, 32)))
    ridges(7, ((48, 114, 46, 36), (106, 106, 44, 30)))
    # ---- the town with the great tree where the road begins; pools in the fen; clouds over what nobody has seen yet
    m.at(0)
    m.town(56, 214, .92); m.tree(134, 212, 46)
    m.at(1)
    POOLS = ((70, 178, 24), (252, 184, 28), (118, 350, 24))
    for x, y, w in POOLS: m.pool(X(1, x), y, w)
    m.at(4)
    if not m.ink:
        for x, y, w in ((70, 142, 118), (176, 126, 128), (276, 146, 112), (116, 188, 142), (232, 192, 136)): m.cloud(X(4, x), y, w, 300)
    # ---- trees and reeds where there is room
    spots = []
    r.seed(41)                                    # the same trees at the same places, whichever lands are in ink
    def room(x, y, near, m_=0):
        if not all(free(x, y - q, m_) for q in (0, 8, 16, 24)): return False
        return not any(math.hypot(x - a, (y - b) * 1.6) < near for a, b in spots)
    m.at(0)
    for _ in range(3600):
        x, y = r.uniform(16, 326), r.uniform(130, FOOT)
        if 2 < x < 186 and 126 < y < 232: continue
        if room(x, y, 19 if (x + y * 1.3) % 170 < 92 else 36):
            spots.append((x, y)); (m.fir if r.random() < .8 else m.oak)(x, y, r.uniform(21, 29))
    m.at(1)
    for _ in range(1500):
        x, y = X(1, r.uniform(26, 330)), r.uniform(140, FOOT)
        if any(abs(x - X(1, a)) < w + 9 and -w * .4 - 3 < y - b < w * .4 + 26 for a, b, w in POOLS): continue
        if room(x, y, 31): spots.append((x, y)); m.reed(x, y, r.uniform(13, 19))
    m.at(2)
    for _ in range(1500):
        x, y = X(2, r.uniform(14, 330)), r.uniform(224, FOOT)
        if room(x, y, 26 if y > 350 else 34): spots.append((x, y)); m.fir(x, y, r.uniform(20, 28), True)
    for land in (3, 4, 5, 6, 7):
        m.at(land)
        for _ in range(500):
            x, y = X(land, r.uniform(16, 324)), r.uniform(140, FOOT)
            if land == 7 and x > X(7, 148): continue
            if land == 4 and y < 236: continue
            if land in (3, 5, 6) and math.hypot(x - X(land, 170), (y - 226) * 1.1) < 150 and y < 330: continue
            if land == 7 and 28 < x - X(7) and y < 276: continue
            if room(x, y, 46, 3): spots.append((x, y)); (m.fir if r.random() < .5 else m.oak)(x, y, r.uniform(20, 27))
    # ---- the store, the open gate, the festival, the harbour
    m.at(3)
    m.stall(X(3, 170), 270, 76)
    m.at(5)
    m.gate(X(5, 170), 276, 74)
    m.at(6)
    m.pole(X(6, 58), 266, 116); m.pole(X(6, 170), 218, 96); m.pole(X(6, 284), 266, 116)
    m.flags(X(6, 58), 152, X(6, 170), 126, 8); m.flags(X(6, 170), 126, X(6, 284), 152, 8)
    m.tent(X(6, 112), 266, 82, 70, '#c98a5a', '#94604a'); m.tent(X(6, 228), 266, 82, 70, '#7f9ab0', '#5f7a92'); m.tent(X(6, 170), 288, 92, 82, '#d9b377', '#a8794a')
    m.at(7)
    m.light_house(X(7, 214), 214, 78)
    m.house(X(7, 44), 262, 32, 28); m.house(X(7, 84), 248, 36, 32); m.house(X(7, 128), 264, 30, 26)
    m.ship(X(7, 262), 324, .84)
    # ---- the places on the road
    for i, (x, y) in enumerate(stops):
        m.ink = i in done
        k = fights.index(i) if i in fights else len(FACES)
        face = foe(FACES[k]) if k < len(FACES) and foe(FACES[k]).exists() else None
        big = i in fights and (fights.index(i) + 1) % 5 == 0
        R = 28 if big or i == here else 24
        # the flag flies over the next place, or that one hides half of it
        nx, ny = (stops + [(9999, 0)])[i + 1]
        m.coin(x, y, R, face, big, i == here, max(50, y - R - ny + 56) if nx - x < 80 else 50, fights.index(i) + 1 if i in fights else '')
    for _, f in sorted(m.todo, key=lambda q: q[0]): f()
    return p.svg()


def paint(built, land, size):
    """Where the paint lies: up to a brush's edge behind the last fight that is built (behind the whole land once all of it is), and not down to the picture's
    edge. Twice as big as the map; the second mask is the foot alone."""
    r, w, h = random.Random(7), W * N, H
    end = (land + 1) * W - 8 if built % 5 == 0 else land * W + (62, 124, 180, 236)[built % 5 - 1] + 62
    side, foot = Image.new('L', (w * 4, h * 4), 0), Image.new('L', (w * 4, h * 4), 0)
    d, f = ImageDraw.Draw(side), ImageDraw.Draw(foot)
    a, b = r.uniform(0, 6), r.uniform(0, 6)
    rim = lambda y: end + 9 * math.sin(y / 31 + a) + 5 * math.sin(y / 11 + b)
    ys = [y + r.uniform(-1.5, 1.5) for y in range(-6, h + 8, 5)]
    d.polygon([(-9, -9)] + [((rim(y) + r.uniform(-2.5, 2.5)) * 4, y * 4) for y in ys] + [(-9, h * 4 + 9)], fill=255)
    for _ in range(84):
        # dry hairs of the brush: some run on over the paper, some leave a gap
        y, long, thick, on = r.uniform(0, h), r.uniform(8, 44), r.uniform(.8, 3), r.random() < .6
        x = rim(y)
        far = x + long if on else x - long * .7
        d.polygon([((x - 6 if on else x + 6) * 4, (y - thick) * 4), (far * 4, (y + r.uniform(-1, 1)) * 4), ((x - 6 if on else x + 6) * 4, (y + thick) * 4)], fill=255 if on else 0)
    low = lambda x: LOW - 5 + 1.6 * math.sin(x / 37 + b) + 1.1 * math.sin(x / 13 + a)
    f.polygon([(-9, -9)] + [(x * 4, (low(x) + r.uniform(-.8, .8)) * 4) for x in range(-8, w + 12, 6)] + [(w * 4 + 9, -9)], fill=255)
    for _ in range(120):
        x, long, on = r.uniform(0, w), r.uniform(14, 70), r.random() < .5
        y = low(x) + (r.uniform(.6, 2.4) if on else -r.uniform(.4, 1.8))
        f.polygon([(x * 4, y * 4), ((x + long * .5) * 4, (y - .7) * 4), ((x + long) * 4, y * 4), ((x + long * .5) * 4, (y + .7) * 4)], fill=255 if on else 0)
    return side.resize(size, Image.LANCZOS), foot.resize(size, Image.LANCZOS)


def picture(built, out):
    """The whole map, twice as big: drawn once with the last land in ink and once without, and put together along the brush's edge."""
    land = LANDS.index(('wood', 'fen', 'mountain', 'place')[(built - 1) // 5])
    inked = {name for i, name in enumerate(('wood', 'fen', 'mountain')) if built > i * 5} | ({'place'} if built > 15 else set()) | set(out)
    ink, pencil = (C.shoot(draw(built, s), W * N, H, 2).convert('RGB') for s in (inked, inked - {LANDS[land]}))
    side, foot = paint(built, land, ink.size)
    im = Image.composite(ink, pencil, side)
    return Image.composite(im, Image.new('RGB', im.size, PAPER), foot).crop((0, TOP * 2, W * N * 2, LOW * 2))


if __name__ == '__main__':
    args = sys.argv[1:] or [str(len(FACES))]
    if args[0] not in map(str, range(1, 21)) or set(args[1:]) - {'page', 'demo', 'festival', 'release'}:
        sys.exit('First how many fights are built (1 to 20), then what is out: page demo festival release')
    im = picture(int(args[0]), args[1:])
    OUT.mkdir(parents=True, exist_ok=True)
    for f in [*ART.glob('ui_foe_*@2x.webp'), *ART.glob('ui_face_*@2x.webp')]:
        Image.open(f).convert('RGBA').resize((128, 128), Image.LANCZOS).save(OUT / (f.name[3:-8] + '.webp'), quality=90, method=6)
    for n in range(1, int(args[0]) + 1):
        if n > len(FACES) or not foe(FACES[n - 1]).exists(): print(f'fight {n} has no face yet, the map shows its number (FACES)')
    for i in range(N // 2):
        f = OUT / f'map_{i + 1}.jpg'
        im.crop((i * W * 4, 0, (i + 1) * W * 4, im.height)).save(f, quality=88, optimize=True, progressive=True)
        print(f.name, f.stat().st_size // 1024, 'KB')
