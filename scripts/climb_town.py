#!/usr/bin/env python3
"""The city under the tower, as one big paper light box (2026-12-22): hundreds of small folded houses round a lit square, and on
it a landmark for each mask and each thing ink buys, every one on its own round court with paper streets between them.

Local ComfyUI + Qwen-Image 2.1, as scripts/climb_papercut.py (port 8188; not while Unity is in Play). Tries go to
art/redo/town_paper/ (git-ignored); `bring` makes the game's pictures from the picked ones (then run unity_art.py).

  python scripts/climb_town.py city 52                 the empty city (words only)
  python scripts/climb_town.py courts 62               the same city with its courts and streets painted in (from PLACES, LANES)
  python scripts/climb_town.py house fire:43 fang:53   a landmark; fang, clock and storm on green, the rest on magenta
  python scripts/climb_town.py folk smith:71 ...       the people
  python scripts/climb_town.py plinth 53               what a worn mask hangs over
  python scripts/climb_town.py bring [fire city plain folk]  everything picked (or only that) into src/assets/art, about a minute:
     bg_climb_town        the city with every light on
     bg_climb_town_night  the same city as bare card, made from it, so both lie on each other to the pixel. No picture to look
                          at: red says how light the card is, green where a window is, blue its glow (Fx/TownCity.shader)
     bg_road_city, bg_road_city_night   (`bring plain`) the empty city and its dark twin, for the heroes' road (Fx/RoadTown.shader)
     ui_town_<place>      a landmark alive (left) and as the uncoloured paper model it is before it is lit (right), 8 px between
     ui_town_folk_<who>, ui_town_plinth, ui_town_boss_<1 to 3> (a climb's boss with its pale border, for the bar)

Where the places stand on the screen: PLACES here, TownHouse.Spots in Game/Fx/MaskClimbTownHouse.cs (`bring` prints its lines).
"""
import io
import sys
import time
from multiprocessing import Pool
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter as F

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_papercut import CARD, GROUND, PLAIN, bordered, cut_out, near  # noqa: E402

ROOT = HERE.parent
OUT, ART = ROOT / "art" / "redo" / "town_paper", ROOT / "src" / "assets" / "art"

# --- Where everything is, in design px (1280 x 720) ---

# The middle of its court (x, y) and the court's width as painted; how wide the model is; its picked try; turned round.
PLACES = {
    "ranger": (387, 329, 118, 92, 43, False), "fire": (281, 426, 126, 102, 43, False), "necro": (400, 524, 138, 106, 43, False),
    "thorn": (168, 504, 138, 112, 43, False), "storm": (160, 341, 74, 57, 54, False), "frost": (875, 526, 124, 98, 43, True),
    "stone": (505, 248, 97, 82, 43, True), "shell": (275, 259, 95, 84, 43, False), "ram": (196, 178, 88, 78, 43, False),
    "fang": (336, 180, 88, 76, 53, False),
    "printer": (916, 222, 94, 82, 43, True), "fortune": (1077, 288, 102, 88, 43, False), "bell": (1193, 384, 82, 62, 43, True),
    "clock": (780, 286, 70, 50, 53, False), "mender": (941, 364, 118, 98, 43, True), "well": (83, 247, 102, 78, 43, False),
    "school": (1060, 468, 132, 106, 43, True),
}
# The round disc a mask hangs on: its middle and its radius, shares of the drawn model (from its top left).
SIGN = {"ranger": (.33, .65, .085), "fire": (.335, .405, .075), "necro": (.315, .515, .088), "thorn": (.49, .645, .098),
        "storm": (.50, .775, .105), "frost": (.345, .625, .09), "stone": (.37, .43, .098), "fang": (.373, .498, .10),
        "shell": (.49, .64, .11), "ram": (.46, .42, .165)}
