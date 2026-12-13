# Wide research: what players love and hate, a UI that does not look generated, effects and 2D workflows

Paste this into the Antigravity chat that has `game_intel.db` (`C:\Users\Epic\Desktop\DataScrapeGames`). New
campaign: `wide`. It runs unattended, over more than one night if needed. It replaces the brief "blocks_lessons",
which was never run.

## What it is for

The designer's words (2026-12-13): the games nearest to ours teach little, because our fight is unusual. He wants a
wide look instead: what people love and hate in paid games; design decisions worth adapting that make a game
richer; workflows, effects above all ("we lack vfx very hard") and 2D work in general; and UI and UX, which he
calls the loudest sign of a machine-made game.

Claude analyses what you bring back and the designer builds from it. So the evidence you collect matters more than
your summary of it: every claim must be countable again from a table.

## Our game and how it is made (use only this)

- PC, Steam, mouse first, $9.99 to $12.99. One hero who stays: levels, rolled gear, skill books, grinding and
  builds. Roads of rooms with a boss at the end, a town, loot, the same road again one step harder.
- The fight is in real time: a row of six slots, a new block about every 3 seconds, three kinds of block per hero,
  same kinds side by side join into a run of 2 or 3 and one click plays the run. The weapon swings by itself. A
  button slows time. A timed Defend answers a wind-up the enemy shows.
- Who makes it: one designer and AI coding agents. No artist, no animator, no effects artist.
- Engine: Unity 6.3, URP, one camera. Flat cut-paper pictures standing in a space with depth. No 3D models.
- Pictures: made on his PC (ComfyUI, Qwen-Image, a 16 GB RTX 5070 Ti). The hero is a paper doll of pinned pieces
  that follows ready-made motion clips. Monsters are single paintings.
- Effects today: 18 hand-written shaders and sprites moved by code (paper tears, folds, bursts, status marks). No
  Particle System, no VFX Graph, no trails, no flipbooks. They are thin.
- UI today: UI Toolkit, built by hand in flat cut-paper shapes. A rule: the UI is never AI-generated.
- His taste: flat clean shapes, sticker-like cut-outs with a rim, rich warm towns; not mobile-looking, no grain.
- Money: free or open tools, or a one-off licence under about $100. Every tool and asset comes with its licence and
  whether a paid game may use it.

## Rules

- Public pages and public APIs only, at a polite rate. No logins, no paid data, no stealth browsers, proxies or
  captcha solving. A site that refuses is skipped: say so, no workarounds.
- Reddit refused your script on 2026-12-12. Find threads by ordinary web search and open them as normal public
  pages. If they refuse too, skip Reddit and say so.
- Epic's store has star ratings and poll tags, no written reviews: report what it shows, invent nothing.
- No personal data: text, date, hours played, the vote or the score. No user names.
- Quotes: at most 15 words each.
- Every number with its n and its source. Under 20 = "too small". "Not found" is a valid answer.
- A count made by keywords is checked by hand on 50 random matches; give the share that really say it.
- Three tiers of game, never pooled: **A** loved and big (1,000+ reviews, 90%+ positive); **B** small and loved (50
  to 999 reviews, 90%+); **C** made with care but disliked or ignored (under 70%, or under 50 reviews with a
  trailer and a demo). Weekend projects and asset flips are left out of all three.
- Say what the sources say. What you think goes only where a part asks for it, marked "mine".
- Names, text and pictures of other games never go into ours: mechanics and methods only.
- Change nothing in the game's folder.

## How to work, for every part

1. **Sources first.** List where you will look and how much each holds. Write it to `wide\PROGRESS.md`.
2. **Collect** into the table `wide_items` in `game_intel.db`: one row per named thing, with part, source kind,
   link, game, tier, love or hate, area, hours played or votes, the thing in one line of your words, the quote.
3. **Group and count** from that table only.
4. **Check by hand**, as the rules say.
5. **Write the part's file**, add a line to `PROGRESS.md`, go on to the next part. Do not stop to ask.

Part 1 gets about a third of the run. If it is not finished by then, write what you have, do parts 2 to 5, and
come back to it. A later night continues from `PROGRESS.md`.

## Part 1: what players love and hate in paid games

