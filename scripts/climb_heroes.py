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

# The words for his loose pieces: head, torso, weapon arm, a leg, and what hangs behind if it is a piece of its own.
PIECES = {
    "stone": ("the big grey stone mask-head with its green moss", "the torso alone, of grey stone slabs with the brown belt and the stone skirt under it",
              "one grey stone arm whose fist holds the whole big stone hammer by its brown handle", "short thick leg of grey stone with its heavy square stone boot", None),
    "ranger": ("the big blue hawk mask-head", "the torso alone, with the sky-blue tunic and its feather hem, the brown belt, the dark blue feather cape and the brown quiver with arrows",
               "one sky-blue arm with a dark blue mitten hand that holds the whole wooden bow with its string", "short thick leg with dark blue trousers and its brown boot", None),
    "fire": ("the big orange fox mask-head with both ears", "the torso alone, with the crimson coat, the dark belt and the hem of orange flame shapes, without the tail",
             "one crimson arm whose mitten hand holds the whole dark wooden staff with its flame", "short thick dark red leg with its dark red boot", "the big bushy orange fox tail with its cream tip"),
}

# The whole drawing picked: its seed. (Which kit a piece comes from stands in FIT.)
PICK = {"stone": 22, "ranger": 21, "fire": 21}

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
# `shade`: a piece made darker, so that what lies on it stands out: (how much, None or the colour it is kept to).
# `fill`: a flat shape under a piece, (outline, colour): what the body hides of it.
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
}

P_WHOLE = ("One small hero for a paper theatre, a {who}, made as a layered cut-paper craft figure: it is built from few, big, simple " + CARD + ". " + PLAIN +
           "The hero's whole head is the mask of <image1>, the same mask with the same colours, turned three-quarters to the right. Chibi proportions: the big mask-head is half of the figure's whole height, below it is a short stocky little body, like a toy. "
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
            prompt, size, folder = P_WHOLE.format(who=who, clothes=clothes, behind=behind, weapon=weapon), (1024, 1280), WHOLE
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

def cut(path, strip):
    """`cut_out`, kept beside the drawing: it takes ten seconds and every step needs it."""
    kept = TRY / "cut" / f"{path.parent.name}_{path.stem}.png"
    if not kept.exists() or kept.stat().st_mtime < path.stat().st_mtime:
        kept.parent.mkdir(parents=True, exist_ok=True)
        drawn = Image.open(path).convert("RGB")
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


def bring(kind):
    fit = FIT[kind]
    whole, k = figure(kind)
    pieces = {s: blobs(kind, s) for s in {fit[n][0] for n in ORDER if n in fit}}
    room = (whole.width + 400, whole.height + 400)   # the frame of FIT with 200 px of air all round
    laid = {}
    for name in ORDER:
        if name not in fit and name not in fit.get("patch", {}):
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
        dark, only = fit.get("shade", {}).get(name, (FAR if name == "farLeg" else 1, None))
        if dark != 1:
            a = np.asarray(im).astype(np.float32)
            off = np.abs(a[..., :3] - np.float32(only)).max(-1) if only else np.zeros(a.shape[:2], np.float32)
            a[..., :3] *= 1 - (1 - dark) * np.clip((70 - off) / 30, 0, 1)[..., None]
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
    sheet.save(ART / f"hero_{kind}@2x.webp", quality=92, method=6, exact=True)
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
