#!/usr/bin/env python3
"""The mask climb's own monsters and masks, drawn in the climb's paper look: brush ink line and loose watercolour on
cream paper, two or three colours each (the fight and the masks room are a world painted in washes on blank paper).

Local ComfyUI + Qwen-Image 2.1 (scripts/qwen_batch.py's Comfy). Tries go to art/redo/<key>/<key>_s<seed>.png;
a pick is cleaned (alpha noise cut, holes inside the figure filled with paper cream, washes laid on cream so the
climb's own wash never shows through a creature), written to art/raw/<key>.png and run through prepare_art.py and
unity_art.py.

Keys: mon_climb_<monster id> (the `mon_` prefix gives the feet pivot in Unity and the paper rig, PaperMonster.ClimbRigs)
and climb_mask_<mask> (centre pivot). The climbs up to MaskClimbStage's PaintedTiers swap them in (LookOf).

  python scripts/climb_art.py gen mon_climb_mossling mon_climb_bramble_bandit [--seeds 2] [--ref climb]
  python scripts/climb_art.py sheet out.jpg mon_climb_mossling ...       # every try on the gold wash, side by side
  python scripts/climb_art.py refsheet mon_climb_mossling:4242 ...        # 4 picks -> art/redo/_style/climb.png
  python scripts/climb_art.py pick mon_climb_mossling:4242 ...            # clean, art/raw, prepare, unity
  python scripts/climb_art.py door ui_climb_door ui_climb_door_hard      # the run screen's doors, over a flat layout

What worked (2026-12-20): no reference for the first creatures and for the masks; the rest with one sheet of four
finished new creatures as the style reference ("--ref climb"), told not to copy them.

The picks in the game, to make them again:
  gen mon_climb_mossling mon_climb_bramble_bandit mon_climb_thornback_boar mon_climb_ash_imp   (no reference)
  refsheet mon_climb_mossling:4243 mon_climb_bramble_bandit:4243 mon_climb_thornback_boar:4242 mon_climb_ash_imp:4243
  gen mon_climb_mire_toad mon_climb_barkshell_beetle --ref climb
  gen mon_climb_spark_wisp --first 4250                                   (no reference: with it, it came out a person)
  gen mon_climb_thornheart --ref climb --first 4250
  gen climb_mask_ranger climb_mask_fire climb_mask_necro climb_mask_thorn climb_mask_storm climb_mask_frost
  pick mon_climb_mossling:4243 mon_climb_bramble_bandit:4243 mon_climb_thornback_boar:4242 mon_climb_ash_imp:4243
       mon_climb_mire_toad:4242 mon_climb_barkshell_beetle:4242 mon_climb_spark_wisp:4251 mon_climb_thornheart:4250
       climb_mask_ranger:4242 climb_mask_fire:4243 climb_mask_necro:4242 climb_mask_thorn:4243 climb_mask_storm:4242
       climb_mask_frost:4243
  gen climb_mask_stone climb_mask_shell climb_mask_ram climb_mask_fang     (no reference, 2026-12-20)
  pick climb_mask_stone:4242 climb_mask_shell:4242 climb_mask_ram:4242 climb_mask_fang:4242
  gen climb_mask_storm --first 4260 --seeds 4   (new wording: a mask framed by thundercloud wings; the cloud-brow
       wording of 4250-4253 came back an angry man with an afro)
  pick climb_mask_storm:4261
  hero char_hero_ink_novice_robe_staff_ready char_hero_ink_novice_robe --first 4250    (edits of art/raw; 4242-4243
       of the first wording kept the old shading)
  hero wpn_ink_heartwood_staff
  heropick char_hero_ink_novice_robe:4250 char_hero_ink_novice_robe_staff_ready:4250 wpn_ink_heartwood_staff:4243
  Climb 2 (sheet with --wash 2):
  gen mon_climb_bog_lurker mon_climb_sunken_revenant mon_climb_bogmother mon_climb_stormscale_drakeling --ref climb
  gen mon_climb_volt_eel mon_climb_stormcoil                              (LEGLESS frame, no reference)
  pick mon_climb_bog_lurker:4243 mon_climb_sunken_revenant:4242 mon_climb_bogmother:4243
       mon_climb_stormscale_drakeling:4243 mon_climb_volt_eel:4242 mon_climb_stormcoil:4242
  Climb 3 (sheet with --wash 3):
  gen mon_climb_drift_wolf mon_climb_crag_ram mon_climb_ember_salamander mon_climb_old_snowmaw mon_climb_glacier_golem
      mon_climb_vent_wyrmling --ref climb
  gen mon_climb_gust_sprite mon_climb_rime_acolyte mon_climb_frostbinder  (LEGLESS frame, no reference)
  pick mon_climb_drift_wolf:4243 mon_climb_crag_ram:4242 mon_climb_ember_salamander:4242 mon_climb_old_snowmaw:4242
       mon_climb_glacier_golem:4243 mon_climb_vent_wyrmling:4243 mon_climb_gust_sprite:4242
       mon_climb_rime_acolyte:4243 mon_climb_frostbinder:4243
  New creatures for four that read badly, and climb 2's own toad and wisp (2026-12-22; new wordings, so the old seeds
  above no longer give the old pictures of the first four: those are in git before this date):
  refsheet mon_climb_mossling:4243 mon_climb_thornheart:4250 mon_climb_mire_toad:4242 mon_climb_thornback_boar:4242
       --ref creatures      (a style sheet with no hooded human in it)
  gen mon_climb_bramble_bandit mon_climb_spark_wisp_2 --first 4300          (no reference)
  gen mon_climb_rime_acolyte mon_climb_sunken_revenant mon_climb_glacier_golem mon_climb_mire_toad_2 --ref creatures
       --first 4310
  pick mon_climb_bramble_bandit:4301 mon_climb_rime_acolyte:4310 mon_climb_sunken_revenant:4311
       mon_climb_glacier_golem:4310 mon_climb_mire_toad_2:4310 mon_climb_spark_wisp_2:4301
  These are cut by their own alpha (CUT), so a new pick of one of them needs a look at its CUT line.
  The run screen's doors (DOORS, coloured in over door_layout; opening 78% and 76% of the picture):
  door ui_climb_door ui_climb_door_hard --first 4332 --seeds 1
  pick ui_climb_door:4332 ui_climb_door_hard:4332
  A pick with --no-unity stops before the copy into Unity (while someone plays in the editor): run unity_art.py later.
"""
import io
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_tests import write_notes  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
REDO = ROOT / "art" / "redo"
RAW = ROOT / "art" / "raw"
STYLE = REDO / "_style"
FIRST_SEED = 4242
CREAM = (246, 238, 220)
# Each climb's wash (MaskClimbPaper's tones), for judging the tries where they will stand: gold, moss green, blue-grey.
WASHES = {1: (222, 186, 118), 2: (172, 178, 97), 3: (146, 165, 186)}
WASH = WASHES[1]

