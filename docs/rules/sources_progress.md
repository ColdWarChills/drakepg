# Where the rules of progress come from (cut down on 2026-12-23, evening)

For Claude and the main session, not for the page. Cut from eight rules and two questions to four and one after "the game is not fun, why are you setting so many things when the core is boring and overcomplicated from the get go". The guide the designer attached counts more than any wiki below.

## The four rules
- **prog-levels:** the guide says harder stages give more, that two or three heroes at once are worth it, and that one strong hero can carry the weak ones (its part "Quests"). No numbers are set yet for how many wins a level takes.
  - The example, from `RoadKits.cs` of 20:09: Fire strikes for 10, a sprout has 40, so 4 blows; from 13.4 a blow it is 3. A level must therefore add about a third at the start, less and nothing shows on a sprout.
- **prog-stars:** in the guide a star was bought with honor. One more of the same mask, and "each block counts one more", is ours (the main session's idea). Ranger's 1, 3 and 9 arrows are from the README.
  - **To build:** the fight's lists stop at size three. A star needs sizes four (two stars, three joined) and five (three stars, three joined), else one block of a three-star hero is as good as three joined and nobody joins any more.
  - **To watch:** Ranger's single block goes from one arrow to nine in two stars. Nobody has played that jump.
  - **The price is very low:** one mask a star, sure with every win, two more masks to the top. Counted with the table in `farming.json` of 20:19: winning each stage once already gives almost all of them, only 5 are left to go back for in the whole game. If going back is to be a reason to play, a star must cost more masks. Left at one, because that is what was asked for.
- **prog-road:** the places and the names of monsters are the painted pictures. The first fight has all of the wood in one stage. The toadstool and the snowball are painted and left over. The last place has no boss of its own, so the ice queen stands there.
- **prog-boss-blocks:** in the guide the boss of one dungeon is hurt only by a chain of 1, 2 or 3 and his portrait says which before the fight; the hint about blocks and stars is ours: if stars counted, a two-star hero could never cast a one.

## Out for now, worth keeping
- **The thorn giant as the first wall:** the first team should lose to him once, a star or a level later it wins.
- **A new hero comes at the level of the lowest in the team.** Not needed while a weak one catches up along with two strong ones.
- **The tower:** four floors of three fights, nine heroes, nobody twice, so worse heroes count too. The bosses alone and in pairs, the ice queen at the top.
- **Hours:** the count at the end of this file belongs to the version with coins. For the new one nothing is counted. What stays true: 25 stages alone, each won once, are well under an hour of fighting, so the length must come from more places or from fights worth playing again.
- Coins, prices of levels, level limits, extra rounds, the free help after another one's three: gone, not to come back by a rule.

---

# The version before (eight rules, with coins), for the record

For Claude and the main session, not for the page. The links were read by two lookup agents on 2026-12-23; I have not opened each one again. Wikis and forums describe different years of Crusaders Quest and do not always agree. "Ours" = no game we read does it this way.

## Rule by rule

**prog-road**
- Crusaders Quest's first road: Forest, Desert, Deep Sea, Volcano, 24 stages each, then the same again as Hard: https://crusaders-quest-game.fandom.com/wiki/Basics
- Stage 24 is a big boss and opens the next place: https://crusadersquest.fandom.com/wiki/Forest
- Normal and Hard of the first four places were merged in 2018 to bring new players on faster: https://crusadersquest.fandom.com/wiki/User_blog:HawaiianRolls/Patch_notes_02/21/2018
- One new monster a stage, the monsters' tricks: ours. Counted from the painted pictures (`src/assets/art`).

**prog-levels**
- There a star sets the highest level (10 to 60), and training costs bread and gold: https://en.namu.wiki/w/%ED%81%AC%EB%A3%A8%EC%84%B8%EC%9D%B4%EB%8D%94%20%ED%80%98%EC%8A%A4%ED%8A%B8/%EC%9A%A9%EC%82%AC and https://forum.gamer.com.tw/C.php?bsn=27586&snA=12548
- We left the limit out: it exists to say no to somebody who has the coins.
- A hero whose looks never change with his level is a known weak spot: a Darkest Dungeon mod was made for it: https://www.nexusmods.com/darkestdungeon/mods/273
- Buying levels with coins, showing blows, monsters that never change: ours. The blows are worked out from the fight's code (`RoadKits.cs`: Fire 10 a blow, sprout 34, toadstool 30, boar 230) with strength x1, 1.2, 1.5, 1.8, 2.2, 2.7, 3.4, 4.3 by level.

**prog-stars**
- In Crusaders Quest three stars could take a special skill, four gave the block skill a passive, five and six better ones: https://crusadersquest.fandom.com/wiki/Promotion
- That special skill comes as a round block that joins with nobody (the designer, 2026-12-23, 21:00, and his video); nothing here rests on it yet.
- A promoted hero could turn into another one, which players disliked as too random: https://app.famitsu.com/20150717_536580 and https://techraptor.net/gaming/review/crusaders-quest-review-match-win. Ours never does.
- Copies that raise a hero, a new skill at the top: Just King: https://just-king.fandom.com/wiki/Heroes

**prog-wall**
- First wall named by a wiki: stage 4-15 (stage 87 of the first road): https://tcatmon.com/wiki/%ED%81%AC%EB%A3%A8%EC%84%B8%EC%9D%B4%EB%8D%94_%ED%80%98%EC%8A%A4%ED%8A%B8/%EC%8B%9C%EB%82%98%EB%A6%AC%EC%98%A4
- "Stuck" there means too little training or a team that does not fit together: https://www.reddit.com/r/crusadersquest/wiki/faq
- Ours is much earlier, because only the wood will be playable for a while and Steam gives money back within two hours.

**prog-join**
- A newly hatched one starts at most three levels under your best (Monster Sanctuary): https://monster-sanctuary.fandom.com/wiki/Monster_Eggs
- Weak newcomers forced into hard stages make the pace uneven (BALL x PIT): https://www.gamespot.com/reviews/ball-x-pit-review-off-the-wall/1900-6418436
- Many of the best heroes were free, and praised for it: https://www.neogaf.com/threads/crusaders-quest-fast-paced-puzzle-combat-ios-android.987938

**prog-screen**: ours. No page describing Crusaders Quest's stage screen was found.

**prog-hours**
- Steam gives the money back within 14 days if played under two hours: https://store.steampowered.com/steam_refunds?l=english
- Just King, the nearest game: 3 hours to the end, 22 for everything (as shown at https://isthereanydeal.com/game/just-king/info); called too short: https://vaporlens.app/app/1059980/just_king
- BALL x PIT 19 and 36 hours: https://howlongtobeat.com/game/169298. Legend of Keepers 18 and 63.5: https://howlongtobeat.com/game/78046; "grind and repetition" is the top complaint in its bad reviews: https://videogamescritic.com/game/legend-of-keepers-career-of-a-dungeon-manager-978520

**prog-tower**: ours. Nearest: BALL x PIT opens the next stage only when several characters have cleared the last one: https://ballxpit.wiki.gg/wiki/Levels

## The count

A small script (coins, masks and minutes, no fights), 400 made-up players, middle value.

| | Road (25 stages) | Top of the tower | Everything |
| --- | --- | --- | --- |
| Normal | 1.8 h | 3.3 h | 4.7 h |
| Loses little | 1.4 | 3.0 | 4.5 |
| Loses often | 2.0 | 3.5 | 4.8 |
| 45 s between fights instead of 20 | 2.3 | 4.0 | 5.6 |
| Never plays an extra round | 2.0 | 3.6 | 5.0 |

- Normal, on the road: 25 new stages won, 12 goes on old ones, 25 fights lost, 6,500 coins in, 6,090 spent. One hero to level 8 costs 2,270; stars 3 and 8 masks.
- **Known:** a win takes 70 to 85 s. **Assumed:** a lost fight 55 s, 20 s between fights, two rounds on an old stage, coins 50 / 75 / 100 / 125 / 150 a win by place and half for falling at the boss.
- **Guessed, and it moves everything:** how strong a team each stage asks for, how often one loses, that all nine are raised to level 7 for the tower. The script was tuned until the first boss held a player up for about five minutes.
- Dearer levels hardly lengthen the road: from 1,520 to 2,270 coins a hero it went from about 1.2 to 1.5 hours at the same demands. More hours come from more places, not from prices.
- **The weak spot:** at two hours a normal player has seen every stage of the road and, if he went straight on, not the tower. The tower's lower floors are open from minute 50 for that reason.

## What it asks to be built
Beyond the wood's first fight: seven heroes, 16 monsters, four bosses (giant toad, bear, serpent, ice queen), the screen, the tower. All of them are painted, none is in the new fight. Not estimated in days here.

## Thrown out, and why
- One more spark in each blow for every level: with ten sparks from three heroes nobody can read the fight, and it means nothing for Ram or Fang.
- Levels limited by stars; armour that takes a fixed amount off each blow (a hidden sum); a second road by night (known monsters again); 36 stages with mixed groups; endless floors.
- **Kept against advice:** coins and levels. One of three proposals and the critic would drop both and let the star carry the strength (a sprout falls in 4, 2, 1 blows). Kept because eight masks to the third star is a long way with nothing to buy, and coins make a lost fight worth something. It is the first question on the page.
