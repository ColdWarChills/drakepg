#!/usr/bin/env python3
"""An idea, not in the game (2026-12-26, his "Maybe some mask character could something like chaos incarnate sowing madness in the field"): the
Hyena, a seventh hero, who pastes his own laughing face on a monster, and the others take that one for the hero and jump on him. Drawn by hand here
on the table of climb_cut.py, with the ink of the six heroes (climb_flat.py, inky). Nothing here writes into src/assets or unity.

  python scripts/climb_hyena.py <folder>               hyena.png, line.png, trick.png, face.png, half a minute
  python scripts/climb_hyena.py <folder> hyena face    only these
  python scripts/climb_hyena.py <folder> look          the hero big and as small as in the fight, on a dark and a light ground, beside two others

He faces right, the brush is in his own right hand: the arm nearer to us. One design px is one px of a hero 1000 px high.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, curve, ink, oval, strip, turned  # noqa: E402
from climb_flat import inky  # noqa: E402
from climb_foes import grown, tufts  # noqa: E402
from climb_papercut import near  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
BOOK = HERE.parent / "unity" / "Assets" / "Resources" / "Data" / "heroes.json"
FONT = HERE.parent / "unity" / "Assets" / "Resources" / "Fonts"
INK = (26, 19, 34)
HOLE = "1c1724"                                     # the same dark in everybody's eyes
PINK, ROSE, DEEP = "ef3d8f", "ff86b8", "a81c63"     # his colour, the light on it, his spots
PLUM, VIOLET, NIGHT = "6f4884", "43285a", "2c1a40"  # coat, mane, muzzle and paws
CREAM, SAND = "fbe3c0", "d8ab84"
GOLD, WOOD, IRON = "e9ab34", "8a5230", "9d98a8"
PAW, EDGE = "3a2352", "8f1a57"                      # his hands and feet; the thick edge of his mask
SHEET, SHEET2, PASTE = "f6e6c4", "e3cba0", "e6f0ec"  # his papers, those under the first one, and the paste
DIM = (.74, .66, .80)                                # a plane in the shade: what is left of the colour
SHOULDER = (386, 634)


class Sheet(Table):
    """Flat sheets, and on them planes of light and shade with hard edges, which get no line of ink (`plane`)."""
    def __init__(self, w=1200, h=1200, k=1.5):
        super().__init__(w, h, k)
        self.mul = np.ones((self.H, self.W, 3), np.float32)
        self.add = np.zeros((self.H, self.W), np.float32)
        self.way = None     # (size, about x, y, then moved by x, y): a piece drawn at another size, its ink as wide as everywhere

    def mask(self, shape, pad=12):
        if self.way:
            z, x, y, dx, dy = self.way
            shape = [(np.asarray(p, float)[:, :2] - (x, y)) * z + (x + dx, y + dy) for p in (shape if isinstance(shape, list) else [shape])]
        return super().mask(shape, pad)

    def lay(self, shape, colour, inside=None, keep=False, ready=None):
        got = super().lay(shape, colour, shade=0, lip=0, under=0, inside=inside, ready=ready)
        if got and got[0] is not None and not keep:
            m, x, y = got
            s = np.s_[y:y + m.shape[0], x:x + m.shape[1]]
            self.mul[s] = self.mul[s] * (1 - m[..., None]) + m[..., None]
            self.add[s] *= 1 - m
        return got

    def cover(self, shape):
        m, x, y = self.mask(shape)
        out = np.zeros((self.H, self.W), np.float32)
        out[y:y + m.shape[0], x:x + m.shape[1]] = m
        return out

    def plane(self, shape, how=DIM, inside=None):
        m = self.cover(shape) * (1 if inside is None else inside)
        if isinstance(how, float):
            self.add = np.maximum(self.add, m * how)
        else:
            self.mul *= 1 - m[..., None] * (1 - np.array(how, np.float32))

    def line(self, pts, widths, colour=HOLE, inside=None):
        self.lay(strip(pts, widths, 16), colour, inside=inside, keep=True)

    def done(self, wide=6, edge=5.5, side=17, shade=.27, lit=8, least=26, pin=None):
        """The sheet with its ink, as wide as on the six. `pin`: a joint, how far round it no line runs, and where the limb goes (climb_flat.inky)."""
        k = self.k
        im = self.picture()
        b = im.getbbox()
        p = 8
        b = (max(0, b[0] - p), max(0, b[1] - p), min(self.W, b[2] + p), min(self.H, b[3] + p))
        s = np.s_[b[1]:b[3], b[0]:b[2]]
        q = np.asarray(inky(im.crop(b), wide * k, edge * k, side * k, shade=shade, lit=lit * k, least=least,
                              pin=pin and [(v - o) * k if o is not None else v * k for v, o in zip(pin, (b[0] / k, b[1] / k, None, b[0] / k, b[1] / k))]), np.float32) / 255
        rgb = q[..., :3] * self.mul[s]
        add = (self.add[s] * np.clip((q[..., :3].max(-1) - .25) / .2, 0, 1))[..., None]
        rgb = rgb + (1 - rgb) * add
        out = Image.new("RGBA", im.size)
        out.paste(Image.fromarray((np.dstack([np.clip(rgb, 0, 1), q[..., 3]]) * 255 + .5).astype(np.uint8), "RGBA"), b[:2])
        return out


def C(*pts, n=12):
    return curve(pts, n)


def teeth(t, top, low, n, inside, colour=CREAM, gaps=(), gold=None, jag=.12, seed=3, sharp=()):
    """A row of teeth between two lines: each its own sheet, not two the same. `sharp`: which are fangs."""
    rnd = np.random.default_rng(seed)
    a, b = curve(top, 24, closed=False), curve(low, 24, closed=False)
    at = lambda q, u: q[int(np.clip(u, 0, 1) * (len(q) - 1))]
    cut = np.linspace(0, 1, n + 1)
    cut[1:-1] += rnd.uniform(-.20, .20, n - 1) / n
    for i in range(n):
        if i in gaps:
            continue
        u0, u1 = cut[i], cut[i + 1]
        g = (u1 - u0) * .05
        p, q, r, s = at(a, u0 + g), at(a, u1 - g), at(b, u1 - g), at(b, u0 + g)
        r, s = r + (q - r) * rnd.uniform(0, .2), s + (p - s) * rnd.uniform(0, .2)
        m = (r + s) / 2 + ((r + s) / 2 - (p + q) / 2) * jag
        if i in sharp:
            tip = m + (m - (p + q) / 2) * .22
            t.lay(C((*p, 1), (*q, 1), tuple(tip + (q - tip) * .30), (*tip, 1), tuple(tip + (p - tip) * .30), n=8), colour, inside=inside)
        else:
            t.lay(C((*p, 1), (*q, 1), tuple(r + (q - r) * .12), (*r, 1), tuple(m), (*s, 1), tuple(s + (p - s) * .12), n=8), GOLD if i == gold else colour, inside=inside)


# --- his pieces, all in one frame: his soles at y = 1000 ---------------------------------------------------------------

def tail(t):
    t.lay(C((340, 812), (262, 806), (196, 816), (170, 786), (134, 800), (156, 862), (250, 878), (340, 862)), PINK)
    t.lay(np.concatenate([curve(tufts([(214, 884), (120, 880), (64, 812), (88, 736), (158, 722)], 5, 40, .5, (.7, 1.1)), 5, closed=False),
                          curve([(158, 722), (180, 770), (216, 814), (214, 884)], 6, closed=False)]), VIOLET)


def leg(t, x, far=False):
    t.lay(C((x - 46, 800, 1), (x + 46, 800, 1), (x + 43, 880), (x + 38, 940), (x + 40, 980, 1), (x - 42, 980, 1), (x - 40, 930), (x - 48, 870)), PINK)
    # a paw, dark, with three toes
    t.lay(C((x - 48, 926, 1), (x + 38, 922, 1), (x + 76, 946), (x + 92, 976), (x + 86, 1000, 1), (x - 50, 1000, 1)), PAW)
    for dx in (42, 66):
        t.line([(x + dx, 972), (x + dx + 3, 1000)], [5, 7])
    if far:
        t.plane([np.array([(x - 80, 780), (x + 120, 780), (x + 120, 1010), (x - 80, 1010)])], (.76, .70, .82))


def body(t):
    """A plain coat, its hem in five big points, and a belt: no more than the others wear. No buckle: the one gold thing is his tooth."""
    coat = np.concatenate([curve([(322, 548), (440, 530), (566, 548), (598, 600), (596, 680), (610, 760), (646, 846)], 10, closed=False),
                           np.array([(596, 826), (560, 892), (506, 834), (452, 900), (398, 836), (334, 890), (296, 824), (232, 856)]),
                           curve([(232, 856), (272, 760), (290, 680), (282, 600), (322, 548)], 10, closed=False)])
    t.lay(coat, PLUM)
    keep = t.cover(coat)
    t.plane(C((210, 520), (350, 520), (344, 640), (350, 740), (318, 920), (190, 920)), inside=keep)
    t.plane(np.array([(452, 900), (470, 770), (560, 770), (646, 846), (596, 826), (560, 892), (506, 834)]), .07, inside=keep)
    t.lay(strip([(236, 726), (340, 742), (460, 748), (640, 730)], [48] * 4), HOLE, inside=t.a.copy())


def arm_far(t):
    s = [strip([(560, 596), (660, 650), (764, 738)], [84, 84, 80]), oval(764, 738, 40, 40), strip([(764, 738), (792, 800), (788, 880)], [80, 74, 64])]
    t.lay(s, PINK)
    t.plane(s, (.76, .70, .82))


def papers(t):
    """A stack of his own faces, pale sheets under his left arm: only the top one is seen."""
    for dx, dy, a in ((44, 8, 19), (34, -2, 1), (20, 10, 12), (0, 0, 6)):
        p = turned(np.array([(-90, -112), (88, -110), (90, 4), (86, 110), (-30, 107), (-92, 112), (-88, 10)]), a, to=(662 + dx, 806 + dy))
        t.lay(grownpoly(p, 4), HOLE)
        t.lay(p, SHEET if (dx, dy) == (0, 0) or dx == 34 else SHEET2)
    visage(t, lambda p: turned(np.array(p, float) * .34, 6, to=(654, 806)), small=True)


def hand_far(t):
    """His left hand carries them from below: the fingers lie over the edge."""
    x, y = 778, 896
    t.lay(C((x - 62, y - 18), (x - 54, y - 38), (x - 38, y - 34, 1), (x - 30, y - 54), (x - 12, y - 50, 1), (x - 2, y - 66), (x + 18, y - 58), (x + 34, y - 24), (x + 30, y + 14), (x + 2, y + 32), (x - 30, y + 20)), PAW)
    for dx, dy in ((-38, -34), (-12, -50)):
        t.line([(x + dx, y + dy), (x + dx + 18, y + dy + 30)], [7, 4])


ELBOW, FIST = (512, 742), (814, 650)


def arm(t):
    """His own right arm, nearer to us: a sleeve down to the elbow, there it bends, and in the fist is the paste brush."""
    brush(t, FIST, 32)
    fore = strip([ELBOW, (640, 706), (780, 650)], [104, 94, 78])
    t.lay([fore, oval(*ELBOW, 53, 53)], PINK)
    keep = t.cover([fore, oval(*ELBOW, 53, 53)])
    for x, y, rx, ry in ((640, 722, 19, 14), (700, 676, 13, 10)):
        t.lay(oval(x, y, rx, ry, wob=.1, seed=int(x)), DEEP, inside=keep)
    up = strip([SHOULDER, (440, 690), (506, 728)], [116, 116, 112])
    t.lay([up, oval(*SHOULDER, 58, 58)], PLUM)
    t.lay(turned(np.array([(-17, -66), (17, -64), (19, 64), (-15, 67)]), 34, to=(512, 734)), VIOLET)       # the cuff
    # The fist: its back, the thumb over the handle, three knuckles.
    x, y = FIST
    t.lay(C((x - 58, y - 30), (x - 26, y - 54), (x + 20, y - 54), (x + 47, y - 42, 1), (x + 43, y - 22, 1), (x + 57, y - 8), (x + 46, y + 9, 1), (x + 52, y + 26), (x + 34, y + 45), (x - 10, y + 52), (x - 52, y + 34)), PAW)
    for dy in (-22, 9):
        t.line([(x + 6, y + dy - 2), (x + 46, y + dy)], [4, 7])


def brush(t, at, lean):
    """A flat broad brush for wall paper: straight bristles, paste on the lower half of them, one long drip."""
    T = lambda p: turned(np.array(p, float), lean, to=at)
    t.lay(T(C((-15, 92), (15, 92), (17, 60), (13, 0), (14, -140), (30, -176, 1), (-30, -176, 1), (-14, -140), (-13, 0), (-17, 60))), WOOD)
    hair = np.array([(-84, -232), (84, -232), (90, -352), (70, -346), (52, -356), (30, -347), (8, -357), (-14, -348), (-40, -357), (-62, -347), (-90, -354)])
    # The drip hangs straight down, whatever the brush does.
    a, b = T([(90, -330)])[0], T([(84, -262)])[0]
    t.lay(C((a[0] - 24, a[1] - 6), (a[0] + 6, a[1] - 14), (a[0] + 15, a[1] + 20), (b[0] + 24, b[1] + 26), (b[0] + 26, b[1] + 62), (b[0] + 10, b[1] + 78), (b[0] - 6, b[1] + 62), (b[0] - 2, b[1] + 20), (a[0] - 26, a[1] + 30)), PASTE)
    t.lay(T(hair), SAND)
    keep = t.cover(T(hair))
    for x in (-62, -40, -18, 6, 28, 50, 70):
        t.line(T([(x, -236), (x * 1.05, -352)]), [6, 5], "a9764e", inside=keep)
    t.lay(T(np.array([(-110, -380), (110, -380), (110, -292), (86, -280), (62, -300), (40, -284), (16, -306), (-12, -290), (-36, -304), (-60, -278), (-110, -296)])), PASTE, inside=keep)
    t.lay(T(np.array([(-90, -168), (90, -168), (90, -196), (-90, -196)])), WOOD)
    t.lay(T(np.array([(-88, -194), (88, -194), (90, -244), (-90, -244)])), IRON)
    for x in (-58, 0, 58):
        t.lay(T(oval(x, -219, 7, 7)), HOLE)


def mane(t):
    """One mantle of stiff dark hair from the back of his head down to the coat; the mask sits before it."""
    t.lay(np.concatenate([curve(tufts([(262, 700), (196, 610), (176, 500), (182, 390), (214, 270)], 5, 58, -.75, (.6, .9, 1.1)), 6, closed=False),
                          curve([(214, 270), (400, 300), (560, 480), (560, 600), (470, 610), (380, 600), (320, 640), (262, 700)], 8, closed=False)]), VIOLET)
    t.plane(np.concatenate([curve(tufts([(318, 690), (262, 600), (240, 490), (246, 380)], 4, 40, -.75), 6, closed=False), np.array([(700, 300), (700, 700)])]), (.72, .68, .78))
    # the band that holds the mask
    t.lay(strip([(330, 372), (250, 384), (150, 420)], [44, 42, 38]), EDGE, inside=t.a.copy())


def crest(t):
    t.lay(np.concatenate([curve(tufts([(300, 190), (346, 110), (430, 70), (520, 78), (590, 130)], 5, 112, -.95, (.8, 1.1, 1.05, .8, .55)), 6, closed=False),
                          curve([(590, 130), (600, 200), (460, 260), (320, 240), (300, 190)], 8, closed=False)]), VIOLET)


def ear(t, x, y, rx, ry, tilt, torn=False):
    T = lambda q: turned(np.array([p[:2] for p in q], float) * (rx, ry), tilt, to=(x, y))
    m = T(C((-.80, .95), (-1.0, .15), (-.86, -.55), (-.34, -.98), (.30, -.92), (.84, -.42), (.98, .2), (.86, .95)))
    if torn:   # somebody bit a piece out of it
        m = T(curve([(-.80, .95), (-1.0, .15), (-.86, -.55), (-.34, -.98), (.16, -.98, 1), (.26, -.56, 1), (.48, -.64, 1), (.60, -.40, 1), (.88, -.42, 1), (.98, .1), (.86, .95)], 10))
    t.lay(m, PINK)
    t.lay(T(C((-.52, .9), (-.66, .15), (-.52, -.36), (-.16, -.58), (.14, -.36), (.46, -.10), (.60, .3), (.50, .9))), NIGHT)


BACK = [(352, 150), (300, 206), (270, 290), (262, 380), (282, 470), (330, 540), (410, 584)]     # where the mask ends behind: a carved edge, not fur


def head(t):
    """The mask: one carved board with a thick edge, bound on over the mane, and it laughs."""
    ear(t, 602, 128, 66, 92, 14)
    front = [(440, 120), (540, 128), (612, 164), (664, 232), (724, 290), (800, 330), (846, 376), (850, 430), (818, 492), (744, 548), (640, 590), (520, 602)]
    skull = C(*front, *BACK[::-1])
    ear(t, 268, 172, 96, 110, -30, True)
    t.lay(C(*[(x, y) for x, y in front[:1]], (520, 180), (520, 560), (500, 594), *[(x - 34, y + 13) for x, y in BACK[::-1]]), EDGE)
    t.lay(skull, PINK)
    keep = t.cover(skull)
    # Planes: the side of the mask in the shade, the brow in the light.
    t.plane(C((180, 120), (356, 150), (322, 250), (316, 350), (344, 470), (450, 560), (640, 640), (200, 640)), inside=keep)
    t.plane(C((400, 90), (470, 150, 1), (560, 190), (610, 260), (700, 330, 1), (760, 300), (640, 120)), .22, inside=keep)
    # The muzzle: long, broad and dark, its edge ragged where the dark ends.
    muzzle = C((640, 318, 1), (700, 292), (780, 300), (880, 360), (880, 460), (800, 560), (660, 620), (560, 620), (552, 560, 1), (506, 520, 1), (560, 484, 1), (536, 436, 1), (596, 418, 1), (588, 366, 1))
    t.lay(muzzle, NIGHT, inside=keep)
    t.lay(C((636, 392, 1), (668, 336), (730, 312), (790, 328), (770, 366), (720, 384)), VIOLET, inside=keep)
    # The grin: from under the nose right up his cheek.
    mouth = C((826, 428, 1), (770, 456), (680, 470), (580, 466), (480, 436), (396, 384), (344, 316, 1), (332, 384), (366, 466), (450, 532), (560, 564), (690, 554), (780, 508))
    t.lay(mouth, HOLE)
    m = (~grown(t.cover(mouth) < .5, 7 * t.k)).astype(np.float32)
    teeth(t, [(334, 316), (396, 384), (480, 436), (580, 466), (680, 470), (770, 456), (830, 426)], [(326, 392), (372, 446), (458, 494), (570, 524), (680, 524), (770, 496), (826, 446)], 9, m, gold=6, sharp=(1, 7, 8))
    teeth(t, [(350, 486), (440, 542), (560, 578), (690, 566), (800, 510)], [(350, 446), (430, 486), (550, 526), (680, 534), (800, 482)], 8, m, gaps=(5, 6), jag=-.05, seed=8)
    t.line([(312, 336), (330, 306), (368, 298)], [4, 11, 4])
    # The nose.
    t.lay(C((776, 338, 1), (812, 316), (850, 332), (872, 372), (852, 408), (812, 404), (786, 378)), HOLE)
    t.plane(C((806, 336), (834, 330), (852, 350), (826, 352)), .42)
    # Eyes shut with laughing: two arcs cut into the wood.
    t.lay(arc([(396, 304), (420, 246), (476, 216), (534, 240), (566, 300)], 30), HOLE)
    t.lay(arc([(606, 270), (622, 240), (652, 234), (680, 254), (694, 286)], 20), HOLE)
    for x, y, rx, ry, a in ((430, 172, 22, 15, -26), (482, 152, 14, 10, 0), (384, 214, 13, 17, 30)):
        t.lay(turned(oval(0, 0, rx, ry, wob=.12, seed=int(x)), a, to=(x, y)), DEEP, inside=keep)


def arc(pts, wide):
    """A shut eye: a stroke thick in its middle, a point at both ends."""
    c = curve(pts, 14, closed=False)
    d = np.gradient(c, axis=0)
    n = np.stack([-d[:, 1], d[:, 0]], 1) / np.linalg.norm(d, axis=1, keepdims=True)
    w = wide * np.sin(np.linspace(0, math.pi, len(c))) ** .6 / 2
    return np.concatenate([c - n * w[:, None], (c + n * w[:, None])[::-1]])


def visage(t, T, small=False):
    """What he has painted on his papers: himself, as badly as he can. A thick brush, the colour laid beside its lines. About 480 wide round (0, 0), looking right."""
    rnd = np.random.default_rng(4)
    head_ = C((-196, 10), (-178, -90), (-96, -146), (10, -142), (76, -92), (110, -40), (190, -28), (236, 10), (226, 84), (150, 136), (20, 168), (-110, 146), (-180, 90))
    snout = C((86, -62), (160, -56), (232, -34), (262, 14), (246, 78), (176, 124), (92, 134), (70, 60, 1), (104, 30, 1), (64, -4, 1))
    ear_ = curve([(-176, -78), (-232, -130), (-226, -206), (-164, -238, 1), (-150, -190, 1), (-122, -202, 1), (-112, -164, 1), (-78, -160, 1), (-70, -122), (-110, -80)], 10)
    crest_ = np.array([(-74, -120), (-92, -226), (-44, -168), (-22, -252), (14, -170), (54, -230), (56, -150), (98, -176), (72, -84)])
    off = np.array([0, 0]) if small else np.array([9, -8])
    w = 15 if small else 13

    def pen(p, wide=w, closed=True):
        """A line of the brush along a shape, now thick, now thin, its ends not quite meeting."""
        p = np.asarray(p, float)[:, :2]
        if closed:
            p = np.concatenate([p, p[:1]])
        s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
        n = max(8, int(s[-1] / 9))
        u = np.linspace(0, s[-1], n)
        q = np.stack([np.interp(u, s, p[:, 0]), np.interp(u, s, p[:, 1])], 1)
        d = np.gradient(q, axis=0)
        k = np.stack([-d[:, 1], d[:, 0]], 1) / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        h = wide / 2 * (1 + (0 if small else .34) * np.sin(u / 47 + rnd.uniform(0, 6)))
        t.lay(T(np.concatenate([q + k * h[:, None], (q - k * h[:, None])[::-1]])), HOLE)
    t.lay(T(crest_ + off), "4a2f66")
    pen(crest_, closed=False)
    t.lay(T(ear_ + off), PINK)
    pen(ear_)
    t.lay(T(oval(-162, -140, 34, 38)), HOLE)
    t.lay(T(head_ + off), PINK)
    pen(head_)
    t.lay(T(snout + off * .6), "3f2757")
    pen(snout)
    t.lay(T(oval(250, -26, 34, 27)), HOLE)
    # The grin, square teeth, one of them gold, and the tongue out.
    mouth = C((248, 48, 1), (160, 74), (40, 76), (-70, 40), (-140, -26, 1), (-134, 60), (-60, 128), (50, 152), (170, 128))
    t.lay(T(mouth), HOLE)
    top = curve([(248, 48), (160, 74), (40, 76), (-70, 40), (-140, -26)], 12, closed=False)
    low = curve([(236, 74), (166, 112), (42, 122), (-74, 90), (-134, 30)], 12, closed=False)
    n = 5 if small else 7
    for i in range(n):
        a, b = (int((i + g) / n * (len(top) - 1)) for g in (.10, .90))
        if small or i != 4:
            j = 0 if small else rnd.uniform(-9, 9)
            t.lay(T(np.array([top[a] + (0, 7), top[b] + (0, 7), low[b] + (0, j), low[a] + (0, -j)])), GOLD if i == 1 else "fffaf0")
    tongue = C((-20, 118), (24, 104), (72, 116), (84, 176), (62, 226), (18, 232), (-14, 196))
    t.lay(T(tongue), ROSE)
    pen(tongue)
    if not small:
        pen([(30, 138), (36, 172), (34, 200)], 9, False)
    # One eye wide open and looking somewhere else, one shut.
    t.lay(T(oval(-46, -66, 40, 44)), "fffaf0")
    pen(oval(-46, -66, 40, 44, 40), w * .9)
    t.lay(T(oval(-34, -80, 15, 17)), HOLE)
    t.lay(T(arc([(28, -46), (44, -84), (76, -88), (98, -56)], w * 1.5)), HOLE)


def ragged(pts, step, deep, seed):
    """A straight-sided shape whose edges were torn, not cut."""
    rnd, out = np.random.default_rng(seed), []
    for a, b in zip(pts, pts[1:] + pts[:1]):
        a, b = np.array(a, float), np.array(b, float)
        L = np.linalg.norm(b - a)
        n = np.array([-(b - a)[1], (b - a)[0]]) / L
        u = 0
        while u < L:
            out.append(a + (b - a) * u / L + n * rnd.uniform(-deep, deep) * (u > 0))
            u += step * rnd.uniform(.5, 1.6)
    return np.array(out)


def face(px=400, flip=False):
    """What he pastes on them: a sheet of paper torn off by hand, his face painted on it, paste running out under it, one corner coming off.
    `flip`: he looks to the left on it."""
    k = 1.6
    M = (lambda p: np.array([640, 0]) + np.array(p, float)[:, :2] * (-1, 1)) if flip else (lambda p: np.array(p, float)[:, :2])
    t = Sheet(640, 640, k=k)
    # Paste: under the lower edge it runs down, at the upper one the brush went over.
    t.lay([M(C((x - w, 470), (x + w, 470), (x + w * .9, y - w), (x + w * .6, y), (x, y + w * .5), (x - w * .8, y - 4), (x - w * .8, y - 40))) for x, y, w in ((150, 588, 17), (232, 556, 13), (404, 604, 19), (470, 566, 12))], PASTE)
    t.lay(M(np.array([(36, 100), (180, 58), (330, 70), (300, 110), (90, 150), (54, 200), (24, 190)])), PASTE)
    paper = ragged([(56, 108), (470, 78), (598, 210), (590, 512), (330, 524), (44, 536)], 26, 8, 3)
    inner = ragged([(74, 126), (462, 96), (580, 214), (572, 494), (330, 506), (62, 516)], 30, 7, 8)
    t.lay(M(paper), "fff8e8")
    keep = t.cover(M(paper))
    t.lay(M(inner), SHEET, keep=True)
    # It was folded once: one half lies in the shade.
    t.plane(M(np.array([(0, 0), (300, 0), (316, 640), (0, 640)])), (.93, .90, .93), inside=keep)
    draw = Sheet(640, 640, k=k)
    visage(draw, lambda p: M(turned(np.array([q[:2] for q in p], float) * .97, -4, to=(302, 318))))
    im = t.done(5, 6, side=9, shade=.16)
    d = draw.picture()
    d.putalpha(Image.fromarray((np.asarray(d, np.float32)[..., 3] * keep).astype(np.uint8)))
    im.alpha_composite(d)
    # The corner: it comes off, rolls over and shows its back, and its shadow lies on the sheet.
    c = Sheet(640, 640, k=k)
    sh = Image.fromarray((c.cover(M(C((452, 74, 1), (604, 214, 1), (560, 262), (470, 280), (416, 232), (420, 150)))) * keep * 95).astype(np.uint8))
    im.paste(Image.new("RGBA", im.size, INK + (255,)), (0, 0), Image.fromarray(np.minimum(np.asarray(sh), np.asarray(im)[..., 3])))
    curl = M(C((462, 72, 1), (608, 212, 1), (552, 226), (488, 238), (438, 214, 1), (432, 160), (444, 112)))
    c.lay(curl, SAND)
    c.plane(M(C((462, 72, 1), (608, 212, 1), (580, 214), (520, 170), (470, 118))), (.72, .66, .74), inside=c.cover(curl))
    im.alpha_composite(c.done(5, 6, side=8, shade=.2))
    im = rimmed(im, 9)
    s = px / max(im.size)
    im = im.convert("RGBa").resize((round(im.width * s), round(im.height * s)), Image.LANCZOS).convert("RGBA")
    out = Image.new("RGBA", (px, px))
    out.alpha_composite(im, ((px - im.width) // 2, (px - im.height) // 2))
    return out


PARTS = ("tail", "arm_far", "far_leg", "near_leg", "body", "papers", "hand_far", "mane", "crest", "head", "arm")


KEPT = {}


def hero(k=1.5, size=(1200, 1200), pose=None):
    """All his pieces, one on the other. `pose`: a piece and how far it is turned about its joint, degrees clockwise."""
    pose = pose or {}
    out = Image.new("RGBA", (round(size[0] * k), round(size[1] * k)))
    for p in PARTS:
        if (p, k) not in KEPT:
            t = Sheet(*size, k=k)
            if p == "far_leg":
                leg(t, 548, True)
            elif p == "near_leg":
                leg(t, 366)
            else:
                if p in ("head", "crest"):
                    t.way = (.89, 440, 560, 4, -16)
                globals()[p](t)
            KEPT[p, k] = t.done(4 if p == "papers" else 6, pin=(*SHOULDER, 74, *ELBOW) if p == "arm" else None)
        im = KEPT[p, k]
        turn, x, y = pose.get("head" if p == "crest" else p, 0), *((440, 560) if p in ("head", "crest") else SHOULDER)
        if turn:
            im = im.convert("RGBa").rotate(-turn, Image.BICUBIC, center=(x * k, y * k)).convert("RGBA")
        out.alpha_composite(im)
    return out


def rimmed(im, wide):
    """The dark line the game lays round a moving figure (RoadBody.Border: 2.8 px at 180 px high)."""
    b = im.getbbox()
    p = int(wide + 6)
    on = Image.new("RGBA", (b[2] - b[0] + 2 * p, b[3] - b[1] + 2 * p))
    on.paste(im.crop(b), (p, p))
    d = near(np.asarray(on.getchannel("A")) > 128, p)
    e = np.pad(d, 2, mode="edge")
    d = sum(e[2 + y:e.shape[0] - 2 + y, 2 + x:e.shape[1] - 2 + x] for y in (-2, -1, 0, 1, 2) for x in (-2, -1, 0, 1, 2)) / 25     # its steps smoothed away
    r = np.zeros(d.shape + (4,), np.uint8)
    r[..., :3] = INK
    r[..., 3] = (np.clip(wide - d + .5, 0, 1) * 255).astype(np.uint8)
    r = Image.fromarray(r, "RGBA")
    r.alpha_composite(on)
    return r


def to_high(im, h):
    return im.convert("RGBa").resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS).convert("RGBA")


def other(kind, arm_=8):
    """One of the six, put together from the game's own sheet, and how high he counts (`tall`)."""
    from climb_heroes import posed
    return posed(kind, 0, 0, arm_, 0, border=False), json.loads(BOOK.read_text(encoding="utf-8"))[kind]["tall"]


