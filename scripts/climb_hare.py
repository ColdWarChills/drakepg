#!/usr/bin/env python3
"""The Hare, the eighth hero (2026-12-26, his "chaser"): he sleeps on his feet until another one's joined blocks go off, then his ears shoot up and he
rides down on his stamp where that one has just struck. Drawn by hand here on the table of climb_cut.py, with the ink of the others (climb_flat.py, inky),
as climb_hyena.py draws the Hyena. Only `game` writes into src/assets/art and heroes.json.

  python scripts/climb_hare.py game                    all of his: the sheets and the weapons, 20 s. Then climb_kit.py face, climb_kit.py shapes hare,
                                                       climb_paperblocks.py hare, climb_cards.py take hare (they take his heads from his sheet), unity_art.py
  python scripts/climb_hare.py game sheets             hero_hare and hero_hare_bell, and their two entries in heroes.json (`head` asleep, `laugh` awake)
  python scripts/climb_hare.py game weapons            weapon_stamp and weapon_bell, each by itself
  python scripts/climb_hare.py <folder> look           the hero asleep and awake, big and as small as in the fight, between three others
  python scripts/climb_hare.py <folder> poses          he as the game moves him, put together from his finished sheet
  python scripts/climb_hare.py <folder> blocks         his tiles beside all the others, as big as in the game and half as big

For other programs: climb_hare.hero(k, size, pose, awake, arm), the whole figure as a picture.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import climb_hyena as hyena  # noqa: E402
from climb_cut import Table, curve, oval, strip, turned  # noqa: E402
from climb_foes import tufts  # noqa: E402
from climb_hyena import C, HOLE, arc, grownpoly, rimmed  # noqa: E402

ART, BOOK = hyena.ART, hyena.BOOK
JADE, LIT, DEEP, DEEPEST = "22d6a0", "8df0cf", "12806a", "0c4f48"    # his colour, the light on it, in the shade, the inside of his ears and the edge of his mask
CREAM, PALE = "f3e2bd", "fff6e0"                                     # muzzle and shirt, teeth and eyes
VEST, TROUSERS, PATCH = "1f3b3a", "3a3345", "6d5a63"
BRONZE, WOOD, BARK, GRAIN = "d99a3c", "74452b", "a86a40", "4a2819"
GREEN, RUNS, SEA, BAND, BRASS = "4fa588", "7cc9a8", "2f8f78", "6b6238", "a8934a"    # the bell: green with age, where the rain ran down, in its dent, its bands, its lip
DIM, DARKER = (.60, .66, .74), (.74, .76, .82)                       # a plane in the shade: what is left of the colour
SHADE, LIGHT = (.73, .71, .81), .18                                  # the same two that the ink gives every edge (climb_flat.inky)
OUT = np.array([60, 300])                                            # the table begins so far left of the frame and over it: his ears end at y = -234

SHOULDER, ELBOW, FIST = (398, 640), (570, 720), (776, 764)
NECK, HIPS, NEARHIP, FARHIP, TAILPIN, FARSHOULDER = (450, 562), (452, 760), (398, 786), (508, 786), (352, 768), (530, 620)


class Sheet(hyena.Sheet):
    """The Hyena's table, its frame moved: all points stay in the frame every hero is drawn in (his soles at y = 1000)."""
    def mask(self, shape, pad=12):
        polys = [np.asarray(p, float)[:, :2] for p in (shape if isinstance(shape, list) else [shape])]
        if self.way:
            z, x, y, dx, dy, a = self.way
            polys = [turned(p, a, at=(x, y), size=z, to=(x + dx, y + dy)) for p in polys]
        return Table.mask(self, [p + OUT for p in polys], pad)

    def done(self, *a, pin=None, **how):
        return super().done(*a, pin=pin and (pin[0] + OUT[0], pin[1] + OUT[1], pin[2], pin[3] + OUT[0], pin[4] + OUT[1]), **how)

    def over(self, shape, colour, wide=5.5, inside=None):
        """A sheet on one of its own colour: it brings its own line, which shows only on what lies there already."""
        there = self.a * (1 if inside is None else inside)
        self.lay([grownpoly(np.asarray(p, float)[:, :2], wide) for p in (shape if isinstance(shape, list) else [shape])], HOLE, inside=there)
        return self.lay(shape, colour, inside=inside)

    def tint(self, m, how):
        """Shade or light on all that this mask of the whole table covers."""
        if isinstance(how, float):
            self.add = np.maximum(self.add, m * how)
        else:
            self.mul *= 1 - m[..., None] * (1 - np.array(how, np.float32))


def bordered(p, d):
    """The outline so many px farther out, at each point as many as `d` says."""
    p, d = np.asarray(p, float), np.asarray(d, float)
    if np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1]) <= 0:
        p, d = p[::-1], d[::-1]
    n = np.roll(p, -1, 0) - np.roll(p, 1, 0)
    n = np.stack([n[:, 1], -n[:, 0]], 1) / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
    return p + n * d[:, None]


# --- his ears ----------------------------------------------------------------------------------------------------------

def cap(a, b, way, much=.8, n=13):
    """A round end between two edges' last points: out towards `way`."""
    mid, across = (a + b) / 2, (a - b) / 2
    r = np.linalg.norm(across)
    return [mid + across * math.cos(v) + way * r * much * math.sin(v) for v in np.linspace(0, math.pi, n)]


def tipped(a, b, n=13):
    """The end of two edges that run towards each other: the round that touches both."""
    mid, across = (a[-1] + b[-1]) / 2, (a[-1] - b[-1]) / 2
    r = np.linalg.norm(across)
    u, v = (a[-1] - a[-4]) / np.linalg.norm(a[-1] - a[-4]), (b[-1] - b[-4]) / np.linalg.norm(b[-1] - b[-4])
    way = (u + v) / np.linalg.norm(u + v)
    q = math.acos(min(1, float(u @ v))) / 2
    return [mid - way * r * math.tan(q) + (across * math.cos(g) + way * r * math.sin(g)) / math.cos(q) for g in np.linspace(q, math.pi - q, n)]


