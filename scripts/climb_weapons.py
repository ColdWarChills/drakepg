#!/usr/bin/env python3
"""
The heroes' weapons (2026-12-24, "recruit, upgrade, equip, inspect"). Two jobs:

  python scripts/climb_weapons.py hand ram_hook frost_rod thorn_seeds ...
      a hero's own sheet with only the arm piece exchanged: the old arm with its weapon taken off, laid over a new one. Writes
      src/assets/art/hero_<name>@2x.webp and his entry in unity/Assets/Resources/Data/heroes.json. All other pieces stay to the pixel.
  python scripts/climb_weapons.py draw hook 11
      one try of a drawing (DRAWN) on the PC's ComfyUI with this seed, into art/redo/weapons; `pick` cuts the chosen ones (its seed there) off
      their magenta into art/raw.
  python scripts/climb_weapons.py alone [axe sword ...]
      the twelve weapons by themselves, for the city: a hero's first one off his arm (the handle closed where the fist was, the
      bow's string straight), the second one from its drawing. Writes src/assets/art/weapon_<name>@2x.webp.

  python scripts/climb_weapons.py road [pan rake]
      what lies or stands on the road by itself: Stone's pan as a shield, Thorn's rake (FIGHT). Writes src/assets/art/road_<name>@2x.webp.
  ... --into <folder>
      any of them into that folder, to look at first: a hero's entry goes into <folder>/heroes_new.json, heroes.json stays as it is.

The frying pan and the rake (2026-12-26) are drawn here (MADE), in flat shapes, by no machine: nothing of them is in art/raw.

Both begin with the painted pictures as they are in the repo (climb_flat.py, WAS) and end with the flat paper and the ink every figure has
(climb_flat.py), so making one again gives the same picture and nothing is ever inked twice.

The drawings of the older second ones (Qwen, off their magenta) are art/raw/weapon_<name>.png. Points of OFF and `fist` are px inside the
old arm piece; `grip`, `tip`, `middle` are px of the drawing. Then `python scripts/unity_art.py`.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import climb_flat as F  # noqa: E402
import climb_heroes as H  # noqa: E402
from climb_measure import measure  # noqa: E402

ROOT = HERE.parent
DATA = ROOT / "unity/Assets/Resources/Data/heroes.json"
SHEETS = ROOT / "src/assets/art"
INTO = None             # --into: another folder
RAW = ROOT / "art/raw"
GAP = 24

# What is cut away from the old arm: the weapon above and below the fist (and a bow's string at the sleeve).
OFF = {
    "stone": [[(350, -5), (680, -5), (680, 230), (533, 286), (533, 292), (510, 296), (485, 294.5), (461, 289), (461, 262), (350, 200)],
              [(439, 412), (460, 412.5), (480, 414), (497, 416), (513, 418), (530, 440), (530, 503), (420, 503), (430, 440)]],
    "fire": [[(250, -5), (510, -5), (510, 300), (372, 336), (367.5, 338), (359, 336), (350.5, 335), (337, 337), (335, 329), (333, 300), (250, 300)],
             [(270, 454), (283, 446.5), (291, 439), (297, 432), (302, 426.5), (310, 423.5), (325, 421), (341, 420.5), (346, 424), (400, 493), (270, 493)]],
    "ranger": [[(222, 327.6), (242, 331), (250, 318), (345, 300), (368, 319), (382, 326), (382, 332.5), (419, 338.5), (425, 339), (450, 325), (450, -5), (150, -5), (150, 300)],
               [(222, 411.5), (242, 412.5), (300, 416), (366, 415.2), (406, 417), (411, 420), (450, 430), (450, 712), (150, 712), (150, 430)]],
    "ram": [[(250, -5), (620, -5), (620, 310), (366, 310), (345, 305.5), (330, 301.5), (312, 296.5), (303, 293), (303, 284), (250, 284)],
            [(264, 399), (266, 395.5), (275, 397), (290, 401), (310, 404), (325, 405.5), (337, 406.5), (339, 409), (345, 420), (345, 486), (240, 486), (240, 420)]],
    "frost": [[(300, -5), (690, -5), (690, 445), (395, 445), (380, 425), (368.5, 420), (363, 415.5), (358, 411.5), (352, 407.5), (345, 403.5), (338.5, 400.5), (340.5, 384), (338, 380), (300, 375)],
              [(275, 466.5), (277.5, 464.5), (285, 471.5), (293, 475.5), (302.5, 478.5), (306, 480.5), (306, 520), (255, 520), (255, 475)]],
    "thorn": [[(327, -5), (530, -5), (530, 316), (371, 316.5), (362, 312), (350, 309), (330, 307.5), (312, 307.5), (318, 300), (325, 293), (327, 288)],
              [(274, 394), (277, 393), (290, 396.5), (310, 399), (326, 399), (334, 398.5), (345, 410), (345, 470), (245, 470), (245, 405)]],
}
# A thinner handle than his first weapon's leaves gaps at the fist: closed with its own colour (points of the old arm piece).
SHUT = {
    "stone": [[(448, 279), (456, 276), (470, 276), (520, 281), (538, 287), (526, 302), (452, 302)]],
    "thorn": [[(304, 303), (311, 296), (322, 294), (344, 300), (364, 314), (364, 322), (304, 322)]],
}
KIT = {
    # name: hero, drawing, scale, angle, the grip in the drawing, the fist in the arm piece, tip and middle in the drawing, its colours times this
    "stone_thunder": ("stone", "thunder", .60, 7, (446, 830), (485, 353), (430, 60), (430, 300), None),
    "fire_lantern": ("fire", "lantern", .6, 8, (446, 1040), (342, 379), (685, 535), (685, 535), (1.25, .95, .95)),
    "ranger_crossbow": ("ranger", "crossbow", .4, 0, (690, 640), (385, 370), (1480, 508), (1240, 515), (1.03, .93, .86)),
    "ram_hook": ("ram", "hook", .56, 12, (303, 500), (322, 350), (322, 165), (600, 420), None),
    "frost_rod": ("frost", "rod", .5, 20, (409, 1270), (322, 434), (788, 75), (690, 560), None),
    "thorn_seeds": ("thorn", "seeds", .42, 5, (519, 478), (322, 352), (519, 300), (519, 300), None),
    # Drawn here at twice their size (MADE): the points are the drawing's own units, from the pan's middle and from the rake's bar, put into px by `made_at`.
    "stone_pan": ("stone", "pan", .43, 16, (0, 374), (485, 353), (118, -140), (14, 0), None),
    "thorn_rake": ("thorn", "rake", .5, 26, (0, 455), (322, 352), (142, 40), (0, 20), None),
}


# The drawings made here: size, what it is. (The three older ones were made by hand of a chat.)
DRAWN = {
    "hook": ((1024, 1024), "grappling hook weapon: a short thick upright handle of dark brown wood with two iron bands stands at the left; from an iron ring at its top end hangs a short chain of "
             "five big chunky flat grey card links that swings to the right in a loose curve, and on the chain's end hangs one big heavy hook of flat light grey card with a sharp curved point"),
    "rod": ((1024, 1536), "simple wooden fishing rod: a long straight tapering pole of warm honey brown wood that leans to the right, with a thick dark blue wrapped grip at its lower end and three small pale "
            "steel rings along it; from its upper tip hangs a short pale fishing line with a round red and white float and one small steel fish hook on its end"),
    "seeds": ((1024, 1152), "bulging little seed bag of plain smooth sand-coloured card in three flat tones with one square green patch on it: a fat round belly below, above it a narrow neck tied round with a dark green cord, and above the neck "
              "the open frilled mouth of the bag, out of which three big dark brown striped seeds and one fresh green sprout with two leaves look"),
}
PICKED = {"hook": 12, "rod": 11, "seeds": 12}
TRIES = ROOT / "art/redo/weapons"


def draw(name, seed):
    from climb_papercut import CARD, GROUND, PLAIN
    from qwen_batch import Comfy
    c = Comfy("http://127.0.0.1:8188")
    c.check()
    size, what = DRAWN[name]
    prompt = (f"One {what}. Made as a layered cut-paper craft piece: it is built from " + CARD + ". " + PLAIN +
              "Bold, chunky, simple shapes that read from far away. The whole thing alone, visible to its ends with an empty margin, nobody holds it, no hand. " + GROUND.format(gaps=" and holes"))
    TRIES.mkdir(parents=True, exist_ok=True)
    f = TRIES / f"{name}_{seed}.png"
    f.write_bytes(c.generate(prompt, [], size, seed, 30))
    print(f)


def pick():
    from climb_papercut import cut_out
    for name, seed in PICKED.items():
        im = Image.open(TRIES / f"{name}_{seed}.png")
        out = cut_out(im, True)
        if name == "rod":
            # Taken with its pale border the line and the little hook on it would be gone: that corner stays as it was drawn.
            m = Image.new("L", im.size, 0)
            ImageDraw.Draw(m).polygon([(783, 88), (1024, 88), (1024, 640), (735, 640), (735, 260)], fill=255)
            out.paste(cut_out(im, False), (0, 0), m)
        out.save(RAW / f"weapon_{name}.png")
        print(f"weapon_{name}.png")


def heroes():
    return json.loads(DATA.read_text(encoding="utf-8"))


def sheet_of(kind):
    """His sheet as it was painted, before paper and ink."""
    return Image.fromarray((F.painted(f"hero_{kind}") * 255 + .5).astype(np.uint8), "RGBA")


def arm_of(kind):
    x, y, w, h = heroes()[kind]["arm"]["rect"]
    return sheet_of(kind).crop((x, y, x + w, y + h))


def parted(kind, soft):
    """The arm piece's two halves: without the weapon, and the weapon without him."""
    im = arm_of(kind)
    w, h = im.size
    m = Image.new("L", (w * 4, h * 4), 255)
    for line in OFF[kind]:
        ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in line], fill=0)
    m = m.resize((w, h), Image.BOX)
    if soft:
        m = m.filter(ImageFilter.GaussianBlur(.6))
    arm, held = im.copy(), im.copy()
    arm.putalpha(ImageChops.multiply(im.getchannel("A"), m))
    held.putalpha(ImageChops.multiply(im.getchannel("A"), ImageChops.invert(m)))
    return arm, held