**Where.** First `game_intel.db` as it is (about 173,000 reviews of about 2,800 games). Then, for games it lacks:
Steam reviews; itch.io comments and ratings for small games; GOG reviews; Metacritic user reviews; Epic's ratings
and poll tags. Then Reddit threads where players speak in general: the small detail that made them love a game;
what every RPG or loot game should have; what made them stop in the first hour; what makes a fight feel good;
grinding they enjoyed and grinding they hated; hidden gems and why; refund stories. Leads: r/patientgamers,
r/truegaming, r/gamedesign, r/rpg_gamers, r/JRPG, r/roguelites, r/incremental_games, r/indiegaming,
r/ShouldIbuythisgame, r/gamedev (postmortems), r/DestroyMyGame.

**Which games.** Paid, $5 to $25, on PC: RPGs, action RPGs, loot and build games, roguelites, puzzle or card fights
with RPG growth, incremental games with fights, 2D adventures. At least 150 games in each tier where the kinds
allow.

**What to collect: named things.** A named thing is a specific decision, feature or touch a player points at. "Good
combat" is not one. "Enemies show their next move", "one key sells all junk", "the shop restocks after each boss",
"the death screen shows what killed you" are. Areas: the first hour and teaching; the fight (feel, clarity, speed,
depth); growth and builds; loot and drops; grinding and repeat play; the world between fights (town, map, people,
secrets); goals and the long game (collections, records, harder modes); respect for the player's time (speed-up,
skip, auto, save, retry); difficulty and options; surprise, humour and charm; small touches; UI and controls; look,
effects and sound; price and length.

**Tables** (count of mentions and count of games, by tier):

1. The 100 most loved named things.
2. The 100 most hated.
3. What tier B has that tier C lacks: the things that make a small game loved.
4. What reviews over 50 hours name (what keeps people) against negative reviews under 2 hours (what loses them).
5. Reddit: the 60 most named things, by threads and votes.
6. Grinding: 30 things that make repeat play pleasant, 30 that make it a chore.
7. The 50 smallest things that get named: touches that look cheap to build (your guess, marked as a guess).

## Part 2: UI and UX

The designer believes UI and UX are the loudest sign of a machine-made or cheap game. Test that first.

1. **Is it true?** In `game_intel.db`, games that disclose AI (`steam_ai_disclosures`) and games called "asset
   flip", "AI" or "slop" in reviews: what do the negative reviews name, in order (pictures, UI, writing, voices,
   bugs, store page)? Counts. Then the same from Reddit and Steam discussions: how players say they spot one.
2. **The signs.** At least 30 signs of a cheap, generic or generated UI, each with a count, an example game and a
   link. From reviews, r/DestroyMyGame, "roast my UI" threads, developers' own talks and articles.
3. **Who is praised.** The 30 paid indie games whose reviews praise the UI or UX most (share of positive reviews
   that do, n given), and what exactly is named.
4. **What sinks reviews in RPGs and loot games:** inventory, compare, sell, sort, tooltips, clicks, mouse travel,
   hotkeys, text size, scaling, confirm boxes, shop flows, things that cannot be skipped. Counts.
5. **Feel.** What players say when a UI feels good to touch (numbers that tick, cards that wobble, a chest that
   opens, sound on every press): the games, the words, the counts.
6. **Reference screens.** For each screen we have (fight HUD with a row of pieces, inventory with compare, shop,
   build screen, map, loot reveal, level up, end-of-fight sheet, main menu, settings, tooltips): five screens from
   shipped games with a flat, paper, cut-out or sticker look, with a link (Game UI Database, Interface In Game, a
   store page) and one line on what makes each work.
7. **How small teams get there.** The steps a UI goes through to look designed (type sizes, a spacing unit, colour
   roles, one icon set, every state of every control, motion rules, a sound per action), each from a named talk or
   article, with the link. Then what Unity 6's UI Toolkit can and cannot do for each (transitions, custom shaders,
   fonts, scaling from 1080p to 4K, a gamepad), from Unity's own pages.
8. **A checklist:** at most 40 checks a screen must pass before it stops looking generated, each traced to a
   source above.

## Part 3: effects and 2D workflows

