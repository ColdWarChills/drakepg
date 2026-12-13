import { BALANCE } from '../config';
import { db } from '../data/db';
import { START } from '../data/world';
import { CLASSES } from '../data/classes';
import {
  accessoryValue,
  ALL_SLOTS,
  fitsSlot,
  gearDef,
  hands,
  isGearDef,
  lineBonus,
  modTotal,
  modValue,
  rollBonus,
  rolledDamage,
  rolledDefense,
  rolledProcChance,
  sellValue,
  slotsFor,
  twoHanded,
  wornSlots,
  type Gear,
  type GearDef,
  type GearTraits,
  type ItemGrant,
  type SigilTier,
} from './Items';
import type { GuildState } from './Guild';
import { scaleBoon } from './Perks';
import { setBonusTotals, type SetBonusTotals } from './Sets';
import { emptyBank, type BankState } from './Bank';
import { emptyTower, type TowerState } from './Tower';
import type {
  ArmorDef,
  BoonDef,
  ClassDef,
  ClassId,
  ConsumableDef,
  DamageType,
  Element,
  EquipSlot,
  Look,
  Resists,
  SkillDef,
  StatKey,
  Stats,
  WeaponDef,
} from '../data/types';

export const STAT_KEYS: StatKey[] = ['str', 'int', 'dex', 'end'];

/** Melee scales with STR, pierce with DEX, magic with INT. */
export function statFor(stats: Stats, type: DamageType): number {
  return type === 'magic' ? stats.int : type === 'pierce' ? stats.dex : stats.str;
}

/** The stat a damage type's hits add (the other side of `statFor`). */
export function damageStat(type: DamageType): StatKey {
  return type === 'magic' ? 'int' : type === 'pierce' ? 'dex' : 'str';
}

/** One thing a stat does for the hero (`Player.statUses`); `count` = how many known skills, for `skills`. */
export interface StatUse {
  tag: 'damage' | 'skills' | 'heals' | 'mp' | 'hit' | 'crit' | 'dodge' | 'hp';
  count?: number;
}

export const STAT_LABELS: Record<StatKey, string> = {
  str: 'STR',
  int: 'INT',
  dex: 'DEX',
  end: 'END',
};

export interface Location {
  roomId: string;
  x: number;
  y: number;
}

/** Progress on a quest. No entry = not started. */
export interface QuestState {
  status: 'active' | 'done';
  count: number;
}

/** A stack of consumables in the bag. */
export interface InventoryEntry {
  itemId: string;
  qty: number;
}

/** Everything that gets saved. Keep it plain JSON. */
export interface PlayerData {
  name: string;
  level: number;
  xp: number;
  gold: number;
  baseStats: Stats;
  hp: number;
  mp: number;
  /** Equipped gear. Changed from item ids to rolled gear in save version 4; 8 slots since version 11, plus the spare weapon since 13. */
  equipment: Record<EquipSlot, Gear | null>;
  /** Consumable stacks. */
  inventory: InventoryEntry[];
  /** Unequipped weapons and armor, each with its own rolls. Added in save version 4. */
  gear: Gear[];
  /** Counter for gear uids. */
  nextUid: number;
  /** Where the player stands. Added in save version 2. */
  location: Location;
  /** Added in save version 3. */
  classId: ClassId;
  /** Unspent points from leveling up. */
  statPoints: number;
  quests: Record<string, QuestState>;
  /** Bad-luck protection: kills since the last Rare, per loot table id. Added in save version 7. */
  lootPity: Record<string, number>;
  /** Boss grit: losses to each boss (monster id) since last beating it. Added in save version 8. */
  bossGrit: Record<string, number>;
  /** Announced unlocks and skills ('feature:<id>', 'skill:<id>'). Added in save version 9. */
  seen: string[];
  /** Skills learned but not used yet: tagged NEW in battle. */
  freshSkills: string[];
  /** Skill ids carried into battle, at most `BALANCE.skillSlots`. Added in save version 10. */
  loadout: string[];
  /** Rooms you've been to (the map). Added in save version 12. */
  visited: string[];
  /** The last town you walked into: where a Recall Scroll takes you. Null before the first town. Added in save version 12. */
  lastTown: string | null;
  /** Rooms whose gate guard (a room boss without a quest) is beaten for good. Added in save version 14. */
  guardsBeaten: string[];
  /** Adventurers' Guild rank, rank points, board and taken hunts (src/game/Guild.ts). Added in save version 15. */
  guild: GuildState;
  /**
   * Skills learned from books, in the order read (src/game/Books.ts). Added in save version 16. Since version 23 the
   * level skills above level 1 are here too (their books are handed over one at a time).
   */
  learned: string[];
  /** Elite kills without a book drop, per loot table (`BALANCE.books.drop`). Added in save version 16. */
  bookPity: Record<string, number>;
  /** The tower: highest floor cleared and marks (src/game/Tower.ts). Added in save version 17. */
  tower: TowerState;
  /** The Bank: rows bought, stored gear and stacks (src/game/Bank.ts). Added in save version 21. */
  bank: BankState;
  /** The perks picked at level-ups, at most one per pair of the class (src/game/Perks.ts). Added in save version 22. */
  perks: string[];
  /** One-time finds already taken (nothing uses them yet). Added in save version 22. */
  prizes: string[];
  /**
   * Won fights still needed before the next level skill's book is handed over (`BALANCE.books.levelWait` after one is
   * read; 0 = none). Added in save version 23.
   */
  bookWait: number;
}

