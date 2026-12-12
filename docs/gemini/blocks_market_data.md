# Data work: is there money in the block fight? (while the Unity test is built)

Paste this into the Antigravity chat that has `game_intel.db` and the Steam collector
(`C:\Users\Epic\Desktop\DataScrapeGames`). Run it as a new campaign in that database, call it `blocks`.

## What the data is for

The designer's goal for the game is money. Three decisions wait on this data:

- **A.** Move all 72 skills to the block fight, or stop after the test.
- **B.** What the demo is. Claude's proposal: the tower (short runs) with block fights, not chapter 1 of a long RPG.
- **C.** Price and store tags. Claude's proposal: $9.99 to $12.99.

The only facts about our game to use: a PC game on Steam, one hero, a hand-made cut-paper look, story chapters with
bosses and a tower of floors. The fight being tested: real time, a row of six blocks, three kinds per hero, 1 / 2 / 3
of a kind side by side fire as one play with rising power, the weapon attacks by itself, a hold-to-slow meter, a timed
Defend against a shown wind-up, one Special. The mechanic comes from a mobile game the designer loved (Crusaders
Quest); we take the mechanic only, in our own look and words.

## Rules

- Public pages and public APIs only, at a polite rate. No logins, no paid data, no stealth browsers, proxies or
  captcha solving. A site that refuses is skipped: say so in the result.
- No personal data: keep review text, date, hours played and the vote. No user names.
- Quotes: at most 15 words each.
- Every number with its n and where it comes from (table or link, date). Under 20 = "too small", say it.
- "Not found" is a valid answer. No estimate written as if it were data. No praise.
- Game names in this brief are leads from Claude's memory: check each one exists, drop the ones that do not, and
  add what the search finds.
- One result file, `blocks_market_data_result.md`: per job one table and at most five lines under it. Jobs in this
  order; stop and report after job 3 so the designer can look before the rest runs.

## Job 1: is this mechanic on PC or console anywhere?

Sweep Steam, itch.io and the Switch shop for games where skills are blocks in a row or column and same blocks side by
side fire together. Search in English, Korean, Japanese and Chinese (the words players use for "skill block" and
"chain"). Include every Steam release of the original's studio (LoadComplete; "Crusaders Quest : Mini", "Hero Town",
"Merge Chess" were seen in a search): which of them has the block row.

Table: game, platform, year, price, reviews, % positive, uses runs of 1 / 2 / 3 (yes / partly / no), real time or
turns, one hero or a party, how you checked (store text, video, played), link.

## Job 2: do the original's players want it, and on PC?

1. The original today: still running, in which regions; downloads and revenue over the years from public estimates
   (name the source); where its players are, by language.
2. Reviews and forum threads of the studio's Steam releases: how many mention the original's block fights, and are
   they asking for it. Count, and five quotes.
3. Reddit and other open forums: threads asking for "games like" the original, per year, with votes; which games get
   recommended in the answers.
4. Why players left the original: the five most named reasons, with counts. Watch for "auto play made the blocks
   pointless" and for the gacha.

## Job 3: the nearest PC shelf, with its flops

New campaign `blocks`. A game is in when both hold: in a fight the player's main input is placing, matching or
playing pieces (not picking from a menu), and the game has RPG progress (levels or gear). Leads: 10000000, You Must
Build A Boat, Puzzle Quest, Ironcast, Hero Emblems, Crystal Crisis, Drop Duchy, Peglin, Backpack Hero, Dicey
Dungeons, Ballionaire, and from the database Slotbound, Spin Hero, Hell Maiden. Same hit and flop lines as the
rulebook (hits 100+ reviews, flops 5 to 30, paid only).

Mark each game: real time or untimed; short runs or a long campaign (20 hours or more); has a demo.

Tables, hits against flops, n in every cell:

- price band;
- short runs against long campaign;
- real time against untimed;
- share of negative reviews under 2 hours;
- the rulebook's complaint and praise groups, plus these: too hectic or stressful, tiring or repetitive, luck of the
  pieces, wants auto or skip, controls, nothing to do while waiting, too simple.

Then one line each: what the long-campaign games on this shelf have in common when they sell, and when they do not.

## Job 4: demo and wishlist numbers from first-hand sources

From `dev_postmortems` and from posts where a developer gives their own numbers (2024 to 2026, games at $8 to $15):

1. Pairs of "copies sold" and "reviews on that date": at least ten. Give the copies-per-review figure for each and
   the middle value. (Claude used 30, from second-hand pages.)
2. Demo to wishlists, Next Fest wishlists by size of game, wishlists to first-week sales: the figures with their
   source, as low / middle / high.
3. What share of list price reached the developer after the store's cut, refunds, discounts and regional prices,
   where a developer says so.

## Job 5: how fast are simple mechanics copied, and does it matter?

Eight to ten indie games whose hook was one simple mechanic shown in a public demo or prototype before launch. Leads:
Vampire Survivors, Balatro, Backpack Hero, Peglin, Luck be a Landlord, Brotato, Dome Keeper, Ballionaire, Vampire
Crawlers, Shroom and Gloom.

Table: game, first public demo, launch, first clear copy on Steam, copies within 12 months, reviews of the original
and of its best copy 12 months after launch. Then two numbers: in how many cases a copy out-sold the original, and
the shortest time from demo to first copy.

## Job 6: a sizing table for our game

Three cases from job 3's whole shelf, flops included (the 25th, 50th and 75th review counts), times job 4's
copies-per-review, at $9.99 and $12.99, with job 4's share reaching the developer. Ranges, not single figures. Say
which inputs are weak.

## Job 7: how the original kept its block row deep (facts, for our boss design)

From wikis and patch notes: what the original added on top of the row over the years and when; what its players named
as depth; what they named as the point where the row stopped mattering. Then ten ideas from any game where an enemy
acts on the player's pieces (locks one, hides one, plants a dud, steals one), each with the game it comes from.
Mechanics only: no names, pictures or text of those games go into ours.

## To bring back

`blocks_market_data_result.md` (the designer puts it in `docs/gemini/`), and answers in one line each to A, B and C
with the job and the number each rests on.
