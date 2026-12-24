#!/usr/bin/env python3
"""The wood and the fen behind the heroes' road, cut from flat card (2026-12-24, his "art direction needs a little help looks a bit AI ish"; the
ones before were painted and still stand in the Old climb: stand_wood_*, stand_fen_*). Three rows of trees: the farthest one sheet in one colour,
each nearer row a sheet more and darker, so that the road and who fights on it are the brightest thing there. Then the plants at the road's edge,
the two gates the giants come out of, and the rock Stone breaks at home. Drawn by hand here (the card itself: scripts/climb_cut.py).

  python scripts/climb_wood.py                 all of it into src/assets/art, a few seconds (then run unity_art.py)
  python scripts/climb_wood.py look <folder>   everything side by side

What it makes (Game/Fx/RoadStage.cs has the rows):
  cut_wood_far_1 to 5, _mid_, _near_   the bare trees          cut_wood_fern_1, _2, cut_wood_bush_1, _2   at the road's edge
  cut_fen_far_1, _2, _mid_, _near_     the willows             cut_fen_reeds_1, _2                        at the road's edge
  cut_wood_gate, cut_fen_gate          the gates               cut_stone (at home, Game/Fx/RoadTownWork.cs)
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import Table, bough, curve, hexed, ink, leaf, leafy, mix, oval, strip, turned  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
# The rows' colours, the lowest sheet first.
WOOD = {"far": ["26506a"], "mid": ["243a5c", "2e4a6c"], "near": ["2b2349", "3f3060", "553f6e"]}
FEN = {"far": ["1c5160"], "mid": ["1d4452", "27606a"], "near": ["173c49", "1f5a5c", "2f7d6c"]}


def ground(t, foot):
    """What lies over the ground: everything that stands is cut off level there."""
    over = np.zeros((t.H, t.W), np.float32)
    over[:int(foot * t.k)] = 1
    return over


def rooted(q, foot):
    """What begins on the ground goes on a little under it."""
    (x0, y0), (x1, _) = q[0], q[1]
    return [(x0 + (x0 - x1) * .2, y0 + 16)] + q[1:] if abs(y0 - foot) < .5 else q


def tree(kind, tones, w=300, h=420):
    """A bare tree. Its foot stands at the bottom, in the middle of the picture. Places are shares of its width and height, from the foot up."""
    t, x, b = Table(w, h, 2), w / 2, h - 4
    over = ground(t, b)

    def at(q):
        return rooted([(x + a * w, b - c * h) for a, c in q], b)

    def lay(polys, tone):
        if tone < len(tones):
            t.lay(polys, tones[tone], shade=.40 if tone else 0, drop=3.2, lip=.10, under=.10, inside=over)

    def limb(q, wide, *twigs):
        return bough(at(q), [w * v for v in wide], [(f, side, h * long, w * thick, up) for f, side, long, thick, up in twigs])
    tip = 2 / w
    if kind == 0:       # a fork, a wide crown
        lay(limb([(-.10, 0), (-.05, .16), (-.03, .34), (-.13, .56), (-.27, .74), (-.40, .92)], [.20, .13, .115, .075, .045, tip],
                 (.60, 1, .24, .045, .22), (.74, -1, .15, .034, .1), (.84, 1, .13, .028, .25))
            + limb([(.10, 0), (.05, .16), (.03, .34), (.11, .54), (.24, .70), (.42, .84)], [.20, .13, .115, .080, .048, tip],
                   (.58, -1, .30, .05, .2), (.72, 1, .14, .034, .1), (.84, -1, .15, .028, .25)), 0)
        lay(limb([(.13, 0), (.045, .10), (0, .30), (-.07, .50), (-.17, .64), (-.25, .80)], [.05, .085, .07, .045, .026, tip]), 1)
        lay(limb([(-.12, 0), (-.03, .10), (.015, .26), (.07, .42), (.15, .56), (.22, .64)], [.04, .06, .05, .034, .02, tip]), 2)
    elif kind == 1:     # tall, leaning, its boughs to the sides
        lay(limb([(-.08, 0), (0, .18), (.05, .38), (.01, .60), (-.05, .80), (-.03, .985)], [.24, .125, .105, .08, .05, tip],
                 (.36, 1, .30, .052, .22), (.48, -1, .34, .052, .18), (.62, 1, .24, .04, .2), (.72, -1, .20, .034, .2), (.84, 1, .12, .026, .2))
            + limb([(.14, 0), (.05, .08), (.02, .2)], [.05, .09, .06]), 0)
        lay(limb([(.05, 0), (.045, .16), (.075, .36), (.035, .56), (-.01, .72)], [.09, .055, .05, .032, tip]), 1)
        lay(limb([(-.10, 0), (-.02, .12), (.02, .28), (.02, .42)], [.05, .05, .03, tip]), 2)
    elif kind == 3:     # two slender ones out of one root
        lay(limb([(-.06, 0), (-.08, .20), (-.16, .44), (-.21, .68), (-.31, .90)], [.15, .085, .066, .046, tip],
                 (.46, -1, .20, .036, .25), (.62, 1, .17, .032, .2), (.80, -1, .12, .024, .2))
            + limb([(.09, 0), (.07, .18), (.13, .42), (.24, .66), (.22, .97)], [.15, .09, .07, .048, tip],
                   (.50, 1, .20, .036, .22), (.66, -1, .19, .034, .2), (.82, 1, .12, .024, .2)), 0)
        lay(limb([(.12, 0), (.095, .16), (.155, .40), (.25, .61)], [.07, .045, .034, tip]), 1)
        lay(limb([(-.10, 0), (-.065, .14), (-.13, .38)], [.05, .036, tip]), 2)
    elif kind == 4:     # broken off long ago, two boughs are left
        stump = [(x + a * w, b - c * h) for a, c in ((-.20, -.04), (-.13, .10), (-.105, .30), (-.13, .52), (-.075, .455), (-.045, .60), (.0, .48), (.05, .555), (.085, .46), (.105, .30), (.13, .10), (.20, -.04))]
        lay([np.array(stump)] + limb([(.05, .16), (.12, .33), (.25, .47), (.38, .55), (.45, .73)], [.11, .09, .062, .042, tip],
                                     (.42, -1, .20, .036, .2), (.60, 1, .16, .032, .2), (.78, -1, .12, .024, .2))
            + limb([(-.04, .12), (-.12, .27), (-.25, .37), (-.33, .52)], [.09, .066, .042, tip], (.55, -1, .14, .03, .2), (.74, 1, .12, .024, .2)), 0)
        lay(limb([(.17, 0), (.085, .12), (.045, .28), (.055, .47)], [.05, .085, .066, tip]), 1)
        lay(limb([(-.17, 0), (-.085, .10), (-.05, .24), (-.075, .40)], [.045, .055, .04, tip]), 2)
    else:               # an old thick one with a hole
        lay(limb([(-.16, 0), (-.10, .14), (-.09, .32), (-.20, .50), (-.36, .60), (-.47, .72)], [.16, .16, .17, .11, .06, tip],
                 (.62, 1, .26, .05, .22), (.80, 1, .16, .035, .2))
            + limb([(.16, 0), (.10, .14), (.08, .32), (.16, .52), (.30, .66), (.44, .70)], [.16, .16, .17, .11, .06, tip],
                   (.60, -1, .30, .052, .2), (.78, -1, .18, .036, .2))
            + limb([(0, 0), (0, .24), (-.03, .46), (.03, .70), (0, .94)], [.26, .22, .13, .07, tip], (.62, -1, .18, .04, .2), (.74, 1, .16, .034, .2)), 0)
        lay(limb([(.20, 0), (.10, .12), (.02, .32), (-.09, .48), (-.22, .57)], [.05, .10, .085, .055, tip]), 1)
        lay(limb([(-.20, 0), (-.10, .10), (-.02, .24), (.06, .40), (.14, .52)], [.04, .065, .055, .036, tip]), 2)
        if len(tones) > 2:
            t.lay(oval(x + w * .055, b - h * .235, w * .045, w * .062, n=40), hexed(mix(ink(tones[0]), ink("0c1424"), .6)), shade=0, lip=0, under=0)
    return t


def willow(kind, tones, w=380, h=420):
    """A willow: a bent trunk and long curtains of leaves, each curtain one sheet."""
    t, rnd, x, b, side = Table(w, h, 2), np.random.default_rng(2 + kind), w / 2, h - 4, -1 if kind % 2 else 1

    def curtain(cx, cy, rx, long, n, tone):
        if tone >= len(tones):
            return
        cx, cy, rx, long = x + side * cx * w, b - cy * h, rx * w, long * h
        ps = [oval(cx, cy, rx, rx * .62)]
        for i in range(n):
            u = (i + .5) / n * 2 - 1
            hang, px, py = long * (1 - .34 * abs(u) ** 1.8) * rnd.uniform(.72, 1.10), cx + u * rx * .95, cy - rx * .12 * (1 - u * u)
            ps.append(strip([(px, py), (px + u * 8, py + hang * .5), (px + u * 5 + rnd.uniform(-5, 5), py + hang)], [rx * 2.35 / n, rx * 1.9 / n, 2.5]))
        t.lay(ps, tones[tone], shade=.40 if tone else 0, drop=3.2, lip=.12)

    def at(q):
        return rooted([(x + side * a * w, b - c * h) for a, c in q], b)
    curtain(-.27, .70, .19, .46, 7, 0)
    curtain(.28, .66, .18, .44, 7, 0)
    curtain(.02, .80, .24, .46, 9, 0)
    bark = tones[0] if len(tones) < 2 else hexed(mix(ink(tones[0]), ink("0c1424"), .35))
    t.lay(bough(at([(-.14, 0), (-.05, .14), (.03, .32), (.02, .52), (-.08, .70)]), [w * .17, w * .10, w * .085, w * .07, w * .04])
          + bough(at([(.06, 0), (.02, .12), (.045, .30), (.10, .50), (.22, .64)]), [w * .15, w * .10, w * .075, w * .06, w * .03]),
          bark, shade=.34 if len(tones) > 1 else 0, drop=3, inside=ground(t, b))
    curtain(-.15, .80, .17, .36, 7, 1)
    curtain(.17, .77, .16, .38, 6, 1)
    curtain(.02, .86, .14, .26, 5, 2)
    return t


def fern(tones, w=170, h=112, seed=1, n=7):
    """Fronds, each cut in one piece: a stem and round leaflets on both sides, shorter towards the tip."""
    t, rnd, x, b = Table(w, h, 2), np.random.default_rng(seed), w / 2, h - 2
    for j, i in enumerate(sorted(range(n), key=lambda i: -abs(i - (n - 1) / 2))):
        u = (i / (n - 1) - .5) * 2
        long, a = (h - 20) * (1 - .16 * abs(u)) * rnd.uniform(.92, 1.0), math.radians(-90 + u * 52)
        p0 = np.array([x + u * w * .04, b])
        p1, p2 = p0 + np.array([math.cos(a), math.sin(a)]) * long * .56, p0 + np.array([math.cos(a) * 1.10 + .10 * u, math.sin(a) * .86]) * long
        c = curve([p0, p1, p2], 24, closed=False)
        d = np.gradient(c, axis=0)
        ps, wide = [strip([p0, p1, p2], [2.4, 2, 1])], long * .23
        for z in range(8):
            f = .16 + .80 * z / 7
            k = int(f * (len(c) - 1))
            big = wide * math.sin(math.pi * (.20 + .72 * f)) ** .8
            for side in (-1, 1):
                ps.append(turned(leaf(big, big * .46, .10 * side)[0], math.degrees(math.atan2(d[k][1], d[k][0])) + 90 + side * 58, to=c[k]))
        ps.append(turned(leaf(wide * .62, wide * .3, 0)[0], math.degrees(math.atan2(d[-1][1], d[-1][0])) + 90, to=c[-2]))
        t.lay(ps, tones[min(len(tones) - 1, j * len(tones) // n)], shade=.36, drop=2.0, lip=.12)
    return t


def bush(tones, w=170, h=100, seed=1):
    """Low, out of the great tree's own leaves."""
    rnd, t, x, b = np.random.default_rng(seed), Table(w, h, 2), w / 2, h - 1
    over = ground(t, b)
    for rx, ry, dx, c in ((.30, .52, -.02, 0), (.20, .38, .15, 1), (.15, .27, -.17, 1)):
        t.lay(leafy(w * rx, h * ry, x + dx * w, b - h * .06, int(8 + 18 * rx), 30, 17, rnd, core=.86), tones[c], shade=.40, drop=2.4, inside=over, lip=.13)
    return t


