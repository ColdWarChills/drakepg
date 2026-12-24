#!/usr/bin/env python3
"""The village round the great tree (2026-12-24), cut from flat card since that night (his "art direction needs a little help looks a bit AI ish";
the one before was painted: scripts/climb_town.py). Rings of sky behind the tree's crown, hills one behind the other, house fronts cut with a
straight knife, seven kinds of them, and the square in rounds of light. Drawn by hand here (the card itself: scripts/climb_cut.py).

  python scripts/climb_village.py              both pictures into src/assets/art, about 20 s (then run unity_art.py)
  python scripts/climb_village.py look <folder>    the same at a smaller size, and the village at four stages of the tree's light

What it makes, both 2560 x 1440 and lying on each other to the pixel (Resources/Fx/RoadTown.shader puts them together):
  bg_road_village          every sheet by the tree's light
  bg_road_village_night    no picture to look at. Red: how light the card is by night. Green: a window (full: somebody is awake all night, less
                           than half: lit once the light is there). Blue: how far the tree's light must reach to fall on this sheet, 0 to 1
"""
import math
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, box, curve, hexed, ink, mix, oval, strip  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
W, H = 1280, 720
HEART = (740, 165)          # the middle of the tree's crown
DUSK = "1d1746"
PLAIN = dict(shade=0, lip=0, under=0)


def reach(x, y):
    """How far the light must go from the tree to get there."""
    return float(np.clip(math.hypot(x - 740, (y - 400) / .66) / 1000, 0, 1))


class Scene:
    """Three tables on which the same sheets are laid."""

    def __init__(self, k):
        self.day, self.night, self.info = Table(W, H, k, "1b1a4a"), Table(W, H, k, "101010"), Table(W, H, k, "000000")
        self.far, self.gray = .9, .4

    def lay(self, shape, colour, gray=None, win=0, **k):
        """`gray`: how light it is by night; `win`: it is a window."""
        r = self.day.lay(shape, colour, **k)
        if r is None:
            return
        g = self.gray if gray is None else gray
        self.night.lay(shape, np.array([g, g, g], np.float32), ready=r, **{**k, "shade": k.get("shade", .42) * .9})
        self.info.lay(shape, np.array([0, win, self.far], np.float32), ready=r, **PLAIN)

    def pictures(self):
        d, n, i = (np.asarray(t.picture().convert("RGB")) for t in (self.day, self.night, self.info))
        return Image.fromarray(d), Image.fromarray(np.dstack([n[..., 0], i[..., 1], i[..., 2]]))


def sky(s):
    for r, c, g, far in ((900, "1a1947", .10, .98), (770, "1f1d52", .14, .9), (655, "26225f", .18, .80), (548, "302969", .22, .70), (450, "403178", .27, .58),
                         (362, "573b85", .33, .44), (280, "7a4c8b", .40, .30), (204, "a8648a", .50, .16), (134, "d99585", .62, .06)):
        s.far = far
        s.lay(oval(*HEART, r, r, n=220), c, g, shade=.34, drop=3.4, lip=.10, under=.05)


# --- The houses ---

GLASS = ("ffd071", "ffd071", "f0b765", "d89a63")        # by row, the front one first


def dusky(c, t):
    return mix(ink(c), ink(DUSK), t)


