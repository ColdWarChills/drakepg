#!/usr/bin/env python3
"""The Llama, the tenth hero (2026-12-27, their "it's often about the combination"): a shaggy white llama who could not care less. He knits everybody a hat out of his own wool,
one thread runs from bobble to bobble, and he chews. Drawn by hand here on the table of climb_cut.py, with the ink of the others (climb_flat.py, inky), as climb_mosquito.py
draws the Mosquito. Only `game` writes into src/assets/art and heroes.json.

  python scripts/climb_llama.py game                all of him: the sheets, the weapons, his face for the menus. Then climb_paperblocks.py llama, unity_art.py
  python scripts/climb_llama.py game sheets         hero_llama and hero_llama_scarf, and their two entries in heroes.json (`head` and `laugh`: his jaw on one side and on the other,
                                                    `bare`: his body once all of his wool is used up)
  python scripts/climb_llama.py game weapons        weapon_needle and weapon_scarf, each by itself
  python scripts/climb_llama.py game face           ui_face_llama and ui_shape_llama
  python scripts/climb_llama.py <folder> look       the hero in his wool and shorn, big and as small as in the fight, between four others
  python scripts/climb_llama.py <folder> poses      he as the game moves him, put together from his finished sheet
  python scripts/climb_llama.py <folder> blocks     his tiles beside all the others, as big as in the game and half as big

For other programs: climb_llama.hero(k, size, pose, chew, bare, arm), the whole figure as a picture.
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
import climb_mosquito as mosquito  # noqa: E402
from climb_cut import curve, oval, strip, turned  # noqa: E402
from climb_hyena import C, HOLE, rimmed  # noqa: E402
from climb_mosquito import along, laid, solid  # noqa: E402

ART, BOOK = hyena.ART, hyena.BOOK
BLUE = "3a5cff"                                                          # his colour
WOOL, SKIN = "fff8ea", "f4d9ac"                                          # his wool, his short-haired face and limbs
INNER, HOOF = "dfa58f", "5c4652"                                         # in his ears (grey ones look like horns when they are small), his hooves
STRAW, SEED = "d9c04a", "ecdc7c"                                         # the stalk he chews on
WOOD, PLASTER, PAD = "c98d4e", "e59a7c", "f9d3b4"
NIGHT, DEEP = (.62, .69, .77), (.40, .47, .60)                           # blue in the shade (2440c4), and at the bottom of a fold
DULL, DIM, DARKER = (.85, .845, .94), (.80, .74, .80), (.76, .76, .84)   # wool in the shade (d9d2dc), skin in the shade, a limb on his far side

NECK, HIPS, NEARHIP, FARHIP, TAILPIN = (430, 540), (440, 748), (394, 762), (508, 762), (366, 736)
SHOULDER, FARSHOULDER = (382, 630), (506, 590)


class Sheet(mosquito.Sheet):
    """The Mosquito's table. On it a part of him may stand aslant: `slant` is how far, degrees clockwise, and about which spot."""
    slant = None

    def mask(self, shape, pad=12):
        if self.slant:
            a, *at = self.slant
            shape = [turned(np.asarray(p, float)[:, :2], a, at=at, to=at) for p in (shape if isinstance(shape, list) else [shape])]
        return super().mask(shape, pad)


# --- wool --------------------------------------------------------------------------------------------------------------

def bumps(pts, deep=.42, n=11):
    """An outline of round bumps: from each of these points to the next one bump, bulging outwards by `deep` of its length. A point given as (x, y, d) has a bump of its own depth."""
    P = [np.array(p[:2], float) for p in pts]
    way = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, P[1:] + P[:1]))
    out = []
    for i, a in enumerate(P):
        d = P[(i + 1) % len(P)] - a
        h = pts[i][2] if len(pts[i]) > 2 else deep
        up = np.array([d[1], -d[0]]) * (1 if way > 0 else -1)
        for u in np.linspace(0, math.pi, n, endpoint=False):
            out.append(a + d * ((1 - math.cos(u)) / 2 - .12 * h * math.sin(2 * u)) + up * h * math.sin(u) ** .86)
    return np.array(out)


def creases(t, pts, middle, long=46, wide=8, inside=None, skip=()):
    """From where two bumps meet a line runs in, bent and thin at its end: the wool is thick there."""
    m = np.array(middle, float)
    for i, p in enumerate(pts):
        if i in skip:
            continue
        a = np.array(p[:2], float)
        d = (m - a) / np.linalg.norm(m - a)
        s = np.array([-d[1], d[0]]) * (1 if i % 2 else -1)
        L = long * (.8 + .4 * ((i * 7) % 5) / 4)
        t.line([tuple(a - d * 6), tuple(a + d * L * .5 + s * L * .10), tuple(a + d * L + s * L * .42)], [wide, wide * .85, 2], inside=inside)


def curl(t, x, y, r, turn=0, wide=7, flip=False, inside=None, much=1.0, how=None):
    """A curl in the wool: a line that rolls up. `much`: how far it goes in, less is a mere hook. `how`: pale instead of ink."""
    g = np.radians(np.linspace(-200, -200 + 450 * much, 17))
    k = np.linspace(1, 1 - .74 * much, 17)
    q = np.stack([np.cos(g) * k, np.sin(g) * k], 1) * r * ((-1, 1) if flip else (1, 1))
    way, widths = [tuple(p) for p in turned(q, turn, to=(x, y))], [2, wide * .7, wide, wide, wide, wide * .8, 3]
    if how:
        t.plane(strip(way, widths, 16), how, inside=inside)
    else:
        t.line(way, widths, inside=inside)


# --- his head ----------------------------------------------------------------------------------------------------------

CHIN = (-6, 430, 240)                                                    # he carries it high and looks down his nose at everybody

EARW = [(0, 44), (.2, 62), (.42, 84), (.62, 90), (.8, 74), (.93, 48), (1, 30)]


def ear(t, spine, size=1.0, far=False):
    """A long ear, bent like a banana: wool outside, bare skin inside. It opens to where he looks."""
    u = np.linspace(0, 1, 50)
    w = np.interp(u, *curve(EARW, 12, closed=False).T) * size
    whole = [strip(spine, w, 18), oval(*spine[-1], w[-1] / 2, w[-1] / 2)]
    t.lay(whole, WOOL)
    keep = t.cover(whole)
    c, d, s = along(spine, 18)
    n = len(c)
    lo, hi = int(n * .10), int(n * .92)
    half = np.interp(np.linspace(0, 1, n), u, w)[lo:hi] / 2
    q = np.sin(np.linspace(0, math.pi, hi - lo)) ** .5
    mid = c[lo:hi] + s[lo:hi] * (half * .24)[:, None]
    t.lay(np.concatenate([mid + s[lo:hi] * (half * .52 * q)[:, None], (mid - s[lo:hi] * (half * .56 * q)[:, None])[::-1]]), INNER, inside=keep)
    t.plane(np.concatenate([mid - s[lo:hi] * (half * .10 * q)[:, None], (mid - s[lo:hi] * (half * .60 * q)[:, None])[::-1]]), (.70, .70, .80), inside=keep)
    if far:
        t.plane(whole, DARKER)