def ear(t, spine, widths, slit, torn=None, way=1, far=False, upto=None):
    """An ear along a line from its root to its tip. `widths`: how far up, how wide. `way`: to which side it opens; `slit`: its dark inside: from, to, how wide, how far to that side (parts of the ear);
    `torn`: where somebody bit a piece out: how far up, on which side, how long, how deep. The far one is behind his mask; the near one grows out of it: the line at its sides begins thin.
    `upto`: only the part of it that lies in this shape: up to its fold."""
    whole = strip(spine, np.interp(np.linspace(0, 1, 60), *curve(widths, 12, closed=False).T), 18)
    n = len(whole) // 2
    a, b = whole[:n], whole[n:][::-1]              # its two edges, from the root to the tip
    c, half = (a + b) / 2, np.linalg.norm(a - b, axis=1) / 2
    d = np.gradient(c, axis=0)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    side = np.stack([-d[:, 1], d[:, 0]], 1) * way
    up = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    line = 5.5 * np.clip((up - 4) / 70, 0, 1) ** .7 - 2.5 * (up < 6)
    la, lb = line, line
    root, tip = cap(b[0], a[0], -d[0]), tipped(a, b)
    if torn:
        u, s, long, deep = torn
        q, o = (a, b) if s > 0 else (b, a)
        i, j = int((u - long / 2) * n), int((u + long / 2) * n)
        into = lambda v, k: q[int(i + (j - i) * v)] + (o[int(i + (j - i) * v)] - q[int(i + (j - i) * v)]) * k
        q = np.concatenate([q[:i], [into(0, 0), into(.34, deep * .66), into(.46, deep * .56), into(.64, deep), into(1, 0)], q[j + 1:]])
        lq = np.concatenate([line[:i], [5.5] * 5, line[j + 1:]])
        a, b, la, lb = (q, b, lq, lb) if s > 0 else (a, q, la, lq)
    shape = np.concatenate([a, tip, b[::-1], root])
    here = np.ones_like(t.a) if upto is None else t.cover(np.array(upto, float))
    if not far:
        t.lay(bordered(shape, np.concatenate([la, [5.5] * len(tip), lb[::-1], [-2.5] * len(root)])), HOLE, inside=t.a * here)
    elif upto is not None:
        t.lay(grownpoly(shape, 5.5), HOLE, inside=t.a * t.cover(grownpoly(np.array(upto, float), 5.5)))
    t.lay(shape, JADE, inside=here)
    keep = t.cover(shape) * here
    lo, hi = int(n * slit[0]), int(n * slit[1])
    w = half[lo:hi] * slit[2] * np.sin(np.linspace(0, math.pi, hi - lo)) ** .6
    mid = c[lo:hi] + side[lo:hi] * (half[lo:hi] * slit[3])[:, None]
    t.lay(np.concatenate([mid + side[lo:hi] * w[:, None], (mid - side[lo:hi] * w[:, None])[::-1]]), DEEPEST, inside=keep)
    if far:
        t.plane(shape, DARKER, inside=keep)
    return keep


UP = {"far": dict(spine=[(446, 250), (476, 130), (506, 10), (530, -108), (544, -224)], widths=[(0, 72), (.26, 86), (.52, 114), (.72, 112), (.88, 76), (.97, 38), (1, 22)], slit=(.26, .92, .50, .10), way=-1, far=True),
      "near": dict(spine=[(386, 226), (350, 104), (314, -4), (282, -112), (261, -214)], widths=[(0, 68), (.26, 92), (.52, 122), (.72, 120), (.88, 82), (.97, 40), (1, 22)], slit=(.15, .92, .52, .06), way=-1)}


# For the menus, in a square: a fifth shorter and wider apart, so that his face is as big there as the others' are.
WIDE = {n: {**e, "spine": turned(np.array(e["spine"], float) - e["spine"][0], a, size=.8, to=e["spine"][0]), "widths": [(u, w * .96) for u, w in e["widths"]]} for (n, e), a in zip(UP.items(), (12, -12))}


def flap(t, shape, far=False, over=True):
    """What hangs from the fold of an ear: limp, with its own light and shade where it lies on his mask (at the table's edge the ink brings them)."""
    there = t.a.copy()
    (t.over if over else t.lay)(shape, JADE)
    keep = t.cover(shape)
    if far:
        t.plane(shape, DARKER, inside=keep)
    on = keep * (there > .5)
    t.tint(on * (1 - t.cover(shape[:, :2] + (12, -12))), SHADE)
    t.tint(on * (1 - t.cover(shape[:, :2] + (-5.5, 5.5))), LIGHT)
    return keep


def ear_far(t, awake, up=UP):
    """Awake it stands straight up. Asleep it does so for a little more than half its length; there it is bent over hard, away from us, and hangs limp before his brow: one sees into it."""
    if awake:
        return ear(t, **up["far"])
    down = C((470, -108, 1), (524, -146), (604, -150), (682, -116), (732, -46), (752, 36), (752, 104), (740, 160), (722, 192), (706, 186), (682, 132), (664, 64), (632, 10), (571, -17, 1))
    keep = flap(t, down, True, over=False)
    t.lay(C((648, -92), (692, -28), (712, 44), (716, 104), (712, 152), (700, 120), (680, 50), (648, -10), (620, -40)), DEEPEST, inside=keep)
    ear(t, **UP["far"], upto=[(400, 500), (440, -135), (640, 45), (640, 500)])