/** A level skill's book (above level 1, src/data/items.ts): handed over by level, read on the spot or later, never sold. */
export function isLevelBook(itemId: string): boolean {
  return CLASSES.some((c) => c.skills.some((s) => s.level > 1 && `book_${s.skillId}` === itemId));
}

export interface Rewards {
  xp: number;
  gold: number;
  items: ItemGrant[];
}

export type BuyResult = 'ok' | 'gold' | 'full';

/** XP needed to go from `level` to `level + 1`. */
export function xpToNext(level: number): number {
  return Math.floor(50 * Math.pow(level, 1.5));
}

const UNARMED: [number, number] = [2, 4];

/** Every slot empty. */
export function emptyEquipment(): Record<EquipSlot, Gear | null> {
  return Object.fromEntries(ALL_SLOTS.map((s) => [s, null])) as Record<EquipSlot, Gear | null>;
}

export class Player {
  constructor(public data: PlayerData) {}

  static createNew(name = 'Hero', classId: ClassId = 'warrior'): Player {
    const cls = db.class(classId);
    const player = new Player({
      name,
      level: 1,
      xp: 0,
      gold: 30,
      baseStats: { ...cls.stats },
      hp: 1,
      mp: 1,
      equipment: emptyEquipment(),
      inventory: [
        { itemId: 'health_potion', qty: 2 },
        { itemId: 'mana_potion', qty: 1 },
        { itemId: 'recall_scroll', qty: BALANCE.startingRecallScrolls },
      ],
      gear: [],
      nextUid: 1,
      location: { ...START },
      classId,
      statPoints: 0,
      quests: {},
      lootPity: {},
      bossGrit: {},
      seen: [],
      freshSkills: [],
      loadout: [],
      visited: [],
      lastTown: null,
      guardsBeaten: [],
      guild: { rank: 0, points: 0, board: [], hunts: [], done: 0 },
      learned: [],
      bookPity: {},
      tower: emptyTower(),
      bank: emptyBank(),
      perks: [],
      prizes: [],
      bookWait: 0,
    });
    player.data.loadout = player.defaultLoadout();
    player.data.equipment.weapon = player.makeGear(cls.weapon);
    // No armor yet: it drops on the prologue road (or Tobin sells it in town).
    player.restoreFull();
    return player;
  }

  get name() {
    return this.data.name;
  }
  get classDef(): ClassDef {
    return db.class(this.data.classId);
  }
  get level() {
    return this.data.level;
  }
  get hp() {
    return this.data.hp;
  }
  get mp() {
    return this.data.mp;
  }
  get gold() {
    return this.data.gold;
  }

  /** The weapon that strikes: the main hand's, or the off hand's when the main hand is empty (`hands` in Items.ts). */
  get weapon(): WeaponDef | null {
    const g = this.data.equipment[this.handSlot];
    return g ? (gearDef(g) as WeaponDef) : null;
  }

  /** The slot of the weapon that strikes. */
  get handSlot(): EquipSlot {
    return hands(this.data.equipment).main;
  }

  /** A second one-handed weapon fighting along in the off hand (not one that waits beside a two-handed weapon). */
  get offhandWeapon(): WeaponDef | null {
    const e = this.data.equipment;
    return hands(e).off && e.offhand ? (gearDef(e.offhand) as WeaponDef) : null;
  }

  /** The off-hand piece waits unused: the main weapon needs both hands. */
  get offhandIdle(): boolean {
    return hands(this.data.equipment).idle;
  }

  /** The second weapon, carried for a swap (its stats don't count until it's in hand). */
  get spareWeapon(): WeaponDef | null {
    const g = this.data.equipment.spare;
    return g ? (gearDef(g) as WeaponDef) : null;
  }

