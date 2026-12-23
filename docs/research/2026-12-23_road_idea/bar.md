# The road idea: rule and bar (written 2026-12-23, before any run of it; second writing after the advisor's read, still before any run)

What he was told: "A shot through the bonfire makes more hits, and its block says so before you click. Then Fire before
Ranger beats Ranger before Fire. That's untested, and it may not cure the waiting by itself." His answer: "Try the road idea".

## The rule, four shapes of it, one code with numbers, one switch (off = today, seed for seed)
A thing on the road helps pieces of ANOTHER mask that go down its road. The block's number says it before the click; HitsAt, the
preview and the cast ask the same function.
- M (one more): while it stands, such a piece makes the hits of one block more (Ranger 4, 10, 30 becomes 10, 30, 40). Hits only: a thing,
  a shield, a charge still ask for real joined blocks. No new number: the tables, levels and chain as they are.
- W (flat): while it stands, such a piece makes +N hits, the same for a lone block as for a three. N grows with the thing's mask's level.
- S (share): while it stands, such a piece makes xM.
- U (used up): the next such piece makes xM and takes the thing along.
Two things of other masks: M counts two more, W adds both, S and U take the better one.
Fused pair: neither of its own two things helps it; a thing of either half helps the others. A gift on a piece changes nothing: the
piece's own mask counts.

On paper, 9 s of blocks (3 Fire, 3 Ranger, 3 Necromancer), hits:
|                                    | today | M   | W 6 | S 1.5 | U 2 |
| waits (30, 30, 3x10), Fire first   | 90    | 109 | 114 | 120   | 120 |
| never waits but keeps Fire         | 72    | 109 | 108 | 93    | 82  |
| the same as row 2, Fire last       | 72    | 72 + next window | same | same | same |
| clicks anything, no fire           | 54    | 54  | 54  | 54    | 54  |
| Fire three then a pair of Ranger, against the other way round | 0 | +20 | +6 | +5 | +10 less what the next piece gets |
So with a thing that stands 10 s and can be renewed every 9 s, most of the worth is in keeping one up, not in the order of two clicks.
What must be shown: that the right click depends on the road (1a), and that the order he was promised is real (1b).

## The hands
One weighing for four hands (reads / blind) x (waits / never waits): hits the click makes now, less what its blocks would be worth kept, plus
what a join brings, plus (only if it reads) what a missing thing would bring. Blind sees the number without the road's share.
Known ones: Picky, Holder, SetPicky, Setter, Any, Masher, Gold (follows the highest number). And the strongest road-blind hand a worker
can write without knowing what it is for.
GATE: under today's rules the new never-waiting hand must be as good as Picky and the new waiting one as good as Holder (within 8 in 100).
Hands and weights are frozen before round 3.

## The sets
A = Fire, Thorn, Necromancer (1-3-2), depth 2. B = Storm, Frost, Ranger (4-5-0), depth 2. C = Ranger, Thorn, Necromancer (0-3-2), depth 3.
A click every 1.3 s. For the careless hands also C at the normal level (depth 1: Any 36 of 128 today, Gold 65), read climb by climb.
Checks: the start masks (0-1-2, depth 1) and his (6-1-2, 1.5 s). Third climbs are played with a fused pair, as in the game.
Counted: runs with all three climbs won, in 100.

