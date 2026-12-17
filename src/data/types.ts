export type StatKey = 'str' | 'int' | 'dex' | 'end';
export type Stats = Record<StatKey, number>;

/** Melee scales with STR, pierce with DEX, magic with INT. Each has its own defense. */
export type DamageType = 'melee' | 'pierce' | 'magic';

export type Element = 'fire' | 'water' | 'ice' | 'wind' | 'earth' | 'energy' | 'light' | 'dark';

/**
 * Elemental resistance in percent: 50 = takes half damage, -50 = takes 50% more, 100 = immune.
 * `all` adds to every element.
 */
export type Resists = Partial<Record<Element | 'all', number>>;

/** Defense against each damage type (see `mitigate` in Battle.ts). */
export type Defenses = Partial<Record<DamageType, number>>;

/** A status a move puts on its target (or on the user with `self`). */
export interface Apply {
  status: string;
  /** How many of the target's turns it lasts. */
  turns: number;
  /** 0-1, default 1. */
  chance?: number;
  self?: boolean;
}

/** Buffs, debuffs, damage over time, stuns. Lives in statuses.ts. */
export interface StatusDef {
  id: string;
  name: string;
  /** Shown red on the target when true, green when false. */
  harmful: boolean;
  description: string;
  /** Damage each turn: share of the applier's normal hit, in this element ('weapon' = applier's weapon element). */
  dot?: { power: number; element?: Element | 'weapon' };
  /** Heal each turn: share of max HP. */
  regen?: number;
  /** Skip the next turn. */
  stun?: boolean;
  /**
   * A stun from Ice (`BALANCE.freeze`): its chance grows with the applier's stat and drops with the target's Ice resist,
   * and a thawed target (`thawed` status) can't be frozen again right away.
   */
  freeze?: boolean;
  /** +0.3 = deal 30% more damage. */
  damageDealt?: number;
  /** -0.4 = take 40% less damage. */
  damageTaken?: number;
  /** Added to the holder's resistances. */
  resists?: Resists;
  /** Added to the holder's hit chance, e.g. -0.3. */
  hitChance?: number;
  /** Added to the holder's crit chance. */
  critChance?: number;
  /** Subtracted from the hit chance of anyone attacking the holder. */
  evasion?: number;
  /** Color of its battle visuals. Default: its damage element's color, else red (harmful) or green. */
  tint?: number;
}

/** How a character is drawn: art if it exists, otherwise placeholder shapes. */
export interface Look {
  shape: 'humanoid' | 'blob' | 'beast' | 'imp' | 'chest';
  color: number;
  accent: number;
  /** 1 = player-sized. */
  scale: number;
  /** Image key(s) in src/assets/art/ (file name without extension); first existing wins. Falls back to shapes. */
  art?: ArtRef;
  /**
   * Empty-handed art used when the equipped weapon has art of its own; the weapon is drawn in `hands`.
   * Several: the first whose art exists wins (the hero in their armor's outfit, then the default outfit).
   */
  bare?: BareLook | BareLook[];
  /** What spills when it's hit (Unity battle effects). Default: red liquid blood. */
  blood?: Blood;
}

/**
 * A monster's blood: `liquid` (drops that splat and pool on the ground), `chips` (bits of stone, bark, shell or wood)
 * or `wisps` (a spirit's essence leaking up).
 */
export interface Blood {
  kind: 'liquid' | 'chips' | 'wisps';
  color: number;
}

export interface BareLook {
  art: string;
  hands: Hands;
  /**
   * Key poses for the big skills (`SkillDef.epic`; Unity battle): pose name (`charge`, `leap`, `land`) -> the weapon
   * hands on `<art>_<pose>`. The pose art (scripts/hero_poses.py) is drawn at this art's scale with the feet on its
   * baseline; an outfit uses `<outfit art>_<pose>` when that exists and otherwise keeps its one picture.
   */
  poses?: Record<string, Hands>;
}

/**
 * A hero picture's two fists, named by HIS sides (CLAUDE.md "Hard rules"). Hero pictures face right: his right arm is the
 * near one (its shoulder nearer to us; where an arm crosses his body the near one is drawn over it), his left the far
 * one. The weapon is only ever drawn in `right`. `left` is given when it holds something: the off-hand piece (the
 * rogue's second dagger) or, with `cover`, the second fist closed over a two-handed shaft.
 */
export interface Hands {
  right: Hand;
  left?: Hand;
}

/** His fists in drawing order: `right` (the weapon) first, then `left` when given. */
export function fists(h: Hands): Hand[] {
  return h.left ? [h.right, h.left] : [h.right];
}

/**
 * A fist on the bare art that holds the weapon. Phaser draws weapons behind the body, so the fist covers the grip;
 * Unity draws the grip end in front and the fist again over it (`fist`).
 */
