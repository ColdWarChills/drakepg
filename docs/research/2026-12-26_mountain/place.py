#!/usr/bin/env python3
"""The mountain road: back, road, edge, front (each 3840 x 2160): `python place.py [back road edge front]`.
They are written to <temp>/mask_mountain/place. Everything is written in the 1920 x 1080 picture's own px; Edge paints it twice as big."""
import math, sys, random, pathlib, re, tempfile
from concurrent.futures import ThreadPoolExecutor
HERE = pathlib.Path(tempfile.gettempdir()) / "mask_mountain/place"; HERE.mkdir(parents=True, exist_ok=True)
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[3] / "scripts"))
from climb_svg import shoot
from PIL import Image
W, H, INK = 1920, 1080, "#1a1322"
n_clip = [0]


# ---------- the pen
def f(v): return f"{v:.1f}"
def poly(p, close=True): return "M" + "L".join(f"{f(x)} {f(y)}" for x, y in p) + ("Z" if close else "")
def smooth(p, close=False, k=.17):
    """A soft curve through well-set points."""
    n = len(p); d = f"M{f(p[0][0])} {f(p[0][1])}"
    at = (lambda i: p[i % n]) if close else (lambda i: p[max(0, min(n - 1, i))])
    for i in range(n if close else n - 1):
        a, b, c, e = at(i - 1), at(i), at(i + 1), at(i + 2)
        d += f"C{f(b[0]+(c[0]-a[0])*k)} {f(b[1]+(c[1]-a[1])*k)} {f(c[0]-(e[0]-b[0])*k)} {f(c[1]-(e[1]-b[1])*k)} {f(c[0])} {f(c[1])}"
    return d + ("Z" if close else "")
def path(d, fill="none", line=0, ink=INK, o=1, extra=""):
    s = f' stroke="{ink}" stroke-width="{line}" stroke-linejoin="round" stroke-linecap="round"' if line else ""
    return f'<path d="{d}" fill="{fill}"{s}{f" opacity=\"{o}\"" if o < 1 else ""} {extra}/>'
def clip(d, inner):
    n_clip[0] += 1; i = f"c{n_clip[0]}"
    return f'<clipPath id="{i}"><path d="{d}"/></clipPath><g clip-path="url(#{i})">{inner}</g>'
def mix(a, b, t):
    a, b = a.lstrip("#"), b.lstrip("#")
    return "#" + "".join(f"{round(int(a[i:i+2],16)*(1-t)+int(b[i:i+2],16)*t):02x}" for i in (0, 2, 4))
def jag(a, b, r, amp=.16, depth=4):
    """A broken line from a to b, as rock breaks."""
    if depth == 0: return [a, b]
    t = r.uniform(.38, .62); dx, dy = b[0]-a[0], b[1]-a[1]; o = r.uniform(-amp, amp)
    m = (a[0]+dx*t-dy*o, a[1]+dy*t+dx*o)
    return jag(a, m, r, amp, depth-1)[:-1] + jag(m, b, r, amp, depth-1)
def along(p, t):
    i = min(len(p)-2, int(t*(len(p)-1))); u = t*(len(p)-1)-i
    return (p[i][0]+(p[i+1][0]-p[i][0])*u, p[i][1]+(p[i+1][1]-p[i][1])*u)


def grade(t, cold, warm):
    """Every colour of a layer taken into the late dusk: blue ones deep, lit ones a warm rose; nothing else changes."""
    def g(m):
        c = [int(m.group(1)[i:i+2], 16) for i in (0, 2, 4)]; w = max(0, min(1, (c[0]-c[2]+18)/62))
        return "#" + "".join(f"{min(255, round(v*(a*(1-w)+b*w))):02x}" for v, a, b in zip(c, cold, warm))
    return re.sub(r"#([0-9a-fA-F]{6})", g, t)
def thin(t, k): return re.sub(r'stroke-width="([\d.]+)"', lambda m: f'stroke-width="{float(m.group(1))*k:.2f}"', t).replace(INK, "#121a30")
# ---------- peaks: a ridge from the top to the foot, light on its right, spurs like a comb on both sides
def peak(ax, ay, lx, rx, base, c, seed, lean=.1, spurs=6):
    r = random.Random(seed)
    def flank(x):                                                      # steep at the top, running out wide, with a shoulder
        a = (ax+(x-ax)*r.uniform(.24, .32), ay+(base-ay)*r.uniform(.36, .44)); b = (ax+(x-ax)*r.uniform(.50, .60), ay+(base-ay)*r.uniform(.60, .68))
        return jag((ax, ay), a, r, .12, 4)[:-1]+jag(a, b, r, .13, 3)[:-1]+jag(b, (x, base), r, .08, 3)
    L = flank(lx); R = flank(rx)
    foot = ax + (rx-ax)*lean
    M = jag((ax, ay), (foot, base), r, .13, 4)
    s = path(poly(L[::-1] + R[1:]), c["shade"])
    s += path(poly(M + R[::-1]), c["lit"])
    body = ""
    hh = base-ay
    for i in range(spurs):                                             # shadow spurs on the lit side
        t = .10 + .80*i/spurs + r.uniform(-.03, .03)
        p = along(M, t); q = along(R, min(.99, t + r.uniform(.16, .26))); reach = r.uniform(.45, .92)
        e = (p[0]+(q[0]-p[0])*reach, p[1]+(q[1]-p[1])*reach + hh*.05)
        back = along(M, min(1, t + r.uniform(.09, .15)))
        up = jag(p, e, r, .12, 3); mid = ((p[0]+e[0])/2 - hh*.02, (p[1]+e[1])/2 + hh*r.uniform(.07, .12))
        body += path(poly(up + jag(e, mid, r, .14, 2)[1:] + jag(mid, back, r, .14, 2)[1:]), c["shade"] if i % 3 else c["mid"])
    for i in range(spurs):                                             # paler spurs on the shadow side
        t = .06 + .84*i/spurs + r.uniform(-.03, .03)
        p = along(M, t); q = along(L, min(.99, t + r.uniform(.14, .26))); reach = r.uniform(.5, .95)
        e = (p[0]+(q[0]-p[0])*reach, p[1]+(q[1]-p[1])*reach + hh*.04)
        back = along(M, min(1, t + r.uniform(.05, .10))); mid = ((p[0]+e[0])/2 + hh*.02, (p[1]+e[1])/2 + hh*r.uniform(.05, .09))
        body += path(poly(jag(p, e, r, .12, 3) + jag(e, mid, r, .14, 2)[1:] + jag(mid, back, r, .14, 2)[1:]), c["soft"] if i % 2 else c["deep"])
    for i in range(3):                                                 # a sunlit edge on the left ridge's teeth
        t = r.uniform(.12, .7); p = along(L, t); q = along(L, t+.10)
        e = (p[0]+hh*r.uniform(.03, .06), p[1]+hh*r.uniform(.05, .08)); g = (q[0]+hh*.07, q[1]-hh*.01); cut = [(x, y) for x, y in L if p[1] <= y <= q[1]]
        body += path(poly([p]+jag(p, e, r, .2, 2)[1:]+jag(e, (e[0]-hh*.02, e[1]+hh*.03), r, .2, 1)[1:]+jag((e[0]-hh*.02, e[1]+hh*.03), q, r, .22, 3)[1:]+cut[::-1]), c["mid"])
    return s + clip(poly(L[::-1] + R[1:]), body)


