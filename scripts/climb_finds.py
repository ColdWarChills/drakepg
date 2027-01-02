#!/usr/bin/env python3
"""The weapons somebody finds on the road (2027-01-02): each is made for two heroes, one holds it and the other one's power sets it off.

  stick     a hockey stick, for Stone with Frost: he knocks whoever Frost has frozen into the others. The grip is wound with white tape, the blade with
            tape in Frost's ice blue.
  chilli    a red pouch of chillies, for Thorn with Fire: his flowers spit fire once Fire has lit them.

  python scripts/climb_finds.py                       all of it again: the two sheets, the two weapons by themselves, the two deeds
  python scripts/climb_finds.py hand [stick chilli]   src/assets/art/hero_stone_stick, hero_thorn_chilli: the hero's own sheet, only the near arm is another one;
                                                      their entries for heroes.json go to <TRIES>/heroes_new.json, heroes.json itself is never touched
  python scripts/climb_finds.py alone [...]           src/assets/art/weapon_stick, weapon_chilli
  python scripts/climb_finds.py deed [...]            src/assets/art/ui_deed_stick, ui_deed_chilli (after `hand`: both heroes are put together from their sheets)
  python scripts/climb_finds.py look                  <TRIES>/look.jpg: everything big and as small as it is used, the older ones of the same kind beside it
  python scripts/climb_finds.py measures              how high over the road and how far from him the new things are, arm by arm
  ... --into <folder>                                 pictures go there instead of src/assets/art, to look at first

Drawn here in flat shapes by no machine, and inked as the frying pan is: climb_weapons.py does it (`hand`, `closing`), these two are put into its tables.
What is thinner than the ink finds by itself (windings, grain, stalks) is laid on last (`only`).
"""
import json
import math
import shutil
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import climb_weapons as W  # noqa: E402
from climb_weapons import Cut, curve, oval, stroke  # noqa: E402

ROOT = W.ROOT
ART = W.SHEETS
OUT = ART
TRIES = ROOT / "art/tests/menus_0102/finds_a"
INK = (26, 19, 34)
W.F.flat = lru_cache(None)(W.F.flat)         # his painted sheet pressed flat takes ten seconds and is asked for three times

WOOD = {"wood": (220, 163, 98), "grain": (168, 112, 62), "cut": (238, 200, 146)}
TAPE = {"white": (238, 240, 246), "fold": (205, 211, 226)}
ICE = {"ice": (106, 196, 244), "fold": (64, 154, 218), "pale": (186, 231, 252)}          # Frost's


# --- The hockey stick ---

LEAN = 22               # how far its shaft leans back from upright: so much more than a right angle stands between shaft and blade, and the blade lies level.
#                         At 24 its toe ran out of the game's picture of him when he raises it for three joined blocks.


def bend(a, b, c, n=14):
    """From a round the corner b to c."""
    return [tuple((1 - t) ** 2 * p + 2 * t * (1 - t) * q + t * t * r for p, q, r in zip(a, b, c)) for t in (i / n for i in range(n + 1))]


class Shaft:
    """Places along the stick: `up` px from its heel, `out` px from its middle line to the front. Its sole lies on y = 0."""

    def __init__(self, lean):
        self.s, self.c = math.sin(math.radians(lean)), math.cos(math.radians(lean))

    def __call__(self, up, out=0):
        return -self.s * up + self.c * out, -self.c * up - self.s * out


