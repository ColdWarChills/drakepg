# Steam page, first draft (2026-12-20)

Sources are marked like this:
- **[db: table, filter]** is a count from `game_intel.db`, read only. The scripts are in `scripts/` beside this file: `pool.py`, `shelf2.py`, `tags.py`, `names.py`, `misc.py`, `content.py`, `hooks.py`.
- **[page: link]** is a page I opened on 2026-12-20.
- **[earlier study]** is a figure from `docs/research/2026-12-19_best_odds/` or `DataScrapeGames/blocks_market_data_result.md` that I did not count again.

**"Reviews"** is the number of reviews in the first 30 days (`reviews_d30`). Where the database has no 30-day figure, it is today's total (`reviews_today`). All of those games have under 100 reviews, so the order does not change.

**Release dates** are the population table's `first_release_date`. Five pool games carry a different date in `blocks_campaign`: Die in the Dungeon, Runeborn, Dice With Death, Konfronto and Dialoop. Those are probably 1.0 dates after Early Access.

## 1. The comparable group and its numbers

### The counting pool

**What it is:** Every game in `blocks_campaign` (included=1) that was released 2025-01-01 to 2026-11-17, joined to `small_hits_population`. That is 93 games, flops included [db: `pool.py`].

**Its rule:** The fight is played with pieces (dice, slots, blocks, backpacks, gems), and the game has runs or levels.

**Medians [db]:**

| Group | Games | Median reviews |
|---|---|---|
| All 93 | 93 | 27 |
| Self-published only | 61 | 15 |
| With a publisher | 32 | 161 |

**The top quarter and the bottom half [db]:**
- The top quarter (23 games) all have 152 reviews or more.
- The bottom half (46 games) all have 26 or fewer.
- Only one self-published game reached 1,000 reviews: Slotbound.

**Real-time games are rare in the pool:** 6 of 93. The best of them is ANTHEM#9 with 103 reviews, and it has a publisher [db]. **Thin.**

**A second shelf, the action-roguelike shelf, used as a check [db: `shelf2.py`]:**
- **Rule:** population games at $4.99-19.99, released 2025-01-01 to 2026-11-17, with "Action Roguelike" or "Bullet Heaven" in their first 10 tags, plus one second-system tag (dice, deckbuilding, match 3, auto battler and so on). No co-op tag and no adult tags.
- **Size:** 362 games, median 5 reviews, top quarter at 24 or more.
- **Its only big seller is BALL x PIT.**
- **Picked by tag, not by play:** I did not check by hand that each game is real time.

### The named neighbours

These 15 are chosen by hand to run from hits to flops. Because I picked them, their median (1,319) is **not** the honest one. The honest figure is the pool's 27.

| Game | Released | Price | Reviews | Publisher? | What the page leads with (first sentence of the short description) |
|---|---|---|---|---|---|
| BALL x PIT | 2025-10-15 | $14.99 | 10,507 | Devolver | "a brick-breaking, ball-fusing, base-building survival roguelite" |
| Realm of Ink | 2026-05-26 | $24.99 | 6,060 total [db: `games`] | 4Divinity | "an Ink-style action Roguelite game"; the nearest game by look |
| Nubby's Number Factory | 2025-03-07 | $4.99 | 4,020 | self | "A plinko-style roguelike where you work at a number factory" |
| Slots & Daggers | 2025-10-24 | $7.99 | 3,713 | Future Friends | "A retro mini-roguelike inside a slot machine" |
| Slotbound | 2026-11-13 | $9.99 | 3,592 | self | "A roguelike auto-battler defense where luck meets strategy" |
| Hell Maiden | 2026-07-16 | $9.99 | 1,608 | XD | "horde survival deck-building game inspired by Dante" |
| Die in the Dungeon | 2025-02-21 | $14.99 | 1,403 | HypeTrain | "deck-building, turn-based roguelike ... you don't use cards, but dice" |
| Drop Duchy | 2025-05-05 | $14.99 | 1,319 | Arcade Crew/Dotemu | "Build your duchy piece by piece ... block-dropping mechanics" |
| Rune Dice | 2026-05-19 | $14.99 | 932 | Kwalee | "Tactical deckbuilding in bite-sized sessions. Launch dice" |
| Titanium Court | 2026-04-23 | $14.99 | 687 | Fellow Traveller | A joke about its author (a match-3 roguelite) |
| Rhythm Witch: Beat Death | 2025-05-09 | $5.99 | 373 | 2P Games | "melds rhythm and survival"; a real-time game built on an odd rule |
| Wireworks | 2026-03-09 | $6.99 | 275 | self | "Design your defenses, build your module board" |
| ANTHEM#9 | 2026-02-05 | $14.99 | 103 | Shueisha | "Combine gems to form combos!"; a gem-match roguelite |
| Underquest | 2025-04-23 | $9.99 | 41 | self | "Combine items in real-time to create powerful skills"; the closest by real-time pieces |
| 转生魔塔 | 2025-03-04 | $11.99 | 26 | self | Chinese only: a real-time match-3 horde roguelite, the closest by mechanic |

