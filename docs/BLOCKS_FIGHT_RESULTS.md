# Block fight playtest · 12 December 2026

Double-click `play_blocks.bat`, choose **Block fight**, then pick a hero and encounter. Each attempt starts at level 5 with three potions. The story save and quest progress stay separate. The usual `play.bat` still opens the story build.

- Click a group to play it. Pulling one out of the middle lets the neighbours join. Hover over a group to see what it does.
- In **Pocket**, drag one block up at least 60 design pixels and release. A red X marks a wrong block. Click it to discard. Click the Special once the three sockets are filled.
- Toggle **Special** at the top for **Board**. Click the Special when its pattern appears side by side under the gold bracket.
- Hold right mouse or Space to slow the fight. At normal speed, triples and Specials gain 15%. Aim for the gold section of the enemy cast bar when you press Defend.
- Esc pauses the fight. The end sheet shows timing, HP, runs, Specials, pocket use, discarded or lost blocks, potions, Slow-Mo, Defends and Root Crush blocks.

## Bot results

Each cell gives win rate and mean real seconds across 200 runs including losses. The last two columns give counts per fight. The two modes share seeds. In Unity choose **Drakepg → Block fight → Run 7200 fights** to reproduce the report with game time, surviving HP and Slow-Mo share.

| Mode | Foe | Hero | Hands off | Plain | Good | Good bot Specials | Good bot clean Defends |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Pocket | Boar | warrior | 100% / 28.7s | 100% / 13.5s | 100% / 12.4s | 0.4 | 1.2 |
| Pocket | Boar | mage | 100% / 33.5s | 100% / 14.8s | 100% / 11.4s | 0.6 | 1.1 |
| Pocket | Boar | rogue | 100% / 23.9s | 100% / 12.1s | 100% / 11.5s | 0.4 | 1.0 |
| Pocket | Boss | warrior | 0% / 32.6s | 71% / 58.4s | 100% / 51.2s | 2.0 | 7.0 |
| Pocket | Boss | mage | 0% / 31.1s | 66% / 75.5s | 100% / 66.8s | 2.9 | 9.3 |
| Pocket | Boss | rogue | 0% / 33.7s | 73% / 51.2s | 100% / 49.7s | 2.0 | 6.7 |
| Board | Boar | warrior | 100% / 28.7s | 100% / 12.3s | 100% / 10.4s | 0.2 | 0.9 |
| Board | Boar | mage | 100% / 33.5s | 100% / 12.6s | 100% / 11.1s | 0.1 | 1.0 |
| Board | Boar | rogue | 100% / 23.9s | 100% / 11.1s | 100% / 9.4s | 0.2 | 0.9 |
| Board | Boss | warrior | 0% / 32.6s | 56% / 62.9s | 100% / 56.3s | 0.5 | 7.6 |
| Board | Boss | mage | 0% / 31.1s | 29.5% / 78.5s | 100% / 78.2s | 0.8 | 11.0 |
| Board | Boss | rogue | 0% / 33.7s | 70.5% / 55.6s | 100% / 53.4s | 0.6 | 7.3 |

## What to check with a human player

1. **Can a new player set up a Board Special?** The plain bot spends the leftmost run as soon as it has two blocks. That leaves very few chances for a three-block recipe. It wins 29.5% as a Board mage versus 66% with Pocket. Try highlighting the first two matching slots and showing the missing icon when it is next in the feed.
2. **Does Defend leave a real choice?** The good bot wins every boss fight, averaging 6.7–11 clean blocks. Try reserving the cooldown refund for red casts, then compare how often players save Defend for Root Crush.
3. **Is there enough to do between drops?** Hands off always beats the Boar. Time the stretches with an empty row during three forest fights per class. Test a two-second feed before adding three slots. Watch for free Focus and faster kills.
4. **How long should the boss last?** The good warrior and rogue average 49.7–56.3 seconds across the two modes, under the 60-second floor. Both modes show this. Keep the written values until the human run shows whether the timing feels short.

## Method and limits

The simulation calls the C# rules at 0.1-second decision intervals. Combat advances in slices of at most 1/60 s. Each class wears the armor in the class table. The mage's Novice Robe gives 2 physical defense. The pinned math tests use 3 as specified. Heroes start at 134 / 130 / 122 HP and 18.5 / 14 / 14.5 average base damage for warrior / mage / rogue.