def ear_near(t, awake, up=UP):
    """The same with the near one, but it is bent towards us and to the back, and hangs beside his shut eye; its torn edge goes down with it."""
    if awake:
        return ear(t, **up["near"], torn=(.60, 1, .16, .40))
    ear(t, **UP["near"], upto=[(150, 400), (150, 80), (372, -106), (500, 400)])
    bitten = [(114, 84, 1), (146, 106, 1), (142, 120, 1), (166, 138, 1), (118, 168, 1)]
    flap(t, C((354, -90, 1), (302, -116), (238, -118), (180, -92), (138, -36), (118, 40), *bitten, (126, 236), (152, 310), (188, 362), (212, 370), (232, 340), (242, 256), (238, 160), (230, 80), (236, 34), (258, -4, 1)))


# --- his mask ----------------------------------------------------------------------------------------------------------

BACK = [(440, 150), (366, 158), (308, 196), (271, 276), (262, 372), (284, 452)]
BROW = [(440, 150), (530, 156), (602, 182), (658, 230), (700, 292), (738, 344), (780, 380), (800, 420)]
TUFTS = tufts([(450, 596), (356, 556), (284, 452)], 3, 62, -.40, (.8, 1, .9))
PAD = C((566, 432), (606, 396), (670, 382), (732, 396), (764, 440), (762, 498), (716, 534), (644, 538), (584, 512), (558, 472))
FARPAD = C((742, 392), (790, 392), (826, 428), (828, 478), (796, 514), (752, 514), (726, 460))


def face(t, awake=False, up=UP):
    ear_far(t, awake, up)
    chin = [(806, 540), (786, 612), (724, 652), (640, 650), (550, 618)] if awake else [(804, 530), (782, 600), (712, 634), (616, 630), (520, 610)]
    skull = C(*BROW, *chin, *TUFTS, *BACK[::-1][1:-1])
    # The mask is a thick board: its edge.
    t.lay(C((420, 170), (520, 220), (520, 560), *[(x, y + 12, *q) for x, y, *q in TUFTS], *[(x - 32, y + 12) for x, y in BACK[::-1][:-1]]), DEEPEST)
    t.over(skull, JADE)
    keep = t.cover(skull)
    # Its side in the shade, the brow in the light.
    t.plane(C((200, 100), (346, 130), (322, 230), (314, 330), (338, 440), (420, 540), (560, 640), (200, 700)), DIM, inside=keep)
    t.plane(C((430, 100), (480, 160, 1), (560, 190), (620, 236), (660, 292), (730, 360, 1), (800, 330), (640, 100)), .22, inside=keep)
    # The mouth, under the muzzle.
    if awake:
        mouth = C((504, 436, 1), (560, 500), (640, 540), (720, 544), (800, 512, 1), (806, 556), (776, 612), (712, 634), (640, 624), (566, 574), (520, 510))
    else:
        mouth = C((602, 524, 1), (660, 540), (720, 536), (792, 506, 1), (780, 556), (742, 590), (688, 598), (634, 576))
    t.lay(mouth, HOLE)
    m = t.cover(mouth)
    if awake:
        t.lay(C((560, 600), (620, 570), (690, 588), (752, 570), (800, 600), (760, 680), (600, 680)), "d4627a", inside=m)
        t.line([(484, 462), (498, 432), (532, 414)], [4, 10, 4])
    # Two long crooked front teeth.
    tooth(t, 768, 508, 29, 74 if awake else 56, -8)
    tooth(t, 733, 520, 36, 92 if awake else 74, 6)
    # The muzzle: two pads, the nose, the split lip.
    t.over(FARPAD, CREAM, 5)
    t.over(PAD, CREAM, 5)
    pad = t.cover(PAD)
    t.plane(C((540, 440), (590, 470), (650, 500), (730, 500), (770, 480), (770, 560), (560, 560)), (.86, .80, .80), inside=pad)
    for x, y in ((636, 446), (664, 470), (626, 480)):
        t.lay(oval(x, y, 6.5, 6.5), "8a6a4a", inside=pad)
    t.lay(C((734, 372), (750, 356), (782, 353), (809, 366), (809, 382), (789, 403), (770, 420), (750, 402)), HOLE)
    t.plane(C((760, 364), (790, 364), (794, 374), (764, 375)), .40)
    if awake:
        for x, y, rx, ry, px, py, pr in ((668, 284, 52, 62, 686, 288, 13), (520, 318, 80, 80, 546, 322, 17)):
            t.lay(oval(x, y, rx + 9, ry + 9), HOLE)
            t.lay(oval(x, y, rx, ry), PALE)
            t.lay(oval(px, py, pr, pr * 1.1), HOLE)
    else:
        lid(t, keep, 520, 322, 80, 66, 32)
        lid(t, keep, 652, 292, 35, 50, 23)
    ear_near(t, awake, up)


def lid(t, keep, x, y, rx, ry, wide):
    """An eye shut under a heavy lid."""
    t.lay(oval(x, y, rx, ry), "1bb489", inside=keep)
    t.lay(arc([(x - rx * 1.06, y + ry * .10), (x - rx * .62, y + ry * .74), (x, y + ry * .98), (x + rx * .62, y + ry * .74), (x + rx * 1.06, y + ry * .06)], wide), HOLE, inside=keep)


def tooth(t, x, y, wide, long, lean):
    T = lambda p: turned(np.array(p, float)[:, :2], lean, to=(x, y))
    t.lay(T(C((-wide / 2, -20, 1), (wide / 2, -20, 1), (wide / 2 + 2, long * .5), (wide / 2 - 1, long - 4, 1), (2, long + 3), (-wide / 2 + 1, long - 2, 1), (-wide / 2 - 2, long * .5))), PALE)


# --- his body ----------------------------------------------------------------------------------------------------------