INK = ("A hand-drawn storybook illustration in ink and watercolour on warm cream paper. A dark brown-black ink outline "
       "put down with a brush: the line swells and thins, with a few dry-brush breaks. Inside the line loose, "
       "transparent watercolour washes that stop a little short of the line and pool darker along one side, with the "
       "cream paper left bare as the light. Only two or three colours, one of them strong. Flat: no rendered shading, "
       "no smooth gradients, no glow, no rim light, no white outline, no sticker border. A few small ink flecks.")
REF = ("Drawn in exactly the same art style as the creatures in <image1>: the same brush ink line, the same loose "
       "watercolour washes and bare cream paper, as if by the same hand. Use <image1> only as an example of the art "
       "style: do not copy any of the creatures shown in it, draw only the subject described here.")
BODY = ("Full body, side view, facing right, the whole figure visible with empty margin around it. Its limbs are "
        "clearly apart from the body with gaps between them, nothing crossing in front of the body. A simple strong "
        "silhouette with a big head and a face full of character. It stands on blank white paper: no ground line, "
        "no cast shadow, no paper patch under it. Nothing else in the picture: no background, no text.")
# A spirit with no body to stand on: with BODY (and the creature sheet) it came back as a small humanoid.
FLOAT = ("The whole spirit visible, floating, side view facing right, with empty margin around it. No arms, no legs, no "
         "body below the head: only the round puffy ball with its face, the sparks and the trailing tendrils. Nothing "
         "else in the picture: no ground, no shadow, no background, no text.")
# A creature that floats with no legs (an eel, a serpent, a wind sprite, a robed caster): no reference sheet for these.
LEGLESS = ("The whole creature visible, floating in the air, side view facing right, with empty margin around it. It has "
           "no legs and does not stand: nothing touches the ground. A simple strong silhouette with a big head and a face "
           "full of character. Nothing else in the picture: no ground, no shadow, no background, no text.")
FACE = ("A painted mask seen straight from the front, perfectly symmetrical, filling most of the square with a small "
        "empty margin. The eye holes are painted dark ink, not see-through. A clear, simple silhouette of its own. "
        "Only the mask: no strings, no head, no stand, no background, no text.")

