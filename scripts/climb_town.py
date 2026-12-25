#!/usr/bin/env python3
"""The city under the tower, as one big paper light box (2026-12-22): hundreds of small folded houses round a lit square, and on
it a landmark for each mask and each thing ink buys, every one on its own round court with paper streets between them.

For the Old climb only: the heroes' road has its town from scripts/climb_day.py, drawn by hand. What the steps `village`, `rebuild`, `stage`, `widen`
and `work` below made for it is gone from the repo, and the game asks for none of it any more.

Local ComfyUI + Qwen-Image 2.1, as scripts/climb_papercut.py (port 8188; not while Unity is in Play). Tries go to
art/redo/town_paper/ (git-ignored); `bring` makes the game's pictures from the picked ones (then run unity_art.py).

  python scripts/climb_town.py city 52                 the empty city (words only)
  python scripts/climb_town.py courts 62               the same city with its courts and streets painted in (from PLACES, LANES)
  python scripts/climb_town.py house fire:43 fang:53   a landmark; fang, clock and storm on green, the rest on magenta
  python scripts/climb_town.py folk smith:71 ...       the people
  python scripts/climb_town.py plinth 53               what a worn mask hangs over
  python scripts/climb_town.py village 11              the village round the great tree (2026-12-24) from words alone; not taken. The one taken
                                                       was made in three steps, each from the picked try (PICK) of the one before:
  python scripts/climb_town.py rebuild 11              the city changed: tower and stairs gone, a wide square, fewer and bigger houses
  python scripts/climb_town.py stage 21                everything moved to its place on the screen, the sky's rings, the slopes full of houses
  python scripts/climb_town.py widen 31                the halo at the tree's crown, a wider floor; `bring` does the rest (settled)
  python scripts/climb_town.py work ice:15 lamps:12    the things the masks work with (WORK)
  python scripts/climb_town.py bring [fire city plain folk village work]  everything picked (or only that) into src/assets/art, about a minute:
     bg_climb_town        the city with every light on
     bg_climb_town_night  the same city as bare card, made from it, so both lie on each other to the pixel. No picture to look
                          at: red says how light the card is, green where a window is, blue its glow (Fx/TownCity.shader)
     bg_road_city, bg_road_city_night   (`bring plain`) the empty city and its dark twin, the road's first town (gone from the repo)
     bg_road_village, bg_road_village_night   (`bring village`) the village without its tree, and its dark twin (gone from the repo)
     ui_work_<thing>      (`bring work`) one thing of the masks' work, with its pale border (gone from the repo)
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
PICK = {"city": 52, "rebuild": 11, "stage": 21, "widen": 31, "courts": 62, "folk": 71, "plinth": 53}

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

# --- The village round the great tree (2026-12-24): a stage, its middle left empty for the tree the game grows there ---

VILLAGE = ("A breathtaking layered paper-cut light box, like the stage of a paper theatre, seen from the front and a little from above: a storybook village at night in a wide valley, made only of folded and stacked sheets of smooth plain card with crisp scissor-cut edges, lit from inside. "
           "It has three clear planes. "
           "Far behind: the night sky, cut in big wide rings of card one behind the other, from deep indigo at the rim through violet and dusky rose to a pale golden glow, the middle of the rings high up in the picture, a little right of the centre. Under the glow only low far hills of blue card with a few tiny roofs: in the middle of the picture stands nothing at all. "
           "On the left side and on the right side: crowded paper houses with tall steep roofs climb two slopes in ranks, like the seats of a theatre round its stage. The nearest houses, at the edge of the square, are big and easy to read, with crooked chimneys, round doors and warm golden windows; higher up they grow smaller and bluer. The two slopes go down toward the middle, and between them it is open. "
           "In front: a very wide open village square, one calm flat empty floor of pale cream card that reaches from the left edge of the picture almost to the right edge, with a clean curved edge toward the houses and one broad flat step; its middle glows warm amber, its ends lie in cool violet shade. Nothing at all stands on it. "
           "Along the bottom edge of the picture the floor ends in a clean curved edge, and under it lie three quiet, plain, dark, smooth terraces of indigo card. "
           "Houses of warm brown, plum and dusky violet card, their walls toward the square lit warm and golden. Deep soft shadows between the sheets, a thin pale cut rim on every sheet. Rich, warm and inviting, a place one would want to live in. "
           "The town screen of a premium PC game. No tower, no castle, no moon, no trees, no stairs, no fountain, no fences, no carts, no people, no outlines, no brush strokes, no grain, no paper texture, no text, no letters, no frame.")
REBUILD = ("Rebuild this picture of a paper-craft city at night into the stage of a paper theatre. "
           "Take the big tower and both stairs away completely: behind the middle there is only the night sky with its rings of card and its pale golden glow, and under it low far roofs in blue shade. "
           "Open a very wide, completely empty square of pale card in front: it reaches from the left edge of the picture to the right edge, one calm flat floor with a clean curved edge, lit softly amber in its middle and cool violet at its two ends. "
           "The paper houses stand only on the left and on the right behind the square, in ranks up two slopes, and they are three times bigger than now and far fewer, with steep roofs and warm golden windows, each one easy to read. "
           "Along the bottom edge of the picture lie three quiet plain dark terraces of smooth indigo card with no houses on them. "
           "Keep the material, the cut card, the warm light and the deep indigo and violet colours. No tower, no stairs, no trees, no people, no text.")
FINISH = ("Finish this picture of a paper-craft village at night, the stage of a paper theatre. The sky and the far roofs in the middle are only a rough mock-up. "
          "Make the sky real: big wide rings of smooth card, cut out and laid one behind the other with soft deep shadows between them and a thin pale cut rim, exactly where and as wide as they are drawn, from deep indigo at the rim through violet and rose to a soft golden glow in the middle. It is a glow, not a moon: no sharp bright disc. "
          "Make the low far roofs in the middle real: tiny paper houses in blue shade with a few lit windows, low hills of blue card behind them. "
          "Fill the two slopes on the left and on the right with many more houses, rank above rank like the seats of a theatre, big and warm in front at the edge of the square, smaller and bluer the higher up, with crooked chimneys and steep roofs of plum, brick red, teal and brown card, their windows lit warm gold. "
          "The front row of houses stands in one flat curve exactly where it stands now; also at the left edge and at the right edge of the picture the floor in front of it is wide and free. "
          "The wide floor stays one calm, completely empty, flat sheet of card with a clean edge, softly amber in the middle, dusky violet at both ends. "
          "The foot of the picture stays quiet: plain smooth dark terraces of indigo card, straight through from left to right, without a stair. "
          "Keep the camera, the places of everything and the light. No tower, no trees, no people, no text, no grain.")
WIDEN = ("Finish this picture of a paper-craft village at night. Keep everything exactly as it is and where it is: the sky of cut rings with its golden glow, the hills, every house, the light, the dark terraces along the foot. Only finish two rough places. "
         "The lowest houses in the left corner and in the right corner are cut off at their feet: finish them as small complete paper houses with doors, standing exactly on the line where they are cut, and clean floor in front of them. "
         "The curved line across the front of the floor becomes a real low step: the big pale floor sheet ends there in one clean cut edge, with a soft shadow on the next flat sheet of the same card just under it. "
         "The floor is smooth plain card, completely empty. No people, no trees, no text, no grain.")
# What the masks work with, each one piece: what it is, how wide (or, "h", how high) it stands in the town in design px, its ground.
WORK = {
    "ice": ("small frozen pond in the snow, seen from low down so that it is a very wide and flat oval: a sheet of pale icy blue card with two white cut cracks and a sheen of lighter blue, one dark navy fishing hole cut into it far on the left side, "
            "and round the ice a ring of chunky low snow drifts, each one a smooth rounded mound of folded white and pale blue card, higher behind and lower in front, no cotton, no wool, no petals", (150, "w"), "magenta"),
    "fish": ("simple fish folded from cream and blue card, hanging straight down on nothing with its head up and its tail down, seen from the side, with one round dark eye, a cream belly, a blue back, and two broad folded fins", (34, "h"), "magenta"),
    "bed": ("low long wooden planter box of brown card, full of dark earth, with exactly three big simple paper flowers standing in it side by side, one red, one golden yellow, one white, each with a round middle, a short thick green stem and two broad leaves", (110, "w"), "magenta"),
    "stones": ("low round well wall under construction, seen from low down, almost from the front, so that the ring is a very wide and flat oval: a ring of big square grey stone blocks lying on the ground, one block high in front, two blocks high on the left, "
               "with a wide gap in front on the right where two blocks are still missing, plain smooth grey card blocks in three greys", (116, "w"), "magenta"),
    "lamps": ("crooked wooden post with one crooked arm to the left and one to the right, from which hang exactly three small round paper lanterns, lit from inside, glowing cream and golden", (118, "h"), "green"),
    "basket": ("round wicker basket of woven brown card strips with two small handles, heaped high with torn square scraps of cream white paper", (74, "w"), "magenta"),
    "fruit": ("round golden-red fruit like a small apple with one short stem and one big green leaf, one big smooth golden shine on its side", (30, "w"), "magenta"),
}
WORK_PICK = {"ice": 15, "fish": 12, "bed": 12, "stones": 15, "lamps": 12, "basket": 12, "fruit": 12}
FLATTER = {"ice": .84, "stones": .90, "fish": .76}      # lying things pressed to the square's own slant, the fish made fatter
WORKED = ("One {what}. It is a small paper-craft model, built from few, big, simple " + CARD + ". " + PLAIN +
          "Seen from the front and from above at an angle. A bold, chunky storybook shape that is still read when it is as small as a thumbnail. Lit warm from the front, clear strong colours, a thin pale cut rim on every piece. "
          "The whole thing visible with a small empty margin. ")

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


def stage(path):
    """A try of `rebuild` moved to where the game needs it: the houses lower, the floor from y 385, the rings round the tree's crown."""
    im = Image.open(path).convert("RGB").resize((2048, 1152), Image.LANCZOS)
    s = 1.6
    cut, floor, foot = round(310 * s), round(382 * s), round(590 * s)
    out = im.copy()
    out.paste(im.crop((0, 0, 2048, cut)), (0, floor - cut))
    out.paste(im.crop((0, cut, 2048, foot)).resize((2048, foot - floor), Image.LANCZOS), (0, floor))
    sky = Image.new("RGB", (2048, 1152), (14, 13, 52))
    d = ImageDraw.Draw(sky)
    for r, c in ((560, (22, 19, 70)), (470, (36, 26, 92)), (385, (58, 36, 112)), (305, (92, 50, 124)), (232, (142, 74, 128)), (165, (196, 112, 122)), (102, (236, 168, 122))):
        d.ellipse([(740 - r) * s, (150 - r * .86) * s, (740 + r) * s, (150 + r * .86) * s], fill=c)
    # Low far roofs behind the tree's place.
    for x in range(400, 920, 21):
        h = 14 + 9 * ((x * 7919) % 5) / 4 + abs(x - 660) * .05
        d.polygon([(v * s, w * s) for v, w in ((x, 384), (x, 384 - h), (x + 11, 374 - h), (x + 22, 384 - h), (x + 22, 384))], fill=(46, 40, 98))
    mask = Image.new("L", (2048, 1152), 0)
    ImageDraw.Draw(mask).polygon([(v * s, w * s) for v, w in (
        (0, 0), (1280, 0), (1280, 205), (1232, 205), (1176, 150), (1130, 210), (1086, 172), (1046, 236), (980, 224), (930, 258), (880, 258), (868, 320), (800, 345), (790, 384),
        (522, 384), (512, 344), (470, 338), (425, 300), (405, 262), (352, 275), (345, 250), (290, 212), (232, 232), (215, 246), (160, 236), (116, 168), (72, 232), (0, 230))], fill=255)
    # The houses at both edges a little higher, so that the floor is as wide as the screen: every column pushed up by its own share.
    a, m = np.asarray(out), np.asarray(mask)
    up = np.interp(np.arange(2048) / s, (0, 200, 430, 800, 1000, 1180, 1280), (66, 34, 0, 0, 8, 44, 76)) * s
    y = np.arange(1152)[:, None]
    line = np.interp(np.arange(2048) / s, (0, 200, 430, 800, 1000, 1180, 1280), (500, 440, 385, 385, 400, 470, 515)) * s
    low = foot - (foot - y) * (foot - line) / (foot - line + up)
    src = np.clip(np.where(y < line - up, y + up, np.where(y < foot, low, y)), 0, 1151).round().astype(int)
    col = np.broadcast_to(np.arange(2048), src.shape)
    out, mask = Image.fromarray(a[src, col]), Image.fromarray(m[src, col])
    out.paste(sky, (0, 0), mask)
    b = io.BytesIO()
    out.save(b, "PNG")
    return b.getvalue()