# The streets, as a guide for the painter: from a court (or a point) to the next, and how wide.
LANES = [
    (["ranger", (424, 344), (462, 358)], 15), (["fire", (330, 432), (366, 430)], 16), (["necro", (446, 510), (478, 498)], 17),
    (["thorn", (240, 500), (310, 484), (392, 462)], 16), (["thorn", (144, 460), (140, 396), "storm"], 14),
    (["storm", (122, 312), (96, 280), "well"], 12), (["stone", (524, 280), (546, 320)], 13),
    (["stone", (440, 226), (384, 190), "fang"], 11), (["fang", (264, 170), "ram"], 10), (["ram", (214, 206), (246, 234), "shell"], 11),
    (["clock", (768, 304), (748, 328)], 12), (["clock", (836, 262), (876, 234), "printer"], 11), (["mender", (892, 380), (862, 392)], 16),
    (["mender", (948, 310), (936, 254), "printer"], 12), (["frost", (826, 506), (796, 486)], 17),
    (["frost", (946, 520), (1004, 498), "school"], 16), (["school", (1086, 410), (1092, 340), "fortune"], 13),
    (["fortune", (1146, 316), (1178, 350), "bell"], 13),
]
PICK = {"city": 52, "courts": 62, "folk": 71, "plinth": 53}

# --- What the painter is told ---

CITY = ("A breathtaking layered paper-cut light box, seen from high above at an angle: a huge fantasy city at night, made only of folded and stacked sheets of smooth plain card with crisp scissor-cut edges, lit from inside. "
        "Hundreds of tiny crowded paper houses with steep roofs fill the whole picture from the left edge to the right edge and climb the terraces all round an open square; every window is a tiny cut hole with warm golden light behind it. "
        "The square is wide, round and completely empty, of pale card that glows softly amber; it lies in the middle of the picture, a little below the centre. "
        "From the square a broad straight stair of stacked cards leads up to one huge old round tower in the middle of the upper edge of the picture, with a big arched gate at its foot that glows from inside. "
        "Behind the tower the night sky is cut in rings of card, from deep indigo at the rim through violet and rose to a pale golden glow round the tower, with a few tiny punched stars. "
        "In front of the square, along the bottom of the picture, the city ends and dark terraces of indigo card step down and fall away. "
        "The houses are of plain dusky violet-grey and brown card, their walls toward the square lit warm, the far ones sinking into blue shade. Deep soft shadows between the sheets, a thin pale cut rim on every sheet. "
        "The town screen of a premium PC strategy game. No outlines, no brush strokes, no grain, no paper texture, no people, no trees, no text, no letters, no frame.")
COURTS = ("Finish this picture of a paper-craft city at night. The flat beige ovals and the flat beige strips between them are rough mock-ups painted on top. "
          "Turn every flat beige oval, exactly where it is and exactly as wide as it is, into a round open court of pale card, empty and flat, a low round terrace standing in the city, with its neighbouring paper houses standing close round it and a thin pale cut edge and a soft shadow round it. "
          "Turn every flat beige strip into a narrow street of pale card that runs between the houses from court to court. The courts and streets are lit softly amber from the windows beside them. Nothing stands on them, they are completely empty. "
          "Keep everything else exactly as it is: the tower, the stairs, the big square, the sky of cut rings, the crowded little paper houses with their lit windows, the dark terraces in front, the same camera and the same light.")
GREEN = "The background is one perfectly flat, even, pure bright green colour (#00FF00) in every empty place: no scenery, no floor, no shadow on it, no text, no letters, no frame."
# What is itself pink or see-through stands on green, the rest on magenta.
ON_GREEN = {"fang", "clock", "storm"}
MODEL = ("One {what}. It is a small folded paper-craft model, built from " + CARD + ". " + PLAIN +
         "Seen from the front and from high above at an angle, so that its front and the whole top of its roof are both visible, its front facing the viewer. "
         "A chunky storybook shape with a strong clear silhouette, a landmark of a paper city. Every window and the open door is a cut hole with flat warm golden card glowing behind it. "
         "{sign}The whole model visible with a small empty margin. ")
