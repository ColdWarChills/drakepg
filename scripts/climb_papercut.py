#!/usr/bin/env python3
"""The climb's paper light box (2026-12-22): its monsters, masks and thrown things remade as layered cut card, and the
standing cut-outs (trees, reeds, pillars, ice) at the rim of each place. The floors themselves are drawn by
unity/Assets/Resources/Fx/PaperPlace.shader; the blocks' pictures are made by scripts/climb_paperblocks.py.

Local ComfyUI + Qwen-Image 2.1 (scripts/qwen_batch.py's Comfy, port 8188; not while Unity is in Play). Tries go to
art/redo/paper/ (git-ignored). A remake is an edit of the painted picture in art/raw (scripts/climb_hifi.py), so the
creature, its pose and its place in the picture stay, and the cut lines of its joints (PaperMonster.ClimbRigs.cs) still
fit; to do one again, take that painted picture from git (before 2026-12-22 15:00): `cut` does that by itself.
Everything is made on flat magenta and cut out from it. A monster comes home without its white border: the game draws the
border round the jointed figure (MonsterPaper.shader), so it stays whole while the joints move.

  python scripts/climb_papercut.py cut                      every picture still missing, first the ones of climb 1
  python scripts/climb_papercut.py cut mon_climb_mossling:22 stand_wood_fern ...      these, with a seed of your own
  python scripts/climb_papercut.py bring [key[:seed] ...]   cut out, into art/raw, then prepare_art.py and unity_art.py

The snake statue in the game is seed 23 (stand_storm_snake:23): seed 21 gave it arms. The small ones and the gates are seed
22, the ember seed 21.
"""
import io
import subprocess
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
ROOT = HERE.parent
RAW, OUT = ROOT / "art" / "raw", ROOT / "art" / "redo" / "paper"
SEED = 21

CARD = ("separate pieces of smooth coloured card, stacked and glued on top of each other, every piece one clean flat colour with a crisp scissor-cut edge, "
        "a thin pale cut rim and a small soft shadow where it lies over the next piece")
PLAIN = "No outlines, no brush strokes, no fur texture, no grain, no gradients: only cut card. "
GROUND = ("The background is one perfectly flat, even, pure magenta colour (#FF00FF) in every empty place, also in the gaps{gaps}: "
          "no ground, no shadow on the background, no text.")
REMAKE = ("Remake this exact {what} as a layered cut-paper craft figure: it is built from " + CARD + "; a few sharp folds give the big shapes two tones. " + PLAIN +
          "Round the whole figure runs one even, clean, cream-white card border. "
          "Keep the same {what}, the same pose, the same face and expression, the same proportions, the same silhouette, the same size and the same place in the picture, "
          "the same main colours but clearer and richer. {more}" + GROUND.format(gaps=" between the limbs"))
STAND = ("One {what}, made as a layered cut-paper craft piece for a paper theatre: it is built from " + CARD + ". " + PLAIN +
         "Seen straight from the front, standing upright, the whole thing visible with a small empty margin. " + GROUND.format(gaps=""))

