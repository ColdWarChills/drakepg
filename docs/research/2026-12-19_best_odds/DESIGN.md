# What the selling games of the best kinds are, and the smallest test of each (2026-12-19)

The game designer's part of the direction study. Counted by Claude with `scripts/market/common.py` on `game_intel.db` (read only), same population and definitions as `RESULT.md` and `CANDIDATES.md`: paid Steam games, $4.99-19.99, first released 2025-01-01 to 2026-11-17, **self-published only** (21,385 games). A hit = 1,000+ reviews in the first 30 days. "Unsold" = under 100 reviews today. Every claim carries its count and source: **[count]** = Claude's count on the database, **[blind]** = a second scorer who did not know which games were hits, **[judgment]** = Claude's opinion, kept rare; **[web]** = a web search on 2026-12-19 (pages found, not sales). Scripts and raw scores are in the session scratchpad, not in the repo: `C:\Users\Epic\AppData\Local\Temp\claude\s\959257357673\scratchpad\d\` (`TRAITS_FROZEN.txt` the traits as fixed, `traits.py` the rules, `hand.py` Claude's hand scores, `blind_scores.csv` + `blind_key.json` the blind scores, `marks.py` sequels/known studios/co-publishers, `adj.py` the off-kind adjustment, `unsold.txt` the drawn unsold games). A reboot may clear that folder.

How the kinds were taken (they reproduce CANDIDATES exactly): 3 = tag Incremental, played alone (31 / 1,391); 3b = tags Incremental + 3D (16 / 344); 4 = tag Action Roguelike, playable with others (16 / 396); 5 = tags First-Person + Online Co-Op (27 / 672); 5b = tags First-Person + Co-op (33 / 638; the hit list CANDIDATES prints under "kind 5" is this one); 6 = tag Cleaning (13 / 186). 88 different hits in all.

## The short answer

