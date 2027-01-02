#!/usr/bin/env python3
"""The small signs of the road's menus (2026-12-25, after his six pictures of games that "are really clear and understandable"): a heart, a
sword, a sheet of paper, a lock ... each a thing everybody knows, drawn by hand as a few filled shapes with an ink line round them, light from
the upper right. Their colours are calm since that evening (his "still very mobiley, maybe slightly too childish"): `calm` takes the shout out of
every one of them, so the numbers beside them are read first. A second, smaller set is one line of one tone (LN), for the strip along the top and beside a word; the
game gives it its colour. Everything else of the menus (boards, buttons, the strip) is painted by the game itself: Game/Ui/RoadKit.cs.

  python scripts/climb_kit.py               all of them: src/assets/art/ui_ic_<name>@2x.webp and ui_ln_<name>@2x.webp, 160 x 160 (then run unity_art.py)
  python scripts/climb_kit.py quake sap     only these; a line sign by its whole name: ln_forward
  python scripts/climb_kit.py look out.png  the whole set on one sheet, big and as small as they are used
  python scripts/climb_kit.py shapes        whoever is not his yet: ui_shape_<mask>, the outline of ui_face_<mask> (scripts/climb_flat.py) in the dark; `shapes hyena`: only him
  python scripts/climb_kit.py face          ui_face_hyena, _hare, _mosquito and _llama, each from its own program (the other six are pressed by climb_flat.py); `face mosquito`: only him

A sign is drawn on a field of 48 x 48; the picture shows one more on every side, so that no line is cut.
"""
import colorsys
import importlib
import math
import re
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from climb_svg import shoot  # noqa: E402

ART = HERE.parent / "src" / "assets" / "art"
INK = "#120f17"
SIDE = 160


def calm(ink):
    """The same colour without its shout: greens go to olive, violet to slate, all of it a little drier and darker. Greys, creams and ink stay."""
    r, g, b = (int(ink[i:i + 2], 16) / 255 for i in (1, 3, 5))
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    if s < .2:
        return ink
    if .17 < h < .42:
        h, s, v = h - .035 * (h > .2), s * .74, v * .90
    elif .55 < h < .82:
        s, v = s * .70, v * .88
    elif h > .88 and v > .85 and s < .5:
        h, s, v = .985, s * 1.05, v * .80
    else:
        s, v = s * .82, v * .93
    return "#%02x%02x%02x" % tuple(round(255 * c) for c in colorsys.hsv_to_rgb(h % 1, min(1, s), v))


def P(d, fill, line=3):
    """A piece with its ink line."""
    return f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{line * .86:.2f}" stroke-linejoin="round" stroke-linecap="round"/>'


def F(d, fill):
    """A piece without one: a shadow side, a light."""
    return f'<path d="{d}" fill="{fill}"/>'


def L(d, ink, wide):
    """A line."""
    return f'<path d="{d}" fill="none" stroke="{ink}" stroke-width="{wide}" stroke-linejoin="round" stroke-linecap="round"/>'


IC = {}
IC['heart'] = P('M24 43C10 32 4 25 4 16C4 9 9 5 14 5C19 5 22 8 24 12C26 8 29 5 34 5C39 5 44 9 44 16C44 25 38 32 24 43Z','#d8353f')+F('M24 40C12 30 6 24 6 16C6 13 7 10 9 9C9 22 14 30 27 37Z','#a3222f')+F('M31 9C36 7 41 10 41 16C41 18 40 20 39 22C39 16 36 11 31 9Z','#ff8d84')
IC['sword'] = P('M43 4L44 15L22 37L12 27L34 5Z','#dfe6f2')+F('M12.5 27.5L33 7L41 6L17 31.5Z','#9fb0cb')+P('M7 24L25 42L21 45L4 28Z','#e0a23a')+P('M12 35L15 38L8 45L3 40Z','#7a4a2a')
IC['paper'] = P('M8 4L32 4L41 13L41 41L36 37L31 43L25 38L20 44L14 39L8 42Z','#f7dc93')+F('M9.5 5.5L15 5.5L15 37.5L14 37L9.5 39.5Z','#d9a94f')+P('M32 4L32 13L41 13Z','#fff3cb',2.4)+L('M20 19H35M20 26H35M20 32H29','#b98436',2.6)
IC['lock'] = P('M13 22V15C13 8 18 4 24 4C30 4 35 8 35 15V22H29V15C29 12 27 10 24 10C21 10 19 12 19 15V22Z','#b9b3c9')+P('M8 21H40V44H8Z','#e0a23a')+F('M9.5 22.5H15V42.5H9.5Z','#a86d22')+F('M24 27A4 4 0 0 1 26 34V39H22V34A4 4 0 0 1 24 27Z',INK)
IC['check'] = P('M5 26L13 17L20 25L36 6L44 14L21 41Z','#7ecb45')+F('M7 26L13 20L20.500 28L21 38Z','#4b952b')
IC['up'] = P('M24 5L44 27H32V43H16V27H4Z','#7ecb45')+F('M24 8L24 41H18V25H8Z','#55a132')
IC['clock'] = P('M24 4A20 20 0 1 1 23.900 4Z','#f3e9d2')+F('M24 6A18 18 0 0 0 24 42A22 22 0 0 1 24 6Z','#c9b792')+L('M24 13V25L32 30',INK,4)
IC['town'] = P('M8 23H40V44H8Z','#ecd3a0')+F('M9.500 24H16V42.500H9.500Z','#c29c66')+P('M34 6H40V18H34Z','#9a8f8a',2.4)+P('M24 4L46 25H2Z','#c5483a')+F('M24 7L24 23.500H6Z','#8f2b2c')+P('M20 44V32C20 28 28 28 28 32V44Z','#7a4a2a',2.4)
IC['shop'] = P('M7 22H41V44H7Z','#8a5a34')+F('M8.500 23H39.500V30H8.500Z','#4b2d22')+P('M4 32H44V37H4Z','#c08a50',2.4)+P('M7 5H41L46 20C46 27 38 27 38 21C38 27 29.500 27 29.500 21C29.500 27 18.500 27 18.500 21C18.500 27 10 27 10 21C10 27 2 27 2 20Z','#f6e6c4')+F('M8 6.500H14L10 21C10 25.500 3.500 25.500 3.500 20ZM20.500 6.500H27.500L29.500 21C29.500 25.500 18.500 25.500 18.500 21ZM34 6.500H40L44.500 20C44.500 25.500 38 25.500 38 21Z','#d3432f')+P('M7 5H41L46 20C46 27 38 27 38 21C38 27 29.500 27 29.500 21C29.500 27 18.500 27 18.500 21C18.500 27 10 27 10 21C10 27 2 27 2 20Z','none')
IC['tree'] = P('M20 28H28L29 39L36 45H12L19 39Z','#8a5a34')+F('M21 30H24V44H14L20 39Z','#5f3a24')+P('M24 3C30 3 34 6 35 11C41 11 45 15 45 21C45 28 39 32 33 31C30 35 18 35 15 31C9 32 3 28 3 21C3 15 7 11 13 11C14 6 18 3 24 3Z','#4fa13f')+F('M13 12C7 12 4.500 16 4.500 21C4.500 27 10 30.500 15 29.500C18 33 29 33.500 32 29.500C22 30 13 24 13 12Z','#2c7040')+F('M27 5C31 6 33 8.500 33.500 12.500C38 12 42 14 43 19C38 17 34 18 32 20C32 14 30 8 27 5Z','#8ed05a')
IC['fights'] = P('M4 11L17 5L31 11L44 5V37L31 43L17 37L4 43Z','#f0dcae')+F('M5.500 12.200L17 7V35.500L5.500 40.500ZM31 12.500L42.500 7.500V36L31 41Z','#d3b27a')+L('M10 34C16 26 18 33 24 28','#a8432f',3)+f'<circle cx="10" cy="34" r="3.200" fill="#a8432f"/>'+P('M27 28V12L39 17L28.500 22','#d3432f',2.6)
IC['gear'] = P('M20 3H28L29.500 9L34 11L39.500 8L45 14L41 19L43 24L45 28L40 34L35 32L30 36L28 45H20L18.500 38L14 36L8 39L3 33L7 28L5 24L3 19L8 12L14 14L18.500 10Z','#b9b3c9')+F('M20 5L19 11L14 16L8.500 14L5 19L7 24L5.500 32L8 36.500L13 34C10 28 12 14 20 5Z','#7d7596')+P('M24 17A7 7 0 1 1 23.900 17Z','#2a2438')
IC['flake'] = L('M24 5V43M7.500 14.500L40.500 33.500M40.500 14.500L7.500 33.500M18 8L24 14L30 8M18 40L24 34L30 40M7 23L14 18.500L12 11M41 23L34 18.500L36 11M7 25L14 29.500L12 37M41 25L34 29.500L36 37',INK,8)+L('M24 5V43M7.500 14.500L40.500 33.500M40.500 14.500L7.500 33.500M18 8L24 14L30 8M18 40L24 34L30 40M7 23L14 18.500L12 11M41 23L34 18.500L36 11M7 25L14 29.500L12 37M41 25L34 29.500L36 37','#9fe0f7',3.6)
IC['shield'] = P('M24 4L42 9V22C42 33 34 40 24 45C14 40 6 33 6 22V9Z','#a9a6bd')+F('M24 6.500V42.500C15 38 7.500 32 7.500 22V10.500Z','#726c8c')
IC['breaker'] = P('M24 4L42 9V22C42 33 34 40 24 45C14 40 6 33 6 22V9Z','#d98a45')+F('M24 6.500V42.500C15 38 7.500 32 7.500 22V10.500Z','#a35a2b')+L('M27 6L20 17L28 23L19 32L24 44',INK,5)
IC['target'] = P('M24 5A19 19 0 1 1 23.900 5Z','#f3e9d2')+P('M24 12A12 12 0 1 1 23.900 12Z','#3f8ee0',2.4)+P('M24 19A5 5 0 1 1 23.900 19Z','#f3e9d2',2.4)+P('M42 3L45 6L39 13L27 25L23 21L35 9Z','#e0a23a',2.4)
IC['flame'] = P('M26 3C28 12 40 17 40 30C40 39 33 45 24 45C15 45 8 39 8 30C8 23 13 20 14 13C18 15 19 18 19 21C24 17 26 10 26 3Z','#ee6a2c')+F('M14 16C14 22 9.500 24 9.500 30C9.500 38 16 43.500 24 43.500C14 39 14 28 14 16Z','#b5371f')+F('M25 25C31 30 33 33 32 37C31 41 27 42 24 42C20 42 17 39 18 35C19 32 24 31 25 25Z','#ffd25e')
IC['leaf'] = P('M42 5C44 24 36 38 18 38L10 45L6 41L12 33C10 16 24 6 42 5Z','#6cc04a')+F('M18 36.500L10 43L8 41L38 9C38 22 32 34 18 36.500Z','#3f8a35')
IC['shatter'] = P('M24 4L28 15L40 8L34 20L45 25L34 29L39 41L27 34L22 45L18 33L6 38L13 27L3 21L15 18L11 7L20 14Z','#bfeaf8')+F('M20 14L24 6L24 24L16 32L8 36L14 27L5 21.500L16 19L13 10Z','#6fb9de')+P('M24 17L31 24L24 32L17 24Z','#ffffff',2.4)
IC['iceroad'] = P('M17 10H31L45 42H3Z','#8fd3ee')+F('M17.500 11.500H22L14 40.500H5Z','#5aa6cf')+L('M27 16L30 23L26 28L33 36M20 24L17 33','#ffffff',2.8)
IC['fury'] = P('M4 7H14L24 24L14 41H4L13 24Z','#f5c65a')+P('M16 7H26L36 24L26 41H16L25 24Z','#ee7a33')+P('M28 7H36L46 24L36 41H28L37 24Z','#d3372f')
IC['throw'] = P('M4 34C6 14 24 7 35 15L39 9L45 27L27 28L31 22C23 17 14 22 13 35Z','#ee7a33')+F('M6 33C9 18 20 12 29 14C19 14 12 22 11.500 33.500Z','#a9431f')+P('M9 34A6 6 0 1 1 8.900 34Z','#8fd04a',2.6)
IC['team'] = P('M10 4H15V45H10Z','#8a5a34')+P('M15 6H42L35 15L42 24H15Z','#3f8ee0')+F('M16.500 18H36L40 22.500H16.500Z','#2a62ae')
IC['again'] = P('M24 6C33 6 40 11 43 19L47 15V32H30L36 26C34 19 30 15 24 15A10.5 10.5 0 1 0 33 33L40 39A19.500 19.500 0 1 1 24 6Z','#ffe0a0')+F('M22 8A17.500 17.500 0 0 0 12 38A20 20 0 0 1 22 8Z','#d9a94f')

