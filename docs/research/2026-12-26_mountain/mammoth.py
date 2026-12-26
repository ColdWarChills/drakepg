#!/usr/bin/env python3
"""The mammoth with a cold: five pictures out of one set of parts. `python mammoth.py [walk breathe full sneeze_back blast]`;
they are written to <temp>/mask_mountain/mammoth.
World: px at 3 times size, y down, the ground at y = G. Every part is a set of closed outlines in world coordinates, so the light
(upper right) stays where it is however a head is turned."""
import sys, pathlib, random, math, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image
HERE = pathlib.Path(tempfile.gettempdir()) / "mask_mountain/mammoth"; HERE.mkdir(parents=True, exist_ok=True)
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[3] / "scripts"))
from climb_svg import shoot

INK = "#1a1322"
K = .92                             # all of it is painted this much smaller: the size the brief asks for
W, H, G = 2900, 2000, 1900          # the sheet; it is cut to the figure at the end
WOOL, SHADE, LIGHT, DEEP = "#6b4434", "#48302f", "#8d5f45", "#38262a"
BROW = "#3a2629"
SKIN, SKIN_S, SKIN_L = "#7d5344", "#563837", "#a06f55"
SORE, SORE_S, SORE_L = "#c4473f", "#8c2f38", "#de7259"
TUSK, TUSK_S, TUSK_L = "#e3d2ab", "#b59a72", "#f3e8cc"
FROST, FROST_S = "#cfdbe6", "#9fb2c8"
MUST, MUST_S, SLATE, SLATE_S = "#b98f3c", "#87652f", "#56627c", "#3b445c"

# ---- curves -------------------------------------------------------------------------------------------------------------------
def curve(pts, closed=False, n=14):
    """A smooth line through the points (centripetal Catmull-Rom); a point given with a third value 1 stays a corner."""
    P = [np.array(p[:2], float) for p in pts]; C = [len(p) > 2 and p[2] for p in pts]; N = len(P); out = []
    for i in range(N if closed else N - 1):
        b, c = P[i], P[(i + 1) % N]
        a = P[i - 1] if (closed or i > 0) and not C[i] else b - (c - b) * .5
        d = P[(i + 2) % N] if (closed or i + 2 < N) and not C[(i + 1) % N] else c + (c - b) * .5
        t0 = 0; t1 = t0 + max(np.linalg.norm(b - a), 1e-3) ** .5; t2 = t1 + max(np.linalg.norm(c - b), 1e-3) ** .5; t3 = t2 + max(np.linalg.norm(d - c), 1e-3) ** .5
        t = np.linspace(t1, t2, n, endpoint=False)[:, None]
        A1 = (t1 - t) / (t1 - t0) * a + (t - t0) / (t1 - t0) * b; A2 = (t2 - t) / (t2 - t1) * b + (t - t1) / (t2 - t1) * c; A3 = (t3 - t) / (t3 - t2) * c + (t - t2) / (t3 - t2) * d
        B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2; B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3
        out.append((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2)
    if not closed: out.append(P[-1][None])
    return np.vstack(out)

def even(line, n):
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; q = np.linspace(0, s[-1], n)
    return np.c_[np.interp(q, s, line[:, 0]), np.interp(q, s, line[:, 1])]

def normals(line):
    t = np.gradient(line, axis=0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9
    return np.c_[t[:, 1], -t[:, 0]]       # to the left of the way one goes (y down: a way to the left has it below... see tube)

class Tube:
    """A bent thing with a changing width: `wide` = [(where 0..1, full width), ...]."""
    def __init__(s, pts, wide, n=140, end=0):
        s.c = even(curve(pts, n=30), n); s.n = normals(s.c); u = np.linspace(0, 1, n)
        k = curve([(a * 1000, b) for a, b in wide], n=20); s.w = np.interp(u * 1000, k[:, 0], k[:, 1]) / 2
        s.a = s.c + s.n * s.w[:, None]; s.b = s.c - s.n * s.w[:, None]
        cap = []
        if end:                            # a round end
            t = s.c[-1] - s.c[-2]; t /= np.linalg.norm(t)
            for f in np.linspace(0, math.pi, 12)[1:-1]: cap.append(s.c[-1] + s.n[-1] * s.w[-1] * math.cos(f) + t * s.w[-1] * math.sin(f) * end)
        s.poly = np.vstack([s.a] + ([np.array(cap)] if cap else []) + [s.b[::-1]])
    def at(s, u, v):                       # v -1..1 across
        i = min(len(s.c) - 1, max(0, u * (len(s.c) - 1))); j = int(i); f = i - j; k = min(j + 1, len(s.c) - 1)
        q = lambda A: A[j] * (1 - f) + A[k] * f
        return q(s.c) + q(s.n) * q(s.w[:, None]) * v
    def ring(s, u, v0=-1, v1=1, bow=.03):  # a fold across it
        return np.array([s.at(u + bow * (1 - v * v), v) for v in np.linspace(v0, v1, 14)])
    def part(s, u0, u1):
        n = len(s.c) - 1; i, j = int(u0 * n), int(u1 * n) + 1
        r1 = s.ring(u1); r0 = s.ring(u0)
        return np.vstack([r0, s.b[i:j][:0], s.a[i:j], r1[::-1], s.b[i:j][::-1]])

def locks(line, sizes, long, way, seed=1, root=30, sway=.25):
    """Wool in clumps along a line: each hangs down `way` (a direction, or one for each end) and ends in a point, no two the same."""
    r = random.Random(seed); L = curve(line, n=30) if not isinstance(line, np.ndarray) else line
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]; tot = sum(sizes); q = 0; out = [L[0]]
    way = [np.array(w, float) / np.hypot(*w) for w in (way if isinstance(way[0], (tuple, list)) else (way, way))]
    at = lambda x: np.array([np.interp(x, s, L[:, 0]), np.interp(x, s, L[:, 1])])
    for k in sizes:
        a, b = at(q / tot * s[-1]), at((q + k) / tot * s[-1]); f = (q + k / 2) / tot; q += k
        d = way[0] * (1 - f) + way[1] * f; d /= np.hypot(*d); w = b - a; ln = long * (.45 + .55 * k) * r.uniform(.85, 1.15)
        tip = a + w * (.62 + sway * r.uniform(-1, 1)) + d * ln
        for c0, c1, c2 in ((a, a + d * ln * .62 - w * .10, tip), (tip, b + d * ln * .30 - w * .16, b)):
            for t in np.linspace(0, 1, 12)[1:]: out.append((1 - t) ** 2 * c0 + 2 * t * (1 - t) * c1 + t * t * c2)
    up = -(way[0] + way[1]) / 2 * root
    return np.vstack([out, (L + up)[::-1]])

# ---- the sheet ----------------------------------------------------------------------------------------------------------------
def d(P): 
    a = P if isinstance(P, list) else [P]; s = ""
    for p in a:
        x, y = p[:, 0], p[:, 1]
        if (x * np.roll(y, -1) - y * np.roll(x, -1)).sum() < 0: p = p[::-1]
        s += "M" + "L".join(f"{u:.1f} {v:.1f}" for u, v in p) + "Z"
    return s

class Sheet:
    def __init__(s): s.back, s.main, s.defs, s.k = [], [], [], 0
    def shape(s, P, fill, line=6, out=14, shade=None, light=None, sh=(34, -44), li=(-13, 17), inner=(), only=None, lit=None):
        """P in flat colour with a hard shadow side and a hard lit edge; `inner` = [(outline, colour)] cut to P; line = its thin ink."""
        s.k += 1; p = d(P); k = s.k
        s.defs.append(f'<clipPath id="c{k}"><path d="{p}"/></clipPath>')
        if out: s.back.append(f'<path d="{p}" stroke-width="{2 * out}"/>')
        g = ""
        if line: g += f'<path d="{p}" fill="{INK}" stroke="{INK}" stroke-width="{2 * line}" stroke-linejoin="round"/>'
        g += f'<g clip-path="url(#c{k})"><path d="{p}" fill="{fill}"/>'
        for q, c in inner: g += f'<path d="{d(q)}" fill="{c}"/>'
        if light:
            s.defs.append(f'<mask id="l{k}" maskUnits="userSpaceOnUse" x="0" y="0" width="{W}" height="{H}"><path d="{"M0 0H%dV%dH0Z" % (W, H) if lit is None else d(np.array(lit, float))}" fill="#fff"/><path d="{p}" transform="translate{li}" fill="#000"/></mask>')
            g += f'<path d="{p}" fill="{light}" mask="url(#l{k})"/>'
        if shade:
            s.defs.append(f'<mask id="s{k}" maskUnits="userSpaceOnUse" x="0" y="0" width="{W}" height="{H}"><path d="M0 0H{W}V{H}H0Z" fill="#fff"/><path d="{p}" transform="translate{sh}" fill="#000"/></mask>')
            g += f'<path d="{p}" fill="{shade}" mask="url(#s{k})"/>'
        s.main.append(g + "</g>")
        return k
    def flat(s, P, fill, clip=None, op=1):
        s.main.append(f'<path d="{d(P)}" fill="{fill}" opacity="{op}"' + (f' clip-path="url(#c{clip})"' if clip else "") + "/>")
    def ink(s, L, w=6, c=INK, clip=None, taper=True):
        """A drawn line, thick in its middle and thin at its ends."""
        L = even(np.array(L, float), 40); n = normals(L); u = np.linspace(0, 1, 40)
        k = (np.sin(u * math.pi) ** .6 * .85 + .15 if taper else np.ones(40)) * w / 2
        s.main.append(f'<path d="{d(np.vstack([L + n * k[:, None], (L - n * k[:, None])[::-1]]))}" fill="{c}" stroke="{c}" stroke-width="1" stroke-linejoin="round"' + (f' clip-path="url(#c{clip})"' if clip else "") + "/>")
    def svg(s):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W * K:.0f}" height="{H * K:.0f}" viewBox="0 0 {W} {H}"><defs>{"".join(s.defs)}</defs>'
                f'<g fill="{INK}" stroke="{INK}" stroke-linejoin="round">{"".join(s.back)}</g>{"".join(s.main)}</svg>')