# key: (width, height, subject). Each keeps the name, role and rough shape of the monster it replaces; climb 1's wash is
# warm gold, so none is gold, tan or brown.
CLIMB = {
    "mon_climb_mossling": (1536, 1536,
        "The Mossling: a small round living ball of moss, a little wider than tall, with two huge round eyes with tiny "
        "pupils and a cheeky small mouth, two tiny red-capped mushrooms and a sprig on top, two short stubby feet "
        "under it set well apart. Colours: fresh moss green and deep blue-green, tiny red mushroom caps."),
    # The first Bandit was a red hooded human: players took it for their own hero (2026-12-22). A creature now.
    "mon_climb_bramble_bandit": (1152, 1536,
        "The Bramble Bandit: a scrappy little thief animal, a mischievous raccoon crossed with a fox, standing on its two "
        "hind legs. A big round furry head with a pointed snout, two tall pointed ears and a sly toothy grin; a mask made "
        "of one dark violet leaf across its eyes, with two big bright pale eyes shining out of it. Its coat is a round "
        "shaggy tangle of thorny bramble vines with a few leaves, wrapped round its body like a bush. A big bushy striped "
        "tail behind it. It holds one huge curved thorn like a knife in its front paw, the arm stretched forward away from "
        "the body; short legs apart with a clear gap between them. An animal, not a person: no clothes, no hood, no cloak. "
        "Colours: warm ochre-brown fur and deep violet brambles, cream cheeks."),
    "mon_climb_thornback_boar": (1536, 1024,
        "The Thornback Boar: a big stocky wild boar with a huge head, a small angry eye, long curved ivory tusks and a "
        "ridge of sharp crimson thorns along its back, slate blue-grey hide. Standing on four short sturdy legs set "
        "apart with clear gaps between them. Colours: slate blue-grey and deep crimson, ivory tusks."),
    "mon_climb_ash_imp": (1024, 1536,
        "The Ash Imp: a small skinny mischievous fire imp with a big head, a wide toothy grin, fierce orange eyes and "
        "two small curled horns, little bat wings on its back, a long thin tail ending in a small flame. Charcoal grey "
        "skin with cracks of red-orange ember. Standing upright, legs apart, one clawed hand reaching forward away from "
        "the body. Colours: charcoal grey and vivid red-orange."),
    "mon_climb_mire_toad": (1536, 1152,
        "The Mire Toad: a fat squat swamp toad with a huge wide head, big bulging eyes and a wide grinning mouth, a "
        "long pink tongue curling out forward, warty skin with a few reeds growing on its back. Crouched on four "
        "legs set apart. Colours: teal blue-green and deep blue with dull orange warts, a pink tongue."),
    "mon_climb_barkshell_beetle": (1536, 832,
        "The Barkshell Beetle: a large heavy beetle, low and long, its domed shell made of plates like tree bark, a "
        "big horned head with curved pincer jaws at the front, six thin jointed legs spread apart. Colours: deep "
        "violet-blue shell plates with patches of green moss, blue-black legs."),
    "mon_climb_spark_wisp": (1152, 1536,
        "The Spark Wisp: a floating little lightning spirit, a round puffy ball of pale electric cyan with a small "
        "mischievous face, a few zigzag sparks crackling round it and a few wavy violet tendrils trailing below it "
        "like a jellyfish. Floating, no legs. Colours: pale cyan and electric violet."),
    # The first wording ("massive hunched body of twisted bark and brambles") came back as dark, rendered concept art.
    "mon_climb_thornheart": (1536, 1536,
        "The Thornheart: a huge hulking tree giant, boss of the thorn wood, drawn simply with a few big round shapes: a "
        "barrel-shaped trunk body of mossy green bark, a heavy head with two small fierce eyes under a heavy brow and "
        "a crown of a few big curved thorns, a big crimson heart-shaped knot of thorns on its chest, two long heavy "
        "arms reaching forward away from the body and ending in big clawed root hands, two short thick stump legs set "
        "apart. Few details, lots of bare cream paper in the light parts. Colours: moss green and deep blue-green, a "
        "crimson heart and thorns."),
    # Climb 2 (Spire floors 11-20; the mire toad and the wisp are climb 1's). Its wash is moss green: no green creature.
    "mon_climb_bog_lurker": (1536, 1024,
        "The Bog Lurker: a long low swamp ambusher like a big-headed newt crossed with a crocodile, crouched on four short "
        "bent legs set apart, a huge wide head with a long jaw full of small teeth, two bulging pale yellow eyes on top, a "
        "thick tail, lumpy hide. Colours: deep plum purple with muddy ochre blotches, pale yellow eyes."),
    # The first Revenant was a thin near-black knight: a dark sliver at game size (2026-12-22).
    "mon_climb_sunken_revenant": (1408, 1536,
        "The Sunken Revenant: a huge empty suit of drowned armour that walks by itself, very wide and chunky, almost as "
        "wide as it is tall, drawn simply with a few big round shapes: a massive round barrel breastplate, two huge round "
        "shoulder plates, a small squat helmet sunk between them with a wide dark visor slit and two big round glowing pale "
        "yellow eyes in it. White barnacles crusted in clumps on the shoulders and strands of seaweed hanging from the arms. "
        "Two short thick armoured legs set apart with a clear gap between them. One thick arm stretched forward away from "
        "the body, holding a short broad rusty cleaver sword pointing forward. Few details, lots of bare cream paper in the "
        "light parts. Colours: pale sea-green armour and rust orange, dark teal in the shadows."),
    "mon_climb_bogmother": (1536, 1408,
        "The Bogmother: the swamp's huge old mother toad, mid boss, drawn simply with a few big round shapes: a vast round "
        "squat body, a huge wide mouth with a heavy lower lip, small sly eyes under heavy lids, a crown of reeds and a "
        "few flowers on her head, short thick legs set apart. Few details, lots of bare cream paper in the light parts. "
        "Colours: dusky mauve purple and ochre yellow."),
    "mon_climb_volt_eel": (1536, 1152,
        "The Volt Eel: a long electric eel curving in an S through the air, a big blunt head with a grumpy face and a "
        "wide mouth, a fin along its back, bright yellow lightning-stripe markings along a deep navy body, a few zigzag "
        "sparks crackling round it. Colours: deep navy blue and bright yellow."),
    "mon_climb_stormscale_drakeling": (1152, 1536,
        "The Stormcrest Heron: a tall storm heron standing on two long thin legs set apart, a long curved neck, a big "
        "head with a long sharp beak and a fierce eye, a crest of jagged yellow lightning-shaped feathers, folded wings. "
        "Colours: slate blue and indigo feathers, a bright yellow crest and beak."),
    "mon_climb_stormcoil": (1280, 1536,
        "The Stormcoil: a huge storm serpent dragon, boss of the storm, coiled upright in the air, drawn simply with a few "
        "big round shapes: a big horned head with fierce eyes and an open roaring mouth, a thick coiled body, small fins, "
        "big yellow lightning-bolt markings along deep navy scales, a few zigzag sparks. Few details, lots of bare cream "
        "paper in the light parts. Colours: deep navy blue and bright yellow."),
    # Climb 2's own toad and wisp (2026-12-22), so it does not show climb 1's again.
    "mon_climb_mire_toad_2": (1536, 1280,
        "The Storm Toad: a fat squat swamp toad with a huge wide head, big bulging eyes and a wide grinning mouth, a "
        "long pink tongue curling out forward, small bright lightning-yellow warts all over its back and a few dark reeds "
        "growing on it. Crouched on four legs set apart. Colours: deep violet skin and a mustard yellow belly and throat, "
        "lightning-yellow warts, a pink tongue."),
    "mon_climb_spark_wisp_2": (1152, 1536,
        "The Storm Wisp: a floating little storm spirit, a round puffy ball of dark violet-grey thundercloud with big soft "
        "bumps, a cheeky grinning face with two big bright yellow eyes, a few bold bright yellow zigzag lightning bolts "
        "crackling out of it on both sides and a few wavy violet tendrils trailing below it like a jellyfish. Floating, no "
        "legs. Colours: dark violet-grey thundercloud and bright yellow."),
    # Climb 3 (Spire floors 21-30). Its wash is blue-grey: warm or dark strong colours, no blue-grey or pale blue creature.
    "mon_climb_drift_wolf": (1536, 1152,
        "The Drift Wolf: a lean snow wolf, a big head with sharp ears and a snarling muzzle, a thick ruff, a bushy tail, "
        "standing on four long legs set apart with clear gaps between them. Pale cream fur on the belly and face, a dark "
        "charcoal back and tail, a rust-red ruff. Colours: charcoal and rust red."),
    "mon_climb_crag_ram": (1536, 1280,
        "The Crag Ram: a stocky mountain ram with a big head and two huge curled horns, a shaggy coat, standing on four "
        "sturdy legs set apart with clear gaps between them, head lowered to charge. Colours: warm rust brown and dark "
        "umber, cream horns."),
    "mon_climb_gust_sprite": (1536, 1152,
        "The Gust Sprite: a small mischievous wind sprite, a round puffy head with a cheeky grin and big eyes, two tiny "
        "arms, and below them a swirling tail of curling wind instead of legs, a few wind curls trailing behind. Colours: "
        "warm coral orange and violet swirls on cream."),
    "mon_climb_ember_salamander": (1536, 832,
        "The Ember Salamander: a long low lizard salamander, a big round head with a wide grin, small flames flickering "
        "along its back, a long curling tail, four short splayed legs set apart. Colours: vivid red-orange with black "
        "spots, a yellow flame tip."),
    "mon_climb_old_snowmaw": (1536, 1280,
        "Old Snowmaw: a huge old shaggy snow beast, mid boss, like a bear crossed with a yeti, standing on four thick legs "
        "set apart, drawn simply with a few big round shapes: a big head with a wide open maw and two long fangs, a thick "
        "shaggy coat. Few details, lots of bare cream paper in the light parts. Colours: dark charcoal grey fur with cream "
        "frosted tips, a crimson mouth."),
    # The first Golem was dark slate: a lump. Pale blue on the blue-grey wash holds by its dark line and deep blue
    # shadow side; the first Acolyte was a girl in a red hood (2026-12-22).
    "mon_climb_glacier_golem": (1536, 1536,
        "The Glacier Golem: a big hulking golem built of a few huge blocks of ice, like a stack of clean-cut ice blocks, "
        "drawn simply: one massive block for the chest, a square block head on top with a heavy ice brow, two big glowing "
        "white eyes and a wide grumpy mouth, two long thick arms made of two blocks each ending in enormous square ice "
        "fists reaching forward away from the body, two short thick block legs set apart with a clear gap between them, a "
        "few sharp ice spikes on its shoulders. A thick closed dark ink outline round every block. The faces of the blocks "
        "turned to the light are pale ice blue, the faces turned away are deep royal blue. Few details. Colours: clear "
        "ice blue and deep royal blue, white eyes."),
    "mon_climb_rime_acolyte": (1280, 1536,
        "The Rime Acolyte: a small plump frost owl who is an ice shaman, a round fluffy snowy owl standing upright on two "
        "short orange feathered feet set apart, a big round head with two huge round amber-orange eyes, a small orange beak "
        "and two tufts of jagged icicle feathers like horns, a ruff of icy feathers round its neck. One wing stretched "
        "forward away from the body holds a tall thin wooden staff topped with one big six-pointed snowflake made of ice. An "
        "animal, not a person: no human face, no hood, no robe. A thick closed dark ink outline. Colours: icy blue "
        "feathers with deep blue wing tips, cream belly, amber-orange eyes, beak and feet."),
    "mon_climb_vent_wyrmling": (1536, 1152,
        "The Vent Tortoise: a stocky tortoise with a big head, its domed shell made of black volcanic rock plates with "
        "bright orange cracks between them and two small vents puffing smoke on top, four sturdy legs set apart with "
        "clear gaps between them. Colours: black-brown rock and vivid orange."),
    "mon_climb_frostbinder": (1280, 1536,
        "The Frostbinder: a tall frost sorcerer, boss of the peaks, floating in a long robe whose ragged hem ends in the "
        "air, drawn simply with a few big round shapes: a big head with a pale cold face and a tall jagged crown of ice "
        "shards, one long arm reaching forward holding a staff of ice. Few details, lots of bare cream paper in the light "
        "parts. Colours: deep plum purple and gold, the ice cream-white."),
    "climb_mask_ranger": (1536, 1536,
        "A hawk mask: a blue hawk's face with a sharp hooked beak in the middle, swept-back feather tufts at the sides "
        "and fierce eye holes. Colours: bright sky blue and deep blue, a cream beak."),
    "climb_mask_fire": (1536, 1536,
        "A fox mask: a red-orange fox face with two tall pointed ears, a narrow pointed muzzle, flame-like tufts of fur "
        "at the cheeks and sly eye holes. Colours: vivid red-orange and deep red, cream cheeks."),
    "climb_mask_necro": (1536, 1536,
        "A horned skull mask: a pale bone skull face with two big curled violet horns, dark eye sockets and a row of "
        "teeth, violet markings on the brow. Colours: violet and cream bone."),
    "climb_mask_thorn": (1536, 1536,
        "A leaf mask: a green face with calm eye holes and a crown of leaves and thorny twigs round the top, a thorn "
        "growing out of each cheek. Colours: leaf green and deep green."),
    # The first wording (a yellow face with a cloud band) came back flat, with little ink, and sank into the gold wash.
    "climb_mask_storm": (1536, 1536,
        "A storm-spirit mask, a carved and painted festival mask, not a human face: a stylised oval mask face in deep "
        "golden yellow, framed at the top and at both sides by big round puffs of dark violet-grey thundercloud that "
        "stick out wide like wings, a few slanting rain streaks hanging from the clouds below the cheeks, a big jagged "
        "lightning bolt running straight down the middle of the face from the brow to the chin, two narrow slanted "
        "almond eye holes painted solid dark ink, a small straight mouth slit, no nose wrinkles, no hair. Bold brush ink "
        "line all round. Colours: deep golden yellow and dark violet-grey."),
    "climb_mask_frost": (1536, 1536,
        "A frost mask: a pale ice-blue face with tall crystal ice shards standing up off the brow and out of the "
        "temples, and a pointed chin. Colours: pale ice blue and deep steel blue."),
    "climb_mask_stone": (1536, 1536,
        "A stone mask: a face carved out of one heavy block of grey-brown rock, square jaw, a thick brow ridge over "
        "narrow slot eyes, a crack running down one side and a small patch of green moss on the brow. Colours: "
        "cool grey, grey-brown and a touch of moss green."),
    "climb_mask_shell": (1536, 1536,
        "A turtle-shell mask: a rounded face made of a tortoise shell cut into big six-sided plates, round calm eyes "
        "and a small hooked beak. Colours: sea green and deep teal, the plate seams pale."),
    "climb_mask_ram": (1536, 1536,
        "A ram mask: a long ram's face with two big curled horns spiralling out at the sides, a broad nose and "
        "fierce eyes. Colours: rust red and dark red-brown, the horns pale bone."),
    "climb_mask_fang": (1536, 1536,
        "A wolf mask: a wolf's face with tall pointed ears and a snarling muzzle with bared white fangs, narrowed "
        "fierce eyes. Colours: dark steel blue and slate, the fangs white."),
}


