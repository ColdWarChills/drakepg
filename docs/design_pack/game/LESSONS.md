# Lessons: what was tried, what failed, what worked

Last checked: 2026-12-16 for the new opening. Older notes use a9cdf32c.

"Turn-based" marks tests before the 2026-12-12 pivot. Historical results are from the records below. Reruns not checked.

## How the hero moves

- **Tried:** bones bending one finished hero picture (2026-10-18); our own jointed hero cut from a painting, with poses typed as numbers (2026-11-21 to 11-23); our hero repainted onto a ready-made animated skeleton (2026-11-25); a few drawn poses switched in one frame (2026-11-22).
- **Result:** sleeves smeared and trousers tore. Bent poses that passed Claude's own checks got "So nothing was good." (2026-11-18). The switched poses got "it snaps instantly backwards, not fluent" (2026-11-22). The repaint passed every technical check and still looked "unappealing" (2026-11-25). Then a pinned paper doll, the designer's own pick, with each piece drawn whole and gear per piece, got "Okay, looks great." (2026-11-30). It is the hero in the game now. Until then the drawn hero, moved by a few drawn key poses, had carried the game since October; it was kept on 2026-11-26 because nothing had beaten it.
- **Rule:**
  - Pieces are drawn for the rig, never cut from a painting.
  - Motion is made by eye on smooth curves, or comes from a ready-made clip, and stays flat (no twist in depth).
  - Judge motion and clothes apart.
  - Passing technical checks says nothing about appeal. Put a still beside today's hero, same height, enlarged 3x.
  - When he suggests a fix, build that fix on the thing he looked at before changing route.
- Long version: `docs/HERO_ANIMATION_LESSONS.md`.

## Paper effects: the routes

- **Tried (2026-12-13):** a video model animating a paper key picture (5 takes); one image-model picture holding all 16 frames (2 tries); an image-model key picture whose pieces are then moved by code.
- **Result:** the video model moved the burst as one rigid object and never scattered it. The 16-frame picture drew different pieces in every cell. The key picture moved by code worked.
- **Rule:** effects need the same rigid pieces in every frame. Image models give the paper look; code gives the motion.
- Long version: `docs/PAPER_VFX_WORKFLOW.md`, "What was tried".

## Paper effects: the bar

- **Tried:**
  - a paper death fold with typed easing (2026-11-25);
  - hard-edged shader shapes recorded at 1280 wide (2026-12-05);
  - one wide pass over nine fight moments with existing shapes only (2026-12-13);
  - one effect scaled up for runs of 2 and 3 (2026-12-14);
  - an outside lit Fireball rebuilt in Unity (2026-12-15).
- **Result:** "lame", then "I see pixels", then "below mid", then "very distinguishable" asked for. The lit Fireball was "much better than previously" but "needs more papery feel".
- **Rule:**
  - Go narrow and deep: a few moves, several versions each, tried in the real fight.
  - Gather references first and write down what they have that ours lacks. That list is the pass test.
  - Build effects in layers: core, glow, sparks or scraps, smoke, a mark left behind.
  - Keep cut edges sharp in shape and smooth at pixel scale. Check clips at 1920 wide or more.
  - Single, dual and triple differ in kind, not size.
- The lab clip shows Wind art before Fire at 1.43 s. The capture changes the hand at the click. Check the visible hand before judging a launch.
- Long version in the [effects brief](../../FX_LAB_REVIEW_BRIEF.md) and [answer](../../FX_LAB_REVIEW_ANSWER.md).

## Generated art

