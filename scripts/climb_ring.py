#!/usr/bin/env python3
"""The round deck in the fen (2026-12-25): the ground of a fight in which the heroes stand still in the middle and monsters come at them from all
sides. An old round floor of boards in the water where four boardwalks meet, seen from higher up than the road; the same boards, the same water and
the same ink as cut_fen_road, drawn with the tools of scripts/climb_wood.py. Everything that stands upright (trees, reeds, posts) is a picture of its
own, which the game puts there. The deck is kept calm: middle tones, thin lines, nothing on it that is as dark or as bright as a figure.

  python scripts/climb_ring.py                 both tiles into src/assets/art, about half a minute (then run unity_art.py)
  python scripts/climb_ring.py look <folder>   the whole place as one jpg, from the tiles that are there

What it makes: cut_fen_ring_1 (left) and cut_fen_ring_2 (right).
Measures: stage px, x to the right, y down, (0, 0) is where the three stand; the picture goes from -1200 to 1200 and from -400 to 700, 1.7 px for one
stage px. What lies on the ground is squashed to .60 of its depth. A tile is 2044 x 1870 px: its own 2040 and 4 px of the other side at the seam, so
cut_fen_ring_1 goes from x -1200 to 2.35 and cut_fen_ring_2 from -2.35 to 1200. Only over the far bank's upper edge is it transparent.
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from climb_cut import curve, hexed, ink, mix, oval, strip, turned  # noqa: E402
from climb_wood import ART, INK, WATER, Drawing, Limb, bark, blades, board, light, one_leaf, shade, stones  # noqa: E402

K, LEFT, TOP, WIDE, HIGH, SEAM = 1.7, -1200, -400, 2400, 1100, 4
FLAT = .60                                      # how deep a thing on the ground looks
DECK, RIM, SPOKE, HUB = 560, 522, 158, 138      # the deck's edge, where its rim beam begins, where the beams between the wedges begin, the round middle
WALK = 162                                      # how wide the boardwalk towards us begins
FAR, NEAR = -64, 56                             # the two boardwalks at the sides: their upper and lower edge
WET = 45                                        # how far under the boards the water stands
BANK = -372
OLD = ["6e5747", "675143", "745d4a", "62504a"]  # the road's boards
GRAIN, JOINT, NAIL = "523f38", "3a2c2c", "33272a"
SEDGES = ["2b4f49", "385f51", "49705a"]


class Place(Drawing):
    """The table, its shapes given in stage px round (0, 0)."""
    def __init__(self):
        super().__init__(WIDE, HIGH, K)

    def _cut(self, polys, line, pad):
        return super()._cut([np.asarray(p, float) - (LEFT, TOP) for p in polys], line, pad)

    def seen(self, x, y):
        """The colour that lies there now."""
        i, j = int((y - TOP) * K), int((x - LEFT) * K)
        return self.c[min(self.H - 1, max(0, i)), min(self.W - 1, max(0, j))].copy()

    def cover(self, polys):
        """A mask of the whole table: where these shapes are."""
        got = self._cut(polys, 0, 3)
        out = np.zeros((self.H, self.W), np.float32)
        m, _, x, y = got
        out[y:y + m.shape[0], x:x + m.shape[1]] = m
        return out


def on(r, a, lift=0):
    """A place on the ground: so far from the middle, in this direction (0 = right, a quarter = towards us)."""
    r, a = np.asarray(r, float), np.asarray(a, float)
    return np.stack(np.broadcast_arrays(r * np.cos(a), r * np.sin(a) * FLAT - lift), -1)


def arc(r, a, b, n=60, lift=0):
    return on(r, np.linspace(a, b, n), lift)


def sun(x, y):
    """How much of the late light a place gets, -1 at the lower left to 1 at the upper right."""
    return max(-1.0, min(1.0, (x / DECK - y / (DECK * FLAT)) * .72))


def lit_wood(c, x, y):
    """The board's own colour, warmer towards the light and cooler away from it, a little lighter towards the middle."""
    s, r = sun(x, y), min(1.0, math.hypot(x, y / FLAT) / DECK)
    c = mix(ink(c), ink("d9a56a"), .18 * s) if s > 0 else mix(ink(c), ink("2f3a40"), -.17 * s)
    # The boards' own tones a little nearer to each other than on the road: here they lie in every direction, and the floor must stay calm.
    return hexed(mix(mix(c, ink("6b5648"), .28), ink("d8bd97"), .10 * (1 - r)))


# --- The water ---

def water(t, rnd):
    """The same water as under the road: hard steps, the lightest where the late light comes from, dark towards the corners and towards us."""
    t.put(np.array([(-1220, -384), (1220, -384), (1220, 720), (-1220, 720)]), WATER[4][1], line=0)
    for (x, y, rx, ry, wob), c in zip(((130, 10, 1330, 640, .05), (230, -60, 1230, 515, .06), (330, -130, 1130, 425, .07), (520, -235, 960, 300, .09)),
                                      (WATER[3][1], WATER[2][1], WATER[1][1], WATER[0][1])):
        t.put(oval(x, y, rx, ry, 220, wob, int(rx)), c, line=0)
    # The light between the trees lies on it in long flat pieces.
    for x, y, w, h, c in ((790, -282, 640, 78, "2a5355"), (850, -292, 430, 46, "37625d"), (905, -300, 250, 26, "55796a"), (930, -303, 130, 10, "8a8c68"),
                          (-560, -330, 360, 34, "24494e"), (-520, -334, 190, 15, "2f585a"), (330, -352, 230, 18, "2f5a5a")):
        sheen(t, x, y, w, h, c, rnd)


