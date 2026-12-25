#!/usr/bin/env python3
"""The heroes, their second weapons and the ten masks in the same flat paper as everything round them (2026-12-24, night, his "art direction needs
a little help looks a bit AI ish"; three fresh viewers said that the shaded heroes on the flat road gave it away).

They were painted, soft shades, feathers and grain. Here every loose piece of such a picture is pressed into a few flat tones with hard, smooth
edges: its strong lines stay where they are, everything between them becomes one sheet of one colour. Its shape, its size and its place in the
picture do not change, so heroes.json (joints, hands) stays right.

  python scripts/climb_flat.py                 all of them and the six heads ui_face_<hero>, about a minute (then climb_paperblocks.py and unity_art.py)
  python scripts/climb_flat.py hero_fire ...   only these
  python scripts/climb_flat.py --into <folder> [key ...]    somewhere else, to look at them first

The painted ones are taken out of the repo as they were before (WAS), never from the folder: pressed twice they would only lose, inked twice their
lines would run together.

Last of all the heroes get their ink (2026-12-25, his "it looks like it's a 5 year old kindergarden project"; `finished`, with the pieces of
climb_ink.py): a few things drawn on (MORE), dark lines, a hard shade at the lower left. The masks stay flat, they are only read by others.
"""
import io
import json
import math
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "src" / "assets" / "art"
BOOK = ROOT / "unity" / "Assets" / "Resources" / "Data" / "heroes.json"
WAS = "28e358a6"        # the last commit with the painted ones
HEROES = ["hero_fire", "hero_fire_lantern", "hero_frost", "hero_frost_rod", "hero_ram", "hero_ram_hook", "hero_ranger", "hero_ranger_crossbow",
          "hero_stone", "hero_stone_thunder", "hero_thorn", "hero_thorn_seeds"]
MASKS = ["climb_mask_" + n for n in ("ranger", "fire", "necro", "thorn", "storm", "frost", "stone", "shell", "ram", "fang")]
Z = np.array([.8, 1.15, 1.15])                      # light counts less than hue when two colours are compared
HOLE = np.array([0x1c, 0x17, 0x24]) / 255           # eyes, holes and belts: the same dark in everybody
# Thorn's mouth was a hair, too thin to live through it: drawn again where it was, in px of his sheet.
MOUTH = [(357, 447), (372, 454), (395, 457), (417, 453), (433, 444)]


