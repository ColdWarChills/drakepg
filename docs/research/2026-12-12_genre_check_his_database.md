# Genre check in the designer's games database, 2026-12-12

Made for the question "which genre gives the best results" (`docs/PLANS.md`, "The shape of the whole game"). By Claude (Fable 5.2), from `C:\Users\Epic\Desktop\DataScrapeGames\game_intel.db` (Gemini's database, opened read only with Python).

## How to read it

- 2,650 paid games with 5 or more reviews. Hit = 100 or more reviews at 75% or better. Flop = 5 to 30 reviews.
- The database is fixed quotas of tops, flops and special picks (`discovery_source`), not all of Steam. A hit rate from it means nothing. Only shares inside one group, with their counts, are used here.
- Tags are each game's top seven. "Run game" = a Roguelike or Roguelite tag. "With a deck" = the Roguelike Deckbuilder tag, or a run tag with Deckbuilding or Card Battler.
- Small counts are marked. Nothing here was checked against Steam itself.

## 1. Does a run game sell better? No

| Group | Run games among the hits | Among the flops |
| :-- | :-- | :-- |
| All paid games | 268 of 1,356 (19.8%) | 104 of 535 (19.4%) |
| RPG tag | 70 of 399 (17.5%) | 47 of 206 (22.8%) |
| Turn-based RPG picks | 27 of the 100 tops | 41 of the 124 flops |
| 2026 US picks | 22 of 146 tops (15%) | 40 of 224 flops (18%) |
| Claude's rebuild of Gemini's real-time shelf (130 games, mostly auto battlers) | 31 of 54 (57%) | 13 of 32 (41%) |

Only the last row leans to runs (1.4 times, resting on 13 flops). It roughly repeats the lift Gemini reported there (Roguelike 1.80x, marked "use only if accurate"). Claude's earlier reading of that as "the nearest shelf pays for short runs" does not carry past that shelf.

## 2. The genres side by side (2026 releases, hits only, paid, up to $24.99)

| Genre | Hits | Median reviews | Top quarter starts at | Median price | Hours played when the review was written | With a demo |
| :-- | :-: | :-: | :-: | :-: | :-: | :-: |
| Run game with a deck | 90 | 340 | 785 | $12.99 | 5.5 | 61% |
| Run game, action (action roguelike, bullet heaven) | 56 | 502 | 2,408 | $12.49 | 5.7 | 48% |
| Run game, other | 64 | 446 | 1,733 | $11.99 | 5.5 | 53% |
| Adventure RPG, hero or party stays (story, JRPG, exploration) | 56 | 484 | 1,710 | $12.49 | 7.2 | 41% |
| Loot-and-grind RPG, hero stays (action RPG, hack and slash, dungeon crawler, loot) | 52 | 454 | 1,880 | $14.99 | 9.3 | 60% |
| Idle and incremental | 135 | 458 | 1,498 | $6.99 | 5.8 | 50% |

The loot-and-grind row holds action RPGs with bigger budgets, so its price and hours are not used. Like for like, the database's own two picks:

| Pick | Games | Median reviews | Median price | Hours played at review | Hits | With a demo |
| :-- | :-: | :-: | :-: | :-: | :-: | :-: |
| `niche26_lootrpg` | 80 | 120 | $9.99 | 5.3 | 35 | 42% |
| `niche26_deckbuilder` | 99 | 130 | $11.99 | 4.3 | 53 | 64% |

Several of the biggest games in the loot pick are themselves run games or idle games (a roguelike auto battler at 2,825 reviews, an idle game at 2,066).

## 3. Tops against flops, 2026 US picks (245 tops, 232 "almost", 224 flops)

| Genre | Tops | Almost | Flops |
| :-- | :-: | :-: | :-: |
| Idle and incremental | 25 | 44 | 47 |
| Auto battler | 4 | 11 | 12 |
| Run game with a deck | 11 | 12 | 9 |
| Run game, action | 12 | 4 | 17 |
| Run game, other | 9 | 14 | 15 |
| Adventure RPG | 9 | 7 | 9 |
| Loot-and-grind RPG | 15 | 13 | 9 |
| Tower defense | 3 | 5 | 1 |
| Tactics and strategy RPG | 4 | 4 | 1 |

Only the first two rows have the counts to say anything, and both point down. The rest is too small to read.

## 4. Disclosed AI art

Of the 2026 picks that were checked: 94 disclose AI art (10 hits, 45 flops), 244 do not (114 hits, 73 flops). Among the RPG picks: 56 disclose (6 hits, 29 flops), 444 do not (166 hits, 138 flops). Per genre the counts are 3 to 22 games, too few to tell genres apart.

## 5. A new mechanic in a known genre

Among 2026's biggest run games with a deck, those built on a toy everybody knows: a coin pusher (5,962 reviews, $11.99), a claw machine (4,342, $14.99), dice (3,901, $14.99), chess pieces (2,339, $14.99), blackjack (2,320, $14.99). The database holds 174 run games with a deck from 2026 alone.

A keyword search in the same genre for the mixes nearest to the blocks (match and real-time ones) found games at 12 to 320 reviews, and one conveyor-belt cooking game at 1,730. That is about the mechanic's relatives, not about run games, and the search was loose.

## 6. The mobile game the blocks come from

Built as stages: waves of monsters, then a boss, the heroes moving forward on their own; over 500 stages by one review; reviewers' complaint was grind and repetition. Whether its row carried from wave to wave was not confirmed. From a web search of reviews: [148Apps](https://www.148apps.com/crusaders-quest/crusaders-quest-review), [TechRaptor](https://techraptor.net/gaming/review/crusaders-quest-review-match-win), [MMOHuts](https://mmohuts.com/?p=1030), [fan wiki](https://crusadersquest.fandom.com/wiki/Battle_System).

## 7. Gear-sized changes to the row (bot runs on the rules at `ff0de14`, 200 fights a row)

Plain bot against the Thornheart, with the Pocket; warrior / mage / rogue.

| Change | Wins | Seconds |
| :-- | :-- | :-- |
| As built (6 slots, a block every 3.0 s) | 71 / 66 / 73% | 58 / 76 / 51 |
| Blocks 0.2 s sooner | 82.5 / 69 / 78.5% | 58 / 73 / 50 |
| Blocks 0.4 s sooner | 85.5 / 83.5 / 84% | 55 / 73 / 48 |
| A seventh slot | 71 / 66 / 73% | 58 / 76 / 51 |
| A fifth opening block | 69 / 63.5 / 73% | 57 / 74 / 51 |
| On a 2.0 s feed: as it is | 97 / 97.5 / 86.5% | 47 / 64 / 41 |
| On a 2.0 s feed: 7 or 9 slots | the same | the same |
| On a 2.0 s feed: six opening blocks | 95.5 / 96 / 91% | 44 / 61 / 39 |

- Speed is raw power. Slots change nothing for these bots: they play at once and never let the row fill, so they cannot size slots; a patient player could.
- Opening blocks matter in short fights: the good bot's Boar goes from 9.7 / 9.2 / 9.1 s to 7.1 / 7.2 / 6.8 s with six instead of four, on the 2.0 s feed.
- What the bag holds, new kinds and a chain of monsters cannot be run until the runner is extended.
- The bot that never presses beats one Boar in 29 / 34 / 24 s and ends at 81 of 134, 70 of 130 and 83 of 122 HP. With HP carried over it falls to the third Boar (warrior, mage) or the fourth (rogue): derived. Nothing was run against a monster below the hero's level.
