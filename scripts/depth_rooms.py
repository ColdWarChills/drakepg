#!/usr/bin/env python3
"""Room backgrounds with more depth (the designer's ask, 2026-11-30: "I'd like more depth in these"), on the PC's
ComfyUI + Qwen-Image 2.1 like scripts/redo_art.py, in the same paper-cut look: more paper layers from dark and near
to pale and far, misty air between them, a way leading back into the scene, framing cut-outs at the edges. The floor
strip at the bottom (where the game's characters walk) stays open.

Tries go to art/redo/<key>/<key>_d<seed>.png (+ .txt); picking one is `pick <key>:<seed>` (copies it to
art/raw/<key>.png, runs prepare_art.py and unity_art.py).

  python scripts/depth_rooms.py bg_briar_wall --seeds 4 [--first 7100]   # tries
  python scripts/depth_rooms.py --rest --seeds 6                          # every other room, its old subject
  python scripts/depth_rooms.py sheet bg_briar_wall [...]                 # contact sheet -> art/redo/_depth_sheet.png
  python scripts/depth_rooms.py pick bg_briar_wall:7101
  python scripts/depth_rooms.py --dry bg_briar_wall
"""
import json
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import redo_art  # noqa: E402
from art_tests import write_notes  # noqa: E402
from hero_edits import on_white  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = redo_art.ROOT
REDO = redo_art.REDO
FIRST_SEED = 7100

DEPTH_STYLE = (
    "Made as a deep layered paper-cut diorama: every hill, tree, rock, building and cloud is cut from matte coloured "
    "card paper and stacked in many flat layers, from big, darker cut-outs close to the viewer to small, pale shapes "
    "far away. Soft shadows between the layers. The layers grow paler, bluer and softer with distance, with misty air "
    "between them, so the scene reads deep. Close to the viewer, darker plants, rocks or branches frame the left and "
    "right edges, cut off by the picture edge. Flat colours with a fine paper grain, clean cut edges, no outlines, big "
    "simple shapes with few small details. A soft, muted palette and gentle light, no vignette. The scene fills the "
    "whole picture edge to edge, the ground reaching the bottom edge, no white or blank paper, no border. Side-on view "
    "at eye level. No characters, no people, no animals, no text, no letters, no UI."
)
FLOOR = ("The bottom quarter of the image is open, level ground running across the full width, painted in the same "
         "paper style as the rest (never a plain flat strip of colour), with nothing standing on it.")

# The five rooms whose pictures don't fit the game (PLANS "art redo, rooms first"): new subjects. Positions are what
# the game needs; exits that sit at a drawn doorway get their x moved to the picked picture.
ROOMS = {
    "bg_brindlemoor": (
        "The market square of a small walled market town on a sunny day, seen from the open square. Half-timbered "
        "houses with steep brown and red roofs, a market stall with a striped awning, lanterns. On the left side an "
        "open stone archway leads into a narrow lane that runs back between the houses toward a tall, round, ancient "
        "grey stone tower rising far behind the roofs. On the right side a sturdy grey stone town wall with a big "
        "arched wooden gate in it, snowy mountains far beyond the wall. Green forested hills and a blue sky with paper "
        "clouds in the far distance. The bottom quarter of the image is an open cobbled square running across the "
        "full width, painted stone by stone, with nothing standing on it."),
    "bg_briar_wall": (
        "A dark forest clearing at dusk in front of a huge wall of black thorny brambles that fills the right half of "
        "the picture, a few pale animal skulls caught in the thorns. At the right edge, at ground level, a low tunnel "
        "is cut through the bramble wall where the forest path goes on into darkness. Tall old trees with dark green "
        "canopies on the left, layers of forest fading into blue mist behind, fireflies. " + FLOOR),
    "bg_sunken_causeway": (
        "A wide old flagstone road running straight across a flooded marsh in a thunderstorm. The road's wet, worn "
        "flagstones fill the whole bottom 30% of the picture and run out of the bottom edge, like a road we stand on, "
        "with puddles between the stones; no water, no wall and no road edge in that strip. Beyond the road's far edge "
        "dark floodwater stretches far back, with broken stone arches and ruined pillars of an older sunken road "
        "standing out of the water, reed beds, crooked marsh trees on little islands, layers of misty forest far "
        "behind, sideways rain, a lightning bolt far off in a dark grey sky."),
    "bg_steamvent_caves": (
        "Inside a warm volcanic cave deep in a mountain. The whole picture is the cave: dark rock walls on the left "
        "and right and a low rock ceiling with stalactites across the top, several rock arches one behind the other "
        "going far back into the mountain, hazier with steam the further they are. Glowing orange hot pools and steam "
        "vents in the middle distance, a few red crystals. No sky, no clouds, no trees, no plants anywhere. The bottom "
        "quarter of the image is a level floor of dark rock slabs with cracks, pebbles and a few faintly glowing "
        "embers, painted in the same paper style as the walls (never a plain flat strip), no lava or water on it."),
    "bg_hot_springs": (
        "Inside a dark rock cave deep in a mountain. The whole picture is the cave: dark rock walls on the left and "
        "right and a low rock ceiling with stalactites across the top, the cave going far back in layers of rock, "
        "hazier with steam. A large steaming hot spring pool with turquoise water set back in the middle distance, "
        "smooth warm rocks around it, soft orange light from glowing vents in the back wall, a few red crystals. No "
        "sky, no clouds, no trees, no plants anywhere. The bottom quarter of the image is a level floor of dark rock "
        "slabs with cracks and pebbles, painted in the same paper style as the walls (never a plain flat strip), no "
        "water on it."),
}

