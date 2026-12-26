#!/usr/bin/env python3
"""The Hyena, the seventh hero (2026-12-26, his "Maybe some mask character could something like chaos incarnate sowing madness in the field", then "Build it
now"): he pastes his own laughing face on a monster, and the others take that one for the hero and jump on him. Drawn by hand here on the table of
climb_cut.py, with the ink of the six heroes (climb_flat.py, inky). Only `game` writes into src/assets/art and heroes.json.

  python scripts/climb_hyena.py game                   everything the game has of him: his two sheets with their entries in heroes.json, his weapons
                                                       alone, what of his lies on the road; half a minute. Then python scripts/unity_art.py
  python scripts/climb_hyena.py game sheets            only this of it (sheets, weapons, road)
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
TEAR = "9bdcf2"
PAW, EDGE = "3a2352", "8f1a57"                      # his hands and feet; the thick edge of his mask
SHEET, SHEET2, PASTE = "f6e6c4", "e3cba0", "e6f0ec"  # his papers, those under the first one, and the paste
DIM = (.74, .66, .80)                                # a plane in the shade: what is left of the colour
SHOULDER = (386, 634)
HIP = 800


class Sheet(Table):
    """Flat sheets, and on them planes of light and shade with hard edges, which get no line of ink (`plane`)."""
    def __init__(self, w=1200, h=1200, k=1.5):
        super().__init__(w, h, k)
        self.mul = np.ones((self.H, self.W, 3), np.float32)
        self.add = np.zeros((self.H, self.W), np.float32)
        self.way = None     # (size, about x, y, then moved by x, y, turned by): a piece drawn at another size, its ink as wide as everywhere

    def mask(self, shape, pad=12):
        if self.way:
            z, x, y, dx, dy, a = self.way
            shape = [turned(np.asarray(p, float)[:, :2], a, at=(x, y), size=z, to=(x + dx, y + dy)) for p in (shape if isinstance(shape, list) else [shape])]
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
    t.lay(C((352, 812), (262, 806), (196, 816), (170, 786), (134, 800), (156, 862), (250, 878), (340, 864), (368, 838)), PINK)
    t.lay(np.concatenate([curve(tufts([(214, 884), (120, 880), (64, 812), (88, 736), (158, 722)], 5, 40, .5, (.7, 1.1)), 5, closed=False),
                          curve([(158, 722), (180, 770), (216, 814), (214, 884)], 6, closed=False)]), VIOLET)


def leg(t, x, far=False):
    top = [(x - 46 * math.cos(a), HIP - 46 * math.sin(a)) for a in np.linspace(0, math.pi, 25)]     # round, so that a leg that swings has no corner under the hem
    t.lay(np.concatenate([top, C((x + 46, HIP, 1), (x + 43, 880), (x + 38, 940), (x + 40, 980, 1), (x - 42, 980, 1), (x - 40, 930), (x - 48, 870), (x - 46, HIP, 1))]), PINK)
    # a paw, dark, with three toes
    t.lay(C((x - 48, 926, 1), (x + 38, 922, 1), (x + 76, 946), (x + 92, 976), (x + 86, 1000, 1), (x - 50, 1000, 1)), PAW)
    for dx in (42, 66):
        t.line([(x + dx, 972), (x + dx + 3, 1000)], [5, 7])
    if far:
        t.plane([np.array([(x - 80, 700), (x + 120, 700), (x + 120, 1010), (x - 80, 1010)])], (.76, .70, .82))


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
    """His left arm: it comes out from behind the other one, bends, and goes down to the edge of the stack."""
    up = [strip([(560, 596), (680, 662), (800, 738)], [92, 92, 88]), oval(800, 738, 44, 44)]
    fore = strip([(804, 744), (816, 806), (798, 872)], [74, 70, 58])
    t.lay([fore, oval(804, 744, 37, 37)], PINK)
    t.lay(up, PLUM)
    t.lay(turned(np.array([(-52, -15), (52, -15), (50, 15), (-50, 15)]), 8, to=(806, 772)), VIOLET)     # the cuff
    t.plane([fore, *up], (.76, .70, .82))


def papers(t):
    """A stack of his own faces, pale sheets under his left arm: only the top one is seen."""
    for dx, dy, a in ((32, 6, 15), (24, -2, 1), (14, 8, 10), (0, 0, 6)):
        p = turned(np.array([(-90, -112), (88, -110), (90, 4), (86, 110), (-30, 107), (-92, 112), (-88, 10)]), a, to=(646 + dx, 814 + dy))
        t.lay(grownpoly(p, 4), HOLE)
        t.lay(p, SHEET if (dx, dy) == (0, 0) or dx == 24 else SHEET2)
    visage(t, lambda p: turned(np.array(p, float) * .34, 6, to=(634, 812)), small=True)


def hand_far(t):
    """His left hand: the wrist outside the stack, four fingers over its edge."""
    x, y = 786, 888
    t.lay(C((x + 32, y - 30), (x + 36, y + 6), (x + 18, y + 40), (x - 20, y + 49), (x - 62, y + 49), (x - 76, y + 37), (x - 68, y + 25, 1), (x - 84, y + 20), (x - 88, y + 8), (x - 76, y, 1), (x - 90, y - 5), (x - 91, y - 17), (x - 78, y - 25, 1),
            (x - 84, y - 34), (x - 72, y - 45), (x - 12, y - 44)), PAW)
    for dy, a, b in ((24, -64, -26), (0, -78, -26), (-24, -80, -26)):
        t.line([(x + a, y + dy), (x + b, y + dy - 1)], [7, 4])


ELBOW, FIST = (512, 742), (814, 650)
BRUSH_MID, BRUSH_TIP = (965, 408), (999, 353)     # the middle of its bristles and their end, held as he holds it


def arm(t):
    """His own right arm, nearer to us: a sleeve down to the elbow, there it bends, and in the fist is the paste brush."""
    brush(t, FIST, 32)
    limb(t, ELBOW, FIST)


def limb(t, elbow, fist):
    x, y = fist
    fore = strip([elbow, ((elbow[0] + x) / 2 - 6, (elbow[1] + y) / 2 + 12), (x - 34, y)], [104, 94, 78])
    t.lay([fore, oval(*elbow, 53, 53)], PINK)
    keep = t.cover([fore, oval(*elbow, 53, 53)])
    for dx, dy, rx, ry in ((128, -20, 19, 14), (188, -66, 13, 10)):
        t.lay(oval(elbow[0] + dx, elbow[1] + dy, rx, ry, wob=.1, seed=int(512 + dx)), DEEP, inside=keep)
    up = strip([SHOULDER, (440, 690), (elbow[0] + 1, elbow[1] - 9)], [116, 116, 112])
    t.lay([up, oval(*SHOULDER, 58, 58)], PLUM)
    t.lay(turned(np.array([(-17, -66), (17, -64), (19, 64), (-15, 67)]), 34, to=(elbow[0], elbow[1] - 8)), VIOLET)       # the cuff
    # The fist: its back, the thumb over the handle, three knuckles.
    t.lay(C((x - 58, y - 30), (x - 26, y - 54), (x + 20, y - 54), (x + 47, y - 42, 1), (x + 43, y - 22, 1), (x + 57, y - 8), (x + 46, y + 9, 1), (x + 52, y + 26), (x + 34, y + 45), (x - 10, y + 52), (x - 52, y + 34)), PAW)
    for dy in (-22, 9):
        t.line([(x + 6, y + dy - 2), (x + 46, y + dy)], [4, 7])


def brush(t, at, lean, drip=True):
    """A flat broad brush for wall paper: straight bristles, paste on the lower half of them, one long drip."""
    T = lambda p: turned(np.array(p, float), lean, to=at)
    t.lay(T(C((-15, 92), (15, 92), (17, 60), (13, 0), (14, -140), (30, -176, 1), (-30, -176, 1), (-14, -140), (-13, 0), (-17, 60))), WOOD)
    hair = np.array([(-84, -232), (84, -232), (92, -290), (100, -340), (84, -334), (78, -354), (54, -342), (40, -362), (20, -346), (2, -358), (-22, -344), (-44, -364), (-58, -346), (-80, -358), (-86, -336), (-102, -342), (-94, -290)])
    # The drip hangs straight down, whatever the brush does.
    a, b = T([(96, -326)])[0], T([(88, -262)])[0]
    if drip:
        t.lay(C((a[0] - 24, a[1] - 6), (a[0] + 6, a[1] - 14), (a[0] + 15, a[1] + 20), (b[0] + 24, b[1] + 26), (b[0] + 26, b[1] + 62), (b[0] + 10, b[1] + 78), (b[0] - 6, b[1] + 62), (b[0] - 2, b[1] + 20), (a[0] - 26, a[1] + 30)), PASTE)
    t.lay(T(hair), SAND)
    keep = t.cover(T(hair))
    # One mass of hair: its shadow side, two places where it parts, and the paste it was dipped in.
    t.plane(T(np.array([(-120, -220), (-46, -220), (-60, -300), (-52, -380), (-120, -380)])), (.78, .68, .70), inside=keep)
    t.lay(T(C((-120, -390, 1), (120, -390, 1), (120, -276, 1), (92, -262), (66, -290), (34, -300), (10, -278), (-14, -270), (-34, -298), (-70, -304), (-120, -290, 1))), PASTE, inside=keep)
    for x, y in ((-24, -262), (44, -268)):
        t.line(T([(x, -240), (x * 1.06, y)]), [7, 2], "a9764e", inside=keep)
    t.lay(T(np.array([(-90, -168), (90, -168), (90, -196), (-90, -196)])), WOOD)
    t.lay(T(np.array([(-88, -194), (88, -194), (90, -244), (-90, -244)])), IRON)
    for x in (-58, 0, 58):
        t.lay(T(oval(x, -219, 7, 7)), HOLE)


OAK, OAKLIT, OAKDIM = "9a5c34", "bd7a48", "6d3f26"     # the box: its front, its lid and the side towards the lamp, its inside


def toybox(t, T, open_=False, strap=False):
    """His second weapon: a jack-in-the-box, seen a little from above and from its right. (0, 0): the middle of its front's lower edge; `T`: where that is put."""
    P = lambda *q: T(np.array(q, float))
    G = lambda *q: T(C(*q))
    edge = lambda *q: t.lay([strip(P(a, b), [4.6, 4.6], 4) for a, b in zip(q, q[1:])], HOLE, inside=t.a.copy(), keep=True)     # a fold of the wood, straight from corner to corner
    # The lid thrown back, its inside to us.
    if open_:
        t.lay(P((-62, -214), (154, -214), (176, -356), (-34, -356)), OAKLIT)
        t.lay(P((-62, -214), (154, -214), (173, -336), (-37, -336)), OAKDIM)
        t.lay(P((-32, -236), (130, -236), (143, -318), (-19, -318)), DEEP)
        edge((-37, -336), (173, -336))
    t.lay(P((100, 0), (146, -54), (146, -222), (100, -168)), OAKLIT)
    t.lay(P((-100, 0), (100, 0), (100, -168), (-100, -168)), OAK)
    edge((100, -2), (100, -168))
    panel = P((-84, -16), (84, -16), (84, -150), (-84, -150))
    t.lay(panel, CREAM)
    keep = t.cover(panel)
    for x, c in ((-56, PINK), (0, VIOLET), (56, PINK)):
        t.lay(P((x, -14), (x + 29, -83), (x, -152), (x - 29, -83)), c, inside=keep)
    if open_:
        t.lay(P((-108, -154), (108, -154), (108, -178), (-108, -178)), OAK)
        t.lay(P((108, -154), (156, -210), (156, -234), (108, -178)), OAK)
        t.lay(P((-108, -178), (108, -178), (156, -234), (-60, -234)), OAKLIT)
        t.lay(P((-78, -187), (96, -187), (126, -225), (-46, -225)), HOLE)
        t.lay(P((-56, -213), (117, -213), (127, -226), (-45, -226)), NIGHT)
        edge((-108, -178), (108, -178), (156, -234))
        edge((108, -178), (108, -154))
    else:
        # A tuft of his mane is caught under the lid.
        t.lay(P((-26, -160), (-44, -112), (-60, -138), (-80, -88), (-92, -134), (-126, -88), (-120, -134), (-152, -124), (-108, -176)), VIOLET)
        t.lay(P((108, -164), (156, -218), (156, -252), (108, -198)), OAK)
        t.lay(P((-108, -198), (108, -198), (156, -252), (-60, -252)), OAKLIT)
        t.lay(P((-108, -164), (108, -164), (108, -198), (-108, -198)), OAK)
        edge((-108, -164), (108, -164), (156, -218))
        edge((-108, -198), (108, -198), (156, -252))
        edge((108, -198), (108, -164))
    if strap:
        t.lay(T(strip([(-34, -218), (-26, -286), (24, -350), (74, -286), (82, -218)], [26, 24, 22, 24, 26])), DEEP)
    # The crank: out of the side, and a knob to turn it by.
    x, y = 123, -98
    t.lay([T(oval(x, y, 21, 25)), P((x, y - 14), (146, y - 14), (146, y + 14), (x, y + 14))], HOLE)
    t.lay(T(oval(x, y, 15, 19)), IRON)
    t.lay(T(strip([(x, y), (x + 54, y)], [18, 18], 2)), IRON)
    t.lay(T(strip([(x + 50, y - 9), (x + 50, y + 50)], [18, 18], 2)), IRON)
    t.lay(T(oval(x + 50, y + 58, 20, 22)), PINK)


