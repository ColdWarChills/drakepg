#!/usr/bin/env python3
"""The Mosquito, the ninth hero (2026-12-27, their "one speedy hero, with life steal on hits"): a small conceited fencer with a needle for a nose. He never stands, he
hovers with hanging legs, and what he drinks one sees at once: his belly. Drawn by hand here on the table of climb_cut.py, with the ink of the others (climb_flat.py,
inky), as climb_hare.py draws the Hare. Only `game` writes into src/assets/art and heroes.json.

  python scripts/climb_mosquito.py game                all of him: the sheets, the weapons, his face for the menus. Then climb_paperblocks.py mosquito, unity_art.py
  python scripts/climb_mosquito.py game sheets         hero_mosquito and hero_mosquito_straw, and their two entries in heroes.json (`head` proud, `laugh` while he feasts)
  python scripts/climb_mosquito.py game weapons        weapon_rapier and weapon_straw, each by itself
  python scripts/climb_mosquito.py game face           ui_face_mosquito and ui_shape_mosquito
  python scripts/climb_mosquito.py <folder> look       the hero proud and feasting, big and as small as in the fight, between three others
  python scripts/climb_mosquito.py <folder> poses      he as the game moves him, put together from his finished sheet
  python scripts/climb_mosquito.py <folder> blocks     his tiles beside all the others, as big as in the game and half as big

For other programs: climb_mosquito.hero(k, size, pose, feast, arm), the whole figure as a picture.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import climb_hare as hare  # noqa: E402
import climb_hyena as hyena  # noqa: E402
from climb_cut import Table, curve, oval, strip, turned  # noqa: E402
from climb_hyena import C, HOLE, arc, rimmed  # noqa: E402

ART, BOOK = hyena.ART, hyena.BOOK
VIOLET, LIT, DEEPEST = "c300ff", "e29bff", "3f0a63"                      # his colour, the light on it, the edge of his mask
CREAM, PALE, WHITE = "f7e4bf", "fff6e0", "fffaf0"                        # jacket and face, eyes, collar
LIMB, BAND = "2a2233", "f3dfba"                                          # arms and legs, the bands on them
BOOT, CUFF = "5a3522", "85532f"
BRONZE, STEEL = "d99a3c", "e6ecf4"
WING = "ede6fb"
FACE, LID, BLUSH, JUICE = "fbeccd", "a50fdc", "ff86ea", "b533ea"         # round his eyes, his lids, his cheek and tongue, what is in his belly
DIM, DARKER = (.70, .66, .80), (.74, .74, .82)                           # a plane in the shade: what is left of the colour

NECK, HIPS, NEARHIP, FARHIP, TAILPIN = (450, 478), (448, 650), (420, 660), (480, 660), (406, 662)
SHOULDER, FARSHOULDER, WINGPIN = (390, 562), (486, 548), (398, 540)
FIST, LEAN = (706, 632), -8.5                                            # his right hand, and how far the blade points up
FIST2, TILT = (712, 640), 7                                              # the same with the straw, and how far that leans forward


class Sheet(hare.Sheet):
    """The Hare's table over a part of the frame every hero is drawn in (his soles at y = 1000): all points stay in that frame. `box`: x0, y0, x1, y1."""
    def __init__(self, box, k=1.5):
        hyena.Sheet.__init__(self, box[2] - box[0], box[3] - box[1], k)
        self.out = np.array([-box[0], -box[1]], float)

    def mask(self, shape, pad=12):
        return Table.mask(self, [np.asarray(p, float)[:, :2] + self.out for p in (shape if isinstance(shape, list) else [shape])], pad)

    def done(self, *a, pin=None, **how):
        x, y = self.out
        return hyena.Sheet.done(self, *a, pin=pin and (pin[0] + x, pin[1] + y, pin[2], pin[3] + x, pin[4] + y), **how)


def along(spine, n=16):
    """A smooth line: its points, which way it goes at each, and what lies to its right there."""
    c = curve(spine, n, closed=False)
    d = np.gradient(c, axis=0)
    d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    return c, d, np.stack([-d[:, 1], d[:, 0]], 1)


def rings(spine, widths, bands, bow=7, n=20):
    """Rings round a limb or a belly along this line: from where to where on its way (0 to 1). They bow towards its end: it is round."""
    c, d, s = along(spine, n)
    w = np.interp(np.linspace(0, len(widths) - 1, len(c)), np.arange(len(widths)), widths) * .62
    across = lambda i, g: [c[i] + s[i] * w[i] * v + d[i] * bow * (1 - v * v) for v in g]
    at = lambda u: int(round(np.clip(u, 0, 1) * (len(c) - 1)))
    return [np.array(across(at(u), np.linspace(-1, 1, 11)) + across(at(v), np.linspace(1, -1, 11))) for u, v in bands]


def limb(t, spine, widths, bands, far=False):
    """A thin leg or arm, dark, with pale rings."""
    whole = [strip(spine, widths, 20), oval(*spine[0], widths[0] / 2, widths[0] / 2), oval(*spine[-1], widths[-1] / 2, widths[-1] / 2)]
    t.lay(whole, LIMB)
    keep = t.cover(whole)
    for r in rings(spine, widths, bands):
        t.lay(r, BAND, inside=keep)
    if far:
        t.plane(whole, DARKER)


# --- his head ----------------------------------------------------------------------------------------------------------

