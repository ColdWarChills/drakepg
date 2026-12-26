#!/usr/bin/env python3
"""The mammoth with a cold, the big one of the snowy mountain (2026-12-26), drawn with curves and taken apart for the game: every piece whole, also
where another lies over it, on a sheet of its own (PaperMonster.CutRigs.cs puts them together, climb_foes.py does the same for the others).

  python climb_mammoth.py                 mon_cut_mammoth@2x, mon_cut_mammoth_parts@2x, ui_foe_13@2x and its entry in foes.json
  python climb_mammoth.py look <folder>   what is in those files, put together as the game does it: standing, walking, breathing in, bursting ...
  python climb_mammoth.py try <folder>    both, but all files into that folder

It is drawn as it is seen on the road, looking to the left with the light from the upper right, 1290 of its own units high with the ground at
y = 1900; the files are turned round at the end, as for all big monsters. Its trunk is not in the sheet: the game draws it as one living ribbon.
What stands in for it here (`ribbon`) is only for looking, and for the whole picture."""
import json
import math
import random
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_foes import ART, BOOK, HIGH, LINE, PAD, bled, carded, packed  # noqa: E402
from climb_svg import shoot  # noqa: E402

TALL = 350                          # stage px on the road
W, H, G = 2900, 2050, 1900          # the table and the ground on it
INK = '#1a1322'
WOOL, SHADE, LIGHT, DEEP, LIT = '#6f4735', '#4a3130', '#93624a', '#37262b', '#c98f61'
MANE, MANE_L = '#38252a', '#5c4040'
SKIN = ('#b07a64', '#8f6050', '#66403d', '#4a2d31')        # light, base, shade, crease: the trunk's too
SORE = ('#e07a5e', '#c4473f', '#8c2f38')
TUSK, TUSK_S, TUSK_L = '#e3d2ab', '#b59a72', '#f5ebd0'
SNOW, SNOW_S = '#d9e4ee', '#9fb4cc'
MUST, MUST_S, SLATE = '#bf943e', '#87652f', '#56658a'

HEAD, BIG = (842, 1112), 1.10       # between the eyes; the head's own points are counted from here, and all of it is so much bigger
ROOT = (-48, 122)                   # the trunk's root, on the head
NECK = (98, 140)                    # the pin the head turns about and is mirrored about, on the head


# --- Lines ---

def curve(pts, closed=False, n=14):
    """A smooth line through the points (centripetal Catmull-Rom); a point given with a third value 1 stays a corner."""
    P = [np.array(p[:2], float) for p in pts]
    C = [len(p) > 2 and p[2] for p in pts]
    N = len(P)
    out = []
    for i in range(N if closed else N - 1):
        b, c = P[i], P[(i + 1) % N]
        a = P[i - 1] if (closed or i > 0) and not C[i] else b - (c - b) * .5
        d = P[(i + 2) % N] if (closed or i + 2 < N) and not C[(i + 1) % N] else c + (c - b) * .5
        t0 = 0
        t1, t2, t3 = np.cumsum([max(np.linalg.norm(v), 1e-3) ** .5 for v in (b - a, c - b, d - c)])
        t = np.linspace(t1, t2, n, endpoint=False)[:, None]
        A1 = (t1 - t) / (t1 - t0) * a + (t - t0) / (t1 - t0) * b
        A2 = (t2 - t) / (t2 - t1) * b + (t - t1) / (t2 - t1) * c
        A3 = (t3 - t) / (t3 - t2) * c + (t - t2) / (t3 - t2) * d
        B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2
        B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3
        out.append((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2)
    if not closed:
        out.append(P[-1][None])
    return np.vstack(out)


def ring(*pts):
    return curve(pts, closed=True)


def far_along(line):
    return np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]


def even(line, n):
    s = far_along(line)
    q = np.linspace(0, s[-1], n)
    return np.c_[np.interp(q, s, line[:, 0]), np.interp(q, s, line[:, 1])]


