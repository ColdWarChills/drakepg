# Block fight playtest · 12 December 2026

Double-click `play_blocks.bat`, choose **Block fight**, then pick a hero and encounter. Each attempt starts at level 5 with three potions. The story save and quest progress stay separate. The usual `play.bat` still opens the story build.

- Click a group to play it. Pulling one out of the middle lets the neighbours join. Hover over a group to see what it does.
- In **Pocket**, drag one block up at least 60 design pixels and release. A red X marks a wrong block. Click it to discard. Click the Special once the three sockets are filled.
- Toggle **Special** at the top for **Board**. Click the Special when its pattern appears side by side under the gold bracket.
- Hold right mouse or Space to slow the fight. At normal speed, triples and Specials gain 15%. Aim for the gold section of the enemy cast bar when you press Defend.
- Esc pauses the fight. The end sheet shows timing, HP, runs, Specials, pocket use, discarded or lost blocks, potions, Slow-Mo, Defends and Root Crush blocks.

## Bot results

Each cell gives win rate and mean real seconds across 200 runs including losses. The last two columns give counts per fight. The two modes share seeds. In Unity choose **Drakepg → Block fight → Run 7200 fights** to reproduce the report with game time, surviving HP and Slow-Mo share.

| Mode | Foe | Hero | Hands off | Plain | Good | Good bot Specials | Good bot clean Defends |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Pocket | Boar | warrior | 100% / 28.7s | 100% / 13.5s | 100% / 12.4s | 0.4 | 1.2 |
| Pocket | Boar | mage | 100% / 33.5s | 100% / 14.8s | 100% / 11.4s | 0.6 | 1.1 |
| Pocket | Boar | rogue | 100% / 23.9s | 100% / 12.1s | 100% / 11.5s | 0.4 | 1.0 |
| Pocket | Boss | warrior | 0% / 32.6s | 71% / 58.4s | 100% / 51.2s | 2.0 | 7.0 |
| Pocket | Boss | mage | 0% / 31.1s | 66% / 75.5s | 100% / 66.8s | 2.9 | 9.3 |
| Pocket | Boss | rogue | 0% / 33.7s | 73% / 51.2s | 100% / 49.7s | 2.0 | 6.7 |
| Board | Boar | warrior | 100% / 28.7s | 100% / 12.3s | 100% / 10.4s | 0.2 | 0.9 |
| Board | Boar | mage | 100% / 33.5s | 100% / 12.6s | 100% / 11.1s | 0.1 | 1.0 |
| Board | Boar | rogue | 100% / 23.9s | 100% / 11.1s | 100% / 9.4s | 0.2 | 0.9 |
| Board | Boss | warrior | 0% / 32.6s | 56% / 62.9s | 100% / 56.3s | 0.5 | 7.6 |
| Board | Boss | mage | 0% / 31.1s | 29.5% / 78.5s | 100% / 78.2s | 0.8 | 11.0 |
| Board | Boss | rogue | 0% / 33.7s | 70.5% / 55.6s | 100% / 53.4s | 0.6 | 7.3 |

## What to check with a human player

1. **Can a new player set up a Board Special?** The plain bot spends the leftmost run as soon as it has two blocks. That leaves very few chances for a three-block recipe. It wins 29.5% as a Board mage versus 66% with Pocket. Try highlighting the first two matching slots and showing the missing icon when it is next in the feed.
2. **Does Defend leave a real choice?** The good bot wins every boss fight, averaging 6.7–11 clean blocks. Try reserving the cooldown refund for red casts, then compare how often players save Defend for Root Crush.
3. **Is there enough to do between drops?** Hands off always beats the Boar. Time the stretches with an empty row during three forest fights per class. Test a two-second feed before adding three slots. Watch for free Focus and faster kills.
4. **How long should the boss last?** The good warrior and rogue average 49.7–56.3 seconds across the two modes, under the 60-second floor. Both modes show this. Keep the written values until the human run shows whether the timing feels short.