# --- the pictures ------------------------------------------------------------------------------------------------------

def art(key):
    return Image.open(ART / f"{key}@2x.webp").convert("RGBA")


def wood(w, h, foot, k=1.0, seed=1, deep=1.0):
    """The fight's own wood and road, put together from its pictures. `foot`: where they stand; `deep`: how much wider the road is."""
    rnd = np.random.default_rng(seed)
    im = Image.new("RGBA", (w, h), (30, 52, 60, 255))
    d = ImageDraw.Draw(im)
    top = foot - 60 * k
    d.polygon([(w * .10, top), (w * .22, top - 250 * k), (w * .5, top - 320 * k), (w * .8, top - 240 * k), (w * .94, top)], fill=(73, 104, 92, 255))
    d.polygon([(w * .24, top), (w * .34, top - 170 * k), (w * .52, top - 220 * k), (w * .72, top - 160 * k), (w * .80, top)], fill=(142, 145, 104, 255))
    for row, n, high in (("far", 5, 400), ("mid", 5, 470)):
        x = -80 * k
        while x < w:
            t = art(f"cut_wood_{row}_{rnd.integers(1, n + 1)}")
            t = to_high(t, round(high * k * rnd.uniform(.85, 1.1)))
            im.alpha_composite(t, (max(0, round(x)), round(top + 12 * k - t.height)) if top + 12 * k > t.height else (max(0, round(x)), 0), (0, max(0, round(t.height - top - 12 * k))))
            x += t.width * rnd.uniform(.9, 1.35)
    t = art("cut_wood_top_1")
    t = t.resize((round(t.width * .62 * k), round(t.height * .5 * k)), Image.LANCZOS)
    for x in range(0, w, t.width):
        im.alpha_composite(t, (x, 0))
    road = art("cut_wood_road").crop((0, 0, 2048, 520))
    if deep > 1:      # only the earth in the middle is stretched, not its edges
        m = Image.new("RGBA", (2048, round(520 + 190 * (deep - 1))))
        m.paste(road.crop((0, 0, 2048, 90)), (0, 0))
        m.paste(road.crop((0, 90, 2048, 280)).resize((2048, round(190 * deep)), Image.LANCZOS), (0, 90))
        m.paste(road.crop((0, 280, 2048, 520)), (0, 90 + round(190 * deep)))
        road = m
    z = 1500 * k / 2048 if w > 1000 else 1100 * k / 2048
    road = road.resize((round(2048 * z), round(road.height * .54 * k)), Image.LANCZOS)
    for x in range(0, w, road.width):
        im.alpha_composite(road, (x, round(top - 34 * k)))
    low = round(top - 34 * k) + road.height - 2
    if low < h:
        d.rectangle([0, low, w, h], fill=(38, 30, 40, 255))
    return im


