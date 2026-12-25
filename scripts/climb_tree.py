#!/usr/bin/env python3
"""The leaves and the blossom of the great tree in the middle of the town (2026-12-24, his "rebuild the world tree"): clumps of leafy bunches, dark
below and light at the upper right, the last with blossoms, drawn with the pen of the town (2026-12-25, his "it looks like it's a 5 year old
kindergarden project"). Its wood, and the town round it, is scripts/climb_day.py. No picture is generated.

  python scripts/climb_tree.py           all of it into src/assets/art and Resources/Data/tree.json (then run unity_art.py)
  python scripts/climb_tree.py look <folder>     the town with the tree at four stages of growth (climb_day.py has been run before)

What it makes:
  ui_tree_leaf_1 to _10    the clumps, each hangs on a pin
  ui_tree_shade    the crown's shadow on the square
  ui_tree_bud, ui_tree_bud_open    the blossom in its fork, shut (standing) and open
  Resources/Data/tree.json     sizes, pins and the table of clumps, in design px (1280 x 720), made from SITS, never by hand
"""
import json
import math
import random
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, leaf, oval, turned  # noqa: E402
from climb_day import INK, SHOP, TREE, Pen, mix  # noqa: E402
from climb_ink import inked, rim  # noqa: E402
from climb_svg import shoot  # noqa: E402

ROOT = HERE.parent
ART, DATA = ROOT / "src" / "assets" / "art", ROOT / "unity" / "Assets" / "Resources" / "Data" / "tree.json"
FOOT = (699.1, 440.5)       # where the tree's foot stands on the screen (climb_day.py says it when it is run)
SMALL, BASE = .8, 402        # SITS is laid out for a tree this much bigger, whose foot stood at this height


# --- The clumps of leaves, drawn with the pen the town is drawn with ---

FAR, NEAR = ("#1c3a44", "#27504f"), ("#22473f", "#3a6644", "#7c944a", "#cfae58")
# How near it lies (0 far, in the shade; 1 the body; 2 in the light; 3 with blossoms), its seed, how big.
CLUMPS = [(0, 1, 236, 134), (0, 5, 210, 122), (1, 2, 196, 112), (1, 7, 186, 110), (1, 9, 160, 98), (2, 3, 152, 92), (2, 11, 138, 88), (2, 17, 120, 80), (3, 4, 146, 90), (3, 8, 128, 84)]
# The bunches a clump is made of: where, how big, in parts of the clump. The last lies on top.
BUNCH = {0: [(0, 0, .92, .90)], 1: [(-.24, -.02, .52, .70), (.24, -.04, .52, .72), (0, -.10, .56, .72), (0, .10, .60, .66)],
         2: [(-.23, 0, .54, .74), (.22, -.06, .56, .76), (0, .08, .56, .70)], 3: [(-.22, -.03, .56, .76), (.22, 0, .56, .76), (0, .09, .54, .66)]}


def edge(r, cx, cy, w, h, wide, long):
    """The outline of a bunch: a lumpy round, its edge made of leaves of uneven size that hang a little."""
    f = [r.uniform(0, 6.28) for _ in range(3)]

    def at(a, k=1):
        k *= 1 + .075 * math.sin(2 * a + f[0]) + .06 * math.sin(3 * a + f[1]) + .045 * math.sin(5 * a + f[2])
        return cx + w / 2 * k * math.cos(a), cy + h / 2 * k * math.sin(a)
    a = r.uniform(0, 6.28)
    end, cuts = a + 2 * math.pi, [a]
    while True:
        q = max(6, math.hypot(w / 2 * math.sin(a), h / 2 * math.cos(a)))
        a += wide * r.choice((.62, .8, 1, 1.15, 1.35)) / q
        if a > end - wide * .45 / q:
            break
        cuts.append(a)
    cuts.append(end)
    d = ""
    for a0, a1 in zip(cuts[:-1], cuts[1:]):
        A, B, m = at(a0, .96), at(a1, .96), (a0 + a1) / 2
        M, seg = at(m), math.dist(A, B)
        ox, oy = math.cos(m) / w, math.sin(m) / h
        l = math.hypot(ox, oy)
        ox, oy = ox / l, oy / l
        out = long * min(1.25, seg / wide) * r.uniform(.75, 1.15)
        lean = .18 * seg * (1 if math.cos(m) >= 0 else -1) * (oy < .55)
        tx, ty, b = M[0] + ox * out + lean, M[1] + oy * out * .85 + out * .28, out * .34
        c = [(p[0] * .62 + tx * .38 + ox * b, p[1] * .62 + ty * .38 + oy * b) for p in (A, B)]
        d += ("" if d else f"M{A[0]:.1f} {A[1]:.1f}") + f"Q{c[0][0]:.1f} {c[0][1]:.1f} {tx:.1f} {ty:.1f}Q{c[1][0]:.1f} {c[1][1]:.1f} {B[0]:.1f} {B[1]:.1f}"
    return d + "z"


