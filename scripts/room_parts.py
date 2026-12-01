#!/usr/bin/env python3
"""Rooms built from parts (the designer's idea, 2026-12-01: "add some more visual parts, like moving parts. Paralax
also would be nice ... Have huuuge library not of just images, but various assets ... some maps could be built from
parts"). Each part is its own paper cut-out made on the PC (ComfyUI + Qwen-Image 2.1, like scripts/redo_art.py),
transparent except the sky, made at 2x its size in the game (scripts/prepare_art.py keeps `scene_*` at that size).
A room lists its parts in src/data/world.ts (`scene`); the Unity room slides them as the hero walks and moves some.

Tries: art/redo/scene/<key>/<key>_s<seed>.png. Picking: `pick <key>:<seed> [<as key>]` copies a try to
art/raw/<key>.png (or to another key, for a second cloud from the same part), then prepare_art and unity_art.

  python scripts/room_parts.py scene_mill_wheel scene_mill_house --seeds 3
  python scripts/room_parts.py --all --seeds 2
  python scripts/room_parts.py sheet scene_mill_wheel [...]
  python scripts/room_parts.py pick scene_mill_wheel:9001 scene_cloud:9002:scene_cloud_2
"""
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import redo_art  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = redo_art.ROOT
TRIES = redo_art.REDO / "scene"
FIRST_SEED = 9100
# The look: the deep paper diorama in rich colours (the art trials' "deep_colour"). No reference picture: with one
# (that look's Old Mill Road), every wide layer came out as the whole scene again (seeds 9000-9002).
STYLE = ("Made as one cut-out piece of a deep layered paper diorama in rich but natural colours (never neon): cut from matte "
         "coloured card paper, built from a few stacked paper pieces with soft shadows between them, flat colours with a "
         "fine paper grain, clean cut edges, no outlines, big simple shapes. Side-on view at eye level. No characters, no "
         "people, no animals, no text.")
BAND = "It runs across the whole width of the image and out of both side edges, with a flat straight bottom edge."

# key: (size at 2x, subject, transparent)
PARTS = {
    "scene_mill_sky": ((2816, 1440), (
        "A clear sky for a paper diorama: one smooth sheet of card paper, a deep summer blue at the top fading to a pale "
        "warm blue at the bottom, a fine paper grain. Nothing else at all: no clouds, no hills, no sun, no birds."), False),
    "scene_cloud": ((1536, 768), (
        "One fluffy cream-white cloud cut from card paper in three stacked layers, a flat bottom, a soft shadow between "
        "the layers. Centred, the whole cloud visible with empty margin around it."), True),
    "scene_mill_far": ((2816, 768), (
        "A long low range of far mountains cut from card paper in three stacked layers, the farthest palest and bluest, "
        "the nearest a soft blue-green. " + BAND + " Nothing above the mountain tops."), True),
    "scene_mill_hills": ((2816, 896), (
        "Rolling hills in the middle distance covered with cut-paper trees: round leafy trees and pointed pines in "
        "muted olive, sage, moss and deep teal greens (no bright or neon green), in two stacked layers, the back one "
        "paler and bluer. " + BAND + " Nothing above the tree tops."), True),
    "scene_mill_house": ((1280, 1280), (
        "A small old stone watermill house with a steep brown slate roof and a little chimney, seen from the front, the "
        "stone walls in warm greys and browns, a wooden door and one small window. On its right wall a round dark "
        "wooden axle hub sticks out, with no water wheel on it: the wheel is missing. Grass at its foot, a flat bottom "
        "edge. Centred, the whole house visible with empty margin around it."), True),
    "scene_mill_wheel": ((1024, 1024), (
        "A big wooden water wheel seen exactly from the side: a perfect circle, centred in the image, a round hub in the "
        "exact centre, eight straight spokes and flat paddle boards all around the rim, dark wet brown wood. The whole "
        "wheel visible with empty margin around it. Nothing else: no water, no wall."), True),
    "scene_mill_wall": ((2816, 640), (
        "A low dry-stone wall of grey and brown stones running across, with a narrow blue stream passing under a small "
        "arched stone footbridge near the left, tufts of grass and small wild flowers along the wall's foot. " + BAND +
        " Nothing above the wall."), True),
    "scene_mill_road": ((2816, 640), (
        "The ground of a side-on stage: a wide country dirt road seen from slightly above, its flat sandy surface "
        "stretching from left to right and filling the image down to the bottom edge, two worn wheel ruts running "
        "along it, small stones, pebbles and a few grass tufts on it; along its far edge a strip of short grass and "
        "small yellow flowers. Not a cross-section: no layers of soil. " + BAND + " Nothing above the grass."), True),
    "scene_near_ferns": ((1536, 1024), (
        "A cluster of big fern fronds and broad leaves seen very close, cut from dark green and almost black card paper, "
        "nearly a silhouette with only a little deep green on the edges, growing up from the bottom edge of the image "
        "and leaning to the right. Nothing above or around it."), True),
    "scene_near_tree": ((1024, 2048), (
        "A big old tree trunk seen very close, cut from dark brown and almost black card paper, nearly a silhouette, "
        "standing from the bottom edge to the top edge of the image, a thick branch with a clump of dark leaves "
        "reaching right near the top, roots spreading at its foot. Nothing else."), True),
    "scene_grass_tuft": ((1024, 768), (
        "One tuft of tall grass blades cut from green card paper in two shades, with two small yellow wild flowers on "
        "thin stems, growing up from a flat bottom edge. Centred, the whole tuft visible with empty margin around it."),
        True),
}