# What the skills do, one sign for each of the talents and for each thing a number can count.
BOLT = "M29 3L9 27H20L15 45L39 18H27L34 3Z"
IC["bolt"] = P(BOLT, "#ffd25e") + F("M28 5L12.5 25.500H22L18.5 39L22 24L18 23Z", "#dd9320") + F("M31 5L27 14L30 5Z", "#fff6c9")


def dart(x, y, turn, size=1.0, shaft="#8a5a34"):
    """An arrow of Ranger's; its point at (x, y), flying to the right before it is turned."""
    return (f'<g transform="translate({x} {y}) rotate({turn}) scale({size})">' + L("M-34 0H-6", INK, 7.5) + L("M-34 0H-6", shaft, 3) +
            P("M0 0L-11 -6.5L-9 0L-11 6.5Z", "#e7edf6", 2.6) + F("M-2 1L-10.500 5.500L-9 1Z", "#9fb0cb") +
            P("M-28 0L-33 -6.500H-42L-38 0L-42 6.500H-33Z", "#3f8ee0", 2.6) + F("M-29.500 1H-39L-41 5.300H-33.500Z", "#2a62ae") + "</g>")


IC["arrow"] = dart(44, 6, -45, 1.16)
IC["quills"] = P("M24 22A12.500 12.500 0 1 1 23.900 22Z", "#a9764a") + F("M22 24A11 11 0 1 0 32 43A15 15 0 0 1 22 24Z", "#6f452c") + dart(19, 30, 58, .66) + dart(25, 28, 92, .66) + dart(31, 31, 126, .66)
IC["rain"] = dart(8, 44, 106, .84) + dart(23, 37, 106, .84) + dart(35, 45, 106, .84)
IC["wall"] = (P("M4 14L15 11L24 13L34 9L44 13V43H4Z", "#a9a6bd") + F("M5.500 15L13 13V41.500H5.500Z", "#726c8c") +
              L("M5 28H43M18 13V27M32 12V27M12 29V42M26 29V42M38 29V42", INK, 2.6) + F("M34 11.200L42.500 14.500V18H34Z", "#d9d6e4"))
IC["back"] = (P("M4 20L24 16V45H4Z", "#a9a6bd") + F("M5.500 21.300L10 20.400V43.500H5.500Z", "#726c8c") + L("M4.500 31.500H23.500M14.500 18.500V31", INK, 2.6) +
              P("M30 42C46 38 48 14 32 8V1L15 11L32 21V15C38 20 37 31 26 35Z", "#7ecb45", 2.8) + F("M30.500 40C43 35 44 17 33.500 10.500C41 17 40 31 28 36.500Z", "#4b952b"))
IC["rolls"] = (P("M30 8A17 17 0 1 1 29.900 8Z", "#a9a6bd") + F("M28 10A15 15 0 1 0 41 36A19 19 0 0 1 28 10Z", "#726c8c") + L("M30 9L28 18L36 24L46 22M28 18L18 24L14 30M36 24L33 34L37 40M33 34L22 36", INK, 2.6) +
               L("M3 16H8M1.500 26H7M4 36H9", INK, 6.5) + L("M3 16H8M1.500 26H7M4 36H9", "#f3e9d2", 2.8))
FLAME = "M10 0C11 6 18 9 18 17C18 23 14 27 9 27C4 27 0 23 0 17C0 13 3 11 4 6C6 7.500 7 9 7 11C9.500 8.500 10.500 4 10 0Z"


def flame(x, y, s=1.0, line=3.0):
    return (f'<g transform="translate({x} {y}) scale({s})">' + P(FLAME, "#ee6a2c", line / s) + F("M4 9C3 12 1.500 14 1.500 17.500C1.500 22 5 25.500 9 25.500C4.500 22 4.500 15 4 9Z", "#b5371f") +
            F("M10 13C13 16 13.800 18 13.500 20.500C13 23.500 11 24.500 9 24.500C6.500 24.500 5 22.500 5.500 20C6 18 9 17 10 13Z", "#ffd25e") + "</g>")


IC["twins"] = flame(3, 6, 1.22) + flame(24, 13, 1.12)
STAR = "M24 2L29 14L41 8L36 20L47 25L36 30L41 42L29 36L24 47L19 36L7 42L12 30L1 25L12 20L7 8L19 14Z"
IC["more"] = P(STAR, "#ee6a2c") + F("M22 8L19 16L10 11L14 21L5 25L14 29L10 39L17 35C12 28 14 16 22 8Z", "#b5371f") + P("M24 14L27 20L34 18L31 24L34 31L27 29L24 35L21 29L14 31L17 24L14 18L21 20Z", "#ffd25e", 2.4)
IC["brambles"] = (L("M4 42C9 18 21 44 26 26C30 12 38 18 44 6", INK, 12) + L("M4 42C9 18 21 44 26 26C30 12 38 18 44 6", "#4fa13f", 6.2) + L("M5 40C10 22 19 40 24 27", "#2c7040", 2.4) +
                  "".join(P(d, "#c9ee86", 2.4) for d in ("M7 31L1 20L14 26Z", "M17 35L20 47L25 32Z", "M24 24L15 13L29 16Z", "M31 19L39 29L39 14Z", "M37 14L31 2L44 9Z")))
IC["overflow"] = "".join(P(d, "#c9ee86", 2.6) for d in ("M12 16L3 6L20 11Z", "M36 16L45 6L28 11Z", "M8 27L1 35L15 36Z", "M40 27L47 35L33 36Z", "M19 11L24 1L29 11Z")) + P("M24 43C14 35 9 29 9 21C9 15 13 12 17 12C21 12 23 14 24 17C25 14 27 12 31 12C35 12 39 15 39 21C39 29 34 35 24 43Z", "#4fa13f") + F("M24 40C15 32 11 27 11 21C11 18 12 16 14 15C14 25 19 32 26 38Z", "#2c7040")
IC["heal"] = P("M24 43C10 32 4 25 4 16C4 9 9 5 14 5C19 5 22 8 24 12C26 8 29 5 34 5C39 5 44 9 44 16C44 25 38 32 24 43Z", "#5fb84a") + F("M24 40C12 30 6 24 6 16C6 13 7 10 9 9C9 22 14 30 27 37Z", "#35803a") + P("M20 14H28V20H34V28H28V34H20V28H14V20H20Z", "#fffbe6", 2.4)
IC["flower"] = (P("M22 30C21 38 21 42 20 46H28C27 41 27 36 27 30Z", "#3f8a35", 2.6) + P("M27 41C33 34 40 34 44 36C41 43 34 45 27 43Z", "#6cc04a", 2.4) +
                "".join(f'<g transform="rotate({72 * i} 24 18)">' + P("M24 17C16 14 17 2 24 1C31 2 32 14 24 17Z", "#f28fb0", 2.6) + "</g>" for i in range(5)) + P("M24 12A6 6 0 1 1 23.900 12Z", "#ffd25e", 2.4))
