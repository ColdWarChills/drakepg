#!/usr/bin/env python3
"""The row's blocks: small inlaid tiles (since 2026-12-25, evening, his "still very mobiley, maybe slightly too childish"; before that the same
blocks had rays, bright fields and round corners). A thin ink frame with cut corners, in it a thin edge in the mask's darker colour with a lit line
along its top, then a calm flat field of two tones with one hard slanting edge, and on it the mask's inked face with a hard shadow: the face is the
brightest thing on its tile. Drawn here line by line, nothing generated. The ten heroes' faces are the heads of their sheets (climb_flat.py makes those
first; the hyena's is climb_hyena.py's, the hare's climb_hare.py's, the one awake, the mosquito's climb_mosquito.py's, his needle hanging, the llama's
climb_llama.py's, his neck and ears shorter), the other four are taken from climb_mask_*. Two fields are light ones. The mosquito's: in a dark one his violet
head would drown, and the hyena's is purple already. The llama's is white over blue, like all he knits: nobody takes him for the ranger or for frost.

Two or three of a mask side by side are one long block: one frame, and one field with one slant across the whole. Every picture is cut out
of that long block, so there is no seam: ui_block_<mask> alone, _l2 and _r2 the two halves of two, _l, _m and _r the three of three. Two have a fine
bronze line inside their edge and a clasp where they meet; three have a bronze rim, clasps, a plate in each corner and a third, lighter tone.
_bare is the same without a face (for two masks worn as one: Game/Fx/FusedFace.cs), _round the one that joins with nobody, in a thin ring of
bronze and gold. unity/.../Fx/MaskClimbHud.cs (PaperPiece.Lit) lays them down and draws the state (pointed at, pressed) over them,
Ui/RoadRound.cs the round one.

  python scripts/climb_paperblocks.py [mask ...]       src/assets/art/ui_block_*@2x.webp (then run unity_art.py)
  python scripts/climb_paperblocks.py sheet out.jpg    all of them on one picture: alone, two, three and round
  python scripts/climb_paperblocks.py to <folder> ...  the same into another folder, to look at first
"""
import json
import math
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

ART = HERE.parent / "src" / "assets" / "art"
BOOK = HERE.parent / "unity" / "Assets" / "Resources" / "Data" / "heroes.json"
# A block is 99 x 130 px of the game's 1280 x 720, PITCH from the next one. The picture shows a little more on every side (the
# game draws its middle .91 x .95), so an open side runs on under the gap.
W, H, PITCH, PW, PH, OVER = 99.0, 130.0, 105.83, 448, 576, 2
ROUND, RW = 118.0, 512
INK = "1a1322"
# Each mask's three tones: the edge, the field, its light (the lit line, the third tone of three). Darker than the faces, so those stand out.
FILL = {
    "ranger": ("16345f", "2b63ab", "79aee2"),
    "fire": ("6b1a1a", "b03525", "ee9340"),
    "necro": ("35205f", "61409f", "a98fd6"),
    "thorn": ("1a4527", "3c7a3a", "9fc25f"),
    "storm": ("6b4310", "ab8420", "ecc764"),
    "frost": ("1f4f70", "529bc2", "cdeaf4"),
    "stone": ("3a3a46", "6c6b78", "bcb8b0"),
    "shell": ("124639", "2c7a69", "86c9b4"),
    "ram": ("472a1b", "8a5e2f", "dcba7c"),
    "fang": ("22364f", "476c90", "a9c4dc"),
    "hyena": ("3e1a52", "753790", "d8a0ea"),
    "hare": ("0e3b3c", "15706c", "7fe3cb"),
    "mosquito": ("6d3f8c", "cfa8ee", "f6e9ff"),
    "llama": ("1f3bd0", "e6eafa", "ffffff"),
}
BRONZE = ("7a5024", "b27f3e", "e6b552")     # in the shade, as it is, lit
CUT = 6.4       # px cut off each corner; the game's own mesh cuts 5.7 (PaperPiece.Lit)
# Which piece of how many joined ones a picture shows.
ENDS = {"": (0, 1), "_l2": (0, 2), "_r2": (1, 2), "_l": (0, 3), "_m": (1, 3), "_r": (2, 3)}
BARE = ("", "_l", "_m", "_r")
ALONE = ("hyena", "hare", "mosquito", "llama")      # no masks of the older climb: they are never worn as one with another


