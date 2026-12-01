#!/usr/bin/env python3
"""The pale edge round a figure, gone (his note, 2026-12-01: "Our characters often have weird outline"): the light rim
round a monster's picture is pulled back to the colour just inside it, so the figure sits in the room instead of
glowing on it. Works on the prepared art in src/assets/art (both 1x and @2x files), then run scripts/unity_art.py.
Keys done here go into HAND_EDITED in prepare_art.py, so preparing them again does not bring the edge back.

  python scripts/paper_edge.py mon_burrow_rat mon_dew_slug [--width 10] [--darken 0.97]

`width`: how far in from the edge (in the file's pixels at 960 px tall; scaled for other sizes); `darken`: the new
colour as a share of the colour inside (1 = the same, below 1 = a darker line like the doll's pieces).
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "src" / "assets" / "art"


def _shift(a, dy, dx, fill):
    out = np.full_like(a, fill)
    h, w = a.shape[:2]
    ys, yd = (slice(dy, h), slice(0, h - dy)) if dy >= 0 else (slice(0, h + dy), slice(-dy, h))
    xs, xd = (slice(dx, w), slice(0, w - dx)) if dx >= 0 else (slice(0, w + dx), slice(-dx, w))
    out[ys, xs] = a[yd, xd]
    return out


def _depth(mask, n):
    """How many 3x3 erosions each pixel survives (0 outside), up to n + 1."""
    d = np.zeros(mask.shape, np.int32)
    cur = mask.copy()
    for i in range(1, n + 1):
        d[cur] = i
        e = cur.copy()
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                e &= _shift(cur, dy, dx, False)
        cur = e
    d[cur] = n + 1
    return d


def _lum(c):
    return 0.2126 * c[..., 0] + 0.7152 * c[..., 1] + 0.0722 * c[..., 2]


def recolour(img: Image.Image, width: int = 10, darken: float = 0.97, pale: float = 0.10) -> tuple[Image.Image, int]:
    """Pixels within `width` of the edge that are paler than the colour inside take that colour (times `darken`)."""
    a = np.array(img.convert("RGBA")).astype(np.float32)
    mask = a[..., 3] > 0
    d = _depth(mask, width + 3)
    rgb = a[..., :3] / 255
    have = d > width + 1
    ref = np.where(have[..., None], rgb, 0)
    for _ in range(width + 3):
        acc = np.zeros_like(ref)
        cnt = np.zeros(have.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            acc += _shift(ref * have[..., None], dy, dx, 0)
            cnt += _shift(have.astype(np.float32), dy, dx, 0)
        grow = (~have) & mask & (cnt > 0)
        ref[grow] = acc[grow] / cnt[grow][:, None]
        have |= grow
    band = mask & (d <= width) & have
    rim = band & ((_lum(rgb) > _lum(ref) + pale) | ((d <= 2) & (_lum(rgb) > _lum(ref) * darken + 0.04)))
    rgb[rim] = ref[rim] * darken
    a[..., :3] = np.clip(rgb * 255, 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA"), int(rim.sum())


def main() -> None:
    args = sys.argv[1:]
    width = int(args[args.index("--width") + 1]) if "--width" in args else 10
    darken = float(args[args.index("--darken") + 1]) if "--darken" in args else 0.97
    keys = [a for i, a in enumerate(args) if not a.startswith("--") and (i == 0 or not args[i - 1].startswith("--"))]
    if not keys:
        sys.exit(__doc__)
    for key in keys:
        files = [p for p in (ART / f"{key}@2x.webp", ART / f"{key}.webp") if p.exists()]
        if not files:
            print(f"{key}: no art")
        for p in files:
            img = Image.open(p)
            w = max(2, round(width * img.height / 960))
            new, n = recolour(img, w, darken)
            new.save(p, quality=90, method=6)
            print(f"{p.relative_to(ROOT)}: {n} edge pixels")


if __name__ == "__main__":
    main()
