# Mask Climb: critic review against our own research (2026-12-21)

Read only. Game state: worktree `codex/mask-climb` as on disk 2026-12-20/21 (rules, screens, the eight pictures in the scratchpad).
Research: `docs/research/2026-12-19_best_odds/` (DECISION, RESULT, MARKETING, DESIGN, SCEPTIC), `2026-12-20_steam_page/PAGE.md`, `what_others_do.md`, `2026-12-20_look_techniques.md`, design pack `game/`.
No database query was needed. Economy numbers: `economy.py` in this folder, a copy of `Rules/ClimbGrowth.cs`. It reproduces the +117 ink on `6_end.jpg`.
Not judged here (being built): first minutes that teach; sound and music.
Minutes are unmeasured (nobody has timed a climb), so "when" is given as a floor or a win.

---

## 1. Verdict in five lines

1. Group: PAGE.md's pool of 93 piece-fight run games. Median 27 reviews; self-published median 15; top quarter 152+; real-time piece games 6 of 93, best 103 (with a publisher).
2. As is, it lands in the bottom half of that pool, around the self-published median or below. (Base rate for the kind, stated once: 5 of 655 = 0.8%, DECISION.md.)
3. The one reason: after the first three to six wins nothing new happens. The same three upgrade cards, monsters that only walk up and swing, bosses that are bigger monsters, deeper climbs that are bigger numbers.
4. Hits in this group are played about 12 hours before the review (PAGE.md, 11 games). Repetition is the first complaint in negative reviews (537 of 5,532, what_others_do.md).
5. What works is what people see first: the paper look, the row and its x1/x2/x3, a fight that never stops. The hook may be good enough; the game behind it is too short to keep a buyer or earn a review.

---

## 2. Findings, ranked by what they cost in sales