export interface Hand {
  /** Where the weapon's grip point goes, in the bare art's 1x pixels (480px tall as written by prepare_art.py; halve what you measure on a `@2x` file). */
  x: number;
  y: number;
  /** Weapon angle in degrees: 0 = pointing up, 90 = pointing forward. */
  angle: number;
  /**
   * The fingers that wrap the handle, a sprite drawn over it (Unity): the hero's own art is the palm behind the handle,
   * then the handle, then these fingers. `x`, `y`: the sprite's top-left on the bare art, 1x px. Made by
   * scripts/grip_hands.py from an edit of the art where the fist grips a rod. Without it, a circle of the fist is
   * drawn over the grip.
   */
  fingers?: { art: string; x: number; y: number };
  /**
   * How far above the fist the weapon is drawn in front of the body, in 1x px (Unity). Default: just past the guard,
   * the rest goes behind the body. A two-handed hold across the chest gives the whole shaft.
   */
  front?: number;
  /** `left` only: the second fist on a two-handed weapon; it holds nothing itself, it is only drawn over the shaft. */
  cover?: boolean;
}

export interface SkillDef {
  id: string;
  name: string;
  description: string;
  /** A build tip shown after the description outside battle (Spellbook, books), e.g. "+20% with a Fire weapon." */
  tip?: string;
  mpCost: number;
  /** After use, the skill is locked for this many of your turns. 0 = usable every turn. */
  cooldown: number;
  /** 'buff' only applies statuses. 'mana': restore `power` of max MP. 'flee': a sure flee from a fight you can flee. */
  kind: 'damage' | 'heal' | 'buff' | 'mana' | 'flee';
  /**
   * Learned from a skill book (docs/BUILD_VARIETY_SPEC.md) unless it's one of its class's level skills. `classId`: only
   * that class can read it; without it any class can (a generic book).
   */
  classId?: ClassId;
  /** Level needed to read its book. Element books default to `BALANCE.bookLevels`. */
  readLevel?: number;
  /** An element family member (`FAMILIES` in skills.ts): fixed element, +`BALANCE.elementMatch` with a weapon of it. */
  family?: FamilyShape;
  /** Damage skills: default 'weapon' (the equipped weapon's type). */
  damageType?: DamageType | 'weapon';
  /** Damage skills: default 'weapon' (the equipped weapon's element, if any). */
  element?: Element | 'weapon';
  /** Damage: multiplier on a normal hit. Heal: share of max HP restored. Buff: unused (0). */
  power: number;
  /** Damage: number of separate hits (default 1). */
  hits?: number;
  /** Added to crit chance for this skill's hits. */
  critBonus?: number;
  /** Heal this share of the damage dealt. */
  lifesteal?: number;
  /** A crushing skill: hits harder on monsters weak to Blunt (`MonsterDef.weakTo`). */
  blunt?: boolean;
  /** Damage skills: each hit deals `bonus` more (0.4 = +40%) while the target carries `status`. Named on the skill, "COMBO!" on the hit. */
  payoff?: { status: string; bonus: number };
  applies?: Apply[];
  /** Battle visual. Defaults: melee/pierce -> 'slash', magic -> 'bolt', heal -> 'heal', buff -> 'buff'. */
  fx?: SkillFx;
  /** A top skill: the hero takes drawn key poses for its charge-up and blow (`BareLook.poses`; Unity battle). */
  epic?: boolean;
}

export type SkillFx = 'slash' | 'heavy' | 'bolt' | 'heal' | 'buff';

/** Each class's element family shape: Warrior strikes, Rogue knives, Mage bolts. */
export type FamilyShape = 'strike' | 'knives' | 'bolt';

export type ClassId = 'warrior' | 'mage' | 'rogue';

/** One small rule a perk carries (later also a ring or necklace). Sizes are fractions: 0.25 = 25%. */
export type BoonDef =
  /** The hero's hits deal +`bonus` on an enemy carrying `status`. */
  | { kind: 'payoff'; status: string; bonus: number }
  /** The hero's rolls to put `status` on the enemy get +`add` (0.25 = 25 points), capped at 1. `status` may be 'any' (every status the hero puts on the enemy). */
  | { kind: 'applyChance'; status: string; add: number }
  /** `status` put on the enemy by the hero lasts `add` turns longer. `status` may be 'any' (every status the hero puts on the enemy). */
  | { kind: 'statusTurns'; status: string; add: number }
  /** Ticks of damage-over-time statuses the hero puts on the enemy are +`bonus`. */
  | { kind: 'dot'; bonus: number }
  /** +`add` crit chance. */
  | { kind: 'crit'; add: number }
  /** A skill whose own payoff fires gives back `mp` MP, once per skill use. */
  | { kind: 'comboMp'; mp: number }
  /** The hero's first landed hit of a fight deals +`bonus`. */
  | { kind: 'opener'; bonus: number }
  /** The hero's skills and Regen heal +`bonus`. */
  | { kind: 'heal'; bonus: number }
  /** +`pct` max HP. */
  | { kind: 'hpPct'; pct: number };

