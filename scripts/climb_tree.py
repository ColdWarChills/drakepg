#!/usr/bin/env python3
"""The great tree in the middle of the town (2026-12-24, his "rebuild the world tree"), cut from flat card since that night (his "art direction
needs a little help looks a bit AI ish"): it was painted before, thousands of glossy leaves. Now the trunk is a few ribbons that run from a root
up into a bough, four sheets deep, and its leaves are clumps cut in one piece: far ones one flat sheet, near ones two and a few folded leaves,
the last with blossoms. Drawn by hand here (the card itself: scripts/climb_cut.py), no picture is generated.

  python scripts/climb_tree.py           all of it into src/assets/art and Resources/Data/tree.json (then run unity_art.py)
  python scripts/climb_tree.py look <folder>     the tree at four stages of growth, on plain ground

What it makes:
  ui_tree_bare             the tree without a leaf
  ui_tree_leaf_1 to _10    the clumps, each hangs on a pin
  ui_tree_bud, ui_tree_bud_open    the blossom in its fork, shut (standing) and open
  Resources/Data/tree.json     sizes, pins and the table of clumps, in design px (1280 x 720), made from SITS, never by hand
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, bough, curve, flower, ink, leaf, leafy, mix, oval, strip, turned  # noqa: E402

ROOT = HERE.parent
ART, DATA = ROOT / "src" / "assets" / "art", ROOT / "unity" / "Assets" / "Resources" / "Data" / "tree.json"
BARK = ["2f2145", "4a2f52", "6d4256", "93584f", "b97c55"]
W, H, FX, FY = 760, 404, 380, 376          # the bare tree's picture and its foot in it, design px
SCREEN = (740, 402)                         # where that foot stands on the screen


def arch(w, h, n=24):
    a = np.linspace(0, math.pi, n)
    return np.concatenate([[(-w / 2, 0)], np.stack([-w / 2 * np.cos(a), -(h - w / 2) - w / 2 * np.sin(a)], 1), [(w / 2, 0)]])


def bare():
    t = Table(W, H, 2)

    def lay(polys, tone, shade=.42, drop=3.0):
        t.lay([p + (FX, FY) for p in polys], BARK[tone], shade=shade, drop=drop, lip=.20)
    # The farthest sheet: the whole tree's shape, dark, with the thin boughs that close the crown.
    far = []
    for pts, w, twigs in (
        ([(-352, 16), (-170, 2), (-60, -36), (-34, -110), (-96, -176), (-206, -212), (-346, -196)], [3, 20, 46, 46, 30, 16, 3],
         ((.70, 1, 96, 9, .22), (.80, 1, 84, 8, .24), (.88, -1, 44, 6, .1), (.90, 1, 56, 6, .2))),
        ([(356, 14), (174, 2), (64, -36), (40, -110), (100, -172), (212, -206), (350, -186)], [3, 20, 46, 46, 30, 16, 3],
         ((.70, -1, 98, 9, .22), (.80, -1, 86, 8, .24), (.88, 1, 44, 6, .1), (.90, -1, 56, 6, .2))),
        ([(-20, -60), (-30, -140), (-66, -226), (-92, -300), (-96, -352)], [60, 40, 20, 11, 2],
         ((.55, 1, 92, 10, .2), (.66, -1, 70, 8, .12), (.80, 1, 46, 6, .2))),
        ([(20, -60), (34, -140), (70, -222), (98, -296), (108, -350)], [60, 40, 20, 11, 2],
         ((.55, -1, 92, 10, .2), (.66, 1, 70, 8, .12), (.80, -1, 46, 6, .2))),
    ):
        far += bough(pts, w, twigs)
    lay(far, 0, shade=0, drop=1)
    # The foot of the trunk is whole: between the roots, where the door is, one looks at wood and not through the tree.
    lay([curve([(-86, 24, 1), (-60, 4), (-40, -34), (-26, -84), (0, -104), (28, -84), (44, -34), (66, 4), (92, 24, 1)], 10)], 1, shade=.3, drop=1.4)
    near = []
    for pts, w, twigs in (
        ([(-292, 22), (-150, 10), (-58, -30), (-22, -100), (-60, -178), (-150, -246), (-262, -292)], [3, 22, 50, 46, 32, 17, 3],
         ((.66, -1, 74, 9, .12), (.76, 1, 84, 9, .2), (.86, -1, 52, 6, .12), (.88, 1, 48, 6, .2))),
        ([(300, 22), (156, 10), (62, -30), (28, -100), (64, -172), (156, -238), (270, -282)], [3, 22, 50, 46, 32, 17, 3],
         ((.66, 1, 74, 9, .12), (.76, -1, 84, 9, .2), (.86, 1, 52, 6, .12), (.88, -1, 48, 6, .2))),
    ):
        near += bough(pts, w, twigs)
    lay(near, 1)
    # Ribbons that cross over the trunk.
    lay(bough([(218, 24), (110, 12), (36, -34), (-4, -92), (-46, -160), (-104, -214), (-206, -246)], [3, 20, 44, 44, 30, 17, 3],
              ((.72, 1, 96, 10, .2), (.84, -1, 50, 6, .12), (.88, 1, 44, 6, .2))), 2, drop=3.6)
    lay(bough([(-226, 26), (-118, 14), (-44, -32), (0, -88), (52, -154), (112, -208), (214, -236)], [3, 20, 42, 40, 28, 17, 3],
              ((.72, -1, 96, 10, .2), (.84, 1, 50, 6, .12), (.88, -1, 44, 6, .2))), 2, drop=3.6)
    # What the lamp catches.
    lay(bough([(-128, 26), (-66, 10), (-30, -30), (-20, -84), (-50, -146), (-88, -190), (-120, -236)], [3, 16, 26, 25, 17, 9, 2]), 3, drop=2.6)
    lay(bough([(140, 26), (74, 12), (38, -26), (24, -76), (46, -134), (84, -178), (120, -226)], [3, 16, 26, 24, 16, 9, 2]), 3, drop=2.6)
    lay(bough([(78, 26), (40, 14), (16, -14), (4, -56), (-14, -104), (-34, -138)], [3, 13, 18, 17, 11, 2]), 4, drop=2.2)
    # Somebody lives in it: a door, two small windows.
    plain = dict(shade=0, lip=0, under=0)
    foot = np.array([FX - 4, FY + 20])
    t.lay(arch(36, 46) + foot, BARK[0], shade=.4, drop=2)
    t.lay(arch(26, 38) + foot, "ffcf74", **plain)
    t.lay(np.array([(0, 0), (13, 0), (13, -25), (9.2, -34), (0, -38)]) + foot, "e79a4a", **plain)
    for x, y in ((-38, -50), (33, -55)):
        t.lay(arch(13, 18) + (FX + x, FY + y), BARK[0], shade=.36, drop=1.6)
        t.lay(arch(8.4, 13) + (FX + x, FY + y - 2), "ffcf74", **plain)
        t.lay(np.array([(-.7, -2), (.7, -2), (.7, -15), (-.7, -15)]) + (FX + x, FY + y), BARK[0], **plain)
    return t


# --- The clumps of leaves ---

LEAF = [["17474c"], ["1f5f54", "2f8058"], ["2c7a56", "4b9f59", "86c763", "a5d977"]]
# How near it lies (0 far, one sheet; 1 two sheets; 2 with folded leaves; 3 with blossoms), its seed, how big.
CLUMPS = [(0, 1, 236, 134), (0, 5, 210, 122), (1, 2, 196, 112), (1, 7, 186, 110), (1, 9, 160, 98), (2, 3, 152, 92), (2, 11, 138, 88), (2, 17, 120, 80), (3, 4, 146, 90), (3, 8, 128, 84)]


def clump(kind, seed, w, h):
    rnd = np.random.default_rng(seed)
    t = Table(w + 30, h + 30, 2)
    cx, cy = (w + 30) / 2, (h + 30) / 2
    big, wide = ((38, 21), (34, 18), (30, 17), (30, 17))[kind]
    n = int((w + h) * math.pi / 2 / (wide * 1.42))
    tones = LEAF[min(kind, 2)]
    t.lay(leafy(w * .5 - big * .42, h * .5 - big * .42, cx, cy, n, big, wide, rnd), tones[0], shade=0, lip=.14)
    if kind >= 1:
        t.lay(leafy(w * .35 - big * .30, h * .35 - big * .24, cx + w * .03, cy - h * .05, max(7, int(n * .62)), big * .92, wide * .95, rnd), tones[1], shade=.40, drop=2.6)
    if kind == 2:
        for i in range(5):
            a = -90 + (i / 4 - .5) * 150 + rnd.uniform(-8, 8)
            r = math.radians(a)
            whole, half = leaf(big * rnd.uniform(.9, 1.05), wide, rnd.uniform(-.1, .1))
            at = (cx + w * .05 + math.cos(r) * w * .05, cy - h * .02 + math.sin(r) * h * .06)
            t.lay(turned(whole, a + 90, to=at), tones[2], shade=.34, drop=1.8)
            t.lay(turned(half, a + 90, to=at), tones[3], shade=0, lip=.08, under=0)
    if kind == 3:
        for x, y, r, c in ((-.20, .06, 15, "f28fa6"), (.16, -.16, 17, "ffd9dc"), (.22, .20, 12, "f28fa6"), (-.06, -.24, 12, "ffe9c8")):
            fx, fy = cx + x * w, cy + y * h
            t.lay(flower(fx, fy, r, 5, rnd.uniform(0, 72), .60), c, shade=.40, drop=2.2)
            t.lay(oval(fx, fy, r * .26, r * .26), "ffc24d", shade=.2, drop=.8)
    return t


# --- Where every clump sits: which (from 0), its middle across from the trunk and its height on the screen, how big, its layer (0 behind the
# wood, 1 before it, 2 on top), when it comes (how far the tree has grown). No two that come one after the other lie side by side.
SITS = [
    # Behind the boughs: the crown's whole shape.
    (0, -262, 196, 1.0, 0, .22), (1, 266, 190, 1.0, 0, .26), (1, -196, 118, 1.0, 0, .36), (0, 202, 114, 1.0, 0, .33), (0, -92, 72, 1.0, 0, .50),
    (1, 96, 70, 1.0, 0, .54), (1, -326, 186, .8, 0, .45), (0, 324, 180, .76, 0, .48), (1, 0, 58, .92, 0, .62),
    # The first green.
    (7, -222, 168, .72, 1, .02), (6, 214, 178, .66, 1, .05), (7, -300, 204, .70, 1, .08), (7, 128, 112, .66, 1, .11), (6, -120, 104, .62, 1, .14), (7, 300, 172, .70, 1, .17),
    # The crown's body.
    (2, -216, 206, .95, 1, .20), (3, 222, 198, .95, 1, .24), (4, -284, 168, .95, 1, .29), (4, 290, 160, .95, 1, .31), (3, -150, 140, .95, 1, .38),
    (2, 160, 130, .95, 1, .41), (4, -226, 120, .95, 1, .44), (4, 236, 112, .95, 1, .47), (4, -92, 92, .92, 1, .52), (4, 92, 88, .92, 1, .56), (3, -14, 62, .80, 1, .64),
    # On top, light; then the blossoms.
    (5, -176, 182, .90, 2, .58), (6, 186, 172, .90, 2, .60), (6, -250, 150, .90, 2, .66), (5, 262, 142, .90, 2, .68), (7, -120, 120, .95, 2, .70),
    (7, 128, 112, .95, 2, .72), (6, -180, 98, .85, 2, .74), (6, 196, 92, .85, 2, .76), (7, -48, 72, .90, 2, .78), (7, 52, 68, .90, 2, .80),
    (8, -232, 196, .80, 2, .82), (9, 226, 188, .80, 2, .84), (9, -160, 136, .80, 2, .86), (8, 168, 126, .78, 2, .88), (9, -292, 170, .72, 2, .90),
    (9, 296, 162, .72, 2, .92), (8, -90, 86, .72, 2, .94), (9, 92, 80, .72, 2, .96), (9, 0, 52, .70, 2, .98),
]


def placed(sprites):
    """The table above as the game reads it: each clump by its pin, from the foot."""
    out = []
    for n, (i, dx, y, size, layer, at) in enumerate(SITS):
        rnd = np.random.default_rng(900 + n)
        sp, flip = sprites[i], bool(rnd.random() < .5)
        turn = float(np.clip(dx / 300 * 20, -22, 22) + rnd.uniform(-6, 6))
        # The pin's place, when the picture's middle is to be at dx, y.
        a, u, v = math.radians(turn), (sp["pinX"] - sp["w"] / 2) * (-1 if flip else 1) * size, (sp["pinY"] - sp["h"] / 2) * size
        px, py = dx + u * math.cos(a) - v * math.sin(a), y - SCREEN[1] + u * math.sin(a) + v * math.cos(a)
        out.append({"s": i, "x": round(px, 1), "y": round(py, 1), "size": size, "turn": round(turn, 1), "flip": flip, "layer": layer, "at": at})
    return out


# --- The blossom that brings a new hero ---

def petals(t, x, y, n, r0, long, wide, turn, dark, light):
    """A ring of folded petals, each lying a little on the one before."""
    for i in range(n):
        a = turn + i * 360 / n
        r = math.radians(a - 90)
        whole, half = leaf(long, wide, 0)
        at = (x + math.cos(r) * r0, y + math.sin(r) * r0)
        t.lay(turned(whole, a, to=at), dark, shade=.40, drop=2.4, lip=.22)
        t.lay(turned(half, a, to=at), light, shade=0, lip=0, under=0)


def blossom():
    t = Table(150, 151, 2)
    x, y = 75, 76
    for a in (28, 100, 172, 244, 316):
        r = math.radians(a - 90)
        whole, half = leaf(40, 22, 0)
        at = (x + math.cos(r) * 30, y + math.sin(r) * 30)
        t.lay(turned(whole, a, to=at), "2c7a56", shade=.3, drop=2)
        t.lay(turned(half, a, to=at), "4b9f59", shade=0, lip=0, under=0)
    petals(t, x, y, 10, 20, 52, 29, 0, "cf5f86", "e27a9b")
    petals(t, x, y, 10, 14, 42, 26, 18, "ee93ab", "f7afbf")
    petals(t, x, y, 8, 8, 30, 21, 0, "fbc3c6", "ffdcd8")
    t.lay(oval(x, y, 14.5, 14.5), "f0983c", shade=.40, drop=2)
    t.lay(oval(x + .6, y - .8, 11, 11), "ffc851", shade=.24, drop=1.2)
    for i in range(6):
        a = math.radians(i * 60 + 20)
        t.lay(oval(x + math.cos(a) * 6, y + math.sin(a) * 6, 1.7, 1.7, n=20), "f0983c", shade=0, lip=0, under=0)
    return t


def bud():
    """Shut: petals folded up over each other, green leaves round the foot."""
    t = Table(61, 92, 2)
    x, b = 30.5, 86

    def petal(dx, turn, long, wide, dark, light):
        whole, half = leaf(long, wide, 0)
        t.lay(turned(whole, turn, to=(x + dx, b - 10)), dark, shade=.40, drop=2.2, lip=.22)
        t.lay(turned(half, turn, to=(x + dx, b - 10)), light, shade=0, lip=0, under=0)
    for one in ((-4, -20, 60, 34, "cf5f86", "e27a9b"), (4, 20, 60, 34, "cf5f86", "e27a9b"), (-2, -9, 68, 34, "ee93ab", "f7afbf"), (2, 10, 66, 33, "ee93ab", "f7afbf"),
                (0, 0, 62, 30, "fbc3c6", "ffdcd8")):
        petal(*one)
    for a, c in ((-52, "1f5f54"), (52, "2c7a56"), (-24, "2c7a56"), (26, "4b9f59")):
        t.lay(turned(leaf(26, 15, 0)[0], a, to=(x, b - 4)), c, shade=.36, drop=1.8)
    t.lay(oval(x, b - 4, 6.5, 5, n=30), "2c7a56", shade=.3, drop=1.4)
    return t


# --- Into the game ---

def save(im, key):
    im.save(ART / f"{key}@2x.webp", lossless=True, quality=80, method=6, exact=False)
    print(key, im.size)
    return im.size


def cut_out(im, pin):
    """Without its empty border (even sizes); where its pin is in it."""
    x0, y0, x1, y1 = im.getbbox()
    x1, y1 = x1 + (x1 - x0) % 2, y1 + (y1 - y0) % 2
    return im.crop((x0, y0, x1, y1)), (pin[0] - x0 / 2, pin[1] - y0 / 2)


def leaves():
    """Every clump, and where the pin is it hangs on: under its middle."""
    out = []
    for i, (kind, seed, w, h) in enumerate(CLUMPS):
        im, pin = cut_out(clump(kind, seed, w, h).picture(), ((w + 30) / 2, (h + 30) / 2 + h * .24))
        out.append((im, {"key": f"ui_tree_leaf_{i + 1}", "w": im.width / 2, "h": im.height / 2, "pinX": round(pin[0], 1), "pinY": round(pin[1], 1)}))
    return out


def bring():
    wood = bare().picture()
    save(wood, "ui_tree_bare")
    lines = []
    for im, line in leaves():
        save(im, line["key"])
        lines.append(line)
    save(bud().picture(), "ui_tree_bud")
    save(blossom().picture(), "ui_tree_bud_open")
    tree = {"w": wood.width / 2, "h": wood.height / 2, "footX": FX, "footY": FY}
    DATA.write_text('{"tree": ' + json.dumps(tree) + ',\n "sprites": [\n  ' + ",\n  ".join(json.dumps(x) for x in lines) + '],\n "clumps": [\n  '
                    + ",\n  ".join(json.dumps(c) for c in placed(lines)) + "]}\n")


def stand(grown, back, k=1.5):
    """The tree so far grown on this picture (1280 x 720 at `k`), as Game/Fx/RoadTownTree.cs puts it together."""
    im = back.convert("RGBA")
    pics = [q for q in leaves()]
    table = placed([line for _, line in pics])

    def layer(n):
        for c in table:
            if c["layer"] != n or c["at"] > grown:
                continue
            p, line = pics[c["s"]]
            if c["flip"]:
                p = p.transpose(Image.FLIP_LEFT_RIGHT)
            s = k / 2 * c["size"]
            p = p.resize((max(1, round(p.width * s)), max(1, round(p.height * s))), Image.LANCZOS)
            u = ((line["w"] / 2 - line["pinX"]) * (-1 if c["flip"] else 1) * c["size"], (line["h"] / 2 - line["pinY"]) * c["size"])
            a = math.radians(c["turn"])
            x = SCREEN[0] + c["x"] + u[0] * math.cos(a) - u[1] * math.sin(a)
            y = SCREEN[1] + c["y"] + u[0] * math.sin(a) + u[1] * math.cos(a)
            p = p.rotate(-c["turn"], Image.BICUBIC, expand=True)
            at = [round(x * k - p.width / 2), round(y * k - p.height / 2)]
            if at[1] < 0:
                p, at[1] = p.crop((0, -at[1], p.width, p.height)), 0
            im.alpha_composite(p, tuple(at))
    layer(0)
    wood = bare().picture()
    wood = wood.resize((round(wood.width * k / 2), round(wood.height * k / 2)), Image.LANCZOS)
    im.alpha_composite(wood, (round((SCREEN[0] - FX) * k), round((SCREEN[1] - FY) * k)))
    layer(1)
    layer(2)
    return im


def main():
    if sys.argv[1:2] == ["look"]:
        back = Image.new("RGB", (1920, 1080), (46, 38, 98))
        s = Image.new("RGB", (1920, 1080))
        for i, g in enumerate((.1, .45, .75, 1)):
            s.paste(stand(g, back).convert("RGB").resize((960, 540), Image.LANCZOS), (i % 2 * 960, i // 2 * 540))
        s.save(Path(sys.argv[2]) / "tree.jpg", quality=93)
        return
    bring()


if __name__ == "__main__":
    main()