# ---------- firs
def fir(cx, base, h, c, r, n=7, line=0, fat=.25, snowy=.70):
    s = ""; lean = r.uniform(-.02, .02)*h; tw = h*.022
    s += path(poly([(cx-tw, base-h*.2), (cx+tw, base-h*.2), (cx+tw*1.5, base+2), (cx-tw*1.5, base+2)]), c["trunk"], line)
    under = ""; over = ""
    for i in range(n):
        t = i/(n-1); hw = h*(fat*(1-t)**.82+.026)*r.uniform(.9, 1.1)
        yb = base - h*(.10+.79*t); yt = yb - h*(.27*(1-.52*t)); x0 = cx+lean*t
        if i == n-1: yt = base-h
        kl, kr = r.uniform(.88, 1.14), r.uniform(.88, 1.14)
        k = max(3, round(7-4*t)); low = []
        for j in range(k+1):
            u = -1+2*j/k + (r.uniform(-.10, .10) if 0 < j < k else 0); ww = hw*(kl if u < 0 else kr)
            low.append((x0+u*ww, yb+(1-u*u)*hw*.26+r.uniform(-1, 1)*hw*.07))
        d = f"M{f(x0)} {f(yt)}Q{f(x0-hw*.28)} {f(yb-(yb-yt)*.50)} {f(low[0][0])} {f(low[0][1])}"
        for a, b in zip(low, low[1:]):                                 # hanging finger after finger
            vx, vy = a[0]+(b[0]-a[0])*r.uniform(.42, .58), min(a[1], b[1])-hw*r.uniform(.08, .20)
            d += f"Q{f(a[0]+(b[0]-a[0])*.30)} {f(a[1])} {f(vx)} {f(vy)}Q{f(vx+(b[0]-vx)*.35)} {f(b[1]-hw*.04)} {f(b[0])} {f(b[1])}"
        d += f"Q{f(x0+hw*.28)} {f(yb-(yb-yt)*.50)} {f(x0)} {f(yt)}Z"
        inner = path(poly([(x0-hw*2, yt-9), (x0-hw*.1, yt-9), (x0-hw*.22, yb+hw), (x0-hw*2, yb+hw)]), c["dark"])
        m = max(2, round(k*.62)); edge = []                            # snow lying on the bough in soft pillows
        for j in range(2*m+1):
            u = -1.1+2.2*(j+(r.uniform(-.25, .25) if 0 < j < 2*m else 0))/(2*m); dip = r.uniform(.10, .24) if j % 2 else -r.uniform(.02, .10)
            edge.append((x0+u*hw, yb-(yb-yt)*(1-snowy)*(1.0) + (1-u*u)*hw*.16 + dip*hw - abs(u)**3*hw*.05))
        sd = smooth(edge, k=.2)+f"L{f(x0+hw*1.4)} {f(yt-20)}L{f(x0-hw*1.4)} {f(yt-20)}Z"
        cut = [(x0+hw*.02, yt-20), (x0-hw*.05, yt+(yb-yt)*.3), (x0+hw*.14, yt+(yb-yt)*.55), (x0+hw*.05, yb+hw), (x0+hw*2, yb+hw), (x0+hw*2, yt-20)]
        inner += path(sd, c["snowdark"]) + clip(sd, path(poly(cut), c["snow"]))
        if line: under += path(d, INK, line*2)
        over += path(d, c["body"]) + clip(d, inner) + (path(d, "none", line*.55) if line else "")
    return s + under + over


def tones(body, snow, warm=0): return dict(body=body, dark=mix(body, "#1d2a4a", .16), snow=mix(snow, "#f0d3bd", warm), snowdark=mix(body, snow, .58), trunk=mix(body, "#2a2340", .3))