# Creatures with no legs to stand on: the LEGLESS frame, and no reference sheet (with it a floater came out a person).
FLOATING = {"mon_climb_volt_eel", "mon_climb_stormcoil", "mon_climb_gust_sprite", "mon_climb_frostbinder"}


def prompt(key: str, ref: bool) -> str:
    w, h, subject = CLIMB[key]
    frame = (FACE if key.startswith("climb_mask_") else FLOAT if key.startswith("mon_climb_spark_wisp")
             else LEGLESS if key in FLOATING else BODY)
    style = f"{INK} {REF}" if ref else INK
    return f"{RGBA_OPEN} {subject} {style} {frame} {RGBA_CLOSE}"


def gen(keys: list[str], seeds: int, ref: str | None, first: int = FIRST_SEED) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    refs = []
    if ref:
        refs = [comfy.upload(f"drakepg_{ref}_style.png", (STYLE / f"{ref}.png").read_bytes())]
    for key in keys:
        w, h, _ = CLIMB[key]
        for i in range(seeds):
            seed = first + i
            out = REDO / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            out.write_bytes(comfy.generate(prompt(key, bool(refs)), refs, (w, h), seed, 30))
            write_notes(out.with_suffix(".txt"), comfy.last_graph)


# The climb's hero: edits of today's hero (art/raw) in the same canvas, so the pipeline crops and scales them like the
# old ones (prepare_art: an outfit of char_hero_bare, a pose kept on its canvas, a weapon trimmed) and the hand anchors,
# the feet and the staff's grip stay where they were. New key: old picture.
HERO = {
    "char_hero_ink_novice_robe": "char_hero_novice_robe",
    "char_hero_ink_novice_robe_staff_ready": "char_hero_novice_robe_staff_ready",
    "wpn_ink_heartwood_staff": "wpn_heartwood_staff",
}
# The first wording (4242-4243) kept the old rendered shading under a paper texture: too close to the old look.
HERO_EDIT = ("Redraw this exact picture as a simple hand-drawn storybook illustration in ink and watercolour on white "
             "paper: a bold dark brown-black brush ink outline round the whole figure and its main shapes, the line "
             "swelling and thinning, a few ink lines for the folds; inside the line flat, loose, transparent watercolour "
             "washes with almost no shading, stopping a little short of the line and pooling darker along one side, bare "
             "white paper showing in the light parts of the face, hands and clothes. No rendered shading, no smooth "
             "gradients, no glow, no white outline, no sticker border. Keep everything else exactly the same: the same "
             "{what}, the same pose, the same proportions, the same size and the same position in the picture, the same "
             "colours. Plain white background, no ground, no shadow.")
