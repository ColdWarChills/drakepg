# Decision workflow: from an idea to a launch, by numbers

Project manager, round 1, 2026-12-19. Round 2 fits it to the analyst's ranking and the marketing officer's figures.

Source tags: **[DB]** my own count in `game_intel.db` (read only, 2026-12-19); **[PLANS count, range mine]** a count from `docs/PLANS.md`, its range worked out by me; **[git]** commit times; **[judgment]** my call, kept few; **[mkt r2]** waits for marketing, round 2.

"Hit" below = a paid game ($4.99-19.99, released since 2025-01-01) with 1,000+ reviews in its first 30 days.

---

## 1. How decisions were made until now

Time = from the go (or the first written note) to the first commit he could press Play on.

| Date | Change | Decided on | Idea to playable |
|---|---|---|---|
| 12-02 | Towns redone 4 times in a day | his look at pictures | 1-4 h each |
| 12-08 | Paper theatre (2.5D) try | his brief | same day; never judged after |
| 12-09 | TS rules cut | a number (26 of 637 commits touched both rule sets) | no build |
| 12-10 | Turn fight to block fight | his play of Gemini's one-file test (1 player, 3 wins) | HTML same night; Unity 12-12 20:09, 50 min after "we are pivoting" |
| 12-12 | Genre: one hero who stays | opinion, a tiebreak (data showed no gap) | loop step 1: 8.4 h (21:42 to 06:04) |
| 12-13 | Block fight inside the main game | his words after play | about 1 h |
| 12-13 | Monsters as a line | his play note | 1 h after his yes |
| 12-13 | Books as the collection, no stat points | his talk with GPT (opinion) | 1.7 h |
| 12-14 | Any class, any weapon | **a bot number** (merge only if every pair within 10 points) | same day |
| 12-14 | The Spire as the farm | his wish | under a day |
| 12-15 | Fight-first opening (Codex) | Codex's call, his pick in its chat | same day; "not played by hand by anyone" |
| 12-16 | Book passives and levels | his idea with GPT (opinion) | about 4 h |
| 12-17 | Sockets, monster orbs | rejected on a description | not built |
| 12-17 | Masks | Gemini's pitch, he liked it (opinion) | four-floor climb in 2.5 h (21:29 to 23:53) |
| 12-17 | The tower as the whole game (a run game) | **a DB count** (Slotbound's shelf), his leaning | the climb above |
| 12-17/18 | Sell like Slotbound: the small-hits study | **market counts** | study about 1 day |
| 12-19 | Mashing must lose | **bot targets** set before the build | 35 min |
| 12-19 | Masks fight, hero gone; each mask has health | his play | 16 min; 30 min |
| 12-19 | Variety: 3 climbs, 6 masks, twists | his words; bots | about 1.3 h (20:24 to 21:44) |
| 12-19 | Brick breaker | his idea + a DB count | not built |

**What it says:**
- **Speed:** a change to a playable core: 15 min to 4 h. A new core from nothing: 2.5 h (mask climb) to 2 days (block fight in Unity). [git]
- **11 direction changes in 10 days** (12-10 to 12-19; tuning rows not counted). [git]
- **Every direction was judged by one player (the designer) or by an opinion.** Numbers led 5 times; only the study and the Slotbound count touched the direction.
- **At least 7 builds were still "waits for his play" or "played by no one" when the next change came** (main-game block fight, any weapon, Spire hunt, Codex opening, equipment playtest, spell levels, loop step 1's own question). [PLANS]
- **"Five strangers play it" was proposed 12-12 and never run.** Outside players to date: zero.
- **Building is not the bottleneck. Getting a verdict is.** The gate clock below is set by play data, which has no history here.
- No history for a 3D core or a core without the block row: the first one built sets the number.

---

## 2. The gates

Left out because it would not change a decision: demo lead time (hits 111.5 days median, n=56; unsold 106.5, n=76 [DB]).

| # | Stage | Made | Measured | Pass | Pass / near miss / miss | Time box |
|---|---|---|---|---|---|---|
| 0 | **Market score** (before any build) | The shelf, by the tag rule in section 3; counted | Hit share on that shelf, with its range | 150+ games and 5+ hits on the shelf [judgment]; low end of the range above the all-games rate | **Pass:** build a core. **Near miss** (point above the all-games rate, ranges overlap): built, but only as one core of a head-to-head. **Miss:** not built unless stage 2 overturns it. Thin shelf: back to the analyst. | 1 day [history: study 12-17/18] |
| 1 | **Core, checked by bots** | 15-20 min of play of one loop, play record on | Three bots: random input, a plain fixed plan, the best plan | Hand-played fight: masher 5% or less, plain 40-75%, best 95%+ [PLANS: 12-19 targets]. No fight (idle, mining, gambling): random input gets under half of the best plan's progress in 15 min, and the plain plan's progress shows a new thing at least every 3 min [judgment] | **Pass:** stage 2. **Miss:** one tune, then retry. Second miss: drop. The designer's play is a check, not a pass. | 2 days [history] |
| 2 | **Outside play, head to head** | Two cores, same length, Windows build, play record, 1 question at the end | Minutes played before quitting (offered up to 30); a second run started unasked (yes/no); "Would you play this again?" (yes/no) | Same 8 strangers who play that shelf (or 12), both cores, swapped order. **Winner: 7 of 8 (or 10 of 12) played it longer** (chance alone: 3.5% / 1.9%; 6 of 8 would be 14.5%). Floor for the winner: median 20 min [his own sessions, 24.5 and 20.8 min, the only baseline] and 5 of 8 start a second run [judgment] | **Pass:** stage 3. **Near miss** (wins, under the floor): one fix round with 8 new players. **Miss** (no 7 of 8): keep both for one more round with 8 new players; still no winner: the market rate decides. Both under the floor: back to stage 0. | 7 days [judgment: no history, the first round sets it] |
| 3 | **Store page + 5 s clip** | Steam page, capsule, muted 5 s clip | Wishlists a day; capsule click rate | [mkt r2] | **Pass:** demo. **Miss:** a new clip and capsule once; second miss: back to stage 0. | [mkt r2] (Steam page review is a calendar fact) |
| 4 | **Demo** | 30-60 min opening | Demo players; median demo playtime; demo players to wishlists | [mkt r2] | **Pass:** festival. **Miss:** fix the minute most quit at (play record), retest once. | [mkt r2] |
| 5 | **Festival (Next Fest)** | Demo in the fest | Wishlists gained in fest week | [mkt r2] | **Pass:** set the launch date. **Miss:** next fest with the fixed demo. | fest calendar [mkt r2] |
| 6 | **Launch** | The game | It is the result, not a gate. Day 7 reviews x 1.9 projects day 30 [DB: day 7 was 42-75% of day 30 in 9 of 10 hits, one at 10%; hits only, a projection] | 1,000 reviews at day 30 = about 75,000 copies (median 75 copies a review [PLANS]) | - | - |

**Why stage 5 stays:** Next Fest was in 37 of 81 hits against 28 of 162 unsold games (46% vs 17%); self-published only: 11 of 40 vs 25 of 143; hand-played real-time 2D fights: 10 of 13 vs 5 of 24 [DB]. Ratios in a matched sample, not hit rates.

**Why having a demo is no gate:** a demo in 56 of 81 hits vs 83 of 162 unsold; self-published only 24 of 40 vs 74 of 143 (60% vs 52%) [DB]. Its numbers count; having one does not.

---

## 3. Continue or switch

1. **Shelf, by a fixed step:** before counting, name the 5 released games nearest to the candidate (same core verb). The shelf = the genre or mechanic tags that 4 of the 5 share, plus 2D or 3D. Analyst and PM name their 5 apart; if the shelves differ, the lower rate counts.
2. **Rate:** hit share on that shelf, games at least 30 days old, with its range. Same filters for every candidate (co-op in or out is his call, below).
3. **No overlap** (the other's low end above today's high end): the other becomes the main candidate; today's game goes into stage 2 against it only if it passes stage 0 itself.
4. **Overlap:** both go into a stage 2 head to head. Nobody keeps a lead for being built: a new core costs 2.5 h to 2 days [git].
5. **Stage 2 overrides the ranking:** 7 of 8 (or 10 of 12) playing the other longer and saying they would play again settles it either way.
6. **Asked again** after every gate result, and when a new candidate is named (stage 0 first). Never between gates on an opinion.

**What it returns today [DB, my recount, games 30+ days old, solo]:** all games 293/21,993 = 1.33% (1.19-1.49). Mask climb labelled "2D + action roguelike": 8/842 = 0.95% (0.48-1.86): **a stage 0 miss**. Shelves whose low end is above 1.86 (no overlap): 2D + souls-like 11/156 = 7.05% (3.98-12.18; its 11 include two famous studios and two adult games), and from PLANS counts (solo, all dates; ranges mine) mining 15/417 = 3.60% (2.19-5.85), gambling 13/307 = 4.23% (2.49-7.11), 2D metroidvania 11/298 = 3.69% (2.07-6.49), bullet heaven 17/520 = 3.27% (2.05-5.17). Overlapping: incremental 49/2,048 = 2.39% (1.81-3.15), 2D campaign RPG 11/982 = 1.12% (0.63-1.99). Too thin: brick breaker about 1/68 (0.26-7.87). **This is not yet the verdict:** the mask climb's shelf must first come from step 1 (its 5 nearest games), which is round 2 with the analyst.

**Filters that move the numbers [DB]:**
- Games under 30 days old were in the denominator: 2,297 solo games. Taking them out lifts "all" from 1.25% to 1.33%.
- Co-op: with co-op and multiplayer games in, "all" is 1.63% (1.48-1.78) and 2D + action roguelike 13/975 = 1.33%. Dropping co-op was never his word. **Open, his call.**
- My recount of PLANS' base, solo, all dates: 304/24,290 (PLANS: 305/24,252). The small gap is the tag list for "solo".

---

## 4. Several candidates at once

- **How many:** 2 cores per round, 3 at most. Build speed allows 2-3 a week [git]. Players set the limit: each plays every core.
- **Same measure:** same length (15-20 min), same players, swapped order, same play record, same one question.
- **Dropped when:** it loses a head to head (7 of 8); or it misses stage 0 and stage 2 does not overturn it; or 2 rounds without passing stage 2.
- **Round:** 1 week, building included [judgment].

---

## 5. What must be measured that is not today

Today: the play record (`PlayLog`) and F11 notes, the designer only. **The mask climb writes no play record** (no `PlayLog` call in its files on `codex/mask-climb`). The review page holds only his reactions.

| Missing | Why | Days |
|---|---|---|
| Play record in each candidate core: start, quit minute, run start and end, floor reached, wins and losses, second run unasked | stage 2 numbers | 0.5 a core, 1 for two [history: the record's last extension, 12-04, one evening] |
| The one question at quit ("Would you play this again?"), saved with the record | stage 2 | 0.5 [judgment] |
| One script summing all players' records per core | same numbers for every core | 0.5 (extend `scripts/playlog.mjs`) |
| A build strangers can get, records sent back | stage 2 | 1 [judgment]; Steam Playtest needs a Steam app [mkt r2] |
| 8 strangers a round (12 better) who play the shelf | no input without them | no history [mkt r2: where to find them] |
| Steam page, 5 s clip | stage 3 | clip: same day [history]; page review: calendar [mkt r2] |

**Total before stage 2 can run: about 3 days of building, plus finding players.**

---

## 6. Waiting for a market figure (round 2)

- Wishlists a day after the page goes up. The DB has none usable: `followers_at_launch` is "Not found" for all 243 rows; launch wishlists per day-30 review in job 6 run 0.6 to 293 (median 49 of 15 rows; only 5 of 15 held when checked).
- Capsule click rate.
- Demo: median playtime; players to wishlists.
- Wishlists gained in a Next Fest; the next fest dates.
- Launch wishlists needed for 1,000 reviews in 30 days.
- Outside play floor from comparable demos, to replace my judgment marks in stage 2.
- Where to find 8 to 12 strangers a round.

**Numbers I counted (2026-12-19):** the all-games, 2D + action roguelike and 2D + souls-like rates (recounted from `small_hits_population`, my solo tag list: no Multiplayer, Co-op, Online Co-Op, Local Co-Op, Local Multiplayer, Massively Multiplayer, PvP, Online PvP, Co-op Campaign, Split Screen, 4 Player Local; no pre-2025 Early Access); the demo, Next Fest and self-published splits (`small_hits_job3_games`); day 7 against day 30 (`small_hits_job4_daily_reviews`); the wishlist spread (`small_hits_job6_copies_wishlists`; its Slotbound row still says 152 copies a review, PLANS corrected it to about 94). Other shelf counts are PLANS', with my ranges.

---

## Round 2: the rule applied

Inputs: `CANDIDATES.md`, `RESULT.md` (short answer, sections 4-6, 8), `MARKETING.md`. All rates below are **self-published** (we have no publisher today), hit = 1,000+ reviews in 30 days, range = 95%. Counts mine with `scripts/market/common.py` unless marked.

### R2.1 Step 1: today's shelf, by my rule

My 5 nearest released games (same core verb: match or link pieces to attack, run after run): Match Shot Chimera, Slime Soup, Tetrabeasts, Ruina, Puzzle Quest: Immortal Edition.
- Tags 4 of 5 share (genre or mechanic): Puzzle, Roguelite, Roguelike, Match 3, plus 2D.
- That shelf: **9 games, 0 hits** (all games). Fails my own minimum (150 games, 5 hits).
- Widened by dropping the rarest tag until 150 games: 2D + Puzzle + Roguelite = 2/154 all games; **self-published 1/124 = 0.8% (0.1-4.4)**; in 2026: 0/94.
- Analyst's 400 nearest: 5/400 = 1.2% (0.5-2.9). The rule takes the lower rate: **0.8% (0.1-4.4)**.

### R2.2 The rule as written (all dates, self-published)

Today: 0.8% (0.1-4.4). "Above" = low end over 4.4.

| # | Candidate | Rate (range) | Against today |
|---|---|---|---|
| 2 | Brick breaker (400 nearest) | 1.0% (0.4-2.5) | overlap |
| 3 | Incremental, alone | 2.2% (1.6-3.1) | overlap |
| 3b | 3D incremental | 4.7% (2.9-7.4) | overlap |
| 4 | Action roguelike with others | 4.0% (2.5-6.5) | overlap |
| 4b | the same, online co-op tag | 5.5% (3.0-9.8) | overlap |
| 5 | First-person, friends online | 4.0% (2.8-5.8) | overlap |
| 5b | Co-op + first-person | 5.2% (3.7-7.2) | overlap |
| 6 | Cleaning and tidying sims | 7.0% (4.1-11.6) | overlap |
| 7 | Live-action film (FMV) | 10.0% (6.8-14.6) | **above, no overlap** |
| 7b | FMV without Simplified Chinese | 4.9% (1.7-13.5) | overlap (thin: 61 games, 3 hits) |

None is below. Today's game misses stage 0: its rate, 0.8%, is under the base of 1.2%.

**What the rule as written gives:** the FMV film is the main candidate, the mask climb leaves the comparison, and 2-6 go head to head.

### R2.3 What in the rule is wrong, with the number

1. **A thin shelf protects the incumbent.** Today's shelf has 124 games and 1 hit, so its range runs to 4.4%. Only 1 candidate clears it, although 8 have a point rate 5 to 12 times higher. Fix: under 150 games or 5 hits, use the analyst's 400 nearest, the same N for every candidate.
2. **Old years hide fading shelves.** Kinds E, F, H and I lost 42-65% of their rate in 2026 (RESULT section 4). Cleaning went from 3 to 116 releases a quarter, and its lift fell from 13.9 to 4.2. Fix: rank on 2026 releases only.
3. **One player pool does not fit every candidate.** 69-97% of the 4 biggest FMV hits' reviews are in Simplified Chinese. The same English-speaking strangers cannot judge it. Fix: run head to head only inside one buyer pool. Across pools, measure each core against the stage 2 floor and let the market rate decide.

**The fixed rule's answer (2026 releases, self-published):** today = 400 nearest 3/400 = **0.8% (0.3-2.2)**; base 146/13,399 = 1.1% (0.9-1.3).

| # | Candidate, 2026 only | Rate (range) | Against today |
|---|---|---|---|
| 2 | Brick breaker | 3/400 = 0.8% (0.3-2.2) | overlap; misses stage 0 |
| 3 | Incremental, alone | 24/1,070 = 2.2% (1.5-3.3) | overlap; passes stage 0 |
| 3b | 3D incremental | 14/281 = 5.0% (3.0-8.2) | **above** |
| 4 | Action roguelike with others | 10/256 = 3.9% (2.1-7.0) | overlap (by 0.1) |
| 4b | Action roguelike, online co-op | 7/126 = 5.6% (2.7-11.0) | **above** |
| 5 | First-person, friends online | 17/464 = 3.7% (2.3-5.8) | **above** |
| 5b | Co-op + first-person | 20/439 = 4.6% (3.0-6.9) | **above** |
| 6 | Cleaning and tidying | 10/174 = 5.7% (3.2-10.3) | **above** |
| 7 | FMV film | 13/127 = 10.2% (6.1-16.7) | **above** |

**Outcome of the fixed rule, one line:** the mask climb and the brick breaker are out. The main candidates are the 3D first-person co-op sim family (3b, 5, 5b, 6), the online co-op action roguelike (4b) and the FMV film (7). These overlap each other, so the test decides between them.

**2D or 3D for the co-op cores: the rule does not separate them** (2D with others 1.1% (0.7-1.9) against 3D 2.5% (1.9-3.3): they touch at 1.9; online co-op 2D 1.2% (0.4-3.5) against 3D 3.3% (2.3-4.7): overlap). Pick by time to the next result.

### R2.4 The gates, fixed with marketing's numbers

Marketing found that nothing measured before launch separates hits cleanly; wishlists overlap both ways (42k and 105k missed, 100-140k hit). A gate stays only if its result changes a decision.

| Gate | Stays? | Measures | Pass | What it changes |
|---|---|---|---|---|
| 0 Market score | yes, fixed as R2.3 | 2026 self-published rate, 400 nearest or a shelf of 150+ games and 5+ hits | low end above the 2026 base (1.1%) | which cores get built |
| 1 Bots | yes | as section 2 | as section 2 | tune or drop |
| 2 Outside head to head | yes, the only pre-launch check that can overrule the market | minutes, second run unasked, play again | 7 of 8 (pairs for co-op); median 20 min; 5 of 8 second run [judgment] | the main candidate |
| 2b Publisher pitch | **new** (R2.6) | replies and offers | one offer | self-publish or not |
| 3 Store page wishlists | **dropped as a gate**; the page stays (fest, publishers) | weekly wishlists, recorded | none: overlaps both ways | nothing |
| 3 Capsule click rate | **dropped** | - | no data | nothing |
| 4 Demo playtime | yes, as a fix gate (low confidence) | median demo minutes | 38+ (median of $250k-1M games); under 14 (all-demo median) = fix first | fix or go to the fest |
| 5 Next Fest | **not a gate**; it is an event and its result feeds 2b | wishlists gained (median 806, top 5% 13.5k+) | - | second publisher pitch |
| 6 Launch week | yes, after launch | reviews in 7 days | 600-799 = 80% reach 1,000 (86/107); 800+ = 97%; under 300 = 2 of about 25,200 [MARKETING] | 600+: keep building this game. 300-599: one creator push, then a check at 14 days (under 500 at 14 days: 0 of 3,055). Under 300: stop new content, start the next game. |

### R2.5 The test plan

Speed from history: 2.5 h to 2 days per new 2D core [git]. No history for 3D, online co-op or filmed scenes: each starts with a **timed spike** whose clock is the missing figure.

| Step | What | Candidates | Time box | Output |
|---|---|---|---|---|
| A, 12-20 to 12-22 (parallel, 3 workers) | **S1:** 2 players online in one 3D first-person room, one job and one upgrade loop | 3b, 5, 5b, 6 | 2 days | hours to online play: the figure for 3D and co-op |
| | **S2:** the online co-op action roguelike, 2D on the climb's C# rules (the fastest route, since the rule does not separate 2D and 3D) | 4b | 2 days | hours to online play |
| | **S3:** 3 min of FMV with AI video, 2 choices, Chinese text; plus copies per review for 3 FMV hits (RESULT trap: 75 is unchecked for FMV) | 7 | 2 days + 0.5 | hours a minute of film; copies per review. Under 40 copies a review halves FMV's sales and puts it back in overlap [judgment] |
| | Measurement kit (section 5) + recruiting test (post on 2 channels, count sign-ups in 48 h) | all | 3 days | records; first recruiting figure |
| B, 12-23 to 12-24 | Cores of 15-20 min from the spikes that passed (2 days each = the history figure) | max 3 | 2 days | 3 cores, stage 1 bots |
| C, 12-25 to 12-31 | Outside play | S1 against S2, 8 pairs of co-op players, swapped order; S3 alone, 8 Chinese-speaking players, against the floor | 7 days (no history) | stage 2 numbers |
| **Main candidate named: 2027-01-01.** No 7 of 8 winner: one more round with new players, 2027-01-08. | | | | |

- **Recorded for every core:** minute quit, runs or shifts started, second run unasked, the one question, per player or per pair.
- **A spike that misses its 2 days** has given its figure: the core is rebuilt in step B or C with that measured time, not dropped for being slow.
- **Incremental (3)** passes stage 0 but has the lowest low end (1.5). It takes the first free slot if a spike fails.

### R2.6 Work in hand

- **Mask climb** (`codex/mask-climb`): it misses stage 0 under both rules (0.8%, under the base). Building on it stops, and the branch stays as it is (no cost to keep).
- **Mask leveling job (on hold): closed**, since it builds on a core that missed stage 0.
- **What carries over, and why:** S2 uses the climb's C# rules for its fight, because that is the fastest route to the next result. Shelf 4b is scored on its own, not as the climb.

### R2.7 The publisher gate

- **The number:** 3.80% with a publisher against 1.13% self-published [MARKETING]. That is the upper limit of what a publisher adds, because publishers pick their games.
- **How much a publisher adds per kind, from the 400 nearest** [RESULT]:
  - 3D co-op job sim (H): 5.5% self-published, 10.0% with a publisher.
  - First-person crafting sim (I): 5.0% and 9.5%.
  - Cleaning sim (K): 4.8% and 6.0%.
  - FMV film (D): 5.5% self-published and 2.8% with one. A publisher buys nothing for the film.
- **When:** right after stage 2 has a winner, about 2027-01-02. Again after Next Fest, with the fest numbers.
- **What is in hand for the first pitch:**
  - the 15-20 min core build;
  - the outside-play table (7 of 8, minutes, second runs);
  - a 5 s clip;
  - the kind's 2026 rate.
- **To whom:** 10 publishers of hits on that shelf, named from the database (0.5 day).
- **What answer changes the plan:**
  - **An offer:** go with it. The rate used becomes the publisher column, and they run the page, the fest and creators.
  - **0 of 10 interested after 14 days:** the game goes on self-published, at the self-published rate.
  - Their interest rate has no history: this round gives the first figure. A "no" does not stop a game the rule picked.

### R2.8 Still missing, with days

| Missing | Days |
|---|---|
| Measurement kit (record, one question, summary script, build with records sent back) | 3 (section 5) |
| Pair records for co-op (both players' logs joined) | 0.5 [judgment] |
| Recruiting: 8 co-op pairs, 8 Chinese-speaking players | no history; a first figure from a 48 h sign-up test, 0.5 day of work |
| Time for 3D / online co-op / filmed scenes | no history; spikes S1-S3, 2 days each, in parallel |
| FMV copies per review (3 hits) | 0.5 |
| Publisher list per shelf from the DB | 0.5 |
