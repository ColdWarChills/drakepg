# Gemini review of six pictures (2026-12-21)

Gemini 4 Neon (xhigh) was given a short description of the game, the counted market numbers from `../2026-12-20_steam_page/PAGE.md`, and six pictures (title, home room, a fight on climb 1, a fight on climb 3 from the build, climb 2 monsters and bosses, the end screen), and asked for a harsh read. Its answer, unedited. What we took from it and what we refused is in `docs/PLANS.md` (mask climb, "The review is in").

Notes from checking it: pictures 3 to 6 were stills taken at quiet moments by a test driver that never presses Defend, so "combat looks dead" and "1 timed block" say more about the stills than the game; the red circle in picture 4 is the ring that shows which mask a monster aims at; the small fox on a block marks a gifted block; the prices on the plinths exist but were hidden because the test link had opened every mask.

---

## A. Five seconds (from Picture 3 alone)

- **What a stranger thinks it is:** A slow, turn-based mobile match-3 RPG or a 2012 Flash browser battler. Nothing in Picture 3 says "real time," "action," or "roguelite buildcraft."
- **Why:** The hero is frozen in an idle pose. Zero projectiles, slash arcs, hit sparks, damage numbers, or enemy attack cues. All four enemies stand politely on the right side. The bottom row screams mobile tile-matcher.
- **Would they stop?** Almost never.
- **Why not:** The bare cream paper and gold wash buy half a second of curiosity in a dark Steam feed. Then their eyes drop to the garish flat vector blocks at the bottom, the floating white-outlined mask stickers, the empty left half of the screen, and cute moss puffballs next to a gritty boar. They tag it "unfinished mobile port" and keep scrolling.

---

## B. The ten biggest problems (ranked by sales cost)

1. **The UI and block bar kill your only selling point** *(Fixable in days)*
   - **Experience:** Shoppers see delicate watercolour paper ruined by loud MS-Paint vector shields, purple arches, spiky red crowns, mobile HP pills, and white sticker cutouts (Pictures 1–6).
   - **Why it matters:** With no publisher and no ad budget, your screenshots are your entire marketing funnel. If the art looks cheap, click-through dies before anyone reads your pitch.
   - **Concrete fix (3–5 days):** Redraw the three block frames, buttons, HP bars, and `SLOW` meter in dark hand-inked lines and loose transparent washes; strip all white sticker halos off the masks.

2. **Combat looks dead and turn-based** *(Fixable in days)*
   - **Experience:** In Pictures 3, 4, and 5, the hero stands motionless in his town pose while monsters crowd in with no visible attacks, impacts, or feedback.
   - **Why it matters:** Buyers judge real-time feel in three seconds. Static screenshots tank wishlists; in play, weak hit feedback feeds the 41.5% under-2-hour negative review rate.
   - **Concrete fix (3–5 days):** Add 2–3 frame hero cast/recoil poses, bold ink-brush spell and slash arcs from masks to targets, hit-flashes, ink splatters, floating numbers, and hand-drawn ink lines showing which monster targets which mask.

3. **No publisher and zero marketing reach** *(Needs months)*
   - **Experience:** The Steam page launches quietly, gets default queue scraps, and stalls near the 15-review self-published median.
   - **Why it matters:** 17/23 top sellers had a publisher versus 4/46 in the bottom half. Steam does not rescue good invisible games.
   - **Concrete fix (3–4 days to start):** Once Problems 1 and 2 are fixed, cut a tight 20-second gameplay GIF showing a `×1` pop merging a `×3` smash, and pitch 25–30 indie roguelite micro-publishers and Chinese co-publishers before opening the page.

4. **Too little content for $9.99 against a 12-hour hit bar** *(Needs months)*
   - **Experience:** A competent roguelite player beats all three 5-minute climbs in under an hour, unlocks most of the 10 masks inside the 2-hour refund window, and sees the bottom of the barrel. Harder repeats feel like HP padding.
   - **Why it matters:** Hit reviewers play a median of 12 hours and expect huge toyboxes (20+ characters, 30+ cards, 100+ items). At $9.99—double *Brotato* and *Vampire Survivors*—thin content invites "beat it in 45 minutes" refunds.
   - **Concrete fix (2–3 days right now; months for content):** Either drop launch price to $5.99–$6.99 or spend 3 of your 6 remaining months tripling rule-bending upgrade cards and mask-pair synergies. In a few days: expose the full upgrade/mastery depth visually on the hub and end screen so players can see what they are chasing.

