/**
 * The map's "where do I go" rules through the TypeScript side (src/game/WorldMap.ts: findWay, trackedGoal, the danger marks),
 * run like the other headless checks:
 *   npx rolldown scripts/way_check.ts -p node -f esm -o .sim/way_check.mjs && node .sim/way_check.mjs
 * Each case's answer is checked here and written to unity/Assets/Tests/EditMode/way_cases.json, which the Unity test
 * (WayTests.cs) checks the C# rules against, so the two rule sets cannot drift apart.
 */
import { writeFileSync } from 'node:fs';
import { db } from '../src/data/db';
import { huntDef } from '../src/game/Guild';
import { Player } from '../src/game/Player';
import { acceptQuest } from '../src/game/Quests';
import { visitRoom } from '../src/game/Travel';
import {
  areaMap,
  findWay,
  huntMapGoal,
  roomGoal,
  trackedGoal,
  wayFirstStep,
  wayLine,
  wayPage,
  waySteps,
  type MapGoal,
} from '../src/game/WorldMap';

const OUT = 'unity/Assets/Tests/EditMode/way_cases.json';

/** A level 2 warrior who walked the prologue road into Brindlemoor (gate guard beaten), plus `more` rooms. */
function hero(more: string[] = [], gate = true): Player {
  const p = Player.createNew('Way', 'warrior');
  for (const id of ['road_cart', 'road_mill', 'road_gate', 'brindlemoor', 'thornwood_path', ...more]) visitRoom(p, id);
  if (gate) p.data.guardsBeaten.push('road_gate');
  p.addXp(60);
  return p;
}

const hunt = (key: string): MapGoal => huntMapGoal(huntDef(key)!);

interface Case {
  name: string;
  setup: string;
  here: string;
  goal: string;
  make: () => { p: Player; goal: MapGoal };
  want: { page: string; target: string | null; stop: string | null; next: string | null; steps: number; shut: boolean; first: string | null };
}

const BASE = 'base';
const CASES: Case[] = [
  {
    name: 'target on this page',
    setup: BASE,
    here: 'brindlemoor',
    goal: 'hunt:elite:mossling',
    make: () => ({ p: hero(), goal: hunt('elite:mossling') }),
    want: { page: 'thornwood', target: 'thornwood_path', stop: null, next: null, steps: 1, shut: false, first: 'thornwood_path' },
  },
  {
    name: 'two rooms away',
    setup: 'oak',
    here: 'brindlemoor',
    goal: 'room:fallen_oak',
    make: () => ({ p: hero(['fallen_oak']), goal: roomGoal('fallen_oak', 'Fallen Oak') }),
    want: { page: 'thornwood', target: 'fallen_oak', stop: null, next: null, steps: 2, shut: false, first: 'thornwood_path' },
  },
  {
    name: 'target on another page',
    setup: 'fen2',
    here: 'reedwatch',
    goal: 'hunt:kill:mossling',
    make: () => ({ p: hero(['fen_road', 'reedwatch']), goal: hunt('kill:mossling') }),
    want: { page: 'thornwood', target: 'thornwood_path', stop: null, next: null, steps: 3, shut: false, first: 'fen_road' },
  },
  {
    name: 'not known yet: the Fen next door',
    setup: BASE,
    here: 'brindlemoor',
    goal: 'hunt:gather:fen',
    make: () => ({ p: hero(), goal: hunt('gather:fen') }),
    want: { page: 'thornwood', target: null, stop: 'brindlemoor', next: 'fen_road', steps: -1, shut: false, first: 'fen_road' },
  },
  {
    name: 'not known yet: deep in the Fen',
    setup: BASE,
    here: 'thornwood_path',
    goal: 'hunt:gather:causeway',
    make: () => ({ p: hero(), goal: hunt('gather:causeway') }),
    want: { page: 'thornwood', target: null, stop: 'brindlemoor', next: 'fen_road', steps: -1, shut: false, first: 'brindlemoor' },
  },
  {
    name: 'behind a shut exit (a boss not beaten)',
    setup: 'bog',
    here: 'bog_hollow',
    goal: 'room:stormlit_flats',
    make: () => ({
      p: hero(['fen_road', 'reedwatch', 'sunken_causeway', 'whispering_reeds', 'stilt_village', 'bog_hollow']),
      goal: roomGoal('stormlit_flats', 'Stormlit Flats'),
    }),
    want: { page: 'fen', target: null, stop: 'bog_hollow', next: 'stormlit_flats', steps: -1, shut: true, first: 'stormlit_flats' },
  },
  {
    name: 'behind a shut exit (the gate guard)',
    setup: 'gate',
    here: 'road_gate',
    goal: 'room:thornwood_path',
    make: () => {
      const p = Player.createNew('Way', 'warrior');
      for (const id of ['road_cart', 'road_mill', 'road_gate']) visitRoom(p, id);
      return { p, goal: roomGoal('thornwood_path', 'Thornwood Path') };
    },
    want: { page: 'road', target: null, stop: 'road_gate', next: 'brindlemoor', steps: -1, shut: true, first: 'brindlemoor' },
  },
  {
    name: 'already in the target room',
    setup: BASE,
    here: 'thornwood_path',
    goal: 'hunt:kill:mossling',
    make: () => ({ p: hero(), goal: hunt('kill:mossling') }),
    want: { page: 'thornwood', target: 'thornwood_path', stop: null, next: null, steps: 0, shut: false, first: null },
  },
  {
    name: 'a visited target wins over a nearer one never seen',
    setup: 'oak',
    here: 'brindlemoor',
    goal: 'rooms:fen_road,fallen_oak',
    make: () => ({ p: hero(['fallen_oak']), goal: { label: 'Either', isTarget: (r) => r.id === 'fen_road' || r.id === 'fallen_oak' } }),
    want: { page: 'thornwood', target: 'fallen_oak', stop: null, next: null, steps: 2, shut: false, first: 'thornwood_path' },
  },
];