def stick(k=2, lean=LEAN, long=740, wide=58, tape=(300, 740), free=(), blade=1.0, only=False):
    """The stick as it is held: grip up and back, blade down and forward, flat on the road. `tape`: from where to where its grip is wound;
    `free`: where a fist lies (from, to): no winding ends there. `blade`: its size."""
    at, w, b = Shaft(lean), wide / 2, blade
    top = at(long, 0)
    c = Cut((top[0] - wide, top[1] - 30, 200 * b + 14, 16), k)
    # The wood: shaft, heel and blade are one piece, both corners are bent, the blade grows towards its round toe.
    heel, root = (-w * (at.c + at.s * at.s / at.c), 0), 68 * b
    inner = at((root - at.s * w) / at.c, w)
    toe = [(104 * b, -75 * b), (142 * b, -82 * b), (168 * b, -80 * b), (184 * b, -62 * b), (187 * b, -36 * b), (179 * b, -12 * b), (160 * b, 0)]
    wood = [at(long, -w), at(long, w), *bend(at(112 * b, w), inner, (50 * b, -69 * b)), *curve(toe, shut=False), *bend((16, 0), heel, at(58, -w))]
    # Tape in Frost's blue round the blade, its heel stays wood: a little thicker than what it goes round.
    edge = lambda x: [(x + 9 * b, -100 * b), (x - 3 * b, 12)]
    bound = [*edge(36 * b), (230 * b, 12), (230 * b, -110 * b)]
    thick = [(x + (2 if x > 150 * b else 0), y + (-3.5 if y < -20 else 3)) for x, y in wood]
    grip = [at(tape[0], -w - 2), at(tape[0] + 6, w + 2), at(tape[1], w + 2), at(tape[1], -w - 2)]
    knob = curve([at(long - 33, -w - 1), at(long - 25, -w - 6), at(long - 7, -w - 6), at(long + 2, -w + 3), at(long + 3, w - 4), at(long - 6, w + 6), at(long - 24, w + 6), at(long - 32, w + 1)], n=6)
    lines = [36 * b + 33 * b * i for i in range(1, 5)]
    steps = [u for u in range(round(tape[0]) + 44, round(tape[1]) - 50, 46) if not any(a - 34 < u < z + 20 for a, z in free)]
    wind = lambda u: (at(u, -w - 2), at(u + 24, w + 2))
    if not only:
        c.lay(wood, WOOD["wood"])
        blue = c.lay(thick, ICE["ice"], bound)
        for x in lines:
            # Where one winding lies over the last one it throws a little shade on it.
            a, z = edge(x)
            c.lay([(a[0] - 9 * b, a[1]), a, z, (z[0] - 9 * b, z[1])], ICE["fold"], blue)
        white = c.lay(grip, TAPE["white"])
        for u in steps:
            p, q = wind(u)
            d = at(-11, 0)
            c.lay([p, q, (q[0] + d[0], q[1] + d[1]), (p[0] + d[0], p[1] + d[1])], TAPE["fold"], white)
        c.lay(knob, TAPE["white"])
        return c
    # The last lines: none of them ends outside the stick's own edge.
    whole = c.mask(wood)
    for m in (ImageChops.multiply(c.mask(thick), c.mask(bound)), c.mask(grip), c.mask(knob)):
        whole = ImageChops.lighter(whole, m)
    for x in (36 * b, *lines):
        c.line(edge(x), 4.4, whole, shut=False, colour=INK)
    for u in steps:
        c.line(wind(u), 4.4, whole, shut=False, colour=INK)
    c.line(grip[:2], 4.4, whole, shut=False, colour=INK)
    c.line([at(long - 33, -w - 2), at(long - 31, w + 2)], 4.4, whole, shut=False, colour=INK)
    # The grain: long hairs that run with the shaft, the lowest one round the heel into the blade.
    free = tape[0] - 26
    hairs = [[at(104 + (free - 104) * i / 9, -.16 * w + 1.5 * math.sin(i * .8)) for i in range(10)], [at(free - 96 + 84 * i / 9, .34 * w + 1.2 * math.sin(i * .7)) for i in range(10)],
             curve([at(150, .36 * w), at(104, .3 * w), at(70, .1 * w), (2 * b, -30 * b), (24 * b, -25 * b)], shut=False)]
    for line in hairs:
        c.lay(stroke(line, 3.4, 1.8), WOOD["grain"], wood)
    return c


# In his hand: his fist is so far over the road when his arm is as it was drawn, px of his sheet; the blade stays `over` above it.
FIST, OVER = (490, 352), 9
STONE = 480 + 387 - FIST[1]
HELD_UP = (STONE - OVER) / Shaft(LEAN).c
W.MADE["stick"] = stick
W.HELD["stick"] = {"long": HELD_UP + 188, "tape": (HELD_UP - 168, HELD_UP + 188), "free": [(HELD_UP - 78, HELD_UP + 78)]}
W.KIT["stone_stick"] = ("stone", "stick", .5, 0, Shaft(LEAN)(HELD_UP), FIST, (150, 0), (96, -38), None)
W.DENTED += ("stick",)


