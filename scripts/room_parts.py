#!/usr/bin/env python3
"""Rooms built from parts (the designer's idea, 2026-12-01: "add some more visual parts, like moving parts. Paralax
also would be nice ... Have huuuge library not of just images, but various assets ... some maps could be built from
parts"). Each part is its own paper cut-out made on the PC (ComfyUI + Qwen-Image 2.1, like scripts/redo_art.py),
transparent except the sky, made at 2x its size in the game (scripts/prepare_art.py keeps `scene_*` at that size).
A room lists its parts in src/data/world.ts (`scene`); the Unity room slides them as the hero walks and moves some.

Tries: art/redo/scene/<key>/<key>_s<seed>.png. Picking: `pick <key>:<seed> [<as key>]` copies a try to
art/raw/<key>.png (or to another key, for a second cloud from the same part), then prepare_art and unity_art.

  python scripts/room_parts.py scene_mill_wheel scene_mill_house --seeds 3
  python scripts/room_parts.py --all --seeds 2
  python scripts/room_parts.py sheet scene_mill_wheel [...]
  python scripts/room_parts.py pick scene_mill_wheel:9001 scene_cloud:9002:scene_cloud_2
  python scripts/room_parts.py sky [scene_road_sky]
  python scripts/room_parts.py meadow [scene_forest_floor]
  python scripts/room_parts.py trail [scene_trail_back]
  python scripts/room_parts.py pave [scene_town_paving]
"""
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import redo_art  # noqa: E402
from qwen_batch import RGBA_CLOSE, RGBA_OPEN, Comfy  # noqa: E402

ROOT = redo_art.ROOT
TRIES = redo_art.REDO / "scene"
FIRST_SEED = 9300
# The look (his ratings, 2026-12-01: the flat paper look won; his worry: fine detail reads as AI): the game's flat
# paper-cut look, calm. Old Mill Road's first parts (seeds 9000-9202) were made in the trials' "deep_colour" look.
# No reference picture: with one (a whole room), every wide layer came out as the whole scene again (seeds 9000-9002).
STYLE = ("Made as one cut-out piece of a layered paper-cut diorama: cut from matte coloured card paper, built from a few "
         "stacked flat paper pieces with small soft shadows between them, flat colours with a fine paper grain, clean "
         "cut edges, no outlines, big simple shapes with very few small details, nothing photographic. A soft, muted "
         "palette and gentle daylight. Flat side-on view at eye level. No characters, no people, no animals, no text.")
DEEP_STYLE = ("Made as one cut-out piece of a deep layered paper diorama in rich but natural colours (never neon): cut from matte "
              "coloured card paper, built from a few stacked paper pieces with soft shadows between them, flat colours with a "
              "fine paper grain, clean cut edges, no outlines, big simple shapes. Side-on view at eye level. No characters, no "
              "people, no animals, no text.")
BAND = "It runs across the whole width of the image and out of both side edges, with a flat straight bottom edge."

# The town fronts' common ending (2026-12-02 redo).
TOWN_FRONT = (" Seen straight from the front, flat 2D like a picture-book collage: big flat paper pieces, not a 3D model. It "
              "stands straight on its flat bottom edge with nothing around its foot: no grass, no bushes, no flowers, no "
              "path, no ground. Centred, the whole front visible with empty margin around it.")
# Gemini's third check (2026-12-02): the narrow fronts came with lumpy boulders piled at their corners.
NO_ROCKS = " No rocks, stones or boulders at its foot or corners."
# Try 3's walls (2026-12-02): stone came out as hundreds of small painted bricks, the AI look.
FLAT_WALLS = (" Plain smooth walls in flat colour: no small bricks, no mortar lines, no stone texture, at most a few very "
              "big stones at the corners and around the door. Every piece flat, no shading, no 3D.")

