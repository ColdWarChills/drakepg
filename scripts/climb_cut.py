#!/usr/bin/env python3
"""The paper everything round the heroes is cut from (2026-12-24, night, his "art direction needs a little help looks a bit AI ish"): no
painted picture, but shapes laid down by hand in this script. One rule for all of them: a piece is one sheet of one flat colour, with a hard
edge; depth comes only from sheets lying on sheets; the lamp hangs at the upper right, so every sheet has a thin light edge there and throws the
same short shadow to the lower left. Few colours (INKS), no grain, no glow, nothing smaller than a knife could cut.
"""
import math
import numpy as np
from PIL import Image, ImageDraw

SS = 4              # a shape is cut this much finer than it is laid down


def ink(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255


def mix(a, b, t):
    return ink(a) * (1 - t) + ink(b) * t if isinstance(a, str) else a * (1 - t) + b * t


# --- Shapes: lists of points, design px ---

def curve(pts, n=10, closed=True):
    """A smooth line through these points (Catmull-Rom). A point given as (x, y, 1) is a corner."""
    P = [np.array(p[:2], float) for p in pts]
    corner = [len(p) > 2 and p[2] for p in pts]
    N = len(P)
    out = []
    for i in range(N if closed else N - 1):
        p1, p2 = P[i], P[(i + 1) % N]
        p0 = P[(i - 1) % N] if closed or i > 0 else p1
        p3 = P[(i + 2) % N] if closed or i + 2 < N else p2
        m1 = (p2 - p0) * .5 if not corner[i] else (p2 - p1) * .8
        m2 = (p3 - p1) * .5 if not corner[(i + 1) % N] else (p2 - p1) * .8
        for k in range(n):
            t = k / n
            out.append((2 * t ** 3 - 3 * t ** 2 + 1) * p1 + (t ** 3 - 2 * t ** 2 + t) * m1 + (-2 * t ** 3 + 3 * t ** 2) * p2 + (t ** 3 - t ** 2) * m2)
    if not closed:
        out.append(P[-1])
    return np.array(out)


def strip(pts, widths, n=14, tip=False):
    """A strip of card along a smooth line, so wide at each of its points."""
    c = curve(pts, n, closed=False)
    w = np.interp(np.linspace(0, len(widths) - 1, len(c)), np.arange(len(widths)), widths)
    # The width goes over smoothly too.
    k = np.ones(9) / 9
    w = np.convolve(np.pad(w, 4, mode='edge'), k, 'valid')
    d = np.gradient(c, axis=0)
    d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    s = np.stack([-d[:, 1], d[:, 0]], 1)
    return np.concatenate([c + s * w[:, None] * .5, (c - s * w[:, None] * .5)[::-1]])


def turned(p, deg, at=(0, 0), size=1.0, to=None, flip=False):
    a = math.radians(deg)
    q = (np.asarray(p, float) - at) * (np.array([-1, 1]) if flip else 1) * size
    q = np.stack([q[:, 0] * math.cos(a) - q[:, 1] * math.sin(a), q[:, 0] * math.sin(a) + q[:, 1] * math.cos(a)], 1)
    return q + (at if to is None else to)


def oval(x, y, rx, ry, n=72, wob=0, seed=0):
    t = np.linspace(0, 2 * math.pi, n, endpoint=False)
    r = 1.0
    if wob:
        rnd = np.random.default_rng(seed)
        r = 1 + wob * sum(np.cos(t * k + rnd.uniform(0, 6.3)) / k for k in (2, 3, 5))
    return np.stack([x + rx * r * np.cos(t), y + ry * r * np.sin(t)], 1)


def box(x, y, w, h):
    return np.array([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], float)


# --- The table it is laid on ---

def _blur(a, r):
    for _ in range(2):
        for ax in (0, 1):
            n = 2 * r + 1
            p = np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(2)], mode='constant').cumsum(ax)
            a = (np.take(p, range(n, p.shape[ax]), ax) - np.take(p, range(0, p.shape[ax] - n), ax)) / n
    return a