def normals(line):
    t = np.gradient(line, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9
    return np.c_[t[:, 1], -t[:, 0]]


def unit(v):
    return np.array(v, float) / max(1e-9, np.hypot(*v))


def turned(P, deg=0, at=(0, 0), to=None, flip=False):
    P = np.array([p[:2] for p in P], float)
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    q = (P - at) * (-1 if flip else 1, 1)
    return np.c_[q[:, 0] * c - q[:, 1] * s, q[:, 0] * s + q[:, 1] * c] + (at if to is None else to)


def oval(x, y, rx, ry, a0=0, a1=360, n=48):
    t = np.radians(np.linspace(a0, a1, n, endpoint=a1 - a0 < 360))
    return np.c_[x + rx * np.cos(t), y + ry * np.sin(t)]


class Tube:
    """A bent thing with a changing width: `wide` = [(where 0..1, full width), ...]."""
    def __init__(s, pts, wide, n=140, end=0):
        s.c = even(curve(pts, n=30), n)
        s.n = normals(s.c)
        k = curve([(a * 1000, b) for a, b in wide], n=20)
        s.w = np.interp(np.linspace(0, 1000, n), k[:, 0], k[:, 1]) / 2
        s.a, s.b = s.c + s.n * s.w[:, None], s.c - s.n * s.w[:, None]
        t = unit(s.c[-1] - s.c[-2])
        cap = [s.c[-1] + (s.n[-1] * math.cos(f) + t * math.sin(f) * end) * s.w[-1] for f in np.linspace(0, math.pi, 16)[1:-1]] if end else []
        s.poly = np.vstack([s.a] + ([np.array(cap)] if end else []) + [s.b[::-1]])

    def at(s, u, v):
        i = min(len(s.c) - 1, max(0, u * (len(s.c) - 1)))
        j = int(i)
        k, f = min(j + 1, len(s.c) - 1), i - j
        q = lambda A: A[j] * (1 - f) + A[k] * f
        return q(s.c) + q(s.n) * q(s.w[:, None]) * v

    def ring(s, u, v0=-1, v1=1, bow=.03):
        return np.array([s.at(u + bow * (1 - v * v), v) for v in np.linspace(v0, v1, 14)])


def locks(line, sizes, long, way, seed=1, root=30, sway=.25, lean=1):
    """Wool in clumps along a line from left to right: each hangs down `way` (a direction, or one for each end) and ends in a bent point, no two the
    same. `lean`: to which side the points are bent."""
    r = random.Random(seed)
    L = line if isinstance(line, np.ndarray) else curve(line, n=30)
    s = far_along(L)
    ways = [unit(w) for w in (way if isinstance(way[0], (tuple, list, np.ndarray)) else (way, way))]
    at = lambda x: np.array([np.interp(x, s, L[:, 0]), np.interp(x, s, L[:, 1])])
    tot, q, out = sum(sizes), 0, [L[0]]
    for k in sizes:
        a, b = at(q / tot * s[-1]), at((q + k) / tot * s[-1])
        f = (q + k / 2) / tot
        q += k
        d = unit(ways[0] * (1 - f) + ways[1] * f)
        w = b - a
        ln = long * (.40 + .60 * k) * r.uniform(.85, 1.15)
        tip = a + w * (.5 + lean * (.14 + sway * r.uniform(-.8, 1))) + d * ln
        one, two = a + d * ln * .60 - w * .10, b + d * ln * .30 - w * .16
        if lean < 0:
            one, two = a + d * ln * .30 + w * .16, b + d * ln * .60 + w * .10
        for c0, c1, c2 in ((a, one, tip), (tip, two, b)):
            for t in np.linspace(0, 1, 12)[1:]:
                out.append((1 - t) ** 2 * c0 + 2 * t * (1 - t) * c1 + t * t * c2)
    return np.vstack([out, (L - (ways[0] + ways[1]) / 2 * root)[::-1]])


def drift(top, lobes, deep, way=(0, 1)):
    """Snow that lies on something: `top` is its upper line, from left to right; below it hangs over in round lumps, never in points.
    `lobes`: (how wide, how deep) one after the other; where a deep one meets a flat one it has slid."""
    L = curve(top, n=30)
    s = far_along(L)
    at = lambda x: np.array([np.interp(x, s, L[:, 0]), np.interp(x, s, L[:, 1])])
    tot, q, low, d, was = sum(w for w, _ in lobes), 0, [(*L[0], 1)], unit(way), None
    for w, h in lobes:
        a, b = at(q / tot * s[-1]), at((q + w) / tot * s[-1])
        q += w
        h *= deep
        if was is not None:
            low.append((*(a + d * min(h, was) * .74), 1))
        low += [tuple(a + (b - a) * .16 + d * h * .92), tuple(a + (b - a) * .55 + d * h * 1.03), tuple(a + (b - a) * .90 + d * h * .84)]
        was = h
    low.append((*L[-1], 1))
    return np.vstack([curve(low), L[::-1]])


# --- The table ---

def d(P):
    s = ''
    for p in P if isinstance(P, list) else [P]:
        x, y = p[:, 0], p[:, 1]
        if (x * np.roll(y, -1) - y * np.roll(x, -1)).sum() < 0:
            p = p[::-1]
        s += 'M' + 'L'.join(f'{u:.1f} {v:.1f}' for u, v in p) + 'Z'
    return s


class Sheet:
    """What one piece is drawn on."""
    def __init__(s):
        s.main, s.defs, s.k = [], [], 0

    def less(s, kind, p, by, on=None):
        s.defs.append(f'<mask id="{kind}{s.k}" maskUnits="userSpaceOnUse" x="0" y="0" width="{W}" height="{H}"><path d="{on or f"M0 0H{W}V{H}H0Z"}" fill="#fff"/>'
                      f'<path d="{p}" transform="translate{by}" fill="#000"/></mask>')

    def shape(s, P, fill, line=6, shade=None, light=None, sh=(26, -34), li=(-9, 12), inner=(), lit=None, within=None):
        """P in one colour with a hard shade at its lower left and a hard light at its upper right; `inner`: (outline, colour) cut to P;
        `line`: its ink, outside of it; `lit`: the light only in there; `within`: all of it only in that earlier shape."""
        s.k += 1
        p, k = d(P), s.k
        s.defs.append(f'<clipPath id="c{k}"><path d="{p}"/></clipPath>')
        g = f'<path d="{p}" fill="{INK}" stroke="{INK}" stroke-width="{2 * line}" stroke-linejoin="round"/>' if line else ''
        g += f'<g clip-path="url(#c{k})"><path d="{p}" fill="{fill}"/>' + ''.join(f'<path d="{d(q)}" fill="{c}"/>' for q, c in inner)
        if light:
            s.less('l', p, li, None if lit is None else d(np.array(lit, float)))
            g += f'<path d="{p}" fill="{light}" mask="url(#l{k})"/>'
        if shade:
            s.less('s', p, sh)
            g += f'<path d="{p}" fill="{shade}" mask="url(#s{k})"/>'
        g += '</g>'
        s.main.append(f'<g clip-path="url(#c{within})">{g}</g>' if within else g)
        return k

    def flat(s, P, fill, clip=None):
        s.main.append(f'<path d="{d(P)}" fill="{fill}"' + (f' clip-path="url(#c{clip})"' if clip else '') + '/>')

    def ink(s, L, w=6, c=INK, clip=None, taper=True):
        """A drawn line, thick in its middle and thin at its ends."""
        L = even(np.array(L, float), 40)
        u = np.linspace(0, 1, 40)
        k = ((np.sin(u * math.pi) ** .6 * .85 + .15 if taper else np.ones(40)) * w / 2)[:, None]
        s.main.append(f'<path d="{d(np.vstack([L + normals(L) * k, (L - normals(L) * k)[::-1]]))}" fill="{c}" stroke="{c}" stroke-width="1" stroke-linejoin="round"'
                      + (f' clip-path="url(#c{clip})"' if clip else '') + '/>')

    def svg(s, k):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W * k:.0f}" height="{H * k:.0f}" viewBox="0 0 {W} {H}"><defs>{"".join(s.defs)}</defs>{"".join(s.main)}</svg>')


# --- The animal ---

FORE = [(-128, -70), (-20, -138), (112, -92), (142, 20), (124, 130), (98, 200), (88, 262), (92, 322), (-90, 322), (-92, 270), (-120, 208), (-120, 150), (-146, 40)]
HIND = [(-140, -40), (-40, -138), (106, -104), (150, 10), (138, 110), (116, 178), (122, 226), (100, 280), (100, 322), (-98, 322), (-100, 270), (-126, 200), (-152, 118), (-156, 30)]


def leg(x, y, hind=False, far=False, seed=1):
    """A pillar with a knee and a broad foot; (x, y) = its pin."""
    S = Sheet()
    k = .93 if far else 1
    low = (G - y - (12 if far else 0)) / 370
    T = lambda q: np.array([p[:2] for p in q], float) * (k, low) + (x, y)
    C = lambda q, closed=False: curve([(*T([p])[0], *p[2:]) for p in q], closed)
    w, sh, li = (SHADE, DEEP, None) if far else (WOOL, SHADE, LIGHT)
    # (Round below and with whole nails: thrown over by a wall it shows them, and a flat end with a pale edge looked sawn off.)
    foot = C([(-122, 352), (-138, 330), (-116, 300), (-60, 278), (60, 278), (102, 304), (113, 332), (104, 353), (58, 367), (-8, 370), (-80, 367)], True)
    nails = [C([(a - b, 347), (a - b * .86, 322), (a - b * .05, 308), (a + b * .84, 321), (a + b, 346), (a + b * .55, 358), (a - b * .55, 359)], True)
             for a, b in ((-100, 24), (-50, 29), (8, 28), (60, 23))]
    f = S.shape(foot, '#4b373b' if far else '#74534e', shade='#33262c' if far else '#523a3c', sh=(20, -9), inner=[(n, '#8d7b72' if far else '#d5c1a0') for n in nails])
    for n in nails:
        S.ink(np.vstack([n, n[:3]]), 5, clip=f, taper=False)
    top = C(HIND if hind else FORE, True)
    hem = locks(C([(-100, 296), (-40, 306), (40, 306), (102, 296)]), [.8, 1.1, .6, 1, .7], 40, ((-.3, 1), (.1, 1)), seed, 30)
    hem[:, 1] = np.minimum(hem[:, 1], y + 350 * low)
    # the shade side ends in clumps, and so does the light on the knee
    sd = locks(C([(-20, -140), (-52, 20), (-46, 130), (-58, 230), (-40, 330)])[::-1], [.7, 1, .6, 1.1, .8], 46 * k, ((1, .75), (1, .5)), seed + 20, 260)
    kn = locks(C([(-30, 60), (40, 40), (150, 20)]), [1, .7, 1.1], 96, ((-.1, 1), (.1, 1)), seed + 40, 400)
    n = S.shape([top, hem], w, light=li, li=(-11, 5), inner=([] if far else [(kn, LIGHT)]) + [(sd, sh)])
    # the knee: two folds in front, one behind
    bend = 168 if hind else 196
    for a, b, wide in ((-10, -132, 7), (18, -128, 6)):
        S.ink(C([(b, bend + a - 14), (b + 44, bend + a + 6), (b + 92, bend + a - 4)]), wide, DEEP if not far else '#281b21', n)
    if not far:
        for a, b, l in ((52, 118, 74), (20, 224, 52), (84, 214, 60)):
            S.ink(C([(a, b), (a + 3, b + l * .55), (a - 10, b + l)]), 6, SHADE, n)
    return S