# key: (size at 2x, subject, transparent)
PARTS = {
    "scene_mill_sky": ((2816, 1440), (
        "A clear sky for a paper diorama: one smooth sheet of card paper, a deep summer blue at the top fading to a pale "
        "warm blue at the bottom, a fine paper grain. Nothing else at all: no clouds, no hills, no sun, no birds."), False),
    "scene_cloud": ((1536, 768), (
        "One fluffy cream-white cloud cut from card paper in three stacked layers, a flat bottom, a soft shadow between "
        "the layers. Centred, the whole cloud visible with empty margin around it."), True),
    "scene_mill_far": ((2816, 768), (
        "A long low range of far mountains cut from card paper in three stacked layers, the farthest palest and bluest, "
        "the nearest a soft blue-green. " + BAND + " Nothing above the mountain tops."), True),
    "scene_mill_hills": ((2816, 896), (
        "Rolling hills in the middle distance covered with cut-paper trees: round leafy trees and pointed pines in "
        "muted olive, sage, moss and deep teal greens (no bright or neon green), in two stacked layers, the back one "
        "paler and bluer. " + BAND + " Nothing above the tree tops."), True),
    "scene_mill_house": ((1280, 1280), (
        "A small old stone watermill house with a steep brown slate roof and a little chimney, seen from the front, the "
        "stone walls in warm greys and browns, a wooden door and one small window. On its right wall a round dark "
        "wooden axle hub sticks out, with no water wheel on it: the wheel is missing. Grass at its foot, a flat bottom "
        "edge. Centred, the whole house visible with empty margin around it."), True),
    "scene_mill_wheel": ((1024, 1024), (
        "A big wooden water wheel seen exactly from the side: a perfect circle, centred in the image, a round hub in the "
        "exact centre, eight straight spokes and flat paddle boards all around the rim, dark wet brown wood. The whole "
        "wheel visible with empty margin around it. Nothing else: no water, no wall."), True),
    "scene_mill_wall": ((2816, 640), (
        "A low dry-stone wall of grey and brown stones running across, with a narrow blue stream passing under a small "
        "arched stone footbridge near the left, tufts of grass and small wild flowers along the wall's foot. " + BAND +
        " Nothing above the wall."), True),
    "scene_mill_road": ((2816, 640), (
        "The ground of a side-on stage: a wide country dirt road seen from slightly above, its flat sandy surface "
        "stretching from left to right and filling the image down to the bottom edge, two worn wheel ruts running "
        "along it, small stones, pebbles and a few grass tufts on it; along its far edge a strip of short grass and "
        "small yellow flowers. Not a cross-section: no layers of soil. " + BAND + " Nothing above the grass."), True),
    "scene_near_ferns": ((1536, 1024), (
        "A cluster of big fern fronds and broad leaves seen very close, cut from dark green and almost black card paper, "
        "nearly a silhouette with only a little deep green on the edges, growing up from the bottom edge of the image "
        "and leaning to the right. Nothing above or around it."), True),
    "scene_near_tree": ((1024, 2048), (
        "A big old tree trunk seen very close, cut from dark brown and almost black card paper, nearly a silhouette, "
        "standing from the bottom edge to the top edge of the image, a thick branch with a clump of dark leaves "
        "reaching right near the top, roots spreading at its foot. Nothing else."), True),
    "scene_grass_tuft": ((1024, 768), (
        "One tuft of tall grass blades cut from green card paper in two shades, with two small yellow wild flowers on "
        "thin stems, growing up from a flat bottom edge. Centred, the whole tuft visible with empty margin around it."),
        True),
    # The road kit (chapter 1 first, his call 2026-12-01), in the flat calm look.
    "scene_road_far": ((2816, 768), (
        "A long low range of soft rounded far hills cut from card paper in three stacked layers, the farthest palest "
        "(a pale grey-blue), the nearest a soft muted sage green, gentle round tops. " + BAND + " Nothing above the "
        "hill tops."), True),
    "scene_road_ground": ((2816, 768), (
        "The ground of a side-on paper stage: a wide flat band of pale sandy beige card paper (a dirt road) filling the "
        "image down to the bottom edge, with two slightly lighter long paper strips along it for worn wheel tracks and a "
        "few small flat grey paper pebbles; along its top edge a wavy strip of soft moss-green card paper for the grass "
        "verge, with a few small cut grass blades. Not a cross-section, no layers of soil. " + BAND), True),
    "scene_road_hedge": ((2816, 512), (
        "A long low hedge of rounded clipped bushes cut from muted olive and sage green card paper in two stacked layers, "
        "the back layer a little paler, soft rounded tops. " + BAND + " Nothing above the hedge."), True),
    "scene_road_bush": ((1024, 768), (
        "One round leafy bush cut from muted olive and moss green card paper in three stacked layers, a flat bottom edge. "
        "Centred, the whole bush visible with empty margin around it."), True),
    "scene_road_rocks": ((1024, 640), (
        "Two smooth rounded grey boulders side by side, cut from warm grey card paper in two shades with a soft shadow "
        "between them, a flat bottom edge. Centred, the whole group visible with empty margin around it."), True),
    "scene_road_tree": ((1280, 1536), (
        "One big round leafy oak tree cut from card paper: a thick brown trunk with two short branches and a big round "
        "crown made of a few stacked rounded paper pieces in muted olive and moss green. A flat bottom edge at the trunk's "
        "foot. Centred, the whole tree visible with empty margin around it."), True),
    "scene_road_cart": ((1536, 1024), (
        "An old wooden farm cart tipped over on its side by the road: its box of plain brown planks lying tilted, one "
        "wooden wheel still on its axle pointing up, the other wheel lying flat on the ground beside it, two burlap sacks "
        "and a small crate spilled in front. Seen from the side, flat 2D like a picture-book collage: every plank, spoke and "
        "sack is its own flat paper piece, not a 3D model. A flat bottom edge. Centred, the whole cart visible with "
        "empty margin around it."), True),
    "scene_gate_house": ((2048, 1536), (
        "The gate of a small walled town: a square grey stone gatehouse with flat battlements on top, a big round-arched "
        "wooden double door in the middle of it, two long faded red banners hanging on either side of the arch, a short "
        "stretch of crenellated stone wall on its left, and behind the wall two cottages with steep red tiled roofs and "
        "a chimney peeking over. Grass at its foot, a flat bottom edge. Seen straight from the front, flat 2D like a "
        "picture-book collage: every stone, roof tile and plank is its own flat paper piece, not a 3D model. Centred, "
        "the whole gatehouse visible with empty margin around it."), True),
    "scene_mill_house_2": ((1280, 1280), (
        "A small old watermill house: plain walls of warm grey stone made of a few big flat paper pieces, a steep brown "
        "roof, a little chimney, a wooden door and one small window. On its right wall a round dark wooden axle hub "
        "sticks out, with no water wheel on it. A flat bottom edge. Seen straight from the front, flat 2D like a "
        "picture-book collage: the walls built from big flat paper stones in warm greys, the roof from overlapping paper "
        "strips, not a 3D model. Centred, the whole house visible with empty margin around it."), True),
    "scene_mill_wall_2": ((2816, 640), (
        "A low stone wall made of big flat rounded grey paper stones running across, with a narrow blue paper stream "
        "passing under a small arched stone footbridge near the left, a few tufts of grass along the wall's foot. "
        + BAND + " Nothing above the wall."), True),
    # The forest kit (chapter 1 step 2, 2026-12-02): Thornwood's 8 rooms. The same pieces in every room; the deep
    # rooms darken them with a tint (`ScenePart.tint`) instead of having their own.
    "scene_forest_far": ((2816, 768), (
        "A long band of far-away forest: rows of small pointed pine tops and small round tree tops cut from card paper "
        "in three stacked layers, the farthest palest (a pale grey-green), the nearest a soft muted sage green. " + BAND +
        " Nothing above the tree tops."), True),
    "scene_forest_mid": ((2816, 1024), (
        "A long band of forest in the middle distance: tall pointed pine trees and round leafy trees side by side, their "
        "straight brown trunks showing at their feet, cut from muted olive, moss and deep teal green card paper in two "
        "stacked layers, the back layer paler. " + BAND + " Nothing above the tree tops."), True),
    "scene_forest_ground": ((2816, 768), (
        "The ground of a side-on paper stage: a wide flat band of warm ochre-brown card paper (a forest dirt path) "
        "filling the image down to the bottom edge, with a few slightly lighter long paper strips along it, a few small "
        "flat grey paper pebbles and a few fallen leaves; along its top edge a wavy strip of moss-green card paper with a "
        "few small cut grass blades. Not a cross-section, no layers of soil. " + BAND), True),
    "scene_forest_pine": ((1024, 1792), (
        "One tall pine tree cut from card paper: a straight brown trunk and a pointed crown of five stacked zigzag paper "
        "layers in muted deep teal and moss green. A flat bottom edge at the trunk's foot. Centred, the whole tree "
        "visible with empty margin around it."), True),
    "scene_forest_oak": ((1280, 1792), (
        "One big old forest tree cut from card paper: a thick dark brown trunk with a slight twist, roots spreading at "
        "its foot, two thick branches and a big rounded crown of a few stacked rounded paper pieces in deep moss and "
        "olive green. A flat bottom edge at the roots. Centred, the whole tree visible with empty margin around it."),
        True),
    "scene_camp_tent": ((1536, 1024), (
        "A hunters' lean-to shelter in a forest camp: five long straight wooden poles leaning against a crossbar on two "
        "forked posts, a worn brown hide stretched over them, a rolled blanket inside. Seen from the side, flat 2D like a "
        "picture-book collage: every pole and the hide are their own flat paper pieces, not a 3D model. A flat bottom "
        "edge. Centred, the whole shelter visible with empty margin around it."), True),
    "scene_camp_firering": ((1024, 512), (
        "A ring of round grey stones around a small heap of grey ash and two charred sticks, no fire, seen from the side "
        "and a little from above. Flat 2D: every stone is its own flat paper piece. A flat bottom edge. Centred, the "
        "whole ring visible with empty margin around it."), True),
    "scene_forest_log": ((1536, 640), (
        "A fallen tree trunk lying on its side, horizontal, cut from brown card paper with its bark in two shades, a "
        "round cut end showing pale rings on the left, three long deep scratch grooves running across its side, a little "
        "moss on top. A flat bottom edge. Centred, the whole log visible with empty margin around it."), True),
    "scene_fallen_oak": ((2048, 1024), (
        "A huge old oak tree lying fallen on the ground, horizontal: a thick brown trunk, its torn-up root plate on the "
        "right with roots spreading out like a fan, a few broken branches with small clumps of leaves on the left, a "
        "little moss along its top. Seen from the side, flat 2D like a picture-book collage: big flat paper pieces, not "
        "a 3D model. A flat bottom edge. Centred, the whole tree visible with empty margin around it."), True),
    "scene_forest_stump": ((1024, 768), (
        "A wide tree stump with a flat freshly cut pale top showing rings, brown bark, short roots at its foot, a "
        "woodcutter's axe stuck in its top with the handle leaning up. A flat bottom edge. Centred, the whole stump "
        "visible with empty margin around it."), True),
    # Seeds 9400-9401 grew grass blades out of it: the shoots are spelled out as twigs with round leaves.
    "scene_stump_sprout": ((1024, 1024), (
        "A wide tree stump with a flat cut top, brown bark and short roots. Out of its top grow four thin young brown "
        "twigs, each as tall as the stump, each with a few small round green leaves along it, like a new little tree "
        "starting. A flat bottom edge. Centred, the whole stump visible with empty margin around it."), True),
    "scene_wood_pile": ((1536, 1024), (
        "A woodcutter's sawhorse of crossed wooden beams with a long log lying on it, and a small stack of cut logs with "
        "round pale ends beside it on the right. Seen from the side, flat 2D: every beam and log is its own flat paper "
        "piece. A flat bottom edge. Centred, the whole group visible with empty margin around it."), True),
    # Seed 9400 came out as a few thin wires: asked for a solid mass now.
    "scene_bramble_band": ((2816, 640), (
        "A long low dense bramble thicket: a solid mass of dark green leaves cut from deep green card paper in two "
        "stacked layers, with dark brown thorny stems curling out of its bumpy top. " + BAND + " Nothing above the "
        "brambles."), True),
    "scene_bramble_den": ((1536, 1280), (
        "A big rounded thicket of bramble and leafy bushes shaped like a low dome, cut from muted olive and deep green "
        "card paper in stacked layers, with dark thorny stems curling over it. A flat bottom edge. Centred, the whole "
        "thicket visible with empty margin around it."), True),
    "scene_bandit_crates": ((1024, 768), (
        "Three plain wooden crates of brown planks stacked two below and one on top, and a small barrel beside them. "
        "Flat 2D: every plank is its own flat paper piece. A flat bottom edge. Centred, the whole group visible with "
        "empty margin around it."), True),
    "scene_bandit_tent": ((1280, 1024), (
        "A small patched canvas tent of faded beige and brown cloth, its front flap open and dark inside, a wooden pole "
        "at its front, guy ropes pegged to the ground. Seen from the side, flat 2D like a picture-book collage. A flat "
        "bottom edge. Centred, the whole tent visible with empty margin around it."), True),
    # Seed 9400 was a square block of thin vines: asked for a mound of a few big layers now.
    "scene_briar_wall": ((2048, 1536), (
        "A huge mound of thorns as tall as a house, shaped like a big rounded hill that slopes down to the ground at "
        "both ends, built from a few big stacked layers of dark brown and almost black card paper cut into thick "
        "curling thorny vines with big sharp thorns. A big round dark tunnel opening at its foot, a little right of "
        "the middle, tall enough for a person to walk into. A flat bottom edge. Centred, the whole mound visible with "
        "empty margin around it."), True),
    "scene_hollow_roots": ((2048, 1536), (
        "A great arch of gnarled dark grey roots and twisted thorny branches rising out of the ground and curling over "
        "into a ring, like the walls of a hollow, a faint green glow in the dark gaps between the roots. Flat 2D: big "
        "flat paper roots. A flat bottom edge. Centred, the whole arch visible with empty margin around it."), True),
    "scene_glow_mushrooms": ((1024, 640), (
        "A small cluster of five mushrooms of different sizes with pale stems and softly glowing pale teal caps, growing "
        "from a little mound of moss. A flat bottom edge. Centred, the whole cluster visible with empty margin around "
        "it."), True),
    # The town kit (chapter 1 step 3, 2026-12-02): Brindlemoor and Spire Foot, in the calm look of the road's town gate
    # (plain plaster and big stones, no timber lattices: fine detail is where AI shows, his worry 2026-12-01).
    "scene_town_peaks": ((2816, 768), (
        "A long range of far snowy mountains cut from card paper in three stacked layers: pale grey-blue peaks with "
        "simple white snow caps, the nearest layer a soft muted blue-green. " + BAND + " Nothing above the peaks."), True),
    "scene_town_wall": ((2816, 640), (
        "A long town wall of pale grey stone with square battlements along its top, built from big flat rectangular "
        "paper stones in two soft greys, a strip of grass at its foot. " + BAND + " Nothing above the battlements."), True),
    "scene_town_gate": ((1280, 1536), (
        "A square town gate tower of pale grey plastered stone with square battlements on top and a big round-arched "
        "wooden double door at its foot, framed by big pale stones, one long faded blue banner hanging beside the arch. "
        "Seen straight from the front, flat 2D like a picture-book collage: big flat paper pieces, not a 3D model. A "
        "flat bottom edge. Centred, the whole tower visible with empty margin around it."), True),
    "scene_town_arch": ((1280, 1280), (
        "A wide open round stone archway through a short stretch of pale grey town wall with battlements: through the "
        "arch a narrow cobbled lane with a few steps climbs away into soft blue shade. Seen straight from the front, flat "
        "2D like a picture-book collage: big flat paper stones, not a 3D model. A flat bottom edge. Centred, the whole "
        "archway visible with empty margin around it."), True),
    "scene_spire_far": ((768, 2048), (
        "A very tall slender round stone tower far away: pale grey stone, a few tiny arrow-slit windows, a steep "
        "pointed dark slate-blue roof on top with a small blue pennant, a little wider at its foot. Seen from the side, "
        "flat 2D like a picture-book collage. A flat bottom edge. Centred, the whole tower visible with empty margin "
        "around it."), True),
    # Seeds 9500 stood the houses on little grass islands: asked for a bare foot now.
    "scene_town_cottage": ((1280, 1280), (
        "A small cottage with plain walls of smooth cream plaster, a steep red tiled roof, a chimney, one wooden door "
        "and one small window with green shutters. Seen straight from the front, flat 2D like a picture-book collage: "
        "big flat paper pieces, not a 3D model. It stands straight on its flat bottom edge with nothing around its foot: no grass, no bushes, no flowers, no path, no ground. A flat bottom edge. Centred, the whole cottage visible with empty margin "
        "around it."), True),
    "scene_town_house_tall": ((1024, 1536), (
        "A narrow two-storey town house: the ground floor of big flat grey stones, the upper floor of smooth cream "
        "plaster, a steep dark slate-blue roof with a chimney, a wooden door and two small windows. Seen straight from "
        "the front, flat 2D like a picture-book collage: big flat paper pieces, not a 3D model. It stands straight on its flat bottom edge with nothing around its foot: no grass, no bushes, no flowers, no path, no ground. A flat bottom edge. "
        "Centred, the whole house visible with empty margin around it."), True),
    "scene_town_inn": ((1792, 1536), (
        "A wide two-storey village inn with plain walls of smooth cream plaster, a big steep red tiled roof with two "
        "chimneys, a wide round-arched wooden door, three small windows with warm light inside, and a round wooden sign "
        "hanging from an iron bracket showing a painted mug (no letters). Seen straight from the front, flat 2D like a "
        "picture-book collage: big flat paper pieces, not a 3D model. It stands straight on its flat bottom edge with nothing around its foot: no grass, no bushes, no flowers, no path, no ground. A flat bottom edge. Centred, the whole inn visible "
        "with empty margin around it."), True),
    "scene_town_stall": ((1536, 1024), (
        "A small market stall: a striped awning of red and cream cloth on four wooden posts, under it a plain wooden "
        "counter with a few baskets of red apples and loaves of bread, two crates at its foot. Seen straight from the "
        "front, flat 2D like a picture-book collage: big flat paper pieces, not a 3D model. A flat bottom edge. Centred, "
        "the whole stall visible with empty margin around it."), True),
    "scene_town_forge": ((1536, 1280), (
        "A village smithy: an open-fronted workshop with a dark slate roof on two thick wooden posts, a stone hearth with "
        "a warm orange glow inside at the back and a stone chimney rising above the roof, a black anvil on a wooden block "
        "in front. Seen straight from the front, flat 2D like a picture-book collage: big flat paper pieces, not a 3D "
        "model. A flat bottom edge. Centred, the whole smithy visible with empty margin around it."), True),
    "scene_town_guild": ((1792, 1536), (
        "A sturdy two-storey guild hall of big flat pale grey stones, a steep dark slate roof, a wide round-arched wooden "
        "double door, a long green banner with a simple gold star hanging beside the door, and a wooden notice board "
        "with a few blank paper notes pinned to it beside the door. Seen straight from the front, flat 2D like a "
        "picture-book collage: big flat paper pieces, not a 3D model. It stands straight on its flat bottom edge with nothing around its foot: no grass, no bushes, no flowers, no path, no ground. A flat bottom edge. Centred, the whole hall "
        "visible with empty margin around it."), True),
    "scene_town_lamp": ((512, 1536), (
        "One tall black iron street lamp post with a small glass lantern on top glowing a warm yellow, a simple curl "
        "under the lantern, a flat square base. A flat bottom edge. Centred, the whole lamp visible with empty margin "
        "around it."), True),
    "scene_town_cart": ((1536, 1024), (
        "A mended wooden two-wheeled cart standing upright and empty, its plain brown plank box level, two big wooden "
        "wheels, its two long shafts resting on the ground in front, one new pale plank among the old dark ones. Seen "
        "from the side, flat 2D like a picture-book collage: big flat paper pieces, not a 3D model. No horse. A flat "
        "bottom edge. Centred, the whole cart visible with empty margin around it."), True),
    "scene_town_ground": ((2816, 768), (
        "The ground of a side-on paper stage: a wide town square paved with big flat irregular flagstones cut from pale "
        "grey and soft beige card paper, close in tone, thin darker gaps between them, filling the image down to the "
        "bottom edge. Not a cross-section, no layers of soil. " + BAND), True),
    # Seed 9500 drew a whole squat tower: asked for only its foot, running out of the top.
    "scene_spire_base": ((1536, 2048), (
        "A close view of the lower part of a giant round tower, so tall that only its foot fits in the picture: its "
        "round wall of big flat pale grey stones fills the whole image from the bottom edge up and runs out of the top "
        "edge, no roof and no battlements in view. At its foot in the middle a big round-arched wooden door with dark "
        "iron bands, four wide stone steps up to it, a lantern on each side of the door, a long blue banner with a "
        "simple gold star hanging above the door. Seen straight from the front, flat 2D like a picture-book collage: "
        "big flat paper pieces, not a 3D model. Nothing around its foot: no grass, no bushes. A flat bottom edge."), True),
    # The town redone (his "looks kinda weird", 2026-12-02): the first town pieces were dollhouses, smaller than the
    # people standing in front of them, with doors shorter than the hero. These are fronts at the people's size: big
    # doors (the hero is ~180 px of the 720 room), chunky storybook proportions, warmer stone.
    "scene_town_shop_front": ((1536, 1536), (
        "The front of a small village shop seen straight on, with chunky storybook proportions: warm cream plaster "
        "walls, a steep red tiled roof with one small window in it, a big wooden door on the left whose top reaches "
        "halfway up the front wall, and on the right a wide open shop window with a plain wooden counter under a red "
        "and cream striped cloth awning, a few baskets of red apples and loaves of bread on the counter." + TOWN_FRONT),
        True),
    "scene_town_guild_front": ((1536, 1536), (
        "The front of a sturdy guild hall seen straight on, with chunky storybook proportions: walls of big warm grey "
        "stones, a steep dark slate roof, a very big round-arched wooden double door in the middle whose top reaches "
        "halfway up the front wall, a long green banner with a simple gold star hanging left of the door, a wooden "
        "notice board with a few blank paper notes on the wall right of the door." + TOWN_FRONT), True),
    # Seeds 9520-9522 sat a house on a wider stone wall: one straight block now.
    "scene_town_inn_front": ((1536, 1792), (
        "The front of a wide two-storey village inn seen straight on, one straight-sided block the same width from the "
        "ground to the roof, with chunky storybook proportions: smooth cream plaster walls, a big steep red tiled roof "
        "with a chimney, a very big round-arched wooden door in the middle whose top reaches a third of the way up the "
        "front, two windows with warm yellow light on each floor, a round wooden sign showing a painted mug hanging from "
        "an iron bracket beside the door (no letters)." + TOWN_FRONT), True),
    # Wide fronts don't fit: at the people's size the shop, guild hall and inn get about 600 px between the two
    # gates, so each is a tall narrow front, only about twice as wide as its big door.
    "scene_town_shop_narrow": ((1024, 1792), (
        "The tall narrow front of a small village shop seen straight on, only about twice as wide as its door, with "
        "chunky storybook proportions: warm cream plaster walls, a steep red tiled roof, a big wooden door whose top "
        "reaches halfway up the front wall, beside it a small open shop window with a plain wooden counter under a short "
        "red and cream striped cloth awning, a basket of red apples and a few loaves on the counter." + TOWN_FRONT), True),
    "scene_town_guild_narrow": ((1024, 1792), (
        "The tall narrow front of a sturdy guild house seen straight on, only about twice as wide as its door, with "
        "chunky storybook proportions: walls of big warm grey stones, a steep dark slate roof with a small round window "
        "in the gable, a very big round-arched wooden double door whose top reaches halfway up the front wall, a long "
        "green banner with a simple gold star hanging above the door, a small wooden notice board with a few blank paper "
        "notes beside the door." + TOWN_FRONT), True),
    "scene_town_inn_narrow": ((1024, 1792), (
        "The tall narrow front of a two-storey village inn seen straight on, only about twice as wide as its door, one "
        "straight-sided block, with chunky storybook proportions: smooth cream plaster walls, a steep red tiled roof with "
        "a chimney, a big round-arched wooden door whose top reaches a third of the way up the front, one window with "
        "warm yellow light above the door, a round wooden sign showing a painted mug hanging from an iron bracket beside "
        "the door (no letters)." + TOWN_FRONT), True),
    "scene_town_house_front": ((1280, 1792), (
        "The front of a narrow two-storey town house seen straight on, with chunky storybook proportions: smooth cream "
        "plaster walls, a steep teal-blue slate roof with a chimney, a big wooden door whose top reaches a third of the "
        "way up the front, two windows with blue shutters." + TOWN_FRONT), True),
    "scene_town_gate_tall": ((1536, 1792), (
        "A tall square town gate tower seen straight on, with chunky storybook proportions: big warm grey stones, "
        "square battlements on top, a very big round-arched doorway with a closed wooden double door, the doorway's top "
        "reaching more than halfway up the tower, a short stretch of town wall with battlements on each side, one long "
        "blue banner hanging beside the doorway." + TOWN_FRONT), True),
    "scene_town_arch_tall": ((1536, 1792), (
        "A tall open stone archway in a town wall seen straight on, with chunky storybook proportions: big warm grey "
        "stones, square battlements on top, a very big round-arched opening that fills most of its height; through the "
        "opening a narrow cobbled lane with a few steps climbs away between walls into soft blue shade." + TOWN_FRONT),
        True),
    "scene_spire_door": ((1792, 2048), (
        "The foot of a giant magical tower seen straight on, so tall that it runs out of the top edge of the image: walls "
        "of big smooth slate-blue stones with pale cream bands of trim, two thick buttresses, a very big round-arched "
        "doorway in the middle with a heavy dark wooden double door banded in gold, the doorway's top reaching a third "
        "of the way up the image, five wide pale stone steps up to it, a lantern with a warm glow on each side, a long "
        "deep blue banner with a gold star above the door. Seen straight from the front, flat 2D like a picture-book "
        "collage: big flat paper pieces, not a 3D model. Nothing around its foot: no grass, no bushes. A flat bottom "
        "edge."), True),
    # Try 3 (his "still off", 2026-12-02; Gemini's read of both tries next to the road and forest he approved): tiny
    # painted bricks everywhere (the AI look), a deep alley in the arch, a shop at an angle, a loud blue tower. Now plain
    # flat walls with only a few big stones, every front straight on, muted colours, sizes between try 1 and 2 (doors a
    # little under the people's height, set back behind the road's grass edge), gaps between the buildings.
    "scene_town_wall_low": ((2816, 512), (
        "A long low town wall of pale warm grey stone: one plain smooth flat band with a simple flat capping strip along "
        "its top and only a few very big faint stone joints. No battlements, no towers, no grass, no plants. " + BAND +
        " Nothing above the wall."), True),
    "scene_spire_far_flat": ((768, 2048), (
        "A very tall slender round tower far away: straight sides of plain smooth pale warm grey stone, a flat top with "
        "a few small square battlements, a few tiny dark windows, one thin muted indigo banner hanging near the top." +
        FLAT_WALLS + " Seen from the side, flat 2D like a picture-book collage. A flat bottom edge. Centred, the whole "
        "tower visible with empty margin around it."), True),
    # Seeds 9600-9601 of the arch, gate, shop, guild and inn came out squat (wider than tall): at the people's size
    # they did not fit one screen. Tall narrow fronts from seed 9602.
    "scene_town_arch_flat": ((1024, 1792), (
        "A tall narrow square stone gatehouse tower, taller than it is wide and only a little wider than its opening, "
        "no wall on its sides: plain smooth pale warm grey walls, a flat top with a few square battlements, at its foot a big round-arched opening filled with flat dark slate-blue shadow (nothing seen "
        "through it), a ring of a few big pale stones around the arch." + FLAT_WALLS + TOWN_FRONT), True),
    "scene_town_shop_flat": ((1024, 1792), (
        "The tall narrow front of a two-storey village shop, taller than it is wide: plain smooth oatmeal plaster walls, "
        "a simple steep dusty terracotta roof as one flat paper shape with a few long tile lines, one small window "
        "upstairs, on the ground floor a plain brown wooden door and beside it a small shop window with a plain "
        "wooden counter under a short muted red and cream striped awning, nothing on the counter." + FLAT_WALLS +
        TOWN_FRONT), True),
    "scene_town_guild_flat": ((1024, 1792), (
        "The tall narrow front of a sturdy three-storey guild hall, much taller than it is wide: plain smooth warm grey stone walls, a steep dark slate-grey gabled "
        "roof as one flat paper shape, a round-arched brown wooden double door, one long flat muted green banner with a "
        "simple gold star above the door, a small notice board with three blank paper notes beside the door." +
        FLAT_WALLS + TOWN_FRONT), True),
    "scene_town_inn_flat": ((1024, 1792), (
        "The tall narrow front of a two-storey village inn, taller than it is wide: plain smooth warm tan plaster walls, a steep dusty terracotta roof as one flat paper "
        "shape with one chimney, two small dark windows upstairs, a plain round-arched wooden door, a round wooden sign "
        "with a simple mug shape hanging from a bracket on the wall beside the door (no letters)." + FLAT_WALLS +
        TOWN_FRONT), True),
    "scene_town_gate_flat": ((1024, 1792), (
        "A tall narrow square stone gate tower, taller than it is wide and only a little wider than its door, no wall "
        "on its sides: plain smooth pale warm grey walls, a flat top with a few square "
        "battlements, a big round-arched closed brown wooden double door, a ring of a few big pale stones around the "
        "arch, one muted slate-blue pennant hanging beside the door." + FLAT_WALLS + TOWN_FRONT), True),
    # Gemini's check of try 3 (6/10): doors half the people's height again (the fronts drew small doors under a full
    # upper floor) and five buildings crammed in a row. So four narrow fronts with big doors (the arch is gone: the way
    # to the Spire is a lane through a gap in the wall) and an open gateway instead of a shut door. No rocks from 9613.
    "scene_town_shop_slim": ((1024, 1792), (
        "The narrow front of a small one-storey village shop, only about twice as wide as its door: a big plain brown "
        "wooden door whose top reaches halfway up the front wall, beside it a small shop window with a plain wooden "
        "counter under a short muted red and cream striped awning, nothing on the counter, plain smooth oatmeal plaster "
        "walls, a steep dusty terracotta roof as one flat paper shape." + NO_ROCKS + FLAT_WALLS + TOWN_FRONT), True),
    "scene_town_guild_slim": ((1024, 1792), (
        "The narrow front of a tall sturdy guild hall, only about twice as wide as its door: a big round-arched brown "
        "wooden double door whose top reaches a third of the way up the front, plain smooth warm grey stone walls, a "
        "steep dark slate-grey roof as one flat paper shape, one long muted green banner with a simple gold star above "
        "the door, a small notice board with three blank paper notes beside the door." + NO_ROCKS + FLAT_WALLS + TOWN_FRONT), True),
    "scene_town_inn_slim": ((1024, 1792), (
        "The narrow front of a two-storey village inn, only about twice as wide as its door: a big plain round-arched "
        "wooden door whose top reaches a third of the way up the front, two small dark windows upstairs, plain smooth "
        "warm tan plaster walls, a steep dusty terracotta roof as one flat paper shape with one chimney, a round wooden "
        "sign with a simple mug shape hanging from a bracket beside the door (no letters)." + NO_ROCKS + FLAT_WALLS + TOWN_FRONT),
        True),
    "scene_town_gate_slim": ((1024, 1792), (
        "A narrow square stone gate tower, only a little wider than its gateway, no wall on its sides: a big open "
        "round-arched gateway whose top reaches more than halfway up the tower, through it only flat pale blue-grey mist "
        "(no road, no alley, nothing else seen through it), a ring of a few big pale stones around the arch, plain "
        "smooth pale warm grey walls, a flat top with a few square battlements, one muted slate-blue pennant beside the "
        "gateway." + NO_ROCKS + FLAT_WALLS + TOWN_FRONT), True),
    "scene_town_coach_post": ((768, 1024), (
        "A wooden coach-stop signpost: one plain wooden post with a blank flat wooden board on top (no letters), a "
        "single wooden wagon wheel leaning against its foot, muted brown card. Seen from the side, flat 2D like a "
        "picture-book collage. A flat bottom edge. Centred, the whole post visible with empty margin around it."), True),
    # Seeds 9600-9601 were a blank tube: two stone bands and a window from seed 9602. Gemini: 9602 had rounded shading
    # and lumpy stones up its sides; flat colour and bare sides from seed 9604; straight bands, no rocks from 9607.
    "scene_spire_foot_flat": ((1792, 2048), (
        "The foot of a giant round magic tower seen straight on, so tall that it runs out of the top edge of the image: "
        "plain smooth pale warm grey stone, a tall round-arched dark wooden double door in the middle at the bottom, "
        "three wide flat pale steps up to it, one long muted indigo banner with a simple gold star hanging high above "
        "the door, two wide bands of big pale stone blocks circling the tower, one narrow window high up. Flat colours "
        "with no shading across the round wall, the bands straight and level, and nothing piled along its sides or at "
        "its foot: no rocks, no boulders, no lumps." + FLAT_WALLS + " Seen straight from the front, flat 2D like a picture-book collage: big flat paper "
        "pieces, not a 3D model. Nothing around its foot: no grass, no bushes, no ground. A flat bottom edge."), True),
    "scene_town_rooftops": ((1792, 1024), (
        "A cluster of three village rooftops close together seen straight on: steep roofs in dusty terracotta and "
        "slate grey as flat paper shapes, one chimney, the tops of plain cream walls under them, one round olive-green "
        "tree between two roofs; everything cut off by one straight flat bottom edge, as if hidden behind a wall. No "
        "doors. Centred, with empty margin above and at the sides."), True),
}

