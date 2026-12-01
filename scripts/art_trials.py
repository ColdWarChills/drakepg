#!/usr/bin/env python3
"""Art trials to rate, to find the look the designer wants (his ask, 2026-12-01: "make huge amount of bgs I will rate
them in 12 hours. don't stop making, start making couple of weapons and armour sets to check. we will rate them and
then try to calibrate what we like/want").

Every room's picture in several looks, and a few weapons and two armour sets in several looks, on the PC's ComfyUI
(Qwen-Image 2.1). Rounds: the gear once, then every room in every look (room by room, so a cut-short round still
compares looks), then again with the next seed, until the time is up.

Out: art/redo/_rate/<group>/<name>.png, a thumbnail in art/redo/_rate/thumbs/<name>.jpg and one JSON line per picture
in art/redo/_rate/manifest.jsonl. scripts/rate_art.py shows them on a page for rating (the look is hidden there).

  python scripts/art_trials.py --hours 12      # rounds until the time is up
  python scripts/art_trials.py --dry           # print one prompt per look
"""
import json
import sys
import time
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import depth_rooms  # noqa: E402
import redo_art  # noqa: E402
from hero_edits import on_white  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = redo_art.ROOT
OUT = redo_art.REDO / "_rate"
FIRST_SEED = 8000
NO_PEOPLE = "Side-on view at eye level. No characters, no people, no animals, no text, no letters, no UI."
FLOOR = ("The bottom quarter of the image is open, level ground running across the full width, right down to the "
         "bottom edge, with nothing standing on it.")

# Room looks. (style, uses the game's background as a style reference)
ROOM_LOOKS = {
    # Tonight's look (the five new rooms).
    "deep": (depth_rooms.DEPTH_STYLE, True),
    # The game's look before tonight (round 15).
    "flat": (redo_art.BG_STYLE, True),
    "deep_colour": (
        "Made as a deep layered paper-cut diorama in rich, saturated colours: every hill, tree, rock, building and "
        "cloud is cut from matte coloured card paper and stacked in many flat layers, dark and strongly coloured close "
        "to the viewer, lighter and bluer far away, with soft shadows between the layers. Where the scene has a sky it "
        "is a clear, deep colour with cut-paper clouds, never blank white paper. Warm, bright light and strong "
        "contrast between near and far. Flat colours with a fine paper grain, clean cut edges, no outlines, big simple "
        "shapes. The scene fills the whole picture edge to edge, no border. " + NO_PEOPLE, True),
    "moody": (
        "Made as a deep layered paper-cut diorama with dramatic light: cut from matte coloured card paper in many "
        "stacked layers, a low warm sun or cold moonlight raking across the scene, long deep shadows, glowing edges "
        "where the light catches the paper, rich darker colours and a strong mood, mist between the far layers. Flat "
        "colours with a fine paper grain, clean cut edges, no outlines, big simple shapes. The scene fills the whole "
        "picture edge to edge, no border. " + NO_PEOPLE, True),
    "close": (
        "Made as a deep layered paper-cut diorama seen from close up: big dark foreground cut-outs (branches, leaves, "
        "rocks or the scene's own things) frame the top corners and both sides, the middle ground fills most of the "
        "picture, the far distance is small and pale through a gap. Rich colours, soft shadows between the layers, "
        "flat colours with a fine paper grain, clean cut edges, no outlines. The scene fills the whole picture edge to "
        "edge, no border. " + NO_PEOPLE, True),
    "painted": (
        "Painted as a hand-painted gouache background for an animated fantasy film: soft visible brush strokes, warm "
        "saturated colours, hazy blue atmospheric distance, soft natural light, rich but readable shapes with some "
        "texture and detail, a calm storybook feel. The scene fills the whole picture edge to edge, no border. "
        + NO_PEOPLE, False),
}

# Gear looks. (style, reference picture or None)
GEAR_LOOKS = {
    # The game's item look (round 15): outlines and cel shadows.
    "cel": ("Drawn in a clean 2D cartoon game-item style: clean thin dark outlines, flat colours with hard-edged cel "
            "shadows, matte surfaces with no glossy shine, a warm golden rim light, simple readable shapes and minimal "
            "detail, muted warm colours.", None),
    # Matching the rooms: a paper cut-out.
    "paper": ("Made as a paper cut-out like a layered paper diorama: cut from matte coloured card paper in a few "
              "stacked layers, flat colours with a fine paper grain, clean cut edges, no outlines, soft shadows "
              "between the paper layers, big simple shapes with few small details.", None),
    # From round 2 (8001): round 1's "paper" came out close to "cel" without the lines.
    "cutout": ("Made as a craft-paper cut-out: every part is a separate piece cut from thick matte coloured card and "
               "laid on top of the others, with a thin pale cut edge around every piece and a small soft shadow under "
               "each layer, flat colours with no painted shading and no shine, a visible fine paper grain, no outlines, "
               "big simple shapes.", None),
    "painted": ("Painted in a detailed hand-painted fantasy game style: rich colours, soft painted shading with gentle "
                "highlights on metal, fine material detail (wood grain, leather stitching, worn steel), a warm rim "
                "light, a crisp readable silhouette.", None),
}
WPN_FRAME = redo_art.WPN_FRAME
ICON_FRAME = redo_art.ICON_FRAME

