# The block fight: build plan for its first playable step

2026-12-12. The first playable fight is built. See [the controls and bot results](BLOCKS_FIGHT_RESULTS.md).
The original plan below was written for the designer, an outside reviewer who cannot see
the code, and whoever builds it. Everything a reader needs is in this file. Code facts are from branch
`claude/unity-port` at commit `3238d8a`.

## 1. What is being made

`drakepg` is a single-hero RPG for PC (Steam), Unity 6, C#, UI Toolkit, with a hand-made cut-paper look. Its fights
are turn-based today: the hero acts (Attack, a skill, Defend, an item), then the monster. Skills cost MP and have
cooldowns.

**The designer has decided (2026-12-12) to move the whole game to a different fight: real time, with a row of skill
blocks.** This file plans **step 1 of that move: the first playable fight.** It is built beside the old fight,
behind a switch, and does not write the save. That is scaffolding, so the game stays playable while the new fight
grows; it is not a trial that decides anything. Where this file says "the test", read "step 1".

- **In step 1:** three classes (warrior, mage, rogue), each with 3 kinds of block and 1 Special; two monsters (the
  Thornback Boar, an ordinary forest monster, and The Thornheart, the chapter 1 boss); mouse controls.
- **Done when:** the designer has played the boss and three forest fights with each class in the Windows build, and
  a bot has printed win rate and seconds per fight for each class.
- **The road after step 1, in this order (each its own plan):** the fight wired into the rooms with the player's
  real hero, rewards and save; the 72 skills as kinds, Specials and charms; every monster's cast times; MP,
  cooldowns and turn counts taken out (new jobs for INT, DEX, mana potions and four gear lines); the first 40
  minutes; the tower; the old fight's screen and rules deleted; one save bump for all of it.
- **Two ideas of the designer from 2026-12-12 are in section 9 as proposals** (more blocks in the row, monsters
  that move in). Sections 2 to 6 do not have them yet.

## 2. The idea in ten lines

1. A row of six slots along the bottom of the screen. Every 3 seconds a block enters on the right.
2. A block is one of the hero's three kinds (a mage: Fire, Wind, Support). Blocks come from a shuffled bag of nine,
   three of each kind, so no kind stays away long.
3. Same kinds side by side join into one wide button: a run of 2 or 3. A click plays the run. Bigger runs are
   much stronger, and a run of 3 always lands its status.
4. Playing a run removes it, the row closes up, and new neighbours join. Pulling one block out of the middle to
   join the blocks around it is the basic trick.
5. The hero's weapon attacks by itself on a timer. There is no Attack button.
6. The monster casts its moves on a bar the player can see. A heavy move has a red bar: press Defend just before
   it lands.
7. Holding the right mouse button (or Space) slows the fight to 20% speed while a small meter lasts ("Focus").
8. A run of 3 or a Special played at full speed gets +15% ("Flow"). So slowing down is safe, and not slowing is
   rewarded.