FIST2, ELBOW2, HANG = (882, 594), (530, 736), .88
BOXED = (lambda p: turned(np.asarray(p, float)[:, :2], -5, at=(24, -346), size=HANG, to=FIST2))      # it hangs from his fist by its strap
BOX_MID = tuple(BOXED([(20, -112)])[0])
BOX_TIP = tuple(BOXED([(24, -236)])[0])


def arm_box(t):
    """The same arm, held out a little farther, and the box hangs from his fist like a lantern."""
    toybox(t, BOXED, strap=True)
    limb(t, ELBOW2, FIST2)


def mane(t):
    """One mantle of stiff dark hair from the back of his head down to the coat; the mask sits before it."""
    t.lay(np.concatenate([curve(tufts([(262, 700), (196, 610), (176, 500), (182, 390), (214, 270)], 5, 58, -.75, (.6, .9, 1.1)), 6, closed=False),
                          curve([(214, 270), (400, 300), (560, 480), (560, 600), (470, 610), (380, 600), (320, 640), (262, 700)], 8, closed=False)]), VIOLET)
    t.plane(np.concatenate([curve(tufts([(318, 690), (262, 600), (240, 490), (246, 380)], 4, 40, -.75), 6, closed=False), np.array([(700, 300), (700, 700)])]), (.72, .68, .78))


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