def ears(t, low=False):
    """`low`: shorter, for the menus: there his head has to fill a square."""
    if low:
        ear(t, [(520, 26), (568, -42), (590, -108), (576, -170)], .86, True)
        ear(t, [(384, 40), (324, -22), (288, -90), (304, -158)], .94)
    else:
        ear(t, [(520, 26), (574, -56), (602, -140), (584, -216)], .92, True)
        ear(t, [(384, 40), (316, -36), (274, -122), (296, -210)])


def neck(t, less=0):
    """Long, in short wool: a few bumps behind and before. Its foot is hidden by the collar. `less`: so many px shorter, for the menus."""
    up = lambda pts: [(x, 216 + (y - 216) * (1 - less / 350), *d) for x, y, *d in pts]
    whole = bumps(up([(520, 566), (340, 566), (330, 512, .22), (324, 430, .24), (336, 352, .22), (356, 278, .2), (384, 216, .1), (540, 210), (520, 284, .12), (496, 374, .14), (500, 462, .12)]), .1)
    t.lay(whole, WOOL)
    keep = t.cover(whole)
    t.plane(C((280, 660), (280, 200), (400, 200), (392, 300), (376, 400), (386, 500), (410, 660)), DULL, inside=keep)
    t.plane(C((370, 180), (600, 180), (560, 322), (470, 346), (390, 304)), (.80, .79, .91), inside=keep)      # the shade of his head
    for x, y, r, a, f in ((462, 398, 17, 0, False), (420, 448, 17, 10, True), (474, 470, 15, 20, False))[1 if less else 0:2 if less else 3]:      # the wool is short here
        curl(t, x, up([(x, y)])[0][1], r, a, 6, f, keep, .75, (.70, .68, .84))


def collar(t, less=0):
    """A roll collar, knitted: his neck comes out of it, and it lies on his wool, or on his bare shoulders."""
    x, y = NECK[0], NECK[1] - less
    ring = C((x - 116, y - 30), (x - 96, y - 56), (x - 60, y - 48), (x + 4, y - 34), (x + 66, y - 46), (x + 100, y - 54), (x + 121, y - 28), (x + 116, y + 10), (x + 78, y + 44), (x + 6, y + 58), (x - 66, y + 46), (x - 110, y + 10))
    t.over(ring, BLUE, 5)
    keep = t.cover(ring)
    t.plane(C((x - 150, y - 80), (x - 78, y - 80), (x - 84, y - 20), (x - 46, y + 14), (x + 10, y + 26), (x + 80, y + 12), (x + 150, y - 20), (x + 150, y + 90), (x - 150, y + 90)), NIGHT, inside=keep)
    for u in np.linspace(-.84, .84, 8):
        a, b = (x + 3 + u * 108, y - 24 - 28 * u * u), (x + 5 + u * 86, y + 60 - 44 * u * u)
        t.plane(strip([a, ((a[0] + b[0]) / 2 + u * 15, (a[1] + b[1]) / 2 + 3), b], [7, 11, 9]), DEEP, inside=keep)


def lock(t, spine, widths, light=.34, root=True):
    """One heavy lock of his mop: thick, pointed at its end, the side to the lamp lit, the other one in the shade."""
    whole = strip(spine, widths, 18)
    t.over([whole, oval(*spine[0], widths[0] / 2, widths[0] / 2)] if root else whole, BLUE, 5)
    keep = t.cover(whole)
    c, d, s = along(spine, 18)
    n = len(c)
    w = np.interp(np.linspace(0, len(widths) - 1, n), np.arange(len(widths)), widths)
    u = np.linspace(0, 1, n)
    # (`s` points to the left of a lock that hangs down.)
    t.plane(np.concatenate([c + s * (w * (.52 - .46 * np.clip(u / .62, 0, 1) ** .8))[:, None], (c + s * (w * .9)[:, None])[::-1]]), NIGHT, inside=keep)
    if light:
        lo, hi = int(n * .12), int(n * .78)
        q = np.sin(np.linspace(0, math.pi, hi - lo)) ** .7
        mid = (c - s * (w * .25)[:, None])[lo:hi]
        t.plane(np.concatenate([mid + s[lo:hi] * (w[lo:hi] * .12 * q)[:, None], (mid - s[lo:hi] * (w[lo:hi] * .12 * q)[:, None])[::-1]]), light, inside=keep)


# From behind to the front, combed forward; the last ones lie on top.
LOCKS = [([(372, -4), (296, 26), (246, 92), (216, 150), (166, 196)], [84, 112, 96, 58, 8], .34),
         ([(496, -14), (586, 0), (650, 48), (690, 90), (742, 116)], [76, 104, 88, 54, 8], .34),
         ([(392, -10), (320, 46), (292, 130), (286, 194), (262, 250)], [94, 126, 112, 66, 8], .34),
         ([(478, -16), (560, 24), (612, 92), (640, 142), (684, 180)], [86, 112, 96, 58, 8], .34),
         ([(404, -14), (368, 50), (356, 136), (366, 198), (396, 256)], [90, 114, 102, 64, 8], .34),
         ([(456, -20), (520, 34), (556, 108), (574, 164), (614, 212)], [86, 118, 104, 62, 8], .34),
         ([(428, -20), (440, 50), (452, 136), (468, 190), (504, 246)], [84, 116, 104, 64, 8], .34)]


def mop(t):
    """A huge mop of hair: it hangs right over his eyes, nobody has ever seen them."""
    t.over(C((262, 146), (250, 66), (276, 4), (334, -34), (414, -52), (492, -50), (568, -26), (626, 22), (654, 84), (580, 146), (420, 156)), BLUE, 5)
    for spine, widths, light in LOCKS:
        lock(t, spine, widths, light)