9. Each class has one Special: three blocks in a set order of slots (the mage's: slot 1, slot 2, slot 1).
10. No MP, no cooldowns on skills, no turns.

## 3. The rules of step 1, in one place

Three earlier papers disagree in places (spec version 2, the designer's update of 2026-12-12, a playable browser
test). This sheet is the one the build follows. Source of each line: **v2** = spec version 2 (its numbers were tuned
by 3,600 bot fights), **upd** = the designer's update, **pick** = Claude's choice where the papers are silent or
disagree.

### 3.1 The row and the bag

| Rule | Value | Source |
| :-- | :-- | :-- |
| Slots | 6, in a row; a new block enters at the right end; a "Next" slot shows the coming block | upd |
| Start of a fight | 4 blocks in the row | v2 |
| Bag | 9 blocks, 3 of each of the hero's 3 kinds, shuffled, refilled when empty | v2 |
| Drop | one block every 3.0 s (2.6 s in the boss's second half) | v2, upd |
| Row full | the incoming block is lost; the screen says "Full: lost" | v2 |
| Runs | same kind side by side joins, at most 3; with 4 in a line the left three join | v2 |
| Play | a left click plays exactly that run; the row closes up; new neighbours join at once | v2 |
| Hands lock | 0.45 s after a run, a Special, Defend, or a block put in or thrown out of the pocket | v2, upd |

### 3.2 Two clocks

| Clock | What runs on it | Source |
| :-- | :-- | :-- |
| Fight time (slows to 20% in Slow-Mo) | drops, weapon swings, monster casts, statuses, the Defend window and its cooldown, shields, the potion's rest, the Special's cooldown, enrage | v2 |
| Real time (never slows) | Focus draining and refilling; the 0.45 s hands lock | v2 for Focus; **pick** for the lock |

Why the lock is on real time: in the browser test it ran on fight time, so one play in Slow-Mo locked the hands
for 2.25 real seconds of a 3 second meter. On real time up to six plays fit in one full meter (3.0 s / 0.45 s),
more with the refunds of 3.3.

### 3.3 Focus and Flow

| Rule | Value | Source |
| :-- | :-- | :-- |
| Slow-Mo | hold right mouse button or Space: fight time at 20% | v2 |
| Focus meter | 3.0 s; drains 1.0 a second while held; refills 0.45 a second when not held | v2 |
| Empty | Slow-Mo ends and stays locked until the meter is back to 0.35 s | v2 |
| Refunds | +0.8 s on any run of 3 or Special; +0.6 s on a clean Defend | v2, upd |
| Flow | a run of 3 or a Special played while Slow-Mo is not held: +15% damage or heal | v2 |

### 3.4 The weapon (attacks by itself)

| Weapon | Swing | Hook into the row | Source |
| :-- | :-- | :-- | :-- |
| Sword (warrior) | 0.26x every 2.3 s | any run of 3 gets +15% | v2 |
| Dagger (rogue) | 2 strikes of 0.15x every 2.1 s | playing a single block brings the next drop 0.55 s closer | v2 |
| Staff (mage) | 0.27x magic every 2.4 s | each bolt that lands brings the next drop 0.55 s closer | v2 |

A swing uses the game's real hit rule (90% at equal DEX), rolls the weapon's damage range and can crit, like today's
Attack.

### 3.5 Block plays

- A run or a Special **never misses** (v2). It rolls the weapon's damage range and can crit like any hit in the game
  (**pick**: so crit gear and DEX keep their job; the tests pin the dice).
- "0.26x" means 0.26 of the hero's normal hit, before the monster's armor and resists, which work as in the game
  today: damage x 30 / (30 + armor), then x (1 - resist / 100).
- Flow's +15% and the sword's +15% each multiply the play's strength, as in the browser test (a warrior's run of 3
  at full speed: 1.15 x 1.15 x 1.15 = 1.52x). Cut's +50% on a poisoned target is the game's own "payoff" bonus: it
  adds with the gear and perk payoffs the game already has, then multiplies the hit once (**pick**).
- Status chance by run size: 0% / 50% / 100%. For Poison and Trick: 25% / 65% / 100% (v2).

### 3.6 The nine kinds (v2)

| Class | Kind (slot) | Run of 1 | Run of 2 | Run of 3 |
| :-- | :-- | :-- | :-- | :-- |
| Mage | Fire (1) | 0.26x Fire | 0.63x Fire, 50% Burn 15.6 s | 1.15x Fire, Burn 15.6 s |
| Mage | Wind (2) | 0.26x Wind | 0.63x Wind, 50% Weaken 10.4 s | 1.15x Wind, Weaken 10.4 s |
| Mage | Support (3) | heal 8% of max HP | heal 21% | heal 42% and a shield (x0.4 for 2.2 s) |
| Warrior | Strike (1) | 0.26x weapon | 0.63x, 50% Shock 10.4 s | 1.15x, Shock 10.4 s |
| Warrior | Guard (2) | 0.18x and the next hit x0.65 | 0.44x and the next hit x0.48 | 0.82x, the next hit x0.35, Weaken 10.4 s |
| Warrior | Shout (3) | +30% damage for 5.2 s | +30% for 10.4 s | +30% for 20.8 s and heal 25% |
| Rogue | Poison (1) | 0.18x, 25% Poison 15.6 s | 0.44x, 65% Poison | 0.82x, Poison 15.6 s |
| Rogue | Cut (2) | 0.26x, +50% on a poisoned target | 0.63x, same | 1.15x, same |
| Rogue | Trick (3) | 0.18x, 25% Smoke 5.2 s | 0.44x, 65% Smoke 10.4 s | 0.82x, Smoke 15.6 s |

Statuses as in the game today: Burn ticks 0.3 of a hit as Fire; Poison ticks 0.25 and ignores resists; Shock = the
target takes 15% more; Weaken = it deals 25% less; Smoke = attacks against the hero have -40% to hit. Ticks skip
armor. Guard's "next hit" shield lasts until the monster's next hit, at most 7.6 s (v2; the update said 5.0 s, but
a normal cast takes 7.6 s, and 7.6 s is what made a careless warrior win 67.5% instead of 16.5%).

### 3.7 Specials (v2 numbers, upd patterns)

| Class | Special | Slots, in order | Effect |
| :-- | :-- | :-- | :-- |
| Mage | Firestorm | 1, 2, 1 (Fire, Wind, Fire) | 1.60x Fire, Burn 15.6 s, Weaken 10.4 s |
| Warrior | Breaker | 3, 1, 2 (Shout, Strike, Guard) | 1.48x weapon and a shield (x0.4 for 2.2 s) |
| Rogue | Ambush | 1, 2, 3 (Poison, Cut, Trick) | 1.32x weapon, +50% on a poisoned target, Poison 15.6 s |

A Special never misses, gives +0.8 s Focus and can get Flow. There are **two ways to fire one**, both in the test
on a small switch, so the designer can compare (the test opens on the Pocket):

- **Pocket** (upd; the designer's idea). Three sockets show the pattern. Dragging a block up out of the row (60 px
  or more) and letting go commits it to the pocket; it does not have to be carried to a socket, which is up to
  830 px away (**pick**). It goes to the first empty socket that wants its kind (**pick**). There is no taking back.
  If no empty socket wants it, it lands in the first empty socket marked wrong, and a click throws it away for
  nothing.
  Dragging from a joined button takes one block out of it. With three right blocks the Special is armed and a click
  fires it at any time. Then the pocket is closed for 12 s.
- **Board** (v2). The pattern lying side by side in the row, read slot by slot from the left (it may cut one block
  out of a joined pair). A bracket marks it and a click on the Special button fires it. No cooldown.

### 3.8 Defend, shields, the potion

| Rule | Value | Source |
| :-- | :-- | :-- |
| Defend | a 1.2 s window; hits inside it x0.4 | upd |
| Defend cooldown | 6.0 s from the press | upd |
| Clean Defend (a hit landed inside the window) | 2.0 s of the cooldown back, +0.6 s Focus | upd |
| Shields from Support x3 and Breaker | the same cover as Defend (x0.4), for 2.2 s; no cooldown, no refund, never "clean" | v2, **pick** |
| Several covers on one hit | Defend and a shield do not add up (one x0.4). Guard's "next hit" shield is its own status and multiplies with them, as the game's math does today (Guard x3 under a Defend: x0.14); that hit uses it up | **pick** |
| A monster's move that misses inside the Defend window | counts as clean: the timing was right | **pick** |
| Potion | the game's real health potion, 3 in the starter hero's bag; no hands lock; 14 s rest | v2 |

### 3.9 The monster

- It uses its real move list and the game's real way of choosing (weights, "every 3rd move", an opening move). The
  Thornheart: Bramble Lash, Spore Cloud (applies Spores), Bark Hide (takes 25% less for 10.4 s), and Root Crush on
  every 3rd move (2.6x). The Boar: Gore, Trample, and Thorn Charge as its opening move.
- Each move is a cast bar: 7.6 s (the Boar: 7.2 s). A move with a wind-up, or one that deals no damage, takes 4.9 s.
  A wind-up move's bar is red. The move lands when the bar is full. (v2's times for these two monsters; written as
  a rule for any move: **pick**)