  /** Attack range with the spare weapon in hand (its stats and lines counted, like after a swap). For UI and the sim. */
  get spareAttackRange(): [number, number] | null {
    return this.data.equipment.spare ? this.withSpareInHand(() => this.attackRange) : null;
  }

  /** Run `fn` as if the weapons were swapped, then swap back. Nothing else changes. */
  private withSpareInHand<T>(fn: () => T): T {
    const e = this.data.equipment;
    [e.weapon, e.spare] = [e.spare, e.weapon];
    try {
      return fn();
    } finally {
      [e.weapon, e.spare] = [e.spare, e.weapon];
    }
  }

  /** Put the spare weapon in hand and carry the old one as the spare (either may be empty). False with neither. */
  swapWeapons(): boolean {
    const e = this.data.equipment;
    if (!e.spare && !e.weapon) return false;
    [e.weapon, e.spare] = [e.spare, e.weapon];
    this.clampVitals();
    return true;
  }

  /** Change hands: the main-hand weapon to the off hand and the other one back. False when one of them needs both hands. */
  swapHands(): boolean {
    const e = this.data.equipment;
    if (!e.weapon && !e.offhand) return false;
    if (e.weapon && twoHanded(gearDef(e.weapon) as WeaponDef)) return false;
    [e.weapon, e.offhand] = [e.offhand, e.weapon];
    this.clampVitals();
    return true;
  }

  /** Sigil of the equipped weapon, for the glow in the hero's hands. */
  get weaponSigil(): SigilTier | undefined {
    return this.data.equipment[this.handSlot]?.sigil;
  }

  /** Body armor: it decides the hero's outfit. */
  get bodyArmor(): ArmorDef | null {
    const g = this.data.equipment.body;
    return g ? (gearDef(g) as ArmorDef) : null;
  }

  /**
   * How the hero is drawn: the class look, dressed in the armor's outfit when that art exists. The outfit is named after
   * the bare art (`char_hero_bare` -> `char_hero_<armor id>`). Missing art falls back to the class's own pictures, so
   * armors without art just keep the default look.
   */
  get look(): Look {
    const cls = this.classDef.look;
    const armor = this.bodyArmor;
    if (!armor) return cls;
    const classBare = cls.bare === undefined ? [] : Array.isArray(cls.bare) ? cls.bare : [cls.bare];
    const base = classBare[0]?.art.replace(/_bare$/, '') ?? `char_${this.data.classId}`;
    const art = `${base}_${armor.id}`;
    const hands = armor.hands?.[this.data.classId] ?? classBare[0]?.hands;
    const classArt = cls.art === undefined ? [] : Array.isArray(cls.art) ? cls.art : [cls.art];
    const poses = classBare[0]?.poses;
    const outfit = hands ? [{ art, hands, ...(poses ? { poses } : {}) }] : [];
    return { ...cls, art: [art, ...classArt], bare: [...outfit, ...classBare] };
  }

  private traitsOf(slot: EquipSlot): GearTraits {
    return this.data.equipment[slot] ?? { rolls: {} };
  }

  /** The gear that counts: every worn slot, without an off-hand piece that waits beside a two-handed weapon. */
  private get worn(): (Gear | null)[] {
    return wornSlots(this.data.equipment).map((s) => this.data.equipment[s]);
  }

  /** Every worn piece with its item (never the spare slot or the bag). */
  get wornPieces(): { def: GearDef; gear: Gear }[] {
    return this.worn.filter((g): g is Gear => !!g).map((gear) => ({ def: gearDef(gear), gear }));
  }

  /** What the active set bonuses add up to (src/game/Sets.ts). */
  get setBonus(): SetBonusTotals {
    return setBonusTotals(this.data.equipment);
  }

  /** Base stats plus equipment bonuses (item stats, accessories, stat mods and set bonuses). */
  get stats(): Stats {
    const total = { ...this.data.baseStats };
    const set = this.setBonus;
    for (const { def, gear } of this.wornPieces) {
      if (!def.stats) continue;
      for (const key of STAT_KEYS) {
        const v = def.stats[key] ?? 0;
        total[key] += def.type === 'accessory' ? accessoryValue(v, gear) : v;
      }
    }
    for (const key of STAT_KEYS) total[key] += modTotal(this.worn, key) + (set.stats[key] ?? 0);
    return total;
  }

  /** Flat HP or MP from accessories. */
  private accessoryTotal(key: 'hp' | 'mp'): number {
    let total = 0;
    for (const { def, gear } of this.wornPieces) if (def.type === 'accessory' && def[key]) total += accessoryValue(def[key]!, gear);
    return total;
  }