Hands off uses the weapon alone. Plain drinks with 48 HP missing, attempts half of heavy blocks and sometimes pockets a matching block or fires a ready Special. Good drinks with 42 HP missing, times every damaging cast, joins runs, banks matching singles, uses Specials and briefly holds Focus before heavy casts. It spent under 5% of real boss time in Slow-Mo. Human reaction time, wrong drags and fatigue remain unmeasured.

The Boar target was 10–20 seconds for the good bot and two to three times as long hands off. The Board rogue averaged 9.4 seconds and the Board mage's hands-off ratio was 3.02. On the boss, Pocket met the plain win-rate band and class spread. Board missed both. Both modes met the hands-off and good win-rate goals. No timing or damage values were adjusted to force the targets.

## Claude's check, 2026-12-12 (code `ff0de14`)

The build and the table above are by ChatGPT's model, made from `docs/BLOCKS_FIGHT_PLAN.md`. Claude ran the checks again:

- The table above comes out the same to the last digit from the committed rules, compiled outside the editor (7,200 fights).
- 445 of 445 Unity tests pass. The 2,064 save checks and the type check pass. The data export gives the committed file.
- The delivered game (`play_blocks.bat`) starts and shows the Block fight title. No fight was clicked through in it by Claude. The stills and the clip in `art/tests/blocks` are from the editor; the Windows screenshots there are all black.

The same bots, with one thing changed each time (The Thornheart, Pocket, 200 fights a cell, warrior / mage / rogue). The bots press at the exact moment every time, so their results are a ceiling, not a person.

| What changed | Plain bot wins | Good bot wins | Good bot, seconds |
| :-- | :-- | :-- | :-- |
| As built: 6 slots, a block every 3.0 s | 71 / 66 / 73% | 100 / 100 / 100% | 51 / 67 / 50 |
| A block every 2.0 s (1.7 s in the second half) | 97 / 97.5 / 86.5% | 100 / 100 / 100% | 39 / 54 / 39 |
| 9 slots, a block every 1.5 s (1.3 s), 6 to start | 100 / 98.5 / 98.5% | 100 / 100 / 100% | 30 / 44 / 30 |
| Defend gives no cooldown back at all | 71 / 66 / 73% | 98.5 / 99.5 / 94.5% | 51 / 67 / 49 |

What they say about the four points above:

1. **Board.** No bot measures it. Neither bot lines a recipe up (the good bot saves blocks for a Special only with Pocket), so the 29.5% and the 0.5 to 0.8 Specials a boss fight on Board are what falls into place by chance. How often a person fires a Board Special, only play can tell.
2. **Defend.** Even with no refund at all the good bot wins 90 to 99% (Pocket 94.5 to 99.5%, Board 90.5 to 97%), so the milder change proposed above (a refund only on heavy hits) does less. The cause is the 6 s cooldown, shorter than the 7.6 s between the boss's moves, so every hit can be defended. Only the hit before Root Crush would become a choice.
3. **A faster feed.** It cannot go in alone. At a block every 2 s the plain bot wins 87 to 98% and the boss falls in 39 to 54 s; with nine slots at 1.5 s it is 98 to 100% and 30 to 44 s, and the Boar falls in 6 s. More blocks is more damage, so the boss's HP or the strength of runs is set again in the same step.
4. **Boss length.** A real miss, a small one. That hands off beats the Boar is the plan's own target (at least 90%), not a fault.

Not measured by any bot: whether slowing time is worth holding. The good bot holds it 3 to 4% of a boss fight.

## The level 1 mage's first fights, 16 December 2026

Measured with `OpeningReport.Stages`, `Patrols` and `Thornheart` (`unity/Assets/Scripts/Rules/OpeningReport.cs`, run through the Unity MCP's `execute_code`). The hero is built the way the game builds him: `OpeningRun.NewMage`, Thornwood won by the bot and collected, then the bridge the same way (a pool of 10 such heroes, used in turn). The bots drink below 40% HP (their own rule, 48 HP missing, was set for a 130 HP hero). Each stage has one fixed deal, so the rates move only with the bot's reaction times. 200 runs a row unless said.

**What the route gives.** Thornwood's 284 XP takes him from level 1 to 3; the bridge's 441 to level 4 (275 / 400). Every book he played gains one win a clear, so he reaches town with Fire, Wind and Frost at level 2, 2 Health Potions and his Heartwood Staff. A patrol pays the met monster's own XP, the same as the line before it (18 / 35 / 30 XP a win in the three zones, with or without patrols), so patrols cost no levels a fight, only time: a fight there took 2-4 s before and takes 15-16 s now (waves, below). The shortest walk to the Thornheart (Brindlemoor, Thornwood Path 3 monsters, Fallen Oak 2, Woodcutters' Clearing, Deep Thornwood 3, Briar Wall) is 8 fights: 5 x 18 + 3 x 35 = 195 XP. With the bridge played: 275 + 195 = 470 of 400, so he meets the Thornheart at level 5 (70 / 559), his books at 2 + 8 = 10 wins, level 4. With the bridge skipped (nothing makes him play it): level 3 at 93 / 259, plus 195 = level 4 (29 / 400), books 1 + 8 = 9 wins, level 3. Before patrols these fights paid the same, so the same levels. (By arithmetic only, not run: had the old level 5 test hero collected the same stage XP, he would have reached town and the Thornheart at level 6.) Warrior and rogue never meet patrols: the prize `opening:wood` is only given by `OpeningRun.Collect`, which only the mage's start reaches.

