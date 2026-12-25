#!/usr/bin/env python3
"""The ten heroes of the climb as paper puppets in loose pieces, drawn on a local ComfyUI (Qwen-Image 2.1).

  python scripts/climb_heroes.py whole stone ranger:23   a whole hero from his mask (seeds 21 and 22 unless one is given)
  python scripts/climb_heroes.py kit stone ranger:23     his loose pieces side by side, from the whole drawing picked in PICK
  python scripts/climb_heroes.py head ranger             his head alone, if the one in the kit is not the same face; kept as kit seed + 100
  python scripts/climb_heroes.py blobs stone:22          the pieces of that kit with their numbers and a first guess of where they lie, to fill FIT by
  python scripts/climb_heroes.py bring stone             cut out, scaled and turned by FIT -> src/assets/art/hero_<kind>@2x.webp + art/heroes/heroes.json
  python scripts/climb_heroes.py preview stone           put together from those two files alone, in five poses -> art/redo/heroes/preview_<kind>.jpg

`whole` and `kit` need ComfyUI at 127.0.0.1:8188 (about 15 GB of the graphics card, so not while Unity is in Play).
A hero faces right, his weapon is in his own right hand: the arm nearer to us, on top of the body. Never mirror a drawing.
All points in heroes.json are pixels of the finished sheet, x to the right, y down. An angle turns a piece about its pin;
in this script a positive angle is clockwise on the screen (x right, y down), so a positive leg swings back (to the left)
and a positive arm goes forward and down.
"""
import io
import json
import math
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_papercut import CARD, GROUND, PLAIN, cut_out, near  # noqa: E402

ROOT = HERE.parent
TRY = ROOT / "art" / "redo" / "heroes"
WHOLE, KIT = TRY / "whole", TRY / "kit"
ART = ROOT / "src" / "assets" / "art"
JSON = ROOT / "art" / "heroes" / "heroes.json"
MASKS = ROOT / "unity" / "Assets" / "Resources" / "Art"
SEEDS = (21, 22)
MAGENTA = (255, 0, 255)

# who, clothes, what hangs behind, weapon: the words for the whole hero.
HEROES = {
    "stone": ("stone guardian", "a broad heavy body of big plain grey stone slabs with one small patch of green moss, a brown leather belt, heavy square grey stone boots", "nothing",
              "one huge square grey stone hammer on a short thick brown handle, the big hammer head up and in front of him"),
    "ranger": ("hawk archer", "a short sky-blue tunic with a feather-shaped hem, a brown leather belt, dark blue trousers and brown boots", "a short cape of big deep-blue feathers and a brown quiver with arrows hang on his back",
               "one big curved light-brown wooden bow with a straight string, held upright in front of him"),
    "fire": ("fox fire mage", "a short crimson coat whose hem is cut into big orange flame shapes, a dark belt, dark red boots", "one big bushy orange fox tail with a cream tip stands out behind him",
             "one short dark wooden staff with a big simple orange and yellow flame on its upper end, held upright in front of him"),
    "thorn": ("forest keeper", "a short coat made of a few big overlapping green leaves, a brown vine as a belt, brown bark boots", "a cape made of one huge green leaf hangs on the back",
              "one thick crooked brown branch with big thorns and one big fresh green leaf at its upper end, held upright in front of the body"),
    "ram": ("ram brawler", "a rust-red vest, a wide dark leather belt with one round bone buckle, a short kilt of cream wool curls, dark brown hooves for feet", "nothing",
            "one broad axe with a dark wooden handle and one big plain pale bone blade, held up in front of him"),
    "storm": ("storm caller", "a short golden-yellow tunic with one plain charcoal zigzag stripe, a charcoal belt, a hem of round dark grey cloud shapes, charcoal boots", "a short dark grey cape cut like a thundercloud hangs on his back",
              "one spear shaped like a big jagged bright yellow lightning bolt, held upright in front of him"),
    "frost": ("ice duelist", "a short ice-blue coat with a hem of long pointed crystal shapes, a steel-blue belt, steel-blue boots", "a short pale-blue cape with a pointed hem hangs on the back",
              "one long straight sword whose blade is a clear pale-blue ice crystal, pointing forward and up in front of the body"),
    "fang": ("wolf hunter", "a short slate-blue jerkin with a jagged hem, a dark navy belt with three white fangs hanging from it, dark navy boots", "one bushy steel-blue wolf tail with a pale tip stands out behind him",
             "one big curved white knife with a jagged edge and a dark handle, pointing forward in front of him"),
    "necro": ("skull necromancer", "a short very dark violet coat with a ragged pointed hem, cream bone ribs across the chest, a dark belt, cream bone boots", "a short ragged very dark blue cape hangs on his back",
              "one scythe with a dark straight handle and one big curved cream bone blade, held upright in front of him"),
    "shell": ("turtle protector", "a cream belly plate, sea-green arms and legs, a deep-teal belt, sea-green feet", "one big round domed green turtle shell sits on his back",
              "one short heavy dark-teal ship anchor, its two hooks up, held in front of him"),
}

# What a whole drawing is told about the face besides.
FACE = {
    "thorn": "The face is calm, warm and friendly: the corners of the closed mouth turn up in a gentle smile, the brows are soft and relaxed, the dark almond eye holes are open and kind. The leaf crown sits round the forehead; the cheeks are smooth and clear, no thorn and no twig sticks out of the face. ",
}

# The words for his loose pieces: head, torso, weapon arm, a leg, and what hangs behind if it is a piece of its own.
PIECES = {
    "stone": ("the big grey stone mask-head with its green moss", "the torso alone, of grey stone slabs with the brown belt and the stone skirt under it",
              "one grey stone arm whose fist holds the whole big stone hammer by its brown handle", "short thick leg of grey stone with its heavy square stone boot", None),
    "ranger": ("the big blue hawk mask-head", "the torso alone, with the sky-blue tunic and its feather hem, the brown belt, the dark blue feather cape and the brown quiver with arrows",
               "one sky-blue arm with a dark blue mitten hand that holds the whole wooden bow with its string", "short thick leg with dark blue trousers and its brown boot", None),
    "fire": ("the big orange fox mask-head with both ears", "the torso alone, with the crimson coat, the dark belt and the hem of orange flame shapes, without the tail",
             "one crimson arm whose mitten hand holds the whole dark wooden staff with its flame", "short thick dark red leg with its dark red boot", "the big bushy orange fox tail with its cream tip"),
    "ram": ("the big red ram mask-head with both its big curled cream horns, whole to their tips, and both ears", "the torso alone, with the rust-red vest, its plain cream wool front, the dark belt with the round bone buckle and the kilt of cream wool curls",
            "one thick bare red arm with a round shoulder, whose red mitten fist holds the whole big axe by its dark handle", "short thick red leg with its dark brown hoof", None),
    "thorn": ("the big green mask-head with its whole crown of green leaves and thorny brown twigs", "the torso alone, with the short coat of big green leaves, the brown thorny vine belt, the leaf skirt under it and the leaf cape hanging on its back",
              "one light-green arm with its round shoulder, whose mitten hand holds the whole thick brown branch with its thorns and its one big green leaf on top", "short thick green leg with its brown bark boot", None),
    "frost": ("the big ice-blue crystal mask-head with all its crystal spikes", "the torso alone, with the ice-blue crystal coat and its hem of long pointed crystals, the steel-blue belt with its grey buckle and the short pale-blue cape behind it",
              "one steel-blue arm with its round pale-blue shoulder plate, whose mitten hand holds the whole long straight ice sword by its handle", "short thick steel-blue leg with its steel-blue boot", None),
}

# The whole drawing picked: its seed. (Which kit a piece comes from stands in FIT.)
PICK = {"stone": 22, "ranger": 21, "fire": 21, "ram": 21, "thorn": 24, "frost": 22}

