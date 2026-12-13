# Step 1 of the loop: the design sheet

For the workers of step 1 (`docs/PLANS.md`, "The loop for a hero who stays"; picture `docs/game_loop.png`). The designer said go on 2026-12-12. Everything below is Claude's call of that day unless marked, and his to undo. Numbers are starting values: the bots set the final ones in the last pass.

## What he plays

`play_blocks.bat`, a class, then one page: his build, what he owns, the road and its tiers. A road is two chains of monsters, a campfire, an end fight and a chest; then the page again. A Level 5 hero, no save (what he owns lasts until the game is closed), 15 to 20 minutes.

The question it answers: does a drop make the row play differently enough that he wants another lap?

## The feed

9 slots, a block every 1.5 s (1.3 s in a boss's second half), 6 blocks to start. Told to him on 2026-12-12 ("unless you name other numbers"); he named none.

## The road: Thornwood

| | Tier I | Tier II |
| :-- | :-- | :-- |
| Stop 1, Thornwood Path | Mossling, Thornback Boar, Mossling | the same |
| Stop 2, Deep Thornwood | Bramble Bandit, Ash Imp, Barkshell Beetle | the same |
| Campfire, Briar Wall | HP back to full, potions not | the same |
| The end | an Elite: a Hulking Thornback Boar | The Thornheart |

- Tier II: every monster is moved up the level curve the way the Spire moves a floor's monster, and carries the twist Fury (starts with War Cry), shown as its status when it arrives.
- Tier II opens after the first tier I clear.
- Three potions a road.

## What carries

- **Inside a stop**, from one monster to the next: the row, the pocket, HP, Focus, the rests of Defend, the potion and the pocket, the hero's own statuses, his swing. A dead monster's statuses go with it.
- **The next monster walks in** for 1.2 s: blocks keep dropping, kinds with no attack can be played, attacks and the weapon wait, and its first cast starts when it arrives.
- **Between stops:** HP and potions carry. The row, the pocket, the rests and the statuses start fresh.
- **A lost fight** ends the road with nothing from that run.
- **Not in step 1:** reach, ranged monsters, several monsters at once (his open call, block plan 9.2).

## The build

Three kinds in slots 1 to 3, one Special, one weapon, two charms; only from what he owns. The slot order matters: a Special's pattern and the Heavy Pouch name slots. Changed on the page, never on a road.

## What each class owns and can find

| | Warrior | Mage | Rogue |
| :-- | :-- | :-- | :-- |
| Starts with | Strike, Guard, Shout; Breaker; a sword | Fire, Wind, Support; Firestorm; a staff | Poison, Cut, Trick; Ambush; a dagger |
| Tier I chest, in this order | Bash (kind), Heavy Pouch, Scout's Horn | Frost (kind), Heavy Pouch, Scout's Horn | Bandage (kind), Heavy Pouch, Scout's Horn |
| Tier II chest, in this order | an axe, Warbreaker (Special), Sunder (kind), Echo Stone | a wand, Meteor (Special), Spark (kind), Echo Stone | Knives (kind), Death Mark (Special), Expose (kind), Echo Stone |

- A chest gives the next thing in its list that he does not own. When the list is done the chest says so.
- Kinds and Specials take their names, runs, patterns and numbers from `docs/gemini/blocks_skills_spec.md` as the start, and their old skill's icon.
- As built (jobs 2 and 2b) some numbers moved from that start: Bandage heals 5 / 10 / 16%. Chill slows the foe's casts 45% and makes it hit 15% less often. Spark and Knives bring the next block sooner on every run (0.3 / 0.5 / 0.8 s). Death Mark pushes the foe's cast back 2 s. Cut also hits 50% harder on an Exposed foe. Breaker and Warbreaker hit 50% harder on an Exposed foe.
- The rogue has no second weapon kind in the data (it needs new art); a third kind stands in.

## The weapon's kind

| Kind | What it does to the row |
| :-- | :-- |
| Sword (built) | Any run of 3 hits 15% harder. |
| Axe | Slower, heavier swings. A run of 2 hits 50% harder. |
| Staff (built) | A bolt that lands brings the next block 0.55 s sooner. |
| Wand | Quick, light bolts. A Special drops 2 blocks of the first kind. |
| Dagger (built) | Two strikes. A single block played brings the next 0.55 s sooner. |

## Charms

Block-only items, two slots, no numbers to roll in step 1.

| Charm | What it does to the row |
| :-- | :-- |
| Heavy Pouch | The bag holds 5 of the first kind and 1 of the third. |
| Scout's Horn | Every stop opens with a pair of the first kind. |
| Echo Stone | After a run of 3, the next block to drop is the same kind. |

No charm makes blocks faster or adds slots: in the bot runs of 2026-12-12 speed was raw power and slots did nothing (`docs/research/2026-12-12_genre_check_his_database.md`, section 7).

## The rule for every drop

A drop must move something the fight already counts (runs of 1, 2 and 3, Specials, Defends, seconds a monster), shown in a bot table beside the starter build. A drop that only raises the win rate is not loot.

## Where the loot stands (bots, 2026-12-13, after the strengths pass)

- By the bots 13 of 21 drops change play, 7 a little (the three Scout's Horn rows among them). For Meteor the bots cannot tell.
- Each class's first chest passes at two seeds.
- Weak: the mage's second road. Only the wand clearly changes play.
- Strengths as set in the last pass (the plain bot's win rate on the hard road against the class's start, two runs of 400 roads; the limit aimed at was 15 points): Bash +12 / +14 (its own, lighter hits), the warrior's Scout's Horn +13 / +10.5 (the pair is inside the opening six now), Frost +15 / +14, Bandage +10 / +19 and Death Mark +12 / +19 (over in one run only, left).
- Heavy Pouch stays 5 / 3 / 1 on purpose. At the starting order: warrior +17 / +16, mage -46 / -52, rogue -25 / -21; by the order of the three kinds it swings from -49 to +26 (mage). The good bot wins the hard road every time with it, and faster. A 4 / 3 / 2 bag was tried and dropped: it barely changed the row and the mage still lost 26 to 30 points.
- Nothing has been played by hand yet.

## Strengths

- **Provisional, for job 1, with the starter build.** Tier I: a normal monster falls to the good bot in 5 to 9 s and the Elite in 15 to 25 s; the plain bot wins the road 90% or more; the bot that never presses loses it 80% or more; a lap is 90 to 150 s of fighting. Tier II: plain bot 35 to 60%, good bot 80% or more.
- **One knob a side:** a scale on what block plays do, and each tier's level shift and HP scale. No kind is tuned by itself before the last pass.
- **Final strengths** were set once, after the kinds, weapons and charms existed (2026-12-13, bots only; see "Where the loot stands"). The tiers and the scale on block plays did not move, so the starter numbers above stand: tier I the plain bot 100%, a lap 83 to 138 s of fighting; tier II the plain bot 40 to 56%, the good bot 100%. Not met and left for play to judge: a normal monster takes the good bot 10 to 17 s, not 5 to 9.

## Jobs and their files

Base: `ff0de14` on `claude/unity-port`. One job at a time writes C# in the live worktree (one editor); a second writer works in its own worktree with the headless runner. The orchestrator reviews, commits and starts the next. Briefs and worker rules: `art/tests/loop/` in the unity-port worktree.

| Job | Makes | Owns |
| :-- | :-- | :-- |
| 1. Gameplay | The feed, the build as an input, the chain, the road and its tiers, the session, bots for a whole road, a headless runner in the repo | `Rules/BlockFight.cs`, `BlockBot.cs`, `Battle.Blocks.cs`, `Data/BlockData.cs`, new `Rules/Block*.cs`, `src/data/blocks.ts`, block tests, `Editor/BlockBots.cs`, `scripts/blockrun/` |
| 2. Skills and loot | The new kinds, Specials, weapon kinds and charms with their rules, the chest lists, a bot table for each drop | the same rules files after job 1, in its own worktree |
| 3. UI/UX | The page (build, owned, road and tiers), the stops between fights, the chest card, the 9-slot row | `Game/Core/BlockMode.cs`, new block screens, `Game/Ui/BlockRow.cs` |
| 4. Visuals | The next monster walking in, the campfire and chest moments, effects for the new kinds | `Game/Screens/BlockBattleScreen.cs`, `Game/Fx/BlockEffects.cs` |
| 5. Last pass | Final strengths on the bots, a played run, pictures, the Blocks build | all of the above, alone |
