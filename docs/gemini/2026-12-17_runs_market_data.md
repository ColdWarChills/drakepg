# Data work: can a run game with masks sell like Slotbound?

Paste this into the Antigravity chat that has `game_intel.db` and the Steam collector. Run it as a new campaign in
that database, call it `runs`.

## What the data is for

The designer's goal for the game is money. He named the level he wants: Slotbound (Steam app 4459590, released
2026-11-12, $9.99, 3,448 reviews and 83% positive on 2026-12-05). Four decisions wait on this data:

- **A.** Make the tower the whole game (a run game: one climb per run) and cut the story campaign, or keep the campaign.
- **B.** What a game on that shelf has at launch when it reaches 3,000 reviews in its first month, and what the ones
  that miss do not have.
- **C.** The build and the look: one hero who wears three paper masks, each mask one fighting style.
- **D.** Price, demo, Early Access or not, and which languages at launch.

The only facts about our game to use: a PC game on Steam by a solo developer, about half a year of work ahead. One
hero, a hand-made cut-paper look; the art is made with a local image model and will be disclosed. The fight is real
time: a row of up to nine blocks is dealt one at a time, three kinds, and 1 / 2 / 3 of a kind side by side fire as one
play with rising power; monsters walk in as a line and attack on visible cast bars; a timed Defend throws them back.
The pivot being weighed: a run is one climb of a tower; the hero starts a run with one mask and wears up to three,
each mask is one block kind, and he flips that mask on when its block is played; new masks unlock one at a time
between runs. Price in mind: $9.99 to $14.99. The row mechanic comes from a mobile game the designer loved (Crusaders
Quest); we take the mechanic only, in our own look and words.

## The six questions the result must answer first

1. The base rate: of the games on this shelf, how many reach 1,000 and 3,000 reviews by day 30?
2. What do the ones that reach 3,000 have that matched flops lack?
3. Does a fight played by hand in real time help or hurt on this shelf?
4. What did the 3,000 club launch with: price, demo, Early Access, languages, amount of content?
5. How many copies and how many wishlists stand behind 3,000 reviews?
6. Does anything speak against masks, a paper look, or art made with AI on this shelf?

## Rules

- Public pages and public APIs only, at a polite rate. No logins, no paid data, no stealth browsers, proxies or
  captcha solving. A site that refuses is skipped: say so in the result.
- No personal data: keep review text, date, hours played, language and the vote. No user names.
- Quotes: at most 15 words each.
- Every number with its n and where it comes from (table or link, date). Under 20 = "too small", say it.
- A rate needs a whole population. The stored `games` table is fixed quotas of tops and flops: use it for examples,
  never for a rate. Job 2 builds the population; every share in the result is counted on it.
- Each row says how it was checked: store page read, API, video watched, review read, or "not opened". A row that
  was not opened is not used in a count.
- Mark every figure as seen (on a page, in an API answer) or worked out (say from what). An estimate is never
  written as if it were data. "Not found" is a valid answer. No praise.
- Count each number a second time before writing it down.
- Game names in this brief are leads from Claude's memory: check each one exists, drop the ones that do not, and
  add what the search finds.
- One result file, `runs_market_result.md`. At the top, at most 15 lines answering the six questions, each with its
  number and n. Then per job one table and at most six lines under it. Every table's rows are also in the database
  (name the table), so they can be counted again.
- Jobs in this order. Stop and report after job 3 so the designer can look before the rest runs.

## Job 1: Slotbound's launch, put back together

For app 4459590:

1. The timeline with dates: store page up, announcement, demo, festivals, release, each update since and what it
   added. Followers over time if a public source has them.
2. Reviews per day from release, from Steam's review histogram, and the split by language at day 7 and day 30.
3. What the page offered at launch: languages, price in the US, China, Korea and Japan, launch discount, Early
   Access or not, demo kept or removed, how many units, items and bosses it claimed, trailers.
4. The developer and the publisher: their earlier games with review counts.
5. Where the players came from: videos and streams in the launch month on YouTube, Bilibili, Twitch, SOOP and Chzzk,
   with public view counts; the ten biggest with dates. Any store feature or curator pick that can be seen.
6. What players say, by language. Pull a fresh random sample of at least 150 reviews each for Chinese, Korean and
   English from all reviews (the stored set leans negative: 57% positive against 83% real). The five most named
   praises and the five most named complaints per language, with counts, and three quotes each.

Table: date, event, source. Then the three language tables. Then one line: what carried this launch.

## Job 2: the shelf as a whole population

New campaign `runs`, table `runs_campaign`. A game is in when all hold: on Steam, paid, released from 2025-01-01 to
today, base price $4.99 to $19.99, single-player possible, and at least one of these tags: Roguelike, Roguelite,
Roguelike Deckbuilder, Action Roguelike, Auto Battler, Bullet Heaven. Take every game that fits, from Steam's own
search by tag and release date. If the whole list cannot be reached, a random sample of at least 1,000 with the seed
and how it was drawn.