5. **Real-time eye-split and the "too hectic" refund trap** *(Fixable in days for layout/assists; weeks to tune)*
   - **Experience:** Eyes bounce across four zones: `SLOW` bar top-left, twist text top-right, monsters and parries center, moving 9-block queue bottom. Players stare down to click blocks, eat hits they never saw, and rage-refund.
   - **Why it matters:** Real-time piece games cap at 103 reviews in your data, with 41.5% of negative reviews under 2 hours and 10.5% calling them "too hectic."
   - **Concrete fix (3–5 days):** Move the `SLOW` bar right onto the top edge of the block tray (or around the hero), add an auto-slow pulse when a heavy hit enters its parry window, and make RMB slow-time drop speed hard enough to act as a tactical breather.

6. **No Simplified Chinese localization** *(Fixable in days)*
   - **Experience:** Chinese roguelite players bounce off an English-only page and cannot skim real-time floor twists (`Twin leaders`) or mask traits (`Thorns: Hits leave thorns...`).
   - **Why it matters:** 21/23 top sellers ship Simplified Chinese versus 28/46 in the bottom half. It is the cheapest proven multiplier in your dataset.
   - **Concrete fix (2–4 days):** Move all UI/card/mask text into a localization file now, pick a clean ink/serif CJK font, and pay a native translator to localize the Steam page, capsule subtitle, and in-game strings (your text volume looks very small).

7. **Art-style clashes trigger "AI / asset flip" suspicion** *(Needs months for full art pass; worst outliers fixable in days)*
   - **Experience:** One screen mixes an anime RPG hero, Ghibli puffballs, glossy cartoon wisps, purple crystal Godzillas, a field-guide heron, a photo-shaded stone mask, and an MS-Paint lightning mask (Pictures 1–5).
   - **Why it matters:** Steam buyers reflexively distrust mixed art styles and call them AI mashups in reviews and forums. That stigma kills word of mouth instantly.
   - **Concrete fix (3–5 days for worst offenders):** Redraw the flat yellow lightning mask, the lineless plinths/campfire, and the worst monster outliers (wisps, heron) using one fixed ink pen weight and the exact paint style of Thorn, Fox, and Skull.

8. **Core rules are unreadable on screen** *(Fixable in days)*
   - **Experience:** In Pictures 3 and 4, Blue Owl has a *brown* `x3` chip, Skull has a *purple* `x1` chip, and Fox has a *purple* `x3` chip—clashing with their blue, purple, and red blocks. Picture 3 puts the exact same thick black border on suboptimal `×2` Skull and optimal `×3` Fox. The tiny fox head on the rightmost owl block in Picture 3 makes no sense at a glance.
   - **Why it matters:** If a new player cannot read why `×1` beats `×2` on Skull in ten seconds, they mash blindly, call the game shallow RNG, and refund.
   - **Concrete fix (2–3 days):** Replace colliding chip colors with clear role icons (shield/sword/wand), light up a block piece with an unmistakable ink-gold crest *only* when it matches that mask's best size, and show a crisp hover preview.

9. **Flat meta-hub and weak end-of-climb pull** *(Fixable in days)*
   - **Experience:** The home room (Picture 2) looks like a test scene with no visible prices, stats, or mastery tiers. The end screen (Picture 6) dumps raw jargon (`12 smashes · 7 reversals`), skips your build summary, and hides how close `+117 ink` puts you to the next unlock.
   - **Why it matters:** Roguelites survive on "one more run." Without visible unlock progress and build pride, players close the game after one climb and forget it.
   - **Concrete fix (3–4 days):** Put ink price tags, lock badges, and mastery pips directly on the plinths; add your 3 worn masks, upgrade cards, run time, and an animated ink progress bar toward the next unlock on Picture 6.

