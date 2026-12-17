# Data work: how do small PC games reach Slotbound's level of sales, and which of those ways are open to us?

Paste this into the Antigravity chat that has `game_intel.db` and the Steam collector. Run it as a new campaign in
that database, call it `small_hits`.

## What the data is for

The designer's goal for the game is money. He named a level of success, not a kind of game: Slotbound (Steam app
4459590, released 2026-11-12, $9.99, 3,448 reviews and 83% positive on 2026-12-05). His words: "I want a success like
slotbound not to make a game like that. We are making a sort of a pivot so we need to explore our options." One game
is a small sample. So this work must show every way a small team's game reached that level in the last two years,
with the misses beside the hits. Do not steer the result toward run games or toward anything Slotbound did.

Four decisions wait on this data:

- **A.** Which kinds of game give a small unknown team the best odds of 1,000 and of 3,000 reviews in the first
  month, and which of those are filling up or fading.
- **B.** Which of those ways a game built from our parts could stand on within half a year.
- **C.** What a game needs at launch on the two or three ways that fit best.
- **D.** Price, demo, Early Access or not, and which languages at launch.

Our parts (parts, not a fixed design; anything below the first three lines can be cut or reshaped):

- A PC game on Steam by a solo developer working with AI tools, about half a year of work ahead.
- A hand-made cut-paper look; the art is made with a local image model and will be disclosed.
- A fight played by hand in real time: a row of up to nine blocks is dealt one at a time, three kinds, and 1 / 2 / 3
  of a kind side by side fire as one play with rising power; monsters walk in as a line and attack on visible cast
  bars; a timed Defend throws them back. The row comes from a mobile game the designer loved (Crusaders Quest); we
  take the mechanic only, in our own look and words.
- One hero. 31 drawn and animated paper monsters, and bosses.
- An idea he likes: the hero wears three paper masks, each mask one block kind and one fighting style, collected over
  time.
- Already built and open to being cut: a story campaign of three chapters with towns and quests, a tower of 30
  floors that plays as short climbs, farming with gear and loot.

## The questions the result must answer first

At the top of the result, at most 20 lines, each with its number and n:

1. Of all paid games at $4.99 to $19.99 released since 2025-01-01, how many reached 1,000 and how many reached 3,000
   reviews by day 30?
2. The ways to win: the groups of hits that won the same way, each with its hits, its misses and its rate, and
   whether it is rising or fading by quarter.
3. Who made them: how many of the 3,000 club came from a team of five or fewer with no earlier hit and no known name
   behind them?
4. Inside the ways open to a small single-player game: what do the hits have that matched flops lack?
5. Which ways fit a fight played by hand in real time, one hero, and a build the player collects?
6. What did hits launch with: price, demo, Early Access, languages, amount of content?
7. How many copies and how many wishlists stand behind 3,000 reviews?
8. Does anything speak against a paper look, art made with AI, or masks?

## Rules

- Public pages and public APIs only, at a polite rate. No logins, no paid data, no stealth browsers, proxies or
  captcha solving. A site that refuses is skipped: say so in the result.
- No personal data: keep review text, date, hours played, language and the vote. No user names.
- Quotes: at most 15 words each.
- Every number with its n and where it comes from (table or link, date). Under 20 = "too small", say it.
- A rate needs a whole population. The stored `games` table is fixed quotas of tops and flops: use it for examples,
  never for a rate. Job 1 builds the population; every share in the result is counted on it.
- Each row says how it was checked: store page read, API, video watched, review read, or "not opened". A row that
  was not opened is not used in a count.
- Mark every figure as seen (on a page, in an API answer) or worked out (say from what). An estimate is never
  written as if it were data. "Not found" is a valid answer. No praise.
- Count each number a second time before writing it down.
- Game names in this brief are leads from Claude's memory: check each one exists, drop the ones that do not, and
  add what the search finds.
- One result file, `small_hits_result.md`. The 20 lines first, then per job its tables and at most eight lines under
  them. Every table's rows are also in the database (name the table), so they can be counted again.
- Jobs in this order. Stop and report after job 2 so the designer can look before the rest runs.

## Job 1: the whole population

Stage 1, the list. Every paid game on Steam released from 2025-01-01 to today with a base price of $4.99 to $19.99,
all genres, no tag filter. Per game: app id, name, release date, price, reviews today, % positive, tags, developer,
publisher, Early Access. Table `small_hits_population`. Say how many games per quarter, and what could not be reached.
If the whole list cannot be reached, take every game with 300 or more reviews today and a random sample of at least
5,000 of the rest, with the seed and how it was drawn, and say that rates are worked out from the sample.

Stage 2, the detail. Reviews at day 30 from Steam's review histogram for every game with 300 or more reviews today
(a game under 300 today cannot have had 1,000 at day 30). Where the histogram gives only months, use the reviews by
the end of the first full month after release and say so in the table. Languages, demo and AI disclosure for those
games and for a random 2,000 of the rest (give the seed).

Tables, n in every cell: how many reach 100, 500, 1,000 and 3,000 reviews by day 30, overall, by price band ($4.99 to
$9.99, $10 to $14.99, $15 to $19.99) and by quarter of release.

## Job 2: the ways to win