BODY = [(838, 1230), (858, 1080), (930, 935), (1050, 846), (1170, 778), (1320, 762), (1500, 832), (1720, 950), (1950, 1072), (2098, 1190), (2170, 1345), (2160, 1500), (2070, 1592),
        (1780, 1622), (1450, 1626), (1100, 1600), (925, 1510), (846, 1385)]


def body():
    S = Sheet()
    whole = ring(*BODY)
    skirt = locks([(880, 1452), (1010, 1560), (1240, 1598), (1560, 1600), (1880, 1586), (2090, 1530), (2150, 1470)], [.7, 1.1, .5, .9, 1.25, .45, 1, .7, 1.2, .5, .95, .6, 1.15, .7, .9, .5], 132,
                  ((-.05, 1), (.26, 1)), 11, 70)
    under = locks([(1000, 1560), (1300, 1602), (1700, 1604), (2060, 1560)], [1, .7, 1.2, .6, 1, .8, 1.1, .7, 1], 176, ((.05, 1), (.25, 1)), 18, 80)
    rump = locks([(2050, 1130), (2150, 1262), (2180, 1400), (2140, 1530)], [.6, 1.1, .8, 1.2, .6], 74, ((1, .7), (.4, 1)), 12, 50)
    hump = locks([(1290, 760), (1420, 790), (1560, 862), (1700, 938)], [.8, .55, 1, .6, .9], 50, ((1, -.12), (1, .30)), 14, 40)
    chest = locks([(858, 1130), (832, 1260), (846, 1400), (930, 1530)], [.8, 1.1, .6, 1.2, .8], 92, ((-.45, 1), (-.1, 1)), 13, 50, lean=-1)
    # three coats of wool, each ends in clumps on the one below
    c1 = locks([(700, 1300), (900, 1400), (1060, 1452), (1250, 1400), (1450, 1470), (1680, 1430), (1890, 1470), (2080, 1410), (2240, 1330)], [.8, .5, 1, .4, .7, 1.1, .45, .8, .6, 1.15, .5, .4, .9, .6, 1.1, .5, .8, .45, 1, .6], 150,
               ((-.05, 1), (.3, 1)), 21, 900)
    c2 = locks([(1000, 960), (1160, 1050), (1330, 1096), (1540, 1080), (1740, 1176), (1940, 1196), (2110, 1290), (2260, 1300)], [.7, 1, .45, 1.1, .6, .4, .9, .55, 1.15, .5, .8, .45, 1, .6, .7], 122, ((.15, 1), (.42, 1)), 22, 700)
    S.shape(under, DEEP)
    k = S.shape([whole, skirt, rump, hump, chest], SHADE, inner=[(c1, WOOL), (c2, LIGHT)], light=LIT, li=(-9, 12), lit=[(300, 400), (2600, 400), (2600, 1480), (2060, 1460), (300, 1200)])
    for x, y, l, w in ((1320, 1190, 120, 8), (1362, 1226, 76, 6), (1610, 1250, 128, 8), (1658, 1292, 78, 6), (1900, 1300, 112, 8), (1938, 1340, 66, 6), (1500, 920, 84, 7), (1545, 950, 54, 5), (1810, 1080, 80, 7),
                       (1180, 1530, 92, 7), (1420, 1560, 86, 7), (1720, 1556, 96, 7), (1990, 1530, 84, 7), (1010, 1290, 90, 7)):
        S.ink(curve([(x, y), (x + l * .02, y + l * .55), (x + l * .30, y + l)]), w, SHADE if y < 1460 else DEEP, k)
    snow = drift([(1206, 784), (1276, 742), (1390, 750), (1520, 806), (1720, 916), (1950, 1040), (2062, 1124), (2116, 1196)],
                 [(.7, .75), (1.5, 1.15), (.8, .62), (.55, 1.0), (1.6, .55), (.9, 1.2), (1.2, .7), (.5, .42), (1.3, .85), (.8, .45), (.7, .5)], 92, (-.16, 1))
    S.shape(snow, SNOW, shade=SNOW_S, sh=(4, -22))
    for q in ([(1660, 916), (1716, 940), (1764, 972)], [(1330, 792), (1384, 790), (1430, 804)]):
        S.ink(curve(q), 6, SNOW_S)
    return S


# what of the body hangs over the near legs: the same drawing, cut out of it
FRINGE = [(1220, 1310), (1600, 1330), (2010, 1310), (2300, 1290), (2300, 2000), (700, 2000), (700, 1470), (960, 1390)]


def tail():
    S = Sheet()
    T = Tube([(2120, 1230), (2214, 1268), (2262, 1360), (2258, 1440)], [(0, 74), (.5, 50), (1, 34)])
    e = T.c[-1]
    S.shape([T.poly, locks(np.array([e + (-24, -12), e + (0, 0), e + (26, -10)]), [.8, 1.1, .6], 130, (.06, 1), 9, 20)], WOOL, shade=SHADE, sh=(18, -8), light=LIGHT, li=(-9, 4))
    S.shape(locks(np.array([e + (-20, 14), e + (0, 24), e + (22, 16)]), [.8, 1.1, .7], 104, (.06, 1), 9, 26), MANE, line=5)
    return S


# --- What it wears ---

def knitted(S, T, n, line=6, dark=(12, -18)):
    """Stripes of mustard and blue, ribs, a shade side."""
    inner = [(np.vstack([T.ring(i / n), T.ring((i + 1) / n)[::-1]]), SLATE) for i in range(1, n, 2)]
    k = S.shape(T.poly, MUST, line=line, inner=inner)
    lo = -1 if T.a[60:80, 1].mean() < T.b[60:80, 1].mean() else 1
    S.flat(np.vstack([[T.at(u, lo) for u in np.linspace(0, 1, 40)], [T.at(u, lo * .52) for u in np.linspace(1, 0, 40)]]), '#1a1322" opacity=".34', k)
    for v in (-.5, 0, .5):
        S.ink(np.array([T.at(u, v) for u in np.linspace(.01, .99, 40)]), 4, '#4a3a33', k, False)


def scarf_end():
    S = Sheet()
    T = Tube([(1196, 1250), (1268, 1360), (1304, 1490), (1296, 1610)], [(0, 92), (.4, 118), (1, 134)])
    t = unit(T.c[-1] - T.c[-6])
    m = np.array([t[1], -t[0]])
    S.shape([ring(*[tuple(q) for q in (T.at(1, v) - m * 9 - t * 14, T.at(1, v) - m * 11 + t * 30, T.at(1, v) + t * (46 + 8 * (i % 2)), T.at(1, v) + m * 11 + t * 30, T.at(1, v) + m * 9 - t * 14)])
             for i, v in enumerate(np.linspace(-.84, .84, 5))], MUST_S, line=6)
    knitted(S, T, 5)
    return S


def scarf():
    S = Sheet()
    knitted(S, Tube([(960, 900), (1020, 812), (1112, 774), (1206, 812), (1262, 950), (1262, 1110), (1184, 1290), (1056, 1410), (946, 1434), (872, 1404)],
                    [(0, 96), (.12, 116), (.35, 130), (.7, 146), (1, 104)], end=.3), 12)
    # the knot: the band drawn through under itself
    T = Tube([(1262, 1196), (1212, 1232), (1158, 1282)], [(0, 74), (.35, 108), (.7, 112), (1, 84)], end=.25)
    k = S.shape(T.poly, MUST, shade='#7d5c31', sh=(12, -18), light='#dcb961', li=(-7, 8), inner=[(np.vstack([T.ring(.30), T.ring(.66)[::-1]]), SLATE)])
    for v in (-.45, .1, .55):
        S.ink(np.array([T.at(u, v * (.6 + .5 * math.sin(u * math.pi))) for u in np.linspace(.04, 1, 30)]), 5, '#4a3a33', k)
    return S


# --- The head ---