- Its hits roll to hit as today: about 80 to 90% against these heroes, 40 points less under Smoke (**pick**; in
  the browser test every hit landed). Its damage is the game's real math against the real hero: a Bramble Lash is
  about 24 and a Root Crush about 64 on the starter armor, where the spec used a flat 22 and 58 (**pick**).
- The boss's second half, at 50% HP or less: casts 20% faster, a block every 2.6 s. (upd)
- Enrage as today with 1 turn = 5.2 s: an ordinary monster after 78 s, a boss after 156 s, +20% damage per 5.2 s
  after that. (**pick**: the real rule on the new clock)
- A status lasts its turns x 5.2 s and ticks every 5.2 s from the moment it landed; the same status again keeps the
  longer time (v2). Tick sizes are the game's real ones (**pick**): Spores on a Lv 5 hero is about 8 a tick, where
  v2 had picked 5.

### 3.10 The hero

A real Lv 5 hero of the class, made by the game's own code, in its starter weapon and armor. A Lv 5 hero has 12
stat points to place. The test places them so the real formulas land close to the numbers version 2 was tuned with
(**pick**):

| Class | Points placed | Normal hit | HP | Version 2 was tuned with |
| :-- | :-- | :-: | :-: | :-- |
| Warrior | 6 in STR | 18.5 | 134 | hit 18, HP 132 |
| Mage | none | 14 | 130 | hit 14, HP 120 |
| Rogue | 2 in DEX, 3 in END | 14.5 | 122 | hit 14, HP 124 |

