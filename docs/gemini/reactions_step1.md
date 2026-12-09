# Brief: spec for "three named reactions in chapter 1"

Use no tools. Work only from this brief. If you need a fact that is not here, do not guess it: list it under
"Missing facts". A small spec that is exactly right is worth more than a rich one. Your answer will be checked line
by line against the game's code and data, and every number will be recomputed.

## The job

Write a build spec for one step of a one-hero, turn-based RPG (Unity, PC): **three named reactions in chapter 1**.
A reaction fires when a hero's hit meets a status the monster already carries (for example a Fire hit on a Poisoned
monster). A programmer builds from your spec; a designer plays the result.

**Done means:** each of the three classes fires at least one reaction by itself, with its own kit, within the first
10 minutes of a new game, and has met all three before the chapter's boss.

## The final goal this step serves (context only, do not spec it)

A complete Steam release. Reactions are the fight hook: 3 in chapter 1, about 6 by chapter 3. Later, boss trophies
(two pinned passives) will read reactions ("after <reaction>: ..."). The text will be translated to Chinese, Korean
and Japanese, so on-screen strings are short, whole, numeric, never built from parts.

## What is true in the game today (fixed)

- **Fights:** 1 hero against 1 monster. No waves, no party, no summons, no area damage.
- **Turn:** one action: Attack, one skill, Defend, or swap weapon. An item does not end the turn.
- **Resources:** MP and cooldowns. There is no AP. Max MP = 12 + 3 x level + 2 x INT (Lv 1: warrior 19, mage 33,
  rogue 19). MP does not refill between fights (potions, inns, campfires; a staff's plain Attack gives 2 MP back).
- **Hit roll:** 90% + 1% per point of DEX the attacker has over the defender, kept between 60% and 98%. A miss
  applies nothing.
- **Damage:** hit = base hit x power, then defense, element resist and statuses. Base hit = the weapon's average roll
  + 0.6 x the main stat. For comparisons use base hit = 10.
- **Statuses:** a target carries each status once. Applying it again keeps the larger number of turns. No stacks.
  - Burn: Fire damage each turn, 0.3 x base hit. Poison: 0.25 x base hit each turn, ignores resists.
    Bleed: 0.35 x base hit each turn.
  - Chill: the carrier's hit chance -15%. Freeze: loses the next turn (every boss is immune to Stun and Freeze, and
    to nothing else).
  - Shock: takes 15% more. Weaken: deals 25% less. Expose: -25 to all resists. Marked: takes 30% more.
- **Elements:** fire, water, ice, wind, earth, energy, light, dark, or none. A monster resists its own element and
  is weak to the opposite (fire/ice, water/energy, earth/wind, light/dark). Poison is a status, not an element.
- **The rule to build on, "COMBO!":** a skill may carry `payoff { status, bonus }`. Each of its hits deals +bonus
  while the monster carries that status. The status is not used up. All such bonuses on one hit (skill, ring, perk)
  are added, then applied as one factor (1 + sum). The skill button shows it before the click, and the preview number
  is computed by the same code as the hit. A perk gives 6 MP back once per skill use when a COMBO hit lands.
- **How skills arrive:** a new hero knows only the Lv 1 skill. The others come as books, one at a time, in the order
  below; the next one comes at its level and not before 4 won fights after the last was read.
- **Element books (any class, from Lv 3):** in chapter 1 Fire, Earth and Wind. They drop from Elite monsters (30%,
  sure by the 4th Elite) or cost gold. Warrior "Strike": 6 MP, cooldown 1, 1.5x. Rogue "Knives": 6 MP, cooldown 1,
  3 hits x 0.5. Mage "Bolt": 6 MP, cooldown 0, 1.5x. Each applies its element's status with 30% / 30% / 25% chance;
  Fire's is Burn for 3 turns.
- **Weapons:** an element or none. A skill of the weapon's element deals +20%. Chapter 1 has three Fire weapons; one
  dagger has a 15% chance to Burn for 2 turns. A plain Attack is 1.0x (a dagger: two strikes of 0.5x).
- **Chapter 1:** three road rooms with harmless pests; a gate guard (Lv 2, about 110 HP) that teaches one lesson per
  class (warrior: weak to Blunt; mage: weak to Light; rogue: Poison ticks x3 on it); a town; a forest; the boss.
- **The boss, The Thornheart:** Lv 5, 220 HP, resists Earth 75 and Water 50, weak to Fire and Wind (-25 each). It
  puts Spores and Poison on the hero and Bark Hide (takes 25% less) on itself. Every 3rd move it winds up a big hit
  that the player answers with Defend. From the hero's 30th turn it enrages.
- **Measured:** two playtests reached this boss at Lv 4 to 5 after 27 and 40 minutes and about 26 to 31 fights.
  Ordinary fights are easy on purpose; the choices are made in the build.

**Class kits (level, skill, MP, cooldown, effect):**

