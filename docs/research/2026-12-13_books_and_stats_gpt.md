# Books and weapons as the collection, stats by themselves (his talk with GPT, 2026-12-13)

Pasted by the designer on 2026-12-13 with "Talked out with gpt and I agree on all fronts". What came of it is in `docs/PLANS.md`, "Books and weapons as the collection". Claude's check of GPT's facts and its picks are there, not here.

## His words

"on the other notes, think we are overcomplicating things with int/str stats. like that. Maybe all we need is levels and let players randomly build? Or somehow automatically assign these, No point of giving str option to player who is playing mage. At least not currently. Need to think about this, Also in CQ we had various gacha characters with various skills and all that. Now instead we have spellbooks and weapons, they should have that purpose instead."

## GPT's answer

What if collecting spellbooks and weapons became the game's equivalent of collecting heroes in CQ? That is where to concentrate the game's depth.

**1. Remove manual stat allocation.** The code already has automatic stat growth per class, followed by three additional points that players distribute by hand every level. The testing bots even have predetermined allocations.

| Class | Current automatic growth | Bot's additional allocation |
| :--- | :--- | :--- |
| Warrior | +2 STR, +1 END | +2 STR, +1 END |
| Mage | +1 INT, +1 END | +2 INT, +1 END |
| Rogue | +1 DEX, +1 STR | +2 DEX, +1 STR |

Automate the entire thing. Keep the underlying calculations at first to preserve balance. Eventually simplify the visible character stats to Level, Health, Power, Defense and Critical Chance. One complication: the weapon currently determines which offensive stat block attacks scale from. A Mage equipping a melee weapon can actually benefit from STR. Reconsider that dependency so players can experiment with weapons freely.

**2. Spellbooks become the collectible characters.** What made getting a new hero in CQ exciting: discovering its abilities, finding unexpected synergies, building a team around it, experimenting with combinations, collecting something rare. Each spellbook gets its own identity, active ability and passive interaction.

| Spellbook | Active ability | Passive interaction |
| :--- | :--- | :--- |
| Phoenix | Launches a paper firebird | Burning enemies explode on death |
| Winter's Grasp | Freezes enemies | Hitting frozen enemies with Wind shatters them |
| Blood Moon | Sacrifices health for damage | Healing beyond maximum health becomes damage |
| Thunder God | Chain lightning | Every third single-block play triggers lightning |
| Phantom Blades | Throws spectral blades | Stuck blades repeat your next attack |
| Mimic | Copies the previous ability | Every third copy costs no blocks |

**3. Weapons determine how you play.** Spellbooks give abilities. Weapons change how those abilities behave.

| Weapon | Proposed gameplay identity |
| :--- | :--- |
| Greatsword | Rewards consecutive three-block chains |
| Daggers | Rewards rapid single-block plays |
| Staff | Builds power while holding blocks |
| Wand | Generates additional blocks through combos |
| Bow | Pierces approaching enemies |
| Grimoire | Repeats triggered spell effects |

**4. Random discovery, deliberate builds.** Do not randomly assign permanent stats or abilities. Randomize what players discover and let them decide what to equip. For example, after defeating an Elite, three sealed spellbooks appear. You unfold them, inspect their abilities and choose one to keep permanently. That also fits the paper look.

**5. What a complete build could look like: the Shatter Mage.** Spellbook 1 Winter's Grasp, spellbook 2 Gale, spellbook 3 Thunder God, weapon Wand, Special Blizzard. Freeze an enemy, shatter it with Gale, generate additional blocks through the wand and trigger lightning through rapid plays.

**Recommended direction**

| System | Purpose |
| :--- | :--- |
| Level | Automatic numerical growth |
| Class | Starting identity and innate passive |
| Three spellbooks | Active abilities and synergies |
| Weapon | Playstyle |
| Armor | Survivability and secondary bonuses |
| Special | Powerful build payoff |

Keep all of this persistent across adventures, as previously decided. The most important question is whether classes should eventually restrict which spellbooks you can equip. GPT leans toward allowing cross-class experimentation with class-specific advantages: a Warrior wielding lightning magic or a Mage specializing in daggers.
