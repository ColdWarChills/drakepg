#!/usr/bin/env python3
"""The book covers in the game: route A of scripts/book_covers.py (each block's own icon stamped on its class's blank
cover, on a plate in the kind's dye; Specials on the purple cover with a gold plate), plus the sealed book's three
states, written where the game loads its UI art: unity/Assets/Resources/Books/ (Game/Ui/BookCovers.cs).

    python scripts/book_covers_game.py [--tries <art/redo/books folder>]

The picks (2026-12-13, the stamped look): covers warrior 4242, mage 4242, rogue 4243, special 4242; the sealed book
is the richer teal one (set B of art/redo/books/sheets/5_sealed_richer.png): rich_sealed 4244, rich_unfolding 5242,
rich_open 5242 (the brown sealed 4242 / unfolding 4244 / open 4244 before). The tries are git-ignored and live on the designer's PC, in the main checkout's
art/redo/books/ (made by scripts/book_covers.py gen). The book list and icons come from this checkout
(src/data/blocks.ts, Resources/UiIcons). Every picture shares one canvas (the tries' common box), so a cover, the sealed
book and its two other states sit on the same spot.
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
BLOCKS_TS = ROOT / "src" / "data" / "blocks.ts"
ICONS = ROOT / "unity" / "Assets" / "Resources" / "UiIcons"
DEST = ROOT / "unity" / "Assets" / "Resources" / "Books"
MAIN_TRIES = Path("C:/Users/Epic/Desktop/dragonfab/art/redo/books")
COVERS = {"warrior": 4242, "mage": 4242, "rogue": 4243, "special": 4242}
# The sealed book's states: the name in the game, then the tries' folder and seed.
STATES = {"sealed": ("rich_sealed", 4244), "unfolding": ("rich_unfolding", 5242), "open": ("rich_open", 5242)}
# The tries' common box on their 896 x 1152 canvas (every try fits inside), and the height written for the game: 2x of
# the pick screen's 220 px.
BOX = (72, 60, 832, 1092)
HEIGHT = 440
# Specials have no dye in blocks.ts: a gold plate, so the rich cover reads as a Special on every shelf.
SPECIAL_DYE = "ffc94a"


def books() -> list[dict]:
    """Every kind (with its dye) and Special of each class in blocks.ts."""
    src = BLOCKS_TS.read_text(encoding="utf-8")
    out = []
    for cls in ("warrior", "mage", "rogue"):
        start = src.index(f"{cls}: {{", src.index("classes:"))
        part = src[start: src.index("start:", start)]
        kinds_end = part.index("specials:")
        weapons_at = part.index("weapons:")
        for m in re.finditer(r"\{ id: '(\w+)', name: '([^']+)'[^}]*?icon: '(\w+)'(?:, dye: 0x([0-9a-f]{6}))?", part):
            if m.start() > weapons_at:
                continue
            out.append({"id": m[1], "name": m[2], "icon": m[3], "cls": cls, "special": m.start() > kinds_end, "dye": m[4]})
    return out


def plate_box(cover: Image.Image) -> tuple[int, int, int]:
    """The empty cream plate: the biggest pale, low-saturation blob near the middle. Returns centre x, y, radius."""
    a = np.array(cover.convert("RGBA")).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    pale = (al > 200) & (r > 200) & (g > 185) & (b > 150) & ((r - b) < 70)
    h, w = pale.shape
    ys, xs = np.mgrid[0:h, 0:w]
    ys0, xs0 = np.nonzero(al > 200)
    cy0, cx0 = (ys0.min() + ys0.max()) / 2, (xs0.min() + xs0.max()) / 2
    near = (abs(ys - cy0) < (ys0.max() - ys0.min()) * 0.3) & (abs(xs - cx0) < (xs0.max() - xs0.min()) * 0.3)
    m = pale & near
    yy, xx = np.nonzero(m)
    return int(np.median(xx)), int(np.median(yy)), int(np.sqrt(m.sum() / np.pi))


def stamp(cover: Image.Image, book: dict) -> Image.Image:
    """The book's block icon on a round paper plate in the kind's dye over the cover's empty plate (route A)."""
    cx, cy, rad = plate_box(cover)
    box = cover.getchannel("A").point(lambda v: 255 if v > 200 else 0).getbbox()
    rad = max(rad, int((box[2] - box[0]) * 0.30))
    dye = book["dye"] or SPECIAL_DYE
    col = tuple(int(dye[i:i + 2], 16) for i in (0, 2, 4))
    dark = tuple(int(c * 0.78) for c in col)
    ink = (42, 29, 22, 255)
    ss = 4
    layer = Image.new("RGBA", (cover.width * ss, cover.height * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    R, X, Y = rad * ss, cx * ss, cy * ss
    line = max(2, int(rad * 0.075)) * ss
    d.ellipse((X - R, Y - R, X + R, Y + R), fill=ink)
    d.ellipse((X - R + line, Y - R + line, X + R - line, Y + R - line), fill=dark + (255,))
    inner = R - line - int(rad * 0.07) * ss
    d.ellipse((X - inner, Y - inner, X + inner, Y + inner), fill=col + (255,))
    out = cover.copy()
    out.alpha_composite(layer.resize(cover.size, Image.LANCZOS))
    icon = Image.open(ICONS / f"{book['icon']}.png").convert("RGBA")
    size = int(rad * 1.55)
    out.alpha_composite(icon.resize((size, size), Image.LANCZOS), (cx - size // 2, cy - size // 2))
    return out


def for_game(img: Image.Image) -> Image.Image:
    img = img.crop(BOX)
    return img.resize((round(img.width * HEIGHT / img.height), HEIGHT), Image.LANCZOS)


def main() -> None:
    tries = MAIN_TRIES
    if "--tries" in sys.argv:
        tries = Path(sys.argv[sys.argv.index("--tries") + 1])
    DEST.mkdir(parents=True, exist_ok=True)
    try_of = lambda key, seed: Image.open(tries / key / f"{key}_s{seed}.png").convert("RGBA")
    for key, (folder, seed) in STATES.items():
        for_game(try_of(folder, seed)).save(DEST / f"book_{key}.png", optimize=True)
        print("book_" + key)
    covers = {k: try_of(k, s) for k, s in COVERS.items()}
    for b in books():
        shelf = "special" if b["special"] else b["cls"]
        for_game(stamp(covers[shelf], b)).save(DEST / f"book_{b['id']}.png", optimize=True)
        print("book_" + b["id"], shelf, b["icon"], b["dye"])


if __name__ == "__main__":
    main()