def turn(P, deg=0, at=(0, 0), to=None, flip=False, sx=1, sy=1):
    P = np.array([p[:2] for p in P], float) if not isinstance(P, np.ndarray) else P
    c, s_ = math.cos(math.radians(deg)), math.sin(math.radians(deg)); q = (P - at) * (sx * (-1 if flip else 1), sy)
    return np.c_[q[:, 0] * c - q[:, 1] * s_, q[:, 0] * s_ + q[:, 1] * c] + (at if to is None else to)

def oval(x, y, rx, ry, a0=0, a1=360, n=48):
    t = np.radians(np.linspace(a0, a1, n, endpoint=a1 - a0 < 360)); return np.c_[x + rx * np.cos(t), y + ry * np.sin(t)]

# ---- the animal ---------------------------------------------------------------------------------------------------------------
def leg(S, top, foot, wt, wb, far=False, lift=0, seed=1, mid=None, tip=0):
    """A shaggy pillar; foot = (x, y of the sole); tip = how far the foot is tilted."""
    c = (SHADE, DEEP, None) if far else (WOOL, SHADE, LIGHT)
    fx, fy = foot; ank = (fx + 4, fy - 62)
    f = turn(curve([(-wb * .60, 0, 1), (-wb * .66, -34), (-wb * .50, -88), (0, -120), (wb * .48, -90), (wb * .54, -34), (wb * .5, 0, 1)], closed=True), tip, to=(fx, fy))
    nails = [turn(curve([(x - w, 2, 1), (x - w * .9, -30), (x, -42), (x + w * .9, -30), (x + w, 2, 1)], closed=True), tip, to=(fx, fy)) for x, w in ((-wb * .46, 19), (-wb * .19, 23), (wb * .11, 21))]
    S.shape(f, "#4a3537" if far else "#6a4c48", shade="#33252a" if far else "#4a3436", sh=(16, -16), inner=[(n, "#8f7a6c" if far else "#cdb797") for n in nails])
    for n in nails: S.ink(np.vstack([n[4:-10]]), 5, clip=S.k)
    m = mid or ((top[0] + ank[0]) / 2, (top[1] + ank[1]) / 2)
    t = Tube([top, m, ank], [(0, wt), (.5, (wt + wb) / 2 + 6), (1, wb * 1.02)])
    v = np.array([ank[0] - m[0], ank[1] - m[1]], float)
    fr = locks(np.vstack([t.at(1, -1), t.at(1.0, 0), t.at(1, 1)])[::(1 if t.at(1, -1)[0] < t.at(1, 1)[0] else -1)], [.7, 1, .6, .85], 44, tuple(v / np.hypot(*v) + (0, .5)), seed, 40); fr[:, 1] = np.minimum(fr[:, 1], fy - 14)
    q = [t.at(.50, -1.3), t.at(.56, -.3), t.at(.54, .5), t.at(.44, 1.3)]; q = q if q[0][0] < q[-1][0] else q[::-1]
    tier = locks(curve(q), [.8, .55, 1, .6, .8], 96, tuple(v / np.hypot(*v) + (.1, .3)), seed + 70, 700)
    S.shape([t.poly, fr], c[1], light=c[2] if not far else None, sh=(46, -10), li=(-13, 6), inner=[(tier, c[0])])
    S.main.insert(-1, "") ; k = S.k
    lo = np.array([t.at(u, 1 if t.at(.3, 1)[0] < t.at(.3, -1)[0] else -1) for u in np.linspace(0, .8, 24)]); sg = 1 if t.at(.3, 1)[0] < t.at(.3, -1)[0] else -1
    hi = np.array([t.at(u, sg * (.40 + .26 * ((u * 4.6 + .35) % 1) ** 1.6)) for u in np.linspace(0, .8, 160)])   # the shadow side ends in clumps too
    if not far: S.flat(np.vstack([lo, hi[::-1]]), c[1], k)