class Table:
    """`k` px a design px. `ground`: a colour, or nothing (then it is a cut-out)."""
    def __init__(self, w, h, k=2, ground=None):
        self.k, self.W, self.H = k, round(w * k), round(h * k)
        self.c = np.zeros((self.H, self.W, 3), np.float32)
        self.a = np.zeros((self.H, self.W), np.float32)
        self.solid = ground is not None
        if ground is not None:
            self.c[:] = ink(ground) if isinstance(ground, str) else ground
            self.a[:] = 1

    def mask(self, shape, pad=12):
        """The shape cut out: its cover, and where on the table that piece begins. A big one is cut at half the fineness."""
        polys = shape if isinstance(shape, list) else [shape]
        q = [np.asarray(p, float) * self.k for p in polys]
        lo = np.floor(np.min([p.min(0) for p in q], 0)).astype(int) - pad
        hi = np.ceil(np.max([p.max(0) for p in q], 0)).astype(int) + pad
        lo, hi = np.maximum(lo, 0), np.minimum(hi, (self.W, self.H))
        if (hi <= lo).any():
            return None, 0, 0
        ss = SS if np.prod(hi - lo) < 9e5 else SS // 2
        im = Image.new('L', tuple((hi - lo) * ss), 0)
        d = ImageDraw.Draw(im)
        for p in q:
            d.polygon([tuple(v) for v in (p - lo) * ss], fill=255)
        return np.asarray(im.reduce(ss), np.float32) / 255, lo[0], lo[1]

    def lay(self, shape, colour, shade=.42, drop=2.6, soft=1.2, lip=.16, under=.14, cut=None, inside=None, ready=None):
        """One sheet on what lies there already. `shade`: how dark its shadow is, `drop`: how high it lies over what is under it, `lip`: its light
        edge towards the lamp, `under`: its dark one away from it. `cut`: shapes cut out of it (windows). `ready`: its mask, when another table has cut it already. `inside`: a mask of the whole table it is kept to."""
        col = ink(colour) if isinstance(colour, str) else np.asarray(colour, np.float32)
        m, x, y = ready if ready is not None else self.mask(shape, pad=int(4 + drop * self.k * 2))
        if m is None:
            return None
        if cut:
            for c in cut:
                h, cx, cy = self.mask(c, pad=1)
                if h is None:
                    continue
                full = np.zeros((self.H, self.W), np.float32)
                full[cy:cy + h.shape[0], cx:cx + h.shape[1]] = h
                m = m * (1 - full[y:y + m.shape[0], x:x + m.shape[1]])
        if inside is not None:
            m = m * inside[y:y + m.shape[0], x:x + m.shape[1]]
        s = np.s_[y:y + m.shape[0], x:x + m.shape[1]]
        if shade > 0:
            d = max(1, round(drop * self.k * .72))
            sh = np.zeros_like(m)
            sh[d:, :-d] = m[:-d, d:]
            sh = _blur(sh, max(1, round(soft * self.k * .6))) * (1 - m)
            # Violet, never grey, and only on what is there.
            t = (sh * shade * self.a[s])[..., None]
            self.c[s] = self.c[s] * (1 - t) + self.c[s] * ink('2a1a4a') * t
        e = max(1, round(.62 * self.k))
        up = np.zeros_like(m)
        up[e:, :-e] = m[:-e, e:]
        dn = np.zeros_like(m)
        dn[:-e, e:] = m[e:, :-e]
        light, dark = np.clip(m - up, 0, 1)[..., None] * lip, np.clip(m - dn, 0, 1)[..., None] * under
        face = col * (1 - dark) * 1.0 + 0
        face = face * (1 - light) + (col * .35 + .65) * light * 1.0
        m3 = m[..., None]
        a = self.a[s][..., None]
        if self.solid:
            self.c[s] = face * m3 + self.c[s] * (1 - m3)
            return m, x, y
        out = m3 + a * (1 - m3)
        self.c[s] = np.where(out > 1e-4, (face * m3 + self.c[s] * a * (1 - m3)) / np.maximum(out, 1e-4), 0)
        self.a[s] = out[..., 0]
        return m, x, y

    def picture(self):
        rgb = (np.clip(self.c, 0, 1) * 255 + .5).astype('uint8')
        return Image.fromarray(np.dstack([rgb, (np.clip(self.a, 0, 1) * 255 + .5).astype('uint8')]), 'RGBA')


