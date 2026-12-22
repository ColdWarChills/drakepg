#!/usr/bin/env python3
"""The climb's painted look (2026-12-22): full-size painted places, the masks and monsters repainted with real light and
volume, a painting for each mask's block, and the props of the masks room.

Local ComfyUI + Qwen-Image 2.1 (scripts/qwen_batch.py's Comfy, port 8188; not while Unity is in Play). Tries go to
art/redo/hifi/ (git-ignored); `bring` cuts the picked ones out and writes art/raw, then runs prepare_art.py and
unity_art.py. The repaint is an edit of the older watercolour picture (scripts/climb_art.py), so the creature, its pose and
its place in the picture stay; to do one again, take that older art/raw picture from git (before 2026-12-22).

  python scripts/climb_hifi.py places thornwood:8101 fen:8101 storm:8101 frost:8101 yard:8101 yard:8102
  python scripts/climb_hifi.py repaint climb_mask_ranger:8201 mon_climb_mossling:8201 ui_climb_door:8201 ...
  python scripts/climb_hifi.py blocks ranger:8301 fire:8301 ...          (after the masks: each is painted from its mask)
  python scripts/climb_hifi.py props pedestal:8201 camp:8201 banner:8201 flame:8201
  python scripts/climb_hifi.py bring <any of the above, as mask/monster keys, block_<mask>, prop_<name>>:<seed>
  python scripts/climb_hifi.py grade                                     (the picked places at the fight's light levels)
"""
import io, os, subprocess, sys, time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
ROOT = HERE.parent
RAW, OUT = ROOT / "art" / "raw", ROOT / "art" / "redo" / "hifi"

STYLE = (" Highly detailed painterly fantasy game background, rich gouache and oil brushwork, crisp detail in the lit part, deep cinematic light and shadow,"
         " strong depth: near things dark and soft, the middle lit and sharp, the distance fading in coloured mist. No characters, no animals, no text, no letters, no frame, no border, no user interface.")
CAM = (" Seen from above at a steep three-quarter angle, like the arena of a premium PC action game: the ground fills almost the whole picture and runs off the left and right edges;"
       " the tall things stand only in the top fifth of the picture and in the far left and right corners. The middle is one big, open, flat, empty piece of ground, calm and even, with a wide soft pool of light on it."
       " The bottom quarter falls into deep shadow with dark blurred shapes in both lower corners.")
PLACES = {
 'thornwood': "A clearing in an ancient thorn forest at night. Trodden earth and old flagstones half sunk in moss and fallen amber leaves, thick thorny roots creeping in from the edges, gnarled giant trees with iron lanterns burning warm orange, cold blue mist between the trunks behind." + CAM + " Warm lantern light against cold blue night." + STYLE,
 'fen': "A round island of firm ground in a drowned swamp at dusk. Wet cracked mud, flat stones and moss, shallow teal water with lily pads and reeds all around at the left and right edges, leaning dead willows with hanging moss, small glowing green mushrooms, violet mist behind." + CAM + " Teal and violet dusk with warm firefly light on the ground." + STYLE,
 'storm': "The broken paved court of a ruined swamp temple in a thunderstorm at night. Cracked grey-green stone slabs with puddles that mirror the sky, moss in the joints, fallen pillars and serpent statues at the edges, black trees bent by wind, distant lightning lighting green storm clouds behind." + CAM + " Sickly green storm light from the sky and two amber braziers at the far edges." + STYLE,
 'frost': "A windswept courtyard high on a frozen mountain pass at night. Pale blue packed snow over old paving, wind-carved drifts, blue ice crystals and frozen banners at the edges, ruined stone arches, northern lights and black peaks behind." + CAM + " Cold moonlight from above and warm orange light of two fire bowls at the far edges." + STYLE,
 'yard': "The yard at the foot of a colossal ancient round stone tower at dusk, home of a mask maker. On the right third of the picture the huge tower base with a big arched wooden double door at the top of a few wide steps, two iron lanterns beside the door, carved stone faces and ivy on the wall, its top out of the picture. The left two thirds is a wide flat flagstone yard, open and empty, seen from above at a three-quarter angle, with crooked half-timbered workshops, warm lit windows, pine trees and blue mountains far behind in the top quarter. Fallen leaves, moss between the stones. Deep blue dusk sky with warm lantern light pooling on the yard. The bottom edge falls into soft shadow." + STYLE,
}

# The picked places: art key, try, brightest light, gain, colour.
GRADE = [("thornwood", "thornwood_8101", .52, 1, 1), ("fen", "fen_8101", .50, 1.12, 1), ("storm", "storm_8101", .50, 1.18, .95),
         ("frost", "frost_8101", .52, .78, 1.05), ("yard", "yard_8102", .62, 1.1, 1), ("gate", "yard_8101", .62, 1.1, 1)]
