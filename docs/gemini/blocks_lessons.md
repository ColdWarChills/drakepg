# Overnight work: what the nearest games got right and wrong

Paste this into the Antigravity chat that has `game_intel.db` (`C:\Users\Epic\Desktop\DataScrapeGames`), campaign
`blocks`. It runs unattended: no stops between jobs.

## What it is for

The block fight is decided and being built. The market work is done (`blocks_market_data_result.md`). Now the game
has to be good. This run collects what the games nearest to ours did well, what their players punished, what their
makers had to fix after launch, and the ideas worth adapting. Claude checks the result and the designer builds from
it, so facts with counts matter more than advice.

## Our game, as it stands (use only this)

- PC, Steam, mouse first. One hero who stays: levels, rolled gear, skill books. A cut-paper look.
- The fight is in real time. A row of six slots along the bottom; a new block comes in from the right about every
  3 seconds. The hero carries three kinds of block, one Special (a set pattern of three blocks) and one charm. Same
  kinds side by side join into a run of 2 or 3; one click plays the run, a longer run hits harder. The weapon swings
  by itself. Holding a button slows time, from a pool that refills. A timed Defend (a 1.2 second window, 6 seconds
  to come back) answers a wind-up the enemy shows. Potions.
- Around the fight: a road of rooms where the monsters come one after another on the same row, a boss at the road's
  end, loot (rolled gear, books), then the same road one step harder with a twist.
- What we fear, from your own job 3: "tiring or repetitive" (30% of negative reviews on the real-time games, 25% on
  the games with a hero who stays), leaving inside two hours (42% and 43%), "too hectic" (10%).

You may read these in the game's folder, and change nothing there: `docs/gemini/blocks_handoff_2026-12-12.md`,
`docs/gemini/blocks_skills_spec.md`, `docs/LOOP_STEP1.md` (the loot as built).

## Rules

- Public pages and public APIs only, at a polite rate. No logins, no paid data, no stealth browsers, proxies or
  captcha solving. A site that refuses is skipped: say so.
- No personal data: review text, date, hours played, the vote. No user names.
- Quotes: at most 15 words each.
- Every number with its n and its source. Under 20 = "too small", say it. "Not found" is a valid answer.
- A count made by keywords is checked by hand on 50 random matches; give the share that really say it.
- Never pool a cheap game with a well-made one. Mark every game: solo or small team or publisher behind it, price,
  and whether it looks like a weekend project. Give pooled numbers for the well-made games only.
- Say what the reviews say. What you think goes only into job 4, marked as yours.
- Names, text and pictures of other games never go into ours: mechanics only.
- Write each job into the result file when it is finished, so a stall keeps what is done. If time is left after
  job 4, go deeper on job 1 with the next nearest games; do not stop to ask.

## Job 1: what their players say, game by game

Every review, all languages, of these (nearest first; add any game you find that is nearer):

1. 10,000,000 (227580) and You Must Build A Boat (290890): real time, a hero who stays. The two nearest.
2. Flowstone Saga (1372000), ANTHEM#9 (2656490), Shovel Knight Pocket Dungeon (1184760), Underquest, CrossOver: Roll
   For Initiative: real time.
3. Creepy Redneck Dinosaur Mansion 3, Merge & Blade, Grindstone (1818690), Letter Quest Remastered (373970), Hero
   Emblems II (2417940), Puzzle Quest: Immortal Edition (3236710): a hero who stays or a long story.
4. For the fight only: reviews of Punishing: Gray Raven (4125930) that speak of its orb row, and the mobile reviews
   of the original that speak of its blocks (`blocks_cq_mobile_reviews`).

Tables, per game and pooled for the well-made real-time games:

- **Who plays how long:** median hours at review, and the share of reviews under 1 hour, 1 to 2, 2 to 5, 5 to 10,
  10 to 20, over 20.
- **When they leave and why:** negative reviews in each of those bands, with the two most named reasons per band.
- **The fight itself, named good:** what feels good (speed, joining pieces, reading ahead, a big play landing,
  the sound and the hit), with counts.
- **The fight itself, named bad:** too hectic; luck of the pieces; hands (strain, too many clicks); eyes (the
  player cannot watch the fight while working the pieces: count this one apart); controls on PC; unclear what
  happened; nothing to decide.
- **Tiredness:** what exactly is named (the same enemies, one best pattern every time, fights too long, too many
  fights, the hands), and the hour it first shows. Which games have the least of it, and what their players credit.
- **Weak enemies and farming:** do players ask for auto, skip or speed-up, for what, and after how many hours.
- **What kept the long players:** in positive reviews over 20 hours (or the top tenth by hours where few reach 20),
  what they name.
- **The end:** too short, the right length, wants an endless mode, wants a harder mode: counts.
- **Difficulty:** where the walls are named, and what players did about them (grind, a certain build, quit).

Under each table at most five lines.

## Job 2: what their makers changed after launch

For the same games: Steam news and patch notes of the first 12 months after launch. Every change made in answer to
players (a rule changed, an option or a mode added, a number moved a lot), with its date and the complaint it
answered.

One table. Then: the changes that two or more games had to make, and how many weeks after launch they came.

## Job 3: two lists of ideas to adapt

**3a. Things a player owns that change the pieces** (gear, charms, relics, weapons, passives). From public wikis of:
Peglin, Backpack Hero, Dicey Dungeons, Slice & Dice, Shogun Showdown, Dungeon Clawler, Die in the Dungeon, Astrea,
Drop Duchy, Slots & Daggers, Puzzle Quest, 10,000,000, You Must Build A Boat, the original (weapons, sigils, hero
passives that act on blocks), Punishing: Gray Raven (anything that acts on orbs), Reverse: 1999 and Sdorica.

At least 80, the same idea counted once. For each: what it does in one line; the game it is from; its sort (makes a
piece, changes a piece, holds a piece, moves or orders pieces, changes what a run of 2 or 3 does, changes the pace,
pays for a pattern, a risk for a reward); what it would be on our row, in one line, in our words; and whether that
game's players call it build-defining, plain or broken, where a wiki, a tier list or reviews say so. Plain
"+X% damage" effects are left out. Mark the ones `docs/LOOP_STEP1.md` already has.

**3b. What an enemy does to a player who works with pieces in real time.** From the original's bosses and challenge
modes, Puzzle & Dragons, Punishing: Gray Raven, Sdorica, Puzzle Quest, 10,000,000, You Must Build A Boat, Hero
Emblems, Grindstone, Dicey Dungeons. Your job 7 gave ten; these are new ones.

At least 40. For each: what the enemy does in one line; the game; its sort (acts on the pieces, a shield that asks
for a certain play, a timing ask, a change of pace, punishes a habit, helpers); how the player is shown it before it
happens; and what players say of it where found (fair, cheap, the best fight). Our rule: nothing is hidden, every
enemy move is shown before it lands.

## Job 4: the lessons, as one list

At most 40 rules for our game. For each: the rule in one line; the games and counts it rests on; the part of our
game it touches (the row, runs, the Special, the weapon's own swings, slow time, Defend, monsters, bosses, loot,
the road, the first hour); and one of two marks: "from the data" (two or more games, or one strong case with its
count) or "mine" (your own idea).

Then the ten mistakes we are most likely to repeat, given our fight as described above, each with the game that
made it and what it cost that game (reviews, a patch, a rating).

## To bring back

`blocks_lessons_result.md` in `C:\Users\Epic\Desktop\DataScrapeGames`, and the review tables in `game_intel.db`
under campaign `blocks`, so Claude can count them again.