/** A level-up perk: carries exactly one boon. Lives in perks.ts. */
export interface PerkDef {
  id: string;
  name: string;
  boon: BoonDef;
}

/** At `level` the hero picks one of two perks (and may swap to the other later). */
export interface PerkPair {
  level: number;
  options: [string, string];
}

export interface ClassDef {
  id: ClassId;
  name: string;
  tagline: string;
  /** Starting base stats. */
  stats: Stats;
  /** Added automatically on every level up, on top of the free stat points. */
  growth: Partial<Stats>;
  /** The stat its points are best placed in (the level-up card's and Character panel's "Recommended" mark). */
  mainStat: StatKey;
  /** Where each level's stat points go, in turn (placed at once on level up; the hero never places them by hand). */
  statPlan: StatKey[];
  weapon: string;
  armor: string;
  /** Level skills and the level each unlocks at. */
  skills: { skillId: string; level: number }[];
  /** Class skills learned from books (sources in the data: quest `classBooks`, promotions, `HEROIC_BOOKS`), in spellbook order. */
  books: string[];
  /** Its element family's shape (`FAMILIES` in skills.ts). */
  family: FamilyShape;
  /** A skill whose book the first Heroic win gives. */
  heroicBook?: string;
  /** Rage: MP gained each time an enemy hit lands on you. Shown on the class card and Character panel. */
  mpOnHit?: number;
  /** Level-up perks: at each pair's level the hero picks one of its two (src/game/Perks.ts). */
  perks: PerkPair[];
  look: Look;
}

interface ItemBase {
  id: string;
  name: string;
  description: string;
  /** Shop price in gold. */
  price: number;
  /** Color of the drawn inventory icon when the item has no art. */
  iconColor?: number;
}

/** Weapon special: may trigger after a normal Attack lands. */
export interface ProcDef {
  name: string;
  /** 0-1 per landed Attack. */
  chance: number;
  /** Extra hit at this multiplier (0 = no extra hit). */
  power: number;
  hits?: number;
  /** Default: the weapon's element. */
  element?: Element;
  applies?: Apply[];
  /** Heal this share of max HP. */
  heal?: number;
}

export interface WeaponDef extends ItemBase {
  type: 'weapon';
  /** Power band (about x1.5 per tier) and how many modifier lines it can carry (`BALANCE.modifierSlots`). */
  tier: number;
  damage: [number, number];
  /** Melee scales with STR, pierce with DEX, magic with INT. */
  damageType: DamageType;
  /** No element = neutral (ignores resistances). */
  element?: Element;
  stats?: Partial<Stats>;
  proc?: ProcDef;
  /** Upright weapon image (handle at the bottom) drawn in the hero's hand. */
  art?: string;
  /** Where the hand holds it: 0 = top of the image, 1 = bottom. Default 0.85. */
  grip?: number;
  /** Length on screen relative to the hero's height. Default 0.6. */
  size?: number;
  /** How it's swung in battle (Unity): a sword's arc, an axe's chop, a hammer's smash, a dagger's stabs, a staff's twirl, a wand's flick. */
  kind?: WeaponKind;
  /** Needs both hands, so nothing goes in the off hand. Default: staffs and hammers (`twoHanded` in src/game/Items.ts). */
  twoHanded?: boolean;
}

/** The family a weapon's attack animation comes from. */
export type WeaponKind = 'sword' | 'axe' | 'hammer' | 'dagger' | 'staff' | 'wand' | 'darts' | 'maul' | 'orb' | 'bow';

/** Where an armor piece is worn. Default: body. */
export type ArmorSlot = 'body' | 'helm' | 'gloves' | 'legs' | 'boots';

export interface ArmorDef extends ItemBase {
  type: 'armor';
  /** Power band and how many modifier lines it can carry (`BALANCE.modifierSlots`). */
  tier: number;
  /** Default 'body'. */
  slot?: ArmorSlot;
  defense: Defenses;
  resists?: Resists;
  stats?: Partial<Stats>;
  /** Set this piece belongs to (src/data/sets.ts). */
  set?: string;
  /**
   * The paper hero's kit (src/data/doll.ts `kits`) whose drawings this piece puts on the pieces of its slot. Default
   * 'a'; an empty slot wears kit 'a' too. A stand-in until the art plan for gear looks (week plan job 4, 2026-12-03):
   * plate and other heavy metal armor wear kit 'b' (steel plate), leather and hide kit 'c' (week plan job 5,
   * 2026-12-04), cloth robes and their hoods, wraps, trousers and slippers kit 'd', the Thornwarden set kit 'e' (bark and bramble),
   * Traveler's Garb kit 'f' (a cream linen shirt), the Stormwatch helm kit 'g' (blue steel, copper crest), everything else kit 'a'.
   */
  kit?: string;
  /**
   * Body armor only: wearing it, a hero is drawn from `char_<class>_<armor id>` (empty-handed, like `char_<class>_bare`)
   * when that art exists. Its fist anchors default to the class's bare art; set them here per class once measured.
   */
  hands?: Partial<Record<ClassId, Hands>>;
}