def jaw(t, chews):
    """His lower jaw goes from one side to the other, always. `chews`: over to us and a little down, the cheek full."""
    if chews:
        low = C((400, 226), (480, 246), (560, 262), (616, 258), (652, 268), (672, 290), (664, 320), (632, 342), (584, 348), (526, 334), (466, 304), (420, 266))
        shade = C((360, 256), (440, 288), (530, 314), (600, 320), (690, 296), (690, 376), (380, 376))
    else:
        low = C((420, 206), (540, 206), (690, 210), (730, 222), (758, 238), (766, 264), (752, 294), (716, 310), (670, 308), (622, 292), (560, 276), (470, 262))
        shade = C((400, 246), (540, 264), (630, 274), (690, 288), (736, 282), (790, 260), (790, 356), (400, 356))
    t.lay(low, SKIN)
    t.plane(shade, DIM, inside=t.cover(low))


def snout(t, chews):
    """The long soft muzzle, and what one sees of his cheek. The corners of his mouth hang."""
    top = [(560, 56), (612, 82), (660, 96), (712, 98), (752, 110), (778, 136), (784, 170), (777, 204), (758, 226), (736, 220, 1), (727, 240), (698, 246), (662, 230)]
    cheek = [(626, 224), (612, 246), (584, 280), (534, 298), (474, 288), (414, 252), (366, 196), (360, 106), (440, 56)] if chews else [(626, 226), (596, 242), (566, 264), (520, 266), (460, 256), (396, 222), (356, 176), (360, 106), (440, 56)]
    whole = C(*top, *cheek)
    t.over(whole, SKIN)
    keep = t.cover(whole)
    if chews:
        t.plane(C((330, 126), (420, 226), (486, 262), (548, 262), (590, 232), (640, 212), (700, 230), (732, 214), (790, 196), (790, 356), (330, 356)), DIM, inside=keep)
        t.line([(606, 176), (624, 202), (620, 232)], [2, 7, 8], inside=keep)
    else:
        t.plane(C((330, 126), (430, 206), (520, 236), (586, 222), (650, 214), (700, 230), (732, 216), (790, 198), (790, 356), (330, 356)), DIM, inside=keep)
        t.line([(602, 202), (596, 230), (572, 258)], [2, 7, 8], inside=keep)
    t.plane(C((590, 66), (660, 98), (712, 98), (756, 112), (788, 152), (764, 150), (732, 126), (680, 120), (600, 114)), .42, inside=keep)
    # nostrils: two commas; under them the lip is split
    t.lay(C((706, 136, 1), (729, 135), (746, 154), (741, 170), (720, 162)), HOLE, inside=keep)
    t.lay(C((766, 130, 1), (780, 142), (780, 162), (770, 159), (764, 144)), HOLE, inside=keep)
    t.line([(760, 168), (752, 192), (735, 224)], [4, 7, 8], inside=keep)


def stalk(t, chews):
    """The stalk of grass in the corner of his mouth: up, down, up, down."""
    way = [(618, 246), (680, 300), (716, 360), (724, 430)] if chews else [(734, 234), (800, 196), (838, 130), (846, 48)]
    t.lay(strip(way, [17, 17, 16, 15], 14), STRAW)
    c, d, s = along(way)
    a = math.degrees(math.atan2(*d[-1][::-1]))
    grain = [(-16, 0, 1), (0, -14), (18, -23, 1), (22, -15), (42, -22, 1), (46, -13), (64, -16, 1), (92, 0, 1), (64, 16, 1), (46, 13), (42, 22, 1), (22, 15), (18, 23, 1), (0, 14)]
    t.over(turned(C(*grain), a, to=c[-1]), SEED, 4)


# --- his body ----------------------------------------------------------------------------------------------------------

CLOUD = [(338, 496), (252, 528), (184, 588), (174, 664), (218, 730), (300, 766), (398, 780), (500, 780), (596, 748), (660, 684), (670, 604), (618, 538), (530, 496)]


def cloud(t):
    """All of his wool: a cloud on two thin legs."""
    whole = bumps(CLOUD, .42)
    t.lay(whole, WOOL)
    keep = t.cover(whole)
    lit = bumps([(470 + (x - 425) * .92, 600 + (y - 638) * .86, .36) for x, y in CLOUD])
    t.tint(keep * (1 - t.cover(lit)), DULL)
    creases(t, CLOUD, (425, 638), 48, 8, inside=keep, skip=(0, 12))
    for x, y, r, a, f in ((566, 600, 27, 0, False), (290, 640, 28, 20, True), (424, 726, 26, 0, False)):
        curl(t, x, y, r, a, flip=f, inside=keep)


def limb(t, spine, widths, far=False):
    whole = [strip(spine, widths, 20), oval(*spine[0], widths[0] / 2, widths[0] / 2), oval(*spine[-1], widths[-1] / 2, widths[-1] / 2)]
    t.lay(whole, SKIN)
    if far:
        t.plane(whole, DARKER)
    return whole


def hoof(t, at, turn=0, far=False):
    """A cloven hoof that hangs down, empty. `at`: where the arm goes into it."""
    T = lambda p: turned(np.asarray(p, float)[:, :2], turn, to=at)
    for q in (C((-24, -26, 1), (0, -28), (4, 0), (0, 34), (-10, 46, 1), (-28, 28), (-33, 0)), C((-2, -28, 1), (24, -26, 1), (33, 0), (29, 30), (12, 48, 1), (2, 34), (-2, 0))):
        t.over(T(q), HOOF, 5)
    if far:
        t.plane(T(oval(0, 8, 60, 64)), DARKER)


def far_arm(t):
    """His left arm hangs down; it holds nothing."""
    limb(t, [FARSHOULDER, (612, 640), (692, 716), (704, 790)], [48, 46, 44, 40], True)
    hoof(t, (706, 814), 3, True)


# Shorn.
TRUNK = [(388, 552), (380, 604), (374, 650), (374, 694), (388, 738), (430, 764), (486, 774), (546, 770), (594, 744), (608, 704), (592, 668), (556, 644), (518, 624), (498, 598), (492, 552)]


def thin(t):
    """What there is of him under all that wool: narrow shoulders and a little pot belly."""
    whole = C(*TRUNK)
    t.over(whole, SKIN)
    keep = t.cover(whole)
    t.plane(C((300, 540), (412, 540), (406, 610), (402, 660), (420, 704), (476, 734), (552, 742), (660, 708), (660, 880), (300, 880)), DIM, inside=keep)
    for pts in ([(384, 662), (404, 672), (428, 670)], [(388, 690), (408, 699), (432, 696)]):      # his ribs
        t.line(pts, [2, 6, 2], inside=keep)
    for x, y, a in ((516, 754, -10), (498, 724, 24), (474, 612, -20), (444, 606, 10), (500, 660, 16), (546, 756, 14), (540, 690, 30)):      # stubbles
        t.plane(turned(strip([(0, -9), (3, 0), (0, 9)], [3, 6, 3]), a, to=(x, y)), (.62, .50, .50), inside=keep)
    t.line([(553, 718), (565, 729), (579, 721)], [3, 9, 3], inside=keep)                          # his navel
    plaster(t, 450, 726, -16, keep)


