#!/usr/bin/env python3
"""What lies, flies and hangs round the Llama, the tenth hero (2026-12-27): the woollen hats he puts on everybody, the thread from bobble to bobble with its ball, the endless
scarf that ties two heroes together, the tufts that fly when his wool is back, and what he spits. Drawn by hand here on the table of climb_hare_things.py, in the hand of all
the others: flat colours, light and shade as planes with hard edges, a dark line round everything, thick outside and thin inside. The Llama himself, his weapons and his blocks:
climb_llama.py.

  python scripts/climb_llama_things.py game                  all of it into src/assets/art, a few seconds. Then python scripts/unity_art.py
  python scripts/climb_llama_things.py game road_hat         only these
  python scripts/climb_llama_things.py <folder> [name ...]   only to look: every piece big, and `together.png`, as big as in a fight and twice as big, on frogs in the dark wood
  python scripts/climb_llama_things.py <folder> together     only that sheet, with his signs (climb_kit.py) and his cards (climb_cards.py) as well
  python scripts/climb_llama_things.py <folder> hats         where a hat sits on each monster (HATS): `hats.json` for the game, `hats.png` with all of them wearing theirs

One design px is one px of the picture, 2 px one of the road. Light from the upper right. His sign is blue AND white: blue alone could be the Ranger's or Frost's.
A hat's lower middle is its picture's lower middle; its bobble, where the thread begins, is at BOBBLE. Thread and scarf go on without a seam, end to end and picture to picture.
"""
import json
import math
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import curve, oval, strip, turned  # noqa: E402
from climb_hare_things import Board, Round, finished  # noqa: E402
from climb_hyena import ART, HOLE, kept, rimmed  # noqa: E402

BOOK = HERE.parent / "unity" / "Assets" / "Resources" / "Data" / "foes.json"

BLUE, LIT, SHADE, DEEP = "3a5cff", "7f97ff", "2440c4", "131f63"          # his blue, the light on it, in the shade, the deepest
WOOL, DIM = "fff8ea", "d3cbdc"                                          # white wool, and in the shade
LINE = 5.2                                                              # the line round everything, px of the picture: 2.6 of the road, as on the small monsters


def round_of_wool(x, y, r, n, seed=1, deep=.13, squash=1.0):
    """A bobble's outline: so many soft bumps, no two the same."""
    rnd = np.random.default_rng(seed)
    cut = np.cumsum(rnd.uniform(.82, 1.18, n))
    cut = np.concatenate([[0], cut]) / cut[-1] * 2 * math.pi - 1.9
    out = []
    for a, b in zip(cut[:-1], cut[1:]):
        for u in np.linspace(0, 1, 9)[:-1]:
            g = a + (b - a) * u
            q = r * (1 - deep + deep * math.sin(math.pi * u) ** .62)
            out.append((x + q * math.cos(g), y + q * squash * math.sin(g)))
    return np.array(out)


# --- the hat with its bobble: `road_hat` for the small ones, `road_hat_big` for the big ones, the lines as thick on both ---------

HAT, BIG = (104, 108), (232, 236)
BOBBLE = {"road_hat": (53, 26), "road_hat_big": (118, 54)}
LOW = (47.5, 58)                                                        # between these heights over its foot its crown has a white stripe, the rest of it is blue