# What each painted picture shows.
FIGURES = {
    "climb_mask_fire": "red fox mask", "climb_mask_ranger": "blue hawk mask", "climb_mask_necro": "bone skull mask with violet horns",
    "mon_climb_mossling": "round moss creature", "mon_climb_bramble_bandit": "raccoon bandit", "mon_climb_thornback_boar": "boar with a red spiked crest",
    "mon_climb_ash_imp": "black ash imp with ember eyes and a burning tail", "mon_climb_barkshell_beetle": "purple horned beetle with a bark shell",
    "mon_climb_mire_toad": "teal toad with its tongue out", "mon_climb_spark_wisp": "round mint and violet spark wisp",
    "mon_climb_thornheart": "green thorn giant with a red heart",
    "climb_mask_thorn": "green leaf mask with its crown of thorns", "climb_mask_storm": "golden storm mask with a lightning bolt and dark thunderclouds",
    "climb_mask_frost": "ice crystal mask", "climb_mask_stone": "carved stone face mask", "climb_mask_shell": "turtle shell mask",
    "climb_mask_ram": "red ram mask with curled bone horns", "climb_mask_fang": "snarling wolf mask",
    "mon_climb_mire_toad_2": "purple toad with its tongue out", "mon_climb_spark_wisp_2": "round dark violet storm wisp with yellow bolts",
    "mon_climb_bog_lurker": "long-jawed purple swamp crocodile", "mon_climb_sunken_revenant": "round green drowned knight in mossy armour with a rusty blade",
    "mon_climb_bogmother": "huge grumpy swamp toad with grass on its head", "mon_climb_stormscale_drakeling": "blue heron with a yellow crest",
    "mon_climb_volt_eel": "dark blue electric catfish eel with yellow bolts", "mon_climb_stormcoil": "dark blue storm serpent dragon with yellow bolts",
    "mon_climb_drift_wolf": "black and white wolf with a red mane", "mon_climb_crag_ram": "brown mountain ram with curled horns",
    "mon_climb_ember_salamander": "red spotted salamander with flames on its back", "mon_climb_old_snowmaw": "dark roaring bear",
    "mon_climb_glacier_golem": "blue ice block golem", "mon_climb_vent_wyrmling": "tortoise with a cracked lava shell and two smoking vents",
    "mon_climb_gust_sprite": "smiling peach and violet wind sprite", "mon_climb_rime_acolyte": "blue owl with a snowflake staff",
    "mon_climb_frostbinder": "pale queen in a violet cloak with an ice crown and a crystal staff",
}
THROWN = {
    "ui_climb_shot_ranger": "long blue feathered arrow flying to the right", "ui_climb_shot_thorn": "big green thorn dart with a leaf at its end",
    "ui_climb_shot_frost": "long shard of blue ice", "ui_climb_shot_stone": "grey boulder", "ui_climb_shot_shell": "round green turtle shell disc",
}
ROOM = {
    "ui_climb_door": "stone archway with ivy and a lit lantern", "ui_climb_door_hard": "red stone archway wrapped in black thorns with two horns on its keystone",
    "ui_climb_pedestal": "round stone pedestal", "ui_climb_banner": "blank hanging cloth banner on a dark pole",
}
OPENING = "The whole inside of the opening is one flat, empty sheet of very dark plum-black card. "