# ---------- back
def back():
    r = random.Random(4); s = f'<rect width="{W}" height="900" fill="#25365a"/>'
    sx, sy = 1235, 408
    def band(y, amp, c, seed):
        q = random.Random(seed); return path(smooth([(x, y+q.uniform(-amp, amp)) for x in range(-80, W+161, 190)])+f"L{W+90} 900L-90 900Z", c)
    s += band(150, 16, "#2d4168", 1) + band(232, 18, "#3a4d75", 2) + band(305, 16, "#55597f", 3) + band(365, 14, "#7d6a84", 4)
    for rx, ry, c in ((560, 250, "#8f7084"), (430, 188, "#b27f7c"), (310, 134, "#d79a72"), (205, 92, "#efbb78")):
        q = random.Random(rx); s += path(smooth([(sx+math.cos(t/14*2*math.pi)*rx*q.uniform(.94, 1.06), sy+math.sin(t/14*2*math.pi)*ry*q.uniform(.94, 1.06)) for t in range(14)], True), c)
    s += f'<circle cx="{sx}" cy="{sy}" r="60" fill="#ffe6a8"/>'
    SKY = s; s = ""
    def cloud(x, y, w, h, c, under):                                   # long flat evening clouds
        up = [(x-w/2, y)] + [(x-w/2+w*t, y-h*a) for t, a in ((.12, .35), (.24, .30), (.36, .85), (.47, 1), (.58, .72), (.68, .80), (.80, .34), (.90, .28))] + [(x+w/2, y)]
        lo = [(x+w*.33, y+h*.22), (x+w*.1, y+h*.16), (x-w*.12, y+h*.3), (x-w*.34, y+h*.14)]
        d = smooth(up+lo, True); return path(d, under) + clip(d, path(smooth([(p[0]+h*.35, p[1]-h*.28) for p in up+lo], True), c))
    for a in ((250, 250, 430, 26, "#e3c3bb", "#a9adc6"), (905, 176, 380, 20, "#d5c0c4", "#9fabc8"), (1100, 262, 520, 24, "#f0cdb4", "#bdb3c4"), (1745, 188, 420, 26, "#eac6b2", "#aeb0c8"), (1300, 150, 300, 14, "#c0b6c6", "#8d9dbf"), (560, 118, 280, 13, "#a9b0c9", "#8496ba")): s += cloud(*a)
    far = dict(lit="#e6cdc4", mid="#c9bdca", shade="#aab4cf", soft="#b5bdd4", deep="#a2adcb")
    for a in ((120, 190, -190, 520, 560, 3), (790, 226, 420, 1130, 560, 9), (960, 268, 640, 1300, 560, 12), (1120, 214, 760, 1560, 560, 18), (1690, 220, 1330, 2060, 560, 27)): s += peak(*a[:5], far, a[5], .12, 5)
    s += path(smooth([(-20, 470), (200, 430), (420, 446), (700, 420), (900, 438), (1200, 416), (1500, 436), (1700, 420), (1940, 440)])+f"L{W+20} 700L-20 700Z", "#d9c6c6", o=.55)
    s += path("M1196 196q7 -7 12 1q6 -8 13 -2q-8 0 -12 7q-5 -7 -13 -6ZM1232 214q6 -6 10 1q5 -7 11 -2q-7 0 -10 6q-4 -6 -11 -5ZM1166 220q5 -5 9 1q4 -6 10 -2q-6 0 -9 5q-4 -5 -10 -4Z", "#6a7ba0")
    near = dict(lit="#efd2b8", mid="#c0b3c0", shade="#8c9fc0", soft="#9aabc9", deep="#8094b8")
    for a in ((1870, 170, 1440, 2330, 600, 44), (640, 232, 250, 1060, 600, 52), (1335, 236, 930, 1800, 600, 57), (30, 250, -330, 420, 600, 31), (400, 104, -60, 900, 600, 63)): s += peak(*a[:5], near, a[5], .16, 8)
    # mist in long sheets, between the feet of the mountains and the woods
    def mist(y, amp, c, o, seed, bottom=None):
        q = random.Random(seed); p = [(x, y+q.uniform(-amp, amp)) for x in range(-60, W+121, 165)]
        return path(smooth(p)+f"L{W+60} {bottom or y+230}L-60 {bottom or y+230}Z", c, o=o)
    s += mist(420, 15, "#c9c6d3", .50, 5) + mist(452, 12, "#bcc3d6", .75, 6)
    # a watch tower long left, on its crag, one window lit
    s += path(poly(jag((905, 470), (962, 392), random.Random(2), .12, 3) + jag((1000, 388), (1078, 476), random.Random(3), .12, 3)), "#93a4c2")
    s += path("M984 392L1002 389L1078 476L1010 476Z", "#b9b6c7")
    s += path("M966 394L968 338L996 338L998 392Z", "#7f92b4") + path("M984 393L984 338L996 338L998 392Z", "#c2b4bd")
    s += path("M961 340L982 306L1003 340Z", "#6c80a5") + path("M982 306L1003 340L988 340Z", "#dcc6bf") + path("M976 354h7v11h-7z", "#ffd98e")
    s += path("M998 392L998 368L1020 372L1022 396Z", "#8698b8") + path("M996 369L1009 358L1024 374Z", "#cdbfc6")
    def hill(pts, c, shade=None, seed=1):
        d = smooth(pts)+f"L{pts[-1][0]} 800L{pts[0][0]} 800Z"; q = random.Random(seed); inner = ""
        if shade:                                                      # long blue shadows and wind-drawn waves
            for _ in range(11):
                x, y, w = q.uniform(0, W), q.uniform(pts[2][1]+30, pts[2][1]+150), q.uniform(130, 330)
                inner += path(f"M{f(x-w/2)} {f(y)}Q{f(x)} {f(y-13)} {f(x+w/2)} {f(y-4)}Q{f(x+w*.1)} {f(y+3)} {f(x-w/2)} {f(y)}Z", shade)
        return path(d, mix(c, '#f6dccb', .55)) + clip(d, path(smooth([(x, y-1+6.5*math.exp(-((x-1500)/330)**2)) for x, y in pts])+'L1990 800L-60 800Z', c) + inner)
    def row(fy, xs, h0, h1, c, seed, n):
        q = random.Random(seed); t = []
        for x in xs: t.append((fy(x)+q.uniform(0, 14), x, q.uniform(h0, h1)))
        return "".join(fir(x, y, h, c, q, n, fat=q.uniform(.20, .27)) for y, x, h in sorted(t))
    A = [(-40, 462), (180, 478), (430, 470), (660, 490), (900, 474), (1180, 492), (1420, 470), (1700, 486), (1960, 466)]
    q = random.Random(8); xs = [x+q.uniform(-9, 9) for x in range(-10, 1940, 25) if q.random() < .80 and not 925 < x < 1060]
    ya = lambda x: 478+8*math.sin(x/140)
    s += row(ya, xs, 34, 66, tones("#91a5c2", "#c6cddd", .15), 11, 4) + hill(A, "#aebcd3", "#a2b2cc", 3)
    s += mist(494, 9, "#b9c4d8", .7, 15, 620)
    B = [(-40, 556), (160, 548), (400, 566), (640, 556), (880, 574), (1150, 562), (1400, 572), (1660, 552), (1960, 560)]
    q = random.Random(23); xs = []
    for a, b, st in ((-10, 370, 44), (560, 850, 48), (1110, 1290, 50), (1540, 1930, 46)): xs += [x+q.uniform(-20, 20) for x in range(a, b, st) if q.random() < .86]
    s += row(lambda x: 562+7*math.sin(x/170), xs, 66, 158, tones("#7289a9", "#b3c1d6", .10), 29, 6) + hill(B, "#a0b1cb", "#93a6c3", 5)
    s += mist(588, 8, "#a5b5ce", .75, 25, 720)
    C = [(-40, 634), (200, 640), (460, 652), (720, 646), (960, 656), (1240, 648), (1500, 654), (1740, 640), (1960, 632)]
    q = random.Random(37)
    xs = [-14, 62, 150, 236, 342, 1012, 1088, 1600, 1688, 1772, 1868, 1935]
    s += row(lambda x: 646+4*math.sin(x/90), xs, 140, 272, tones("#5a7394", "#a3b5ce", .06), 41, 7) + hill(C, "#90a4c1", "#8397b7", 7)
    s = SKY + grade(s, (.47, .53, .66), (.80, .60, .56))
    N = dict(body="#1d3346", dark="#162739", snow="#7189a9", snowdark="#425a78", trunk="#17202f"); F = dict(body="#2a435a", dark="#213750", snow="#7d93b0", snowdark="#4d6584", trunk="#1e2b3d")
    for x, b_, h, k, sd in ((560, 672, 330, F, 51), (300, 676, 400, F, 52), (1420, 672, 300, F, 53), (1560, 676, 400, F, 54), (1830, 676, 420, F, 55), (700, 676, 250, F, 56)): s += fir(x, b_, h, k, random.Random(sd), 8, 2.2, .25)
    for x, b_, h, sd in ((410, 694, 570, 61), (640, 692, 440, 62), (1690, 694, 610, 64), (1500, 692, 470, 65)): s += fir(x, b_, h, N, random.Random(sd), 10, 3, .23)
    return s


