# The sceptic: trying to break "the kind should change" with counts (2026-12-19)

The conclusion under test: *today's game (2D action roguelite, played alone) sits at the base rate, about 1 in 100 self-published games reaching 1,000 reviews in the first month; first-person games with friends online, incremental games, cleaning sims and Chinese live-action films sit at 2 to 10 times that; so the kind should change.*

Every number below is my own count on `game_intel.db` (read only), using the study's loader `scripts/market/common.py`, unless it says otherwise. "Hit" = 1,000+ reviews in the first 30 days. "x" = the rate divided by the base rate of the same group of games (so a filter applied to a kind is also applied to the base). Ranges are 95% intervals. My scripts are in my temp folder, not the repo.

Candidate definitions, recounted and matching `CANDIDATES.md` exactly on every row: 1 = tags Action Roguelike + 2D, played alone; 3 = Incremental, alone; 3b = Incremental + 3D; 4 = Action Roguelike, with others; 4b = Action Roguelike + Online Co-Op tag; 5 = First-Person + Online Co-Op tag; 5b = First-Person + Co-op tag; 5c = Online Co-Op tag; 6 = Cleaning; 7 = FMV.

---

## Verdict in one table

Each cell: rate, then multiple of the base under the same filter. The sections below give k of n and ranges.

| candidate | study | strict self-published, top 3 out | first-release teams only (sec. 1) | among liked games, 100+ reviews (sec. 3) | latest half, 2026H2 (sec. 5) | picked on 2025 data? (sec. 6) | **most cautious honest multiple** |
|---|---|---|---|---|---|---|---|
| 1 today: 2D action roguelike, alone | 0.8%, 0.7x | 0.2%, 0.2x | 0.9%, 1.0x | 8.3%, 0.7x | 0.7%, 0.7x | - | **1 / 634 = 0.2%, 0.2x (strict, top 3 out); 0.5-1.2x elsewhere: at the base** |
| 3 incremental, alone | 2.2%, 1.9x | 1.7%, 1.7x | 1.4%, 1.6x | 18.4%, 1.6x | 2.4%, 2.4x | no (rank 858 of 1,366), but it held | **1.4% (first-release), 1.6x; 1.5x in money with the top 1% out** |
| 3b 3D + incremental | 4.7%, 4.0x | 3.0%, 3.1x | 4.2%, 4.8x | 38.9%, 3.3x | 5.3%, 5.4x | no test (2 hits in 2025) | **9 / 289 = 3.1%, 2.7x without games shared with other kinds; untested** |
| 4 action roguelike, with others | 4.0%, 3.5x | 3.0%, 3.1x | 2.2%, 2.5x | 25.0%, 2.1x | 1.8%, 1.8x (range reaches below market) | no (rank 489) | **3 / 168 = 1.8% (0.6-5.1), 1.8x in 2026H2: inside the market's range** |
| 4b action roguelike + online co-op | 5.5%, 4.7x | 3.5%, 3.6x | 3.3%, 3.7x | 23.8%, 2.0x | 2.5% (0.7-8.8) | no test (3 hits in 2025) | **2 / 79 = 2.5% (0.7-8.8) in 2026H2: inside the market's range; untested** |
| 5 first-person + online co-op | 4.0%, 3.5x | 2.8%, 2.9x | 3.0%, 3.4x | 22.2%, 1.9x | 3.3%, 3.3x | rank 357 of 1,366 in 2025, held | **18 / 638 = 2.8%, 2.9x (strict, top 3 out)** |
| 5b co-op + first-person | 5.2%, 4.5x | 4.1%, 4.2x | 4.5%, 5.1x | 29.9%, 2.6x | 4.3%, 4.4x | rank 246 of 1,366 in 2025, held | **18 / 547 = 3.3%, 2.8x (launch-set tags and categories)** |
| 6 cleaning | 7.0%, 6.0x | 4.7%, 4.8x | 7.5%, 8.5x | 29.5%, 2.5x | 5.8%, 5.9x | no test (3 of 12 in 2025) | **5 / 106 = 4.7%, 4.1x on its own games; untested** |
| 7 FMV films | 10.0%, 8.6x | 7.0%, 7.2x | not checked | 30.3%, 2.6x | 10.7%, 10.9x | yes (rank 128) | **19 / 162 = 11.7%, 4.5x by reviews today** |

**What survives:** today's kind is at the base rate or below under every filter (0.2x-1.2x; no interval clears the base). The first-person-with-friends kinds (5, 5b, 5c) beat the base under every filter, held out of sample, and keep selling after month one: about 3x, not 3.5-4.5x. FMV films beat the base under every filter, but by reviews today the lead is 4.5x, not 8.6-10x. Kind against quality (section 3): among liked games the multiples shrink further, to 1.6x (incremental), 1.9-2.6x (5, 5b), 2.5x (cleaning) and 2.6x (FMV) on games with 100+ reviews, which is partly the outcome itself, and to 1.7-4.8x on games with 20+ reviews.

**What does not survive:** "2 to 10 times" as stated. Action roguelike with others (4, 4b) is back inside the market's range in the latest half. Incremental is 1.6-1.9x in reviews and 1.5x in money (its hits are cheap; with only its top three out it earns less per game than the base). Cleaning and 3b have no out-of-sample test and are largely the same hits as each other and as incremental (8 of cleaning's 13 hits are also in 3 or 3b). The honest out-of-sample figure for "pick a top kind on last year's data" is 3.2x (2.5x against all 2026 self-published games).

