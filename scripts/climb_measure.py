#!/usr/bin/env python3
"""Adds to a hero's entry (made by climb_heroes.py `bring`) what the game also needs: the outline of every piece (`rim`), heel and toe of
both feet, the middle of what he holds.   python scripts/climb_measure.py unity/Assets/Resources/Data/heroes.json src/assets/art <kind> [middle x] [middle y]
Points are px of the finished sheet, y down, like all others in the file."""
import json, math, sys
from pathlib import Path
import numpy as np
from PIL import Image

PARTS = ("body", "bare", "head", "laugh", "arm", "leg", "farLeg", "back", "full", "wing")

def hull(pts):
    pts = sorted(set(map(tuple, pts)))
    def half(ps):
        out = []
        for p in ps:
            while len(out) >= 2 and (out[-1][0]-out[-2][0])*(p[1]-out[-2][1]) - (out[-1][1]-out[-2][1])*(p[0]-out[-2][0]) <= 0: out.pop()
            out.append(p)
        return out
    a, b = half(pts), half(pts[::-1])
    return a[:-1] + b[:-1]

def rim(alpha, x0, y0, most=16):
    """The outline as a convex shape of at most `most` corners: the corner whose loss changes it least goes first."""
    on = alpha > 128
    pts = []
    for y in range(on.shape[0]):
        xs = np.nonzero(on[y])[0]
        if len(xs): pts += [(int(xs[0]), y), (int(xs[-1]) + 1, y), (int(xs[0]), y + 1), (int(xs[-1]) + 1, y + 1)]
    h = hull(pts)
    while len(h) > most:
        n = len(h)
        loss = [abs((h[i][0]-h[i-1][0])*(h[(i+1) % n][1]-h[i-1][1]) - (h[i][1]-h[i-1][1])*(h[(i+1) % n][0]-h[i-1][0])) for i in range(n)]
        h.pop(int(np.argmin(loss)))
    # From the left end round over the top.
    k = min(range(len(h)), key=lambda i: h[i])
    h = h[k:] + h[:k]
    return [[x + x0, y + y0] for x, y in h]

def measure(entry, sheet, middle=None):
    a = np.asarray(sheet.convert("RGBA").getchannel("A"))
    for name in PARTS:
        if name not in entry: continue
        p = entry[name]
        x, y, w, h = p["rect"]
        al = a[y:y+h, x:x+w]
        p["rim"] = rim(al, x, y)
        if name in ("leg", "farLeg"):
            on = al > 128
            low = np.nonzero(on.any(1))[0].max()
            # heel and toe: the ends of the sole, where the foot leaves the ground by less than a tenth of the piece
            band = on[max(0, low - max(6, h * 4 // 25)):low + 1]
            xs = np.nonzero(band.any(0))[0]
            l, r = int(xs.min()), int(xs.max())
            def bottom(col):
                ys = np.nonzero(on[:, max(0, col-3):col+4].any(1))[0]
                return int(ys.max()) + 1
            p["heel"], p["toe"] = [l + 8 + x, bottom(l + 8) + y], [r - 8 + x, bottom(r - 8) + y]
    if middle: entry["arm"]["middle"] = [int(middle[0]), int(middle[1])]
    elif "middle" not in entry["arm"]: entry["arm"]["middle"] = list(entry["arm"]["tip"])
    return entry

if __name__ == "__main__":
    f, folder, kind = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
    every = json.loads(f.read_text(encoding="utf-8"))
    measure(every[kind], Image.open(folder / f"hero_{kind}@2x.webp"), sys.argv[4:6] if len(sys.argv) > 5 else None)
    f.write_text(json.dumps(every, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(every[kind])[:1500])