### F1. The upgrade between floors is not a choice: the same three cards every climb
- **When:** every floor break, from the first climb (three breaks a climb).
- **What the player sees:** the next level of the three masks he wears. Same masks, same cards, same order. No draw, no build that grows by luck.
- **Evidence:** [game: `MaskClimbScreen.UpgradeCards()` offers only the worn masks' next level; `MaskClimb.Growth.cs` MaxLevel 4, so 30 level lines across all ten masks]. [research: PAGE.md, hits that print counts show 30 cards, 60 balls, 150 items, 160 abilities (5 of 11)]. [research: what_others_do.md, repetition is the first complaint, 537 of 5,532 negatives, 3x the next].
- **Designer:** level-ups must change how you play, or they are padding [article: game-wisdom, via the design advisor skill]. Here they change the numbers of a mask already chosen.
- **Fix (medium, half a day):** the cards come from a pool, using only things that already have a picture and a visible effect: a worn mask's next level, or that mask's own signature line for this climb (the mastery step 3 lines: Ranger's triple fires one more arrow, Fire's triple burns, Thorn's triple leaves 6 thorns, Storm's pair calls one more bolt, and so on), shown with the mask's face. Three cards drawn from up to six. Rules: `MaskClimb.Growth.cs` (seeded draw, a per-climb signature flag). Screen: `MaskClimbScreen.UpgradeCards()`. The player sees different cards each break.
- **Could go wrong:** the signature lines were never seen in a fight (IMPROVEMENTS 12-20), so their strength is unknown. Mastery step 3 then partly overlaps the cards: let a mastered mask's card be a level instead. Not the camp's slow/Defend/Mend knobs as cards: they are +x% with no picture. The screen file belongs to the D3 worker until handed back.

### F2. Monsters do one thing: walk up and swing
- **When:** from the first wave; by the third climb he has seen every kind.
- **What the player sees:** 23 pictures, but every one walks to the front and swings at a mask. Six kinds charge (boar, beetle, toad, drakeling, wolf, ram). Nothing else changes per monster.
- **Evidence:** [game: `MaskClimb.cs`, a monster's `Source` changes only `RushDuration` for the six chargers (lines 108-109); `MaskClimbStage.cs:617` one monster hops (drawing only)]. [research: what_others_do.md, our own ideas there: enemy armour that needs a run size; an enemy cast a pair or triple interrupts; a status a single counters]. [research: DESIGN.md, not-recommend reviews of hits name "more content" 10-17%, repetition 5-8%].
- **Designer:** difficulty from behaviour and timing, never health [shipped game: Ghost of Tsushima, via the skill]; vary one element per encounter [designer opinion: the skill's level design notes].
- **Fix (medium):** an armoured monster. A single does no damage to it but still lifts it (the launcher job stays); a pair or triple breaks the armour. It arrives as the depth rule (F4), so it stays out of the first minutes. Rules: a flag on `Foe`, set in `MaskClimb.Plan.cs`, checked where a hit lands in `MaskClimb.cs`. Cue (likely one draw call): Shell's ward picture round the monster (`MaskClimbFour.cs` draws it already). The player sees a ringed monster his single only lifts, and a pair that cracks it.
- **Could go wrong:** too many makes the single masks (Ram, Stone, Necromancer) weak. At most one a wave per depth step, three at most.

### F3. Bosses are bigger monsters
- **When:** the end of each climb; the first boss on the first win.
- **What the player sees:** the Thornheart, the Stormcoil and the Frostbinder have more health (910 / 1,150 / 1,400) and hit harder. They walk and swing like the rest.
- **Evidence:** [game: `MaskClimb.Plan.cs` BossHp and `SwingDamage`'s BossHit; no boss rule anywhere else in Rules]. Research thin: no count in our research ties boss design to sales. [designer opinion: Mike Stout via the skill, a boss tests the skills the game taught, one attack per skill, an opening that is earned].
- **Marketing (my read, not counted):** the boss is the natural peak of a clip; today the clip shows a big monster losing health.
- **Fix (large, days):** one move per boss, each a row question: Thornheart's charge that only a triple at the crest turns back; Stormcoil bringing a second heavy to the front mid fight; Frostbinder freezing one block in the row until a pair is cast next to it. Rules plus one drawn cue each.
- **Could go wrong:** a move read too late feels unfair; each needs a wind-up that does not slow the fight.

### F4. Deeper climbs are the same climb with bigger numbers
- **When:** from the first win of each climb, when the depth picker opens.
- **What the player sees:** each depth step gives monsters +30% health (3.7x at depth 10) and +15% hit (2.35x). The one rule it adds, a twist on floor 1, comes at depth 2 (floors 2-4 always have one).
- **Evidence:** [game: `ClimbGrowth.cs` DepthHealth 1+.3(d-1), DepthHit 1+.15(d-1), MaxDepth 10; `MaskClimb.Plan.cs` twist draw]. [research: RESULT.md, hits' reviewers ~7.7 h at review vs 5.6 h for others; PLANS 12-19 recount: difficulty tiers named in 30% of top-tier games vs 11%, endless mode 27% vs 9%].
- **Designer:** never raise health for difficulty; tiers should add enemies and situations, not numbers [shipped game: Ghost of Tsushima; article: Diablo 3 Torment, both via the skill]. At 3.7x, a level-1 Ranger single (22) barely marks a depth-10 boss.
- **The depth picker is our difficulty tiers:** the right thing, with the wrong content.
- **Fix (medium, Rules only plus F2's cue):** health +15% a step instead of +30%; armoured monsters from depth 2 (one a wave per step, max 3); at depth 4+ the mid boss also on floor 3. Pay per step down from +50% to +35%, so a softer climb does not empty the shop faster. Files: `ClimbGrowth.cs`, `MaskClimb.Plan.cs`.
- **Could go wrong:** untuned; depth 10 may be easy or impossible. `MaskClimbGrowthTests` (line 178 checks DepthHealth) needs updating with it.

### F5. English only
- **When:** on the store page, before any play.
- **What the buyer sees:** no Simplified Chinese, in a group where nearly every top seller has it.
- **Evidence:** [research: PAGE.md, top quarter vs bottom half: Simplified Chinese 21/23 vs 28/46; self-published 15/15 vs 16/30; median languages 10 vs 4.5]. [research: MARKETING.md, self-published with Simplified Chinese 3.06% reach the bar vs 0.41% English-only (36 of 9,250); Chinese adds ~6-18% of buyers]. [research: PLANS 12-19 recount: English only 7 of 81 hits vs 50 of 162 unsold].
- **Why fifth:** the strongest count in the pool, but a translated game that runs out after a few wins still runs out, and the count may partly follow team size.
- **Project manager:** the climb draws few letters (104 glyphs warmed at boot, `Fonts.WarmLetters`); the string count is not counted, but the climb shows little text. The cost is a CJK font, a string table and a translator.
- **Fix (large, 1-3 days plus translation):** every shown string into one table, a CJK font in the warm-up, the store text. Not tonight.
- **Could go wrong:** a poor translation draws its own complaints (bugs and polish are named in 23% of not-recommend reviews, RESULT.md).

### F6. The all-around picture shows a crowd; one monster acts, and the waves sit on one side
- **When:** every wave; the first screenshot and the first 5 seconds of a clip.
- **What the player sees:** monsters drawn round the hero, but only the front one swings; the rest queue. In climb 1 the left half of the stage is empty.
- **Evidence:** [game: `MaskClimb.cs:705`, only the pack's first monster winds up a swing (`i != 0 ... continue`); Twin leaders and Rear guard make monsters heavier or faster, not a second attacker (`MaskClimb.Plan.cs:109-112`); `MaskClimbViews.cs` comment: the rules keep one distance per monster, the view only places it]. [game: `3_fight_climb1.jpg`, all monsters right of the hero, left half empty; `4_fight_climb3.jpg`, up and right]. [research: PAGE.md, trailer: play in the first 5 seconds in 16 of 18 run-game hits].
- **The maker said it himself:** PLANS 12-20, "waves bunching lower left and right" is on his list for this view.
- **Fix (small, 1-2 h, drawing only):** spread each wave's spots round the whole ring, and turn the queue so the next attacker comes from another side. `MaskClimbViews.cs` (RingView spots). The rules stay one queue. The player sees monsters come from every side.
- **Later (large):** two attackers at once. Defend, the guard window and the launcher all read "the attacker", so it is a core rules change with its own tuning.
- **Could go wrong:** a picture of monsters on every side while one swings can read as fake in a clip; keep the store text from claiming more.

### F7. One camp step is far too cheap, and the shop's later buys are numbers
- **When:** after the first win (117 ink).
- **What the player sees:** the camp's "Two upgrades" for 8 ink. After the four masks, every buy is a bigger number on content he has seen.
- **Evidence:** [game: `ClimbGrowth.cs` hero steps 8/45/110 per thing, mastery 60/140/280, masks 60/120/180/260; `growth/hero_spot.jpg` shows "Two upgrades 8"]. [game: IMPROVEMENTS 12-20: "Two upgrades is probably the strongest buy"]. [designer opinion: GMTK via the skill, progression without power (Gungeon sidegrades, Hades story) keeps difficulty honest].
- **Fix (small, 1 h, Rules only):** "Two upgrades" first step at 120 or more; the other camp steps stay cheap. `ClimbGrowth.cs`.
- **Could go wrong:** `MaskClimbGrowthTests` may assert prices. The early climbs feel stingier; a loss still pays (keep it).

### F8. The art is machine-made and will carry the disclosure
- **When:** on the store page.
- **Evidence:** [game: IMPROVEMENTS 12-20: masks, monsters and hero made with local Qwen, `scripts/climb_art.py`]. [research: DECISION.md, AI disclosure on 37% of unsold self-published games vs 18% of hits]. [research: MARKET.md, disclosed AI art: 10 hits / 45 flops of 94]. [research: what_others_do.md, machine-made complaints name pictures 199 of 991].
- **Marketing:** the capsule, the ten masks and the three bosses carry the page; finish those by hand first.
- **Fix (large):** hand repaint or trace them. Not tonight (no new art).
- **Could go wrong:** the notice stays while any generated piece is in; the gain is in what the page and the clip show.

### F9. The name is generic
- **Evidence:** [research: PAGE.md, "Mask Climb" generic in search; "Inkmask" 0 Steam results; 17 "Ink-" titles, 6 roguelike]. [game: `MaskClimbTitle.cs`, one constant `GameName`].
- **Fix (small, 10 min):** his call, then the constant. Not a build job.

### F10. First launch: likely a window, vsync off
- **When:** the first second of the build.
- **What the player sees:** a window (likely, from the player settings; `build/settings.jpg` shows the window chosen), and vsync off with a 150 frame cap, so a 60 Hz screen can tear.
- **Evidence:** [game: `Game/Ui/ClimbSettings.cs:35` vsync defaults to 0; `Windowed` follows the start mode when nothing is saved (line 91)]. Research thin: bugs are named in 23% of not-recommend reviews (RESULT.md), but nothing counts tearing.
- **Fix (small, 30 min):** full screen at the screen's size and vsync on when nothing is saved. `ClimbSettings.cs`.
- **Could go wrong:** the frame-time log runs with vsync off; keep its start option as it is.

### F11. Status words pile up on monsters; their health bars are thin
- **When:** from the first Frost or Thorn cast.
- **Evidence:** [game: `5_monsters_climb2.jpg`, "Frozen", "Thorn", "Chill" over each other; the words come from `MaskClimbNew.cs:531-535`]. [research: what_others_do.md "Not for us": more to read per second on the row]. [DESIGNER_TASTE.md: he skips text].
- **Fix (small, 1-2 h):** one small icon per status above the bar (the thorn, chill and frost pictures exist), no words; the bar a little thicker. `MaskClimbNew.cs`.

### F12. The end screen tells the new mask in a sentence
- **When:** the first win.
- **Evidence:** [game: `6_end.jpg`, NEW MASK Thorn with a long line]. [DESIGNER_TASTE.md: he skips text].
- **Fix (small, 1 h):** the mask's picture with its job chip and x1/x2/x3 chip, as on the room's card; no line. `MaskClimbScreen.Result()`.

Checked and not a finding:
- The "full stop" on a shot's first hit (`MaskClimbPayoff.cs:222`) is only how long the struck monster flashes white (`MaskClimbStage.cs:815-817`, 12 to 85 ms). Fight time runs at 1 unless he holds slow (`MaskClimbScreen.cs:479-485`). Monsters also get a 55 ms knock pause when one is thrown into another (`MaskClimb.cs:672`), that monster only. Neither stops the fight.
- F1 to F6 buttons, "Open everything (test)" and "Old game" in the pictures are editor only (`ClimbDev.On`).
- Store wording: no gap (DESIGN.md, a blind scorer could not tell hits from the rest; PAGE.md). Nothing to fix.

---

## 3. Numbers the design gives away

| | Ours | What sellers show (research) | Thin by |
|---|---|---|---|
| Masks (the characters) | 10, wear 3 | 20 characters (PAGE.md, one printed count) | about half |
| Upgrade lines | 30 (10 masks x 3 levels), never drawn | 30 cards to 160 abilities (PAGE.md, 5 of 11 hits print counts) | 1x to 5x, and ours is not a pool |
| Items, relics | 0 | 60 balls, 150 items (PAGE.md) | none at all |
| Monster pictures | 23 (climb 1: 8; climb 2: 6 new + 2 reused; climb 3: 9) | no count in our research | - |
| Monster behaviours | 2 (walk and swing; charge) plus 2 sizes (mid boss, boss) | no count; repetition is the first complaint | - |
| Bosses | 3 (+2 mid bosses), health and hit only | no count | - |
| Twists | 6 (Stampede, Swarm, Slow hands, Twin leaders, Rear guard, Full hand); 3 drawn a climb = 20 sets | no count | - |
| Hours at review | unmeasured | 12 h median, run-game hits (PAGE.md, 11 games); 7.7 h hits vs 5.6 h others (RESULT.md) | see below |

**Builds:** 3 of 10 masks = 120 sets; 64 have a tank; 36 have one mask of each best size, 18 of those with a tank. The rules shape it: Stone is swung at first, and the row holds the three worn masks' blocks only. How many of the 120 are worth playing is not counted: no win rate per build exists. My read: the 18 one-of-each-size sets with a tank are where players settle.

**Seen everything, counted in wins:**
- Three first wins (climbs 1, 2, 3) show every monster, boss, mid boss and palette, most twists, and give Thorn, Storm and Frost.
- The four bought masks cost 620 ink: 7 wins of climb 1 (117 + 6 x 87), or 4 wins across the three climbs (117 + 176 + 234 = 527, then one more).
- My model (`economy.py`): every mask and every boss after about 4 to 6 climbs if he wins half or more.
- Everything priced costs 6,072 ink: 70 repeat wins of climb 1, 47 of climb 2, 35 of climb 3 at depth 1; fewer if he goes deep (a first win on climb 3 at depth 10 pays 1,320). The worker's log estimates everything bought around climbs 25 to 28 (IMPROVEMENTS 12-20, an assumed path). After the masks, that ink buys mastery, camp steps and depth: bigger numbers on the same content.
- Hours: unmeasured. If a climb takes about 5 minutes (a guess from 65 monsters a climb, not timed), new things end within the first hour and everything is bought in about 2 to 2.5 hours, against 12 hours of play at review for the hits. Time one real climb before trusting this.

---

## 4. Tonight's list (no new art, in build order, Rules-only first)

1. **"Two upgrades" costs like a mastery step** (F7, small): `ClimbGrowth.cs`, that one price. Rules only.
2. **Depth brings armoured monsters, not bigger health** (F4 with F2, medium): `ClimbGrowth.cs` health +15% and pay +35% a step; `MaskClimb.Plan.cs` armoured from depth 2; `MaskClimb.cs` singles lift but do not hurt it, a pair or triple breaks it; cue: Shell's ward picture round it. Update `MaskClimbGrowthTests`.
3. **Waves come from every side** (F6, small): spread spots round the ring and turn the queue's side; `MaskClimbViews.cs`, drawing only.
4. **Upgrade cards from a pool** (F1, medium): worn masks' next levels plus their signature lines for this climb, three drawn; `MaskClimb.Growth.cs` and `MaskClimbScreen.UpgradeCards()`, after the D3 worker hands the screen back.
5. **Full screen and vsync on at first launch** (F10, small): `Game/Ui/ClimbSettings.cs`.

**Later:**
- Status icons instead of words over monsters (F11): small, `MaskClimbNew.cs`.
- The end screen's new mask as picture and chips (F12): small, `MaskClimbScreen.Result()`.
- One move per boss, each a row question (F3): large, days.
- Two attackers at once (F6): large, days; core rules.
- More monster behaviours: a caster a pair or triple interrupts; a status only a single clears (what_others_do.md): medium each.
- Simplified Chinese: string table, CJK font, store text (F5): large, 1 to 3 days plus a translator.
- Hand-finished capsule, ten masks, three bosses (F8): large.
- An endless climb after the first clear of climb 3 (PLANS 12-19 recount: named in 27% of top-tier games vs 9%): medium to large.
- More masks toward 15 to 20 (PAGE.md, 20 characters; PLANS 12-19 outside summary, 12 to 15 for 1.0): large, each with art.
- The name (F9): his call, then 10 minutes.
- Time a real climb and a first hour (play record), and one bot run per depth: medium, before more economy tuning.

---

## 5. Do not touch

- **The block row and its x1/x2/x3** (fixed). The numbers make each size its own thing: a test asserts a gap of a third or more for every mask (IMPROVEMENTS 12-20, the 1+1+1 / 2+1 / 3 table).
- **The paper look and an ink per climb.** His words after playing: "I like the visuals of the map"; he picked the all-around view with paper on (PLANS 12-20).
- **The fight never stops** (no refused clicks, waves walk in, cards up in half a second): his rule, and it makes the row read as action.
- **A loss still pays ink.** Every run counts [designer opinion: GMTK on roguelite persistence, via the skill].
- **Jobs and best sizes as chips, not text.** Already "shown, not explained".
- **Test things hidden from players** (`ClimbDev`) and the seeded rules with their 73 tests: the base every fix stands on.
- **The store text.** No gap in wording (DESIGN.md, PAGE.md); spend the time on languages and the capsule.

---

## Could not check

Feel, motion, sound, hit timing (stills only). How long a climb takes. Win rates per build and per depth; whether depth 10 can be won. The first-minutes work (D3). A plain start of the Windows build. The designer's review notes (`docs/review/notes.json` held nothing on the climb; the climb's review entries were not read). Every fix in tonight's list is untuned.