# --- What is drawn here: the frying pan and the rake ---

IRON = {"lip": (164, 168, 186), "lit": (112, 114, 133), "mild": (88, 89, 108), "iron": (72, 72, 90), "dim": (54, 53, 69), "deep": (38, 35, 49)}
BAND = (206, 210, 224)     # the lip of the one on the road
TEETH = {"tip": (232, 234, 242), "lit": (184, 188, 204), "iron": (136, 139, 157), "dim": (92, 93, 112)}
WOOD = {"lit": (214, 154, 92), "wood": (178, 116, 62), "dim": (130, 79, 43), "cut": (232, 190, 134)}


class Cut:
    """Flat shapes one over the other, in units of their own; `box`: what of them is seen, `k`: px for one unit."""

    def __init__(self, box, k, fine=3):
        self.box, self.k, self.z = box, k, k * fine
        self.size = tuple(-(-round((box[i + 2] - box[i]) * k) // 1) for i in (0, 1))
        self.fine = fine
        self.big = (self.size[0] * fine, self.size[1] * fine)
        self.im = Image.new("RGBA", self.big, (0, 0, 0, 0))

    def mask(self, points):
        m = Image.new("L", self.big, 0)
        ImageDraw.Draw(m).polygon([((x - self.box[0]) * self.z, (y - self.box[1]) * self.z) for x, y in points], fill=255)
        return m

    def lay(self, points, colour, *within, without=()):
        """A shape, or a mask already made; only `within` those, not on `without`."""
        m = points if isinstance(points, Image.Image) else self.mask(points)
        for w in within:
            m = ImageChops.multiply(m, w if isinstance(w, Image.Image) else self.mask(w))
        for w in without:
            m = ImageChops.multiply(m, ImageChops.invert(w if isinstance(w, Image.Image) else self.mask(w)))
        self.im.paste(tuple(colour) + (255,), (0, 0), m)
        return m

    def line(self, points, wide, *within, shut=True, colour=(26, 19, 34)):
        """A pen's line along the points: where two tones are too near each other for the ink to find their edge."""
        m = Image.new("L", self.big, 0)
        p = [((x - self.box[0]) * self.z, (y - self.box[1]) * self.z) for x, y in points]
        ImageDraw.Draw(m).line(p + p[:2] if shut else p, fill=255, width=round(wide * self.z), joint="curve")
        return self.lay(m, colour, *within)

    def hole(self, points):
        self.im.paste((0, 0, 0, 0), (0, 0), self.mask(points))

    def out(self):
        return self.im.convert("RGBa").resize(self.size, Image.BOX).convert("RGBA")


def oval(x, y, rx, ry, a=0, b=360, n=120):
    """0 is to the right, 90 down."""
    return [(x + rx * math.cos(math.radians(a + (b - a) * i / n)), y + ry * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]


def curve(points, shut=True, n=10):
    """Smoothly through the points."""
    p = list(points)
    q = [p[-1]] + p + p[:2] if shut else [p[0]] + p + [p[-1]]
    out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]
        for j in range(n):
            t = j / n
            out.append(tuple(.5 * (2 * b[m] + (c[m] - a[m]) * t + (2 * a[m] - 5 * b[m] + 4 * c[m] - d[m]) * t * t + (3 * b[m] - a[m] - 3 * c[m] + d[m]) * t ** 3) for m in (0, 1)))
    return out if shut else out + [p[-1]]


def stroke(points, wide, end=None):
    """A line with a width of its own at both ends, round there."""
    end = wide if end is None else end
    n = len(points) - 1
    left, right = [], []
    for i, (x, y) in enumerate(points):
        a, b = points[max(0, i - 1)], points[min(n, i + 1)]
        d = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
        w = (wide + (end - wide) * i / n) / 2
        nx, ny = -(b[1] - a[1]) / d * w, (b[0] - a[0]) / d * w
        left.append((x + nx, y + ny))
        right.append((x - nx, y - ny))
    a = math.degrees(math.atan2(left[-1][1] - points[-1][1], left[-1][0] - points[-1][0]))
    b = math.degrees(math.atan2(right[0][1] - points[0][1], right[0][0] - points[0][0]))
    return left + oval(*points[-1], end / 2, end / 2, a, a - 180, 12) + right[::-1] + oval(*points[0], wide / 2, wide / 2, b, b - 180, 12)


def around(*shapes):
    """The skin round some shapes."""
    from climb_measure import hull
    return hull([(round(x, 2), round(y, 2)) for s in shapes for x, y in s])


def bumped(points, dents):
    """An outline with dents: (where, how wide, how deep), each a flat blow from outside, `where` in degrees round its middle."""
    cx, cy = (sum(p[i] for p in points) / len(points) for i in (0, 1))
    out = []
    for x, y in points:
        a = math.degrees(math.atan2(y - cy, x - cx))
        r = 1.0
        for at, wide, deep in dents:
            d = abs((a - at + 180) % 360 - 180) / wide
            r -= deep * max(0, 1 - d * d) if d < 1 else 0
        out.append((cx + (x - cx) * r, cy + (y - cy) * r))
    return out


def somebody(c, x, y, size, squeeze, on, hollow, turn=-7):
    """The dent somebody left in the iron who ran into it: a round head with a leaf on it, as the Sprouts have. No line goes round it: it is light on one rim
    and shade on the other. The eyes are two folds, the mouth stands open with three bad teeth. `hollow`: seen from the side he came from; from the other
    one it stands out. The light is up on the right. Laid when all lines are drawn (`only` of the pan), or each of its steps would get one."""
    s, o = math.sin(math.radians(turn)), math.cos(math.radians(turn))
    ink, deep, dim, lit, lip = (26, 19, 34), IRON["deep"], IRON["dim"], IRON["lit"], IRON["lip"]

    def at(points, dx=0, dy=0):
        """In px of the head's half; `dx`, `dy` in the picture, after its turn."""
        return [(x + ((px * o - py * s) * squeeze + dx) * size, y + (px * s + py * o + dy) * size) for px, py in points]

    def crease(points, wide, dark=ink, bright=lit):
        """A fold: thick in its middle, sharp at both ends, with the light on the far side of it."""
        p = curve(points, shut=False)
        n = len(p) - 1
        side = [[], []]
        for i, (px, py) in enumerate(p):
            a, b = p[max(0, i - 1)], p[min(n, i + 1)]
            d = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
            w = wide / 2 * math.sin(math.pi * (.06 + .88 * i / n)) ** .7
            for q, way in zip(side, (1, -1)):
                q.append((px - way * (b[1] - a[1]) / d * w, py + way * (b[0] - a[0]) / d * w))
        shape = side[0] + side[1][::-1]
        k = 1 if hollow else -1
        c.lay(at(shape, -.055 * k, .065 * k), bright, on)
        c.lay(at(shape), dark, on)

    # Squashed: wider than high, flat where his forehead met the iron, one cheek pushed out.
    face = curve([(-.10, -.66), (.34, -.64), (.76, -.46), (1.02, -.06), (1.04, .34), (.80, .70), (.38, .86), (-.10, .88), (-.60, .82), (-.98, .56), (-1.10, .16), (-.96, -.26), (-.58, -.54)])
    top = curve([(-.15, -.58), (-.34, -.84), (-.33, -1.14), (-.04, -1.36), (.36, -1.42), (.31, -1.12), (.17, -.84), (.13, -.58)])
    both = lambda dx=0, dy=0: ImageChops.lighter(c.mask(at(face, dx, dy)), c.mask(at(top, dx, dy)))
    whole, floor = both(), IRON["dim" if hollow else "mild"]
    # The bent edge up on the right, then the hollow with its shade there and its light down on the left (or the other way round).
    c.lay(both(.045, -.045), lip if hollow else lit, on)
    if not hollow:
        c.lay(both(-.075, .075), deep, on)
    c.lay(whole, floor, on)
    c.lay(whole, deep if hollow else lit, on, without=[both(-.13, .13)])
    c.lay(whole, (138, 140, 160) if hollow else IRON["iron"], on, without=[both(.10, -.10)])
    # The leaf is one crease that runs into the head.
    crease([(.27, -1.32), (.05, -1.10), (-.05, -.86), (-.02, -.46)], .11)
    # Eyes shut tight, one fold each, the left one squeezed more; a wrinkle beside it.
    crease([(-.84, -.20), (-.62, -.02), (-.38, .02), (-.16, -.12)], .17)
    crease([(-.92, .02), (-.76, .13), (-.62, .15)], .08)
    crease([(.88, -.22), (.68, -.09), (.44, -.08), (.21, -.20)], .15)
    # His mouth is torn open, its corners down: it hurt.
    mouth = [(-.60, .66), (-.50, .40), (-.18, .22), (.20, .20), (.52, .32), (.70, .54), (.48, .68), (.06, .72), (-.34, .78)]
    k = 1 if hollow else -1
    c.lay(at(curve(mouth), -.06 * k, .07 * k), lit, on)
    m = c.lay(at(curve(mouth)), ink, on)
    for bad in ([(-.42, .16), (-.12, .10), (-.12, .47), (-.29, .52)], [(.24, .10), (.44, .14), (.42, .40), (.27, .39)], [(.02, .90), (.02, .58), (.21, .55), (.28, .90)]):
        c.lay(at(bad), lip, m)


def handle(c, root, end, way, pale=False):
    """The pan's handle, from its lip out: `way` 1 down, -1 up. A hole at its end to hang it up."""
    y = lambda v: way * v
    long = end - root
    side = [(66, root - 30), (46, root + 4), (30, root + 30), (26, root + 70), (27, root + long * .45), (31, root + long * .72), (36, end - 34), (30, end - 9), (0, end)]
    shape = curve([(px, y(py)) for px, py in side] + [(-px, y(py)) for px, py in side[-2::-1]], shut=False)
    whole = c.lay(shape, IRON["mild" if pale else "iron"])
    c.lay([(-90, y(root - 60)), (-6, y(root - 60)), (-6, y(end - 74)), (-14, y(end + 20)), (-90, y(end + 20))], IRON["iron" if pale else "dim"], whole)
    eye = curve([(0, y(end - 74)), (12, y(end - 44)), (9, y(end - 25)), (0, y(end - 20)), (-9, y(end - 25)), (-12, y(end - 44))])
    c.lay([(px * 1.9, y(end - 45) + (py - y(end - 45)) * 1.36) for px, py in eye], IRON["lit"], whole)
    return eye


def pan(k=2, bottom=False, up=False, long=316, only=False):
    """The iron pan, its middle at 0, 0. We look into it, its bottom to the right; `bottom`: we see that from outside, still to the right. `up`: its handle.
    `only`: the dent in it alone, to be laid on when the lines are drawn."""
    ry, rx, way = 200, 172, -1 if up else 1
    top, low = -ry - 8 - (long if up else 0), ry + 8 + (0 if up else long)
    c = Cut((-rx - 22, top, rx + 40, low), k)
    if only:
        if bottom:
            somebody(c, 46, 28, 108, .92, c.mask(oval(46, 0, 130, 153)), True)
        else:
            somebody(c, 30, 28, 108, .92, c.mask(oval(30, 4, 131, 152)), False)
        return c
    dents = [(-38, 15, .045), (152, 13, .05)]
    lip = bumped(oval(0, 0, rx, ry), dents)
    eye = handle(c, ry, ry + long, way, bottom)
    if not bottom:
        c.lay(around(lip, oval(44, 0, 150, 176)), IRON["dim"])
        c.lay(lip, IRON["lip"])
        inner = c.lay(bumped(oval(1, 0, rx - 17, ry - 19), dents), IRON["iron"])
        # Its wall: the light lies in it at the lower left, the shade under its upper edge.
        c.lay([(1, 0)] + oval(1, 0, 400, 400, 78, 196, 30), IRON["lit"], inner)
        c.lay([(1, 0)] + oval(1, 0, 400, 400, 196, 352, 30), IRON["deep"], inner)
        c.lay(oval(30, 4, 134, 155), IRON["iron"], inner)
        c.line(bumped(oval(1, 0, rx - 17, ry - 19), dents), 6)
        c.line(oval(30, 4, 134, 155), 3.5, inner)
    else:
        # Its lip is a pale band all along the side away from us, or the pan sinks into a dark road.
        c.lay(around(lip, oval(44, 0, 150, 176)), BAND)
        wall = c.lay(around(bumped(oval(15, 0, rx - 15, ry - 21), dents), oval(46, 0, 148, 170)), IRON["mild"])
        c.lay([(44, 0)] + oval(44, 0, 400, 400, 212, 330, 30), IRON["lit"], wall)
        base = c.lay(oval(46, 0, 148, 172), IRON["lip"])
        c.lay(oval(46, 0, 133, 156), IRON["iron"], base)
        c.line(oval(46, 0, 148, 172), 6)
    c.hole(eye)
    return c


def tooth(c, x, y, dx, dy, wide, sag):
    """One tooth of the rake from its root on, with one lit and one dark side."""
    line = curve([(x, y), (x + dx * .5, y + dy * .5 - sag), (x + dx, y + dy)], shut=False)
    shape = stroke(line, wide, wide * .55)
    whole = c.lay(shape, TEETH["lit"])
    c.lay([(px + wide * .5, py - wide * .1) for px, py in shape], TEETH["tip"], whole)


def rake(k=2, long=740):
    """The rake, its head up: the middle of its bar at 0, 0. We see it from a little above, its five teeth come forward to the right."""
    c = Cut((-190, -80, 250, long + 12), k)
    bow = lambda y: 7 * math.sin(math.pi * y / long)
    wood = c.lay([(bow(y) - 19 - 2 * y / long, y) for y in range(0, long + 1, 10)] + [(bow(y) + 19 + 2 * y / long, y) for y in range(long, -1, -10)], WOOD["wood"])
    c.lay([(bow(y) - 40, y) for y in range(0, long + 1, 10)] + [(bow(y) - 5, y) for y in range(long, -1, -10)], WOOD["dim"], wood)
    c.lay(oval(0, long, 21, 9), WOOD["cut"])
    c.lay(curve([(-29, 22), (0, 14), (29, 22), (24, 112), (0, 124), (-24, 112)]), TEETH["iron"])
    a, b = (-150, 24), (150, -24)
    c.lay([(a[0], a[1] - 17), (b[0], b[1] - 17), (b[0] + 9, b[1]), (b[0], b[1] + 17), (a[0], a[1] + 17), (a[0] - 9, a[1])], TEETH["dim"])
    c.lay([(a[0], a[1] - 17), (b[0], b[1] - 17), (b[0] + 4, b[1] - 2), (a[0] - 4, a[1] - 2)], TEETH["lit"])
    for i in range(5):
        t = i / 4
        tooth(c, a[0] + 14 + (b[0] - a[0] - 28) * t, a[1] + (b[1] - a[1]) * t + 2, 10, 108, 36, -5)
    return c


# The rake on the road as it truly lies: turned so many degrees away from the picture, seen from so many degrees above.
AWAY, ABOVE = 32, 8.4


def lying(k=1):
    """The rake on the road, px of its picture: the handle comes towards us to the left, five teeth stand straight up at the right end."""
    c = Cut((0, 0, 500, 190), k)
    ca, sa, up = math.cos(math.radians(AWAY)), math.sin(math.radians(AWAY)), math.sin(math.radians(ABOVE))
    # u along the handle to its head, v along the bar towards us, h up from the ground they lie on: one projection for all of it.
    at = lambda u, v, h=0: (371 + u * ca + v * sa, 126 - u * sa * up + v * ca * up - h)
    end, half = -426, 192
    for i in range(5):
        x, y = at(0, (i - 2) * half * .46)
        shape = [(x - 9.5, y), (x - 8, y - 50), (x - 3.5, y - 91), (x, y - 96), (x + 3.5, y - 91), (x + 8, y - 50), (x + 9.5, y)]
        whole = c.lay(shape, TEETH["lit"])
        c.lay([(px + 9, py) for px, py in shape], TEETH["tip"], whole)
    p, q = at(0, -half), at(0, half)
    bar = c.lay([(p[0] - 5, p[1] - 8), (p[0], p[1] - 11), (q[0], q[1] - 11), (q[0] + 6, q[1] - 8), (q[0] + 6, q[1] + 8), (q[0], q[1] + 11), (p[0], p[1] + 11), (p[0] - 5, p[1] + 8)], TEETH["iron"])
    c.lay([(p[0] - 9, p[1] - 14), (q[0] + 9, q[1] - 14), (q[0] + 9, q[1] - 2), (p[0] - 9, p[1] - 2)], TEETH["lit"], bar)
    p, q = at(end, 0), at(-60, 0)
    wood = c.lay([(p[0], p[1] - 12), (q[0], q[1] - 11), (q[0], q[1] + 11), (p[0], p[1] + 12)], WOOD["wood"])
    c.lay([(p[0], p[1] + 2), (q[0], q[1] + 2), (q[0], q[1] + 20), (p[0], p[1] + 20)], WOOD["dim"], wood)
    c.lay(oval(p[0], p[1], 6, 12), WOOD["cut"])
    p, q = at(-92, 0), at(2, 0)
    socket = c.lay([(p[0], p[1] - 14), (q[0] - 14, q[1] - 13), (q[0], q[1] - 9), (q[0] + 3, q[1]), (q[0], q[1] + 9), (q[0] - 14, q[1] + 13), (p[0], p[1] + 14)], TEETH["iron"])
    c.lay([(p[0] - 5, p[1] + 3), (q[0] + 9, q[1] + 3), (q[0] + 9, q[1] + 24), (p[0] - 5, p[1] + 24)], TEETH["dim"], socket)
    return c


MADE = {"pan": pan, "rake": rake}
HELD = {"pan": {"long": 350}, "rake": {}}     # in his hand: a longer handle, so that some of it shows between bowl and fist
DENTED = ("pan", "pan_down")     # what gets its dent when its lines are drawn
SHOP = {"pan": (256, 488), "rake": (356, 488)}     # the size of their pictures there
# As they lie on a card: turned like the hammer and the staff, and the rake with less handle, or its teeth would be hairs there.
CARD = {"pan": (7, {}), "rake": (20, {"long": 600})}
# On the road by themselves: how they are drawn, px for one unit, the line inside and round them, how far shade and light reach.
FIGHT = {"pan": (lambda k, **o: pan(k, True, True, 228, **o), .97, 6, 7, 20, 8), "pan_down": (lambda k, **o: pan(k, True, False, 228, **o), .97, 6, 7, 20, 8), "rake": (lying, 1, 4, 2, 5, 3)}
ROUND = {"rake": 4}     # its teeth are too thin for a line inside their edge: it goes round them



def made_at(name, p):
    """A point of its own units in px of the drawing."""
    box = MADE[name](**HELD[name]).box
    return (p[0] - box[0]) * 2, (p[1] - box[1]) * 2


def road(only=()):
    for name in only or ("pan", "rake"):
        how, k, wide, edge, side, lit = FIGHT[name]
        im = how(k * 2).out()
        im = F.inky(im, wide * 2, edge * 2, side * 2, lit=lit * 2)
        if name in DENTED:
            im.alpha_composite(how(k * 2, only=True).out())
        if name in ROUND:
            from climb_ink import rim
            im = rim(im, ROUND[name] * 2)
        im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox())
        im = im.convert("RGBa").resize((round(im.width / 2), round(im.height / 2)), Image.LANCZOS).convert("RGBA")
        air = Image.new("RGBA", (-(-(im.width + 4) // 4) * 4, -(-(im.height + 4) // 4) * 4), (0, 0, 0, 0))
        air.paste(im, ((air.width - im.width) // 2, air.height - im.height - 2))
        H.bled(air, 6).save((INTO or SHEETS) / f"road_{name}@2x.webp", lossless=True, quality=80, method=4, exact=True)
        print(f"road_{name}: {air.size}")


# --- A second weapon in his hand ---

def drawing(name):
    """The drawing of a second weapon, with what ink would make crumbs of drawn anew in a few clean shapes: the mace's lightning and the bag's patch."""
    if name in MADE:
        return MADE[name](**HELD[name]).out()
    im = Image.open(RAW / f"weapon_{name}.png").convert("RGBA")
    if name == "thunder":
        # Whatever is thinner than this is lightning.
        a = im.getchannel("A").point(lambda v: 255 if v > 127 else 0)
        thick = a.filter(ImageFilter.MinFilter(47)).filter(ImageFilter.MaxFilter(47)).filter(ImageFilter.MaxFilter(5))
        im.putalpha(ImageChops.multiply(im.getchannel("A"), thick.filter(ImageFilter.GaussianBlur(1))))
        bolts = [[(330, 232), (268, 196), (274, 226), (217, 176), (252, 262), (258, 238), (330, 282)],
                 [(330, 318), (276, 322), (282, 344), (217, 372), (290, 384), (288, 362), (336, 366)],
                 [(540, 214), (590, 172), (590, 204), (636, 132), (614, 246), (606, 222), (540, 268)],
                 [(540, 306), (586, 316), (582, 336), (638, 372), (570, 380), (572, 358), (540, 356)]]
        big = Image.new("RGBA", (im.width * 3, im.height * 3), (255, 226, 92, 0))
        d = ImageDraw.Draw(big)
        for b in bolts:
            d.polygon([(x * 3, y * 3) for x, y in b], (255, 226, 92, 255))
        big = big.resize(im.size, Image.LANCZOS)
        big.alpha_composite(im)
        im = big
        # One bolt on its belt in place of the scales.
        on = Image.new("RGBA", (im.width * 3, im.height * 3), (255, 250, 214, 0))
        ImageDraw.Draw(on).polygon([(x * 3, y * 3) for x, y in [(462, 206), (396, 296), (432, 296), (412, 372), (490, 272), (450, 272), (484, 206)]], (255, 250, 214, 255))
        im.alpha_composite(on.resize(im.size, Image.LANCZOS))
    if name == "seeds":
        d = ImageDraw.Draw(im)
        at = np.argwhere(green(im))[:, ::-1]
        (x, y), (w, h) = [int(v) for v in at.min(0)], [int(v) for v in np.ptp(at, 0)]
        dark, pale = (32, 78, 40, 255), (178, 222, 92, 255)
        for i in range(4):
            u = 22 + i * (w - 52) // 3
            for a, b in (((x + u, y - 9), (x + u + 6, y + 13)), ((x + u, y + h - 13), (x + u + 6, y + h + 9)), ((x - 9, y + u), (x + 13, y + u + 6)), ((x + w - 13, y + u), (x + w + 9, y + u + 6))):
                d.line((a, b), dark, 7)
        # A leaf on it, the stalk to the lower left.
        mx, my = x + w / 2, y + h / 2
        side = [(mx - 44 + 88 * t + 26 * math.sin(math.pi * t) * k, my + 44 - 88 * t + 26 * math.sin(math.pi * t) * k) for k, ts in ((1, range(0, 21)), (-1, range(20, -1, -1))) for t in (n / 20 for n in ts)]
        d.polygon(side, pale)
        d.line((mx - 58, my + 58, mx + 26, my - 26), dark, 6)
    return im


def green(im):
    """The square patch: its one flat green, in the lower half of the bag."""
    a = np.asarray(im.convert("RGB"), np.int16)
    on = (a[..., 1] > 140) & (a[..., 0] < 110) & (a[..., 2] < 90)
    on[:im.height // 2] = False
    return on


def laid(im, scale, angle, grip, at, size):
    """The drawing with `grip` of it on `at`, turned (clockwise) and scaled about it: smaller first, then the turn, so nothing thin breaks into pixels."""
    im = H.bled(im, 10)
    w, h = round(im.width * scale), round(im.height * scale)
    im = im.convert("RGBa").resize((w, h), Image.LANCZOS)
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    gx, gy = grip[0] * scale, grip[1] * scale
    return im.transform(size, Image.AFFINE, (c, s, gx - c * at[0] - s * at[1], -s, c, gy + s * at[0] - c * at[1]), Image.BICUBIC).convert("RGBA")


def spot(p, scale, angle, grip, at):
    a = math.radians(angle)
    x, y = (p[0] - grip[0]) * scale, (p[1] - grip[1]) * scale
    return at[0] + x * math.cos(a) - y * math.sin(a), at[1] + x * math.sin(a) + y * math.cos(a)


def shadowed(under, over, by=(3, 5), soft=4, much=.38):
    """The small soft shadow of the fist on what it holds, as every card has it on the next one."""
    a = over.getchannel("A")
    m = Image.new("L", a.size, 0)
    m.paste(a, by)
    m = m.filter(ImageFilter.GaussianBlur(soft)).point(lambda v: int(v * much))
    dark = Image.new("RGBA", a.size, (24, 16, 22, 255))
    dark.putalpha(ImageChops.multiply(m, under.getchannel("A")))
    out = under.copy()
    out.alpha_composite(dark)
    out.putalpha(under.getchannel("A"))
    return out


def gripping(kind):
    """His arm as flat as it is with his first weapon, that weapon taken off, the fist closed."""
    x, y, w, h = heroes()[kind]["arm"]["rect"]
    im = F.flat(f"hero_{kind}").crop((x, y, x + w, y + h))
    im.putalpha(parted(kind, True)[0].getchannel("A"))
    for line in SHUT[kind]:
        cx, cy = line[-1]
        ink = im.getpixel((int(cx) + 3, int(cy) + 4))
        m = Image.new("L", (w * 4, h * 4), 0)
        ImageDraw.Draw(m).polygon([(px * 4, py * 4) for px, py in line], fill=255)
        over = Image.new("RGBA", im.size, ink[:3] + (0,))
        over.putalpha(m.resize(im.size, Image.BOX))
        im.alpha_composite(over)
    return im


def hand(name):
    kind, which, scale, angle, grip, fist, tip, middle, shade = KIT[name]
    made = which in MADE
    if made:
        grip, tip, middle = (made_at(which, p) for p in (grip, tip, middle))
    every = heroes()
    e = json.loads(json.dumps(every[kind]))
    air = 1000
    old = gripping(kind) if made else parted(kind, True)[0]
    size = (old.width + 2 * air, old.height + 2 * air)
    at = (fist[0] + air, fist[1] + air)
    arm = Image.new("RGBA", size, (0, 0, 0, 0))
    arm.paste(old, (air, air))
    w = laid(drawing(which), scale, angle, grip, at, size)
    if shade:
        w = Image.fromarray((np.asarray(w) * np.float32([*shade, 1])).clip(0, 255).astype(np.uint8), "RGBA")
    im = shadowed(w, arm, (5, 13), 1, .5) if made else shadowed(w, arm)
    if made:
        # The line of the fist on what it holds.
        edge = Image.new("RGBA", size, (26, 19, 34, 255))
        edge.putalpha(ImageChops.multiply(arm.getchannel("A").filter(ImageFilter.MaxFilter(13)), w.getchannel("A")))
        im.alpha_composite(edge)
    im.alpha_composite(arm)
    box = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    piece = H.bled(im.crop(box))
    ox, oy = e["arm"]["rect"][:2]
    pin = [e["arm"]["pin"][0] - ox + air - box[0], e["arm"]["pin"][1] - oy + air - box[1]]
    t, m = ([v - o for v, o in zip(spot(p, scale, angle, grip, at), box[:2])] for p in (tip, middle))
    # The first free place on the sheet that lets it grow least; everything else stays where it is.
    others = [v["rect"] for k, v in e.items() if isinstance(v, dict) and k != "arm"]
    pw, ph = piece.size
    best = None
    for y in sorted({GAP} | {r[1] + r[3] + GAP for r in others}):
        for x in sorted({GAP} | {r[0] + r[2] + GAP for r in others}):
            if any(x < r[0] + r[2] + GAP and r[0] < x + pw + GAP and y < r[1] + r[3] + GAP and r[1] < y + ph + GAP for r in others):
                continue
            wide = max([x + pw + GAP] + [r[0] + r[2] + GAP for r in others])
            high = max([y + ph + GAP] + [r[1] + r[3] + GAP for r in others])
            wide, high = -(-wide // 4) * 4, -(-high // 4) * 4
            if max(wide, high) <= 2048 and (best is None or wide * high < best[0]):
                best = (wide * high, x, y, wide, high)
    if not best:
        sys.exit(f"{name}: no room for {piece.size}")
    _, x, y, wide, high = best
    # What is drawn here is flat already, and so is he then: his pieces to the pixel as with his first weapon.
    src = F.flat(f"hero_{kind}") if made else sheet_of(kind)
    sheet = Image.new("RGBA", (wide, high), (0, 0, 0, 0))
    for r in others:
        b = (r[0] - 2, r[1] - 2, r[0] + r[2] + 2, r[1] + r[3] + 2)
        sheet.paste(src.crop(b), b[:2])
    sheet.paste(piece, (x, y))
    e["w"], e["h"] = wide, high
    e["arm"] = {"rect": [x, y, pw, ph], "pin": [pin[0] + x, pin[1] + y], "tip": [round(t[0]) + x, round(t[1]) + y], "middle": [round(m[0]) + x, round(m[1]) + y]}
    # Only the arm is new: heel, toe and outline of all other pieces stay the hero's own numbers.
    measure(e, sheet)
    e.update({k: v for k, v in every[kind].items() if isinstance(v, dict) and k != "arm"})
    every[name] = e
    write(every if not INTO else {**(json.loads(p.read_text(encoding="utf-8")) if (p := INTO / "heroes_new.json").exists() else {}), name: e})
    if not made:
        sheet = F.pressed(np.asarray(sheet, np.float32) / 255, f"hero_{name}")
    # The ink goes thin at his shoulder, on the side away from the weapon's middle; the end of a long handle lies there as well: away from the fist, then.
    ways = {**e, "arm": {**e["arm"], "middle": [e["arm"]["pin"][0] + 100, e["arm"]["pin"][1]]}} if made else e
    sheet = F.finished(sheet, f"hero_{name}", ways)
    if which in DENTED:
        dent = laid(MADE[which](only=True, **HELD[which]).out(), scale, angle, grip, at, size).crop(box)
        sheet.alpha_composite(dent, (x, y))
    H.bled(sheet, 6).save((INTO or SHEETS) / f"hero_{name}@2x.webp", lossless=True, quality=80, method=4, exact=True)
    print(f"{name}: sheet {wide} x {high}, arm {pw} x {ph}")


def write(every):
    """In the file's own hand: one line for each piece."""
    out = []
    for n, e in every.items():
        head = ", ".join(f'"{k}": {e[k]}' for k in ("w", "h", "tall"))
        out.append(f'  "{n}": {{ {head},\n' + ",\n".join(f'    "{k}": {json.dumps(v, ensure_ascii=False)}' for k, v in e.items() if isinstance(v, dict)) + " }")
    (INTO / "heroes_new.json" if INTO else DATA).write_text("{\n" + ",\n".join(out) + "\n}\n", encoding="utf-8", newline="\n")


# --- Every weapon by itself ---

def runs(alpha, y):
    xs = np.nonzero(alpha[y] > 128)[0]
    out = []
    for x in xs:
        if out and x == out[-1][1] + 1:
            out[-1][1] = int(x)
        else:
            out.append([int(x), int(x)])
    return out


def pong(k, n):
    k %= 2 * n
    return k if k <= n else 2 * n - k


def closed(a, up, low, edge_up, edge_low, over, under):
    """The handle between the rows `up` and `low`: what stands above is mirrored down, what stands below is mirrored up, both in
    its slant, and they meet in between. `edge_*`: its left and right edge there; `over`, `under`: how many rows may be mirrored."""
    out = a.copy()
    n, wide = low - up, a.shape[1]

    def edges(y):
        t = (y - up) / n
        return [edge_up[i] + (edge_low[i] - edge_up[i]) * t for i in (0, 1)]

    def across(y, u):
        l, r = edges(y)
        return np.stack([np.interp(l + (r - l) * u, np.arange(wide), a[y, :, c].astype(float)) for c in range(3)], -1)

    share = over / (over + under)
    for y in range(up, low):
        l, r = edges(y)
        k = y - up
        xs = np.arange(int(np.floor(l)) - 1, int(np.ceil(r)) + 2)
        u = np.clip((xs - l) / (r - l), .035, .965)
        t = np.clip((k / n - (share - .10)) / .20, 0, 1) if under > 1 else 0
        c = across(up - 1 - pong(k, over - 1), u) * (1 - t) + across(low + pong(low - 1 - y, max(1, under - 1)), u) * t
        out[y, xs, :3] = c.round().clip(0, 255)
        out[y, xs, 3] = (np.clip(np.minimum(xs + 1 - l, r - xs + 1), 0, 1) * 255).round()
    return out


def hammer():
    a = np.array(parted("stone", False)[1])
    a[272:450, 400:, 3] = 0
    return Image.fromarray(closed(a, 272, 450, (463, 533.5), (440, 509.5), 50, 34))


def torch():
    a = np.array(parted("fire", False)[1])
    a[322:446, :, 3] = 0
    return Image.fromarray(closed(a, 322, 446, (339.5, 371.5), (295.5, 330.5), 44, 26))


def bow():
    a = np.array(parted("ranger", False)[1])
    # The drawn string goes, both halves, and what is left of the sleeve at it.
    for y in range(52, 663):
        for l, r in runs(a[..., 3], y):
            if r - l < 12 and l < 350:
                a[y, max(0, l - 3):r + 4, 3] = 0
    a[322:345, 200:300, 3] = 0
    a[405:418, 200:300, 3] = 0
    a[330:424, 300:, 3] = 0
    im = Image.fromarray(closed(a, 330, 424, (382.5, 421), (365.5, 406), 32, 2))
    line = Image.new("L", (im.width * 4, im.height * 4), 0)
    ImageDraw.Draw(line).line([(347 * 4, 50 * 4), (272.5 * 4, 664 * 4)], fill=255, width=22)
    under = Image.new("RGBA", im.size, (190, 146, 106, 255))
    under.putalpha(line.resize(im.size, Image.BOX))
    under.alpha_composite(im)
    return under


def axe():
    a = np.array(parted("ram", False)[1])
    a[292:422, :420, 3] = 0
    return Image.fromarray(closed(a, 292, 422, (303.5, 369.5), (259.5, 333), 44, 30))


def staff():
    a = np.array(parted("thorn", False)[1])
    a[300:410, :, 3] = 0
    return Image.fromarray(closed(a, 300, 410, (318, 373), (271, 324.5), 40, 24))


def sword():
    """His fist hid the whole grip: it is a new piece of card in two folds, under the guard and the pommel."""
    held = parted("frost", False)[1]
    big = Image.new("RGBA", (held.width * 4, held.height * 4), (47, 116, 200, 0))
    d = ImageDraw.Draw(big)
    for points, ink in (([(341, 388), (374, 398), (304, 486), (274, 468)], (47, 116, 200, 255)), ([(341, 388), (356, 393), (288, 477), (274, 468)], (120, 184, 240, 255))):
        d.polygon([(x * 4, y * 4) for x, y in points], fill=ink)
    out = big.resize(held.size, Image.BOX)
    out.alpha_composite(held)
    return out


def closing(job):
    """One of them at its size, pressed into flat tones and inked."""
    name, im, to = job
    if name in MADE:
        # Drawn here: flat already, and as fine as the lines are laid.
        turn, how = CARD[name]
        turned = lambda **more: MADE[name](2, **how, **more).out().convert("RGBa").rotate(-turn, Image.BICUBIC, expand=True).convert("RGBA")
        im = turned()
        box = im.getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox()
        k = 960 / max(box[2] - box[0], box[3] - box[1])

        def framed(im):
            im = im.crop(box).convert("RGBa").resize((round((box[2] - box[0]) * k), round((box[3] - box[1]) * k)), Image.LANCZOS).convert("RGBA")
            big = Image.new("RGBA", tuple(v * 2 for v in SHOP[name]), (0, 0, 0, 0))
            big.paste(im, ((big.width - im.width) // 2, (big.height - im.height) // 2))
            return big
        return inked(name, H.bled(framed(im), 6), to, framed(turned(only=True)) if name in DENTED else None)
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox())
    k = min(1, 480 / max(im.size))
    size = (round(im.width * k), round(im.height * k))
    im = im.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")
    air = Image.new("RGBA", (-(-(size[0] + 8) // 4) * 4, -(-(size[1] + 8) // 4) * 4), (0, 0, 0, 0))
    air.paste(im, ((air.width - im.width) // 2, (air.height - im.height) // 2))
    q = np.asarray(H.bled(air, 6), np.float32) / 255
    flat = np.dstack([F.piece(q, .004, 8, 8, holes=False), q[..., 3]])
    # Twice as big while the lines are drawn: its links and its string are thin.
    big = Image.fromarray((np.clip(flat, 0, 1) * 255 + .5).astype(np.uint8), "RGBA").convert("RGBa").resize((air.width * 2, air.height * 2), Image.BICUBIC).convert("RGBA")
    return inked(name, big, to)


def inked(name, big, to, over=None):
    big = F.inky(big, 9, 9, 24, lit=10, thin=13)
    if over:
        big.alpha_composite(over)
    air = big.convert("RGBa").resize((big.width // 2, big.height // 2), Image.LANCZOS).convert("RGBA")
    H.bled(air, 6).save(Path(to) / f"weapon_{name}@2x.webp", lossless=True, quality=80, method=4, exact=True)
    return name, air.size


def alone(only=()):
    from concurrent.futures import ProcessPoolExecutor
    every = {"hammer": hammer(), "torch": torch(), "bow": bow(), "axe": axe(), "sword": sword(), "staff": staff()}
    for _, which, *_, shade in KIT.values():
        im = drawing(which)
        if shade:
            im = Image.fromarray((np.asarray(im) * np.float32([*shade, 1])).clip(0, 255).astype(np.uint8), "RGBA")
        every[which] = im
    with ProcessPoolExecutor(6) as pool:
        for name, size in pool.map(closing, [(n, im, str(INTO or SHEETS)) for n, im in every.items() if not only or n in only]):
            print(f"weapon_{name}: {size}")


if __name__ == "__main__":
    if "--into" in sys.argv:
        at = sys.argv.index("--into")
        INTO = Path(sys.argv[at + 1])
        INTO.mkdir(parents=True, exist_ok=True)
        del sys.argv[at:at + 2]
    if sys.argv[1:2] == ["alone"]:
        alone(sys.argv[2:])
    elif sys.argv[1:2] == ["road"]:
        road(sys.argv[2:])
    elif sys.argv[1:2] == ["draw"]:
        draw(sys.argv[2], int(sys.argv[3]))
    elif sys.argv[1:2] == ["pick"]:
        pick()
    elif sys.argv[1:2] == ["hand"]:
        for each in sys.argv[2:] or KIT:
            hand(each)
    else:
        sys.exit(__doc__)