def hat(t, w, h, big=False):
    """Seen from the front and a little from above, so that it sits on a head: its brim comes down in the middle. `s`: how much bigger than the small one."""
    s = 2.24 if big else 1
    foot, mid, line = h - 7.5, w / 2, 3.6 if big else 3.4
    Y = lambda y: foot - y * s
    dome = Round(mid, [(Y(77), 9 * s), (Y(72), 18 * s), (Y(64), 26.5 * s), (Y(52), 32.5 * s), (Y(38), 35.5 * s), (Y(20), 37 * s)], (.20, .13))
    brim = Round(mid, [(Y(30), 38.5 * s), (Y(27.5), 41 * s), (Y(20), 43 * s), (Y(11), 42.5 * s), (Y(6.5), 40 * s)], (.13, .13))
    # its crown in broad stripes: blue, white, blue
    t.piece(dome.skin(), BLUE, 0)
    keep = t.cover(dome.skin())
    white = t.cover(dome.skin(Y(LOW[1]), Y(LOW[0])))
    shade = dome.skin(Y(80), Y(16), 122, 180, 6)
    t.lay(shade, SHADE, inside=keep)
    t.lay(dome.skin(Y(80), Y(16), 30, 56, 0), LIT, inside=keep)
    t.lay(dome.skin(Y(LOW[1]), Y(LOW[0])), WOOL, inside=keep)
    t.lay(shade, DIM, inside=keep * white)
    # a few stitches
    for y, n, high in [(64.5, 7, 3.2), (52.7, 11, 2.7), (42.6, 13, 3), (34.4, 13, 3)] if big else [(39, 5, 5)]:
        colour = "a79cc0" if LOW[0] < y < LOW[1] else DEEP
        for g in np.linspace(18, 162, n):
            wide = 144 / n * .30
            p = [tuple(dome.at(Y(y + high * a), g + wide * b)) for a, b in ((1, -1), (-1, 0), (1, 1))]
            t.lay([strip(p[:2], [line, line], 2), strip(p[1:], [line, line], 2)], colour, inside=keep)
    for y in LOW: dome.line(t, Y(y), line)
    # the brim, turned up and thick, in ribs
    t.piece(brim.skin(), WOOL, line + .6)
    keep = t.cover(brim.skin())
    t.lay(brim.skin(Y(34), Y(4), 128, 180, 3), DIM, inside=keep)
    ribs = 16 if big else 8
    for g in np.linspace(0, 180, ribs + 1)[1:-1]:
        t.lay(strip([tuple(brim.at(Y(y), g)) for y in (27.5, 20, 9)], [line * .5, line, line * .7], 6), "4a4468", inside=keep)
    # its bobble
    x, y = BOBBLE["road_hat_big" if big else "road_hat"]
    r = 19.4 * s
    bobble = round_of_wool(x, y, r, 13 if big else 9, 4)
    t.piece(bobble, WOOL, line + .6)
    keep = t.cover(bobble)
    t.lay(oval(x - 1.02 * r, y + .36 * r, .86 * r, 1.28 * r), DIM, inside=keep)
    marks = ((190, .52, .34), (222, .28, .36), (255, .55, .34), (290, .24, .34), (322, .56, .32), (5, .30, .34), (35, .60, .30), (70, .32, .36), (104, .58, .32), (150, .34, .32)) if big else (
        (205, .44, .46), (262, .36, .50), (318, .44, .42), (14, .38, .46), (76, .36, .50), (140, .34, .46))
    for a, far, long in marks:
        a = math.radians(a)
        p = np.array([math.cos(a), math.sin(a)]) * r
        q = [tuple((x, y) + p * k + np.array([-p[1], p[0]]) * bow) for k, bow in ((far, -.06), (far + long * .5, .07), (min(.93, far + long), -.02))]
        t.lay(strip(q, [line * .3, line * .8, line * .5], 6), "8f86ad", inside=keep)


# --- the thread, 128 x 22, and its ball, 88 x 88 -----------------------------------------------------------------------------------

def ply(x, y, long, high, lean):
    """One turn of a strand: a fat leaning bean from edge to edge of the thread."""
    a, b = long * .5, high * .5
    return curve([(x - lean - a * .86, y + b * .62), (x - lean * .62 - a * .72, y - b * .10), (x + lean * .4 - a * .62, y - b * .86), (x + lean + a * .15, y - b * 1.02), (x + lean + a * .86, y - b * .62),
                  (x + lean * .62 + a * .72, y + b * .10), (x - lean * .4 + a * .62, y + b * .86), (x - lean - a * .15, y + b * 1.02)], 8)