def head(t, wide=False, small=False):
    """The mask: one carved board with a thick edge, worn before the mane, and it laughs. `wide`: with its mouth torn open and its eyes squeezed shut; `small`: only the teeth
    that are still seen when he is drawn small."""
    ear(t, 602, 128, 66, 92, 14)
    front = [(440, 120), (540, 128), (612, 164), (664, 232), (724, 290), (800, 330), (846, 376), (850, 430), (818, 492), (744, 548), (640, 590), (520, 602)]
    if wide:
        front = [*front[:7], (852, 430), (838, 500), (832, 580), (806, 664), (742, 712), (640, 712), (520, 668)]
    skull = C(*front, *BACK[::-1])
    ear(t, 268, 172, 96, 110, -30, True)
    t.lay(C(*[(x, y) for x, y in front[:1]], (520, 180), (520, 560), (500, 594), *[(x - 34, y + 13) for x, y in BACK[::-1]]), EDGE)
    t.lay(skull, PINK)
    keep = t.cover(skull)
    # Planes: the side of the mask in the shade, the brow in the light.
    t.plane(C((180, 120), (356, 150), (322, 250), (316, 350), (344, 470), (450, 560), (640, 640), (200, 640)), inside=keep)
    t.plane(C((400, 90), (470, 150, 1), (560, 190), (610, 260), (700, 330, 1), (760, 300), (640, 120)), .22, inside=keep)
    # The muzzle: long, broad and dark. The dark ends in a bow round it, where the snout grows out of the face.
    muzzle = C((640, 318, 1), (700, 292), (780, 300), (880, 360), (880, 460), (800, 560), (660, 620), (560, 640, 1), (532, 580), (524, 500), (542, 424), (584, 360))
    if wide:
        muzzle = C((640, 318, 1), (700, 292), (780, 300), (900, 360), (900, 600), (840, 740), (640, 760, 1), (572, 660), (530, 540), (542, 424), (584, 360))
    t.lay(muzzle, NIGHT, inside=keep)
    t.lay(C((636, 392, 1), (668, 336), (730, 312), (790, 328), (770, 366), (720, 384)), VIOLET, inside=keep)
    # The grin: from under the nose right up his cheek.
    mouth = C((826, 428, 1), (770, 456), (680, 470), (580, 466), (480, 436), (396, 384), (344, 316, 1), (332, 384), (366, 466), (450, 532), (560, 564), (690, 554), (780, 508))
    if wide:
        mouth = C((826, 434, 1), (770, 456), (680, 470), (580, 466), (480, 436), (396, 384), (344, 316, 1), (340, 400), (384, 500), (460, 586), (570, 648), (690, 664), (768, 632), (806, 550))
    t.lay(mouth, HOLE)
    m = (~grown(t.cover(mouth) < .5, 7 * t.k)).astype(np.float32)
    teeth(t, [(334, 316), (396, 384), (480, 436), (580, 466), (680, 470), (770, 456), (830, 426)], [(326, 392), (372, 446), (458, 494), (570, 524), (680, 524), (770, 496), (826, 446)], 9, m, gaps=(0, 7, 8) if small else (), gold=6, sharp=(1, 7, 8))
    if wide:
        t.lay(C((470, 640), (492, 566), (560, 540), (640, 566), (700, 548), (764, 580), (780, 680), (600, 720)), ROSE, inside=m)
        t.line([(632, 572), (650, 612), (654, 640)], [5, 8, 3], DEEP, inside=m)
    low = [[(400, 536), (470, 612), (575, 664), (690, 680), (784, 640)], [(424, 496), (494, 566), (590, 618), (690, 632), (764, 594)]] if wide else [
        [(350, 486), (440, 542), (560, 578), (690, 566), (800, 510)], [(350, 446), (430, 486), (550, 526), (680, 534), (800, 482)]]
    if not small:
        teeth(t, *low, 8, m, gaps=(5, 6), jag=-.05, seed=8)
    t.line([(312, 336), (330, 306), (368, 298)], [4, 11, 4])
    # The nose.
    t.lay(C((776, 338, 1), (812, 316), (850, 332), (872, 372), (852, 408), (812, 404), (786, 378)), HOLE)
    t.plane(C((806, 336), (834, 330), (852, 350), (826, 352)), .42)
    if wide:
        # Squeezed shut: two folds that run together, one in each eye, towards the nose.
        t.lay([wedge((400, 218), (558, 272), 36), wedge((414, 322), (558, 272), 32), oval(556, 272, 16, 17)], HOLE, inside=keep)
        t.lay([wedge((656, 222), (602, 262), 26), wedge((688, 300), (602, 262), 22), oval(604, 262, 11, 13)], HOLE, inside=keep)
    else:
        # Eyes shut with laughing: two arcs cut into the wood.
        t.lay(arc([(396, 304), (420, 246), (476, 216), (534, 240), (566, 300)], 30), HOLE)
        t.lay(arc([(606, 270), (622, 240), (652, 234), (680, 254), (694, 286)], 20), HOLE)
    for x, y, rx, ry, a in ((430, 172, 22, 15, -26), (482, 152, 14, 10, 0), (384, 214, 13, 17, 30)):
        t.lay(turned(oval(0, 0, rx, ry, wob=.12, seed=int(x)), a, to=(x, y)), DEEP, inside=keep)


def wedge(a, b, wide):
    """One fold of an eye pressed shut: a point at `a`, thickest shortly before `b`, round there."""
    a, b = np.array(a, float), np.array(b, float)
    d = (b - a) / np.linalg.norm(b - a)
    n = np.array([-d[1], d[0]])
    bow = (a + b) / 2 + n * (6 if n[1] * (a[1] - b[1]) > 0 else -6)
    return strip([tuple(a), tuple(bow), tuple(b)], [3, wide * .8, wide])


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
    snout = C((86, -62), (160, -56), (232, -34), (262, 14), (246, 78), (176, 124), (96, 136, 1), (70, 74), (62, 4))
    ear_ = curve([(-176, -78), (-232, -130), (-226, -206), (-164, -238, 1), (-150, -190, 1), (-122, -202, 1), (-112, -164, 1), (-78, -160, 1), (-70, -122), (-110, -80)], 10)
    crest_ = np.array([(-72, -118), (-22, -252), (14, -170), (54, -230), (56, -150), (98, -176), (72, -84)])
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


