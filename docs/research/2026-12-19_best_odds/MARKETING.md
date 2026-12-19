# Marketing officer, round 1: what in reaching buyers separates hits, and which early number predicts one

2026-12-19. Kind of game is left out here on purpose. That ranking arrives in round 2.

**Hit** means 1,000+ Steam reviews in the first 30 days, about 75,000 copies. The 75 copies per review is the study's recount of 17 confirmed games. Do No Harm, checked below, ran at 93.

**Population** means paid games at $4.99-$19.99 released 2025-01-01 to 2026-11-17, so every game has a full 30-day window. Games that started Early Access before 2025 are left out. That leaves 26,257 games, 432 of them hits (1.65%). Source: `small_hits_population`, counted by me.

Each line is tagged:
- **[counted]**: my own count on `game_intel.db`.
- **[study]**: a figure taken from the earlier study's tables, not recounted.
- **[web]**: a dated link.
- **[web, excerpt]**: seen only in a search excerpt or a site that summarises someone else's study.
- **[judgment]**: my reading, not a count.

## 0. Limits of the data (read first)

- **Today's state, not launch state.** The demo, language, Early Access and discount fields in the population show what the store says now.
  - **Demo:** 24 of 56 hit demos in the matched set are no longer up. So "has a demo today" cannot measure the demo, and I do not use it as a lever. [counted, `small_hits_job3_games`]
  - **Languages:** 21 of 123 games with 3,000+ first-month reviews added languages after launch. Today's list flatters hits. [counted, `small_hits_club_a.languages_at_launch_note`]
  - **Discount:** `discount_pct` is today's sale. A launch discount cannot be measured on the population.
- **Self-published flag.** I mark a game self-published when its publisher name matches its developer name. This rule disagrees with the study's hand labels on 17 of 123 Club A games (the 123 with 3,000+ first-month reviews) and 16 of 243 matched games, in both directions. That is a 7-14% error on single games. Totals of thousands are fine; single games are not. [counted]
- **The study's matched "unsold" group** (162 games) is games with under 50 reviews ever. That is the bottom 78% of the market: 20,567 of 26,257 games have under 50. They are not near-misses. 15 of the 162 came out after 2026-11-17, so they are just new. [counted]
- **The study's Next Fest flag** comes from mentions in Steam News. The hits posted a median of 25 news items, the unsold games 6, and 34 unsold games posted none. So a raw "Next Fest yes/no" partly measures who posts news (see 1.4). [counted]
- **The study's "what carried the launch" line** says "Demo/Next Fest" for Nubby's Number Factory, Slotbound and Road to Vostok. Its own festival flag is 0 for all three. I do not use that line. [counted]
- **AI disclosure** exists only for a 2,000-game sample plus games with 300+ reviews, so the "no" group is mostly unchecked. I leave it out.

## 1. Hits against non-hits, on what a team controls

### 1.1 Publisher or self-published

| Group | Hit rate, whole population | $4.99-9.99 | $10-14.99 | $15-19.99 |
|---|---|---|---|---|
| Self-published | 238/21,155 = 1.13% | 0.75% | 1.37% | 4.89% |
| Has a publisher | 194/5,102 = 3.80% | 1.75% | 5.48% | 10.00% |

[counted, `small_hits_population`]

- The publisher gap holds in each of the 20 big kinds I checked (tags with 200+ games). It runs from 2.3x (Co-op) to 7.5x (Deckbuilding). By price band it is 2.0-4.0x. Examples:
  - Roguelite: 1.46% self-published against 7.28% with a publisher.
  - RPG: 1.72% against 5.03%.
  - Co-op: 3.21% against 7.27%.
  
  [counted]