# The second pair of each hero (one sign a talent), and the one for "takes little harm from".
IC["quake"] = (P("M2 46V34L10 30L13 33L20 22L22 34L18 38L23 46Z", "#a9a6bd") + F("M3.500 44.500V35L9.500 32L12 35.500L9 44.500Z", "#726c8c") + P("M46 46V32L40 28L36 31L29 18L27 32L31 37L27 46Z", "#a9a6bd") + F("M28.500 44.500L32.500 37L28.500 32L29.800 23L35 33L33 44.500Z", "#726c8c") +
               "".join(P(f"M{x} {y - r}A{r} {r} 0 1 1 {x - .1} {y - r}Z", a, 2.6) + F(f"M{x - 2} {y - r + 1.500}A{r - 1.500} {r - 1.500} 0 0 0 {x + 4} {y + r - 2.500}A{r} {r} 0 0 1 {x - 2} {y - r + 1.500}Z", b) for x, y, r, a, b in ((13, 11, 7.5, "#9fd136", "#6ea324"), (38, 9, 7, "#8f55ea", "#6536b4"))) +
               L("M13 23V26M38 20V23", INK, 5.500) + L("M13 23V26M38 20V23", "#f3e9d2", 2.4))
IC["secondwall"] = (P("M2 45V31L8 34L12 27L17 33L21 31V45Z", "#7d7894", 2.8) + F("M3.500 43.500V33.500L7.500 35.500V43.500Z", "#565070") + P("M4 13L13 10L16 19L7 22Z", "#7d7894", 2.6) + F("M5.800 14L8 13.300L10 19.500L7.800 20.200Z", "#565070") +
                    P("M23 23H46V45H23Z", "#cbc7d8") + F("M24.500 24.500H28.500V43.500H24.500Z", "#918ba8") + L("M24 34H45M35 24V33M30 35V44M40 35V44", INK, 2.6) + P("M34.500 0L45 11H39V19H30V11H24Z", "#f5c65a", 2.8) + F("M34.500 2.500V17.500H31.500V9.500H27.500Z", "#c98a2a"))
IC["hunger"] = (P("M24 3C37 3 46 12 46 24C46 36 37 45 24 45C11 45 2 36 2 24C2 12 11 3 24 3Z", "#d3432f") + F("M20 5C9 7 3.500 15 3.500 24C3.500 35 12 43.500 24 43.500C32 43.500 35 42 38 39C20 40 9 24 20 5Z", "#8f2b2c") +
                P("M24 9C34 9 40 15 40 24C40 33 34 39 24 39C14 39 8 33 8 24C8 15 14 9 24 9Z", "#3a1326", 2.4) + "".join(P(d, "#fffbe6", 2.2) for d in ("M11 13L15 22L20 9Z", "M37 13L33 22L28 9Z", "M11 35L15 27L20 39Z", "M37 35L33 27L28 39Z")) +
                P("M20.500 15H27.500V20.500H33V27.500H27.500V33H20.500V27.500H15V20.500H20.500Z", "#7ecb45", 2.6) + F("M22 16.500H24V22H22ZM16.500 22H22V26H16.500ZM22 26H24V31.500H22Z", "#4b952b"))


def dashed(y, ink, dark):
    """A dashed way to the right."""
    return (P(f"M2 {y - 4}H9V{y + 4}H2Z", ink, 2.8) + P(f"M14 {y - 4}H21V{y + 4}H14Z", ink, 2.8) + P(f"M26 {y - 10}L46 {y}L26 {y + 10}Z", ink, 2.8) +
            F(f"M3.400 {y + .5}H7.600V{y + 2.6}H3.400ZM15.400 {y + .5}H19.600V{y + 2.6}H15.400ZM27.400 {y + .5}H42L27.400 {y + 7.5}Z", dark))


IC["twice"] = dashed(12, "#f5c65a", "#c98a2a") + dashed(36, "#e2482c", "#9c2a24")
IC["deepfrost"] = (P("M3 13L13 3H45V34L35 45H3Z", "#8fd3ee") + F("M4.500 14.500L14 4.500H43.500L34 14.500Z", "#effaff") + F("M35.500 15.500L43.500 7V33.500L35.500 42Z", "#4b93c0") + P("M9 40V28C9 21 13 18.500 19 18.500C25 18.500 29 21 29 28V40Z", "#5a3a9a", 2.4) +
                   P("M12 24L18 27.500C18 31.500 12 31.500 12 24Z", "#ffefa6", 1.6) + P("M26 24L20 27.500C20 31.500 26 31.500 26 24Z", "#ffefa6", 1.6) + L("M3.500 14H35V44M35 14L44 4.500", INK, 2.4) + L("M8 24V19", "#ffffff", 2.4))
IC["coldskin"] = (P("M21 5C32 5 40 13 40 25C40 37 32 44 21 44C10 44 3 36 3 25C3 13 10 5 21 5Z", "#9fd136") + F("M9 13C3 21 3 33 11 39C16 43 25 43.500 30 40C18 38 9 28 9 13Z", "#6ea324") + P("M17 7C10 6 8 2 9 -.5C15 -.5 18 2 17 7Z", "#9fd136", 2.4) +
                  P("M2 24L22 27L4 38C2 33 1.500 28 2 24Z", "#4a1a30", 2.4) + P("M5 24.500L9 31L13 25.500Z", "#fffbe6", 1.8) + P("M6 36.500L9 31L13 33Z", "#fffbe6", 1.8) + P("M6 15L17 19C15 24 6 23 6 15Z", "#fffbe6", 2) +
                  P("M23 3L29 9L36 1L37 11L47 11L41 20L48 27L40 31L43 42L33 39L28 47L23 39L27 30L21 22L27 14Z", "#bfeaf8") + F("M27.500 14.500L30 10.500L33 22L30 31L34 37L28 44L25 39L29 30L23 22Z", "#6fb9de") + L("M37 16L33.500 22L37 28", "#ffffff", 2.6))
IC["embers"] = (flame(3, 9, .72, 2.8) + flame(31, 9, .72, 2.8) + flame(14.500, 1, 1.02, 2.8) + P("M3 36L8 27L17 29L24 25L32 29L41 27L45 36L41 45H7Z", "#4a3a48") + F("M4.500 36L8.500 29L13 30L11 43.500H8Z", "#2c2130") +
                L("M12 34L18 38L16 43M25 30L28 36L24 42M37 31L34 37L39 41", "#ff9a2e", 2.8))
IC["wildfire"] = (flame(14.500, 21, .98, 2.8) + flame(0, 1, .8, 2.8) + flame(33, 1, .8, 2.8) + L("M11 38C5 36 4 32 5 28M37 38C43 36 44 32 43 28", INK, 6.5) + L("M11 38C5 36 4 32 5 28M37 38C43 36 44 32 43 28", "#ffd25e", 2.8))
IC["rescue"] = (P("M17 1H31V10H40V24H31V33H17V24H8V10H17Z", "#7ecb45") + F("M18.500 2.500H22V14H9.500V11.500H18.500ZM9.500 14H22V31.500H18.500V22.500H9.500Z", "#4b952b") + P("M2 35H46V46H2Z", "#2a2438") + F("M4.500 37.500H13V43.500H4.500Z", "#e2482c") + F("M4.500 41H13V43.500H4.500Z", "#a3222f"))
IC["sap"] = (IC["sword"] + P("M24 25C24 14 33 13 45 21C38 31 29 33 24 25Z", "#7ecb45", 2.6) + F("M25.500 26C28 25 36 23 43 21.500C37 29 30 31 25.500 26Z", "#4b952b") + P("M21 22C10 24 6 14 9 3C20 6 27 14 21 22Z", "#7ecb45", 2.6) + F("M20 21C17 16 12 9 10 5C8.500 14 11 22 20 21Z", "#4b952b") +
             L("M29 45L36 39.500M37 46L45 39.500", INK, 6) + L("M29 45L36 39.500M37 46L45 39.500", "#f3e9d2", 2.6))
IC["topple"] = (P("M38 31A7.500 7.500 0 1 1 37.900 31Z", "#9fd136", 2.8) + F("M35 33A6 6 0 1 0 42 44A8 8 0 0 1 35 33Z", "#6ea324") + '<g transform="rotate(38 23 45)">' + P("M2 45V20C2 8 23 8 23 20V45H15.500V39H9.500V45Z", "#8f55ea") +
                F("M3.500 43.500V20C3.500 15.500 6 13 9 12C7 21 8 31 10 37.500H8V43.500Z", "#6536b4") + P("M6 20L12 23C11 28 6 27 6 20Z", "#ffefa6", 1.8) + P("M20 20L14.500 23C15 28 20 27 20 20Z", "#ffefa6", 1.8) + "</g>" +
                L("M3 24C4 14 9 7 17 3", INK, 6) + L("M3 24C4 14 9 7 17 3", "#f3e9d2", 2.6))
IC["nailed"] = (P("M1 40L10 37L18 41L24 46H1ZM47 40L38 37L30 41L24 46H47Z", "#8a5a34", 2.8) + dart(24, 46, 90, 1.12, "#c08a50") + P("M7 34C1 24 11 16 24 16C37 16 47 24 41 34C34 37.500 14 37.500 7 34Z", "#9fd136") + F("M8.500 33C4 25 11 18.700 20 17.700C12 24 14 31 23 35C17 35.300 11.500 34.600 8.500 33Z", "#6ea324") +
                L("M12 22L17 26L12 30M36 22L31 26L36 30", INK, 2.8) + P("M21.500 10H26.500V21H21.500Z", "#c08a50", 2.4))