def lab(rgb):
    c = np.where(rgb > .04045, ((rgb + .055) / 1.055) ** 2.4, rgb / 12.92)
    m = np.array([[.4124564, .3575761, .1804375], [.2126729, .7151522, .0721750], [.0193339, .1191920, .9503041]])
    x = c @ m.T / np.array([.95047, 1, 1.08883])
    f = np.where(x > .008856, np.cbrt(x), 7.787 * x + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def unlab(v):
    fy = (v[..., 0] + 16) / 116
    f = np.stack([fy + v[..., 1] / 500, fy, fy - v[..., 2] / 200], -1)
    x = np.where(f > .206893, f ** 3, (f - 16 / 116) / 7.787) * np.array([.95047, 1, 1.08883])
    m = np.array([[3.2404542, -1.5371385, -.4985314], [-.9692660, 1.8760108, .0415560], [.0556434, -.2040259, 1.0572252]])
    c = np.clip(x @ m.T, 0, 1)
    return np.where(c > .0031308, 1.055 * c ** (1 / 2.4) - .055, 12.92 * c)


def filled(c, a):
    """The colours run on where the picture is empty, so an edge is no step."""
    lev, w = [], (a > .6).astype(np.float32)[..., None]
    q = c * w
    while min(q.shape[:2]) > 2:
        lev.append((q, w))
        h, v = q.shape[0] // 2 * 2, q.shape[1] // 2 * 2
        q = (q[:h:2, :v:2] + q[1:h:2, :v:2] + q[:h:2, 1:v:2] + q[1:h:2, 1:v:2]) / 4
        w = (w[:h:2, :v:2] + w[1:h:2, :v:2] + w[:h:2, 1:v:2] + w[1:h:2, 1:v:2]) / 4
    out = q / np.maximum(w, 1e-6)
    for q, w in reversed(lev):
        up = np.repeat(np.repeat(out, 2, 0), 2, 1)
        up = np.pad(up, ((0, max(0, q.shape[0] - up.shape[0])), (0, max(0, q.shape[1] - up.shape[1])), (0, 0)), mode='edge')[:q.shape[0], :q.shape[1]]
        out = q + up * (1 - w)
    return out


def calm(img, lam, top=3e4):
    """As few steps as possible, and those as sharp as they were: L0 smoothing (Xu and others, 2011)."""
    s = img.astype(np.float64)
    H, W, _ = s.shape
    fx, fy = np.zeros((H, W)), np.zeros((H, W))
    fx[0, 0], fx[0, -1], fy[0, 0], fy[-1, 0] = -1, 1, -1, 1
    den = np.abs(np.fft.rfft2(fx)) ** 2 + np.abs(np.fft.rfft2(fy)) ** 2
    full, beta = np.fft.rfft2(s, axes=(0, 1)), 2 * lam
    while beta < top:
        h, v = np.roll(s, -1, 1) - s, np.roll(s, -1, 0) - s
        t = (h ** 2 + v ** 2).sum(-1) < lam / beta
        h[t] = 0
        v[t] = 0
        n = (np.roll(h, 1, 1) - h) + (np.roll(v, 1, 0) - v)
        s = np.fft.irfft2((full + beta * np.fft.rfft2(n, axes=(0, 1))) / (1 + beta * den)[..., None], s=(H, W), axes=(0, 1))
        beta *= 2
    return np.clip(s, 0, 1)


def blur(a, r):
    for _ in range(3):
        for ax in (0, 1):
            n = 2 * r + 1
            c = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(2)], mode='edge'), ax, dtype=np.float32)
            a = (np.take(c, range(n, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - n), ax)) / n
    return a


def islands(who):
    """The fields of equal numbers: which one a spot belongs to, and how big each is."""
    H, W = who.shape
    par, out, prev = [], np.zeros((H, W), np.int32), None

    def find(i):
        while par[i] != i:
            par[i] = par[par[i]]
            i = par[i]
        return i
    for y in range(H):
        r = who[y]
        cut = np.flatnonzero(np.diff(r)) + 1
        st, en, base = np.concatenate([[0], cut]), np.concatenate([cut, [W]]), len(par)
        v = r[st]
        par.extend(range(base, base + len(st)))
        if prev is not None:
            ps, pe, pv, pb = prev
            i = j = 0
            while i < len(st) and j < len(ps):
                if v[i] == pv[j] and st[i] < pe[j] and ps[j] < en[i]:
                    a, b = find(base + i), find(pb + j)
                    if a != b:
                        par[max(a, b)] = min(a, b)
                if en[i] <= pe[j]:
                    i += 1
                else:
                    j += 1
        out[y] = np.repeat(np.arange(base, base + len(st)), en - st)
        prev = (st, en, v, base)
    root = np.array([find(i) for i in range(len(par))])
    _, inv = np.unique(root, return_inverse=True)
    out = inv[out]
    return out, np.bincount(out.ravel())


def tones(px, k, merge):
    """The few colours of a piece; two that are nearly one become the one there is more of."""
    rnd = np.random.default_rng(1)
    q = px[rnd.integers(0, len(px), min(len(px), 12000))] * Z
    c = [np.median(q, 0)]
    for _ in range(k - 1):
        d = np.min([((q - z) ** 2).sum(1) for z in c], 0)
        c.append(q[rnd.choice(len(q), p=d / d.sum())])
    c = np.array(c)
    for _ in range(30):
        w = ((q[:, None] - c[None]) ** 2).sum(-1).argmin(1)
        c = np.array([np.median(q[w == i], 0) if (w == i).any() else c[i] for i in range(len(c))])
    n = np.bincount(((q[:, None] - c[None]) ** 2).sum(-1).argmin(1), minlength=len(c)).astype(float) + 1e-9
    while len(c) > 2:
        d = ((c[:, None] - c[None]) ** 2).sum(-1) ** .5 + np.eye(len(c)) * 1e9
        i, j = np.unravel_index(d.argmin(), d.shape)
        if d[i, j] > merge:
            break
        if n[i] < n[j]:
            i, j = j, i
        n[i] += n[j]
        c, n = np.delete(c, j, 0), np.delete(n, j)
    return c / Z