CLEAN = ("thorn",)       # drawn with a cream border even in the kit, and strong colours everywhere: `clean` takes border and ground off
TALL = {"stone": 1080}   # sole to the top of the head; everyone else 1000
GAP = 24                 # px between two pieces on the sheet
PALE = ("fire", "necro", "fang", "frost", "ram")   # heads with cream or bone at their edge: there the border cannot be told from the card
FAR = .8                 # the far leg a little darker, so that crossing legs stay apart
ORDER = ("back", "farArm", "farLeg", "leg", "body", "head", "arm")   # from the back to the front

# Where each loose piece lies in the whole drawing (its frame scaled so that the figure stands `tall` px high):
# seed of the kit, number of the piece in it (`blobs` shows them), scale, angle, x and y of its middle. `points` are the joints in
# the same frame: every piece is laid down at angle 0, so one point is both the piece's pin and its place on the body.
# A head drawn alone (`head`, seed + 100) needs only its seed: it lies where it lay in the whole drawing.
# `patch`: parts of the whole drawing itself, laid over a piece: (outline, None or (x0, x1): fading out from x0 to x1).
# `trace`: a part of the whole drawing itself, cut along a line through these points (px of that drawing), its corners rounded; in there
#   `tan`: boxes where the card's brown shadow turns dark green, `renew`: a box where the edge takes its colour from further in.
# `even`: the edge of a piece smoothed along itself where the cut left stripes: [outline, or None for the whole piece].
# `shade`: a piece made darker, so that what lies on it stands out: (how much, or how much of red, green and blue; None, or the colour it
#   is kept to, or "red": the more the redder), or a list of those.
# `edge`: a piece darker towards its edge, like thick card: (px, how much).
# `fill`: a flat shape under a piece, (outline, colour): what the body hides of it.
LIME = (152, 197, 48)    # the green of his legs


def CAP(x, y, wide, tall, lean=0):
    """A strip with a round upper end, `x` its middle, `y` its top; its lower left corner `lean` px further in."""
    r = wide / 2
    return [(x - r * math.cos(t * math.pi / 24), y + r - r * math.sin(t * math.pi / 24)) for t in range(25)] + [(x + r, y + tall), (x - r + lean, y + tall)]


FIT = {
    "stone": {
        "head": (21, 0, .97, 0, 400, 392), "body": (22, 1, 1.174, 0, 410, 822), "arm": (22, 2, 1.174, 0, 715, 582),
        "leg": (22, 3, 1.05, 0, 300, 1071), "farLeg": (22, 4, 1.01, 0, 568, 1073),
        "patch": {"arm": [([(360, 642), (400, 642), (433, 656), (447, 670), (490, 668), (530, 662), (581, 656), (600, 653), (600, 779), (584, 783), (547, 786), (493, 792),
                            (467, 797), (444, 806), (410, 812), (393, 813), (381, 798), (350, 795), (317, 777), (304, 751), (301, 724), (307, 691), (321, 669), (341, 651)], (490, 580))]},
        "points": {"neck": (425, 648), "shoulder": (379, 720), "farShoulder": (545, 705), "hips": (410, 940), "hip": (264, 972), "farHip": (546, 974), "tail": (275, 860), "tip": (970, 440)}},
    "ranger": {
        "head": (122,), "body": (21, 0, .952, -6, 445, 782), "arm": (21, 4, .95, 1, 721, 670),
        "leg": (22, 2, 1.08, 0, 488, 1029), "farLeg": (22, 3, 1.08, 0, 660, 1029),
        "points": {"neck": (550, 635), "shoulder": (552, 692), "farShoulder": (625, 700), "hips": (580, 880), "hip": (468, 945), "farHip": (640, 945), "tail": (430, 690), "tip": (930, 685)}},
    "fire": {
        "head": (21, 0, 1.28, 0, 530, 440), "body": (22, 1, 1.07, 0, 545, 845), "arm": (21, 3, .988, 0, 725, 610),
        "leg": (22, 3, .98, 0, 470, 1050), "farLeg": (22, 4, .98, 0, 660, 1050),
        "shade": {"body": (.74, (165, 18, 42))},
        "fill": {"back": ([(330, 862), (400, 866), (450, 868), (478, 890), (460, 930), (400, 945), (330, 960)], (222, 74, 28))},
        "patch": {"back": [([(60, 480), (262, 480), (264, 600), (290, 645), (304, 690), (325, 725), (340, 820), (412, 850), (408, 880), (392, 915), (345, 1000), (330, 1010), (60, 1010)], None)]},
        "points": {"neck": (590, 690), "shoulder": (497, 745), "farShoulder": (640, 740), "hips": (545, 930), "hip": (444, 995), "farHip": (634, 995), "tail": (430, 890), "tip": (925, 430)}},
    "ram": {
        "head": (21, 0, 1.06, 0, 446, 404), "body": (22, 1, 1.065, 0, 508, 813), "arm": (21, 3, .97, -3, 711, 648),
        "leg": (21, 2, .82, 0, 415, 1048), "farLeg": (21, 4, .82, 0, 630, 1048),
        "even": {"arm": [[(400, 560), (655, 560), (655, 740), (664, 760), (664, 860), (400, 860)], [(655, 670), (697, 670), (697, 730), (655, 730)], [(700, 570), (810, 570), (780, 685), (700, 685)]],
                  "head": [[(330, 540), (480, 540), (560, 600), (640, 540), (690, 540), (690, 700), (330, 700)], [(180, 480), (340, 480), (340, 580), (180, 580)], [(600, 470), (760, 470), (760, 539), (600, 539)]]},
        "shade": {"body": ((.62, 1.15, 1.12), "red"), "arm": (.86, (244, 218, 172))},
        "points": {"neck": (477, 625), "shoulder": (456, 692), "farShoulder": (620, 690), "hips": (505, 950), "hip": (383, 990), "farHip": (598, 990), "tail": (330, 900), "tip": (988, 572)}},
    "thorn": {   # head and arm are the whole drawing's own; body and legs from the kit, the legs' green drawn on up under the hem
        "body": (22, 0, 1, 0, 320, 781), "leg": (22, 3, .88, 0, 376, 998), "farLeg": (22, 5, .9, 0, 535, 999),
        "fill": {"leg": (CAP(346, 850, 66, 124, 6), LIME), "farLeg": (CAP(500, 850, 66, 124, 6), LIME)},
        "shade": {"leg": ((.5, .72, .82), LIME), "farLeg": [((.5, .72, .82), LIME), (.8, None)]},
        "edge": {"arm": (7, .3)},
        "renew": {"head": (560, 480, 700, 680), "arm": (400, 640, 690, 822)},
        "tan": {"head": [(203, 244, 266, 264), (165, 312, 215, 328), (169, 361, 205, 377), (179, 381, 199, 429), (659, 216, 686, 230), (689, 287, 736, 306), (370, 166, 391, 185)]},
        "trace": {"head": [(100, 80), (100, 430), (180, 480), (230, 560), (320, 612), (350.0, 619.0), (372.0, 621.0), (386.7, 625.0), (403.3, 629.7), (420.0, 634.0), (436.7, 638.3), (456.7, 642.0), (476.7, 644.7), (496.7, 646.0), (516.7, 646.3), (536.7, 645.3), (553.3, 642.7), (570.0, 637.7), (586.7, 629.3), (603.3, 618.7), (620.0, 604.3), (633.3, 587.7), (646.7, 564.0), (655.0, 543.3), (700, 480), (735, 380), (770, 260), (700, 90), (420, 60)],
                  "arm": [(415.0, 690.0), (421.7, 676.7), (433.3, 669.3), (451.7, 666.3), (468.3, 669.7), (486.7, 679.7), (506.7, 691.0), (530.0, 703.7), (556.7, 716.3), (571.7, 722.0), (596.7, 729.3), (623.3, 733.0), (650.0, 733.3), (676.7, 731.0), (696.0, 728.7), (701.7, 723.0), (715.0, 711.3), (730.0, 704.0), (743.3, 701.3), (756.7, 690.0), (743.3, 620.0), (723.3, 556.7), (723.3, 440.0), (790.0, 356.7), (990.0, 356.7), (990.0, 640.0), (923.3, 723.3), (890.0, 873.3), (723.3, 923.3), (656.7, 903.3), (675.7, 870.7), (689.0, 847.3), (697.3, 830.7), (705.3, 812.0), (676.7, 814.7), (650.0, 817.7), (623.3, 819.0), (596.7, 818.0), (571.7, 815.7), (556.7, 812.3), (540.0, 808.0), (516.7, 800.0), (490.0, 789.3), (463.3, 777.0), (450.0, 770.0), (436.7, 759.3), (425.0, 745.0), (417.3, 728.3), (413.3, 711.7)]},
        "points": {"neck": (450, 590), "shoulder": (430, 675), "farShoulder": (500, 675), "hips": (430, 850), "hip": (346, 890), "farHip": (500, 890), "tail": (300, 640), "tip": (825, 470)}},
    # Frost lies in a frame of his own, not in the whole drawing's: head a little smaller, body and legs a little longer than drawn there.
    "frost": {
        "head": (21, 0, .90, 0, 480, 402), "body": (21, 1, .91, 0, 446, 815), "arm": (21, 2, .88, -4, 735, 526),
        "leg": (21, 3, .95, 0, 447, 983), "farLeg": (21, 4, .95, 0, 602, 982),
        "shade": {"body": ((.76, .87, .95), None)},   # colder, not greyer: red goes down most
        "points": {"neck": (560, 655), "shoulder": (439, 655), "farShoulder": (610, 670), "hips": (523, 840), "hip": (428, 920), "farHip": (577, 920), "tail": (400, 700), "tip": (1071, 260)}},
}

