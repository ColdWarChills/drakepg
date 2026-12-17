# Questions for GPT: the pivot, before anything more is built (2026-12-17)

Paste this into the Codex chat. It asks for thinking and one written answer. Nothing is to be built or changed in the
game from it.

## First

- Do not carry on with the bow and staff books yet. Your unsaved work in the worktree stays as it is, untouched.
  Question 7 asks what of it survives.
- `git fetch`, then read the top entry of "Next up" in `docs/PLANS.md` on `origin/claude/sweet-cray-w6r64t`
  ("Proposed by him, 2026-12-17 ... building blocks as the main thing"), down to "His correction". It holds today's
  whole talk in his words.
- Read `docs/design_pack/game/DESIGNER_TASTE.md` and `LESSONS.md` again before answering.

## What changed today, in his words

- On builds: "I want the block building be the main thing, like building hero teams, but instead we somehow build
  something different. But that affects the blocks."
- On pace: "we will get overwhelmed very quickly, I want it to be introduced little by little, not everything at
  once. I beat a monster I instantly get many new paths. no good."
- On farming and identity: "But i can spam farm bosses... idk idk. Need good identity somehow."
- On paper masks (one hero wears three; a mask is one block kind and one fighting style; given once for a deed, never
  dropped): "okay mask seems pretty cool."
- On gear: "maybe we don't even really need equipment. Simplify Simplify Simplify you know. Keeping mainly team
  building. But that turns into team building game doesn't it? jrpg, just instead of characters - masks."
- On the goal: "how should we pivot for best opportunity to sell. Somehow in the slotbound realm that is what I want,
  to do that much sales."
- His correction of Claude: "I want a success like slotbound not to make a game like that. We are making a sort of a
  pivot so we need to explore our options, not do exactly what that did."

So: the goal is money. Slotbound (Steam, 2026-11-12, $9.99, 3,448 reviews, 83% positive) names the level, not the
kind of game. A pivot is open. Its shape is not decided.

## What holds

- PC, Steam, a solo developer, about half a year of work ahead.
- The block fight played by hand in real time (decided 2026-12-12) and the cut-paper look.
- "Easy in, hard to master": one new thing at a time, shown, not explained.
- Everything else may be cut or reshaped, including what your own design notes mark [Designer]: the towns, map,
  tasks and hunts, the turn fight, the classes, the gear slots, "one hero who stays", weeks of farming, "complete
  means max level and the last boss". Say for each whether it stays.

## Evidence so far, and its limits

- Counted by Claude in his database (a fixed sample of tops and flops, not all of Steam): of 164 paid games of 2026
  at $15 or less with 1,500 or more reviews, 46 are run games, 16 are tagged RPG, and none is a single-hero campaign
  RPG. Run games are also 171 of the 622 with under 50 reviews.
- A wide study is running in Antigravity (`docs/gemini/2026-12-17_small_hits_market_data.md`): every paid game at
  $4.99 to $19.99 since 2025, the hits grouped by the way they won, with the misses. No result yet.
- Use no market number that is not in the repo. Where an answer waits on that study, say which of its jobs.

## Claude's proposals from today (none decided; judge them like anyone's)

- The tower as the whole game: a run is one climb, start with one mask, wear three, unlock masks between runs.
- Masks given once per deed, so farming cannot flood the build; mastery grows with wins.
- Gear down to one charm per worn mask.

Do not start from these. Question 1 comes first.

## The questions

1. **The options.** Four to six different games that could be made from our parts in half a year and sold at $9.99
   to $14.99. They must differ in kind, not be one idea five times. For each: what a stranger hears in one sentence;
   what one sitting is; what the player collects and builds; what brings him back next week; what is on screen in
   the first five seconds of the trailer; what is kept, what is cut, what must be built new; your count of weeks.
2. **The case against.** For each option, the strongest reason it fails. Then: which finding of the running study
   would end it, and which would back it.
3. **The build.** He wants building the blocks to be the game, the way that mobile game builds a team of heroes.
   Write it as rules, for the option you rank first: what one piece is (a mask or something better); how many exist
   and how many are worn; how the first, second and third arrive in the first two hours, one new thing at a time;
   what stops farming from flooding the build; what makes each piece itself and not a stat line. Then say whether
   masks are the right picture for it, and what you would choose in their place if not.
4. **Gear.** Today's ten slots, three charms, or none. Your pick for your first option, and what a monster drops
   when gear is gone.
5. **The first ten minutes** of your first option, minute by minute: what he sees, presses and gets.
6. **What is built.** Three chapters with towns and quests, the Guild's hunts, the 30-floor tower, 35 books with
   levels and paths, nine named weapons, the staff's raised allies, the bow, the turn fight. Per item: keep, reshape
   or cut, in one line.
7. **Your unsaved work.** What of the bow and staff books survives under your first option, and what you would do
   with it now.
8. **Where you disagree.** With Claude's three proposals above, and with anything in today's PLANS entry. Plainly.
9. **Your pick**, the option you would not try, and at most three questions that only he can answer.

## The answer

- One file: `docs/research/2026-12-17_pivot_options_gpt.md` on your branch, committed and pushed.
- Mark every line: his words (with the date), counted (where), or your opinion. No invented numbers. No praise.
- His reading rules: short lines, everyday words, no names made up in a chat, the biggest point first.
- In the chat: the options in ten lines, your pick in one, and your three questions.