Prices and reviews are from [db: `small_hits_population`], except Realm of Ink.

### What the top quarter has on the page that the bottom half lacks

Counted on the pool [db: `pool.py`, `misc.py`]. The first figure is the top quarter (23 games), the second the bottom half (46 games). The self-published-only rerun (15 against 30) is in brackets.

**Clear gaps:**
- **A publisher:** 17/23 against 4/46. This is the biggest gap, and it sits behind most of the others.
- **Simplified Chinese:** 21/23 against 28/46 (self-published: 15/15 against 16/30).
- **Languages, median:** 10 against 4.5 (self-published: 9 against 3.5).
- **Price, median:** $14.99 against $8.99 (self-published: $9.99 against $7.99).
- **Trailers:** 7 of 10 top-quarter games have 2 or more, against 5 of 17 in the bottom half [db: `games`; 37 of the 93 are covered, 27 of them in the two compared groups]. **Thin.**

**No gap:**
- **Demo today:** 13/23 against 30/46.
- **The wording:**
  - the first sentence names the piece (dice, slot, block): 15/23 against 36/46;
  - it names the genre: 15/23 against 28/46;
  - it says "you": 19/23 against 37/46;
  - its length: 258 against 236 characters.
  
  This matches the earlier study: wording does not separate sellers from the rest.
- **Screenshot count, median:** 9.5 against 10.
- **AI disclosure:** only 8 of the 93 were checked, so it cannot be judged.

**Caveat:** demo and languages show the store as it is today, not on launch day [earlier study, MARKETING.md §0].

**Reading:** on the page itself, nothing the maker writes separates sellers here. The real markers are the publisher, Chinese and other languages, and price.

## 2. The name

| Name | Steam search, 2026-12-20 | Names in the database (2025-26 releases) | Verdict |
|---|---|---|---|
| Mask Climb | No such title. The search returns 140 loose matches, led by Sable and A Hat in Time [page: store.steampowered.com/search/?term=mask+climb] | "mask" in 19 titles, "climb" in 12 [db: `names.py`] | Free, but generic: a buyer typing it gets other games first |
| **Inkmask** | **0 results** [page: ...?term=inkmask] | 0 exact | **Free as a title**, but it shares the "Ink-" start with other games (see below) |
| Maskbound | Taken: a "To be announced" page [page: ...?term=maskbound] | 0 | Out |
| Masks of Ink / Ink & Mask | No such title; 38 loose matches. An unrelated "Inkblade" is due January 2027 [page: ...?term=ink+mask] | 0 | Free, but two common words |
| Three Masks | No such title; 812 loose matches. "Summon Masks" and "Maze of Mask" already exist [page: ...?term=three+masks] | 0 | Buried |

**Words inside other titles** [db: `names2.py`, matched anywhere in the name, not only as a whole word]:
- **"Ink-" names:** 17 titles from 2025-26 start with "Ink-". 6 of them carry a roguelike tag: Inkborn, Inkshade (634 reviews), Inkling Cats, Mahjong Inkflow, Inken and Galdr Inkblade.
- **"-mask-" names:** 8 titles, among them Masks of the Void (a roguelike, 108 reviews) and ASCENT: MASKLINGS (roguelike-tagged, Nov 2026).

**Pick: Inkmask.** It is the only candidate with zero exact hits on Steam, and it names both things the page sells, the ink look and the masks. It is not unique in sound, though: a buyer who types only "ink" meets six "Ink-" roguelites first. "Mask Climb" works as a subtitle.

**Not checked:**
- trademarks;
- web domains and social handles;
- whether Steam's search finds "Inkmask" when someone types "ink mask";
- the existing roguelite Inkbound, from memory only.

## 3. The page text, ready to paste

### Short description (285 characters; counted by script, `sd.txt`)