BARK = "in chestnut brown, rust, burgundy and dark plum card"
STANDS = {
    "stand_wood_tree1": ((1088, 1536), "huge ancient gnarled thorn tree with a very thick twisted trunk, wide spreading roots at its foot and a few bare crooked branches with long thorns, " + BARK),
    "stand_wood_tree2": ((896, 1536), "pair of slim crooked old thorn trees growing out of one root, with bare thorny branches, " + BARK),
    "stand_wood_fern": ((1536, 1088), "big wild fern bush with many long feathered fronds fanning out, in dark moss green, olive and deep teal card"),
    "stand_wood_bramble": ((1536, 832), "low wide tangle of thorny bramble vines with pointed leaves and a few round red berries, in burgundy, plum and dark olive card"),
    "stand_wood_caps": ((1024, 1024), "small group of tall toadstools with round spotted caps, in rust red, cream and burgundy card"),
    "stand_fen_willow": ((1280, 1536), "old leaning swamp willow with a thick bent trunk and long hanging strips of leaves like a curtain, in deep teal, blue green and dark petrol card"),
    "stand_fen_reeds": ((1024, 1536), "tall clump of reeds and cattails, in teal, sea green and warm brown card"),
    "stand_fen_lily": ((1536, 896), "large open white and pink water lily lying on its round notched leaves, in white, soft pink, sea green and teal card"),
    "stand_fen_caps": ((1024, 1280), "group of tall slim bell mushrooms, in pale mint, sea green and teal card"),
    "stand_storm_pillar": ((832, 1536), "broken ancient temple pillar with carved bands, cracks and moss, in grey green, slate and dark indigo card"),
    "stand_storm_snake": ((1024, 1536), "ancient temple statue of a rearing cobra snake with a wide open hood, its smooth legless and armless body coiled in two thick rings on a square stone block, in grey green, slate and dark indigo card"),
    "stand_storm_tree": ((1408, 1408), "bare dead tree bent far to the right by the wind, in dark indigo, slate and deep green card"),
    "stand_frost_pine": ((1024, 1536), "tall pine tree with its branches heavy with snow, in navy, cobalt, ice blue and white card"),
    "stand_frost_ice": ((1280, 1280), "cluster of tall pointed ice crystals, in white, ice blue, azure and cobalt card"),
    "stand_frost_arch": ((1536, 1408), "ruined stone archway with snow on its top and icicles hanging from it, in slate blue, navy, ice blue and white card"),
}
# The gate at the far end of the roads, where the monsters come out.
GATES = {
    "stand_wood_gate": ((1280, 1152), "wide forest gate: two thick twisted thorn trees whose crowns grow together into one round arch over a big low opening, with a few long thorns, leaves and red berries on the arch, " + BARK),
    "stand_fen_gate": ((1280, 1152), "wide swamp gate: two huge bent willow trunks that lean together into one round arch over a big low opening, with hanging strips of leaves and two pale mushrooms, in deep teal, blue green and dark petrol card"),
    "stand_storm_gate": ((1280, 1152), "wide ancient temple gate: two short thick carved pillars and one heavy cracked stone beam on top with a lightning sign in its middle, a big low opening between them, in grey green, slate and dark indigo card"),
    "stand_frost_gate": ((1280, 1152), "wide ice gate: two thick blocks of blue ice and one heavy snow-covered arch on top with icicles hanging from it, a big low opening between them, in slate blue, navy, ice blue and white card"),
}
# The small ones that come in packs (2026-12-22): simple shapes that read at 50 px. They hop, so they need no joints, and
# their pale border is baked in.
MINIS = {
    "mini_climb_sprout": "tiny round leaf-green sprout creature with one pointed leaf standing up on its head, two big angry white eyes with dark pupils, a small open mouth with two teeth and two short stubby dark feet",
    "mini_climb_toadstool": "tiny toadstool creature with a big round crimson cap with a few cream dots, a short pale body, two big angry white eyes with dark pupils and two short stubby feet",
    "mini_climb_tadpole": "tiny round violet tadpole creature with a short pointed tail, two big angry yellow eyes with dark pupils, a wide mouth with two teeth and two short stubby front feet",
    "mini_climb_puff": "tiny round dark violet storm-cloud creature with two big angry yellow eyes with dark pupils, a small jagged yellow lightning bolt on its head and two short stubby feet",
    "mini_climb_ember": "tiny round crimson red coal creature with a small orange flame on its head, two big angry white eyes with dark pupils, a small open mouth with two teeth and two short stubby dark feet",
    "mini_climb_snowball": "tiny round white snowball creature with a small pointed violet hood, two big angry eyes with dark pupils, a wide mouth with two teeth and two short stubby violet feet",
}
MINI = ("One {what}, made as a layered cut-paper craft figure: it is built from few, big, simple " + CARD + ". " + PLAIN +
        "It is a cute but grumpy little monster, very simple and bold like a sticker, so that it reads when it is tiny. The whole figure is seen from the side in three-quarter view, "
        "facing and hopping to the LEFT, its body filling most of the picture with a small empty margin. " + GROUND.format(gaps=""))
CLIMB1 = ["climb_mask_fire", "climb_mask_ranger", "climb_mask_necro", "mon_climb_mossling", "mon_climb_bramble_bandit", "mon_climb_thornback_boar",
          "mon_climb_ash_imp", "mon_climb_barkshell_beetle", "mon_climb_mire_toad", "mon_climb_spark_wisp", "mon_climb_thornheart",
          "ui_climb_shot_ranger", "stand_wood_tree1", "stand_wood_tree2", "stand_wood_fern", "stand_wood_bramble", "stand_wood_caps"]
EVERY = CLIMB1 + [k for k in [*FIGURES, *THROWN, *STANDS, *ROOM, *GATES, *MINIS] if k not in CLIMB1]