def rounded(p):
    """A sheet of 640 x 640 laid round a barrel of a body: its edges bow outwards, what is near them is pressed together."""
    p = np.asarray(p, float)
    n = np.maximum(1, np.ceil(np.linalg.norm(np.roll(p, -1, 0) - p, axis=1) / 14)).astype(int)
    p = np.concatenate([a + (b - a) * (np.arange(m) / m)[:, None] for a, b, m in zip(p, np.roll(p, -1, 0), n)])
    u, v = (p[:, 0] - 320) / 285 * .92, (p[:, 1] - 310) / 240 * .86
    return np.stack([320 + 285 / .82 * np.sin(u) * np.cos(v * .50), 310 + 240 / .80 * np.sin(v) * np.cos(u * .56)], 1)


def face(px=400, flip=False, on=False):
    """What he pastes on them: a sheet of paper torn off by hand, his face painted on it, paste running out under it, one corner coming off.
    `flip`: he looks to the left on it; `on`: it lies round somebody's side, whose shadow side darkens it too."""
    k = 1.6
    bow = rounded if on else (lambda p: p)
    M = (lambda p: np.array([640, 0]) + bow(np.array(p, float)[:, :2]) * (-1, 1)) if flip else (lambda p: bow(np.array(p, float)[:, :2]))
    t = Sheet(640, 640, k=k)
    # Paste: under the lower edge it runs down, at the upper one the brush went over.
    t.lay([M(C((x - w, 470), (x + w, 470), (x + w * .9, y - w), (x + w * .6, y), (x, y + w * .5), (x - w * .8, y - 4), (x - w * .8, y - 40))) for x, y, w in ((150, 588, 17), (232, 556, 13), (404, 604, 19), (470, 566, 12))], PASTE)
    t.lay(M(np.array([(36, 100), (180, 58), (330, 70), (300, 110), (90, 150), (54, 200), (24, 190)])), PASTE)
    if on:      # the brush went over more than the sheet covers: under two of its edges, and where the corner came off
        t.lay(M(C((420, 60), (520, 48), (612, 70), (640, 180), (622, 300), (596, 330), (560, 200), (440, 120))), PASTE)
        t.lay(M(C((30, 420), (24, 520), (60, 566), (180, 552), (320, 556), (460, 548), (480, 500), (300, 480), (100, 440))), PASTE)
    paper = ragged([(56, 108), (470, 78), (598, 210), (590, 512), (330, 524), (44, 536)], 26, 8, 3)
    inner = ragged([(74, 126), (462, 96), (580, 214), (572, 494), (330, 506), (62, 516)], 30, 7, 8)
    if on:
        t.lay(grownpoly(M(paper), 5), HOLE)
    t.lay(M(paper), "fff8e8")
    keep = t.cover(M(paper))
    t.lay(M(inner), SHEET, keep=True)
    # It was folded once: one half lies in the shade.
    t.plane(M(np.array([(0, 0), (300, 0), (316, 640), (0, 640)])), (.93, .90, .93), inside=keep)
    draw = Sheet(640, 640, k=k)
    visage(draw, lambda p: M(turned(np.array([q[:2] for q in p], float) * (.88 if on else .97), -4, to=(298, 326) if on else (302, 318))))
    im = t.done(5, 6, side=9, shade=.16)
    d = draw.picture()
    d.putalpha(Image.fromarray((np.asarray(d, np.float32)[..., 3] * keep).astype(np.uint8)))
    im.alpha_composite(d)
    if on:
        # His round side turns away from the lamp: a bow of shade along the lower and the back edge.
        m = keep * (1 - t.cover(M(oval(236 if flip else 404, 214, 336, 292))))
        q = np.asarray(im, np.float32).copy()
        q[..., :3] *= 1 - m[..., None] * (1 - np.array((.66, .60, .74), np.float32))
        im = Image.fromarray(q.astype(np.uint8), "RGBA")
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
                    t.way = (.89, 440, 560, 4, -16, 0)
                globals()[p](t)
            KEPT[p, k] = t.done(4 if p == "papers" else 6, pin=(*SHOULDER, 74, *ELBOW) if p == "arm" else None)
        im = KEPT[p, k]
        turn, x, y = pose.get("head" if p == "crest" else p, 0), *((440, 560) if p in ("head", "crest") else SHOULDER)
        if turn:
            im = im.convert("RGBa").rotate(-turn, Image.BICUBIC, center=(x * k, y * k)).convert("RGBA")
        out.alpha_composite(im)
    return out


# --- bent double: the same hero, when it has worked --------------------------------------------------------------------

def bent_tail(t):
    t.lay(strip([(300, 800), (206, 800), (138, 742), (124, 660)], [56, 60, 58, 50]), PINK)
    t.lay(np.concatenate([curve(tufts([(96, 690), (54, 610), (70, 520), (150, 470)], 4, 38, .5, (.7, 1.1)), 5, closed=False),
                          curve([(150, 470), (196, 540), (190, 630), (158, 690), (96, 690)], 6, closed=False)]), VIOLET)


def bent_leg(t, far=False):
    """Knees knocking together, feet apart."""
    way, x = ([(480, 800), (508, 874), (566, 950)], 566) if far else ([(340, 800), (368, 884), (290, 950)], 290)
    t.lay(strip(way, [112, 100, 82]), PINK)
    t.lay(C((x - 48, 926, 1), (x + 38, 922, 1), (x + 76, 946), (x + 92, 976), (x + 86, 1000, 1), (x - 50, 1000, 1)), PAW)
    for dx in (42, 66):
        t.line([(x + dx, 972), (x + dx + 3, 1000)], [5, 7])
    if far:
        t.plane([np.array([(400, 780), (700, 780), (700, 1010), (400, 1010)])], (.76, .70, .82))


def bent_body(t):
    coat = np.concatenate([curve([(212, 838), (206, 740), (256, 640), (366, 580), (500, 566), (620, 620), (664, 720), (628, 800), (590, 858)], 10, closed=False),
                           np.array([(544, 914), (494, 850), (436, 920), (380, 850), (314, 906), (278, 832)])])
    t.lay(coat, PLUM)
    keep = t.cover(coat)
    t.plane(C((180, 600), (290, 600), (300, 730), (420, 830), (560, 870), (560, 960), (180, 940)), inside=keep)
    t.lay(strip([(196, 730), (300, 752), (440, 796), (640, 806)], [48] * 4), HOLE, inside=t.a.copy())


def bent_mane(t):
    t.lay(np.concatenate([curve(tufts([(250, 730), (236, 620), (300, 510), (400, 420), (520, 340)], 5, 66, -.55, (.7, 1, 1.1)), 6, closed=False),
                          curve([(520, 340), (680, 420), (700, 620), (560, 690), (420, 640), (330, 660), (250, 730)], 8, closed=False)]), VIOLET)


