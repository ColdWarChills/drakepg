#!/usr/bin/env python3
"""What lies and flies round the Hare, the eighth hero (2026-12-26): the great stamp he rides down on, the seal it leaves, the old bell that runs off on the legs of
those it has caught, the paper plane that one of them is folded into. Drawn by hand here on the table of climb_cut.py, in the hand of all the others: flat colours,
light and shade as planes with hard edges, a dark line round everything, thick outside and thin inside. The Hare himself, his weapons in his hand and his blocks:
climb_hare.py.

  python scripts/climb_hare_things.py game                  all of it into src/assets/art, a few seconds. Then python scripts/unity_art.py
  python scripts/climb_hare_things.py game road_bell        only these
  python scripts/climb_hare_things.py <folder> [name ...]   only to look: every piece big, and `together.png`, put together and as big as in a fight

The road is seen from the side and a little from above: whatever is round shows its upper face as a flat oval, and its lower edge bulges towards us. Light from the
upper right. One design px is one px of the picture. The game puts the handle's foot on the middle of the base, hangs the legs behind the bell's lower edge, tints legs
and plane in the colour of the monster they belong to, and lays the seal flat.
"""
import math
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import curve, oval, strip, turned  # noqa: E402
from climb_hyena import HOLE, Sheet, kept, rimmed  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
JADE, LIT, DEEP = "22d6a0", "8df0cf", "12806a"                       # his colour, the light on it, its shade
CREAM = "f3e2bd"
WOOD, GRAIN, BARK = "74452b", "4a2819", "a86a40"                     # the turned handle, and the lighter wood under the paint
DIM, DARKER = (.66, .64, .78), (.78, .74, .86)                       # a side in the shade, and its far end


class Board(Sheet):
    """The table with lines laid by hand: whatever lies on something else has a line of ink round it, `line` px wide; the thick one round everything comes last (`finished`)."""

    def swollen(self, shape, wide):
        """The shape and `wide` px more all round, its corners round."""
        polys = [np.asarray(p, float)[:, :2] * self.k for p in (shape if isinstance(shape, list) else [shape])]
        r = wide * self.k
        lo = np.maximum(np.floor(np.min([p.min(0) for p in polys], 0) - r - 3).astype(int), 0)
        hi = np.minimum(np.ceil(np.max([p.max(0) for p in polys], 0) + r + 3).astype(int), (self.W, self.H))
        ss = 6 if np.prod(hi - lo) < 5e5 else 4
        im = Image.new("L", tuple((hi - lo) * ss), 0)
        d = ImageDraw.Draw(im)
        for p in polys:
            q = [tuple(v) for v in (p - lo) * ss]
            d.polygon(q, fill=255)
            d.line(q + q[:1], fill=255, width=round(2 * r * ss))
            for x, y in q:
                d.ellipse([x - r * ss, y - r * ss, x + r * ss, y + r * ss], fill=255)
        return np.asarray(im.reduce(ss), np.float32) / 255, lo[0], lo[1]

    def piece(self, shape, colour, line=8, inside=None):
        """One sheet with its line, which only shows on what lies there already."""
        if line:
            m, x, y = self.swollen(shape, line)
            m = m * self.a[y:y + m.shape[0], x:x + m.shape[1]]
            if inside is not None:
                m = m * inside[y:y + m.shape[0], x:x + m.shape[1]]
            self.lay(None, HOLE, ready=(m, x, y))
        self.lay(shape, colour, inside=inside)

    def hole(self, shape):
        """Cut out of all that lies there."""
        self.a *= 1 - self.cover(shape)

    def shades(self, keep, *planes):
        """Hard planes on what `keep` covers: (shape, how), as `plane` has it."""
        for shape, how in planes:
            self.plane(shape, how, inside=keep)


