#!/usr/bin/env python3
"""The row's blocks as small paper light boxes (2026-12-22): three cut sheets in the mask's own inks, each with its mask's own
cut (feathers, flames, lace, thorns, a tear, crystals, bricks, scallops, waves, teeth), light coming up from under them, and
the cut-paper mask (scripts/climb_papercut.py) standing in the opening. Drawn here line by line, nothing generated.

Each block has four pictures, so two or three of a mask side by side are one long box: ui_block_<mask> closed on both sides,
_l open to the right, _m open on both, _r open to the left. unity/.../Fx/MaskClimbHud.cs (PaperPiece.Lit) lays them down and
draws the state (pointed at, best size, a charge) over them.

  python scripts/climb_paperblocks.py [mask ...]       art/raw/ui_block_*.png, then prepare_art.py and unity_art.py
  python scripts/climb_paperblocks.py sheet out.jpg    all of them on one picture, closed and as a triple
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
RAW = ROOT / "art" / "raw"
# A block is 87 x 114 px of the game's 1280 x 720, 93 from the next one. The picture shows a little more on every side (the
# game draws its middle .91 x .95), so an open side runs on under the gap.
W, H, PITCH, PW, PH, OVER = 87.0, 114.0, 93.0, 448, 576, 2
# The five inks of each mask (MaskClimbCuts.cs Reams), outermost first, and its cut.
MASKS = {
    "ranger": ((0x0d2c4a, 0x1a74ac, 0x3cc0f0, 0x9fe8ff, 0xf4fdff), "feather"),
    "fire": ((0x5a0c1a, 0xc4251d, 0xf5631b, 0xffb12e, 0xfff0b0), "flame"),
    "necro": ((0x23103f, 0x5327a4, 0x8a58ee, 0xc6a8ff, 0xf8f1ff), "lace"),
    "thorn": ((0x112c14, 0x2a7430, 0x5ab846, 0xaae772, 0xf0ffd0), "thorn"),
    "storm": ((0x4a2606, 0xb8640a, 0xf5a81a, 0xffdc50, 0xfffbdc), "tear"),
    "frost": ((0x173264, 0x3a80c6, 0x7fc6f2, 0xcdeeff, 0xffffff), "crystal"),
    "stone": ((0x30231b, 0x776250, 0xad9476, 0xe0cba2, 0xfff6e0), "brick"),
    "shell": ((0x0a2e26, 0x18705e, 0x38b896, 0x98ecd0, 0xf0fff9), "scallop"),
    # Ivory like his horns inside a red frame: beside the fox's orange he was taken for him (2026-12-24, both walk one road now).
    "ram": ((0x3a0b14, 0xa8202e, 0xe6cfa4, 0xf7e9cb, 0xffffff), "wave"),
    "fang": ((0x121f34, 0x365f8c, 0x7eaadc, 0xcfe4fa, 0xffffff), "tooth"),
}
# How wide the mask stands in its box, and how far its middle is under the box's.
STAND = {"ranger": (74, 0), "fire": (66, 0), "necro": (68, -1), "thorn": (64, 0), "storm": (72, 0), "frost": (58, 0), "stone": (58, 1), "shell": (68, 0), "ram": (76, 3), "fang": (62, 0)}
INSET = (4.6, 10.6, 17.0)
# Each cut: how long one of its teeth is, and how far it reaches in at the top, at the sides and at the foot.
CUTS = {"flame": (15.5, 3, 5, 15), "feather": (13.3, 4, 8, 7), "lace": (15.5, 6.5, 5.5, 6.5), "thorn": (18.6, 8, 8, 11), "tear": (18.6, 7, 7, 10),
        "crystal": (15.5, 11, 7, 14), "brick": (18.6, 5, 5, 8), "scallop": (18.6, 6, 5, 8), "wave": (18.6, 6, 6, 10), "tooth": (15.5, 12, 3, 13)}


def rgb(h):
    return np.array([h >> 16 & 255, h >> 8 & 255, h & 255], np.float32) / 255


def rnd(i, row):
    x = np.sin(np.asarray(i, np.float64) * 127.1 + row * 311.7) * 43758.5453
    return (x - np.floor(x)).astype(np.float32)


def cut(kind, s, k):
    """How far the sheet's edge reaches into the opening at `s` teeth along it, 0-1."""
    i, t = np.floor(s), s - np.floor(s)
    up = np.abs(2 * t - 1)
    if kind == "flame":
        lean = np.clip(t + .16 * np.sin(np.pi * t), 0, 1)
        return (1 - np.abs(2 * lean - 1)) ** 1.35 * np.where((i + k) % 2 < 1, 1, .58)
    if kind == "feather":
        return np.where(t < .80, (t / .80) ** .62, np.maximum(0, (1 - t) / .20))
    if kind == "lace":
        return np.sqrt(np.maximum(0, 1 - up ** 2))
    if kind == "thorn":
        return np.maximum(0, 1 - up * 2.3) ** 1.1 * np.where((i + k) % 2 < 1, 1, .6) + .10 * np.sin(np.pi * t)
    if kind == "tear":
        return np.where(t < .36, t / .36, 1 - (t - .36) / .64) * (.5 + .5 * rnd(i, k))
    if kind == "crystal":
        return (1 - up) * (.40 + .60 * rnd(i, k + 4))
    if kind == "brick":
        return np.clip(np.minimum(t, 1 - t) * 16, 0, 1) * (.25 + .75 * rnd(i, k + 9))
    if kind == "scallop":
        return np.maximum(0, np.sin(np.pi * t)) ** .60
    if kind == "wave":
        return np.maximum(0, np.sin(np.pi * t ** 1.8))
    return np.maximum(0, 1 - up) ** .95