def stand(on, im, x, foot, high=None, turn=0, flip=False, shadow=True, wide=None):
    """A figure on its own shadow, the middle of its soles at x. `wide`: the dark line round it."""
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    if turn:
        im = im.convert("RGBa").rotate(-turn, Image.BICUBIC, expand=True).convert("RGBA")
    im = im.crop(im.getbbox())
    if high:
        im = to_high(im, round(high))
    if wide:
        im = rimmed(im, wide)
        im = im.crop(im.getbbox())
    if shadow:
        s = Image.new("L", (on.width, on.height))
        ImageDraw.Draw(s).ellipse([x - im.width * .40, foot - high * .05, x + im.width * .40, foot + high * .055], fill=90)
        on.paste((36, 22, 34, 255), (0, 0), s)
    on.alpha_composite(im, (max(0, round(x - im.width / 2)), max(0, round(foot - im.height))), (max(0, -round(x - im.width / 2)), max(0, -round(foot - im.height))))


def seven():
    """All seven, soles on one line, each 1000 high by the game's measure."""
    out = []
    for kind in ("stone", "fire", "ranger", None, "ram", "frost", "thorn"):
        im, tall = (hero(1.5), 1500 * .97) if kind is None else other(kind)
        out.append((im.crop(im.getbbox()), tall))
    return out


