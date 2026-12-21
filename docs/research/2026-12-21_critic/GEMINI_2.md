# Gemini, a second look after the fixes (2026-12-21)

Gemini 4 Neon (xhigh) was shown four pictures of the game after the night's fixes (a fight on climb 1, a fight at depth 2 with armour and status icons, the upgrade cards, the end of a won climb) with the list of what had changed. Its answer, unedited. What was built from it and what was left for the designer's eyes is in `docs/PLANS.md` (mask climb, "The review is in").

Notes from checking it: the pictures are stills taken at quiet moments by a test driver, so "nothing is moving" cannot be judged from them; the flat block fills, the plain health bars, the bare arena and the mixed drawing styles are look calls left to the designer; the new mask's line on the end screen is there on hover.

---

### A. Five seconds (Picture 1 alone)

- **First read:** A free-to-play mobile auto-battler / *Crusaders Quest* clone ported to PC with placeholder UI.
- **Better or worse than "slow mobile match-3"?** Only marginally better, and no better for $9.99 sales.
- **Why:** The bottom row no longer reads as Candy Crush—it reads as a mobile skill-chain bar, and `SPACE` hints at PC—but the harsh flat red/blue/purple blocks, sterile vector health bars, and giant thumb-sized `Defend` box still scream mobile port.
- **Bigger problem:** Nothing is moving. The hero stands stiffly, three giant heads float around him, and four monsters park on a beige stain. Nobody scrolling Steam would guess this is a fast, real-time timing roguelite.

---

### B. What landed and what did not

- **Monsters on both sides (Pictures 1, 2):** Half-landed—breaks the one-sided pileup, but Picture 1 is still lopsided (1 left, 3 right) and the boar's snout jams right into the skull mask's purple `x1` chip.
- **Round status icons beside health bars (Picture 2):** Landed on clutter, failed on legibility—way cleaner than floating words, but the `4` (boar thorns) and `2` (orange moss ball curse) are microscopic, the boar's thorns badge hits the skull's horn, and the blue upward spear above the top moss ball does not read as "charging."
- **Red brush-stroke targeting ring (Pictures 1, 2):** Did not land—around the top blue mask in Picture 1 it still reads like a soft aura or selection halo, and nothing shows *which* of the four monsters is aiming at it.
- **Thick gold rim on best-size pieces (Picture 1):** Half-landed—your eye snaps right to the blue triple, but the outer gold/brown frame cuts straight through the bottom of its own `×3` text, crowds its neighbours, and spills over the brown bar underneath.
- **Chips carry a job mark (Pictures 1–4):** Did not land cleanly—colouring the chip by job puts a purple badge beside the red fox and a brown badge beside the blue owl (Picture 1), fighting the block tray's colour coding; Picture 4 then breaks the grammar by splitting `[sword]` and `[x3]` into two different pills.
- **Slow meter moved near Defend (Picture 1):** Did not land—it floats detached *above* the squiggly divider line in the arena, misaligned with the `Defend` box, with no `[RMB]` or mouse icon to explain how to use it.
- **Wave words moved under the hero (Picture 1):** Half-landed—off the monsters now, but `WAVE 1 / 3` has a muddy pale drop-shadow sitting over the arena's compass lines and repeats `FLOOR 1/4 · WAVE 1/3` in the top-right corner.
- **Upgrade cards dealt from a pool (Picture 3):** Did not land clearly—two Necromancer cards on Floor 1 make the pool look tiny, and nothing explains how `Necromancer  Lv 2` differs from `Necromancer  This climb` when the subtitle says *"Choose one upgrade for this climb."*
- **End screen shows new mask, chips, and ink bar (Picture 4):** Half-landed—showing `Thorn` is much better than text, but it never says what `Thorn` does, splits the two chips inconsistently, and the solid brown ink bar has no unfilled track or `X / Y` count so you cannot tell how close you are to the grey mask.
- **Music and sounds:** Cannot judge from stills.

---

### C. Seven biggest remaining problems (ranked by cost in Steam sales)

1. **Zero visible combat energy—looks frozen and dull (Pictures 1, 2).**
   A real-time roguelite that looks like a static turn-based idle screen loses 80% of Steam shoppers in two seconds.
   **1–2 day fix:** Add a 2-frame hero cast lunge, inked arrow/soul trails, watercolour splatter hits, brief enemy white-flash + knockback, and enemy lean-in wind-ups; take store shots mid-volley.

