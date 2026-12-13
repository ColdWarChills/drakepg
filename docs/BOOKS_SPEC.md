# Books and weapons: the collection

Every book and weapon kind the hero can collect in the block fight. Written 2026-12-13 for "Books and weapons as the collection" in `docs/PLANS.md`. Sources: `src/data/blocks.ts` and `Rules/BlockFight.cs` on `unity-port` (the numbers of the 23 that exist are copied from there and are the truth), `docs/gemini/blocks_skills_spec.md`, `docs/BUILD_VARIETY_SPEC.md`, `src/data/statuses.ts`.

## How to read it

- **A book** is one kind of block or one Special. **Shelves:** Warrior, Mage, Rogue, Shared (any class).
- **Runs of 1 / 2 / 3:** power is a scale on the hero's hit (the rules' own numbers). A status lasts its turns x 5.2 s. "x2 50%, x3 sure" = a run of 2 sets it half the time, a run of 3 always.
- **A Special:** its pattern is slots, not kinds ("1-2-1" = slot 1, slot 2, slot 1 side by side), and one power.
- **Plays well with (one rule for every book):** it **sets** one thing and **hits harder** on one thing: +50% while the foe carries that status (the payoff rule that exists: Cut on a Poisoned foe). Books with no hit (pure heals and self buffs) only set.
- **needs the bots** = a payoff added to a book that exists, or a new book: its strength changes, the bots tune it before it ships. New books borrow the numbers of a book that exists ("Strike's numbers"); no other number is invented here.
- **Reach:** **front** (the monster in front), **through** (the front one, then less on each behind), **far** (also those not on screen yet). Today one monster stands on the stage, so every book plays as front; **line** marks the books that only make sense with a line of monsters.
- **The sign the player sees, for every book:** a status it sets shows as a badge on whoever carries it (built); a payoff hit's number names the status (built, `BlockEffects`). **To build:** the block glows on the row while the foe carries what it pays on. The Sign column below lists only what a book shows beyond that.
- **Where found** for a block hero: start, a sure source (story boss first defeat, Guild rank, first Heroic win, a level book, a shop) or the pick of three (below). Today's Thornwood road chests are in brackets.

### The chains at a glance

| Shelf | Chain (A sets what B hits harder on) |
| :-- | :-- |
| Warrior | Strike (Shock) -> Sunder, Guard; Guard x3 (Weaken) -> Strike; Sunder (Expose) -> Breaker, Warbreaker |
| Mage | Frost (Chill) -> Wind, Spark; Wind (Weaken) -> Fire, Meteor; Fire (Burn) -> Frost, Icestorm |
| Rogue | Poison (Poison) -> Expose, Cut, Ambush; Expose (Expose) -> Poison, Cut, Knives, Death Mark; Death Mark (Marked) -> Trick |
| Across shelves | Rime or Frost (Chill) -> Bash; Squall or Guard (Weaken) -> Fire; Strike or Arc (Shock) -> Stone; Rend (Bleed) -> Assassinate, Caltrops, Cleave |

## 1. The first collection: the 23 that exist

Ids, numbers and rules exactly as in `blocks.ts`. Only the "hits harder on" marked **new** is added.

### Rules