Club A: every game of the population with 3,000 or more reviews by day 30. Club B: 1,000 to 2,999.

Mark every club A game by hand, from its store page, its trailer and the first ten minutes of one video of play:

- its kind in plain words (for example: co-op with friends, idle or incremental, a run game with a build, life sim,
  horror, job simulator, RPG with a campaign, puzzle, desktop companion; add what you find);
- what one sitting is: a run, a stretch of a campaign, an endless sandbox, idling;
- the hands: real time by hand, turns, auto, idle;
- alone, or needs friends;
- the hook in one sentence: what is on screen in the first five seconds of the trailer;
- the art (pixel, hand-drawn, 3D, paper, other);
- who made it: the number of people if stated anywhere; the developer's earlier games with their review counts; a
  publisher; a known name, licence or streamer behind it (yes or no);
- price, Early Access, demo, languages at launch, AI disclosure.

Club B: by tags only.

Then group club A into the ways games won (your own grouping from the marks, between 8 and 15 groups, each named in
plain words, with its members listed). One table, a row per group: club A games, club B games with the same tags,
games with the same tags in the population that stayed under 50 reviews, the rate, the median price, hits per
quarter since 2025 (rising, flat or fading), the share made by a team of five or fewer with no earlier hit, the
share that can be played alone.

Then two short lists, each line with the number that says so: the five ways with the best odds for a small unknown
team, and the five that look good but are not open to one (too crowded, needs friends, needs a known name, needs a
big content budget).

**Stop here and report.**

## Job 3: hits against matched flops, where a small single-player game can stand

For up to six groups from job 2 (the best odds for a small team, playable alone): for each club A game, two flops
with the same tags, price band and release quarter and under 50 reviews today. Mark them like club A, and add for
both: length of one sitting in minutes, progress kept between sittings, content claimed at launch (characters or
units, items, bosses, hours), days of demo before launch, festivals, followers at launch if public.

Per group: tables hits against flops with n in every cell, the five biggest differences with their counts, and the
marks that show no difference (name them: a mark that does not separate hits from flops is a finding).

## Job 4: ten launches put back together

Slotbound (4459590) and nine more club A games, each from a different group of job 2 where possible, each from a
small team with no earlier hit. Per game:

1. The timeline with dates: store page up, announcement, demo, festivals, release, updates since.
2. Reviews per day from release, and the split by language at day 7 and day 30.
3. What the page offered at launch: languages, price in the US, China, Korea and Japan, launch discount, Early
   Access, demo kept or removed, content claimed.
4. Where the players came from: videos and streams in the launch month on YouTube, Bilibili, Twitch, SOOP and Chzzk
   with public view counts; the ten biggest with dates; any store feature that can be seen.
5. What players say: a fresh random sample of at least 150 reviews for each of its two biggest languages; the five
   most named praises and complaints with counts.
6. One line: what carried this launch.

Then at most eight lines: what the ten have in common, and what only some of them have.

## Job 5: our parts on those shelves

1. Hands. Across club A, club B and the matched flops: games whose fight is played by hand in real time, in turns,
   auto, or with no fight. Per group of hands: n, how many are hits, % positive, share of negative reviews written
   under 2 hours of play, and complaint counts (controls, too hectic, tiring or repetitive, luck with no say, wants
   auto or skip, too simple, not enough content).
2. One hero who swaps roles. Games where one hero's build is a set of masks, skulls, forms, jobs or spirits he swaps
   (Skul: The Hero Slayer is one lead; check it and add what the search finds). Table: game, year, price, reviews,
   how many forms, how many worn at once, how a new one is earned, what reviews say about the forms with counts.
3. The block row. Anything new on PC since 2026-12-12 where skills are blocks in a row and 1 / 2 / 3 of a kind fire
   together. In the reviews of Crusaders Quest : Hero Town, where the row fires by itself, how many ask to play the
   blocks by hand: count, n, five quotes.
4. A paper look. Steam games since 2020 with a cut-paper or papercraft look, any genre: five that sold and five that
   did not, with what their reviews say about the look.
5. AI art. How many of club A and of the matched flops carry an AI disclosure. In games that carry one, the share of
   negative reviews that name AI (count and n). Three launches where it visibly hurt and three where it did not.

## Job 6: money and launch setup

1. Copies and wishlists, first-hand numbers only (a developer's post, a postmortem, press quoting a named person),
   2024 to 2026: copies sold at a date with the review count at that date, and wishlists at launch with reviews at
   day 30. Table with links, then the low, the median and the high of copies per review.
2. Languages. For club A: review shares by language at day 30, the languages offered at launch, how many launched
   with Simplified Chinese, Korean, Japanese, and for those that added one later the reviews in the 30 days before
   and after.
3. The least a hit shipped with at $9.99 to $14.99, per group of job 2: content at launch, median hours played at
   review, and the share of negative reviews saying there is not enough content.

## Job 7: the fit, as your opinion

Kept apart from the data and marked as opinion. For each way that is open to a small single-player game: three
lines on what a game made from our parts keeps, what it must add and what it must cut to stand there in half a year.
Then your ranking of those ways for us, and the one you would not try.

## Last section of the result: what speaks against it

For each of your top three ways for us: the strongest fact found against it, with its number. If none was found,
say so.
