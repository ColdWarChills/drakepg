#!/usr/bin/env python3
"""The great paper tree in the middle of the heroes' town (2026-12-24): the bare tree, the clumps of leaves and blossoms that
grow on it, the bud in its heart, and where every clump sits.

Local ComfyUI + Qwen-Image 2.1, as scripts/climb_town.py (port 8188; not while Unity is in Play). Tries go to art/redo/tree/
(git-ignored); `bring` makes the game's pictures and its table from the picked ones (PICK; then run unity_art.py).

  python scripts/climb_tree.py bare c:22                       the bare tree on green (words: BARES)
  python scripts/climb_tree.py sheet leaves:31 blossoms:31     single leaves and blossoms on blue, what the clumps are laid from
  python scripts/climb_tree.py bud shut:13 open:12             the bud, shut and open, on blue
  python scripts/climb_tree.py leaf cloud:44 tiers:44 fan:44   whole drawn clumps: not used, they look like one stamp (an artichoke)
  python scripts/climb_tree.py bring [bare] [leaf] [bud]       everything (or only that) into src/assets/art, and tree.json, a minute
  python scripts/climb_tree.py mock [folder]                   the tree in the town, grown 0, .15, .45, .75 and 1, as the game does it

  ui_tree_bare           the tree without a leaf; ui_tree_leaf_1 to _3 big clumps, _4 to _6 middle ones, _7 thick with blossoms, _8 loosely strewn
  ui_tree_bud, _bud_open the bud
  Resources/Data/tree.json   sizes, pins and the table of clumps, in design px (1280 x 720); made here from SITS, never by hand

A clump is laid by the script from 120 to 190 single leaves (and blossoms) in three sheets, each leaf with its own shadow on what lies under it
(clump). To change the crown: SITS (where, how big, when), placed (turn and tint), then `bring leaf` or only `bring none`.
"""
import io
import json
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter as F

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_papercut import CARD, PLAIN  # noqa: E402

ROOT = HERE.parent
OUT, ART = ROOT / "art" / "redo" / "tree", ROOT / "src" / "assets" / "art"

FLAT = ("The background is one perfectly flat, even, pure bright {c} in every empty place, also in all the gaps{gaps}: "
        "no scenery, no floor, no shadow on it, no text, no letters, no frame.")
GREEN = FLAT.format(c="green colour (#00FF00)", gaps=" between the branches")
BLUE = FLAT.format(c="blue colour (#0000FF)", gaps="")

TREE = ("One gigantic ancient tree, made as a layered cut-paper craft masterpiece for a paper theatre: it is built from " + CARD + ". " + PLAIN + "{words} " +
        "The tree is completely bare, there is not one leaf on it. Seen straight from the front, the whole tree visible with an empty margin on all four sides: nothing touches the edge of the picture. " + GREEN)
WIDE = (2176, 992)
BARES = {
    "a": "Its crown is very wide, flat and balanced, more than twice as wide as it is high, like an old umbrella acacia or a giant bonsai: from a short, mighty, twisted trunk a few thick main branches sweep out far to the left and far to the right and fork again and again into many fine twigs that fill the whole crown evenly. "
         "Great roots spread wide over the ground like an open hand. It is of dark warm brown, umber, burgundy and violet card in many layers, the front layers warmer and lighter, the back ones dark violet, and every sheet has a crisp pale cut edge that catches the light. "
         "Tiny folded paper houses with steep roofs and warm golden lit windows nestle between its roots, each no higher than a root, and make the tree look giant; at the foot of the trunk is a tiny arched door and higher up two tiny lit windows.",
    "b": "An old, wise, beautiful world tree, a little sad, not scary: smooth flowing curved branches without thorns. The crown is a wide low dome, twice as wide as it is high and evenly filled from the left end to the right end with elegant branches that fork again and again and turn up at their tips. The trunk is short, very thick, and twisted like a rope of folded card strips. "
         "Its great roots run out to both sides in long waves. Dark chocolate brown, plum and violet card, stacked in many thick layers with real depth, every edge a thin pale cream cut line that catches warm light from below. "
         "Between the roots stands a tiny village of a dozen folded paper houses with glowing golden windows, so small that the tree is a mountain above them; a tiny lit door and two little lit round windows are cut into the trunk.",
    "c": "An old, wise, beautiful world tree, a little sad, not scary: smooth flowing curved branches without thorns. The whole tree is panoramic, much wider than high. The crown is a very wide, low, flat dome, nearly three times as wide as it is high, evenly filled from the far left end to the far right end with elegant branches that fork again and again and turn up at their tips; the lowest branches reach out far and level to both sides. The trunk is very short and enormously thick, twisted like a rope of folded card strips, and splits low above the ground into five big main branches. "
         "Its great roots run out to both sides in long low waves, not wider than the crown. Dark chocolate brown, plum and violet card, stacked in many thick layers with real depth, every edge a thin pale cream cut line that catches warm light from below. "
         "In the hollows between the roots, on the left and on the right, nestle small groups of tiny folded paper houses with steep roofs and glowing golden windows, so small that the tree is a mountain above them; in the middle, at the foot of the trunk, is one tiny arched wooden door with three steps, and one tiny lit window is cut into the trunk beside it.",
}