export type AccessorySlot = 'ring' | 'necklace';

/**
 * Rings and necklaces: no defense, just lines. Every number here scales with the Power roll, a Sigil and the
 * smith's +, so a 100% ring is half again as strong as a shop-quality one.
 */
export interface AccessoryDef extends ItemBase {
  type: 'accessory';
  slot: AccessorySlot;
  /** Power band and how many modifier lines it can carry (`BALANCE.modifierSlots`). */
  tier: number;
  stats?: Partial<Stats>;
  /** Flat Max HP / Max MP. */
  hp?: number;
  mp?: number;
  /** Crit chance in percent. */
  crit?: number;
  resists?: Resists;
  set?: string;
  /** The hero's hits deal `bonus` more (0.15 = +15% on a plain ring, raised by Power like every ring number) while the target carries `status`. */
  payoff?: { status: string; bonus: number };
  /** Small rules the piece gives while worn (named finds: no stats, only the boon). Percent boons grow with the piece's Power roll like a ring's payoff; whole-number ones don't. */
  boons?: BoonDef[];
}

export interface ConsumableDef extends ItemBase {
  type: 'consumable';
  restore: { hp?: number; mp?: number };
}

/** Crafting material: monster parts, essences, scrap and dust. Stacks in the bag. */
export interface MaterialDef extends ItemBase {
  type: 'material';
}

/** Recall Scroll: takes you to the last town you visited (src/game/Travel.ts). Not usable in battle. Stacks in the bag. */
export interface ScrollDef extends ItemBase {
  type: 'scroll';
  effect: 'recall';
}

/** Skill book: read it (right-click in the bag) to learn `skillId`; used up when read. Made from SKILLS in items.ts. */
export interface BookDef extends ItemBase {
  type: 'book';
  skillId: string;
}

export type ItemDef = WeaponDef | ArmorDef | AccessoryDef | ConsumableDef | MaterialDef | ScrollDef | BookDef;

/** What a set bonus gives. All of it is shown on the item card and the Character panel. */
export interface SetBonus {
  /** Pieces worn to turn it on. */
  pieces: number;
  stats?: Partial<Stats>;
  /** Percent Max HP. */
  hpPct?: number;
  /** Crit chance in percent. */
  crit?: number;
  resists?: Resists;
  /** Percent damage dealt. */
  damagePct?: number;
  /** Percent defense (all types). */
  defensePct?: number;
}

/** A named set of gear pieces (armor or accessories) with bonuses for wearing several. */
export interface SetDef {
  id: string;
  name: string;
  /** Item ids. Each of them names this set in its `set`. */
  pieces: string[];
  bonuses: SetBonus[];
}

/** A smith recipe: materials and gold in, one rolled piece of gear out. */
export interface RecipeDef {
  /** Same as the result's item id. */
  id: string;
  result: string;
  materials: { itemId: string; qty: number }[];
  gold: number;
}
/**
 * `weapon` is the main hand, `offhand` the other one (a second one-handed weapon; shields later). `spare`: a second
 * weapon, carried but not worn (no stats) until swapped into the main hand (in battle or the inventory).
 */
export type EquipSlot = 'weapon' | 'offhand' | 'helm' | 'body' | 'gloves' | 'legs' | 'boots' | 'necklace' | 'ring1' | 'ring2' | 'spare';

export interface MonsterAttack {
  name: string;
  damageType: DamageType;
  /** Default: the monster's element. */
  element?: Element;
  /** Multiplier on the monster's damage roll. */
  power: number;
  /** Relative chance to pick this attack. */
  weight: number;
  /** Telegraphed attack: the monster spends a turn winding up (this text is shown), then hits next turn. */
  windup?: string;
  applies?: Apply[];
  /** Heals the monster by this share of its max HP. */
  heal?: number;
  /**
   * Signature moves (src/game/Battle.ts `pickIntent`) are never picked at random:
   * `opener` is always its first move, `every: 3` is every 3rd move, `hpBelow: 0.4` is used once,
   * the first time it picks a move at or under 40% HP.
   */
  opener?: boolean;
  every?: number;
  hpBelow?: number;
}