1. **The wording of the store page does not reliably separate the hits from the unsold games of the same kind.** 15 yes/no traits, fixed before the unsold games were drawn, scored on every hit and on 25 random unsold games per kind (and, for the 12 traits a rule can read, on all unsold games of the kind). The three traits Claude scored by hand looked like they separated (a goal a clip shows in the first sentence: kind 3 hits 20/31 against unsold 7/25), but a blind second scorer, given the same rules without knowing which games sold, did not confirm it (kind 3: 4/31 against 4/25) **[blind]**. "Not confirmed" is not "refuted": the blind scorer said yes so rarely (kind 4: 0 of 16 hits on all three traits) that it could not show a gap either way. The unsold games do copy the hits' pitch almost word for word ("Sort over 4,000 adorable kitty plushies onto shelves... earn money... unlock handy upgrades", 8 reviews).
2. **Listing facts that do differ, by count:** a higher price in kinds 4 and 5b (under $10: 8/16 and 18/33 hits against 84% of unsold; median $9.99-10.49 against $7.99), 4+ players in 3b (4/16 against 3%), more languages (median 11-15 against 4-10 per kind; today's state, partly added after success), Simplified Chinese in kinds 5/5b (27/27 and 31/33 hits against 52-53% of unsold), and **being early in a wave**: the "tidy up / sort N things" format went 2 hits of 2 games (2026 Q2), then 1 of 40, then 1 of 98 **[count]**.
3. **Ranking (cleaned of sequels, known studios, co-publishers and games that are another kind; the second number also takes the off-kind share out of the games, section 5):** cleaning (6) 11 / 186 = 5.9%, adjusted 6.4%; 3D incremental (3b) 12 / 344 = 3.5%, adjusted 4.6%; first-person co-op (5b) 19 / 638 = 3.0%, adjusted 3.7%; first-person online co-op (5) 14 / 672 = 2.1%, adjusted 2.6%; incremental alone (3) 20 / 1,391 = 1.4%, adjusted 1.6%; co-op action roguelike (4) 3 / 396 = 0.8%, adjusted 1.2%, about the 1.2% base rate. Kind 4's 4.0% came from games that are another kind (R.E.P.O., Megabonk, YAPYAP) or from known studios.
4. **What the hits of the two best kinds share, read from the hits themselves:** one physical chore that people know from life, a giant pile you can see from the first second, a tool that gets bigger, and an object that was new to the shelf when the hit came out (a moon, a potato, a giant egg, leaves, dice, dragons). The first-person co-op hits share one physical object or vehicle that a group of friends must handle together and can fail at in a funny way (a vase, an RV, a fish, a pyramid brick). The recipe is something a new game can have on purpose; a new object is not, for long (point 6). Whether a given object sells is not in the data: the unsold games have the same recipe.
5. **Today's game carries over to none of the kinds** (a matched block row is a puzzle verb; no hit of any of these kinds has one; self-published Match 3: 0 hits in 178).
6. **No concept object in section 6 is free** (web search, 2026-12-19) **[web]**: near-twins exist for the balloon (Lost in the Post, demo 29 December), the stair move (Carry On Together, FRAGILE!) and the freezer (Thaw, Big Ice, FROSTVAULT); barnacle hulls are crowded; gum scraping (a 2D incremental and Roblox games) and the wedding cake (part of other co-op games) are used in another form. Nearly all of these came out in November-December 2026, after the database ends: objects get copied within weeks. The closest live run, Carry On Together ($7.99, with a publisher), has about 120 reviews three weeks in, under a hit.

---

## 1. What each hit is

One line per hit, 88 hits, biggest first. The verb, toy and clip are Claude's read of the store text and title **[judgment]**; players and session come from the store text (a session length is almost never stated: "not stated"). Links go to the store pages. Marks: *sequel/re-release*, *known studio or IP*, *co-publisher listed* (a second name in the publisher field, e.g. Krafton, PlayWay, Coffee Stain, Gamersky, Outersloth, Shochiku, Crytivo), *not this kind* (tagged into the kind but plainly another kind).

| game (first-month reviews) | kinds | what the player does | the toy in the first minute | session (store text) | players | 5-second clip | marks |
|---|---|---|---|---|---|---|---|
| [Schedule I](https://store.steampowered.com/app/3164500) (143,592) | 5b | cook and deal drugs, grow an empire | a mixing table | not stated | with others (count not stated) | a lab mixing, then a street deal | - |
| [How to Fish](https://store.steampowered.com/app/4001890) (58,829) | 5,5b | fish, shoot, upgrade, sail home with friends | a fishing rod with physics fish | not stated | 1-4 | friends reeling a huge fish onto a small boat | - |
| [R.E.P.O.](https://store.steampowered.com/app/3241660) (58,175) | 4,5,5b | find and carry fragile loot out while monsters hunt | a physics vase that breaks if bumped | not stated | 1-6 | friends carrying a vase, one bumps it, a monster appears | not this kind (4) |
| [Megabonk](https://store.steampowered.com/app/3405340) (32,817) | 4 | run, jump, auto-attack a horde, pick upgrades | a 3D character bonking through enemies | not stated | with others (count not stated) | a tiny hero mowing through thousands of enemies | not this kind (4) |
| [RV There Yet?](https://store.steampowered.com/app/3949040) (27,344) | 5,5b | drive an RV home with friends, winch it | a wobbly RV on a mountain road | not stated | with others (count not stated) | an RV sliding down a hill while friends winch it | - |
| [Moon Sweepers](https://store.steampowered.com/app/5335510) (10,335) | 3b,5b,6 | sweep moon dust, sell it, upgrade tools | a toothbrush on a dusty moon | not stated | 1-16 | a toothbrush scrubbing moon dust, later vacuum trucks | - |
| [Bills Must Be Paid](https://store.steampowered.com/app/4421010) (8,297) | 3,3b | smash piggy banks, buy upgrades | a piggy bank that bursts into coins | "short" | alone | coins spraying from smashed piggy banks, a debt counter falling | - |
| [StarRupture](https://store.steampowered.com/app/1631270) (7,792) | 5,5b | build factories, fight aliens | automation belts | not stated | with others (count not stated) | a base of conveyor belts under alien attack | known studio or IP |
| [Shelldiver](https://store.steampowered.com/app/3862670) (6,085) | 3 | dive, catch jellyfish, sell | a turtle diving with a net | not stated | alone | a turtle netting glowing jellyfish underwater | - |
| [Jump Space](https://store.steampowered.com/app/1757300) (5,716) | 5b | crew a spaceship with friends | ship stations | not stated | 1-4 | a crew repairing a ship in a fight | - |
| [FlyKnight Enhanced Edition](https://store.steampowered.com/app/3108510) (4,830) | 5,5b | crawl a dungeon, fish | first-person sword and rod | not stated | with others (count not stated) | an old-school dungeon in first person | sequel/re-release |
| [Potato Please](https://store.steampowered.com/app/5266240) (4,796) | 3b,6 | peel potatoes with a knife | a knife peeling a physics potato | not stated | with others (count not stated) | a potato peel curling off in one strip, a mountain of potatoes | - |
| [YAPYAP](https://store.steampowered.com/app/3834090) (4,774) | 4,5,5b | vandalize a wizard tower with spells, flee monsters | spells cast by voice / wand | not stated | 1-5 | minions smashing a tower while a beast chases | not this kind (4) |
| [Cat Mail Co.](https://store.steampowered.com/app/4380490) (4,690) | 5,5b | sort and deliver parcels as a cat | parcels placed by hand | not stated | with others (count not stated) | cats stacking parcels in a post office | co-publisher listed |
| [VEIN](https://store.steampowered.com/app/1857950) (4,514) | 5b | survive zombies, build a base | an open zombie town | not stated | with others (count not stated) | a base under zombie attack | known studio or IP |
| [Can 'Em All](https://store.steampowered.com/app/5133900) (4,418) | 3,3b | shoot creatures, can them, sell | a gun that turns cute creatures into bodies to carry | not stated | alone | cute creatures shot, dropped in a canning machine, cans rolling out | - |
| [Drag'n Wash](https://store.steampowered.com/app/4739660) (3,861) | 6 | wash dragons | a sponge on a dragon | not stated | alone | an adult dragon-washing scene | - |
| [Sir, We Have an Orc Problem](https://store.steampowered.com/app/4594150) (3,583) | 3 | build guns, watch orcs die | bullets and lasers into a crowd | not stated | alone | a wall of orcs melting under turrets | - |
| [CRACK](https://store.steampowered.com/app/4312190) (3,386) | 3b,5,5b,6 | crack a giant egg, upgrade tools | a hammer on a giant egg | not stated | 1-4 | friends hammering a giant egg in a lab | - |
| [Deskrawl: Idle ARPG](https://store.steampowered.com/app/4623570) (3,263) | 3,3b | let a hero fight on the desktop edge | a tiny hero that fights while you work | not stated | alone | a strip of fighting at the bottom of a desktop | co-publisher listed |
| [Keep on Mining!](https://store.steampowered.com/app/3769130) (3,234) | 3 | click rocks, buy pickaxes | a rock that breaks into ore | "short" | alone | a pickaxe cracking rocks, numbers popping | - |
| [Berry Bury Berry](https://store.steampowered.com/app/3370870) (3,200) | 3,3b | grow berries, toss them down a hole | a berry thrown into a dark hole | not stated | alone | berries flying into an ominous hole, money ticking up | co-publisher listed |
| [The Headliners](https://store.steampowered.com/app/3059070) (3,166) | 5,5b | film monsters for the news with friends | a camera in a monster city | not stated | 1-8 | friends filming a monster, one gets eaten | - |
| [Burglin' Gnomes](https://store.steampowered.com/app/3844970) (3,128) | 5b | burgle houses as gnomes | tiny gnomes and huge objects | not stated | with others (count not stated) | gnomes dragging a phone across a table | - |
| [Dice Hoarder](https://store.steampowered.com/app/3687090) (3,128) | 6 | sort dice into sets in a shop | a die picked up and placed | not stated | alone | a shop of scattered dice becoming sets | - |
| [MIMESIS](https://store.steampowered.com/app/2827200) (3,062) | 5 | scavenge with friends while mimics copy voices | a monster with your friend's voice | not stated | with others (count not stated) | a friend who is not your friend | co-publisher listed |
| [One More Lawn](https://store.steampowered.com/app/5378110) (3,016) | 5b | mow lawns on a riding mower | a mower leaving stripes | not stated | 1-6 | perfect stripes on a lawn, a funny radio song | - |
| [Crimson Moon](https://store.steampowered.com/app/4317690) (2,893) | 4 | melee bosses solo or with a friend | heavy sword combos | not stated | with others (count not stated) | an angel-hybrid slashing a demon boss | known studio or IP |
| [Playrooms](https://store.steampowered.com/app/5037510) (2,830) | 3,6 | pick up thousands of balls | a vacuum or hands pulling in balls | not stated | alone | a room carpeted in balls emptied; a shape in the dark | - |
| [Waterpark Simulator](https://store.steampowered.com/app/3293260) (2,788) | 5b | build and run a waterpark | guests on slides with ragdoll physics | not stated | with others (count not stated) | a guest launched off a slide | - |
| [Escape from Playtime](https://store.steampowered.com/app/2087540) (2,757) | 5,5b | escape a toy factory with friends | a small critter body | not stated | 1-7 | tiny critters running from a big monster | known studio or IP |
| [Here Comes the Horde](https://store.steampowered.com/app/5066010) (2,750) | 3 | buy troops, watch them hold the castle | a screen filling with troops | not stated | alone | thousands of troops clashing with undead | - |
| [How Many Dudes?](https://store.steampowered.com/app/3934270) (2,728) | 3 | recruit dudes, send them at a boss | a crowd of dudes against a gorilla | not stated | alone | hundreds of tiny dudes swarming one gorilla | known studio or IP |
| [LORT](https://store.steampowered.com/app/2956680) (2,545) | 4 | shoot, loot, stack powerups with friends | third-person guns with silly powerups | not stated | 1-8 | 8 players shooting a giant enemy | - |
| [Funnel Runners](https://store.steampowered.com/app/3712080) (2,448) | 5,5b | scavenge parts, fix a van, flee a tornado | a tornado ripping up a city | not stated | 1-7 | a van driving away from a tornado | - |
| [Fortune Mill](https://store.steampowered.com/app/4731620) (2,445) | 3 | throw darts, drop pachinko balls, scratch tickets | a dart board and pachinko board paying coins | not stated | alone | darts, balls and tickets paying out at once | - |
| [We Were Here Tomorrow](https://store.steampowered.com/app/2315050) (2,376) | 5,5b | solve puzzles by talking to a partner | a walkie-talkie | not stated | with others (count not stated) | two players in different rooms describing symbols | sequel/re-release; known studio or IP |
| [Killer Bean](https://store.steampowered.com/app/1597080) (2,124) | 4 | shoot in slow motion | bullet time with a coffee-bean hero | not stated | with others (count not stated) | a bean diving in slow motion, guns blazing | known studio or IP |
| [Carnival Hunt](https://store.steampowered.com/app/1181550) (2,000) | 5,5b | 5 bunnies escape, 1 player hunts | noisy wind-up keys | not stated | 1-6 | a monster chasing bunnies through a carnival | co-publisher listed |
| [33 Immortals](https://store.steampowered.com/app/958520) (1,917) | 4 | run a 33-player co-op action roguelike | a crowd of players vs a boss | not stated | 1-33 | 33 heroes on one huge boss | known studio or IP |
| [Whisper of the House](https://store.steampowered.com/app/2589500) (1,911) | 6 | tidy and decorate rooms | items to drag into place | not stated | alone | a messy pixel room becoming neat | co-publisher listed |
| [Species: Unknown](https://store.steampowered.com/app/2747330) (1,909) | 5 | do missions on a ship hunted by a creature | a flashlight and gun | not stated | 1-4 | a creature in a dark corridor | - |
| [Supermarket Chaos](https://store.steampowered.com/app/4800590) (1,867) | 3b,6 | pick up products, shelve them | a product snapping into a shelf slot | not stated | with others (count not stated) | a messy aisle turning into full shelves | - |
| [How They Built the Pyramids](https://store.steampowered.com/app/5458210) (1,865) | 3b,5,5b | make bricks, haul them up a pyramid | a brick carried to a ramp | not stated | 1-8 | friends hauling bricks up a half-built pyramid | - |
| [Spilled!](https://store.steampowered.com/app/2240080) (1,859) | 6 | collect sea trash from a boat | a net and recycling | "short" | alone | a boat clearing an oil spill | - |
| [Keep Digging](https://store.steampowered.com/app/3585800) (1,846) | 5,5b | dig down 5,000 m with friends | a drill and pickaxe in voxel dirt | not stated | 1-8 | friends tunnelling down, ore glinting | - |
| [Car Service Together](https://store.steampowered.com/app/3501070) (1,830) | 5,5b | repair cars with friends | a car on a lift | not stated | with others (count not stated) | friends pulling an engine | co-publisher listed |
| [Guilty as Sock!](https://store.steampowered.com/app/3400930) (1,776) | 5,5b | argue a court case as socks | absurd evidence | not stated | with others (count not stated) | sock lawyers shouting objection | - |
| [恋爱吗？我家猫会后空翻](https://store.steampowered.com/app/3998800) (1,771) | 3 | watch filmed scenes, pick lines | live-action romance scenes | not stated | alone | a filmed date with choice buttons | not this kind (3) |
| [Escape Simulator 2](https://store.steampowered.com/app/2879840) (1,714) | 5,5b | solve escape rooms | objects to pick up and combine | not stated | with others (count not stated) | a room full of clues and a code lock | sequel/re-release; known studio or IP |
| [One Way Tickets](https://store.steampowered.com/app/4817620) (1,698) | 3 | drive a car through enemies, upgrade it | a car ramming enemies | not stated | alone | a car smashing through a crowd on a side-scrolling road | - |
| [Sludgineers](https://store.steampowered.com/app/4073860) (1,685) | 3,6 | suck up sludge, refine it | a vacuum truck on polluted ground | not stated | alone | sludge sucked up from a field, the field turning green | co-publisher listed |
| [Mycelarium](https://store.steampowered.com/app/5181520) (1,645) | 3 | grow fungus threads toward food | a mycelium line spreading | not stated | alone | threads spreading across a forest floor | - |
| [BitCraft Online](https://store.steampowered.com/app/3454650) (1,595) | 3b | gather, craft and build in an online world | a skill bar rising | not stated | with others (count not stated) | a town of players building | known studio or IP; not this kind (3b) |
| [FBC: Firebreak](https://store.steampowered.com/app/2272540) (1,540) | 5b | shoot paranormal enemies in a 3-player team | FPS guns | not stated | with others (count not stated) | three agents in an office firefight | known studio or IP |
| [Fell & Sell](https://store.steampowered.com/app/4627110) (1,537) | 4 | slay in a dungeon, sell loot in a shop | loot to carry back | not stated | with others (count not stated) | a dungeon fight, then loot on a shelf | co-publisher listed |
| [Gamblers Table](https://store.steampowered.com/app/3618390) (1,529) | 3 | toss coins for money, hire flippers | a coin flipping on a table | not stated | alone | a table of coins flipping by little helpers | - |
| [Master Healer Kale with useless party](https://store.steampowered.com/app/4634490) (1,519) | 3 | heal a party, buy skills | heal bars on three useless heroes | 4 hours | alone | a healer keeping a dumb party alive | - |
| [DinoBones: Tidy Up the Museum](https://store.steampowered.com/app/5064340) (1,509) | 6 | find and assemble dinosaur bones | a bone snapping onto a skeleton | not stated | with others (count not stated) | a skeleton rebuilt in a museum hall | - |
| [Sephiria](https://store.steampowered.com/app/2436940) (1,498) | 4 | fight and collect artifacts in a tower | top-down attacks with item grid | not stated | with others (count not stated) | a bunny hero slashing demons | known studio or IP |
| [Love Curse: Find Your Soulmate](https://store.steampowered.com/app/3069120) (1,482) | 3 | read a romance visual novel | dialogue choices | not stated | alone | a drawn romance scene | not this kind (3) |
| [Selkie's Salvage&Co.](https://store.steampowered.com/app/4984870) (1,473) | 3,3b | fish up scrap, grind it | a fishing line pulling junk | not stated | alone | a hook pulling scrap from a flooded city, a grinder eating it | co-publisher listed |
| [Scarlet Skips](https://store.steampowered.com/app/4513480) (1,463) | 3,3b | press one button to skip rope | a jump rope and one key | not stated | alone | a girl skipping rope ever higher, a score flying up | - |
| [Zombieville USA 3D](https://store.steampowered.com/app/1801520) (1,460) | 4 | shoot zombies in a 3D arcade view | a gun into a horde | not stated | with others (count not stated) | a top-down shooter in a zombie street | sequel/re-release; known studio or IP |
| [DON'T SCREAM TOGETHER](https://store.steampowered.com/app/2692990) (1,460) | 5,5b | walk through a forest without screaming | voice chat that kills you if loud | not stated | with others (count not stated) | friends whispering, then a scare and everyone dies | sequel/re-release; known studio or IP |
| [The Lantern of the Laughless Saint](https://store.steampowered.com/app/3849000) (1,455) | 5b | explore an island RPG | first-person fantasy | not stated | with others (count not stated) | a Morrowind-like island | - |
| [Invokyr](https://store.steampowered.com/app/3883570) (1,396) | 5,5b | play a cursed board game with friends | dice that summon horrors | not stated | 1-6 | a giant board game, a monster from a die roll | co-publisher listed |
| [Rock Bottom](https://store.steampowered.com/app/4297840) (1,391) | 3 | mine down through layers | a pickaxe swing | not stated | alone | a miner digging down through bright layers | - |
| [Chef Knight](https://store.steampowered.com/app/4304930) (1,385) | 3 | kill monsters, cook them, sell dishes | a sword that drops ingredients | not stated | alone | a knight slicing a monster, then plating it | - |
| [Rip It! Card Collector](https://store.steampowered.com/app/5088440) (1,371) | 3,3b | rip open card packs, sell dupes, fill a binder | a booster pack torn open | 3-5 hour | alone | a pack ripped, a rare card shining, a binder page filling | - |
| [Find The Needle](https://store.steampowered.com/app/5160800) (1,332) | 3,3b | dig through a hay mountain for needles, automate | a pitchfork in a hay pile | not stated | alone | a mountain of hay, a needle glinting, then belts and excavators | - |
| [Leaf it Alone](https://store.steampowered.com/app/3981100) (1,315) | 3,3b,6 | rake leaves | a rake moving leaf physics | not stated | alone | a yard of leaves raked into piles | - |
| [Neon Abyss 2](https://store.steampowered.com/app/2235200) (1,313) | 4 | shoot through rooms, stack items | item synergies | not stated | with others (count not stated) | neon platform rooms full of bullets | sequel/re-release; co-publisher listed |
| [WindStop Strategy](https://store.steampowered.com/app/2646320) (1,221) | 3 | lead a martial-arts sect in a story | turn-based fights | not stated | alone | a wuxia battle map | not this kind (3) |
| [Whisper Mountain Outbreak](https://store.steampowered.com/app/1953230) (1,212) | 4 | escape a cursed mountain with friends | clues and zombies | not stated | 1-4 | pixel survivors in an isometric town at night | known studio or IP; not this kind (4) |
| [The Midnight Walkers](https://store.steampowered.com/app/2795540) (1,194) | 5 | shoot zombies and extract loot | guns and loot | not stated | with others (count not stated) | a zombie mall shoot-out | - |
| [Astro Prospector](https://store.steampowered.com/app/3503440) (1,173) | 3 | fly a ship, mine coffee, shoot | a ship in a bullet storm | not stated | alone | a ship mining asteroids under fire | co-publisher listed |
| [Chained Beasts](https://store.steampowered.com/app/3569420) (1,152) | 4 | fight chained to friends | a chain that swings enemies | not stated | 1-4 | gladiators chained together flinging foes | - |
| [Boba Cafe Simulator](https://store.steampowered.com/app/3683770) (1,150) | 5,5b | run a boba shop | making drinks by hand | not stated | with others (count not stated) | first-person boba making | co-publisher listed |
| [Keep on Mining! - Worlds](https://store.steampowered.com/app/4286550) (1,145) | 3 | click rocks across worlds | a rock that breaks into ore | not stated | alone | as Keep on Mining! in new worlds | sequel/re-release |
| [Path of Idle: Old Gods Rising](https://store.steampowered.com/app/4243990) (1,141) | 3 | let a party auto-fight, pick loot | an auto-battle with loot drops | not stated | alone | a party auto-fighting with loot raining | - |
| [Pratfall](https://store.steampowered.com/app/4244510) (1,139) | 4,5,5b | fall and dig down a cave with friends | a fall that ragdolls you | not stated | 1-6 | friends falling down a shaft, one grabbing another | not this kind (4) |
| [Click Mage](https://store.steampowered.com/app/3228180) (1,133) | 3 | click to mine and build an island | a click that gathers | not stated | alone | an island growing from clicks | - |
| [Vital Shell](https://store.steampowered.com/app/3741860) (1,124) | 4 | pilot a mech through waves | mech weapons | not stated | with others (count not stated) | a mech in an arena of enemies | not this kind (4) |
| [Flock Around](https://store.steampowered.com/app/3618030) (1,124) | 5,5b | photograph birds with friends | a camera and a bird guide | not stated | with others (count not stated) | friends snapping a rare bird | co-publisher listed |
| [Sineus Arena Survivors](https://store.steampowered.com/app/4227400) (1,082) | 4 | survive waves and defend a stronghold | auto weapons and towers | not stated | with others (count not stated) | a hero and towers vs a horde | - |
| [Brick by Brick: Tidy Up the Small Town!](https://store.steampowered.com/app/5228920) (1,024) | 3b,5,5b,6 | pick up bricks, place them in buildings | a brick clicking into a wall | not stated | 1-5 | a scattered pile becoming a house | - |
| [Wielders of the Essence](https://store.steampowered.com/app/3546610) (1,015) | 3 | survive a horde, build a town between runs | spells into a horde | not stated | alone | a mage blasting a horde, a town growing | co-publisher listed |

What the table shows, per kind, counting only the hits left after the marks ("clean" hits) **[count]**:

| kind | clean hits | 3D | first-person | 2D or pixel | playable with others | 4+ players in the text | under $10 | released 2026 | main activity known from life (Claude) |
|---|---|---|---|---|---|---|---|---|---|
| 3 incremental, alone | 20 | 6 | 5 | 13 | 0 | 0 | 18 | 16 | 8 |
| 3b 3D + incremental | 12 | 12 | 9 | 0 | 6 | 4 | 11 | 11 | 9 |
| 4 action roguelike with others | 3 | 2 | 0 | 0 | 3 | 2 | 0 | 3 | 0 |
| 5 first-person, online co-op | 14 | 9 | 14 | 0 | 14 | 11 | 12 | 8 | 5 |
| 5b first-person, co-op | 19 | 12 | 19 | 0 | 19 | 13 | 14 | 11 | 7 |
| 6 cleaning | 11 | 9 | 9 | 1 | 6 | 3 | 10 | 9 | 11 |

In words:
- **3 (incremental, alone):** 20 clean hits by 20 developers, none bigger than 8,297. Short, cheap ($4.99-9.99 for 18 of 20), one action repeated (smash, toss, mine, dive, rip packs) with a counter that grows. 13 of 20 are 2D. Three hits are not this kind (two romance stories and a wuxia strategy game tagged Incremental).
- **3b (3D + incremental):** all 12 clean hits are first-person or 3D chores with a pile: sweep a moon, peel potatoes, crack an egg, rake leaves, haul pyramid bricks. 11 of 12 came out in 2026.
- **4 (action roguelike with others):** of 16 hits, 6 are another kind (co-op horror R.E.P.O., YAPYAP, Whisper Mountain; physics co-op Pratfall; solo Megabonk and Vital Shell) and 7 are sequels, known studios or co-published. Three clean hits remain: LORT 2,545, Chained Beasts 1,152, Sineus Arena Survivors 1,082, all priced $10.99-19.99.
- **5 / 5b (first-person with friends):** 19 clean hits. Two groups: co-op horror with a job (R.E.P.O., The Headliners, YAPYAP, Funnel Runners; 6-7 of the clean hits carry a horror tag) and co-op physical jobs or trips (How to Fish, RV There Yet?, One More Lawn, Keep Digging, How They Built the Pyramids, Moon Sweepers). 13 of 19 state 4+ players. Schedule I alone holds 38% of 5b's hit reviews.
- **6 (cleaning):** all 11 clean hits name a chore anyone knows (clean, wash, peel, rake, sort). Each uses a different object: moon dust, potatoes, dragons, a giant egg, dice, balls in a playroom, ocean waste, dinosaur bones, leaves, bricks.

## 2. Hits against the unsold

**The traits were fixed before drawing the unsold games** (`TRAITS_FROZEN.txt` in the scratchpad), after Claude had read every hit. They are scored from the game's name and short store text only, never from tags, because players add tags to games they played and a hit collects tags an unknown game never gets (RESULT section 8). Twelve traits are rules a script reads (price, words in the text); three are judged by hand. The 25 unsold games per kind are drawn with `random.Random(20261219)` from the kind's games with under 100 reviews, sorted by app id.

The hand traits were scored twice: by Claude, who knew which games were hits, and by a second scorer (a separate model run) who got the 234 games shuffled, without names of the hits, and the same three rules **[blind]**. They agreed on 80% (verb in title), 88% (everyday job) and 72% (clip goal) of games. The blind scorer was much stricter and did not confirm the gaps Claude found, so **Claude's hand scores are not trusted where the two differ**. Its strictness also means it could not have found a gap where yeses are rare (kind 4: 0/16 hits on every hand trait), so the hand traits are unconfirmed, not disproved.

The rule traits: physics (physics, ragdoll, throw, toss, carry, grab, pick up, stack, smash, peel, shovel, rake, scrub, wash); number grows (upgrade, money, cash, earn, sell, profit, stronger, million, automate, incremental, idle, grow your, expand); comedy (funny, hilarious, chaos, ridiculous, absurd, silly, comedy, laugh, mayhem, goofy, stupid, dumb, crazy, havoc); big count (a number of 100+, thousands, mountain, entire, giant, huge, endless, horde); short/length (short, N hours, minutes); horror (horror, monster, scary, creepy, haunt, curse, nightmare, jumpscare, scream); 4+ players (a player count of 4 or more stated); co-op in the first sentence (co-op, friends, players, together, multiplayer, team up); Simplified Chinese and demo (today's state); pitch of 15 words or fewer in the first sentence. Hand traits: the title names what the player does; the main activity is known from life; the first sentence names one object plus an action a 5-second clip would show.


**Kind 3** (31 hits, 25 unsold drawn from 1158). The 25 unsold: Gobs & Gears (12); Purrfectly Sorted (8); Idle Demon Lord II (68); Click & Curate: Idle Photography (11); Metal Detector Simulator (0); NodalBastion (9); Ultimate Janitor Simulator (4); GAME.exe 2 - Phantom Strike (36) [not this kind]; Chief of the Valley (0); Horde Up Ahead: Survivors TD (1); Thread Match Festival (0) [not this kind]; Spice Pound (9); Vendilooper - original (0); Star Clicker Odyssey (4); The Last Voyage of the SS Aurelia (0) [not this kind]; Drifting Dots (2); Scrap Snap (26); Just Open The Door (7); Mytosis (3); BEAM Inc. (5); FEED ME MORE BRAINS (45); Ore Legacy (6); All You Have to Do Is Click the Button (1); One More Spin (15); Dungeoneers Idle (11). (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 27/31 | 22/25 | 1079/1158 (93%) |
| R2 physics | 5/31 | 5/25 | 92/1158 (8%) |
| R3 number grows | 24/31 | 18/25 | 712/1158 (61%) |
| R4 comedy | 2/31 | 2/25 | 89/1158 (8%) |
| R7 big count | 7/31 | 7/25 | 198/1158 (17%) |
| R8 short/length | 4/31 | 2/25 | 69/1158 (6%) |
| R9 horror | 3/31 | 0/25 | 60/1158 (5%) |
| R5 4+ players | 0/31 | 0/25 | 2/1158 (0%) |
| R6 co-op in 1st sentence | 0/31 | 0/25 | 15/1158 (1%) |
| R10 Simpl. Chinese | 26/31 | 19/25 | 644/1158 (56%) |
| R11 demo | 13/31 | 12/25 | 482/1158 (42%) |
| R12 pitch <=15 words | 23/31 | 20/25 | 792/1158 (68%) |
| H1 verb in title: Claude (saw which were hits) | 13/31 | 10/25 | - |
| H1 verb in title: blind second scorer | 4/31 | 6/25 | - |
| H2 everyday job: Claude (saw which were hits) | 11/31 | 7/25 | - |
| H2 everyday job: blind second scorer | 3/31 | 5/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 20/31 | 7/25 | - |
| H3 clip goal in first sentence: blind second scorer | 4/31 | 4/25 | - |

**Kind 3b** (16 hits, 25 unsold drawn from 288). The 25 unsold: More Slots More Money (14); Keep on Digging! (6); SORT THEM ALPACAS: OVERLOAD! (1); Operation: Outbreak Idle (24); Firewheels Tidy Up Sort Together (5); The Da Vinci Cryptex 4 (1) [not this kind]; GAME.exe 2 - Phantom Strike (36) [not this kind]; Pragma Once (8); Gnomicide (32); Loadpath (3); Money Burner (8); Magic Clicker (0); Only Sheep (2); 24 Lustful Hours (51) [not this kind]; Safe Quacker (4); Little Rock Shop (2); BOB LOGISTICS (84); Seed Defender (1); Zoo Protocol (36); Shelf Stacker: Toy Store (1); Roll to Riches (7); TaskPaw (0) [not this kind]; One Week Away (53) [not this kind]; Apples Everywhere! Let's Tidy Up (12); Back To Stables (0) [not this kind]. (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 14/16 | 22/25 | 268/288 (93%) |
| R2 physics | 4/16 | 3/25 | 45/288 (16%) |
| R3 number grows | 11/16 | 14/25 | 155/288 (54%) |
| R4 comedy | 4/16 | 1/25 | 36/288 (12%) |
| R7 big count | 8/16 | 7/25 | 60/288 (21%) |
| R8 short/length | 2/16 | 1/25 | 20/288 (7%) |
| R9 horror | 1/16 | 1/25 | 14/288 (5%) |
| R5 4+ players | 4/16 | 2/25 | 8/288 (3%) |
| R6 co-op in 1st sentence | 3/16 | 2/25 | 14/288 (5%) |
| R10 Simpl. Chinese | 14/16 | 14/25 | 156/288 (54%) |
| R11 demo | 5/16 | 7/25 | 112/288 (39%) |
| R12 pitch <=15 words | 12/16 | 16/25 | 214/288 (74%) |
| H1 verb in title: Claude (saw which were hits) | 9/16 | 8/25 | - |
| H1 verb in title: blind second scorer | 5/16 | 7/25 | - |
| H2 everyday job: Claude (saw which were hits) | 11/16 | 7/25 | - |
| H2 everyday job: blind second scorer | 6/16 | 6/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 12/16 | 9/25 | - |
| H3 clip goal in first sentence: blind second scorer | 5/16 | 5/25 | - |

**Kind 4** (16 hits, 25 unsold drawn from 329). The 25 unsold: Packet Plague (2); REVOLVE (2) [not this kind]; Blade Dodger (2); Warrior Spirits (2) [not this kind]; Crowns & Chaos (0); S.E.M.I. – Side Effects May Include... (49) [not this kind]; Hideout Heist (0) [not this kind]; Red Cap Squad: Zombie Source (6); Gloamfall (3); Death Kid (10); Castlebound (13); Dulmyr (0); Witchtower: Spell Siege (2); Shatterhold (0); The Boo Club (4) [not this kind]; Ashfire Keep (2); Trick or Eat (0); Voxel World (4) [not this kind]; Blitz Smash Ultimate (1); Questwood (1); Greedy (54) [not this kind]; Keep Chaos (2); Iceburg (0) [not this kind]; HEXED DELTA (0) [not this kind]; Labyrinth of Doom (0). (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 8/16 | 22/25 | 276/329 (84%) |
| R2 physics | 5/16 | 5/25 | 48/329 (15%) |
| R3 number grows | 5/16 | 10/25 | 78/329 (24%) |
| R4 comedy | 5/16 | 6/25 | 55/329 (17%) |
| R7 big count | 6/16 | 9/25 | 100/329 (30%) |
| R8 short/length | 0/16 | 1/25 | 9/329 (3%) |
| R9 horror | 5/16 | 7/25 | 62/329 (19%) |
| R5 4+ players | 7/16 | 6/25 | 61/329 (19%) |
| R6 co-op in 1st sentence | 8/16 | 6/25 | 106/329 (32%) |
| R10 Simpl. Chinese | 14/16 | 15/25 | 157/329 (48%) |
| R11 demo | 8/16 | 8/25 | 128/329 (39%) |
| R12 pitch <=15 words | 11/16 | 20/25 | 228/329 (69%) |
| H1 verb in title: Claude (saw which were hits) | 4/16 | 3/25 | - |
| H1 verb in title: blind second scorer | 0/16 | 1/25 | - |
| H2 everyday job: Claude (saw which were hits) | 1/16 | 0/25 | - |
| H2 everyday job: blind second scorer | 0/16 | 0/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 4/16 | 5/25 | - |
| H3 clip goal in first sentence: blind second scorer | 0/16 | 0/25 | - |

**Kind 5** (27 hits, 25 unsold drawn from 510). The 25 unsold: Huntin' Buddies (57); Space Mechanics: repair | hiring | crafting (5); Guess What's Behind! (0); Zoo Protocol (36); SCREAM NOTE (35); Mayday Protocol (21); Double Dealers (91); The Storyteller (4); Wingsuit: Romsdalen (2) [not this kind]; Lamentations (28); Zyntaris (1) [not this kind]; Cigkofte Empire (12); The Nugget (13); The Backrooms: Rescue Expedition (23); TRUCO BAR (34) [not this kind]; Traitor (4); Veteran Racer (1) [not this kind]; 100 ROOMS (5); Moon Crashers (37); Chopping Together🌲 (13); No Refunds (0); ZONE L.O.S.T. (32); Follow Us (43); Furry Fantasy Adult World (9) [not this kind]; Tidy Up Ltd.: A Cozy Co-op Cleanup (1). (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 17/27 | 20/25 | 429/510 (84%) |
| R2 physics | 2/27 | 3/25 | 55/510 (11%) |
| R3 number grows | 5/27 | 5/25 | 96/510 (19%) |
| R4 comedy | 4/27 | 6/25 | 81/510 (16%) |
| R7 big count | 4/27 | 5/25 | 54/510 (11%) |
| R8 short/length | 0/27 | 0/25 | 7/510 (1%) |
| R9 horror | 11/27 | 6/25 | 168/510 (33%) |
| R5 4+ players | 14/27 | 10/25 | 207/510 (41%) |
| R6 co-op in 1st sentence | 17/27 | 13/25 | 282/510 (55%) |
| R10 Simpl. Chinese | 27/27 | 14/25 | 263/510 (52%) |
| R11 demo | 3/27 | 10/25 | 140/510 (27%) |
| R12 pitch <=15 words | 17/27 | 15/25 | 347/510 (68%) |
| H1 verb in title: Claude (saw which were hits) | 13/27 | 7/25 | - |
| H1 verb in title: blind second scorer | 3/27 | 3/25 | - |
| H2 everyday job: Claude (saw which were hits) | 10/27 | 9/25 | - |
| H2 everyday job: blind second scorer | 6/27 | 4/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 14/27 | 7/25 | - |
| H3 clip goal in first sentence: blind second scorer | 1/27 | 0/25 | - |

**Kind 5b** (33 hits, 25 unsold drawn from 470). The 25 unsold: DREGS (16); Blight Brigade (1); UPSHOT (1) [not this kind]; Everest Trail (0); Tidewrack (25); Market is Fine (15); Unpossess 2: Exorcism Simulator (44); THE IMPOSTOR (3); TaskFall (12); taCam (20) [not this kind]; Huff & Puff (1); Naughty Nurse (0); Beach Volleyball VR (0) [not this kind]; Nightfall Secrets (18); Rapid Impact (7) [not this kind]; MIND BIOTICS (1); Dystopian Pet Simulator (52) [not this kind]; FirstPlate (55); Goo Deer (26); People are Tools (11); Ouch! Cargo! (3); Forecursed (27); Mall control (4); The Backrooms: Liminalphobia (39); Want a Bomb? (22). (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 18/33 | 21/25 | 395/470 (84%) |
| R2 physics | 3/33 | 1/25 | 56/470 (12%) |
| R3 number grows | 8/33 | 6/25 | 92/470 (20%) |
| R4 comedy | 7/33 | 3/25 | 75/470 (16%) |
| R7 big count | 5/33 | 3/25 | 62/470 (13%) |
| R8 short/length | 0/33 | 0/25 | 5/470 (1%) |
| R9 horror | 9/33 | 7/25 | 152/470 (32%) |
| R5 4+ players | 16/33 | 9/25 | 189/470 (40%) |
| R6 co-op in 1st sentence | 22/33 | 14/25 | 256/470 (54%) |
| R10 Simpl. Chinese | 31/33 | 12/25 | 247/470 (53%) |
| R11 demo | 6/33 | 5/25 | 122/470 (26%) |
| R12 pitch <=15 words | 20/33 | 20/25 | 328/470 (70%) |
| H1 verb in title: Claude (saw which were hits) | 17/33 | 3/25 | - |
| H1 verb in title: blind second scorer | 4/33 | 0/25 | - |
| H2 everyday job: Claude (saw which were hits) | 12/33 | 7/25 | - |
| H2 everyday job: blind second scorer | 8/33 | 2/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 18/33 | 7/25 | - |
| H3 clip goal in first sentence: blind second scorer | 3/33 | 1/25 | - |

**Kind 6** (13 hits, 25 unsold drawn from 134). The 25 unsold: Gym Mop Tycoon (0); So Many Cats! (17); Woman Life Simulator (6); Cart by Cart: Supermarket Simulator (11); Tidy or Treat (20); Aqua Scrap: Deep Clean (6); THE GODDESS TOLD ME: Steal That Loaf of Bread (1); Shelf-Employed (28); S.K.R.U.B. Squad (5); Museum in Pieces (2); Abandoned Gameshop (74); Football Academy Simulator (40) [not this kind]; Pirate Treasure: Tidy Up! (17); Bug Cleaners (55); PLACE TO FIT (2); Tidy Up The Backrooms (47); Mr Toilet (94); Walk-In: Fold It Together (0); Second Genesis (3) [not this kind]; The Ramen Bar (14); Kraken Cleaning (95); Little Rock Shop (2); Firewheels Tidy Up Sort Together (5); Tidy Up the Wonderlands of Mirad (60); BLOWHOLE (0). (Number = reviews today.)

| trait | hits | 25 unsold | all unsold of the kind |
|---|---|---|---|
| R1 price<$10 | 11/13 | 23/25 | 120/134 (90%) |
| R2 physics | 2/13 | 3/25 | 33/134 (25%) |
| R3 number grows | 4/13 | 11/25 | 45/134 (34%) |
| R4 comedy | 3/13 | 8/25 | 33/134 (25%) |
| R7 big count | 7/13 | 7/25 | 49/134 (37%) |
| R8 short/length | 1/13 | 1/25 | 3/134 (2%) |
| R9 horror | 0/13 | 1/25 | 5/134 (4%) |
| R5 4+ players | 3/13 | 4/25 | 9/134 (7%) |
| R6 co-op in 1st sentence | 1/13 | 3/25 | 7/134 (5%) |
| R10 Simpl. Chinese | 11/13 | 20/25 | 94/134 (70%) |
| R11 demo | 3/13 | 7/25 | 47/134 (35%) |
| R12 pitch <=15 words | 11/13 | 20/25 | 107/134 (80%) |
| H1 verb in title: Claude (saw which were hits) | 5/13 | 12/25 | - |
| H1 verb in title: blind second scorer | 5/13 | 11/25 | - |
| H2 everyday job: Claude (saw which were hits) | 13/13 | 21/25 | - |
| H2 everyday job: blind second scorer | 11/13 | 18/25 | - |
| H3 clip goal in first sentence: Claude (saw which were hits) | 10/13 | 13/25 | - |
| H3 clip goal in first sentence: blind second scorer | 5/13 | 5/25 | - |

### Which traits separate, and which do not

Small samples: with 13-33 hits against 25 unsold, a gap must be about 30 points before it is more than chance. The column "all unsold" (every unsold game of the kind) is the steadier comparison for the rule traits.

| kind | separates (hits against unsold) | does not separate |
|---|---|---|
| 3 | none of the 15 traits by 30 points. Simplified Chinese 26/31 against 644/1,158 (56%) of all unsold | price, physics, number grows, comedy, big count, short, pitch length, demo; blind hand traits 4/31 vs 4/25 (clip goal) |
| 3b | comedy in the text 4/16 against 36/288 (12%); big count 8/16 against 60/288 (21%); 4+ players 4/16 against 8/288 (3%); Chinese 14/16 against 156/288 (54%) | price, physics, number grows, demo; blind hand traits (clip goal 5/16 vs 5/25) |
| 4 | price: under $10 for 8/16 hits against 276/329 (84%) of unsold, so hits cost more; 4+ players 7/16 against 61/329 (19%); Chinese 14/16 against 157/329 | everything in the text; only 3 clean hits, too few to read |
| 5 | Simplified Chinese 27/27 against 263/510 (52%); a demo today 3/27 against 140/510 (27%), fewer among hits | horror 11/27 vs 168/510 (33%), 4+ players 14/27 vs 41%, co-op in first sentence 63% vs 55%, comedy, physics, price |
| 5b | Chinese 31/33 against 247/470 (53%); price under $10 18/33 against 395/470 (84%) | the same as 5; verb in the title: Claude 17/33 vs 3/25, blind 4/33 vs 0/25 (too few yeses to trust) |
| 6 | big count 7/13 against 49/134 (37%), a weak gap | everything else, including the everyday chore (13/13 vs 21/25: the unsold have it too) |

Checks added after the first results (not on the frozen list, so weaker) **[count]**:
- **Languages today**, median hits against all unsold: 3: 11 vs 5; 3b: 12.5 vs 6.5; 4: 14 vs 4; 5/5b: 15 vs 6; 6: 13 vs 10. Hits translate more, but some add languages after selling (RESULT section 7 found 8 such games), so the cause runs both ways.
- **A studio's earlier game with 100+ reviews** (only 2025-26 games are in the list): hits 0-3 per kind (3/31, 2/16, 0/16, 3/27, 3/33, 1/13) against 2-6% of unsold. Not a separator in this window.
- **Being early in a wave.** Self-published games whose name or text says tidy up / sort N items (150 games): 2026 Q2 2 hits of 2 games, Q3 1 of 40, Q4 1 of 98; 0 of 10 before 2026 Q2. Kind 3 by quarter: 1/57, 1/74, 2/88, 3/102, 4/125, 2/184, 9/354, 9/407 (it grew with its shelf). Cleaning: 2025 3 of 12, 2026 10 of 174.
- **Chore kinds split by pitch** (3b or 6, 485 games): a sorting/tidy/shelf/plush pitch 5 / 130 = 3.8%; any other chore 18 / 355 = 5.1%. **First-person co-op (5b) split by horror words**: horror 9 / 212 = 4.2%; no horror 24 / 426 = 5.6%. Neither gap is beyond chance.

What this means for a designer **[judgment]**: the recipe the hits share is copied by hundreds of unsold games, so the recipe is the price of entry, not the reason a game sells. What the data cannot see (the trailer, a streamer picking it up, how the first minute feels, the object being new that month) is where the difference must be. That is why section 4 tests the first minutes with strangers instead of the store text.

## 3. What buyers say

From `reviews` (a fixed sample of up to 60 English reviews per game, so the share of thumbs-up is not a rating). First sentence of each review only; English only (Chinese texts exist but most of these hits are Western). Share = the mean over games of each game's share, so one big game does not decide it. "Not recommending" counts only games with 3+ such reviews **[count]**.

| kind | hits with texts | reviews (rec / not) | median hours at review |
|---|---|---|---|
| 3 | 18 of 31 | 682 / 299 | 6.4 |
| 3b | 13 of 16 | 551 / 209 | 6.8 |
| 4 | 6 of 16 | 279 / 81 | 7.1 |
| 5 | 12 of 27 | 516 / 164 | 5.2 |
| 5b | 17 of 33 | 747 / 213 | 5.2 |
| 6 | 8 of 13 | 300 / 160 | 7.9 |

Word families named in the first sentence (recommending % / not recommending %):

| family | 3 | 3b | 4 | 5 | 5b | 6 | read by hand: means it |
|---|---|---|---|---|---|---|---|
| fun | 24 / 11 | 22 / 10 | 26 / 27 | 21 / 12 | 20 / 15 | 18 / 11 | 22 of 22 |
| friends / co-op | 1 / 1 | 7 / 4 | 18 / 24 | 23 / 6 | 19 / 5 | 7 / 4 | 21 of 22 |
| short / length | 9 / 8 | 6 / 6 | 2 / 2 | 1 / 0 | 1 / 0 | 3 / 4 | 21 of 22 about length; 15 of 22 say "short" |
| relaxing / cozy | 3 / 1 | 4 / 1 | 0 / 0 | 5 / 1 | 5 / 1 | 9 / 1 | 21 of 22 |
| addictive / one more | 4 / 0 | 5 / 0 | 2 / 0 | 2 / 0 | 2 / 0 | 3 / 0 | 20 of 22 |
| satisfying | 2 / 1 | 2 / 1 | 0 / 0 | 3 / 4 | 2 / 3 | 3 / 0 | 18 of 22 (4 were "Satisfactory", the game) |
| funny / laugh | 1 / 1 | 1 / 1 | 3 / 1 | 2 / 0 | 3 / 1 | 1 / 1 | 17 of 22 |
| price / worth | 7 / 4 | 4 / 3 | 4 / 0 | 2 / 2 | 3 / 2 | 3 / 5 | 16 of 22 (refunds, in-game prices) |
| bugs / performance | 1 / 6 | 2 / 5 | 3 / 7 | 2 / 5 | 3 / 6 | 1 / 12 | 21 of 22 |
| repetitive / boring | 2 / 8 | 2 / 5 | 0 / 3 | 1 / 6 | 1 / 5 | 1 / 1 | 17 of 22 (a "meat grinder", "not boring") |
| more content / updates | 3 / 4 | 3 / 5 | 8 / 17 | 4 / 10 | 6 / 10 | 3 / 4 | 16 of 22 ("this is an early access review") |
| scary | 1 / 0 | 0 / 0 | 0 / 1 | 1 / 0 | 0 / 0 | 2 / 0 | 10 of 15 (only 15 matches in all) |

What it shows:
- **Recommending first sentences name "fun" most (18-26%)**, then, in the friends kinds, **playing with friends (19-23% in 5/5b against 5-6% in not-recommending)**. The friend is the reason given in kind 5, not the setting or the horror (scary: 0-2%).
- **Incremental and chore buyers accept short games**: "short" is named as often in recommending as in not-recommending first sentences (3: 9% / 8%; 3b: 6% / 6%), and stated lengths in recommending reviews run 3-7 hours (a Chef Knight review: under 3 hours to finish everything, and worth it).
- **Not recommending names wear-out, not the idea**: repetition (5-8% in 3, 3b, 5, 5b), more content or updates (10-17% in 4, 5, 5b), bugs (12% in 6). Hand-read lines, paraphrased: YAPYAP fun for about an hour, then very repetitive; Moon Sweepers fun for six hours, then mostly waiting.
- Most first sentences name none of these families: the shares are small. Kind 4 rests on 6 games.

## 4. The smallest playable test per kind

What a first playable must have, in order, so a stranger can tell whether it has what the hits have. Pass numbers are **[judgment]**: there is no benchmark for 8 outside players in the data. They are anchored on two counts: hits are reviewed after a median 5.2-7.9 hours, and stated hit lengths are 3-7 hours, so a first session of 20-45 minutes is the floor of a game that reaches that. With 8 players, 6 of 8 means a true rate somewhere between 41% and 93%; this test can say no clearly, and say yes only loosely.

Who: 8 people who do not know the team and play games on Steam; no help during play; nothing said about coming back. Measured: minutes before quitting (log), a second session started unasked within 48 hours (log), and for friend kinds: did they invite someone not in the test (they ask for a key or a link).

| kind | first five minutes, in order | yes if |
|---|---|---|
| 6 / 3b one chore with a pile | 0:00 in first person with the tool in hand, no menu; the whole pile in view (this is the 5-second clip). 0:05 the first piece reacts with physics and sound. 0:30 first sale, the counter moves. 1:00-2:00 first upgrade that visibly doubles the speed (a bigger tool). 3:00 a second tool or a helper that automates a little. 5:00 the pile visibly smaller, the next tool's price on screen. Content for 45 minutes. | 6 of 8 play 20+ minutes; 4 of 8 start a second session unasked within 48 h |
| 5 / 5b first person with friends | 0:00-1:00 two to four players join through a Steam invite in under a minute. 0:30 the shared object (a fragile thing to carry, a wobbly vehicle, a fish) with voice chat by distance. 1:00-2:00 the first failure that is funny (dropped, ragdolled, lost). 3:00 first small job done and paid. 5:00 the next job with one twist. Content for 45 minutes. | played as 2 groups of 4: both groups play 45+ minutes; at least one group starts a second session unasked within a week; 3 of 8 invite someone |
| 3 incremental alone | 0:00 one click or key does the action and a number moves within 5 seconds. 0:30 first upgrade. Every 2-3 minutes something new (a machine, an area, a helper). 10-15 minutes: first automation. Content for 45 minutes. | 6 of 8 play 30+ minutes; 4 of 8 start a second session unasked within 48 h |
| 4 action roguelike with others | 0:00-1:00 a friend joins and a run starts. 1:00 first power pick. 10-15 minutes: a run ends in death or a boss. Restart in under 10 seconds. | 2 groups of 4: both start a second run unasked; one group plays 3+ runs; 3 of 8 invite someone |

Not a pass on its own: players saying they liked it. The hits' unsold copies show liking the idea is common; coming back is the count that matters.

## 5. Ranking the kinds

By the clean hit rate (hits left after removing sequels, known studios or IP, co-published games and games that are another kind), with the 95% range, and whether the hits share something a new game can have on purpose **[count]**, the last column **[judgment]**:

The hits were cleaned of other-kind games, but the games they are divided by were not. The second rate takes out the same share: in each kind's 25 drawn unsold games, Claude marked those that are another kind (3: 3 of 25; 3b: 6; 4: 9; 5: 5; 5b: 5; 6: 2) and shrank the game count by that share. For 5/5b, a first-person game playable with friends counts as the kind even when its tags say survival or factory (Schedule I, StarRupture, VEIN); the unsold marked off-kind were player-against-player only, card, VR sports or third-person games **[count]**, the marking **[judgment]**.

| rank | kind | clean hits / games | range | adjusted: clean hits / games without off-kind | range |
|---|---|---|---|---|---|
| 1 | 6 cleaning and tidying | 11 / 186 = 5.9% | 3.3-10.3% | 11 / ~171 = 6.4% | 3.6-11.2% |
| 2 | 3b 3D incremental | 12 / 344 = 3.5% | 2.0-6.0% | 12 / ~261 = 4.6% | 2.6-7.9% |
| 3 | 5b first-person co-op | 19 / 638 = 3.0% | 1.9-4.6% | 19 / ~510 = 3.7% | 2.4-5.7% |
| 4 | 5 first-person online co-op | 14 / 672 = 2.1% | 1.2-3.5% | 14 / ~538 = 2.6% | 1.6-4.3% |
| 5 | 3 incremental, alone | 20 / 1,391 = 1.4% | 0.9-2.2% | 20 / ~1,224 = 1.6% | 1.1-2.5% |
| 6 | 4 action roguelike with others | 3 / 396 = 0.8% | 0.3-2.2% | 3 / ~253 = 1.2% | 0.4-3.4% |

The order is the same either way. The off-kind share comes from 25 games per kind, so the adjusted counts are rough.

| rank | kind | clean hits / games | range | what it rests on |
|---|---|---|---|---|
| 1 | 6 cleaning and tidying | 11 / 186 = 5.9% | 3.3-10.3% | 11 hits by 11 developers, each a different object; but the shelf went from 3 to 116 releases a quarter and the copied "sort N items" form fell to 1 of 98 in 2026 Q4. A recipe a new game can have; the timing it needs is gone for the copied form |
| 2 | 3b 3D incremental (largely the same games as 6) | 12 / 344 = 3.5% | 2.0-6.0% | 11 of 12 clean hits from 2026; the same chore-with-a-pile recipe. 3b and 6 together: 23 / 485 = 4.7% (3.2-7.0%) |
| 3 | 5b first-person co-op | 19 / 638 = 3.0% | 1.9-4.6% | the biggest clean hits (median 3,128; Schedule I, How to Fish, R.E.P.O., RV There Yet?), 19 developers; shared recipe: one physical object a group handles and fails at together. Held 2025 to 2026 (8 / 199, 11 / 439 clean) |
| 4 | 5 first-person online co-op | 14 / 672 = 2.1% | 1.2-3.5% | the same games as 5b without the strongest ones; How to Fish and R.E.P.O. hold 57% of its hit reviews |
| 5 | 3 incremental, alone | 20 / 1,391 = 1.4% | 0.9-2.2% | near the 1.2% base rate; many small hits (median 1,645), each a one-off toy; no hit over 8,297 |
| 6 | 4 action roguelike with others | 3 / 396 = 0.8% | 0.3-2.2% | about the 1.2% base rate once the other kinds and known names are taken out (adjusted 1.2%); its 4.0% was R.E.P.O. and Megabonk |

**Top two for concepts: the chore-with-a-pile kind (6 with 3b) and first-person co-op (5b).**

Tags miss some games of a kind: the biggest tidy hit, Librarian: Tidy Up the Arcane Library! (9,470 first-month, self-published, 2026-04-30), has neither the Cleaning nor the Incremental tag, so it counts in neither 6 nor 3b **[count]**. Kinds taken by tag undercount their own hits a little.

## 6. Concepts for the top two kinds

Each concept keeps what the kind's hits share (section 1) and gives it a different object. Original names and settings. Two searches for the nearest games: the database (all 26,371 games' names and store texts, but only 2025-26 releases at $4.99-19.99, released by 2026-11-17) **[count]**, and a web search on 2026-12-19 for newer, older, free and other-platform games **[web]**: pages found, not sales. The database column alone made every object look free; the web search shows it is not, and nearly every twin it found is dated November-December 2026, after the database's cut-off. **That is the wave from section 2 seen live: an object that works is copied within weeks, and the database cannot see the weeks that matter.** Grades: *near-twin* (a game with the same object and the same form exists), *crowded* (many games with the object), *object used, other form* **[judgment]**.

**Chore with a pile (6 / 3b)**

| concept | verb | toy | 5-second clip | in the database | on the web | grade |
|---|---|---|---|---|---|---|
| **Stuck Under**: scrape 40,000 pieces of chewing gum off every seat of an empty stadium; start with a fingernail, end with a steam cannon; gum sells by the kilo to a strange buyer | scrape | gum that stretches and snaps off with a gross flick | one row of seats spotted pink, a scraper clearing it in one pass | 4 games mention gum, none scrape it (best Gum Squad, a co-op shooter, 81 reviews) | [Scrapecremental](https://store.steampowered.com/app/5436650/Scrapecremental/) (Steam, 2026-11-18, $4.99, a 2D scraping incremental whose second route is gum); Roblox: Clean The Gum! (two games of that name, November 2026, the bigger about 149,000 visits), Scrape Every Gum! | object used, other form: no first-person gum game on Steam found |
| **Deep Freeze**: chip open a freezer the size of a hangar; ice breaks in physics chunks and frees what is frozen inside (fish, a car, something huge); pick, then hammer drill, then flamethrower | chip | ice that cracks along lines and falls in chunks | a wall of ice, one hit, a crack runs and a frozen fish drops out | 2 games mention chipping ice, 0-1 reviews each; nearest by feel CRACK (a giant egg, 3,386) | Thaw (itch.io, 2026-12-13, free, first-person incremental in a walk-in freezer, 2-player co-op), Big Ice (browser, 1-4 co-op, chip a mammoth out of a glacier), FROSTVAULT (first-person, chip and melt finds out of ice blocks), Melt The Ice (Roblox, 2.76 million visits), Crack That Smile (Steam, 2D) | near-twin |
| **Hull Day**: scrape barnacles off an ocean liner in dry dock, alone or 1-6 friends; the hull is a wall the size of a building; ropes and lifts, then robots | scrape | barnacles popping off a curved hull | a scraper rider on a rope, a clean stripe appearing on a huge red hull | 1 game: Bodian's Bay Wash (VR boat-hull cleaning, 0 reviews) | Seaside Wash (Steam, ships with rust and barnacles, release 2027-01-21, demo out), Whale Cleaner (Steam), Barnacle Cleaner (Android), Clean a Ship (Roblox, 1-4 players), Hull (a jam game) | crowded |

Left out on purpose: snow shoveling (6 games in the database, 0 hits, best Snowed Under 194), laundry folding (39 games, 0 hits) and any "sort N plush items" pitch (5 hits in 130).

**First person with friends (5b)**

| concept | verb | toy | 5-second clip | in the database | on the web | grade |
|---|---|---|---|---|---|---|
| **Thirty Floors**: 1-6 friends carry a piano, a fridge and a sofa up the stairs of a tower block with no lift; every bump costs pay, a dropped piano falls six floors | carry together | a heavy physics object that needs two people and tips | four friends wedging a sofa round a stair corner, it slips and slides down | 8 moving games, 0 hits: Moving Company Simulator (5 reviews, co-op), Cozy Moving Day (0), Unbox the Room (316 today, solo) | [Moving Out](https://store.steampowered.com/app/996770) (2020, 1,670 reviews, couch co-op); **Carry On Together** (Steam, 2026-11-27, $7.99, 1-4 online co-op, with a publisher, 111-124 reviews about three weeks in: below the 1,000 a hit needs); FRAGILE! (Steam, 2026-11-25, 1-4 co-op, stairs and pianos, no reviews on the captured page); Couch Crew (browser) | near-twin, and a live run of it sits well under a hit |
| **High Wind**: 1-6 friends fly a patched hot-air balloon across a country: pump the burner, drop sandbags (or a friend) to climb, patch holes before landing | crew a craft | a basket that tilts with every person's weight | the basket dipping toward a lake, someone throwing out a sandbag, it lifts | 15 balloon or airship games, 0 hits: Echoes of Elysium (co-op airship survival with a publisher, 405 first-month), Inky Blinky Bob (36), Magehold Fairwinds (7) | [Lost in the Post](https://store.steampowered.com/app/5439710/Lost_in_the_Post/) (Steam, 2-4 friends crew one physics hot-air balloon, burner and sandbags, voice by distance; demo 2026-12-29, release 2027) | near-twin |
| **Tiers**: friends carry a nine-tier wedding cake across town on foot, by bike and by bus to a wedding at three o'clock; every bump wobbles it; icing patches cracks | carry with care | a wobbling stack that leans when you run | a cake leaning on a bus step, three hands grabbing it | 1 match, not the same game (Groundhog Heist) | Here Comes the Tray (co-op catering at weddings; carrying the cake is one of the jobs), Can't See Shift (Steam, 1-4 co-op, drive a van to deliver a wedding cake), Don't Drop The Cake (Steam, solo horror cake carry, 198 reviews) | object used, other form |

Market-check notes **[judgment]**: each keeps a proven core (the chore-with-a-pile loop; the friends-carry-a-fragile-thing loop) with a different object, and each has a clip a non-player would understand without words. But no object here is unused, and an unused object would not be proof of sales anyway: in section 2 the unsold games had the same recipe. The one number the web gave against a concept is Carry On Together, the closest run of Thirty Floors: about 120 reviews in three weeks with a publisher. What is left to win on is a better first minute, which only the test in section 4 can judge, and speed, since a working object is copied within weeks. On Steam the money from these kinds comes in the first weeks (R.E.P.O. about 85% of its lifetime sales in its release year, per the market-check source), so the test must come before content.

## 7. Does today's game carry over?

| kind | the row of blocks matched in real time | masks as characters |
|---|---|---|
| 6 / 3b chores | No. Every clean hit's action is one physical touch on an object (scrape, peel, rake, pick up); none is a puzzle. Self-published Match 3: 0 hits in 178 (RESULT) | No. 2 of 23 hits in 3b or 6 are about a character (Scarlet Skips, Drag'n Wash); in the rest the player is a pair of hands |
| 5 / 5b first person with friends | No. The toy is a shared physical object; a block row is one person's screen | No as a reason to buy: the hits' characters are costumes (gnomes, minions, socks, critters) and reviews name friends (19-23%) not characters. Masks could be cosmetics; nothing in the data counts that |
| 3 incremental alone | No. The hits' verb is one repeated action with a number; matching rows are a puzzle on top. Puzzle + Roguelite: 0 hits in 171 in 2026 (RESULT) | No. Only 4 of 20 clean hits are about a character (Healer Kale, Scarlet Skips, Shelldiver, Chef Knight), and each is one character who is a joke on the job, not a set to choose from |
| 4 action roguelike with others | No hit has a puzzle action | Possibly: choosing a character class is normal in this kind (Sephiria, LORT, Neon Abyss 2), but the kind itself sells at about the base rate once cleaned (0.8%, adjusted 1.2%) |

## 8. Candidate 7: Chinese live-action films

- **What the hits are** **[count]**: 23 self-published hits in 230 FMV games. Filmed romance, palace and revenge dramas with real actors where the player picks lines and endings: Revenge on gold diggers 42,446 ($6.99), Road to Empress II 8,511, Road to Empress I 6,991, Mandate Of Heaven 3,949, SubZero 2,933, Love is All Around 2 2,861. 23 of 23 offer Simplified Chinese.
- **Who buys them**: the four biggest have 69-97% of their reviews in Simplified Chinese (CANDIDATES.md; the `reviews` sample cannot give a language share).
- **Has the form sold in another language?** No. FMV hits without Simplified Chinese: 3 of 61 self-published **[count]**, and none is a live-action interactive film:
  - [Road Rash 30th Anniversary Edition](https://store.steampowered.com/app/2448570) 2,154 first-month: a re-release of an old licensed racing game with filmed cut-scenes.
  - [Normal Golf Game](https://store.steampowered.com/app/3510740) 1,477: a comedy golf game with a filmed host (Luke Muscat, a known mobile designer).
  - [Forbidden Solitaire](https://store.steampowered.com/app/3414580) 1,321: a card-game horror with filmed scenes, from the makers of Ancient Enemy and Home Safety Hotline (a known studio).
- So the 10% rate belongs to one audience (Chinese-language buyers of short drama) and one production skill (filming actors). Outside that audience the count is 0 films that sold.

## What could not be checked

- **The trailers and the first minute.** The study reads store text; 28 hits have trailer frame pictures in the database and none were looked at. Clips in section 1 are read from the store text.
- **Session length**: almost never stated; "hours at review" is the closest count.
- **Launch-day state**: languages, demos and Simplified Chinese are today's, after the game sold.
- **Streamers and press**: what probably made the hits differ from their copies is not in the database.
- **Hand traits**: Claude's and the blind scorer's scores agree on 72-88% of games; the blind scorer used a stricter threshold and did not confirm Claude's gaps, which leaves them unconfirmed, not disproved. Both sets are in the scratchpad.
- **The web search for the concepts** found pages, not sales: who sells, and how much, is unknown for every game found there except Moving Out, Carry On Together and Don't Drop The Cake (review counts on their store pages).
- **Known studios and co-publishers** were marked by name from Claude's knowledge **[judgment]**; a few may be wrong.
- **Older, cheaper and newest games**: the database search covers 2025-26 releases at $4.99-19.99 up to 2026-11-17. The web search in section 6 found what it missed for all six concepts, mostly games from the last six weeks: the database cannot see the weeks in which an object gets copied.
- **Pass numbers in section 4** have no benchmark in the data.
- **Review texts** exist for 6 of kind 4's 16 hits and 8 of kind 6's 13; English only.