def tail(t):
    t.lay(C(*tufts([(364, 806), (318, 822), (284, 794), (284, 752), (318, 726), (362, 738)], 5, 17, .25, (.6, 1, 1.1, 1, .6))), CREAM)


def leg(t, hip, f, far=False):
    x, y = hip
    k = (f - x) * .5
    # The bare shin and the long foot, in one.
    t.lay(C((x + k - 17, 880, 1), (x + k + 21, 880, 1), (f + 19, 924), (f + 30, 944), (f + 64, 956), (f + 100, 958), (f + 126, 951), (f + 148, 963), (f + 155, 984), (f + 146, 1000, 1), (f - 34, 1000, 1), (f - 46, 988), (f - 45, 970), (f - 32, 948), (f - 21, 924)), JADE)
    for dx in (106, 130):
        t.line([(f + dx, 966), (f + dx + 4, 990)], [4, 8])
    # One leg of his trousers, as far as the knee.
    r = 36
    top = [(x - r * math.cos(a), y - r * math.sin(a)) for a in np.linspace(0, math.pi, 21)]
    cloth = np.concatenate([top, np.array([(x + r, y), (x + 40 + k, 898), (x + 22 + k, 906), (x + 12 + k, 896), (x - 8 + k, 910), (x - 24 + k, 898), (x - 40 + k, 906), (x - r, y)])])
    t.lay(cloth, TROUSERS)
    if far:
        t.plane([np.array([(x - 120, 700), (x + 300, 700), (x + 300, 1010), (x - 120, 1010)])], (.64, .68, .76))
    else:
        T = lambda p: turned(np.array(p, float), -8, to=(x + 10, 862))
        t.over(T([(-17, -16), (15, -18), (18, 14), (-15, 17)]), PATCH, 3, inside=t.cover(cloth))


def body(t):
    # His left arm: the hand is stuck in the pocket of his waistcoat.
    fore = strip([(600, 704), (562, 728), (506, 728)], [44, 42, 40])
    up = [strip([FARSHOULDER, (576, 656), (600, 704)], [64, 62, 58]), oval(600, 704, 29, 29)]
    t.lay(fore, JADE)
    t.lay(up, CREAM)
    t.plane([fore, *up], (.76, .74, .80))
    # The shirt: its tail hangs out under the belt.
    shirt = C((420, 560), (510, 560), (546, 596), (540, 690), (540, 750), (566, 802, 1), (538, 798), (512, 820), (480, 806), (440, 828), (404, 806), (374, 818), (342, 798, 1), (362, 750), (364, 680), (366, 610))
    t.lay(shirt, CREAM)
    keep = t.cover(shirt)
    t.plane(C((300, 730), (404, 750), (400, 850), (300, 860)), (.80, .74, .78), inside=keep)
    vest = C((402, 566), (446, 566, 1), (496, 660, 1), (528, 566, 1), (550, 600), (546, 690), (544, 754, 1), (450, 762), (358, 752, 1), (354, 680), (360, 610))
    t.lay(vest, VEST)
    keep = t.cover(vest)
    t.plane(C((330, 560), (420, 560), (396, 640), (400, 720), (410, 800), (320, 800)), DARKER, inside=keep)
    t.line([(496, 660), (500, 710), (500, 760)], [6, 6, 6], inside=keep)
    for y in (684, 716):
        t.lay(oval(516, y, 8.5, 8.5), BRONZE)
    t.lay(strip([(350, 742), (420, 752), (490, 752), (550, 742)], [34] * 4), HOLE)
    for r, c in ((24, BRONZE), (12, HOLE)):
        t.lay(turned(np.array([(-r, -r), (r, -r), (r, r), (-r, r)], float), -2, to=(502, 751)), c)


# --- what is in his hand -----------------------------------------------------------------------------------------------

HELD = lambda p: turned(np.asarray(p, float)[:, :2], -3, to=(FIST[0] + 2, FIST[1] + 8))


def skin(profile, g0=0, g1=180, out=0, flat=.12):
    """What one sees of a thing turned on a lathe, seen a little from above, between two seams (degrees round: 0 its right end, 90 towards us). `profile`: (height, half its width), from its top down."""
    y, r = curve(profile, 8, closed=False).T if len(profile) > 2 else np.array(profile, float).T
    r = r + out
    g = np.radians(np.linspace(g0, g1, 40))
    at = lambda i: np.stack([r[i] * np.cos(g), y[i] + flat * r[i] * np.sin(g)], 1)
    run = lambda v: np.stack([r * math.cos(v), y + flat * r * math.sin(v)], 1)
    return np.concatenate([run(g[0]), at(-1), run(g[-1])[::-1], at(0)[::-1]])


def lathe(t, T, profile, colour, light=.30, dark=128, wide=5, flat=.12):
    """A turned thing in one colour, its light and its shade running down its side."""
    whole = [T(skin(profile, flat=flat)), T(oval(0, profile[0][0], profile[0][1], profile[0][1] * flat))]
    t.over(whole, colour, wide)
    keep = t.cover(whole)
    t.plane(T(skin(profile, dark, 180, 3, flat)), DIM, inside=keep)
    if light:
        t.plane(T(skin(profile, 38, 60, 0, flat)), light, inside=keep)
    return keep


