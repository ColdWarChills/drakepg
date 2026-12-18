# Which hits read best in the mask climb?

**Pick B and refine it.** The short recoil lets you see the second enemy take the hit while the first is still moving. The longer rebound in C gives the launch more weight, but lingers across the next hit. In all three versions the smoke hides part of the throw.

These are my ratings from reviewing matched recordings, with equal weight for each column. The response score describes the visible recovery and when the next action reads clearly. No input latency hardware or human panel was involved.

| Version | Response | Clarity | Weight | Frame pacing | Mean / 10 |
|---|---:|---:|---:|---:|---:|
| A · Original | 7 | 6 | 6 | 8 | 6.8 |
| B · Quick recovery | 9 | 7 | 8 | 9 | 8.3 |
| C · Long rebound | 7 | 7 | 8 | 9 | 7.8 |
| B refined · Clear impacts | 9 | 9 | 9 | 9 | 9.0 |

## What changed

- **A** used the existing motion on `5cdf472e`. A thrown body tilted around its feet. Consecutive hits slowed combat for up to 75 ms each.
- **B** rotates around the body in flight and uses damped springs for the weapon lunge, recoil and landing. The first hit slows combat for 78 ms and additional collisions for 28 ms. Mask styles and rounded corners skip unchanged work.
- **C** uses the same interface changes, with less damping, a 155 ms slowdown on the first hit and 65 ms per collision. It overshoots farther and takes longer to settle.
- **Refinement of B** keeps a short pause, carries measured speed into each knockout and replaces the smoke with sparks and dust. A fixed physics clock keeps hit timing consistent. Only this version is kept in play.

## How to repeat the measurement

Open Boot in Unity Play. Call `Drakepg.ClimbBenchmark.Start(path, 3, 0)` with a fresh absolute CSV path for normal play or use `-1` for the uncapped comparison. Poll `Drakepg.ClimbBenchmark.Status` after the run. The harness warms up once, then plays the first two waves of seed 12 three times, checking a smash, a reversal, eight kills and full health. It restores the prior cap. It does not record images or include screen transitions in those samples.

The test ran in the Unity 6.3 editor on the local RTX 5070 Ti at 2560 × 1440, with vertical sync off. The monitor reports 74.92 Hz. FPS measures rendered frames per elapsed second. The 95th percentile is the time within which 95% of the frames finished. Allocation is Unity’s whole-frame counter in the editor. Compare it at the same cap. The videos use a separate fixed 60 FPS recording pass.

| Uncapped trial | Frames | Average FPS | 95th percentile | 99th percentile | Worst | Median bytes per frame |
|---|---:|---:|---:|---:|---:|---:|
| A | 6,137 | 242.9 | 4.89 ms | 5.73 ms | 19.68 ms | 34,995 |
| B | 6,418 | 266.4 | 4.52 ms | 5.15 ms | 24.57 ms | 13,999 |
| C | 6,669 | 266.1 | 4.54 ms | 5.10 ms | 24.69 ms | 13,999 |
| B refined | 6,662 | 275.6 | 4.37 ms | 4.87 ms | 23.21 ms | 13,715 |

| Cap check | Replays | Average FPS | 95th percentile | 99th percentile | Frames over 16.67 ms |
|---|---:|---:|---:|---:|---:|
| Original 60 | 2 | 60.1 | 18.39 ms | 19.18 ms | 530 / 1,018 |
| Original 75 | 1 | 75.0 | 15.29 ms | 15.89 ms | 5 / 636 |
| Original 120 | 1 | 119.9 | 10.11 ms | 11.11 ms | 1 / 1,011 |
| Refined 150 | 3 | 149.9 | 8.58 ms | 9.27 ms | 2 / 3,631 |

The climb now requests two frames per refresh on a slower display or one on a faster screen, bounded to 120–240 FPS, when the normal target is 60 and vertical sync is off. Leaving the climb restores the old target. This changes rendering and input sampling. The display still shows about 75 refreshes per second. There were occasional longer frames, including one at 24.58 ms on the new default. Uncapped results measure headroom on this machine. The second comparison below adds a Windows player check.