TONES = ("The leaves lie in three clear layers: the ones at the back are deep teal green and dark, the middle ones are rich emerald and leaf green, "
         "the ones in front are fresh, light spring green, and a few at the upper left edge are touched with warm gold where the light comes through. ")
CLUMP = ("{what}, made as a layered cut-paper craft piece: it is built from " + CARD + ". " + PLAIN + "{more}" + TONES +
         "The outline is soft and irregular and made only of leaf tips. No stem, no branch, no twig, no flower, no white border round it. "
         "Seen straight from the front, floating in the middle of the picture with a wide empty margin on all four sides. " + BLUE)
CLUMPS = {
    "cloud": ("One dense wide cloud-shaped clump of tree foliage", "It is made of about seventy small pointed oval leaves that overlap like the feathers of a bird, all fanning outward from the middle, each with one fold along its middle that gives it a light half and a dark half. "),
    "tiers": ("One wide airy tuft of tree foliage", "It is made of four stacked sheets of card, one in front of the other with deep soft shadows between them; the edge of every sheet is cut all along into a fringe of many small pointed leaf tips, and the front sheet is smaller and lower than the ones behind it. "),
    "fan": ("One wide bunch of tree foliage", "It is made of about thirty bigger folded leaves, slim and pointed, spread like open fans on top of each other, some seen from the side, curling a little off the sheet, with deep soft shadows between them. "),
}
SHEET = ("Twelve separate things cut out of card, laid out in a neat grid of four columns and three rows, far apart from each other, none touching: {what}. "
         "Every one is made of smooth card with a crisp scissor-cut edge and a thin pale cut rim, very large and clear, seen straight from above. " + PLAIN + BLUE)
SHEETS = {
    "leaves": "twelve single paper leaves, all pointing straight up, slim pointed almond shapes, each a little different in shape and bend, each folded once along its middle so that its left half is light spring green and its right half is a darker leaf green, with no stem",
    "blossoms": "twelve single open paper blossoms of a cherry tree, each with five rounded folded petals in two or three layers, some seen straight from the front and some turned half to the side; four are warm rose pink, four are pale cream white with a pink heart, four are soft peach and gold; each has a small golden middle",
}
BUD = ("{what}, made as a layered cut-paper craft piece: it is built from " + CARD + ". " + PLAIN +
       "Seen straight from the front, floating in the middle of the picture with a wide empty margin on all four sides. " + BLUE)
BUDS = {
    "shut": "One big closed flower bud that hangs straight down like a round paper lantern: a plump drop shape, a little higher than wide, of pale warm cream and soft peach translucent card petals that close round each other, only three or four big smooth petals, softly lit from inside by a warm golden light, so that its whole middle is one plain, calm, bright, empty face without any fold or line; round its top sit five pointed green sepals like a small crown, and above them a short curved green stalk",
    "open": "One big wide open paper lily seen from the front and a little from below, like a round paper lantern whose petals have folded out: ten broad pointed petals in two rings spread wide to both sides, wider than high, pale warm cream card that turns to soft peach and rose at the tips, and in its middle an open cup that glows bright golden, full of light, with a few small golden paper stamens; behind the petals a few pointed green sepals and above them a short curved green stalk",
}


def flat_off(im, ch):
    """The drawn thing off its flat green (ch 1) or blue (ch 2) ground: how much of the ground shows through every pixel, and that much taken out."""
    a = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    rest = np.maximum(a[..., (ch + 1) % 3], a[..., (ch + 2) % 3])
    ex = a[..., ch] - rest
    ref = np.median(np.concatenate([ex[:6].ravel(), ex[-6:].ravel()]))
    base = np.median(np.concatenate([a[:6].reshape(-1, 3), a[-6:].reshape(-1, 3)]), 0)
    al = 1 - np.clip((ex - .04) / (ref * .94 - .04), 0, 1)
    rgb = (a - base * (1 - al[..., None])) / np.maximum(al[..., None], .05)
    lim = np.maximum(rgb[..., (ch + 1) % 3], rgb[..., (ch + 2) % 3])
    rgb[..., ch] = np.minimum(rgb[..., ch], lim)
    return np.dstack([np.clip(rgb, 0, 1), al])


def pic(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))


def num(p):
    return np.asarray(p).astype(np.float32) / 255