  get maxHp(): number {
    let pct = this.setBonus.hpPct / 100;
    for (const { def, gear } of this.wornPieces) if (def.type === 'armor') pct += lineBonus(def, 'hp', gear.rolls);
    const base = (40 + this.level * 10 + this.stats.end * 4) * (1 + pct);
    const value = Math.round(base) + modTotal(this.worn, 'hp') + this.accessoryTotal('hp');
    // Perks come last: a percent of everything, skipped (not multiplied by 1) without one.
    const perk = this.boonTotal('hpPct');
    return perk > 0 ? Math.round(value * (1 + perk)) : value;
  }

  get maxMp(): number {
    return 12 + this.level * 3 + this.stats.int * 2 + modTotal(this.worn, 'mp') + this.accessoryTotal('mp');
  }

  /** Every armor piece's defense, raised by set bonuses. */
  defenseFor(type: DamageType): number {
    let total = 0;
    for (const { def, gear } of this.wornPieces) if (def.type === 'armor') total += rolledDefense(def, gear, type);
    return Math.round(total * (1 + this.setBonus.defensePct / 100));
  }

  /** Elemental resistances from armor, accessories, resist mods and set bonuses (before buffs and the cap, which Battle applies). */
  get resists(): Resists {
    const out: Resists = {};
    const add = (r: Resists | undefined, scale = (v: number) => v) => {
      for (const [k, v] of Object.entries(r ?? {}) as [keyof Resists, number][]) out[k] = (out[k] ?? 0) + scale(v);
    };
    for (const { def, gear } of this.wornPieces) {
      if (def.type === 'armor') add(def.resists);
      if (def.type === 'accessory') add(def.resists, (v) => accessoryValue(v, gear));
      for (const m of gear.mods ?? []) if (m.key === 'resist' && m.element) out[m.element] = (out[m.element] ?? 0) + modValue(m);
    }
    add(this.setBonus.resists);
    return out;
  }

  /**
   * Extra damage on a target that carries `status`, as a fraction: every worn ring or necklace with that `payoff`, its
   * whole percent at its Power roll and Sigil (`accessoryValue`). Two add up. The spare slot and the bag don't count.
   */
  gearPayoff(status: string): number {
    let total = 0;
    for (const { def, gear } of this.wornPieces) {
      if (def.type === 'accessory' && def.payoff?.status === status) total += accessoryValue(def.payoff.bonus * 100, gear) / 100;
    }
    return total;
  }

  /**
   * Every boon the hero has: the picked perks, then those of every worn ring and necklace (never the spare slot or the
   * bag), the percent ones at the piece's Power roll and Sigil (`scaleBoon`). The only place they are listed.
   */
  private get boons(): BoonDef[] {
    const list = this.data.perks.map((id) => db.perk(id).boon);
    for (const { def, gear } of this.wornPieces) if (def.type === 'accessory') for (const b of def.boons ?? []) list.push(scaleBoon(b, gear));
    return list;
  }

  /** The sum of the hero's boons of one kind (those with a `status` only for that status, or 'any': every status). */
  private boonTotal(kind: BoonDef['kind'], status?: string): number {
    let total = 0;
    for (const b of this.boons) {
      if (b.kind !== kind || (status !== undefined && 'status' in b && b.status !== status && b.status !== 'any')) continue;
      switch (b.kind) {
        case 'payoff':
        case 'dot':
        case 'opener':
        case 'heal':
          total += b.bonus;
          break;
        case 'applyChance':
        case 'statusTurns':
        case 'crit':
          total += b.add;
          break;
        case 'comboMp':
          total += b.mp;
          break;
        case 'hpPct':
          total += b.pct;
          break;
      }
    }
    return total;
  }

  /** Extra damage on a target that carries `status`, from perks, as a fraction. Not part of `gearPayoff` (the UI names rings apart). */
  perkPayoff(status: string): number {
    return this.boonTotal('payoff', status);
  }

  /** Added to the odds of the hero's rolls to put `status` on the enemy (0.25 = 25 points). */
  applyBonus(status: string): number {
    return this.boonTotal('applyChance', status);
  }

  /** Turns added to `status` when the hero puts it on the enemy. */
  turnsBonus(status: string): number {
    return this.boonTotal('statusTurns', status);
  }

  /** Extra on the ticks of damage-over-time statuses the hero puts on the enemy, as a fraction. */
  get dotBonus(): number {
    return this.boonTotal('dot');
  }

  /** MP a skill gives back when its own payoff fires. */
  get comboMp(): number {
    return this.boonTotal('comboMp');
  }

  /** Extra on the hero's first landed hit of a fight, as a fraction. */
  get opener(): number {
    return this.boonTotal('opener');
  }

