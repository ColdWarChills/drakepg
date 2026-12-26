# The numbers, and how to count them again

Made 25 and 26 December 2026. No text of any review is in here. The short version for reading is `README.md`.
Words used: **matches** = reviews a word search finds; **true** = after reading, the review really says it; **left** = matches times the true part.
**[counted]** = from a search or a tally of places read. **[reading]** = somebody's judgement of it.

## 1. What was counted twice, and what only once
- Twice: complaints, wishes, what is praised first, satisfying, funny. The **second count stands**; the first is given beside it.
- Once: tactics of teams, what monsters ask, chaos and funny weapons, monsters against each other in the wide search. Small numbers, never checked by a second reading.
- Not counted at all: which trick is funny, what is worth building, whether we "have" something. That is reading.

## 2. The sources
- The games database `game_intel.db` on the designer's PC, opened read only.
- Valve's public review service, `api.steampowered.com/IUserReviewsService/GetAppReviews/v1/`: English, all purchases, newest first. For each of the 25 disliked games two pages of 100 unhappy and one page of 100 happy ones. (The shop address `store.steampowered.com/appreviews` no longer answers.)
- Table names in the database: `reviews`, `blocks_reviews`, `negative_deep_reviews`, `small_hits_job5_neg_reviews` (disliked games); `reviews`, `blocks_reviews`, `small_hits_job4_review_samples`, `recent_reviews` (near games).
- One review counts once (by its number). Left out: reviews not in Latin letters (four letters in five), and a text of 40 letters or more that stands twice.

### Near games
883 games of the database with 250 reviews or more, picked by their tags. Score = the sum of these weights; at least one tag of FIGHT, none of OUT.

```
W={'Auto Battler':5,'Party-Based RPG':3,'Side Scroller':3,"Beat 'em up":3,'Match 3':3,'Tower Defense':2,'Action Roguelike':3,'Roguelite':2,'Roguelike':1,'Bullet Hell':1,'Hack and Slash':2,'Idler':1.5,'Creature Collector':2,'RPG':1,'Action RPG':2,'Casual':.5,'Cute':1,'Cartoon':1,'Cartoony':1,'Funny':1,'Comedy':1,'Hand-drawn':1,'2D':1,'Fantasy':.5,'Combat':1.5,'Real Time Tactics':2,'Loot':.5,'Character Customization':.5,'Team-Based':1.5,'Arcade':.5,'Magic':.5,'Puzzle':1,'Co-op':0,'Real-Time':1,'Strategy RPG':1.5,'Tactical RPG':.5}
FIGHT={'Auto Battler','Party-Based RPG','Action Roguelike','Tower Defense',"Beat 'em up",'Hack and Slash','Action RPG','Combat','RPG','Strategy RPG','Roguelite','Bullet Hell','Creature Collector','Real Time Tactics','Match 3'}
OUT={'Visual Novel','Horror','Psychological Horror','First-Person','FPS','Sports','Racing','Sexual Content','Hentai','Nudity','Battle Royale','Farming Sim','Dating Sim','Walking Simulator','VR','Shooter','MMORPG','Third-Person Shooter','Extraction Shooter','Grand Strategy','4X','Soccer','Education'}
```

## 3. The disliked games
25 games, 5,526 English reviews: **3,175 unhappy, 2,351 happy** [counted]. Chosen by hand for being near ours: under 70 % liked with 250 reviews, or 70 to 78 % with 1,000 (one has grown to 79 % since). They stand at 39 to 79 %; nine of the 25 are above 70 %. So "disliked" partly means "mixed".

| game | number at Valve | reviews | liked | read: unhappy / happy |
|---|---|---|---|---|
| Kadomon: Hyper Auto Battlers | 2125540 | 618 | 67 % | 127 / 99 |
| Tower of Babel: Survivors of Chaos | 2665680 | 6,598 | 69 % | 96 / 113 |
| Vespera: Auto-Battler Idle RPG | 4824420 | 347 | 61 % | 56 / 60 |
| Path of Idle: Old Gods Rising | 4243990 | 1,532 | 78 % | 87 / 116 |
| Crusaders Quest: Hero Town | 4126220 | 2,881 | 76 % | 72 / 94 |
| Fantasy Idle Dungeon | 3424610 | 1,154 | 69 % | 79 / 45 |
| Loot of Baal | 3358250 | 1,525 | 62 % | 66 / 97 |
| Nomad Idle | 3042190 | 898 | 65 % | 132 / 99 |
| Raid Auctus | 3413590 | 455 | 58 % | 47 / 77 |
| Deskrawl: Idle ARPG | 4623570 | 4,593 | 55 % | 168 / 122 |
| Temtem: Swarm | 2510960 | 2,830 | 79 % | 199 / 97 |
| Dungeon Defenders: Going Rogue | 1815530 | 356 | 39 % | 181 / 98 |
| 33 Immortals | 958520 | 2,541 | 72 % | 198 / 95 |
| Raiders of Blackveil | 3352240 | 1,636 | 63 % | 160 / 98 |
| GODBREAKERS | 2687400 | 1,067 | 72 % | 157 / 95 |
| Towerborne | 2458830 | 1,565 | 66 % | 199 / 100 |
| Little Fighter 2 Remastered | 3249650 | 1,878 | 76 % | 77 / 93 |
| Hero Emblems II | 2417940 | 286 | 61 % | 22 / 51 |
| Gyromancer | 23380 | 348 | 52 % | 121 / 97 |
| Dungeonbound | 5200620 | 2,141 | 71 % | 230 / 106 |
| Grind Survivors | 3816930 | 1,593 | 72 % | 147 / 112 |
| Plants vs. Zombies: Replanted | 3654560 | 8,129 | 67 % | 197 / 97 |
| GOD FORSAKEN | 3419290 | 1,841 | 67 % | 67 / 97 |
| Clicker Heroes 2 | 629910 | 2,823 | 53 % | 97 / 97 |
| Idle Champions of the Forgotten Realms | 627690 | 15,188 | 77 % | 193 / 96 |

## 4. The liked games
Near games at 88 % or better, with 700 reviews or more and 30 English texts or more, best score first [counted].

| group | games | happy | unhappy | used for |
|---|---|---|---|---|
| nearest | 62 | 3,637 | | what is praised first |
| nearest | 90 | 5,077 | | half of the "satisfying" places |
| all of them | 136 | 7,222 | 1,401 (from 123 games) | the same complaint words, compared |
| all near games, liked or not | | 16,925 | | satisfying, funny, monsters to each other |