export interface MonsterDef {
  id: string;
  name: string;
  level: number;
  look: Look;
  hp: number;
  stats: Stats;
  damage: [number, number];
  /** Element of its attacks unless an attack says otherwise. */
  element?: Element;
  defense: Defenses;
  resists?: Resists;
  /** Weak spots besides elements, as % extra damage: Blunt skills, and Poison ticks. Shown on the "Weak:" line. */
  weakTo?: { blunt?: number; poison?: number };
  /** Status ids that never stick (bosses ignore stuns). */
  immune?: string[];
  attacks: MonsterAttack[];
  xp: number;
  gold: [number, number];
  /** Potions and materials, each rolled on its own. `qty` (default 1) is for stacking items. Gear comes from `loot`. */
  drops: { itemId: string; chance: number; qty?: number }[];
  /** Loot table id (src/data/loot.ts) for gear: one cascading roll per kill, rarest tier first. */
  loot?: string;
  /**
   * The gear slot kind its ordinary and Elite kills drop more often (`BALANCE.loot.favour`, rules in src/game/Loot.ts).
   * Rings are one kind for both ring slots, weapons one kind for either hand.
   */
  favours?: 'weapon' | ArmorSlot | AccessorySlot;
  /** Bosses can't be fled from and get a bigger presence on screen. */
  boss?: boolean;
  /** Stronger than its level suggests; tagged "Tough" so players bring the counter its weaknesses ask for. */
  tough?: boolean;
  /** Pays out like a treasure chest (mimics): gear uses `BALANCE.loot.chest` odds. */
  chestLoot?: boolean;
  /**
   * A rare Lucky spawn (src/game/Lucky.ts): lots of gold, and a `BALANCE.lucky.sigilChance` shot at a Sigil piece
   * of its loot table instead of the normal gear roll.
   */
  lucky?: boolean;
  /** Runs away on this many-th of its own turns (a stun holds it for that turn). */
  escapeAfter?: number;
  /** Only on Elite copies made by `makeElite` (src/game/Elites.ts), never in monsters.ts. */
  elite?: EliteInfo;
  /** Changes once, the first time its HP drops to `at` (share of max HP) or below. */
  phase?: MonsterPhase;
  /** A shield that soaks up most damage until enough hits of one element break it. */
  shell?: MonsterShell;
  /** One line on its signature behavior, shown in battle ("Heals once when badly hurt."). */
  trait?: string;
  /** Bosses: extra moves and a line for the Heroic rematch (src/game/Heroic.ts). */
  heroic?: { text: string; attacks: MonsterAttack[] };
  /** Only on Heroic copies made by `makeHeroic`. */
  isHeroic?: boolean;
  /** Only on tower floor copies made by `floorMonster` (src/game/Tower.ts). */
  tower?: TowerFight;
}

/** What a tower floor changes about its fight. */
export interface TowerFight {
  floor: number;
  /** Twist ids, shown as chips (src/data/tower.ts). */
  twists: string[];
  /** Enrages from this turn instead of `BALANCE.enrage`'s. */
  enrageAt?: number;
  /** Items can't be used. */
  noItems?: boolean;
  /** Statuses at the start: `self` on the monster, else on the hero. */
  starts?: Apply[];
}

/**
 * A tower twist (src/data/tower.ts): one rule on top of a floor's monster, shown before you go in and in battle.
 * Each field is an existing mechanic: an Elite affix, stun immunity, extra resists, a shell, starting statuses,
 * an earlier enrage or no items.
 */
export interface TwistDef {
  id: string;
  name: string;
  text: string;
  /** UI icon (`scripts/ui_icons.py`); the star when missing. */
  icon: string;
  affix?: string;
  unshakable?: boolean;
  /** Every element +`BALANCE.tower.veil.up` resist (at most 100), this one -`down`. */
  veil?: Element;
  shell?: { element: Element; hits: number };
  starts?: Apply[];
  shortFuse?: boolean;
  noItems?: boolean;
}

export interface FloorDef {
  floor: number;
  monsterId: string;
  level: number;
  twists: string[];
  /** Bosses fight as their Heroic version. */
  heroic?: boolean;
}

/** What a 5th or 10th floor's first clear also pays (src/data/tower.ts `MILESTONES`): a one-of-a-kind piece, or Anchor Stones. */
export interface MilestoneDef {
  floor: number;
  /** A named piece (an item id), granted once per hero. */
  itemId?: string;
  /** Anchor Stones. */
  anchors?: number;
}

