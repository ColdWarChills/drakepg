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

The climb now requests two frames per refresh on a slower display or one on a faster screen, bounded to 120–240 FPS, when the normal target is 60 and vertical sync is off. Leaving the climb restores the old target. This changes rendering and input sampling. The display still shows about 75 refreshes per second. There were occasional longer frames, including one at 24.58 ms on the new default. Uncapped results measure headroom on this machine. A standalone player and lower-end hardware still need checking.

## Physics check

With the earlier variable step, pressing the same masks at 0, 0.76 and 5.15 game seconds gave 372–378 damage on the first impact depending on frame rate. The charging boar could be 17 world units farther ahead. With fixed 1/600-second steps the first impact deals 379 and all eight impacts give identical damage and positions in the regression test at 24, 30, 50, 60, 75, 90, 120, 144, 165, 240 and 360 Hz. The actual time of a human click can still vary by one input frame.
