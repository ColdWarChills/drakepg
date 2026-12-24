#!/usr/bin/env python3
"""What stands about in the town, cut from flat card (2026-12-24, his "art direction needs a little help looks a bit AI ish"; the ones before
were painted): the shop, and what whoever stays at home works with. No pale rim: that belongs to whoever acts. Drawn by hand here (the card itself:
scripts/climb_cut.py).

  python scripts/climb_things.py                 all of it into src/assets/art, a few seconds (then run unity_art.py)
  python scripts/climb_things.py look <folder>   everything side by side

What it makes: cut_shop, cut_shop_shut (Game/Fx/RoadTownShop.cs); ui_work_basket, _bed, _ice, _lamps, _stones, _fish, _fruit (Game/Fx/RoadTownWork.cs;
the boulder there is cut_stone of scripts/climb_wood.py).
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, box, curve, flower, hexed, ink, leaf, mix, oval, strip, turned  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
CREAM = "fbf1dc"
PLAIN = dict(shade=0, lip=0, under=0)


def shop(opened, w=108, h=112):
    """A stall: a wooden front with a counter, a striped awning over it, three weapons on the wall behind."""
    t, x, b = Table(w, h, 4), w / 2, h - 3

    def lay(shape, colour, **k):
        t.lay(np.array(shape, float) if not isinstance(shape, np.ndarray) else shape, colour if opened else hexed(mix(ink(colour), ink("1d1746"), .58)), **k)
    # The roof behind, the front, the opening in it: warm when somebody is there.
    lay([(x - 36, b - 64), (x - 25, b - 93), (x + 25, b - 93), (x + 36, b - 64)], "6b3a4e", shade=0)
    lay(box(x + 11, b - 104, 9, 18), "8a5a50", shade=.3, drop=1.4)
    lay(box(x + 9, b - 106, 13, 4.5), "6b3a4e", shade=.3, drop=1)
    lay(box(x - 40, b - 66, 80, 66), "b0744e", shade=.4, drop=2)
    lay(box(x - 32, b - 52, 64, 30), "5a3440", **PLAIN)
    lay(box(x - 30, b - 50, 60, 28), "ffcf74" if opened else "5a3f5c", **PLAIN)
    if opened:
        # A sword, a hammer, a bow.
        sx = x - 19
        lay([(sx, b - 48), (sx + 2.6, b - 43.6), (sx + 2.6, b - 33), (sx - 2.6, b - 33), (sx - 2.6, b - 43.6)], "7b6f9a", shade=.2, drop=.9, lip=.2)
        lay(box(sx - 5.4, b - 33.6, 10.8, 2.8), "6b3a4e", shade=.2, drop=.6)
        lay(box(sx - 1.3, b - 30.8, 2.6, 5.6), "6b3a4e", **PLAIN)
        lay(box(x - 1.4, b - 42, 2.8, 17), "7a4a3c", shade=.2, drop=.8)
        lay(box(x - 7.6, b - 47.4, 15.2, 8.6), "6f7180", shade=.24, drop=.9, lip=.24)
        bx = x + 17
        lay(strip(curve([(bx, b - 48.5), (bx + 6.6, b - 42), (bx + 6.2, b - 32), (bx, b - 25)], 10, closed=False), [1.6, 3.2, 3.2, 1.6]), "a8483c", shade=.2, drop=.9)
        lay(strip([(bx + .4, b - 48), (bx + .4, b - 25.6)], [.9, .9]), "6b3a4e", **PLAIN)
    lay(box(x - 43, b - 25, 86, 6.4), "d79a62", shade=.42, drop=2, lip=.24)
    for i in range(4):
        lay(box(x - 38.4 + i * 19.5, b - 16.4, 17.4, 13), "9a6244", shade=.25, drop=1)
    # The awning, seven strips with round ends.
    n, a0, a1, top0, top1, y0, y1 = 7, x - 49, x + 49, x - 39, x + 39, b - 80, b - 57
    for i in range(n):
        u0, u1 = i / n, (i + 1) / n
        p, q, r, s = top0 + (top1 - top0) * u0, top0 + (top1 - top0) * u1, a0 + (a1 - a0) * u1, a0 + (a1 - a0) * u0
        m, half = (r + s) / 2, (r - s) / 2
        lay([(p, y0), (q, y0), (r, y1)] + [(m + half * math.cos(z), y1 + half * .9 * math.sin(z)) for z in np.linspace(0, math.pi, 12)][1:-1] + [(s, y1)],
            "cc4a40" if i % 2 == 0 else "f6ead2", shade=.40, drop=2.2, lip=.12, under=.10)
    lay(box(top0 - 1.5, y0 - 3.5, top1 - top0 + 3, 5), "a83a38", shade=.36, drop=1.2)
    return t


def basket():
    """Full of scraps."""
    t, rnd = Table(75, 60.5, 2), np.random.default_rng(3)
    x, b = 37.5, 58
    for i in range(16):
        px, a, s = x + rnd.uniform(-24, 24), rnd.uniform(-40, 40), rnd.uniform(7, 10)
        t.lay(turned(box(-s / 2, -s * .36, s, s * .72), a, to=(px, b - 34 - rnd.uniform(0, 13) * (1 - abs(px - x) / 34))), (CREAM, "ead9b6", "fff8e8")[i % 3], shade=.30, drop=1, lip=.1)
    t.lay(np.array([(x - 32, b - 34), (x + 32, b - 34), (x + 25, b), (x - 25, b)]), "9a6244", shade=.4, drop=2)
    for r in range(3):
        wide = 58 - r * 4
        for i in range(6 - r % 2):
            t.lay(box(x - wide / 2 + (i + .5 + (r % 2) * .5) * wide / 6 - wide / 14, b - 26 + r * 9, wide / 7, 6), "c08552", shade=.26, drop=.9, lip=.2)
    t.lay(strip([(x - 34, b - 34), (x + 34, b - 34)], [6, 6]), "7a4a3c", shade=.36, drop=1.4)
    return t


def bed():
    """Three flowers in a wooden bed."""
    t, b = Table(111, 80.5, 2), 78
    for x, c, mid in ((22, "d8433f", "f0983c"), (55.5, "f5b93c", "f0983c"), (89, CREAM, "f5b93c")):
        t.lay(strip([(x, b - 26), (x, b - 52)], [4, 4]), "2c7a56", shade=.2, drop=1)
        for side in (-1, 1):
            t.lay(turned(leaf(17, 9, .1 * side)[0], side * 58, to=(x, b - 30)), "4b9f59", shade=.3, drop=1.2)
        t.lay(flower(x, b - 60, 15.5, 6, 10, .66), c, shade=.36, drop=1.8, lip=.2)
        t.lay(oval(x, b - 60, 5, 5, n=30), mid, shade=.26, drop=1)
    t.lay(box(3, b - 30, 105, 9), "4a2f3a", shade=.3, drop=1)
    t.lay(box(1, b - 25, 109, 25), "a86a48", shade=.36, drop=2)
    t.lay(box(1, b - 13, 109, 1.6), "7a4a3c", **PLAIN)
    for x in (4, 102):
        t.lay(box(x, b - 29, 5, 29), "c08552", shade=.30, drop=1)
    return t


def ice():
    """A sheet of ice with a hole in it."""
    t, x, y = Table(151, 64, 2), 75.5, 34
    t.lay(oval(x, y, 73, 27, n=26, wob=.05, seed=3), "c9d8f0", shade=0, lip=.3, under=.16)
    t.lay(oval(x + 1, y - .5, 63, 21, n=80), "6f9fd8", shade=.34, drop=1.6)
    t.lay(oval(x + 1.5, y + 1.2, 60, 18.5, n=80), "9cc7ef", shade=0, lip=.3)
    for q in ([(x - 10, y - 9), (x + 14, y - 12), (x + 34, y - 6), (x + 8, y - 5)], [(x + 18, y + 7), (x + 44, y + 3), (x + 36, y + 10), (x + 22, y + 12)]):
        t.lay(np.array(q), "c4e0f8", **PLAIN)
    t.lay(oval(x - 30, y - 1, 14, 6.2, n=50), "2c4a86", shade=0, lip=0, under=.2)
    t.lay(oval(x - 29.5, y + .4, 11.6, 4.6, n=50), "1d2f62", **PLAIN)
    return t


def lamps():
    """A post with three paper lamps."""
    t, x, b = Table(84.5, 119, 2), 42, 117
    t.lay(strip([(x - 3, b), (x, b - 50), (x + 1, b - 106)], [10, 8, 6]), "7a4a3c", shade=0)
    t.lay(strip([(x + 1, b - 90), (x + 18, b - 86), (x + 30, b - 78)], [6, 5, 3]), "7a4a3c", shade=.3)
    t.lay(strip([(x, b - 72), (x - 16, b - 76), (x - 27, b - 72)], [6, 5, 3]), "7a4a3c", shade=.3)
    t.lay(strip([(x + 1, b), (x + 3, b - 50), (x + 3, b - 100)], [3.4, 3, 2]), "a86a48", shade=0)
    for lx, ly, hang in ((x - 26, b - 70, 12), (x + 13, b - 84, 9), (x + 30, b - 76, 11)):
        t.lay(strip([(lx, ly), (lx, ly + hang)], [1.4, 1.4]), "4a2f3a", **PLAIN)
        y = ly + hang + 12
        t.lay(oval(lx, y, 11, 12, n=50), "f5b93c", shade=.34, drop=1.6, lip=.2)
        t.lay(oval(lx + .4, y, 6.4, 11.6, n=50), "ffd98a", **PLAIN)
        t.lay(oval(lx + .6, y, 2.2, 11.4, n=40), "fff0c4", **PLAIN)
        t.lay(box(lx - 5, y - 13.5, 10, 3.4), "8a3d3a", shade=.2, drop=.8)
        t.lay(box(lx - 4, y + 10.4, 8, 3), "8a3d3a", shade=.2, drop=.8)
    return t


def stones():
    """A round wall, half built."""
    t, x, y, n = Table(117, 57.5, 2), 58.5, 26, 11
    t.lay(oval(x, y, 56, 22, n=90), "5f6170", shade=0)
    t.lay(oval(x, y + 1, 42, 14, n=80), "2b2447", **PLAIN)

    def round_(a0, a1, rx, ry, dy=0, k=6):
        return [(x + rx * math.cos(a), y + ry * math.sin(a) + dy) for a in np.linspace(a0, a1, k)]
    for i in range(n):
        a0, a1 = math.pi * (i + .06) / n, math.pi * (i + .94) / n
        t.lay(np.array(round_(a0, a1, 56, 22) + round_(a1, a0, 56, 22, 11.5)), ("9a9ca8", "83859a", "aeb0b8")[i % 3], shade=.26, drop=1, lip=.2)
    for i in range(n + 3):
        a0, a1 = 2 * math.pi * (i + .05) / (n + 3), 2 * math.pi * (i + .95) / (n + 3)
        t.lay(np.array(round_(a0, a1, 57, 22.5) + round_(a1, a0, 42, 14)), ("c4c6cc", "aeb0b8", "b9bac0")[i % 3], shade=.22, drop=.9, lip=.2)
    return t


def fish():
    t = Table(17.5, 35, 2)
    t.lay(np.array([(8.7, 27), (2.5, 34), (15, 34)]), "3d6fb0", shade=0)
    t.lay(oval(8.7, 16, 6.6, 14, n=50), "6fa4e0", shade=.3, drop=1, lip=.3)
    t.lay(np.array([(8.7, 2), (13.6, 8), (15, 16), (8.7, 16)]), "a9cdf2", **PLAIN)
    t.lay(oval(6.6, 8, 1.4, 1.4, n=16), "1d2f62", **PLAIN)
    return t


def fruit():
    t, x, y = Table(31, 29.5, 2), 14.5, 17.5
    t.lay(oval(x, y, 12.5, 11, n=60), "d8433f", shade=0, lip=.24)
    t.lay(oval(x + 4, y - 3.4, 4.6, 3.6, n=40), "f0725a", **PLAIN)
    t.lay(strip([(x, y - 9), (x + 1.4, y - 15)], [2, 1.8]), "6b3a4e", shade=0)
    whole, half = leaf(13, 8, .1)
    t.lay(turned(whole, 62, to=(x + 1, y - 11)), "2c7a56", shade=.3, drop=1)
    t.lay(turned(half, 62, to=(x + 1, y - 11)), "4b9f59", **PLAIN)
    return t


ALL = {"cut_shop": lambda: shop(True), "cut_shop_shut": lambda: shop(False), "ui_work_basket": basket, "ui_work_bed": bed, "ui_work_ice": ice,
       "ui_work_lamps": lamps, "ui_work_stones": stones, "ui_work_fish": fish, "ui_work_fruit": fruit}


def main():
    if sys.argv[1:2] == ["look"]:
        s, x, row = Image.new("RGB", (2300, 520), (70, 64, 120)), 8, 0
        for make in ALL.values():
            im = make().picture()
            s.paste(im, (x, 500 - im.height), im)
            x += im.width + 12
        s.save(Path(sys.argv[2]) / "things.jpg", quality=93)
        return
    for key, make in ALL.items():
        im = make().picture()
        im.save(ART / f"{key}@2x.webp", lossless=True, quality=80, method=5)
        print(key, im.size)


if __name__ == "__main__":
    main()
