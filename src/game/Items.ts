import { BALANCE } from '../config';
import { db } from '../data/db';
import { weaponKind } from '../data/classes';
import { ELEMENTS } from '../data/elements';
import type { AccessoryDef, ArmorDef, ArmorSlot, Element, EquipSlot, ItemDef, StatKey, WeaponDef } from '../data/types';
import { boosted } from './cheats';
import { defaultRng, type Rng } from './rng';

/**
 * Rolled gear. Every weapon, armor piece and accessory is a unique instance with a quality per line (0-100%).
 * Shop gear is always 0% ("Standard"); drops roll each line on a curve, so high rolls are rare.
 * Accessories roll one line, Power, which scales everything they give.
 */
export type RollKey = 'damage' | 'crit' | 'proc' | 'defense' | 'hp' | 'power';

/** Whole percent, 0-100. Missing = 0. */
export type Rolls = Partial<Record<RollKey, number>>;

export type GearDef = WeaponDef | ArmorDef | AccessoryDef;

/** Rare variants, weakest first. A Sigil raises the item's base and brings extra mods. */
export type SigilTier = 'dawn' | 'dusk' | 'eclipse';
export const SIGIL_TIERS: SigilTier[] = ['dawn', 'dusk', 'eclipse'];

export const SIGIL_NAMES: Record<SigilTier, string> = {
  dawn: 'Sigil of Dawn',
  dusk: 'Sigil of Dusk',
  eclipse: 'Sigil of Eclipse',
};

/** Extra ("blue") lines. Stats and resist are flat points, crit is percent, hp/mp are flat. */
export type ModKey = StatKey | 'crit' | 'hp' | 'mp' | 'resist';

export interface Mod {
  key: ModKey;
  /** Quality 0-100, like a white line. */
  roll: number;
  /** Which element a `resist` mod covers. */
  element?: Element;
}

export const MOD_POOLS: Record<GearDef['type'], ModKey[]> = {
  weapon: ['str', 'int', 'dex', 'end', 'crit', 'mp'],
  armor: ['str', 'int', 'dex', 'end', 'hp', 'mp', 'resist'],
  accessory: ['str', 'int', 'dex', 'end', 'crit', 'hp', 'mp', 'resist'],
};

/** Every worn equipment slot, in display order. Their stats count; the spare weapon's don't. */
export const EQUIP_SLOTS: EquipSlot[] = ['weapon', 'offhand', 'helm', 'body', 'gloves', 'legs', 'boots', 'necklace', 'ring1', 'ring2'];

/** The worn slots plus the spare weapon: everywhere equipped gear can sit. */
export const ALL_SLOTS: EquipSlot[] = [...EQUIP_SLOTS, 'spare'];

export const SLOT_LABELS: Record<EquipSlot, string> = {
  weapon: 'Main\nhand',
  offhand: 'Off\nhand',
  helm: 'Helm',
  body: 'Body',
  gloves: 'Gloves',
  legs: 'Legs',
  boots: 'Boots',
  necklace: 'Necklace',
  ring1: 'Ring',
  ring2: 'Ring',
  spare: 'Spare\nweapon',
};

/** Where an armor piece goes (body when it doesn't say). */
export function armorSlot(def: ArmorDef): ArmorSlot {
  return def.slot ?? 'body';
}

/** Does the weapon need both hands? What its data says, else by its kind: staffs and hammers do. */
export function twoHanded(def: WeaponDef): boolean {
  if (def.twoHanded !== undefined) return def.twoHanded;
  const kind = weaponKind(def);
  return kind === 'staff' || kind === 'hammer';
}

/**
 * What the weapon's kind does to the plain Attack (`BALANCE.weaponAttack`), or null for a plain one (sword, axe, hammer,
 * bare hands). `strikes`/`share`: a dagger's quick strikes, each for that share of a hit. `mp`: a staff's or wand's MP
 * back when the Attack lands. `short`: the Attack button's line; `text`: the hover and the item card.
 */