# --- The pouch of chillies ---

CLOTH = {"cloth": (142, 30, 50), "fold": (98, 18, 40), "turned": (170, 46, 62), "inside": (54, 14, 30)}
CORD = {"cord": (82, 166, 70), "knot": (112, 190, 88)}
CHILLI = {"near": (236, 70, 44), "far": (206, 42, 38), "cap": (88, 166, 60), "stalk": (128, 196, 80)}
FLAME = {"out": (242, 130, 36), "in": (253, 216, 108)}


def pepper(way, thick, stalk=1.0, curl=1):
    """One chilli along the points of `way`, from its green cap to its point. Its body, its cap and its stalk as outlines."""
    way = curve(way, shut=False, n=24)
    far = [0.0]
    for p, q in zip(way, way[1:]):
        far.append(far[-1] + math.hypot(q[0] - p[0], q[1] - p[1]))
    way = [tuple(float(np.interp(far[-1] * i / 40, far, [p[m] for p in way])) for m in (0, 1)) for i in range(41)]
    cap = way[0]
    broad = lambda t: thick / 2 * float(np.interp(t, (0, .07, .18, .4, .62, .82, .94, 1), (.66, .92, 1, .9, .7, .44, .22, .07)))
    left, right = [], []
    for i, (x, y) in enumerate(way):
        a, b = way[max(0, i - 1)], way[min(40, i + 1)]
        n = math.hypot(b[0] - a[0], b[1] - a[1])
        u, v, w = (b[0] - a[0]) / n, (b[1] - a[1]) / n, broad(i / 40)
        left.append((x + v * w, y - u * w))
        right.append((x - v * w, y + u * w))
    n = math.hypot(way[3][0] - way[0][0], way[3][1] - way[0][1])
    u, v, r = (way[3][0] - way[0][0]) / n, (way[3][1] - way[0][1]) / n, thick / 2
    on = lambda s, o: (cap[0] + u * s * r - v * o * r, cap[1] + v * s * r + u * o * r)          # s along it, o across
    hat = [on(*p) for p in ((-.46, -.36), (-.2, -.8), (.3, -1.08), (.92, -1.0), (.5, -.52), (1.2, -.2), (.56, .1), (1.2, .46), (.5, .64), (.84, 1.04), (.26, 1.06), (-.2, .8), (-.46, .36))]
    bent = curve([on(-.1, 0), on(-.1 - .7 * stalk, .05 * curl), on(-.1 - 1.25 * stalk, .34 * curl), on(-.1 - 1.65 * stalk, .84 * curl)], shut=False, n=5)
    return left + right[::-1], hat, stroke(bent, .62 * r, .84 * r)


def fire(at, h, lean=0):
    """A small flame that stands on a point: its outside and its heart."""
    out = curve([(0, .12), (-.27, .02), (-.38, -.22), (-.28, -.5), (-.15, -.37), (-.07, -.68), (.1, -1.0), (.14, -.66), (.27, -.47), (.38, -.2), (.25, .04)], n=8)
    heart = curve([(0, .03), (-.17, -.05), (-.2, -.24), (-.06, -.4), (.03, -.6), (.12, -.38), (.2, -.2), (.15, -.03)], n=8)
    put = lambda p: [(at[0] + x * h - y * lean * h, at[1] + y * h) for x, y in p]
    return put(out), put(heart)