/** Ten floors that open together after a story quest. */
export interface FlightDef {
  id: string;
  name: string;
  first: number;
  last: number;
  /** Quest whose completion opens it. */
  opensAfter: string;
  /** Marks per floor (x2 on a 5th floor, x3 on a 10th). */
  marks: number;
  /** Where the 10th floor's Sigil piece comes from. */
  lootTable: string;
  sigil: 'dawn' | 'dusk' | 'eclipse';
  /** Battle background of its floors (a hall inside the Spire), then the area's as a fallback. */
  background: ArtRef;
}

/** A row of the tower vendor (src/data/tower.ts); `kind` decides what it sells. */
export interface VendorDef {
  minFloor: number;
  /** `set`: any piece of `set`, rolled like a boss drop. `cache`: a weapon from `lootTable` with a `sigil`. `books`: the Light and Dark family books and Wards of your class. */
  kind: 'set' | 'cache' | 'books';
  set?: string;
  lootTable?: string;
  sigil?: 'dawn' | 'dusk' | 'eclipse';
  /** `books`: these elements' family books and Wards. */
  elements?: Element[];
  marks: number;
  /** Gold on top of the marks; books add their own gold price. */
  gold: number;
}

/**
 * Boss shield, shown as pips on the battle panel: takes `reduction` less damage while up; each landed hit of
 * `element` removes a pip (it takes `hits`). With `reformAt`, it grows back once when HP drops to that share.
 */
export interface MonsterShell {
  name: string;
  element: Element;
  hits: number;
  reduction: number;
  reformAt?: number;
}

/** A boss's second form: new element and resistances (and optionally attacks), announced in battle. */
export interface MonsterPhase {
  /** 0.5 = at half HP. */
  at: number;
  /** Battle log line and banner when it happens. */
  text: string;
  element: Element;
  resists: Resists;
  attacks?: MonsterAttack[];
}

/** What makes a monster an Elite: its affix. */
export interface EliteInfo {
  affix: string;
}

/** Gear drop tiers, rarest first. */
export type LootTier = 'rare' | 'uncommon' | 'common';

/**
 * Gear a group of monsters can drop, split by tier. A kill first rolls the tier (rare, then uncommon, then common,
 * with the odds in `BALANCE.loot`), and only then picks an item from that tier by `weight` (default 1).
 * So adding or removing an item never changes how often a tier drops.
 */
export interface LootTableDef {
  id: string;
  tiers: Record<LootTier, { itemId: string; weight?: number }[]>;
  /** The area's gear set: Elites and bosses here may also drop one of its pieces (`BALANCE.setDrop`). */
  set?: string;
  /** Elites here may drop the family books and Wards of these elements (`BALANCE.bookDrop`). */
  books?: Element[];
}

/** One Elite affix. Lives in elites.ts; every effect shows in the battle UI through `description`. */
export interface EliteAffixDef {
  id: string;
  /** Prefixed to the monster's name: "Frenzied Ash Imp". */
  name: string;
  description: string;
  /** +0.5 = 50% more HP (on top of the Elite HP multiplier). */
  hp?: number;
  /** +0.25 = 25% more damage. */
  damage?: number;
  /** +0.5 = 50% more defense of every type. */
  defense?: number;
  resists?: Resists;
  /** Added to every damaging attack. */
  applies?: Apply[];
}

/** Painted background image key(s); the first one that exists is used. */
export type ArtRef = string | string[];

/** Procedural scenery used when there's no background art. */
export interface Backdrop {
  kind: 'town' | 'forest' | 'marsh' | 'outpost' | 'snow' | 'village' | 'cave';
  /** Darken the whole scene, 0-1. */
  shade?: number;
}

/** Encounter table + battle scenery shared by the rooms of an area. */
export interface ZoneDef {
  id: string;
  name: string;
  recommendedLevel: [number, number];
  background?: ArtRef;
  backdrop: Backdrop;
  encounters: { monsterId: string; weight: number }[];
  /** Guild gather hunts here ask for this item (src/data/guild.ts); any monster of the area drops it while one is on. */
  gather?: string;
}

export type NpcRole =
  | { kind: 'talk' }
  /** `books`: it also sells the family books and Wards of these elements (only the ones your class can read). */
  | { kind: 'shop'; stock: string[]; books?: Element[] }
  | { kind: 'inn' }
  | { kind: 'forge'; recipes: string[] }
  /** The Adventurers' Guild board: hunts and ranks (src/game/Guild.ts). Every clerk shares one board. */
  | { kind: 'guild' }
  /** The tower's Warden: the floor list and the vendor (src/game/Tower.ts). */
  | { kind: 'tower' }
  /** A town's driver: rides you to any other town you've walked into, for a fare (src/game/Travel.ts). */
  | { kind: 'coach' };