def stamp(t, T, near=False):
    """The old office stamp, the great one of climb_hare_things.py in his hand. (0, 0): the middle of its knob; it stands on y = 205. `near`: seen big, with the grain of its wood."""
    # The rubber, wet with ink that runs from its edge.
    lathe(t, T, [(166, 102), (192, 106)], DEEP, 0)
    g = np.radians(np.linspace(0, 180, 61))
    low = np.stack([106 * np.cos(g), 192 + 12.7 * np.sin(g)], 1)
    up = np.stack([105 * np.cos(g), 176 + 12.6 * np.sin(g) + 4 * np.sin(g * 7 + .5) + 2.5 * np.sin(g * 13 + 3.5)], 1)
    wet = [np.concatenate([low, up[::-1]])]
    for x, y, h, w in ((-56, 198, 25, 13), (54, 198, 19, 11)):       # two drops hang from it
        wet += [C((x - w * 1.5, y - 2), (x - w * .55, y + h * .45), (x - w * .5, y + h - w * .5), (x + w * .5, y + h - w * .5), (x + w * .55, y + h * .45), (x + w * 1.5, y - 2)), oval(x, y + h - w * .5, w * .56, w * .62)]
    t.lay([T(p) for p in wet], LIT)
    t.plane(T(np.array([(-120, 150), (-62, 150), (-62, 240), (-120, 240)])), DARKER, inside=t.cover([T(p) for p in wet]))
    # The block, round its upper edge a cream band, wood on top.
    lathe(t, T, [(120, 81), (168, 97)], JADE, wide=3)
    lathe(t, T, [(112, 80), (131, 86)], CREAM, wide=2)
    t.over(T(oval(0, 112, 80, 11.5)), BARK, 3)
    # The turned handle.
    lathe(t, T, [(94, 27), (108, 40)], WOOD, .22, wide=3)
    lathe(t, T, [(80, 24), (95, 26)], CREAM, wide=2)
    lathe(t, T, [(28, 19), (54, 24), (82, 19)], WOOD, .22, wide=3)
    t.over(T(oval(0, 0, 52, 43)), WOOD, 4)
    if near:
        keep = t.cover(T(oval(0, 0, 52, 43)))
        t.plane(T(oval(-24, 26, 60, 50)), DIM, inside=keep * (1 - t.cover(T(oval(9, -9, 53, 45)))))
        t.plane(T(oval(0, 0, 60, 60)), .22, inside=keep * (1 - t.cover(T(oval(-7, 7, 51, 43)))))
        for pts in ([(-34, 4), (-14, 13), (12, 14)], [(-22, 20), (-6, 25), (10, 25)], [(-7, 52), (-8, 64), (-5, 76)], [(3, 48), (2, 58), (4, 70)]):
            t.line(T(np.array(pts, float)), [1.5, 5, 1.5], GRAIN)
        for y, long, g0 in ((113, 46, 150), (110, 58, 40), (116, 50, 10)):
            g = np.radians(np.linspace(g0, g0 + 90, 12))
            t.line(T(np.stack([long * 1.1 * np.cos(g), 112 + long * .14 * np.sin(g)], 1)), [1.5, 4, 1.5], WOOD, inside=t.cover(T(oval(0, 112, 80, 11.5))) * (1 - t.cover(T(oval(0, 112, 42, 9)))))


def bell(t, T):
    """The old bell, the great one of climb_hare_things.py in his hand. (0, 0): in the crown of its loop; its mouth is at y = 192."""
    z = .326
    at = lambda *p: [((y - 28) * z, r * z) for y, r in p]
    loop = strip([((x - 320) * z, (y - 28) * z) for x, y in ((264, 146), (256, 92), (282, 46), (320, 32), (358, 46), (384, 92), (376, 146))], [15] * 7, 10)
    t.lay(T(loop), BAND)
    t.plane(T(np.array([(-60, -40), (-9, -40), (-9, 50), (-60, 50)])), DIM, inside=t.cover(T(loop)))
    lathe(t, T, at((556, 300), (616, 308)), BRASS, .42, wide=3, flat=.16)
    lip = t.cover(T(skin(at((556, 300), (616, 308)), flat=.16)))
    side = at((144, 78), (154, 116), (176, 148), (210, 166), (266, 178), (336, 188), (406, 202), (466, 226), (514, 256), (546, 280), (566, 292))
    keep = lathe(t, T, side, GREEN, .26, wide=3, flat=.14)
    Q = lambda *p: T([((x - 320) * z, (y - 28) * z) for x, y in curve(p, 8)])
    # Where the rain ran down it.
    for p in (((262, 262), (330, 262), (322, 330), (306, 300), (290, 420), (272, 330)), ((300, 500), (352, 500), (344, 560), (326, 530), (314, 588))):
        t.lay(Q(*p), RUNS, inside=keep, keep=True)
    # Where something hit it hard once: it goes in there, dark above, light below.
    t.lay(Q((530, 300), (478, 312), (452, 350), (466, 378, 1), (500, 372), (530, 372)), SEA, inside=keep, keep=True)
    t.lay(Q((530, 372), (500, 372), (466, 378, 1), (478, 404), (508, 424), (540, 428)), RUNS, inside=keep, keep=True)
    t.a *= 1 - t.cover(Q((580, 310), (506, 316), (486, 366), (512, 408), (580, 424)))
    # The crack that runs up from its lip, a piece is missing below.
    P = lambda *p: T([((x - 320) * z, (y - 28) * z) for x, y in p])
    t.lay(P((196, 700), (214, 640), (202, 604), (232, 566), (218, 530), (240, 478), (238, 534), (256, 570), (226, 608), (240, 644), (238, 700)), HOLE, inside=np.minimum(keep + lip, 1), keep=True)
    for y0, y1, r0, r1 in ((216, 244, 175, 183), (448, 480, 226, 242)):
        lathe(t, T, at((y0, r0), (y1, r1)), BAND, .30, wide=2)
    lathe(t, T, at((122, 62), (150, 72)), BAND, .30, wide=2)


# --- his right arm -----------------------------------------------------------------------------------------------------

