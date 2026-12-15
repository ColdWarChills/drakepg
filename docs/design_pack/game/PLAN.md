# What to play next

Last checked: 2026-12-15 against commit a9cdf32c.
All steps are proposals. [Direction](DESIGN.md) · [Review and stage tradeoffs](OPEN_QUESTIONS.md) · [Fire](../../FX_LAB_REVIEW_ANSWER.md).

## 1. This week, play the same hand under two weapons

- **Needs** only the existing Try builds screen, Mage, Bog Lurker and the two weapon rules in `BuildTrial.cs` and `BlockFight.Links.cs`.
- **Make** a practice option that deals Fire · Fire · Wind · Fire · Frost · Wind with Heartwood Staff or Briar Fang.
- I ran the C# rules with the trial Mage and Bog Lurker. `new Mulberry32(715)` in the fight constructor deals this hand for both weapons.
- For this option skip `DealTrial` and the scripted `trial.Opener` hint. Keep the pause before the first move. Leave campaign saves alone.
- **Play** from Unity Play → Try builds. Retry the hand with the other weapon, then take a shuffled opening.
- The staff rewards the Fire pair then gold Wind. The dagger rewards Wind first then the Fire triple.
- **Pass** when the player points to the block they plan to save, changes the opening for the other weapon and finds a setup without the scripted hint.
- If they just follow gold, show the neighbours that earned it and replay. Hold off on adding weapons.
- Compare choices. The two weapons also change stance, swings and stats, so clear time alone cannot settle this.

## 2. Bring the line closer

- **Needs** a repeatable opening as in step 1. Use Road test → Mage → Thornwood tier I with the starter staff.
- I ran `BlockSession.Start` with `Mulberry32(556)`. It deals the same slots with Support in place of Frost.
- **Make** a switch for the first Thornwood Path fight only. Keep the current version beside it.
- **Play** Mage against Mossling, Thornback Boar, Mossling. Spend a Fire pair now or make three first.
- Move the front toward the hero with the cast bar. Chill slows both. Stop short of overlap and let the next foe follow.
- On a kill, close the gap from where the survivors stand. Keep rear deaths, row and Pocket intact.
- Keep the 1.2 s walk after the front falls. Keep the last part of the lunge and the Defend cue in sync.
- Keep the hero, camera scale, reach, clock, pay and bolt duration fixed. Change movement alone.
- **Pass** if the player sees who got hit behind, reads the next blow and still times Defend while watching the row.
- Compare equal inputs for time of first cast, rear HP and attack lockouts. Reject added waiting or hidden targets.
- If the advance reads, test a 2× stretch of ground by scrolling repeated scenery under the line. Keep actor size fixed.
- Then test a longer wake by itself. If the throw still looks rushed, compare doubled flight time on the same hand.
- Reject late contact if the next play, death or cast reads out of order. Never delay the damage in this test.
- Show both throws unlabelled. Keep the longer one only if the hit feels stronger and the player still calls the next threat.
- If movement costs clarity, keep today's positions and carry only the wake forward.

## 3. Finish one Fire move

- **Needs** the framing from step 2 and your go-ahead for the lab trial. Keep the default untouched.
- **Make** one cut silhouette around the lit core, then carry its folds through the hit. Follow the [effects answer](../../FX_LAB_REVIEW_ANSWER.md).
- **See** the current bolt, lab fire and folded fire at the same launch, flight, contact and recovery. Play each run against a line and one foe.
- **Pass** when an unlabelled full-speed clip gives away the run, hit order and next threat while the fire still feels as strong as the lab version.
- Check the first throw and overlapping hits in a running fight. Keep the old bolt as fallback until the slower machine passes.
- If a still wins but the hit disappears in play, clear the impact and test again before touching another book.

## 4. Put the discovery on the road

- **Needs** the weapon comparison and readable hits. Use the current map, quest and drops.
- **Make** a first join on the Old Road, a Defend cue at the class guard and optional borrowed-weapon practice in Brindlemoor.
- Try one mixed line in Thornwood. Show the next foe's threat. Pay and credit only the map monster touched.
- Replace the three old skill hints and the promise of a turn-costing Swap. Offer a slot choice on keeping a new book.
- **Play** New Game through the gate, then hunt in Thornwood with the same hero. Check every class.
- **Pass** if a new player makes a pair on purpose, survives the guard or can explain the loss, and knows where to earn a weapon they tried.
- Check the practice exit leaves HP, gear and rewards unchanged. Cut prompts that they skip and still play well without.

## 5. Give the boss a reason to save three

- **Needs** step 4 and the existing Spire interrupt as a model.
- **Make** a visible chance to stop Thorn Charge, then Root Crush, with a damaging triple or Special. Keep Defend usable.
- **Play** the Boar and the Thornheart with each starter. Compare against today's version, including the faster second half.
- **Pass** if the player sometimes spends a pair for an early kill and sometimes saves three for the warning.
- If saving always wins, or a poor draw leaves no safe answer, revise the warning and payoff before tuning HP.
- After defeat show the actual missed threat. Check a retry changes the next move.

## 6. Check the first two hours with strangers

- **Needs** the opening through the Thornheart. Keep the proposed five-player check private.
- **Make** a clean local build without editor test assets and a short silent clip of the weapon changing the first click.
- **Watch** what people expect from the clip, then where they click, hesitate, lose, equip, repeat or quit in New Game.
- Record the first intentional join, first build change and the next goal they name unaided. Include players who never reach the boss.
- **Pass** when people can show the choice the clip promised and choose another fight to try a different answer.
- If they remember only the fire, fix the row-to-hit sequence. If they stop in town, fix that path before making more floors.

## 7. Make the next visit worth it

- **Needs** a readable first chapter and its Spire unlock. Start with the Thornwood flight.
- **Make** a pin from a featured weapon to its floor and a path to the same weapon through Warden marks.
- Before setting a price compare repeat marks, gold, sold gear and wins per minute on easy, milestone and hard floors.
- **Play** through a missed drop. Quit, come back, get the weapon, equip it and use it on a map hunt.
- **Pass** if the player resumes their own hunt unaided and changes a play with the reward. A week of voluntary returns is stronger evidence than a promised replay.
- If repeating the easiest floor buys everything fastest, fix the payouts before extending the grind.

## 8. Carry the fight through the game

- **Needs** the boss test and the return test. Start with the Mire Toad and Bogmother.
- **Make** map versions of the Spire's heal, phase and shell handling. Then cover Heroic pay and the Impling's escape.
- **Play** all remaining map exceptions with the saved build. Check rewards, owed books, losses and old saves before retiring turns.
- **Pass** when every encounter uses blocks and every boss tests something learned earlier.
- Check floors 20 and 28 with real builds. Trace progress to level 50 before adding book batches, tiers or more XP requirements.
- Only then scope the public demo and price from the tested game. Publishing stays your call.
