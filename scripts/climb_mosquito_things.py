#!/usr/bin/env python3
"""What flies and stands round the Mosquito, the ninth hero (2026-12-27, the designer's "I'd like one speedy hero, with life steal on hits"): himself as a dozen little
ones for his swarm, the drop that flies from him to whoever drinks it, the straw that he sticks into the head of the biggest one, the bump where he has stung, and nine monsters
that he has drunk dry, like a juice carton that somebody has sucked flat. Drawn by hand here on the table of climb_hare_things.py, in the hand of all the others: flat colours,
light and shade as planes with hard edges, a dark line round everything, thick outside and thin inside. The nine are the game's own figures, folded up here (DRY); after one of them
has changed in climb_foes.py or climb_penguins.py its dry one is made anew. The Mosquito himself, his weapons and his blocks: climb_mosquito.py.

  python scripts/climb_mosquito_things.py game                  all of it into src/assets/art, a minute. Then python scripts/unity_art.py
  python scripts/climb_mosquito_things.py game road_drop        only these
  python scripts/climb_mosquito_things.py <folder> [name ...]   only to look: every piece big, and as big as in a fight `together.png` and `dry.png`, the nine beside themselves

One design px is one px of the picture. Light from the upper right. The two little ones lie on their picture at the very same place, only their wings go up and down. The
straw stands upright, its open lower end is the picture's lowest edge (the game puts it into a head), its short end is bent to the right as on the weapon. Whoever is dry looks to
the left and stands on his picture's lower edge, the middle of his feet in the middle; 2 px for one of the road, 3 for sprout, tadpole, penguin and the bump.
"""
import cmath
import math
import sys
import tempfile
from functools import lru_cache
from pathlib import Path
from unittest.mock import patch

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import curve, ink, oval, strip, turned  # noqa: E402
from climb_flat import inky, islands  # noqa: E402
from climb_hare_things import Board, finished  # noqa: E402
from climb_hyena import ART, HOLE, kept, rimmed, rimmed_on, to_high  # noqa: E402

VIOLET, LIT, SHADE, DEEP = "c300ff", "e29bff", "8a0fc0", "3f0a63"        # his colour, the light on it, in the shade, the deepest
CREAM, PALE, WING, VEIN = "f3e2bd", "fff6e0", "ede6fb", "b9a3dc"
DARK, BOOT, STEEL, BRONZE = "2a2233", "7a4a2c", "dfe6f2", "d99a3c"
DIM = (.70, .64, .80)                                                    # a side in the shade


# --- a little one of his swarm, 132 x 108: seen about 50 px wide, so there is nothing on him that is not needed -----------------

def wing(t, x, y, a, long=48, wide=20, far=False):
    """A drop of pale paper, its narrow end at (x, y), pointing towards a."""
    T = lambda p: turned(np.asarray(p, float)[:, :2], a, to=(x, y))
    t.piece(T(curve([(-3, 0), (long * .34, -wide * .40), (long * .74, -wide * .52), (long, -wide * .10), (long * .84, wide * .42), (long * .36, wide * .30)], 10)), "c9bbe8" if far else WING, 4)
    if not far:
        t.lay(T(strip([(7, 0), (long * .5, -wide * .06), (long * .82, wide * .02)], [3, 3, 1.4], 8)), VEIN)


def gnat(t, up):
    limb = lambda pts, wide: strip(pts, wide, 10)
    # the far wing, and what trails behind him: two thin legs in big boots
    wing(t, 45, 57, -141 if up else 168, 42 if up else 40, 18, True)
    for pts, foot, a in (([(38, 72), (28, 84), (17, 86)], (14, 87), 12), ([(43, 74), (38, 88), (28, 95)], (25, 96), 4)):
        t.piece(limb(pts, [5.5, 5.5, 5.5]), DARK, 0)
        t.piece(turned(curve([(7, -5), (8, 2), (4, 6), (-6, 6), (-8, 1), (-2, -2)], 8), a, to=foot), BOOT, 0)
    # his belly, long and thin and striped
    B = lambda p: turned(np.asarray(p, float)[:, :2], -12, to=(38, 67))
    belly = B(curve([(9, -8), (0, -9.5), (-15, -7), (-29, 1), (-15, 7), (0, 8.5), (9, 8)], 10))
    t.piece(belly, CREAM, 4)
    keep = t.cover(belly)
    for u in (-4.5, -15.5):
        t.lay(B(strip([(u, -12), (u - 1.5, 0), (u, 12)], [5, 5, 5], 6)), DARK, inside=keep)
    # his jacket, the sash
    body = curve([(38, 58), (48, 53), (58, 58), (59, 70), (51, 79), (40, 78), (34, 68)], 10)
    t.piece(body, PALE, 4)
    t.lay(strip([(30, 68), (39, 75), (49, 82)], [6.5, 6.5, 6.5], 8), VIOLET, inside=t.cover(body))
    # feelers like the plumes on a hat
    for pts, c in (([(52, 27), (47, 19), (38, 16), (27, 18)], SHADE), ([(61, 25), (59, 16.5), (51, 11.5), (39, 11)], VIOLET)):
        t.piece(limb(pts, [3.4, 7.5, 10, 3]), c, 0)
        t.lay(limb(pts[:3] + [(pts[3][0] + 5, pts[3][1])], [2.4, 2.4, 2, 1.2]), LIT)
    # the arm stretched out, the blade before him
    t.piece(np.array([(74, 79), (118, 73.4), (125.5, 74), (119, 78), (75, 86)]), STEEL, 4)
    t.piece(limb([(50, 64), (55, 76), (69, 82)], [7, 7, 6.5]), DARK, 3)
    t.piece(turned(oval(0, 0, 5, 9.5), -8, to=(74, 82.5)), VIOLET, 4)
    # his white ruff
    t.piece(turned(curve([(-15, 0), (-13, -7), (0, -9), (13, -7), (15, 0), (12, 5), (7.5, 3), (4, 7), (-1, 4), (-5, 7.500), (-9, 3.5), (-13, 5)], 6), -8, to=(54, 64)), "ffffff", 3)
    # the needle, its root in his colour, its last quarter dark; the head, the pale face
    t.piece(np.array([(72, 38.5), (99, 44.4), (118, 49.4), (118.3, 51.4), (98, 50.4), (72, 47.5)]), CREAM, 4)
    t.lay(np.array([(105, 45.6), (118, 49.4), (118.3, 51.4), (105, 51.2)]), DARK)
    t.piece(np.array([(70, 35.5), (89, 41.8), (89, 48.4), (70, 50)]), VIOLET, 0)
    head = curve([(57, 23), (70, 26), (78, 37), (76, 50), (66, 61), (53, 62), (41, 53), (37, 39), (44, 28)], 10)
    t.piece(head, VIOLET, 4)
    keep = t.cover(head)
    t.lay(curve([(48, 24), (41, 37), (46, 52), (60, 63), (48, 65), (33, 54), (33, 36)], 10), SHADE, inside=keep)
    t.lay(curve([(59, 31), (70, 29), (84, 38), (82, 54), (68, 66), (55, 58), (52, 42)], 10), CREAM, inside=keep)
    # one big eye, its lid half down: he is far too good for this; and the tip of his moustache
    ball = oval(67.5, 42.5, 9.2, 9.6)
    t.lay(oval(67.5, 42.5, 11.2, 11.6), HOLE)
    t.lay(ball, "ffffff")
    keep = t.cover(ball)
    t.lay(oval(71.4, 44.8, 3.7, 4.2), HOLE, inside=keep)
    t.lay(np.array([(50, 24), (86, 24), (86, 43.4), (50, 38.6)]), SHADE, inside=keep)
    t.lay(np.array([(50, 36.8), (86, 41.6), (86, 44.8), (50, 40)]), HOLE, inside=keep)
    t.lay(strip([(78, 52.4), (71, 57.6), (61, 56.8), (56.5, 52)], [4, 4.6, 3.2, 1.8], 8), HOLE)
    # the near wing lies over him when it goes down
    wing(t, 43, 60, -112 if up else 128, 49, 21)


