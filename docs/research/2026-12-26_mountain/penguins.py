"""The penguins of the snow road: every figure is points in its own frame, bent and turned in Python and written as SVG only then,
so the light always comes from the upper right, however a penguin tumbles.   python penguins.py [name ...]   (none = everything);
they are written to <temp>/mask_mountain/penguins."""
import json, math, sys, pathlib, random, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
HERE = pathlib.Path(tempfile.gettempdir()) / "mask_mountain/penguins"; HERE.mkdir(parents=True, exist_ok=True)
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[3] / "scripts"))
from climb_svg import shoot

INK = "#1a1322"; OUT = 26; CELL = 960
R = math.radians

def hexc(c): c = c.lstrip("#"); return [int(c[i:i + 2], 16) for i in (0, 2, 4)]
def mix(a, b, t): return "#" + "".join(f"{round(x + (y - x) * t):02x}" for x, y in zip(hexc(a), hexc(b)))

def path(pts, closed=True):
    """A curve through the points; a third value makes the point a corner."""
    n = len(pts); d = f"M{pts[0][0]:.1f} {pts[0][1]:.1f}"
    def tan(i):
        if len(pts[i]) > 2 and pts[i][2]: return None
        if not closed and i in (0, n - 1): return None
        a, b = pts[(i - 1) % n], pts[(i + 1) % n]
        return ((b[0] - a[0]), (b[1] - a[1]))
    for i in range(n if closed else n - 1):
        p, q = pts[i], pts[(i + 1) % n]; L = math.hypot(q[0] - p[0], q[1] - p[1]) or 1
        def arm(t, s, at, other):
            if t is None: return at[0] + (other[0] - at[0]) * .3, at[1] + (other[1] - at[1]) * .3
            m = math.hypot(*t) or 1; return at[0] + s * t[0] / m * L * .36, at[1] + s * t[1] / m * L * .36
        a, b = arm(tan(i), 1, p, q), arm(tan((i + 1) % n), -1, q, p)
        d += f"C{a[0]:.1f} {a[1]:.1f} {b[0]:.1f} {b[1]:.1f} {q[0]:.1f} {q[1]:.1f}"
    return d + ("Z" if closed else "")

def turn(pts, deg, at=(0, 0), scale=1, sx=1):
    c, s = math.cos(R(deg)), math.sin(R(deg)); o = []
    for p in pts:
        x, y = p[0] * scale * sx, p[1] * scale
        o.append((x * c - y * s + at[0], x * s + y * c + at[1]) + tuple(p[2:]))
    return o

C = 1
BUILDS = {
    "round": dict(H=226, body=[(-18, -228), (40, -214), (78, -164), (98, -98), (86, -38), (44, -8), (-10, -4), (-62, -14), (-94, -52), (-100, -108), (-84, -170), (-58, -214)],
                  belly=[(-130, -112), (-70, -112), (-30, -104), (4, -112, C), (12, -90), (36, -84, C), (38, -52), (46, -24), (20, 20), (-130, 20)],
                  face=(-28, -140), fs=1.06, near=(72, -128), far=(-78, -124), arm=.92, hips=(-34, 38), tail=(74, -26)),
    "tall": dict(H=312, body=[(-14, -314), (30, -300), (52, -256), (54, -204), (66, -140), (72, -78), (54, -24), (10, -6), (-36, -12), (-66, -52), (-72, -118), (-60, -196), (-62, -254), (-46, -298)],
                 belly=[(-110, -204), (-54, -196), (-24, -184), (2, -192, C), (8, -164), (26, -150, C), (28, -110), (38, -60), (26, 20), (-110, 20)],
                 face=(-18, -232), fs=.92, near=(50, -192), far=(-56, -186), arm=1.12, hips=(-26, 28), tail=(56, -30)),
    "broad": dict(H=268, body=[(-22, -268), (26, -256), (54, -216), (92, -180), (122, -120), (112, -54), (70, -12), (0, -4), (-70, -12), (-108, -52), (-118, -112), (-94, -176), (-70, -216), (-58, -254)],
                  belly=[(-150, -152), (-84, -152), (-36, -138), (2, -150, C), (12, -122), (44, -114, C), (46, -76), (54, -30), (30, 20), (-150, 20)],
                  face=(-28, -190), fs=1.0, near=(92, -160), far=(-92, -156), arm=1.12, hips=(-46, 46), tail=(88, -26)),
}
SHADES = {"slate": "#2f8a99", "violet": "#3b7fb0", "blue": "#2b9490", "plum": "#4a78b8", "steel": "#3790a6", "night": "#2a7a8e"}
BELLY, BELLYS, ORANGE, ORANGES, ORANGEL = "#e4dcc6", "#a9a79f", "#d98a32", "#985428", "#f0b05a"

