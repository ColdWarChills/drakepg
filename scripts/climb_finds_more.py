#!/usr/bin/env python3
"""What the thief brings (2027-01-02): weapons made for two heroes, found in the fights. Here the Hyena's dartboard, which wants the Ranger's arrows, the raccoon's
sack, and four of the line signs. All of it is drawn here, on the heroes' own table and with their ink (climb_hyena.py, climb_cards.py); no machine has painted anything.

  python scripts/climb_finds_more.py              all of it, half a minute
  python scripts/climb_finds_more.py board sheet card sack signs look       only these, always in this order (`sheet` goes before `card` and `look`)
      board   road_darts (what is pasted over a monster's face) and weapon_darts (as he carries it)
      sheet   hero_hyena_darts: his sheet with the board in his hand. Its entry goes into <TRY>/heroes_new.json and never into heroes.json
      card    ui_deed_darts: what it does, with both of them
      sack    road_sack (on the raccoon's back) and road_sack_open (on the ground), with the numbers of where it hangs
      signs   ui_ln_recruit, ui_ln_talents, ui_ln_skill and ui_ln_weapon, by climb_kit.py
      look    <TRY>/look.jpg and the test pictures beside it: everything big and as small as it is used, next to the old ones

Then `python scripts/unity_art.py`. One design px is one px of a hero 1000 px high. TRY = art/tests/menus_0102/finds_b.
"""
import functools
import json
import math
import os
import random
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import climb_hyena as H  # noqa: E402
from climb_cut import curve, oval, strip, turned  # noqa: E402
from climb_hyena import ART, C, CREAM, DEEP, HOLE, IRON, OAK, OAKDIM, OAKLIT, PASTE, PINK, VIOLET, Sheet  # noqa: E402

TRY = HERE.parent / "art" / "tests" / "menus_0102" / "finds_b"
SHAFT = "d39a5e"                                                # the Ranger's arrows, in the colours they have on the cards (climb_cards.py, shaft)
BLUE, BLUEDIM, BLUELIT = "4d86c6", "28508c", "9dc0e4"


def flat(im, k):
    """A table of `k` px each as a picture of one."""
    return im.convert("RGBa").resize((round(im.width / k), round(im.height / k)), Image.LANCZOS).convert("RGBA")


def dimmed(im, m, how):
    """The picture, darker where `m` covers it."""
    q = np.asarray(im, np.float32).copy()
    q[..., :3] *= 1 - m[..., None] * (1 - np.array(how, np.float32))
    return Image.fromarray((q + .5).astype(np.uint8), "RGBA")


# --- the dartboard: in parts of its own half, (0, 0) its middle and 1 its edge ------------------------------------------------

FIELD = .875                                                    # here the painted field ends and the wooden rim begins
RINGS = (FIELD, PINK), (.775, VIOLET), (.635, CREAM)
WIRES = 20
FACE = .86 / 280                                                # his face on it: one px of H.visage in these parts
STUCK = (-50, .74, -56), (-25, .80, -22), (38, .80, 12)         # the Ranger's arrows in it: where (degrees, how far out), and where their feathers are (degrees)


def bow(r, a0=0, a1=360, n=120):
    g = np.radians(np.linspace(a0, a1, n, endpoint=a1 - a0 < 360))
    return np.stack([np.cos(g) * r, np.sin(g) * r], 1)


def band(r0, r1, a0, a1, n=40):
    """A part of a ring."""
    return np.concatenate([bow(r1, a0, a1, n), bow(r0, a0, a1, n)[::-1]])


def spoke(g, r0, r1, wide):
    c, s = math.cos(math.radians(g)), math.sin(math.radians(g))
    return strip([(c * r0, s * r0), (c * r1, s * r1)], [wide] * 2, 2)


def bare(t, at, size, thick=13):
    """The board without his face: a wooden rim of five pieces and three broad rings in his colours. It is thick: at the lower left one sees its side."""
    d = thick / size
    t.lay(at(np.concatenate([bow(1, -135, 45, 90), bow(1, 45, 225, 90) + (-d, d)])), OAKDIM)
    t.lay(at(bow(1)), OAK)
    keep = t.cover(at(bow(1)))
    t.plane(at(band(FIELD - .03, 1.1, -98, 22)), .24, inside=keep)
    t.plane(at(band(FIELD - .03, 1.1, 98, 212)), (.78, .72, .80), inside=keep)
    for g in (-62, 14, 92, 163, 236):                           # where its pieces meet; down its side too, where one sees that
        t.lay(at(spoke(g, FIELD, .99, 5 / size)), HOLE, keep=True)
        if 45 < g < 225:
            x, y = math.cos(math.radians(g)), math.sin(math.radians(g))
            t.lay(at(strip([(x * .98, y * .98), (x - d * .9, y + d * .9)], [5 / size] * 2, 2)), HOLE, keep=True)
    for r, c in RINGS:
        t.lay(at(bow(r)), c)
    # The lower left of the field lies in the shade: a bow with a hard edge.
    t.plane(at(np.concatenate([bow(1.2, 60, 250, 60), bow(.86, 60, 250, 60)[::-1] + (.115, -.115)])), (.80, .74, .84), inside=t.cover(at(bow(FIELD))))


