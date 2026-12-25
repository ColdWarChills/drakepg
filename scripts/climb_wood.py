#!/usr/bin/env python3
"""The wood and the fen the heroes' road goes through, drawn in ink and flat colour (2026-12-25, his "it looks like it's a 5 year old kindergarden
project"; the day before they were bare sheets of card). Three rows of trees: the farthest a flat shape without a line, each nearer row darker, with
more in it (bark, knots, moss, ivy, broken boughs) and with a line round it that is thicker and darker. Then what hangs into the picture from above,
the plants and things at the road's edge, the two gates the giants stand before, and the road itself. The colours are quiet since the evening of that
day (his "still very mobiley, maybe slightly too childish"): grey-green and brown wood, a dull earth road, few leaves, so that the heroes are the only
strong colour in the fight. Drawn by hand here on the table of scripts/climb_cut.py; the line round everything and its light come last, from
scripts/climb_ink.py.

  python scripts/climb_wood.py                 all of it into src/assets/art, a minute (then run unity_art.py)
  python scripts/climb_wood.py some gate fern  only the keys with these words in them
  python scripts/climb_wood.py look <folder>   everything side by side, from the pictures that are there

What it makes (Game/Fx/RoadStage.cs has the rows, Resources/Fx/PaperRoad.shader lays the road):
  cut_wood_far_1 to 5, _mid_, _near_    the bare trees          cut_wood_top_1 to 3, cut_fen_top_1, _2     what hangs in from above
  cut_fen_far_1, _2, _mid_, _near_ 1-3  the willows             cut_wood_gate, cut_fen_gate                the gates
  cut_wood_fern_ bush_ grass_ stump rocks_ log fence mark, cut_fen_reeds_ tails_ grass_ stump post_ log    at the road's edge
  cut_wood_road, cut_fen_road           the road and the ground under it, on which the row of blocks lies: four strips
"""
import math
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, bough, curve, hexed, ink, leaf, mix, oval, strip, turned  # noqa: E402
from climb_ink import inked, shift  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
INK = "1a1322"
# The rows' colours: the trunk, its lit plane, the light on that; its line. Far, middle, near.
# Greyed since the evening of 2026-12-25 (his "still very mobiley, maybe slightly too childish"): no blue, violet or pink wood, the figures are the colour.
WOOD = {"far": ["42605f"], "mid": ["2a3f45", "35505a", "456068"], "near": ["2b2634", "3b3344", "544a5b"]}
FEN = {"far": ["355853"], "mid": ["284344", "365452", "476763"], "near": ["2b2f39", "3b424a", "535d5e"]}
LINE = {"far": (0, INK), "mid": (1.5, "17252c"), "near": (2.5, INK)}
# What grows on them: ivy and vines, the moss, the last leaves in the twigs.
IVY, IVY_MID, MOSS, MOSS_MID, LAST = ["28483f", "355a49", "4a7053"], ["2c4a4c", "365856"], "4d6345", "3f5f56", ["6b3a3c", "55303a"]


def shade(c, f=.68):
    """The same colour on its shadow side: darker and a little more violet."""
    return hexed(ink(c) * np.array([f, f * .96, f * 1.10]))


def light(c, f=.20):
    return hexed(mix(ink(c), ink("fff0d2"), f))


class Drawing(Table):
    """The table with ink: every shape has a line round it, a shadow side at its lower left and a light edge at its upper right, both with hard
    edges. All measures in design px."""
    line_ink = INK

    def _cut(self, polys, line, pad):
        q = [np.asarray(p, float) * self.k for p in polys]
        lo = np.floor(np.min([p.min(0) for p in q], 0)).astype(int) - pad
        hi = np.ceil(np.max([p.max(0) for p in q], 0)).astype(int) + pad
        lo, hi = np.maximum(lo, 0), np.minimum(hi, (self.W, self.H))
        if (hi <= lo).any():
            return None
        n = np.prod(hi - lo)
        ss = 4 if n < 6e5 else 3 if n < 2.4e6 else 2
        out = []
        for width in (0, line):
            im = Image.new("L", tuple((hi - lo) * ss), 0)
            d = ImageDraw.Draw(im)
            for p in q:
                v = [tuple(a) for a in (p - lo) * ss]
                d.polygon(v, fill=255)
                if width:
                    w = 2 * width * self.k * ss
                    d.line(v + v[:2], fill=255, width=max(1, round(w)), joint="curve")
            out.append(np.asarray(im.reduce(ss), np.float32) / 255)
            if not line:
                out.append(out[0])
                break
        return out[0], out[1], lo[0], lo[1]

    def _over(self, s, m, col):
        a, m3 = self.a[s][..., None], m[..., None]
        out = m3 + a * (1 - m3)
        self.c[s] = np.where(out > 1e-4, (col * m3 + self.c[s] * a * (1 - m3)) / np.maximum(out, 1e-4), 0)
        self.a[s] = out[..., 0]

    def put(self, polys, colour, line=1.4, side=0, lit=0, dark=None, bright=None, edge=None, inside=None, on=False):
        """`polys`: shapes that make one piece. `side`, `lit`: how wide its shadow side and its light edge are. `on`: only where something lies already."""
        polys = polys if isinstance(polys, list) else [polys]
        got = self._cut(polys, line, int(3 + (line + max(side, lit)) * self.k * 1.1))
        if got is None:
            return
        m, l, x, y = got
        s = np.s_[y:y + m.shape[0], x:x + m.shape[1]]
        if inside is not None:
            m, l = m * inside[s], l * inside[s]
        if on:
            m, l = m * self.a[s], l * self.a[s]
        if line:
            self._over(s, l, ink(edge or self.line_ink))
        col = np.broadcast_to(ink(colour), m.shape + (3,)).copy()
        if side:
            d = max(1, round(side * self.k * .72))
            sh = (1 - shift(m, d, -d))[..., None]
            col = col * (1 - sh) + ink(dark or shade(colour)) * sh
        if lit:
            d = max(1, round(lit * self.k * .72))
            up = (1 - shift(m, -d, d))[..., None]
            if side:
                up = up * (1 - sh)
            col = col * (1 - up) + ink(bright or light(colour)) * up
        self._over(s, m, col)

    def stroke(self, pts, wide=1.3, colour=None, on=True, inside=None, taper=True):
        """A line of the pen, thin at both ends."""
        self.put(strip(pts, [wide * .3, wide, wide * .9, wide * .25] if taper else [wide, wide], 8), colour or self.line_ink, line=0, on=on, inside=inside)


def done(t, wide=2.5, colour=INK, shadow=0, side=5):
    """The last step for everything that stands on its own: the ink round it (scripts/climb_ink.py)."""
    if not wide:
        return t.picture()
    return inked(t.picture(), wide=0, edge=wide * t.k, shade=shadow, side=side * t.k, light=0, lit=1, ink=ink(colour))


def ground(t, foot):
    """What lies over the ground: everything that stands is cut off level there."""
    over = np.zeros((t.H, t.W), np.float32)
    over[:int(foot * t.k)] = 1
    return over