Normal hit = the weapon's average + floor(0.6 x main stat); the starter weapons are 4 to 7, the staff 5 to 9 because
it takes both hands. HP = 40 + 10 x level + 4 x END. With all 12 points in the main stat the same heroes would hit
21.5 / 22 / 20.5, 16 to 57% harder, and the fights would be that much shorter; which hero the real game brings to
this boss is tuning for after the test. These numbers are worked out by hand from the formulas and the data; step 1
prints the real ones before anything else.

### 3.11 Not in step 1

Other kinds and Specials, charms, keys and gamepad, the rules for Chill, Blind, Stun and hard-to-hit monsters, the
tower, tutorial steps, any change to the save, to MP or to the old fight.

## 4. The code

### 4.1 What exists (the facts an outside reader may rely on)

- **Screens.** A screen is a class derived from `GameScreen` (`Game/Core/GameRoot.cs:16`): it gets a `World` object
  for sprites, a 1280x720 UI Toolkit `Root`, and `Enter()`, `Tick(dt)`, `Exit()`. `GameRoot.I.Go(screen, fade)`
  switches screens. A fight today is `new BattleScreen(setup)`.
- **`BattleScreen.cs`** (3,997 lines) is the turn-based fight screen. Its choreography and HUD building are
  private: the fighter wrapper, the attack and hit animations, the name plates, the status row, the damage-number
  placement, the menus, and `Finish()`, which pays rewards, records quests and writes the save.
- **Reusable underneath it (public):** `Figure` and `DollHero` (the drawn hero: `Wind`, `Strike`, `Recover`,
  `Play("hit")`, `Play("die")`), `Paper` (the paper monster: `Hit`, `Wounded`, `Fold` for its death), `Fx` (slashes,
  sparks, element bursts, projectiles, heal sparkles, hit-stop, screen shake), `Sfx.Play(name)`, `Fx.StatusLooks`
  (statuses drawn on the bodies), the paper UI kit `Felt` (`MakePatch` sheets, `FeltBar`, `FeltButton`, `IconChip`,
  `Icon` with about 100 hand-drawn icons), `Ui.FloatText` (damage numbers), `UiMotion`, `Tooltip`.
- **Time.** All tweens run on `Anim.Tick`, scaled by `Anim.TimeScale x Anim.Speed`. `Speed` is the x2 battle-speed
  option. `TimeScale` is written by hit-stop (`Fx.HitStop` sets 0.02 and a runner sets it back to 1 on real time)
  and by the kill slow motion. Unity's own `Time.timeScale` is not used by fights. There are no real-time tweens;
  a screen's `Tick(dt)` gets the real frame time.