export interface AttackRule {
  strikes: number;
  share: number;
  mp: number;
  short: string;
  text: string;
}

export function attackRule(def: WeaponDef | null | undefined): AttackRule | null {
  if (!def) return null;
  const kind = weaponKind(def);
  const w = BALANCE.weaponAttack;
  if (kind === 'dagger' && w.dagger.strikes > 1) {
    const pct = Math.round(w.dagger.share * 100);
    return { strikes: w.dagger.strikes, share: w.dagger.share, mp: 0, short: `${w.dagger.strikes} strikes`, text: `Attack: ${w.dagger.strikes} quick strikes, each ${pct}% of a hit` };
  }
  if ((kind === 'staff' || kind === 'wand') && w.rodMp > 0) {
    return { strikes: 1, share: 1, mp: w.rodMp, short: `+${w.rodMp} MP`, text: `Attack: +${w.rodMp} MP when it lands` };
  }
  return null;
}

/**
 * The hands, as the rules see them. `main`: the slot of the weapon that strikes (the main hand's, or the off hand's
 * when the main hand is empty); its damage type, element, special and Crit line are the hero's. `off`: a second
 * one-handed weapon fights along: `BALANCE.hands.offhandDamage` of its damage is added, and its stats and added lines
 * count. `idle`: the off-hand piece waits unused because the main weapon needs both hands. A two-handed weapon hits
 * for `BALANCE.hands.twoHandedDamage` of its damage.
 */
export function hands(equipment: Record<EquipSlot, Gear | null>): { main: EquipSlot; off: boolean; idle: boolean } {
  const main = equipment.weapon;
  const off = equipment.offhand;
  if (!main) return { main: off ? 'offhand' : 'weapon', off: false, idle: false };
  const both = twoHanded(gearDef(main) as WeaponDef);
  return { main: 'weapon', off: !!off && !both, idle: !!off && both };
}

/** The slots whose gear counts right now: every worn slot, without an off-hand piece that waits (`hands`). */
export function wornSlots(equipment: Record<EquipSlot, Gear | null>): EquipSlot[] {
  return hands(equipment).idle ? EQUIP_SLOTS.filter((s) => s !== 'offhand') : EQUIP_SLOTS;
}

/** Can the piece go in `slot`? Weapons also fit the spare slot; only one-handed ones fit the off hand. */
export function fitsSlot(def: GearDef, slot: EquipSlot): boolean {
  return slot === 'spare' ? def.type === 'weapon' : slotsFor(def).includes(slot);
}

/** The equipment slots a piece can go in: two for rings, either hand for a one-handed weapon, one for everything else. */
export function slotsFor(def: GearDef): EquipSlot[] {
  if (def.type === 'weapon') return twoHanded(def) ? ['weapon'] : ['weapon', 'offhand'];
  if (def.type === 'armor') return [armorSlot(def)];
  return def.slot === 'ring' ? ['ring1', 'ring2'] : ['necklace'];
}

/** "Helm", "Body armor", "Ring"... for item cards. */
export function kindLabel(def: GearDef): string {
  if (def.type === 'weapon') return twoHanded(def) ? 'Two-handed weapon' : 'One-handed weapon';
  if (def.type === 'accessory') return def.slot === 'ring' ? 'Ring' : 'Necklace';
  const slot = armorSlot(def);
  return slot === 'body' ? 'Body armor' : SLOT_LABELS[slot];
}

/** What makes one piece unique. Owned gear and loot grants both carry it. */
export interface GearTraits {
  rolls: Rolls;
  sigil?: SigilTier;
  mods?: Mod[];
  /** Smith reinforcement, 0 to `BALANCE.forge.maxPlus`. Missing = 0. */
  plus?: number;
}