def paste(t, at):
    """What oozes out under it and runs down."""
    low = [(math.cos(math.radians(g)) * r, math.sin(math.radians(g)) * r) for g, r in
           ((22, .97), (34, 1.03), (48, 1.06), (62, 1.035), (78, 1.06), (96, 1.045), (112, 1.065), (128, 1.04), (143, 1.055), (157, 1.01), (166, .97))]
    t.lay(at(np.concatenate([curve(low, 8, closed=False), [(0, 0)]])), PASTE)
    for x, w, long in ((-.53, .062, .15), (-.21, .085, .165), (.17, .066, .085), (.50, .076, .215)):
        y = math.sqrt(1 - x * x)
        t.lay(at(C((x - w * 1.5, y - .07), (x + w * 1.5, y - .07), (x + w * .95, y + .04), (x + w * .9, y + long - w), (x + w * .55, y + long), (x, y + long + w * .4),
                   (x - w * .7, y + long - .01), (x - w * .9, y + long - w), (x - w * .95, y + .035))), PASTE)


def arrow(t, T, long, up=1):
    """One of the Ranger's arrows as it sticks in something: there is (0, 0), its feathers are `long` px to the right. `up`: -1 when its other side is the upper one."""
    P = lambda *q: T(np.array(q, float) * (1, up))
    t.lay(P((0, -8.5), (long + 3, -8.5), (long + 9, 0), (long + 3, 8.5), (0, 8.5)), SHAFT)
    t.plane(P((-9, 1.5), (long + 9, 1.5), (long + 9, 12), (-9, 12)), (.70, .62, .62), inside=t.a.copy())
    for v, c in ((1, BLUEDIM), (-1, BLUE)):
        t.lay(P((long - 64, 5 * v), (long - 44, 31 * v), (long + 14, 31 * v), (long - 4, 5 * v)), c)
    t.lay(P((long - 51, -21), (long - 44, -31), (long + 14, -31), (long + 7, -21)), BLUELIT)
    t.lay(P((long - 64, -5), (long - 4, -5), (long - 1, 0), (long - 4, 5), (long - 64, 5)), SHAFT)


def dartboard(w, h, put, size, k=2, strap=False, drips=False, arrows=(), long=140, thin=1.0, small=False, flip=False, **fine):
    """The whole thing on a table of w x h, `k` px each. `put`: where the board's parts go, `size`: how many px its half is; `long`, `thin`: its arrows; `small`: his face as
    plain as on the sheets under his arm; `flip`: his face looks to the left (the light stays where it is)."""
    at = lambda p: put(np.asarray(p, float)[:, :2])
    t = Sheet(w, h, k=k)
    if drips:
        paste(t, at)
    if strap:
        t.lay(at(strip([(-.34, -.86), (-.27, -1.20), (.02, -1.44), (.31, -1.20), (.36, -.86)], [v / size for v in (27, 25, 23, 25, 27)])), DEEP)
    bare(t, at, size)
    if strap:
        for x in (-.345, .365):
            t.lay(at(oval(x, -.872, 11 / size, 11 / size)), IRON)
    im = t.done(**fine)
    # The wires and his face are painted on: they have no ink but their own.
    over = Sheet(w, h, k=k)
    for i in range(WIRES):
        over.lay(at(spoke((i + .5) * 360 / WIRES, .3, FIELD, 3.4 / size)), IRON)
    im.alpha_composite(over.picture())
    over = Sheet(w, h, k=k)
    H.visage(over, lambda p: at(turned(np.array([q[:2] for q in p], float) * FACE, -4, to=(-.05, .021)) * ((-1, 1) if flip else (1, 1))), small=small)
    im.alpha_composite(over.picture())
    for g, r, way in arrows:
        x, y = math.cos(math.radians(g)) * r, math.sin(math.radians(g)) * r
        up = 1 if math.cos(math.radians(way)) >= 0 else -1
        T = lambda q: at(turned(np.asarray(q, float) * thin / size, way, to=(x, y)))
        # Its shadow lies on the board below it; where it went in the paint is broken.
        cast = Sheet(w, h, k=k)
        im = dimmed(im, cast.cover(at(spoke(way + 15 * up, 0, .7, 13 * thin / size) + (x, y))) * cast.cover(at(bow(.995))), (.60, .52, .66))
        t = Sheet(w, h, k=k)
        t.lay(T(oval(1, 0, 9, 14)), HOLE)
        arrow(t, T, long / thin, up)
        im.alpha_composite(t.done(**{**fine, "side": 0, "shade": 0}))
    return im