def limb(t, elbow, fist):
    x, y = fist
    wrist = (x - 46, y - 24)
    t.lay([strip([elbow, ((elbow[0] + wrist[0]) / 2, (elbow[1] + wrist[1]) / 2 + 6), wrist], [48, 42, 38]), oval(*elbow, 24, 24)], JADE)
    t.lay([strip([SHOULDER, ((SHOULDER[0] + elbow[0]) / 2 - 4, (SHOULDER[1] + elbow[1]) / 2 + 8), elbow], [78, 76, 68]), oval(*SHOULDER, 39, 39)], CREAM)
    # The sleeve is rolled up to the elbow.
    a = math.degrees(math.atan2(elbow[1] - SHOULDER[1], elbow[0] - SHOULDER[0]))
    t.over(turned(C((-19, -38), (0, -44), (19, -40), (22, 0), (20, 40), (0, 44), (-19, 38), (-22, 0)), a, to=elbow), CREAM, 5)
    # The hand lies on the knob, its fingers round it.
    tips = [(x - 26, y + 6, 15, 18), (x + 5, y + 12, 16, 19), (x + 35, y + 6, 15, 19)]
    t.lay([C((x - 58, y - 44), (x - 28, y - 62), (x + 16, y - 61), (x + 46, y - 40), (x + 52, y - 4), (x + 30, y + 10), (x - 20, y + 8), (x - 40, y + 4), (x - 58, y - 4)), *[oval(*q) for q in tips]], JADE)
    for dx, dy in ((20, 12), (-11, 10)):
        t.line([(x + dx - 3, y - 24), (x + dx, y - 6), (x + dx, y + dy + 6)], [3, 7, 8])


STAMP, BELL = (HELD([(0, 205)])[0], HELD([(0, 104)])[0]), (HELD([(0, 204)])[0], HELD([(0, 112)])[0])      # each: the middle of its lower edge, its own middle


# --- put together ------------------------------------------------------------------------------------------------------

TABLE = (1000, 1360)
LEG, FARLEG = 366, 556                                               # where his two ankles stand
# His loose pieces: what each is put together from (one sheet of paper on the other, each with its own line), and its pin.
LOOSE = {"back": (("tail",), TAILPIN), "farLeg": (("far_leg",), FARHIP), "leg": (("near_leg",), NEARHIP), "body": (("body",), HIPS), "head": (("asleep",), NECK), "laugh": (("awake",), NECK),
         "arm": (("stamp", "limb"), SHOULDER), "arm_bell": (("bell", "limb"), SHOULDER), "arm_none": (("limb",), SHOULDER), "menus": (("menus",), NECK)}


def sheet_of(name, k):
    t = Sheet(*TABLE, k=k)
    how = {}
    if name == "near_leg":
        leg(t, NEARHIP, LEG)
    elif name == "far_leg":
        leg(t, FARHIP, FARLEG, True)
    elif name in ("asleep", "awake", "menus"):
        face(t, name != "asleep", WIDE if name == "menus" else UP)
    elif name in ("stamp", "bell"):
        globals()[name](t, HELD)
        how = dict(wide=4.5, side=9, shade=.20, lit=5)
    elif name == "limb":
        limb(t, ELBOW, FIST)
    else:
        globals()[name](t)
    return t.done(**how)


KEPT = {}


def piece(name, k=1.5):
    """One of his loose pieces on the table all of them share."""
    if (name, k) not in KEPT:
        out = None
        for n in LOOSE[name][0]:
            im = sheet_of(n, k)
            out = im if out is None else Image.alpha_composite(out, im)
        KEPT[name, k] = out
    return KEPT[name, k]


def hero(k=1.5, size=TABLE, pose=None, awake=True, arm="stamp"):
    """The whole figure, k px to one of the frame's. A spot (x, y) of the frame (his soles at y = 1000) lies at ((x + 60) * k, (y + 300) * k); `size`: how much of the table the picture
    shows. `pose`: a piece and how far it is turned about its joint, degrees clockwise. `arm`: what is in his hand: "stamp", "bell" or None."""
    pose = pose or {}
    out = Image.new("RGBA", (round(TABLE[0] * k), round(TABLE[1] * k)))
    for p in ("back", "farLeg", "leg", "body", "head", "arm"):
        name = "laugh" if p == "head" and awake else {"stamp": "arm", "bell": "arm_bell", None: "arm_none"}[arm] if p == "arm" else p
        im = piece(name, k)
        if pose.get(p):
            x, y = np.array(LOOSE[p][1]) + OUT
            im = im.convert("RGBa").rotate(-pose[p], Image.BICUBIC, center=(x * k, y * k)).convert("RGBA")
        out.alpha_composite(im)
    return out if size == TABLE else out.crop((0, 0, round(size[0] * k), round(size[1] * k)))


AIR = 24


def solid(im):
    return im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()


def whole(name):
    """The piece as it goes into the game, 1 px a design px."""
    im = piece(name, 2)
    return im.convert("RGBa").resize(TABLE, Image.LANCZOS).convert("RGBA")


