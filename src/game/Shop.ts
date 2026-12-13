/**
 * What the shop counter decides (the Unity twin is unity/Assets/Scripts/Rules/Shop.cs): which pieces always ask before a
 * right-click sale, the mark a shop piece carries (worn, owned, for an empty slot, better), whether a piece beats what is
 * worn in its slot, and the pieces sold this visit that can be bought back for the same gold (SoldList, not saved).
 */
import { BALANCE } from '../config';
import { db } from '../data/db';
import type { ItemDef } from '../data/types';
import {
  accessoryValue,
  gearDef,
  grade,
  isGearDef,
  modTotal,
  modValue,
  rolledDamage,
  rolledDefense,
  type Gear,
  type GearDef,
  type GearTraits,
} from './Items';
import { STAT_KEYS, type Player } from './Player';

/** Why a sale always asks (alwaysAsk), and a shop piece's mark (shopMark). */
export type AskReason = 'sigil' | 'better' | 'empty' | 'book';
export type ShopMark = 'worn' | 'owned' | 'empty' | 'better';

/** A piece sold in this shop visit: the very same gear (rolls, lines, Sigil, reworks kept), or a stack's count, and the gold paid. */
export interface SoldPiece {
  /** The sold gear itself; missing for a stack. */
  gear?: Gear;
  itemId: string;
  qty: number;
  gold: number;
}

/** What is worn where this piece would go (Player.slotFor), or null. */
export function wornFor(player: Player, def: GearDef): Gear | null {
  return player.data.equipment[player.slotFor(def)] ?? null;
}

/**
 * Why selling this piece always asks, even after "Don't ask again", or null: a skill book, a piece with a Sigil, one for a
 * slot with nothing worn, one better than what is worn in its slot (isBetter).
 */
export function alwaysAsk(player: Player, def: ItemDef, gear?: Gear | null): AskReason | null {
  if (def.type === 'book') return 'book';
  if (!isGearDef(def) || !gear) return null;
  if (gear.sigil) return 'sigil';
  if (!wornFor(player, def)) return 'empty';
  return isBetter(player, def, gear) ? 'better' : null;
}

/**
 * The bag pieces "Sell junk" sells: graded under `below` (Standard and Fair), not locked, no Sigil, not reinforced, and
 * never one that always asks on a right click (alwaysAsk: for an empty slot, or better than what is worn).
 */
export function junk(player: Player, below: number): Gear[] {
  return player.data.gear.filter(
    (g) => !g.locked && !g.sigil && !g.plus && grade(gearDef(g), g.rolls, g.sigil) < below && alwaysAsk(player, gearDef(g), g) === null,
  );
}

/**
 * A shop piece's one mark, or null: worn (he wears that very item), owned (one is in the bag), empty (nothing is worn in
 * its slot) or better (isBetter at the shop's Standard rolls). Gear only.
 */
export function shopMark(player: Player, def: ItemDef): ShopMark | null {
  if (!isGearDef(def)) return null;
  if (Object.values(player.data.equipment).some((g) => g?.itemId === def.id)) return 'worn';
  if (player.data.gear.some((g) => g.itemId === def.id)) return 'owned';
  if (!wornFor(player, def)) return 'empty';
  return isBetter(player, def, { rolls: {} }) ? 'better' : null;
}

const round1 = (v: number) => Math.round(v * 10) / 10;

/** A weapon's average rolled hit plus the hero's stat damage for its type. */
export function attackOf(player: Player, def: GearDef, g: GearTraits): number {
  if (def.type !== 'weapon') return 0;
  const [min, max] = rolledDamage(def, g);
  return (min + max) / 2 + Math.floor(player.statFor(def.damageType) * BALANCE.statDamageScale);
}

/** An armor piece's rolled melee, pierce and magic defense together. */
export function defenseOf(def: GearDef, g: GearTraits): number {
  if (def.type !== 'armor') return 0;
  return rolledDefense(def, g, 'melee') + rolledDefense(def, g, 'pierce') + rolledDefense(def, g, 'magic');
}