| id | Name (proposed title) | Shelf | Kind / Special | Runs 1 / 2 / 3 (or pattern, power) | Sets | Hits harder on | Reach | Sign beyond the badge | Where found |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| strike | Strike (Hammerfall) | Warrior | kind | 0.26 / 0.63 / 1.15; Shock 10.4 s: x2 50%, x3 sure | Shock | Weakened, **new, needs the bots** | front | - | start |
| guard | Guard (The Bulwark) | Warrior | kind | 0.18 / 0.44 / 0.82; the next blow x0.65 / x0.48 / x0.35 for up to 7.6 s; x3 Weakens 10.4 s | Weaken (x3) | Shocked, **new, needs the bots** | front | shield ring on the hero until the blow | start |
| shout | Shout | Warrior | kind | no hit; War Cry (+30% damage) 5.2 / 10.4 / 20.8 s; x3 heals 25% | War Cry (self) | - (no hit) | self | - | start |
| sunder | Sunder (Plate Splitter) | Warrior | kind | 0.24 / 0.58 / 1.05; Expose 15.6 s: x2 50%, x3 sure | Expose | Shocked, **new, needs the bots** | front | - | level book Sunder, lv 6 (road II chest) |
| bash | Bash | Warrior | kind | 0.22 / 0.52 / 0.95 Blunt; pushes the cast back 0 / 1.5 / 3.5 s | the cast pushed back (no status) | Chilled, **new, needs the bots** | front | the cast bar jumps back, "+1.5 s" | Shield Bash book, The Thornheart (road I chest) |
| breaker | Breaker | Warrior | Special | 3-1-2, 1.48; a 2.2 s shield | shield (self) | Exposed (exists) | front | shield on the hero | start |
| warbreaker | Warbreaker | Warrior | Special | 1-3-1, 1.65; +35% at half HP or less | nothing (its second rule is the half-HP bonus) | Exposed (exists) | front | "+35%" when the foe is at half | first Heroic win (road II chest) |
| fire | Fire | Mage | kind | 0.26 / 0.63 / 1.15 fire; Burn 15.6 s: x2 50%, x3 sure | Burn | Weakened, **new, needs the bots** | front | - | start |
| wind | Wind | Mage | kind | 0.26 / 0.63 / 1.15 wind; Weaken 10.4 s: x2 50%, x3 sure | Weaken | Chilled, **new, needs the bots** | front | - | start |
| support | Support (The Mending Leaf) | Mage | kind | heals 8 / 21 / 42%; x3 a 2.2 s shield | shield (self, x3) | - (no hit) | self | - | start |
| frost | Frost | Mage | kind | 0.20 / 0.47 / 0.83 ice; Chill 10.4 s: x2 50%, x3 sure | Chill (casts 45% slower, hits 15% less often) | Burning, **new, needs the bots** | front | the monster's cast bar fills slower (blue) | Frost Lance level book, lv 3 (road I chest) |
| spark | Spark | Mage | kind | 2 / 3 / 4 hits of 0.13 / 0.21 / 0.29 energy; the next block 0.3 / 0.5 / 0.8 s sooner | the next block sooner | Chilled, **new, needs the bots** | front; through when the line comes | the Next slot's timer jumps | level book Spark Chain, lv 5 (road II chest) |
| firestorm | Firestorm | Mage | Special | 1-2-1, 1.6 fire; Burn 15.6 s, Weaken 10.4 s | Burn (and Weaken) | Chilled, **new, needs the bots** | front | - | start |
| icestorm | Icestorm | Mage | Special | 1-2-1, 1.6 ice; Chill 15.6 s, Weaken 10.4 s | Chill (and Weaken) | Burning, **new, needs the bots** | front | - | comes with Frost as the first block (built) |
| meteor | Meteor (Fall of the Red Star) | Mage | Special | 1-2-3, 1.85 fire; Burn 15.6 s; 1 s of Focus back | Burn | Weakened, **new, needs the bots** | front | the Focus pool fills by 1 s | The Thornheart (road II chest) |
| poison | Poison | Rogue | kind | 0.18 / 0.44 / 0.82; Poison 15.6 s: x1 25%, x2 65%, x3 sure | Poison | Exposed, **new, needs the bots** | front | - | start |
| cut | Cut | Rogue | kind | 0.26 / 0.63 / 1.15 | nothing (a finisher) | Poisoned or Exposed (exists; the one book with two) | front | - | start |
| trick | Trick | Rogue | kind | 0.18 / 0.44 / 0.82; Evasive 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Evasive (self) | Marked, **new, needs the bots** | front | - | start |
| bandage | Bandage | Rogue | kind | heals 5 / 10 / 16%; x2 and x3 add Regen 10.4 / 15.6 s | Regen (self) | - (no hit) | self | - | level book Bandage, lv 2 (road I chest) |
| knives | Knives (A Fan of Steel) | Rogue | kind | 2 / 3 / 5 hits of 0.13 / 0.21 / 0.23; the next block 0.3 / 0.5 / 0.8 s sooner | the next block sooner | Exposed, **new, needs the bots** | front; through when the line comes | the Next slot's timer jumps; knives stay stuck | Fan of Knives book, Guild rank D (road II chest) |
| expose | Expose | Rogue | kind | 0.22 / 0.52 / 0.98; Expose 15.6 s: x2 60%, x3 sure | Expose | Poisoned, **new, needs the bots** | front | - | Expose Weakness book, The Thornheart (road II chest) |
| ambush | Ambush | Rogue | Special | 1-2-3, 1.32; Poison 15.6 s after the hit | Poison | Poisoned (exists) | front | - | start |
| death_mark | Death Mark | Rogue | Special | 1-3-1, 1.5; Marked (+30% taken) 20.8 s; the cast back 2 s | Marked | Exposed, **new, needs the bots** | front | the cast bar jumps back | first Heroic win (road II chest) |