## Physics check

With the earlier variable step, pressing the same masks at 0, 0.76 and 5.15 game seconds gave 372–378 damage on the first impact depending on frame rate. The charging boar could be 17 world units farther ahead. With fixed 1/600-second steps the first impact deals 379 and all eight impacts give identical damage and positions in the regression test at 24, 30, 50, 60, 75, 90, 120, 144, 165, 240 and 360 Hz. The actual time of a human click can still vary by one input frame.

## A closer look at two collisions

The first comparison missed two things in crowded fights. Watch the third hit of the opening throw, then the second time a cursed enemy switches sides. I graded these moments separately on how easy it is to follow the bodies, read the damage and tell what caused the summon. These scores are my visual judgments on the same recorded inputs at 60 FPS. Frame times are separate.

| Trial | Score out of 10 | What I saw |
|---|---:|---|
| D · Winner of the first comparison | 6.5 | A falling body crosses the floor. The third number sits on the flash. A new ally appears across the room. |
| E · Rotate around the torso | 7.5 | The live enemy stays in front. The number still blends into the sparks. |
| F · Move the numbers | 8 | All three hits read in sequence. Two lightning bolts cross the next collision. |
| G · Fly back | 8.5 | Reusing the actual creature makes the transfer clear. For a moment it almost disappears when it turns edge-on. |
| H · Add the mask | 9 | The Necromancer face explains the flip. The second face crosses the first damage number. |
| I · Two arcs | 9.3 | The second mask clears 247 on its way back. The two spirits still overlap a little on landing. |

**Keep I.** The first spirit takes the short route. The next one flies over the damage from the first and both turn around before their first shot. The survivor eases into the empty position when its neighbour leaves. The same two creatures keep their art and animation rigs. Damage, attack timing, the two-ally limit and the number of shots are unchanged.

## Frame pacing in the second comparison

I reran D during this session because its uncapped frame rate changed considerably between sessions. Compare rows within this table. The first table above is from an earlier session. The method is the same. The peak update times below cover just the climb’s update, including its rendering commands. They leave out later UI layout, the rest of the engine and display presentation. For each of three replays I took the maximum update time in each interval and then the median of the three maxima. The intervals in game seconds were 2.72–2.81, 5.51–5.57 and 5.61–5.68.

| At a 150 FPS target | Average FPS | p95 / p99 | Worst frame | Wave entry | First spirit | Second spirit |
|---|---:|---:|---:|---:|---:|---:|
| D rerun | 149.8 | 8.80 / 10.28 ms | 15.59 ms | 2.86 ms | 3.25 ms | 3.95 ms |
| G | 149.8 | 8.90 / 10.24 ms | 41.37 ms | 0.92 ms | 0.61 ms | 0.64 ms |
| H | 150.0 | 8.87 / 10.24 ms | 13.01 ms | 0.91 ms | 0.68 ms | 0.69 ms |
| I | 149.8 | 8.98 / 10.16 ms | 37.07 ms | 0.87 ms | 0.68 ms | 0.69 ms |

The new wave now builds one figure per frame while the rest are out of sight. The two summons no longer construct replacement creatures or draw lightning across the whole screen. Uncapped, D averaged 203.6 FPS, G averaged 205.5 and I averaged 205.7. The repeatable improvement is smaller spikes during those events. One of 3,628 frames in I at the default cap still took 37 ms. Only 0.30 ms of that was inside the climb update. The cause remains open.

The separate Windows test player completed three repeats on each of D and I. Its hidden window ran thousands of updates per second with vertical sync on. Those numbers cannot measure displayed FPS. Use the player only as a second check of CPU work. Median peak update times in the same three intervals went from 1.07, 0.91 and 0.95 ms to 0.52, 0.42 and 0.42 ms. This was a local test build using a separate product name. In a self-test build only, launch with `-climb -measure-climb <fresh.csv> 0 3`. Displayed performance on a visible standalone window and slower GPUs is still unverified.