FOREST =[k for k in PARTS if k.startswith(("scene_forest_", "scene_camp_", "scene_fallen_", "scene_stump_",
                                             "scene_wood_", "scene_bramble_", "scene_bandit_", "scene_briar_",
                                             "scene_hollow_", "scene_glow_"))]
TOWN = [k for k in PARTS if k.startswith(("scene_town_", "scene_spire_"))]


# A small thing (a building, a cart) may take a room he loved as an example of the look; wide layers never do (they
# come out as the whole scene again).
REF_TEXT = ("Use <image1> only as an example of the paper-cut style, the palette and the light: draw only the one thing "
            "described, alone on a transparent background, none of the other things in <image1>.")
REFS = {
    "scene_gate_house": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
    "scene_road_cart": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
    "scene_mill_house_2": ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png",
    **{k: ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png" for k in (
        "scene_camp_tent", "scene_camp_firering", "scene_forest_log", "scene_fallen_oak", "scene_forest_stump",
        "scene_stump_sprout", "scene_wood_pile", "scene_bramble_den", "scene_bandit_crates", "scene_bandit_tent")},
    # The town's buildings and props: the same example as the road's town gate, so the town matches its gate.
    **{k: ROOT / "art" / "redo" / "_rate" / "rooms" / "bg_road_gate_flat_8002.png" for k in (
        "scene_town_gate", "scene_town_arch", "scene_spire_far", "scene_town_cottage", "scene_town_house_tall",
        "scene_town_inn", "scene_town_stall", "scene_town_forge", "scene_town_guild", "scene_town_lamp",
        "scene_town_cart", "scene_spire_base", "scene_town_shop_front", "scene_town_guild_front", "scene_town_inn_front",
        "scene_town_house_front", "scene_town_gate_tall", "scene_town_arch_tall", "scene_spire_door",
        "scene_town_shop_narrow", "scene_town_guild_narrow", "scene_town_inn_narrow", "scene_spire_far_flat",
        "scene_town_arch_flat", "scene_town_shop_flat", "scene_town_guild_flat", "scene_town_inn_flat",
        "scene_town_gate_flat", "scene_town_coach_post", "scene_spire_foot_flat", "scene_town_shop_slim",
        "scene_town_guild_slim", "scene_town_inn_slim", "scene_town_gate_slim")},
}