- In a matched cell (price $10+, a demo today, Simplified Chinese), the gap is 2.99% (29/970) against 10.26% (51/497). [counted]
- When a hit happens, it is the same size either way. The median first-month reviews are 1,725 self-published and 1,757 with a publisher. A publisher raises the odds, not the size of a hit. [counted]
- Club A has 73 self-published and 50 with a publisher. Small unknown teams:
  - 23 hit without a publisher.
  - 21 hit with one.
  
  [study's hand labels, `small_hits_club_a`]
- Outside check: of January 2026 Steam releases, 18.7% of games with a separate publisher reached $100k, against 4% of self-published ones. This is Simon Carless's figure, seen via grishakof.com (2026-10-22). [web, excerpt]
- **Who makes these games:** publishers pick games that already look good. Part of the 3.4x is that choice, not the publisher's work. The data cannot split the two. [judgment]

### 1.2 Languages: Simplified Chinese, Korean, Japanese

- **Population, today's lists:**
  - Simplified Chinese: 3.06% (374/12,233) against 0.41% (58/14,024).
  - Chinese + Korean + Japanese: 3.62% against 0.85%.
  - English only: 0.39% (36/9,250).
  - Inside each price band and each kind, Chinese comes out ahead every time, from 4.6x (Survival) to over 20x.
  
  [counted]
- **Rule:** this is a marker more than a lever. Bigger, better-funded teams translate, and hits add languages afterwards (21 of 123, above). [judgment]
- **The lever's real size is the buyers it adds:**
  - In Club A, the median game gets 6.3% of all its Steam reviews in Simplified Chinese. The middle half runs 2.7%-20.6%.
  - 32 of 123 get 20%+ and 18 get 50%+.
  - Games that support Chinese: median 7.85% (110 games). Games that don't: 0.6% (13 games).
  
  [counted, `small_hits_job6_club_a_langs`]
- **Same pattern outside:** across 1,651 indie games, those that support Chinese got a median of 17.5% of reviews in Chinese, against 1.8%. Matched by size and year, 18.3% against 1.9%. Source: Strike Two, striketwo.games/blog/indie-game-localization (2026-09-23). [web, excerpt]
- **Steam users:**
  - Valve's 2024 numbers: Simplified Chinese 33.7% of Steam users by main language, English 33.5%. Source: GameDiscoverCo, 2025-03-25, newsletter.gamediscover.co/p/4-great-graphs-and-1-new-feature. [web]
  - The monthly survey for November 2026: 21.9%. [web, excerpt]
- **Korean and Japanese** are each a median of 1.4% and 0.8% of Club A reviews. They are small. [counted]
- **Reading:** Chinese typically adds about 6-18% more buyers, and for a few games (18 of 123) it is the main market. It is close to a must-have, but it does not make a hit. [judgment from the counts above]

### 1.3 Demo, and how long before launch

- **Had a demo at any time:** hits 56/81 (69%), unsold 83/162 (51%). [counted, study's matched set]
- **Days the demo was out before launch:** median 111.5 for hits against 106.5 for unsold. The spread is the same (hits 60-205 days for the middle half, unsold 40-205). So timing did not separate them. [counted]
- **Demo no longer up today:** 24 of 56 hits against 18 of 83 unsold. When it was taken down is not known. [counted]
- Whole population: not measurable (see section 0).

### 1.4 Steam Next Fest

- **Raw:** hits 37/81 (46%), unsold 28/162 (17%). [counted from the study's flag]
- **Matched by how often the game posts news:**

  | News items posted | Hits at Next Fest | Unsold at Next Fest |
  |---|---|---|
  | 5-14 | 6/18 (33%) | 18/55 (33%) |
  | 15+ | 30/60 (50%) | 8/36 (22%) |

  [counted]
- **Among games that had a demo:** 36/56 (64%) against 28/83 (34%). [counted]
- **Reading:** the gap shrinks once news volume is matched. It vanishes in the middle group but stays in the group that posts 15+ items, where 60 of the 81 hits are. Taking part cannot be separated from how active a team is. [judgment]

### 1.5 Price inside the band

Hit rate climbs with price. Price is the share of games at that price reaching 1,000; "100+" is the share reaching 100 reviews. [counted]

| Price | Hit rate | 100+ reviews |
|---|---|---|
| $4.99 | 19/6,568 = 0.29% | 3.5% |
| $9.99 | 73/4,184 = 1.74% | 11.1% |
| $14.99 | 60/1,865 = 3.22% | 23.2% |
| $19.99 | 107/1,324 = 8.08% | 32.6% |

- **Who makes these games:** bigger games and bigger teams charge more. This does not show that raising a price helps. [judgment]

### 1.6 Early Access

- **Population (Early Access now or tagged):** 1.92% against 1.60%. It is lower at $4.99-9.99 (0.52% against 0.97%) and higher at $15-19.99 (8.18% against 6.27%). [counted]
- **Matched set:** hits 16/81 launched in Early Access, unsold 50/162. [counted]
- **Club A:** 25 of 123 launched in Early Access. [study]
- **Reading:** no steady effect. [judgment]

### 1.7 Launch discount

Not answerable. In the ten rebuilt launches, a launch discount was seen in 3 of 10 (Road to Vostok 25%, Keep on Mining 15%, Orc Problem 10%). There is no unsold group to compare against. [study, `small_hits_job4_summary`]

## 2. The ladder of early signals

A tested threshold is marked **tested**. A benchmark with no hit-or-not check is marked **benchmark**.

| Stage | Number to watch | Value that goes with a hit | Rests on | How sure |
|---|---|---|---|---|
| Store page up, quiet weeks | New wishlists a week, with no event | Quiet-week median 23 a week. Games that later earned $250k-1M ("Gold") ran about 100-700 a week; $1M+ ran 300-3,000 | How To Market A Game 2022 survey, 100+ games, via wishlistlab.io (2026-10-18) [web, excerpt] | Low: survey, benchmark |
| Before launch | Wishlists at launch (balance) | **Not testable as a threshold.** Of 81 matched hits, 34 posted a wishlist milestone in Steam News. Of 162 unsold games, 2 did. The 34 posts are the highest milestone each game posted, not its launch balance (BALL x PIT posted 116k, launched with 250k). I drop 2 junk numbers (Iron Nest "1,000", SHRED A BILLION "7,000", both early posts). Of the other 32, 22 posted 100k+ and the lowest were 25k-30k. Proven non-hits: Parcel Simulator 42k → 855 reviews, Do No Harm 105k → 473, Duskpunk 17k → 76 | Parsed by me from the study's `wishlist_mentions` [counted]. Parcel and Do No Harm checked on the web; Duskpunk is the study's figure, unchecked | Low: posting itself is a hit marker, and wishlists overlap both ways |
| Before launch | Wishlist gain per day | No hit-or-not test. Two that missed: Do No Harm gained 1,431 a day in the month before Next Fest. Parcel Simulator gained 362 a day for 116 days after its demo | Dev post 2025-04-06; How To Market A Game 2025-08-26 [web] | Low, 2 games |
| Before launch (arithmetic) | Wishlists needed at a typical conversion | 1,000 reviews ≈ 75k copies in the month. Hits sell about 53% of the month in week 1, so ≈ 40k in week 1. At GDCo's median 0.10-0.15 week-1 copies per wishlist, that needs **~270k-400k wishlists**. The verified hits instead sold about 1.0-1.6 copies per launch wishlist within 3-5 days: BALL x PIT 300k on 250k, Digging a Hole 220k on 140k, Slotbound 100k on about 100k (counted six weeks before launch). That is about 7-15x the median. So hits are made by sales from outside the wishlist | GameDiscoverCo 2025-10-17, launches with 25k+ wishlists: median 0.15, 0.10 above $10 (newsletter.gamediscover.co/p/the-state-of-steam-wishlist-conversions) [web]; week-1 share [counted, 409 hits]; ratios [web figures, my arithmetic] | Medium. GDCo says single games swing 10-20x |
| Demo out | Median demo playtime | Demos of games that later earned $250k-1M: 38 min median; $1M+: 65 min; all demos: 14 min. Do No Harm had 52 min and still missed | How To Market A Game 2022, 130 demos, via manalens.dev [web, excerpt]; Do No Harm, dev's Reddit post 2025-04-06 [web] | Low |
| Demo out | Share of demo players who wishlist | Median 19.3% (June 2026). Not linked to hits | How To Market A Game 2026-06-30, survey [web, excerpt] | Low, benchmark |
| Next Fest | Wishlists gained during the fest | Median fest game earned 806 (Feb 2026 survey) or ~200 (GameDiscoverCo, every demo). The 2026 survey's top 5% earned 13.5k+. Wishlists brought in predict wishlists earned (rank correlation 0.825) | How To Market A Game Feb 2026 survey, 174-182 games; GameDiscoverCo [web, excerpt] | Medium as a benchmark |
| Next Fest | Placement among the top gainers | 4 of 4 of June 2026's top-10 wishlist gainers that came out in our price band hit 1,000+: Iron Nest 12,813, ReStory 8,606, Bombanana 3,071, Empulse 1,457. October 2026's top demo by peak players (Probably Stolen, 39,811 at once) reached 40,234. Against that: 3 of the 4 had a publisher or known studio (tinyBuild, TARK, 1047 Games). The other 6 of the top 10 are not in the population and I did not check why. Do No Harm was a top-50 demo and missed | Gainers list from sakujodata.com 2026-06-24 (estimates) and playrecon.com [web, excerpt]; reviews [counted] | **Low**: 5 games, mostly with publishers |
| Launch, day 1 | Reviews on release day | For 9 hits, release day was a median 5.7% of the month (0.6% to 9.6%). At 1,000 that is about 60 reviews on day 1 | `small_hits_job4_daily_reviews`, day 0 only [counted] | Low, n=9, hits only |
| **Launch, week 1** | **Reviews in the first 7 days** | **Under 300: 2 hits of ~25,200 games. 300-399: 5.4% (11/203). 400-499: 16% (20/126). 500-599: 32% (23/71). 600-799: 80% (86/107). 800-999: 97% (67/69).** A hit's week 1 is a median 53% of its month (middle half 44%-66%) | 26,003 games with weekly review history, 409 hits [counted, `hist_raw_json`]. The first weekly count matches the daily count of days 0-6 within 3% for 9 of the 10 rebuilt launches. Sineus is the exception: 749 against 529 | **High.** But week 1 is part of the month, so above ~1,000 it is arithmetic. The useful part is the 300-800 band. **tested** |
| Launch, 2 weeks | Reviews in the first 14 days | 500-699: 6% hit. 700-999: 64%. Under 500: 0 of 3,055 | Same source [counted] | High, partly arithmetic |
| Followers | Steam followers at launch | Not measured. 0 of 243 found (SteamDB blocked the crawler). As a stand-in for wishlists, about 500 followers ≈ 4,800 wishlists | Study [counted 0/243]; immutable.com 2026-08-23 [web, excerpt] | Not available |

**Main point [judgment]:** before launch, nothing in this data separates hits cleanly. Wishlists overlap both ways (42k and 105k missed, 100k-140k hit). The decision comes in launch week, and 600+ reviews in 7 days is the line.

The verified hits sold far more copies than they had wishlists within days, so the sales came from outside the wishlist, mostly through creators. The only early number with a hit-or-not check is rank at Next Fest, and it rests on 5 games.

## 3. Where buyers came from: the ten rebuilt launches

**Source:** `small_hits_job4_*`. Language = share of first-month reviews written in that language. Videos = the top 10 YouTube videos by views today, so many came after launch, and it is YouTube only. Bilibili failed with HTTP 412 for all ten, so Chinese channels are invisible.

| Game | Price, team | Lead review languages, month 1 | Biggest videos (views today) |
|---|---|---|---|
| Nubby's Number Factory | $4.99, solo | English 96.5% | Northernlion has 4 of the top 6 (463k, 372k, 305k, 219k); Slimecicle 384k; Aliensrock 364k. Week 1 had only 302 reviews, month 4,007: the one clear late climber |
| Keep on Mining! | $4.99, solo | English 42%, French 12%, Russian 11%, Korean 10% | ImCade 453k, Tewbre 424k, ViteC 414k, MOREQUIS 387k; a Brazilian channel 338k |
| Sir, We Have an Orc Problem | $9.99, 2 people | English 66.5%, Russian 7.4% | AdditionalStupidity 630k, Skoottie 607k, a Russian channel 553k, Dex 502k, ImCade 490k |
| Zombies Aren't Real | $9.99, solo | English 84% | The developer's own channel JoGameDev: 3 videos, 2.67M together; BaronVonGames 708k + 639k; Spiffing Brit 494k |
| Slotbound | $9.99, solo | **Simplified Chinese 56%**, English 21%, Korean 9% | Gohjoe 956k; Dabble has 4 videos in the top 6, 842k together. The Chinese source is not visible (no Bilibili) |
| IRON NEST | $19.99, 2 people | English 59%, Russian 12.7%, Chinese 12.2% | sleepyslorgs 2.0M; Russian and Spanish channels 436k / 307k. Was #2 wishlist gainer at June 2026 Next Fest |
| Road to Vostok | $19.99, solo | English 73%, Russian 8% | EXP 376k, Vernz 291k, DrDisRespect 258k (stream). Demo up since 2022 |
| Rubinite | $19.99, 4 people | English 37%, Traditional Chinese 20%, Simplified Chinese 15% | Japanese VTuber (hololive) stream 76k; a Taiwanese streamer 47k; boss-run channels |
| Vital Shell (1,112 reviews) | $5.99, solo | English 94% | ambiguousamphibian 54k, Dunk Tank 45k, Vinesauce 27k, Gohjoe 24k |
| Sineus Arena Survivors (754, not a hit) | $10.99, solo | English 42.5%, Russian 37.5% | Russian Dizoff 80k; Vietnamese streamers |

[counted from the study's tables]

**Reading [judgment]:**
- Each $5-10 solo hit traces to 3-6 English YouTube creators with 300k-1M views per video. Russian channels show up in the top 10 for 4 of 10, Chinese and Japanese for 1 (Rubinite). Bilibili is invisible here.
- The same creators come back across hits: ImCade (two games), Gohjoe (two). That gives a short, findable list for a given kind of game.
- Slotbound and Zombies Aren't Real both peak on 2026-11-24. That is not a store-wide sale: the Autumn Sale ran Oct 1-8 (Steamworks calendar, partner.steamgames.com/doc/marketing/upcoming_events) [web]. The Auto-Battler RPG Fest ran Nov 16-23 and Steam Awards nominations opened Nov 23 [web, excerpt]. The cause is not known.

## 4. What an unknown team can reach alone, and with a publisher

**Alone:**
- A self-published game reaches 1,000 reviews 1.13% of the time overall: 0.75% at $4.99-9.99, 1.37% at $10-14.99, 4.89% at $15-19.99. [counted]
- That group also includes known studios that self-publish. Small unknown teams make up 23 of the 73 self-published Club A hits (32%). [study's hand labels]
- So for an unknown team, the rate is probably **about 0.4-0.8% overall and about 2-3% at $15-19.99**. [judgment]
- In two years, 23 small unknown self-published teams reached 3,000+ (about one a month), and 238 self-published games reached 1,000+. [counted / study]

**With a publisher:**
- 3.80% overall: 1.75% / 5.48% / 10.00% by price band. That is 2.3-4x self-published in every band and in every kind checked. [counted]
- Small unknown teams with a publisher: 21 games at 3,000+, about as many as without one. [study]

**"The same game with a publisher" cannot be measured,** because publishers choose. The 3-4x is the upper limit of the publisher effect. The true effect is smaller by an unknown amount. When a hit happens, its size does not differ (1,725 against 1,757 median reviews). [judgment + counted]

**Outside check:**
- Do No Harm self-published outside China, with a China-only publisher. It had 105k wishlists, was a top-50 Next Fest demo with a 52-min demo median, sold 44k copies in month 1, and got 473 reviews. Source: dev post, reddit.com/r/gamedev 2025-04-06; GameDiscoverCo 2025-04-22. [web]
- Parcel Simulator was solo and self-published: 42k wishlists, 50k copies in 2 weeks, 855 reviews. Source: howtomarketagame.com 2025-08-26. [web]
- Both sold well and both missed 1,000. [judgment]

## 5. Wishlist figures I checked

| Game | Launch wishlists | First-month reviews | Check |
|---|---|---|---|
| Parcel Simulator | 42,000 | 855 | How To Market A Game, 2025-08-26 [web] |
| Do No Harm | 105,000 | 473 | dev post 2025-04-06 + GameDiscoverCo 2025-04-22 [web] |
| BALL x PIT | 250,000 | 10,507 | Devolver via GamesIndustry.biz, 2025-12-16 [web] |
| A Game About Digging A Hole | 140,000 | 9,478 | rokaplay via GamesMarkt, 2025-02-13 [web]. It sold 220k in 5 days (the study said 250k in week 1) |
| Slotbound | 100,000+ (reached by end of September, six weeks before launch) | 3,592 | dev disclosure via ohmygame.ai, 2026-11-17 [web, excerpt] |

The other 10 wishlist figures in `small_hits_job6_copies_wishlists` are the study's figures and I did not check them.

## 6. What the study had wrong or overstated

1. **Next Fest 46% against 17%:** the gap shrinks when news volume is matched. It is 33% against 33% in the middle group and 50% against 22% in the busiest.
2. **The unsold group** is games under 50 reviews, and 15 of them were too new to count.
3. **Its language comparison** uses today's store lists.
4. **Its "what carried the launch" labels** contradict its own festival flags.

The sums of its hit and unsold groups match my recount. I only searched its summary page for these topics and did not read all of it.

## 7. Not in the skills

- `mobile-market-benchmarks` has only mega-hits on Steam (R.E.P.O., PEAK, Schedule I). Nothing at the 1,000-review level. Not in its benchmark set.
- `game-concept-market-check` is for round 2, once a kind of game is named.

## Round 2: verdict per candidate

Counted with the analyst's loader (`scripts/market/common.py`, self-published = no publisher or a shared name, 21,385 games, 248 hits). Scripts: `r2.py`, `r2b.py`, `r2c.py` in my scratchpad. "Hit" = 1,000+ reviews in the first 30 days. Sources: **[count]** = mine on the database, **[study]** = a database table someone else filled, **[web]** = link and date, **[judgment]** = mine, marked.

### R2.0 Recount against CANDIDATES.md

- **All eleven headline counts match exactly [count]:** 5/655, 4/400, 31/1,391, 16/344, 16/396, 27/672, 33/638, 13/186, 23/230, 3/61, 248/21,385.
- **The kinds overlap, so they are not seven separate bets [count]:**
  - cleaning and 3D + incremental share 6 hits (of 13 and 16);
  - first-person co-op (5) and co-op + first-person (5b) share 24;
  - 3D + incremental and 5 share 3;
  - 8 of the 13 cleaning hits are also tagged Incremental.
- **"Self-published" still includes outside publisher names [count]:** 44 of the 248 hits list a publisher that is not among their developers. Per kind: 6 of 31 incremental, 3 of 16 3D + incremental, 2 of 16 action roguelike with others, 6 of 27 first-person co-op, 2 of 13 cleaning, 5 of 23 films. One example is Cat Mail Co. with Gamersky Games ([Gamalytic page](https://gamalytic.com/game/4380490)).
- **CANDIDATES.md quotes my round-1 publisher split differently.** It gives "249 of 6,328 against 183 of 20,043"; mine was 238/21,155 against 194/5,102. The analyst used his own publisher rule. The direction is the same and nothing below depends on it.

### R2.1 Hit rate by price band, and the trend (self-published)

| # | Kind | All | $4.99-9.99 | $10-14.99 | $15-19.99 | 2025 | 2026 | Q2+Q3 2026 |
|---|---|---|---|---|---|---|---|---|
| 1 | Today's game: 2D action roguelike, alone | 5/655 0.8% | 3/568 0.5% | 2/75 2.7% | 0/12 | 2/228 | 3/427 0.7% | 2/231 0.9% (0.2-3.1) |
| 2 | Brick breaker, 400 nearest | 4/400 1.0% | 3/341 0.9% | 0/51 | 1/8 | 2/116 | 2/284 0.7% | 1/152 0.7% (0.1-3.6) |
| 3 | Incremental, alone | 31/1,391 2.2% | 27/1,292 2.1% | 3/78 3.8% | 1/21 | 7/321 | 24/1,070 2.2% | 11/538 2.0% (1.1-3.6) |
| 3b | 3D + incremental | 16/344 4.7% | 14/317 4.4% | 1/22 | 1/5 | 2/63 | 14/281 5.0% | 4/118 3.4% (1.3-8.4) |
| 4 | Action roguelike with others | 16/396 4.0% | 8/310 2.6% | 3/65 4.6% | 5/21 23.8% | 6/140 | 10/256 3.9% | 6/138 4.3% (2.0-9.2) |
| 5 | First-person + online co-op | 27/672 4.0% | 17/535 3.2% | 3/95 3.2% | 7/42 16.7% | 10/208 | 17/464 3.7% | 7/209 3.3% (1.6-6.8) |
| 5b | Co-op + first-person | 33/638 5.2% | 18/499 3.6% | 4/97 4.1% | 11/42 26.2% | 13/199 | 20/439 4.6% | 9/190 4.7% (2.5-8.8) |
| 6 | Cleaning | 13/186 7.0% | 11/166 6.6% | 2/18 11.1% | 0/2 | 3/12 | 10/174 5.7% | 4/68 5.9% (2.3-14.2) |
| 7 | Films (FMV) | 23/230 10.0% | 16/150 10.7% | 5/64 7.8% | 2/16 12.5% | 10/103 | 13/127 10.2% | 8/68 11.8% (6.1-21.5) |
| 7b | Films without Simplified Chinese | 3/61 4.9% | 2/48 | 0/8 | 1/5 | 0/21 | 3/40 | 2/22 |
| all | All self-published | 248/21,385 1.2% | 128/16,448 0.8% | 50/3,511 1.4% | 70/1,426 4.9% | 102/7,986 | 146/13,399 1.1% | 86/6,794 1.3% (1.0-1.6) |

**[count]**, Wilson intervals in brackets.

- **The newest quarter (2026-10-01 to 11-17) [count]:** cleaning 6/102 = 5.9% (2.7-12.2), 3D + incremental 9/140 = 6.4% (3.4-11.8). Moon Sweepers, Potato Please and Playrooms landed here.
- **Kinds 3b, 4, 5, 5b and 6 cannot be told apart on this table.** In the last two quarters their intervals overlap: 1.3-8.4, 2.0-9.2, 1.6-6.8, 2.5-8.8 and 2.3-14.2. Only films (6.1-21.5) sit clearly above. Kinds 1 and 2 sit clearly below, with no real difference from all self-published games.
- **Cleaning has come down.** It went from 3/12 in 2025 to 10/174 in 2026, so its pooled 7.0% is partly the 2025 games.
- **The $15-19.99 band in kinds 4, 5 and 5b is not a price lever.**
  - It shows who makes those games. Its hits in 4 and 5 include Crimson Moon (ProbablyMonsters, a funded multi-team company, [probablymonsters.com](https://www.probablymonsters.com/en)), LORT (11 ex-Fortnite staff, [Digital Trends 2025-05-27](https://www.digitaltrends.com/gaming/big-distraction-studio-announcement-lort)) and StarRupture (Creepy Jar, makers of Green Hell).
  - Kind 4's other $15+ hits: Sephiria (Team Horay, Dungreed 2018), Neon Abyss 2 (a sequel) and Chained Beasts (unchecked).
  - Kind 5's $15+ hits also include We Were Here Tomorrow and Carnival Hunt (with Crytivo).

### R2.2 How the hits opened (week 1 from the weekly review history)

| # | Kind | Hits with week 1 known | Week 1 under 300 | 300-799 | 800-999 | 1,000+ | Median share of the month in week 1 | All games of the kind with week 1 at 300-799 that became hits |
|---|---|---|---|---|---|---|---|---|
| 1 | Today's game | 5/5 | 0 | 1 | 2 | 2 | 54% | 1/7 |
| 2 | Brick breaker | 4/4 | 0 | 2 | 0 | 2 | 47% | 2/4 |
| 3 | Incremental | 31/31 | 1 | 13 | 3 | 14 | 48% | 13/48 |
| 3b | 3D + incremental | 16/16 | 1 | 6 | 1 | 8 | 41% | 6/8 |
| 4 | Action roguelike with others | 16/16 | 0 | 7 | 2 | 7 | 54% | 7/13 |
| 5 | First-person + online co-op | 27/27 | 0 | 8 | 5 | 14 | 44% | 8/24 |
| 5b | Co-op + first-person | 33/33 | 0 | 9 | 4 | 20 | 44% | 9/25 |
| 6 | Cleaning | 13/13 | 1 | 3 | 2 | 7 | 41% | 3/7 |
| 7 | Films | 23/23 | 0 | 2 | 4 | 17 | **74%** | **2/27** |
| all | All self-published | 248/248 | 1 | 87 | 39 | 121 | 56% | 87/318 (27%) |

**[count]**. Week 1 is the first weekly rollup, kept only if it starts within 3 days of release. The one hit opening under 300 is Leaf it Alone, in 3, 3b and 6.

- **Films open or never get there.** Week 1 is three quarters of a film hit's month, and only 2 of 27 films that opened at 300-799 reached 1,000.
- **Cleaning and 3D + incremental keep growing after launch.** Week 1 is about 41% of the month. 3D + incremental games that opened at 300-799 became hits 6 times in 8.
- **The early number: 300-799 is the band that decides.** Almost every game at 800+ in week 1 becomes a hit (160 of 161 self-published) [count], so 800+ mostly restates the result.

### R2.3 Review languages of the hits

Two tables, neither complete:

- **The full count of all reviews** (`small_hits_job6_club_a_langs`) gives English and Simplified Chinese only and covers 68 of the 248 hits.
- **The negative-review sample** (`small_hits_job5_neg_reviews`, about 100 reviews a game) is the only Russian source and covers 109 of the 248 hits.
  - It is not the review share. On the games both tables cover, it shows Chinese about twice as high: 11.0% against 5.7% on 68 hits [count]. The sample has no per-language quota. My guess at the cause is that Chinese-language buyers leave a larger share of the negative reviews [judgment].
  - Read its Russian column as a marker whose bias is not known.

| # | Kind | Full count: hits covered | Chinese | English | Negative sample: hits covered | Russian | Chinese | English |
|---|---|---|---|---|---|---|---|---|
| 1 | Today's game | 2/5 | 18.8% | 40.2% | 2/5 | 11.6% | 24.6% | 35.1% |
| 3 | Incremental | 7/31 | 3.8% | 48.7% | 11/31 | 6.0% | 15.0% | 55.0% |
| 3b | 3D + incremental | 7/16 | 2.9% | 51.2% | 7/16 | 6.0% | 11.0% | 54.0% |
| 4 | Action roguelike with others | 3/16 | 4.5% | 44.0% | 7/16 | 20.0% | 4.0% | 56.7% |
| 5 | First-person co-op | 10/27 | 4.8% | 47.2% | 14/27 | 17.7% | 6.8% | 48.8% |
| 6 | Cleaning | 5/13 | 2.7% | 53.2% | 6/13 | 8.1% | 4.1% | 64.4% |
| 7 | Films | 4/23 | **88.1%** | 4.5% | 10/23 | 1.3% | 78.7% | 6.0% |

**[study]** tables, medians **[count]**.

- **Players by country** for two co-op hits **[web, estimates]**:
  - YAPYAP: US 23.4%, Russia 13.3%, China 9.6% ([Gamalytic](https://gamalytic.com/game/3834090), read 2026-12-19);
  - Cat Mail Co.: US 23.6%, Russia 12.3%, Germany 8.3% ([Gamalytic](https://gamalytic.com/game/4380490)).
- **Steam's review API was blocked from this machine**, so I could not take a full Russian count.

**What it means for reaching buyers:**

- The co-op and cleaning hits are English-first, with Russian as the second market. Russian is clearest in the action roguelike and first-person co-op kinds.
- Chinese is a small share there: 3-5% of all reviews.
- Films are a Chinese-buyer market: 88% Chinese, 4.5% English.

### R2.4 Who made the hits: the rate a first-time unknown team sees

The population starts in 2025, so the count "no other game in the population" passes old studios as new: Team Horay (Dungreed 2018), Thunder Lotus, Creepy Jar. I therefore checked the top 10 hits of 3b, 4, 5 and 6 by hand, plus the top 10 films. I used the Club A table where it covers and the web for the rest.

Classes:

- **A = first Steam release, no known name behind it, and no team record of shipping at another studio.**
- **E = first Steam release, but by people who shipped games at another studio.** This one rule covers RV There Yet? (ex-Coffee Stain), LORT (ex-Fortnite) and Potato Please (5 years of mobile idle games).
- **B = earlier small releases, no earlier hit, no known name.**
- **C = earlier hit, known name or funded company.**

**Cleaning, top 10:**

| Hit | Class | Why | Source |
|---|---|---|---|
| Moon Sweepers | A | 2 people, nothing earlier on Steam | Club A |
| Potato Please | E | Studio's first game; its co-founder spent 5 years on mobile idle games | [beratsahin.com](https://beratsahin.com/), 2026-11 |
| Drag'n Wash | A | Nothing earlier on Steam, 6 credited | Club A |
| CRACK | A | Solo developer | Club A |
| Dice Hoarder | A | Nothing earlier on Steam | Club A |
| Supermarket Chaos | A | BunnyHop's first; its only other game, Brick Buddies, came out 2026-11-08, after it | [count], [indielist](https://indielist.games/studios/bunnyhop) |
| Spilled! | A | Solo developer's first commercial release; Kickstarter €31.6k; 20k Twitter followers; 65k wishlists | [Steam page](https://store.steampowered.com/app/2240080), [press kit](https://impress.games/press-kit/lente/spilled) |
| Playrooms | B | Two-person studio with other games | [twopixels.games](https://twopixels.games/), population |
| Whisper of the House | B | GD Studio, earlier games since 2018 | [VGI](https://app.sensortower.com/vgi/developer/24574/gd-studio) |
| Sludgineers | C | Veterans with 36 titles; Gamersky as co-publisher | [funk.games](https://funk.games/) |

Result: **6 A, 1 E, 2 B, 1 C.** The other 3 cleaning hits are unchecked.

**3D + incremental, top 10:**

| Hit | Class | Why | Source |
|---|---|---|---|
| Moon Sweepers | A | As above | Club A |
| Potato Please | E | As above | [beratsahin.com](https://beratsahin.com/) |
| CRACK | A | As above | Club A |
| Supermarket Chaos | A | As above | [indielist](https://indielist.games/studios/bunnyhop) |
| Bills Must Be Paid | B | Earlier game with 30 reviews | Club A |
| Deskrawl | B | Earlier game with 89 reviews; outside publisher name | Club A |
| How They Built the Pyramids | B | Pattez's earlier party game | [pattezgames.com](https://www.pattezgames.com/), 2026-10-30 |
| Can 'Em All | C | YouTuber with about 641k subscribers | Club A |
| Berry Bury Berry | C | Earlier hit with 1,457 reviews | Club A |
| BitCraft Online | C | Clockwork Labs, $22M Series A, 16+ staff | [VentureBeat 2022-06-16](https://venturebeat.com/games/clockwork-labs-raises-22m-for-community-sandbox-mmorpg-bitcraft) |

Result: **3 A, 1 E, 3 B, 3 C.** Six unchecked.

**First-person + online co-op, top 10:**

| Hit | Class | Why | Source |
|---|---|---|---|
| FlyKnight | A | Solo developer, nothing earlier on Steam | Club A |
| CRACK | A | As above | Club A |
| The Headliners | A | 2 people, nothing earlier on Steam | Club A |
| Cat Mail Co. | B | Earlier games with 137 and 3 reviews; outside publisher name | Club A |
| How to Fish | C | Landfall invested | [Science Park Skövde 2026-09-03](https://scienceparkskovde.se/en/articles/dazed-games-hits-one-million-copies-sold-just-two-days/) |
| RV There Yet? | E | First game, by ex-Coffee Stain founders and veterans | Club A, [GI.biz 2025-10-27](https://www.gamesindustry.biz/surprise-steam-co-op-hit-rv-there-yet-sells-13-million) |
| R.E.P.O. | C | Voidigo, 3,836 reviews | Club A |
| StarRupture | C | Creepy Jar, Green Hell | Club A |
| YAPYAP | C | BAPBAP, 6,050 reviews | Club A |
| MIMESIS | C | KRAFTON's ReLU | Club A |

Result: **3 A, 1 E, 1 B, 5 C.** Of the other 17:

- Escape from Playtime is by Mob Entertainment (Poppy Playtime) ([mobentertainment.com 2026-08-25](https://www.mobentertainment.com/news/mob-entertainment-announces-escape-from-playtime-a-new-co-op-game-set-in-the-poppy-playtime-universe));
- Escape Simulator 2 and We Were Here Tomorrow carry series names, so the makers have earlier games [judgment from the names];
- How They Built the Pyramids is B;
- 13 are unchecked.

**Co-op + first-person (5b) [study, Club A covers its first-time rows]:** 6 A: Schedule I (solo, nothing earlier), Moon Sweepers, FlyKnight, CRACK, The Headliners, Burglin' Gnomes (solo, nothing earlier). That gives 6/638 = 0.9% (0.4-2.0), not checked further.

**Action roguelike with others, top 10:** **0 A, 1 E, 8 C, 1 unchecked.**

| Hit | Why | Source |
|---|---|---|
| R.E.P.O. | Earlier hit | Club A |
| Megabonk | Earlier hits | Club A |
| YAPYAP | Earlier hit | Club A |
| Crimson Moon | ProbablyMonsters | [probablymonsters.com](https://www.probablymonsters.com/en) |
| LORT (E) | First game, by 10-11 ex-AAA staff led by Fortnite's former lead producer | [Digital Trends](https://www.digitaltrends.com/gaming/big-distraction-studio-announcement-lort) |
| Killer Bean | Jeff Lew's 1996 animation | [RPS 2023-08-19](https://www.rockpapershotgun.com/90s-internet-animation-killer-bean-is-getting-a-video-game-and-it-looks-like-procedural-just-cause) |
| 33 Immortals | Thunder Lotus | [judgment: known studio] |
| Fell & Sell (unchecked) | Only an outside publisher name, not checked further | Population |
| Sephiria | Team Horay, Dungreed a 2018 hit | [gamescom profile](https://www.gamescom.global/en/exhibitor/team-horay-co-ltd) |
| Zombieville USA 3D | Mika Mobile, a known mobile series | [judgment from the name] |

Of the other 6:

- Neon Abyss 2 is a sequel;
- Whisper Mountain Outbreak is by Toge Productions, the Coffee Talk publisher [judgment: known name];
- Chained Beasts, Pratfall, Vital Shell and Sineus Arena Survivors are unchecked.

**Films, top 10:** **0 A confirmed.**

| Hit | Why | Source |
|---|---|---|
| Road to Empress I and II | New One Studio, which made Invisible Guardian (2019, 1.4M+ sold) | [36kr 2026-12-11](http://36kr.com/p/3968550240334336) |
| Love is All Around 2 | intiny, which made the 2023 hit 完蛋 | 36kr |
| Mandate of Heaven | Muyan Studio, earlier Vanity Fair 2024 | [fmvdb](https://fmvdb.com/studios/muyan-studio) |
| Re2 I Rise Alone | A sequel; co-published by 一相逢, whose CEO published 完蛋 | [lmtw 2026-11-17](https://lmtw.com/mzw/content/detail/id/260155) |
| SubZero | Published by 一相逢 | fmvdb |
| Revenge on gold diggers | Made with a Hong Kong film director and a film crew | [Steam page](https://store.steampowered.com/app/3350200) |
| Shao Song I | 猫眼娱乐, a large film company | [judgment from the name] |
| Road Rash | Electronic Arts | |
| Rebooted Fate | 山与海工作室 / Jilin Miaomiao, with 3 games in the population | [count] |

**The resulting rate for a first-time unknown team (A hits over all games of the kind):**

| # | Kind | Floor: confirmed A | Ceiling: A + unchecked |
|---|---|---|---|
| 6 | Cleaning | 6/186 = **3.2%** (1.5-6.9); with E 7/186 = 3.8% | 10/186 = 5.4% |
| 3b | 3D + incremental | 3/344 = **0.9%** (0.3-2.5); with E 4/344 | 10/344 = 2.9% |
| 5 | First-person co-op | 3/672 = **0.4%** (0.2-1.3) | 16/672 = 2.4% |
| 5b | Co-op + first-person | 6/638 = **0.9%** (0.4-2.0) | not checked |
| 7 | Films | **0/230** confirmed (0-1.6) | 13/230 = 5.7% |
| 7b | Films without Chinese | **0/61** | All 3 hits are by known makers [judgment]: Road Rash (EA), Normal Golf Game (Luke Muscat), Forbidden Solitaire (Grey Alien Games) |
| 4 | Action roguelike with others | **0/396** (0-1.0) | 5 unchecked (Fell & Sell and the four above): 5/396 = 1.3% |
| 3 | Incremental | not web-checked; 20 of its 31 hits are by developers with no other game in the population | 20/1,391 = 1.4% |
| 1 | Today's game | | At most 3/655 = 0.5%; Warhammer Survivors is by Auroch Digital with a licence [judgment] |
| 2 | Brick breaker | | At most 2/400 = 0.5%; Warhammer Survivors and Sephiria are known makers |

**[count]** on my classification. R2.6 shows where film buyers are reached.

### R2.5 Copies per review: friend-group games and films (against the study's 75)

| Game | Confirmed or estimated sales | Reviews at that date | Copies per review |
|---|---|---|---|
| RV There Yet? | 1,288,515 on 2025-10-26, day 5 (developer's video, [GI.biz 2025-10-27](https://www.gamesindustry.biz/surprise-steam-co-op-hit-rv-there-yet-sells-13-million)) | At most 10,411 (week 1 total) [count] | **at least 124** |
| RV There Yet? | 2M in 8 days ([GI.biz 2026-06-22](https://www.gamesindustry.biz/you-just-look-at-the-number-and-go-what-happened-the-developers-of-rv-there-yet-on-their-surprise-multi-million-selling-success)) | 10,411-18,145 | 110-192 |
| LORT | 100k in just over 3 days ([PCGamesN 2026-01-25](https://www.pcgamesn.com/lort/risk-of-rain-style-roguelite-sales)) | At most 1,261 | **at least 79** |
| How to Fish | 1M in 2 days (Steam news, [Eurogamer 2026-08-24](https://www.eurogamer.net/how-to-fish-one-million-sales-steam)) | At most 23,210 | at least 43; a loose bound only |
| PEAK, has a publisher | 1M | 9,760 | 102.5 [study, table cites gamediscover.co, no date] |
| YAPYAP | 1M at 6 weeks | 5,271 | 189.7 [study, same] |
| Cat Mail Co. | 438.5k, Gamalytic **estimate** ([page](https://gamalytic.com/game/4380490), read 2026-12-19) | 11.4k | about 38, months after launch |
| R.E.P.O. | 22.3M, Gamalytic **estimate** (same site) | 360,531 today | about 62, lifetime |
| Moon Sweepers | 600,000 **players** in week 1 (developer post, [Steam 2026-10-30](https://steamcommunity.com/games/5335510/announcements/detail/680765564125185957)); players, not copies, Family Sharing included | 2,875 | at most 209 players per review |
| Revenge on gold diggers (film) | About 681k, a SteamDB **estimate**, 2025-06-25 ([oeeee 2025-06-25](https://m.mp.oeeee.com/a/BAAFRD0000202506251097587.html)) | 22.9k (same article) | about 30 |
| Revenge on gold diggers (film) | About 2M on Steam, DataEye **estimate** ([36kr 2026-11-25](https://eu.36kr.com/zh/p/4084477971638656)) | 46,585 today | about 43 |
| Road to Empress I / II (films) | About 940k / 720k on Steam, DataEye **estimates** (same) | 12,185 / 8,413 today | about 77 / 86 |
| Re2 I Rise Alone (film) | Official 50k in 3 days ([lmtw 2026-11-17](https://lmtw.com/mzw/content/detail/id/260155)) | At most 2,058 | at least 24; a loose bound only |

Reading:

- **In the first days, friend-group games run above 75.** The two developer-confirmed figures give at least 124 (RV There Yet?) and at least 79 (LORT). The study rows give 102-190 but have no dated link.
- **Over a lifetime the estimates come in under 75:** Cat Mail Co. about 38 and R.E.P.O. about 62, both Gamalytic.
- So the launch burst sells more per review than 75, and the long tail sells fewer. I do not change the study's 75 for this kind.
- **For the films I found no confirmed Steam-only copies figure.**
  - The official numbers, such as Road to Empress II at 2M in 12 days ([cnfin 2026-06-25](https://www.cnfin.com/hg-lb/detail/20260625/4431533_1.html)), include mobile and WeGame.
  - The Steam estimates give 30-86 copies per review, at or under 75.
  - Whether films run under 75 stays unverified.

### R2.6 Where buyers came from (candidates 5 and 3b, and the films)

The database video table covers none of these games (job4 covers 10 other launches), so this is web.

- **R.E.P.O.**
  - The makers had an earlier game, Voidigo.
  - Top streamers played it with no sponsorship (Stream Hatchet, via [howitspread 2026-10-15](https://howitspread.com/cases/repo)).
  - CaseOh's video drew 8.2M views on 2025-03-18, three weeks after launch.
  - Players reached 32.6M hours of stream watching in March.
- **How to Fish**
  - Development was shown on TikTok and Instagram from the start, with "millions of views".
  - It had **1M wishlists** and a 40k-member Discord, plus Landfall's investment ([Science Park Skövde 2026-09-03](https://scienceparkskovde.se/en/articles/dazed-games-hits-one-million-copies-sold-just-two-days/)).
  - The game had a 38% launch discount to $4.95.
- **RV There Yet?**
  - A TikTok post about its hidden Steam page went viral before the announcement.
  - Valve gave it a Steam takeover. All marketing was unpaid ([GI.biz 2026-06-22](https://www.gamesindustry.biz/you-just-look-at-the-number-and-go-what-happened-the-developers-of-rv-there-yet-on-their-surprise-multi-million-selling-success)).
  - Players were 49% Europe and 26% North America (VGI via GI.biz 2025-10-27).
- **Moon Sweepers** ([steamindiexp 2026-10-30](https://steamindiexp.com/archive/2026-10-30.html))
  - No demo, and 572 followers six days before launch.
  - It climbed Steam's Popular Upcoming list from 149th to 1st in six days.
  - It launched mid-Next Fest. The day before, a "sleep video" by DangerouslySleepy passed 500k views.
  - After launch, creators in Brazil, Russia, Turkey and Indonesia picked it up (the site marks this as inferred).
- **Cat Mail Co.**
  - It had a few hundred wishlists. A paid short-video campaign then gave **+7,600 wishlists in 3 days**: 413k views across 42 videos from 16 creators, $0.21 per wishlist ([Trapster case study](https://www.trapster.gg/case-studies/cat-mail-co-maracas), undated; the seller's own page).
  - It gained about **42,000 wishlists during Next Fest**, then had a launch creator push of 165 videos from 121 creators and 1.88M views ([Jestr case study](https://www.jestr.gg/case-studies/cat-mail-co), undated; the seller's own page).
  - Gamersky is listed as co-publisher.
- **A Game About Digging A Hole** (has a publisher, rokaplay)
  - Before launch: 5M TikTok views, 2.2M YouTube Shorts views and 14.5M Instagram Reels views.
  - 140k wishlists in about 8 weeks, then 220k copies in 5 days ([GamesMarkt 2025-02-13](https://www.gamesmarket.global/viral-hit-the-unlikely-smash-hit-of-a-game-about-digging-a-hole-by-cyberwave-und-rokaplay-e8a7fdd83064b0ffc558c65513937b0b)).
- **Two smaller hits:**
  - **Spilled!** (1,859 reviews in its first month): a solo developer with 20k Twitter followers, a Kickstarter, a Wholesome Direct 2024 trailer and 65k wishlists ([press kit](https://impress.games/press-kit/lente/spilled)).
  - **Whisper of the House** (1,911): 170k wishlists; its demo had 100k+ players at 93% positive ([Games Press 2025-08-27](https://www.gamespress.com/Whisper-of-the-House-Cozy-Pixel-Art-Organizing-and-Decorating-Game-wit)).
  - I found no buyer source for How They Built the Pyramids (1,865) or Supermarket Chaos (1,867).
- **Films:**
  - Bilibili game uploaders' let's-plays, with one at 16M+ views, plus Xiaohongshu livestreams and celebrity streams ([cnfin 2026-06-25](https://www.cnfin.com/hg-lb/detail/20260625/4431533_1.html)).
  - Top films also launch on mobile, WeGame and WeChat mini-programs; Tencent published Road to Empress.
  - Revenge on gold diggers rode a name controversy on Chinese social media ([oeeee 2025-06-25](https://m.mp.oeeee.com/a/BAAFRD0000202506251097587.html)).
  - Re2's Steam page links Bilibili and Douyin.
  - Steam ships the game, but buyers are reached on Chinese platforms.

**The pattern [count of the 8 above]:**

- 6 of 8 had a short-video or streamer wave measured in millions of views. The two smaller hits ran on wishlists built through a community and a showcase.
- Short video comes **before** launch (Digging a Hole, How to Fish, RV There Yet?, Cat Mail Co.), and big streamers **after** (R.E.P.O., Moon Sweepers).

### R2.7 Verdict: chance an unknown self-published team reaches buyers

Ranked on the first-time-unknown-team rate from R2.4 (floor to ceiling); the kind's rate is in brackets.

Only rank 1 and the bottom group are separated by the numbers. **Ranks 2-5 are a tie:** their ranges overlap, and their hand-check coverage differs (10 of 13 cleaning hits checked, against 10 of 16, 27 and 23 elsewhere).

1. **Cleaning (6): 3.2% confirmed (1.5-6.9), ceiling 5.4%.**
   - Kind 7.0%; 2026 only 5.7%; newest quarter 6/102.
   - 6 of its top 10 hits are by first-time unknown teams, the most of any kind.
2. **Tied, 2-5:**
   - **3D + incremental (3b): 0.9-2.9%.** Kind 4.7%; newest quarter 9/140. 6 of its 16 hits are cleaning games.
   - **Co-op + first-person (5b): 0.9%** confirmed. Kind 5.2%. Narrower first-person + online co-op (5): 0.4-2.4%, kind 4.0%. 5 of kind 5's top 10 are by veterans or funded studios.
   - **Films (7): 0% confirmed, ceiling 5.7%.**
     - Kind 10.0%, the highest, but none of the top 10 is a confirmed first-time unknown team.
     - 88% of its hits' reviews are in Chinese, and its buyers are reached on Bilibili, Douyin and Xiaohongshu.
     - Without Chinese it is 3/61, all by known makers.
   - **Incremental, alone (3): at most 1.4%.** Kind 2.2%; not checked by hand.
3. **Bottom, separated:**
   - **Action roguelike with others (4): 0% confirmed (0-1.0), ceiling 1.3%.** Kind 4.0%, but none of its top 10 is a first-time unknown team.
   - **Today's game (1) and the brick breaker (2): at most 0.5% each.** Kinds 0.8% and 1.0%, no better than all self-published games (1.2%).

**Where the kinds meet [count]:**

| Cut | All | 2026 |
|---|---|---|
| Cleaning + Incremental | 8/56 = 14.3% (7.4-25.7) | 7/54 |
| Cleaning + Incremental + 3D | 6/45 = 13.3% (6.3-26.2) | 5/43 |
| Cleaning + Incremental + with others | 5/16 = 31.2% (14.2-55.6) | 5/16 |

- The last row's hits are CRACK, Supermarket Chaos, Brick by Brick, Potato Please and Moon Sweepers. 3 of the 16 games are hits by A teams: 18.8% (6.6-43.0).
- These are small numbers in one late-2026 wave, and the same cut could fill up as fast as cleaning did (3 to 116 releases a quarter).
- It is the most specific direction the counts give: a 3D cleaning or tidying job with upgrades, playable with friends. It is not a measured rate a new game should expect [judgment].

### R2.8 Three routes, with the number to watch at each stage

These are routes for cleaning plus two of the tied kinds, chosen because they share hits with cleaning (3b) or have the most first-time hits after it (5/5b). They are judgment built on the counts above; each number names its source.

**1. Cleaning**

| Stage | What to do | Number to watch |
|---|---|---|
| Store page early, 6-8 months out | Page live; one six-word impossible-job hook shown in a 10-second clip ("one toothbrush, a whole Moon") | |
| Short-video tests, months 5-3 | Post on TikTok, Reels and Shorts, own posts first; a paid creator round like Cat Mail's if own posts stall | Views per wishlist: Cat Mail got 7,600 from 413k views, about 54 views per wishlist; Digging a Hole, 140k from 21.7M, about 155 [web, R2.6]. **Stop and rethink if nothing passes 100k views by 3 months out** [judgment] |
| Next Fest with a demo, 2-3 months out | Enter with a demo | Cat Mail gained ~42k there [web]; the Feb 2026 median is 806 [round 1] |
| Launch | Pick a week with no big cleaning launch: releases went from 3 to 116 a quarter [CANDIDATES.md]; send keys to creators a week early, as Cat Mail did | Week 1 at 300-799: this kind's games converted 3/7 to hits, all self-published 87/318 [count]. Week 1 under 300: only 1 self-published hit in 248 [count] |

**2. 3D + incremental**

- Same route as cleaning.
- The number to watch is week 1 at 300-799. In this kind those games became hits 6 times in 8 [count], and week 1 is only 41% of the month, so the second and third weeks still count.
- The launch push is creators **after** launch. Moon Sweepers went from 179 reviews on day 1 to rising daily counts for six days [web].
- So hold the creator keys for launch week rather than spending them all before it [judgment].

**3. First-person + online co-op**

| Stage | What to do | Number to watch |
|---|---|---|
| Before launch | Short video of friends failing together, shared from the start, as How to Fish did | Wishlists: How to Fish had 1M; RV's TikTok post went viral before its announcement [web] |
| Price | $4.99-9.99 | 17/535 hits in this band [count]. The $15-19.99 band's 7/42 is veteran studios (R2.1) |
| Launch week | Streamers with groups play it | Peak players. In the first days a review here was worth at least 79-124 copies on the two confirmed figures (R2.5) |
| | | Week 1 at 300-799 converted 8/24 in this kind [count] |

The Russian share is the second market for this kind (17.7% of negative reviews in the sample, 12-13% of players in the two Gamalytic estimates), so Russian goes in at launch [judgment on these numbers].

### R2.9 What I could not verify

- **Russian review share by full count.** Steam's review API was blocked from this machine, so only the negative-review sample (biased) and two player-country estimates are available.
- **Confirmed Steam-only sales for any Chinese film**, so I could not check whether films run under 75 copies per review.
- **Who made the unchecked hits:**
  - 3 in cleaning, 6 in 3D + incremental, 13 in first-person co-op and 5 in action roguelike with others;
  - every film hit past the top 10, and the films' first-time status in general.
  - The ceilings in R2.4 assume they are all first-time unknowns.
- **Buyer sources** for How They Built the Pyramids and Supermarket Chaos.
- **How to Fish copies per review.** It has only a loose lower bound (43), because the weekly history cannot place reviews at day 2. GameDiscoverCo's 6.3M in August is an estimate, so I left it out.