def rgb(c):
    return np.array([int(c[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255


# Horns, a hood and a mane touch the frame: these a little smaller.
LESS = {"ram": .92, "ranger": .92, "hyena": .95}
# The box a face is fitted into, px of the block, and how far under the middle it stands: on a tile and in the round one. The hare's ears take all of the
# tile's height, the mosquito's needle all of its width; in the round one they stay inside the ring, over which the game draws another one while it is pointed at.
BOX, HIGH = ((86, 88, .5), (80, 76, .5)), {"hare": ((86, 108, .5), (80, 82, 0)), "mosquito": ((88, 104, .5), (84, 84, 1)), "llama": ((82, 108, .5), (79, 82, 0))}


@lru_cache(None)
def face(name, ring=False):
    """The mask's head, inked, with a dark line all round it. `ring`: for the round one."""
    from climb_ink import rim
    heroes = json.loads(BOOK.read_text(encoding="utf-8"))
    if name == "hare" and ring:
        from climb_hare import whole as piece
        im = piece("menus")      # his ears shorter and wider apart
    elif name == "mosquito":
        from climb_mosquito import whole as piece
        im = piece("tile")[0]
    elif name == "llama":
        from climb_llama import whole as piece
        im = piece("menus")[0]
    elif name in heroes:
        x, y, w, h = heroes[name]["laugh" if name == "hare" else "head"]["rect"]
        im = Image.open(ART / f"hero_{name}@2x.webp").convert("RGBA").crop((x, y, x + w, y + h))
    else:
        im = stripped(Image.open(ART / f"climb_mask_{name}@2x.webp").convert("RGBA"))
        from climb_flat import inky
        k = im.height / 380
        im = inky(im, 6 * k, 5.5 * k, 19 * k, lit=8 * k)
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())
    im = rim(im, 2.9 * max(im.height / {"mosquito": 104, "llama": 104}.get(name, 88), im.width / 86))
    if name == "hyena":
        from climb_kit import whole
        im = whole(im)
    return im


def stripped(im):
    """A mask without the pale rim it is cut with: all of that colour that can be reached from outside."""
    from climb_foes import flooded, frame, grown
    q = np.pad(np.asarray(im).astype(np.float32), ((2, 2), (2, 2), (0, 0)))
    on = q[..., 3] > 128
    ring = on & grown(~on, 5) & ~grown(~on, 2)
    pale = np.median(q[ring][:, :3], 0)
    free = ~on | (np.abs(q[..., :3] - pale).max(-1) < 14)
    out = flooded(free, frame(free.shape))
    body = ~grown(out, 1.5)
    out = np.dstack([q[..., :3], np.where(body, 255, 0)]).astype(np.uint8)
    return Image.fromarray(out, "RGBA").resize((im.width * 2, im.height * 2), Image.BICUBIC)


def cover(d, soft):
    return np.clip(d / soft + .5, 0, 1)[..., None]


def stand(c, im, at, wide, high, ux, uy):
    """The face with its hard shadow, its middle at `at` px of the block."""
    k = min(high / im.height, wide / im.width)
    im = im.convert("RGBa").resize((round(im.width * k * ux), round(im.height * k * uy)), Image.LANCZOS).convert("RGBA")
    full = Image.new("RGBA", (c.shape[1], c.shape[0]), (20, 12, 30, 0))
    x, y = round(at[0] * ux - im.width / 2), round(at[1] * uy - im.height / 2)
    full.paste(im, (x, y))
    f = np.asarray(full, np.float32) / 255
    a = f[..., 3]
    dx, dy = round(-2.0 * ux), round(3.4 * uy)
    sh = np.zeros_like(a)
    sh[dy:, :dx] = a[:-dy, -dx:]
    return sh[..., None] * .45, f[..., :3], a[..., None]


def block(name, end="", bare=False):
    """One picture out of the long block of `n`: everything is reckoned in the whole one's px."""
    i, n = ENDS[end]
    lo, mid, hi = (rgb(c) for c in FILL[name])
    dark = rgb(INK)
    w, h = PW * OVER, PH * OVER
    ux, uy = w * .91 / W, h * .95 / H
    left, top = (w - W * ux) / 2 / ux, (h - H * uy) / 2 / uy
    px, py = np.meshgrid((np.arange(w) + .5) / ux - left, (np.arange(h) + .5) / uy - top)
    px, py = px.astype(np.float32), py.astype(np.float32)
    x, y = px + i * PITCH, py
    whole = W + (n - 1) * PITCH
    soft = 1 / ux
    # How far inside the tile: its corners are cut, as the game cuts them, and every line follows that edge.
    ex, ey = whole / 2 - np.abs(x - whole / 2), H / 2 - np.abs(y - H / 2)
    d = np.minimum(np.minimum(ex, ey), (ex + ey - CUT) / math.sqrt(2)) - .35

    def lay(c, m, col):
        return c * (1 - m) + col * m

    def band(a, b):
        return cover(d - a, soft) * (1 - cover(d - b, soft))
    up = np.clip((H * .5 - y) / soft + .5, 0, 1)[..., None] * (ey <= ex + CUT)[..., None]
    c = np.broadcast_to(dark, (h, w, 3)).copy()
    alpha = cover(d, soft)
    # The edge in the mask's darker colour, a thin light along its top (it lifts the dark ones off the dark ground); three have it in bronze.
    at = 2.0
    if n == 3:
        c = lay(c, band(at, at + 3.2), rgb(BRONZE[1]))
        c = lay(c, band(at, at + 1.4) * up, rgb(BRONZE[2]))
        c = lay(c, band(at + 1.8, at + 3.2) * (1 - up), rgb(BRONZE[0]))
        at += 4.1
        c = lay(c, band(at, at + 1.8), lo + (mid - lo) * .5)
        at += 1.8
    else:
        c = lay(c, band(at, at + 3.0), lo + (mid - lo) * .35)
        c = lay(c, band(at, at + 1.4) * up, hi)
        at += 3.0
        if n == 2:
            c = lay(c, band(at + .8, at + 2.2), rgb(BRONZE[1]))
            at += 2.2
    at += 1.0
    # The field, sunk into the frame: its edge towards the lamp lies in shade.
    m = cover(d - at, soft)
    f = np.broadcast_to(lo + (mid - lo) * .55, (h, w, 3)).copy()
    slant = (-(x - whole / 2) * .55 - (y - H / 2)) / 1.14     # px from the slanting edge through the middle, up and left of it
    f = lay(f, cover(slant + 6, soft), mid)
    if n == 3:
        f = lay(f, cover(slant - 62, soft), mid + (hi - mid) * .22)
    f = f * (1 - .34 * np.maximum(cover(at + 2.0 - ey, soft) * (y < H / 2)[..., None], cover(at + 1.5 - ex, soft) * (x > whole / 2)[..., None]))
    c = lay(c, m, f)
    if n == 3:
        # A bronze plate in each corner, with its own ink line.
        for sx in (0, whole):
            for sy in (0, H):
                q = np.abs(x - sx) + np.abs(y - sy)
                c = lay(c, cover(25 - q, soft * 1.4) * cover(d - 4.2, soft), dark)
                c = lay(c, cover(23.4 - q, soft * 1.4) * cover(d - 2.0, soft) * cover(q - 6.4, soft), rgb(BRONZE[1]))
                c = lay(c, cover(23.4 - q, soft * 1.4) * cover(q - 21.6, soft * 1.4) * cover(d - 2.0, soft), rgb(BRONZE[2 if sy == 0 else 0]))
    if n > 1:
        # A clasp above and below where two of them meet: it holds them together.
        for j in range(n - 1):
            sx = W + (PITCH - W) / 2 + j * PITCH
            for sy in (0, H):
                out = np.abs(y - sy)
                wide = 6.4 if n == 2 else 7.6
                q = np.maximum(np.abs(x - sx) + out * .28 - 1, out - 9.6 + wide)
                c = lay(c, cover(wide + 1.4 - q, soft) * cover(d - 1.0, soft), dark)
                c = lay(c, cover(wide - q, soft) * cover(d - 2.0, soft), rgb(BRONZE[1]))
                c = lay(c, cover(wide - q, soft) * band(2.0, 3.4), rgb(BRONZE[2 if sy == 0 else 0]))
    if not bare:
        k, (wide, high, down) = LESS.get(name, 1), HIGH.get(name, BOX)[0]
        sh, f, a = stand(c, face(name), (left + W / 2, top + H / 2 + down), wide * k, high * k, ux, uy)
        c = c * (1 - sh * (1 - rgb("140c1e")))
        c = c * (1 - a) + f * a
    out = Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(alpha, 0, 1)]) * 255 + .5).astype(np.uint8), "RGBA")
    return out.convert("RGBa").resize((PW, PH), Image.LANCZOS).convert("RGBA")