# Snow under a night sky is blue, not grey.
COLD = {"frost": (.86, .98, 1.16)}

LOOK = ("rich hand-painted volumes in opaque gouache and digital paint, a strong warm key light from the upper left, deep saturated coloured shadows, "
      "a thin cool blue rim light along the right edge, crisp material detail, and one bold, clean, smooth dark outline of even weight round the whole figure")
EDIT = ("Repaint this exact picture as finished character art of a premium PC fantasy action game: "+LOOK+". Remove the watercolour paper look, the blotches, the ink flecks and the ragged cream edge. "
      "Keep everything else exactly the same: the same {what}, the same pose, the same expression, the same proportions, the same silhouette, the same size and the same position in the picture, the same main colours. "
      "Plain flat pure white background, no ground, no shadow, no text.")
WHAT = {'climb_mask_fire':'red fox mask','climb_mask_necro':'horned bone skull mask with violet horns','climb_mask_thorn':'green leaf mask with its crown of thorns','climb_mask_frost':'ice crystal mask','climb_mask_stone':'carved stone face mask','climb_mask_shell':'turtle shell mask','climb_mask_ram':'red ram mask with curled bone horns','climb_mask_fang':'snarling wolf mask','climb_mask_storm':'golden storm mask with a lightning bolt down its middle and dark thunderclouds at both sides','climb_mask_ranger':'blue hawk mask'}

# The run's two doors: the same edit, with a night in the opening for the words to stand on.
DOOR = EDIT.replace("Plain flat pure white background, no ground, no shadow, no text.",
    "The whole inside of the opening is one flat, empty, very dark blue-black night with a faint {glow} glow low at its bottom edge. "
    "Outside the frame: plain flat pure white background, no ground, no shadow, no text.")
DOORS = {"ui_climb_door": ("stone archway with ivy and a lit lantern", "warm amber"), "ui_climb_door_hard": ("red stone archway wrapped in black thorns with two horns on its keystone", "red")}

PROP = " Finished prop art of a premium PC fantasy action game: "+LOOK+". Seen from the front and slightly from above. The whole thing visible with a small empty margin. Nothing else in the picture: no ground, no shadow, no background, no text."
PROPS = {
 'pedestal':((1024,1280),"One old round stone pedestal made to carry a mask: a wide carved foot, a short thick column with worn runes and a little moss, a flat round top. Empty top. Grey-brown stone."),
 'camp':((1536,1024),"A small travellers' campfire place without flames: a ring of round stones with charred crossed logs and glowing red coals inside, a leather backpack and a rolled blanket lying at its left side."),
 'flame':((1024,1536),"One tall campfire flame, only the fire itself: licking orange and yellow tongues with a pale hot heart, a few sparks above it, wide at its foot and pointed at its top. No logs, no stones, no smoke."),
 'shot_ranger':((1536,768),"One magical war arrow: a long pale wood shaft, a big sharp glowing steel head at its right end, three bright blue hawk feathers at its left end. Flying to the right, perfectly horizontal, seen exactly from the side."),
 'shot_thorn':((1536,768),"One huge sharp thorn dart: a polished green and brown rose thorn pointed at its right end, a small curling leaf vine at its left end. Flying to the right, perfectly horizontal, seen exactly from the side."),
 'shot_frost':((1536,768),"One long jagged shard of clear blue ice with bright cut facets, sharp pointed at its right end, small ice splinters along it. Flying to the right, perfectly horizontal, seen exactly from the side."),
 'shot_stone':((1024,1024),"One rough round boulder of grey-brown rock with cracks, chipped facets and one small patch of moss."),
 'shot_shell':((1024,1024),"One round green turtle shell shield disc with carved plates and a bright bronze rim, seen exactly from the front."),
 'banner':((1024,1024),"One hanging cloth war banner, off-white undyed heavy linen with a pale grey woven border and a swallowtail lower edge, soft folds, hanging straight down from a dark iron pole across its top. The cloth is blank: no sign, no picture, no letters. Neutral white-grey only, no other colour in the cloth."),
}

