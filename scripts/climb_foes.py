#!/usr/bin/env python3
"""The road's monsters, cut from flat paper (2026-12-24, night, his "art direction needs a little help looks a bit AI ish"): the painted ones were
airbrushed fur and moss with a rim of any width; here each is a few big sheets of one flat colour laid on one another by hand (climb_cut.py), at
most four tones of a colour, one kind of eye, nothing smaller than an eye except claws and teeth. Since the evening of 2026-12-25 (his "still very
mobiley, maybe slightly too childish") their colours are dry and a step darker, for the six heroes are the bright ones, and nobody has a white button
eye or a smile any more: a flat yellow eye with a narrow upright pupil, a brow over it, teeth. The eight jointed ones (`mon_cut_`) come without a
rim, because the game lays that round the moving figure itself, once whole and once in loose parts, each part drawn complete under its neighbour;
Resources/Data/foes.json says where a part belongs and how it swings (read by Game/World/PaperMonster.CutRigs.cs). The two small painted ones
(`mini_cut_`) keep their bodies; colours, eyes, brows, mouths and thorns are laid over them (faced), then they get the same ink.

  python scripts/climb_foes.py                 all of it into src/assets/art and foes.json, half a minute (then run unity_art.py)
  python scripts/climb_foes.py look <folder>   old and new side by side, and the figures put together from their parts in five poses
  python scripts/climb_foes.py boar <folder>   draws only this one, beside the old one
  python scripts/climb_foes.py cards <folder>  all ten whole, with a thin line round them, as foe_<name>.png: what `climb_cards.py take` fetches
"""
import json
import math
import sys
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_cut import *  # noqa: E402,F403
from climb_cut import _blur  # noqa: E402

ART = str(HERE.parent / 'src' / 'assets' / 'art') + '/'
BOOK = HERE.parent / 'unity' / 'Assets' / 'Resources' / 'Data' / 'foes.json'
HIGH, PAD = 960, 5
CREAM, DARK = 'fbf1dc', '1d1530'
LINE = 2.8          # the dark line round a figure, px of the road (RoadBody.Border)
TAN, TAN2 = 'd8b98a', 'b08a5c'


# --- The table in the road's own measure ---

class Sheet(Table):
    """One px of the kit is one px of the road here, so shadows, light edges and rims are as wide on a small monster as on a giant; what is laid
    down comes in the drawing's own px (about 480 high). The fight shows the big ones mirrored, so they are cut mirrored (`turn`) and the
    finished picture is turned back: on the road the lamp then hangs at the upper right, as it does over everything else."""
    def __init__(self, box, tall, scale, px=HIGH, turn=True, only=None):
        k = px / tall
        self.s, self.box, self.turn, self.only = scale / k, box, turn, only
        super().__init__((box[2] - box[0]) * self.s, (box[3] - box[1]) * self.s, k)
        self.part, self.parts = 'body', []
        self.dark = np.zeros((self.H, self.W), np.float32)

    def mask(self, shape, pad=12):
        x0, y0, x1, _ = self.box
        q = [np.asarray(p, float)[:, :2] for p in (shape if isinstance(shape, list) else [shape])]
        m, x, y = super().mask([np.stack([x1 - p[:, 0] if self.turn else p[:, 0] - x0, p[:, 1] - y0], 1) * self.s for p in q], pad)
        if len(q) > 3 and m is not None:
            # A heap of leaves is one sheet: no pinholes where they meet, and the corners between them round, as a knife leaves them.
            r = 2.2 * self.k
            whole = ~grown(~grown(m > .5, r), r)
            soft = np.clip(_blur(whole.astype(np.float32), 1) * 2 - .5, 0, 1)
            m = np.where(grown(whole & (m <= .5), 2), np.maximum(m, soft), m)
        return m, x, y

    def lay(self, shape, colour, shade=.42, drop=2.6, soft=0, lip=0, under=0, **kw):
        """Flat and with nothing round it: lines are found where one colour ends (inkd). The shadow it throws has a hard edge and is kept apart in
        `dark` until the lines are there, or it would get lines of its own."""
        if self.part not in self.parts:
            self.parts.append(self.part)
        if self.only is not None and self.only != self.part:
            return
        m, x, y = super().lay(shape, colour, shade=0, drop=drop, lip=0, under=0, **kw) or (None, 0, 0)
        if m is None:
            return
        s = np.s_[y:y + m.shape[0], x:x + m.shape[1]]
        d = max(1, round(drop * self.k * .9))
        sh = np.zeros_like(m)
        sh[d:, :-d] = m[:-d, d:]
        self.dark[s] = np.maximum(self.dark[s], sh * shade) * (1 - m)

    def cover(self, shape):
        """The shape as a mask of the whole table, to keep other sheets inside it."""
        m, x, y = self.mask(shape)
        out = np.zeros((self.H, self.W), np.float32)
        out[y:y + m.shape[0], x:x + m.shape[1]] = m
        return out


def moved(a, d, fill=0):
    """A mask pushed `d` px down and to the left: where its shadow falls."""
    out = np.full_like(a, fill)
    if d > 0:
        out[d:, :-d] = a[:-d, d:]
    else:
        out[:d, -d:] = a[-d:, :d]
    return out


def grown(a, r):
    """The shape `r` px wider all round, its corners round."""
    h, w = a.shape
    n = int(r)
    c = np.cumsum(np.pad(a, ((0, 0), (n + 1, n + 1))), 1, dtype=np.int32)
    out = np.zeros((h, w), bool)
    for dy in range(-n, n + 1):
        q = int(math.sqrt(max(0, r * r - dy * dy)))
        row = c[:, n + 1 + q:n + 1 + q + w] - c[:, n - q:n - q + w] > 0
        if dy >= 0:
            out[dy:] |= row[:h - dy]
        else:
            out[:dy] |= row[-dy:]
    return out


def flooded(free, start):
    """Everything free that can be reached from `start`."""
    r = start & free
    n = -1
    while n != r.sum():
        n = r.sum()
        for ax in (0, 1):
            for back in (False, True):
                f, q = (np.flip(free, ax), np.flip(r, ax)) if back else (free, r)
                i = np.arange(f.shape[ax]).reshape((-1, 1) if ax == 0 else (1, -1))
                got = f & (np.maximum.accumulate(np.where(q, i, -1), ax) > np.maximum.accumulate(np.where(f, -1, i), ax))
                r = r | (np.flip(got, ax) if back else got)
    return r


def frame(shape):
    e = np.zeros(shape, bool)
    e[0], e[-1], e[:, 0], e[:, -1] = True, True, True, True
    return e


def rimmed(c, a, k, width, close=6):
    """The figure on one cream sheet that stands out `width` px of the road all round. Its edge bridges small notches, and no small hole is left in
    it, as a knife would cut it."""
    big = ~grown(~grown(a > .5, (width + close) * k), close * k)
    hole = ~big & ~flooded(~big, frame(big.shape))
    while hole.any():
        one = np.zeros_like(hole)
        one[np.unravel_index(np.argmax(hole), hole.shape)] = True
        one = flooded(hole, one)
        hole &= ~one
        if one.sum() < (13 * k) ** 2:
            big |= one
    big = np.clip((_blur(big.astype(np.float32), 2) - .5) * 2.2 + .5, 0, 1)
    face = ink(CREAM) * (1 - np.clip(big - moved(big, -max(1, round(k))), 0, 1)[..., None] * .16)
    sh = (_blur(moved(a, max(1, round(1.5 * k))), max(1, round(k / 2))) * (1 - a) * .34)[..., None]
    face = face * (1 - sh) + ink('2a1a4a') * sh
    o = a + big * (1 - a)
    return np.where(o[..., None] > 1e-4, (c * a[..., None] + face * (big * (1 - a))[..., None]) / np.maximum(o, 1e-4)[..., None], 0), o


# --- Shapes they share ---

def blob(pts, n=12):
    return curve(pts, n)


def eye(t, x, y, r, look=(.25, .1), lid=None, tilt=0, lidc='2f7d4a', white='ffd04f', ry=1.0, over=1.14, pupil=.46, plain=False):
    """The one kind of eye all of them have: a flat yellow round, a narrow upright pupil, one straight lid. No white ball with a big black dot, that
    is a toy's eye. `lid`: how far down it hangs (-1 open, 0 half)."""
    t.lay(oval(x, y, r, r * ry, n=60), white, shade=.36, drop=1.5, lip=0, under=.10)
    t.lay(oval(x + look[0] * r, y + look[1] * r, r * pupil * .62, r * pupil * 1.35, n=44), DARK, shade=0, lip=0, under=0)
    if lid is not None:
        a = math.asin(lid / over)
        q = np.linspace(math.pi - a, 2 * math.pi + a, 40)
        t.lay(turned(np.stack([np.cos(q), np.sin(q) * ry], 1) * r * over, tilt, to=(x, y)), lidc, **(dict(shade=0, lip=0, under=0) if plain else dict(shade=.42, drop=1.8, lip=.12)))


def claw(t, x, y, a, long=16, wide=9, c=TAN, fat=.32):
    """A claw, a thorn, a tooth: from (x, y), 0 = upward, 90 = to the right."""
    q = curve([(-wide / 2, 0, 1), (-wide * fat, -long * .52), (0, -long, 1), (wide * fat * 1.1, -long * .50), (wide / 2, 0, 1)], 6)
    t.lay(turned(q, a, to=(x, y)), c, shade=.34, drop=1.5, lip=.12)


def along(pts, w=None, n=14):
    """A smooth line, the way across it at each of its points, and how wide it is there."""
    q = curve(pts, n, closed=False)
    d = np.gradient(q, axis=0)
    d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    return q, np.stack([-d[:, 1], d[:, 0]], 1), None if w is None else np.interp(np.linspace(0, len(w) - 1, len(q)), range(len(w)), w)


def band(pts, w, n=14):
    """A strip with round ends."""
    q, _, ws = along([tuple(p) for p in pts], w, n)
    return [strip(pts, w, n), oval(*q[0], ws[0] / 2, ws[0] / 2, n=40), oval(*q[-1], ws[-1] / 2, ws[-1] / 2, n=40)]


def horn(t, pts, w, c=TAN, c2=TAN2, bands=3, at=.10, gap=.17):
    """A horn, with a few darker rings at its root."""
    t.lay(strip(pts, w), c, shade=.40, drop=2.4, lip=.2)
    q, s, ws = along(pts, w)
    keep = t.cover(strip(pts, w))
    for b in range(bands):
        i = int(len(q) * (at + gap * b))
        j = i + max(2, int(len(q) * .075))
        t.lay(np.array([q[i] + s[i] * ws[i], q[j] + s[j] * ws[j], q[j] - s[j] * ws[j], q[i] - s[i] * ws[i]]), c2, shade=0, lip=0, under=0, inside=keep)


def leafy(rx, ry, x, y, n, big, wide, rnd, spread=1.0, jit=6, core=.80, bare=0):
    """One sheet: a round of leaves cut in one piece. `bare`: none so many degrees to either side of straight down (a cuff over a paw)."""
    ps = [oval(x, y, rx * core, ry * core)]
    for i in range(n):
        a = (i + .5) / n * 360 * spread - 90 - 180 * spread + rnd.uniform(-jit, jit)
        r = math.radians(a)
        px, py = x + math.cos(r) * rx * .60, y + math.sin(r) * ry * .60
        L = big * rnd.uniform(.90, 1.14)
        whole, _ = leaf(L * 1.3, wide * 1.25, rnd.uniform(-.12, .12))
        if not bare or math.sin(r) < math.cos(math.radians(bare)):
            ps.append(turned(whole, a + 90, to=(px, py)))
    return ps


def fringe(pts, n, big, wide, a, to=None):
    """Leaves in a row along a line, all hanging the same way (0 = up, 180 = down), for a sheet's edge."""
    q = curve(pts, 16, closed=False)
    at = lambda u: q[int(u * (len(q) - 1))]
    return [turned(leaf(big * 1.2, wide, .08)[0], a if to is None else a + (to - a) * i / max(1, n - 1), to=at((i + .5) / n)) for i in range(n)]


def tufts(pts, n, deep, lean=.30, grow=(1, 1)):
    """A line whose edge is `n` tufts of fur, to go into an outline that runs clockwise on the screen."""
    q = curve(pts, 24, closed=False)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
    at = lambda u: np.array([np.interp(u * s[-1], s, q[:, 0]), np.interp(u * s[-1], s, q[:, 1])])
    out = []
    for i in range(n):
        a, b = at(i / n), at((i + 1) / n)
        d = b - a
        out_ = np.array([d[1], -d[0]]) / max(np.linalg.norm(d), 1e-6)
        h = deep * np.interp((i + .5) / n, np.linspace(0, 1, len(grow)), grow)
        tip = a + d * (.5 + lean) + out_ * h
        out += [(*a, 1), (*(a + (tip - a) * .5 + out_ * h * .15),), (*tip, 1)]
    return out + [(*b, 1)]


def torn(x, y, rx, ry, seed, sag=.05):
    """A round sheet with an uneven edge, as the scissors leave it, a little wider below."""
    rnd = np.random.default_rng(seed)
    a = np.linspace(0, 2 * math.pi, 240, endpoint=False)
    r = 1 + sum(h * np.sin(k * a + rnd.uniform(0, 6.3)) for k, h in ((7, .008), (11, .010), (17, .0085), (26, .0045)))
    return np.stack([x + rx * r * np.cos(a) * (1 + sag * np.sin(a)), y + ry * r * np.sin(a)], 1)