IC["resist"] = (P("M2 10L7 5H22L27 10V30C27 38 21 42 14.500 46C8 42 2 38 2 30Z", "#a9a6bd") + F("M3.500 10.700L7.500 6.500H11V42C6 38.500 3.500 35.500 3.500 30Z", "#726c8c") + F("M20 6.500H21.500L25.500 10.700V19H20Z", "#d9d6e4") + L("M3 19H26M3 31H26M14.500 6V18M9 20V30M20 20V30M14.500 32V45", INK, 2.4) +
                P("M31 2L41 7L36 17L30 14L27 8Z", "#dfe6f2", 2.6) + F("M30.500 4.500L34 6.200L32.500 13.800L30.700 13L28.500 8.200Z", "#9fb0cb") + P("M29 24L36 23L43 33L37 38L31 31Z", "#dfe6f2", 2.6) + F("M31 25.500L33 25.200L39 35L37.300 36L32 30.200Z", "#9fb0cb") +
                P("M32 40L45 30L47.500 33.500L35 43.500Z", "#e0a23a", 2.4) + P("M41 38.500L44.500 36L48 42L44 45Z", "#7a4a2a", 2.4))


# The hyena's: a laughing face, and what becomes of it.
def laughs(x, y, r, line=3.0, tears=False):
    """A round pink face that laughs, its middle at (x, y): eyes shut, the mouth wide open."""
    q = r / 21
    d = (F("M0 -21A21 21 0 1 1 -.1 -21Z", "#ef3d8f") + F("M-3 -20.800A21 21 0 1 0 13.500 16A25 25 0 0 1 -3 -20.800Z", "#a81c63") + P("M0 -21A21 21 0 1 1 -.1 -21Z", "none", line / q) +
         L("M-14 -4.500Q-9.500 -12.500 -4.500 -4.500M4.500 -4.500Q9.500 -12.500 14 -4.500", INK, 3.6) +
         P("M-14 1.500H14C14 11 8 16.500 0 16.500C-8 16.500 -14 11 -14 1.500Z", "#3a1326", 2.2) + F("M-12.300 2.800H12.300L11.200 6.600H-11.200Z", "#fffbe6") + F("M-7.500 12.200C-4 8.800 4 8.800 7.500 12.200C3.500 16 -3.500 16 -7.500 12.200Z", "#ff86b8"))
    if tears:
        d += P("M-15.500 -1C-24 0 -25.500 6 -22.500 8.500C-19 11 -15 7 -15.500 -1Z", "#9fe0f7", 2.4) + P("M15.500 -1C24 0 25.500 6 22.500 8.500C19 11 15 7 15.500 -1Z", "#9fe0f7", 2.4)
    return f'<g transform="translate({x} {y}) scale({q:.4f})">{d}</g>'


def hulk(x, y, s=1.0, line=3.0, c=("#6f8fc4", "#47618f")):
    """The head of a big one, looking left: two horns, a heavy brow, a tusk. Its middle at (x, y)."""
    return (f'<g transform="translate({x} {y}) scale({s})">' + P("M-12 -12C-20 -14 -22 -21 -18 -27C-15 -20 -9 -20 -4 -17Z", "#f3e9d2", line / s) + P("M12 -12C20 -14 22 -21 18 -27C15 -20 9 -20 4 -17Z", "#f3e9d2", line / s) +
            P("M0 -18C12 -18 18 -10 18 2C18 13 10 18 0 18C-10 18 -18 13 -18 2C-18 -10 -12 -18 0 -18Z", c[0], line / s) + F("M-4 -16C-13 -14 -16.500 -8 -16.500 2C-16.500 11 -9 16.500 2 16.500C-6 10 -9 -4 -4 -16Z", c[1]) +
            P("M-14 -6L-2 -1C-3 6 -13 4 -14 -6Z", "#ffd25e", 1.8 / s) + P("M14 -6L3 -1C4 6 13 4 14 -6Z", "#ffd25e", 1.8 / s) + P("M-10 14V7H10V14Z", "#2a1530", 2 / s) + P("M-10.500 14L-8 3L-4 14Z", "#fffbe6", 2 / s) + P("M10.500 14L8 3L4 14Z", "#fffbe6", 2 / s) + "</g>")


IC["laugh"] = laughs(24, 24, 20, 3.2, True)
IC["twofaces"] = laughs(33, 15.5, 13.5) + laughs(15.5, 31, 15)
IC["passon"] = (P("M8 24C8 8 24 1 34 10L38 5L43 23L25 21L30 15C23 10 15 14 15 25Z", "#f5c65a", 2.8) + F("M9.500 23C10 12 19 6 27 8C18 10 13.500 15 13.500 23.500Z", "#c98a2a") + laughs(12, 34.5, 11.5) + laughs(38, 36.5, 8.5))
BALL = (("#9fd136", "#6ea324"), ("#8f55ea", "#6536b4"))


def ball(x, y, r, c):
    """One of the small ones."""
    return P(f"M{x} {y - r}A{r} {r} 0 1 1 {x - .1} {y - r}Z", c[0], 2.8) + F(f"M{x - 2} {y - r + 1.500}A{r - 1.500} {r - 1.500} 0 0 0 {x + 4} {y + r - 2.500}A{r} {r} 0 0 1 {x - 2} {y - r + 1.500}Z", c[1])


IC["turncoat"] = (ball(9, 39.5, 7.5, BALL[0]) + hulk(33, 34, .72, 2.8) + P("M47 19C44 3 24 -4 13.500 10L5.500 6L6 28.500L25 21.500L19.500 16.500C26 8.500 35 10 38 21Z", "#d3432f", 2.8) + F("M45 17C42 5.500 26 0 15.500 12C26 4 37 7 41 19Z", "#f08a6a"))
IC["bigtoo"] = hulk(25, 26, .98, 3, ("#3fa89a", "#2a7068")) + ball(10, 39, 8, BALL[0]) + ball(38.5, 40, 7, BALL[1])

# The hare's: the stamp, the old bell that runs off, his ears, what becomes of those he hits.
JADE, SEA, CREAM = "#22d6a0", "#12806a", "#f3e2bd"
WOOD = ("#8a5a34", "#5f3a24")


def hare(x, y, s=1.0, line=3.0):
    """His head from in front, wide awake: the ears straight up, one of them torn, round eyes, two long teeth. The middle of the skull at (x, y); 48 high at 1."""
    ear = lambda d, dark: P(d, JADE, line / s) + F(dark, "#0c4f48")
    return (f'<g transform="translate({x} {y}) scale({s})">' +
            ear("M-11 -6C-13 -12 -14.500 -16 -14.800 -20L-10 -22L-14.500 -25.500C-14 -29 -13 -31.500 -11.500 -33.500C-6 -29 -2.500 -18 -2 -8Z", "M-9 -10C-10 -14 -10 -17 -9.300 -20C-9 -24 -10.500 -26 -10.800 -28.500C-7 -24 -5.200 -17 -4.800 -10Z") +
            ear("M11 -6C14 -14 15.500 -25 11.500 -33.500C6 -29 2.500 -18 2 -8Z", "M9 -10C11 -16 11.600 -23 10.800 -28.500C7 -24 5.200 -17 4.800 -10Z") +
            P("M0 -11C7 -11 11.500 -8.500 12.500 -4C13.200 -1 14 2.500 17 5L12.500 5.800L14 9.800C9 10.500 5 13 0 13C-5 13 -9 10.500 -14 9.800L-12.500 5.800L-17 5C-14 2.500 -13.200 -1 -12.500 -4C-11.500 -8.500 -7 -11 0 -11Z", JADE, line / s) +
            F("M-4 -9.500C-8 -8.500 -10.500 -7 -11 -3.500C-11.500 0 -12.500 2.500 -13.500 3.900L-10.600 4.700L-12 8.600C-8 9 -5 11.300 0 11.500C-7 6 -8.500 -3 -4 -9.500Z", SEA) +
            F("M0 2C5 2 8 3.500 8 6C8 9 4 10.500 0 10.500C-4 10.500 -8 9 -8 6C-8 3.500 -5 2 0 2Z", CREAM) +
            P("M-4.200 8.500H-.3V16L-3.600 15.300Z", "#fffbe6", 1.7) + P("M.5 8.500H4.300L3.800 13.600L.5 14.200Z", "#fffbe6", 1.7) +
            P("M-5.800 -7.200A4.900 4.900 0 1 1 -5.900 -7.200Z", "#fffbe6", 2.2) + P("M5.800 -7.200A4.900 4.900 0 1 1 5.700 -7.200Z", "#fffbe6", 2.2) +
            F("M-4.800 -3.700A1.600 1.600 0 1 1 -4.900 -3.700Z", INK) + F("M5.800 -3.700A1.600 1.600 0 1 1 5.700 -3.700Z", INK) + F("M-2.800 2.500H2.800C2.800 5 -2.800 5 -2.800 2.500Z", INK) + "</g>")


def press(x, y, s=1.0, line=3.0, turn=0):
    """His stamp, the middle of its lower edge at (x, y); 36 wide and 37 high at 1."""
    return (f'<g transform="translate({x} {y}) rotate({turn}) scale({s})">' +
            P("M-14 -13H14L18 -2C18 1.500 -18 1.500 -18 -2Z", JADE, line / s) + F("M-13 -11.800H-6L-8.500 -.600C-13 -.900 -16.300 -1.300 -16.500 -2.200Z", SEA) + F("M7 -11.800H10L13 -1C12 -.800 11 -.700 10 -.600Z", "#8df0cf") +
            P("M-14 -17.500H14V-12.500H-14Z", CREAM, 2.5 / s) + F("M-12.800 -16.300H-6V-13.700H-12.800Z", "#c3ab86") +
            P("M-8.500 -17.500C-4.500 -20 -3.800 -22.500 -3.800 -27H3.800C3.800 -22.500 4.500 -20 8.500 -17.500Z", WOOD[0], 2.6 / s) + F("M-6 -18.600C-3 -20.500 -2.600 -23 -2.500 -26H-.8V-18.600Z", WOOD[1]) +
            P("M0 -37C5 -37 8.500 -35 8.500 -31.500C8.500 -28 5 -25.500 0 -25.500C-5 -25.500 -8.500 -28 -8.500 -31.500C-8.500 -35 -5 -37 0 -37Z", WOOD[0], line / s) + F("M-2 -35.500C-5.500 -35 -7.200 -33.600 -7.200 -31.500C-7.200 -28.800 -4.500 -27 -.5 -26.800C-4 -29 -4.500 -33 -2 -35.500Z", WOOD[1]) + "</g>")