MASKS = {
 'ranger':("a blue hawk mask","a rushing sky of streaking wind and arrow-swift feathers of pale blue light","deep blue"),
 'fire':("a red fox mask","roaring flames and flying embers curling round it","deep crimson red"),
 'thorn':("a green leaf mask with a crown of thorns","coiling thorny vines and glowing green spores","deep forest green"),
 'necro':("a horned bone skull mask with violet horns","drifting violet ghost-fire and pale wisps","deep violet"),
 'storm':("a golden storm mask with a lightning bolt","forked lightning and boiling dark thunderclouds","dark gold and storm black"),
 'frost':("an icy mask","sharp ice crystals and swirling frost","pale icy cyan and white"),
 'stone':("a stone mask","floating broken rocks and dust lit from below","warm grey-brown"),
 'shell':("a shell mask","curling teal water and sea foam","deep teal"),
 'ram':("a ram mask with curled horns","sparks and a shockwave of glowing orange cracks","burnt orange"),
 'fang':("a fanged beast mask","three slashing claw marks of light","dark magenta and black"),
}
BLOCK = ("Paint {who} from this picture as the ability icon painting of a premium PC fantasy action game. The same mask, same design, same colours, seen from the front, large, filling most of the picture, "
 "centred, its whole face visible. Behind and round it: {fx}. The background is dark, moody {col}, darkest at the corners, with strong light coming from the effect behind the mask so its edge stands out clearly. "
 "Rich hand-painted opaque digital painting, high contrast, bold readable shape at small size, crisp detail. The painting fills the whole picture to every edge: no frame, no border, no text, no white.")

def comfy():
    from qwen_batch import Comfy
    return Comfy("http://127.0.0.1:8188")


def place(c, key, seed):
    return c.generate(PLACES[key], [], (2560, 1440), seed, 30)


def repaint(c, key, seed):
    im = Image.open(RAW / f"{key}.png").convert("RGBA")
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.alpha_composite(im)
    b = io.BytesIO()
    white.convert("RGB").save(b, "PNG")
    what = WHAT.get(key, key.replace("climb_mask_", "") + " mask" if "mask" in key else "creature")
    words = DOOR.format(what=DOORS[key][0], glow=DOORS[key][1]) if key in DOORS else EDIT.format(what=what)
    return c.generate(words, [c.upload(f"hi_{key}.png", b.getvalue())], None, seed, 30)


def block(c, key, seed):
    who, fx, col = MASKS[key]
    mask = max(OUT.glob(f"climb_mask_{key}_*.png"), key=os.path.getmtime)
    return c.generate(BLOCK.format(who=who, fx=fx, col=col), [c.upload(f"hiblock_{key}.png", mask.read_bytes())], (896, 1152), seed, 30)


def prop(c, key, seed):
    from qwen_batch import RGBA_CLOSE, RGBA_OPEN
    size, words = PROPS[key]
    return c.generate(f"{RGBA_OPEN} {words}{PROP} {RGBA_CLOSE}", [], size, seed, 30)


MAKE = {"places": (place, "bg_climb_"), "repaint": (repaint, ""), "blocks": (block, "ui_block_"), "props": (prop, "")}


def near(m, steps=1):
    """`m` grown by `steps` pixels."""
    for _ in range(steps):
        g = m.copy()
        g[1:] |= m[:-1]; g[:-1] |= m[1:]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
        m = g
    return m


# Bare ground shut in by a figure's own legs or leaves, found by eye: a point in each.
POCKETS = {"mon_climb_barkshell_beetle": [(861, 503)], "mon_climb_stormcoil": [(809, 987)], "mon_climb_bog_lurker": [(786, 709)]}


def cut_out(rgb, old_alpha=None, pockets=()):
    """The figure off its white ground: white reached from the picture's edge goes (and an enclosed white patch where the
    older picture was empty too), the edge keeps its softness and loses the white mixed into it."""
    from prepare_art import _drop_specks, _grow
    a = np.asarray(rgb).astype(np.float32) / 255
    white = a.min(-1) > .93
    seed = np.zeros_like(white)
    seed[0], seed[-1], seed[:, 0], seed[:, -1] = white[0], white[-1], white[:, 0], white[:, -1]
    if old_alpha is not None:
        gone = ~near(np.asarray(old_alpha) > 8, 9)
        seed |= gone & (a.min(-1) > .97)
    for x, y in pockets:
        seed[y, x] = True
    ground = _grow(seed, white)
    # Small gaps of bare ground between leaves and hairs near the edge.
    ground = _grow(ground | near(ground, 40) & (a.min(-1) > .975), white)
    solid = ~near(ground, 5)
    # The figure's own colour just inside its edge, carried outward over the mixed pixels.
    own, known = a * solid[..., None], solid.copy()
    for _ in range(9):
        total, count = np.zeros_like(own), np.zeros(own.shape[:2], np.float32)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            k = np.roll(known, (dy, dx), (0, 1))
            total += np.roll(own, (dy, dx), (0, 1)) * k[..., None]
            count += k
        fresh = ~known & (count > 0)
        own[fresh] = total[fresh] / count[fresh][:, None]
        known |= fresh
    away = 1 - own
    mix = ((1 - a) * away).sum(-1) / np.maximum((away * away).sum(-1), 1e-3)
    band = near(ground, 5) & known
    alpha = np.where(solid, 1, np.where(band, np.clip(mix * 1.06 - .03, 0, 1), 0))
    # Detail thinner than the band (hairs, twigs) keeps its own dark colour.
    keep = band & ~ground & (mix >= .98)
    out = np.where((solid | keep)[..., None], a, own)
    alpha8 = (alpha * 255 + .5).astype(np.uint8)
    share = alpha8 / 255
    _drop_specks(share, .0006)
    alpha8 = np.where(share > 0, alpha8, 0).astype(np.uint8)
    return Image.fromarray(np.dstack([(np.clip(out, 0, 1) * 255 + .5).astype(np.uint8), alpha8]))