def chilli(k=2, fat=1.0, big=1.0, only=False):
    """The pouch as it hangs from a fist round its neck: the cord lies on (0, 0), the chillies look out above it. `fat`: its belly; `big`: the chillies."""
    f, b = fat, big
    c = Cut((-122 * f, -270 * b, max(124 * f, 200 * b), 236), k)
    belly = curve([(-32, 2), (-46 * f, 32), (-84 * f, 84), (-108 * f, 142), (-96 * f, 194), (-54 * f, 219), (2, 225), (60 * f, 219), (102 * f, 192), (111 * f, 138), (86 * f, 80), (48 * f, 32), (33, 2)])
    back = curve([(-70, -84), (-52, -106), (-22, -98), (8, -112), (34, -131), (58, -126), (78, -90), (40, -66), (-36, -66)])
    hem = [(-73, -85), (-55, -93), (-34, -77), (-11, -91), (13, -75), (37, -91), (60, -78), (82, -86)]
    collar = curve(hem, shut=False) + curve([(82, -86), (62, -52), (38, -18), (33, 6)], shut=False) + curve([(-32, 6), (-37, -18), (-57, -52), (-73, -85)], shut=False)
    # Two stand in it with their stalks up, one hangs out over the edge, and its point burns.
    left = pepper([(-48 * b, -152 * b), (-38 * b, -100 * b), (-8, -30)], 56 * b, .9, -1)
    mid = pepper([(8 * b, -182 * b), (3 * b, -110 * b), (6, -20)], 58 * b, .9, 1)
    lit = pepper([(58 * b, -108 * b), (92 * b, -84 * b), (128 * b, -94 * b), (150 * b, -128 * b), (153 * b, -170 * b)], 52 * b, .72, .5)
    out, heart = fire((153 * b, -171 * b), 94 * b, .04)
    bands = [curve([(-38, y - 10), (-20, y - 6), (0, y - 4), (20, y - 6), (39, y - 10), (39, y + 3), (20, y + 7), (0, y + 9), (-20, y + 7), (-38, y + 3)]) for y in (-9, 9)]
    ends = [stroke(curve(p, shut=False), 14, 13) for p in ([(-2, 8), (-24, 40), (-32, 78), (-48, 104)], [(4, 8), (22, 46), (24, 82), (42, 112)])]
    knots = [oval(-48, 107, 13, 14), oval(43, 114, 13, 14)]
    folds = [[(-26, 14), (-14, 16), (-40 * f, 92), (-62 * f, 128)], [(-6, 16), (6, 16), (4, 84), (-8 * f, 132)], [(16, 16), (27, 14), (62 * f, 98), (72 * f, 128), (40 * f, 88)],
             stroke(curve([(-84 * f, 212), (-62 * f, 184), (-34 * f, 166)], shut=False), 17, 2), stroke(curve([(-50 * f, 226), (-34 * f, 204), (-14 * f, 192)], shut=False), 12, 2),
             stroke(curve([(86 * f, 210), (66 * f, 180), (38 * f, 160)], shut=False), 17, 2)]
    tucks = [[(-28, -14), (-18, -12), (-38, -62), (-54, -74)], [(-5, -12), (6, -12), (4, -52), (-8, -74)], [(18, -12), (28, -14), (50, -62), (42, -72)]]
    # One over the other: a shape, its colour, whether it has a line of its own (its neighbour is of nearly the same tone), and on what alone it lies.
    sheets = [(back, CLOTH["inside"], 0, None)]
    for (body, hat, stem), tone in ((left, "far"), (mid, "near")):
        sheets += [(stem, CHILLI["stalk"], 0, None), (body, CHILLI[tone], 1, None), (hat, CHILLI["cap"], 1, None)]
    sheets += [(belly, CLOTH["cloth"], 0, None), *((p if len(p) > 9 else curve(p), CLOTH["fold"], 0, belly) for p in folds), (collar, CLOTH["turned"], 1, None), *((curve(p), CLOTH["fold"], 0, collar) for p in tucks)]
    sheets += [(lit[2], CHILLI["stalk"], 1, None), (lit[0], CHILLI["near"], 1, None), (lit[1], CHILLI["cap"], 1, None), (out, FLAME["out"], 0, None), (heart, FLAME["in"], 0, None)]
    sheets += [*((p, CORD["cord"], 0, None) for p in ends), *((p, CORD["knot"], 0, None) for p in knots), *((p, CORD["cord"], 0, None) for p in bands), (oval(1, 1, 18, 17), CORD["knot"], 1, None)]
    return laid(c, sheets, only)


def laid(c, sheets, only, wide=4.6):
    """The sheets one over the other; `only` the lines that the ink does not find by itself, each inside its own edge and under whatever lies on it."""
    for shape, colour, line, on in sheets:
        if not only:
            c.lay(shape, colour, *(() if on is None else (on,)))
        elif on is None:
            c.hole(shape)
            if line:
                edge(c, shape, wide)
    return c


