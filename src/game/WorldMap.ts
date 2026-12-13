import { db } from '../data/db';
import { MAP_AREAS } from '../data/map';
import type { MapAreaDef, QuestDef, RoomDef, RoomExit } from '../data/types';
import { ROOMS } from '../data/world';
import { activeHunts, anyHuntReady, huntGoal, huntTargets, type Hunt } from './Guild';
import type { Player } from './Player';
import { activeQuests, nextBoss, questPrep, questStatus, questWaitingOnRank, type QuestStatus } from './Quests';
import { dangerLevel, exitHidden, exitOpen } from './Travel';

/**
 * What the map shows, kept free of Phaser. Visited rooms show in full; rooms next to them show as "?";
 * the rest stay hidden. Exits to another map page become arrows off the node.
 */

export type MapIcon = 'town' | 'boss' | 'campfire';

/**
 * '!' a quest to pick up here, '?' a quest (or a Guild hunt, at a clerk) to turn in here, 'target' what an active quest
 * or hunt asks you to fight is here.
 */
export type MapQuestMark = '!' | '?' | 'target' | null;

export interface MapNode {
  room: RoomDef;
  /** Grid spot from the room's data. */
  x: number;
  y: number;
  visited: boolean;
  here: boolean;
  icons: MapIcon[];
  quest: MapQuestMark;
  /** The level the room's area starts at when that is far above the hero's (`dangerLevel`), else 0. */
  danger: number;
}

export interface MapLink {
  a: MapNode;
  b: MapNode;
  /** False while a quest still blocks the way (thorns, a barricade...). */
  open: boolean;
}

/** An exit from this page to another one. */
export interface MapStub {
  from: MapNode;
  /** The room it leads to. */
  to: string;
  side: RoomExit['side'];
  /** The room it leads to, or "?" if you haven't been there. */
  label: string;
  area: MapAreaDef;
  open: boolean;
  /** That room's danger level (`dangerLevel`), else 0. */
  danger: number;
}

/** What a map is opened for (a hunt, a quest, a person to see): its words and the rooms that count as there. */
export interface MapGoal {
  label: string;
  isTarget: (room: RoomDef) => boolean;
}

/** A hunt: where its monsters roam; once done, any Guild Clerk. */
export function huntMapGoal(h: Hunt, ready = false): MapGoal {
  if (ready) return { label: 'Hand in', isTarget: (r) => r.npcs.some((n) => n.role.kind === 'guild') };
  return { label: huntGoal(h), isTarget: (r) => huntRoom(h, r) };
}

/** A story quest: where its monster is (its boss room, or rooms whose monsters include it); once done, its giver. */
export function questMapGoal(quest: QuestDef, status: QuestStatus): MapGoal {
  if (status === 'ready') return personGoal(quest.giver, giverName(quest));
  const id = quest.objective.kind === 'kill' ? quest.objective.monsterId : undefined;
  return {
    label: quest.name,
    isTarget: (r) => !!id && (r.boss?.monsterId === id || (!!r.monsterCount && !!r.zoneId && db.zone(r.zoneId).encounters.some((e) => e.monsterId === id))),
  };
}

/** The room a person stands in. */
export function personGoal(npcId: string, label: string): MapGoal {
  return { label, isTarget: (r) => r.npcs.some((n) => n.id === npcId) };
}

/** One room. */
export function roomGoal(roomId: string, label: string): MapGoal {
  return { label, isTarget: (r) => r.id === roomId };
}

function giverName(quest: QuestDef): string {
  for (const r of ROOMS) for (const n of r.npcs) if (n.id === quest.giver) return n.name;
  return 'the quest giver';
}

/** A room where this hunt can be done: its monster lives there (any monster in its zone, for a gather hunt). */
export function huntRoom(h: Hunt, room: RoomDef): boolean {
  if (!room.monsterCount || !room.zoneId) return false;
  return h.kind === 'gather' ? room.zoneId === h.zoneId : db.zone(room.zoneId).encounters.some((e) => e.monsterId === h.monsterId);
}

/**
 * The way from the hero's room to a goal (`findWay`), counted in rooms. Found when the room it leads to has been visited;
 * else it ends at the last visited room on the way (`stop`), with `next` the room past it.
 */
export interface MapWay {
  /** From the hero's room (first) to the target when found, else to `stop`. */
  rooms: string[];
  /** The whole way from here, past what is known (the exit to take from here is its second room). */
  full: string[];
  /** The visited room the way leads to; null when not found yet. */
  target: string | null;
  /** Not found: the last visited room on the way (the map's arrow), and the room past it. */
  stop: string | null;
  next: string | null;
  /** The way runs through an exit that is shut for now (a guard, a boss not beaten). */
  shut: boolean;
}

/** Rooms from here to the target (0: you are in it); -1 when not found. */
export function waySteps(way: MapWay): number {
  return way.target ? way.rooms.length - 1 : -1;
}

