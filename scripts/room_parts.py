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
  python scripts/room_parts.py sky [scene_road_sky]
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
FIRST_SEED = 9300
# The look (his ratings, 2026-12-01: the flat paper look won; his worry: fine detail reads as AI): the game's flat
# paper-cut look, calm. Old Mill Road's first parts (seeds 9000-9202) were made in the trials' "deep_colour" look.
# No reference picture: with one (a whole room), every wide layer came out as the whole scene again (seeds 9000-9002).
STYLE = ("Made as one cut-out piece of a layered paper-cut diorama: cut from matte coloured card paper, built from a few "
         "stacked flat paper pieces with small soft shadows between them, flat colours with a fine paper grain, clean "
         "cut edges, no outlines, big simple shapes with very few small details, nothing photographic. A soft, muted "
         "palette and gentle daylight. Flat side-on view at eye level. No characters, no people, no animals, no text.")
DEEP_STYLE = ("Made as one cut-out piece of a deep layered paper diorama in rich but natural colours (never neon): cut from matte "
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
    # The road kit (chapter 1 first, his call 2026-12-01), in the flat calm look.
    "scene_road_far": ((2816, 768), (
        "A long low range of soft rounded far hills cut from card paper in three stacked layers, the farthest palest "
        "(a pale grey-blue), the nearest a soft muted sage green, gentle round tops. " + BAND + " Nothing above the "
        "hill tops."), True),
    "scene_road_ground": ((2816, 768), (
        "The ground of a side-on paper stage: a wide flat band of pale sandy beige card paper (a dirt road) filling the "
        "image down to the bottom edge, with two slightly lighter long paper strips along it for worn wheel tracks and a "
        "few small flat grey paper pebbles; along its top edge a wavy strip of soft moss-green card paper for the grass "
        "verge, with a few small cut grass blades. Not a cross-section, no layers of soil. " + BAND), True),
    "scene_road_hedge": ((2816, 512), (
        "A long low hedge of rounded clipped bushes cut from muted olive and sage green card paper in two stacked layers, "
        "the back layer a little paler, soft rounded tops. " + BAND + " Nothing above the hedge."), True),
    "scene_road_bush": ((1024, 768), (
        "One round leafy bush cut from muted olive and moss green card paper in three stacked layers, a flat bottom edge. "
        "Centred, the whole bush visible with empty margin around it."), True),
    "scene_road_rocks": ((1024, 640), (
        "Two smooth rounded grey boulders side by side, cut from warm grey card paper in two shades with a soft shadow "
        "between them, a flat bottom edge. Centred, the whole group visible with empty margin around it."), True),
    "scene_road_tree": ((1280, 1536), (
        "One big round leafy oak tree cut from card paper: a thick brown trunk with two short branches and a big round "
        "crown made of a few stacked rounded paper pieces in muted olive and moss green. A flat bottom edge at the trunk's "
        "foot. Centred, the whole tree visible with empty margin around it."), True),
    "scene_road_cart": ((1536, 1024), (
        "An old wooden farm cart tipped over on its side by the road: its box of plain brown planks lying tilted, one "
        "wooden wheel still on its axle pointing up, the other wheel lying flat on the ground beside it, two burlap sacks "
        "and a small crate spilled in front. Seen from the side, flat 2D like a picture-book collage: every plank, spoke and "
        "sack is its own flat paper piece, not a 3D model. A flat bottom edge. Centred, the whole cart visible with "
        "empty margin around it."), True),
    "scene_gate_house": ((2048, 1536), (
        "The gate of a small walled town: a square grey stone gatehouse with flat battlements on top, a big round-arched "
        "wooden double door in the middle of it, two long faded red banners hanging on either side of the arch, a short "
        "stretch of crenellated stone wall on its left, and behind the wall two cottages with steep red tiled roofs and "
        "a chimney peeking over. Grass at its foot, a flat bottom edge. Seen straight from the front, flat 2D like a "
        "picture-book collage: every stone, roof tile and plank is its own flat paper piece, not a 3D model. Centred, "
        "the whole gatehouse visible with empty margin around it."), True),
    "scene_mill_house_2": ((1280, 1280), (
        "A small old watermill house: plain walls of warm grey stone made of a few big flat paper pieces, a steep brown "
        "roof, a little chimney, a wooden door and one small window. On its right wall a round dark wooden axle hub "
        "sticks out, with no water wheel on it. A flat bottom edge. Seen straight from the front, flat 2D like a "
        "picture-book collage: the walls built from big flat paper stones in warm greys, the roof from overlapping paper "
        "strips, not a 3D model. Centred, the whole house visible with empty margin around it."), True),
    "scene_mill_wall_2": ((2816, 640), (
        "A low stone wall made of big flat rounded grey paper stones running across, with a narrow blue paper stream "
        "passing under a small arched stone footbridge near the left, a few tufts of grass along the wall's foot. "
        + BAND + " Nothing above the wall."), True),
}