Expose here means "takes 25% more damage" (`blocks.ts`, `statuses.expose`); Chill "casts 45% slower and hits 15% less often".

### Look (for the pictures and effects sessions)

| id | Cover picture | The hero's move | The effect |
| :-- | :-- | :-- | :-- |
| strike | a hammer head cracking a paper boulder, yellow sparks in the cracks | two-handed overhead chop, one step in (built) | orange slash arc; x3 adds a yellow crackle that stays on the monster (built for the arc) |
| guard | a round shield of layered blue paper, rivets as dots | plants the shield forward, knees bent | a blue paper ring folds up in front of him; it cracks when the blow lands |
| shout | an open mouth of torn gold paper with rays | head back, fist up, chest out | gold rays and a ring of shouting lines around him; x3 green flecks rise |
| sunder | a breastplate split down the middle | a sideways chop at chest height, weight on the front foot | a dull red notch cut into the monster; an orange crack spreads from it |
| bash | a shield's rim striking a fist-sized stone | a short shield shove, the shoulder leads | a grey shock ring at the point of impact, the monster's cast bar visibly knocked back |
| breaker | a war hammer over a cracked anvil | jump, two-handed chop from above, lands crouched | a heavy crack line down the monster, then a blue shield flash on him |
| warbreaker | a hammer splitting a shield in two | a full-turn swing, the back foot pivots | a wide orange arc with paper chips flying, bigger when the foe is below half |
| fire | a flame cut from three reds, one on top of the other | palm forward, a flick of the wrist (built) | an ember bolt; x3 leaves small flames licking the monster (built) |
| wind | three teal curls of paper like a gust | sweeps one arm across the body | teal paper streaks pass through the monster; x3 its edges flutter as it weakens |
| support | a green leaf over an open palm | hand on chest, eyes closed | soft green motes rise around him; x3 a golden shield ring folds up |
| frost | a lance of pale blue paper shards | pushes both hands forward, fingers spread | a blue shard; x3 frost crystals stick to the monster and its cast bar turns blue |
| spark | a violet zigzag between two dots | snaps his fingers, small hops of the hand | violet zigzags hop between hand and monster, one per hit |
| firestorm | a spiral of flame over a book | both arms up, then brought down | flames fall around the monster in a spiral, then a purple haze (Weaken) |
| icestorm | a spiral of ice shards over a book | both arms up, then brought down | shards fall in a spiral, frost sticks, purple haze |
| meteor | a red star with a paper tail | one arm raised, points down at the monster | a big flaming paper rock lands; scorch marks stay; a ribbon flies to the Focus pool |
| poison | a green vial with a skull of folded paper | a quick underhand flick | a green blob splats; x3 green bubbles keep rising from the monster |
| cut | two crossed knives, one dripping green | a fast cross-slash, low to high | two thin white cuts; on a Poisoned foe they flash green, on an Exposed foe orange |
| trick | a puff of grey smoke with one eye in it | a feint left, he leans away | a grey paper puff, he flickers half see-through |
| bandage | a rolled cloth bandage with a pin | wraps his forearm in one turn | a cream cloth ribbon spirals up his arm; x2+ green motes |
| knives | five knives fanned like playing cards | a wide throw from the hip (built) | knives fly in a fan and stick in the monster (built) |
| expose | an eye over a gap in armour plates | points the dagger, a short stab | an orange target circle stamps onto the monster |
| ambush | a dagger behind a curtain | disappears, strikes from behind, steps back | a dark streak behind the monster, then a green splash |
| death_mark | a red paper seal with a skull | presses two fingers toward the monster | a red seal stamps on the monster and stays; its cast bar jumps back |

## 2. New books, batches of six (two a class), cheapest first

Every new book is **needs the bots** (it borrows the numbers named). A batch that reuses a status and an effect family comes first.

### Batch 1: statuses that exist, effects that exist (recolored)

