# Which kind of game has the best odds of selling: counted (2026-12-19)

One question: among paid Steam games at $4.99-$19.99 released since 2025, which kinds most often reach 300, 1,000 or 3,000 reviews in their first month? No opinions about making them: no weight for 2D or 3D, effort, or fit with today's game. Every number below comes from the scripts in `scripts/market/` run on `game_intel.db` (read only). The full tables are the CSV files in this folder.

How to read the numbers. **Hit rate** = hits / games. The **interval** in brackets is the 95% range where the true rate probably lies; with few games it is wide. The **lower end** is the cautious number, and the rankings use it. About 75 copies are sold per first-month review (median of 17 checked games), so 1,000 reviews is about 75,000 copies and 3,000 about 225,000.

## The short answer

1. **Kind matters, and it holds from one year to the next.** A ranking built on 2025 releases only, tested on 2026 releases: 2026 games inside the 2025 top tenth of segments reached 1,000 reviews 3.3% of the time (136 of 4,179), against 0.9% (113 of 12,033) outside, about 3.5 times as often. Rank correlation 0.66 (0.73 on developer-set tags only). It holds on self-published games alone (2.7%, 48 of 1,798, against 0.84%, 98 of 11,601), so it is not only a publisher effect.
2. **The best-odds kind by far is the Chinese-made live-action interactive film** (FMV: filmed romance, palace and revenge dramas where the player picks lines and endings). Tag FMV: 32 hits at 1,000 among 320 games (10.0%, interval 7.2-13.8%), the same for self-published games (23 of 230), from 30 developers (21 behind the self-published hits), holding in 2025 (14 of 139) and 2026 (18 of 181). It fills 32 of the all-games top 40 and 37 of the self-published top 40.
3. **Today's game sits at or below the plain base rate.** Concept A (2D side-view action roguelite, real-time block matching, self-published): 5 of its 400 nearest self-published games reached 1,000 (1.2%, interval 0.5-2.9%), the same as all self-published games (248 of 21,385, 1.2%); three other tag lists give 0.2-1.2%, and among 2026 releases only 3 of 400 (0.8%). "Match 3" games with roguelike tags: 0 hits at 1,000 of 31. The brick-breaker version (C) scores 1.0% (4 of 400).
4. **Who publishes counts as much as what it is.** Games with a publisher reach 1,000 reviews 3.7% of the time (184 of 4,986), self-published games 1.2% (248 of 21,385). Inside the eight best kinds, 33% of hits had a publisher against 16% of the other games. Most concepts score two to five times higher among games with a publisher (D and K are the exceptions: few FMV films and cleaning sims have one).
5. **The next kinds score well but did not hold up as well as FMV.** Self-published, their nearest games reach 1,000 reviews three and a half to five times the base rate: 3D first-person job, crafting and building sims playable with friends (H 22 of 400 = 5.5%, I 20 of 400 = 5.0%), cleaning and tidying sims (K 4.8%), open-world survival crafting with co-op (E 4.2%). Only D (the FMV films) held from 2025 to 2026 (11 of 62, then 13 of 39). The core segments of E, F, H and I lost 42-65% of their rate in 2026 (E 8/30 to 5/54, F 6/38 to 6/66, H 4/24 to 6/64, I 5/30 to 5/59) while the market fell about 15%: their number of hits stayed flat while their shelf doubled. G, J and K had too few hits in 2025 (1, 2 and 2) to be tested; the Cleaning tag went from 3 to 116 releases a quarter (K's own segment from 0 to 85).

---

## 1. Definitions (fixed before looking at results)

- **Population:** `small_hits_population`, not an older Early Access game (`is_pre2025_ea_grad = 0`), first release 2025-01-01 to 2026-11-17, so every game has had its 30 days. **26,371 games**: 10,159 from 2025, 16,212 from 2026.
- **Success:** first-30-day reviews (`reviews_d30`) of 300+, 1,000+, 3,000+. **1,287 / 432 / 118 hits** (4.9% / 1.6% / 0.45%).
- **Missing first-month counts:** `reviews_d30` is empty for 22,406 games and filled for 3,965. Every empty one has under 100 reviews today and every filled one has 100+, with no exception, so an empty value counts as a miss. 77 games have more first-month reviews than today (probably deleted or estimated reviews; not checked); the largest ratio is 1.24 apart from one game at 3.78, so this changes nothing. 78 games lie within 10% of the 1,000 line, 57 of them on an estimated count (`worked_out_w4_plus_2_7_w5`), so a game near a line can be on the wrong side.
- **Flags:**
  - *Playable with others* = a Steam player category other than single-player (multi-player, co-op, PvP, split screen, LAN, MMO, cross-platform) **or** a tag Multiplayer / Co-op / Online Co-Op / Local Co-Op / Local Multiplayer / PvP / Online PvP / Massively Multiplayer / Split Screen / 4 Player Local / Co-op Campaign / Team-Based / Asynchronous Multiplayer / Party Game / eSports / Competitive. *Solo* = the rest. 5,465 games are playable with others; categories and tags disagree on 1,096 of them (561 by category only, 535 by tag only).
  - *Self-published* = no publisher listed, or the developer and publisher name lists share a name (trimmed, lower case, ", LLC"-style parts kept together). 21,385 self-published, 4,986 with a publisher.
  - Price band ($4.99-9.99 / $10-14.99 / $15-19.99); demo (API or store page): 9,623; Simplified Chinese in the languages: 12,301; Early Access (flag or tag): 3,932. Demo, languages and Early Access are read today, not on launch day.
  - Self-published also covers big studios that publish their own games and re-releases (F's hits include Dungeon Rampage Remastered, The Lord of the Rings: War in the North and Sacred 2 Remaster).
- **Segments:** every tag with 150+ games (292 tags plus the 4 flags), every pair with 100+ games (8,922), and for the 40 best pairs every third tag that leaves 80+ games (399 triples). 5,230 segments qualify.
- **Ranking rule:** order by the lower end of the 95% (Wilson) interval of the 1,000-review rate. A segment counts only with 5+ hits by 5+ different developers. It is flagged when its 2026 rate is under half its 2025 rate (**fading**), when one game holds over half its first-month reviews (**one game**), or when it holds a judgement tag players add after playing (**player tag**: Atmospheric, Emotional, Replay Value, Difficult, Cute, Relaxing and so on; list in `common.py`).
- **The market moved under the count:** releases per quarter went 2,151 / 2,401 / 2,550 / 3,057 (2025) to 2,893 / 3,398 / 4,928 / 4,993 (2026; the last quarter is only Oct 1 to Nov 17). The base rate at 1,000 fell from 1.80% (183 of 10,159) to 1.54% (249 of 16,212), and to 0.98% in 2026Q4. Part of this may be a counting effect (games delisted since 2025 are missing from today's store list; not checked). So "fading" is judged against a market where every rate drops by about 15%.

## 2. The two rankings

### All games, top 40

| # | segment | hits 300 | hits 1,000 / games (interval) | self-published only: hits 1,000 | hits 3,000 | 2025 hits/games | 2026 hits/games | devs of hits | releases per quarter 25Q1..26Q4 | biggest game, its share | flags |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Cinematic + FMV + Visual Novel | 44 | 22/81 = 27.2% (18.7%-37.7%) | 16/63 = 25.4% (16.3%-37.3%) | 4 | 12/46 | 10/35 | 20 | 7 13 15 11 7 10 10 8 | Revenge on gold digger 39% | player tag |
| 2 | FMV + Multiple Endings + RPG | 56 | 24/101 = 23.8% (16.5%-32.9%) | 19/83 = 22.9% (15.2%-33.0%) | 4 | 11/62 | 13/39 | 22 | 9 14 23 16 11 13 11 4 | Revenge on gold digger 35% | - |
| 3 | Cinematic + FMV + Interactive Fiction | 45 | 21/87 = 24.1% (16.4%-34.1%) | 16/69 = 23.2% (14.8%-34.4%) | 4 | 12/50 | 9/37 | 19 | 8 14 15 13 10 10 10 7 | Revenge on gold digger 39% | player tag |
| 4 | FMV + Immersive Sim + RPG | 51 | 22/93 = 23.7% (16.2%-33.2%) | 16/73 = 21.9% (14.0%-32.7%) | 3 | 8/49 | 14/44 | 20 | 13 10 14 12 12 17 12 3 | Road to Empress Ⅱ 11% | - |
| 5 | FMV + Immersive Sim + Multiple Endings | 49 | 21/88 = 23.9% (16.2%-33.7%) | 15/72 = 20.8% (13.1%-31.6%) | 3 | 8/44 | 13/44 | 19 | 9 10 13 12 12 13 13 6 | Road to Empress Ⅱ 12% | - |
| 6 | FMV + Immersive Sim + Interactive Fiction | 47 | 21/89 = 23.6% (16.0%-33.4%) | 15/73 = 20.5% (12.9%-31.2%) | 3 | 9/46 | 12/43 | 19 | 10 11 13 12 13 14 13 3 | Road to Empress Ⅱ 12% | - |
| 7 | FMV + Immersive Sim + Visual Novel | 45 | 21/97 = 21.6% (14.6%-30.8%) | 14/76 = 18.4% (11.3%-28.6%) | 3 | 9/48 | 12/49 | 19 | 13 11 13 11 14 14 16 5 | Road to Empress Ⅱ 12% | - |
| 8 | FMV + Multiple Endings + Visual Novel | 52 | 23/109 = 21.1% (14.5%-29.7%) | 17/88 = 19.3% (12.4%-28.8%) | 4 | 12/58 | 11/51 | 21 | 7 14 21 16 15 13 15 8 | Revenge on gold digger 37% | - |
| 9 | Cinematic + Interactive Fiction + RPG | 45 | 20/94 = 21.3% (14.2%-30.6%) | 16/71 = 22.5% (14.4%-33.5%) | 4 | 11/54 | 9/40 | 18 | 9 14 19 12 7 14 12 7 | Revenge on gold digger 39% | player tag |
| 10 | FMV + Immersive Sim + [solo] | 52 | 24/117 = 20.5% (14.2%-28.7%) | 17/90 = 18.9% (12.1%-28.2%) | 3 | 9/59 | 15/58 | 22 | 16 14 15 14 15 20 17 6 | Road to Empress Ⅱ 11% | - |
| 11 | Dating Sim + FMV + Immersive Sim | 37 | 18/83 = 21.7% (14.2%-31.7%) | 12/64 = 18.8% (11.1%-30.0%) | 1 | 8/44 | 10/39 | 17 | 12 11 11 10 11 15 8 5 | Road to Empress I 13% | - |
| 12 | FMV + Immersive Sim + Story Rich | 48 | 21/100 = 21.0% (14.2%-30.0%) | 14/80 = 17.5% (10.7%-27.3%) | 3 | 9/53 | 12/47 | 20 | 15 11 14 13 14 12 15 6 | Road to Empress Ⅱ 12% | - |
| 13 | Cinematic + FMV + Story Rich | 43 | 19/91 = 20.9% (13.8%-30.3%) | 13/68 = 19.1% (11.5%-30.0%) | 4 | 11/50 | 8/41 | 18 | 9 13 15 13 8 10 11 12 | Revenge on gold digger 41% | player tag |
| 14 | FMV + Immersive Sim | 54 | 24/121 = 19.8% (13.7%-27.8%) | 17/93 = 18.3% (11.7%-27.3%) | 3 | 9/61 | 15/60 | 22 | 17 14 16 14 15 20 19 6 | Road to Empress Ⅱ 11% | - |
| 15 | FMV + Multiple Endings + Simulation | 42 | 18/87 = 20.7% (13.5%-30.3%) | 14/71 = 19.7% (12.1%-30.4%) | 3 | 9/46 | 9/41 | 16 | 7 11 14 14 10 13 10 8 | Road to Empress Ⅱ 14% | - |
| 16 | FMV + Interactive Fiction + Multiple Endings | 54 | 23/117 = 19.7% (13.5%-27.8%) | 18/96 = 18.8% (12.2%-27.7%) | 4 | 12/61 | 11/56 | 21 | 7 17 21 16 18 16 14 8 | Revenge on gold digger 36% | - |
| 17 | Cinematic + FMV + [solo] | 46 | 22/112 = 19.6% (13.3%-28.0%) | 16/83 = 19.3% (12.2%-29.0%) | 4 | 12/59 | 10/53 | 20 | 10 18 16 15 12 13 11 17 | Revenge on gold digger 38% | player tag |
| 18 | Dating Sim + FMV + Multiple Endings | 42 | 19/95 = 20.0% (13.2%-29.1%) | 14/76 = 18.4% (11.3%-28.6%) | 2 | 10/54 | 9/41 | 18 | 8 15 18 13 12 13 9 7 | Revenge on gold digger 44% | - |
| 19 | FMV + Multiple Endings + Story Rich | 54 | 23/122 = 18.9% (12.9%-26.7%) | 17/100 = 17.0% (10.9%-25.6%) | 4 | 11/64 | 12/58 | 22 | 10 15 21 18 15 17 16 10 | Revenge on gold digger 36% | - |
| 20 | Cinematic + FMV + Singleplayer | 36 | 17/85 = 20.0% (12.9%-29.7%) | 14/65 = 21.5% (13.3%-33.0%) | 2 | 9/44 | 8/41 | 15 | 6 12 15 11 8 10 11 12 | Road to Empress Ⅱ 15% | player tag |
| 21 | Cinematic + Immersive Sim + Interactive Fiction | 38 | 17/85 = 20.0% (12.9%-29.7%) | 12/64 = 18.8% (11.1%-30.0%) | 3 | 8/49 | 9/36 | 15 | 9 12 15 13 8 12 13 3 | Road to Empress Ⅱ 14% | player tag |
| 22 | Cinematic + FMV | 48 | 22/116 = 19.0% (12.9%-27.1%) | 16/87 = 18.4% (11.7%-27.8%) | 4 | 12/61 | 10/55 | 20 | 10 18 17 16 12 13 12 18 | Revenge on gold digger 38% | player tag |
| 23 | FMV + Multiple Endings + [solo] | 56 | 25/135 = 18.5% (12.9%-25.9%) | 19/110 = 17.3% (11.3%-25.4%) | 4 | 12/72 | 13/63 | 23 | 10 19 23 20 19 18 15 11 | Revenge on gold digger 35% | - |
| 24 | FMV + Immersive Sim + Singleplayer | 41 | 18/92 = 19.6% (12.8%-28.8%) | 15/74 = 20.3% (12.7%-30.8%) | 2 | 6/46 | 12/46 | 16 | 9 12 14 11 11 17 14 4 | Road to Empress Ⅱ 13% | - |
| 25 | FMV + Multiple Endings | 58 | 25/138 = 18.1% (12.6%-25.4%) | 19/113 = 16.8% (11.0%-24.8%) | 4 | 12/73 | 13/65 | 23 | 10 19 24 20 19 18 16 12 | Revenge on gold digger 35% | - |
| 26 | FMV + Immersive Sim + Simulation | 40 | 18/95 = 18.9% (12.3%-28.0%) | 13/75 = 17.3% (10.4%-27.4%) | 3 | 8/47 | 10/48 | 16 | 12 11 11 13 11 16 15 6 | Road to Empress Ⅱ 14% | - |
| 27 | Atmospheric + Crafting + [publisher] | 23 | 17/89 = 19.1% (12.3%-28.5%) | 0/0 = 0.0% (0.0%-100.0%) | 5 | 5/31 | 12/58 | 17 | 4 8 5 14 10 9 25 14 | A Game About Digging A 16% | player tag |
| 28 | FMV + Interactive Fiction + RPG | 56 | 24/138 = 17.4% (12.0%-24.6%) | 19/95 = 20.0% (13.2%-29.1%) | 4 | 12/68 | 12/70 | 22 | 10 19 22 17 16 27 17 10 | Revenge on gold digger 35% | - |
| 29 | Immersive Sim + Multiple Endings + RPG | 58 | 24/140 = 17.1% (11.8%-24.2%) | 19/117 = 16.2% (10.7%-24.0%) | 4 | 11/67 | 13/73 | 20 | 12 16 18 21 22 17 27 7 | Road to Empress Ⅱ 10% | - |
| 30 | FMV + Immersive Sim + [self-published] | 40 | 17/93 = 18.3% (11.7%-27.3%) | 17/93 = 18.3% (11.7%-27.3%) | 3 | 6/45 | 11/48 | 15 | 10 8 15 12 12 16 14 6 | Road to Empress Ⅱ 13% | - |
| 31 | FMV + Interactive Fiction + Simulation | 41 | 17/93 = 18.3% (11.7%-27.3%) | 13/75 = 17.3% (10.4%-27.4%) | 3 | 10/52 | 7/41 | 15 | 9 12 15 16 12 13 10 6 | Road to Empress Ⅱ 14% | - |
| 32 | Building + Crafting + [publisher] | 35 | 20/114 = 17.5% (11.7%-25.6%) | 0/0 = 0.0% (0.0%-100.0%) | 5 | 7/54 | 13/60 | 20 | 10 15 6 23 13 14 19 14 | BALL x PIT 15% | - |
| 33 | Cinematic + FMV + [self-published] | 35 | 16/87 = 18.4% (11.7%-27.8%) | 16/87 = 18.4% (11.7%-27.8%) | 4 | 9/44 | 7/43 | 14 | 4 11 15 14 9 10 11 13 | Revenge on gold digger 44% | player tag |
| 34 | Cinematic + Multiple Endings + Visual Novel | 43 | 21/123 = 17.1% (11.5%-24.7%) | 15/92 = 16.3% (10.1%-25.2%) | 4 | 12/57 | 9/66 | 19 | 5 13 20 19 11 18 20 17 | Revenge on gold digger 40% | player tag |
| 35 | Emotional + FMV + Visual Novel | 32 | 15/82 = 18.3% (11.4%-28.0%) | 9/63 = 14.3% (7.7%-25.0%) | 1 | 7/40 | 8/42 | 15 | 6 9 13 12 9 15 10 8 | Revenge on gold digger 52% | one game, player tag |
| 36 | Casual + FMV + Interactive Fiction | 34 | 16/89 = 18.0% (11.4%-27.2%) | 11/74 = 14.9% (8.5%-24.7%) | 2 | 7/50 | 9/39 | 14 | 8 18 16 8 15 15 6 3 | Road to Empress Ⅱ 16% | - |
| 37 | Immersive Sim + Interactive Fiction + RPG | 53 | 22/131 = 16.8% (11.4%-24.1%) | 17/108 = 15.7% (10.1%-23.8%) | 3 | 10/58 | 12/73 | 20 | 11 12 17 18 21 20 24 8 | Road to Empress Ⅱ 11% | - |
| 38 | Emotional + FMV + [solo] | 33 | 16/90 = 17.8% (11.2%-26.9%) | 10/67 = 14.9% (8.3%-25.3%) | 1 | 7/46 | 9/44 | 16 | 7 10 14 15 10 16 10 8 | Revenge on gold digger 51% | one game, player tag |
| 39 | FMV + Interactive Fiction + Visual Novel | 55 | 25/155 = 16.1% (11.2%-22.7%) | 19/110 = 17.3% (11.3%-25.4%) | 4 | 13/72 | 12/83 | 23 | 11 21 23 17 21 28 21 13 | Revenge on gold digger 35% | - |
| 40 | Cinematic + RPG + Visual Novel | 48 | 21/126 = 16.7% (11.2%-24.1%) | 16/97 = 16.5% (10.4%-25.1%) | 4 | 11/69 | 10/57 | 19 | 6 17 23 23 14 16 18 9 | Revenge on gold digger 38% | player tag |


What it shows: 38 of the 40 best segments are the same group of games, Chinese live-action interactive films: 32 carry the FMV tag, and 6 are the same films without it (Cinematic, Immersive Sim, Visual Novel and RPG combinations). The other 2 are crafting games with a publisher. Hits at 3,000 are rare in these segments (1 to 5 each; 4 for the FMV tag): these films sell at 1,000-3,000 reviews, seldom above. 14 rows carry the "player tag" flag, 11 of them because of Cinematic, which is on the judgement list out of caution: FMV films carry it from launch (FMV games with no reviews carry it too).

### Self-published games only, top 40

| # | segment | hits 300 | self-published: hits 1,000 / games (interval) | all games: hits 1,000 | hits 3,000 | 2025 hits/games | 2026 hits/games | devs of hits | releases per quarter 25Q1..26Q4 | biggest game, its share | flags |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Cinematic + FMV + Visual Novel | 44 | 16/63 = 25.4% (16.3%-37.3%) | 22/81 = 27.2% (18.7%-37.7%) | 4 | 12/46 | 10/35 | 20 | 7 13 15 11 7 10 10 8 | Revenge on gold digger 39% | player tag |
| 2 | FMV + Multiple Endings + RPG | 56 | 19/83 = 22.9% (15.2%-33.0%) | 24/101 = 23.8% (16.5%-32.9%) | 4 | 11/62 | 13/39 | 22 | 9 14 23 16 11 13 11 4 | Revenge on gold digger 35% | - |
| 3 | Cinematic + FMV + Interactive Fiction | 45 | 16/69 = 23.2% (14.8%-34.4%) | 21/87 = 24.1% (16.4%-34.1%) | 4 | 12/50 | 9/37 | 19 | 8 14 15 13 10 10 10 7 | Revenge on gold digger 39% | player tag |
| 4 | Cinematic + Interactive Fiction + RPG | 45 | 16/71 = 22.5% (14.4%-33.5%) | 20/94 = 21.3% (14.2%-30.6%) | 4 | 11/54 | 9/40 | 18 | 9 14 19 12 7 14 12 7 | Revenge on gold digger 39% | player tag |
| 5 | FMV + Immersive Sim + RPG | 51 | 16/73 = 21.9% (14.0%-32.7%) | 22/93 = 23.7% (16.2%-33.2%) | 3 | 8/49 | 14/44 | 20 | 13 10 14 12 12 17 12 3 | Road to Empress Ⅱ 11% | - |
| 6 | Cinematic + FMV + Singleplayer | 36 | 14/65 = 21.5% (13.3%-33.0%) | 17/85 = 20.0% (12.9%-29.7%) | 2 | 9/44 | 8/41 | 15 | 6 12 15 11 8 10 11 12 | Road to Empress Ⅱ 15% | player tag |
| 7 | FMV + Interactive Fiction + RPG | 56 | 19/95 = 20.0% (13.2%-29.1%) | 24/138 = 17.4% (12.0%-24.6%) | 4 | 12/68 | 12/70 | 22 | 10 19 22 17 16 27 17 10 | Revenge on gold digger 35% | - |
| 8 | FMV + Immersive Sim + Multiple Endings | 49 | 15/72 = 20.8% (13.1%-31.6%) | 21/88 = 23.9% (16.2%-33.7%) | 3 | 8/44 | 13/44 | 19 | 9 10 13 12 12 13 13 6 | Road to Empress Ⅱ 12% | - |
| 9 | FMV + Immersive Sim + Interactive Fiction | 47 | 15/73 = 20.5% (12.9%-31.2%) | 21/89 = 23.6% (16.0%-33.4%) | 3 | 9/46 | 12/43 | 19 | 10 11 13 12 13 14 13 3 | Road to Empress Ⅱ 12% | - |
| 10 | FMV + Immersive Sim + Singleplayer | 41 | 15/74 = 20.3% (12.7%-30.8%) | 18/92 = 19.6% (12.8%-28.8%) | 2 | 6/46 | 12/46 | 16 | 9 12 14 11 11 17 14 4 | Road to Empress Ⅱ 13% | - |
| 11 | FMV + Multiple Endings + Visual Novel | 52 | 17/88 = 19.3% (12.4%-28.8%) | 23/109 = 21.1% (14.5%-29.7%) | 4 | 12/58 | 11/51 | 21 | 7 14 21 16 15 13 15 8 | Revenge on gold digger 37% | - |
| 12 | Cinematic + FMV + [solo] | 46 | 16/83 = 19.3% (12.2%-29.0%) | 22/112 = 19.6% (13.3%-28.0%) | 4 | 12/59 | 10/53 | 20 | 10 18 16 15 12 13 11 17 | Revenge on gold digger 38% | player tag |
| 13 | FMV + Interactive Fiction + Multiple Endings | 54 | 18/96 = 18.8% (12.2%-27.7%) | 23/117 = 19.7% (13.5%-27.8%) | 4 | 12/61 | 11/56 | 21 | 7 17 21 16 18 16 14 8 | Revenge on gold digger 36% | - |
| 14 | FMV + Immersive Sim + [solo] | 52 | 17/90 = 18.9% (12.1%-28.2%) | 24/117 = 20.5% (14.2%-28.7%) | 3 | 9/59 | 15/58 | 22 | 16 14 15 14 15 20 17 6 | Road to Empress Ⅱ 11% | - |
| 15 | FMV + Multiple Endings + Simulation | 42 | 14/71 = 19.7% (12.1%-30.4%) | 18/87 = 20.7% (13.5%-30.3%) | 3 | 9/46 | 9/41 | 16 | 7 11 14 14 10 13 10 8 | Road to Empress Ⅱ 14% | - |
| 16 | FMV + RPG + Sexual Content | 27 | 12/60 = 20.0% (11.8%-31.8%) | 14/83 = 16.9% (10.3%-26.3%) | 3 | 8/41 | 6/42 | 12 | 7 13 16 5 12 12 11 7 | Revenge on gold digger 46% | - |
| 17 | FMV + Immersive Sim | 54 | 17/93 = 18.3% (11.7%-27.3%) | 24/121 = 19.8% (13.7%-27.8%) | 3 | 9/61 | 15/60 | 22 | 17 14 16 14 15 20 19 6 | Road to Empress Ⅱ 11% | - |
| 18 | FMV + Immersive Sim + [self-published] | 40 | 17/93 = 18.3% (11.7%-27.3%) | 17/93 = 18.3% (11.7%-27.3%) | 3 | 6/45 | 11/48 | 15 | 10 8 15 12 12 16 14 6 | Road to Empress Ⅱ 13% | - |
| 19 | Cinematic + FMV | 48 | 16/87 = 18.4% (11.7%-27.8%) | 22/116 = 19.0% (12.9%-27.1%) | 4 | 12/61 | 10/55 | 20 | 10 18 17 16 12 13 12 18 | Revenge on gold digger 38% | player tag |
| 20 | Cinematic + FMV + [self-published] | 35 | 16/87 = 18.4% (11.7%-27.8%) | 16/87 = 18.4% (11.7%-27.8%) | 4 | 9/44 | 7/43 | 14 | 4 11 15 14 9 10 11 13 | Revenge on gold digger 44% | player tag |
| 21 | Cinematic + FMV + Story Rich | 43 | 13/68 = 19.1% (11.5%-30.0%) | 19/91 = 20.9% (13.8%-30.3%) | 4 | 11/50 | 8/41 | 18 | 9 13 15 13 8 10 11 12 | Revenge on gold digger 41% | player tag |
| 22 | FMV + Interactive Fiction + Visual Novel | 55 | 19/110 = 17.3% (11.3%-25.4%) | 25/155 = 16.1% (11.2%-22.7%) | 4 | 13/72 | 12/83 | 23 | 11 21 23 17 21 28 21 13 | Revenge on gold digger 35% | - |
| 23 | FMV + Multiple Endings + [solo] | 56 | 19/110 = 17.3% (11.3%-25.4%) | 25/135 = 18.5% (12.9%-25.9%) | 4 | 12/72 | 13/63 | 23 | 10 19 23 20 19 18 15 11 | Revenge on gold digger 35% | - |
| 24 | Dating Sim + FMV + Multiple Endings | 42 | 14/76 = 18.4% (11.3%-28.6%) | 19/95 = 20.0% (13.2%-29.1%) | 2 | 10/54 | 9/41 | 18 | 8 15 18 13 12 13 9 7 | Revenge on gold digger 44% | - |
| 25 | FMV + Immersive Sim + Visual Novel | 45 | 14/76 = 18.4% (11.3%-28.6%) | 21/97 = 21.6% (14.6%-30.8%) | 3 | 9/48 | 12/49 | 19 | 13 11 13 11 14 14 16 5 | Road to Empress Ⅱ 12% | - |
| 26 | Cinematic + Immersive Sim + Interactive Fiction | 38 | 12/64 = 18.8% (11.1%-30.0%) | 17/85 = 20.0% (12.9%-29.7%) | 3 | 8/49 | 9/36 | 15 | 9 12 15 13 8 12 13 3 | Road to Empress Ⅱ 14% | player tag |
| 27 | Dating Sim + FMV + Immersive Sim | 37 | 12/64 = 18.8% (11.1%-30.0%) | 18/83 = 21.7% (14.2%-31.7%) | 1 | 8/44 | 10/39 | 17 | 12 11 11 10 11 15 8 5 | Road to Empress I 13% | - |
| 28 | FMV + Multiple Endings | 58 | 19/113 = 16.8% (11.0%-24.8%) | 25/138 = 18.1% (12.6%-25.4%) | 4 | 12/73 | 13/65 | 23 | 10 19 24 20 19 18 16 12 | Revenge on gold digger 35% | - |
| 29 | FMV + Multiple Endings + [self-published] | 45 | 19/113 = 16.8% (11.0%-24.8%) | 19/113 = 16.8% (11.0%-24.8%) | 4 | 10/59 | 9/54 | 17 | 5 14 23 17 15 15 13 11 | Revenge on gold digger 39% | - |
| 30 | FMV + RPG + Story Rich | 55 | 17/99 = 17.2% (11.0%-25.8%) | 23/145 = 15.9% (10.8%-22.7%) | 4 | 11/69 | 12/76 | 22 | 14 15 24 16 18 24 22 12 | Revenge on gold digger 35% | - |
| 31 | FMV + Multiple Endings + Singleplayer | 44 | 16/92 = 17.4% (11.0%-26.4%) | 18/109 = 16.5% (10.7%-24.6%) | 2 | 8/61 | 10/48 | 16 | 8 15 21 17 14 14 10 10 | Road to Empress Ⅱ 13% | - |
| 32 | FMV + Multiple Endings + Story Rich | 54 | 17/100 = 17.0% (10.9%-25.6%) | 23/122 = 18.9% (12.9%-26.7%) | 4 | 11/64 | 12/58 | 22 | 10 15 21 18 15 17 16 10 | Revenge on gold digger 36% | - |
| 33 | FMV + RPG + Visual Novel | 55 | 18/108 = 16.7% (10.8%-24.8%) | 24/158 = 15.2% (10.4%-21.6%) | 4 | 12/73 | 12/85 | 22 | 13 19 24 17 18 29 25 13 | Revenge on gold digger 34% | - |
| 34 | FMV + RPG + Singleplayer | 49 | 17/101 = 16.8% (10.8%-25.3%) | 20/144 = 13.9% (9.2%-20.5%) | 2 | 9/70 | 11/74 | 18 | 11 20 26 13 16 26 21 11 | Road to Empress Ⅱ 12% | - |
| 35 | FMV + RPG + [solo] | 61 | 20/123 = 16.3% (10.8%-23.8%) | 26/182 = 14.3% (9.9%-20.1%) | 4 | 12/87 | 14/95 | 24 | 16 25 27 19 21 34 25 15 | Revenge on gold digger 32% | - |
| 36 | FMV + Immersive Sim + Story Rich | 48 | 14/80 = 17.5% (10.7%-27.3%) | 21/100 = 21.0% (14.2%-30.0%) | 3 | 9/53 | 12/47 | 20 | 15 11 14 13 14 12 15 6 | Road to Empress Ⅱ 12% | - |
| 37 | Immersive Sim + Multiple Endings + RPG | 58 | 19/117 = 16.2% (10.7%-24.0%) | 24/140 = 17.1% (11.8%-24.2%) | 4 | 11/67 | 13/73 | 20 | 12 16 18 21 22 17 27 7 | Road to Empress Ⅱ 10% | - |
| 38 | FMV + RPG | 63 | 20/127 = 15.8% (10.4%-23.1%) | 26/186 = 14.0% (9.7%-19.7%) | 4 | 12/90 | 14/96 | 24 | 17 25 29 19 21 34 26 15 | Revenge on gold digger 32% | - |
| 39 | FMV + RPG + [self-published] | 48 | 20/127 = 15.8% (10.4%-23.1%) | 20/127 = 15.8% (10.4%-23.1%) | 4 | 10/68 | 10/59 | 18 | 11 16 24 17 17 19 14 9 | Revenge on gold digger 37% | - |
| 40 | FMV + Immersive Sim + Simulation | 40 | 13/75 = 17.3% (10.4%-27.4%) | 18/95 = 18.9% (12.3%-28.0%) | 3 | 8/47 | 10/48 | 16 | 12 11 11 13 11 16 15 6 | Road to Empress Ⅱ 14% | - |


What it shows: for self-published games the list is entirely the FMV cluster (37 of 40 carry the FMV tag; the other 3 are the same films without it). Self-published FMV games do as well as published ones (23 of 230 against 9 of 90).

## 3. The worst 15 tags with 300+ games

| tag | games | hits 300 | hits 1,000 (interval) | self-pub hits 1,000/games | 2025 | 2026 | releases per quarter |
|---|---|---|---|---|---|---|---|
| Family Friendly | 2896 | 98 | 19 = 0.7% (0.4%-1.0%) | 12/2428 | 6/1184 | 13/1712 | 242 276 324 342 292 339 516 565 |
| Logic | 1775 | 36 | 11 = 0.6% (0.4%-1.1%) | 5/1535 | 6/679 | 5/1096 | 163 147 186 183 190 198 352 356 |
| Puzzle Platformer | 1024 | 23 | 5 = 0.5% (0.2%-1.1%) | 3/839 | 2/485 | 3/539 | 90 131 126 138 104 141 176 118 |
| Futuristic | 1375 | 32 | 8 = 0.6% (0.3%-1.1%) | 4/1125 | 5/598 | 3/777 | 131 156 140 171 154 172 251 200 |
| Text-Based | 1250 | 33 | 7 = 0.6% (0.3%-1.1%) | 6/1031 | 5/455 | 2/795 | 99 94 114 148 164 157 264 210 |
| Local Multiplayer | 1009 | 17 | 5 = 0.5% (0.2%-1.1%) | 2/833 | 5/386 | 0/623 | 76 90 102 118 104 126 191 202 |
| Education | 758 | 20 | 3 = 0.4% (0.1%-1.2%) | 3/643 | 1/307 | 2/451 | 63 68 85 91 80 99 146 126 |
| Linear | 2545 | 64 | 19 = 0.8% (0.5%-1.2%) | 16/2131 | 5/1160 | 14/1385 | 260 279 255 366 302 334 417 332 |
| Grid-Based Movement | 583 | 3 | 2 = 0.3% (0.1%-1.2%) | 1/487 | 1/244 | 1/339 | 53 69 53 69 51 65 111 112 |
| Hidden Object | 1342 | 58 | 9 = 0.7% (0.4%-1.3%) | 6/1102 | 1/590 | 8/752 | 126 141 140 183 135 173 226 218 |
| Shoot 'Em Up | 788 | 21 | 4 = 0.5% (0.2%-1.3%) | 0/617 | 2/369 | 2/419 | 83 84 94 108 85 95 130 109 |
| Board Game | 780 | 16 | 4 = 0.5% (0.2%-1.3%) | 2/659 | 2/255 | 2/525 | 45 60 74 76 77 119 146 183 |
| Score Attack | 1373 | 37 | 10 = 0.7% (0.4%-1.3%) | 7/1184 | 3/444 | 7/929 | 91 114 102 137 136 175 285 333 |
| Tabletop | 745 | 20 | 4 = 0.5% (0.2%-1.4%) | 0/626 | 3/263 | 1/482 | 50 59 70 84 72 94 143 173 |
| 3D Platformer | 1325 | 34 | 10 = 0.8% (0.4%-1.4%) | 2/1121 | 4/611 | 6/714 | 121 151 167 172 169 174 202 169 |


Ordered by the upper end of the interval at 1,000 (the tags we can be most sure are bad). What it shows: puzzle platformers, logic, local multiplayer, board and tabletop games, shoot 'em ups, hidden object, education and family games reach 1,000 reviews at 0.3-0.8%, half the base rate or less. Local Multiplayer had 0 hits in 623 games in 2026.

## 4. Does the kind predict anything?

### The 2025 to 2026 test

The whole ranking was built again on 2025 releases only (including the choice of the 40 best pairs), then checked on 2026 releases.

| run | segments compared | rank correlation, 2025 cautious rate vs 2026 rate | 2026 rate of games inside the 2025 top tenth | 2026 rate of all other 2026 games | correlation, all segments with 50+ games each year, at 1,000 / at 300 |
|---|---|---|---|---|---|
| all tags | 2,617 | 0.66 | 136 / 4,179 = 3.3% (2.8-3.8%) | 113 / 12,033 = 0.9% | 0.48 / 0.58 (7,729 segments) |
| developer-set tags only (each game's first 10 tags, judgement tags removed) | 644 | 0.73 | 100 / 2,194 = 4.6% (3.8-5.5%) | 149 / 14,018 = 1.1% | 0.52 / 0.62 (2,525 segments) |
| all tags, FMV games removed | 2,446 | 0.65 | 125 / 3,766 = 3.3% (2.8-3.9%) | 106 / 12,265 = 0.9% | 0.46 / 0.56 (7,686 segments) |
| self-published games only | 1,366 | 0.73 | 48 / 1,798 = 2.7% (2.0-3.5%) | 98 / 11,601 = 0.8% | 0.42 / 0.53 (6,353 segments) |

What it shows: the kinds that did well in 2025 kept doing three to four times better in 2026: with or without the FMV films, with only the tags a developer sets, and among self-published games only. Kind is worth looking at. Some single 2025 leaders fell: "Crafting + Multiplayer + Sandbox" was first in 2025 and 173rd in 2026; "Roguelike + publisher + with others" went from 2nd to 1,805th; bullet-heaven segments went from the top ten to 200th-2,200th. The FMV segments held (2025 top-ten FMV pairs ranked 1st to 18th in 2026 on developer-set tags). Segments overlap, so the correlation counts the same games more than once; the game-level comparison (inside vs outside) does not have this problem.

### The scoring model

A regularised logistic model on tags and flags, trained on the 2025 games and tested on the 2026 games (lambda chosen by 5-fold cross-validation inside 2025):

| level | AUC full model | tags only | flags only | flags known at launch only (publisher, price, play mode, Early Access) | tags + flags known at launch | number of tags alone | without tag count and Chinese | log loss, model vs 2025 base rate |
|---|---|---|---|---|---|---|---|---|
| 300 | 0.826 | 0.740 | 0.798 | 0.703 | 0.795 | 0.650 | 0.795 | 0.1559 vs 0.1914 |
| 1,000 | 0.854 | 0.766 | 0.828 | 0.734 | 0.829 | 0.677 | 0.829 | 0.0664 vs 0.0796 |
| 3,000 | 0.844 | 0.721 | 0.854 | 0.756 | 0.786 | 0.701 | 0.786 | 0.0260 vs 0.0302 |

What it shows: the model beats the plain base rate out of sample (AUC 0.5 would be no skill; lower log loss is better). Tags alone reach 0.77 at 1,000. What is known at launch (publisher, price, play mode, Early Access) reaches 0.73 alone and 0.83 with the tags, so the kind adds about 0.10 of AUC to what the business side already tells. The rest of the full model's 0.85 comes from things measured today (Chinese, number of tags), which flatter it.

Predicted / real rate (%) by tenth of the 2026 games, sorted by the model's probability (real hits in brackets, about 1,621 games per tenth):

| level | tenth 1 | tenth 2 | tenth 3 | tenth 4 | tenth 5 | tenth 6 | tenth 7 | tenth 8 | tenth 9 | tenth 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| 300 | 0.2 / 0.4 (6) | 0.5 / 0.3 (5) | 0.8 / 0.9 (14) | 1.2 / 1.1 (18) | 1.8 / 2.0 (33) | 2.7 / 2.6 (42) | 4.0 / 4.2 (68) | 6.1 / 4.6 (75) | 10.5 / 8.7 (141) | 25.9 / 22.8 (369) |
| 1000 | 0.0 / 0.0 (0) | 0.1 / 0.3 (5) | 0.1 / 0.1 (1) | 0.2 / 0.1 (1) | 0.4 / 0.4 (7) | 0.6 / 0.5 (8) | 1.0 / 0.9 (14) | 1.7 / 1.7 (28) | 3.4 / 3.3 (53) | 12.9 / 8.1 (132) |
| 3000 | 0.0 / 0.0 (0) | 0.0 / 0.1 (1) | 0.0 / 0.0 (0) | 0.1 / 0.1 (1) | 0.1 / 0.1 (2) | 0.1 / 0.4 (6) | 0.2 / 0.3 (5) | 0.3 / 0.4 (6) | 0.7 / 0.8 (13) | 3.0 / 2.6 (43) |


What it shows: predictions and reality agree within about a point in every tenth except the top one at 1,000 (predicted 12.9%, real 8.1%): the model is too sure about its favourites. The strongest model weights at 1,000 (odds multipliers, all games): price $15-19.99 x4.5, Simplified Chinese x3.5, FMV x2.2, Incremental x2.1, Multiplayer x1.9, Cleaning x1.9, Bullet Heaven x1.8, Souls-like x1.6; self-published x0.47; demo x0.84 (`model_coefficients.csv`). Price and Chinese say who makes the game and what hits add later, not levers: a high price marks a bigger game, and hits add Chinese after launch.

**What the model is used for:** concepts are scored with demo on and **Chinese off**, which pushes every concept below the nearest-games rate (A shows 0.2%) (Chinese is today's state, inflated by hits that added it later), as a 2026 release with 20 tags. Its numbers for the concepts below often differ from the nearest-games numbers. Trust the nearest games more: they are real games, and the model is overconfident at the top.

## 5. The kinds the ranking points to (D to K)

**Pick rule.** Walk down the all-games ranking and keep only segments made of developer-set tags: no flag and no judgement tag, since publishing and play mode are scored per concept afterwards. Skip a segment when one game holds over half its reviews, or when more than half of its hits are already hits of a kind picked above. Two earlier versions of this rule were dropped after looking: overlap measured on game sets let the same FMV films through four times, and allowing flags filled the list with "X + publisher" segments.

| kind | segment | games | hits 1,000 (interval) | self-pub hits/games | 2025 | 2026 | releases per quarter | flags |
|---|---|---|---|---|---|---|---|---|
| D | FMV + Multiple Endings + RPG | 101 | 24 = 23.8% (from 16.5%) | 19/83 | 11/62 | 13/39 | 9 14 23 16 11 13 11 4 | - |
| E | Crafting + Multiplayer + Sandbox | 84 | 13 = 15.5% (from 9.3%) | 8/64 | 8/30 | 5/54 | 3 8 10 9 7 15 13 19 | fading |
| F | Action RPG + Multiplayer + RPG | 104 | 12 = 11.5% (from 6.7%) | 9/86 | 6/38 | 6/66 | 9 8 7 14 11 20 20 15 | - |
| G | Artificial Intelligence + Multiplayer + Singleplayer | 87 | 10 = 11.5% (from 6.4%) | 8/72 | 1/19 | 9/68 | 2 5 5 7 6 12 26 24 | - |
| H | 3D + Crafting + Multiplayer | 88 | 10 = 11.4% (from 6.3%) | 8/79 | 4/24 | 6/64 | 4 6 5 9 5 18 22 19 | - |
| I | Crafting + Physics + Simulation | 89 | 10 = 11.2% (from 6.2%) | 6/71 | 5/30 | 5/59 | 6 5 11 8 14 7 15 23 | - |
| J | Crafting + Horror | 105 | 11 = 10.5% (from 5.9%) | 2/79 | 2/46 | 9/59 | 9 7 10 20 14 13 16 16 | - |
| K | Cleaning + First-Person | 134 | 13 = 9.7% (from 5.8%) | 9/111 | 2/5 | 11/129 | 0 2 0 3 4 4 36 85 | fading |


What it shows, read from the hits by hand (names, descriptions, tags):
- **D: live-action interactive film.** The player watches filmed scenes with real actors and picks choices that change romance, rank and ending (Revenge on gold diggers 42,446; Road to Empress II 8,511; Road to Empress I 6,991; Mandate Of Heaven 3,949; SubZero 2,933; Love is All Around 2 2,861). Nearly all are Chinese-made, priced $6.99-19.99, and solo.
- **E: open-world survival crafting, solo or online co-op.** Gather, build a base, survive, with friends (MISERY 8,172; StarRupture 7,792; Farever 7,086; VEIN 4,514; Romestead 3,635). All 13 hits are playable with others.
- **F: online co-op action RPG.** Hack-and-slash and loot, solo or with friends (Farever, FlyKnight, The Quinfall, Heroes of Hammerwatch II, Crimson Moon). All 12 hits are playable with others.
- **G: no single kind (so only seven real kinds were scored).** The "Artificial Intelligence" tag here groups a zombie horde-defense game, a gang shooter, Plants vs. Zombies Replanted, a lawn-mowing co-op and shelf-sorting sims. It passes the rule but is not one kind of game; it is scored only to keep the rule honest.
- **H: 3D co-op job and building sims.** Run a post office, waterpark or café, or build a plane, with friends (Cat Mail Co. 4,690; Burglin' Gnomes 3,128; Waterpark Simulator 2,788; Aviassembly 2,696). All 10 hits are 3D and playable with others.
- **I: first-person physics crafting and job sims.** Dig, repair, mine, upgrade tools (A Game About Digging A Hole 9,478; Cat Mail Co.; Waterpark Simulator; Cheap Car Repair). It overlaps H.
- **J: horror survival crafting.** Scavenge, build and survive in a dark world (MISERY; DREADMOOR 3,402; Lucid Blocks 3,147). 9 of its 11 hits have a publisher.
- **K: first-person cleaning and tidying sims.** Put away thousands of objects, upgrade tools, often co-op (Moon Sweepers 10,335; Potato Please 4,796; Drag'n Wash 3,861; CRACK 3,386; Dice Hoarder 3,128). The shelf exploded in 2026 (3 releases a quarter to 116) while the rate fell.

## 6. Concept scores A to K

How the concepts were tagged: by how comparable games in the population are tagged. A: Rogue Kingdoms, Match Shot Chimera, Slime Soup, Titanium Court, Dogpile, HUNTDOWN. B: Knight of Nevermore, BROKEN SOUL: Boss Rush, Rubinite, Dinoblade. C: BALL x PIT, Kill the Brickman, Plinbo, Pop! Pachinko, MASSFALL. D-K: the tags that half or more of each kind's hits share, minus judgement tags.

| concept | tags used | play | price |
|---|---|---|---|
| A today's game | Action Roguelike, Roguelite, Roguelike, Puzzle, Match 3, 2D, Side Scroller, Action, Combat, Fantasy, Cartoony, Hand-drawn, Arcade, Procedural Generation, Strategy, Colorful, Singleplayer, Indie | solo | $9.99 |
| B dark boss-fight version | Souls-like, Boss Rush, Dark Fantasy, Gothic, Dark, 2D, Side Scroller, Action, Action Roguelike, Roguelite, Puzzle, Match 3, Combat, Hand-drawn, Fantasy, Singleplayer, Indie | solo | $9.99 |
| C brick breaker with matched blocks | Roguelite, Roguelike, Action Roguelike, Arcade, Physics, Pinball, Puzzle, Match 3, Strategy, Casual, 2D, Fantasy, Score Attack, Cartoony, Procedural Generation, Singleplayer, Indie | solo | $9.99 |
| D live-action interactive film (Cinematic kept: FMV films carry it from launch) | FMV, RPG, Multiple Endings, Visual Novel, Story Rich, Interactive Fiction, Immersive Sim, Cinematic, Dating Sim, Romance, Simulation, Casual, Sexual Content, Adventure, First-Person, Strategy, Singleplayer | solo | $9.99 |
| E survival crafting co-op | Sandbox, Multiplayer, Crafting, Exploration, Co-op, Online Co-Op, Simulation, Adventure, Building, Survival, Base Building, Open World, 3D, First-Person, Singleplayer | with others | $14.99 |
| F online co-op action RPG | RPG, Action RPG, Multiplayer, Action, Adventure, Online Co-Op, Co-op, Fantasy, Open World, Combat, PvE, Hack and Slash, Loot, Dungeon Crawler, Singleplayer | with others | $17.49 |
| G "Artificial Intelligence" mix | Artificial Intelligence, Multiplayer, Singleplayer, Simulation, 3D, Indie, Co-op, Casual, Online Co-Op, First-Person, Organizing, Strategy | with others | $7.49 |
| H 3D co-op job / building sim | Multiplayer, 3D, Crafting, First-Person, Simulation, Management, Co-op, Adventure, Building, Physics, Online Co-Op, Exploration, Casual, Sandbox, Singleplayer | with others | $13.99 |
| I first-person physics crafting sim | Simulation, Physics, Crafting, Sandbox, First-Person, 3D, Management, Multiplayer, Building, Exploration, Mining, Singleplayer | with others | $12.49 |
| J horror survival crafting | Horror, Crafting, Adventure, Exploration, 3D, Building, Survival, First-Person, Sandbox, Survival Horror, Singleplayer | solo | $14.99 |
| K cleaning / tidying sim | First-Person, Cleaning, Simulation, 3D, Casual, Incremental, Organizing, Physics, Indie, Multiplayer, Singleplayer | with others | $7.99 |

What it shows: the tag list each concept was scored with. Prices are the median price of the kind's hits; A to C use $9.99.

**Nearest games.** Similarity = IDF-weighted Jaccard over the concept's tags plus a solo or with-others marker: the shared tags count by how rare they are, divided by all tags of either side. Neighbours are taken only among self-published games, or only among games with a publisher. N = 400 (at a 1.6% base rate, 200 games would hold only about 3 hits); N = 200 and N = 800 are shown to check it.

| concept | publishing | play | 300+ among 400 nearest | 1,000+ among 400 nearest | 3,000+ among 400 nearest | 1,000+ with N=200 / N=800 | model 1,000+ (Chinese off) | model 3,000+ (Chinese off) | 1,000+ among 2026 releases only | similarity of the 400 |
|---|---|---|---|---|---|---|---|---|---|---|
| A | self-published | solo | 13/400 = 3.2% (1.9%-5.5%) | 5/400 = 1.2% (0.5%-2.9%) | 0/400 = 0.0% (0.0%-0.9%) | 1.5% / 1.4% | 0.2% | 0.08% | 3/400 = 0.8% | 0.21-0.37 |
| A | publisher | solo | 52/400 = 13.0% (10.1%-16.7%) | 16/400 = 4.0% (2.5%-6.4%) | 7/400 = 1.8% (0.9%-3.6%) | 4.0% / 4.2% | 0.5% | 0.18% | 4/200 = 2.0% | 0.15-0.34 |
| B | self-published | solo | 18/400 = 4.5% (2.9%-7.0%) | 7/400 = 1.8% (0.9%-3.6%) | 3/400 = 0.8% (0.3%-2.2%) | 3.0% / 1.9% | 0.4% | 0.13% | 9/400 = 2.2% | 0.16-0.35 |
| B | publisher | solo | 54/400 = 13.5% (10.5%-17.2%) | 20/400 = 5.0% (3.3%-7.6%) | 3/400 = 0.8% (0.3%-2.2%) | 5.0% / 4.2% | 0.9% | 0.27% | 6/200 = 3.0% | 0.11-0.33 |
| C | self-published | solo | 12/400 = 3.0% (1.7%-5.2%) | 4/400 = 1.0% (0.4%-2.5%) | 1/400 = 0.2% (0.0%-1.4%) | 0.5% / 1.0% | 0.4% | 0.08% | 3/400 = 0.8% | 0.19-0.46 |
| C | publisher | solo | 52/400 = 13.0% (10.1%-16.7%) | 20/400 = 5.0% (3.3%-7.6%) | 8/400 = 2.0% (1.0%-3.9%) | 5.5% / 4.5% | 0.8% | 0.18% | 7/200 = 3.5% | 0.12-0.31 |
| D | self-published | solo | 57/400 = 14.2% (11.2%-18.0%) | 22/400 = 5.5% (3.7%-8.2%) | 6/400 = 1.5% (0.7%-3.2%) | 9.5% / 3.2% | 3.6% | 0.29% | 11/400 = 2.8% | 0.31-0.83 |
| D | publisher | solo | 46/400 = 11.5% (8.7%-15.0%) | 11/400 = 2.8% (1.5%-4.9%) | 0/400 = 0.0% (0.0%-0.9%) | 4.5% / 2.0% | 7.3% | 0.62% | 4/200 = 2.0% | 0.19-0.64 |
| E | self-published | with others | 43/400 = 10.8% (8.1%-14.2%) | 17/400 = 4.2% (2.7%-6.7%) | 7/400 = 1.8% (0.9%-3.6%) | 6.0% / 4.0% | 2.6% | 0.60% | 17/400 = 4.2% | 0.25-0.73 |
| E | publisher | with others | 81/400 = 20.2% (16.6%-24.5%) | 40/400 = 10.0% (7.4%-13.3%) | 16/400 = 4.0% (2.5%-6.4%) | 11.5% / 7.8% | 5.4% | 1.28% | 24/200 = 12.0% | 0.15-0.66 |
| F | self-published | with others | 30/400 = 7.5% (5.3%-10.5%) | 13/400 = 3.2% (1.9%-5.5%) | 5/400 = 1.2% (0.5%-2.9%) | 4.5% / 3.0% | 4.6% | 2.13% | 14/400 = 3.5% | 0.23-0.54 |
| F | publisher | with others | 68/400 = 17.0% (13.6%-21.0%) | 29/400 = 7.2% (5.1%-10.2%) | 10/400 = 2.5% (1.4%-4.5%) | 6.5% / 5.2% | 9.3% | 4.45% | 14/200 = 7.0% | 0.14-0.51 |
| G | self-published | with others | 35/400 = 8.8% (6.4%-11.9%) | 12/400 = 3.0% (1.7%-5.2%) | 6/400 = 1.5% (0.7%-3.2%) | 2.0% / 3.1% | 1.3% | 0.52% | 11/400 = 2.8% | 0.23-0.59 |
| G | publisher | with others | 68/400 = 17.0% (13.6%-21.0%) | 33/400 = 8.2% (5.9%-11.4%) | 13/400 = 3.2% (1.9%-5.5%) | 7.0% / 5.9% | 2.8% | 1.11% | 13/200 = 6.5% | 0.13-0.49 |
| H | self-published | with others | 51/400 = 12.8% (9.8%-16.4%) | 22/400 = 5.5% (3.7%-8.2%) | 7/400 = 1.8% (0.9%-3.6%) | 6.0% / 4.1% | 3.2% | 0.33% | 18/400 = 4.5% | 0.26-0.54 |
| H | publisher | with others | 83/400 = 20.8% (17.1%-25.0%) | 40/400 = 10.0% (7.4%-13.3%) | 15/400 = 3.8% (2.3%-6.1%) | 13.0% / 7.2% | 6.6% | 0.70% | 24/200 = 12.0% | 0.16-0.48 |
| I | self-published | with others | 38/400 = 9.5% (7.0%-12.8%) | 20/400 = 5.0% (3.3%-7.6%) | 5/400 = 1.2% (0.5%-2.9%) | 5.5% / 3.4% | 2.7% | 0.46% | 15/400 = 3.8% | 0.21-0.45 |
| I | publisher | with others | 79/400 = 19.8% (16.1%-23.9%) | 38/400 = 9.5% (7.0%-12.8%) | 11/400 = 2.8% (1.5%-4.9%) | 12.0% / 7.5% | 5.5% | 0.97% | 22/200 = 11.0% | 0.13-0.45 |
| J | self-published | solo | 21/400 = 5.2% (3.5%-7.9%) | 6/400 = 1.5% (0.7%-3.2%) | 3/400 = 0.8% (0.3%-2.2%) | 0.5% / 1.4% | 0.5% | 0.04% | 7/400 = 1.8% | 0.21-0.48 |
| J | publisher | solo | 63/400 = 15.8% (12.5%-19.6%) | 28/400 = 7.0% (4.9%-9.9%) | 8/400 = 2.0% (1.0%-3.9%) | 10.5% / 6.1% | 1.1% | 0.09% | 19/200 = 9.5% | 0.13-0.41 |
| K | self-published | with others | 48/400 = 12.0% (9.2%-15.6%) | 19/400 = 4.8% (3.1%-7.3%) | 7/400 = 1.8% (0.9%-3.6%) | 5.0% / 3.5% | 3.1% | 0.82% | 15/400 = 3.8% | 0.18-0.50 |
| K | publisher | with others | 56/400 = 14.0% (10.9%-17.7%) | 24/400 = 6.0% (4.1%-8.8%) | 10/400 = 2.5% (1.4%-4.5%) | 6.0% / 4.8% | 6.4% | 1.75% | 14/200 = 7.0% | 0.11-0.44 |


What it shows. Compare each line with its publishing group's base rate: self-published 248 / 21,385 = 1.2% at 1,000 and 68 = 0.32% at 3,000; with a publisher 184 / 4,986 = 3.7% at 1,000 and 50 = 1.0% at 3,000. Self-published, A (1.2%), B (1.8%), C (1.0%) and J (1.5%) sit at the base rate; D and H (5.5%), I (5.0%), K (4.8%) and E (4.2%) sit at three and a half to five times it; F (3.2%) and G (3.0%) at about 2.5 times. With a publisher, E and H (10.0%) and I (9.5%) lead. Among 2026 releases only (base rate self-published 146 of 13,399 = 1.1%, with a publisher 103 of 2,813 = 3.7%), H (18/400 = 4.5%), E (4.2%), I and K (3.8%) and F (3.5%) stay three to four times the base, and A and C stay at 0.8%. D falls to 2.8% there because only about 180 FMV films came out in 2026 and just 75 of its 400 nearest carry the FMV tag; its 50 nearest 2026 games score 7/50 = 14% and its 100 nearest 9/100 = 9%, and self-published FMV games scored 13 of 127 in 2026. B rises among 2026 releases (9/400 = 2.2%), still near the base. With a publisher, D scores lower only because few FMV films have one, so its "publisher" neighbours are weaker look-alikes; D at N = 200 (closer games only) is 9.5%. The similarity of A's, B's and C's neighbours is low (0.11-0.46): no close group of comparable games exists, so their rate is that of action roguelikes and puzzle roguelites in general. Other tag lists for A give 0.2-1.2% self-published and 2.0-4.5% with a publisher: without Puzzle and Match 3, 5/400 and 18/400; led by Puzzle and Match 3, 1/400 and 10/400; eight core tags only, 1/400 and 8/400.

Not like for like: D to K were picked from the top of 9,617 segments, tagged from their own hits and scored on the same games, so their numbers lean high; A to C were not picked that way. The "2026 only" column reduces this: the neighbours are only 2026 releases (400 self-published, 200 with a publisher, since there are only 2,813 published 2026 games).

The 15 nearest games per concept (name, release month, price, first-month reviews; 0 = under 100 reviews today), both versions; full list with tags in `concept_nearest15.csv`:

- **A, self-published:** Rogue Kingdoms (2025-05, $9.99, 0); Slime Survivors (2025-07, $4.99, 0); Slime Guy (2025-08, $4.99, 0); Match Shot Chimera (2025-09, $4.99, 0); Ozric (2025-05, $5.99, 0); Hail of Hexes (2026-10, $7.99, 0); Double Knight (2026-06, $4.99, 0); Deepest Well (2025-11, $4.99, 0); Tail and Chaos (2026-08, $4.99, 0); Seedovia (2025-08, $9.99, 0); Little island (2025-11, $4.99, 0); Super Drift Blade (2025-08, $6.99, 185); Ruina (2025-11, $9.99, 0); Slime Soup (2026-08, $4.99, 0); Bonfire Barrage (2025-06, $4.99, 0)
- **A, publisher:** The Swashbugglers (2026-09, $7.99, 165); Puzzle Quest: Immortal Edition (2025-09, $14.99, 299); Echoes of Forgotten Dreams (2025-08, $4.99, 0); Dogpile (2025-12, $9.99, 320); Super Farming Boy (2025-08, $12.99, 0); Dark Scrolls (2026-06, $9.99, 124); Tower Survivors: Fortress (2026-10, $4.99, 0); Midnight Garden (2025-12, $4.99, 0); Terralora (2025-09, $7.99, 0); Tetrabeasts (2026-06, $9.99, 0); Push & Plunder (2026-01, $9.99, 0); Freeky Faucets Arcade (2025-01, $4.99, 0); Elemental Witches (2026-09, $4.99, 0); Celestial DEUS + Aleatores Palace (2025-09, $6.99, 0); Academy of Magic - A New Beginning (2025-05, $8.99, 0)
- **B, self-published:** BATTLE SHADOW ARENA (2025-06, $4.99, 0); Knight of Nevermore (2025-07, $6.99, 0); Witchtower: Spell Siege (2026-07, $7.99, 0); BROKEN SOUL : Boss Rush (2026-07, $12.99, 0); NARI: Threads of Dawn (2026-10, $6.99, 0); Dream Doctor (2026-05, $6.99, 0); Crimson Covenant (2026-08, $10.99, 0); Minion's Revenge: Take Everything  (2026-11, $4.99, 0); MÖRK BORG Heresy Supreme (2026-05, $19.99, 51); Well Dweller (2026-09, $19.99, 3855); Gravemaw (2026-08, $7.99, 0); Tower Guild: Puzzle Cards (2025-12, $8.99, 0); Yazuke: Destroy The Halloween (2026-10, $4.99, 0); Sepulcra (2026-11, $4.99, 0); Dustless (2026-04, $5.99, 0)
- **B, publisher:** SoulWander (2025-09, $9.99, 0); Echoes of Forgotten Dreams (2025-08, $4.99, 0); Aris Arcanum (2025-10, $14.99, 0); NeverAwake FLASHBACK (2025-12, $9.99, 0); Avatar of the Blood Moon (2025-10, $6.99, 0); 病み菌少女 地雷ちゃん (2026-09, $4.99, 0); Volkolak: The Will of Gods (2025-08, $15.99, 125); Shuttering (2026-02, $7.99, 0); BloodRush: Undying Wish (2025-07, $9.99, 0); Puzzle Quest: Immortal Edition (2025-09, $14.99, 299); Mask of Soul (2026-03, $9.99, 0); Solateria (2026-03, $19.99, 364); Castle of Secrets (2025-05, $9.99, 0); Isernsmith (2026-09, $4.99, 0); The Bearer & The Last Flame (2026-03, $9.99, 0)
- **C, self-published:** MASSFALL (2026-08, $4.99, 0); Peristyle (2026-10, $4.99, 0); Ruina (2025-11, $9.99, 0); Big Ralph's Kitty Pinball (2026-05, $4.99, 0); One More Rule (2026-11, $4.99, 0); Tessera (2026-10, $9.99, 0); Clamor: Bounty Hunter Pinball (2026-09, $7.99, 0); Ballmancy (2026-08, $4.99, 0); PinRogue (2026-07, $7.99, 0); Slime Soup (2026-08, $4.99, 0); Fruitbearer (2026-09, $8.99, 0); Super Cabbage Kabumi (2025-11, $14.99, 21); Runix: Pinball Roguelike (2026-07, $15.99, 0); Witchpop (2026-08, $8.50, 0); Eyehold Blocks (2026-04, $4.99, 0)
- **C, publisher:** Plinko Dungeon (2026-06, $4.99, 0); Pinballers (2025-07, $5.99, 0); Splatchinko (2026-11, $11.89, 0); Tetrabeasts (2026-06, $9.99, 0); Dogpile (2025-12, $9.99, 320); Tower Survivors: Fortress (2026-10, $4.99, 0); Wetrix (2026-08, $9.99, 0); Socks! (2026-03, $4.99, 0); Crystal Clear, Mail's Here (2026-02, $4.99, 0); Cattlieb (2026-07, $14.99, 0); The Swashbugglers (2026-09, $7.99, 165); 2048 - Dungeons (2025-06, $4.99, 0); DungeonRoute (2025-09, $5.99, 0); Myth Survivors (2025-10, $4.99, 0); A Game About Opening A Chest (2026-10, $7.99, 0)
- **D, self-published:** The Heart of Influencer (2025-04, $12.99, 210); Rebooted Fate (2026-02, $14.99, 1994); A Love Letter in Snowfall (2026-07, $9.99, 685); Heartbeat in Thailand (2025-09, $9.99, 1394); SIFU Kidnapped! Adventure in the W (2026-02, $9.99, 1806); 导演，请多多指教 (2025-09, $10.99, 574); 宝贝别怕，有我在 (2026-04, $7.99, 0); Dating 4 Girls (2026-05, $9.99, 1706); Such a guy (2025-10, $12.99, 314); Beauties and the Stranded (2026-06, $15.99, 100); 你的可爱老婆 (2026-06, $14.99, 0); Cucked by My Wife (2026-04, $12.99, 229); Love Begins With Goodbye (2025-08, $15.99, 731); Enjoy Amoy&Sisters (2026-04, $4.99, 967); Love in Summer (2026-06, $9.99, 752)
- **D, publisher:** Love Too Easily 2: Summer Pocha (2025-12, $19.99, 0); 女神氪金系统 (2025-04, $9.99, 221); 不心动才有鬼 (2026-08, $6.99, 1477); 美女，请别影响我成仙 (2025-06, $10.99, 2500); Sorry! I surrounded beauty! (2025-04, $5.99, 216); 主角 (2026-07, $7.99, 1098); Hello Love: 18 Again (2025-01, $19.99, 1090); 咸鱼殿下 / My journey (2025-03, $11.99, 1407); Love Love Mystery Club (2026-01, $19.99, 456); Game Of Fate 3：Clash Of Crowns (2025-12, $16.79, 655); Cellveillance (2025-06, $15.99, 364); The Three Kingdoms: Rebirth (2026-04, $19.99, 2590); Blood Money: Lethal Eden (2026-01, $8.99, 1239); Game of Fate 2: A Century's Promis (2025-01, $15.99, 815); Mr Right Simulator (2026-05, $12.99, 843)
- **E, self-published:** Everest Trail (2026-10, $9.99, 0); EverRail (2026-07, $14.99, 328); Terrafactor (2026-04, $14.99, 0); Island Beekeeper (2026-07, $11.99, 169); Moonshiner Simulator (2026-05, $17.99, 95); Until North Ends (2026-08, $12.99, 0); Skyformer (2025-11, $14.99, 0); Shamania (2025-09, $14.99, 78); StarRupture (2026-01, $19.99, 7792); Tidewrack (2026-08, $9.99, 0); ENDALOR (2026-03, $19.99, 193); Delverium (2026-09, $12.49, 193); IslaNode Rescue Signal (2025-10, $6.99, 0); Notmads (2026-05, $18.99, 0); Horizon Journey (2026-01, $12.99, 0)
- **E, publisher:** The Legacy (2025-10, $14.99, 0); Away From Life (2026-04, $12.99, 139); Yondel (2025-12, $10.99, 0); Tinkerlands (2025-05, $12.99, 1652); Ars Notoria (2025-11, $19.99, 236); MISERY (2025-10, $19.99, 8172); Nested Lands (2026-02, $14.99, 281); Gombo (2026-06, $8.99, 0); RailGods of Hysterra (2025-05, $19.99, 223); Romestead (2026-05, $13.99, 3635); Liv: Nordic Survival (2026-11, $16.79, 0); Alchemy Factory (2025-12, $17.99, 1079); Vampires: Bloodlord Rising (2026-01, $19.99, 1111); Port Town: Survival (2025-02, $6.99, 0); Hauntsville (2025-03, $18.99, 155)
- **F, self-published:** Conquer the Labyrinth (2026-10, $9.99, 0); Stolen Realm Survivors (2026-05, $9.99, 111); Pixel Valkyrie (2026-03, $4.99, 0); ASTERIS (2026-11, $19.99, 129); The Lord of the Rings: War in the  (2026-08, $19.99, 1815); Umigame (2025-11, $14.99, 0); Dungeons & Death (2026-09, $9.99, 0); Dungeons & Donuts (2026-08, $14.99, 0); Crownsink (2026-11, $12.99, 0); FlyKnight Enhanced Edition (2025-01, $5.99, 4830); Ruins of Dawn (2026-08, $7.99, 960); Direlands: Extraction (2026-11, $14.99, 0); Lord of the Grind (2026-10, $6.99, 0); Dragonhold (2025-11, $19.99, 66); Noslrac (2026-04, $11.99, 0)
- **F, publisher:** Sacred 2 Remaster (2025-11, $19.99, 1069); Cinderwake (2026-10, $9.99, 333); Guild of Souls (2026-10, $14.99, 0); MudGate (2025-03, $9.99, 0); Aspectless One (2026-07, $5.99, 0); Turnt Arena: Perks or Perish (2026-02, $4.99, 0); Ashburrow (2026-11, $4.99, 0); Heroes of Hammerwatch II (2025-01, $19.99, 3223); Coridden (2025-01, $19.99, 241); Mimicry Kingdom (2026-10, $5.99, 0); Oceanhorn: Chronos Dungeon (2025-06, $8.99, 0); Savara (2025-05, $19.99, 333); Tower of Kalemonvo (2025-03, $14.99, 262); Tinkerlands (2025-05, $12.99, 1652); Lands of Fury (2026-05, $11.99, 0)
- **G, self-published:** STOREBOT: Tidy Up PC Parts (2026-10, $4.99, 0); Breezy Bakes Simulator (2026-02, $10.99, 57); Brick by Brick: Tidy Up the Small  (2026-10, $7.99, 1024); Cleaning Up The Puzzle Gallery (2026-08, $4.99, 541); Walk-In: Fold It Together (2026-11, $4.99, 0); Armory Keeper (2026-11, $4.99, 189); Mall: Tidy Up Together (2026-08, $4.99, 267); Librarian Together: Manga Tidy Up (2026-10, $4.99, 0); Wand & Order: Tidy up the magic sh (2026-09, $5.99, 576); Megastore: Tidy Up Together (2026-09, $5.99, 478); RDL (2026-01, $4.99, 0); Tichu (2025-11, $4.99, 0); The Storyteller (2025-07, $5.99, 0); Finnish Pub Simulator (2025-03, $9.99, 0); Fish House Simulator (2026-05, $9.99, 0)
- **G, publisher:** Dinerz (2026-10, $7.99, 0); Mart: Tidy Up Together (2026-11, $5.99, 0); Military Base Tidy Up (2026-11, $4.99, 165); Puzzles Are Better Together (2026-11, $4.99, 0); Foodslingers (2025-06, $9.99, 0); Needle In A Haystack (2026-09, $5.99, 237); Totally Safe Moon Project (2026-10, $5.99, 0); SCROLLS: Tidy up the Library of Ol (2026-11, $5.99, 0); Tech Chaos (2026-09, $4.99, 0); Cauldron Chaos: Brew Potions & Tid (2026-10, $7.99, 0); LIBRITOPIA: Librarian Simulator (2025-01, $6.99, 43); Who Invited You? (2026-10, $7.99, 0); Hot Meals Fast Wheels (2026-11, $9.99, 0); THE WALLWAY (2025-05, $9.99, 0); Silver Service: Tidy Up the Grand  (2026-11, $5.99, 159)
- **H, self-published:** Everest Trail (2026-10, $9.99, 0); Vape Store Miami (2026-08, $8.99, 0); Flood With Friends (2026-09, $4.99, 0); FixForce (2026-07, $7.99, 0); Moonshiner Simulator (2026-05, $17.99, 95); Waterpark Simulator (2025-08, $12.99, 2788); Portal Together (2026-01, $4.99, 0); Keep Digging (2025-09, $6.99, 1846); Bakery Cafe Simulator (2025-07, $11.99, 122); Simulo (2025-12, $9.99, 0); Tailor Hotel (2026-11, $7.99, 0); Voxel Eras (2025-07, $14.99, 0); High Voltage (2026-11, $14.99, 0); Beekeeper Simulator (2026-11, $11.99, 0); Fire Pit: Throw Things Into The Fi (2026-06, $7.99, 0)
- **H, publisher:** Dinerz (2026-10, $7.99, 0); Park Ranger Simulator (2026-02, $14.99, 0); Cafe Crew Simulator (2026-06, $9.99, 0); Away From Life (2026-04, $12.99, 139); The Legacy (2025-10, $14.99, 0); Lumber and Plunder (2025-09, $4.99, 0); Hardware Store Simulator (2025-04, $12.99, 0); Alchemy Factory (2025-12, $17.99, 1079); Totally Safe Moon Project (2026-10, $5.99, 0); Rest Area Simulator (2026-04, $9.99, 338); PAO PAO (2026-10, $14.99, 1029); Tinkerlands (2025-05, $12.99, 1652); A Game About Chopping Trees (2026-07, $7.99, 891); Gamble With Your Friends (2026-05, $7.99, 8228); Barfender: CO-OP Bar Simulator (2026-10, $12.99, 338)
- **I, self-published:** Find The Gold (2026-11, $4.99, 0); High Voltage (2026-11, $14.99, 0); Keep Digging (2025-09, $6.99, 1846); Waterpark Simulator (2025-08, $12.99, 2788); Vape Store Miami (2026-08, $8.99, 0); Banker Simulator (2025-09, $11.99, 295); DIG (2026-11, $14.99, 0); Elsewhere (2025-10, $15.99, 45); Slime Lab (2026-01, $19.99, 0); Moonshiner Simulator (2026-05, $17.99, 95); Everest Trail (2026-10, $9.99, 0); The Nugget (2026-11, $14.99, 0); Schema (2026-02, $19.99, 0); Meltopia (2026-05, $6.99, 1099); A Game About Building A Tower (2025-06, $4.99, 0)
- **I, publisher:** Star Ores Inc. (2025-11, $17.99, 203); Lumber and Plunder (2025-09, $4.99, 0); Ore Factory Squad ⛏️ (2026-07, $12.99, 1237); MineMogul (2025-12, $14.99, 1114); Baggage Handler Simulator (2025-08, $4.99, 54); Mini Racer Car Shop Simulator (2025-05, $12.99, 0); A Game About Digging A Hole™ (2025-02, $4.99, 9478); Sunshine Farm (2025-06, $11.99, 0); Solar Expanse - Space Exploration  (2026-04, $17.99, 737); Fuel Harvest Together (2025-04, $13.99, 284); Construction Simulator 4 - Pocket  (2025-11, $14.99, 0); Cafe Crew Simulator (2026-06, $9.99, 0); Park Ranger Simulator (2026-02, $14.99, 0); Mashina (2025-07, $9.99, 81); Cinema Manager Simulator (2026-11, $9.99, 0)
- **J, self-published:** Horrors Glade (2026-09, $9.99, 0); Project Cobalt (2025-08, $10.99, 0); Bad Pig House (2026-11, $4.99, 0); NEVER TURN BACK (2026-11, $5.99, 0); Survival In Space Is Not Guarantee (2025-07, $4.99, 0); Outbreak Island (2025-10, $14.99, 474); Bedtime Nightmare (2026-06, $4.99, 0); Lost in the Fogbound Deadwood (2026-07, $14.99, 0); Hands up (2026-04, $4.99, 0); Alchemy of the Earth (2025-08, $9.99, 0); MAZEBOUND: Hunt, Gather, Run! (2026-05, $9.99, 330); Desolated District (2025-05, $14.99, 0); Category 6 (2026-09, $14.99, 0); Exot (2025-06, $15.99, 0); Collinwood (2025-03, $9.99, 0)
- **J, publisher:** The Legacy (2025-10, $14.99, 0); MoonCraft (2026-08, $4.99, 0); Eternal Levels (2026-08, $10.00, 0); Protocol Nightmare (2026-01, $4.99, 0); Deep Dish Dungeon (2026-10, $14.99, 1021); MISERY (2025-10, $19.99, 8172); 3 Nights of Terror (2026-02, $7.99, 0); Watch Party (2025-04, $4.99, 0); 都市伝説.exe (2026-01, $5.99, 0); Breathedge 2 (2026-08, $19.99, 1638); Gombo (2026-06, $8.99, 0); 25 Days in the DARK (2026-08, $5.99, 0); Hallway Shot (2025-11, $4.99, 0); Star Ores Inc. (2025-11, $17.99, 203); Ars Notoria (2025-11, $19.99, 236)
- **K, self-published:** Marbles: Tidy Up (2026-11, $5.99, 0); Black Friday Janitor: Clean the Wh (2026-09, $5.99, 671); PLACE TO FIT (2026-08, $7.99, 0); STOREBOT: Tidy Up PC Parts (2026-10, $4.99, 0); Walk-In: Fold It Together (2026-11, $4.99, 0); Armory Keeper (2026-11, $4.99, 189); Brick by Brick: Tidy Up the Small  (2026-10, $7.99, 1024); Sort Them Socks (2026-11, $5.99, 0); Balloon Pop 9999 (2026-10, $5.99, 0); Shelved (2026-10, $5.99, 0); Retro Chaos: Together Tidy Up (2026-11, $4.99, 0); Megastore Chaos (2026-09, $4.99, 77); Hypermarket: Sort & Stock (2026-11, $5.99, 0); Firewheels Tidy Up Sort Together (2026-11, $4.99, 0); Tidy Up the Wonderlands of Mirad (2026-11, $6.99, 0)
- **K, publisher:** Magic Mess: Restore Order to the W (2026-08, $4.99, 0); Game Market Mayhem (2026-10, $5.99, 0); Toy Keeper (2026-07, $4.99, 188); Put Your Toys Away Together! (2026-10, $6.99, 136); Sort Them Ducks (2026-08, $5.99, 1374); Sort The Bunnies (2026-10, $4.99, 0); Tidy Tech (2026-10, $5.99, 0); Needle In A Haystack (2026-09, $5.99, 237); Cauldron Chaos: Brew Potions & Tid (2026-10, $7.99, 0); Military Base Tidy Up (2026-11, $4.99, 165); Bunker Tidy Up (2026-09, $4.99, 1055); Leaf Blower Co. (2025-11, $19.99, 117); TCG: Collector’s Mess (2026-10, $4.99, 0); Mart: Tidy Up Together (2026-11, $5.99, 0); A Game About Chopping Trees (2026-07, $7.99, 891)


What it shows: A's, B's and C's nearest self-published games are almost all unknown (0 = under 100 reviews today); D's nearest are FMV films with 200-2,000 reviews each.

### The segments behind A, B and C

| segment | games | hits 300 | hits 1,000 (interval) | hits 3,000 | self-published hits 1,000 | 2025 | 2026 | releases per quarter | biggest game |
|---|---|---|---|---|---|---|---|---|---|
| Action Roguelike | 2012 | 124 | 52 = 2.6% (2.0%-3.4%) | 16 | 30/1680 = 1.8% | 24/756 | 28/1256 | 147 178 190 241 200 274 412 370 | R.E.P.O. 15% |
| Roguelite | 3393 | 232 | 85 = 2.5% (2.0%-3.1%) | 24 | 41/2785 = 1.5% | 42/1150 | 43/2243 | 221 269 309 351 359 450 694 740 | Escape From Duckov 10% |
| Puzzle | 4991 | 194 | 59 = 1.2% (0.9%-1.5%) | 13 | 36/4123 = 0.9% | 25/2046 | 34/2945 | 410 495 526 615 557 565 907 916 | Big Walk 10% |
| Match 3 | 219 | 4 | 1 = 0.5% (0.1%-2.5%) | 0 | 0/178 = 0.0% | 1/93 | 0/126 | 18 24 22 29 23 25 35 43 | POPUCOM 39% |
| Side Scroller | 1018 | 36 | 10 = 1.0% (0.5%-1.8%) | 3 | 4/789 = 0.5% | 4/469 | 6/549 | 88 121 117 143 118 132 153 146 | REPLACED 11% |
| 2D | 11390 | 455 | 140 = 1.2% (1.0%-1.5%) | 33 | 76/9135 = 0.8% | 68/4267 | 72/7123 | 940 977 1084 1266 1236 1493 2248 2146 | Hollow Knight: Silks 28% |
| Puzzle + Roguelite | 242 | 12 | 3 = 1.2% (0.4%-3.6%) | 1 | 1/197 = 0.5% | 3/71 | 0/171 | 10 16 25 20 32 22 54 63 | Nubby's Number Facto 29% |
| 2D + Action Roguelike | 964 | 42 | 13 = 1.4% (0.8%-2.3%) | 6 | 7/801 = 0.9% | 6/349 | 7/615 | 67 84 93 105 87 132 211 185 | BALL x PIT 15% |
| Action Roguelike + [solo] | 1537 | 75 | 26 = 1.7% (1.2%-2.5%) | 7 | 14/1284 = 1.1% | 12/587 | 14/950 | 120 143 146 178 157 209 310 274 | Escape From Duckov 27% |
| Action Roguelike + [self-published] | 1680 | 69 | 30 = 1.8% (1.2%-2.5%) | 6 | 30/1680 = 1.8% | 11/615 | 19/1065 | 115 155 148 197 163 220 357 325 | R.E.P.O. 29% |
| Roguelite + [self-published] | 2785 | 125 | 41 = 1.5% (1.1%-2.0%) | 10 | 41/2785 = 1.5% | 20/891 | 21/1894 | 169 217 237 268 298 370 575 651 | Megabonk 16% |
| Souls-like | 449 | 49 | 21 = 4.7% (3.1%-7.0%) | 6 | 11/360 = 3.1% | 10/210 | 11/239 | 53 51 44 62 74 53 76 36 | Hollow Knight: Silks 75% |
| Dark Fantasy | 1680 | 107 | 41 = 2.4% (1.8%-3.3%) | 13 | 24/1328 = 1.8% | 15/613 | 26/1067 | 138 129 133 213 195 241 309 322 | Queen's Domain 8% |
| Physics | 2539 | 132 | 53 = 2.1% (1.6%-2.7%) | 23 | 33/2128 = 1.6% | 15/889 | 38/1650 | 199 200 224 266 265 320 505 560 | How to Fish 13% |
| Physics + Roguelite | 196 | 9 | 3 = 1.5% (0.5%-4.4%) | 2 | 1/163 = 0.6% | 0/51 | 3/145 | 9 14 17 11 20 24 55 46 | Sir, We Have an Orc  23% |
| Arcade + Roguelite | 727 | 45 | 22 = 3.0% (2.0%-4.5%) | 10 | 10/610 = 1.6% | 8/233 | 14/494 | 37 59 61 76 77 92 159 166 | Megabonk 26% |
| Bullet Heaven | 489 | 40 | 20 = 4.1% (2.7%-6.2%) | 6 | 11/417 = 2.6% | 8/91 | 12/398 | 13 29 25 24 24 68 142 164 | Megabonk 33% |
| Roguelike Deckbuilder | 603 | 44 | 15 = 2.5% (1.5%-4.1%) | 4 | 4/480 = 0.8% | 8/184 | 7/419 | 36 44 53 51 72 74 120 153 | Vampire Crawlers: Th 22% |
| Match 3 + Puzzle | 165 | 3 | 1 = 0.6% (0.1%-3.4%) | 0 | 0/142 = 0.0% | 1/75 | 0/90 | 13 19 18 25 17 14 26 33 | POPUCOM 50% |
| [solo] | 20906 | 934 | 283 = 1.4% (1.2%-1.5%) | 65 | 153/16850 = 0.9% | 123/8355 | 160/12551 | 1787 1983 2079 2506 2374 2700 3838 3639 | Hollow Knight: Silks 14% |
| [with others] | 5465 | 353 | 149 = 2.7% (2.3%-3.2%) | 53 | 95/4535 = 2.1% | 60/1804 | 89/3661 | 364 418 471 551 519 698 1090 1354 | Schedule I 14% |
| [self-published] | 21385 | 761 | 248 = 1.2% (1.0%-1.3%) | 68 | 248/21385 = 1.2% | 102/7986 | 146/13399 | 1695 1895 1967 2429 2363 2717 4077 4242 | Hollow Knight: Silks 14% |
| [publisher] | 4986 | 526 | 184 = 3.7% (3.2%-4.2%) | 50 | 0/0 = 0.0% | 81/2173 | 103/2813 | 456 506 583 628 530 681 851 751 | PEAK 5% |


What it shows: what today's game is made of scores at or below the base rate: Match 3 (1 hit in 219), Puzzle + Roguelite (3 in 242, 0 in 171 games in 2026), Side Scroller 1.0%, 2D + Action Roguelike 1.4%, solo self-published action roguelikes about 1%. Souls-like (4.7%) and Bullet Heaven (4.1%) look good but are carried by few games: Hollow Knight: Silksong holds 75% of Souls-like reviews, and Bullet Heaven fell from 8 of 91 (2025) to 12 of 398 (2026) while its releases per quarter grew from 13 to 164. Pinball has only 76 games (2 hits: BALL x PIT, Fortune Mill); Pinball with roguelike tags, 1 hit (BALL x PIT) in 32. Brick breakers as a kind have one hit, not a track record.

## 7. What decides inside a kind (the 8 kinds D-K)

Hits (1,000+) against the other games of the same kind. Demo, languages and Chinese are today's state, not launch day.

| kind | segment | hits / others | has a publisher | demo | Simplified Chinese | Early Access | playable with others | median price | median languages |
|---|---|---|---|---|---|---|---|---|---|
| D | FMV + Multiple Endings + RPG | 24 / 77 | 21% vs 17% | 21% vs 25% | 100% vs 97% | 0% vs 0% | 0% vs 3% | $9.99 vs $9.99 | 6 vs 5 |
| E | Crafting + Multiplayer + Sandbox | 13 / 71 | 38% vs 21% | 23% vs 32% | 85% vs 68% | 54% vs 58% | 100% vs 100% | $14.99 vs $11.99 | 12 vs 10 |
| F | Action RPG + Multiplayer + RPG | 12 / 92 | 25% vs 16% | 33% vs 28% | 83% vs 58% | 25% vs 41% | 100% vs 100% | $17.49 vs $9.99 | 11 vs 6 |
| G | Artificial Intelligence + Multiplayer + Singleplayer | 10 / 77 | 20% vs 17% | 10% vs 27% | 80% vs 60% | 30% vs 29% | 100% vs 100% | $7.49 vs $7.99 | 16 vs 7 |
| H | 3D + Crafting + Multiplayer | 10 / 78 | 20% vs 9% | 60% vs 31% | 90% vs 59% | 10% vs 47% | 100% vs 100% | $13.99 vs $9.99 | 11 vs 8 |
| I | Crafting + Physics + Simulation | 10 / 79 | 40% vs 18% | 60% vs 41% | 80% vs 57% | 20% vs 30% | 60% vs 30% | $12.49 vs $9.99 | 14 vs 7 |
| J | Crafting + Horror | 11 / 94 | 82% vs 18% | 36% vs 38% | 91% vs 44% | 18% vs 39% | 45% vs 35% | $14.99 vs $8.99 | 11 vs 2 |
| K | Cleaning + First-Person | 13 / 121 | 31% vs 16% | 15% vs 33% | 85% vs 80% | 0% vs 15% | 54% vs 29% | $7.99 vs $5.99 | 15 vs 11 |
| ALL8 | union of the 8 kinds | 83 / 622 | 33% vs 16% | 28% vs 33% | 89% vs 65% | 16% vs 29% | 54% vs 56% | $9.99 vs $9.74 | 11 vs 8 |
| POP | whole population | 432 / 25939 | 43% vs 19% | 36% vs 36% | 87% vs 46% | 17% vs 15% | 34% vs 20% | $12.99 vs $7.99 | 11 vs 3 |


What it shows: inside the same kind, hits have a publisher twice as often (33% vs 16% over the eight kinds), Simplified Chinese far more often (89% vs 65%), more languages (median 11 vs 8), less Early Access (16% vs 29%), and about the same demo share (28% vs 33%). In the whole population, hits have Chinese 87% of the time against 46%. Part of the Chinese gap is hits adding Chinese after launch: `small_hits_job6_lang_patches` has 8 such games, too few to size it (for example, Heroes of Hammerwatch II added Chinese nine months after launch and went from 98 to 411 reviews a month).

**Hours at review** (median per game, then the median across games; only games with sampled reviews): hits 7.7 h (37 of 83 hits have reviews) against others 5.6 h (54 games). Per kind, hits / others: D 4.7 / 3.4 (6 of 24 hits sampled), E 15.8 / 6.5 (8 of 13), F 14.9 / 6.0 (4 of 12), G 7.0 / 6.2, H 8.8 / 8.7, I 8.8 / 6.5, J 4.8 / 7.2, K 6.6 / 6.9. The samples are small: only 37 of the 83 hits and 54 of the 622 other games have reviews in the table.

**What reviews name** (share of reviews with a word from each family; English and Simplified Chinese; the 8 kinds together):

| games | language | vote | reviews | price / worth it | short / length | bugs / performance | friends / co-op | story / acting | fun / satisfying | repetitive / grind | more content / updates |
|---|---|---|---|---|---|---|---|---|---|---|---|
| hits | english | recommend | 1448 | 20% (290) | 6% (82) | 15% (219) | 19% (276) | 13% (194) | 47% (687) | 9% (132) | 18% (256) |
| hits | english | not recommend | 565 | 28% (157) | 8% (43) | 23% (128) | 16% (88) | 18% (103) | 36% (201) | 20% (112) | 22% (124) |
| hits | schinese | recommend | 1280 | 12% (152) | 9% (118) | 13% (162) | 15% (186) | 18% (235) | 34% (439) | 10% (133) | 14% (180) |
| hits | schinese | not recommend | 625 | 14% (89) | 9% (58) | 26% (160) | 10% (60) | 23% (142) | 14% (87) | 15% (94) | 13% (81) |
| others | english | recommend | 1472 | 16% (230) | 5% (71) | 13% (187) | 19% (286) | 4% (62) | 44% (655) | 7% (109) | 13% (196) |
| others | english | not recommend | 422 | 30% (127) | 9% (40) | 24% (101) | 10% (42) | 7% (30) | 33% (138) | 17% (73) | 12% (51) |
| others | schinese | recommend | 920 | 14% (128) | 7% (62) | 11% (98) | 9% (87) | 20% (186) | 29% (271) | 5% (46) | 14% (127) |
| others | schinese | not recommend | 250 | 11% (27) | 6% (15) | 20% (49) | 10% (25) | 14% (34) | 16% (39) | 13% (33) | 11% (27) |


What it shows: hits' not-recommending reviews name bugs or performance (23% English, 26% Chinese), price (28% English) and repetition (20% English) most; their recommending reviews name fun or satisfaction (47% English). Story and acting show up in hits' reviews far more than in the others' (13% vs 4% in recommending English reviews), almost all from the FMV films. Friends and co-op are named in about one recommending English review in five.

**How much a family means what it says**, read by hand: 30 random matches per family, 15 English and 15 Chinese (`word_samples.txt`):

| family | really meant it, of 30 | what the misses were |
|---|---|---|
| bugs / performance | 26 | actors' "performances"; Chinese 优化 used for "improve a design" |
| friends / co-op | 26 | "a gift from a friend", "my friends were crying" |
| fun / satisfying | 29 | a curator's sign-off |
| more content / updates | 24 | "I will update my review", "looking forward to the next game" |
| price / worth it | 17 | in-game money; Chinese 值得一玩 ("worth playing") and in-game cost |
| repetitive / grind | 28 | "if you are bored, it kills time" |
| short / length | 11 (English 8 of 15, Chinese 3 of 15) | Chinese 通关 means "finished it", not "too short"; "in a short time" |
| story / acting | 29 | a sports manager's "player story" |

What it shows: six families are reliable (80-97%). Price is right about half the time and length about a third, so their shares above are too high by that much.

## 8. Traps, and which top segments fail them

| trap | what was checked | top segments that fail |
|---|---|---|
| **Player tags.** Players add tags to games they played; a hit collects tags an unknown game never gets. Hits carry 20 tags 91% of the time, games under 10 reviews 45%. | Tag count put in the model as a control (alone AUC 0.68); the hold-out test rerun on developer-set tags only; picks D-K exclude judgement tags. | 14 of the all-games top 40 hold a tag from the judgement list: 11 Cinematic (listed out of caution; FMV films carry it from launch), 2 Emotional, 1 Atmospheric. The FMV core tags (FMV, Visual Novel, Interactive Fiction, Dating Sim, RPG) are genre tags the developers set; FMV + RPG still ranks 2nd in 2026 on developer-set tags. Crafting, Sandbox, Building, Cleaning and Online Co-Op are developer-set mechanics. "Immersive Sim" on FMV films is how those developers tag them, not a judgement. |
| **Luck among thousands of segments.** About 9,600 segments compared; some look good by chance. | Lower end of the interval, the 5-developer rule, and the 2025 to 2026 test. | All FMV segments pass all three (14-25 developers per segment, 30 for the FMV tag, none fading). Weak in the year test: E, F, H and I lost 42-65% of their rate (E's Crafting + Multiplayer + Sandbox went from 1st to 173rd); Roguelike + publisher + with others went from 2nd to 1,805th; the Bullet Heaven segments are fading. Not testable: G, J and K had 1-2 hits in 2025. |
| **Who makes them.** Games with a publisher hit three times as often. | Self-published rate beside every row; concepts scored both ways. | Every "X + publisher" segment (Atmospheric + Crafting + publisher 17/89, Building + Crafting + publisher 20/114) is a publisher effect: self-published Crafting is 23/1,296 = 1.8%. |
| **The shelf filling up.** | Releases per quarter, the fading flag, lift over each year's base rate. | Cleaning (3 to 116 releases a quarter; 4/16 in 2025, 13/201 in 2026) and Bullet Heaven (13 to 164; 8/91 to 12/398) are fading kinds. FMV releases stay flat (26-56 a quarter). |
| **Reviews are not copies for every audience.** The 75 copies per review comes from 17 games, none of them an FMV film. | Not checkable here. | FMV films are bought and reviewed mostly in Chinese; their copies per review may differ. One Chinese review of an FMV hit asks who bought all the good reviews ("都不知道这么多好评究竟是谁刷的"). Check copies for 2-3 FMV hits before trusting D's numbers in sales. |
| **Today's state, not launch.** | Named, not fixed. | Demo, languages and Chinese are read today; the population is today's store at today's base price (games delisted or repriced since launch are missing). |

## 9. What was not checked or had to be assumed

- Copies per review for FMV films and for co-op sims (assumed about 75, as for the 17 checked games).
- Whether Chinese was there at launch (only 8 language patches are known).
- Review samples: only 37 of the 83 hits in the eight kinds have review text, and hours and words rest on those.
- The pick rule for D-K changed twice after looking (written in section 5); the ranking rule itself did not change.
- The hold-out and model tables in section 4 are typed from the script output, not filled from the CSVs like the other tables.
- The hand-reading of word families was 15 English plus 15 Chinese matches per family, not 30 per language.
- Concept tags A-C are my reading of how comparable games are tagged; three other tag lists for A gave 0.2-1.2% self-published (section 6).
- The model's probabilities for concepts with many strong tags run high (its top tenth over-predicts 12.9% against 8.1%). Use the nearest-games rates.

## Files

Scripts (`scripts/market/`, plain Python with numpy; each runs again from the command line): `common.py` (loader, definitions), `segments.py` (sections 2-3), `holdout.py` (section 4), `odds.py` (scoring tool and model test), `concepts.py` + `concepts.json` (sections 5-6), `inside.py` (section 7), `tables.py` + `RESULT_template.md` (`python tables.py RESULT_template.md` rebuilds this file from the template and the CSVs).

Tables here: `segments_all.csv` (all 9,617 segments, every number), `ranking_all_top40.csv`, `ranking_selfpub_top40.csv`, `bottom15_tags.csv`, `holdout_segments_*.csv`, `model_eval.csv`, `model_coefficients.csv`, `picks_D_to_K.csv`, `concept_scores.csv`, `concept_nearest15.csv`, `inside_flags.csv`, `inside_words.csv`, `word_samples.txt`.