def feeler(t, spine, barbs=6, wide=50, far=False):
    """A feathery feeler: a bare stem, then a vane like a plume's, its edge cut into short barbs that all lean towards the tip, the longest in the middle."""
    c, d, n = along(spine)
    N, long = len(c) - 1, float(np.linalg.norm(np.diff(c, axis=0), axis=1).sum())
    first, step = .27, .68 / barbs

    def at(u, v, on=0.0):
        i = int(round(min(max(u, 0), 1) * N))
        return tuple(c[i] + n[i] * v + d[i] * on)
    sides = []
    for s in (-1, 1):
        side = []
        for i in range(barbs):
            u, w = first + step * i, wide * (.58 + .46 * math.sin(math.pi * (i + .7) / (barbs + .1)))
            side += [(*at(u, s * w * .30), 1), at(u + step * .30, s * w * .78, step * long * .10), (*at(u + step * .5, s * w, step * long * .82), 1)]
        sides.append(side)
    vane = C(at(first - .05, 0), *sides[0], (*at(first + step * barbs, -wide * .22), 1), (*at(1, 0, long * .05), 1), (*at(first + step * barbs, wide * .22), 1), *sides[1][::-1], n=8)
    whole = [strip(spine, [22, 21, 18, 8]), vane]
    t.lay(whole, VIOLET)
    keep = t.cover(whole)
    t.plane(strip([at(u, 0) for u in np.linspace(.05, .96, 7)], [7, 9, 10, 9, 8, 6, 3]), .55, inside=keep)
    if far:
        t.plane(whole, DARKER)


SKULL = [(436, 60), (530, 68), (608, 106), (660, 170), (683, 244), (681, 316), (668, 372), (646, 420), (612, 460), (566, 486), (512, 486), (446, 464), (370, 424), (298, 366), (251, 290), (238, 208), (264, 134), (334, 80)]
BACK = [(334, 80), (264, 134), (238, 208), (251, 290), (298, 366), (370, 424)]                        # where the mask ends behind: a carved edge
PLATE = C((566, 160, 1), (532, 134), (472, 124), (408, 142), (366, 198), (362, 276), (394, 338), (452, 364), (516, 356), (566, 334), (630, 318), (740, 312), (740, 160), (660, 122), (602, 132))


FULL = SKULL[:4] + [(684, 244), (692, 312), (718, 366), (722, 420), (696, 462), (650, 480), (598, 486), (556, 510), (488, 528), (410, 514), (338, 462), (284, 384), (250, 296)] + SKULL[15:]      # the same with his cheeks full


def skull(t, full=False):
    """The mask: one round board with a thick edge, violet, and pale where his eyes are."""
    whole = C(*(FULL if full else SKULL))
    t.lay(C(*[(x - 30, y + 12) for x, y in BACK][::-1], (440, 110), (500, 240), (440, 440)), DEEPEST)
    t.over(whole, VIOLET)
    keep = t.cover(whole)
    t.plane(C((180, 30), (330, 70), (296, 170), (300, 270), (352, 360), (450, 440), (560, 510), (180, 540)), DIM, inside=keep)
    t.plane(C((430, 20), (480, 84, 1), (556, 104), (612, 140), (648, 196), (720, 240), (720, 20)), .26, inside=keep)
    t.lay(PLATE, FACE, inside=keep)
    return keep


def eye(t, x, y, rx, ry, pupil, lid):
    """A big round eye under a heavy lid. `lid`: its edge, from the outer to the inner end."""
    ball = oval(x, y, rx, ry)
    t.lay(oval(x, y, rx + 9, ry + 9), HOLE)
    t.lay(ball, PALE)
    keep = t.cover(ball)
    t.lay(oval(*pupil), HOLE, inside=keep)
    a, b = (np.array(p, float) for p in lid)
    d = b - a
    a, b = a - d * .3, b + d * .3
    t.lay(np.array([a, b, b - (0, 300), a - (0, 300)]), LID, inside=keep)
    t.lay(np.array([a - (0, 6), b - (0, 6), b + (0, 5), a + (0, 5)]), HOLE, inside=keep)


def beard(t, near, far=None):
    """His moustache: from under the nose to both sides, each half thick at first and thin in its curled tip."""
    t.lay(([strip(far, [16, 25, 20, 12, 8], 16)] if far else []) + [strip(near, [16, 27, 32, 29, 23, 16, 12, 11, 10], 16)], HOLE)


NOSE = ((600, 344), (1066, 412))
HUNG = ((598, 338), (806, 556))      # and in the menus, where his head has to fill a square


def needle(t, feast=False, way=NOSE):
    """His nose: the snout grows out of his face, and out of it the needle, pale at its root and dark at its tip. While he drinks something runs up in it."""
    a, b = (np.array(p, float) for p in way)
    L = np.linalg.norm(b - a)
    d = (b - a) / L
    at = lambda u, w: tuple(a + d * u + np.array([-d[1], d[0]]) * w)
    whole = np.array([at(80, -18), at(L * .5, -14), at(L - 36, -8), at(L, 0), at(L - 36, 8), at(L * .5, 14), at(80, 18)])
    t.lay(whole, CREAM)
    keep = t.cover(whole)
    t.lay(np.array([at(L * .82, -40), at(L + 40, -40), at(L + 40, 40), at(L * .79, 40)]), HOLE, inside=keep)
    if feast:
        t.lay(np.array([at(80, -9), at(L * .80, -5), at(L * .78, 5), at(80, 9)]), VIOLET, inside=keep)
    snout = C((*at(-30, 4), 1), at(-6, -30), at(30, -37), at(64, -29), (*at(104, -23), 1), at(110, 0), (*at(104, 23), 1), at(64, 31), at(26, 40), at(-10, 40))
    t.lay(snout, VIOLET)
    t.plane(C(at(-60, 16), at(20, 12), at(70, 8), at(120, 4), at(120, 60), at(-60, 60)), DIM, inside=t.cover(snout))
    t.plane(C(at(20, -30), at(60, -23), at(98, -17), at(98, -11), at(60, -13), at(24, -18)), .40, inside=t.cover(snout))


def proud(t, hung=False):
    """His face nearly always: heavy lids, one brow up, a thin smile. `hung`: under a needle that hangs down one half of the moustache is not seen."""
    skull(t)
    eye(t, 622, 236, 50, 64, (648, 256, 13, 15), ((566, 224), (676, 248)))
    eye(t, 470, 246, 80, 84, (516, 269, 17, 19), ((386, 222), (554, 254)))
    t.lay(arc([(364, 158), (408, 102), (480, 86), (544, 122)], 28), HOLE)
    t.lay(arc([(580, 158), (608, 138), (642, 152)], 19), HOLE)
    t.line([(548, 446), (582, 462), (618, 456), (640, 436)], [4, 9, 9, 4])
    beard(t, [(604, 388), (560, 416), (500, 428), (434, 416), (380, 384), (344, 338), (338, 298), (360, 284), (370, 304)], None if hung else [(596, 388), (632, 414), (668, 414), (692, 392), (686, 372)])


