#!/usr/bin/env python3
"""Copy the game's art into the Unity project. Unity can't import WebP, so every file in
src/assets/art/ becomes a PNG (backgrounds: JPG) in unity/Assets/Resources/Art/, keyed like the web version
(`mon_mossling@2x.webp` -> `mon_mossling@2x.png`). The copies are generated, not committed (git-ignored): run this after
cloning and after `prepare_art.py`. Unity's import rules (pixels per unit from the @2x suffix, pivots) live in
unity/Assets/Editor/ArtImport.cs; unity/Assets/Resources/Art/index.json lists what exists for the game.

Sprites (everything but backgrounds) sit in the top-left corner of a power-of-two canvas: the web build only compresses
mipmapped textures with power-of-two sides (otherwise they stay raw RGBA, 4-16x bigger). index.json keeps each picture's
own size (w, h), and ArtImport cuts the sprite back out of the canvas at that size.

Only the keys on the keep list (scripts/unity_art_keep.txt, the pictures the mask climb can ask for) are copied;
copies of anything else are removed, with their .meta. A new picture must be added there, or it never reaches the game
(this script names every source it skips). A key on the list with no source is an error.

  python scripts/unity_art.py            # everything that changed
  python scripts/unity_art.py --force    # everything
"""
import json
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "src" / "assets" / "art"
OUT = ROOT / "unity" / "Assets" / "Resources" / "Art"
KEEP = Path(__file__).resolve().parent / "unity_art_keep.txt"


def keep_list() -> set[str]:
    """The keys on the keep list: one a line, `#` starts a comment."""
    keys = set()
    for line in KEEP.read_text(encoding="utf-8").splitlines():
        key = line.split("#", 1)[0].strip()
        if key:
            keys.add(key)
    return keys


def pow2(n: int) -> int:
    """The smallest power of two >= n."""
    p = 1
    while p < n:
        p *= 2
    return p


def main() -> None:
    force = "--force" in sys.argv
    OUT.mkdir(parents=True, exist_ok=True)
    best: dict[str, Path] = {}
    for f in sorted(SRC.glob("*.webp")):
        name = f.stem
        key, _, res = name.partition("@")
        # Both sizes of one key: the sharper file wins.
        if key not in best or "@" in name:
            best[key] = f
    keep = keep_list()
    missing = sorted(keep - best.keys())
    if missing:
        sys.exit(f"ERROR: on {KEEP.name} but no picture in {SRC.relative_to(ROOT)}: {', '.join(missing)}")
    skipped = sorted(best.keys() - keep)
    if skipped:
        print(f"NOT COPIED (not on {KEEP.name}; add a key there to put it in the game): {', '.join(skipped)}")
    best = {k: f for k, f in best.items() if k in keep}
    # The index goes first: Unity's importer (ArtImport.cs) reads each key's resolution from it.
    index = {}
    for key, f in sorted(best.items()):
        w, h = Image.open(f).size
        index[key] = {"res": 2 if "@2x" in f.stem else 1, "w": w, "h": h}
    (OUT / "index.json").write_text(json.dumps(index, indent=1), encoding="utf-8")
    written = 0
    for key, f in sorted(best.items()):
        # Flat sheets with hard edges, and the second one is data, not a picture: no JPG for those.
        flat = key.startswith("bg_road_village")
        ext = ".jpg" if key.startswith("bg_") and not flat else ".png"
        out = OUT / f"{key}{ext}"
        if force or not out.exists() or out.stat().st_mtime < f.stat().st_mtime:
            im = Image.open(f)
            if ext == ".jpg":
                im.convert("RGB").save(out, "JPEG", **({"quality": 95, "subsampling": 0} if key.startswith("bg_climb_town") else {"quality": 88}))
            elif flat:
                im.convert("RGB").save(out, "PNG", optimize=True)
            else:
                im = im.convert("RGBA")
                canvas = Image.new("RGBA", (pow2(im.width), pow2(im.height)), (0, 0, 0, 0))
                canvas.paste(im, (0, 0))
                canvas.save(out, "PNG", optimize=True)
            written += 1
        # Unity finds a picture by its name alone: never two of one name.
        other = out.with_suffix(".png" if ext == ".jpg" else ".jpg")
        for old in (other, other.with_suffix(other.suffix + ".meta")):
            if old.exists():
                old.unlink()
    # Stale copies of art that was removed.
    for old in OUT.glob("*.*"):
        if old.suffix in (".png", ".jpg") and old.stem not in best:
            old.unlink()
            meta = old.with_suffix(old.suffix + ".meta")
            if meta.exists():
                meta.unlink()
    print(f"{written} written, {len(index)} keys in {OUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