def walk(x, y, inset, left, right):
    """The way along a rounded box's edge nearest to every spot, in px, and its whole length. An open side: the way starts and
    ends in the middle of the gap, so the next block's goes on where it stops."""
    r = max(3.0, 13 - inset * .3)
    x0, x1, y0, y1 = inset, W - inset, inset, H - inset
    gap = (PITCH - W) / 2
    arc = np.pi / 2 * r
    if not left and not right:
        # Top and foot alone; the foot runs the other way, as it does round a closed end.
        top = y < H / 2
        return np.where(top, x + gap, PITCH - (x + gap)), PITCH
    xa, xb = (x0 if left else -gap), (x1 if right else W + gap)
    # Mirrored, a box open to the left is one open to the right.
    if not left:
        x, xa, xb = W - x, W - xb, W - xa
    closed = left and right
    cx = np.clip(x, xa + r, xb - r if closed else 1e6)
    cy = np.clip(y, y0 + r, y1 - r)
    dx, dy = x - cx, y - cy
    # From inside: the side whose line is nearest.
    inside = (dx == 0) & (dy == 0)
    dl, dr, dt, db = x - xa, (xb - x) if closed else np.full_like(x, 1e6), y - y0, y1 - y
    m = np.minimum(np.minimum(dl, dr), np.minimum(dt, db))
    wide, high = (xb - xa - 2 * r if closed else xb - xa - r), y1 - y0 - 2 * r
    ang = np.arctan2(dy, dx)
    # Clockwise from the top left corner's end: top, right side, foot, left side.
    if closed:
        a, b, c, d = 0, wide + arc, wide + 2 * arc + high, 2 * wide + 3 * arc + high
        total = 2 * wide + 2 * high + 4 * arc
        s = np.where(m == dt, a + x - xa - r, np.where(m == dr, b + y - y0 - r, np.where(m == db, c + (xb - r) - x, d + (y1 - r) - y)))
        corner = np.where(dx > 0, np.where(dy < 0, wide + (ang + np.pi / 2) * r, wide + arc + high + ang * r),
                          np.where(dy > 0, 2 * wide + 2 * arc + high + (ang - np.pi / 2) * r, total - arc + (ang + np.pi) * r))
        flat_x = (dx != 0) & (dy == 0)
        flat_y = (dy != 0) & (dx == 0)
        s = np.where(inside, s, np.where(flat_x, np.where(dx > 0, b + y - y0 - r, d + (y1 - r) - y), np.where(flat_y, np.where(dy < 0, a + x - xa - r, c + (xb - r) - x), corner)))
        return np.mod(s, total), total
    # Open to the right: from the gap along the top to the left, down, and back along the foot.
    total = 2 * wide + 2 * arc + high
    s = np.where(m == dt, xb - x, np.where(m == db, total - (xb - x), wide + arc + y - y0 - r))
    corner = np.where(dy < 0, wide + (-np.pi / 2 - ang) * r, wide + arc + high + (np.pi - ang) * r)
    flat_x = (dx != 0) & (dy == 0)
    flat_y = (dy != 0) & (dx == 0)
    s = np.where(inside, s, np.where(flat_x, wide + arc + y - y0 - r, np.where(flat_y, np.where(dy < 0, xb - x, total - (xb - x)), corner)))
    return s, total