def line():
    im = wood(1920, 1080, 560, 1.35, 4)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 760, 1920, 1080], fill=(214, 206, 190, 255))
    d.rectangle([0, 760, 960, 1080], fill=(62, 50, 44, 255))
    for i, (h, tall) in enumerate(seven()):
        k = 300 / tall
        stand(im, h, 150 + i * 268 + (-22, -22, -22, -18, 16, 16, 14)[i], 620, h.height * k, wide=300 / 180 * 2.8)
    # As small as in the fight, on the dark and on the light.
    for i, (h, tall) in enumerate(seven()):
        k = 180 / tall
        if i in (1, 2, 3, 4, 5):
            for x in (0, 960):
                stand(im, h, x + 104 + (i - 1) * 188, 1010, h.height * k, wide=2.8)
    return im.convert("RGB")


# The road's own dust and the marks of its blows, from outside in: Unity's RoadFx.dustInk.
DUST = ("a87048", "e0b080", "f6d9b0")
LAMP = np.array([.64, -.77])


def dust(on, x, y, size, seed=1, way=-90, lean=0):
    """Dust that is kicked up, in the game's own three flat steps with hard edges and no ink (RoadInk.cginc, Puff): a lopsided heap of lobes, no two
    of one size, blown out towards `way` (degrees, -90 = up), and three rags torn off it. `lean`: how far it bends on its way."""
    ss, R = 3, int(size * 2.2)
    yy, xx = np.mgrid[-R * ss:R * ss, -R * ss:R * ss].astype(np.float32) / ss
    rnd = np.random.default_rng(seed)

    def out(far, side):
        g = math.radians(way + lean * far)
        return np.array([math.cos(g) * far - math.sin(g) * side, math.sin(g) * far + math.cos(g) * side])
    j = lambda q: rnd.uniform(-q, q)
    s = rnd.choice((-1, 1))
    heaps = [[(*out(f + j(.05), s * v + j(.05)), q * rnd.uniform(.88, 1.12)) for f, v, q in
              ((0, 0, .30), (-.04, -.44, .20), (.02, .42, .25), (.30, -.24, .22), (.38, .16, .25), (.66, .02, .17), (.84, -.12, .10), (.04, .74, .13), (-.06, -.68, .10))]]
    for f, v, q in ((1.12, -.26, .085), (.62, .62, .10), (.50, -.66, .07)):
        a, b = out(f + j(.08), s * v + j(.08)), out(.16, j(.05))
        heaps.append([(*a, q), (*(a + b * q * 7), q * .6)])
    im = np.zeros(xx.shape + (4,), np.uint8)
    for heap in heaps:
        L = [(px * size, py * size, q * size) for px, py, q in heap]
        at = lambda s: np.max([q - np.hypot(xx - px - s[0], yy - py - s[1]) for px, py, q in L], 0) > 0
        whole = at((0, 0))
        for c, k in zip(DUST, (0, .10, .24)):
            im[whole & at(LAMP * size * k * (1 if heap is heaps[0] else .32))] = [*(ink(c) * 255).astype(int), 255]
    im = Image.fromarray(im, "RGBA").convert("RGBa").reduce(ss).convert("RGBA")
    x, y = round(x) - R, round(y) - R
    on.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