  /** Extra healing of the hero's skills and Regen, as a fraction. */
  get healBonus(): number {
    return this.boonTotal('heal');
  }

  /** Extra damage dealt from set bonuses, as a fraction. Battle multiplies the hero's hits by 1 + this. */
  get damageBonus(): number {
    return this.setBonus.damagePct / 100;
  }

  get weaponDamageType(): DamageType {
    return this.weapon?.damageType ?? 'melee';
  }

  /** Undefined = neutral. */
  get weaponElement(): Element | undefined {
    return this.weapon?.element;
  }

  /**
   * The hands' damage: the striking weapon's, raised by `BALANCE.hands.twoHandedDamage` when it needs both hands, plus
   * `BALANCE.hands.offhandDamage` of a second weapon in the off hand.
   */
  get weaponDamage(): [number, number] {
    const weapon = this.weapon;
    if (!weapon) return UNARMED;
    const [min, max] = rolledDamage(weapon, this.traitsOf(this.handSlot));
    const both = twoHanded(weapon) ? BALANCE.hands.twoHandedDamage : 1;
    const off = this.offhandWeapon;
    const [offMin, offMax] = off ? rolledDamage(off, this.traitsOf('offhand')) : [0, 0];
    const share = BALANCE.hands.offhandDamage;
    return [Math.round(min * both + offMin * share), Math.round(max * both + offMax * share)];
  }

  /** Chance the weapon special triggers on a landed Attack (0 without one). The off hand's special is not used. */
  get procChance(): number {
    const weapon = this.weapon;
    return weapon ? rolledProcChance(weapon, this.traitsOf(this.handSlot)) : 0;
  }

  /** Crit chance added by the weapon's Crit line, crit mods, accessories, set bonuses and perks. */
  get critBonus(): number {
    let accessories = 0;
    for (const { def, gear } of this.wornPieces) if (def.type === 'accessory' && def.crit) accessories += accessoryValue(def.crit, gear, 1);
    return rollBonus('crit', this.traitsOf(this.handSlot).rolls) + (modTotal(this.worn, 'crit') + accessories + this.setBonus.crit) / 100 + this.boonTotal('crit');
  }

  /** Crit chance before battle buffs. For UI; Battle works it out the same way. */
  get critChance(): number {
    return BALANCE.baseCritChance + this.stats.dex * BALANCE.critPerDex + this.critBonus;
  }

  statFor(type: DamageType): number {
    return statFor(this.stats, type);
  }

  /** Damage range of a basic attack, before enemy defense. For UI. */
  get attackRange(): [number, number] {
    const bonus = Math.floor(this.statFor(this.weaponDamageType) * BALANCE.statDamageScale);
    const [min, max] = this.weaponDamage;
    return [min + bonus, max + bonus];
  }

  get xp() {
    return this.data.xp;
  }

  get xpNeeded(): number {
    return xpToNext(this.level);
  }

  /**
   * The class's level 1 skill, then skills learned from books in the order read. Every other level skill comes as a
   * book once its level is reached (`ClassDef.skills`, src/game/Books.ts `handOverLevelBook`).
   */
  get knownSkills(): SkillDef[] {
    const first = this.firstSkills;
    return [...first, ...this.data.learned.filter((id) => !first.includes(id))].map((id) => db.skill(id));
  }

  knowsSkill(skillId: string): boolean {
    return this.data.learned.includes(skillId) || this.firstSkills.includes(skillId);
  }

  /** The skills every hero of the class starts with (level 1 in `ClassDef.skills`). */
  private get firstSkills(): string[] {
    return this.classDef.skills.filter((s) => s.level <= 1).map((s) => s.skillId);
  }

  /** Known skills carried into battle, in loadout order. */
  get carriedSkills(): SkillDef[] {
    const known = new Set(this.knownSkills.map((s) => s.id));
    return this.data.loadout.filter((id) => known.has(id)).map((id) => db.skill(id));
  }

  isCarried(skillId: string): boolean {
    return this.data.loadout.includes(skillId);
  }

  /** A sensible pick: the class's first heal plus its newest other skills, up to the slot count. */
  defaultLoadout(): string[] {
    const known = this.knownSkills;
    const heal = known.find((s) => s.kind === 'heal');
    const rest = known.filter((s) => s !== heal).reverse();
    const picked = new Set([...(heal ? [heal] : []), ...rest].slice(0, BALANCE.skillSlots).map((s) => s.id));
    // Keep the class's own order (the order they were learned) for the battle menu.
    return known.filter((s) => picked.has(s.id)).map((s) => s.id);
  }