10. **The `Defend` button hogs 20% of the HUD and barely gets used** *(Fixable in days)*
    - **Experience:** A gigantic `Defend [SPACE]` box dominates the bottom right (Pictures 3, 4), yet Picture 6 shows only **`1 timed block`** across an entire winning 4-floor climb.
    - **Why it matters:** A neglected timing mechanic wastes prime UI space when ignored and spikes "too hectic" complaints when mandatory.
    - **Concrete fix (2–3 days):** Remove the giant button box and turn Defend into a tight stance ring on the hero; widen the timing window and make every timed block reward the core puzzle (e.g., spawning a block or upgrading an adjacent piece to its best size).

---

## C. What looks cheap, mobile, AI-made or unfinished (picture by picture)

- **Picture 1 (Title screen):**
  - **Bottom center (`Play`, `Settings`, `Quit`):** Flat default vector pills with crisp dark borders—looks like unstyled Unity/Godot UI.
  - **Top of the right stone tower:** Jagged vertical streaky cutoff where battlements dissolve into paper—looks like an AI generation seam or rough eraser mask.
  - **Tower vs. village horizon:** Heavily 3D-rendered symmetrical tower clashes with sketchy background houses; a sharp horizontal cutoff line runs right behind the green, skull, and fox masks.
  - **Below-right of `Settings`/`Quit`:** An orphan ochre brush smear floating over empty sketch lines.
  - **Floating masks:** Randomly pasted with no grounding; the **yellow lightning mask (mid-left)** looks like an MS-Paint doodle; the **blue owl (mid-right)** awkwardly overlaps village lineart.
  - **Bottom-right corner:** Stray grey `"Old game"` label looks like leftover dev text.
  - **`Mask Climb` title:** Flat dark-brown standard serif dropped on a blob with zero ink texture.

- **Picture 2 (Home room):**
  - **Top-left:** Raw debug text `"Open everything (test)"` under flat vector `Title` and `2000` ink pills.
  - **All 10 plinths:** Lineless muddy tan stacked rectangles with soft airbrush shadows and stray white pixel flecks underneath (under green mask, under lightning mask, plus a stray black dot left of the ram).
  - **Left 3 empty plinths:** Faint sharp polygon wireframes floating above them—looks like leftover CAD/debug guides.
  - **Campfire (center-right of hero):** Flat lineless Canva-style teardrop flame and blobby stones with a tiny lineless scroll/log.
  - **All 10 masks:** Thick crisp white sticker outlines make them look like fridge magnets; the three "worn" masks float giant-sized around the hero.
  - **Top-right banners (`I`, `II`, `III`):** Flat PowerPoint ribbons with plain sans-serif `Not won yet`; Banner I's black top bar pokes awkwardly past the ribbon's left edge.
  - **Bottom-right over tower steps:** Giant flat brown `Climb` button stamped right over the stairs.

- **Picture 3 (Climb 1 fight):**
  - **Entire bottom block row:** Cheap 2012 Flash/mobile match-3 shapes—flat blue shield, flat purple arches, loud flat red spiky crowns with yellow inner square boxes jammed around fox stickers.
  - **Bottom row, rightmost blue owl tile:** Tiny fox head clipped onto its bottom-right corner looks like a rendering glitch.
  - **Bottom-right:** Oversized cream `Defend [SPACE]` button with a tiny `HOLD · SLOW` mouse hint floating under a thin line.
  - **Under the block row:** Refill timer bar is a barely visible 2px hairline.
  - **Top-left `SLOW` meter & top-right `II` pause button:** Generic flat browser/mobile UI. (Dev buttons `F1–F6` excluded, though they share the exact same cheap pill styling as shipped buttons.)
  - **Enemy/mask HP bars and `x1`/`x3` chips:** Uniform black-bordered mobile health pills; top moss puffball's HP bar floats detached near a stray brown paint smear top-right.
  - **Arena left half:** Huge dead blank paper margin while all 4 enemies bunch on the right; hero frozen in his Picture 2 idle stance.