/** A system that opens up later in the game (src/data/features.ts). */
export interface FeatureDef {
  id: string;
  name: string;
  /** One or two lines for the "New!" popup. */
  text: string;
  /** Its hover line on the Menu page (Unity): the effect in under about 8 words, from `text`. Enabled ones only. */
  short?: string;
  /** Turning in this quest unlocks it. A feature has this or `unlockedByVisit`. */
  unlockedBy?: string;
  /** Walking into any of these rooms unlocks it (`PlayerData.visited`). */
  unlockedByVisit?: string[];
  /** Switched off for now: never unlocks or gets announced (the code stays for later). */
  disabled?: boolean;
  /** On, but never announced with a "New!" card: it is met by playing, or has an info button where it lives (its `text` is that explainer). */
  quiet?: boolean;
  /** The picture on its "New!" card (Unity): a picture from the game (`art` key), or items drawn as in the bag. */
  picture?: FeaturePicture;
}

/** A "New!" card's picture: `art` (a snapshot of the game or a figure), or `items` (two with a swap arrow between), glowing as a Sigil. */
export interface FeaturePicture {
  art?: string;
  items?: string[];
  sigil?: 'dawn' | 'dusk' | 'eclipse';
}

export interface NpcDef {
  id: string;
  name: string;
  title: string;
  /** Feet position in the room (1280x720 screen). */
  x: number;
  y: number;
  look: Look;
  role: NpcRole;
  /** Only there once this feature is unlocked (src/data/features.ts). */
  feature?: string;
  /** Shown when the dialog opens. Several lines are paged with "Next". */
  dialogue: string[];
}

export interface RoomExit {
  /**
   * left/right: walk off the screen edge. back: a door, gate or cave mouth in the art at `x`; walk up into it.
   * down: a path off the bottom edge at `x` (side rooms); walk down into it.
   */
  side: 'left' | 'right' | 'back' | 'down';
  /** Back and down exits: screen x of the doorway or path. */
  x?: number;
  /** Back exits: draw a gate or cave mouth there, for rooms whose art doesn't show one (yet). */
  frame?: 'gate' | 'cave';
  to: string;
  /** Shown on the arrow at the screen edge. */
  label: string;
  /** Exit stays blocked until this quest is accepted (or done). */
  requiresQuest?: string;
  /** Exit isn't there at all (not drawn, not on the map) until this system opens, e.g. the Spire's door. */
  requiresFeature?: string;
  /** Exit stays blocked until the room's boss is beaten: a gate guard (no quest) gone, or a story boss killed once. */
  guarded?: boolean;
  /** What blocks it until then. Default thorns. */
  blocker?: Blocker;
}

export type Blocker = 'thorns' | 'barricade' | 'reeds' | 'snowdrift';

export type Ambient = 'dust' | 'leaves' | 'fireflies' | 'rain' | 'mist' | 'snow' | 'embers';

/** One paper part of a room built from parts (`RoomDef.scene`). Positions in design px. */
export interface ScenePart {
  art: string;
  /** Its middle. Default the middle of the screen. */
  x?: number;
  /** Its bottom edge. */
  y: number;
  /** Width on screen; the height follows the picture. Default the art's own size. */
  w?: number;
  /** Height on screen, stretching the picture (for ground strips). Default: follows the width. */
  h?: number;
  /**
   * How far away it is: 1 = the ground the hero walks on (never slides), 0 = the sky (slides most, the way he walks),
   * above 1 = in front of him (slides the other way).
   */
  depth: number;
  /** Drawn in front of the hero and monsters. */
  front?: boolean;
  flip?: boolean;
  /**
   * Moves by itself: `spin` turns around its middle, `sway` rocks from its foot, `drift` floats sideways and comes back
   * round, `breathe` swells and settles slowly from its foot.
   */
  move?: 'spin' | 'sway' | 'drift' | 'breathe';
  /** Degrees a second (spin, minus = the other way), degrees of rock (sway), px a second (drift), % of swell (breathe). */
  speed?: number;
  /** Multiplies the picture's colours (0xffffff = as drawn), so one kit's pieces darken for dusk rooms. */
  tint?: number;
}