# ---------- stone and snow
def lump(cx, cy, w, h, r, n=9, sq=2.6):
    p = []
    for i in range(n):
        a = 2*math.pi*(i+r.uniform(-.22, .22))/n; ca, sa = math.cos(a), math.sin(a)
        k = (abs(ca)**sq+abs(sa)**sq)**(-1/sq)*r.uniform(.92, 1.05); p.append((cx+ca*k*w/2, cy+sa*k*h/2))
    return p
def stone(cx, cy, w, h, r, c="#737a94", line=3.4, snow=0):
    p = lump(cx, cy, w, h, r); d = smooth(p, True, .07)
    s = path(d, c)
    s += clip(d, path(poly([(cx-w, cy-h*.05), (cx-w*.25, cy+h*.02), (cx+w*.05, cy+h*.22), (cx+w, cy+h*.27), (cx+w, cy+h), (cx-w, cy+h)]), mix(c, "#2b2746", .34))
              + path(poly([(cx-w*.05, cy-h), (cx+w*.12, cy-h*.2), (cx+w*.32, cy-h*.05), (cx+w, cy-h*.02), (cx+w, cy-h)]), mix(c, "#e9cdb4", .38))
              + path(poly(jag((cx-w*.12, cy-h*.5), (cx-w*.02, cy+h*.1), r, .2, 2), False), "none", 1.7))
    s += path(d, "none", line)
    return s
def cap(pts, thick, r, line=3, c="#d3dbe8", lit="#f0e0d6"):
    """Snow lying on something: along its upper line, hanging over in soft lobes."""
    n = max(5, int((pts[-1][0]-pts[0][0])/15)); up = []; lo = []
    for i in range(n+1):
        t = i/n; x, y = along(pts, t) if t < 1 else pts[-1]; b = math.sin(math.pi*min(1, max(0, t)))**.55
        up.append((x, y-thick*b*r.uniform(.85, 1.1))); lo.append((x, y+thick*(r.uniform(.45, 1.1) if i % 2 else .12)*b+1))
    d = smooth(up+lo[::-1][1:-1], True, .16)
    low = [(x-thick*.35, y+thick*.75) for x, y in up]
    return path(d, lit) + clip(d, path(smooth(low)+f"L{f(pts[-1][0]+40)} {f(pts[-1][1]+90)}L{f(pts[0][0]-40)} {f(pts[0][1]+90)}Z", c)) + path(d, "none", line)
def rock(cx, base, w, h, seed, c="#666e8c", snow=9, line=3.6, top=None):
    """A standing rock: broken outline, planes to the light and away from it, snow on what looks up."""
    r = random.Random(seed); top = top or [(-.50, 0), (-.43, -.44), (-.27, -.62), (-.14, -.95), (.10, -1), (.26, -.72), (.40, -.55), (.50, 0)]
    o = [(cx+x*w, base+y*h) for x, y in top]; p = []
    for a, b in zip(o, o[1:]): p += jag(a, b, r, .07, 2)[:-1]
    p.append(o[-1]); d = poly(p); k = len(o)//2
    a = o[k]; ridge = jag((a[0]-w*.06, a[1]), (cx+w*.02, base), r, .14, 3)
    s = path(d, c)
    inner = path(poly(ridge+[(cx-w, base), (cx-w, base-h*1.2)]), mix(c, "#2b2746", .36))
    inner += path(poly([(a[0], a[1]-9)]+jag((a[0]+w*.04, a[1]+h*.12), (cx+w*.30, base-h*.12), r, .14, 3)+[(cx+w, base-h*.2), (cx+w, base-h*1.2)]), mix(c, "#e9cdb4", .40))
    inner += path(poly(jag((cx-w*.36, base-h*.30), (cx-w*.08, base-h*.42), r, .1, 2)+jag((cx-w*.06, base-h*.12), (cx-w*.30, base-h*.08), r, .1, 2)), mix(c, "#2b2746", .54))
    for x, y, x2, y2 in ((.06, -.62, .18, -.36), (-.24, -.46, -.17, -.22), (.18, -.26, .33, -.10)): inner += path(poly(jag((cx+x*w, base+y*h), (cx+x2*w, base+y2*h), r, .2, 2), False), "none", 1.8)
    s += clip(d, inner) + path(d, "none", line)
    run = []                                                           # snow only where the edge is not steep, in one piece
    for q1, q2 in zip(o, o[1:]):
        if abs(q2[0]-q1[0]) > abs(q2[1]-q1[1])*.62: run += [q1, q2] if not run else [q2]
        elif run: s += cap(run, snow, r, line*.75); run = []
    return s
def drift(x0, x1, base, h, seed, c="#b4c3d8", lit="#e2d6d6", line=3.2, deep="#93a6c3"):
    r = random.Random(seed); n = max(3, int((x1-x0)/70)); p = [(x0, base)]
    for i in range(1, n):
        t = i/n; p.append((x0+(x1-x0)*t, base-h*math.sin(math.pi*t)**.7*r.uniform(.55, 1.08)))
    p.append((x1, base)); d = smooth(p, k=.2)+f"Q{f((x0+x1)/2)} {f(base+13)} {f(x0)} {f(base)}Z"
    low = [(x-6, y+max(3, h*.17)) for x, y in p]; w2 = [(x-22, y+h*.55) for x, y in p]
    return path(d, lit) + clip(d, path(smooth(low, k=.2)+f"L{x1+60} {base+40}L{x0-60} {base+40}Z", c) + path(smooth(w2, k=.2)+f"L{x1+60} {base+40}L{x0-60} {base+40}Z", deep)) + path(smooth(p, k=.2), "none", line)