def feasting(t):
    """And while he drinks: eyes shut with bliss, his cheeks full."""
    keep = skull(t, True)
    t.lay(arc([(380, 268), (408, 196), (470, 168), (530, 198), (556, 270)], 36), HOLE)
    t.lay(arc([(574, 256), (591, 199), (621, 181), (651, 200), (666, 252)], 27), HOLE)
    t.lay(turned(oval(0, 0, 50, 29), 8, to=(430, 420)), BLUSH, inside=keep)
    mouth = C((542, 420, 1), (600, 426), (656, 418), (704, 396, 1), (698, 440), (664, 470), (612, 476), (566, 458))
    t.lay(mouth, HOLE, inside=keep)
    t.lay(turned(oval(0, 0, 42, 21), -14, to=(640, 470)), BLUSH, inside=t.cover(mouth))
    beard(t, [(604, 386), (560, 366), (500, 352), (436, 354), (374, 340), (328, 300), (311, 254), (329, 233), (345, 251)], [(596, 388), (632, 404), (680, 396), (716, 368), (716, 340)])


def plume(t, feast=False):
    if feast:
        feeler(t, [(520, 90), (556, -20), (632, -112), (740, -166)], far=True)
        feeler(t, [(420, 90), (402, -30), (344, -132), (248, -196)])
    else:
        feeler(t, [(520, 90), (522, -30), (456, -126), (322, -170)], far=True)
        feeler(t, [(414, 90), (370, 6), (272, -34), (132, -4)])


def plume_close(t):
    """The same in the menus, close over his head."""
    feeler(t, [(520, 90), (526, -16), (474, -96), (362, -126)], 5, 50, far=True)
    feeler(t, [(410, 90), (374, 8), (304, -40), (206, -40)], 5, 50)


def plume_low(t):
    """And on his tile, lower still: his face has to be as big there as the others'."""
    feeler(t, [(506, 90), (498, 4), (430, -58), (312, -66)], 5, 50, far=True)
    feeler(t, [(404, 96), (356, 30), (280, 4), (180, 30)], 5, 50)


# --- his body ----------------------------------------------------------------------------------------------------------

def far_arm(t):
    """His left arm: the fist on his hip, the elbow out behind him."""
    limb(t, [(470, 548), (356, 560), (258, 604)], [48, 46, 44], [(.60, .76)], True)
    limb(t, [(258, 604), (326, 652), (404, 676)], [44, 42, 40], [(.34, .56)], True)


def body(t):
    """A padded jacket, narrow in the waist, his chest well out; a sash; a wide white collar."""
    tabs = [np.array([(400, 652), (446, 652), (440, 712), (364, 702)], float), np.array([(476, 652), (504, 650), (546, 694), (492, 710)], float), np.array([(440, 652), (482, 652), (498, 714), (434, 716)], float)]
    for s in tabs:
        t.over(s, CREAM, 5)
    jacket = C((390, 508), (450, 496), (520, 510), (550, 556), (536, 604), (502, 640), (500, 664, 1), (400, 664, 1), (394, 634), (370, 594), (364, 548))
    t.over(jacket, CREAM)
    keep = t.cover(jacket)
    t.plane(C((330, 500), (414, 500), (400, 570), (424, 660), (330, 680)), (.80, .74, .80), inside=keep)
    for x, y in ((526, 562), (522, 594), (508, 624)):
        t.lay(oval(x, y, 8, 8), HOLE)
    sash = strip([(390, 648), (448, 662), (510, 646)], [34, 36, 34])
    t.over(sash, VIOLET, 4)
    t.plane(C((370, 620), (420, 640), (424, 690), (370, 690)), DIM, inside=t.cover(sash))
    for r, c in ((22, BRONZE), (10, HOLE)):
        t.lay(turned(np.array([(-r, -r), (r, -r), (r, r), (-r, r)], float), -8, to=(484, 655)), c)
    ruff(t)


def ruff(t):
    """The collar: stiff white folds all round his neck, two layers, seen a little from above."""
    x, y, rx, ry, many = 456, 500, 130, 40, 16
    v = np.linspace(0, 2 * math.pi, 1441)
    edge = np.stack([x + rx * np.cos(v), y + ry * np.sin(v)], 1)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(edge, axis=0), axis=1))])
    s = (s / s[-1] * many + .5) % many      # how many folds so far; a fold hangs right in the middle
    out = np.stack([np.cos(v) / rx, np.sin(v) / ry], 1)
    out /= np.linalg.norm(out, axis=1, keepdims=True)
    folded = (edge + out * 15 * np.sqrt(np.abs(np.sin(math.pi * s)))[:, None])[:-1]
    t.over(folded + (4, 17), WHITE, 5)
    t.plane(folded + (4, 17), (.80, .76, .88))
    t.over(folded, WHITE, 5)
    keep = t.cover(folded)
    for i in range(1441):
        if i and int(s[i]) != int(s[i - 1]) and edge[i, 1] > y - 12:      # between two folds
            a, b = edge[i], np.array([x, y - 20])
            t.line([tuple(a + out[i] * 6), tuple(a + (b - a) * .22), tuple(a + (b - a) * .46)], [8, 6, 2], inside=keep)