| id | Name | Shelf | Kind / Special | Runs 1 / 2 / 3 (or pattern, power) | Sets | Hits harder on | Reach | Sign beyond the badge | Where found |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| rend | Rend | Warrior | kind | Strike's numbers; Bleed 15.6 s: x2 50%, x3 sure | Bleed | Exposed | front | red drops tick off the monster | pick of three, chapter 1 on |
| iron_skin | Iron Skin | Warrior | kind | Trick's numbers: 0.18 / 0.44 / 0.82; Iron Skin (-40% taken) 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Iron Skin (self) | Weakened | front | the hero's outline turns grey | Iron Skin book, The Bogmother; or a pick |
| shadow_hex | Shadow Hex | Mage | kind | Fire's numbers, dark; Shadow Rot 15.6 s: x2 50%, x3 sure | Shadow Rot (dark ticks, -15 resists) | Weakened | front | - | first Heroic win (mage); or a pick |
| tidal_wave | Tidal Wave | Mage | Special | 2-3-2, Firestorm's 1.6 water; heals 21% (Support's x2); Regen 10.4 s | Regen (self) | Burning | front | - | Tidal Wave book, The Stormcoil; or a pick |
| hemorrhage | Hemorrhage | Rogue | kind | Poison's numbers: 0.18 / 0.44 / 0.82; Bleed 15.6 s: x1 25%, x2 65%, x3 sure | Bleed | Marked | front | red drops tick off the monster | Hemorrhage book, Old Snowmaw; or a pick |
| assassinate | Assassinate | Rogue | kind | Strike's numbers; Marked 10.4 s: x2 50%, x3 sure | Marked | Bleeding | front | - | level book Assassinate, lv 5; or a pick |

Check before building: Bleed ticks "from the weapon that cut it" (`statuses.ts`); no block kind sets it yet, so its tick in `BlockFight.Statuses()` is untested.

| id | Cover picture | The hero's move | The effect |
| :-- | :-- | :-- | :-- |
| rend | a jagged blade trailing three red paper ribbons | a low draw cut that follows through past the monster | Strike's slash in deep red; x3 leaves red ribbons hanging on the monster |
| iron_skin | a breastplate of riveted grey paper plates | plants his feet, raps his fist on his chest | grey plates snap onto him one by one (Guard's ring, grey) |
| shadow_hex | a black moth on a cracked purple seal | pulls a dark thread from the book and flicks it | Poison's cloud in purple, curling around the monster and staying |
| tidal_wave | a curling wave of three blues over a book | both hands sweep low, then lift | Fire's arc in blue crashes on the monster, then Support's green motes on him |
| hemorrhage | a thin dagger and three red drops | a quick double nick at the legs | two thin red cuts; drops keep falling from the monster |
| assassinate | a dagger pointing at a red ring | a lunge, the arm fully out | a white thrust line and a red ring stamped where it hit |

### Batch 2: one new effect family each, no new rule

| id | Name | Shelf | Kind / Special | Runs 1 / 2 / 3 (or pattern, power) | Sets | Hits harder on | Reach | Sign beyond the badge | Where found |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| earthshaker | Earthshaker | Warrior | Special | 2-1-2, Breaker's 1.48 earth, Blunt; Weaken 10.4 s; the cast back 2 s (Death Mark's) | Weaken | Chilled | front | the cast bar jumps back | Earthshaker book, Old Snowmaw; or a pick |
| rally | Rallying Roar | Warrior | kind | Bandage's numbers: heals 5 / 10 / 16%; x2 and x3 Regen 10.4 / 15.6 s | Regen (self) | - (no hit) | self | - | Guild rank C (warrior); or a pick |
| sunburst | Sunburst | Mage | kind | Fire's numbers, light; Keen (+25% crit, today named Focus) 10.4 s on himself: x2 50%, x3 sure | Keen (self) | Rotting (Shadow Rot) | front | gold rim on the hero | Sunburst book, The Bogmother; or a pick |
| thunderstorm | Thunderstorm | Mage | Special | 2-1-2, Meteor's 1.85 as 4 hits of 0.46 energy; Shock 10.4 s | Shock | Chilled | front; through when the line comes | - | Guild rank C (mage); or a pick |
| shadowstep | Shadowstep | Rogue | Special | 2-1-2, Death Mark's 1.5 dark; Evasive 10.4 s | Evasive (self) | Marked | front | - | Shadowstep book, The Stormcoil; or a pick |
| sand_toss | Sand Toss | Rogue | kind | Trick's numbers on the foe: Blind (-30% hit) 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Blind | Poisoned | front | the monster's swing shows "Miss" more often | pick of three, chapter 2 on |

Check before building Sand Toss: Chill's "hits 15% less often" says a monster's cast rolls to hit in the block fight, so Blind should work through the same roll.

