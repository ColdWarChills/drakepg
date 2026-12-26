#!/usr/bin/env python3
"""The mountain in snow the heroes' road goes through after the wood and the fen (2026-12-26, his "Build it" to the sketch in
docs/research/2026-12-26_mountain), drawn in ink and flat colour by the same hand and on the same table as scripts/climb_wood.py: late dusk, dark firs,
a cold stony road over a drop of ice. The sketch was bluer and cleaner than the wood and the fen, and all its firs were one fir: so here are greys,
browns and dry greens between the blues, six firs that are built differently, and things at the road's edge that somebody left there. Snow is never white:
the heroes and the monsters are the brightest thing there.

  python scripts/climb_snow.py                 all of it into src/assets/art, a minute (then run unity_art.py)
  python scripts/climb_snow.py some road fir   only the keys with these words in them
  python scripts/climb_snow.py look <folder>   everything side by side, from the pictures that are there

What it makes (Game/Fx/RoadStage.cs has the rows, Resources/Fx/PaperPeaks.shader the sky behind them, Resources/Fx/PaperRoad.shader lays the road):
  cut_snow_peak_1 to 4, cut_snow_ridge_1 to 3   the mountains, their feet cut off by the haze; no line on them
  cut_snow_far_1 to 4                           woods on the slopes, one with a watch tower
  cut_snow_mid_1 to 6, cut_snow_near_1 to 6     the firs, a crag, a hut, a fall of ice
  cut_snow_top_1 to 3                           boughs with snow and ice that hang in from above
  cut_snow_cairn sign rocks_ drift_ grass fir sledge lantern log skis fish barrel      at the road's edge
  cut_snow_road                                 the road and the wall of ice under it: four strips, as cut_wood_road
"""
import math
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import climb_wood as wood  # noqa: E402
from climb_cut import curve, hexed, ink, mix, oval, strip, turned  # noqa: E402
from climb_wood import CROSS, DEEP, FAR, INK, NEAR, ROAD, ROOM, TOP, Drawing, Lane, Limb, bark, blades, board, ground, knot, light, roots, shade, sheet, stones, stub  # noqa: E402

ART = wood.ART
# Every row: a fir's boughs (behind, on its dark side, on its lit side), the snow on them (its shadow, itself, its light), the trunk, the ink.
ROWS = {
    "far": dict(green=["566b7e", "566b7e", "60768a"], snow=["8391a6", "8391a6", "8391a6"], wood=["55657a"] * 3, line=(0, 0), ink=INK),
    "mid": dict(green=["36505b", "435d68", "50706f"], snow=["65778f", "8291a6", "9ea2b0"], wood=["454c59", "565963", "6b676e"], line=(1.5, 1.0), ink="1a2834"),
    "near": dict(green=["1a282c", "253838", "344c43"], snow=["4c5d75", "6f7f97", "9fa0aa"], wood=["362d35", "4b3e43", "6a5650"], line=(2.5, 1.35), ink=INK),
    "top": dict(green=["111a22", "18252d", "223439"], snow=["3a4a60", "566880", "78859a"], wood=["241e27", "2f2830", "40363b"], line=(1.4, 1.1), ink="0c1016"),
    "edge": dict(green=["22353a", "2f4746", "415c50"], snow=["63748d", "8a98ad", "b5b3b8"], wood=["4a3c3f", "66524b", "8a6f5c"], line=(2.2, 1.3), ink=INK)}
DRY = ["6d6350", "857a5e", "564f49"]
LICHEN = ["5f6650", "737860"]
ROCK = ["4c4a57", "5a5663", "67616a"]
ICE = ["3f5f7e", "6488a5", "a9c3cf"]
PLANK, PALE = ["574641", "6f5a4e", "8b715d"], "a58c74"


# --- What everything here is made of ---

def done(t, wide, colour=INK, foot=None):
    """The ink round it; everything that stands is cut off level at its foot first."""
    if foot is not None:
        t.a *= ground(t, foot)
    return wood.done(t, wide, colour)


def jag(a, b, rnd, amp=.16, deep=3):
    """A broken line from a to b, as rock breaks."""
    if deep == 0:
        return [a, b]
    f, o = rnd.uniform(.38, .62), rnd.uniform(-amp, amp)
    dx, dy = b[0] - a[0], b[1] - a[1]
    m = (a[0] + dx * f - dy * o, a[1] + dy * f + dx * o)
    return jag(a, m, rnd, amp, deep - 1)[:-1] + jag(m, b, rnd, amp, deep - 1)


def crack(t, a, b, rnd, wide=1.4, colour=None, inside=None):
    """A crack in stone: it breaks from place to place and does not swing."""
    p = np.array(jag(a, b, rnd, .16, 2), float)
    w = np.linspace(1, .2, len(p))[:, None] * wide * (.55, .1)
    t.put(np.concatenate([p - w, (p + w)[::-1]]), colour or t.line_ink, line=0, inside=inside)


def cover(t, polys):
    """Where on the whole table this shape lies."""
    out = np.zeros((t.H, t.W), np.float32)
    got = t._cut(polys if isinstance(polys, list) else [polys], 0, 2)
    if got:
        m, _, x, y = got
        out[y:y + m.shape[0], x:x + m.shape[1]] = m
    return out


def spray(long, wide, rnd, n=5):
    """A twig of needles as one toothed blade. It grows from (0, 0) upward."""
    sides = []
    for s in (-1, 1):
        q = [(s * wide * .16, 0)]
        for i in range(n):
            f = (i + .1) / n
            w = wide * .5 * min(1, .66 + f) * (1 - .80 * f)
            q += [(s * w * .46, -long * f), (s * w * rnd.uniform(.9, 1.16), -long * (f + .74 / n))]
        sides.append(q)
    return np.array(sides[0] + [(0, -long)] + sides[1][::-1])