def sparks(t, rnd):
    """Under the bank the light from behind the trees lies on the water in thin bright lines, as behind the road."""
    for x, y, n, wide in ((900, -330, 7, 210), (560, -342, 4, 110), (300, -346, 3, 70), (-420, -344, 4, 120), (-880, -340, 2, 50)):
        for _ in range(n):
            a, b, w = x + rnd.uniform(-1, 1) * wide, y + rnd.uniform(-10, 26), rnd.uniform(18, 58)
            t.put(strip([(a - w / 2, b), (a, b - .6), (a + w / 2, b)], [.8, 2.6, .8], 6), "a59f6c" if x > 0 else "748a6c", line=0)


def sheen(t, x, y, w, h, c, rnd):
    """Light on water: a lens that falls apart into streaks at its edges."""
    ps = []
    n = max(3, int(h / 5))
    for i in range(n):
        u = (i + .5) / n * 2 - 1
        long = w * (1 - .62 * u * u) * rnd.uniform(.66, 1.0) * .5
        o = rnd.uniform(-.13, .13) * w
        ps.append(strip([(x + o - long, y + u * h / 2), (x + o - long * .3, y + u * h / 2 - 1), (x + o + long * .4, y + u * h / 2 + 1), (x + o + long, y + u * h / 2)],
                        [.6, h / n * 1.10, h / n * 1.16, .6], 8))
    t.put(ps, c, line=0)


def dash(t, x, y, w, k=.16, c="8cc0b4", thick=2.4):
    """One short ripple, in the colour of the water it lies on."""
    t.put(strip([(x - w / 2, y), (x, y - .8), (x + w / 2, y + .3)], [.8, thick, .8], 6), hexed(mix(t.seen(x, y), ink(c), k)), line=0)


def ripples(t, rnd):
    """A few long rings that go out from the deck, broken here and there, weakest where they run away from us; and the short ones of the road's
    water between them."""
    for i, (r, k) in enumerate(((1.065, .26), (1.12, .20), (1.20, .15), (1.31, .11))):
        a = rnd.uniform(0, 1)
        while a < 2 * math.pi + .4:
            long, parts = rnd.uniform(.35, .95), 7
            for j in range(parts):
                q = arc(DECK * r, a + long * j / parts, a + long * (j + 1) / parts, 7) + (0, WET * .8)
                x, y = q[3]
                flat = .30 + .70 * abs(math.sin(a + long * (j + .5) / parts)) ** 1.5
                e0, e1 = math.sin(math.pi * j / parts), math.sin(math.pi * (j + 1) / parts)
                if y > BANK + 14:
                    t.put(strip([tuple(p) for p in q[::2]], [.5 + 2.8 * e0 * flat, .5 + 1.4 * (e0 + e1) * flat, .5 + 2.8 * e1 * flat], 6), hexed(mix(t.seen(x, y + 5), ink("8cc0b4"), k * flat)), line=0)
            a += long + rnd.uniform(.12, .55)
    for i in range(330):
        x, y = rnd.uniform(-1190, 1190), rnd.uniform(-362, 690)
        near = math.hypot(x / DECK, (y - WET) / (DECK * FLAT))
        dash(t, x, y, rnd.uniform(16, 64), .15 if near < 1.7 else .10)


def lily(t, x, y, w, turn, c):
    a = np.linspace(.35, 2 * math.pi - .1, 30)
    p = np.concatenate([[(0, 0)], np.stack([w * np.cos(a - turn), w * .46 * np.sin(a - turn)], 1)]) + (x, y)
    t.put(p + (-1.2, 2.6), hexed(t.seen(x, y + w) * .78), line=0)
    t.put(p, c, line=1.1, side=1.8, lit=1.0)
    for f in (.9, 2.3, 3.9):
        t.stroke([(x, y), (x + math.cos(f - turn) * w * .7, y + math.sin(f - turn) * w * .32)], .9, shade(c, .74))


def lilies(t, rnd):
    """In groups, never one by one all over: where the water is still."""
    for x, y, n, wide in ((-905, 205, 9, 120), (-760, -265, 6, 90), (735, 300, 8, 105), (1010, -165, 6, 90), (-395, 415, 6, 80), (430, 455, 4, 70), (640, -285, 3, 46), (-1080, 520, 5, 80), (1085, 470, 5, 80)):
        for i in range(n):
            a, r = i * 2.4 + rnd.uniform(-.3, .3), wide * ((i + .3) / n) ** .6
            w = rnd.uniform(11, 23)
            s = sun(x, y)
            lily(t, x + math.cos(a) * r, y + math.sin(a) * r * .55, w, rnd.uniform(0, 6), ["2f534b", "2a4b47", "355a4d"][i % 3] if s > -.3 else ["264743", "2b4d47"][i % 2])


def tuft(t, x, y, big, rnd, n=8, wide=16):
    """Sedge that stands in the water, and its feet under it."""
    for j in range(5):
        a, long = x + (j - 2) * wide / 5, rnd.uniform(16, 28)
        for f, d in ((.26, 1.0), (.15, 1.5)):
            t.put(strip([(a, y), (a + 1.5, y + long * d * .5), (a + rnd.uniform(-3, 3), y + long * d)], [3.2, 2.6, .8], 6), hexed(mix(t.seen(a, y + long), ink("5a7a5e"), f)), line=0)
    t.put(oval(x, y + 1, wide * .8, 3.6, 30), hexed(mix(t.seen(x, y + 6), ink("8cc0b4"), .22)), line=0)
    blades(t, x, y + 2, n, big, wide, ["33584d", "426652", "2b4f49"], rnd, 4.8, 1.3)