| id | Cover picture | The hero's move | The effect |
| :-- | :-- | :-- | :-- |
| earthshaker | a fist driving into cracked brown ground | leaps, hammer down into the floor | a crack runs along the floor to the monster, brown paper chunks pop up |
| rally | a horn and a green banner | lifts his weapon high, shouts | Shout's gold ring in green, slow motes for the Regen |
| sunburst | a white sun with paper rays over a book | holds the book up like a lantern | white rays strike the monster; a gold rim stays on him |
| thunderstorm | a black cloud with four violet bolts | both hands up, fingers spread | four violet bolts from above, one after another |
| shadowstep | a boot print in black smoke | steps into smoke and out behind the monster | black smoke puff, a dark slash, he flickers see-through |
| sand_toss | a fist opening, a spray of tan grains | a low sideways throw | a tan spray in the monster's face; grains stick around its eyes |

### Batch 3: a new meaning for a status that exists, or the line of monsters

| id | Name | Shelf | Kind / Special | Runs 1 / 2 / 3 (or pattern, power) | Sets | Hits harder on | Reach | Sign beyond the badge | Where found |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| cleave | Cleave | Warrior | kind | Strike's numbers; Weaken 10.4 s: x2 50%, x3 sure | Weaken | Bleeding | through, **line** (front until then) | - | level book Cleave, lv 9; or a pick |
| titans_wrath | Titan's Wrath | Warrior | Special | 2-3-2, Warbreaker's 1.65, +35% at half HP; Shock 10.4 s | Shock | Weakened | front | "+35%" when the foe is at half | class quest, lv 20 |
| hoarfrost | Hoarfrost | Mage | kind | Frost's numbers; x3 only: Freeze, **new block meaning**: the cast bar stops 4.5 s, then Thawed (a boss gets Chill instead) | Freeze (x3) | Chilled | front | the cast bar ices over and stops | pick of three, chapter 3 on (Hearthold) |
| tempest | Tempest | Mage | Special | 1-3-1, Firestorm's 1.6 wind; Weaken 15.6 s; the cast back 2 s | Weaken | Shocked | front | the cast bar jumps back | Gale book, Old Snowmaw; or a pick |
| thousand_cuts | Thousand Cuts | Rogue | Special | 2-3-2, Meteor's 1.85 as 8 hits of 0.23; the next block 0.8 s sooner | the next block sooner | Bleeding | front | the Next slot's timer jumps | class quest, lv 20 |
| caltrops | Caltrops | Rogue | kind | Poison's numbers; Chill 10.4 s: x1 25%, x2 65%, x3 sure | Chill | Bleeding | far, **line** (they lie in the path of the one walking in; front until then) | spikes stay on the floor | pick of three, chapter 3 on |

| id | Cover picture | The hero's move | The effect |
| :-- | :-- | :-- | :-- |
| cleave | an axe blade cutting through two shields in a row | a wide horizontal sweep at waist height | a long white arc that passes through the monster and on |
| titans_wrath | a giant fist of grey paper over a mountain | raises the weapon with both hands, a long wind-up, smash | a huge orange arc, the screen shakes, paper chips everywhere |
| hoarfrost | a block of ice with a monster's shadow inside | both hands clench, pulling the cold in | blue paper ice closes over the monster; the cast bar freezes white |
| tempest | a funnel of teal curls | spins once, arms out | a teal whirl spins around the monster, it staggers back |
| thousand_cuts | a ring of eight small knives | a blur of eight quick slashes | eight thin white cuts in a burst, red drops on a Bleeding foe |
| caltrops | four-pointed spikes scattered on a floor | a low sideways scatter, like seeding | spikes bounce and stay on the floor in front of the monster; it limps |

### Batch 4 and on (one line each)

| id | Name | Shelf | What it does | Hits harder on | Needs |
| :-- | :-- | :-- | :-- | :-- | :-- |
| whirlwind | Whirlwind | Warrior | Special: hits every monster on the stage, Weaken | Bleeding | **line** |
| shoulder_charge | Shoulder Charge | Warrior | kind: pushes the front monster's cast back and the next one's too | Chilled | **line** |
| chain_arc | Chain Arc | Mage | kind: energy that jumps back along the line, less on each | Chilled | **line** |
| comet | Comet | Mage | Special: a fire rock that also lands on the one walking in, Burn | Weakened | **line** |
| ricochet | Ricochet | Rogue | kind: a knife bounces to the one behind | Exposed | **line** |
| volley | Volley | Rogue | Special: knives rain on the whole line, Poison | Poisoned | **line** |
| crimson_tithe | Crimson Tithe | Warrior | **own rule**: a run costs 5% HP and hits harder for it; healing above full becomes a hit | Weakened | the HP bar shows the cost in red before the click |
| bloodlust | Bloodlust | Warrior | **own rule**: a run heals him by a share of what it deals | Bleeding | a green number beside each hit |
| mirror_page | Mirror Page | Mage | **own rule**: plays as a copy of the last run he played, at its size | - | the block shows the copied kind's icon in a mirror frame |
| ash_bird | Ash Bird | Mage | **own rule**, Special: a Burning monster that dies bursts and Burns the next one | Burning | **line**; a flame bird icon on each Burning monster |
| pinned_steel | Pinned Steel | Rogue | **own rule**: knives stuck in the monster fly again with his next run | Exposed | the stuck knives counted on the monster |
| venom_burst | Venom Burst | Rogue | **own rule**: a run of 3 makes the foe's Poison tick twice at once | Poisoned | the Poison badge flashes twice |

