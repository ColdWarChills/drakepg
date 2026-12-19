# The candidates, one table (2026-12-19)

Counted by Claude with `scripts/market/common.py` on `game_intel.db`, after the analyst's ranking (`RESULT.md`), as a second count. Same definitions: paid Steam games at $4.99-$19.99, first released 2025-01-01 to 2026-11-17, **self-published games only** (21,385 games), a hit = 1,000+ reviews in the first 30 days (about 75,000 copies), the range is the 95% interval. "With others" = any multiplayer or co-op tag or Steam player category.

| # | kind | 1,000+ / games (range) | 3,000+ | 2025 | 2026 | games under $10 | median hit: reviews, price | biggest game, its share of the kind's reviews |
|---|---|---|---|---|---|---|---|---|
| - | all self-published games | 248 / 21,385 = 1.2% (1.0-1.3) | 68 | 102 / 7,986 | 146 / 13,399 | 128 / 16,448 | 1,747, $9.99 | Hollow Knight: Silksong 14% |
| - | played alone | 153 / 16,850 = 0.9% (0.8-1.1) | 38 | 63 / 6,525 | 90 / 10,325 | 80 / 13,063 | 1,685, $9.99 | |
| - | played with others | 95 / 4,535 = 2.1% (1.7-2.6) | 30 | 39 / 1,461 | 56 / 3,074 | 48 / 3,385 | 1,917, $9.99 | Schedule I 20% |
| 1 | **today's game**: 2D action roguelike played alone | 5 / 655 = 0.8% (0.3-1.8) | 2 | 2 / 228 | 3 / 427 | 3 / 568 | 1,580, $7.99 | Warhammer Survivors 28% |
| 1b | the same by its 400 nearest games (analyst) | 5 / 400 = 1.2% (0.5-2.9) | 0 | | 3 / 400 | | | |
| 2 | **brick breaker version**, 400 nearest games (analyst) | 4 / 400 = 1.0% (0.4-2.5) | 1 | | 3 / 400 | | | BALL x PIT is the only brick-breaker hit, and it has a publisher |
| 3 | **incremental, played alone** (numbers go up, upgrades, short loops) | 31 / 1,391 = 2.2% (1.6-3.1) | 7 | 7 / 321 | 24 / 1,070 | 27 / 1,292 | 1,529, $6.99 | Bills Must Be Paid 7% |
| 3b | 3D + incremental (digging, cleaning, mowing; a third are co-op) | 16 / 344 = 4.7% (2.9-7.4) | 7 | 2 / 63 | 14 / 281 | 14 / 317 | 1,866, $7.49 | Moon Sweepers 17% |
| 4 | **action roguelike played with others** | 16 / 396 = 4.0% (2.5-6.5) | 3 | 6 / 140 | 10 / 256 | 8 / 310 | 1,517, $10.49 | R.E.P.O. 45% |
| 4b | action roguelike + online co-op tag | 10 / 183 = 5.5% (3.0-9.8) | 2 | 3 / 57 | 7 / 126 | 4 / 134 | 1,615, $12.94 | R.E.P.O. 69% |
| 5 | **first-person game with friends online** (physics, jobs, comedy, horror) | 27 / 672 = 4.0% (2.8-5.8) | 10 | 10 / 208 | 17 / 464 | 17 / 535 | 2,000, $9.99 | How to Fish 25% |
| 5b | co-op + first-person | 33 / 638 = 5.2% (3.7-7.2) | 15 | 13 / 199 | 20 / 439 | 18 / 499 | 2,757, $9.99 | Schedule I 36% |
| 5c | online co-op, any kind | 52 / 1,584 = 3.3% (2.5-4.3) | 15 | 20 / 471 | 32 / 1,113 | 28 / 1,204 | 1,888, $9.99 | How to Fish 15% |
| 6 | **cleaning and tidying sims** | 13 / 186 = 7.0% (4.1-11.6) | 5 | 3 / 12 | 10 / 174 | 11 / 166 | 1,911, $6.99 | Moon Sweepers 20% |
| 7 | **live-action interactive film** (tag FMV; Chinese romance and palace dramas) | 23 / 230 = 10.0% (6.8-14.6) | 4 | 10 / 103 | 13 / 127 | 16 / 150 | 1,771, $9.99 | Revenge on gold diggers 34% |
| 7b | the same without Simplified Chinese | 3 / 61 = 4.9% (1.7-13.5) | 0 | 0 / 21 | 3 / 40 | 2 / 48 | 1,477, $9.99 | |

Cuts that explain the table (self-published):