def wavy(x, y, long, w, bend):
    """A strip of weed that hangs down in waves."""
    q = np.linspace(0, 1, 7)
    return strip(np.stack([x + bend * np.sin(q * 3 * math.pi) + bend * q, y + long * q], 1), [w, w, w * .95, w * .85, w * .7, w * .45, 2])


def dome(t, x, y, rx, ry, V, tilt=0):
    """A shoulder of the drowned armour: three plates, one on the other."""
    T = lambda q: turned(q, tilt, to=(x, y))
    top = [(-.96, -.24), (-.52, -.84), (0, -1), (.52, -.84), (.96, -.24)]
    for c, y0, y1, w in ((V[1], .54, 1.0, 1.02), (V[2], .22, .66, 1.0), (V[3], -.30, .14, .965)):
        up = [(u * w, v * w) for u, v in top if v < y0 - .1]
        t.lay(T(blob([(-w * (1 if y0 > 0 else .90), y0)] + up + [(w * (1 if y0 > 0 else .90), y0), (w * .54, (y0 + y1 * 2) / 3 + .04), (0, y1), (-w * .54, (y0 + y1 * 2) / 3 + .04)]) * (rx, ry)), c,
              shade=.46, drop=3.6, lip=.18)


def shell(t, x, y, r, a):
    """A shell: a fan with three ribs."""
    q = np.linspace(-1.05, 1.05, 41)
    R = r * (.92 + .10 * np.abs(np.cos(q / 2.1 * math.pi * 4)))
    t.lay(turned(np.concatenate([np.stack([R * np.sin(q) * 1.1, r * .5 - R * np.cos(q) * 1.25], 1), [(r * .20, r * .62), (-r * .20, r * .62)]]), a, to=(x, y)), 'e6c78f', shade=.42, drop=2.4, lip=.2)
    for s in (-.52, 0, .52):
        t.lay(turned(np.array([(s * r * .10 - 1.2, r * .42), (s * r * .10 + 1.2, r * .42), (math.sin(s) * r * .92 + r * .055, r * .5 - math.cos(s) * r * 1.02), (math.sin(s) * r * .92 - r * .055, r * .5 - math.cos(s) * r * 1.02)]), a, to=(x, y)),
              'b98a52', shade=0, lip=0, under=0)


def fist(t, x, y, w, h, c, c2, fingers=4, nail=TAN):
    """A big paw: its back, the fingers over it, a claw on each."""
    t.lay(blob([(x - w * .5, y - h * .30), (x - w * .30, y - h * .56), (x + w * .30, y - h * .56), (x + w * .5, y - h * .30), (x + w * .46, y + h * .22),
                (x - w * .46, y + h * .22)]), c, shade=.42, drop=3, lip=.14)
    fw = w / fingers
    for i in range(fingers):
        fx = x - w * .5 + fw * (i + .5)
        L = h * (.50 if i in (0, fingers - 1) else .60)
        claw(t, fx, y + L * .84, 180, h * .36, fw * .66, nail)
        t.lay(blob([(fx - fw * .47, y - h * .02), (fx, y - h * .16), (fx + fw * .47, y - h * .02), (fx + fw * .42, y + L * .72), (fx, y + L * .98),
                    (fx - fw * .42, y + L * .72)]), c2, shade=.36, drop=2, lip=.16)


# --- The eight big ones, each in the parts that swing ---

def core(t, x, y):
    """The knot in the hollow: a lump of dark red root, one strand wound over it and lit. Three thorny bands come out of the hollow's edge, each from
    another side, bend over the lump and end on it in a point: they hold it. (Side by side they looked like a mouth, end to end like a road sign.)"""
    P = lambda *q: blob([(x + p[0], y + p[1], *p[2:]) for p in q])
    hollow = torn(x, y, 47, 51, 11)
    t.lay(hollow, '0c0a16', shade=0, lip=0, under=0)
    keep = t.cover(hollow)
    t.lay(P((-10, -38), (14, -36), (31, -20), (35, 6), (24, 30), (0, 39), (-25, 30), (-35, 8), (-30, -20)), '7c1f2e', shade=0)
    t.lay(P((-24, -20), (-4, -32), (20, -24), (29, 0), (18, 22), (-4, 28), (-18, 18), (-6, 10), (8, 8), (10, -6), (-4, -12)), 'aa383a', shade=.5, drop=2.4)
    for line, thorns in (([(-56, -30), (-30, -32), (-6, -17), (8, 6)], ((-30, -33, -4, 18), (-8, -20, 38, 16))),
                         ([(58, -20), (40, -2), (18, 14), (-10, 14)], ((38, 0, 128, 18), (13, 15, 176, 15))),
                         ([(-40, 50), (-32, 26), (-28, 4), (-14, -10)], ((-31, 22, -76, 18),))):
        for dx, dy, a, long in thorns:
            claw(t, x + dx, y + dy, a, long, 13)
        t.lay(strip([(x + u, y + v) for u, v in line], [17, 15, 11, 0]), '6d574e', shade=.55, drop=3, inside=keep)


def thornheart(t):
    """The giant of the fifth fight: heaps of leaves, lighter to the middle, his face and paws the lightest, and in the
    middle a black hollow where a dark red knot of root sits, held by three thorny bands: his weak spot, and no greeting card's heart any more."""
    rnd = np.random.default_rng(4)
    b = 492
    G = ['1b4238', '28563f', '3f6b3a', '7c9442']
    for part, x, c in (('far leg', 240, G[0]), ('near leg', 134, G[1])):
        t.part = part
        t.lay(blob([(x - 44, b - 130), (x, b - 168), (x + 44, b - 130), (x + 44, b - 80), (x + 41, b - 34), (x + 50, b - 6, 1), (x + 50, b, 1), (x - 50, b, 1),
                    (x - 50, b - 6, 1), (x - 41, b - 34), (x - 44, b - 80)]), c)
        for i in range(3):
            claw(t, x - 29 + i * 29, b, 0, 20, 21)
    # The far arm reaches forward.
    t.part = 'far arm'
    for x, y, a, L in ((306, 176, 38, 62), (344, 214, 58, 56)):
        claw(t, x, y, a, L, 28)
    t.lay([strip([(262, 204), (330, 236), (366, 296), (376, 362)], [80, 78, 72, 62]), oval(264, 206, 40, 40)] + fringe([(364, 247), (396, 332)], 2, 50, 34, 126), G[1])
    t.lay(leafy(46, 25, 376, 368, 8, 32, 25, rnd, core=.82, bare=56), G[2], shade=.40, drop=2.6)
    fist(t, 378, 394, 82, 62, G[3], G[3])
    # The body: three heaps of big leaves, one on the other, lighter to the middle, and in the middle a hollow.
    t.part = 'body'
    claw(t, 98, 160, -30, 62, 28)
    for rx, ry, dx, dy, c, n, big, wide in ((144, 158, -4, 0, G[0], 14, 82, 56), (112, 122, 6, 8, G[1], 11, 68, 52), (74, 80, 24, 16, G[2], 9, 50, 42)):
        t.lay(leafy(rx, ry, 186 + dx, 286 + dy, n, big, wide, rnd, core=.86, jit=4), c, shade=.44, drop=4.2, lip=.13)
    hx, hy = 216, 306
    core(t, hx, hy)
    # The near arm.
    t.part = 'near arm'
    claw(t, 66, 208, -58, 52, 28)
    t.lay([strip([(104, 214), (66, 284), (74, 388)], [84, 78, 70]), oval(104, 214, 42, 42)] + fringe([(40, 262), (38, 360)], 2, 46, 32, 218), G[1], shade=.44, drop=4.2, lip=.14)
    t.lay(leafy(66, 54, 102, 214, 9, 50, 40, rnd, core=.84, jit=4), G[2], shade=.42, drop=3.4, lip=.14)
    t.lay(leafy(48, 27, 74, 396, 8, 33, 26, rnd, core=.82, bare=56), G[2], shade=.40, drop=2.8)
    fist(t, 76, 424, 92, 68, G[3], G[3])
    # The head.
    t.part = 'head'
    x = 232
    horn(t, [(x - 44, 98), (x - 82, 76), (x - 102, 44), (x - 96, 6)], [46, 36, 22, 3])
    horn(t, [(x + 42, 98), (x + 80, 76), (x + 100, 44), (x + 94, 6)], [46, 36, 22, 3])
    t.lay(leafy(96, 82, x - 2, 120, 12, 56, 42, rnd, core=.84, jit=3), G[1], shade=.46, drop=4, lip=.14)
    x += 4
    t.lay([blob([(x - 54, 110), (x - 38, 84), (x, 76), (x + 38, 84), (x + 54, 110), (x + 48, 144), (x, 158), (x - 48, 144)])] +
          [turned(leaf(L, 22, .04)[0], 180 + a, to=(x + dx, 140)) for dx, L, a in ((-40, 42, 16), (-21, 56, 8), (0, 64, 0), (21, 56, -8), (40, 42, -16))],
          G[3], shade=.40, drop=3, lip=.17)
    x += 3
    t.lay(curve([(x - 34, 152, 1), (x, 140), (x + 34, 152, 1), (x + 24, 166), (x, 171), (x - 24, 166)], 10), DARK, shade=0, lip=0, under=0)
    for dx in (-22, 22):
        claw(t, x + dx, 167, 0, 18, 13, CREAM)
    for dx in (-9, 9):
        claw(t, x + dx, 143, 180, 10, 10, CREAM)
    eye(t, x - 23, 120, 17.5, (.30, .12))
    eye(t, x + 23, 120, 17.5, (.10, .12))
    t.lay(np.array([(x - 56, 88), (x - 28, 96), (x, 117), (x + 28, 96), (x + 56, 88), (x + 51, 107), (x + 26, 114), (x + 1, 133), (x - 26, 114), (x - 51, 107)]), G[0],
          shade=.44, drop=2.6, lip=.12)


def bogmother(t):
    """The giant of the tenth fight: a round back of stacked sheets, one huge sulking lip, half shut eyes."""
    rnd = np.random.default_rng(7)
    S = ['2f2b4c', '47416a', '635b86', '857ca3']
    O = ['8a6434', 'b48745', 'cba65a', 'dcc386']
    M = ['1c473c', '37633f', '6f8a42']
    for part, x, c, b in (('leg 2', 186, S[0], 462), ('leg 4', 334, S[0], 462), ('leg 1', 120, S[1], 470), ('leg 3', 270, S[1], 470)):
        t.part = part
        t.lay(blob([(x - 28, 372), (x, 350), (x + 28, 372), (x + 25, b - 22), (x + 34, b - 5, 1), (x + 34, b, 1), (x - 32, b, 1), (x - 32, b - 5, 1), (x - 25, b - 22)]), c)
        for i in range(3):
            claw(t, x - 18 + i * 19, b, 0, 15, 17)
    t.part = 'body'
    # Reeds and a toadstool stand behind the moss.
    for x, y, L, w, a, c in ((66, 152, 60, 16, -36, M[0]), (90, 128, 78, 17, -16, M[1]), (178, 84, 84, 18, -10, M[0]), (200, 80, 98, 19, 4, M[1]), (218, 80, 66, 16, 22, M[0]),
                             (322, 84, 92, 19, 6, M[1]), (344, 92, 66, 16, 24, M[0]), (392, 130, 62, 16, 38, M[1])):
        t.lay(turned(leaf(L * 1.15, w, .12)[0], a, to=(x, y)), c, shade=.36, drop=2.2)
    t.lay(strip([(138, 104), (134, 78), (136, 52)], [18, 15, 16]), 'cfa368', shade=.36, drop=2.2)
    t.lay(blob([(98, 60, 1), (102, 34), (134, 14), (166, 32), (172, 60, 1), (136, 68)]), '8a2c35', shade=.40, drop=2.4, lip=.2)
    # Its back, sheet on sheet; the last one is its face.
    for x, rx, ry, c in ((216, 210, 180, S[1]), (262, 166, 164, S[3])):
        t.lay(oval(x, 250, rx, ry, n=120), c, shade=.46, drop=4.2, lip=.15)
    # Warts on it, big ones and few.
    for x, y, r in ((62, 216, 17), (44, 270, 12), (84, 318, 20), (66, 372, 11)):
        t.lay(oval(x, y, r, r * .92, n=40), S[3], shade=.30, drop=2, lip=.2)
    keep = t.cover(oval(262, 250, 166, 164, n=120))
    for x, y, rx, ry, c in ((306, 340, 146, 108, O[0]), (326, 350, 112, 78, O[2])):
        t.lay(oval(x, y, rx, ry, n=90), c, shade=.34, drop=3.4, lip=.14, inside=keep)
    # The lip.
    line = [(142, 326), (166, 284), (224, 250), (306, 235), (388, 250), (430, 292)]
    t.lay(band([(158, 290), (222, 226), (306, 211), (390, 226), (424, 264)], [10, 28, 32, 28, 10]), DARK, shade=0, lip=0, under=0)
    t.lay(band(line, [30, 48, 56, 58, 54, 34]), O[1], shade=.50, drop=4.2, lip=.2)
    t.lay(band([(172, 268), (228, 240), (306, 226), (380, 240)], [8, 24, 28, 14]), O[3], shade=0, lip=0, under=0)
    # Eyes under heavy lids.
    for x, y, r, s in ((226, 166, 33, 1), (362, 162, 29, -1)):
        eye(t, x, y, r, (.20, .34), pupil=.46)
        t.lay(turned(blob([(-1.46, .02, 1), (-1.38, -.50), (-.80, -1.12), (0, -1.30), (.80, -1.12), (1.38, -.50), (1.46, .02, 1)]) * r, 13 * s, to=(x, y)), S[1], shade=.46, drop=3, lip=.14)
    for x in (290, 314):
        t.lay(oval(x, 186, 5.5, 4, n=20), S[1], shade=0, lip=0, under=0)

    def moss(arc, w, n, L, wide):
        q = curve(arc, 16, closed=False)
        ps = [band(arc, w)]
        for i in range(n):
            p = q[int((i + .5) / n * (len(q) - 1))]
            ps.append(turned(leaf(L * rnd.uniform(.85, 1.2), wide, 0)[0], 180 + (p[0] - 235) * -.16 + rnd.uniform(-6, 6), to=p))
        return sum(([p] if isinstance(p, np.ndarray) else p for p in ps), [])
    t.lay(moss([(80, 142), (142, 92), (236, 68), (328, 82), (398, 134)], [10, 42, 50, 42, 10], 8, 60, 46), M[0], shade=.46, drop=3.8, lip=.14)
    t.lay(moss([(112, 110), (164, 80), (238, 62), (314, 72), (366, 104)], [8, 34, 42, 34, 8], 6, 42, 42), M[2], shade=.40, drop=3, lip=.15)