## The bar (read at equal difficulty: Picky wins as often as today on each set, within 8 in 100)
1a. READING THE ROAD PAYS (must): never waiting, the hand that reads beats the best of the road-blind ones (blind, Picky, the worker's) by 15 in
    100 or more on at least two of the three sets, and does not lose on the third.
1b. THE ORDER IS REAL (must): the same moment played both ways (a thing piece and another good piece both ready; the thing first, or the other
    first; then the same hand goes on). Thing first makes at least 10% more hits in the next 10 s, the mean of the three sets; today's value beside
    it. SetPicky less Picky (today 0, -1, 0) is reported beside it.
2.  MASHING IS NOT PAID (must): Any, Masher and Gold win no more than today (within 5 in 100), on A, B, C and on C at depth 1, there also climb by climb.
3.  WAITING: the lead of "waits" over "never waits", both reading, against the same lead today. Must not grow by more than 5. At most half of today's =
    "it helps the waiting too"; between = "it does not cure the waiting", and he is told so.
4.  NOTHING ELSE MOVES (must): no change to the monsters. The price is paid by the things and their masks. A set that leaves nothing on the road plays
    exactly as today, seed by seed.
5.  THE NUMBER IS TRUE (must): said against made is counted under today's rules first; the new rule adds no mismatch.
A result within 4 in 100 of its line gets one re-run with twice the runs on further fresh seeds, and that one counts.

## How it is chosen
- Before: under today's rules, how many casts of other masks happen with a thing standing on their road, and how many of those shots really cross it.
- Round 1 (seeds 1 to 128): the four shapes, each levelled with the lever the game would use: first how long a thing stands, then what the piece that
  leaves it hits. This round only picks the shape.
- Round 2: that shape levelled on all three sets, one price per thing allowed (Thorn from C, then Fire from A, then Storm and Frost from B). If no price
  levels a set within 8, it fails.
- Round 3: that one version once, fresh seeds (1001 on), 256 runs a cell, "today" from the same dll on the same seeds. Only this is held against the bar.
  Then somebody who did not build it tries to refute it.
- Every version tried is reported, also the ones that failed. No yes from round 3: nothing is built, he hears why in two lines.

## Before the build, not before the bots
What the eye sees: the rule says "on its road". If shots do not really cross the thing nearly always, the picture has to be another one than "through it".

## Counted before any run of the rule (today's rules, 24 to 64 runs a cell)
- Casts that go down a road where another mask's thing stands: climb 1 48 to 91% on A and B, 30 to 55% on C; climb 2 13 to 59%; climb 3 9 to 47%.
  In climbs 2 and 3 a thing stands on ANOTHER road as often as on the cast's own (climb 3: 31 and 31% for Picky on A). The masks choose the road by
  themselves, so half of a setup would be lost by chance. Decided now, for all four shapes: a thing helps down every road (RoadAny). What it does
  by itself stays on its own road.
- Shots that really cross a standing thing on their own road: 92 to 98% on A and C in climbs 1 and 2, 61 to 85% in climb 3; on B 56 to 91%.
- Said is not made: 0.0 to 0.6% of the casts today (the baseline for bar 5).
- Gate, first try: Blind 39, 34, 22 in 100 on A, B, C (Picky 40, 45, 39), BlindWaits 69, 58, 48 (Holder 58, 75, 59). Not good enough on B and C: weights are tuned
  under TODAY'S rules on seeds 1 to 48 until they are, then frozen.
- Gate passed on fresh seeds (201 on, 96 runs, today's rules), in 100 on A, B, C: Blind 48 44 29 against Picky 35 51 31; BlindWaits 69 75 65 against Holder 69 81 54.
  Read under today's rules 49 51 35. Weights frozen (lab/bots/sets.sh: V never waits, W waits). Best of 12 random settings each, tuned under today's rules only.
- With a thing helping down every road, 68 to 85% of all casts on A and B and 44 to 60% on C would have one standing, for the blind hands too: at 10 s it is close to
  always on. So the time it stands is the first lever, as written above.

## Round 1, first pass (64 runs a cell, seeds 1 to 64, levelled per set by StandFor 4 s and the price on the piece that leaves the thing; U needs no price)
Read against the best blind hand (Blind, Picky), in 100: A, B, C. Today +1 0 +4 (fresh seeds). W6 -12 +2 +8. S1.5 +4 0 +13. U2 +3 -9 -3. M +9 +7 +22.
M is the best of the four and below the bar. Two things to do before judging it, both still round 1:
- M counts one block more. Tried next: two blocks more, and both of these used up by the next piece (so the thing is no lasting buff).
- The hands weigh one click. A planner three clicks deep, reading and blind twins of one code, so a weak bot does not hide what reading could give.

## Round 1, second pass (stronger hands)
The two helpers' hands (they never look at the road): never waits 70 70 55 in 100 on A B C, may wait 85 84 73 (check seeds 501 on, 128 runs; reproduced here to the run). They replace my
weighing hands as the opponents: they are much stronger. Each has a twin that sees the road (one code). So waiting leads by 15 14 18 today with the best hands, not by 25 to 30.
"Old" = the best blind hand with today's habits (it does not know a set-up piece hits less now). It is the honest opponent where a price is used.
- M: sees 70 67 66, best blind 67 70 67. Nothing. M2b (two blocks more, 3 s, priced .4 .15 .5): sees 73 83 62, best blind 77 67 55: -4 +16 +7. UM2 -4 +6 +2. U2 0 -3 +7.
- Order (thing first or the other good piece first, hits in 10 s): today +1.4 +0.4 +1.3; M +2.8 -1.9 +4.2; M2b +1.2 -0.1 +2.1; U2 +3.6 +6.1 +3.6; U3 +1.9 +2.7 +2.2; UM2 +1.2 -1.4 -0.3.
  Why: blocks never end, so whatever comes next gets the help anyway.
- Lead of waiting (best waits less best never): today 15 14 18; M 18 16 17; M2b 6 -6 16.
- Why seeing pays so little: the help goes to the pieces a good hand clicks anyway. The road must change WHICH block is best.
Shape F, written down before any run of it: with a thing of another mask standing, a lone block makes the hits of three joined (once, however many things stand); joined pieces as today.
For its order test the "other piece" is a lone block of another mask, because that is the piece the rule helps. The bar stays as it is.

## Shape F, results (64 runs a cell, seeds 1 to 64; levelled: Picky 33 39 42 against today's 35-40 45-51 31-39; StandFor 4, set-up pieces at .6 .35 1)
- 1a: sees 69 70 75, best blind (today's habits) 64 66 69: +5 +4 +6. Seven random tunings of the seeing hand (40 runs): 63 to 76 on average, no hidden gain.
- 1b: thing first or a lone block first: +6.3 +2.1 +6.2 (today, the same two pieces: +2.6 +1.9 +2.4). With a good piece as the other: +1.3 -4.3 +4.0.
- Lead of waiting: best waits 78 73 89, best never 69 70 75: 9 3 14 (today 15 14 18).
- Careless: Any 6 8 2, Gold 19 31 8 (today Any 4 4 0; Gold 9 to 13 on A and B, 5 on C): Gold gains.
## Where it stands after round 1
Ten shapes: M, W, S, U2, U3, UM1, UM2, M2 at 3 s with a price (M2b), the same without, F. None reaches 1a (15 on two sets) or 1b (10%). Best on 1a: M2b -4 +16 +7, F +5 +4 +6.
Shape H, written down before any run of it: the piece ONE BLOCK SHORT of a full one leaves the thing (two of Fire or Thorn, one of Storm or Frost), a full piece only hits. The help is one of
M (one block more), M2 (two), F (a lone block as three). Idea: the awkward piece one waits with today gets a use, and a good hand avoids it by habit, so the help does not come by accident.

## Shape H, first results (64 runs, seeds 1 to 64, StandFor 6, no price; Picky A 48 / C 31 with F)
Sees / best blind, never waits: HF A 84/58, C 67/42 (+26 +25). HM1 A 88/67, C 62/52 (+21 +10). HM2 A 91/80, C 70/69. Waiting, best hand: HF 81 80, HM1 88 78, HM2 97 94: lead with HF -3 +13 (today 15 18).
B (Storm, Frost leave theirs with ONE block here) is far too easy for Picky (79 to 100) because a lone block is cast all the time. Next: a shorter stand for a one-block thing.
HF fails point 2 clearly: Any A 30 C 11 d1 58 (today 4 0 30), Gold 58 27 75 (9 5 53), Masher 6 8 66 (1 0 12): careless hands cast pairs at once, so they light it more often than a careful blind hand,
and a lone block is what they cast most. Storm and Frost with ONE block: too easy at any stand time (Picky 81 to 83 at 1.5 to 3 s). Order (HF): +0.4 +1.5 (lone), -2.4 +2.1 (good piece).
Shape J, written down before any run of it: two joined of any of the four leave the thing (Fire, Thorn: exactly two, three only hit; Storm, Frost two or more as today); the help goes to joined pieces only
(J1 one block more, J2 two). HM1b = the same with the help for every piece. Order test for these: the other piece is a pair of another mask whose full piece is three, the one the rule helps most.
J1 (two joined set up, joined pieces get one block more; no price needed: Picky A 36 B 48 C 23 at 6 s): sees / best blind at 6 s A 77/69 B 86/78 C 56/44 (+8 +8 +12), at 4 s 78/62 84/83 45/39 (+16 +1 +6).
Any A 27 B 9 C 5 (6 s), 19 8 5 (4 s) against 4 4 0; Gold A 31 B 12 against 9 13. Order with a pair: A -4.7, C +13.5 (44 to 51 moments, wide). J2: Any A 28 B 33. HM1b: Any A 28 B 59.
So: what makes the road matter helps the careless as well, because random clicks set up by accident as often as the seeing hand does on purpose.
Shape C, written down before any run of it: a thing CALLS one mask, the next one on the stands (fixed, so it can be planned). Only the very next cast can answer, within 3 s: if it is that mask's, it counts
two blocks more; any cast ends the call. Who leaves a thing stays as today (three of Fire or Thorn, two of Storm or Frost), and the thing itself stays as today (10 s).
C2 (set-ups as today): sees / best blind 73/72 89/81 50/42 (+1 +8 +8); Any 3 6 2, Gold 8 19 2, Picky 47 56 30. Clean on the careless, weak on seeing. Next: C2H = the same with two of Fire or Thorn as the set-up.
C2H: sees / best blind 66/59 92/86 42/42 (+7 +6 0), Any 27 5 2, Gold 30 25 19, waits 80/83 88/88 64/59, order -5.7 to +1.2. Not it.
Question: is it the help that pays the careless, or the many cheap things themselves (burn, hold)? Test: two of Fire or Thorn set up, NO help at all; and HF with the things' own effects halved.
Answer: it is the help (no help: Any 8 2, Gold 14 0; HF with halved things: Any 36 9, Gold 55 33). A lone block going from 4 to 30 is a sevenfold jump for whoever casts lone blocks.
Shape HS, written down before any run of it: two of Fire or Thorn (exactly), two of Storm or Frost set up; while a thing of another mask stands every piece makes a SHARE more (x1.5 or x2), 6 s.
HS15: sees / best blind A 73/67 C 47/47, Any 16 8, Gold 47 9. HS20: 81/78 64/53, Any 42 5, Gold 56 22. Not it.

## After 17 shapes
No shape clears points 1a, 1b and 2 together. Order (1b) never passes, because blocks never end: the next piece gets the help anyway. Seeing (1a) passes only with HF (two of Fire or Thorn set up, a lone
block through the thing hits like three joined), and HF pays the careless most of all.
HF on fresh seeds 1001+, 96 runs a cell: sees / best blind, never waiting A 82/72 C 68/51 (+10 +17, was +26 +25 on the tuning seeds); may wait A 85/77 C 84/68; waiting's lead among the seeing +3 +16; Any 29 10, Gold 53 31, Picky 56 35.
Switch off = today, checked again with the newest build: sets A, B, C, hands Picky and Any, 16 runs each, every shared number of the output the same.
Why the careless gain, split in two (HF, seeds 1001+, 96 runs, sets A and C): the hand that clicks the highest number wins 6 and 0 today, 31 and 18 with HF if its number leaves the road's help out
(things set up by accident), 53 and 31 if the number carries the help (the number does the reading for it).

## The other helper's rule against waiting (road rule off), one confirming run, written down before it
Rule: every click brings the next block; the clock alone brings one only every 2.6 s (PullBy 1, PullOver 1, DrawBeat 2.6: a click sooner than 1 s after the last brings only its share).
Seeds 7001 on (never used), 256 runs a cell, today and the rule from the same build. Target as given to the helper: lead of the best waiting hand over the best never-waiting one at most 8 on average, 12 on any set;
Picky within 8 of today; Any, Masher, Gold no more than 5 above today. Waiting hand: the best of the helper's teaching (MindBack .5). Whatever comes out, it is a proposal, nothing is built from it now.

## The first helper (told to prove the no wrong), and the re-run my own rule asks for
It tried five ideas in 14 settings: the call goes to the mask that gains most; a wrong next cast is punished (makes 15 to 40% of its hits). Details in the README beside this file.
Its version "wrong next cast makes 30%, the called mask counts three blocks more, Storm's and Frost's set-up pieces at .75" on seeds 3001 on, 128 runs: sees / blind 80/70 86/73 71/54 (+10 +13 +17), Picky 47 45 36,
Any 8 8 2, Gold 13 23 8. +13 on B is within 4 of the line of 1a, so it gets the one re-run: seeds 9001 on, 256 runs, with today's careless hands from the same build beside it, and the order test it did not run.
This one counts. (Its other version, 15%, has Picky 10 to 15 too low on B and C and is out by the level.)

Result of the confirming run (seeds 7001 on, 256 runs a cell, A B C): best waiting hand today 83 87 71, with the rule 60 44 53; best never-waiting hand today 67 74 47, with the rule 53 57 47 (the other mind 43 41 39).
Lead of waiting: today 16 13 24, with the rule 7 -13 6. Target met on the lead. Picky today 38 39 30, with the rule 37 25 28: B is 14 too hard, so the level is missed there.
Careless on N, today / rule: Any 37 / 29, Gold 47 / 43, Masher 17 / 14: nobody gains. Slower players pay: Picky at a click every 1.5 s A 45 / 38, N 81 / 73; every 1.8 s A 39 / 22, N 80 / 59 (128 runs).
Read with care: a hand that may wait can never be worse than one that never does, so -13 says the waiting hand (made for today's rules) does not play the new rule well; the true lead can be higher.
The gain comes from the waiter winning less, not from the quick player winning more.

Result of the re-run (seeds 9001 on, 256 runs a cell, A B C), version "a wrong next cast makes 30%": sees / blind 78/71 87/70 72/55 = +7 +17 +17: point 1a PASSES. Level passes: Picky 46 38 31, today 46 44 31.
Point 2 FAILS on B: the highest number 14 22 6 against today's 12 6 3, anything 7 12 3 against 4 5 2. Point 1b FAILS: thing first +4.2 +0.3 -1.2% (good piece), +6.7 +4.2 +4.2% (lone block), 5% at best on average.
So the no stands by the bar, but the reason "what pays the reader pays the careless as well" is too strong: with a punishment it holds only on B. This version is not what he was told (a wrong next click is punished, not a right one helped).
Still to measure for the record, no new version: what waiting is worth in it, the careless on N, and the closest helping-only version (HF) on B with today beside it on the same fights.

The last cases (256 runs, seeds 9001 on), version "a wrong next cast makes 30%": what waiting is worth when both hands see the rule 86-78, 91-87, 85-72 = 8 4 13 (today 16 13 24 on seeds 7001 on): about half, so point 3 says "it helps".
On N, rule / today: anything 45 / 41, highest number 58 / 46, biggest at once 17 / 18: the highest number fails there too (+12).
So this version passes 1a, 3 and the level, and fails 1b (5% at best on average) and 2 (the highest number on B and N, anything on B by 2). Near miss, by punishing.
The helping-only version (HF, seeds 1001 on, 96 runs) on B: Picky 83 against today's 42, so far too easy to compare; sees / blind 95/93, anything 49 (5), highest number 69 (4), waits 97/93.
Today on the same seeds: never 69 65 47, waits 84 86 73, Picky 45 42 27, anything 4 5 2, highest number 6 4 0. Order for HF: -0.8 +6.1 +1.4%.

## Corrections (a helper read this diary against the result files; the lines above stay as they were written)
- "After 17 shapes": twenty versions (17 shapes, some in two strengths): ten in the first round, then HF HM1 HM2 J1 J2 HM1b C2 C2H HS15 HS20.
- "Order (1b) never passes": it was counted for nine of the twenty versions and for one of the helper's, on seeds 1 to 32. For the punishing one the "lone block" was often NOT the mask the thing calls, so the thing first was
  often followed by the very click that version punishes. With a lone block of the called mask (other=called) it makes +10 +8 +12 on seeds 1 on and +14 +6 +8 on seeds 11001 on, about 9 on average (today 6 2 2): it just misses.
- "+17" for looking on B in the punishing version is 223 against 178 of 256: +18. "24" for waiting on C (seeds 7001 on) is 23.4: 23.
- The 15% version: Picky 41 30 29 against 44 42 30, so it is too hard on B only; and it made the monsters tougher (RunHp), which point 4 forbids.
- "In climbs 2 and 3 a thing stands on ANOTHER road as often as on the cast's own": true for climb 3 only (36 and 32% on A); in climb 2 45 and 24%.
- "what pays the reader pays the careless as well": C2 (a call, no punishment) kept the careless down as well, but looking won only 1 to 8 more there.
- HF was never levelled: Picky +11 on A, +41 on B, +8 on C. So part of what clicking anything wins there is simply an easier game.
- The result files of the test "no help at all" and "halved things" were not kept.
- The helper's five ideas: the call goes to the mask that gains most instead of the next one on the stands; four blocks more instead of two; a wrong next cast makes 40, 30, 25 or 15%; weaker Storm and Frost casts when they
  leave their thing; tougher monsters.

## After the check by three helpers (one on this record, one on the claim about waiting, one fresh designer)
Waiting under "every click brings the next block", with hands made for that rule on both sides (seeds 11001 on, 256 runs): may wait 62 63 59, never waits 63 61 51: lead -1 +2 +8 (before, with hands made for today's rules, 7 -13 6).
The designer picks this rule over the punishing one, as a pace fix, with one change: a thin row fills quicker (today: at two blocks or fewer, twice as fast), so that a slow player is not left with nothing to press.
Written down before any run of it: P1 = at four blocks or fewer a block every 1.5 s, else 2.6 s (LowRow 4, LowDraw 1.73); P2 = 1.73 s and 3 s (DrawBeat 3); P3 = 1.5 s at three or fewer. Chosen on seeds 1 on (96 runs), then the
one chosen is run once on seeds 13001 on, 256 runs, with today beside it. Wanted: Picky at a click every 1.8 s wins at least 72 on N (today 80, bare rule 59); waiting leads by at most 8 on average and 12 on a set; Picky at 1.3 s
within 8 of today on A, B, C; anything, biggest, highest no more than 5 above today on N.
Seeds 1 on, 96 runs (A B C): P1 waits 71 79 72, never 79 68 65, Picky 54 70 57, slow A 33 N 71, on N anything 44, highest 54, biggest 24: far too easy for the simple player, and the careless gain.
P2 waits 64 66 58, never 62 68 45, Picky 39 43 44, slow A 25 N 71, N 29 47 23. P3 waits 73 69 59, never 68 60 54, Picky 31 44 41, slow A 25 N 65, N 38 49 16.
Chosen: P2 (nearest to what was wanted; Picky on C 13 to 17 easier than today). One run on seeds 13001 on, 256 runs, today beside it; also a click every 1.5 s, his own pace. This one counts.
Result of that run (seeds 13001 on, 256 runs, A B C), today / P2: best waiting hand 88 86 75 / 66 61 63; best never-waiting 66 73 50 / 61 67 60. Lead of waiting 21 12 25 / 6 -5 3: 19 / 1 on average, met on the average and on every set.
Picky at 1.3 s 38 44 32 / 41 43 41 (C 8 easier, on the line), N 80 / 77. On N anything 36 / 35, highest 44 / 48, biggest 17 / 16: met. The quick careful hand loses nothing on average (63 / 62), which the bare rule did not manage.
Slower hands: every 1.5 s A 47 / 35, N 80 / 79; every 1.8 s A 46 / 24, N 84 / 62. Wanted 72 on N: NOT met (the 71 on seeds 1 on was luck). So the thinner row's faster clock does not keep a slow player whole.
The row of the best never-waiting hand holds 4.3 3.9 5.0 blocks instead of 3.5 3.2 4.0. Who waits casts a three in 28 22 27% of the clicks instead of 38 28 33%.
Both hands were tuned for the bare rule, not again for P2. A proposal; nothing is built from it.
Check of the last setup (all hands, `other=called`): the patch on a clean copy gives the same output as this setup, and this one the same as the copies the numbers came from, four cases of four (equal entries in the printed list
of lost floors came out in the order the threads finished; they are sorted now).

Written down before the run: "hammering gains nothing" was never counted. Fast hands (a click every 1.0 and 0.6 s; Any, Masher, Picky; A and N), seeds 14001 on, 128 runs, today beside it. Wanted: no careless hand more than 5 above
today at the same speed, and no hand better at 0.6 s than at 1.3 s because of the rule.
Result, today / P2, a click every 1.0 s: anything A 4 / 3, N 37 / 51; biggest A 2 / 2, N 13 / 27; Picky A 33 / 46. So the careless DO gain at a click a second: the line "hammering gains nothing" was wrong. Why: today a block a second
whatever one does; P2 gives 1.33 a second to whoever clicks once a second, 1.10 at 1.3 s, 0.89 at 1.8 s (more while the row is thin). The slow pay and the fast gain for the same reason.
P4, written down before any run of it, the last one: a click sooner than 1.5 s after the last brings only its share (PullOver 1.5), the clock 2.6 s, 1.73 s at four or fewer (LowDraw 1.5): 1.05 a second for everyone at 1.5 s or
quicker, 0.94 at 1.8 s. Seeds 14001 on, 128 runs, today beside it. Wanted: anything, highest, biggest within 5 of today at 1.3 and 1.0 s on N; Picky at 1.8 s at most 12 below today; Picky at 1.3 s within 8; waiting at most 8 on average.
Result of P4 (seeds 14001 on, 128 runs, A B C): waits 61 53 52, never 46 35 42: waiting leads by 14 again. Picky, today / P4: 1.3 s A 55 / 21, B 45 / 20, C 28 / 27, N 77 / 59; 1.0 s A 33 / 0, N 75 / 17; 1.5 s A 41 / 36, N 83 / 71;
1.8 s A 45 / 31, N 82 / 66. On N at 1.0 s anything 37 / 1, highest 59 / 8, biggest 13 / 0. Out. Why my arithmetic was wrong: today's clock gives TWO blocks a second while the row holds two or fewer, and quick hands live off that
(their row holds 2.8 blocks, 3 or fewer 75 to 80% of the time). Whoever tunes this further counts the blocks a second at each pace first.
His own masks (Stone, Fire, Necromancer) at his own pace (1.5 s), seeds 16001 on, 128 runs, depth 1 / depth 2. Today: waits 90 / 74, never 80 / 58, Picky 71 / 40, highest 37 / 7, anything 14 / 2; at depth 3 waits 31, never 27.
P2: waits 76 / 38, never 71 / 41, Picky 58 / 21, highest 11 / 6, anything 7 / 0. So today waiting is worth 10, 16 and 4 to him at best, not nothing as the older hands said, and P2 would make the game clearly harder for him.
End of it: P2 takes waiting's lead and makes speed pay instead. Not ready, not recommended as it is.
A reviewer's point: today's columns and the rule's were played by differently tuned hands. The hands tuned for the rule on today's game (seeds 13001 on, 256 runs, A B C): waits 84 86 72, never 70 73 55. With the best hand on each
side waiting is worth 17 13 19 today, 16 on average (19 as first counted), and the best never-waiting hand wins 66, so the rule costs it about 4. The bare rule had today's faster clock at two blocks or fewer (1.3 s). Verdict unchanged.