class Limb:
    """A bough: its shape with its twigs, and places on it: `t` along its way, `u` across it (-.5 its left edge, .5 its right one going up)."""
    def __init__(self, pts, widths, twigs=()):
        self.polys = bough(pts, widths, twigs)
        self.c = curve(pts, 16, closed=False)
        self.w = np.interp(np.linspace(0, len(widths) - 1, len(self.c)), np.arange(len(widths)), widths)
        d = np.gradient(self.c, axis=0)
        self.d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        self.tips = [p[len(p) // 2] for p in self.polys]

    def at(self, t, u=0):
        i = min(len(self.c) - 1, max(0, int(t * (len(self.c) - 1))))
        d = self.d[i]
        return self.c[i] + np.array([-d[1], d[0]]) * self.w[i] * u

    def turn(self, t):
        d = self.d[min(len(self.c) - 1, int(t * (len(self.c) - 1)))]
        return math.degrees(math.atan2(d[1], d[0])) + 90


def bark(t, l, rnd, n, a=.04, b=.72, wide=1.3, colour=None):
    """Lines along the bough, and a few short ones across it."""
    for i in range(n):
        u, t0 = -.36 + .74 * (i + rnd.uniform(.2, .8)) / n, rnd.uniform(a, b - .14)
        t1 = min(b, t0 + rnd.uniform(.12, .30))
        if l.w[int((t0 + t1) / 2 * (len(l.c) - 1))] < 9:
            continue
        t.stroke([l.at(t0 + (t1 - t0) * f, u + rnd.uniform(-.035, .035)) for f in (0, .3, .62, 1)], wide * rnd.uniform(.8, 1.2), colour)


def knot(t, x, y, r, tone, hole=None, turn=0):
    """Where a bough once was: rings of wood round a dark spot."""
    for f, c in ((1, tone), (.58, hole or shade(tone, .55))):
        t.put(turned(oval(0, 0, r * .72 * f, r * f, 30, .10, int(x)), turn, to=(x, y)), c, line=1.3 if f == 1 else 1, lit=1.2 if f == 1 else 0)


def stub(t, l, at, side, long, thick, tone, wood):
    """A bough that broke off: a short thick piece with the pale wood seen at its end."""
    p, a = l.at(at, side * .34), math.radians(l.turn(at) - 90 + side * 58)
    e = p + np.array([math.cos(a), math.sin(a)]) * long
    t.put(strip([tuple(p), tuple((p + e) / 2 + np.array([0, 2])), tuple(e)], [thick * 1.35, thick, thick * .94]), tone, line=1.6, side=thick * .26, lit=1.5)
    end = turned(oval(0, 0, thick * .26, thick * .56, 26), math.degrees(a), to=e)
    t.put(end, wood, line=1.5)
    t.put(turned(oval(0, 0, thick * .11, thick * .26, 20), math.degrees(a), to=e), shade(wood, .72), line=0)


def one_leaf(t, x, y, long, wide, turn, colour, line=1.0, bend=.12, rib=True):
    """One leaf with its dark half and its middle line."""
    whole, half = leaf(long, wide, bend)
    t.put(turned(whole, turn, to=(x, y)), shade(colour, .74), line=line)
    t.put(turned(half, turn, to=(x, y)), colour, line=0)
    if rib and long > 13:
        a = turned(np.array([(0, -long * .08), (bend * long * .3, -long * .45), (bend * long * .7, -long * .8)]), turn, to=(x, y))
        t.stroke([tuple(p) for p in a], line * .8)


def ivy(t, l, rnd, a, b, tones, big=13, n=16, drift=.5):
    """A creeper up the bough, leaves to both sides."""
    way = [l.at(a + (b - a) * f, .30 * math.sin(f * 7 + a * 9) * drift * 2) for f in np.linspace(0, 1, 9)]
    t.stroke(way, 2.2, shade(tones[0], .5), taper=False, on=False)
    c = curve(way, 8, closed=False)
    for i in range(n):
        p, s = c[int((i + .5) / n * (len(c) - 1))], -1 if i % 2 else 1
        if rnd.random() < .16:
            continue
        r = big * rnd.uniform(.62, 1.25) * (1.1 - .4 * i / n)
        p = p + rnd.uniform(-3.5, 3.5, 2)
        one_leaf(t, p[0], p[1], r, r * .74, s * rnd.uniform(48, 104) + rnd.uniform(-12, 12), tones[int(rnd.integers(len(tones)))], 1.0, .1 * s)


def vine(t, x, y, long, rnd, tones, sway=8, big=11):
    """It hangs down, leaves on both sides, smaller towards its end."""
    q = [(x, y), (x + sway * .8, y + long * .35), (x - sway * .3, y + long * .7), (x + sway * .4, y + long)]
    t.put(strip(q, [2, 1.8, 1.4, .8], 8), shade(tones[0], .5), line=0)
    c = curve(q, 10, closed=False)
    n = max(3, int(long / 9))
    for i in range(n):
        p, s = c[int((i + .6) / n * (len(c) - 1))], -1 if i % 2 else 1
        r = big * rnd.uniform(.8, 1.1) * (1.1 - .5 * i / n)
        one_leaf(t, p[0], p[1], r, r * .60, 180 - s * rnd.uniform(28, 62), tones[int(rnd.integers(len(tones)))], .9, .1 * s, rib=False)


def moss(t, a, b, deep, colour, rnd, line=1.2):
    """A cushion of moss from `a` to `b` along the upper side of something; it hangs over in rags."""
    a, b = np.array(a, float), np.array(b, float)
    long = np.linalg.norm(b - a)
    n = max(2, int(long / 13))
    top = [tuple(a + (b - a) * f + np.array([0, -deep * .42 * math.sin(math.pi * f)])) for f in np.linspace(0, 1, 7)]
    low = []
    for i in range(n, 0, -1):
        d0 = rnd.uniform(.35, 1.0)
        for f, d in ((i / n, .16), ((i - .28) / n, d0 * .86), ((i - .68) / n, d0)):
            low.append(tuple(a + (b - a) * f + np.array([0, deep * d * math.sin(math.pi * min(.93, max(.07, f))) ** .5])))
    t.put(curve(top + low, 5), colour, line=line, side=deep * .22, lit=1.4)


def blades(t, x, foot, n, high, spread, tones, rnd, wide=4.2, line=1.0, bend=.35, clip=None):
    """A tuft of grass."""
    for j in range(n):
        u = (j * 5 % n + .5) / n * 2 - 1 if n % 5 else (j + .5) / n * 2 - 1
        h = high * rnd.uniform(.62, 1.04) * (1 - .30 * abs(u))
        q = [(x + u * spread * .34, foot + 2), (x + u * spread * .55, foot - h * .55), (x + u * spread * (.8 + bend) + rnd.uniform(-2, 2), foot - h * (1 - .18 * abs(u)))]
        t.put(strip(q, [wide, wide * .8, .7], 7), tones[int(rnd.integers(len(tones)))], line=line, side=wide * .32, inside=clip)


def leaves(t, x, y, rx, ry, rnd, tones, big=22, line=1.2, inside=None, up=0):
    """A clump of leaves in three storeys, every storey one piece of ink, nearer the light and brighter than the one under it."""
    for s, (f, dx, dy) in enumerate(((1, 0, 0), (.72, .10, -.14), (.44, .20, -.28))):
        if s >= len(tones):
            break
        ps, a, b = [oval(x + dx * rx, y + dy * ry, rx * f * .80, ry * f * .78, 40)], rx * f, ry * f
        n = max(7, int((a + b) * 2.9 / big))
        for ring, k in ((1, 1), (.62, .7)):
            for i in range(int(n * k)):
                w = (i + rnd.uniform(.25, .75)) / int(n * k) * 2 * math.pi
                px, py = x + dx * rx + math.cos(w) * a * ring * .72, y + dy * ry + math.sin(w) * b * ring * .70
                g = big * rnd.uniform(.85, 1.2) * (1 - .16 * s)
                way = math.degrees(math.atan2(math.sin(w) * 1.0 - up, math.cos(w))) + 90 + rnd.uniform(-16, 16)
                whole = turned(leaf(g, g * .50, rnd.uniform(-.12, .12))[0], way, to=(px, py))
                ps.append(whole)
        t.put(ps, tones[s], line=line, side=big * .20, lit=big * .07, inside=inside)
        # A few of its leaves show their edges.
        for i in range(int(n * .7)):
            w, q = rnd.uniform(0, 2 * math.pi), rnd.uniform(.15, .62)
            p = (x + dx * rx + math.cos(w) * a * q, y + dy * ry + math.sin(w) * b * q)
            way = math.degrees(math.atan2(math.sin(w) - up, math.cos(w))) + 90
            e = turned(np.array([(-big * .17, -big * .10), (0, -big * .46), (big * .17, -big * .12)]), way, to=p)
            t.stroke([tuple(v) for v in e], line * .85, shade(tones[s], .55), inside=inside)


# --- The wood's trees ---

def rooted(q, foot):
    """What begins on the ground goes on a little under it."""
    (x0, y0), (x1, _) = q[0], q[1]
    return [(x0 + (x0 - x1) * .2, y0 + 16)] + q[1:] if abs(y0 - foot) < .5 else q


def roots(x, foot, w, h, many):
    """Roots that grip the ground: (how far out they begin, how far they reach, how high up, how thick), shares of the picture."""
    return [strip([(x + a * .30 * w, foot - c * h * 1.7), (x + (a * .92 + (b - a) * .06) * w, foot - c * h * .74), (x + (a + (b - a) * .50) * w, foot - c * h * .20), (x + (a + (b - a) * .80) * w, foot - 3), (x + b * w, foot + 7)],
                  [thick * w * .5, thick * w * .86, thick * w * .60, thick * w * .34, 3]) for a, b, c, thick in many]


TREES = {
    0: dict(main=[([(-.10, 0), (-.05, .16), (-.03, .34), (-.13, .56), (-.27, .74), (-.40, .92)], [.20, .13, .115, .075, .045, .007],
                   ((.60, 1, .24, .045, .22), (.74, -1, .15, .034, .1), (.84, 1, .13, .028, .25))),
                  ([(.10, 0), (.05, .16), (.03, .34), (.11, .54), (.24, .70), (.42, .84)], [.20, .13, .115, .080, .048, .007],
                   ((.58, -1, .30, .05, .2), (.72, 1, .14, .034, .1), (.84, -1, .15, .028, .25)))],
            face=[([(.13, 0), (.045, .10), (0, .30), (-.07, .50), (-.17, .64), (-.25, .80)], [.05, .085, .07, .045, .026, .007])],
            shine=[([(-.12, 0), (-.03, .10), (.015, .26), (.07, .42), (.15, .56), (.22, .64)], [.03, .045, .04, .028, .018, .007])],
            roots=[(-.10, -.40, .13, .10), (.09, .40, .12, .10), (-.03, -.20, .07, .07), (.02, .17, .06, .07)],
            knots=[(1, .30, .12, 11)], stubs=[(0, .40, -1, 24, 15)], ivy=(0, .02, .62), moss=[(1, .66, .86)], vines=[(0, .78, 52), (1, .70, 74)]),
    1: dict(main=[([(-.08, 0), (0, .18), (.05, .38), (.01, .60), (-.05, .80), (-.03, .985)], [.24, .125, .105, .08, .05, .007],
                   ((.36, 1, .30, .052, .22), (.48, -1, .34, .052, .18), (.62, 1, .24, .04, .2), (.72, -1, .20, .034, .2), (.84, 1, .12, .026, .2))),
                  ([(.14, 0), (.05, .08), (.02, .2)], [.05, .09, .06], ())],
            face=[([(.05, 0), (.045, .16), (.075, .36), (.035, .56), (-.01, .72)], [.09, .055, .05, .032, .007])],
            shine=[([(.08, .05), (.075, .16), (.095, .32)], [.02, .022, .006])],
            roots=[(-.09, -.38, .12, .10), (.09, .34, .11, .09), (0, .14, .06, .08), (-.05, -.18, .06, .07)],
            knots=[(0, .42, -.05, 12)], stubs=[(0, .26, 1, 26, 17)], ivy=(0, .30, .80), moss=[], vines=[(0, .66, 60)]),
    2: dict(main=[([(-.16, 0), (-.10, .14), (-.09, .32), (-.20, .50), (-.36, .60), (-.47, .72)], [.16, .16, .17, .11, .06, .007],
                   ((.62, 1, .26, .05, .22), (.80, 1, .16, .035, .2))),
                  ([(.16, 0), (.10, .14), (.08, .32), (.16, .52), (.30, .66), (.44, .70)], [.16, .16, .17, .11, .06, .007],
                   ((.60, -1, .30, .052, .2), (.78, -1, .18, .036, .2))),
                  ([(0, 0), (0, .24), (-.03, .46), (.03, .70), (0, .94)], [.26, .22, .13, .07, .007], ((.62, -1, .18, .04, .2), (.74, 1, .16, .034, .2)))],
            face=[([(.20, 0), (.10, .12), (.02, .32), (-.09, .48), (-.22, .57)], [.05, .10, .085, .055, .007])],
            shine=[([(.15, .03), (.105, .13), (.045, .30), (-.05, .45)], [.02, .034, .030, .006])],
            roots=[(-.16, -.47, .13, .11), (.16, .47, .12, .11), (-.06, -.26, .08, .09), (.05, .24, .07, .09)],
            hole=(-.03, .22, .058, .062), knots=[(1, .52, .1, 11)], stubs=[(0, .30, -1, 26, 20)], ivy=(1, .02, .55), moss=[(0, .62, .86), (1, .70, .9)], vines=[(0, .84, 78), (1, .88, 60)]),
    3: dict(main=[([(-.06, 0), (-.08, .20), (-.16, .44), (-.21, .68), (-.31, .90)], [.15, .085, .066, .046, .007],
                   ((.46, -1, .20, .036, .25), (.62, 1, .17, .032, .2), (.80, -1, .12, .024, .2))),
                  ([(.09, 0), (.07, .18), (.13, .42), (.24, .66), (.22, .97)], [.15, .09, .07, .048, .007],
                   ((.50, 1, .20, .036, .22), (.66, -1, .19, .034, .2), (.82, 1, .12, .024, .2)))],
            face=[([(.12, 0), (.095, .16), (.155, .40), (.25, .61)], [.07, .045, .034, .007]), ([(-.03, 0), (-.06, .18), (-.14, .42)], [.05, .034, .007])],
            shine=[],
            roots=[(-.07, -.34, .10, .08), (.10, .38, .10, .08), (0, .06, .05, .08), (-.02, -.15, .05, .06)],
            knots=[(0, .34, 0, 9)], stubs=[(1, .30, 1, 22, 13)], ivy=(1, .02, .66), moss=[], vines=[(0, .70, 58)]),
    4: dict(trunk=[(-.20, -.04), (-.13, .10), (-.105, .30), (-.13, .52), (-.095, .47), (-.075, .455), (-.045, .60), (-.02, .52), (.0, .48), (.05, .555), (.085, .46), (.105, .30), (.13, .10), (.20, -.04)],
            main=[([(.05, .16), (.12, .33), (.25, .47), (.38, .55), (.45, .73)], [.11, .09, .062, .042, .007], ((.42, -1, .20, .036, .2), (.60, 1, .16, .032, .2), (.78, -1, .12, .024, .2))),
                  ([(-.04, .12), (-.12, .27), (-.25, .37), (-.33, .52)], [.09, .066, .042, .007], ((.55, -1, .14, .03, .2), (.74, 1, .12, .024, .2)))],
            face=[([(.17, 0), (.085, .12), (.045, .28), (.055, .47)], [.05, .085, .066, .007])],
            shine=[([(.10, .10), (.075, .22), (.078, .38)], [.014, .026, .006])],
            roots=[(-.13, -.44, .13, .11), (.13, .42, .12, .11), (.01, .18, .06, .09), (-.05, -.22, .06, .08)],
            knots=[], hollow=(-.035, .27, .040, .070), stubs=[], ivy=(0, .10, .60), moss=[(1, .50, .80)], vines=[(0, .74, 62)]),
}


def tree(kind, row):
    """A bare old tree. Its foot stands at the bottom, in the middle of the picture. Places are shares of its width and height, from the foot up."""
    w, h, far, near = 300, 420, row == "far", row == "near"
    tones, (line, edge), spec = WOOD[row], LINE[row], TREES[kind]
    t, x, b, rnd = Drawing(w, h, 3 if near else 2), w / 2, h - 4, np.random.default_rng(40 + kind)
    t.line_ink = edge
    over = ground(t, b)

    def at(q):
        return rooted([(x + a * w, b - c * h) for a, c in q], b)

    def limb(q, wide, twigs=()):
        return Limb(at(q), [w * v for v in wide], [(f, side, h * long, w * thick, up) for f, side, long, thick, up in twigs])
    main = [limb(*m) for m in spec["main"]]
    whole = sum((m.polys for m in main), []) + roots(x, b, w, h, spec["roots"])
    if "trunk" in spec:
        whole.append(np.array(at([spec["trunk"][0]] + spec["trunk"][1:])))
    if far:
        t.put(whole, tones[0], line=0, inside=over)
        return done(t, 0)
    in_ = 1.5 if near else 1.0
    leaf_ = IVY[:2] if near else IVY_MID
    # Its own leaves and vines hang behind the boughs and before them.
    for n, (i, f, long) in enumerate(spec["vines"]):
        if near or n == 0:
            p = main[i].at(f, 0)
            vine(t, p[0], p[1], long, rnd, leaf_, 7 * (-1) ** n, 12 if near else 10)
    t.put(whole, tones[0], line=line * .4, side=w * .028, lit=1.4, dark=shade(tones[0], .74), bright=tones[1], inside=over)
    for q, wide in spec["face"]:
        t.put(limb(q, wide).polys, tones[1], line=in_ * .7, side=3, dark=shade(tones[1], .86), edge=shade(tones[0], .62), inside=over, on=True)
    for q, wide in spec["shine"]:
        t.put(limb(q, wide).polys, tones[2], line=0, inside=over, on=True)
    if "trunk" in spec:
        # The splintered end: the torn wood.
        for a, c, e, g in ((-.115, .40, -.125, .50), (-.045, .44, -.045, .575), (.045, .42, .05, .535)):
            t.put(np.array([(x + (a - .016) * w, b - c * h), (x + e * w, b - g * h), (x + (a + .020) * w, b - c * h)]), tones[2], line=0, on=True)
    # Creases between the roots, and the bark.
    for a, e, c, _ in spec["roots"]:
        t.stroke([(x + (a * .5 + e * .1) * w, b - c * h * 1.5), (x + (a * .7 + e * .2) * w, b - c * h * .7), (x + (a * .5 + e * .42) * w, b - 6)], in_ * 1.1, inside=over)
    for m in main:
        bark(t, m, rnd, 7 if near else 4, wide=in_)
        if near:
            bark(t, m, rnd, 4, .05, .5, 1.6, tones[2])
    for i, f, u, r in spec["knots"]:
        p = main[i].at(f, u)
        knot(t, p[0], p[1], r if near else r * .8, tones[1], turn=main[i].turn(f))
    for name, seen in (("hole", not near), ("hollow", near)):
        if name in spec and seen:
            a, c, rx, ry = spec[name]
            t.put(oval(x + a * w, b - c * h, rx * w * 1.30, ry * h * .78, 40, .10, 3), tones[1], line=in_, lit=1.6)
            t.put(oval(x + a * w - 1, b - c * h + 1.5, rx * w * .92, ry * h * .56, 40, .10, 3), hexed(mix(ink(tones[0]), ink("0c0a18"), .72)), line=in_ * .8)
    for i, f, side, long, thick in spec["stubs"]:
        stub(t, main[i], f, side, long, thick, tones[0], tones[2] if not near else "857273")
    for i, a, c in spec["moss"]:
        lift = -main[i].w[int((a + c) / 2 * (len(main[i].c) - 1))] * .36
        moss(t, main[i].at(a) + (0, lift), main[i].at(c) + (0, lift * .8), 11 if near else 9, MOSS if near else MOSS_MID, rnd)
    if near:
        i, a, c = spec["ivy"]
        ivy(t, main[i], rnd, a, c, IVY, 14, 26)
        # The last leaves, at the ends of a few twigs: few and dull, or the wood is a children's picture book.
        for m in main:
            for q in m.polys[1:4]:
                mid = (q[:len(q) // 2] + q[::-1][:len(q) // 2]) / 2
                for j, f in enumerate((.52, .70, .84, .97)):
                    if rnd.random() < .66:
                        continue
                    p, s = mid[int(f * (len(mid) - 1))], -1 if j % 2 else 1
                    one_leaf(t, p[0], p[1], rnd.uniform(12, 18), rnd.uniform(7, 9), s * rnd.uniform(50, 130), LAST[int(rnd.integers(2))], 1.0)
    return done(t, line, edge)


def mound(t, x, foot, wide, tones, rnd, high=15):
    """An island with sedge on it, under a willow."""
    out = [(x - wide, foot + 6), (x - wide * .86, foot - high * .35), (x - wide * .4, foot - high), (x + wide * .3, foot - high * .9), (x + wide * .84, foot - high * .4), (x + wide, foot + 6)]
    t.put(curve(out, 8), tones[0], line=1.2, side=5)
    for u in (-.80, -.52, -.31, .06, .36, .60, .86):
        u += rnd.uniform(-.07, .07)
        blades(t, x + u * wide, foot - high * .8 * math.cos(u * 1.3) ** 2 + 3, 6, rnd.uniform(12, 28), 13, tones, rnd, 4, .9)


# --- The fen's willows ---

def strands(t, cx, cy, rx, long, n, tone, rnd, line, edge, rib=True, tip=.34, plain=False):
    """A curtain of hanging twigs with their leaves: the ones behind first, a shade darker, then the ones before them with gaps between."""
    n = max(5, int(n * 1.25))
    for deep in ((1, 0) if rib else (0,)):
        ps, ways = [], []
        for i in range(9):
            a = math.pi * (1 + (i + .5) / 9)
            ps.append(oval(cx + math.cos(a) * rx * .62, cy + math.sin(a) * rx * .20, rx * .40, rx * .27, 24))
            if rib:
                ps.append(turned(leaf(rx * .34, rx * .15, rnd.uniform(-.2, .2))[0], math.degrees(a) + 90 + (40 if i > 4 else -40) + rnd.uniform(-20, 20), to=(cx + math.cos(a) * rx * .84, cy + math.sin(a) * rx * .34)))
        for i in range(n):
            u = (i + (0 if deep else .5)) / n * 2 - 1
            hang = long * (1 - tip * abs(u) ** 1.8) * (rnd.uniform(.80, 1.12) if deep else rnd.uniform(.52, 1.02))
            px, py = cx + u * rx * .94, cy - rx * .10 * (1 - u * u)
            way = [(px, py - 3), (px + u * 10, py + hang * .5), (px + u * 6 + rnd.uniform(-6, 6), py + hang)]
            ps.append(strip(way, [rx * 2.1 / n, rx * .62 / n, rx * .24 / n, .8] if rib else [rx * 2.2 / n, rx * 1.1 / n, rx * .5 / n, 1.2]))
            ways.append(way)
            if rib:
                c = curve(way, 12, closed=False)
                # Narrow leaves that stand off to one side and the other by turns, and one that hangs from the end: a twig, not a rope.
                big = min(24, max(11, rx * 3.4 / n))
                many = max(3, int(hang / (big * .62)))
                for j in range(many):
                    f = .20 + .74 * j / (many - 1)
                    p, side = c[int(f * (len(c) - 1))], 1 if (i + j) % 2 else -1
                    ps.append(turned(leaf(big * (1.15 - .35 * f), big * (.40 - .08 * f), .16 * side)[0], 180 - side * (44 - 14 * f), to=p))
                ps.append(turned(leaf(big * 1.05, big * .34, .1)[0], 180, to=(c[-1][0], c[-1][1] - big * .3)))
        t.put(ps, shade(tone, .72) if deep else tone, line=line, side=0 if deep else rx * .07, lit=0 if deep or plain else 1.3, dark=shade(tone, .80), edge=edge)
    if rib:
        for way in ways:
            c = curve(way, 12, closed=False)
            a = rnd.uniform(.04, .2)
            t.stroke([tuple(c[int(f * (len(c) - 1))]) for f in (a, a + .16, a + .34, a + .5)], line * .9, shade(tone, .58))


def willow(kind, row):
    """A willow: a bent trunk with roots, and long curtains of leaves."""
    w, h, far, near = 380, 420, row == "far", row == "near"
    tones, (line, edge) = FEN[row], LINE[row]
    edge = "15272b" if row == "mid" else edge
    t, rnd, x, b, side = Drawing(w, h, 3 if near else 2), np.random.default_rng(12 + kind), w / 2, h - 4, -1 if kind % 2 else 1
    t.line_ink = edge
    over = ground(t, b)
    green = {"far": [tones[0]] * 3, "mid": ["2b4c4e", "325756", "3d6560"], "near": ["21403f", "2b514a", "3e6653"]}[row]
    in_ = 1.4 if near else 1.0
    wide = (1, .88, 1.08)[kind % 3]

    def at(q):
        return rooted([(x + side * a * w * wide, b - c * h) for a, c in q], b)

    def curtain(cx, cy, rx, long, n, tone):
        strands(t, x + side * cx * w * wide, b - cy * h, rx * w, long * h, n, green[tone], rnd, 0 if far else in_ * (1.0 if tone else .9), edge, rib=not far)
    curtain(-.31, .68, .14, .46, 6, 0)
    curtain(.31, .62, .14, .42, 6, 0)
    curtain(.00, .82, .20, .40, 8, 0)
    main = [Limb(at([(-.12, 0), (-.05, .14), (.03, .32), (.02, .52), (-.08, .70), (-.20, .82)]), [w * v for v in (.17, .105, .09, .075, .05, .01)], [(.46, -1, h * .26, w * .045, .16), (.70, 1, h * .18, w * .034, .1)]),
            Limb(at([(.07, 0), (.02, .12), (.045, .30), (.10, .50), (.22, .66)]), [w * v for v in (.15, .10, .08, .06, .01)], [(.62, 1, h * .16, w * .036, .1)])]
    whole = sum((m.polys for m in main), []) + roots(x, b, w, h, [(-.10, -.33, .12, .08), (.09, .34, .11, .08), (0, .15, .06, .07), (-.04, -.17, .06, .06)])
    if far:
        t.put(whole, tones[0], line=0, inside=over)
    else:
        t.put(whole, tones[0], line=line * .4, side=w * .024, lit=1.4, dark=shade(tones[0], .74), bright=tones[1], inside=over)
        t.put(Limb(at([(.10, 0), (.035, .12), (.055, .28), (.075, .44)]), [w * v for v in (.04, .05, .042, .006)]).polys, tones[1], line=in_ * .7, edge=shade(tones[0], .62), inside=over, on=True)
        for m in main:
            bark(t, m, rnd, 6 if near else 4, wide=in_)
            if near:
                bark(t, m, rnd, 3, .06, .5, 1.6, tones[2])
        p = main[0].at(.30, 0)
        knot(t, p[0], p[1], 11 if near else 8, tones[1])
        if near:
            moss(t, main[0].at(.10, -.2), main[0].at(.10, -.2) + (w * .10, -6), 10, MOSS, rnd)
    curtain(-.20, .82, .13, .33, 6, 1)
    curtain(.20, .76, .13, .37, 6, 1)
    curtain(.01, .90, .13, .25, 6, 2)
    if not far:
        mound(t, x, b, w * .40, [hexed(ink(green[0]) * .82), green[0], green[1]], rnd)
    return done(t, line, edge)


# --- What hangs in from above, nearest to the eye behind the road: nothing but dark leaves ---

def canopy(kind, place):
    w, h, rnd = 560, 200, np.random.default_rng(70 + kind + 10 * place)
    t = Drawing(w, h, 3)
    t.line_ink = "0c1016"
    if place == 0:
        tones = ["161d28", "1e2934", "2a3841"]
        for x, long in ((90 + 40 * kind, 104), (236 - 30 * kind, 132), (404, 92 + 14 * kind)):
            vine(t, x, 30, long, rnd, tones[1:], 8 * (-1) ** kind, 13)
        for i, x in enumerate(np.linspace(74, w - 74, 6)):
            leaves(t, x + rnd.uniform(-8, 8), 14 + 12 * rnd.random(), 62, 34 + 30 * rnd.random(), rnd, tones, 26, 1.1, up=-.5)
    else:
        tones = ["13242a", "1a3034", "243f3f"]
        for i, x in enumerate(np.linspace(64, w - 64, 6)):
            strands(t, x + rnd.uniform(-14, 14), 0, 46, 64 + 80 * rnd.random(), 5, tones[i % 2], rnd, 1.0, "0a1216", tip=.2, plain=True)
        for x in np.linspace(70, w - 70, 4):
            strands(t, x + rnd.uniform(-10, 10), -6, 54, 38 + 20 * rnd.random(), 6, tones[2], rnd, 1.0, "0a1216", tip=.2, plain=True)
    return done(t, 0)


# --- At the road's edge: as big as they stand there ---

GREEN = ["28473f", "375c49", "4d7354"]
SEDGE = ["274a48", "3a6254", "587a5a"]
WOODEN = ["4d3d41", "66524f", "887161"]


def fern(seed=1, n=9, w=190, h=112):
    """Fronds: a stem and leaflets on both sides, shorter towards the tip, the lower half of each in its own shade."""
    t, rnd, x, b = Drawing(w, h, 3), np.random.default_rng(seed), w / 2, h - 3
    for j, i in enumerate(sorted(range(n), key=lambda i: -abs(i - (n - 1) / 2))):
        u = (i / (n - 1) - .5) * 2
        long, a = (h - 16) * (1 - .10 * abs(u)) * rnd.uniform(.86, 1.0), math.radians(-90 + u * 58)
        p0 = np.array([x + u * w * .05, b])
        p1 = p0 + np.array([math.cos(a), math.sin(a)]) * long * .55
        p2 = p0 + np.array([math.cos(a) * 1.16 + .16 * u, math.sin(a) * (1 - .40 * abs(u)) + .10 * abs(u)]) * long
        c = curve([p0, p1, p2], 24, closed=False)
        d = np.gradient(c, axis=0)
        ps, low, wide = [strip([p0, p1, p2], [2.6, 2.2, 1])], [], long * .20
        for z in range(9):
            f = .20 + .77 * z / 8
            k = int(f * (len(c) - 1))
            big = wide * math.sin(math.pi * (.20 + .74 * f)) ** .8
            for side in (-1, 1):
                q = turned(leaf(big, big * .50, .10 * side)[0], math.degrees(math.atan2(d[k][1], d[k][0])) + 90 + side * 56, to=c[k])
                ps.append(q)
                if side * (1 if u >= 0 else -1) > 0:
                    low.append(q)
        tone = GREEN[min(2, j * 3 // n)]
        t.put(ps, tone, line=1.2)
        t.put(low, shade(tone, .78), line=0)
        t.stroke([tuple(p) for p in (p0, p1, p2)], 1.3)
    return done(t, 1.4)


def bush(tones, seed=1, w=176, h=92):
    """Low and wide, of pointed leaves."""
    rnd, t, x, b = np.random.default_rng(seed), Drawing(w, h, 3), w / 2, h - 3
    over = ground(t, b)
    for i in range(5):
        a = x + (i - 2) * 30
        t.stroke([(a, b), (a + (i - 2) * 5, b - 30), (a + (i - 2) * 9, b - 50)], 3, taper=False, on=False, inside=over)
    leaves(t, x - w * .20, b - 20, w * .24, 30, rnd, tones[:2], 22, 1.3, over, up=.7)
    leaves(t, x + w * .22, b - 18, w * .22, 28, rnd, tones[:2], 22, 1.3, over, up=.7)
    leaves(t, x, b - 32, w * .27, 38, rnd, tones, 24, 1.3, over, up=.7)
    return done(t, 2.2)


def grass(tones, seed=1, w=120, h=84, heads=3, n=15):
    """High grass with a few ears."""
    rnd, t, x, b = np.random.default_rng(seed), Drawing(w, h, 3), w / 2, h - 3
    for i in range(heads):
        u = (i - (heads - 1) / 2) * 1.0
        q = [(x + u * 9, b), (x + u * 15, b - h * .5), (x + u * 24 + 5, b - h * (.90 - .08 * abs(u)))]
        t.put(strip(q, [2.2, 1.8, 1.2]), "7d7255", line=1.0)
        c = curve(q, 20, closed=False)
        for f in np.linspace(.72, 1, 6):
            p = c[int(f * (len(c) - 1))]
            for s in (-1, 1):
                t.put(turned(leaf(9, 4.4, 0)[0], 20 + s * 26, to=p), "958559", line=.9)
    blades(t, x, b, n, h * .78, w * .40, tones, rnd, 5.4, 1.2)
    blades(t, x, b, 7, h * .42, w * .46, tones[-2:], rnd, 5, 1.2)
    return done(t, 1.4)


def reeds(tones, seed=1, w=130, h=132, tails=0):
    """Straight blades; `tails`: cattails among them."""
    rnd, t, x, b = np.random.default_rng(seed), Drawing(w, h, 3), w / 2, h - 3
    n = 11
    for j in range(n):
        u = (j * 4 % n) / (n - 1) * 2 - 1
        long = h * rnd.uniform(.50, .86) * (1 - .20 * abs(u))
        q = [(x + u * w * .22, b), (x + u * w * .27, b - long * .55), (x + u * w * .40 + rnd.uniform(-6, 6), b - long)]
        t.put(strip(q, [7, 6, .8]), tones[j % 3], line=1.3, side=2.2)
    for i in range(tails):
        u = (i - (tails - 1) / 2)
        q = [(x + u * 14, b), (x + u * 19, b - h * .5), (x + u * 24 + 3, b - h * (.95 - .10 * abs(u) - .04 * (i % 2)))]
        t.put(strip(q, [3, 2.6, 1.6]), tones[2], line=1.2)
        c = curve(q, 20, closed=False)
        a, e = c[int(len(c) * .70)], c[int(len(c) * .88)]
        t.put(strip([tuple(a), tuple((a + e) / 2), tuple(e)], [9, 10.5, 8]), "6a4638", line=1.5, side=3, lit=1.6)
    blades(t, x, b, 9, h * .34, w * .44, tones[:2], rnd, 5.4, 1.2)
    return done(t, 1.4)


def stump(place, w=136, h=78):
    """What is left of a felled tree: its rings, bark, roots, moss."""
    rnd, t, x, b = np.random.default_rng(5 + place), Drawing(w, h, 3), w / 2, h - 3
    over, (a, c, e) = ground(t, b), WOODEN if place == 0 else ["3d4a50", "52625f", "7d8a78"]
    body = [np.array([(x - 33, b - 54), (x - 34, b - 26), (x - 46, b + 6), (x + 46, b + 6), (x + 35, b - 26), (x + 33, b - 54)])]
    t.put(body + roots(x, b, w, h, [(-.22, -.46, .28, .13), (.22, .46, .26, .13), (.03, .22, .16, .10), (-.06, -.24, .16, .10)]), a, line=1, side=10, lit=1.6, inside=over)
    l = Limb([(x, b), (x, b - 28), (x, b - 54)], [74, 68, 66])
    bark(t, l, rnd, 11, .02, .92, 1.4)
    t.put(oval(x, b - 54, 34, 10.5, 40, .05, 3), e, line=1.6, side=2)
    for f in (.70, .42, .16):
        t.put(oval(x + 1, b - 54, 34 * f, 10.5 * f, 36, .05, 4), shade(e, .74), line=0)
        t.put(oval(x + 1, b - 54, 34 * f - 1.3, 10.5 * f - 1.1, 36, .05, 4), e, line=0)
    t.stroke([(x + 4, b - 54), (x + 16, b - 50), (x + 26, b - 49)], 1.4)
    moss(t, (x - 38, b - 44), (x - 6, b - 45), 15, MOSS, rnd)
    blades(t, x - 44, b, 6, 24, 16, GREEN if place == 0 else SEDGE, rnd, 4.4, 1.2)
    blades(t, x + 48, b, 5, 18, 12, GREEN if place == 0 else SEDGE, rnd, 4.4, 1.2)
    return done(t, 2.2)


def rock(t, x, y, w, h, tone, rnd, lines=2):
    """One stone: its shape, the plane the light falls on, a crack."""
    n = 9
    a = np.linspace(0, 2 * math.pi, n, endpoint=False) + rnd.uniform(-.16, .16, n)
    r = rnd.uniform(.88, 1.06, n)
    p = np.stack([x + w / 2 * r * np.sign(np.cos(a)) * np.abs(np.cos(a)) ** .72, y - h / 2 + h / 2 * r * np.sign(np.sin(a)) * np.abs(np.sin(a)) ** .72], 1)
    out = curve([tuple(v) for v in p], 4)
    t.put(out, tone, line=1.6, side=w * .13, lit=0)
    top = curve([(x - w * .24, y - h * .80), (x + w * .10, y - h * .93), (x + w * .38, y - h * .66), (x + w * .20, y - h * .52), (x - w * .10, y - h * .60)], 4)
    t.put(top, light(tone, .16), line=0)
    for _ in range(lines):
        a0 = np.array([x + rnd.uniform(-.2, .3) * w, y - h * rnd.uniform(.55, .85)])
        t.stroke([tuple(a0), tuple(a0 + (w * .05, h * .16)), tuple(a0 + (w * .01, h * .34))], 1.2)


def rocks(kind, w=130, h=62):
    """Stones beside the road, moss on the biggest."""
    rnd, t, b = np.random.default_rng(21 + kind), Drawing(w, h, 3), h - 3
    if kind == 0:
        rock(t, 48, b, 66, 50, "64646d", rnd)
        rock(t, 94, b, 46, 30, "565760", rnd, 1)
        rock(t, 17, b, 24, 15, "565760", rnd, 0)
        moss(t, (28, b - 45), (62, b - 47), 13, MOSS, rnd)
    else:
        rock(t, 84, b, 58, 40, "5e5f68", rnd)
        rock(t, 38, b, 50, 27, "696a72", rnd, 1)
        moss(t, (66, b - 35), (96, b - 37), 11, MOSS, rnd)
    blades(t, w * .55, b, 7, 20, 18, GREEN, rnd, 4.2, 1.2)
    blades(t, w * .92, b, 5, 16, 9, GREEN, rnd, 4.2, 1.2)
    return done(t, 2.2)


def log(place, w=216, h=64):
    """A fallen trunk, its rings to the right; in the fen it lies half under."""
    rnd, t, b = np.random.default_rng(31 + place), Drawing(w, h, 3), h - 3
    over, (a, c, e) = ground(t, b), WOODEN if place == 0 else ["3d4a50", "52625f", "7d8a78"]
    y, r = b - 20, 19
    t.put([strip([(16, y + 3), (70, y), (130, y + 1), (184, y - 2)], [28, 36, 37, 38])], a, line=1, side=11, lit=2, inside=over)
    t.put(strip([(66, y - 14), (58, y - 28), (62, y - 40)], [12, 9, 7]), a, line=1.4, side=3, lit=1.2)
    t.put(oval(62.4, y - 40, 4, 2, 20), e, line=1.2)
    l = Limb([(18, y + 2), (90, y), (178, y - 1)], [30, 36, 38])
    bark(t, l, rnd, 9, .04, .96, 1.4)
    bark(t, l, rnd, 5, .1, .9, 1.4)
    t.put(oval(184, y - 2, 10, r, 40, .04, 2), e, line=1.6, side=2)
    for f in (.66, .32):
        t.put(oval(184, y - 2, 10 * f, r * f, 30, .04, 3), shade(e, .74), line=0)
        t.put(oval(184, y - 2, 10 * f - 1.1, r * f - 1.3, 30, .04, 3), e, line=0)
    moss(t, (88, y - 17), (146, y - 18), 15, MOSS, rnd)
    tones = GREEN if place == 0 else SEDGE
    for x, n, high in ((14, 7, 26), (118, 7, 17), (200, 7, 22)):
        blades(t, x, b, n, high, 15, tones, rnd, 4.4, 1.2)
    return done(t, 2.2)


def board(t, a, b, wide, tone, rnd, nails=()):
    """A plank from `a` to `b`, its ends cut askew, two lines of grain."""
    a, b = np.array(a, float), np.array(b, float)
    d = (b - a) / np.linalg.norm(b - a)
    s = np.array([-d[1], d[0]]) * wide / 2
    k = rnd.uniform(-.25, .25, 4) * wide
    t.put(np.array([a + s + d * k[0], (a + b) / 2 + s * rnd.uniform(.88, 1.02), b + s + d * k[1], b - s + d * k[2], (a + b) / 2 - s * rnd.uniform(.88, 1.02), a - s + d * k[3]]), tone, line=1.6, side=wide * .22, lit=1.3)
    for u in (-.2, .22):
        f0, f1 = rnd.uniform(.08, .3), rnd.uniform(.6, .92)
        t.stroke([tuple(a + (b - a) * f + s * 2 * (u + rnd.uniform(-.05, .05))) for f in (f0, (f0 + f1) / 2, f1)], 1.1)
    for f in nails:
        p = a + (b - a) * f
        t.put(oval(p[0], p[1], 1.5, 1.5, 14), INK, line=0)


def fence(w=224, h=98):
    """Two crooked posts and what is left of their rails."""
    rnd, t, b = np.random.default_rng(8), Drawing(w, h, 3), h - 3
    a, c, e = WOODEN
    board(t, (6, b - 47), (150, b - 60), 12, c, rnd)
    board(t, (64, b - 22), (218, b - 36), 12, c, rnd)
    for x, lean, high in ((52, -5, 82), (166, 7, 74)):
        board(t, (x, b + 4), (x + lean, b - high), 17, a, rnd)
        t.put(np.array([(x + lean - 9.5, b - high + 1), (x + lean + 1, b - high - 9), (x + lean + 9.5, b - high + 1)]), e, line=1.6, side=4)
    for x, y in ((49, b - 51), (165, b - 31), (52, b - 23)):
        t.put(oval(x, y, 1.9, 1.9, 14), INK, line=0)
    for x, n, high in ((40, 7, 28), (66, 5, 18), (156, 5, 20), (182, 7, 26)):
        blades(t, x, b, n, high, 13, GREEN, rnd, 4.4, 1.2)
    vine(t, 104, b - 56, 32, rnd, GREEN[1:], 5, 10)
    return done(t, 2.0)


def mark(w=112, h=104):
    """A signpost: one old board that shows the way on."""
    rnd, t, x, b = np.random.default_rng(18), Drawing(w, h, 3), 46, h - 3
    board(t, (x - 2, b + 4), (x + 3, b - 92), 13, WOODEN[0], rnd)
    t.put(np.array([(x - 28, b - 80), (x + 34, b - 84), (x + 52, b - 71), (x + 35, b - 57), (x - 27, b - 56), (x - 20, b - 68)]), WOODEN[1], line=1.6, side=5, lit=1.4)
    for y in (-76, -64):
        t.stroke([(x - 14, b + y), (x + 6, b + y - 2), (x + 30, b + y - 1)], 1.2)
    for y in (-75, -64):
        t.put(oval(x + 2, b + y, 1.7, 1.7, 14), INK, line=0)
    vine(t, x - 16, b - 57, 26, rnd, GREEN[1:], 4, 9)
    for u, n, high in ((-16, 7, 24), (10, 7, 30), (26, 5, 16)):
        blades(t, x + u, b, n, high, 13, GREEN, rnd, 4.4, 1.2)
    return done(t, 2.2)


def post(kind, w=112, h=128):
    """Posts of an old landing, half gone under, a rope still round them."""
    rnd, t, b = np.random.default_rng(51 + kind), Drawing(w, h, 3), h - 3
    a, c, e = "4a4f52", "62675f", "8a8a72"
    tops = []
    for x, lean, high, wide in (((36, -9, 104, 20), (78, 6, 66, 17)) if kind == 0 else ((66, 11, 92, 20), (28, -4, 50, 16))):
        over = ground(t, b)
        l = Limb([(x, b + 4), (x + lean * .5, b - high * .5), (x + lean, b - high)], [wide * 1.08, wide, wide * .94])
        t.put(l.polys, a, line=1.4, side=6, lit=1.6, inside=over)
        bark(t, l, rnd, 6, .04, .96, 1.3)
        t.put(oval(x + lean, b - high, wide * .47, 4.2, 26), e, line=1.5, side=1.6)
        moss(t, (x + lean - wide * .55, b - high + 7), (x + lean + wide * .30, b - high + 5), 12, MOSS, rnd)
        tops.append(l.at(.62))
    p, q = sorted((tuple(v) for v in tops))
    way = [p, ((p[0] + q[0]) / 2, max(p[1], q[1]) + 17), q]
    t.put(strip(way, [4.4, 4.4, 4.4]), "877756", line=1.4)
    for v in (p, q):
        for j in (-4, 0, 4):
            t.put(strip([(v[0] - 11, v[1] + j + 1), (v[0], v[1] + j + 2.4), (v[0] + 11, v[1] + j - 1)], [3.8, 4, 3.8]), "877756", line=1.2)
    for x, n, high in ((14, 7, 34), (54, 7, 24), (98, 7, 38)):
        blades(t, x, b, n, high, 14, SEDGE, rnd, 4.8, 1.2)
    return done(t, 2.2)


# --- The gates ---

def thorn(t, p, way, long, wide, tone):
    """A thorn like a claw, its light half towards the lamp."""
    q = np.array([(-wide / 2, 0), (-wide * .34, -long * .45), (wide * .34, -long), (wide * .26, -long * .42), (wide / 2, 0)])
    t.put(curve([(v[0], v[1], 1) if i in (0, 2, 4) else tuple(v) for i, v in enumerate(turned(q, way, to=p))], 6), tone, line=1.7, side=wide * .30)


def bramble(t, pts, wide, tone, rnd, every=26, tones=None):
    """A thorny creeper as thick as an arm."""
    l = Limb(pts, [wide * .8, wide, wide * .9, wide * .3])
    n = max(2, int(len(l.c) * np.mean(np.linalg.norm(np.diff(l.c, axis=0), axis=1)) / every))
    for i in range(n):
        f, s = (i + .5) / n, -1 if i % 2 else 1
        thorn(t, l.at(f, s * .3), l.turn(f) + s * 74, wide * 1.25, wide * .85, "85736a")
    t.put(l.polys, tone, line=1.8, side=wide * .30, lit=1.5)
    bark(t, l, rnd, 3, .03, .95, 1.1)
    if tones:
        for i in range(n):
            f = (i + 1) / n
            p = l.at(f, 0)
            one_leaf(t, p[0], p[1], 19, 13, rnd.uniform(-100, 100), tones[int(rnd.integers(len(tones)))], 1.3)


def gate(kind, w=680, h=560):
    """Two old trunks that lean together over the dark. The wood's is wound with thorns; the fen's are bog oaks with a log laid over them."""
    t, x, b, rnd = Drawing(w, h, 3), w / 2, h - 4, np.random.default_rng(7 + kind)
    over = ground(t, b)
    tones = ["2d2633", "3f3643", "5a4d57"] if kind == 0 else ["2b343a", "3b484b", "54625e"]
    dark = ["262a31", "1c2027", "14171d"] if kind == 0 else ["1f3034", "17262b", "111c21"]
    u = np.linspace(math.pi, 0, 40)
    for rx, top, c in ((176, 392, dark[0]), (146, 344, dark[1]), (112, 290, dark[2])):
        t.put(np.concatenate([[(x - rx, b)], np.stack([x + rx * np.cos(u), b - top + rx * 1.02 - rx * 1.02 * np.sin(u)], 1), [(x + rx, b)]]), c, line=0)

    def at(q, s):
        return rooted([(x + s * a, b - c) for a, c in q], b)
    if kind == 0:
        for s in (1, -1):
            k = 1 if s > 0 else 1.04
            back = Limb(at([(178, 0), (176, 80), (170, 190), (132, 300), (40, 372), (-60, 398)], s), [60, 44, 40, 34, 24, 4], [(.70, s, 80, 20, .1)])
            t.put(back.polys, shade(tones[0], .82), line=1.8, side=9, lit=1.6, bright=tones[1], inside=over)
            bark(t, back, rnd, 5, .05, .8, 1.5)
            main = Limb(at([(252 * k, 0), (214 * k, 70), (208, 180), (176, 300), (92, 392), (-40, 440)], s), [96, 72, 66, 54, 38, 6],
                        [(.46, s, 116, 30, .16), (.62, s, 120, 26, .14), (.74, -s, 70, 18, .1), (.84, s, 80, 18, .1)])
            foot = [strip([(x + s * p, b - 46), (x + s * (p + q) / 2, b - 20), (x + s * q, b + 8)], [40, 30, 5]) for p, q in ((236, 326), (206, 146), (226, 262))]
            for f, e in ((.22, -1), (.31, 1), (.40, -1), (.52, 1), (.58, -1), (.70, -1), (.80, 1)):
                thorn(t, main.at(f, e * .40), main.turn(f) + e * 68, 40, 24, "85736a")
            t.put(main.polys + foot, tones[0], line=1.4, side=17, lit=2.2, bright=tones[2], inside=over)
            face = Limb(at([(228 * k, 0), (200 * k, 84), (194, 190), (160, 296), (96, 368)], s), [30, 34, 32, 24, 3])
            t.put(face.polys, tones[1], line=1.1, side=5, edge=shade(tones[0], .6), inside=over, on=True)
            bark(t, main, rnd, 9, .02, .74, 1.7)
            bark(t, main, rnd, 5, .04, .6, 2, tones[2])
            p = main.at(.34, -.05)
            knot(t, p[0], p[1], 17, tones[1])
            stub(t, main, .20, s, 34, 26, tones[0], "857273")
        plum = ["2f2228", "412b30", "553a3a"]
        for px, py, rx, ry in ((-262, 372, 58, 34), (252, 388, 66, 40), (-168, 432, 84, 46), (-46, 478, 88, 40), (92, 466, 92, 46), (188, 420, 62, 38)):
            leaves(t, x + px, b - py, rx, ry, rnd, plum, 30, 1.6, up=.3)
        bramble(t, [(x - 300, b - 8), (x - 236, b - 120), (x - 168, b - 214), (x - 214, b - 330), (x - 140, b - 400)], 17, "574146", rnd, 34, LAST)
        bramble(t, [(x + 296, b - 4), (x + 262, b - 90), (x + 186, b - 150), (x + 212, b - 270), (x + 146, b - 372)], 17, "574146", rnd, 34, LAST)
        bramble(t, [(x - 176, b - 372), (x - 70, b - 338), (x + 50, b - 372), (x + 170, b - 350)], 15, "574146", rnd, 32)
        for px, high in ((-318, 34), (-196, 26), (-150, 20), (158, 22), (206, 28), (322, 32)):
            blades(t, x + px, b, 9, high, 20, GREEN[:2], rnd, 5.6, 1.4)
        return done(t, 3)
    for s in (1, -1):
        main = Limb(at([(238, 0), (214, 90), (206, 210), (180, 330), (150, 446 if s > 0 else 400)], s), [92, 70, 62, 54, 44], [(.50, s, 130, 28, .12), (.72, s, 86, 20, .12), (.66, -s, 54, 16, .1)])
        foot = [strip([(x + s * p, b - 46), (x + s * (p + q) / 2, b - 20), (x + s * q, b + 8)], [38, 28, 5]) for p, q in ((226, 318), (200, 142), (214, 250))]
        t.put(main.polys + foot, tones[0], line=1.4, side=16, lit=2.2, bright=tones[2], inside=over)
        # Its end, broken off.
        e, way = main.at(1), main.turn(1)
        t.put(turned(np.array([(-23, 8), (-20, -20), (-11, -4), (-3, -34), (5, -6), (13, -22), (23, 8)]), way, to=e), tones[1], line=1.8, side=5)
        t.put(turned(np.array([(-22, 14), (-20, 4), (22, 4), (22, 14)]), way, to=e), tones[0], line=0)
        face = Limb(at([(216, 0), (200, 100), (192, 210), (166, 320)], s), [28, 32, 28, 4])
        t.put(face.polys, tones[1], line=1.1, side=5, edge=shade(tones[0], .6), inside=over, on=True)
        bark(t, main, rnd, 9, .02, .96, 1.7)
        bark(t, main, rnd, 5, .04, .8, 2, tones[2])
        p = main.at(.40, -.04)
        knot(t, p[0], p[1], 17, tones[1])
        stub(t, main, .24, s, 36, 26, tones[0], "7d8a78")
    green = ["21403f", "2b514a", "3e6653"]
    for px, py, r, long in ((-262, 300, 44, 150), (262, 306, 44, 156)):
        strands(t, x + px, b - py, r, long, 7, green[0], rnd, 1.5, INK)
    # The log over them, a thinner one under it, tied with rope.
    for y, ends, wide, c in ((334, (-216, 214), 26, "384346"), (398, (-300, 296), 50, "454f4f")):
        l = Limb([(x + ends[0], b - y + 8), (x - 80, b - y - 5), (x + 90, b - y - 3), (x + ends[1], b - y + 6)], [wide * .9, wide, wide, wide * .92])
        t.put(l.polys, c, line=2.2, side=wide * .28, lit=2.4, bright="68756c")
        bark(t, l, rnd, 7, .03, .95, 1.6)
        for f in (.02, .98):
            p = l.at(f)
            t.put(oval(p[0], p[1], wide * .20, wide * .47, 30, .05, 3), "7d8a78", line=1.8, side=2)
            t.put(oval(p[0], p[1], wide * .10, wide * .24, 24), shade("7d8a78", .7), line=0)
    for px, y in ((-176, 398), (172, 398)):
        for j in range(5):
            t.put(strip([(x + px - 26 + j * 11, b - y - 30), (x + px - 24 + j * 11, b - y), (x + px - 28 + j * 11, b - y + 34)], [8, 8.4, 8]), "7f7053", line=1.6, side=2.4)
        t.put(strip([(x + px + 14, b - y + 30), (x + px + 20, b - y + 54), (x + px + 14, b - y + 78)], [6, 5.4, 4]), "7f7053", line=1.5)
    moss(t, (x - 120, b - 424), (x - 30, b - 427), 24, MOSS, rnd, 1.7)
    moss(t, (x + 46, b - 424), (x + 116, b - 421), 21, MOSS, rnd, 1.7)
    for px, py, r, long, c in ((-92, 372, 34, 78, 1), (4, 376, 40, 58, 0), (94, 372, 34, 84, 1), (-286, 384, 36, 160, 1), (284, 386, 36, 150, 1), (-232, 396, 26, 116, 2), (228, 398, 28, 96, 2)):
        strands(t, x + px, b - py, r, long, 6, green[c], rnd, 1.5, INK)
    for px, high in ((-322, 62), (-276, 44), (-160, 34), (-190, 50), (186, 48), (156, 32), (286, 48), (326, 66)):
        blades(t, x + px, b, 9, high, 22, SEDGE, rnd, 6, 1.4)
    return done(t, 3)


# --- The road ---
# One strip of ROAD px that joins its own beginning, from `TOP` down (stage px, as in Game/Fx/RoadStage.cs), cut into three rows of one picture; the
# fourth row is what lies under it, down to the edge of the screen. Resources/Fx/PaperRoad.shader lays them side by side. A row has a few px of its neighbours at
# both ends, so nothing shows where they meet. The fourth row comes back every ROAD / 3, twice in one picture: so nothing in it draws the eye, and
# whatever goes down into it (roots, piles) crosses its upper edge at the same places in all three rows (CROSS).
# Since 2026-12-25, evening, there is no wooden floor under the blocks any more: from the wall down it is the ground they lie on, calm and dark.
ROAD, TOP, DEEP, EDGE, SEAM, ROOM = 3048, 404, 256, 200, 8, 16
FAR, NEAR, CROSS = 448, 560, 660


class Lane(Drawing):
    """The strip with some room at both ends: whatever stands near one end is drawn at the other one too. And with some over and under it, so that
    a thing which goes on in the next row has no edge there. Heights are counted from `top`, stage px."""
    def __init__(self, long, top=TOP):
        super().__init__(long + 2 * EDGE, DEEP + 2 * ROOM, 2)
        self.long, self.top = long, top

    def put(self, polys, *a, **k):
        polys = polys if isinstance(polys, list) else [polys]
        super().put([np.asarray(p, float) + (0, ROOM) for p in polys], *a, **k)

    def swell(self, x, *waves):
        """A line that wavers and joins its own beginning: (how high, how often along the strip, where it begins)."""
        return sum(a * np.sin(2 * math.pi * (n * x / self.long + f)) for a, n, f in waves)

    def band(self, top, low, colour, line=0, **k):
        """All along the strip, between two lines."""
        x = np.arange(-EDGE - 8, self.long + EDGE + 9, 4.0)
        a, b = np.broadcast_to(top(x), x.shape), np.broadcast_to(low(x), x.shape)
        self.put(np.concatenate([np.stack([x + EDGE, a - self.top], 1), np.stack([x + EDGE, b - self.top], 1)[::-1]]), colour, line=line, **k)

    def below(self, line):
        """Where on the table it is lower than this line."""
        x = np.arange(self.W) / self.k - EDGE
        y = np.arange(self.H)[:, None] / self.k - ROOM + self.top
        return np.clip((y - np.broadcast_to(line(x), x.shape)) * self.k + .5, 0, 1).astype(np.float32)

    def each(self, x, seed, draw):
        """`draw(x on the table, chance)` for one thing at `x` of the strip."""
        x %= self.long
        for o in (0, self.long, -self.long):
            if -EDGE + 10 < x + o < self.long + EDGE - 10:
                draw(x + o + EDGE, np.random.default_rng(seed))

    def rows(self, n):
        im = self.picture()
        wide = self.long * self.k // n
        return [im.crop((EDGE * self.k + i * wide - SEAM, ROOM * self.k, EDGE * self.k + (i + 1) * wide + SEAM, (ROOM + DEEP) * self.k)) for i in range(n)]


def stones(rnd, long, least, most):
    """Widths that fill the strip exactly."""
    w = []
    while sum(w) < long:
        w.append(rnd.uniform(least, most))
    w = np.array(w) * long / sum(w)
    return zip(np.concatenate([[0], np.cumsum(w)[:-1]]) + w / 2, w)


def block(t, x, y, w, h, tone, rnd, line=1.5, lit=2, edge=INK, plane=.09, crack=.5, inside=None):
    """A rough stone set in a wall or lying in the earth, `y`: its middle. `plane`: how much lighter its upper face is."""
    a = np.linspace(0, 2 * math.pi, 10, endpoint=False) + .3 + rnd.uniform(-.14, .14, 10)
    c, s, r = np.cos(a), np.sin(a), rnd.uniform(.91, 1.04, 10)
    p = np.stack([x + w / 2 * r * np.sign(c) * np.abs(c) ** .55, y + h / 2 * r * np.sign(s) * np.abs(s) ** .55], 1)
    t.put(curve([tuple(v) for v in p], 4), tone, line=line, side=min(4.5, h * .2), lit=lit, edge=edge, inside=inside)
    if plane and w > 20 and h > 13:
        u, v = rnd.uniform(-.32, -.05), rnd.uniform(.02, .16)
        q = [(x + u * w, y - h * .34), (x + w * .20, y - h * .38), (x + w * .39, y - h * .22), (x + w * .33, y + h * v), (x + (u + .22) * w, y - h * .08)]
        t.put(curve([(*q[0], 1), q[1], q[2], (*q[3], 1), q[4]], 4), light(tone, plane), line=0, inside=inside)
    if w > 30 and rnd.random() < crack:
        q = x + rnd.uniform(-.28, .22) * w
        t.stroke([(q, y - h * .42), (q + 3, y - h * .12), (q - 1, y + h * .14)], 1.1, edge, inside=inside)


# What lies under the wall: earth in layers, each darker than the one over it; the last is the colour the picture ends in (15111b).
EARTH = [(640, "2f2428"), (690, "271e24"), (742, "201920"), (794, "1a151d"), (842, "15111b")]


def layers(t, bands, waves):
    """The layers as lines on this table: (its line, its colour). No line comes near CROSS, where one row goes over into the other."""
    return [(lambda x, y=y, i=i: y + t.swell(x, *[(a, n + (i * 2) % 5, f + i * .37) for a, n, f in waves]), c) for i, (y, c) in enumerate(bands)]


# How the roots go on in the deep, each in its own way: the root itself from CROSS + 36 on, then what branches off it (for a root that leans to the right).
DOWN = (([(8, 696), (0, 722), (15, 752), (9, 790)], [([(2, 672), (-14, 694), (-20, 724), (-44, 750), (-50, 772)], (7.5, 6.4, 4.4, 2.8, .8)), ([(5, 702), (28, 718), (36, 744), (60, 760)], (5.6, 4.4, 2.8, .8))]),
        ([(-3, 694), (6, 712), (1, 730), (6, 748)], []),
        ([(12, 692), (26, 710), (24, 734), (40, 762)], [([(4, 682), (-6, 706), (-3, 728), (-14, 742)], (5.6, 4.4, 2.6, .8))]))


def old_root(t, x, s, big, up, lay, kind, tone="4a393b"):
    """A root of the wood over the road: it comes out between the wall's stones and goes down into the dark. `s`: the side it leans to, `up`: how it
    runs over CROSS - 24; under that it is the same wherever it stands. Every layer it goes through takes a part of its colour."""
    top = [(x + up[0], 562), (x + up[1], 584), (x + up[2], 606), (x + up[3], 622)]
    low = [(x + 3 * s, 636), (x, 648), (x - s, 660), (x + s, 672)] + [(x + a * s, y) for a, y in DOWN[kind][0]]
    v = big / 14
    out = [strip(top + low, [13 * v, 14.5 * v, 14 * v, 13 * v, 12.4 * v, 12 * v, 11.6 * v, 11 * v, 8.8 * v, 6 * v, 3.4 * v, .8], 10)]
    out += [strip([(x + a * s, y) for a, y in way], [w * v for w in wide], 10) for way, wide in DOWN[kind][1]]
    out = [p - (0, t.top) for p in out]
    t.put(out, tone, line=1.4, side=big * .26, lit=1.1)
    for f in (-.2, .16) if big > 8 else (0,):
        t.stroke([(x + up[1] + f * big, 590 - t.top), (x + up[3] + f * big, 622 - t.top), (x + 2 * s + f * big, 640 - t.top), (x + f * big, 656 - t.top)], 1.1)
        t.stroke([(x + f * big, 664 - t.top), (x + DOWN[kind][0][0][0] * s + f * big, 692 - t.top), (x + DOWN[kind][0][1][0] * s + f * big * .5, 714 - t.top)], 1.0)
    for i, (line, c) in enumerate(lay):
        if i:
            t.put(out, hexed(mix(ink(tone), ink(c), (0, .46, .70, .88, 1)[i])), line=0, inside=t.below(line), on=True)


def wood_road():
    t, rnd = Lane(ROAD), np.random.default_rng(3)
    far = lambda x: FAR + t.swell(x, (2.2, 9, .1), (1.3, 23, .4), (.6, 61, .7))
    near = lambda x: NEAR + t.swell(x, (1.8, 8, .3), (1.1, 27, .2), (.5, 71, .1))
    bank = lambda x: 428 + t.swell(x, (3.2, 7, .2), (1.8, 19, .6))
    # The grass behind it.
    for i in range(300):
        x = (i + rnd.uniform(0, 1)) * ROAD / 300
        t.each(x, 1000 + i, lambda X, r: blades(t, X, bank(X - EDGE) - TOP + 5, 5, r.uniform(7, 16), 10, ["233c38", "2a463e"], r, 3.6, 1.5))
    t.band(bank, lambda x: far(x) + 8, "2a463e", 0)
    t.band(lambda x: bank(x) + 10 + t.swell(x, (3, 31, .1), (2, 47, .5)), lambda x: far(x) + 8, "213632", 0)
    for i in range(170):
        x, y = rnd.uniform(0, ROAD), rnd.uniform(2, 13)
        t.each(x, 2000 + i, lambda X, r: [t.stroke([(X + d, bank(X - EDGE) - TOP + y + 5), (X + d * 1.6, bank(X - EDGE) - TOP + y - 1)], 1.4, "42604c" if i % 3 else "182826") for d in (-3, 0, 3)])
    # Its front: a wall laid without mortar, every stone fitted to the next; it stands in the earth.
    t.band(near, lambda x: 0 * x + TOP + DEEP + ROOM + 4, "1f171e", 0)
    lay, n = layers(t, EARTH, ((2.6, 11, .7), (1.8, 29, .4))), 0
    caps, upper, lower = ["655449", "5d4d47", "6b5a4b", "594f54"], ["534543", "4c3f41", "594a45", "49434a"], ["40363a", "3a3136", "453a3b", "39343b"]

    def stone(x, y, w, h, tones, lit, moss_=False):
        nonlocal n
        n += 1
        tone = tones[int(rnd.integers(len(tones)))]

        def draw(X, r):
            dy = float(near(x)) - NEAR - TOP
            block(t, X, y + dy, w - 3.2, h - 3, tone, r, 1.4, lit)
            if moss_:
                moss(t, (X - w * .34, y + dy - h * .33), (X + w * r.uniform(.0, .3), y + dy - h * .36), 10, "475640", r, 1.1)
        t.each(x, 3000 + n, draw)
    for x, w in stones(rnd, ROAD, 26, 72):
        stone(x, 580, w, 26, caps, 1.8, rnd.random() < .12)
    for x, w in stones(rnd, ROAD, 32, 66):
        kind, cut, low = rnd.random(), rnd.uniform(612, 621), 645
        half = x + rnd.uniform(-.14, .14) * w
        ends = (x - w / 2, x + w / 2)
        if kind < .24:
            stone(x, (594 + low) / 2, w, low - 594, upper, 1.5)
        for y0, y1, two, tones in ((594, cut, .56 < kind < .80, upper), (cut, low, kind >= .74, lower)) if kind >= .24 else ():
            for a, b in ((ends[0], half), (half, ends[1])) if two else (ends,):
                if rnd.random() > (.0 if y0 == 594 else .07):
                    stone((a + b) / 2, (y0 + y1) / 2, b - a, y1 - y0, tones, 1.3 if y0 == 594 else 0)
    # Under the road's edge it is dark; the earth lies against the wall's foot.
    t.band(near, lambda x: near(x) + 9 + t.swell(x, (1.2, 41, .3)), "231820", 0)
    t.band(*(lay[0][0], lambda x: 0 * x + TOP + DEEP + ROOM + 4), lay[0][1], 0)
    x = 0
    while x < ROAD - 40:
        x, w = x + rnd.uniform(26, 150), rnd.uniform(11, 34)
        t.each(x, 3600 + int(x), lambda X, r: block(t, X, lay[0][0](X - EDGE) - TOP + r.uniform(-2, 4), w, w * .45 + 3, "3d3235", r, 1.2, 0, plane=.05, crack=0))
    # Old roots of the wood, the same ones in every row where they go down into the next; and a few that end in the wall.
    places = ((86, 15, 1), (331, 7, -1), (795, 10, -1))
    for i in range(3):
        for j, (x, big, s) in enumerate(places):
            up = rnd.uniform(-1, 1, 3) * (34, 24, 9)
            up = (up[0], up[1], up[2], up[2] * .4 + 3 * s)
            t.each(x + i * ROAD // 3, 4000 + 10 * i + j, lambda X, r: old_root(t, X, s, big, up, lay[:1], j))
    for i, x in enumerate((205, 580, 1240, 1700, 2290, 2560)):
        def short(X, r):
            s, long = 1 if i % 2 else -1, r.uniform(44, 74)
            t.put(strip([(X, 560 - TOP), (X + 6 * s, 566 + long * .35 - TOP), (X - 4 * s, 566 + long * .7 - TOP), (X + 10 * s, 566 + long - TOP)], [8, 7, 4.4, .8]), "4a393b", line=1.3, side=2, lit=1)
        t.each(x, 4100 + i, short)
    # The road: trodden earth, dull and darker than any figure on it; hardly any difference in its tones where they fight.
    t.band(far, near, "7f5e47", 2.0)
    for i in range(52):
        x, y, w = (i + rnd.uniform(.1, .9)) * ROAD / 52, rnd.uniform(FAR + 22, NEAR - 14), rnd.uniform(60, 210)
        tone = ("86644b", "775741", "836049")[i % 3]
        t.each(x, 5000 + i, lambda X, r: t.put(curve([(X - w / 2, y - TOP), (X - w * .2, y - TOP - r.uniform(2, 5)), (X + w * .25, y - TOP - r.uniform(1, 4)), (X + w / 2, y - TOP + 1), (X + w * .1, y - TOP + r.uniform(2, 5))], 8), tone, line=0))
    t.band(lambda x: far(x) + 1.6, lambda x: far(x) + 9.5 + t.swell(x, (1.6, 43, .2), (1.1, 77, .6)), "634638", 0)
    t.band(lambda x: near(x) - 6 + t.swell(x, (1.2, 53, .1), (.8, 91, .3)), near, "8c694e", 0)
    # Flat stones lie in it, most of them near its edges.
    for i in range(130):
        x, v = rnd.uniform(0, ROAD), rnd.beta(.62, .62)
        y = FAR + 15 + v * (NEAR - FAR - 27)
        w = rnd.uniform(8, 21) * (.7 + .6 * v) * (1.3 if i % 6 == 0 else 1)
        tone = ["6d5041", "8d6e56", "6f5850", "7b6251"][int(rnd.integers(4))]
        t.each(x, 6000 + i, lambda X, r: t.put(oval(X, y - TOP, w / 2 * 1.1, w * .17, 26, .12, i), tone, line=1.0, side=1.2, edge="4e3831"))
    for i in range(90):
        x, y = rnd.uniform(0, ROAD), rnd.uniform(FAR + 14, NEAR - 10)
        t.each(x, 7000 + i, lambda X, r: t.stroke([(X - 7, y - TOP), (X, y - TOP - 1.4), (X + 9, y - TOP + .6)], 1.2, "654838"))
    # Tufts over both of its edges, never where they would hide feet.
    for i in range(64):
        x = (i + rnd.uniform(.1, .9)) * ROAD / 64
        big = rnd.uniform(8, 17)
        t.each(x, 8000 + i, lambda X, r: blades(t, X, far(X - EDGE) - TOP + 4, 7, big, 11, ["2a463e", "33543f", "3f6249"], r, 3.6, 1.2))
    for i in range(34):
        x = (i + rnd.uniform(.0, 1)) * ROAD / 34
        wide = rnd.uniform(14, 52)

        def tuft(X, r):
            y = near(X - EDGE) - TOP
            m = max(4, int(wide / 6))
            low = [(X + wide * (.5 - j / (2 * m)), y + (2 if j % 2 == 0 else r.uniform(7, 15) * math.sin(math.pi * (.12 + .76 * j / (2 * m))))) for j in range(2 * m + 1)]
            t.put(np.array([(X - wide / 2, y - 2), (X, y - 5), (X + wide / 2, y - 2)] + low), "33503f", line=1.4, side=2)
            blades(t, X, y + 1, 7, r.uniform(6, 11), wide * .7, ["33503f", "3e5e47", "4b6b4d"], r, 3.6, 1.2)
        t.each(x, 9000 + i, tuft)
    return sheet(t, under_wood(places))


def under_wood(places):
    """The earth under the wall: layers, stones that lie deep, the ends of the old roots. The deeper, the closer everything is to the earth's own colour."""
    t, rnd = Lane(ROAD // 3, CROSS), np.random.default_rng(17)
    end = lambda x: 0 * x + CROSS + DEEP + ROOM + 4
    lay = layers(t, EARTH, ((4.0, 3, .7), (2.2, 8, .4)))
    t.band(lambda x: 0 * x + CROSS - ROOM - 4, end, EARTH[0][1], 0)
    for line, c in lay[1:]:
        t.band(line, end, c, 0)
    earth = lambda x, y: [c for line, c in lay if y >= min(line(np.array(float(x))), 652)][-1]
    # Crumbs of earth along every layer, small stones, a few big ones: evenly strewn, none of them stands out.
    for i in range(110):
        x, y = (i * .618034 % 1) * t.long, 668 + 190 * rnd.random() ** 1.25
        t.each(x, 100 + i, lambda X, r: t.stroke([(X - 6, y - CROSS), (X, y - CROSS - 1.2), (X + 7, y - CROSS + .6)], 1.5, hexed(mix(ink(earth(x, y)), ink("0c0910" if i % 3 else "6a5650"), .34 if i % 3 else .20))))
    laid = []
    for i in range(400):
        x, y = rnd.uniform(0, t.long), 676 + 168 * rnd.random() ** 1.2
        w = rnd.uniform(12, 30) if len(laid) % 3 else rnd.uniform(34, 62)
        if any(math.hypot(min(abs(x - a), t.long - abs(x - a)), (y - b) * 2.0) < 40 + (w + c) * .66 for a, b, c in laid) or len(laid) > 25 \
                or any(abs((x - a + t.long / 2) % t.long - t.long / 2) < big * 2.2 + w / 2 and y < 770 for a, big, _ in places):
            continue
        laid.append((x, y, w))
        g = earth(x, y)
        t.each(x, 300 + i, lambda X, r: block(t, X, y - CROSS, w, w * r.uniform(.40, .56) + 3, hexed(mix(ink(g), ink("8a705f"), max(.06, .27 - (y - 660) * .0013))), r, 1.0, 0, hexed(mix(ink(g), ink("08060b"), .36)), plane=.04, crack=.4))
    for j, (x, big, s) in enumerate(places):
        t.each(x, 500 + j, lambda X, r: old_root(t, X, s, big, (0, 0, 0, 0), lay, j))
    return t


# The water's layers under the boards; the last is the colour the picture ends in there (08141a).
WATER = [(603, "21444a"), (620, "183840"), (641, "122b34"), (692, "0e222b"), (742, "0b1b23"), (794, "08141a")]


def pile(t, x, lean, lay, tone="4b3f3d", w=17):
    """A post under the boards and what one sees of it under water: a shape without a line, a little moved, fainter in every layer."""
    way = [(x - lean, 566), (x - lean * .6, 590), (x - lean * .2, 618), (x, 640), (x, 660), (x, 680), (x + 2, 715), (x + 3, 760), (x + 3, 810)]
    wet = strip([(a + (3 if 610 < b < 630 else 0), b - t.top) for a, b in way], [w * 1.06] * 6 + [w * .96, w * .84, w * .7], 10)
    for i, (line, c) in enumerate(lay):
        t.put(wet, hexed(mix(ink(tone), ink(c), (.50, .60, .70, .82, .92, 1)[i])), line=0, inside=t.below(line), on=True)


def fen_road():
    t, rnd = Lane(ROAD), np.random.default_rng(9)
    far = lambda x: FAR + t.swell(x, (1.0, 7, .1), (.8, 21, .4))
    near = lambda x: NEAR + t.swell(x, (1.0, 8, .3), (.7, 25, .2))
    end = lambda x: 0 * x + TOP + DEEP + ROOM + 4
    # Sedge behind it, with the water between.
    for i in range(27):
        x, wide = (i + rnd.uniform(.2, .8)) * ROAD / 27, rnd.uniform(50, 110)

        def island(X, r):
            out = [(X - wide / 2, FAR - TOP + 6), (X - wide * .40, 434 - TOP), (X - wide * .1, 429 - TOP), (X + wide * .3, 432 - TOP), (X + wide / 2, FAR - TOP + 6)]
            for j in range(int(wide / 7)):
                u = (j + .5) / int(wide / 7) * 2 - 1
                blades(t, X + u * wide * .42, 437 - TOP, 5, r.uniform(12, 30) * (1 - .4 * abs(u)), 10, ["234240", "2b4f49"], r, 3.8, 1.4)
            t.put(curve(out, 6), "234240", line=0)
            for j in range(int(wide / 12)):
                blades(t, X + r.uniform(-.4, .4) * wide, 446 - TOP, 5, r.uniform(8, 18), 10, ["2b4f49", "385f51"], r, 3.6, 1.1)
        t.each(x, 1000 + i, island)
    # Under the boards: the dark, posts, a beam; then the water, dark within a hand's depth.
    t.band(near, end, "0f1c22", 0)
    lay = layers(t, WATER, ((1.6, 14, .2), (1.2, 33, .1)))
    lay[0] = (lambda x: 603 + 0 * x, WATER[0][1])
    for line, c in lay[:3]:
        t.band(line, end, c, 0)
    for i in range(120):
        x, y, w = rnd.uniform(0, ROAD), 607 + 44 * rnd.random(), rnd.uniform(14, 60)
        c = "3a6062" if y < 618 else "264a50" if y < 638 else "1a3840"
        t.each(x, 2000 + i, lambda X, r: t.put(strip([(X - w / 2, y - TOP), (X, y - TOP - .8), (X + w / 2, y - TOP + .3)], [.8, 2.4, .8], 6), c, line=0))
    spots = [(x, w) for x, w in stones(np.random.default_rng(5), ROAD // 3, 108, 186)]
    for i in range(3):
        for j, (x, w) in enumerate(spots):
            lean = rnd.uniform(-7, 7)

            def post_(X, r):
                pile(t, X, lean, lay[:3])
                l = Limb([(X - lean, 566 - TOP), (X - lean * .6, 590 - TOP), (X - lean * .3, 613 - TOP)], [17, 18, 18])
                t.put(l.polys, "4b3f3d", line=1.7, side=6, lit=1.6)
                bark(t, l, r, 5, .1, .95, 1.2)
                # Wet and green as high as the water stands at times.
                t.put(strip([(X - lean * .45, 601 - TOP), (X - lean * .3, 613 - TOP)], [17.6, 18]), "37443c", line=0, on=True)
                t.put(oval(X - lean * .3, 613.5 - TOP, 17, 3.2, 30), "3a6062", line=0)
                t.put(oval(X - lean * .3, 615 - TOP, 13, 3.0, 30), "1b3b42", line=0)
            t.each(x + i * ROAD // 3, 3000 + 20 * i + j, post_)
    t.band(lambda x: 574 + t.swell(x, (1, 9, .1)), lambda x: 588 + t.swell(x, (1.2, 11, .5)), "54463f", 1.7, side=5)
    for i in range(110):
        x, y = rnd.uniform(0, ROAD), rnd.uniform(577, 585)
        t.each(x, 3500 + i, lambda X, r: t.stroke([(X - 16, y - TOP), (X, y - TOP + r.uniform(-1, 1)), (X + 18, y - TOP)], 1.1))
    # The boards: they lie along the road, narrow at the back, wide in front, so that it lies flat before the eye. Old grey-brown wood, no gold.
    t.band(far, lambda x: near(x) + 9, "2c2226", 2.0)
    tones, n = ["6e5747", "675143", "745d4a", "62504a"], 0
    deep = np.array([12, 14.5, 17.5, 21, 24, 28.])
    deep = np.concatenate([[0], np.cumsum(deep / deep.sum())])
    for row in range(6):
        k = 0
        for x, w in stones(rnd, ROAD, 170, 330):
            n, k = n + 1, (k + 1 + int(rnd.integers(3))) % 4
            x += 97 * row

            def plank(X, r):
                q = np.linspace(X - w / 2 + 1, X + w / 2 - 1, 12)
                hi, lo = (far(q - EDGE) - TOP), (near(q - EDGE) - TOP)
                up, low = hi + (lo - hi) * deep[row] + .8, hi + (lo - hi) * deep[row + 1] - .8
                hand = r.uniform(-.7, .7, 12)
                up, low = up + hand, low + r.uniform(-.7, .7, 12)
                t.put(np.concatenate([np.stack([q, up], 1), np.stack([q, low], 1)[::-1]]), tones[k], line=.8, edge="3a2c2c")
                t.put(np.concatenate([np.stack([q, up], 1), np.stack([q, up + 1.8], 1)[::-1]]), light(tones[k], .10), line=0)
                high = float((low - up).mean())
                for j in range(int(w / 52)):
                    g, u, l = X + r.uniform(-.40, .36) * w, r.uniform(.3, .85), r.uniform(18, 50)
                    y = float(np.interp(g, q, up)) + high * u
                    t.stroke([(g - l / 2, y), (g - l * .1, y + r.uniform(-1, 1)), (g + l / 2, y)], 1.1, "523f38")
                if r.random() < .3:
                    g = X + r.uniform(-.3, .3) * w
                    t.put(oval(g, float(np.interp(g, q, up)) + high * .5, 4.2, high * .16, 20), "523f38", line=0)
                for e in (0, -1):
                    for u in (.3, .72):
                        t.put(oval(q[e] + (5 if e == 0 else -5), up[e] + high * u, 1.5, 1.1, 12), "33272a", line=0)
                if row == 5:
                    t.put(np.concatenate([np.stack([q, low + .4], 1), np.stack([q, low + 8], 1)[::-1]]), shade(tones[k], .62), line=1.6)
            t.each(x, 4000 + n, plank)
    t.band(lambda x: far(x) + 1.4, lambda x: far(x) + 6.5 + t.swell(x, (1.2, 43, .2)), "4c3b36", 0)
    # Moss on it, sedge at its edges.
    for i in range(26):
        x, y = (i + rnd.uniform(0, 1)) * ROAD / 26, rnd.choice([FAR + 9, NEAR - 7])
        w = rnd.uniform(16, 44)
        t.each(x, 5000 + i, lambda X, r: t.put(oval(X, y - TOP, w / 2, 3.4, 30, .3, i), "4f5c45", line=1.0, side=1.6, edge="2f3830"))
    for i in range(46):
        x, big = (i + rnd.uniform(.1, .9)) * ROAD / 46, rnd.uniform(9, 22)
        t.each(x, 6000 + i, lambda X, r: blades(t, X, far(X - EDGE) - TOP + 4, 7, big, 11, ["2b4f49", "385f51", "49705a"], r, 3.6, 1.2))
    # Reeds stand in the water, their feet under it.
    for i in range(24):
        x, big = (i + rnd.uniform(0, 1)) * ROAD / 24, rnd.uniform(22, 40)

        def reed(X, r):
            for j in range(5):
                a = X + (j - 2) * 3.2
                foot = strip([(a, 610 - TOP), (a + 2, 622 - TOP), (a + r.uniform(-3, 3), 640 - TOP + r.uniform(-6, 10))], [3.2, 2.8, .8], 6)
                for f, (line, c) in zip((.30, .20, .13), lay[:3]):
                    t.put(foot, hexed(mix(ink(c), ink("5a7a5e"), f)), line=0, inside=t.below(line), on=True)
            blades(t, X, 612 - TOP, 8, big, 16, ["33584d", "426652", "2b4f49"], r, 4.6, 1.3)
        t.each(x, 7000 + i, reed)
    # Lily leaves.
    for i in range(18):
        x, y, w = (i + rnd.uniform(0, 1)) * ROAD / 18, rnd.uniform(613, 632), rnd.uniform(9, 15)

        def lily(X, r):
            a = np.linspace(.35, 2 * math.pi - .1, 26)
            t.put(np.concatenate([[(X, y - TOP)], np.stack([X + w * np.cos(a - .5), y - TOP + w * .30 * np.sin(a - .5)], 1)]), "33584d" if y < 624 else "264743", line=1.1, side=1.6)
        t.each(x, 8000 + i, lily)
    return sheet(t, under_fen(spots))


def under_fen(spots):
    """The deep water: its layers, the feet of the piles, weed that grows up from below."""
    t, rnd = Lane(ROAD // 3, CROSS), np.random.default_rng(23)
    end = lambda x: 0 * x + CROSS + DEEP + ROOM + 4
    lay = layers(t, WATER, ((3.4, 3, .2), (2.0, 7, .1)))
    t.band(lambda x: 0 * x + CROSS - ROOM - 4, end, WATER[2][1], 0)
    for line, c in lay[3:]:
        t.band(line, end, c, 0)
    lay[:3] = [(lambda x: 0 * x + CROSS - ROOM - 4, c) for _, c in lay[:3]]
    for j, (x, w) in enumerate(spots):
        t.each(x, 500 + j, lambda X, r: pile(t, X, 0, lay))
    # Weed in a few clumps, tall, hardly lighter than the water it stands in.
    for i, (x, high, n) in enumerate(((70, 176, 4), (430, 204, 5), (790, 150, 3))):
        def weed(X, r):
            foot = 925 - CROSS
            for j in range(n):
                a, h, s = X + (j - n / 2) * 14, high * r.uniform(.5, 1), 1 if i % 2 else -1
                q = strip([(a, foot), (a + 7 * s, foot - h * .3), (a - 5 * s, foot - h * .65), (a + 9 * s, foot - h)], [8, 7.4, 5, .8])
                for f, k in ((.07, 3), (.055, 4), (.035, 5)):
                    t.put(q, hexed(mix(ink(lay[k][1]), ink("7a9a86"), f)), line=0, inside=t.below(lay[k][0]), on=True)
        t.each(x, 600 + i, weed)
    for i in range(34):
        x, y, w = (i * .618034 % 1) * t.long, 668 + 110 * rnd.random() ** 1.5, rnd.uniform(16, 60)
        t.each(x, 9500 + i, lambda X, r: t.put(strip([(X - w / 2, y - CROSS), (X, y - CROSS - .8), (X + w / 2, y - CROSS + .3)], [.8, 2.2, .8], 6), "1a3740" if y < 690 else "142c35" if y < 742 else "102630", line=0))
    return t




def sheet(t, under):
    out = Image.new("RGBA", (2048, 2048))
    for i, im in enumerate(t.rows(3) + under.rows(1)):
        out.paste(im, (0, i * DEEP * 2))
    return out


JOBS = {}
for _i in range(5):
    for _row in ("far", "mid", "near"):
        JOBS[f"cut_wood_{_row}_{_i + 1}"] = (tree, (_i, _row))
for _i in range(3):
    for _row in ("far", "mid", "near")[_i // 2:]:
        JOBS[f"cut_fen_{_row}_{_i + 1}"] = (willow, (_i, _row))
    JOBS[f"cut_wood_top_{_i + 1}"] = (canopy, (_i, 0))
JOBS.update({
    "cut_fen_top_1": (canopy, (0, 1)), "cut_fen_top_2": (canopy, (1, 1)),
    "cut_wood_fern_1": (fern, ()), "cut_wood_fern_2": (fern, (4, 7, 150, 88)),
    "cut_wood_bush_1": (bush, (["36272d", "4c3436", "664843"], 2)), "cut_wood_bush_2": (bush, (GREEN, 5, 164, 78)),
    "cut_wood_grass_1": (grass, (GREEN, 1)), "cut_wood_grass_2": (grass, (GREEN, 6, 96, 62, 0, 13)),
    "cut_wood_stump": (stump, (0,)), "cut_wood_rocks_1": (rocks, (0,)), "cut_wood_rocks_2": (rocks, (1,)), "cut_wood_log": (log, (0,)),
    "cut_wood_fence": (fence, ()), "cut_wood_mark": (mark, ()),
    "cut_fen_reeds_1": (reeds, (SEDGE, 1)), "cut_fen_reeds_2": (reeds, (SEDGE, 2, 116, 104)),
    "cut_fen_tails_1": (reeds, (SEDGE, 3, 128, 144, 3)), "cut_fen_tails_2": (reeds, (SEDGE, 4, 112, 122, 2)),
    "cut_fen_grass_1": (grass, (SEDGE, 9, 120, 78, 2)), "cut_fen_stump": (stump, (1,)), "cut_fen_post_1": (post, (0,)), "cut_fen_post_2": (post, (1,)), "cut_fen_log": (log, (1,)),
    "cut_wood_gate": (gate, (0,)), "cut_fen_gate": (gate, (1,)), "cut_wood_road": (wood_road, ()), "cut_fen_road": (fen_road, ())})


# How wide these two have always been, their dropped leaves counted.
WIDE = {"cut_wood_near_1": 804, "cut_wood_near_4": 692}


def standing(im, key=""):
    """Without its empty border at the sides and over it; the foot line and the middle stay where they are. The broken tree keeps the room over it: the
    game makes a tree by its height, and this one must not grow thicker than the others."""
    if key.endswith("_road"):
        return im
    x0, y0, x1, y1 = im.getbbox()
    y0 = 0 if key.startswith("cut_wood_") and key.endswith("_5") or "_top_" in key else y0
    half = max(im.width / 2 - x0, x1 - im.width / 2, WIDE.get(key, 0) / 2)
    x0, x1 = int(im.width / 2 - half), int(im.width / 2 + half)
    return im.crop((x0, y0 - y0 % 2, x1 + (x1 - x0) % 2, y1 + (y1 - y0 + y0 % 2) % 2))


def make(key):
    f, a = JOBS[key]
    im = standing(f(*a), key)
    im.save(ART / f"{key}@2x.webp", lossless=True, quality=60, method=3)
    return f"{key} {im.size}"


def look(folder):
    s, x, y, row = Image.new("RGB", (2600, 3000), (52, 78, 100)), 8, 8, 0
    for key in JOBS:
        im = Image.open(ART / f"{key}@2x.webp").convert("RGBA")
        k = min(.5, 420 / im.height)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        if x + im.width > 2590:
            x, y, row = 8, y + row + 10, 0
        s.paste(im, (x, y), im)
        x, row = x + im.width + 10, max(row, im.height)
    s.crop((0, 0, 2600, min(3000, y + row + 10))).save(Path(folder) / "wood.jpg", quality=93)


def main():
    if sys.argv[1:2] == ["look"]:
        return look(sys.argv[2])
    words = sys.argv[2:] if sys.argv[1:2] == ["some"] else [""]
    keys = [k for k in JOBS if any(w in k for w in words)]
    with ProcessPoolExecutor(6) as pool:
        for line in pool.map(make, keys):
            print(line)


if __name__ == "__main__":
    main()
