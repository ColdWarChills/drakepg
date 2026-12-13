"""Queue original paper effect keys through this project's Qwen graph. Dry run by default.

Keys come back as real RGBA (the wording in qwen_batch.RGBA_OPEN/CLOSE). Alpha below 10 is noise and is zeroed.
--matte also writes a copy on exact #FF00FF for LTX image-to-video (one picture for both uses, a known matte colour).
--sheet asks for one image holding a 4x4 sequence of the effect (the no-video fallback).
"""
import argparse
import io

import numpy as np
from PIL import Image

import qwen_batch as q

SUBJECTS = {
    # The burst at its widest: the default hit key.
    "hit": (
        "One impact burst, frozen just after contact. Nine to eleven separate hand-cut paper shards, red, "
        "gold and ivory, fan outward from an empty centre like a broken star. The longest shard points up "
        "and to the right. Broad open gaps between the shards. Each shard is a flat irregular polygon with "
        "one fold line: one face lit, one face in shadow."
    ),
    # The first instant: a compact folded star, for a video that has to open it.
    "hit_contact": (
        "The first instant of an impact: one small compact star of folded paper, red and gold petals with "
        "an ivory centre, all pieces still touching, about to burst open. Each petal is a flat irregular "
        "polygon with one fold line: one face lit, one face in shadow."
    ),
    "slash": (
        "A single clockwise sword cut made from one tapered ribbon of folded golden paper. "
        "The crescent bows to the right, with a needle-thin tail at eleven o'clock "
        "and a broad torn leading tip near five o'clock. One ivory cut edge on the outside, one "
        "burnt orange underside, three small triangular paper chips peeling off behind the tip. "
        "The inside of the arc is empty."
    ),
}
# How much of the square the silhouette may take: a hit needs room for the shards to travel.
EXTENT = {"hit": "the central 45 percent", "hit_contact": "the central 20 percent", "slash": "the central 75 percent"}
STYLE = (
    "One isolated effect for a hand-cut paper storybook battle game. Orthographic front view. "
    "Flat cut paper: flat solid colours, two or three clean values per piece, crisp hand-cut edges, "
    "a thin visible paper thickness along the edges. Keep the whole silhouette inside {extent} of a square. "
    "Single frame. No character, scenery, lettering, weapon, sparks made of light, glow, smoke, gradient, "
    "texture, grain, cast shadow, frame, checkerboard or contact sheet. "
)
SHEET = (
    "One sprite sheet: a 4 by 4 grid of sixteen equal square cells, read left to right, top to bottom, "
    "showing one {what} as an animation in sixteen steps. The same paper pieces, same colours and same "
    "centre in every cell; only their positions change. {steps} Flat cut paper: flat solid colours, two or "
    "three clean values, crisp hand-cut edges. No glow, smoke, gradient, grain, shadow, grid lines, "
    "numbers or text. "
)
SHEET_STEPS = {
    "hit": ("Cell 1: a tiny folded star at the centre of the cell. Cells 2 to 4: it bursts open fast into "
            "nine red, gold and ivory shards. Cells 5 to 12: the shards fly straight outward, the centre "
            "empty, each shard turning edge-on and shrinking. Cells 13 to 16: only small far shards, then nothing."),
    "slash": ("Cell 1: a thin golden line starts at the top left. Cells 2 to 5: a crescent sweeps clockwise "
              "down the right side, thick leading tip, needle-thin tail. Cells 6 to 12: the tail chases the "
              "tip and peels apart into small triangular paper chips. Cells 13 to 16: the chips fall and "
              "shrink to nothing."),
}
MAGENTA = (255, 0, 255)


def clean_alpha(data: bytes) -> Image.Image:
    img = Image.open(io.BytesIO(data)).convert("RGBA")
    a = np.asarray(img).copy()
    a[a[..., 3] < 10] = 0
    return Image.fromarray(a, "RGBA")


def on_magenta(img: Image.Image) -> Image.Image:
    bg = Image.new("RGBA", img.size, MAGENTA + (255,))
    bg.alpha_composite(img)
    return bg.convert("RGB")


CELL, GRID = 512, 4


def label(mask: np.ndarray) -> tuple[np.ndarray, int]:
    """4-connected components of a boolean mask (no scipy here): union-find over runs, row by row."""
    h, w = mask.shape
    lab = np.zeros((h, w), np.int32)
    parent = [0]

    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    for y in range(h):
        row = mask[y]
        x = 0
        while x < w:
            if not row[x]:
                x += 1
                continue
            x0 = x
            while x < w and row[x]:
                x += 1
            above = set(int(v) for v in lab[y - 1, x0:x] if v) if y else set()
            if above:
                roots = sorted({find(v) for v in above})
                for r in roots[1:]:
                    parent[r] = roots[0]
                lab[y, x0:x] = roots[0]
            else:
                parent.append(len(parent))
                lab[y, x0:x] = len(parent) - 1
    roots = np.array([find(i) for i in range(len(parent))], np.int32)
    lab = roots[lab]
    ids = {v: i for i, v in enumerate(sorted(set(np.unique(lab)) - {0}), 1)}
    remap = np.zeros(len(parent), np.int32)
    for v, i in ids.items():
        remap[v] = i
    return remap[lab], len(ids)