How long it may be:
- **The rule:** Valve's page only says "a few hundred characters" [page: partner.steamgames.com/doc/store/page/description].
- **What games actually use:** in 30,731 store pages, the 99th percentile is exactly 300 characters, and 122 pages run longer [db: `misc.py`]. Treat 300 as the limit.

The first line says what you see and do; the genre word comes in the third sentence, as Valve suggests naming the genre.

> Monsters come at you from every side, and you fight back with three masks. Each mask fills a row of blocks: one click casts a block, and two or three of the same mask side by side join into one stronger cast. An action roguelite in ink and watercolour. Find your three masks and climb.

### About this game

**Three masks. A row of blocks. Monsters from every side.**

Five feature lines, each with the picture that goes beside it. No counts are printed, for the reason in section 8.

- **You don't swing a weapon. You cast.**
  - **Line:** A row of blocks keeps filling up, and each block belongs to one of your masks. One click casts the block or group under your cursor. Two or three of the same mask side by side join into one stronger cast.
  - **Picture:** a looping GIF: two blocks join into a group, it is cast, and the effect lands.
- **Your build is three masks.**
  - **Line:** Every mask has a job: tank, physical or magic. Some are best cast one at a time, some in pairs, some in threes. You choose which three to wear, and how to cast them.
  - **Picture:** the masks on their plinths at the tower's foot.
- **Defend, slow time, read the room.**
  - **Line:** Press Defend at the right moment, spend your slow-time meter, and watch which mask each monster goes after.
  - **Picture:** a hit stopped by Defend, with the timing shown.
- **Climb, fall, come back stronger.**
  - **Line:** Each climb is four floors of waves, with a twist on every floor, an upgrade between floors and a boss at the top. Every climb pays ink, won or lost. At the tower's foot, spend it on new masks, mastery, upgrades for the hero and harder runs.
  - **Picture:** a boss fight.
- **A world in ink and watercolour.**
  - **Line:** Each climb has its own colour (gold, moss green, blue-grey) and its own painted monsters, on bare cream paper.
  - **Picture:** the three arenas side by side.

Every line above is true today according to the brief.

**Words left out on purpose:**
- **"hand-painted" and "hand-drawn":** not true if the art is made with AI tools.
- **"endless", "hundreds of" and an hours figure:** not measured.
- **"match-3":** the maker's rule.

## 4. Tags and genre

Valve weighs the order. Each tag is listed with its counts.

**Columns:**
- **Pool top:** the share of the pool's top quarter that carries the tag (23 games).
- **Pool bottom:** the share of the pool's bottom half (46 games).
- **AR top:** the share of the action-roguelike shelf's top quarter (90 games).
- **AR bottom:** the share of that shelf's bottom half (181 games).

All from [db: `tags.py`].

**Careful with "sellers" on the AR shelf:** its top quarter starts at only 24 reviews, so there it means "did better", not "sold".

| # | Tag | Pool top | Pool bottom | AR top | AR bottom | Why |
|---|---|---|---|---|---|---|
| 1 | Action Roguelike | 1/23 | 4/46 | 80/90 | 174/181 | Puts it on the real-time shelf (BALL x PIT, Megabonk). It carries no gap, it just says where the game belongs |
| 2 | Roguelite | 18/23 | 30/46 | 63/90 | 102/181 | Sellers carry it more on both shelves |
| 3 | Roguelike | 17/23 | 38/46 | 68/90 | 93/181 | Sellers carry it more on the real-time shelf |
| 4 | Action | 5/23 | 4/46 | 77/90 | 157/181 | Shelf |
| 5 | Strategy | 19/23 | 45/46 | 33/90 | 60/181 | The pool's main tag; the build is a choice |
| 6 | Singleplayer | 21/23 | 41/46 | 70/90 | 115/181 | Sellers carry it more on the real-time shelf |
| 7 | 2D | 13/23 | 34/46 | 55/90 | 88/181 | True; mixed counts |
| 8 | Replay Value | 9/23 | 13/46 | 12/90 | 12/181 | Sellers carry it more on both shelves |
| 9 | Colorful | 5/23 | 3/46 | 15/90 | 36/181 | Sellers carry it more in the pool; the three palettes |
| 10 | Magic | 3/23 | 8/46 | 14/90 | 25/181 | True; no gap |
| 11 | Fantasy | 8/23 | 22/46 | 29/90 | 58/181 | True; no gap |
| 12 | Tactical | 5/23 | 6/46 | 6/90 | 16/181 | Sellers carry it slightly more in the pool |
| 13 | Class-Based | 3/23 | 4/46 | 4/90 | 4/181 | Masks are jobs. **Thin** |
| 14 | Indie | 13/23 | 26/46 | 43/90 | 112/181 | True; no gap |
| 15 | Arcade | 2/23 | 4/46 | 27/90 | 52/181 | Shelf; no gap |
| 16 | Combat | 4/23 | 8/46 | 29/90 | 64/181 | True; no gap |
| 17 | Perma Death | 2/23 | 5/46 | 13/90 | 20/181 | True: a run ends |
| 18 | Top-Down | 4/23 | 0/46 | 37/90 | 59/181 | Sellers carry it more on both shelves. The arena is seen from above at an angle; keep it only if buyers would agree |
| 19 | Procedural Generation | 7/23 | 9/46 | 19/90 | 34/181 | **Only if the waves or twists are random**; check before using it |
| 20 | Hand-drawn | 3/23 | 7/46 | 4/90 | 5/181 | **Flagged:** use it only if the art is drawn by hand |