**The opening** (no paths chosen unless said)

| Stage | Bot | Hero | Won | Seconds | HP left (lowest) | Runs hit | Hits | Potions | Lost to (roster place) |
| :-- | :-- | :-- | --: | --: | --: | --: | --: | --: | :-- |
| Thornwood | Plain | L1, books 1 | 99.5% (100% on seeds 5000) | 19.1 | 63% (7%) | 99% | 4.8 | 0.51 | 11 Barkshell Beetle x1 |
| Thornwood | Good | L1, books 1 | 100% | 18.4 | 75% (41%) | 100% | 3.3 | 0.09 | |
| The bridge | Plain | L3, books 2 | 90.0% (91.5% on seeds 5000) | 23.1 | 51% (4%) | 100% | 7.4 | 0.83 | 16 Hedge Troll x8, 11 Beetle x6, 17 Bandit x6 |
| The bridge | Good | L3, books 2 | 100% | 21.3 | 66% (39%) | 100% | 5.2 | 0.10 | |
| The bridge, paths chosen (the first of each) | Plain | L3, books 2 | 98.5% | 20.9 | 57% (1%) | 100% | 5.5 | 0.49 | 16 Hedge Troll x3 |

**Patrols, in waves** (corrected the same day; the route hero at full HP, 200 fights a row, seeds 60000)

The first patrols (one met monster at 7 to 15 times its HP, 3-4 followers) made the leader a sponge and are superseded: a patrol is now the met monster (about 2.5 times its HP, the only one that pays) and the zone's own monsters in three waves. The first wave walks in with it; each later one sets out 4 s after the one before (`every`), at once if the line is empty, never more than 5 on screen (the opening's stream clock, `BlockMain.Start` gives the first of a wave that gap). `followerHp` makes the followers a little sturdier where the waves alone were too short.

| Zone | Bot | Won | Seconds (shortest) | HP lost a fight | Potions | Monsters | Most on screen | Leader in front | Longest monster a fight (longest of all) | XP a win |
| :-- | :-- | --: | --: | --: | --: | --: | --: | --: | --: | --: |
| Thornwood | Plain | 100% | 15.8 (11.8) | 14% | 0.02 | 10 | 5 | 2.9 s | 4.4 s (6.5) | 18 |
| Thornwood | Good | 100% | 14.9 (11.8) | 7% | 0 | 10 | 5 | 3.4 s | 4.9 s (7.2) | 18 |
| Deep Thornwood | Plain | 100% | 16.0 (12.3) | 12% | 0.03 | 8 | 5 | 5.2 s | 5.9 s (10.6) | 35 |
| Deep Thornwood | Good | 100% | 15.4 (11.4) | 4% | 0 | 8 | 5 | 5.4 s | 6.1 s (9.2) | 35 |
| Bramble Hideout | Plain | 100% | 15.9 (12.1) | 17% | 0.08 | 9 | 5 | 5.2 s | 5.4 s (9.9) | 30 |
| Bramble Hideout | Good | 100% | 15.2 (10.9) | 6% | 0 | 9 | 5 | 5.3 s | 5.6 s (8.0) | 30 |
| Superseded: one fat leader (`hp` 15 / 7 / 10) | Plain | 100% | 18.0 / 18.9 / 20.3 | 20 / 20 / 26% | | 4 / 5 / 5 | | most of the fight | | 18 / 35 / 30 |
| Before patrols (the prize taken away) | Plain | 100% | 1.8 / 3.9 / 3.0 | 0% | 0 | 2-3 | | | | 18 / 35 / 30 |