def blow(on, x, y, r, n=7, turn=0, seed=1):
    """Where a blow lands: a star with straight sides, no two points as long, in the dust's pale colours."""
    rnd = np.random.default_rng(seed)
    long = 1 - .42 * rnd.random(n)
    t = Sheet(on.width, on.height, k=2)
    for c, k in (("e0b080", 1), ("f6d9b0", .86), ("fff6e2", .52)):
        q = []
        for i in range(n):
            for a, d in ((i, long[i]), (i + .5, .46)):
                g = math.radians(turn + a * 360 / n)
                q.append((x + r * k * d * math.cos(g), y + r * k * d * math.sin(g)))
        t.lay(np.array(q), c)
    on.alpha_composite(rimmed_on(t.picture(), 6).resize(on.size, Image.LANCZOS))


def rimmed_on(im, wide):
    """The dark line round it, on a table as big as before."""
    b = im.getbbox()
    r = rimmed(im, wide)
    p = int(wide + 6)
    out = Image.new("RGBA", im.size)
    x, y = b[0] - p, b[1] - p
    out.alpha_composite(r, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
    return out


def words(im, text, x, y):
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(str(FONT / "Alegreya-ExtraBold.ttf"), 46)
    w = d.textlength(text, font=f)
    for o in ((2, 3), (1, 1), (0, 4)):
        d.text((x - w / 2 + o[0], y + o[1]), text, font=f, fill=(20, 14, 26, 255))
    d.text((x - w / 2, y), text, font=f, fill=(251, 241, 220, 255))


def put(on, im, x, y, turn=0, size=1.0, flip=False):
    """A picture with its middle at x, y."""
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    im = im.convert("RGBa").resize((max(1, round(im.width * size)), max(1, round(im.height * size))), Image.LANCZOS)
    im = im.rotate(-turn, Image.BICUBIC, expand=True).convert("RGBA")
    x, y = round(x - im.width / 2), round(y - im.height / 2)
    on.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


def strokes(on, marks, colour="fbf1dc"):
    """Little marks drawn over a scene: each a shape."""
    t = Sheet(on.width, on.height, k=2)
    t.lay(marks, colour)
    on.alpha_composite(rimmed_on(t.picture(), 6).resize(on.size, Image.LANCZOS))


def speed(x, y, way, long=34, gap=13):
    """Three short strokes behind something that flies towards `way` (degrees, 0 = right)."""
    return [turned(np.array([(-L, o - 1), (0, o - 3), (0, o + 3), (-L, o + 1)]), way, to=(x, y)) for o, L in ((-gap, long * .6), (0, long), (gap, long * .7))]


def bang(x, y, turn=0, size=1.0):
    T = lambda p: turned(np.array(p, float) * size, turn, to=(x, y))
    return [T([(-7, -34), (8, -36), (4, -8), (-4, -8)]), T(oval(0, 3, 6, 6))]


GREEN, LILAC, SOLE, MAW = "7d9a3e", "7450bf", "35313c", "1d1730"


def small(kind, mouth=False, legs=()):
    """A Sprout or a Tadpole as the game has it, on a bigger table. `mouth`: torn wide open, to bite; `legs`: its own short legs thrown out, each
    (where it leaves the body, where its foot is), in px of its picture."""
    im = art(f"mini_cut_{kind}")
    a = 200
    on = Image.new("RGBA", (im.width + 2 * a, im.height + 2 * a))
    skin = GREEN if kind == "sprout" else LILAC
    if legs:
        t = Sheet(*on.size, k=1)
        for (x0, y0), (x1, y1) in legs:
            p, q = np.array((x0 + a, y0 + a), float), np.array((x1 + a, y1 + a), float)
            d = (q - p) / np.linalg.norm(q - p)
            turn = math.degrees(math.atan2(d[1], d[0])) - 90
            t.lay(strip([tuple(p), tuple((p + q) / 2 + (8, 0)), tuple(q)], [96, 84, 76]), skin)
            T = lambda s: turned(np.array(s, float), turn, to=q)
            if kind == "sprout":
                t.lay(T([(-84, 0), (-66, -34), (52, -36), (70, 0), (64, 44), (-78, 46)]), SOLE)
            else:
                t.lay(T([(-74, 34), (-44, -30), (44, -30), (76, 34), (34, 22), (4, 58), (-28, 22)]), skin)
        on.alpha_composite(rimmed_on(t.picture(), 34))
    on.alpha_composite(im, (a, a))
    if mouth:
        t = Sheet(*on.size, k=1)
        z = (lambda p: np.array(p, float) + a) if kind == "sprout" else (lambda p: (np.array(p, float) - (165, 640)) * 1.28 + (285, 632) + a)
        lip = z([(44, 566), (96, 532), (196, 528), (268, 560), (312, 660), (276, 764), (182, 800), (92, 770), (52, 690)])
        t.lay(grownpoly(lip, 12), "1a1322")
        t.lay(lip, MAW)
        keep = t.cover(lip)
        t.lay(z(oval(176, 776, 88, 52)), "b8485e", inside=keep)
        for x, y, w, h in ((82, 536, 40, 74), (150, 524, 38, 58), (222, 534, 44, 84), (124, 792, 36, -62), (232, 786, 40, -70)):
            t.lay(z([(x - w / 2, y), (x + w / 2, y), (x + 2, y + h)]), "fff3da")
        on.alpha_composite(t.picture())
    return on


def grownpoly(p, d):
    from climb_cut import wider
    a = np.roll(p, -1, 0) - p
    way = np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])
    return wider(p if way > 0 else p[::-1], d) if len(a) else p