def leaf(long=42, wide=18, bend=.16):
    """A leaf of paper, folded once along its middle: its whole shape and the half that lies in the light. It grows from (0, 0) upward."""
    t = np.linspace(0, 1, 15)
    mid = np.stack([bend * long * np.sin(t * math.pi * .5) * t, -long * t], 1)
    half = wide * .5 * np.sin(math.pi * t ** .82) ** .86
    l, r = mid - np.stack([half, 0 * half], 1), mid + np.stack([half, 0 * half], 1)
    return np.concatenate([l, r[::-1]]), np.concatenate([mid, r[::-1]])


def flower(x, y, r, petals=5, turn=0, fat=.62):
    t = np.linspace(0, 2 * math.pi, petals * 14, endpoint=False)
    u = np.abs(np.sin((t - math.radians(turn)) * petals / 2))
    q = r * (fat + (1 - fat) * u ** .55)
    return np.stack([x + q * np.cos(t), y + q * np.sin(t)], 1)


# --- What grows ---

def bough(pts, widths, twigs=()):
    """A ribbon and the twigs that grow out of it, one sheet. A twig: how far along, to which side (-1 left of its way, 1 right), how long, how
    thick, how much it turns up."""
    out = [strip(pts, widths)]
    c = curve(pts, 16, closed=False)
    for t, side, long, thick, up in twigs:
        i = int(t * (len(c) - 2))
        p, d = c[i], c[i + 1] - c[max(i - 1, 0)]
        d = d / np.linalg.norm(d)
        a = math.atan2(d[1], d[0]) + side * math.radians(38)
        q = [p - d * thick * .6]
        x, y = p
        for _ in range(3):
            x, y = x + math.cos(a) * long / 3, y + math.sin(a) * long / 3
            q.append(np.array([x, y]))
            a += ((-math.pi / 2 - a + math.pi) % (2 * math.pi) - math.pi) * up
        out.append(strip([tuple(v) for v in q], [thick, thick * .82, thick * .5, 2]))
    return out


def leafy(rx, ry, x, y, n, big, wide, rnd, jit=6, core=.80):
    """A round of leaves cut in one piece."""
    ps = [oval(x, y, rx * core, ry * core)]
    for i in range(n):
        a = (i + .5) / n * 360 - 270 + rnd.uniform(-jit, jit)
        r = math.radians(a)
        whole, _ = leaf(big * rnd.uniform(.90, 1.14) * 1.3, wide * 1.25, rnd.uniform(-.12, .12))
        ps.append(turned(whole, a + 90, to=(x + math.cos(r) * rx * .60, y + math.sin(r) * ry * .60)))
    return ps


def wider(poly, d):
    """The outline so many px farther out, its corners round."""
    p, out = np.array(poly, float), []
    for i in range(len(p)):
        a, b, c = p[i - 1], p[i], p[(i + 1) % len(p)]
        e1, e2 = (b - a) / max(1e-6, np.linalg.norm(b - a)), (c - b) / max(1e-6, np.linalg.norm(c - b))
        a1, a2 = math.atan2(-e1[0], e1[1]), math.atan2(-e2[0], e2[1])
        da = (a2 - a1 + math.pi) % (2 * math.pi) - math.pi
        out += [b + d * np.array([math.cos(a1 + da * j / 5), math.sin(a1 + da * j / 5)]) for j in range(6)]
    return np.array(out)


def hexed(c):
    return '%02x%02x%02x' % tuple(int(v * 255 + .5) for v in np.clip(c, 0, 1))