def house(s, kind, x, y, w, h, wall, roof, rnd, row):
    """One front: its wall, its roof on it, windows and a door. Every kind is another cut. `x`, `y`: the middle of its foot."""
    light, dark, over = .54 - .05 * row, .36 - .03 * row, w * .10

    def walls(p, drop=2.4):
        s.lay(np.array(p, float), wall, light, shade=.40, drop=drop)

    def roofed(p):
        s.lay(np.array(p, float), roof, dark, shade=.40, drop=2.0, lip=.20)

    def chimney(cx, top):
        cw = w * .13
        s.lay(box(cx - cw / 2, top, cw, h * .42), dusky(wall, .25), light - .06, shade=.3, drop=1.4)
        s.lay(box(cx - cw * .68, top - cw * .10, cw * 1.36, cw * .42), roof, dark, shade=.3, drop=1)

    def window(px, py, ww, hh, often=.74, round_=False, cross=True):
        """Lit in the light (some never), and one in nine all night."""
        cx, cy, a, b, q = x + px * w, y - py * h, ww * w, hh * w, rnd.random()
        win = 1 if q < .11 else .4 if q < often else 0
        s.lay(oval(cx, cy, a / 2, a / 2, n=36) if round_ else box(cx - a / 2, cy - b / 2, a, b), GLASS[row] if win else hexed(dusky(wall, .55)), .05, win, **PLAIN)
        if cross:
            t = max(.9, a * .11)
            s.lay(box(cx - t / 2, cy - b / 2, t, b), wall, light, 0, **PLAIN)
            s.lay(box(cx - a / 2, cy - t / 2, a, t), wall, light, 0, **PLAIN)

    def door(px=0, ww=.22, hh=.34):
        cx, a, b, u = x + px * w, ww * w, hh * w, np.linspace(0, math.pi, 14)
        s.lay(np.concatenate([[(cx - a / 2, y)], np.stack([cx - a / 2 * np.cos(u), y - (b - a / 2) - a / 2 * np.sin(u)], 1), [(cx + a / 2, y)]]),
              dusky(wall, .62), .16, **PLAIN)

    l, r, e = x - w / 2, x + w / 2, y - h           # left, right, the eaves
    if kind == 0:       # a steep gable
        chimney(x + w * .24, e - w * .52)
        walls([(l, y), (l, e), (x, e - w * .60), (r, e), (r, y)])
        roofed([(l - over, e + over * .9), (x, e - w * .60 - over * .9), (r + over, e + over * .9), (r + over * .2, e + over * 1.5), (x, e - w * .60 + over * 1.5), (l - over * .2, e + over * 1.5)])
        window(-.20, .66, .20, .24), window(.20, .66, .20, .24), window(0, 1.12, .17, .17, .6, round_=True, cross=False), door(0, .20, .32)
    elif kind == 1:     # its long side to the square
        chimney(x - w * .24, e - w * .46)
        walls(box(l, e, w, h))
        roofed([(l - over, e + over * .5), (l + w * .10, e - w * .34), (r - w * .10, e - w * .34), (r + over, e + over * .5)])
        window(-.30, .62, .17, .20), window(0, .62, .17, .20), window(.30, .62, .17, .20), door(0, .18, .26)
    elif kind == 2:     # tall and narrow, pointed
        walls([(l, y), (l, e), (x, e - w), (r, e), (r, y)])
        roofed([(l - over * 1.3, e + over * 1.6), (x, e - w - over * 1.4), (r + over * 1.3, e + over * 1.6), (r - over * .2, e + over * 2.0), (x, e - w + over * 2.4), (l + over * .2, e + over * 2.0)])
        window(0, 1.10, .24, .30), window(-.20, .78, .20, .26), window(.20, .78, .20, .26), window(-.20, .50, .20, .26, .5), window(.20, .50, .20, .26, .5), door(0, .28, .42)
    elif kind == 3:     # a stepped gable
        step = []
        for i in range(5):
            step += [(l + w * .5 * i / 4.6, e - w * .16 * i), (l + w * .5 * i / 4.6, e - w * .16 * (i + 1))]
        walls([(l, y)] + step + [(2 * x - px, py) for px, py in step[::-1]] + [(r, y)])
        s.lay(box(l - over * .3, y - h * .60, w + over * .6, w * .05), roof, dark, shade=.3, drop=1)
        window(-.22, .82, .19, .25), window(.22, .82, .19, .25), window(0, 1.18, .20, .20, .6, round_=True, cross=False)
        window(-.28, .36, .18, .22, .5), window(.28, .36, .18, .22, .5), door(0, .22, .36)
    elif kind == 4:     # a low cottage under a big round roof
        walls(box(l, e, w, h))
        chimney(x + w * .26, e - w * .44)
        roofed(curve([(l - over * 1.2, e + over * 1.6, 1), (x - w * .36, e - w * .22), (x, e - w * .40), (x + w * .36, e - w * .22), (r + over * 1.2, e + over * 1.6, 1)]))
        window(-.29, .44, .18, .18, round_=True), window(.29, .44, .18, .18, round_=True), door(0, .24, .32)
    elif kind == 5:     # a roof with a knee
        walls(box(l, e, w, h))
        s.lay(np.array([(x - w * .46, e), (x - w * .34, e - w * .34), (x, e - w * .60), (x + w * .34, e - w * .34), (x + w * .46, e)]), wall, light, shade=0)
        roofed([(l - over, e + over * .8), (x - w * .38, e - w * .38), (x, e - w * .68), (x + w * .38, e - w * .38), (r + over, e + over * .8), (r - over * .3, e + over * .8),
                (x + w * .29, e - w * .30), (x, e - w * .52), (x - w * .29, e - w * .30), (l + over * .3, e + over * .8)])
        window(0, 1.18, .24, .24), window(-.26, .62, .20, .24), window(.26, .62, .20, .24), door(0, .22, .34)
    elif kind == 6:     # a tower with a clock
        walls(box(l, e, w, h), 2.8)
        s.lay(box(x - w * .60, e - w * .10, w * 1.2, w * .16), dusky(roof, .1), dark + .05, shade=.35, drop=1.6)
        roofed([(x - w * .56, e - w * .08), (x, e - w * 1.25), (x + w * .56, e - w * .08)])
        s.lay(oval(x, e + w * .42, w * .27, w * .27, n=40), "ffe3ae", .6, 1, shade=.3, drop=1)
        for q in ([(x, e + w * .42), (x, e + w * .24)], [(x, e + w * .42), (x + w * .13, e + w * .49)]):
            s.lay(strip(q, [w * .05, w * .04]), "3a2748", .1, **PLAIN)
        window(0, .50, .22, .34), window(0, .28, .22, .34, .5), door(0, .34, .50)