def drowned(t, rnd):
    """What fell in long ago: it lies under the surface, and only its high end looks out."""
    for a, b, wide, wet in (((-1010, 330), (-838, 372), 25, .56), ((-960, 402), (-868, 356), 21, 1.0), ((660, 402), (812, 352), 25, .52), ((905, 60 + 130), (1010, 238), 22, 1.0)):
        a, b = np.array(a, float), np.array(b, float)
        c, keep = t.seen(*(a - (60, 30))), t.c.copy()
        t.line_ink = "141a22"
        board(t, a, b, wide, "5a4c44", rnd, (.06, .94))
        t.line_ink = INK
        # The part that lies under: nearly the water's own colour, cut off along a ragged line.
        d, m = b - a, t.cover([strip([tuple(a - (b - a) * .06), tuple(a + (b - a) * wet)], [wide * 2.4, wide * 2.4], 4)])[..., None] * .70
        t.c = t.c * (1 - m) + (keep * .85 + c * .15) * m
        if wet < 1:
            x, y = a + d * wet
            for j, (o, w) in enumerate(((-3, 46), (3, 62), (9, 38))):
                dash(t, x + (j - 1) * 9, y + o, w, .34, thick=2.8)
    # An old post, on its side.
    for way, w in (([(-735, 470), (-660, 482), (-585, 478)], 24), ([(1080, 300), (1010, 322), (948, 330)], 21)):
        c = t.seen(way[0][0], way[0][1] - 30)
        t.put(strip([(x - 5, y + 12) for x, y in way], [w, w * 1.1, w]), hexed(c * .70), line=0)
        l = Limb(way, [w, w * 1.05, w])
        t.put(l.polys, "4a4a49", line=1.6, side=7, lit=1.6)
        bark(t, l, rnd, 5, .08, .92, 1.2)
        x, y = way[-1]
        t.put(oval(x, y, w * .30, w * .52, 30), "68685a", line=1.5, side=1.4)
        t.put(oval(x, y, w * .14, w * .26, 24), "53544c", line=0)
        t.put(curve([(way[0][0] - 14, way[0][1] + 5), (way[1][0], way[1][1] + w * .34), (x + 8, y + w * .52), (way[1][0], way[1][1] + w * .85), (way[0][0], way[0][1] + w * .8)], 8), hexed(c), line=0)
        # Its other end has sunk.
        a, d = np.array(way[0], float), np.array(way[1], float) - way[0]
        m = t.cover([strip([tuple(a - d * .2), tuple(a + d * .62)], [w * 1.7, w * 1.5], 4)])[..., None] * .66
        t.c = t.c * (1 - m) + c * m
        for o, g in ((-6, 40), (0, 56), (6, 34)):
            dash(t, *(a + d * .62 + (o, o)), g, .32)
        dash(t, way[1][0] + (30 if d[0] > 0 else -30), way[1][1] + w * .52, 80, .3)
    # Stumps of piles of a deck that stood here before.
    for x, y, h in ((-812, 318, 15), (-770, 334, 9), (862, 372, 13), (-1105, -205, 12), (-1062, -196, 18), (712, 398, 8)):
        pile(t, x, y - h, y, rnd, 15)


# --- What the boards stand on ---

def pile(t, x, top, low, rnd, w=17, lean=0):
    """A post from under the boards down to the water, its ring there and its picture in it."""
    long = rnd.uniform(26, 44)
    for f, d in ((.34, .6), (.20, 1.0)):
        t.put(strip([(x + lean, low), (x + lean + 2, low + long * d * .5), (x + lean - 1, low + long * d)], [w, w * .96, w * .8], 6), hexed(mix(t.seen(x + lean, low + long + 6), ink("4b3f3d"), f)), line=0)
    t.put(oval(x + lean, low + .5, w, 4.4, 30), hexed(mix(t.seen(x + lean + w, low + 6), ink("8cc0b4"), .30)), line=0)
    t.put(oval(x + lean, low + 2.0, w * .78, 3.6, 30), hexed(t.seen(x + lean + w * 1.3, low + 9) * .92), line=0)
    l = Limb([(x, top), (x + lean * .5, (top + low) / 2), (x + lean, low)], [w, w * 1.04, w * 1.06])
    t.put(l.polys, "4b3f3d", line=1.7, side=6, lit=1.6)
    if low - top > 22:
        bark(t, l, rnd, 5, .1, .95, 1.2)
    t.put(strip([(x + lean * .8, low - 9), (x + lean, low)], [w * 1.02, w * 1.06]), "37443c", line=0)
    if low - top < 22:
        t.put(oval(x, top, w * .5, w * .24, 26), "67675a", line=1.4, side=1.2)


def beam(t, up, low, tone, rnd):
    """The long beam under the boards, between two lines."""
    t.put(np.concatenate([up, low[::-1]]), tone, line=1.7, side=5)
    n = len(up)
    for i in range(int(n / 6)):
        j = int(rnd.integers(0, n - 7))
        f = rnd.uniform(.25, .75)
        q = up[j:j + 7] * (1 - f) + low[j:j + 7] * f
        if np.linalg.norm(q[-1] - q[0]) > 12:
            t.stroke([tuple(q[0]), tuple(q[3]), tuple(q[-1])], 1.1)


