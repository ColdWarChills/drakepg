import type { RankId } from './data/types';

export const GAME_WIDTH = 1280;
export const GAME_HEIGHT = 720;
/** The design space every scene lays out in (the canvas itself is bigger on big screens, see src/ui/view.ts). */
export const DESIGN = { width: GAME_WIDTH, height: GAME_HEIGHT } as const;

export const FONT = 'Georgia, "Times New Roman", serif';

export const SAVE_KEY = 'drakepg.save';
export const SAVE_VERSION = 25;

/** Design knobs. Tune here instead of hunting through code. */
export const BALANCE = {
  /** Fully restore HP/MP after every battle (true) or carry damage between fights (false). */
  restoreAfterBattle: false,
  /** Gold cost to rest at the inn. */
  innCost: 5,
  /** Recall Scrolls a new hero starts with (src/game/Travel.ts); after that, town shops sell them. */
  startingRecallScrolls: 5,
  /** Town drivers (src/game/Travel.ts): the fare is this much gold per room on the shortest road between the two towns. */
  coach: { farePerRoom: 5 },
  /**
   * A lost fight (src/game/Travel.ts deathOf): he wakes at the nearest campfire he has found or town he
   * has walked into, rested, and loses this
   * share of the gold he carries, rounded down (none to a gate guard he hasn't beaten: that fight is the lesson).
   */
  death: { goldLoss: 0.1 },
  /** Base hit chance before DEX difference is applied. */
  baseHitChance: 0.9,
  /**
   * Hit chance per point of DEX the attacker has over the defender (both ways: the hero's hit and his dodge). The
   * level-up page's words (Unity's LevelUpPage) read it to say what a DEX point gives.
   */
  hitPerDex: 0.01,
  minHitChance: 0.6,
  maxHitChance: 0.98,
  baseCritChance: 0.05,
  critPerDex: 0.005,
  critMultiplier: 1.5,
  /** Share of the main stat (STR or INT) added to each hit. */
  statDamageScale: 0.6,
  /**
   * The two hands (`hands` in src/game/Items.ts). A second one-handed weapon in the off hand adds `offhandDamage` of
   * its damage (its stats and added lines count in full; its special, element and Crit line don't). A weapon that
   * needs both hands hits for `twoHandedDamage` of its damage, so a staff keeps up with two daggers.
   */
  hands: { offhandDamage: 0.25, twoHandedDamage: 1.25 },
  /**
   * What the weapon's kind does to the plain Attack (`attackRule` in src/game/Items.ts). A dagger strikes `dagger.strikes`
   * times, each for `dagger.share` of a hit (hit, crit, defense and resist per strike; its special once per Attack). A
   * staff or wand gives back `rodMp` MP when the Attack lands. Every other kind: one plain hit. Share 0.5 (sim "Weapon
   * attack"): a dagger's Attack stays within 5% of a sword of its tier (the starter dagger's +1 DEX puts it above at Lv 1)
   * and +0-4% over the old single hit; 0.55 put the shop daggers up to 12% over the sword.
   */
  weaponAttack: { dagger: { strikes: 2, share: 0.5 }, rodMp: 2 },
  baseFleeChance: 0.5,
  maxLevel: 50,
  /** Skills a hero carries into battle (picked in the Character panel; new skills fill free slots). */
  skillSlots: 5,
  /**
   * Skill books (docs/BUILD_VARIETY_SPEC.md). `levels`: the level an element's books need (they follow the story).
   * `price`: gold per read level (class books x2). `match`: extra damage of a family skill with a weapon of its element.
   * `drop`: an Elite's chance at one of its area's element books while one is missing; sure on the `sureAfter`th Elite.
   * `levelWait`: won fights after reading a level skill's book before the next one is handed over (src/game/Books.ts
   * `handOverLevelBook`), so two skills of one level, or of two close levels, don't land together. The first needs none.
   */
  books: {
    levels: { fire: 3, earth: 3, wind: 3, water: 7, energy: 7, ice: 11, light: 16, dark: 16 },
    price: 20,
    match: 0.2,
    drop: { chance: 0.3, sureAfter: 4 },
    levelWait: 4,
  },
  /** Element families (skills.ts `FAMILIES`): each class's shape, the same numbers in every element. `chance`: its element effect. */
  families: {
    strike: { power: 1.5, hits: 1, mpCost: 6, cooldown: 1, chance: 0.3 },
    knives: { power: 0.5, hits: 3, mpCost: 6, cooldown: 1, chance: 0.3 },
    bolt: { power: 1.5, hits: 1, mpCost: 6, cooldown: 0, chance: 0.25 },
  },
  /** Element Wards (generic books): +`resist` to one element for `turns`. */
  ward: { resist: 40, turns: 3, mpCost: 6, cooldown: 5 },
  /** Ice's Freeze: the skill's effect chance + `perStat` per point of the stat it uses, cut by the target's Ice resist, at most `max`. */
  freeze: { perStat: 0.0025, max: 0.4 },
  /**
   * The tower (src/data/tower.ts, docs/TOWER_SPEC.md). A floor monster moved up to the floor's level keeps its
   * strength against monsters of its own level: HP and damage x `curve[floor level] / curve[its level]` (a normal
   * monster's HP and average hit per level, fit from monsters.ts; past level 12, +10% HP and +7% damage a level), and
   * `defensePerLevel` more defense. Twists: `shortFuse` (enrage turn), `veil` (resist up for
   * every element, down for one), `shell`. First clears pay marks (`milestone` multiplies the 5th and 10th floors').
   */
  tower: {
    curve: {
      hp: [34, 46, 56, 85, 125, 170, 190, 220, 240, 260, 270, 285, 314, 345, 380, 418, 460, 506, 557, 613, 674, 741, 815, 897, 987],
      damage: [5.5, 6, 7, 9, 11, 13.5, 14.75, 16, 17.3, 18.5, 20, 21, 22.5, 24.1, 25.8, 27.6, 29.5, 31.6, 33.8, 36.2, 38.7, 41.4, 44.3, 47.4, 50.7],
    },
    defensePerLevel: 0.5,
    shortFuse: 6,
    veil: { up: 50, down: 25 },
    shell: { hits: 3, reduction: 0.5, reformAt: 0.5 },
    milestone: { fifth: 3, tenth: 3 },
    // Unity Spire. Every win pays. XP follows the floor, so early floors taper naturally.
    hunt: { resistCap: 60, xpShare: 0.10, goldPerLevel: 1.8, repeatShare: 0.2, milestoneBoost: 1.5,
      featured: 0.14, featuredMilestone: 0.30, uncommon: 0.45, studyShare: 0.5 },
  },
  /**
   * Rework at the shop counter (src/game/Rework.ts): a line rolled again costs `base` gold x the gear's tier, times
   * `growth` for every earlier rework of that piece. `anchorDrop`: the chance a kill drops an Anchor Stone (which
   * undoes a worse roll), by kind of monster.
   */
  rework: { base: 30, growth: 1.5, anchorDrop: { mob: 0.02, elite: 0.1, boss: 0.2, chest: 0.05 } },
  /**
   * The Bank (src/game/Bank.ts): the hero's own storage, opened from the Menu page in a town. Rows are `cols` slots
   * wide (the bag grid's width); `freeRows` to start, up to `maxRows` in all. The next row costs `rowPrice` gold x
   * `rowGrowth` for every row already bought (100, 200, 400, 800, 1600, 3200).
   */
  bank: { cols: 6, freeRows: 2, maxRows: 8, rowPrice: 100, rowGrowth: 2 },
  /** Free stat points per level up (class growth is added on top). */
  statPointsPerLevel: 3,
  /**
   * Taking back every placed stat point (Character panel, `Player.resetStatPoints`) costs `goldPerLevelSq` x level x
   * level gold (8 at level 2, 128 at level 8). Points placed on a level-up card can be taken back free while it is open.
   */
  statReset: { goldPerLevelSq: 2 },
  /** Damage taken while defending is multiplied by this. */
  defendDamage: 0.4,
  /** MP regained when defending. */
  defendMp: 4,
  /**
   * An item never ends the turn: the potion is drunk and the hero still acts (no status, cooldown or enemy move ticks).
   * Then every item rests this many of the hero's own turns (one shared rest; a turn lost to a stun counts): drunk on
   * turn T, items are back on turn T + itemRest, and the Items button reads "Ready in N" like a skill on cooldown.
   * 0 = no rest (tests only). Chosen by chapter 1 only (the gate guards and the Thornheart; 2026-12-07, sim tables in
   * art/tests/potion/sim_table.txt of the unity-port worktree): 3 keeps the Thornheart's win rate as before (more HP
   * left) and doesn't make the gate guards harder, as 6 did. Later bosses (the Bogmother) get easier at 3: look again
   * when chapter 2 is tested.
   */
  itemRest: 3,
  /** Highest elemental resistance a player can reach from gear and buffs (100 would be immune). */
  maxPlayerResist: 80,
  /** Monsters can go from -100 (double damage) to 100 (immune). */
  minResist: -100,

  // Gear
  /**
   * Rolled gear: each line of a weapon or armor rolls a quality from 0 to 100%. Shop gear is always 0%.
   * These are the bonuses at 100%: damage/defense/hp are a share of the base, crit is added to crit chance,
   * proc multiplies the weapon special's chance, power scales everything an accessory gives.
   */
  gearRolls: { damage: 0.5, crit: 0.05, proc: 0.5, defense: 0.5, hp: 0.15, power: 0.5 },
  /** How much of an armor piece's Max HP line counts, by slot: a full set of perfect rolls gives +24% Max HP. */
  armorHpShare: { body: 0.7, helm: 0.3, gloves: 0.2, legs: 0.2, boots: 0.2 },
  /**
   * Gear sets (src/data/sets.ts): an Elite or boss killed in an area with a set (its loot table's `set`) may also
   * drop one of the set's pieces. Shown on the battle panel's loot line.
   */
  setDrop: { elite: 0.25, boss: 0.4 },
  /** Dropped line quality = random ^ rollCurve. 1.5: median ~35%, ~7% of lines roll 90%+. */
  rollCurve: 1.5,
  /** Bag slots. Each gear piece or potion stack takes one; equipped gear and materials don't count. */
  bagSlots: 30,
  /** Selling gives this share of the shop price... */
  sellRate: 0.3,
  /** ...times (1 + grade * this): a 100% item sells for 3x a 0% one. */
  sellGradeBonus: 2,
  /**
   * Sigils: rare variants of any dropped weapon or armor. `boost` raises the base damage/defense
   * (before the rolls), `lines` is how many extra modifier lines it adds above the tier's cap, `sell` multiplies the sell price.
   */
  sigils: {
    dawn: { boost: 0.2, lines: 1, sell: 3 },
    dusk: { boost: 0.35, lines: 2, sell: 6 },
    eclipse: { boost: 0.6, lines: 3, sell: 12 },
  },
  /**
   * Gear drops (src/game/Loot.ts): one cascading roll per kill, rarest first. Roll `rare`; only if it misses roll
   * `uncommon`, then `common`. The first hit picks an item from that tier of the monster's loot table.
   * A `common` of 1 means something always drops (Elites, bosses).
   */
  loot: {
    /** About one ordinary win in five drops gear. */
    mob: { rare: 0.015, uncommon: 0.07, common: 0.12 },
    elite: { rare: 0.05, uncommon: 0.4, common: 1 },
    boss: { rare: 0.35, uncommon: 0.5, common: 1 },
    /** Treasure chests and mimics: gear about two times in three. */
    chest: { rare: 0.03, uncommon: 0.3, common: 0.5 },
    /** Normal-monster odds for one loot table instead of `mob`. The prologue road drops gear about one kill in three. */
    tableMob: { road: { rare: 0, uncommon: 0, common: 0.35 } } as Record<string, { rare: number; uncommon: number; common: number }>,
    /**
     * Bad-luck protection: after `pityAfter` kills on a table without a Rare, each further kill adds `pityStep`
     * to that table's Rare chance, up to `pityMax` extra. A Rare resets it. Counted per table (each area has its
     * own streak). It only kicks in on long dry streaks, so average luck barely moves.
     */
    pityAfter: 80,
    pityStep: 0.001,
    pityMax: 0.2,
    /**
     * A monster's favoured slot (`MonsterDef.favours`): when its gear drop hits a tier that holds pieces for that slot,
     * this chance narrows the pick to those pieces. Not a drop chance (cheat rates don't touch it).
     */
    favour: 0.5,
  },
  /** Chance that a gear drop is a Sigil, per tier. */
  sigilChance: {
    mob: { dawn: 0.02, dusk: 0.005, eclipse: 0.0005 },
    boss: { dawn: 0.2, dusk: 0.07, eclipse: 0.015 },
    elite: { dawn: 0.08, dusk: 0.02, eclipse: 0.003 },
    chest: { dawn: 0.05, dusk: 0.01, eclipse: 0.001 },
  },
  /**
   * Modifier lines a piece of gear can carry, by tier (index = tier; higher tiers use the last entry).
   * Rolled lines fill first (Damage, then Crit, then Special / Defense, then Max HP); slots left over can hold mods.
   */
  // Kept simple for now: at most 2 everywhere. The plan for later: T3-T5 4, T6+ 6.
  modifierSlots: [0, 1, 2, 2, 2, 2, 2],
  /** Mod value at 0% and at 100% quality. Stats/resist/HP/MP are points, crit is percent. */
  modRanges: {
    str: [1, 4],
    int: [1, 4],
    dex: [1, 4],
    end: [1, 4],
    crit: [1, 4],
    hp: [5, 25],
    mp: [5, 20],
    resist: [5, 20],
  } as Record<'str' | 'int' | 'dex' | 'end' | 'crit' | 'hp' | 'mp' | 'resist', [number, number]>,
  /**
   * The smith (src/game/Forge.ts). Crafted gear rolls every line at least `craftFloor`%.
   * Reinforcing: each + adds `plusPower` to base damage/defense, up to `maxPlus`; `reinforceChance[plus]` is the
   * odds of the next one; failing from `reinforceRiskFrom` up drops a +. Honing raises one line by `honeGain`;
   * with `honeDriftChance` another line slips by `honeDrift`.
   */
  forge: {
    craftFloor: 25,
    plusPower: 0.05,
    maxPlus: 10,
    reinforceChance: [1, 1, 1, 0.9, 0.8, 0.7, 0.6, 0.5, 0.4, 0.3],
    reinforceRiskFrom: 4,
    honeGain: [8, 15] as [number, number],
    honeDriftChance: 0.35,
    honeDrift: [3, 8] as [number, number],
  },
  /**
   * Damage multiplier for every non-boss monster (Elites and Mimics too). Monsters show their next move,
   * so normal fights can hit hard enough that Defend and healing matter.
   */
  mobDamage: 2,
  /** The same for bosses: high enough that reading their wind-ups and Defending is what wins. */
  bossDamage: 1.3,
  /**
   * Long fights: from player turn `turns` (`bossTurns` vs bosses) on, the enemy enrages and deals `step` more
   * damage every turn. The battle panel counts down the last `warn` turns.
   */
  enrage: { turns: 15, bossTurns: 30, step: 0.2, warn: 3 },
  /** Boss grit: each loss to a boss adds `step` damage against it, up to `max`. Beating it resets the count. */
  grit: { step: 0.05, max: 0.25 },
  /** XP and gold from beating a boss again after its quest no longer needs it. */
  bossRepeatRewards: 0.5,
  /**
   * Heroic rematch (src/game/Heroic.ts), open after a boss's quest: `levels` added, damage times `damage`, plus
   * its heroic moves. XP and gold times `rewards` (instead of the repeat share), and `lootRolls` gear rolls.
   */
  heroic: { levels: 3, damage: 1.25, rewards: 1, lootRolls: 2 },
  /**
   * Elites: tougher roaming monsters with one affix (src/data/elites.ts). `chance` per roaming spawn
   * (`questChance` while a quest wants an Elite), at most `maxPerRoom`. `levels` is added to the shown level, and a
   * monster may spawn as an Elite only once the hero's level reaches its level + `levels` (`eliteAllowed`);
   * hp/damage/rewards multiply the base monster; `size` scales the figure. Every Elite drops one gear
   * piece from its loot table (`loot.elite` odds). Their Sigil odds are `sigilChance.elite`.
   */
  elite: {
    chance: 0.08,
    questChance: 0.25,
    maxPerRoom: 1,
    levels: 1,
    hp: 1.5,
    damage: 1.1,
    rewards: 3,
    size: 1.2,
  },
  /**
   * Lucky Implings (src/game/Lucky.ts): a rare roaming spawn in any monster room from the start, at most one per room
   * (`chance` per spawn). It runs from you (`runSpeed`, px/s) and escapes on its `escapeAfter`-th turn in battle.
   * Sized to the area: `hp` x the area monsters' average HP, their best DEX + `dex` (hard to hit), `xp`/`gold` x their
   * average. A win has a `sigilChance` shot at a Sigil piece of the area's gear, tier picked by `sigilTiers`.
   */
  lucky: {
    chance: 0.015,
    runSpeed: 230,
    escapeAfter: 3,
    hp: 0.6,
    dex: 12,
    damage: 0.5,
    xp: 1.5,
    gold: 5,
    sigilChance: 0.1,
    sigilTiers: { dawn: 0.8, dusk: 0.17, eclipse: 0.03 },
  },

  /**
   * Result screen drop reveal (src/scenes/ResultScene.ts): ms of wind-up before each item pops in, by how good it is.
   * Plain drops just pop; better grades and Sigils build up first. Best items are revealed last.
   */
  dropReveal: { start: 900, gap: 160, plain: 0, fine: 0, superior: 200, masterwork: 450, dawn: 700, dusk: 1000, eclipse: 1500 },

  /**
   * Adventurers' Guild (src/game/Guild.ts): hunts pinned on the Guild Clerk's board in every town.
   * A hunt's rank comes from its monster's level (the highest rank whose `minLevel` it reaches), one higher for a
   * Tough monster or an Elite bounty. You may take hunts up to `reach` ranks above your own. Each hunt gives rank
   * points: 1 at your rank, +1 per rank above, none below. `toNext` points promote you (left-over points carry).
   * Kill hunts ask for `kills` (`toughKills` of a Tough monster); gather hunts for `gather` items, which any monster
   * of that area drops with `gatherChance` while the hunt is on. Rewards are the XP and gold of the kills a hunt
   * takes, times `xp`/`gold`; an Elite bounty pays like `eliteKills` kills. `eliteChance`: per board slot, once
   * Elites are unlocked.
   */
  guild: {
    ranks: [
      { id: 'F', minLevel: 1, toNext: 3 },
      { id: 'E', minLevel: 3, toNext: 4 },
      { id: 'D', minLevel: 6, toNext: 3 },
      { id: 'C', minLevel: 9, toNext: 6 },
      { id: 'B', minLevel: 12, toNext: 8 },
      { id: 'A', minLevel: 15, toNext: 10 },
      { id: 'S', minLevel: 20, toNext: 0 },
    ] as { id: RankId; minLevel: number; toNext: number }[],
    reach: 1,
    boardSize: 5,
    maxActive: 3,
    kills: 5,
    toughKills: 3,
    gather: 4,
    gatherChance: 0.5,
    eliteChance: 0.2,
    eliteKills: 6,
    xp: 1,
    gold: 1.2,
  },

  // Exploration
  /**
   * The first fight (a gate guard, src/game/Travel.ts isGuard) is a tutorial that cannot be failed: below `potionBelow`
   * of max HP the fight points at the Items button, and a health potion drunk in it restores all HP and MP.
   * Danger: an exit into an area whose lowest recommended level is `danger.gap` or more above the hero's level wears a red mark.
   */
  tutorial: { potionBelow: 0.5 },
  danger: { gap: 3 },
  /**
   * A fight room short of its monsters gets one back per this many seconds. Unity: the room's clock runs while you
   * stand in it or are away and stops during a fight from it (`RoomRefill` in Rules/Session.cs). Web: only while you are away.
   */
  respawnSeconds: 40,
  /** Chance a freshly filled monster room has a treasure chest, and that a chest is a mimic. */
  chest: { chance: 0.3, mimicChance: 0.25 },
  /** Player walk speed in px/s (horizontal; vertical is 70% of this). */
  walkSpeed: 300,
  /**
   * The dash in rooms (Unity: Rules/Dash.cs, RoomScreen): a burst of `distance` px in `seconds` (vertical scaled as
   * walking), no fight starts by touch during it. A room with no live monster: free, `gap` s between bursts. With
   * monsters: `charges`, each spent one back after `rechargeSeconds` (one at a time), full on entering the room.
   */
  dash: { distance: 200, seconds: 0.2, gap: 0.15, charges: 2, rechargeSeconds: 3 },
  monsterWanderSpeed: 50,
  monsterChaseSpeed: 150,
  /** Distance at which a roaming monster notices and chases you. */
  monsterAggroRange: 200,
  /** Seconds of safety after fleeing, so the same monster can't instantly re-engage. */
  fleeGraceSeconds: 2,
};

export const COLORS = {
  bg: 0x0d0b12,
  panel: 0x1d1826,
  panelBorder: 0x8a6d3b,
  button: 0x3a2e4a,
  buttonHover: 0x4d3d63,
  buttonDown: 0x2a2136,
  buttonDisabled: 0x2a2630,
  hp: 0xc0392b,
  mp: 0x2e86de,
  xp: 0xd4ac0d,
  barBg: 0x111111,
  gold: 0xf1c40f,
  text: '#f3e9d2',
  textDim: '#a89f8c',
  textGold: '#f1c40f',
  textGood: '#7ddc7d',
  textBad: '#ff7066',
  textMagic: '#8ec5ff',
};