const failures: string[] = [];
const results: Record<string, unknown>[] = [];
for (const c of CASES) {
  const { p, goal } = c.make();
  const way = findWay(p, c.here, goal);
  if (!way) {
    failures.push(`${c.name}: no way`);
    continue;
  }
  const got = { page: wayPage(way), target: way.target, stop: way.stop, next: way.next, steps: waySteps(way), shut: way.shut, first: wayFirstStep(way) };
  for (const k of Object.keys(c.want) as (keyof Case['want'])[])
    if (got[k] !== c.want[k]) failures.push(`${c.name}: ${k} ${String(got[k])}, want ${String(c.want[k])}`);
  results.push({ name: c.name, setup: c.setup, here: c.here, goal: c.goal, ...got, rooms: way.rooms, full: way.full, line: wayLine(way, goal) });
  console.log(`${c.name.padEnd(48)} ${wayLine(way, goal)}  [${way.rooms.join(' > ')}]`);
}

// The tracked goal: the story quest first, then the hunts.
{
  const p = hero();
  p.data.guild.hunts.push({ key: 'elite:mossling', count: 0 });
  let goal = trackedGoal(p);
  if (goal?.label !== 'Hand in' && goal?.label !== huntMapGoal(huntDef('elite:mossling')!).label) failures.push(`tracked with a hunt only: ${goal?.label}`);
  acceptQuest(p, db.quest('heart_of_thorns'));
  goal = trackedGoal(p);
  const way = goal ? findWay(p, 'brindlemoor', goal) : null;
  if (goal?.label !== 'Heart of Thorns') failures.push(`tracked: ${goal?.label}, want Heart of Thorns`);
  if (!way || wayFirstStep(way) !== 'thornwood_path') failures.push(`tracked first step: ${way ? wayFirstStep(way) : 'none'}`);
  results.push({ name: 'tracked', label: goal?.label, first: way ? wayFirstStep(way) : null, line: way && goal ? wayLine(way, goal) : null });
  console.log(`tracked: ${goal?.label} -> ${way && goal ? wayLine(way, goal) : 'none'}`);
}

// The danger marks at Lv 2 on the Brindlemoor page: the Fen and the Frostfangs (both other pages, so arrows off the page).
{
  const p = hero();
  const map = areaMap(p, 'thornwood', 'brindlemoor');
  const marks: Record<string, number> = {};
  for (const s of map.stubs) if (s.danger) marks[s.to] = s.danger;
  for (const n of map.nodes) if (n.danger) marks[n.room.id] = n.danger;
  if (marks.fen_road !== 6) failures.push(`danger fen_road ${marks.fen_road}`);
  if (marks.frostfang_pass !== 10) failures.push(`danger frostfang_pass ${marks.frostfang_pass}`);
  if (marks.thornwood_path) failures.push('thornwood_path marked as dangerous');
  results.push({ name: 'danger', level: p.level, marks });
  console.log(`danger at Lv ${p.level}: ${JSON.stringify(marks)}`);
}

writeFileSync(OUT, JSON.stringify(results, null, 2) + '\n');
console.log(`${results.length} results written to ${OUT}`);
if (failures.length) {
  console.log(`FAILED:\n  ${failures.join('\n  ')}`);
  process.exit(1);
}
console.log('all way checks pass');