def widened(path):
    """A try of `stage` with its halo's middle at the tree's crown (740, 160), the lowest houses at both edges cut short, one broad step in the floor."""
    s, (w, h) = 1.6, (2048, 1152)
    a = np.asarray(Image.open(path).convert("RGB"))
    x, y = np.broadcast_to(np.arange(w)[None] / s, (h, w)), np.broadcast_to(np.arange(h)[:, None] / s, (h, w))
    im = Image.fromarray(a).resize((round(w * 1.016), h), Image.LANCZOS).crop((0, 0, w, h))
    up = im.crop((0, round(35 * s), w, 390 * s)).resize((w, round(390 * s)), Image.LANCZOS)
    im.paste(up, (0, 0))
    a = np.asarray(im)
    # The floor's own colours, by how far from its lit middle, laid over the front row's feet.
    far = np.hypot(x - 675, (y - 495) * 3.1)
    line = np.interp(x, (0, 380, 640, 900, 1280), (590, 440, 400, 440, 610))
    free = (y > line + 6) & (y < 606)
    ring = np.arange(0, 760, 20)
    cols = np.array([np.median(a[free & (np.abs(far - r) < 14)], 0) if (free & (np.abs(far - r) < 14)).any() else (0, 0, 0) for r in ring], np.float32)
    for i in range(1, len(cols)):
        cols[i] = cols[i] if cols[i].any() else cols[i - 1]
    floor = Image.fromarray(np.dstack([np.interp(far, ring, cols[:, c]) for c in range(3)]).astype(np.uint8))
    cut = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(cut)
    d.polygon([(v * s, u * s) for v, u in ((0, 452), (100, 448), (190, 440), (262, 430), (300, 437), (240, 480), (170, 520), (0, 606))], fill=255)
    d.polygon([(v * s, u * s) for v, u in ((1280, 456), (1180, 450), (1100, 442), (1035, 432), (1000, 432), (1040, 470), (1120, 510), (1280, 606))], fill=255)
    im.paste(floor, (0, 0), cut)
    # The step: the front of the floor lies one sheet lower.
    d = ImageDraw.Draw(im)
    line = [(v * s, (566 - 62 * abs((v - 640) / 640) ** 2.2) * s) for v in range(-10, 1300, 10)]
    d.line([(v, u + 6 * s) for v, u in line], fill=(74, 58, 104), width=round(9 * s))
    d.line(line, fill=(246, 220, 190), width=round(2 * s))
    b = io.BytesIO()
    im.save(b, "PNG")
    return b.getvalue()