P_WHOLE = ("One small hero for a paper theatre, a {who}, made as a layered cut-paper craft figure: it is built from few, big, simple " + CARD + ". " + PLAIN +
           "The hero's whole head is the mask of <image1>, the same mask with the same colours, turned three-quarters to the right. Chibi proportions: the big mask-head is half of the figure's whole height, below it is a short stocky little body, like a toy. {face}"
           "Clothes: {clothes}. Behind the figure: {behind}. "
           "Seen from the side in a three-quarter view: the body, the face and both feet point to the RIGHT side of the picture. "
           "Only one arm is visible, his right arm, the one nearer to us: it lies whole on top of the chest, with its round shoulder in plain sight and not covered by any cape, collar or fur, and it reaches forward to the right; its one big simple mitten hand holds {weapon}, clear of the face. The other arm is hidden behind the body and not drawn. "
           "Two short thick legs stand apart with a clear wide gap of background between them. The whole figure is visible with an empty margin all round. Round the whole figure runs one even, clean, cream-white card border. " + GROUND.format(gaps=" between the limbs"))
P_HEAD = ("Edit <image1>. Take the whole body off this paper figure: the torso, the arm and what its hand holds, everything that hangs behind, the legs and the boots are gone, and where they were there is only empty magenta background. "
          "What is left is {head}, exactly the same, in the same place, the same size, the same turn to the right, whole and complete at its lower edge too, which the body does not cover any more. The cream-white border is gone. "
          "Keep the same layered cut-paper craft look, the same colours and the same light. "
          "Every empty place is one perfectly flat, even, pure magenta colour (#FF00FF): no ground, no shadow on the background, no text.")
P_KIT = ("Take the paper figure of <image1> apart into its loose pieces and lay them out flat, side by side, with wide empty gaps between them, none touching another: "
         "1. {head}, turned three-quarters to the right exactly as in <image1>; 2. {torso}, but without head, without arms and without legs, closed and complete at the neck and at the hem; "
         "3. {arm}, stretched out to the right exactly as in <image1>; 4. one {leg}, the toes pointing to the right; 5. the other {leg}, the toes pointing to the right{back}. "
         "Every piece keeps the size, the shape and the proportions it has in <image1>. Every piece is whole and complete, also where it was covered before, and the top end of the arm and of each leg is smooth and round. "
         "Exactly these {n} pieces, each only once. The cream-white border round the figure is gone: no piece has a border. "
         "Keep the same layered cut-paper craft look, the same colours and the same light. "
         "Every empty place is one perfectly flat, even, pure magenta colour (#FF00FF): no ground, no shadow on the background, no text.")


def png(im):
    b = io.BytesIO()
    im.convert("RGB").save(b, "PNG")
    return b.getvalue()


def mask(kind):
    im = Image.open(MASKS / f"climb_mask_{kind}.png").convert("RGBA")
    return im.crop(im.getchannel("A").point(lambda v: 255 if v > 12 else 0).getbbox())


def draw(step, jobs):
    from qwen_batch import Comfy
    c = Comfy("http://127.0.0.1:8188")
    c.check()
    for kind, seed in jobs:
        who, clothes, behind, weapon = HEROES[kind]
        if step == "whole":
            m = mask(kind)
            im = Image.new("RGBA", (m.width + 120, m.height + 120), MAGENTA + (255,))
            im.alpha_composite(m, (60, 60))
            prompt, size, folder = P_WHOLE.format(who=who, clothes=clothes, behind=behind, weapon=weapon, face=FACE.get(kind, "")), (1024, 1280), WHOLE
        elif step == "head":
            im = Image.open(WHOLE / f"{kind}_{PICK[kind]}.png")
            prompt, size, folder = P_HEAD.format(head=PIECES[kind][0]), None, KIT
        else:
            head, torso, arm, leg, back = PIECES[kind]
            im = Image.open(WHOLE / f"{kind}_{PICK[kind]}.png")
            prompt = P_KIT.format(head=head, torso=torso, arm=arm, leg=leg, back=f"; 6. {back}" if back else "", n="six" if back else "five")
            size, folder = (1536, 1536), KIT
        folder.mkdir(parents=True, exist_ok=True)
        ref = c.upload(f"hero_{step}_{kind}.png", png(im))
        for s in [seed] if seed else SEEDS:
            t = time.time()
            (folder / f"{kind}_{s + (100 if step == 'head' else 0)}.png").write_bytes(c.generate(prompt, [ref], size, s, 30))
            print(step, kind, s, round(time.time() - t), "s", flush=True)


# ---- the kit's pieces ----------------------------------------------------------------------------------------------

def clean(im, holes):
    """A drawing off its magenta and its cream border, by how much colour there is: worked at twice the size, so the edge is one soft
    clean line. `holes`: cream shut in between the leaves goes too (a thin pale line, like the lids of the eyes, stays)."""
    big = im.resize((im.width * 2, im.height * 2), Image.LANCZOS)
    a = np.asarray(big).astype(np.float32)
    top, low = a.max(-1), a.min(-1)
    pink = np.minimum(a[..., 0], a[..., 2]) - a[..., 1]
    ground = pink > 45
    pale = (top - low < .31 * top) & (top > 105) & (a[..., 0] >= a[..., 1] - 6)
    # The border, and what is joined to it from outside.
    pad = Image.fromarray(np.pad((ground | pale).astype(np.uint8) * 255, 1, constant_values=255)).copy()
    ImageDraw.floodfill(pad, (0, 0), 128)
    gone = np.asarray(pad)[1:-1, 1:-1] == 128
    if holes:
        thick = Image.fromarray((pale | ground).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MaxFilter(13))
        gone |= (np.asarray(thick) > 0) & (pale | ground)
    keep = Image.fromarray((~gone).astype(np.uint8) * 255)
    keep = keep.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(2.6))
    share = np.clip((np.asarray(keep).astype(np.float32) / 255 - .5) * 3.2 + .5, 0, 1)
    # Specks off.
    lab = Image.fromarray((share > .3).astype(np.uint8) * 255).copy()
    for y, x in np.argwhere(np.asarray(lab)[::24, ::24] == 255) * 24:
        if lab.getpixel((int(x), int(y))) == 255:
            before = (np.asarray(lab) == 100).sum()
            ImageDraw.floodfill(lab, (int(x), int(y)), 100)
            if (np.asarray(lab) == 100).sum() - before < 6000:
                ImageDraw.floodfill(lab, (int(x), int(y)), 0)
            else:
                ImageDraw.floodfill(lab, (int(x), int(y)), 200)
    share *= np.asarray(lab.filter(ImageFilter.MaxFilter(5))) == 200
    # The edge's own colour from a little further in.
    inner = near(share < .5, 12) > 5
    inner &= ~pale | (near(share < .5, 40) > 22)
    out = bled(Image.fromarray(np.dstack([a, inner * 255.]).clip(0, 255).astype(np.uint8), "RGBA"), 16)
    out = np.dstack([np.asarray(out)[..., :3], share * 255 + .5]).astype(np.uint8)
    rgb = Image.fromarray(out[..., :3]).resize(im.size, Image.BOX)
    rgb.putalpha(Image.fromarray(out[..., 3]).resize(im.size, Image.BOX))
    return rgb