- **Rules.** `Rules/Battle.cs` (1,108 lines, no Unity types) is the turn-based fight: public actions `Attack()`,
  `UseSkill()`, `Defend()`, `UseItem()`, each of which plays the hero's action and then the monster's whole turn.
  The parts the block fight needs are private: `Strike` (hit roll, damage range, crit), `Land` (armor, resists,
  status factors, payoffs, Defend, the final rounding), `PushApply` (putting a status on: immunity, tick size),
  `PickIntent` (the monster's next move), the status lists, and the turn loop. Statuses count turns, not seconds.
- **Input.** The Input System package. One drag-and-drop exists, in the inventory panel, as local functions
  (pointer capture, a 10 px threshold).
- **Tests and bots.** EditMode tests load `Resources/Data/game.json`, build a `Player` and a `Battle` with a seeded
  dice (`Mulberry32`). An editor bot (`Editor/Playthrough.cs`) plays whole fights with no screen.
- **A test switch exists as a pattern:** `Stage3D.On`, a static bool that is false and is only set from the editor.

### 4.2 What is added

New files only, plus two small edits.

| File | What it holds |
| :-- | :-- |
| `Rules/BlockFight.cs` | The block fight's rules: row, bag, runs, pocket and board, the two clocks, Focus and Flow, Defend and shields, the monster's casting, the statuses' clocks, the end counts. No Unity types. One call, `Advance(realSeconds, slowHeld)`, steps it in slices of 1/60 s and returns a list of events for the screen. Seeded dice. |
| `src/data/blocks.ts`, `Rules/Data/BlockData.cs` | The table as game data, where all content lives: 9 kinds, 3 Specials, weapon timers, cast times by monster and move with the defaults of 3.9. Exported with the rest (`npm run export-data`); `monsters.ts` and `skills.ts` are not edited yet. |
| `Rules/Battle.Blocks.cs` | A second part of the `Battle` class: a few `internal` doors to the real math (below). |
| `Rules/BlockBot.cs` | Three players for the bot table: hands off, plain, good. |
| `Tests/EditMode/BlockFightTests.cs` | The test cases (4.4). |
| `Editor/BlockBots.cs` | Prints the bot table (200 fights each: 2 monsters x 3 classes x 3 bots x 2 Special modes). |
| `Game/Screens/BlockBattleScreen.cs` | The fight screen: backdrop, fighters, sheets and bars, effects, the end panel. |
| `Game/Ui/BlockRow.cs` | The row: blocks, joined buttons, the Next slot, the pocket, the drag. |
| `Game/Core/BlockMode.cs` | The switch `BlockMode.On` (off until the new fight covers the game), the starter hero, the small fight menu. |

Edits to existing files: the word `partial` on `class Battle` (nothing behaves differently), the data exporter and
loader reading the new `blocks` table, and one button on the
title screen that shows only while `BlockMode.On` is true. `BattleScreen.cs`, `RoomScreen.cs` and the save code are
not touched.

### 4.3 How the real math is reused

Through `Battle.Blocks.cs` the block fight owns a real `Battle` object for the hero and the monster and calls:

| Need | Reused as is |
| :-- | :-- |
| A weapon swing, a monster's hit | `Strike` (hit roll, range, crit, then `Land`) |
| A block play | `Strike` with a dice wrapper that answers "yes" to the hit roll, so it never misses |
| Armor, resists, Shock / Weaken / War Cry, Cut's payoff, Defend's x0.4 | `Land`, unchanged |
| Guard's x0.65 / x0.48 / x0.35 | a temporary "takes less" status that `Land` already understands |
| Putting a status on (immunities, tick size) | `PushApply` |
| The monster's next move (weights, every 3rd, opener) | `PickIntent` |
| Enrage | the real rule, with turn = fight seconds / 5.2 |

Rebuilt in the new file, because the old code is tied to turns (each pinned by a test against the real `Battle`):

- a status's clock in seconds and its tick (about 12 lines of the turn code);
- what the monster does when a cast completes (the old "enemy action" without the turn bookkeeping, about 25
  lines);
- the win and loss check;
- the potion (the real item's heal, a rest in seconds).

Never called: the turn loop, MP, cooldowns, the old item rest.

### 4.4 Checks

- **Spec version 2's twelve cases**, turned from "column" to "row": the bag (3 / 3 / 3 in nine draws), joining
  after a block is pulled, the cap of 3, the full row, and eight sums. The hero of these tests is pinned, not the hero
  of 3.10: a one-handed test weapon with a fixed damage (5 for mage and rogue, 6 for the warrior) and a main stat
  of 15 (mage, rogue) or 20 (warrior), so the normal hit is exactly 14 / 14 / 18; the starter armor (3 against
  weapons); scripted dice (no crit, and the monster's damage roll at its lowest, 20). Against the real Thornheart
  (armor 4 against weapons, 12 against magic, 25% weak to Fire and Wind) they must give: Fire run of 3 = 14; the same with Flow = 17; warrior Strike run of 3 with the
  sword's bonus = 21; rogue Cut run of 2 on a poisoned target = 12; a staff bolt = 3; Firestorm = 20; a defended
  Root Crush = 23. These were redone by hand against the real formulas and hold.
- **New cases:** the Focus lock-out and refill; the Defend cooldown and the clean-Defend refund; a Defend spent just
  before Root Crush is not back in time; the second half's speeds; the pocket (commit, wrong block, armed, 12 s);
  the board match through a joined pair; the hands lock running on real time in Slow-Mo; a status ending on its
  second; parity of a tick and of a monster hit with the real `Battle`.
- **The save:** a test plays a test fight and asserts the saved game is byte for byte the same.
- **The bot table**, against the targets the designer already set: Boar: hands off wins 90% or more and takes 2 to
  3 times as long as the good bot, which needs 10 to 20 s. Thornheart: hands off loses, the plain bot wins 60 to
  80%, the good bot 95% or more in 60 to 120 s. No class more than 10 points from another. If the pocket breaks a
  target, only the pocket's cooldown and the Specials' strength are tuned, and each change is reported.

## 5. The screen

Pictures: `docs/blocks_test_layout.png` (Specials by pocket) and `docs/blocks_test_layout_board.png` (Specials by
board). They are wireframes of where things sit, not the final look; the numbers on them are the rows of the table
below. Drawn from `docs/blocks_test_layout.html`. Design space is 1280x720.

### 5.1 Where things sit

| # | Thing | Place (x, y, size) | Note |
| :-: | :-- | :-- | :-- |
| 1 | Hero sheet | 14, 16, 420x122 | as today, without the MP bar |
| 2 | Weapon bar | 52, 112, 360x12 | where the MP bar was: fills until the next swing |
| 3 | Monster sheet | 836, 16, 430 wide | as today: name, HP, "Weak:" line, statuses with seconds |
| 4 | Pause button, fight clock, the Pocket / Board switch | top centre, y 40 | the x2 speed button is gone |
| 5 | Hero | feet at 330, 500 (mage); 690, 500 (warrior, rogue) | melee classes stand next to the monster, see 5.3 |
| 6 | Monster | feet at 950, 500 | as today |
| 7 | Cast bar | over the monster's head, 300x26 | the move's name inside; red for a wind-up; the last 1.2 s of the bar is marked: the Defend window |
| 8 | Bottom strip | y 540 to 720, full width | the green cloth strip of today |
| 9 | Focus bar | 170, 548, 712x14 | on the row's top edge, as in the picked picture |
| 10 | Defend, Potion | 24, 578 and 24, 652, each 132x64 | ring for the 1.2 s window, sweep for the cooldown; potion count |
| 11 | The row | 170, 584, 712x112: six slots of 112 with 8 between | a joined run is one button 232 or 352 wide with pips and x2 / x3 |
| 12 | Next slot | 896, 596, 88x88 | the coming block and a ring filling until it drops |
| 13 | Special | 1000 to 1264: three sockets 72x72 at y 584, the fire button 248x40 at y 664 | Board mode: no sockets, a bracket over three slots of the row |
| 14 | End panel (not in the pictures) | centre, 560x400 | the counts, then Again / Other fight / Other class / Back |

### 5.2 What changes on screen, against today's fight

- **Gone:** the Attack button, the skill buttons, the Items / Flee / Swap buttons, the MP bar, the battle log, the
  "Next: ... ~58 dmg" tag, cooldown numbers, the x2 button, the pauses between turns.
- **New:** everything in the bottom strip (9 to 13), the cast bar (7), the weapon bar (2), seconds on status chips,
  a cool tint over the stage while Slow-Mo is held, "Flow +15%" on a full-speed run of 3, a flash on a clean
  Defend, a cue when the boss enters its second half, the end panel's counts.
- **Kept:** the backdrop, the drawn hero and paper monster, hit effects, element bursts, damage numbers, statuses
  drawn on the bodies, sounds, the paper sheets and bars.
- **Defend cue at the row.** For the last 1.2 s of a red cast the Defend button pulses and reads "Defend now!", so
  a player watching the row does not have to watch the monster's head.

### 5.3 Pictures never hold up the rules

Today one blow is a small play in four beats, and the game waits for it. In real time a swing lands every 2.1 to
2.4 s, plays come as fast as 0.45 s apart, and a cast runs the whole time. So:

- The rules apply a hit the moment it happens; the number pops at once; the animation follows and may be cut.
- A new hero move cuts the one that is running. Hero moves are short (0.3 s for a swing or a small play, 0.45 s for
  a run of 3 or a Special).
- The warrior and the rogue stand next to the monster and strike in place; the mage stands back and bolts fly.
  Nobody runs across the stage and back.
- The monster holds its wind-up pose during a red cast; hits it takes shake it without ending the pose.
- Slow-Mo sets the animation clock to 20% too, so the picture and the rules stay together. It does so through
  `Anim.Speed`, which is free here because the x2 battle speed is off in this fight, and which particles already
  follow. Not through `Anim.TimeScale`: hit-stop writes that one and its runner puts it back to 1. Hit-stop stays
  short and only on runs of 3 and Specials.
- The row itself (blocks sliding in, joining, the drag) moves on real time, stepped in the screen's own `Tick`. The
  tween system has no real-time tweens, and on the slowed clock the row would crawl while the player makes several
  plays.

## 6. Steps

Each step ends in one check. The next starts after the designer's yes.

| Step | What is made | The check | What the designer sees |
| :-: | :-- | :-- | :-- |
| 1 | Rules, the door to the real math, the tests, the bots | tests green; the bot table against the targets | the table |
| 2 | The screen, plain: fighters, bars, the row, the cast bar, Defend and Potion, pocket and board, the end panel | plays from start to end in the editor, 3 classes x 2 monsters | a screenshot and a short clip |
| 3 | Feel: joining, dropping and playing blocks, hit weight by run size, Slow-Mo's look and sound, the cues | a clip at 1920 wide, stepped through for jumps | the clip |
| 4 | The Windows build and a `play_blocks.bat` that starts it with the switch on | the save check; a run on the build | he plays the boss and three forest fights per class |

**How it is started:** the game started with `-blocks` (the bat file) sets the switch; the title screen then shows
"Block fight"; pick a class, then "Forest fight" (a Boar on the Thornwood Path backdrop) or "The Thornheart". Every
fight starts fresh: full HP, 3 potions. The hero is made in memory (a new hero of the class raised to Lv 5 by the
game's own code, stat points placed as in 3.10, starter weapon and armor) and is never saved. No rewards, no quest progress.
The forest fights start from this menu, not by walking a forest room: the room screen writes the save as the hero
moves through it (five places), and the test must leave the save alone. Walking the room comes with the real move.

**Where it is built:** branch `claude/unity-port` in the checkout the Unity editor has open; one worker in the
editor at a time; new files and the two small edits, committed by path.

## 7. Decided, and open

**Decided by the designer (not up for review):** the game moves to this fight (2026-12-12); real time; a row of
blocks with joining runs of 1 / 2 / 3; three kinds per hero; a weapon that attacks by itself; a Slow-Mo meter and a
full-speed bonus; Defend as a timed press; mouse first; the picked HUD layout (the row, Next on the right, Defend
and Potion on the left, Focus on top); our own names and look; the goal of the game is money.

**Open, his calls:** how many slots and how fast blocks come (section 9.1); monsters that move in, one at a time or
in groups (9.2); Pocket or Board for Specials; what INT, DEX and the mana potions mean without MP; how ordinary
fights avoid tiring the player over weeks; the demo and the price.

**Known risks of this design, already seen:**

1. The pocket fires a Special about every 12 s from any three blocks, at strengths that were tuned when a Special
   came about once in a boss fight. Step 1's bot table will show how far that pushes the fight off its targets.
2. A careful player can Defend almost every hit (casts take 4.9 to 7.6 s, the cooldown is 6 s, a clean Defend
   gives 2 s back). That may turn every fight into a rhythm of parries.
3. A Defend spent on the move just before Root Crush, without a clean block, is still on cooldown when Root Crush
   lands (4.9 s later, 4.1 s in the second half). Root Crush is about half the hero's HP.
4. Real-time ordinary fights, hundreds of them, in a game meant to be played for weeks.
5. Nobody but the designer has played any version of this.

## 8. For the outside reader

You cannot see the code. The only code facts are those in section 4.1; where you go beyond them, write "guess".
Section 7's decided list is not up for review. No praise. At most ten points, the most important first; for each:
what to change, why, and what it costs. Then answer these:

1. **The clocks (3.2).** Is any timer on the wrong clock? What does Slow-Mo let a player exploit (a 1.2 s Defend
   window is 6 real seconds in Slow-Mo; up to six plays fit in one full meter)?
2. **The pocket.** A Special from any three blocks every 12 s at 1.32x to 1.60x, against a run of 3 at 1.15x that
   needs three alike side by side. Is the Special too cheap? Which one number would you change first, and why?
3. **Defend.** Risks 2 and 3 above: is either a real problem, and what is the smallest fix?
4. **The door to the old math (4.3).** Making `Battle` a `partial` class and calling its private `Strike` and
   `Land` from a second file, against moving that math into a shared static class (a bigger edit to tested code).
   Which would you do for a test, and what breaks first with the `partial` door?
5. **Eyes and hands (5.1, 5.2).** The cast bar over the monster's head with a cue on the Defend button, or beside
   the row, or both? And the pocket: is "drag a block up out of the row and let go" safe enough when there is no
   taking back, or should it need a carry to the socket? Name a game that solves "watch your hand and the enemy's wind-up at once" well, and how.
6. **The counts.** The end panel shows: seconds, HP left, runs of 1 / 2 / 3, Specials, blocks put in the pocket
   and thrown away, blocks lost to a full row, share of time in Slow-Mo, Defends (clean / all), Root Crush blocked
   or not. What is missing to tell "fun" from "not fun" after twelve fights?
7. **Smaller.** What would you cut to halve step 1 without losing a fight worth playing?
8. **More blocks (9.1).** Nine slots and a block every 1.5 s: what breaks first (reading the row, the point of
   Slow-Mo, the pocket)? Is there a better lever for "more to do" than raw supply?
9. **Distance (9.2).** With one monster at a time, does a distance create different approaches, or is it empty
   without groups? What is the smallest rule set that makes a walker and a shooter play differently for each class?

## 9. Proposed by the designer on 2026-12-12, not yet in the rules above

Both came from looking at the layout picture. Picture of both: `docs/blocks_fight_ideas.png` (above: a row of nine
and a close-combat monster coming in; below: a ranged monster that stays back), drawn from
`docs/blocks_fight_ideas.html`.

### 9.1 More blocks in the row

His words: "I think we need more block in the feed."

What the numbers of section 3 give (a small simulation of the row alone, 10 minutes, two ways of playing):

| Slots | A block every | Plays as soon as there is a pair | Waits for runs of 3 | Blocks in the row on average (pair player / patient player) |
| :-: | :-: | :-- | :-- | :-: |
| 6 | 3.0 s (section 3) | a play every 4.1 s | a play every 5.0 s | 2.4 / 3.7 |
| 6 | 2.0 s | every 2.7 s | every 3.4 s | 2.4 / 3.6 |
| 9 | 2.0 s | every 2.8 s | every 3.6 s | 3.3 / 5.5 |
| 9 | 1.5 s | every 2.1 s | every 2.7 s | 3.3 / 5.5 |
| 9 | 1.2 s | every 1.7 s | every 2.2 s | 3.3 / 5.5 |

No blocks were lost to a full row in any of them. So with section 3's numbers the row never fills and the player
waits about 5 s between plays: the lever is how fast blocks come. More slots matter once blocks come faster: with
9, a patient player gets 54% of the blocks out in runs of 3, with 6 it is 43%.

**Proposed:** 9 slots, a block every 1.5 s (1.3 s in the boss's second half), 6 blocks at the start, the same bag
of nine. The hands lock stays 0.45 s.

**Cost:** twice the blocks is more than twice the damage for a patient player: runs of 3 go from about 3 a minute
to about 7 (20 blocks a minute with 43% in runs of 3, against 40 with 55%), and each brings its sure status and
0.8 s of Focus. The strengths of runs (or the monsters' HP) and the Focus refund are set again by step 1's bot
table against the same targets (an ordinary fight 10 to 20 s, the boss 60 to
120 s). Section 3's "tuned by 3,600 bot fights" no longer covers them. The weapon's share of the damage drops, the
dagger's and the staff's "next block 0.55 s sooner" is worth more, and Slow-Mo matters more.

### 9.2 Monsters that move in

His words: "maybe the monsters should move in on to the player character? Thus having different enemies like
ranged, closed combat etc. that might require like different approaches, some theory crafting."

**Proposed, the smallest form.** Still one monster a fight. The stage gets a distance.

**Reach belongs to the move, not the monster, and the data has it already:** every monster move is melee, pierce or
magic. A melee or pierce move needs the monster next to the hero; a magic move reaches from anywhere.

| Rule | Value |
| :-- | :-- |
| The hero | stands still, left, every class |
| A monster | starts at the far side. It casts magic moves from where it stands. When the move it has picked needs reach, it comes in: the move's bar fills as it comes and the hit lands when it arrives. Once in, it stays in |
| How fast it comes in | one new number per monster: the Boar charges in about 3 s, a Mossling or Bandit walks in about 6 s, the Barkshell Beetle crawls in about 9 s |
| Chapter 1, from the real move lists | Boar, Bandit, Beetle: every move needs reach, they come straight in. Mossling: slams up close, puffs spores from afar. Ash Imp: spits cinders from afar (two of its three moves are magic) and comes in only to claw. No chapter 1 monster has only ranged moves |
| A true shooter that keeps its distance | one more field per monster, later, when a monster is made for it |
| A boss | starts in reach, as today (the Thornheart is rooted) |
| The hero's reach | a sword or dagger swings only at a monster that is in; a staff's bolts and every block play reach anywhere |
| Changing the distance | each class gets one way, on a run of 3 of one kind: push back (it has to come in again and its cast waits), or pull in (a monster standing off is dragged into reach). Which kind, per class, is set in step 1 |

**What it buys:** monsters that play differently without new rules on the row; the time before the first hit as
something to use (the warrior shouts while the Boar comes in, the mage wants it kept away); a stage that moves, for
the clip; one more thing a copy has to get right.

**What it changes in this plan:** it reverses 5.3's "the warrior and the rogue stand next to the monster and nobody
runs across the stage": the hero now stays left and the monster crosses. The cast bar follows the monster. Layout
rows 5 to 7 move. The classes stop being equal by default (a staff reaches a shooter, a sword does not), so the bot
table needs each class against a walker and against a shooter. It is a third thing to watch, on top of the row and
the cast bar.

**The fork: one monster at a time, or groups.** Groups (a walker in front of a shooter; blocks that hit the front,
the back or all) are where the theory-crafting gets deep. They are also a different rules engine: today's fight
math is one hero against one monster, and 4.3 reuses it by owning one real `Battle`. **Proposed:** one at a time in
step 1, groups as their own step right after.
