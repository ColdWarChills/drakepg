/**
 * A lost fight costs something (his note 7, 2026-12-07; src/game/Travel.ts deathOf / die): where he wakes and the gold it
 * takes, through the TypeScript rules. Run like the other headless checks:
 *   npx rolldown scripts/death_check.ts -p node -f esm -o .sim/death_check.mjs && node .sim/death_check.mjs
 * Each case is checked here and written to unity/Assets/Tests/EditMode/death_cases.json, which the Unity test
 * (DeathCostTests.cs) checks the C# rules against, so the two rule sets cannot drift apart.
 */
import { writeFileSync } from 'node:fs';
import { BALANCE } from '../src/config';
import { Player } from '../src/game/Player';
import { deathGoldLoss, deathOf, die, fireSpot, roomBoss, townWakeSpot, visitRoom, type Death } from '../src/game/Travel';
import { INN_SPAWN, ROOMS } from '../src/data/world';
import { db } from '../src/data/db';

const OUT = 'unity/Assets/Tests/EditMode/death_cases.json';

const ROAD = ['road_cart', 'road_mill', 'road_gate'];
const CH1 = [...ROAD, 'brindlemoor', 'thornwood_path', 'fallen_oak', 'woodcutters_clearing', 'thornwood_deep'];
const FEN = ['fen_road', 'reedwatch', 'sunken_causeway', 'whispering_reeds', 'stilt_village', 'bog_hollow'];
const NORTH = ['frostfang_pass', 'hearthold', 'windscour_ridge', 'steamvent_caves', 'hot_springs', 'high_trail', 'rangers_lookout'];

/** The heroes the cases start from: the rooms walked in that order (the last town walked into is the last town). */
const SETUPS: Record<string, { rooms: string[]; gate: boolean }> = {
  // A new hero on the prologue road, the gate guard not beaten.
  road: { rooms: ROAD, gate: false },
  // Into the Thornwood as far as Deep Thornwood, no campfire found (Hunters' Camp is a side room he walked past).
  ch1: { rooms: CH1, gate: true },
  // The same, Hunters' Camp found.
  camp: { rooms: [...CH1, 'hunters_camp'], gate: true },
  // Up to the Thornheart: Briar Wall's fire found too.
  briar: { rooms: [...CH1, 'hunters_camp', 'briar_wall', 'thornheart_hollow'], gate: true },
  // Chapter 2 to the Bogmother (last town Reedwatch).
  fen: { rooms: [...CH1, 'hunters_camp', 'briar_wall', 'thornheart_hollow', ...FEN], gate: true },
  // Chapter 3 to the Old One, both fires two rooms from Windscour Ridge.
  north: { rooms: [...CH1, 'hunters_camp', 'briar_wall', ...NORTH], gate: true },
};

function hero(setup: string, gold: number): Player {
  const s = SETUPS[setup];
  const p = Player.createNew('Death', 'warrior');
  for (const id of s.rooms) visitRoom(p, id);
  if (s.gate) p.data.guardsBeaten.push('road_gate');
  p.data.gold = gold;
  return p;
}

/** The monster he lost to: the room's boss, else one of its zone's. */
function monsterIn(p: Player, roomId: string): string {
  const room = db.room(roomId);
  return roomBoss(p, room) ?? (room.zoneId ? db.zone(room.zoneId).encounters[0]?.monsterId ?? 'mossling' : 'mossling');
}

interface Case {
  name: string;
  setup: string;
  room: string;
  gold: number;
  monster?: string;
  want: Death;
}

const failures: string[] = [];
let checks = 0;
function check(ok: boolean, what: string): void {
  checks++;
  if (!ok) failures.push(what);
}

const cases: Case[] = [];
function add(name: string, setup: string, room: string, gold: number, expect: Partial<Death>, monster?: string): void {
  const p = hero(setup, gold);
  const m = monster ?? monsterIn(p, room);
  const want = deathOf(p, room, m);
  for (const [k, v] of Object.entries(expect)) check((want as unknown as Record<string, unknown>)[k] === v, `${name}: ${k} ${JSON.stringify((want as unknown as Record<string, unknown>)[k])}, want ${JSON.stringify(v)}`);
  cases.push({ name, setup, room, gold, monster: m, want });
}

