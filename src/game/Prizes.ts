import type { RoomDef } from '../data/types';
import type { Player } from './Player';

/**
 * Named finds: one-of-a-kind rings and necklaces (items with `boons`, src/data/equipment.ts) taken once per hero. Three sit
 * in side rooms' sure chests (`RoomDef.chest.prize`), three are the Spire's milestone prizes (src/game/Tower.ts). What
 * has been taken is a list of keys in `PlayerData.prizes` (save v22), one per prize: `chest:<room id>`, `spire:<floor>`.
 * Phaser-free.
 */

/** The key of a room's chest prize. */
export function chestKey(roomId: string): string {
  return `chest:${roomId}`;
}

/** The key of a Spire floor's milestone prize. */
export function spireKey(floor: number): string {
  return `spire:${floor}`;
}

/** Has this prize been taken? */
export function taken(player: Player, key: string): boolean {
  return player.data.prizes.includes(key);
}

/** Record a prize as taken (once). */
export function take(player: Player, key: string): void {
  if (!taken(player, key)) player.data.prizes.push(key);
}

/** The piece (an item id) the room's sure chest holds for this hero: its `chest.prize` until it is taken, else null (the twin of `chestBook`). */
export function chestPrize(player: Player, room: RoomDef): string | null {
  const id = room.chest?.prize;
  return id && !taken(player, chestKey(room.id)) ? id : null;
}

/** Record the room's chest prize as taken. The screen calls it only when the piece really went into the bag (`player.receive`). */
export function takeChestPrize(player: Player, room: RoomDef): void {
  if (room.chest?.prize) take(player, chestKey(room.id));
}
