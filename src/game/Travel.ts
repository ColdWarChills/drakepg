import { BALANCE } from '../config';
import { db } from '../data/db';
import type { RoomDef, RoomExit } from '../data/types';
import { INN_SPAWN, ROOMS } from '../data/world';
import type { Player } from './Player';
import { featureOn } from './Features';
import { questBeaten, questStarted, questStatus } from './Quests';

/**
 * Where you've been, the Recall Scroll and the town drivers. Walking into a town makes it the scroll's destination;
 * a scroll is one way (you walk back out) and only works outside battle. A driver (`role: coach`) rides you from
 * their town to any town you've walked into, for a fare by distance.
 */

export const RECALL_SCROLL = 'recall_scroll';

/** Mark a room as visited (the map shows it). Entering a town makes it the Recall Scroll's destination. Returns true on the first visit. */
export function visitRoom(player: Player, roomId: string): boolean {
  const first = !player.data.visited.includes(roomId);
  if (first) player.data.visited.push(roomId);
  if (db.room(roomId).town) player.data.lastTown = roomId;
  return first;
}

/**
 * The boss standing in this room right now (the hero's class picks a `byClass` variant), or null.
 * A quest boss is always there (taken or not, and after for rematches); a gate guard (no quest) until it's beaten.
 */
export function roomBoss(player: Player, room: RoomDef): string | null {
  const b = room.boss;
  if (!b) return null;
  if (!b.questId && player.data.guardsBeaten.includes(room.id)) return null;
  return b.byClass?.[player.data.classId] ?? b.monsterId;
}

/** A gate guard: a room boss with no quest. It is fought once; rematches don't exist. */
export function isGuard(room: RoomDef): boolean {
  return !!room.boss && !room.boss.questId;
}

/**
 * The lowest level the area behind a room recommends when that is `BALANCE.danger.gap` or more above the hero's (the exit's red
 * mark), else 0. Rooms with no monsters of their own (towns, quiet rooms) are never dangerous.
 */
export function dangerLevel(player: Player, roomId: string): number {
  if (!db.hasRoom(roomId)) return 0;
  const zoneId = db.room(roomId).zoneId;
  if (!zoneId) return 0;
  const low = db.zone(zoneId).recommendedLevel[0];
  return low - player.level >= BALANCE.danger.gap ? low : 0;
}

/** A way that isn't there yet: its quest can't be picked up, or its system hasn't opened (the Spire before its chapter). */
export function exitHidden(player: Player, exit: RoomExit): boolean {
  if (exit.requiresFeature && !featureOn(player, exit.requiresFeature)) return true;
  return !!exit.requiresQuest && questStatus(player, db.quest(exit.requiresQuest)) === 'locked';
}

/**
 * Can you walk through it: its quest (if any) is accepted, and a `guarded` exit's boss is beaten: a gate guard gone,
 * or a story boss killed once (its quest's objective met; the boss itself stays for rematches).
 */
export function exitOpen(player: Player, room: RoomDef, exit: RoomExit): boolean {
  if (exit.requiresFeature && !featureOn(player, exit.requiresFeature)) return false;
  if (exit.requiresQuest && !questStarted(player, exit.requiresQuest)) return false;
  if (!exit.guarded) return true;
  return room.boss?.questId ? questBeaten(player, room.boss.questId) : roomBoss(player, room) === null;
}

/** After a win: a beaten gate guard is gone for good and its `guarded` exits open. */
export function recordGuard(player: Player, roomId: string, monsterId: string): void {
  const room = db.room(roomId);
  if (isGuard(room) && roomBoss(player, room) === monsterId) player.data.guardsBeaten.push(roomId);
}

/** The town of a map area (Brindlemoor for the Thornwood...), if it has one. */
export function areaTown(areaId: string): RoomDef | undefined {
  return ROOMS.find((r) => r.map.area === areaId && r.town);
}

export type RecallCheck = { ok: true; town: RoomDef } | { ok: false; reason: string };

/** Can a scroll be read here, and where would it go? */
export function recallCheck(player: Player, hereRoomId: string): RecallCheck {
  if (player.countItem(RECALL_SCROLL) <= 0) return { ok: false, reason: 'No Recall Scrolls left. Town shops sell them.' };
  const id = player.data.lastTown;
  if (!id) return { ok: false, reason: 'You have not reached a town yet.' };
  const town = db.room(id);
  if (id === hereRoomId) return { ok: false, reason: `You are already in ${town.name}.` };
  return { ok: true, town };
}

/** Read one scroll: it's used up, and you get the landing spot. Null if it can't be used here. */
export function useRecall(player: Player, hereRoomId: string): { roomId: string; x: number; y: number } | null {
  const check = recallCheck(player, hereRoomId);
  if (!check.ok || !player.removeItem(RECALL_SCROLL)) return null;
  return { roomId: check.town.id, ...check.town.town! };
}

/** Rooms on the shortest road between two rooms, through any exit (locks don't count: rides go where you've been). */
export function roomsBetween(fromId: string, toId: string): number {
  if (fromId === toId) return 0;
  const seen = new Set([fromId]);
  let frontier = [fromId];
  for (let steps = 1; frontier.length > 0; steps++) {
    const next: string[] = [];
    for (const id of frontier) {
      for (const exit of db.room(id).exits) {
        if (exit.to === toId) return steps;
        if (!seen.has(exit.to)) {
          seen.add(exit.to);
          next.push(exit.to);
        }
      }
    }
    frontier = next;
  }
  return Infinity;
}

