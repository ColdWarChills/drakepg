#!/usr/bin/env python3
"""The town at the tower's foot (2026-12-22): the ground, and a house for each mask and each new thing, painted alive and
as the ruin it was before it is lit.

Local ComfyUI + Qwen-Image 2.1, as scripts/climb_hifi.py (port 8188; not while Unity is in Play). Tries go to
art/redo/town/ (git-ignored); `bring` writes the picked ones to src/assets/art (then run unity_art.py): a house as one
sheet, alive on the left and its ruin on the right, both cut by one frame so the one stands exactly on the other.

  python scripts/climb_town.py ground 9101 9102
  python scripts/climb_town.py house fire:9101 ranger:9101 ...           (alive)
  python scripts/climb_town.py ruin fire:9101 ...                        (the same house as a ruin, from its picked try)
  python scripts/climb_town.py folk folk_smith:9101 ...                  (the people on the lanes)
  python scripts/climb_town.py bring ground:9101 fire:9101 folk_smith:9101 ...   (a house brings its ruin along)
"""
import io, sys, time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
ROOT = HERE.parent
OUT, ART = ROOT / "art" / "redo" / "town", ROOT / "src" / "assets" / "art"

GROUND = ("The empty ground of a small mountain town at night, seen from high above at a steep three-quarter angle, like the town screen of a premium PC strategy game. "
 "In the middle a wide round square of old pale flagstones, open and empty. Crooked cobbled lanes run from the square to the left, to the lower left, to the lower right and along the bottom, "
 "and beside the lanes lie many empty flat building plots of trodden earth and short dark grass, each with a low broken stone border. A shallow stream with one small stone bridge at the far left. "
 "At the upper right the huge round base of a colossal ancient stone tower with a big arched wooden double door at the top of a few wide steps, two iron lanterns beside the door, ivy on the wall, its top out of the picture. "
 "Dark pine forest along the top left edge, blue mountains and a deep blue starry night sky in the top tenth of the picture. No houses at all, no buildings except the tower. "
 "Deep blue moonlight over everything, one warm pool of lantern light on the square and before the tower's door."
 " Highly detailed painterly fantasy game background, rich gouache and oil brushwork, deep cinematic light and shadow, crisp detail. No characters, no animals, no text, no letters, no frame, no border.")

LOOK = ("rich hand-painted volumes in opaque gouache and digital paint, a strong warm key light from the upper left, deep saturated coloured shadows, "
 "a thin cool blue rim light along the right edge, crisp material detail, and one clean smooth dark outline round the whole building")
SIGN = "On its front, above the door, one big empty round wooden signboard with nothing on it. "
HOUSE = (" Finished building art for the town screen of a premium PC fantasy strategy game: " + LOOK + ". One single small building, seen from the front and from above at a three-quarter angle, so its roof and its front are both visible. "
 "It is night: every window and the open door glow with strong warm light, and little lanterns hang on it. " + SIGN +
 "The whole building visible with a small empty margin. Nothing else in the picture: no ground, no street, no shadow, no background, no people, no animals, no text, no letters.")