def mammoth(p):
    S = Sheet(); B = lambda P: turn(P, p.get("lean", 0), at=p.get("pivot", (1900, 1500)), sx=p.get("sx", 1), sy=p.get("sy", 1)) + p.get("shift", (0, 0))
    b1 = lambda x, y: tuple(B([(x, y)])[0])
    # the far side first
    ff, hf = p["far_fore"], p["far_hind"]
    leg(S, b1(1080, 1500), hf0 := ff[:2], 200, 168, True, seed=3, tip=ff[2] if len(ff) > 2 else 0)
    leg(S, b1(1720, 1520), hf[:2], 210, 172, True, seed=4)
    # tail
    T = Tube(B([(2150, 1240), (2215, 1290), (2232, 1390)]) + 0, [(0, 60), (1, 34)]); e = T.c[-1]
    S.shape([T.poly, locks(np.array([e + (-26, -8), e + (0, 2), e + (26, -8)]), [.8, 1, .6], 120, (p.get("tail", .15), 1), 9, 20)], WOOL, shade=SHADE, sh=(18, -8))
    leg(S, b1(1960, 1480), p["hind"][:2], 270, 190, seed=5, mid=p.get("hind_mid"))
    # the body: hump, falling back, skirt
    body = [(980, 1010), (1040, 860), (1170, 772), (1320, 760), (1500, 835), (1720, 960), (1950, 1075), (2100, 1195), (2165, 1350), (2140, 1500), (2060, 1590), (1500, 1610), (1060, 1590), (930, 1430), (920, 1200)]
    BO = B(curve(body, closed=True))
    sk = B(curve([(925, 1440), (1060, 1560), (1300, 1590), (1600, 1585), (1900, 1570), (2110, 1500)]))
    skirt = locks(sk, [.8, 1, .6, .95, .5, 1, .75, .55, 1, .7, .9, .5, .8], 150, ((-.12, 1), (.28, 1)), 11, 60)
    rump = locks(B(curve([(2060, 1140), (2150, 1270), (2172, 1400), (2130, 1520)])), [.7, 1, .8, .6], 84, ((1, .7), (.4, 1)), 12, 50)
    hump = locks(B(curve([(1290, 757), (1420, 790), (1560, 868), (1700, 948)])), [.8, .55, 1, .6, .9], 62, ((1, -.12), (1, .30)), 14, 40)
    chest = locks(B(curve([(940, 1130), (915, 1260), (925, 1400), (1000, 1520)])), [.8, 1, .7, .9], 92, ((-.35, 1), (-.1, 1)), 13, 50)
    # three coats of wool over the shadow: each ends in clumps
    c1 = locks(B(curve([(1060, 1330), (1200, 1440), (1420, 1395), (1650, 1460), (1880, 1400), (2090, 1440), (2230, 1330)])), [1, .6, .9, .5, 1, .7, .55, 1, .65, .9, .6], 135, ((.0, 1), (.3, 1)), 21, 900)
    c2 = locks(B(curve([(1180, 1010), (1330, 1080), (1530, 1070), (1740, 1165), (1940, 1190), (2140, 1290), (2250, 1290)])), [.9, .55, 1, .6, .85, .5, 1, .7, .8], 105, ((.15, 1), (.4, 1)), 22, 700)
    S.shape([BO, skirt, rump, hump, chest], SHADE, inner=[(c1, WOOL), (c2, LIGHT)], light="#c58a5c", li=(-10, 13), lit=B([(300, 400), (2600, 400), (2600, 1500), (2000, 1470), (300, 1300)]))
    k = S.k
    r = random.Random(5)
    for x, y, l, w in ((1330, 1180, 120, 7), (1370, 1215, 80, 5), (1590, 1235, 130, 7), (1640, 1275, 84, 5), (1880, 1300, 110, 7), (1240, 1505, 96, 6), (1480, 1530, 100, 6), (1770, 1520, 104, 6), (2010, 1500, 90, 6), (1450, 905, 80, 6), (1490, 930, 56, 5), (1790, 1050, 80, 6)):
        S.ink(B(curve([(x, y), (x + l * .04, y + l * .55), (x + l * .32, y + l)])), w, SHADE if y < 1450 else DEEP, k)
    # frost lies on hump and back
    fr = locks(B(curve([(1120, 850), (1260, 822), (1420, 868), (1600, 960), (1790, 1052), (1960, 1130), (2060, 1190)])), [.6, 1, .5, .8, .45, 1, .55, .7, .4, .6], 58, ((.0, 1), (.25, 1)), 31, 300)
    S.flat(fr, FROST_S, k); S.flat(fr + (16, -24), FROST, k)
    leg(S, b1(1140, 1470), p["fore"][:2], 262, 186, seed=6, mid=p.get("fore_mid"), tip=p["fore"][2] if len(p["fore"]) > 2 else 0)
    sh = locks(B(curve([(1010, 1460), (1080, 1520), (1190, 1530), (1320, 1470)])), [.8, 1, .6, .9], 165, (.05, 1), 41, 110)
    S.shape(sh, WOOL, line=0, out=0)
    if "neck" in p: neck(S, p)
    p.get("head_fn", head)(S, p)
    if p.get("heap"):                        # snow shoved together by a braced foot
        x = p["heap"]; S.shape(curve([(x - 170, G + 4, 1), (x - 150, G - 40), (x - 92, G - 58), (x - 48, G - 104), (x + 6, G - 78), (x + 34, G - 30), (x + 110, G + 4, 1)], closed=True), FROST, shade=FROST_S, sh=(16, -22)); S.ink(oval(x - 40, G - 50, 34, 24, 190, 300), 6, "#8fa5c0")
    return S