def bent_far(t):
    """His left arm points at the one who gets it."""
    up, fore = strip([(600, 740), (690, 800), (780, 836)], [88, 88, 84]), strip([(770, 834), (860, 850), (950, 838)], [76, 72, 60])
    t.lay(fore, PINK)
    t.lay(up, PLUM)
    t.lay(turned(np.array([(-15, -52), (15, -50), (15, 50), (-15, 52)]), 14, to=(790, 838)), VIOLET)
    t.plane([fore, up], (.76, .70, .82))
    x, y = 972, 836
    t.lay(C((x - 36, y - 32), (x + 4, y - 46), (x + 34, y - 38), (x + 110, y - 42), (x + 124, y - 26), (x + 108, y - 12), (x + 44, y - 8, 1), (x + 50, y + 8), (x + 34, y + 20, 1), (x + 36, y + 36), (x + 6, y + 46), (x - 34, y + 30)), PAW)
    t.line([(x + 4, y - 6), (x + 44, y - 9)], [4, 7])
    t.line([(x, y + 20), (x + 34, y + 20)], [4, 6])


def bent_near(t):
    """His right one holds his belly."""
    fore = [strip([(372, 836), (464, 862), (560, 822)], [98, 92, 74]), oval(372, 836, 50, 50)]
    t.lay(fore, PINK)
    keep = t.cover(fore)
    for x, y, rx, ry in ((452, 872, 18, 13), (508, 838, 12, 9)):
        t.lay(oval(x, y, rx, ry, wob=.1, seed=int(x)), DEEP, inside=keep)
    t.lay([strip([(440, 676), (384, 752), (368, 826)], [116, 114, 108]), oval(440, 676, 58, 58)], PLUM)
    t.lay(turned(np.array([(-62, -17), (62, -16), (60, 17), (-62, 16)]), -4, to=(376, 832)), VIOLET)
    x, y = 592, 800
    t.lay(C((x - 48, y - 12), (x - 26, y - 44), (x + 8, y - 60), (x + 28, y - 52), (x + 24, y - 34, 1), (x + 50, y - 36), (x + 58, y - 20), (x + 38, y - 8, 1), (x + 60, y), (x + 60, y + 18), (x + 34, y + 20, 1), (x + 42, y + 36), (x + 26, y + 48),
            (x - 14, y + 48), (x - 44, y + 36)), PAW)
    for dy, a in ((-33, 0), (-8, 4), (20, 0)):
        t.line([(x + a - 2, y + dy + 4), (x + a + 32, y + dy)], [4, 7])


def drop(x, y, size, turn=0):
    """A tear, its point at the top."""
    return turned(np.array(C((0, -1.5, 1), (.62, -.1), (.78, .55), (0, 1.1), (-.78, .55), (-.62, -.1)))[:, :2] * size, turn, to=(x, y))


def bent_head(t):
    head(t, True)
    t.lay(drop(530, 352, 40, -6), TEAR)
    t.lay([drop(728, 176, 42, 38), drop(832, 236, 32, 62)], TEAR)


BENT = ("bent_tail", "bent_far", "far_leg", "near_leg", "bent_body", "bent_mane", "crest", "bent_head", "bent_near")


def laughing(k=1.5, size=(1200, 1200)):
    """Bent double with laughter, his soles at y = 1000 as before."""
    out = Image.new("RGBA", (round(size[0] * k), round(size[1] * k)))
    for p in BENT:
        t = Sheet(*size, k=k)
        if p.endswith("leg"):
            bent_leg(t, p == "far_leg")
        else:
            if p in ("crest", "bent_head"):
                t.way = (.89, 440, 560, 150, 128, -8)
            globals()[p](t)
        out.alpha_composite(t.done(6, pin=(440, 676, 74, 368, 826) if p == "bent_near" else None))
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


# --- for the game: his pieces loose on one sheet, his two weapons, and what of his lies on the road ----------------------

def one(t, wide=6, way=None, **how):
    """A table as a picture of 1 px a design px."""
    im = t.done(wide, **how)
    return im.convert("RGBa").resize((round(im.width / t.k), round(im.height / t.k)), Image.LANCZOS).convert("RGBA")


def piece(names, arm_=None):
    """Some of his pieces as one, on the table all of them share (his soles at y = 1000)."""
    out = None
    for p in names:
        t = Sheet(1200, 1200, k=2)
        if p in ("head", "crest", "laugh"):
            t.way = (.89, *NECK, 4, -16, 0)
        if p.endswith("leg"):
            leg(t, *((FARHIP[0], True) if p == "far_leg" else (NEARHIP[0],)))
        else:
            globals()[p](t)
        im = one(t, 4 if p == "papers" else 6, pin=(*SHOULDER, 74, *ELBOW) if p == "arm" else (*SHOULDER, 74, *ELBOW2) if p == "arm_box" else None)
        out = im if out is None else Image.alpha_composite(out, im)
    return out


def laugh(t):
    """His head while they beat each other up: the mouth torn open, the eyes shut, one tear."""
    head(t, True)
    t.lay(drop(520, 372, 44, -6), TEAR)


NECK, HIPS, NEARHIP, FARHIP, TAILPIN, FARSHOULDER = (440, 560), (457, 770), (366, HIP), (548, HIP), (322, 838), (600, 620)
LOOSE = {"body": (("arm_far", "body", "papers", "hand_far"), HIPS), "head": (("mane", "crest", "head"), NECK), "arm": (("arm",), SHOULDER), "leg": (("near_leg",), NEARHIP),
         "farLeg": (("far_leg",), FARHIP), "back": (("tail",), TAILPIN), "laugh": (("mane", "crest", "laugh"), NECK)}
AIR = 24


def solid(im):
    return im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()


