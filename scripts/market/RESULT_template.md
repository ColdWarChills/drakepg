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

{{rank_all}}

What it shows: 38 of the 40 best segments are the same group of games, Chinese live-action interactive films: 32 carry the FMV tag, and 6 are the same films without it (Cinematic, Immersive Sim, Visual Novel and RPG combinations). The other 2 are crafting games with a publisher. Hits at 3,000 are rare in these segments (1 to 5 each; 4 for the FMV tag): these films sell at 1,000-3,000 reviews, seldom above. 14 rows carry the "player tag" flag, 11 of them because of Cinematic, which is on the judgement list out of caution: FMV films carry it from launch (FMV games with no reviews carry it too).

### Self-published games only, top 40

{{rank_sp}}

What it shows: for self-published games the list is entirely the FMV cluster (37 of 40 carry the FMV tag; the other 3 are the same films without it). Self-published FMV games do as well as published ones (23 of 230 against 9 of 90).

## 3. The worst 15 tags with 300+ games

{{bottom15}}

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

{{model_eval}}

What it shows: predictions and reality agree within about a point in every tenth except the top one at 1,000 (predicted 12.9%, real 8.1%): the model is too sure about its favourites. The strongest model weights at 1,000 (odds multipliers, all games): price $15-19.99 x4.5, Simplified Chinese x3.5, FMV x2.2, Incremental x2.1, Multiplayer x1.9, Cleaning x1.9, Bullet Heaven x1.8, Souls-like x1.6; self-published x0.47; demo x0.84 (`model_coefficients.csv`). Price and Chinese say who makes the game and what hits add later, not levers: a high price marks a bigger game, and hits add Chinese after launch.

**What the model is used for:** concepts are scored with demo on and **Chinese off**, which pushes every concept below the nearest-games rate (A shows 0.2%) (Chinese is today's state, inflated by hits that added it later), as a 2026 release with 20 tags. Its numbers for the concepts below often differ from the nearest-games numbers. Trust the nearest games more: they are real games, and the model is overconfident at the top.

## 5. The kinds the ranking points to (D to K)

**Pick rule.** Walk down the all-games ranking and keep only segments made of developer-set tags: no flag and no judgement tag, since publishing and play mode are scored per concept afterwards. Skip a segment when one game holds over half its reviews, or when more than half of its hits are already hits of a kind picked above. Two earlier versions of this rule were dropped after looking: overlap measured on game sets let the same FMV films through four times, and allowing flags filled the list with "X + publisher" segments.

{{picks}}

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

{{concepts}}

What it shows. Compare each line with its publishing group's base rate: self-published 248 / 21,385 = 1.2% at 1,000 and 68 = 0.32% at 3,000; with a publisher 184 / 4,986 = 3.7% at 1,000 and 50 = 1.0% at 3,000. Self-published, A (1.2%), B (1.8%), C (1.0%) and J (1.5%) sit at the base rate; D and H (5.5%), I (5.0%), K (4.8%) and E (4.2%) sit at three and a half to five times it; F (3.2%) and G (3.0%) at about 2.5 times. With a publisher, E and H (10.0%) and I (9.5%) lead. Among 2026 releases only (base rate self-published 146 of 13,399 = 1.1%, with a publisher 103 of 2,813 = 3.7%), H (18/400 = 4.5%), E (4.2%), I and K (3.8%) and F (3.5%) stay three to four times the base, and A and C stay at 0.8%. D falls to 2.8% there because only about 180 FMV films came out in 2026 and just 75 of its 400 nearest carry the FMV tag; its 50 nearest 2026 games score 7/50 = 14% and its 100 nearest 9/100 = 9%, and self-published FMV games scored 13 of 127 in 2026. B rises among 2026 releases (9/400 = 2.2%), still near the base. With a publisher, D scores lower only because few FMV films have one, so its "publisher" neighbours are weaker look-alikes; D at N = 200 (closer games only) is 9.5%. The similarity of A's, B's and C's neighbours is low (0.11-0.46): no close group of comparable games exists, so their rate is that of action roguelikes and puzzle roguelites in general. Other tag lists for A give 0.2-1.2% self-published and 2.0-4.5% with a publisher: without Puzzle and Match 3, 5/400 and 18/400; led by Puzzle and Match 3, 1/400 and 10/400; eight core tags only, 1/400 and 8/400.

Not like for like: D to K were picked from the top of 9,617 segments, tagged from their own hits and scored on the same games, so their numbers lean high; A to C were not picked that way. The "2026 only" column reduces this: the neighbours are only 2026 releases (400 self-published, 200 with a publisher, since there are only 2,813 published 2026 games).

The 15 nearest games per concept (name, release month, price, first-month reviews; 0 = under 100 reviews today), both versions; full list with tags in `concept_nearest15.csv`:

{{nearest}}

What it shows: A's, B's and C's nearest self-published games are almost all unknown (0 = under 100 reviews today); D's nearest are FMV films with 200-2,000 reviews each.

### The segments behind A, B and C

{{abc_segments}}

What it shows: what today's game is made of scores at or below the base rate: Match 3 (1 hit in 219), Puzzle + Roguelite (3 in 242, 0 in 171 games in 2026), Side Scroller 1.0%, 2D + Action Roguelike 1.4%, solo self-published action roguelikes about 1%. Souls-like (4.7%) and Bullet Heaven (4.1%) look good but are carried by few games: Hollow Knight: Silksong holds 75% of Souls-like reviews, and Bullet Heaven fell from 8 of 91 (2025) to 12 of 398 (2026) while its releases per quarter grew from 13 to 164. Pinball has only 76 games (2 hits: BALL x PIT, Fortune Mill); Pinball with roguelike tags, 1 hit (BALL x PIT) in 32. Brick breakers as a kind have one hit, not a track record.

## 7. What decides inside a kind (the 8 kinds D-K)

Hits (1,000+) against the other games of the same kind. Demo, languages and Chinese are today's state, not launch day.

{{inside_flags}}

What it shows: inside the same kind, hits have a publisher twice as often (33% vs 16% over the eight kinds), Simplified Chinese far more often (89% vs 65%), more languages (median 11 vs 8), less Early Access (16% vs 29%), and about the same demo share (28% vs 33%). In the whole population, hits have Chinese 87% of the time against 46%. Part of the Chinese gap is hits adding Chinese after launch: `small_hits_job6_lang_patches` has 8 such games, too few to size it (for example, Heroes of Hammerwatch II added Chinese nine months after launch and went from 98 to 411 reviews a month).

**Hours at review** (median per game, then the median across games; only games with sampled reviews): hits 7.7 h (37 of 83 hits have reviews) against others 5.6 h (54 games). Per kind, hits / others: D 4.7 / 3.4 (6 of 24 hits sampled), E 15.8 / 6.5 (8 of 13), F 14.9 / 6.0 (4 of 12), G 7.0 / 6.2, H 8.8 / 8.7, I 8.8 / 6.5, J 4.8 / 7.2, K 6.6 / 6.9. The samples are small: only 37 of the 83 hits and 54 of the 622 other games have reviews in the table.

**What reviews name** (share of reviews with a word from each family; English and Simplified Chinese; the 8 kinds together):

{{inside_words}}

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
