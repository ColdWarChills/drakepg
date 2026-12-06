import { db } from '../data/db';
import { ITEMS } from '../data/items';
import type { Apply, BoonDef, PerkDef, PerkPair, SkillDef } from '../data/types';
import { accessoryValue, type GearDef, type GearTraits } from './Items';
import type { Player } from './Player';

/**
 * Level-up perks: at each of the class's pair levels the hero picks one of two perks (`ClassDef.perks`), and may swap to
 * the pair's other one later. A perk carries one boon (`BoonDef`), which `Player` reads. Phaser-free.
 */

/** The class's perk pairs. */
export function pairs(player: Player): PerkPair[] {
  return player.classDef.perks;
}

/** Which option of the pair the hero has, if any. */
export function picked(player: Player, pair: PerkPair): string | undefined {
  return pair.options.find((id) => player.data.perks.includes(id));
}

/** The lowest-level pair that is reached (its level is at most the hero's) and has nothing picked yet. */
export function pending(player: Player): PerkPair | undefined {
  return [...pairs(player)]
    .sort((a, b) => a.level - b.level)
    .find((pair) => pair.level <= player.level && picked(player, pair) === undefined);
}

/** How many reached pairs are still waiting for a pick. */
export function pendingCount(player: Player): number {
  return pairs(player).filter((pair) => pair.level <= player.level && picked(player, pair) === undefined).length;
}

/** Hero HP follows the new max HP down (Bulwark can go away), never up: picking and swapping heal nothing. */
function settle(player: Player): void {
  player.clampVitals();
}

/** Pick `perkId`: only an option of the pending pair. False if it is not. */
export function pick(player: Player, perkId: string): boolean {
  const pair = pending(player);
  if (!pair || !(pair.options as string[]).includes(perkId)) return false;
  player.data.perks.push(perkId);
  settle(player);
  return true;
}

/** Swap a picked perk for its pair's other option (in place). Returns the new perk's id, undefined if `perkId` is not picked. */
export function swap(player: Player, perkId: string): string | undefined {
  const at = player.data.perks.indexOf(perkId);
  const pair = pairs(player).find((p) => (p.options as string[]).includes(perkId));
  if (at < 0 || !pair) return undefined;
  const other = pair.options[0] === perkId ? pair.options[1] : pair.options[0];
  player.data.perks[at] = other;
  settle(player);
  return other;
}

/** What the hero carries that a perk touches: `always` for perks that need nothing, else the carried skills and worn items. */
export interface WorksWith {
  always: boolean;
  skills: string[];
  items: string[];
}

/** Does this skill put (or, for `chancy`, may put) `status` on the enemy? */
function appliesTo(applies: { status: string; self?: boolean; chance?: number }[] | undefined, match: (status: string) => boolean, chancy: boolean): boolean {
  return !!applies?.some((a) => !a.self && match(a.status) && (!chancy || (a.chance ?? 1) < 1));
}

export function worksWith(player: Player, perk: PerkDef): WorksWith {
  const boon = perk.boon;
  const out: WorksWith = { always: false, skills: [], items: [] };
  if (boon.kind === 'crit' || boon.kind === 'opener' || boon.kind === 'hpPct') return { ...out, always: true };
  const carried: SkillDef[] = player.carriedSkills;
  const worn = player.wornPieces;
  const weapon = player.weapon;
  const skillIf = (test: (s: SkillDef) => boolean) => {
    out.skills = carried.filter(test).map((s) => s.id);
  };
  const weaponIf = (test: (a: { status: string; self?: boolean; chance?: number }[] | undefined) => boolean) => {
    if (weapon && test(weapon.proc?.applies)) out.items.push(weapon.id);
  };
  switch (boon.kind) {
    case 'payoff':
    case 'statusTurns':
    case 'applyChance': {
      const chancy = boon.kind === 'applyChance';
      const is = (status: string) => boon.status === 'any' || status === boon.status;
      skillIf((s) => appliesTo(s.applies, is, chancy));
      weaponIf((applies) => appliesTo(applies, is, chancy));
      // Status rings add to a payoff (they add up with it).
      if (boon.kind === 'payoff') for (const { def } of worn) if (def.type === 'accessory' && def.payoff?.status === boon.status) out.items.push(def.id);
      break;
    }
    case 'dot': {
      const dot = (status: string) => !!db.status(status).dot;
      skillIf((s) => appliesTo(s.applies, dot, false));
      weaponIf((applies) => appliesTo(applies, dot, false));
      break;
    }
    case 'comboMp':
      skillIf((s) => !!s.payoff);
      break;
    case 'heal':
      skillIf((s) => s.kind === 'heal' || !!s.lifesteal || !!s.applies?.some((a) => a.self && a.status === 'regen'));
      break;
  }
  return out;
}