def edge(c, shape, wide):
    """An ink line inside the shape's own edge, round at every corner."""
    m, r = Image.new("L", c.big, 0), wide * c.z
    d = ImageDraw.Draw(m)
    for (ax, ay), (bx, by) in zip(shape, [*shape[1:], shape[0]]):
        n = max(1, round(math.hypot(bx - ax, by - ay) / .6))
        for i in range(n):
            x, y = (ax + (bx - ax) * i / n - c.box[0]) * c.z, (ay + (by - ay) * i / n - c.box[1]) * c.z
            d.ellipse([x - r, y - r, x + r, y + r], fill=255)
    c.lay(m, INK, shape)


W.MADE["chilli"] = chilli
W.HELD["chilli"] = {}
W.KIT["thorn_chilli"] = ("thorn", "chilli", .5, 4, (0, -4), (322, 352), (14, -118), (14, -118), None)
W.DENTED += ("chilli",)


# --- Made as the older ones are ---

# By themselves: turned so far clockwise, and for a card thicker and shorter than in a hand.
W.CARD["stick"] = (-7, {"long": 590, "wide": 76, "tape": (322, 590), "blade": 1.3})
W.CARD["chilli"] = (3, {"fat": 1.16, "big": 1.02})
W.SHOP["stick"], W.SHOP["chilli"] = (488, 488), (344, 488)

OF = {"stick": "stone_stick", "chilli": "thorn_chilli"}
CLEAR = {"stick": 13, "chilli": 5}          # how far the last lines keep off his fist


def hand(which):
    """His sheet, and his entry beside the tries. The thin lines are laid on by himself here: never over his fist."""
    name = OF[which]
    kind, _, scale, angle, grip, fist, *_ = W.KIT[name]
    W.INTO = TRIES
    TRIES.mkdir(parents=True, exist_ok=True)
    dented, W.DENTED = W.DENTED, ()
    try:
        W.hand(name)
    finally:
        W.DENTED = dented
    f = TRIES / f"hero_{name}@2x.webp"
    sheet = Image.open(f).convert("RGBA")
    e, was = json.loads((TRIES / "heroes_new.json").read_text(encoding="utf-8"))[name]["arm"], W.heroes()[kind]["arm"]
    x, y, w, h = e["rect"]
    # Where the old arm piece lies in the new one: the pin is the same spot.
    ox, oy = (e["pin"][i] - e["rect"][i] - was["pin"][i] + was["rect"][i] for i in (0, 1))
    thin = W.laid(W.MADE[which](only=True, **W.HELD[which]).out(), scale, angle, W.made_at(which, grip), (fist[0] + ox, fist[1] + oy), (w, h))
    arm = Image.new("L", (w, h), 0)
    arm.paste(W.gripping(kind).getchannel("A"), (ox, oy))
    arm = ImageChops.invert(arm.filter(ImageFilter.MaxFilter(CLEAR[which])))
    inside = sheet.crop((x, y, x + w, y + h)).getchannel("A").filter(ImageFilter.MinFilter(3))
    thin.putalpha(ImageChops.multiply(ImageChops.multiply(thin.getchannel("A"), arm), inside))
    sheet.alpha_composite(thin, (x, y))
    W.H.bled(sheet, 6).save(f, lossless=True, quality=80, method=4, exact=True)
    if OUT != TRIES:
        shutil.copyfile(f, OUT / f.name)


def alone(which):
    """By itself, for the cards: as high as the others, as wide as it is."""
    _, size = W.closing((which, None, str(OUT)))
    f = OUT / f"weapon_{which}@2x.webp"
    box = Image.open(f).convert("RGBA").getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox()
    assert box[0] > 1 and box[1] > 1 and box[2] < size[0] - 1 and box[3] < size[1] - 1, (which, size, box)          # nothing cut off
    print(f"weapon_{which}: {size}, seen {box}")


# --- At work, 352 x 214: both heroes are in it ---

FOOT, TABLE = (780, 1500), (2100, 1700)