def flat(x, y, wide, c, high=6.5):
    """One of the small ones, flat as a sheet, its eyes to the left and to the right of what lies on it."""
    w, h = wide / 2, high * 1.33
    eye = lambda q, k: P(f"M{x + q - 4 * k} {y - 3}L{x + q + 4.200 * k} {y - .600}C{x + q + 3.500 * k} {y + 4.400} {x + q - 4 * k} {y + 3.600} {x + q - 4 * k} {y - 3}Z", "#ffd25e", 1.9)
    return (P(f"M{x - w} {y}C{x - w} {y - h} {x + w} {y - h} {x + w} {y}C{x + w} {y + h} {x - w} {y + h} {x - w} {y}Z", c[0], 2.8) +
            F(f"M{x - w + 1.500} {y + .500}C{x - w + 2} {y + h - 1.600} {x + w - 2} {y + h - 1.600} {x + w - 1.500} {y + .500}C{x + w - 5} {y + 4} {x - w + 5} {y + 4} {x - w + 1.500} {y + .500}Z", c[1]) + eye(6.400 - w, 1) + eye(w - 6.400, -1))


def lid(x, y, w, h, turn, look):
    """An angry eye under its straight lid; `look`: how far to one side it looks."""
    return (f'<g transform="translate({x} {y}) rotate({turn})">' + P(f"M{-w / 2} {-h * .3}H{w / 2}C{w * .46} {h * .75} {-w * .46} {h * .75} {-w / 2} {-h * .3}Z", "#ffd25e", 1.8) +
            F(f"M{w * look - h * .24} {-h * .2}H{w * look + h * .24}V{h * .1}A{h * .24} {h * .24} 0 0 1 {w * look - h * .24} {h * .1}Z", INK) + L(f"M{-w * .56} {-h * .36}H{w * .56}", INK, 2.2) + "</g>")


IC["stamp"] = flat(24, 40, 47, BALL[1], 7) + press(24, 37.5, .90)
IC["bell"] = ("".join(L(d, INK, 7) + L(d, c, 3) for d, c in (("M12 34L8.500 40L12 45.500H15.500", BALL[0][0]), ("M20 36L22.500 41.500L19 46H23", BALL[1][0]), ("M28.500 36L26.500 41.500L30 46H34", BALL[0][0]), ("M37 34L40.500 40L37 45H41", BALL[1][0]))) +
              '<g transform="rotate(7 24 24) translate(0 -.500)">' + L("M18.500 11C17 1.800 31 1.800 29.500 11", INK, 6.4) + L("M18.500 11C17 1.800 31 1.800 29.500 11", "#a8934a", 2.4) +
              P("M24 7.500C33 7.500 35 12 35.500 19C36 26 38 30 43 33.500L42.500 37.500C32 40.500 16 40.500 5.500 37.500L5 33.500C10 30 12 26 12.500 19C13 12 15 7.500 24 7.500Z", "#4fa588") +
              F("M19 9C15 10 14.300 14 14 19C13.600 26 11.500 31 7.500 34L13 35.500C18 30 16 16 19 9Z", "#2f8f78") + F("M28 9.500C31 11 31 17 31.500 22C32 28 34 32 36 35.500L32.500 36C30 31 29.500 18 28 9.500Z", "#9adcc0") +
              P("M4.700 32.500C16 36 32 36 43.300 32.500L42.700 38C32 41.300 16 41.300 5.300 38Z", "#c0a552", 2.6) + L("M20 34L22 28L18.500 24", INK, 1.9) + "</g>")
IC["earsup"] = hare(24, 32.8, .94) + "".join(L(d, INK, 5.4) + L(d, "#ffd25e", 2.6) for d in ("M3.500 5L6.500 10M1.500 15.500L5.500 17", "M44.500 5L41.500 10M46.500 15.500L42.500 17"))
IC["plane"] = (P("M45.500 4L16 27L17.500 42.500L24 32Z", "#5f9120", 2.8) + P("M45.500 4L2.500 18L16 27Z", "#c9ef6e", 2.8) + P("M45.500 4L24 32L34 44.500Z", BALL[0][0], 2.8) +
               lid(18.4, 17.6, 11.5, 8.4, 16, .16) + lid(31.8, 20.8, 11.5, 8.4, -14, -.1))
IC["onhead"] = ("".join(L(d, INK, 6.8) + L(d, "#f5c65a", 3.3) for d in ("M6.43 35.09A20 20 0 0 1 31.97 6.22", "M41.67 14.31A20 20 0 0 1 16.77 43.47")) +
                P("M36.500 2.500L42.500 4L39.500 9Z", "#f5c65a", 2) + P("M3.500 40L9 42.500L4.500 46.500Z", "#f5c65a", 2) +
                P("M12 30C6 31 3.500 28 2.500 24.500C7 26 10 25 13.500 26.500ZM36 30C42 31 44.500 28 45.500 24.500C41 26 38 25 34.500 26.500Z", "#f3e9d2", 2.4) + P("M24 23C35 23 39 28 39 34.500C39 42 33 46 24 46C15 46 9 42 9 34.500C9 28 13 23 24 23Z", "#6f8fc4", 2.8) +
                F("M20 24.500C13 25.500 10.500 29 10.500 34.500C10.500 41 16 44.500 25 44.500C17 40 15 31 20 24.500Z", "#47618f") + P("M13.500 31.500L22 34C21.500 38 14 37.500 13.500 31.500ZM34.500 31.500L26 34C26.500 38 34 37.500 34.500 31.500Z", "#ffd25e", 1.8) +
                P("M18 43.500L19.500 39L22.500 43.500ZM30 43.500L28.500 39L25.500 43.500Z", "#fffbe6", 1.6) + press(24, 25.5, .66, 2.7))
IC["little"] = hare(16.5, 32.6, .94) + hare(38, 38.4, .60, 2.6)

# The mosquito's: his blade and what falls from it, his straw, what becomes of those he stings, and with whom he shares.
VIOLET, PLUM, MILK, DUSK = "#c300ff", "#7d0fb0", "#f3e9d2", "#c9b998"


def drop(x, y, s=1.0, line=3.0):
    """A drop of what he drinks, its point at (x, y); 17 high at 1."""
    return (f'<g transform="translate({x} {y}) scale({s})">' + P("M0 0C2.2 4 6 7.600 6 11.600A6 5.800 0 0 1 -6 11.600C-6 7.600 -2.200 4 0 0Z", VIOLET, line / s) +
            F("M-1.600 3.600C-3.300 6.600 -4.900 8.900 -4.900 11.600C-4.900 14.300 -2.900 16.200 -.3 16.400C-2.600 14 -2.800 8 -1.600 3.600Z", PLUM) + F("M1.500 7.400C3 8.600 3.900 10 3.800 11.900C3.700 12.600 2.700 12.600 2.500 11.900C2.400 10.400 1.900 9.400 1.200 8.300Z", "#ffffff") + "</g>")


def tube(y0, y1, w, pitch, shift=0):
    """Paper with a stripe that runs round it, from y0 up to y1, `w` to each side of x = 0; its left side in the shade."""
    out = F(f"M{-w} {y0}V{y1}H{w}V{y0}Z", MILK) + F(f"M{-w} {y0}V{y1}H-2V{y0}Z", DUSK)
    y = y0 + pitch + shift
    at = lambda x, up: min(y0, max(y1, y - up - (x + w) / 2))
    while y > y1 - pitch:
        for x, c in ((w, VIOLET), (-2, PLUM)):
            out += F(f"M{-w} {at(-w, 0):.2f}L{x} {at(x, 0):.2f}L{x} {at(x, pitch / 2):.2f}L{-w} {at(-w, pitch / 2):.2f}Z", c)
        y -= pitch
    return out


def bendy(x, y, tilt, long=27, w=4.9, bend=62, short=17, pitch=10):
    """His drinking straw, its lower end at (x, y): the tube, a neck in three folds, the short end with its mouth."""
    q, a, folds = [0, -long], 0, ""
    for i in range(3):
        a = math.radians(bend * (i + .6) / 3)
        q = [q[0] + 3.1 * math.sin(a), q[1] - 3.1 * math.cos(a)]
        folds += f'<g transform="translate({q[0]:.2f} {q[1]:.2f}) rotate({math.degrees(a):.1f})">' + P(f"M{-w - .6} -1.500H{w + .6}V1.500H{-w - .6}Z", MILK, 2.2) + F(f"M{-w} -.700H-2V.700H{-w}Z", DUSK) + "</g>"
    end, low = f"M{-w} 1.500V{-short}H{w}V1.500Z", f"M{-w} 0V{-long}H{w}V0Z"
    return (f'<g transform="translate({x} {y}) rotate({tilt})"><g transform="translate({q[0] + .7:.2f} {q[1] - .4:.2f}) rotate({bend})">' + tube(1.5, -short, w, pitch, 2) + P(end, "none") +
            P(f"M{-w} {-short}A{w} 1.700 0 0 1 {w} {-short}A{w} 1.700 0 0 1 {-w} {-short}Z", "#3a1a48", 2.4) + "</g>" + tube(0, -long, w, pitch) + P(low, "none") + folds + "</g>")


IC["sting"] = ('<g transform="translate(14.200 13.200) rotate(40)">' + P("M-10 -2.500H0V2.500H-10Z", WOOD[0], 2.8) + P("M-9.600 0A3.200 3.200 0 1 1 -16 0A3.200 3.200 0 1 1 -9.600 0Z", "#e0a23a", 2.8) + P("M1 -4.300L20 -3.900L28 0L20 3.900L1 4.300Z", "#e6ecf6", 3) +
               F("M1 .400L25.200 .400L19.600 2.700L1 3Z", "#9fb0cb") + P("M-3.200 -10.800Q-.600 -12.200 2 -10.800V10.800Q-.600 12.200 -3.200 10.800Z", "#e0a23a", 2.8) + F("M-3.200 3H2V10.800Q-.600 12.200 -3.200 10.800Z", "#b9781f") +
               P("M1.600 -5.600C5.600 -5.600 7.800 -3.200 7.800 0C7.800 3.200 5.600 5.600 1.600 5.600Z", VIOLET, 2.6) + F("M2 1.500C4.400 1.900 5.900 1.500 7.100 .800C6.500 3.200 4.900 4.700 2 4.800Z", PLUM) + "</g>" + drop(37.8, 31.6, .9, 2.7))
