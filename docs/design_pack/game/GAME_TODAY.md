# The game today

Last checked on 2026-12-18 with timed attacks in the four-floor mask climb and the separate mage campaign.
[Direction](DESIGN.md) · [Plan](PLAN.md) · [Review and waves](OPEN_QUESTIONS.md).

## 1. What opens on Play

- Unity Play from Boot opens the four-floor climb. In a player build use `-climb`. The usual title and test switches still work.
- Ranger pierces, Fire burns and Necromancer raises cursed foes. Click the single Fire mask between Rangers. It launches the leader and gives the joined Rangers fire. Click the green triple when it glows gold to knock the leader through the pack. An early shot passes underneath.
- A single launches the front enemy when ready. Ranger has the lowest arc and Necromancer the highest. A pair or triple near the peak hits harder and throws farther. A missed launch lets the leader resume its attack. Hold the right mouse button to slow time.
- When a leader charges, follow the marker under its feet. Click a pair or triple on the gold strip to throw it back. A later hit carries more force. Space blocks the charge and saves the masks.
- Each floor has three waves. Your hand carries over and has time for two draws between waves, up to nine masks.
- A timed Defend throws the front enemy into the pack. Block later in the gold window to send it farther.
- Pick a mask to improve after each of the first three floors. A new climb resets every level. The climb never spends campaign items or writes campaign progress.
- This tests one fixed trio. The full tower, collection, farming and final direction are open.

### Mage campaign via Pause → Campaign

- The mage starts at level 1 with 74 HP. Thornwood’s map zone recommends levels 1–3.
- The first play starts the clock. Later launches resume the mage’s last room.
- Fire, Wind, Frost, the Heartwood Staff and Board Firestorm. The opening deal repeats on Retry.
- Thornwood and the bridge use two original Qwen panoramas. The camera shows 32% more road at the same UI size.
- Each stage sends 18 monsters. Retry resets HP, potions and the deal. Session records stay in memory.
- First clears pay the roster’s XP and midpoint gold, plus a book pick or extra gold when the pool runs out.
- Thornwood pays 284 XP and 112 gold. The bridge pays 441 XP and 176 gold. Replays pay nothing.
- First clears alone give level 3 after Thornwood and level 4 after the bridge. The first perk opens at 4.
- In Brindlemoor open Spellbooks, start the bridge or take a quest from Elder Maren.
- Select an equipped spell to see the next upgrade, choose a path, swap slots or equip a replacement.
- Find books shows how to learn more. Turn skills opens the old spellbook.
- The new mage keeps fast draws and immediate presses in world block fights. Ordinary packs attack independently and pay once.
- Up to five close in and attack independently. Piercing hits can hurt unseen monsters down to 1 HP.
- The bar shows the next attack. Defend pushes back each attacker it catches and deals up to two blocks once.
- Unity moves the painted parts of each monster. Legs bend with distance, wings flap and the attack follows the cast bar.
- The paper shader adds a light cut edge and a warm shadow. Devices without render texture copying keep the original sprite.
- Thornwood has 9–30 HP minions and 150–200 HP leaders. The bridge has 14–46 and 215–275.
- Groups fire on press. The base draw takes 0.5 s of fight time on both stages and in block fights after Thornwood.
- Emptying the row keeps the next draw on schedule. A timed Defend against a pack can add two blocks at once.
- Thornwood, Deep Thornwood and Bramble Hideout give the returning mage three waves with a regular or Elite leader.
- The Thornheart has ×4.5 HP on the quick feed. The later four story bosses use turns and skip this multiplier.
- See `Rules/OpeningRun.cs`, `BlockMain.cs`, `BlockFight.cs` and `BlockBattleScreen.cs`.

### A book keeps its level and path when moved or shelved

- All 24 ordinary blocks have an equipped passive and two paths. Specials do not train.
- A win trains each book played once. In turns it trains all three equipped books. Opening replays give no progress.
- Levels 1–5 need 0, 1, 4, 10 and 20 wins. Switch paths freely in town from book level 2.
- Fire, Wind and Frost keep their existing effects. The other 21 get new block rules at levels 3 and 5.
- Spell paths shows all five steps. Each of the 21 has a suggested combo beside its passive.
- Mage has seven books, warrior eight and rogue nine. They stay with their class.
- Try Frost before Spark, Guard before Bash or Poison before Cut.
- A paper shape opens on a single, two in succession on a pair, three from the centre on a triple or a gold single.
- Level 2 adds a crease, 3 a face, 4 a bright edge and 5 a gold seam. Equipped books and played tiles show the book level.
- Spire victories show book gains beside the floor rewards. Choosing Train gives separate hero XP and marks.
- See `src/data/blocks.ts` under `training`, `Rules/SpellProgress.cs`, `BlockFight.Spells.cs` and `BlockFight.Techniques.cs`.

### Title via Pause before the first clear, the town menu or `-title`