def shorts(t):
    """Boxer shorts, striped; his belly hangs over them, and two thin legs come out below."""
    whole = C((348, 722, 1), (466, 742), (594, 720, 1), (602, 782), (608, 838, 1), (546, 852), (484, 845, 1), (472, 816), (462, 803, 1), (452, 816), (440, 847, 1), (378, 854), (314, 840, 1), (330, 783))
    t.lay(whole, WOOL)
    keep = t.cover(whole)
    for u in (-.74, -.37, 0, .37, .74):
        x0, x1 = 468 + u * 118, 462 + u * 146
        t.lay(np.array([(x0 - 14, 702), (x0 + 14, 702), (x1 + 18, 864), (x1 - 18, 864)], float), BLUE, inside=keep)
    t.plane(C((280, 722), (384, 722), (372, 766), (354, 804), (440, 822), (462, 808), (500, 824), (660, 808), (660, 884), (280, 884)), DULL, inside=keep)
    t.line([(462, 808), (463, 778), (465, 744)], [6, 6, 3], inside=keep)
    band = C((343, 722, 1), (402, 747), (470, 757), (538, 750), (599, 720, 1), (605, 746, 1), (540, 774), (468, 782), (400, 773), (336, 748, 1))
    t.over(band, WOOL, 5)
    t.plane(C((310, 712), (400, 732), (392, 812), (310, 812)), DULL, inside=t.cover(band))


def plaster(t, x, y, turn, inside=None):
    T = lambda p: turned(np.asarray(p, float)[:, :2], turn, to=(x, y))
    t.over(T(C((-40, -13), (-32, -16), (32, -16), (40, -13), (44, 0), (40, 13), (32, 16), (-32, 16), (-40, 13), (-44, 0))), PLASTER, 4, inside=inside)
    t.plane(T(np.array([(-15, -20), (15, -20), (15, 20), (-15, 20)], float)), .62, inside=inside)
    for u in (-29, 29):
        for v in (-6, 6):
            t.plane(T(oval(u, v, 3.6, 3.6)), (.62, .50, .50), inside=inside)


def bare_arm(t):
    """The same arm, and one sees where it begins."""
    limb(t, [(490, 592), (592, 634), (682, 712), (700, 786)], [42, 42, 40, 38], True)
    hoof(t, (702, 810), 3, True)


def tail(t):
    limb(t, [TAILPIN, (300, 752), (226, 734)], [40, 36, 32])
    x, y = 176, 718
    tuft = bumps([(x + 40, y - 30), (x + 6, y - 50), (x - 34, y - 34), (x - 52, y + 4), (x - 34, y + 40), (x + 8, y + 50), (x + 42, y + 28)], .42)
    t.over(tuft, WOOL)
    t.tint(t.cover(tuft) * (1 - t.cover(oval(x + 20, y - 18, 56, 52))), DULL)


def leg(t, hip, f, far=False):
    """Thin; a thick striped leg warmer, slipped down in folds; a cloven hoof."""
    x, y = hip
    t.lay(oval(f + 3, 880, 60, 13), "1b2a86")                                                    # he sees into it from above: it is far too wide
    limb(t, [(x, y), ((x + f) / 2 + 3, 860), (f, 950)], [52, 48, 44], far)
    foot = [C((f + 6, 940, 1), (f + 40, 940, 1), (f + 60, 966), (f + 76, 1000, 1), (f + 26, 1000, 1), (f + 16, 972)), C((f - 36, 940, 1), (f + 6, 940, 1), (f + 14, 972), (f + 12, 1000, 1), (f - 52, 1000, 1), (f - 46, 970))]
    for q in foot:
        t.over(q, HOOF, 5)
    if far:
        t.plane(foot, DARKER)
    # its folds, the lowest first: the middle of each, how wide and high it is, which way it hangs
    for v, r, h, c, dx, tip in ((942, 72, 38, BLUE, 5, 4), (915, 60, 34, WOOL, -5, -5), (892, 66, 30, BLUE, 3, 5)):
        T = lambda p: turned(np.asarray(p, float)[:, :2], tip, to=(f + dx, v))
        q = T(C((-r, 2), (-r + 9, -h * .5), (0, -h * .5 + 5), (r - 9, -h * .5), (r, 0), (r - 7, h * .52), (0, h * .52 + 7), (-r + 7, h * .52)))
        t.over(q, c, 5)
        k = t.cover(q)
        t.plane(C((f - 130, v - 50), (f - r * .45, v - 50), (f - r * .36, v - 2), (f + 4, v + h * .22), (f + 100, v + h * .18), (f + 100, v + 70), (f - 130, v + 70)), DULL if c == WOOL else NIGHT, inside=k)
        for u in (-.62, -.30, .02, .34, .66):      # knitted
            t.plane(T(strip([(u * r, -h * .30), (u * r * 1.04, h * .10), (u * r, h * .46)], [3, 7, 4])), (.76, .75, .88) if c == WOOL else DEEP, inside=k)
        if far:
            t.plane(q, DARKER)


# --- his right arm -----------------------------------------------------------------------------------------------------

FIST, ELBOW, LEAN = (852, 652), (580, 700), 15
HELD = lambda p: turned(np.asarray(p, float)[:, :2], LEAN, to=FIST)
UP, DOWN, ROUND = 206, 122, 138                                          # the needle over and under his hoof, how big the ball is


def needle(t, T, z=1.0, up=UP, down=DOWN, r=ROUND):
    """(0, 0): between the two halves of his hoof. One giant wooden knitting needle, stuck through a ball of wool as big as his head. `z`: how big `T` makes it."""
    top = -up - 2 * r
    pole = T(C((-17, down, 1), (17, down, 1), (17, 0), (17, top - 10, 1), (5, top - 74, 1), (-5, top - 74, 1), (-17, top - 10, 1), (-17, 0)))
    t.lay(pole, WOOD)
    keep = t.cover(pole)
    t.plane(T(np.array([(-30, -900), (-5, -900), (-5, 900), (-30, 900)], float)), DIM, inside=keep)
    for pts in ([(4, 96), (7, 62), (4, 30)], [(6, -52), (3, -100), (7, -142)], [(5, -160), (8, -180), (5, -200)]):
        t.plane(T(strip(pts, [1.5, 5, 1.5])), (.66, .58, .55), inside=keep)
    knob = T(C((-34, down - 6), (-20, down - 20), (0, down - 22), (20, down - 20), (34, down - 6), (34, down + 12), (20, down + 24), (0, down + 27), (-20, down + 24), (-34, down + 12)))
    t.over(knob, WOOD, 5)
    t.plane(T(np.array([(-60, down - 40), (-10, down - 40), (-4, down + 60), (-60, down + 60)], float)), DIM, inside=t.cover(knob))
    yarn(t, T([(r * .52, -up - r * .30), (r * 1.04, -up + r * .22), (r * .86, -up + r * .80), (r * .70, -up + r * 1.30), (r * 1.10, -up + r * 1.66)]), 23 * z)
    ball(t, T([(0, -up - r)])[0], r * z)


