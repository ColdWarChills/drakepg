# The road idea, tried on the bots (2026-12-23): not built

**The idea** (a playtester's first two findings, then the designer's "Try the road idea"): a shot that crosses a thing on the road makes more hits, and its block says so before the click. So Fire before Ranger beats Ranger before Fire, and waiting for joined blocks pays less.

**It does not hold.** Twenty versions, then five more ideas from a helper whose job was to prove the no wrong. None clears the bar that was written down before the first run. One comes near, but only by punishing the wrong next click. The game was not changed.

Numbers are runs with all three climbs won, in 100, at a click every 1.3 s. Sets of masks: A Fire, Thorn, Necromancer (depth 2); B Storm, Frost, Ranger (depth 2); C Ranger, Thorn, Necromancer (depth 3).

## The two closest versions against the bar

- **Only helps:** two joined of Fire or Thorn put the thing on the road (three joined only hit); while it stands, 6 s, a lone block of another mask hits like three joined.
- **Also punishes** (the helper's): a thing calls one mask, the one that gains most. If the very next click within 3 s is that mask, it counts three blocks more; any other click makes only 30% of its hits. A Storm or Frost cast that leaves its thing makes a quarter fewer hits, which keeps set B as hard as today.

Fresh fights, 96 runs a case for the first and 256 for the second; sets A, B, C; in brackets today's game on the same fights.

| What had to be true | Needed | Only helps | Also punishes |
| --- | --- | --- | --- |
| Looking at the road beats not looking (neither waits) | +15 on two of three sets | +10, +2, +17: no | +7, +18, +17: **yes** |
| The thing first makes more hits than the other piece first | +10% on average | -1, +6, +1%: no | +12, +7, +10% (6, 2, 2): just misses |
| Clicking anything wins no more than today | within 5 | 29, 49, 10 (4, 5, 2): no | 7, 12, 3 (4, 5, 2): B just over |
| Clicking the highest number wins no more than today | within 5 | 53, 69, 31 (6, 4, 0): no | 14, 22, 6 (12, 6, 3), and 58 (46) at the easiest depth: **no** |
| A careful, simple player finds it as hard as today | within 8 | 56, 83, 35 (45, 42, 27): no, too easy | 46, 38, 31 (46, 44, 31): **yes** |
| What waiting is worth | not more than today; half = it helps | 3, 2, 17 (16, 22, 26): **helps** | 8, 4, 13 (16, 13, 23, other fights): **helps** |

- The version that only helps was never brought back to today's difficulty, so its other rows look better than they are.
- The order test plays the same moment both ways and lets the same hand go on. In the first version the other piece is a lone block (158 to 210 moments a set; today 2 to 3%), on fights 1 to 32, in the second a lone block of the mask the thing calls (254 to 353 moments, fights 1 to 32 and fresh ones together). With any lone block instead of the called mask the second one makes only +7, +4, +4%.
- The first showed +26 and +25 for looking (A and C) on the fights it was picked on: the best of twenty nearly always looks better there than it is.

## Why

1. **The row never ends, so the order counts little.** Whatever is clicked next gets the help anyway. None of the ten versions whose order was counted came to +10% on the average of the sets; the punishing one comes to about 9.
2. **Random clicks set things up too,** by accident and often. In the version that only helps, the hand that clicks the highest number wins 31 and 18 on A and C even if its number leaves the road's help out (today 6 and 0).
3. **The number does the looking.** Once the block says "more hits through the fire", whoever clicks the highest number has read the road: 53 and 31.
4. **What keeps the careless down takes the point away or punishes.** A thing that calls one mask, without a punishment, kept them down (anything 3, 6, 2, the highest number 8, 19, 2), but looking then won only 1 to 8 more. The punishment brings looking back, but it is not the idea as he was told it ("makes more hits"): it hits the one who has just set something up, and it names the block to press.

**The helper's five ideas,** in 14 settings: the call goes to the mask that gains most instead of the next one on the stands; four blocks more instead of two; a wrong next click makes 40, 30, 25 or 15% of its hits; weaker casts for Storm and Frost when they leave their thing; tougher monsters (against the bar's point 4). The table shows the best of them that kept today's difficulty.

## What else came out

- **Waiting is worth less than it looked.** On the three test sets, at depths 2 and 3 and a click every 1.3 s, the best hand that waits wins 16, 13 and 23 more in 100 than the best one that never does, and 21, 12 and 25 more on a second set of fresh fights (256 runs each): about 18 on average, 16 with the last and best never-waiting hand. The repo's own hands, `Holder` against `Picky`, say 26 on average, because `Picky` is not the best a hand can do that never waits. With the masks he wore on 2026-12-23 at his own pace (Stone, Fire, Necromancer, a click every 1.5 s) it is about 10 on average (10, 16 and 4 at depths 1, 2 and 3; 128 runs each, so each alone is within the noise).
- In climb 3 a thing stands on another road about as often as on the next shot's own (32 and 36% of the casts on set A), because the masks choose their road by themselves; in climb 2 about half as often.
- The bots' `runs` takes no `worn=`: it always plays the three masks of the start. `loss`, `feel` and `far` do take it.

## Every click brings the next block: waiting stops paying, but speed pays instead (not ready, nothing built)

A click brings the next block at once (one sooner than 1 s after the last only its share). Left alone, one comes only every 3 s, or every 1.7 s while the row holds four or fewer. Today it is one a second, and two a second while the row holds two or fewer. No road rule, no text, no mark: the coming block creeps closer by itself and slides in at each click.

Picked from three on fights 1 on, then counted once on fights nobody had used (13001 on, 256 runs a case), today / with the rule:

| | A | B | C |
| --- | --- | --- | --- |
| The best hand that waits | 88 / 66 | 86 / 61 | 75 / 63 |
| The best hand that never waits | 66 / 61 | 73 / 67 | 50 / 60 |
| **What waiting is worth** | **21 / 6** | **12 / -5** | **25 / 3** |
| A careful, simple player (`Picky`) | 38 / 41 | 44 / 43 | 32 / 41 |

| | A | C's masks at depth 1 |
| --- | --- | --- |
| `Picky`, a click every 1.5 s (the designer's own pace) | 47 / 35 | 80 / 79 |
| `Picky`, a click every 1.8 s | 46 / 24 | 84 / 62 |
| Clicking anything, the highest number, the biggest at once (1.3 s) | | 36 / 35, 44 / 48, 17 / 16 |

- **For it:** what waiting is worth falls from 19 to 1 on average, the quick careful hand loses nothing on average (63 / 62), nobody careless gains at this pace, and the row of the quick hand holds about one block more (4.3, 3.9, 5.0 instead of 3.5, 3.2, 4.0), which is the playtester's finding 5.
- **Against it: speed pays now.** The slow lose (above; the faster clock for a thin row was meant to keep them whole, 72 were wanted where it is 62). The fast gain even without looking: at a click a second and depth 1, clicking anything wins 51 instead of 37, the biggest at once 27 instead of 13 (128 runs each).
- **Against it: with the designer's own masks at his own pace** (1.5 s) the game gets clearly harder: `Picky` 58 instead of 71 at depth 1 and 21 instead of 40 at depth 2, the best hand that never waits 71 instead of 80 and 41 instead of 58 (128 runs each).
- **Against it: fewer big casts.** Who waits casts three joined in 28, 22 and 27% of the clicks instead of 38, 28 and 33%. Three joined cost three blocks and bring one back; a lone block pays for itself. And it is no answer to "I can't distinguish any reason behind blocks".
- **How sure:** today's columns were played by hands made for today's rules. The hands tuned for the new rule, on today's game and the same fights, make waiting worth 17, 13 and 19 (16 on average instead of 19) and let the best never-waiting hand win 66 instead of 63, so the rule costs it about 4. The waiting hand was made by a helper told to make waiting pay again, and the never-waiting one got the same tuning, both for the bare rule below, not again for this one. On that rule and fresh fights the lead was -1, +2 and +8; with the very same settings on both sides the choice to wait added 6, 5 and 13. So waiting is not worthless, and C is the set to watch.
- **The bare rule** (left alone a block every 2.6 s, every 1.3 s while the row holds two or fewer) is not the one to take: on fights 7001 on it costs the quick hands too (67, 74, 47 become 53, 57, 47) and `Picky` 14 on B, and a click every 1.8 s at depth 1 falls from 80 to 59.
- **A last version meant to close both ends** (a click sooner than 1.5 s brings only its share, the clock 2.6 s, 1.7 s at four or fewer) starved the quick hands (a click a second at depth 1: anything 1 instead of 37, `Picky` 17 instead of 75), and waiting led by 14 again. Quick hands live off today's two blocks a second for a nearly empty row. Whoever tunes this further counts the blocks a second at each pace first, and brings the difficulty back at the designer's own pace.
- A fresh game designer, asked to judge this rule and the punishing road version, picked this one, as a fix for the pace only. That was before the counts of the fast hands and of his own masks.

## To go on from here

`lab.patch` holds the whole test setup, made on commit `530fff2c`: every version of the road rule, the rule against waiting, the hands that look at the road and the ones that don't, and the `lab` command. With all its switches off it plays today's game, run for run. It is for a copy of the project, not for the game.

    git apply docs/research/2026-12-23_road_idea/lab.patch
    cd scripts/maskclimb_bots && chmod +x *.sh && ./build.sh ../../unity/Assets/Scripts/Rules lab.dll && . ./sets.sh
    dotnet lab.dll lab 96 from=1001 pace=1.3 hand=NRead,NBlind $A RoadRule:5 Short:2 StandFor:6     # only helps
    dotnet lab.dll lab 256 from=9001 pace=1.3 hand=NRead,NBlind $A RoadRule:7 CallBest:1 RoadMore:3 Wrong:.3 SetHits:1,1,1,1,.75,.75,1,1,1,1     # also punishes
    dotnet lab.dll lab 256 from=13001 pace=1.3 hand=NBlind $A PullBy:1 PullOver:1 DrawBeat:3 LowRow:4 LowDraw:1.73 NevFade:.85 NRest:.8 NAware:.5     # every click brings the next block
    dotnet lab.dll lab 256 from=13001 pace=1.3 hand=HWait $A PullBy:1 PullOver:1 DrawBeat:3 LowRow:4 LowDraw:1.73 NevFade:.7 NAware:.5               # the same, may wait
    dotnet lab.dll lab 32 mode=order other=called pace=1.3 hand=Picky $A RoadRule:7 CallBest:1 RoadMore:3 Wrong:.3 SetHits:1,1,1,1,.75,.75,1,1,1,1     # the same moment both ways: +10.1%

Hands: `NBlind` never waits, `MBlindWaits` may wait (the strongest there are for today's rules); `NRead` and `MReadWaits` are the same two when they look at the road; `HWait` may wait and was made for the rule where a click brings the next block. That rule is `MaskClimb.Pull.cs` and two lines in `MaskClimb.cs` (`Play` and `Step`). Many cases side by side: lines `name|arguments` into `./cells.sh <folder> 7 2 lab.dll`, read with `python readcells.py <folder>`. Under 128 runs a case, a gap of 10 is noise.

`bar.md` is the diary: the rule and the bar as written before the first run, then every version in the order it was tried.