def reeds(tones, w=150, h=130, seed=1, n=9):
    """Straight blades, two with a brown head."""
    t, rnd, x, b = Table(w, h, 2), np.random.default_rng(seed), w / 2, h - 2
    for j in range(n):
        u = (j * 5 % n) / (n - 1) * 2 - 1
        long = h * rnd.uniform(.55, .92) * (1 - .18 * abs(u))
        q = [(x + u * w * .20, b), (x + u * w * .24, b - long * .55), (x + u * w * .36 + rnd.uniform(-5, 5), b - long)]
        t.lay(strip(q, [8, 6.5, 1]), tones[j * 2 // n if j < n - 2 else 2], shade=.36, drop=2, lip=.14)
        if j in (3, 6):
            c = curve(q, 20, closed=False)
            a, e = c[int(len(c) * .80)], c[int(len(c) * .98)] - c[int(len(c) * .80)]
            e = e / np.linalg.norm(e)
            t.lay(turned(oval(0, 0, 4.6, 13, n=40), math.degrees(math.atan2(e[1], e[0])) + 90, to=a + e * 9), "9a6048", shade=.36, drop=2, lip=.20)
    return t


def gate(kind, w=640, h=490):
    """Two old trunks that lean together over the dark; the wood's has the thorns' plum leaves and berries, the fen's hanging curtains."""
    t, x, b, rnd = Table(w, h, 2), w / 2, h - 4, np.random.default_rng(7 + kind)
    if kind == 0:
        bark, rows, hole = ["2b2349", "4a2f52", "6d4256"], [["3a1f45"], ["5a2c50", "7e3b58"], ["7e3b58", "a34f5c"]], ("140f2b", "1f1740")
    else:
        bark, rows, hole = ["16303f", "1f4a55", "2c6a6a"], [["123a44"], ["1b5054", "25706a"], ["25706a", "3d9378"]], ("0c1a2b", "12273b")
    u = np.linspace(math.pi, 0, 40)
    for rx, top, c in ((150, 330, hole[1]), (118, 280, hole[0])):
        t.lay(np.concatenate([[(x - rx, b)], np.stack([x + rx * np.cos(u), b - top + rx * 1.02 - rx * 1.02 * np.sin(u)], 1), [(x + rx, b)]]), c, shade=0, lip=0, under=0)
    over = ground(t, b)
    for s in (-1, 1):
        def at(q):
            return rooted([(x + s * a, b - c) for a, c in q], b)
        t.lay(bough(at([(240, 0), (196, 60), (184, 150), (150, 262), (66, 338), (-60, 372)]), [86, 64, 58, 46, 34, 12], ((.52, -s, 90, 22, .1), (.66, -s, 86, 18, .12))),
              bark[0], shade=.36 if s > 0 else 0, drop=3, lip=.14, inside=over)
        t.lay(bough(at([(170, 0), (170, 70), (158, 160), (128, 250), (48, 312), (-40, 336)]), [64, 44, 38, 32, 22, 6]), bark[1], shade=.40, drop=3.4, lip=.16, inside=over)
        t.lay(bough(at([(216, 0), (186, 80), (178, 170), (146, 248), (90, 300)]), [34, 26, 24, 18, 3]), bark[2], shade=.40, drop=2.8, lip=.18, inside=over)
    if kind == 0:
        for cs, pts in zip(rows, (((-196, 300, 84), (-120, 372, 88), (-20, 404, 92), (88, 384, 90), (180, 316, 86), (-238, 214, 62), (236, 222, 62)),
                                  ((-168, 332, 62), (-66, 384, 66), (44, 388, 66), (142, 346, 64), (-222, 258, 50), (216, 262, 52)),
                                  ((-124, 350, 44), (-6, 392, 46), (104, 362, 46), (190, 296, 40), (-198, 290, 40)))):
            for px, py, r in pts:
                t.lay(leafy(r * .95, r * .62, x + px, b - py, 11, 34, 19, rnd, core=.84), cs[0], shade=.40, drop=2.8, lip=.13)
                if len(cs) > 1:
                    t.lay(leafy(r * .60, r * .36, x + px + 4, b - py - 5, 8, 30, 17, rnd, core=.84), cs[1], shade=.36, drop=2.2, lip=.13)
        for px, py in ((-150, 318), (-34, 372), (78, 392), (166, 322), (-214, 240), (222, 240)):
            for dx, dy in ((0, 0), (11, 6), (3, 13)):
                t.lay(oval(x + px + dx, b - py + dy, 6, 6, n=30), "e0574f", shade=.36, drop=1.6, lip=.26)
        return t

    def curtain(cx, cy, rx, long, n, c):
        ps = [oval(cx, cy, rx, rx * .46)]
        for i in range(n):
            q = (i + .5) / n * 2 - 1
            hang, px, py = long * (1 - .42 * abs(q) ** 1.6) * rnd.uniform(.80, 1.08), cx + q * rx * .94, cy - rx * .10
            ps.append(strip([(px, py), (px + q * 7, py + hang * .55), (px + q * 4 + rnd.uniform(-4, 4), py + hang)], [rx * 2.3 / n, rx * 1.7 / n, 2]))
        t.lay(ps, c, shade=.40, drop=3.2, lip=.12)
    for cs, pts in zip(rows, (((-206, 300, 74, 170), (-110, 372, 80, 120), (0, 398, 84, 100), (112, 376, 80, 122), (208, 306, 74, 170)),
                              ((-172, 336, 58, 150), (-60, 390, 62, 96), (56, 392, 62, 98), (170, 342, 58, 150)),
                              ((-126, 366, 40, 112), (8, 404, 44, 70), (128, 368, 40, 112)))):
        for px, py, r, long in pts:
            curtain(x + px, b - py, r, long, 8, cs[0])
            if len(cs) > 1:
                curtain(x + px + 3, b - py - 6, r * .62, long * .66, 5, cs[1])
    half = np.linspace(math.pi, 0, 20)
    for px, s in ((-232, 1), (-206, .7), (226, .9)):
        t.lay(strip([(x + px, b), (x + px, b - 26 * s)], [7 * s, 6 * s]), "b9c4c6", shade=.3, drop=1.4)
        t.lay(np.stack([x + px + 17 * s * np.cos(half), b - 22 * s - 15 * s * np.sin(half)], 1), "d8dfd2", shade=.34, drop=1.8, lip=.2)
    return t


def stone(w=228, h=240):
    """Faces of grey card, a bit of moss on top."""
    t = Table(w, h, 2)

    def at(q):
        return np.array([(a * w, b * h) for a, b in q])
    out = at([(.42, .03), (.66, .08), (.88, .28), (.97, .55), (.88, .80), (.66, .95), (.34, .97), (.11, .84), (.03, .58), (.09, .32), (.24, .12)])
    t.lay(out, "6f7180", shade=0, lip=.18, under=.12)
    for q, c in (([(.42, .03), (.66, .08), (.88, .28), (.62, .36), (.38, .24)], "b9bac0"), ([(.24, .12), (.42, .03), (.38, .24), (.20, .40), (.09, .32)], "94969f"),
                 ([(.38, .24), (.62, .36), (.60, .64), (.33, .66), (.20, .40)], "a6a8b0"), ([(.62, .36), (.88, .28), (.97, .55), (.82, .66), (.60, .64)], "8f919c"),
                 ([(.09, .32), (.20, .40), (.33, .66), (.11, .84), (.03, .58)], "7d7f8b"), ([(.33, .66), (.60, .64), (.66, .95), (.34, .97), (.11, .84)], "757784"),
                 ([(.60, .64), (.82, .66), (.88, .80), (.66, .95)], "6a6c7b")):
        t.lay(at(q), c, shade=.20, drop=1.2, lip=.16, under=.08)
    moss = at([(.46, .07), (.60, .09), (.70, .16), (.58, .20), (.50, .16)])
    t.lay(curve([tuple(p) for p in moss], 8), "8aa65a", shade=.25, drop=1.4, lip=.2)
    return t


def everything():
    for row in ("far", "mid", "near"):
        for i in range(5):
            yield f"cut_wood_{row}_{i + 1}", lambda row=row, i=i: tree(i, WOOD[row])
        for i in range(2):
            yield f"cut_fen_{row}_{i + 1}", lambda row=row, i=i: willow(i, FEN[row])
    yield "cut_wood_fern_1", lambda: fern(["1f5a52", "2d7a5c", "4a9a63"])
    yield "cut_wood_fern_2", lambda: fern(["1f5a52", "2d7a5c"], seed=4, n=5, w=140, h=96)
    yield "cut_wood_bush_1", lambda: bush(["5a2f5c", "83436f"], seed=2)
    yield "cut_wood_bush_2", lambda: bush(["1f5a52", "2d7a5c"], seed=5)
    yield "cut_fen_reeds_1", lambda: reeds(["1c5a5c", "2f7d6c", "56a07a"], seed=1)
    yield "cut_fen_reeds_2", lambda: reeds(["1c5a5c", "2f7d6c", "56a07a"], seed=2)
    yield "cut_wood_gate", lambda: gate(0)
    yield "cut_fen_gate", lambda: gate(1)
    yield "cut_stone", stone


def standing(im, key=""):
    """Without its empty border at the sides and over it; the foot line and the middle stay where they are. The broken tree keeps the room over it: the
    game makes a tree by its height, and this one must not grow thicker than the others."""
    x0, y0, x1, y1 = im.getbbox()
    y0 = 0 if key.startswith("cut_wood_") and key.endswith("_5") else y0
    half = max(im.width / 2 - x0, x1 - im.width / 2)
    x0, x1 = int(im.width / 2 - half), int(im.width / 2 + half)
    return im.crop((x0, y0 - y0 % 2, x1 + (x1 - x0) % 2, y1 + (y1 - y0 + y0 % 2) % 2))


def main():
    if sys.argv[1:2] == ["look"]:
        s, x, y, row = Image.new("RGB", (2400, 1500), (34, 60, 84)), 8, 8, 0
        for key, make in everything():
            im = standing(make().picture())
            im = im.resize((im.width * 2 // 5, im.height * 2 // 5), Image.LANCZOS)
            if x + im.width > 2390:
                x, y, row = 8, y + row + 10, 0
            s.paste(im, (x, y), im)
            x, row = x + im.width + 10, max(row, im.height)
        s.crop((0, 0, 2400, y + row + 10)).save(Path(sys.argv[2]) / "wood.jpg", quality=93)
        return
    for key, make in everything():
        im = standing(make().picture(), key)
        im.save(ART / f"{key}@2x.webp", lossless=True, quality=80, method=5)
        print(key, im.size)


if __name__ == "__main__":
    main()