def clump(p, cx, cy, w, h, kind, seed):
    r = random.Random(seed * 7 + 1)
    tones = FAR if kind == 0 else NEAR
    line = mix(tones[0], INK, .55)
    some = [(cx + x * w, cy + y * h, ww * w, hh * h, r.random() * 1e6) for x, y, ww, hh in BUNCH[kind]]

    def one(b, k=1, dx=0, dy=0, wide=17, long=10):
        return edge(random.Random(int(b[4] * k * 13)), b[0] + dx * b[2], b[1] + dy * b[3], b[2] * k, b[3] * k, wide, long)
    outs = [one(b) for b in some]
    # One ink line round all of it, then bunch over bunch, the light at the upper right of each.
    for d in outs:
        p.curve(d, INK, INK, 5.2)
    for b, d in zip(some, outs):
        p.curve(d, tones[0], line, 1.6)
        p.curve(one(b, .80, .05, -.09, 20 if kind == 0 else 16, 10 if kind == 0 else 8.5), tones[1], None)
        if kind == 0:
            continue
        p.curve(one(b, .50, .13, -.17, 13, 7), tones[2], None)
        if kind >= 2:
            p.curve(one(b, .25, .18, -.25, 9, 5), tones[3], None)
        for _ in range(5 if kind > 1 else 6):
            a, k, s, q = r.uniform(0, 6.28), r.uniform(.45, .86), r.uniform(3.4, 5), r.choice((-1, 1))
            x, y = b[0] + b[2] / 2 * k * math.cos(a), b[1] + b[3] / 2 * k * math.sin(a)
            p.line([(x - s * q, y - s * .35), (x, y + s * .4), (x + s * .9 * q, y - s * .5)], 1.25, line, .8, rough=0)
    if kind == 3:
        for dx, dy, n, c in ((-.24, .03, 9, "#d98f80"), (.12, -.12, 10, "#f3ddc2"), (.25, .16, 7.5, "#d98f80"), (-.06, -.22, 7.5, "#f6e6c4")):
            fx, fy, t = cx + dx * w, cy + dy * h, r.uniform(0, 1.2)
            for ink, wide in ((INK, 2.4), (None, 0)):
                for i in range(5):
                    a = t + i * 2 * math.pi / 5
                    p.circle(fx + math.cos(a) * n * .62, fy + math.sin(a) * n * .62, n * .52, c, ink, wide)
            p.circle(fx, fy, n * .36, "#ffc24d", INK, 1)


def shot(draws, w, h):
    """What `draws` puts on a sheet of w x h, as a picture at twice the size."""
    p = Pen(3)
    draws(p)
    with tempfile.TemporaryDirectory() as folder:
        out = Path(folder) / "sheet.png"
        if not shoot(p.svg(w, h), out, w, h, clear=True):
            raise SystemExit("no picture of the leaves")
        return Image.open(out).convert("RGBA").copy()


def shade():
    """The shadow the crown throws on the square, a leafy round, laid under the tree by RoadTownTree.cs."""
    return shot(lambda p: p.curve(edge(random.Random(5), 280, 64, 520, 104, 26, 11), "#2b2450", None), 560, 130)