Fifteen focused tests passed. The full 60 FPS replay on seed 12 won with 28 health. The 120 FPS bot lost on floor 4. In a separate trace of the same policy the 120 Hz bot spent two blocks while its own launch shot was still travelling. Both blocks expired during the resulting lift. The two runs had different input times and even different Ranger groups at 17.75 seconds. The fixed-input physics test still passes.

## When the shot and the enemy race to hit first

[See the same shot with three guard cues](../review/entries/2026-12-18_1407_when-to-block-a-landing-strike.json). The comparison puts the opening leader at the attack line and fires a single Fire mask. For the falling pose I advanced the shot and lift to the same point in both versions. These are my ratings for how useful the timing information was.

| Cue | Score out of 10 | Reason |
|---|---:|---|
| I · Original guard prompt | 4 | The top said to defend and the bottom said to wait for the lift. The shield could expire in the air. |
| J · Wait until landing | 7.5 | The instructions agree. After a missed smash the landing can leave just a fraction of a second to react. |
| K · Read the descent | 9 | After the smash window closes, a dangerous landing shows the time to the blow. The creature draws back into its swing during the fall. |

**Keep K.** The forecast compares projectile travel and wind-up time. When the shot wins, the gold guard cue waits. When the swing wins, the player still sees the block cue. During the fall, remaining flight time counts against the shield’s lifetime. A shield can still be spent early. No block, hit or damage is automatic.

In the 120 Hz simulation on seed 12, J blocked at 16.30 seconds on the final floor. K gave the cue at 16.15 seconds for the same blow at 16.46. The editor driver now watches the same cue. Its 120 FPS run went from a loss to a win at 100 health. This is a different decision by a script, so it says little about human difficulty.

I tested a single Fire shot against a healthy enemy already winding up, at three masses (1, 1.38 and 2.4) and the eleven frame rates above. In each trial the script blocked on the first cue and checked that a parry followed. I swept 145 starting wind-ups from 0 to 1.44 seconds. A closer sweep from 1.252 to 1.262 seconds in 0.1 ms increments found 429 false cues out of 3,333 attempts. The original prediction missed ties because shots move on the tick their wait ends and resolve before the swing. K now checks the actual tick order for close calls. The final wide sweep, close sweep and close sweep with focus held passed all 11,451 attempts. This leaves changes of focus during the race and stray shots from other creatures outside the test.

K averaged 149.8 FPS at the normal cap in the editor, with 95% of frames within 9.05 ms and 99% within 10.22 ms. One of 3,629 frames took 35.10 ms. The climb update accounted for 0.43 ms of that frame. Uncapped, K averaged 205.8 FPS. The second summon still peaked at 0.69 ms using the method above.

## When to send the boar back

[Watch four versions of the charge, then the same pair played twice](../review/entries/2026-12-18_1437_catch-the-charge-at-the-gold-end.json). The first five seconds show seed 12 at half speed. The original footage comes from I, which has the same charge as K. The second half shows seed 2 at normal speed. The player gets a pair of Necromancer masks and the game draws the same next masks in both fights.

| Version | Response | Clarity | Weight | Frame pacing | Mean / 10 |
|---|---:|---:|---:|---:|---:|
| K · White line | 7 | 6 | 6 | 8 | 6.8 |
| L · Lower stance | 8 | 7 | 8 | 8 | 7.8 |
| M · Diamond | 9 | 8 | 8 | 8 | 8.3 |
| N · Gold finish | 9 | 9 | 9 | 8 | 8.8 |

**Keep N.** In L the boar crouches and pushes away from the ground, with the steps spaced by distance. Its shorter label clears the next health bar. M won the first comparison. I could track the diamond above the masks, though I had trouble distinguishing the two oranges. In N the end stays yellow with dark arrows, and the diamond grows as it crosses that boundary. The shot follows the compressed body. The boar carries its forward lean into the impact and springs back.

The 440 ms reversal window is unchanged. The last 36% of the distance takes about 174 ms in game time. The first floor slows the charge to 66% speed, so the gold segment takes about 263 ms on screen before any manual slow motion. Force increases continuously. The gold boundary uses the same constant as the PERFECT result. Clicking anywhere in the strip still works.