def cut(path, strip):
    """`cut_out`, kept beside the drawing: it takes ten seconds and every step needs it."""
    kept = TRY / "cut" / f"{path.parent.name}_{path.stem}.png"
    if not kept.exists() or kept.stat().st_mtime < path.stat().st_mtime:
        kept.parent.mkdir(parents=True, exist_ok=True)
        drawn = Image.open(path).convert("RGB")
        if path.stem.split("_")[0] == "frost":
            Image.fromarray(knifed(drawn, path.stem) if path.parent == KIT and path.stem in KNIFE else iced(drawn), "RGBA").save(kept, compress_level=1)
            return Image.open(kept).convert("RGBA")
        if path.stem.split("_")[0] in CLEAN:
            clean(drawn, True).save(kept, compress_level=1)
            return Image.open(kept).convert("RGBA")
        out = np.asarray(cut_out(drawn, strip)).copy()
        # A string thinner than the edge keeps no colour of its own in there: it gets the one of its least pink pixels.
        bare = (out[..., 3] > 0) & (out[..., :3].max(-1) == 0)
        if bare.any():
            a = np.asarray(drawn).astype(np.int32)[bare]
            pink = np.minimum(a[:, 0], a[:, 2]) - a[:, 1]
            out[..., :3][bare] = a[pink <= np.percentile(pink, 12)].mean(0)
        if path.parent == KIT and strip and path.stem.split("_")[0] not in PALE:
            # The border's rest deep in the notches: pale, and joined to the outside.
            rgb = out[..., :3].astype(np.int32)
            pale = (rgb.min(-1) > 150) & (rgb.max(-1) - rgb.min(-1) < 70)
            gone = out[..., 3] < 128
            for _ in range(45):
                gone |= pale & (np.asarray(Image.fromarray(gone).convert("L").filter(ImageFilter.MaxFilter(3))) > 0)
            soft = np.asarray(Image.fromarray(~gone).convert("L").filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.8)))
            out[..., 3] = np.minimum(out[..., 3], soft)
        Image.fromarray(out, "RGBA").save(kept, compress_level=1)
    return Image.open(kept).convert("RGBA")


# Frost's loose pieces cut out by knife: their outlines read off the kit of seed 21 under a grid. The numbers are px of the
# enlarged crops: (x0, y0, enlarged by) says which. Crystals need straight edges and true points, no matting gives them.
KNIFE = {"frost_21": {
    "head": [((60, 70, 3.6), [(1132, 57), (1155, 88), (1229, 205), (1300, 327), (1364, 440), (1393, 525), (1450, 550), (1510, 582), (1555, 617), (1582, 645), (1584, 540),
                              (1598, 490), (1641, 407), (1677, 342), (1683, 390), (1697, 500), (1714, 620), (1731, 742), (1746, 742), (1765, 706), (1767, 830), (1766, 960),
                              (1767, 1040), (1767, 1128), (1782, 1100), (1810, 1055), (1807, 1130), (1803, 1230)]),
             ((60, 380, 3.6), [(1800, 110), (1789, 220), (1777, 310), (1766, 420), (1750, 540), (1732, 650), (1708, 760), (1682, 860), (1657, 932), (1587, 1036), (1507, 1141), (1437, 1241),
                               (1366, 1358), (1335, 1341), (1290, 1318), (1225, 1293), (1150, 1267), (1080, 1245), (1020, 1219), (962, 1163), (917, 1110), (865, 1086), (817, 1068),
                               (773, 1012), (703, 981), (643, 951), (584, 916), (539, 867), (474, 787), (404, 697), (335, 623), (284, 571), (352, 591), (430, 619), (478, 636),
                               (415, 560), (355, 490), (295, 400), (245, 320), (195, 230), (150, 130), (114, 50)]),
             ((60, 70, 3.6), [(76, 1083), (150, 1117), (250, 1167), (330, 1217), (410, 1268), (377, 1150), (333, 1040), (284, 920), (244, 830), (209, 730), (170, 643), (230, 697), (300, 757),
                              (370, 827), (430, 872), (478, 904), (470, 860), (433, 790), (406, 730), (408, 690), (411, 610), (403, 530), (388, 430), (375, 330), (357, 235),
                              (440, 317), (530, 417), (577, 467), (599, 532), (647, 597), (730, 556), (820, 521), (900, 500), (1003, 489), (1020, 470), (1032, 420), (1044, 350),
                              (1062, 290), (1087, 220), (1107, 150)])],
    "body": [((60, 790, 3.4), [(714, 315), (727, 280), (757, 210), (782, 152), (816, 118), (850, 94), (890, 76), (935, 72), (985, 76), (1020, 88), (1060, 104), (1100, 121), (1160, 134),
                               (1235, 138), (1300, 117), (1400, 88), (1485, 74), (1520, 92), (1568, 127), (1613, 167), (1647, 217), (1662, 252), (1669, 300), (1653, 350), (1647, 400),
                               (1645, 462), (1630, 490), (1620, 540), (1610, 610), (1604, 700), (1603, 764), (1630, 762)]),
             ((60, 1000, 3.4), [(1637, 125), (1642, 178), (1626, 194), (1652, 260), (1687, 350), (1732, 470), (1772, 580), (1806, 735), (1762, 686), (1718, 643), (1711, 700), (1720, 804),
                                (1684, 763), (1634, 705), (1622, 730), (1612, 889), (1572, 850), (1505, 778), (1476, 870), (1450, 950), (1428, 1014), (1397, 935), (1322, 824), (1277, 888),
                                (1232, 955), (1210, 962), (1188, 1019), (1167, 960), (1150, 928), (1113, 866), (1060, 957), (1008, 1046), (985, 1038), (969, 1048), (961, 980), (946, 880),
                                (936, 836), (908, 831), (870, 862), (828, 909), (800, 932), (770, 951), (761, 900), (746, 831), (690, 848), (622, 864), (578, 875), (572, 835), (545, 797),
                                (500, 765), (440, 749), (400, 754), (370, 727), (320, 697), (270, 677), (200, 662), (130, 654), (84, 655), (152, 587), (203, 532), (273, 452), (343, 382),
                                (404, 302), (444, 252), (484, 187), (534, 97), (584, 12)]),
             ((60, 790, 3.4), [(624, 640), (664, 550), (703, 452), (728, 387), (750, 327), (764, 294)])],
    "arm": [((650, 800, 3.5), [(53, 330), (65, 281), (88, 232), (122, 193), (166, 166), (215, 153), (260, 150), (310, 157), (354, 175), (393, 203), (418, 233), (440, 271), (500, 286), (600, 311),
                               (740, 343), (880, 373), (1000, 396), (1100, 415), (1190, 423), (1215, 415), (1260, 396), (1310, 388), (1409, 383), (1417, 360), (1420, 335), (1397, 303),
                               (1352, 258), (1291, 209), (1342, 147), (1387, 96), (1430, 134), (1480, 184), (1512, 217)]),
            ((1000, 480, 3.6), [(302, 1367), (1337, 284), (1440, 213), (1590, 129), (1691, 79), (1633, 270), (1569, 449), (462, 1519), (490, 1540), (627, 1662)]),
            ((650, 800, 3.5), [(1833, 497), (1748, 604), (1692, 557), (1622, 497), (1572, 459), (1530, 443), (1530, 470), (1499, 533), (1511, 572), (1513, 610), (1496, 655), (1467, 692), (1429, 726),
                               (1377, 749), (1310, 759), (1260, 757), (1223, 752), (1213, 847), (1130, 864), (1064, 879), (1083, 800), (1107, 740), (1122, 684), (1000, 694), (880, 702),
                               (740, 709), (590, 711), (530, 699), (440, 667), (330, 632), (224, 599), (182, 558), (132, 513), (98, 474), (68, 430), (53, 380)])],
    # The shafts are longer than drawn (LONGER), so that their ends stay under the hem when they swing.
    "leg": [((960, 1200, 4), [(115, -230), (135, -262), (175, -282), (290, -288), (405, -280), (448, -260), (467, -225), (463, 134), (458, 250), (448, 442), (538, 492), (617, 569), (617, 682),
                              (560, 689), (480, 692), (390, 694), (325, 687), (240, 662), (120, 630), (104, 622), (99, 608), (108, 400), (113, 250), (115, 140)])],
    "farLeg": [((960, 1200, 4), [(1012, -200), (1032, -232), (1072, -252), (1195, -258), (1310, -250), (1355, -230), (1376, -195), (1377, 300), (1373, 470), (1478, 537), (1569, 604), (1569, 707),
                                 (1530, 719), (1450, 727), (1360, 729), (1290, 729), (1200, 709), (1060, 685), (1034, 672), (1021, 650), (1018, 500), (1013, 300)])],
}}
LONGER = {"frost_21": [(975, 1090, 1240, 1290), (1200, 1315, 1256, 1306)]}   # x0, x1: above the third number the shaft goes on, made of its own card down to the fourth