On seeds 5000 the plain bot's rows are 100% / 16.0 s / 16%, 100% / 16.1 s / 13%, 100% / 15.9 s / 16%. A hero who skipped the bridge (level 3, 110 HP) wins the Thornwood patrol 100%, 16.5 s, 22% lost. "Longest of all" is the one slowest monster in 200 fights; the average fight's slowest monster is 4.4-5.9 s. Fights with any one monster over 8 s in front of the plain bot (200 a zone, seeds 60000): Thornwood 0; Deep Thornwood 8 (4%: an Ash Imp leader 3 of 44, a follower 5); Bramble Hideout 7 (3.5%: all a Bandit leader, 7 of 165, which averages 5.5 s). Only the leader's seconds are tied to a name (a monster that falls on the way, not in front, has no time). The Ash Imp resists Fire fully (100) and at 2.5 took the plain bot 10.9 s as a leader every time, so it leads at 1.5 (`leaderHp`, now 6.2 s); the rest lead at 2.5. `followerHp` 1.8 in Thornwood means a Boar follower has about a Mossling leader's HP.

Rooms fought back to back, HP and potions carried (plain bot, 200 rooms): Thornwood Path's 3 patrols 100% cleared, 70% HP left (lowest 15%), 0.22 potions, 47 s; skipped bridge 100%, 61% (lowest 5%), 0.55 potions; Deep Thornwood's 3 100%, 74% (lowest 19%); Bramble Hideout's 2 100%, 71% (lowest 11%).

**Book levels in wave patrols** (plain bot, all three books at one level)

