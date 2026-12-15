# The game today

Last checked: 2026-12-15 against commit 9d9185e3. When the game changes, change this file.

## 1. In six lines

- A single-hero RPG for PC (Steam is the plan), made in Unity 6, with a cut-paper look.
- One hero who stays and grows. Three classes: Warrior, Mage, Rogue.
- He walks single-screen rooms on a map, touches a monster and fights it in real time with blocks from a row at the bottom.
- Between fights: towns (shops, reworking gear, Guild hunts), campfires, the bag, the books page.
- He comes back for the next story boss, better rolled gear, new books, and the Spire, a repeatable gear hunt.
- The goal is a game that sells. About half a year of work is ahead.

## 2. The fight (built)

The row fills with blocks, each one of the hero's three kinds (his three books). Blocks of one kind side by side join into a run of 2 or 3; a click plays the whole run, and a bigger run is much stronger. Rules: `unity/Assets/Scripts/Rules/BlockFight.cs`; numbers: `src/data/blocks.ts`.

| Rule | Number |
| --- | --- |
| Row | 9 slots, 6 blocks to start, a new block every 1.5 s (1.3 s in a boss's second half). A full row loses the new block. |
| Draw | a shuffled bag of 9: 3 of each kind |
| A run's strength (Strike, Fire) | 0.26 / 0.63 / 1.15 times the hero's Power for a run of 1 / 2 / 3, times one number per class |
| Slow motion ("Focus") | hold right mouse or Space: time runs at 20%. A 3 s pool, refilling 0.45 s a second. |
| "Flow" | a run of 3 or a Special played at full speed hits 15% harder. Any run of 3 or Special gives 0.8 s of Focus back. |
| Defend | a 1.2 s window, then 6 s rest. A blow caught in it does 40%, takes 2 s off the rest and gives 0.6 s of Focus. |
| Statuses | last and tick in "turns" of 5.2 s |

- Plays from the row never miss; only the weapon's own swings roll to hit. The weapon swings by itself (the sword every 2.3 s).
- **The Special:** three blocks in a set order of slots (the warrior's Breaker: slot 3, 1, 2). In Pocket (the default) he drags blocks into three sockets, throws a wrong one away, and waits 12 s after firing. In Board the pattern must stand side by side in the row. He can switch in the fight.
- **Payoffs:** runs may set a status on the foe (Burn, Chill, Poison, Weaken, Expose...). Many kinds hit 50% harder on a foe carrying one named status, and the row marks that block while it pays.
- **Monsters** fill a cast bar and hit when it is full: 7.2 s (a boss 7.6 s), a wind-up 4.9 s. A boss at half HP casts 20% faster. Long fights enrage.
- **The line:** the front monster fights, two more stand in sight, the rest wait off screen. Reach: near (the front one), through (100 / 60 / 35% down the line), far (a run of 2 also hits the second at half, a run of 3 the third too). Monsters behind arrive hurt or fall on the way. On the map an ordinary monster comes as copies of about 45 HP each, at most 4; bosses and Elites come alone.
- **The end:** he wins when the line is down. At 0 HP he wakes at the nearest campfire or town he has found, rested, minus 10% of his gold. HP carries from fight to fight.

**Where the old turn-based fight still runs** (one action a turn, MP, cooldowns; `BlockMain.OldFightReason`):

- Heroic rematches (a beaten boss fought again, harder), and the Lucky Impling (it runs away).
- Seven map monsters that heal themselves, change form or have a shell: the Mire Toad, Sunken Revenant, Rime Acolyte, and all four story bosses of chapters 2 and 3.
- So the block fight covers all of chapter 1 and all 30 Spire floors, but chapters 2 and 3 end in turn-based boss fights.

## 3. Classes, books and weapons

| Class | Starting kinds | Special | Weapon |
| --- | --- | --- | --- |
| Warrior | Strike, Guard, Shout | Breaker | Sword |
| Mage | Fire, Wind, Support | Firestorm | Staff |
| Rogue | Poison, Cut, Trick | Ambush | Dagger |

- **A book** is one kind of block or one Special. He carries three kinds and one Special. Each book says what it sets and what it hits harder on, so a class's books feed each other (the mage: Frost Chills, Wind hits a Chilled foe harder; Wind Weakens, Fire hits a Weakened foe harder).
- **Books come from** the class's start; sure sources (some level books, a story boss's first defeat, Guild ranks, the first Heroic win); and the pick of three: after beating an Elite (a rare, stronger monster), or a story boss the first time, three sealed books of his class he does not own; he keeps one. Books are class-only.
- **Today:** 35 books (24 kinds, 11 Specials). **Planned:** 62, with a shelf any class can read (`docs/BOOKS_SPEC.md`).
- **Weapon kinds:** 8 today (Sword, Axe, Maul, Staff, Wand, Orb, Dagger, Darts), 9 planned (a Shortbow). Any class holds any kind; the kind sets the swing and one rule (the staff: a bolt that lands brings the next block sooner). Hits grow with the class's own stat.
- **Weapon combos (built 2026-12-15):** nine named weapons each have a way to turn one single block gold. A gold single costs one block and fires as a run of 3. The charge lives only inside the fight. Title, Try builds is a practice table for every class and weapon.

| Weapon | How to earn a gold single |
| --- | --- |
| Thornheart Blade | A run of 3, then a single of another kind. |
| Heartwood Staff | A pair, then a different single at the left edge. |
| Briar Fang | A single between two matching neighbours. |
| Thunderhead Maul | Catch a blow with Defend. |
| Stormcoil Scepter | Three different singles in a row; the third. |
| Coilfang | Fire a Special. |
| Whiteout | 4 or more blocks with matching ends: a single at either end. |
| Squall Stave | Two different pairs in a row. |
| Galecutter | Leave two different blocks after a pair or a run of 3. |

## 4. The loop

- **The story on the map:** 3 chapters, 34 rooms, 3 towns, 7 rooms with a campfire. A new hero starts on a one-way road ending at a gate guard. The story bosses: the Thornheart (chapter 1), the Bogmother and the Stormcoil (2), Old Snowmaw and the Frostbinder (3).
- **The Adventurers' Guild:** hunts on a board in each town, ranks F to S.
- **The Spire:** 30 floors in 3 flights of 10, opening after the Thornheart, the Stormcoil and the Frostbinder. Each floor is one fight with twists, at full HP, with free retries. Every win pays, repeats too: XP (10% of a level at the floor's level), gold (1.8 a floor level) and marks, x1.5 every fifth floor. Then he takes a rolled weapon, a rolled armor or jewelry piece, or more XP. A featured rare weapon is offered after 14% of ordinary wins. Marks and gold buy gear from the Warden.
- **What carries:** everything on the hero, saved. **He is paid in** XP, gold, rolled gear and books.

## 5. Growing stronger

- **Levels** up to 50. No stat points placed by hand (decided and built 2026-12-13). The sheet shows Level, Health, Power (his average plain weapon hit), Defense and Crit.
- **Gear:** 10 slots and a spare weapon. Every piece is rolled (0 to 100% per line); its tier caps its extra lines. Rework at a shop rolls a line again for gold. Sets turn on bonuses at 2 and 4 pieces.
- **Books** change what the row can do.

## 6. The look

- Cut paper: flat shapes, no grain. The hero is a pinned paper doll, one body for every class.
- 13 of 34 rooms (the road, Brindlemoor, Spire Foot, chapter 1) are paper layers that slide as he walks; the others are one flat picture.
- Fight effects are paper: cut-paper bursts, tiles that fly to the hero, knives that stick, a beaten monster that folds up.
- Being tried (2026-12-15): a lit, glowing Fireball, behind an editor tick, off in the game. The designer: much better, "still needs more papery feel": it must read as paper.

## 7. Built, decided, proposed

**Built (playable in Unity today):** the block fight with the line of monsters; 35 books and the pick of three; any weapon kind for any class and the 9 combo weapons; stats by themselves; three chapters; the Spire gear hunt.

**Decided, not built**
- Every fight on the block row, the old fight cut (2026-12-13).
- The long game, in the designer's words (2026-11-23): weeks to months of farming; "complete" is max level and the last boss.
- Character creation: man or woman, with a different head, hair and skin (2026-11-15).

**Proposed (waits for the designer)**
- Lit effects: one skill made deep first, then many.
- Bosses built around the row (lock a slot, hide blocks, plant junk blocks).
- Gear lines that change the row; a ladder of harder tiers on each road.
- Five strangers play it, then a Steam page and a demo (the first road to the Thornheart) at $9.99 to $12.99.

## 8. Where the detail is

| File | What it holds | Current? |
| --- | --- | --- |
| `unity/Assets/Scripts/Rules/BlockFight.cs`, `BlockFight.Links.cs` | the fight's rules, the weapon combos | yes: the truth |
| `src/data/blocks.ts` | every block number, book and weapon kind | yes |
| `unity/Assets/Scripts/Rules/BlockMain.cs`, `BlockBooks.cs` | which fights stay old; owning books | yes |
| `src/config.ts`, `src/data/classes.ts` | levels, gear, Spire pay; classes | yes; MP and turn numbers serve the old fight |
| `docs/PLANS.md` | decisions and open calls | long, partly behind the code: read "Next up" |
| `docs/IMPROVEMENTS_2026-10.md` | log of what was built | yes: entries from 2026-12-13 on |
| `docs/BOOKS_SPEC.md`, `docs/TOWER_SPEC.md` | the 62 planned books; the Spire | mostly; their MP and "one monster" lines are behind |
| `docs/BLOCKS_FIGHT_PLAN.md`, `docs/BLOCKS_FIGHT_RESULTS.md` | the first block fight (2026-12-12) | no: 6 slots and a slower feed then |
| `docs/CHAPTER2_SPEC.md`, `docs/CHAPTER3_SPEC.md` | chapters 2 and 3 | story and bosses hold; rooms and quests changed since; fights turn-based |
| **Do not read as today's game:** `README.md`, `docs/BALANCE_SPEC.md`, `docs/BUILD_VARIETY_SPEC.md`, `docs/HANDOFF_*.md` | the turn-based game from before 2026-12-12 (README: the old web game; BALANCE_SPEC: a draft never built) | no |