def grain(t, q0, q1, f, c=GRAIN, wide=1.1):
    """A line of the wood along a board: `q0`, `q1` its two long edges, `f` how far across."""
    n = len(q0)
    a = q0 * (1 - f) + q1 * f
    t.stroke([tuple(a[0]), tuple(a[n // 2]), tuple(a[-1])], wide, c)


# --- The boardwalks ---

def side_walk(t, rnd, left):
    """The road of the other fights, from the edge of the picture to the deck."""
    a, b = (-1230, -470) if left else (470, 1230)
    x = np.arange(a, b + 1, 6.0)
    way = lambda y, h, n: np.stack([x, y + h * np.sin(x / n + y) + h * .6 * np.sin(x / (n * .37))], 1)
    # Its dark picture in the water, moved away from the light.
    dark(t, [np.array([(a, NEAR), (b, NEAR), (b, NEAR + WET + 26), (b - 40, NEAR + WET + 31), (a, NEAR + WET + 29)])], rnd, NEAR + WET + 29, a, b)
    t.put(np.array([(a, FAR + 10), (b, FAR + 10), (b, NEAR + WET), (a, NEAR + WET)]), "0f1c22", line=0)
    for px, w in stones(rnd, b - a, 108, 170):
        if abs(a + px) < 1190 and abs(a + px) > 545:
            pile(t, a + px, NEAR + 6, NEAR + WET + 9, rnd, 17, rnd.uniform(-5, 5))
    beam(t, way(NEAR + 14, 1.0, 60), way(NEAR + 29, 1.1, 50), "54463f", rnd)
    far, near = way(FAR, .9, 70), way(NEAR, .9, 80)
    t.put(np.concatenate([far, near[::-1] + (0, 9)]), "2c2226", line=2.0)
    deep = np.array([15, 17.5, 20, 22, 23.5, 25.])
    deep, k = np.concatenate([[0], np.cumsum(deep / deep.sum())]), 0
    for row in range(6):
        at = a - rnd.uniform(0, 200)
        while at < b:
            w = rnd.uniform(170, 330)
            q = np.linspace(at + 1, at + w - 1, 12)
            at += w
            if q[-1] < a or q[0] > b:
                continue
            k = (k + 1 + int(rnd.integers(3))) % 4
            hi, lo = np.interp(q, x, far[:, 1]), np.interp(q, x, near[:, 1])
            hand = rnd.uniform(-.7, .7, 12)
            up = np.stack([q, hi + (lo - hi) * deep[row] + .8 + hand], 1)
            low = np.stack([q, hi + (lo - hi) * deep[row + 1] - .8 + rnd.uniform(-.7, .7, 12)], 1)
            c = OLD[k]
            c = hexed(mix(ink(c), ink("d9a56a"), .07)) if not left else hexed(mix(ink(c), ink("2c3a48"), .12))
            plank(t, up, low, c, rnd, front=row == 5)
    t.put(np.concatenate([far + (0, 1.4), far[::-1] + (0, 6)]), "4c3b36", line=0)
    for i in range(7):
        px, w = rnd.uniform(a + 40, b - 40), rnd.uniform(16, 44)
        t.put(oval(px, FAR + 9 if i % 3 else NEAR - 7, w / 2, 3.6, 30, .3, i), "4f5c45", line=1.0, side=1.6, edge="2f3830")
    for i in range(12):
        px = a + (i + rnd.uniform(.1, .9)) * (b - a) / 12
        if abs(px) > 566:
            blades(t, px, FAR + 4, 7, rnd.uniform(9, 22), 11, SEDGES, rnd, 3.6, 1.2)
    for i in range(6):
        px = a + (i + rnd.uniform(.1, .9)) * (b - a) / 6
        if 580 < abs(px) < 1190:
            tuft(t, px, NEAR + WET + 10, rnd.uniform(24, 40), rnd)


def plank(t, up, low, c, rnd, front=False, nails=True, side=0):
    """A board between its two long edges: thin joint, light along its upper edge, grain, nails at its ends."""
    t.put(np.concatenate([up, low[::-1]]), c, line=.8, edge=JOINT)
    high = float(np.linalg.norm(low - up, axis=1).mean())
    f = 1.8 / max(high, 4)
    t.put(np.concatenate([up, (up * (1 - f) + low * f)[::-1]]), light(c, .10), line=0)
    long = float(np.linalg.norm(np.diff(up, axis=0), axis=1).sum())
    g = shade(c, .80)
    s = np.linspace(0, 1, len(up))
    at = lambda u: np.array([np.interp(u, s, up[:, 0]), np.interp(u, s, up[:, 1])]), lambda u: np.array([np.interp(u, s, low[:, 0]), np.interp(u, s, low[:, 1])])
    spot = lambda u, v: at[0](u) * (1 - v) + at[1](u) * v
    for _ in range(int(long / 58 + rnd.random())):
        u, v, l = rnd.uniform(.12, .86), rnd.uniform(.3, .82), rnd.uniform(18, 50) / long / 2
        t.stroke([tuple(spot(max(.04, u - l), v)), tuple(spot(u, v + rnd.uniform(-.05, .05))), tuple(spot(min(.96, u + l), v))], 1.1, g)
    if rnd.random() < .16:
        p = spot(rnd.uniform(.2, .8), .5)
        t.put(oval(p[0], p[1], 4.0, min(3.0, high * .16), 20), g, line=0)
    if nails and long > 60:
        for u in (5.5 / long, 1 - 5.5 / long):
            for v in (.28, .72):
                p = spot(u, v)
                t.put(oval(p[0], p[1], 1.5, 1.1, 12), NAIL, line=0)
    if front:
        t.put(np.concatenate([low + (0, .4), low[::-1] + (0, 8)]), shade(c, .62), line=1.6)


def dark(t, polys, rnd, y, a, b):
    """The dark picture of what stands in the water: flat, its lower edge broken into streaks."""
    ps = list(polys)
    for i in range(int((b - a) / 38)):
        x, w = rnd.uniform(a, b), rnd.uniform(30, 90)
        ps.append(strip([(x - w / 2, y + rnd.uniform(-3, 7)), (x, y + 3), (x + w / 2, y + rnd.uniform(-3, 7))], [.8, 4.6, .8], 6))
    m = t.cover(ps)[..., None] * .46
    t.c = t.c * (1 - m) + ink("0b1a22") * m


def cross_walk(t, rnd, y0, y1, w0, w1, lean=0, deep=(14, 18.5)):
    """A boardwalk that comes from the far bank or towards us: its boards lie across it, on two long beams."""
    x = lambda y: lean * (y - y0) / (y1 - y0)
    half = lambda y: (w0 + (w1 - w0) * (y - y0) / (y1 - y0)) / 2
    long = y1 - y0
    # What it leaves in the water: dark, on the side away from the light, its edge broken into streaks.
    side = [np.array([(x(y0) - half(y0) - 16, y0 + 58), (x(y1) - half(y1) - 26, y1 + 30), (x(y1) + half(y1) - 6, y1 + 30), (x(y0) + half(y0) - 4, y0 + 58)])] if long > 100 else []
    for y in np.arange(y0 + 66, y1, 13):
        w = rnd.uniform(24, 58)
        side.append(strip([(x(y) - half(y) - 4 - w, y), (x(y) - half(y) - 14, y + 1), (x(y), y)], [.8, 6, 6], 6))
    if side:
        m = t.cover(side)[..., None] * .46
        t.c = t.c * (1 - m) + ink("0b1a22") * m
    n = max(2, round(long / 105))
    for i in range(n):
        y = y0 + (i + .62) * long / n
        for s in (-1, 1):
            pile(t, x(y) + s * (half(y) + 3), y - 12, y + 26, rnd, 16)
    t.put(np.array([(x(y0) - half(y0) - 1, y0), (x(y0) + half(y0) + 1, y0), (x(y1) + half(y1) + 1, y1), (x(y1) - half(y1) - 1, y1)]), "2c2226", line=2.2)
    y, k = y0, 0
    while y < y1 - 3:
        h = min(rnd.uniform(*deep), y1 - y)
        k = (k + 1 + int(rnd.integers(3))) % 4
        e0, e1, tip = rnd.uniform(-2, 7), rnd.uniform(-2, 7), rnd.uniform(-1.0, 1.0)
        q = np.linspace(x(y) - half(y) - e0, x(y) + half(y) + e1, 8)
        up = np.stack([q, y + .8 + np.linspace(-tip, tip, 8) + rnd.uniform(-.5, .5, 8)], 1)
        c = lit_wood(OLD[k], x(y), y * .8)
        # Its cut ends, and the shadow it throws on the next one.
        plank(t, up, up + (0, h - 1.6), c, rnd)
        y += h
    for s in (-.62, .62):
        for i in range(int(long * 2 / sum(deep))):
            yy = y0 + (i + .5) * sum(deep) / 2
            t.put(oval(x(yy) + s * half(yy), yy, 1.5, 1.1, 12), NAIL, line=0)


# --- The deck ---

def shadow(t, rnd):
    """The deck's dark picture in the water, a little away from the light."""
    m = t.cover([oval(-26, WET + 30, DECK + 4, DECK * FLAT + 8, 200)] + [strip([tuple(p) for p in arc(DECK * 1.01, a, a + .16, 5) + (-24, WET + 32 + rnd.uniform(0, 9))], [.8, 5, 5, .8], 6) for a in np.linspace(.1, 3.0, 26)])[..., None] * .50
    t.c = t.c * (1 - m) + ink("0b1a22") * m


def front(r, d, n=140):
    """The half of a circle that is turned to us, so far under the boards."""
    return arc(r, 0, math.pi, n) + (0, d)


def under(t, rnd):
    """What one sees under the deck's front edge: the dark, posts, a beam, as under the road."""
    t.put([oval(0, WET, DECK - 3, DECK * FLAT - 3, 200)], "0f1c22", line=0)
    t.put(np.array([(3 - DECK, 0), (DECK - 3, 0), (DECK - 3, WET), (3 - DECK, WET)]), "0f1c22", line=0)
    # A thin light line where the water stands against that dark.
    a = .10
    while a < math.pi - .1:
        long = rnd.uniform(.05, .20)
        q = arc(DECK - 2, a, a + long, 6) + (0, WET + 2)
        t.put(strip([tuple(p) for p in q], [.6, 2.4, 2.4, .6], 6), "3a6062", line=0)
        a += long + rnd.uniform(.03, .16)
    a = .07
    while a < math.pi - .05:
        x, y = on(DECK - 15, a)
        pile(t, x, y + 6, y + WET + 11, rnd, 18, rnd.uniform(-5, 5))
        a += rnd.uniform(.185, .265) * (1 if abs(a - math.pi / 2) < .9 else .85)
    beam(t, front(DECK - 5, 19), front(DECK - 5, 34), "54463f", rnd)
    t.put(np.concatenate([front(DECK, 0), front(DECK, 15)[::-1]]), "2c2226", line=2.4)


def deck(t, rnd):
    """The floor: under all of it the dark that a joint shows, then the wedges of boards, the beams between them, the middle, the rim."""
    full = 2 * math.pi
    t.put(oval(0, 0, DECK, DECK * FLAT, 220), "2c2226", line=2.4)

    # The beams between the wedges stand where they once found ground: no two wedges are the same.
    n = 11
    spokes = (np.arange(n) + .28 + rnd.uniform(-.15, .15, n)) / n * full
    k = 0
    for w in range(n):
        a0, a1 = spokes[w], spokes[(w + 1) % n] + (full if w == n - 1 else 0)
        mid, half = (a0 + a1) / 2, (a1 - a0) / 2
        wide = np.array([rnd.uniform(33, 47) for _ in range(9)])
        rs = SPOKE - 4 + np.concatenate([[0], np.cumsum(wide / wide.sum())]) * (RIM + 6 - SPOKE + 4)
        new = int(rnd.integers(2, 8)) if w % 3 == 1 else -1
        for i in range(9):
            # A long one is laid in two pieces, never at the same place as its neighbour.
            cuts = [a0, a1] if rs[i] < 330 or rnd.random() < .5 else [a0, a0 + (a1 - a0) * (rnd.uniform(.30, .44) if i % 2 else rnd.uniform(.58, .72)), a1]
            for b0, b1 in zip(cuts, cuts[1:]):
                k = (k + 1 + int(rnd.integers(3))) % 4
                a = np.linspace(b0, b1, 12)
                # Straight boards between two beams, only a little bent to the round.
                bend = .45 + .55 * math.cos(half) / np.cos(a - mid) * 1.0
                lo_, hi_ = rs[i] * bend + 1.0, rs[i + 1] * bend - 1.0 if i < 8 else RIM + 5
                e = .8 / rs[i + 1]
                a = np.linspace(b0 + e, b1 - e, 12)
                inner, outer = on(lo_ + rnd.uniform(-.8, .8, 12), a), on(hi_ + rnd.uniform(-.8, .8, 12), a)
                # The upper edge is the one farther from us.
                up, low = (inner, outer) if math.sin(mid) > 0 else (outer, inner)
                x, y = (inner[6] + outer[6]) / 2
                c = "7b6852" if i == new else OLD[k]
                plank(t, up, low, lit_wood(c, x, y), rnd)
    # Two places where a board has broken off: one sees the dark under it.
    for r, a, w in ((509, 2.62, .060), (509, -1.08, .046)):
        q = [on(r + v, a + u * w) for u, v in ((-1, 14), (-.8, 5), (-.3, 2), (-.12, -5), (.35, -2), (.5, 5), (.85, 8), (1, 14))]
        t.put(np.array(q), "33282a", line=1.2, edge=JOINT)
    # The beams.
    for a in spokes:
        d = np.array([-math.sin(a), math.cos(a) * FLAT]) * 11
        way = np.array([on(r, a) for r in np.linspace(SPOKE - 6, RIM + 8, 9)])
        x, y = way[5]
        c = lit_wood("5e4b42", x, y)
        up, low = (way - d, way + d) if d[1] > 0 else (way + d, way - d)
        if abs(d[1]) < 2.6:
            up, low = (way + d, way - d) if d[0] > 0 else (way - d, way + d)
        t.put(np.concatenate([up + rnd.uniform(-.5, .5, up.shape), low[::-1] + rnd.uniform(-.5, .5, up.shape)]), c, line=1.2, side=2.2, lit=1.4, edge="2f2429")
        for j in range(5):
            f, g = rnd.uniform(.08, .7), rnd.uniform(.25, .75)
            q = [up[0] * (1 - s) * (1 - g) + up[-1] * s * (1 - g) + low[0] * (1 - s) * g + low[-1] * s * g for s in (f, f + .1, f + rnd.uniform(.14, .24))]
            t.stroke([tuple(p) for p in q], 1.1, shade(c, .72))
        for f in (.05, .5, .94):
            p = (up[0] + low[0]) / 2 * (1 - f) + (up[-1] + low[-1]) / 2 * f
            t.put(oval(p[0], p[1], 2.2, 1.6, 14), NAIL, line=0)
    middle(t, rnd)
    rim(t, rnd)


def middle(t, rnd):
    """The round middle: straight boards in a ring of beams."""
    full, turn = 2 * math.pi, math.radians(-17)
    t.put(oval(0, 0, SPOKE, SPOKE * FLAT, 120), "2c2226", line=1.4, edge="2f2429")
    e = np.array([math.cos(turn), math.sin(turn)])
    s = np.array([-e[1], e[0]])
    inside = t.cover([oval(0, 0, HUB, HUB * FLAT, 120)])
    keep, v, k = t.c.copy(), -HUB - 6, 1
    while v < HUB:
        w = rnd.uniform(29, 36)
        half = math.sqrt(max(400, HUB ** 2 - min(abs(v), abs(v + w)) ** 2)) + 8
        cuts = [-half, half] if half < 90 or rnd.random() < .4 else [-half, rnd.uniform(-.45, .45) * half, half]
        for a, b in zip(cuts, cuts[1:]):
            k = (k + 1 + int(rnd.integers(3))) % 4
            u = np.linspace(a + .7, b - .7, 12)
            up = (u[:, None] * e + (v + .9 + rnd.uniform(-.6, .6, 12))[:, None] * s) * (1, FLAT)
            low = (u[:, None] * e + (v + w - .9 + rnd.uniform(-.6, .6, 12))[:, None] * s) * (1, FLAT)
            plank(t, up, low, lit_wood(OLD[k], *((up[6] + low[6]) / 2)), rnd)
        v += w
    t.c = np.where(inside[..., None] > .02, t.c, keep)
    at = np.cumsum([0, .95, 1.2, 1.0, 1.15, .9]) + .4
    for i, a in enumerate(at):
        b = at[i + 1] if i + 1 < len(at) else at[0] + full
        ring(t, rnd, HUB - 1, SPOKE, a, b, "655146", 1.2)


def ring(t, rnd, r0, r1, a, b, tone, line, edge="2f2429", lit=1.4):
    """A piece of a round beam."""
    n = max(8, int((b - a) * 26))
    x, y = on((r0 + r1) / 2, (a + b) / 2)
    c = lit_wood(tone, x, y)
    skew = .012 if r1 > 300 else .03
    out = np.concatenate([arc(r1, a + skew, b + skew, n), arc(r0, b, a, n)])
    t.put(out, c, line=line, side=1.8, lit=lit, edge=edge)
    for _ in range(int((b - a) * (r0 + r1) / 2 / 60)):
        u, v = a + (b - a) * rnd.uniform(.1, .75), r0 + (r1 - r0) * rnd.uniform(.25, .75)
        q = arc(v, u, u + rnd.uniform(24, 60) / r1, 5)
        t.stroke([tuple(q[0]), tuple(q[2]), tuple(q[4])], 1.1, shade(c, .74))
    for u in (a + 11 / r1, b - 7 / r1):
        for v in (.3, .7):
            p = on(r0 + (r1 - r0) * v, u + skew * v)
            t.put(oval(p[0], p[1], 1.9, 1.4, 14), NAIL, line=0)


def rim(t, rnd):
    full, a, joints = 2 * math.pi, .19, []
    while a < full + .19 - .30:
        joints.append(a)
        a += rnd.uniform(.40, .60)
    joints.append(.19 + full)
    for a, b in zip(joints, joints[1:]):
        # Its side at the front, one step darker.
        ends = np.linspace(max(a, 0), min(b, math.pi), 40)
        # Where the boardwalk comes up to it there is no side to see.
        gate = [math.acos(x / DECK) for x in (WALK / 2, -WALK / 2)]
        for lo, hi in ((ends[0], min(ends[-1], gate[0])), (max(ends[0], gate[1]), ends[-1])):
            if hi - lo < .02:
                continue
            u = np.linspace(lo, hi, 40)
            top = on(DECK, u + .012 * (u < math.pi - .02))
            x, y = top[20]
            c = shade(lit_wood("62504a", x, y), .66)
            t.put(np.concatenate([top, top[::-1] + (0, 15)]), c, line=1.6)
            for _ in range(5):
                f = rnd.uniform(.05, .75)
                j = int(f * 39)
                q = top[j:j + 7] + (0, rnd.uniform(4, 11))
                t.stroke([tuple(q[0]), tuple(q[len(q) // 2]), tuple(q[-1])], 1.1)
        ring(t, rnd, RIM, DECK, a, b, "6a5548", 1.6, INK, 1.8)


def grown(t, rnd):
    """At the rim: moss, sedge that grows up behind it and stands before it, and the willows' leaves, more of them where the trees are."""
    for i, a in enumerate((-2.75, -2.3, -1.98, -1.18, -.82, -.33, .30, .74, 1.12, 1.95, 2.33, 2.86)):
        w, r = rnd.uniform(18, 40), (RIM + 8 if i % 3 else DECK - 9)
        x, y = on(r, a)
        s = math.degrees(math.atan2(math.cos(a) * FLAT, -math.sin(a)))
        s = s - 180 if s > 90 else s + 180 if s < -90 else s
        t.put(turned(oval(0, 0, w / 2, 4.6 + abs(math.sin(math.radians(s))) * 3, 34, .3, i + 3), s, to=(x, y)), hexed(mix(ink("4f5c45"), ink("33463f"), max(0, -sun(x, y)) * .5)), line=1.0, side=1.6, edge="2f3830")
    for a in np.linspace(-math.pi + .16, -.16, 19):
        a += rnd.uniform(-.07, .07)
        x, y = on(DECK, a)
        if abs(x) > 92 and (abs(y) > 74 or abs(x) < 500):
            blades(t, x, y + 5, 7, rnd.uniform(11, 26), 12, SEDGES, rnd, 3.8, 1.2)
    for a in (.24, .47, .52, .93, 1.22, 1.99, 2.15, 2.62, 2.70, 2.95):
        x, y = on(DECK - 6, a)
        tuft(t, x, y + WET + 13, rnd.uniform(26, 44), rnd)
    fallen = ["6b6a45", "5c6645", "7a6a46", "4f6147"]
    for i in range(64):
        a = rnd.uniform(-math.pi, math.pi) if i % 3 == 0 else -rnd.uniform(.1, math.pi - .1)
        r = DECK - 8 - 150 * rnd.random() ** 2.0
        x, y = on(r, a)
        long = rnd.uniform(9, 15)
        one_leaf(t, x, y, long, long * .36, rnd.uniform(50, 130) * (1 if i % 2 else -1), lit_wood(fallen[i % 4], x, y), .8, rnd.uniform(-.2, .2), rib=False)
    for i in range(26):
        a = rnd.uniform(-math.pi, math.pi)
        x, y = on(DECK * rnd.uniform(1.08, 1.5), a) + (0, WET)
        if y > BANK + 12:
            one_leaf(t, x, y, 11, 4, rnd.uniform(60, 120) * (1 if i % 2 else -1), "566247", .8, .1, rib=False)


# --- The far bank ---

def bank(t, rnd):
    """Dark mossy earth along the top. Its upper edge is open: there the game's trees stand."""
    x = np.arange(-1230, 1231, 10.0)
    top = -391 + 2.4 * np.sin(x / 71) + 1.7 * np.sin(x / 29 + 1) + 1.2 * np.sin(x / 13)
    low = BANK + 4.2 * np.sin(x / 97 + 2) + 2.4 * np.sin(x / 37) + 1.2 * np.sin(x / 11) + 1.5
    edge = np.stack([x, low], 1)
    # Its dark picture in the water.
    ps = [np.concatenate([edge, edge[::-1] + (0, 15)])]
    for i in range(70):
        a, w = rnd.uniform(-1200, 1200), rnd.uniform(30, 90)
        y = BANK + rnd.uniform(12, 26)
        ps.append(strip([(a - w / 2, y), (a, y + 1), (a + w / 2, y)], [.8, 4, .8], 6))
    m = t.cover(ps)[..., None] * .50
    t.c = t.c * (1 - m) + ink("0f222a") * m
    t.a *= 1 - t.cover([np.array([(-1230, -420), (1230, -420), (1230, BANK - 6), (-1230, BANK - 6)])])
    t.put(np.concatenate([np.stack([x, top], 1), edge[::-1]]), "20302f", line=1.8)
    # The earth under the grass, a hand high, and the moss that hangs over it in rags.
    a = -1210.0
    while a < 1200:
        w = rnd.uniform(34, 96)
        y = float(np.interp(a + w / 2, x, low))
        t.put(curve([(a, y - 13), (a + w * .2, y - 6 + rnd.uniform(-2, 1)), (a + w * .45, y - 3.5), (a + w * .7, y - 5.5), (a + w, y - 12), (a + w * .8, y - 17), (a + w * .2, y - 17)], 6), ["2f4a40", "2a433e", "38563f"][int(rnd.integers(3))], line=1.0, side=1.8, lit=1.0, edge="16201f")
        a += w * rnd.uniform(.72, 1.0)
    for i in range(34):
        a = rnd.uniform(-1200, 1200)
        y = float(np.interp(a, x, low))
        t.put(oval(a, y - 1, rnd.uniform(5, 13), rnd.uniform(3, 5), 24, .2, i), "39424a", line=1.1, side=2, lit=1)
    for i in range(150):
        a = -1200 + (i + rnd.uniform(0, 1)) * 16
        foot = float(np.interp(a, x, top)) + rnd.uniform(4, 15)
        blades(t, a, foot, 5, min(rnd.uniform(9, 20), foot + 398), 10, ["234240", "2b4f49", "2b4f49", "385f51"], rnd, 3.6, 1.1)
    for mid, n in ((-1120, 4), (-930, 2), (-705, 5), (-400, 3), (-215, 2), (190, 4), (395, 1), (610, 3), (820, 1), (1050, 5)):
        for i in range(n):
            a = mid + (i - n / 2) * 21 + rnd.uniform(-7, 7)
            tuft(t, a, float(np.interp(a, x, low)) + rnd.uniform(1, 9), rnd.uniform(14, 29), rnd, 7, 13)


def landing(t, rnd):
    """The short boardwalk from the bank: narrow boards, as it lies far off, and its upper end gone under earth and grass."""
    t.put(oval(2, -386, 96, 7, 60, .10, 4), "3b3330", line=1.2, edge="16201f", side=2)
    cross_walk(t, rnd, -385, -318, 122, 156, 3, (8.2, 10.6))
    for x, w, c in ((-66, 40, "2f4a40"), (58, 50, "2a433e"), (-20, 34, "3b3330"), (20, 30, "332d2c")):
        t.put(oval(x, -384.5, w / 2, 3.6, 30, .25, int(w)), c, line=1.0, edge="16201f", side=1.4)
    for x in (-88, -74, -60, -47, 45, 57, 70, 86):
        blades(t, x + rnd.uniform(-3, 3), -380 + rnd.uniform(-2, 3) + (5 if abs(x) > 64 else 0), 5, rnd.uniform(9, 16), 10, SEDGES, rnd, 3.6, 1.1)


def place():
    t, rnd = Place(), np.random.default_rng(12)
    water(t, rnd)
    sparks(t, rnd)
    ripples(t, rnd)
    lilies(t, rnd)
    drowned(t, rnd)
    for x, y in ((-690, 250), (-705, 262), (-1010, -262), (-985, -255), (745, 262), (1130, 205), (1112, 214), (845, -300), (-640, -300), (-1130, 420), (930, 505), (-480, 520), (560, 420)):
        tuft(t, x, y, rnd.uniform(28, 50), rnd)
    bank(t, rnd)
    shadow(t, rnd)
    landing(t, rnd)
    side_walk(t, rnd, True)
    side_walk(t, rnd, False)
    under(t, rnd)
    cross_walk(t, rnd, 322, 716, WALK, 190, -14)
    deck(t, rnd)
    grown(t, rnd)
    return t


def main():
    if sys.argv[1:2] == ["look"]:
        a, b = (Image.open(ART / f"cut_fen_ring_{i}@2x.webp").convert("RGBA") for i in (1, 2))
        s = Image.new("RGBA", (round(WIDE * K), round(HIGH * K)), (216, 200, 138, 255))
        s.alpha_composite(a.crop((0, 0, a.width - SEAM, a.height)))
        s.alpha_composite(b.crop((SEAM, 0, b.width, b.height)), (s.width // 2, 0))
        s.convert("RGB").save(Path(sys.argv[2]) / "ring.jpg", quality=93)
        return
    im = place().picture()
    half = im.width // 2
    for i, x in ((1, (0, half + SEAM)), (2, (half - SEAM, im.width))):
        part = im.crop((x[0], 0, x[1], im.height))
        part.save(ART / f"cut_fen_ring_{i}@2x.webp", lossless=True, quality=60, method=3)
        print(f"cut_fen_ring_{i} {part.size}")


if __name__ == "__main__":
    main()