def neck(S, p):
    """Wrung like a cloth: from the chest up and round to the other side, the wool pulled into slanting folds."""
    T = Tube(p["neck"], p["neck_wide"], n=160); fr = locks(np.vstack([T.at(u, 1) for u in np.linspace(.30, .80, 20)][::-1]) if T.at(.5, 1)[0] < T.at(.5, -1)[0] else np.vstack([T.at(u, -1) for u in np.linspace(.30, .80, 20)][::-1]), [.7, 1, .6, .9, .7], 84, (-.8, .7), 91, 30)
    S.shape([T.poly, fr], WOOL, line=0, shade=SHADE, sh=(50, -26)); k = S.k; sg = 1 if T.at(.5, 1)[0] < T.at(.5, -1)[0] else -1
    for u, v0, v1 in ((.40, 1, -.5), (.50, 1, -.9), (.60, .95, -.9), (.70, 1, -.8), (.80, 1, -.6)):      # each fold runs slanting up and round
        c = lambda g: np.array([T.at(min(.99, u + .20 * (v0 - v) / 2 + g * (max(0, 1 - ((v - (v0 + v1) / 2) / ((v0 - v1) / 2)) ** 2)) ** .7 - .05 * (1 - v * v)), sg * v) for v in np.linspace(v0, v1, 30)])
        S.flat(np.vstack([c(0), c(.045)[::-1]]), SHADE, k); S.ink(c(0), 10, DEEP, k)

def eye(S, F, x, y, w, h, how, side):
    """how: 0..1 = how far the lid is down; 2 = squeezed shut. side -1: the far one."""
    if how == 2:                             # squeezed shut: a thick fold, creases running away from it
        S.shape(F(curve([(x - w * 1.25, y - 6), (x - w * .5, y - h * .85), (x + w * .6, y - h * .85), (x + w * 1.3, y - 4), (x + w * .6, y + h * .85), (x - w * .55, y + h * .8)], closed=True)), "#8f5a4b", line=0, out=0, shade="#6b413b", sh=(8, -16))
        s = side
        S.ink(F(curve([(x + s * w * 1.05, y - h * .72), (x - s * w * .1, y - h * .12), (x - s * w * .95, y + h * .02, 1), (x - s * w * .1, y + h * .18), (x + s * w * 1.0, y + h * .62)])), 19)
        for a, b in ((-.95, -.35), (.1, .1), (1.0, .45)): S.ink(F(curve([(x + s * w * 1.25, y + h * a * .8), (x + s * w * 1.5, y + h * (a * .9)), (x + s * w * 1.82, y + h * a * 1.15)])), 8)
        return
    # sore rims and a heavy bag under it
    S.shape(F(curve([(x - w * 1.15, y - 4), (x - w * .5, y - h * .95), (x + w * .6, y - h * .95), (x + w * 1.18, y), (x + w * .75, y + h * 1.22), (x - w * .6, y + h * 1.25)], closed=True)), "#a4604f", line=0, out=0, shade="#7c433f", sh=(10, -20))
    q = F(curve([(x - w, y - 2, 1), (x - w * .6, y - h * .62), (x + w * .1, y - h * .82), (x + w * .75, y - h * .55), (x + w, y + 2, 1), (x + w * .6, y + h * .66), (x, y + h * .86), (x - w * .62, y + h * .64)], closed=True))
    S.shape(q, "#e9b93a", line=6, out=0, inner=[(F(oval(x + w * .55, y + h * .9, w * .9, h * .5)), "#c98f2b")]); k = S.k
    S.flat(F(oval(x - w * .22, y + h * .18, w * .17, h * .62)), INK, k)
    yl = y - h * .82 + h * 1.6 * how; o = -side * 8     # the lid, lower on the outside
    lid = F(curve([(x - w * 1.3, yl + o * 1.6, 1), (x, yl + 3), (x + w * 1.3, yl - o * 1.6, 1), (x + w * 1.4, y - h * 1.6, 1), (x - w * 1.4, y - h * 1.6, 1)], closed=True))
    S.flat(lid, "#8f5a4b", k); S.ink(F(curve([(x - w * 1.02, yl + o * 1.3), (x, yl + 3), (x + w * 1.02, yl - o * 1.3)])), 13, clip=None, taper=False)
    S.ink(F(curve([(x - w * .8, y + h * 1.22), (x, y + h * 1.38), (x + w * .8, y + h * 1.16)])), 6)