def bush(s, x, y, r, c, g):
    """A round tree between the houses: two sheets and a stem."""
    s.lay(box(x - r * .09, y - r * .8, r * .18, r * .8), dusky(c, .5), g - .08, shade=.3, drop=1)
    s.lay(oval(x, y - r * 1.45, r * .72, r * .92, n=40), c, g, shade=.36, drop=1.8)
    s.lay(oval(x + r * .12, y - r * 1.58, r * .44, r * .58, n=36), mix(ink(c), ink("9fd08a"), .24), g + .06, shade=.24, drop=1.2)


ROOFS = ["5b3553", "7b4250", "44406f", "8d4f4c", "3b4a72"]
WALLS = ["b98062", "a86a5f", "c8996e", "94626a", "b3765a", "a5766f"]
NIGHT = "342c72"
# The rows, the farthest first in the picture: the line they stand on, how wide a house is, how far they are gone into the dusk, their hill,
# and the gap for the tree (from, to).
ROWS = {
    3: ([(-60, 196), (120, 250), (270, 304), (420, 342), (740, 362), (1010, 336), (1130, 284), (1340, 214)], (28, 38), .60, "2c2660", (650, 836)),
    2: ([(-60, 268), (110, 310), (270, 350), (430, 374), (740, 386), (1000, 364), (1120, 330), (1340, 284)], (38, 50), .40, "342a66", (600, 880)),
    1: ([(-60, 352), (110, 376), (260, 394), (400, 402), (740, 404), (1000, 398), (1120, 384), (1340, 358)], (52, 68), .20, "3e2f6a", (500, 985)),
    0: ([(-60, 452), (120, 446), (250, 430), (360, 412), (740, 404), (1010, 414), (1120, 440), (1340, 452)], (76, 96), .0, None, (352, 1104)),
}
# How often each kind comes, and how high it is for its width.
KINDS = [(.27, .85, 1.15), (.16, .72, .92), (.16, 1.2, 1.5), (.13, 1.0, 1.25), (.11, .62, .62), (.12, .80, 1.0), (.05, 1.9, 2.3)]