  /** Carry or put away a known skill. 'full' if every slot is taken. */
  toggleCarry(skillId: string): 'added' | 'removed' | 'full' | 'unknown' {
    if (!this.knowsSkill(skillId)) return 'unknown';
    const list = this.data.loadout;
    if (list.includes(skillId)) {
      list.splice(list.indexOf(skillId), 1);
      return 'removed';
    }
    if (list.length >= BALANCE.skillSlots) return 'full';
    list.push(skillId);
    return 'added';
  }

  /** A newly learned skill goes into a free slot, if there is one. */
  carryNew(skillId: string): boolean {
    if (this.isCarried(skillId) || this.data.loadout.length >= BALANCE.skillSlots) return this.isCarried(skillId);
    this.data.loadout.push(skillId);
    return true;
  }

  /**
   * Level skills whose level was reached after `fromLevel`, up to the current level. Since save v23 a level brings the
   * skill's book, not the skill (src/game/Books.ts), so screens no longer announce these as learned.
   */
  skillsLearnedSince(fromLevel: number): SkillDef[] {
    return this.classDef.skills
      .filter((s) => s.level > fromLevel && s.level <= this.level)
      .map((s) => db.skill(s.skillId));
  }

  /** Spend one free point. Returns false if there are none. */
  spendStatPoint(stat: StatKey): boolean {
    if (this.data.statPoints <= 0) return false;
    this.data.statPoints -= 1;
    this.data.baseStats[stat] += 1;
    // Current HP/MP grow along with the max they just raised.
    if (stat === 'end') this.data.hp += 4;
    if (stat === 'int') this.data.mp += 2;
    this.clampVitals();
    return true;
  }

  /** A stat with no placed points: the class's start plus its growth for every level up. Placed points sit on top. */
  statFloor(stat: StatKey): number {
    const cls = this.classDef;
    return cls.stats[stat] + (cls.growth[stat] ?? 0) * (this.level - 1);
  }

  /** Points the hero has placed in a stat (worked out from the floor, so the save needs no record of them). */
  placedPoints(stat: StatKey): number {
    return Math.max(0, this.data.baseStats[stat] - this.statFloor(stat));
  }

  get placedTotal(): number {
    return STAT_KEYS.reduce((sum, k) => sum + this.placedPoints(k), 0);
  }

  /** Take `count` placed points out of a stat: the HP and MP they added go too (HP not under 1, MP not under 0). */
  private takeBack(stat: StatKey, count: number): void {
    this.data.baseStats[stat] -= count;
    this.data.statPoints += count;
    if (stat === 'end') this.data.hp = Math.max(Math.min(this.data.hp, 1), this.data.hp - 4 * count);
    if (stat === 'int') this.data.mp = Math.max(0, this.data.mp - 2 * count);
  }

  /** The exact inverse of `spendStatPoint` (the level-up card's free Undo). False when no point is placed in that stat. */
  refundStatPoint(stat: StatKey): boolean {
    if (this.placedPoints(stat) < 1) return false;
    this.takeBack(stat, 1);
    this.clampVitals();
    return true;
  }

  /** Gold to take back every placed point: `BALANCE.statReset.goldPerLevelSq` x level x level. */
  get statResetPrice(): number {
    return BALANCE.statReset.goldPerLevelSq * this.level * this.level;
  }

  /** Every placed point back as a point to place, for `statResetPrice` gold. False with nothing placed or too little gold. */
  resetStatPoints(): boolean {
    const price = this.statResetPrice;
    if (this.placedTotal <= 0 || this.data.gold < price) return false;
    this.data.gold -= price;
    for (const k of STAT_KEYS) this.takeBack(k, Math.floor(this.placedPoints(k)));
    this.clampVitals();
    return true;
  }

  /**
   * What a stat does for this hero right now, from the rules: STR, INT and DEX add to hits of their damage type (melee,
   * magic, pierce) - `damage` when the weapon's type is it (Attack, weapon skills, procs, their poisons), else `skills`
   * with how many known damage skills hit with it. INT adds to heal skills (`heals`, when one is known) and max MP; DEX
   * to hit chance, crit and dodge (every hit, both ways); END to max HP. Empty: placing a point there changes nothing.
   */
  statUses(stat: StatKey): StatUse[] {
    const uses: StatUse[] = [];
    if (stat !== 'end') {
      if (damageStat(this.weaponDamageType) === stat) uses.push({ tag: 'damage' });
      else {
        const typeOf = (s: SkillDef) => (!s.damageType || s.damageType === 'weapon' ? this.weaponDamageType : s.damageType);
        const skills = this.knownSkills.filter((s) => s.kind === 'damage' && damageStat(typeOf(s)) === stat);
        if (skills.length > 0) uses.push({ tag: 'skills', count: skills.length });
      }
    }
    if (stat === 'int') {
      if (this.knownSkills.some((s) => s.kind === 'heal')) uses.push({ tag: 'heals' });
      uses.push({ tag: 'mp' });
    }
    if (stat === 'dex') uses.push({ tag: 'hit' }, { tag: 'crit' }, { tag: 'dodge' });
    if (stat === 'end') uses.push({ tag: 'hp' });
    return uses;
  }