- **Tried:** the local image model for all game art since 2026-10-17: backgrounds, monsters, weapons, outfits, poses.
- **Result:**
  - **Good at:** finished pictures in the game's cut-paper look, real transparency, keeping a character the same across edits.
  - **Bad at:**
    - the parts hidden under other parts;
    - one outline kept across poses;
    - places given in words (right about one time in three);
    - copying from a reference (a single hero picture as reference put the hero's head on a golem).
  - AI-made UI was rejected outright. A queue of 332 redraws got "Hope we're not redoing everything just for the sake of redoing" (2026-11-10).
- **Rule:**
  - Rate what exists on one sheet first, and redo only what is weak and already decided.
  - Never generate UI.
  - Before showing, check the AI signs: generic faces, rendered fur, gradient skies, fake text, too much detail. Reviewers name machine-made pictures more than anything else (see `MARKET.md`).
  - Since 2026-12-02 this check is a help, not a gate. When unsure, show it with one honest line.
- Long version: `docs/IMPROVEMENTS_2026-10.md` ("Art redo"); `docs/HERO_ANIMATION_LESSONS.md` ("The tools behind it").

## Showing work to him

- **Tried:** eight questions at once in made-up words (2026-11-15); picks between weak options (2026-10-17); a "which one" asked in words (2026-12-08); a stop for his look in the middle of a plan he had approved (2026-12-13).
- **Result:**
  - "A lot is unclear, just random fixes" (2026-11-15).
  - "show comparison what vs what" (2026-12-08).
  - "so what you want from me? why are we stopping here?" (2026-12-13).
  - A worker's reel showed the old hero in a closer crop and undersold it.
- **Rule:**
  - One job at a time, named in one line.
  - Visual work ends in a picture or clip: old beside new, same framing, at least 1920 wide. Number work needs no picture.
  - A question comes with one labelled picture and one pick, and he has seen the thing it asks about.
  - An approved plan runs on without stops.
  - What he is to play starts from Unity's Play button ("why not in unity yet", 2026-12-13).
- Long version: `CLAUDE.md`, "Working with the designer"; `docs/review/README.md`.

## Outside models and outside ideas

- **Tried:** another model's market rule book (2026-12-05) and its wide research on players, screens and effects (2026-12-13), each re-counted by Claude in the designer's games database.
- **Result:**
  - The raw counts held.
  - The meanings often did not. The model said 39 of 50 and 47 of 50 of its review matches were right. Read by hand: 11 of 25 and 19 of 25.
  - Of 72 effects claims checked on the web, 25 held. Its "sourced" rows linked front pages.
  - A reported 1.8x lift for run games held on one 130-game shelf. Across the database: 19.8% of hits against 19.4% of flops.
  - Outside reads still catch real faults; one found a room that did not refill (2026-11-28).
- **Rule:**
  - Re-count every number and read the matches by hand.
  - Rates per review, not per game.
  - Each outside idea gets a verdict against our game (ahead of us, same, not for us, later) and is not adopted from the list. He wants a "sanity check", not a job list (2026-12-12).
- Long version: `docs/research/what_others_do.md`.

## Testing: bots, sims and his own play

- **Tried:** whole-story bots, sims and every-boss tables beside his play.
- **Result:**
  - The turn-based bot beat every boss with every class. By hand (turn-based, 2026-11-28), a level 9 hero with unspent stat points lost to the chapter 2 boss twice.
  - A bot found a too-strong early monster that killed new heroes (2026-11-26).
  - Today `Rules/BlockBot.cs` distinguishes idle, plain and planning play. It can pick reach, save a push and join neighbours.
  - The 2026-12-15 comparison tested activation. Neither bot read the gold hint. Both beat the one opponent with every loadout.
  - The guided opening in `Rules/BuildTrial.cs` changes by weapon. It shows a rule. Independent discovery is not checked.
  - Heavy checking still let a bad hand through: "You had so much testing and still did it bad and still presented it to me" (2026-11-22). Then over-checking got "can you do minimal tests?" (2026-12-13).
- **Rule:**
  - For a chapter 1 change, keep the check small. For a Spire change, test the affected floor.
  - Turn-based tests cannot validate blocks. Keep both modes for now and test the same equipped books in each.
  - A pass is "not yet disproved", not "good".
  - He is the playtester for feel; rough edges are told to him in a line.
- See `docs/IMPROVEMENTS_2026-10.md`, Weapon combos. The fight row in `docs/GAME_LOOPS.md` is turn-based.

## The two playtests of the Windows build (turn-based)

- **Tried:** he played the built game with in-game notes and a play record: 2026-12-06 (warrior, 40 min, 26 fights, 24 notes) and 2026-12-07 (mage, 27 min, 31 fights, 3 lost, 12 notes).
- **Result:**
  - **12-06:**
    - Half the time went to the town, and the first 10 minutes there had no fight.
    - Three "New!" cards came at once at the gate.
    - Two levels, two skills and five reward cards came inside one minute, closed in 9 s.
    - Attack was 63 of 100 picks.
  - **12-07:**
    - Attack fell to 26%.
    - He dashed 93 times and used the potion button once.
    - All 3 deaths were to Tough monsters above his level after dashing through rooms. He woke at full HP at no cost.
    - He asked: "I'd like dash on space and shown as skill bar".
- **Rule:**
  - The play record says more than the notes: read both.
  - In the first minutes, one new thing at a time and a fight soon.
  - Ordinary map defeats now cost gold. The gate lesson and Spire stay free of gold loss.
  - The old gate pile-up is historical. `features.ts` marks Elites, chests and bank quiet. Check current hints separately.
- Long version: `docs/PLANS.md`, "his first real playtest" and "his second playtest"; `docs/PLANS_ARCHIVE_2026-12.md`, "What the play record adds to the notes".