def row_of(s, row, rnd):
    line, (small, big), gone, hill, gap = ROWS[row]
    c = curve(line, 14, closed=False)

    def ground(x):
        return float(np.interp(x, c[:, 0], c[:, 1]))
    if hill:
        s.far = min(.95, .34 + .16 * row)
        s.lay(np.concatenate([c, [(W + 60, H + 40), (-60, H + 40)]]), hill, .24 - .04 * row, shade=.42, drop=3.0, lip=.16)
    x, things = -34.0, []
    while x < W + 44:
        w, q = rnd.uniform(small, big), rnd.random()
        if gap[0] - w * .4 < x + w * .5 < gap[1] + w * .4:
            x += w * .35
            continue
        if q < .13:
            things.append((x + w * .18, w * .36, 0, None, None, None))
            x += w * .38
            continue
        kind = int(rnd.choice(len(KINDS), p=[k[0] for k in KINDS]))
        h = w * rnd.uniform(*KINDS[kind][1:])
        wide = w * {2: .72, 6: .56}.get(kind, 1)
        things.append((x + wide * .5, wide, h, kind, WALLS[rnd.integers(len(WALLS))], ROOFS[rnd.integers(len(ROOFS))]))
        x += wide + rnd.uniform(.02, .12) * w
    for at, w, h, kind, wall, roof in sorted(things, key=lambda t: ground(t[0])):
        y = ground(at) + (rnd.uniform(1, 7) if row else rnd.uniform(-1, 3))
        s.far = reach(at, y - h * .5)
        if kind is None:
            bush(s, at, y + 1, w, hexed(mix(ink("3c6a62"), ink(NIGHT), gone)), .36 - .03 * row)
        else:
            house(s, kind, at, y, w, h, hexed(mix(ink(wall), ink(NIGHT), gone)), hexed(mix(ink(roof), ink(NIGHT), gone)), rnd, row)


def floor(s):
    """The square: rounds of light in flat steps, darker towards the road."""
    edge = [(-60, 440), (120, 434), (250, 420), (360, 406), (520, 404), (740, 403), (960, 404), (1045, 410), (1130, 428), (1340, 440)]
    under = [(W + 60, H + 40), (-60, H + 40)]
    s.far = .80
    s.lay(np.concatenate([curve(edge, 14, closed=False), under]), "41346c", .32, shade=.34, drop=2.4, lip=.18)
    for rx, ry, c, g, far in ((560, 104, "4d3b71", .36, .56), (420, 78, "624875", .41, .36), (280, 52, "7f5b77", .48, .18)):
        s.far = far
        s.lay(oval(690, 508, rx, ry, n=160), c, g, shade=.22, drop=1.6, lip=.12, under=.05)
    s.far = .95
    s.lay(np.concatenate([curve([(-60, 574), (200, 596), (640, 610), (1080, 596), (1340, 574)], 16, closed=False), under]), "2d2759", .22, shade=.36, drop=2.6, lip=.16)


def village(k=2, seed=5):
    s, rnd = Scene(k), np.random.default_rng(seed)
    sky(s)
    for row in (3, 2, 1):
        row_of(s, row, rnd)
    floor(s)
    row_of(s, 0, rnd)
    return s.pictures()


def lit(day, card, grown):
    """The two put together, as the shader does it."""
    d, c = np.asarray(day, np.float32) / 255, np.asarray(card, np.float32) / 255
    t = np.clip((.10 + grown - c[..., 2:] + .025) / .05, 0, 1)
    m = np.maximum(t * t * (3 - 2 * t), .05 + .16 * grown)
    g = c[..., :1] * 1.9
    night, slate, moon = (np.array(v, np.float32) for v in ((.034, .032, .115), (.150, .165, .345), (.440, .510, .745)))
    night = night + (slate - night) * np.clip(g, 0, 1) + (moon - slate) * np.clip(g - 1, 0, 1)
    awake = np.clip((c[..., 1:2] - .6) / .3, 0, 1) * (1 - m)
    col = night * (1 - m) + d * m * (1 + .10 * grown)
    col = col * (1 - awake) + np.array([.93, .66, .34], np.float32) * awake
    return Image.fromarray((np.clip(col, 0, 1) * 255 + .5).astype(np.uint8))


def main():
    t = time.time()
    if sys.argv[1:2] == ["look"]:
        out = Path(sys.argv[2])
        day, card = village(1.5)
        day.save(out / "village.png")
        s = Image.new("RGB", (1920, 1080))
        for i, g in enumerate((0, .3, .6, 1)):
            s.paste(lit(day, card, g).resize((960, 540), Image.LANCZOS), (i % 2 * 960, i // 2 * 540))
        s.save(out / "village_light.jpg", quality=93)
    else:
        for im, key in zip(village(), ("bg_road_village", "bg_road_village_night")):
            im.save(ART / f"{key}@2x.webp", lossless=True, quality=60, method=4)
            print(key, im.size)
    print(round(time.time() - t, 1), "s")


if __name__ == "__main__":
    main()