**Tags to stay away from:**
- **Match 3** (3/23 against 7/46; 1/90 on the real-time shelf), **Tile-Matching** (0 everywhere) and **Puzzle** (6/90 against 24/181 on the real-time shelf). They would file the game with match-3 puzzles, against the maker's rule, and the sellers don't carry them.
- **Turn-Based** anything: not true.
- **Dice** (4/23 against 22/46): not true, and a crowded flop shelf.
- **Bullet Heaven / Bullet Hell**: sellers carry them (34/90 against 29/181), but the hero does not fire on his own, so buyers would feel misled.
- **Casual** (7/23 against 16/46; 31/90 against 73/181), **Physics**, **3D** and **Score Attack**: they lean toward the bottom half.
- **Stylized**: true, but it leans to the bottom half on both shelves (2/23 against 7/46; 15/90 against 49/181).
- **Controller**: only once controller play is tested.

## 5. The capsule and the first four screenshots

### Capsules

I looked at 11 capsules:
- local copies in `DataScrapeGames/capsules`: Slotbound, Realm of Ink, Hell Maiden, Die in the Dungeon, Rune Dice, ANTHEM#9, Wireworks;
- on the store pages: BALL x PIT, Nubby's, Drop Duchy, 转生魔塔.

What they show:
- **A large, readable logo:** 11/11.
- **A hero or character:** 9/11. Drop Duchy and Wireworks have none.
- **The game's own object** (balls, slot machine, dice, blocks, gem grid): 9/11 in some form.
  - Among the 8 games with 900 or more reviews, 6 of 8 show it; the two that don't are Realm of Ink and Hell Maiden.
  - Among the 3 small ones, 3/3 show it.
  
  **No gap; thin.**

**Valve's rules** [page: partner.steamgames.com/doc/store/assets/standard]:
- **Sizes:** header 920x430, small 462x174, main 1232x706, vertical 748x896.
- **Text:** "Do not include quotes or other strings of text beyond the title." Realm of Ink's "Version 1.1 out now" breaks this.
- **Small capsule:** the logo must stay readable at its smallest size.

**Ours, for a painter:**
- **Background:** bare cream paper with one wide ink-wash swirl of blue-grey or gold.
- **Hero:** the staff-carrying hero stands just left of centre, seen whole, mid-cast.
- **Masks:** his three masks float around him at head height: the blue bird, the fox and the horned skull. They are the game's object, the way a die or a slot machine is for the others.
- **Monsters:** two or three painted monsters (the red salamander, the ram) rush in from the edges, cut off by the frame.
- **Logo:** "Inkmask", large, in brushed ink, over the right half. It must read at 184x69, so test it at that size.
- **Nothing else:** no other text and no block row (it turns to noise when small).

### Screenshots

**What the neighbours do:**
- **First slot:** all 6 store pages I opened show a trailer in the first media slot: BALL x PIT, Slotbound, Nubby's, Realm of Ink, Drop Duchy and 转生魔塔. BALL x PIT, Drop Duchy and Realm of Ink show two.
- **First screenshot:** in all 6 it is the play screen with its interface on: the field plus the machine, board or row. For four of the six this was read from small thumbnails.
- **Valve's rules:** screenshots must "exclusively show the gameplay"; at least 5, at 1920x1080 or larger [page: assets doc].