def strongest(who, n, r, weight, bare=None):
    """Every tone's sheet softened; the strongest one lies there: smooth outlines."""
    best = lies = None
    for i in range(n):
        m = blur(((who == i) & ~bare if bare is not None else who == i).astype(np.float32), r) * weight[i]
        if best is None:
            best, lies = m, np.zeros(m.shape, np.int32)
        else:
            t = m > best
            best = np.where(t, m, best)
            lies[t] = i
    return lies


def piece(q, lam=.010, k=6, merge=11, rimmed=False, holes=True):
    """One loose piece. q: its picture, 0 to 1. `rimmed`: it has its pale rim already (the masks);
    `holes`: it has eyes or holes (a weapon has none: its dark wood stays wood)."""
    a = q[..., 3]
    v = lab(calm(filled(q[..., :3], a), lam))
    on = a > .6
    if on.sum() < 60:
        return q[..., :3]
    # Eyes and holes are sheets of their own, whatever else is in the piece: with few tones they went brown. So is the rim. Ram's hoof, half of its
    # piece and nearly as dark, is no hole.
    grey = np.hypot(v[..., 1], v[..., 2])
    hole = on & (v[..., 0] < 25) & (grey < 17)
    if not holes or not 40 <= hole.sum() < .25 * on.sum():
        hole[:] = False
    rim = on & (v[..., 0] > 82) & (grey < 24) & (blur((~on).astype(np.float32), 6) > .01) if rimmed else np.zeros_like(on)
    rest = on & ~hole & ~rim
    p = tones(v[rest], k, merge)
    who = ((v[:, :, None] * Z - p[None, None] * Z) ** 2).sum(-1).argmin(-1)
    dark = holes & (p[:, 0] < 26) & (np.hypot(p[:, 1], p[:, 2]) < 16) & (np.bincount(who[rest], minlength=len(p)) < .25 * on.sum())
    for m, is_hole in ((hole, True), (rim, False)):
        if m.any():
            who[m] = len(p)
            p, dark = np.concatenate([p, np.median(v[m], 0)[None]]), np.append(dark, is_hole)
    # Twice as fine. Its darkest tone holds against the others: mouths and brows are thin.
    who = strongest(np.repeat(np.repeat(who, 2, 0), 2, 1), len(p), 2, np.where(p[:, 0] == p[:, 0].min(), 1.5, 1))
    for _ in range(3):
        # Crumbs go to whatever lies round them.
        field, size = islands(who)
        least = np.zeros(len(size))
        least[field.ravel()] = np.where(dark, 60, 150)[who.ravel()] * 4
        crumbs = (size < least)[field]
        if not crumbs.any():
            break
        who = np.where(crumbs, strongest(who, len(p), 6, np.ones(len(p)), crumbs), who)
    p[:, 1:] *= 1.06
    rgb = unlab(p)
    rgb[dark] = HOLE
    out = rgb[who]
    return (out[::2, ::2] + out[1::2, ::2] + out[::2, 1::2] + out[1::2, 1::2]) / 4


def painted(key):
    raw = subprocess.run(["git", "-C", str(ROOT), "show", f"{WAS}:src/assets/art/{key}@2x.webp"], capture_output=True, check=True).stdout
    return np.asarray(Image.open(io.BytesIO(raw)).convert("RGBA"), np.float32) / 255


def flat(key):
    return pressed(painted(key), key)