- The 62: Titanium Court, Booster Pack Heroes, Master Healer Kale with useless party, How Many Dudes?, Garden of Witches, Loot Loop, Cubic Cosmos, Cinderia, Zero Stress King: Idle Defense, Arms of God, Cursed Words: The Word Game That Isn't, Backpack Battles, Eslabong, Sephiria, Lucky Tower Ultimate, 9 Kings, BALL x PIT, Yet Another Zombie Survivors, Vital Shell, Dicefolk, Down with the Ship, Stick It to the Stickman, Hell Maiden, Realm of Ink, Dungeon Rampage Remastered, 10,000,000, Lunarium, Slice & Dice, MECCHA CHAMELEON, Zombies Aren't Real, Dinoblade, Siralim Ultimate, Tangy TD, Omelet You Cook, Rubinite, Hole Is Mine, Dungeon Clawler, Journey of Realm：Dawn Dew, Deathbulge: Battle of the Bands, Emberward, Melvor Idle 2: A RuneScape Adventure, Drop Duchy, Shattered Divinities, A Planet Full of Cats, Dice A Million, Scritchy Scratchy, Diablo II: Resurrected – Infernal Edition, Sol Cesto, Our Adventurer Guild, Shroom and Gloom, sobosuba, Potato Flowers in Full Bloom, Dead as Disco, Bug Fables: The Everlasting Sapling, Homura Hime, Combolands: Roguelike Citybuilder, Fretless - The Wrath of Riffson, JOHN GLEEP, Dicevaders, Drawquarium, Rift Wizard 2, Beastro.
- The next 28: Divinity: Original Sin - Enhanced Edition, Bills Must Be Paid, Slots & Daggers, Shogun Showdown, Nexomon: Extinction, Die in the Dungeon, Afterbeat (Project Arrhythmia), Black Jacket, Super Lesbian Animal RPG, Avernum: Escape From the Pit, Phantom Blade Zero, CONTROL Resonant, Sea of Stars: Sunset Edition, Dicey Dungeons, Epic Battle Fantasy 5, Trails in the Sky 2nd Chapter, Hylics 2, Alabaster Dawn, Pawnbarian, Hell Deck, Dragon Cliff, Swords & Souls: Neverseen, Nexomon, Costume Quest 2, Mewgenics, The Blood of Dawnwalker, DragonSword : Awakening, Chrono Ark.

## 5. Complaints in the 3,175 unhappy reviews
25 random matches a row were read, at most 3 a game [counted]. "First" = the first count, by its own words.

| complaint | matches | true of 25 | left | first count: matches | first count: true | most from |
|---|---|---|---|---|---|---|
| broken, unfinished, abandoned | 632 = 19.9 % | 23 | about 18 % | 566 = 17.8 % | 20 of 22 | even, all 25 games |
| grind, slow growth | 420 = 13.2 % | 21 | about 11 % | 445 = 14.0 % | 20 of 22 | 33 Immortals, Temtem: Swarm, Grind Survivors = 40 % |
| repeats, too little in it | 376 = 11.8 % | 23 | about 11 % | 374 = 11.8 % | 19 of 22 | 33 Immortals, GODBREAKERS, Grind Survivors = 34 % |
| badly balanced, walls | 348 = 11.0 % | 18 | about 8 % | 339 = 10.7 % | 9 of 16 | Dungeonbound 60 |
| luck | 324 = 10.2 % | 14 | about 6 % | 276 = 8.7 % | 7 of 16 | Deskrawl 54 |
| greedy, not worth the money | 321 = 10.1 % | 17 | about 7 % | 202 = 6.4 % | 9 of 14 | Idle Champions 45 (free to play) |
| choices change nothing | 180 = 5.7 % | 16 | about 3.6 % | 151 = 4.8 % | 18 of 22 | 33 Immortals 25 |
| cannot tell what is going on | 151 = 4.8 % | 21 | about 4 % | 143 = 4.5 % | 16 of 22 | Dungeonbound 21 |
| machine-made | 141 = 4.4 % | 18 | about 3.2 % | 107 = 3.4 % | 13 of 14 | Dungeonbound 69 |
| team does not belong together, heroes alike | 104 = 3.3 % | 9 | about 1.2 % | 43 = 1.4 % | 8 of 22 | Kadomon, Temtem: Swarm |

- Walls: about 6 of the 25 are a sudden wall, most are about uneven items or heroes.
- Cannot tell: about 6 of the 25 are about the fight, most about menus and unexplained rules.

Word lists of the second count (whole words, capitals do not matter):

