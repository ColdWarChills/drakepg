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