IC["straw"] = bendy(9, 45.5, 17)
# one who has to scratch himself: his eyes shut, his own claws on the bump
IC["itch"] = (P("M20 14C31 14 38 21 38 30.500C38 40 31 46 20 46C9 46 2 40 2 30.500C2 21 9 14 20 14Z", BALL[0][0]) + F("M13 17C6 21 3.500 25.500 3.500 30.500C3.500 39 10 44.500 20 44.500C24 44.500 28 43.500 30 42C18 41 9 31.500 13 17Z", BALL[0][1]) +
              '<g transform="translate(17 13) scale(1.05)">' + P("M-9.500 4C-11 -5 -7 -11.500 0 -11.500C7 -11.500 11 -5 9.500 4C4 7 -4 7 -9.500 4Z", "#ee6a6a") + F("M-8 3C-9 -4 -6 -9.300 -1.500 -10C-4 -6 -4 1 -2 5C-4.500 5 -6.500 4 -8 3Z", "#b8383f") + F("M2 -8C5.500 -7.500 7.500 -4.500 7 -1.500C4.500 -2 2.500 -4.500 2 -8Z", "#ffc0b0") + "</g>" +
              L("M8 26.600L14.700 30.500L8 34.400M28 26.600L21.300 30.500L28 34.400", INK, 2.8) + P("M11 38.500H25V42.300H11Z", "#2a1530", 1.8) + L("M34 37C43 36 46 25 39.500 14", INK, 10.4) + L("M34 37C43 36 46 25 39.500 14", BALL[0][1], 5.4) + L("M37.500 36C44 33 45.500 24 41 15.500", BALL[0][0], 2.6) +
              '<g transform="translate(32.500 9.800) rotate(70)">' + "".join(P(f"M{q - 1.9} 3L{q} 9.500L{q + 1.9} 3Z", "#fffbe6", 2.2) for q in (-4.6, 0, 4.6)) + P("M-7 -4C-7 -8 7 -8 7 -4V2.500C7 5.500 3 6 2.300 4C1.500 6 -1.500 6 -2.300 4C-3 6 -7 5.500 -7 2.500Z", BALL[0][0], 2.8) +
              F("M-5.700 -4C-5.700 -6 -3 -6.600 -1 -6.500C-3 -3 -3.500 1 -3 3.500C-4.500 4.500 -5.700 3.500 -5.700 2.300Z", BALL[0][1]) + "</g>")
# one that is empty, folded up like a carton, and the next one sees him coming
IC["thirst"] = ('<g transform="translate(12.500 45.500) scale(1.02)">' + P("M-9.500 0L-6 -4L-10.500 -7L-6 -10.500L-10 -15L-3 -17L9 -15.500L6 -10.500L10.500 -7L6 -4L9.500 0Z", BALL[0][0], 2.8) + F("M-7.200 -1.300L-3.800 -4L-8 -7L-3.800 -10.500L-7.700 -14.300L-3 -15.600L-1.500 -11L-3.500 -7L-.5 -4L-2 -1.300Z", BALL[0][1]) +
                L("M-6 -7H6.500", INK, 1.6) + L("M-4.800 -13.400L-1.800 -10.400M-1.800 -13.400L-4.800 -10.400M2 -13.400L5 -10.400M5 -13.400L2 -10.400", INK, 2) + "</g>" + ball(37, 35, 10, BALL[1]) +
                F("M33.300 31A2.700 2.700 0 1 1 33.200 31ZM40.700 31A2.700 2.700 0 1 1 40.600 31Z", "#ffefa6") + F("M33 31.200A1.300 1.300 0 1 1 32.900 31.200ZM40.400 31.200A1.300 1.300 0 1 1 40.300 31.200Z", INK) +
                P("M8 23C8 8 24 1 34 10L38 5L43 23L25 21L30 15C23 10 15 14 15 23Z", VIOLET, 2.8) + F("M9.500 22C10 12 19 6 27 8C18 10 13.500 15 13.500 22Z", PLUM))
IC["slap"] = ('<g transform="translate(-.300 -.300) scale(.86)">' + P("M20 1L25 11L35 2L34 14L46 12L38 21L47 28L36 29L39 41L28 34L21 46L18 34L6 41L10 29L1 26L10 20L3 10L14 13Z", "#ffd25e") + F("M19 6L18 16L10 14.500L14 21L6 25L14 28L10 36L19 31L21 40L24 30C16 27 15 14 19 6Z", "#dd9320") + "</g>" +
              '<g transform="translate(31 30) rotate(-30) scale(.78) translate(-26 -26)">' + P("M31 47C21 47 15.500 42 15 34L6.500 27.500C2.500 24.500 6 18.500 10.500 20.500L16.500 23.500L13.500 10.500C12.500 5 19.500 3 21.500 8L25 18.500L26 5.500C26.500 .5 33.700 .7 33.700 5.800L33.500 19L37.500 9C39.500 4.500 46 6.800 44.700 11.600L40.500 28C42 38 40 47 31 47Z", "#8fc455", 3.8) +
              F("M16.500 34C17.500 41 23 45.500 31 45.500C32 45.500 33 45.400 34 45C26 42 22.500 35.500 24.500 27L18 26L9.700 21.800C7 20.800 5 24.500 7.300 26.200Z", "#4f8a35") + L("M25 18.500L26 24M33.500 19L33 24", INK, 2.8) + "</g>")


def sip(d, ink, stripe):
    """A straw that stands in a glass."""
    return L(d, INK, 7.6) + L(d, ink, 3.8) + f'<path d="{d}" fill="none" stroke="{stripe}" stroke-width="3.8" stroke-dasharray="3 4.200" stroke-dashoffset="1"/>'


IC["drinks"] = ("<g transform=\"translate(0 .900)\">" + sip("M12 4L20 26", "#ffd25e", "#ee6a2c") + sip("M24 3L24 26", MILK, VIOLET) + sip("M36 4L28 26", MILK, "#7d7596") + P("M7.500 18H40.500L36.500 46.500H11.500Z", "#dff0f4") + F("M10.300 26H37.700L35.200 45H12.800Z", VIOLET) +
                F("M10.300 26H16.500L18 45H12.800Z", PLUM) + L("M33.500 30L32.200 40", "#ffffff", 2.2) + P("M7.500 18H40.500L36.500 46.500H11.500Z", "none") + "</g>")
IC["life"] = f'<g transform="translate(-1 -1.500)">{IC["heart"]}</g>' + drop(35.5, 20.5, 1.52)

# The Llama's: everything of his is blue and white wool. The hat he puts on them, the scarf, and what the thread does.
ROYAL, NAVY, WOOL, SHADY = "#1533ff", "#0a1eb8", "#fff8ea", "#cfc6da"


def bobble(x, y, r, n=9, line=2.8):
    """A ball of wool ends, bump by bump."""
    p = [(x + r * .88 * math.cos(2 * math.pi * i / n - 1.4), y + r * .88 * math.sin(2 * math.pi * i / n - 1.4)) for i in range(n)]
    q = r * .88 * math.sin(math.pi / n) * 1.04
    d = f"M{p[-1][0]:.2f} {p[-1][1]:.2f}" + "".join(f"A{q:.2f} {q:.2f} 0 0 1 {u:.2f} {v:.2f}" for u, v in p) + "Z"
    return (P(d, WOOL, line) + F(f"M{x - r * .1:.2f} {y - r * .82:.2f}C{x - r * .6:.2f} {y - r * .3:.2f} {x - r * .5:.2f} {y + r * .5:.2f} {x + r * .1:.2f} {y + r * .86:.2f}C{x - r * .5:.2f} {y + r * .9:.2f} {x - r * .9:.2f} {y + r * .4:.2f} {x - r * .84:.2f} {y - r * .1:.2f}C{x - r * .8:.2f} {y - r * .5:.2f} {x - r * .5:.2f} {y - r * .8:.2f} {x - r * .1:.2f} {y - r * .82:.2f}Z", SHADY) +
            L(f"M{x + r * .1:.2f} {y - r * .3:.2f}Q{x + r * .4:.2f} {y - r * .5:.2f} {x + r * .55:.2f} {y - r * .1:.2f}M{x + r * .05:.2f} {y + r * .45:.2f}Q{x + r * .25:.2f} {y + r * .15:.2f} {x + r * .5:.2f} {y + r * .4:.2f}", "#7a719a", r * .17))