DISC = "On its front, above the door, hangs one big round empty wooden disc with nothing on it. "
HOUSES = {
    "ranger": "archer's lodge with walls of warm timber-brown card, a steep sky-blue roof, a small pointed flag on its tip, and a big round red and white archery target leaning against its side wall",
    "fire": "smithy of the fox, with walls of brick red card, a steep crooked crimson roof whose two gable tips stand up like fox ears, a thick chimney and a wide arched forge door",
    "necro": "small chapel with walls of pale bone-white card, a steep violet roof with two big curved horns on its gable and tall pointed windows",
    "thorn": "round greenhouse with a domed roof of leaf green card like a crown of big pointed leaves, thorny vines curling round its walls",
    "storm": "slim round observatory tower with smooth plain walls of deep indigo blue card and a big smooth golden dome roof, a tall golden zigzag lightning bolt standing on its top, one narrow golden ledge under the dome",
    "frost": "ice house with walls of pale blue card and a thick roof of white snow card, with big icicles cut like a fringe along the edge of its roof",
    "stone": "low massive hut built of big stacked blocks of slate grey card with a heavy slab roof, like a small dolmen with a door",
    "shell": "round turtle house whose whole roof is a big domed turtle shell of sea green card with a pattern of six-sided plates, with low cream walls",
    "ram": "hall with walls of ochre card and a steep orange roof, with two huge curled ram horns of cream card on both sides of its gable",
    "fang": "den of the wolf, with walls of dark plum card and a steep hot pink roof whose edge is cut into a row of big pointed teeth, two long white tusks framing the door",
    "printer": "small crooked printer's shop, tall and narrow, with timber-framed cream card walls, a dark brown roof, a big bay window and a line of blank white paper sheets drying along its front",
    "fortune": "round tent of a fortune teller, striped in violet and gold card, with a pointed top and a big golden crescent moon on its tip, its open flap glowing",
    "bell": "open bell tower of rose red card with a big golden bell hanging in its wide arch under a small pointed roof",
    "clock": "giant hourglass standing in a tall carved frame of brass-coloured card like a small shrine; the hourglass itself is made of solid pale sky blue card with a deep blue heap of card sand in each bulb, nothing about it is see-through; on three steps",
    "mender": "market stall of a mask mender with a big striped red and white awning, a workbench with a few small tools under it and an open glowing shop front behind",
    "well": "round well of pale stone card under a small pointed teal roof on four posts, its water a disc of glowing turquoise card",
    "school": "small school house with walls of warm yellow card, a midnight blue roof with a little bell turret, and a giant open book of white card standing over its door",
}
FOLK = {
    "smith": "blacksmith with a leather apron, a red beard and a hammer over his shoulder",
    "baker": "baker in a white cap and apron carrying a basket of round breads",
    "guard": "town guard in a blue cloak and a pointed helmet carrying a lit yellow lantern",
    "child": "child in a yellow hooded raincoat holding a red paper kite",
    "scholar": "old scholar in a long violet robe with a pointed hat, carrying one big book",
    "lady": "flower seller in a long orange dress and a headscarf with a basket of flowers",
    "piper": "musician in a teal coat and a feathered hat playing a small drum",
}
PERSON = ("One {what}, made as a small layered cut-paper craft figure: it is built from few, big, simple " + CARD + ". " + PLAIN +
          "Seen from the front and a little from above, standing upright on both feet, walking to the right, a small round storybook person with a big head, short legs and a friendly simple face. "
          "The whole figure from head to feet with a small empty margin. " + GREEN)
PLINTH = ("One low round plinth made of two stacked thick discs of pale cream card, the upper one a little smaller, completely empty and flat on top. " + PLAIN +
          "Seen from the front and from high above at an angle, so its top is a wide flat oval, with clean cut card sides. The whole plinth visible with a small empty margin. " + GREEN)

# --- Small helpers: pictures as numbers from 0 to 1 ---


def pic(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))


def num(p):
    return np.asarray(p).astype(np.float32) / 255


def blur(a, r):
    return num(pic(a).filter(F.GaussianBlur(r)))