HERO_WHAT = {
    "char_hero_ink_novice_robe": "boy with dark hair and a red headband, the purple robe with its rope belt, the brown boots",
    "char_hero_ink_novice_robe_staff_ready": "boy with dark hair and a red headband, the purple robe with its rope belt, "
                                             "the brown boots, the clenched fists",
    "wpn_ink_heartwood_staff": "wooden staff",
}


def hero_gen(keys: list[str], seeds: int, first: int) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    for key in keys:
        src = Image.open(RAW / f"{HERO[key]}.png").convert("RGBA")
        w, h = src.size
        pw, ph = -(-w // 16) * 16, -(-h // 16) * 16
        flat = Image.new("RGB", (pw, ph), (255, 255, 255))
        flat.paste(src, (0, 0), src)
        buf = __import__("io").BytesIO()
        flat.save(buf, "PNG")
        ref = comfy.upload(f"drakepg_{key}.png", buf.getvalue())
        for i in range(seeds):
            seed = first + i
            out = REDO / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            data = comfy.generate(HERO_EDIT.format(what=HERO_WHAT[key]), [ref], None, seed, 30)
            pic = Image.open(__import__("io").BytesIO(data)).convert("RGB")
            if pic.size != (pw, ph):
                pic = pic.resize((pw, ph), Image.LANCZOS)
            pic.crop((0, 0, w, h)).save(out)
            write_notes(out.with_suffix(".txt"), comfy.last_graph)


def hero_cut(key: str, seed: int) -> tuple[Image.Image, dict]:
    """The edit cut to the old picture's outline (its alpha), less any bare paper the edit left at the edge; with the
    numbers that say how well it sits on the old one."""
    old = Image.open(RAW / f"{HERO[key]}.png").convert("RGBA")
    new = Image.open(REDO / key / f"{key}_s{seed}.png").convert("RGB")
    keyed = np.asarray(clean(new).getchannel("A")).astype(np.float32)
    a_old = np.asarray(old.getchannel("A")).astype(np.float32)
    alpha = np.minimum(a_old, keyed)
    rgb = np.asarray(clean(new))[..., :3]
    m_old, m_new = a_old > 128, keyed > 128
    box = lambda m: Image.fromarray((m * 255).astype(np.uint8)).getbbox()
    nums = {"iou": float((m_old & m_new).sum() / max(1, (m_old | m_new).sum())), "old_box": box(m_old),
            "new_box": box(m_new), "kept": float((alpha > 128).sum() / max(1, m_old.sum()))}
    return Image.fromarray(np.dstack([rgb, alpha]).astype(np.uint8), "RGBA"), nums


def hero_pick(picks: list[str]) -> None:
    keys = []
    for key, seed in parse(picks):
        pic, nums = hero_cut(key, seed)
        print(key, seed, nums)
        pic.save(RAW / f"{key}.png")
        keys.append(key)
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), *keys], check=True)
    subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True)