def pressed(q, key):
    H, W = q.shape[:2]
    out = q.copy()
    field, size = islands(np.pad(q[::4, ::4, 3] > .3, 1).astype(int))
    for i in range(len(size)):
        ys, xs = np.where(field == i)
        y0, y1, x0, x1 = max(0, (ys.min() - 2) * 4), (ys.max() + 2) * 4, max(0, (xs.min() - 2) * 4), (xs.max() + 2) * 4
        if size[i] < 8 or q[min(H - 1, (ys[0] - 1) * 4), min(W - 1, (xs[0] - 1) * 4), 3] <= .3:
            continue
        cut = np.s_[y0:y1, x0:x1]
        mine = np.repeat(np.repeat(field == i, 4, 0), 4, 1)[4:, 4:]
        m = np.zeros((H, W), np.float32)
        h, w = min(H, mine.shape[0]), min(W, mine.shape[1])
        m[:h, :w] = mine[:h, :w]
        near = blur(m, 4)[cut] > .02
        p = q[cut].copy()
        p[..., 3] *= near
        # Fire's mouth holds if his head (every sheet's upper left piece) is pressed a little less.
        head = key.startswith("hero_fire") and x0 < 60 and y0 < 60
        out[cut] = np.where(near[..., None], np.dstack([piece(p, .0025, 8, 6) if head else piece(p, rimmed=key in MASKS), q[cut][..., 3]]), out[cut])
    if key.startswith("hero_thorn"):
        y, x = np.mgrid[0:H, 0:W].astype(np.float32)
        far = np.full((H, W), 1e6, np.float32)
        way = np.array(MOUTH, np.float32)
        for n, (a, b) in enumerate(zip(way, way[1:])):
            t = np.clip(((x - a[0]) * (b[0] - a[0]) + (y - a[1]) * (b[1] - a[1])) / ((b - a) ** 2).sum(), 0, 1)
            thick = 3.2 * np.sin(np.pi * np.clip((n + t) / (len(way) - 1), .12, .88))
            far = np.minimum(far, np.hypot(x - a[0] - t * (b[0] - a[0]), y - a[1] - t * (b[1] - a[1])) - thick)
        line = np.clip(.5 - far, 0, 1)[..., None]
        out[..., :3] = out[..., :3] * (1 - line) + HOLE * line
    return Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype("uint8"), "RGBA")


# --- The ink ---

def inky(im, wide, edge, side, shade=.30, lit=0, light=.18, lo=9, hi=26, least=30, pin=None, thin=0):
    """The picture with its ink, everything in its own px. `wide`: a line where one colour ends inside; `edge`: the line along its own edge, inside it;
    `side`: how far the hard shade reaches in from the lower left, `lit`: the light from the upper right; `least`: a line shorter than so many of its
    widths is a crumb and goes. `pin`: (x, y, r, to x, to y): a joint and how far round it the edge fades, on the side away from `to`, so that no line
    runs across a shoulder. `thin`: what is thinner than so many px keeps its colour (a string)."""
    from climb_ink import INK, blur as soft, shift, smooth, steps
    from climb_papercut import near
    # The lines are found and drawn where one is about four px wide, whatever the picture's own size.
    s = min(1.0, 4.4 / wide)
    size = im.size
    small = im if s == 1 else im.convert("RGBa").resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS).convert("RGBA")
    air = 6
    q = np.pad(np.asarray(small, np.float32) / 255, ((air, air), (air, air), (0, 0)))
    rgb, a = q[..., :3].copy(), q[..., 3]
    whole = a > .5
    on = whole.astype(np.float32)
    plain = filled(rgb, a)
    rgb = np.where(whole[..., None], rgb, plain)
    sh = np.zeros_like(on)
    if shade:
        d = max(1, round(side * s))
        sh = smooth(soft(1 - shift(on, d, -d), 2), .40, .60) * on
        rgb *= 1 - np.array([shade, shade * 1.08, shade * .72], np.float32) * sh[..., None]
    if lit:
        d = max(1, round(lit * s))
        hl = smooth(soft(1 - shift(on, -d, d), 1), .40, .60) * on * (1 - sh)
        rgb += (1 - rgb) * light * hl[..., None]
    e = steps(plain, on, lo, hi)
    line = smooth(soft(e, 2, 2), .34, .60)
    who, many = islands(line > .4)
    crumbs = (many < least * 4.4)[who] & (line > .02)
    # A crumb goes with its soft rim: what is left is what lies within two px of a line that stays.
    keep = near((line > .4) & ~crumbs, 4) < 2.5
    line = np.where(keep, line, 0)
    inside = near(~whole, max(4, int(edge * s + 6)))
    rim = np.clip(edge * s - inside + 1, 0, 1)
    if thin:
        core = inside > thin * s * .5
        slim = near(core, int(thin * s + 6)) > thin * s * .5 + 2.5
        slim = soft(slim.astype(np.float32), 2, 1)
        rim *= 1 - slim
        line = line * (1 - slim)
    if pin:
        px, py, r, tx, ty = [v * s for v in pin]
        yy, xx = np.mgrid[0:on.shape[0], 0:on.shape[1]].astype(np.float32) - air
        n = math.hypot(tx - px, ty - py)
        along = ((xx - px) * (tx - px) + (yy - py) * (ty - py)) / max(n, 1e-6)
        rim *= np.clip(.12 + (along + r * .15) / (r * .75), .12, 1)
    ink_ = np.maximum(line * .94, rim)[..., None]
    dark = np.clip(plain * .13 + INK * .88, 0, 1)
    rgb = rgb * (1 - ink_) + dark * ink_
    out = Image.fromarray((np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8)[air:-air, air:-air], "RGB")
    if out.size != size:
        out = out.resize(size, Image.LANCZOS)
    out = out.convert("RGBA")
    out.putalpha(im.getchannel("A"))
    return out