def boot(t, at, lean, far=False):
    """A big boot of brown leather, far too wide for him, its cuff turned down. `at`: the middle of its upper end."""
    T = lambda p: turned(np.asarray(p, float)[:, :2], lean, to=at)
    foot = T(C((-26, 10, 1), (28, 10, 1), (24, 48), (40, 74), (78, 86), (112, 100), (110, 114, 1), (-34, 114, 1), (-34, 90), (-24, 54)))
    t.lay(foot, BOOT)
    t.lay([T([(-36, 104), (120, 104), (120, 118), (-36, 118)]), T([(-36, 94), (-4, 94), (-8, 118), (-36, 118)])], HOLE, inside=t.cover(foot))
    top = T(C((-58, -20, 1), (-30, -10), (0, -7), (30, -10), (58, -20, 1), (50, 22), (26, 36), (0, 32), (-24, 38), (-49, 24)))
    t.over(top, CUFF, 4)
    if far:
        t.plane([foot, top], DARKER)


def leg(t, spine, at, lean, far=False):
    # He looks into his boot from above: its dark opening lies behind the leg.
    t.lay(turned(oval(0, -20, 58, 13), lean, to=at), HOLE)
    limb(t, spine, [54, 50, 44], [(.30, .42), (.55, .67), (.80, .92)], far)
    boot(t, at, lean, far)


def near_leg(t):
    leg(t, [NEARHIP, (452, 762), (426, 872)], (424, 876), 6)


def far_leg(t):
    leg(t, [FARHIP, (558, 742), (554, 846)], (552, 842), 24, True)


def thin(t):
    """His belly when he is hungry."""
    spine, widths = [(412, 664), (350, 708), (300, 772), (282, 846)], [40, 66, 74, 60]
    whole = [strip(spine, widths, 20), turned(oval(0, 0, 29, 30), 0, to=(281, 846))]
    t.lay(whole, CREAM)
    keep = t.cover(whole)
    for r in rings(spine, widths, [(.24, .38), (.52, .66), (.81, .95)], 13):
        t.lay(r, LIMB, inside=keep)


BALLOON = (284, 864, 216)


def round_(t):
    """And after a good meal: a balloon as big as his head, his rings far apart and thin on it, and one sees how far it is full."""
    x, y, r = BALLOON
    way = np.array([x - TAILPIN[0], y - TAILPIN[1]]) / math.hypot(x - TAILPIN[0], y - TAILPIN[1])       # from his hips to its end
    side = np.array([-way[1], way[0]])
    mid = np.array([x, y], float)
    t.lay(turned(C((-26, -30, 1), (26, -30, 1), (17, 4), (30, 26, 1), (0, 32), (-30, 26, 1), (-17, 4)), math.degrees(math.atan2(way[1], way[0])) - 90, to=mid + way * r), LIMB)
    whole = [oval(x, y, r, r, 160), C((430, 650), (440, 690), (452, 790), (300, 720), (320, 676), (384, 648))]
    t.over(whole, CREAM, 5)
    keep = t.cover(whole)
    level = y - r * .50
    t.lay(np.array([(x - 300, level), (x + 300, level), (x + 300, y + 300), (x - 300, y + 300)], float), JUICE, inside=keep)
    t.lay(oval(x, level, r * .868, 17), LIT, inside=keep)
    for h, w in ((-.52, 11), (-.06, 13), (.38, 14), (.76, 14)):
        q = r * math.sqrt(1 - h * h)
        c = mid + way * h * r
        t.line([tuple(c + side * q * v + way * 44 * (1 - v * v) * math.sqrt(1 - h * h)) for v in np.linspace(-1.04, 1.04, 11)], [w, w], LIMB, inside=keep)
    for bx, by, br in ((-65, -76, 10), (-128, -1, 15), (-22, 75, 11), (20, -14, 8), (-46, 153, 12)):      # between the rings
        t.lay(oval(x + bx, y + by, br, br), LIT, inside=keep)
    t.tint(keep * (1 - t.cover(oval(x + 40, y - 40, r + 4, r + 4))), (.80, .74, .88))
    t.lay(strip([(x + 6, y - 92), (x + 52, y - 70), (x + 80, y - 26)], [12, 27, 12]), WHITE, inside=keep)      # where neither jacket nor leg covers it


def wing(t):
    T = lambda p: turned(np.asarray(p, float)[:, :2], -145, to=WINGPIN)
    whole = T(C((-8, -9), (60, -26), (180, -58), (300, -68), (384, -44), (412, 0), (386, 40), (300, 60), (180, 46), (60, 22), (-8, 9)))
    t.lay(whole, WING)
    keep = t.cover(whole)
    veins = [(0, 0), (150, 4), (300, 0), (420, -6)], [(70, -2), (190, -26), (300, -36), (390, -34)], [(110, 3), (210, 24), (310, 32), (384, 26)], [(210, -28), (270, -50), (320, -72)]
    t.plane([T(strip(pts, [9, 8, 6, 4])) for pts in veins], (.74, .66, .86), inside=keep)


# --- his right arm -----------------------------------------------------------------------------------------------------

def rapier(t, T):
    """(0, 0): in his fist; the blade goes to the right."""
    blade = T([(80, -14), (556, -11), (626, 0), (556, 11), (80, 14)])
    t.lay(blade, STEEL)
    t.plane(T([(80, 3), (600, 2), (640, 20), (80, 20)]), (.58, .62, .74), inside=t.cover(blade))
    # The guard: a bow of bronze round his fingers, a violet cup, its ring.
    t.lay(T(strip([(36, 60), (6, 74), (-32, 64), (-58, 26), (-64, 0)], [20, 20, 20, 20, 20])), BRONZE)
    t.lay(T([(-56, -10), (44, -10), (44, 10), (-56, 10)]), LIMB)
    t.lay(T(oval(-64, 0, 17, 18)), BRONZE)
    cup = T(C((36, -62, 1), (70, -56), (98, -32), (108, 0), (98, 32), (70, 56), (36, 62, 1)))
    t.over(cup, VIOLET, 4)
    t.plane(T([(20, 14), (120, 14), (120, 80), (20, 80)]), DIM, inside=t.cover(cup))
    t.plane(T(C((56, -44), (80, -36), (92, -16), (80, -18), (62, -32))), .55, inside=t.cover(cup))
    t.over(T(oval(36, 0, 12, 76)), BRONZE, 4)