def F(P, closed=False):
    """Points of the head, on the table."""
    return (P if isinstance(P, np.ndarray) else curve(P, closed)) * BIG + np.array(HEAD, float)


def ear(near):
    S = Sheet()
    s, k, at = (1, 1.0, (222, -112)) if near else (-1, .84, (-150, -140))
    Q = lambda R, c=True: F(turned(np.array([(s * u, v) for u, v in curve(R, c)]) * k, 0, to=at))
    E = Q([(-30, -40), (44, -76), (122, -30), (142, 74), (100, 178), (26, 206), (-14, 120), (-34, 34)])
    hem = Q([(134, 60), (108, 156), (30, 208)], False)
    t = locks(hem[::-1] if near else hem, [1, .7, 1.1, .6], 58, ((-.3, 1), (.3, 1)) if near else ((-.4, 1), (0, 1)), 51, 34, lean=s)
    n = S.shape([E, t], WOOL if near else SHADE, shade=SHADE if near else DEEP, light=LIGHT if near else None, sh=(18, -20), li=(-9, 9),
                inner=[(Q([(10, -14), (62, -34), (102, 20), (100, 92), (62, 146), (18, 150), (4, 60)]), '#84504b' if near else '#5f3a3d')])
    for q in ([(30, 0), (68, 42), (60, 108)], [(26, 60), (44, 92), (38, 130)]):
        S.ink(Q(q, False), 7, '#5a3336' if near else '#432830', n)
    return S


def tusk(near):
    S = Sheet()
    if near:
        T = Tube(F([(156, 186), (166, 340), (72, 474), (-110, 512), (-286, 436), (-362, 262)]), [(0, 92), (.3, 88), (.7, 58), (1, 8)])
        S.shape(T.poly, TUSK, shade=TUSK_S, light=TUSK_L, sh=(13, -18), li=(-7, 9))
        for u in (.17, .25, .34):
            S.ink(T.ring(u, -.95, -.05, .02), 6, '#8d7350')
    else:
        T = Tube(F([(-126, 150), (-196, 290), (-318, 372), (-404, 366)]), [(0, 84), (.5, 78), (1, 58)])
        t = unit(T.c[-1] - T.c[-4])
        a, b = T.a[-1], T.b[-1]
        P = np.vstack([T.a, [a * .8 + b * .2 + t * 34, a * .62 + b * .38 + t * 6, a * .38 + b * .62 + t * 42, a * .2 + b * .8 + t * 12], T.b[::-1]])
        k = S.shape(P, '#cdbb95', shade='#94805f', light=TUSK, sh=(13, -18), li=(-7, 9))
        S.flat(np.vstack([a - t * 20, a * .7 + b * .3 + t * 2, a * .5 + b * .5 - t * 20, a * .25 + b * .75 + t * 6, b - t * 18, b + t * 60, a + t * 60]), '#7f6a4d', k)
        S.ink(np.array([T.at(.95, .3), T.at(.84, .05), T.at(.76, .28), T.at(.62, .1)]), 6, '#5f4c36', k)
        return S
    # the fold of skin it grows from: at its top it is one with the face, so only its lower end has a line
    q = Tube(F([(146, 96), (154, 176), (161, 240)]), [(0, 96), (.5, 120), (1, 124)])
    lip = curve([tuple(q.at(.66, 1.0)), tuple(q.at(.95, 1.06)), tuple(q.at(1, .5) + (0, 15)), tuple(q.at(1, 0) + (0, 21)), tuple(q.at(1, -.5) + (0, 15)), tuple(q.at(.95, -1.06)), tuple(q.at(.66, -1.0))])
    k = S.shape(np.vstack([[q.at(u, 1) for u in np.linspace(0, .62, 12)], lip, [q.at(u, -1) for u in np.linspace(.62, 0, 12)]]), SKIN[1], line=0)
    sides = [np.array([q.at(u, v) for u in np.linspace(.36, .76, 14)]) for v in (1, -1)]
    left = 1 if q.at(.5, 1)[0] < q.at(.5, -1)[0] else -1
    S.flat(np.vstack([[q.at(u, left) for u in np.linspace(.46, 1, 20)], [q.at(1, v * left) + (0, 21 * (1 - v * v)) for v in np.linspace(1, -.7, 16)], [q.at(.98, -.2 * left), q.at(.90, .30 * left), q.at(.74, .68 * left), q.at(.46, left)]]), SKIN[2], k)
    for e in sides:
        S.ink(np.vstack([e, e[-1:]]), 6)
    S.ink(lip, 12)
    return S


def eye(S, x, y, w, h, side, lid=.55, look=(0, 0), tilt=0):
    """An eye with a heavy lid. `lid`: how far it is down, 2 = squeezed shut; `look`: where the pupil is, in halves of the eye; side: 1 the near one."""
    s = side
    if lid == 2:
        S.shape(F([(x - w * 1.25, y - 6), (x - w * .5, y - h * .9), (x + w * .6, y - h * .9), (x + w * 1.3, y - 4), (x + w * .6, y + h * .9), (x - w * .55, y + h * .85)], True), '#a56b58', line=0, shade='#7b4a45', sh=(8, -16))
        S.ink(F([(x + s * w * 1.12, y - h * .74 - tilt), (x + s * w * .1, y - h * .16 - tilt * .3), (x - s * w * .95, y + h * .04, 1)]), 21)
        S.ink(F([(x - s * w * .95, y + h * .04, 1), (x + s * w * .1, y + h * .22), (x + s * w * 1.05, y + h * .66)]), 18)
        for a in (-.95, .02, .98):
            S.ink(F([(x + s * w * 1.30, y + h * a * .8), (x + s * w * 1.55, y + h * a * .9), (x + s * w * 1.88, y + h * a * 1.15)]), 9, SKIN[3])
        return
    # sore rims and a bag under it
    S.shape(F([(x - w * 1.16, y - 4), (x - w * .5, y - h * 1.0), (x + w * .6, y - h * 1.0), (x + w * 1.2, y), (x + w * .8, y + h * 1.26), (x - w * .6, y + h * 1.30)], True), '#ad6552', line=0, shade='#84463f', sh=(10, -20))
    k = S.shape(F([(x - w, y - 2, 1), (x - w * .6, y - h * .66), (x + w * .1, y - h * .86), (x + w * .75, y - h * .58), (x + w, y + 2, 1), (x + w * .6, y + h * .68), (x, y + h * .88), (x - w * .62, y + h * .66)], True),
                '#f0bf3c', line=7, inner=[(F(oval(x + w * .5, y + h * .95, w, h * .5)), '#cf932c')])
    S.flat(F(oval(x + w * (-.22 + look[0]), y + h * (.18 + look[1]), w * .18, h * .60)), INK, k)
    yl, o = y - h * .86 + h * 1.6 * lid, -s * 8 + tilt
    S.flat(F([(x - w * 1.3, yl + o * 1.6, 1), (x, yl + 3), (x + w * 1.3, yl - o * 1.6, 1), (x + w * 1.4, y - h * 1.7, 1), (x - w * 1.4, y - h * 1.7, 1)], True), '#a56b58', k)
    S.ink(F([(x - w * 1.04, yl + o * 1.3), (x, yl + 3), (x + w * 1.04, yl - o * 1.3)]), 15, taper=False)
    S.ink(F([(x - w * .82, y + h * 1.24), (x, y + h * 1.42), (x + w * .82, y + h * 1.18)]), 7, SKIN[3])


def brow(S, x, y, w, tilt, side):
    """A tuft over an eye; tilt > 0: its inner end is up (it suffers)."""
    a = tilt * side
    Q = lambda q: F(turned(q, a, at=(0, 0), to=(x, y)))
    up = curve([(-w, 8), (-w * .4, -20), (w * .4, -22), (w, 0)])
    lo = locks([(-w, 8), (-w * .4, 12), (w * .4, 12), (w, 0)], [.8, 1, .7, 1.1], 26, ((-.3, 1), (.8, .6)) if side > 0 else ((-.8, .6), (.3, 1)), 81, 0, lean=side)
    lo[:, 1] *= .8
    S.shape(Q(np.vstack([lo[:45], up[::-1]])), '#2a1a20', line=3)