class Round:
    """Something turned on a lathe. `profile`: (height, half width) from its top down; how flat a circle looks goes from `flat[0]` at its top to `flat[1]` at its foot.
    A spot on it is its height and its degrees round: 0 the right end, 90 towards us, 180 the left end."""

    def __init__(self, x, profile, flat=(.10, .12), soft=True, dents=()):
        self.x, self.flat, self.dents = x, flat, dents                                       # a dent: its height, its degrees, how high, how many degrees, how deep
        self.y, self.r = curve(profile, 8, closed=False).T if soft and len(profile) > 2 else np.array(profile, float).T

    def at(self, y, g, out=0):
        r = np.interp(y, self.y, self.r) + out
        f = np.interp(y, (self.y[0], self.y[-1]), self.flat)
        for dy, dg, high, wide, deep in self.dents:
            r = r - deep * np.exp(-((np.asarray(y) - dy) / high) ** 4 - ((np.asarray(g) - dg) / wide) ** 4)
        g = np.radians(g)
        return np.stack(np.broadcast_arrays(self.x + r * np.cos(g), y + f * r * np.sin(g)), -1)

    def face(self, y, out=0, n=96):
        """The whole circle at this height."""
        return self.at(y, np.linspace(0, 360, n, endpoint=False), out)

    def skin(self, y0=None, y1=None, g0=0, g1=180, out=0):
        """What one sees of it between two heights and two seams."""
        y0, y1 = self.y[0] if y0 is None else y0, self.y[-1] if y1 is None else y1
        h, g = np.linspace(y0, y1, max(6, int(abs(y1 - y0) / 4))), np.linspace(g0, g1, 60)
        return np.concatenate([self.at(h, g0, out), self.at(y1, g, out), self.at(h[::-1], g1, out), self.at(y0, g[::-1], out)])

    def lay(self, t, colour, light=.34, at=(36, 62), dark=128, far=157, line=8):
        """It in one colour, its light and its shade: hard planes that run down its side."""
        t.piece(self.skin(), colour, line)
        keep, high = t.cover(self.skin()), (self.y[0] - 9, self.y[-1] + 9)
        t.shades(keep, (self.skin(*high, dark, 180, 3), DIM), (self.skin(*high, far, 180, 3), DARKER))
        if light:
            t.plane(self.skin(*high, *at), light, inside=keep)
        return keep

    def line(self, t, y, wide=8, g=(0, 180), colour=HOLE, thin=1):
        """A line of ink round it at this height."""
        t.lay(strip([tuple(p) for p in self.at(y, np.linspace(*g, 25))], [wide * thin, wide, wide, wide * thin], 6), colour, keep=True, inside=(t.a > .5).astype(np.float32))