**The strongest objection with a number:** the study's own hold-out. Picking kinds on 2025 data gave 48 / 1,798 = 2.7% in 2026 against 98 / 11,601 = 0.84%; of the seven candidates only FMV would have been picked, and three (3b, 4b, cleaning) had 2-3 hits in 2025, too few to be ranked at all. The 4-10x figures are the top of thousands of segments read after the fact; the 3x is what picking did when it was tested.

---

## 1. Who makes them

"Another game in the population" is useless alone: semiwork (R.E.P.O.), Creepy Jar (StarRupture), Remedy (FBC: Firebreak) and Thunder Lotus (33 Immortals) each have only one game in it. So I used one rule for hits and non-hits alike.

**The uniform rule.** For every developer name of a game I read its SteamSpy developer page (`https://steamspy.com/dev/<name>`, e.g. [semiwork](https://steamspy.com/dev/semiwork), [Creepy Jar](https://steamspy.com/dev/Creepy+Jar)), which lists the developer's Steam games with release dates. A game counts as "not a first release" when any listed game came out before it, or when the developer has an earlier game in the population. Checked: all 248 self-published hits, all 93 hits of the kinds, a random 120 non-hits of each kind, and a random 700 self-published non-hits for the base (1,787 of 1,791 games read; throttled to about one page a second). The first-release rate is then: first-release hits / (first-release hits + the kind's non-hits x the sampled share of non-hits with no earlier release); the range is a bootstrap over both.

Check of the rule against the study's hand labels (Club A, the 123 games with 3,000+ first-month reviews; 68 of them in my sample): agrees on 62, misses 5 earlier releases (Megabonk, YAPYAP's BAPBAP, Bills Must Be Paid, Picayune Dreams' developer, an Invisible Guardian team), and one false "earlier" (MIMESIS). SteamSpy lists few 2025-2026 games (410 of 1,787 games are on their developer's page; 950 developers have an empty page), so an empty page is read as "no earlier Steam game". The misses run toward "first release"; coverage is better for hits than for non-hits (see below), so the rule finds earlier releases more easily for hits.

| kind | hits | hits with an earlier release | first-release hits | non-hits with no earlier release (sample) | first-release rate (range) | x first-release base | study rate, x |
|---|---|---|---|---|---|---|---|
| all self-published | 248 | 126 (51%) | 122 | 450 / 697 = 65% | 0.89% (0.77-1.01) | 1.0x | 1.2%, 1.0x |
| 1 today | 5 | 1 | 4 | 81 / 120 = 68% | 0.90% (0.47-1.25) | 1.0x | 0.8%, 0.7x |
| 3 incremental, alone | 31 | 18 | 13 | 79 / 120 = 66% | 1.43% (0.85-2.00) | 1.6x | 2.2%, 1.9x |
| 3b 3D + incremental | 16 | 8 | 8 | 66 / 119 = 55% | 4.21% (2.15-6.37) | 4.8x | 4.7%, 4.0x |
| 4 action roguelike, with others | 16 | 9 | 7 | 97 / 120 = 81% | 2.23% (0.98-3.35) | 2.5x | 4.0%, 3.5x |
| 4b + online co-op | 10 | 6 | 4 | 81 / 120 = 68% | 3.31% (0.83-5.59) | 3.7x | 5.5%, 4.7x |
| 5 first-person + online co-op | 27 | 14 | 13 | 79 / 120 = 66% | 2.97% (1.78-4.19) | 3.4x | 4.0%, 3.5x |
| 5b co-op + first-person | 33 | 14 | 19 | 80 / 120 = 67% | 4.50% (3.24-5.92) | 5.1x | 5.2%, 4.5x |
| 6 cleaning | 13 | 5 | 8 | 68 / 120 = 57% | 7.54% (4.66-10.65) | 8.5x | 7.0%, 6.0x |

What it shows: by this rule half of all self-published hits (126 of 248) come from a developer with an earlier Steam game, against a third of non-hits (247 of 697 = 35%). Part of that gap is SteamSpy's coverage, not experience: hits' developers have a non-empty SteamSpy page more often (157 of 248 = 63%) than non-hits' (292 of 697 = 42%), and on non-empty pages only the gap nearly closes (119 of 157 = 76% against 199 of 292 = 68%). Either way the restriction moves the kinds about as much as the base: restricted to first releases, the multiples barely move (5b 5.1x, 5 3.4x, cleaning 8.5x), except **kind 4, which falls from 3.5x to 2.5x** (9 of its 16 hits are from experienced teams, against 19% of its non-hits), and incremental (1.9x to 1.6x). Today's kind moves up to the base (1.0x).

Sensitivity, counting only games whose developer page is not empty (base 38 first-release hits of 157 checked; 1.34%): today 1.2x (1 hit), incremental 1.5x (5), 3b 5.6x (4), **4 and 4b 0x (0 of 8 and 0 of 5 hits)**, 5 2.6x (4), 5b 3.8x (6), cleaning 9.5x (5). Few hits per row, so this only confirms the direction: kind 4's lead is the one that does not survive the question "who made it".

**The widest possible shrink (hits only, by hand).** Beyond earlier releases I removed hits with a known team, a sequel, a licence or a big backer, using the study's Club A labels and the web: Escape from Playtime (Poppy Playtime spin-off, [mobentertainment.com](https://mobentertainment.com/news/mob-entertainment-announces-escape-from-playtime-a-new-co-op-game-set-in-the-poppy-playtime-universe)), Killer Bean (film franchise, [Wikipedia](https://en.wikipedia.org/wiki/Killer_Bean_Forever)), Crimson Moon (ProbablyMonsters, founded by Bungie's former CEO, [about](https://www.probablymonsters.com/about)), Sephiria (Team Horay, Dungreed 2018, [gamesmarket.global](https://www.gamesmarket.global/sephiria)), Pratfall (founders of Massive Miniteam, [GamesWirtschaft](https://www.gameswirtschaft.de/wirtschaft/indie-startup-quad-head-koeln-pratfall-270126)), 33 Immortals (Thunder Lotus, [SteamSpy](https://steamspy.com/dev/Thunder+Lotus)), FBC: Firebreak (Remedy, [SteamSpy](https://steamspy.com/dev/Remedy+Entertainment)), MIMESIS (Krafton studio), How to Fish (Landfall backing), RV There Yet? and Jump Space (ex-Coffee Stain / Mojang / Hazelight founders), Can 'Em All (YouTuber, ~641k subscribers), Megabonk, Species: Unknown (Wanadev), How Many Dudes? (Butterscotch Shenanigans), Whisper Mountain Outbreak (Toge Productions), Wielders of the Essence (Lavapotion), Fell & Sell (PlayWay group), Zombieville USA 3D (Mika Mobile series), and the sequels Escape Simulator 2, We Were Here Tomorrow, Neon Abyss 2, DON'T SCREAM TOGETHER and Keep on Mining! - Worlds. Of these, the uniform rule had already caught all but four (RV There Yet? and Jump Space by the study's labels; Killer Bean and Pratfall by the links above). The non-hits cannot be stripped the same way, so these rates are biased low; the base's hits outside the kinds were not hand-checked (the uniform rule leaves 122 of 248, with the labels 113 = 0.53%), so the kinds are shrunk harder than the base here.

| kind | hits | first-game hits from an unknown team | rate, same denominator | x 0.53% |
|---|---|---|---|---|
| 1 today | 5 | 4 | 4 / 655 = 0.6% (0.2-1.6) | 1.2x |
| 3 incremental, alone | 31 | 12 | 12 / 1,391 = 0.9% (0.5-1.5) | 1.6x |
| 3b 3D + incremental | 16 | 7 (BitCraft Online, CRACK, Scarlet Skips, Supermarket Chaos, Find The Needle, Potato Please, Moon Sweepers) | 7 / 344 = 2.0% (1.0-4.1) | 3.8x |
| 4 action roguelike, with others | 16 | 3 (LORT, Vital Shell, Sineus Arena Survivors) | 3 / 396 = 0.8% (0.3-2.2) | 1.4x |
| 4b + online co-op | 10 | 2 (LORT, Sineus Arena Survivors) | 2 / 183 = 1.1% (0.3-3.9) | 2.1x |
| 5 first-person + online co-op | 27 | 10 | 10 / 672 = 1.5% (0.8-2.7) | 2.8x |
| 5b co-op + first-person | 33 | 15 (incl. Schedule I, VEIN, The Headliners, FlyKnight, Burglin' Gnomes, CRACK, Moon Sweepers) | 15 / 638 = 2.4% (1.4-3.8) | 4.4x |
| 6 cleaning | 13 | 8 (Spilled!, Dice Hoarder, CRACK, Drag'n Wash, Supermarket Chaos, DinoBones, Potato Please, Moon Sweepers) | 8 / 186 = 4.3% (2.2-8.3) | 8.1x |

What it shows: **action roguelike with others is mostly a known-teams effect**: 13 of its 16 hits come from an experienced or known team (R.E.P.O., Megabonk, YAPYAP, Crimson Moon, Killer Bean, 33 Immortals, Sephiria, Neon Abyss 2, Fell & Sell, Zombieville USA 3D, Whisper Mountain Outbreak, Pratfall, Chained Beasts); what is left is 3 of 396. Incremental keeps 12 of 31 first-game hits (1.6x). The first-person co-op kinds keep 10 of 27 and 15 of 33, cleaning 8 of 13, and still stand at 2.8-8.1x, so their lead is not a known-studio effect. Today's kind keeps 4 of its 5 hits (only Warhammer Survivors drops) and stays at about the base.

---

## 2. Tags that arrive after success: only what the developer sets at launch

Play mode from Steam's own player categories (set by the developer: online co-op = category 38; checked on R.E.P.O., which lists 1, 2, 9, 38, and Megabonk, which lists only single-player 2 although players tag it Multiplayer), and kind tags only when they are in the game's first 5 (or first 10) tags. Self-published games.

| kind | study (all tags) | first 5 tags + categories | first 10 tags + categories |
|---|---|---|---|
| played alone / with others | 0.9% / 2.1% | 162 / 17,287 = 0.9% / 86 / 4,098 = 2.1% | same |
| 1 today | 5 / 655 = 0.8% (0.7x) | 0 / 62 = 0% (0-5.8) | 2 / 378 = 0.5% (0.5x) |
| 3 incremental, alone | 31 / 1,391 = 2.2% (1.9x) | 25 / 890 = 2.8% (1.9-4.1), 2.4x | 27 / 1,180 = 2.3% (1.6-3.3), 2.0x |
| 3b 3D + incremental | 16 / 344 = 4.7% (4.0x) | 2 / 30 = 6.7% (1.8-21.3) | 9 / 148 = 6.1% (3.2-11.2), 5.2x |
| 4 action roguelike, with others | 16 / 396 = 4.0% (3.5x) | 8 / 254 = 3.1% (1.6-6.1), 2.7x | 10 / 315 = 3.2% (1.7-5.7), 2.7x |
| 4b action roguelike + online co-op | 10 / 183 = 5.5% (4.7x) | 7 / 167 = 4.2% (2.0-8.4), 3.6x | 8 / 213 = 3.8% (1.9-7.2), 3.2x |
| 5 first-person + online co-op | 27 / 672 = 4.0% (3.5x) | 7 / 158 = 4.4% (2.2-8.9), 3.8x | 18 / 528 = 3.4% (2.2-5.3), 2.9x |
| 5b co-op + first-person | 33 / 638 = 5.2% (4.5x) | 7 / 164 = 4.3% (2.1-8.5), 3.7x | 18 / 547 = 3.3% (2.1-5.1), 2.8x |
| 5c online co-op (category 38) | 52 / 1,584 = 3.3% (2.8x) | 67 / 2,158 = 3.1% (2.5-3.9), 2.7x | same |
| 6 cleaning | 13 / 186 = 7.0% (6.0x) | 4 / 60 = 6.7% (2.6-15.9), 5.7x | 9 / 107 = 8.4% (4.5-15.2), 7.3x |
| 7 FMV | 23 / 230 = 10.0% (8.6x) | 16 / 108 = 14.8% (9.3-22.7) | 22 / 174 = 12.6% (8.5-18.4) |

What it shows: the rates hold when only launch-set information is used. The first-person co-op kinds lose about a sixth to two fifths of their multiple (5 3.5x to 2.9x, 5b 4.5x to 2.8x on 10 tags), but online co-op by Steam's own category (67 of 2,158) holds at 2.7x. Incremental and cleaning hold. Limit: tag order is today's order (players' votes), not launch order, so "first 5 tags" is still not launch state. Hits carry more tags (19.6 on average against 17.4), which the study already named.

---

## 3. Kind or quality?

"Liked" = 80%+ positive with 20+ reviews today. Second rule: 80%+ positive with 100+ reviews today. Self-published games.

| kind | liked share of all its games | 1,000+ among liked (x liked base) | 1,000+ among 100+ reviews and liked (x) |
|---|---|---|---|
| all self-published | 4,021 / 21,385 = 18.8% | 203 / 4,021 = 5.0% (4.4-5.8) | 203 / 1,744 = 11.6% |
| 1 today | 100 / 655 = 15.3% | 3 / 100 = 3.0% (1.0-8.5), 0.6x | 3 / 36 = 8.3%, 0.7x |
| 3 incremental, alone | 308 / 1,391 = 22.1% | 27 / 308 = 8.8% (6.1-12.5), 1.7x | 27 / 147 = 18.4%, 1.6x |
| 3b 3D + incremental | 77 / 344 = 22.4% | 14 / 77 = 18.2% (11.2-28.2), 3.6x | 14 / 36 = 38.9%, 3.3x |
| 4 action roguelike, with others | 82 / 396 = 20.7% | 10 / 82 = 12.2% (6.8-21.0), 2.4x | 10 / 40 = 25.0%, 2.1x |
| 4b + online co-op | 36 / 183 = 19.7% | 5 / 36 = 13.9% (6.1-28.7), 2.8x | 5 / 21 = 23.8%, 2.0x |
| 5 first-person + online co-op | 152 / 672 = 22.6% | 20 / 152 = 13.2% (8.7-19.5), 2.6x | 20 / 90 = 22.2%, 1.9x |
| 5b co-op + first-person | 140 / 638 = 21.9% | 26 / 140 = 18.6% (13.0-25.8), 3.7x | 26 / 87 = 29.9%, 2.6x |
| 5c online co-op | 348 / 1,584 = 22.0% | 35 / 348 = 10.1% (7.3-13.7), 2.0x | 35 / 190 = 18.4%, 1.6x |
| 6 cleaning | 73 / 186 = 39.2% | 13 / 73 = 17.8% (10.7-28.1), 3.5x | 13 / 44 = 29.5%, 2.5x |
| 7 FMV | 94 / 230 = 40.9% | 23 / 94 = 24.5% (16.9-34.0), 4.8x | 23 / 76 = 30.3%, 2.6x |

What it shows: most of the gap is not "good teams are there". Among liked games only, the kinds still reach 1,000 two to four times as often as liked games in general, and a liked game of today's kind does worse than a liked game in general (3 of 100 against 203 of 4,021). The share of games that get liked at all is about the same (19-23%) for today's kind and the with-friends and incremental kinds; only cleaning and FMV games are liked twice as often (39-41%), so part of their lead is quality or audience, not the shelf. The multiple shrinks by about a third to a half once you condition on being liked (5b 4.5x to 2.6-3.7x; cleaning 6.0x to 2.5-3.5x; FMV 8.6x to 2.6-4.8x). Caution: 100+ reviews is partly the outcome itself, so the second column is a floor, not a fair test.

---

## 4. Outliers and money

### Rates with each kind's three biggest games removed (self-published; x against the base also without its top 3)

| kind | 300+ | 1,000+ | 1,000+ without top 3 | 3,000+ | 3,000+ without top 3 |
|---|---|---|---|---|---|
| base | 761 / 21,385 = 3.6% | 248 = 1.2% | 245 / 21,382 = 1.1% | 68 = 0.32% | 65 = 0.30% |
| 1 today | 17 / 655, 0.7x | 5 / 655, 0.7x | 2 / 652 = 0.3%, 0.3x | 2, 1.0x | 0 / 652 |
| 3 incremental, alone | 93 / 1,391, 1.9x | 31, 1.9x | 28 / 1,388 = 2.0%, 1.7x | 7, 1.6x | 4 / 1,388, 0.9x |
| 3b 3D + incremental | 26 / 344, 2.1x | 16, 4.0x | 13 / 341 = 3.8%, 3.3x | 7, 6.4x | 4 / 341, 3.7x |
| 4 action roguelike, with others | 29 / 396, 2.1x | 16, 3.5x | 13 / 393 = 3.3%, 2.9x | 3, 2.4x | 0 / 393 |
| 4b + online co-op | 19 / 183, 2.9x | 10, 4.7x | 7 / 180 = 3.9%, 3.4x | 2 | 0 / 180 |
| 5 first-person + online co-op | 61 / 672, 2.6x | 27, 3.5x | 24 / 669 = 3.6%, 3.1x | 10, 4.7x | 7 / 669, 3.3x |
| 5b co-op + first-person | 65 / 638, 2.9x | 33, 4.5x | 30 / 635 = 4.7%, 4.1x | 15, 7.4x | 12 / 635, 5.9x |
| 5c online co-op | 131 / 1,584, 2.3x | 52, 2.8x | 49 / 1,581 = 3.1%, 2.7x | 15, 3.0x | 12 / 1,581, 2.4x |
| 6 cleaning | 30 / 186, 4.5x | 13, 6.0x | 10 / 183 = 5.5%, 4.7x | 5, 8.5x | 2 / 183, 3.4x |
| 7 FMV | 54 / 230, 6.6x | 23, 8.6x | 20 / 227 = 8.8%, 7.6x | 4, 5.5x | 1 / 227, 1.4x |

What it shows: at 1,000 the rates are not carried by three games; every candidate keeps 2.7x-7.6x. At 3,000 three kinds have nothing left without their top three (4, 4b, and incremental falls to the base), and FMV drops to 1.4x. Big hits exist only in 5/5b/5c and 3b.

### Money: first-month reviews x 75 copies x price, per game, counting every game of the kind (gross, before Steam's cut and tax)

| kind | games | mean | mean without top 3 | median | 90th percentile | games at $75k+ | top 3's share of the kind's money |
|---|---|---|---|---|---|---|---|
| all self-published | 21,385 | $82,249 | $53,046 | $0 | $44,068 | 1,779 = 8.3% | 36% |
| 1 today | 655 | $28,791 | $14,811 | $0 | $0 | 38 = 5.8% | 49% |
| 3 incremental, alone | 1,391 | $51,407 | $44,240 | $0 | $85,453 | 148 = 10.6% | 14% |
| 3b 3D + incremental | 344 | $104,134 | $61,322 | $0 | $82,693 | 37 = 10.8% | 42% |
| 4 action roguelike, with others | 396 | $268,297 | $85,833 | $0 | $128,502 | 59 = 14.9% | 68% |
| 4b + online co-op | 183 | $387,619 | $106,632 | $0 | $233,380 | 38 = 20.8% | 73% |
| 5 first-person + online co-op | 672 | $261,338 | $120,167 | $0 | $181,150 | 116 = 17.3% | 54% |
| 5b co-op + first-person | 638 | $656,127 | $196,044 | $0 | $224,350 | 121 = 19.0% | 70% |
| 5c online co-op | 1,584 | $187,179 | $122,864 | $0 | $170,856 | 250 = 15.8% | 34% |
| 6 cleaning | 186 | $175,066 | $96,502 | $0 | $242,449 | 40 = 21.5% | 46% |
| 7 FMV | 230 | $404,138 | $241,225 | $41,958 | $703,882 | 105 = 45.7% | 41% |

The median is $0 for every kind except FMV, because 88% of self-published games have under 100 reviews today, where the first-month count is not recorded (counted as 0). $75k is about 100 first-month reviews at $10.

Removing three games from 21,385 and from 1,391 is not the same trim, so the same with each group's top 1% removed (214 games from the base, 14 from incremental, 2-16 from the others): base $20,546; today $10,450 (0.5x); incremental $30,590 (1.5x); 3b $61,322 (3.0x); 4 $76,319 (3.7x); 4b $127,123 (6.2x); 5 $84,659 (4.1x); 5b $139,003 (6.8x); 5c $70,488 (3.4x); cleaning $115,507 (5.6x); FMV $259,691 (12.6x).

What it shows: in money **incremental is the weakest candidate**: with the top 1% out it earns 1.5x the base per game, at a median hit price of $6.99, and with only its top three out its mean ($44k) falls below the base's ($53k, which still holds its giants). It is above the base on the 90th percentile ($85k against $44k) and the share at $75k+ (10.6% against 8.3%). The with-friends kinds and FMV keep a 3-13x money lead with the top 1% out; today's kind earns half the base per game. Order with the top 1% out: FMV, 5b, 4b, cleaning, 5, 4, 5c, 3b, incremental, base, today's kind.

---

## 5. The shelf is filling: rate per half-year against the market in the same half

Self-published, 1,000+ in the first month. 2026H2 runs to Nov 17.

| kind | 2025H1 | 2025H2 | 2026H1 | 2026H2 |
|---|---|---|---|---|
| market | 50 / 3,590 = 1.39% | 52 / 4,396 = 1.18% | 64 / 5,080 = 1.26% | 82 / 8,319 = 0.99% |
| 1 today | 1 / 103, x0.7 | 1 / 125, x0.7 | 1 / 151, x0.5 | 2 / 276 = 0.7% (0.2-2.6), x0.7 |
| 3 incremental, alone | 2 / 131, x1.1 | 5 / 190, x2.2 | 6 / 309, x1.5 | 18 / 761 = 2.4% (1.5-3.7), x2.4 |
| 3b 3D + incremental | 1 / 26 | 1 / 37 | 2 / 56 | 12 / 225 = 5.3% (3.1-9.1), x5.4 |
| 4 action roguelike, with others | 3 / 54, x4.0 | 3 / 86, x2.9 | 7 / 88, x6.3 | **3 / 168 = 1.8% (0.6-5.1), x1.8** |
| 4b + online co-op | 1 / 20 | 2 / 37 | 5 / 47, x8.4 | **2 / 79 = 2.5% (0.7-8.8)** |
| 5 first-person + online co-op | 4 / 87, x3.3 | 6 / 121, x4.2 | 6 / 127, x3.8 | 11 / 337 = 3.3% (1.8-5.7), x3.3 |
| 5b co-op + first-person | 6 / 89, x4.8 | 7 / 110, x5.4 | 6 / 113, x4.2 | 14 / 326 = 4.3% (2.6-7.1), x4.4 |
| 5c online co-op | 8 / 197, x2.9 | 12 / 274, x3.7 | 14 / 344, x3.2 | 18 / 769 = 2.3% (1.5-3.7), x2.4 |
| 6 cleaning | 1 / 5 | 2 / 7 | 1 / 18, x4.4 | 9 / 156 = 5.8% (3.1-10.6), x5.9 |
| 7 FMV | 1 / 44, x1.6 | 9 / 59, x12.9 | 7 / 71, x7.8 | 6 / 56 = 10.7% (5.0-21.5), x10.9 |

Releases per half: market 3,590 / 4,396 / 5,080 / 8,319; incremental 131 / 190 / 309 / 761 (x5.8); 3b 26 / 37 / 56 / 225 (x8.7); cleaning 5 / 7 / 18 / 156 (x31); 5 87 / 121 / 127 / 337 (x3.9); 5c 197 / 274 / 344 / 769; FMV 44 / 59 / 71 / 56 (flat); market x2.3.

What it shows: in the latest half, **kind 4 and 4b fall inside the market's range** (their interval reaches below the market's 0.99%); with 3 hits in 168, kind 4's half cannot be told apart from either the market or its own earlier 4.0%. Every other candidate's lower end stays above the market. The with-friends kinds (5, 5b, 5c) and incremental kept their multiple while their shelf grew three to six times. Cleaning's multiple is real only from 2026 (its 2025 numbers are 3 hits in 12 games). 2026Q4 alone (Oct 1-Nov 17): market 35 / 4,242 = 0.83%; 3b 9 / 140, cleaning 6 / 102, 5b 8 / 202, incremental 9 / 407, kind 4 1 / 83.

---

## 6. Picked after looking: the honest out-of-sample figure

The study's own 2025-only ranking of self-published segments (`holdout_segments_selfpub_only.csv`, 1,366 segments; top tenth = rank 1-137, the rule that gave "2.7% in 2026"):

| kind (segment) | 2025: hits / games, developers | 2025 rank (cautious rate) | in the 2025 top tenth? | 2026 rate |
|---|---|---|---|---|
| 7 FMV | 10 / 103, 10 devs | 128 | **yes (barely)** | 13 / 127 = 10.2% |
| 5b Co-op + First-Person | 13 / 199, 13 | 246 | no (top fifth) | 20 / 439 = 4.6% |
| 5c Online Co-Op | 20 / 471, 20 | 337 | no (top quarter) | 32 / 1,113 = 2.9% |
| 5 First-Person + Online Co-Op | 10 / 208, 10 | 357 | no (just outside the top quarter) | 17 / 464 = 3.7% |
| 4 Action Roguelike + with others | 6 / 140, 6 | 489 | no | 10 / 256 = 3.9% |
| 3 Incremental + alone | 7 / 321, 7 | 858 | no (below middle) | 24 / 1,070 = 2.2% |
| 3b 3D + Incremental | 2 / 63 | not ranked: fails 5 hits by 5 developers | **no test** | 14 / 281 = 5.0% |
| 4b Action Roguelike + Online Co-Op | 3 / 57 | not ranked: fails the rule | **no test** | 7 / 126 = 5.6% |
| 6 Cleaning | 3 / 12 | not ranked: fails the rule | **no test** | 10 / 174 = 5.7% |
| for comparison: Action Roguelike | 11 / 615 | 890 | no | 19 / 1,065 = 1.8% |

What it shows: on 2025 data alone, only FMV would have been picked. The with-friends kinds (5, 5b, 5c) ranked 246-357 of 1,366 and then did hold in 2026 at 2.9-4.6%, which is an honest pass for them even though they would not have made the top tenth. Incremental was ranked below the middle in 2025 (2.2% rate, interval reaching 1.1%) and its 2026 rate is the same 2.2%: it held, but nobody looking at 2025 would have picked it. Cleaning, 3b and 4b only exist as a pattern in 2026: there is no out-of-sample test for them. The study's honest out-of-sample figure for "pick a top kind on last year's data" is 48 / 1,798 = 2.7% for self-published games in 2026 against 98 / 11,601 = 0.84% for the rest, **3.2x, not 4-10x** (I recount 146 / 13,399 = 1.09% for all self-published 2026 games, so 2.5x against that).

---

## 7. The reverse case: any honest slice where today's kind beats the base?

I tested every tag with 30+ games inside each pool and the three price bands, using only the first 10 tags and Steam's categories for "alone" (hits carry more tags), and split each winning slice by year. Simplified Chinese is left out (it is today's state and hits add it later).

| pool | games | slices tested | slices whose low end beats the base (1.16%) | what they are |
|---|---|---|---|---|
| kind 1: 2D action roguelike, alone | 2 / 378 = 0.5% | 30 | 0 | best: Bullet Heaven 2 / 68 (0.8-10.1); price $10-14.99 1 / 36 |
| action roguelike alone, any look | 14 / 1,168 = 1.2% | 71 | 9 (luck alone would give about 2) | see below |

The 9 in the wider pool: Incremental 3 / 31, Loot 3 / 50, Simulation 2 / 30, Female Protagonist 3 / 57, Anime 2 / 34, 2.5D 2 / 36, price $15-19.99 2 / 38, Singleplayer 6 / 209, and **Bullet Heaven 7 / 209 = 3.3% (1.6-6.8)**. Eight rest on 2-6 hits or are another kind wearing the tag (Incremental, Simulation) or a tag players add (Singleplayer). Bullet Heaven is the one with some weight: 3 of 41 in 2025 and 4 of 168 in 2026 (2.4%, about 2x the 2026 base), but 3 of its 7 hits are known names (Megabonk, Warhammer Survivors' licence, Wielders of the Essence by Lavapotion), leaving 4 / 209 = 1.9% (0.7-4.8), inside the base's range; its shelf grew from 41 to 168, and the study already flags Bullet Heaven as fading.

What it shows: **for today's kind as it is (2D, played alone), none**: 0 of 30 slices. Widened to action roguelikes of any look, one slice (Bullet Heaven, not 2D-specific) sits about 2x the base with known names inside it and a shelf that quadrupled.

---

## 8. The threshold: do kinds keep selling after month one?

Reviews today / first-month reviews, games with 100+ reviews today, by release half (median and middle half, [games]). Self-published, released before 2026-06-01.

| kind | 2025H1 | 2025H2 | 2026H1 | reached 1,000 in month 1 | reached 1,000 by today |
|---|---|---|---|---|---|
| all self-published | 2.44 (1.78-3.57) [560] | 2.10 [629] | 1.69 [554] | 152 / 12,171 = 1.2% | 319 / 12,171 = 2.6% |
| 1 today | 2.06 [14] | 1.68 [14] | 1.49 [9] | 3 / 351 = 0.9% | 7 / 351 = 2.0% (0.8x) |
| 3 incremental, alone | 2.26 [28] | 2.15 [42] | 1.80 [46] | 11 / 570 = 1.9% | 27 / 570 = 4.7% (1.8x) |
| 4 action roguelike, with others | 2.88 [10] | 1.82 [21] | 1.73 [12] | 10 / 202 = 5.0% | 13 / 202 = 6.4% (2.5x) |
| 5 first-person + online co-op | 3.02 [31] | 2.81 [39] | 2.08 [33] | 16 / 318 = 5.0% | 32 / 318 = 10.1% (3.9x) |
| 5b co-op + first-person | 2.90 [32] | 2.60 [39] | 2.06 [34] | 18 / 295 = 6.1% | 33 / 295 = 11.2% (4.3x) |
| 5c online co-op | 3.11 [59] | 2.26 [80] | 1.93 [59] | 29 / 739 = 3.9% | 52 / 739 = 7.0% (2.7x) |
| 6 cleaning | 3.11 [2] | 2.96 [3] | 5.17 [3] | 3 / 22 | 3 / 22 |
| 7 FMV | **1.35 (1.14-2.23) [22]** | **1.27 [39]** | **1.23 [30]** | 16 / 162 = 9.9% | 19 / 162 = 11.7% (4.5x) |

What it shows: the 30-day count **flatters the FMV films and understates the with-friends kinds**. FMV films sell almost only in month one (week 1 is 85% of their first four weeks, against 60% for solo games); by reviews today their lead falls from 8x to 4.5x. First-person co-op games keep selling (ratio 2.6-3.0 against 2.1-2.4 for the market in 2025), and by reviews today they sit at 3.9-4.3x. Incremental keeps selling at the market's pace. The ratio exists only for games with 100+ reviews today.

---

## 9. Friends buy together

Weekly review curve of games with 300+ first-month reviews, released before 2026-06: week 1's share of the first four weeks, and weeks 5-12 against weeks 1-4.

| group | games | week 1 share | weeks 5-12 / weeks 1-4 |
|---|---|---|---|
| played alone | 333 | 0.60 (0.51-0.69) | 0.28 (0.17-0.40) |
| online co-op (tag or category 38) | 81 | 0.57 (0.47-0.69) | 0.30 (0.18-0.49) |
| 5b co-op + first-person | 31 | 0.52 (0.36-0.65) | 0.39 (0.27-0.66) |
| 3 incremental, alone | 43 | 0.61 (0.52-0.68) | 0.34 (0.18-0.53) |
| 7 FMV | 39 | 0.85 (0.72-0.90) | 0.08 (0.03-0.17) |

The data cannot say how many buying decisions stand behind a review: it has reviews, not buyers, gifts or four-packs. The curves of online co-op games look like solo games' curves (slightly slower start, slightly longer tail), so there is no sign of bursts that a "one buys, three follow" pattern would leave. For money it does not matter: each copy is a sale whoever decided.

---

## Other attacks I added

### Strict self-published (no publisher name beyond the developer's)

The study's rule counts a game as self-published when developer and publisher lists share a name, which keeps 699 games that also name an outside publisher (Gamersky Games on 9 hits, Krafton, PlayWay, Kepler Ghost, Outersloth, Coffee Stain Publishing and 30 others). Those 699 hit 44 times (6.3%).

| kind | study rule | strict rule | x strict base (204 / 20,686 = 0.99%) |
|---|---|---|---|
| 1 today | 5 / 655 = 0.8% | 4 / 637 = 0.6% | 0.6x |
| 3 incremental, alone | 31 / 1,391 = 2.2% | 25 / 1,333 = 1.9% (1.3-2.8) | 1.9x |
| 3b 3D + incremental | 16 / 344 = 4.7% | 13 / 337 = 3.9% (2.3-6.5) | 3.9x |
| 4 action roguelike, with others | 16 / 396 = 4.0% | 14 / 374 = 3.7% (2.2-6.2) | 3.8x |
| 4b + online co-op | 10 / 183 = 5.5% | 9 / 173 = 5.2% | 5.3x |
| 5 first-person + online co-op | 27 / 672 = 4.0% | 21 / 641 = 3.3% (2.2-5.0) | 3.3x |
| 5b co-op + first-person | 33 / 638 = 5.2% | 28 / 610 = 4.6% (3.2-6.6) | 4.7x |
| 5c online co-op | 52 / 1,584 = 3.3% | 43 / 1,513 = 2.8% | 2.9x |
| 6 cleaning | 13 / 186 = 7.0% | 11 / 175 = 6.3% (3.5-10.9) | 6.4x |
| 7 FMV | 23 / 230 = 10.0% | 18 / 216 = 8.3% (5.3-12.8) | 8.5x |

What it shows: rates drop 5-20%, but the base drops as much, so the multiples hold.

### Overlap: four kinds or one cluster?

The six kinds 3, 3b, 4, 5, 5b and 6 count 136 hits together but only 88 different games (R.E.P.O. is in 4, 4b, 5 and 5b; CRACK in 3b, 5, 5b and 6; Moon Sweepers in 3b, 5b and 6). Shared hits, pair by pair: 3b with 3: 9 of 3b's 16; cleaning with 3b: 6 of 13; cleaning with 3: 3; cleaning with 5 or 5b: 3 (Moon Sweepers, CRACK, Brick by Brick); 3b with 5 or 5b: 4; 4 with 5 or 5b: 3; 5 with 5b: 24 of 27. Each kind without the games it shares with the others (5 and 5b are not counted against each other, nor 3 and 3b):

| kind | all | only its own games |
|---|---|---|
| 3 incremental, alone | 31 / 1,391 = 2.2% (1.9x) | 27 / 1,342 = 2.0% (1.7x) |
| 3b 3D + incremental | 16 / 344 = 4.7% (4.0x) | 9 / 289 = 3.1% (1.6-5.8), 2.7x |
| 4 action roguelike, with others | 16 / 396 = 4.0% (3.5x) | 13 / 345 = 3.8% (3.2x) |
| 5 first-person + online co-op | 27 / 672 = 4.0% (3.5x) | 21 / 593 = 3.5% (3.1x) |
| 5b co-op + first-person | 33 / 638 = 5.2% (4.5x) | 26 / 573 = 4.5% (3.9x) |
| 6 cleaning | 13 / 186 = 7.0% (6.0x) | **5 / 106 = 4.7% (2.0-10.6), 4.1x** |
| 7 FMV | 23 / 230 = 10.0% | 22 / 219 = 10.0% |
| all of 3, 3b, 4, 5, 5b, 6 together | 88 / 2,661 = 3.3% (2.7-4.1), 2.9x | |

What it shows: cleaning and 3b are largely the same hits as each other and as incremental, not as the co-op kinds: 8 of cleaning's 13 hits are also in 3 or 3b, and only Drag'n Wash, Dice Hoarder, Whisper of the House, Spilled! and DinoBones are cleaning alone (5 of 106 = 4.7%). There are about three separate findings, not five: first-person co-op (5/5b), a cluster of incremental + 3D incremental + cleaning, and FMV films; kind 4 overlaps little with any of them. The whole family 3-6 together is 88 of 2,661 = 2.9x the base.

---

## Where my recount differs from the study

- Every row of `CANDIDATES.md` (rates, intervals, 2025 and 2026 splits checked for the holdout file) matches my count exactly.
- `MARKETING.md` says 26,257 games; `RESULT.md` says 26,371. Both are right on their own rule: MARKETING filters on `steam_release_date`, RESULT on `first_release_date`. Both give 432 hits.
- Publisher rate: MARKETING's 249 / 6,328 uses an exact name match (developer string = publisher string); on RESULT's population that rule gives 249 / 6,381 = 3.9% for publisher and 183 / 19,990 = 0.9% for self-published. RESULT's 184 / 4,986 = 3.7% uses the overlap rule. They are the same 432 hits split two ways; neither is wrong, but the "self-published base" is 0.9% by one rule and 1.2% by the other.
- RESULT's short answer says "self-published 2026: 48 / 1,798 against 98 / 11,601". That is a 2.7% / 0.84% split = 3.2x; CANDIDATES quotes it correctly. Against all 2026 self-published games (146 / 13,399 = 1.09%) the pick is 2.5x.
- CANDIDATES calls cleaning's lift "13.9 to 4.2"; per half-year I count 14.4, 24.2, 4.4, 5.9 (the 2025 values rest on 3 hits in 12 games). Not a contradiction, just thin.

## What the data cannot answer

- How many copies stand behind a review for FMV films and co-op games (the 75 comes from 17 games, none FMV).
- Launch state: tags, their order, languages and demos are today's.
- Whether a team's earlier game was outside Steam, or whether its people came from a known studio, unless the web says so.
- Separate buying decisions versus copies (section 9).
- Whether the 2026H2 rates will hold: the shelf numbers are shown, nothing is projected.
