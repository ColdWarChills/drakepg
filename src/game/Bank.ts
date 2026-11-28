import { BALANCE } from '../config';
import { db } from '../data/db';
import { featureOn } from './Features';
import { isGearDef, type Gear } from './Items';
import type { InventoryEntry, Player } from './Player';

/**
 * The Bank: the hero's own storage, opened from the Menu page in any town (feature `bank`). It holds gear pieces from
 * the bag (moved whole: uid, rolls, mods, reworks) and stacks (potions, scrolls, skill books), one slot each like the
 * bag. Not gold, not materials (they take no bag slots), nothing worn or held. Rows are `BALANCE.bank.cols` wide (the
 * bag grid's width): `freeRows` to start, more bought for gold up to `maxRows`. Mirrored in Rules/Bank.cs.
 */

/** Saved as `PlayerData.bank` (save v21). `rows`: rows bought, not counting the free ones. */
export interface BankState {
  rows: number;
  gear: Gear[];
  items: InventoryEntry[];
}

export function emptyBank(): BankState {
  return { rows: 0, gear: [], items: [] };
}

/** What to move: a gear piece by uid, or a stack by item id (the whole stack unless `qty` says fewer). */
export type BankMove = { uid: string } | { itemId: string; qty?: number };

export type BankResult = { ok: true } | { ok: false; reason: string };

/** The refusals, as shown to the player. The bag and gold lines are the shop's own. */
export const BANK_REASONS = {
  closed: 'The bank is not open yet',
  bagFull: 'Your bag is full',
  bankFull: 'Your bank is full',
  gold: 'Not enough gold',
  maxRows: 'No more rows to buy',
  missing: 'Not in your bag',
  notStored: 'Not in your bank',
  material: 'Materials stay in their pouch',
} as const;

const no = (reason: string): BankResult => ({ ok: false, reason });
const OK: BankResult = { ok: true };

/** The bank opens from the Menu page while the hero stands in a town (a room with a `town` spot), once the feature is on. */
export function canOpen(player: Player, roomId: string): boolean {
  return featureOn(player, 'bank') && db.hasRoom(roomId) && !!db.room(roomId).town;
}

/** Rows bought so far (never more than there are to buy). */
export function rowsBought(player: Player): number {
  const max = BALANCE.bank.maxRows - BALANCE.bank.freeRows;
  return Math.max(0, Math.min(max, Math.floor(player.data.bank.rows)));
}

/** Rows the bank has: the free ones plus the bought ones. */
export function rows(player: Player): number {
  return BALANCE.bank.freeRows + rowsBought(player);
}

/** Slots the bank has. */
export function capacity(player: Player): number {
  return rows(player) * BALANCE.bank.cols;
}

/** Slots in use: one per gear piece and one per stack, like the bag. */
export function used(player: Player): number {
  return player.data.bank.gear.length + player.data.bank.items.length;
}

export function freeSlots(player: Player): number {
  return Math.max(0, capacity(player) - used(player));
}

/** Can this item be banked at all? (Materials ride in their pouch and take no bag slots.) */
export function bankable(itemId: string): boolean {
  return db.hasItem(itemId) && db.item(itemId).type !== 'material';
}

/** Bag -> bank. Worn or held gear is not in the bag, so it is refused. A stack merges into the bank's stack of that item. */
export function deposit(player: Player, what: BankMove): BankResult {
  if (!featureOn(player, 'bank')) return no(BANK_REASONS.closed);
  const bank = player.data.bank;
  if ('uid' in what) {
    const index = player.data.gear.findIndex((g) => g.uid === what.uid);
    if (index < 0) return no(BANK_REASONS.missing);
    if (freeSlots(player) === 0) return no(BANK_REASONS.bankFull);
    bank.gear.push(...player.data.gear.splice(index, 1));
    return OK;
  }
  if (!db.hasItem(what.itemId) || isGearDef(db.item(what.itemId))) return no(BANK_REASONS.missing);
  if (!bankable(what.itemId)) return no(BANK_REASONS.material);
  const have = player.data.inventory.find((e) => e.itemId === what.itemId)?.qty ?? 0;
  const qty = Math.floor(what.qty ?? have);
  if (have <= 0 || qty <= 0 || qty > have) return no(BANK_REASONS.missing);
  const stack = bank.items.find((e) => e.itemId === what.itemId);
  if (!stack && freeSlots(player) === 0) return no(BANK_REASONS.bankFull);
  player.removeItem(what.itemId, qty);
  if (stack) stack.qty += qty;
  else bank.items.push({ itemId: what.itemId, qty });
  return OK;
}

/** Bank -> bag. A stack merges into the bag's stack of that item; anything else needs a free bag slot. */
export function withdraw(player: Player, what: BankMove): BankResult {
  if (!featureOn(player, 'bank')) return no(BANK_REASONS.closed);
  const bank = player.data.bank;
  if ('uid' in what) {
    const index = bank.gear.findIndex((g) => g.uid === what.uid);
    if (index < 0) return no(BANK_REASONS.notStored);
    if (player.freeSlots === 0) return no(BANK_REASONS.bagFull);
    player.data.gear.push(...bank.gear.splice(index, 1));
    return OK;
  }
  const stack = bank.items.find((e) => e.itemId === what.itemId);
  const qty = Math.floor(what.qty ?? stack?.qty ?? 0);
  if (!stack || qty <= 0 || qty > stack.qty) return no(BANK_REASONS.notStored);
  const inBag = player.data.inventory.some((e) => e.itemId === what.itemId);
  if (!inBag && player.freeSlots === 0) return no(BANK_REASONS.bagFull);
  stack.qty -= qty;
  if (stack.qty === 0) bank.items = bank.items.filter((e) => e !== stack);
  player.addItem(what.itemId, qty);
  return OK;
}

/** Gold for the next row: `rowPrice` x `rowGrowth` for every row already bought. Null when every row is bought. */
export function nextRowPrice(player: Player): number | null {
  if (rows(player) >= BALANCE.bank.maxRows) return null;
  return Math.round(BALANCE.bank.rowPrice * Math.pow(BALANCE.bank.rowGrowth, rowsBought(player)));
}

/** Pay for one more row. Refused when every row is bought or the gold is short. */
export function buyRow(player: Player): BankResult {
  if (!featureOn(player, 'bank')) return no(BANK_REASONS.closed);
  const price = nextRowPrice(player);
  if (price === null) return no(BANK_REASONS.maxRows);
  if (player.data.gold < price) return no(BANK_REASONS.gold);
  player.data.gold -= price;
  player.data.bank.rows = rowsBought(player) + 1;
  return OK;
}