```
broken: \bbug(?:s|gy|ged)?\b|\bcrash(?:es|ed|ing)?\b|abandon|unfinished|unplayable|soft-?lock|lost (?:all )?(?:my|of my) (?:progress|save|run|account|character|data)|save (?:file )?(?:got |was |is )?(?:corrupt|delet|wip|gone)|doesn'?t (?:work|launch|start|load)|won'?t (?:launch|start|load)|disconnect|\bdead game\b|stopped updating|no (?:more )?updates|never finished|freez(?:es|ing)|half-?baked
grind: \bgrind(?:y|ing|ed|s|fest)?\b|(?:progress(?:ion)?|leveling|levelling|upgrades?|growth) (?:\w+ ){0,3}(?:slow|too long|takes? forever|glacial|tedious)|slow (?:progress|level|unlock)|takes? (?:forever|ages|hours|way too long) to|time ?gat|time ?sink|\bchore\b|\bslog\b
thin: \brepetiti|\brepetative|\bmonoton|\bshallow\b|lack(?:s|ing)? (?:of )?(?:\w+ )?(?:content|variety|depth)|not (?:much|enough|a lot of|a lot) (?:\w+ )?(?:content|variety|to do)|(?:nothing|little) (?:else |much |new )?to do|same (?:\w+ )?(?:enem\w+|maps?|levels?|bosses|boss|stages?|missions?|rooms?|thing|fights?)|over and over|got boring|gets boring|boring (?:after|fast|quickly|really)|ran out of (?:content|things)|very short|too short
walls: \bunfair\b|\bunbalanced\b|\bimbalanced?\b|\bbalanc(?:e|ed|ing)\b|difficulty (?:spike|curve|jump|wall)|\bspike\b|one-?shot|too (?:hard|difficult)|\bhit a wall\b|\bwall\b|\bimpossible\b
luck: \brng\b|\brandom(?:ness|ly)?\b|\bluck(?:y)?\b|\bgambl\w+|\bunlucky\b|drop ?rates?
money: \bgreed\w*|cash ?grab|money ?grab|\bmicro ?transactions?|\bmtx\b|pay ?(?:to|2) ?win|\bp2w\b|overpriced|not worth|\bgacha\b|\bpaywall|\brip ?-?off\b|\bdlcs?\b|\bscam
choices: (?:builds?|skills?|upgrades?|perks?|talents?|items?|cards?|abilities|choices?|weapons?|classes|relics?|runes?) (?:\w+ ){0,4}(?:useless|meaningless|pointless|boring|bland|uninteresting|irrelevant|don'?t matter|doesn'?t matter|feel the same|same)|(?:no|lack of|limited|zero|little|only one|one|same) (?:\w+ ){0,2}(?:build (?:variety|diversity)|builds?|synerg\w+|customi[sz]ation|choices|meaningful)|(?:just|only) (?:\w+ ){0,3}(?:stat|percent|numbers?)|\+? ?\d+ ?% (?:\w+ )?(?:damage|dmg|crit|attack|speed|health|hp)|build variety|build diversity
unread: can'?t (?:see|tell|read)|cannot (?:see|tell)|hard to (?:see|tell|read|understand|follow)|no idea (?:what|how|why)|(?:doesn'?t|don'?t|not|never|poorly|isn'?t|badly) explain\w*|unclear|confusing|clutter\w*|no (?:tutorial|explanation|tooltip)|visual (?:noise|clutter|mess)|impossible to (?:see|tell)|unreadable|what(?:'s| is) (?:going on|happening)
team: \bteam ?(?:comp\w*|build\w*|synerg\w*|play|work)|(?:heroes|characters|classes|units|creatures|champions|monsters|roles?) (?:\w+ ){0,5}(?:same|useless|identical|interchangeable|no (?:synergy|identity)|don'?t (?:synerg|work|matter)|reskin)|synerg\w+|(?:tank|healer|support)s? (?:\w+ ){0,4}(?:useless|pointless|don'?t|doesn'?t|no )
machine: \bai[- ]?(?:gen\w*|art\w*|slop|images?|made|assets?|music|voice\w*|content)\b|generative|\bgen ?ai\b|\bslop\b|(?:use[sd]?|using|uses|made (?:with|by)) (?:\w+ )?ai\b|chat ?gpt
```

### The same words in the 1,401 unhappy reviews of liked games
| complaint | disliked | liked | liked, at equal length of review |
|---|---|---|---|
| broken | 19.9 % (23 of 25 true) | 12.4 % (18 of 25 true) | 10.6 % |
| money | 10.1 % | 5.1 % | 4.0 % |
| machine-made | 4.4 % | 1.1 % | 0.9 % |
| grind | 13.2 % | 12.0 % | 9.7 % |
| choices | 5.7 % | 6.4 % | 4.4 % |
| cannot tell | 4.8 % | 6.1 % | 4.3 % |
| walls, balance | 11.0 % | 16.1 % | 11.9 % |
| repeats | 11.8 % (23 of 25 true) | 19.1 % (22 of 25 true) | 16.1 % |
| luck | 10.2 % (14 of 25 true) | 20.8 % (about 13 of 25 true) | 16.6 % |

- Equal length: unhappy reviews of liked games are longer (middle 81 words against 47) and so name more. Compared inside bands of under 10, 30, 80, 200 and more words.
- On the liked side only broken, repeats and luck were read by hand. The liked group has many dice and card games, so its luck row is high by nature.

## 6. Wishes
- Second count: 526 of 3,175 hold a wish phrase, 110 read (at most 6 a game), about 65 name something one can sort. Finished and working about 16, growth without the slog about 12, more to meet about 9, explain it about 6, with friends about 5, controls about 4, harder about 4, choices that count 2, a team that fits 2, loot clearing 2, balance 2, luck 1.
- First count: 552 matches, 433 read, 282 sortable. Finished 67, more to meet 45, choices 39, growth 28, luck 14, the old game back 14, team 12, see why 12, money 7, feel strong 6, loot 6, friends 6, easier 6, each hero his own 5, act oneself 5, have to think 5, something stays after a lost run 2, a real crowd 2, quicker 1.
- Humour as a wish: first count 0 of 433; second count 2 matches in 3,175, 1 true.

```
second count: \bi(?:'d| would) (?:have )?(?:really )?(?:love|loved|like|liked|prefer|preferred)\b|\bwish(?:es)?\b|\bif only\b|\bwas hoping\b|\bhoped\b|\bwas expecting\b|\bi expected\b|\bi wanted\b|\bneeds? (?:more|a|to|some)\b|\bcould use\b|\bwould be (?:nice|great|better|cool)\b|\bthere should be\b|\b(?:needs|should) (?:be|have)\b|\bplease (?:add|make|fix|give)\b
first count: \b(i (?:really |just |only )?wanted|i('d| would) (?:have )?(?:love|like|prefer)|(?:i|i'd|we) wish|if only|lov(?:e|ed) the (?:idea|concept|premise)|(?:great|good|cool|interesting|fun|neat|solid|nice|amazing|awesome) (?:idea|concept|premise)|potential|could(?:'ve| have) been|instead of|hoping|hoped|expected|looking for|thought (?:this|it) (?:would|was))\b
```

## 7. What is praised first
186 fresh reviews, 3 a game from the 62, 50 letters or more, random; 122 name something, 64 nothing [counted].

| praised first | second count, of 122 | first count, of 218 | by words, of 3,637 |
|---|---|---|---|
| new idea or a mix | 23 = 19 % | 40 = 18 % | 11.9 % |
| builds, many ways | 23 = 19 % | 34 = 16 % | 16.4 % |
| easy to get into, small bits, calm | 15 = 12 % | 16 = 7 % | 11.8 % |
| cannot stop | 15 = 12 % | 24 = 11 % | 8.9 % |
| the look | 14 = 11 % | 31 = 14 % | 20.0 % |
| music | 6 | 8 | 12.6 % |
| makers, polish | 5 | 14 | 12.4 % |