WEAPONS = ["wpn_iron_sword", "wpn_oak_staff", "wpn_hunting_knife", "wpn_thornheart_blade", "wpn_thunderhead_maul"]

# Two of the area sets (src/data/sets.ts), every piece as an item, and the set worn by the hero.
SETS = {
    "thornwarden": {
        "helm": "A helm grown from dark bark and bramble, thorny vines woven over the crown, a few small green leaves",
        "gloves": "A pair of gloves made of bark plates and bramble, with thorny knuckles",
        "leggings": "A pair of leg guards made of bark plates laced together with bramble vines",
        "boots": "A pair of boots of dark bark and leather with green roots wound around them as laces",
        "ring": "A ring made of a living thorn vine with one tiny green bud",
    },
    "stormwatch": {
        "helm": "A helm of blue-dyed oiled hide and copper plates with a small copper lightning-bolt crest",
        "gloves": "A pair of oiled blue hide gloves with copper studs on the knuckles",
        "leggings": "A pair of oiled blue hide leg guards with copper plates at the knees",
        "boots": "A pair of tall blue hide boots with copper buckles",
        "amulet": "An amulet: a shimmering blue storm scale on a copper chain",
    },
}
# Round 1 (8000) asked for the helm in passing and got none: from 8001 it is named first and must cover the hair.
WORN = {
    "thornwarden": ("a full helm grown from dark bark and bramble that covers the top of his head and most of his hair, gloves of bark plates with thorny knuckles, "
                    "bark-plate leg guards laced with bramble over his trousers and bark boots with green roots as laces"),
    "stormwatch": ("a full helm of blue-dyed hide and copper plates with a small copper lightning crest that covers the "
                   "top of his head and most of his hair, blue "
                   "hide gloves with copper studs, blue hide leg guards with copper knee plates over his trousers and "
                   "tall blue hide boots with copper buckles"),
}


def room_list() -> list[tuple[str, str]]:
    """(background key, room name) for every room picture, in story order."""
    data = json.loads((ROOT / "unity" / "Assets" / "Resources" / "Data" / "game.json").read_text(encoding="utf-8"))
    rooms = []
    for r in data["rooms"]:
        bg = r["background"] if isinstance(r["background"], list) else [r["background"]]
        if bg[0] not in [k for k, _ in rooms]:
            rooms.append((bg[0], r["name"]))
    return rooms


def room_prompt(key: str, look: str) -> tuple[str, list[str]]:
    style, ref = ROOM_LOOKS[look]
    subject = depth_rooms.subject(key)
    floor = "" if "bottom" in subject else " " + FLOOR
    text = f"A wide 16:9 background for a 2D side-view fantasy RPG. {subject}{floor} {style}"
    return (f"{text} {redo_art.BG_REF}", ["bg"]) if ref else (text, [])


def weapon_subject(key: str) -> str:
    if key in redo_art.NEW:
        return redo_art.NEW[key][1]
    return redo_art.subject_of(key, redo_art.old_prompts()[key][1])[0]


def gear_jobs(seed: int) -> list[dict]:
    jobs = []
    for key in WEAPONS:
        for look, (style, _) in GEAR_LOOKS.items():
            jobs.append(dict(group="weapons", key=key, name=key[4:].replace("_", " ").title(), look=look, seed=seed,
                             size=(864, 1536), refs=[],
                             prompt=f"{RGBA_OPEN} {weapon_subject(key)} {style} {WPN_FRAME} {RGBA_CLOSE}"))
    for set_id, pieces in SETS.items():
        for piece, subject in pieces.items():
            for look, (style, _) in GEAR_LOOKS.items():
                jobs.append(dict(group="armour", key=f"{set_id}_{piece}", name=f"{set_id.title()} {piece}", look=look,
                                 seed=seed, size=(1024, 1024), refs=[],
                                 prompt=f"{RGBA_OPEN} {subject}, shown alone as a game item. {style} {ICON_FRAME} {RGBA_CLOSE}"))
    for set_id, worn in WORN.items():
        text = (f"{RGBA_OPEN} Edit <image1>. Change only the clothing: the hero now also wears {worn}. Keep everything "
                "else exactly the same: the same young hero with messy dark brown hair, the same face, body, pose and "
                "proportions, both empty fists in exactly the same place, the same flat art style with hard-edged "
                f"shadows, thin dark lines and a warm golden rim light. No weapon anywhere. No ground, no shadow, no text. "
                f"{RGBA_CLOSE}")
        jobs.append(dict(group="worn", key=f"worn_{set_id}", name=f"{set_id.title()} set worn", look="hero", seed=seed,
                         size=None, refs=["hero"], prompt=text))
    return jobs


