# Work list: real-time falling blocks, before the Unity test

Paste this into the same Antigravity chat that made `blocks_feel_test.html` and `blocks_spec.md`. Same rules as
before: no praise, facts about the game only from the briefs and from this list, every number marked `[brief]` or
`[pick]`, one question to the designer at a time with your pick.

The direction is the designer's: real time, one falling column, three kinds per hero, runs of 1 / 2 / 3, one Special
per class, an auto-attacking weapon, metered Slow-Mo ("Focus") and a full-speed bonus ("Flow"), a live enemy cast bar,
Defend and potions outside the column. Claude read your spec against the real code. Do the jobs below in order. Each
ends in something the designer can look at or play.

## Job 1: three faults in the spec (fix them in a version 2 of the spec)

1. **Expose.** In the real game Expose is "-25 to all resists", and a hit with no element ignores resists. So the
   warrior's Strike (weapon damage, no element) gains nothing from the Expose it applies, and neither does the rogue.
   Either give the warrior a status that helps weapon hits (Marked: takes 30% more; Shock: takes 15% more), or propose
   changing Expose itself. Mark it as the designer's call.
2. **Wind.** In the real game Wind's own status is Weaken (deals 25% less), not Expose. Say which you keep and why.
3. **Misses.** Claude's pick, to build in: a block play (single, run or Special) never misses. Only the weapon's
   auto-attack rolls the 90%. Reason: the column is already the luck, and a missed run of 3 cannot be won back in
   real time. Then say what these become, since they changed hit chance: Chill and Blind on the hero, Smoke on the
   hero, a monster that is hard to hit (-40%). Prefer effects the player can see in the column (blocks fall slower,
   the top block face-down) over hidden percentages.

## Job 2: controls, in the playable test

No aiming at a block with a cursor: it is too slow in real time. Build this into the HTML test and let him try it:

- **One key per kind** (three keys, three pad buttons). It plays the lowest run of that kind. Try the other rule too
  (the biggest run of that kind) behind a switch.
- Special on its own key when it is lit. Defend, Potion, and Focus on hold.
- Keyboard and a gamepad (the browser's Gamepad API), with the mouse still working. Draw the key or button on every
  block kind and button.
- Give one mapping table: action, keyboard, Xbox pad, Steam Deck.

## Job 3: a bot in the test, and the numbers it gives

Add three auto-players and run 200 fights each, per class, against the Thornback Boar and The Thornheart:
"hands off" (the weapon's auto-attack only), "plain" (plays any run as soon as it can, Defends late half the time),
"good" (holds for runs of 3, clears blockers, Defends on the wind-up, uses Focus).

One table: win rate, seconds per fight, HP left, share of singles / runs of 2 / runs of 3 / Specials, share of time in
Focus. Tune the numbers until:

- Boar: "hands off" wins 90% or more, but takes 2 to 3 times as long as "good". 10 to 20 seconds for "good".
- Thornheart: "hands off" loses. "plain" wins 60 to 80%. "good" wins 95% or more. 60 to 120 seconds.
- No class more than 10 points apart from another at the same skill.

Say what you changed to get there.

## Job 4: what everything old becomes (one table, the designer's calls marked)

MP, cooldowns and turns are gone. These exist in the real game today. For each: its new meaning, or "removed".

- INT gives max MP (12 + 3 x level + 2 x INT). Three mana potions. 4 of 113 gear pieces have an MP line. One perk
  gives MP back on a combo. Defend gives 4 MP. Inns and campfires refill MP. The staff gave 2 MP per Attack.
- DEX gives hit chance and dodge.
- Everything counted in turns: 30 statuses' lengths; "loses the next turn" (Stun, Freeze; bosses are immune);
  the enrage after 15 hero turns (30 on a boss); the 3-turn rest after an item; "every Nth move" on 22 of 31
  monsters and shown wind-ups on 7.
- 72 skills today (53 damage, 5 heal, 12 buff), handed out as books one at a time, 5 carried into a fight. 24 of them
  are one shape per class in each of the 8 elements (Strike, Knives, Bolt), which reads like "a kind per element".
  Give two options for what a skill book is now (a new kind to equip, a stronger run of 3 for a kind, a new Special)
  with what each costs. Do not decide.
- The Spire's fight twists: more HP, hits harder, a status on the hero at the start, resists one element, absorbs
  hits until broken, enrages early, no potions, heals over time.

## Job 5: the first 40 minutes, per class

Standing rule: one new thing at a time, shown, not explained. Today a new hero has one skill, meets a gate guard
(Lv 2) after three easy rooms, then a town, a forest, and The Thornheart at Lv 4 to 5 after 27 to 40 minutes and
about 26 to 31 fights. Plan when each of these first appears, and what the player sees at that moment: the column
with one kind, the second kind, the third, runs of 3, the auto-attack, Defend against a wind-up, Focus, Flow, the
Special. One short table per class.

## Job 6: tiring or not (the spec's own first failure)

The game is meant to be ground for weeks, and ordinary fights are easy on purpose. Give three ways to keep real-time
ordinary fights from wearing the player out (for example: a monster far below the hero's level falls to the
auto-attack alone; a relaxed setting where Focus has no meter), each with what it costs the design. Do not decide.

## Job 7: the market data again (you have `game_intel.db`)

The review packet's numbers were pulled for turn-based RPGs. This is no longer turn-based. From the database:

- Which games are nearest now (real-time fights with a puzzle or block element, one hero, a grind loop)? Their price,
  reviews, rating, languages.
- In negative reviews of those: time pressure, "no pause", tiredness, controls, controller support.
- In positive reviews: slow motion, active pause, "easy to learn, hard to master".
- Does the price ceiling, the two-hour refund curve or the language split change for that shelf?
- Which claims of the packet no longer hold, and which tags replace "Turn-Based Combat"?

At most 15 lines, each with its sample size. Say where the sample is too small to mean anything.

## Hand back

1. `blocks_spec.md`, version 2, same form as version 1, with jobs 1 to 3 built in.
2. The updated playable test.
3. One list, at most 8 lines: the decisions that are the designer's, each with your pick.