/** One walkable screen. Walk off a side with an exit to enter the next room. */
export interface RoomDef {
  id: string;
  name: string;
  background?: ArtRef;
  backdrop: Backdrop;
  /** Feet can move between these y values (the ground strip). */
  walk: [number, number];
  /** Design px across (default one screen, 1280). A wider room scrolls: the view follows the hero (Unity only). */
  width?: number;
  exits: RoomExit[];
  npcs: NpcDef[];
  ambient?: Ambient[];
  /**
   * The room built from paper parts instead of one `background` picture (`scene_*` art, scripts/room_parts.py), back
   * to front. The parts slide a little as the hero walks (parallax) and some move by themselves.
   */
  scene?: ScenePart[];
  /**
   * The room's light on everyone standing in it (hero, monsters, townsfolk), as a colour multiplied onto their
   * pictures: near white for daylight, darker and coloured at dusk or in caves. Battles in the room use it too.
   */
  light?: number;
  /** Monsters roaming here come from this zone; battles use its scenery (or the room's `scene`, when it has one). */
  zoneId?: string;
  monsterCount?: number;
  /**
   * Side rooms: a real chest (never a mimic) always stands here when the room first fills each play session; refills roll
   * as usual. Needs the chests feature. `book`: a skill whose book that first chest also holds, until you know or hold it.
   * `prize`: a one-of-a-kind piece (an item id) the chest holds, once per hero (`PlayerData.prizes`, src/game/Prizes.ts).
   */
  chest?: { x: number; y: number; book?: string; prize?: string };
  /**
   * A boss standing in the room. With `questId`: there from the start (killing it counts for that quest, taken or
   * not), and it stays after for rematches (less XP and gold); `guarded` exits open once it has been killed. Without: a gate guard, there from the start and gone for good once beaten
   * (`PlayerData.guardsBeaten`); exits marked `guarded` stay shut while it stands. `byClass`: a different monster per class.
   */
  boss?: { monsterId: string; byClass?: Partial<Record<ClassId, string>>; x: number; y: number; questId?: string; intro?: string };
  /** Where you wake up after losing a battle here. Default: the Brindlemoor inn. */
  wakeAt?: { roomId: string; x: number; y: number };
  /** A town: entering it makes it the Recall Scroll's destination, and a scroll lands you at this spot. */
  town?: { x: number; y: number };
  /** Hand-placed spot on its area's map (src/data/map.ts): grid columns and rows, x to the right, y down. */
  map: { area: string; x: number; y: number };
  /** Rest here once per visit: full HP and MP. */
  campfire?: { x: number; y: number };
  /** Things to look at: walk up and press E. */
  inspect?: InspectDef[];
  /** Shown once, the first time you enter (quiet rooms build up to what's ahead). Always shown, even with story text off. */
  firstVisit?: { lines: string[]; /** The camera drifts toward this x while the lines show. */ panTo?: number };
}

/** Something in a room to look at: a note, a sign, claw marks. */
export interface InspectDef {
  id: string;
  /** Short name over it, e.g. "Torn note". */
  label: string;
  x: number;
  y: number;
  /**
   * How it's drawn: a shape (note, sign, marks, bones, prints), or `spot` when the thing is already in the room's
   * picture (nothing drawn, only its glint and name).
   */
  look: 'note' | 'sign' | 'marks' | 'bones' | 'prints' | 'spot';
  /** For a `spot`: how far above x/y (where you stand to look) the thing is in the picture; its glint and name go there. */
  rise?: number;
  lines: string[];
}

/** One map page: a chapter's rooms (src/data/map.ts). */
export interface MapAreaDef {
  id: string;
  name: string;
}

/** Adventurers' Guild ranks, lowest first (`BALANCE.guild.ranks`). */
export type RankId = 'F' | 'E' | 'D' | 'C' | 'B' | 'A' | 'S';

/**
 * kill: defeat `count` of `monsterId`, or of any Elite with `elite` (both: Elites of that monster).
 * collect: have `count` of `itemId` (a potion or material) when you talk to the giver; they are taken on turn-in.
 */
export type QuestObjective =
  | { kind: 'kill'; monsterId?: string; elite?: boolean; count: number }
  | { kind: 'collect'; itemId: string; count: number };

export interface QuestDef {
  id: string;
  name: string;
  /** NPC id who offers and accepts the quest. */
  giver: string;
  /** Quest that must be completed first. */
  requires?: string;
  /** Adventurers' Guild rank needed before it is offered (src/game/Guild.ts). */
  requiresRank?: RankId;
  objective: QuestObjective;
  /** Short tracker text, e.g. "Mosslings defeated". */
  goal: string;
  offer: string[];
  /** Said when you talk to the giver before finishing. */
  reminder: string;
  complete: string[];
  /** `classBooks`: a skill (id) whose book this class gets, on top of `classItems`. */
  rewards: { xp: number; gold: number; items?: string[]; classItems?: Partial<Record<ClassId, string>>; classBooks?: Partial<Record<ClassId, string>> };
  /** Last quest of a chapter: shows the chapter-complete banner. */
  endsChapter?: string;
  /** Get ready first: the hero is pointed at a seller until they carry this many (the tracker line and the seller's marker; it counts itself done, nothing is saved). */
  prep?: QuestPrep;
}

/** `QuestDef.prep`: stock up on `count` of an item, sold by an NPC. */
export interface QuestPrep {
  itemId: string;
  count: number;
  /** The NPC who sells it (their name and room are the pointer). */
  npcId: string;
}