def knifed(drawn, name):
    a = np.asarray(drawn).astype(np.float32).copy()
    for x0, x1, top, low in LONGER[name]:
        for j in range(1, 130):
            k = (j - 1) % (2 * (low - top))
            a[top - j, x0:x1] = a[top + (k if k < low - top else 2 * (low - top) - 1 - k), x0:x1]
    out = np.zeros((*a.shape[:2], 4), np.float32)
    out[..., :3] = a
    q = 4
    m = Image.new("L", (a.shape[1] * q, a.shape[0] * q), 0)
    for piece in KNIFE[name].values():
        p = [(x / k + x0, y / k + y0) for (x0, y0, k), line in piece for x, y in line]
        for _ in range(3):   # round where the outline bends a little, sharp where it turns a corner
            new = []
            for i, b in enumerate(p):
                o, c = p[i - 1], p[(i + 1) % len(p)]
                u, v = math.atan2(b[1] - o[1], b[0] - o[0]), math.atan2(c[1] - b[1], c[0] - b[0])
                if abs((v - u + math.pi) % (2 * math.pi) - math.pi) > math.radians(34):
                    new.append(b)
                else:
                    r = [min(.25, 9 / max(1e-6, math.dist(b, e))) for e in (o, c)]
                    new += [(b[0] + (o[0] - b[0]) * r[0], b[1] + (o[1] - b[1]) * r[0]), (b[0] + (c[0] - b[0]) * r[1], b[1] + (c[1] - b[1]) * r[1])]
            p = new
        ImageDraw.Draw(m).polygon([((x + .5) * q, (y + .5) * q) for x, y in p], fill=255)
    m = np.asarray(m.resize((a.shape[1], a.shape[0]), Image.BOX).filter(ImageFilter.GaussianBlur(.6)))
    # Cream left in the last px of the edge takes the colour of the card beside it.
    calm = np.asarray(drawn.filter(ImageFilter.GaussianBlur(.8))).astype(np.float32)
    calm[:1240] = np.where((np.arange(a.shape[1]) > 960)[None, :, None] & (np.arange(1240) > 1090)[:, None, None], a[:1240], calm[:1240])
    cold = calm[..., 2] - calm[..., 0] > 10
    edge = near(m < 250, 14) < 8
    known = (m > 200) & (cold | ~edge)
    own = a * known[..., None]
    for _ in range(14):
        total, count = np.zeros_like(own), np.zeros(own.shape[:2], np.float32)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            k = np.roll(known, (dy, dx), (0, 1))
            total += np.roll(own, (dy, dx), (0, 1)) * k[..., None]
            count += k
        fresh = ~known & (count > 0)
        own[fresh] = total[fresh] / count[fresh][:, None]
        known |= fresh
    soft = np.asarray(Image.fromarray(own.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))).astype(np.float32)
    own = np.where(((m > 200) & (cold | ~edge))[..., None], own, np.where(near(~known, 8)[..., None] > 5, soft, own))
    return np.dstack([np.where(known[..., None], own, a), m]).clip(0, 255).astype(np.uint8)


def iced(drawn):
    """Frost only: off the magenta and out of the cream border by colour. Everything of him is colder than the card
    (more blue than red), the border is warmer: what is warm and joined to the outside goes, up to 40 px deep."""
    out = np.asarray(cut_out(drawn, False)).copy()
    rgb = np.asarray(Image.fromarray(out[..., :3]).filter(ImageFilter.GaussianBlur(.7))).astype(np.int32)
    warm = (rgb[..., 2] - rgb[..., 0] < 22) & (rgb.max(-1) > 95)
    gone = out[..., 3] < 128
    outside = near(gone, 48)
    warm &= outside < 40
    # Only through places at least 5 px wide, so that a white fold line between two crystals is no way in.
    def grown(m, n):
        return np.asarray(Image.fromarray(m).convert("L").filter(ImageFilter.MaxFilter(n))) > 0
    def eaten(m, n):
        return ~grown(~m, n)
    warm = grown(eaten(warm | gone, 5), 5) & (warm | gone)
    for _ in range(80):
        more = gone | (warm & grown(gone, 3))
        if (more == gone).all():
            break
        gone = more
    stay = ~gone
    stay = eaten(grown(stay, 5), 5)           # hair cracks closed
    stay = grown(eaten(stay, 5), 5) | (stay & (near(~stay, 12) > 3))   # and crumbs off
    # The edge's colour from 3 px further in, carried out: no cream or pink is left in the seam.
    deep = eaten(stay, 5) & ~warm
    own, known = out[..., :3].astype(np.float32) * deep[..., None], deep.copy()
    for _ in range(16):
        total, count = np.zeros_like(own), np.zeros(own.shape[:2], np.float32)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            k = np.roll(known, (dy, dx), (0, 1))
            total += np.roll(own, (dy, dx), (0, 1)) * k[..., None]
            count += k
        fresh = ~known & (count > 0)
        own[fresh] = total[fresh] / count[fresh][:, None]
        known |= fresh
    rim = near(~stay, 10) < 5
    use = (rim | ~stay) & known
    out[..., :3][use] = own[use]
    soft = np.asarray(Image.fromarray((stay * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))).astype(np.float32) / 255
    out[..., 3] = (np.clip((soft - .22) / .56, 0, 1) * 255 + .5).astype(np.uint8)
    return out


