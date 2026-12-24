#!/usr/bin/env python3
"""
The heroes' weapons (2026-12-24, "recruit, upgrade, equip, inspect"). Two jobs:

  python scripts/climb_weapons.py hand stone_thunder fire_lantern ranger_crossbow
      a hero's own sheet with only the arm piece exchanged: the old arm with its weapon taken off, laid over a new one. Writes
      src/assets/art/hero_<name>@2x.webp and his entry in unity/Assets/Resources/Data/heroes.json. All other pieces stay to the pixel.
  python scripts/climb_weapons.py alone
      the six weapons by themselves, for the city: a hero's first one off his arm (the handle closed where the fist was, the
      bow's string straight), the second one from its drawing. Writes src/assets/art/weapon_<name>@2x.webp.

The drawings of the second ones (Qwen, off their magenta) are art/raw/weapon_<name>.png. Points of OFF and `fist` are px inside the
old arm piece; `grip`, `tip`, `middle` are px of the drawing. Then `python scripts/unity_art.py`.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import climb_heroes as H  # noqa: E402
from climb_measure import measure  # noqa: E402

ROOT = HERE.parent
DATA = ROOT / "unity/Assets/Resources/Data/heroes.json"
SHEETS = ROOT / "src/assets/art"
RAW = ROOT / "art/raw"
GAP = 24

# What is cut away from the old arm: the weapon above and below the fist (and a bow's string at the sleeve).
OFF = {
    "stone": [[(350, -5), (680, -5), (680, 230), (533, 286), (533, 292), (510, 296), (485, 294.5), (461, 289), (461, 262), (350, 200)],
              [(439, 412), (460, 412.5), (480, 414), (497, 416), (513, 418), (530, 440), (530, 503), (420, 503), (430, 440)]],
    "fire": [[(250, -5), (510, -5), (510, 300), (372, 336), (367.5, 338), (359, 336), (350.5, 335), (337, 337), (335, 329), (333, 300), (250, 300)],
             [(270, 454), (283, 446.5), (291, 439), (297, 432), (302, 426.5), (310, 423.5), (325, 421), (341, 420.5), (346, 424), (400, 493), (270, 493)]],
    "ranger": [[(222, 327.6), (242, 331), (250, 318), (345, 300), (368, 319), (382, 326), (382, 332.5), (419, 338.5), (425, 339), (450, 325), (450, -5), (150, -5), (150, 300)],
               [(222, 411.5), (242, 412.5), (300, 416), (366, 415.2), (406, 417), (411, 420), (450, 430), (450, 712), (150, 712), (150, 430)]],
}
KIT = {
    # name: hero, drawing, scale, angle, the grip in the drawing, the fist in the arm piece, tip and middle in the drawing, its colours times this
    "stone_thunder": ("stone", "thunder", .60, 7, (446, 830), (485, 353), (430, 60), (430, 300), None),
    "fire_lantern": ("fire", "lantern", .6, 8, (446, 1040), (342, 379), (685, 535), (685, 535), (1.25, .95, .95)),
    "ranger_crossbow": ("ranger", "crossbow", .4, 0, (690, 640), (385, 370), (1480, 508), (1240, 515), (1.03, .93, .86)),
}


def heroes():
    return json.loads(DATA.read_text(encoding="utf-8"))


def arm_of(kind):
    x, y, w, h = heroes()[kind]["arm"]["rect"]
    return Image.open(SHEETS / f"hero_{kind}@2x.webp").convert("RGBA").crop((x, y, x + w, y + h))


def parted(kind, soft):
    """The arm piece's two halves: without the weapon, and the weapon without him."""
    im = arm_of(kind)
    w, h = im.size
    m = Image.new("L", (w * 4, h * 4), 255)
    for line in OFF[kind]:
        ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in line], fill=0)
    m = m.resize((w, h), Image.BOX)
    if soft:
        m = m.filter(ImageFilter.GaussianBlur(.6))
    arm, held = im.copy(), im.copy()
    arm.putalpha(ImageChops.multiply(im.getchannel("A"), m))
    held.putalpha(ImageChops.multiply(im.getchannel("A"), ImageChops.invert(m)))
    return arm, held


# --- A second weapon in his hand ---

def laid(name, scale, angle, grip, at, size):
    """The drawing with `grip` of it on `at`, turned (clockwise) and scaled about it: smaller first, then the turn, so nothing thin breaks into pixels."""
    im = H.bled(Image.open(RAW / f"weapon_{name}.png"), 10)
    w, h = round(im.width * scale), round(im.height * scale)
    im = im.convert("RGBa").resize((w, h), Image.LANCZOS)
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    gx, gy = grip[0] * scale, grip[1] * scale
    return im.transform(size, Image.AFFINE, (c, s, gx - c * at[0] - s * at[1], -s, c, gy + s * at[0] - c * at[1]), Image.BICUBIC).convert("RGBA")