**Our first four** (with the test buttons F1-F6 and "Open everything (test)" turned off):
1. **The fight:** climb 1 (gold), the hero in the middle, monsters on every side, the row of nine blocks at the bottom with a lit group of three, the cast landing.
2. **A boss:** a boss of climb 2 (moss green), with the three masks around the hero and the boss's attack aimed at one mask.
3. **The tower's foot:** the masks on their plinths and the three climb banners, with the ink count visible.
4. **A different palette:** climb 3 (blue-grey) mid-wave, a hit stopped by Defend with the timing shown and the slow-time meter in use.
5. **The upgrade card** between floors.

## 6. A 30-second trailer, shot by shot

**What the sellers' trailers do:** of the 18 run-game hits with 3,000+ first-month reviews, 16 show play within the first 5 seconds. The other two open on a joke or a cutscene [db: `small_hits_club_a.hook_5s`, `hooks.py`]. No flop trailers were described, so this is a habit of the hits, not a tested difference.

The effects in shots 1, 3 and 6 are to be filmed as the game shows them. The brief does not describe them, so the words below are placeholders.

| Time | Shot |
|---|---|
| 0-3 s | **The first three seconds:** cream paper, the hero in the middle, monsters charge in from all sides, and one click casts a joined triple that hits them. No logo yet |
| 3-7 s | Close on the row: two blocks of the same mask slide together and join, then cast |
| 7-11 s | Three quick cuts, one per mask job: a tank cast, a physical cast, a magic cast |
| 11-15 s | A monster lunges at a mask; Defend on the beat; slow time drops in and the hit is turned |
| 15-19 s | The palette changes from gold to moss green to blue-grey as one wave ends and the next begins |
| 19-24 s | A boss at the top of a climb, a run of triple casts, the boss falls |
| 24-27 s | The tower's foot: the ink count rises and a new mask is lit on its plinth |
| 27-30 s | The logo on paper, then "Wishlist on Steam" |

## 7. Price and the calendar

### Price

Prices are from the pool [db: `pool.py`, `tags.py`]:

| Price | Games | Median reviews | Self-published games | Self-published median |
|---|---|---|---|---|
| $4.99 | 7 | 2 | 7 | 2 |
| $7.99 | 11 | 14 | 9 | 12 |
| $8.99-9.99 | 24 | 25.5 | 20 | 24 |
| $13.99 | 6 | 126 | 3 | 55 |
| $14.99 | 19 | 186 | 4 | 20 |
| $15-19.99 | 5 | 223 | 3 | 161 |

**Reading:**
- The $14.99 median is publisher games. Self-published games at $14.99 sit at 20 reviews.
- The one self-published game above 1,000 reviews (Slotbound) costs $9.99. Nubby's costs $4.99.
- On the real-time shelf, the top quarter's median price is $7.99 against $5.99 for the bottom half [db: `shelf2.py`].
- **Thin, no gap.** Among self-published games, $8.99-9.99 (20 games, median 24) does not separate from $13.99-14.99 (7 games, medians 55 and 20).
- **$9.99 rests on Slotbound alone.** It is the self-published neighbour that sold; nothing in the counts supports a higher price on its own.
- **Content:** the reviewers of 11 run-game hits had a median of 12 hours played at review time [db: `small_hits_job6_content_floor`].

**Base rate:** today's kind (2D action roguelite, alone) reached 1,000 first-month reviews 5 times in 655 games, and the earlier study ranked it at or below the market [earlier study, DECISION.md]. The page cannot change that rate.

### Steam's rules, as read today

- **Coming Soon page:**
  - It must be up "for at least two weeks before releasing."
  - Valve suggests going public once the art direction and core features are settled.
  - Valve also says players who wishlist "two years ahead of release can be just as likely to purchase" [page: partner.steamgames.com/doc/store/coming_soon].
- **Store page review:** submit "at least 7 business days before you want it live." The page gives no build review time [page: partner.steamgames.com/doc/store/review_process].
- **Fee:** $100 per app, not refundable. It is paid back after $1,000 in adjusted gross revenue [page: partner.steamgames.com/doc/gettingstarted/appfee].
- **Next Fest** [page: partner.steamgames.com/doc/marketing/upcoming_events/nextfest]:
  - only unreleased games;
  - the store page must be public;
  - a public demo when the fest starts;
  - **one Next Fest per game.**
