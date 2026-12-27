#!/usr/bin/env python3
"""The small illustrations for the road's cards and pages (2026-12-25): forty talents, eighteen deeds of a weapon or a hero, three crowds
(who is coming, before one decides who goes; 2026-12-27), eleven heads of monsters, the shop's table and the map. Drawn here as SVG round our own inked
pictures (scripts/climb_cards_ink), shot by Edge; the crowds are drawn by climb_foes.py itself, everybody in a pose of his own.

  python scripts/climb_cards.py                     all of them, six at a time
  python scripts/climb_cards.py ui_talent_ram_1 ... only these (the start of a name is enough)
  python scripts/climb_cards.py ui_deed_crowd       the three crowds, also after climb_foes.py has drawn the Boar, the coat or the giant of leaves again
  python scripts/climb_cards.py take                fetch the monsters and the blocks again from src/assets/art, after climb_foes.py and climb_paperblocks.py
  python scripts/climb_cards.py take <folder>       or whatever lies in a folder of hero_*.png, foe_*.png, block_*.png
  python scripts/climb_cards.py take hyena          the hyena, his poster, his box and the reared Boar, after climb_hyena.py and its sheets
  python scripts/climb_cards.py take hare           the hare, his stamp, his seal, his bell, the paper planes and his block, after climb_hare.py and climb_hare_things.py
  python scripts/climb_cards.py take mosquito       the mosquito in five poses (climb_mosquito.py), Stone and Fire with empty hands, the big mossy one drunk dry
  python scripts/climb_cards.py take llama          the llama (climb_llama.py), his hats and his ball of wool (climb_llama_things.py), the Boar with his forelegs held out
  (to try something: CARDS_INK = another folder of inked pictures, CARDS_OUT = where the pictures go)

A picture is a flat field in the hero's calm colour, one pool of light with a hard edge behind who matters, a floor with a little of its place, big
figures and one thing that happens. No rays and one cream for every arrow and sign (his "still very mobiley, maybe slightly too childish",
2026-12-25): only the heroes and what they do are strong in colour. Light: upper right."""
import base64
import io
import math
import os
import random
import re
import subprocess
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from unittest.mock import patch

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import climb_foes as F  # noqa: E402
from climb_ink import near, rim  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / 'src' / 'assets' / 'art'
FROM = Path(os.environ.get('CARDS_INK') or Path(__file__).resolve().parent / 'climb_cards_ink')
OUT = Path(os.environ.get('CARDS_OUT') or ART)
TMP = Path(tempfile.gettempdir()) / ('climb_cards' + ('' if FROM.name == 'climb_cards_ink' else '_' + FROM.name))
EDGE = next((p for p in (r'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', r'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
                         r'C:/Program Files/Google/Chrome/Application/chrome.exe') if os.path.exists(p)), None)
INK = '#1a1322'
CREAM = '#ead8ae'       # every arrow, sign and line of speed
Z = 4       # drawn at four times, kept at two
# a hero's ground: the pool of light, the field, the floor
GROUND = {'stone': ('#6f6b80', '#45414f', '#2c2936'), 'ram': ('#9c7142', '#5d3d28', '#38241d'), 'frost': ('#4f8fb8', '#28557a', '#1a3550'),
          'fire': ('#9c3a2a', '#5a2026', '#35151d'), 'thorn': ('#4f7a42', '#28493a', '#183028'), 'ranger': ('#3f6fb0', '#233f70', '#16284a'),
          'hyena': ('#8a4474', '#4e2648', '#2f1730'), 'hare': ('#3f9c8b', '#1d5a55', '#0f3436'),
          'mosquito': ('#8672b4', '#443668', '#261e40'), 'llama': ('#5a66b4', '#2c3272', '#1a1d46')}
# a crowd's ground is no hero's colour but the place it comes out of: the wood late in the day, the last sun behind it, and the fen: its water, the
# deck's boards in the light and out of it
PLACE = {'wood': ('#98593a', '#2f3a2e', '#2e251f')}
WET, BOARDS = ('#1d4d53', '#153a42', '#2b666a'), ('#a5805f', '#5f4a3e')
SIGN = (CREAM, '#b39a6c', '#f8ecca')      # the same cream as a solid thing
HOT = ('#cc5228', '#e9a63c', '#f8e6a8')   # a bang, from outside in
HIT = ('#d99a3c', '#f6e9c6')              # and a blow
WOOD, WOODD, WOODL = '#9a6238', '#6b3f27', '#c68a52'
STEEL, STEELD, STEELL = '#a9adc0', '#6d6f88', '#e2e6f0'


# ---------------------------------------------------------------- the pen
class Pen:
    """SVG pieces in the order they are drawn."""
    sun = 1     # -1 as long as something is drawn that is then turned about: so its light stays at the upper right

    def __init__(self, w, h, seed=1):
        self.w, self.h, self.o, self.n, self.r = w, h, [], 0, random.Random(seed)

    def raw(self, s): self.o.append(s)

    def path(self, d, fill='none', sw=0.0, line=INK, op=1, tr='', cap='round'):
        self.raw(f'<path d="{d}" fill="{fill}"' + (f' stroke="{line}" stroke-width="{sw:.2f}" stroke-linecap="{cap}"' if sw else '')
                 + (f' opacity="{op}"' if op != 1 else '') + (f' transform="{tr}"' if tr else '') + '/>')

    def oval(self, x, y, rx, ry, fill, sw=0.0, line=INK, op=1, tr=''):
        self.raw(f'<ellipse cx="{x:.2f}" cy="{y:.2f}" rx="{rx:.2f}" ry="{ry:.2f}" fill="{fill}"' + (f' stroke="{line}" stroke-width="{sw}"' if sw else '')
                 + (f' opacity="{op}"' if op != 1 else '') + (f' transform="{tr}"' if tr else '') + '/>')

    def key(self):
        self.n += 1
        return f'k{self.n}'

    def clip(self, d, tr=''):
        k = self.key()
        self.raw(f'<clipPath id="{k}"><path d="{d}"' + (f' transform="{tr}"' if tr else '') + '/></clipPath>')
        return k

    def solid(self, d, mid, dark, light=None, sw=2.8, s=3.0, t=1.8, tr='', line=INK):
        """One shape as a solid thing: its lower left in the shade, a lit edge at the upper right, ink round it."""
        if tr: self.raw(f'<g transform="{tr}">')
        a = self.clip(d)
        self.path(d, dark)
        self.raw(f'<g clip-path="url(#{a})">')
        up = f'translate({s * self.sun} {-s})'
        self.path(d, light or mid, tr=up)
        if light:
            b = self.clip(d, up)
            self.raw(f'<g clip-path="url(#{b})">')
            self.path(d, mid, tr=f'translate({-t * self.sun} {t})')
            self.raw('</g>')
        self.raw('</g>')
        if sw: self.path(d, 'none', sw, line)
        if tr: self.raw('</g>')

    def svg(self):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}" '
                f'stroke-linejoin="round" stroke-linecap="round">' + '\n'.join(self.o) + '</svg>')


def poly(pts, close=True): return 'M' + 'L'.join(f'{x:.2f} {y:.2f}' for x, y in pts) + ('Z' if close else '')


def mix(a, b, t):
    """From colour a towards colour b."""
    return '#' + ''.join(f'{round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t):02x}' for i in (1, 3, 5))