## Method and limits

The simulation calls the C# rules at 0.1-second decision intervals. Combat advances in slices of at most 1/60 s. Each class wears the armor in the class table. The mage's Novice Robe gives 2 physical defense. The pinned math tests use 3 as specified. Heroes start at 134 / 130 / 122 HP and 18.5 / 14 / 14.5 average base damage for warrior / mage / rogue.

Hands off uses the weapon alone. Plain drinks with 48 HP missing, attempts half of heavy blocks and sometimes pockets a matching block or fires a ready Special. Good drinks with 42 HP missing, times every damaging cast, joins runs, banks matching singles, uses Specials and briefly holds Focus before heavy casts. It spent under 5% of real boss time in Slow-Mo. Human reaction time, wrong drags and fatigue remain unmeasured.

The Boar target was 10–20 seconds for the good bot and two to three times as long hands off. The Board rogue averaged 9.4 seconds and the Board mage's hands-off ratio was 3.02. On the boss, Pocket met the plain win-rate band and class spread. Board missed both. Both modes met the hands-off and good win-rate goals. No timing or damage values were adjusted to force the targets.

## Claude's check, 2026-12-12 (code `ff0de14`)

The build and the table above are by ChatGPT's model, made from `docs/BLOCKS_FIGHT_PLAN.md`. Claude ran the checks again:

- The table above comes out the same to the last digit from the committed rules, compiled outside the editor (7,200 fights).
- 445 of 445 Unity tests pass. The 2,064 save checks and the type check pass. The data export gives the committed file.
- The delivered game (`play_blocks.bat`) starts and shows the Block fight title. No fight was clicked through in it by Claude. The stills and the clip in `art/tests/blocks` are from the editor; the Windows screenshots there are all black.

The same bots, with one thing changed each time (The Thornheart, Pocket, 200 fights a cell, warrior / mage / rogue). The bots press at the exact moment every time, so their results are a ceiling, not a person.

| What changed | Plain bot wins | Good bot wins | Good bot, seconds |
| :-- | :-- | :-- | :-- |
| As built: 6 slots, a block every 3.0 s | 71 / 66 / 73% | 100 / 100 / 100% | 51 / 67 / 50 |
| A block every 2.0 s (1.7 s in the second half) | 97 / 97.5 / 86.5% | 100 / 100 / 100% | 39 / 54 / 39 |
| 9 slots, a block every 1.5 s (1.3 s), 6 to start | 100 / 98.5 / 98.5% | 100 / 100 / 100% | 30 / 44 / 30 |
| Defend gives no cooldown back at all | 71 / 66 / 73% | 98.5 / 99.5 / 94.5% | 51 / 67 / 49 |

What they say about the four points above:

1. **Board.** No bot measures it. Neither bot lines a recipe up (the good bot saves blocks for a Special only with Pocket), so the 29.5% and the 0.5 to 0.8 Specials a boss fight on Board are what falls into place by chance. How often a person fires a Board Special, only play can tell.
2. **Defend.** Even with no refund at all the good bot wins 90 to 99% (Pocket 94.5 to 99.5%, Board 90.5 to 97%), so the milder change proposed above (a refund only on heavy hits) does less. The cause is the 6 s cooldown, shorter than the 7.6 s between the boss's moves, so every hit can be defended. Only the hit before Root Crush would become a choice.
3. **A faster feed.** It cannot go in alone. At a block every 2 s the plain bot wins 87 to 98% and the boss falls in 39 to 54 s; with nine slots at 1.5 s it is 98 to 100% and 30 to 44 s, and the Boar falls in 6 s. More blocks is more damage, so the boss's HP or the strength of runs is set again in the same step.
4. **Boss length.** A real miss, a small one. That hands off beats the Boar is the plan's own target (at least 90%), not a fault.

Not measured by any bot: whether slowing time is worth holding. The good bot holds it 3 to 4% of a boss fight.
