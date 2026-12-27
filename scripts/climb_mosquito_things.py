#!/usr/bin/env python3
"""What flies and stands round the Mosquito, the ninth hero (2026-12-27, the designer's "I'd like one speedy hero, with life steal on hits"): himself as a dozen little
ones for his swarm, the drop that flies from him to whoever drinks it, and the straw that he sticks into the head of the biggest one. Drawn by hand here on the table of
climb_hare_things.py, in the hand of all the others: flat colours, light and shade as planes with hard edges, a dark line round everything, thick outside and thin inside.
The Mosquito himself, his weapons and his blocks: climb_mosquito.py.

  python scripts/climb_mosquito_things.py game                  all of it into src/assets/art, a few seconds. Then python scripts/unity_art.py
  python scripts/climb_mosquito_things.py game road_drop        only these
  python scripts/climb_mosquito_things.py <folder> [name ...]   only to look: every piece big, and `together.png`, as big as in a fight

One design px is one px of the picture. Light from the upper right. The two little ones lie on their picture at the very same place, only their wings go up and down. The
straw stands upright, its open lower end is the picture's lowest edge (the game puts it into a head), its short end is bent to the right as on the weapon.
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
from climb_hare_things import Board, finished  # noqa: E402
from climb_hyena import HOLE, kept  # noqa: E402

VIOLET, LIT, SHADE, DEEP = "c300ff", "e29bff", "8a0fc0", "3f0a63"        # his colour, the light on it, in the shade, the deepest
CREAM, PALE, WING, VEIN = "f3e2bd", "fff6e0", "ede6fb", "b9a3dc"
DARK, BOOT, STEEL, BRONZE = "2a2233", "7a4a2c", "dfe6f2", "d99a3c"
DIM = (.70, .64, .80)                                                    # a side in the shade


# --- a little one of his swarm, 132 x 108: seen about 50 px wide, so there is nothing on him that is not needed -----------------

def wing(t, x, y, a, long=48, wide=20, far=False):
    """A drop of pale paper, its narrow end at (x, y), pointing towards a."""
    T = lambda p: turned(np.asarray(p, float)[:, :2], a, to=(x, y))
    t.piece(T(curve([(-3, 0), (long * .34, -wide * .40), (long * .74, -wide * .52), (long, -wide * .10), (long * .84, wide * .42), (long * .36, wide * .30)], 10)), "c9bbe8" if far else WING, 4)
    if not far:
        t.lay(T(strip([(7, 0), (long * .5, -wide * .06), (long * .82, wide * .02)], [3, 3, 1.4], 8)), VEIN)


def gnat(t, up):
    limb = lambda pts, wide: strip(pts, wide, 10)
    # the far wing, and what trails behind him: two thin legs in big boots
    wing(t, 45, 57, -141 if up else 168, 42 if up else 40, 18, True)
    for pts, foot, a in (([(38, 72), (28, 84), (17, 86)], (14, 87), 12), ([(43, 74), (38, 88), (28, 95)], (25, 96), 4)):
        t.piece(limb(pts, [5.5, 5.5, 5.5]), DARK, 0)
        t.piece(turned(curve([(7, -5), (8, 2), (4, 6), (-6, 6), (-8, 1), (-2, -2)], 8), a, to=foot), BOOT, 0)
    # his belly, long and thin and striped
    B = lambda p: turned(np.asarray(p, float)[:, :2], -12, to=(38, 67))
    belly = B(curve([(9, -8), (0, -9.5), (-15, -7), (-29, 1), (-15, 7), (0, 8.5), (9, 8)], 10))
    t.piece(belly, CREAM, 4)
    keep = t.cover(belly)
    for u in (-4.5, -15.5):
        t.lay(B(strip([(u, -12), (u - 1.5, 0), (u, 12)], [5, 5, 5], 6)), DARK, inside=keep)
    # his jacket, the sash
    body = curve([(38, 58), (48, 53), (58, 58), (59, 70), (51, 79), (40, 78), (34, 68)], 10)
    t.piece(body, PALE, 4)
    t.lay(strip([(30, 68), (39, 75), (49, 82)], [6.5, 6.5, 6.5], 8), VIOLET, inside=t.cover(body))
    # feelers like the plumes on a hat
    for pts, c in (([(52, 27), (47, 19), (38, 16), (27, 18)], SHADE), ([(61, 25), (59, 16.5), (51, 11.5), (39, 11)], VIOLET)):
        t.piece(limb(pts, [3.4, 7.5, 10, 3]), c, 0)
        t.lay(limb(pts[:3] + [(pts[3][0] + 5, pts[3][1])], [2.4, 2.4, 2, 1.2]), LIT)
    # the arm stretched out, the blade before him
    t.piece(np.array([(74, 79), (118, 73.4), (125.5, 74), (119, 78), (75, 86)]), STEEL, 4)
    t.piece(limb([(50, 64), (55, 76), (69, 82)], [7, 7, 6.5]), DARK, 3)
    t.piece(turned(oval(0, 0, 5, 9.5), -8, to=(74, 82.5)), VIOLET, 4)
    # his white ruff
    t.piece(turned(curve([(-15, 0), (-13, -7), (0, -9), (13, -7), (15, 0), (12, 5), (7.5, 3), (4, 7), (-1, 4), (-5, 7.500), (-9, 3.5), (-13, 5)], 6), -8, to=(54, 64)), "ffffff", 3)
    # the needle, its root in his colour, its last quarter dark; the head, the pale face
    t.piece(np.array([(72, 38.5), (99, 44.4), (118, 49.4), (118.3, 51.4), (98, 50.4), (72, 47.5)]), CREAM, 4)
    t.lay(np.array([(105, 45.6), (118, 49.4), (118.3, 51.4), (105, 51.2)]), DARK)
    t.piece(np.array([(70, 35.5), (89, 41.8), (89, 48.4), (70, 50)]), VIOLET, 0)
    head = curve([(57, 23), (70, 26), (78, 37), (76, 50), (66, 61), (53, 62), (41, 53), (37, 39), (44, 28)], 10)
    t.piece(head, VIOLET, 4)
    keep = t.cover(head)
    t.lay(curve([(48, 24), (41, 37), (46, 52), (60, 63), (48, 65), (33, 54), (33, 36)], 10), SHADE, inside=keep)
    t.lay(curve([(59, 31), (70, 29), (84, 38), (82, 54), (68, 66), (55, 58), (52, 42)], 10), CREAM, inside=keep)
    # one big eye, its lid half down: he is far too good for this; and the tip of his moustache
    ball = oval(67.5, 42.5, 9.2, 9.6)
    t.lay(oval(67.5, 42.5, 11.2, 11.6), HOLE)
    t.lay(ball, "ffffff")
    keep = t.cover(ball)
    t.lay(oval(71.4, 44.8, 3.7, 4.2), HOLE, inside=keep)
    t.lay(np.array([(50, 24), (86, 24), (86, 43.4), (50, 38.6)]), SHADE, inside=keep)
    t.lay(np.array([(50, 36.8), (86, 41.6), (86, 44.8), (50, 40)]), HOLE, inside=keep)
    t.lay(strip([(78, 52.4), (71, 57.6), (61, 56.8), (56.5, 52)], [4, 4.6, 3.2, 1.8], 8), HOLE)
    # the near wing lies over him when it goes down
    wing(t, 43, 60, -112 if up else 128, 49, 21)


def gnat_up(t): gnat(t, True)


def gnat_down(t): gnat(t, False)


# --- the drop that flies from him to whoever drinks, 34 x 44 ---------------------------------------------------------------------

def drop(t):
    shape = curve([(17, 4, 1), (22, 14), (28.5, 23), (29.5, 30), (25, 37), (17, 40), (9, 37), (4.5, 30), (5.5, 23), (12, 14)], 10)
    t.lay(shape, VIOLET)
    keep = t.cover(shape)
    t.lay(curve([(14, 6), (9, 22), (12, 33), (22, 41), (8, 44), (-2, 34), (0, 20)], 10), SHADE, inside=keep)
    t.lay(curve([(20.5, 18), (24, 22), (25.5, 28), (23.6, 30), (21.6, 27), (19.6, 21.5)], 8), "ffffff", inside=keep)


# --- the long straw, 190 x 720 ---------------------------------------------------------------------------------------------------

TUBE, PITCH = 50, 88                                                    # how wide it is, how high one turn of its stripe


def striped(t, T, y0, y1, shift=0, wide=TUBE):
    """A tube of paper from y0 down to y1, its middle at x = 0 before `T` puts it there: the stripe runs round and round it, its left side in the shade, one hard light."""
    w = wide / 2
    tube = T([(-w, y0), (w, y0), (w, y1), (-w, y1)])
    t.piece(tube, "fbf4ff", 7)
    keep = t.cover(tube)
    x = np.linspace(-w, w, 15)
    lift = -wide * .62 * (x / w * .5 + .5) - 5 * np.sqrt(np.clip(1 - (x / w) ** 2, 0, 1))        # a line round a tube, seen a little from above
    y = y0 - PITCH + shift
    while y < y1 + PITCH:
        t.lay(T([*zip(x, y + lift), *zip(x[::-1], y + PITCH * .5 + lift[::-1])]), VIOLET, inside=keep)
        y += PITCH
    t.plane(T([(-w - 9, y0 - 9), (-w * .42, y0 - 9), (-w * .42, y1 + 9), (-w - 9, y1 + 9)]), DIM, inside=keep)
    t.plane(T([(w * .34, y0 - 9), (w * .62, y0 - 9), (w * .62, y1 + 9), (w * .34, y1 + 9)]), .45, inside=keep)


def long_straw(t):
    x, top, foot = 44, 150, 708
    bend, folds, step = 64, 5, 15
    at, a, rings = np.array((x, float(top))), 0.0, []
    for i in range(folds):
        a = bend * (i + .5) / folds
        at = at + step * np.array((math.sin(math.radians(a)), -math.cos(math.radians(a))))
        rings.append((at.copy(), a))
    # the short end lies behind the folds; its mouth is open
    end = lambda p: turned(np.asarray(p, float)[:, :2], bend, to=at)
    striped(t, end, -84, 4, 30)
    t.piece(end(oval(0, -84, TUBE / 2, 9)), PALE, 7)
    t.lay(end(oval(0, -84, TUBE / 2 - 6, 5)), DEEP)
    striped(t, lambda p: np.asarray(p, float)[:, :2] + (x, 0), top, foot)
    for (p, a) in rings:
        T = lambda q: turned(np.asarray(q, float)[:, :2], a, to=p)
        w = TUBE / 2 + 3
        fold = T(curve([(-w, -6), (0, -8.5), (w, -6), (w + 2, 0), (w, 6), (0, 8.5), (-w, 6), (-w - 2, 0)], 6))
        t.piece(fold, "fbf4ff", 6)
        t.plane(T([(-w - 9, -20), (-w * .3, -20), (-w * .3, 20), (-w - 9, 20)]), DIM, inside=t.cover(fold))
    # open below: one looks a little under its edge
    t.piece(oval(x, foot, TUBE / 2, 7), DEEP, 7)


PIECES = {"road_gnat_1": (gnat_up, (132, 108), 4.4), "road_gnat_2": (gnat_down, (132, 108), 4.4), "road_drop": (drop, (34, 44), 3.5), "road_long_straw": (long_straw, (190, 720), 7)}


@lru_cache(None)
def picture(name):
    draw, size, edge = PIECES[name]
    t = Board(*size, k=2 if max(size) > 300 else 6)
    draw(t)
    return finished(t, edge)


def sized(name, wide, turn=0):
    im = picture(name)
    im = im.convert("RGBa").resize((round(wide), round(wide * im.height / im.width)), Image.LANCZOS)
    return (im.rotate(turn, Image.BICUBIC, True) if turn else im).convert("RGBA")


def together():
    """All of it as big as in a fight, on the wood, on the road and on slate."""
    on = Image.new("RGBA", (900, 470), (29, 42, 51, 255))
    d = ImageDraw.Draw(on)
    d.rectangle([0, 0, 560, 250], fill=(66, 96, 94, 255))
    d.rectangle([0, 250, 560, 470], fill=(126, 98, 74, 255))
    rnd = np.random.default_rng(5)
    for i in range(20):
        im = sized(f"road_gnat_{1 + i % 2}", 54, rnd.uniform(-22, 22))
        on.alpha_composite(im, (round(20 + i % 7 * 74 + rnd.uniform(-14, 14)), round(20 + i // 7 * 74 + rnd.uniform(-14, 14))))
    for i in range(6): on.alpha_composite(sized("road_drop", 16, -60 + 24 * i), (30 + 46 * i, 280))
    s = picture("road_long_straw")
    for x, h in ((330, 200), (420, 300), (620, 430)): on.alpha_composite(sized("road_long_straw", s.width * h / s.height), (x, 460 - h))
    return on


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
    for n in want:
        im = picture(n)
        k = max(1, 700 // max(im.size))
        im = im.resize((im.width * k, im.height * k), Image.LANCZOS)
        under = Image.new("RGBA", (2 * im.width + 60, im.height + 40), (29, 42, 51, 255))
        ImageDraw.Draw(under).rectangle([im.width + 30, 0, under.width, under.height], fill=(241, 230, 207, 255))
        for x in (20, im.width + 40): under.alpha_composite(im, (x, 20))
        under.convert("RGB").save(to / f"{n}.png")
    if want == list(PIECES):
        together().convert("RGB").save(to / "together.png")


if __name__ == "__main__":
    main()