def erode(mask: np.ndarray, n: int) -> np.ndarray:
    m = mask.copy()
    for _ in range(n):
        m[1:] &= m[:-1].copy(); m[:-1] &= m[1:].copy(); m[:, 1:] &= m[:, :-1].copy(); m[:, :-1] &= m[:, 1:].copy()
    return m


def grow(lab: np.ndarray, into: np.ndarray, n: int) -> np.ndarray:
    """Spread labels back over the full silhouette after an erosion split touching pieces."""
    lab = lab.copy()
    for _ in range(n):
        for sl_to, sl_from in (((slice(1, None),), (slice(None, -1),)), ((slice(None, -1),), (slice(1, None),)),
                               ((slice(None), slice(1, None)), (slice(None), slice(None, -1))),
                               ((slice(None), slice(None, -1)), (slice(None), slice(1, None)))):
            free = (lab[sl_to] == 0) & into[sl_to] & (lab[sl_from] > 0)
            lab[sl_to][free] = lab[sl_from][free]
    return lab


def pieces(img: Image.Image, min_area: int, split: int = 3) -> list[tuple[Image.Image, tuple[float, float]]]:
    """The key's separate paper pieces: (RGBA crop, centre in key pixels)."""
    a = np.asarray(img)
    solid = a[..., 3] > 128
    lab, n = label(erode(solid, split))
    lab = grow(lab, a[..., 3] > 0, split + 3)
    out = []
    for i in range(1, n + 1):
        m = lab == i
        if m.sum() < min_area:
            continue
        ys, xs = np.nonzero(m)
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        crop = a[y0:y1, x0:x1].copy()
        crop[~m[y0:y1, x0:x1]] = 0
        out.append((Image.fromarray(crop, "RGBA"), (xs.mean(), ys.mean())))
    return out


def ease_out(u: float) -> float:
    return 1 - (1 - u) ** 3


def place(cell: Image.Image, piece: Image.Image, centre: tuple[float, float], scale: float, angle: float,
          squash: float = 1.0, axis: float = 0.0):
    """Draw one piece onto a cell: thin it across its own flight line `axis` (degrees, clockwise on screen) as if
    it turns edge-on, then rotate it by `angle` and scale it."""
    if scale <= 0.01:
        return
    p = piece
    if squash < 0.999:
        p = p.rotate(axis, Image.BICUBIC, expand=True)          # flight line -> horizontal
        p = p.resize((p.width, max(1, round(p.height * squash))), Image.LANCZOS)
        p = p.rotate(-axis, Image.BICUBIC, expand=True)
    p = p.rotate(angle, Image.BICUBIC, expand=True)
    p = p.resize((max(1, round(p.width * scale)), max(1, round(p.height * scale))), Image.LANCZOS)
    cell.alpha_composite(p, (round(centre[0] - p.width / 2), round(centre[1] - p.height / 2)))


def animate_hit(key: Image.Image, rng: np.random.Generator) -> list[Image.Image]:
    """Small contact, a fast opening, then the same pieces fly apart and thin out; the centre stays empty."""
    bb = key.getbbox()
    kc = ((bb[0] + bb[2]) / 2, (bb[1] + bb[3]) / 2)
    span = max(bb[2] - bb[0], bb[3] - bb[1])
    parts = pieces(key, min_area=400)
    big = 2 * CELL                            # draw at 2x, shrink once at the end: crisp, clean edges
    base = 0.5 * big / span                   # the burst at its peak fills half the cell
    spin = rng.uniform(-25, 25, len(parts))
    fly = rng.uniform(0.85, 1.25, len(parts))
    frames = []
    for t in range(GRID * GRID):
        cell = Image.new("RGBA", (big, big), (0, 0, 0, 0))
        if t <= 2:                            # contact: everything compact, opening fast
            grow_k, dist, size, sq, rot = (0.28, 0.58, 1.0)[t], 0.0, (0.28, 0.58, 1.0)[t], 1.0, 0.0
        else:
            u = (t - 2) / 12                  # cells 3..14 fly; cell 15 is empty
            grow_k, dist = 1.0, 1.05 * ease_out(min(u, 1))
            size = max(0.0, 1 - 0.75 * u) if t < 15 else 0.0
            sq, rot = max(0.25, 1 - 0.7 * u), u
        for (p, c), s, f in zip(parts, spin, fly):
            off = np.array(c) - kc
            r = np.linalg.norm(off) + 1e-6
            off = off / r * max(r, 0.5 * span / 2)  # no piece starts in the middle: the centre stays empty
            pos = off * base * grow_k * (1 + dist * f)
            axis = float(np.degrees(np.arctan2(off[1], off[0])))
            place(cell, p, (big / 2 + pos[0], big / 2 + pos[1]), base * size, s * rot, sq, axis)
        frames.append(cell.resize((CELL, CELL), Image.LANCZOS))
    return frames