def mossling(t):
    """The round one: the same few stacked sheets from dark to light, two dark red toadstools, a mossy brow low over its eyes and a mouth with teeth."""
    M = ['143c38', '1f5243', '356a3c', '567f3b', '82993e']
    for part, x, y, tilt, s in (('toadstool 1', 206, 92, -13, 1.0), ('toadstool 2', 284, 92, 5, .80)):
        t.part = part
        T = lambda q: turned(np.array(q, float) * s, tilt, to=(x, y))
        t.lay(T([(-10, 60), (-7, -36), (7, -36), (12, 60)]), 'cfa368', shade=.36, drop=2)
        t.lay(T(oval(0, -36, 32, 11)), '611f31', shade=.40, drop=2)
        t.lay(T(np.concatenate([oval(0, -36, 33, 46, n=80)[40:], [(33, -36)], oval(0, -36, 33, 10, n=80)[40:][::-1]])), '9c3034', shade=.36, drop=2, lip=.2)
    for part, x, s in (('leg 1', 128, -1), ('leg 3', 356, 1), ('leg 2', 256, 1)):
        t.part = part
        q = blob([(-24, -100), (0, -118), (24, -100), (23, -40), (25, -24), (40, -14), (42, 0, 1), (-28, 0, 1), (-24, -30)])
        t.lay(turned(q, 0, to=(x, 470), flip=s < 0), M[1], shade=.40, drop=3)
    t.part = 'body'
    # A few sprigs on its back.
    for x, y, a, L in ((92, 150, -46, 40), (132, 116, -24, 34), (372, 118, 26, 38), (420, 162, 50, 34)):
        t.lay([turned(leaf(L * m, 20, .1)[0], a + b, to=(x, y)) for b, m in ((-26, .85), (4, 1.15), (32, .8))], M[2], shade=.3, drop=2)
    for x, y, rx, ry, c, seed in ((250, 266, 222, 182, M[0], 1), (261, 260, 206, 170, M[1], 2), (273, 252, 189, 156, M[2], 3), (287, 244, 171, 140, M[3], 4), (302, 234, 151, 119, M[4], 5)):
        t.lay(torn(x, y, rx, ry, seed), c, shade=.44, drop=3, lip=.2)
    t.part = 'face'
    t.lay(blob([(172, 216), (196, 196), (306, 206), (412, 194), (436, 214), (432, 248), (394, 268), (340, 258), (306, 250), (272, 258), (218, 270), (180, 250)]), DARK, shade=0, lip=0, under=0)
    eye(t, 224, 232, 26, (.16, .02), pupil=.44)
    eye(t, 388, 230, 24, (.10, .02), pupil=.44)
    t.lay([blob([(148, 206), (160, 168), (226, 150), (306, 172), (384, 148), (446, 164), (458, 200), (420, 212), (366, 224), (306, 246), (244, 226), (190, 216)])] +
          [turned(leaf(L, 34, .06)[0], a, to=(x, y)) for x, y, L, a in ((172, 192, 48, 200), (272, 212, 38, 178), (340, 212, 38, 184), (440, 190, 48, 160))],
          M[2], shade=.44, drop=3, lip=.2)
    t.lay(blob([(226, 318, 1), (262, 298), (306, 292), (352, 296), (394, 314, 1), (356, 334), (306, 340), (260, 336)]), DARK, shade=0, lip=0, under=0)
    for x, h, a in ((256, 24, 0), (292, 15, 0), (326, 15, 0), (362, 24, 0)):
        claw(t, x, 338, a, h, 17, CREAM)


def revenant(t):
    """Drowned armour: a barrel with a helmet, two yellow eyes in the dark of it, shells on its shoulders, a rusty cleaver."""
    V = ['17434a', '246464', '3f8472', '7fae8b']
    R, R2, R3 = 'b9683f', '8a4a35', '6b3a35'
    W = ['4f7f3a', '93ba49']
    # The arm with the cleaver.
    t.part = 'blade arm'
    t.lay(band([(478, 160), (545, 225), (568, 300)], [96, 88, 72]), V[1], shade=.4, drop=3)
    A = lambda q: turned(np.array(q, float), -33, to=(566, 316))
    blade = A(curve([(60, -26, 1), (110, -32), (176, -64, 1), (186, -22), (168, 18), (120, 32), (60, 28, 1)], 12))
    t.lay(blade, 'a3abb9', shade=.4, drop=3, lip=.2)
    keep = t.cover(blade)
    t.lay(A(curve([(60, 14, 1), (118, 18), (156, 4), (172, -24), (176, -70, 1), (200, -40), (190, 40), (60, 50, 1)], 12)), 'd5dae0', shade=0, lip=0, under=0, inside=keep)
    t.lay(A(oval(86, -26, 30, 20, wob=.16, seed=3)), R, shade=0, lip=0, under=0, inside=keep)
    t.lay(A(oval(150, -48, 21, 15, wob=.16, seed=5)), R, shade=0, lip=0, under=0, inside=keep)
    t.lay(A(blob([(-54, -13, 1), (56, -13, 1), (56, 13, 1), (-54, 13, 1)])), R2, shade=.4, drop=2.4)
    t.lay(A(oval(-56, 0, 13, 20)), R3, shade=.4, drop=2)
    t.lay(A(blob([(48, -34), (57, -41), (66, -34), (66, 34), (57, 41), (48, 34)])), R3, shade=.4, drop=2.4)
    t.lay(oval(560, 308, 40, 34), V[2], shade=.40, drop=2.6)
    for i in range(3):
        t.lay(A(blob([(-26 + i * 23, -20), (-15 + i * 23, -26), (-4 + i * 23, -20), (-5 + i * 23, 16), (-15 + i * 23, 24), (-25 + i * 23, 16)])), V[2], shade=.40, drop=2.2, lip=.18)
    t.lay(turned(blob([(-54, -22), (0, -28), (54, -22), (47, 20), (0, 26), (-47, 20)]), -12, to=(558, 252)), V[3], shade=.42, drop=3, lip=.18)
    for part, x, c in (('far leg', 402, 0), ('near leg', 218, 1)):
        t.part = part
        t.lay(blob([(x - 48, 350), (x - 24, 318), (x + 24, 318), (x + 48, 350), (x + 46, 420), (x + 48, 470, 1), (x - 48, 470, 1), (x - 46, 420)]), V[c], shade=.4)
        t.lay(blob([(x - 54, 446), (x - 20, 428), (x + 30, 428), (x + 66, 450), (x + 72, 470, 1), (x - 56, 470, 1)]), V[c + 1], shade=.40, lip=.18)
    t.part = 'body'
    # The barrel, a belt round it, its far shoulder.
    t.lay(blob([(180, 245), (206, 150), (270, 104), (340, 96), (420, 110), (480, 166), (496, 248), (472, 330), (410, 388), (338, 402), (262, 390), (202, 332)]), V[0])
    hull = blob([(222, 236), (244, 158), (300, 116), (362, 106), (432, 122), (482, 176), (494, 248), (470, 324), (412, 378), (348, 390), (286, 376), (238, 318)])
    t.lay(hull, V[1], shade=.44, drop=4)
    keep = t.cover(hull)
    t.lay(blob([(306, 104, 1), (372, 100), (440, 122), (484, 180), (490, 250), (464, 318), (410, 368), (356, 384, 1), (326, 316), (314, 232)]), V[2], shade=.46, drop=4, lip=.18, inside=keep)
    t.lay(oval(462, 356, 62, 40, wob=.16, seed=8), R, shade=0, lip=.1, under=.1, inside=keep)
    belt = blob([(170, 268), (260, 304), (350, 314), (440, 300), (512, 268), (508, 304), (440, 338), (350, 352), (262, 342), (176, 308)])
    t.lay(belt, R2, shade=.44, drop=3, lip=.16, inside=t.cover(blob([(180, 245), (206, 150), (270, 104), (340, 96), (420, 110), (480, 166), (496, 248), (472, 330), (410, 388), (338, 402), (262, 390), (202, 332)])))
    t.lay(oval(338, 333, 33, 31), 'e6c78f', shade=.44, drop=3, lip=.2)
    t.lay(oval(338, 333, 18, 16.5), R2, shade=0, lip=0, under=0)
    t.lay([wavy(462, 150, 96, 17, 5), wavy(494, 146, 128, 18, -6)], W[0], shade=.4, drop=2.6)
    dome(t, 474, 94, 88, 80, V, 8)
    for x, y, s, a in ((452, 62, 1.0, -10), (506, 112, 1.0, 22)):
        shell(t, x, y, 21 * s, a)
    # The near arm hangs, its shoulder lies on it.
    t.part = 'near arm'
    t.lay([blob([(48, 150), (108, 120), (164, 150), (176, 240), (172, 330), (150, 376), (60, 376), (26, 320), (24, 230)])], V[1], shade=.46, drop=4)
    for i in range(4):
        x = 52 + i * 29
        L = 416 - abs(i - 1.4) * 7
        t.lay(blob([(x - 14, 352), (x, 340), (x + 14, 352), (x + 13, L - 16), (x, L), (x - 13, L - 16)]), V[2], shade=.42, drop=2.6, lip=.18)
    t.lay(blob([(26, 282), (98, 268), (172, 282), (168, 344), (100, 366), (34, 344)]), V[3], shade=.42, drop=3, lip=.18)
    t.part = 'shoulder'
    t.lay([wavy(40, 170, 150, 18, 6), wavy(80, 176, 108, 17, -6)], W[0], shade=.4, drop=2.6)
    t.lay([wavy(150, 170, 158, 20, -6), wavy(196, 160, 112, 18, 6)], W[1], shade=.42, drop=2.6)
    dome(t, 118, 106, 108, 92, V, -6)
    for x, y, s, a in ((60, 124, 1.0, -26), (112, 58, 1.1, 0), (172, 118, 1.0, 22)):
        shell(t, x, y, 24 * s, a)
    t.part = 'head'
    t.lay(blob([(230, 104), (228, 62), (252, 24), (308, 8), (366, 22), (394, 60), (394, 104), (370, 138), (312, 150), (256, 138)]), V[1], shade=.46, drop=4)
    t.lay(blob([(246, 92), (248, 52), (276, 22), (322, 12), (368, 26), (392, 62), (390, 100), (360, 124), (312, 130), (268, 122)]), V[2], shade=.40, drop=3, lip=.18)
    t.lay(blob([(306, 2, 1), (342, 2, 1), (350, 26), (350, 56, 1), (300, 56, 1), (298, 26)]), V[3], shade=.36, drop=2.4, lip=.18)
    t.lay(blob([(250, 64), (260, 48), (318, 42), (378, 48), (390, 64), (386, 104), (370, 118), (318, 124), (268, 118), (254, 104)]), V[0], shade=.36, drop=2.4)
    t.lay(blob([(264, 70), (270, 60), (318, 55), (370, 60), (377, 70), (373, 98), (362, 106), (318, 111), (276, 106), (268, 98)]), DARK, shade=0, lip=0, under=0)
    eye(t, 296, 84, 20, (.24, .06), lid=-.38, tilt=10, lidc=DARK, pupil=.46, plain=True)
    eye(t, 349, 83, 18.5, (.10, .06), lid=-.38, tilt=-10, lidc=DARK, pupil=.46, plain=True)