def prompt(key: str, ref: bool = False) -> str:
    size, subject, transparent = PARTS[key]
    text = f"{subject} {STYLE}" + (f" {REF_TEXT}" if ref else "")
    return f"{RGBA_OPEN} {text} {RGBA_CLOSE}" if transparent else text


def generate(keys: list[str], seeds: int, first: int, use_ref: bool = False) -> None:
    comfy = Comfy("http://127.0.0.1:8188")
    comfy.check()
    uploaded = {}
    for i in range(seeds):
        for key in keys:
            seed = first + i
            out = TRIES / key / f"{key}_s{seed}.png"
            if out.exists():
                continue
            out.parent.mkdir(parents=True, exist_ok=True)
            print(out.relative_to(ROOT), flush=True)
            ref = REFS.get(key) if use_ref else None
            refs = []
            if ref:
                if ref not in uploaded:
                    uploaded[ref] = comfy.upload(f"ref_{ref.stem}.png", ref.read_bytes())
                refs = [uploaded[ref]]
            try:
                out.write_bytes(comfy.generate(prompt(key, bool(ref)), refs, PARTS[key][0], seed, 30))
            except RuntimeError as e:
                print(f"  ComfyUI error: {e}", flush=True)


def sheet(keys: list[str], out: Path, height: int = 300) -> None:
    tries = [p for k in keys for p in sorted((TRIES / k).glob(f"{k}_s*.png"))]
    font = ImageFont.truetype("arial.ttf", 15)
    tiles = []
    for p in tries:
        im = Image.open(p).convert("RGBA")
        bg = Image.new("RGBA", im.size, (74, 78, 92, 255))
        bg.alpha_composite(im)
        s = height / im.height
        tiles.append((p.stem, bg.convert("RGB").resize((max(1, int(im.width * s)), height))))
    width, x, y, spots = 1800, 6, 6, []
    for name, t in tiles:
        if x + t.width > width:
            x, y = 6, y + height + 24
        spots.append((x, y))
        x += t.width + 6
    img = Image.new("RGB", (width, y + height + 30), (30, 28, 34))
    draw = ImageDraw.Draw(img)
    for (name, t), (x, y) in zip(tiles, spots):
        draw.text((x, y + 2), name.replace("scene_", ""), fill=(235, 228, 210), font=font)
        img.paste(t, (x, y + 20))
    img.save(out, quality=86)
    print(out, len(tiles))