# The doors of the climb's run screen: words and icons are laid over the opening, so it has to be at least 72% of the width
# (330 x 456 on screen). Asked for in words the pillars came out thick (opening 54%, 2026-12-22), so the model colours in a
# flat layout with thin pillars. The threshold stone closes the opening for cut().
DOORS = {
    "ui_climb_door":
        "The calm way: pale warm-grey and blue-grey stone blocks with a carved plain keystone, a little green ivy lying on "
        "the stone at one upper corner and at the foot of the other pillar, and one small iron lantern with a warm yellow "
        "light hanging on the front of the right pillar. Colours: pale blue-grey stone, ivy green, a touch of warm yellow.",
    "ui_climb_door_hard":
        "The dangerous way: dark red-brown cracked stone blocks, a few thin thorny black briar vines lying flat on the front "
        "of the pillars without crossing their edges, three deep claw marks gouged straight down the front of the left pillar and staying on it, and two "
        "small curved bone horns on the keystone at the top. Colours: dark red-brown stone, near-black briars, pale bone "
        "horns.",
}
DOOR_EDIT = ("This is an RGBA format image with transparency. Turn this flat diagram of a stone archway into a finished "
             "hand-drawn storybook illustration. Keep the layout exactly: the same outer shape, the same thin pillars, the "
             "same thin arch, the same flat threshold stone at the bottom and the same very wide opening, at the same size "
             "and in the same place, seen straight from the front and symmetrical. {what} All the detail lies on the stone "
             "itself and stays inside its shape: nothing reaches into the opening and nothing sticks out at the sides. The pillars "
             "are straight and slim from top to bottom, with no capitals and no wider base. "
             "The opening stays one large plain empty area of flat pale cream paper: no door leaf, no wood, no steps, no "
             "view, no shadow, nothing drawn in it. {ink} Outside the archway nothing: no ground, no ground line, no shadow under it, no wall, no sky, no "
             "letters, no text. The image has an alpha channel and a transparent background.")
DOOR_SIZE = (1120, 1536)


def door_layout() -> Image.Image:
    """The flat arch the doors are drawn over: stone 980 px wide, opening 860 (88%), much thinner than wanted: the model
    draws the pillars about 40 px thicker (78% and 82% layouts came back at 63-69% of the picture)."""
    w, h = DOOR_SIZE
    im = Image.new("RGB", (w, h), (255, 255, 255))
    d = ImageDraw.Draw(im)
    stone, line, x0, x1, top, foot = (150, 150, 155), (40, 32, 28), 70, w - 70, 100, h - 106
    side, sill, r = 60, 72, 290        # pillar width, threshold height, how far down the arch's shoulders come
    def arch(a, b, t, bottom, fill):
        d.pieslice((a, t, b, t + 2 * r), 180, 360, fill=fill)
        d.rectangle((a, t + r, b, bottom), fill=fill)
    arch(x0 - 5, x1 + 5, top - 5, foot + 5, line)
    arch(x0, x1, top, foot, stone)
    arch(x0 + side - 5, x1 - side + 5, top + side - 5, foot - sill + 5, line)
    arch(x0 + side, x1 - side, top + side, foot - sill, CREAM)
    for i in range(1, 7):               # block joints
        y = top + r + i * (foot - sill - top - r) // 7
        d.line((x0, y, x0 + side - 5, y), fill=line, width=5)
        d.line((x1 - side + 5, y, x1, y), fill=line, width=5)
    c = w // 2                          # the keystone
    d.polygon([(c - 75, top - 14), (c + 75, top - 14), (c + 50, top + side + 10), (c - 50, top + side + 10)], fill=line)
    d.polygon([(c - 69, top - 8), (c + 69, top - 8), (c + 45, top + side + 4), (c - 45, top + side + 4)], fill=(170, 170, 175))
    return im


def door_gen(keys: list[str], seeds: int, first: int) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    buf = io.BytesIO()
    door_layout().save(buf, "PNG")
    ref = comfy.upload("drakepg_door_layout.png", buf.getvalue())
    for key in keys:
        for seed in range(first, first + seeds):
            out = REDO / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            out.write_bytes(comfy.generate(DOOR_EDIT.format(what=DOORS[key], ink=INK), [ref], None, seed, 30))
            write_notes(out.with_suffix(".txt"), comfy.last_graph)


def flood(open_: np.ndarray) -> np.ndarray:
    """The pixels of `open_` reachable from the picture's border."""
    m = Image.fromarray(np.where(open_, 0, 255).astype(np.uint8), "L")
    padded = Image.new("L", (m.width + 2, m.height + 2), 0)
    padded.paste(m, (1, 1))
    ImageDraw.floodfill(padded, (0, 0), 128)
    return np.asarray(padded)[1:-1, 1:-1] == 128


def grow(mask: np.ndarray, px: int) -> np.ndarray:
    m = Image.fromarray((mask * 255).astype(np.uint8), "L").filter(ImageFilter.MaxFilter(2 * px + 1))
    return np.asarray(m) > 127


def stray(mask: np.ndarray, cell: int = 4, small_share: float = .0015) -> np.ndarray:
    """Loose bits that are not the drawing: hairlines (an edge of the paper sheet the model drew) and specks far
    smaller than the figure (`small_share` of its biggest part). Found on a 4x coarser grid."""
    h, w = mask.shape
    hh, ww = (h + cell - 1) // cell, (w + cell - 1) // cell
    pad = np.zeros((hh * cell, ww * cell), bool)
    pad[:h, :w] = mask
    small = pad.reshape(hh, cell, ww, cell).any(axis=(1, 3))
    label = np.zeros(small.shape, np.int32)
    parts = []
    for y0, x0 in zip(*np.nonzero(small)):
        if label[y0, x0]:
            continue
        n = len(parts) + 1
        label[y0, x0] = n
        stack, cells = [(y0, x0)], []
        while stack:
            y, x = stack.pop()
            cells.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                v, u = y + dy, x + dx
                if 0 <= v < hh and 0 <= u < ww and small[v, u] and not label[v, u]:
                    label[v, u] = n
                    stack.append((v, u))
        ys, xs = zip(*cells)
        parts.append((len(cells), max(ys) - min(ys) + 1, max(xs) - min(xs) + 1))
    if not parts:
        return np.zeros_like(mask)
    big = max(p[0] for p in parts)
    drop = np.zeros(len(parts) + 1, bool)
    for i, (area, bh, bw) in enumerate(parts, 1):
        drop[i] = area < big * small_share or (min(bh, bw) <= 3 and max(bh, bw) >= 30)
    out = drop[label].repeat(cell, axis=0).repeat(cell, axis=1)[:h, :w]
    return out & mask