### Does waiting help?

I tried seeds 1 through 512. The first two clicks were a single Fire mask and the first group at 0.76 seconds. At the start of the second wave, 342 hands had a pair on the left and 170 had a triple. I gave each policy 3.8 game seconds from the start of that wave, stopping early at the break. I checked the strip every 5 ms. The repeated-click policy spent the largest available group every 200 ms, breaking ties to the left and using singles when necessary. No run used the shield or manual slow motion.

| Play | All four down by cutoff | Health still full | Mean plays | Mean masks left |
|---|---:|---:|---:|---:|
| First group immediately | 0 / 512 | 0 / 512 | 1 | 7.67 |
| First group as the strip opens | 170 / 512 | 512 / 512 | 1 | 7.34 |
| First group 65% through the strip | 170 / 512 | 512 / 512 | 1 | 7.34 |
| First group 95% through the strip | 512 / 512 | 512 / 512 | 1 | 7.67 |
| Largest group repeatedly | 263 / 512 | 512 / 512 | 6.59 | 0.38 |

On seed 2 the early throw left the boar with 29 health after the first volley from the two summoned spirits. A second volley finished it. The late throw dealt 138 on contact and the first volley cleared the wave. The real gain here is keeping a hand for the next fight. Repeated clicking still got through the test interval without losing health. These results cover one wave and one opening. A human playtest is still needed to tell whether the reward is clear enough to change that habit.

To reproduce the last two clips, start fresh on seed 2 before each call. Use `MaskClimbDrive.Record(folder,316,false,60,true,.02f)` and repeat in a separate folder with `.95f`. The driver skips saving the setup frames. Both runs use the regular Play action.

### How smooth was the charge?

I recorded frame intervals separately from the clips, in the same editor and at the same resolution as before. After one warm-up I measured three replays per variant and five for the final version.

| Version | Frames | Average FPS | p95 / p99 | Worst frame |
|---|---:|---:|---:|---:|
| K rerun | 3,627 | 149.8 | 9.11 / 10.21 ms | 38.07 ms |
| L | 3,629 | 149.8 | 8.99 / 10.20 ms | 27.63 ms |
| M | 3,628 | 149.9 | 8.88 / 10.09 ms | 36.46 ms |
| N | 6,051 | 149.8 | 9.24 / 10.27 ms | 45.23 ms |
| N uncapped | 4,977 | 205.7 | 5.92 / 6.65 ms | 35.80 ms |

The four variants are close enough that I gave them the same pacing score. At the normal cap 6,050 of N’s 6,051 frames finished within 16.67 ms. The median peak climb update for the second summon stayed at 0.68 ms. These are editor frame intervals. Displayed standalone performance remains unverified.

The benchmark now records the time before the climb update and the change in the collection count each frame. Including an initial five replays of K, all seven intervals over 16.67 ms coincided with a garbage collection. Five stalled before the climb update and two after it. In N’s 45.23 ms frame, 39.91 ms elapsed before the update and the update took 0.49 ms. This narrows the search. It does not identify which code allocated the memory or separate editor work from player work.

All 21 focused Unity tests passed. A separate rules sweep checked the gold frames and the first frame after the charge over 11 frame rates, 20 offsets per rate and both normal and slowed time. All 24,096 attempts matched the reversal cue. Seed 12 completed all four floors at both 60 and 120 FPS with full health, nine smashes, four reversals and three counters.

## Which spirit fired?

[See the two pairs at half speed](../review/entries/2026-12-18_1921_two-spirits-two-arcs.json). I compared the boar and the round creature on seed 12, then the round creature and knife fighter on seed 2. In each fight I reused the same clicks and reviewed the landings, the first two stars and the recoil. The scores use the same four criteria as the first comparison.

| Version | Response | Clarity | Weight | Frame pacing | Mean / 10 |
|---|---:|---:|---:|---:|---:|
| N · Original | 6 | 5 | 6 | 8 | 6.3 |
| O · Wider stance | 7 | 7 | 7 | 8 | 7.3 |
| P · Hover | 8 | 9 | 7 | 8 | 8.0 |
| Q · Spring up | 9 | 9 | 9 | 8 | 8.8 |

