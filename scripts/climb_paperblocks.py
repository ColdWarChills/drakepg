#!/usr/bin/env python3
"""The row's blocks (since 2026-12-25 in ink, his "it looks like it's a 5 year old kindergarden project"): a dark frame, in it an edge in the mask's
colour with a light along its top, in that a field of hard rays, and the mask's inked face with a hard shadow. Drawn here line by line, nothing
generated. The six heroes' faces are the heads of their sheets (climb_flat.py makes those first), the other four are taken from climb_mask_*.

Two or three of a mask side by side are one long block: one frame, and one field with its rays from the middle of the whole. Every picture is cut out
of that long block, so there is no seam: ui_block_<mask> alone, _l2 and _r2 the two halves of two, _l, _m and _r the three of three; three have a
brighter edge and studs. _bare is the same without a face (for two masks worn as one: Game/Fx/FusedFace.cs), _round the one that joins with nobody.
unity/.../Fx/MaskClimbHud.cs (PaperPiece.Lit) lays them down and draws the state (pointed at, pressed) over them, Ui/RoadRound.cs the round one.

  python scripts/climb_paperblocks.py [mask ...]       src/assets/art/ui_block_*@2x.webp (then run unity_art.py)
  python scripts/climb_paperblocks.py sheet out.jpg    all of them on one picture: alone, two, three and round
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
# Each mask's three tones: the edge, the field, its rays and lights.
FILL = {
    "ranger": ("1b4f9e", "2f7fe0", "7fbcf5"),
    "fire": ("8a1d1a", "d8412a", "f7a13a"),
    "necro": ("43217f", "7c4bd8", "c6a8ff"),
    "thorn": ("1f5a2c", "3f9a3a", "9fd64e"),
    "storm": ("8f5a0c", "e39a1c", "ffdc50"),
    "frost": ("2b6f9e", "62b9e8", "d3f1fb"),
    "stone": ("4a4a57", "8a8a96", "c9c6bf"),
    "shell": ("12594c", "2f9e86", "98ecd0"),
    "ram": ("5f3a22", "a8743e", "ead2a0"),
    "fang": ("27446b", "5a8dc6", "cfe4fa"),
}
GOLD = ("b8791f", "ffd873", "d99a35")
# Which piece of how many joined ones a picture shows.
ENDS = {"": (0, 1), "_l2": (0, 2), "_r2": (1, 2), "_l": (0, 3), "_m": (1, 3), "_r": (2, 3)}
BARE = ("", "_l", "_m", "_r")


def rgb(c):
    return np.array([int(c[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255


@lru_cache(None)
def face(name):
    """The mask's head, inked, with a dark line all round it."""
    from climb_ink import rim
    heroes = json.loads(BOOK.read_text(encoding="utf-8"))
    if name in heroes:
        x, y, w, h = heroes[name]["head"]["rect"]
        im = Image.open(ART / f"hero_{name}@2x.webp").convert("RGBA").crop((x, y, x + w, y + h))
    else:
        im = stripped(Image.open(ART / f"climb_mask_{name}@2x.webp").convert("RGBA"))
        from climb_flat import inky
        k = im.height / 380
        im = inky(im, 6 * k, 5.5 * k, 19 * k, lit=8 * k)
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())
    return rim(im, 2.9 * max(im.height / 88, im.width / 86))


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


def field(x, y, cx, cy, mid, ray, many):
    """Hard rays from one middle."""
    n = many
    at = (np.arctan2(y - cy, x - cx) / math.tau * n + .22) % 1
    r = np.maximum(np.hypot(x - cx, y - cy), 1)
    edge = (.25 - np.abs(at - .25)) * math.tau / n * r      # px into a light ray
    k = np.clip(edge * 4 + .5, 0, 1)[..., None]
    return mid * (1 - k) + ray * k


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

    def deep(inset, r):
        """How far inside a round-cornered box that begins `inset` px in."""
        dx = np.abs(x - whole / 2) - (whole / 2 - inset - r)
        dy = np.abs(y - H / 2) - (H / 2 - inset - r)
        return r - np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) - np.minimum(np.maximum(dx, dy), 0)
    rim = 3.0
    band = (3.0, 3.6, 4.4)[n - 1]
    edge = (lo, (lo + mid) / 2, mid)[n - 1]
    c = np.broadcast_to(dark, (h, w, 3)).copy()
    alpha = cover(deep(.35, 11), soft)
    m = cover(deep(rim, 8.4), soft)
    c = c * (1 - m) + edge * m
    # The light along the edge's top and round its two corners, and its dark foot.
    ring = m * (1 - cover(deep(rim + band, 6.4), soft))
    shine = cover(deep(rim, 8.4), soft) * (1 - cover(deep(rim + 1.5, 7.2), soft)) * (y < 16)[..., None]
    c = c * (1 - shine) + hi * shine
    foot = ring * np.clip((y - (H - rim - band)) / soft + .5, 0, 1)[..., None]
    c = c * (1 - foot * .28)
    # A dark line, then the field, deeper than the frame: its top edge lies in shade.
    inner = rim + band + (.0, 1.1, 1.3)[n - 1]
    m = cover(deep(rim + band, 6.4), soft)
    c = c * (1 - m) + dark * m
    m = cover(deep(inner, 5.6), soft)
    ray = mid + (hi - mid) * (.42, .5, .62)[n - 1]
    f = field(x, y, whole / 2, H * .52, mid, ray, (16, 22, 28)[n - 1])
    step = np.clip((inner + 2.6 - y) / soft + .5, 0, 1)[..., None]
    side = np.clip((x - (whole - inner - 1.8)) / soft + .5, 0, 1)[..., None]
    f = f * (1 - .36 * np.maximum(step, side))
    c = c * (1 - m) + f * m
    if n == 3:
        # Studs on the edge where the three meet, above and below, and in the middle of both ends.
        for sx, sy in [(W + (PITCH - W) / 2 + j * PITCH, v) for j in (0, 1) for v in (rim + band / 2 + .3, H - rim - band / 2 - .3)] + [(rim + band / 2 + .3, H / 2), (whole - rim - band / 2 - .3, H / 2)]:
            d = np.abs(x - sx) + np.abs(y - sy)
            for r, col in ((7.6, dark), (5.0, hi)):
                k = cover(r - d, soft * 1.4)
                c = c * (1 - k) + col * k
            k = cover(5.0 - d, soft * 1.4) * ((x - sx) - (y - sy) < 0)[..., None]
            c = c * (1 - k) + mid * k
    if not bare:
        sh, f, a = stand(c, face(name), (left + W / 2, top + H / 2 + .5), 86, 88, ux, uy)
        c = c * (1 - sh * (1 - rgb("140c1e")))
        c = c * (1 - a) + f * a
    out = Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(alpha, 0, 1)]) * 255 + .5).astype(np.uint8), "RGBA")
    return out.convert("RGBa").resize((PW, PH), Image.LANCZOS).convert("RGBA")