def sheets():
    """hero_hyena and hero_hyena_box, and both entries in heroes.json. The arm lies last, so all other pieces have the same place on both."""
    from climb_heroes import bled
    from climb_measure import measure
    book = json.loads(BOOK.read_text(encoding="utf-8"))
    cut = {}
    for n, (names, _) in LOOSE.items():
        im = piece(names)
        cut[n] = im, solid(im)
    im = piece(("arm_box",))
    arms = {"hyena": (cut["arm"], BRUSH_TIP, BRUSH_MID), "hyena_box": ((im, solid(im)), BOX_TIP, BOX_MID)}
    size = lambda b: (b[2] - b[0], b[3] - b[1])
    # Both heads, beside them the tail over the two legs; under them the body and the arm.
    spot, x = {}, AIR
    for n in ("head", "laugh"):
        spot[n] = x, AIR
        x += size(cut[n][1])[0] + AIR
    spot["back"] = x, AIR
    y = AIR + size(cut["back"][1])[1] + AIR
    for n in ("leg", "farLeg"):
        spot[n] = x, y
        x += size(cut[n][1])[0] + AIR
    y = AIR + max(size(cut[n][1])[1] for n in ("head", "laugh")) + AIR
    spot["body"] = AIR, y
    spot["arm"] = AIR + size(cut["body"][1])[0] + AIR, y
    for key, (arm_, tip, mid) in arms.items():
        cut["arm"] = arm_
        W = max(spot[n][0] + size(cut[n][1])[0] for n in cut) + AIR
        H = max(spot[n][1] + size(cut[n][1])[1] for n in cut) + AIR
        W, H = -(-W // 4) * 4, -(-H // 4) * 4
        sheet = Image.new("RGBA", (W, H))
        e = {"w": W, "h": H, "tall": 1000}
        for n, (_, pin) in LOOSE.items():
            im, b = cut[n]
            sheet.paste(im.crop(b), spot[n])
            on = lambda p: [round(p[0] - b[0] + spot[n][0]), round(p[1] - b[1] + spot[n][1])]
            e[n] = {"rect": [*spot[n], *size(b)], "pin": on(pin)}
            if n == "body":
                e[n].update(neck=on(NECK), shoulder=on(SHOULDER), farShoulder=on(FARSHOULDER), hip=on(NEARHIP), farHip=on(FARHIP), tail=on(TAILPIN))
            if n == "arm":
                e[n].update(tip=on(tip), middle=on(mid))
            if n in ("leg", "farLeg"):
                a = np.asarray(im.crop(b).getchannel("A")) > 128
                low = int(np.nonzero(a.any(1))[0].max())
                xs = np.nonzero(a[low - 30:low + 1].any(0))[0]
                e[n]["sole"] = [round((xs.min() + xs.max()) / 2) + spot[n][0], low + 1 + spot[n][1]]
        book[key] = measure(e, sheet)
        bled(sheet, 6).save(ART / f"hero_{key}@2x.webp", lossless=True, quality=80, method=6, exact=True)
        print(f"hero_{key}: {W} x {H}, " + ", ".join(f"{n} {e[n]['rect'][2]} x {e[n]['rect'][3]}" for n in LOOSE))
    out = []
    for n, e in book.items():      # as climb_weapons.py writes it: a line for each piece
        first = ", ".join(f'"{k}": {e[k]}' for k in ("w", "h", "tall"))
        out.append(f'  "{n}": {{ {first},\n' + ",\n".join(f'    "{k}": {json.dumps(v)}' for k, v in e.items() if isinstance(v, dict)) + " }")
    BOOK.write_text("{\n" + ",\n".join(out) + "\n}\n", encoding="utf-8", newline="\r\n")


def spring(t):
    """The spring in his box, 90 x 240: four turns of thick wire, what is behind darker. It may be drawn long or short."""
    turns, wire = 4, 23
    way = lambda u: (46 + 30 * math.cos(u), 218 - 192 * u / (2 * math.pi * turns) + 4 * math.sin(u))
    for front in (False, True):
        for i in range(turns * 2):
            if (i % 2 == 0) == front:
                t.lay(strip([way(math.pi * (i + v)) for v in np.linspace(-.03, 1.03, 11)], [wire] * 2, 6), "d8d3e0" if front else "77718a")


def puppet(t):
    """His head on that spring: the laughing one with his crest, and a frill round the neck. Drawn at .41 of his own size, the ink as thick as on the box."""
    t.way = (.41, 500, 700, 0, -396, 0)      # his neck in the middle of the picture
    n, x, y = 9, 500, 716
    for row, (rx, ry, up) in enumerate(((262, 122, 6), (206, 84, -30))):
        for i in range(n):
            a, b = (math.pi * (1.10 - 1.20 * (i + d) / n) for d in (0, 1))
            at = lambda g, k: (x + rx * k * math.cos(g), y + up + ry * k * math.sin(g))
            t.lay(np.array([(x, y + up - 30), at(a, .94), at((a + b) / 2, 1.16), at(b, .94)]), (CREAM, PINK)[(i + row) % 2])
    crest(t)
    head(t, True, True)
    t.lay(drop(520, 378, 54, -6), TEAR)


def put_in(im, w, h, foot=None):
    """In the middle of a picture so big; `foot`: px under it."""
    im = im.crop(solid(im))
    out = Image.new("RGBA", (w, h))
    out.paste(im, ((w - im.width) // 2, (h - im.height) // 2 if foot is None else h - foot - im.height))
    return out


def kept(name, im):
    from climb_heroes import bled
    bled(im, 6).save(ART / f"{name}@2x.webp", lossless=True, quality=80, method=6, exact=True)
    print(f"{name}: {im.width} x {im.height}, drawn in {im.getbbox()}")


def weapons():
    """Each weapon by itself, 488 px high, its ink as wide as on the twelve others (climb_weapons.py, alone)."""
    fine = dict(wide=4.5, edge=4.5, side=12, lit=5)
    t = Sheet(700, 700, k=2)
    t.way = (1.06, 0, 0, 300, 500, 0)
    brush(t, (0, 0), 22)
    im = one(t, **fine)
    kept("weapon_brush", put_in(im, -(-(solid(im)[2] - solid(im)[0] + 8) // 4) * 4, 488))
    t = Sheet(700, 700, k=2)
    toybox(t, lambda p: turned(np.asarray(p, float)[:, :2], -4, size=1.28, to=(320, 560)), strap=True)
    im = one(t, **fine)
    kept("weapon_box", put_in(im, -(-(solid(im)[2] - solid(im)[0] + 8) // 4) * 4, 488))


# The box on the road, shut and open, in pictures of one size with the box in the same place: the middle of its front's lower edge is at BOX_FOOT.
BOX_PIC, BOX_FOOT = (364, 376), (159, 368)


def road():
    """What of his flies and lies on the road by itself."""
    kept("road_face", face(420))
    for name, open_ in (("road_box", False), ("road_box_open", True)):
        t = Sheet(*BOX_PIC, k=2)
        toybox(t, lambda p: np.asarray(p, float)[:, :2] + BOX_FOOT, open_)
        kept(name, one(t, 5.5, edge=6, side=13, lit=6))
    t = Sheet(92, 244, k=3)
    spring(t)
    kept("road_box_spring", one(t, 4, edge=4.5, side=0, shade=0, lit=3))
    t = Sheet(1000, 380, k=3)
    puppet(t)
    kept("road_box_head", one(t, 5, edge=6, side=9, lit=5).crop((328, 0, 672, 380)))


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


def puff(on, x, y, size, seed=1, way=-90):
    """The same dust with the ink round it that everything else has."""
    im = Image.new("RGBA", on.size)
    dust(im, x, y, size, seed, way)
    on.alpha_composite(rimmed_on(im, 3))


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


def small(kind, mouth=False, legs=(), dazed=False):
    """A Sprout or a Tadpole as the game has it, on a bigger table. `mouth`: torn wide open, to bite; `dazed`: its eyes two crosses; `legs`: its own short legs thrown out, each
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
    if dazed:
        t = Sheet(*on.size, k=1)
        for x, y, r in ((92, 484, 58), (284, 484, 82)):
            t.lay(oval(x + a + r * .2, y + a - r * .3, r * 1.4, r * 1.3), skin, inside=(np.asarray(im.getchannel("A").crop((-a, -a, im.width + a, im.height + a)), np.float32) / 255 > .5) * 1.0)
            t.lay(oval(x + a, y + a, r + 10, r + 10), "1a1322")
            t.lay(oval(x + a, y + a, r, r), "fff3da")
            t.lay([turned(np.array([(-r * .8, -13), (r * .8, -13), (r * .8, 13), (-r * .8, 13)]), g, to=(x + a, y + a)) for g in (75, -15)], "1a1322")
        on.alpha_composite(t.picture())
    return on


def dropped():
    """His brush as it lies on the ground, in a splash of its paste."""
    t = Sheet(700, 420, k=1.5)
    t.lay(C((330, 250), (396, 214), (470, 226), (560, 196), (640, 240), (690, 270), (640, 320), (560, 312), (500, 344), (420, 316), (350, 306)), PASTE)
    t.plane(C((330, 262), (420, 296), (500, 316), (560, 290), (690, 280), (640, 330), (480, 356), (340, 320)), (.80, .84, .88), inside=t.cover(np.array([(0, 0), (700, 0), (700, 420), (0, 420)])))
    b = Sheet(700, 420, k=1.5)
    brush(b, (190, 232), 96, drip=False)
    im = t.done()
    im.alpha_composite(b.done())
    return im


def sheet_down():
    """One of his papers on the ground, seen from the side."""
    t = Sheet(400, 300, k=2)
    G = lambda p: (turned(np.array([q[:2] for q in p], float), -14) * (1, .52)) @ np.array([[1, 0], [-.35, 1]]) + (200, 150)
    p = np.array([(-150, -170), (146, -166), (152, 6), (144, 166), (-60, 160), (-154, 170), (-146, 10)])
    t.lay(G(p), SHEET)
    visage(t, lambda p: G(np.array([q[:2] for q in p], float) * .56 + (-14, 0)), small=True)
    return t.done(4)


def grownpoly(p, d):
    from climb_cut import wider
    a = np.roll(p, -1, 0) - p
    way = np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1])
    return wider(p if way > 0 else p[::-1], d) if len(a) else p


def reared(t):
    """The Boar pulled off his feet: up on his hind legs, the forelegs in the air, the mouth torn open. His own shapes (climb_foes.py, boar), put anew."""
    from climb_foes import Put, along, blob, horn, eye, tufts, TAN
    S, R, K = ["2e3850", "435271", "5f7294", "8799b7"], ["6e2434", "a8413f"], "2a2138"
    P = Put(t, on_body)
    H = Put(t, on_head)

    def leg(part, hip, foot, c, w=1.0, flat=False):
        """From the hip to the hoof, however it is thrown. `flat`: the hoof stands on the ground."""
        t.part = part
        hip, foot = np.array(hip, float), np.array(foot, float)
        d = foot - hip
        turn, top = math.degrees(math.atan2(d[1], d[0])) - 90, np.linalg.norm(d) + 40
        L = lambda p: turned(np.array(p, float), turn, to=foot)
        t.lay(L(blob([(-46 * w, 44 - top), (-24 * w, 6 - top), (24 * w, 6 - top), (46 * w, 44 - top), (36 * w, -72), (25, -20, 1), (-25, -20, 1), (-36 * w, -72)])), S[c])
        t.lay(turned(np.array([(-27, -30), (27, -30), (35, 0), (6, 0), (1, -16), (-4, 0), (-33, 0)], float), 0 if flat else turn, to=foot), K, shade=.36, drop=2)
    leg("far hind leg", (250, 300), (318, 462), 0, 1.1, True)
    leg("far fore leg", (500, 206), (640, 268), 0, 1.0)
    t.part = "tail"
    t.lay(strip([tuple(on_body([(92, 240)])[0]), (18, 290), TAIL], [24, 15, 12]), S[1])
    t.part = "body"
    q, _, _ = along([(84, 226), (128, 164), (226, 122), (346, 92), (466, 74), (566, 104)])
    d = np.gradient(q, axis=0)
    for n, L, c, off in ((10, 112, R[0], .0), (9, 90, R[1], .05)):
        ps = []
        for i in range(n):
            u = (i + .5) / n * .95 + off
            j = int(min(u, 1) * (len(q) - 1))
            k = .40 + .72 * min(1, u * 1.15)
            ps.append(turned(curve([(-32 * k, 26, 1), (-24 * k, -L * k * .38), (-14 * k, -L * k, 1), (14 * k, -L * k * .36), (32 * k, 26, 1)], 6), math.degrees(math.atan2(d[j][1], d[j][0])) - 10, to=q[j]))
        P.lay(ps, c)
    P.lay(blob([(70, 290), (84, 214), (138, 156), (232, 122), (350, 94), (470, 76), (566, 108), (614, 196), (606, 290), (548, 366), (430, 396), (300, 392), (180, 386), (92, 350)]), S[1])
    P.lay(blob([(84, 318)] + tufts([(120, 312), (260, 322), (400, 322), (520, 308)], 7, 20, .30) + [(560, 322), (548, 366), (430, 396), (300, 392), (180, 386), (92, 350)]), S[0], shade=0)
    P.lay(blob([(508, 84), (578, 128), (610, 214), (596, 300), (530, 360)] + tufts([(452, 384), (356, 352), (300, 268), (306, 184), (372, 104)], 6, 40, .30)), S[2])
    leg("near hind leg", (146, 300), (62, 470), 1, 1.38, True)
    leg("near fore leg", (420, 238), (520, 414), 2, 1.18)
    t.part = "head"
    # The far ear, pulled long by the one who hangs on it.
    H.lay(strip([(608, 172), (656, 126), (700, 98), EAR], [104, 88, 58, 34]), S[1])
    H.lay(strip([(628, 158), (664, 124), (704, 98), (728, 86)], [44, 44, 28, 8]), R[0], shade=0)
    # The lower jaw hangs down, the mouth between them, then the head over both.
    H.lay(blob([(560, 330), (584, 416), (636, 462), (690, 474), (728, 456), (736, 430), (700, 420), (656, 404), (626, 368), (620, 330)]), S[3])
    H.lay(blob([(604, 340, 1), (660, 346), (728, 344, 1), (734, 400), (722, 436), (686, 440), (640, 416)]), "1a1322")
    H.lay(blob([(632, 398), (664, 390), (704, 402), (718, 430), (686, 438), (650, 424)]), "b8485e", shade=0)
    for x in (650, 676):
        H.lay(np.array([(x - 10, 344), (x + 10, 344), (x + 1, 368)]), "f3e3c4", shade=0)
    cheek = tufts([(596, 392), (538, 350), (514, 286), (512, 224), (540, 160)], 5, 36, .30)
    H.lay(blob([(738, 346), (690, 356), (640, 350), (612, 366)] + cheek + [(590, 130), (640, 142), (678, 190), (708, 240), (738, 268), (748, 320)]), S[3])
    H.lay(blob([(572, 194), (536, 150), (530, 80, 1), (580, 98), (616, 136), (614, 180)]), S[2])
    H.lay(blob([(576, 176), (553, 140), (546, 104, 1), (576, 120), (597, 148)]), R[0], shade=0)
    # An eye as wide as it goes, the brow far above it.
    H.lay(oval(636, 226, 40, 42), "ffd04f")
    H.lay(oval(644, 228, 7, 12), "1a1322", shade=0)
    H.lay(turned(blob([(-44, 4, 1), (-30, -14), (4, -22), (34, -12), (46, 8, 1), (6, -2)]), 14, to=(642, 176)), S[0], shade=0)
    H.lay(blob([(676, 262), (712, 252), (742, 266), (754, 306), (746, 346), (708, 352), (676, 344), (662, 308)]), S[2])
    H.lay(turned(oval(0, 0, 25, 47), 7, to=(740, 304)), "9c4450")
    for y in (284, 322):
        H.lay(turned(oval(0, 0, 7.5, 11), 7, to=(744, y)), "5a2234", shade=0)
    horn(H, [(668, 452), (708, 430), (724, 386), (706, 322)], [42, 36, 25, 3], TAN, bands=0)


REAR, EAR, TAIL = -23, (752, 76), (-44, 360)     # how far he is up, degrees; the tip of his far ear in his head's own px, the end of his tail in the scene's


def on_body(p):
    """From a spot of the Boar as he stands to where it is now: turned up about his hind legs, and pressed together from both ends."""
    return turned((np.asarray(p, float)[:, :2] - (160, 330)) * (.92, 1.07), REAR, to=(160, 322))


def on_head(p):
    """The same for his head, which is thrown back a little more and not pressed."""
    return turned(np.asarray(p, float)[:, :2], REAR - 6, at=(560, 230), to=on_body([(560, 230)])[0])


def mobbed(on, x0, foot, high, wide=4):
    """The Boar reared up, looking left, 0 of his drawing at x0. Gives back the way from a spot of his drawing to the scene. `high`: when he stands."""
    import climb_foes
    z = high / 478
    climb_foes.FOES["boar_reared"] = dict(tall=230, draw=reared, field=(-160, -260, 860, 520))
    tables, box, scale, _ = climb_foes.laid("boar_reared")
    # Every piece throws its short hard shadow on what lies under it, as the game does it.
    out = Image.new("RGBA", (tables[0][2].shape[1], tables[0][2].shape[0]))
    d = round(9 * scale)
    for _, c, a in tables:
        q = np.asarray(out, np.float32) / 255
        q[..., :3] *= 1 - (climb_foes.moved(a, d) * (1 - a) * .40)[..., None] * (1 - ink("2a1a4a"))
        out = Image.fromarray((q * 255 + .5).astype(np.uint8), "RGBA")
        out.alpha_composite(Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(a, 0, 1)]) * 255 + .5).astype(np.uint8), "RGBA"))
    k = z / scale
    out = out.convert("RGBa").resize((round(out.width * k), round(out.height * k)), Image.LANCZOS).convert("RGBA")
    x, y = round(x0 - box[2] * z), round(foot - (470 - box[1]) * z)
    here = Image.new("RGBA", on.size)
    here.alpha_composite(out, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
    on.alpha_composite(rimmed_on(here, wide))
    return lambda p: (x0 - p[0] * z, foot - (470 - p[1]) * z)


def mini(on, kind, x, y, high, turn=0, flip=False, wide=1.0, **how):
    """One of the small ones with the middle of its body at x, y, `high` px high as in the fight; `wide`: stretched (its height the other way)."""
    im = small(kind, **how)
    z = high / 960
    im = im.convert("RGBa").resize((round(im.width * z * wide), round(im.height * z / wide)), Image.LANCZOS).convert("RGBA")
    put(on, im, x, y, turn, 1, flip)


def trick():
    boar = art("mon_cut_thornback_boar")
    sheet = face(800, True, True)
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
    put(a, sheet, *B(776, 484), 5, .262)
    stand(a, hero(1.5, pose={"arm": -3, "head": -4}), 138, 650, 268, wide=3.8)
    for q, x, y, h, f in (("sprout", 330, 742, 90, True), ("tadpole", 470, 744, 70, False), ("sprout", 610, 742, 88, False), ("tadpole", 726, 700, 68, False)):
        stand(a, art(f"mini_cut_{q}"), x, y, h, flip=f)
    strokes(a, bang(330, 640, -6, 1) + bang(622, 640, 8, 1))
    W.paste(a, (0, 0))
    # Right: they are all on him, and he is off his feet.
    b = wood(800, 800, 600, 1.3, 7, 1.5)
    low = Image.new("L", b.size)
    ImageDraw.Draw(low).ellipse([420, 632, 700, 688], fill=100)
    b.paste((36, 22, 34, 255), (0, 0), low)
    puff(b, 452, 664, 30, 3, -150)
    puff(b, 716, 668, 34, 5, -30)
    B = mobbed(b, 680, 662, high)
    put(b, sheet, *B(on_body([(372, 246)])[0]), 4 - REAR, .262)
    x, y = B(on_head([EAR])[0])
    mini(b, "sprout", x - 28, y - 22, 92, 30, True, mouth=True)                              # hangs on his ear
    x, y = B(on_head([(530, 80)])[0])
    blow(b, x, y, 34, 8, 12, 3)
    mini(b, "tadpole", x + 20, y - 60, 84, 10, legs=[((420, 800), (330, 1040)), ((800, 800), (800, 1060))])      # jumps on his head
    x, y = B(on_body([(76, 226)])[0])
    blow(b, x - 6, y + 2, 38, 8, 40, 5)
    mini(b, "sprout", x + 66, y - 32, 92, 62, legs=[((230, 830), (150, 1120)), ((420, 830), (420, 1150))])       # both feet into his behind
    x, y = B(TAIL)
    mini(b, "tadpole", x + 28, y + 22, 84, 62, mouth=True)                                   # bites his tail
    mini(b, "sprout", 722, 232, 90, 150, dazed=True)                                         # flies off again
    strokes(b, speed(686, 290, -58))
    put(b, dropped(), 392, 722, 0, .268 / 1.5)
    put(b, sheet_down(), 268, 730, 0, .268 / 2)
    stand(b, laughing(), 140, 690, 214, wide=3.8)
    W.paste(b, (800, 0))
    ImageDraw.Draw(W).rectangle([796, 0, 803, 800], fill=INK + (255,))
    words(W, "He pastes his face on a monster", 400, 26)
    words(W, "The others beat it up", 1200, 26)
    return W.convert("RGB")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1:2] == ["game"]:
        for each in sys.argv[2:] or ("sheets", "weapons", "road"):
            {"sheets": sheets, "weapons": weapons, "road": road}[each]()
        return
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