def redder(im):
    """The fox came back orange, too near the ram: its orange turned to the row's red, cream and black kept."""
    h, s, v = [np.asarray(c).astype(np.float32) for c in im.convert("RGB").convert("HSV").split()]
    warm = np.clip((s - 110) / 70, 0, 1) * (h < 34)
    h = h * (1 - .62 * warm)
    out = Image.merge("HSV", [Image.fromarray(c.astype(np.uint8)) for c in (h, s, v)]).convert("RGB")
    out.putalpha(im.getchannel("A"))
    return out


def older_alpha(key):
    """The alpha of the picture the repaint was made from (the last watercolour one in git)."""
    rev = subprocess.run(["git", "rev-list", "-1", "--before=2026-12-22T10:00:00", "HEAD", "--", f"art/raw/{key}.png"], cwd=ROOT, capture_output=True, text=True).stdout.strip()
    data = subprocess.run(["git", "show", f"{rev}:art/raw/{key}.png"], cwd=ROOT, capture_output=True).stdout if rev else b""
    return Image.open(io.BytesIO(data)).convert("RGBA").getchannel("A") if data else None


def bring(key, seed):
    """One pick into art/raw; returns its art key."""
    if key.startswith("block_"):
        art = "ui_" + key
        im = Image.open(OUT / f"{art}_{seed}.png").convert("RGB").resize((448, 576), Image.LANCZOS).convert("RGBA")
        (redder(im) if key == "block_fire" else im).convert("RGB").save(RAW / f"{art}.png")
    elif key.startswith("prop_"):
        art = "ui_climb_" + key[5:]
        Image.open(OUT / f"{key[5:]}_{seed}.png").convert("RGBA").save(RAW / f"{art}.png")
    else:
        art = key
        im = Image.open(OUT / f"{key}_{seed}.png").convert("RGB")
        old = older_alpha(key)
        if old is not None and old.size != im.size:
            old = old.resize(im.size)
        if key in DOORS:
            old = None
        cut = cut_out(im, old, POCKETS.get(key, ()))
        (redder(cut) if key == "climb_mask_fire" else cut).save(RAW / f"{key}.png")
    print(art)
    return art


def grade():
    """Light levels that let figures stand on the places: what is brighter than `top` is pressed under it, so no white
    figure is lost on the lit ground."""
    lum = lambda a: (a * [.2126, .7152, .0722]).sum(-1, keepdims=True)
    for key, src, top, gain, sat in GRADE:
        a = np.asarray(Image.open(OUT / f"bg_climb_{src}.png").convert("RGB")).astype(np.float32) / 255 * gain
        light, knee = lum(a), top * .62
        over = np.maximum(light - knee, 0)
        a = a * ((np.minimum(light, knee) + (top - knee) * (1 - np.exp(-over / (top - knee)))) / np.maximum(light, 1e-4))
        light = lum(a)
        a = light + (a - light) * sat
        if key in COLD:
            a = a * COLD[key]
            a = a * light / np.maximum(lum(a), 1e-4)
        Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(RAW / f"bg_climb_{key}.png")


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    what, jobs = sys.argv[1], [(k, int(s or 8201)) for k, _, s in (j.partition(":") for j in sys.argv[2:])]
    OUT.mkdir(parents=True, exist_ok=True)
    if what == "grade":
        return grade()
    if what == "bring":
        # A few pictures side by side: each is half a minute of one core.
        from concurrent.futures import ProcessPoolExecutor
        with ProcessPoolExecutor(6) as pool:
            keys = list(pool.map(bring, *zip(*jobs)))
        parts = [subprocess.Popen([sys.executable, str(HERE / "prepare_art.py"), *keys[i::6]], stdout=subprocess.DEVNULL) for i in range(min(6, len(keys)))]
        if any(p.wait() for p in parts):
            sys.exit("prepare_art.py failed")
        subprocess.run([sys.executable, str(HERE / "unity_art.py")], check=True)
        return
    make, name = MAKE[what]
    c = comfy()
    for key, seed in jobs:
        t = time.time()
        (OUT / f"{name}{key}_{seed}.png").write_bytes(make(c, key, seed))
        print(key, seed, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