/** A weapon or armor piece the player owns. Plain JSON: it is saved as is. */
export interface Gear extends GearTraits {
  uid: string;
  itemId: string;
  /** Locked gear can't be sold. */
  locked?: boolean;
  /** Not looked at in the inventory yet. */
  isNew?: boolean;
  /** Times reworked at a shop counter (each one costs more: src/game/Rework.ts). Missing = 0. */
  reworks?: number;
}

/** Something handed to the player: a consumable, or gear with its rolls already decided. */
export interface ItemGrant extends Partial<GearTraits> {
  itemId: string;
}

/** Where loot comes from. Quest rewards roll white lines only. */
export type DropSource = 'mob' | 'elite' | 'boss' | 'chest' | 'quest';

export const ROLL_LABELS: Record<RollKey, string> = {
  damage: 'Damage',
  crit: 'Crit chance',
  proc: 'Special chance',
  defense: 'Defense',
  hp: 'Max HP',
  power: 'Power',
};

export function isGearDef(item: ItemDef): item is GearDef {
  return item.type === 'weapon' || item.type === 'armor' || item.type === 'accessory';
}

export function gearDef(gear: Gear): GearDef {
  return db.item(gear.itemId) as GearDef;
}

/** The quality lines this item rolls, in display order: as many as its modifier slots allow. */
export function rollKeys(def: GearDef, sigil?: SigilTier): RollKey[] {
  const all: RollKey[] =
    def.type === 'armor' ? ['defense', 'hp'] : def.type === 'accessory' ? ['power'] : def.proc ? ['damage', 'crit', 'proc'] : ['damage', 'crit'];
  return all.slice(0, modifierSlots(def, sigil));
}

/** Modifier lines (quality lines + mods) this item can have: its tier's cap, plus the extra lines a Sigil brings. */
export function modifierSlots(def: GearDef, sigil?: SigilTier): number {
  const slots = BALANCE.modifierSlots;
  return slots[Math.min(def.tier, slots.length - 1)] + (sigil ? BALANCE.sigils[sigil].lines : 0);
}

/** How many mods fit after the quality lines (only Sigil gear has room for now). */
export function modSlots(def: GearDef, sigil?: SigilTier): number {
  return Math.max(0, modifierSlots(def, sigil) - rollKeys(def, sigil).length);
}

/** One drop line: random ^ curve, so most lines land low and 90%+ is rare. */
export function rollQuality(rng: Rng = defaultRng): number {
  return Math.round(Math.pow(rng.next(), BALANCE.rollCurve) * 100);
}

/** `quality` fixes every line (0 = shop, 100 = perfect); otherwise each line is rolled. */
export function rollGear(def: GearDef, rng: Rng = defaultRng, quality?: number, sigil?: SigilTier): Rolls {
  const rolls: Rolls = {};
  for (const key of rollKeys(def, sigil)) rolls[key] = quality ?? rollQuality(rng);
  return rolls;
}

/** Item grant for a dropped or rewarded item: gear gets rolled (and maybe a Sigil and mods), consumables don't. */
export function grantFor(itemId: string, rng: Rng = defaultRng, source: DropSource = 'quest', extras: Extras = true): ItemGrant {
  const def = db.item(itemId);
  if (!isGearDef(def)) return { itemId };
  // `extras` off: no Sigils or mods yet (they unlock in a later chapter); a tier: the rarest one open yet.
  const sigil = source === 'quest' || !extras ? undefined : rollSigil(rng, source, extras === true ? 'eclipse' : extras);
  const grant: ItemGrant = { itemId, rolls: rollGear(def, rng, undefined, sigil) };
  if (!sigil) return grant;
  // A Sigil's extra lines: first any quality line the tier cap left out, then mods.
  grant.sigil = sigil;
  const mods = modSlots(def, sigil);
  if (mods) grant.mods = rollMods(def, mods, rng);
  return grant;
}

/** What drops may carry: true = Sigils of every tier, false = none, a tier = Sigils up to that tier (`sigilCap`). */
export type Extras = boolean | SigilTier;