def finished(t, edge):
    """The table as a picture of 1 px a design px: light and shade on it, a line `edge` px wide outside all round it."""
    im = t.picture()
    q = np.asarray(im, np.float32) / 255
    rgb = q[..., :3] * t.mul
    rgb = rgb + (1 - rgb) * (t.add * np.clip((q[..., :3].max(-1) - .25) / .2, 0, 1))[..., None]
    im = Image.fromarray((np.dstack([np.clip(rgb, 0, 1), q[..., 3]]) * 255 + .5).astype(np.uint8), "RGBA")
    if edge:
        b, wide = im.getbbox(), edge * t.k
        r = rimmed(im, wide)
        p = int(wide + 6)
        im = Image.new("RGBA", im.size)
        x, y = b[0] - p, b[1] - p
        im.alpha_composite(r, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
    return im.convert("RGBa").resize((round(t.W / t.k), round(t.H / t.k)), Image.LANCZOS).convert("RGBA")


def drip(x, y, long, wide):
    """A drop that hangs from an edge at (x, y): the ink runs together, a neck, a heavy round end. As two shapes."""
    w = wide / 2
    neck = [(x - w * 2.4, y - 12), (x - w * 1.3, y + 2), (x - w * .74, y + long * .36), (x - w * .8, y + long - w), (x + w * .8, y + long - w), (x + w * .74, y + long * .36), (x + w * 1.3, y + 2), (x + w * 2.4, y - 12)]
    return [np.concatenate([curve(neck[:4], 8, False), curve(neck[4:], 8, False)]), oval(x, y + long - w, w, w * 1.04)]


def on(o, pts, n=10, closed=True):
    """A line drawn on a turned thing: its points as (degrees round, height), one with a 1 behind it is a corner."""
    return np.array([o.at(y, g) for g, y in curve(pts, n, closed)])


def belt(o, y0, y1, out):
    """A ring round it that stands out by so many px."""
    flat = [np.interp(y, (o.y[0], o.y[-1]), o.flat) for y in (y0, y1)]
    return Round(o.x, [(y, np.interp(y, o.y, o.r) + out) for y in np.linspace(y0, y1, 6)], flat, False)


def stroke(t, pts, wide, colour=HOLE, inside=None, tip=.12):
    """A line that is thin at both its ends."""
    t.lay(strip([tuple(p) for p in pts], [wide * tip, wide, wide * .9, wide * tip], 10), colour, inside=inside)


# --- the great stamp: 800 x 330, and its handle by itself, 200 x 380 ----------------------------------------------------------

BLOCK = Round(400, [(46, 306), (92, 314), (140, 330), (190, 356)], (.106, .118))
RUBBER = Round(400, [(186, 374), (238, 381)], (.117, .122))


def stamp_base(t):
    """A block of wood under old jade paint, a cream band round it, and the rubber below stands in fresh ink."""
    RUBBER.lay(t, DEEP, .16)
    drops = [d for g, long, wide in ((131, 42, 28), (117, 25, 23), (47, 34, 26)) for d in drip(*RUBBER.at(238, g), long, wide)]
    g = np.linspace(0, 180, 91)
    up = RUBBER.at(213, g) + np.stack([0 * g, 8 * np.sin(np.radians(g * 7 + 30)) + 5 * np.sin(np.radians(g * 13 + 200))], 1)
    wet = [np.concatenate([up, RUBBER.at(238, g[::-1])]), *drops]
    t.lay(wet, LIT)
    t.plane(RUBBER.skin(186, 290, 128, 180, 3), (.74, .78, .88), inside=t.cover(wet))
    ledge = RUBBER.face(186)
    t.piece(ledge, "1c9c80")
    t.plane(np.array([(0, 0), (150, 0), (150, 330), (0, 330)]), DIM, inside=t.cover(ledge))
    keep = BLOCK.lay(t, JADE)
    # where the paint came off
    for pts in ([(119, 200), (118, 178), (113, 170, 1), (109, 178), (104, 168, 1), (99, 180), (95, 200)], [(64, 200), (62, 182, 1), (57, 184), (54, 174, 1), (50, 200)]):
        t.piece(on(BLOCK, pts), BARK, 6, inside=keep)
    belt(BLOCK, 88, 120, 8).lay(t, CREAM, .5)
    t.piece(BLOCK.face(46), LIT)
    # its upper face is the end of a trunk, with its rings
    face = BLOCK.face(47, -13)
    t.lay(face, BARK)
    keep = t.cover(face)
    for k, first, last in ((.80, 20, 330), (.55, 200, 500), (.30, 80, 370)):
        ring = [(400 + 22 * (1 - k) + k * 293 * math.cos(math.radians(g)), 47 + k * 31 * math.sin(math.radians(g))) for g in np.linspace(first, last, 24)]
        t.lay(strip(ring, [2, 8, 8, 8, 2], 5), WOOD, inside=keep)


NECK = Round(100, [(96, 44), (114, 46)], (.10, .10))
HANDLE = Round(100, [(108, 30), (124, 33), (152, 42), (198, 50), (248, 45), (292, 36), (318, 34)], (.10, .11))
FERRULE = Round(100, [(316, 47), (336, 49)], (.11, .11))
HEEL = Round(100, [(334, 56), (346, 68), (358, 79)], (.11, .115))


def stamp_grip(t):
    HEEL.lay(t, WOOD, .22)
    keep = HANDLE.lay(t, WOOD, .22)
    for pts, w in (([(90, 150), (84, 196), (90, 250)], 7), ([(106, 176), (102, 214), (108, 284)], 6)):
        stroke(t, pts, w, GRAIN, keep)
    FERRULE.lay(t, CREAM, .5)
    NECK.lay(t, WOOD, .22)
    knob = oval(100, 62, 80, 50)
    t.piece(knob, WOOD)
    keep = t.cover(knob)
    away = lambda o: np.concatenate([o, o[:1], oval(100, 62, 140, 120), oval(100, 62, 140, 120)[:1]])
    t.plane(away(oval(116, 47, 84, 52)), DIM, inside=keep * (1 - t.cover(oval(116, 47, 84, 52))))
    t.plane(oval(100, 62, 140, 120), .22, inside=keep * (1 - t.cover(oval(84, 76, 84, 55))) * t.cover(oval(116, 47, 84, 52)))
    stroke(t, [(44, 66), (76, 80), (114, 82)], 7, GRAIN, keep)


# --- his seal on the ground, 560 x 560, seen from straight above ----------------------------------------------------------------

def both(p):
    """The shape, and the same in the mirror: the seal is as wide to the left as to the right."""
    p = np.asarray(p, float)[:, :2]
    return [p, np.array([560, 0]) + p * (-1, 1)]


def stamp_print(t):
    """A full round of ink, his head left out of it. Everything a little too high: the game lays it flat."""
    a = np.linspace(0, 2 * math.pi, 240, endpoint=False)
    r = 262 + 5 * np.sin(3 * a + 1) + 4 * np.sin(7 * a + 2) + 3 * np.sin(13 * a)
    for g, deep, w in ((.62, 13, .08), (2.4, 16, .06), (3.9, 12, .10), (5.3, 15, .07)):      # bites out of its edge
        r -= deep * np.clip(1 - np.abs((a - g + math.pi) % (2 * math.pi) - math.pi) / w, 0, 1) ** .5
    disc = np.stack([280 + r * np.cos(a), 280 + r * np.sin(a)], 1)
    ear = [(268, 306), (266, 210), (244, 118), (208, 48), (172, 52), (158, 108), (168, 206), (198, 318)]
    torn = [(268, 306), (266, 210), (252, 148, 1), (212, 154, 1), (234, 98, 1), (208, 48), (172, 52), (158, 108), (168, 206), (198, 318)]
    side = curve([(280, 282), (222, 288), (178, 320), (156, 370), (116, 398, 1), (152, 408, 1), (128, 444, 1), (178, 446), (222, 474), (280, 484)], 12, closed=False)
    clear = t.cover([side, both(side)[1], curve(torn, 12), both(curve(ear, 12))[1]])
    gaps = [curve(g, 8) for g in ([(62, 226), (82, 180), (96, 194), (84, 242), (68, 270)], [(98, 262), (113, 236), (117, 256), (106, 284)], [(440, 420), (482, 376), (490, 392), (456, 440)], [(410, 462), (428, 446), (430, 462), (414, 478)],
                                [(424, 104), (452, 130), (446, 146), (418, 120)])]
    ink_ = [*both(curve([(216, 268), (198, 196), (190, 98), (204, 96), (230, 166), (244, 262)], 10)), *both(oval(222, 362, 36, 42)), curve([(250, 408), (280, 401), (310, 408), (298, 426), (280, 436), (262, 426)], 10)]
    mouth = [strip([(184, 424), (226, 452), (280, 459), (334, 452), (376, 424)], [5, 14, 15, 14, 5]), np.array([(236, 455), (324, 455), (322, 524), (288, 529), (284, 534), (240, 532)])]
    again = [*both(oval(227, 367, 14, 17)), np.array([(248, 462), (274, 462), (274, 523), (252, 520)]), np.array([(286, 462), (313, 462), (311, 512), (289, 516)])]
    on_ = t.cover(disc)
    m = on_ * (1 - clear) * (1 - t.cover(gaps))
    m = np.maximum(m, t.cover([*ink_, *mouth]) * on_)
    m *= 1 - t.cover(again)
    t.lay(None, DEEP, ready=(m, 0, 0))                                                           # where it stands thick, along its lower left
    t.lay(disc + (13, -15), JADE, inside=m, keep=True)


# --- the old bell, 640 x 700, and one of the legs that run off with it, 90 x 150 --------------------------------------------------

GREEN, PALE, SEA = "4fa588", "7cc9a8", "2f8f78"                      # bronze green with age, where it is thick, where it is wet
BRONZE, BRASS = "6b6238", "a8934a"                                   # its belts, and its lip, rubbed bright
BELL = Round(320, [(144, 78), (154, 116), (176, 148), (210, 166), (266, 178), (336, 188), (406, 202), (466, 226), (514, 256), (552, 284), (582, 300)], (.11, .158), dents=((364, 0, 46, 34, 21),))
LIP = Round(320, [(576, 303), (616, 306)], (.157, .162))
CAP = Round(320, [(126, 62), (150, 70)], (.11, .11))


def bell(t):
    # the loop he holds it by
    loop = [(264, 146), (256, 92), (282, 46), (320, 32), (358, 46), (384, 92), (376, 146)]
    band = strip(loop, [36] * 7, 10)
    t.lay(band, BRONZE)
    keep = t.cover(band)
    t.shades(keep, (np.array([(0, 0), (292, 0), (292, 200), (0, 200)]), DIM), (strip([(334, 30), (366, 42), (392, 90), (386, 140)], [14] * 4, 10), .34))
    LIP.lay(t, BRASS, .42)
    keep = t.cover(LIP.skin())
    for pts in ([(38, 570), (44, 598), (50, 606, 1), (56, 592), (61, 600, 1), (66, 570)], [(116, 560), (112, 596), (106, 588, 1), (100, 604), (94, 570)], [(148, 560), (150, 600), (160, 610), (166, 560)]):
        t.lay(on(LIP, pts), GREEN, inside=keep, keep=True)
    keep = BELL.lay(t, GREEN, .26, at=(38, 56))
    # what the rain has done to it: pale runs from its shoulder and its belt down
    for pts in ([(118, 236), (117, 300), (114, 336), (111, 316, 1), (108, 380), (104, 404), (101, 372), (99, 290, 1), (96, 322), (93, 296), (92, 236)], [(82, 236), (81, 268), (78, 290), (75, 262), (74, 236)],
                [(140, 468), (139, 500), (135, 530), (131, 508, 1), (127, 548), (122, 512), (120, 468)], [(84, 468), (83, 520), (79, 552), (75, 526, 1), (72, 540), (69, 506), (68, 468)]):
        t.lay(on(BELL, pts), PALE, inside=keep, keep=True)
    for pts in ([(96, 372), (90, 356), (84, 366), (78, 352, 1), (72, 388), (78, 404, 1), (86, 398), (93, 414)], [(112, 440), (104, 424), (94, 434), (90, 420, 1), (84, 446), (100, 450)]):
        t.lay(on(BELL, pts), SEA, inside=keep, keep=True)
    # the dent: something hit it hard there once. Dark where it goes in, light where it comes out again
    side = lambda y0, y1: [tuple(BELL.at(y, 0, 9)) for y in (y0, y1)]
    t.lay(np.array([*side(372, 312), *on(BELL, [(12, 314), (32, 334), (40, 362), (28, 370), (12, 376)], 6, False)]), SEA, inside=keep, keep=True)
    t.lay(np.array([*side(424, 372), *on(BELL, [(12, 376), (28, 370), (40, 362), (36, 392), (22, 412), (10, 422)], 6, False)]), PALE, inside=keep, keep=True)
    stroke(t, [side(306, 306)[0], *on(BELL, [(10, 312), (30, 330), (41, 366)], 8, False)[::6]], 10, inside=keep)
    # the crack that runs up from its lip, where a piece is missing
    lip = keep + t.cover(LIP.skin())
    crack = [tuple(BELL.at(y, g)) for g, y in ((113, 590), (109, 560), (115, 536), (108, 512), (112, 490))]
    t.lay(strip(crack, [20, 17, 13, 10, 3], 6), HOLE, inside=np.minimum(lip, 1), keep=True)
    t.lay(strip([tuple(BELL.at(y, g)) for g, y in ((115, 537), (122, 526), (124, 514))], [9, 8, 3], 6), HOLE, inside=keep, keep=True)
    for y0, y1 in ((214, 248), (444, 480)):
        o = belt(BELL, y0, y1, 8)
        o.lay(t, BRONZE, .34)
    CAP.lay(t, BRONZE, .34)
    t.lay(on(LIP, [(117, 568), (116, 600), (119, 622), (107, 622), (109, 598), (110, 568)]), HOLE, inside=t.cover(LIP.skin()), keep=True)
    t.hole([np.array([LIP.at(612, 121) + (0, 14), LIP.at(604, 119), LIP.at(588, 113), LIP.at(600, 108), LIP.at(612, 105) + (0, 14)])])


def bell_leg(t):
    """Bent, on the run to the right; its upper end is under the bell."""
    skin, shade = "ece6dc", (.76, .74, .82)
    leg = strip([(31, -40), (36, 8), (56, 56), (48, 92), (37, 124)], [46, 46, 42, 34, 30], 14)
    foot = curve([(14, 116), (30, 104), (52, 110), (72, 120), (79, 131), (75, 139, 1), (14, 139, 1), (11, 128)], 10)
    t.lay([leg, foot], skin)
    keep = t.cover([leg, foot])
    t.plane([strip([(11, -40), (15, 14), (35, 60), (29, 92), (12, 128)], [24, 24, 22, 20, 24], 14), np.array([(0, 129), (90, 129), (90, 150), (0, 150)])], shade, inside=keep)
    for x in (51, 65):
        t.lay(strip([(x, 121), (x + 1, 145)], [4, 9], 6), HOLE, inside=keep, keep=True)


# --- the paper plane, 320 x 190, and its eyes ----------------------------------------------------------------------------------

NOSE, TAIL, NEAR, FAR, KEEL = np.array((307, 93)), np.array((84, 77)), np.array((16, 164)), np.array((50, 17)), np.array((122, 178))     # it lies level: its nose is its way


def plane(t):
    """A sheet folded into a dart: two wings, the fold between them, the keel under it."""
    t.lay(np.array([NOSE, KEEL, KEEL + (-30, -62)]), "9c9490")
    far = np.array([NOSE, TAIL, FAR])
    t.piece(far, "cfc8c0")
    near = np.array([NOSE, TAIL, NEAR])
    t.piece(near, "f4efe6")
    t.plane(np.array([NOSE, TAIL, TAIL * .72 + NEAR * .28]), (.84, .82, .86), inside=t.cover(near))


def plane_eyes(t):
    """The monster's own two eyes, narrow and angry: the lids fall towards the nose, the pupils hang on them."""
    for x, y, w, h, a in ((221, 68, 46, 34, 20), (191, 105, 70, 46, 16)):
        T = lambda p: turned(np.asarray(p, float), a, to=(x, y))
        t.piece(T(curve([(-w / 2, -h * .30, 1), (w / 2, -h * .30, 1), (w * .42, h * .28), (0, h * .62), (-w * .42, h * .28)], 10)), "ffe28a", 0)
        t.lay(T(oval(w * .16, -h * .02, h * .21, h * .26)), HOLE)
        t.lay(T(strip([(-w * .56, -h * .34), (0, -h * .36), (w * .58, -h * .28)], [5, 10, 10], 8)), HOLE)


PIECES = {"road_stamp_base": (stamp_base, (800, 330), 10), "road_stamp_grip": (stamp_grip, (200, 380), 10), "road_stamp_print": (stamp_print, (560, 560), 0), "road_bell": (bell, (640, 700), 10),
          "road_bell_leg": (bell_leg, (90, 150), 9), "road_plane": (plane, (320, 190), 10), "road_plane_eyes": (plane_eyes, (320, 190), 6)}


@lru_cache(None)
def picture(name, k=2):
    draw, size, edge = PIECES[name]
    t = Board(*size, k=k)
    draw(t)
    return finished(t, edge)


def sized(name, wide, flat=1.0, tint=None, over=None):
    im = picture(name).copy()
    if tint:
        q = np.asarray(im, np.float32).copy()
        q[..., :3] *= [int(tint[i:i + 2], 16) / 255 for i in (0, 2, 4)]
        im = Image.fromarray(q.astype(np.uint8), "RGBA")
    if over:
        im.alpha_composite(picture(over))
    return im.convert("RGBa").resize((round(wide), round(wide * im.height / im.width * flat)), Image.LANCZOS).convert("RGBA")


def together():
    """All of it as the game puts it together, one px of the fight to a px."""
    on_ = Image.new("RGBA", (1240, 470), (126, 98, 74, 255))
    ImageDraw.Draw(on_).rectangle([0, 0, 1240, 250], fill=(66, 96, 94, 255))
    put = lambda im, x, y: on_.alpha_composite(im, (round(x), round(y)))
    x = 30
    for wide in (150, 260, 420):
        k = wide / 800
        top = 440 - 300 * k
        put(sized("road_stamp_base", wide), x, top)
        put(sized("road_stamp_grip", 200 * k), x + 300 * k, top + (46 - 358) * k)
        x += wide + 14
    k, rnd = 200 / 640, np.random.default_rng(4)
    for i in range(12):
        g = math.radians(180 * (i + .5) / 12)
        leg = sized("road_bell_leg", 90 * k, tint=("9dc24e", "9a72e8", "b98a5c")[rnd.integers(0, 3)]).rotate(rnd.uniform(-30, 30), Image.BICUBIC, center=(31 * k, 4))
        put(leg, 1010 + (320 + 280 * math.cos(g) - 45) * k, 200 + (586 + 40 * math.sin(g)) * k)
    put(sized("road_bell", 200), 1010, 200)
    put(sized("road_stamp_print", 260, .40), 300, 60)
    for i, tint in enumerate(("9dc24e", "9a72e8", "b98a5c")):
        put(sized("road_plane", 60, tint=tint, over="road_plane_eyes"), 620 + 90 * i, 60 + 26 * i)
    return on_


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 2:
        return print(__doc__)
    want = [n for n in sys.argv[2:] if n in PIECES] or list(PIECES)
    if sys.argv[1:2] == ["game"]:
        for n in want:
            kept(n, picture(n))
        return
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    for n in want:
        im = picture(n)
        under = Image.new("RGBA", (im.width + 40, im.height + 40), (116, 104, 92, 255))
        under.alpha_composite(im, (20, 20))
        under.convert("RGB").save(to / f"{n}.png")
    if want == list(PIECES):
        together().convert("RGB").save(to / "together.png")


if __name__ == "__main__":
    main()