def yarn(t, way, wide):
    """The thread itself: a white and a blue one twisted round each other."""
    way = [tuple(p) for p in way]
    c, d, s = along(way, 24)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    whole = strip(way, [wide] * 4, 24)
    t.over(whole, WOOL, 4.5)
    keep = t.cover(whole)
    at = lambda u, v: c[int(np.clip(np.searchsorted(L, u), 0, len(c) - 1))] + s[int(np.clip(np.searchsorted(L, u), 0, len(c) - 1))] * v
    for u in np.arange(-10, L[-1] + 20, 48):
        t.lay(np.array([at(u, -wide * .7), at(u + 25, -wide * .7), at(u + 43, wide * .7), at(u + 18, wide * .7)]), BLUE, inside=keep)


# How the ball is wound: which way a bundle runs, from where to where across the ball (-1 to 1), how many strands, whether a white or a blue one is first.
WOUND = ((-34, -1, 1, 7, 0), (43, -.20, .50, 4, 1))


def ball(t, at, r, wound=WOUND):
    """Wound out of white and blue wool, one bundle across the other."""
    x, y = at
    whole = oval(x, y, r, r, 120)
    t.over(whole, WOOL, 5.5)
    keep = t.cover(whole)
    for turn, lo, hi, n, first in wound:
        a = math.radians(turn)
        u, v = np.array([math.cos(a), math.sin(a)]), np.array([-math.sin(a), math.cos(a)])

        def ring(h, m=41):      # a ring of the ball, seen a little from the side; its ends and the outermost ones lie beyond the ball's edge
            q, beyond = math.sqrt(max(0, 1 - min(1, h * h))), math.copysign(.5, h) if abs(h) > .99 else 0
            return np.array([np.array(at) + r * (u * (q if not beyond else 1) * g * 1.02 + v * (h * .89 + beyond + .22 * q * math.sqrt(max(0, 1 - g * g)))) for g in np.linspace(-1.14, 1.14, m)])
        t.over(np.concatenate([ring(lo), ring(hi)[::-1]]), WOOL, 5, inside=keep)
        for i in range(n):
            t.lay(np.concatenate([ring(lo + (hi - lo) * i / n), ring(lo + (hi - lo) * (i + 1) / n)[::-1]]), BLUE if (i + first) % 2 else WOOL, inside=keep)
    t.tint(keep * (1 - t.cover(oval(x + r * .20, y - r * .18, r, r))), (.78, .77, .89))


def knit(t, way, wide=58, step=44, first=0, fringe=(False, False), deep=False):
    """A piece of his scarf along this line: broad stripes across it, white and blue, a row of stitches in each. `first`: which stripe it begins with; `fringe`: at its beginning, at its end."""
    way = [tuple(p) for p in way]
    c, d, s = along(way, 24)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    on = lambda a, u: np.array([np.interp(u, L, a[:, 0]), np.interp(u, L, a[:, 1])])
    at = lambda u, v: on(c, u) + on(s, u) * v
    n = max(1, round(L[-1] / step))
    step = L[-1] / n
    for end, u, way_ in ((fringe[0], 2, -1), (fringe[1], L[-1] - 2, 1)):
        for i, v in ((0, -.35), (3, .35), (1, -.12), (2, .12)) if end else ():
            a, g = at(u, v * wide), on(d, u) * way_
            b = a + g * (58 + 10 * (i % 2)) + on(s, u) * v * 40
            t.over([strip([tuple(a - g * 6), tuple((a + b) / 2 + on(s, u) * (4 if i % 2 else -4)), tuple(b)], [20, 24, 20]), oval(*b, 10, 10)], BLUE if i % 2 else WOOL, 4)
    whole = strip(way, [wide] * len(way), 24)
    t.over(whole, WOOL, 5)
    keep = t.cover(whole)
    for i in range(n):
        u0, u1 = i * step, (i + 1) * step
        if (i + first) % 2:
            side = np.linspace(u0, u1, 6)
            t.lay(np.array([at(u, -wide * .7) for u in side] + [at(u, wide * .7) for u in side[::-1]]), BLUE, inside=keep)
        for v in (-.23, .23):      # stitches
            m, o, w = at((u0 + u1) / 2, v * wide), on(d, (u0 + u1) / 2), on(s, (u0 + u1) / 2)
            for e in (-1, 1):
                t.plane(strip([tuple(m + o * 9 + w * 1.5 * e), tuple(m - o * 9 + w * 7.5 * e)], [6, 6]), DEEP if (i + first) % 2 else (.70, .68, .84), inside=keep)
    if deep:
        t.tint(keep, (.74, .74, .84))
    return keep


FIST2, ELBOW2 = (846, 652), (578, 702)
BALL, STICK = HELD([(0, -UP - ROUND)])[0], HELD([(0, -UP * .55)])[0]      # the middle of the ball, and of the piece of needle under it
RING, GRIP = (988, 408), FIST2                                           # the middle of the loop of the scarf, and where he holds it
LOOP = [(850, 660), (858, 560), (862, 440), (892, 312), (972, 226), (1066, 240), (1116, 344), (1098, 474), (1006, 584), (868, 656)]


def lasso(t):
    """The endless scarf, as he holds it: a big loop up beside his head, what is left of it hangs down from his hoof."""
    knit(t, [(838, 644), (806, 730), (808, 800), (852, 832), (896, 780), (872, 650)], 54, first=1, deep=True)
    knit(t, LOOP, 56, first=0)
    knit(t, [(850, 644), (888, 710), (930, 764), (928, 846)], 56, first=1, fringe=(False, True))


def back_scarf(t):
    """Its other end: it goes round behind him and out again on the other side, under his tail."""
    knit(t, [(470, 740), (350, 800), (236, 812), (140, 776), (40, 806)], 56, first=0, fringe=(False, True))