def head(S, p):
    """In its own measure (0, 0 = between the eyes), looking to the left, half towards us; F puts it where it belongs."""
    hd = p["head"]; F = lambda P: turn(P, hd.get("deg", 0), to=hd["at"], flip=hd.get("flip", False), sx=hd.get("sx", 1), sy=hd.get("sy", 1))
    down = lambda a, b: tuple(np.array(a) + np.array(b)); fl = -1 if hd.get("flip") else 1
    puff = p.get("puff", 0); ear = p.get("ear", 0)
    scarf(S, p, F)
    def root(T):                             # it grows out from under a lip of wool
        q = [T.at(.02, 1.25), T.at(.045, 0), T.at(.02, -1.25)]; q = q if q[0][0] < q[-1][0] else q[::-1]; t = T.c[8] - T.c[0]; t = t / np.hypot(*t); L = curve(q)
        f = locks(L, [.7, 1, .6], 46, tuple(t), 77, 12); S.shape([f, curve([q[0], q[1] - t * 58, q[2], q[1] + t * 14], closed=True)], WOOL, line=0, out=0); S.flat(curve([q[0] - t * 4, q[1] - t * 60, q[2] - t * 4, q[1] + t * 14], closed=True), WOOL); S.ink(f[:67], 7, taper=False)
    def tusk(near):
        far_long = not p.get("long_near", False); is_long = near != far_long
        if is_long:
            T = Tube(F([(-128, 150), (-190, 300), (-315, 385), (-455, 350), (-530, 220), (-505, 75)] if not near else [(158, 176), (150, 370), (20, 505), (-180, 505), (-335, 385), (-372, 205)]), [(0, 84), (.3, 80), (.7, 52), (1, 7)])
            S.shape(T.poly, TUSK, line=7, shade=TUSK_S, light=TUSK_L, sh=(15, -20), li=(-7, 9))
            root(T)
            for u in (.16, .24, .33): S.ink(T.ring(u, -.95, -.1, .02), 5, "#8d7350")
        else:
            T = Tube(F([(72, 170), (66, 270), (12, 362)] if near else [(-128, 150), (-180, 262), (-262, 326)]), [(0, 88), (1, 74)])
            a, b, t = T.a[-1], T.b[-1], (T.c[-1] - T.c[-4]); t = t / np.hypot(*t)
            j = np.array([a, a * .8 + b * .2 + t * 34, a * .62 + b * .38 + t * 6, a * .38 + b * .62 + t * 40, a * .2 + b * .8 + t * 10, b])
            S.shape(np.vstack([T.a, j[1:-1], T.b[::-1]]), TUSK, line=7, shade=TUSK_S, light=TUSK_L, sh=(15, -20), li=(-7, 9), inner=[(np.vstack([a - t * 22, a * .7 + b * .3 + t * 4, a * .5 + b * .5 - t * 20, a * .25 + b * .75 + t * 8, b - t * 20, j[::-1]]), "#8d7350")])
            S.ink(np.array([T.at(.95, .3), T.at(.8, .1), T.at(.72, .3), T.at(.55, .12)]), 5, "#6d5638"); root(T)
    def earf(near):
        s = 1 if near else -1; at = (196, -92) if near else (-150, -110); a = ear * (62 if near else 74)
        P = [(-22, -46), (50, -74), (120, -20), (132, 80), (84, 172), (18, 190, 1), (-10, 110), (-30, 30)]; I = [(12, -20), (62, -34), (96, 20), (96, 84), (60, 134), (20, 140), (8, 60)]
        k = .78 if not near else 1.0
        Q = lambda R, c=True: F(turn(np.array([(s * u, v) for u, v in curve(R, closed=c)]) * k * (1 + .22 * ear), -s * a, to=at))
        E = Q(P); 
        t = locks(Q([(128, 60), (100, 150), (30, 196)], False), [1, .7, .9], 62, tuple(F([(at[0] , at[1]), ]).ravel() * 0 + (.1, 1)) if not ear else tuple((E[0] - Q([(0, 0), (1, 1)], False)[0]) * 0 + Q([(60, 60), (110, 190)], False)[-1] - Q([(60, 60), (110, 190)], False)[0]), 51, 30)
        S.shape([E, t], WOOL if near else SHADE, line=8, shade=SHADE if near else DEEP, light=LIGHT if near else None, sh=(20, -22), inner=[(Q(I), "#7d4c49" if near else "#5f3a3d")])
        S.ink(Q([(30, 0), (66, 40), (60, 100)], False), 6, "#5a3336")
    earf(False)
    tr = p["trunk_fn"]
    tusk(False)
    # skull: high dome, cheeks, jaw
    c = puff
    HO = [(236, 70), (232, -110), (176, -285), (62, -392), (-52, -372), (-138, -258), (-178, -120), (-186 - 16 * c, 10), (-190 - 42 * c, 120), (-150 - 30 * c, 214), (-40, 268), (100 + 14 * c, 284 + 24 * c), (206 + 52 * c, 220 + 20 * c), (244 + 44 * c, 140)]
    mouth = p.get("mouth", 0)
    if mouth:                                # the jaw falls open under the trunk
        J = F(curve([(-120, 200), (-132, 390), (-60, 500), (56, 500), (160, 410), (196, 200)], closed=True)); 
        beard = locks(F(curve([(-116, 420), (-50, 496), (66, 496), (150, 410)])), [.7, 1, .8, .6], 110, tuple((F([(0, 0), (30 * fl, 100)])[1] - F([(0, 0), (0, 0)])[0]) + np.array([0, 60])), 63, 30)
        S.shape([J, beard], WOOL, line=8, shade=SHADE, sh=(26, -26), inner=[])
        M = F(curve([(-112, 330), (-70, 268), (0, 292), (70, 262), (140, 306), (158, 372), (112, 420), (40, 396), (-24, 432), (-92, 402)], closed=True))
        S.shape(M, "#ece0c4", line=11, out=0, shade="#b8a88c", sh=(10, -16)); k = S.k
        S.ink(F(curve([(-116, 352), (-50, 340), (20, 350), (90, 334), (160, 350)])), 11, INK, k, False)
        for x, y0, y1 in ((-66, 260, 430), (-14, 270, 440), (40, 260, 420), (92, 250, 430)): S.ink(F(curve([(x, y0), (x + 5, 344), (x - 3, y1)])), 8, INK, k, False)
    dome = F(curve(HO, closed=True)); dn = lambda x, y: tuple(F([(0, 0), (x, y)])[1] - F([(0, 0)])[0])
    jaw = locks(F(curve([(242 + 40 * c, 120), (214 + 50 * c, 226 + 14 * c), (110 + 14 * c, 280 + 20 * c), (10, 268)])), [.8, 1, .55, .95, .6, .8], 120 if not mouth else 70, tuple(np.array(dn(18, 100)) * .6 + (0, 60)), 61, 60)
    top = locks(F(curve([(-10, -390), (70, -392), (168, -298), (222, -170)])), [.6, 1, .7, .9], 74, (dn(100, -46), dn(100, 40)), 62, 40)
    li = locks(F(curve([(10, -180), (120, -110), (180, 0), (300, 30)])), [.8, 1, .6, .8, .5], 84, tuple(np.array(dn(10, 100)) * .7 + (0, 40)), 64, 500) if not hd.get("flip") else locks(F(curve([(-200, -200), (-60, -180), (90, -210), (260, -230)])), [.8, 1, .6, .8, .5], 70, dn(6, 100), 64, 500)
    sd = locks(F(curve([(-240, -40), (-150, 110), (0, 200), (150, 170), (330, 120)] if not hd.get("flip") else [(-330, 150), (0, 190), (120, 60), (170, -150), (150, -420)])), [.8, 1, .6, .9, .5, .8], 70, dn(20, 100), 65, 900)
    S.shape([dome, jaw, top], SHADE, line=10, inner=[(sd, WOOL), (li, LIGHT)]); k = hk = S.k
    if puff:                                 # a cheek full of air, tight
        ch = F(oval(150 + 24 * c, 150, 96 + 22 * c, 92 + 16 * c)); S.shape(ch, "#8d5a4a", line=0, out=0, shade="#6b413b", light="#b57d66", sh=(18, -26), li=(-16, 20)); S.ink(F(oval(150 + 24 * c, 150, 96 + 22 * c, 92 + 16 * c, -20, 215)), 9)
    # the hair on the brow
    ey = p.get("eyes", .55)
    tr(S, p, F)
    eye(S, F, 88, 4, 70, 54, ey, 1); eye(S, F, -146, 0, 45, 49, ey, -1)
    up = p.get("brow", 0)
    fringe = locks(F(curve([(-186, -150), (-120, -122), (-40, -112), (40, -116), (130, -128), (214, -170)])), [.8, .6, 1, .55, .9, .6], 84 - 34 * up, (dn(-20, 100), dn(26, 100)), 67, 10)
    cap = F(curve([(-186, -150, 1), (-120, -122), (-40, -112), (40, -116), (130, -128), (214, -170, 1), (168, -270), (60, -420), (-70, -400), (-160, -250)], closed=True))
    S.shape([fringe, cap], BROW, line=0, out=0); S.main[-1] = f'<g clip-path="url(#c{hk})">' + S.main[-1] + '</g>'; k = S.k
    S.ink(fringe[:133], 6, taper=False)
    for a, b, q in ((-60, -300, -96), (6, -320, -8), (76, -300, 92), (120, -270, 160)): S.ink(F(curve([(a, b), ((a + q) / 2 + 6, -180), (q, -118)])), 7, "#5a3d3a", k)
    # frost on the crown
    f = locks(F(curve([(-190, -230), (-90, -300), (30, -318), (130, -250), (250, -160)])), [.6, 1, .5, .8, .6], 50, dn(8, 100), 66, 300); k = hk; S.flat(f, FROST_S, k); S.flat(f + np.array([14, -20]), FROST, k)
    if not mouth and not puff: S.ink(F(curve([(140, 206), (176, 190), (210, 206)])), 9)
    tusk(True); earf(True)