// Where he wakes.
add('no fire found: Brindlemoor, by the inn as before', 'ch1', 'thornwood_deep', 100, { roomId: 'brindlemoor', x: INN_SPAWN.x, y: INN_SPAWN.y, fire: false, goldLost: 10 });
add('Hunters Camp found: there (Brindlemoor as far, the fire wins the tie)', 'camp', 'thornwood_deep', 100, { roomId: 'hunters_camp', fire: true });
add('a nearer fire not found yet is ignored', 'camp', 'woodcutters_clearing', 100, { roomId: 'hunters_camp', fire: true });
add('the nearest of two found', 'briar', 'thornwood_deep', 100, { roomId: 'briar_wall', fire: true });
add('a town and a fire both next door: the fire', 'briar', 'thornwood_path', 100, { roomId: 'hunters_camp', fire: true });
add('a boss room: the fire before it', 'briar', 'thornheart_hollow', 100, { roomId: 'briar_wall', fire: true });
add('the Bogmother: Stilt Village', 'fen', 'bog_hollow', 100, { roomId: 'stilt_village', fire: true });
add('Fen Road: a town next door, not the camp three rooms back (two towns: his last one)', 'fen', 'fen_road', 100, { roomId: 'reedwatch', fire: false });
add('Fen Road before Reedwatch: Brindlemoor next door', 'camp', 'fen_road', 100, { roomId: 'brindlemoor', x: INN_SPAWN.x, fire: false });
add('Frostfang Pass: Hearthold next door, not the camp', 'north', 'frostfang_pass', 100, { roomId: 'hearthold', fire: false });
add('the road: no fire, no town, where it wakes today', 'road', 'road_mill', 30, { roomId: 'road_cart', fire: false, goldLost: 3 });
add('Windscour Ridge: Hearthold next door before the fires two rooms off', 'north', 'windscour_ridge', 100, { roomId: 'hearthold', fire: false });
add('the High Trail: the Lookout', 'north', 'high_trail', 100, { roomId: 'rangers_lookout', fire: true });
// The gold.
add('0 gold', 'camp', 'fallen_oak', 0, { goldLost: 0 });
add('9 gold', 'camp', 'fallen_oak', 9, { goldLost: 0 });
add('10 gold', 'camp', 'fallen_oak', 10, { goldLost: 1 });
add('70 gold', 'camp', 'fallen_oak', 70, { goldLost: 7 });
add('109 gold', 'camp', 'fallen_oak', 109, { goldLost: 10 });
add('1234 gold', 'camp', 'fallen_oak', 1234, { goldLost: 123 });
// The gate guard's lesson costs nothing; a monster on the road still costs its share.
add('the gate guard (the lesson): no gold', 'road', 'road_gate', 30, { roomId: 'road_gate', fire: false, goldLost: 0 });
add('a road monster in the gate room', 'road', 'road_gate', 30, { roomId: 'road_gate', goldLost: 3 }, 'mossling');

// The share itself.
for (const [gold, lost] of [[0, 0], [9, 0], [10, 1], [30, 3], [70, 7], [109, 10], [-5, 0]] as const)
  check(deathGoldLoss(gold) === lost, `deathGoldLoss(${gold}) = ${deathGoldLoss(gold)}, want ${lost}`);
check(BALANCE.death.goldLoss === 0.1, 'BALANCE.death.goldLoss is 0.1');

// die() does what deathOf says: the gold goes, HP and MP are full, the save's place is the wake spot.
{
  const p = hero('camp', 120);
  p.data.hp = 0;
  p.data.mp = 1;
  const d = die(p, 'thornwood_deep', 'barkshell_beetle');
  check(p.gold === 108 && d.goldLost === 12, `die: gold ${p.gold}`);
  check(p.data.hp === p.maxHp && p.data.mp === p.maxMp, 'die: HP and MP full');
  check(p.data.location.roomId === 'hunters_camp' && p.data.location.x === d.x && p.data.location.y === d.y, 'die: the save wakes by the fire');
}

// Every campfire room's wake spot is inside the room and on its ground, beside the fire.
const fires = ROOMS.filter((r) => r.campfire);
for (const r of fires) {
  const s = fireSpot(r);
  const w = r.width ?? 1280;
  check(s.x > 60 && s.x < w - 60, `${r.id}: wake x ${s.x} off the room`);
  check(s.y >= r.walk[0] && s.y <= r.walk[1], `${r.id}: wake y ${s.y} off the ground`);
  check(Math.abs(s.x - r.campfire!.x) === 90, `${r.id}: wake spot not beside the fire`);
}

// Every town's wake spot (and every room's `wakeAt`) is on the ground and clear of the people standing there.
const PERSON_GAP = 90;
const wakeSpots = [
  ...ROOMS.filter((r) => r.town).map((r) => ({ roomId: r.id, ...townWakeSpot(r) })),
  ...ROOMS.flatMap((r) => (r.wakeAt ? [r.wakeAt] : [])),
].filter((s, i, all) => all.findIndex((o) => o.roomId === s.roomId && o.x === s.x && o.y === s.y) === i);
for (const s of wakeSpots) {
  const room = db.room(s.roomId);
  check(s.y >= room.walk[0] && s.y <= room.walk[1], `${s.roomId}: wake y ${s.y} off the ground`);
  for (const n of room.npcs ?? []) check(Math.abs(n.x - s.x) >= PERSON_GAP, `${s.roomId}: wake spot x ${s.x} on ${n.id} (x ${n.x})`);
}
console.log(`wake spots: ${wakeSpots.map((s) => `${s.roomId} (${s.x}, ${s.y})`).join(', ')}`);

// Every story boss room has a campfire room next door (walked through on the way in); the gate guard has none.
const bossRooms = ROOMS.filter((r) => r.boss);
const noFire = bossRooms.filter((r) => !r.exits.some((e) => db.room(e.to).campfire)).map((r) => r.id);
check(noFire.join(',') === 'road_gate', `boss rooms with no campfire next door: ${noFire.join(', ')}`);

writeFileSync(OUT, JSON.stringify({ setups: SETUPS, cases }, null, 1) + '\n');
console.log(`death_check: ${checks} checks, ${failures.length} failed; ${cases.length} cases -> ${OUT}`);
console.log(`boss rooms with no campfire next door: ${noFire.join(', ') || 'none'}`);
for (const c of cases) console.log(`  ${c.name}: ${c.room} -> ${c.want.roomId} (${c.want.x}, ${c.want.y}) fire ${c.want.fire}, lost ${c.want.goldLost} of ${c.gold}`);
for (const f of failures) console.log('FAIL ' + f);
if (failures.length > 0) process.exit(1);