# --- Where every clump sits: which (from 0), its middle across from the trunk and its height on the screen, how big, its layer (0 behind the
# wood, 1 before it, 2 on top), when it comes (how far the tree has grown). No two that come one after the other lie side by side.
SITS = [
    # Behind the boughs: the crown's whole shape.
    (0, -262, 196, 1.0, 0, .22), (1, 266, 190, 1.0, 0, .26), (1, -196, 118, 1.0, 0, .36), (0, 202, 114, 1.0, 0, .33), (0, -92, 72, 1.0, 0, .50),
    (1, 96, 70, 1.0, 0, .54), (1, -326, 186, .8, 0, .45), (0, 324, 180, .76, 0, .48), (1, 0, 58, .92, 0, .62),
    # Its heart, seen between the boughs.
    (1, -84, 146, 1.0, 0, .40), (0, 78, 140, 1.0, 0, .43), (1, -4, 178, .95, 0, .53), (0, -170, 206, .72, 0, .57), (1, 164, 200, .72, 0, .61),
    # The first green (before it there are only the young leaves on the wood itself, climb_day.py).
    (7, -222, 168, .72, 1, .02), (6, 214, 178, .66, 1, .05), (7, -300, 204, .70, 1, .08), (7, 128, 112, .66, 1, .11), (6, -120, 104, .62, 1, .14), (7, 300, 172, .70, 1, .17),
    # The crown's body.
    (2, -216, 206, .95, 1, .20), (3, 222, 198, .95, 1, .24), (4, -284, 168, .95, 1, .29), (4, 290, 160, .95, 1, .31), (3, -150, 140, .95, 1, .38),
    (2, 160, 130, .95, 1, .41), (4, -226, 120, .95, 1, .44), (4, 236, 112, .95, 1, .47), (4, -92, 92, .92, 1, .52), (4, 92, 88, .92, 1, .56), (3, -14, 62, .80, 1, .64),
    (4, -52, 124, .80, 1, .59), (4, 48, 118, .80, 1, .63),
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
        px, py = dx + u * math.cos(a) - v * math.sin(a), y - BASE + u * math.sin(a) + v * math.cos(a)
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
    t = Table(150, 151, 4)
    x, y = 75, 76
    for a in (28, 100, 172, 244, 316):
        r = math.radians(a - 90)
        whole, half = leaf(40, 22, 0)
        at = (x + math.cos(r) * 30, y + math.sin(r) * 30)
        t.lay(turned(whole, a, to=at), "3a6644", shade=.3, drop=2)
        t.lay(turned(half, a, to=at), "5f8248", shade=0, lip=0, under=0)
    petals(t, x, y, 10, 20, 52, 29, 0, "a9854f", "c9a566")
    petals(t, x, y, 10, 14, 42, 26, 18, "d3b478", "e6cd96")
    petals(t, x, y, 8, 8, 30, 21, 0, "eddcae", "f8edcf")
    t.lay(oval(x, y, 14.5, 14.5), "e08a34", shade=.40, drop=2)
    t.lay(oval(x + .6, y - .8, 11, 11), "ffc851", shade=.24, drop=1.2)
    for i in range(6):
        a = math.radians(i * 60 + 20)
        t.lay(oval(x + math.cos(a) * 6, y + math.sin(a) * 6, 1.7, 1.7, n=20), "f0983c", shade=0, lip=0, under=0)
    return t


def bud():
    """Shut: petals folded up over each other, green leaves round the foot."""
    t = Table(76, 106, 4)
    x, b = 38, 95

    def petal(dx, turn, long, wide, dark, light):
        whole, half = leaf(long, wide, 0)
        t.lay(turned(whole, turn, to=(x + dx, b - 10)), dark, shade=.40, drop=2.2, lip=.22)
        t.lay(turned(half, turn, to=(x + dx, b - 10)), light, shade=0, lip=0, under=0)
    for one in ((-4, -20, 60, 34, "a9854f", "c9a566"), (4, 20, 60, 34, "a9854f", "c9a566"), (-2, -9, 68, 34, "d3b478", "e6cd96"), (2, 10, 66, 33, "d3b478", "e6cd96"),
                (0, 0, 62, 30, "eddcae", "f8edcf")):
        petal(*one)
    for a, c in ((-52, "22473f"), (52, "3a6644"), (-24, "3a6644"), (26, "5f8248")):
        t.lay(turned(leaf(26, 15, 0)[0], a, to=(x, b - 4)), c, shade=.36, drop=1.8)
    t.lay(oval(x, b - 4, 6.5, 5, n=30), "3a6644", shade=.3, drop=1.4)
    return t


def fine(t):
    """The ink pass at 4 px a design px, a line all round it, then half the size: no step is left in its edge."""
    im = rim(inked(t.picture(), wide=6.4, edge=2, lo=3.5, hi=9, side=26, shade=.24, light=.1, lit=8), 6)
    on = Image.new("RGBA", (t.W, t.H))
    a, b = t.picture().getbbox(), im.getbbox()
    on.paste(im, (a[0] - 14, a[1] - 14))
    return on.convert("RGBa").resize((t.W // 2, t.H // 2), Image.LANCZOS).convert("RGBA")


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
    W, H, out = 280, 190, []

    def all_of_them(p):
        for i, (kind, seed, w, h) in enumerate(CLUMPS):
            clump(p, W * (i % 5) + W / 2, H * (i // 5) + H / 2, w, h, kind, seed)
    sheet = shot(all_of_them, W * 5, H * 2)
    for i, (kind, seed, w, h) in enumerate(CLUMPS):
        x, y = 2 * W * (i % 5), 2 * H * (i // 5)
        im, pin = cut_out(sheet.crop((x, y, x + 2 * W, y + 2 * H)), (W / 2, H / 2 + h * .24))
        out.append((im, {"key": f"ui_tree_leaf_{i + 1}", "w": im.width / 2, "h": im.height / 2, "pinX": round(pin[0], 1), "pinY": round(pin[1], 1)}))
    return out


def bring():
    lines = []
    for im, line in leaves():
        save(im, line["key"])
        lines.append(line)
    save(shade(), "ui_tree_shade")
    save(fine(bud()), "ui_tree_bud")
    save(fine(blossom()), "ui_tree_bud_open")
    tree = {"w": TREE[2], "h": TREE[3], "footX": round(FOOT[0] - TREE[0], 1), "footY": round(FOOT[1] - TREE[1], 1), "k": SMALL}
    DATA.write_text('{"tree": ' + json.dumps(tree) + ',\n "sprites": [\n  ' + ",\n  ".join(json.dumps(x) for x in lines) + '],\n "clumps": [\n  '
                    + ",\n  ".join(json.dumps(c) for c in placed(lines)) + "]}\n")


def stand(grown, pics, k=1.5):
    """The town with its tree so far grown, as Game/Fx/RoadTownTree.cs puts it together."""
    def lay(key, box):
        p = Image.open(ART / f"{key}@2x.webp").convert("RGBA")
        im.alpha_composite(p.resize((round(box[2] * k), round(box[3] * k)), Image.LANCZOS), (round(box[0] * k), round(box[1] * k)))
    im = Image.open(ART / "bg_road_town@2x.webp").convert("RGBA").resize((round(1280 * k), round(720 * k)), Image.LANCZOS)
    dark, wide = shade(), .35 + .65 * grown
    dark = dark.resize((round(560 * k * wide), round(130 * k * wide)), Image.LANCZOS)
    dark.putalpha(dark.getchannel("A").point(lambda v: v * .30))
    im.alpha_composite(dark, (round((FOOT[0] - 46) * k - dark.width / 2), round((FOOT[1] + 40) * k - dark.height / 2)))
    lay("ui_town_shop", SHOP)
    table = placed([line for _, line in pics])

    def layer(n):
        for c in table:
            if c["layer"] != n or c["at"] > grown:
                continue
            p, line = pics[c["s"]]
            if c["flip"]:
                p = p.transpose(Image.FLIP_LEFT_RIGHT)
            s = k / 2 * c["size"] * SMALL
            p = p.resize((max(1, round(p.width * s)), max(1, round(p.height * s))), Image.LANCZOS)
            u = ((line["w"] / 2 - line["pinX"]) * (-1 if c["flip"] else 1) * c["size"], (line["h"] / 2 - line["pinY"]) * c["size"])
            a = math.radians(c["turn"])
            x = FOOT[0] + SMALL * (c["x"] + u[0] * math.cos(a) - u[1] * math.sin(a))
            y = FOOT[1] + SMALL * (c["y"] + u[0] * math.sin(a) + u[1] * math.cos(a))
            p = p.rotate(-c["turn"], Image.BICUBIC, expand=True)
            at = [round(x * k - p.width / 2), round(y * k - p.height / 2)]
            if at[1] < 0:
                p, at[1] = p.crop((0, -at[1], p.width, p.height)), 0
            im.alpha_composite(p, tuple(at))
    layer(0)
    lay("ui_tree_bare", TREE)
    layer(1)
    layer(2)
    return im


def main():
    if sys.argv[1:2] == ["look"]:
        pics = leaves()
        s = Image.new("RGB", (1920, 1080))
        for i, g in enumerate((0, .3, .65, 1)):
            s.paste(stand(g, pics).convert("RGB").resize((960, 540), Image.LANCZOS), (i % 2 * 960, i // 2 * 540))
        s.save(Path(sys.argv[2]) / "tree.jpg", quality=93)
        return
    bring()


if __name__ == "__main__":
    main()