def disc(name):
    """The one that joins with nobody: a thin ring, bronze outside and gold inside, the hero's darker edge, his field and his face."""
    lo, mid, hi = (rgb(c) for c in FILL[name])
    dark = rgb(INK)
    w = RW * OVER
    u = w / ROUND
    x, y = np.meshgrid((np.arange(w) + .5) / u, (np.arange(w) + .5) / u)
    x, y = x.astype(np.float32), y.astype(np.float32)
    mid_ = ROUND / 2
    r = np.hypot(x - mid_, y - mid_)
    c = np.broadcast_to(dark, (w, w, 3)).copy()
    lit = np.clip(((x - mid_) * .5 - (y - mid_)) * u / 1.12 + .5, 0, 1)[..., None]     # the half towards the lamp
    for in_, col in ((2.0, rgb(BRONZE[0]) * (1 - lit) + rgb(BRONZE[1]) * lit), (3.8, rgb(BRONZE[1]) * (1 - lit) + rgb(BRONZE[2]) * lit),
                     (6.4, dark), (7.5, lo + (mid - lo) * .35), (9.6, dark)):
        m = cover(mid_ - in_ - r, 1 / u)
        c = c * (1 - m) + col * m
    inner = mid_ - 10.6
    m = cover(inner - r, 1 / u)
    f = np.broadcast_to(lo + (mid - lo) * .55, (w, w, 3)).copy()
    k = cover((-(x - mid_) * .55 - (y - mid_)) / 1.14 + 4, 1 / u)
    f = f * (1 - k) + mid * k
    deep = cover(np.hypot(x - mid_ + 1.2, y - mid_ - 1.9) - inner, 1 / u)
    f = f * (1 - .34 * deep)
    c = c * (1 - m) + f * m
    wide, high, down = HIGH.get(name, BOX)[1]
    sh, f, a = stand(c, face(name, True), (mid_, mid_ + down), wide, high, u, u)
    c = c * (1 - sh * (1 - rgb("140c1e")) * cover(mid_ - r, 1 / u))
    c = c * (1 - a) + f * a
    alpha = np.maximum(cover(mid_ - .4 - r, 1 / u), a)
    out = Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(alpha, 0, 1)]) * 255 + .5).astype(np.uint8), "RGBA")
    return out.convert("RGBa").resize((RW, RW), Image.LANCZOS).convert("RGBA")