  get isDead(): boolean {
    return this.data.hp <= 0;
  }

  restoreFull(): void {
    this.data.hp = this.maxHp;
    this.data.mp = this.maxMp;
  }

  /** Keep HP/MP inside bounds after gear or level changes. */
  clampVitals(): void {
    this.data.hp = Math.min(Math.max(0, this.data.hp), this.maxHp);
    this.data.mp = Math.min(Math.max(0, this.data.mp), this.maxMp);
  }

  takeDamage(amount: number): void {
    this.data.hp = Math.max(0, this.data.hp - amount);
  }

  heal(amount: number): number {
    const before = this.data.hp;
    this.data.hp = Math.min(this.maxHp, this.data.hp + amount);
    return this.data.hp - before;
  }

  restoreMp(amount: number): number {
    const before = this.data.mp;
    this.data.mp = Math.min(this.maxMp, this.data.mp + amount);
    return this.data.mp - before;
  }

  spendMp(amount: number): boolean {
    if (this.data.mp < amount) return false;
    this.data.mp -= amount;
    return true;
  }

  // --- Progression ---

  /** Returns the number of levels gained. */
  addXp(amount: number): number {
    let gained = 0;
    this.data.xp += amount;
    while (this.level < BALANCE.maxLevel && this.data.xp >= this.xpNeeded) {
      this.data.xp -= this.xpNeeded;
      this.data.level += 1;
      const growth = this.classDef.growth;
      for (const key of STAT_KEYS) this.data.baseStats[key] += growth[key] ?? 0;
      this.data.statPoints += BALANCE.statPointsPerLevel;
      gained += 1;
    }
    if (this.level >= BALANCE.maxLevel) this.data.xp = 0;
    if (gained > 0) this.restoreFull();
    return gained;
  }

  /**
   * Gold, XP and items. Items that don't fit in the bag are returned in `lost`;
   * `force` lets them overflow the bag instead (quest rewards are never lost).
   */
  grantRewards(rewards: Rewards, force = false): { levels: number; lost: ItemGrant[] } {
    this.data.gold += rewards.gold;
    const lost = rewards.items.filter((grant) => !this.receive(grant, force));
    return { levels: this.addXp(rewards.xp), lost };
  }

  // --- Inventory ---

  /** Bag slots in use: one per gear piece and one per consumable stack. */
  /** Materials ride in a pouch and take no bag slots. */
  get usedSlots(): number {
    return this.data.gear.length + this.data.inventory.filter((e) => db.item(e.itemId).type !== 'material').length;
  }

  get freeSlots(): number {
    return Math.max(0, BALANCE.bagSlots - this.usedSlots);
  }

  /** A new gear instance (not yet placed anywhere). */
  makeGear(itemId: string, traits: Partial<GearTraits> = {}, isNew = false): Gear {
    const gear: Gear = { uid: `g${this.data.nextUid++}`, itemId, rolls: { ...traits.rolls } };
    if (traits.sigil) gear.sigil = traits.sigil;
    if (traits.mods?.length) gear.mods = traits.mods.map((m) => ({ ...m }));
    if (isNew) gear.isNew = true;
    // Sigils are rare enough that selling one by accident would hurt.
    if (isNew && gear.sigil) gear.locked = true;
    return gear;
  }

  /** Put an item in the bag. False if it doesn't fit (unless forced). */
  receive(grant: ItemGrant, force = false): boolean {
    const def = db.item(grant.itemId);
    const stacks = def.type === 'material' || (!isGearDef(def) && this.data.inventory.some((e) => e.itemId === grant.itemId));
    if (!stacks && !force && this.freeSlots === 0) return false;
    if (isGearDef(def)) this.data.gear.push(this.makeGear(grant.itemId, grant, true));
    else this.addItem(grant.itemId);
    return true;
  }

  /** Consumables in the bag plus gear owned (bag and equipped). */
  countItem(itemId: string): number {
    if (!isGearDef(db.item(itemId))) return this.data.inventory.find((e) => e.itemId === itemId)?.qty ?? 0;
    const equipped = Object.values(this.data.equipment).filter((g) => g?.itemId === itemId).length;
    return equipped + this.data.gear.filter((g) => g.itemId === itemId).length;
  }