/** A tier above `cap` falls to `cap`, so a drop keeps its Sigil, only a lower one. */
export function capSigil(tier: SigilTier, cap: SigilTier): SigilTier {
  return SIGIL_TIERS.indexOf(tier) > SIGIL_TIERS.indexOf(cap) ? cap : tier;
}

/** Rarest tier is checked first, so each chance in `BALANCE.sigilChance` is its own. `cap`: the rarest tier open yet. */
export function rollSigil(rng: Rng, source: Exclude<DropSource, 'quest'>, cap: SigilTier = 'eclipse'): SigilTier | undefined {
  const table = BALANCE.sigilChance[source];
  const r = rng.next();
  let edge = 0;
  for (const tier of [...SIGIL_TIERS].reverse()) {
    edge += boosted(table[tier]);
    if (r < edge) return capSigil(tier, cap);
  }
  return undefined;
}

/** `count` different mods from the item's pool. */
export function rollMods(def: GearDef, count: number, rng: Rng = defaultRng): Mod[] {
  const pool = [...MOD_POOLS[def.type]];
  const mods: Mod[] = [];
  while (mods.length < count && pool.length) {
    const key = pool.splice(Math.floor(rng.next() * pool.length), 1)[0];
    const mod: Mod = { key, roll: rollQuality(rng) };
    if (key === 'resist') mod.element = ELEMENTS[Math.floor(rng.next() * ELEMENTS.length)];
    mods.push(mod);
  }
  return mods;
}

/** A mod's value at its quality: stat points, crit percent, HP, MP or resist points. */
export function modValue(mod: Mod): number {
  const [min, max] = BALANCE.modRanges[mod.key];
  const v = min + ((max - min) * mod.roll) / 100;
  return mod.key === 'crit' ? Math.round(v * 10) / 10 : Math.round(v);
}

/** Sum of one mod key over some gear. Resist mods count only for `element`. */
export function modTotal(pieces: (GearTraits | null | undefined)[], key: ModKey, element?: Element): number {
  let total = 0;
  for (const g of pieces) for (const m of g?.mods ?? []) if (m.key === key && (key !== 'resist' || m.element === element)) total += modValue(m);
  return total;
}

/** Base multiplier from a Sigil and reinforcement (+): 1 without either. */
export function sigilBoost(g: GearTraits): number {
  return (1 + (g.sigil ? BALANCE.sigils[g.sigil].boost : 0)) * (1 + (g.plus ?? 0) * BALANCE.forge.plusPower);
}

/** Average line quality, 0-100. */
export function grade(def: GearDef, rolls: Rolls, sigil?: SigilTier): number {
  const keys = rollKeys(def, sigil);
  return Math.round(keys.reduce((sum, k) => sum + (rolls[k] ?? 0), 0) / keys.length);
}

export type GradeTier = 'standard' | 'fair' | 'fine' | 'superior' | 'masterwork';

/** Lowest grade of each tier, best first. */
export const GRADE_TIERS: { tier: GradeTier; name: string; min: number }[] = [
  { tier: 'masterwork', name: 'Masterwork', min: 90 },
  { tier: 'superior', name: 'Superior', min: 70 },
  { tier: 'fine', name: 'Fine', min: 40 },
  { tier: 'fair', name: 'Fair', min: 1 },
  { tier: 'standard', name: 'Standard', min: 0 },
];

export function gradeTier(g: number): { tier: GradeTier; name: string } {
  return GRADE_TIERS.find((t) => g >= t.min)!;
}

/** Bonus a line gives at its quality, as a fraction (damage 0.15 = +15%). */
export function rollBonus(key: RollKey, rolls: Rolls): number {
  return ((rolls[key] ?? 0) / 100) * BALANCE.gearRolls[key];
}

/** Like `rollBonus`, for this item: an armor piece's Max HP line is shared out by slot (`BALANCE.armorHpShare`). */
export function lineBonus(def: GearDef, key: RollKey, rolls: Rolls): number {
  const share = def.type === 'armor' && key === 'hp' ? BALANCE.armorHpShare[armorSlot(def)] : 1;
  return rollBonus(key, rolls) * share;
}