def circle_fit(mask: np.ndarray) -> tuple[float, float]:
    ys, xs = np.nonzero(mask)
    A = np.c_[2 * xs, 2 * ys, np.ones(len(xs))]
    cx, cy, _ = np.linalg.lstsq(A, xs ** 2 + ys ** 2, rcond=None)[0]
    return cx, cy


def animate_slash(key: Image.Image, rng: np.random.Generator, flip: bool) -> list[Image.Image]:
    """The crescent is cut into wedges along its arc. They appear tip-first in a clockwise sweep, then the
    tail peels off wedge by wedge: each loose wedge drifts out, falls, turns and shrinks."""
    if flip:
        key = key.transpose(Image.FLIP_LEFT_RIGHT)
    a = np.asarray(key).copy()
    solid = a[..., 3] > 128
    cx, cy = circle_fit(solid)
    ys, xs = np.nonzero(a[..., 3] > 0)
    ang = np.degrees(np.arctan2(ys - cy, xs - cx))         # screen angles: clockwise is increasing
    lo, hi = np.percentile(ang, 0.5), np.percentile(ang, 99.5)
    n = 9
    edges = np.linspace(lo, hi, n + 1) + rng.uniform(-2.5, 2.5, n + 1) * np.r_[0, np.ones(n - 1), 0]
    widx = np.full(solid.shape, -1, np.int32)
    wedges = []
    for i in range(n):
        sel = (ang >= edges[i]) & (ang < edges[i + 1]) if i < n - 1 else (ang >= edges[i])
        widx[ys[sel], xs[sel]] = i
        m = widx == i
        yy, xx = np.nonzero(m)
        x0, x1, y0, y1 = xx.min(), xx.max() + 1, yy.min(), yy.max() + 1
        crop = a[y0:y1, x0:x1].copy(); crop[~m[y0:y1, x0:x1]] = 0
        wedges.append((Image.fromarray(crop, "RGBA"), (xx.mean(), yy.mean())))
    # Tail = the lowest angle (first wedge), tip = the highest. The attached part is drawn as one picture
    # (no seams between wedges); only wedges that have peeled off are drawn on their own.
    bb = key.getbbox()
    span = max(bb[2] - bb[0], bb[3] - bb[1])
    big = 2 * CELL
    base = 0.8 * big / span
    kc = ((bb[0] + bb[2]) / 2, (bb[1] + bb[3]) / 2)
    k = len(wedges)
    drift = rng.uniform(0.6, 1.4, k); spin = rng.uniform(-60, 60, k)
    frames = []
    for t in range(GRID * GRID):
        cell = Image.new("RGBA", (big, big), (0, 0, 0, 0))
        head = (t + 1) / 4 * k                  # the cut is drawn tail to tip over cells 0-3
        sweep = 18 * ease_out(min(1, t / 6))    # and keeps turning a little, clockwise
        th = np.radians(sweep)
        loose = [t - 4 - i * 9 / k for i in range(k)]   # the tail peels from cell 5, the tip by cell 13
        on = [i for i in range(k) if i < head and loose[i] <= 0]
        if on:
            part = a.copy()
            part[~np.isin(widx, on)] = 0
            img = Image.fromarray(part, "RGBA").rotate(-sweep, Image.BICUBIC, center=kc)
            img = img.resize((round(img.width * base), round(img.height * base)), Image.LANCZOS)
            cell.alpha_composite(img, (round(big / 2 - kc[0] * base), round(big / 2 - kc[1] * base))) \
                if big / 2 - kc[0] * base >= 0 and big / 2 - kc[1] * base >= 0 else \
                cell.alpha_composite(img.crop((round(kc[0] * base - big / 2), round(kc[1] * base - big / 2),
                                               round(kc[0] * base + big / 2), round(kc[1] * base + big / 2))))
        for i, (p, c) in enumerate(wedges):
            if i >= head or loose[i] <= 0:
                continue
            off = np.array(c) - kc
            pos = np.array([off[0] * np.cos(th) - off[1] * np.sin(th), off[0] * np.sin(th) + off[1] * np.cos(th)]) * base
            u = loose[i] / 5                     # peeled: outward along its radius, falling, turning, shrinking
            out = np.array([c[0] - cx, c[1] - cy]); out = out / (np.linalg.norm(out) + 1e-6)
            pos = pos + out * 110 * drift[i] * u * base + np.array([0, 150 * u * u]) * base
            place(cell, p, (big / 2 + pos[0], big / 2 + pos[1]), base * max(0.0, 1 - 0.8 * u), -sweep + spin[i] * u)
        frames.append(cell.resize((CELL, CELL), Image.LANCZOS))
    return frames