def startled(boar):
    """The Boar with his eye torn open: he does not know what he has done to them."""
    t = Sheet(*boar.size, k=1)
    x, y = 1156, 486
    t.lay(oval(x, y, 78, 80), "1a1322")
    t.lay(oval(x, y, 66, 68), "ffd04f")
    t.lay(oval(x + 14, y + 4, 15, 27), "1a1322")
    t.lay(turned(np.array([(-92, -84), (-20, -118), (70, -104), (92, -70), (10, -78), (-84, -46)], float), -14, to=(x, y)), "2e3850")
    im = boar.copy()
    im.alpha_composite(t.picture())
    return im


def mini(on, kind, x, y, high, turn=0, flip=False, wide=1.0, **how):
    """One of the small ones with the middle of its body at x, y, `high` px high as in the fight; `wide`: stretched (its height the other way)."""
    im = small(kind, **how)
    z = high / 960
    im = im.convert("RGBa").resize((round(im.width * z * wide), round(im.height * z / wide)), Image.LANCZOS).convert("RGBA")
    put(on, im, x, y, turn, 1, flip)


def trick():
    boar = art("mon_cut_thornback_boar")
    sheet = face(800, True)
    W = Image.new("RGBA", (1600, 800))
    high = 306
    Z = high / 951

    def on_boar(cx, cy, turn):
        """From a spot of the Boar's own picture (he looks right there) to the scene, where he looks left with his middle at cx, cy."""
        return lambda x, y: turned(np.array([(717 - x, y - 478)], float) * Z, turn, to=(cx, cy))[0]
    # Left: the sheet is on the Boar, still wet, and everybody turns round.
    a = wood(800, 800, 600, 1.3, 2, 1.5)
    B = on_boar(524, 648 - high / 2, 0)
    stand(a, boar, 524, 648, high, flip=True, wide=4)
    put(a, sheet, *B(822, 452), 5, .262)
    stand(a, hero(1.5, pose={"arm": -3, "head": -4}), 138, 650, 268, wide=3.8)
    for q, x, y, h, f in (("sprout", 330, 742, 90, True), ("tadpole", 470, 744, 70, False), ("sprout", 610, 742, 88, False), ("tadpole", 726, 700, 68, False)):
        stand(a, art(f"mini_cut_{q}"), x, y, h, flip=f)
    strokes(a, bang(330, 640, -6, 1) + bang(622, 640, 8, 1))
    W.paste(a, (0, 0))
    # Right: they are all on him.
    b = wood(800, 800, 600, 1.3, 7, 1.5)
    low = Image.new("L", b.size)
    ImageDraw.Draw(low).ellipse([280, 628, 760, 690], fill=100)
    b.paste((36, 22, 34, 255), (0, 0), low)
    c, turn = (520, 500), 7
    B = on_boar(*c, turn)
    dust(b, 400, 380, 62, 3, -130, 50)
    dust(b, 712, 452, 62, 5, -55, 50)
    dust(b, 560, 372, 52, 8, -90, 40)
    # one comes down on his back head first
    mini(b, "tadpole", 578, 296, 82, -52, mouth=True)
    put(b, rimmed(to_high(startled(boar), high), 4), *c, turn, flip=True)
    put(b, sheet, *B(822, 452), 5 + turn, .262)
    x, y = B(1120, 318)                                                                      # both feet on his ear
    blow(b, x - 6, y - 12, 34, 8, 12, 3)
    mini(b, "sprout", x - 14, y - 82, 98, 14, True, .95, legs=[((250, 830), (190, 1040)), ((430, 830), (480, 1040))])
    x, y = B(60, 660)
    mini(b, "tadpole", x + 26, y + 2, 82, 14, mouth=True)                                    # bites his tail
    x, y = B(420, 260)
    mini(b, "sprout", x + 24, y - 20, 98, -34, mouth=True)                                   # bites his back
    x, y = B(250, 520)
    blow(b, x, y, 36, 7, 40, 5)
    mini(b, "sprout", x + 84, y - 26, 96, 66, legs=[((230, 830), (170, 1060)), ((420, 830), (400, 1090))])       # both feet into his side
    dust(b, 352, 690, 66, 11, -140, 50)
    dust(b, 716, 684, 66, 6, -40, -50)
    x, y = B(300, 760)
    mini(b, "sprout", x - 66, y + 52, 94, -8, True, mouth=True)                              # bites his leg
    x, y = B(930, 800)
    blow(b, x - 26, y - 6, 28, 7, 5, 8)
    mini(b, "tadpole", x + 6, y + 58, 80, 34, legs=[((160, 760), (70, 880))])                # butts his chin from below
    dust(b, 492, 722, 46, 2, -120, 60)
    dust(b, 656, 722, 46, 9, -60, -50)
    # two fly off again
    mini(b, "tadpole", 724, 236, 74, 140)
    mini(b, "sprout", 300, 256, 80, -120)
    strokes(b, speed(692, 284, -52) + speed(334, 304, -122, 30))
    stand(b, hero(1.5, pose={"arm": 1, "head": -13}), 138, 652, 268, turn=-4, wide=3.8)
    W.paste(b, (800, 0))
    ImageDraw.Draw(W).rectangle([796, 0, 803, 800], fill=INK + (255,))
    words(W, "He pastes his face on", 400, 26)
    words(W, "They mob the wrong one", 1200, 26)
    return W.convert("RGB")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    want = sys.argv[2:] or ["hyena", "face", "line", "trick"]
    if "hyena" in want:
        to_high(rimmed(hero(1.5), 15 * 1.5), 900).save(to / "hyena.png")
    if "face" in want:
        face().save(to / "face.png")
    if "line" in want:
        line().save(to / "line.png")
    if "trick" in want:
        trick().save(to / "trick.png")
    if "look" in want:
        im = rimmed(hero(1.0), 15)
        W = Image.new("RGBA", (1900, 1160), (62, 50, 44, 255))
        ImageDraw.Draw(W).rectangle([950, 0, 1900, 1160], fill=(214, 206, 190, 255))
        W.alpha_composite(im, (20, 30))
        f = rimmed(other("fire")[0], 15)
        W.alpha_composite(f.resize((f.width * 3 // 4, f.height * 3 // 4), Image.LANCZOS), (1240, 330))
        for x in (960, 860):
            W.alpha_composite(to_high(im, 190), (x - 50, 30 if x > 900 else 900))
        W.convert("RGB").save(to / "look.jpg", quality=93)


if __name__ == "__main__":
    main()