/** The room to walk into next from here, or null (already there). */
export function wayFirstStep(way: MapWay): string | null {
  return way.full.length > 1 ? way.full[1] : null;
}

/** The map page to open on: the target's, else the stop's. */
export function wayPage(way: MapWay): string {
  return areaOf(way.target ?? way.stop!).id;
}

/** Shortest ways from `here` over exits that are there (not hidden) and, with `openOnly`, open: each room's previous room, in the order reached. */
function spread(player: Player, here: string, openOnly: boolean): { order: string[]; from: Map<string, string | null> } {
  const from = new Map<string, string | null>([[here, null]]);
  const order = [here];
  for (let i = 0; i < order.length; i++) {
    const room = db.room(order[i]);
    for (const exit of room.exits) {
      if (from.has(exit.to) || !db.hasRoom(exit.to) || exitHidden(player, exit)) continue;
      if (openOnly && !exitOpen(player, room, exit)) continue;
      from.set(exit.to, room.id);
      order.push(exit.to);
    }
  }
  return { order, from };
}

function pathTo(from: Map<string, string | null>, to: string): string[] {
  const path: string[] = [];
  for (let id: string | null = to; id !== null; id = from.get(id) ?? null) path.push(id);
  return path.reverse();
}

/**
 * The way from `here` to the goal, counted in rooms, over exits the hero may use (`exitOpen`). A target room the hero has
 * been to wins over a nearer one never seen. Not been to any: the way to the nearest stops at the last visited room on it.
 * No open way at all: the way through shut exits, flagged `shut`, stopping before the first shut one. Null when no room counts.
 */
export function findWay(player: Player, here: string, goal: MapGoal): MapWay | null {
  const visited = new Set([...player.data.visited, here]);
  let { order, from } = spread(player, here, true);
  const hits = order.filter((id) => goal.isTarget(db.room(id)));
  const known = hits.find((id) => visited.has(id));
  if (known) {
    const path = pathTo(from, known);
    return { rooms: path, full: path, target: known, stop: null, next: null, shut: false };
  }
  let shut = false;
  let to: string | undefined = hits[0];
  if (!to) {
    ({ order, from } = spread(player, here, false));
    to = order.find((id) => goal.isTarget(db.room(id)));
    if (!to) return null;
    shut = true;
  }
  const full = pathTo(from, to);
  // How far the way is known: up to the last visited room, and never past a shut exit.
  let stop = 0;
  for (let i = 0; i < full.length; i++) {
    if (i > 0 && shut) {
      const prev = db.room(full[i - 1]);
      if (!prev.exits.some((e) => e.to === full[i] && exitOpen(player, prev, e))) break;
    }
    if (visited.has(full[i])) stop = i;
  }
  return { rooms: full.slice(0, stop + 1), full, target: null, stop: full[stop], next: stop + 1 < full.length ? full[stop + 1] : null, shut };
}

/**
 * The goal a room's exits point toward (the gold mark on the way's exit): the first story quest on the tracker, else the
 * first hunt, else the next story boss (unless a Guild rank is in its way), else the seller to stock up at. Null with nothing to do.
 */
export function trackedGoal(player: Player): MapGoal | null {
  const quests = activeQuests(player);
  if (quests.length > 0) return questMapGoal(quests[0].quest, quests[0].status);
  const hunts = activeHunts(player);
  if (hunts.length > 0) return huntMapGoal(hunts[0].hunt, hunts[0].ready);
  const next = player.data.lastTown && !questWaitingOnRank(player) ? nextBoss(player) : null;
  if (next) return roomGoal(next.roomId, next.monster.name);
  const prep = questPrep(player);
  if (!prep) return null;
  const npc = db.room(prep.roomId).npcs.find((n) => n.id === prep.npcId)!;
  return personGoal(prep.npcId, npc.name);
}

const roomsText = (n: number) => (n === 1 ? '1 room' : `${n} rooms`);

/**
 * Where, in a few words: "Thornwood Path, 2 rooms" (`fromHere` adds "from here"), "Thornwood Path, you are here",
 * "past Brindlemoor, not found yet", "past Bog Hollow, the way is shut for now", "not found yet".
 */
export function wayShort(way: MapWay | null, fromHere = false): string {
  if (!way) return 'not found yet';
  if (way.target) {
    const steps = waySteps(way);
    const name = db.room(way.target).name;
    return steps === 0 ? `${name}, you are here` : `${name}, ${roomsText(steps)}${fromHere ? ' from here' : ''}`;
  }
  return `past ${db.room(way.stop!).name}, ${way.shut ? 'the way is shut for now' : 'not found yet'}`;
}

/** Where the goal is, for the map's footer: "Elite Mossling: Thornwood Path, 2 rooms from here". */
export function wayLine(way: MapWay | null, goal: MapGoal): string {
  return `${goal.label}: ${wayShort(way, true)}`;
}