The rest of the 122: story and characters 4, old game back 4, growth 4, feel of the fight 3, price 3, humour 2, others 1. The order inside the first five is not settled.
Happy reviews of disliked games name a new idea and builds just as often, so these two do not set a liked game apart [counted, words only].

```
new idea: \bunique|\boriginal(?:ity)?\b|\bfresh\b|innovat|never (?:seen|played)|one of a kind|new (?:idea|take|twist|spin)|\btwist\b|\bmeets\b|\bmix(?:es|ed|ing)? of\b
builds: \bbuilds?\b|synerg|\bcombos?\b|\bcombinations?\b
look: \bart\b|artstyle|\bvisual|graphic|gorgeous|\banimat
one more: addict|one more|can'?t stop|\bhooked|hours (?:flew|fly|gone|disappear)|couldn'?t put
easy: easy to (?:learn|pick|get|play|under)|\bsimple\b|pick up and|short (?:runs|sessions)|\bchill\b|relax
makers: \bdevs?\b|\bdevelopers?\b|\bpolish
music: \bmusic|soundtrack|\bost\b
```

## 8. Satisfying
200 places read, 100 from the 90 games (338 matches in 5,077), 100 from the other near games (670 in 11,848), at most 4 a game. 177 true, 95 name something exact [counted].

| what | second count, of 95 | first count, of 166 |
|---|---|---|
| my combination or build works | 17 = 18 % | 37 = 22 % |
| getting stronger, unlocking, building up | 14 = 15 % | 23 = 14 % |
| finally understanding, winning after losing | 12 = 13 % | 19 = 11 % |
| a plan or order works out | 10 = 11 % | 13 = 8 % |
| exact moment, parry | 9 = 9 % | 16 = 10 % |
| sound, effects | 9 = 9 % | 17 = 10 % |
| by hand | 8 = 8 % | 23 = 14 % |
| a whole crowd goes | 7 = 7 % | 5 = 3 % |
| numbers climbing | 4 | 5 |

The remaining 5 of the 95 are not named in the note. "By hand": 5 of the 8 come from two games about scratching cards and smashing piggy banks.

```
second count: satisf(?:y|ies|ied|action)\w*
first count: S=re.compile(r"satisf",re.I);F=re.compile(r"funn(?:y|ier|iest)|hilari|goof|\bsill(?:y|i)|made me laugh|laugh|charming|whims|absurd",re.I)
first count, places with an event beside the word: S2=re.compile(r"satisfying(?:ly)? (?:to (?:see|watch|hear|smash|kill|crush|hit|blow|slam|throw|mow|clear|wipe|launch|pull|land|chain|destroy|melt|slice|cut|break|knock|slap|bonk|kick|punch|explode|pop|suck|collect|use)|when (?!you(?:'re| are) )|watching|seeing|hearing|about (?:\w+ing)|than \w+ing|(?:thud|thwack|crunch|pop|splat|bonk|smack|explosion|death|kill|chain|sound|feedback|impact|animation))",re.I)
```

## 9. Funny
200 places read, "charming" left out, 164 true [counted].

| about what | second count, of 164 | first count, of 209 |
|---|---|---|
| written jokes, story, talk, names, characters | about 81 = 49 % | 84 = 40 % |
| the whole game, its mood | about 48 = 29 % | 71 = 34 % |
| something in play | about 24 = 15 % | about 35 = 17 % |
| friends, own drawings, bugs and the rest | about 11 | the rest |

- In play, of the 24: a combination out of hand 7, bodies 4, who the enemy is 4, weapon or move 4, failure 3, faces and sights 2.
- Second look, funny words within 45 letters of a word for something in play: 75 of 16,925, 60 read, 24 true: who the enemy is 7, bodies 5, items, weapons and tricks 5, faces and small movements 4, combinations 3.
- Enemy, body, weapon and combination are about level. All on small numbers.

```
second count: \bfunn(?:y|ier|iest)\b|\bhilari\w+|\bgoof\w*|\bsill(?:y|iness)\b|\blaugh\w*|\bludicrous|\bwacky\b
second look, funny: \bfunn(?:y|ier|iest)\b|\bhilari\w+|\bgoof\w*|\bsill(?:y|iness)\b|\blaugh\w*
second look, in play: \benem(?:y|ies)\b|\bmonsters?\b|\bboss(?:es)?\b|physics|ragdoll|\bfly(?:ing)?\b|bounc\w+|\bthrow\w*|\bweapons?\b|\bexplo\w+|\bfall(?:s|ing)?\b|\banimations?\b|\battacks?\b|\bkill\w*|\babilit\w+
first count, second look:
W=r"(?:funn(?:y|ier|iest)|hilari\w+|goof\w*|\bsill(?:y|i\w+)|made me laugh|makes me laugh|laugh(?:ed|ing)?|absurd\w*|ridiculous\w*)"
E=r"(?:enem(?:y|ies)|monsters?|creatures?|boss(?:es)?|weapons?|animations?|ragdoll\w*|physics|fling\w*|flung|throw\w*|swallow\w*|\beat(?:s|ing|en)?\b|explo\w+|bounc\w+|knock\w*|kick\w*|punch\w*|slap\w*|\bbonk\w*|attacks?|abilit\w+|spells?|skills?|frogs?|toads?|chickens?|pigs?|ducks?|sheep|fish\w*|\bhook\w*|fart\w*|poop\w*|swords?|hammers?|combos?|synerg\w+)"
```

## 10. Monsters doing things to each other
- Second count: **none** in the 200 funny places, none in the 60. A search of its own over 16,925 happy reviews: 2 matches, neither is praise [counted].
- Enemies thrown by the player: second count 8 reviews in 7 games, 5 or 6 true. First count 50 reviews in 39 games, 14 true, in 5 games.
- Wide search, once, over 98,848 English reviews of 2,779 games: 15 + 7 + 4 + 11 matches, 6 + 4 + 1 + 0 = 11 true. They are about monsters **hurting** each other, all in reviews that recommend the game, which is not praise of the thing itself; in most the player is glad to have made it happen, one finds merely watching it dull. The note names nothing funny among them.
- Team search, once, over 86,825: enemies that hurt each other 4 matches, 3 like it, 1 is bored.
- So nothing here is for or against the Toad's kind of joke [reading]. It is built because the designer loves it.