def disc(name):
    """The one that joins with nobody: a gold ring, a dark one, rays and the face. The ring fills the picture."""
    lo, mid, hi = (rgb(c) for c in FILL[name])
    dark = rgb(INK)
    w = RW * OVER
    u = w / ROUND
    x, y = np.meshgrid((np.arange(w) + .5) / u, (np.arange(w) + .5) / u)
    x, y = x.astype(np.float32), y.astype(np.float32)
    mid_ = ROUND / 2
    r = np.hypot(x - mid_, y - mid_)
    c = np.broadcast_to(dark, (w, w, 3)).copy()
    lit = np.clip(((x - y) / 1.414) * 2 + .5, 0, 1)[..., None]     # the half towards the lamp
    for at, col in ((mid_ - 2.9, rgb(GOLD[0])), (mid_ - 4.2, rgb(GOLD[2]) * (1 - lit) + rgb(GOLD[1]) * lit), (mid_ - 7.6, rgb(GOLD[1]) * (1 - lit) + rgb(GOLD[2]) * lit), (mid_ - 9.0, dark)):
        m = cover(at - r, 1 / u)
        c = c * (1 - m) + col * m
    # Notches in the gold, so that it is a ring one could take in the hand.
    for i in range(8):
        a = (i + .5) / 8 * math.tau
        d = np.abs((x - mid_) * math.sin(a) - (y - mid_) * math.cos(a))
        k = cover(1.0 - d, 1 / u) * ((x - mid_) * math.cos(a) + (y - mid_) * math.sin(a) > 0)[..., None] * cover(r - (mid_ - 9), 1 / u) * cover(mid_ - 2.9 - r, 1 / u)
        c = c * (1 - k) + dark * k
    inner = mid_ - 11.6
    m = cover(inner - r, 1 / u)
    f = field(x, y, mid_, ROUND * .52, mid, mid + (hi - mid) * .5, 16)
    deep = cover(np.hypot(x - mid_ + 1.6, y - mid_ - 2.4) - inner, 1 / u)
    f = f * (1 - .36 * deep)
    c = c * (1 - m) + f * m
    sh, f, a = stand(c, face(name), (mid_, mid_ + .5), 80, 76, u, u)
    c = c * (1 - sh * (1 - rgb("140c1e")) * cover(mid_ - r, 1 / u))
    c = c * (1 - a) + f * a
    alpha = np.maximum(cover(mid_ - .4 - r, 1 / u), a)
    out = Image.fromarray((np.dstack([np.clip(c, 0, 1), np.clip(alpha, 0, 1)]) * 255 + .5).astype(np.uint8), "RGBA")
    return out.convert("RGBa").resize((RW, RW), Image.LANCZOS).convert("RGBA")


def make(name):
    keys = []
    for end in ENDS:
        for bare in ("", "_bare") if end in BARE else ("",):
            keys.append(f"ui_block_{name}{bare}{end}")
            block(name, end, bare != "").save(ART / f"{keys[-1]}@2x.webp", lossless=True, quality=80, method=6)
    keys.append(f"ui_block_{name}_round")
    disc(name).save(ART / f"{keys[-1]}@2x.webp", lossless=True, quality=80, method=6)
    return keys


def sheet(names, out):
    """Every block alone, as two, as three and round, at the size of a 1920 wide screen, on the row's dark."""
    k = 1.5
    bw, bh, gap = round(W * k), round(H * k), round((PITCH - W) * k)
    cell = bw * 7 + gap * 14
    im = Image.new("RGB", (cell * 2, (bh + 30) * -(-len(names) // 2)), (38, 30, 48))
    for i, n in enumerate(names):
        x, y = i % 2 * cell + 10, i // 2 * (bh + 30) + 15

        def put(end, at, l, r):
            p = Image.open(ART / f"ui_block_{n}{end}@2x.webp").convert("RGBA")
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
        p = Image.open(ART / f"ui_block_{n}_round@2x.webp").convert("RGBA").resize((round(ROUND * k * .95),) * 2, Image.LANCZOS)
        im.paste(p, (x, y + (bh - p.height) // 2), p)
    im.save(out, quality=92)


def main():
    from concurrent.futures import ProcessPoolExecutor
    args = sys.argv[1:]
    out = None
    if args[:1] == ["sheet"]:
        out, args = args[1], args[2:]
    names = args or list(FILL)
    with ProcessPoolExecutor(6) as pool:
        keys = [k for made in pool.map(make, names) for k in made]
    if out:
        sheet(names, out)
    print(len(keys), "pictures")


if __name__ == "__main__":
    main()