FACES = {
    'calm': dict(),
    'strain': dict(eyes=2, puff=1, up=52, brows=((100, -116, 22), (-160, -116, 22))),
    'burst': dict(eyes=2, mouth=True, up=30, tilt=8, brows=((104, -112, -15), (-160, -110, -15))),
    'puzzled': dict(cross=True, up=30, brows=((106, -168, 4), (-158, -104, -14))),
}


def head(mood):
    p = FACES[mood]
    S = Sheet()
    puff, mouth = p.get('puff', 0), p.get('mouth')
    if mouth:
        # the jaw falls open under the trunk, the mouth is torn wide
        beard = locks(F([(-130, 400), (-60, 500), (66, 512), (172, 420)]), [.8, 1.1, .7, 1, .6], 104, ((-.2, 1), (.1, 1)), 63, 60)
        S.shape([F([(-160, 180), (-168, 360), (-96, 480), (20, 520), (140, 480), (212, 360), (226, 180)], True), beard], WOOL, shade=SHADE, sh=(26, -26))
        k = S.shape(F([(-134, 262), (-60, 236), (40, 236), (130, 230), (172, 262), (168, 356), (112, 440), (16, 468), (-78, 440), (-134, 352)], True), '#43152a', line=9)
        S.shape(F([(-92, 440), (-60, 372), (10, 352), (80, 372), (120, 430), (40, 500), (-50, 490)], True), '#b8505a', line=5, within=k, shade='#8c3345', sh=(14, -10))
        for top, xs in ((True, (-140, -92, -44, 8, 62, 116, 180)), (False, (-116, -70, -22, 30, 80, 128))):
            for a, b in zip(xs, xs[1:]):
                q = [(a + 2, 214, 1), (a + 3, 288), (a + (b - a) * .5, 304 + (b - a) * .1), (b - 3, 286), (b - 2, 214, 1)] if top else [(a + 2, 500, 1), (a + 5, 418), (a + (b - a) * .5, 404), (b - 5, 416), (b - 2, 500, 1)]
                S.shape(F(q, True), '#eadfc4', line=5, within=k, shade='#b9a98b', sh=(8, 10) if not top else (8, -8))
    c = puff
    skull = F([(236, 60), (234, -120), (180, -298), (64, -404), (-54, -384), (-148, -276), (-206, -140), (-222, 0), (-218, 110), (-176, 214), (-50, 262 - 20 * bool(mouth)), (100 + 14 * c, 280 + 20 * c - 40 * bool(mouth)),
               (208 + 40 * c, 214 + 20 * c), (246 + 34 * c, 130)], True)
    jaw = locks(F([(-150, 226), (-40, 262), (100 + 14 * c, 278 + 18 * c), (212 + 36 * c, 214 + 12 * c), (246 + 30 * c, 110)]), [.6, .9, 1.2, .55, 1.1, 1.3], 118, ((-.05, 1), (.25, 1)), 61, 60) if not mouth else \
        locks(F([(178, 226), (232, 160), (246, 80)]), [1, .7], 80, ((.1, 1), (.5, 1)), 61, 40)
    crown = locks(F([(200, -240), (240, -140), (252, -30)]), [.8, 1.1, .7], 60, ((1, .5), (.7, 1)), 62, 40)
    li = locks(F([(20, -200), (130, -120), (190, 0), (310, 30)]), [.8, 1.1, .6, .9, .5], 84, ((.05, 1), (.2, 1)), 64, 500)
    k = S.shape([skull, jaw, crown], SHADE, inner=[(locks(F([(-280, 60), (-150, 150), (0, 214), (150, 186), (330, 130)]), [.8, 1.1, .6, 1, .5, .9], 66, ((0, 1), (.2, 1)), 65, 900), WOOL), (li, LIGHT)],
                light=LIT, li=(-7, 9), lit=F(np.array([(60, -500), (400, -500), (400, 0), (60, 0)], float)))
    drawn = len(S.main)
    # the bare face: one even skin round the trunk's root
    bare = F([(-240, -60), (-216, -170), (-110, -200), (-20, -190), (80, -204), (180, -170), (222, -80), (232, 20), (238, 110), (218, 190), (120, 236), (0, 262 - 26 * bool(mouth)), (-120, 254 - 26 * bool(mouth)), (-182, 200), (-204, 110), (-226, 30)], True)
    S.shape(bare, SKIN[1], line=6, within=k)
    b = S.k
    S.flat(F([(-262, -60), (-208, -10), (-184, 90), (-166, 180), (-110, 244), (-60, 262), (-120, 330), (-300, 300)], True), SKIN[2], b)
    # the wool of the cheek hangs over its edge
    S.shape(locks(F([(300, -90), (292, 30), (300, 160)])[::-1], [1.2, .8, 1], 76, ((-1, 1), (-1, .5)), 68, 420, lean=-1), WOOL, line=5, within=k)
    if puff:
        # a cheek full of air: the same skin, stretched round
        P = F(oval(166, 118, 112, 106))
        n = S.shape(P, SKIN[1], line=0, light='#c98d74', li=(-20, 24), within=k)
        S.flat(ring(*[tuple(q) for q in F(np.array([(192, 34), (232, 50), (256, 92), (228, 74)], float))]), '#efc4aa', n)
        S.ink(F(oval(166, 118, 112, 106, -118, 62)), 11)
        S.ink(F(oval(166, 118, 112, 106, 172, 236)), 8, SKIN[3])
    elif mood == 'puzzled':
        S.ink(F([(188, 58), (214, 80), (208, 112)]), 7, SKIN[3])
    elif not mouth:
        S.ink(F([(196, 60), (214, 84), (206, 112)]), 7, SKIN[3])
    # creases of the brow between the eyes
    for y, w in ((-128, 46), (-98, 56), (-68, 44)) if mood != 'puzzled' else ((-120, 40), (-94, 48)):
        S.ink(F([(-34 - w, y + 8), (-34, y - 4), (-34 + w, y + 6)]), 7 if mood in ('strain', 'burst') else 5, SKIN[2])
    if p.get('cross'):
        eye(S, 98, -46, 76, 76, 1, lid=.10, look=(-.42, .30))
        eye(S, -158, -40, 48, 58, -1, lid=.30, look=(.72, .28))
    else:
        eye(S, 98, -42, 74, 58, 1, lid=p.get('eyes', .56), tilt=p.get('tilt', 0))
        eye(S, -160, -40, 47, 51, -1, lid=p.get('eyes', .56), tilt=p.get('tilt', 0))
    # the mane over the brow
    up = p.get('up', 0)
    fr = locks(F([(-222, -178 - up * .4), (-150, -160 - up), (-50, -150 - up), (50, -150 - up), (150, -160 - up), (240, -190 - up * .5)]), [.8, .5, 1.1, .6, 1.2, .5, .95, .6], 70, ((-.18, 1), (.28, 1)), 67, 10)
    cap = F([(-222, -178 - up * .4, 1), (-150, -160 - up), (-50, -150 - up), (50, -150 - up), (150, -160 - up), (240, -190 - up * .5, 1), (200, -290), (70, -440), (-70, -420), (-180, -270)], True)
    m = S.shape([fr, cap], MANE, line=6, within=k)
    for a, bb, q in ((-120, -290, -164), (-54, -320, -92), (12, -330, 4), (80, -310, 96), (134, -270, 168)):
        S.ink(F([(a, bb), ((a + q) / 2 + 6, -210 - up * .5), (q, -150 - up)]), 8, MANE_L, m)
    if 'brows' in p:
        (x, y, t), (x2, y2, t2) = p['brows']
        brow(S, x, y, 84, t, 1)
        brow(S, x2, y2, 56, t2, -1)
    # nothing of the face stands out over the edge of the head
    S.main[drawn:] = [f'<g clip-path="url(#c{k})">{"".join(S.main[drawn:])}</g>']
    # snow on its head
    snow = drift(F([(-182, -250), (-134, -350), (-46, -424), (46, -436), (126, -398), (198, -306), (236, -206)]), [(.7, .5), (1.1, 1.0), (.6, .72), (1.3, 1.2), (.7, .66), (1.0, 1.0), (.6, .6)], 108)
    S.shape(snow, SNOW, shade=SNOW_S, sh=(3, -26))
    S.ink(F([(-40, -384), (12, -396), (60, -380)]), 6, SNOW_S)
    return S