def prompt(key: str) -> str:
    size, subject, transparent = PARTS[key]
    text = f"{subject} {STYLE}"
    return f"{RGBA_OPEN} {text} {RGBA_CLOSE}" if transparent else text


def generate(keys: list[str], seeds: int, first: int) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    for i in range(seeds):
        for key in keys:
            seed = first + i
            out = TRIES / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            try:
                out.write_bytes(comfy.generate(prompt(key), [], PARTS[key][0], seed, 30))
            except RuntimeError as e:
                print(f"  ComfyUI error: {e}", flush=True)


def sheet(keys: list[str], out: Path, height: int = 300) -> None:
    tries = [p for k in keys for p in sorted((TRIES / k).glob(f"{k}_s*.png"))]
    font = ImageFont.truetype("arial.ttf", 15)
    tiles = []
    for p in tries:
        im = Image.open(p).convert("RGBA")
        bg = Image.new("RGBA", im.size, (74, 78, 92, 255))
        bg.alpha_composite(im)
        s = height / im.height
        tiles.append((p.stem, bg.convert("RGB").resize((max(1, int(im.width * s)), height))))
    width, x, y, spots = 1800, 6, 6, []
    for name, t in tiles:
        if x + t.width > width:
            x, y = 6, y + height + 24
        spots.append((x, y))
        x += t.width + 6
    img = Image.new("RGB", (width, y + height + 30), (30, 28, 34))
    draw = ImageDraw.Draw(img)
    for (name, t), (x, y) in zip(tiles, spots):
        draw.text((x, y + 2), name.replace("scene_", ""), fill=(235, 228, 210), font=font)
        img.paste(t, (x, y + 20))
    img.save(out, quality=86)
    print(out, len(tiles))


def pick(picks: list[str]) -> None:
    keys = []
    for p in picks:
        key, seed, *alias = p.split(":")
        dest = alias[0] if alias else key
        shutil.copy(TRIES / key / f"{key}_s{seed}.png", redo_art.RAW / f"{dest}.png")
        keys.append(dest)
        print(f"{key}_s{seed} -> art/raw/{dest}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), *keys], check=True, cwd=ROOT)
    subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    if args[0] == "sheet":
        sheet(args[1:] or list(PARTS), redo_art.REDO / "_scene_sheet.jpg")
        return
    if args[0] == "pick":
        pick(args[1:])
        return
    seeds = int(args[args.index("--seeds") + 1]) if "--seeds" in args else 2
    first = int(args[args.index("--first") + 1]) if "--first" in args else FIRST_SEED
    keys = list(PARTS) if "--all" in args else [a for a in args if a in PARTS]
    if "--dry" in args:
        for k in keys:
            print(f"\n{k}\n{prompt(k)}")
        return
    generate(keys, seeds, first)


if __name__ == "__main__":
    main()