def make(name, to=ART):
    keys = []
    for end in ENDS:
        for bare in ("", "_bare") if end in BARE and name not in ALONE else ("",):
            keys.append(f"ui_block_{name}{bare}{end}")
            block(name, end, bare != "").save(to / f"{keys[-1]}@2x.webp", lossless=True, quality=80, method=6)
    keys.append(f"ui_block_{name}_round")
    disc(name).save(to / f"{keys[-1]}@2x.webp", lossless=True, quality=80, method=6)
    return keys


def sheet(names, out, folder=ART):
    """Every block alone, as two, as three and round, at the size of a 1920 wide screen, on the road's dark earth."""
    k = 1.5
    bw, bh, gap = round(W * k), round(H * k), round((PITCH - W) * k)
    cell = bw * 7 + gap * 14
    im = Image.new("RGB", (cell * 2, (bh + 30) * -(-len(names) // 2)), (27, 21, 32))
    for i, n in enumerate(names):
        x, y = i % 2 * cell + 10, i // 2 * (bh + 30) + 15

        def put(end, at, l, r):
            p = Image.open(folder / f"ui_block_{n}{end}@2x.webp").convert("RGBA")
            b = 3.5 / W * .91
            x0, x1 = (.045 if l else .045 - b), (.955 if r else .955 + b)
            p = p.crop((round(x0 * PW), round(.025 * PH), round(x1 * PW), round(.975 * PH)))
            p = p.resize((bw + (0 if l else gap // 2) + (0 if r else gap - gap // 2), bh), Image.LANCZOS)
            im.paste(p, (at - (0 if l else gap // 2), y), p)
        put("", x, True, True)
        x += bw + gap * 2
        put("_l2", x, True, False)
        put("_r2", x + bw + gap, False, True)
        x += 2 * (bw + gap) + gap
        put("_l", x, True, False)
        put("_m", x + bw + gap, False, False)
        put("_r", x + 2 * (bw + gap), False, True)
        x += 3 * (bw + gap) + gap
        p = Image.open(folder / f"ui_block_{n}_round@2x.webp").convert("RGBA").resize((round(ROUND * k * .95),) * 2, Image.LANCZOS)
        im.paste(p, (x, y + (bh - p.height) // 2), p)
    im.save(out, quality=92)


def main():
    from concurrent.futures import ProcessPoolExecutor
    args = sys.argv[1:]
    out = None
    if args[:1] == ["sheet"]:
        out, args = args[1], args[2:]
    to = ART
    if args[:1] == ["to"]:
        to, args = Path(args[1]), args[2:]
    names = args or list(FILL)
    with ProcessPoolExecutor(6) as pool:
        keys = [k for made in pool.map(make, names, [to] * len(names)) for k in made]
    if out:
        sheet(names, out, to)
    print(len(keys), "pictures")


if __name__ == "__main__":
    main()