- **February 2027 is cancelled** (Valve, 30 November 2026, read again on 2026-12-26). What stood here before: it runs 22 February to 1 March; registration closes 10 January 2027 [page: .../nextfest/feb_2027, read by Claude 2026-12-20; the first draft of this file said "cancelled", which the page does not say]. Too early for this game: it needs a public store page by then and a demo by 22 February.
- **June 2027** [page: .../nextfest/june_2027]:
  - The fest runs 14-21 June.
  - Registration closes 25 April.
  - Submit the demo and page for review by 10 May for the press preview (3 June), and by 24 May at the latest.
  - The next edition after that is October 2027.

### The calendar

With about half a year of work left:
1. **Put the Coming Soon page up as soon as the capsule and the first five screenshots exist** (Steam asks for at least five), in January to February 2027. Valve's own advice: early wishlists buy just as well.
2. **Aim at Next Fest June 2027 with a demo.**
3. **Release after the fest:** September 2027 (`docs/PLANS.md`, "The roadmap").

If the demo is not ready by 10 May, use October 2027 instead (one fest only, so don't waste it).

The earlier study found:
- Demo timing did not separate hits from unsold games: a median of 111 against 106 days before launch.
- A Next Fest gain is a median of 806 wishlists (Feb 2026 survey) [earlier study, MARKETING.md 1.3, 2].

### A wishlist number to aim for

**The sum:** reviews aimed at x copies per review x week-1 share of the month ÷ week-1 sales per wishlist.

**The inputs:**
- **Copies per review:** 43, from single-player games 14+ days after launch, n=15, middle half 24-64 [earlier study, blocks Job 4].
- **Week-1 share of the month:** 53% [earlier study, MARKETING.md].
- **Week-1 sales per wishlist:** 0.10-0.15 [GameDiscoverCo, quoted in MARKETING.md, not re-opened].

| Aim | Wishlists at launch |
|---|---|
| 150 first-month reviews (the pool's top-quarter line) | **about 23,000-34,000**; 13,000-51,000 across the copies-per-review range |
| 1,000 reviews | 150,000-230,000 |

**Aim for about 30,000 at launch.**

**Why the wishlist number does not decide a hit:**
- Hits sell beyond their wishlists through video creators. Slotbound had about 100,000 wishlists six weeks before launch and reached 3,592 reviews. BALL x PIT had 250,000 and reached 10,507.
- Games with plenty of wishlists still missed: Parcel Simulator had 42,000 and got 855 reviews; Do No Harm had 105,000 and got 473 [earlier study, MARKETING.md §5].
- The one tested early signal is 300-800 reviews in launch week.

## 8. What the page cannot honestly claim yet (for the maker)

- **How long it plays:** no hours figure. The sellers' reviewers were a median of 12 hours in at review time (11 run-game hits; [db: content_floor]). Three climbs of four floors is short next to that until it is measured.
- **How much there is:** 10 masks, 3 climbs and 3 bosses. Sellers that put numbers on the page show 20 characters, 30 cards, 60 balls, 150 items and 160 abilities (5 of 11 state a number) [db: content_floor]. Don't print our counts until they look less thin, or show depth instead (singles, pairs and triples per mask).
- **"Hand-painted" or "hand-drawn":** only if it is true.
  - If AI tools made the art, Steam's AI content disclosure applies. I did not read that rule's page this time, so check it.
  - The earlier count: 37% of unsold self-published games disclose AI use, against 18% of hits [earlier study, DECISION.md].
- **Languages:** 21 of the top-quarter 23 offer Simplified Chinese, with a median of 10 languages against 4.5. An English-only page sits with the bottom half.
- **Demo, controller and Steam Deck:** none exists or has been tested; leave them off the page.
- **A publisher:** 17/23 of the top quarter have one, against 4/46 in the bottom half. Not a page claim, but the biggest marker in this data.
- **Real-time piece games are a thin, weak slice:**
  - 6 of the 93, and the best has 103 reviews [db].
  - In the earlier study's 2023-26 window, 41.5% of their negative reviews came in under 2 hours, against 28.9% for untimed games, and "too hectic" came up in 10.5% [earlier study, blocks Job 3]. **Thin.**
  - A free demo is the honest place to let buyers judge the speed.

### What was thin or not checked

- The capsule and screenshot counts rest on 11 capsules and 6 store pages.
- Trailer counts cover 27 of the 93 games.
- AI disclosure: 8 of 93 checked.
- The short-description limit is taken from the data, not from Valve's page.
- Build review time: not on Valve's page.
- Trademarks and domains: not checked.
- Web pages opened: about 21 (10 Steamworks docs and searches, 6 store pages, 5 Steam searches), against the 15 in the brief.