- A single-hero PC RPG in Unity 6 with cut-paper art. Steam is the plan.
- **Continue mage** loads the level 1 campaign. **Previous mage** opens the earlier mage. **New Game / Continue** use the original slot.
- **Try builds** is separate practice. Each class can try the nine combo weapons against the Bog Lurker with a staged opening. No campaign pay or save.
- **Road test** in the editor is separate too. It has mixed lines, tiers and a camp. The `-blocks` title calls this Block fight.
- See `Game/Screens/TitleScreen.cs`, `Game/Core/BlockMode.cs`, `Rules/BuildTrial.cs` and `Rules/BlockRoad.cs`.

## 2. The original campaign’s block fight

- Matching neighbours form groups of up to three. Click a group to play it. The row closes up.
- Numbers in `src/data/blocks.ts`. Timing and resolution in `Rules/BlockFight.cs`.

| Rule | Built |
| --- | --- |
| Row | 9 slots, 6 to start. Default bag of 3 of each kind. Next shows the coming block. |
| Draw | Every 1.5 s, 1.3 s in a boss's second half. A full row loses the draw. |
| Strike and Fire | Base factors 0.26 / 0.63 / 1.15 for 1 / 2 / 3, with class and combat modifiers. |
| Hands | Plays, storing, discarding and Defend lock the next such action for 0.45 s. Potion has its own 14 s rest. |
| Focus | Hold right mouse or Space for 20% speed. Pool 3 s, refills 0.45 s per second at full speed. |
| Flow | Triples and Specials gain 15% at full speed. Both give 0.8 s of Focus back even in slow motion. |
| Defend | Covers 1.2 s, rests 6 s. Covered damage ×0.4. Catch a damaging cast to cut 2 s off rest and get 0.6 s of Focus. |
| Status clocks | One turn is 5.2 s. Statuses tick on every visible foe. |

- Block attacks skip the miss roll. The weapon swings by itself and rolls to hit. A sword swings every 2.3 s.
- **Pocket** starts as default. Lift individual blocks into the Special pattern. Discard wrong ones. Firing closes Pocket for 12 s.
- **Board** spends an adjacent matching pattern directly from the row. Switching keeps Pocket contents and rest.
- Patterns use equipped slots. Breaker takes 3, 1, 2. Firestorm takes 1, 2, 1.
- The row marks active payoffs. The front monster's status decides the bonus even for hits behind it.
- Ordinary casts default to 7.2 s, bosses to 7.6 s. Wind-ups and zero-power moves normally use 4.9 s. Named overrides and Spire heals have their own rules.
- Boss cast speed rises 20% at half HP. Chill slows casting. Long fights enrage.

### The line

- `BlockMain.Line` scales normal HP ×2 and Tough HP ×1.5. It rounds scaled HP divided by 45 to get 1–4 copies sharing that HP.
- Bosses, Elites and mimics come alone. A Spire floor always uses one opponent.
- The first foe starts casting immediately. Up to two wait in sight. Any more wait off screen.
- Near hits the front. Through hits 100/60/35% down the visible line.
- Far runs hit 100%, then add the second at 50% for a pair and the third at 50% for a triple.
- Darts use the far pair reach on swings (`BlockFight.Step` overrides the old comment in `blocks.ts`).
- Rear kills count immediately. When the front falls, the next moves up for 1.2 s before casting.
- Swings and attacks wait during the walk. The row, Pocket, HP, rests and Focus carry. Draws and status clocks continue.
- The whole line pays once. Map HP carries between fights.
- On defeat the hero normally wakes rested at a discovered fire or town and loses 10% of gold rounded down. The gate lesson costs no gold.

### Where turns remain

- `BlockMapFight.Screen` uses `BlockMain.OldFightReason`. Heroic rematches and the Lucky Impling still use turns.
- So do Mire Toad, Sunken Revenant, Rime Acolyte, the Bogmother, the Stormcoil, Old Snowmaw and the Frostbinder on the map.
- The later story chapters end in turns. The Spire runs all 30 floors in blocks, including heals, shells and phases.
- On those floors a triple or Special interrupts a heal. A damaging one can crack a shell. Unshakable prevents cast delay.

## 3. Classes, books and weapons

| Class | Starting kinds | Special | Weapon |
| --- | --- | --- | --- |
| Warrior | Strike, Guard, Shout | Breaker | Sword |
| Mage | Fire, Wind, Support | Firestorm | Staff |
| Rogue | Poison, Cut, Trick | Ambush | Dagger |