def shrunk(a, size):
    """Made smaller with its colour weighed by its coverage, so no dark or bright edge comes in; the colour runs on under the clear part."""
    pre = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]])
    out = np.dstack([np.asarray(Image.fromarray(pre[..., i]).resize(size, Image.LANCZOS)) for i in range(4)])
    al = np.clip(out[..., 3], 0, 1)
    rgb = np.clip(out[..., :3] / np.maximum(out[..., 3:], 1e-3), 0, 1)
    seen = np.where(al[..., None] > .03, rgb, 0)
    w = (al > .03).astype(np.float32)
    for r in (2, 6):
        blr = [num(pic(x).filter(F.GaussianBlur(r))) for x in (seen[..., 0], seen[..., 1], seen[..., 2], w)]
        near = np.dstack(blr[:3]) / np.maximum(blr[3], 1e-3)[..., None]
        seen = np.where((w < .5)[..., None] & (blr[3] > .01)[..., None], near, seen)
        w = np.maximum(w, (blr[3] > .01).astype(np.float32))
    return np.dstack([np.clip(seen, 0, 1), np.where(al < .012, 0, al)])


def save(a, key):
    im = pic(a)
    im.save(ART / f"{key}@2x.webp", quality=94, method=6, exact=True)
    return im.size


# --- The bare tree ---

PICK = {"bare": "c_22", "leaves": "leaves_31", "blossoms": "blossoms_31", "shut": "shut_13", "open": "open_12"}
SCALE = (.394, .421)      # design px for one px of the drawing, across and down: a touch slimmer than drawn
FOOT = (1076, 918)        # the middle of the trunk on the ground, in the drawing


def bare():
    a = flat_off(Image.open(OUT / f"bare_{PICK['bare']}.png"), 1)
    rgb, al = a[..., :3], a[..., 3]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h, w = al.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # The ground's green lies on every thin twig and edge: bark is never greener than it is red, a cut edge is cream.
    lum = rgb @ np.array([.35, .5, .15], np.float32)
    window = np.clip((yy - 640) / 20, 0, 1) * np.clip((r - b - .33) / .1, 0, 1) * np.clip((r - g - .08) / .05, 0, 1)
    cream = np.clip((lum - .28) / .35, 0, 1)[..., None]
    bark = lum[..., None] * (np.array([1.42, .86, .82], np.float32) * (1 - cream) + np.array([1.16, .95, .76], np.float32) * cream)
    top = r[..., None] * (.63 + .26 * cream)
    off = (np.clip((g[..., None] - top) / np.maximum(top * .10, .01), 0, 1) * (1 - window[..., None]))
    rgb = rgb * (1 - off) + bark * off
    rgb[..., 2] = np.where(window > 0, rgb[..., 2], np.maximum(rgb[..., 2], rgb[..., 0] * (.42 + .26 * cream[..., 0])))
    # Lit from inside the square: warm and bright at the foot, a cooler violet in the crown.
    low = np.clip((yy - 330) / 560, 0, 1)[..., None]
    lit = np.array([1.10, 1.02, 1.12], np.float32) * (1 - low) + np.array([1.62, 1.30, 1.02], np.float32) * low
    side = 1 + .10 * np.exp(-((xx - FOOT[0]) / 420) ** 2)[..., None]
    rgb = np.where(window[..., None] > 0, rgb * (1 + .12 * window[..., None]), 0) + np.where(window[..., None] > 0, 0, 1 - np.exp(-rgb * lit * side * 1.02)) * 1.06
    al = np.clip(al * 1.25 - .06, 0, 1)
    ys, xs = np.where(al > .25)
    x0, x1, y0, y1 = xs.min() - 6, xs.max() + 7, ys.min() - 6, ys.max() + 7
    a = np.dstack([np.clip(rgb, 0, 1), al])[y0:y1, x0:x1]
    size = round((x1 - x0) * SCALE[0] * 2), round((y1 - y0) * SCALE[1] * 2)
    a = shrunk(a, size)
    return a, ((FOOT[0] - x0) * SCALE[0], (FOOT[1] - y0) * SCALE[1])


# --- The clumps, laid from single leaves and blossoms cut out of a drawn sheet: every leaf its own piece with its own shadow ---

FINE = 4                  # px of the laying table for one design px (the game's pictures have 2)
GREENS = {                # a leaf's dark half, its light half, its cut edge
    "deep": ((6, 52, 62), (12, 84, 86), (70, 146, 138)), "teal": ((8, 74, 72), (18, 112, 98), (96, 176, 152)),
    "green": ((18, 104, 66), (42, 146, 82), (142, 206, 138)), "leaf": ((52, 142, 60), (104, 190, 74), (204, 236, 150)),
    "fresh": ((112, 178, 56), (176, 222, 84), (238, 250, 176)), "gold": ((206, 148, 44), (246, 198, 84), (255, 238, 178)),
}
LADDER = ["deep", "teal", "green", "leaf", "fresh"]