def gnat_up(t): gnat(t, True)


def gnat_down(t): gnat(t, False)


# --- the drop that flies from him to whoever drinks, 34 x 44 ---------------------------------------------------------------------

def drop(t):
    shape = curve([(17, 4, 1), (22, 14), (28.5, 23), (29.5, 30), (25, 37), (17, 40), (9, 37), (4.5, 30), (5.5, 23), (12, 14)], 10)
    t.lay(shape, VIOLET)
    keep = t.cover(shape)
    t.lay(curve([(14, 6), (9, 22), (12, 33), (22, 41), (8, 44), (-2, 34), (0, 20)], 10), SHADE, inside=keep)
    t.lay(curve([(20.5, 18), (24, 22), (25.5, 28), (23.6, 30), (21.6, 27), (19.6, 21.5)], 8), "ffffff", inside=keep)


# --- the long straw, 190 x 720 ---------------------------------------------------------------------------------------------------

TUBE, PITCH = 50, 88                                                    # how wide it is, how high one turn of its stripe


def striped(t, T, y0, y1, shift=0, wide=TUBE):
    """A tube of paper from y0 down to y1, its middle at x = 0 before `T` puts it there: the stripe runs round and round it, its left side in the shade, one hard light."""
    w = wide / 2
    tube = T([(-w, y0), (w, y0), (w, y1), (-w, y1)])
    t.piece(tube, "fbf4ff", 7)
    keep = t.cover(tube)
    x = np.linspace(-w, w, 15)
    lift = -wide * .62 * (x / w * .5 + .5) - 5 * np.sqrt(np.clip(1 - (x / w) ** 2, 0, 1))        # a line round a tube, seen a little from above
    y = y0 - PITCH + shift
    while y < y1 + PITCH:
        t.lay(T([*zip(x, y + lift), *zip(x[::-1], y + PITCH * .5 + lift[::-1])]), VIOLET, inside=keep)
        y += PITCH
    t.plane(T([(-w - 9, y0 - 9), (-w * .42, y0 - 9), (-w * .42, y1 + 9), (-w - 9, y1 + 9)]), DIM, inside=keep)
    t.plane(T([(w * .34, y0 - 9), (w * .62, y0 - 9), (w * .62, y1 + 9), (w * .34, y1 + 9)]), .45, inside=keep)


def long_straw(t):
    x, top, foot = 44, 150, 708
    bend, folds, step = 64, 5, 15
    at, a, rings = np.array((x, float(top))), 0.0, []
    for i in range(folds):
        a = bend * (i + .5) / folds
        at = at + step * np.array((math.sin(math.radians(a)), -math.cos(math.radians(a))))
        rings.append((at.copy(), a))
    # the short end lies behind the folds; its mouth is open
    end = lambda p: turned(np.asarray(p, float)[:, :2], bend, to=at)
    striped(t, end, -84, 4, 30)
    t.piece(end(oval(0, -84, TUBE / 2, 9)), PALE, 7)
    t.lay(end(oval(0, -84, TUBE / 2 - 6, 5)), DEEP)
    striped(t, lambda p: np.asarray(p, float)[:, :2] + (x, 0), top, foot)
    for (p, a) in rings:
        T = lambda q: turned(np.asarray(q, float)[:, :2], a, to=p)
        w = TUBE / 2 + 3
        fold = T(curve([(-w, -6), (0, -8.5), (w, -6), (w + 2, 0), (w, 6), (0, 8.5), (-w, 6), (-w - 2, 0)], 6))
        t.piece(fold, "fbf4ff", 6)
        t.plane(T([(-w - 9, -20), (-w * .3, -20), (-w * .3, 20), (-w - 9, 20)]), DIM, inside=t.cover(fold))
    # open below: one looks a little under its edge
    t.piece(oval(x, foot, TUBE / 2, 7), DEEP, 7)


# --- where he has stung, 102 x 78: 3 px for one of the road ----------------------------------------------------------------------

def bump(t):
    """Seen from the side and flat underneath, it sits on a head. The same one as on the sign ui_ic_itch."""
    shape = curve([(14, 69, 1), (9.8, 55), (21.5, 23.5), (51, 9.5), (80.5, 23.5), (92.2, 55), (88, 69, 1)], 10)
    t.lay(shape, "ee6a6a")
    keep = t.cover(shape)
    t.lay(curve([(-4, 84, 1), (-4, 40), (14, 8), (44, 4), (31, 26), (28, 50), (40, 84, 1)], 10), "b8383f", inside=keep)
    t.lay(curve([(65, 20), (78, 28), (85, 45), (77, 45), (68, 37)], 10), "ffc0b0", inside=keep)
    # the hole the needle left, still bright
    t.lay(oval(51, 22.5, 9.5, 7.5), "8f2430", inside=keep)
    t.lay(oval(51, 21.5, 5.4, 4.6), "fff6e0", inside=keep)