def cap(x, y, s=1.0, turn=0, line=3.0, high=1.0):
    """His woollen hat, the middle of its brim's lower edge at (x, y); 44 wide and 45 high at 1. `high`: less than 1, pulled down."""
    return (f'<g transform="translate({x} {y}) rotate({turn}) scale({s} {s * high:.3f})">' +
            P("M-17 -10C-17.500 -25 -10 -35 0 -35C10 -35 17.500 -25 17 -10Z", ROYAL, line / s) + F("M-15.600 -11C-16 -24 -10 -32.500 -4 -33.400C-9 -27 -9.500 -19 -9 -11Z", NAVY) +
            P("M-16.500 -18.500C-6 -21.500 6 -21.500 16.500 -18.500L14.300 -26.500C5 -29 -5 -29 -14.300 -26.500Z", WOOL, line * .72 / s) + F("M-15.300 -19.900C-13 -20.600 -11 -21 -8.900 -21.300L-8.200 -27C-10 -26.700 -12 -26.300 -13.500 -25.800Z", SHADY) +
            L("M-3.600 -17L-.6 -13L2.400 -17M6.200 -16.600L9 -12.800L11.600 -16.200", "#0b1560", 2.2) +
            P("M-18.500 -13.500C-21.500 -13.500 -22 -10 -21.800 -6.500C-21.600 -3 -20.500 -1.600 -18 -1.200C-7 .400 7 .400 18 -1.200C20.500 -1.600 21.600 -3 21.800 -6.500C22 -10 21.500 -13.500 18.500 -13.500C7 -11.500 -7 -11.500 -18.500 -13.500Z", WOOL, line / s) +
            F("M-18.200 -12.200C-20.400 -12.200 -20.700 -9.500 -20.500 -6.500C-20.300 -3.700 -19.500 -2.800 -17.800 -2.500C-15.500 -2.100 -13.500 -1.900 -11.500 -1.700L-11.500 -11.100C-14 -11.400 -16 -11.700 -18.200 -12.200Z", SHADY) +
            L("M-15 -10L-15.200 -4.400M-9 -9.200L-9.100 -3.400M-3 -8.800V-3M3 -8.800V-3M9 -9.200L9.100 -3.400M15 -10L15.200 -4.400", "#4a4468", 1.9) + bobble(.5, -37.500, 8.4, 9, line * .94 / s) + "</g>")


def yarn(d, wide=3.6, ink=3.6, dash=3.0):
    """His thread along a line: white and blue by turns in an ink line."""
    return L(d, INK, wide + ink) + L(d, WOOL, wide) + f'<path d="{d}" fill="none" stroke="{ROYAL}" stroke-width="{wide}" stroke-dasharray="{dash} {dash}"/>'


def woven(d, wide, dash, fringe=()):
    """The scarf along a line, in broad stripes, with fringes where it ends."""
    ends = "".join(L(q, INK, 5.2) for q in fringe) + "".join(L(q, (ROYAL, WOOL)[i % 2], 2.4) for i, q in enumerate(fringe))
    return ends + f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{wide + 5}" stroke-linejoin="round"/><path d="{d}" fill="none" stroke="{WOOL}" stroke-width="{wide}"/><path d="{d}" fill="none" stroke="{ROYAL}" stroke-width="{wide}" stroke-dasharray="{dash} {dash}"/>'


IC["hat"] = cap(24.5, 46, .94, 5)
IC["scarf"] = (woven("M24 6C35 6 42 9 42 14.500C42 20.500 35 23 24 23C13 23 6 20.500 6 14.500C6 9 13 6 24 6Z", 8.4, 5.23) + woven("M21 22C20 28 15 31 14.500 38", 8.4, 4.4, ("M11 40V45.500", "M14.300 40.500V46.500", "M17.600 40.500V46")) +
               woven("M27 22C28 27 34 28 34 35.500", 8.4, 4.4, ("M30.600 38V43.500", "M34 38.500V45", "M37.400 38V43.500")) + P("M18.500 17.500C21 16 28 16 30 17.500C31 20 31 25 30 28C27 29.500 21 29.500 18.500 28C17.500 25 17.500 20 18.500 17.500Z", ROYAL, 2.8) +
               F("M19.600 18.500C21 17.700 22 17.500 23 17.400C22 21 22 25 23 28C21.500 28 20.500 27.700 19.600 27.200C18.900 24.500 18.900 21 19.600 18.500Z", NAVY))
# Two ends, each through the bow of the other: his white one lies over at both sides, the blue one in the middle.
_ONE, _TWO = "M1.500 19.500H14C20 19.500 22 11.500 29.500 11.500C36.500 11.500 39.500 16.500 39.500 24C39.500 31.500 36.500 36.500 29.500 36.500C22 36.500 20 28.500 14 28.500H1.500", "M46.500 19.500H34C28 19.500 26 11.500 18.500 11.500C11.500 11.500 8.500 16.500 8.500 24C8.500 31.500 11.500 36.500 18.500 36.500C26 36.500 28 28.500 34 28.500H46.500"
_STRAND = lambda d, c: L(d, INK, 8.8) + L(d, c, 4.6)
IC["knot"] = ('<g transform="rotate(-14 24 24) translate(24 24) scale(.95) translate(-24 -24)">' + _STRAND(_TWO, WOOL) + _STRAND(_ONE, ROYAL) +
              '<clipPath id="llamaknot"><path d="M-9 -9H15V57H-9ZM33.200 -9H57V57H33.200Z"/></clipPath><g clip-path="url(#llamaknot)" opacity=".999">' + _STRAND(_TWO, WOOL) + "</g></g>")
IC["thread2"] = yarn("M9 15C13 32 35 32 39 15", 4, 3.8, 3.2) + yarn("M7 15C8 48 40 48 41 15", 4, 3.8, 3.2) + bobble(9, 12, 8.6) + bobble(39, 12, 8.6)
# Two arms of a big one, crossed at the wrists, and the wool goes round both.
_ARM = lambda c: (P("M-6.500 36L-5 2H5L6.500 36Z", c[0]) + F("M-5 34.500L-3.700 3H-.8L-1 34.500Z", c[1]) + "".join(P(f"M{q - 2.4} -10.500L{q * 1.25} -17L{q + 2.4} -10.500Z", "#fffbe6", 2.2) for q in (-6, 0, 6)) +
                  P("M-9 -7.500C-9 -12.500 9 -12.500 9 -7.500V-1C9 5 -9 5 -9 -1Z", c[0]) + F("M-7.600 -7.500C-7.600 -9.700 -4.500 -10.300 -2.500 -10.200C-4.500 -6 -4.500 -1 -2.500 2C-5.500 1.800 -7.600 1 -7.600 -1Z", c[1]) + L("M-3 -10V-5M3 -10V-5", INK, 2.2))
IC["hands"] = (f'<g transform="translate(24 25.500) scale(.88) translate(-24 -26)"><g transform="translate(37 14.500) rotate(41)">{_ARM(BALL[0])}</g><g transform="translate(11 14.500) rotate(-41)">{_ARM(BALL[0])}</g>' +
               "".join(P(f"M{13.5 + w} {y}C18 {y + 2.4} 30 {y + 2.4} {34.5 - w} {y}C36.800 {y + 1.5} 36.800 {y + 4.5} {34.5 - w} {y + 6}C30 {y + 8.4} 18 {y + 8.4} {13.5 + w} {y + 6}C11.200 {y + 4.5} 11.200 {y + 1.5} {13.5 + w} {y}Z", c, 2.8) for y, w, c in ((20.5, 0, WOOL), (26, .9, ROYAL), (31.5, 0, WOOL))) + "</g>")
IC["blind"] = (P("M24 15C36.500 15 43.500 22 43.500 31C43.500 40.500 36.500 47 24 47C11.500 47 4.500 40.500 4.500 31C4.500 22 11.500 15 24 15Z", BALL[1][0]) + F("M12 19C8 22 6 26.500 6 31C6 39.500 12.500 45.500 24 45.500C28 45.500 31.500 44.800 34 43.500C19 43 10 34 12 19Z", BALL[1][1]) +
               P("M11 43.500C11.500 37.500 16 34.800 22.500 34.800C29 34.800 33.500 37.500 34 43.500C30.500 41.400 26.500 40.800 22.500 40.800C18.500 40.800 14.500 41.400 11 43.500Z", "#2a1530", 2.4) + "".join(P(d, "#fffbe6", 1.8) for d in ("M14.200 37.500L16.600 41.800L18.700 35.600Z", "M20.200 35.200L22.400 40.200L24.800 35.200Z", "M26.300 35.600L28.400 41.800L30.800 37.500Z")) +
               cap(23.800, 31.500, .84, -5, high=.76))

# These reach over their field: a little smaller, so that no line is cut.
for _n, _k, _x, _y in (("coldskin", .94, -.3, .8), ("nailed", .93, 0, 1.4), ("resist", .96, -.4, 0), ("sap", .96, 0, -.4), ("secondwall", .96, 0, .4), ("wildfire", .92, .2, -.3),
                       ("bell", .95, .4, -.8), ("earsup", .95, 0, 0), ("little", .95, -.2, 0), ("scarf", .95, 0, -.4), ("knot", .93, 0, 0), ("thread2", .96, .1, 0), ("hands", .89, 0, 1.2)):
    IC[_n] = f'<g transform="translate({24 - 24 * _k + _x:.2f} {24 - 24 * _k + _y:.2f}) scale({_k})">{IC[_n]}</g>'
# The menus' own.
IC["left"] = P("M22 6V16H44V32H22V42L3 24Z", "#f5c65a") + F("M20.500 38L5 24H42.500V30.500H20.500Z", "#c17c22")
IC["quit"] = P("M6 4H30V44H6Z", "#8a5a34") + F("M7.500 5.500H13V42.500H7.500Z", "#5f3a24") + P("M10 8H26V44H10Z", "#241824", 2.4) + P("M46 24L35 13V20H20V28H35V35Z", "#f5c65a", 2.8) + F("M35 31.500V26.500H21.500V24.500H44Z", "#c17c22")
IC["pause"] = P("M10 6H20V42H10Z", "#f3e9d2") + F("M11.500 7.500H14.500V40.500H11.500Z", "#b9a98a") + P("M28 6H38V42H28Z", "#f3e9d2") + F("M29.500 7.500H32.500V40.500H29.500Z", "#b9a98a")
IC["star"] = P("M24 3L30.500 17L46 19L34.500 29.500L37.500 45L24 37L10.500 45L13.500 29.500L2 19L17.500 17Z", "#f5c65a") + F("M23 8L18.500 18.500L6 20.500L15.500 29.500L12.500 42L20 37.500C15 30 17 16 23 8Z", "#c98a2a")
IC["swap"] = P("M17 4L3 14L17 24V18H37V10H17Z", "#7ecb45") + F("M15.500 21L6 14H35.500V16.500H15.500Z", "#4b952b") + P("M31 24L45 34L31 44V38H11V30H31Z", "#f5c65a") + F("M32.500 41L42 34H12.500V36.500H32.500Z", "#c17c22")
IC["crown"] = P("M4 38L2 13L14 23L24 6L34 23L46 13L44 38Z", "#f5c65a") + F("M6 36L4.500 17.500L15 26L22 13V36Z", "#c98a2a") + P("M4 38H44V44H4Z", "#e0a23a", 2.6) + P("M24 25A4 4 0 1 1 23.900 25Z", "#d8353f", 2)