```
second count, enemies thrown, then enemies to each other (two lists, near each other; letters between, places read):
r"(?:throw(?:ing)?|toss(?:ing)?|kick(?:ing)?|knock(?:ing)?|launch(?:ing)?|fling(?:ing)?|punt(?:ing)?|shov(?:e|ing)|push(?:ing)?|hurl(?:ing)?|yeet(?:ing)?)",r"(?:enem(?:y|ies)|monsters?|mobs?|bod(?:y|ies)|guys?) (?:\w+ ){0,3}(?:into|off|at each|at other|onto|across|over|back)",25,40,"enemies thrown",cap=8
r"enem(?:y|ies)|monsters?|mobs?",r"(?:eat(?:s|ing)?|swallow\w*|devour\w*|attack(?:s|ing)?|kill(?:s|ing)?|hit(?:s|ting)?|fight(?:s|ing)?|hurt(?:s|ing)?) (?:each other|one another|their own|other (?:enem|monst|mobs))",30,30,"enemies do it to each other",cap=5
wide search:
E1=r'(enem(?:y|ies)|monsters?|mobs?|zombies?|goblins?|minions?|bosses)'
pats={
'each other':E1+r'[^.!?\n]{0,60}(kill|hit|hurt|attack|fight|eat|damag|shoot|throw)\w*[^.!?\n]{0,15}(each other|one another|themselves)',
'friendly fire':r'(enem|monster|mob|goblin)\w*[^.!?\n]{0,60}friendly.fire|friendly.fire[^.!?\n]{0,60}(enem|monster|mob)',
'infight':r'\binfight\w*',
'eat/throw another':E1+r'[^.!?\n]{0,30}(eats?|swallows?|throws?|carr(?:y|ies)|rides?|steals?)\b[^.!?\n]{0,25}(enem|monster|mob|goblin|zombie|minion|corpse)',
}
```

## 11. Teams and what monsters ask (counted once)
Base: table `reviews`, 86,825 English reviews of more than 40 letters, 2,741 games, 80 % of them happy [counted]. "Read" = how many matches were read.

| asked for | matches | read | true | said |
|---|---|---|---|---|
| an enemy that makes one play differently | 24 | all | 21 | 21 in favour (one of them misses it in his game) |
| an enemy that cancels a team | 26 | all | 20 | 16 complain, 4 neutral or in favour; 6 of the 20 from one game |
| only one way to win | 43 | 24 | 19 | 16 complain, 3 praise a game for not being so |
| pushing or throwing them into things | 16 | all | 12 | 11 like it, 1 finds it too easy |
| chain reaction | 70 | 20 | not given | 17 praise, 1 wants more of it |
| pull together, then blast | 53 | 30 | 6 | 6 like it |
| helpers that fight for you | 28 | all | about 14 | 12 like it or ask for it |
| monsters that change sides | 15 | all | 6 | 3 like it, 1 misses it, 1 neutral, 1 bored |
| break the blow while it draws back | 26 | 13 | 6 | 3 praise it, 1 neutral, 2 complain it could not be broken |
| shields one must wait out | 12 | all | 10 | 6 hate it, 4 like it |
| big one heals itself | 9 | all | 7 | 7 complain |
| callers without end | 9 | all | 8 | 7 complain, 1 laughs |
| thieves of what is yours | 8 | all | 7 | 6 complain |
| time limit, damage check | 20 | all | | 18 complain, 2 neutral |
| from all sides | 18 | all | about 12 | 8 like it |
| bursts beside you | 14 | all | 12 | 10 clear complaints |
| throws your blows back | | | 3 clear cases | 3 complain |

Rows with "all": the note names no smaller sample. Besides: 2,000 phone reviews and 2,874 Steam reviews of the Crusaders Quest games say little on tactics (17 and 89 matches); that part rests on its wiki and guides.
The note does not say which list each row was counted with. These are all the lists its scripts hold, the narrow ones first:

```
G=r"(enem\w+|boss\w*|mobs?|monsters?|elites?)"
B=r"(build|deck|run|team|strateg\w+|loadout|party|squad|comp)"
T={
'counterbuild':G+r"[^.!?]{0,90}((hard[- ]?)?counters?|negates?|invalidates?|shuts? down|useless|ruins?|destroys?|immune)[^.!?]{0,40}(your|my|certain|entire|specific|whole|some) (\w+ )?"+B+r"\b",
'adaptgood':G+r"[^.!?]{0,80}(forc\w+|mak\w+|requir\w+|need)[^.!?]{0,25}(adapt|different (strateg|approach|build|team|tactic)|switch|change (up )?(your|my))",
'stunimmune':r"(boss\w*|elites?|enem\w+)[^.!?]{0,60}(immune to|resist\w*|can.?t be) (\w+ )?(stun\w*|freez\w*|frozen|slow\w*|crowd control|cc|status|debuff\w*|poison\w*|knock\w*)",
'pull':r"(pull\w*|suck\w*|drag\w*|yank\w*|group\w*|black hole\w*|vortex) [^.!?]{0,30}(enem\w+|monsters?|mobs?|them)[^.!?]{0,30}(together|in\b|into|toward|then|before|up\b)",
'pushinto':r"(push|knock|throw|kick|slam|fling|toss|launch|smash|bounc)\w* [^.!?]{0,20}"+G+r" [^.!?]{0,25}(into|off|at (each|other|another)|against)",
'enemyheals':G+r"[^.!?]{0,40} (heals?|healing|regenerat\w+|regens?) (it ?sel\w+|them ?sel\w+|each other|other|back|to full|all|every|the)",
'shieldenemy':r"(shielded (enem|guy|unit|mob|boss)\w*|shield (enem|guy|unit|mob|bearer|knight)\w*|(enem\w+|mobs|boss\w*|monsters) with (a |big |huge |heavy |metal )?(shields?|armou?r))",
'allsides':r"(enem\w+|monsters?|horde\w*|waves?|mobs?|zombies)[^.!?]{0,50}from (all|every|multiple|both) (side|direction|angle|corner)s?|surrounded by (enem|mobs|monst|hord|zomb)\w*",
'swallow':r"(swallow\w*|devour\w*|gobbl\w*|eats?|eating|ate) (\w+ ){0,2}(enem\w+|monsters?|mobs?|each other|minions?)",
'summonbuild':r"(summon\w*|minions?|necro\w*|pets?|turrets?|skeletons?) (build|deck|army|armies|class|run|playstyle|comp|team)\w*",
'dpscheck':r"(dps check|damage check|enrage timer|hard enrage|berserk timer)",
'onlyone':r"(only (one|1|two|2|a few|a couple)( \w+)? (viable|good|useful|optimal|real) (\w+ )?"+B+r"|only viable|same "+B+r" (every|over|each))",
'broken':r"(break(ing)? the game|game[- ]breaking (combo|build|synerg)|broken (build|combo|synerg|deck)|(feel|become|becoming) (overpowered|unstoppable|a god|broken))",
'synergy':r"synerg\w+",
}
'eat':r"\b(swallow\w*|devour\w*|gobbl\w*|eats?|eating|ate) (\w+ ){0,2}(enem\w+|monsters?|mobs?|each other|minions?)\b",'chain':r"chain reaction",'infight':r"\b(enem\w+|monsters?|mobs?) [^.!?]{0,30}(fight|attack|kill|hit|hurt|damage)\w* (each other|one another|their own|other enem\w+|other monst\w+)",'steal':r"\b(enem\w+|monsters?|goblins?|boss) [^.!?]{0,30}\b(steals?|stealing|stole) (your|my|gold|loot|items?|cards?|dice)",'thornsbad':r"\b(thorns|spikes?|reflect\w*)\b [^.!?]{0,40}(enem\w+|boss)|(enem\w+|boss\w*) [^.!?]{0,40}\b(thorns|reflects?)\b"
wide lists:
F=r"(enem(y|ies)|boss(es)?|mobs?|monsters?|elites?)"
T={
'T carry/protect one':r"(hyper ?carry|glass cannon|one[- ]carry|single carry|(protect|feed|buff)(ing)? (the|my|your|one) (carry|dps|damage dealer|mage|archer))",
'T chain reactions':r"(chain reaction|chain explosion|(set|sets|setting) off (a|the|each)|cascad(e|es|ing)|domino)",
'T explode on death':r"(corpse explo|explode (on|when they|upon) (death|die)|exploding (enem|corps|bod))",
'T freeze/stun then burst':r"((freeze|freezing|frozen|stun|stunning|crowd control|\bcc\b).{0,60}(then|burst|nuke|shatter|combo))",
'T stunlock/perma freeze':r"(stun ?-?lock|perma ?-?(freeze|stun|frozen)|infinite (stun|freeze))",
'T outlast tank':r"(tank build|turtl(e|ing)|unkillable|outlast|sustain build|lifesteal)",
'T thorns':r"(\bthorns?\b.{0,40}(build|damage|reflect|stack)|reflect(ing|ed)? (build|damage)|(build|deck|run).{0,20}\bthorns?\b)",
'T summons':r"(summon(s|er|ing|ed)?\b|minions? (build|deck|army)|necromancer|skeleton army|turrets?)",
'T knockback/pull':r"(knock ?-?back|push(ing)? (them|enem\w+|monsters?)|pull(ing|s)? (them|enem\w+|monsters?) (in|toward|together)|black hole|vortex)",
'T throw/use enemies':r"(throw(ing|s)? (enem\w+|monsters?|goblins?|them (at|into|off))|(enem\w+|monsters?) (into|at) (each other|other enem|one another)|friendly fire)",
'T burn/poison stack':r"((poison|burn|bleed|dot)\b.{0,25}(build|stack|deck|run)|stack(ing|s)? (poison|burn|bleed))",
'T spam small':r"((spam|quick|small|fast|rapid) (attacks?|hits?|matches|combos?|blocks?).{0,40}(vs|or|instead|rather|over)|attack speed build|on[- ]hit)",
'T save for big':r"(sav(e|ing) (up )?(for|my|your|the) (big|ult\w*|special|combo|boss|super)|(set|setting|line|lining) up (a |the |big |huge |massive )*(combos?|chains?|match))",
'T build round one item':r"(build(s|ing)? (a (deck|run|build|team) )?around (a|one|this|that|the|single|your|certain|specific)|build[- ]defining|build around)",
'T odd weapon':r"(fishing rod|frying pan|umbrella|rubber chicken|banana|chicken).{0,60}(weapon|build|kill|hit|attack)",
'T swap leader/position':r"(position(ing)? (of|matters|your)|front ?line|back ?line|swap(ping)? (hero|character|party|position|place)\w*)",
'T heal into damage':r"(over ?heal\w*.{0,60}damage|heal\w* (deals?|into|as|becomes?|turns? into) damage)",
'T convert/charm':r"(mind control|charm(ed|ing)? (enem|monst)|convert(ing|s|ed)? enem|(enem\w+|monsters?) (fight|to fight) (for|each other)|confus(e|ed|ing) enem)",
'T random/chaos':r"(chaos (build|mage|hero|class|character)|random effects?.{0,40}(fun|love|hilar|great)|wild magic)",
'D shield/many hits':F+r".{0,40}(shields?|armou?r|barrier)|(shielded|armou?red) "+F,
'D healer first':r"(healers?\b.{0,50}(kill|first|target|focus|priorit)|"+F+r"\W.{0,20}(heals? (them|other|itself|each)|healing (other|each))|enemy healers?)",
'D reflector':F+r".{0,40}(reflects?\b|thorns|reflect(ing)? damage)",
'D thief':F+r".{0,40}(steals?|thie(f|ves))\b|(thie(f|ves)|goblin).{0,30}(steal|stole|run away)",
'D splitter':F+r".{0,50}(splits?|multipl(y|ies)|divide)\b",
'D interrupt':r"(interrupt(s|ed|ing)?\b.{0,50}(attack|cast|boss|enem|abilit|skill)|(cast|boss|enem\w+|attack).{0,30}interrupt)",
'D telegraph':r"telegraph(s|ed|ing)?\b",
'D immune':F+r".{0,50}(immun|invulnerab|invincib)|(immune|invulnerable|invincible) (enem|boss|mob)",
'D element weak/resist':r"(elemental (weak|resist|affin)\w*|(weak|resistan(t|ce)) (to|against) (fire|ice|a |certain|your|physical|magic)|rock[- ]paper[- ]scissors)",
'D time limit/enrage':r"(time limit|timer|timed (level|mission|stage|battle|fight)|enrage|dps check|damage check)",
'D attack from behind/all sides':r"(from (behind|all sides|every direction|all directions|both sides)|flank(ed|ing)?\b|back ?line.{0,30}(attack|snip|assassin|target))",
'D summoner enemy':F+r".{0,30}(spawns?|summons?) (more|minions|adds|enem|infinite|endless|other)",
'D explode near you':r"((exploding|explode|suicide|kamikaze) (enem|mob|bomb)|"+F+r" (that|which|who) explode)",
'D hard counter to build':r"((hard[- ]?)?counter(s|ed|ing)? (your|my|a|certain|specific|entire) (build|deck|team|run|strateg)\w*|forces? you (to|into) (use|play|build|adapt|change|switch|rethink)|(build|deck|run) (is|gets|was) (dead|ruined|useless|screwed|countered))",
'D mix boss gimmick':r"(boss(es)?.{0,60}(gimmick|mechanic)|gimmick.{0,20}boss)",
'D junk your board':F+r".{0,60}(curse|junk|clog|block (your|a) |lock(s|ed)? (your|a) |trash).{0,40}(deck|board|grid|hand|slot|tile|dice|die|card)",
'D sponge':r"(bullet|damage|hp|health) ?-?spong\w+",
}
```