- **Picture 4 (Climb 3 fight):**
  - **Center-top around Blue Owl:** Flat untextured coral-red vector circle cutting across the hero's head, the owl mask, and a monster—looks like a debug collider.
  - **Upper-right behind Owl & Fox:** Dark purple crystal gorillas overlap directly behind the white-haloed masks, creating a muddy sprite pileup; the lower gorilla has an extra flat orange bar and stray sketchy lines near its arm.
  - **Top-left and right (3 peach wisps):** Glossy cartoon wisps with stray dark speckles/debris floating beside them—classic sloppy background-removal artifacts from generated sprites. Stray tiny teal dots float on the arena rings.
  - **Bottom bar:** Thick black borders from Picture 3 are gone; `Defend` turned into a flat dark-navy desktop button; `HOLD · SLOW` disappeared.
  - **Top-right (`Twin leaders`):** Floor twist buried in tiny low-contrast black text under the `0:09` clock.

- **Picture 5 (Climb 2 monsters/bosses):**
  - **Right mask slot (both halves):** The yellow lightning mask looks amateurish next to the shaded green Thorn and crystalline Ice masks.
  - **Left half, crocodile & mossy toad:** Flat neon-cyan `Frozen` triangles and flat neon-green black-outlined shard triangles look like cheap PowerPoint overlays; black `Thorns 6` and `Chill` labels sit directly on dark sprites and become unreadable.
  - **Right half, bottom-right heron:** Looks like a pasted wildlife illustration dropped beside a thunder dragon and hooded assassin.
  - **Right side enemy stacks (both halves):** Flat red mobile HP bars stack tightly and collide with sprites and status labels.

- **Picture 6 (End-of-climb screen):**
  - **Bottom buttons (`Climb again`, `Masks`, `Title`):** `Title` is shorter in height and smaller in font than the two buttons beside it—obvious broken layout.
  - **Background veil:** Faintly ghosted `Defend`, arena rings, and top HUD bleed through like a sloppy semi-transparent overlay.
  - **Middle description line:** One wide cramped paragraph of plain sans-serif (`Lv 1 · Thorns...`) with zero formatting or icons.
  - **Stats line:** Unexplained jargon (`smashes`, `reversals`) in plain text—and exposes `1 timed block` on a winning run.

---

## D. Where the pictures disagree with each other in style

- **Anime JRPG hero vs. dark-fantasy/watercolour world (Pictures 2, 3, 4, 5):** The hero looks lifted from a clean anime RPG sprite sheet; nothing around him shares his proportions, shading, or line style.
- **Four different monster games in one (Pictures 3, 4, 5):**
  - Cozy Ghibli children's book: wide-eyed smiling moss puffballs (Picture 3) and grumpy potato Bogmother (Picture 5).
  - Cartoon mobile puzzle: glossy smiling peach wisps (Picture 4) and pastel cloud wisps (Picture 5).
  - Gritty fantasy bestiary: realistic tusked boar and tiny hooded cultists (Pictures 3, 5), purple crystal Godzillas (Picture 4), and detailed thunder dragon (Picture 5).
  - Nature field guide: plain realistic grey heron (Picture 5).
- **Four different mask styles (Pictures 1, 2, 5):** Painterly ink-and-wash (Thorn, Fox, Skull), realistic/photo-shaded sculpture (Stone face, Ram, Wolf), flat MS-Paint doodle (Yellow Lightning), and sharp geometric wireframes (empty plinths in Picture 2).
- **3D-shaded tower vs. loose pencil landscape vs. lineless props (Pictures 1, 2):** Richly lit architectural stonework sits right beside rough sketched houses, which sit right behind zero-outline flat tan plinths and a flat vector campfire.
- **Organic watercolour arena vs. flat digital UI and VFX (Pictures 3, 4, 5, 6):** Hand-inked paper canvas clashes violently with opaque primary-color vector block frames, solid flat buttons, mobile HP bars, the flat red circle (Picture 4), and neon geometric status triangles (Picture 5).
- **UI drift between combat screenshots (Picture 3 vs. Picture 4):** Joined pieces wear thick black outlines in Picture 3 and thin colored outlines in Picture 4; `Defend` shifts from cream with `HOLD · SLOW` below it to dark navy with no slow hint.