# Pictures whose own alpha came back good (2026-12-22): cut by it, not by clean()'s keying, which leaves cream paper in the
# closed gaps between legs and brambles and, as `ground`, eats pale blue feet. key: alpha below the first number is empty,
# above the second full; loose bits under `specks` of the biggest part go, and so do the boxes in `drop` (% of the
# picture). `key_edge`: a cream rim drawn round the subject goes. `opening`: a point (%) in the door's opening, which
# becomes flat cream. `teal`: greens moved to this hue by this share and made this much stronger (the revenant's sea green
# sank into climb 2's moss green). `scale`: a figure just under prepare_art's height for a 2x file, drawn a little bigger.
CUT = {
    "mon_climb_bramble_bandit": {"alpha": (190, 250), "specks": .004},      # drawn on a half-transparent white sheet
    "mon_climb_rime_acolyte": {"alpha": (10, 245), "specks": .01},
    "mon_climb_sunken_revenant": {"alpha": (10, 245), "specks": .01, "drop": [(28, 77.6, 70, 82)], "teal": (174, .8, 1.35)},
    "mon_climb_glacier_golem": {"alpha": (10, 245), "specks": .01},
    "mon_climb_mire_toad_2": {"alpha": (10, 245), "specks": .01, "scale": 1.06},
    "mon_climb_spark_wisp_2": {"alpha": (10, 245), "specks": .006, "drop": [(17, 22, 28, 33), (33, 22, 37, 26)],
                               "key_edge": True},
    "ui_climb_door": {"alpha": (10, 245), "specks": .003, "opening": (50, 60), "key_edge": True,
                      "drop": [(0, 88.5, 5.9, 100), (94.7, 92.1, 100, 100)]},
    "ui_climb_door_hard": {"alpha": (10, 245), "specks": .003, "opening": (50, 60), "key_edge": True},
}


def cut(img: Image.Image, key: str) -> Image.Image:
    """The drawing by its own alpha (CUT), its washes laid on the climb's cream like clean()'s."""
    how = CUT[key]
    px = np.asarray(img.convert("RGBA")).astype(np.float32)
    h, w = px.shape[:2]
    lo, hi = how["alpha"]
    alpha = ((px[..., 3] - lo) / (hi - lo)).clip(0, 1) * 255
    # The colour of a half-covered edge pixel is the paper's as much as the line's: it is darkened to the line.
    rgb = px[..., :3] * (np.array(CREAM, np.float32) / 255)
    lum, sat = px[..., :3].mean(axis=2), px[..., :3].max(axis=2) - px[..., :3].min(axis=2)
    paper = (lum > 205) & (sat < 55)
    if how.get("key_edge"):
        # A cream sheet drawn round the subject: the paper reached from outside goes, right up to the ink.
        outside = flood(~grow(~(paper | (alpha < 10)), 1))
        alpha[grow(outside, 3) & paper] = 0
    for x0, y0, x1, y1 in how.get("drop", ()):
        alpha[int(h * y0 / 100):int(h * y1 / 100), int(w * x0 / 100):int(w * x1 / 100)] = 0
    alpha[stray(alpha > 0, small_share=how["specks"])] = 0
    if "teal" in how:
        to, share, strong = how["teal"]
        hsv = np.asarray(Image.fromarray(rgb.clip(0, 255).astype(np.uint8), "RGB").convert("HSV")).astype(np.float32)
        hue = hsv[..., 0] * 360 / 255
        much = (np.clip((hue - 62) / 22, 0, 1) * np.clip((210 - hue) / 20, 0, 1))      # soft ends: the olive weed stays
        hsv[..., 0] = (hue + (to - hue) * share * much) * 255 / 360
        hsv[..., 1] = (hsv[..., 1] * (1 + (strong - 1) * much)).clip(0, 255)
        rgb = np.asarray(Image.fromarray(hsv.astype(np.uint8), "HSV").convert("RGB")).astype(np.float32)
    if "opening" in how:
        x, y = how["opening"]
        free = Image.fromarray(np.where(grow(~paper, 2), 0, 255).astype(np.uint8), "L").copy()    # writable
        ImageDraw.floodfill(free, (int(w * x / 100), int(h * y / 100)), 128)
        inside = grow(np.asarray(free) == 128, 2)
        inside |= grow(~inside & ~flood(~inside), 3)        # loose ink flecks in the opening
        inside = Image.fromarray((inside * 255).astype(np.uint8), "L")
        m = np.asarray(inside.filter(ImageFilter.GaussianBlur(1))).astype(np.float32)[..., None] / 255
        rgb = rgb * (1 - m) + np.array(CREAM, np.float32) * m
        alpha[np.asarray(inside) > 0] = 255
    out = Image.fromarray(np.dstack([rgb, alpha]).clip(0, 255).astype(np.uint8), "RGBA")
    if "scale" in how:
        out = out.resize((round(w * how["scale"]), round(h * how["scale"])), Image.LANCZOS)
    return out


def cleaned(key: str, img: Image.Image) -> Image.Image:
    return cut(img, key) if key in CUT else clean(img, key.startswith("mon_"))