def stands(name, *pose):
    """A hero put together from his sheet in a pose of his own (near leg, far leg, arm, lean), kept where the cards' pen finds it. Gives its name there."""
    H = W.H
    was = H.JSON, H.ART
    if name in OF.values():          # the fresh sheet lies beside its entry, wherever the pictures go
        H.JSON, H.ART = TRIES / "heroes_new.json", TRIES
    else:
        H.JSON, H.ART = W.DATA, ART
    try:
        im = H.posed(name, *pose, size=TABLE, foot=FOOT, border=False)
    finally:
        H.JSON, H.ART = was
    figures = TRIES / "figures"
    figures.mkdir(exist_ok=True)
    f = figures / f"{name}_poses.webp"
    im.save(f, lossless=True, quality=60, method=2, exact=True)
    return f.stem


def put(C, p, name, x, y, k, rot=0, shadow=None):
    """One of those, his feet's middle on x, y, `k` units for one px of his sheet, with the line round him that every figure there has."""
    if shadow:
        C.foot(p, x + shadow[0], y - 1, shadow[1])
    was, C.FROM = C.FROM, TRIES / "figures"
    try:
        C.thing(p, name, x, y, FOOT, k, rot, line=0, wide=2.7)
    finally:
        C.FROM = was


def iced(C, p, x, y, w, h, rot, inside):
    """Somebody in a square block of ice that slides along: its front, its top and the side to the light, his picture in it."""
    X, Y = w * .17, h * .15
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">')
    front = [(0, -h + 5), (6, -h), (w - 6, -h), (w, -h + 5), (w, -3), (w - 4, 0), (5, 0), (0, -4)]
    top = [(5, -h), (5 + X, -h - Y), (w - 4 + X, -h - Y), (w - 4, -h)]
    side = [(w, -h + 4), (w + X, -h - Y + 5), (w + X, -Y - 2), (w, -2)]
    p.path(C.poly(front), "#3a7399")
    k = p.clip(C.poly(front))
    p.raw(f'<g clip-path="url(#{k})">')
    inside(p, w * .5, -h * .04)
    p.path(C.poly(front), "#9fdcf8", op=.34)
    for a, b in ((.06, .12), (.24, .05), (.78, .09)):
        p.path(C.poly([(w * a, 0), (w * (a + b), 0), (w * (a + b) + h * .5, -h), (w * a + h * .5, -h)]), "#effaff", op=.42)
    p.raw("</g>")
    p.path(C.poly(side), "#5fb0df", 2.8)
    p.path(C.poly(top), "#effaff", 2.8)
    p.path(C.poly(front), "none", 2.9)
    p.path(f"M6 {-h + 26}V{-h + 7}H20", "none", 3, "#ffffff")
    p.raw("</g>")


def deed_stick(C, p):
    """Frost has frozen one, Stone knocks him along the road, and the small ones before him fly like skittles."""
    C.ground(p, "stone", .68, .48)
    put(C, p, stands("frost", 6, -8, -36, -2), 31, 191, .128, shadow=(2, 56))
    C.hit(p, 212, 187, 20)          # behind the blade: its blue tape stays seen
    put(C, p, stands("stone_stick", 20, -22, -14, 12), 80, 208, .15, shadow=(2, 92))
    C.foot(p, 262, 206, 84)
    C.dashes(p, 228, 158, 0, 3, 34, 13)
    for x, y, a in ((250, 113, -112), (290, 101, -80), (306, 139, -40)):
        C.dashes(p, x, y, a, 3, 16, 10)
    iced(C, p, 232, 205, 56, 60, -5, lambda p, x, y: C.mossling(p, x, y, 56, 0, False))
    for x, l, w, a in ((228, 17, 9, -150), (240, 12, 7, -115)):
        C.shard(p, x, 207, l, w, a, 2.2)
    C.sprout(p, 240, 96, 45, -40, "hurt", False)
    C.sprout(p, 292, 79, 47, 20, "hurt", False)
    C.sprout(p, 308, 131, 44, 66, "hurt", False)
    C.hit(p, 304, 170, 14)
    C.sprout(p, 322, 206, 46, 20, "hurt")


RED, AMBER = ("#c8402f", "#7e2030", "#ea7a58"), ("#e38a32", "#9c4c26", "#f5c070")