HOUSES = {
 'ranger': "The archers' lodge of a hawk mask: a tall narrow timber lodge with a steep blue shingle roof, a lookout perch with a small blue flag on top, bundles of arrows and a straw target leaning on its wall, blue feathers over the door.",
 'fire': "The forge of a fox mask: a stout red brick smithy with a crooked red tile roof, a big chimney with glowing embers at its top, a roaring forge fire seen through a wide arch, iron tools and a small anvil by the door.",
 'necro': "The chapel of a horned skull mask: a small crooked gothic chapel of pale stone with a steep violet slate roof, two curved horns on its gable, violet candles in the windows, a few leaning old gravestones at its wall.",
 'thorn': "The greenhouse of a leaf mask: a round glass and iron greenhouse grown over with thick green vines and thorns, a mossy roof with a crown of leaves, glowing green plants inside, clay pots by the door.",
 'storm': "The storm watch of a lightning mask: a slim round stone turret with a golden copper dome, a tall lightning rod with a small bright spark at its tip, brass gears and a wind vane, golden light in its windows.",
 'frost': "The ice house of a frost mask: a small steep white house with a roof of thick snow and long icicles, walls with pale blue ice crystals growing up its corners, icy blue lanterns, a sled leaning by the door.",
 'stone': "The mason's yard of a stone mask: a low heavy house of big rough grey boulders with a flat slate roof, a half carved stone face at its corner, a wooden crane with a block hanging, chisels by the door.",
 'shell': "The bath house of a turtle shell mask: a low round building with a domed green roof plated like a turtle's shell, a warm steaming pool at its door, teal tiles, round windows, bronze lamps.",
 'ram': "The gatehouse of a ram mask: a sturdy square timber and stone gatehouse with an orange roof, two huge curled ram horns on its front gable, a battering ram on wheels by the door, orange banners.",
 'fang': "The beast den of a fanged mask: a dark hide and bone longhouse with a steep dark magenta roof, big curved tusks framing the door like jaws, claw marks on the wood, magenta lanterns.",
 'printer': "The printer's shop: a narrow crooked half-timbered house with a tall bay window full of hanging painted cards, a big wooden printing press seen through the open front, paper sheets drying on a line, ink barrels by the door.",
 'fortune': "The fortune teller's tent: a round striped tent of purple and gold cloth with a pointed roof and a crescent moon on top, strings of little lamps, a glowing crystal ball on a small table in the opening, tassels and stars.",
 'bell': "The old bell tower: a short thick stone bell tower with an open wooden top where one huge cracked bronze bell hangs, chains and red cloth strips tied on it, red candles on its steps.",
 'well': "An old round stone well with a small tiled roof on two wooden posts, clear water inside it glowing soft teal, a bucket on a rope, small lanterns on the posts, flowers at its foot.",
 'mender': "A mask mender's open market stall: a small wooden booth with a red and cream striped awning, a work bench with leather straps, nails, a hammer and little round shields hanging on its back wall, two lanterns.",
 'clock': "A huge brass and glass hourglass as tall as a man, standing in a carved stone frame like a small shrine, pale blue sand glowing inside it, two blue lanterns on its sides, a few steps in front.",
 'school': "A small open book stall under a crooked wooden roof: shelves full of old coloured books and rolled scrolls, an open book glowing with warm golden light on a stand in front, a lantern hanging from the roof.",
}
# What has no wall for a mask's sign.
PLAIN = ("well", "mender", "clock", "school", "printer", "fortune", "bell")
# The damage comes first and in plain, concrete words: a softer "make it a ruin" only paints the same house by day.
_ROOF = "Knock the roof in: half of the roof tiles are gone and black bare roof beams stick out of a huge hole. "
_REST = " All windows are black holes without glass. The lanterns are gone. Thick green ivy climbs over the walls. Everything is grey, cold and dusty in blue moonlight. Same angle and same size, plain white background."
RUINS = {
 'ranger': _ROOF + "The flag, the feathers and the target are gone. The door is a black empty hole.",
 'fire': _ROOF + "The chimney is broken off. Put out the fire: the arch is a black empty hole with cold ash.",
 'necro': _ROOF + "One horn is broken off. The candles are gone and the door is a black empty hole.",
 'thorn': "Knock the glass dome in: most of its glass is gone and black bare bent iron ribs stick out of a huge hole. Inside it is black and empty, the green plants are dead dry brown branches, the pots are smashed. The door is a black empty hole.",
 'storm': "Knock the copper dome in: half of it is gone and black bare bent ribs stick out of a huge hole. The lightning rod is snapped off and the spark is gone. The door is a black empty hole.",
 'frost': _ROOF + "The snow is dirty grey, the ice crystals are broken stumps. The door is a black empty hole.",
 'stone': _ROOF + "The wooden crane has broken down. The door is a black empty hole.",
 'shell': "Knock the domed green roof in: half of its plates are gone and black bare beams stick out of a huge hole. The pool in the doorway is dry, cracked and black, without steam.",
 'ram': _ROOF + "One ram horn is broken off, the banners are grey rags. The door is a black empty hole.",
 'fang': _ROOF + "Two tusks are broken off. The door is a black empty hole.",
 'printer': _ROOF + "The bay window is broken open and black, the paper is gone, the open front is a black empty hole with a broken press.",
 'fortune': "Tear the tent down on one side: half of its cloth is gone and black bare crooked poles stick out of a huge hole. The moon is broken off, the crystal ball and the little lamps are gone, the opening is black and empty, the cloth is bleached grey rags.",
 'bell': "Knock the top of the tower down: the wooden top is gone, broken black beams stick up, the bell has fallen and lies cracked on the steps. The candles are gone. The door is a black empty hole.",
 'well': "Knock the little roof in: half of its tiles are gone and black bare beams stick out. One post is broken. The well is dry, black and empty, without water and without light. The bucket and the flowers are gone.",
 'mender': "Tear the awning down: the red and white cloth is gone except for grey rags on black bare broken poles. The work bench is broken in two, the wall is empty, the door is a black empty hole.",
 'clock': "Smash the hourglass: its glass is shattered, only sharp broken edges are left, and the blue sand is gone, black and empty between the posts. One post is broken. The door is a black empty hole.",
 'school': _ROOF + "The shelves are broken, black and empty, a few rotten grey books lie on the ground, the glowing book is gone. The door is a black empty hole.",
}