def sheets():
    """hero_hare and hero_hare_bell, and both entries in heroes.json: `head` is the one asleep, `laugh` the one awake. The arm lies where nothing else moves for it."""
    from climb_heroes import bled
    from climb_measure import measure
    book = json.loads(BOOK.read_text(encoding="utf-8"))
    cut = {n: (whole(n), pin) for n, (_, pin) in LOOSE.items() if n not in ("arm_none", "menus")}
    size = lambda n: (lambda b: (b[2] - b[0], b[3] - b[1]))(solid(cut[n][0]))
    # The one asleep over the arm; beside them the one awake; beside that both legs over the body and the tail.
    spot = {"head": (AIR, AIR), "arm": (AIR, AIR * 2 + size("head")[1]), "laugh": (AIR * 2 + max(size(n)[0] for n in ("head", "arm", "arm_bell")), AIR)}
    x, y = spot["laugh"][0] + size("laugh")[0] + AIR, AIR * 2 + max(size("leg")[1], size("farLeg")[1])
    spot.update(leg=(x, AIR), farLeg=(x + size("leg")[0] + AIR, AIR), body=(x, y), back=(x + size("body")[0] + AIR, y))
    for key, arm_, (tip, mid) in (("hare", "arm", STAMP), ("hare_bell", "arm_bell", BELL)):
        here = {n: cut[arm_ if n == "arm" else n] for n in ("body", "head", "arm", "leg", "farLeg", "back", "laugh")}
        W, H = (-(-(max(spot[n][i] + size(arm_ if n == "arm" else n)[i] for n in here) + AIR) // 4) * 4 for i in (0, 1))
        sheet = Image.new("RGBA", (W, H))
        e = {"w": W, "h": H, "tall": 1000}
        for n, (im, pin) in here.items():
            b = solid(im)
            sheet.paste(im.crop(b), spot[n])
            on = lambda p: [round(float(p[0] + OUT[0] - b[0] + spot[n][0])), round(float(p[1] + OUT[1] - b[1] + spot[n][1]))]
            e[n] = {"rect": [*spot[n], b[2] - b[0], b[3] - b[1]], "pin": on(pin)}
            if n == "body":
                e[n].update(neck=on(NECK), shoulder=on(SHOULDER), farShoulder=on(FARSHOULDER), hip=on(NEARHIP), farHip=on(FARHIP), tail=on(TAILPIN))
            if n == "arm":
                e[n].update(tip=on(tip), middle=on(mid))
            if n in ("leg", "farLeg"):
                a = np.asarray(im.crop(b).getchannel("A")) > 128
                low = int(np.nonzero(a.any(1))[0].max())
                xs = np.nonzero(a[low - 30:low + 1].any(0))[0]
                e[n]["sole"] = [int(round((xs.min() + xs.max()) / 2)) + spot[n][0], low + 1 + spot[n][1]]
        book[key] = measure(e, sheet)
        bled(sheet, 6).save(ART / f"hero_{key}@2x.webp", lossless=True, quality=80, method=6, exact=True)
        print(f"hero_{key}: {W} x {H}, " + ", ".join(f"{n} {e[n]['rect'][2]} x {e[n]['rect'][3]}" for n in here))
    out = []
    for n, e in book.items():      # as climb_weapons.py writes it: a line for each piece
        first = ", ".join(f'"{k}": {e[k]}' for k in ("w", "h", "tall"))
        out.append(f'  "{n}": {{ {first},\n' + ",\n".join(f'    "{k}": {json.dumps(v)}' for k, v in e.items() if isinstance(v, dict)) + " }")
    BOOK.write_text("{\n" + ",\n".join(out) + "\n}\n", encoding="utf-8", newline="\r\n")


def weapons():
    """Each weapon by itself, 488 px high, its ink as wide as on the others (climb_weapons.py, alone)."""
    for name, draw, size, lean, at in (("weapon_stamp", lambda t, T: stamp(t, T, True), 1.76, 7, (350, 110)), ("weapon_bell", bell, 2.16, -7, (335, 66))):
        t = Sheet(720, 720, k=2)
        draw(t, lambda p: turned(np.asarray(p, float)[:, :2], lean, size=size, to=at - OUT))
        im = t.done(wide=4.5, edge=4.5, side=12, lit=5)
        im = im.convert("RGBa").resize((720, 720), Image.LANCZOS).convert("RGBA")
        b = solid(im)
        hyena.kept(name, hyena.put_in(im, -(-(b[2] - b[0] + 8) // 4) * 4, 488))


def menus():
    """His head alone, awake, with the dark line all round it: 420 px square (climb_kit.py face saves it; the six have theirs from climb_flat.py, face)."""
    from climb_ink import rim
    im = whole("menus")
    head = rim(im.crop(solid(im)), 13)
    side = max(head.size)
    out = Image.new("RGBA", (side, side), (26, 19, 34, 0))
    out.paste(head, ((side - head.width) // 2, (side - head.height) // 2))
    return out.convert("RGBa").resize((420, 420), Image.LANCZOS).convert("RGBA")


def posed(key="hare", awake=False, arm=0, head=0, leg=0, far=0, back=0, lean=0, border=14):
    """Put together from his finished sheet as the game does it (RoadPose.cs), degrees clockwise; both feet stand on the ground. 1500 x 1900; a spot (x, y) of the frame lies at (x + 198, y + 400)."""
    e = json.loads(BOOK.read_text(encoding="utf-8"))[key]
    sheet = Image.open(ART / f"hero_{key}@2x.webp").convert("RGBA")
    out, b, hips = Image.new("RGBA", (1500, 1900)), e["body"], np.array(HIPS) + (198.0, 400.0)
    for n, joint, a in (("back", "tail", back + lean), ("farLeg", "farHip", far), ("leg", "hip", leg), ("body", None, lean), ("laugh" if awake else "head", "neck", head + lean), ("arm", "shoulder", arm + lean)):
        p = e[n]
        x, y, w, h = p["rect"]
        at = hips + turned(np.array([b[joint]], float) - b["pin"], lean)[0] if joint else hips
        if "sole" in p:
            at = np.array([at[0], 1400 - max(turned(np.array([p[q]], float) - p["pin"], a)[0][1] for q in ("heel", "sole", "toe"))])
        big = Image.new("RGBA", out.size)
        big.paste(sheet.crop((x, y, x + w, y + h)), (round(at[0] - (p["pin"][0] - x)), round(at[1] - (p["pin"][1] - y))))
        out.alpha_composite(big.convert("RGBa").rotate(-a, Image.BICUBIC, center=tuple(at)).convert("RGBA") if a else big)
    return hyena.rimmed_on(out, border) if border else out


def poses(to):
    """He as the game moves him, from his finished sheets: the arm, the legs in a stride, both heads."""
    ways = [dict(), dict(arm=-60), dict(arm=-120), dict(arm=-170), dict(arm=30), dict(leg=35, far=-35), dict(leg=-35, far=35), dict(head=14), dict(head=-14),
            dict(awake=True), dict(awake=True, arm=-60, lean=-6), dict(awake=True, arm=-120), dict(awake=True, arm=-170), dict(awake=True, leg=35, far=-35, lean=8), dict(awake=True, head=14), dict(awake=True, head=-14),
            dict(key="hare_bell"), dict(key="hare_bell", awake=True, arm=-120)]
    n, w, h = 9, 330, 403
    W = Image.new("RGBA", (n * w, 2 * h), (120, 130, 134, 255))
    d = ImageDraw.Draw(W)
    for i, how in enumerate(ways):
        im = posed(**how).crop((20, 100, 1240, 1590)).resize((w, h), Image.LANCZOS)
        W.alpha_composite(im, (i % n * w, i // n * h))
        d.text((i % n * w + 8, i // n * h + 4), ", ".join(k if v is True else v if k == "key" else f"{k} {v}" for k, v in how.items()) or "at rest", fill=(20, 20, 26, 255))
    W.convert("RGB").save(to / "poses.jpg", quality=93)


def look(to):
    """Asleep and awake, big; both as small as in the fight between Fire, Thorn and Frost, on the wood's dark ground and on a light one; and as black shapes between the fox and the hyena."""
    a, b = hero(1.0, awake=False), hero(1.0)
    W = Image.new("RGBA", (2000, 1330 + 420), (38, 62, 66, 255))
    d = ImageDraw.Draw(W)
    d.rectangle([1000, 0, 2000, 1330], fill=(214, 206, 190, 255))
    for im, x in ((a, 20), (b, 1010)):
        im = rimmed(im, 14)
        W.alpha_composite(im, (x, 1310 - im.height))
    dark = hyena.wood(1000, 420, 330, .62, 4, 1.4)
    W.paste(dark, (0, 1330))
    d.rectangle([1000, 1330, 2000, 1750], fill=(214, 206, 190, 255))
    row = [hyena.other(n) for n in ("fire", "thorn", "frost")]
    for x, y, h, step in ((1740, 260, 60, 90), (1850, 210, 110, 160)):
        for i, im in enumerate((row[0][0], a, b, hyena.hero(1.0))):
            im = rimmed(im, 14)
            im = im.resize((round(im.width * h / 1000), round(im.height * h / 1000)), Image.LANCZOS)
            W.paste((20, 18, 26, 255), (x, y + (i + 1) * step - im.height), im)
    for x0 in (0, 1000):
        x = x0 + 60
        for h in (90, 130):
            for im, tall in (row[0], (a, 1000), row[1], (b, 1000), row[2]):
                im = im.crop(im.getbbox())
                hyena.stand(W, im, x, 1330 + 345, im.height * h / tall, wide=h / 200 * 2.8)
                x += h * .82
            x += 30
    W.convert("RGB").save(to / "look.jpg", quality=94)


def blocks(to):
    """His tiles beside all the others, as big as in the game and half as big: in a row as it falls, then of each hero one, two, three and the round one."""
    from climb_paperblocks import H, PH, PITCH, PW, ROUND, W
    on = Image.new("RGBA", (1700, 1150), (27, 21, 32, 255))

    def put(x, y, k, name, ends=("",)):
        for i, end in enumerate(ends):
            im = Image.open(ART / f"ui_block_{name}{end}@2x.webp").convert("RGBA")
            if end == "_round":
                im = im.resize((round(ROUND * k * .95),) * 2, Image.LANCZOS)
                on.alpha_composite(im, (round(x + i * PITCH * k), round(y + (H * k - im.height) / 2)))
                continue
            # what the gap between two joined ones shows of each
            l, r = (0 if end in ("", "_l", "_l2") else 1), (0 if end in ("", "_r", "_r2") else 1)
            b = (PITCH - W) / 2 / W * .91
            im = im.crop((round((.045 - l * b) * PW), round(.025 * PH), round((.955 + r * b) * PW), round(.975 * PH)))
            x0, x1 = round(x + (i * PITCH - l * (PITCH - W) / 2) * k), round(x + (i * PITCH + W + r * (PITCH - W) / 2) * k)
            on.alpha_composite(im.resize((x1 - x0, round(H * k)), Image.LANCZOS), (x0, round(y)))
    row = ("thorn", "hare", "frost", "hare", "thorn", "frost", "hare", "fire", "hare")
    for x, k in ((20, 1), (1010, .5)):
        for i, n in enumerate(row):
            put(x + i * PITCH * k, 16, k, n)
    names = ("hare", "thorn", "frost", "stone", "ranger", "fire", "ram", "hyena")
    for x, y, k in ((20, 176, 1), (20, 776, .5)):
        for i, n in enumerate(names):
            u, v = x + i % 2 * 850 * k, y + i // 2 * 146 * k
            for j, ends in ((0, ("",)), (1.08, ("_l2", "_r2")), (3.16, ("_l", "_m", "_r")), (6.24, ("_round",))):
                put(u + j * PITCH * k, v, k, n, ends)
    on.crop((0, 0, 1700, 1080)).convert("RGB").save(to / "blocks.jpg", quality=94)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1:2] == ["game"]:
        for each in sys.argv[2:] or ("sheets", "weapons"):
            {"sheets": sheets, "weapons": weapons}[each]()
        return
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    for each in sys.argv[2:] or ("look", "poses"):
        {"look": look, "poses": poses, "blocks": blocks}[each](to)


if __name__ == "__main__":
    main()