/** An accessory's number at this piece's Power roll, Sigil and +. Crit keeps one decimal. */
export function accessoryValue(value: number, g: GearTraits, decimals = 0): number {
  const v = value * sigilBoost(g) * (1 + rollBonus('power', g.rolls));
  const f = 10 ** decimals;
  return Math.round(v * f) / f;
}

/** The Sigil raises the base first, then the Damage line applies on top. */
export function rolledDamage(def: WeaponDef, g: GearTraits): [number, number] {
  const m = sigilBoost(g) * (1 + rollBonus('damage', g.rolls));
  return [Math.round(def.damage[0] * m), Math.round(def.damage[1] * m)];
}

export function rolledProcChance(def: WeaponDef, g: GearTraits): number {
  return def.proc ? Math.min(1, def.proc.chance * (1 + rollBonus('proc', g.rolls))) : 0;
}

export function rolledDefense(def: ArmorDef, g: GearTraits, type: keyof ArmorDef['defense']): number {
  return Math.round((def.defense[type] ?? 0) * sigilBoost(g) * (1 + rollBonus('defense', g.rolls)));
}

/** Gold the shop pays. Better grades sell for more, Sigils a lot more. */
export function sellValue(def: ItemDef, g?: GearTraits): number {
  const gr = isGearDef(def) && g ? grade(def, g.rolls, g.sigil) : 0;
  const sigil = g?.sigil ? BALANCE.sigils[g.sigil].sell : 1;
  const plus = 1 + 0.15 * (g?.plus ?? 0);
  return Math.max(1, Math.floor(def.price * BALANCE.sellRate * (1 + (gr / 100) * BALANCE.sellGradeBonus) * sigil * plus));
}

/** Keep only known lines, as whole percents in 0-100. For loading saves. */
export function sanitizeRolls(def: GearDef, raw: unknown, sigil?: SigilTier): Rolls {
  const out: Rolls = {};
  if (!raw || typeof raw !== 'object') return out;
  for (const key of rollKeys(def, sigil)) {
    const v = (raw as Record<string, unknown>)[key];
    if (typeof v === 'number' && Number.isFinite(v)) out[key] = Math.min(100, Math.max(0, Math.round(v)));
  }
  return out;
}

const isSigil = (v: unknown): v is SigilTier => typeof v === 'string' && (SIGIL_TIERS as string[]).includes(v);

/** Sigil, mods and rolls of a saved piece, keeping only what this item can have. For loading saves. */
export function sanitizeTraits(def: GearDef, raw: Partial<Record<keyof GearTraits, unknown>>): GearTraits {
  const sigil = isSigil(raw.sigil) ? raw.sigil : undefined;
  const out: GearTraits = { rolls: sanitizeRolls(def, raw.rolls, sigil) };
  if (sigil) out.sigil = sigil;
  if (typeof raw.plus === 'number' && raw.plus >= 1) out.plus = Math.min(BALANCE.forge.maxPlus, Math.floor(raw.plus));
  const mods: Mod[] = [];
  for (const m of Array.isArray(raw.mods) ? (raw.mods as Partial<Mod>[]) : []) {
    if (mods.length >= modSlots(def, sigil)) break;
    if (!m || !MOD_POOLS[def.type].includes(m.key as ModKey) || mods.some((x) => x.key === m.key)) continue;
    if (typeof m.roll !== 'number' || !Number.isFinite(m.roll)) continue;
    const mod: Mod = { key: m.key as ModKey, roll: Math.min(100, Math.max(0, Math.round(m.roll))) };
    if (mod.key === 'resist') {
      if (!(ELEMENTS as unknown[]).includes(m.element)) continue;
      mod.element = m.element;
    }
    mods.push(mod);
  }
  if (mods.length) out.mods = mods;
  return out;
}