2. **Flat mobile-vector HUD and block tray kill the watercolour selling point (Pictures 1, 2).**
   The bottom quarter of the screen is harsh MS-Paint red/blue/purple polygons, 1px-bordered HTML health bars, and a massive mobile `Defend` rectangle.
   **1–2 day fix:** Keep the block silhouettes, replace flat fills with muted watercolour washes and rough inked outlines, restyle health/cast/slow bars as brush strokes, and shrink `Defend [SPACE]` + `Slow [RMB]` (with a mouse icon) into one tight ink-framed corner cluster.

3. **The arena looks like a blank prototype, not a place (Pictures 1, 2).**
   "Thornwood" is a tan smudge with grey circles on bare cream paper—reads as missing environment art rather than intentional minimalism.
   **1–2 day fix:** Paint a low-contrast ink-and-wash perimeter vignette per floor (brambles, gnarled roots, and soft wash corners for Thornwood; stone bridge wash for The Crossing) that frames the fight without competing with sprites.

4. **Art-style clash triggers "asset flip / AI patchwork" suspicion (Pictures 1, 2, 4).**
   Steam buyers instantly distrust mixed art: realistic boar, kawaii dot-eyed moss balls, gritty hooded rogue, RPG-Maker-ish hero, crisp animal masks, painterly realistic human faces (`Thorn` and the stone mask in Picture 4), and neon sci-fi armour brackets/triangles (Picture 2).
   **1–2 day fix:** First kill the worst offenders: replace the neon cyan armour brackets with hand-inked jade/iron shield plates (with a clear `×2+` crack mark), replace the green/blue programmer triangles on monsters with inked wash effects, and give `Thorn` and the hero the same bold dark-ink contour and stylized eye/brow linework as the owl/fox/skull.

5. **Upgrade cards and victory screen look like a Bootstrap web form (Pictures 3, 4).**
   Your build-craft and win screens belong on your Steam page; right now they look like SaaS pricing tiers (`Choose` buttons in 2px boxes) and a bare debug dialog with three dull brown lozenges.
   **1–2 day fix:** Give cards deckled ink borders and a soft mask-coloured watercolour wash, cut the `Choose` buttons (click the whole card + hover lift), give the bottom `Next` floor banner a clean solid backing off the faded blocks, and add a compact run-build summary + dominant primary `Climb again` ink button on Picture 4.

6. **Real-time readability breaks under speed (Pictures 1, 2).**
   Unlinked red targeting ring, job-coloured chips clashing with mask colours, clipped `×3` label, tiny status numbers, and neon armour that never signals "needs pair/triple" will cause demo bounce and refunds.
   **1–2 day fix:** Draw a thin curved red-ink telegraph arc from the attacking enemy to its target mask's ring; colour each chip to match its *mask* (let the sword/sparkle icon show job); pad the gold rim cleanly below `×3`; stamp `×2+` on armoured enemies; enlarge status counts inside dark high-contrast pips.

7. **Opaque progression and build rules deflate excitement (Pictures 2, 3, 4).**
   `CLIMB 1 DEPTH 2 · FLOOR 1/4 · WAVE 1/3` is four-layer dev jargon, `Lv 2` vs `This climb` is confusing without stat deltas, `Thorn` unlocks with zero description, and the ink bar has no scale.
   **1–2 day fix:** Trim top-right to `FLOOR 1/4 · WAVE 1/3` (tuck Climb/Depth into a small icon/tag), show `2 → 3` deltas and plain labels (`Mask level` vs `Run perk`) on cards while avoiding duplicate masks in Floor 1 drafts, add a one-line power description under `Thorn`, and add a pale track + `117 / 150` (or `Ready`) label to the ink bar.

---

### D. What still looks cheap, mobile, AI-made, or unfinished (by picture)

**Picture 1**
- **Cheap / mobile:** Saturated flat red, blue, and purple block polygons across the bottom; crisp 1px-outlined neon-green/salmon/orange pill bars over masks and monsters; oversized empty `Defend` box bottom-right; plain `II` pause square top-right.
- **Unfinished:** Gold triple rim slicing through the `×3` label and overlapping the thin brown bar below it; detached `SLOW` bar floating above the divider line with no `[RMB]` prompt; muddy double-shadow on `WAVE 1 / 3` over arena rings; tan blob background with no "Thornwood" art; boar's nose nearly touching the skull's `x1` chip.
- **Mixed / AI-ish vibe:** Four different art styles sharing one arena—wildlife-book boar (left), cute anime moss balls (right), gritty dark rogue (upper-right), stiff small hero (centre).