def icicle(x, y, w, l, r, line=2.8, c="#8db4d2", lit="#d5e8ee", dark="#5b82aa"):
    b = r.uniform(-.12, .12)*w
    d = f"M{f(x-w/2)} {f(y)}C{f(x-w*.42)} {f(y+l*.35)} {f(x-w*.13+b)} {f(y+l*.62)} {f(x+b)} {f(y+l)}C{f(x+w*.16+b)} {f(y+l*.6)} {f(x+w*.40)} {f(y+l*.4)} {f(x+w/2)} {f(y)}Z"
    inner = path(f"M{f(x-w)} {f(y)}L{f(x-w*.12)} {f(y)}L{f(x-w*.02+b)} {f(y+l)}L{f(x-w)} {f(y+l)}Z", dark)
    inner += path(f"M{f(x+w*.12)} {f(y)}L{f(x+w*.30)} {f(y)}L{f(x+w*.06+b)} {f(y+l*.62)}Z", lit)
    return path(d, c) + clip(d, inner) + path(d, "none", line)


# ---------- the road
def road():
    r = random.Random(12); s = f'<rect x="0" y="800" width="{W}" height="280" fill="#1b2b49"/>'
    # the drop: the ice wall goes down in broken pillars, each lower step darker; far down tops of firs in blue
    def wall(y0, y1, var, step, cols, seed, line=0):
        q = random.Random(seed); x = -20; t = ""
        while x < W+20:
            w = q.uniform(*step); b = y1+q.uniform(-var, var); m = x+w*q.uniform(.50, .70); k = q.uniform(8, 26)
            t += path(poly([(x, y0), (x+w+1, y0), (x+w+1, b-k), (m, b), (x+w*.12, b-k*.6), (x, b-k*1.6)]), cols[0], line)
            t += path(poly([(m, y0), (x+w, y0), (x+w, b-k), (m, b)]), cols[1])
            t += path(poly([(x, y0), (x+w*.16, y0), (x+w*.12, b-k*.6), (x, b-k*1.6)]), cols[2])
            if q.random() < .55: yy = q.uniform(y0+(b-y0)*.45, b-k*1.4); t += path(poly([(m, yy), (x+w, yy-q.uniform(5, 12)), (x+w, yy+5), (m+w*.1, yy+13)]), cols[3])
            x += w
        return t
    s += path(f"M-9 1000C300 960 420 1010 700 990S1240 1016 1500 984S1800 1000 1930 972L1930 1090L-9 1090Z", "#1f3352")
    q = random.Random(3)
    for x in [x+q.uniform(-14, 14) for x in list(range(0, 440, 47)) + list(range(1490, 1930, 47))]:
        s += fir(x, 1096, q.uniform(80, 150), dict(body="#19294a", dark="#16233f", snow="#2f4a70", snowdark="#243b5e", trunk="#16223a"), q, 5)
    s += path("M-9 1052C180 1034 300 1062 470 1050S700 1060 960 1056S1400 1046 1560 1056S1800 1040 1930 1050L1930 1090L-9 1090Z", "#223a5c", o=.75)
    s += wall(800, 950, 34, (38, 104), ("#1f3557", "#28436a", "#1a2c4b", "#325480"), 5)
    s += wall(800, 886, 20, (30, 86), ("#33567f", "#4670a0", "#284468", "#6a97bd"), 9, 2.4)
    # the road itself, seen a little from above
    top = [(-20, 692), (150, 688), (420, 693), (760, 688), (1100, 694), (1450, 689), (1700, 693), (1940, 688)]
    lip = [(-20, 798)]; x = -20; q = random.Random(17)
    while x < W+20: x += q.uniform(46, 104); lip.append((x, 799+q.uniform(-4, 6)))
    d = smooth(top)+"L"+smooth(lip[::-1])[1:]+"Z"
    s += path(d, "#9fb1ca")
    t = ""
    for _ in range(26):                                                # trodden snow: long flat tones, never white
        x, y, w = q.uniform(-60, W), q.uniform(698, 786), q.uniform(150, 420); h = 5+(y-690)*.10
        t += path(smooth([(x, y), (x+w*.22, y-h*.8), (x+w*.52, y-h*.55), (x+w*.8, y-h), (x+w, y-h*.1), (x+w*.7, y+h*.5), (x+w*.38, y+h*.35), (x+w*.15, y+h*.7)], True), q.choice(("#aebfd4", "#b4c4d7", "#91a4c0", "#98abc6")))
    def flags(cx, cy, seed, m):                                        # old paving, bare where many feet have gone
        g = random.Random(seed); u = ""; y = cy-11
        for rw in range(m):
            h = 9+rw*2.4+g.uniform(-1, 1); x = cx+g.uniform(-95, -30)-rw*8
            for _ in range(g.randint(2, 3)):
                w = g.uniform(46, 92); j = lambda a: g.uniform(-a, a)
                p = [(x+j(4)+h*.4, y+j(1)), (x+w*.5+j(9), y-1.5+j(1)), (x+w+h*.4+j(4), y+j(1)), (x+w+3+j(3), y+h*.55), (x+w-h*.3+j(4), y+h+j(1)), (x+w*.45+j(9), y+h+1.5), (x-h*.3+j(4), y+h+j(1)), (x-2+j(3), y+h*.5)]
                if g.random() < .86:
                    e = smooth(p, True, .07); col = g.choice(("#7d89a6", "#76819f", "#8490ab"))
                    u += path(e, "#6d7fa1", 3.4, "#7f92b0") + path(e, col) + clip(e, path(smooth([(a, b+3) for a, b in p], True, .07), mix(col, "#3c4468", .18)))
                    if g.random() < .6: u += path(poly(jag((x+w*.4, y+1), (x+w*.52, y+h-1), g, .2, 2), False), "none", 1.4, "#4b5478")
                    if g.random() < .55: xx = x+g.uniform(0, w*.6); u += path(smooth([(xx, y+h*.9), (xx+16, y+h*.35), (xx+40, y+h*.5), (xx+58, y+h), (xx+30, y+h*1.4)], True), "#aebfd4")
                    u += path(e, "none", 1.7, "#454d70") if g.random() < .75 else ""
                x += w+g.uniform(4, 9)
            y += h+3
        return u
    for a in ((160, 742, 1, 2), (420, 766, 2, 2), (690, 728, 3, 2), (905, 764, 4, 2), (1180, 736, 5, 3), (1450, 770, 6, 1), (1660, 736, 7, 2), (1862, 768, 8, 2), (300, 716, 9, 2), (560, 748, 10, 3), (800, 720, 11, 2), (1040, 756, 12, 3), (1330, 722, 13, 2), (1550, 744, 14, 3), (1760, 716, 15, 2), (60, 772, 16, 1)): t += flags(*a)
    for _ in range(60):                                                # feet have been here
        x, y = q.uniform(0, W), q.uniform(704, 784); k = .6+(y-690)*.006
        t += path(f"M{f(x)} {f(y)}q{f(8*k)} {f(-5*k)} {f(17*k)} 0q{f(-8*k)} {f(4*k)} {f(-17*k)} 0Z", "#7f92b0")
    for _ in range(20):
        x, y, w = q.uniform(0, W), q.uniform(706, 786), q.uniform(30, 90); t += path(f"M{f(x)} {f(y)}q{f(w/2)} {f(-5)} {f(w)} 0", "none", 1.6, "#6d80a0")
    rim = [(x, y-7) for x, y in lip]
    t += path(smooth(rim)+"L1950 830L-30 830Z", "#c3cedd")
    s += clip(d, t) + path(smooth(top), "none", 2.6)
    # the overhang and what hangs from it
    q = random.Random(28); x = -4; ic = []
    while x < W+10:
        for _ in range(q.randint(2, 5)):
            w = q.uniform(9, 19); ic.append((x, w, w*q.uniform(1.8, 4.4) if q.random() < .75 else w*q.uniform(4.2, 5.4))); x += w*.86
        x += q.choice((22, 60, 150, 240))*q.uniform(.7, 1.3)
    for x, w, l in ic: s += icicle(x, 812, w, min(l, 74), q)
    low = [(x+q.uniform(-10, 10), y+q.uniform(13, 27)) for x, y in lip]
    d = smooth(lip)+"L"+smooth(low[::-1], k=.21)[1:]+"Z"
    s += path(d, "#8ba2c1") + clip(d, path(smooth([(x, y+7) for x, y in lip])+"L1950 780L-30 780Z", "#cfd6e2")) + path(d, "none", 3.6)
    return s