def pieces(path, least=.004):
    """Every separate thing on a drawn sheet, as coverage and colour, from the top left on."""
    a = flat_off(Image.open(path), 2)
    al = a[..., 3]
    s = 8
    small = np.asarray(pic(al).resize((al.shape[1] // s, al.shape[0] // s), Image.BOX)) > 100
    seen, out = np.zeros(small.shape, bool), []
    for y0, x0 in zip(*np.where(small)):
        if seen[y0, x0]:
            continue
        seen[y0, x0], todo, got = True, [(y0, x0)], []
        while todo:
            y, x = todo.pop()
            got.append((y, x))
            for v, u in ((y, x + 1), (y + 1, x), (y, x - 1), (y - 1, x)):
                if 0 <= v < small.shape[0] and 0 <= u < small.shape[1] and small[v, u] and not seen[v, u]:
                    seen[v, u] = True
                    todo.append((v, u))
        if len(got) < least * small.size:
            continue
        ys, xs = np.array(got).T
        t, b, l, r = max(ys.min() * s - 6, 0), ys.max() * s + s + 6, max(xs.min() * s - 6, 0), xs.max() * s + s + 6
        out.append(a[t:b, l:r])
    return out


def leaf_cuts():
    """The sheet's single leaves as (how light, coverage), tip up; the ones drawn in pairs are left out."""
    out = []
    for a in pieces(OUT / f"sheet_{PICK['leaves']}.png"):
        if a.shape[1] / a.shape[0] > .33:
            continue
        lum = a[..., :3] @ np.array([.3, .59, .11], np.float32)
        sure = a[..., 3] > .95
        lo, hi = np.percentile(lum[sure], (6, 90))
        out.append((np.clip((lum - lo) / (hi - lo), 0, 1.0), np.clip(a[..., 3] * 1.3 - .15, 0, 1)))
    return out


def coloured(cut, tones, long, wide):
    """One leaf as a picture `long` design px long, in its three colours."""
    t, al = cut
    dark, light, edge = (np.array(c, np.float32) / 255 for c in tones)
    rgb = dark + (light - dark) * np.clip(t, 0, 1)[..., None]
    inner = num(pic(al).filter(F.MinFilter(9)).filter(F.GaussianBlur(1.5)))
    rgb = rgb * inner[..., None] + (edge * .75 + rgb * .25) * (1 - inner[..., None])
    im = pic(np.dstack([rgb, al]))
    h = max(round(long * FINE), 4)
    return im.resize((max(round(h * al.shape[1] / al.shape[0] * wide), 3), h), Image.LANCZOS)


class Table:
    """Where a clump is laid, piece on piece; the middle of the table is (0, 0)."""

    def __init__(self, w, h):
        self.w, self.h = round(w * FINE), round(h * FINE)
        self.im = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))

    def lay(self, im, x, y, turn, foot=.94, shade=.42):
        """`im` with its foot (or its middle, foot .5) on x, y, turned clockwise; its shadow falls on what lies there already."""
        r = int(max(im.size) * 1.1) + 12
        c = Image.new("RGBA", (2 * r, 2 * r), (0, 0, 0, 0))
        c.paste(im, (r - im.width // 2, r - round(im.height * foot)))
        c = c.rotate(-turn, Image.BICUBIC)
        ox, oy = round(x * FINE + self.w / 2) - r, round(y * FINE + self.h / 2) - r
        under = self.im.crop((ox, oy, ox + 2 * r, oy + 2 * r))
        a = c.getchannel("A")
        sh = Image.new("L", c.size, 0)
        sh.paste(a, (round(.4 * FINE), round(1.3 * FINE)))
        sh = sh.filter(F.GaussianBlur(1.1 * FINE))
        dark = Image.new("RGBA", c.size, (2, 22, 40, 255))
        dark.putalpha(under.getchannel("A"))
        under = Image.composite(dark, under, sh.point(lambda v: int(v * shade)))
        under.alpha_composite(c)
        self.im.paste(under, (ox, oy))

    def done(self, cast=.34):
        """The clump with the soft shadow it throws on the branches and clumps behind it."""
        a = self.im.getchannel("A")
        sh = Image.new("L", a.size, 0)
        sh.paste(a, (0, round(3.2 * FINE)))
        sh = sh.filter(F.GaussianBlur(3 * FINE)).point(lambda v: int(v * cast))
        base = Image.new("RGBA", a.size, (4, 14, 34, 255))
        base.putalpha(sh)
        base.alpha_composite(self.im)
        return base


# A clump's lobes: middle x, y, half width, half height, in design px from the clump's middle.
SHAPES = [
    [(-40, 9, 36, 25), (44, 12, 34, 24), (2, -8, 46, 34)],
    [(48, 14, 32, 22), (-36, -10, 38, 30), (12, 2, 42, 32)],
    [(-54, 12, 27, 20), (-14, -10, 38, 30), (32, -4, 38, 28), (58, 14, 25, 18)],
    [(-26, 5, 28, 24), (20, -3, 36, 29)],
    [(24, 9, 30, 22), (-18, -4, 35, 28)],
    [(-30, 9, 24, 18), (28, 8, 26, 19), (0, -7, 30, 26)],
    [(-24, 5, 29, 24), (22, -2, 33, 27)],
    [(26, 6, 28, 23), (-18, -3, 35, 27)],
]


def inside(shape, x, y, grow=1.0):
    """How deep a point lies in a clump's lobes: 0 at the rim, 1 in the middle, below 0 outside."""
    return max(1 - np.hypot((x - cx) / (rx * grow), (y - cy) / (ry * grow)) for cx, cy, rx, ry in shape)


def bloom_cuts():
    """The sheet's blossoms: rose, cream and peach, four of each."""
    got = pieces(OUT / f"sheet_{PICK['blossoms']}.png")
    out = []
    for a in got:
        a = a.copy()
        a[..., 3] = np.clip(a[..., 3] * 1.3 - .15, 0, 1)
        hue = a[a[..., 3] > .95][:, :3].mean(0)
        kind = "cream" if hue[1] > .78 else "rose" if hue[2] > hue[1] * .98 else "peach"
        out.append((kind, a))
    return out


def clump(i, cuts, blooms=(), seed=0):
    """Three sheets of leaves, each smaller than the one behind: a deep one that makes the outline, a rich one, and light sprigs in front.
    All leaves fan out from the point the clump grows from; the farther ones lie under the nearer ones."""
    rnd = np.random.default_rng(100 + i * 7 + seed)
    big, shape = i < 3, SHAPES[i]
    w, h = (230, 176) if big else (176, 144)
    t = Table(w, h)
    root = (0, 26 if big else 20)
    lit = [(rnd.uniform(-.36, .36) * w * .62, rnd.uniform(-.34, .12) * h * .55) for _ in range(5 if big else 3)]

    def sheet(grow, gap, longs, tone, share=lambda x, y: 1.0):
        spots = []
        for _ in range(4000):
            x, y = rnd.uniform(-w / 2, w / 2), rnd.uniform(-h / 2, h / 2)
            if inside(shape, x, y, grow) < 0 or rnd.random() > share(x, y) or any((x - u) ** 2 + ((y - v) * 1.15) ** 2 < gap * gap for u, v in spots):
                continue
            spots.append((x, y))
        spots.sort(key=lambda q: -np.hypot(q[0] - root[0], (q[1] - root[1]) * 1.3) + rnd.uniform(-7, 7))
        for x, y in spots:
            dx, dy = x - root[0], (y - root[1]) * 1.15 - 10
            turn = np.degrees(np.arctan2(dx, -dy)) if np.hypot(dx, dy) > 1 else 0
            turn = float(np.clip(turn, -128, 128)) + rnd.normal(0, 17)
            long = rnd.uniform(*longs)
            im = coloured(cuts[rnd.integers(len(cuts))], GREENS[tone(x, y)], long, rnd.uniform(1.35, 1.65))
            if rnd.random() < .5:
                im = im.transpose(Image.FLIP_LEFT_RIGHT)
            a = np.radians(turn)
            t.lay(im, x - np.sin(a) * long * .6, y + np.cos(a) * long * .6, turn)

    def pick(tones, shares):
        return lambda x, y: tones[int(rnd.choice(len(tones), p=shares))]

    def near_light(x, y):
        return 1.0 if min(np.hypot(x - u, (y - v) * 1.4) for u, v in lit) < (17 if big else 15) else .0

    sheet(1.02, 7.6, (20, 27), pick(["deep", "teal", "gold"], [.62, .35, .03]))
    sheet(.86, 8.2, (18, 25), pick(["teal", "green", "leaf"], [.30, .55, .15]))
    sheet(.80, 7.6, (17, 23), pick(["green", "leaf", "fresh", "gold"], [.10, .45, .41, .04]), near_light)
    if i >= 6:
        # The first is thick with blossoms from end to end, so that neighbours run together into one drift; the second has a few
        # big ones and many small ones strewn over its leaves, so that a drift thins out into the green.
        thick = i == 6
        kinds = [("rose", .58), ("peach", .26), ("cream", .16)] if thick else [("rose", .34), ("peach", .33), ("cream", .33)]
        spots = []
        for _ in range(9000):
            x, y = rnd.uniform(-w / 2, w / 2), rnd.uniform(-h / 2, h / 2)
            deep = inside(shape, x, y, 1.04 if thick else 1.10)
            if deep < 0 or len(spots) > (62 if thick else 26):
                continue
            d = (rnd.uniform(9, 13) + 13 * min(deep, .8) * rnd.uniform(.5, 1.1)) if thick else (rnd.uniform(18, 23) if len(spots) < 6 else rnd.uniform(7, 13))
            if any(np.hypot(x - u, y - v) < (d + e) * (.37 if thick else .52) for u, v, e in spots):
                continue
            spots.append((x, y, d))
        for x, y, d in sorted(spots, key=lambda q: q[2]):
            kind = rnd.choice([k for k, _ in kinds], p=[v for _, v in kinds])
            some = [a for k, a in blooms if k == kind] or [a for _, a in blooms]
            a = some[rnd.integers(len(some))]
            n = round(d * FINE)
            im = pic(a).resize((n, round(n * a.shape[0] / a.shape[1] * rnd.uniform(.78, 1))), Image.LANCZOS)
            t.lay(im, x, y, rnd.uniform(0, 360), .5, .5)
    return t.done()


# --- Where every clump sits ---

SCREEN = (740, 402)       # where the tree's foot stands on the screen, 1280 x 720
# Picture, its middle across from the trunk and its height on the screen, size, layer, when it comes. The turn, the turning round and
# the tint follow from the place (placed).
SITS = [
    # behind the branches, deep and blue: the crown's outline and what closes its gaps (none comes before something green lies in front of it)
    (0, -286, 172, 1.02, 0, .24), (2, 288, 168, 1.02, 0, .27), (1, -226, 106, 1.08, 0, .38), (0, 228, 104, 1.08, 0, .35),
    (2, -142, 69, 1.06, 0, .53), (1, 140, 70, 1.06, 0, .56), (0, -50, 56, 1.00, 0, .65), (2, 50, 53, 1.00, 0, .62),
    (4, -326, 218, .92, 0, .47), (3, 326, 216, .92, 0, .44), (1, -200, 214, 1.00, 0, .20), (2, 204, 212, 1.00, 0, .26),
    (0, -112, 132, 1.00, 0, .32), (1, 114, 130, 1.00, 0, .30), (5, -316, 134, .86, 0, .58), (4, 318, 130, .86, 0, .60),
    # the first green: small sprigs on the big branches, never two at the same height
    (5, -214, 160, .58, 1, .02), (3, 226, 186, .60, 1, .04), (4, -286, 206, .62, 1, .06), (5, 150, 118, .58, 1, .08), (3, -136, 100, .60, 1, .10),
    (4, 296, 146, .62, 1, .12),
    # in front of the branches: the crown's body
    (3, -182, 192, .84, 1, .16), (4, 192, 158, .84, 1, .22), (5, -262, 226, .88, 1, .29), (3, 268, 220, .88, 1, .17),
    (4, -124, 122, .90, 1, .34), (5, 128, 104, .90, 1, .37), (3, -308, 160, .90, 1, .40), (5, 310, 178, .88, 1, .42),
    (5, -236, 124, .96, 1, .46), (4, 238, 116, .96, 1, .49), (2, -170, 242, .82, 1, .52), (0, 176, 240, .82, 1, .51),
    (4, -64, 84, .92, 1, .61), (3, 62, 80, .92, 1, .57), (3, -164, 74, .94, 1, .67), (5, 168, 72, .94, 1, .69),
    (1, 0, 50, .84, 1, .72), (4, -250, 252, .82, 1, .70), (3, 262, 250, .82, 1, .73),
    # on top, light: what fills it up, then the blossoms
    (5, -108, 170, .74, 2, .63), (4, 116, 164, .74, 2, .66), (0, -236, 180, .76, 2, .75), (2, 246, 174, .76, 2, .77), (4, -300, 118, .70, 2, .78), (3, 300, 114, .70, 2, .79),
    (7, -176, 212, .86, 2, .81), (7, 208, 200, .88, 2, .82), (6, -232, 128, .84, 2, .84), (6, 128, 86, .86, 2, .86), (7, -150, 84, .88, 2, .88),
    (6, 292, 206, .80, 2, .89), (7, 214, 122, .86, 2, .90), (6, -286, 178, .74, 2, .92), (7, -56, 56, .82, 2, .93), (6, 184, 66, .66, 2, .94),
    (6, -176, 82, .62, 2, .95), (7, 316, 154, .76, 2, .96), (7, -300, 224, .72, 2, .97), (6, 232, 240, .62, 2, .98), (6, -186, 226, .58, 2, .98),
    (7, 30, 44, .70, 2, .975), (7, -108, 168, .60, 2, .975), (6, 40, 58, .50, 2, .98), (7, 118, 160, .58, 2, .98),
]


def placed(sprites):
    """The table above as the game reads it: each clump by its pin, from the foot."""
    out = []
    for n, (i, dx, y, size, layer, at) in enumerate(SITS):
        rnd = np.random.default_rng(900 + n)
        sp = sprites[i]
        flip = bool(rnd.random() < .5)
        turn = float(np.clip(dx / 300 * 34, -36, 36) + rnd.uniform(-7, 7))
        # The pin's place, when the picture's middle is to be at dx, y.
        a, u, v = np.radians(turn), (sp["pinX"] - sp["w"] / 2) * (-1 if flip else 1) * size, (sp["pinY"] - sp["h"] / 2) * size
        px, py = dx + u * np.cos(a) - v * np.sin(a), y - SCREEN[1] + u * np.sin(a) + v * np.cos(a)
        glow = np.exp(-((dx / 230) ** 2 + ((y - 130) / 120) ** 2))
        base = [np.array([.50, .66, .82]), np.array([.80, .87, .92]), np.array([.90, .95, .92])][layer]
        if i >= 6:
            base = np.array([1.0, 1.0, 1.0])
        tint = base * (1 + glow * np.array([.30, .14, -.22])) * (1 + rnd.uniform(-.07, .05)) * (1 + rnd.uniform(-.05, .05) * np.array([1, 0, -1]))
        out.append({"s": i, "x": round(px, 1), "y": round(py, 1), "size": size, "turn": round(turn, 1), "flip": flip, "layer": layer, "at": at,
                    "tint": [round(float(min(c, 1)), 3) for c in tint]})
    return out


def leaves():
    """The eight clumps, trimmed, into src/assets/art; gives back their lines for tree.json."""
    cuts, blooms, out = leaf_cuts(), bloom_cuts(), []
    for i in range(8):
        im = clump(i, cuts, blooms)
        a = shrunk(num(im), (im.width // 2, im.height // 2))
        big = i < 3
        root = np.array([a.shape[1] / 2, a.shape[0] / 2 + 2 * (26 if big else 20)])
        ys, xs = np.where(a[..., 3] > .02)
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        size = save(a[y0:y1, x0:x1], f"ui_tree_leaf_{i + 1}")
        out.append({"key": f"ui_tree_leaf_{i + 1}", "w": size[0] / 2, "h": size[1] / 2, "pinX": round(float(root[0] - x0) / 2, 1), "pinY": round(float(root[1] - y0) / 2, 1)})
        print(out[-1], flush=True)
    return out


def buds():
    for key, name, tall in (("shut", "ui_tree_bud", 92), ("open", "ui_tree_bud_open", 0)):
        a = flat_off(Image.open(OUT / f"bud_{PICK[key]}.png"), 2)
        a[..., 3] = np.clip(a[..., 3] * 1.3 - .15, 0, 1)
        ys, xs = np.where(a[..., 3] > .3)
        a = a[ys.min() - 4:ys.max() + 5, xs.min() - 4:xs.max() + 5]
        k = tall * 2 / a.shape[0] if tall else 300 / a.shape[1]
        print(name, save(shrunk(a, (round(a.shape[1] * k), round(a.shape[0] * k))), name))


DATA = ROOT / "unity" / "Assets" / "Resources" / "Data" / "tree.json"


def bring(only):
    had = json.loads(DATA.read_text()) if DATA.exists() else {}
    if not only or "bare" in only:
        a, foot = bare()
        w, h = save(a, "ui_tree_bare")
        had["tree"] = {"w": w / 2, "h": h / 2, "footX": round(float(foot[0]), 1), "footY": round(float(foot[1]), 1)}
        print(had["tree"])
    if not only or "leaf" in only:
        had["sprites"] = leaves()
    if not only or "bud" in only:
        buds()
    had["clumps"] = placed(had["sprites"])
    lines = [json.dumps(c) for c in had["clumps"]]
    DATA.write_text('{"tree": ' + json.dumps(had["tree"]) + ',\n "sprites": [\n  ' + ",\n  ".join(json.dumps(x) for x in had["sprites"])
                    + '],\n "clumps": [\n  ' + ",\n  ".join(lines) + "]}\n")


# --- What it looks like in the town ---


def art(key):
    return Image.open(ART / f"{key}@2x.webp").convert("RGBA")


def tinted(im, t):
    r, g, b, a = im.split()
    return Image.merge("RGBA", [c.point(lambda v, k=k: int(min(255, v * k))) for c, k in zip((r, g, b), t)] + [a])


def stand(grown, back, data, folk=True):
    """The town at 2560 x 1440 with the tree grown so far, put together as the game does it."""
    fx, fy = SCREEN
    a = num(back)
    yy, xx = np.mgrid[0:1440, 0:2560].astype(np.float32) / 2
    # The glow: warm light laid on by "screen", an oval behind the crown, and a wide low one on the square.
    d = np.hypot((xx - 740) / 500, (yy - 150) / 250)
    g = np.clip(1 - d, 0, 1) ** 1.5 * (.06 + .74 * grown)
    d = np.hypot((xx - 740) / 620, (yy - 440) / 120)
    g = g + np.clip(1 - d, 0, 1) ** 1.5 * .22 * grown
    a = 1 - (1 - a) * (1 - np.clip(g, 0, 1)[..., None] * np.array([1.0, .62, .20], np.float32))
    im = pic(a).convert("RGBA")
    pics = [art(s["key"]) for s in data["sprites"]]

    def layer(n):
        for c in data["clumps"]:
            if c["layer"] != n or c["at"] > grown or grown == 0:
                continue
            sp, p = data["sprites"][c["s"]], pics[c["s"]]
            px, py = sp["pinX"] * 2, sp["pinY"] * 2
            if c["flip"]:
                p, px = p.transpose(Image.FLIP_LEFT_RIGHT), p.width - px
            p = tinted(p, c["tint"])
            z, th = c["size"], np.radians(c["turn"])
            r = int(np.hypot(p.width, p.height) * z) + 4
            co, si = np.cos(th) / z, np.sin(th) / z
            p = p.transform((2 * r, 2 * r), Image.AFFINE, (co, si, px - co * r - si * r, -si, co, py + si * r - co * r), Image.BICUBIC)
            put(im, p, (fx + c["x"]) * 2 - r, (fy + c["y"]) * 2 - r)

    layer(0)
    t = data["tree"]
    put(im, art("ui_tree_bare"), (fx - t["footX"]) * 2, (fy - t["footY"]) * 2)
    layer(1)
    layer(2)
    if grown >= .4:
        bud = art("ui_tree_bud_open" if grown >= 1 else "ui_tree_bud")
        put(im, bud, 1480 - bud.width / 2, 430 - bud.height / 2)
    if folk:
        stall = art("ui_town_mender")
        stall = stall.crop((0, 0, stall.width // 2 - 4, stall.height))
        stall = stall.resize((480, round(480 * stall.height / stall.width)), Image.LANCZOS)
        put(im, stall, 2000, 880 - stall.height)
        for colour, x in (((52, 130, 214), 250), ((226, 84, 34), 395), ((150, 150, 146), 540)):
            d = ImageDraw.Draw(im)
            for grow, c in ((7, (246, 234, 211)), (0, colour)):      # stand-ins: a round head on a small body, 130 px high
                d.rounded_rectangle((x * 2 - 52 - grow, 760 - grow, x * 2 + 52 + grow, 892 + grow), 26, c)
                d.ellipse((x * 2 - 84 - grow, 632 - grow, x * 2 + 84 + grow, 792 + grow), c)
            card = Image.new("RGBA", (250, 190), (0, 0, 0, 0))
            ImageDraw.Draw(card).rounded_rectangle((0, 0, 249, 189), 14, (240, 226, 196, 255))
            put(im, card, x * 2 - 125, 920)
    return im.convert("RGB")


def put(im, p, x, y):
    whole = Image.new("RGBA", im.size, (0, 0, 0, 0))
    whole.paste(p, (round(x), round(y)))
    im.alpha_composite(whole)


STAGES = (0, .15, .45, .75, 1)


def mock(jobs):
    to = Path(jobs[0]) if jobs else OUT
    data = json.loads(DATA.read_text())
    if (to / "village.png").exists():
        back = Image.open(to / "village.png").convert("RGB").resize((2560, 1440), Image.LANCZOS)
    else:
        back = Image.open(ART / "bg_road_city@2x.webp").convert("RGB").resize((2560, 1440)).point(lambda v: int(v * .55))
    sheet = Image.new("RGB", (1920, 900))
    for i, grown in enumerate(STAGES):
        big = stand(grown, back, data)
        if i in (2, 4):
            big.crop((680, 0, 2280, 860)).save(to / f"tree_{i}_crown.jpg", quality=93)
        im = big.resize((1280, 720), Image.LANCZOS)
        im.save(to / f"tree_{i}.jpg", quality=93)
        sheet.paste(im.resize((640, 360), Image.LANCZOS) if i < 3 else im.resize((960, 540), Image.LANCZOS), ((i * 640, 0) if i < 3 else ((i - 3) * 960, 360)))
    sheet.save(to / "tree_sheet.jpg", quality=92)


def main():
    what, jobs = sys.argv[1], sys.argv[2:]
    OUT.mkdir(parents=True, exist_ok=True)
    if what in ("bring", "mock"):
        return {"bring": bring, "mock": mock}[what](jobs)
    from qwen_batch import Comfy
    c = Comfy("http://127.0.0.1:8188")
    for job in jobs:
        t = time.time()
        key, _, seed = job.rpartition(":")
        seed = int(seed)
        if what == "bare":
            name, data = f"bare_{key}_{seed}", c.generate(TREE.format(words=BARES[key]), [], WIDE, seed, 30)
        elif what == "leaf":
            a, b = CLUMPS[key]
            name, data = f"leaf_{key}_{seed}", c.generate(CLUMP.format(what=a, more=b), [], (1216, 832), seed, 30)
        elif what == "sheet":
            name, data = f"sheet_{key}_{seed}", c.generate(SHEET.format(what=SHEETS[key]), [], (1408, 1056), seed, 30)
        elif what == "bud":
            name, data = f"bud_{key}_{seed}", c.generate(BUD.format(what=BUDS[key]), [], (1024, 1024), seed, 30)
        (OUT / f"{name}.png").write_bytes(data)
        print(name, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