def straw(t, T, up=-560, down=360):
    """(0, 0): in his fist; it stands upright, its neck folded and bent `up` there, its lower end `down` there."""
    w, R, bend = 24, 74, math.radians(64)
    # The line along its middle, from the lower end up, round the bend and out to the right.
    q = [(0, down - v) for v in np.linspace(0, down - up, 60)]
    q += [(R - R * math.cos(v), up - R * math.sin(v)) for v in np.linspace(0, bend, 40)[1:]]
    x, y = q[-1]
    q += [(x + math.sin(bend) * v, y - math.cos(bend) * v) for v in np.linspace(0, 126, 20)[1:]]
    c = np.array(q, float)
    d = np.gradient(c, axis=0)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    n = np.stack([-d[:, 1], d[:, 0]], 1)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    at = lambda u, v: np.array([np.interp(u, s, c[:, 0]) + np.interp(u, s, n[:, 0]) * v, np.interp(u, s, c[:, 1]) + np.interp(u, s, n[:, 1]) * v])
    neck, end = down - up - 26, down - up + R * bend + 16
    # In its bend it is folded: five ribs.
    ribs = [(u, w) for u in np.linspace(0, neck, 40)] + [(neck + (end - neck) * (i + v) / 5, w + b) for i in range(5) for v, b in ((.08, -3), (.30, 7), (.70, 7), (.92, -3))] + [(u, w) for u in np.linspace(end, s[-1], 12)]
    pole = T(np.array([at(u, v) for u, v in ribs] + [at(u, -v) for u, v in ribs[::-1]]))
    t.lay(pole, WHITE)
    keep = t.cover(pole)
    step, slant = 96, 52
    for u in np.arange(-slant - 10, s[-1] + slant, step):
        a, b = [at(u + slant * (1 - (v + 1) / 2), v * w * 1.4) for v in np.linspace(-1, 1, 7)], [at(u + step * .5 + slant * (1 - (v + 1) / 2), v * w * 1.4) for v in np.linspace(1, -1, 7)]
        t.lay(T(np.array(a + b)), VIOLET, inside=keep)
    for i in range(6):
        u = neck + (end - neck) * i / 5
        t.line([tuple(p) for p in T([at(u, -w - 2), at(u, 0), at(u, w + 2)])], [5, 4, 5], inside=keep)


HELD = lambda p: turned(np.asarray(p, float)[:, :2], LEAN, to=FIST)
UPRIGHT = lambda p: turned(np.asarray(p, float)[:, :2], TILT, to=FIST2)


def arm(t, fist, elbow):
    """A short puffed sleeve, the thin arm, a fencer's glove with a wide cuff."""
    x, y = fist
    wrist = (x - 40, y + 2)
    limb(t, [SHOULDER, ((SHOULDER[0] + elbow[0]) / 2 - 8, (SHOULDER[1] + elbow[1]) / 2 + 10), elbow, ((elbow[0] + wrist[0]) / 2, (elbow[1] + wrist[1]) / 2 + 4), wrist], [54, 52, 52, 48, 44], [(.46, .56), (.68, .78)])
    a = math.degrees(math.atan2(elbow[1] - SHOULDER[1], elbow[0] - SHOULDER[0]))
    T = lambda p: turned(np.asarray(p, float)[:, :2], a, to=SHOULDER)
    puff = T(C((-36, 0), (-26, -30), (6, -42), (48, -40), (78, -27, 1), (84, 0), (78, 27, 1), (48, 40), (6, 40), (-26, 30)))
    t.over(puff, CREAM, 5)
    for pts in ([(-16, -14), (28, -20), (76, -12)], [(-14, 14), (28, 19), (74, 12)]):      # slashed, violet under it
        t.lay(T(strip(pts, [4, 23, 4])), VIOLET, inside=t.cover(puff))
    t.over(T(C((74, -31, 1), (90, -28, 1), (96, 0), (90, 28, 1), (74, 31, 1), (80, 0))), VIOLET, 4)
    # The glove: its cuff, then his fingers round the grip.
    t.over(C((x - 96, y - 38, 1), (x - 34, y - 25, 1), (x - 30, y), (x - 34, y + 27, 1), (x - 94, y + 42, 1), (x - 86, y)), WHITE, 5)
    hand = C((x - 38, y - 24), (x - 14, y - 36), (x + 16, y - 36), (x + 32, y - 22), (x + 34, y + 4), (x + 30, y + 28), (x + 6, y + 36), (x - 22, y + 32), (x - 38, y + 20))
    t.over(hand, WHITE, 4)
    for dx in (-12, 9):
        t.line([(x + dx - 4, y - 14), (x + dx + 2, y + 8), (x + dx - 2, y + 36)], [3, 6, 7], inside=t.cover(hand))


ELBOW, ELBOW2 = (540, 644), (548, 658)
POINT, BLADE = HELD([(626, 0)])[0], HELD([(350, 0)])[0]
FOOT, MIDDLE = UPRIGHT([(0, 360)])[0], UPRIGHT([(0, -165)])[0]            # the straw's lower end, its middle


# --- put together ------------------------------------------------------------------------------------------------------

FINE = dict(wide=4.5, edge=4.5, side=7, shade=.22, lit=5)
# Every sheet of paper: which part of the frame it covers, who draws it, how its ink is.
LAYERS = {"plume": ((60, -300, 720, 200), plume, FINE), "plume_up": ((160, -320, 860, 200), lambda t: plume(t, True), FINE),
          "proud": ((160, 20, 840, 540), proud, {}), "feasting": ((160, 20, 840, 540), feasting, {}),
          "needle": ((560, 260, 1120, 460), needle, FINE), "needle_full": ((560, 260, 1120, 460), lambda t: needle(t, True), FINE),
          "plume_close": ((140, -200, 640, 200), plume_close, FINE), "plume_low": ((120, -200, 640, 200), plume_low, FINE), "proud_hung": ((160, 20, 840, 540), lambda t: proud(t, True), {}), "needle_hung": ((540, 260, 860, 620), lambda t: needle(t, way=HUNG), FINE),
          "far_arm": ((200, 480, 560, 740), far_arm, {}), "body": ((270, 440, 640, 750), body, {}),
          "near_leg": ((330, 600, 640, 1040), near_leg, {}), "far_leg": ((400, 600, 760, 1040), far_leg, {}),
          "thin": ((180, 600, 500, 920), thin, {}), "round": ((40, 600, 540, 1140), round_, {}), "wing": ((20, 120, 480, 660), wing, dict(wide=4, side=9, shade=.13, lit=0)),
          "rapier": ((600, 460, 1400, 760), lambda t: rapier(t, HELD), dict(wide=4.5, edge=5, side=0, shade=0, lit=0)), "arm": ((320, 480, 800, 750), lambda t: arm(t, FIST, ELBOW), {}),
          "straw": ((560, -160, 1060, 1060), lambda t: straw(t, UPRIGHT), dict(wide=4.5, side=12)), "arm_straw_": ((320, 480, 800, 750), lambda t: arm(t, FIST2, ELBOW2), {})}