# ---------- at the road
def plank(p, c, line=3.2, grain=1):
    (x0, y0), (x1, y1), (x2, y2), (x3, y3) = p; d = poly(p); s = path(d, c)
    m = lambda t: ((x0+(x3-x0)*t, y0+(y3-y0)*t), (x1+(x2-x1)*t, y1+(y2-y1)*t))
    a, b = m(.62); u, v = m(.2); s += clip(d, path(poly([a, b, p[2], p[3]]), mix(c, "#2b1f33", .36)) + path(poly([p[0], p[1], v, u]), mix(c, "#f0cfa8", .34)))
    if grain: g, h = m(.45); s += path(f"M{f(g[0]+(h[0]-g[0])*.12)} {f(g[1]+(h[1]-g[1])*.12)}L{f(g[0]+(h[0]-g[0])*.6)} {f(g[1]+(h[1]-g[1])*.6)}", "none", 1.5)
    return s + path(d, "none", line)
def shadow(x, y, w, h, o=.5): return path(f"M{f(x+w*.12)} {f(y-h*.4)}C{f(x-w*.3)} {f(y-h*.5)} {f(x-w*.9)} {f(y+h*.2)} {f(x-w)} {f(y+h*.55)}C{f(x-w*.6)} {f(y+h*.8)} {f(x)} {f(y+h*.6)} {f(x+w*.12)} {f(y-h*.4)}Z", "#5f749a", o=o)
def tuft(x, y, h, seed):
    r = random.Random(seed); s = ""
    for i in range(8):
        a = -1+2*i/7+r.uniform(-.1, .1); l = h*r.uniform(.65, 1)*(1-.2*abs(a)); w = 3.4; ex, ey = x+a*h*.62, y-l
        s += path(f"M{f(x+a*9-w)} {y}Q{f(x+a*13)} {f(y-l*.6)} {f(ex)} {f(ey)}Q{f(x+a*13+w*2)} {f(y-l*.5)} {f(x+a*9+w)} {y}Z", r.choice(("#8a7a66", "#a08d70", "#6f6660")), 2.2)
    return s
def cairn(x, y):
    r = random.Random(6); s = shadow(x, y, 120, 17); yy = y+4
    for w, h, dx in ((104, 33, 0), (84, 27, 5), (72, 25, -4), (50, 21, 3), (36, 18, -1)):
        s += stone(x+dx, yy-h/2, w, h+3, r, r.choice(("#737a94", "#7d7f94", "#696f8b"))); yy -= h-2
    s += cap([(x-18, yy+3), (x+17, yy+2)], 9, r)
    s += cap([(x+18, yy+44), (x+44, yy+45)], 6, r, 2.6) + cap([(x-52, y-27), (x-32, y-28)], 5, r, 2.6)
    return s + drift(x-88, x+74, y+9, 17, 44)
def sledge(x, y):
    wood, dark = "#8a6246", "#6b4a3a"
    g = path("M-92 -2C-60 6 40 6 70 0C100 -6 112 -34 96 -46C84 -53 76 -42 83 -36", "none", 13) + path("M-92 -2C-60 6 40 6 70 0C100 -6 112 -34 96 -46C84 -53 76 -42 83 -36", "none", 6.5, "#5d4438")
    for a in (-66, -14, 40): g += plank([(a-4, -30), (a+5, -30), (a+4, 2), (a-5, 2)], dark, 2.8, 0)
    g += plank([(-98, -44), (54, -41), (76, -29), (-96, -30)], wood)
    g += plank([(-86, -58), (-8, -56), (3, -50), (-3, -44), (8, -42), (-90, -45)][0:1]+[(12, -55), (22, -43), (-90, -45)], "#99704f")
    g += path("M22 -43L12 -49L19 -52L12 -55", "none", 2.6)
    g += path("M-70 -58C-74 -40 -72 -28 -66 -22M-60 -58C-62 -42 -60 -34 -56 -28", "none", 6) + path("M-70 -58C-74 -40 -72 -28 -66 -22M-60 -58C-62 -42 -60 -34 -56 -28", "none", 2.6, "#b9a27c")
    loose = plank([(74, -14), (128, -34), (133, -25), (79, -3)], wood)
    s = shadow(x-20, y, 150, 18) + f'<g transform="translate({x} {y-8}) rotate(-9)">{g}</g>' + f'<g transform="translate({x+18} {y+12})">{loose}</g>'
    r = random.Random(3); s += cap([(x-94, y-50), (x-40, y-58), (x-22, y-60)], 11, r)
    return s + drift(x-150, x-30, y+10, 27, 71) + drift(x+46, x+150, y+13, 15, 73)