## 12. Chaos and funny weapons (counted once)
- Same 86,825 reviews: to charm, confuse, convert or madden an enemy 24 matches, 6 true; an everyday thing as a weapon 26 matches, 7 true in 4 games, four of them one plunger gun; to make an enemy dance, sneeze, slip, trip 1 match, 1 true.
- "Chaos" stands in 197 happy reviews of 114 near games; 60 read, about 29 real praise, 4 say it hides the screen.
- Too much of it, over 22,371 near reviews, 5,440 of them unhappy: 96 matches for bad humour, 75 read, about 22 true, 18 of them about written text. 207 matches for too random or cannot see, 120 unhappy, 60 read: 31 about luck, 14 about not seeing.

```
E=r"(enem\w+|monsters?|mobs?|zombies?|goblins?|skeletons?|boss\w*)"
T={
'turn':r"(charm\w*|confus\w*|hypnoti\w*|mind[- ]?control\w*|possess\w*|berserk|madden\w*|convert\w*|brainwash\w*)[^.!?]{0,15} (the |an |your |all |some )?(\w+ )?"+E+r"\b(?! (design|types?|placement|variety))",
'object':r"(frying pan|toilet|plunger|rubber duck|rubber chicken|umbrella|banana|baguette|bubble gun|bubbles|vacuum|yo-?yo|bowling ball|bowling|trampoline|flyswatter|fly swatter|rolling pin|magnet|snowball|leaf blower|bellows|whoopee|saxophone|trombone|tuba|accordion|guitar|spoon|fork|broom|mop|chicken|fish)[^.!?]{0,30}(as a weapon|weapon|to (hit|smack|kill|beat|fight|attack)|launcher|gun|cannon)",
'dance':r"(mak\w+|forc\w+|get)[^.!?]{0,20}"+E+r"[^.!?]{0,20}(dance|dancing|sneeze|trip|slip|fart|laugh)",
'inflate':r"("+E+r"[^.!?]{0,30}(inflat\w+|balloon\w*|bounc\w+|roll\w* (into|over|down)))|((inflat\w+|bounc\w+) [^.!?]{0,20}"+E+")",
}
bad humour: H=re.compile(r"(?:unfunny|not (?:that |very |really |even )?funny|cringe\w*|(?:humou?r|jokes?|comedy|quirk\w*|silli\w+|goof\w*|memes?|gag|gags|wacky|zany)[^.!?]{0,60}(?:annoy\w*|old|tired\w*|forced|too much|wears?|wore|overdone|grat\w+|constant\w*|tryhard|try[- ]hard|flat|childish|immature|lol)|(?:annoy\w*|forced|too much|tired of|overdone|childish|immature|constant)[^.!?]{0,40}(?:humou?r|jokes?|quirk\w*|silli\w+|goof\w*|memes?|wacky))",re.I)
too random, cannot see: N=re.compile(r"(?:too (?:much )?(?:random|rng|chaotic)|random\w*[^.!?]{0,40}(?:frustrat\w*|unfair|annoy\w*|cheap|bullshit|ruin\w*)|(?:can'?t|cannot|hard to|impossible to|couldn'?t) (?:see|tell|read|follow)[^.!?]{0,60}(?:screen|happening|going on|effects?|enem\w+|character)|(?:out of (?:my|your) control|no control over|lack of control)|visual (?:clutter|noise|chaos))",re.I)
```

## 13. Where the second count differs from the first
| | first count said | second count found |
|---|---|---|
| Nomad Idle cut its crowd | about 10 of 132 name it, as what killed the show | 9 of 132; only 2 or 3 miss the show or the feeling, 3 or 4 say it slowed their growth |
| wish for choices that count | third, 39 of 433 | 2 of about 65: not a top wish |
| wish for team play, for less luck | 12 and 14 of 433 | 2 and 1 of about 65: rare in both |
| the joke in play | mostly bodies that fly | bodies are not ahead: enemy, body, weapon, combination about level |
| done by hand | 14 % of satisfying | 8 %, most of it from two games |
| repeats and luck | named as complaints of disliked games, not compared | real, but unhappy players of liked games say both more often |
| money | 6.4 % | 10.1 % by words, about 7 % after reading |
| number of happy reviews | 3,638 / 5,078 / 16,931 | 3,637 / 5,077 / 16,925 (doubles taken out) |

## 14. Places where the notes do not agree with themselves
- "Broken" is called the thing that sets disliked games apart. By the same table money (10.1 against 5.1 %) and machine-made (4.4 against 1.1 %) differ by a larger factor. They were not read by hand on the liked side, and half of the machine-made row is one game.
- The first count of "funny" says about 40 places are about play in its summary; its own table adds up to about 35.
- Monsters turned to your side: 24 matches with 6 true in one note, 15 with 6 true in another. Two different word lists.
- Two notes searched 86,825 reviews, a third 98,848: the third took more tables (`reviews`, `recent_reviews`, `blocks_lc_reviews`, `blocks_reviews`, `negative_deep_reviews`).
- Monsters hurting each other: 11 true in the wide search, 2 matches and no praise in the second count, 3 of 4 in favour in the team search. Different bases and words; all too few to say anything.