def target(px=420, flip=False):
    """road_darts: what hangs on a monster's face, with the line round it that the pasted face has. Gives also where the board's middle is in it."""
    k, R, X, Y = 1.6, 280, 320, 300
    im = dartboard(640, 660, lambda p: p * R + (X, Y), R, k=k, drips=True, flip=flip, wide=5, edge=7, side=9, shade=.12)
    b = im.getbbox()
    im = H.rimmed(im, 9)
    s = px / max(im.size)
    mid = (X * k - b[0] + 15) * s, (Y * k - b[1] + 15) * s         # H.rimmed leaves 15 px round it for its line of 9
    im = im.convert("RGBa").resize((round(im.width * s), round(im.height * s)), Image.LANCZOS).convert("RGBA")
    out = Image.new("RGBA", (px, px))
    x, y = (px - im.width) // 2, (px - im.height) // 2
    out.alpha_composite(im, (x, y))
    return out, (round(mid[0] + x), round(mid[1] + y))


def board():
    im, mid = target()
    H.kept("road_darts", im)
    print(f"  the board's middle: {mid}")
    R = 184
    im = flat(dartboard(700, 700, lambda p: turned(p * R, -4, to=(250, 400)), R, strap=True, arrows=STUCK, wide=4.5, edge=4.5, side=12, lit=5), 2)
    b = H.solid(im)
    H.kept("weapon_darts", H.put_in(im, -(-(b[2] - b[0] + 8) // 4) * 4, 488))


# --- the board in his hand -----------------------------------------------------------------------------------------------

HAND, HALF = (888, 781), 113                                    # the board's middle on the table he is drawn on, and how big half of it is
HELD = (lambda p: turned(np.asarray(p, float)[:, :2] * HALF, -5, to=HAND))


def arm():
    """His own right arm, nearer to us, held out as with the box: the board hangs from his fist by its strap, so the fist lies over the strap."""
    im = dartboard(1200, 1200, HELD, HALF, strap=True, arrows=STUCK, long=104, thin=.86, small=True, wide=6, side=12)
    t = Sheet(1200, 1200, k=2)
    H.limb(t, H.ELBOW2, H.FIST2)
    im.alpha_composite(t.done(6, pin=(*H.SHOULDER, 74, *H.ELBOW2)))
    return flat(im, 2)


def sheet():
    """hero_hyena_darts: the sheet with his box (climb_hyena.py game), and where its arm lies the one with the board. Every other piece stays as it is, px for px."""
    from climb_heroes import bled
    from climb_measure import measure
    e = json.loads(H.BOOK.read_text(encoding="utf-8"))["hyena_box"]
    old = Image.open(ART / "hero_hyena_box@2x.webp").convert("RGBA")
    im = arm()
    b = H.solid(im)
    x, y = e["arm"]["rect"][:2]
    w, h = b[2] - b[0], b[3] - b[1]
    others = [v["rect"] for n, v in e.items() if isinstance(v, dict) and n != "arm"]
    wide = -(-(max([x + w] + [r[0] + r[2] for r in others]) + H.AIR) // 4) * 4
    high = -(-(max([y + h] + [r[1] + r[3] for r in others]) + H.AIR) // 4) * 4
    out = Image.new("RGBA", (wide, high))
    for r in others:
        out.paste(old.crop((r[0], r[1], r[0] + r[2], r[1] + r[3])), (r[0], r[1]))
    out.paste(im.crop(b), (x, y))
    on = lambda p: [round(p[0] - b[0] + x), round(p[1] - b[1] + y)]
    # `tip`: the board's edge at the upper right, where what he throws comes off; `middle`: its bull.
    new = {**e, "w": wide, "h": high, "arm": {"rect": [x, y, w, h], "pin": on(H.SHOULDER), "tip": on(HELD([(.72, -.72)])[0]), "middle": on(HAND)}}
    new = measure(json.loads(json.dumps(new)), out)
    for n, v in e.items():
        if isinstance(v, dict) and n != "arm" and new[n] != v:
            sys.exit(f"{n}: not as with the box")
    bled(out, 6).save(ART / "hero_hyena_darts@2x.webp", lossless=True, quality=80, method=6, exact=True)
    first = ", ".join(f'"{k}": {new[k]}' for k in ("w", "h", "tall"))
    TRY.mkdir(parents=True, exist_ok=True)
    (TRY / "heroes_new.json").write_text('{\n  "hyena_darts": { ' + first + ",\n" + ",\n".join(f'    "{k}": {json.dumps(v)}' for k, v in new.items() if isinstance(v, dict)) + " }\n}\n",
                                         encoding="utf-8", newline="\n")
    print(f"hero_hyena_darts: {wide} x {high}, arm {w} x {h}; its entry: {TRY / 'heroes_new.json'}")


def posed(arm_=4, kind="hyena_darts", **how):
    """The whole figure from the finished sheet and his new entry, as the game puts it together. At rest it holds his box 4 degrees down, and so the board."""
    import climb_heroes
    every = {**json.loads(H.BOOK.read_text(encoding="utf-8")), **json.loads((TRY / "heroes_new.json").read_text(encoding="utf-8"))}
    climb_heroes.JSON = TRY / "trial.json"
    climb_heroes.JSON.write_text(json.dumps(every), encoding="utf-8")
    return climb_heroes.posed(kind, 0, 0, arm_, 0, border=False, **how)


# --- the card: what it does, with both of them -----------------------------------------------------------------------------

def cards():
    """climb_cards.py, reading its inked figures from a folder of this job: two of its own and two new ones, kept as it keeps them."""
    folder = TRY / "ink"
    folder.mkdir(parents=True, exist_ok=True)
    os.environ["CARDS_INK"] = str(folder)
    import climb_cards as K
    K.TMP.mkdir(exist_ok=True)
    for n in ("hero_ranger", "foe_mossling"):
        shutil.copy2(HERE / "climb_cards_ink" / f"{n}.webp", folder)
    im = posed()
    im = im.crop(im.getbbox())
    im = H.rimmed(im, .0147 * im.height)
    im = H.to_high(im.crop(im.getchannel("A").point(lambda v: 255 * (v > 128)).getbbox()), 792)
    on = Image.new("RGBA", (im.width + 8, 800))
    on.paste(im, (4, 4))
    on.save(folder / "hero_hyena_darts.webp", quality=94, method=5)
    im = target(480, True)[0]
    im.crop(im.getbbox()).save(folder / "darts_left.webp", quality=94, method=5)
    return K


def bang(p, K, x, y, r, n, seed, low=.62, wild=.22):
    """A great one behind somebody: long and short points, no two alike."""
    R = random.Random(seed)
    g = [2 * math.pi * (i + R.uniform(-.22, .22)) / n for i in range(n)]
    far = [R.uniform(1 - wild, 1) for _ in range(n)]
    for k, (c, q) in enumerate(zip(K.HOT, (1, .78, .5))):
        pts = []
        for i in range(n):
            a = (g[i] + g[(i + 1) % n] + (2 * math.pi if i == n - 1 else 0)) / 2
            pts += [(x + r * q * far[i] * math.cos(g[i]), y + r * q * far[i] * math.sin(g[i])), (x + r * q * low * math.cos(a), y + r * q * low * math.sin(a))]
        p.path(K.poly(pts), c, 2.8 if k == 0 else 0)


def card():
    """ui_deed_darts: he has pasted it on a big one, every arrow of the Ranger's goes there, and the bang throws the small ones off."""
    K = cards()
    p = K.Pen(352, 214)
    K.ground(p, "hyena", .78, .5)
    bang(p, K, 284, 114, 102, 11, 5)
    K.fig(p, "hero_ranger", 98, 194, 132)
    K.fig(p, "hero_hyena_darts", 44, 208, 124)
    x, y = 272, 132
    K.fig(p, "foe_mossling", 288, 206, 132, flip=True)
    f, w, h = K.picture("darts_left", 88, .0145 * 88)
    p.raw(f'<image href="{f.as_uri()}" x="{x - w / 2:.2f}" y="{y - h / 2:.2f}" width="{w:.2f}" height="{h:.2f}" transform="rotate(6 {x} {y})"/>')
    for dx, dy, a in ((-31, -21, 15), (-37, 3, 1), (-28, 26, -14)):
        K.shaft(p, x + dx, y + dy, a, 46, True, z=1.2)
    for X, Y, a in ((200, 84, 12), (188, 157, -6)):
        K.shaft(p, X, Y, a, 44, z=1.15)
    K.sprout(p, 204, 50, 46, -34, "hurt", False)
    K.tadpole(p, 320, 44, 38, 26, "hurt", False, short=True)
    K.sprout(p, 196, 200, 40, -50, "hurt", 30)
    K.shoot(p.svg(), 352, 214, K.Z).resize((704, 428), Image.LANCZOS).convert("RGB").save(ART / "ui_deed_darts@2x.webp", quality=92, method=5)
    print("ui_deed_darts: 704 x 428")


# --- the raccoon's sack ------------------------------------------------------------------------------------------------
# Drawn where it hangs on him: in px of mon_cut_bramble_bandit, as he is painted (he looks right). The monsters are painted with the lamp at the upper left, because the
# game turns them round; so the one on his back is drawn turned round too and turned back at the end. The open one lies by itself and has its light at the upper right.

BANDIT = "mon_cut_bramble_bandit"
SHOULDER = (237, 457)                                           # his back shoulder, behind the cloak: the rope goes over it
CLOTH, HEM, LINING, LINEN, STRING, GRIP = "d8b27c", "ecd09c", "6b4a44", "8a7a8c", "f2e2b8", "6f4a38"
INKED = dict(wide=9, edge=10, side=26, shade=.24, lit=10, least=14)
RIM = 15                                                        # the line the game lays round him: 2.8 px at 178 px high, so much of his picture


class Layers:
    """Tables laid one on the other, each inked by itself: so a thin thing keeps its own colour between its lines."""
    def __init__(self, w, h, k=2):
        self.w, self.h, self.k = w, h, k
        self.im = Image.new("RGBA", (round(w * k), round(h * k)))

    def sheet(self):
        return Sheet(self.w, self.h, k=self.k)

    def put(self, t, **how):
        self.im.alpha_composite(t.done(**{**INKED, **how}))

    def bare(self, t):
        self.im.alpha_composite(t.picture())


def crease(t, T, pts, wide, inside=None):
    """A fold: a stroke that begins thick and runs out."""
    t.lay(T(strip(pts, [wide, wide * .8, 1.5], 12)), HOLE, inside=inside, keep=True)


def patch(L, T, at, turn_, w, h):
    """A piece of other cloth sewn on with a few big stitches."""
    P = lambda q: T(turned(np.array(q, float), turn_, to=at))
    t = L.sheet()
    a, b, c, d = (-w, -h * .90), (w * .90, -h), (w, h * .86), (-w * .92, h)
    t.lay(P([a, b, c, d]), LINEN)
    t.plane(P([(-w, h * .25), (w, h * .12), (w, h * 1.1), (-w, h * 1.1)]), (.84, .80, .86), inside=t.a.copy())
    L.put(t, edge=8, side=0, shade=0, lit=0)
    t = L.sheet()
    for (x0, y0), (x1, y1) in ((a, b), (b, c), (c, d), (d, a)):
        for u, tilt in ((.27, 3), (.73, -2)):
            x, y = x0 + (x1 - x0) * u, y0 + (y1 - y0) * u
            g = np.array([x1 - x0, y1 - y0]) / math.hypot(x1 - x0, y1 - y0)
            n = np.array([g[1], -g[0]]) * 14 + g * tilt
            t.lay(P(strip([(x - n[0], y - n[1]), (x + n[0], y + n[1])], [8, 8], 2)), STRING)
    L.bare(t)


def rope(L, T, pts, wide, step=24):
    """A twisted rope: slanting strokes across it."""
    t = L.sheet()
    form = T(strip(pts, [wide] * 2, 14))
    t.lay(form, STRING)
    L.put(t, edge=7, side=wide * .34, shade=.26, lit=0)
    t = L.sheet()
    keep = t.cover(form)
    c = curve(pts, 30, closed=False)
    d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    for u in np.arange(step * .5, d[-1], step):
        i = int(np.searchsorted(d, u))
        g = c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]
        g = g / max(np.linalg.norm(g), 1e-6)
        n = np.array([-g[1], g[0]])
        t.lay(T(strip([tuple(c[i] + n * wide * .5 - g * 7), tuple(c[i] - n * wide * .5 + g * 7)], [6, 6], 2)), HOLE, inside=keep)
    L.bare(t)


def handle(L, T, at, turn_, long):
    """What sticks out of it: a wooden handle, its grip wound with leather, a knob at the end. Of what, one does not know."""
    P = lambda q: T(turned(np.asarray(q, float)[:, :2], turn_, to=at))
    t = L.sheet()
    t.lay(P([(-21, 20), (21, 20), (21, -long), (-21, -long)]), OAKLIT)
    t.lay(P([(-24, -long * .42), (24, -long * .42), (24, -long), (-24, -long)]), GRIP)
    t.lay(P(C((-31, -long - 6), (-33, -long - 32), (-16, -long - 50), (16, -long - 50), (33, -long - 32), (31, -long - 6), (0, -long + 2))), OAKLIT)
    L.put(t, edge=8, side=13, lit=6)
    t = L.sheet()
    keep = t.cover(P([(-18, -long * .42), (18, -long * .42), (18, -long + 2), (-18, -long + 2)]))
    for u in np.arange(.50, 1.0, .125):
        t.lay(P(strip([(-26, -long * u + 9), (26, -long * u - 9)], [6, 6], 2)), HOLE, inside=keep)
    L.bare(t)


def full(L, T):
    """Tied with a rope, and hanging by it from his shoulder."""
    handle(L, T, (84, 322), -24, 128)
    # its mouth: the cloth above the knot
    t = L.sheet()
    mouth = np.concatenate([curve([(50, 378), (28, 338), (4, 306)], 8, closed=False), np.array([(34, 288), (58, 310), (88, 284), (118, 308), (150, 284), (192, 304)]),
                            curve([(192, 304), (182, 350), (142, 378)], 8, closed=False)])
    t.lay(T(mouth), CLOTH)
    t.plane(T(np.array([(118, 270), (200, 270), (200, 400), (106, 400)])), inside=t.a.copy())
    for q in ([(62, 384), (52, 346), (38, 322)], [(92, 384), (90, 350), (88, 318)], [(124, 384), (132, 348), (146, 320)]):
        crease(t, T, q, 11)
    L.put(t)
    # its belly: round, and two hard things push at it from inside
    t = L.sheet()
    whole = C((50, 384, 1), (14, 414), (-60, 430), (-140, 428), (-218, 436, 1), (-256, 520), (-286, 610), (-288, 700), (-252, 790), (-166, 846), (-66, 866), (26, 880, 1),
              (96, 846), (158, 796), (200, 720), (216, 620), (208, 520), (174, 436), (142, 384, 1))
    t.lay(T(whole), CLOTH)
    keep = t.cover(T(whole))
    t.plane(T(C((300, 380), (136, 430), (112, 560), (118, 690), (50, 780), (-110, 806), (-250, 752), (-300, 740), (-260, 920), (300, 920))), inside=keep)
    t.plane(T(np.array([(-218, 436), (-60, 430), (-20, 440), (-60, 476), (-128, 500), (-176, 528), (-256, 520)])), .20, inside=keep)
    for q, w in (([(60, 392), (18, 448), (-52, 496)], 14), ([(82, 392), (62, 470), (14, 560)], 15), ([(106, 392), (116, 470), (110, 560)], 14), ([(130, 392), (164, 452), (180, 530)], 12),
                 ([(-210, 446), (-164, 500), (-140, 560)], 12), ([(22, 872), (18, 826), (-4, 786)], 11), ([(30, 872), (62, 824), (74, 780)], 10)):
        crease(t, T, q, w, keep)
    L.put(t)
    patch(L, T, (-142, 656), 9, 66, 58)
    # the rope: over the shoulder, and twice round the neck
    rope(L, T, [(120, 386), (176, 410), (282, 488)], 34)
    for y, a in ((394, 5), (372, -2)):
        rope(L, T, [(40, y - a), (96, y + 7), (154, y + a)], 28, 21)


@functools.cache
def on_him():
    """road_sack, and where the corner (0, 0) of his own picture lies on it."""
    w, h, ox, oy, k = 720, 860, 350, -60, 2                     # the table: his (0, 0) lies at ox, oy
    L = Layers(w, h, k)
    full(L, lambda p: np.asarray(p, float)[:, :2] * (-1, 1) + (w - ox, oy))
    b = L.im.getbbox()
    im = H.rimmed(L.im, RIM * k)
    air = RIM * k + 6
    out = Image.new("RGBA", (-(-im.width // (4 * k)) * 4 * k, -(-im.height // (4 * k)) * 4 * k))
    out.paste(im, (0, 0))
    # Turned back round, the table's right edge is its left one.
    return flat(out, k).transpose(Image.FLIP_LEFT_RIGHT), (round(ox - w + (b[0] - air + out.width) / k), round(oy - (b[1] - air) / k))


def empty(L, T):
    """The same one on the ground: it has sunk down on its belly, its mouth hangs open to us and is dark inside, the rope has come off. y = 0 is the ground."""
    rope(L, T, [(-300, -12), (-252, -25), (-206, -12), (-160, -14)], 27)
    t = L.sheet()
    whole = C((-130, -176), (-196, -128), (-234, -72), (-232, -24), (-204, 0, 1), (292, 0, 1), (300, -12, 1), (270, -42), (256, -84), (226, -122), (182, -150), (126, -196), (0, -230))
    t.lay(T(whole), CLOTH)
    keep = t.cover(T(whole))
    t.plane(T(C((-320, -96), (-180, -84), (-60, -58), (60, -40), (180, -34), (330, -34), (330, 60), (-320, 60))), inside=keep)
    t.plane(T(C((-190, -150), (-130, -104), (-84, -84), (-30, -94), (14, -120), (56, -132), (104, -138), (150, -170), (60, -260), (-120, -240))), inside=keep)     # under its hem
    t.plane(T(np.array([(120, -210), (190, -152), (266, -84), (300, -12), (250, -52), (206, -94), (150, -130), (100, -150)])), .20, inside=keep)
    for q, w in (([(-120, -116), (-136, -84), (-170, -52)], 13), ([(-30, -116), (-40, -78), (-66, -46)], 14), ([(44, -146), (56, -104), (40, -66)], 14), ([(112, -160), (134, -126), (176, -102)], 13),
                 ([(288, -12), (240, -36), (190, -32)], 13), ([(-226, -22), (-188, -32), (-152, -26)], 11)):
        crease(t, T, q, w, keep)
    L.put(t)
    patch(L, T, (118, -66), 5, 44, 33)
    # its mouth: a soft hem, and at the front it has fallen over
    hem = C((-172, -196), (-150, -236), (-92, -262), (-20, -270), (56, -262), (116, -246), (146, -214), (136, -180), (98, -156), (52, -150), (10, -138), (-34, -112), (-84, -102), (-130, -120), (-164, -156))
    hole = C((-138, -200), (-116, -226), (-70, -242), (-12, -248), (52, -242), (98, -228), (114, -206), (98, -186), (54, -178), (6, -168), (-44, -154), (-92, -152), (-126, -172))
    t = L.sheet()
    t.lay(T(hem), HEM)
    keep = t.cover(T(hem))
    t.plane(T(np.array([(-300, -300), (-120, -300), (-96, -60), (-300, -60)])), inside=keep)
    t.lay(T(hole), LINING)                                      # its far wall from inside, and the dark before it
    t.lay(T(hole + (4, 20)), HOLE, inside=t.cover(T(hole)))
    for q in ([(-96, -148), (-100, -126), (-92, -108)], [(0, -164), (8, -150), (6, -140)], [(84, -182), (94, -170), (94, -158)]):
        crease(t, T, q, 9, keep * (1 - t.cover(T(hole))))
    L.put(t, side=14)


def on_the_ground():
    """road_sack_open: its lower edge is the ground."""
    k = 2
    L = Layers(740, 400, k)
    empty(L, lambda p: np.asarray(p, float)[:, :2] + (380, 330))
    im = H.rimmed(L.im, RIM * k)
    b = im.getbbox()
    im = im.crop((b[0] - 2, b[1] - 2, b[2] + 2, b[3]))
    out = Image.new("RGBA", (-(-im.width // (4 * k)) * 4 * k, -(-im.height // (4 * k)) * 4 * k))
    out.paste(im, ((out.width - im.width) // 2, out.height - im.height))
    return flat(out, k)


def sack():
    im, at = on_him()
    H.kept("road_sack", im)
    w, h = Image.open(ART / f"{BANDIT}@2x.webp").size
    print(f"  as big as on {BANDIT} ({w} x {h}), whose corner (0, 0) lies at {at} of it. Its own point {SHOULDER[0] + at[0], SHOULDER[1] + at[1]} belongs on his shoulder, as he is painted:"
          f" {SHOULDER[0] / w - .5:+.3f} of his picture's width from its middle, {1 - SHOULDER[1] / h:.3f} of its height from its lower edge. The sack is {im.width / w:.3f} of his picture's width")
    H.kept("road_sack_open", on_the_ground())


def signs():
    subprocess.run([sys.executable, str(HERE / "climb_kit.py"), "ln_recruit", "ln_talents", "ln_skill", "ln_weapon"], check=True)


# --- to look at --------------------------------------------------------------------------------------------------------

SLATE, PALE = (38, 32, 47, 255), (222, 214, 198, 255)
HEAD = {"mon_cut_mossling": (162, .12, .47, 1.25), "mon_cut_thornback_boar": (186, .21, .60, 1)}         # how high, where the face goes and how big: RoadKits.cs, RoadFoeFace.cs


def art(key):
    return Image.open(ART / f"{key}@2x.webp").convert("RGBA")


def sized(im, w=None, h=None, s=None):
    s = s or (w / im.width if w else h / im.height)
    return im.convert("RGBa").resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS).convert("RGBA")


def thief(loaded=True, turn=False):
    """The raccoon with the line the game lays round him, with the sack behind him or without."""
    im, out, X, Y = art(BANDIT), Image.new("RGBA", (1340, 1060)), 400, 60
    b = im.getbbox()
    if loaded:
        s, at = on_him()
        out.alpha_composite(s, (X - at[0], Y - at[1]))
    out.alpha_composite(H.rimmed(im, RIM), (X + b[0] - RIM - 6, Y + b[1] - RIM - 6))
    out = out.crop(out.getbbox())
    return out.transpose(Image.FLIP_LEFT_RIGHT) if turn else out


def faced(key, name, block):
    """A big one with a picture on his face as the fight puts it there now, for a block of this size; he looks to the left."""
    tall, x, y, z = HEAD[name]
    im = art(name)
    b = im.getbbox()
    im = H.rimmed(im, RIM).transpose(Image.FLIP_LEFT_RIGHT)
    w, h = b[2] - b[0], b[3] - b[1]
    f = sized(art(key), w=round((64, 84, 120)[block - 1] * z * h / tall))
    im.alpha_composite(f, (max(0, round(im.width / 2 - x * w - f.width / 2)), max(0, round(im.height - RIM - 6 - y * h - f.height / 2))))
    return im


def look():
    """Everything big, and as small as it is used, on a dark and on a light ground; beside each the old one of its kind."""
    TRY.mkdir(parents=True, exist_ok=True)
    who = {k: (lambda im: im.crop(im.getbbox()))(posed(kind=k)) for k in ("hyena_darts", "hyena_box")}
    who["hyena_darts"].save(TRY / "hyena_with_board.png")
    im = posed(size=(1500, 1300), foot=(620, 1180))
    on = Image.new("RGBA", im.size, PALE)
    on.alpha_composite(im)
    sized(on.crop((580, 700, 1240, 1140)), s=3).convert("RGB").save(TRY / "hand_3x.jpg", quality=92)
    on = Image.new("RGBA", thief().size, PALE)
    on.alpha_composite(thief())
    on.convert("RGB").save(TRY / "raccoon_with_sack.jpg", quality=92)
    lined = {k: H.rimmed(im, 2.8 / 180 * 1000) for k, im in who.items()}
    small = 120 / (art(BANDIT).getbbox()[3] - art(BANDIT).getbbox()[1])           # the raccoon 120 px high
    both = lambda *q: [sized(thief(*q, turn=v), s=small) for v in (False, True)]
    # (its picture, how high; as small as it is used; the old one of its kind, and that as small)
    rows = [("road_darts: 70 and 110 px", art("road_darts"), 400, [sized(art("road_darts"), h=q) for q in (70, 110)], art("road_face"), [sized(art("road_face"), h=q) for q in (70, 110)]),
            ("on two big ones, as the fight puts it there (three joined; one)", faced("road_darts", "mon_cut_mossling", 3), 400, [sized(faced("road_darts", "mon_cut_thornback_boar", 1), h=150)],
             faced("road_face", "mon_cut_mossling", 3), [sized(faced("road_face", "mon_cut_thornback_boar", 1), h=150)]),
            ("weapon_darts: 60 px", art("weapon_darts"), 400, [sized(art("weapon_darts"), h=60)], art("weapon_box"), [sized(art("weapon_box"), h=60)]),
            ("hero_hyena_darts: 130 px", lined["hyena_darts"], 460, [sized(lined["hyena_darts"], h=130)], lined["hyena_box"], [sized(lined["hyena_box"], h=130)]),
            ("road_sack on the raccoon: 120 px, as painted and as he comes", thief(), 440, both(), thief(False), both(False)),
            ("road_sack, road_sack_open: as big as on him, and the open one three times that", art("road_sack"), 400, [sized(art("road_sack_open"), s=small * q) for q in (1, 3)],
             art("road_box"), [sized(art("road_box"), h=60)]),
            ("ui_deed_darts: 170 px", art("ui_deed_darts"), 270, [sized(art("ui_deed_darts"), w=170)], art("ui_deed_box"), [sized(art("ui_deed_box"), w=170)])]
    half = 1330
    high = sum(r[2] + 50 for r in rows) + 420
    out = Image.new("RGBA", (half * 2, high), SLATE)
    out.paste(PALE, (half, 0, half * 2, high))
    d = ImageDraw.Draw(out)
    y = 16
    for name, big, h, few, old, oldfew in rows:
        for X, ink in ((0, (236, 226, 204, 255)), (half, (40, 30, 44, 255))):
            d.text((X + 16, y), name, fill=ink, font_size=20)
            x = X + 16
            for im, lot in ((big, few), (old, oldfew)):
                im = sized(im, h=h)
                out.alpha_composite(im, (x, y + 30))
                x += im.width + 14
                yy = y + 30
                for q in lot:
                    out.alpha_composite(q, (x, yy))
                    yy += q.height + 12
                x += max(q.width for q in lot) + 14
            if x - X > half:
                print(f"  {name}: {x - X} px wide, more than {half}")
        y += h + 50
    # the signs: big, at 26, 22 and 18 px, and those at 22 px four times enlarged
    new, olds = ("recruit", "talents", "skill", "weapon"), ("heroes", "tree", "shop", "melee", "magic", "support")
    for X, tone in ((0, (244, 234, 212)), (half, (44, 34, 52))):
        d.text((X + 16, y), "ui_ln_recruit, talents, skill, weapon; then heroes, tree, shop, melee, magic, support: 26, 22, 18 px; 22 px enlarged", fill=(*tone, 255), font_size=20)
        x = X + 16
        for i, n in enumerate(new + olds):
            im = art(f"ui_ln_{n}")
            im = Image.merge("RGBA", (*[Image.new("L", im.size, v) for v in tone], im.getchannel("A")))
            out.alpha_composite(sized(im, h=100), (x, y + 34))
            for q, dy in ((26, 146), (22, 180), (18, 210)):
                out.alpha_composite(sized(im, h=q), (x + 37, y + dy))
            out.alpha_composite(sized(im, h=22).resize((88, 88), Image.BICUBIC), (x + 6, y + 240))
            x += 124 + (30 if i == len(new) - 1 else 0)
    out.convert("RGB").save(TRY / "look.jpg", quality=92)
    print(f"{TRY / 'look.jpg'}: {out.width} x {out.height}")


ALL = board, sheet, card, sack, signs, look

if __name__ == "__main__":
    asked = sys.argv[1:]
    if unknown := set(asked) - {f.__name__ for f in ALL}:
        sys.exit(f"not known: {', '.join(sorted(unknown))}. There is {', '.join(f.__name__ for f in ALL)}.")
    for f in ALL:
        if not asked or f.__name__ in asked:
            f()