# --- whoever he has drunk dry, `road_dry_<kind>` ---------------------------------------------------------------------------------
# None of them is drawn a second time. The sheets of the figure as it stands in the game are fetched flat, before their ink and without eyes and mouth, and laid anew between folds, as a
# juice carton lies there that somebody has sucked empty: what is hard on it is pushed together fold on fold (`stack`, `along`), what is soft hangs (`limp`). Only then comes the ink, as
# wide as on the standing one: a line that is pushed together along with its picture gets thin. The dark line round the outside is in the picture, the game lays none round these.
# Places are complex numbers in px of the road, y down: on the standing one from its upper left corner, on the dry one from the spot on the ground where it stands.

KIN = dict(sprout=("mini_cut_sprout", 96), tadpole=("mini_cut_tadpole", 92), penguin=("mini_cut_penguin", 96), bandit=("mon_cut_bramble_bandit", 178), mossling=("mon_cut_mossling", 162),
           boar=("mon_cut_thornback_boar", 186), toad=("mon_cut_mire_toad", 158), lurker=("mon_cut_bog_lurker", 104), revenant=("mon_cut_sunken_revenant", 208))   # its picture, how high there
LITTLE = ("sprout", "tadpole", "penguin")                               # these have 3 px for one of the road, the others 2
AIR = 8                                                                 # empty px round the sheets of a figure


def piece_of(kind, part, c, x0, y0, x1, y1):
    """To which piece a sheet of climb_foes.py belongs: its part there, its colour, where it lies on that drawing. None: an eye, a mouth, or only in the way."""
    dark, tooth = c == "1d1530", c == "fbf1dc"
    if kind == "bandit" and part == "arm" and c in ("a476bd", "d3b2e0"): return "thorn"
    if kind == "bandit" and part == "head": return None if tooth or dark and x1 < 312 else "nose" if dark else part if y0 > 40 else "ear 1" if x1 < 190 else "ear 2"
    if kind == "mossling" and part == "face": return None if dark or tooth else "brow"
    if kind == "mossling" and part == "body" and c == "356a3c" and x1 - x0 < 120: return None
    if kind == "boar" and part == "body" and c in ("6e2434", "a8413f"): return "mane"
    if kind == "boar" and part == "head": return None if c == "2e3850" else "ear" if y1 < 200 and x1 < 620 else "far ear" if c == "435271" else part
    if kind == "toad": return None if part == "tongue" or c == "4a1d38" else "weeds" if c in ("3f8f58", "d9a63c") else part
    if kind == "revenant" and part == "blade arm" and c in ("a3abb9", "d5dae0", "b9683f", "8a4a35", "6b3a35"): return "cleaver"
    if kind == "revenant" and part == "body" and x0 > 380 and y1 < 190: return "far shoulder"
    return part


def big_one(kind):
    import climb_foes as F

    class Bare(F.Sheet):
        def lay(self, shape, colour, *a, **how):
            was = self.part
            q = np.concatenate([np.asarray(p, float)[:, :2] for p in (shape if isinstance(shape, list) else [shape])])
            self.part = piece_of(kind, was, colour, *q.min(0), *q.max(0))
            if self.part: super().lay(shape, colour, *a, **how)
            self.part = was
    with patch.multiple(F, Sheet=Bare, eye=lambda *a, **how: None, inkd=lambda c, a, name, dark, shade: (np.dstack([c, dark]), a)):
        got = F.laid(KIN[kind][0][8:])[0]
    return {p: (c[..., :3], a, c[..., 3]) for p, c, a in got}, F.HIGH / KIN[kind][1]


def small_one(kind):
    """The sprout and the tadpole are one painted picture each: their pieces by place and colour."""
    import climb_foes as F

    class Bare(F.Table):
        def lay(self, shape, colour, **how):
            if colour not in ("ffd04f", F.DARK, F.CREAM, "2f5230", "35206a"): super().lay(shape, colour, **how)

    class Enough(Exception): pass

    def stop(*got): raise Enough(*got)          # where the ink would come
    try:
        with patch.multiple(F, Table=Bare, inkd=stop): F.painted(kind)
    except Enough as e: c, a = e.args[:2]
    k = F.HIGH / KIN[kind][1]
    ys, xs = np.where(a > .3)
    y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32)
    x, y, on = (x - xs.min()) / k, (y - ys.min()) / k, a > .5
    like = lambda col: on & (np.abs(c - ink(col)).max(-1) < .1)
    one = lambda m, col: (np.broadcast_to(ink(col), c.shape), m.astype(np.float32), 0 * a)
    out = {}
    if kind == "sprout":
        skin, horn, thorn = "7b983c", "d8b98a", like("d8b98a")
        ball, thorns = ((x - 33.3) / 33.3) ** 2 + ((y - 53) / 30.2) ** 2, ((38, 49.5, -1, 40), (50, 60.2, 26, 60), (59.6, 70, 38, 60))
        out["leaf"] = one(on & ~thorn & (((y < 21) & (x > 11) & (x < 31) & (ball > 1.03)) | ((abs(x - 18.6) < 1.8) & (y > 20) & (y < 28))), skin)
        out["feet"] = np.where((c.max(-1) > .24)[..., None], ink("55504f"), ink("1f1a2c")), (on & (y > 68) & ((c.max(-1) < .42) | (ball > 1))).astype(np.float32), 0 * a
        out["body"] = one(ball < 1, skin)
    else:
        skin, horn, thorn = "7650bd", "4b3090", like("4b3090")
        ball, thorns = ((x - 45.3) / 45.6) ** 2 + ((y - 36.6) / 36.8) ** 2, ((60, 70, -1, 10), (72, 81, -1, 16))
        out["tail"] = one(on & ~thorn & (x > 84) & (y > 26) & (y < 56), skin)
        out["feet"] = one(on & (ball > 1) & (y > 60) & (x < 88), skin)
        out["body"] = np.where((thorn & (x > 54) & (x < 80) & (y > 21) & (y < 54))[..., None], ink(horn), ink(skin)), (ball < 1).astype(np.float32), 0 * a
    for i, (x0, x1, y0, y1) in enumerate(thorns): out[f"thorn {i + 1}"] = one(thorn & (x > x0) & (x < x1) & (y > y0) & (y < y1), horn)
    return out, k