def pick(picks: list[str]) -> None:
    keys = []
    for p in picks:
        key, seed, *alias = p.split(":")
        dest = alias[0] if alias else key
        shutil.copy(TRIES / key / f"{key}_s{seed}.png", redo_art.RAW / f"{dest}.png")
        keys.append(dest)
        print(f"{key}_s{seed} -> art/raw/{dest}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), *keys], check=True, cwd=ROOT)
    subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)


# Skies drawn here, not generated: one sheet of paper fading from `top` to `bottom` with a fine grain (a generated
# sky came out as a card on white paper, or deep blue). Colours from the flat paper rooms he loved.
SKIES = {
    "scene_road_sky": ((2816, 1440), (201, 213, 195), (236, 229, 201)),
    # Thornwood darkens as you go in: green dusk under the deep trees, then a blue night at the thorn wall (his loved
    # Briar Wall trial was a dark blue dusk) and in the Hollow.
    "scene_forest_sky_dusk": ((2816, 1440), (128, 152, 142), (214, 210, 172)),
    "scene_forest_sky_night": ((2816, 1440), (46, 60, 92), (122, 138, 152)),
}


def sky(key: str) -> None:
    import numpy as np
    (w, h), top, bottom = SKIES[key]
    t = np.linspace(0, 1, h)[:, None, None] ** 0.8
    rgb = np.array(top, float) * (1 - t) + np.array(bottom, float) * t
    rgb = np.repeat(rgb, w, axis=1)
    rng = np.random.default_rng(7)
    grain = rng.normal(0, 2.2, (h // 2, w // 2))
    grain = np.asarray(Image.fromarray(grain.astype(np.float32)).resize((w, h), Image.BILINEAR))
    fibres = np.asarray(Image.fromarray(rng.normal(0, 1.6, (h // 16, w)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = np.clip(rgb + (grain + fibres)[..., None], 0, 255).astype(np.uint8)
    Image.fromarray(rgb, "RGB").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


# Meadows drawn here too: one flat sheet of green paper with a gently rolling cut top, laid between the far hills and
# the road so no sky shows through (generated ground strips have an empty top). (size, top colour, bottom colour, waves)
MEADOWS = {
    "scene_road_meadow": ((2816, 420), (146, 165, 116), (156, 168, 110), ((0.9, 22), (2.3, 9))),
    # The forest floor behind the path: darker moss, smaller waves (the deep rooms tint it darker still).
    "scene_forest_floor": ((2816, 420), (108, 130, 92), (116, 128, 84), ((1.3, 14), (3.1, 6))),
}


def meadow(key: str) -> None:
    import numpy as np
    (w, h), top, bottom, waves = MEADOWS[key]
    x = np.linspace(0, 2 * np.pi, w)
    edge = 40 + sum(a * (1 + np.sin(f * x + i * 1.7)) for i, (f, a) in enumerate(waves))
    y = np.arange(h)[:, None]
    t = (np.linspace(0, 1, h)[:, None, None]) ** 0.9
    rgb = np.array(top, float) * (1 - t) + np.array(bottom, float) * t
    rgb = np.repeat(rgb, w, axis=1)
    rng = np.random.default_rng(11)
    grain = np.asarray(Image.fromarray(rng.normal(0, 2.0, (h // 2, w // 2)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = rgb + grain[..., None]
    below = y - edge[None, :]
    rgb = rgb * np.where((below >= 0) & (below < 5), 0.93, 1.0)[..., None]  # the cut edge, a shade darker
    alpha = np.clip(below + 1, 0, 1) * 255
    out = np.dstack([np.clip(rgb, 0, 255), alpha]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


# Trails drawn here: one flat paper path, wavy-edged, narrowing away from you, so a way out at the back of a room
# (`side: 'back'`) or at the front (`side: 'down'`) shows where it goes. (size at 2x, colour, then as shares of the
# width: top width, bottom width, top middle, bottom middle)
TRAILS = {
    # Into the trees: wide at the walking band, bending left and narrowing, its far end tucked behind something
    # (a straight wedge read as a dirt mound). (size, colour, top width, bottom width, top middle, bottom middle)
    "scene_trail_back": ((960, 300), (170, 132, 84), 0.05, 0.5, 0.12, 0.66),
    # Toward you, out of the bottom edge: a paler strip laid on the forest path.
    "scene_trail_down": ((800, 400), (190, 154, 104), 0.3, 1.0, 0.5, 0.5),
    # The towns' way down (try 3, 2026-12-02): a paler strip on the stone-tinted road.
    "scene_trail_down_pale": ((800, 400), (206, 178, 134), 0.72, 1.0, 0.5, 0.5),
    # Brindlemoor's lane to the Spire, through the gap in the town wall.
    "scene_trail_back_pale": ((700, 260), (200, 170, 125), 0.26, 0.9, 0.5, 0.5),
}


def trail(key: str) -> None:
    import numpy as np
    from PIL import ImageFilter
    (w, h), colour, top, bottom, top_x, bottom_x = TRAILS[key]
    rng = np.random.default_rng(5)
    ys = np.linspace(0, h - 1, 60)
    t = ys / (h - 1)  # 0 = the far end (top), 1 = the near end (bottom)
    half = (top + (bottom - top) * t ** 1.4) * w / 2 * 0.96
    mid = (top_x + (bottom_x - top_x) * (1 - (1 - t) ** 1.8)) * w
    wob = lambda: 6 * np.sin(t * 9 + rng.uniform(0, 6))  # noqa: E731
    left = list(zip(mid - half + wob(), ys))
    right = list(zip(mid + half + wob(), ys))
    poly = left + right[::-1]
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon([tuple(p) for p in poly], fill=255)
    inner = mask.filter(ImageFilter.MinFilter(9))
    rgb = np.ones((h, w, 3)) * np.array(colour, float)
    grain = np.asarray(Image.fromarray(rng.normal(0, 2.2, (h // 2, w // 2)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = rgb + grain[..., None]
    edge = (np.asarray(mask) > 0) & (np.asarray(inner) == 0)
    rgb[edge] *= 0.9  # the cut edge, a shade darker
    out = np.dstack([np.clip(rgb, 0, 255), np.asarray(mask)]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


# Paving drawn here: rows of flat paper street stones close in tone (the ground stays calmer than the figures, the fit
# rule), laid like bricks, the far rows smaller, thin darker gaps. (size at 2x, stone colour, gap colour). The first
# paving (2026-12-02) was a honeycomb of round flagstones: it read as a pattern, not a street.
PAVINGS = {
    "scene_town_paving": ((2816, 640), (196, 186, 166), (156, 146, 128)),
}


def pave(key: str) -> None:
    import numpy as np
    (w, h), stone, gap = PAVINGS[key]
    rng = np.random.default_rng(4)
    img = Image.new("RGB", (w, h), gap)
    draw = ImageDraw.Draw(img)
    y = 6.0
    while y < h:
        rh = 20 + 0.15 * y  # rows grow toward you
        g = max(3, rh * 0.09)  # the gap between stones
        x = -rng.uniform(0, rh * 2)
        while x < w:
            sw = rh * rng.uniform(1.5, 2.6)
            t = rng.normal(0, 4.5)
            fill = tuple(int(np.clip(c + t + rng.normal(0, 1.2), 0, 255)) for c in stone)
            box = (x + g / 2, y + g / 2 + rng.uniform(-0.6, 0.6), x + sw - g / 2, y + rh - g / 2 + rng.uniform(-0.6, 0.6))
            draw.rounded_rectangle(box, radius=rh * 0.18, fill=fill)
            x += sw
        y += rh
    rgb = np.asarray(img, float)
    grain = np.asarray(Image.fromarray(rng.normal(0, 2.0, (h // 2, w // 2)).astype(np.float32)).resize((w, h), Image.BILINEAR))
    rgb = rgb + grain[..., None]
    rgb[:6] *= 0.88  # the top edge, where the buildings stand
    out = np.dstack([np.clip(rgb, 0, 255), np.full((h, w), 255.0)]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(redo_art.RAW / f"{key}.png")
    print(f"art/raw/{key}.png")
    subprocess.run([sys.executable, str(ROOT / "scripts" / "prepare_art.py"), key], check=True, cwd=ROOT)


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    if args[0] == "pave":
        for key in args[1:] or list(PAVINGS):
            pave(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
        return
    if args[0] == "sheet":
        sheet(args[1:] or list(PARTS), redo_art.REDO / "_scene_sheet.jpg")
        return
    if args[0] == "meadow":
        for key in args[1:] or list(MEADOWS):
            meadow(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
        return
    if args[0] == "trail":
        for key in args[1:] or list(TRAILS):
            trail(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
        return
    if args[0] == "sky":
        for key in args[1:] or list(SKIES):
            sky(key)
        subprocess.run([sys.executable, str(ROOT / "scripts" / "unity_art.py")], check=True, cwd=ROOT)
        return
    if args[0] == "pick":
        pick(args[1:])
        return
    seeds = int(args[args.index("--seeds") + 1]) if "--seeds" in args else 2
    first = int(args[args.index("--first") + 1]) if "--first" in args else FIRST_SEED
    keys = list(PARTS) if "--all" in args else [a for a in args if a in PARTS]
    if "--dry" in args:
        for k in keys:
            print(f"\n{k}\n{prompt(k)}")
        return
    generate(keys, seeds, first, "--ref" in args)


if __name__ == "__main__":
    main()