def sign(x, y):
    s = shadow(x, y, 130, 17); s += path(poly([(x-9, y+4), (x-5, y-196), (x+3, y-203), (x+10, y-197), (x+12, y+4)]), "#6b4f42")
    s += path(poly([(x+3, y-198), (x+10, y-197), (x+12, y+4), (x+5, y+4)]), "#a37a5b") + path(f"M{x} {y-60}l1 36M{x+4} {y-104}l0 22", "none", 1.6) + path(poly([(x-9, y+4), (x-5, y-196), (x+3, y-203), (x+10, y-197), (x+12, y+4)]), "none", 3.6)
    def arm(yy, way, l, c, rot):
        p = [(-22, -15), (l-20, -15), (l, 0), (l-20, 15), (-22, 14), (-16, 5), (-24, -3)]; d = poly(p)
        a = path(d, c) + clip(d, path(f"M-30 5L{l+9} 5L{l+9} 20L-30 20Z", mix(c, "#2b1f33", .36)) + path(f"M-30 -20L{l+9} -20L{l+9} -9L-30 -9Z", mix(c, "#f0cfa8", .34))) + path(f"M-8 1L{l*.45} 2M{l*.5} -4L{l*.8} -3", "none", 1.6) + path(d, "none", 3.4)
        a += '<circle cx="2" cy="-1" r="2.8" fill="#1a1322"/>'
        return f'<g transform="translate({x+2} {yy}) scale({way} 1) rotate({rot})">{a}</g>'
    r = random.Random(5)
    s += arm(y-122, -1, 72, "#7d5a45", 9) + arm(y-166, 1, 92, "#8f694d", -4)
    s += cap([(x-20, y-180), (x+4, y-183), (x+72, y-187)], 10, r) + cap([(x-50, y-128), (x+18, y-137)], 8, r)
    for a, b, w, l in ((x+30, y-153, 7, 22), (x+42, y-154, 9, 32), (x+54, y-155, 6, 16), (x-34, y-103, 7, 20)): s += icicle(a, b, w, l, r, 2.4)
    return s + drift(x-58, x+64, y+10, 22, 81)
def frozen(x, y, h):
    """A fall that has stopped: long runs of ice between two rocks."""
    r = random.Random(14); s = path(poly([(x-70, y), (x-62, y-h), (x+74, y-h), (x+80, y)]), "#3a5880")
    runs = [(-50, 34, .62, "#6d97bb"), (44, 42, .70, "#7ba6c6"), (-22, 40, .88, "#83aecb"), (22, 40, .96, "#8fb8d2"), (-2, 34, .78, "#a5c9da"), (-42, 22, .92, "#79a3c4"), (58, 24, .92, "#86b0cb")]
    for dx, w, l, c in runs:
        b = y-h+h*l; a = x+dx; d = f"M{f(a-w/2)} {f(y-h-4)}C{f(a-w*.62)} {f(y-h+h*l*.4)} {f(a-w*.40)} {f(b-h*.22)} {f(a-w*.30)} {f(b-14)}Q{f(a-w*.05)} {f(b+15)} {f(a+w*.22)} {f(b-12)}C{f(a+w*.40)} {f(b-h*.25)} {f(a+w*.64)} {f(y-h+h*l*.42)} {f(a+w/2)} {f(y-h-4)}Z"
        s += path(d, c) + clip(d, path(f"M{f(a-w)} {f(y-h-9)}L{f(a-w*.22)} {f(y-h-9)}C{f(a-w*.3)} {f(y-h*.6)} {f(a-w*.1)} {f(y-h*.4)} {f(a-w*.14)} {f(b+20)}L{f(a-w)} {f(b+20)}Z", mix(c, "#3f659a", .5))
             + path(f"M{f(a+w*.12)} {f(y-h)}C{f(a+w*.05)} {f(y-h*.7)} {f(a+w*.22)} {f(y-h*.5)} {f(a+w*.08)} {f(b-h*.12)}C{f(a+w*.30)} {f(y-h*.5)} {f(a+w*.22)} {f(y-h*.7)} {f(a+w*.30)} {f(y-h)}Z", "#dcecf0")) + path(d, "none", 2.8)
    s += cap([(x-66, y-h+3), (x-20, y-h-3), (x+30, y-h), (x+78, y-h+5)], 13, r)
    return s + stone(x-30, y-4, 66, 26, r, "#7fa6c4") + stone(x+34, y-3, 78, 30, r, "#8bb1cc")
def edge():
    s = ""; q = random.Random(2)
    N = tones("#2c425c", "#b9c8dc", .10); N["dark"] = "#22344a"; N["snowdark"] = "#8397b6"
    s += fir(-6, 700, 560, N, random.Random(9), 9, 3.4, .27) + fir(112, 706, 440, N, random.Random(12), 8, 3.4, .27)
    s += fir(1792, 692, 318, N, random.Random(25), 7, 3, .25)
    # back edge of the road: low drifts all along, never two alike
    for a in ((232, 470, 700, 24, 1), (600, 760, 698, 17, 2), (860, 1120, 701, 27, 3), (1040, 1230, 698, 15, 4), (1400, 1600, 700, 25, 5), (1560, 1720, 699, 17, 6)): s += drift(*a)
    s += tuft(424, 698, 38, 1) + tuft(1106, 699, 42, 2) + tuft(1584, 699, 34, 3)
    s += rock(520, 703, 116, 74, 3) + rock(584, 706, 70, 40, 8, "#717892", 7) + drift(452, 640, 710, 14, 9)
    s += fir(676, 700, 124, N, random.Random(33), 6, 2.8, .30) + drift(632, 722, 706, 12, 10)
    s += cairn(812, 700)
    s += rock(1008, 704, 92, 56, 15, "#6d7490", 8) + drift(948, 1066, 709, 12, 16)
    s += rock(1480, 704, 128, 96, 21) + rock(1546, 707, 76, 46, 24, "#717892", 7) + drift(1410, 1600, 712, 15, 22)
    # the frozen fall at the right
    R = [(-.50, 0), (-.46, -.40), (-.34, -.60), (-.28, -.90), (-.05, -1), (.22, -.96), (.36, -.80), (.50, 0)]
    s += shadow(1812, 706, 130, 20) + frozen(1884, 706, 262) + rock(1800, 712, 112, 304, 40, "#5f6786", 14, 4, R) + rock(1974, 714, 128, 350, 47, "#666e8c", 14, 4, R)
    s += rock(1738, 712, 74, 64, 51, "#717892", 8) + drift(1684, 1830, 718, 20, 52) + drift(1800, 1950, 722, 18, 53)
    # the left corner
    s += drift(-30, 214, 712, 30, 61) + sign(92, 716) + rock(196, 714, 84, 48, 62, "#6d7490", 8) + drift(150, 262, 718, 13, 63) + tuft(26, 716, 40, 7)
    return s