def coil(t):
    """The same by itself: a loose heap of rings, dark inside, one end hangs out over them. Where a ring closes this end lies on it."""
    for i, (x, y, rx, ry, a) in enumerate(((372, 528, 176, 78, 4), (342, 470, 170, 76, -5), (368, 410, 176, 76, 3), (348, 352, 168, 74, -4), (362, 292, 160, 72, 4))):
        t.lay(turned(oval(0, 0, rx - 20, ry - 20), a, to=(x, y)), "1b2a86")
        if i == 4:      # the ring under the last one, seen from inside
            g = np.radians(np.linspace(170, 370, 11))
            knit(t, turned(np.stack([np.cos(g) * (rx - 14), np.sin(g) * (ry - 6)], 1), a, to=(x, y + 46)), 62, 52, first=1, deep=True)
        g = np.radians(np.linspace(140, 500, 17))
        knit(t, turned(np.stack([np.cos(g) * rx, np.sin(g) * ry], 1), a, to=(x, y)), 66, 52, first=i % 2)
    knit(t, [(262, 300), (216, 372), (232, 452), (200, 540)], 66, 52, first=1, fringe=(False, True))


def arm(t, fist, elbow):
    x, y = fist
    wrist = (x - 44, y + 10)
    limb(t, [SHOULDER, ((SHOULDER[0] + elbow[0]) / 2 - 4, (SHOULDER[1] + elbow[1]) / 2 + 10), elbow, ((elbow[0] + wrist[0]) / 2, (elbow[1] + wrist[1]) / 2 + 6), wrist], [54, 53, 52, 48, 44])
    # A tuft of wool sits on his shoulder. (When he is shorn it is all they have left him.)
    X, Y = SHOULDER
    tuft = bumps([(X + 34, Y - 28), (X - 8, Y - 44), (X - 44, Y - 24), (X - 50, Y + 18), (X - 18, Y + 46), (X + 26, Y + 40), (X + 46, Y + 6)], .40)
    t.over(tuft, WOOL)
    k = t.cover(tuft)
    t.tint(k * (1 - t.cover(oval(X + 16, Y - 14, 58, 52))), DULL)
    curl(t, X + 2, Y + 2, 17, 0, inside=k, much=.7)
    # The near half of the hoof lies over what he holds.
    q = C((x - 58, y - 20, 1), (x - 34, y - 32), (x + 2, y - 36), (x + 36, y - 24), (x + 46, y - 4), (x + 32, y + 14), (x + 2, y + 18), (x - 24, y + 28), (x - 52, y + 40, 1), (x - 64, y + 10))
    t.over(q, HOOF, 5)


def hoof_far(t, fist):
    """The other half of that hoof, behind it."""
    x, y = fist
    t.lay(C((x - 50, y + 22), (x - 20, y + 16), (x + 20, y + 20), (x + 48, y + 28), (x + 54, y + 48), (x + 36, y + 62), (x - 6, y + 60), (x - 40, y + 50)), HOOF)


# --- put together ------------------------------------------------------------------------------------------------------

LESS = 116                                                               # in the menus his neck is so much shorter
STEM = dict(wide=3.5, edge=3, side=0, shade=0, lit=0)
FACE, BODY = (100, -330, 960, 660), (100, 420, 800, 940)
# Every sheet of paper: which part of the frame it covers, who draws it, how its ink is.
LAYERS = {"ears": (FACE, ears, {}), "neck": (FACE, neck, {}), "collar": (FACE, collar, {}), "jaw": (FACE, lambda t: jaw(t, False), {}), "jaw_": (FACE, lambda t: jaw(t, True), {}),
          "snout": (FACE, lambda t: snout(t, False), {}), "snout_": (FACE, lambda t: snout(t, True), {}), "stalk": (FACE, lambda t: stalk(t, False), STEM), "stalk_": (FACE, lambda t: stalk(t, True), STEM), "mop": (FACE, mop, {}),
          "far_arm": (BODY, far_arm, {}), "cloud": (BODY, cloud, {}), "tail": ((80, 620, 440, 840), tail, {}), "bare_arm": (BODY, bare_arm, {}), "thin": (BODY, thin, {}), "shorts": (BODY, shorts, {}),
          "near_leg": ((280, 700, 540, 1040), lambda t: leg(t, NEARHIP, 378), {}), "far_leg": ((400, 700, 660, 1040), lambda t: leg(t, FARHIP, 514, True), {}),
          "needle": ((700, -240, 1300, 1000), lambda t: needle(t, HELD), dict(wide=5, edge=5, side=11, shade=.2, lit=5)), "hoof_far": ((760, 560, 1040, 820), lambda t: hoof_far(t, FIST), {}), "arm": ((280, 500, 1040, 840), lambda t: arm(t, FIST, ELBOW), {}),
          "lasso": ((760, 120, 1180, 1000), lasso, {}), "hoof_far2": ((760, 560, 1040, 820), lambda t: hoof_far(t, FIST2), {}), "arm2": ((280, 500, 1040, 840), lambda t: arm(t, FIST2, ELBOW2), {}),
          "back_scarf": ((-60, 680, 540, 900), back_scarf, {}),
          "ears_low": (FACE, lambda t: ears(t, True), {}), "neck_low": (FACE, lambda t: neck(t, LESS), {}), "collar_low": (FACE, lambda t: collar(t, LESS), {})}
# His loose pieces: what each is put together from, from behind to the front, and its pin.
LOOSE = {"back": (("tail",), TAILPIN), "farLeg": (("far_leg",), FARHIP), "leg": (("near_leg",), NEARHIP), "body": (("far_arm", "cloud"), HIPS), "bare": (("bare_arm", "shorts", "thin"), HIPS),
         "head": (("ears", "neck", "collar", "jaw", "stalk", "snout", "mop"), NECK), "laugh": (("ears", "neck", "collar", "jaw_", "stalk_", "snout_", "mop"), NECK),
         "menus": (("ears_low", "neck_low", "collar_low", "jaw_", "stalk_", "snout_", "mop"), NECK),
         "arm": (("hoof_far", "needle", "arm"), SHOULDER), "arm_none": (("arm",), SHOULDER), "arm_scarf": (("hoof_far2", "lasso", "arm2"), SHOULDER), "back_scarf": (("back_scarf", "tail"), TAILPIN)}
KEPT = {}


def layer(name, k):
    if (name, k) not in KEPT:
        box, draw, how = LAYERS[name]
        t = Sheet(box, k)
        t.slant = CHIN if name.rstrip("_") in ("ears", "ears_low", "jaw", "stalk", "snout", "mop") else None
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


TABLE, OX, OY = (1560, 1440), 240, 340