# His loose pieces: what each is put together from, from behind to the front, and its pin.
LOOSE = {"wing": (("wing",), WINGPIN), "back": (("thin",), TAILPIN), "full": (("round",), TAILPIN), "farLeg": (("far_leg",), FARHIP), "leg": (("near_leg",), NEARHIP),
         "body": (("far_arm", "body"), HIPS), "head": (("plume", "proud", "needle"), NECK), "laugh": (("plume_up", "feasting", "needle_full"), NECK), "menus": (("plume_close", "proud", "needle_hung"), NECK), "tile": (("plume_low", "proud_hung", "needle_hung"), NECK),
         "arm": (("rapier", "arm"), SHOULDER), "arm_straw": (("straw", "arm_straw_"), SHOULDER), "arm_none": (("arm",), SHOULDER)}
KEPT = {}


def layer(name, k):
    if (name, k) not in KEPT:
        box, draw, how = LAYERS[name]
        t = Sheet(box, k)
        draw(t)
        KEPT[name, k] = t.done(**how)
    return KEPT[name, k]


def piece(name, k=1.5):
    """One of his loose pieces, k px to one of the frame's, and the spot of the frame at its upper left."""
    boxes = [LAYERS[n][0] for n in LOOSE[name][0]]
    x0, y0, x1, y1 = (f(b[i] for b in boxes) for i, f in enumerate((min, min, max, max)))
    out = Image.new("RGBA", (round((x1 - x0) * k), round((y1 - y0) * k)))
    for n, b in zip(LOOSE[name][0], boxes):
        out.alpha_composite(layer(n, k), (round((b[0] - x0) * k), round((b[1] - y0) * k)))
    return out, (x0, y0)


def laid(on, im, pin, at, turn=0, size=1.0):
    """A piece on a picture: its pin (px of the piece) at this spot, turned clockwise about it, so many times as big."""
    a = math.radians(turn)
    c, s = math.cos(a) / size, math.sin(a) / size
    q = im.convert("RGBa").transform(on.size, Image.AFFINE, (c, s, pin[0] - c * at[0] - s * at[1], -s, c, pin[1] + s * at[0] - c * at[1]), Image.BICUBIC).convert("RGBA")
    on.alpha_composite(q)


TABLE, OX, OY = (1640, 1520), 240, 330
BELLY = lambda full: .33 + .67 * full       # the balloon about its pin, from hardly more than the thin one to as big as his head


def hero(k=1.5, size=TABLE, pose=None, feast=False, arm="rapier", belly=None):
    """The whole figure, k px to one of the frame's. A spot (x, y) of the frame (his soles at y = 1000) lies at ((x + 240) * k, (y + 330) * k); `size`: how much of the table the picture
    shows. `pose`: a piece and how far it is turned about its joint, degrees clockwise ("wing" and "wing2" are his two wings). `feast`: he drinks. `arm`: what is in his hand: "rapier",
    "straw" or None. `belly`: 0 thin to 1 a balloon; nothing said: thin, while he drinks a balloon."""
    pose = pose or {}
    out = Image.new("RGBA", (round(size[0] * k), round(size[1] * k)))
    belly = (1 if feast else 0) if belly is None else belly
    for p in ("wing2", "wing", "back", "farLeg", "leg", "body", "head", "arm"):
        name, big = p.rstrip("2"), 1.0
        if p == "back" and belly > 0:
            name, big = "full", BELLY(belly)
        elif p == "head" and feast:
            name = "laugh"
        elif p == "arm":
            name = {"rapier": "arm", "straw": "arm_straw", None: "arm_none"}[arm]
        im, (x, y) = piece(name, k)
        px, py = LOOSE[name][1]
        laid(out, im, ((px - x) * k, (py - y) * k), ((px + OX) * k, (py + OY) * k), pose.get(p, {"wing": 12, "wing2": -20}.get(p, 0)), big)
    return out


AIR = 24


def solid(im):
    return im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()