- **35 class books** cover 24 kinds and 11 Specials. Equip three kinds and one Special. Frost also grants Icestorm.
- The fixed opening equips Frost in place of Support. Support stays available.
- Frost can Chill, Wind pays on Chill and can Weaken, Fire pays on Weaken and can Burn, Frost pays on Burn.
- **Triple book effects** work with ordinary gear too. Bash copies the first remaining block. Frost groups matching blocks. Knives adds the other kinds if space allows.
- **Sure sources** include class starts, mapped level books, quest turn-ins, Guild promotions and first Heroic rewards.
- Stage clears, Elites and the first defeat of a story boss in blocks offer up to three unowned books. Replaying a stage pays nothing.
- If any regular spells are eligible, at least one appears. Learn one book and equip it now or keep it for later.
- `BlockBooks.Offered` holds back some upcoming rewards. An empty offer pays gold. Leaving an owed pick brings it back in a room.
- **Nine weapon kinds** work across classes. Sword, Axe, Maul, Staff, Wand, Orb, Dagger, Darts and Bow each set a swing and rule.
- The main hand sets the block weapon. Hits scale with the class's own stat. A Staff hit brings the next draw sooner.
- Open Spellbooks in town. Equip the Necromancer Staff or Ranger Bow. You get one locked copy of each on first use.
- Switch back restores the previous weapon if available. Class, books, levels and paths stay with the hero.
- Necromancer kills raise up to two allies while another enemy remains. Stars show attacks left. Each starts with three.
- One block calls the ally furthest from attacking. A pair gives each one more attack, up to four, even on the play that raises them.
- A triple turns each ally’s next attack into a sweep across visible enemies. Each spends one star.
- Their own move sets the motion and power. The staff supplies neutral magic. Kills count toward the same fight. Allies stay out of saves.
- Full slots keep their allies. A lone boss leaves no one to raise. Turn fights use the ordinary staff rules.
- Ranger blocks fire a shot after casting the book. Swapping books changes which spell goes with each shot. Specials give no shot or order.
- Slot 1, Mark. Add one mark per block, up to three. Aim at the visible enemy with the most HP. Marks carry over on death.
- Slot 2, Pierce. One block hits up to two visible enemies, two hit three, three hit the whole line.
- Slot 3, Volley. Spend all marks on a visible target. Fire one arrow per block and one more per mark.
- **Nine named weapons** turn a single gold. It costs one and resolves as three, including the book effect but excluding triple echo.
- Charges end with the fight. See `BlockFight.Links.cs` and `BlockFight.Play`.

| Weapon | How to earn a gold single |
| --- | --- |
| Thornheart Blade | Triple, then a different single. |
| Heartwood Staff | Pair, then a different single at the left edge. |
| Briar Fang | A single between matching neighbours. |
| Thunderhead Maul | Clean Defend, then a single. |
| Stormcoil Scepter | Three different singles in a row. The third is gold. |
| Coilfang | Special, then a single. |
| Whiteout | At least four blocks with matching ends. Play an edge single. |
| Squall Stave | Two different pairs in succession, then a single. |
| Galecutter | Leave two different blocks after a pair or triple, then play a single. |

## 4. Map, growth and repeat play

- Three chapters, 34 rooms, three towns, seven campfire rooms. The one-way Old Road ends at a class guard before Brindlemoor.
- Guild hunts share a board across towns, ranks F to S. No current story quest requires a rank.
- Turn in the Thornheart, Stormcoil and Frostbinder quests for class weapons. Their defeats open successive Spire flights.
- Levels reach 50 with automatic growth. The sheet shows Level, Health, Power, Defense and Crit. Power estimates a plain hit before armor.
- Ten equipment slots plus a spare. A two-handed main weapon idles the offhand. The turn fight's Swap button is absent from the block screen.
- Gear rolls vary by line. Tier limits extra lines. Shops reroll lines for gold. Set bonuses start at two and four pieces.
- See `world.ts`, `quests.ts`, `classes.ts`, `sets.ts`, `Rules/Player.cs`, `Items.cs` and `Quests.cs`.

### The Spire

- Three flights of ten floors. Start at full HP. Retry without gold loss. Entry HP returns unless a level-up restores the hero.
- Each floor shows its twists and featured weapon. Repeat wins also pay XP, gold and marks.
- XP uses 10% of the floor level's XP requirement. Gold uses 1.8 × floor level. Every fifth floor multiplies both by 1.5 before rounding.
- At level 50, zero XP and double gold. First-clear marks and repeat marks follow different formulas.
- Choose one rolled weapon, one armor or jewelry piece, or training for extra marks and half the XP award rounded.
- The weapon choice features the named rare at 14% on ordinary floors, guaranteed on first clear of each fifth floor and 30% on its repeats.
- The Warden trades for marks and gold. First clears also have milestone prizes.
- See `Rules/SpireHunt.cs`, `Tower.cs`, `Game/Screens/ResultScreen.Spire.cs`, `src/config.ts`, `tower.ts` and `loot.ts`.

## 5. Art and direction

- One pinned hero doll across classes. Thirteen rooms specify paper layers. Others use backdrops.
- Run tiles fly and fuse. Paper hits, stuck knives and death folds are built. Lit Fireball is a trial switch, off by default.
- **Decided** in PLANS · Keep both fights for now, keep one hero, farm over time, finish at max level and the last boss.
- **Decided** · Character creation with man or woman and different head, hair and skin. New Game still asks for name and class.
- **Proposed** · The 62-book list, shared books and Shortbow in `BOOKS_SPEC.md`. Its reach notes predate the line.
- Read `docs/PLANS.md` by topic for decisions. Earlier turn-based balance tables and the six-slot fight plan do not describe this build.