def grown(mask, size):
    return np.asarray(pic(mask.astype(np.float32)).filter(F.MaxFilter(size))) > 127


def ramp(t, colours):
    cols = [np.array(c, np.float32) / 255 for c in colours]
    n = len(cols) - 1
    t = np.clip(t, 0, 1)[..., None] * n
    out = cols[0] + (cols[1] - cols[0]) * np.clip(t, 0, 1)
    for i in range(1, n):
        out = out + (cols[i + 1] - cols[i]) * np.clip(t - i, 0, 1)
    return out


def over(dst, rgb, a):
    """`rgb` with coverage `a` laid on dst (straight alpha)."""
    a = np.clip(a, 0, 1)[..., None]
    under = dst[..., 3:]
    out = a + under * (1 - a)
    dst[..., :3] = (np.asarray(rgb, np.float32) * a + dst[..., :3] * under * (1 - a)) / np.maximum(out, 1e-4)
    dst[..., 3:] = out


# --- The guide for the courts ---


def guide(city):
    """The empty city with a flat beige oval for every court and a strip for every street."""
    im = Image.open(city).convert("RGB")
    d = ImageDraw.Draw(im)
    beige, s = (222, 184, 140), im.width / 1280

    def spot(p):
        return PLACES[p][:2] if isinstance(p, str) else p

    for way, wide in LANES:
        d.line([(x * s, y * s) for x, y in map(spot, way)], fill=beige, width=round(wide * 1.1 * s), joint="curve")
    for x, y, court, *_ in PLACES.values():
        a, b = court * .56 * s, court * .27 * s
        d.ellipse((x * s - a, y * s - b, x * s + a, y * s + b), fill=beige)
    b = io.BytesIO()
    im.save(b, "PNG")
    return b.getvalue()


# --- The city with its lights out ---