# ---------- hanging in from above
def twig(x, y, ang, l, w, r, c, lit, line=2.1):
    """One bough of needles: a feather with teeth to its tip, bending down with its own weight."""
    n = max(7, int(l/9.5)); sp = []; a = ang; px, py = x, y
    for i in range(n+1): sp.append((px, py, a)); px += math.cos(a)*l/n; py += math.sin(a)*l/n; a += (math.pi/2-a)*.055
    def side(k):
        o = []
        for i, (u, v, b) in enumerate(sp[:-2]):
            t = i/n; ww = w*(.42+.58*math.sin(math.pi*min(1, t*1.05+.12)))*(1-t**2*.72); na = b+k*math.pi/2
            o.append((u+math.cos(na)*ww*.34, v+math.sin(na)*ww*.34)); g = ww*r.uniform(.85, 1.12); fa = b+k*math.pi*.29
            o.append((u+math.cos(fa)*g*1.3, v+math.sin(fa)*g*1.3))
        return o
    A, B = side(-1), side(1); e = (sp[-1][0], sp[-1][1]); mid = [(u, v) for u, v, _ in sp]
    d = poly([(x, y)]+A+[e]+B[::-1]); up = A if math.cos(ang) > 0 else B
    s = path(d, c) + path(poly(mid+[p for p in up[::-1]]), lit, o=1)
    for u, v, b in sp[1:-3:2]:
        for k in (-1, 1): s += path(f"M{f(u)} {f(v)}L{f(u+math.cos(b+k*.72)*w*.30)} {f(v+math.sin(b+k*.72)*w*.30)}", "none", 1.3)
    return s + path(d, "none", line) + path(smooth(mid), "none", 2.6)
def bough(pts, r, long, tone, lit, snow=True, ice=3, line=2.4, thick=9):
    """A branch along pts, twigs hanging from it, snow on it."""
    N = 40; p = [along(pts, i/N) for i in range(N)]+[pts[-1]]
    way = 1 if pts[-1][0] > pts[0][0] else -1; s = ""; tw = []
    L = abs(pts[-1][0]-pts[0][0]); m = max(5, int(L/27))
    for i in range(m):
        t = (i+.6)/m; x, y = along(p, min(.999, t)); sz = long*(1-.50*t)*r.uniform(.8, 1.15)
        ang = math.pi/2 - way*r.uniform(.25, .85)
        tw.append((r.random(), x, y, ang, sz))
    for _, x, y, ang, sz in sorted(tw): s += twig(x, y, ang, sz, sz*.17+4, r, tone, lit, line)
    e0, e1 = p[-2], p[-1]; s += twig(e1[0]-way*20, e1[1]-2, math.atan2(e1[1]-e0[1], e1[0]-e0[0]), long*.62, long*.15+3, r, tone, lit, line)
    st = [(x, y-thick*(1-i/N)*.5) for i, (x, y) in enumerate(p)]+[(x, y+thick*(1-i/N)*.5+1) for i, (x, y) in enumerate(p)][::-1]
    s += path(poly(st), "#3a2d38", line)
    if snow:
        for a, b, th in ((.10, .36, 15), (.42, .66, 13), (.70, .97, 10)):
            seg = [along(p, a+(b-a)*k/6) for k in range(7)]; seg = seg if way > 0 else seg[::-1]
            s += cap(seg, th, r, 2.8, "#8ea3c2", "#c6cfdf")
    for i in range(ice):
        t = (i+.7)/ice*.9; x, y = along(p, t); y += 6
        for k in range(r.randint(1, 3)): s += icicle(x+k*11, y, r.uniform(7, 11), r.uniform(22, 54), r, 2.3)
    return s
def front():
    s = ""; r = random.Random(19); D, E, D2, E2 = "#15233a", "#1c3049", "#1c3148", "#294560"
    s += bough([(300, -34), (430, -16), (560, -14), (640, -6)], r, 74, D, E, False, 0)
    s += bough([(1640, -34), (1500, -16), (1390, -16), (1300, -8)], r, 74, D, E, False, 0)
    s += bough([(-30, -26), (110, -18), (260, -20), (400, -8)], r, 120, D, E, False, 0)
    s += bough([(1950, -26), (1800, -18), (1660, -20), (1520, -8)], r, 122, D, E, False, 0)
    s += bough([(-30, 66), (70, 74), (190, 92), (318, 126)], r, 112, D2, E2, True, 4)
    s += bough([(1950, 74), (1850, 82), (1730, 98), (1600, 134)], r, 116, D2, E2, True, 4)
    return s


def main():
    names = [a for a in sys.argv[1:] if a in "back road edge front".split()] or "back road edge front".split()
    def one(k):
        n = HERE/f"{k}.png"; svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">{DRAWN[k]}</svg>'
        print(k, len(svg)//1000, "k", shoot(svg, n, W, H, 2, k != "back"))
    G = dict(back=lambda t: thin(t, .62), road=lambda t: thin(grade(t, (.46, .52, .66), (.62, .56, .60)), .55), edge=lambda t: thin(grade(t, (.62, .67, .76), (.78, .66, .62)), .62), front=lambda t: thin(grade(t, (.70, .74, .82), (.8, .8, .8)), .8))
    DRAWN = {k: G[k](globals()[k]()) for k in names}
    with ThreadPoolExecutor(4) as t: list(t.map(one, names))


main()