/** A ring's or necklace's numbers at its Power roll, with its added lines. */
function accessoryNumbers(def: GearDef, g: GearTraits): Record<string, number> {
  const o: Record<string, number> = {};
  if (def.type !== 'accessory') return o;
  for (const k of STAT_KEYS) o[k] = accessoryValue(def.stats?.[k] ?? 0, g) + modTotal([g], k);
  o.hp = accessoryValue(def.hp ?? 0, g) + modTotal([g], 'hp');
  o.mp = accessoryValue(def.mp ?? 0, g) + modTotal([g], 'mp');
  o.crit = accessoryValue(def.crit ?? 0, g, 1) + modTotal([g], 'crit');
  for (const [k, v] of Object.entries(def.resists ?? {})) o[`resist:${k}`] = accessoryValue(v as number, g);
  for (const m of g.mods ?? []) if (m.key === 'resist' && m.element) o[`resist:${m.element}`] = (o[`resist:${m.element}`] ?? 0) + modValue(m);
  if (def.payoff) o[`payoff:${def.payoff.status}`] = accessoryValue(def.payoff.bonus * 100, g);
  return o;
}

/**
 * Better than what is worn in its slot (false when nothing is): a weapon by its average attack with the hero's stat damage
 * (the card's "Attack (avg)"), armor by its three defenses together, a ring or necklace when none of its numbers is lower
 * and one is higher (two named pieces with different boons never compare).
 */
export function isBetter(player: Player, def: GearDef, g: GearTraits = { rolls: {} }): boolean {
  const worn = wornFor(player, def);
  if (!worn) return false;
  const wornDef = gearDef(worn);
  if (def.type === 'weapon') return wornDef.type === 'weapon' && round1(attackOf(player, def, g)) > round1(attackOf(player, wornDef, worn));
  if (def.type === 'armor') return wornDef.type === 'armor' && defenseOf(def, g) > defenseOf(wornDef, worn);
  if (wornDef.type !== 'accessory') return false;
  const named = (d: GearDef) => (d.type === 'accessory' && (d.boons?.length ?? 0) > 0);
  if ((named(def) || named(wornDef)) && def.id !== wornDef.id) return false;
  const a = accessoryNumbers(def, g);
  const b = accessoryNumbers(wornDef, worn);
  let higher = false;
  for (const k of new Set([...Object.keys(a), ...Object.keys(b)])) {
    const x = a[k] ?? 0;
    const y = b[k] ?? 0;
    if (x < y) return false;
    if (x > y) higher = true;
  }
  return higher;
}

/**
 * The pieces sold in one shop visit, newest first, each bought back for the gold it fetched until the shop closes (the
 * shop's window holds one; leaving empties it). Not saved.
 */
export class SoldList {
  readonly pieces: SoldPiece[] = [];

  /** Sell a bag piece (Player.sellGear) and keep it for buying back. The gold earned, 0 when not sold. */
  sellGear(player: Player, uid: string): number {
    const gear = player.data.gear.find((g) => g.uid === uid);
    const gold = player.sellGear(uid);
    if (gold > 0 && gear) this.pieces.unshift({ gear, itemId: gear.itemId, qty: 1, gold });
    return gold;
  }

  /** Sell up to `qty` of a stack (Player.sellItem); one after another of the same stack stay one entry. The gold earned. */
  sellItem(player: Player, itemId: string, qty = 1): number {
    let total = 0;
    let n = 0;
    for (let i = 0; i < qty; i++) {
      const gold = player.sellItem(itemId);
      if (gold <= 0) break;
      total += gold;
      n++;
    }
    if (n === 0) return 0;
    const top = this.pieces[0];
    if (top && !top.gear && top.itemId === itemId) {
      top.qty += n;
      top.gold += total;
    } else this.pieces.unshift({ itemId, qty: n, gold: total });
    return total;
  }

  /** ok (back in the bag, the gold paid back), gold (not enough), full (no bag slot) or gone (not in the list). */
  buyBack(player: Player, piece: SoldPiece): 'ok' | 'gold' | 'full' | 'gone' {
    const index = this.pieces.indexOf(piece);
    if (index < 0) return 'gone';
    if (player.data.gold < piece.gold) return 'gold';
    const def = db.item(piece.itemId);
    const room = piece.gear
      ? player.freeSlots > 0
      : def.type === 'material' || player.data.inventory.some((e) => e.itemId === piece.itemId) || player.freeSlots > 0;
    if (!room) return 'full';
    if (piece.gear) player.data.gear.push(piece.gear);
    else player.addItem(piece.itemId, piece.qty);
    player.data.gold -= piece.gold;
    this.pieces.splice(index, 1);
    return 'ok';
  }

  /** Leaving the shop: nothing can be bought back any more. */
  clear(): void {
    this.pieces.length = 0;
  }
}