def hero(k=1.5, size=TABLE, pose=None, chew=False, bare=False, arm="needle"):
    """The whole figure, k px to one of the frame's. A spot (x, y) of the frame (his soles at y = 1000) lies at ((x + 240) * k, (y + 340) * k); `size`: how much of the table the picture shows.
    `pose`: a piece and how far it is turned about its joint, degrees clockwise. `chew`: his jaw on the other side. `bare`: shorn. `arm`: what is in his hand: "needle", "scarf" or None."""
    pose = pose or {}
    out = Image.new("RGBA", (round(size[0] * k), round(size[1] * k)))
    for p in ("back", "farLeg", "leg", "body", "head", "arm"):
        name = {"body": "bare" if bare else "body", "head": "laugh" if chew else "head", "arm": {"needle": "arm", "scarf": "arm_scarf", None: "arm_none"}[arm], "back": "back_scarf" if arm == "scarf" else "back"}.get(p, p)
        im, (x, y) = piece(name, k)
        px, py = LOOSE[name][1]
        laid(out, im, ((px - x) * k, (py - y) * k), ((px + OX) * k, (py + OY) * k), pose.get(p, 0))
    return out


AIR = 24


def whole(name):
    """The piece as it goes into the game, 1 px a design px, cut to what is on it; and the spot of the frame at its upper left."""
    im, (x, y) = piece(name, 2)
    im = im.convert("RGBa").resize((im.width // 2, im.height // 2), Image.LANCZOS).convert("RGBA")
    b = solid(im)
    return im.crop(b), (x + b[0], y + b[1])


def sheets():
    """hero_llama and hero_llama_scarf, and both entries in heroes.json. Only the arm is another one, and what hangs out behind him."""
    from climb_heroes import bled
    from climb_measure import measure
    cut = {n: whole(n) for n in LOOSE if n not in ("arm_none", "menus")}
    wide, high = (lambda n: cut[n][0].width), (lambda n: cut[n][0].height)
    joints = dict(neck=NECK, shoulder=SHOULDER, farShoulder=FARSHOULDER, hip=NEARHIP, farHip=FARHIP, tail=TAILPIN)
    ready = {}
    for key, arm_, back_, (tip, mid) in (("llama", "arm", "back", (BALL, STICK)), ("llama_scarf", "arm_scarf", "back_scarf", (RING, GRIP))):
        here = {n: {"arm": arm_, "back": back_}.get(n, n) for n in ("body", "bare", "head", "arm", "leg", "farLeg", "back", "laugh")}
        # Both heads one under the other; beside them the arm, under it his body with and without the wool; beside that the rest.
        spot = {"head": (AIR, AIR), "laugh": (AIR, 2 * AIR + high("head"))}
        x = 2 * AIR + max(wide("head"), wide("laugh"))
        spot[arm_] = x, AIR
        spot["body"] = x, 2 * AIR + high(arm_)
        spot["bare"] = x, spot["body"][1] + high("body") + AIR
        x += max(wide("body"), wide("bare"), wide(arm_)) + AIR
        spot["leg"], spot["farLeg"] = (x, AIR), (x, 2 * AIR + high("leg"))
        spot[back_] = spot["body"][0] + wide("bare") + AIR, spot["bare"][1]
        W, H = (-(-(max(spot[m][i] + (wide, high)[i](m) for m in here.values()) + AIR) // 4) * 4 for i in (0, 1))
        assert max(W, H) <= 2048, f"hero_{key} is {W} x {H}: unity_art.py makes it twice as big"
        sheet = Image.new("RGBA", (W, H))
        e = {"w": W, "h": H, "tall": 1000}
        for n, m in here.items():
            im, o = cut[m]
            assert not sheet.crop((*spot[m], spot[m][0] + im.width, spot[m][1] + im.height)).getbbox(), f"{n} lies on another piece"
            sheet.paste(im, spot[m])
            on = lambda p: [round(float(p[0] - o[0] + spot[m][0])), round(float(p[1] - o[1] + spot[m][1]))]
            e[n] = {"rect": [*spot[m], *im.size], "pin": on(LOOSE[m][1])}
            if n in ("body", "bare"):
                e[n].update({j: on(p) for j, p in joints.items()})
            if n == "arm":
                e[n].update(tip=on(tip), middle=on(mid))
            if n in ("leg", "farLeg"):
                a = np.asarray(im.getchannel("A")) > 128
                low = int(np.nonzero(a.any(1))[0].max())
                xs = np.nonzero(a[low - 30:low + 1].any(0))[0]
                e[n]["sole"] = [int(round((xs.min() + xs.max()) / 2)) + spot[m][0], low + 1 + spot[m][1]]
        ready[key] = measure(e, sheet), bled(sheet, 6)
        print(f"hero_{key}: {W} x {H}, " + ", ".join(f"{n} {e[n]['rect'][2]} x {e[n]['rect'][3]}" for n in here))
    book = json.loads(BOOK.read_text(encoding="utf-8"))
    for key, (e, sheet) in ready.items():
        book[key] = e
        sheet.save(ART / f"hero_{key}@2x.webp", lossless=True, quality=80, method=6, exact=True)
    out = []
    for n, e in book.items():      # as climb_weapons.py writes it: a line for each piece
        first = ", ".join(f'"{k}": {e[k]}' for k in ("w", "h", "tall"))
        out.append(f'  "{n}": {{ {first},\n' + ",\n".join(f'    "{k}": {json.dumps(v)}' for k, v in e.items() if isinstance(v, dict)) + " }")
    BOOK.write_text("{\n" + ",\n".join(out) + "\n}\n", encoding="utf-8", newline="\r\n")


def weapons():
    """Each weapon by itself, 488 px high, its ink as wide as on the others (climb_weapons.py, alone)."""
    for name, draw in (("weapon_needle", lambda t: needle(t, lambda p: turned(np.asarray(p, float)[:, :2], 20, size=.725, to=(250, 480)), .725)), ("weapon_scarf", coil)):
        t = Sheet((0, 0, 720, 720), k=2)
        draw(t)
        im = t.done(wide=4.5, edge=4.5, side=11, shade=.2, lit=4)
        im = im.convert("RGBa").resize((720, 720), Image.LANCZOS).convert("RGBA")
        b = solid(im)
        print(name, b[2] - b[0], "x", b[3] - b[1])
        hyena.kept(name, hyena.put_in(im, -(-(b[2] - b[0] + 8) // 4) * 4, 488))


def menus():
    """His head alone, chewing, neck and ears shorter, with the dark line all round it: 420 px square (climb_kit.py face saves it)."""
    from climb_ink import rim
    head = rim(whole("menus")[0], 13)
    side = max(head.size)
    out = Image.new("RGBA", (side, side), (26, 19, 34, 0))
    out.paste(head, ((side - head.width) // 2, (side - head.height) // 2))
    return out.convert("RGBa").resize((420, 420), Image.LANCZOS).convert("RGBA")


def faces():
    """ui_face_llama, and ui_shape_llama: who is not here yet is his head as a dark shape."""
    import climb_kit
    climb_kit.face(["llama"])
    climb_kit.shapes(["llama"])


def posed(key="llama", chew=False, bare=False, lean=0, arm=0, head=0, leg=0, far=0, back=0, size=1.0, down=0, border=14):
    """Put together from his finished sheet as the game does it (RoadPose.cs), degrees clockwise: his body's turn `lean`, his head's on top of that, all others as they are.
    His hips stand at (900, 1160). `size`: how big the weapon is; `down`: px his hips sink. 2100 x 1800."""
    e = json.loads(BOOK.read_text(encoding="utf-8"))[key]
    sheet = Image.open(ART / f"hero_{key}@2x.webp").convert("RGBA")
    out, b, hips = Image.new("RGBA", (2100, 1800)), e["body"], np.array((900.0, 1160.0 + down))
    for n, joint, a, z in (("back", "tail", back, 1), ("farLeg", "farHip", far, 1), ("leg", "hip", leg, 1), ("bare" if bare else "body", None, lean, 1), ("laugh" if chew else "head", "neck", head + lean, 1), ("arm", "shoulder", arm, size)):
        p = e[n]
        x, y, w, h = p["rect"]
        at = hips + (turned(np.array([b[joint]], float) - b["pin"], lean)[0] if joint else 0)
        laid(out, sheet.crop((x, y, x + w, y + h)), (p["pin"][0] - x, p["pin"][1] - y), at, a, z)
    return hyena.rimmed_on(out, border) if border else out


# He as the game moves him.
WAYS = {"at rest": dict(), "he chews": dict(chew=True), "striding": dict(leg=28, far=-28, lean=4, head=-4, arm=3, back=6), "the other foot": dict(leg=-26, far=30, lean=4, head=-2, arm=-3, back=-8, chew=True), "drawing back": dict(arm=-86, lean=-8, head=6, leg=8, far=-12),
        "the blow": dict(arm=46, lean=14, head=-12, leg=20, far=-22, size=1.2, back=-10, chew=True), "leaning far": dict(lean=20, head=-20, arm=-10), "leaning back": dict(lean=-18, head=16, arm=12, chew=True),
        "shorn": dict(bare=True), "shorn, chews": dict(bare=True, chew=True), "shorn, strides": dict(bare=True, leg=30, far=-30, lean=5, arm=4, back=8), "shorn, the other": dict(bare=True, leg=-30, far=30, lean=5, arm=-4, chew=True, back=-12),
        "shorn, back": dict(bare=True, lean=-18, head=18, arm=20, chew=True), "shorn, the blow": dict(bare=True, lean=14, head=-14, arm=44, leg=20, far=-24, size=1.2),
        "the scarf": dict(key="llama_scarf"), "scarf, strides": dict(key="llama_scarf", leg=28, far=-28, lean=4, arm=4, chew=True, back=8), "scarf, back": dict(key="llama_scarf", arm=-80, lean=-8, head=6), "scarf, thrown": dict(key="llama_scarf", arm=40, lean=16, head=-12, leg=20, far=-20, chew=True),
        "scarf, shorn": dict(key="llama_scarf", bare=True, chew=True), "nods": dict(head=16, chew=True)}


def poses(to):
    """All of WAYS from his finished sheets, big enough to see a bad joint; and small, as high as in the fight."""
    n, w, h = 5, 490, 420
    rows = -(-len(WAYS) // n)
    W = Image.new("RGBA", (n * w, rows * h + 2 * 160), (37, 58, 56, 255))
    d = ImageDraw.Draw(W)
    for i, (word, how) in enumerate(WAYS.items()):
        im = posed(**how)
        W.alpha_composite(im.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA"), (i % n * w, i // n * h))
        d.text((i % n * w + 8, i // n * h + 4), word, fill=(255, 255, 255, 255))
        im = im.convert("RGBa").resize((252, 216), Image.LANCZOS).convert("RGBA")      # 120 px high
        W.alpha_composite(im.crop((20, 0, 250, 176)), (i % 10 * 240, rows * h + i // 10 * 160 - 14))
    W.convert("RGB").save(to / "poses.jpg", quality=94)


def look(to):
    """In his wool and shorn, big; as small as in the fight between four others, with either weapon and chewing, on the wood's dark ground and on a light one; and as black shapes."""
    a, b = hero(1.0), hero(1.0, chew=True, bare=True)
    kinds = [a, hero(1.0, chew=True), hero(1.0, chew=True, arm="scarf"), b]
    top = 1400
    W = Image.new("RGBA", (2500, top + 420), (38, 62, 66, 255))
    d = ImageDraw.Draw(W)
    d.rectangle([1250, 0, 2500, top], fill=(214, 206, 190, 255))
    for im, x in ((a, 20), (b, 1270)):
        im = rimmed(im, 14)
        W.alpha_composite(im, (x, top - 8 - im.height))
    W.paste(hyena.wood(1250, 420, 330, .62, 4, 1.4), (0, top))
    d.rectangle([1250, top, 2500, top + 420], fill=(214, 206, 190, 255))
    seven = [(hyena.hero(1.0), 1000), *(hyena.other(n) for n in ("stone", "ranger", "frost"))]
    for x0 in (0, 1250):
        x = x0 + 64
        for i in range(4):
            for im, tall in (seven[i], (kinds[i], 1000)):
                im = im.crop(im.getbbox())
                hyena.stand(W, im, x, top + 345, im.height * 120 / tall, wide=120 / 200 * 2.8)
                x += 146
    for x, y, h, step in ((1010, 160, 60, 100), (1130, 180, 120, 180)):
        for i, im in enumerate((seven[0][0], a, b, kinds[2])):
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
    row = ("ranger", "llama", "frost", "llama", "mosquito", "stone", "ranger", "frost", "llama")
    for x, k in ((20, 1), (1010, .5)):
        for i, n in enumerate(row):
            put(x + i * PITCH * k, 16, k, n)
    on.paste(on.crop((1000, 10, 1500, 86)).convert("L").convert("RGBA"), (1000, 86))
    names = ("llama", "ranger", "frost", "mosquito", "stone", "hyena", "hare", "ram", "thorn", "fire")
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