export interface AreaMap {
  area: MapAreaDef;
  nodes: MapNode[];
  links: MapLink[];
  stubs: MapStub[];
  /** Grid bounds of every room on the page, found or not, so the layout never shifts as you explore. */
  bounds: { minX: number; maxX: number; minY: number; maxY: number };
}

/** A sealed back or down exit isn't drawn in the room until its quest can be picked up, so the map hides it too. */
function exitVisible(player: Player, exit: RoomExit): boolean {
  if (exit.side !== 'back' && exit.side !== 'down') return true;
  return !exitHidden(player, exit);
}

/** Rooms on the map: everywhere you've been, plus the rooms one step from there. */
function shownRooms(player: Player, here: string): Set<string> {
  const visited = new Set([...player.data.visited, here]);
  const shown = new Set(visited);
  for (const id of visited) {
    if (!db.hasRoom(id)) continue;
    for (const exit of db.room(id).exits) if (exitVisible(player, exit)) shown.add(exit.to);
  }
  return shown;
}

function questMark(player: Player, room: RoomDef, focus?: MapGoal): MapQuestMark {
  // One goal's map: only its rooms are marked.
  if (focus) return focus.isTarget(room) ? 'target' : null;
  const npcs = new Set(room.npcs.map((n) => n.id));
  if (room.npcs.some((n) => n.role.kind === 'guild') && anyHuntReady(player)) return '?';
  let mark: MapQuestMark = null;
  for (const quest of db.quests()) {
    const status = questStatus(player, quest);
    if (npcs.has(quest.giver) && status === 'ready') return '?';
    if (npcs.has(quest.giver) && status === 'available') mark = '!';
    if (mark || status !== 'active' || quest.objective.kind !== 'kill' || !quest.objective.monsterId) continue;
    const id = quest.objective.monsterId;
    const here = room.boss?.monsterId === id || (!!room.monsterCount && !!room.zoneId && db.zone(room.zoneId).encounters.some((e) => e.monsterId === id));
    if (here) mark = 'target';
  }
  if (mark || !room.monsterCount || !room.zoneId) return mark;
  // Guild hunts: the monsters they want roam here, or it's a gather hunt's area.
  const hunts = huntTargets(player);
  const zone = db.zone(room.zoneId);
  if (hunts.zones.has(zone.id) || zone.encounters.some((e) => hunts.monsters.has(e.monsterId))) return 'target';
  return mark;
}

/** Map pages with at least one room you've been to. */
export function knownAreas(player: Player, here: string): MapAreaDef[] {
  const visited = new Set([...player.data.visited, here]);
  return MAP_AREAS.filter((a) => ROOMS.some((r) => r.map.area === a.id && visited.has(r.id)));
}

export function areaOf(roomId: string): MapAreaDef {
  const id = db.room(roomId).map.area;
  return MAP_AREAS.find((a) => a.id === id)!;
}

/** One map page as the player knows it. `here` is the room they stand in; with `focus`, only that goal's rooms are marked. */
export function areaMap(player: Player, areaId: string, here: string, focus?: MapGoal): AreaMap {
  const area = MAP_AREAS.find((a) => a.id === areaId)!;
  const rooms = ROOMS.filter((r) => r.map.area === areaId);
  const shown = shownRooms(player, here);
  const visited = new Set([...player.data.visited, here]);

  const nodes: MapNode[] = rooms
    .filter((r) => shown.has(r.id))
    .map((room) => {
      const known = visited.has(room.id);
      const icons: MapIcon[] = [];
      if (known && room.town) icons.push('town');
      if (known && room.boss) icons.push('boss');
      if (known && room.campfire) icons.push('campfire');
      return { room, x: room.map.x, y: room.map.y, visited: known, here: room.id === here, icons, quest: questMark(player, room, focus), danger: dangerLevel(player, room.id) };
    });
  const byId = new Map(nodes.map((n) => [n.room.id, n]));

  const links: MapLink[] = [];
  const stubs: MapStub[] = [];
  const linked = new Set<string>();
  for (const node of nodes) {
    if (!node.visited) continue;
    for (const exit of node.room.exits) {
      if (!exitVisible(player, exit)) continue;
      const open = exitOpen(player, node.room, exit);
      const target = db.room(exit.to);
      if (target.map.area !== areaId) {
        stubs.push({ from: node, to: target.id, side: exit.side, label: visited.has(target.id) ? target.name : '?', area: areaOf(target.id), open, danger: dangerLevel(player, target.id) });
        continue;
      }
      const other = byId.get(exit.to);
      const key = [node.room.id, exit.to].sort().join('|');
      if (!other || linked.has(key)) continue;
      linked.add(key);
      links.push({ a: node, b: other, open });
    }
  }

  const xs = rooms.map((r) => r.map.x);
  const ys = rooms.map((r) => r.map.y);
  return { area, nodes, links, stubs, bounds: { minX: Math.min(...xs), maxX: Math.max(...xs), minY: Math.min(...ys), maxY: Math.max(...ys) } };
}