def depth(x, y, left, right):
    """How far inside the box a spot is; an open side is no edge."""
    r = 13
    dx = np.maximum(np.where(left, r - x, -1e6), np.where(right, x - (W - r), -1e6))
    dy = np.maximum(r - y, y - (H - r))
    out = np.sqrt(np.maximum(dx, 0) ** 2 + np.maximum(dy, 0) ** 2)
    return r - np.where((dx > 0) & (dy > 0), out, np.maximum(dx, dy))


def soft(mask, px):
    """A cut shape blurred, as its shade is."""
    im = Image.fromarray((np.clip(mask, 0, 1) * 255 + .5).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(px))
    return np.asarray(im, np.float32) / 255


def block(name, left, right, bare=False):
    inks, kind = MASKS[name]
    inks = [rgb(c) for c in inks]
    w, h = PW * OVER, PH * OVER
    px, py = np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h)
    x, y = ((px - .5) / .91 + .5) * W, ((py - .5) / .95 + .5) * H
    unit = w * .91 / W                                 # picture px to a px of the game
    x, y = x.astype(np.float32), y.astype(np.float32)
    joined = not (left and right)
    deep = depth(x, y, left, right)
    long, top, side, foot = CUTS[kind]
    # How much a spot belongs to the sides, and to the foot rather than the top.
    dx = np.minimum(np.where(left, x, 1e6), np.where(right, W - x, 1e6))
    sides = np.clip((np.minimum(y, H - y) - dx) / 14 + .5, 0, 1)
    tall = np.where(y > H / 2, foot, top) * (1 - sides) + side * sides
    holes = []
    for k, inset in enumerate(INSET):
        s, total = walk(x, y, inset, left, right)
        n = max(3, round(total / long))
        at = s / total * n
        if k % 2 and not joined:
            at = np.mod(at + .5, n)                    # every other sheet's teeth stand between the ones above it
        f = deep - inset - cut(kind, at, k) * tall * (.62 + .19 * k)
        gy, gx = np.gradient(f)
        d = f / np.maximum(np.hypot(gx, gy) * unit, .8) # px of the game into the hole
        if kind == "lace":
            t = (at - np.floor(at) - .5) * total / n
            d = np.maximum(d, 1.9 - np.sqrt(t * t + (deep - inset - tall * .38) ** 2))
        holes.append(d)
    # The light under everything: nearly white in the middle, the mask's own toward the edge. Joined blocks share one.
    cx = np.where(x < W / 2, (W / 2 - x) * left, (x - W / 2) * right) / (W * .54)
    far = np.sqrt(cx ** 2 + (np.abs(y - H * .50) / (H * .50)) ** 2)[..., None]
    col = inks[4] + (inks[3] - inks[4]) * np.clip(far * 1.9 - .15, 0, 1)
    col = col + (inks[2] - col) * np.clip(far * 1.7 - .95, 0, 1)
    for k in (2, 1, 0):
        d = holes[k]
        lies = np.clip(.5 - d * unit, 0, 1)             # 1: here is card
        # What lies under it is in its shade: close and dark, wide and faint, in the sheet's own deep colour.
        shade = np.maximum(soft(lies, 1.5 * unit) * .78, soft(np.roll(lies, round(2.5 * unit), 0), 4.2 * unit) * .62)
        dark = inks[max(0, k - 1)] * (.62 if k else .30)
        col = col + (dark - col) * np.clip(shade * 1.15, 0, .85)[..., None]
        ink = inks[k] * (.80 if k == 0 else 1)
        # The light comes over its edge a little way, and catches the cut itself.
        e = np.maximum(0, -d)[..., None]
        sheet = ink + (inks[k + 1] - ink) * .42 * np.exp(-e / 3.6)
        sheet = sheet + (inks[min(4, k + 2)] - sheet) * .85 * np.clip((.62 - e) * unit * .5, 0, 1)
        col = col + (sheet - col) * lies[..., None]
    if bare:
        return Image.fromarray((np.clip(col, 0, 1) * 255 + .5).astype(np.uint8), "RGB").resize((PW, PH), Image.LANCZOS)
    # The mask standing in it, with its shade on the light behind.
    face = Image.open(RAW / f"climb_mask_{name}.png").convert("RGBA")
    face = face.crop(face.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())
    wide, down = STAND[name]
    tallest = 84 * h * .95 / H
    fw = wide * unit
    fh = fw * face.height / face.width * ((h * .95 / H) / unit)
    if fh > tallest:
        fw, fh = fw * tallest / fh, tallest
    face = face.resize((round(fw), round(fh)), Image.LANCZOS)
    full = Image.new("RGBA", (w, h))
    full.paste(face, ((w - face.width) // 2, round(h / 2 + down * h * .95 / H - face.height / 2)))
    f = np.asarray(full, np.float32) / 255
    a = f[..., 3]
    dark = inks[0] * .45
    for blur, drop, much in ((7, 6, .50), (2.0, 2.4, .70)):
        shade = soft(np.roll(a, round(drop * unit), 0), blur * unit) * much
        col = col + (dark - col) * shade[..., None]
    col = col * (1 - a[..., None]) + f[..., :3] * a[..., None]
    out = Image.fromarray((np.clip(col, 0, 1) * 255 + .5).astype(np.uint8), "RGB")
    return out.resize((PW, PH), Image.LANCZOS)


ENDS = {"": (True, True), "_l": (True, False), "_m": (False, False), "_r": (False, True)}


def make(job):
    # The box alone too, for two masks worn as one: the game puts their joined face into it (Game/Fx/FusedFace.cs).
    name, end = job
    for bare in ("", "_bare"):
        block(name, *ENDS[end], bare != "").save(RAW / f"ui_block_{name}{bare}{end}.png")
    return [f"ui_block_{name}{end}", f"ui_block_{name}_bare{end}"]


def sheet(names, out):
    """Every block closed, then as a triple, at the size of a 2560 wide screen, on the row's dark."""
    k = 2
    bw, bh, gap = round(W * k), round(H * k), round((PITCH - W) * k)
    cols = 5
    rows = -(-len(names) // cols)
    cell = bw * 4 + gap * 6
    im = Image.new("RGB", (cell * cols, (bh + 40) * rows), (12, 14, 20))
    for i, n in enumerate(names):
        x, y = i % cols * cell + 10, i // cols * (bh + 40) + 20
        def put(end, at, l, r):
            p = Image.open(RAW / f"ui_block_{n}{end}.png")
            b = 3 / W * .91
            x0, x1 = (.045 if l else .045 - b), (.955 if r else .955 + b)
            p = p.crop((round(x0 * PW), round(.025 * PH), round(x1 * PW), round(.975 * PH)))
            p = p.resize((bw + (0 if l else gap // 2) + (0 if r else gap // 2), bh), Image.LANCZOS)
            im.paste(p, (at - (0 if l else gap // 2), y))
        put("", x, True, True)
        x += bw + gap * 3
        put("_l", x, True, False)
        put("_m", x + bw + gap, False, False)
        put("_r", x + 2 * (bw + gap), False, True)
    im.save(out, quality=92)


def main():
    from concurrent.futures import ProcessPoolExecutor
    args = sys.argv[1:]
    out = None
    if args[:1] == ["sheet"]:
        out, args = args[1], args[2:]
    names = args or [n for n in MASKS if (RAW / f"climb_mask_{n}.png").exists()]
    with ProcessPoolExecutor(8) as pool:
        keys = [k for made in pool.map(make, [(n, e) for n in names for e in ENDS]) for k in made]
    if out:
        sheet(names, out)
        return
    subprocess.run([sys.executable, str(HERE / "prepare_art.py"), *keys], check=True, stdout=subprocess.DEVNULL)
    subprocess.run([sys.executable, str(HERE / "unity_art.py")], check=True)


if __name__ == "__main__":
    main()