| cut | 1,000+ / games |
|---|---|
| 2D, played alone | 60 / 7,742 = 0.8% |
| 3D, played alone | 49 / 5,479 = 0.9% |
| 2D, with others | 16 / 1,393 = 1.1% |
| 3D, with others | 52 / 2,079 = 2.5% |
| 2D + online co-op | 3 / 250 = 1.2% (0 / 66 in 2025, 3 / 184 in 2026) |
| 3D + online co-op | 28 / 847 = 3.3% |
| action roguelike + 2D, with others | 2 / 146 = 1.4% |
| action roguelike + 3D, with others | 7 / 158 = 4.4% |
| multiplayer on one screen or one network only (no online tag) | 12 / 1,414 = 0.8% |
| horror + online co-op | 12 / 373 = 3.2% |
| simulation + online co-op | 14 / 449 = 3.1% |
| physics + online co-op | 11 / 335 = 3.3% |
| comedy or funny + online co-op | 18 / 542 = 3.3% |

What it shows:
- Played alone, 2D and 3D sell the same (0.8% and 0.9%). The gap is **alone against online with friends** (0.9% against 3.3%), and online with friends it is 3D that carries it (3.3% against 1.2% for 2D).
- Today's game and the brick breaker version sit at the base rate (about 1 in 100).
- The same kind of game as today's, played with others, hits four times as often (16 of 396 against 14 of 1,284 alone), but R.E.P.O. alone holds 45% of that shelf's reviews and only 2 of its 16 hits are 2D.
- Played alone, the best kind outside the films that held from 2025 to 2026 is incremental (2.2%, 31 hits by 30 developers, 7 of 321 in 2025 and 24 of 1,070 in 2026).
- The films: the four biggest are bought almost only in Chinese (Simplified Chinese share of all reviews: 97%, 92%, 84%, 69%). 12 of the 32 film hits disclose AI use on their store page; 20 of the 56 others checked do not (disclosure is known for 87 of the 320).
- Cleaning: 7.0%, but its releases went from 3 a quarter to 116, and its lift over the market fell from 13.9 to 4.2.

Hits of kind 5 (self-published co-op + first-person, reviews in the first 30 days): Schedule I 143,592; How to Fish 58,829; R.E.P.O. 58,175; RV There Yet? 27,344; Moon Sweepers 10,335; StarRupture 7,792; Jump Space 5,716; FlyKnight 4,830; YAPYAP 4,774; Cat Mail Co. 4,690; VEIN 4,514; CRACK 3,386; The Headliners 3,166; Burglin' Gnomes 3,128; One More Lawn 3,016; Waterpark Simulator 2,788; Escape from Playtime 2,757; Funnel Runners 2,448; We Were Here Tomorrow 2,376; Carnival Hunt 2,000; How They Built the Pyramids 1,865; Keep Digging 1,846; Car Service Together 1,830; Guilty as Sock! 1,776; Escape Simulator 2 1,714; FBC: Firebreak 1,540; DON'T SCREAM TOGETHER 1,460; The Lantern of the Laughless Saint 1,455; Invokyr 1,396; Boba Cafe Simulator 1,150; Pratfall 1,139; Flock Around 1,124; Brick by Brick 1,024. Some are known studios publishing their own game (FBC: Firebreak is Remedy; Escape Simulator 2 and We Were Here Tomorrow are sequels).

Hits of kind 4 (self-published action roguelike with others): R.E.P.O. 58,175; Megabonk 32,817; YAPYAP 4,774; Crimson Moon 2,893; LORT 2,545; Killer Bean 2,124; 33 Immortals 1,917; Fell & Sell 1,537; Sephiria 1,498; Zombieville USA 3D 1,460; Neon Abyss 2 1,313; Whisper Mountain Outbreak 1,212; Chained Beasts 1,152; Pratfall 1,139; Vital Shell 1,124; Sineus Arena Survivors 1,082. Several are tagged action roguelike by players and are something else (R.E.P.O. is co-op horror; Megabonk and Vital Shell are played alone by their store text).

From the other parts of the study (same folder):
- `RESULT.md`: a ranking built on 2025 releases and tested on 2026 releases holds (2026 games inside the 2025 top tenth of kinds: 136 of 4,179 = 3.3%; all other 2026 games: 113 of 12,033 = 0.9%; self-published only: 48 of 1,798 against 98 of 11,601).
- `MARKETING.md`: nothing measured before launch separates hits; reviews in the first 7 days do (under 300: 14 of 3,153 reached 1,000; 600-799: 80 of 104). A publisher goes with about four times the rate (249 of 6,328 against 183 of 20,043 by a strict name match).
- `WORKFLOW.md`: this team builds a playable core in 15 minutes to 2 days; 11 direction changes in 10 days were each judged by one player or an opinion; no outside player has played anything.