def blaze(C, p, x, y, h, col, w, lean=6):
    """One of Thorn's flowers that Fire has lit: a dark heart with a flame in it."""
    C.flower(p, x, y, h, col, lean)
    X, Y, R = x + lean, y - h, h * .3
    p.oval(X + 1.5, Y, R * .58, R * .62, "#3c1420")
    C.lick(p, X + 1.5, Y + R * .5, R * 1.25, 6, 2)
    p.solid(f"M{x - w} {y + 5}Q{x - w * .8} {y - 6} {x - w * .2} {y - 7}Q{x + w * .7} {y - 7} {x + w} {y + 5}Q{x} {y + 9} {x - w} {y + 5}Z", "#7a5438", "#523527", "#9c7350", 2.6, 3, 1.6)


def deed_chilli(C, p):
    """Thorn has sown, Fire has lit what grew, and it spits fire."""
    C.ground(p, "thorn", .6, .45, floor=156)
    put(C, p, stands("fire", 6, -6, 2, 2), 165, 188, .114, shadow=(0, 60))
    put(C, p, stands("thorn_chilli", 0, 0, 0, 0), 37, 207, .149, shadow=(4, 94))
    C.tadpole(p, 320, 106, 56, 10, "hurt", False)
    C.foot(p, 316, 205, 76)
    C.mossling(p, 316, 207, 76, 6, False)
    blaze(C, p, 234, 186, 98, AMBER, 17)
    blaze(C, p, 203, 211, 55, RED, 14)
    C.ball(p, 284, 84, 10.5, -2)
    C.ball(p, 260, 155, 10.5, 2)
    C.burst(p, 304, 82, 16, 9)
    C.burst(p, 286, 158, 16, 9)
    for x, y, h, a in ((306, 136, 19, -12), (326, 133, 24, 4)):
        C.lick(p, x, y, h, a, 2.2)


def deed(which):
    import climb_cards as C
    C.TMP.mkdir(exist_ok=True)
    p = C.Pen(352, 214)
    globals()["deed_" + which](C, p)
    im = C.shoot(p.svg(), 352, 214, C.Z).resize((704, 428), Image.LANCZOS).convert("RGB")
    im.save(OUT / f"ui_deed_{which}@2x.webp", quality=92, method=5)
    print(f"ui_deed_{which}: {im.size}")



# --- To look at ---

DARK, LIGHT, OLDER = (38, 32, 47), (214, 206, 190), {"stick": ("stone_pan", "weapon_pan", "ui_deed_pan"), "chilli": ("thorn_seeds", "weapon_seeds", "ui_deed_seeds")}


def figure(name, arm=0):
    """Him whole, as the game puts him together, with the dark line the game lays round him."""
    from climb_ink import rim
    f = TRIES / "figures" / f"{stands(name, 0, 0, arm, 0)}.webp"
    im = Image.open(f).convert("RGBA")
    at = im.getbbox()
    return rim(im.crop(at), 15), at


def measures():
    """What the game needs to know: how high over the road and how far from his feet all of it is, in the game's px. RoadBody paints 212 to the right and 292 up, with
    about 3 for the line round him; the poses are RoadPose's: arm, lean, x, how big."""
    book = json.loads((TRIES / "heroes_new.json").read_text(encoding="utf-8"))
    rest = {"arm 0": (0, 0, 0, 1)}
    poses = {"stone_stick": (214 / 1080, {**rest, "stands in a fight": (-7, 0, 0, 1), "raised, his own blow": (-74, -8, -7, 1), "raised, three joined": (-82, -11.5, -12, 1.33),
                                          "his own blow lands": (40, 12, 9, 1), "as he holds the hammer in the town": (60, 0, 0, 1)}),
             "thorn_chilli": (200 / 1000, {**rest, "as he holds the seed bag in the town": (22, 0, 0, 1), "raised, three joined": (-32, -6, -5, 1)})}
    for name, (unit, moves) in poses.items():
        e = book[name]
        (bx, by), (sx, sy), (ax, ay) = e["body"]["pin"], e["body"]["shoulder"], e["arm"]["pin"]
        sole = max(e[k]["sole"][1] - e[k]["pin"][1] + e["body"][h][1] - by for k, h in (("leg", "hip"), ("farLeg", "farHip"))) * unit
        x, y, w, h = e["arm"]["rect"]
        sheet = Image.open(TRIES / f"hero_{name}@2x.webp").convert("RGBA")
        assert sheet.size == (e["w"], e["h"]), name
        solid = np.argwhere(np.asarray(sheet.crop((x, y, x + w, y + h)).getchannel("A")) > 128) + .5
        for what, (arm, lean, far, big) in moves.items():
            around = lambda X, Y, a: (X * math.cos(math.radians(a)) - Y * math.sin(math.radians(a)), X * math.sin(math.radians(a)) + Y * math.cos(math.radians(a)))
            jx, jy = around((sx - bx) * unit, (sy - by) * unit, lean)
            X, Y = around((solid[:, 1] + x - ax) * unit * big, (solid[:, 0] + y - ay) * unit * big, arm)
            X, Y = X + jx + far, Y + jy - sole
            over = -Y.max()
            bad = "" if over > -2 else "   <- this weapon needs an angle of its own here"
            bad += "" if X.max() < 212 - 3 and -Y.min() < 292 - 3 else "   <- out of his picture"
            print(f"{name}, {what}: {X.max():.0f} to the right, {-Y.min():.0f} up, its lowest {abs(over):.1f} {'over' if over >= 0 else 'UNDER'} the road{bad}")