# --- The parts, in the order they are painted ---

ON = lambda q: (HEAD[0] + q[0] * BIG, HEAD[1] + q[1] * BIG)
HIPS, KNEES = (1978, 1530), (1052, 1530)
FAR_HIPS, FAR_KNEES = (1716, 1530), (1262, 1530)
# name, joint, pin on the table, pull, strike, sway, more for foes.json, how it is drawn
PARTS = [
    ('tail', 'Tail', (2140, 1240), 16, -22, 9, {}, tail, ()),
    ('far hind leg', 'Claw', FAR_HIPS, 3, -4, -12, {}, leg, (*FAR_HIPS, True, True, 4)),
    ('far fore leg', 'Claw', FAR_KNEES, 3, -4, 12, {}, leg, (*FAR_KNEES, False, True, 3)),
    ('body', 'Body', None, 0, 0, 0, {}, body, ()),
    ('near hind leg', 'Claw', HIPS, 3, -4, 12, {}, leg, (*HIPS, True, False, 5)),
    ('near fore leg', 'Claw', KNEES, 3, -4, -12, {}, leg, (*KNEES, False, False, 6)),
    ('fringe', 'Body', None, 0, 0, 0, {}, body, ()),
    ('scarf end', 'Tail', (1206, 1256), 10, -14, 5, {}, scarf_end, ()),
    ('scarf', 'Body', None, 0, 0, 0, {}, scarf, ()),
    ('far ear', 'Ear', ON((-156, -170)), -22, -14, -5, {'on': 'head'}, ear, (False,)),
    ('far tusk', 'Head', ON(NECK), 0, 0, 0, {'on': 'head'}, tusk, (False,)),
    *[('head ' + m, 'Head', ON(NECK), -10, 6, 3, {'face': i}, head, (m,)) for i, m in enumerate(FACES)],
    ('trunk', 'Trunk', ON(ROOT), 0, 0, 0, {'on': 'head', 'way': 84, 'long': 56, 'thick': 7.8, 'skin': [c[1:] for c in SKIN], 'tip': [c[1:] for c in SORE]}, None, ()),
    ('near tusk', 'Head', ON(NECK), 0, 0, 0, {'on': 'head'}, tusk, (True,)),
    ('near ear', 'Ear', ON((224, -156)), 24, 16, 5, {'on': 'head'}, ear, (True,)),
]


def painted(i, k, folder):
    name, _, _, _, _, _, _, draw, how = PARTS[i]
    S = draw(*how)
    f = f'{folder}/{i:02d}.png'
    shoot(S.svg(k), f, round(W * k), round(H * k), 1, True)
    q = np.asarray(Image.open(f).convert('RGBA')).copy()
    q[q[..., 3] < 2] = 0
    if name == 'fringe':            # cut here and not in the drawing: there each colour would be cut by itself, and the ink under it would show along the cut
        m = Image.new('L', (q.shape[1], q.shape[0]))
        ImageDraw.Draw(m).polygon([(x * k, y * k) for x, y in FRINGE], fill=255)
        q[np.asarray(m) == 0] = 0
    return Image.fromarray(q, 'RGBA')


def made(folder=ART, book=BOOK):
    """Drawn, cut to its pieces, packed, written down."""
    drawn = [i for i, p in enumerate(PARTS) if p[7]]
    k = .7365
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t, ProcessPoolExecutor(4) as pool:
        for _ in range(2):
            pics = dict(zip(drawn, pool.map(painted, drawn, [k] * len(drawn), [t] * len(drawn))))
            rest = np.max([np.asarray(p.getchannel('A')) for i, p in pics.items() if PARTS[i][6].get('face', 0) == 0], 0) > 76
            ys, xs = np.where(rest)
            tall = ys.max() + 1 - ys.min()
            if abs(tall - (HIGH - 2 * PAD)) < 2:
                break
            k *= (HIGH - 2 * PAD) / tall
    x0, x1, y0 = xs.min() - PAD, xs.max() + 1 + PAD, ys.max() + 1 + PAD - HIGH
    wide = int(x1 - x0)
    parts, cut = [], []
    for i, (name, joint, pin, pull, strike, sway, more, _, _) in enumerate(PARTS):
        pivot = (50, 60) if pin is None else ((x1 - pin[0] * k) / wide * 100, (pin[1] * k - y0) / HIGH * 100)
        e = dict(name=name, joint=joint, pivot=[round(float(v), 2) for v in pivot], pull=pull, strike=strike, sway=sway, **more)
        if i in pics:
            a, b, c, dd = pics[i].getbbox()
            a, b, c, dd = a - 1, b - 1, c + 1, dd + 1
            e['at'] = [round(float(v), 3) for v in ((x1 - c) / wide * 100, (b - y0) / HIGH * 100, (x1 - a) / wide * 100, (dd - y0) / HIGH * 100)]
            cut.append(pics[i].crop((a, b, c, dd)).transpose(Image.FLIP_LEFT_RIGHT))
        parts.append(e)
    small = 1.0
    # (a sharper filter would leave a bright line along every cut)
    first = cut
    while (place := packed([p.size for p in cut])) is None:
        small *= .97
        cut = [p.convert('RGBa').resize((round(p.width * small), round(p.height * small)), Image.HAMMING).convert('RGBA') for p in first]
    (w, h), spots = place
    sheet = Image.new('RGBA', (w, h), 0)
    for e, p, (x, y) in zip([e for e in parts if 'at' in e], cut, spots):
        sheet.paste(p, (x, y))
        e['uv'] = [round(v, 6) for v in (x / w, y / h, (x + p.width) / w, (y + p.height) / h)]
    # without loss: the fringe is cut out of the middle of the wool, and the trunk goes on in the face's own colour
    bled(sheet).save(f'{folder}mon_cut_mammoth_parts@2x.webp', lossless=True, method=6, exact=True)
    entry = dict(w=round(wide / 2, 1), h=HIGH / 2, stride=44, reach=75, over=36, fine=1.4, armReach=0, floating=False, parts=parts)
    was = open(book if Path(book).exists() else BOOK, encoding='utf-8', newline='').read()
    all_ = json.loads(was)
    all_['mon_cut_mammoth'] = entry
    with open(book, 'w', encoding='utf-8', newline='\r\n' if '\r\n' in was else '\n') as f:
        f.write(json.dumps(all_, indent=1))
    c, a, (ox, oy) = stood(entry, sheet, trunk=REST, bare=True)
    whole = Image.fromarray(np.dstack([(np.clip(np.where(a[..., None] > 1e-4, c / np.maximum(a, 1e-4)[..., None], 0), 0, 1) * 255 + .5).astype('uint8'), (a * 255 + .5).astype('uint8')]), 'RGBA')
    whole = whole.crop((ox, oy, ox + wide, oy + HIGH))
    bled(whole).save(f'{folder}mon_cut_mammoth@2x.webp', quality=95, method=6, exact=True)
    face(entry, sheet, f'{folder}ui_foe_13@2x.webp')
    print('w', wide, 'scale', round(k, 4), 'sheet', (w, h), 'shrunk', round(small, 3))
    return entry, sheet