def flatten(img: Image.Image, colours: int) -> Image.Image:
    """Cut-paper colour: snap every visible pixel to one of a few flat colours (kills smooth gradients)."""
    from PIL import ImageFilter
    a = np.asarray(img).copy()
    vis = a[..., 3] > 0
    strip = Image.fromarray(a[vis][:, :3].reshape(1, -1, 3), "RGB")
    palette = strip.quantize(colours, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    rgb = a[..., :3].copy()
    rgb[~vis] = a[vis][:, :3].mean(0)            # the empty area joins the nearest paper colour, not a slot of its own
    idx = Image.fromarray(rgb, "RGB").quantize(palette=palette, dither=Image.Dither.NONE)
    idx = idx.filter(ImageFilter.ModeFilter(7))  # smooth the band borders: clean cut lines, no speckle
    a[vis, :3] = np.asarray(idx.convert("RGB"))[vis]
    return Image.fromarray(a, "RGBA")


def pack(frames: list[Image.Image]) -> Image.Image:
    sheet = Image.new("RGBA", (CELL * GRID, CELL * GRID), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        a = np.asarray(f).copy()
        a[a[..., 3] < 8] = 0                     # no faint haze left from resampling
        sheet.alpha_composite(Image.fromarray(a, "RGBA"), ((i % GRID) * CELL, (i // GRID) * CELL))
    return sheet


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("effect", choices=SUBJECTS)
    parser.add_argument("--matte", action="store_true", help="also write a copy on exact magenta for video")
    parser.add_argument("--sheet", action="store_true", help="one 2048 image holding a 4x4 sequence")
    parser.add_argument("--seed", type=int, default=1703)
    parser.add_argument("--run", action="store_true", help="submit one image on the local ComfyUI server")
    parser.add_argument("--animate", metavar="KEY_PNG", help="no model: move the pieces of this RGBA key in code "
                        "and write a 2048 4x4 sheet next to it (hit: pieces fly apart; slash: wedges sweep and peel)")
    parser.add_argument("--flip", action="store_true", help="with --animate: mirror the key first")
    parser.add_argument("--flat", type=int, default=0, metavar="N", help="with --animate: snap the key to N flat colours")
    args = parser.parse_args()
    if args.animate:
        from pathlib import Path
        src = Path(args.animate)
        key = Image.open(src).convert("RGBA")
        if args.flat:
            key = flatten(key, args.flat)
        rng = np.random.default_rng(args.seed)
        frames = animate_hit(key, rng) if args.effect.startswith("hit") else animate_slash(key, rng, args.flip)
        out = q.REVIEW / "paper_vfx" / f"{args.effect}_pieces_{src.stem}{'_flip' if args.flip else ''}{f'_flat{args.flat}' if args.flat else ''}_{args.seed}.png"
        if out.exists():
            parser.error(f"{out} exists. Choose a different --seed.")
        pack(frames).save(out)
        print("Saved", out)
        return
    if args.sheet:
        if args.effect not in SHEET_STEPS:
            parser.error("--sheet is for hit or slash")
        what = "impact burst" if args.effect == "hit" else "sword cut"
        body = SHEET.format(what=what, steps=SHEET_STEPS[args.effect])
        size, kind = (2048, 2048), "sheet"
    else:
        body = STYLE.format(extent=EXTENT[args.effect]) + SUBJECTS[args.effect] + " "
        size, kind = (1024, 1024), "key"
    prompt = f"{q.RGBA_OPEN} {body}{q.RGBA_CLOSE}"
    folder = q.REVIEW / "paper_vfx" / "keys"
    target = folder / f"{args.effect}_{kind}_{args.seed}.png"
    print(prompt, target, sep="\n")
    if not args.run:
        print("Preview only. Add --run to queue one generation.")
        return
    if target.exists():
        parser.error("That key already exists. Choose a different --seed.")
    client = q.Comfy("http://127.0.0.1:8188")
    client.check()
    folder.mkdir(exist_ok=True, parents=True)
    import time
    t0 = time.time()
    img = clean_alpha(client.generate(prompt, [], size, args.seed, 30))
    img.save(target)
    print(f"Saved {target} ({time.time() - t0:.0f}s)")
    if args.matte:
        matte = target.with_name(target.stem + "_magenta.png")
        on_magenta(img).save(matte)
        print("Saved", matte)


if __name__ == "__main__":
    main()