def cap(t, pts, thick, rnd, tones, line=1.2, over=1.0, inside=None):
    """Snow that lies along the upper side of something, from left to right, and hangs over it in soft lobes, no two alike."""
    c = curve(pts, 8, closed=False)
    long = np.linalg.norm(np.diff(c, axis=0), axis=1).sum()
    n = max(3, int(long / max(7, thick * 1.7)))
    at = lambda f: c[min(len(c) - 1, int(f * (len(c) - 1)))]
    up = [tuple(at(f) + (0, -thick * math.sin(math.pi * min(.96, max(.04, f))) ** .5 * rnd.uniform(.82, 1.1))) for f in np.linspace(0, 1, max(4, n // 2 + 2))]
    low = []
    for i in range(n, 0, -1):
        f = (i - .5 + rnd.uniform(-.22, .22)) / n
        b = math.sin(math.pi * f) ** .5
        d = thick * over * b * rnd.uniform(.40, 1.25)
        low += [tuple(at(min(1, f + .24 / n)) + (0, d * .86)), tuple(at(max(0, f - .22 / n)) + (0, d)), (*(at(max(0, (i - 1) / n)) + (0, thick * .20 * over)), 1)]
    t.put(curve(up + low[:-1], 6), tones[1], line=line, side=thick * .55, lit=max(1, thick * .22), dark=tones[0], bright=tones[2], inside=inside)


def icicle(t, x, y, w, long, rnd, tones=ICE, line=1.1):
    b = rnd.uniform(-.1, .1) * w
    t.put(curve([(x - w / 2, y, 1), (x - w * .30, y + long * .35), (x - w * .10 + b, y + long * .72), (x + b, y + long, 1), (x + w * .14 + b, y + long * .66), (x + w * .34, y + long * .3), (x + w / 2, y, 1)], 6),
          tones[1], line=line, side=w * .42, lit=w * .15, dark=tones[0], bright=tones[2])


def drift(t, x0, x1, foot, high, rnd, tones, line=1.4, folds=1):
    """A heap of snow the wind has laid: a soft line, flatter to the left, and a fold or two in it."""
    n = max(3, int((x1 - x0) / 34))
    top = [(x0, foot + 5)] + [(x0 + (x1 - x0) * i / n, foot - high * math.sin(math.pi * (i / n) ** .85) ** .75 * rnd.uniform(.70, 1.06)) for i in range(1, n)] + [(x1, foot + 5)]
    body = np.concatenate([curve(top, 8, closed=False), [(x1, foot + 6), (x0, foot + 6)]])
    over = ground(t, foot)
    t.put(body, tones[1], line=line, side=high * .5, lit=1.8, dark=tones[0], bright=tones[2], inside=over)
    for i in range(folds):
        a, w = x0 + (x1 - x0) * rnd.uniform(.25, .55), (x1 - x0) * rnd.uniform(.16, .3)
        y = foot - high * rnd.uniform(.25, .5)
        t.stroke([(a, y), (a + w * .5, y - 2.4), (a + w, y + .8)], 1.6, tones[0], inside=over)


def dry(t, x, foot, n, high, rnd, line=1.1, spread=None):
    blades(t, x, foot, n, high, spread or high * .55, DRY, rnd, 3.6, line, .5)


def branch(t, way, big, green, rnd, line, edge, snow=None, load=.8, lit=1, ribs=True, up=True):
    """A fir's bough along `way`, from the trunk to its tip: twigs of needles hang from it to the outside, a few stand up; snow lies on it.
    `big`: how long a twig is; `load`: how much snow."""
    c = curve(way, 14, closed=False)
    long = np.linalg.norm(np.diff(c, axis=0), axis=1).sum()
    d = np.gradient(c, axis=0)
    m = max(3, int(long / (big * .40)))
    ps, seen = [strip(way, [big * .30, big * .24, big * .15, 1.2], 8)], []
    for i in range(m):
        f = (i + rnd.uniform(.25, .75)) / m
        k = int(f * (len(c) - 1))
        a = math.degrees(math.atan2(d[k][1], d[k][0]))
        # Halfway between where the bough goes and straight down.
        hang = a + ((90 - a + 180) % 360 - 180) * rnd.uniform(.52, .80)
        q = big * (.72 + .52 * math.sin(math.pi * (.12 + .74 * f))) * rnd.uniform(.82, 1.14)
        ps.append(turned(spray(q, q * .50, rnd), hang + 90, to=c[k]))
        seen.append((c[k], hang, q))
        if up and i % 2:
            s = 1 if way[-1][0] > way[0][0] else -1
            ps.append(turned(spray(q * .5, q * .30, rnd, 3), a - s * rnd.uniform(24, 44) + 90, to=c[k]))
    a = math.degrees(math.atan2(d[-1][1], d[-1][0]))
    down = 1 if way[-1][0] > way[0][0] else -1
    for o, g in ((-14, .66), (6, 1.0), (30, .84)):
        ps.append(turned(spray(big * g, big * .40 * g, rnd), a + down * o + 90, to=c[-3 if o == 6 else -7]))
    t.put(ps, green, line=line, side=big * .16 if lit else 0, lit=big * .055 if lit else 0, edge=edge, dark=shade(green, .74), bright=light(green, .15))
    if ribs:
        for p, hang, q in seen[::2]:
            w = np.array([math.cos(math.radians(hang)), math.sin(math.radians(hang))])
            t.stroke([tuple(p + w * q * .22), tuple(p + w * q * .5), tuple(p + w * q * .78)], line * .85, shade(green, .55))
    if snow and load > .12:
        a, b = rnd.uniform(.03, .16), rnd.uniform(.72, .95)
        cuts = [(a, b)] if load > .7 or long < big * 2.2 else [(a, a + (b - a) * .42), (a + (b - a) * .56, b)][rnd.integers(2) if load < .4 else 0:]
        for u, v in cuts:
            seg = [tuple(c[int(f * (len(c) - 1))] - (0, big * .05)) for f in np.linspace(u, v, 5)]
            cap(t, seg if seg[-1][0] > seg[0][0] else seg[::-1], big * (.16 + .13 * load) * rnd.uniform(.85, 1.15), rnd, snow, line * .9, 1.15)


def front(t, x, y, long, lean, big, green, rnd, line, edge, snow, load):
    """A bough that comes towards the eye: a short fan of twigs, a cushion on it."""
    ps = []
    for i in range(5):
        u = (i - 2) / 2 + rnd.uniform(-.12, .12)
        a = 90 - (lean + u * 34)
        q = long * (1 - .20 * abs(u)) * rnd.uniform(.86, 1.1)
        p = np.array([x + u * long * .22, y])
        ps.append(turned(spray(q, q * .46, rnd), a + 90, to=p))
    ps.append(oval(x, y + 1, long * .30, long * .20, 20))
    t.put(ps, green, line=line, side=big * .16, lit=big * .055, edge=edge, dark=shade(green, .74), bright=light(green, .15))
    for i in (0, 2, 3):
        c = (ps[i][0] + ps[i][-1]) / 2
        e = ps[i][len(ps[i]) // 2]
        t.stroke([tuple(c + (e - c) * f) for f in (.35, .6, .86)], line * .85, shade(green, .55))
    if snow and load > .3:
        w = long * rnd.uniform(.40, .56)
        cap(t, [(x - w + lean * .2, y + 4), (x + lean * .1, y - 2), (x + w + lean * .3, y + 5)], big * (.18 + .12 * load), rnd, snow, line * .9, 1.5)


# --- The firs. Places are shares of the picture's width and height, from the foot up. ---
# trunk: its way and how thick; crown: the lowest bough, the highest one, how many storeys; wide: how far the boughs reach at the bottom, to the left and to
# the right; hang: how steeply they fall; big: how long a twig is; load: how much snow; miss: how many boughs are gone; dead: from where to where it is bare.
FIRS = {
    # Slim as a candle, short boughs that hang close to it.
    0: dict(w=230, tint=("24394a", .25), trunks=[dict(way=[(0, 0), (.01, .3), (-.015, .65), (.01, .985)], thick=(.10, .075, .045, .010), crown=(.09, .955, 15), wide=(.33, .30), hang=1.15, big=22, load=.55, miss=.03)]),
    # Old and broad: heavy boughs with bent-up tips, a skirt to the ground, two tops.
    1: dict(w=400, trunks=[dict(way=[(.02, 0), (.02, .3), (-.01, .6), (-.015, .90)], thick=(.085, .07, .04, .008), crown=(.10, .84, 9), wide=(.45, .40), hang=.42, big=31, load=1, miss=0, turn=1),
                           dict(way=[(.02, .60), (.06, .74), (.065, .975)], thick=(.03, .025, .006), crown=(.68, .945, 5), wide=(.13, .15), hang=.7, big=22, load=.9, miss=0)]),
    # Bent by the wind and broken: the top hangs down by a strip of bark; the boughs are all on its lee side.
    2: dict(w=360, tint=("3a3f38", .35), trunks=[dict(way=[(-.17, 0), (-.12, .22), (-.02, .44), (.07, .64)], thick=(.115, .09, .07, .055), crown=(.12, .56, 6), wide=(.21, .42), hang=.55, big=28, load=.8, miss=.12, flat=1)], snapped=True),
    # Half bare: a long naked trunk with dead twigs and beards of lichen, a ragged crown.
    3: dict(w=270, tint=("4c4c34", .42), trunks=[dict(way=[(-.05, 0), (-.03, .25), (.03, .55), (0, .985)], thick=(.125, .10, .07, .012), crown=(.50, .955, 8), wide=(.40, .30), hang=.80, big=24, load=.4, miss=.10, dead=(.10, .50))]),
    # Two from one root, the smaller one leans away.
    4: dict(w=330, trunks=[dict(way=[(.03, 0), (.10, .2), (.20, .45), (.25, .70)], thick=(.07, .055, .035, .008), crown=(.13, .68, 9), wide=(.17, .20), hang=.95, big=21, load=.6, miss=.05),
                           dict(way=[(-.03, 0), (-.06, .25), (-.09, .6), (-.08, .985)], thick=(.09, .07, .045, .010), crown=(.17, .955, 12), wide=(.33, .25), hang=.75, big=25, load=.75, miss=.06)])}


def fir(kind, row, seed=0, h=420):
    look, spec = ROWS[row], FIRS[kind]
    w = spec["w"]
    t, rnd = Drawing(w + 40, h, 3 if row == "near" else 2), np.random.default_rng(300 + kind * 7 + seed)
    grow(t, rnd, spec, look, (w + 40) / 2, h - 4, w, h - 6, row)
    return done(t, look["line"][0], look["ink"], h - 4)


def grow(t, rnd, spec, look, x, b, w, h, row, foot=True):
    """One fir of FIRS on this table, its foot at (x, b)."""
    line, in_ = look["line"]
    green, snow, trunk = look["green"], look["snow"], look["wood"]
    if "tint" in spec:
        green = [hexed(mix(ink(c), ink(spec["tint"][0]), spec["tint"][1] * (.5 if row == "far" else 1))) for c in green]
    t.line_ink, edge, flat = look["ink"], look["ink"], row == "far"
    over = ground(t, b)
    s = h / 414
    for spot in spec["trunks"]:
        way = [(x + a * w, b - c * h) for a, c in spot["way"]]
        if spot["way"][0][1] == 0:
            way = wood.rooted(way, b)
        l = Limb(way, [w * v for v in spot["thick"]])
        lo, hi, n = spot["crown"]
        big, top = spot["big"] * s, spot["way"][-1][1]

        def on(share):
            """The trunk's middle at this height."""
            y = b - share * h
            i = int(np.argmin(np.abs(l.c[:, 1] - y)))
            return l.c[i]
        whole = list(l.polys)
        if foot and spot["way"][0][1] == 0:
            whole += roots(x + spot["way"][0][0] * w, b, w, h, [(-.05, -.20, .07, .07), (.05, .20, .06, .07), (.0, .09, .03, .05)])
        # Behind the trunk: a dark mass of boughs, so that one does not see through it everywhere.
        reach = lambda f, side: w * (spot["wide"][0 if side < 0 else 1] * (1 - f) ** (.62 if spot.get("flat") else .86) + .020)
        for i in range(n):
            f = i / (n - 1)
            p = on(lo + (hi - lo) * f)
            for side in (-1, 1):
                long = reach(f, side) * .72
                if flat or long < 12 * s or rnd.random() < spot["miss"] * 2 or p[1] + big * 1.1 + long * .62 * spot["hang"] > b:
                    continue
                q = [tuple(p + (0, big * .3)), tuple(p + (side * long * .5, big * .3 + long * .22 * spot["hang"])), tuple(p + (side * long, big * .35 + long * .62 * spot["hang"]))]
                branch(t, q, big, green[0], rnd, in_ * .8, edge, None, lit=0, ribs=False, up=False)
        t.put(whole, trunk[0], line=line * .4, side=w * .02, lit=1.4 if not flat else 0, bright=trunk[1], inside=over)
        if not flat:
            bark(t, l, rnd, 6 if row == "near" else 4, wide=in_)
        if "dead" in spot and not flat:
            bare(t, l, rnd, spot["dead"], look, w, h, on)
        for i in range(n):
            f = i / (n - 1)
            p = on(lo + (hi - lo) * f)
            order = [-1, 1] if rnd.random() < .5 else [1, -1]
            for side in order:
                if rnd.random() < spot["miss"]:
                    continue
                long = reach(f, side) * rnd.uniform(.84, 1.10)
                fall = spot["hang"] * rnd.uniform(.85, 1.15) * (1 - .45 * f)
                if foot:
                    long = min(long, max(big, (b - p[1] - big * .5) / max(.1, .74 * fall + .10)))
                start = p + (0, rnd.uniform(-5, 5) * s)
                lift = -.10 * long if spot.get("turn") else 0
                q = [tuple(start), tuple(start + (side * long * .34, long * .13 * fall + lift * .4)), tuple(start + (side * long * .70, long * .46 * fall)), tuple(start + (side * long, long * .74 * fall + lift))]
                branch(t, q, big * (1 - .34 * f), green[2 if side > 0 else 1], rnd, in_, edge, snow, spot["load"], lit=not flat, ribs=not flat)
            if rnd.random() > .22 + spot["miss"] * 1.6 and reach(f, 1) > 9 * s:
                a = big * (1.16 - .46 * f) * rnd.uniform(.86, 1.12)
                o = (rnd.uniform(.08, .40) if rnd.random() < .6 else -rnd.uniform(.08, .36)) * reach(f, 1)
                front(t, p[0] + o, p[1] - 2 * s, a, rnd.uniform(-10, 16), big, green[1 if o < 0 else 2], rnd, in_ if not flat else 0, edge, snow, spot["load"])
        if top > .6 and not spec.get("snapped"):
            e = l.c[-1]
            tip = [turned(spray(big * 1.0, big * .42, rnd), a, to=e + (0, big * g)) for a, g in ((2, .45), (-26, .75), (28, .8))]
            t.put(tip, green[2], line=in_, side=big * .12, lit=big * .05, edge=edge)
        if spec.get("snapped"):
            snap(t, l, rnd, look, green, snow, in_, edge, big, s)
    if foot and not flat:
        # What it stands in: a heap of snow with grass and a stone in it.
        m = max(abs(q[0]) for sp in spec["trunks"] for q in sp["way"][:1]) * w
        far, near = x - m - w * .20, x + m + w * .24
        dry(t, far + 14, b - 6, 7, 26 * s, rnd, in_)
        wood.rock(t, near - 30, b, 38 * s, 20 * s, hexed(mix(ink(ROCK[1]), ink(look["wood"][1]), .5)), rnd, 1)
        drift(t, far - 12, near + 6, b, 17 * s, rnd, snow, in_)
        dry(t, x + m + w * .05, b + 1, 5, 17 * s, rnd, in_)


def bare(t, l, rnd, span, look, w, h, on):
    """The naked part of a trunk: twigs like bones, stubs, a knot, lichen that hangs from it like beards."""
    trunk, in_ = look["wood"], look["line"][1]
    for i, (f, side, long, up) in enumerate(((.02, 1, .24, .1), (.22, -1, .30, -.12), (.40, 1, .36, .06), (.56, -1, .20, .15), (.74, 1, .27, -.10), (.90, -1, .36, -.06))):
        p = on(span[0] + (span[1] - span[0]) * f)
        e = p + (side * long * w, -up * long * w)
        m = p + (side * long * w * .5, -up * long * w * .5 - 7)
        ps = [strip([tuple(p), tuple(m), tuple(e)], [w * .030, w * .020, 1.2], 8)]
        for g, k in ((.45, -1), (.62, 1), (.80, -1)):
            q = p + (e - p) * g + (0, -4)
            ps.append(strip([tuple(q), tuple(q + (side * 11, k * 8)), tuple(q + (side * 18, k * 17))], [3.2, 2.4, .9], 6))
        t.put(ps, trunk[1 if side > 0 else 0], line=in_, side=1.6)
        if i in (1, 2, 5):
            for g in (.40, .62):
                q = p + (e - p) * g + (0, -4)
                n = 7
                ps = [strip([(q[0] + (j - 3) * 2.6, q[1] - 1), (q[0] + (j - 3) * 2.9 + rnd.uniform(-2, 2), q[1] + (15 - 2.2 * abs(j - 3)) * rnd.uniform(.6, 1.1)), (q[0] + (j - 3) * 2.2, q[1] + (30 - 5 * abs(j - 3)) * rnd.uniform(.7, 1.1))], [4.4, 3, .7], 6) for j in range(n)]
                t.put(ps, LICHEN[0] if look is ROWS["near"] else hexed(mix(ink(LICHEN[0]), ink(look["green"][2]), .5)), line=in_, side=2, lit=1)
        if i in (2, 5):
            cap(t, [tuple(p + (e - p) * a + (0, -7)) for a in ((.2, .45, .7) if side > 0 else (.7, .45, .2))], 5, rnd, look["snow"], in_)
    stub(t, l, .30, -1, w * .07, w * .055, trunk[0], trunk[2])
    p = l.at(.36, .05)
    knot(t, p[0], p[1], w * .034, trunk[1])


def snap(t, l, rnd, look, green, snow, in_, edge, big, s):
    """Where the bent one broke: pale splinters, and its top that still hangs there, upside down."""
    trunk, e = look["wood"], l.at(1)
    way = l.turn(1)
    r = l.w[-1] / 2
    hang = e + (r * 1.5, 10 * s)
    down = [tuple(e + (r * .3, -4 * s)), tuple(hang + (16 * s, 6 * s)), tuple(hang + (34 * s, 60 * s)), tuple(hang + (26 * s, 150 * s))]
    t.put(strip(down, [r * 1.7, r * 1.6, r * 1.1, 2]), trunk[1], line=in_, side=4 * s, lit=1.4)
    c = curve(down, 14, closed=False)
    for i in range(6):
        f = .92 - .62 * i / 5
        p = c[int(f * (len(c) - 1))]
        for side in (-1, 1):
            long = (16 + 42 * (1 - f)) * s
            # They grew upwards once; now they hang folded back over themselves.
            branch(t, [tuple(p), tuple(p + (side * long * .7, 2 * s)), tuple(p + (side * long, long * .55))], big * .66, green[2 if side > 0 else 1], rnd, in_, edge, snow, .35)
    t.put(turned(np.array([(-r, 9), (-r * .9, -9), (-r * .5, -3), (-r * .25, -22), (r * .1, -5), (r * .45, -30), (r * .6, -7), (r, -13), (r, 9)]) * (1, s), way, to=e), hexed(mix(ink(trunk[2]), ink(PALE), .45)), line=in_, side=3)
    t.put(turned(np.array([(-r * .96, 14), (-r * .96, 5), (r * .96, 5), (r * .96, 14)]) * (1, s), way, to=e), trunk[0], line=0)
    cap(t, [tuple(e + (-r * 1.1, 2)), tuple(e + (-r * .2, -3))], 6 * s, rnd, snow, in_)


# --- Rock, ice, and what people built ---

SHAPES = (
    [(-.50, 0), (-.46, -.40), (-.34, -.58), (-.26, -.62), (-.16, -.95), (.06, -1), (.20, -.74), (.34, -.68), (.42, -.30), (.50, 0)],
    [(-.50, 0), (-.44, -.55), (-.30, -.66), (-.20, -.90), (.10, -1), (.32, -.92), (.40, -.52), (.47, -.40), (.50, 0)],
    [(-.50, 0), (-.40, -.52), (-.12, -.78), (.02, -1), (.22, -.90), (.30, -.55), (.46, -.42), (.50, 0)],
    [(-.50, 0), (-.48, -.70), (-.42, -.93), (-.30, -1), (-.16, -.97), (-.10, -.89), (.14, -.87), (.26, -.85), (.42, -.83), (.47, -.66), (.50, 0)])


def crag(t, x, foot, w, h, tone, rnd, snow, thick=8, line=1.8, shape=0, cracks=5):
    """A rock that stands: a broken outline, a dark plane to the left, planes to the light, cracks, snow on whatever looks up."""
    o = [(x + a * w, foot + c * h) for a, c in SHAPES[shape]]
    p = []
    for a, b in zip(o, o[1:]):
        p += jag(a, b, rnd, .08, 2)[:-1]
    p = [(o[0][0], foot + 8)] + p + [o[-1], (o[-1][0], foot + 8)]
    over = ground(t, foot)
    t.put(np.array(p), tone, line=line, side=w * .05, lit=2, inside=over)
    on = cover(t, np.array(p)) * over
    k = min(range(len(o)), key=lambda i: o[i][1])
    a = o[k]
    ridge = jag((a[0] - w * .03, a[1] - 9), (x + w * .02, foot + 9), rnd, .13, 3)
    t.put(np.array(ridge + [(x - w, foot + 9), (x - w, foot - h * 1.2)]), shade(tone, .74), line=0, inside=on)
    side = jag((a[0] + w * .10, a[1] + h * .04), (x + w * .33, foot - h * .10), rnd, .14, 3)
    t.put(np.array([(a[0] + w * .02, a[1] - 9)] + side + [(x + w, foot - h * .16), (x + w, foot - h * 1.2)]), light(tone, .17), line=0, inside=on)
    # Steps in the dark plane, and one in the light.
    for u, v, long, deep, c in ((-.34, -.36, .22, .12, shade(tone, .58)), (-.20, -.66, .16, .14, shade(tone, .58)), (-.26, -.14, .24, .09, shade(tone, .60)), (.10, -.30, .20, .11, shade(tone, .80))):
        q = jag((x + u * w, foot + v * h), (x + (u + long) * w, foot + (v - deep * .5) * h), rnd, .14, 2) + jag((x + (u + long * .8) * w, foot + (v + deep * .5) * h), (x + (u + .02) * w, foot + (v + deep) * h), rnd, .14, 2)
        t.put(np.array(q), c, line=0, inside=on)
    for _ in range(cracks):
        q = (x + rnd.uniform(-.34, .34) * w, foot - h * rnd.uniform(.25, .85))
        m = (q[0] + rnd.uniform(-.10, .12) * w, q[1] + h * rnd.uniform(.08, .20))
        crack(t, q, m, rnd, line * 1.3, inside=on)
        if rnd.random() < .5:
            crack(t, m, (m[0] + rnd.uniform(-.14, .14) * w, m[1] + h * rnd.uniform(.03, .09)), rnd, line, inside=on)
    # Lichen, the only thing that likes it here.
    if h > 60:
        for u, v in ((-.20, -.30), (.20, -.52), (.02, -.72)):
            a, c = x + (u + rnd.uniform(-.06, .06)) * w, foot + v * h
            for j in range(4):
                g = rnd.uniform(.02, .05) * w
                t.put(oval(a + (j - 1.5) * w * .05, c + rnd.uniform(-.03, .03) * h, g * 1.2, g * .8, 24, .4, int(a) + j), hexed(mix(ink(tone), ink(LICHEN[1]), .22)), line=0, inside=on)
    run = []
    for q1, q2 in list(zip(o, o[1:])) + [((0, 0), (0, 9))]:
        if abs(q2[0] - q1[0]) > abs(q2[1] - q1[1]) * .55 and q2[0] != q1[0]:
            run += [q1, q2] if not run else [q2]
        elif run:
            cap(t, run, thick, rnd, snow, line * .75)
            run = []
    return on


def rocky(row, seed=0, w=300, h=420):
    """A crag beside the road with a crooked little fir on it. It keeps the room over it: the game makes everything in a row by its height."""
    look = ROWS[row]
    t, rnd, x, b = Drawing(w, h, 3 if row == "near" else 2), np.random.default_rng(81 + seed), w / 2, h - 4
    line, in_ = look["line"]
    t.line_ink = look["ink"]
    tone = {"mid": ["4d5563", "5a606c"], "near": ["403e4b", "4e4a56"]}[row]
    small = dict(FIRS[0], trunks=[dict(FIRS[0]["trunks"][0], way=[(-.04, 0), (.05, .3), (.02, .65), (.05, .985)], big=30, crown=(.12, .95, 8), wide=(.40, .44), miss=.1)])
    grow(t, rnd, small, look, x + 46, b - 128, 120, 170, row, foot=False)
    crag(t, x - 20, b, 210, 236, tone[0], rnd, look["snow"], 11, in_ * 1.3, 0, 7)
    crag(t, x + 72, b, 128, 138, tone[1], rnd, look["snow"], 9, in_ * 1.3, 2)
    for a, l in ((-4, 26), (8, 38), (19, 20)):
        icicle(t, x + 82 + a, b - 92, 9, l, rnd, line=in_)
    crag(t, x - 98, b, 78, 70, tone[1], rnd, look["snow"], 7, in_ * 1.3, 1, 3)
    dry(t, x - 52, b - 5, 9, 32, rnd, in_)
    drift(t, x - 146, x + 60, b, 18, rnd, look["snow"], in_)
    drift(t, x + 20, x + 146, b, 14, rnd, look["snow"], in_)
    return done(t, line, look["ink"], b)


def fall(row, w=380, h=420):
    """A waterfall that has stopped between two crags: long runs of ice, a frozen pool."""
    look = ROWS[row]
    t, rnd, x, b = Drawing(w, h, 3 if row == "near" else 2), np.random.default_rng(14), w / 2, h - 4
    line, in_ = look["line"]
    t.line_ink = look["ink"]
    high = 292
    tone = {"mid": "4d5563", "near": "403e4b"}[row]
    small = dict(FIRS[0], trunks=[dict(FIRS[0]["trunks"][0], way=[(-.04, 0), (.03, .3), (.10, .65), (.08, .985)], big=34, crown=(.10, .95, 7), wide=(.40, .44), miss=.1)])
    grow(t, rnd, small, look, x + 84, b - 296, 92, 112, row, foot=False)
    grow(t, rnd, small, look, x + 122, b - 270, 70, 76, row, foot=False)
    crag(t, x + 6, b, 316, 352, tone, rnd, look["snow"], 12, in_ * 1.3, 3, 8)
    t.put(np.array([(x - 74, b), (x - 66, b - high), (x + 74, b - high), (x + 84, b)]), "24384f", line=0)
    runs = [(-56, 36, .60, 0), (52, 44, .72, 1), (-28, 42, .86, 1), (26, 44, .97, 2), (-2, 36, .80, 3), (-48, 24, .93, 2), (66, 26, .92, 2)]
    tones = ["384f66", "456078", "547087", "6d879b"]
    for dx, wide, long, c in runs:
        a, y1 = x + dx, b - high + high * long
        way = [(a - wide * .50, b - high - 4), (a - wide * .60, b - high * .7), (a - wide * .40, y1 - high * .20), (a - wide * .30, y1 - 12), (a - wide * .04, y1 + 13), (a + wide * .22, y1 - 10), (a + wide * .42, y1 - high * .24), (a + wide * .62, b - high * .68), (a + wide * .5, b - high - 4)]
        t.put(curve([(*way[0], 1)] + way[1:-1] + [(*way[-1], 1)], 8), tones[c], line=in_, side=wide * .30, lit=wide * .10, dark=shade(tones[c], .74), bright="98adb9")
        for u in (-.16, .14):
            t.stroke([(a + wide * u, b - high + 16), (a + wide * (u + .05), b - high * .66), (a + wide * u * .8, y1 - high * rnd.uniform(.16, .34))], in_ * 1.1, shade(tones[c], .62))
    crag(t, x - 118, b, 128, 316, tone, rnd, look["snow"], 11, in_ * 1.3, 1, 8)
    crag(t, x + 122, b, 122, 262, light(tone, .06), rnd, look["snow"], 11, in_ * 1.3, 2, 8)
    cap(t, [(x - 78, b - high + 5), (x - 24, b - high - 4), (x + 34, b - high - 2), (x + 90, b - high + 6)], 17, rnd, look["snow"], in_, 1.3)
    for a, wide, high_ in ((-40, 66, 22), (30, 74, 26), (72, 40, 16)):
        wood.rock(t, x + a, b, wide, high_, "57748c", rnd, 1)
    dry(t, x - 154, b - 4, 7, 26, rnd, in_)
    drift(t, x - 188, x - 44, b, 20, rnd, look["snow"], in_)
    drift(t, x + 62, x + 188, b, 17, rnd, look["snow"], in_)
    return done(t, line, look["ink"], b)


def roof(t, pts, thick, rnd, snow, line):
    """A roof's plane under snow: the boards' ends are seen at its lower edge."""
    t.put(np.array(pts), snow[1], line=line, side=4, lit=2, dark=snow[0], bright=snow[2])


def hut(row="mid", w=330, h=420):
    """A hunter's hut in the snow, a light in its window, wood beside it; a slim fir behind it."""
    look = ROWS[row]
    t, rnd, x, b = Drawing(w, h, 2), np.random.default_rng(31), w / 2, h - 4
    line, in_ = look["line"]
    t.line_ink, snow = look["ink"], look["snow"]
    grow(t, rnd, FIRS[0], look, x - 98, b, 170, 330, row)
    grow(t, rnd, FIRS[3], look, x + 108, b, 170, 262, row)
    wall, dark = "4f4a50", "3a3943"
    # The gable end looks at us, the long side lies in its own shadow to the left.
    t.put(np.array([(x - 86, b + 4), (x - 86, b - 62), (x - 6, b - 66), (x - 6, b + 4)]), dark, line=in_)
    for i in range(1, 5):
        y = b - 62 + i * 13.4
        t.stroke([(x - 85, y), (x - 46, y - 1.6), (x - 7, y - .8)], in_ * 1.1)
    t.put(np.array([(x - 8, b + 4), (x - 8, b - 64), (x + 30, b - 122), (x + 70, b - 62), (x + 70, b + 4)]), wall, line=in_, side=3, lit=1.4)
    for i in range(8):
        y = b - 104 + i * 13.4
        q = max(0, (b - 64 - y)) * .66
        t.stroke([(x - 7 + q, y), (x + 30, y - 1.2), (x + 69 - q, y + .4)], in_ * 1.1)
    t.put(np.array([(x + 34, b + 4), (x + 34, b - 42), (x + 56, b - 43), (x + 56, b + 4)]), "3c3036", line=in_, side=2)
    t.put(oval(x + 38, b - 20, 1.6, 1.6, 12), INK, line=0)
    # Its window: the only warm thing in the wood.
    t.put(np.array([(x + 2, b - 50), (x + 24, b - 51), (x + 24, b - 29), (x + 2, b - 28)]), "6a4f42", line=in_)
    t.put(np.array([(x + 5, b - 47), (x + 21, b - 48), (x + 21, b - 32), (x + 5, b - 31)]), "d9a35e", line=0)
    t.put(np.array([(x + 5, b - 47), (x + 13, b - 47.5), (x + 5, b - 36)]), "ecc583", line=0)
    t.stroke([(x + 13, b - 48), (x + 13, b - 31)], 1.5, "3a2c30", taper=False)
    t.stroke([(x + 5, b - 39.5), (x + 21, b - 40)], 1.5, "3a2c30", taper=False)
    # The chimney and the roof.
    t.put(np.array([(x - 50, b - 100), (x - 50, b - 138), (x - 33, b - 139), (x - 33, b - 100)]), "545362", line=in_, side=4, lit=1.4)
    t.put(curve([(x - 100, b - 58), (x - 92, b - 74), (x - 70, b - 112), (x - 62, b - 127), (x - 20, b - 131), (x + 32, b - 134), (x + 20, b - 104), (x - 8, b - 58), (x - 20, b - 50), (x - 36, b - 55), (x - 58, b - 49), (x - 78, b - 54)], 8), snow[1], line=in_ * 1.2, side=9, lit=2.4, dark=snow[0], bright=snow[2])
    t.put(curve([(x + 24, b - 130), (x + 36, b - 137), (x + 52, b - 112), (x + 84, b - 60), (x + 80, b - 50), (x + 68, b - 54), (x + 46, b - 88)], 8), snow[1], line=in_ * 1.2, side=4, lit=2.4, dark=snow[0], bright=snow[2])
    cap(t, [(x - 53, b - 138), (x - 41, b - 141), (x - 30, b - 139)], 6, rnd, snow, in_)
    for a, l in ((-74, 14), (-64, 20), (-40, 12), (-26, 17)):
        icicle(t, x + a, b - 52, 6, l, rnd, line=in_)
    # Firewood under the eaves.
    for i in range(3):
        for j in range(5 - i):
            t.put(oval(x - 74 + j * 11 + i * 5.5, b - 6 - i * 9.4, 5.6, 5.2, 18, .06, i * 5 + j), "7c675c", line=in_, side=1.4)
    drift(t, x - 150, x - 10, b, 10, rnd, snow, in_)
    drift(t, x + 52, x + 158, b, 20, rnd, snow, in_)
    dry(t, x + 96, b, 7, 24, rnd, in_)
    return done(t, line, look["ink"], b)


def slope(kind, w=640, h=420):
    """Woods far off on a slope of snow: flat shapes without a line. The third has a watch tower on its rock, a light in it."""
    look = ROWS["far"]
    t, rnd, b = Drawing(w, h, 2), np.random.default_rng(140 + kind), h - 4
    over = ground(t, b)
    snow, dark = look["snow"][1], "74849b"
    line = {0: [(-20, 40), (120, 74), (260, 62), (420, 40), (660, 22)], 1: [(-20, 24), (150, 38), (330, 78), (500, 84), (660, 42)], 2: [(-20, 30), (160, 42), (300, 96), (430, 60), (660, 26)], 3: [(-20, 70), (130, 88), (300, 52), (480, 30), (660, 34)]}[kind]
    c = curve([(a, b - y) for a, y in line], 20, closed=False)
    # The slope runs out at both sides, so that one lies over the next without a step.
    c[:, 1] = b + 6 - (b + 6 - c[:, 1]) * np.sin(np.clip(np.minimum(c[:, 0], w - c[:, 0]) / 120, 0, 1) * math.pi / 2)
    at = lambda x: float(np.interp(x, c[:, 0], c[:, 1]))
    spots = {0: [(58, 150, 0), (108, 220, 3), (170, 178, 1), (226, 262, 0), (290, 170, 4), (352, 214, 1), (404, 130, 0), (470, 168, 0), (540, 110, 1), (590, 140, 0)],
             1: [(40, 120, 1), (96, 176, 0), (150, 130, 0), (286, 190, 1), (340, 270, 0), (396, 206, 4), (452, 236, 3), (516, 158, 0), (572, 190, 1)],
             2: [(46, 150, 0), (100, 190, 1), (160, 134, 0), (400, 150, 0), (452, 206, 1), (506, 150, 4), (570, 122, 0)],
             3: [(50, 210, 1), (112, 268, 0), (160, 200, 4), (214, 160, 0), (330, 120, 0), (378, 164, 1), (560, 150, 0), (604, 108, 1)]}[kind]
    if kind == 2:
        x, y = 300, at(300) + 6
        t.put(np.array(jag((x - 74, y + 30), (x - 30, y - 34), rnd, .12, 3) + jag((x + 26, y - 38), (x + 70, y + 26), rnd, .12, 3)), "6a7990", line=0)
        t.put(np.array(jag((x + 2, y - 37), (x + 26, y - 38), rnd, .1, 2) + jag((x + 26, y - 38), (x + 70, y + 26), rnd, .12, 3) + [(x + 20, y + 20)]), "8b8d9c", line=0)
        t.put(np.array([(x - 19, y - 30), (x - 16, y - 136), (x + 17, y - 136), (x + 21, y - 30)]), "56667d", line=0)
        t.put(np.array([(x + 4, y - 30), (x + 4, y - 136), (x + 17, y - 136), (x + 21, y - 30)]), "7d7f8f", line=0)
        t.put(np.array([(x - 25, y - 134), (x - 25, y - 160), (x - 16, y - 160), (x - 16, y - 150), (x - 8, y - 150), (x - 8, y - 160), (x + 3, y - 160), (x + 3, y - 150), (x + 12, y - 150), (x + 12, y - 160), (x + 25, y - 160), (x + 25, y - 134)]), "5d6d84", line=0)
        t.put(np.array([(x - 30, y - 158), (x, y - 206), (x + 30, y - 158)]), "4e5d75", line=0)
        t.put(np.array([(x, y - 206), (x + 30, y - 158), (x + 8, y - 158)]), "8c93a5", line=0)
        t.put(np.array([(x - 6, y - 118), (x + 3, y - 118), (x + 3, y - 101), (x - 6, y - 101)]), "d8a766", line=0)
        t.put(np.array([(x + 14, y - 30), (x + 15, y - 66), (x + 48, y - 60), (x + 50, y - 22)]), "56667d", line=0)
        t.put(np.array([(x + 10, y - 64), (x + 32, y - 84), (x + 54, y - 58)]), "8391a6", line=0)
    order = sorted(spots, key=lambda q: at(q[0]) + q[1] * .02)
    for i, (x, high, k) in enumerate(order):
        spec = dict(FIRS[k])
        spec["trunks"] = [dict(q, crown=(q["crown"][0], q["crown"][1], max(4, int(q["crown"][2] * .62))), big=q["big"] * 1.45) for q in spec["trunks"]]
        grow(t, rnd, spec, look, x, at(x) + 8, spec["w"] * high / 420, high, "far", foot=False)
    t.put(np.concatenate([c, [(w + 20, b + 9), (-20, b + 9)]]), snow, line=0, inside=over)
    # Blue shadows across the slope.
    for i in range(7):
        x, wide = rnd.uniform(20, w - 60), rnd.uniform(60, 150)
        y = at(x) + rnd.uniform(9, 40)
        t.put(strip([(x - wide / 2, y + 3), (x, y - 1), (x + wide / 2, y + rnd.uniform(-3, 5))], [.8, 6, 1], 8), dark, line=0, inside=over * cover(t, np.concatenate([c, [(w + 20, b + 9), (-20, b + 9)]])))
    return done(t, 0, foot=b)


# --- The mountains: planes in the light and in the shade, snow above, their feet in the haze ---

PEAKS = {"far": dict(lit="b08a86", mid="90798a", shade="5d6883", soft="69738c", deep="525e7a", snow="d2aa98", cold="7f8aa2"),
         "near": dict(lit="a47e74", mid="7a6a78", shade="47546e", soft="525f78", deep="3f4c66", snow="c9a08c", cold="6d7b95")}


def peak(t, ax, ay, lx, rx, base, c, rnd, lean=.10, spurs=6, inside=None):
    """A mountain: its ridge comes down from the top towards us, to the right of it lies the light, spurs like a comb on both sides."""
    hh = base - ay

    def flank(x):
        a = (ax + (x - ax) * rnd.uniform(.22, .32), ay + hh * rnd.uniform(.36, .46))
        b = (ax + (x - ax) * rnd.uniform(.50, .62), ay + hh * rnd.uniform(.60, .70))
        return jag((ax, ay), a, rnd, .13, 4)[:-1] + jag(a, b, rnd, .14, 3)[:-1] + jag(b, (x, base), rnd, .09, 3)
    left, right = flank(lx), flank(rx)
    mid = jag((ax, ay), (ax + (rx - ax) * lean, base), rnd, .13, 4)
    whole = np.array(left[::-1] + right[1:])
    on = cover(t, whole)
    if inside is not None:
        on = on * inside
    t.put(whole, c["shade"], line=0, inside=on)
    t.put(np.array(mid + right[::-1]), c["lit"], line=0, inside=on)
    at = lambda p, f: (lambda i, u: (p[i][0] + (p[i + 1][0] - p[i][0]) * u, p[i][1] + (p[i + 1][1] - p[i][1]) * u))(min(len(p) - 2, int(f * (len(p) - 1))), f * (len(p) - 1) - min(len(p) - 2, int(f * (len(p) - 1))))
    for i in range(spurs):
        f = .10 + .82 * i / spurs + rnd.uniform(-.03, .03)
        p, q, r = at(mid, f), at(right, min(.99, f + rnd.uniform(.16, .28))), rnd.uniform(.45, .94)
        e = (p[0] + (q[0] - p[0]) * r, p[1] + (q[1] - p[1]) * r + hh * .05)
        back = at(mid, min(1, f + rnd.uniform(.08, .14)))
        m = ((p[0] + e[0]) / 2 - hh * .02, (p[1] + e[1]) / 2 + hh * rnd.uniform(.06, .11))
        t.put(np.array(jag(p, e, rnd, .12, 3) + jag(e, m, rnd, .14, 2)[1:] + jag(m, back, rnd, .14, 2)[1:]), c["shade"] if i % 3 else c["mid"], line=0, inside=on)
    for i in range(spurs):
        f = .06 + .84 * i / spurs + rnd.uniform(-.03, .03)
        p, q, r = at(mid, f), at(left, min(.99, f + rnd.uniform(.14, .26))), rnd.uniform(.5, .96)
        e = (p[0] + (q[0] - p[0]) * r, p[1] + (q[1] - p[1]) * r + hh * .04)
        back = at(mid, min(1, f + rnd.uniform(.05, .10)))
        m = ((p[0] + e[0]) / 2 + hh * .02, (p[1] + e[1]) / 2 + hh * rnd.uniform(.05, .09))
        t.put(np.array(jag(p, e, rnd, .12, 3) + jag(e, m, rnd, .14, 2)[1:] + jag(m, back, rnd, .14, 2)[1:]), c["soft"] if i % 2 else c["deep"], line=0, inside=on)
    # Snow from the top down in tongues, warm in the light and cold in the shade.
    for path, tone, far in ((right, c["snow"], 1), (left, c["cold"], -1)):
        tongues, n = [], 5
        for i in range(n, -1, -1):
            f = i / n
            edge_ = at(path, .40 * rnd.uniform(.85, 1.1) if i == n else .32)
            mid_ = at(mid, .30)
            x = mid_[0] + (edge_[0] - mid_[0]) * f
            deep = ay + hh * (.17 + (.20 if i % 2 else .05) * rnd.uniform(.7, 1.2) + .10 * f)
            tongues.append((x, deep))
        top = [at(path, f) for f in np.linspace(0, .42, 12)]
        t.put(np.array(sum([jag(a, b, rnd, .12, 2)[:-1] for a, b in zip([mid[0]] + top[:0] + tongues[::-1], tongues[::-1] + [top[-1]])], []) + top[::-1]), tone, line=0, inside=on * cover(t, np.array(mid + (right if far > 0 else left)[::-1])))


def range_(row, kind, w=900, h=360):
    """One mountain with a shoulder or a smaller one beside it; the haze takes its feet away in soft waves."""
    t, rnd, c = Drawing(w, h, 2.2), np.random.default_rng((60 if row == "far" else 90) + kind), PEAKS[row]
    x, a = np.arange(t.W) / t.k, 14
    line = h - 34 + a * np.sin(x / w * 2 * math.pi * 1.5 + kind) + a * .5 * np.sin(x / w * 2 * math.pi * 3.7 + kind * 2)
    # The feet run out at both ends.
    line = line - 70 * np.clip(1 - np.minimum(x, w - x) / 170, 0, 1) ** 1.6
    air = np.clip((line - np.arange(t.H)[:, None] / t.k) * t.k + .5, 0, 1).astype(np.float32)
    if row == "far":
        sets = [[(250, 96, 30, 520, .2, 5), (640, 150, 430, 890, .2, 5), (440, 10, 120, 800, .12, 8)],
                [(690, 70, 470, 890, .16, 6), (330, 6, 14, 640, .10, 8), (560, 170, 400, 760, .3, 4)],
                [(180, 140, 14, 400, .2, 5), (560, 4, 230, 886, .16, 9), (330, 120, 160, 540, .2, 5)],
                [(300, 58, 30, 600, .16, 7), (600, 22, 330, 888, .12, 8), (450, 150, 300, 640, .24, 4)]][kind]
    else:
        sets = [[(300, 40, 14, 640, .16, 7), (640, 130, 420, 890, .2, 5)],
                [(600, 10, 280, 890, .14, 8), (250, 120, 12, 500, .2, 6)],
                [(200, 90, 12, 430, .2, 6), (450, 30, 190, 760, .16, 8), (730, 150, 560, 890, .2, 5)]][kind]
    for ax, ay, lx, rx, lean, spurs in sets:
        peak(t, ax, ay, lx, rx, h, c, rnd, lean, spurs, air)
    return done(t, 0)


# --- What hangs in from above ---

def canopy(kind, w=560, h=200):
    look = ROWS["top"]
    t, rnd = Drawing(w, h, 3), np.random.default_rng(170 + kind)
    t.line_ink = edge = look["ink"]
    in_, green, snow = look["line"][1], look["green"], look["snow"]
    # A dark roof of boughs right under the edge, then two or three that come lower, with snow and ice on them.
    for i in range(8):
        x = 40 + i * 66 + rnd.uniform(-12, 12)
        s = -1 if (i + kind) % 2 else 1
        branch(t, [(x - s * 50, -6), (x, rnd.uniform(4, 12)), (x + s * 62, rnd.uniform(20, 40))], 44, green[0], rnd, in_, edge, None, lit=1, up=False)
    ways = {0: [([(-20, 14), (110, 26), (230, 48), (330, 92)], 50), ([(590, 6), (490, 14), (420, 26), (350, 44)], 42)],
            1: [([(588, 18), (470, 26), (350, 44), (250, 84)], 50), ([(-24, 4), (60, 12), (130, 22), (196, 42)], 42), ],
            2: [([(120, -10), (210, 20), (290, 44), (400, 62)], 46), ([(590, -4), (540, 14), (490, 36), (436, 74)], 40), ([(-20, 10), (40, 22), (90, 36), (140, 66)], 40)]}[kind]
    for q, big in ways:
        way = curve(q, 14, closed=False)
        branch(t, [(a, c - 5) for a, c in q], big * .9, green[1], rnd, in_, edge, None, up=False)
        t.put(strip(q, [11, 9, 6, 2]), look["wood"][1], line=in_, side=3, lit=1)
        for f in (.30, .52, .74):
            f += rnd.uniform(-.06, .06)
            p = way[int(f * (len(way) - 1))]
            for j in range(int(rnd.integers(1, 4))):
                icicle(t, p[0] + j * 9 - 8, p[1] + 3, rnd.uniform(6, 9), rnd.uniform(20, 46), rnd, ["2c4660", "4a6b86", "7e9db0"], in_)
        branch(t, q, big * .8, green[2], rnd, in_, edge, snow, 1.0, up=True)
    return done(t, 1.4)


# --- At the road's edge. Their design px are the road's own px. ---

def new(w, h, seed):
    t = Drawing(w, h, 3)
    return t, np.random.default_rng(seed), w / 2, h - 3, ROWS["edge"]["snow"]


def flat_stone(t, x, y, w, h, tone, rnd):
    """A stone of a heap, lying, `y` its lower side."""
    a = np.linspace(0, 2 * math.pi, 10, endpoint=False) + .3 + rnd.uniform(-.12, .12, 10)
    c, s, r = np.cos(a), np.sin(a), rnd.uniform(.90, 1.05, 10)
    p = np.stack([x + w / 2 * r * np.sign(c) * np.abs(c) ** .6, y - h / 2 + h / 2 * r * np.sign(s) * np.abs(s) ** .6], 1)
    t.put(curve([tuple(v) for v in p], 4), tone, line=1.6, side=h * .30, lit=1.6)
    t.put(curve([(x - w * .10, y - h * .80), (x + w * .24, y - h * .86), (x + w * .38, y - h * .58), (x + w * .10, y - h * .52)], 4), light(tone, .14), line=0)
    t.stroke([(x - w * .16, y - h * .72), (x - w * .12, y - h * .45), (x - w * .18, y - h * .22)], 1.2)


def cairn():
    """A heap of stones that shows the way; somebody has put a feather on it."""
    t, rnd, x, b, snow = new(150, 118, 6)
    y = b + 2
    for w, h, dx, c in ((92, 27, 0, 0), (74, 22, 5, 1), (62, 20, -4, 2), (43, 17, 4, 0), (30, 14, -1, 1)):
        flat_stone(t, x + dx, y, w, h + 3, ROCK[c], rnd)
        y -= h - 1
    t.put(turned(strip([(0, 0), (-3, -14), (2, -27)], [2.4, 8, 1.2]), 24, to=(x + 5, y + 2)), "8f8676", line=1.3, side=2.4)
    cap(t, [(x - 15, y + 5), (x, y + 2), (x + 13, y + 5)], 7, rnd, snow, 1.3)
    cap(t, [(x + 18, y + 38), (x + 38, y + 40)], 5, rnd, snow, 1.2)
    cap(t, [(x - 44, b - 21), (x - 28, b - 23)], 5, rnd, snow, 1.2)
    dry(t, x - 52, b - 2, 7, 26, rnd)
    drift(t, x - 73, x + 30, b, 13, rnd, snow)
    drift(t, x + 6, x + 73, b, 9, rnd, snow, folds=0)
    return done(t, 2.2, foot=b)


def sign():
    """Two boards on a post. The lower one has turned upside down and shows into the ground."""
    t, rnd, x, b, snow = new(170, 138, 5)
    x -= 8
    board(t, (x - 2, b + 4), (x + 4, b - 126), 12, PLANK[0], rnd)

    def arm(at, long, turn, tone, nails):
        p = np.array([(-17, -11), (long - 15, -12), (long, 0), (long - 15, 11), (-16, 11), (-11, 3), (-19, -2)])
        t.put(turned(p, turn, to=at), tone, line=1.7, side=4.4, lit=1.5)
        for u, v0, v1 in ((-4, .0, .5), (4, .3, .8)):
            t.stroke([tuple(q) for q in turned(np.array([(long * v0, u), (long * (v0 + v1) / 2, u + 1), (long * v1, u)]), turn, to=at)], 1.2)
        for q in turned(np.array(nails, float), turn, to=at):
            t.put(oval(q[0], q[1], 1.7, 1.7, 12), INK, line=0)
    arm((x + 2, b - 58), 58, 128, PLANK[0], [(0, 0)])
    arm((x + 3, b - 103), 72, -5, PLANK[1], [(-2, -4), (4, 5)])
    cap(t, [(x - 13, b - 113), (x + 20, b - 116), (x + 56, b - 121)], 8, rnd, snow, 1.3)
    cap(t, [(x - 3, b - 127), (x + 10, b - 127)], 5, rnd, snow, 1.2)
    for a, l in ((22, 13), (31, 21), (41, 10)):
        icicle(t, x + a, b - 95, 5.4, l, rnd)
    dry(t, x - 34, b - 1, 6, 24, rnd)
    drift(t, x - 60, x + 58, b, 14, rnd, snow)
    dry(t, x + 26, b + 1, 5, 15, rnd)
    return done(t, 2.2, foot=b)


def rocks(kind):
    t, rnd, x, b, snow = new((166, 176)[kind], (84, 70)[kind], 21 + kind)
    if kind == 0:
        crag(t, x + 34, b, 58, 40, ROCK[2], rnd, snow, 6, 1.6, 2, 2)
        crag(t, x - 14, b, 88, 68, ROCK[1], rnd, snow, 8, 1.6, 0, 4)
        dry(t, x + 26, b - 2, 7, 26, rnd)
        drift(t, x - 78, x + 10, b, 11, rnd, snow)
        drift(t, x + 14, x + 78, b, 8, rnd, snow, folds=0)
    else:
        crag(t, x - 34, b, 72, 36, "5f5a5c", rnd, snow, 7, 1.6, 1, 3)
        crag(t, x + 30, b, 78, 52, ROCK[0], rnd, snow, 7, 1.6, 2, 4)
        crag(t, x + 70, b, 34, 20, ROCK[2], rnd, snow, 4, 1.5, 1, 1)
        dry(t, x - 4, b - 2, 7, 22, rnd)
        drift(t, x - 84, x - 6, b, 9, rnd, snow)
        drift(t, x + 4, x + 82, b, 8, rnd, snow, folds=0)
    return done(t, 2.2, foot=b)


def heap(kind):
    """The wind's own work, with what still looks out of it."""
    t, rnd, x, b, snow = new((210, 176)[kind], (62, 74)[kind], 44 + kind)
    if kind == 0:
        dry(t, x - 30, b - 14, 9, 34, rnd)
        dry(t, x + 48, b - 8, 7, 24, rnd)
        drift(t, x - 100, x + 42, b, 27, rnd, snow, folds=2)
        drift(t, x - 6, x + 102, b, 17, rnd, snow)
        dry(t, x - 62, b + 1, 5, 15, rnd)
    else:
        # A bush of thorns, bare but for a few berries.
        for a, l in ((-34, 44), (-18, 58), (0, 52), (14, 62), (30, 46)):
            q = [(x + a * .4, b), (x + a * .8, b - l * .55), (x + a * 1.5, b - l)]
            t.put([strip(q, [4, 3, 1], 8), strip([(x + a * .8, b - l * .5), (x + a * .5 + 9, b - l * .72), (x + a * .5 + 14, b - l * .92)], [2.6, 2, .8], 6)], "53464a", line=1.2, side=1)
            for u, v in ((1.5, 1), (1.15, .74), (.4 + 15 / max(8, abs(a)), .90)):
                if rnd.random() < .7:
                    t.put(oval(x + a * u, b - l * v + 4, 3, 3.2, 14), "7d3f40", line=1.1, lit=.9)
        cap(t, [(x - 34, b - 32), (x - 18, b - 38), (x - 4, b - 34)], 6, rnd, snow, 1.2)
        cap(t, [(x + 8, b - 40), (x + 22, b - 44), (x + 34, b - 38)], 6, rnd, snow, 1.2)
        drift(t, x - 84, x + 84, b, 18, rnd, snow, folds=2)
    return done(t, 2.0, foot=b)


def grass():
    t, rnd, x, b, snow = new(130, 84, 9)
    for i in range(3):
        u = i - 1
        q = [(x + u * 8, b), (x + u * 15, b - 42), (x + u * 24 + 7, b - 72 + 6 * abs(u))]
        t.put(strip(q, [2.2, 1.8, 1.2]), DRY[0], line=1.0)
        c = curve(q, 20, closed=False)
        for f in np.linspace(.70, 1, 6):
            p = c[int(f * (len(c) - 1))]
            for s in (-1, 1):
                t.put(turned(strip([(0, 0), (0, -5), (0, -9)], [2.2, 4, .8], 5), 26 + s * 30, to=p), "98896a", line=.9)
    blades(t, x, b, 15, 58, 46, DRY, rnd, 5, 1.2)
    blades(t, x, b, 7, 32, 52, ["4d5a4c", "5f6b55"], rnd, 4.6, 1.2)
    drift(t, x - 60, x + 60, b, 9, rnd, snow)
    return done(t, 1.6, foot=b)


def small_fir():
    """Half a man high and bent under its snow like an old one."""
    t, rnd, x, b, snow = new(140, 132, 33)
    spec = dict(w=120, trunks=[dict(way=[(-.05, 0), (-.03, .3), (.05, .7), (.17, .93)], thick=(.08, .06, .04, .01), crown=(.12, .90, 6), wide=(.44, .42), hang=.75, big=54, load=.9, miss=0)])
    grow(t, rnd, spec, ROWS["edge"], x, b, 124, 124, "edge", foot=False)
    drift(t, x - 60, x + 62, b, 12, rnd, snow)
    return done(t, 2.2, foot=b)


def sledge():
    """It came down the mountain faster than it was meant to."""
    t, rnd, x, b, snow = new(236, 100, 3)
    turn, at = -11, (x - 4, b - 16)
    q = lambda *p: [tuple(v) for v in turned(np.array(p, float), turn, to=at)]
    for dy, c in ((-7, "45383b"), (0, "5d4b47")):
        t.put(strip(q((-84, 2 + dy), (-40, 7 + dy), (40, 7 + dy), (72, 0 + dy), (92, -22 + dy), (84, -38 + dy), (72, -34 + dy)), [6, 7, 7, 7, 6.4, 5.4, 4]), c, line=1.5, side=2, lit=1.2)
    for a in (-58, -8, 44):
        board(t, *q((a, 6), (a + 2, -24)), 8, PLANK[0], rnd)
    board(t, *q((-90, -26), (56, -26)), 10, PLANK[1], rnd, (.1, .5, .9))
    board(t, *q((-84, -36), (22, -37)), 9, PLANK[2], rnd, (.12, .55))
    # A plank that broke, one that flew off.
    e = q((22, -41), (32, -38), (25, -35), (36, -32), (20, -32))
    t.put(np.array(e), PALE, line=1.3)
    board(t, (x + 66, b - 6), (x + 112, b - 24), 9, PLANK[2], rnd, (.2,))
    # What it carried: a sack, tied with a rope; the rope lies in the snow.
    s = q((-52, -40), (-66, -58), (-52, -76), (-30, -78), (-12, -66), (-8, -48), (-22, -40))
    t.put(curve(s, 8), "77695c", line=1.7, side=8, lit=1.8)
    t.put(strip(q((-46, -77), (-40, -84), (-34, -92)), [12, 6, 10]), "77695c", line=1.4, side=3)
    t.put(strip(q((-49, -80), (-40, -82), (-32, -82)), [3.6, 3.8, 3.6]), "a08c68", line=1.1)
    t.stroke(q((-56, -62), (-44, -56), (-40, -46)), 1.3)
    cap(t, q((-60, -66), (-48, -79), (-26, -79), (-12, -67)), 7, rnd, snow, 1.3, .8)
    cap(t, q((2, -40), (20, -41)), 5, rnd, snow, 1.2)
    t.put(strip([(x + 74, b - 47), (x + 96, b - 20), (x + 84, b - 6), (x + 60, b - 3)], [2.8, 3, 3, 2.6]), "a08c68", line=1.1)
    drift(t, x - 116, x - 26, b, 20, rnd, snow)
    drift(t, x + 28, x + 116, b, 9, rnd, snow, folds=0)
    dry(t, x - 98, b + 1, 5, 16, rnd)
    return done(t, 2.2, foot=b)


def lantern():
    """A lamp on a crooked pole, burnt out long ago; a small bird's nest in it would not be colder."""
    t, rnd, x, b, snow = new(130, 146, 12)
    x -= 14
    l = Limb([(x - 4, b + 4), (x + 1, b - 40), (x - 2, b - 92), (x + 3, b - 134)], [11, 9.5, 8.5, 7.5])
    t.put(l.polys, PLANK[0], line=1.6, side=3.4, lit=1.4)
    bark(t, l, rnd, 5, .06, .96, 1.2)
    t.put(strip([(x - 6, b - 122), (x + 16, b - 128), (x + 38, b - 124)], [7, 6.4, 5]), PLANK[1], line=1.5, side=2.2, lit=1)
    t.put(strip([(x + 1, b - 104), (x + 12, b - 113), (x + 20, b - 124)], [5, 4.6, 4]), PLANK[0], line=1.3, side=1.4)
    a, y = x + 34, b - 118
    t.put(strip([(a, y - 4), (a + 1, y + 6)], [2.2, 2.2]), "2c2830", line=1)
    t.put(np.array([(a - 13, y + 16), (a - 4, y + 5), (a + 5, y + 5), (a + 14, y + 16)]), "4b4752", line=1.5, side=2.6, lit=1.3)
    t.put(np.array([(a - 10, y + 16), (a + 11, y + 16), (a + 9, y + 42), (a - 8, y + 42)]), "8a6f4a", line=1.5)
    t.put(np.array([(a + 1, y + 17), (a + 10, y + 17), (a + 8, y + 41), (a + 1, y + 41)]), "c39a5a", line=0)
    t.put(strip([(a, y + 40), (a - 2, y + 33), (a + 1, y + 25)], [5, 7, 1]), "ecc87e", line=0)
    for u in (-3.4, 4):
        t.stroke([(a + u, y + 16), (a + u, y + 42)], 1.6, taper=False)
    t.put(np.array([(a - 11, y + 41), (a + 12, y + 41), (a + 10, y + 48), (a - 9, y + 48)]), "4b4752", line=1.4, side=1.8)
    cap(t, [(a - 13, y + 13), (a, y + 4), (a + 14, y + 13)], 6, rnd, snow, 1.2, .8)
    cap(t, [(x - 8, b - 126), (x + 6, b - 134), (x + 22, b - 131)], 6, rnd, snow, 1.2)
    for u, long in ((9, 12), (16, 18)):
        icicle(t, x + u, b - 124, 4.6, long, rnd)
    wood.rock(t, x + 17, b, 30, 18, ROCK[1], rnd, 1)
    wood.rock(t, x - 19, b, 24, 14, ROCK[2], rnd, 1)
    drift(t, x - 48, x + 62, b, 10, rnd, snow)
    dry(t, x + 40, b, 5, 18, rnd)
    return done(t, 2.2, foot=b)


def log():
    """A trunk that lies half under; an axe was left in it."""
    t, rnd, x, b, snow = new(222, 92, 31)
    y, a, c, e = b - 20, *PLANK
    over = ground(t, b)
    t.put([strip([(18, y + 6), (70, y + 1), (130, y + 1), (186, y - 3)], [28, 37, 39, 40])], a, line=1, side=12, lit=2, inside=over)
    l = Limb([(18, y + 5), (90, y + 1), (180, y - 2)], [30, 37, 40])
    bark(t, l, rnd, 9, .04, .96, 1.4)
    bark(t, l, rnd, 5, .1, .9, 1.4)
    stub(t, l, .30, 1, 30, 13, a, e)
    t.put(oval(187, y - 3, 11, 20, 40, .04, 2), e, line=1.6, side=2)
    for f in (.66, .32):
        t.put(oval(187, y - 3, 11 * f, 20 * f, 30, .04, 3), shade(e, .74), line=0)
        t.put(oval(187, y - 3, 11 * f - 1.1, 20 * f - 1.3, 30, .04, 3), e, line=0)
    # The axe.
    t.put(strip([(132, y - 18), (120, y - 44), (100, y - 64)], [6, 5.4, 6.4]), "85684e", line=1.5, side=1.8, lit=1.2)
    t.put(np.array([(122, y - 26), (138, y - 34), (150, y - 21), (147, y - 14), (128, y - 14)]), "6d7280", line=1.6, side=3, lit=1.6)
    cap(t, [(30, y - 10), (56, y - 17), (88, y - 18), (112, y - 18)], 10, rnd, snow, 1.4, 1.2)
    cap(t, [(150, y - 21), (166, y - 23), (180, y - 23)], 7, rnd, snow, 1.3, 1.2)
    drift(t, 4, 112, b, 16, rnd, snow)
    drift(t, 120, 218, b, 8, rnd, snow, folds=0)
    dry(t, 118, b, 7, 20, rnd)
    return done(t, 2.2, foot=b)


def skis():
    """Somebody went into the drift head first: two boots, two boards, no hurry."""
    t, rnd, x, b, snow = new(186, 128, 63)
    # The poles stand where they were thrown.
    t.put(strip([(x + 60, b), (x + 66, b - 48), (x + 74, b - 88)], [3.4, 3.2, 3]), "6b5a50", line=1.3, side=1)
    t.put(turned(oval(0, 0, 8, 3, 24), -6, to=(x + 61.5, b - 14)), "4b4752", line=1.2)

    def leg(x0, turn, tone):
        at = (x0, b - 22)
        q = lambda *p: turned(np.array(p, float), turn, to=at)
        # The leg goes down into the snow, the boot's sole looks at the sky, the ski lies across it.
        t.put(q((-9, 24), (-8, -18), (8, -18), (9, 24)), tone, line=1.6, side=4)
        t.put(curve([(*v, 1) if i in (0, 5) else tuple(v) for i, v in enumerate(q((-10, -14), (-11, -30), (-9, -41), (14, -42), (21, -34), (11, -14)))], 6), "4a3b3c", line=1.6, side=4, lit=1.4)
        t.put(q((-11, -20), (12, -20), (12, -14), (-11, -14)), "8c8478", line=1.3, side=2)
        way = [tuple(v) for v in q((-46, -40), (-20, -45), (30, -46), (56, -48), (70, -58))]
        t.put(strip(way, [6, 7, 7, 6, 3]), PLANK[2], line=1.6, side=2.6, lit=1.3)
        t.put(q((-3, -50), (9, -50), (9, -38), (-3, -38)), "3b3138", line=1.2)
    leg(x + 16, 20, "5b5a4d")
    leg(x - 24, -17, "5b5a4d")
    cap(t, [tuple(v) for v in turned(np.array([(18, -47), (34, -49), (50, -50)], float), -17, to=(x - 24, b - 22))], 5, rnd, snow, 1.2)
    drift(t, x - 88, x + 64, b, 30, rnd, snow, folds=2)
    # The hat lies beside it.
    t.put(curve([(x + 54, b - 6), (x + 56, b - 17), (x + 66, b - 23), (x + 77, b - 17), (x + 80, b - 6)], 6), "7a5148", line=1.6, side=4, lit=1.4)
    t.put(strip([(x + 51, b - 5), (x + 67, b - 7), (x + 83, b - 5)], [7, 7.4, 7]), "94856f", line=1.4, side=2)
    t.put(oval(x + 66, b - 25, 5, 4.6, 20, .1, 3), "94856f", line=1.3, side=1.6)
    drift(t, x + 24, x + 90, b, 6, rnd, snow, folds=0)
    return done(t, 2.2, foot=b)


def fish():
    """The gang's larder: fish hung up to dry, one of them eaten to the bones."""
    t, rnd, x, b, snow = new(196, 118, 71)
    for x0, s in ((x - 66, 1), (x + 64, -1)):
        board(t, (x0 - 16, b + 4), (x0 + 7, b - 98), 7, PLANK[0], rnd)
        board(t, (x0 + 16, b + 4), (x0 - 7, b - 98), 7, PLANK[1], rnd)
    t.put(strip([(x - 84, b - 88), (x, b - 84), (x + 82, b - 90)], [7, 6.6, 6.4]), PLANK[1], line=1.5, side=2.2, lit=1.2)
    for x0, y in ((x - 66, b - 88), (x + 64, b - 89)):
        for j in (-3, 1, 5):
            t.put(strip([(x0 - 8, y + j), (x0, y + j + 1.4), (x0 + 8, y + j - 1)], [3, 3.2, 3]), "a08c68", line=1.0)
    for dx, long, tone, bones in ((-42, 46, "66747e", 0), (-20, 38, "7a7470", 0), (2, 44, "5d6c78", 1), (24, 42, "6f7a7e", 0), (44, 34, "7a7470", 0)):
        a, y = x + dx, b - 82
        t.stroke([(a, y - 4), (a + .6, y + 5)], 1.8, "a08c68", on=False, taper=False)
        tail = np.array([(a - 8, y + 2), (a, y + 7), (a + 8, y + 1), (a + 3, y + 13), (a - 3, y + 13)])
        if bones:
            t.put(strip([(a, y + 10), (a, y + long * .7)], [2.6, 2.6]), "b3aa98", line=1.1)
            for j in range(5):
                v = y + 16 + j * 4.6
                t.put(strip([(a - 7 + j * .4, v - 2), (a, v + 1), (a + 7 - j * .4, v - 2)], [1.6, 2.2, 1.6], 5), "b3aa98", line=.9)
            head = curve([(a - 6, y + long * .72), (a + 6, y + long * .72), (a + 5, y + long * .90), (a, y + long + 1), (a - 5, y + long * .90)], 6)
            t.put([tail, head], "b3aa98", line=1.3, side=2)
        else:
            body = curve([(a - 2, y + 9), (a - 8.6, y + long * .5), (a - 6, y + long * .82), (a, y + long), (a + 6, y + long * .82), (a + 8.6, y + long * .5), (a + 2, y + 9)], 7)
            t.put([tail, body], tone, line=1.5, side=4.4, lit=1.8)
            t.stroke([(a - 6, y + long * .72), (a, y + long * .77), (a + 6, y + long * .72)], 1.2)
            for j in range(3):
                t.stroke([(a - 2, y + 20 + j * 5), (a + 2, y + 21.6 + j * 5)], 1.1)
        t.stroke([(a + 1.6, y + long * .84), (a + 4, y + long * .87)], 1.8, INK)
    cap(t, [(x - 80, b - 92), (x - 50, b - 91), (x - 22, b - 89)], 6, rnd, snow, 1.2)
    cap(t, [(x + 12, b - 89), (x + 44, b - 91), (x + 76, b - 94)], 6, rnd, snow, 1.2)
    drift(t, x - 95, x - 26, b, 11, rnd, snow, folds=0)
    drift(t, x + 20, x + 95, b, 12, rnd, snow)
    dry(t, x - 30, b, 5, 16, rnd)
    return done(t, 2.0, foot=b)


def barrel():
    """It has rolled off a cart and burst; the tail of the last fish still looks out."""
    t, rnd, x, b, snow = new(166, 84, 77)
    turn, at = 8, (x - 8, b - 26)
    q = lambda *p: turned(np.array(p, float), turn, to=at)
    t.put(curve([(*v, 1) if i in (0, 3, 4, 7) else tuple(v) for i, v in enumerate(q((-46, -21), (-22, -29), (12, -29), (34, -23), (34, 24), (12, 30), (-22, 30), (-46, 22)))], 6), PLANK[1], line=1.8, side=13, lit=2)
    for v in (-16, -5, 7, 18):
        t.stroke([tuple(p) for p in q((-44, v * .82), (-5, v * 1.08), (33, v * .92))], 1.3)
    for u, h in ((-34, 25), (18, 28)):
        t.put(strip([tuple(p) for p in q((u, -h), (u + 5, 0), (u, h))], [6, 6, 6]), "4f525f", line=1.4, side=2)
    t.put(turned(oval(0, 0, 10, 24, 40), turn, to=q((35, 0))[0]), "2b232b", line=1.8)
    # The tail.
    t.put(strip([tuple(p) for p in q((30, 6), (46, 2), (58, -4))], [15, 10, 5]), "66747e", line=1.5, side=3)
    t.put(curve([(*v, 1) if i in (0, 2) else tuple(v) for i, v in enumerate(q((74, -20), (66, -6), (74, 8), (60, 1), (54, -4), (60, -10)))], 6), "66747e", line=1.5, side=3, lit=1.2)
    board(t, (x + 40, b - 2), (x + 74, b - 9), 8, PLANK[2], rnd)
    cap(t, [tuple(p) for p in q((-44, -23), (-22, -30), (8, -30), (28, -26))], 9, rnd, snow, 1.4, 1.1)
    drift(t, x - 80, x + 14, b, 15, rnd, snow)
    drift(t, x + 14, x + 80, b, 7, rnd, snow, folds=0)
    return done(t, 2.2, foot=b)


# --- The road ---
# Colours: a middle grey with a little brown in it, and on nearly half of it snow that was trodden flat, dusk blue and never white: brown, teal and blue
# figures must stand out on both.
STONY = ["5a5864", "615d66", "53535f", "5e5a60"]
TRODDEN = ["6b7588", "78839a", "8d95a5"]
DEPTH = [(640, "1f2a3e"), (690, "1a2436"), (742, "161f2f"), (794, "131a28"), (842, "111722")]


def deep_wall(t, rnd, long, lay):
    """The wall's foot goes on into the dark: the same pillars in every row, for they cross from one row of the picture into the next."""
    for i, (x, w) in enumerate(stones(np.random.default_rng(77), long, 34, 92)):
        k = np.random.default_rng(900 + i)
        foot, m = k.uniform(690, 800), x + w * k.uniform(-.05, .2)
        for n in range(round(t.long / long)):
            def pillar(X, r, foot=foot, m=m - x):
                p = np.array([(X - w / 2, 610), (X + w / 2, 610), (X + w / 2, foot - 16), (X + m, foot), (X - w * .4, foot - 12), (X - w / 2, foot - 26)]) - (0, t.top)
                lit = np.array([(X + m, 610), (X + w / 2, 610), (X + w / 2, foot - 16), (X + m, foot)]) - (0, t.top)
                for line, c in lay:
                    g = ink(c)
                    t.put(p, hexed(mix(g, ink("35506e"), .16)), line=0, inside=t.below(line), on=True)
                    t.put(lit, hexed(mix(g, ink("4d6e8e"), .22)), line=0, inside=t.below(line), on=True)
            t.each(x + n * long, i, pillar)


def road():
    t, rnd = Lane(ROAD), np.random.default_rng(12)
    far = lambda x: FAR + t.swell(x, (1.8, 9, .1), (1.2, 23, .4), (.5, 61, .7))
    near = lambda x: NEAR + t.swell(x, (1.8, 8, .3), (1.3, 27, .2), (.6, 71, .1))
    end = lambda x: 0 * x + TOP + DEEP + ROOM + 4
    snow = ROWS["edge"]["snow"]
    bank_ = ["566579", "69778e", "8490a1"]
    # Behind it: snow the shovels have thrown up, grass that looks out of it.
    for i in range(34):
        x, high = (i + rnd.uniform(-.4, 1.4)) * ROAD / 34, rnd.choice((10, 15, 20, 30)) * rnd.uniform(.85, 1.15)
        t.each(x, 900 + i, lambda X, r: dry(t, X, 436 - TOP, 4 + int(high / 7), high, r, 1.2))
    for i, (x, w) in enumerate(stones(rnd, ROAD, 60, 190)):
        high = rnd.uniform(12, 25)

        def heap_(X, r):
            a = np.linspace(-1, 1, 9)
            top = [(X + u * w * .62, 452 - TOP - high * (1 - abs(u) ** 2.2) * r.uniform(.86, 1.08)) for u in a]
            t.put(np.concatenate([curve(top, 6, closed=False), [(X + w * .62, 462 - TOP), (X - w * .62, 462 - TOP)]]), bank_[1], line=1.5, side=9, lit=1.8, dark=bank_[0], bright=bank_[2])
            t.stroke([(X - w * .25, 446 - TOP), (X - w * .02, 444 - TOP), (X + w * .2, 446.5 - TOP)], 1.5, bank_[0])
        t.each(x, 1000 + i, heap_)
    # Under it: the deep, the rock, the ice before the rock.
    t.band(near, end, "26303f", 0)
    lay = wood.layers(t, DEPTH, ((2.4, 9, .7), (1.6, 24, .4)))
    t.band(lay[0][0], end, lay[0][1], 0)
    whole = [(lambda x: 0 * x + TOP, "26303f")] + lay[:1]
    deep_wall(t, rnd, ROAD // 3, whole)
    wall(t, rnd, near)
    # The road itself.
    t.band(far, near, STONY[0], 2.0)
    for i in range(70):
        x, y, w = (i + rnd.uniform(.1, .9)) * ROAD / 70, rnd.uniform(FAR + 16, NEAR - 14), rnd.uniform(70, 230)
        tone = STONY[1 + i % 3]
        t.each(x, 5000 + i, lambda X, r: t.put(curve([(X - w / 2, y - TOP), (X - w * .2, y - TOP - r.uniform(2, 6)), (X + w * .25, y - TOP - r.uniform(1, 5)), (X + w / 2, y - TOP + 1), (X + w * .1, y - TOP + r.uniform(2, 6))], 8), tone, line=0))
    flags(t, rnd)
    trodden(t, np.random.default_rng(41))
    tracks(t, rnd)
    # Snow that was trodden flat: at both edges, a few tongues of it into the road.
    for i in range(46):
        x, w = (i + rnd.uniform(.0, 1)) * ROAD / 46, rnd.uniform(50, 170)
        front_ = i % 5 > 2
        y = NEAR - 9 if front_ else FAR + 11

        def patch(X, r):
            hang = r.uniform(5, 12)
            q = [(X - w / 2, y - TOP), (X - w * .26, y - TOP - hang * .45), (X + w * .05, y - TOP - hang * .30), (X + w * .30, y - TOP - hang * .5), (X + w / 2, y - TOP), (X + w * .22, y - TOP + hang * .42), (X - w * .06, y - TOP + hang * .24), (X - w * .30, y - TOP + hang * .5)]
            t.put(curve(q, 7), TRODDEN[0], line=1.0, edge="45485a", lit=1.2, bright=TRODDEN[1])
        t.each(x, 5400 + i, patch)
    t.band(lambda x: far(x) + 1.4, lambda x: far(x) + 8 + t.swell(x, (2.2, 43, .2), (1.6, 77, .6)), TRODDEN[0], 0)
    t.band(lambda x: far(x) + 1.4, lambda x: far(x) + 3.6 + t.swell(x, (.8, 31, .2)), TRODDEN[1], 0)
    for i in range(110):
        x, v = rnd.uniform(0, ROAD), rnd.beta(.7, .7)
        y, w = FAR + 15 + v * (NEAR - FAR - 27), rnd.uniform(6, 16) * (.7 + .6 * v)
        tone = ["6b6771", "4d4c59", "726a6c", "656475"][int(rnd.integers(4))]
        t.each(x, 6000 + i, lambda X, r: t.put(oval(X, y - TOP, w / 2 * 1.1, w * .18, 22, .12, i), tone, line=1.0, side=1.1, edge="3b3a49"))
    for i in range(80):
        x, y = rnd.uniform(0, ROAD), rnd.uniform(FAR + 14, NEAR - 10)
        t.each(x, 7000 + i, lambda X, r: t.stroke([(X - 8, y - TOP), (X, y - TOP - 1.4), (X + 10, y - TOP + .6)], 1.2, "484856"))
    lip(t, rnd, near, snow)
    return sheet(t, under(lay))


def trodden(t, rnd):
    """Snow that has stayed on the road: broad flat patches with a wavering edge, and the paving looks out between them."""
    for i in range(15):
        mid, y, parts = (i + rnd.uniform(.15, .85)) * ROAD / 15, rnd.uniform(FAR + 27, NEAR - 27), []
        for part in range(int(rnd.integers(1, 4))):
            w = rnd.uniform(150, 390) * (1 if part == 0 else .6)
            v = float(np.clip(y + part * rnd.uniform(-26, 26), FAR + 20, NEAR - 20))
            parts.append((part * rnd.uniform(-150, 150), v, w, min(rnd.uniform(9, 19) * (.75 + .5 * (v - FAR) / (NEAR - FAR)), v - FAR - 7, NEAR - 9 - v)))

        def patch(X, r, parts=parts):
            def lobe(x, v, w, h):
                a = np.linspace(0, 2 * math.pi, 15)[:-1]
                return curve([(X + x + math.cos(k) * w / 2 * r.uniform(.80, 1.10), v - TOP + math.sin(k) * h * r.uniform(.62, 1.12)) for k in a], 7)
            t.put([lobe(*p) for p in parts], TRODDEN[0], line=1.0, edge="474b5e", side=2.4, dark="5d6679", lit=1.5, bright=TRODDEN[2])
            # Where it lies thickest it takes more of the light.
            for x, v, w, h in parts:
                for _ in range(2):
                    u, wide = X + x + r.uniform(-.24, .24) * w, w * r.uniform(.18, .34)
                    t.put(curve([(u - wide / 2, v - TOP), (u - wide * .1, v - TOP - h * r.uniform(.16, .30)), (u + wide / 2, v - TOP - 1), (u + wide * .1, v - TOP + h * r.uniform(.08, .20))], 8), TRODDEN[1], line=0)
        t.each(mid, 5250 + i, patch)


def flags(t, rnd):
    """Old paving, whole in some places: rows that grow wider towards the eye."""
    n = 0
    for i in range(15):
        mid, rows = (i + rnd.uniform(.15, .85)) * ROAD / 15, int(rnd.integers(2, 5))
        y = FAR + rnd.uniform(16, 62)
        for r_ in range(rows):
            h = 9.5 + (y - FAR) * .085
            if y + h > NEAR - 12:
                break
            x = mid - rnd.uniform(60, 130)
            for _ in range(int(rnd.integers(2, 5))):
                w, n = rnd.uniform(38, 84), n + 1
                if rnd.random() < .84:
                    tone = ["66636f", "6d6870", "5f606f", "716b6e"][int(rnd.integers(4))]

                    def slab(X, r, w=w, h=h, y=y, tone=tone):
                        j = lambda a: r.uniform(-a, a)
                        a, c = X - w / 2, y - TOP
                        q = [(a + 3 + j(2), c + j(1), 1), (X + j(8), c - 1 + j(.8)), (a + w - 1 + j(3), c + j(1), 1), (a + w + 2 + j(2), c + h * .5), (a + w - 3 + j(3), c + h + j(1), 1), (X + j(8), c + h + .8), (a + j(3), c + h + j(1), 1), (a - 2 + j(2), c + h * .5)]
                        t.put(curve(q, 4), tone, line=1.3, side=2, lit=1.2, edge="3b3a49", dark=shade(tone, .82), bright=light(tone, .13))
                        if r.random() < .45:
                            u = X + r.uniform(-.25, .2) * w
                            t.stroke([(u, c + 1), (u + 4, c + h * .45), (u + r.uniform(-2, 7), c + h - 1)], 1.2, "3f3e4d")
                    t.each(x + w / 2, 5200 + n, slab)
                x += w + rnd.uniform(3, 6)
            y += h + 3


def tracks(t, rnd):
    """Who came by: a sledge that swerved, and somebody with three toes who went round its tracks."""
    for y, w in ((507, 3.4), (529, 4.0)):
        wave = lambda x: y + t.swell(x, (6, 3, .15), (3.4, 7, .55))
        x = 0
        while x < ROAD - 30:
            a, long = x, rnd.uniform(70, 260)
            b = min(ROAD, a + long)
            q = np.linspace(a, b, 7)

            def rut(X, r, q=q, m=(a + b) / 2):
                p = [(X + v - m, float(wave(v % ROAD)) - TOP) for v in q]
                t.put(strip([(u, v + w * .55) for u, v in p], [.8] + [w * .7] * 5 + [.8], 6), "6a6b7c", line=0)
                t.put(strip(p, [.8] + [w] * 5 + [.8], 6), "474754", line=0)
            t.each((a + b) / 2, 5300, rut)
            x = b + rnd.uniform(6, 70)
    x = 40
    side = 1
    path = lambda x: 484 + t.swell(x, (16, 5, .3), (5, 11, .1))
    while x < ROAD - 30:
        side = -side
        y = float(path(x)) + side * 3.4

        def toes(X, r, y=y):
            for u, v in ((8, -3), (10, 0), (8, 3)):
                t.stroke([(X, y - TOP), (X + u * .6, y - TOP + v * .8), (X + u, y - TOP + v)], 1.9, "474856")
        if (int(x) // 420) % 3 != 1:
            t.each(x, 5350, toes)
        x += rnd.uniform(15, 19)


def lip(t, rnd, near, snow):
    """The snow that hangs over the edge, and the ice that hangs from it."""
    x = 0
    n = 0
    while x < ROAD - 20:
        many = int(rnd.integers(2, 6))
        for _ in range(many):
            w = rnd.uniform(7, 14)
            long, n = w * (rnd.uniform(1.6, 3.2) if rnd.random() < .7 else rnd.uniform(3.6, 5.0)), n + 1
            t.each(x, 8000 + n, lambda X, r, w=w, long=long: icicle(t, X, float(near(X - 200)) + 7 - TOP, w, long, r, ["324c66", "54758f", "8fa8b6"], 1.2))
            x += w * .9
        x += rnd.choice((14, 40, 90, 150)) * rnd.uniform(.7, 1.3)
    v = np.arange(0, ROAD, 1.0)
    lobes = np.zeros_like(v)
    for x, w in stones(rnd, ROAD, 26, 84):
        u = np.clip(1 - ((v - x) / (w / 2)) ** 2, 0, 1) ** .6
        lobes = np.maximum(lobes, u * rnd.uniform(6, 15))
    low = lambda x: near(x) + 3 + np.interp(np.mod(x, ROAD), v, lobes, period=ROAD)
    t.band(lambda x: near(x) - 7 + t.swell(x, (1.6, 53, .1), (1.2, 91, .3)), low, "6f7d93", 1.6, lit=1.5, side=0, bright="99a2b0")
    t.band(lambda x: low(x) - 3.4, low, "53637c", 0)


def wall(t, rnd, near):
    """Ice before dark rock: pillars that broke off at different heights, each with its lit side to the right. A few things have been in it for a long time."""
    n = 0
    kinds = {"ice": ["2e455d", "3d5871", "557188", "24364a"], "old": ["2a3d53", "364d65", "49637a", "203144"], "rock": ["37353f", "454149", "544e54", "2a2833"]}
    for x, w in stones(rnd, ROAD, 22, 112):
        n += 1
        pick = rnd.random()
        c = kinds["ice" if pick < .46 else "old" if pick < .72 else "rock"]
        foot, m, cut = rnd.uniform(600, 649), rnd.uniform(.05, .24), rnd.uniform(.2, .7)

        def pillar(X, r, w=w, c=c, foot=foot, m=m, cut=cut, pick=pick):
            a, b, y0, y1 = X - w / 2, X + w / 2, 560 - TOP, foot - TOP
            k = r.uniform(5, 16)
            whole = np.array([(a, y0), (b + 1, y0), (b + 1, y1 - k), (X + m * w, y1), (a + w * .12, y1 - k * .5), (a, y1 - k * 1.4)])
            t.put(whole, c[1], line=1.3, side=0)
            t.put(np.array([(X + m * w, y0), (b, y0), (b, y1 - k), (X + m * w, y1)]), c[2], line=0)
            t.put(np.array([(a, y0), (a + w * .20, y0), (a + w * .14, y1 - k * .5), (a, y1 - k * 1.4)]), c[0], line=0)
            y = y0 + (y1 - y0) * cut
            t.put(np.array([(a + w * .1, y), (X + m * w, y + 5), (b, y - 4), (b, y + 6), (X + m * w, y + 16), (a + w * .16, y + 8)]), c[0], line=0)
            t.stroke([(X + m * w, y0 + 12), (X + m * w - .6, (y0 + y1) / 2), (X + m * w, y1 - 3)], 1.1, c[3])
            if pick < .72 and w > 40:
                u = X - w * .12
                t.stroke([(u, y0 + 20), (u + 5, y0 + 34), (u + 2, y0 + 50)], 1.4, light(c[2], .22))
        t.each(x, 3000 + n, pillar)
    for i, x in enumerate((470, 1540, 2480)):
        t.each(x, 3500 + i, lambda X, r: caught(t, X, 602 - TOP, i, r))
    # Under the overhang it is dark.
    t.band(near, lambda x: near(x) + 13 + t.swell(x, (1.6, 41, .3), (1.2, 67, .1)), "1f2b3e", 0)


def caught(t, x, y, kind, rnd):
    """A window of clear ice, and what the winter took: a fish, a boot, a sword."""
    t.put(curve([tuple(v) if j % 2 else (*v, 1) for j, v in enumerate(np.array([(x - 40, y - 17), (x + 4, y - 23), (x + 42, y - 15), (x + 47, y + 6), (x + 26, y + 26), (x - 8, y + 27), (x - 42, y + 15), (x - 46, y)]) + rnd.uniform(-5, 5, (8, 2)))], 5), "486880", line=1.3, side=5, lit=1.6, dark="395571", bright="6f8fa2")
    ink_, tone = "1e2d44", "33495f"
    if kind % 3 == 0:
        t.put([curve([(x - 26, y + 2), (x - 6, y - 9), (x + 16, y - 5), (x + 26, y + 3), (x + 14, y + 11), (x - 6, y + 11)], 7), np.array([(x - 22, y + 2), (x - 36, y - 8), (x - 33, y + 3), (x - 36, y + 13)])], tone, line=1.3, edge=ink_, side=4)
        t.put(oval(x + 15, y + 1, 1.9, 1.9, 12), ink_, line=0)
        t.stroke([(x + 7, y - 5), (x + 4, y + 3), (x + 8, y + 9)], 1.2, ink_)
    elif kind % 3 == 1:
        t.put(curve([(x - 12, y - 15, 1), (x + 6, y - 15, 1), (x + 7, y + 3), (x + 24, y + 8), (x + 26, y + 17, 1), (x - 13, y + 17, 1), (x - 11, y)], 6), tone, line=1.3, edge=ink_, side=5)
        t.stroke([(x - 12, y + 12), (x + 6, y + 12.6), (x + 25, y + 12)], 1.4, ink_)
        t.stroke([(x + 4, y - 7), (x - 3, y - 6), (x + 6, y - 1)], 1.2, ink_)
    else:
        q = lambda *p: turned(np.array(p, float), 24, to=(x, y + 2))
        t.put(q((-14, -3), (30, -3), (38, 0), (30, 3), (-14, 3)), "425d75", line=1.3, edge=ink_, side=2)
        t.put(q((-18, -10), (-13, -10), (-13, 10), (-18, 10)), tone, line=1.3, edge=ink_)
        t.put(q((-34, -2.6), (-18, -2.6), (-18, 2.6), (-34, 2.6)), tone, line=1.3, edge=ink_)
    for a in (-30, 24):
        t.stroke([(x + a, y - 13), (x + a - 6, y - 2), (x + a - 10, y + 8)], 2.2, "6f8fa2")


def under(lay):
    """The deep under the wall: the ends of the pillars, haze in layers, the tops of firs far below."""
    t = Lane(ROAD // 3, CROSS)
    end = lambda x: 0 * x + CROSS + DEEP + ROOM + 4
    lay = wood.layers(t, DEPTH, ((3.0, 3, .7), (2.0, 8, .4)))
    t.band(lambda x: 0 * x + CROSS - ROOM - 4, end, DEPTH[0][1], 0)
    for line, c in lay[1:]:
        t.band(line, end, c, 0)
    deep_wall(t, None, ROAD // 3, [(lambda x: 0 * x + 600, DEPTH[0][1])] + lay[1:])
    rnd = np.random.default_rng(3)
    for row, (n, foot, high, c) in enumerate(((17, 868, 78, "17202f"), (13, 922, 92, "131b28"))):
        for i in range(n):
            x, h = (i + rnd.uniform(.1, .9)) * t.long / n, high * rnd.uniform(.6, 1.15)

            def top(X, r):
                b = foot - t.top
                ps = [strip([(X, b), (X, b - h)], [4, .8])]
                for j in range(6):
                    f, w = j / 6, h * .30 * (1 - j / 6.6)
                    y = b - h * (.08 + .80 * f)
                    ps.append(curve([(X, y - h * .20, 1), (X + w * .5, y - h * .04), (X + w, y + h * .05, 1), (X + w * .4, y + h * .02), (X, y + h * .06, 1), (X - w * .45, y + h * .02), (X - w, y + h * .06, 1), (X - w * .5, y - h * .04)], 4))
                t.put(ps, c, line=0)
            t.each(x, 700 + 40 * row + i, top)
        t.band(lambda x: foot - 16 + t.swell(x, (4, 3 + row, .2), (2, 7, .5)), end, ("141c2a", "111722")[row], 0)
    return t


JOBS = {}
for _i in range(4):
    JOBS[f"cut_snow_peak_{_i + 1}"] = (range_, ("far", _i))
    JOBS[f"cut_snow_far_{_i + 1}"] = (slope, (_i,))
for _i in range(3):
    JOBS[f"cut_snow_ridge_{_i + 1}"] = (range_, ("near", _i))
    JOBS[f"cut_snow_top_{_i + 1}"] = (canopy, (_i,))
JOBS.update({
    "cut_snow_mid_1": (fir, (0, "mid", 1)), "cut_snow_mid_2": (fir, (3, "mid", 2)), "cut_snow_mid_3": (fir, (1, "mid", 1)), "cut_snow_mid_4": (rocky, ("mid", 1)), "cut_snow_mid_5": (fir, (4, "mid", 1)), "cut_snow_mid_6": (hut, ()),
    "cut_snow_near_1": (fir, (1, "near")), "cut_snow_near_2": (fir, (3, "near")), "cut_snow_near_3": (fir, (0, "near")), "cut_snow_near_4": (fall, ("near",)), "cut_snow_near_5": (fir, (2, "near")), "cut_snow_near_6": (fir, (4, "near")),
    "cut_snow_cairn": (cairn, ()), "cut_snow_sign": (sign, ()), "cut_snow_rocks_1": (rocks, (0,)), "cut_snow_rocks_2": (rocks, (1,)), "cut_snow_drift_1": (heap, (0,)), "cut_snow_drift_2": (heap, (1,)),
    "cut_snow_grass": (grass, ()), "cut_snow_fir": (small_fir, ()), "cut_snow_sledge": (sledge, ()), "cut_snow_lantern": (lantern, ()), "cut_snow_log": (log, ()), "cut_snow_skis": (skis, ()), "cut_snow_fish": (fish, ()), "cut_snow_barrel": (barrel, ()),
    "cut_snow_road": (road, ())})


def make(key):
    f, a = JOBS[key]
    im = f(*a)
    if not key.endswith("_road"):
        # The crag, the hut and the broken fir keep the room over them: the game makes everything in these rows by its height.
        x0, y0, x1, y1 = im.getbbox()
        y0 = 0 if key in ("cut_snow_mid_4", "cut_snow_mid_6", "cut_snow_near_4", "cut_snow_near_5") or "_far_" in key or "_peak_" in key or "_ridge_" in key or "_top_" in key else y0
        half = max(im.width / 2 - x0, x1 - im.width / 2)
        x0, x1 = int(im.width / 2 - half), int(im.width / 2 + half)
        im = im.crop((x0, y0 - y0 % 2, x1 + (x1 - x0) % 2, y1 + (y1 - y0 + y0 % 2) % 2))
    im.save(ART / f"{key}@2x.webp", lossless=True, quality=60, method=3)
    return f"{key} {im.size}"


def look(folder):
    s, x, y, row = Image.new("RGB", (2600, 3600), (62, 76, 98)), 8, 8, 0
    for key in JOBS:
        im = Image.open(ART / f"{key}@2x.webp").convert("RGBA")
        k = min(.5, 420 / im.height)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        if x + im.width > 2590:
            x, y, row = 8, y + row + 10, 0
        s.paste(im, (x, y), im)
        x, row = x + im.width + 10, max(row, im.height)
    s.crop((0, 0, 2600, min(3600, y + row + 10))).save(Path(folder) / "snow.jpg", quality=93)


def main():
    if sys.argv[1:2] == ["look"]:
        return look(sys.argv[2])
    words = sys.argv[2:] if sys.argv[1:2] == ["some"] else [""]
    keys = [k for k in JOBS if any(w in k for w in words)]
    with ProcessPoolExecutor(4) as pool:
        for line in pool.map(make, keys):
            print(line)


if __name__ == "__main__":
    main()