Six own-rule books, all in the last batch. Venom Burst can be the rogue's Bogmother book (today Envenom). **Waiting, not counted:** Cataclysm (the mage's class quest book) needs weapons with an element.

## 3. The shared shelf (any class)

An element book has one effect per element and three moves in all (the warrior swings, the mage casts a bolt, the rogue throws a knife), so it is cheap. **A shared element book whose element a class shelf already has is never in that class's pool** (the mage owns Fire, Wind, Ice, Energy, and later Dark and Light).

| id | Name | Element | Runs 1 / 2 / 3 | Sets | Hits harder on | Reach | Where found | Comes with |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| field_dressing | Field Dressing | - | Bandage's heals 5 / 10 / 16%; x3 Support's 2.2 s shield | shield (self, x3) | - (no hit) | self | Brindlemoor shop | batch 1 |
| cinder | Cinder | fire | Strike's numbers; Burn 15.6 s: x2 50%, x3 sure | Burn | Weakened | front | Brindlemoor shop; Elites of chapter 1 | batch 1 |
| squall | Squall | wind | Strike's numbers; Weaken 10.4 s: x2 50%, x3 sure | Weaken | Chilled | front | Brindlemoor shop; Elites of chapter 1 | batch 1 |
| stone | Stone | earth | Trick's numbers; Stone Skin (-30% taken) on himself 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Stone Skin (self) | Shocked | front | Brindlemoor shop; the mage's level book Stone Skin, lv 7 | batch 1 |
| tide | Tide | water | Trick's numbers; Regen on himself 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Regen (self) | Burning | front | Reedwatch shop | batch 2 |
| arc | Arc | energy | Strike's numbers; Shock 10.4 s: x2 50%, x3 sure | Shock | Chilled | front | Reedwatch shop | batch 2 |
| rime | Rime | ice | Frost's numbers; Chill 10.4 s: x2 50%, x3 sure | Chill | Burning | front | Hearthold shop | batch 2 |
| dawn | Dawn | light | Trick's numbers; Keen on himself 5.2 / 10.4 / 15.6 s: x1 25%, x2 65%, x3 sure | Keen (self) | Rotting | front | chapter 4 shop | batch 3 |
| dusk | Dusk | dark | Strike's numbers; Shadow Rot 15.6 s: x2 50%, x3 sure | Shadow Rot | Exposed | front | chapter 4 shop | batch 3 |