---

## E. The core mechanic's three biggest risks

1. **Split-attention tunnel vision ("dying while staring at the bottom bar")**
   - **Risk:** Clicking tiles anchors the cursor and eyes to the bottom 20% of the screen while monsters attack in the middle, `SLOW` drains top-left, and twists hide top-right. Players eat unseen hits, stop using `Space` (as Picture 6's `1 timed block` already shows), and quit inside two hours calling it "too hectic."
   - **Fix:** Anchor the `SLOW` bar directly onto the top of the block tray, add strong audio + mask-glow windups before impacts, and trigger a brief automatic slow-mo beat (toggleable) when a dangerous attack enters its parry window.

2. **Sliding-tile misclicks ("the row shifted under my cursor")**
   - **Risk:** Popping a single block to merge two flanking blocks makes the queue slide in real time. One refill or shift a split second before a click casts a ruined `×1` instead of a saved `×3`. Inside the refund window, players blame clumsy controls and leave a negative review.
   - **Fix:** Add a 150–250ms click-lock grace buffer whenever tiles slide, show a clear hover preview of which tiles will merge if you pop the block under the cursor, and support keyboard quick-casts (`1–9` or left-to-right optimal piece) alongside mouse clicks.

3. **Real-time rule-table overload ("memorizing x1/x2/x3 under fire")**
   - **Risk:** Every time players swap masks, they must memorize a new optimal-size chart while dodging real-time waves. Under stress, new players panic-click every block as it spawns, never feel the build puzzle click, and churn out under 2 hours.
   - **Fix:** Make the block tray solve the lookup visually—give a piece a bold glowing ink-gold seal *only* when it matches that mask's best size (`x1`, `x2`, or `x3`), keep off-size pieces visually muted, and let RMB slow-time drop speed to ~10–15% with generous recharge so players can actually think.

---

## F. What is strong and must not be touched

- **The bare cream paper, climb-colored watercolour washes, and hand-inked concentric arena rings (Pictures 3, 4, 5):** Strip away the cheap UI overlays and this canvas genuinely looks unlike 95% of Steam roguelites. Keep the paper, the open white space, and the per-climb wash palettes (gold, moss green, ice blue).
- **The best hand-inked masks—Thorn, Fox, Horned Skull, and Owl (Pictures 1, 2, 3, 6):** Crisp silhouettes, instant color readability, real craft—especially the Thorn unlock medallion in Picture 6. Lock these four as your style bible for everything else.
- **The core loadout puzzle ("3 masks × optimal piece size x1/x2/x3"):** Deliberately pairing a `×1` mask to clear space so your `×3` masks fuse together is a genuinely smart, readable roguelite hook with real buildcraft depth. Protect this mechanic—just make it effortless to read in motion.
- **The 5-minute climb pacing and standout Climb 2 bosses (Picture 5):** A brisk 4-floor run fits Steam roguelite habits well once content deepens, and both the coiled thunder serpent (Stormcoil) and grumpy mossy Bogmother have real personality worth building around.

---

## G. If only three things could be done before the store page goes up

1. **Rebuild the block bar, buttons, HP bars, and telegraph circle in true hand-inked watercolour (and kill white mask halos).** Until the bottom 25% of Pictures 3 and 4 matches the cream-paper canvas, your one visual selling point is dead on arrival.
2. **Put unmistakable real-time combat motion on screen.** Add hero cast poses, bold ink attack arcs from masks, hit impacts, damage numbers, and ink targeting lines—and shoot store frames with enemies closing in from multiple sides so nobody mistakes it for a static turn-based Flash game.
3. **Purge every "AI / asset-flip / unfinished" red flag from the frames you show.** Unify the hero's rendering with the Thorn/Fox/Skull ink-and-wash style, redraw the MS-Paint lightning mask and lineless plinths/campfire, scrub stray sprite specks and debug labels (`Old game`, `Open everything (test)`, misaligned `Title` button), and keep mismatched outliers (peach wisps, realistic heron) off your store page until redrawn.