# The lowest houses of the picked try, each cut out as one piece of card (design px) and set (dx, dy) higher up the street, so that the
# square is free from y 445 on over the whole width. From the back to the front.
HOUSES_UP = [
    # The feet of those that stay: only so that all stand in the same shade.
    ((0, 0), [(277, 432), (277, 441), (287, 442.5), (329, 434), (329, 429), (353, 430), (379, 424.5), (379, 417), (389, 419), (428, 411.5), (432, 409), (455, 407),
              (457, 403), (470, 405), (487, 403), (487, 397), (455, 397), (428, 404), (379, 410), (329, 424)]),
    ((0, 0), [(836, 395), (836.5, 402), (870, 407), (886, 407), (886, 403), (905, 406), (906, 417), (930, 419.5), (933, 425), (953, 429), (969, 429), (970.5, 434),
              (993, 438), (1007, 437), (1007, 428), (970, 424), (933, 415), (886, 396)]),
    ((0, -16), [(231, 393), (262, 393), (281.5, 419), (277, 417.5), (277, 446), (247, 453), (232, 452), (232, 430), (238, 429), (226, 410)]),
    ((0, -32), [(165, 417), (170, 408), (206, 374), (214, 384), (219, 392), (238, 428), (232, 429), (232, 458), (190, 467), (165, 464)]),
    ((0, -50), [(75, 422), (82, 400), (90, 390), (100, 373), (110, 371), (113, 362), (118, 358), (122, 362), (122, 371), (137, 374), (170, 419), (165, 420),
                (164.5, 470), (111, 483.5), (100, 482), (100, 423)]),
    ((-22, -82), [(5, 466), (38, 424), (46, 419), (57, 417), (77, 413), (80, 420), (102.5, 456), (100.5, 459), (100.5, 502), (62, 515), (26, 512), (26, 500), (15, 485), (5, 482)]),
    ((0, -10), [(1003, 407), (1022, 388), (1046, 385), (1055, 408), (1057, 409), (1056, 448), (1035, 449), (1007, 443), (1007, 409)]),
    ((0, -22), [(1055, 409), (1077, 390), (1091, 378), (1107, 379), (1112, 388), (1131, 413), (1114, 416), (1114, 461), (1089, 460), (1057, 452)]),
    ((0, -42), [(1110, 433), (1142, 401), (1147, 393), (1149, 400), (1168, 398), (1180, 424), (1177, 428), (1169, 447), (1169, 480), (1156, 480), (1114.5, 467), (1114, 435)]),
    ((0, -53), [(1167.5, 450), (1178, 424), (1199, 422), (1200, 491), (1190, 491), (1168.5, 484)]),
    ((0, -96), [(1199, 442), (1221, 404), (1215, 394), (1258, 391), (1262, 396), (1270, 392), (1281, 405), (1281, 535), (1249, 537), (1200, 519)]),
]
# Where the floor begins in the picked try, under the feet of its lowest houses.
FEET = [(0, 560), (62, 552), (104, 540), (140, 522), (190, 500), (240, 480), (285, 466), (340, 452), (430, 432), (560, 425), (760, 425), (880, 432), (960, 448), (1010, 466),
        (1070, 484), (1120, 502), (1170, 526), (1215, 556), (1280, 572)]