def whole(name):
    """The piece as it goes into the game, 1 px a design px, cut to what is on it; and the spot of the frame at its upper left."""
    im, (x, y) = piece(name, 2)
    im = im.convert("RGBa").resize((im.width // 2, im.height // 2), Image.LANCZOS).convert("RGBA")
    b = solid(im)
    return im.crop(b), (x + b[0], y + b[1])


def sheets():
    """hero_mosquito and hero_mosquito_straw, and both entries in heroes.json. Only the arm lies somewhere else on the two."""
    from climb_heroes import bled
    from climb_measure import measure
    book = json.loads(BOOK.read_text(encoding="utf-8"))
    cut = {n: whole(n) for n in LOOSE if n not in ("arm_none", "menus", "tile")}
    wide, high = (lambda n: cut[n][0].width), (lambda n: cut[n][0].height)
    # Both heads, under them the arm with the rapier; beside them the arm with the straw over the round belly; beside that everything else.
    spot = {"head": (AIR, AIR), "laugh": (AIR, 2 * AIR + high("head"))}
    spot["arm"] = AIR, spot["laugh"][1] + high("laugh") + AIR
    x = spot["laugh"][0] + max(wide("head"), wide("laugh")) + AIR
    spot["arm_straw"], spot["full"] = (x, AIR), (x, 2 * AIR + high("arm_straw"))
    x += wide("arm_straw") + AIR
    y = AIR
    for row in (("body",), ("wing",), ("leg", "farLeg"), ("back",)):
        at = x
        for n in row:
            spot[n] = at, y
            at += wide(n) + AIR
        y += max(high(n) for n in row) + AIR
    joints = dict(neck=NECK, shoulder=SHOULDER, farShoulder=FARSHOULDER, hip=NEARHIP, farHip=FARHIP, tail=TAILPIN, wing=WINGPIN)
    for key, arm_, (tip, mid) in (("mosquito", "arm", (POINT, BLADE)), ("mosquito_straw", "arm_straw", (FOOT, MIDDLE))):
        here = {n: arm_ if n == "arm" else n for n in ("body", "head", "arm", "leg", "farLeg", "back", "laugh", "full", "wing")}
        W, H = (-(-(max(spot[m][i] + (wide, high)[i](m) for m in here.values()) + AIR) // 4) * 4 for i in (0, 1))
        assert max(W, H) <= 2048, f"hero_{key} is {W} x {H}: unity_art.py makes it twice as big"
        sheet = Image.new("RGBA", (W, H))
        e = {"w": W, "h": H, "tall": 1000}
        for n, m in here.items():
            im, o = cut[m]
            sheet.paste(im, spot[m])
            on = lambda p: [round(float(p[0] - o[0] + spot[m][0])), round(float(p[1] - o[1] + spot[m][1]))]
            e[n] = {"rect": [*spot[m], *im.size], "pin": on(LOOSE[m][1])}
            if n == "body":
                e[n].update({j: on(p) for j, p in joints.items()})
            if n == "arm":
                e[n].update(tip=on(tip), middle=on(mid))
            if n in ("leg", "farLeg"):
                a = np.asarray(im.getchannel("A")) > 128
                low = int(np.nonzero(a.any(1))[0].max())
                xs = np.nonzero(a[low - 30:low + 1].any(0))[0]
                e[n]["sole"] = [int(round((xs.min() + xs.max()) / 2)) + spot[m][0], low + 1 + spot[m][1]]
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
    for name, draw, size, lean, at in (("weapon_rapier", rapier, .80, -57, (120, 560)), ("weapon_straw", lambda t, T: straw(t, T, -200, 200), .82, 8, (300, 420))):
        t = Sheet((0, 0, 720, 720), k=2)
        draw(t, lambda p: turned(np.asarray(p, float)[:, :2], lean, size=size, to=at))
        im = t.done(wide=4.5, edge=4.5, side=0 if name == "weapon_rapier" else 10, shade=0 if name == "weapon_rapier" else .24, lit=0)
        im = im.convert("RGBa").resize((720, 720), Image.LANCZOS).convert("RGBA")
        b = solid(im)
        print(b[3] - b[1], "px high")
        hyena.kept(name, hyena.put_in(im, -(-(b[2] - b[0] + 8) // 4) * 4, 488))


def menus():
    """His head alone, proud, the needle hanging and the feelers close, with the dark line all round it: 420 px square (climb_kit.py face saves it)."""
    from climb_ink import rim
    head = rim(whole("menus")[0], 13)
    side = max(head.size)
    out = Image.new("RGBA", (side, side), (26, 19, 34, 0))
    out.paste(head, ((side - head.width) // 2, (side - head.height) // 2))
    return out.convert("RGBa").resize((420, 420), Image.LANCZOS).convert("RGBA")


def faces():
    """ui_face_mosquito, and ui_shape_mosquito: who is not here yet is his head as a dark shape."""
    import climb_kit
    climb_kit.face(["mosquito"])
    climb_kit.shapes(["mosquito"])


def posed(key="mosquito", feast=False, belly=None, lean=0, arm=0, head=0, leg=13, far=-7, wings=(12, -20), back=0, border=14):
    """Put together from his finished sheet as the game does it (RoadPose.cs), degrees clockwise. All but the legs goes with `lean`, the turn of his body about his hips, which hang
    in the air at (900, 1000). `belly`: 0 thin to 1 a balloon. 1900 x 1800."""
    e = json.loads(BOOK.read_text(encoding="utf-8"))[key]
    sheet = Image.open(ART / f"hero_{key}@2x.webp").convert("RGBA")
    out, b, hips = Image.new("RGBA", (1900, 1800)), e["body"], np.array((900.0, 1000.0))
    belly = (1 if feast else 0) if belly is None else belly
    for n, joint, a, size in (("wing", "wing", wings[1] + lean, 1), ("wing", "wing", wings[0] + lean, 1), ("full" if belly > 0 else "back", "tail", back + lean, BELLY(belly) if belly > 0 else 1), ("farLeg", "farHip", far, 1),
                              ("leg", "hip", leg, 1), ("body", None, lean, 1), ("laugh" if feast else "head", "neck", head + lean, 1), ("arm", "shoulder", arm + lean, 1)):
        p = e[n]
        x, y, w, h = p["rect"]
        at = hips + (turned(np.array([b[joint]], float) - b["pin"], lean)[0] if joint else 0)
        laid(out, sheet.crop((x, y, x + w, y + h)), (p["pin"][0] - x, p["pin"][1] - y), at, a, size)
    return hyena.rimmed_on(out, border) if border else out


# He as the game moves him.
WAYS = {"hovering": dict(), "wings up": dict(wings=(38, 6), lean=-2), "wings down": dict(wings=(-14, -46), lean=2), "flying ahead": dict(lean=35, leg=62, far=48, arm=-22, head=-22, wings=(24, -4), back=22),
        "back out": dict(lean=-16, leg=-16, far=-36, arm=6, head=8, wings=(-10, -40)), "the thrust": dict(lean=20, leg=52, far=30, arm=-14, head=-10, wings=(30, 0)), "arm raised": dict(arm=-62, lean=-6),
        "half full": dict(belly=.5), "full": dict(feast=True), "full, proud": dict(belly=1, leg=20, far=0), "the straw": dict(key="mosquito_straw"),
        "he sits": dict(key="mosquito_straw", feast=True, belly=.45, leg=-66, far=-78, back=24, wings=(-6, -34)), "sits, full": dict(key="mosquito_straw", feast=True, leg=-62, far=-80, back=30, wings=(-6, -34)),
        "flies with it": dict(key="mosquito_straw", lean=30, leg=58, far=44, arm=-24, head=-18, wings=(26, -2), back=20)}


def poses(to):
    """All of WAYS from his finished sheets, big enough to see a bad joint; and small, as high as in the fight."""
    n, w, h = 5, 380, 360
    rows = -(-len(WAYS) // n)
    W = Image.new("RGBA", (n * w, rows * h + 170), (37, 58, 56, 255))
    d = ImageDraw.Draw(W)
    for i, (word, how) in enumerate(WAYS.items()):
        im = posed(**how)
        W.alpha_composite(im.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA"), (i % n * w, i // n * h))
        d.text((i % n * w + 8, i // n * h + 4), word, fill=(255, 255, 255, 255))
        im = im.convert("RGBa").resize((266, 252), Image.LANCZOS).convert("RGBA")      # 140 px high
        W.alpha_composite(im.crop((40, 40, 230, 210)), (i * 134 - 20, rows * h))
    W.convert("RGB").save(to / "poses.jpg", quality=94)


def look(to):
    """Proud and feasting, big; both and the one with the straw as small as in the fight between three others, on the wood's dark ground and on a light one; and as black shapes."""
    a, b, c = hero(1.0), hero(1.0, feast=True), hero(1.0, arm="straw")
    top = 1420
    W = Image.new("RGBA", (2500, top + 420), (38, 62, 66, 255))
    d = ImageDraw.Draw(W)
    d.rectangle([1250, 0, 2500, top], fill=(214, 206, 190, 255))
    for im, x in ((a, 0), (b, 1250)):
        im = rimmed(im, 14)
        W.alpha_composite(im, (x, top - 8 - im.height))
    W.paste(hyena.wood(1250, 420, 330, .62, 4, 1.4), (0, top))
    d.rectangle([1250, top, 2500, top + 420], fill=(214, 206, 190, 255))
    fire, thorn, frost = (hyena.other(n) for n in ("fire", "thorn", "frost"))
    for x0 in (0, 1250):
        x = x0 + 70
        for h in (90, 130):
            for im, tall in (fire, (a, 1000), thorn, (b, 1000), frost, (c, 1000)):
                im = im.crop(im.getbbox())
                hyena.stand(W, im, x, top + 345, im.height * h / tall, wide=h / 200 * 2.8)
                x += h * .88
            x += 20
    for x, y, h, step in ((1010, 150, 60, 100), (1130, 180, 110, 170)):
        for i, im in enumerate((fire[0], a, c, hyena.hero(1.0))):
            im = rimmed(im, 14)
            im = im.resize((round(im.width * h / 1000), round(im.height * h / 1000)), Image.LANCZOS)
            W.paste((20, 18, 26, 255), (x, y + (i + 1) * step - im.height), im)
    W.convert("RGB").save(to / "look.jpg", quality=94)


def blocks(to):
    """His tiles beside all the others, as big as in the game and half as big: in a row as it falls, the small row in grey too; then of each hero one, two, three and the round one."""
    from climb_paperblocks import H, PH, PITCH, PW, ROUND, W
    on = Image.new("RGBA", (1720, 1230), (27, 21, 32, 255))

    def put(x, y, k, name, ends=("",)):
        for i, end in enumerate(ends):
            im = Image.open(ART / f"ui_block_{name}{end}@2x.webp").convert("RGBA")
            if end == "_round":
                im = im.resize((round(ROUND * k * .95),) * 2, Image.LANCZOS)
                on.alpha_composite(im, (round(x + i * PITCH * k), round(y + (H * k - im.height) / 2)))
                continue
            l, r = (0 if end in ("", "_l", "_l2") else 1), (0 if end in ("", "_r", "_r2") else 1)       # what the gap between two joined ones shows of each
            b = (PITCH - W) / 2 / W * .91
            im = im.crop((round((.045 - l * b) * PW), round(.025 * PH), round((.955 + r * b) * PW), round(.975 * PH)))
            x0, x1 = round(x + (i * PITCH - l * (PITCH - W) / 2) * k), round(x + (i * PITCH + W + r * (PITCH - W) / 2) * k)
            on.alpha_composite(im.resize((x1 - x0, round(H * k)), Image.LANCZOS), (x0, round(y)))
    row = ("hyena", "mosquito", "ram", "mosquito", "hyena", "frost", "stone", "mosquito", "fire")
    for x, k in ((20, 1), (1010, .5)):
        for i, n in enumerate(row):
            put(x + i * PITCH * k, 16, k, n)
    on.paste(on.crop((1000, 10, 1500, 86)).convert("L").convert("RGBA"), (1000, 86))
    names = ("mosquito", "hyena", "hare", "frost", "ram", "stone", "ranger", "thorn", "fire")
    for x, y, k in ((20, 172, 1), (20, 872, .5)):
        for i, n in enumerate(names):
            u, v = x + i % 2 * 850 * k, y + i // 2 * 139 * k
            for j, ends in ((0, ("",)), (1.08, ("_l2", "_r2")), (3.16, ("_l", "_m", "_r")), (6.24, ("_round",))):
                put(u + j * PITCH * k, v, k, n, ends)
    on.convert("RGB").save(to / "blocks.jpg", quality=94)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1:2] == ["game"]:
        for each in sys.argv[2:] or ("sheets", "weapons", "face"):
            {"sheets": sheets, "weapons": weapons, "face": faces}[each]()
        return
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    for what in sys.argv[2:]:
        {"look": look, "poses": poses, "blocks": blocks}[what](to)


if __name__ == "__main__":
    main()