def penguin():
    """The round one of the gang, plain: without the scar. Its sheets are SVG, so Edge paints them, eight little pictures in one."""
    import climb_penguins as P
    from climb_svg import shoot
    got = []

    class Bare(P.Pen):
        def part(self, pts, base, shade, light=None, sh=16, li=6, line=0, over=(), cut=None):
            n = len(self.out)
            super().part(pts, base, base, None, sh, li, 0, [(o, c, c) for o, c, _ in over], cut)
            got.append("".join(self.out[n:]))

        def flat(self, pts, col, line=0, cut=None):
            n = len(self.out)
            super().flat(pts, col, 0, cut)
            if col == P.MOUTH: got.append("".join(self.out[n:]))
    P.penguin(Bare("dry", P.BUILDS["round"]["k"]), "round", **P.POSES["round"])
    names, n = {"tail": got[:1], "crest": got[1:3], "far leg": got[3:5], "near leg": got[5:7], "far wing": got[7:8], "body": got[8:9], "beak": got[9:12], "near wing": got[12:]}, P.CELL
    cells = "".join(f'<svg x="{i % 4 * n}" y="{i // 4 * n}" width="{n}" height="{n}">{"".join(q)}</svg>' for i, q in enumerate(names.values()))
    with tempfile.TemporaryDirectory() as tmp:
        f = Path(tmp) / "pieces.png"
        shoot(f'<svg xmlns="http://www.w3.org/2000/svg" width="{n * 4}" height="{n * 2}">{cells}</svg>', f, n * 4, n * 2, 2, True)
        with Image.open(f) as im: q = np.asarray(im.convert("RGBA"), np.float32) / 255
    n *= 2
    q = {p: q[i // 4 * n:(i // 4 + 1) * n, i % 4 * n:(i % 4 + 1) * n] for i, p in enumerate(names)}
    return {p: (c[..., :3], c[..., 3], 0 * c[..., 3]) for p, c in q.items()}, 10


def sheets(kind):
    """The figure as it stands in the game, piece by piece: {piece: its colours times its cover, its cover, the shadows on it (h, w, 5)}, and how many px it has for one of the road."""
    got, k = penguin() if kind == "penguin" else small_one(kind) if kind in LITTLE else big_one(kind)
    ys, xs = np.where(np.max([a for _, a, _ in got.values()], 0) > .3)
    cut = np.s_[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    return {p: np.pad(np.dstack([c * a[..., None], a, d * a])[cut], ((AIR, AIR), (AIR, AIR), (0, 0))).astype(np.float32) for p, (c, a, d) in got.items()}, k


# A fold: where it lies on the standing one and where on the dry one, each from its left to its right end, seen from the first fold of its piece to the last.

def across(x, y, half, a): return complex(x, -y) - half * cmath.exp(1j * math.radians(a)), complex(x, -y) + half * cmath.exp(1j * math.radians(a))


def stack(*rows):
    """Folds that lie on one another: (how far down on the standing one, from where to where; on the dry one its middle, its height over the ground, half as wide as it is, its slope)."""
    return [((complex(x0, y), complex(x1, y)), across(*new)) for y, x0, x1, *new in rows]


def along(*rows):
    """Folds side by side, for somebody long: (where on the standing one, from which height to which; on the dry one its middle, its height over the ground, half as high as it is, its lean)."""
    return [((complex(x, y0), complex(x, y1)), across(X, Y, half, 90 + a)) for x, y0, y1, X, Y, half, a in rows]


def limp(root, tip, to, turn=0, bend=0, long=.7, wide=.7, at=(-.15, 0, .15, .3, .5, .7, .85, 1, 1.15)):
    """A piece that hangs at one end: its root and its tip on the standing one, where its root is now, how far it is turned there (clockwise), how much farther at its tip, and how long and
    how wide it still is. `at`: its folds, 0 its root, 1 its tip; `wide` may be another for each."""
    r, e = complex(*root), complex(*tip) - complex(*root)
    u = np.linspace(-1, 1.5, 251)
    way = np.cumsum(e * long * np.exp(1j * np.radians(turn + bend * np.clip(u, 0, 1)))) * .01
    n, out = 8j * e / abs(e), []
    for v, w in zip(at, wide if isinstance(wide, tuple) else [wide] * len(at)):
        m, q = complex(to[0], -to[1]) + np.interp(v, u, way) - way[100], n * w * cmath.exp(1j * math.radians(turn + bend * min(1, max(0, v))))
        out.append(((r + e * v - n, r + e * v + n), (m - q, m + q)))
    return out


def spot(plane, s, t):
    """A spot on the plane between two folds: `s` from their left ends to their right ones, `t` from the first fold to the second."""
    (a, b), (d, c) = plane
    return (a + (b - a) * s) * (1 - t) + (d + (c - d) * s) * t


def found(plane, p):
    """And back: `s` and `t` of the spots `p`."""
    (a, b), (d, c) = plane
    e, f, g, h = b - a, d - a, a - b + c - d, p - a
    turn = lambda u, v: (np.conj(u) * v).imag
    k2, k1, k0 = turn(g, f), turn(e, f) + turn(h, g), turn(h, e)
    w = k1 * k1 - 4 * k0 * k2
    root, best = np.sqrt(np.maximum(w, 0)), (np.full(p.shape, 99.), np.full(p.shape, 99.), np.full(p.shape, 1e6))
    with np.errstate(all="ignore"):
        for t in [-k0 / k1] if abs(k2) < 1e-6 * abs(turn(e, f)) else [(-k1 - root) / (2 * k2), (-k1 + root) / (2 * k2)]:
            s = ((h - f * t) / (e + g * t)).real
            far = np.where(w < 0, 1e6, abs(s - .5) + 50 * np.maximum(0, abs(t - .5) - .5))
            best = [np.where(far < best[2], new, old) for new, old in zip((s, t, far), best)]
    return best[:2]


def seen(im, p):
    """The picture (h, w, n) at the places `p`, in its own px."""
    x, y = np.clip(p.real, 0, im.shape[1] - 1.01), np.clip(p.imag, 0, im.shape[0] - 1.01)
    j, i = x.astype(int), y.astype(int)
    x, y = (x - j)[..., None], (y - i)[..., None]
    return ((im[i, j] * (1 - x) + im[i, j + 1] * x) * (1 - y) + (im[i + 1, j] * (1 - x) + im[i + 1, j + 1] * x) * y).astype(np.float32)


def folded(whole, k, folds, tones, P, K, thin):
    """A piece laid between its folds. `whole`: its cover. For every px of the table `P`: which px of the standing one lies there, how light its plane is, whether a line runs there."""
    n = len(folds) - 1
    at, tone, line, got = np.zeros(P.shape, complex), np.zeros(P.shape, np.float32), np.zeros(P.shape, np.float32), np.zeros(P.shape, bool)
    ys, xs = np.where(whole[4::8, 4::8, 0] > 0)
    rough = (xs * 8 + 4 - AIR + 1j * (ys * 8 + 4 - AIR)) / k
    half = [abs(b - a) for _, (a, b) in folds]
    for i in reversed(range(n)):                # the upper ones lie on the lower ones
        old, new = zip(*folds[i:i + 2])
        s, t = found(old, rough)
        m = (t > -.2) & (t < 1.2)
        if not m.any(): continue
        q, pad = (spot(new, s[m], t[m]) - P[0, 0]) * K, 4 * K
        box = np.s_[max(0, int(q.imag.min()) - pad):max(1, int(q.imag.max()) + pad), max(0, int(q.real.min()) - pad):max(1, int(q.real.max()) + pad)]
        s, t = found(new, P[box])
        ok = (abs(t - .5) < .504) & (abs(s - .5) < 4)
        if tones: s = .5 + (s - .5) / (1 - .28 * np.clip(t * (1 - t), 0, 1))        # its sides are drawn in between two folds
        q = np.where(ok, spot(old, s, t), -9) * k + AIR + AIR * 1j
        w = seen(whole, q)[..., 0] * ok
        for m in (w > .5, (w > .01) & (w <= .5) & ~got[box]):
            at[box][m], tone[box][m] = q[m], tones[i] if tones else 0
        m, ln = w > .5, np.zeros(w.shape, np.float32)
        for j in (i, i + 1) if tones else ():
            if 0 < j < n and tones[j - 1] != tones[j]:
                a, b = folds[j][1]
                wide = (2.3 if half[j] < .45 * (half[j - 1] + half[j + 1]) else 1.05) * thin           # folded in here, or out
                ln = np.maximum(ln, np.clip((wide / 2 - abs((np.conj(b - a) * (P[box] - a)).imag) / abs(b - a)) * K + .5, 0, 1))
        line[box][m] = ln[m]
        got[box] |= m
    return at, tone, line


def over(c, a, c2, a2):
    o = a2 + a * (1 - a2)
    return (c2 * a2[..., None] + c * (a * (1 - a2))[..., None]) / np.maximum(o, 1e-4)[..., None], o


def dry(kind):
    """One of the nine, as DRY has it: it looks to the left, stands on the lower edge of its picture, and the middle of its feet is the middle of that."""
    d, (parts, k), px, zoom = DRY[kind], sheets(kind), 3 if kind in LITTLE else 2, DRY[kind].get("zoom", 1)
    (W, H), K, feet = (130, 80) if px == 3 else (260, 150), px * 4, []
    P = (np.arange(W * K) + .5)[None] / K - W / 2 + 1j * ((np.arange(H * K) + .5)[:, None] / K - H + 8)
    c, a = np.zeros(P.shape + (3,), np.float32), np.zeros(P.shape, np.float32)
    for names, folds, *tones in d["laid"]:
        names = names.split(", ")
        at, tone, line = folded(np.max([parts[n][..., 3:4] for n in names], 0), k, [(old, (u * zoom, v * zoom)) for old, (u, v) in folds], tones and tones[0], P, K, .8 if px == 3 else 1)
        ys, xs = np.where(at != 0)
        box = np.s_[max(0, ys.min() - 9):ys.max() + 9, max(0, xs.min() - 9):xs.max() + 9]
        at, tone, line = at[box], tone[box][..., None], line[box][..., None]
        c1, a1 = np.zeros(at.shape + (3,), np.float32), np.zeros(at.shape, np.float32)
        for n in names:
            q = seen(parts[n], at)
            cover, q = np.clip(q[..., 3] * 3 - 1, 0, 1), q / np.maximum(q[..., 3:4], 1e-4)
            # its own colours, a little paler: the juice is gone. Then the ink, as wide as climb_foes.py lays it
            grey = (q[..., :3] @ np.array((.3, .59, .11), np.float32))[..., None]
            rgb = (grey + (q[..., :3] - grey) * .92) * .90 + np.array((.95, .93, .82), np.float32) * .10
            im = Image.fromarray((np.dstack([np.clip(rgb, 0, 1), cover]) * 255 + .5).astype(np.uint8), "RGBA")
            rgb = np.asarray(inky(im, 1.35 * K, 1.25 * K, max(3.4, .024 * KIN[kind][1]) * .7 * K, .24, lit=1.6 * K, light=.20, least=14), np.float32)[..., :3] / 255
            rgb = rgb * (1 - np.clip(q[..., 4:], 0, 1) * (1 - ink("2a1a4a")))
            c1, a1 = over(c1, a1, np.where((cover > .5)[..., None], rgb, ink(HOLE)), cover)
        # the planes between its folds, in the light and in the shade by turns; what is ink stays ink
        top = c1.max(-1, keepdims=True)
        up = c1 * (1 + .20 * tone * np.clip((1 - top) / .4, 0, 1))
        up = c1 + (up + (1 - up) * .10 * tone - c1) * np.clip((top - .16) / .12, 0, 1)
        c1 = np.where(tone > 0, up, c1 * (1 + np.minimum(tone, 0) * (1 - np.array((.64, .65, .71), np.float32))))
        c[box], a[box] = over(c[box], a[box], c1 * (1 - line) + ink(HOLE) * line, a1)
        if "leg" in names[0] or "feet" in names: feet.extend(P[box].real[(a1 > .5) & (P[box].imag > -8)])
    im = Image.fromarray((np.dstack([np.clip(c, 0, 1), a]) * 255 + .5).astype(np.uint8), "RGBA")
    t = Board(W, H, k=K)
    knocked_out(t, d, lambda x, y: np.array((W / 2 + x * zoom, H - 8 - y * zoom)), 3 if px == 3 else 3.4)
    im.alpha_composite(t.picture())
    im = rimmed_on(im, 2.8 * K).convert("RGBa").resize((W * px, H * px), Image.LANCZOS).convert("RGBA")
    # a gap in it so small that it looks like dirt is closed
    free = np.asarray(im.getchannel("A")) < 128
    who, many = islands(free)
    shut = Image.new("RGBA", im.size, "#" + HOLE)
    shut.putalpha(Image.fromarray(((free & (many[who] < 8 * px * px)) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)))
    im = Image.alpha_composite(shut, im)
    x0, y0, x1, y1 = im.getchannel("A").point(lambda v: 255 * (v > 6)).getbbox()
    mid = round((W + min(feet) + max(feet)) / 2 * px)
    half = max(mid - x0, x1 - mid) + 1
    return im.crop((mid - half, y0 - 1, mid + half, y1))


def knocked_out(t, d, to, w):
    """Two crosses, and a small open mouth out of which the tongue hangs."""
    for i, (x, y, r, *how) in enumerate(d["eyes"]):
        a, colour = how or (4 - 8 * i, HOLE)
        for b in (45, 135):
            e = np.array((math.cos(math.radians(a + b)), math.sin(math.radians(a + b)))) * r
            t.lay([strip([to(x, y) - e, to(x, y) + e], [w, w], 2), oval(*(to(x, y) - e), w / 2, w / 2), oval(*(to(x, y) + e), w / 2, w / 2)], colour)
    rosy = lambda shape: (t.lay(None, HOLE, ready=t.swollen(shape, 1.3)), t.lay(shape, "d9737c"))
    if "mouth" in d:
        x, y, u, v, a = d["mouth"]
        T = lambda pts: turned(np.array(pts, float), a, to=to(x, y))
        t.lay(T(curve([(-u, v * .1), (-u * .62, -v * .82), (0, -v), (u * .66, -v * .78), (u, v * .15), (u * .6, v * .85), (0, v), (-u * .6, v * .8)], 8)), HOLE)
        if "tongue" not in d:
            r, h = u * .52, v * 1.9
            rosy(T(curve([(-r * .3, -v * .1), (r * 1.5, -v * .1), (r * 1.7, h * .6), (r * .8, h), (-r * .1, h * .7)], 8)))
            t.lay(T(strip([(r * .75, v * .25), (r * .8, h * .62)], [.95, .95], 2)), "9c3f55")
    if "tongue" in d:
        pts, wide = [to(*p) for p in d["tongue"][0]], d["tongue"][1]
        rosy([strip(pts, wide, 14), oval(*pts[-1], wide[-1] / 2, wide[-1] / 2)])
        t.lay(strip(pts[:-1], [2.2] * (len(pts) - 1), 14), "9c3f55")


# `laid`: (its pieces, its folds[, how light the planes between them are, from the first to the last: 1 light, -1 shade]), the lowest first. `eyes`: (x, y, how big[, turned, colour]),
# `mouth`: (x, y, half as wide as it is, half as high, turned), `tongue`: a long one, and how wide it is. x to the right, y up from the spot where it stands, in px of the road; `zoom`:
# all of it smaller at once.
DRY = {
    "sprout": dict(zoom=.93, eyes=[(-6.6, 37.3, 4), (5.6, 36, 4)], mouth=(-4, 17.6, 4.6, 2.6, 4), laid=[
        ("thorn 1", limp((44, 28), (46, 18), (12.5, 42), 40, 0, 1.15, 1.15)),
        ("thorn 2", limp((55, 34.5), (59, 27), (14, 30), 34, 0, 1.25, 1.2)),
        ("thorn 3", limp((61.5, 43), (66, 39), (14, 13.5), 14, 0, 1.5, 1.5)),
        ("feet", limp((36, 88), (36, 72), (0, 0), 0, 0, .8, .62)),
        ("body", stack((24.2, 23, 43, 4, 48, 8.5, 12), (31, 10.5, 55.5, 2, 44, 13, 10), (50, 0, 66.6, -1, 29, 17.5, -6), (61, 1.5, 65, 1.5, 22.5, 10.5, 7), (70, 7, 60, -1, 13, 17, -5),
                       (79.5, 18, 48.5, .5, 6, 11.5, 2), (83.2, 30, 37, 0, 3.5, 11, 0)), (.3, 1, -1, 1, -1, 0)),
        ("leaf", limp((18.5, 26), (27, 0), (1, 47), -30, -125, 1.0, 1.0))]),
    "tadpole": dict(zoom=.95, eyes=[(-12.5, 41, 4.6), (3.5, 39.6, 4.6)], mouth=(-7, 18.6, 5.2, 2.9, 4), laid=[
        ("thorn 1", limp((65, 8), (68, 2), (13, 45), 30, 0, 1.2, 1.1)),
        ("thorn 2", limp((76, 13), (80, 8), (20, 36), 30, 0, 1.2, 1.1)),
        ("tail", limp((90, 41), (135, 42), (16, 21), -12, 66, .84, .8)),
        ("feet", limp((45, 83.5), (45, 72), (0, 0), 0, 0, .74, .62)),
        ("body", stack((1.5, 28, 62, 4, 52, 12, 12), (9, 15, 75, 2, 48, 20, 9), (30, .5, 90, -2, 31, 29, -6), (42, 0, 90.5, 2, 23.5, 18, 7), (54, 5.5, 85, -1, 13.5, 28, -4),
                       (68, 22, 68, 0, 6, 18, 2), (73.2, 40, 50, 0, 3.5, 16, 0)), (.3, 1, -1, 1, -1, 0))]),
    "penguin": dict(zoom=.89, eyes=[(-6.6, 38.6, 4.2), (7.6, 37.4, 4.2)], laid=[
        ("tail", limp((66, 60), (73, 62), (15, 8), 0, 0, .8, .8)),
        ("far wing", limp((16, 46), (3, 72), (-14, 25.5), 4, 0, .72, .8)),
        ("near wing", limp((62, 31), (86, 48), (15, 25.5), 34, 30, .72, .72)),
        ("far leg", limp((24, 75), (24, 60), (-9, 0), 0, 0, .8, .8)),
        ("near leg", limp((52, 77), (52, 60), (10, 0), 0, 0, .8, .8)),
        ("crest", limp((33, 10), (33, 0), (4, 46.5), 34, 60, .9, .9)),
        ("body", stack((7, 25, 45, 5, 48.5, 8.5, 13), (14, 14, 56, 3, 44.5, 15, 10), (37, 9.5, 65, -1, 26.5, 21, -6), (47, 10, 68, 2, 19.5, 13, 7), (59, 13, 68, 0, 11, 21, -4),
                       (71, 26, 52, 0, 4, 14, 0)), (.3, .8, -1, 1, -1)),
        ("beak", limp((33, 38), (7, 45), (-3.5, 29.5), -26, -26, .66, .68))]),
    "bandit": dict(eyes=[(-13.5, 85, 6), (8.5, 85, 6)], mouth=(-8, 60, 6, 3.6, 6), laid=[
        ("tail", limp((116, 156), (134, 79), (16, 9), 40, 96, .56, .6)),
        ("far leg", limp((57, 173), (57, 140), (-11, 1), -6, 0, .5, .6)),
        ("near leg", limp((89, 176), (89, 140), (11, 0), 6, 0, .5, .6)),
        ("body", stack((80, 50, 112, 2, 57, 18, 0), (104, 43, 122, 0, 41, 29, -5), (114, 40, 125, 3, 32, 18, 6), (126, 38, 127, 0, 21, 28, -4), (144, 44, 118, 0, 12, 19, 2)), (1, -1, 1, -1)),
        ("ear 1", limp((98, 30), (106, 0), (22, 89), 38, 82, .82, .74)),
        ("ear 2", limp((56, 28), (47, 3), (-16, 95), -30, -88, .82, .74)),
        ("head", stack((17, 58, 92, 4, 101, 13, 9), (25, 44, 112, 3, 95, 25, 8), (46, 30, 120, -2, 76, 33, -5), (54, 27, 122, -4, 69, 25, 6), (75, 34, 118, -4, 57, 29, -5),
                       (91, 60, 96, 1, 49, 14, 0)), (.3, .9, -1, .8, -.6)),
        ("nose", limp((38, 53), (24, 53), (-21, 62.5), -18, 0, .82, .82)),
        ("arm", limp((70, 104), (38, 112), (-18, 46), -58, 0, .62, .66)),
        ("thorn", limp((36, 118), (9, 57), (-25, 27), -122, 0, .5, .66))]),
    "mossling": dict(eyes=[(-17, 52, 6.4), (8, 48.6, 6.4)], mouth=(-8, 28, 8, 4.6, 3), laid=[
        ("toadstool 1", limp((94, 29), (97, 0), (16, 74), 26, 62, .92, .9)),
        ("toadstool 2", limp((66, 29), (65, 5), (-7, 77), -16, -58, .92, .9)),
        ("leg 1, leg 3, leg 2", limp((81, 160.5), (81, 140), (0, 0), 0, 0, .72, .66)),
        ("body", stack((26.5, 59, 97, 7, 79, 16, 11), (40, 28, 128, 5, 72, 27, 9), (72, 3, 153, -2, 46, 43, -6), (92, 0, 157, 4, 35, 25, 7), (114, 6, 150, -1, 20.5, 42, -5),
                       (136, 25, 131, 2, 11, 27, 3), (152, 50, 106, 0, 6, 24, 0)), (.3, 1, -1, 1, -1, 0)),
        ("brow", stack((47, 5, 115, 2, 77.5, 30, 9), (64, 5, 115, 0, 67.5, 34, 5), (84, 5, 115, -2, 56, 36, 1)))]),
    "boar": dict(eyes=[(-49, 56.5, 6), (-32.5, 58, 6)], mouth=(-53, 26, 6.5, 3.6, -14), tongue=([(-51.5, 26), (-51, 18), (-53, 10), (-58.5, 6)], [6, 7.5, 7.5, 6]), laid=[
        ("far hind leg", limp((190, 181.5), (190, 140), (22, 2), 4, 0, .5, .62)),
        ("far fore leg", limp((88, 181.5), (88, 140), (-34, 2), -4, 0, .5, .62)),
        ("tail", limp((250, 98), (268, 140), (54, 40), 0, -10, .7, .7)),
        ("mane", stack((0, 75, 250, 44, 92, 50, 22), (42, 75, 250, 20, 84, 58, 9), (100, 75, 250, 8, 50, 62, 0))),
        ("body", stack((43, 90, 190, 10, 84, 34, 8), (84, 74, 250, 6, 54, 60, -4), (104, 74, 253, 12, 41, 44, 6), (126, 78, 252, 6, 27, 58, -4), (152, 84, 246, 8, 13, 46, 1)), (1, -1, 1, -1)),
        ("near hind leg", limp((226, 184.5), (226, 130), (44, 0), 6, 0, .42, .56)),
        ("near fore leg", limp((120, 184.5), (120, 130), (-14, 0), -6, 0, .42, .56)),
        ("far ear", limp((52, 74), (40, 46), (-44, 74), -40, -60, .7, .66)),
        ("head", limp((104, 106), (6, 124), (-20, 50), -10, -16, .62, (.62, .64, .58, .50, .62), (-.1, .02, .50, .60, 1.1)), (1, 1, -1, 0)),
        ("ear", limp((72, 84), (74, 53), (-28, 76), 38, 90, .72, .7))]),
    "toad": dict(eyes=[(-47.5, 75, 7), (-18, 76, 8)], mouth=(-44, 40, 7, 4, 4),
                 tongue=([(-43, 40), (-47, 30), (-52, 14), (-60, 5), (-70, 6), (-72, 12)], [7, 9.5, 9.5, 8, 6.5, 5]), laid=[
        ("far hind leg", limp((122, 153), (122, 115), (12, 2), 4, 0, .5, .62)),
        ("far fore leg", limp((35, 153), (35, 115), (-38, 2), -4, 0, .5, .62)),
        ("weeds", limp((142, 40), (140, 0), (24, 68), 40, 60, .72, .72)),
        ("body", stack((8, 0, 196, 0, 92, 58, -2), (63, 0, 196, -3, 58, 66, 4), (80, 0, 196, 3, 45, 50, -5), (104, 0, 196, -2, 28, 65, 4), (131, 12, 188, 0, 14, 52, 0)), (1, -1, 1, -1)),
        ("near hind leg", limp((170, 157), (170, 100), (40, 0), 6, 0, .46, .6)),
        ("near fore leg", limp((76, 157), (76, 108), (-14, 0), -5, 0, .46, .6))]),
    "lurker": dict(eyes=[(-68, 51.5, 6), (-49.5, 53.5, 6.8)], mouth=(-87, 25.5, 6.5, 3.2, 6),
                   tongue=([(-86, 25), (-88, 17), (-92, 9), (-98, 5), (-105, 6.5)], [6, 7.5, 7.5, 6, 4.5]), laid=[
        ("far hind leg", limp((229, 97.5), (229, 70), (24, 2), 4, 0, .6, .6)),
        ("far fore leg", limp((154, 100.5), (154, 70), (-22, 1), -4, 0, .6, .6)),
        ("body", along((128, 5, 95, -36, 34, 27, 0), (158, 5, 95, -20, 29, 17, 9), (190, 5, 95, 0, 35, 27, -8), (220, 5, 95, 17, 27, 16, 9), (250, 5, 95, 34, 32, 25, -8),
                       (280, 5, 95, 50, 24, 15, 8), (315, 5, 95, 68, 20, 20, 0)), (1, -1, 1, -1, 1, -1)),
        ("near hind leg", limp((256, 99.5), (256, 60), (38, 0), 6, 0, .56, .6)),
        ("near fore leg", limp((128, 103), (128, 60), (-37, 0), -5, 0, .56, .6)),
        ("head", limp((128, 48), (2, 48), (-38, 38), -5, -12, .58, (.62, .64, .60, .46, .60), (-.1, .1, .46, .66, 1.1)), (0, 1, -1, 1))]),
    "revenant": dict(eyes=[(-13.8, 105.6, 5.2, -12, "f0c95c"), (1, 108.6, 5.2, -4, "f0c95c")], laid=[
        ("far leg", limp((136, 205), (136, 160), (-20, 1), -5, 0, .5, .6)),
        ("near leg", limp((217, 205), (217, 160), (22, 0), 5, 0, .5, .6)),
        ("cleaver", limp((64, 134), (14, 74), (-42, 26), -60, 0, .62, .62)),
        ("blade arm", limp((92, 78), (62, 142), (-34, 66), -8, 0, .64, .6)),
        ("body", stack((36, 108, 226, 0, 98, 34, 0), (72, 100, 234, 2, 76, 40, -5), (96, 97, 237, -2, 62, 26, 6), (124, 99, 237, 0, 45, 42, -4), (150, 108, 228, -1, 31, 29, 4),
                       (176, 146, 198, 0, 15, 26, 0)), (1, -1, 1, -1, .5)),
        ("far shoulder", limp((112, 78), (108, 5), (-38, 66), -22, -14, .58, .62)),
        ("near arm", limp((272, 76), (274, 180), (50, 68), -6, 10, .58, .56)),
        ("shoulder", limp((262, 82), (262, 5), (46, 64), 24, 14, .58, .62, (-.9, -.45, -.1, .1, .35, .6, .85, 1.15))),
        ("head", limp((176, 66), (176, 0), (0, 85), -12, -6, .66, .66))]),
}


# --- all of it ------------------------------------------------------------------------------------------------------------------

PIECES = {"road_gnat_1": (gnat_up, (132, 108), 4.4), "road_gnat_2": (gnat_down, (132, 108), 4.4), "road_drop": (drop, (34, 44), 3.5), "road_long_straw": (long_straw, (190, 720), 7),
          "road_bump": (bump, (102, 78), 8.4)}
ALL = [*PIECES, *(f"road_dry_{kind}" for kind in DRY)]


@lru_cache(None)
def picture(name):
    if name not in PIECES: return dry(name[9:])
    draw, size, edge = PIECES[name]
    t = Board(*size, k=2 if max(size) > 300 else 6)
    draw(t)
    return finished(t, edge)


def sized(name, wide, turn=0):
    im = picture(name)
    im = im.convert("RGBa").resize((round(wide), round(wide * im.height / im.width)), Image.LANCZOS)
    return (im.rotate(turn, Image.BICUBIC, True) if turn else im).convert("RGBA")


def together():
    """All of it as big as in a fight, on the wood, on the road and on slate."""
    on = Image.new("RGBA", (900, 470), (29, 42, 51, 255))
    d = ImageDraw.Draw(on)
    d.rectangle([0, 0, 560, 250], fill=(66, 96, 94, 255))
    d.rectangle([0, 250, 560, 470], fill=(126, 98, 74, 255))
    rnd = np.random.default_rng(5)
    for i in range(20):
        im = sized(f"road_gnat_{1 + i % 2}", 54, rnd.uniform(-22, 22))
        on.alpha_composite(im, (round(20 + i % 7 * 74 + rnd.uniform(-14, 14)), round(20 + i // 7 * 74 + rnd.uniform(-14, 14))))
    for i in range(6): on.alpha_composite(sized("road_drop", 16, -60 + 24 * i), (30 + 46 * i, 280))
    s = picture("road_long_straw")
    for x, h in ((330, 200), (420, 300), (620, 430)): on.alpha_composite(sized("road_long_straw", s.width * h / s.height), (x, 460 - h))
    return on


def standing(kind):
    """One of the nine as it stands in the game, 4 px for one of the road: to the left, with the line the game lays round the big ones."""
    name, tall = KIN[kind]
    im = to_high(Image.open(ART / f"{name}@2x.webp").convert("RGBA"), tall * 4)
    return im if kind in LITTLE else rimmed(im.transpose(Image.FLIP_LEFT_RIGHT), 2.8 * 4)


def beside():
    """Each of the nine beside itself as it stands, and the bump, by itself and on a head: as big as in a fight, on the dark of the wood, on the road and on a pale ground."""
    small = lambda im, k: im.crop(im.getbbox()).convert("RGBa").resize([max(1, round(v / k)) for v in im.crop(im.getbbox()).size], Image.LANCZOS).convert("RGBA")
    rows = [[im for kind in kinds for im in (small(standing(kind), 4), small(picture(f"road_dry_{kind}"), 3 if kind in LITTLE else 2))] for kinds in (list(DRY)[:6], list(DRY)[6:])]
    stung, sore = rows[0][0].copy(), small(picture("road_bump"), 3)
    stung.alpha_composite(sore, (30, 9))
    rows[1] += [sore, stung]
    on = Image.new("RGBA", (max(sum(im.width + 14 for im in row) for row in rows) + 14, 1380))
    for i, ground in enumerate(((33, 68, 74, 255), (101, 83, 72, 255), (241, 230, 207, 255))):
        ImageDraw.Draw(on).rectangle([0, i * 460, on.width, i * 460 + 460], fill=ground)
        for row, y in zip(rows, (210, 445)):
            x = 14
            for im in row:
                on.alpha_composite(im, (x, i * 460 + y - im.height))
                x += im.width + 14
    return on


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 2:
        return print(__doc__)
    want = [n for n in sys.argv[2:] if n in ALL] or ALL
    if sys.argv[1] == "game":
        for n in want:
            kept(n, picture(n))
        return
    to = Path(sys.argv[1])
    to.mkdir(parents=True, exist_ok=True)
    for n in want:
        im = picture(n)
        k = max(1, 700 // max(im.size))
        im = im.resize((im.width * k, im.height * k), Image.LANCZOS)
        under = Image.new("RGBA", (2 * im.width + 60, im.height + 40), (29, 42, 51, 255))
        ImageDraw.Draw(under).rectangle([im.width + 30, 0, under.width, under.height], fill=(241, 230, 207, 255))
        for x in (20, im.width + 40): under.alpha_composite(im, (x, 20))
        under.convert("RGB").save(to / f"{n}.png")
    if want == ALL:
        together().convert("RGB").save(to / "together.png")
        beside().convert("RGB").save(to / "dry.png")


if __name__ == "__main__":
    main()