def filled(a, known):
    """`a` where it is known, and its colours carried softly into every place where it is not."""
    if min(known.shape) < 4:
        return np.broadcast_to((a * known[..., None]).sum((0, 1)) / max(known.sum(), 1e-6), a.shape).astype(np.float32)
    h, w = known.shape
    small = lambda v: np.asarray(Image.fromarray(v.astype(np.float32)).resize(((w + 1) // 2, (h + 1) // 2), Image.BOX))  # noqa: E731
    k = small(known)
    c = np.dstack([small(a[..., i] * known) for i in range(3)]) / np.maximum(k, 1e-6)[..., None]
    low = filled(c, np.clip(k * 4, 0, 1) * (k > .01))
    low = np.dstack([np.asarray(Image.fromarray(low[..., i].astype(np.float32)).resize((w, h), Image.BILINEAR)) for i in range(3)])
    return a * known[..., None] + low * (1 - known[..., None])


def ironed(a, r=7, eps=.0011):
    """Its grain out, its cuts kept (a guided filter on its own brightness)."""
    def box(v):
        for ax in (0, 1):
            pad = [(r + 1, r) if i == ax else (0, 0) for i in range(v.ndim)]
            c = np.cumsum(np.pad(v.astype(np.float64), pad, mode="edge"), ax)
            v = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1)
        return v
    g = a @ np.array([.30, .55, .15], np.float32)
    mean, var = box(g), box(g * g)
    var = np.maximum(var - mean * mean, 0)
    out = np.empty_like(a)
    for i in range(3):
        m = box(a[..., i])
        k = (box(g * a[..., i]) - mean * m) / (var + eps)
        out[..., i] = box(k) * g + box(m - k * mean)
    return np.clip(out * .85 + a * .15, 0, 1)


def settled(path):
    """The picked try of `widen`, 2560 x 1440: its lowest houses set higher, the floor one calm sheet with one step, no grain."""
    s, (w, h) = 2, (2560, 1440)
    a = ironed(num(Image.open(path).convert("RGB").resize((w, h), Image.LANCZOS)))
    x, y = np.arange(w)[None] / s, np.arange(h)[:, None] / s
    feet = np.interp(x, *zip(*FEET))
    known = ((y > feet) & (y < 604)).astype(np.float32)
    # Its light is a round one: what is known of it by its distance from the middle, and what is left over beside that.
    far = np.hypot(x - 675, (y - 495) * 3.1)
    ring = np.arange(0, 800, 20)
    cols = [np.median(a[(known > 0) & (np.abs(far - q) < 12)], 0) if ((known > 0) & (np.abs(far - q) < 12)).any() else None for q in ring]
    for i in range(1, len(cols)):
        cols[i] = cols[i - 1] if cols[i] is None else cols[i]
    round_ = np.dstack([np.interp(far, ring, [c[i] for c in cols]) for i in range(3)]).astype(np.float32)
    near_ = blur(known, 60) * 2
    floor = blur(np.clip(round_ + filled(a - round_, known) * np.clip(near_, 0, 1)[..., None], 0, 1), 10)

    def shape(points, dx=0, dy=0):
        im = Image.new("L", (w * 2, h * 2), 0)
        ImageDraw.Draw(im).polygon([((u + dx) * s * 2, (v + dy) * s * 2) for u, v in points], fill=255)
        return num(im.resize((w, h), Image.BOX))

    pieces = [(np.roll(a, (dy * s, dx * s), (0, 1)), shape(points, dx, dy)) for (dx, dy), points in HOUSES_UP]
    # The dark side wall of the third house, hidden behind the red one before.
    wall = shape([(76, 391), (102.5, 392), (102.5, 432), (76, 430)])
    stand = np.maximum(wall, np.max([m for _, m in pieces], 0))
    low = np.where(stand.max(0) > .5, h - np.argmax(stand[::-1] > .5, 0), 0)[None] / s
    back = np.interp(x, (470, 487, 505, 640, 815, 838, 850), (404, 403, 396, 391, 396, 402, 404))
    low = np.where((x > 487) & (x < 836), back + 5, low)
    free = (y > low - 5) & (y < 604)
    bare = blur(free.astype(np.float32), .7)[..., None]
    # Far back, at the hills' foot, it sinks into the blue.
    dusk = np.clip(1 - (y - 392) / 46, 0, 1)
    dusk = (dusk * dusk * (3 - 2 * dusk) * .92 * np.clip(1.25 - np.abs(x - 660) / 330, 0, 1))[..., None]
    floor = floor * (1 - dusk) + np.array([.16, .16, .42], np.float32) * dusk
    out = a * (1 - bare) + floor * bare
    # The soft shade under their feet.
    shade = blur(np.maximum(np.roll(stand, 5 * s, 0), stand), 5 * s) * free
    out *= 1 - .75 * np.clip(shade, 0, 1)[..., None] * (1 - np.array([.30, .26, .52], np.float32))
    out = out * (1 - wall[..., None]) + np.array([.115, .085, .125], np.float32) * wall[..., None]
    for picture, m in pieces:
        out = out * (1 - m[..., None]) + picture * m[..., None]
    # The step: the big sheet ends in one cut edge, the next one lies a little lower.
    d = y - (573 - 38 * np.abs((x - 640) / 640) ** 2.2)
    under = np.clip(d * s, 0, 1) * (y < 615)
    dim = (.17 + .45 * np.exp(-np.clip(d, 0, 99) / 6)) * under
    out *= 1 - dim[..., None] * (1 - np.array([.42, .32, .55], np.float32))
    edge = np.clip(1.3 - np.abs(d + .6) * 1.3, 0, 1)[..., None] * .55
    out = out * (1 - edge) + np.clip(out * 1.25 + .10, 0, 1) * edge
    return pic(out)


# --- The city with its lights out ---


def night(src, homes=None):
    """Made from the lit picture itself: its windows taken out, the big light on it divided away. `homes`: where a window can be at all (0 to 1)."""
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
    if homes is None:
        win = win * np.clip((blur(win, 2) - .12) / .2, 0, 1) * (y > .11)
        win = win * np.clip(1 - (blur(win, 16) - .15) / .10, 0, 1)
    else:       # the village's are bigger, and nothing else on its slopes is as bright
        yellow = np.clip((im[..., 0] - .64) / .14, 0, 1) * np.clip((im[..., 1] - .43) / .11, 0, 1) * np.clip((im[..., 0] - im[..., 2] - .29) / .15, 0, 1)
        win = yellow * np.clip((blur(yellow, 3) - .22) / .2, 0, 1) * homes
    glow = np.clip(blur(win, 5) * 1.5 + blur(win, 13) * 1.9, 0, 1)
    return pic(np.dstack([flat * (1 - .35 * np.clip((y - .72) / .28, 0, 1)), win, glow]))


def homes(size):
    """Where the village's houses stand: the two slopes, not the sky, the hills or the square."""
    s = size[0] / 1280
    im = Image.new("L", size, 0)
    d = ImageDraw.Draw(im)
    for way in ([(0, 130), (90, 130), (130, 150), (200, 178), (270, 215), (330, 240), (390, 250), (440, 285), (500, 312), (560, 345), (650, 365), (650, 386), (560, 390), (487, 402),
                 (430, 411), (379, 423), (329, 433), (287, 440), (200, 432), (0, 432)],
                [(740, 375), (800, 340), (840, 308), (900, 280), (960, 258), (990, 232), (1060, 200), (1130, 178), (1190, 148), (1280, 128), (1280, 438), (1000, 436), (930, 420), (836, 400), (740, 390)]):
        d.polygon([(x * s, y * s) for x, y in way], fill=255)
    return blur(num(im), 2)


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


def handy(key):
    """One of the masks' things: off its ground, in twice its size in the town, a thin pale border round it."""
    _, (size, side), ground = WORK[key]
    path = OUT / f"work_{key}_{WORK_PICK[key]}.png"
    im = off_green(path) if ground == "green" else off_magenta(path)
    if key == "stones":     # the magenta it stood on has coloured its shaded sides
        a = num(im).copy()
        a[..., :3] = a[..., :3] * .25 + (a[..., :3] @ np.array([.30, .55, .15], np.float32))[..., None] * np.array([1.0, .97, .94], np.float32) * .78
        im = pic(a)
    im = im.resize((im.width, round(im.height * FLATTER.get(key, 1))), Image.LANCZOS)
    rim, k = 3, 4        # drawn four times as big, so its edges come out soft
    scale = (size * 2 - 2 * rim) / (im.width if side == "w" else im.height)
    w, h = round(im.width * scale), round(im.height * scale)
    big = Image.new("RGBA", ((w + 2 * rim + 2) * k, (h + 2 * rim + 2) * k), (0, 0, 0, 0))
    # Its colour weighed by its cover while it is made bigger, or a dark edge comes in.
    big.paste(im.convert("RGBa").resize((w * k, h * k), Image.LANCZOS).convert("RGBA"), ((rim + 1) * k, (rim + 1) * k))
    a = num(big)
    c = np.zeros_like(a)
    over(c, (.97, .91, .80), np.clip(rim * k - near(a[..., 3] > .5, rim * k + 6).astype(np.float32) + .5, 0, 1))
    over(c, a[..., :3], a[..., 3])
    c[..., :3] *= c[..., 3:]
    c = c.reshape(c.shape[0] // k, k, c.shape[1] // k, k, 4).mean((1, 3))
    c[..., :3] = np.where(c[..., 3:] > .002, c[..., :3] / np.maximum(c[..., 3:], .002), 0)
    out = pic(c)
    out.save(ART / f"ui_work_{key}@2x.webp", quality=94, method=6, exact=True)
    print(f"ui_work_{key}", out.size, flush=True)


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
    if not only or "work" in only:
        for key in WORK:
            handy(key)
    if not only or "village" in only:
        day = settled(OUT / f"widen_{PICK['widen']}.png")
        dark = night(day, homes(day.size))
        # Its windows shine a little on the card round them.
        glow = num(dark)[..., 2:] * np.array([1, .62, .24], np.float32) * .30
        day = pic(1 - (1 - num(day)) * (1 - glow))
        day.save(ART / "bg_road_village@2x.webp", quality=95, method=6)
        dark.save(ART / "bg_road_village_night@2x.webp", quality=95, method=6)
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
        elif what == "village":
            name, data = f"village_{seed}", c.generate(VILLAGE, [], (2048, 1152), seed, 30)
        elif what == "rebuild":
            at = c.upload("town_city.png", (OUT / f"city_{PICK['city']}.png").read_bytes())
            name, data = f"rebuild_{seed}", c.generate(REBUILD, [at], (2048, 1152), seed, 30)
        elif what == "stage":
            at = c.upload("town_stage.png", stage(OUT / f"rebuild_{PICK['rebuild']}.png"))
            name, data = f"stage_{seed}", c.generate(FINISH, [at], (2048, 1152), seed, 30)
        elif what == "work":
            words, _, ground = WORK[key]
            words = WORKED.format(what=words) + (GREEN if ground == "green" else GROUND.format(gaps=""))
            name, data = f"work_{key}_{seed}", c.generate(words, [], (1024, 1024), seed, 30)
        elif what == "widen":
            at = c.upload("town_widen.png", widened(OUT / f"stage_{PICK['stage']}.png"))
            name, data = f"widen_{seed}", c.generate(WIDEN, [at], (2048, 1152), seed, 30)
        else:
            sys.exit(__doc__)
        (OUT / f"{name}.png").write_bytes(data)
        print(name, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