**3a. Effects in flat and cut-paper games.** Fifteen shipped 2D games with a flat, cut-out or paper look. For each:
what a hit, a spell, a status, a death and a reward look like, how it was built where the makers say (drawn frames,
particles, shaders, meshes), and links (a devlog, a talk, a breakdown, a trailer with the second).

**3b. Workflows one developer without an artist can run in Unity 6 URP.** At least ten, each with: tools, licence
and price; the steps; time per effect where someone reports it; what it does well and badly; a tutorial or
breakdown; a game that shipped with it. Include: Particle System with Shader Graph and a few textures (noise,
masks, colour ramps); frame-by-frame flipbooks drawn by hand; flipbooks made in a simulation tool; flipbooks keyed
from a local video or image model, with reported results and failures; shapes drawn in shaders, which is what we
do now; VFX Graph with the 2D renderer, as Unity 6 supports it; trails and mesh slashes with scrolling textures;
full-screen passes (flash, shockwave); hit stop, shake and slow motion.

**3c. The craft.** What effects artists teach, as rules with sources: timing in frames (build-up, the hit, the
fade); a shape language per element; value before colour; layers (core, glow, sparks, smoke, leftovers); staying
readable over a busy background; clarity for play. Sources to start from: Riot's public effects style guide,
realtimevfx.com, talks on Hades and Dead Cells, "Juice it or lose it", "The art of screenshake".

**3d. Each moment of our fight, with references.** A block comes in; blocks join; a run of 1, 2, 3 fires; the
weapon swings; the enemy winds up; a clean Defend; a hit taken; a status goes on and off; the Special; a kill; loot
drops; a level gained. For each: three examples from shipped 2D games (link and second). References only, no
designs.

**3e. Raw material:** texture and flipbook packs worth using, each with its licence.

**3f. Life in still pictures.** How shipped 2D games make one painting feel alive: breathing by bending a mesh,
wind, layers inside one picture, blinks, springy parts, squash and stretch, smears, hit reactions. Tools with
licences (Unity 2D Animation, Spine, DragonBones, others). Then the ways people split one painting into layers or
give it depth with local models, with their reported results and failures.

**3g. Rooms.** How flat-look games make a still room feel alive and deep without 3D lighting: moving layers, light
shafts, dust, fog cards, shadows, colour per room. Ten examples with links.

## Part 4: two lists for the block fight

**4a.** At least 80 things a player owns that change the pieces (gear, charms, relics, weapons, passives), from
public wikis of Peglin, Backpack Hero, Dicey Dungeons, Slice & Dice, Shogun Showdown, Dungeon Clawler, Die in the
Dungeon, Astrea, Drop Duchy, Slots & Daggers, Puzzle Quest, 10,000,000, You Must Build A Boat, Balatro, the
original mobile game, Punishing: Gray Raven, Reverse: 1999, Sdorica. For each: what it does; the game; its sort
(makes, changes, holds or moves a piece; changes what a run does; changes the pace; pays for a pattern; a risk for
a reward); what it would be on our row, in one line; and whether that game's players call it build-defining, plain
or broken. Plain "+X% damage" is left out.

**4b.** At least 40 things an enemy does to a player who works with pieces in real time, beyond the ten of your job
7. From the original's bosses, Puzzle & Dragons, Punishing: Gray Raven, Sdorica, Puzzle Quest, 10,000,000, Hero
Emblems, Grindstone, Dicey Dungeons. For each: what it does; the game; how the player is shown it before it lands;
what players say of it. Our rule: nothing is hidden.

## Part 5: the shortlist

- At most 60 things worth adapting, from all parts. For each: one line; the evidence (part, table, counts); the
  part of our game it touches; a size guess (days, weeks, months, marked as a guess); and "from the data" or
  "mine".
- The ten signs most likely to make our game look machine-made, by the evidence of part 2, with what removes each.
- The five workflows of part 3 you would try first for a game made as ours is, and why, marked "mine".

## To bring back

In `C:\Users\Epic\Desktop\DataScrapeGames\wide\`: `PROGRESS.md`, `1_players.md`, `2_ui.md`, `3_effects_2d.md`,
`4_block_lists.md`, `5_shortlist.md`. Each file opens with at most 15 lines of what was found, then the tables.
The tables `wide_items` and `wide_sources` stay in `game_intel.db`, so Claude can count everything again.