Per game: release date, price, reviews today, % positive, reviews at day 30 (histogram), number of languages and
whether Simplified Chinese, Korean and Japanese are among them, demo, Early Access, has a publisher, AI disclosure.

Tables, n in every cell:

- how many reach 100, 500, 1,000 and 3,000 reviews by day 30, and by today;
- the same by price band ($4.99 to $9.99, $10 to $14.99, $15 to $19.99);
- the same by kind (auto battler, deckbuilder, action or bullet heaven, other);
- the same by quarter of release.

Then one line: the base rate a newcomer faces for 3,000 by day 30.

## Job 3: the 3,000 club against matched flops

The club: every game from job 2 with 3,000 or more reviews within 60 days of release. The flops: for each club game,
two games of the same kind, price band and release quarter with under 50 reviews today.

Mark each game by hand, from its store page, its trailer and the first ten minutes of one video of play:

- the hook in one sentence: what is on screen in the first five seconds of the trailer;
- theme (gambling, inventory, dice, cards, army, other);
- played by hand or auto; if by hand, turns or real time;
- length of one run in minutes;
- progress between runs (yes or no) and how many unlocks the page claims;
- content claimed at launch: characters or units, items, bosses;
- a demo before launch and for how many days; festivals; followers at launch if public;
- languages at launch; price and launch discount; Early Access or 1.0; publisher;
- art (pixel, hand-drawn, 3D, paper, other); AI disclosure.

Tables, club against flops, n in every cell, one per mark. Then the five biggest differences with their counts, and
the marks that show no difference (name them: a mark that does not separate hits from flops is a finding).

**Stop here and report.**

## Job 4: hand skill in real time on this shelf

1. From job 2, split the games into played by hand in real time (aiming, timing, clicking pieces), turn-based, and
   auto. Per group: n, median reviews at day 30, how many pass 1,000 by day 30, % positive, share of negative reviews
   written under 2 hours of play.
2. Complaint groups in negative reviews per group, with counts: controls, too hectic or stressful, tiring or
   repetitive, luck with no say, wants auto or skip, too simple, not enough content.
3. The ten best-selling run games under $20 since 2024 whose fights are played by hand in real time: what the fight
   asks of the hands, price, reviews.

Then one line each: does hand skill help or hurt here, and what goes wrong most often.

## Job 5: masks, forms and one hero who swaps roles

1. Games where one hero's build is a set of masks, skulls, forms, jobs or spirits that he swaps (Skul: The Hero
   Slayer is one lead; check it and add what the search finds). Table: game, year, price, reviews, % positive, how
   many forms in the game, how many worn at once, how a new one is earned, and what reviews say about the forms
   (praise and complaints, with counts).
2. Steam games since 2022 with a mask in the name, the tags or the capsule picture: how many passed 1,000 reviews
   and how many stayed under 50.
3. For the games of point 1: review shares by language. Any sign that masks land differently in China, Korea or
   Japan.

## Job 6: the block row today

1. Anything new on PC since 2026-12-12 where skills are blocks in a row and 1 / 2 / 3 of a kind fire together
   (update of the `blocks` campaign, job 1).
2. In the reviews of the original studio's Steam game where the row fires by itself (Crusaders Quest : Hero Town) and
   in the stored mobile reviews: how many ask to play the blocks by hand. Count, n, five quotes.

## Job 7: copies and wishlists behind the reviews

First-hand numbers only (a developer's post, a postmortem, press quoting a named person) for games on this shelf,
2024 to 2026:

- copies sold at a date, with the review count at that date: copies per review;
- wishlists at launch, with reviews at day 30.

Table with links. Then the low, the median and the high of copies per review, and what that range makes of 3,448
reviews at $9.99. If the share sold at regional prices is not found, write "not found".

## Job 8: languages and regions

1. For the 3,000 club: review shares by language at day 30 (Chinese, Korean, Japanese, English, Russian, other) and
   the languages offered at launch.
2. How many of the club launched with Simplified Chinese, with Korean, with Japanese.
3. Club games that added one of those later: reviews in the 30 days before and after.

## Job 9: a paper look, and art made with AI

1. Steam games since 2020 with a cut-paper or papercraft look, any genre: price, reviews. Five that sold and five
   that did not, with what their reviews say about the look.
2. AI disclosure on this shelf: how many of the club and how many of the flops carry one. In games that carry one,
   the share of negative reviews that name AI (count and n).
3. Three launches where it visibly hurt and three where it did not, with what differed.

## Job 10: the least a $9.99 to $14.99 game shipped with

For the club in that price band: characters or units, items, bosses and run length at launch, median hours played at
review, and the share of negative reviews saying there is not enough content. Name the game that shipped with the
least and still made the club.

## Last section of the result: what speaks against it

The three strongest facts found against making the tower the whole game, against the masks, and against the price,
each with its number. If none was found, say so.