## 15. To count again
1. Take the near games (section 2), then the 25 (section 3) and the liked ones (section 4).
2. Fetch the newest reviews of the 25, add those in the database, take out doubles and other letters.
3. Run the word lists. One review is one match for a row, whatever number of times the word stands in it.
4. Shuffle the matches, read 25 a row, at most 3 a game, about 75 letters to each side of the word.
5. Share = matches divided by reviews, times the true part.
The newest reviews change every day, so the matches will move a little. Who sorts by hand will move some too: treat a gap of 2 or 3 places as none.

## 16. What the numbers cannot say
- They are shares of the reviews read, not of buyers. Newest first means that late complaints weigh more in the disliked group.
- English only, one reader, short pieces and not whole reviews.
- With 25 read, a share like 72 % can be off by about 18 points either way.
- The places sorted by hand in the second count were not kept one by one, so its totals by hand are "about".
- A word found is not praise. "Look", "music" and "friends" are only mentions.

## Appendix: word lists of the first count of complaints
```
same builds / choices that change nothing: `(no|lack of|little|zero|not (?:much|enough|a lot of)|limited|minimal|shallow|same|one|only|more|real|meaningful|interesting|any) (?:\w+ ){0,2}(?:builds?|build variety|build diversity|customi[sz]ation|choices?|decisions?|synerg(?:y|ies))|doesn'?t change (?:how|the way|your)|(?:upgrades?|perks?|skills?|talents?|weapons?) (?:\w+ ){0,3}(?:boring|bland|uninteresting|useless|meaningless|pointless|feel the same|are the same)|just (?:stats?|numbers|percent)|\d ?% (?:more )?(?:damage|dmg|increase)`
repeats / too little in it: `repetiti|repetative|same (?:thing|level|map|enem|boss|stage|fight|mission|room)|lack(?:s|ing)? (?:of )?(?:content|variety)|not enough (?:content|variety)|more (?:content|variety|enem|maps|levels|bosses|stages)|(?:little|low|no|light on|thin on) (?:content|variety)|too short|over and over|gets? (?:boring|old|stale)|got (?:boring|old|stale)|barebones|bare bones`
grind / slow growth: `\bgrind|respect (?:your|my|the player'?s?|a player'?s) time|waste of time|tedious|slow progress|progress(?:ion)? is (?:\w+ ){0,2}slow`
weak hits, spongy enemies, no power: `spong|peashooter|no impact|lack(?:s|ing)? (?:of )?(?:impact|punch|weight)|feels? (?:weak|weightless|floaty|unsatisfying)|unsatisfying|(?:don'?t|never|not) feel (?:\w+ ){0,2}(?:power|strong|stronger)|power fantasy|too much (?:hp|health)|(?:hp|health) (?:bars?|pools?)|feel(?:ing)? (?:\w+ ){0,2}(?:powerful|overpowered|stronger|weaker)|enem(?:y|ies) (?:just )?(?:get|have|has|with) (?:\w+ ){0,3}(?:hp|health)`
nothing to do in the fight: `(?:just|only|simply|nothing (?:to do )?but|mostly) (?:sit|sitting|watch|watching|stand|standing|wait|waiting)|plays? itself|no (?:control|agency|interaction|interactivity|input|gameplay|strategy|skill involved)|nothing (?:to|you can) do|not much to do|don'?t (?:really )?do (?:much|anything)|can'?t control|mindless|no actual game`
heroes not all useful / no team play: `(?:only|just) (?:one|two|three|a few|a couple|a handful)(?: of)?(?: the)? (?:\w+ ){0,2}(?:heroes|hero|characters?|class(?:es)?|units?|tems?|kadomon|mons|champions)|(?:heroes|characters?|class(?:es)|units|tems|mons|champions) (?:\w+ ){0,3}(?:useless|worthless|unusable|weak|unviable|trash|garbage|feel the same|identical|are the same|play the same)|team ?(?:comp|composition|building|work|synergy)|same (?:team|heroes|characters)|synerg\w+ (?:between|with)`
cannot read it: `can'?t (?:see|tell|read)|cannot (?:see|tell|read)|hard to (?:see|tell|read|understand|follow)|no idea (?:what|why|how)|confus|clutter|not explained|doesn'?t (?:explain|tell)|no (?:explanation|tutorial|information|info)|unclear|visual (?:noise|chaos|mess)|unreadable|poorly explained|no tooltip`
broken, crashes, lost saves, abandoned: `\bbug(?:s|gy|ged)?\b|crash|soft ?lock|abandon|unfinished|lost (?:all )?(?:my|your) (?:save|progress)|save file|unoptimi|lag\b|laggy|freez|dead game`
luck cannot be steered: `\brng\b|\bluck\b|random(?:ness|ly)?\b|re-?rolls?`
sudden walls / unfair: `unfair|difficulty (?:spike|curve|wall|jump)|one[- ]?shot|instantly (?:die|dead|kill)|hit a wall|impossible|unbalanced|imbalanced|balanc`
money tricks: `microtransact|cash ?grab|\bdlcs?\b|pay ?(?:to|2) ?win|p2w|greed|battle pass|gacha|monetiz|cash shop|overpriced|not worth (?:the|its|full) (?:price|money|\$)`
clearing up loot by hand: `inventory (?:management|space|system|full)|(?:sort|sorting|filter|filters|salvag\w+|go through|sift\w*) (?:\w+ ){0,4}(?:loot|gear|items?|chests?|inventory)|auto[- ]?(?:equip|sell|salvage|merge)|micro ?manag`
slow, dead time: `(?:so|too|very|painfully|extremely|feels?) slow|slow(?: |-)?paced|move(?:ment)? speed|(?:runs?|matches|stages|missions) (?:\w+ ){0,3}(?:too long|drag)|drags? on|\bwaiting\b`
machine-made art: `\bai\b[- ](?:slop|art|generated|gen|images?|assets?|use|usage|voice)|\bai slop|generative ai|gen ?ai|uses? ai\b`
friends / finding others: `\bco-?op\b|multiplayer|with (?:my |a )?friends?|matchmaking`
art, animation: `\bart ?style|\bart\b|visual|graphics|animation|beautiful|gorgeous|sprites`
funny, cute, charm: `\bfunny|hilarious|\bcute|charm|adorable|humou?r|silly|goofy|quirky|whimsic|laugh`
satisfying: `satisf`
music, sound: `\bmusic|soundtrack|\bost\b|sound design`
```
