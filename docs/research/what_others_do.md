# What other people do (notes, not plans)

A place to keep what we learn from other people's threads, repos and videos, so the same idea is not weighed twice.

- Every idea gets a verdict: **Ahead of us** (they do it better than we do), **Same as us** (we already do it), **Not for us** (does not fit this game), **Later** (fits, but not while the work in hand is open).
- Nothing here is proposed or decided. A line moves to `docs/PLANS.md` only when the designer asks for it.
- "How sure" says what the claim rests on: a shown result, the author's own word, or nothing.
- New packs go on top, with the date.

## 2026-12-13: Gemini's wide research (players, screens, effects, lists for the block fight)

The designer asked for it on 2026-12-13 (brief: `docs/gemini/wide_research.md`). Gemini's answer is six files in `C:\Users\Epic\Desktop\DataScrapeGames\wide\` (on his PC, not in the repo, 290 KB) and three tables in `game_intel.db` (`wide_games` 619 rows, `wide_items` 9,780, `wide_sources` 17). Checked by Claude (Fable 5.2) the same day: every count run again in the database; 190 keyword matches read by hand with the review text around them; the game at `claude/unity-port` c338879 for "do we have this already"; three Sonnet checkers on the web for the Unity facts, the licences and prices, and the items said to come from other games' wikis.

### The short answer