def band(T, S, u0=0, u1=1, n=9, line=8):
    """A knitted thing: stripes of mustard and slate, a shadow side, ribs."""
    inner = []
    for i in range(n):
        a, b = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n
        if i % 2: inner.append((np.vstack([T.ring(a), T.ring(b)[::-1]]), SLATE))
    S.shape(T.poly, MUST, line=line, inner=inner, shade="#5f4a34", sh=(12, -20)); k = S.k
    for v in np.linspace(-.5, .5, 2): S.ink(np.array([T.at(u, v) for u in np.linspace(.01, .99, 40)]), 3.5, "#4a3a33", k, False)

def scarf(S, p, F):
    sc = p["scarf"]
    for pts, w in sc["ends"]:
        T = Tube(pts, [(0, w * .72), (.4, w * .95), (1, w * 1.1)]); n = 5
        fr = []
        t = T.c[-1] - T.c[-6]; t /= np.hypot(*t)
        for v in np.linspace(-.86, .86, n):
            q = T.at(1, v); m = np.array([t[1], -t[0]]) * 8; fr.append(np.vstack([q - m - t * 14, q - m * 1.15 + t * 30, q + t * 44, q + m * 1.15 + t * 30, q + m - t * 14]))
        S.shape(fr, MUST_S, line=5); band(T, S, n=5)
    band(Tube(sc["neck"], [(0, 108), (.3, 132), (.75, 138), (1, 118)]), S, n=7)

# ---- four trunks --------------------------------------------------------------------------------------------------------------
def folds(S, T, us, k, w=6, c="#4a2f30"):
    for i, u in enumerate(us): S.ink(T.ring(u, -1, .35 if i % 3 else .8, .02), w, c, k)

def trunk_hang(S, p, F):
    r = F([(-40, -165), (-52, 60)]); T = Tube([tuple(r[0]), tuple(r[1])] + p["trunk"], [(0, 150), (.25, 156), (.6, 116), (.9, 84), (1, 92)], end=.45)
    S.shape(T.poly, SKIN, line=8, shade=SKIN_S, light=SKIN_L, sh=(30, -18), li=(-14, 6), inner=[(np.vstack([T.ring(.84), T.poly[len(T.a) - 23:len(T.a) + 33]]), SORE)]); k = S.k
    S.flat(np.vstack([T.ring(.84, -1, 1), T.ring(1, -1, 1)[::-1]]), SORE, k)
    folds(S, T, (.17, .24, .31, .38, .45, .52, .59, .66, .73, .79), k)
    lo = np.array([T.at(u, 1) for u in np.linspace(.84, 1, 20)]); li = np.array([T.at(u, .45) for u in np.linspace(.84, 1, 20)])
    ho = np.array([T.at(u, -1) for u in np.linspace(.84, 1, 20)]); hi = np.array([T.at(u, -.72) for u in np.linspace(.84, 1, 20)])
    A, B_ = (lo, li), (ho, hi)
    if lo[:, 1].mean() < ho[:, 1].mean(): A, B_ = (ho, np.array([T.at(u, -.45) for u in np.linspace(.84, 1, 20)])), (lo, np.array([T.at(u, .72) for u in np.linspace(.84, 1, 20)]))
    S.flat(np.vstack([A[0], A[1][::-1]]), SORE_S, k); S.flat(np.vstack([B_[0], B_[1][::-1]]), SORE_L, k); folds(S, T, (.89, .94), k, 5, "#7c2a35")
    # nostril and icicle
    e = T.c[-1]; t = T.c[-1] - T.c[-3]; t /= np.hypot(*t); n = np.array([t[1], -t[0]])
    m = np.array([[0, 0]]) + e + t * 10
    S.flat(turn(oval(0, 0, 11, 24), math.degrees(math.atan2(t[1], t[0])), to=tuple(e + t * 12)), "#4a1a2a", None)
    if p.get("ice"):
        x, y = p["ice"]
        S.shape(curve([(x - 27, y, 1), (x - 21, y + 44), (x - 5, y + 118, 1), (x + 13, y + 48), (x + 25, y - 2, 1)], closed=True), "#9cc4e4", line=6, shade="#6b98c4", light="#e8f4fb", sh=(12, -4), li=(-11, 0))

def trunk_balloon(S, p, F):
    """Swollen: `trunk` = its middle line from the face on, `wide` = its widths; the skin is stretched where it is thick."""
    r = F([(-40, -165), (-58, 60)]); T = Tube([tuple(r[0]), tuple(r[1])] + p["trunk"], p["wide"], n=220, end=p.get("end", .5)); t = p["tight"]
    c = ("#c07a68", "#8c4c4c", "#dfa088") if t == 2 else ("#99624f", "#6b433f", "#c08a6e")
    a, z = p["sore"]
    S.shape(T.poly, c[0], line=9, shade=c[1], light=c[2], sh=p.get("sh", (60, -60)), li=p.get("li", (-34, 40)))
    k = S.k
    q = np.vstack([T.ring(a), T.ring(1)[::-1]])
    S.flat([q, T.poly[len(T.a) - int(220 * (1 - a)):len(T.a) + 10 + int(220 * (1 - a))]], SORE, k)
    S.flat(np.vstack([[T.at(u, z) for u in np.linspace(a, 1, 20)], [T.at(u, z * .3) for u in np.linspace(1, a, 20)]]), SORE_S, k)
    # folds: close together where it is thin, pulled into short arcs where it is thick
    folds(S, T, p["folds"], k)
    for u, v0, v1 in p.get("arcs", ()): S.ink(T.ring(u, v0, v1, .05), 6, c[1], k)
    for u0, u1, v in p.get("pleats", ()): S.ink(np.array([T.at(u, v) for u in np.linspace(u0, u1, 20)]), 7, "#5e3038", k)
    if t == 2:
        for i, u in enumerate((.45, .50, .555, .61, .665, .72, .77, .81)):
            f = lambda v0, v1: np.array([T.at(u + .075 * (1 - v * v), v) for v in np.linspace(v0, v1, 24)])
            S.ink(f(-1, -.50 + .22 * (i % 2)), 13, c[1], k); S.ink(f(.62 - .2 * (i % 3), 1), 10, c[1], k)
    if "gleam" in p:                         # the lit side of a tight skin: two hard spots
        for P in p["gleam"]: S.flat(curve(P, closed=True), "#f6d9c4", k)
    for u, v, l in p.get("hairs", ()):       # a few hairs that stand on end
        o = T.at(u, v); w = o - T.at(u, 0); w /= np.hypot(*w); m = np.array([-w[1], w[0]]); S.ink(curve([o - w * 14, o + w * l * .5 + m * 5, o + w * l - m * 9]), 11, INK)
    e = T.c[-1]; w = T.c[-1] - T.c[-4]; w /= np.hypot(*w)
    S.flat(turn(oval(0, 0, 8, p.get("nose", 20)), math.degrees(math.atan2(w[1], w[0])), to=tuple(e + w * p.get("nose_at", 8))), "#4a1a2a")
    if p.get("ice"):
        x, y = p["ice"]
        S.shape(curve([(x - 24, y, 1), (x - 19, y + 40), (x - 3, y + 100, 1), (x + 13, y + 44), (x + 23, y - 2, 1)], closed=True), "#9cc4e4", line=6, shade="#6b98c4", light="#e8f4fb", sh=(12, -4), li=(-11, 0))