| id | Cover picture | The move (per class) | The effect |
| :-- | :-- | :-- | :-- |
| field_dressing | a folded cloth with a red cross stitch | he presses a cloth to his side | a cream cloth flash, green motes; x3 a shield ring |
| cinder | a glowing coal on a book's corner | swing / bolt / throw, tinted orange | Fire's ember in orange-red; small flames stay |
| squall | a single teal gust over a page | swing / bolt / throw, tinted teal | Wind's streaks |
| stone | a grey pebble wearing a crown of moss | swing / bolt / throw, tinted brown | brown plates on him (Iron Skin's, brown) |
| tide | a drop with a wave inside it | swing / bolt / throw, tinted blue | a blue splash on the monster, green motes on him |
| arc | a violet zigzag on a page | swing / bolt / throw, tinted violet | Spark's zigzag, one hit |
| rime | a frosted leaf | swing / bolt / throw, tinted pale blue | Frost's shard; crystals stick |
| dawn | a rising sun on a page | swing / bolt / throw, tinted white | Sunburst's rays, small; gold rim on him |
| dusk | a setting sun eaten by black | swing / bolt / throw, tinted purple | Shadow Hex's cloud, small |

**Not books:** the eight Wards and Meditate become charms (the skills file's plan; charms are their own slot); Play Dead stays outside the row (a sure flee).

**Count:** 23 + batches 1 to 3 (18) + batch 4 and on (12) + shared (9) = **62 books**.

## 4. Weapon kinds

Any class can hold any weapon kind in a block fight (built 2026-12-14). The swing numbers below are the evened ones: every kind is within 10 points above and 17 below a class's own weapon against the Thornheart, and each class's own kinds carry one class-wide number (warrior 0.8, mage 1.07, rogue 1.26). A dagger in a warrior's fist needs his own hand anchors per weapon art, as today.

| id | Name | Made for | Swing | Its rule | Exists / needs | Where found |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| sword | Sword | Warrior | 0.36 every 2.3 s | a run of 3 hits 15% harder | exists | start |
| axe | Axe | Warrior | 0.38 every 3.0 s | a run of 2 hits 50% harder | exists | (road II chest); Briar Axe item |
| staff | Staff | Mage | 0.22 every 2.4 s | a bolt that lands brings the next block sooner | exists | start |
| wand | Wand | Mage | 0.175 every 1.5 s | a Special drops 2 of the first kind | exists | (road II chest); Briar Wand item |
| dagger | Dagger | Rogue | 2 strikes of 0.08 every 2.1 s | a single block played brings the next sooner (**the one book or weapon that rewards singles**) | exists | start |
| maul | Maul | Warrior (**built 2026-12-14**) | 0.475 every 3.0 s, Blunt | a run of 3 also pushes the cast back 1 s (Bash's rule, on the weapon) | exists (held like the axe, no two-handed hold) | Iron Maul in Brindlemoor's shop; Bogstone Maul in the fen's loot |
| orb | Orb | Mage (**built 2026-12-14**) | 0.385 every 2.4 s | a run of 3 or a Special gives 0.5 s of Focus back (Meteor's rule) | exists (held like the staff, in the near hand) | Glass Orb in Brindlemoor's shop; Marshglass Orb in the fen's loot |
| darts | Darts | Rogue (**built 2026-12-14**) | 2 strikes of 0.15 every 2.1 s, far | a dart that lands may Poison (25%); no reward for singles | exists; its own throwing move is being built | road II chest in place of Knives; Trapper's Darts in Brindlemoor's shop |
| shortbow | Shortbow | Rogue, proposed | the axe's 0.30 every 3.0 s | a run of 3 also shoots the monster walking in | art, a two-handed bow hold, **line** | a pick or a chest, chapter 3 |

| id | Look (art, hold, swing) |
| :-- | :-- |
| maul | a short-handled block hammer, both fists low on the haft; an overhead thump |
| orb | a glass ball of swirled paper in the off hand, the book in the other; the orb pulses on each bolt |
| darts | three darts fanned between the fingers; a flick from the shoulder |
| shortbow | a curved bow of layered paper; drawn across the chest, an arrow that stays stuck |

## 5. The pick of three

- **When:** after an Elite and after a story boss (on top of the boss's sure book). Three sealed books; he unfolds them, reads each, keeps one.
- **Who it shows:** books of his class shelf and the shared shelf he can read (the shared rule above), never one he owns, never one a sure source is about to give in this chapter. At least two of the three from his class shelf.
- **The two he leaves** go back into the pool and can come again in a later pick; nothing is lost for good.
- **Pool by chapter:**

| Chapter | In the pool (the class's own, then shared) |
| :-- | :-- |
| 1 | the 23's books of his class he does not own yet; Rend, Iron Skin, Shadow Hex, Tidal Wave, Hemorrhage, Assassinate; Cinder, Squall, Stone, Field Dressing |
| 2 | + batch 2; Tide, Arc |
| 3 | + batch 3; Rime |
| 4 and on | + batch 4 (once the line exists); Dawn, Dusk; own-rule books only from bosses, one at a time |

- A pool with fewer than three left shows what is left; an empty pool gives gold.
- **Sure sources stay sure:** a story boss's first defeat, Guild ranks, the first Heroic win and the level books give their named book if he does not own it yet; a picked book that a sure source would give later is simply his earlier.
- **Shops keep selling the shared shelf** in the towns above, as the element books sell today.
- Weapons are not in the pick: they come as gear (drops, chests, shops), as today.

## 6. What the level books become for a block hero

Levels give numbers only (stats by themselves). A block hero has his three starting kinds and his Special from level 1, so a level book that names one of those gives no card. The others give a block book:

| Class | Level book (level) | For a block hero |
| :-- | :-- | :-- |
| Warrior | Heavy Strike (1), Second Wind (2), War Cry (3), Skull Splitter (4) | no card: Strike, Guard, Shout and Breaker are his from the start |
| Warrior | Sunder (6) | Sunder |
| Warrior | Cleave (9) | Cleave (batch 3) |
| Mage | Light Bolt (1), Ember Bolt (2), Mend (2) | no card: Fire, Wind, Support and Firestorm are his from the start |
| Mage | Frost Lance (3) | Frost, with Icestorm (built) |
| Mage | Spark Chain (5) | Spark |
| Mage | Stone Skin (7) | Stone (shared shelf) |
| Rogue | Gas Shot (1), Twin Cut (2), Smoke Bomb (7) | no card: Poison, Cut, Trick and Ambush are his from the start |
| Rogue | Bandage (2) | Bandage |
| Rogue | Flurry (3) | no card: Knives stays with Fan of Knives (Guild rank D), as built |
| Rogue | Assassinate (5) | Assassinate (batch 1) |

The card shows the block book (cover, runs, what it plays well with), not the old skill's MP, cooldown and turns. Today Ember Bolt and Mend still stand before Frost Lance (PLANS, step 1 rough): with this table they give no card and Frost Lance is the mage's first.

## 7. Faults in `docs/gemini/blocks_skills_spec.md`

| Where | Fault | Right |
| :-- | :-- | :-- |
| 1. Rules, "Special Pattern Rule" | "every pattern 1 in 27 (3.7%)" | with a bag of nine (3 of each) three draws from a fresh bag give 1-2-1 at 3.6% (3/9 x 3/8 x 2/7) and 1-2-3 at 5.4% (3/9 x 3/8 x 3/7); a charm that changes the bag (Heavy Pouch 5 / 3 / 1) changes them again |
| 3. Mage heading | "5 Specials" | it lists 6 (and Icestorm, built since, makes 7) |
| 6, Light element and Sunburst | the crit status is called Focus, like the Slow-Mo pool | rename the status Keen (+25% crit); the id `focus` may stay |
| Sunder x2 / x3, Expose kind x2 / x3 | Expose = "-25 all res" | in the block fight Expose = takes 25% more damage (`blocks.ts` `statuses.expose`); Sunder x3 adds no Shock |
| Expose x3 | "+20% crit on next run" | not in the rules |
| Frost | Chill "-20% cast speed"; x3 1.10 and 35% Freeze | Chill: 45% slower casts, 15% fewer hits; Frost 0.20 / 0.47 / 0.83, no Freeze (Hoarfrost proposes it) |
| Spark | x2 / x3 Shock, "breaks shell hits" | no Shock; the next block comes sooner; there is no shell rule |
| Strike x2 | "2 x 0.32" | one hit of 0.63 |
| Guard x3 | Blunt | not Blunt |
| Shout x2 | heals 8% | only x3 heals (25%) |
| Bash x3 | 60% Stun | no Stun; the cast back 3.5 s |
| Trick | sets "Smoke" | sets Evasive (on himself) |
| Bandage | heals 7 / 15 / 24%, cleanses at x3 | 5 / 10 / 16%, no cleanse |
| Cut x3 | +25% crit | no crit; Cut also pays on Exposed |
| Knives x3 | "breaks 3 shell hits, -0.8 s" | 5 hits of 0.23, the next block 0.8 s sooner |
| Death Mark | no delay | the cast back 2 s |
| Warbreaker | no payoff | +50% on an Exposed foe |
| Weapons | sword, staff, dagger only, "90% hit" | five kinds (axe, wand too) |
| Mage Specials | no Icestorm | Icestorm, Firestorm's ice twin (built) |

## 8. Calls made here (for the designer to see)

- **Rules that do not fully hold:** Cut sets nothing and pays on two statuses, Warbreaker sets nothing (both kept as they are: ids and numbers stay); Shout, Support, Bandage, Rallying Roar and Field Dressing have no hit, so they only set. The dagger stays the one thing that rewards singles.
- **Sixteen of the 23 get a new "hits harder on"**: every one is marked needs the bots, and together they make each class a loop (the chains table).
- **Spark and Knives keep "the next block sooner"** as the thing they set; Spark does not get Shock, so the mage's Shock comes only from Thunderstorm.
- **Keen:** the crit status is renamed (name only) so "Focus" means the Slow-Mo pool alone.
- **Darts before the Shortbow** for the rogue's second weapon: the bow needs the line of monsters, darts only need one small rule.
- Most of the 23 already have a sure source in the main game (bosses, Guild, Heroic, level books); the pick of three can still hand one over earlier.