In N the boar hides part of the second creature. The two stars appear at the height of the hero’s staff. O spaces the allies apart and adds recoil, but both stars still look like the hero’s shots. P won that comparison. I could see both launch points and follow the high and low arcs. The boar kept floating between attacks.

**Keep Q.** In the refinement the spirits plant their feet, crouch and spring up just before the shot. Each star grows as it clears its caster. The two paths join the simulation’s horizontal positions by the first place an enemy can be hit. The trajectories change only the drawing. The rules still use the same launch delay, damage, cooldown and number of shots.

The first version of Q left a gap in the formation as soon as the rear spirit spent its last shot. The other moved into that space before the first left. I extended the seed 2 recording to wave three and held each position through the last volley. The stills at frame 431 show the difference. A large approaching enemy can still cover the front spirit briefly as it vanishes.

### Frame pacing with two allies

I measured three replays each for N, O and P and five for Q at the 150 FPS editor cap. Q ran in a later session on the same machine. The last column is the median peak climb update in the second summon interval described above.

| Version | Frames | Average FPS | p95 / p99 | Worst frame | Second summon |
|---|---:|---:|---:|---:|---:|
| N | 3,628 | 149.8 | 8.84 / 10.19 ms | 29.64 ms | 0.68 ms |
| O | 3,627 | 149.7 | 8.90 / 10.16 ms | 44.24 ms | 0.63 ms |
| P | 3,630 | 149.7 | 8.96 / 10.14 ms | 36.61 ms | 0.61 ms |
| Q | 6,044 | 149.7 | 8.92 / 10.33 ms | 37.27 ms | 0.66 ms |

The pacing scores tie. Two frames in Q exceeded 16.67 ms and both coincided with a garbage collection. Uncapped, Q averaged 199.9 FPS across three runs. All 22 focused Unity tests passed, including a new last-volley check. The seed 12 driver won with full health at 60 and 120 FPS. I repeated the 60 FPS run after fixing the final formation change.

### What carries over to the Windows player?

I made two hidden test players in a separate project copy. I used 1600 × 900, disabled vertical sync in the test process and requested 150 FPS. That made the engine run at about the same pace as the editor tests. A hidden window still cannot measure what reaches the display.

The development player crashed during startup on Direct3D 11 and 12 in `Shader.WarmupAllShaders()` before the climb opened. I skipped that call only in the scratch development build to collect memory data. The ordinary self-test player started with the original warm-up and completed three replays. Across its 3,636 frame intervals the 95th percentile was 6.76 ms, the 99th was 8.32 ms and the slowest was 10.61 ms. The editor’s long stalls did not reproduce in this short run. I left the shared boot code and collector settings alone.

The development build recorded allocations across the whole player. The wave countdown was formatting a new string every frame while showing the same tenth of a second. I made it update only when the displayed value changes. I also corrected the benchmark to begin at the end of a frame, since the first sample could include part of an earlier tick. The comparison drops those five partial samples from the earlier run.

| Five measured replays | Before | After |
|---|---:|---:|
| Full frame intervals | 6,060 | 6,060 |
| Mean bytes allocated per frame | 252 | 227 |
| Frames with zero recorded bytes | 51.8% | 71.1% |
| Mean bytes per frame from 1.74 to 2.70 game seconds | 130 | 45 |
| Mean bytes per frame during the two returns, 5.51 to 6.12 | 226 | 225 |
| p95 frame time | 6.78 ms | 6.78 ms |

That saves about 10% of measured allocations over the opening. The largest remaining burst was around the next wave’s entrance. None of the player measurements exceeded 16.67 ms. One collection in the second development run coincided with an 8.59 ms frame.

The final editor rerun averaged 149.9 FPS over 6,045 full intervals, with p95 at 8.80 ms and p99 at 10.18 ms. The longest interval was 12.39 ms. No collection occurred during those samples, so this run cannot establish that the earlier stalls have gone away.