# What is drawn on where a piece was one empty sheet, before its lines: px inside the piece, a colour, and for a stroke its width (0: a filled shape).
CRACK, GOLD, IRON = "1f1a28", "e9ab34", "b9b4bd"
MORE = {
    "stone": {"body": [([(262, 88), (240, 112), (254, 136), (232, 168)], CRACK, 6), ([(240, 112), (222, 120)], CRACK, 5), ([(92, 142), (112, 154), (104, 178)], CRACK, 6),
                       ([(58, 296), (84, 314), (76, 342)], CRACK, 6), ([(300, 300), (282, 322), (292, 346)], CRACK, 6),
                       ([(176, 214), (236, 214), (238, 276), (176, 278)], GOLD, 0), ([(192, 230), (221, 230), (222, 260), (192, 261)], "4a2a1c", 0)],
              "leg": [([(66, 96), (82, 118), (70, 138)], CRACK, 6)], "farLeg": [([(66, 96), (82, 118), (70, 138)], CRACK, 6)]},
    "fire": {"body": [([(62, 14), (118, 18), (150, 212), (82, 212), (82, 150)], "550417", 0), ([(176, 6), (232, 6), (228, 214), (182, 214)], "a5162c", 0),
                      ([(204, 52), (204, 53)], GOLD, 15), ([(205, 104), (205, 105)], GOLD, 15), ([(205, 156), (205, 157)], GOLD, 15),
                      ([(322, 92), (296, 150), (300, 206)], "470314", 6), ([(172, 204), (238, 204), (238, 260), (172, 260)], GOLD, 0),
                      ([(188, 220), (222, 220), (222, 244), (188, 244)], CRACK, 0)],
             "leg": [([(0, 84), (100, 84), (100, 110), (0, 110)], "c33a22", 0), ([(0, 180), (150, 180), (150, 200), (0, 200)], "3c0716", 0)],
             "farLeg": [([(0, 84), (100, 84), (100, 110), (0, 110)], "9c2a1c", 0), ([(0, 180), (150, 180), (150, 200), (0, 200)], "30050f", 0)]},
    "frost": {"leg": [([(0, 104), (96, 96), (96, 126), (72, 118), (48, 134), (26, 120), (0, 134)], "d4f1fd", 0), ([(0, 216), (130, 216), (130, 240), (0, 240)], "20509f", 0)],
              "farLeg": [([(0, 104), (96, 96), (96, 126), (72, 118), (48, 134), (26, 120), (0, 134)], "a9d6ee", 0), ([(0, 216), (130, 216), (130, 240), (0, 240)], "1a4186", 0)]},
    "ranger": {"body": [([(x - 13, y - 6), (x, y + 8), (x + 13, y - 6)], "0560ad", 6) for x, y in ((318, 128), (362, 112), (404, 134), (340, 164), (384, 172), (318, 200), (362, 208), (408, 200))] +
                       [([(388, 226), (438, 220), (444, 278), (392, 282)], GOLD, 0), ([(402, 240), (426, 237), (430, 263), (405, 266)], "3a2018", 0)]},
    "ram": {"body": [([a, b], "4a2212", 8) for y in (78, 122, 166) for a, b in (((206 + (y - 78) * .2, y), (300 + (y - 78) * .14, y + 24)), ((300 + (y - 78) * .14, y), (206 + (y - 78) * .2, y + 24)))]},
    "thorn": {},
}