**Picture 2** *(ignoring the older centre banner, top-mask overlap, and old SLOW spot)*
- **Cheap / programmer art:** Glowing neon-cyan crescent brackets around the upper-left moss ball (the right arc clips the boar's HP bar); three flat lime-green triangles pasted onto the boar's head; three crude blue polygon spikes stuck on the top moss ball.
- **Mobile / unfinished:** Crisp white flat-vector status circles with unreadable tiny `4` and `2` counts; boar's thorns icon colliding with the skull's horn; identical copy-pasted hooded rogues (upper-right and lower-right) and hue-shifted orange moss ball; four-tier jargon string `CLIMB 1 DEPTH 2 · FLOOR 1/4 · WAVE 1/3` top-right.

**Picture 3**
- **Cheap / mobile / web-form:** Three plain cream boxes with 2px solid blue/purple CSS borders, large blank margins, bright flat `Choose` pill buttons, and sterile wireframe `[1]`/`[2]`/`[3]` corner boxes.
- **Unfinished:** `Next · The crossing · Slow hands` and `Blocks come a quarter slower.` sitting straight on top of the faded red/blue/purple blocks at bottom-centre; missing dot separator in `Ranger  This climb` and `Necromancer  Lv 2`; two Necromancer cards on Floor 1 making the pool look thin; unclear difference between `Lv 2` and `This climb`.

**Picture 4**
- **AI-made / mismatched:** The `Thorn` green human face inside a flat green circle—and the realistic grey stone face at the right of the ink bar—look like standalone painterly AI prompts pasted in next to the crisp inked animal masks from Pictures 1–3.
- **Cheap / mobile:** Three identical flat muddy-brown rounded web buttons (`Climb again`, `Masks`, `Title`) with thin black borders; tiny circular inkpot notification dot awkwardly tacked onto the corner of `Masks`, nearly touching `Title`.
- **Unfinished:** Solid brown ink bar with no unfilled track and no `X / Y` cost readout; `[sword]` and `[x3]` split into two mismatched pills under `Thorn`; no explanation of what `Thorn` does; empty cream void with no victory run summary or build card.

---

### E. What is strong and must not be touched

- **The three animal masks (owl, skull, fox in Pictures 1–3):** Sharp silhouettes, instant read even shrunk down in the bottom row, and genuine ink-and-wash personality.
- **The bright cream-paper palette (all 4 pictures):** In a Steam feed drowning in muddy dark roguelites, a clean light-paper game stops thumbs. Keep it bright.
- **The shaped, merging block silhouettes (Pictures 1, 2):** Flame-top, arch-top, and shield-bottom pieces fusing into joined pairs/triples is smart, colourblind-friendly design—keep the shapes and `NEXT` slot, just repaint the fills.
- **The warm brown serif headings and terse writing (Pictures 3, 4):** `The Thornheart falls`, `Strengthen a mask`, and `Three souls at once, not two.` read crisp, literary, and confident.
- **Overall screen restraint:** You resisted drowning the arena in numbers, damage spam, and sidebars. Keep that breathing room as you add real combat juice and painterly craft.

---

### F. If only three things could be done next

1. **Put motion, impact, and clear targeting into the fight.** Add inked attack trails, watercolour hit splashes, hero cast motion, enemy wind-ups, and a curved red-ink telegraph line connecting each attacker to its target mask's ring.
2. **Repaint the UI and block tray into real ink-and-watercolour.** Replace the flat primary block fills, vector HP/Slow bars, giant `Defend` box, SaaS `Choose` cards, and brown victory buttons with textured pigment washes and hand-inked borders—fixing the clipped `×3`, missing `[RMB]` cue, and overlapping `Next` floor text in the same pass.
3. **Give the arena a real watercolour setting and replace the worst art/VFX outliers.** Paint subtle inked Thornwood framing around the arena edge, swap the neon cyan armour brackets (adding a `×2+` cue) and programmer triangles for inked painterly effects, and bring `Thorn` into the same bold-ink style as the animal masks.