def painted(key):
    """The painted picture the remake starts from: today's art/raw, or the one in git once the remake has replaced it."""
    rev = subprocess.run(["git", "rev-list", "-1", "--before=2026-12-22T15:00:00", "HEAD", "--", f"art/raw/{key}.png"],
                         cwd=ROOT, capture_output=True, text=True).stdout.strip()
    data = subprocess.run(["git", "show", f"{rev}:art/raw/{key}.png"], cwd=ROOT, capture_output=True).stdout if rev else b""
    return Image.open(io.BytesIO(data)).convert("RGBA") if data else Image.open(RAW / f"{key}.png").convert("RGBA")


def make(c, key, seed):
    if key in STANDS or key in GATES:
        size, what = STANDS.get(key) or GATES[key]
        return c.generate(STAND.format(what=what) + (" " + OPENING if key in GATES else ""), [], size, seed, 30)
    if key in MINIS:
        return c.generate(MINI.format(what=MINIS[key]), [], (1024, 1024), seed, 30)
    im = painted(key)
    ground = Image.new("RGBA", im.size, (255, 0, 255, 255))
    ground.alpha_composite(im)
    b = io.BytesIO()
    ground.convert("RGB").save(b, "PNG")
    what = FIGURES.get(key) or THROWN.get(key) or ROOM[key]
    return c.generate(REMAKE.format(what=what, more=OPENING if "door" in key else ""), [c.upload(f"cut_{key}.png", b.getvalue())], None, seed, 30)


# --- Cutting out ---

def near(mask, reach):
    """For every pixel the distance to the nearest one set in `mask` (jump flooding, plenty exact for a few dozen px), up to
    about `reach`."""
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.int32)
    far = -10_000
    sy, sx = np.where(mask, yy, far), np.where(mask, xx, far)
    best = np.where(mask, 0, np.inf).astype(np.float32)
    step = 1
    while step < reach:
        step *= 2
    while step >= 1:
        for dy in (-step, 0, step):
            for dx in (-step, 0, step):
                if not dy and not dx:
                    continue
                ny, nx = np.full_like(sy, far), np.full_like(sx, far)
                a, b = slice(max(0, dy), h + min(0, dy)), slice(max(0, -dy), h + min(0, -dy))
                e, f = slice(max(0, dx), w + min(0, dx)), slice(max(0, -dx), w + min(0, -dx))
                ny[a, e], nx[a, e] = sy[b, f], sx[b, f]
                d = np.sqrt((yy - ny).astype(np.float32) ** 2 + (xx - nx).astype(np.float32) ** 2)
                better = d < best
                best[better], sy[better], sx[better] = d[better], ny[better], nx[better]
        step //= 2
    return best


def cut_out(im, strip):
    """The picture off its magenta. `strip`: also take the white border off (the game draws its own)."""
    from prepare_art import _drop_specks
    a = np.asarray(im.convert("RGB")).astype(np.float32)
    pink = np.minimum(a[..., 0], a[..., 2]) - a[..., 1]
    full = max(150, float(np.median(np.concatenate([pink[:6].ravel(), pink[-6:].ravel()]))))
    ground = pink > full * .55
    # The figure's own shadow on the magenta: as pure a magenta, only darker, and always next to the bright one.
    pure = pink / np.maximum(a.max(-1), 1)
    dusk = (pure > .62) & (pink > 14)
    for _ in range(4):
        ground |= dusk & (near(ground, 16) < 14)
    # What is left of it at the very edge, too dark to tell by its colour.
    pink = np.where(near(ground, 8) < 5, np.maximum(pink, np.clip(pure - .3, 0, 1) * full), pink)
    # Magenta mixed into the edge comes out of it again: how much there is says how much of the edge is card.
    d = near(ground, 40)
    edge = d < 4
    share = np.where(edge, np.clip(1 - pink / full, 0, 1), 1) * ~ground
    inner = d >= 4
    # Card colour a little further in, carried out over the mixed pixels.
    own, known = a * inner[..., None], inner.copy()
    for _ in range(6):
        total, count = np.zeros_like(own), np.zeros(own.shape[:2], np.float32)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            k = np.roll(known, (dy, dx), (0, 1))
            total += np.roll(own, (dy, dx), (0, 1)) * k[..., None]
            count += k
        fresh = ~known & (count > 0)
        own[fresh] = total[fresh] / count[fresh][:, None]
        known |= fresh
    rgb = np.where(edge[..., None], own, a)
    if strip:
        pale = (rgb.min(-1) > 196) & (rgb.max(-1) - rgb.min(-1) < 46)
        # How deep the pale border goes: the distance at which it first stops, over the whole outline.
        depth = [(pale & (d >= k) & (d < k + 1)).sum() / max(1, ((d >= k) & (d < k + 1)).sum()) for k in range(1, 40)]
        wide = next((k for k, s in enumerate(depth, 1) if k > 4 and s < .5), 0)
        print(f"  border {wide} px")
        share = np.clip(d - max(0, wide - 1.5) + .5, 0, 1) * (d > 0)
    # One soft edge all round: the steps of the pixel grid ironed out.
    soft = np.pad(share.astype(np.float32), 2, mode="edge")
    soft = sum(soft[y:y + share.shape[0], x:x + share.shape[1]] * wy * wx
               for y, wy in enumerate((1, 4, 6, 4, 1)) for x, wx in enumerate((1, 4, 6, 4, 1))) / 256
    share = np.clip((soft - .22) / .56, 0, 1).astype(np.float32)
    _drop_specks(share, .0006)
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), share * 255 + .5]).astype(np.uint8), "RGBA")