# A small thing (a building, a cart) may take a room he loved as an example of the look; wide layers never do (they
# come out as the whole scene again).
REF_TEXT = ("Use <image1> only as an example of the paper-cut style, the palette and the light: draw only the one thing "
            "described, alone on a transparent background, none of the other things in <image1>.")
REFS = {
    "scene_gate_house": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
    "scene_road_cart": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
    "scene_mill_house_2": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
}


def prompt(key: str, ref: bool = False) -> str:
    size, subject, transparent = PARTS[key]
    text = f"{subject} {STYLE}" + (f" {REF_TEXT}" if ref else "")
    return f"{RGBA_OPEN} {text} {RGBA_CLOSE}" if transparent else text


def generate(keys: list[str], seeds: int, first: int, use_ref: bool = False) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    uploaded = {}
    for i in range(seeds):
        for key in keys:
            seed = first + i
            out = TRIES / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            ref = REFS.get(key) if use_ref else None
            refs = []
            if ref:
                if ref not in uploaded:
                    uploaded[ref] = comfy.upload(f"ref_{ref.stem}.png", ref.read_bytes())
                refs = [uploaded[ref]]
            try:
                out.write_bytes(comfy.generate(prompt(key, bool(ref)), refs, PARTS[key][0], seed, 30))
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


# Skies drawn here, not generated: one sheet of paper fading from `top` to `bottom` with a fine grain (a generated
# sky came out as a card on white paper, or deep blue). Colours from the flat paper rooms he loved.
SKIES = {
    "scene_road_sky": ((2816, 1440), (201, 213, 195), (236, 229, 201)),
}


def sky(key: str) -> None:
    import numpy as np
    (w, h), top, bottom = SKIES[key]
    t = np.linspace(0, 1, h)[:, None, None] ** 0.8
    rgb = np.array(top, float) * (1 - t) + np.array(bottom, float) * t
    rgb = np.repeat(rgb, w, axis=1)
    rng = np.random.default_rng(7)
    grain = rng.normal(0, 2.2, (h // 2, w // 2))
    grain = np.asarray(Image.fromarray(grain.astype(np.float32)).resize((w, h), Image.BILINEAR))
    fibres = np.asarray(Image.fromarray(rng.normal(0, 1.6, (h // 16, w)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = np.clip(rgb + (grain + fibres)[..., None], 0, 255).astype(np.uint8)
    Image.fromarray(rgb, "RGB").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


# Meadows drawn here too: one flat sheet of green paper with a gently rolling cut top, laid between the far hills and
# the road so no sky shows through (generated ground strips have an empty top). (size, top colour, bottom colour, waves)
MEADOWS = {
    "scene_road_meadow": ((2816, 420), (146, 165, 116), (156, 168, 110), ((0.9, 22), (2.3, 9))),
}


def meadow(key: str) -> None:
    import numpy as np
    (w, h), top, bottom, waves = MEADOWS[key]
    x = np.linspace(0, 2 * np.pi, w)
    edge = 40 + sum(a * (1 + np.sin(f * x + i * 1.7)) for i, (f, a) in enumerate(waves))
    y = np.arange(h)[:, None]
    t = (np.linspace(0, 1, h)[:, None, None]) ** 0.9
    rgb = np.array(top, float) * (1 - t) + np.array(bottom, float) * t
    rgb = np.repeat(rgb, w, axis=1)
    rng = np.random.default_rng(11)
    grain = np.asarray(Image.fromarray(rng.normal(0, 2.0, (h // 2, w // 2)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = rgb + grain[..., None]
    below = y - edge[None, :]
    rgb = rgb * np.where((below >= 0) & (below < 5), 0.93, 1.0)[..., None]  # the cut edge, a shade darker
    alpha = np.clip(below + 1, 0, 1) * 255
    out = np.dstack([np.clip(rgb, 0, 255), alpha]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    if args[0] == "sheet":
        sheet(args[1:] or list(PARTS), redo_art.REDO / "_scene_sheet.jpg")
        return
    if args[0] == "meadow":
        for key in args[1:] or list(MEADOWS):
            meadow(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
        return
    if args[0] == "sky":
        for key in args[1:] or list(SKIES):
            sky(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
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
    generate(keys, seeds, first, "--ref" in args)


if __name__ == "__main__":
    main()