for _n in IC:
    IC[_n] = re.sub(r"#[0-9a-f]{6}", lambda m: m.group(0) if m.group(0) == INK else calm(m.group(0)), IC[_n])

# One line of one tone, on a field of 20 x 20: white here, the game gives them their colour (RoadKit.Mark).
LN = {
    "town": "M2 10L10 3L18 10M4 9V17H16V9M8.5 17V12H11.5V17",
    "heroes": "M3 4C7 5.6 13 5.6 17 4C17.6 10 16 15.5 10 17.5C4 15.5 2.4 10 3 4ZM6 9.3L8.8 10.3M14 9.3L11.2 10.3M8 14H12",
    "shop": "M3 3L13.5 13.5M17 3L6.5 13.5M12 15.5L15.5 12M8 15.5L4.5 12M14 14L17 17M6 14L3 17",
    "tree": "M10 18V12M10 14L7 11.5M10 13L13 10.5M10 2.5C13 2.500 14.200 4.300 14.100 5.900C16.100 6.300 17.100 7.700 16.800 9.400C16.500 11.200 14.800 12.100 13 12H7C5.200 12.100 3.500 11.200 3.200 9.400C2.900 7.700 3.900 6.300 5.900 5.900C5.800 4.300 7 2.500 10 2.500Z",
    "fights": "M2.500 4.500L7.500 3L12.500 4.500L17.500 3V15.500L12.500 17L7.500 15.500L2.500 17ZM7.500 3V15.500M12.500 4.500V17",
    "lock": "M4.500 9H15.500V17.200H4.500ZM6.800 9V6.200A3.200 3.200 0 0 1 13.200 6.200V9M10 12V14.200",
    # Which way a hero strikes: out to one side, or to all of them.
    "forward": "M2.200 10A.8 .8 0 1 0 3.800 10A.8 .8 0 1 0 2.200 10ZM7.800 10H17.800M13.600 5.800L17.800 10L13.600 14.200",
    "around": "M9.200 10A.8 .8 0 1 0 10.800 10A.8 .8 0 1 0 9.200 10ZM10 5.800V1.200M7.900 3.300L10 1.200L12.100 3.300M14.200 10H18.800M16.700 7.900L18.800 10L16.700 12.100M10 14.200V18.800M12.100 16.700L10 18.800L7.900 16.700M5.800 10H1.200M3.300 12.100L1.200 10L3.300 7.900",
    # The four kinds of heroes, as such games sign them (Ui/RoadKit.cs, Sort): a sword, a drawn bow, a wand, the healers' plus.
    "melee": "M17.300 2.700L16.600 6.600L9.700 13.500L6.500 10.300L13.400 3.400ZM4.200 10.200L9.800 15.800M6.500 13.500L2.700 17.300",
    "ranged": "M4.200 3.300C12.400 2.300 17.700 7.600 16.700 15.800M4.200 3.300L16.700 15.800M2.700 17.300L17 3M12.900 2.800H17.200V7.100",
    "magic": "M2.700 17.300L10.300 9.700M13.300 1.900L14.700 5.300L18.100 6.700L14.700 8.100L13.300 11.500L11.900 8.100L8.500 6.700L11.900 5.300Z",
    "support": "M7.400 2.800H12.600V7.400H17.200V12.600H12.600V17.200H7.400V12.600H2.800V7.400H7.400Z",
    # Somebody new joins; what one chooses on a hero's own page: his talents, a skill (a block that goes off), a weapon (one, and not the kinds' sword).
    "recruit": "M1.600 7.400C4.800 8.680 9.600 8.680 12.800 7.400C13.280 12.200 12 16.600 7.200 18.200C2.400 16.600 1.120 12.200 1.600 7.400ZM4 11.640L6.240 12.440M10.400 11.640L8.160 12.440M16 1.500V7.300M13.100 4.400H18.900",
    "talents": "M9 17.300A1 1 0 1 0 11 17.300A1 1 0 1 0 9 17.300ZM3.300 8.900H7.100V12.700H3.300ZM12.900 8.900H16.700V12.700H12.900ZM1.500 1.500H5.300V5.300H1.500ZM14.700 1.500H18.500V5.300H14.700ZM10 17.300L6.200 12.700M10 17.300L13.800 12.700M4.700 8.900L3.900 5.300M15.300 8.900L16.100 5.300",
    "skill": "M4.200 8.400H15.800V18.200H4.200ZM10 1.800V4.800M4 3.200L6.100 5.400M16 3.200L13.900 5.400",
    "weapon": "M6.800 1.350L18.270 5.520L16.250 11.070L4.780 6.890ZM10.520 8.980L7.060 18.470",
}


def lines():
    """The line signs, one picture each."""
    body = "".join(f'<svg x="{i * SIDE}" width="{SIDE}" height="{SIDE}" viewBox="0 0 20 20"><path d="{d}" fill="none" stroke="#ffffff" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round"/></svg>'
                   for i, d in enumerate(LN.values()))
    with tempfile.TemporaryDirectory() as t:
        out = Path(t) / "lines.png"
        shoot(f'<svg xmlns="http://www.w3.org/2000/svg" width="{len(LN) * SIDE}" height="{SIDE}">{body}</svg>', out, len(LN) * SIDE, SIDE, 1, True)
        return Image.open(out).convert("RGBA")


def sheet(cell, scale, names, clear=True):
    """The signs side by side in one picture, ten in a row."""
    rows = -(-len(names) // 10)
    body = "".join(f'<svg x="{i % 10 * cell}" y="{i // 10 * cell}" width="{cell}" height="{cell}" viewBox="-1 -1 50 50">{IC[n]}</svg>' for i, n in enumerate(names))
    with tempfile.TemporaryDirectory() as t:
        out = Path(t) / "all.png"
        shoot(f'<svg xmlns="http://www.w3.org/2000/svg" width="{10 * cell}" height="{rows * cell}">{body}</svg>', out, 10 * cell, rows * cell, scale, clear)
        return Image.open(out).convert("RGBA")


def whole(im):
    """The picture without a pinhole: what nobody can reach from outside is ink (between his torn ear and his hair)."""
    a = Image.new("L", (im.width + 2, im.height + 2))
    a.paste(im.getchannel("A").point(lambda v: 255 if v > 128 else 0), (1, 1))
    ImageDraw.floodfill(a, (0, 0), 255)
    hole = a.crop((1, 1, im.width + 1, im.height + 1)).point(lambda v: 255 - v).filter(ImageFilter.MaxFilter(5))
    under = Image.new("RGBA", im.size, (26, 19, 34, 0))
    under.putalpha(hole)
    return Image.alpha_composite(under, im)


def face(names=()):
    """The heads of the four drawn by hand alone, as big and with the same line round them as the six have theirs; the hare's is the one awake, the mosquito's the proud one."""
    for key in names or ("hyena", "hare", "mosquito", "llama"):
        if key == "hyena":
            from climb_flat import face as head
            im = head(Image.open(ART / "hero_hyena@2x.webp").convert("RGBA"), "hyena")
        else:
            im = importlib.import_module("climb_" + key).menus()
        whole(im).save(ART / f"ui_face_{key}@2x.webp", lossless=True, quality=80, method=6)


def shapes(names=()):
    """A head as a dark shape with a thin lighter edge."""
    for key in names or ("stone", "fire", "ranger", "ram", "frost", "thorn", "hyena", "hare", "mosquito", "llama"):
        out = Image.open(ART / f"ui_face_{key}@2x.webp").convert("RGBA").getchannel("A")
        deep = out.filter(ImageFilter.MinFilter(7))
        im = Image.new("RGBA", out.size, (92, 84, 110, 0))
        im.paste((92, 84, 110, 255), (0, 0), out)
        im.paste((62, 56, 76, 255), (0, 0), deep)
        im.putalpha(out)
        im.save(ART / f"ui_shape_{key}@2x.webp", lossless=True, exact=False)


def main():
    if sys.argv[1:2] == ["shapes"]:
        return shapes(sys.argv[2:])
    if sys.argv[1:2] == ["face"]:
        return face(sys.argv[2:])
    marks = [n for n in LN if "ln_" + n in sys.argv[1:]]
    names = [n for n in sys.argv[1:] if n in IC] or ([] if marks else list(IC))
    if len(sys.argv) > 2 and sys.argv[1] == "look":
        big, small = sheet(120, 1, names), sheet(40, 1, names)
        look = Image.new("RGBA", (big.width, big.height + small.height + 20), (43, 37, 64, 255))
        look.alpha_composite(big)
        look.paste((90, 56, 38, 255), (0, big.height + 10, look.width, look.height))
        look.alpha_composite(small, (20, big.height + 15))
        look.convert("RGB").save(sys.argv[2])
        return
    if names:
        all_ = sheet(SIDE, 1, names)
    for i, n in enumerate(names):
        x, y = i % 10 * SIDE, i // 10 * SIDE
        all_.crop((x, y, x + SIDE, y + SIDE)).save(ART / f"ui_ic_{n}@2x.webp", lossless=True, exact=False)
    if len(names) == len(IC):
        marks = list(LN)
    if marks:
        row = lines()
        for i, n in enumerate(LN):
            if n not in marks:
                continue
            row.crop((i * SIDE, 0, (i + 1) * SIDE, SIDE)).save(ART / f"ui_ln_{n}@2x.webp", lossless=True, exact=False)
    print(len(names), "signs,", len(marks), "line signs")


if __name__ == "__main__":
    main()