| Books | Thornwood | Deep Thornwood | Bramble Hideout |
| :-- | :-- | :-- | :-- |
| Level 1 | 16.1 s, 16% lost | 16.3 s, 14% | 16.2 s, 19% |
| Level 3 (Fire's chain on) | 14.5 s, 7% | 15.1 s, 6% | 14.9 s, 9% |
| Level 5 | 13.8 s (shortest 10.3), 5% | 14.6 s (11.0), 5% | 14.4 s (10.3), 8% |
| Level 5, paths chosen | 12.1 s (7.9), 3% | 14.0 s (10.3), 4% | 12.8 s (9.4), 5% |

(Deep Thornwood and Bramble Hideout columns at the committed numbers; Thornwood's at `cast` 0.65, which its committed 0.72 changes by under 0.2 s in the main table.) All won 100%. Books at 5 make a patrol 10-15% shorter than books at 1 (up to 25% with paths); Fire 3's chain with the bigger crowd takes off more HP loss than time, as the waves come on their own clock. The 8 s floor holds for every average; one fight in 200 at books 5 with paths was 7.9 s. Tests: a later wave comes before the patrol is won, only the met monster pays, and a book first played after the first kill trains (`SpellProgressTests`).

**The Thornheart** (first measured the same day, before the boss scale below)

| Hero | Level | Plain bot | Good bot |
| :-- | --: | :-- | :-- |
| As in the docs: oak staff and the shop set, Fire / Wind / Support, Pocket, drinks at 48 missing (today's code) | 4 / 5 | 89.0% / 96.5%, 51 s (the docs: about 70 / 96) | |
| The route hero raised with `AddLevels`, shop set, books 2 | 4 / 5 / 6 | 98.0 / 99.5 / 100%, 16-18 s | 100%, 11-13 s |

The cause is the quick block feed every fight has once Thornwood is cleared (`FastHand`, a block every 0.5 s in place of 1.5 s): in the shop set he wins 96% in 18 s with it and 37% in 38 s without it (100 fights, Board). The old hero's drift (70 to 89 at level 4) is the book passives: without them he wins 69.5%.

**The Thornheart under the quick feed: `stream.fast`** (the hero as he arrives on the shortest walk: the route hero plus 195 XP, books at 9 wins without the bridge, 10 with it, his own gear; 200 fights)

| Arrival | Bot | Before (no scale) | After (`bossHp` 4.5, `bossDamage` 1) |
| :-- | :-- | :-- | :-- |
| Bridge skipped: L4, 128 HP, books 3 | Plain | 100%, 9.7 s, 95% HP left | 79.5%, 41.2 s, 52% left, 0.74 potions (81.5% on seeds 45000) |
| Bridge played: L5, 146 HP, books 4 | Plain | 100%, 9.0 s, 96% left | 93.0%, 40.0 s, 51% left, 0.72 potions (93.0% on seeds 45000) |
| Bridge skipped | Good | 100%, 11.0 s | 100%, 49.3 s, 61% left |
| Bridge played | Good | 100%, 10.3 s | 100%, 45.5 s, 65% left |
| Bridge skipped / played, shop armour with his staff | Plain | 100% / 100%, 8.8 / 8.1 s | |

`BlockMain.Start` scales a story boss's HP and damage by `stream.fast` only when the opening is cleared (the mage's quick feed) and only for a boss (not a gate guard, an Elite or a patrol); the monster's data stays. Tried on the way: HP 4.5 with damage 1.2 gave 67.5 / 75%, damage 1.5 gave 49 / 61%, HP 4 with damage 1.1 gave 77 / 85% (80 fights each, then 200 for the last). Damage moves the two levels together, so level 4 stays a little over 70 (about 80) to keep level 5 near 95. Warrior and rogue fight on the slow feed: the warrior row (the bots' chapter 1 hero, Pocket, 200 fights, seeds 40000) is 57/200 won, 54.684 s, 2133 HP left in all at level 4 and 111/200, 53.312 s, 5628 at level 5, the same to the digit before and after.

**Elites under the quick feed** (`stream.fast` `eliteHp` 9, `eliteDamage` 1.5; plain bot, 200 fights a cell, seeds 80000; the arrival hero in his own gear)

Once Thornwood is cleared an Elite met in a zone with a patrol leads that patrol (the same waves, gaps and casts), its HP x `eliteHp` and its damage x `eliteDamage` on top of its map numbers; where a zone has no patrol it gets the same scale alone. Its affix, its own XP and gold (it is the only one that pays), its loot and its pick of three stay; mimics, chests, lesson fights and the Lucky Impling are untouched. HP alone did not do it: at `eliteHp` 14 the Thornwood Elites were 22-33 s and still 100% won (27-35% lost), so a shared damage number was added (the boss's own pair has the same shape).

| Zone | Hero | hulking | frenzied | warded | venomous | ironhide |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| Thornwood | L5, books 4 | 99.5%, 21 s, 30% | 100%, 17 s, 26% | 100%, 19 s, 28% | 100%, 17 s, 24% | 100%, 17 s, 23% |
| Thornwood | L4, books 3 | 99.5%, 24 s, 40% | 99.5%, 18 s, 34% | 99.5%, 21 s, 35% | 99.5%, 18 s, 31% | 100%, 18 s, 31% |
| Deep Thornwood | L5 | 94.5%, 41 s, 50% | 93.0%, 27 s, 46% | 95.5%, 36 s, 47% | 95.5%, 28 s, 45% | 96.0%, 29 s, 44% |
| Deep Thornwood | L4 (no Beetle Elite yet) | 88.5%, 46 s, 55% | 93.0%, 31 s, 52% | 87.5%, 42 s, 54% | 91.0%, 31 s, 53% | 95.0%, 34 s, 50% |
| Bramble Hideout | L5 | 99.0%, 36 s, 47% | 98.5%, 24 s, 43% | 99.0%, 32 s, 45% | 97.5%, 24 s, 42% | 99.0%, 25 s, 41% |
| Bramble Hideout | L4 | 96.0%, 39 s, 53% | 94.5%, 26 s, 52% | 96.0%, 34 s, 49% | 95.0%, 26 s, 51% | 96.5%, 28 s, 50% |
| Before (L5, Elite alone) | | 100%, 1.3-4.6 s, 0-1% lost, every affix and zone | | | | |

Deep Thornwood L5 on seeds 5000: 94.5 / 94.5 / 96.5 / 94.5 / 97.0%, 27-41 s, 43-48%. Potions 0.1-0.9 a fight at L5, 0.2-1.2 at L4. By the monster met (L5, all affixes): Deep Thornwood's Ash Imp Elite 94.6%, 57 s (it resists Fire fully), its Barkshell Beetle Elite 82.9%, 26 s, 62% lost; Thornwood's Mossling Elite 100%, 16 s, 18%. Deep Thornwood's room as an Elite then 2 patrols, back to back (L5, 100 rooms): 95% cleared, 55% HP left, 0.8 potions.

Checks on the same numbers (40 fights a cell unless said):
- The hero who really meets Thornwood's Elites (the route hero leaving town, L4, books 2): 92.5-97.5% by affix, 20-25 s, 45-52% lost. Skipping the bridge (L3): 85-90%, 21-26 s, 54-59% lost. So the L5 rows above understate Thornwood; for its first visitor it is in or near the aims.
- An Elite in a zone without a patrol (Deep Thornwood with its patrol taken away in memory, L5): alone, 100% won, 28-42 s, 28-36% lost. This is what every Elite in a later chapter becomes for the mage (no zone there has a patrol yet); it gets the damage scale too, not HP only.
- Deep Thornwood by monster and affix (L5, 30 fights a cell): the Elite stays in front for most of the fight (18-68 s of it); the Ash Imp Elite is the long one, 46-72 s a fight (hulking 72 s, warded 71 s, the longest 86 s), as it resists Fire fully; the Barkshell Beetle Elite wins least (83-93%). No fight reached the 600 s cap.
- An Elite Bandit (hulking) now has 2196 HP, more than the Thornheart's 1980.

Where the aims miss: at L5, 3 of the 15 zone and affix cells meet all three (Deep Thornwood frenzied, venomous, ironhide). Thornwood is 99.5-100% and 17-21 s for the L5 hero (but in the aims for the L4 hero who meets it first); Bramble Hideout is 97.5-99%; Deep Thornwood hulking (+50% HP) and warded (+25 to every resist) run 36-41 s. The misses follow the zone and the monster met more than the affix. "Easier than the Thornheart" does not hold everywhere: Deep hulking (41 s) and the Ash Imp Elite (57 s, 79% at L4) are longer than the boss's 40 s, and the Beetle Elite (82.9% at L5) is harder than his 93%. The Elite carries the fight as the patrols' fat leader did (it is in front 80-95% of the time). Not built: an Elite could take its monster's `leaderHp / hp` share of `eliteHp` (the Ash Imp 0.6), the same Fire-resist reason the patrol number has, no number per affix.

The mimic was 2.5-4.3 s and is unchanged (a test checks its line and HP with and without the opening cleared). Warrior and rogue (slow feed, level 4, an Elite Boar of each affix, 100 fights): 100/100, 22.392 s, 11975 HP left and 100/100, 14.609 s, 9667, the same to the digit before and after.

The Lucky Impling is not a block fight (it runs away, so `BlockMain.OldFightReason` keeps it on the turn-based fight), nor is a Heroic rematch. Chapter 1 has one story boss (the Thornheart); gate guards count as `guard`, not `boss`, so the scale skips them. Not measured: the Spire's first floors (`BlockMain.StartFloor`, no boss scale) and the later chapters' bosses, which get the same x4.5 on the mage's quick feed, tuned on the Thornheart alone.

**Numbers set** (`stream` in `src/data/blocks.ts`; plain bot, before -> after)

| What | Before | After |
| :-- | :-- | :-- |
| Thornwood: `cast` 0.76 -> 0.62 | 99.5% won, 77% HP left, hit in 83% of runs | 99.5% won, 63% HP left, hit in 99% |
| The bridge: `cast` 0.62 -> 0.65, `hit` 1.18 -> 1.1 | 82.5% won, 45% HP left | 90-91.5% won, 49-51% HP left |
| Thornwood patrol: `hp` 2 -> 2.5, 3 followers -> 10 monsters in 3 waves, `followerHp` 1.8, `every` 4, `cast` 0.52 -> 0.72 | 3.8 s, 3% HP lost (100 fights) | 15.8 s, 14% lost; its room of 3 100% |
| Deep Thornwood patrol: `hp` 1.65 -> 2.5 (`leaderHp` Ash Imp 1.5), 8 monsters in 3 waves, `every` 4, `cast` 0.5 -> 0.85 | 96% won, 11.6 s, 44% lost (100 fights) | 100%, 16.0 s, 12% lost; its room of 3 100% |
| Bramble Hideout patrol: `hp` 1.75 -> 2.5, 9 monsters in 3 waves, `followerHp` 1.15, `every` 4, `cast` 0.48 -> 0.7 | 7.0 s, 28% lost (100 fights) | 15.9 s, 17% lost |
| The Thornheart under the quick feed: `fast.bossHp` 4.5 | 100%, 9-10 s at L4 / L5 | 79.5% / 93%, 40-41 s |
| Elites under the quick feed: `fast.eliteHp` 9, `eliteDamage` 1.5, leading the patrol | 100%, 1.3-4.6 s alone | 87.5-100%, 17-46 s, 23-55% lost (table above) |
| (Superseded the same day: one leader at `hp` 15 / 7 / 10) | | 18-20 s, 20-26% lost, the leader most of it |

Not measured: the pick of three each stage clear offers is never taken here (the real hero may carry one more book, perhaps a Special); the book-level sweep is the plain bot only; no person has played these numbers.