def room_jobs(seed: int) -> list[dict]:
    jobs = []
    for key, name in room_list():
        for look in ROOM_LOOKS:
            prompt, refs = room_prompt(key, look)
            jobs.append(dict(group="rooms", key=key, name=name, look=look, seed=seed, size=(2048, 1152), refs=refs,
                             prompt=prompt))
    return jobs


def thumb(src: Path, dst: Path, width: int = 640) -> None:
    img = Image.open(src)
    # A cut-out, not a full picture (those come out RGBA too, with a few pixels of alpha noise).
    if img.mode == "RGBA" and sum(img.getchannel("A").histogram()[:10]) > img.width * img.height // 20:
        a = img.getchannel("A").point(lambda v: 0 if v < 10 else v)
        img.putalpha(a)
        box = a.getbbox()
        if box:
            img = img.crop(box)
        pad = max(img.size) // 12
        bg = Image.new("RGBA", (img.width + 2 * pad, img.height + 2 * pad), (74, 78, 92, 255))
        bg.alpha_composite(img, (pad, pad))
        img = bg
    img = img.convert("RGB")
    s = width / max(img.size)
    img.resize((max(1, int(img.width * s)), max(1, int(img.height * s))), Image.LANCZOS).save(dst, quality=84)


def run(hours: float) -> None:
    end = time.time() + hours * 3600
    comfy = Comfy("http://127.0.0.1:8188")
    for _ in range(60):
        try:
            comfy.check()
            break
        except Exception:  # noqa: BLE001 (ComfyUI still starting)
            time.sleep(10)
    uploaded = {"bg": comfy.upload("drakepg_redo_bg.png", on_white(redo_art.STYLE / "bg.png")),
                "hero": comfy.upload("drakepg_redo_hero_base.png", on_white(redo_art.HERO_BASE))}
    (OUT / "thumbs").mkdir(parents=True, exist_ok=True)
    manifest = OUT / "manifest.jsonl"
    done = 0
    r = 0
    while time.time() < end:
        seed = FIRST_SEED + r
        for job in gear_jobs(seed) + room_jobs(seed):
            if time.time() >= end:
                break
            name = f"{job['key']}_{job['look']}_{seed}"
            out = OUT / job["group"] / f"{name}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            try:
                out.write_bytes(comfy.generate(job["prompt"], [uploaded[x] for x in job["refs"]], job["size"], seed, 30))
            except Exception as e:  # noqa: BLE001 (one failed picture must not stop the night)
                print(f"  failed {name}: {e}", flush=True)
                time.sleep(20)
                continue
            thumb(out, OUT / "thumbs" / f"{name}.jpg")
            line = {k: job[k] for k in ("group", "key", "name", "look", "seed")}
            line.update(file=f"{job['group']}/{name}.png", thumb=f"thumbs/{name}.jpg", made=time.strftime("%H:%M"))
            with manifest.open("a", encoding="utf-8") as f:
                f.write(json.dumps(line) + "\n")
            done += 1
            print(f"{done} {name}", flush=True)
        r += 1
    print(f"time up: {done} pictures", flush=True)


def main() -> None:
    args = sys.argv[1:]
    if "--dry" in args:
        for look in ROOM_LOOKS:
            print(f"\n[room {look}]", room_prompt("bg_fallen_oak", look)[0])
        for j in gear_jobs(FIRST_SEED)[:3] + gear_jobs(FIRST_SEED)[15:18] + gear_jobs(FIRST_SEED)[-1:]:
            print(f"\n[{j['group']} {j['look']}]", j["prompt"])
        print(f"\n{len(room_jobs(FIRST_SEED))} room pictures and {len(gear_jobs(FIRST_SEED))} gear pictures a round")
        return
    hours = float(args[args.index("--hours") + 1]) if "--hours" in args else 12
    run(hours)


if __name__ == "__main__":
    main()