# The people who come back as places are lit: small on the lanes, each with a lantern.
FOLK = {
 'folk_smith': "a broad smith with a red beard, a leather apron and rolled sleeves",
 'folk_baker': "a round old woman in a white apron and a brown shawl with a basket of bread on her arm",
 'folk_guard': "a thin watchman in a long blue coat and a wide hat with a short spear on his shoulder",
 'folk_child': "a small child in a green hooded cloak and big boots",
 'folk_scholar': "an old man with a long white beard in a violet robe with a stack of books under his arm",
 'folk_porter': "a young porter in an orange tunic with a big pack on their back",
}
FOLK_LOOK = (" walking to the right with a relaxed step, holding a small glowing lantern in front. Seen from the side and a little from above. Finished figure art for the town screen of a premium PC fantasy strategy game: "
 "rich hand-painted volumes in opaque gouache, a sturdy figure with a slightly big head, warm light from the lantern, a thin cool blue rim light on the back, one clean smooth dark outline. "
 "One single figure, the whole body from head to feet visible with a small margin. Nothing else in the picture: no ground, no shadow, no background, no text.")


def ruin_words(key):
    return "Change this house into a burnt out ruin. " + RUINS[key] + _REST


def comfy():
    from qwen_batch import Comfy
    return Comfy("http://127.0.0.1:8188")


def on_white(path):
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im).copy()
    a[a[..., 3] < 10] = (255, 255, 255, 0)
    im = Image.fromarray(a)
    white = Image.new("RGBA", im.size, (255, 255, 255, 255))
    white.alpha_composite(im)
    b = io.BytesIO()
    white.convert("RGB").save(b, "PNG")
    return b.getvalue()


def box_of(alpha):
    ys, xs = np.where(np.asarray(alpha) > 40)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def lift(im, gain):
    """A ruin is painted near black: lifted enough to be read on the night ground."""
    a = np.asarray(im).astype(np.float32)
    a[..., :3] = 255 * (1 - (1 - a[..., :3] / 255) ** gain)
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))


def bring(key, seed):
    if key == "ground":
        Image.open(OUT / f"ground_{seed}.png").convert("RGB").save(ART / "bg_climb_town@2x.webp", quality=92, method=6)
        return
    live = Image.open(OUT / f"{key}_{seed}.png").convert("RGBA")
    if key.startswith("folk"):
        im = live.crop(box_of(live.getchannel("A")))
        im.resize((max(1, round(im.width * 192 / im.height)), 192), Image.LANCZOS).save(ART / f"ui_town_{key}@2x.webp", quality=92, method=6)
        return
    from climb_hifi import cut_out
    ruin = Image.open(sorted(OUT.glob(f"{key}_ruin_*.png"))[-1]).convert("RGB").resize(live.size, Image.LANCZOS)
    # Nothing in a ruin is white, so all of it is ground, also where one looks through.
    ruin = lift(cut_out(ruin, np.zeros(live.size[::-1], np.uint8)), 1.5)
    a, b = box_of(live.getchannel("A")), box_of(ruin.getchannel("A"))
    box = (min(a[0], b[0]) - 2, min(a[1], b[1]) - 2, max(a[2], b[2]) + 2, max(a[3], b[3]) + 2)
    k = min(508 / (box[2] - box[0]), 508 / (box[3] - box[1]), 1)
    size = (round((box[2] - box[0]) * k), round((box[3] - box[1]) * k))
    sheet = Image.new("RGBA", (size[0] * 2 + 8, size[1]), (0, 0, 0, 0))
    sheet.paste(live.crop(box).resize(size, Image.LANCZOS), (0, 0))
    sheet.paste(ruin.crop(box).resize(size, Image.LANCZOS), (size[0] + 8, 0))
    sheet.save(ART / f"ui_town_{key}@2x.webp", quality=92, method=6)
    print(key, size, "alive", [round(v) for v in a], "ruin", [round(v) for v in b])


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    what = sys.argv[1]
    OUT.mkdir(parents=True, exist_ok=True)
    if what == "bring":
        for job in sys.argv[2:]:
            key, _, seed = job.rpartition(":")
            bring(key, int(seed))
        return
    c = comfy()
    from qwen_batch import RGBA_CLOSE, RGBA_OPEN
    for job in sys.argv[2:]:
        t = time.time()
        key, _, seed = job.rpartition(":")
        seed = int(seed)
        if what == "ground":
            key, data = "ground", c.generate(GROUND, [], (2560, 1440), seed, 30)
        elif what == "house":
            data = c.generate(f"{RGBA_OPEN} {HOUSES[key]}{HOUSE.replace(SIGN, '') if key in PLAIN else HOUSE} {RGBA_CLOSE}", [], (1024, 1024), seed, 30)
        elif what == "folk":
            data = c.generate(f"{RGBA_OPEN} {FOLK[key]}{FOLK_LOOK} {RGBA_CLOSE}", [], (768, 1024), seed, 30)
        elif what == "ruin":
            data = c.generate(ruin_words(key), [c.upload(f"town_{key}.png", on_white(OUT / f"{key}_9101.png"))], None, seed, 30)
            key += "_ruin"
        (OUT / f"{key}_{seed}.png").write_bytes(data)
        print(key, seed, round(time.time() - t), "s", flush=True)


if __name__ == "__main__":
    main()