FLIP = [(-17, -8), (-27, 34), (-26, 82), (-8, 126), (4, 131), (12, 116), (17, 92, C), (8, 84, C), (22, 74, C), (26, 34), (17, -8)]
FLIP0 = [(-17, -8), (-27, 34), (-26, 82), (-8, 126), (4, 131), (14, 114), (24, 76), (26, 34), (17, -8)]
STEP = [(17, -22), (-8, -24), (-34, -12), (-66, 0, C), (-48, 5, C), (-52, 13, C), (-26, 10, C), (-22, 15, C), (12, 12), (24, -2)]
SOLE = [(-13, -6), (-20, 18), (-40, 46, C), (-19, 47, C), (-2, 64, C), (13, 47, C), (37, 48, C), (20, 18), (13, -6)]


class Pen:
    def __init__(s): s.out = []; s.n = 0; s.uid = f"p{random.getrandbits(40):x}"
    def id(s): s.n += 1; return f"{s.uid}_{s.n}"
    def add(s, t): s.out.append(t)
    def clip(s, d, rule="nonzero"):
        i = s.id(); s.add(f'<clipPath id="{i}"><path d="{d}" clip-rule="{rule}"/></clipPath>'); return i
    def part(s, pts, base, shade, light=None, sh=12, li=5, line=7, over=(), cut=None):
        """One solid thing: colour, a hard shadow at its lower left, a lit edge at its upper right. over = [(points, colour, its shadow)] painted on it."""
        d = path(pts); c = s.clip(d)
        move = lambda k: path([(p[0] + k, p[1] - k * .8) + tuple(p[2:]) for p in pts])
        big = "M-3000-3000H6000V6000H-3000Z"
        if cut: s.add(f'<g clip-path="url(#{cut})">')
        s.add(f'<g clip-path="url(#{c})"><path d="{d}" fill="{base}"/>')
        for o, col, _ in over: s.add(f'<path d="{path(o)}" fill="{col}"/>')
        dark = s.clip(big + move(sh), "evenodd")
        s.add(f'<g clip-path="url(#{dark})"><path d="{d}" fill="{shade}"/>' + "".join(f'<path d="{path(o)}" fill="{cs}"/>' for o, _, cs in over) + "</g>")
        if light: s.add(f'<path d="{big + move(-li)}" fill-rule="evenodd" fill="{light}"/>')
        s.add("</g>")
        if line: s.add(f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{line}" stroke-linejoin="round"/>')
        if cut: s.add("</g>")
    def flat(s, pts, col, line=0, cut=None):
        s.add(f'<path d="{path(pts)}" fill="{col}"' + (f' stroke="{INK}" stroke-width="{line}" stroke-linejoin="round"' if line else "") + (f' clip-path="url(#{cut})"' if cut else "") + "/>")
    def stroke(s, pts, col, w): s.add(f'<path d="{path(pts, False)}" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>')
    def rim(s, all_pts):
        s.add("".join(f'<path d="{path(p)}" fill="{INK}" stroke="{INK}" stroke-width="{OUT}" stroke-linejoin="round"/>' for p in all_pts))


def feather(pen, at, deg, col, scale=1.0, k=0, out=8):
    shapes = ([(0, -34, C), (13, -14), (12, 8), (3, 26), (0, 42, C), (-3, 26), (-12, 12, C), (-5, 6, C), (-14, -2), (-10, -20)],
              [(6, -36, C), (15, -10), (8, 14), (2, 28), (-4, 42, C), (-4, 26), (-14, 8), (-11, -16)],
              [(-6, -32, C), (10, -20), (15, -2, C), (6, 2, C), (12, 12), (3, 27), (4, 40, C), (-3, 26), (-13, 6), (-14, -14)])
    p = turn(shapes[k % 3], deg, at, scale)
    pen.rim_w(p, out); pen.part(p, col, mix(col, INK, .38), mix(col, "#ffffff", .28), 5 * scale, 3 * scale, 3)
    pen.stroke(turn([(0, -20), (1, 8), (0, 36)], deg, at, scale), mix(col, INK, .75), 3)
Pen.rim_w = lambda s, p, w: s.add(f'<path d="{path(p)}" fill="{INK}" stroke="{INK}" stroke-width="{w * 2}" stroke-linejoin="round"/>')


def penguin(pen, at=(410, 600), build="round", shade="slate", size=1.0, rot=0, bend=0, stretch=1.0, fat=1.0, flip=False,
            near=-20, far=25, feet=None, sole=None, mouth="snarl", eye="angry", face=0, shift=(0, 0), scar=0, notch=True, wind=0, loose=(), armfront=False, armlen=(1, 1), hug=False, lift=0, floor=None, hips=None, toes=1.0):
    """hug = the far flipper is laid over whoever stands before it: it comes back as a thing to draw at the end."""
    size *= .9; b = BUILDS[build]; H = b["H"]; col = SHADES[shade]; dk, lt = mix(col, "#1a1840", .42), mix(col, "#d5f0ea", .34); brow = mix(col, "#120e20", .62)
    th = R(bend)
    def place(x, y):
        """A point of the straight body: where it is, and how far it is turned there."""
        t = -y / H; x *= fat; L = H * stretch
        if abs(th) < .01: px, py, a = x, y * stretch, 0
        else:
            a = th * t; px, py = L / th * (1 - math.cos(a)) + x * math.cos(a), -L / th * math.sin(a) + x * math.sin(a)
        q = turn([(px, py)], rot)[0]; q = (q[0], q[1] - lift)
        if floor is not None and q[1] > floor - 26: q = (q[0], floor - 26 + 26 * math.tanh((q[1] - floor + 26) / 26))      # it lies flat on the snow
        return q[0], q[1], math.degrees(a) + rot
    m = -1 if flip else 1
    fin = lambda pts: [((p[0] * size) * m + at[0], p[1] * size + at[1]) + tuple(p[2:]) for p in pts]
    on = lambda pts: fin([place(p[0], p[1])[:2] + tuple(p[2:]) for p in pts])
    def limb(shape, root, deg, scale=1, sx=1):
        x, y, a = place(*root); return fin(turn(shape, a + deg, (x, y), scale, sx))
    body, belly = on(b["body"]), on(b["belly"])
    A = b["arm"]; fl = FLIP if notch else FLIP0
    p_near = limb(fl, b["near"], near, A * armlen[0]); p_far = limb([(-x[0],) + x[1:] for x in FLIP0], b["far"], far, A * armlen[1])
    tail = on([(b["tail"][0] - 26, b["tail"][1] - 22), (b["tail"][0] + 12, b["tail"][1] - 10), (b["tail"][0] + 44, b["tail"][1] + 14, C), (b["tail"][0] + 4, b["tail"][1] + 16), (b["tail"][0] - 34, b["tail"][1] + 12)])
    legs = []; fs = 1.0 if build != "broad" else 1.16
    if feet:            # on the ground: (x, y, degrees) for the far and the near one, not turned with the body
        for hip, (x, y, d) in zip(b["hips"], feet):
            hx, hy, _ = place(hip, -20)
            legs.append((fin([(hx - 13, hy), (hx + 13, hy), (x + 12, y - 14), (x - 12, y - 14)]), fin(turn(STEP, d, (x, y - 13), fs))))
    if sole:            # in the air: degrees from the body
        for hip, d in zip(hips or b["hips"], sole): legs.append((None, limb(SOLE, (hip, -8), d, fs * 1.06 * toes)))
    def wing(p, base, light, sh, root, blend):
        """A flipper without a line across its shoulder: it grows out of the body."""
        pen.part(p, base, dk, light, sh, 5, 0)
        if blend:
            x, y, _ = place(*root); r = 25 * A
            pen.flat(fin(turn([(-r, 0), (0, -r), (r, 0), (0, r)], 0, (x, y))), base, 0, pen.clip(path(p)))
            pen.stroke(p[1:-1], INK, 7)
        else: pen.add(f'<path d="{path(p)}" fill="none" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>')
    # the crest, or a tuft
    top = place(4 if build != "round" else 6, -H + (12 if build != "round" else 8)); crest = []
    def spike(dx, dy, d, l, w):
        r = place(b["body"][0][0] + dx, -H + dy); crest.append(fin(turn([(-w, 8), (-w * .7, -l * .45), (l * .16, -l, C), (w * .9, -l * .4), (w, 8)], r[2] + d + wind, r[:2])))
    if build == "broad":
        for q in ((-14, 14, -10, 50, 12), (6, 10, 12, 74, 13), (30, 16, 36, 78, 13), (54, 32, 60, 62, 12)): spike(*q)
    elif build == "tall":
        for q in ((22, 12, 26, 36, 9), (38, 24, 52, 40, 9)): spike(*q)
    else:
        spike(26, 10, 38, 28, 9)
    # the face, in its own frame
    fx, fy = b["face"][0] + shift[0], b["face"][1] + shift[1]; X, Y, a = place(fx, fy); fz = b["fs"]
    F = lambda pts, at2=(0, 0), d=0, sx=1, k=1: fin(turn(turn(pts, d, at2, k, sx), a + face, (X, Y), fz))
    BK = lambda pts: F(pts, (-2, 2), 0, .86, .84)
    if mouth == "open":
        up = [(20, 2, C), (12, -26), (-22, -40), (-66, -38), (-102, -18), (-106, 16, C), (-86, -4), (-44, -8), (-8, 4)]
        low = [(22, 14, C), (6, 42), (-30, 50), (-70, 42, C), (-56, 72), (-20, 80), (20, 58)]
        hole = [(18, 0), (-20, -14), (-86, -10), (-80, 14), (-66, 46), (-30, 60), (10, 46)]
        teeth = [[(-78, -10, C), (-60, -12, C), (-70, 20, C)], [(-50, -12, C), (-34, -11, C), (-41, 15, C)], [(-58, 48, C), (-43, 52, C), (-55, 24, C)]]
        tongue = [(4, 46), (-20, 22), (-46, 20), (-58, 34), (-44, 48), (-20, 56)]
    else:
        up = [(20, 8, C), (12, -22), (-20, -30), (-64, -18), (-98, 12), (-96, 48, C), (-78, 24), (-42, 16), (-8, 20)]
        low = [(16, 30, C), (-20, 36), (-66, 40, C), (-46, 58), (-8, 58)]
        hole = [(16, 8), (-40, 8), (-82, 18), (-66, 42), (-20, 44), (14, 36)]
        teeth = [[(-70, 17, C), (-54, 13, C), (-62, 40, C)], [(-42, 12, C), (-26, 13, C), (-35, 37, C)], [(-14, 14, C), (0, 16, C), (-7, 36, C)]]
        tongue = None
    beak = [BK(up), BK(low), BK(hole)]
    pieces = [body, tail] + crest + ([] if hug else [p_far]) + [p_near] + beak + [q for l in legs for q in l if q]
    pen.rim(pieces)
    def foot(l):
        if l[0]: pen.part(l[0], ORANGES, ORANGES, None, line=6)
        pen.part(l[1], ORANGE, ORANGES, ORANGEL, 7, 4, 6)
    pen.part(tail, dk, dk)
    for c in crest: pen.part(c, mix(col, INK, .35), brow, col, 5, 4, 5)
    if build == "broad": pen.part(crest[2], "#a87a3c", "#74502f", "#c99a52", 5, 4, 5)
    if legs and not armfront: foot(legs[0]); foot(legs[1])
    if not hug: wing(p_far, mix(col, dk, .55), None, 9, b["far"], False)
    pen.part(body, col, dk, lt, 17, 7, 7, over=[(belly, BELLY, BELLYS)])
    if legs and armfront: foot(legs[0]); foot(legs[1])
    inside = pen.clip(path(body))
    # eyes: narrow, yellow, cut off by the brow
    def one(c, sx, kind, d):
        k = {"angry": 1, "shock": 1.28}.get(kind, 1)
        if kind == "shut":
            pen.stroke(F([(-22, 4), (-2, 10), (22, -8)], c, d, sx), INK, 8); pen.stroke(F([(-22, 20), (0, 16)], c, d, sx), INK, 5)
        else:
            e = F([(-25, 8, C), (26, -17, C), (28, 4), (14, 18 * k), (-8, 20 * k)], c, d, sx)
            pen.flat(e, "#f6c93a", 7, inside if sx < 0 else None); cl = pen.clip(path(e))
            pen.flat(F([(-1, -16), (5, 2), (0, 20 * k), (-6, 2)], c, d, sx), INK, 1.5, cl)
        lift = -9 if kind == "shock" else 0
        pen.flat(F([(-36, 12 + lift, C), (-28, -8 + lift), (4, -26 + lift), (36, -42 + lift, C), (37, -20 + lift), (2, -2 + lift)], c, d, sx), brow, 0, inside)
    ek = eye if isinstance(eye, tuple) else (eye, eye)
    one((-48, -44), -.86, ek[0], 0); one((37, -38), 1.26, ek[1], 0)
    if scar == 1:
        pen.stroke(F([(58, -62), (48, -36), (50, -6), (42, 16)]), mix(col, "#e6c9c4", .62), 6); pen.stroke(F([(38, -2), (58, 4)]), mix(col, "#e6c9c4", .62), 5)
    if scar == 2:
        q = b["belly"][6]; z = lambda *p: on([(q[0] - 60 + x, q[1] - 8 + y) for x, y in p])
        pen.stroke(z((0, 0), (22, 14), (40, 40)), "#7a7288", 6)
        for t in ((4, 14, 18, -2), (18, 28, 34, 10), (28, 42, 48, 28)): pen.stroke(z(t[:2], t[2:]), "#7a7288", 5)
    pen.flat(beak[2], "#2a1220", 6)
    if tongue: pen.part(BK(tongue), "#a8474a", "#7a2f3c", None, 5, 0, 0)
    for t in teeth: pen.flat(BK(t), "#e8dfc6", 2)
    pen.part(beak[1], mix(ORANGE, ORANGES, .45), ORANGES, None, 7, 0, 6)
    pen.part(beak[0], ORANGE, ORANGES, ORANGEL, 8, 5, 6)
    pen.stroke(BK([(-20, -16), (-32, -13)] if mouth != "open" else [(-22, -26), (-34, -25)]), INK, 5)
    wing(p_near, col, lt, 10, b["near"], True)
    for k, (x, y, d, s) in enumerate(loose): feather(pen, (at[0] + x, at[1] + y), d, (BELLY, mix(col, "#b9c8e2", .25), col)[k % 3], s, k)
    if hug: return lambda: (pen.rim_w(p_far, 7), wing(p_far, col, lt, 9, b["far"], False))


W = dict(rot=-13, bend=-8, lift=20)
FIG = {
    "walk_1": [dict(build="round", shade="slate", near=-34, far=40, feet=((-58, 0, 0), (56, -8, -22)), scar=1, **W)],
    "walk_2": [dict(build="tall", shade="violet", rot=-15, bend=-14, lift=20, near=30, far=62, feet=((-62, -14, 16), (34, 0, 0)))],
    "walk_3": [dict(build="broad", shade="blue", rot=-11, bend=-8, lift=20, near=-30, far=30, feet=((-70, 0, 0), (66, -8, -22)), scar=0)],
    "walk_4": [dict(build="round", shade="plum", size=.95, rot=-7, bend=-14, lift=20, near=-74, far=70, feet=((-64, -18, 18), (38, 0, 0)), mouth="open", notch=False)],
    "walk_5": [dict(build="tall", shade="steel", size=.96, rot=-9, bend=-18, lift=20, near=-46, far=20, feet=((-50, 0, 0), (52, -10, -24)), scar=1, mouth="open")],
    "walk_6": [dict(build="broad", shade="night", size=.94, rot=-15, bend=-5, lift=20, near=26, far=78, feet=((-76, -16, 16), (44, 0, 0)), mouth="open", notch=False)],
}
def slide(**k): return {**dict(at=(520, 560), rot=-86, bend=34, mouth="open", face=44, near=-24, far=205, sole=(8, -20), shift=(10, 0), toes=.86, hips=(-22, 42)), **k}
FIG |= {
    "slide_1": [slide(build="round", shade="violet", scar=1, floor=66)],
    "slide_2": [slide(build="tall", shade="slate", near=-22, floor=48)],
    "slide_3": [slide(build="broad", shade="plum", near=-40, scar=0, mouth="snarl", floor=74)],
    "slide_4": [slide(build="round", shade="blue", size=.94, near=-62, mouth="snarl", notch=False, floor=62, bend=22)],
}
def other(k):                       # the same pose to the other side, the light still right
    k = {**k, "flip": not k.get("flip", False), "at": (960 - k.get("at", (410, 600))[0], k.get("at", (410, 600))[1])}
    if "loose" in k: k["loose"] = tuple((-x, y, -d, s) for x, y, d, s in k["loose"])
    return k
UP = dict(mouth="open", eye="shock")
FIG |= {   # frightened: off to the right, flippers up
    "run_1": [dict(build="round", shade="slate", flip=True, rot=-16, bend=-10, lift=22, near=-128, far=134, feet=((-58, 0, 0), (62, -14, -26)), **UP)],
    "run_2": [dict(build="tall", shade="violet", flip=True, rot=-18, bend=-10, lift=22, near=-118, far=120, feet=((-62, -16, 18), (40, 0, 0)), **UP)],
    "run_3": [dict(build="broad", shade="blue", flip=True, rot=-14, bend=-8, lift=22, near=-122, far=128, feet=((-70, 0, 0), (70, -12, -24)), **UP)],
    "look_1": [dict(build="round", shade="plum", rot=8, bend=10, lift=18, near=-124, far=122, shift=(0, -12), feet=((-40, 0, 0), (46, 0, 0)), **UP)],
    "look_2": [dict(build="tall", shade="steel", rot=9, bend=12, lift=18, near=-112, far=116, shift=(0, -8), feet=((-34, 0, 0), (40, 0, 0)), **UP)],
}
FIG |= {   # the air goes to the right, they lean to the left; the last one is already off its feet
    "hold_1": [dict(at=(760, 560), build="round", shade="blue", rot=-76, bend=-14, face=52, wind=40, near=-30, far=164, shift=(24, 4), armlen=(1, 1.15), sole=(14, -22), mouth="open", eye="shock", hug=True, loose=((70, -190, 60, 1),)),
               dict(at=(500, 640), build="tall", shade="violet", rot=-33, bend=-14, lift=16, face=14, wind=44, near=-66, far=100, armlen=(1, 1.2), feet=((-26, 0, 0), (52, -4, -20)), mouth="open", eye="shock", hug=True),
               dict(at=(250, 640), build="broad", shade="night", rot=-25, bend=-10, lift=18, face=10, wind=44, near=-4, far=74, feet=((-56, 0, 8), (46, 0, 0)), mouth="snarl", scar=1)],
    "hold_2": [dict(at=(470, 640), build="round", shade="plum", rot=-40, bend=-10, lift=24, face=20, wind=44, near=-80, far=106, shift=(12, -8), feet=((0, 0, -14), (72, -12, -34)), mouth="open", eye="shock", hug=True),
               dict(at=(290, 640), build="tall", shade="slate", rot=-28, bend=-12, lift=18, face=10, wind=44, near=-58, far=84, feet=((-44, 0, 6), (44, 0, 0)), scar=1)],
    "hold_3": [dict(at=(420, 640), build="broad", shade="steel", rot=-38, bend=-14, lift=18, face=16, wind=46, near=-84, far=90, feet=((-30, 0, 4), (66, -4, -20)), mouth="open", eye="shock", loose=((130, -230, 60, 1),))],
}
FIG |= {
    "fly_1": [dict(at=(410, 300), build="round", shade="slate", rot=164, near=-104, far=112, sole=(38, -34), mouth="open", eye="shock", loose=((-160, 20, 30, 1), (130, -40, -50, .8)))],
    "fly_2": [dict(at=(240, 420), build="tall", shade="violet", rot=82, bend=10, stretch=1.16, fat=.9, near=-8, far=14, sole=(20, -12), mouth="open", eye="shock", face=-34, wind=150, loose=((-50, -110, 100, 1), (50, 110, 70, .8)))],
    "fly_3": [dict(at=(470, 520), build="broad", shade="blue", rot=-38, near=-112, far=104, sole=(44, -50), mouth="open", eye="shock", scar=1, loose=((130, -160, 20, 1), (-150, 50, 70, .9)))],
    "fly_4": [dict(at=(400, 540), build="tall", shade="plum", rot=48, bend=-98, near=66, far=88, sole=(74, 56), mouth="open", eye="shock", loose=((170, -70, 60, 1), (140, 40, 110, .8)))],
    "fly_5": [dict(at=(420, 250), build="broad", shade="violet", rot=202, bend=-20, near=-58, far=128, sole=(26, -52), mouth="open", eye=("shock", "shut"), wind=20, loose=((-150, -10, 120, 1),))],
    "fly_6": [dict(at=(520, 420), build="round", shade="steel", rot=-104, near=-120, far=96, sole=(30, -40), mouth="open", eye="shock", notch=False, face=20, loose=((50, -130, 60, .9), (100, 130, 110, 1)))],
    "fly_7": [dict(at=(420, 560), build="tall", shade="night", rot=36, bend=30, near=-130, far=80, sole=(52, -20), mouth="open", eye="shock", flip=True, scar=1, loose=((-130, 10, -20, 1), (80, -150, 60, .8)))],
    "fly_8": [dict(at=(300, 330), build="broad", shade="plum", rot=122, bend=22, near=-86, far=70, sole=(50, -18), mouth="open", eye="shock", wind=-40, loose=((-90, -100, 80, 1),))],
    "fly_9": [dict(at=(410, 300), build="round", shade="blue", size=.95, rot=226, bend=-24, flip=True, near=-80, far=142, sole=(20, -60), mouth="open", eye="shock", loose=((215, 110, 20, 1),))],
    "down_1": [dict(at=(660, 560), build="tall", shade="slate", rot=90, bend=6, flip=True, near=-4, far=128, sole=(104, 74), hips=(-46, -30), mouth="open", eye="shut", face=-24, floor=60, armfront=True, scar=0, loose=((-250, -190, 70, 1),))],
}


for a in (1, 2, 3): FIG[f"pull_{a}"] = [other(k) for k in FIG[f"hold_{a}"]]
def draw(name):
    pen = Pen()
    if name == "feathers":
        cols = ["slate", "violet", None, "blue", "plum", None, "steel", "night"]; tilt = (18, -34, 62, -8, 118, -70, 40, -24)
        for i in range(8): feather(pen, (60 + 100 * i, 80), tilt[i], SHADES[cols[i]] if cols[i] else BELLY, (1.1, .95, 1.05, 1.2, .9, 1, 1.1, .85)[i], i)
    elif name.startswith("snow"):
        k = int(name[-1]) - 1
        P = [[(20, 96, C), (24, 70), (58, 58, C), (70, 28), (112, 22), (138, 44, C), (166, 34), (194, 54, C), (222, 58), (232, 96, C), (180, 104), (120, 100), (70, 106)],
             [(14, 106, C), (22, 84), (54, 78, C), (60, 44), (92, 30), (120, 42, C), (140, 12), (184, 14), (204, 48, C), (236, 40), (262, 66, C), (296, 70), (312, 106, C), (240, 114), (150, 108), (70, 116)],
             [(16, 70, C), (20, 46), (46, 44, C), (60, 20), (92, 24), (104, 44, C), (132, 40), (142, 70, C), (100, 78), (50, 74)]][k]
        bits = [[(250, 40, 9), (30, 36, 7)], [(330, 60, 10), (274, 26, 8), (36, 40, 8)], [(156, 30, 7)]][k]
        P = [(x + 40, y + 40) + tuple(r) for x, y, *r in P]
        blobs = [[(x + 40 - r, y + 40), (x + 40 - r * .3, y + 40 - r), (x + 40 + r, y + 40 - r * .4), (x + 40 + r * .7, y + 40 + r * .8), (x + 40 - r * .5, y + 40 + r * .8)] for x, y, r in bits]
        for p in [P] + blobs: pen.rim_w(p, 6)
        pen.part(P, "#d3deea", "#9fb1cb", "#f0f4f8", 15, 6, 0)
        for p in blobs: pen.part(p, "#d3deea", "#9fb1cb", None, 5, 0, 0)
        cx = [118, 176, 80][k]; pen.stroke([(cx + 22, 92 - 8 * k), (cx + 40, 104 - 8 * k), (cx + 64, 98 - 8 * k)], "#8297b6", 5)
    else:
        late = [penguin(pen, **f) for f in FIG[name]]; [f() for f in late if f]
    return "".join(pen.out)

ANCHOR = {}      # ground = the y in the picture that belongs on the road
ALL = list(FIG) + ["feathers", "snow_puff_1", "snow_puff_2", "snow_puff_3"]

def sheet(names, cols=3):
    rows = -(-len(names) // cols)
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{cols * CELL}" height="{rows * CELL}">' + "".join(
        f'<svg x="{i % cols * CELL}" y="{i // cols * CELL}" width="{CELL}" height="{CELL}">{draw(n)}</svg>' for i, n in enumerate(names)) + "</svg>"
    out = HERE / f"_{names[0]}.png"; shoot(svg, out, cols * CELL, rows * CELL, 2, True)
    im = Image.open(out).convert("RGBA")
    for i, n in enumerate(names):
        x, y = i % cols * CELL * 2, i // cols * CELL * 2; c = im.crop((x, y, x + CELL * 2, y + CELL * 2)).resize((CELL, CELL), Image.LANCZOS)
        bb = c.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
        if bb[0] < 2 or bb[1] < 2 or bb[2] > CELL - 2 or bb[3] > CELL - 2: print("CUT", n, bb)
        c.crop(bb).save(HERE / f"{n}.png")
        y0 = FIG[n][-1].get("at", (0, 600))[1] + 13 if n[:4] in ("walk", "hold", "run_", "look", "pull") else bb[3]
        ANCHOR[n] = dict(size=[bb[2] - bb[0], bb[3] - bb[1]], ground=min(y0, bb[3]) - bb[1])
    im.close(); out.unlink()

def look():
    """Every one big on a dark and a light ground, and a crowd at its size in the game."""
    ims = {n: Image.open(HERE / f"{n}.png") for n in ALL}
    for tag, part in (("a", [n for n in ALL if n[:4] in ("walk", "slid", "hold")]), ("b", [n for n in ALL if n[:4] in ("fly_", "down", "feat", "snow")])):
        w = Image.new("RGBA", (1840, 1380), "#aebfd4"); w.paste("#2c3a56", (920, 0, 1840, 1380)); x = y = 12; h = 0
        for n in part:
            i = ims[n]; i = i.resize((round(i.width * .8), round(i.height * .8)), Image.LANCZOS)
            if x + i.width > 1830: x, y, h = 12, y + h + 14, 0
            w.alpha_composite(i, (x, min(y, 1380 - i.height))); x += i.width + 22; h = max(h, i.height)
        w.convert("RGB").save(HERE / "look" / f"{tag}.png")
    rnd = random.Random(4); w = Image.new("RGBA", (1500, 560), "#8c9fc0"); w.paste("#5d7596", (0, 250, 1500, 400)); w.paste("#aebfd4", (0, 400, 1500, 560))
    def put(n, x, foot, s=1):
        i = ims[n]; i = i.resize((round(i.width / 3 * s), round(i.height / 3 * s)), Image.LANCZOS); w.alpha_composite(i, (round(x - i.width / 2), round(foot - i.height)))
    ground = ["walk_1", "walk_5", "slide_2", "walk_3", "walk_4", "slide_1", "hold_2", "walk_2", "slide_3", "walk_6", "hold_1", "slide_4", "hold_3", "walk_1", "down_1"]
    for k, n in enumerate(ground): put(n, 60 + k * 98, 470 + (k * 37 % 50), 1)
    for k in range(15): put(f"fly_{k % 9 + 1}", 70 + k * 97, 170 + (k * 83 % 190))
    w.convert("RGB").save(HERE / "look" / "crowd.png")

if __name__ == "__main__":
    want = sys.argv[1:] or ALL; random.seed(7)
    random.seed(7); groups = [want[i:i + 6] for i in range(0, len(want), 6)]
    with ThreadPoolExecutor(5) as ex: list(ex.map(sheet, groups))
    (HERE / "anchors.json").write_text(json.dumps({n: ANCHOR[n] for n in ALL}, indent=1))
    for n in want: print(n, ANCHOR[n], end="; ")