- **One part is counted, the rest is written from the model's memory.** Part 1 and half of part 2 count words in Steam reviews. The 35 signs of a cheap screen, the 55 reference screens, all of part 3 (effects) and all of part 4 (lists for the fight) are what the model knows, with a link added per row that leads to a front page: all 60 "Reddit" rows link a subreddit's front page (Reddit refused it, as the brief expected), the wiki rows link a wiki's index, the 36 "reference moments" link a store page with no time in the video.
- **The counts are right; what they are said to mean often is not.** Every table number comes out the same from the database. Read by hand, about 11 of 25 random "loved" matches and 19 of 25 "hated" ones say what their row claims (Gemini's own check: 39 of 50 and 47 of 50). The rows nearest our fight are worse: a timed parry 5 of 12, hits that feel good 4 to 6 of 12 (the words were juicy, crunchy, meaty, punchy), "too hectic" 4 to 7 of 12, statuses that chain 1 or 2 of 8 (the rest: "combo system" in fighting games).
- **The shortlist says "from the data" on 49 of its 55 rows. Most are Gemini's own designs for our row** with a loosely related count beside them. Its first row, reactions across skills, rests on those 33 "combo" matches.
- **Still worth having** as four things: three findings from the reviews that do hold (below), a list of ideas for the fight (part 4), a starting kit for effects that costs nothing (part 3), and a checklist for screens (part 2).

### What holds

1. **Repetition is the first complaint, by a wide margin, in loved and disliked games alike.** 537 of the 5,532 negative reviews in the sample name it (10 of 14 read by hand are real), three times the next complaint (unfinished 167, forced grind 120, one-button fights 115). Same as the original's 30% in the market data. How sure: counted and read.
2. **What players call machine-made is the pictures first; the screens rarely, but then as proof.** My own count with a tighter net (words that mean made by a machine, not the computer opponent): 991 negative reviews in 362 games. They name pictures in 199, writing in 107, voices and music in 53, screens in 16. Of those 16, 13 are real, in 12 games, and they are the sharpest lines in the whole set: "obviously Claude coded UI", "all the menus look so Claude-y", "the UI itself is clearly AI build", taken as proof that the whole game is machine-made. So his belief does not hold as "the biggest tell" (Gemini is right there, though its own shares, 39% and 19%, come from a net that also caught a launcher and unit animations), and it does hold for a game whose code an AI writes, which is ours. **Both apply to us: our pictures are machine-made too, and that is the tell reviewers name twelve times as often.** How sure: counted and read.
3. **Loved small games are praised more often than disliked ones for four things, per review:** difficulty options (9.4 against 2.6 per 1,000 positive reviews), a log of things collected (8.7 against 3.0), hits that feel good (7.8 against 2.2), a fair price for the hours (9.8 against 5.2). How sure: weak. The disliked side has 5 to 12 mentions each, which the file itself calls too small, and the "feel" words are right less than half the time.

### What does not hold

- **"Loved small games are 3 to 9 times more likely to be praised for X."** Counted as the share of games with at least one mention, and the loved games have 33 positive reviews each in the sample against 10.5 for the disliked ones. Per review (the file prints it beside) most gaps close, and four turn round: a clear tutorial, difficulty tiers, strong build combinations and positioning are named more often in the disliked games.
- **"What keeps players past 50 hours."** 26 of the table's 30 rows are marked too small by the file's own rule. The Tower's "top driver" is 27 mentions, and of 12 read by hand 6 are a game that has such a mode, 3 are wishes for one, the rest "post-game".
- **"A hectic timer loses players in the first two hours."** 15 mentions over three groups, about 6 real. It neither shows nor clears the real-time risk. One real one is worth knowing: a real-time block game (Shovel Knight Pocket Dungeon) called "too fast and too frantic".
- **"The three review killers in RPG screens"** (bag 92, unskippable 65, scaling 52) are each under 1% of 11,518 negative reviews. Worth doing as plain good manners; they do not sink reviews.
- **"Ticking numbers, 205 mentions"** matched "numbers go up", the idle-game phrase.
- **"30 games most praised for their screens"** are games where 2 or 3 of about 30 sampled reviews mention the UI (a pool game and a VR rhythm game among them). Not a list to study.
- **"The row carried between rooms is already in our road design."** It is not: between stops the row starts fresh (`docs/LOOP_STEP1.md`, "What carries").
- **The "what players say of it" column in the enemy list** has no source at all.

### Screens (part 2)

- **Unity facts, checked against the 6.3 manual.** True: transitions in USS; Shader Graph for UI from 6.3 (URP only, which the file leaves out); crisp text with outline and shadow; small pictures inside text; Panel Settings that scale with the screen; 9-slice borders; SVG import built in; focus and move/submit/cancel events for keys and pad. Wrong or missing: `cubic-bezier` does not exist in USS (the named curves do, elastic, back and bounce among them); there is no `:pressed` (the states are hover, active, inactive, focus, disabled, enabled, checked); a custom cursor at run time needs a picture, the cursor keywords are for the editor; "no engine blockers" is too strong; two of its doc links are dead.
- **The numbers it pins on talks** (18 px text, 65 characters a line, 3 to 5 colours, 80 to 220 ms moves, 6 to 8 sounds) are the model's own. The talks exist (Humfrey and Younas at GDC 2018, "Juice it or lose it"), but nothing public shows them saying these numbers, and "the Wildfrost and Dicey Dungeons motion breakdowns" could not be found at all. Fine as rules of thumb; not as "the talk says".
- **The 55 reference screens** are 25 games (Wildfrost and Slay the Spire seven times each), linked to store pages that do not show the screen. Of 18 checked, 2 hold, 3 are wrong (Shogun Showdown and Slice & Dice are pixel art, not paper; no gear compare was found in Darkest Dungeon), 13 cannot be shown either way. Real screens per game are on interfaceingame.com.
- **The 35 signs and the 36 checks:** no row has a source that states it; 13 are marked as talk with a front-page link. They read as sound common practice. **Verdict: Later, as a checklist** for a pass over our screens; not checked line by line against our game here.

### Effects (part 3)

- **What it is:** general craft knowledge, sound in the main, with the sources added afterwards. Of 72 claims checked on the web, 25 hold, 7 are wrong, 6 look invented and 34 cannot be shown either way. Every frame count and millisecond in its craft rules is the model's own. The 36 "fight moments" are store pages, so none is a reference one can open and look at.
- **What we already have** (unity-port c338879): a hit freeze (`Fx.HitStop`), a white flash on the body, shake, and in the block fight squash, recoil, tilt, lunge and a slow breath on the fighter (`BlockEffects`), flat status looks, our own small particle code (`FxParticles`). So its first pick, "one manager for freeze, flash and shake, the biggest gain per day", is **Same as us**.
- **What we do not have:** Unity's own Particle System (0 files), a trail or arc on a swing (0 files), any screen-wide pass, any texture for effects (everything is drawn by a shader or by code).

| Idea | Verdict | Why, and how sure |
| :-- | :-- | :-- |
| Every effect in layers (a bright core, a glow, quick sparks or paper bits, slow smoke, a mark left behind) and in three beats (wind-up, a peak of a frame or two, a quick fade) | **Ahead of us** | The plain answer to "thin": ours are mostly one shape per effect. A way to build each effect, nothing to buy. Common craft; the named sources do not say it in these words. |
| Unity's Particle System drawn through one shared paper shader (two or three flat tones, our rim, a colour ramp per element), fed with free grey textures | **Ahead of us, to be tried in a real fight before it is believed** | Free and legal for a paid game: Kenney's Particle Pack (CC0, 80 textures), Brackeys' VFX Bundle (CC0), part of Unity's own flipbook set (Unity's blog says "some of these sequences" are CC0). Whether it reads as our paper is untested. |
| An arc or a trail on the weapon's swing | **Ahead of us**, small | Trails sort with sprites; the manual confirms it. |
| Paper bits that flutter and move at 12 to 18 pictures a second | **Later** | Fits the cut-paper look. The "breakdowns" it cites do not exist: the model's own idea. |
| Screen-wide passes: a ring on a clean Defend, a tint while time is slowed | **Later, with care** | Unity's full-screen pass is not documented for the 2D renderer and has open bugs there in 6.3 (half the screen, an error with the default render path). |
| A blink, and cloth or hair that sways by a shader, on a single painting | **Later** | Breath, squash, recoil and tilt we have. |
| Splitting a painting into layers by machine, for rooms with depth (Qwen-Image-Layered, Apache 2.0) | **Later, unproven** | The model is 20 billion parameters and needs a squeezed version to fit 16 GB; the failures the file "reports" have no source. |
| PVFX Foundry (CC0, 353 flipbooks) | **Not for us** | Pixel-style at 96 px, and its page carries an "AI Assisted" tag. |
| PrimeTween | **Not for us** | Not MIT as the file says (its own licence, free for games), and we have our own `Anim`. |
| SpriteMancer, Spine, EmberGen, Live2D | **Not for us now** | Nothing here needs buying. SpriteMancer is about $25 to $30 in early access, not $19.95, the file's store link is another app, and its page states no terms for what you make with it. |
| FLUX Fill for filling holes behind cut layers | **Not for us** | Non-commercial licence; the file lists it beside the free ones. Of Depth Anything only the Small model is free for paid work. |

Also wrong, and of no weight for us: "VFX Graph cannot be lit by 2D lights" (the manual shows how); two of the ten packs could not be found at all.

### Lists for the block fight (part 4)

- **What it is:** 135 ideas already written for our row. As ideas, the most useful part of the run. As research it is not what it says: of 44 player items checked, 21 exist roughly as described (half of them loosely), 14 have a real name and a wrong effect, 6 look invented; of 25 enemy moves, 7 hold in general, 12 are wrong, 4 look invented. The columns "how it is shown before it lands" and "what players say of it" are the model's own writing, and four of the nine source games are turn-based with no wind-up at all. Worst rows: 10,000,000 and You Must Build A Boat (none of ten holds). So each idea is judged on its own, never as "game X proved it".
- **Same as us already:** a feed weighted toward one kind (Heavy Pouch), a pair to open with (Scout's Horn), "after a three, the next block is the same kind" (Echo Stone), a Special that drops blocks (the wand), a block kept aside and a block thrown away, slow time paid back by a clean Defend and by big runs, a monster that runs off with treasure (the Lucky Impling, in the old fight).
- **Fits and is new** (my picks, not data; **Later**, one at a time, each played before the next):
  1. **A clean Defend pays into the row:** the next single block hits as a three, or a block arrives. True to its source (in Punishing: Gray Raven a perfect dodge makes the next orb count as three). It ties our two halves, the Defend and the row, together.
  2. **A block of another kind played right after a three does something extra.** True to the original (one hero's skill block fired right after an ally's chain of three). The reactions idea, for the fourth time; see the outside review in `docs/PLANS.md`.
  3. **Enemies whose armour asks for a size of run:** one that only a three gets through (true to Grindstone, where a number over the head says how long a chain it takes), one that needs separate small hits. Teaches the row without a word.
  4. **An enemy cast that a run of two or three interrupts** (a heal, a call for help), on the cast bar we already draw.
  5. **A slot framed by the enemy** (ice, vines), the block still visible, freed by playing next to it; and **one kind swept from the row after a countdown**, spend it or lose it. Both the model's own designs; nothing like them was found in the games named.
  6. **A status the player burns a single on:** the next play is halved, or the next hit is dodged. True to Dicey Dungeons.
  7. A block that changes kind on a trigger; a wild block every so often.
- **Not for us:**
  - Singles made as good as threes as a standing rule (every third single counts as a three; pairs act as threes). That is how the original's row stopped being read (job 7 of the market data). The file's own example for it is one of the rows the checker found wrong.
  - The row carried from fight to fight: decided otherwise in step 1 of the loop.
  - More to read per second on a six-slot row in real time: runs of four, a slot that mirrors another, a row cut to four slots, blocks that cost gold, a build that never slows time.

### For the next brief to Gemini (mine)

- Ask for the exact page behind every row. A row that links a front page is the model's memory, whatever the file calls it.
- Ask it to save the ids of the rows it checked by hand, so the check can be read. Its "39 of 50" could not be.
- Rates per review, never per game, when two groups have different numbers of reviews.
- Keep "what is true in other games" and "what we could do on our row" in two columns that never mix.

### Open facts

- Whether Unity's Particle System behind one shared shader looks like our paper in a real fight: untried.
- Our screens against the 36 checks: not done.
- How much a visible "made with AI" note on the store page costs a game of our kind: the tables hold 152 games that disclose it; not counted.

## 2026-12-12: ten Reddit threads and four GitHub repos

The designer saved them on his PC (`Music/reddit_for_claude/`, not in the repo) and asked for a sanity check: is anything useful, what do others do better than us. Read by Claude (Fable 5.2) against the Unity game at `claude/unity-port` 3238d8a and `docs/PLANS.md`. Also read from the web: six of the animation skill's own reference files. Not read: GameAssetStudio's code, the scraping skills themselves, mesh-jig's guides, the screenshots.

### The short answer

Most of it we already do, or it does not fit. Seven things other people really do better:

1. **The look is written down before anything is drawn** (rules that can be checked, a "leave as it is" list, dated rulings). We draw first and rate after: of 309 gear pictures 225 were "No".
2. **Art is judged inside the game, next to the rest.** We rated ours on a plain dark page (`scripts/rate_art.py`), so even the 84 that passed are unproven in a room or a fight.
3. **A look choice comes with an in-between** (today, half way, full). We show old beside new.
4. **Animation is checked by a script that measures, plus a written list of every fault a person caught.** Ours is checked by eye, and the list of his catches (weapon in the wrong hand, size drift, jumps, pixels) lives only in Claude's memory on his PC.
5. **The notes every chat reads stay tiny, and rejected ideas are one list.** Our PLANS is 183 KB after its diet; rejections are spread over PLANS, the hero lessons and Claude's memory.
6. **"Nothing changed" is proven, not said**: the final state of seeded runs is hashed before and after a change. A bug fix comes with a test that fails on the old code.
7. **One developer showed his game to strangers two weeks in.** Nobody outside has seen ours.

One warning that fits us: with AI, adding is cheap, so games end up with many thin systems and no fun core ("deepen before adding"). We have the guild, the Spire, Sigils, rework, sets, perks, books, the bank and the coach, the designer's own "we still lack items, coherancy, metaloop" (2026-11-27), and the fight itself is being rethought. The blocks test is the right kind of answer: the scary question first, alone.

Where we are level or ahead:

- One rules file every chat reads, with how the designer works (`CLAUDE.md`); one job per chat; rules for chats working side by side; files staged by name.
- Seeded dice (`Rules/Rng.cs`); versioned saves with kept save files and a test that loads them (`docs/SAVE_FORMAT.md`).
- A bot that plays the whole story (`Editor/Playthrough.cs`), and a play record with his own F11 notes from real sessions (`Game/Core/PlayLog.cs`). No thread has the second.
- A second model as an outside reader, every point checked before use.
- Looks tried behind a switch that is off (`Stage3D.On`).
- Pictures and sound made on his PC with clear licences (Qwen, ACE-Step, MOSS). GameAssetStudio is nearly the same stack with a web page on top.
- Gear that swaps on the hero in every move, at almost no token cost (the pinned doll on ready-made clips).
- Market data: his database of 2,419 games is far past anything in these threads.

### Source by source

**1. "What I've learned making games with AI coding agents", part 1 (u/Sirramza, r/ClaudeCode).** A developer since 2004 who directs and does not read the code. How sure: twenty years of studio habit, his own word; no AI-made game of his is shown, and he says those are for friends.

- Status file of about ten items, oldest dropped; his grew to 155 KB and agents choked. Decisions and lessons in a folder with a one-line index, read only when the work touches them. Helpers told to "read the whole file first" ran out of room. **Ahead of us.**
- A decision log with the rejections, in his words, with dates. **Ahead of us** (ours is scattered).
- Lessons as written rules in the repo, one or two lines each. **Ahead of us**: ours are in Claude's memory, which Gemini and browser chats cannot read.
- Proof, not "done": a bug fix with a test that fails on old code; hashes of every test's end state for a change that should change nothing; a benchmark that counts what it exercised; read a check's last line, not its exit code. **Ahead of us** on the hashes; the rest we partly do.
- Each phase has an exit test the designer checks himself, and a list of what is out. **Same as us** for the blocks test (its PLANS entry has both), minus the one question he answers after playing.
- Look changes behind a switch, off by default; the switch is removed once the look has shipped. **Same as us**, except nobody removes old switches.
- Write down what did not help, so the next chat does not try it again. **Ahead of us** outside the hero lessons.
- Only the designer makes rules; an agent that saves rules alone turns "the blue button" into "he hates red". Worth remembering for Claude's memory notes.
- "Never push", a version and changelog line per change. **Not for us**: his ruling of 2026-12-06 is commit and push without asking.
- A file over 3,000 lines or a function over 300 fails a check. **Later.** Today `BattleScreen.cs` is 3,997 lines, `RoomScreen.cs` 3,901, `Paper.Solid.cs` 3,020; the fight screen may be half replaced by the blocks decision, so not before it.

**2. Part 2, art direction (same author).** How sure: his own word, no pictures. It is the best fit of the pack, because it describes our problem.

- Why AI games look glued together: every piece is fine alone, made in its own session, judged alone, nicely framed. His tells include "very detailed characters next to plain boxes". Ours, as PLANS records it from the designer's words (2026-12-06): detailed painted monsters in flat cut-paper rooms; add the paper-doll hero and the hand-made UI and that is four looks (Claude's count).
- Before fixing anything: three directions to pick from (what it is made of, the feel, references, one line for and one against), then rules for the one picked, then a "kept as they are" list so nothing liked gets "improved". **Ahead of us.** We have pieces of this (stickers 2026-12-08, flat clean UI, rich towns, no 3D-looking characters, UI by hand), never in one place.
- Rules turned into numbers a test checks (colour measured as drawn, real sizes). **Ahead of us.**
- Everything photographed the same way, rated fits / borderline / misfit, ranked by how often it is on screen, fixes that cover many pieces first. **Later**, chapter 1 only. Our "rooms first, gear after" already follows the ranking.
- One change at a time behind a switch, full size from the game's own camera plus close-ups; three columns: today, half way, full. He picks "half way" most. **Ahead of us.**
- A look split into dials (sky, effects, surfaces, shading, colour pass) so "less of that one" is cheap. **Ahead of us.**
- Judge art in the game, never on a white sheet: a batch that looked great on a sheet felt "from another game" in place. **Ahead of us** (see 2 in the short answer).
- An upgrade raises the bar for its neighbours; list what now looks worse. Check every state (hit, dying, far away). **Same as us** in spirit (the paper checks), not written.
- Tell kinds apart by shape first; a colour has one job and is checked against what is behind it. Fits our open "a dark boss melts into a dark room".
- Effects caught in stills by playing them at 0.4 speed; motion needs a clip. **Same as us.**
- Night, weather, 3D frame cost: **Not for us.**

**3. `spine-hero-skill` (enoch3712; thread "Adding insane events to my game", 644 upvotes).** A hero animated from one painting: cut into parts on a Spine skeleton, each move written as code by a model. How sure: a shown result people liked, though they read it as Darkest Dungeon and noted silly movement; built on one game, and its limits are stated honestly.

This is the same family as our failed tries of 2026-11-21 to 11-25 (`docs/HERO_ANIMATION_LESSONS.md`), but it has what ours lacked:

- **Hidden parts:** the image model redraws the whole figure in the same pose with the thing in front removed ("without the shield", "body without arms"); that redraw is lined up on the painting and colour-matched, and only the hidden pixels are taken from it. We concluded the image model could not draw hidden parts; we never asked it this way.
- **Every part bends** (a grid with weights: coat, beard, each leg at the knee). Ours bent only the sleeve.
- **Few keys on smooth curves, as offsets from the standing pose,** with a hard stop at each hit. Ours had every value jumping each frame.
- **Timing from a video of the hero's own picture, as a small beats file** (when each foot lands, how long a wind-up lasts). Never traced, never used as frames.
- **The standing pose is approved first and frozen;** the idle next; then moves.
- **Fast big blows are a few whole-figure drawings, cut between, never blended,** with the gear still on bones so it swaps. A table decides: a pose that is held and looked at goes on the rig; a pose the parts cannot reach, seen briefly, is drawn. This matches our own lesson (a turn in depth needs a drawn pose) and our drawn key poses.

What it costs, by its own count: about 0.5 million tokens for a move that passes first time, up to about 2.5 million; an idle, a walk and one move about 1.5 million if all pass at once. The rig builder and the capture are not in the repo and are, in its words, most of the work. It needs Spine's runtime, which needs a paid Spine licence, or a rewrite onto Unity's 2D Animation.

Verdict: **Later**, as knowledge. The hero is settled as the pinned doll (his yes, 2026-11-30). If the hero or the monsters are reopened, read its `rig.md`, `moves.md` and `reference-video.md` first.

Its checks are **Ahead of us** and need no rig change. `DollTest` already steps a seeded fight and writes frames and `track.csv`:

- Measured by a script, no model judging the numbers: last frame against first (a move ends back at rest, an idle loops); feet do not drift in an idle; a foot does not slide during one ground contact (2 px at a 350 px hero); the body travels as fast as the feet push; no limp; the biggest change between two frames against the usual change (a jump); see-through cracks inside the figure; anything drawn past the hero's box (a raised weapon cut off flat).
- The capture must give the same numbers twice, and a clip broken on purpose must fail.
- A pass is the ticket to a look, not a verdict: "the gate cannot see paint".
- For the look: strips of every 4th frame at one fixed crop so drift shows, feet and head at 2x, last and first frame side by side.
- The faults list, in short: a new part painted softer than the rest; torn edges where a part was split; feet sliding in as stiff pieces; a far-side limb cloned from the near one, or as bright as it; a gap between pieces that should touch; a patch of wrong colour in motion; clothing moving as one block; one part at different sizes in different drawings (reads as a flicker); flecks that come and go; a prop not held or floating at arm's length; feet sinking or floating; a stance with no breathing. Each line says how to see it.
- A fist drawn with a slit for one weapon shows background with any other: draw the fist closed.
- Stop rule: three rounds, then three more that start by naming the shared cause, then ask the designer.

Rules for a timing video (useful if we make one with Wan 2.2): the hero's standing picture on flat light grey as the first frame; one action, 4 to 8 s; camera fixed, same size all through; the side view held, the body never turning; legs never cross; props held the same way; for a loop the same picture as the last frame, and cut the last half second.

**4. `GameAssetStudio` (JaySpiffy, MIT; 291 upvotes).** A web page, a command line and 126 MCP tools over ComfyUI: Qwen-Image, Qwen-Image-Edit, BiRefNet cut-outs, Wan 2.2 video, ACE-Step. How sure: the author's own demos; nobody in the thread shows a game made with it.

- Its headline (four- and eight-direction walk cycles, tiles, pixel art, Godot export) is for top-down and pixel games. **Not for us.**
- The stack under it is nearly ours. **Same as us.** The one thing it has that we lack is local video (Wan 2.2, Apache 2.0, about 35 GB more), which is what a timing video needs. **Later.**
- MiniMax H3 (he holds MiniMax's written permission): its extra over Wan is sound made with the motion, which MOSS already covers; it adds 39 GB and asks for 64 GB of RAM. A timing video never ships, so the licence does not decide anything.
- 2D normal maps: see "Where the brief went wrong".
- Installing it means Docker, 70 GB or more of models, and 126 more tools in every chat. **Not for us.** Its equipment-slot rig may be worth a read when gear is drawn piece by piece.

**5. "Project C.A.R.L." itch.io numbers (u/MrDankyStanky, two posts).** A free demo two weeks into development: 63.6k downloads after a month, 152k after two and a half, $2,633 in donations, a Patreon past 2,000 members with the $25 tier the most popular. How sure: his screenshots, one case; a commenter doubts the rates.

- The downloads came from clips: two Instagram videos near half a million views, 5.5 million in a month, 3,000 people in his Discord before the demo was out. A commenter calls him a "content machine". Itch was where the file sat, not where the players came from.
- His art, sound and models are made by people; only the code is AI, and he says so up front. Ours is the other way round, and our own research has AI art at about half the reach.
- **Ahead of us** at one thing: strangers saw it early. **Later** for us ("first make a game the designer enjoys", 2026-10-26). What carries over is the test, not the funnel: can one fight be understood from a 15-second clip with the sound off.

**6. Nano Banana 3 thread.** Claude writes the prompt for the image model; HUD mock-ups; effect animations; see-through stills are new, see-through animation is still unreliable by the comments. How sure: one small demo. **Same as us** for the prompt chain; AI-made UI is against the 2026-10-17 rule; effect flipbooks would clash with effects drawn in code in the paper look. **Not for us.** The top comment is again "make sure it is one style with the rest".

**7. `awesome-web-scraping-skills` (48 skills).** A ranked list, kept by a scraping vendor, mostly paid services and tools for getting past bot checks. **Not for us now**: the 2026-12-05 read of his data says more of the same no longer moves the answers, and the four small holes are for the Steam step; Steam's own public review endpoint covers them. Claude does not get past bot checks. Installing dozens of strangers' skills is also a risk.

**8. Modular 3D armour, 34 sets (u/GastonSaillen).** Gemini draws the views, Tripo makes the model, Blender fixes seams. **Not for us** (no 3D). Two ideas carry: armour generated without the body, to given measurements, in batches (fits gear drawn on the doll's own piece canvases); a glow that shows the upgrade level on the worn piece. We have the Sigil glow (`Game/Fx/FxSigil.cs`) and no "+9" levels; our data has gear upgrading liked less than average, so no new upgrade system for the sake of a glow.

**9. "Why is Claude so bad at model creation" and `mesh-jig`.** The answer that won: do not make the chat model build art by hand; give it the specialised model and let it run that. **Same as us.** From `mesh-jig`: fix the reference, the crops and the camera before comparing tries, and keep "latest", "best by the numbers" and "picked by eye" apart. A small good habit for art trials.

### Where the brief that came with the pack went wrong

- **2D normal maps as an easy win.** They make flat art read as embossed or 3D, against "no 3D-looking characters" (2026-10-16) and the sticker look he likes; the scripts use no 2D lights today. Depth here comes from layers and shadows (the paper theatre test). Claude's read on looks; one monster as today / half way / full would settle it cheaply if he wants to see it.
- **Scraping skills as an easy win.** See 7.
- **The itch funnel.** It left out that the art was made by people and the players came from Instagram.
- **The licence as the question for MiniMax.** The question is whether we need video at all: only for timing, and Wan does that.
- **The animation skill's checks as something new to add,** without noting that we tried this kind of rig and closed it, or that the doll already records what a check needs.
- **Missed:** "deepen before adding"; the glued-together diagnosis; "judge art in the game"; the half-way column was listed but not why it works (the AI goes too far or not far enough).

### Open facts

- Whether the art we rated on the plain page holds up in a room or a fight. Nobody has looked.
- Whether Wan 2.2 holds a flat paper hero's side view for 4 to 8 seconds. Untried.