def drawn(im, strokes):
    """The strokes laid on a piece, kept inside it."""
    z = 4
    out = im.convert("RGB")
    for points, colour, wide in strokes:
        m = Image.new("L", (im.width * z, im.height * z), 0)
        d = ImageDraw.Draw(m)
        p = [((x + .5) * z, (y + .5) * z) for x, y in points]
        if wide:
            d.line(p, fill=255, width=round(wide * z), joint="curve")
            for x, y in (p[0], p[-1]):
                d.ellipse([x - wide * z / 2, y - wide * z / 2, x + wide * z / 2, y + wide * z / 2], fill=255)
        else:
            d.polygon(p, fill=255)
        out.paste(tuple(int(colour[i:i + 2], 16) for i in (0, 2, 4)), (0, 0), m.resize(im.size, Image.BOX))
    out = out.convert("RGBA")
    out.putalpha(im.getchannel("A"))
    return out


def finished(im, key, entry=None):
    """A hero's flat sheet with everything drawn on and inked, piece by piece: nothing of it moves."""
    name = key.replace("hero_", "")
    entry = entry or json.loads(BOOK.read_text(encoding="utf-8"))[name]
    k = entry["tall"] / 1000
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    for part, v in entry.items():
        if not isinstance(v, dict):
            continue
        x, y, w, h = v["rect"]
        q = im.crop((x, y, x + w, y + h))
        q = drawn(q, MORE.get(name.split("_")[0], {}).get(part, ()))
        pin = None
        if part == "arm":
            px, py = v["pin"][0] - x, v["pin"][1] - y
            pin = (px, py, 64 * k, v["middle"][0] - x, v["middle"][1] - y)
        out.paste(inky(q, 6 * k, 5.5 * k, 19 * k, lit=8 * k, pin=pin, thin=11 * k if part == "arm" else 0), (x, y))
    return out


def face(sheet, name):
    """His head alone with the dark line all round it, for the menus: 420 px square."""
    from climb_ink import rim
    x, y, w, h = json.loads(BOOK.read_text(encoding="utf-8"))[name]["head"]["rect"]
    head = rim(sheet.crop((x - 4, y - 4, x + w + 4, y + h + 4)), 13)
    side = max(head.size)
    out = Image.new("RGBA", (side, side), (26, 19, 34, 0))
    out.paste(head, ((side - head.width) // 2, (side - head.height) // 2))
    return out.convert("RGBa").resize((420, 420), Image.LANCZOS).convert("RGBA")


def make(job):
    key, to = job
    im = flat(key)
    if key in HEROES:
        from climb_heroes import bled
        im = bled(finished(im, key), 6)
        if key.count("_") == 1:
            face(im, key[5:]).save(Path(to) / f"ui_face_{key[5:]}@2x.webp", lossless=True, quality=80, method=6)
    im.save(Path(to) / f"{key}@2x.webp", lossless=True, quality=80, method=6, exact=False)
    return key, im.size


def main():
    args, to = sys.argv[1:], ART
    if args[:1] == ["--into"]:
        to, args = Path(args[1]), args[2:]
        to.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(6) as pool:
        for key, size in pool.map(make, [(k, str(to)) for k in args or HEROES + MASKS]):
            print(key, size, (to / f"{key}@2x.webp").stat().st_size // 1024, "KB")


if __name__ == "__main__":
    main()