def look():
    """Everything big and as small as it is used, on a dark and on a light ground, each beside the older one of its kind."""
    from PIL import ImageFont
    small = lambda im, h: im.convert("RGBa").resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS).convert("RGBA")
    page = Image.new("RGB", (2260, 2 * 1560), (70, 64, 84))
    d, font = ImageDraw.Draw(page), ImageFont.load_default(26)

    def row(x, y, w, h, ground, things, foot=14):
        """Things side by side on a ground, all standing on its lower edge."""
        page.paste(ground, (x, y, x + w, y + h))
        gap = (w - sum(t.width for t in things)) // (len(things) + 1)
        at = x + gap
        for t in things:
            page.paste(t, (at, y + h - foot - t.height), t)
            at += t.width + gap
    for i, which in enumerate(OF):
        old, weapon, deed_ = OLDER[which]
        art = lambda name, of: Image.open(of / f"{name}@2x.webp").convert("RGBA")
        men = [figure(OF[which])[0], figure(old)[0]]
        things = [art("weapon_" + which, OUT), art(weapon, ART)]
        deeds = [art("ui_deed_" + which, OUT), art(deed_, ART)]
        y = i * 1560 + 44
        d.text((20, y - 36), f"{which}: new left, {old.split('_')[1]} (in the game) right", fill=(255, 255, 255), font=font)
        for k, ground in enumerate((DARK, LIGHT)):
            x = 20 + k * 1120
            row(x, y, 1100, 620, ground, [small(m, 580) for m in men])
            row(x, y + 630, 620, 400, ground, [small(t, 370) for t in things])
            row(x + 630, y + 630, 470, 400, ground, [*(small(m, 130) for m in men), *(small(t, 60) for t in things)])
            page.paste(ground, (x, y + 1040, x + 1100, y + 1500))
        for k, t in enumerate(deeds):
            page.paste(t.convert("RGB"), (40 + k * 724, y + 1056))
        for k, t in enumerate(deeds):
            page.paste(small(t, 103).convert("RGB"), (1500 + k * 190, y + 1070))
            page.paste(small(t, 206).convert("RGB"), (1500 + k * 360, y + 1200))
    page.save(TRIES / "look.jpg", quality=93)
    print(TRIES / "look.jpg", page.size)


def main():
    global OUT
    words = sys.argv[1:]
    if "--into" in words:
        at = words.index("--into")
        OUT = Path(words[at + 1]).resolve()
        OUT.mkdir(parents=True, exist_ok=True)
        del words[at:at + 2]
    jobs = {"hand": hand, "alone": alone, "deed": deed}
    if words and words[0] in ("look", "measures"):
        return look() if words[0] == "look" else measures()
    if words and (words[0] not in jobs or any(w not in OF for w in words[1:])):
        sys.exit(__doc__)
    for what in words[:1] or jobs:
        for which in words[1:] or OF:
            jobs[what](which)


if __name__ == "__main__":
    main()