function plural(n: number, word: string): string {
  return `${n} ${word}${n === 1 ? '' : 's'}`;
}

function names(list: string[]): string {
  return list.length < 2 ? list.join('') : `${list.slice(0, -1).join(', ')} and ${list[list.length - 1]}`;
}

/** The one line of text a perk shows, built from its boon's numbers. */
export function perkLine(perk: PerkDef): string {
  return boonLine(perk.boon);
}

/**
 * The line of text for one boon. Worn pieces pass the boon already scaled (`scaleBoon`). Status 'any' reads as "your
 * statuses" (every status the hero puts on an enemy).
 */
export function boonLine(b: BoonDef): string {
  const pct = (x: number) => Math.round(x * 100);
  switch (b.kind) {
    case 'payoff':
      return `+${pct(b.bonus)}% damage on a target with ${db.status(b.status).name}.`;
    case 'applyChance':
      return b.status === 'any' ? `+${pct(b.add)}% chance to apply your statuses.` : `+${pct(b.add)}% chance to apply ${db.status(b.status).name}.`;
    case 'statusTurns':
      return b.status === 'any' ? `Statuses you put on an enemy last ${plural(b.add, 'turn')} longer.` : `Your ${db.status(b.status).name} lasts ${plural(b.add, 'turn')} longer.`;
    case 'dot':
      return `Your ${names(dotStatuses())} deal ${pct(b.bonus)}% more.`;
    case 'crit':
      return `+${pct(b.add)}% crit chance.`;
    case 'comboMp':
      return `A COMBO hit gives back ${b.mp} MP.`;
    case 'opener':
      return `Your first hit of a fight deals +${pct(b.bonus)}%.`;
    case 'heal':
      return `Your skills and Regen heal ${pct(b.bonus)}% more.`;
    case 'hpPct':
      return `+${pct(b.pct)}% max HP.`;
  }
}

/**
 * A boon at this worn piece's Power roll and Sigil (`accessoryValue`, whole percents): the percent kinds grow, the
 * whole-number ones (turns, MP) stay as written. The one place a piece's boon is scaled: the rules (`Player.boons`) and
 * the item card (`gearBoonLines`) both read it.
 */
export function scaleBoon(boon: BoonDef, gear: GearTraits): BoonDef {
  const grow = (x: number) => accessoryValue(x * 100, gear) / 100;
  switch (boon.kind) {
    case 'payoff':
    case 'dot':
    case 'opener':
    case 'heal':
      return { ...boon, bonus: grow(boon.bonus) };
    case 'applyChance':
    case 'crit':
      return { ...boon, add: grow(boon.add) };
    case 'hpPct':
      return { ...boon, pct: grow(boon.pct) };
    case 'statusTurns':
    case 'comboMp':
      return boon;
  }
}

/** The boon lines of a ring or necklace for its card: at this instance's roll (`gear`), or as written for a piece nobody holds. Empty for anything else. */
export function gearBoonLines(def: GearDef, gear?: GearTraits): string[] {
  if (def.type !== 'accessory') return [];
  return (def.boons ?? []).map((b) => boonLine(gear ? scaleBoon(b, gear) : b));
}

/**
 * The names of the damage-over-time statuses the hero can put on an enemy, in data order: a skill (any class, books and
 * generated families included) or a weapon's special applies it, not only to himself. Monster-only ones stay out.
 */
function dotStatuses(): string[] {
  const puts = new Set<string>();
  const add = (applies: Apply[] | undefined) => {
    for (const a of applies ?? []) if (!a.self) puts.add(a.status);
  };
  for (const s of db.skills()) add(s.applies);
  for (const i of ITEMS) if (i.type === 'weapon') add(i.proc?.applies);
  return db.statuses().filter((s) => s.dot && puts.has(s.id)).map((s) => s.name);
}