def blobs(kind, seed):
    """The loose pieces of one kit, cut off the magenta: [(box, picture)], from the left to the right."""
    kit = cut(KIT / f"{kind}_{seed}.png", seed > 100)
    alpha = kit.getchannel("A")
    # Small holes and breaks closed first, so that a bow and its thin string stay one piece.
    small = alpha.point(lambda v: 255 if v > 60 else 0).filter(ImageFilter.MaxFilter(7)).resize((kit.width // 2, kit.height // 2), Image.NEAREST)
    lab, found = np.asarray(small).copy(), []
    for n in range(1, 200):
        ys, xs = np.nonzero(lab == 255)
        if not len(ys):
            break
        im = Image.fromarray(lab).copy()
        ImageDraw.floodfill(im, (int(xs[0]), int(ys[0])), n)
        lab = np.asarray(im).copy()
        if (lab == n).sum() > 900:
            found.append(n)
    out = []
    for n in found:
        m = Image.fromarray(((lab == n) * 255).astype(np.uint8)).resize(kit.size, Image.NEAREST)
        one = kit.copy()
        one.putalpha(ImageChops.multiply(alpha, m))
        box = one.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox()
        out.append((box, one.crop(box)))
    return sorted(out, key=lambda b: b[0][0])


def figure(kind):
    """The picked whole drawing without its border, in the finished scale: standing `tall` px high. Its frame is the frame of FIT."""
    im = cut(WHOLE / f"{kind}_{PICK[kind]}.png", True)
    box = im.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox()
    k = TALL.get(kind, 1000) / (box[3] - box[1])
    return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS), k


def placed(piece, scale, angle, at, size):
    """A piece turned and scaled about its middle, its middle at `at`, on an empty picture of `size`."""
    a = math.radians(angle)
    c, s = math.cos(a) / scale, math.sin(a) / scale
    mx, my = piece.width / 2, piece.height / 2
    return piece.transform(size, Image.AFFINE, (c, s, mx - c * at[0] - s * at[1], -s, c, my + s * at[0] - c * at[1]), Image.BICUBIC)


def guess(piece, whole):
    """Where a loose piece lies in the whole drawing: (error, scale, angle, x, y), by the colours, coarse then fine."""
    def tries(q, scales, angles):
        w = np.asarray(whole.resize((whole.width // q, whole.height // q), Image.BOX)).astype(np.float32) / 255
        pad = 200 // q
        H, L = w.shape[0] + 2 * pad, w.shape[1] + 2 * pad
        air = np.full((H, L, 3), (1, 0, 1), np.float32)
        air[pad:-pad, pad:-pad] = np.where(w[..., 3:] > .5, w[..., :3], np.float32((1, 0, 1)))
        fw, fw2 = np.fft.rfft2(air, axes=(0, 1)), np.fft.rfft2((air ** 2).sum(-1))
        best = []
        for s in scales:
            for a in angles:
                p = np.asarray(placed(piece, s / q, a, (L / 2, H / 2), (L, H))).astype(np.float32) / 255
                m = (p[..., 3] > .5).astype(np.float32)
                area = m.sum()
                if area < 12:
                    continue
                c = p[..., :3] * m[..., None]
                e = np.fft.irfft2(fw2 * np.conj(np.fft.rfft2(m)) - 2 * (fw * np.conj(np.fft.rfft2(c, axes=(0, 1)))).sum(-1), (H, L)) + (c ** 2).sum()
                e = e / area - .06 * math.log(area * q * q)
                y, x = np.unravel_index(e.argmin(), e.shape)
                dy, dx = (y + H // 2) % H - H // 2, (x + L // 2) % L - L // 2
                best.append((float(e[y, x]), s, a, (L / 2 + dx - pad) * q, (H / 2 + dy - pad) * q))
        return min(best)
    _, s, a, *_ = tries(10, [.7 * 1.09 ** n for n in range(9)], range(-40, 41, 10))
    return tries(5, [s * k for k in (.95, 1, 1.05)], [a - 4, a, a + 4])


def show(job):
    """A kit with its pieces numbered, and a first guess of where each lies in the whole drawing."""
    kind, seed = job
    from concurrent.futures import ThreadPoolExecutor
    whole, _ = figure(kind)
    pieces = blobs(kind, seed)
    kit = Image.open(KIT / f"{kind}_{seed}.png").convert("RGB")
    d = ImageDraw.Draw(kit)
    for i, (box, _) in enumerate(pieces):
        d.rectangle(box, outline=(255, 255, 255), width=3)
        d.text((box[0] + 6, box[1] - 44), str(i), fill=(255, 255, 255), font=ImageFont.load_default(40))
    sheet = Image.new("RGB", (whole.width * 2 + 1100, max(whole.height, 1100)), (70, 72, 90))
    kit.thumbnail((1090, 1090))
    sheet.paste(kit, (whole.width * 2 + 10, 0))
    sheet.paste(whole, (0, 0), whole)
    faint = Image.new("RGBA", whole.size, (70, 72, 90, 255))
    faint.alpha_composite(whole)
    with ThreadPoolExecutor(4) as pool:
        found = list(pool.map(lambda b: guess(b[1], whole), pieces))
    for i, ((_, p), g) in enumerate(zip(pieces, found)):
        print(f"{kind}:{seed} {i}: {p.width}x{p.height}  scale {g[1]:.3f}  angle {g[2]}  at ({g[3]:.0f}, {g[4]:.0f})  error {g[0]:.3f}", flush=True)
        faint.alpha_composite(placed(p, *g[1:3], g[3:], whole.size))
    sheet.paste(faint.convert("RGB"), (whole.width, 0))
    sheet.save(TRY / f"blobs_{kind}_{seed}.jpg", quality=90)


# ---- the finished sheet ---------------------------------------------------------------------------------------------

def bled(im, reach=14):
    """The edge's colours carried out under the clear pixels, so that no dark rim shows when the game scales it."""
    a = np.asarray(im).astype(np.float32)
    known, own = a[..., 3] > 128, a[..., :3].copy()
    own[~known] = 0
    solid = known.copy()
    for _ in range(reach):
        total, count = np.zeros_like(own), np.zeros(own.shape[:2], np.float32)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            k = np.roll(known, (dy, dx), (0, 1))
            total += np.roll(own, (dy, dx), (0, 1)) * k[..., None]
            count += k
        fresh = ~known & (count > 0)
        own[fresh] = total[fresh] / count[fresh][:, None]
        known |= fresh
    rgb = np.where(solid[..., None], a[..., :3], own)
    return Image.fromarray(np.dstack([rgb, a[..., 3]]).clip(0, 255).astype(np.uint8), "RGBA")


def outline(points, size):
    """A shape given in FIT's frame as a soft-edged mask."""
    m = Image.new("L", (size[0] * 2, size[1] * 2), 0)
    ImageDraw.Draw(m).polygon([((x + 200) * 2, (y + 200) * 2) for x, y in points], fill=255)
    return m.resize(size, Image.BOX)


def even(im, where=None, deep=5):
    """The outermost `deep` px of a piece smoothed along its edge, never across it: the cut leaves fine stripes there, and a breath of pink."""
    a = np.asarray(im).astype(np.float32)
    d = near(a[..., 3] <= 128, deep + 6)
    out = a[..., :3].copy()
    red = out[..., 0] - out[..., 1] > 50
    clean = np.where(red, np.minimum(out[..., 2], out[..., 1] * .8), out[..., 2])
    out[..., 2] = np.where(d < deep + 2, clean, out[..., 2])

    def blur(v):
        for axis in (0, 1):
            v = sum(np.roll(v, i, axis) * math.exp(-i * i / 128) for i in range(-18, 19))
        return v
    base = out.copy()
    for b in range(1, deep + 3):
        w = np.clip(1.2 - np.abs(d - b), 0, 1) * (a[..., 3] > 128)
        here = (d >= b - .5) & (d < b + .5)
        share = blur(w)
        mean = np.dstack([blur(base[..., c] * w) for c in range(3)]) / np.maximum(share, 1e-4)[..., None]
        k = np.clip((deep + 2.5 - b) / 2, 0, 1)
        out[here] = (mean * k + base * (1 - k))[here]
    if where is not None:
        m = np.asarray(where).astype(np.float32)[..., None] / 255
        out = out * m + a[..., :3] * (1 - m)
    return Image.fromarray(np.dstack([out, a[..., 3]]).clip(0, 255).astype(np.uint8), "RGBA")


def rounded(points, steps=8):
    """A closed line through the points without corners."""
    out, n = [], len(points)
    for i in range(n):
        p = [np.float64(points[(i + j) % n]) for j in (-1, 0, 1, 2)]
        for t in np.arange(steps) / steps:
            out.append(tuple(.5 * (2 * p[1] + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t ** 2 + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3)))
    return out


def bring(kind):
    fit = FIT[kind]
    whole, k = figure(kind)
    pieces = {s: blobs(kind, s) for s in {fit[n][0] for n in ORDER if n in fit}}
    room = (whole.width + 400, whole.height + 400)   # the frame of FIT with 200 px of air all round
    laid = {}
    for name in ORDER:
        if not any(name in fit.get(k, {}) for k in ("patch", "trace")) and name not in fit:
            continue
        im, scale = Image.new("RGBA", room, (0, 0, 0, 0)), 1
        if name in fit.get("fill", {}):
            line, colour = fit["fill"][name]
            im.paste(colour + (255,), (0, 0), outline(line, room))
        if name in fit:
            if len(fit[name]) == 1:
                seed, n, scale, angle = fit[name][0], 0, k, 0
                b = pieces[seed][0][0]
                x, y = (b[0] + b[2]) / 2 * k, (b[1] + b[3]) / 2 * k
            else:
                seed, n, scale, angle, x, y = fit[name]
            im.alpha_composite(placed(pieces[seed][n][1], scale, angle, (x + 200, y + 200), room))
        for line, fade in fit.get("patch", {}).get(name, ()):
            m = np.asarray(outline(line, room)).astype(np.float32)
            if fade:
                m = m * np.clip((fade[1] + 200 - np.arange(room[0])) / (fade[1] - fade[0]), 0, 1)
            part = Image.new("RGBA", room, (0, 0, 0, 0))
            part.paste(whole, (200, 200))
            part.putalpha(ImageChops.multiply(part.getchannel("A"), Image.fromarray(m.astype(np.uint8))))
            im.alpha_composite(part)
        if name in fit.get("trace", {}):
            # A part of the whole drawing itself, its outline traced in px of that drawing and rounded.
            m = outline([(x * k, y * k) for x, y in rounded(fit["trace"][name])], room)
            part = Image.new("RGBA", room, (0, 0, 0, 0))
            part.paste(whole, (200, 200))
            part.putalpha(ImageChops.multiply(part.getchannel("A"), m.filter(ImageFilter.GaussianBlur(.9))))
            a = np.asarray(part).astype(np.float32).copy()
            for x0, y0, x1, y1 in fit.get("tan", {}).get(name, ()):
                # The card's brown shadow under a leaf: a dark green one instead.
                spot = np.s_[round(y0 * k) + 200:round(y1 * k) + 200, round(x0 * k) + 200:round(x1 * k) + 200]
                rgb = a[spot][..., :3]
                brown = np.clip((rgb[..., 0] - rgb[..., 1] + 16) / 16, 0, 1)[..., None]
                a[spot][..., :3] = rgb * (1 - brown) + brown * rgb.mean(-1, keepdims=True) * np.float32((.42, .92, .4))
            if name in fit.get("renew", {}):
                # The traced edge takes its colour from a little further in: no line of what lay beside it.
                x0, y0, x1, y1 = [round(v * k) + 200 for v in fit["renew"][name]]
                old = near(a[..., 3] < 128, 8) <= 4
                old[:y0], old[y1:], old[:, :x0], old[:, x1:] = False, False, False, False
                a[..., :3] = np.asarray(bled(Image.fromarray(np.dstack([a[..., :3], np.where(old, 0, a[..., 3])]).astype(np.uint8), "RGBA"), 9))[..., :3]
            im.alpha_composite(Image.fromarray(a.astype(np.uint8), "RGBA"))
        for line in fit.get("even", {}).get(name, ()):
            im = even(im, outline(line, room) if line else None)
        shades = fit.get("shade", {}).get(name, (FAR if name == "farLeg" else 1, None))
        for dark, only in shades if isinstance(shades, list) else [shades]:
            if dark == 1:
                continue
            a = np.asarray(im).astype(np.float32)
            if only == "red":   # by how red it is, or the shadows on cream turn green
                much = np.clip(((a[..., 0] - a[..., 1]) / np.maximum(a[..., 0], 1) - .5) / .15, 0, 1)
            else:
                much = np.clip((70 - np.abs(a[..., :3] - np.float32(only)).max(-1)) / 30, 0, 1) if only else np.ones(a.shape[:2], np.float32)
            a[..., :3] *= 1 - (1 - np.float32(dark)) * much[..., None]
            im = Image.fromarray(a.astype(np.uint8), "RGBA")
        if name in fit.get("edge", {}):
            # The card's own thickness: darker towards the edge, so that he stays apart from a face of the same colour.
            wide, much = fit["edge"][name]
            a = np.asarray(im).astype(np.float32)
            a[..., :3] *= 1 - much * np.clip(1 - (near(a[..., 3] < 128, wide + 4) - 1) / wide, 0, 1)[..., None] ** 1.5
            im = Image.fromarray(a.astype(np.uint8), "RGBA")
        box = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
        laid[name] = (im.crop(box), (box[0] - 200, box[1] - 200))
        if scale > 1.3:
            print(f"  ! {name} is drawn {scale:.2f} times bigger than in the kit: soft")
    # Shelves, the tallest first.
    spots, x, y, shelf, wide = {}, GAP, GAP, 0, 0
    for name in sorted(laid, key=lambda n: -laid[n][0].height):
        im = laid[name][0]
        if x + im.width + GAP > 2048:
            x, y, shelf = GAP, y + shelf + GAP, 0
        spots[name] = (x, y)
        x, shelf = x + im.width + GAP, max(shelf, im.height)
        wide = max(wide, x)
    w, h = -(-wide // 4) * 4, -(-(y + shelf + GAP) // 4) * 4
    if w > 2048 or h > 2048:
        sys.exit(f"{kind}: the sheet is {w} x {h}")
    sheet = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    entry = {"w": w, "h": h, "tall": TALL.get(kind, 1000)}

    def on(name, p):   # a point of FIT's frame on the sheet, on that piece's picture
        return [round(p[0] - laid[name][1][0] + spots[name][0]), round(p[1] - laid[name][1][1] + spots[name][1])]
    at = fit["points"]
    pin = {"body": "hips", "head": "neck", "arm": "shoulder", "leg": "hip", "farLeg": "farHip", "farArm": "farShoulder", "back": "tail"}
    for name in ("body", "head", "arm", "leg", "farLeg", "farArm", "back"):
        if name not in laid:
            continue
        im = bled(laid[name][0])
        sheet.paste(im, spots[name])
        part = {"rect": [*spots[name], im.width, im.height], "pin": on(name, at[pin[name]])}
        if name == "body":
            part.update({k: on("body", at[k]) for k in ("neck", "shoulder", "farShoulder", "hip", "farHip", "tail")})
        if name == "arm":
            part["tip"] = on("arm", at["tip"])
        if name in ("leg", "farLeg"):
            # The sole: the lowest line of the foot, in the middle of it.
            a = np.asarray(laid[name][0].getchannel("A")) > 128
            low = np.nonzero(a.any(1))[0].max()
            xs = np.nonzero(a[low - 30:low + 1].any(0))[0]
            part["sole"] = [round((xs.min() + xs.max()) / 2) + spots[name][0], int(low) + 1 + spots[name][1]]
        entry[name] = part
    # What can be measured.
    soles = [laid[k][1][1] + entry[k]["sole"][1] - spots[k][1] for k in ("leg", "farLeg")]
    top = laid["head"][1][1]
    a = np.asarray(sheet).astype(np.int32)
    pink = ((np.minimum(a[..., 0], a[..., 2]) - a[..., 1] > 70) & (a[..., 3] > 40)).sum()
    print(f"{kind}: sheet {w} x {h}, soles at {soles[0]} and {soles[1]}, tall {max(soles) - top}, magenta pixels {pink}")
    ART.mkdir(parents=True, exist_ok=True)
    # Flat paper and ink come last, as on every figure (climb_flat.py).
    from climb_flat import finished, pressed
    sheet = bled(finished(pressed(np.asarray(sheet, np.float32) / 255, f"hero_{kind}"), f"hero_{kind}", {**entry, "arm": {"middle": entry["arm"]["tip"], **entry["arm"]}}), 6)
    sheet.save(ART / f"hero_{kind}@2x.webp", lossless=True, quality=80, method=6, exact=True)
    JSON.parent.mkdir(parents=True, exist_ok=True)
    every = json.loads(JSON.read_text(encoding="utf-8")) if JSON.exists() else {}
    every[kind] = entry
    lines = []
    for k in HEROES:
        if k in every:
            e = every[k]
            head = ", ".join(f'"{n}": {e[n]}' for n in ("w", "h", "tall"))
            parts = ",\n    ".join(f'"{n}": {json.dumps(v)}' for n, v in e.items() if isinstance(v, dict))
            lines.append(f'  "{k}": {{ {head},\n    {parts} }}')
    JSON.write_text("{\n" + ",\n".join(lines) + "\n}\n", encoding="utf-8")


# ---- the look at it: only the two files, nothing from above -----------------------------------------------------------

POSES = {"stand": (0, 0, 0, 0), "step": (24, -24, 0, 0), "step 2": (-24, 24, 0, 0), "raise": (0, 0, -70, -6), "strike": (0, 0, 35, 10)}   # leg, farLeg, arm, body


def posed(kind, leg, far, arm, lean, size=(1700, 1700), foot=(780, 1500), border=True):
    e = json.loads(JSON.read_text(encoding="utf-8"))[kind]
    sheet = Image.open(ART / f"hero_{kind}@2x.webp").convert("RGBA")
    if sheet.size != (e["w"], e["h"]):
        sys.exit(f"{kind}: the sheet and the json do not agree")
    body = e["body"]
    a = math.radians(lean)
    drop = max(e[k]["sole"][1] - e[k]["pin"][1] + body[h][1] - body["pin"][1] for k, h in (("leg", "hip"), ("farLeg", "farHip")))
    root = (foot[0], foot[1] - drop)

    def on_body(p):
        dx, dy = p[0] - body["pin"][0], p[1] - body["pin"][1]
        return root[0] + dx * math.cos(a) - dy * math.sin(a), root[1] + dx * math.sin(a) + dy * math.cos(a)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    for name, at, turn in (("back", "tail", lean), ("farArm", "farShoulder", lean), ("farLeg", "farHip", far), ("leg", "hip", leg),
                           ("body", "pin", lean), ("head", "neck", lean), ("arm", "shoulder", lean + arm)):
        if name not in e:
            continue
        x, y, w, h = e[name]["rect"]
        px, py = e[name]["pin"]
        air = 4
        im = sheet.crop((x - air, y - air, x + w + air, y + h + air))
        r = math.radians(turn)
        c, s = math.cos(r), math.sin(r)
        tx, ty = on_body(body[at])
        px, py = px - x + air, py - y + air
        out.alpha_composite(im.transform(size, Image.AFFINE, (c, s, px - c * tx - s * ty, -s, c, py + s * tx - c * ty), Image.BICUBIC))
    if not border:
        return out
    reach = 4 / 180 * e["tall"]
    x0, y0, x1, y1 = out.getbbox()   # only round the figure: the distances are the slow part
    x0, y0, x1, y1 = max(0, x0 - 40), max(0, y0 - 40), min(size[0], x1 + 40), min(size[1], y1 + 40)
    d = near(np.asarray(out.getchannel("A"))[y0:y1, x0:x1] > 128, int(reach + 6))
    rim = np.zeros((size[1], size[0], 4), np.uint8)
    rim[..., :3] = (246, 234, 211)
    rim[y0:y1, x0:x1, 3] = (np.clip(reach - d + .5, 0, 1) * 255).astype(np.uint8)
    rim = Image.fromarray(rim, "RGBA")
    rim.alpha_composite(out)
    return rim


def preview(kind):
    e = json.loads(JSON.read_text(encoding="utf-8"))[kind]
    dark = (62, 66, 88)
    big = [(n, posed(kind, *p)) for n, p in POSES.items()]
    x3 = 540 / e["tall"]
    cell = (640, 860)
    S = Image.new("RGB", (cell[0] * 5, cell[1] + 330), dark)
    d = ImageDraw.Draw(S)
    font = ImageFont.load_default(22)
    for i, (n, im) in enumerate(big):
        im = im.resize((round(im.width * x3), round(im.height * x3)), Image.LANCZOS)
        spot = Image.new("RGBA", cell, dark + (255,))
        spot.alpha_composite(im.crop((round(780 * x3) - 290, round(1500 * x3) - 780, round(780 * x3) + 350, round(1500 * x3) + 80)))
        S.paste(spot.convert("RGB"), (i * cell[0], 0))
        d.text((i * cell[0] + 12, 8), n, fill=(255, 255, 255), font=font)
        im = big[i][1]
        k = 180 / e["tall"]
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        S.paste(im, (360 + i * 300 - round(780 * k), cell[1] + 280 - round(1500 * k)), im)
    m = Image.open(MASKS / "mon_climb_bramble_bandit.png").convert("RGBA")
    m = m.crop(m.getchannel("A").getbbox())
    m = m.resize((round(m.width * 180 / m.height), 180), Image.LANCZOS)
    S.paste(m, (1880, cell[1] + 100), m)
    # His mask and his head, both 60 px high, and the same three times as big.
    x, y, w, h = e["head"]["rect"]
    head = Image.open(ART / f"hero_{kind}@2x.webp").convert("RGBA").crop((x, y, x + w, y + h))
    left = 2220
    for tall in (60, 180):
        for im in (mask(kind), head):
            im = im.resize((round(im.width * tall / im.height), tall), Image.LANCZOS)
            S.paste(im, (left, cell[1] + 280 - tall), im)
            left += im.width + 20
    TRY.mkdir(parents=True, exist_ok=True)
    S.save(TRY / f"preview_{kind}.jpg", quality=92)
    print(TRY / f"preview_{kind}.jpg")


def warm(kind):
    figure(kind)
    for name in ORDER:
        if name in FIT[kind]:
            blobs(kind, FIT[kind][name][0])


def spread(work, kinds):
    """The same step for several heroes at a time."""
    if len(kinds) == 1:
        return work(kinds[0])
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(min(4, len(kinds))) as pool:
        list(pool.map(work, kinds))


def main():
    if len(sys.argv) < 3 or sys.argv[1] not in ("whole", "kit", "head", "blobs", "bring", "preview"):
        sys.exit(__doc__)
    step = sys.argv[1]
    jobs = [(k, int(s or 0)) for k, _, s in (j.partition(":") for j in sys.argv[2:])]
    if step in ("whole", "kit", "head"):
        draw(step, jobs)
        return
    kinds = [k for k, _ in jobs]
    if step == "bring":   # one after the other at the end: they share heroes.json
        spread(warm, kinds)
        for k in kinds:
            bring(k)
    else:
        spread(show if step == "blobs" else preview, [(k, s or SEEDS[0]) for k, s in jobs] if step == "blobs" else kinds)


if __name__ == "__main__":
    main()