# What blocks a closed way (RoomScreen DrawBlocker / DrawBackBlocker), drawn as cut-outs in the rooms' paper look
# instead of shapes: `<key>_d<seed>.png` tries like the rooms, transparent.
PROP_STYLE = (
    "Made in the same paper-cut look as a layered paper diorama: cut from matte coloured card paper in a few stacked "
    "layers, flat colours with a fine paper grain, clean cut edges, no outlines, soft shadows between the paper layers, "
    "big simple shapes with few small details, a soft muted palette and gentle light. Side-on view at eye level. "
    "The whole object visible with empty margin around it. No ground, no shadow, no background, no characters, no text."
)
PROPS = {
    "prop_snowdrift": ((1536, 1024), (
        "A big heap of deep drifted snow blocking a path: soft rounded white humps piled over each other with a "
        "wind-carved overhanging crest on top, pale blue shadows in the folds, a broken dark branch and the tip of a "
        "grey rock poking out. About twice as wide as it is tall, the bottom edge flat.")),
    "prop_snowdrift_tall": ((1024, 1536), (
        "A tall bank of deep drifted snow piled high as if against a cliff: soft rounded white humps stacked over each "
        "other up to a wind-carved overhanging crest, pale blue shadows in the folds, a broken dark branch sticking "
        "out. About twice as tall as it is wide, the bottom edge flat.")),
    "prop_barricade": ((1280, 1280), (
        "A rough wooden barricade blocking a road, seen from the front: three thick upright posts with sharpened tops, "
        "weathered brown planks nailed across them at slight angles, rope lashings, a couple of iron nails and a "
        "crossed brace. About as wide as it is tall, the bottom edge flat.")),
}


def subject(key: str) -> str:
    if key in ROOMS:
        return ROOMS[key]
    prompts = redo_art.old_prompts()
    if key in redo_art.NEW:
        return redo_art.NEW[key][1]
    if key in redo_art.FIXES:
        return redo_art.FIXES[key]
    return redo_art.subject_of(key, prompts[key][1])[0]


def prompt(key: str) -> str:
    if key in PROPS:
        return f"{RGBA_OPEN} {PROPS[key][1]} {PROP_STYLE} {RGBA_CLOSE}"
    return f"A wide 16:9 background for a 2D side-view fantasy RPG. {subject(key)} {DEPTH_STYLE} {redo_art.BG_REF}"


def room_keys() -> list[str]:
    rooms = json.loads((ROOT / "unity" / "Assets" / "Resources" / "Data" / "game.json").read_text(encoding="utf-8"))
    keys = []
    for r in rooms["rooms"]:
        bg = r["background"] if isinstance(r["background"], list) else [r["background"]]
        if bg[0] not in keys:
            keys.append(bg[0])
    return keys


def generate(keys: list[str], seeds: int, first: int) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    ref = comfy.upload("drakepg_redo_bg.png", on_white(redo_art.STYLE / "bg.png"))
    for i in range(seeds):
        for key in keys:
            seed = first + i
            out = REDO / key / f"{key}_d{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            size, refs = (PROPS[key][0], []) if key in PROPS else ((2048, 1152), [ref])
            try:
                out.write_bytes(comfy.generate(prompt(key), refs, size, seed, 30))
            except RuntimeError as e:
                print(f"  ComfyUI error: {e}", flush=True)
                continue
            write_notes(out.with_suffix(".txt"), comfy.last_graph)


def sheet(keys: list[str], out: Path, cols: int = 4, width: int = 480) -> None:
    tries = [(k, p) for k in keys for p in sorted((REDO / k).glob(f"{k}_d*.png"))]
    h = width * 9 // 16
    rows = (len(tries) + cols - 1) // cols
    img = Image.new("RGB", (cols * (width + 6) + 6, rows * (h + 28) + 6), (30, 28, 34))
    draw = ImageDraw.Draw(img)
    font = ImageFont.truetype("arialbd.ttf", 16)
    for i, (k, p) in enumerate(tries):
        x, y = 6 + i % cols * (width + 6), 6 + i // cols * (h + 28)
        draw.text((x, y + 2), f"{k[3:]} {p.stem.rsplit('_d', 1)[1]}", fill=(235, 228, 210), font=font)
        img.paste(Image.open(p).convert("RGB").resize((width, h), Image.LANCZOS), (x, y + 24))
    img.save(out, quality=88)
    print(out)


def pick(picks: list[str]) -> None:
    keys = []
    for p in picks:
        key, seed = p.split(":")
        src = REDO / key / f"{key}_d{seed}.png"
        raw = redo_art.RAW / f"{key}.png"
        if raw.exists():
            backup = REDO / key / f"{key}_before_depth.png"
            if not backup.exists():
                shutil.copy(raw, backup)
        shutil.copy(src, raw)
        keys.append(key)
        print(f"{src.relative_to(ROOT)} -> {raw.relative_to(ROOT)}")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), *keys], check=True, cwd=ROOT)
    subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    if args[0] == "sheet":
        sheet(args[1:], REDO / "_depth_sheet.jpg")
        return
    if args[0] == "pick":
        pick(args[1:])
        return
    seeds, first = 4, FIRST_SEED
    if "--seeds" in args:
        seeds = int(args[args.index("--seeds") + 1])
    if "--first" in args:
        first = int(args[args.index("--first") + 1])
    keys = [a for a in args if a.startswith("bg_") or a.startswith("prop_")]
    if "--rest" in args:
        keys = [k for k in room_keys() if k not in ROOMS]
    if "--dry" in args:
        for k in keys:
            print(f"\n{k}\n{prompt(k)}")
        return
    generate(keys, seeds, first)


if __name__ == "__main__":
    main()