# --- Put together as the game does it ---

def spin(p, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.array([p[0] * c - p[1] * s, p[0] * s + p[1] * c])


REST = dict(bend=(0, 6, 4, -12, -58, -84), wide=(1, .98, .86, .74, .62, .56, .62))
SOFT = 2                            # the ribbon is painted so many times as big and made small


def ribbon(size, root, way, flip, long, thick, bend, wide, skin, tip, sore=.86, tight=0, horn=False, folds=9):
    """What stands in for the trunk the game draws: from `root` on, in direction `way`, bent by `bend` degrees at equal steps, `wide` times `thick`
    at equal steps. Its lines begin a little away from the root. All in px of the picture."""
    n = 160
    u = np.linspace(0, 1, n)
    a = way + np.interp(u, np.linspace(0, 1, len(bend)), bend)
    st = np.c_[np.cos(np.radians(a)) * (-1 if flip else 1), np.sin(np.radians(a))] * long / (n - 1)
    c = root + np.vstack([[0, 0], np.cumsum(st[:-1], 0)])
    k = curve([(x * 1000, y) for x, y in zip(np.linspace(0, 1, len(wide)), wide)], n=20)
    r = np.interp(u * 1000, k[:, 0], k[:, 1]) * thick
    N = normals(c)
    im = Image.new('RGBA', (size[0] * SOFT, size[1] * SOFT))
    D = ImageDraw.Draw(im)
    P = lambda i, v: c[i] + N[i] * r[i] * v
    put = lambda q, f: D.polygon([tuple(p * SOFT) for p in q], fill=f)
    e = unit(c[-1] - c[-3])
    cap = [c[-1] + (N[-1] * math.cos(f) + e * math.sin(f) * (.22 if horn else .5)) * r[-1] for f in np.linspace(0, math.pi, 14)]
    edge = [P(i, 1) for i in range(n)] + cap + [P(i, -1) for i in range(n - 1, -1, -1)]
    light, base, shade, crease = ['#' + q for q in skin]
    if tight:
        light, base, shade = '#e0a48c', '#c07d6a', '#8f5250'
    put([root + (math.cos(f) * r[0], math.sin(f) * r[0]) for f in np.linspace(0, math.tau, 40)], '#' + skin[1])
    put(edge, base)
    if tight:
        for i in range(0, 34):
            m = tuple(round(int(skin[1][j:j + 2], 16) * (1 - i / 34) + int(base[1 + j:3 + j], 16) * i / 34) for j in (0, 2, 4))
            put([P(i, 1), P(i + 1, 1), P(i + 1, -1), P(i, -1)], m)
    cut = int(n * sore)
    put([P(i, 1) for i in range(cut, n)] + cap + [P(i, -1) for i in range(n - 1, cut - 1, -1)], '#' + tip[1])
    # shade on the side away from the light (upper left here), light on the other
    for i in range(12, n - 1):
        for j, col in ((i, None),):
            g = N[i] @ unit((-.6, -.8))
            t = min(1, (i - 12) / 14)
            sd, lt = ('#' + tip[2], '#' + tip[0]) if i >= cut else (shade, light)
            v = -1 if g > 0 else 1
            put([P(i, v), P(i + 1, v), P(i + 1, v * (1 - .55 * abs(g) * t)), P(i, v * (1 - .55 * abs(g) * t))], sd)
            put([P(i, -v), P(i + 1, -v), P(i + 1, -v * (1 - .24 * abs(g) * t)), P(i, -v * (1 - .24 * abs(g) * t))], lt)
    for f in np.linspace(.16, sore - .03, folds):
        i = int(f * n)
        g = lambda x, v: P(int(x), v) * (1 - x % 1) + P(int(x) + 1, v) * (x % 1)
        lo = [g(min(n - 2, i + 3 * (1 - v * v)), v) for v in np.linspace(-1, .1 if int(f * 100) % 2 else .5, 16)]
        D.line([tuple(p * SOFT) for p in lo], fill=crease, width=5 * SOFT, joint='curve')
    for v in (1, -1):
        for i in range(12, n - 1):
            w = 4.5 * min(1, (i - 12) / 16)
            D.line([tuple(P(i, v) * SOFT), tuple(P(i + 1, v) * SOFT)], fill=INK, width=max(1, round(2 * w * SOFT)))
    D.line([tuple(p * SOFT) for p in cap], fill=INK, width=9 * SOFT, joint='curve')
    q = [c[-1] + (N[-1] * math.cos(f) * .62 + e * (math.sin(f) * .14 + .06)) * r[-1] for f in np.linspace(0, math.tau, 30)]
    put(q, '#3a1424')
    return im.convert('RGBa').resize(size, Image.BOX)


def stood(f, sheet, face=0, head=0, nod=1, rear=0, walk=0, dangle=(0, 0), ears=0, pitch=0, trunk=None, bare=False, shut=()):
    """One moment of it, from its sheet and its entry. Angles as the game has them: in the picture, which looks right, over 0 = clockwise."""
    high, wide = HIGH, f['w'] * 2
    s = high / 100
    ox, oy = 260, 520
    size = (round(wide + ox + 900), round(high + oy + 60))
    c, a = np.zeros((size[1], size[0], 3), np.float32), np.zeros((size[1], size[0]), np.float32)
    sheet = sheet.convert('RGBa')
    P = {p['name']: p for p in f['parts']}
    at = lambda p: np.array([p['pivot'][0] / 100 * wide, p['pivot'][1] / 100 * high])
    hips = (at(P['near hind leg']) + at(P['far hind leg'])) / 2
    middle = np.array([wide * .5, high * .66])
    up = lambda q: spin(q - hips, -rear) + hips
    lean = lambda q: up(spin(q - middle, pitch) + middle)
    H0 = at(P['head calm'])
    turn = head - rear + pitch
    on = lambda q: spin((q - H0) * (nod, 1), turn) + lean(H0)
    off = (2.6 + .012 * TALL) * 100 / TALL * s

    def lay(q, dark):
        nonlocal c, a
        if dark:
            sh = np.asarray(q.split()[3].transform(size, Image.AFFINE, (1, 0, -off * .8, 0, 1, -off)), np.float32) / 255 * .40 * a
            c = np.array([.10, .06, .16], np.float32) * sh[..., None] + c * (1 - sh[..., None])
        q = np.asarray(q, np.float32) / 255
        c = q[..., :3] + c * (1 - q[..., 3:])
        a = q[..., 3] + a * (1 - q[..., 3])

    for p in f['parts']:
        if p.get('face', face) != face or p['name'] in shut:
            continue
        pin, ride = at(p), p.get('on') == 'head'
        if p['joint'] == 'Trunk':
            if trunk:
                t = dict(trunk)
                way = t.pop('way', p['way'])
                r = ribbon(size, on(pin) + (ox, oy), way + (turn if nod > 0 else -turn), nod < 0, t.pop('long', p['long']) * s, p['thick'] * s, skin=p['skin'], tip=p['tip'], **t)
                lay(r, not bare)
            continue
        thin, ang = 1, pitch - rear
        if ride or p['joint'] == 'Head':
            goes, ang, thin = on(pin), turn, nod
            if p['joint'] == 'Ear':
                ang += ears * (1 if p['pull'] > 0 else -1) * nod
        else:
            goes = lean(pin)
        if p['joint'] == 'Claw':
            hind = 'hind' in p['name']
            goes = pin if hind else lean(pin)
            ang = walk * (1 if p['sway'] > 0 else -1) + (0 if hind else pitch + dangle['far' in p['name']])
        if p['joint'] == 'Tail':
            ang += walk * .5
        u0, v0, u1, v1 = (v * n for v, n in zip(p['uv'], sheet.size * 2))
        piece = sheet.crop((round(u0), round(v0), round(u1), round(v1)))
        x0, y0, x1, y1 = (v / 100 * n for v, n in zip(p['at'], (wide, high) * 2))
        kx, ky = piece.width / (x1 - x0), piece.height / (y1 - y0)
        co, si = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        gx, gy = -ox - goes[0], -oy - goes[1]
        m = (co / thin * kx, si / thin * kx, ((co * gx + si * gy) / thin + pin[0] - x0) * kx, -si * ky, co * ky, (-si * gx + co * gy + pin[1] - y0) * ky)
        lay(piece.transform(size, Image.AFFINE, m, Image.BILINEAR), p['joint'] not in ('Body', 'Eye', 'Lid') and not bare)
    return c, a, (ox, oy)


def seen(got, k):
    """With the game's dark line round it and turned as on the road, `k` px for one stage px; and where its foot line and its front are."""
    c, a, _ = got
    im = carded(c, a, LINE * HIGH / TALL).transpose(Image.FLIP_LEFT_RIGHT)
    z = k * TALL / HIGH
    return im.convert('RGBa').resize((round(im.width * z), round(im.height * z)), Image.LANCZOS).convert('RGBA')


FULL = dict(bend=(0, -22, -34, -30, -26, -24), wide=(1, .92, 2.3, 3.3, 2.6, .8, .62), long=74, tight=1, sore=.90, folds=3)
HALF = dict(bend=(0, 0, -30, -70, -92, -100), wide=(1, 1.1, 1.4, 1.6, 1.2, .7, .62), long=66, sore=.88)
HORN = dict(bend=(0, 0, 2, 4, 2), wide=(1, .86, .72, .8, 1.1, 2.0), long=62, horn=True, sore=.74)
MOMENTS = {
    'stands': dict(trunk=REST),
    'step': dict(trunk=REST, walk=12, head=2),
    'step back': dict(trunk=REST, walk=-12, head=-2),
    'breathes in': dict(trunk={**HALF, 'way': 40}, face=1, head=-14, ears=14, pitch=-3),
    'full': dict(trunk={**FULL, 'way': 10}, face=1, head=-14, ears=30, pitch=-4),
    'bursts': dict(trunk={**HORN, 'way': 6}, face=2, head=12, ears=20, pitch=2),
    'knocked round': dict(trunk={**HORN, 'way': 0}, face=2, nod=-1, rear=22, ears=30, dangle=(-26, -8)),
    'turns 1': dict(trunk={**HORN, 'way': 20}, face=2, nod=.55, rear=6),
    'turns 2': dict(trunk={**HORN, 'way': 60}, face=2, nod=-.25, rear=12, dangle=(-10, 0)),
    'turns 3': dict(trunk={**HORN, 'way': 20}, face=2, nod=-.75, rear=18, ears=20, dangle=(-20, -5)),
    'turned': dict(trunk={**HORN, 'way': -10}, face=2, nod=-1, ears=10),
    'puzzled': dict(trunk=dict(bend=(0, -20, -60, -110, -150, -170), wide=REST['wide'], way=50, long=52), face=3, head=3),
}


ROLLED = dict(bend=(0, -8, -58, -128, -205, -285), wide=(1, .95, .84, .74, .66, .62, .64), way=72, long=50, sore=.80, folds=7)


def face(f, sheet, out):
    """Its head alone for the bar and the map, as climb_cards.py makes the others: 400 x 400, a line round it, looking as on the road."""
    from climb_ink import rim
    c, a, _ = stood(f, sheet, trunk=ROLLED, shut=[p['name'] for p in f['parts'] if p.get('on') != 'head' and p['joint'] != 'Head'] + ['far tusk'])
    im = Image.fromarray(np.dstack([(np.clip(np.where(a[..., None] > 1e-4, c / np.maximum(a, 1e-4)[..., None], 0), 0, 1) * 255 + .5).astype('uint8'), (a * 255 + .5).astype('uint8')]), 'RGBA')
    im = im.crop(im.getbbox()).transpose(Image.FLIP_LEFT_RIGHT)
    # the mane is drawn in, or little of the face is left at 32 px
    a, b = round(im.height * .17), round(im.height * .28)
    on = Image.new('RGBA', (im.width, im.height - round((b - a) * .7)))
    mid = im.crop((0, a, im.width, b)).resize((im.width, on.height - im.height + b - a), Image.HAMMING)
    for q, y in ((im.crop((0, 0, im.width, a)), 0), (mid, a), (im.crop((0, b, im.width, im.height)), a + mid.height)):
        on.paste(q, (0, y))
    im = on
    k = 2 * 376 / max(im.size)
    im = rim(im.convert('RGBa').resize((round(im.width * k), round(im.height * k)), Image.LANCZOS).convert('RGBA'), 16)
    im = im.crop(im.getbbox())
    im = im.convert('RGBa').resize((round(im.width / 2), round(im.height / 2)), Image.LANCZOS).convert('RGBA')
    on = Image.new('RGBA', (400, 400))
    on.paste(im, ((400 - im.width) // 2, (400 - im.height) // 2))
    on.save(out, quality=95, method=6)


def look(folder, src=ART, book=BOOK):
    """mammoth_big1.png and on: every moment large; mammoth_road.png: as large as on a 1920 x 1080 screen, beside small ones."""
    f = json.load(open(book, encoding='utf-8'))['mon_cut_mammoth']
    sheet = Image.open(f'{src}mon_cut_mammoth_parts@2x.webp').convert('RGBA')
    dark = (44, 58, 86)
    names = list(MOMENTS)
    with ProcessPoolExecutor(4) as pool:
        got = list(pool.map(stood_, [f] * len(names), [sheet] * len(names), names))
    cell = (650, 520)
    wide = 4
    page = Image.new('RGB', (cell[0] * wide, cell[1] * math.ceil(len(names) / wide)), dark)
    kid = Image.open(ART + 'mini_cut_tadpole@2x.webp').convert('RGBA')
    for i, g in enumerate(got):
        x, y = i % wide * cell[0], i // wide * cell[1]
        foot = y + cell[1] - 26
        ImageDraw.Draw(page).rectangle((x, foot - 26, x + cell[0], y + cell[1]), fill=(74, 92, 122))
        q = seen(g, .96)
        z = .96 * TALL / HIGH
        page.paste(q, (x + cell[0] - 10 - q.width + round(260 * z) - 16, foot - round((520 + HIGH - PAD) * z)), q)
        for im, h, at in ((kid, 92, 470), (kid, 92, 530), (kid, 92, 385)):
            s = im.resize((round(im.width * h * .96 / im.height), round(h * .96)), Image.LANCZOS)
            page.paste(s, (x + at, foot - s.height + (at % 7)), s)
    page.save(f'{folder}/mammoth_road.png')
    for n in range(0, len(got), 4):
        page = Image.new('RGB', (2400, 1640), dark)
        for i, g in enumerate(got[n:n + 4]):
            q = seen(g, 2.0)
            q = q.crop(q.getbbox())
            z = min(1, 1180 / q.width, 800 / q.height)
            q = q.resize((round(q.width * z), round(q.height * z)), Image.LANCZOS)
            page.paste(q, (i % 2 * 1200 + 10, i // 2 * 820 + 810 - q.height), q)
        page.save(f'{folder}/mammoth_big{n // 4 + 1}.png')


def stood_(f, sheet, name):
    return stood(f, sheet, **MOMENTS[name])


if __name__ == '__main__':
    word = sys.argv[1] if len(sys.argv) > 1 else ''
    if word == 'look':
        look(sys.argv[2])
    elif word == 'try':
        to = sys.argv[2].rstrip('/') + '/'
        made(to, to + 'foes.json')
        look(to, to, to + 'foes.json')
    else:
        made()