def wool(t):
    """Two strands twisted round each other, laid three pictures long: the middle one is cut out (`SEAMLESS`)."""
    turn = 16
    for i in range(4, 3 * 128 // turn - 4):
        t.piece(ply((i + .5) * turn, 11, turn * 1.28, 12, 5.2), (WOOL, BLUE)[i % 2], 2.6)


def ball(t):
    """Wound this way and that, white and blue. It rolls, so nothing on it says where the light is."""
    c, r, lean = 44, 36, math.radians(24)
    keep = t.cover(oval(c, c, r, r))

    def wound(lat, turn):
        """What one sees of a thread that lies round it at this latitude, about an axis turned by so many degrees; its two ends go on beyond the ball."""
        lat = math.radians(lat)
        g0 = math.asin(np.clip(-math.tan(lat) * math.tan(lean), -1, 1))
        g = np.linspace(g0, math.pi - g0, 28)
        q = np.stack([r * math.cos(lat) * np.cos(g), -r * math.sin(lat) * math.cos(lean) + r * math.cos(lat) * math.sin(lean) * np.sin(g)], 1)
        return turned(np.concatenate([q[:1] * 1.4, q, q[-1:] * 1.4]), turn, to=(c, c))

    def bundle(turn, lats, first=0, inside=1):
        for i, (lo, hi) in enumerate(zip(lats[:-1], lats[1:])):
            t.piece(np.concatenate([wound(hi, turn), wound(lo, turn)[::-1]]), (WOOL, BLUE)[(i + first) % 2], 2.6, inside=keep * inside)

    t.piece(oval(c, c, r, r), WOOL, 0)
    bundle(76, [-52, -33, -16, 0, 16, 33, 52], 1)
    above = t.cover(turned(np.array([(-60, -60), (60, -60), (60, 0), (-60, 0)]), -12, to=(c, c)))
    t.lay(oval(c, c, r, r), WOOL, inside=keep * above)
    bundle(-70, [-20, -5, 9, 23, 37, 52, 69], 0, above)
    bundle(-12, [-24, -11, 2, 15, 28, 42])


# --- the scarf, 192 x 48, and its fringed end, 88 x 56 ---------------------------------------------------------------------------------

SCARF, STRIPE = 34.2, 32            # how wide it is without its line, and one of its stripes


def cloth(t, x, y, blue, wide=STRIPE, columns=1):
    """One of its broad stripes, from x on, a little thicker in its middle than at its two seams: it is knitted, not woven. Its lower edge lies in the shade; a few stitches."""
    h, u = SCARF / 2, np.linspace(0, 1, 13)
    out = 1.4 * np.sin(np.pi * u) ** .7
    field = np.concatenate([np.stack([x + wide * u, y - h - out], 1), np.stack([x + wide * u[::-1], y + h + out[::-1]], 1)])
    t.lay(field, BLUE if blue else WOOL)
    keep = t.cover(field)
    t.lay(np.array([(x, y + h - 8), (x + wide, y + h - 8), (x + wide, y + h + 9), (x, y + h + 9)]), SHADE if blue else DIM, inside=keep)
    for i in range(columns):
        for row in (-11, -.4, 10.2):
            v, r = x + wide / 2 + (i - (columns - 1) / 2) * 15, y + row
            t.lay([strip([(v - 4.4, r - 3.4), (v + 4.4, r)], [3, 3], 2), strip([(v + 4.4, r), (v - 4.4, r + 3.4)], [3, 3], 2)], DEEP if blue else "a79cc0", inside=keep)


def seam(t, x, y):
    t.lay(strip([(x, y - SCARF / 2 - 1), (x, y + SCARF / 2 + 1)], [3.4, 3.4], 2), HOLE)


def scarf(t):
    for i in range(4, 14): cloth(t, i * STRIPE, 24, i % 2 == 1)
    for i in range(4, 15): seam(t, i * STRIPE, 24)


def scarf_end(t):
    """It goes on from the scarf at its left, after a blue stripe; drawn three pictures long like the scarf, so that no line closes it there."""
    x, y = 88, 28
    for v, long, down, blue in ((-13.4, 35, -2.6, True), (-6.8, 43, -1.4, False), (0, 40, .4, True), (6.8, 44, 1, False), (13.4, 36, 3, True)):
        pts = [(x + STRIPE - 2, y + v), (x + STRIPE + long * .45, y + v * 1.03 + down * .2 - 1), (x + STRIPE + long, y + v * 1.05 + down)]
        q = [strip(pts, [7.6, 7.6, 8.4], 10), oval(*pts[-1], 4.6, 4.2)]
        t.piece(q, BLUE if blue else WOOL, 2.8)
        t.lay(strip([(px, py + 2.4) for px, py in pts], [2.8, 2.8, 3.4], 10), SHADE if blue else DIM, inside=t.cover(q))
    cloth(t, x - STRIPE, y, True)
    cloth(t, x, y, False)
    seam(t, x, y)
    seam(t, x + STRIPE, y)


# --- tufts of his wool, and what he spits -------------------------------------------------------------------------------------------

def tuft(t, whole, curls, shade):
    t.lay(whole, WOOL)
    keep = t.cover(whole)
    t.lay(shade, DIM, inside=keep)
    for pts in curls: t.lay(strip(pts, [1.2, 3, 2.6, 1.2], 8), "8f86ad", inside=keep)


def tuft_1(t):
    """Three bumps grown together, torn off: a wisp hangs from them at the left."""
    tuft(t, [oval(19, 25, 9.5, 8.5), oval(29, 16.5, 11, 10), oval(40, 23, 9.5, 9), oval(31, 27, 12, 7.5), curve([(17, 17), (22, 30), (13, 35), (5.5, 34, 1), (10, 30), (10, 24)], 8)],
         [[(23, 28), (20, 21), (26, 17), (31, 21)], [(35, 29), (34, 22), (40, 18.5), (44.5, 23)]], curve([(0, 28), (14, 27), (24, 32), (38, 31), (52, 27), (52, 46), (0, 46)], 8))


def tuft_2(t):
    """A lock, curled up at one end."""
    tuft(t, curve([(7, 25, 1), (13, 13), (25, 7), (36, 12), (38, 22), (30, 29), (22, 25), (25, 19), (29, 20), (27, 16), (19, 20), (15, 29)], 10), [[(13, 21), (20, 13.5), (26, 11.5), (31, 13)]],
         curve([(4, 26), (14, 20), (20, 24), (24, 29), (40, 24), (44, 36), (4, 38)], 8))


def tuft_3(t):
    tuft(t, [oval(13, 18, 7.5, 7), oval(22, 13.5, 8, 7.5), oval(24, 20, 7, 6)], [[(15, 21), (14, 15.5), (19, 13), (23, 16)]], curve([(0, 21), (12, 18.5), (20, 23), (36, 21), (36, 33), (0, 33)], 8))


def spit(t):
    """It flies to the right, two drops behind it, well apart: pale blue, clean, nothing hangs from it."""
    pale, dim = "dcebff", "a9c0ec"
    blob = curve([(23, 21), (28, 14.5), (34, 12), (39, 6.8), (48, 5.8), (55, 11), (55.5, 20), (49, 27), (40, 27.6), (34, 25), (28, 26.5)], 10)
    t.lay(blob, pale)
    keep = t.cover(blob)
    t.lay(curve([(18, 19), (30, 21), (38, 20.5), (47, 23), (58, 14), (60, 34), (18, 34)], 8), dim, inside=keep)
    t.lay(oval(47, 12.2, 4.6, 2.8), "ffffff", inside=keep)
    for x, y, w, h in ((13.6, 12.4, 4, 3.3), (7.8, 24.4, 2.6, 2.3)):
        t.lay(oval(x, y, w, h), pale)


# --- where a hat sits: thirteen kinds of monsters, and what some of them turn into --------------------------------------------------

BIG_ONE, SMALL_ONE = "road_hat_big", "road_hat"
# The piece its head's top belongs to (none: its picture is one piece); where the lower edge of the brim has its middle, px of its whole picture; how wide the brim is there; how far
# it is turned, degrees, + clockwise; which hat; how high the monster is on the road. The big ones are painted looking to the right, the three little ones to the left.
HATS = {
    "mini_cut_sprout": (None, (300, 352), 450, -8, SMALL_ONE, 96, "over its leaf"),
    "mini_cut_tadpole": (None, (400, 165), 520, -8, SMALL_ONE, 92, ""),
    "mini_cut_penguin": (None, (226, 150), 215, -5, SMALL_ONE, 96, "over the crest, its brow stays"),
    "mon_cut_mossling": ("body", (640, 240), 470, 8, BIG_ONE, 162, "a little to the back: one toadstool looks out behind it"),
    "mon_cut_bramble_bandit": ("head", (400, 160), 330, -4, SMALL_ONE, 178, "between the ears, their tips stick out beside it"),
    "mon_cut_thornback_boar": ("head", (1130, 352), 300, 18, SMALL_ONE, 186, "between the ears, as steep as its head goes down there"),
    "mon_cut_mire_toad": ("body", (955, 195), 560, 4, BIG_ONE, 158, "over both lids, the yellow of its eyes stays free"),
    "mon_cut_mire_toad_full": ("body", (975, 200), 440, 8, BIG_ONE, 250, "right over its eyes, which are wide open now"),
    "mon_cut_bog_lurker": ("head", (2000, 140), 600, 0, BIG_ONE, 104, "over both lids, the yellow of its eyes stays free"),
    "mon_cut_sunken_revenant": ("head", (628, 112), 360, -4, BIG_ONE, 208, "over the helmet, down to the frame of the slot"),
    "mon_cut_long_coat": ("head", (358, 84), 215, -12, BIG_ONE, 380, "the topmost raccoon has a hat already: the woollen one goes on top of it"),
    "mon_cut_long_coat_two": ("head", (385, 105), 267, -10, BIG_ONE, 280, "on top of the top hat"),
    "mon_cut_thornheart": ("head", (475, 162), 320, -5, BIG_ONE, 470, "between the horns"),
    "mon_cut_bogmother": ("body", (505, 238), 370, 3, BIG_ONE, 430, "over the reeds, the toadstool looks out beside it"),
    "mon_cut_mammoth": ("head calm", (1064, 206), 380, 3, BIG_ONE, 350, "where the snow lies on its head; the same spot (`at`) for all its faces"),
    # the wheel the crocodile is, and the penguins: three of them, each as it stands, slides, flies, holds on
    "mon_cut_bog_lurker_hoop": (None, (506, 64), 328, 5, BIG_ONE, 190, "goes round with its head"),
    "mini_cut_penguin_slide": (None, (194, 256), 195, -3, SMALL_ONE, 96, ""),
    "mini_cut_penguin_fly": (None, (248, 122), 200, 6, SMALL_ONE, 96, ""),
    "mini_cut_penguin_hold": (None, (264, 152), 205, -6, SMALL_ONE, 96, ""),
    "mini_cut_penguin_b": (None, (202, 82), 185, -6, SMALL_ONE, 96, ""),
    "mini_cut_penguin_b_slide": (None, (160, 286), 180, -5, SMALL_ONE, 96, ""),
    "mini_cut_penguin_b_fly": (None, (202, 118), 170, 2, SMALL_ONE, 96, ""),
    "mini_cut_penguin_b_hold": (None, (326, 128), 180, -2, SMALL_ONE, 96, ""),
    "mini_cut_penguin_c": (None, (186, 152), 200, -6, SMALL_ONE, 96, ""),
    "mini_cut_penguin_c_slide": (None, (186, 262), 200, -3, SMALL_ONE, 96, ""),
    "mini_cut_penguin_c_fly": (None, (246, 130), 190, 8, SMALL_ONE, 96, ""),
    "mini_cut_penguin_c_hold": (None, (250, 140), 195, -3, SMALL_ONE, 96, ""),
}
BRIM = {SMALL_ONE: (96.4, (52, 106)), BIG_ONE: (203, (116, 232))}         # of a hat's own picture: how wide its brim is, and its anchor, the middle of the brim's lower edge


@lru_cache(None)
def foes():
    return json.loads(BOOK.read_text(encoding="utf-8"))


def table():
    """What the game needs to know, for each kind: the same spot on the piece, px of its parts sheet, and as foes.json and RoadFoePan.cs count."""
    out = {}
    for kind, (piece, (x, y), wide, turn, hat, tall, note) in HATS.items():
        w, h = Image.open(ART / f"{kind}@2x.webp").size
        spot, k = (x, y), 1
        if piece:
            p = next(p for p in foes()[kind]["parts"] if p["name"] == piece)
            sw, sh = Image.open(ART / f"{kind}_parts@2x.webp").size
            k = (p["uv"][2] - p["uv"][0]) * sw / ((p["at"][2] - p["at"][0]) / 100 * w)
            spot = [round(u * s + (v - a / 100 * z) * k, 1) for u, s, v, a, z in zip(p["uv"], (sw, sh), (x, y), p["at"], (w, h))]
        out[kind] = {"piece": piece, "sheet": list(spot), "wide": round(wide * k), "turn": turn, "hat": hat, "mirror": "mon_" in kind, "scale": round(wide * k / BRIM[hat][0], 3), "at": [round(100 * x / w, 2), round(100 * y / h, 2)],
                     "part": [round(x / w - .5, 3), round(1 - y / h, 3)], "partWide": round(wide / w, 3), "road": round(wide * tall / h), "note": note}
    return out


def standing(kind, k, turn=0):
    """One of them put together from its sheet with its hat on, `k` px for one of the road, as it stands in the game: to the left. The hat hangs on its piece, at the spot of `table` on
    that piece's sheet; `turn`: that piece turned about its pin by so many degrees, and the hat goes with it. `info["bobble"]`: where the thread begins, px of what comes back."""
    piece, _, _, _, hat, tall, _ = HATS[kind]
    say, whole = table()[kind], Image.open(ART / f"{kind}@2x.webp").convert("RGBA")
    (w, h), pad = whole.size, 700
    on = Image.new("RGBA", (w + 2 * pad, h + 2 * pad))
    small = "mini_" in kind
    cap = picture(hat) if small else picture(hat).transpose(Image.FLIP_LEFT_RIGHT)          # the big ones are mirrored on the road, their light too: so the hat is turned over once more
    knot = [0, 0]

    def hatted(im, x, y, scale, a):
        big = cap.convert("RGBa").resize((round(cap.width * scale), round(cap.height * scale)), Image.LANCZOS).convert("RGBA")
        ax, ay = (v * scale for v in BRIM[hat][1])
        r = int(math.hypot(big.width, big.height)) + 4
        table_ = Image.new("RGBA", (2 * r, 2 * r))
        table_.paste(big, (round(r - ax), round(r - ay)))
        im.alpha_composite(table_.rotate(-a, Image.BICUBIC), (round(x - r), round(y - r)))
        bx, by = ((cap.width - v if not small and not i else v) * scale for i, v in enumerate(BOBBLE[hat]))
        c, z = math.cos(math.radians(a)), math.sin(math.radians(a))
        knot[:] = [x + (bx - ax) * c - (by - ay) * z, y + (bx - ax) * z + (by - ay) * c]

    if piece is None:
        on.paste(whole, (pad, pad))
        hatted(on, pad + say["sheet"][0], pad + say["sheet"][1], say["scale"], say["turn"])
    else:
        sheet = Image.open(ART / f"{kind}_parts@2x.webp").convert("RGBA")
        for p in foes()[kind]["parts"]:
            if p["joint"] == "Trunk" or p.get("face", 0): continue
            (u0, v0, u1, v1), (x0, y0, x1, y1) = p["uv"], p["at"]
            box = [round(v) for v in (u0 * sheet.width, v0 * sheet.height, u1 * sheet.width, v1 * sheet.height)]
            z = (x1 - x0) / 100 * w / (box[2] - box[0])
            layer = Image.new("RGBA", on.size)
            cut = sheet.crop(box)
            layer.alpha_composite(cut.resize((round(cut.width * z), round(cut.height * z)), Image.LANCZOS), (round(pad + x0 / 100 * w), round(pad + y0 / 100 * h)))
            mine = p["name"] == piece
            if mine:
                hatted(layer, pad + x0 / 100 * w + (say["sheet"][0] - u0 * sheet.width) * z, pad + y0 / 100 * h + (say["sheet"][1] - v0 * sheet.height) * z, say["scale"] * z, say["turn"])
            if turn and (mine or p.get("on") == "head"):
                pin = next(q for q in foes()[kind]["parts"] if q["name"] == piece)["pivot"]
                layer = layer.rotate(-turn, Image.BICUBIC, center=(pad + pin[0] / 100 * w, pad + pin[1] / 100 * h))
            on.alpha_composite(layer)
    box, z = on.getbbox(), tall * k / h
    on = on.crop(box).convert("RGBa").resize([max(1, round(v * z)) for v in (box[2] - box[0], box[3] - box[1])], Image.LANCZOS).convert("RGBA")
    bx, by = (knot[0] - box[0]) * z, (knot[1] - box[1]) * z
    if not small:
        wide = on.width
        on = rimmed(on.transpose(Image.FLIP_LEFT_RIGHT), 2.8 * k)
        bx, by = wide - bx + (on.width - wide) / 2, by + (on.width - wide) / 2
    on.info["bobble"] = (bx, by)
    return on


READ_ME = [
    "hats: size = the @2x picture in px; anchor = the middle of the brim's lower edge in it, the spot that is put on the head; bobble = its middle, where the thread begins; brim = how wide the brim is in it",
    "piece: the piece of foes.json the hat moves with (null: the monster is one picture)",
    "sheet: where the anchor goes, px of the sheet that piece lies on (mon_cut_<kind>_parts@2x; with null: px of the picture itself)",
    "wide: how wide the brim is there, in the same px; scale = the same as a factor on the hat's @2x picture",
    "turn: degrees, + clockwise, about the anchor, on the monster as it is painted (the big ones look to the right there): it is mirrored together with the monster",
    "mirror: turn the hat's own picture over, left to right: the big ones are mirrored on the road, and only so its light comes from the upper right again",
    "at: the same spot in % of the whole picture, as `pivot` has it in foes.json; part: the same as RoadFoePan.Heads has it, parts of the width from the middle, of the height from the feet; partWide: the brim as a part of the picture's width",
    "road: how wide the brim is in px of the road"]


def hats(to):
    """`hats.json` for the game, and the proof: all of them with their hats on, on the dark of the wood."""
    out = {"readMe": READ_ME, "hats": {n: {"size": list(picture(n).size), "brim": BRIM[n][0], "anchor": list(BRIM[n][1]), "bobble": list(BOBBLE[n])} for n in BRIM}, "kinds": table()}
    flat = [f'  "{k}": {json.dumps(v)}' for k, v in out["kinds"].items()]          # one line a kind
    (to / "hats.json").write_text('{\n "readMe": ' + json.dumps(READ_ME, indent=2) + ',\n "hats": ' + json.dumps(out["hats"]) + ',\n "kinds": {\n' + ",\n".join(flat) + "\n }\n}\n", encoding="utf-8")
    k, rows = 1.4, [["mini_cut_sprout", "mini_cut_tadpole", "mini_cut_penguin", "mon_cut_mossling", "mon_cut_bramble_bandit", "mon_cut_thornback_boar", "mon_cut_mire_toad", "mon_cut_mire_toad_full"],
                    ["mon_cut_bog_lurker", "mon_cut_bog_lurker_hoop", "mon_cut_sunken_revenant", "mon_cut_long_coat", "mon_cut_long_coat_two"],
                    ["mon_cut_thornheart", "mon_cut_bogmother", "mon_cut_mammoth"], [n for n in HATS if "penguin" in n]]
    ims = [[(n, standing(n, k)) for n in row] for row in rows]
    on = Image.new("RGBA", (max(sum(im.width + 26 for _, im in row) for row in ims) + 26, sum(max(im.height for _, im in row) + 56 for row in ims)), (33, 62, 68, 255))
    d, y = ImageDraw.Draw(on), 0
    for row in ims:
        x, foot = 26, y + max(im.height for _, im in row) + 24
        d.rectangle([0, foot - 26, on.width, foot + 32], fill=(101, 83, 72, 255))
        for n, im in row:
            on.alpha_composite(im, (x, foot - im.height))
            d.text((x + 4, foot + 10 if len(row) < 12 else foot + 6 + 11 * (row.index((n, im)) % 2)), n.split("_cut_")[1], fill=(251, 241, 220))
            x += im.width + 26
        y = foot + 32
    on.convert("RGB").save(to / "hats.png")


# --- all of it ------------------------------------------------------------------------------------------------------------------

PIECES = {
    "road_hat": (lambda t: hat(t, *HAT), HAT, LINE), "road_hat_big": (lambda t: hat(t, *BIG, True), BIG, LINE),
    "road_wool": (wool, (128, 22), 4), "road_ball": (ball, (88, 88), LINE), "road_scarf": (scarf, (192, 48), 4.6), "road_scarf_end": (scarf_end, (88, 56), 4.6),
    "road_tuft_1": (tuft_1, (56, 44), 4.4), "road_tuft_2": (tuft_2, (46, 38), 4.4), "road_tuft_3": (tuft_3, (38, 32), 4.4), "road_spit": (spit, (62, 34), 4),
}
SEAMLESS = ("road_wool", "road_scarf", "road_scarf_end")          # drawn three pictures long, the middle one is kept: nothing begins or ends at its sides


@lru_cache(None)
def picture(name):
    draw, (w, h), edge = PIECES[name]
    long = name in SEAMLESS
    t = Board(3 * w if long else w, h, k=6 if max(w, h) < 200 else 4)
    draw(t)
    im = finished(t, edge)
    return im.crop((w, 0, 2 * w, h)) if long else im


def sized(name, k=.5, turn=0):
    """As big as on the road, or `k` px for one of the picture."""
    im = picture(name)
    im = im.convert("RGBa").resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    return (im.rotate(turn, Image.BICUBIC, True) if turn else im).convert("RGBA")


def along(on, name, pts, k):
    """One of the strips laid along a curve, end to end, `k` px for one of its picture, as the game lays it; its right edge comes to lie at the curve's end, so that the scarf's end goes on from it."""
    fine = 3
    tex = np.asarray(picture(name).convert("RGBa"), np.float32)
    high, wide = tex.shape[:2]
    q = curve([(x * fine, y * fine) for x, y in pts], 40, False)
    far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
    u = np.linspace(0, far[-1], max(2, int(far[-1])))
    q = np.stack([np.interp(u, far, q[:, 0]), np.interp(u, far, q[:, 1])], 1)
    way = np.gradient(q, axis=0)
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    pad = high * k * fine / 2 + fine
    lo, hi = np.floor((q.min(0) - pad) / fine).astype(int), np.ceil((q.max(0) + pad) / fine).astype(int)
    out = np.zeros(((hi[1] - lo[1]) * fine, (hi[0] - lo[0]) * fine, 4), np.float32)
    xs = np.arange(lo[0] * fine, hi[0] * fine) + .5
    for row in range(out.shape[0]):
        y = lo[1] * fine + row + .5
        near = np.flatnonzero(np.abs(q[:, 1] - y) <= pad)
        if not len(near): continue
        i = near[((xs[:, None] - q[near, 0]) ** 2 + (y - q[near, 1]) ** 2).argmin(1)]
        dx, dy = xs - q[i, 0], y - q[i, 1]
        ahead, side = u[i] + dx * way[i, 0] + dy * way[i, 1], -dx * way[i, 1] + dy * way[i, 0]
        ok = (np.abs(side) < high * k * fine / 2) & (ahead >= 0) & (ahead <= far[-1])
        out[row, ok] = tex[((side / (k * fine) + high / 2)[ok]).astype(int), np.floor((ahead[ok] - far[-1]) / (k * fine)).astype(int) % wide]
    a = out.reshape(out.shape[0] // fine, fine, out.shape[1] // fine, fine, 4).mean((1, 3))
    im = Image.fromarray((a + .5).clip(0, 255).astype(np.uint8), "RGBa").convert("RGBA")
    on.alpha_composite(im, (max(0, lo[0]), max(0, lo[1])), (max(0, -lo[0]), max(0, -lo[1])))


def bow(a, b, slack, r):
    """How the thread hangs from one bobble to the next, `slack` below the straight way: it comes out at their sides, `r` from their middles, so that they stay whole."""
    a, b = np.array(a, float), np.array(b, float)
    low = (a + b) / 2 + (0, slack)
    p, q = (v + (low - v) / np.linalg.norm(low - v) * r for v in (a, b))
    return [tuple(p), tuple(low), tuple(q)]


def scene(k):
    """All of it in the dark wood, on a violet crowd, `k` px for one of the road."""
    W, H, floor = 760, 330, 236
    on = Image.new("RGBA", (round(W * k), round(H * k)), (28, 45, 52, 255))

    def put(im, x, y, turn=0, by="foot"):
        """`by` foot: the middle of its lower edge on (x, y), px of the road; else its middle."""
        if turn: im = im.rotate(-turn, Image.BICUBIC, True)
        x0, y0 = round(x * k - im.width / 2), round(y * k - (im.height if by == "foot" else im.height / 2))
        on.alpha_composite(im, (max(0, x0), max(0, y0)), (max(0, -x0), max(0, -y0)))
        return x0, y0

    for name, x, z in (("far_1", 90, .5), ("far_3", 330, .5), ("far_4", 560, .5), ("mid_2", 210, .6), ("mid_4", 470, .55), ("mid_1", 700, .6)):
        im = Image.open(ART / f"cut_wood_{name}@2x.webp").convert("RGBA")
        z *= .5 * k
        put(im.convert("RGBa").resize((round(im.width * z), round(im.height * z)), Image.LANCZOS).convert("RGBA"), x, floor + 6)
    d = ImageDraw.Draw(on)
    d.rectangle([0, round(floor * k), on.width, on.height], fill=(88, 72, 64, 255))
    d.rectangle([0, round(floor * k), on.width, round((floor + 3) * k)], fill=(26, 19, 34, 255))
    knots = []
    for kind, x, y in (("mon_cut_mossling", 204, 250), ("mon_cut_mire_toad", 612, 252), ("mon_cut_bramble_bandit", 414, 250), ("mini_cut_tadpole", 98, 270), ("mini_cut_tadpole", 336, 268), ("mini_cut_sprout", 506, 290), ("mini_cut_tadpole", 262, 304)):
        im = standing(kind, k)
        x0, y0 = put(im, x, y)
        knots.append((x0 + im.info["bobble"][0], y0 + im.info["bobble"][1]))
    thick = .5 * k
    for a, b, slack in ((3, 0, 26), (0, 6, 20), (6, 4, 14), (4, 2, 16), (2, 5, 26), (5, 1, 24)):
        along(on, "road_wool", bow(knots[a], knots[b], slack * k, 9 * k), thick)
    along(on, "road_wool", [(x * k, y * k) for x, y in ((24, 306), (60, 318), (110, 310), (150, 313))], thick)
    put(sized("road_ball", thick), 168, 298, 0, "middle")
    pts = [(552, 306), (590, 318), (632, 304), (674, 300), (704, 309)]
    along(on, "road_scarf", [(x * k, y * k) for x, y in pts], thick)
    im = sized("road_scarf_end", thick)
    long = Image.new("RGBA", (2 * im.width, 2 * im.width))
    long.alpha_composite(im, (im.width, im.width - im.height // 2))
    q = curve(pts, 40, False)
    a = math.degrees(math.atan2(*(q[-1] - q[-4])[::-1]))
    put(long.rotate(-a, Image.BICUBIC), *(q[-1] - (q[-1] - q[-4]) / np.linalg.norm(q[-1] - q[-4]) * .6), 0, "middle")
    for i, (x, y, a) in enumerate(((36, 70, -20), (84, 34, 10), (132, 62, 24), (22, 118, -70), (100, 96, 160), (150, 104, 200))): put(sized(f"road_tuft_{i % 3 + 1}", thick), x, y, a, "middle")
    for x, y, a in ((516, 40, -8), (694, 62, 14)): put(sized("road_spit", thick), x, y, a, "middle")
    return on


SIGNS = ("hat", "scarf", "knot", "thread2", "hands", "blind")
CARDS = ("talent_llama_1", "talent_llama_2", "talent_llama_3", "talent_llama_4", "deed_llama", "deed_scarf")


def together(to):
    """The one sheet: as big as in a fight, and twice as big."""
    small, big = scene(1), scene(2)
    on = Image.new("RGBA", (big.width + 40, 3000), (43, 37, 64, 255))
    on.alpha_composite(small, (20, 20))
    # his signs, on the dark and on the cream of the pages (climb_kit.py), 40 and 80 px
    for half, under in enumerate(((29, 42, 51, 255), (241, 230, 207, 255))):
        x0, y0 = 800, 20 + half * 170
        on.paste(under, (x0, y0, x0 + 740, y0 + 160))
        for i, n in enumerate(SIGNS):
            im = Image.open(ART / f"ui_ic_{n}@2x.webp").convert("RGBA").convert("RGBa")
            for px, x, y in ((40, 16 + i * 48, 60), (80, 312 + i % 6 * 70, 40)): on.alpha_composite(im.resize((px, px), Image.LANCZOS).convert("RGBA"), (x0 + x, y0 + y))
    y = small.height + 40
    on.alpha_composite(big, (20, y))
    y += big.height + 20
    # the cards (climb_cards.py): first as big as in the game, then twice as big
    cards = [Image.open(ART / f"ui_{n}@2x.webp").convert("RGBA") for n in CARDS]
    for z, rows in ((2, (cards[:4], cards[4:])), (1, (cards[:2], cards[2:4], cards[4:]))):
        for row in rows:
            x = 20
            for im in row:
                im = im.convert("RGBa").resize((im.width // z, im.height // z), Image.LANCZOS).convert("RGBA") if z > 1 else im
                on.alpha_composite(im, (x, y))
                x += im.width + 10
            y += im.height + 10
        y += 10
    on.crop((0, 0, on.width, y)).convert("RGB").save(to / "together.png")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 2:
        return print(__doc__)
    want = [n for n in sys.argv[2:] if n in PIECES] or list(PIECES)
    if sys.argv[1] == "game":
        for n in want:
            kept(n, picture(n))
        return
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    if sys.argv[2:] in (["hats"], ["together"]):
        return globals()[sys.argv[2]](to)
    for n in want:
        im = picture(n)
        k = max(1, 700 // max(im.size))
        im = im.resize((im.width * k, im.height * k), Image.LANCZOS)
        under = Image.new("RGBA", (2 * im.width + 60, im.height + 40), (29, 42, 51, 255))
        ImageDraw.Draw(under).rectangle([im.width + 30, 0, under.width, under.height], fill=(241, 230, 207, 255))
        for x in (20, im.width + 40): under.alpha_composite(im, (x, 20))
        under.convert("RGB").save(to / f"{n}.png")
    together(to)


if __name__ == "__main__":
    main()