def turn(x, y, a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
    return x * c - y * s, x * s + y * c


def curve(pts, k=14):
    """A soft line through the points."""
    p = [pts[0], *pts, pts[-1]]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for j in range(k):
            t = j / k
            out.append(tuple(.5 * (2 * b[q] + (c[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * c[q] - d[q]) * t * t
                                   + (3 * b[q] - a[q] - 3 * c[q] + d[q]) * t ** 3) for q in (0, 1)))
    return out + [pts[-1]]


def band(line, wide):
    """The line as a shape: wide(t) its half width from 0 to 1."""
    n = len(line)
    up, lo = [], []
    for i, (x, y) in enumerate(line):
        a, b = line[max(0, i - 1)], line[min(n - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]
        q = math.hypot(dx, dy) or 1
        w = wide(i / (n - 1))
        up.append((x + dy / q * w, y - dx / q * w))
        lo.append((x - dy / q * w, y + dx / q * w))
    return up + lo[::-1]


# ---------------------------------------------------------------- the ground
def ground(p, k, cx=.5, cy=.55, floor=None, rx=.36, ry=.56, far=.34):
    """A flat field, one pool of light behind who stands at cx, cy, and the floor. Far behind stands a little of the hero's place, without a line (`far`: how dark in the light)."""
    a, b, f = {**GROUND, **PLACE}[k]
    w, h = p.w, p.h
    r = random.Random(f'{k}{cx}{cy}{w}')
    if floor is None: floor = h * .76
    p.raw(f'<rect width="{w}" height="{h}" fill="{b}"/>')
    x, y = w * cx, h * cy
    # the pool's edge is cut by hand, not turned
    rim_ = [(x + w * rx * q * math.cos(g), y + h * ry * q * math.sin(g)) for g, q in ((2 * math.pi * i / 11, r.uniform(.955, 1.045)) for i in range(11))]
    k0 = p.clip(poly(curve(rim_[-2:] + rim_ + rim_[:2], 8)[16:104]))
    p.raw(f'<g clip-path="url(#{k0})"><rect width="{w}" height="{h}" fill="{a}"/></g>')
    # what stands far behind, a tone under the field, and in the light a tone under the light
    n = len(p.o)
    BEHIND[k](p, r, floor + 4, 'FAR')
    shapes = ''.join(p.o[n:])
    del p.o[n:]
    p.raw(shapes.replace('FAR', mix(b, f, .5)))
    p.raw(f'<g clip-path="url(#{k0})">' + shapes.replace('FAR', mix(a, b, far)) + '</g>')
    d = f'M-5 {floor + 5}Q{w * .5} {floor - 7} {w + 5} {floor + 3}V{h + 5}H-5Z'
    p.path(d, f)
    k1 = p.clip(d)
    p.raw(f'<g clip-path="url(#{k1})">')
    p.oval(x, floor + (h - floor) * .42, w * rx * .92, (h - floor) * .5, mix(f, a, .2))
    p.raw('</g>')
    p.path(d, 'none', 2.2)
    LYING[k](p, r, floor, mix(f, a, .42), mix(f, INK, .55))


# what stands behind, by hero: p, chance, the foot's y, colour
def behind_stone(p, r, y, c):
    """Old standing stones."""
    X = -r.uniform(0, 26)
    while X < p.w:
        b, t = r.uniform(24, 40), r.uniform(38, 92) * p.h / 196
        p.path(poly([(X, y), (X + 3, y - t * .8), (X + b * .3, y - t), (X + b * .8, y - t * r.uniform(.86, .98)), (X + b, y - t * .55), (X + b + 3, y)]), c)
        X += b + r.uniform(12, 52)


def behind_ram(p, r, y, c):
    """A dry hill with a broken fence on it."""
    q = r.uniform(.2, .8) * p.w
    p.path(f'M-10 {y}V{y - 16}Q{q * .6:.0f} {y - 44} {q + 30:.0f} {y - 34}T{p.w + 10} {y - 14}V{y}Z', c)
    X = r.uniform(-10, 18)
    while X < p.w:
        t, a = r.uniform(44, 62) * p.h / 196, r.uniform(-7, 7)
        if r.random() < .8:
            p.raw(f'<path d="M{X:.1f} {y}L{X + a:.1f} {y - t:.1f}l3.500 -5l3.500 5L{X + 8:.1f} {y}Z" fill="{c}"/>')
            if r.random() < .75: p.path(f'M{X + 2:.1f} {y - t * .72:.1f}L{X + 34:.1f} {y - t * .72 + r.uniform(-6, 6):.1f}', 'none', 5, c, cap='butt')
        X += 32


def behind_frost(p, r, y, c):
    """Pillars of ice."""
    X = -r.uniform(0, 20)
    while X < p.w:
        b, t, e = r.uniform(18, 34), r.uniform(44, 118) * p.h / 196, r.uniform(-8, 8)
        p.path(poly([(X, y), (X + b * .16 + e * .5, y - t * .62), (X + b * .52 + e, y - t), (X + b * .86 + e * .5, y - t * .7), (X + b, y)]), c)
        X += b * r.uniform(.8, 1.9)


def behind_fire(p, r, y, c):
    """Burnt trunks."""
    X = r.uniform(-12, 20)
    while X < p.w:
        t, a, b = r.uniform(70, 128) * p.h / 196, r.uniform(-16, 16), r.uniform(6, 10)
        p.path(f'M{X - b * 1.5:.1f} {y}Q{X - b * .4:.1f} {y - t * .4:.1f} {X + a - 1:.1f} {y - t:.1f}L{X + a + 4:.1f} {y - t * .93:.1f}Q{X + b * .9:.1f} {y - t * .4:.1f} {X + b * 1.7:.1f} {y}Z', c)
        for q in (.45, .66):
            v = r.choice((-1, 1))
            p.path(f'M{X + a * q:.1f} {y - t * q:.1f}q{v * 9} -4 {v * r.uniform(13, 22):.1f} {-r.uniform(14, 24):.1f}', 'none', 3.6, c)
        X += r.uniform(44, 82)


def behind_thorn(p, r, y, c):
    """Ferns, and a root that arches over."""
    X = r.uniform(-10, 30)
    b = r.uniform(80, 130)
    p.path(f'M{X:.0f} {y}C{X + 6:.0f} {y - 96} {X + b:.0f} {y - 104} {X + b + 12:.0f} {y}', 'none', 11, c)
    X = r.uniform(0, 24)
    while X < p.w + 10:
        t = r.uniform(34, 62) * p.h / 196
        for g in (-62, -34, -8, 20, 46):
            u, v = turn(0, -t * r.uniform(.8, 1.1), g + r.uniform(-6, 6))
            p.path(f'M{X - 2:.1f} {y}Q{X + u * .2 - 5:.1f} {y + v * .8:.1f} {X + u:.1f} {y + v * .92:.1f}Q{X + u * .45 + 5:.1f} {y + v * .5:.1f} {X + 3:.1f} {y}Z', c)
        X += r.uniform(38, 74)


def behind_ranger(p, r, y, c):
    """Tall trunks: he shoots from the wood."""
    X = r.uniform(-14, 14)
    while X < p.w:
        b, a = r.uniform(9, 19), r.uniform(-9, 9)
        p.path(f'M{X - b * .5:.1f} {y}Q{X + b * .2:.1f} {y - 26} {X + a:.1f} -6H{X + a + b:.1f}Q{X + b * .9:.1f} {y - 26} {X + b * 1.6:.1f} {y}Z', c)
        q, v = r.uniform(.45, .75), r.choice((-1, 1))
        p.path(f'M{X + b * .5 + a * .5:.1f} {y * q:.1f}q{v * 14} -6 {v * 22} -26', 'none', 4, c)
        X += r.uniform(36, 72)


def behind_hyena(p, r, y, c):
    """An old hoarding, his papers in rags on it."""
    q, X = p.h / 196, -r.uniform(4, 30)
    while X < p.w:
        b, t, a = r.uniform(62, 92), r.uniform(70, 98) * q, r.uniform(-5, 5)
        for u in (.16, .8): p.path(f'M{X + b * u:.1f} {y}V{y - t * .5:.1f}h7V{y}Z', c)
        p.path(poly([(X, y - t + a), (X + b * .5, y - t - 2), (X + b, y - t - a), (X + b + 1, y - t * .36), (X + b * .72, y - t * .33), (X + b * .62, y - t * .4), (X - 1, y - t * .34)]), c)
        for u in (.2, .62):     # a corner of a sheet that stands off over the edge
            p.path(poly([(X + b * u, y - t + 4), (X + b * u + 5, y - t - r.uniform(7, 13)), (X + b * u + r.uniform(14, 20), y - t + 3)]), c)
        X += b + r.uniform(16, 46)


def behind_hare(p, r, y, c):
    """Old papers in leaning piles, as high as the picture: somebody has to put a seal on all of them."""
    X = -r.uniform(6, 40)
    while X < p.w:
        b, n, a, Y = r.uniform(38, 60), r.randint(7, 15), r.uniform(-1.6, 1.6), y
        for i in range(n):
            t, o, l = r.uniform(5, 9.5), a * i + r.uniform(-3.5, 3.5), r.uniform(-1.2, 1.2)
            p.path(poly([(X + o, Y + 1), (X + o + 1, Y - t + l), (X + o + b, Y - t - l), (X + o + b - 1, Y + 1)]), c)
            Y -= t + 1.1
        X += b + r.uniform(10, 40)


def behind_mosquito(p, r, y, c):
    """Bottles and glasses as high as houses: what he dreams of."""
    X, i = -r.uniform(0, 26), r.randint(0, 3)
    while X < p.w:
        q = p.h / 196 * r.uniform(.86, 1.12)
        if i % 4 == 0:      # a bottle
            b, t = 34 * q, 118 * q
            p.path(f'M{X} {y}V{y - t * .52:.1f}C{X} {y - t * .68:.1f} {X + b * .33:.1f} {y - t * .66:.1f} {X + b * .33:.1f} {y - t * .78:.1f}V{y - t * .94:.1f}h{-b * .05:.1f}v{-t * .06:.1f}h{b * .44:.1f}v{t * .06:.1f}h{-b * .05:.1f}V{y - t * .78:.1f}'
                   f'C{X + b * .67:.1f} {y - t * .66:.1f} {X + b} {y - t * .68:.1f} {X + b} {y - t * .52:.1f}V{y}Z', c)
        elif i % 4 == 1:    # a glass on a stem
            b, t = 44 * q, 84 * q
            p.path(f'M{X + b * .05:.1f} {y - t}H{X + b * .95:.1f}C{X + b * 1.02:.1f} {y - t * .62:.1f} {X + b * .78:.1f} {y - t * .46:.1f} {X + b * .56:.1f} {y - t * .42:.1f}L{X + b * .55:.1f} {y - 5:.1f}L{X + b * .84:.1f} {y}H{X + b * .16:.1f}L{X + b * .45:.1f} {y - 5:.1f}'
                   f'L{X + b * .44:.1f} {y - t * .42:.1f}C{X + b * .22:.1f} {y - t * .46:.1f} {X - b * .02:.1f} {y - t * .62:.1f} {X + b * .05:.1f} {y - t}Z', c)
        elif i % 4 == 2:    # a round one with a long neck
            b, t = 58 * q, 100 * q
            p.path(f'M{X + b * .22:.1f} {y}C{X - b * .10:.1f} {y - t * .16:.1f} {X - b * .02:.1f} {y - t * .50:.1f} {X + b * .36:.1f} {y - t * .56:.1f}L{X + b * .39:.1f} {y - t * .92:.1f}L{X + b * .30:.1f} {y - t}H{X + b * .70:.1f}L{X + b * .61:.1f} {y - t * .92:.1f}'
                   f'L{X + b * .64:.1f} {y - t * .56:.1f}C{X + b * 1.02:.1f} {y - t * .50:.1f} {X + b * 1.10:.1f} {y - t * .16:.1f} {X + b * .78:.1f} {y}Z', c)
        else:               # a cup, and a straw in it
            b, t = 40 * q, 54 * q
            p.path(f'M{X} {y - t}H{X + b}L{X + b * .88:.1f} {y}H{X + b * .12:.1f}Z', c)
            p.path(f'M{X + b * .42:.1f} {y - t}L{X + b * .72:.1f} {y - t * 1.62:.1f}l{b * .36:.1f} {-t * .10:.1f}', 'none', 5, c, cap='butt')
        X += b + r.uniform(9, 30)
        i += r.randint(1, 2)


def behind_llama(p, r, y, c):
    """Balls of wool as high as houses, needles in them."""
    X, q = -r.uniform(4, 40), p.h / 196
    while X < p.w + 20:
        R, a = r.uniform(25, 44) * q, r.uniform(-34, 34)
        x0, y0 = X + R, y - R * .94
        for g in ((-24, 27) if r.random() < .6 else (r.choice((-30, 30)),)):
            u, v = turn(0, -R * 1.78, g + r.uniform(-7, 7))
            p.path(f'M{x0:.1f} {y0:.1f}L{x0 + u:.1f} {y0 + v:.1f}', 'none', 4.4 * q, c)
            p.oval(x0 + u, y0 + v, 4.6 * q, 4.6 * q, c)
        k = p.clip(f'M{x0 - R:.1f} {y0:.1f}a{R:.1f} {R:.1f} 0 1 0 {2 * R:.1f} 0a{R:.1f} {R:.1f} 0 1 0 {-2 * R:.1f} 0Z')
        p.raw(f'<g clip-path="url(#{k})">')
        w = R * .36
        for i in range(-4, 5):      # its strands, a hair's breadth between them
            p.path(f'M{x0 - R * 1.2:.1f} {y0 + i * w - R * .2:.1f}Q{x0:.1f} {y0 + i * w + R * .34:.1f} {x0 + R * 1.2:.1f} {y0 + i * w - R * .2:.1f}', 'none', w - 2.1, c, tr=f'rotate({a:.0f} {x0:.1f} {y0:.1f})', cap='butt')
        p.raw('</g>')
        X += 2 * R + r.uniform(16, 58)


def bare_tree(p, kind, x, y, h, c, flip=False):
    """One of the wood's own bare trees (climb_wood.py), only its shape."""
    import climb_wood as W
    w, tree = h * 300 / 420, W.TREES[kind]
    at = lambda q: W.rooted([(a * w, -b * h) for a, b in q], 0)
    limbs = [W.Limb(at(q), [w * v for v in wide], [(f, side, h * long, w * thick, up) for f, side, long, thick, up in twigs]) for q, wide, twigs in tree['main']]
    whole = sum((m.polys for m in limbs), []) + W.roots(0, 0, w, h, tree['roots']) + ([np.array(at(tree['trunk']))] if 'trunk' in tree else [])
    p.raw(f'<g transform="translate({x:.1f} {y:.1f}) scale({-1 if flip else 1} 1)">')
    for q in whole: p.path(poly([tuple(v) for v in q]), c)
    p.raw('</g>')


def behind_wood(p, r, y, c):
    """The wood they come out of: its bare trees, and over them the last leaves."""
    X, i = r.uniform(-6, 26), r.randint(0, 3)
    while X < p.w + 10:
        t = r.uniform(196, 262) * p.h / 214
        bare_tree(p, i % 4, X, y + 2, t, c, r.random() < .5)
        i += r.randint(1, 2)
        X += r.uniform(48, 82)
    for i in range(15):
        X, t = p.w * (i + r.uniform(-.2, .2)) / 14, r.uniform(13, 26)
        p.path(f'M{X - 17:.1f} -4C{X - 21:.1f} {t * .5:.1f} {X - 8:.1f} {t * .86:.1f} {X + r.uniform(-4, 4):.1f} {t:.1f}C{X + 11:.1f} {t * .8:.1f} {X + 20:.1f} {t * .4:.1f} {X + 17:.1f} -4Z', c)


BEHIND = {'stone': behind_stone, 'ram': behind_ram, 'frost': behind_frost, 'fire': behind_fire, 'thorn': behind_thorn, 'ranger': behind_ranger, 'hyena': behind_hyena, 'hare': behind_hare,
          'mosquito': behind_mosquito, 'llama': behind_llama, 'wood': behind_wood}


# what lies on the floor: p, chance, where it begins, a lit tone, a dark tone
def crack(p, r, x, y, l, c, sw=1.5):
    d, X, Y = f'M{x:.1f} {y:.1f}', x, y
    for i in range(4):
        X, Y = X + l / 4, Y + r.uniform(1, 4.5) * (1 if i % 2 else -1)
        d += f'L{X:.1f} {Y:.1f}'
    p.path(d + f'M{x + l * .5:.1f} {y:.1f}l{l * .12:.1f} 6', 'none', sw, c)


def pebbles(p, r, floor, lit, dark, n):
    for i in range(n):
        X, Y, s = p.w * (i + r.uniform(.15, .85)) / n, r.uniform(floor + 14, p.h - 6), r.uniform(4, 8)
        p.path(poly([(X - s, Y), (X - s * .6, Y - s * .5), (X + s * .4, Y - s * .6), (X + s, Y - s * .1), (X + s * .8, Y + s * .25), (X - s * .8, Y + s * .25)]), lit, 1.3)


def tufts(p, r, floor, c, n, h=9):
    for i in range(n):
        X, Y = p.w * (i + r.uniform(.1, .9)) / n, r.choice((floor + 1, r.uniform(floor + 12, p.h - 4)))
        for g in (-26, -6, 18): p.path(f'M{X + g * .1:.1f} {Y:.1f}l{h * g / 34:.1f} {-h * (1 - abs(g) / 70):.1f}', 'none', 1.9, c)


def lying_stone(p, r, floor, lit, dark):
    # paving, its joints nearly gone
    for q in (.36, .72): p.path(f'M0 {floor + (p.h - floor) * q:.1f}H{p.w}', 'none', 1.4, dark)
    for q0, q1, n in ((.02, .36, 6), (.36, .72, 5), (.72, 1.05, 4)):
        for i in range(n):
            X = p.w * (i + r.uniform(.3, .7)) / n
            Y0, Y1 = floor + (p.h - floor) * q0, floor + (p.h - floor) * q1
            p.path(f'M{X:.1f} {Y0:.1f}L{X + (X - p.w / 2) * .07:.1f} {Y1:.1f}', 'none', 1.4, dark)
    pebbles(p, r, floor, lit, dark, 3)


def lying_ram(p, r, floor, lit, dark):
    for i in range(3): crack(p, r, p.w * (i + r.uniform(.1, .6)) / 3, r.uniform(floor + 14, p.h - 8), r.uniform(28, 48), dark)
    pebbles(p, r, floor, lit, dark, 3)
    tufts(p, r, floor, lit, 5)


def lying_frost(p, r, floor, lit, dark):
    for i in range(3):
        X, Y, l = p.w * (i + r.uniform(.1, .7)) / 3, r.uniform(floor + 14, p.h - 8), r.uniform(22, 40)
        p.path(f'M{X:.1f} {Y:.1f}h{l:.1f}M{X + l * .3:.1f} {Y + 4:.1f}h{l * .4:.1f}', 'none', 1.8, lit)
    crack(p, r, p.w * r.uniform(.2, .6), p.h - 12, 60, dark)


def lying_fire(p, r, floor, lit, dark):
    # the ground still glows in its cracks
    for i in range(3): crack(p, r, p.w * (i + r.uniform(.1, .6)) / 3, r.uniform(floor + 14, p.h - 8), r.uniform(26, 44), '#b4502c')
    pebbles(p, r, floor, mix(lit, INK, .45), dark, 4)


def lying_thorn(p, r, floor, lit, dark):
    # a root breaks the ground twice
    X = p.w * r.uniform(.3, .6)
    for x0, b in ((X, 34), (X + 46, 20)): p.path(f'M{x0:.1f} {p.h - 7}q{b * .4:.1f} -11 {b} -1', 'none', 4.6, dark)
    for x0, b in ((X, 34), (X + 46, 20)): p.path(f'M{x0 + 2:.1f} {p.h - 8}q{b * .4:.1f} -10 {b - 4} -1', 'none', 1.8, mix(lit, '#6b4a33', .6))
    tufts(p, r, floor, lit, 7, 10)


def lying_ranger(p, r, floor, lit, dark):
    tufts(p, r, floor, lit, 6, 10)
    pebbles(p, r, floor, lit, dark, 2)


def lying_hyena(p, r, floor, lit, dark):
    # rags of paper
    for i in range(4):
        X, Y, s = p.w * (i + r.uniform(.15, .85)) / 4, r.uniform(floor + 14, p.h - 6), r.uniform(5, 9)
        p.path(poly([(X - s, Y), (X - s * .3, Y - s * .5), (X + s, Y - s * .35), (X + s * .6, Y + s * .05), (X + s * .8, Y + s * .3), (X - s * .5, Y + s * .3)]), lit, 1.2)
    crack(p, r, p.w * r.uniform(.2, .6), p.h - 10, 46, dark)


def lying_hare(p, r, floor, lit, dark):
    # sheets that slid off a pile, one of them sealed
    for i in range(4):
        X, Y, s = p.w * (i + r.uniform(.15, .85)) / 4, r.uniform(floor + 14, p.h - 6), r.uniform(8, 12)
        p.path(poly([(X - s, Y), (X - s * .3, Y - s * .42), (X + s, Y - s * .3), (X + s * .4, Y + s * .2)]), lit, 1.2)
        if i % 3 == 1: p.oval(X + s * .05, Y - s * .12, s * .32, s * .13, dark)


def lying_mosquito(p, r, floor, lit, dark):
    # what was spilt
    for i in range(4):
        X, Y, s = p.w * (i + r.uniform(.1, .9)) / 4, r.uniform(floor + 14, p.h - 7), r.uniform(9, 17)
        p.oval(X, Y, s, s * .24, lit)
        p.oval(X + s * 1.5, Y + 2, s * .28, s * .12, lit)


def lying_llama(p, r, floor, lit, dark):
    # ends of thread, and wool that nobody has swept up
    for i in range(4):
        X, Y, s = p.w * (i + r.uniform(.1, .8)) / 4, r.uniform(floor + 14, p.h - 7), r.uniform(5, 7.5)
        if i % 2: p.path(f'M{X:.1f} {Y:.1f}q{s} {-s * .8:.1f} {s * 2:.1f} 0t{s * 2:.1f} 0t{s * 1.6:.1f} {-s * .3:.1f}', 'none', 2.6, lit)
        else: p.path(f'M{X - s:.1f} {Y:.1f}a{s * .5:.1f} {s * .42:.1f} 0 0 1 {s * .5:.1f} {-s * .5:.1f}a{s * .6:.1f} {s * .5:.1f} 0 0 1 {s:.1f} 0a{s * .5:.1f} {s * .42:.1f} 0 0 1 {s * .5:.1f} {s * .5:.1f}Z', lit)


def lying_wood(p, r, floor, lit, dark):
    # the earth of the road, and what has fallen on it
    pebbles(p, r, floor, lit, dark, 3)
    tufts(p, r, floor, mix(lit, '#4d7354', .5), 6, 9)
    for i in range(5):
        X, Y, a, s = p.w * (i + r.uniform(.1, .9)) / 5, r.uniform(floor + 10, p.h - 5), r.uniform(-30, 30), r.uniform(4, 6)
        p.path(f'M{-s} 0Q0 {-s * .55} {s} 0Q0 {s * .55} {-s} 0Z', '#6b3a34', 1.1, tr=f'translate({X:.1f} {Y:.1f}) rotate({a:.0f})')


LYING = {'stone': lying_stone, 'ram': lying_ram, 'frost': lying_frost, 'fire': lying_fire, 'thorn': lying_thorn, 'ranger': lying_ranger, 'hyena': lying_hyena, 'hare': lying_hare,
         'mosquito': lying_mosquito, 'llama': lying_llama, 'wood': lying_wood}


def foot(p, x, y, w): p.oval(x, y, w / 2, w * .075 + 1, '#170d20', op=.62)


# ---------------------------------------------------------------- figures
def picture(name, h, wide=2.7, flip=False):
    """An inked picture at its size, its edge as thick as every other line here. Gives the file and its width."""
    TMP.mkdir(exist_ok=True)
    f = TMP / f'{name}_{h:.0f}_{wide}_{int(flip)}.png'
    im = Image.open(FROM / f'{name}.webp').convert('RGBA')
    q = h * Z / im.height
    has = .0145 * im.height * h / im.height      # the edge it brings along
    s = im.resize((max(1, round(im.width * q)), max(1, round(im.height * q))), Image.LANCZOS)
    more = (wide - has) * Z
    pad = 0
    if more > 1:
        s = rim(s, more)
    if flip: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    if not f.exists() or f.stat().st_mtime < (FROM / f'{name}.webp').stat().st_mtime:
        g = f.with_suffix(f'.{os.getpid()}.png')
        s.save(g)
        try: os.replace(g, f)
        except OSError: pass
    return f, s.width / Z, s.height / Z


def fig(p, name, x, y, h, rot=0, flip=False, oval=True, wide=2.7, clip=None, sx=1, sy=1):
    """A figure with its feet's middle at x, y."""
    f, w, H = picture(name, h, wide, flip)
    if oval: foot(p, x, y - 1, w * .8 if oval is True else oval)
    tr = f'translate({x} {y}) rotate({rot}) scale({sx} {sy})'
    p.raw((f'<g clip-path="url(#{clip})">' if clip else '') + f'<image href="{f.as_uri()}" x="{-w / 2:.2f}" y="{-H:.2f}" width="{w:.2f}" height="{H:.2f}" transform="{tr}"/>'
          + ('</g>' if clip else ''))
    return w


def shut(p, x0, y0, x1, y1, w):
    """An eye pressed shut: one slanting line."""
    p.path(f'M{x0} {y0}Q{(x0 + x1) / 2 + (y1 - y0) * .10:.0f} {(y0 + y1) / 2 - (x1 - x0) * .10:.0f} {x1} {y1}', 'none', w)


def sprout(p, x, y, h=56, rot=0, mood='angry', oval=True, flip=False, sx=1, sy=1, wide=2.7):
    """The small green one, drawn here because it has more than one face: thorns on its back, yellow slit eyes under a heavy brow, or shut ones. It looks left."""
    if oval: foot(p, x, y - 1, h * .72)
    q = h / 900
    s, t = wide / q, 1.35 / q
    a, b, c = '#7fa331', '#4c7432', '#2f5230'
    p.raw(f'<g transform="translate({x} {y}) rotate({rot}) scale({-q * sx if flip else q * sx} {q * sy}) translate(-390 -935)">')
    p.solid('M618 800Q640 770 672 775Q700 800 690 846Q670 866 640 846Q612 850 618 800Z', '#4a4252', '#302a3a', None, s, 14)
    for X in (205, 365): p.solid(f'M{X} 850H{X + 145}V925Q{X + 60} 945 {X + 5} 930Q{X - 14} 890 {X} 850Z', '#4a4252', '#302a3a', None, s, 18)
    for d in ('M452 330L548 196L556 380Z', 'M582 398L720 300L672 474Z', 'M664 520L812 480L716 612Z'): p.solid(d, '#d8b98a', '#a58258', None, s, 16)
    p.solid('M238 330Q196 270 207 195Q222 105 335 58Q308 100 310 190Q304 260 262 322Z', a, b, '#a0bd58', s, 26, 14)
    p.solid('M92 400C180 310 300 282 400 294C600 315 722 450 722 610C722 790 560 884 390 884C180 884 58 740 58 575C58 510 70 450 92 400Z', a, b, '#a0bd58', s, 58, 22)
    if mood == 'angry':
        p.oval(124, 494, 40, 50, '#ffd04f', t)
        p.oval(312, 498, 70, 60, '#ffd04f', t)
        p.oval(116, 492, 13, 32, INK)
        p.oval(296, 494, 17, 40, INK)
        p.path('M72 420L98 384L176 474L166 512Z', c, t)
        p.path('M206 506L212 466L404 372L424 428L300 478Z', c, t)
    elif mood == 'startled':
        for X, Y, u in ((120, 440, 62), (322, 452, 92)):
            p.oval(X, Y, u, u * 1.16, '#ffe9a6', t)
            p.oval(X - u * .10, Y - u * .46, u * .26, u * .32, INK)
    else:
        shut(p, 84, 440, 172, 510, s * 1.15)
        shut(p, 226, 512, 392, 436, s * 1.15)
    if mood == 'startled': p.oval(186, 668, 54, 66, INK, t)
    else:
        p.path('M100 662L132 584Q180 560 236 574L292 676Q196 636 100 662Z', INK, t)
        for X in (142, 220): p.path(f'M{X} 578L{X + 22} 632L{X + 42} 574Z', '#efe4cc')
    p.raw('</g>')


def tadpole(p, x, y, h=56, rot=0, mood='angry', oval=True, flip=False, sx=1, sy=1, wide=2.7, short=False):
    """The small violet one, drawn here for the same reason: a spiny back, dark spots, the same yellow eyes."""
    if oval: foot(p, x, y - 1, h * 1.05)
    q = h / 880
    s, t = wide / q, 1.35 / q
    a, b, c, l = '#7650bd', '#4b3090', '#35206a', '#9a78d0'
    p.raw(f'<g transform="translate({x} {y}) rotate({rot}) scale({-q * sx if flip else q * sx} {q * sy}) translate(-640 -935)">')
    p.solid('M900 330Q1060 250 1090 90Q1220 260 1160 430Q1110 560 960 600Z' if short else 'M960 380Q1220 330 1465 500Q1240 580 985 605Z', a, b, l, s, 50, 20)
    for d in ('M190 730L75 755Q60 780 110 800Q80 830 130 835Q140 870 195 868Q220 800 275 785Z', 'M455 820L500 880Q520 905 550 890Q590 900 582 870L560 820Z'): p.solid(d, a, b, None, s, 24)
    for d in ('M700 130L800 26L812 210Z', 'M826 204L950 116L930 310Z', 'M926 330L1046 262L996 430Z')[:2 if short else 3]: p.solid(d, b, c, None, s, 20)
    p.solid('M135 245C230 110 350 60 480 62C760 70 1000 260 1010 500C1016 720 840 830 600 830C420 832 250 790 150 670C60 560 50 400 135 245Z', a, b, l, s, 62, 24)
    p.solid('M705 800Q700 700 775 702Q830 710 822 800L880 805Q930 860 925 890Q880 905 890 930Q840 940 826 890Q730 890 705 800Z', a, b, l, s, 26, 14)
    for X, Y, u, v in ((764, 352, 60, 42), (862, 500, 42, 33), (724, 566, 34, 25)): p.oval(X, Y, u, v, b, tr=f'rotate(-14 {X} {Y})')
    if mood == 'angry':
        p.oval(180, 414, 66, 80, '#ffd04f', t)
        p.oval(512, 462, 100, 78, '#ffd04f', t)
        p.oval(164, 408, 20, 50, INK)
        p.oval(490, 456, 25, 62, INK)
        p.path('M108 340L160 264L292 420L276 468L206 392Z', c, t)
        p.path('M370 474L384 404L632 300L656 372L508 420Z', c, t)
    elif mood == 'startled':
        for X, Y, u in ((190, 380, 84), (512, 404, 122)):
            p.oval(X, Y, u, u * 1.14, '#ffe9a6', t)
            p.oval(X - u * .10, Y - u * .46, u * .26, u * .32, INK)
    else:
        shut(p, 106, 336, 252, 444, s * 1.2)
        shut(p, 372, 470, 636, 352, s * 1.2)
    if mood == 'startled': p.oval(286, 650, 74, 88, INK, t)
    else:
        p.path('M156 628Q190 530 262 520Q370 512 420 552L484 676Q330 606 156 628Z', INK, t)
        for X, Y, L in ((214, 536, 66), (300, 518, 58), (384, 536, 74)): p.path(f'M{X} {Y}L{X + 28} {Y + L}L{X + 56} {Y - 2}Z', '#efe4cc')
    p.raw('</g>')


def mossling(p, x, y, h, rot=0, oval=True, turn_about=False):
    """The round green one, hit: the moss of his brow is down over his eyes, one slanting line where each was."""
    f, w, H = picture('foe_mossling', h)
    if oval: foot(p, x, y - 1, w * .8)
    q = H / 480
    p.raw(f'<g transform="translate({x} {y})' + (f' rotate({rot} 0 {-H / 2})' if turn_about else f' rotate({rot})') + '">')
    p.raw(f'<image href="{f.as_uri()}" x="{-w / 2}" y="{-H}" width="{w}" height="{H}"/>')
    p.raw(f'<g transform="scale({q:.4f}) translate(-235 -480)">')
    p.solid('M150 204Q146 166 186 154Q240 146 296 172Q350 146 412 150Q458 158 452 206Q458 262 430 272L410 262L394 284L362 270L340 272L306 256L284 274L262 268L236 288L212 272L186 282L172 262Q150 250 150 204Z', '#34743f', '#1d5a48', None, 1.8 / q, 12)
    shut(p, 172, 206, 254, 246, 3 / q)
    shut(p, 338, 246, 424, 206, 3 / q)
    p.raw('</g></g>')


# ---------------------------------------------------------------- what happens
def spikes(cx, cy, n, r1, r2, r, a0=0, sq=1, wob=.16):
    out = []
    for i in range(n * 2):
        g = a0 + math.pi * i / n
        q = (r2 if i % 2 == 0 else r1) * (1 + r.uniform(-wob, wob))
        out.append((cx + q * math.cos(g), cy + q * math.sin(g) * sq))
    return out


def burst(p, x, y, r, n=11, cols=HOT, sq=1, sw=2.8, seed=0):
    """A hit or a bang: a hard star in three steps."""
    R = random.Random(int(x * 7 + y * 3 + r) + seed)
    for k, (c, q) in enumerate(zip(cols, (1, .72, .42))):
        p.path(poly(spikes(x, y, n, r * q * .62, r * q, R, .2 * k, sq)), c, sw if k == 0 else 0)


def hit(p, x, y, r, seed=0): burst(p, x, y, r, 7, HIT, sw=2.4, seed=seed)


def dashes(p, x, y, a, n=3, l=16, gap=8, c=CREAM, sw=3.2):
    """Short lines of speed behind something that flies towards angle a; x, y where the middle one begins."""
    for i in range(n):
        o = (i - (n - 1) / 2) * gap
        L = l * (1 if abs(i - (n - 1) / 2) < .6 else .62)
        x0, y0 = turn(0, o, a)
        x1, y1 = turn(-L, o, a)
        d = f'M{x + x0:.1f} {y + y0:.1f}L{x + x1:.1f} {y + y1:.1f}'
        p.path(d, 'none', sw + 3.2)
        p.path(d, 'none', sw, c)


def arrow(p, pts, w0=2, w1=6, head=17, c=CREAM, sw=2.6):
    """The way something goes: a line that grows into a head."""
    ln = curve(pts, 16)
    # the body ends where the head begins
    ex, ey = ln[-1]
    k = len(ln) - 1
    while k > 1 and math.hypot(ln[k][0] - ex, ln[k][1] - ey) < head * .8: k -= 1
    a = math.degrees(math.atan2(ey - ln[k][1], ex - ln[k][0]))
    body = band(ln[:k + 1], lambda t: w0 + (w1 - w0) * t)
    m = k + 1
    tip = [turn(q, v, a) for q, v in ((0, head * .82), (head, 0), (0, -head * .82))]
    bx, by = ln[k]
    p.path(poly(body[:m] + [(bx + tip[2][0], by + tip[2][1]), (bx + tip[1][0], by + tip[1][1]), (bx + tip[0][0], by + tip[0][1])] + body[m:]), c, sw)


def rock(cx, cy, w, h, r, j=.1):
    pts = [(-.5, -.3), (-.32, -.5), (.34, -.5), (.5, -.28), (.5, .3), (.33, .5), (-.36, .5), (-.5, .26)]
    return [(cx + (a + r.uniform(-j, j) * .5) * w, cy + (b + r.uniform(-j, j) * .5) * h) for a, b in pts]


GREYS = (('#aaa3b4', '#77708a', '#d2ccd8'), ('#9a92a8', '#6a637e', '#c3bccd'), ('#b5aebb', '#827a92', '#dcd6de'))


def wall(p, x, y, cols, rows, bw=24, bh=20, seed=3, moss=True, sw=2.4):
    """A wall of field stones, its lower left corner at x, y."""
    r = random.Random(seed)
    p.path(poly([(x + 2, y), (x + cols * bw - 2, y), (x + cols * bw - 2, y - rows * bh + 4), (x + 2, y - rows * bh + 4)]), INK)
    for j in range(rows):
        cut = [0, *[(i + (.5 if j % 2 else 0)) for i in range(1 if j % 2 == 0 else 0, cols + (0 if j % 2 == 0 else 0))], cols]
        cut = sorted(set(cut))
        for a, b in zip(cut, cut[1:]):
            m, d, l = r.choice(GREYS)
            hh = bh * (1 if j < rows - 1 else r.uniform(.92, 1.18))
            p.solid(poly(rock(x + (a + b) / 2 * bw, y - j * bh - hh / 2, (b - a) * bw, hh, r)), m, d, l, sw, 3.2, 1.8)
    if moss:
        for a, b, q in ((.12, rows - .15, 9), (.72, rows * .45, 7)):
            X, Y = x + cols * bw * a, y - b * bh
            p.path(f'M{X} {Y}q{q * .4} {-q * .7} {q} {-q * .3}q{q * .7} {-q * .2} {q} {q * .4}q{-q * .2} {q * .9} {-q * .7} {q * .3}q{-q * .5} {q * .9} {-q * .8} 0Z', '#7c8a34', 1.4)


def chips(p, x, y, n, r0, r1, seed=1, size=7, cols=GREYS[0], a=(200, 340)):
    r = random.Random(seed)
    for i in range(n):
        g = math.radians(r.uniform(*a))
        q = r.uniform(r0, r1)
        s = r.uniform(.6, 1.2) * size
        p.solid(poly(rock(x + q * math.cos(g), y + q * math.sin(g), s, s * .85, r, .2)), cols[0], cols[1], cols[2], 1.8, 1.4, .8)


def puff(p, x, y, s, c=('#d9c6a2', '#a08a70')):
    """Dust: three round lobes."""
    d = f'M{x - s} {y}a{s * .5} {s * .5} 0 0 1 {s * .35} {-s * .75}a{s * .55} {s * .55} 0 0 1 {s * .95} {-s * .1}a{s * .45} {s * .45} 0 0 1 {s * .5} {s * .85}Z'
    p.solid(d, c[0], c[1], None, 2.2, s * .2)


def shard(p, x, y, l, w, a=-90, sw=2.4, c=('#a9def6', '#5fb0df', '#effaff')):
    """A splinter of ice, its foot at x, y, pointing towards a."""
    up = [turn(q, v, a) for q, v in ((0, -w / 2), (l * .5, -w * .46), (l, 0), (l * .4, w * .5), (0, w / 2))]
    q = [(x + X, y + Y) for X, Y in up]
    r = [turn(q_, v, a) for q_, v in ((0, w * .1), (l, 0))]
    p.path(poly(q), c[0])
    lo = [q[4], q[3], q[2], (x + r[0][0], y + r[0][1])]
    hi = [q[0], q[1], q[2], (x + r[0][0], y + r[0][1])]
    # the side to the light is the pale one
    mx = lambda s: sum(a_ - b_ for a_, b_ in s) / len(s)
    if mx(lo) > mx(hi): lo, hi = hi, lo
    p.path(poly(lo), c[1])
    p.path(poly(hi), c[2])
    p.path(poly(q), 'none', sw)


def spike(p, x, y, l, w, a, c=('#7da341', '#466f33', '#a9c36a')):
    """A green thorn that flies, its point at x, y."""
    q = [turn(X, Y, a) for X, Y in ((0, 0), (-l * .45, -w * .5), (-l, -w * .28), (-l * .84, 0), (-l, w * .28), (-l * .45, w * .5))]
    p.solid(poly([(x + X, y + Y) for X, Y in q]), c[0], c[1], c[2], 2.4, w * .22, w * .14)


def flame(p, x, y, h, lean=0, sw=2.6):
    """A fire that stands on the road: red, orange, yellow."""
    def d(q, u):
        H, W = h * q, h * .36 * q
        L = lean * q
        return (f'M{x - W} {y - u}C{x - W * 1.5} {y - H * .38 - u} {x - W * .5 + L * .4} {y - H * .5 - u} {x - W * .7 + L * .6} {y - H * .78 - u}'
                f'C{x - W * .2 + L * .5} {y - H * .7 - u} {x - W * .1 + L * .4} {y - H * .55 - u} {x - W * .05 + L * .5} {y - H * .52 - u}'
                f'C{x + W * .1 + L * .5} {y - H * .7 - u} {x - W * .1 + L} {y - H * .85 - u} {x + W * .22 + L} {y - H - u}'
                f'C{x + W * .3 + L * .7} {y - H * .7 - u} {x + W * 1.0 + L * .4} {y - H * .6 - u} {x + W * .85 + L * .3} {y - H * .4 - u}'
                f'C{x + W * 1.0} {y - H * .45 - u} {x + W * 1.05 + L * .3} {y - H * .55 - u} {x + W * 1.1 + L * .3} {y - H * .6 - u}'
                f'C{x + W * 1.5} {y - H * .3 - u} {x + W * 1.3} {y - u} {x + W * .7} {y - u}Z')
    p.path(d(1, 0), '#c8402a', sw)
    p.path(d(.72, h * .02), '#e2802c')
    p.path(d(.44, h * .03), '#f3c95c')


def ball(p, x, y, r, a, sw=2.8):
    """A ball of fire that flies towards a."""
    p.raw(f'<g transform="translate({x} {y}) rotate({a}) scale({r / 20})">')
    s = sw * 20 / r
    p.path('M20 0C20 12 10 21 -2 21C-14 21 -22 17 -34 22C-31 15 -40 14 -52 16C-42 9 -52 5 -70 4C-54 0 -48 -4 -58 -10C-44 -8 -38 -12 -40 -20C-28 -14 -14 -21 -2 -21C10 -21 20 -12 20 0Z', '#c8402a', s)
    p.path('M16 0C16 9 8 16 -2 16C-14 16 -18 11 -28 13C-27 8 -36 6 -46 5C-34 1 -34 -4 -36 -7C-26 -7 -14 -16 -2 -16C8 -16 16 -9 16 0Z', '#e2802c')
    p.path('M12 -2C12 6 6 11 -2 11C-12 11 -14 5 -26 3C-16 0 -12 -12 -2 -12C6 -12 12 -8 12 -2Z', '#f3c95c')
    p.oval(1, -3, 6.5, 6, '#fff8d8')
    p.raw('</g>')


def bolt(p, pts, w=6, sw=2.6):
    """Lightning along the points: long strokes that jump back between them."""
    ln = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        L = math.dist(a, b)
        n = max(2, round(L / 27))
        nx, ny = (b[1] - a[1]) / L, -(b[0] - a[0]) / L
        for i in range(1, n):
            for e, o in ((i + .2, 7.5), (i - .2, -7.5)): ln.append((a[0] + (b[0] - a[0]) * e / n + nx * o, a[1] + (b[1] - a[1]) * e / n + ny * o))
        ln.append(b)
    d = poly(ln, False)
    p.raw('<g stroke-linejoin="miter" stroke-miterlimit="5">')
    for q, c in ((w + sw * 2, INK), (w, '#e6b640'), (w * .3, '#fbf0cc')): p.path(d, 'none', q, c)
    p.raw('</g>')


def shaft(p, x, y, a, l=52, stuck=False, sw=2.4, feather=('#4d86c6', '#28508c', '#9dc0e4'), z=1.0):
    """An arrow, its point at x, y, flying towards a. A stuck one shows no head."""
    l, sw = l / z, sw / z
    p.raw(f'<g transform="translate({x} {y}) rotate({a}) scale({z})">')
    h = 0 if stuck else 11
    p.solid(f'M{-l + 3} -2.100H{-h}V2.100H{-l + 3}Z', '#d39a5e', '#8a5732', None, sw, 1.4)
    for v in (-1, 1): p.solid(f'M{-l + 17} 0L{-l + 10} {7 * v}H{-l - 5}L{-l + 2} 0Z', feather[0] if v > 0 else feather[2], feather[1], None, sw, 1.4)
    if not stuck: p.solid('M2 0L-14 -7.500L-10.500 0L-14 7.500Z', STEEL, STEELD, STEELL, sw, 2, 1)
    p.raw('</g>')


def root(p, pts, w0, w1, seed=1, sw=2.6, c=('#8a5a3c', '#583326', '#b88256'), thorns=9, tl=9):
    """A root with thorns, thick at its first point."""
    r = random.Random(seed)
    ln = curve(pts, 16)
    n = len(ln)
    w = lambda t: w0 + (w1 - w0) * t
    for i in range(thorns):
        k = int((i + .6) / thorns * (n - 2)) + 1
        (ax, ay), (bx, by) = ln[k - 1], ln[k + 1 if k + 1 < n else k]
        g = math.degrees(math.atan2(by - ay, bx - ax))
        v = -1 if i % 2 else 1
        q = w(k / n)
        T = [turn(X, Y * v, g) for X, Y in ((-4.2, q * .5), (2.5 + r.uniform(0, 3), q + tl * r.uniform(.8, 1.15)), (4.2, q * .5))]
        p.solid(poly([(ln[k][0] + X, ln[k][1] + Y) for X, Y in T]), '#d9b77e', '#94683f', None, sw * .85, 1.5)
    p.solid(poly(band(ln, w)), c[0], c[1], c[2], sw, w0 * .42, w0 * .24)
    for i in range(3):
        k = int((i + 1) / 4 * n)
        m = min(n - 1, k + 5)
        p.path(poly(ln[k:m], False), 'none', 1.2, c[1])


def health(p, x, y, s):
    """The sign for health: a cross, two leaves under it."""
    for a in (-152, -28): leaf(p, x, y + s * 1.22, s * 1.7, a, sw=2.5)
    plus(p, x, y, s, sw=2.9)


def plus(p, x, y, s, c=SIGN, sw=2.6):
    a = s * .34
    p.solid(poly([(x - a, y - s), (x + a, y - s), (x + a, y - a), (x + s, y - a), (x + s, y + a), (x + a, y + a), (x + a, y + s), (x - a, y + s), (x - a, y + a), (x - s, y + a), (x - s, y - a), (x - a, y - a)]),
            c[0], c[1], c[2], sw, s * .22, s * .12)


def chain(p, pts, size=9, sw=2.2):
    """Links along a line: one flat, one on edge."""
    ln = curve(pts, 30)
    d, k, last = 0, 0, ln[0]
    for a, b in zip(ln, ln[1:]):
        d += math.dist(a, b)
        if d >= size * .86:
            d = 0
            g = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
            tr = f'translate({b[0]:.1f} {b[1]:.1f}) rotate({g:.1f})'
            if k % 2 == 0:
                p.raw(f'<g transform="{tr}"><rect x="{-size * .7}" y="{-size * .42}" width="{size * 1.4}" height="{size * .84}" rx="{size * .42}" fill="none" stroke="{INK}" stroke-width="{size * .3 + sw * 1.7}"/>'
                      f'<rect x="{-size * .7}" y="{-size * .42}" width="{size * 1.4}" height="{size * .84}" rx="{size * .42}" fill="none" stroke="{STEEL}" stroke-width="{size * .3}"/></g>')
            else:
                p.raw(f'<g transform="{tr}"><path d="M{-size * .55} 0H{size * .55}" stroke="{INK}" stroke-width="{size * .36 + sw * 1.7}"/><path d="M{-size * .55} 0H{size * .55}" stroke="{STEELL}" stroke-width="{size * .36}"/></g>')
            k += 1


def flower(p, x, y, h, col=('#b8506c', '#7c2e4e', '#d98a96'), lean=6):
    """A flower on the road, its mouth to the right."""
    X, Y = x + lean, y - h
    st = curve([(x, y), (x - 3, y - h * .5), (X - 4, Y)], 10)
    p.path(poly(st, False), 'none', 8.6)
    p.path(poly(st, False), 'none', 4, '#5d8438')
    for v, q in ((-1, .3), (1, .42)):
        a, b = x - 2, y - h * q * .6
        p.solid(f'M{a} {b}Q{a + v * 9} {b - 13} {a + v * 21} {b - 6}Q{a + v * 12} {b + 4} {a} {b}Z', '#7da341', '#466f33', None, 2.2, 2.4)
    R = h * .3
    for i in range(7):
        g = 2 * math.pi * i / 7 + .2
        cx, cy = X + R * .82 * math.cos(g), Y + R * .92 * math.sin(g)
        p.solid(f'M{cx - R * .5} {cy}a{R * .5} {R * .5} 0 1 0 {R} 0a{R * .5} {R * .5} 0 1 0 {-R} 0Z', col[0], col[1], col[2], 2.4, 2.2, 1.2)
    p.oval(X + 1, Y, R * .7, R * .74, '#5e3522', 2.4)
    p.oval(X + 2, Y - 1, R * .52, R * .56, '#8a5530')
    for a, b in ((0, 0), (.3, -.22), (.3, .22), (-.28, -.2), (-.28, .22), (.02, .38), (.02, -.38)): p.oval(X + 2 + a * R, Y + b * R, 1.7, 1.5, '#e0b458')


def seed(p, x, y, a=0, s=6):
    dashes(p, x - math.cos(math.radians(a)) * s * 1.9, y - math.sin(math.radians(a)) * s * 1.9, a, 1, 17, 6, CREAM, 3)
    p.solid(f'M{s * 1.5} 0Q{s * .3} {-s} {-s} {-s * .5}Q{-s * 1.4} 0 {-s} {s * .5}Q{s * .3} {s} {s * 1.5} 0Z', '#e0b458', '#9c6c2c', '#f3dfa6', 2.3, 2, 1, f'translate({x} {y}) rotate({a})')


def stars(p, x, y, w, n=3):
    """Little stars round the head of one who is stunned."""
    for i in range(n):
        g = math.pi * (.15 + .7 * i / max(1, n - 1)) + math.pi
        X, Y = x + w * math.cos(g), y + w * .42 * math.sin(g)
        q = [(X + (5.2 if k % 2 == 0 else 2.3) * math.sin(k * math.pi / 5), Y - (5.2 if k % 2 == 0 else 2.3) * math.cos(k * math.pi / 5)) for k in range(10)]
        p.path(poly(q), CREAM, 1.9)


def ice(p, d, op=.55, sw=3, glints=(), light=None):
    """A block of ice laid over whoever is in it."""
    p.path(d, '#9fdcf8', op=op)
    if light: p.path(light, '#e9f9ff', op=.55)
    for a in glints: p.path(a, 'none', 3.4, '#ffffff')
    p.path(d, 'none', sw)


def block(p, name, x, y, h, rot=0): return fig(p, 'block_' + name, x, y + h / 2, h, 0, oval=False, wide=2.2) if not rot else turned(p, name, x, y, h, rot)


def turned(p, name, x, y, h, rot):
    f, w, H = picture('block_' + name, h, 2.2)
    p.raw(f'<image href="{f.as_uri()}" x="{x - w / 2:.2f}" y="{y - H / 2:.2f}" width="{w:.2f}" height="{H:.2f}" transform="rotate({rot} {x} {y})"/>')


# ---------------------------------------------------------------- the talents, 310 x 196
def stone_1(p):
    ground(p, 'stone', .62, .5)
    fig(p, 'foe_thornheart', 252, 206, 206, -7, oval=150)
    wall(p, 146, 182, 2, 5, 25, 19, 5)
    burst(p, 199, 78, 27, 9, HIT)
    chips(p, 190, 84, 6, 26, 44, 4, 8, a=(150, 285))
    fig(p, 'hero_stone', 48, 186, 118)
    arrow(p, [(172, 72), (150, 30), (104, 14), (62, 26), (54, 52)], 2, 6, 20)
    block(p, 'stone_1', 112, 62, 70, -12)


def stone_2(p):
    ground(p, 'stone', .5, .5)
    x, y, R = 160, 109, 69
    for b, l in ((50, 22), (74, 18), (166, 26)): dashes(p, x - math.sqrt(R * R - (b - y) ** 2) - 14, b, 0, 1, l, 1)
    fig(p, 'hero_stone', 46, 186, 116)
    foot(p, x, y + R + 3, 160)
    # a round wall, thick as three of his blocks
    p.path(f'M{x - 14} {y - R}H{x + 12}A{R} {R} 0 0 1 {x + 12} {y + R}H{x - 14}Z', '#5b546d', 2.8)
    for k in (0, 1): p.path(f'M{x - 2 + k * 9} {y - R}A{R} {R} 0 0 1 {x - 2 + k * 9} {y + R}', 'none', 1.6)
    x -= 8
    r = random.Random(4)
    p.oval(x - 6, y, R, R, INK, 2.8)
    for ring, (r0, r1, n) in enumerate(((R * .66, R - 1.5, 13), (R * .33, R * .64, 8))):
        for i in range(n):
            a, b = 2 * math.pi * (i + ring * .4) / n + .025 / (r1 / R), 2 * math.pi * (i + 1 + ring * .4) / n - .025 / (r1 / R)
            q = [(x - 6 + r1 * math.cos(a + (b - a) * k / 4), y + r1 * math.sin(a + (b - a) * k / 4)) for k in range(5)]
            q += [(x - 6 + r0 * math.cos(b - (b - a) * k / 3), y + r0 * math.sin(b - (b - a) * k / 3)) for k in range(4)]
            m, d, l = r.choice(GREYS)
            p.solid(poly(q), m, d, l, 1.6, 2.8, 1.8)
    m, d, l = GREYS[2]
    p.solid(f'M{x - 6 - R * .3} {y}a{R * .3} {R * .3} 0 1 0 {R * .6} 0a{R * .3} {R * .3} 0 1 0 {-R * .6} 0Z', m, d, l, 2, 3.4, 2)
    arrow(p, [(x - 48, y - 18), (x - 22, y - 47), (x + 16, y - 46), (x + 36, y - 8)], 2.6, 7, 22)
    # who is under it, who flies
    sprout(p, x + 30, y + R + 7, 46, 0, 'hurt', False, sx=1.6, sy=.4)
    hit(p, x + 82, y + 42, 22)
    chips(p, x + 74, y + 60, 4, 14, 34, 3, 7, a=(260, 350))
    sprout(p, 262, 78, 58, 38, 'hurt', False)
    tadpole(p, 270, 184, 54, -6, 'hurt')


def ram_1(p):
    ground(p, 'ram', .78, .5)
    foot(p, 224, 184, 128)
    # three blocks, three ways, each longer and thicker
    for i, (e, v) in enumerate(((62, 4.5), (100, 8), (148, 12.5))):
        y = 37 + i * 58
        x0 = 44
        u = v + 9
        d = f'M{x0} {y - v}H{e}V{y - u}L{e + u * 1.3} {y}L{e} {y + u}V{y + v}H{x0}Z'
        p.solid(d, *SIGN, 2.8, v * .34, 1.8)
        block(p, 'ram_1', 33, y, 52)
    for X, s in ((166, 15), (148, 9)): puff(p, X, 189, s)
    fig(p, 'hero_ram', 214, 190, 162, 12, oval=False)


def ram_2(p):
    ground(p, 'ram', .66, .45)
    fig(p, 'foe_thornback_boar', 224, 186, 114, 0, True, wide=2.9)
    arrow(p, [(94, 92), (112, 40), (150, 18), (188, 30), (206, 62)], 2, 6.5, 22)
    burst(p, 192, 90, 27, 9, HOT)
    fig(p, 'hero_ram', 60, 188, 146, 6)
    sprout(p, 108, 78, 48, -28, 'hurt', False)
    sprout(p, 160, 52, 48, 34, 'hurt', False)
    sprout(p, 206, 118, 46, 100, 'hurt', False)


def frost_1(p):
    ground(p, 'frost', .5, .52)
    foot(p, 155, 183, 150)
    k = p.clip('M-20 -20H330V178H-20Z')
    p.raw(f'<g clip-path="url(#{k})">')
    burst(p, 155, 92, 112, 12, ('#23689f', '#d9f4ff'), sq=.88)
    p.raw('</g>')
    # him in his ice, sprung
    mossling(p, 155, 178, 100, 0, False)
    d = [(103, 120), (110, 78), (128, 52), (158, 42), (188, 54), (204, 82), (208, 124), (202, 180), (106, 180)]
    p.path(poly(d), '#8fd6f6', op=.42)
    p.path(poly([(188, 54), (204, 82), (208, 124), (202, 180), (184, 180), (190, 120), (176, 66)]), '#e9f9ff', op=.6)
    p.path(poly(d), 'none', 3)
    for c in ('M158 42L150 66L163 84L148 104L160 122L146 146L154 180', 'M163 84L186 92L208 88', 'M148 104L126 98L104 112', 'M160 122L182 134L190 158L205 162', 'M146 146L124 142L106 158'):
        p.path(c, 'none', 5.4, '#ffffff')
        p.path(c, 'none', 2.4)
    # and what flies off it
    for x, y, a, l, w in ((112, 58, -142, 46, 24), (134, 36, -112, 38, 20), (178, 34, -66, 38, 20), (202, 56, -36, 48, 24), (98, 104, 172, 40, 22), (212, 106, 8, 40, 22)): shard(p, x, y, l, w, a, 2.8)
    sprout(p, 40, 186, 68, -12, 'hurt', flip=True)
    tadpole(p, 264, 186, 64, 8, 'hurt')
    for x, y, a in ((62, 128, 140), (240, 130, 40)):
        hit(p, x, y, 19)
        shard(p, x - 20 * math.cos(math.radians(a)), y - 20 * math.sin(math.radians(a)), 32, 15, a, 2.4)


def slab(p, x0, x1, y0, y1, seed=2):
    """Ice on the road, lying."""
    pts = [(x0 + 16, y0 + 2), (x0 + (x1 - x0) * .3, y0 - 3), (x0 + (x1 - x0) * .7, y0 + 1), (x1 - 12, y0 - 2), (x1, (y0 + y1) / 2), (x1 - 18, y1 - 2), (x0 + (x1 - x0) * .6, y1 + 3), (x0 + (x1 - x0) * .25, y1), (x0, (y0 + y1) / 2 + 3)]
    low = [(x, y + 7) for x, y in pts]
    p.path(poly(low), '#2f7fb8', 2.8)
    p.path(poly(pts), '#a5def8', 2.8)
    w = x1 - x0
    k = p.clip(poly(pts))
    p.raw(f'<g clip-path="url(#{k})">')
    for a, b in ((.16, .07), (.27, .03), (.62, .10), (.78, .03)):
        X = x0 + w * a
        p.path(poly([(X, y1 + 6), (X + w * b, y1 + 6), (X + w * b + 26, y0 - 6), (X + 26, y0 - 6)]), '#eafaff')
    p.path(poly([(x0, y1 - 4), (x0 + w, y1 - 6), (x0 + w, y1 + 8), (x0, y1 + 8)]), '#6cc0ea')
    p.raw('</g>')
    p.path(f'M{x0 + w * .44} {y0 + 8}l9 6l-5 6l11 5M{x0 + w * .44 + 9} {y0 + 14}l10 -3', 'none', 1.6, '#3d8fc4')


def frost_2(p):
    ground(p, 'frost', .6, .4, floor=132)
    slab(p, 92, 306, 142, 180)
    fig(p, 'hero_frost', 56, 186, 146)
    # one lies on his back, one just goes over
    p.oval(262, 160, 34, 5, '#3f94c8')
    p.oval(166, 164, 30, 5, '#3f94c8')
    sprout(p, 178, 126, 66, 118, 'hurt', False)
    tadpole(p, 246, 108, 60, 38, 'hurt', False)
    for d in ('M136 90Q144 72 162 70', 'M128 104Q130 80 146 62', 'M286 66Q300 84 296 104', 'M276 54Q306 72 306 100'):
        p.path(d, 'none', 6.2)
        p.path(d, 'none', 3, CREAM)
    for x, y, a in ((206, 166, -60), (222, 170, -30), (120, 166, -120)): shard(p, x, y, 13, 7, a, 2)


def fire_1(p):
    ground(p, 'fire', .2, .5)
    foot(p, 258, 186, 90)
    block(p, 'fire_1', 58, 98, 124, -4)
    tadpole(p, 272, 88, 60, 14, 'hurt', False)
    sprout(p, 270, 186, 66, 14, 'hurt')
    hit(p, 236, 56, 24)
    hit(p, 238, 146, 24)
    ball(p, 196, 58, 25, -10)
    ball(p, 196, 142, 25, 10)


def fire_2(p):
    ground(p, 'fire', .36, .5)
    foot(p, 104, 186, 170)
    burst(p, 104, 104, 92, 14)
    sprout(p, 42, 74, 54, -40, 'hurt', False, flip=True)
    tadpole(p, 116, 52, 50, 24, 'hurt', False)
    sprout(p, 168, 176, 50, 60, 'hurt', False)
    arrow(p, [(150, 40), (186, 18), (224, 26), (240, 58)], 2, 6, 20)
    burst(p, 244, 128, 54, 11)
    tadpole(p, 276, 108, 46, 40, 'hurt', False)
    p.oval(104, 120, 13, 12, '#fffbe4')
    p.oval(244, 132, 8, 7.5, '#fffbe4')


def thorn_1(p):
    ground(p, 'thorn', .55, .42, floor=128)
    fig(p, 'hero_thorn', 54, 184, 142)
    root(p, [(118, 176), (140, 116), (182, 100), (206, 124), (226, 150)], 8, 3, 6, thorns=8, tl=11)
    root(p, [(310, 176), (300, 116), (276, 78), (246, 70), (232, 86)], 8, 2, 4, thorns=8, tl=11)
    fig(p, 'foe_bramble_bandit', 262, 176, 112, 4, True)
    tadpole(p, 172, 176, 74, -4, 'hurt')
    root(p, [(102, 210), (130, 162), (168, 152), (200, 166), (216, 184)], 9, 4, 3, thorns=8, tl=12)
    root(p, [(186, 212), (212, 162), (250, 144), (284, 148), (304, 128), (296, 108)], 10, 3, 9, thorns=11, tl=12)
    root(p, [(330, 200), (288, 178), (250, 182), (226, 170)], 8, 2.5, 8, thorns=6, tl=10)


def thorn_2(p):
    ground(p, 'thorn', .4, .45)
    fig(p, 'hero_thorn', 52, 186, 146)
    fig(p, 'foe_bramble_bandit', 266, 188, 112, 9, True)
    tadpole(p, 232, 66, 54, 16, 'hurt', False)
    health(p, 142, 86, 27)
    for x, y, a, l in ((206, 72, -14, 36), (222, 158, 30, 46), (176, 34, -48, 34), (172, 170, 62, 40)): spike(p, x, y, l, 17, a)
    hit(p, 232, 114, 20)
    hit(p, 208, 48, 14)
    spike(p, 228, 113, 50, 17, 8)


def ranger_1(p):
    ground(p, 'ranger', .5, .5)
    foot(p, 160, 184, 190)
    k = p.clip('M-20 -20H330V150H-20Z')
    p.raw(f'<g clip-path="url(#{k})">')
    burst(p, 164, 88, 106, 15, HOT, sq=.84)
    p.raw('</g>')
    fig(p, 'foe_mire_toad', 158, 188, 126, 0, True, False, wide=3)
    for x, y, a in ((164, 82, 106), (190, 86, 128), (212, 100, 150), (226, 122, 172), (222, 148, 194)):
        hit(p, x, y, 16)
        shaft(p, x, y, a, 66, True, z=1.35)


def ranger_2(p):
    ground(p, 'ranger', .56, .48, rx=.42)
    fig(p, 'foe_bramble_bandit', 258, 180, 108, 6, True)
    mossling(p, 160, 180, 88, -4)
    sprout(p, 46, 184, 64, -8, 'hurt')
    tadpole(p, 104, 192, 54, 0, 'hurt')
    sprout(p, 212, 194, 54, 8, 'hurt')
    for x, y in ((56, 132), (178, 106), (276, 112)):
        hit(p, x, y, 14)
        shaft(p, x, y, 116, 58, True, z=1.3)
    for x, y in ((22, 92), (102, 128), (134, 70), (226, 74), (76, 52), (184, 26), (286, 40)):
        shaft(p, x, y, 116, 62, z=1.35)
        X, Y = turn(-74, 0, 116)
        dashes(p, x + X, y + Y, 116, 1, 16, 1, '#cfe6ff', 2.6)


# ---------------------------------------------------------------- the second pair of each hero
def way(p, pts, c, w=7, head=17, dash=15, gap=9, sw=2.6):
    """A dashed way that somebody runs, with a head at its end."""
    ln = curve(pts, 24)
    at = [0]
    for a, b in zip(ln, ln[1:]): at.append(at[-1] + math.dist(a, b))
    end = at[-1] - head
    q = end
    while q > 0:
        s = [ln[i] for i in range(len(ln)) if max(0, q - dash) <= at[i] <= q]
        if len(s) > 1: p.solid(poly(band(s, lambda t: w / 2)), c[0], c[1], None, sw, w * .3)
        q -= dash + gap
    k = max(i for i in range(len(ln)) if at[i] <= end + 3)
    a = math.degrees(math.atan2(ln[-1][1] - ln[k][1], ln[-1][0] - ln[k][0]))
    x, y = ln[k]
    p.solid(poly([(x + X, y + Y) for X, Y in (turn(u, v, a) for u, v in ((0, head * .8), (head, 0), (0, -head * .8)))]), c[0], c[1], c[2], sw, w * .4, w * .25)


def shade(p, name, x, y, h, rot, flip=False):
    """Where he was a moment ago: himself in two browns, the ink line kept."""
    k = p.key()
    p.raw(f'<filter id="{k}" color-interpolation-filters="sRGB"><feColorMatrix values=".16 .32 .08 0 .27  .12 .25 .06 0 .17  .08 .16 .04 0 .11  0 0 0 1 0"/></filter><g filter="url(#{k})">')
    fig(p, name, x, y, h, rot, flip, oval=False)
    p.raw('</g>')


def leaf(p, x, y, l, a, c=('#7da341', '#466f33', '#a9c36a'), sw=2.3):
    """A leaf, its stalk at x, y."""
    p.solid(f'M0 0Q{l * .3} {-l * .42} {l} 0Q{l * .3} {l * .42} 0 0Z', c[0], c[1], c[2], sw, l * .12, l * .07, f'translate({x} {y}) rotate({a})')
    X, Y = turn(l * .68, 0, a)
    p.path(f'M{x} {y}L{x + X:.1f} {y + Y:.1f}', 'none', 1.3, '#35542c')


def clod(p, x, y, w, h, a, c=('#8b86a2', '#5b5672', '#b9b4c9')):
    """A piece of the road, thrown up: a jagged slab with its foot in the ground."""
    q = [turn(X, Y, a) for X, Y in ((-w * .5, 4), (-w * .42, -h * .55), (-w * .1, -h), (w * .18, -h * .72), (w * .5, -h * .3), (w * .5, 4))]
    p.solid(poly([(x + X, y + Y) for X, Y in q]), c[0], c[1], c[2], 2.6, 3.6, 2)


def lick(p, x, y, h, a=0, sw=2.6):
    """A small flame that sits on something: round below, its foot at x, y."""
    q = h / 27
    p.raw(f'<g transform="translate({x} {y}) rotate({a}) scale({q:.3f}) translate(-9 -26)">')
    p.path('M10 0C11 6 18 9 18 17C18 23 14 27 9 27C4 27 0 23 0 17C0 13 3 11 4 6C6 7.500 7 9 7 11C9.500 8.500 10.500 4 10 0Z', '#d9602c', sw / q)
    p.path('M4 9C3 12 1.500 14 1.500 17.500C1.500 22 5 25.500 9 25.500C4.500 22 4.500 15 4 9Z', '#c23a22')
    p.path('M10 11C13.500 15 14.500 18 14 20.500C13.500 23.800 11 25 9 25C6 25 4.500 22.500 5 20C5.500 17 9 15.5 10 11Z', '#f3c95c')
    p.raw('</g>')


def stone_3(p):
    ground(p, 'stone', .4, .5)
    fig(p, 'foe_thornheart', 166, 178, 150, -6, oval=110)
    fig(p, 'hero_stone', 38, 186, 106)
    wall(p, 80, 184, 2, 5, 22, 18, 5)
    burst(p, 124, 104, 24, 9, HIT)
    # the road breaks open from the wall on, and who stood there flies
    for x, w, h, a in ((226, 32, 34, 12), (258, 36, 50, 4), (294, 38, 38, 14)): clod(p, x, 176, w, h, a)
    for x, w, h, a in ((140, 26, 18, 16), (166, 30, 26, 10), (200, 34, 34, 14), (236, 32, 26, 4), (270, 38, 36, 12), (304, 30, 24, 8)): clod(p, x, 196, w, h, a, ('#77728d', '#484460', '#aaa5bd'))
    for x, y in ((238, 100), (284, 88)): dashes(p, x, y, -90, 3, -24, 11, sw=3.6)
    sprout(p, 240, 92, 58, -20, 'hurt', False)
    tadpole(p, 280, 78, 50, 16, 'hurt', False)


def stone_4(p):
    ground(p, 'stone', .4, .6)
    fig(p, 'foe_thornback_boar', 260, 186, 96, 0, True, wide=2.9)
    fig(p, 'hero_stone', 40, 186, 112)
    # the old one goes down
    wall(p, 154, 184, 2, 3, 25, 19, 8, moss=False)
    r = random.Random(3)
    for x, y, a, s in ((164, 114, -18, 25), (190, 100, 24, 24), (166, 82, 34, 23), (194, 66, -28, 22), (164, 48, 12, 18), (220, 84, 44, 15), (214, 48, 20, 13)):
        m, d, l = r.choice(GREYS)
        p.solid(poly(rock(0, 0, s, s * .78, r)), m, d, l, 2.4, 3, 1.7, f'translate({x} {y}) rotate({a})')
    burst(p, 206, 140, 25, 9, HIT)
    # the new one comes up
    wall(p, 90, 187, 2, 3, 21, 15, 5)
    for x, w, h, a in ((84, 18, 15, -16), (104, 17, 11, -4), (124, 17, 12, 6), (140, 18, 15, 18)): clod(p, x, 192, w, h, a, ('#77728d', '#484460', '#aaa5bd'))
    p.solid('M111 58L131 84H120V122H102V84H91Z', *SIGN, 2.8, 3.4, 2)


def ram_3(p):
    ground(p, 'ram', .3, .5)
    fig(p, 'hero_ram', 70, 188, 134, 4)
    sprout(p, 196, 186, 64, -34, 'hurt')
    tadpole(p, 262, 186, 60, 10, 'hurt')
    hit(p, 178, 126, 17)
    for pts in (((204, 118), (186, 72), (146, 48), (106, 40)), ((264, 114), (244, 44), (176, 16), (106, 24))): arrow(p, pts, 2, 5.5, 17)
    health(p, 70, 28, 19)
    for x, y, s in ((228, 98, 10), (284, 96, 10), (214, 62, 8), (284, 54, 8)): plus(p, x, y, s, sw=2.3)


def ram_4(p):
    ground(p, 'ram', .75, .5)
    foot(p, 50, 186, 84)
    shade(p, 'hero_ram', 48, 188, 124, 10)
    way(p, [(268, 58), (246, 24), (170, 12), (92, 16), (52, 36), (40, 56)], SIGN, 6, 18, 15, 9)
    way(p, [(92, 158), (130, 158), (178, 158)], SIGN, 11, 23, 17, 8)
    foot(p, 214, 188, 100)
    sprout(p, 276, 100, 54, 40, 'hurt', False)
    tadpole(p, 284, 188, 52, 12, 'hurt', short=True)
    burst(p, 266, 130, 32, 10)
    fig(p, 'hero_ram', 206, 190, 140, 14, oval=False)


def frost_3(p):
    ground(p, 'frost', .62, .5)
    fig(p, 'hero_frost', 42, 186, 122)
    foot(p, 208, 186, 210)
    x0, x1, y0, y1, X, Y = 106, 286, 38, 184, 18, 15
    front = [(x0, y0 + 6), (x0 + 7, y0), (x1 - 7, y0), (x1, y0 + 6), (x1, y1), (x0, y1)]
    top = [(x0 + 5, y0), (x0 + 5 + X, y0 - Y), (x1 - 4 + X, y0 - Y), (x1 - 4, y0)]
    side = [(x1, y0 + 4), (x1 + X, y0 - Y + 5), (x1 + X, y1 - Y), (x1, y1)]
    p.path(poly(front), '#3a7399')
    k = p.clip(poly(front))
    p.raw(f'<g clip-path="url(#{k})">')
    fig(p, 'foe_sunken_revenant', 190, 182, 116, 12, True, oval=False)
    p.path(poly(front), '#9fdcf8', op=.34)
    for a, b in ((120, 20), (148, 8), (250, 12)): p.path(poly([(a, y1), (a + b, y1), (a + b + 62, y0), (a + 62, y0)]), '#effaff', op=.4)
    p.raw('</g>')
    p.path(poly(side), '#5fb0df', 3)
    p.path(poly(top), '#effaff', 3)
    p.path(poly(front), 'none', 3.2)
    p.path(f'M{x0 + 9} {y0 + 44}V{y0 + 10}H{x0 + 40}M{x0 + 9} {y0 + 56}V{y0 + 66}', 'none', 3.6, '#ffffff')
    for x, l, w, a in ((110, 34, 17, -112), (128, 22, 14, -84), (260, 24, 15, -96), (282, 40, 19, -74), (301, 28, 15, -62)): shard(p, x, 191, l, w, a, 2.6)


def frost_4(p):
    ground(p, 'frost', .5, .55)
    tadpole(p, 160, 176, 96, 6, 'angry')
    fig(p, 'hero_stone', 62, 188, 160)
    sprout(p, 272, 186, 62, 0)
    # it has his hand between its teeth and is ice from there on
    p.solid('M126 100Q104 94 86 114L104 132L90 146Q104 170 134 162Q150 132 126 100Z', '#5a1a56', '#3a1040', None, 2.8, 4)
    for d in ('M91 109L97 127L105 101Z', 'M106 101L112 121L121 99Z', 'M93 152L102 138L109 161Z', 'M110 161L117 144L126 163Z'): p.solid(d, '#fffbe4', '#d8c8a8', None, 2.3, 1.6)
    d = [(120, 96), (134, 76), (162, 66), (190, 74), (214, 98), (242, 114), (238, 144), (216, 162), (192, 181), (140, 180), (128, 164), (142, 134)]
    ice(p, poly(d), .46, 3, ('M148 82L138 102', 'M159 78L144 108'), poly([(190, 74), (214, 98), (242, 114), (238, 144), (216, 162), (192, 181), (186, 150), (202, 120)]))
    for x, y, l, w, a in ((214, 162, 24, 14, 52), (240, 122, 26, 15, -20), (208, 90, 26, 16, -50), (176, 68, 28, 16, -80), (142, 71, 24, 15, -116)): shard(p, x, y, l, w, a, 2.5)
    for x, y, l, w, a in ((132, 190, 20, 12, -100), (150, 192, 26, 14, -86), (190, 192, 24, 14, -92), (206, 191, 18, 11, -72)): shard(p, x, y, l, w, a, 2.5)
    for x, y, l, w, a in ((74, 118, 19, 12, -112), (64, 118, 13, 10, -82), (72, 135, 16, 11, 96)): shard(p, x, y, l, w, a, 2.3)


def fire_3(p):
    ground(p, 'fire', .5, .5)
    for x, y, h, a in ((106, 80, 50, -26), (208, 80, 50, 26), (134, 54, 48, -10), (184, 54, 48, 10)): lick(p, x, y, h, a)
    fig(p, 'foe_bogmother', 155, 188, 158, 0, True)
    for x, y, h, a in ((158, 56, 56, 0), (110, 92, 36, -14), (208, 98, 40, 12), (90, 146, 42, -8), (222, 150, 44, 8), (186, 130, 32, 0), (126, 182, 36, -4), (180, 186, 40, 4)): lick(p, x, y, h, a)
    for x, y, s in ((62, 78, 5), (42, 120, 4), (254, 66, 5), (272, 108, 4), (80, 34, 4), (232, 28, 4.4), (288, 52, 3.4), (26, 52, 3.4)): p.path(f'M{x} {y - s * 1.3}L{x + s * .7} {y}L{x} {y + s * 1.3}L{x - s * .7} {y}Z', '#e2802c', 1.8)


def fire_4(p):
    ground(p, 'fire', .5, .55)
    foot(p, 155, 182, 100)
    burst(p, 155, 112, 58, 12)
    sprout(p, 155, 138, 48, 0, 'hurt', False)
    for f, x, y, h, a, F in ((tadpole, 40, 100, 46, -6, False), (sprout, 270, 98, 50, 8, False), (sprout, 44, 190, 52, -4, True), (tadpole, 266, 190, 48, 4, False)):
        f(p, x, y, h, a, 'hurt', y > 150, flip=F)
    for x, y, h, a in ((38, 66, 42, -6), (270, 62, 44, 6), (44, 152, 42, -6), (258, 154, 42, 6)): lick(p, x, y, h, a)
    for pts in (((118, 76), (98, 42), (64, 48)), ((192, 76), (212, 38), (246, 42)), ((112, 130), (92, 114), (68, 132)), ((198, 130), (214, 112), (236, 130))): arrow(p, pts, 2, 5, 16)


def thorn_3(p):
    ground(p, 'thorn', .64, .42)
    fig(p, 'hero_thorn', 48, 186, 132)
    foot(p, 214, 184, 170)
    fig(p, 'hero_fire', 266, 172, 116, -72, oval=False)
    bandage(p, 188, 142, 11, -30)
    health(p, 212, 58, 32)
    for x, y, s in ((142, 112, 9), (290, 100, 11), (130, 42, 8), (290, 36, 9)): plus(p, x, y, s, SIGN, 2.3)


def thorn_4(p):
    ground(p, 'thorn', .5, .5)
    for x, wx, wy, n in ((46, 79, 102, 'hero_stone'), (142, 175, 106, 'hero_ram'), (240, 280, 96, 'hero_frost')):
        for a in (-178, -134, -90, -46, -2, 50): leaf(p, wx + 11 * math.cos(math.radians(a)), wy + 11 * math.sin(math.radians(a)), 25, a)
        fig(p, n, x, 188, 120)
        for a in (120, 60): leaf(p, wx - 3, wy + 27, 19, a)
        # twice as fast
        for k in (0, 1):
            X, Y = wx - 25 + k * 21, 36
            p.solid(f'M{X - 5} {Y - 17}H{X + 8}L{X + 23} {Y}L{X + 8} {Y + 17}H{X - 5}L{X + 9} {Y}Z', *SIGN, 2.7, 3, 1.8)


def ranger_3(p):
    ground(p, 'ranger', .5, .5)
    fig(p, 'hero_ranger', 40, 186, 114)
    foot(p, 214, 186, 180)
    # a big one, never a giant: those do not fall
    fig(p, 'foe_sunken_revenant', 134, 178, 146, 40, True, oval=False)
    sprout(p, 232, 188, 54, 12, 'hurt', False, sx=1.25, sy=.85)
    tadpole(p, 280, 189, 46, 6, 'hurt', False, sx=1.05, sy=.85, short=True)
    hit(p, 156, 92, 18)
    shaft(p, 160, 94, 14, 60, True, z=1.4)
    stars(p, 244, 62, 36, 4)
    arrow(p, [(118, 40), (150, 10), (206, 6), (250, 28)], 2, 6.5, 20)


def ranger_4(p):
    ground(p, 'ranger', .5, .3)
    # each arrow goes through him and into the road
    at = ((56, 189, 44), (172, 189, 52), (266, 189, 50))
    for x, y, u in at:
        p.path(f'M{x - 26} {y - 1}L{x - 12} {y - 5}L{x} {y + 3}L{x + 12} {y - 5}L{x + 26} {y - 1}M{x - 4} {y}L{x - 9} {y + 7}M{x + 4} {y}L{x + 10} {y + 7}', 'none', 3.4)
        p.solid(f'M{-u} -3.600H0V3.600H{-u}Z', '#d39a5e', '#8a5732', None, 2.6, 2.4, tr=f'translate({x} {y}) rotate(108)')
    for x, w in ((50, 62), (148, 88), (236, 76)): foot(p, x, 184, w)
    fig(p, 'foe_bramble_bandit', 148, 178, 122, -9, True, oval=False)
    sprout(p, 50, 176, 76, -14, oval=False)
    tadpole(p, 236, 176, 66, -10, oval=False)
    for x, y, u in at:
        X, Y = turn(-u, 0, 108)
        hit(p, x + X, y + Y, 17)
        shaft(p, x + X, y + Y, 108, 74, True, z=1.7)


def poster(p, x, y, w, rot=0, flip=False):
    """His silly face on a sheet of paper, its middle at x, y. It looks right, `flip`: left."""
    f, W, H = picture('hyena_face' + ('_left' if flip else ''), w, .0145 * w)
    p.raw(f'<image href="{f.as_uri()}" x="{x - W / 2:.2f}" y="{y - H / 2:.2f}" width="{W:.2f}" height="{H:.2f}" transform="rotate({rot} {x} {y})"/>')


def hyena_1(p):
    ground(p, 'hyena', .2, .5)
    block(p, 'hyena_1', 58, 98, 124, -4)
    for y in (52, 144): arrow(p, [(112, 98 + (y - 98) * .45), (140, y + 1), (180, y)], 3, 6.5, 19)
    foot(p, 236, 187, 84)
    # whoever wears it, and who turns on him
    tadpole(p, 240, 90, 72, 4, 'hurt', False)
    sprout(p, 238, 187, 82, -4, 'hurt', False)
    poster(p, 226, 54, 54, -6, True)
    poster(p, 230, 146, 58, 5, True)
    hit(p, 274, 40, 15)
    hit(p, 274, 142, 15)
    sprout(p, 294, 50, 44, -30, 'angry', False)
    tadpole(p, 298, 170, 40, 24, 'angry', False, short=True)


def hyena_2(p):
    ground(p, 'hyena', .74, .48)
    # here it is over: the one with the face lies under it, those who beat him lie about
    foot(p, 72, 183, 150)
    tadpole(p, 118, 176, 40, 8, 'hurt', False)
    sprout(p, 28, 178, 44, -24, 'hurt', False)
    sprout(p, 78, 187, 74, -22, 'hurt', False)
    poster(p, 64, 146, 74, -24, True)
    stars(p, 62, 98, 40, 4)
    arrow(p, [(94, 84), (120, 36), (172, 20), (214, 54)], 2.5, 7.5, 23)
    # and there it begins again, a size smaller
    foot(p, 238, 186, 84)
    sprout(p, 238, 187, 84, 0, 'hurt', False)
    poster(p, 230, 140, 58, 6, True)
    hit(p, 196, 156, 15)
    hit(p, 272, 112, 15)
    tadpole(p, 172, 188, 46, -10, 'angry', False, flip=True, short=True)
    sprout(p, 290, 116, 46, -26, 'angry', False)


def hyena_3(p):
    ground(p, 'hyena', .5, .5)
    # he turns his back on the hero, and his knife goes three times among his own
    foot(p, 270, 187, 76)
    sprout(p, 272, 62, 52, 26, 'hurt', False)
    tadpole(p, 278, 122, 48, 14, 'hurt', False, short=True)
    sprout(p, 270, 188, 60, 8, 'hurt', False)
    poster(p, 268, 160, 46, 8, True)
    for x, y, q in ((236, 48, 22), (244, 98, 22), (230, 146, 20)): burst(p, x, y, q, 9, HOT)
    fig(p, 'foe_sunken_revenant', 134, 186, 122, 4, oval=110)
    fig(p, 'hero_hyena_laugh', 40, 190, 80)
    arrow(p, [(62, 74), (84, 34), (132, 16), (186, 36)], 2.5, 7, 21)


def hyena_4(p):
    ground(p, 'hyena', .5, .5)
    foot(p, 152, 187, 90)
    fig(p, 'foe_mossling', 50, 186, 128, 9)
    fig(p, 'foe_thornback_boar', 278, 188, 126, 7, True, wide=2.9)
    sprout(p, 152, 189, 92, -4, 'hurt', False)
    poster(p, 146, 138, 68, -4, True)
    hit(p, 105, 124, 21)
    hit(p, 196, 142, 23)
    hit(p, 142, 90, 16)
    sprout(p, 124, 78, 44, 20, 'angry', False, flip=True)
    tadpole(p, 176, 66, 40, -22, 'angry', False, short=True)


# the hare's pictures are kept as they are, so that a spot on them can be laid on a spot of the card
RIDES = -15                                                             # how far his arm is raised as he stands on the great stamp with his hand on its knob, degrees


def thing(p, name, x, y, at, k, rot=0, flip=False, line=10, sx=1, sy=1, wide=2.6):
    """One of them at `k` px to one of its own, its spot `at` on x, y. `line`: how wide a line it brings along; it gets as thick a one as every other thing here has (`wide` 0: none)."""
    TMP.mkdir(exist_ok=True)
    src = FROM / f'{name}.webp'
    im = Image.open(src).convert('RGBA')
    b = im.getbbox()
    im = im.crop(b)
    s = im.convert('RGBa').resize((max(1, round(im.width * k * Z)), max(1, round(im.height * k * Z))), Image.LANCZOS).convert('RGBA')
    if (wide - line * k) * Z > 1: s = rim(s, (wide - line * k) * Z)
    f = TMP / f'{name}_{k:.4f}_{wide}.png'
    g = f.with_suffix(f'.{os.getpid()}.png')
    s.save(g)
    try: os.replace(g, f)
    except OSError: pass
    w, h = s.width / Z, s.height / Z
    X, Y = (at[0] - (b[0] + b[2]) / 2) * k, (at[1] - (b[1] + b[3]) / 2) * k
    p.raw(f'<image href="{f.as_uri()}" x="{-w / 2 - X:.2f}" y="{-h / 2 - Y:.2f}" width="{w:.2f}" height="{h:.2f}" transform="translate({x:.2f} {y:.2f}) rotate({rot}) scale({-sx if flip else sx} {sy})"/>')


def of_hare(x, y):
    """A place in the frame he is drawn in, on his pictures here."""
    return (x + 60) * .6, (y + 300) * .6


def stamp(p, x, y, w, rot=0, high=0, sx=1.0, handle=0):
    """The great stamp, `w` px wide, its lowest edge at x, y; `sx`: so much wider than it is high. `high`: he stands on it, so high without his ears; else `handle`: how high its handle is."""
    k = w / 762 / sx
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">')
    thing(p, 'stamp_base', 0, 0, (400, 284), k, sx=sx)
    top = -238 * k
    a = math.radians(RIDES)
    X, Y = 398 + 382 * math.cos(a) - 130 * math.sin(a), 640 + 382 * math.sin(a) + 130 * math.cos(a)        # the middle of the knob in his hand
    g = (high * (1000 - Y) / 1000 or handle * .86) / 296
    q = 8 * high / 100
    thing(p, 'stamp_grip', q, top, (100, 358), g, wide=2.4)
    if high: thing(p, 'hare_rides', q, top - 296 * g, of_hare(X, Y), high / 600, line=8.4)
    p.raw('</g>')


def flat(p, kind, x, y, w, rot=0, flip=False, mood='hurt'):
    """One of the small ones, flat as a sheet on the ground: squeezed, but the ink on it as thick as before."""
    n = len(p.o)
    q = w / {sprout: .80, tadpole: 1.62}[kind]
    kind(p, 0, 0, q, 0, mood, False, flip, 1.0, .30)
    out = re.sub(r'stroke-width="[\d.]+"', 'vector-effect="non-scaling-stroke" stroke-width="2.3"', ''.join(p.o[n:]))
    del p.o[n:]
    p.oval(x, y - 1, w * .56, w * .10 + 2, '#0a2022', op=.5)
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">{out}</g>')


def seal(p, x, y, w, sy=.40, rot=0): thing(p, 'stamp_print', x, y, (280, 280), w / 530, rot, wide=0, sy=sy)


def trail(p, pts, c=CREAM, w=3.4, dash=9, gap=7):
    """A dashed way without a head: along it something flew."""
    ln = curve(pts, 24)
    at = [0]
    for a, b in zip(ln, ln[1:]): at.append(at[-1] + math.dist(a, b))
    q = 0
    while q < at[-1] - 2:
        d = [ln[i] for i in range(len(ln)) if q <= at[i] <= q + dash]
        if len(d) > 1:
            p.path(poly(d, False), 'none', w + 3.2)
            p.path(poly(d, False), 'none', w, c)
        q += dash + gap


def ring(p, x, y, r, a0, a1, w=8.5, line=2.6, c=('#f0b93c', '#b87a24', '#ffe08a')):
    """A piece of the closing ring, gold: from a0 to a1 degrees, both ends broken off."""
    n = 40
    P = lambda q, g: (x + q * math.cos(math.radians(g)), y + q * math.sin(math.radians(g)))
    g = [a0 + (a1 - a0) * i / n for i in range(n + 1)]
    out, in_ = [P(r + w / 2, v) for v in g], [P(r - w / 2, v) for v in g[::-1]]
    e = 360 * w / (2 * math.pi * r)
    p.solid(poly([*out, P(r + w * .10, a1 + e * .7), P(r, a1 - e * .1), *in_, P(r - w * .10, a0 - e * .7), P(r, a0 + e * .1)]), *c, line, 2.2, 1.2)


def ticks(p, x, y, r, angles, l=9, w=3.4):
    """Short cream strokes that stand off from something that has just woken up."""
    for a in angles:
        q = math.cos(math.radians(a)), math.sin(math.radians(a))
        d = f'M{x + r * q[0]:.1f} {y + r * q[1]:.1f}L{x + (r + l) * q[0]:.1f} {y + (r + l) * q[1]:.1f}'
        p.path(d, 'none', w + 3.2)
        p.path(d, 'none', w, CREAM)


def hare_1(p):
    """While his ears are up one single block is as good as three."""
    ground(p, 'hare', .2, .5)
    foot(p, 50, 187, 60)
    thing(p, 'hare_stands', 46, 188, of_hare(470, 1000), .2, line=8.4)
    ticks(p, 43, 69, 41, (-168, -90, -12))
    ticks(p, 43, 69, 47, (-140, -40))
    block(p, 'hare_1', 124, 113, 74, 4)
    arrow(p, [(151, 86), (166, 66), (191, 68), (205, 88)], 3, 6.5, 18)
    foot(p, 236, 180, 150)
    flat(p, tadpole, 184, 186, 84)
    flat(p, sprout, 286, 186, 56, flip=True)
    stamp(p, 234, 176, 142, 0, 0, 1.45, 40)


def hare_2(p):
    """Who lies there flat folds himself up and flies into another one."""
    ground(p, 'hare', .74, .5)
    seal(p, 66, 172, 118)
    flat(p, sprout, 66, 180, 84)
    trail(p, [(72, 152), (62, 108), (92, 66), (142, 62)])
    foot(p, 258, 187, 78)
    tadpole(p, 258, 188, 76, 9, 'hurt', False)
    burst(p, 232, 114, 27, 10)
    thing(p, 'plane_sprout', 186, 84, (160, 95), .29, 20)


def hare_3(p):
    """A ring broken while it was gold: he sits on that one's head."""
    ground(p, 'hare', .53, .5)
    foot(p, 172, 189, 150)
    ring(p, 158, 112, 80, 128, 268)
    ring(p, 176, 108, 80, -58, 82)
    fig(p, 'foe_thornback_boar', 176, 190, 98, 0, True, False, sx=1.03, sy=.95)
    p.oval(132.5, 143, 8, 8.6, '#ffe9a6', 2.4)
    p.oval(131, 139.5, 2.4, 2.8, INK)
    for x, y, q, a in ((182, 22, 8, 20), (200, 34, 6, 70), (172, 40, 5, 10), (232, 188, 7, 30)):
        p.solid(poly([(x + X, y + Y) for X, Y in (turn(u, v, a) for u, v in ((-q, q * .6), (0, -q), (q, q * .7)))]), '#f0b93c', '#b87a24', '#ffe08a', 2.0, 1.4, .8)
    stamp(p, 134, 124, 74, -9, 58)


def hare_4(p):
    """Two little hares leap along with him."""
    ground(p, 'hare', .5, .5)
    for x, y in ((104, 70), (206, 70), (13, 86), (292, 86)): dashes(p, x, y, 90, 2, 20, 9)
    stamp(p, 155, 138, 106, 0, 74)
    stamp(p, 56, 128, 58, -7, 40)
    stamp(p, 254, 128, 58, 7, 40)
    tadpole(p, 160, 189, 46, 0, 'startled', short=True)
    sprout(p, 60, 188, 48, 0, 'startled')
    sprout(p, 256, 188, 48, 0, 'startled')
    sprout(p, 110, 192, 34, 0, 'startled')
    sprout(p, 208, 192, 34, 0, 'startled')


# the mosquito: his pictures are kept like the hare's
JUICE = ('#c300ff', '#8a0fc0', '#e29bff')      # his colour: every way he has flown, the stripe of his straw
DRINK = ('#ab31dc', '#7413a6', '#d68af5')      # and what is in a glass, a little calmer


def of_mosquito(x, y):
    """A place in the frame he is drawn in, on his pictures here."""
    return (x + 240) * .6, (y + 330) * .6


def fencer(p, how, x, y, h, rot=0, at=(450, 560)):
    """He, `h` high from his crown to his soles, his chest at x, y."""
    thing(p, 'mosquito_' + how, x, y, of_mosquito(*at), h / 940 / .6, rot, line=8.4)


def flown(p, pts, w=5.5, sw=2.6):
    """The way he has flown: one stroke of his colour with hard corners, thin where it begins."""
    ln = [pts[0]]
    for a, b in zip(pts, pts[1:]): ln += [(a[0] + (b[0] - a[0]) * i / 12, a[1] + (b[1] - a[1]) * i / 12) for i in range(1, 13)]
    n = len(ln) - 1
    for q, c in ((w + sw, INK), (w, JUICE[0]), (w * .34, JUICE[2])):
        for i in range(n):
            t = .3 + .7 * (i + 1) / n
            p.path(f'M{ln[i][0]:.1f} {ln[i][1]:.1f}L{ln[i + 1][0]:.1f} {ln[i + 1][1]:.1f}', 'none', 2 * ((w * t + sw) if c == INK else q * t), c)


def bite(p, x, y, r, rot=0, sw=2.6):
    """The bump he leaves behind."""
    p.solid(f'M{-r} {r * .5}C{-r * 1.12} {-r * .5} {-r * .7} {-r * 1.1} 0 {-r * 1.1}C{r * .7} {-r * 1.1} {r * 1.12} {-r * .5} {r} {r * .5}C{r * .5} {r * .78} {-r * .5} {r * .78} {-r} {r * .5}Z', '#e8756d', '#b8433f', '#ffb8a6', sw, r * .3, r * .16,
            f'translate({x} {y}) rotate({rot})')


def member(p, pts, w, cols, sw=2.8):
    """An arm or a leg along the points, round at both ends; its lower left in the shade."""
    d = poly(curve(pts, 14), False)
    p.path(d, 'none', w + 2 * sw)
    p.path(d, 'none', w, cols[1])
    k = p.key()
    p.raw(f'<mask id="{k}" maskUnits="userSpaceOnUse" x="-400" y="-400" width="900" height="900"><path d="{d}" fill="none" stroke="#fff" stroke-width="{w}"/></mask><g mask="url(#{k})">')
    p.path(d, 'none', w, cols[0], tr=f'translate({w * .16:.2f} {-w * .16:.2f})')
    p.raw('</g>')


def scratching(p, x, y, h, rot=0):
    """A small green one that has been stung: the bump on its head, and its hind leg up there."""
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">')
    q = h / 900
    member(p, [(200 * q, -190 * q), (400 * q, -200 * q), (512 * q, -420 * q), (468 * q, -720 * q), (296 * q, -838 * q)], 100 * q, ('#7fa331', '#4c7432'))
    bite(p, 58 * q, -700 * q, 168 * q, 8)
    sprout(p, 0, 0, h, 0, 'hurt', False)
    p.raw(f'<g transform="translate({26 * q:.2f} {-96 * q:.2f})">')
    for a, b in ((-790, -14), (-735, -40), (-680, -26)): p.path(f'M{216 * q:.1f} {(a - 24) * q:.1f}L{(118 + b) * q:.1f} {(a + 14) * q:.1f}L{222 * q:.1f} {(a + 24) * q:.1f}Z', '#fff3d0', 2)
    p.solid(f'M{188 * q} {-730 * q}C{180 * q} {-830 * q} {270 * q} {-850 * q} {312 * q} {-800 * q}C{344 * q} {-730 * q} {306 * q} {-650 * q} {238 * q} {-652 * q}C{198 * q} {-660 * q} {190 * q} {-690 * q} {188 * q} {-730 * q}Z', '#4a4252', '#302a3a', '#6b6178', 2.7, 20 * q, 9 * q)
    p.raw('</g>')
    p.raw('</g>')


def dried(p, kind, x, y, h, rot=0, flip=False):
    """One he has emptied: folded up like a carton, two crosses for its eyes."""
    a, b, c = {sprout: ('#93a455', '#5b7038', '#b9c680'), tadpole: ('#8a72b8', '#594685', '#ad98d2')}[kind]
    foot(p, x, y - 1, h * 1.3)
    q = h / 100
    p.raw(f'<g transform="translate({x} {y}) rotate({rot}) scale({-q if flip else q:.4f} {q:.4f})">')
    s = 2.7 / q
    if kind is sprout:
        p.solid('M-14 -84C-22 -98 -44 -100 -58 -84C-46 -84 -40 -78 -36 -70C-28 -66 -18 -70 -10 -78Z', a, b, c, s, 5, 3)
        for d in ('M40 -70L62 -74L46 -56Z', 'M46 -38L70 -38L48 -24Z'): p.solid(d, '#d8b98a', '#a58258', None, s, 4)
    else:
        p.solid('M36 -20C58 -22 70 -6 98 -12C90 2 60 4 34 0Z', a, b, c, s, 5, 3)
        for d in ('M12 -86L26 -98L30 -78Z', 'M34 -70L52 -78L46 -56Z'): p.solid(d, b, mix(b, INK, .4), None, s, 4)
    p.solid('M-50 0L-33 -17L-54 -32L-31 -47L-47 -64L-22 -82L6 -88L34 -80L48 -64L33 -48L52 -31L35 -16L50 0Z', a, b, c, s, 9, 5)
    for d in ('M-33 -17L35 -16L51 -4L48 0H-48Z', 'M-31 -47L33 -48L50 -33L-52 -32Z'): p.path(d, mix(b, a, .35))
    for d in ('M-33 -17Q0 -11 35 -16', 'M-31 -47Q0 -41 33 -48'): p.path(d, 'none', 1.8 / q)
    for X in (-15, 15): p.path(f'M{X - 8} -72L{X + 8} -56M{X + 8} -72L{X - 8} -56', 'none', 3.4 / q)
    p.path('M-14 -30Q-4 -38 4 -31T20 -31', 'none', 3 / q)
    p.raw('</g>')


def bendy(p, ln, w, pitch=None, mouth=True, sw=2.6):
    """A paper straw along a line, `w` wide: its stripe runs round and round it."""
    pitch = pitch or w * 1.9
    at = [0]
    for a, b in zip(ln, ln[1:]): at.append(at[-1] + math.dist(a, b))

    def on(s, side):
        s = max(0, min(at[-1], s))
        i = max(1, next((k for k, v in enumerate(at) if v >= s), len(at) - 1))
        t = (s - at[i - 1]) / ((at[i] - at[i - 1]) or 1)
        (x0, y0), (x1, y1) = ln[i - 1], ln[i]
        L = math.dist((x0, y0), (x1, y1)) or 1
        return x0 + (x1 - x0) * t + (y1 - y0) / L * side, y0 + (y1 - y0) * t - (x1 - x0) / L * side
    d = poly(band(ln, lambda t: w / 2))
    p.path(d, '#fbf4ff')
    k = p.clip(d)
    p.raw(f'<g clip-path="url(#{k})">')
    s = -pitch
    while s < at[-1] + pitch:
        q = [on(s + (v + 1) * w * .32, v * w * .56) for v in (-1, 0, 1)] + [on(s + pitch * .5 + (v + 1) * w * .32, v * w * .56) for v in (1, 0, -1)]
        p.path(poly(q), JUICE[0])
        s += pitch
    p.path(poly([on(at[-1] * i / 24, -w * .22) for i in range(25)] + [on(at[-1] * i / 24, -w * .7) for i in range(24, -1, -1)]), '#3f0a63', op=.34)
    p.raw('</g>')
    p.path(d, 'none', sw)


def mosquito_1(p):
    """Whoever a single block has stung has to scratch himself, and the others stand behind him."""
    ground(p, 'mosquito', .34, .56)
    sprout(p, 286, 187, 50, 0, 'startled')
    tadpole(p, 218, 190, 52, 0, 'angry', short=True)
    foot(p, 98, 187, 104)
    scratching(p, 92, 188, 108, -6)
    ticks(p, 96, 88, 42, (-166, -140, -114), 10, 3)
    trail(p, [(116, 48), (134, 28), (160, 22), (184, 36)])
    fencer(p, 'darts', 228, 66, 86, -8)


def mosquito_2(p):
    """Two are empty, and he is at the next one already."""
    ground(p, 'mosquito', .66, .5)
    dried(p, sprout, 42, 184, 54, -5)
    dried(p, tadpole, 116, 190, 48, 4)
    flown(p, [(4, 58), (42, 138), (80, 66), (116, 144), (146, 104)])
    sprout(p, 272, 188, 80, 8, 'startled')
    fencer(p, 'darts', 149, 94, 98, 24)
    hit(p, 243, 131, 16)


def mosquito_3(p):
    """Its ring is gold, it slaps at him: into its own face, for he is no longer there."""
    ground(p, 'mosquito', .64, .5)
    ring(p, 206, 104, 92, 150, 254)
    ring(p, 214, 102, 92, -60, 62)
    slapped(p, 214, 189, 134)
    trail(p, [(150, 142), (130, 160), (102, 156), (82, 136)])
    fencer(p, 'away', 46, 92, 92, -14)


def mosquito_4(p):
    """Three straws in one glass, and a cross for everybody."""
    ground(p, 'mosquito', .5, .46)
    fencer(p, 'toasts', 139, 80, 92)
    fig(p, 'hero_stone_bare', 62, 197, 150, oval=80)
    fig(p, 'hero_fire_bare', 253, 197, 148, flip=True, oval=80)
    glass(p, 155, 193, 90)
    grip(p, 108, 122, 9.6, ('#aaa196', '#66656b', '#c9c2b6'))
    grip(p, 204, 136, 8.6, ('#a30c2b', '#6a0a1c', '#cc3550'), -1)
    for x, y in ((22, 24), (96, 24), (290, 24)): plus(p, x, y, 10)


def glass(p, x, y, h):
    """A great glass of it, three straws in it: one to each mouth. The middle of its foot at x, y."""
    q = h / 90
    P = lambda a, b: (x + a * q, y + b * q)
    for ln in ([P(-6, -30), P(-32, -100), P(-39, -109), P(-54, -104), P(-90, -85)], [P(8, -30), P(31, -84), P(37, -93), P(48, -89), P(71, -65)], [P(2, -30), P(20, -110), P(19, -120), P(13, -125), P(4, -125)]):
        bendy(p, curve(ln, 10), 8.6 * q)
    d = poly([P(-41, -82), P(41, -82), P(33, 0), P(-33, 0)])
    p.path(d, '#cfe0ee', op=.62)
    p.solid(poly([P(-39, -60), P(-19, -63), P(0, -59), P(19, -63), P(39, -60), P(33, -2), P(-33, -2)]), DRINK[0], DRINK[1], DRINK[2], 0, 7 * q, 0)
    for a, b, r in ((-16, -18, 4), (-6, -36, 3), (10, -13, 3), (15, -45, 2.4)): p.oval(*P(a, b), r * q, r * q, DRINK[2])
    p.path(poly([P(28, -74), P(34, -74), P(27.500, -10), P(22.500, -10)]), '#ffffff', op=.85)
    p.path(d, 'none', 3)


def grip(p, x, y, r, cols, way=1):
    """A fist from outside, laid on something that stands before it."""
    p.solid(f'M{-r} {-r * .7}Q{-r * .9} {-r * 1.05} {-r * .4} {-r * 1.02}L{r * .55} {-r * .96}Q{r * 1.05} {-r * .85} {r * 1.02} {-r * .3}L{r} {r * .5}Q{r * .9} {r} {r * .3} {r}L{-r * .5} {r * .98}Q{-r} {r * .9} {-r} {r * .4}Z', *cols, 2.7, r * .3, r * .16,
            f'translate({x} {y}) rotate({-6 * way})')
    for v in (-.42, .04, .48): p.path(f'M{x + way * r * .18:.1f} {y + r * v:.1f}h{way * r * .66:.1f}', 'none', 1.5)


def slapped(p, x, y, h):
    """The big mossy one with its own hand flat in its face: the arm comes round from the side he was on."""
    q = h / 800
    X = lambda a, b: (x + (a - 392) * q, y + (b - 797) * q)
    green = '#3f7a44', '#1d5a48'
    member(p, [X(150, 600), X(20, 600), X(-70, 540)], 118 * q, green)
    mossling(p, x, y, h)
    burst(p, *X(236, 330), 47, 9, HIT, seed=2)
    member(p, [X(-70, 540), X(-30, 440), X(150, 380)], 112 * q, green)
    a, b = X(226, 352)
    p.solid('M31 47C21 47 15.500 42 15 34L6.500 27.500C2.500 24.500 6 18.500 10.500 20.500L16.500 23.500L13.500 10.500C12.500 5 19.500 3 21.500 8L25 18.500L26 5.500C26.500 .5 33.700 .7 33.700 5.800L33.500 19L37.500 9C39.500 4.500 46 6.800 44.700 11.600L40.500 28C42 38 40 47 31 47Z',
            '#7d9a3c', '#4c7432', '#a9c36a', 2.9 / 1.3, 3.4, 1.8, f'translate({a:.1f} {b:.1f}) rotate(74) scale(1.3) translate(-29 -26)')


# the llama: everything of his is blue and white wool, and in the fight as big as here
KNIT = ('#3a5cff', '#2440c4', '#131f63')       # his blue, in the shade, its stitches
WOOLLY = ('#fff8ea', '#cfc6da', '#a79cc0')     # and his white
CAPS = {'hat': (96.4, (52, 106), (53, 26)), 'hat_big': (203, (116, 232), (118, 54))}      # in px of its picture: the brim's width, its lower middle, the bobble
# where his hat sits: the brim's lower middle and its width, how far it is turned. The two small ones in px of their drawing here (how high that is, where they stand), the big one on its kept picture.
WORN = {sprout: ((330, 372), 500, -8, 900, (390, 935)), tadpole: ((420, 236), 560, -7, 880, (640, 935))}
BIGS = {'mire_toad': ((779, 180), 450, 4)}


def of_llama(x, y):
    """A place in the frame he is drawn in, on his pictures here."""
    return (x + 240) * .6, (y + 340) * .6


def knitter(p, how, x, y, h, rot=0):
    """He, `h` high without his ears, the middle between his feet at x, y."""
    foot(p, x, y - 1, h * .42)
    thing(p, 'llama_' + how, x, y, of_llama(462, 1000), h / 1000 / .6, rot, line=8.4)


def runner(ln):
    """How long a line is, and what gives a spot of it: so far along, so far to its side."""
    at = [0]
    for a, b in zip(ln, ln[1:]): at.append(at[-1] + math.dist(a, b))

    def on(s, side):
        i = max(1, next((k for k, v in enumerate(at) if v >= s), len(at) - 1))
        (x0, y0), (x1, y1) = ln[i - 1], ln[i]
        L = math.dist((x0, y0), (x1, y1)) or 1
        t = (s - at[i - 1]) / L
        return x0 + (x1 - x0) * t - (y1 - y0) / L * side, y0 + (y1 - y0) * t + (x1 - x0) / L * side
    return at[-1], on


def yarn(p, pts, w=5.6, sw=2.3):
    """His thread along the points: two strands twisted round each other, one white, one blue."""
    ln = curve(pts, 16)
    long, on = runner(ln)
    n = max(2, round(long / (w * 1.5)))
    s = long / n
    p.path(poly(ln, False), 'none', w + 2 * sw)
    for i in range(n):
        q = [(-.30, .50), (-.12, .02), (.22, -.46), (.60, -.54), (1.26, -.50), (1.10, .04), (.76, .46), (.36, .54)]
        p.path(poly([on(s * (i + u), w * v) for u, v in q]), (KNIT if i % 2 else WOOLLY)[0], 1.5)


def hang(p, a, b, slack=14, r=7, w=5.6):
    """The thread from one bobble to the next, as it hangs; it comes out at their sides."""
    low = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + slack
    e = []
    for v in (a, b):
        d = math.dist(v, low) or 1
        e.append((v[0] + (low[0] - v[0]) / d * r, v[1] + (low[1] - v[1]) / d * r))
    yarn(p, [e[0], low, e[1]], w)


def hat(p, x, y, wide, rot=0, big=None):
    """One of his hats, the middle of its brim's lower edge at x, y. Gives back where its bobble is."""
    n = 'hat_big' if (wide > 52 if big is None else big) else 'hat'
    brim, foot_, knob = CAPS[n]
    k = wide / brim
    thing(p, n, x, y, foot_, k, rot, line=5.2)
    u, v = turn((knob[0] - foot_[0]) * k, (knob[1] - foot_[1]) * k, rot)
    return x + u, y + v


def worn(p, kind, x, y, h, rot=0, mood='angry', flip=False, low=0, **kw):
    """A small one with his hat on (`low`: how far it has slipped down, in heights of him). Gives back where the bobble is."""
    kind(p, x, y, h, rot, mood, flip=flip, **kw)
    (a, b), wide, t, tall, (ox, oy) = WORN[kind]
    q, m = h / tall, -1 if flip else 1
    u, v = turn((a - ox) * q * m, (b - oy) * q + low * h, rot)
    return hat(p, x + u, y + v, wide * q, rot + t * m)


def hatted(p, name, x, y, h, rot=0, low=0, oval=True):
    """The same for a big one: he looks to the left."""
    fig(p, 'foe_' + name, x, y, h, rot, True, oval)
    (a, b), wide, t = BIGS[name]
    w, q = Image.open(FROM / f'foe_{name}.webp').width, h / 800
    u, v = turn((w / 2 - a) * q, (b - 800) * q + low * h, rot)
    return hat(p, x + u, y + v, wide * q, rot - t)


MIDDLE = {sprout: ((390, 590), 335, 295, 900, (390, 935)), tadpole: ((560, 450), 470, 385, 880, (640, 935))}      # the round of a small one: its middle, how wide, how high


def nosed(p, kind, x, y, h, rot=-74, mood='hurt', sx=.88, sy=1.08, **kw):
    """A small one that has fallen flat on its nose, which is pressed on the ground at x, y: its tail stands up, its feet hang in the air."""
    (a, b), rx, ry, tall, (ox, oy) = MIDDLE[kind]
    q, g = h / tall, math.radians(rot)
    low = math.hypot(rx * sx * math.sin(g), ry * sy * math.cos(g)) * q
    u, v = turn((a - ox) * q * sx, (b - oy) * q * sy, rot)
    kind(p, x - u, y - low * .95 - v, h, rot, mood, False, sx=sx, sy=sy, **kw)


def llama_1(p):
    """The thread is drawn so tight that they all fall flat on their noses, and only their hats fly on."""
    ground(p, 'llama', .5, .42)
    at = (58, 66, -66), (156, 70, -84), (254, 66, -60)
    for x, h, a in at: foot(p, x + 6, 187, h * 1.5)
    for x, h, a in at: burst(p, x - 3, 176, 39, 11, HIT, .46, 2.6, seed=int(x))
    for x, h, a in at: nosed(p, tadpole, x, 185, h, a, short=True)
    for x, y, a in ((50, 88, -98), (152, 78, -90), (256, 86, -80)): dashes(p, x, y, a, 3, 12, 12)
    knobs = [hat(p, x, y, 50, a) for x, y, a in ((50, 70, -15), (152, 59, 5), (256, 68, 17))]
    hang(p, knobs[0], knobs[1], 0)
    hang(p, knobs[1], knobs[2], 0)


def llama_2(p):
    """Two threads from hat to hat: the second still holds when the first is torn."""
    ground(p, 'llama', .58, .5)
    b = hatted(p, 'mire_toad', 182, 190, 104)
    a, c = worn(p, tadpole, 52, 190, 56, short=True), worn(p, sprout, 278, 190, 58)
    for u, v in ((a, b), (b, c)):
        for slack in (2, 24): hang(p, u, v, slack, 8)


def wound(p, x, y, w, h, rot=0, n=5, seed=1):
    """Wool wound tight round something, `w` along it and `h` across: its strands by turns blue and white, one a little over the other. Its middle at x, y."""
    r = random.Random(seed)
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">')
    d = w / n
    edge = [(-w / 2 + d * i + d / 2, h / 2 * r.uniform(.94, 1.06)) for i in range(n)]
    for i, (X, H) in enumerate(edge):
        c = (KNIT if i % 2 else WOOLLY)
        p.solid(f'M{X - d * .62:.2f} {-H * .80:.2f}Q{X:.2f} {-H * 1.16:.2f} {X + d * .62:.2f} {-H * .84:.2f}Q{X + d * .98:.2f} 0 {X + d * .50:.2f} {H * .84:.2f}Q{X:.2f} {H * 1.16:.2f} {X - d * .70:.2f} {H * .80:.2f}Q{X - d * .20:.2f} 0 {X - d * .62:.2f} {-H * .80:.2f}Z',
                c[0], c[1], None, 2.4, d * .30, 0)
    p.raw('</g>')


def clew(p, x, y, r, rot=0):
    """His ball of wool, `r` its half width."""
    foot(p, x, y + r - 1, r * 2.1)
    thing(p, 'ball', x, y, (44, 44), r / 40, rot, line=5.2)


def llama_3(p):
    """Its ring was closing, and now it has wool round both its hands."""
    ground(p, 'llama', .58, .5)
    ring(p, 196, 100, 90, 160, 262)
    ring(p, 204, 98, 90, -72, 34)
    foot(p, 226, 188, 116)
    fig(p, 'foe_boar_tied', 202, 190, 158, oval=False)
    clew(p, 36, 168, 19, -20)
    yarn(p, [(146, 156), (122, 187), (92, 176), (72, 188), (50, 181)])
    wound(p, 157, 142, 36, 39, -28, 6)


def bites(t):
    """Over the raccoon's own head: its mouth torn wide open, teeth above and below."""
    t.part = 'head'
    t.lay(F.blob([(188, 178), (200, 226), (238, 268), (286, 288), (318, 280), (322, 258), (290, 246), (250, 214), (226, 176)]), F.PALE, shade=.4, drop=3)
    t.lay(F.blob([(206, 168, 1), (250, 180), (288, 174), (322, 156, 1), (330, 196), (322, 248), (306, 264), (258, 240), (226, 206)]), F.DARK, shade=0)
    t.lay(F.blob([(248, 222), (268, 204), (298, 214), (316, 240), (300, 256), (270, 244)]), 'b8485e', shade=.3)
    for x, y, l in ((232, 175, 15), (252, 178, 19), (273, 176, 19), (293, 171, 21), (312, 162, 18)): F.claw(t, x, y, 176, l, 16, F.CREAM)
    for x, y, a in ((254, 238, 28), (276, 251, 20), (298, 261, 12)): F.claw(t, x, y, a, 17, 15, F.CREAM)


BITER = {'near leg': (30, -6, -6), 'far leg': (-34, 10, -10), 'head': (-4, 16, 8), 'arm': (44, 0, 6), 'tail': (-14, 0, 0)}


def biter(t):
    """The raccoon at a run, its mouth wide open."""
    t.pose = BITER
    t.bend = lambda q: F.turned(q, 9, at=(200, 460))
    F.bandit(t)
    bites(t)


def llama_4(p):
    """Their hats have slipped over their eyes: one bites the empty air, another runs the wrong way."""
    ground(p, 'llama', .4, .5)
    x, y, k = 134, 187, .30
    foot(p, x - 2, y + 1, 92)
    stand(p, 'bramble_bandit', biter, (200, 470), x, y, k)
    # where the brim goes on its head, as that is turned and moved
    a, dx, dy = BITER['head']
    u, v = F.turned(F.turned(np.array([(212, 150)], float), a, at=(198, 204), to=(198 + dx, 204 + dy)), 9, at=(200, 460))[0]
    hat(p, x - (u - 200) * k, y + (v - 470) * k, 68, -a - 9 - 3)
    ticks(p, 66, 113, 15, (146, 180, 214), 10)
    foot(p, 262, 187, 40)
    puff(p, 216, 184, 9)
    puff(p, 232, 187, 6)
    worn(p, sprout, 262, 178, 62, 12, 'angry', True, .20, oval=False)
    dashes(p, 226, 150, 0, 3, 15, 13)


def shawl(p, pts, w=18, first=0, end=False, round_=False, sw=2.5):
    """His scarf along the points: broad stripes across it, white and blue by turns, a few stitches in each. `end`: with its fringes at the last point; `round_`: it goes
    round somebody there, so it gets narrower at both ends."""
    ln = curve(pts, 16)
    long, on = runner(ln)
    n = max(1, round(long / (w * .86)))
    s = long / n
    side = lambda q: [on(long * i / 32, q * w / 2 * (1 - .36 * abs(i / 16 - 1) ** 5 if round_ else 1)) for i in range(33)]
    if end:
        for i in range(5):
            q = -.80 + .40 * i
            a, b = on(long - 2, q * w / 2), on(long + w * (.62 if i % 2 else .74), q * w / 2 * 1.16)
            for c, u in ((INK, w * .19 + 2 * sw), (KNIT[0] if i % 2 else WOOLLY[0], w * .19)): p.path(poly([a, b], False), 'none', u, c)
    d = poly(side(-1) + side(1)[::-1])
    p.path(d, WOOLLY[0], 2 * sw)
    k = p.clip(d)
    p.raw(f'<g clip-path="url(#{k})">')
    for i in range(n):
        blue = (i + first) % 2
        c = KNIT if blue else WOOLLY
        a, b = s * i, s * (i + 1)
        # each stripe a little round, as wool is
        p.path(poly([on(a, -w), on(a - w * .07, 0), on(a, w), on(b, w), on(b - w * .07, 0), on(b, -w)]), c[0])
        p.path(poly([on(a, w * .22), on(a, w), on(b, w), on(b, w * .22)]), c[1])
        if i: p.path(poly([on(a, -w), on(a - w * .07, 0), on(a, w)], False), 'none', 1.3)
        for q in (-.27, .20):
            m = (a + b) / 2
            p.path(poly([on(m - s * .17, (q - .10) * w), on(m + s * .10, q * w), on(m - s * .17, (q + .10) * w)], False), 'none', 1.5, c[2])
    p.raw('</g>')
    p.path(d, 'none', sw)


# ---------------------------------------------------------------- the deeds, 352 x 214
def thunder(p):
    ground(p, 'stone', .5, .4)
    fig(p, 'hero_stone_thunder', 60, 204, 158)
    fig(p, 'foe_bramble_bandit', 236, 172, 92, 6, True)
    tadpole(p, 310, 124, 50, 10, 'hurt', False)
    sprout(p, 306, 200, 62, 10, 'hurt')
    wall(p, 118, 202, 2, 5, 27, 21, 7)
    bolt(p, [(158, 94), (220, 118)], 6)
    bolt(p, [(158, 94), (196, 48), (246, 44), (290, 96)], 7)
    bolt(p, [(166, 146), (216, 180), (282, 172)], 6)
    for x, y, r in ((218, 118, 15), (288, 98, 16), (282, 172, 16)): burst(p, x, y, r, 8, HIT, sw=2.4)
    burst(p, 158, 94, 15, 8, HIT, sw=2.4)


def pancakes(p):
    ground(p, 'stone', .68, .42)
    fig(p, 'hero_stone_pan', 62, 206, 160)
    fig(p, 'foe_thornback_boar', 270, 206, 112, 0, True)
    # the pile on his head, the lowest first; the last is still on its way
    for i, (x, small) in enumerate(((237, sprout), (231, tadpole), (240, sprout), (233, sprout))):
        small(p, x, 133 - 15 * i, 62 if small is sprout else 50, (-3, 4, 2, -5)[i], 'hurt', False, sx=1.25 if small is sprout else .95, sy=.36)
    arrow(p, [(130, 62), (156, 24), (204, 24), (229, 60)], 2, 6, 17)
    sprout(p, 170, 88, 54, -150, 'hurt', False)


def lantern(p):
    ground(p, 'fire', .55, .4, floor=152)
    fig(p, 'hero_fire_lantern', 70, 206, 170)
    for x, y, h in ((168, 170, 50), (214, 164, 58), (262, 170, 50)): flame(p, x, y, h, -4)
    sprout(p, 228, 172, 74, -12, 'hurt', False)
    tadpole(p, 306, 194, 66, -8)
    for x, y, h in ((154, 204, 56), (194, 208, 66), (236, 206, 58), (270, 210, 46)): flame(p, x, y, h, 3)
    for x, y, s in ((206, 96, 3), (252, 88, 2.4), (272, 112, 2.6), (186, 124, 2.4)): p.path(f'M{x} {y - s * 1.7}L{x + s} {y}L{x} {y + s * 1.7}L{x - s} {y}Z', '#e2802c', 1.6)


def crossbow(p):
    ground(p, 'ranger', .3, .52)
    y = 122
    fig(p, 'hero_ranger_crossbow', 70, 206, 160)
    p.path(poly([(150, y - 1.5), (326, y - 6), (326, y + 6), (150, y + 1.5)]), CREAM, 2.6)
    sprout(p, 178, 188, 96, 4, 'hurt')
    tadpole(p, 236, 178, 78, 6, 'hurt')
    sprout(p, 290, 188, 92, 6, 'hurt')
    for x, r in ((150, 17), (204, 17), (260, 17)): hit(p, x, y, r)
    burst(p, 316, y, 15, 7, HIT, sw=2.4)
    shaft(p, 350, y, 0, 40)


def hook(p):
    ground(p, 'ram', .68, .5)
    foot(p, 256, 204, 160)
    fig(p, 'hero_ram_bare', 66, 206, 166, -5)
    fig(p, 'foe_bramble_bandit', 292, 196, 104, 14, True, False)
    sprout(p, 206, 204, 66, -14, 'hurt', False)
    tadpole(p, 262, 206, 64, 6, 'hurt', False)
    sprout(p, 238, 144, 60, 16, 'hurt', False)
    chain(p, [(107, 103), (152, 74), (210, 62), (270, 74), (318, 96)], 10)
    # the hook goes round the last of them
    d = 'M312 84C334 88 344 112 338 140C332 166 306 172 292 156L286 166L280 140L304 142L298 149C308 158 322 150 325 134C328 116 322 104 306 100Z'
    p.solid(d, STEEL, STEELD, STEELL, 2.8, 3.4, 2)
    arrow(p, [(196, 32), (160, 26), (118, 36)], 5, 5, 20)


def rod(p):
    ground(p, 'frost', .72, .72)
    fig(p, 'hero_frost_rod', 66, 206, 164)
    burst(p, 250, 172, 78, 13, HOT, sq=.5)
    sprout(p, 180, 188, 62, -34, 'hurt', False)
    sprout(p, 318, 188, 62, 34, 'hurt', False, flip=True)
    tadpole(p, 246, 206, 50, 0, 'hurt', False, sx=1.2, sy=.55)
    for x in (206, 246, 286): dashes(p, x, 52 if x != 246 else 40, 90, 1, 22 if x != 246 else 30, 1)
    d = 'M139 57Q176 6 226 22Q248 30 250 60'
    mossling(p, 246, 174, 112, 172, False, True)
    p.path(d, 'none', 5)
    p.path(d, 'none', 2.2, '#ffffff')


def seeds(p):
    ground(p, 'thorn', .5, .45, floor=156)
    fig(p, 'hero_thorn_seeds', 58, 206, 166)
    tadpole(p, 304, 104, 64, 10, 'hurt', False)
    fig(p, 'foe_bramble_bandit', 304, 208, 108, 8, True)
    for x, y, h, w, c in ((186, 178, 90, 17, ('#cf8a3c', '#935628', '#e8bd78')), (138, 200, 86, 18, ('#b8506c', '#7c2e4e', '#d98a96')), (202, 209, 56, 14, ('#8f78b8', '#5c4888', '#b9a6d4'))):
        flower(p, x, y, h, c)
        p.solid(f'M{x - w} {y + 5}Q{x - w * .8} {y - 6} {x - w * .2} {y - 7}Q{x + w * .7} {y - 7} {x + w} {y + 5}Q{x} {y + 9} {x - w} {y + 5}Z', '#7a5438', '#523527', '#9c7350', 2.6, 3, 1.6)
    for x, y, a in ((236, 84, -4), (278, 80, -2), (205, 113, 4), (248, 119, 6), (246, 161, 0)): seed(p, x, y, a, 8.5)
    hit(p, 292, 76, 15)
    hit(p, 282, 128, 15)
    hit(p, 280, 164, 13)


def ram_storm(p):
    ground(p, 'ram', .62, .55)
    # the wind behind him
    for y, x0, x1, h in ((74, 46, 150, 7), (118, 8, 158, 13), (162, 30, 140, 8)):
        p.solid(f'M{x0} {y}L{x1} {y - h}V{y + h}Z', *SIGN, 2.8, 3, 2)
    foot(p, 166, 203, 130)
    for X, s in ((100, 19), (74, 12)): puff(p, X, 206, s)
    fig(p, 'foe_bramble_bandit', 312, 204, 104, 12, True)
    sprout(p, 236, 66, 60, 46, 'hurt', False)
    tadpole(p, 298, 86, 60, 30, 'hurt', False)
    burst(p, 246, 118, 42, 11)
    sprout(p, 262, 204, 64, 24, 'hurt')
    fig(p, 'hero_ram', 164, 210, 184, 15, oval=False)


def frost_all(p):
    ground(p, 'frost', .66, .5)
    fig(p, 'hero_frost', 70, 206, 168)
    foot(p, 250, 203, 190)
    fig(p, 'foe_bramble_bandit', 288, 186, 104, 0, True, False)
    fig(p, 'foe_mossling', 226, 184, 94, 0, False, False)
    sprout(p, 178, 196, 62, 0, 'angry', False)
    tadpole(p, 270, 200, 54, 0, 'angry', False)
    d = poly([(144, 196), (146, 136), (172, 108), (188, 68), (232, 54), (262, 62), (290, 48), (326, 76), (338, 130), (340, 198)])
    ice(p, d, .5, 3.2, ('M196 84L184 112', 'M208 82L194 118', 'M316 92L328 118', 'M306 88L322 126'), poly([(290, 48), (326, 76), (338, 130), (340, 198), (318, 198), (304, 110)]))
    for x, l, w, a in ((136, 46, 22, -120), (152, 66, 24, -100), (178, 30, 16, -80), (252, 36, 18, -98), (272, 24, 14, -72), (320, 34, 18, -104), (340, 62, 24, -80)): shard(p, x, 208, l, w, a, 2.6)


def bandage(p, x, y, w, rot):
    """Two strips of cloth over a wound."""
    p.raw(f'<g transform="translate({x} {y}) rotate({rot})">')
    for a in (28, -28): p.solid(f'M{-w} -4H{w}V4H{-w}Z', '#fff3dc', '#cdb89a', None, 2, 2, tr=f'rotate({a})')
    p.raw('</g>')


def thorn_heal(p):
    ground(p, 'thorn', .48, .5, floor=166, rx=.42, ry=.62)
    fig(p, 'hero_ranger', 64, 204, 132)
    fig(p, 'hero_stone', 296, 204, 132)
    burst(p, 214, 76, 36, 12, ('#7da341', '#c9d68a', '#f6f0cc'))
    fig(p, 'hero_thorn', 170, 210, 168)
    bandage(p, 56, 98, 13, 20)
    bandage(p, 276, 92, 13, -12)
    for x, y, s in ((28, 44, 13), (112, 44, 10), (262, 30, 11), (326, 46, 14), (120, 150, 9), (246, 146, 10)): plus(p, x, y, s, SIGN)


def pasted(p):
    """He has pasted his face on a big one, and its own are on it."""
    ground(p, 'hyena', .7, .48)
    foot(p, 246, 202, 150)
    fig(p, 'hero_hyena', 60, 206, 160)
    fig(p, 'foe_boar_reared', 244, 206, 152, oval=False)
    poster(p, 246, 116, 70, 20, True)
    hit(p, 212, 62, 17)
    hit(p, 304, 104, 17)
    sprout(p, 226, 52, 48, -14, 'angry', False)
    tadpole(p, 324, 98, 46, -30, 'angry', False, short=True)
    sprout(p, 322, 204, 50, 0, 'angry')


def boxed(p):
    """The box has sprung: his head on its spring, and all who fell for it fly."""
    ground(p, 'hyena', .7, .5)
    fig(p, 'hero_hyena_box', 58, 206, 158)
    foot(p, 238, 205, 130)
    fig(p, 'box_open', 240, 208, 88, oval=False)
    fig(p, 'box_spring', 238, 158, 88, 3, oval=False, sx=1.25, wide=2.2)
    fig(p, 'box_head', 246, 100, 84, 5, oval=False)
    for x, y, a in ((172, 96, -104), (314, 88, -76), (322, 176, -62)): dashes(p, x, y, a, 3, 20, 11)
    sprout(p, 164, 80, 56, -34, 'hurt', False)
    tadpole(p, 316, 62, 50, 24, 'hurt', False, short=True)
    sprout(p, 326, 154, 54, 40, 'hurt', False)


def sealed(p):
    """He rides down on the great stamp, two are flat already, and one more sees it coming."""
    ground(p, 'hare', .4, .5)
    seal(p, 300, 188, 92)
    flat(p, sprout, 88, 200, 78)
    flat(p, tadpole, 186, 205, 104)
    for x in (50, 222): dashes(p, x, 92, 85, 3, 30, 11)
    stamp(p, 138, 166, 146, -5, 88)
    sprout(p, 252, 178, 58, 0, 'startled')


def runaway(p):
    """The old bell with all those under it: a dozen little legs, and nobody sees where they run."""
    ground(p, 'hare', .34, .5)
    dashes(p, 128, 150, 4, 3, 26, 15)
    foot(p, 52, 206, 80)
    thing(p, 'hare_runs', 48, 204, of_hare(470, 1000), .225, 3, line=8.4)
    r, k = random.Random(3), .2
    foot(p, 206, 206, 130)
    p.raw('<g transform="translate(204 201) rotate(9)">')
    legs = [(180 * (i + .5) / 12, r.choice(('sprout', 'tadpole', 'brown')), r.uniform(-36, 36)) for i in range(12)]
    for g, c, a in sorted(legs, key=lambda q: math.sin(math.radians(q[0]))):
        thing(p, 'bell_leg_' + c, 282 * k * math.cos(math.radians(g)), (-150 + 44 * math.sin(math.radians(g))) * k, (31, 0), k, a, line=9, wide=2.2)
    thing(p, 'bell', 0, -100 * k, (320, 666), k)
    p.raw('</g>')
    hit(p, 276, 130, 22)
    sprout(p, 296, 96, 54, 34, 'hurt', False)
    tadpole(p, 268, 50, 38, -20, 'startled', False, short=True)
    tadpole(p, 316, 196, 50, 28, 'hurt', False, short=True)
    sprout(p, 332, 54, 32, 40, 'startled', False)


def frozen(p, kind, x, y, h, rot=0):
    """A small one in a block of ice."""
    foot(p, x, y - 1, h * 1.3)
    kind(p, x, y - h * .10, h * (.88 if kind is tadpole else 1), rot, 'hurt', False, **({'short': True} if kind is tadpole else {}))
    P = lambda u, v: (x + u * h * .70, y - v * h * 1.2)
    d = poly([P(-.94, 0), P(-1.04, .46), P(-.66, .74), P(-.56, 1.02), P(-.12, .94), P(.30, 1.12), P(.62, .84), P(1.02, .66), P(.94, 0)])
    p.path(d, '#8fd6f6', op=.6)
    p.path(poly([P(.30, 1.12), P(.62, .84), P(1.02, .66), P(.94, 0), P(.62, 0), P(.72, .48), P(.36, .74)]), '#e9f9ff', op=.75)
    p.path(poly([P(-.94, 0), P(-1.04, .46), P(-.66, .74), P(-.70, .40), P(-.60, 0)]), '#5fb0df', op=.55)
    for a, b in ((P(-.42, .80), P(-.14, .56)), (P(-.24, .86), P(-.06, .71))): p.path(poly([a, b], False), 'none', 3.2, '#ffffff')
    p.path(d, 'none', 2.8)


def zigzag(p):
    """One stroke through five who cannot hit back, and he at its end as if nothing had been."""
    ground(p, 'mosquito', .74, .46)
    frozen(p, sprout, 36, 206, 56)
    tadpole(p, 84, 104, 50, 24, 'hurt', False, short=True)
    frozen(p, tadpole, 128, 207, 48)
    sprout(p, 166, 100, 52, -26, 'hurt', False)
    sprout(p, 208, 206, 56, 8, 'hurt')
    at = [(38, 160), (84, 82), (128, 164), (170, 76), (206, 162)]
    flown(p, [(0, 72), *at, (236, 98)], 6)
    for x, y in at: hit(p, x, y, 12)
    fencer(p, 'hovers', 238, 98, 106)


def dry(p):
    """He sits on the biggest one's head and drinks: it is thin already, and he is round."""
    ground(p, 'mosquito', .52, .5)
    foot(p, 186, 208, 126)
    fig(p, 'foe_mossling_dry', 186, 211, 128, oval=False)
    bendy(p, curve([(207, 124), (206, 94), (203, 86), (196, 82), (181, 81)], 10), 8.6)
    p.oval(207, 124, 7.6, 3.2, '#17382f', 2.4)
    fencer(p, 'sits', 160, 92, 95)
    sprout(p, 54, 204, 56, 0, 'startled', flip=True)
    tadpole(p, 304, 206, 58, 0, 'startled', short=True)


def knitted(p):
    """One thread runs from bobble to bobble: the arrow strikes ONE of them, and they all jump."""
    ground(p, 'llama', .7, .5)
    knitter(p, 'chews', 48, 207, 142)
    at = (182, 186, tadpole, 56, -8, 'startled', .60), (252, 168, sprout, 60, 7, 'hurt', .84), (321, 186, tadpole, 56, 9, 'startled', .60)
    for x, y, kind, h, a, mood, big in at: p.oval(x - 2, 206, h * .44, 4.4, '#170d20', op=.5)
    for x, y, kind, h, a, mood, big in at: burst(p, x - 3, y - h * .46, h * big, 13, HIT, sw=2.4, seed=int(x))
    knobs = [worn(p, kind, x, y, h, a, mood, oval=False, **({'short': True} if kind is tadpole else {})) for x, y, kind, h, a, mood, big in at]
    for a, b in zip(knobs, knobs[1:] + [(386, 92)]): hang(p, a, b, 8)
    dashes(p, 166, 58, 47, 3, 17, 10)
    shaft(p, 233, 131, 47, 50, z=1.4)


def dragged(p):
    """Two are tied together with his long scarf: one leaps ahead, and the other comes along whether he likes it or not."""
    ground(p, 'llama', .62, .5)
    h = 150
    q = h / 800
    ram, fox = (100, 206, -17), (259, 186, 13)

    def on(who, wide, a, b):
        u, v = turn((a - wide / 2) * q, (b - 800) * q, who[2])
        return who[0] + u, who[1] + v
    R, X = (lambda a, b: on(ram, 698, a, b)), (lambda a, b: on(fox, 712, a, b))
    foot(p, 110, 206, 104)
    foot(p, 267, 206, 80)
    a = R(180, 566)
    shawl(p, [a, (a[0] - 22, a[1] + 11), (a[0] - 38, a[1] - 3), (a[0] - 42, a[1] - 22)], 17, 0, True)
    fig(p, 'hero_ram', *ram[:2], h, ram[2], oval=False)
    fig(p, 'hero_fire', *fox[:2], h, fox[2], oval=False)
    a, b = R(420, 580), X(280, 566)
    shawl(p, [a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 5), b], 18)
    shawl(p, [R(146, 556), R(178, 582), R(290, 602), R(404, 586), R(436, 560)], 21, 1, round_=True)
    shawl(p, [X(252, 540), X(284, 562), X(370, 578), X(452, 566), X(482, 546)], 20, 1, round_=True)
    for x, y, u, v in ((*R(288, 220), 7.4, 8.4), (*R(396, 222), 4.4, 7.6)):
        p.oval(x, y, u, v, '#ffe9a6', 2.4)
        p.oval(x + u * .2, y - v * .1, u * .28, v * .30, INK)
    for x, y, s in ((56, 203, 12), (40, 207, 7), (166, 207, 7)): puff(p, x, y, s)
    dashes(p, 196, 88, 0, 3, 20, 13)


# ---------------------------------------------------------------- three crowds: who is coming, 352 x 214
# The game's own monsters, drawn by climb_foes.py itself, but each in a pose of its own, and two Boars from another side. All is moved first and gets its lines
# after: so these are as wide as in the game, no two in a crowd are alike, and the light comes from the upper right whichever way somebody looks.
SLATE, BRICK, HOOF = ('2e3850', '435271', '5f7294', '8799b7'), ('6e2434', 'a8413f'), '2a2138'      # the Boar's colours there,
LEAVES = ('1b4238', '28563f', '3f6b3a', '7c9442')                                                  # and the giant's
CLOTH = {'mustard': F.COAT, 'ochre': ['684320', '9c6a2a', 'be8835', 'd3a24f'], 'olive': ['5f4920', '94732a', 'b69337', 'cdb054'], 'straw': ['735028', 'ad8036', 'd1a046', 'e3bd66']}
TALL = {'long_coat': 1006, 'thornback_boar': 512, 'thornheart': 492, 'bramble_bandit': 462}       # how high the game's picture of each is, in px of its drawing


class Posed:
    """A monster's table (climb_foes.py, Sheet) for one in a pose of its own. `pose`: a part turned about its joint, degrees, and how far it is moved; `bend`: what is
    done to all of it; `right`: he looks to the right."""

    def __init__(self, t, joints, right=False): self.t, self.joints, self.right, self.pose, self.bend = t, joints, right, {}, None

    part = property(lambda self: self.t.part, lambda self, v: setattr(self.t, 'part', v))

    def there(self, q):
        if isinstance(q, list): return [self.there(v) for v in q]
        q = np.asarray(q, float)[:, :2]
        if self.part in self.pose:
            a, dx, dy = self.pose[self.part]
            at = np.array(self.joints[self.part][1], float)
            q = F.turned(q, a, at=at, to=at + (dx, dy))
        if self.bend: q = self.bend(q)
        return q * (-1, 1) if self.right else q

    def lay(self, shape, colour, **kw): self.t.lay(self.there(shape), colour, **kw)

    def cover(self, shape): return self.t.cover(self.there(shape))


class Instead:
    """A table on which some parts are drawn anew: `new` says what draws a part, or None, where the game would have laid its own."""

    def __init__(self, t, new): self.t, self.new, self.done = t, new, set()

    part = property(lambda self: self.t.part, lambda self, v: setattr(self.t, 'part', v))

    def lay(self, shape, colour, **kw):
        n = self.part
        if n not in self.new: self.t.lay(shape, colour, **kw)
        elif self.new[n] and n not in self.done:
            self.done.add(n)
            self.new[n](self.t)

    def cover(self, shape): return self.t.cover(shape)


def stand(p, who, draw, at, x, y, k, field=(-280, -160, 960, 640), right=False):
    """One of them on the card: `draw` lays it on its table, whose point `at` then stands at x, y; `k`: units of the card to one px of the drawing. Without a shadow."""
    f, scale = F.FOES[who], (F.HIGH - 2 * F.PAD) / TALL[who]
    x0, y0, x1, y1 = (-field[2], field[1], -field[0], field[3]) if right else field

    def table(scale, part=None):
        t = F.Sheet((x0, y0, x1, y1), f['tall'], scale, only=part)
        draw(Posed(t, f['joints'], right))
        return t
    q = None
    for part in table(.1).parts:
        t = table(scale, part)
        if q is None: q = np.zeros((*t.a.shape, 4), np.float32)
        v, u = np.where(t.a > .004)
        s = np.s_[max(0, v.min() - 40):v.max() + 40, max(0, u.min() - 40):u.max() + 40]
        c, a = F.inkd(t.c[s], t.a[s], who, t.dark[s])
        v, on = np.dstack([c * a[..., None], a]), q[s]
        if part != 'body':      # the short hard shade it throws on what lies under it, as in the game
            on[..., :3] *= 1 - (np.roll(v[..., 3], (round(.0095 * F.HIGH), -round(.0076 * F.HIGH)), (0, 1)) * (1 - v[..., 3]) * .34)[..., None] * np.array([.835, .898, .71])
        on[:] = v + on * (1 - v[..., 3:])
    z = k * Z / scale
    im = Image.fromarray((np.clip(q, 0, 1) * 255 + .5).astype(np.uint8), 'RGBa').resize((round(q.shape[1] * z), round(q.shape[0] * z)), Image.LANCZOS).convert('RGBA')
    b, e = im.getbbox(), int(2.7 * Z + 8)
    X, Y = (x1 - at[0] * (-1 if right else 1)) * k - (b[0] - e) / Z, (at[1] - y0) * k - (b[1] - e) / Z
    im, f = rim(im, 2.7 * Z), io.BytesIO()
    im.save(f, 'PNG')
    p.raw(f'<image href="data:image/png;base64,{base64.b64encode(f.getvalue()).decode()}" x="{x - X:.2f}" y="{y - Y:.2f}" width="{im.width / Z}" height="{im.height / Z}"/>')


def eyes(kind):
    """Another look for one of the raccoons: his eyes shut, or wide open."""
    one = F.eye
    def shut(t, x, y, r, *a, **kw): t.lay(F.band([(x - r * .95, y - 2), (x, y + r * .42), (x + r * .95, y - 2)], [5, 9, 5]), F.DARK, shade=0)
    def wide(t, x, y, r, look=(0, 0), **kw): one(t, x, y, r * 1.16, (look[0] * .4, 0), pupil=.30)
    return {'shut': shut, 'wide': wide}[kind]


def stranger(t, near, far, lean, legs, tail, cloth='mustard', low='strain', middle='sour', top='smug', hat=(0, 0, 0), lifted=None, flare=50, bends=(0, 0)):
    """Three raccoons in one coat (climb_foes.py, long_coat), on their way. `near`, `far`: the sleeves, from the shoulder to the cuff (`bends`: the gloves in them);
    `lean`: how far they lean forward, by height; `legs`: hip, knee, heel and how the shoe is tilted, the far one first; `low`, `middle`, `top`: their faces, and after a
    blank their eyes; `hat`: how it sits askew, or `lifted`: where the far hand holds it; `flare`: how far the coat flies out behind them."""
    own = {n: getattr(F, n) for n in ('sleeve', 'bandit_tail', 'bandit_head', 'hat')}
    tower, faces, last = F.leaning(lean), {'strain': low, 'sour': middle, 'smug': top}, []

    def bend(q):
        q = tower(q)
        u, w = np.clip((q[:, 1] - 650) / 290, 0, 1.1), np.clip((390 - q[:, 0]) / 300, 0, 1.05)
        return q - np.stack([flare * u ** 1.5 * w, .34 * flare * u ** 2 * w], 1)

    def sleeves(t, *_):
        if lifted: own['hat'](F.put(t, lifted[2], (0, 0), lifted[:2], .92))
        own['sleeve'](t, far, [92, 88, 82, 88], 1, 36, 1.2, bends[1])
        last.append(lambda: own['sleeve'](t, near, [102, 98, 88, 96], 2, 40, 1.2, bends[0], True))      # his near arm lies before all of it
        return lambda: None

    def leg(t, x, y, c):
        hip, knee, heel, a = legs[c]
        t.t.lay(F.band([hip, knee, heel], [92, 74, 46]), F.KIN[c], shade=.4)
        t.t.lay(F.turned(F.blob([(-30, -14), (-6, -26), (30, -14), (54, 4), (56, 20, 1), (-32, 20, 1)]), a, to=heel), '5b4166', shade=.36, drop=2.4)

    def head(t, mood):
        mood, look = (*faces[mood].split(), None)[:2]
        with patch.object(F, 'eye', eyes(look) if look else F.eye): own['bandit_head'](t, mood)

    def topper(t):
        if not lifted: own['hat'](F.put(t, hat[0], (0, 0), hat[1:]))
    with patch.multiple(F, THREE=bend, COAT=CLOTH[cloth], coat_sleeves=sleeves, coat_foot=leg, bandit_head=head, hat=topper,
                        bandit_tail=lambda t, kin: own['bandit_tail'](F.put(t, tail, (178, 374), (178, 374)), kin)):
        F.long_coat(t)
        t.part = 'near sleeve'
        last[0]()


WALK = ((334, 900), (392, 962), (424, 1012), -16), ((286, 900), (238, 962), (176, 1000), 34)       # the far leg ahead, the near one behind
STEP = ((290, 900), (244, 958), (184, 990), 34), ((330, 900), (394, 966), (430, 1022), -14)        # and the other way round
RUN = ((338, 896), (424, 926), (478, 992), -24), ((286, 900), (226, 950), (126, 944), 62)          # the same, off the ground
RUSH = ((286, 896), (232, 940), (130, 962), 50), ((336, 900), (418, 938), (466, 1008), -20)
UP = (-200, 170), (270, 108), (540, 14), (830, 6), (1100, 0)
FAST = (-200, 250), (270, 168), (540, 46), (830, 12), (1100, 0)
COATS = {
    # both arms out before him, stuffed as they are
    'gropes': dict(near=[(212, 366), (300, 430), (410, 440), (500, 398)], far=[(428, 356), (500, 396), (566, 372), (612, 316)], bends=(16, 22), lean=UP, legs=STEP, tail=-10,
                   hat=(16, 14, 16), low='sour', middle='strain'),
    # good evening: his hat in one hand, the other one at his side
    'greets': dict(near=[(212, 366), (86, 424), (44, 520), (112, 594)], far=[(428, 356), (540, 330), (590, 220), (560, 110)], lifted=(520, 20, 24), lean=UP, legs=WALK, tail=16, cloth='straw', top='sour'),
    # he holds on to his hat, one hand in his pocket, and one of them is asleep
    'holds': dict(near=[(212, 366), (96, 330), (70, 210), (150, 130)], far=[(428, 356), (494, 430), (480, 540), (390, 610)], lean=((-200, 120), (270, 90), (540, 44), (830, -10), (1100, 0)), legs=WALK,
                  tail=24, cloth='olive', hat=(-16, -10, 6), middle='sour shut'),
    # wait for me
    'waves': dict(near=[(212, 366), (130, 460), (96, 580), (120, 690)], far=[(428, 356), (520, 284), (534, 184), (506, 84)], lean=((-200, 40), (270, 30), (540, -30), (830, 10), (1100, 0)), legs=STEP,
                  tail=-6, cloth='ochre', hat=(6, 0, 4)),
    # at a run now: at them with both hands
    'charges': dict(near=[(212, 366), (320, 410), (430, 416), (524, 376)], far=[(428, 356), (510, 352), (572, 320), (624, 272)], lean=FAST, legs=RUN, tail=-30, flare=120, hat=(20, 14, 14),
                    middle='strain wide'),
    # that way, says he too
    'leads': dict(near=[(212, 366), (104, 330), (52, 220), (84, 110)], far=[(428, 356), (524, 372), (604, 358), (678, 318)], lean=FAST, legs=RUN, tail=-36, flare=130, cloth='straw', hat=(8, 4, 8),
                  middle='strain wide'),
    # his hat first
    'hurries': dict(near=[(212, 366), (86, 330), (70, 210), (160, 128)], far=[(428, 356), (480, 430), (450, 530), (360, 590)], lean=((-200, 210), (270, 150), (540, 60), (830, 0), (1100, 0)), legs=RUSH,
                    tail=-24, flare=110, cloth='ochre', hat=(-12, -8, 8), low='sour wide'),
}


def coat(p, how, x, y, high, up=0):
    foot(p, x, y, .63 * high)
    stand(p, 'long_coat', lambda t: stranger(t, **COATS[how]), (305, 1016), x, y - up, high / 1000, (-260, -300, 1030, 1100))


def coats(p):
    """Raccoons in coats, one behind the other out of the wood, the last sun behind them: each of them a gentleman, as they see it."""
    ground(p, 'wood', .60, .42, rx=.38, ry=.62, far=.2)
    coat(p, 'waves', 308, 179, 90)
    coat(p, 'holds', 254, 189, 112)
    coat(p, 'greets', 183, 198, 129)
    coat(p, 'gropes', 104, 207, 152)


def calls(t):
    """The giant of leaves sends them: one arm out over their heads, a finger that says where to, his mouth wide open. All but his arms and his jaw is the game's own."""
    dark, green, light, pale = LEAVES

    def far(t):
        rnd = np.random.default_rng(9)
        F.claw(t, 312, 158, 20, 58, 28)
        F.claw(t, 366, 142, 24, 50, 26)
        t.lay([F.strip([(256, 214), (330, 196), (400, 172), (462, 148)], [92, 84, 74, 62]), F.oval(258, 214, 46, 46), F.oval(320, 242, 26, 24)] + F.fringe([(330, 226), (440, 184)], 3, 46, 34, 150), green, shade=.44, drop=4)
        t.lay(F.leafy(30, 46, 456, 150, 8, 32, 26, rnd, core=1), light, shade=.40, drop=2.6)
        # the paw: one finger out, the others and the thumb folded under it
        h = F.put(t, -12, (0, 0), (476, 142))
        F.claw(h, 122, -20, 90, 34, 19, 'e6cda2')
        h.lay(F.blob([(40, -36), (84, -36), (116, -32), (128, -20), (116, -7), (84, -4), (40, -2)]), pale, shade=.4, drop=2.4)
        h.lay(F.blob([(-14, -34), (24, -42), (58, -36), (72, -10), (66, 24), (34, 38), (-14, 32)]), pale, shade=.42, drop=3)
        for x, y, r, c in ((46, 38, 15, '6c843a'), (63, 24, 15, '5c7131'), (70, 5, 16, '6c843a')): h.lay(F.oval(x, y, r * 1.12, r * .92), c, shade=.5, drop=2.4)
        h.lay(F.blob([(2, 14), (24, 4), (48, 8), (58, 18), (46, 28), (12, 32)]), pale, shade=.5, drop=2.8)

    def near(t):
        rnd = np.random.default_rng(5)
        F.claw(t, 62, 206, -58, 52, 28)
        t.lay([F.strip([(104, 214), (44, 276), (50, 356)], [84, 80, 66]), F.oval(104, 214, 42, 42)] + F.fringe([(22, 262), (18, 340)], 2, 46, 32, 218), green, shade=.44, drop=4.2)
        t.lay(F.leafy(66, 54, 102, 214, 9, 50, 40, rnd, core=.84, jit=4), light, shade=.42, drop=3.4)
        t.lay(F.leafy(48, 27, 54, 362, 8, 33, 26, rnd, core=1, bare=56), light, shade=.40, drop=2.8)
        F.fist(t, 57, 388, 90, 62, pale, pale)
    t.pose = {'near leg': (0, -14, 9), 'far leg': (0, 8, -3)}
    F.thornheart(Instead(t, {'far arm': far, 'near arm': near}))
    # his own face once more, the jaw let down
    x = 236
    t.lay([F.blob([(x - 54, 110), (x - 38, 84), (x, 76), (x + 38, 84), (x + 54, 110), (x + 56, 160), (x + 46, 206), (x, 226), (x - 46, 206), (x - 56, 160)])] +
          [F.turned(F.leaf(l, 22, .04)[0], 180 + a, to=(x + dx, 200)) for dx, l, a in ((-40, 44, 18), (-21, 58, 8), (0, 66, 0), (21, 58, -8), (40, 44, -18))], pale, shade=.40, drop=3)
    x += 3
    t.lay(F.blob([(x - 32, 150), (x, 141), (x + 32, 150), (x + 41, 178), (x + 30, 206), (x, 214), (x - 30, 206), (x - 41, 178)]), F.DARK, shade=0)
    t.lay(F.blob([(x - 24, 202), (x - 14, 190), (x, 194), (x + 14, 190), (x + 24, 202), (x, 211)]), '8a2c35', shade=0)
    for dx, y, a, l, w in ((-25, 151, 180, 20, 13), (25, 151, 180, 20, 13), (-9, 147, 180, 12, 10), (9, 147, 180, 12, 10), (-24, 207, -6, 18, 12), (24, 207, 6, 18, 12)): F.claw(t, x + dx, y, a, l, w, F.CREAM)
    for dx, look in ((-23, .30), (23, .10)): F.eye(t, x + dx, 120, 17.5, (look, .12))
    t.lay(np.array([(x - 56, 88), (x - 28, 96), (x, 117), (x + 28, 96), (x + 56, 88), (x + 51, 107), (x + 26, 114), (x + 1, 133), (x - 26, 114), (x - 51, 107)]), dark, shade=.44)


def giant(p):
    """The giant calls, and his raccoons run where he points, small beside him."""
    ground(p, 'wood', .69, .42, rx=.37, ry=.66, far=.2)
    foot(p, 265, 203, 150)
    stand(p, 'thornheart', calls, (186, 492), 261, 203, .394, (-90, -60, 720, 540))
    dust = ('#b99c78', '#7d634c')
    coat(p, 'hurries', 189, 196, 78, 3)
    puff(p, 206, 197, 8, dust)
    coat(p, 'leads', 139, 201, 87, 3)
    puff(p, 159, 202, 9, dust)
    coat(p, 'charges', 77, 207, 95, 3)
    puff(p, 114, 209, 7, dust)
    puff(p, 101, 208, 11, dust)


def boar_leg(t, x, y, c, w=1.0, top=150):
    t.lay(F.blob([(x - 46 * w, y - top + 44), (x - 24 * w, y - top + 6), (x + 24 * w, y - top + 6), (x + 46 * w, y - top + 44), (x + 34 * w, y - 66), (x + 24, y - 24, 1), (x - 24, y - 24, 1), (x - 34 * w, y - 66)]), SLATE[c])
    t.lay(np.array([(x - 27, y - 30), (x + 27, y - 30), (x + 35, y), (x + 5, y), (x, y - 16), (x - 5, y), (x - 35, y)]), HOOF, shade=.36, drop=2)


def rage(t):
    """Over the Boar's own head: his brow down, his mouth open."""
    t.part = 'head'
    t.lay(F.blob([(598, 346, 1), (640, 350), (690, 350), (724, 352, 1), (716, 392), (680, 412), (636, 404)]), F.DARK, shade=0)
    t.lay(F.blob([(640, 396), (664, 384), (692, 388), (700, 400), (668, 412)]), '8a2c35', shade=0)
    for x, l in ((662, 17), (684, 14)): F.claw(t, x, 351, 180, l, 13, F.CREAM)
    t.lay(F.blob([(590, 366), (616, 392), (652, 404), (690, 402), (716, 386, 1), (712, 412), (676, 432), (630, 426), (592, 398)]), SLATE[3], shade=.4)
    F.horn(t, [(646, 402), (690, 372), (706, 322), (686, 254)], [44, 38, 26, 3], bands=0)
    t.lay(F.blob([(584, 184, 1), (600, 166), (634, 184), (664, 210), (678, 240, 1), (654, 236), (622, 222), (592, 210)]), SLATE[0], shade=.44)


def boar_runs(t):
    """At a full run, all four off the boards."""
    t.pose = {'near fore leg': (-30, 34, 22), 'far fore leg': (-52, 66, 26), 'near hind leg': (44, -6, -14), 'far hind leg': (62, -20, -8), 'head': (3, 10, -14), 'tail': (30, 0, 0)}
    t.bend = lambda q: F.turned(q, -8, at=(340, 300))
    F.boar(t)
    rage(t)


def boar_lowers(t):
    """His head down, one hoof scrapes."""
    t.pose = {'near fore leg': (-24, 8, -14), 'far fore leg': (14, 0, 0), 'near hind leg': (10, 0, 0), 'far hind leg': (-10, 0, 0), 'head': (13, 0, 14), 'tail': (-18, 0, 0)}
    F.boar(t)
    rage(t)


def boar_away(t):
    """Three quarters from behind: his rump is near, his own head beyond his shoulders, and one still sees snout, tusk and eye. (He stands on 474.)"""
    t.part = 'far fore leg'
    boar_leg(t, 352, 306, 0, .9, 150)
    t.part = 'head'
    head = Instead(F.Put(t, lambda q: F.turned((q - (560, 230)) * (.86, .96), -17, to=(458, 126))), dict.fromkeys(['body', *F.FOES['thornback_boar']['joints']]))
    del head.new['head']
    F.boar(head)
    rage(head)
    t.part = 'far hind leg'
    boar_leg(t, 112, 444, 0, 1.3, 206)
    t.part = 'body'
    # his far side, the ridge with its thorns, then the side one sees
    t.lay(F.blob([(66, 330), (66, 244), (96, 170), (160, 112), (256, 74), (356, 46), (440, 52), (494, 104), (506, 178), (478, 250), (410, 312), (330, 366), (240, 410), (150, 412), (90, 384)]), '384662')
    ridge = [(156, 268), (148, 204), (184, 146), (270, 104), (366, 70), (452, 66)]
    q = F.along(ridge)[0]
    d = np.gradient(q, axis=0)
    for n, l, c, off in ((8, 118, 0, 0), (7, 96, 1, .06)):
        thorns = []
        for u in ((i + .5) / n * .95 + off for i in range(n)):
            j, k = int(min(u, 1) * (len(q) - 1)), .66 + .42 * min(1, u * 1.15)
            thorns.append(F.turned(F.curve([(-32 * k, 26, 1), (-24 * k, -l * k * .38), (-14 * k, -l * k, 1), (14 * k, -l * k * .36), (32 * k, 26, 1)], 6), math.degrees(math.atan2(d[j][1], d[j][0])) * .42 - 12, to=q[j]))
        t.lay(thorns, BRICK[c], drop=3)
    t.lay(F.blob(ridge + [(494, 104), (506, 178), (478, 250), (410, 312), (330, 366), (250, 410), (190, 404), (160, 350)]), SLATE[1])
    t.lay(F.blob([(300, 384), (330, 340)] + F.tufts([(340, 336), (410, 290), (476, 214)], 4, 16, .2) + [(506, 178), (478, 250), (410, 312), (330, 366)]), SLATE[0], shade=0)
    t.lay(F.blob([(452, 66), (494, 104), (506, 178), (478, 250)] + F.tufts([(410, 306), (360, 274), (330, 208), (342, 142), (380, 78)], 6, 34, .30)), SLATE[2], drop=4)
    t.part = 'near fore leg'
    boar_leg(t, 456, 356, 2, 1.0, 180)
    t.part = 'near hind leg'
    boar_leg(t, 250, 474, 1, 1.46, 236)
    t.part = 'tail'
    t.lay(F.band([(160, 262), (128, 236), (98, 256), (104, 300)], [24, 15, 12, 9]), SLATE[1])
    t.lay([F.turned(F.leaf(60, 27, .1)[0], a, to=(104, 294)) for a in (160, 184, 206)], BRICK[1], shade=.40, drop=2.4)


def boar_comes(t):
    """Straight at us, his head low, one hoof in the air. (0 is his middle, he stands on 470.)"""
    t.joints = {'near fore leg': ('', (112, 300)), 'far fore leg': ('', (-112, 300)), 'head': ('', (0, 230))}
    t.pose = {'near fore leg': (-16, 6, -40), 'far fore leg': (8, -8, 4), 'head': (5, 6, 30)}
    t.part = 'body'
    boar_leg(t, -66, 420, 0, 1.0, 170)
    boar_leg(t, 84, 432, 0, 1.0, 170)
    for n, l, c, y0, wide in ((7, 138, 0, 92, 62), (6, 110, 1, 108, 52)):       # the thorns, seen along his back
        thorn = lambda l: F.curve([(-33, 26, 1), (-24, -l * .38), (-4, -l, 1), (20, -l * .36), (33, 26, 1)], 6)
        t.lay([F.turned(thorn(l * (1 - .28 * abs(u))), u * wide, to=(u * 132, y0 + 70 * u * u)) for u in ((i + .5) / n * 2 - 1 for i in range(n))], BRICK[c], drop=3)
    t.lay(F.blob([(-168, 320), (-172, 226), (-134, 140), (-66, 92), (0, 80), (66, 92), (134, 140), (172, 226), (168, 320), (112, 388), (0, 402), (-112, 388)]), SLATE[1])
    for part, s in (('far fore leg', -1), ('near fore leg', 1)):
        t.part = part
        boar_leg(t, s * 112, 470, 2, 1.18, 206)
    t.part = 'head'
    for s, a in ((-1, 6), (1, -2)):
        for d, c in (([(56, 168), (72, 112), (120, 76), (176, 42, 1), (168, 108), (128, 166)], SLATE[2]), ([(84, 158), (92, 118), (124, 92), (158, 66, 1), (150, 110), (120, 156)], BRICK[0])):
            t.lay(F.blob([(*F.turned(np.array([v[:2]], float) * (s, 1), a)[0], *v[2:]) for v in d]), c, shade=.44 if c == SLATE[2] else 0, drop=3.4)
    cheek = [(98, 128), (138, 190), (142, 264), (112, 330), (74, 378)]
    t.lay(F.blob([(-60, 112), (0, 104), (60, 112)] + F.tufts(cheek, 5, 34, .30) + [(40, 398), (0, 404), (-40, 398)] + F.tufts([(-x, y) for x, y in cheek[::-1]], 5, 34, .30)), SLATE[3], shade=.46, drop=4.4)
    t.lay(F.blob([(-34, 112), (0, 106), (34, 112), (24, 170), (16, 236), (-16, 236), (-24, 170)]), SLATE[2], shade=0)
    for s in (-1, 1):
        F.eye(t, s * 58, 214, 28, (-s * .22, .20), pupil=.46)
        t.lay(F.blob([(s * 112, 158, 1), (s * 84, 156), (s * 46, 182), (s * 14, 222, 1), (s * 30, 230), (s * 62, 212), (s * 100, 192)]), SLATE[0], shade=.44)
    # the open mouth under the snout, a chin below it
    t.lay(F.blob([(-74, 366), (-36, 376), (0, 372), (36, 376), (74, 366), (60, 410), (0, 430), (-60, 410)]), SLATE[3], shade=.4)
    t.lay(F.blob([(-54, 346), (0, 352), (54, 346), (46, 388), (0, 404), (-46, 388)]), F.DARK, shade=0)
    t.lay(F.blob([(-26, 390), (0, 376), (26, 390), (0, 401)]), '8a2c35', shade=0)
    t.lay(F.blob([(-48, 262), (0, 244), (48, 262), (66, 312), (50, 350), (0, 360), (-50, 350), (-66, 312)]), SLATE[2], shade=.40, drop=3)
    t.lay(F.oval(0, 306, 52, 38), '9c4450', shade=.44, drop=3)
    for s in (-1, 1): t.lay(F.turned(F.oval(0, 0, 9, 13), s * 10, to=(s * 18, 306)), '5a2234', shade=0)
    for s in (-1, 1): F.horn(t, [(s * 50, 398), (s * 92, 364), (s * 108, 308), (s * 86, 236)], [44, 38, 26, 3], bands=0)


def deck(p, cx, cy, rx, light, flat=.585, seed=4):
    """The round deck in the fen, seen from higher up (climb_ring.py): wedges of boards with beams between them, a round middle, four walks that lead to it and
    water all round. The pool of light with its hard edge lies on the boards here (`light`: how much of the deck it takes)."""
    r, ry = random.Random(seed), rx * flat
    on = lambda q, a, lift=0: (cx + rx * q * math.cos(a), cy + ry * q * math.sin(a) + lift)
    arc = lambda q, a, b, n=60, lift=0: [on(q, a + (b - a) * i / n, lift) for i in range(n + 1)]

    def cut(w, h, y, n):
        """A ring cut by hand, not turned."""
        q = [(cx + w * q * math.cos(2 * math.pi * i / n), y + h * q * math.sin(2 * math.pi * i / n)) for i, q in enumerate(r.uniform(.955, 1.045) for _ in range(n))]
        return poly(curve(q[-2:] + q + q[:2], 8)[16:8 * n + 16])
    (lit, dark), (water, deep, sheen), pi = BOARDS, WET, math.pi
    joint, post, edge = mix(dark, INK, .5), mix(dark, INK, .35), mix(dark, INK, .62)
    p.raw(f'<rect width="{p.w}" height="{p.h}" fill="{deep}"/>')
    p.path(cut(rx * 1.26, ry * 1.42, cy + 10, 13), water)
    for q, lift in ((1.10, 13), (1.20, 15), (1.33, 17)):        # rings on the water, broken here and there
        a = r.uniform(0, 1)
        while a < 2 * pi:
            b = a + r.uniform(.25, .7)
            p.path(poly(arc(q, a, b, 10, lift), False), 'none', 1.6, sheen)
            a = b + r.uniform(.2, .6)

    def stands(x, y): p.solid(f'M{x - 3:.1f} {y:.1f}h6V{y + 17:.1f}h-6Z', post, edge, None, 1.6, 1.6)

    def walk(y0, y1, w0, w1):
        """One towards us, or away: it lies on what is there already."""
        p.path(poly([(cx - w0, y0), (cx + w0, y0), (cx + w1, y1), (cx - w1, y1)]), dark, 2.4)
        y = y0 + 6
        while y < y1:
            w = w0 + (w1 - w0) * (y - y0) / (y1 - y0)
            p.path(f'M{cx - w:.1f} {y:.1f}H{cx + w:.1f}', 'none', 1.3, joint)
            y += w * .36
    up, long = cy - .115 * rx, .215 * rx
    for x0, x1 in ((-6, cx - rx * .9), (cx + rx * .9, p.w + 6)):
        for i in range(3): stands(x0 + (x1 - x0) * (i + .5) / 3, up + long)
        p.path(f'M{x0} {up + long}H{x1}v6H{x0}Z', edge, 2.4)
        p.path(f'M{x0} {up}H{x1}v{long}H{x0}Z', dark, 2.4)
        for i in range(4):
            y = up + long * i / 4
            if i: p.path(f'M{x0} {y:.1f}H{x1}', 'none', 1.3, joint)
            p.path(f'M{r.uniform(x0 + 6, x1 - 6):.1f} {y:.1f}v{long / 4:.1f}', 'none', 1.3, joint)
    walk(-5, cy - ry * .97, .115 * rx, .125 * rx)
    p.path(poly(arc(1, 0, pi, lift=20) + arc(1, pi, 0, lift=4)), mix(deep, INK, .45))       # its shadow on the water, its posts, its edge
    for i in range(9): stands(*on(.985, pi * (i + .5) / 9))
    p.path(poly(arc(1, 0, pi, lift=8) + arc(1, pi, 0)), edge, 2.4)

    def planks(tone, c):
        """All that lies on top; drawn twice, as it is in the shade and as it is in the light."""
        r, n, rows = random.Random(seed + 1), 9, (.36, .475, .59, .705, .82, .925)
        p.path(poly(arc(1, 0, 2 * pi)), tone)
        beams = [(i + r.uniform(.2, .5)) / n * 2 * pi for i in range(n)]
        for a, b in zip(beams, beams[1:] + [beams[0] + 2 * pi]):
            half = (b - a) / 2
            bent = lambda q: [on(q * (.4 + .6 * math.cos(half) / math.cos(half * v)), a + half * (1 + v)) for v in (j / 4 - 1 for j in range(9))]        # a board is straighter than its ring
            for j, (q0, q1) in enumerate(zip(rows, rows[1:])):
                if r.random() < .34: p.path(poly(bent(q0) + bent(q1)[::-1]), mix(tone, r.choice((INK, CREAM)), .07))
                if j: p.path(poly(bent(q0), False), 'none', 1.3, c)
                if j > 1 and r.random() < .5:
                    g = a + 2 * half * r.uniform(.3, .7)
                    p.path(poly([on(q0 * .985, g), on(q1 * .985, g)], False), 'none', 1.3, c)
        for a in beams:
            (x0, y0), (x1, y1), dx, dy = on(.34, a), on(.93, a), -math.sin(a) * 2.6, math.cos(a) * 2.6 * flat
            p.path(poly([(x0 + dx, y0 + dy), (x1 + dx, y1 + dy), (x1 - dx, y1 - dy), (x0 - dx, y0 - dy)]), mix(tone, INK, .13), 1.2, c)
        for q in (.925, .36, .30): p.path(poly(arc(q, 0, 2 * pi)), tone if q == .36 else 'none', 1.4, c)
        for i in range(8):
            a = (i + r.uniform(.2, .8)) / 4 * pi
            p.path(poly([on(.925, a), on(1, a)], False), 'none', 1.3, c)
        p.raw(f'<g clip-path="url(#{p.clip(poly(arc(.30, 0, 2 * pi)))})">')
        for i in range(-3, 4): p.path(poly([(cx + x * rx, cy + y * ry) for x, y in (turn(-.4, i * .088, -17), turn(.4, i * .088, -17))], False), 'none', 1.2, c)
        p.raw('</g>')
    planks(dark, joint)
    p.raw(f'<g clip-path="url(#{p.clip(cut(rx * light, ry * light * 1.04, cy, 11))})">')
    planks(lit, mix(lit, INK, .42))
    p.raw('</g>')
    p.path(poly(arc(1, 0, 2 * pi)), 'none', 2.6)
    walk(cy + ry * .985, p.h + 6, .15 * rx, .19 * rx)


def rushes(p, x, y, h, seed):
    """Reeds in the water, and bulrushes among them."""
    r = random.Random(seed)
    p.oval(x, y, h * .32, h * .055, WET[2])
    for i in range(-3, 4):
        l, w, a = h * r.uniform(.55, .92), h * .075, i * 7 + r.uniform(-4, 4)
        p.path(f'M{-w:.1f} 0Q{-w * .8:.1f} {-l * .6:.1f} {l * i * .07:.1f} {-l:.1f}Q{w:.1f} {-l * .5:.1f} {w:.1f} 0Z', r.choice(('#2f5b4c', '#3d6f58')), 1.5, tr=f'translate({x + i * h * .06:.1f} {y}) rotate({a:.0f})')
    for i in r.sample((-1, 0, 1), r.choice((2, 3))):
        l, w, q = h * r.uniform(.62, .86), h * .042, f'translate({x + i * h * .13:.1f} {y - h * .3:.1f}) rotate({i * 7 + r.uniform(-4, 4):.0f})'
        p.path(f'M0 0V{-l:.1f}', 'none', 1.6, tr=q)
        p.solid(f'M{-w:.1f} {-l + h * .2:.1f}V{-l:.1f}Q0 {-l - h * .05:.1f} {w:.1f} {-l:.1f}V{-l + h * .2:.1f}Z', '#8a5a41', '#5f3b2f', None, 1.5, 1, tr=q)


def lily(p, x, y, w, a):
    """A leaf that lies on the water, a wedge cut out of it."""
    p.raw(f'<g transform="translate({x} {y}) scale(1 .52)">')
    p.solid(poly([(0, 0)] + [turn(w / 2, 0, g) for g in range(a + 16, a + 346, 15)]), '#3f7359', '#2c5446', None, 1.6, w * .05)
    p.raw('</g>')


def boars(p):
    """Boars from all sides: the lit middle of the deck is empty, and everybody on it is on the way there."""
    deck(p, 176, 108, 150, .43)
    rushes(p, 27, 60, 46, 3)
    rushes(p, 328, 42, 27, 8)
    for x, y, w, a in ((298, 22, 17, 20), (24, 186, 22, 330), (46, 200, 15, 150), (9, 203, 13, 60), (330, 190, 22, 200), (311, 205, 15, 90)): lily(p, x, y, w, a)

    def boar(draw, at, x, y, k, shade, up=0, right=False):
        foot(p, x, y, shade)
        stand(p, 'thornback_boar', draw, at, x, y - up, k, right=right)

    def small(x, y, h, rot, up=0, right=False):
        foot(p, x, y - 1, h * 1.1 * (1 - up / 60))
        p.sun = -1 if right else 1
        tadpole(p, x, y - up, h, rot, oval=False, flip=right, wide=2.5)
        p.sun = 1
    boar(boar_comes, (0, 466), 192, 76, .112, 44)
    small(122, 66, 28, 24, 13, True)
    small(247, 70, 31, -6)
    boar(boar_runs, (340, 470), 75, 126, .136, 78, 6, True)
    boar(boar_lowers, (340, 470), 279, 133, .150, 86)
    small(72, 164, 36, -12, 2, True)
    boar(boar_away, (250, 440), 138, 184, .160, 82, right=True)
    small(266, 169, 33, 20, 7)
    small(222, 187, 38, 8)


# ---------------------------------------------------------------- the two pages, 1280 x 720
def boards(p, seed=2):
    """The table from above: dark quiet planks. Their grain is nearly gone; the joints, one long crack and a few nails say what it is."""
    r = random.Random(seed)
    hs = [0, 104, 214, 306, 424, 522, 634, 720]
    for i, (a, b) in enumerate(zip(hs, hs[1:])):
        c = ('#2b2019', '#2f231b', '#291e18', '#2d211a')[(i + seed) % 4]
        p.raw(f'<rect x="0" y="{a}" width="1280" height="{b - a}" fill="{c}"/>')
        knots = [(r.uniform(880, 1230), r.uniform(a + 34, b - 30))] if i % 2 else []
        for _ in range(9):
            l, x, y = r.uniform(120, 380), r.uniform(-60, 1240), r.uniform(a + 14, b - 14)
            # the grain runs round a knot, never through it
            if any(abs(y - ky) < 15 and x - 20 < kx < x + l + 20 for kx, ky in knots): continue
            p.path(f'M{x:.1f} {y:.1f}q{l * .3:.1f} {r.uniform(-3, 3):.1f} {l * .55:.1f} 0t{l * .45:.1f} 0', 'none', r.choice((1.2, 1.2, 1.8)), '#231914')
        for x, y in knots:
            p.oval(x, y, 18, 7.5, 'none', 1.2, '#231914')
            p.oval(x, y, 9, 3.6, '#211713')
        X = r.uniform(880, 1240) if i % 2 else r.uniform(60, 840)
        p.path(f'M{X:.1f} {a}V{b}', 'none', 3, '#1d1510')
        for x in (X - 14, X + 14):
            for y in (a + 20, b - 20):
                p.oval(x, y, 3.4, 3.4, '#1d1510')
                p.oval(x + .6, y - .7, 1.7, 1.7, '#57483f')
        p.path(f'M0 {b}H1280', 'none', 4.5, '#1d1510')
        p.path(f'M0 {b + 3}H1280', 'none', 1, '#382a21')
    p.path('M1280 566q-60 -7 -112 1t-86 -3l-40 4', 'none', 2, '#1d1510')


def edge(x0, y0, x1, y1, r, step, amp, corner=8):
    """A sheet's outline that swims a little."""
    pts = []
    def run(ax, ay, bx, by):
        L = math.hypot(bx - ax, by - ay)
        n = max(2, int(L / step))
        for i in range(n):
            t = (i + (r.uniform(-.25, .25) if i else 0)) / n
            o = r.uniform(-amp, amp) if i else 0
            pts.append((ax + (bx - ax) * t + (o if ax == bx else 0), ay + (by - ay) * t + (o if ay == by else 0)))
    run(x0, y0, x1, y0); run(x1, y0, x1, y1); run(x1, y1, x0, y1); run(x0, y1, x0, y0)
    return pts


def under(p, pts, d=9):
    """The hard shade a sheet throws to the lower left."""
    p.path(poly([(x - d, y + d) for x, y in pts]), '#0f0a0c', op=.6)


def shop_table(p):
    """One heavy cloth on the planks, a single woven line of bronze along its edge. Nine cards of 148 x 246 lie on it, five above (their left edges at
    40, 200, 360, 520 and 680, top 92) and four below in the middle (120, 280, 440, 600, top 392): the cloth is sewn from pieces as wide as a card and its
    gap, so every seam runs between two cards."""
    boards(p, 2)
    r = random.Random(11)
    x0, y0, x1, y1 = 14, 62, 852, 704
    F = 45      # the lower right corner is turned over: just clear of the last card
    e = edge(x0, y0, x1, y1, r, 92, 2.6)
    k = next(i for i, q in enumerate(e) if q[1] > y1 - F - 40 and q[0] > x1 - 9)
    e = [q for q in e if not (q[0] > x1 - F - 14 and q[1] > y1 - F - 40)]
    e[k:k] = [(x1, y1 - F), (x1 - F, y1)]
    under(p, e, 9)
    p.path(poly(e), '#2c4358')
    c = p.clip(poly(e))
    p.raw(f'<g clip-path="url(#{c})">')
    # its seams lie in the gaps between the cards, below the words under the upper row; small stitches on them
    def seam(x0_, y0_, x1_, y1_, b):
        along = x1_ - x0_ > y1_ - y0_
        mx, my = (x0_ + x1_) / 2, (y0_ + y1_) / 2
        for o, w, c_ in ((0, 5, '#273c50'), (3.4, 1.6, '#365067')):
            X, Y = (0, -o) if along else (o, 0)
            p.path(f'M{x0_ + X} {y0_ + Y}Q{mx + X + (0 if along else b)} {my + Y + (b if along else 0)} {x1_ + X} {y1_ + Y}', 'none', w, c_, cap='butt')
        n = int((x1_ - x0_ if along else y1_ - y0_) / 16)
        d = ''
        for i in range(1, n):
            t = i / n
            q = 2 * t * (1 - t) * b
            X, Y = x0_ + (x1_ - x0_) * t + (0 if along else q), y0_ + (y1_ - y0_) * t + (q if along else 0)
            d += f'M{X:.1f} {Y - 3:.1f}v6' if along else f'M{X - 3:.1f} {Y:.1f}h6'
        p.path(d, 'none', 1.3, '#1f3143')
    for i, x in enumerate((194, 354, 514, 674)): seam(x, 50, x, 384, (2.5, -2, 2, -2.5)[i])
    for i, x in enumerate((114, 274, 434, 594, 754)): seam(x, 384, x, 716, (-2, 2, -2.5, 2, -2)[i])
    seam(4, 384, 864, 384, 2.5)
    # the weave, only here and there
    for _ in range(170):
        x, y = r.uniform(30, 840), r.uniform(74, 694)
        if r.random() < .5: p.path(f'M{x:.1f} {y:.1f}h{r.uniform(7, 16):.1f}', 'none', 1.2, '#314a60')
        else: p.path(f'M{x:.1f} {y:.1f}v{r.uniform(6, 13):.1f}', 'none', 1.2, '#283d51')
    # the hem: its shade side, its lit side, small stitches
    p.path(poly([(x0 - 6, y0), (x0 + 5, y0), (x0 + 5, y1 - 5), (x1, y1 - 5), (x1, y1 + 8), (x0 - 6, y1 + 8)]), '#1f3143')
    p.path(f'M{x0} {y0 + 3}H{x1 - 3}V{y1}', 'none', 3, '#456079')
    # the woven line: a cord of bronze, thread by thread
    X0, Y0, X1, Y1 = x0 + 13, y0 + 11, x1 - 13, y1 - 11
    g = 27      # and across the turned corner it follows the fold
    line = [(X0, Y0), (X1, Y0), (X1, Y1 - g), (X1 - g, Y1), (X0, Y1)]
    p.path(poly(line), 'none', 6.4, '#1f3143')
    p.path(poly(line), 'none', 3.8, '#a8794a')
    for (ax, ay), (bx, by) in zip(line, line[1:] + line[:1]):
        L = math.dist((ax, ay), (bx, by))
        ux, uy = (bx - ax) / L, (by - ay) / L
        d = ''
        for i in range(1, int(L / 7)):
            q = i * 7
            d += f'M{ax + ux * (q - 1.6) + uy * 1.9:.1f} {ay + uy * (q - 1.6) - ux * 1.9:.1f}L{ax + ux * (q + 1.6) - uy * 1.9:.1f} {ay + uy * (q + 1.6) + ux * 1.9:.1f}'
        p.path(d, 'none', 1.3, '#6b4a30')
    p.raw('</g>')
    p.path(poly(e), 'none', 3)
    # the corner turned over: its paler back
    a, b, t = (x1, y1 - F), (x1 - F, y1), (x1 - F + 2, y1 - F + 3)
    p.path(poly([(a[0] - 2, a[1] - 1), (t[0] - 6, t[1] + 1), (b[0] - 1, b[1] - 3), (b[0] + 4, b[1] - 6)]), '#1a2937')
    p.solid(f'M{a[0]} {a[1]}Q{x1 - 22} {y1 - F - 3} {t[0]} {t[1]}Q{x1 - F - 3} {y1 - 20} {b[0]} {b[1]}Q{x1 - 25} {y1 - 24} {a[0]} {a[1]}Z', '#56718a', '#3d566c', '#7690a6', 2.8, 4, 1.8)


def heroes_table(p):
    """The same table, and on it a cloth wide enough for all heroes (2026-12-27), dark as slate, not as blue as the shop's: two rows of cards lie on it, sorted by their kinds (RoadHeroesPage.cs), so nothing here follows a card's edge:
    how many there are of a kind changes. Along the foot the bare planks, for the three who fight and the banner."""
    boards(p, 4)
    r = random.Random(29)
    x0, y0, x1, y1 = 10, 58, 1270, 605
    e = edge(x0, y0, x1, y1, r, 96, 2.4)
    under(p, e, 9)
    p.path(poly(e), '#2b3747')
    c = p.clip(poly(e))
    p.raw(f'<g clip-path="url(#{c})">')
    # two long folds it was laid in, hardly to be seen
    for x, b in ((264, 2), (1011, -2)):
        for o, w, ink in ((0, 6, '#263140'), (4.2, 1.6, '#354356')): p.path(f'M{x + o} {y0 - 6}Q{x + o + b} {(y0 + y1) / 2} {x + o} {y1 + 6}', 'none', w, ink, cap='butt')
    # the weave, only here and there
    for _ in range(260):
        x, y = r.uniform(30, 1250), r.uniform(72, 600)
        if r.random() < .5: p.path(f'M{x:.1f} {y:.1f}h{r.uniform(7, 16):.1f}', 'none', 1.2, '#323f51')
        else: p.path(f'M{x:.1f} {y:.1f}v{r.uniform(6, 13):.1f}', 'none', 1.2, '#26313f')
    # the hem: its shade side and its lit side
    p.path(poly([(x0 - 6, y0), (x0 + 4, y0), (x0 + 4, y1 - 4), (x1, y1 - 4), (x1, y1 + 8), (x0 - 6, y1 + 8)]), '#1e2733')
    p.path(f'M{x0} {y0 + 3}H{x1 - 3}V{y1}', 'none', 3, '#47586d')
    p.raw('</g>')
    p.path(poly(e), 'none', 3)


# the map's inks (outline, thin line, wood) and the middle of its ten places: RoadFightsPage.cs sets its heads on them
SEP, SEPL, SEPT = '#4a3323', '#8a6a48', '#5f4732'
PLACES = [(92, 492), (174, 322), (246, 470), (323, 300), (400, 484), (477, 312), (554, 492), (631, 304), (708, 470), (780, 318)]


def map_table(p):
    """An old map on the same table, drawn in brown ink with thin washes: town, wood, river, fen, and the way through the ten places."""
    boards(p, 7)
    r = random.Random(23)
    x0, y0, x1, y1 = 14, 62, 852, 704
    at = PLACES
    big = lambda i: i in (4, 9)
    PAPER = '#dccaa0'
    # the sheet, torn here and there
    e = edge(x0, y0, x1, y1, r, 38, 2.8)
    tears = [((300, y0), 11, 7), ((x1, 236), 13, 8), ((x1, 560), 17, 7), ((588, y1), 14, 8), ((x0, 590), 11, 7)]
    out = []
    for q, nx in zip(e, e[1:] + e[:1]):
        out.append(q)
        for (tx, ty), dp, wd in tears:
            top, bot, lef, rig = ty == y0, ty == y1, tx == x0, tx == x1
            if (top or bot) and abs(q[1] - ty) < 6 and abs(nx[1] - ty) < 6 and min(q[0], nx[0]) < tx <= max(q[0], nx[0]):
                v = 1 if nx[0] > q[0] else -1
                z = dp if top else -dp
                out += [(tx - wd * v * .7, ty), (tx - 1, ty + z), (tx + 2 * v, ty + z * .8), (tx + wd * v * .6, ty)]
            if (lef or rig) and abs(q[0] - tx) < 6 and abs(nx[0] - tx) < 6 and min(q[1], nx[1]) < ty <= max(q[1], nx[1]):
                v = 1 if nx[1] > q[1] else -1
                z = dp if lef else -dp
                out += [(tx, ty - wd * v * .7), (tx + z, ty - 1), (tx + z * .8, ty + 2 * v), (tx, ty + wd * v * .6)]
    # the upper right corner is folded down
    F = 40
    out = [q for q in out if not (q[0] > x1 - F - 4 and q[1] < y0 + F + 4)]
    k = max(i for i, q in enumerate(out) if q[1] < y0 + 24 and q[0] < x1 - F and i < len(out) // 2) + 1
    out[k:k] = [(x1 - F, y0 + 1), (x1 - 1, y0 + F)]
    under(p, out, 9)
    p.path(poly(out), PAPER)
    c = p.clip(poly(out))
    p.raw(f'<g clip-path="url(#{c})">')
    # its rim is darker, with old stains
    for m, st, am, col in ((13, 24, 4.5, '#cdb684'), (5, 19, 2.6, '#b39763')):
        p.path('M0 40H870V720H0Z' + 'M' + 'L'.join(f'{x:.1f} {y:.1f}' for x, y in reversed(edge(x0 + m, y0 + m, x1 - m, y1 - m, r, st, am))) + 'Z', col)
    # ---- the land: washes, one tone each
    IN = (32, 80, 834, 686)     # the drawing's own frame
    fr = p.clip(f'M{IN[0]} {IN[1]}H{IN[2]}V{IN[3]}H{IN[0]}Z')
    p.raw(f'<g clip-path="url(#{fr})">')
    wood = curve([(20, 190), (110, 168), (230, 158), (350, 160), (418, 190), (420, 270), (404, 360), (434, 470), (424, 570), (404, 700), (200, 720), (20, 700)], 10)
    p.path(poly(wood), '#cbbf8c')
    fen = curve([(470, 214), (560, 186), (680, 190), (790, 216), (850, 290), (850, 470), (850, 600), (790, 622), (690, 604), (600, 626), (520, 604), (470, 560), (466, 470), (438, 370), (442, 280)], 10)
    p.path(poly(fen), '#c9c19a')
    river = curve([(452, 60), (446, 120), (458, 172), (438, 226), (420, 286), (406, 338), (407, 376), (423, 400), (450, 415), (471, 440), (475, 480), (466, 522), (450, 566), (454, 610), (446, 670)], 12)
    wide = lambda t: 6 + 8 * t
    # it runs into a lake that fills the lower right corner
    lake = curve([(424, 720), (427, 684), (430, 652), (448, 638), (482, 634), (540, 648), (610, 642), (684, 652), (742, 640), (800, 652), (870, 636), (870, 740), (640, 760), (424, 720)], 10)
    WATER, RIPPLE = '#a9bba9', '#6d8a80'
    p.path(poly(band(river, lambda t: wide(t) + 1.6)), SEP)
    p.path(poly(lake), WATER, 3.2, SEP)
    p.path(poly(band(river, wide)), WATER)
    p.path(poly(lake), WATER)
    for i in range(6, len(river) - 14, 9):
        x, y = river[i]
        p.path(f'M{x - 4:.1f} {y - 5:.1f}q3 5 0 10M{x + 4:.1f} {y + 2:.1f}q3 5 0 9', 'none', 1.1, RIPPLE)
    # water lines along the shore, shorter the farther out
    for k in range(4):
        # (None begins under the other: hand-drawn water has no margin.)
        shore = [(x, y + 6 + k * 6.5) for x, y in lake if x > 474 and y < 660][(0, 7, 3, 10)[k]:]
        for i in range(0, len(shore) - 10, 14 + k * 5):
            n = r.randint(6, 12 - k)
            p.path(poly(shore[i:i + n], False), 'none', 1.1, RIPPLE)
    # ---- the road: out of the town, through the ten places
    road = curve([(66, 398), (74, 440), at[0]], 12)
    for (ax, ay), (bx, by) in zip(at, at[1:]):
        for i in range(1, 31):
            t = i / 30
            q = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
            road.append((q[0] * ax + q[1] * (ax + 58) + q[2] * (bx - 58) + q[3] * bx, q[0] * ay + q[1] * (ay - 2) + q[2] * (by + 2) + q[3] * by))
    ROSE = (782, 146)
    # ---- where nothing may stand
    def free(x, y, m=0, words=True):
        for i, (a, b) in enumerate(at):
            if math.hypot(x - a, y - b) < (63 if big(i) else 50) + m: return False
            if words and abs(x - a) < 46 + m and b + 40 < y < b + 84 + m: return False
        if any(math.hypot(x - a, y - b) < 13 + m for a, b in road[::3]): return False
        if any(math.hypot(x - a, y - b) < 19 + m for a, b in river[::3]): return False
        if 14 < x < 132 and 246 < y < 420 + m: return False
        if math.hypot(x - ROSE[0], y - ROSE[1]) < 48 + m: return False
        return True
    p.path(poly(road, False), 'none', 10, SEPL)
    p.path(poly(road, False), 'none', 7.4, '#ecdfba')
    p.raw(f'<path d="{poly(road, False)}" fill="none" stroke="{SEPL}" stroke-width="1.4" stroke-dasharray="6 7"/>')
    # ---- the things on it, from the back to the front
    todo = []
    def ridge(x, y, w, h):
        """A mountain as an engraver draws it: one bent ridge, the lee side in strokes."""
        a, b = r.uniform(-.16, .04), r.uniform(-.06, .1)
        k = [r.uniform(.8, 1.15) for _ in range(9)]
        def f():
            X, Y = x + w * a, y - h
            left = [(x - w, y), (x - w * .72, y - h * .24 * k[0]), (x - w * .5, y - h * .5 * k[1]), (x - w * .3, y - h * .66 * k[2]), (X, Y)]
            right = [(X, Y), (x + w * .16, y - h * .78 * k[3]), (x + w * .34, y - h * .5 * k[4]), (x + w * .62, y - h * .3 * k[5]), (x + w, y)]
            spine = [(X, Y), (x + w * (b - .1), y - h * .72), (x + w * (b + .06), y - h * .5), (x + w * (b - .06), y - h * .26), (x + w * (b + .08), y)]
            p.path(poly(left + right[1:]), PAPER)
            p.path(poly(left + spine[1:]), '#c3ac7a')
            p.path(poly(left + right[1:], False), 'none', 1.8, SEP)
            p.path(poly(spine[:4], False), 'none', 1.2, SEP)
            # strokes that fall off the ridge into the shade
            for i in range(9):
                t = (i + .7) / 10
                sx, sy = x - w * t + (X - x) * (1 - t), y - h * (1 - t) * .93
                p.path(f'M{sx + 2:.1f} {sy + 4:.1f}L{sx + w * .10:.1f} {min(y - 1, sy + h * (.34 - .16 * t)):.1f}', 'none', 1, SEPL)
            for t in (.3, .55): p.path(f'M{x + w * t:.1f} {y - h * (.62 - t * .7):.1f}l{w * .08:.1f} {h * .16:.1f}', 'none', 1, SEPL)
        todo.append((y, f))
    def fir(x, y, s):
        q = [r.uniform(.85, 1.15) for _ in range(6)]
        dark = r.random() < .4
        def f():
            p.path(f'M{x - s * .5:.1f} {y + 1:.1f}h{s * .62:.1f}M{x - s * .36:.1f} {y + 3.6:.1f}h{s * .3:.1f}', 'none', 1, SEPL)
            p.path(f'M{x:.1f} {y:.1f}v{-s * .3:.1f}', 'none', 2.2, SEPT)
            t = [(0, 1.08), (.13 * q[0], .74), (.07, .76), (.22 * q[1], .46), (.12, .48), (.30 * q[2], .15), (.06, .2), (-.05, .14), (-.28 * q[3], .17), (-.14, .47), (-.23 * q[4], .45), (-.08, .75), (-.14 * q[5], .73)]
            d = poly([(x + a * s, y - b * s) for a, b in t])
            m, dk = ('#7f8c62', '#66734f') if dark else ('#94a074', '#7a875e')
            p.solid(d, m, dk, None, 1.2, s * .12, line=SEPT)
        todo.append((y, f))
    def oak(x, y, s):
        """A broad old crown of uneven lumps on a forked trunk."""
        n = 9
        lump = [r.uniform(.86, 1.16) for _ in range(n)]
        def f():
            p.path(f'M{x - s * .6:.1f} {y + 1:.1f}h{s * .8:.1f}M{x - s * .4:.1f} {y + 3.6:.1f}h{s * .4:.1f}', 'none', 1, SEPL)
            p.path(f'M{x - 2:.1f} {y:.1f}L{x - 1:.1f} {y - s * .34:.1f}L{x - s * .2:.1f} {y - s * .56:.1f}M{x + 1.5:.1f} {y:.1f}V{y - s * .3:.1f}L{x + s * .18:.1f} {y - s * .54:.1f}', 'none', 2.2, SEPT)
            ring = [(x + s * .56 * lump[i] * math.cos(2 * math.pi * i / n + .3), y - s * .68 + s * .34 * lump[i] * math.sin(2 * math.pi * i / n + .3)) for i in range(n)]
            d = f'M{ring[0][0]:.1f} {ring[0][1]:.1f}'
            for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
                R = math.dist((ax, ay), (bx, by)) * .56
                d += f'A{R:.1f} {R:.1f} 0 0 1 {bx:.1f} {by:.1f}'
            p.solid(d + 'Z', '#a3a878', '#848c60', None, 1.2, s * .15, line=SEPT)
            p.path(f'M{x - s * .22:.1f} {y - s * .62:.1f}q{s * .1:.1f} {s * .1:.1f} {s * .2:.1f} 0M{x + s * .08:.1f} {y - s * .82:.1f}q{s * .1:.1f} {s * .08:.1f} {s * .19:.1f} 0', 'none', 1, SEPT)
        todo.append((y, f))
    def reed(x, y, s):
        n = r.randint(3, 6)
        k = [(r.uniform(-.36, .36), r.uniform(.55, 1.1), r.random() < .34) for _ in range(n)]
        def f():
            for a, b, head_ in k:
                X, Y = x + a * s * 1.3, y - b * s
                p.path(f'M{x + a * s * .5:.1f} {y:.1f}Q{x + a * s * .6:.1f} {y - b * s * .6:.1f} {X:.1f} {Y:.1f}', 'none', 1.3, '#737a52')
                if head_: p.path(f'M{X:.1f} {Y:.1f}l{a * 2:.1f} -5', 'none', 3, '#77583c')
            p.path(f'M{x - s * .7:.1f} {y + 1.5:.1f}h{s * 1.1:.1f}M{x - s * .3:.1f} {y + 4.5:.1f}h{s * .8:.1f}', 'none', 1, SEPL)
        todo.append((y, f))
    def pool(x, y, w):
        def f():
            h = w * .27
            d = f'M{x - w} {y}Q{x - w * .8} {y - h * 1.2} {x - w * .1} {y - h}Q{x + w * .7} {y - h * 1.2} {x + w} {y - h * .1}Q{x + w * .8} {y + h * 1.1} {x + w * .1} {y + h * .9}Q{x - w * .7} {y + h * 1.2} {x - w} {y}Z'
            p.path(d, WATER, 1.5, SEP)
            p.path(f'M{x - w * .6} {y - h * .2}h{w * .5}M{x - w * .3} {y + h * .35}h{w * .8}M{x + w * .2} {y - h * .45}h{w * .4}', 'none', 1.1, RIPPLE)
        todo.append((y - 24, f))
    def dead(x, y, s):
        def f():
            p.path(f'M{x} {y}Q{x - 2} {y - s * .5} {x + 2} {y - s}M{x} {y - s * .45}Q{x + s * .2} {y - s * .6} {x + s * .34} {y - s * .9}M{x - 1} {y - s * .6}Q{x - s * .2} {y - s * .7} {x - s * .3} {y - s * .95}M{x + s * .22} {y - s * .68}l{s * .2} {-s * .04}', 'none', 2.2, SEPT)
            p.path(f'M{x - s * .4} {y + 1}h{s * .7}', 'none', 1.1, SEPL)
        todo.append((y, f))
    for x, y, w, h in ((70, 176, 44, 38), (134, 154, 54, 58), (206, 168, 50, 46), (268, 150, 60, 62), (338, 164, 48, 44), (396, 176, 40, 30), (520, 170, 46, 30), (580, 158, 52, 42), (650, 172, 44, 28)): ridge(x, y, w, h)
    POOLS = ((520, 232, 26), (712, 226, 30), (806, 442, 24), (626, 420, 24), (560, 604, 34), (674, 588, 28), (804, 592, 25))
    for x, y, w in POOLS: pool(x, y, w)
    # three old marks of men: stones in a ring, a mill on the river's far bank, a broken tower in the fen
    def ring_():
        for a in range(8):
            X, Y = 318 + 27 * math.cos(a * math.pi / 4 + .2), 592 + 10 * math.sin(a * math.pi / 4 + .2)
            p.solid(f'M{X - 3.4:.1f} {Y:.1f}L{X - 2.6:.1f} {Y - 13 - a % 3:.1f}L{X + 2.4:.1f} {Y - 14:.1f}L{X + 3.4:.1f} {Y:.1f}Z', '#c9b893', '#9b8763', None, 1.2, 1.8, line=SEP)
        p.path('M288 606h58M304 610h30', 'none', 1, SEPL)
    todo.append((606, ring_))
    def tower():
        p.raw('<g transform="translate(-9 0)">')
        p.solid('M735 594L738 552L742 548L746 554L751 544L757 551L760 594Z', '#cdbc95', '#9b8763', None, 1.4, 5, line=SEP)
        p.path('M745 594v-9q3.500 -5 7 0v9ZM746 566h4v6h-4Z', SEP)
        p.path('M764 594l6 -5l7 1l3 4ZM728 595l-8 -1l-2 -4l6 -1Z', '#b7a37c', 1.2, SEP)
        p.path('M714 598h70M730 602h36', 'none', 1, SEPL)
        p.raw('</g>')
    todo.append((597, tower))
    LANDMARKS = ((318, 590, 44), (739, 580, 46))
    # trees where there is room: thick in some places, thin in others
    spots = []
    groves = [(r.uniform(40, 420), r.uniform(200, 680), r.uniform(50, 95)) for _ in range(15)]
    for _ in range(5200):
        x, y = r.uniform(42, 420), r.uniform(192, 680)
        if not free(x, y - 6, 3) or not free(x, y - 18, 0): continue
        if any(math.hypot(x - a, (y - b) * 1.3) < w for a, b, w in LANDMARKS): continue
        if x > 392 and y > 610: continue
        inside = any(math.hypot(x - a, y - b) < c for a, b, c in groves)
        if any(math.hypot(x - a, (y - b) * 1.6) < (18.5 if inside else 40) for a, b in spots): continue
        spots.append((x, y))
        (fir if r.random() < .8 else oak)(x, y, r.uniform(23, 32))
    n = 0
    for _ in range(3000):
        x, y = r.uniform(478, 828), r.uniform(204, 626)
        if not free(x, y - 6, 2) or not free(x, y - 18, 0): continue
        if any(abs(x - a) < w + 9 and -w * .4 - 3 < y - b < w * .4 + 36 for a, b, w in POOLS): continue
        if any(math.hypot(x - a, (y - b) * 1.3) < w for a, b, w in LANDMARKS): continue
        if any(math.hypot((x - a), (y - b) * 1.4) < 33 for a, b in spots): continue
        spots.append((x, y))
        n += 1
        # (No bare tree right under the mountains: its branches run into their lines.)
        if n % 8 == 0 and y > 232: dead(x, y, r.uniform(24, 33))
        else: reed(x, y, r.uniform(13, 20))
    # the town: gables behind a wall, a watch tower over them
    def town():
        p.raw('<g transform="translate(9 0)">')
        def house(x, y, w, h, c, d):
            p.solid(f'M{x} {y}V{y - h}L{x + w * .5} {y - h - w * .7}L{x + w} {y - h}V{y}Z', '#e6d7b0', '#bda67a', None, 1.4, w * .22, line=SEP)
            p.path(f'M{x - 2.5} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2.5} {y - h + 2}', 'none', 5, SEP)
            p.path(f'M{x - 2} {y - h + 2}L{x + w * .5} {y - h - w * .74}L{x + w + 2} {y - h + 2}', 'none', 2.4, c)
            p.path(f'M{x + w * .38} {y - h * .35}v{-h * .4}h{w * .24}v{h * .4}Z', d)
        p.path('M20 394h100M34 398h80M50 402h40', 'none', 1.1, SEPL)
        p.solid('M62 372V292H82V372Z', '#dccba2', '#a8926a', None, 1.4, 6, line=SEP)
        p.solid('M58 292V284H63V288H69V284H75V288H81V284H86V292Z', '#dccba2', '#a8926a', None, 1.4, 2, line=SEP)
        p.solid('M61 284L72 256L83 284Z', '#7d6457', '#5a463f', None, 1.4, 5, line=SEP)
        p.path('M69 304h5v9h-5ZM69 328h5v9h-5Z', SEP)
        p.path('M64 318h6M76 346h5M64 352h5', 'none', 1, SEPL)
        house(32, 380, 24, 26, '#94604a', SEP)
        house(90, 380, 24, 24, '#94604a', SEP)
        house(50, 388, 27, 22, '#8a6a48', SEP)
        p.solid('M22 394V376H29V381H36V376H43V381H50V394ZM82 394V381H89V376H96V381H103V376H110V394Z', '#cdbc95', '#94805c', None, 1.4, 3, line=SEP)
        p.path('M28 387h7M40 389h6M90 388h8', 'none', 1, SEPL)
        p.raw('</g>')
    todo.append((398, town))
    # the bridge: some of its planks are gone
    def bridge():
        q = min(range(len(road)), key=lambda i: min(math.hypot(road[i][0] - a, road[i][1] - b) for a, b in river))
        (ax, ay), (bx, by) = road[q - 5], road[min(len(road) - 1, q + 5)]
        g = math.degrees(math.atan2(by - ay, bx - ax))
        x, y = road[q]
        p.raw(f'<g transform="translate({x:.1f} {y:.1f}) rotate({g:.1f})">')
        p.path('M-16 -8H16V8H-16Z', WATER)
        for i, X in enumerate(range(-17, 14, 6)):
            if i == 3: continue
            a = {1: 8, 4: -11}.get(i, 0)
            p.solid(f'M{X} -8H{X + 4.8}V8H{X}Z', '#a88058', '#74543a', None, 1.2, 1.4, tr=f'rotate({a} {X} 0)', line=SEP)
        for v in (-9, 9): p.path(f'M-19 {v}H19', 'none', 2.6, SEP)
        p.raw('</g>')
    todo.append((9000, bridge))
    for _, f in sorted(todo, key=lambda q: q[0]): f()
    # ---- the folds, over all that is drawn; the ten places lie on them like coins
    for X in (224, 433, 643):
        p.path(f'M{X} 50V716', 'none', 1.4, '#a88c60', .7)
        p.path(f'M{X + 1.8} 50V716', 'none', 1.1, '#efe4c4', .6)
    for Y in (276, 490):
        p.path(f'M4 {Y}H864', 'none', 1.4, '#a88c60', .7)
        p.path(f'M4 {Y - 1.8}H864', 'none', 1.1, '#efe4c4', .6)
    # ---- the ten places, empty
    for i, (x, y) in enumerate(at):
        R = 44 if big(i) else 33
        if big(i):
            # the two giants: a second ring in rust, notched like a coin
            p.oval(x, y, R + 6.5, R + 6.5, '#8f4a38', 1.6, SEP)
            p.path(''.join(f'M{x + (R + 2.5) * math.cos(math.pi * k / 18):.1f} {y + (R + 2.5) * math.sin(math.pi * k / 18):.1f}L{x + (R + 5.5) * math.cos(math.pi * k / 18):.1f} {y + (R + 5.5) * math.sin(math.pi * k / 18):.1f}' for k in range(36)), 'none', 1.3, SEP)
        p.oval(x, y, R, R, '#d2bd8c', 2, SEP)
        p.oval(x, y, R - 5, R - 5, '#e6d7b4', 1.1, SEPL)
    # ---- a compass rose
    x, y = ROSE
    p.oval(x, y, 27, 27, 'none', 1.4, SEP)
    p.oval(x, y, 23, 23, 'none', 1, SEPL)
    p.path(''.join(f'M{x + 23 * math.cos(math.pi * k / 16):.1f} {y + 23 * math.sin(math.pi * k / 16):.1f}L{x + 27 * math.cos(math.pi * k / 16):.1f} {y + 27 * math.sin(math.pi * k / 16):.1f}' for k in range(32)), 'none', 1, SEP)
    for a, L, w in [(45 + 90 * k, 19, 4.6) for k in range(4)] + [(90 * k, 36, 6.4) for k in range(4)]:
        T, A, B = turn(L, 0, a), turn(w, 0, a - 45), turn(w, 0, a + 45)
        p.path(f'M{x} {y}L{x + A[0]:.1f} {y + A[1]:.1f}L{x + T[0]:.1f} {y + T[1]:.1f}Z', '#a05844' if a == 270 else '#ecdfba', 1.2, SEP)
        p.path(f'M{x} {y}L{x + B[0]:.1f} {y + B[1]:.1f}L{x + T[0]:.1f} {y + T[1]:.1f}Z', '#6e3a30' if a == 270 else SEPL, 1.2, SEP)
    p.raw('</g>')
    # ---- the drawing's frame: two lines, the outer strip measured off in light and dark
    a, b, c_, d = IN
    p.path(f'M{a} {b}H{c_}V{d}H{a}Z', 'none', 1.8, SEP)
    p.path(f'M{a - 5} {b - 5}H{c_ + 5}V{d + 5}H{a - 5}Z', 'none', 1.1, SEP)
    for i in range(0, 20, 2):
        X, w = a + (c_ - a) * i / 20, (c_ - a) / 20
        p.path(f'M{X:.1f} {b - 2.500}h{w:.1f}M{X + w:.1f} {d + 2.500}h{w:.1f}', 'none', 3, SEPL, cap='butt')
    for i in range(0, 14, 2):
        Y, w = b + (d - b) * i / 14, (d - b) / 14
        p.path(f'M{a - 2.500} {Y:.1f}v{w:.1f}M{c_ + 2.500} {Y + w:.1f}v{w:.1f}', 'none', 3, SEPL, cap='butt')
    p.raw('</g>')
    p.path(poly(out), 'none', 2.8)
    p.path(poly([(x1 - F, y0 + 1), (x1 - F - 6, y0 + F + 6), (x1 - 1, y0 + F)]), '#6e5236', op=.7)
    p.solid(f'M{x1 - F} {y0 + 1}L{x1 - F + 3} {y0 + F - 3}L{x1 - 1} {y0 + F}Z', '#e6d7b4', '#b89f73', None, 2.6, 5)


# ---------------------------------------------------------------- the eleven heads
# where the head ends, on the picture 800 high; round ones are taken whole, all look left
CUT = {
    'mossling': None,
    'bramble_bandit': [(90, 0), (540, 0), (596, 200), (596, 262), (560, 306), (480, 350), (450, 352), (432, 396), (408, 384), (365, 412), (338, 384), (300, 408), (284, 376), (240, 376), (232, 392), (203, 388), (208, 344), (130, 345), (90, 250)],
    'thornback_boar': [(676, 236), (700, 118), (748, 178), (784, 92), (812, 164), (842, 96), (872, 190), (960, 180), (1190, 180), (1190, 700), (870, 700), (860, 668), (802, 664), (820, 612), (742, 582), (786, 545), (718, 492), (766, 465), (724, 398), (742, 340), (690, 322), (716, 270)],
    'mire_toad': [(525, 0), (1010, 0), (1010, 370), (1140, 370), (1140, 620), (960, 620), (880, 598), (800, 596), (716, 580), (640, 548), (584, 500), (560, 440), (520, 350), (508, 250), (530, 190)],
    'bog_lurker': [(1398, 0), (2373, 0), (2373, 700), (1560, 700), (1530, 610), (1484, 560), (1440, 500), (1385, 470), (1350, 420), (1332, 330), (1348, 250), (1400, 190)],
    'sunken_revenant': [(0, 0), (950, 0), (950, 250), (908, 284), (830, 296), (752, 290), (704, 332), (640, 374), (590, 350), (540, 420), (490, 352), (440, 376), (384, 326), (330, 296), (290, 310), (200, 330), (80, 326), (20, 292), (0, 240)],
    'bogmother': [(0, 0), (720, 0), (720, 540), (640, 612), (560, 668), (470, 702), (360, 716), (240, 702), (130, 652), (50, 560), (0, 460)],
    'thornheart': [(188, 0), (620, 0), (612, 140), (562, 206), (590, 276), (584, 287), (521, 291), (521, 357), (471, 349), (455, 397), (425, 378), (396, 346), (384, 342), (364, 373), (325, 402), (308, 352), (305, 319), (237, 318), (236, 288), (206, 286), (181, 270), (214, 226), (192, 196)],
    # the top one of the three with hat and collar, and the second one looking out below him; the sleeves are torn off
    'long_coat': [(180, 0), (430, 0), (430, 178), (408, 196), (440, 230), (500, 300), (500, 372), (466, 398), (440, 372), (418, 402), (398, 378), (386, 400), (382, 448), (388, 470), (352, 486), (356, 512), (322, 504), (304, 534), (278, 506),
                  (252, 540), (232, 508), (200, 520), (190, 484), (152, 482), (158, 440), (138, 408), (116, 434), (94, 404), (60, 420), (60, 300), (150, 240), (190, 230), (180, 190)],
}


def bare_edge(im, by):
    """Without the line round it: its edge moved in by so many px, still smooth."""
    a = np.pad(np.asarray(im.getchannel('A')), 2)
    d = near(a <= 128, by + 3)[2:-2, 2:-2]
    im = im.copy()
    im.putalpha(ImageChops.multiply(im.getchannel('A'), Image.fromarray((np.clip(d - by + .5, 0, 1) * 255).astype(np.uint8))))
    return im


def head(name):
    """400 x 400 with a line round it."""
    if name in ('sprout', 'tadpole'):
        p = Pen(200, 200)
        if name == 'sprout': sprout(p, 99, 188, 176, 0, oval=False, wide=5.6)
        else: tadpole(p, 108, 172, 138, 0, oval=False, wide=5.6, short=True)
        im = shoot(p.svg(), 200, 200, Z, True)
        im = im.crop(im.getbbox())
        k = min(796 / im.width, 796 / im.height)
        im = im.resize((round(im.width * k / 2), round(im.height * k / 2)), Image.LANCZOS)
    else:
        # its own line goes first (12 px, `framed`), or the head has two of them where it is not cut
        im = bare_edge(Image.open(FROM / f'foe_{name}.webp').convert('RGBA'), 12)
        if CUT[name]:
            m = Image.new('L', (im.width * 2, im.height * 2))
            ImageDraw.Draw(m).polygon([(x * 2, y * 2) for x, y in CUT[name]], fill=255)
            im.putalpha(ImageChops.multiply(im.getchannel('A'), m.resize(im.size, Image.LANCZOS)))
        # a long snout and two wide shoulders are drawn in, or nothing of the face is left at 32 px
        for a, b, q in {'bog_lurker': [(1760, 2230, .5)], 'sunken_revenant': [(690, 950, .5), (0, 350, .4)]}.get(name, []):
            mid = im.crop((a, 0, b, 800)).resize((round((b - a) * q), 800), Image.LANCZOS)
            on = Image.new('RGBA', (im.width - (b - a) + mid.width, 800))
            for part, x in ((im.crop((0, 0, a, 800)), 0), (mid, a), (im.crop((b, 0, im.width, 800)), a + mid.width)):
                if part.width: on.paste(part, (x, 0))
            im = on
        # and what is tall is drawn in the other way: the hat, or it is half of the picture, and what lies between the two faces
        for a, b, q in {'long_coat': [(280, 318, .3), (56, 120, .25)]}.get(name, []):
            mid = im.crop((0, a, im.width, b)).resize((im.width, round((b - a) * q)), Image.LANCZOS)
            on = Image.new('RGBA', (im.width, im.height - (b - a) + mid.height))
            for part, y in ((im.crop((0, 0, im.width, a)), 0), (mid, a), (im.crop((0, b, im.width, im.height)), a + mid.height)): on.paste(part, (0, y))
            im = on
        im = im.crop(im.getbbox())
        k = 2 * 376 / max(im.size)
        im = rim(im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS), 16)
        im = im.crop(im.getbbox())
        im = im.resize((round(im.width / 2), round(im.height / 2)), Image.LANCZOS)
        if name not in ('mossling', 'thornheart'): im = im.transpose(Image.FLIP_LEFT_RIGHT)
    on = Image.new('RGBA', (400, 400))
    on.paste(im, ((400 - im.width) // 2, (400 - im.height) // 2))
    return on


# ---------------------------------------------------------------- made into files
CARDS = {f'ui_talent_{h}_{n}': (f'{h}_{n}', 310, 196) for h in ('stone', 'ram', 'frost', 'fire', 'thorn', 'ranger', 'hyena', 'hare', 'mosquito', 'llama') for n in (1, 2, 3, 4)}
CARDS.update({'ui_deed_' + n: (f, 352, 214) for n, f in (('thunder', 'thunder'), ('pan', 'pancakes'), ('lantern', 'lantern'), ('crossbow', 'crossbow'), ('hook', 'hook'), ('rod', 'rod'),
                                                        ('seeds', 'seeds'), ('ram', 'ram_storm'), ('frost', 'frost_all'), ('thorn', 'thorn_heal'), ('hyena', 'pasted'), ('box', 'boxed'),
                                                        ('hare', 'sealed'), ('bell', 'runaway'), ('mosquito', 'zigzag'), ('straw', 'dry'), ('llama', 'knitted'), ('scarf', 'dragged'),
                                                        ('crowd_coats', 'coats'), ('crowd_boars', 'boars'),
                                                        ('crowd_giant', 'giant'))})
FOES = ('sprout', 'mossling', 'bramble_bandit', 'thornback_boar', 'thornheart', 'tadpole', 'mire_toad', 'bog_lurker', 'sunken_revenant', 'bogmother', 'long_coat')
PAGES = {'bg_road_shop': shop_table, 'bg_road_map': map_table, 'bg_road_heroes': heroes_table}


def shoot(svg, w, h, scale, clear=False):
    """The drawing as a picture, `scale` pixels to one of the screen's."""
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
        page, out = Path(t) / 'p.html', Path(t) / 'p.png'
        page.write_text('<!doctype html><meta charset="utf-8"><style>*{margin:0}body{overflow:hidden}svg{display:block}</style>' + svg, encoding='utf-8')
        # a window has a least width, so the small ones are cut out of a bigger one
        subprocess.run([EDGE, '--headless=new', '--disable-gpu', '--no-first-run', '--hide-scrollbars', '--allow-file-access-from-files', f'--user-data-dir={t}/u',
                        f'--force-device-scale-factor={scale}', f'--window-size={max(w, 600)},{max(h, 400)}']
                       + (['--default-background-color=00000000'] if clear else []) + [f'--screenshot={out}', page.as_uri()],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=90)
        return Image.open(out).convert('RGBA').crop((0, 0, w * scale, h * scale))


def make(key):
    if key in CARDS:
        f, w, h = CARDS[key]
        p = Pen(w, h)
        globals()[f](p)
        im = shoot(p.svg(), w, h, Z).resize((w * 2, h * 2), Image.LANCZOS).convert('RGB')
    elif key.startswith('ui_foe_'): im = head(FOES[int(key.rsplit('_', 1)[1]) - 1])
    else:
        p = Pen(1280, 720)
        PAGES[key](p)
        im = shoot(p.svg(), 1280, 720, 2).convert('RGB')
    im.save(OUT / f'{key}@2x.webp', quality=92, method=5)
    return key


def framed(im):
    """One of the game's monsters as this script keeps it: 800 high, with the ink line round it that the game else lays itself. The heads' cuts are in this measure."""
    solid = lambda q: q.getchannel('A').point(lambda v: 255 * (v > 128)).getbbox()
    b = solid(im)
    k = 766 / (b[3] - b[1])
    im = im.crop(b)
    im = rim(im.resize((round(im.width * k), 766), Image.LANCZOS), 12)
    b = solid(im)
    on = Image.new('RGBA', (b[2] - b[0] + 10, 800))
    on.paste(im, (5 - b[0], 796 - b[3]))
    return on


def hyena():
    """He is drawn in climb_hyena.py: himself as he stands, bent with laughing, the face he pastes (it looks right, and left), and the Boar pulled off his feet by the others."""
    import climb_heroes
    import climb_hyena as H
    climb_heroes.JSON = H.BOOK       # the game's own measures: he is only in those

    def keep(im, name, high=800):
        im = im.crop(im.getbbox())
        im = H.rimmed(im, .0147 * im.height)
        im = im.crop(im.getchannel('A').point(lambda v: 255 * (v > 128)).getbbox())
        im = H.to_high(im, high - 8)
        on = Image.new('RGBA', (im.width + 8, high))
        on.paste(im, (4, 4))
        on.save(FROM / f'{name}.webp', quality=94, method=5)
    for k in ('hyena', 'hyena_box'): keep(H.other(k)[0], f'hero_{k}')
    for k in ('open', 'spring', 'head'):
        im = Image.open(ART / f'road_box_{k}@2x.webp').convert('RGBA')
        im.crop(im.getbbox()).save(FROM / f'box_{k}.webp', quality=94, method=5)
    keep(H.laughing(1.5), 'hero_hyena_laugh')
    for f in (False, True):
        im = H.face(480, f)
        im.crop(im.getbbox()).save(FROM / f'hyena_face{"_left" if f else ""}.webp', quality=94, method=5)
    on = Image.new('RGBA', (1500, 1300))
    H.mobbed(on, 1240, 1150, 760, .001)
    keep(on, 'foe_boar_reared')


def hare():
    """He is drawn in climb_hare.py, awake on all of these: on his feet, his hand on the great stamp's knob, behind his bell. What lies and flies round him: climb_hare_things.py."""
    import climb_hare as H
    import climb_hare_things as T
    save = lambda im, name: im.save(FROM / f'{name}.webp', quality=94, method=5)

    def whole(im, name):
        # on the table he is drawn on, .6 px to one of its own, with the line the game lays round him
        b, on = im.getbbox(), Image.new('RGBA', im.size)
        r = H.rimmed(im, 14 * .6)
        q = int(14 * .6 + 6)
        on.alpha_composite(r, (max(0, b[0] - q), max(0, b[1] - q)), (max(0, q - b[0]), max(0, q - b[1])))
        save(on, name)
    whole(H.hero(.6), 'hare_stands')
    whole(H.hero(.6, arm=None, pose={'arm': RIDES, 'leg': 5, 'farLeg': -7}), 'hare_rides')
    whole(H.hero(.6, arm=None, pose={'arm': -9, 'leg': 26, 'farLeg': -30, 'body': 3, 'head': -4}), 'hare_runs')
    for n in ('road_stamp_base', 'road_stamp_grip', 'road_stamp_print', 'road_bell'): save(T.picture(n), n[5:])
    for n, c in (('sprout', '8fb03c'), ('tadpole', '8a64cc'), ('brown', 'b08a5c')):
        save(T.sized('road_bell_leg', 90, tint=c), f'bell_leg_{n}')
        if n != 'brown': save(T.sized('road_plane', 320, tint=c, over='road_plane_eyes'), f'plane_{n}')
    im = Image.open(ART / 'ui_block_hare@2x.webp').convert('RGBA')
    im.crop(im.getbbox()).save(FROM / 'block_hare_1.webp', quality=94, method=5)


def mosquito():
    """He is drawn in climb_mosquito.py. With him the two who drink with him, their fists empty, and the big mossy one after he has been at it."""
    import climb_hyena as H
    import climb_mosquito as M

    def whole(im, name):
        b, on = im.getbbox(), Image.new('RGBA', im.size)
        r = H.rimmed(im, 14 * .6)
        q = int(14 * .6 + 6)
        on.alpha_composite(r, (max(0, b[0] - q), max(0, b[1] - q)), (max(0, q - b[0]), max(0, q - b[1])))
        on.save(FROM / f'{name}.webp', quality=94, method=5)
    whole(M.hero(.6), 'mosquito_hovers')
    whole(M.hero(.6, pose={'leg': 58, 'farLeg': 46, 'back': 34, 'head': -14, 'arm': -10, 'wing': -6, 'wing2': -44}), 'mosquito_darts')
    whole(M.hero(.6, pose={'leg': 34, 'farLeg': 14, 'back': 24, 'head': 8, 'arm': 14, 'wing': 26, 'wing2': -8}), 'mosquito_away')
    whole(M.hero(.6, arm=None, feast=True, pose={'leg': -58, 'farLeg': -44, 'back': 14, 'head': 6}), 'mosquito_sits')
    whole(M.hero(.6, arm=None, feast=True, belly=.3, pose={'arm': -8}), 'mosquito_toasts')
    # what is above and below the fist is taken away, and the hand gets its line again there
    for n, cuts, box in (('stone', ([(341, 130), (595, 130), (595, 366), (486, 366), (478, 377), (455, 374), (424, 368), (404, 376), (396, 366), (341, 366)], [(401, 474), (414, 463), (440, 463), (466, 466), (474, 474), (490, 545), (380, 545)]), (365, 340, 595, 520)),
                    ('fire', ([(560, 434), (572, 436), (586, 439), (596, 446), (612, 440), (712, 380), (712, 150), (566, 150), (566, 330)], [(533, 513), (548, 508), (572, 504), (590, 512), (590, 590), (500, 590), (512, 521)]), (495, 402, 712, 560))):
        im = Image.open(FROM / f'hero_{n}.webp').convert('RGBA')
        was = im.getchannel('A')
        gone = Image.new('L', (im.width * 4, im.height * 4))
        for c in cuts: ImageDraw.Draw(gone).polygon([(x * 4, y * 4) for x, y in c], fill=255)
        gone = gone.resize(im.size, Image.LANCZOS)
        im.putalpha(ImageChops.multiply(im.getchannel('A'), ImageChops.invert(gone)))
        one = im.getchannel('A').point(lambda v: 255 * (v > 100)).filter(ImageFilter.MinFilter(5))
        ImageDraw.floodfill(one, (im.width // 2, im.height // 2), 128)
        im.putalpha(ImageChops.multiply(im.getchannel('A'), one.point(lambda v: 255 * (v == 128)).filter(ImageFilter.MaxFilter(9))))
        b, line = im.getbbox(), Image.new('RGBA', im.size)
        r = rim(im, 11)
        line.paste(r.crop((19, 19, r.width - 19, r.height - 19)), b[:2])
        line.putalpha(ImageChops.multiply(line.getchannel('A'), ImageChops.multiply(gone, was)))
        line.alpha_composite(im)
        at = line.crop(box)         # and no thorns are left on it
        at.putalpha(ImageChops.darker(at.getchannel('A'), at.getchannel('A').filter(ImageFilter.MinFilter(15)).filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.GaussianBlur(.7))))
        line.paste(at, box[:2])
        line.save(FROM / f'hero_{n}_bare.webp', quality=94, method=5)
    # drunk dry: every row of the picture drawn in, the middle most of all and with folds like a carton's; then it looks up, whoever sits there
    im = np.asarray(bare_edge(Image.open(FROM / 'foe_mossling.webp').convert('RGBA'), 11).convert('RGBa')).astype(np.float32)
    h, w = im.shape[:2]
    out = np.zeros_like(im)
    for y in range(h):
        t = min(1, max(0, (y - 90) / 620))
        f = 1 - .60 * math.sin(math.pi * t) ** 1.1 - .06 * min(1, t * 9) - .06 * math.sin(math.pi * t) * abs(t * 7 % 2 - 1)
        for c in range(4): out[y, :, c] = np.interp(w / 2 + (np.arange(w) - w / 2) / f, np.arange(w), im[y, :, c], 0, 0)
    out = rim(Image.fromarray(np.clip(out + .5, 0, 255).astype(np.uint8), 'RGBa').convert('RGBA'), 11)
    out = out.crop(out.getbbox())
    e = Image.new('RGBA', (out.width * 4, out.height * 4))
    d = ImageDraw.Draw(e)
    for x, y, r in ((266, 392, 47), (366, 388, 41)):
        for q, X, Y, c in ((r + 9, x, y, (26, 19, 34)), (r, x, y, (255, 233, 166)), (r * .30, x + r * .06, y - r * .58, (26, 19, 34))): d.ellipse([(X - q) * 4, (Y - q * 1.1) * 4, (X + q) * 4, (Y + q * 1.1) * 4], fill=c)
    out.alpha_composite(e.convert('RGBa').resize(out.size, Image.LANCZOS).convert('RGBA'))
    out.save(FROM / 'foe_mossling_dry.webp', quality=94, method=5)


def llama():
    """He is drawn in climb_llama.py, the hats he knits and his ball of wool in climb_llama_things.py."""
    import climb_hyena as H
    import climb_llama as L
    import climb_llama_things as T

    def whole(im, name):
        b, on = im.getbbox(), Image.new('RGBA', im.size)
        r = H.rimmed(im, 14 * .6)
        q = int(14 * .6 + 6)
        on.alpha_composite(r, (max(0, b[0] - q), max(0, b[1] - q)), (max(0, q - b[0]), max(0, q - b[1])))
        on.save(FROM / f'{name}.webp', quality=94, method=5)
    whole(L.hero(.6, chew=True), 'llama_chews')
    # the Boar pulled up as the hyena's others have him, but both his forelegs held out together: there the wool goes round them
    def tied(t):
        def arm(hip, to, c, w):
            a, long = math.degrees(math.atan2(to[1] - hip[1], to[0] - hip[0])) - 90, math.dist(hip, to) + 40
            return lambda t: boar_leg(F.Put(t, lambda q: F.turned(q, a, at=(0, 0), to=to)), 0, 0, c, w, long)
        H_reared(Instead(t, {'far fore leg': arm((500, 206), (668, 306), 0, 1.0), 'near fore leg': arm((420, 238), (622, 350), 2, 1.14)}))
    H_reared, H.reared = H.reared, tied
    on = Image.new('RGBA', (1500, 1300))
    H.mobbed(on, 1240, 1150, 760, .001)
    H.reared = H_reared
    on = on.crop(on.getbbox())
    on = H.to_high(H.rimmed(on, .0147 * on.height), 800)
    on.save(FROM / 'foe_boar_tied.webp', quality=94, method=5)
    for n in ('road_hat', 'road_hat_big', 'road_ball'): T.picture(n).save(FROM / f'{n[5:]}.webp', quality=96, method=5)
    if (f := ART / 'ui_block_llama@2x.webp').exists():
        im = Image.open(f).convert('RGBA')
        im.crop(im.getbbox()).save(FROM / 'block_llama_1.webp', quality=94, method=5)


def take(folder=None):
    """The inked pictures small enough to be kept with the script: the monsters and blocks as the game has them now, or whatever a folder has."""
    FROM.mkdir(exist_ok=True)
    if folder is None:
        for n in FOES:
            f = ART / f'mon_cut_{n}@2x.webp'
            if f.exists(): im = framed(Image.open(f).convert('RGBA'))
            else:       # the two small ones bring their line along
                im = Image.open(ART / f'mini_cut_{n}@2x.webp').convert('RGBA')
                im = im.crop(im.getbbox())
                im = im.resize((round(im.width * 800 / im.height), 800), Image.LANCZOS)
            im.save(FROM / f'foe_{n}.webp', quality=94, method=5)
        for n in GROUND:
            im = Image.open(ART / f'ui_block_{n}@2x.webp').convert('RGBA')
            im.crop(im.getbbox()).save(FROM / f'block_{n}_1.webp', quality=94, method=5)
        return
    if folder in ('hyena', 'hare', 'mosquito', 'llama'): return globals()[folder]()
    f = Path(folder)
    for n in sorted([*f.glob('hero_*.png'), *f.glob('foe_*.png'), *f.glob('block_*_1.png')]):
        im = Image.open(n).convert('RGBA')
        im = im.resize((round(im.width * 800 / im.height), 800), Image.LANCZOS) if im.height > 800 else im
        im.save(FROM / (n.stem + '.webp'), quality=94, method=5)
        if n.stem == 'hero_ram_hook':
            # and once with the handle alone: his long chain is drawn here
            m = Image.new('L', im.size, 255)
            ImageDraw.Draw(m).polygon([(x / 2 + 380, y / 2 + 280) for x, y in ((240, 215), (262, 150), (300, 145), (672, 0), (672, 880), (300, 880), (275, 500), (275, 330))], fill=0)
            im.putalpha(ImageChops.multiply(im.getchannel('A'), m))
            im.save(FROM / 'hero_ram_bare.webp', quality=94, method=5)


def main():
    a = sys.argv[1:]
    if a[:1] == ['take']: return take(*a[1:2])
    keys = [*CARDS, *[f'ui_foe_{i + 1}' for i in range(len(FOES))], *PAGES]
    if a: keys = [k for k in keys if any(k == q or (q not in keys and k.startswith(q)) for q in a)]
    with ProcessPoolExecutor(6) as pool:
        for k in pool.map(make, keys): print(k)


if __name__ == '__main__':
    main()