def spot(p, scale, angle, grip, at):
    a = math.radians(angle)
    x, y = (p[0] - grip[0]) * scale, (p[1] - grip[1]) * scale
    return at[0] + x * math.cos(a) - y * math.sin(a), at[1] + x * math.sin(a) + y * math.cos(a)


def shadowed(under, over, by=(3, 5), soft=4, much=.38):
    """The small soft shadow of the fist on what it holds, as every card has it on the next one."""
    a = over.getchannel("A")
    m = Image.new("L", a.size, 0)
    m.paste(a, by)
    m = m.filter(ImageFilter.GaussianBlur(soft)).point(lambda v: int(v * much))
    dark = Image.new("RGBA", a.size, (24, 16, 22, 255))
    dark.putalpha(ImageChops.multiply(m, under.getchannel("A")))
    out = under.copy()
    out.alpha_composite(dark)
    out.putalpha(under.getchannel("A"))
    return out


def hand(name):
    kind, drawing, scale, angle, grip, fist, tip, middle, shade = KIT[name]
    every = heroes()
    e = json.loads(json.dumps(every[kind]))
    air = 1000
    old = parted(kind, True)[0]
    size = (old.width + 2 * air, old.height + 2 * air)
    at = (fist[0] + air, fist[1] + air)
    arm = Image.new("RGBA", size, (0, 0, 0, 0))
    arm.paste(old, (air, air))
    w = laid(drawing, scale, angle, grip, at, size)
    if shade:
        w = Image.fromarray((np.asarray(w) * np.float32([*shade, 1])).clip(0, 255).astype(np.uint8), "RGBA")
    im = shadowed(w, arm)
    im.alpha_composite(arm)
    box = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    piece = H.bled(im.crop(box))
    ox, oy = e["arm"]["rect"][:2]
    pin = [e["arm"]["pin"][0] - ox + air - box[0], e["arm"]["pin"][1] - oy + air - box[1]]
    t, m = ([v - o for v, o in zip(spot(p, scale, angle, grip, at), box[:2])] for p in (tip, middle))
    # The first free place on the sheet that lets it grow least; everything else stays where it is.
    others = [v["rect"] for k, v in e.items() if isinstance(v, dict) and k != "arm"]
    pw, ph = piece.size
    best = None
    for y in sorted({GAP} | {r[1] + r[3] + GAP for r in others}):
        for x in sorted({GAP} | {r[0] + r[2] + GAP for r in others}):
            if any(x < r[0] + r[2] + GAP and r[0] < x + pw + GAP and y < r[1] + r[3] + GAP and r[1] < y + ph + GAP for r in others):
                continue
            wide = max([x + pw + GAP] + [r[0] + r[2] + GAP for r in others])
            high = max([y + ph + GAP] + [r[1] + r[3] + GAP for r in others])
            wide, high = -(-wide // 4) * 4, -(-high // 4) * 4
            if max(wide, high) <= 2048 and (best is None or wide * high < best[0]):
                best = (wide * high, x, y, wide, high)
    if not best:
        sys.exit(f"{name}: no room for {piece.size}")
    _, x, y, wide, high = best
    src = Image.open(SHEETS / f"hero_{kind}@2x.webp").convert("RGBA")
    sheet = Image.new("RGBA", (wide, high), (0, 0, 0, 0))
    for r in others:
        b = (r[0] - 2, r[1] - 2, r[0] + r[2] + 2, r[1] + r[3] + 2)
        sheet.paste(src.crop(b), b[:2])
    sheet.paste(piece, (x, y))
    e["w"], e["h"] = wide, high
    e["arm"] = {"rect": [x, y, pw, ph], "pin": [pin[0] + x, pin[1] + y], "tip": [round(t[0]) + x, round(t[1]) + y], "middle": [round(m[0]) + x, round(m[1]) + y]}
    sheet.save(SHEETS / f"hero_{name}@2x.webp", lossless=True, quality=80, method=4, exact=True)
    # Only the arm is new: heel, toe and outline of all other pieces stay the hero's own numbers.
    measure(e, sheet)
    e.update({k: v for k, v in every[kind].items() if isinstance(v, dict) and k != "arm"})
    every[name] = e
    write(every)
    print(f"{name}: sheet {wide} x {high}, arm {pw} x {ph}")


def write(every):
    """In the file's own hand: one line for each piece."""
    out = []
    for n, e in every.items():
        head = ", ".join(f'"{k}": {e[k]}' for k in ("w", "h", "tall"))
        out.append(f'  "{n}": {{ {head},\n' + ",\n".join(f'    "{k}": {json.dumps(v, ensure_ascii=False)}' for k, v in e.items() if isinstance(v, dict)) + " }")
    DATA.write_text("{\n" + ",\n".join(out) + "\n}\n", encoding="utf-8", newline="\n")


# --- Every weapon by itself ---

def runs(alpha, y):
    xs = np.nonzero(alpha[y] > 128)[0]
    out = []
    for x in xs:
        if out and x == out[-1][1] + 1:
            out[-1][1] = int(x)
        else:
            out.append([int(x), int(x)])
    return out


def pong(k, n):
    k %= 2 * n
    return k if k <= n else 2 * n - k


def closed(a, up, low, edge_up, edge_low, over, under):
    """The handle between the rows `up` and `low`: what stands above is mirrored down, what stands below is mirrored up, both in
    its slant, and they meet in between. `edge_*`: its left and right edge there; `over`, `under`: how many rows may be mirrored."""
    out = a.copy()
    n, wide = low - up, a.shape[1]

    def edges(y):
        t = (y - up) / n
        return [edge_up[i] + (edge_low[i] - edge_up[i]) * t for i in (0, 1)]

    def across(y, u):
        l, r = edges(y)
        return np.stack([np.interp(l + (r - l) * u, np.arange(wide), a[y, :, c].astype(float)) for c in range(3)], -1)

    share = over / (over + under)
    for y in range(up, low):
        l, r = edges(y)
        k = y - up
        xs = np.arange(int(np.floor(l)) - 1, int(np.ceil(r)) + 2)
        u = np.clip((xs - l) / (r - l), .035, .965)
        t = np.clip((k / n - (share - .10)) / .20, 0, 1) if under > 1 else 0
        c = across(up - 1 - pong(k, over - 1), u) * (1 - t) + across(low + pong(low - 1 - y, max(1, under - 1)), u) * t
        out[y, xs, :3] = c.round().clip(0, 255)
        out[y, xs, 3] = (np.clip(np.minimum(xs + 1 - l, r - xs + 1), 0, 1) * 255).round()
    return out


def hammer():
    a = np.array(parted("stone", False)[1])
    a[272:450, 400:, 3] = 0
    return Image.fromarray(closed(a, 272, 450, (463, 533.5), (440, 509.5), 50, 34))


def torch():
    a = np.array(parted("fire", False)[1])
    a[322:446, :, 3] = 0
    return Image.fromarray(closed(a, 322, 446, (339.5, 371.5), (295.5, 330.5), 44, 26))


def bow():
    a = np.array(parted("ranger", False)[1])
    # The drawn string goes, both halves, and what is left of the sleeve at it.
    for y in range(52, 663):
        for l, r in runs(a[..., 3], y):
            if r - l < 12 and l < 350:
                a[y, max(0, l - 3):r + 4, 3] = 0
    a[322:345, 200:300, 3] = 0
    a[405:418, 200:300, 3] = 0
    a[330:424, 300:, 3] = 0
    im = Image.fromarray(closed(a, 330, 424, (382.5, 421), (365.5, 406), 32, 2))
    line = Image.new("L", (im.width * 4, im.height * 4), 0)
    ImageDraw.Draw(line).line([(347 * 4, 50 * 4), (272.5 * 4, 664 * 4)], fill=255, width=22)
    under = Image.new("RGBA", im.size, (190, 146, 106, 255))
    under.putalpha(line.resize(im.size, Image.BOX))
    under.alpha_composite(im)
    return under


def alone():
    every = {"hammer": hammer(), "torch": torch(), "bow": bow()}
    for name, drawing, *_, shade in KIT.values():
        im = Image.open(RAW / f"weapon_{drawing}.png").convert("RGBA")
        if shade:
            im = Image.fromarray((np.asarray(im) * np.float32([*shade, 1])).clip(0, 255).astype(np.uint8), "RGBA")
        every[drawing] = im
    for name, im in every.items():
        im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox())
        k = min(1, 480 / max(im.size))
        im = im.convert("RGBa").resize((round(im.width * k), round(im.height * k)), Image.LANCZOS).convert("RGBA")
        air = Image.new("RGBA", (-(-(im.width + 8) // 4) * 4, -(-(im.height + 8) // 4) * 4), (0, 0, 0, 0))
        air.paste(im, ((air.width - im.width) // 2, (air.height - im.height) // 2))
        H.bled(air, 6).save(SHEETS / f"weapon_{name}@2x.webp", lossless=True, quality=80, method=4, exact=True)
        print(f"weapon_{name}: {air.size}")


if __name__ == "__main__":
    if sys.argv[1:2] == ["alone"]:
        alone()
    elif sys.argv[1:2] == ["hand"]:
        for each in sys.argv[2:] or KIT:
            hand(each)
    else:
        sys.exit(__doc__)