def clean(img: Image.Image, ground: bool = False) -> Image.Image:
    """The drawing cut off its paper. Qwen's alpha is unreliable here (half the tries came back on an opaque sheet), so
    the picture is laid on white and the blank paper is keyed out: flooded in from the border, with the ink line (grown
    4 px, so dry-brush breaks don't let it in) as the wall. Paper inside the line stays, turned the climb's cream."""
    rgba = img.convert("RGBA")
    flat = Image.new("RGBA", rgba.size, (255, 255, 255, 255))
    flat.alpha_composite(rgba)
    rgb = np.asarray(flat.convert("RGB")).astype(np.float32)
    lum, sat = rgb.mean(axis=2), rgb.max(axis=2) - rgb.min(axis=2)
    paper = (lum > 205) & (sat < 55)
    outside = flood(~grow(~paper, 4))
    bg = grow(outside, 5) & paper
    fg = Image.fromarray(np.where(bg, 0, 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(1))
    alpha = np.asarray(fg).astype(np.float32)
    alpha[alpha < 10] = 0
    if ground:
        # A grey ground smudge under the feet (drawn though the prompt says none): pale, unsaturated wash in the
        # bottom band of the figure goes; the feet (coloured or dark ink) stay.
        rows = np.where(alpha.max(axis=1) > 0)[0]
        if len(rows):
            top, bottom = rows[0], rows[-1]
            band = np.zeros_like(alpha, bool)
            band[int(bottom - (bottom - top) * .13):] = True
            alpha[band & (((lum > 120) & (sat < 45)) | paper)] = 0
    alpha[stray(alpha > 0)] = 0
    if ground:
        # A floater's shadow streak drawn on the ground well under it (the robed casters of climb 3): a thin band at
        # the very bottom, cut off from the figure by an empty gap, goes.
        rows = np.where(alpha.max(axis=1) > 0)[0]
        if len(rows):
            h = alpha.shape[0]
            gaps = np.where(np.diff(rows) > h * .02)[0]
            if len(gaps):
                below = rows[gaps[-1] + 1]
                if rows[-1] - below < h * .05:
                    alpha[below:] = 0
    rgb = rgb * (np.array(CREAM, np.float32) / 255)
    return Image.fromarray(np.dstack([rgb, alpha]).clip(0, 255).astype(np.uint8), "RGBA")


def trimmed(img: Image.Image) -> Image.Image:
    box = img.getchannel("A").point(lambda v: 0 if v < 10 else 255).getbbox()
    return img.crop(box) if box else img


def wash_tile(w: int, h: int, wash: tuple = WASH) -> Image.Image:
    tile = Image.new("RGB", (w, h), wash)
    rng = np.random.default_rng(3)
    d = ImageDraw.Draw(tile)
    for _ in range(40):
        x, y = rng.integers(0, w), rng.integers(0, h)
        r = rng.integers(20, 90)
        c = tuple(int(v * rng.uniform(.9, 1.04)) for v in wash)
        d.ellipse((x - r, y - r // 2, x + r, y + r // 2), fill=c)
    return tile


def sheet(out: Path, keys: list[str], cell: int = 300, wash: tuple = WASH) -> None:
    rows = [(k, sorted((REDO / k).glob(f"{k}_s*.png"))) for k in keys]
    rows = [r for r in rows if r[1]]
    cols = max(len(t) for _, t in rows)
    pad, label = 10, 24
    W, H = pad + cols * (cell + pad), pad + len(rows) * (cell + label + pad)
    im = wash_tile(W, H, wash)
    d = ImageDraw.Draw(im)
    font = ImageFont.load_default()
    for r, (key, tries) in enumerate(rows):
        y = pad + r * (cell + label + pad)
        for c, p in enumerate(tries):
            x = pad + c * (cell + pad)
            pic = trimmed(cleaned(key, Image.open(p)))
            pic.thumbnail((cell, cell))
            im.paste(pic, (x + (cell - pic.width) // 2, y + label + cell - pic.height), pic)
            d.text((x, y + 4), f"{key} {p.stem.split('_s')[-1]}", fill=(40, 30, 20), font=font)
    im.save(out, quality=88)
    print(out)


def parse(picks: list[str]) -> list[tuple[str, int]]:
    return [(p.split(":")[0], int(p.split(":")[1])) for p in picks]


def refsheet(picks: list[str], name: str = "climb") -> None:
    pics = [trimmed(cleaned(k, Image.open(REDO / k / f"{k}_s{s}.png"))) for k, s in parse(picks)]
    cell = 640
    im = Image.new("RGB", (cell * 2, cell * 2), CREAM)
    for i, pic in enumerate(pics[:4]):
        pic.thumbnail((cell - 60, cell - 60))
        x, y = (i % 2) * cell, (i // 2) * cell
        im.paste(pic, (x + (cell - pic.width) // 2, y + (cell - pic.height) // 2), pic)
    STYLE.mkdir(parents=True, exist_ok=True)
    im.save(STYLE / f"{name}.png")
    print(STYLE / f"{name}.png")


def pick(picks: list[str], unity: bool = True) -> None:
    keys = []
    for key, seed in parse(picks):
        src = REDO / key / f"{key}_s{seed}.png"
        cleaned(key, Image.open(src)).save(RAW / f"{key}.png")
        keys.append(key)
        print(f"{src.relative_to(ROOT)} -> art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), *keys], check=True)
    if unity:
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    cmd, rest = args[0], args[1:]
    seeds, ref, first, wash = 2, None, FIRST_SEED, WASH
    unity = "--no-unity" not in rest        # pick without the copy into Unity (someone is playing there)
    rest = [a for a in rest if a != "--no-unity"]
    if "--wash" in rest:
        i = rest.index("--wash"); wash = WASHES[int(rest[i + 1])]; del rest[i:i + 2]
    if "--first" in rest:
        i = rest.index("--first"); first = int(rest[i + 1]); del rest[i:i + 2]
    if "--seeds" in rest:
        i = rest.index("--seeds"); seeds = int(rest[i + 1]); del rest[i:i + 2]
    if "--ref" in rest:
        i = rest.index("--ref"); ref = rest[i + 1]; del rest[i:i + 2]
    if cmd == "gen":
        gen(rest, seeds, ref, first)
    elif cmd == "door":
        door_gen(rest, seeds, first)
    elif cmd == "sheet":
        sheet(Path(rest[0]), rest[1:], wash=wash)
    elif cmd == "refsheet":
        refsheet(rest, ref or "climb")
    elif cmd == "pick":
        pick(rest, unity)
    elif cmd == "hero":
        hero_gen(rest, seeds, first)
    elif cmd == "heropick":
        hero_pick(rest)
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