def night(src):
    """Made from the lit picture itself: its windows taken out, the big light on it divided away."""
    im = num(src)
    lum = im @ np.array([.30, .55, .15], np.float32)
    opened = pic(lum)
    for _ in range(3):
        opened = opened.filter(F.MinFilter(7))
    for _ in range(3):
        opened = opened.filter(F.MaxFilter(7))
    opened = num(opened.filter(F.GaussianBlur(2)))
    warm = np.clip((im[..., 0] - im[..., 2] - .14) / .16, 0, 1)
    win = np.clip((lum - opened - .07) / .10, 0, 1) * warm
    out = np.clip(num(pic(win).filter(F.MaxFilter(7)).filter(F.GaussianBlur(1.2))) * 1.4, 0, 1)
    base = lum * (1 - out) + np.minimum(lum, opened * .75) * out
    h, w = base.shape
    small = pic(base).resize((w // 8, h // 8), Image.BOX).filter(F.GaussianBlur(70 / 8))
    big = num(small.resize((w, h), Image.BICUBIC))
    flat = np.clip(base / (big + .10) / 1.55, 0, 1) ** 1.15
    y = np.linspace(0, 1, h)[:, None]
    # The windows proper: small, whole and bright; not a wall the square lights, nor the stairs or the sky.
    win = win * np.clip((blur(win, 2) - .12) / .2, 0, 1) * (y > .11)
    win = win * np.clip(1 - (blur(win, 16) - .15) / .10, 0, 1)
    glow = np.clip(blur(win, 5) * 1.5 + blur(win, 13) * 1.9, 0, 1)
    return pic(np.dstack([flat * (1 - .35 * np.clip((y - .72) / .28, 0, 1)), win, glow]))


# --- A model or a figure off its flat ground ---


def trimmed(rgb, al):
    ys, xs = np.where(al > .1)
    return pic(np.dstack([rgb, al])[ys.min():ys.max() + 1, xs.min():xs.max() + 1])


def off_magenta(path, pink=False):
    a = num(cut_out(Image.open(path), False))
    rgb, al = a[..., :3], a[..., 3].copy()
    if not pink:
        # What is left of the model's shadow: dark magenta that hangs on to the ground.
        off = np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1]
        dusk = (off / np.maximum(rgb.max(-1), .02) > .30) & (off > .05)
        out = al < .5
        for _ in range(60):
            new = out | (grown(out, 3) & dusk)
            if (new == out).all():
                break
            out = new
        gone = out & (al > 0) & dusk
        al *= np.clip(1 - blur(gone.astype(np.float32), 1) * 1.6, 0, 1)
        al[gone] = 0
    return trimmed(rgb, al)


def off_green(path):
    a = num(Image.open(path).convert("RGB")).copy()
    g = a[..., 1] - np.maximum(a[..., 0], a[..., 2])
    ref = np.median(np.concatenate([g[:8].ravel(), g[-8:].ravel()]))
    out = g > ref * .55
    # Its shadow on the ground is the same green, only darker, and next to the bright one.
    dusk = (g / np.maximum(a.max(-1), .02) > .55) & (g > .06)
    for _ in range(80):
        new = out | (grown(out, 3) & dusk)
        if (new == out).all():
            break
        out = new
    al = 1 - blur(grown(out, 3).astype(np.float32), 1)
    al = np.clip((al - .25) / .5, 0, 1)
    a[..., 1] = np.where(grown(out, 9), a[..., 1] - np.clip(g, 0, 1), a[..., 1])
    return trimmed(a, al * largest(al))


def largest(al):
    """1 on the biggest piece of a coverage, 0 on crumbs."""
    im = pic((al > .3).astype(np.float32))
    im.thumbnail((256, 256))
    s = np.asarray(im) > 127
    lab, n, best = np.zeros(s.shape, int), 0, (0, 0)
    for y0, x0 in zip(*np.where(s)):
        if lab[y0, x0]:
            continue
        n += 1
        lab[y0, x0], todo, count = n, [(y0, x0)], 0
        while todo:
            y, x = todo.pop()
            count += 1
            for v, u in ((y, x + 1), (y + 1, x), (y, x - 1), (y - 1, x)):
                if 0 <= v < s.shape[0] and 0 <= u < s.shape[1] and s[v, u] and not lab[v, u]:
                    lab[v, u] = n
                    todo.append((v, u))
        best = max(best, (count, n))
    big = pic((lab == best[1]).astype(np.float32)).filter(F.MaxFilter(3)).resize((al.shape[1], al.shape[0]), Image.BILINEAR)
    return np.clip(num(big) * 2, 0, 1)


# --- A landmark: its pale border, its shade on the court, alive and blank ---

SCALE = 3            # picture px a design px
RIM = 1.7            # the pale border, design px
# Room round the model in its picture, design px: TownHouse (C#) cuts by the same numbers.
SIDE_SHARE, SIDE, TOP, FOOT = .10, 6, 7, 9


def bake(key):
    x, y, court, wide, seed, flip = PLACES[key]
    s = SCALE * 2    # drawn twice as big, so its edges come out soft
    path = OUT / f"{key}_{seed}.png"
    im = off_green(path) if key in ON_GREEN else off_magenta(path, key in ("fortune", "necro"))
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    w, h = round(wide * s), round(im.height * wide * s / im.width)
    im = im.resize((w, h), Image.LANCZOS)
    ox, oy = round((SIDE_SHARE * wide + SIDE) * s), round(TOP * s)
    ch, cw = h + oy + round(FOOT * s), w + 2 * ox
    a = np.zeros((ch, cw, 4), np.float32)
    a[oy:oy + h, ox:ox + w] = num(im)
    al, rgb = a[..., 3], a[..., :3]
    yy, xx = np.mgrid[0:ch, 0:cw].astype(np.float32)
    fx, fy, side = ox + w / 2, oy + h, 1 if x < 640 else -1      # the square's light comes from this side
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    if key == "storm":   # its windows are as gold as its dome: only those below it
        win = np.clip((r - b - .22) / .12, 0, 1) * np.clip((r - .55) / .1, 0, 1) * np.clip((yy - oy - .475 * h) / (.01 * h), 0, 1) * al
    else:
        win = np.clip((r - b - .36) / .16, 0, 1) * np.clip((g - .60) / .12, 0, 1) * np.clip((r - .82) / .10, 0, 1) * al
    if key in SIGN:
        sx, sy, sr = SIGN[key]
        d = np.hypot(xx - (ox + (1 - sx if flip else sx) * w), yy - (oy + sy * h))
        win = win * np.clip((d - sr * w * 1.12) / (1.2 * s), 0, 1)
    lum = rgb @ np.array([.30, .55, .15], np.float32)
    rim = np.clip(RIM * s - near(al > .5, int(RIM * s) + 6).astype(np.float32) + .5, 0, 1)
    toward = np.clip((xx - fx) * side / w + .5, 0, 1)
    high = np.clip((fy - yy) / (h + 1), 0, 1)
    # The shade it throws on its court: away from the square, close to its foot.
    base = np.where(yy > fy - wide * .40 * s, al, 0)
    shade = np.zeros_like(al)
    for k in range(1, 7):
        shade = np.maximum(shade, np.roll(np.roll(base, int(-side * k * 1.15 * s), 1), int(k * .55 * s), 0) * (1 - k * .10))
    shade = np.clip(blur(shade, 1.8 * s) * 1.05, 0, 1) * .62 + blur(base, 3.5 * s) * .22
    halves = []
    for lit in (True, False):
        c = np.zeros((ch, cw, 4), np.float32)
        over(c, (.07, .03, .10) if lit else (.02, .02, .09), np.clip(shade, 0, .78))
        if lit:
            far, by = np.array([.70, .62, .78], np.float32), np.array([1.06, .94, .78], np.float32)
            m = rgb * (far + (by - far) * toward[..., None] ** 1.1) * (1 - .10 * high[..., None])
            m = m * (1 - win[..., None]) + np.array([1.0, .84, .44], np.float32) * win[..., None]
            halo = blur(win, 1.4 * s) * .55 + blur(win, 4 * s) * .70
            m = 1 - (1 - np.clip(m, 0, 1)) * (1 - np.clip(halo * (1 - win), 0, 1)[..., None] * np.array([.95, .55, .20], np.float32))
            edge = np.array([.98, .92, .82], np.float32) * (.78 + .22 * toward[..., None])
        else:
            grey = np.clip((lum * (1 - win) + .10 * win - .06) * 1.02, 0, 1)
            m = ramp(grey, ((22, 24, 54), (70, 82, 136), (130, 146, 198), (196, 208, 238))) * (.86 + .14 * toward[..., None])
            edge = np.array([.66, .74, .94], np.float32) * (.80 + .20 * toward[..., None])
        over(c, edge, rim)
        over(c, m, al)
        if lit:      # the open door's light on the card before it
            spill = blur(np.where(yy > fy - wide * .45 * s, win, 0), 6 * s)
            spill = np.roll(spill, 7 * s, 0)
            spill[:7 * s] = 0
            over(c, (1.0, .74, .36), np.clip(spill * (1 - al) * (1 - rim) * 1.8, 0, .55))
        # Shrunk to half with its colour weighed by its coverage, so no dark edge comes in.
        c = c[:ch // 2 * 2, :cw // 2 * 2]
        c[..., :3] *= c[..., 3:]
        c = (c[0::2, 0::2] + c[1::2, 0::2] + c[0::2, 1::2] + c[1::2, 1::2]) / 4
        c[..., :3] = np.where(c[..., 3:] > .002, c[..., :3] / np.maximum(c[..., 3:], .002), 0)
        halves.append(pic(c))
    size = halves[0].size
    sheet = Image.new("RGBA", (size[0] * 2 + 8, size[1]), (0, 0, 0, 0))
    sheet.paste(halves[0], (0, 0))
    sheet.paste(halves[1], (size[0] + 8, 0))
    sheet.save(ART / f"ui_town_{key}@2x.webp", quality=94, method=6, exact=True)
    sx, sy = SIGN[key][:2] if key in SIGN else (.5, .5)
    return f'new Spot("{key}", {x}, {y}, {court}, {wide}, {1 - sx if flip else sx:.3f}f, {sy:.3f}f),   // {sheet.width} x {sheet.height}'


def bring(only):
    with Pool(6) as p:
        for line in p.imap(bake, [k for k in PLACES if not only or k in only]):
            print(line, flush=True)
    if not only or "city" in only:
        city = Image.open(OUT / f"courts_{PICK['courts']}.png").convert("RGB")
        city.save(ART / "bg_climb_town@2x.webp", quality=95, method=6)
        night(city).save(ART / "bg_climb_town_night@2x.webp", quality=95, method=6)
    if not only or "plain" in only:
        # The same city without the climb's courts: the heroes' road's own (Game/Screens/RoadTown.cs).
        plain = Image.open(OUT / f"city_{PICK['city']}.png").convert("RGB")
        plain.save(ART / "bg_road_city@2x.webp", quality=95, method=6)
        night(plain).save(ART / "bg_road_city_night@2x.webp", quality=95, method=6)
    if only and "folk" not in only:
        return
    for who in FOLK:
        im = off_green(OUT / f"folk_{who}_{PICK['folk']}.png")
        im = im.resize((round(im.width * 164 / im.height), 164), Image.LANCZOS)
        sheet = Image.new("RGBA", (im.width + 16, 180), (0, 0, 0, 0))
        sheet.paste(im, (8, 8))
        a, c = num(sheet), np.zeros((180, im.width + 16, 4), np.float32)
        over(c, (.97, .91, .80), np.clip(5.5 - near(a[..., 3] > .5, 10).astype(np.float32), 0, 1))
        over(c, a[..., :3], a[..., 3])
        pic(c).save(ART / f"ui_town_folk_{who}@2x.webp", quality=94, method=6, exact=True)
    for i, who in enumerate(("thornheart", "stormcoil", "frostbinder"), 1):
        im = Image.open(ART / f"mon_climb_{who}@2x.webp").convert("RGBA")
        im = im.resize((round(im.width * 336 / im.height), 336), Image.LANCZOS)
        bordered(im, .022).save(ART / f"ui_town_boss_{i}@2x.webp", quality=94, method=6, exact=True)
    im = off_green(OUT / f"plinth_{PICK['plinth']}.png")
    im.resize((300, round(im.height * 300 / im.width)), Image.LANCZOS).save(ART / "ui_town_plinth@2x.webp", quality=94, method=6, exact=True)


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    what, jobs = sys.argv[1], sys.argv[2:]
    OUT.mkdir(parents=True, exist_ok=True)
    if what == "bring":
        return bring(jobs)
    from qwen_batch import Comfy
    c = Comfy("http://127.0.0.1:8188")
    for job in jobs:
        t = time.time()
        key, _, seed = job.rpartition(":")
        seed = int(seed)
        if what == "city":
            name, data = f"city_{seed}", c.generate(CITY, [], (2560, 1440), seed, 30)
        elif what == "courts":
            at = c.upload("town_guide.png", guide(OUT / f"city_{PICK['city']}.png"))
            name, data = f"courts_{seed}", c.generate(COURTS, [at], (2560, 1440), seed, 30)
        elif what == "house":
            words = MODEL.format(what=HOUSES[key], sign=DISC if key in SIGN else "") + (GREEN if key in ON_GREEN else GROUND.format(gaps=""))
            name, data = f"{key}_{seed}", c.generate(words, [], (832, 1216) if key == "storm" else (1024, 1024), seed, 30)
        elif what == "folk":
            name, data = f"folk_{key}_{seed}", c.generate(PERSON.format(what=FOLK[key]), [], (832, 1024), seed, 30)
        elif what == "plinth":
            name, data = f"plinth_{seed}", c.generate(PLINTH, [], (1024, 768), seed, 30)
        else:
            sys.exit(__doc__)
        (OUT / f"{name}.png").write_bytes(data)
        print(name, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