/** Where a lost fight wakes you, and what it cost (Unity: Travel.DeathOf / Die in Rules/Quests.cs). */
export interface Death {
  roomId: string;
  x: number;
  y: number;
  /** By a campfire he has found (false: in a town he has walked into, else the room's `wakeAt`, else the inn). */
  fire: boolean;
  goldLost: number;
}

/** The gold a lost fight takes: a share of what he carries, rounded down (`BALANCE.death.goldLoss`). */
export function deathGoldLoss(gold: number): number {
  return gold > 0 ? Math.floor(gold * BALANCE.death.goldLoss) : 0;
}

/** Design px between a campfire and the hero who wakes by it (the side nearer the room's middle). */
const FIRE_GAP = 90;

/** Where he stands waking by this room's fire. */
export function fireSpot(room: RoomDef): { x: number; y: number } {
  const fire = room.campfire!;
  const w = room.width ?? 1280;
  const x = fire.x <= w / 2 ? fire.x + FIRE_GAP : fire.x - FIRE_GAP;
  return { x, y: Math.min(Math.max(fire.y, room.walk[0]), room.walk[1]) };
}

/** Rooms from `fromId` to every room he can walk to from there (open exits only, `exitOpen`). */
function walkSteps(player: Player, fromId: string): Map<string, number> {
  const steps = new Map([[fromId, 0]]);
  let frontier = [fromId];
  for (let n = 1; frontier.length > 0; n++) {
    const next: string[] = [];
    for (const id of frontier) {
      const room = db.room(id);
      for (const exit of room.exits) {
        if (steps.has(exit.to) || !db.hasRoom(exit.to) || !exitOpen(player, room, exit)) continue;
        steps.set(exit.to, n);
        next.push(exit.to);
      }
    }
    frontier = next;
  }
  return steps;
}

/** Where he stands waking in a town: the inn's spot in its town, else the town's own wake spot, else its landing spot. */
export function townWakeSpot(room: RoomDef): { x: number; y: number } {
  const spot = INN_SPAWN.roomId === room.id ? INN_SPAWN : room.wakeAt?.roomId === room.id ? room.wakeAt : room.town!;
  return { x: spot.x, y: spot.y };
}

/**
 * Where he wakes after losing in `roomId`: at the nearest campfire he has found or town he has walked into, counted in
 * rooms along exits he can walk (a tie goes to the campfire, then to the one nearer his last town, then the first in
 * ROOMS); none: the room's `wakeAt`, else the inn.
 */
export function wakePlace(player: Player, roomId: string): Omit<Death, 'goldLost'> {
  const steps = walkSteps(player, roomId);
  const town = player.data.lastTown;
  const best = ROOMS.filter((r) => (r.campfire || r.town) && player.data.visited.includes(r.id) && steps.has(r.id))
    .map((r, order) => ({ r, order, fire: !!r.campfire, d: steps.get(r.id)!, t: town ? roomsBetween(r.id, town) : 0 }))
    .sort((a, b) => a.d - b.d || Number(b.fire) - Number(a.fire) || a.t - b.t || a.order - b.order)[0];
  if (best) return { roomId: best.r.id, ...(best.fire ? fireSpot(best.r) : townWakeSpot(best.r)), fire: best.fire };
  const wake = db.room(roomId).wakeAt ?? INN_SPAWN;
  return { roomId: wake.roomId, x: wake.x, y: wake.y, fire: false };
}

/**
 * What losing to `monsterId` in `roomId` does, not done yet: where he wakes and the gold it takes (none to a gate guard
 * not beaten yet: that fight is the lesson).
 */
export function deathOf(player: Player, roomId: string, monsterId: string): Death {
  const room = db.room(roomId);
  const lesson = isGuard(room) && roomBoss(player, room) === monsterId;
  return { ...wakePlace(player, roomId), goldLost: lesson ? 0 : deathGoldLoss(player.gold) };
}

/** Do it: the gold goes, HP and MP are full, and the save's place is where he wakes. */
export function applyDeath(player: Player, death: Death): void {
  player.data.gold -= death.goldLost;
  player.restoreFull();
  player.data.location = { roomId: death.roomId, x: death.x, y: death.y };
}

/** Lose to `monsterId` in `roomId` (the bot; the game calls deathOf and applyDeath around its fight record). */
export function die(player: Player, roomId: string, monsterId: string): Death {
  const death = deathOf(player, roomId, monsterId);
  applyDeath(player, death);
  return death;
}

/** A town a driver can take you to, its fare from here, and why you can't go yet (null = you can). */
export interface CoachStop {
  town: RoomDef;
  fare: number;
  reason: string | null;
}

/** Every other town, nearest first, with its fare from the driver's town. */
export function coachStops(player: Player, hereRoomId: string): CoachStop[] {
  return ROOMS.filter((r) => r.town && r.id !== hereRoomId)
    .map((town) => ({ town, fare: roomsBetween(hereRoomId, town.id) * BALANCE.coach.farePerRoom }))
    .sort((a, b) => a.fare - b.fare)
    .map(({ town, fare }) => ({
      town,
      fare,
      reason: !player.data.visited.includes(town.id) ? 'Not reached yet' : player.gold < fare ? 'Not enough gold' : null,
    }));
}

/** Pay the fare: you get the landing spot in that town. Null if the ride isn't possible. */
export function ride(player: Player, hereRoomId: string, townId: string): { roomId: string; x: number; y: number } | null {
  const stop = coachStops(player, hereRoomId).find((s) => s.town.id === townId);
  if (!stop || stop.reason !== null) return null;
  player.data.gold -= stop.fare;
  return { roomId: stop.town.id, ...stop.town.town! };
}