def trunk_horn(S, p, F):
    r = F([(-40, -165), (-58, 60)]); T = Tube([tuple(r[0]), tuple(r[1])] + p["trunk"], p["wide"], n=200)
    e = T.c[-1]; w = T.c[-1] - T.c[-4]; w /= np.hypot(*w); deg = math.degrees(math.atan2(w[1], w[0])); hw = T.w[-1]
    lip = turn(curve([(math.cos(a) * 62 * (1 + .10 * math.sin(a * 5)), math.sin(a) * (hw + 12) * (1 + .035 * math.sin(a * 4 + 1))) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], closed=True), deg, to=tuple(e))
    S.shape([T.poly], SKIN, line=9, shade=SKIN_S, light=SKIN_L, sh=(16, -40), li=(-8, 22)); k = S.k
    S.flat(np.vstack([T.ring(.80, bow=-.03), T.ring(1, bow=0)[::-1]]), SORE, k)
    S.flat(np.vstack([[T.at(u, -1) for u in np.linspace(.78, 1, 20)], [T.at(u, -.45) for u in np.linspace(1, .78, 20)]]), SORE_S, k)
    S.flat(np.vstack([[T.at(u, 1) for u in np.linspace(.78, 1, 20)], [T.at(u, .74) for u in np.linspace(1, .78, 20)]]), SORE_L, k)
    for u in (.2, .27, .34, .41, .48, .55, .62, .69): S.ink(T.ring(u, -1, .5, -.02), 7, "#4a2f30", k)
    for v in (-.5, 0, .5): S.ink(np.array([T.at(u, v) for u in np.linspace(.76, .93, 12)]), 6, "#7c2a35", k)
    S.shape(lip, SORE_L, line=8, shade=SORE, sh=(10, -26)); 
    S.shape(turn(oval(0, 0, 38, hw - 14), deg, to=tuple(e + w * 4)), "#4a1a2a", line=5, out=0, inner=[(turn(oval(-34, 0, 38, hw - 30), deg, to=tuple(e)), "#2c1020")])
    p["mouth_at"] = tuple(e)

# ---- the four moments ---------------------------------------------------------------------------------------------------------
def walk():
    return dict(fore=(1050, G), far_fore=(1250, G), hind=(2010, G), far_hind=(1690, G), head=dict(at=(850, 1060), deg=-5), eyes=.56,
                scarf=dict(neck=[(1210, 880), (1230, 1060), (1160, 1250), (1000, 1390), (860, 1400)], ends=[([(1170, 1240), (1260, 1370), (1275, 1540)], 118)]),
                trunk_fn=trunk_hang, trunk=[(770, 1330), (740, 1560), (690, 1700), (590, 1735)], ice=(588, 1766))

def breathe():
    return dict(sy=1.07, sx=1.02, lean=7, pivot=(1990, 1650), fore=(1030, G - 4), far_fore=(1220, G), hind=(2010, G), far_hind=(1740, G), head=dict(at=(870, 900), deg=13), eyes=.42, puff=.75, ear=.35, brow=.4,
                scarf=dict(neck=[(1235, 740), (1255, 920), (1175, 1110), (1010, 1235), (860, 1235)], ends=[([(1180, 1110), (1290, 1230), (1320, 1390)], 118)]),
                trunk_fn=trunk_balloon, trunk=[(700, 1010), (565, 985), (440, 890), (385, 740), (420, 610)], wide=[(0, 140), (.26, 158), (.40, 205), (.62, 275), (.80, 190), (.92, 92), (1, 98)], tight=1, sore=(.88, -.9), sh=(34, -40), li=(-20, 24),
                folds=(.24, .29, .34, .84), arcs=((.42, -1, -.35), (.5, -1, -.5), (.5, .55, 1), (.6, -1, -.55), (.7, -1, -.45), (.7, .5, 1)))

def full():
    return dict(sy=1.13, sx=1.05, lean=11, pivot=(1990, 1650), fore=(935, G - 215, 26), fore_mid=(905, 1440), far_fore=(1230, G), hind=(2020, G), far_hind=(1760, G), head=dict(at=(990, 830), deg=37), eyes=2, puff=1, ear=1, brow=.8, tail=-.6,
                scarf=dict(neck=[(1330, 760), (1320, 930), (1210, 1090), (1040, 1180), (900, 1140)], ends=[([(1215, 1080), (1330, 1190), (1370, 1350)], 118)]), trunk_last=True,
                trunk_fn=trunk_balloon, trunk=[(795, 940), (660, 900), (395, 620), (190, 400), (130, 330)], wide=[(0, 140), (.20, 146), (.32, 136), (.385, 210), (.48, 560), (.61, 735), (.745, 600), (.86, 190), (.905, 70), (.945, 84), (1, 128)], end=.3, tight=2, sore=(.893, -.9), hairs=[(.56, -1, 60), (.60, -1, 78), (.635, -1, 52), (.72, 1, 56), (.69, 1, 40)],
                gleam=[[(500, 372), (590, 422), (640, 520), (634, 600), (592, 540), (540, 450)]],
                folds=(.22, .26, .30), pleats=[(.35, .44, v) for v in ()] + [(.37, .46, v) for v in (-.6, -.1, .5)] + [(.79, .885, v) for v in (-.75, -.35, .1, .5, .8)], nose=34, nose_at=6)