| Class | Lv | Skill | MP | CD | Effect |
|---|---|---|---|---|---|
| Warrior | 1 | Heavy Strike | 5 | 1 | 1.6x, Blunt |
| | 2 | Second Wind | 6 | 4 | heals 25% |
| | 3 | War Cry | 6 | 5 | self: deals 30% more, 3 turns |
| | 4 | Skull Splitter | 10 | 3 | 2.4x; payoff Expose +50% |
| | 6 | Sunder | 8 | 4 | 1.3x; applies Expose 3 turns (always) |
| Mage | 1 | Light Bolt | 6 | 0 | 1.5x Light; 25%: +25% crit on self, 2 turns |
| | 2 | Staff Bolt | 6 | 0 | 1.5x in the weapon's element |
| | 2 | Mend | 8 | 3 | heal |
| | 3 | Frost Lance | 8 | 2 | 2.0x Ice; 50%: Chill 2 turns |
| | 5 | Spark Chain | 10 | 2 | 3 hits x 0.7 Energy; 30%: Shock; payoff Chill +50% |
| Rogue | 1 | Gas Shot | 4 | 2 | 0.6x; applies Poison 3 turns (always) |
| | 2 | Twin Cut | 4 | 1 | 2 hits x 0.8; payoff Poison +50% |
| | 2 | Bandage | 6 | 4 | heal over time |
| | 3 | Flurry | 8 | 2 | 3 hits x 0.65 |
| | 5 | Assassinate | 12 | 4 | 2.6x; payoff Expose +50% |

## The only building blocks you may use

A reaction is one row of a data table plus one shared rule. A row has:

- `name` (one or two words)
- `primer`: a status from the list above that the monster carries
- `trigger`: the element of the hero's hit, OR the status that hit applies
- `consumes`: whether the primer is removed when the reaction fires
- at most two `effects`, each one of: bonus damage % on that hit; apply a listed status for N turns; add N turns to
  a status already there; deal the primer's remaining ticks now, times a factor; give N MP back; heal the hero N%.

A reaction has no dice of its own: if the hit lands and the primer is there, it fires. It must be shown before the
click as one badge and one number.

## Not allowed (each came up in an earlier draft and does not fit this game)

Waves, overkill carry-over, area hits, summons. AP. Stacks. Two skills in one turn. New elements or renamed ones.
Mastery levels, discovery bonuses, or any number that grows without end. New currencies, rooms, screens (one
"Reactions" page in the existing spellbook is the limit). More than one new skill in total. Changes to the gate
guards' lessons. Architecture or engine advice. Market data, store advice, story text.

## The problems your spec must solve

1. **Which three pairs.** Hard facts: the warrior has no status to set before Lv 6; the mage's only one (Chill)
   lands half the time and arrives at Lv 3; Fire reaches everyone only at Lv 3 through a dropped book that Burns 25
   to 30% of the time; Poison is the rogue's alone. You may propose kit changes, each clearly marked as the
   designer's call: a chance raised to "always" with another number lowered; two skills of one class swapping
   levels; an `applies` added to an existing skill.
2. **Reactions and COMBO.** Do reactions replace the existing payoffs, sit beside them, or are some payoffs renamed
   into reactions? Pick one. Show the full arithmetic of one hit where both could apply.
3. **Is the primer used up?** Weigh: no stacks; primer cooldowns of 2; ordinary fights of about 4 to 8 turns, the
   boss 14 or more; the genre's most-voted complaint is one obvious loop that wins every fight.
4. **The first 10 minutes, per class,** turn by turn from the first fight to the gate guard: the moment the player
   first sees a reaction, and what the screen says.
5. **On-screen strings, exact:** the badge on the skill button (at most 12 letters), the word on the hit (at most
   14), the Reactions page row before it is found and after (name plus one line of at most 60 letters).
6. **Numbers.** Size each reaction so a class's two-turn pair (primer, then trigger) beats two turns of its best
   plain skill at that level by 15 to 35%, not more. Show the sums with base hit = 10, and the MP spent.
7. **The boss.** What each reaction does in the Thornheart fight. None may make the Defend-on-the-wind-up rule
   pointless.
8. **Forward fit, one small table:** the rows chapter 2 (Energy, Shock) and chapter 3 (Ice) would add, and one
   example trophy line that reads a reaction, to show no new rule is needed.

## Output, in this order and nothing else

1. Decisions, at most 10 lines.
2. The reaction table: 3 rows with the fields above.
3. Kit changes: class, skill, field, old value, new value, why. Each marked "designer's call".
4. The sums for problem 6, per class.
5. The first 10 minutes per class, as numbered turns.
6. The on-screen strings.
7. The rule in at most 12 plain steps: the order a hit resolves in, and exactly where the reaction is checked. A
   hit that applies a primer must not fire on that same primer.
8. Twelve test cases: Given / When / Then, with numbers.
9. Assumptions: every fact you used that is not in this brief. This list should be empty.
10. Missing facts: at most 8 questions for the programmer, the most important first.
11. Three ways this spec could be wrong, and what a 20-minute playtest or a win-rate table would show for each.

Rules for the answer: at most 1,800 words. No praise, no restating this brief. Where two options are close, pick one
and name the other in one line. Mark every number `[brief]` if it comes from this brief or `[pick]` if it is yours.
