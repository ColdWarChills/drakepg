#!/usr/bin/env python3
"""Books as things the player collects: tries for the sealed book, the shelf covers and the rogue's short bow
(docs/PLANS.md, "Books and weapons as the collection"), drawn by Qwen-Image through ComfyUI, plus route A of the
covers: each book's own block icon stamped on its shelf's blank cover, on a plate in the kind's dye.

Tries only: everything goes to art/redo/books/ (git-ignored, this PC), nothing into unity/Assets or src/assets.

    python scripts/book_covers.py gen sealed --seeds 3        # Qwen tries (keys: see PROMPTS); edits need --base
    python scripts/book_covers.py gen open --base sealed:4242 # an edit of a picked try, same canvas
    python scripts/book_covers.py stamp warrior:4242 mage:4242 rogue:4242 special:4242   # route A, all 23 books
    python scripts/book_covers.py sheet                       # the labelled sheets for the review page

The book list and the icons come from the unity-port worktree (src/data/blocks.ts, Resources/UiIcons).
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_tests import write_notes  # noqa: E402
from hero_edits import on_white  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
GAME = ROOT / ".claude" / "worktrees" / "unity-port"
BLOCKS_TS = GAME / "src" / "data" / "blocks.ts"
ICONS = GAME / "unity" / "Assets" / "Resources" / "UiIcons"
OUT = ROOT / "art" / "redo" / "books"
FIRST_SEED = 4242
BOOK_SIZE = (896, 1152)

PAPER = (
    "Made of flat cut paper like a sticker: every part is a flat piece of matte coloured card with crisp clean "
    "scissor-cut edges, flat solid colours with at most one flat darker shade per piece, a thin dark brown outline, "
    "and one thick clean white paper rim running around the outside of the whole object like a die-cut sticker. "
    "Simple bold shapes, very little detail, readable when small. No grain, no texture, no gradient, no glow, no "
    "shine, no cast shadow, no letters, no words, no runes, no numbers, no background."
)
FRAME = "Seen straight from the front, upright, centered, the whole object visible with an empty margin around it."

# key: (base key to edit or None, prompt body). An edit keeps the canvas and the object of its base.
PROMPTS = {
    "sealed": (None,
        "One thick storybook, closed and standing upright, seen from the front and a little from the right so the "
        "thick block of cream page edges shows as a strip along the right side and the rounded spine on the left. "
        "A plain dusty brown cover with thin darker paper corners. A wide band of folded cream paper is wrapped "
        "around the middle of the book and hides the centre of the cover; a dark red paper ribbon crosses over it "
        "and one round dark red wax seal holds it shut, with nothing pressed into the seal. Nothing tells which "
        "book it is."),
    "unfolding": ("sealed",
        "Edit <image1>. The same wrapped book, now half unwrapped: the wax seal is broken in two, the red ribbon "
        "hangs loose, and the cream paper band is unfolding: its flaps fold open to the left and right, so the "
        "middle of the brown cover starts to show between them. Keep the same book, size, place, "
        "colours, outline and white rim. No letters, no symbols."),
    "open": ("sealed",
        "Edit <image1>. The cream paper band, the ribbon and the seal are gone: only the book itself is left, at "
        "exactly the same size, place and angle, with the same page edges and spine. The plain brown cover with its "
        "thin darker paper corners, and in the middle of the cover one empty round plate of plain cream "
        "paper with a thin raised rim, nothing on it. Keep the same outline and the thick white rim. No letters, "
        "no symbols, no emblem."),
    # Route A: one blank cover per shelf, edits of the open book so all share its canvas and plate.
    "warrior": ("open",
        "Edit <image1>. The same book, same size, same shape, same empty round plate in the middle. Make it a "
        "warrior's book: a deep red cover with plain iron grey paper corners and one iron grey band across the "
        "spine. The round plate stays plain cream and empty. No letters, no symbols."),
    "mage": ("open",
        "Edit <image1>. The same book, same size, same shape, same empty round plate in the middle. Make it a "
        "mage's book: a deep blue cover with small pale gold paper corners shaped like little crescent moons. The "
        "round plate stays plain cream and empty. No letters, no symbols."),
    "rogue": ("open",
        "Edit <image1>. The same book, same size, same shape, same empty round plate in the middle. Make it a "
        "rogue's book: a dark green cover with a brown leather strap running across it from top to bottom, "
        "passing beside the plate, and dark brown paper corners. The round plate stays plain cream and empty. "
        "No letters, no symbols."),
    "special": ("open",
        "Edit <image1>. The same book, same size, same shape, same empty round plate in the middle. Make it a rare "
        "precious book: a rich purple cover with ornate gold paper corners, a gold band on the spine and a ring "
        "of small gold paper points around the plate like a sun. The round plate stays plain cream and empty. No "
        "letters, no symbols."),
    # Route B: whole covers drawn by Qwen, emblem included.
    "b_fire": ("open",
        "Edit <image1>. The same book, same size, same shape. Make it a fire book: a warm orange red cover, and on "
        "the round plate in the middle a big bold flame cut from layered orange, yellow and red paper. Keep the "
        "outline and the white rim. No letters."),
    "b_strike": ("open",
        "Edit <image1>. The same book, same size, same shape. Make it a book of heavy blows: a burnt orange cover "
        "with iron grey corners, and on the round plate in the middle a bold war hammer cut from grey and brown "
        "paper with three short paper impact marks. Keep the outline and the white rim. No letters."),
    "b_poison": ("open",
        "Edit <image1>. The same book, same size, same shape. Make it a poison book: a dark green cover, and on the "
        "round plate in the middle a bold lime green paper drop of poison with a small cut paper dagger beside "
        "it. Keep the outline and the white rim. No letters."),
    # A richer sealed book (round 2): the same three states, one object, more character.
    "rich_sealed": (None,
        "One thick storybook, closed and standing upright, seen from the front and a little from the right so the "
        "thick block of cream page edges shows as a strip along the right side and the rounded spine on the left. "
        "A deep teal cover with small bright gold paper corners and a thin gold band at the top and bottom of the "
        "spine. A wide band of folded cream paper with a thin gold edge is wrapped around the middle of the book "
        "and hides the centre of the cover; a dark red paper ribbon crosses over it, tied in a small bow at one "
        "side, and one big round dark red wax seal with a thin gold rim holds it shut, with nothing pressed into "
        "the seal. Nothing tells which book it is."),
    "rich_unfolding": ("rich_sealed",
        "Edit <image1>. The same wrapped book, now half unwrapped: the wax seal is broken in two, the red ribbon "
        "hangs loose, and the cream paper band is unfolding: its flaps fold open to the left and right, so the "
        "middle of the teal cover starts to show between them. Keep the same book, size, place, colours, gold "
        "corners, outline and white rim. No letters, no symbols."),
    "rich_open": ("rich_sealed",
        "Edit <image1>. The cream paper band, the ribbon and the seal are gone: only the book itself is left, at "
        "exactly the same size, place and angle, with the same page edges, spine and gold corners. The teal cover, "
        "and in the middle of the cover one empty round plate of plain cream paper with a thin gold rim, nothing "
        "on it. Keep the same outline and the thick white rim. No letters, no symbols, no emblem."),
    # The rogue's second weapon in the book list: three throwing darts, the object only.
    "darts": (None,
        "Three small medieval throwing darts held together as one game weapon item, slightly fanned out from the "
        "bottom: each dart like a short heavy arrow, a dark iron leaf-shaped point, a thick plain wooden shaft and "
        "two small dark red real bird feathers at the bottom, tied with a thin leather wrap. No brass, no metal "
        "barrel, no plastic, nothing modern. The darts stand vertical, points at the top, flights at the bottom, centered, the whole "
        "group visible with empty margin around it. Drawn in a clean 2D cartoon game-item style: clean thin dark "
        "outlines, flat colours with hard-edged cel shadows, matte surfaces with no glossy shine, a warm golden "
        "rim light, simple readable shapes and minimal detail. No hands, no character, no target, no stand, no "
        "text, no background."),
    # The rogue's possible second weapon: the object only, like the game's weapon art (vertical, no hand).
    "bow": (None,
        "One short hunting bow, a game weapon item: a single curved limb of warm brown wood with a dark leather "
        "wrapped grip in the middle and small pale horn tips, and a thin straight pale bowstring. The bow stands "
        "perfectly vertical, tips at the top and bottom, the wooden limb curving out to the right and the string "
        "running straight down the left side, centered, the whole bow visible with empty margin around it. "
        "Drawn in a clean 2D cartoon game-item style: clean thin dark outlines, flat colours with hard-edged cel "
        "shadows, matte surfaces with no glossy shine, a warm golden rim light, simple readable shapes and minimal "
        "detail. No arrow, no hands, no character, no stand, no text, no background."),
}


def prompt_of(key: str) -> tuple[str, str | None, tuple[int, int] | None]:
    base, body = PROMPTS[key]
    if key in ("bow", "darts"):
        return f"{RGBA_OPEN} {body} {RGBA_CLOSE}", None, (864, 1536)
    if base is None:
        return f"{RGBA_OPEN} {body} {PAPER} {FRAME} {RGBA_CLOSE}", None, BOOK_SIZE
    return f"{RGBA_OPEN} {body} {PAPER} {RGBA_CLOSE}", base, None


def clean_alpha(path: Path) -> None:
    img = np.array(Image.open(path).convert("RGBA"))
    img[img[..., 3] < 10, 3] = 0
    Image.fromarray(img).save(path)


def gen(keys: list[str], seeds: int, first: int, bases: dict[str, str]) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    for key in keys:
        text, base, size = prompt_of(key)
        refs = []
        if base:
            if base not in bases:
                sys.exit(f"{key} edits {base}: give --base {base}:<seed>")
            src = OUT / base / f"{base}_s{bases[base]}.png"
            refs = [comfy.upload(f"drakepg_books_{base}_{bases[base]}.png", on_white(src))]
        (OUT / key).mkdir(parents=True, exist_ok=True)
        for seed in range(first, first + seeds):
            out = OUT / key / f"{key}_s{seed}.png"
            print(f"{key} seed {seed} ...", flush=True)
            out.write_bytes(comfy.generate(text, refs, size, seed, 30))
            clean_alpha(out)
            write_notes(out.with_suffix(".txt"), comfy.last_graph)


# ---------------------------------------------------------------- route A: stamp the block icons on the covers

def books() -> list[dict]:
    """The 23 books in blocks.ts: 16 kinds (with dye) and 7 Specials, by class."""
    src = BLOCKS_TS.read_text(encoding="utf-8")
    out = []
    for cls in ("warrior", "mage", "rogue"):
        start = src.index(f"{cls}: {{", src.index("classes:"))
        part = src[start: src.index("start:", start)]
        kinds_end = part.index("specials:")
        for m in re.finditer(r"\{ id: '(\w+)', name: '([^']+)'[^}]*?icon: '(\w+)'(?:, dye: 0x([0-9a-f]{6}))?", part):
            special = m.start() > kinds_end
            if special and "weapons:" in part[:m.start()]:
                continue
            out.append({"id": m[1], "name": m[2], "icon": m[3], "cls": cls, "special": special,
                        "dye": m[4]})
    return out


def plate_box(cover: Image.Image) -> tuple[int, int, int]:
    """The empty cream plate: the biggest pale, low-saturation blob near the middle. Returns centre x, y, radius."""
    a = np.array(cover.convert("RGBA")).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    pale = (al > 200) & (r > 200) & (g > 185) & (b > 150) & ((r - b) < 70)
    h, w = pale.shape
    # Keep the middle part of the canvas only (the white rim is pale too).
    ys, xs = np.mgrid[0:h, 0:w]
    ys0, xs0 = np.nonzero(al > 200)
    cy0, cx0 = (ys0.min() + ys0.max()) / 2, (xs0.min() + xs0.max()) / 2
    near = (abs(ys - cy0) < (ys0.max() - ys0.min()) * 0.3) & (abs(xs - cx0) < (xs0.max() - xs0.min()) * 0.3)
    m = pale & near
    yy, xx = np.nonzero(m)
    cx, cy = int(np.median(xx)), int(np.median(yy))
    rad = int(np.sqrt(m.sum() / np.pi))
    return cx, cy, rad


def stamp(cover_path: Path, book: dict) -> Image.Image:
    """The book's block icon on a round paper plate in the kind's dye, laid over the cover's empty plate. The plate
    is drawn here (flat dye, a darker inner ring, an ink outline like the UiIcons), at least 30% of the book's width,
    so the icon reads at the end screen's 220 px."""
    cover = Image.open(cover_path).convert("RGBA")
    cx, cy, rad = plate_box(cover)
    box = cover.getchannel("A").point(lambda v: 255 if v > 200 else 0).getbbox()
    rad = max(rad, int((box[2] - box[0]) * 0.30))
    dye = book["dye"] or SPECIAL_DYE[book["cls"]]
    col = tuple(int(dye[i:i + 2], 16) for i in (0, 2, 4))
    dark = tuple(int(c * 0.78) for c in col)
    ink = (42, 29, 22, 255)
    ss = 4  # drawn 4x and scaled down for smooth edges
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
    own = OUT / "icons" / f"{book['icon']}.png"  # round 2's new icons (batch 1); the 23 use the game's UiIcons
    icon = Image.open(own if own.exists() else ICONS / f"{book['icon']}.png").convert("RGBA")
    size = int(rad * 1.55)
    icon = icon.resize((size, size), Image.LANCZOS)
    out.alpha_composite(icon, (cx - size // 2, cy - size // 2))
    return out


# Specials have no dye in blocks.ts: a gold plate, so the rich cover reads as a Special on every shelf.
SPECIAL_DYE = {"warrior": "ffc94a", "mage": "ffc94a", "rogue": "ffc94a"}


def stamp_all(covers: dict[str, str]) -> None:
    dest = OUT / "route_a"
    dest.mkdir(parents=True, exist_ok=True)
    for b in books():
        shelf = "special" if b["special"] else b["cls"]
        src = OUT / shelf / f"{shelf}_s{covers[shelf]}.png"
        stamp(src, b).save(dest / f"book_{b['id']}.png")
        print(b["id"], shelf, b["icon"], b["dye"])


# ---------------------------------------------------------------- round 2: batch 1 of docs/BOOKS_SPEC.md

def batch1_icons() -> dict[str, str]:
    """Six icons in the block icons' own language (scripts/ui_icons.py: 32x32, ink outline 2.4, flat fills, the
    wobble filter), drawn from the cover lines of BOOKS_SPEC batch 1. Iron Skin and Assassinate get new drawings
    because their old skill icons are already Guard's and Ambush's covers."""
    from ui_icons import BLOOD, CREAM, DARK, G, INK, STEEL, WATER

    def drop(x: float, y: float, k: float) -> str:
        return (f'<path d="M{x} {y} C{x + 2.6 * k} {y + 3.6 * k} {x + 3.6 * k} {y + 5.2 * k} {x + 3.6 * k} {y + 6.6 * k} '
                f'C{x + 3.6 * k} {y + 8.6 * k} {x + 2 * k} {y + 10 * k} {x} {y + 10 * k} C{x - 2 * k} {y + 10 * k} '
                f'{x - 3.6 * k} {y + 8.6 * k} {x - 3.6 * k} {y + 6.6 * k} C{x - 3.6 * k} {y + 5.2 * k} {x - 2.6 * k} '
                f'{y + 3.6 * k} {x} {y} Z" fill="{BLOOD}"/>')

    def ribbon(d: str) -> str:
        return (f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="4.6" stroke-linecap="round"/>'
                f'<path d="{d}" fill="none" stroke="{BLOOD}" stroke-width="2.4" stroke-linecap="round"/>')

    rend = (f'<g {G}>' + ribbon("M18 18 C21 21 23 24 27 23") + ribbon("M21.5 13.5 C24.5 16 27 19 30.5 18")
            + ribbon("M14.5 22 C16.5 25.5 18.5 28.5 22.5 29")
            + f'<path d="M9 23 L12 17.5 L13.6 18.6 L16 13.5 L17.6 14.6 L20 9.5 L21.6 10.6 L24 5 L27.6 4.4 L27 8 L12 26 Z" '
              f'fill="{STEEL}"/><path d="M6.5 21.5 L13.5 28" fill="none" stroke-width="2.8"/>'
              f'<path d="M8.5 25.5 L4 30" fill="none" stroke-width="3.4"/></g>')
    iron = (f'<g {G}><path d="M7 6 L12 5 C13 8 19 8 20 5 L25 6 L27 11 V24 C23 28.5 9 28.5 5 24 V11 Z" fill="{STEEL}"/>'
            f'<path d="M5.3 14.5 H26.7 M5.3 20.5 H26.7" fill="none"/>'
            + "".join(f'<circle cx="{x}" cy="{y}" r="1.1" fill="{INK}" stroke="none"/>'
                      for x in (9, 23) for y in (11.5, 17.5, 23.5)) + '</g>')
    hex_ = (f'<g {G}><circle cx="16" cy="17" r="13" fill="#9a7cc8"/>'
            f'<path d="M16 4 L14.3 7.5 L16.8 9.5 M28.8 19 L25 20 L24.3 23.5 M5 23 L8 22 L8.5 25" fill="none" stroke-width="1.6"/>'
            f'<path d="M16 15 C11 7.5 3.5 9 5 14 C6 18 12 18.5 16 17.5 Z" fill="{DARK}"/>'
            f'<path d="M16 15 C21 7.5 28.5 9 27 14 C26 18 20 18.5 16 17.5 Z" fill="{DARK}"/>'
            f'<path d="M16 17.5 C12 19 8.5 23 10.5 25 C12.5 27 15 22.5 16 19.5 Z" fill="{DARK}"/>'
            f'<path d="M16 17.5 C20 19 23.5 23 21.5 25 C19.5 27 17 22.5 16 19.5 Z" fill="{DARK}"/>'
            f'<circle cx="9.5" cy="13.3" r="1.5" fill="{CREAM}" stroke-width="1.2"/>'
            f'<circle cx="22.5" cy="13.3" r="1.5" fill="{CREAM}" stroke-width="1.2"/>'
            f'<ellipse cx="16" cy="18" rx="1.7" ry="5.5" fill="{INK}"/>'
            f'<path d="M15.3 13 C14 10 12.5 9 11 9 M16.7 13 C18 10 19.5 9 21 9" fill="none" stroke-width="1.6"/></g>')
    wave = (f'<g {G}><path d="M1.5 30 C2 22 6 17.5 11.5 16.5 C9.5 20.5 9.5 25.5 13 30 Z" fill="#2f5f9a"/>'
            f'<path d="M4 30 C6 16 13 6 23 6 C28.5 6 31 10 29 13.5 C27.5 16 24 15.5 23.5 13 C23 11 25 10 26 11 '
            f'C21 10 15 14 15 21 C15 24.5 17.5 27.5 21 30 Z" fill="{WATER}"/>'
            f'<path d="M9 30 C9.5 21 13.5 14.5 19 12.5 C16.5 16.5 16 22 19.5 30 Z" fill="#a9dcef"/>'
            f'<path d="M1 30.5 H31" fill="none"/></g>')
    hem = (f'<g {G}><path d="M21.8 9.2 L23.8 11.2 L4.5 28.5 Z" fill="{STEEL}"/>'
           f'<path d="M19.5 7 L26 13.5" fill="none" stroke-width="2.8"/><path d="M25 7.5 L29 3.5" fill="none" stroke-width="3.4"/>'
           + drop(24.5, 15, 1.0) + drop(18.5, 20.5, 0.85) + drop(27, 22, 0.75) + '</g>')
    ass = (f'<g {G}><circle cx="21.5" cy="21.5" r="7" fill="none" stroke="{INK}" stroke-width="6"/>'
           f'<circle cx="21.5" cy="21.5" r="7" fill="none" stroke="#e04848" stroke-width="2.8"/>'
           f'<path d="M8.2 10.8 L10.8 8.2 L21 21 Z" fill="{STEEL}"/>'
           f'<path d="M6.3 11.7 L11.7 6.3" fill="none" stroke-width="2.8"/><path d="M3 3 L7.5 7.5" fill="none" stroke-width="3.4"/></g>')
    return {"bk_rend": rend, "bk_iron_skin": iron, "bk_shadow_hex": hex_, "bk_tidal_wave": wave,
            "bk_hemorrhage": hem, "bk_assassinate": ass}


# Batch 1 as books. The dyes are proposals (none is in blocks.ts yet); Tidal Wave is a Special: gold plate.
BATCH1 = [
    {"id": "rend", "name": "Rend", "icon": "bk_rend", "cls": "warrior", "special": False, "dye": "f6c7b6"},
    {"id": "iron_skin", "name": "Iron Skin", "icon": "bk_iron_skin", "cls": "warrior", "special": False, "dye": "d6a77a"},
    {"id": "shadow_hex", "name": "Shadow Hex", "icon": "bk_shadow_hex", "cls": "mage", "special": False, "dye": "c9b8e8"},
    {"id": "tidal_wave", "name": "Tidal Wave", "icon": "bk_tidal_wave", "cls": "mage", "special": True, "dye": None},
    {"id": "hemorrhage", "name": "Hemorrhage", "icon": "bk_hemorrhage", "cls": "rogue", "special": False, "dye": "e8c8d8"},
    {"id": "assassinate", "name": "Assassinate", "icon": "bk_assassinate", "cls": "rogue", "special": False, "dye": "f2dca0"},
]
# Sunder's plate today (e0554a) sits too close to Strike's (f3a168): candidates, shown on the sheet, data unchanged.
SUNDER_TRIES = {"today": "e0554a", "slate": "8fa3b8", "rose": "e57fa8", "olive": "b9c46a"}


def round2_icons() -> None:
    import tempfile
    from ui_icons import render
    with tempfile.TemporaryDirectory() as t:
        for name, body in batch1_icons().items():
            render(name, body, Path(t), OUT / "icons")


def round2_stamp(covers: dict[str, str]) -> None:
    dest = OUT / "route_a"
    for b in BATCH1:
        shelf = "special" if b["special"] else b["cls"]
        stamp(OUT / shelf / f"{shelf}_s{covers[shelf]}.png", b).save(dest / f"book_{b['id']}.png")
    sunder = next(b for b in books() if b["id"] == "sunder")
    for k, dye in SUNDER_TRIES.items():
        stamp(OUT / "warrior" / f"warrior_s{covers['warrior']}.png", dict(sunder, dye=dye)).save(dest / f"sunder_{k}.png")
    print(dest)


# ---------------------------------------------------------------- sheets

def trim(img: Image.Image) -> Image.Image:
    box = img.getchannel("A").point(lambda v: 255 if v > 10 else 0).getbbox()
    return img.crop(box) if box else img


def font(size: int) -> ImageFont.FreeTypeFont:
    for f in ("C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default()


def fit(img: Image.Image, h: int) -> Image.Image:
    img = trim(img)
    return img.resize((max(1, round(img.width * h / img.height)), h), Image.LANCZOS)


BG = (241, 232, 210)
INK = (42, 29, 22)


def sheet_cells(rows: list[tuple[str, list[tuple[Image.Image, str]]]], h: int, title: str, out: Path,
                cell_w: int | None = None) -> None:
    """rows: (row label, [(picture, label)]). Pictures at height h on the game's cream paper."""
    f, fs = font(30), font(22)
    cw = cell_w or int(h * 0.95) + 20
    width = 260 + cw * max(len(r[1]) for r in rows) + 20
    height = 70 + len(rows) * (h + 60)
    s = Image.new("RGB", (width, height), BG)
    d = ImageDraw.Draw(s)
    d.text((20, 18), title, font=f, fill=INK)
    y = 70
    for label, cells in rows:
        d.text((20, y + h // 2 - 15), label, font=fs, fill=INK)
        for i, (img, lab) in enumerate(cells):
            p = fit(img, h)
            x = 260 + i * cw + (cw - p.width) // 2
            s.paste(p, (x, y), p)
            tw = d.textlength(lab, font=fs)
            d.text((260 + i * cw + (cw - tw) / 2, y + h + 8), lab, font=fs, fill=INK)
        y += h + 60
    s.save(out)
    print(out)


# The picks (key: seed), written after looking at every try at 3x. Used by `sheet`.
PICKS = {"sealed": 4242, "unfolding": 4244, "open": 4244, "bow": 4242, "warrior": 4242, "mage": 4242,
         "rogue": 4243, "special": 4242, "b_fire": 4243, "b_strike": 4243, "b_poison": 4243}
TRIES = (4242, 4243, 4244)
SHEETS = OUT / "sheets"


def on(img: Image.Image, bg=BG) -> Image.Image:
    c = Image.new("RGBA", img.size, bg + (255,))
    c.alpha_composite(img)
    return c


def board(title: str, blocks: list, width: int) -> Image.Image:
    """blocks: ('h', text) a heading, ('row', [(img, label, h, picked)]) pictures side by side at height h."""
    f, fs = font(34), font(22)
    pieces, y = [], 20
    for kind, val in blocks:
        if kind == "h":
            pieces.append(("t", val, y))
            y += 52
        else:
            h = max(c[2] for c in val)
            pieces.append(("r", val, y))
            y += h + 50
    fs0 = font(22)
    for kind, val, _ in pieces:  # fit the width to the widest row
        if kind == "r":
            w = 24 + sum(max(fit(i, h).width, int(fs0.getlength(lab))) + 36 for i, lab, h, _ in val)
            width = max(w, int(font(34).getlength(pieces[0][1])) + 60) if width == 0 else max(width, w)
    s = Image.new("RGB", (width, y + 10), BG)
    d = ImageDraw.Draw(s)
    for kind, val, yy in pieces:
        if kind == "t":
            d.text((24, yy), val, font=f, fill=INK)
            continue
        x = 24
        for img, lab, h, picked in val:
            p = fit(img, h)
            if picked:
                d.rounded_rectangle((x - 8, yy - 8, x + p.width + 8, yy + h + 8), 12, outline=(200, 60, 40), width=5)
            s.paste(p, (x, yy), p)
            tw = d.textlength(lab, font=fs)
            d.text((x + (p.width - tw) / 2, yy + h + 12), lab, font=fs, fill=(200, 60, 40) if picked else INK)
            x += max(p.width, int(tw)) + 36
    return s


def make_sheets() -> None:
    SHEETS.mkdir(parents=True, exist_ok=True)
    img = lambda k, sd: Image.open(OUT / k / f"{k}_s{sd}.png").convert("RGBA")
    # 1. The sealed book in three states.
    states = ["sealed", "unfolding", "open"]
    blocks = [("h", "The picks at the end screen's size (220 px tall), three in a row"),
              ("row", [(img(k, PICKS[k]), k, 220, False) for k in states]),
              ("h", "The same at 3x"),
              ("row", [(img(k, PICKS[k]), k, 660, False) for k in states])]
    for k in states:
        blocks += [("h", f"{k}: the tries (pick in red)"),
                   ("row", [(img(k, sd), str(sd), 330, sd == PICKS[k]) for sd in TRIES])]
    board("The sealed book", blocks, 0).save(SHEETS / "1_sealed_book.png")
    # 2. Covers: route A (all 23) beside route B (3).
    bs = books()
    a = lambda b: Image.open(OUT / "route_a" / f"book_{b['id']}.png").convert("RGBA")
    blocks = []
    for cls in ("warrior", "mage", "rogue"):
        row = [(a(b), b["name"], 220, False) for b in bs if b["cls"] == cls]
        blocks += [("h", f"Route A, {cls}: the class cover for kinds, the purple cover for Specials (220 px)"),
                   ("row", row)]
    bkeys = [("b_fire", "Fire"), ("b_strike", "Strike"), ("b_poison", "Poison")]
    blocks += [("h", "Route B: covers drawn whole by Qwen (220 px)"),
               ("row", [(img(k, PICKS[k]), n, 220, False) for k, n in bkeys])]
    by = {b["id"]: b for b in bs}
    blocks += [("h", "At 3x: route A (left three) and route B (right three)"),
               ("row", [(a(by[i]), f"A {by[i]['name']}", 660, False) for i in ("fire", "strike", "poison")]
                + [(img(k, PICKS[k]), f"B {n}", 660, False) for k, n in bkeys])]
    blocks += [("h", "The blank shelf covers route A stamps on: tries (pick in red)")]
    for k in ("warrior", "mage", "rogue", "special"):
        blocks.append(("row", [(img(k, sd), f"{k} {sd}", 260, sd == PICKS[k]) for sd in TRIES]))
    blocks += [("h", "Route B: the tries (pick in red)")]
    for k, n in bkeys:
        blocks.append(("row", [(img(k, sd), f"{n} {sd}", 260, sd == PICKS[k]) for sd in TRIES]))
    board("Book covers", blocks, 0).save(SHEETS / "2_covers.png")
    # 3. The short bow beside the game's own weapon art, at one scale.
    art = GAME / "unity" / "Assets" / "Resources" / "Art"
    game = [(Image.open(art / f"wpn_{k}.png").convert("RGBA"), k.replace("_", " "), 520, False)
            for k in ("training_sword", "rusty_dagger", "hunting_knife", "yew_staff")]
    blocks = [("h", "The game's weapons (left) and the bow tries (pick in red), same height"),
              ("row", game + [(img("bow", sd), f"bow {sd}", 520, sd == PICKS["bow"]) for sd in TRIES]),
              ("h", "The pick at 3x of 220 px"),
              ("row", [(img("bow", PICKS["bow"]), "bow", 660, False)])]
    board("A short bow for the rogue", blocks, 0).save(SHEETS / "3_bow.png")
    print(SHEETS)


# Round 2 picks: the richer sealed book as two sets (A from rich_sealed 4243, B from 4244), the darts.
RICH = {"A": {"rich_sealed": 4243, "rich_unfolding": 4242, "rich_open": 4242},
        "B": {"rich_sealed": 4244, "rich_unfolding": 5242, "rich_open": 5242}}
RICH_PICK = "B"
DARTS_PICK = 4243


def make_sheets2() -> None:
    SHEETS.mkdir(parents=True, exist_ok=True)
    img = lambda k, sd: Image.open(OUT / k / f"{k}_s{sd}.png").convert("RGBA")
    a = lambda i: Image.open(OUT / "route_a" / f"book_{i}.png").convert("RGBA")
    # 4. Batch 1: icons beside the game's, covers at 220 and 3x, Sunder's colour.
    game = [(Image.open(ICONS / f"{k}.png").convert("RGBA"), k.replace("skill_", ""), 128, False)
            for k in ("skill_heavy_strike", "skill_iron_skin", "skill_envenom", "skill_fan_of_knives")]
    new = [(Image.open(OUT / "icons" / f"{b['icon']}.png").convert("RGBA"), b["name"], 128, False) for b in BATCH1]
    small = [(i.resize((48, 48), Image.LANCZOS), l, 48, False) for i, l, _, _ in game + new]
    blocks = [("h", "Icons: four of the game's block icons (left), the six new ones (right), drawn the same way"),
              ("row", game + new), ("row", small),
              ("h", "Batch 1 covers at 220 px (plate colours are proposals; Tidal Wave is a Special: gold plate)"),
              ("row", [(a(b["id"]), b["name"], 220, False) for b in BATCH1]),
              ("h", "At 3x"),
              ("row", [(a(b["id"]), b["name"], 660, False) for b in BATCH1[:3]]),
              ("row", [(a(b["id"]), b["name"], 660, False) for b in BATCH1[3:]]),
              ("h", "Sunder's plate: today beside Strike, and three other colours (pick in red: rose)"),
              ("row", [(a("strike"), "Strike", 220, False)]
               + [(Image.open(OUT / "route_a" / f"sunder_{k}.png").convert("RGBA"), f"Sunder {k} #{v}", 220, k == "rose")
                  for k, v in SUNDER_TRIES.items()]),
              ("h", "The warrior shelf with a rose Sunder"),
              ("row", [(a(i), i, 220, False) for i in ("strike", "guard", "shout")]
               + [(Image.open(OUT / "route_a" / "sunder_rose.png").convert("RGBA"), "sunder", 220, False)]
               + [(a(i), i, 220, False) for i in ("bash", "rend", "iron_skin")])]
    board("Batch 1 books, and a colour for Sunder", blocks, 0).save(SHEETS / "4_batch1.png")
    # 5. The sealed book with more character.
    states = ("sealed", "unfolding", "open")
    sets = [("Today's pick", [(img(k, PICKS[k]), k, 220, False) for k in states])]
    for name, picks in RICH.items():
        sets.append((f"Richer, set {name}" + (" (my pick)" if name == RICH_PICK else ""),
                     [(img(k, sd), k[5:], 220, name == RICH_PICK) for k, sd in picks.items()]))
    blocks = []
    for t, row in sets:
        blocks += [("h", f"{t}, 220 px"), ("row", row)]
    blocks += [("h", f"Set {RICH_PICK} at 3x"),
               ("row", [(img(k, sd), k[5:], 660, False) for k, sd in RICH[RICH_PICK].items()]),
               ("h", "The other tries (thrown out: the ribbon leaves the rim, or the band stays on the open book)"),
               ("row", [(img("rich_sealed", 4242), "sealed 4242", 260, False),
                        (img("rich_unfolding", 5243), "unfolding 5243", 260, False),
                        (img("rich_open", 5243), "open 5243", 260, False)])]
    board("The sealed book with more character", blocks, 0).save(SHEETS / "5_sealed_richer.png")
    # 6. Darts beside the game's weapons and the bow.
    art = GAME / "unity" / "Assets" / "Resources" / "Art"
    game = [(Image.open(art / f"wpn_{k}.png").convert("RGBA"), k.replace("_", " "), 520, False)
            for k in ("rusty_dagger", "hunting_knife")]
    blocks = [("h", "The game's daggers, the bow, and the darts tries (pick in red), same height"),
              ("row", game + [(img("bow", PICKS["bow"]), "bow", 520, False)]
               + [(img("darts", sd), f"darts {sd}", 520, sd == DARTS_PICK) for sd in TRIES]),
              ("h", "The pick at 3x of 220 px"),
              ("row", [(img("darts", DARTS_PICK), "darts", 660, False)])]
    board("Darts for the rogue", blocks, 0).save(SHEETS / "6_darts.png")
    print(SHEETS)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    cmd, rest = args[0], args[1:]

    def opt(name: str, default: str | None = None) -> str | None:
        if name in rest:
            i = rest.index(name)
            v = rest[i + 1]
            del rest[i:i + 2]
            return v
        return default

    if cmd == "gen":
        seeds = int(opt("--seeds", "2"))
        first = int(opt("--first", str(FIRST_SEED)))
        bases = {}
        while "--base" in rest:
            k, s = opt("--base").split(":")
            bases[k] = s
        if "--dry" in rest:
            for k in [k for k in rest if k != "--dry"]:
                print(k, prompt_of(k))
            return
        gen(rest, seeds, first, bases)
    elif cmd == "stamp":
        stamp_all(dict(a.split(":") for a in rest))
    elif cmd == "icons2":
        round2_icons()
    elif cmd == "stamp2":
        round2_stamp(dict(a.split(":") for a in rest))
    elif cmd == "sheet2":
        make_sheets2()
    elif cmd == "sheet":
        make_sheets()
    elif cmd == "books":
        for b in books():
            print(b)
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