  /** Add consumables, or 0% gear. Ignores the bag limit; use `receive` for loot. */
  addItem(itemId: string, qty = 1): void {
    if (isGearDef(db.item(itemId))) {
      for (let i = 0; i < qty; i++) this.data.gear.push(this.makeGear(itemId));
      return;
    }
    const entry = this.data.inventory.find((e) => e.itemId === itemId);
    if (entry) entry.qty += qty;
    else this.data.inventory.push({ itemId, qty });
  }

  removeItem(itemId: string, qty = 1): boolean {
    const entry = this.data.inventory.find((e) => e.itemId === itemId);
    if (!entry || entry.qty < qty) return false;
    entry.qty -= qty;
    if (entry.qty === 0) this.data.inventory = this.data.inventory.filter((e) => e !== entry);
    return true;
  }

  /** Shop gear is always Standard (0%). */
  buy(itemId: string): BuyResult {
    const item = db.item(itemId);
    if (this.data.gold < item.price) return 'gold';
    if (!this.receive({ itemId, rolls: {} })) return 'full';
    this.data.gold -= item.price;
    return 'ok';
  }

  /** Gear in the bag or equipped. */
  findGear(uid: string): Gear | null {
    return this.data.gear.find((g) => g.uid === uid) ?? Object.values(this.data.equipment).find((g) => g?.uid === uid) ?? null;
  }

  equippedSlot(uid: string): EquipSlot | null {
    for (const slot of ALL_SLOTS) if (this.data.equipment[slot]?.uid === uid) return slot;
    return null;
  }

  /**
   * Where a piece would go: its only slot, or the first empty one of its two (rings), else the first. A weapon goes to
   * the main hand; the off hand is the player's own choice (the bag's "Off hand" button, or a drag onto that slot).
   */
  slotFor(def: GearDef): EquipSlot {
    if (def.type === 'weapon') return 'weapon';
    const slots = slotsFor(def);
    return slots.find((s) => !this.data.equipment[s]) ?? slots[0];
  }

  /**
   * Equip gear from the bag, into `slot` if it fits there (rings: either ring slot, weapons: the spare slot), else its
   * usual slot. The previously equipped piece takes its place in the bag.
   */
  equip(uid: string, slot?: EquipSlot): boolean {
    const index = this.data.gear.findIndex((g) => g.uid === uid);
    if (index < 0) return false;
    const gear = this.data.gear[index];
    const def = gearDef(gear);
    if (!slot || !fitsSlot(def, slot)) slot = this.slotFor(def);
    const previous = this.data.equipment[slot];
    delete gear.isNew;
    this.data.equipment[slot] = gear;
    if (previous) this.data.gear.splice(index, 1, previous);
    else this.data.gear.splice(index, 1);
    this.clampVitals();
    return true;
  }

  /** Needs a free bag slot. */
  unequip(slot: EquipSlot): boolean {
    const current = this.data.equipment[slot];
    if (!current || this.freeSlots === 0) return false;
    this.data.gear.push(current);
    this.data.equipment[slot] = null;
    this.clampVitals();
    return true;
  }

  toggleLock(uid: string): void {
    const gear = this.findGear(uid);
    if (!gear) return;
    if (gear.locked) delete gear.locked;
    else gear.locked = true;
  }

  /** Sell unequipped, unlocked gear. Returns the gold earned (0 = not sold). */
  sellGear(uid: string): number {
    const index = this.data.gear.findIndex((g) => g.uid === uid);
    const gear = this.data.gear[index];
    if (!gear || gear.locked) return 0;
    const gold = sellValue(gearDef(gear), gear);
    this.data.gear.splice(index, 1);
    this.data.gold += gold;
    return gold;
  }

  /** Sell one consumable. Returns the gold earned (0 = none left). */
  sellItem(itemId: string): number {
    // A level skill's book is kept until read (it is handed over once).
    if (isLevelBook(itemId) || !this.removeItem(itemId)) return 0;
    const gold = sellValue(db.item(itemId));
    this.data.gold += gold;
    return gold;
  }

  /** Use a consumable from the bag. Returns what was restored, or null if it would do nothing. */
  useConsumable(itemId: string): { hp: number; mp: number } | null {
    const item = db.item(itemId);
    if (item.type !== 'consumable') return null;
    const restore = (item as ConsumableDef).restore;
    const useful = (restore.hp && this.hp < this.maxHp) || (restore.mp && this.mp < this.maxMp);
    if (!useful || !this.removeItem(itemId)) return null;
    return {
      hp: restore.hp ? this.heal(restore.hp) : 0,
      mp: restore.mp ? this.restoreMp(restore.mp) : 0,
    };
  }
}