def bordered(im, share=.075, colour=(246, 234, 211)):
    """A small one with its pale border baked in, `share` of its height wide (the same on every small one)."""
    box = im.getchannel("A").point(lambda v: 255 if v > 24 else 0).getbbox()
    im = im.crop(box)
    r = im.height * share
    pad = int(r + 6)
    big = Image.new("RGBA", (im.width + 2 * pad, im.height + 2 * pad), (0, 0, 0, 0))
    big.alpha_composite(im, (pad, pad))
    alpha = np.asarray(big.getchannel("A")).astype(np.float32) / 255
    d = near(alpha > .5, r + 8)
    rim = np.zeros((*alpha.shape, 4), np.uint8)
    rim[..., :3] = colour
    rim[..., 3] = (np.clip(r - d + .5, 0, 1) * 255 + .5).astype(np.uint8)
    out = Image.fromarray(rim, "RGBA")
    out.alpha_composite(big)
    return out


def bring(key, seed):
    im = Image.open(OUT / f"{key}_{seed}.png")
    print(key, flush=True)
    mini = key in MINIS
    # The snowball is as pale as its border: it keeps the thin one it was drawn with.
    out = cut_out(im, mini and key != "mini_climb_snowball" or key.startswith("mon_"))
    (bordered(out) if mini else out).save(RAW / f"{key}.png")
    return key


def main():
    if len(sys.argv) < 2 or sys.argv[1] not in ("cut", "bring"):
        sys.exit(__doc__)
    jobs = [(k, int(s or SEED)) for k, _, s in (j.partition(":") for j in sys.argv[2:])]
    OUT.mkdir(parents=True, exist_ok=True)
    if sys.argv[1] == "cut":
        from qwen_batch import Comfy
        c = Comfy("http://127.0.0.1:8188")
        for key, seed in jobs or [(k, SEED) for k in EVERY if not (OUT / f"{k}_{SEED}.png").exists()]:
            t = time.time()
            (OUT / f"{key}_{seed}.png").write_bytes(make(c, key, seed))
            print(key, seed, round(time.time() - t), "s", flush=True)
        return
    jobs = jobs or [(k, SEED) for k in EVERY if (OUT / f"{k}_{SEED}.png").exists()]
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(6) as pool:
        keys = list(pool.map(bring, *zip(*jobs)))
    parts = [subprocess.Popen([sys.executable, str(HERE / "prepare_art.py"), *keys[i::6]], stdout=subprocess.DEVNULL) for i in range(min(6, len(keys)))]
    if any(p.wait() for p in parts):
        sys.exit("prepare_art.py failed")
    subprocess.run([sys.executable, str(HERE / "unity_art.py")], check=True)


if __name__ == "__main__":
    main()