def bandit(t):
    """A fox in a mask of one violet leaf and a cloak of more of them, a thorn for a blade."""
    F = ['642e22', 'a04e2b', 'c67a42']
    P = ['3f2769', '5e3897', '855cc4']
    C, D = 'f1d6a2', '33203a'
    t.part = 'tail'
    # A brush of a tail, up behind its back: tufts on its outer side, dark and pale rings, a dark tip.
    q, s, w = along([(178, 374), (130, 392), (82, 374), (50, 326), (44, 268), (62, 216)], [46, 60, 70, 72, 56, 2], 20)
    n = len(q)
    s = s if s[n // 2][0] < 0 else -s
    out, inn = q + s * w[:, None] * .5, q - s * w[:, None] * .5
    tail = np.concatenate([curve(tufts([tuple(p) for p in out[int(n * .10):int(n * .86):7]], 4, 14, .38, (.7, 1, .9)) + [(*(out[int(n * .94)]),)], 8, closed=False), out[int(n * .95):], inn[::-1]])
    t.lay(tail, F[1])
    keep = t.cover(tail)
    # A ring's edge bows towards the tip.
    edge = lambda u: [q[int(u * (n - 1))] + s[int(u * (n - 1))] * o + (q[min(n - 1, int(u * (n - 1)) + 3)] - q[int(u * (n - 1)) - 3]) * (.8 - (o / 34) ** 2) for o in np.linspace(56, -44, 11)]
    for u0, u1, c in ((.15, .29, D), (.42, .55, D), (.55, .72, C), (.72, .995, D)):
        t.lay(np.array(edge(u0) + (edge(u1)[::-1] if u1 < .9 else [q[-1] + (q[-1] - q[-6]) * 4 + s[-1] * o for o in (-60, 60)])), c, shade=0, lip=.1, under=.1, inside=keep)
    for part, x, y, c in (('far leg', 250, 462, 0), ('near leg', 160, 470, 1)):
        t.part = part
        t.lay(blob([(x - 38, y - 90), (x, y - 130), (x + 36, y - 92), (x + 28, y - 48), (x + 16, y - 22), (x - 18, y - 22), (x - 34, y - 52)]), F[c], shade=.4)
        t.lay(blob([(x - 22, y - 30), (x + 12, y - 34), (x + 44, y - 16), (x + 50, y, 1), (x - 26, y, 1)]), D, shade=.36, drop=2.4)
    t.part = 'body'
    t.lay(blob([(160, 200), (236, 200), (262, 280), (262, 350), (236, 390), (162, 392), (124, 356), (128, 280)]), F[0])
    for n, L, wide, x, y, sp, c in ((7, 176, 62, 194, 208, 62, P[0]), (6, 132, 56, 198, 206, 62, P[1]), (5, 88, 46, 202, 206, 66, P[2])):
        t.lay([oval(x, y + 6, 46, 26)] + [turned(leaf(L * (1 - .16 * abs(i / (n - 1) - .5)), wide, .05)[0], 180 + sp * (.5 - i / (n - 1)), to=(x + (i / (n - 1) - .5) * 62, y)) for i in range(n)],
              c, shade=.46, drop=4, lip=.16)
    t.part = 'arm'
    # The thorn and the arm that holds it, under the head: drawn back, the thorn goes up behind the ears and not over the eyes.
    A = lambda q: turned(np.array(q, float), 0, to=(306, 304))
    line, w = [(-30, 24), (8, -6), (42, -50), (64, -96), (74, -146)], [15, 21, 26, 21, 0]
    for x, y, a in ((12, -22, -26), (38, -62, -36), (55, -102, -46), (34, -30, 118), (59, -68, 112), (74, -108, 104)):
        claw(t, 306 + x, 304 + y, a, 25, 23, 'a476bd', .15)
    t.lay(A(strip(line, w)), 'a476bd', shade=.36, drop=2.4, lip=.2)
    t.lay(A(strip([(14, -6), (46, -48), (67, -94), (74, -130)], [5, 10, 8, 0])), 'd3b2e0', shade=0, lip=0, under=0)
    t.lay(band([(212, 262), (246, 296), (296, 304)], [52, 44, 34]), F[1], shade=.44, drop=3.4, lip=.16)
    t.lay(blob([(268, 292), (282, 280), (314, 282), (328, 296), (322, 316), (298, 324), (274, 316)]), D, shade=.40, drop=2.6, lip=.2)
    for i in range(3):
        t.lay(turned(blob([(-9, -15), (0, -19), (9, -15), (9, 12), (0, 17), (-9, 12)]), 40, to=(290 + i * 13, 296 + i * 7)), D, shade=.5, drop=2, lip=.26)
    t.lay([oval(212, 254, 24, 18)] + [turned(leaf(L, 32, .05)[0], a, to=(x, 246)) for x, L, a in ((200, 58, 204), (212, 66, 180), (224, 58, 154))], P[2], shade=.44, drop=3, lip=.16)
    t.part = 'head'
    # Ears, the head, the pale half of the face, the leaf across the eyes.
    for q1, q2 in (([(112, 112), (110, 60), (126, 8, 1), (162, 40), (188, 74)], [(124, 92), (122, 60), (130, 32, 1), (150, 54), (164, 78)]),
                   ([(226, 72), (250, 40), (284, 14, 1), (296, 56), (292, 100)], [(248, 74), (262, 52), (278, 36, 1), (284, 62), (282, 88)])):
        t.lay(blob(q1), F[1])
        t.lay(blob(q2), D, shade=0, lip=0, under=0)
    back = tufts([(164, 222), (112, 196), (90, 150), (104, 96)], 4, 26, .34)
    t.lay(blob(back + [(140, 66), (200, 52), (258, 62), (296, 98), (318, 134), (322, 160), (296, 184), (250, 206), (206, 218)]), F[1], shade=.46, drop=4, lip=.16)
    t.lay(blob([(146, 72), (200, 54), (252, 62), (290, 96), (250, 92), (206, 96), (168, 104)]), F[2], shade=.3, drop=2.4, lip=.18)
    chin = tufts([(262, 204), (212, 224), (158, 214), (122, 176)], 5, 22, .30)
    t.lay(blob(chin + [(160, 158), (212, 156), (258, 140), (300, 134), (326, 146), (328, 162), (304, 182)]), C, shade=.36, drop=3, lip=.12)
    t.lay(blob([(108, 128, 1), (134, 110), (142, 84, 1), (172, 96), (196, 90), (222, 100), (246, 88), (266, 70, 1), (276, 92), (306, 94, 1), (296, 122), (270, 142), (240, 134), (222, 142),
                (206, 160, 1), (180, 154), (146, 146)]), P[1], shade=.42, drop=3, lip=.16)
    eye(t, 188, 124, 21, (.30, .16), lid=-.08, tilt=16, lidc=P[0], pupil=.48)
    eye(t, 256, 116, 18, (.24, .16), lid=-.08, tilt=-14, lidc=P[0], pupil=.48)
    t.lay(blob([(306, 140), (322, 132), (340, 138), (340, 152), (324, 162), (308, 154)]), DARK, shade=.36, drop=2)
    # The grin.
    grin = blob([(216, 172, 1), (244, 184), (280, 180), (306, 164, 1), (296, 184), (262, 202), (232, 194)])
    t.lay(grin, DARK, shade=0, lip=0, under=0)
    keep = t.cover(turned(grin - (260, 182), 0, size=.99, to=(260, 182)))
    for i, x in enumerate((226, 240, 255, 270, 285, 298)):
        t.lay(blob([(x - 7.4, 168 + 0, 1), (x + 7.4, 168, 1), (x + 4, 190 - abs(i - 2.5) * 1.2), (x, 194 - abs(i - 2.5) * 1.6, 1), (x - 4, 190 - abs(i - 2.5) * 1.2)], 4), CREAM, shade=0, lip=0, under=0, inside=keep)



def boar(t):
    """All shoulder and head: a slate boar with a mane of brick red thorns."""
    S = ['2e3850', '435271', '5f7294', '8799b7']
    R = ['6e2434', 'a8413f']
    K = '2a2138'

    def leg(part, x, y, c, w=1.0, top=150):
        t.part = part
        t.lay(blob([(x - 46 * w, y - top + 44), (x - 24 * w, y - top + 6), (x + 24 * w, y - top + 6), (x + 46 * w, y - top + 44), (x + 34 * w, y - 66), (x + 24, y - 24, 1), (x - 24, y - 24, 1),
                    (x - 34 * w, y - 66)]), S[c], shade=.42)
        t.lay(np.array([(x - 27, y - 30), (x + 27, y - 30), (x + 35, y), (x + 6, y), (x + 1, y - 16), (x - 4, y), (x - 33, y)]), K, shade=.36, drop=2)
    leg('far hind leg', 244, 462, 0)
    leg('far fore leg', 528, 462, 0)
    t.part = 'tail'
    t.lay(band([(112, 226), (64, 226), (40, 262), (44, 300)], [22, 14, 11, 9]), S[1])
    t.lay([turned(leaf(58, 26, .1)[0], a, to=(44, 294)) for a in (168, 192, 214)], R[1], shade=.40, drop=2.4)
    t.part = 'body'
    # Two rows of thorns down its back, one great back.
    q, _, _ = along([(84, 226), (128, 164), (226, 122), (346, 92), (466, 74), (566, 104)])
    d = np.gradient(q, axis=0)
    for n, L, c, off in ((10, 112, R[0], .0), (9, 90, R[1], .05)):
        ps = []
        for i in range(n):
            u = (i + .5) / n * .95 + off
            j = int(min(u, 1) * (len(q) - 1))
            k = .40 + .72 * min(1, u * 1.15)
            ps.append(turned(curve([(-32 * k, 26, 1), (-24 * k, -L * k * .38), (-14 * k, -L * k, 1), (14 * k, -L * k * .36), (32 * k, 26, 1)], 6), math.degrees(math.atan2(d[j][1], d[j][0])) - 10, to=q[j]))
        t.lay(ps, c, shade=.42, drop=3, lip=.18)
    t.lay(blob([(70, 290), (84, 214), (138, 156), (232, 122), (350, 94), (470, 76), (566, 108), (614, 196), (606, 290), (548, 356), (430, 380), (300, 372), (180, 376), (92, 350)]), S[1])
    # A dark belly, and a flank whose edge is fur like his cheek's: a plain round there looked bought from somewhere else.
    t.lay(blob([(84, 318)] + tufts([(120, 312), (260, 322), (400, 322), (520, 308)], 7, 20, .30) + [(560, 322), (548, 356), (430, 380), (300, 372), (180, 376), (92, 350)]), S[0], shade=0, lip=0, under=0)
    flank = tufts([(452, 368), (356, 346), (300, 268), (306, 184), (372, 104)], 6, 40, .30)
    t.lay(blob([(508, 84), (578, 128), (610, 214), (596, 300), (530, 352)] + flank), S[2], shade=.42, drop=4, lip=.16)
    leg('near hind leg', 144, 470, 1, 1.34, 222)
    leg('near fore leg', 440, 470, 2, 1.18, 196)
    t.part = 'head'
    # The far ear and tusk, the wedge of a head, the near tusk out of the lower jaw, the snout.
    t.lay(blob([(596, 160), (626, 106), (668, 84, 1), (672, 130), (654, 178)]), S[1])
    horn(t, [(716, 318), (752, 288), (764, 246), (748, 196)], [34, 30, 20, 3], bands=0)
    cheek = tufts([(586, 384), (536, 344), (514, 286), (512, 224), (540, 160)], 5, 36, .30)
    t.lay(blob([(704, 372), (650, 392)] + cheek + [(590, 130), (640, 142), (678, 190), (708, 240), (738, 268), (742, 332)]), S[3], shade=.46, drop=4.4, lip=.16)
    t.lay(blob([(572, 194), (536, 150), (530, 80, 1), (580, 98), (616, 136), (614, 180)]), S[2], shade=.44, drop=3.4)
    t.lay(blob([(576, 176), (553, 140), (546, 104, 1), (576, 120), (597, 148)]), R[0], shade=0, lip=0, under=0)
    eye(t, 630, 222, 26, (.30, .12), pupil=.46)
    t.lay(turned(blob([(-1.42, .04, 1), (-1.30, -.50), (-.70, -1.10), (.10, -1.22), (.90, -.96), (1.36, -.40), (1.42, .04, 1)]) * 26, 24, to=(630, 222)), S[0], shade=.44, drop=2.6, lip=.14)
    t.lay(blob([(676, 262), (712, 252), (742, 266), (752, 306), (742, 350), (708, 366), (676, 352), (662, 308)]), S[2], shade=.40, drop=3, lip=.16)
    t.lay(turned(oval(0, 0, 25, 47), 7, to=(738, 308)), '9c4450', shade=.44, drop=3, lip=.18)
    for y in (288, 326):
        t.lay(turned(oval(0, 0, 7.5, 11), 7, to=(742, y)), '5a2234', shade=0, lip=0, under=0)
    t.lay(band([(596, 353), (628, 349), (668, 351), (706, 358)], [6, 9, 9, 6]), S[0], shade=0, lip=0, under=0)
    horn(t, [(640, 380), (680, 352), (694, 306), (674, 244)], [44, 38, 26, 3], bands=0)
    t.lay(blob([(600, 356), (636, 362), (676, 362), (712, 360), (700, 380), (656, 398), (612, 388)]), S[3], shade=.40, drop=2.6, lip=.16)


def toad(t):
    """A fat teal toad with a few big warts, and all of its tongue."""
    T = ['124652', '1b686c', '2f8a7d', '9dbf86']
    A = ['95582f', 'bb7f40']
    PK = ['8e2f48', 'c25566']

    def foot(x, y, c, s=1.0):
        t.lay([blob([(x - 24 * s, y - 34), (x + 20 * s, y - 34), (x + 42 * s, y - 10), (x + 44 * s, y, 1), (x - 30 * s, y, 1), (x - 28 * s, y - 12)])], c, shade=.4, drop=2.4)
        for i in range(3):
            claw(t, x - 14 * s + i * 24 * s, y, 0, 17 * s, 20 * s)
    for part, x, y in (('far hind leg', 236, 460), ('far fore leg', 492, 460)):
        t.part = part
        t.lay(blob([(x - 34, y - 120), (x - 18, y - 150), (x + 18, y - 150), (x + 34, y - 120), (x + 26, y - 60), (x + 24, y - 20), (x - 26, y - 20), (x - 28, y - 60)]), T[0])
        foot(x, y, T[0], .92)
    t.part = 'body'
    for x, y, L, w, a, c in ((160, 146, 96, 22, -24, '3f8f58'), (190, 140, 92, 22, 26, '3f8f58'), (174, 144, 122, 24, 1, 'd9a63c'), (52, 262, 62, 20, -52, '3f8f58'), (66, 240, 70, 20, -24, 'd9a63c')):
        t.lay(turned(leaf(L * 1.12, w, .1)[0], a, to=(x, y)), c, shade=.36, drop=2.2)
    t.lay(blob([(28, 330), (40, 232), (108, 150), (210, 104), (320, 84), (440, 84), (548, 108), (588, 180), (586, 268), (540, 340), (440, 382), (300, 392), (150, 386), (54, 372)]), T[1])
    t.lay(blob([(120, 330), (126, 240), (180, 164), (270, 116), (370, 92), (460, 88), (552, 114), (588, 184), (584, 268), (536, 334), (440, 372), (300, 380), (180, 374)]), T[2], shade=.44, drop=4, lip=.17)
    # The throat, the bumps of its eyes, the mouth from one side to the other.
    for x, y, rx, ry, c in ((452, 306, 134, 72, T[1]), (462, 300, 120, 56, T[3])):
        t.lay(oval(x, y, rx, ry), c, shade=.36, drop=3, lip=.12)
    t.lay([oval(388, 106, 76, 72), oval(534, 108, 62, 62), blob([(300, 190), (330, 130), (450, 96), (560, 118), (600, 190), (560, 240), (430, 252), (320, 236)])], T[2], shade=.42, drop=4, lip=.17)
    mouth = blob([(300, 250, 1), (350, 222), (446, 208), (536, 212), (590, 234, 1), (578, 260), (530, 278), (446, 284), (356, 272)])
    t.lay(mouth, '4a1d38', shade=0, lip=0, under=.2)
    for x, y, r, lk in ((390, 112, 46, (.22, .22)), (536, 114, 38, (.16, .22))):
        eye(t, x, y, r, lk, lid=-.02, tilt=12 if x < 460 else -12, lidc=T[1], over=1.30, pupil=.46)
    for x in (462, 486):
        t.lay(oval(x, 176, 6, 4.5, n=20), T[0], shade=0, lip=0, under=0)
    for x, y, r in ((176, 226, 27), (252, 160, 21), (262, 268, 23), (104, 292, 20), (322, 326, 17)):
        t.lay(oval(x, y, r * 1.36, r * 1.30, wob=.05, seed=r), T[1] if x > 130 else T[0], shade=.3, drop=2.2, lip=.1)
        t.lay(oval(x, y, r, r * .95, wob=.05, seed=r), A[1], shade=.36, drop=2.4, lip=.2)
    for part, x, y, w, top in (('near hind leg', 92, 470, 1.5, 176), ('near fore leg', 366, 470, 1.0, 150)):
        t.part = part
        t.lay(blob([(x - 38 * w, y - top + 46), (x - 21 * w, y - top + 6), (x + 21 * w, y - top + 6), (x + 38 * w, y - top + 46), (x + 32 * w, y - 70), (x + 24, y - 22), (x - 26, y - 22), (x - 32 * w, y - 70)]), T[2], shade=.44, drop=4, lip=.17)
        foot(x, y, T[2])
    t.part = 'tongue'
    line = [(444, 254), (502, 262), (546, 306), (596, 334), (642, 312), (644, 268), (612, 250)]
    t.lay(band(line, [34, 46, 50, 42, 32, 27, 24]), PK[1], shade=.44, drop=3.4, lip=.18)
    t.lay(strip([(462, 256), (508, 272), (546, 314), (582, 337)], [2, 10, 11, 2]), PK[0], shade=0, lip=0, under=0)


def toad_full(t):
    """The same toad with half a dozen Tadpoles in it, blown up to a ball. It is drawn at .72 of the toad's own measure (500 high are 250 px of the
    road). The skin over the belly is stretched light and thin, and they lie behind it as dark shapes; the last one's tail hangs out between its lips."""
    T = ['124652', '1b686c', '2f8a7d', '9dbf86']
    A = 'bb7f40'
    B = ['6fa67c', '9dbf86', 'c6d49c']                  # the belly's skin, from its thick edge to where it is thinnest
    IN = ['4a4068', '716c80', 'dfe3b4', '94a477']       # seen through it: one that lies against the skin, one farther in, the skin it lifts, the skin beside it
    GULLET = '1a1322'

    def leg(part, hip, knee, x, y, c, way, s, w):
        t.part = part
        t.lay(band([hip, knee, (x - way * 6, y - 16)], w), T[c], shade=.44, drop=3)
        F = lambda q: turned(q, 0, to=(x, y), flip=way < 0)
        t.lay(F(blob([(-24 * s, -30 * s), (14 * s, -34 * s), (46 * s, -14 * s), (56 * s, 0, 1), (-26 * s, 0, 1), (-28 * s, -14 * s)])), T[c], shade=.4, drop=2.4)
        for i in range(3):
            claw(t, x + way * (-9 * s + i * 25 * s), y, way * 7 * i, 17 * s, 20 * s)
    leg('far hind leg', (120, 410), (54, 428), 26, 482, 0, -1, .66, (54, 44, 26))
    leg('far fore leg', (570, 400), (646, 420), 674, 482, 0, 1, .66, (54, 44, 26))
    t.part = 'body'
    for x, y, L, w, a, c in ((190, 82, 66, 16, -58, '3f8f58'), (244, 56, 58, 16, 24, '3f8f58'), (216, 68, 74, 17, -18, 'd9a63c'), (42, 222, 48, 15, -84, '3f8f58'), (52, 194, 52, 15, -56, 'd9a63c')):
        t.lay(turned(leaf(L * 1.12, w, .1)[0], a, to=(x, y)), c, shade=.36, drop=2.2)
    ball = blob([(26, 290), (46, 194), (104, 112), (194, 56), (306, 34), (420, 48), (530, 96), (612, 164), (654, 246), (662, 326), (634, 404), (564, 460), (450, 488), (330, 492), (212, 486), (110, 448), (46, 380)])
    t.lay(ball, T[1])
    keep = t.cover(ball)
    t.lay(blob([(82, 322), (92, 218), (150, 130), (244, 76), (344, 52), (450, 62), (550, 110), (626, 172), (662, 250), (668, 326), (632, 398), (560, 454), (450, 480), (330, 484), (206, 474), (116, 418)]), T[2], shade=.44, drop=4, inside=keep)
    # The belly. The thick skin of the back is pulled apart into points where the thin one begins.
    skin = t.cover(ball) * t.cover(blob([(156, 452), (92, 414, 1), (134, 390), (142, 372), (78, 352, 1), (146, 338), (150, 318), (92, 288, 1), (164, 292), (178, 272), (134, 234, 1), (204, 252), (220, 236), (198, 192, 1),
                                         (252, 226), (290, 214), (420, 246), (520, 262), (606, 272), (650, 330), (628, 398), (556, 450), (440, 477), (320, 481), (220, 472)]))
    t.lay(ball, B[0], shade=0, inside=skin)
    for x, y, rx, ry, c in ((388, 356, 252, 106, B[1]), (396, 350, 214, 84, B[2])):
        t.lay(oval(x, y, rx, ry, wob=.02, seed=5), c, shade=0, inside=skin)

    def round_(shape, dx, dy, dark):
        """The side of something round that is turned from the lamp: one hard step, and no line where it begins."""
        if t.only in (None, 'body'):
            t.dark = np.maximum(t.dark, t.cover(shape) * (1 - t.cover(np.asarray(shape) + (dx, dy))) * dark)

    def tadpole(x, y, size, turn, near=True, bend=1, face=None):
        """One of them behind the skin: a round body, a tail to where it is turned, and of its face only the eyes, where it lies against the skin."""
        P = lambda q, d=(0, 0): turned(q, turn, to=(x + d[0], y + d[1]), size=size)
        tail = [(26, 2), (62, 6 * bend), (94, 20 * bend), (120, 50 * bend)]
        whole = lambda g, d=(0, 0): [P(oval(0, 0, 52 + g, 45 + g), d), P(strip(tail, [66 + g * 2, 38 + g * 2, 24 + g * 2, 2 + g]), d)]
        if near:
            t.lay(whole(3, (-5, -6)), IN[2], shade=0, inside=skin)
            t.lay(whole(3, (4, 5)), IN[3], shade=0, inside=skin)
        t.lay(whole(0), IN[0 if near else 1], shade=0, inside=skin)
        if face is not None:
            for ex, ey, r, lean in ((-6, -4, 14, 24), (32, -7, 10, -28)):
                e = oval(0, 0, r, r * .85)
                t.lay(turned(turned(e[e[:, 1] > -r * .10], lean, to=(ex, ey)), face, to=(x, y), size=size), 'd3b04c', shade=0, inside=skin)
    tadpole(252, 296, .86, 160, False, 1)
    tadpole(478, 314, .88, 174, False, 1)
    tadpole(372, 416, 1.12, 176, True, 1, face=8)
    tadpole(200, 370, .96, -14, True, -1, face=-20)
    tadpole(562, 392, 1.02, 182, True, .5, face=-12)
    round_(ball, -34, -30, .30)
    # Its head: no neck is left, only the eyes stand out, and the cheeks.
    t.lay([oval(446, 122, 58, 56), oval(578, 132, 48, 48), blob([(376, 190), (404, 130), (480, 108), (600, 136), (652, 186), (662, 240), (600, 262), (480, 254), (386, 250)])], T[2], shade=.42, drop=4)
    for x, y, r, lk, far in ((450, 118, 54, (.16, .10), 0), (586, 126, 44, (.18, .10), 1)):
        t.lay(oval(x + 1, y + 7, r * 1.10, r * 1.08), T[1], shade=0)
        eye(t, x, y, r, lk, lid=-.52, tilt=-12 if far else 12, lidc=T[1], over=1.13, pupil=.31)
        round_(oval(x, y, r, r), -r * .26, -r * .24, .30)
    for x in (522, 542):
        t.lay(oval(x, 194, 6, 5, n=20), T[0], shade=0)
    t.lay(oval(652, 246, 44, 50, wob=.03, seed=7), T[1], shade=.46, drop=4)
    t.lay(oval(647, 241, 43, 47, wob=.03, seed=7), T[2], shade=0)
    round_(oval(647, 241, 43, 47, wob=.03, seed=7), -12, -11, .24)
    t.lay(band([(384, 272), (450, 262), (540, 258), (636, 270)], [26, 28, 28, 24]), T[1], shade=.42, drop=3)
    t.lay(band([(380, 262), (450, 250), (540, 246), (638, 258)], [6, 7, 7, 6]) + [oval(528, 249, 33, 13)], GULLET, shade=0)
    for x, y, a, L in ((436, 254, 176, 20), (470, 250, 184, 24), (580, 252, 176, 22), (608, 254, 186, 18)):
        t.lay(turned(curve([(-3.4, 0, 1), (-2, -L * .5), (0, -L, 1), (2, -L * .5), (3.4, 0, 1)], 5), a, to=(x, y)), T[0], shade=0)
    t.lay(oval(350, 248, 64, 61, wob=.035, seed=3), T[1], shade=.46, drop=5)
    t.lay(oval(343, 241, 60, 56, wob=.035, seed=3), T[2], shade=0)
    round_(oval(343, 241, 60, 56, wob=.035, seed=3), -13, -13, .24)
    for x, y, r in ((130, 226, 20), (270, 96, 17), (54, 330, 14), (216, 172, 13), (364, 82, 12)):
        t.lay(oval(x, y, r * 1.36, r * 1.30, wob=.05, seed=r), T[1] if x > 100 else T[0], shade=.3, drop=2.2)
        t.lay(oval(x, y, r, r * .95, wob=.05, seed=r), A, shade=.36, drop=2.4)
    leg('near hind leg', (126, 436), (80, 446), 58, 500, 2, -1, .72, (62, 54, 30))
    leg('near fore leg', (594, 436), (632, 450), 640, 500, 2, 1, .68, (50, 44, 28))
    t.part = 'tadpole tail'
    for x, y, a_, L in ((553, 280, 62, 24), (580, 308, 42, 24)):
        t.lay(turned(curve([(-13, 7, 1), (-5, -L * .5), (4, -L, 1), (6, -L * .4), (13, 7, 1)], 8), a_, to=(x, y)), '4b3090', shade=.36, drop=2)
    # One hind foot of it is still out too.
    t.lay([strip([(522, 252), (505, 270), (496, 290)], [14, 17, 12]), blob([(489, 284), (503, 285), (508, 302, 1), (500, 297), (496, 307, 1), (491, 298), (481, 302, 1)])], '4b3090', shade=.4, drop=2)
    line = [(530, 248), (533, 272), (552, 314), (598, 342), (658, 322)]
    t.lay(strip(line, [24, 50, 48, 28, 1]), '7650bd', shade=.44, drop=3.4)
    t.lay(strip([(522, 264), (526, 290), (552, 332), (596, 351)], [2, 11, 11, 1]), '4b3090', shade=0)
    t.lay(oval(529, 247, 14, 11), GULLET, shade=0)


def lurker(t):
    """A long violet crocodile that is mostly mouth."""
    L = ['2a1f4a', '432f72', '5f4694', '8871b4']
    A = ['95582f', 'bb7f40']

    def leg(part, x, y, c, w=1.0, top=170):
        t.part = part
        t.lay(blob([(x - 62 * w, y - top + 60), (x - 36 * w, y - top + 8), (x + 36 * w, y - top + 8), (x + 62 * w, y - top + 60), (x + 50 * w, y - 70), (x + 46, y - 34), (x + 74, y - 14), (x + 78, y, 1), (x - 52, y, 1), (x - 50, y - 34)]), L[c], shade=.42)
        for i in range(3):
            claw(t, x - 22 + i * 38, y, 0, 27, 32)
    leg('far hind leg', 356, 438, 0, .84, 158)
    leg('far fore leg', 700, 452, 0, .84)
    t.part = 'body'
    spine = [(34, 360), (82, 272), (180, 196), (330, 136), (520, 104), (700, 98), (860, 120)]
    q, s, _ = along(spine)
    n = 13
    ps = []
    for i in range(n):
        j = int((i + .6) / n * (len(q) - 1))
        d = -s[j] if s[j][1] > 0 else s[j]
        a = math.degrees(math.atan2(d[1], d[0])) + 90
        h = 46 + 26 * math.sin(math.pi * min(1, (i + 2) / n))
        ps.append(turned(curve([(-44, 30, 1), (-20, -h * .45), (8, -h, 1), (26, -h * .4), (44, 30, 1)], 6), a, to=q[j]))
    t.lay(ps, L[0], shade=.4)
    hull = blob([(24, 412, 1), (22, 352), (62, 280), (150, 206), (300, 144), (500, 108), (690, 100), (860, 116), (930, 200), (920, 300), (820, 352), (640, 372), (440, 368), (300, 336), (220, 312),
                 (150, 326), (106, 352), (92, 384), (112, 404, 1), (76, 428)])
    t.lay(hull, L[1], shade=.44, drop=4)
    keep = t.cover(hull)
    t.lay(blob([(180, 330), (330, 330), (470, 352), (660, 354), (820, 330), (930, 280), (960, 420), (600, 460), (200, 420)]), A[1], shade=0, lip=.1, under=.1, inside=keep)
    t.lay(blob([(170, 300), (300, 288), (460, 316), (640, 322), (800, 300), (930, 240), (960, 380), (900, 316), (800, 336), (640, 350), (460, 346), (310, 318), (180, 320)]), L[2], shade=0, lip=0, under=0, inside=keep)
    for x, y, rx, ry, sd in ((250, 214, 56, 27, 2), (470, 184, 68, 32, 4), (640, 236, 48, 26, 9), (118, 300, 28, 26, 12)):
        t.lay(oval(x, y, rx, ry, wob=.14, seed=sd), A[1], shade=0, lip=.12, under=.1, inside=keep)
    leg('near hind leg', 236, 447, 2, 1.12, 200)
    leg('near fore leg', 812, 462, 2, 1.0, 200)
    t.part = 'head'
    # Its head is held up a little. The lower jaw, the dark of the mouth, teeth, and the long upper jaw over them.
    up = -7
    U = lambda q: turned(q, up, at=(856, 226))
    P = lambda x, y: U([(x, y)])[0]
    t.lay(U(blob([(850, 250), (930, 300), (1060, 346), (1200, 362), (1340, 356), (1352, 388), (1310, 418), (1180, 424), (1020, 408), (900, 368), (836, 310)])), L[1], shade=.46, drop=4)
    t.lay(U(blob([(880, 264), (980, 300), (1120, 324), (1260, 330), (1350, 326), (1344, 366), (1200, 374), (1060, 358), (940, 318)])), '2a1238', shade=0, lip=0, under=0)
    for x, h in ((1010, 40), (1096, 46), (1180, 46), (1262, 42)):
        claw(t, *P(x, 372 + (x - 1010) * .02), up - 4, h, 36, CREAM)
    for x, y, h in ((1046, 306, 40), (1134, 318, 46), (1222, 324, 50), (1312, 322, 60)):
        claw(t, *P(x, y - 10), up + 180, h, 38, CREAM)
    top = U(blob([(796, 250), (790, 160), (850, 96), (960, 78), (1060, 104), (1150, 176), (1240, 214), (1300, 206), (1346, 196), (1388, 226), (1392, 282), (1364, 322), (1280, 330), (1160, 328), (1040, 312),
                (940, 288), (880, 262), (850, 290)]))
    t.lay(top, L[2], shade=.46, drop=4.4, lip=.17)
    keep = t.cover(top)
    t.lay(U(blob([(1010, 108), (1086, 128), (1160, 188), (1244, 224), (1310, 214), (1350, 204), (1392, 232), (1380, 262), (1300, 264), (1200, 262), (1100, 224), (1030, 170)])), L[3], shade=0, lip=.1, under=.08, inside=keep)
    t.lay(U(oval(1346, 226, 15, 10)), L[0], shade=0, lip=0, under=0)
    for x, y, r, lk in ((1042, 92, 56, (.26, .10)), (926, 96, 70, (.28, .10))):
        x, y = P(x, y)
        t.lay(oval(x, y, r * 1.24, r * 1.22), L[2], shade=.42, drop=3.4, lip=.17)
        eye(t, x + 8, y + 8, r * .80, lk, lid=.0, tilt=16 + up / 2, lidc=L[1], over=1.34, pupil=.46)


# name: the old picture's file, how high it is on the road, how it is drawn, and how its parts move (joint, pivot on the drawing, pull, strike, sway)
FOES = {
    'thornheart': dict(old='mon_climb_thornheart@2x', tall=470, draw=thornheart, stride=64, reach=40, armReach=.06, joints={
        'far leg': ('Claw', (240, 372), 3, -4, -6), 'near leg': ('Claw', (134, 372), 3, -4, 6), 'far arm': ('Arm', (266, 208), -49, 16, 6),
        'near arm': ('Claw', (104, 214), -22, 16, -5), 'head': ('Head', (232, 176), -12, 14, 4)}),
    'bogmother': dict(old='mon_climb_bogmother@2x', tall=430, draw=bogmother, stride=40, reach=0, armReach=0, joints={
        'leg 1': ('Claw', (120, 396), 3, -4, 7), 'leg 2': ('Claw', (186, 396), 3, -4, -7), 'leg 3': ('Claw', (270, 396), 3, -4, -7), 'leg 4': ('Claw', (334, 396), 3, -4, 7)}),
    'sunken_revenant': dict(old='mon_climb_sunken_revenant@2x', tall=208, draw=revenant, stride=55, reach=30, armReach=.12, joints={
        'blade arm': ('Arm', (484, 166), -36, 26, 5), 'near leg': ('Claw', (218, 356), 3, -4, 12), 'far leg': ('Claw', (402, 356), 3, -4, -12),
        'near arm': ('Claw', (108, 160), 4, -24, 3), 'shoulder': ('Body', None, 0, 0, 0), 'head': ('Head', (312, 124), -6, 9, 3)}),
    'bramble_bandit': dict(old='mon_climb_bramble_bandit@2x', tall=178, draw=bandit, stride=60, reach=30, armReach=.12, joints={
        'tail': ('Tail', (142, 374), 16, -22, 9), 'near leg': ('Claw', (160, 376), 3, -4, 13), 'far leg': ('Claw', (250, 370), 3, -4, -13),
        'head': ('Head', (198, 204), -7, 10, 3), 'arm': ('Arm', (212, 260), -45, 30, 6)}),
    'thornback_boar': dict(old='mon_climb_thornback_boar@2x', tall=186, draw=boar, stride=57, reach=0, armReach=0, joints={
        'far hind leg': ('Claw', (246, 352), 3, -4, -12), 'far fore leg': ('Claw', (532, 352), 3, -4, 12), 'tail': ('Tail', (108, 226), -24, 34, 13),
        'near hind leg': ('Claw', (146, 330), 3, -4, 12), 'near fore leg': ('Claw', (442, 340), 3, -4, -12), 'head': ('Head', (560, 230), 23, -14, 5)}),
    'mire_toad': dict(old='mon_climb_mire_toad@2x', tall=158, draw=toad, stride=40, reach=54, armReach=0, joints={
        'near hind leg': ('Claw', (92, 350), 3, -4, 12), 'far hind leg': ('Claw', (236, 344), 3, -4, -12), 'near fore leg': ('Claw', (366, 366), 3, -4, 12),
        'far fore leg': ('Claw', (492, 344), 3, -4, -12), 'tongue': ('Tongue', (438, 248), -8, -13, 4)}),
    'mire_toad_full': dict(old='mon_climb_mire_toad@2x', tall=250, draw=toad_full, stride=40, reach=12, armReach=0, joints={
        'near hind leg': ('Claw', (122, 432), 3, -4, 10), 'far hind leg': ('Claw', (110, 410), 3, -4, -10), 'near fore leg': ('Claw', (598, 432), 3, -4, 10),
        'far fore leg': ('Claw', (580, 400), 3, -4, -10), 'tadpole tail': ('Tongue', (530, 248), -10, 14, 24)}),
    'bog_lurker': dict(old='mon_climb_bog_lurker', tall=104, draw=lurker, stride=57, reach=0, armReach=0, joints={
        'far hind leg': ('Claw', (356, 340), 3, -4, -12), 'far fore leg': ('Claw', (700, 340), 3, -4, 12), 'near hind leg': ('Claw', (236, 316), 3, -4, 12),
        'near fore leg': ('Claw', (812, 326), 3, -4, -12), 'head': ('Head', (856, 226), -18, 5, 4)}),
    'mossling': dict(old='mon_climb_mossling@2x', tall=162, draw=mossling, stride=55, reach=0, armReach=0, flat=('face',), joints={
        'toadstool 1': ('Plume', (215, 118), -30, 29, 13), 'toadstool 2': ('Plume', (282, 112), -30, 29, 13), 'leg 1': ('Claw', (128, 390), 3, -4, 14), 'leg 2': ('Claw', (256, 394), 3, -4, -14),
        'leg 3': ('Claw', (356, 390), 3, -4, 14), 'face': ('Eye', (306, 222), 6, -14, 3)}),
}


# --- From the table to the pictures ---

def inkd(c, a, name, dark=None, shade=.30):
    """The last thing that is done to a figure or to one of its parts: its ink (climb_flat.py, inky), as wide on the road for all of them, wider on
    the two giants. Done before the picture is turned back: the shade lies at the lower left on the road."""
    from climb_flat import inky
    tall = FOES[name]['tall'] if name in FOES else SMALL[name][1]
    k = HIGH / tall
    im = Image.fromarray(np.dstack([(np.clip(c, 0, 1) * 255 + .5).astype('uint8'), (np.clip(a, 0, 1) * 255 + .5).astype('uint8')]), 'RGBA')
    big = 1.75 if tall > 400 else 1
    q = np.asarray(inky(im, 1.35 * k * big, 1.25 * k * big, max(3.4, tall * .024) * k, shade, lit=1.6 * k * big, light=.20, least=14,
                              lo=9 if big == 1 else 3.5, hi=26 if big == 1 else 10), np.float32) / 255
    c = q[..., :3]
    if dark is not None:
        c = c * (1 - dark[..., None] * (1 - ink('2a1a4a')))
    # What is not solid is the soft edge or nothing: it takes the ink's colour.
    return np.where((a > .5)[..., None], c, ink('1a1322')), a


def laid(name, px=HIGH, room=14):
    """Every part of one figure drawn whole on a table of its own, all of them of one size, and where on that the figure's picture lies. The shadow a
    part throws on what lies under it is not in its picture: the game draws it, hard, wherever the part is just then (PaperMonster.Shade)."""
    f = FOES[name]
    k = px / f['tall']
    rough = Sheet((-80, -60, 1560, 560), f['tall'], .5, px)
    f['draw'](rough)
    ys, xs = np.where(rough.a > .5)
    xs = rough.W - 1 - xs
    x0, y0, x1, y1 = xs.min() * 2 - 80, ys.min() * 2 - 60, xs.max() * 2 - 78, ys.max() * 2 - 58
    scale = (px - 2 * PAD * px / HIGH) / (y1 - y0)
    m = room * k / scale + 12
    box = (x0 - m, y0 - m, x1 + m, y1 + m)
    tables = []
    low = None
    for part in rough.parts:
        t = Sheet(box, f['tall'], scale, px, only=part)
        f['draw'](t)
        c, a = inkd(t.c, t.a, name, t.dark, 0 if part in f.get('flat', ()) else .30)      # a face lies flat: its teeth keep their light
        tables.append((part, c, a))
        low = a if low is None else a + low * (1 - a)
    return tables, box, scale, low


def over(tables):
    c, a = np.zeros_like(tables[0][1]), np.zeros_like(tables[0][2])
    for _, c2, a2 in tables:
        o = a2 + a * (1 - a2)
        c = np.where(o[..., None] > 1e-4, (c2 * a2[..., None] + c * (a * (1 - a2))[..., None]) / np.maximum(o, 1e-4)[..., None], 0)
        a = o
    return c, a


def image(c, a):
    return Image.fromarray(np.dstack([(np.clip(c, 0, 1) * 255 + .5).astype('uint8'), (np.clip(a, 0, 1) * 255 + .5).astype('uint8')])[:, ::-1].copy(), 'RGBA')


def one(name, folder):
    """One alone: old, new, and at its size in a fight on both grounds."""
    t0 = time.time()
    f = FOES[name]
    old = Image.open(ART + f['old'] + '.webp').convert('RGBA')
    if old.height != HIGH:
        old = old.resize((old.width * HIGH // old.height, HIGH), Image.LANCZOS)
    tables, box, scale, low = laid(name)
    c, a = over(tables)
    ys, xs = np.where(a > .3)
    w, h = xs.max() - xs.min() + 1 + 2 * PAD, HIGH
    k = HIGH / f['tall']
    g = round(5 * k)
    s = np.s_[max(0, ys.min() - PAD - g):ys.max() + PAD + g, max(0, xs.min() - PAD - g):xs.max() + PAD + g]
    rc, ra = rimmed(c, a, k, LINE)
    new = image(rc[s], ra[s])
    cx = (a.sum(0) * np.arange(a.shape[1])).sum() / a.sum() - xs.min()
    oa = np.asarray(old, float)[..., 3]
    H = round(f['tall'] * .96)
    q = [old.resize((round(old.width * H / HIGH), H), Image.LANCZOS), new.resize((round(new.width * H / HIGH), round(new.height * H / HIGH)), Image.LANCZOS)]
    wide = max(q[0].width, q[1].width)
    W = 60 + old.width + new.width + 40 + wide * 2 + 60
    s = Image.new('RGB', (W, 1040), (30, 62, 84))
    s.paste(old, (20, 40), old)
    s.paste(new, (40 + old.width, 1000 - new.height + g + 10), new)
    x = 80 + old.width + new.width
    s.paste(Image.new('RGB', (W - x, 520), (217, 138, 76)), (x, 520))
    for i in (0, 1):
        for j in (0, 1):
            s.paste(q[i], (x + 10 + i * (wide + 20), 505 + j * 520 - q[i].height), q[i])
    s.save(Path(folder) / 'foe_try.jpg', quality=92)
    print(name, 'ratio', round(w / h, 3), 'old', round(old.width / old.height, 3), 'middle', round(1 - cx / (w - 2 * PAD), 3), 'old',
          round((oa.sum(0) * np.arange(old.width)).sum() / oa.sum() / old.width, 3), round(time.time() - t0, 1), 's', [p for p, *_ in tables])


def bled(im):
    """The colours run on where the picture is empty, so no dark line shows where the game softens an edge."""
    q = np.asarray(im).copy()
    p = im.convert('RGBa')
    for f in (4, 16):
        r = np.asarray(p.reduce(f).resize(im.size, Image.BILINEAR), np.float32)
        free = (q[..., 3] == 0) & (q[..., :3].max(-1) == 0) & (r[..., 3] > 0)
        q[free, :3] = np.clip(r[free, :3] / r[free, 3:] * 255, 1, 255)
    return Image.fromarray(q, 'RGBA')


def packed(sizes, gap=12, most=2048):
    """Places for these pieces on one sheet, in rows, with empty paper between them: the sheet's size and where each piece begins."""
    order = sorted(range(len(sizes)), key=lambda i: -sizes[i][1])
    best = None
    for wide in range(256, most + 1, 32):
        if max(w for w, _ in sizes) + 2 * gap > wide:
            continue
        rows, at = [], [None] * len(sizes)          # a row: where it begins, how high it is, how far it is filled
        for i in order:
            w, h = sizes[i]
            row = next((r for r in rows if r[2] + w + gap <= wide), None)
            if row is None:
                row = [rows[-1][0] + rows[-1][1] + gap if rows else gap, h, gap]
                rows.append(row)
            at[i] = (row[2], row[0])
            row[2] += w + gap
        high = (rows[-1][0] + rows[-1][1] + gap + 3) // 4 * 4
        if high <= most and (best is None or wide * high < best[0][0] * best[0][1]):
            best = ((wide, high), at)
    return best


def made(name):
    """One jointed figure into its two files, and what foes.json says of it."""
    f = FOES[name]
    tables, box, scale, _ = laid(name, room=4)
    c, a = over(tables)
    ys, xs = np.where(a > .3)
    x0, x1, y0 = xs.min() - PAD, xs.max() + 1 + PAD, ys.max() + 1 + PAD - HIGH
    W = x1 - x0
    cut = np.s_[y0:y0 + HIGH, x0:x1]
    bled(image(c[cut], a[cut])).save(f'{ART}mon_cut_{name}@2x.webp', quality=95, method=6, exact=True)
    parts, pics = [], []
    for part, c, a in tables:
        ys, xs = np.where(a > .004)
        bx0, bx1, by0, by1 = xs.min() - 1, xs.max() + 2, ys.min() - 1, ys.max() + 2
        joint, pin, pull, strike, sway = f['joints'].get(part, ('Body', None, 0, 0, 0))
        pivot = (50, 60) if pin is None else ((x1 - (box[2] - pin[0]) * scale) / W * 100, ((pin[1] - box[1]) * scale - y0) / HIGH * 100)
        parts.append(dict(name=part, joint=joint, pivot=[round(v, 2) for v in pivot], pull=pull, strike=strike, sway=sway,
                          at=[round(v, 3) for v in ((x1 - bx1) / W * 100, (by0 - y0) / HIGH * 100, (x1 - bx0) / W * 100, (by1 - y0) / HIGH * 100)]))
        pics.append(image(c[by0:by1, bx0:bx1], a[by0:by1, bx0:bx1]))
    small = 1.0
    while (place := packed([p.size for p in pics])) is None:
        small *= .94
        pics = [p.convert('RGBa').resize((round(p.width * .94), round(p.height * .94)), Image.LANCZOS).convert('RGBA') for p in pics]
    (w, h), spots = place
    sheet = Image.new('RGBA', (w, h), 0)
    for d, p, (x, y) in zip(parts, pics, spots):
        sheet.paste(p, (x, y))
        d['uv'] = [round(v, 6) for v in (x / w, y / h, (x + p.width) / w, (y + p.height) / h)]
    bled(sheet).save(f'{ART}mon_cut_{name}_parts@2x.webp', quality=95, method=6, exact=True)
    return f'mon_cut_{name}', dict(w=round(W / 2, 1), h=HIGH / 2, stride=f['stride'], reach=f['reach'], armReach=f['armReach'], floating=False, parts=parts), (w, h, round(small, 2))


# name: the old file, how high on the road, how far from the old border's colour still counts as border, and where (shares of the picture) an eye lies
# against the border and only that colour itself may go
SMALL = {'sprout': ('mini_climb_sprout@2x', 96, 26, (0, .38, .30, .62)), 'tadpole': ('mini_climb_tadpole', 92, 60, (0, .22, .20, .54))}


def faced(name, c, a):
    """What is changed on the two painted ones before their ink: their colours, thorns on the back, and a new face over the old one with its white eyes. In px
    of the picture as it is here (they look left, and are turned back at the end)."""
    t = Table(a.shape[1], a.shape[0], 1)
    for was, now in PAINT[name]:
        c = np.where((np.abs(c - ink(was)).max(-1) < .13)[..., None], ink(now), c)
    t.c, t.a = c.astype(np.float32), a.astype(np.float32)
    skin, air = a.copy(), grown(a < .5, 15).astype(np.float32)      # a thorn's foot goes a little way over the back

    def lay(q, col, **kw):
        t.lay(q, col, shade=0, lip=0, under=0, **kw)

    def yellow(x, y, rx, ry, p, inside):
        lay(oval(x, y, rx, ry), 'ffd04f', inside=inside)
        lay(oval(x - rx * .22, y - ry * .05, p, p * 2.1), DARK, inside=inside)

    if name == 'sprout':
        G = ['7b983c', '4c7432', '2f5230']
        for x, y, r, L in ((548, 402, 18, 104), (650, 474, 36, 104), (716, 564, 48, 82)):
            lay(turned(curve([(-40, 26, 1), (-17, -L * .5), (6, -L, 1), (17, -L * .5), (40, 26, 1)], 8), r, to=(x, y)), TAN, inside=air)
        lay(blob([(120, 470), (190, 462), (300, 500), (440, 465), (475, 500), (470, 620), (370, 645), (300, 690), (190, 690), (128, 620)]), G[0], inside=skin)
        yellow(180, 552, 42, 52, 13, skin)
        yellow(368, 556, 72, 62, 17, skin)
        lay(blob([(130, 452, 1), (170, 468), (232, 540, 1), (222, 566, 1), (170, 532), (128, 512, 1)]), G[2], inside=skin)
        lay(blob([(266, 566, 1), (356, 516), (468, 474, 1), (452, 420), (340, 440), (256, 500)]), G[0])
        lay(blob([(264, 562, 1), (350, 500), (488, 448, 1), (396, 536), (282, 592, 1)]), G[2])
        lay(blob([(160, 716, 1), (188, 654), (246, 634), (306, 652), (352, 730, 1), (290, 712), (222, 708)]), DARK, inside=skin)
        for x, y, L in ((212, 644, 54), (292, 646, 54)):
            lay(turned(np.array([(-25, -4), (0, L), (25, -4)]), -6, to=(x, y)), CREAM)
    else:
        V = ['7650bd', '4b3090', '35206a']
        for x, y, r, L in ((800, 212, 28, 72), (905, 276, 38, 92), (1000, 372, 50, 88)):
            lay(turned(curve([(-46, 24, 1), (-18, -L * .5), (16, -L, 1), (20, -L * .4), (46, 24, 1)], 8), r, to=(x, y)), V[1], inside=air)
        lay(blob([(135, 420), (215, 330), (330, 420), (440, 430), (680, 360), (715, 480), (660, 620), (560, 640), (535, 740), (380, 710), (220, 700), (200, 600), (140, 540)]), V[0], inside=skin)
        for x, y, rx, ry in ((800, 420, 62, 44), (905, 560, 44, 34), (760, 640, 34, 26)):
            lay(oval(x, y, rx, ry, wob=.14, seed=x), V[1], inside=skin)
        yellow(232, 462, 72, 80, 19, skin)
        yellow(572, 498, 104, 92, 25, skin)
        lay(blob([(196, 306, 1), (262, 344), (352, 454, 1), (336, 490, 1), (250, 440), (160, 400, 1)]), V[2], inside=skin)
        lay(blob([(424, 506, 1), (550, 442), (696, 388, 1), (670, 320), (540, 350), (410, 430)]), V[0])
        lay(blob([(414, 496, 1), (540, 424), (722, 352, 1), (596, 468), (436, 538, 1)]), V[2])
        lay(blob([(218, 672, 1), (268, 604), (366, 588), (470, 622), (536, 716, 1), (430, 690), (320, 682)]), DARK)
        for x, y, L in ((290, 600, 62), (370, 592, 46), (448, 614, 66)):
            lay(turned(np.array([(-27, -4), (0, L), (27, -4)]), -8, to=(x, y)), CREAM)
    return t.c, t.a


# their old flat colours and what each becomes
PAINT = {'sprout': (('93c21f', '7b983c'),), 'tadpole': (('8f55ea', '7650bd'), ('3d0f68', '35206a'))}


def painted(name, line=LINE):
    """The two small painted ones: their broad old border is cut off, then they get the flat tones, their new face, the ink and the dark line all
    others have, `line` px of the road wide."""
    old, tall, near, spare = SMALL[name]
    q = np.asarray(Image.open(ART + old + '.webp').convert('RGBA'), np.float32)
    # The old border is one flat colour: everything like it that can be reached from outside goes, and a little of the edge under it.
    h, w = q.shape[:2]
    near = np.full((h, w), near)
    near[int(spare[1] * h):int(spare[3] * h), int(spare[0] * w):int(spare[2] * w)] = 11
    free = (q[..., 3] < 128) | ((np.abs(q[..., :3] - (246, 234, 211)).max(-1) < near) & (q[..., :3].min(-1) > 170))
    free = np.pad(free, 2, constant_values=True)
    body = ~flooded(free, frame(free.shape))[2:-2, 2:-2]
    r = q.shape[0] / 480
    body = _blur(np.pad((~grown(~body, 1.5 * r)).astype(np.float32), 8), max(2, round(2.2 * r)))[8:-8, 8:-8]
    a = np.clip((body - .5) * 2 + .5, 0, 1)
    ys, xs = np.where(a > .5)
    k = HIGH / tall
    edge = 3.6 * k + PAD
    s = (HIGH - 2 * edge) / (ys.max() + 1 - ys.min())
    cut = np.s_[max(0, ys.min() - 3):ys.max() + 4, max(0, xs.min() - 3):xs.max() + 4]
    im = bled(Image.fromarray(np.dstack([q[..., :3].astype('uint8') * (a > .02)[..., None], (a * 255 + .5).astype('uint8')])[cut], 'RGBA'))
    size = (round(im.width * s), round(im.height * s))
    rgb, al = (np.asarray(b, np.float32) / 255 for b in (im.convert('RGB').resize(size, Image.LANCZOS), im.getchannel('A').resize(size, Image.LANCZOS)))
    n = int(12 * k)          # room for the line round it
    c, a = np.pad(rgb, ((n, n), (n, n), (0, 0))), np.pad(np.clip(al, 0, 1), n)
    # Pressed into flat tones like the heroes, inked, and with its outer line in the picture: the game lays none round these.
    from climb_flat import piece
    from climb_papercut import near as far
    half = lambda v: (v[::2, ::2] + v[1::2, ::2] + v[::2, 1::2] + v[1::2, 1::2]) / 4
    c, a = c[:c.shape[0] // 2 * 2, :c.shape[1] // 2 * 2], a[:a.shape[0] // 2 * 2, :a.shape[1] // 2 * 2]
    flat_ = piece(np.dstack([half(c), half(a[..., None])]), .008, 7, 10)
    c = np.asarray(Image.fromarray((np.clip(flat_, 0, 1) * 255 + .5).astype('uint8'), 'RGB').resize((c.shape[1], c.shape[0]), Image.BICUBIC), np.float32) / 255
    c, a = faced(name, c, a)
    c, a = inkd(c, a, name)
    line = line * k
    big = np.clip(line - far(a > .5, int(line + 6)) + .5, 0, 1)
    c, a = c * a[..., None] + ink('1a1322') * (1 - a[..., None]), a + big * (1 - a)
    ys, xs = np.where(a > .3)
    y0 = ys.max() + 1 + PAD - HIGH
    c, a = c[y0:y0 + HIGH, xs.min() - PAD:xs.max() + 1 + PAD], a[y0:y0 + HIGH, xs.min() - PAD:xs.max() + 1 + PAD]
    return bled(image(c[:, ::-1], a[:, ::-1])), round(float(ys.min() - y0), 1)


def small(name):
    """One of them into its file."""
    im, top = painted(name)
    im.save(f'{ART}mini_cut_{name}@2x.webp', quality=95, method=6, exact=True)
    return name, im.size, top


# --- For the pictures on cards, shop and map ---

# as large as these have always been: their places on the cards are reckoned from it
CARD = {'bog_lurker': (2945, 993), 'bogmother': (881, 996), 'bramble_bandit': (868, 993), 'mire_toad': (1409, 997), 'mossling': (975, 994), 'sprout': (780, 995),
        'sunken_revenant': (1489, 993), 'tadpole': (1522, 994), 'thornback_boar': (1468, 995), 'thornheart': (891, 994)}


def for_cards(name, folder):
    """One of the ten whole and at rest, a dark line 13 px wide round it, its feet at the picture's foot."""
    from climb_ink import rim
    if name in SMALL:
        im = painted(name, 0)[0]
    else:
        tables, *_ = laid(name, room=4)
        im = image(*over(tables))
    im, (w, h) = im.crop(im.getchannel('A').point(lambda v: 255 * (v > 76)).getbbox()), CARD[name]
    q = min((w - 42) / im.width, (h - 42) / im.height)
    im = rim(im.convert('RGBa').resize((round(im.width * q), round(im.height * q)), Image.LANCZOS).convert('RGBA'), 13)
    page = Image.new('RGBA', (w, h))
    page.paste(im, ((w - im.width) // 2, h - im.height))
    page.save(Path(folder) / f'foe_{name}.png')
    return name


# --- To look at ---

def carded(c, a, r):
    """The dark border as the game lays it round a jointed figure (MonsterPaper.shader, passes 2 and 3), `r` px wide. `c` times its cover."""
    def moved_to(q, dx, dy):
        return np.roll(q, (round(dy), round(dx)), (0, 1))

    def pushed(q):
        return np.max([q] + [moved_to(q, math.cos(i * math.tau / 14) * r / 2, math.sin(i * math.tau / 14) * r / 2) for i in range(14)], 0)
    big = pushed(pushed(a))
    lies = np.maximum(moved_to(a, .6 * r / 4.6, 2.4 * r / 4.6), moved_to(a, -.6 * r / 4.6, 1.3 * r / 4.6))
    c = c + ink('1a1322') * ((1 - .30 * lies) * (1 - a))[..., None]
    return Image.fromarray(np.dstack([(np.clip(c, 0, 1) * 255 + .5).astype('uint8'), (np.clip(big, 0, 1) * 255 + .5).astype('uint8')]), 'RGBA')


def flat(im, r):
    """A whole picture with the game's border round it: where it begins grows by that much on every side."""
    n = round(r) + 6
    q = np.pad(np.asarray(im, np.float32) / 255, ((n, n), (n, n), (0, 0)))
    return carded(q[..., :3] * q[..., 3:], q[..., 3], r), n


def posed(name):
    """One figure put together from its sheet of parts and foes.json, with the game's own sums (PaperMonster.Draw): at rest, the two steps of its
    walk, drawn back, and at its blow."""
    f = json.load(open(BOOK, encoding='utf-8'))['mon_cut_' + name]
    sheet = Image.open(f'{ART}mon_cut_{name}_parts@2x.webp').convert('RGBa')
    wide = f['w'] / f['h']
    px = 4.8 / max(1, wide) * 2
    W, H = round((100 * wide + f['reach'] + 32) * px), round(144 * px)
    out = []
    for wave, brace, drive in ((0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, 0, 1)):
        def turning(p, a):
            return np.array([p[0] * math.cos(a) - p[1] * math.sin(a), p[0] * math.sin(a) + p[1] * math.cos(a)])
        pitch = 1.25 * wave - 4 * brace + 6 * drive
        root = np.array([50 * wide, 66])
        goes = np.array([drive * (3 + f['armReach'] * 18) - brace * 2, 0])
        c, a = np.zeros((H, W, 3), np.float32), np.zeros((H, W), np.float32)
        for p in f['parts']:
            turn = pitch + p['pull'] * brace + p['strike'] * drive + p['sway'] * wave
            turn += {'Head': -1.4 * wave, 'Tail': p['sway'] * .65 * wave, 'Plume': p['sway'] * .65 * wave}.get(p['joint'], 0)
            thin = {'Eye': .94 + .13 * brace, 'Tongue': 1 + .55 * drive}.get(p['joint'], 1)
            pin = np.array([p['pivot'][0] * wide, p['pivot'][1]])
            at = turning(pin - root, math.radians(pitch)) + root + goes
            u0, v0, u1, v1 = (v * n for v, n in zip(p['uv'], sheet.size * 2))
            piece = sheet.crop((round(u0), round(v0), round(u1), round(v1)))
            x0, y0, x1, y1 = p['at'][0] * wide, p['at'][1], p['at'][2] * wide, p['at'][3]
            kx, ky = piece.width / (x1 - x0), piece.height / (y1 - y0)
            co, si = math.cos(math.radians(turn)), math.sin(math.radians(turn))
            # From a px of the live picture back to one of the piece.
            ox, oy = -16 - at[0], -36 - at[1]
            m = (co / px / thin * kx, si / px / thin * kx, ((co * ox + si * oy) / thin + pin[0] - x0) * kx,
                 -si / px * ky, co / px * ky, (-si * ox + co * oy + pin[1] - y0) * ky)
            q = np.asarray(piece.transform((W, H), Image.AFFINE, m, Image.BICUBIC), np.float32) / 255
            c = q[..., :3] + c * (1 - q[..., 3:])
            a = q[..., 3] + a * (1 - q[..., 3])
        out.append(carded(c, a, LINE * 100 * px / FOES[name]['tall']))
    return out


def look(folder):
    """foes_new.jpg: the old over the new, large; foes_small.jpg: both as large as in a fight on a 1080 screen; foes_joints.jpg: the parts in five poses."""
    dark, road = (30, 62, 84), (217, 138, 76)
    names = list(FOES) + list(SMALL)
    tall = {**{n: f['tall'] for n, f in FOES.items()}, **{n: v[1] for n, v in SMALL.items()}}

    def pair(n):
        was = Image.open(f"{ART}{FOES[n]['old'] if n in FOES else SMALL[n][0]}.webp").convert('RGBA')
        now = Image.open(f"{ART}{'mon' if n in FOES else 'mini'}_cut_{n}@2x.webp").convert('RGBA')
        return was, now

    def shown(im, n, high):
        """At this height, with the game's border if it is one of those that get it: the picture and how far it stands out below the foot line."""
        im = im.convert('RGBa').resize((round(im.width * high * 2 / im.height), high * 2), Image.LANCZOS).convert('RGBA')
        im, out = flat(im, LINE * high * 2 / tall[n]) if n in FOES else (im, 0)
        return im.convert('RGBa').resize((im.width // 2, im.height // 2), Image.LANCZOS).convert('RGBA'), out // 2
    # Large, in two rows of pairs.
    page = Image.new('RGB', (2560, 2 * 2 * 400 + 180), dark)
    y = 30
    for row, high in ((names[:5], 420), (names[5:], 310)):
        for k in (0, 1):
            pics = [shown(pair(n)[k], n, high) for n in row]
            x = 30
            step = (page.width - 60 - sum(p.width for p, _ in pics)) / (len(pics) - 1)
            for p, out in pics:
                page.paste(p, (round(x), y + high + 12 + out - p.height), p)
                x += p.width + step
            y += high + 34
        y += 20
    page.crop((0, 0, page.width, y)).save(Path(folder) / 'foes_new.jpg', quality=92)
    # As in a fight.
    heads = [Image.open(ART + f).convert('RGBA').crop(b) for f, b in (('hero_fire@2x.webp', (0, 0, 560, 620)), ('hero_ram@2x.webp', (0, 0, 600, 520)), ('hero_ranger@2x.webp', (480, 0, 1060, 560)))]
    heads = [h.resize((round(h.width * 112 / h.height), 112), Image.LANCZOS) for h in heads]
    page = Image.new('RGB', (3060, 4 * 480), dark)
    page.paste(Image.new('RGB', (page.width, 960), road), (0, 960))
    for r in range(4):
        x = 20
        for h in heads:
            page.paste(h, (x, 480 * r + 460 - h.height), h)
            x += h.width + 12
        for n in names:
            p, out = shown(pair(n)[r % 2], n, round(tall[n] * .96))
            page.paste(p, (x, 480 * r + 460 + out - p.height), p)
            x += p.width + 14
    page.save(Path(folder) / 'foes_small.jpg', quality=94)
    with ProcessPoolExecutor(6) as pool:
        rows = dict(zip(FOES, pool.map(posed, FOES)))
    strips = []
    for n, r in rows.items():
        # What touches the edge of the game's live picture would be cut off there.
        q = [np.asarray(p)[..., 3] > 8 for p in r]
        cut = [f'{pose} {side}' for pose, m in zip(('rest', 'step', 'step back', 'drawn back', 'blow'), q)
               for side, v in (('top', m[0]), ('foot', m[-1]), ('left', m[:, 0]), ('right', m[:, -1])) if v.any()]
        print(n, 'cut off at', cut) if cut else None
        r = [p.crop(p.getbbox()) for p in r]
        high = max(p.height for p in r)
        z = min(1, 2560 / (sum(p.width for p in r) + 26 * len(r)), 560 / high)
        page = Image.new('RGB', (2560, round((high + 26) * z)), dark)
        x = 0
        for j, p in enumerate(r):
            w = round((p.width + 26) * z)
            page.paste(Image.new('RGB', (w, page.height), road if (len(strips) + j) % 2 else dark), (x, 0))
            p = p.convert('RGBa').resize((round(p.width * z), round(p.height * z)), Image.LANCZOS).convert('RGBA')
            page.paste(p, (x + round(13 * z), page.height - round(13 * z) - p.height), p)
            x += w
        strips.append(page)
    page = Image.new('RGB', (2560, sum(p.height for p in strips)), dark)
    y = 0
    for p in strips:
        page.paste(p, (0, y))
        y += p.height
    page.save(Path(folder) / 'foes_joints.jpg', quality=92)


if __name__ == '__main__':
    word = sys.argv[1] if len(sys.argv) > 1 else ''
    named = [n for n in FOES if word and word in n]
    if named:
        one(named[0], sys.argv[2])
    elif word == 'look':
        look(sys.argv[2])
    elif word == 'cards':
        with ProcessPoolExecutor(6) as pool:
            print(*pool.map(for_cards, CARD, [sys.argv[2]] * len(CARD)))
    else:
        t0 = time.time()
        with ProcessPoolExecutor(6) as pool:
            jobs = [pool.submit(made, n) for n in sorted(FOES, key=lambda n: FOES[n]['tall'])] + [pool.submit(small, n) for n in SMALL]
            got = [j.result() for j in jobs]
        book = {}
        for name, d, sheet in got[:len(FOES)]:
            book[name] = d
            print(name, 'w/h', round(d['w'] / d['h'], 3), 'sheet', sheet)
        for q in got[len(FOES):]:
            print(*q)
        book = {'mon_cut_' + n: book['mon_cut_' + n] for n in FOES}
        with open(BOOK, 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(book, indent=1))
        print(round(time.time() - t0, 1), 's')