def sneeze_back():
    return dict(heap=2230, lean=13, pivot=(2010, 1640), fore=(800, 1400, 34), fore_mid=(900, 1290), far_fore=(1010, 1560, 30), hind=(2060, G), far_hind=(1800, G), head=dict(at=(1330, 610), deg=14, flip=True), eyes=2, mouth=1, long_near=True, ear=.9, brow=.6, tail=2.2,
                neck=[(1330, 1330), (1130, 1180), (1050, 960), (1120, 760), (1300, 660)], neck_wide=[(0, 420), (.3, 480), (.6, 440), (1, 420)],
                scarf=dict(neck=[(1010, 560), (1035, 760), (1150, 930), (1370, 1000)], ends=[([(1040, 650), (900, 600), (790, 500), (640, 520)], 120)]),
                trunk_fn=trunk_horn, trunk_last=True, trunk=[(1470, 700), (1620, 700), (1800, 660), (2030, 715)], wide=[(0, 150), (.25, 140), (.5, 120), (.72, 150), (.88, 250), (1, 420)])

AIR = ("#a3c5e2", "#cfe2f1", "#f7fbfe", "#7aa4ce")

def blast():
    S = Sheet(); Y = 1000; WHITE, PALE, MID, DARK, LINE = "#f6f9fb", "#cddfee", "#92b1d1", "#5f83b0", "#3f6290"
    def billow(long, wide, tops, lows, front, seed):
        """A cone whose edges roll: every lobe leans forward and is bigger than the one behind it; the head is a few great lobes."""
        r = random.Random(seed); hw = lambda x: wide * (66 + 455 * (x / 1900) ** .85); o = [(26, Y - wide * 74)]
        def lobes(xs, sg):
            q = []
            for x0, x1 in zip(xs, xs[1:]):
                x0, x1 = x0 * long, x1 * long; w = x1 - x0; h = w * r.uniform(.30, .42)
                q += [(x0, Y + sg * hw(x0) * .92, 1), (x0 + w * .22, Y + sg * (hw(x0) + h * .62)), (x0 + w * .60, Y + sg * (hw(x1) * .55 + hw(x0) * .45 + h)), (x0 + w * .98, Y + sg * (hw(x1) + h * .55)), (x0 + w * 1.10, Y + sg * (hw(x1) + h * .02))]
            return q
        up, lo = lobes(tops, -1), lobes(lows, 1); xe = tops[-1] * long; f = []; y0 = Y - hw(xe) * .92; tot = 2 * hw(xe) * .92; y = y0
        for i, (k, out) in enumerate(front):
            h = tot * k; f += [(xe + (30 if i else 60) * long, y, 1), (xe + out * .62, y - h * .02), (xe + out, y + h * .42), (xe + out * .74, y + h * .94)]; y += h
        return curve(o + up + f + [(xe + 20, y, 1)] + lo[::-1] + [(26, Y + wide * 74)], closed=True)
    A = billow(1.0, 1.0, (120, 330, 610, 1000, 1500), (150, 420, 760, 1130, 1500), ((.30, 330), (.22, 250), (.28, 380), (.20, 270)), 4)
    B_ = billow(.90, .70, (260, 520, 900, 1430), (300, 640, 1000, 1430), ((.34, 280), (.36, 360), (.30, 240)), 9)
    C = billow(.74, .42, (420, 760, 1340), (380, 860, 1340), ((.55, 330), (.45, 250)), 12)
    S.shape(A, MID, line=0, shade=DARK, sh=(-10, -62)); k = S.k
    for q, c, sh, w in ((B_, PALE, "#abc5de", 7), (C, WHITE, "#dfeaf3", 0)): S.shape(q, c, line=0, out=0, shade=sh, sh=(-8, -44)); S.main[-1] = f'<g clip-path="url(#c{k})">' + S.main[-1] + "</g>"
    for P in ([(330, Y - 40), (760, Y - 84), (1180, Y - 150)], [(260, Y + 46), (700, Y + 92), (1040, Y + 150)], [(900, Y - 6), (1300, Y + 8), (1640, Y + 20)]): S.ink(curve(P), 9, "#a9c4de", k)
    for P in ([(980, Y - 296), (1080, Y - 330), (1170, Y - 290), (1190, Y - 220)], [(1240, Y + 300), (1350, Y + 330), (1440, Y + 280), (1450, Y + 200)], [(1560, Y - 160), (1660, Y - 150), (1700, Y - 60), (1660, Y + 10)], [(700, Y + 196), (780, Y + 222), (850, Y + 190)]): S.ink(curve(P), 11, LINE, k)
    def clump(x, y, w, h, seed):
        r = random.Random(seed); m = lambda: r.uniform(.9, 1.12)
        P = curve([(x - w * 2.1, y - h * .1, 1), (x - w * .9, y - h * .62 * m()), (x - w * .5, y - h * .74, 1), (x - w * .1, y - h * 1.08 * m()), (x + w * .45, y - h * .78, 1), (x + w * .95 * m(), y - h * .30), (x + w * .72, y + h * .22, 1), (x + w * .50, y + h * .84 * m()), (x - w * .12, y + h * .70, 1), (x - w * .55, y + h * .80 * m()), (x - w * .95, y + h * .30)], closed=True)
        S.shape(P, PALE, line=0, out=12, shade=MID, light=WHITE, sh=(w * .12, -h * .62), li=(-w * .18, h * .30))
    for i, a in enumerate(((2060, Y - 430, 96, 74), (2170, Y - 60, 120, 90), (2080, Y + 420, 100, 76), (2420, Y - 250, 76, 58), (2430, Y + 180, 84, 64), (2330, Y - 600, 58, 44), (2380, Y + 600, 62, 48), (2620, Y - 30, 54, 42), (1130, Y - 560, 54, 42), (1050, Y + 560, 50, 40), (640, Y - 330, 36, 28))): clump(*a, i)
    S.root = (40, Y); return S

def make(name, sheet=True):
    p = globals()[name](); S = p if isinstance(p, Sheet) else mammoth(p); raw = HERE / f"_{name}.png"
    shoot(S.svg(), raw, round(W * K), round(H * K), 1, True); im = Image.open(raw).convert("RGBA"); b = im.getbbox(); im.crop(b).save(HERE / f"{name}.png"); raw.unlink()
    m = p.get("mouth_at") if isinstance(p, dict) else S.root
    return f"{name}: {b[2]-b[0]} x {b[3]-b[1]}, sheet corner {b[:2]}, ground y {G*K-b[1]:.0f}, hind foot x {p['hind'][0]*K-b[0] if isinstance(p, dict) else 0:.0f}, mouth {(round(m[0]*K-b[0]), round(m[1]*K-b[1])) if m else ''}"

if __name__ == "__main__":
    names = sys.argv[1:] or ["walk", "breathe", "full", "sneeze_back", "blast"]
    with ThreadPoolExecutor(5) as ex: print("\n".join(ex.map(make, names)))
