/**
 * The kept saves through the TypeScript loader (`npm run saves`; docs/SAVE_FORMAT.md). One save per version the Unity
 * game can read sits in unity/Assets/Tests/EditMode/Saves/ (v15.json ...), each in the shape that version wrote. Every
 * one must load, keep everything the player owns, and give exactly the hero in Saves/expected/ — the same file the
 * Unity test (SaveFormatTests.cs) checks the C# loader against, so the two loaders are proven to agree.
 *
 * `npm run saves -- --update` rewrites Saves/expected/ from this loader: only when game data or a save rule changed on
 * purpose, and read the diff before keeping it.
 */
import { existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { SAVE_VERSION } from '../src/config';
import { db } from '../src/data/db';
import { levelBookDue } from '../src/game/Books';
import { ALL_SLOTS } from '../src/game/Items';
import { Player, type PlayerData } from '../src/game/Player';
import { readSave } from '../src/game/SaveSystem';

const DIR = 'unity/Assets/Tests/EditMode/Saves';
const update = process.argv.includes('--update');

type Json = null | boolean | number | string | Json[] | { [k: string]: Json };
type Obj = Record<string, any>;

const failures: string[] = [];
let checks = 0;
function check(ok: boolean, what: string): void {
  checks++;
  if (!ok) failures.push(what);
}

const read = (path: string) => JSON.parse(readFileSync(path, 'utf8'));
const fields = read(`${DIR}/fields.json`) as Record<string, Record<string, number> | string>;
const table = (name: string) => fields[name] as Record<string, number>;
const oldLevelSkills = read(`${DIR}/v15_level_skills.json`) as Record<string, Record<string, number> | string>;

/** Leave out nulls, sort keys: the two loaders write the same hero in different forms (C# leaves null fields out, keeps empty slots). */
function normalize(v: unknown): Json {
  if (Array.isArray(v)) return v.map(normalize);
  if (v && typeof v === 'object') {
    const out: Record<string, Json> = {};
    for (const k of Object.keys(v).sort()) {
      const x = (v as Obj)[k];
      if (x !== null && x !== undefined) out[k] = normalize(x);
    }
    return out;
  }
  return v as Json;
}

/** Paths where two heroes differ (numbers compared as numbers, arrays in order). */
function diff(a: unknown, b: unknown, path = '', out: string[] = []): string[] {
  if (out.length >= 12) return out;
  if (Array.isArray(a) && Array.isArray(b)) {
    if (a.length !== b.length) out.push(`${path}: ${a.length} entries vs ${b.length}`);
    for (let i = 0; i < Math.min(a.length, b.length); i++) diff(a[i], b[i], `${path}[${i}]`, out);
  } else if (a && b && typeof a === 'object' && typeof b === 'object' && !Array.isArray(a) && !Array.isArray(b)) {
    for (const k of new Set([...Object.keys(a), ...Object.keys(b)])) diff((a as Obj)[k], (b as Obj)[k], path ? `${path}.${k}` : k, out);
  } else if (a !== b) {
    out.push(`${path}: ${JSON.stringify(a)} vs ${JSON.stringify(b)}`);
  }
  return out;
}

const STONES = ['stone_of_might', 'stone_of_precision', 'stone_of_warding', 'stone_of_vigor'];
const gearSame = (a: Obj, b: Obj | null | undefined) => !!b && diff(normalize(a), normalize(b)).length === 0;

/** Plain checks that nothing a player owns is lost between the raw file (version n) and the loaded hero. */
function nothingLost(n: number, raw: Obj, data: PlayerData): void {
  const t = `v${n}`;
  check(data.name === raw.name, `${t}: name ${raw.name} -> ${data.name}`);
  check(data.level === raw.level, `${t}: level ${raw.level} -> ${data.level}`);
  check(data.xp === raw.xp, `${t}: xp ${raw.xp} -> ${data.xp}`);
  const stones = n < 18 ? (raw.inventory as Obj[]).filter((e) => STONES.includes(e.itemId)).reduce((s, e) => s + e.qty, 0) : 0;
  check(data.gold === raw.gold + stones * 30, `${t}: gold ${raw.gold} + ${stones} stones x 30 -> ${data.gold}`);
  check(data.classId === raw.classId, `${t}: class ${raw.classId} -> ${data.classId}`);
  check(data.location.roomId === raw.location.roomId, `${t}: location ${raw.location.roomId} -> ${data.location.roomId}`);
  check(data.lastTown === raw.lastTown, `${t}: last town ${raw.lastTown} -> ${data.lastTown}`);
  // Every gear piece by uid, in the same place, with its rolls, sigil, mods, smith plus and reworks.
  for (const [slot, g] of Object.entries(raw.equipment as Obj)) {
    if (!g) continue;
    check(gearSame(g, (data.equipment as Obj)[slot]), `${t}: worn ${slot} ${g.uid} ${g.itemId} ${JSON.stringify(g.rolls)} -> ${JSON.stringify((data.equipment as Obj)[slot])}`);
  }
  for (const g of raw.gear as Obj[]) check(gearSame(g, data.gear.find((x) => x.uid === g.uid)), `${t}: bag gear ${g.uid} ${g.itemId} lost or changed`);
  for (const g of (raw.bank?.gear ?? []) as Obj[]) check(gearSame(g, data.bank.gear.find((x) => x.uid === g.uid)), `${t}: bank gear ${g.uid} lost or changed`);
  // Bag and bank stacks (roll stones are paid back instead).
  for (const e of raw.inventory as Obj[]) {
    if (STONES.includes(e.itemId)) continue;
    check(data.inventory.find((x) => x.itemId === e.itemId)?.qty === e.qty, `${t}: bag ${e.itemId} x${e.qty} lost`);
  }
  check(!data.inventory.some((e) => STONES.includes(e.itemId)), `${t}: roll stones still in the bag`);
  for (const e of (raw.bank?.items ?? []) as Obj[]) check(data.bank.items.find((x) => x.itemId === e.itemId)?.qty === e.qty, `${t}: bank ${e.itemId} lost`);
  if (raw.bank) check(data.bank.rows === raw.bank.rows, `${t}: bank rows ${raw.bank.rows} -> ${data.bank.rows}`);
  // Story, Guild, map, Spire.
  for (const [id, q] of Object.entries(raw.quests as Obj)) check(data.quests[id]?.status === q.status, `${t}: quest ${id} ${q.status} -> ${data.quests[id]?.status}`);
  check(data.guild.rank === raw.guild.rank, `${t}: guild rank ${raw.guild.rank} -> ${data.guild.rank}`);
  for (const hunt of raw.guild.hunts as Obj[]) check(data.guild.hunts.some((x) => x.key === hunt.key && x.count === hunt.count), `${t}: hunt ${hunt.key} lost`);
  for (const id of raw.visited as string[]) check(data.visited.includes(id), `${t}: visited ${id} lost`);
  for (const id of raw.guardsBeaten as string[]) check(data.guardsBeaten.includes(id), `${t}: gate guard ${id} un-beaten`);
  if (n >= 17) check(data.tower.best === raw.tower.best && data.tower.marks === raw.tower.marks, `${t}: Spire ${JSON.stringify(raw.tower)} -> ${JSON.stringify(data.tower)}`);
  // Skills: what was learned stays; a v15 hero keeps every skill the old level lists had taught by their level.
  const known = new Set(new Player(data).knownSkills.map((s) => s.id));
  if (n >= 16) for (const id of raw.learned as string[]) check(known.has(id), `${t}: learned ${id} lost`);
  else {
    const list = oldLevelSkills[raw.classId] as Record<string, number>;
    for (const [id, level] of Object.entries(list)) if (level <= raw.level) check(known.has(id), `${t}: ${id} (old level ${level} skill) lost`);
  }
  // v23: a level brings its book, not the skill. A hero from before keeps every level skill its level had taught, and
  // the same skills carried into battle in the same order.
  if (n < 23) {
    for (const s of db.class(raw.classId).skills) if (s.level <= raw.level) check(known.has(s.skillId), `${t}: ${s.skillId} (level ${s.level} skill) lost`);
    if (Array.isArray(raw.loadout)) check(JSON.stringify(data.loadout) === JSON.stringify(raw.loadout), `${t}: loadout ${JSON.stringify(raw.loadout)} -> ${JSON.stringify(data.loadout)}`);
    check(data.bookWait === 0, `${t}: bookWait ${data.bookWait}, expected 0 (no book is held back)`);
    check(levelBookDue(new Player(data)) === null, `${t}: a level book would be handed over on load for a skill already taught`);
  }
  if (n >= 22) {
    for (const id of raw.perks as string[]) check(data.perks.includes(id), `${t}: perk ${id} lost`);
    for (const id of raw.prizes as string[]) check(data.prizes.includes(id), `${t}: prize ${id} lost`);
  }
}

/** The field list against a kept save: nothing in it before its version, everything after it filled on load. */
function fieldsMatchSave(n: number, raw: Obj, data: PlayerData): void {
  const t = `v${n}`;
  for (const [key, v] of Object.entries(table('playerData'))) {
    if (v > n) {
      check(!(key in raw), `${t}: has "${key}", which fields.json says came in v${v}`);
      check((data as Obj)[key] !== undefined, `${t}: "${key}" (v${v}) not filled on load`);
    } else check(key in raw, `${t}: lacks "${key}", which fields.json says came in v${v}`);
  }
  for (const key of Object.keys(raw)) check(key in table('playerData'), `${t}: "${key}" is not in fields.json`);
  for (const slot of Object.keys(raw.equipment)) check((table('equipmentSlots')[slot] ?? 99) <= n, `${t}: equipment slot "${slot}" not in fields.json for v${n}`);
  const nested: [string, Obj[]][] = [
    ['gear', [...Object.values(raw.equipment as Obj).filter(Boolean), ...raw.gear, ...(raw.bank?.gear ?? [])]],
    ['inventoryEntry', [...raw.inventory, ...(raw.bank?.items ?? [])]],
    ['questState', Object.values(raw.quests)],
    ['guildState', [raw.guild]],
    ['huntState', raw.guild.hunts],
    ['towerState', raw.tower ? [raw.tower] : []],
    ['bankState', raw.bank ? [raw.bank] : []],
    ['location', [raw.location]],
    ['stats', [raw.baseStats]],
  ];
  for (const [type, objs] of nested)
    for (const o of objs) for (const key of Object.keys(o)) check((table(type)[key] ?? 99) <= n, `${t}: ${type} key "${key}" not in fields.json for v${n}`);
}

// The kept saves, oldest first.
const kept = readdirSync(DIR)
  .map((f) => /^v(\d+)\.json$/.exec(f))
  .filter((m): m is RegExpExecArray => !!m)
  .map((m) => Number(m[1]))
  .sort((a, b) => a - b);
check(kept.length > 0, 'no kept saves');
const newest = Math.max(...kept);
check(newest >= SAVE_VERSION, `SAVE_VERSION is ${SAVE_VERSION} but the newest kept save is v${newest}: keep a save of v${SAVE_VERSION} (written by today's code) and add the new fields to fields.json and docs/SAVE_FORMAT.md`);
check(newest <= SAVE_VERSION, `kept save v${newest} is newer than SAVE_VERSION ${SAVE_VERSION}`);

if (!existsSync(`${DIR}/expected`)) mkdirSync(`${DIR}/expected`);
let rewritten = 0;
for (const n of kept) {
  const text = readFileSync(`${DIR}/v${n}.json`, 'utf8');
  const file = JSON.parse(text);
  check(file.version === n, `v${n}.json says version ${file.version}`);
  const raw = JSON.parse(text).player as Obj;
  const data = readSave(text);
  check(data !== null, `v${n}: did not load`);
  if (!data) continue;
  nothingLost(n, raw, data);
  fieldsMatchSave(n, raw, data);
  const path = `${DIR}/expected/v${n}.json`;
  const got = normalize(data);
  if (update || !existsSync(path)) {
    const before = existsSync(path) ? readFileSync(path, 'utf8') : '';
    const after = JSON.stringify(got, null, 2) + '\n';
    if (before !== after) {
      writeFileSync(path, after);
      rewritten++;
      console.log(`wrote ${path}`);
    }
  } else {
    const d = diff(got, normalize(read(path)));
    check(d.length === 0, `v${n}: the loaded hero differs from Saves/expected/v${n}.json (loaded vs expected):\n    ${d.join('\n    ')}\n    If game data or a save rule changed on purpose: npm run saves -- --update, read the diff, run the Unity test.`);
  }
}

// A messy save (messy_v23.json: the v23 kept save with a uid twice and unknown ids in every list): it loads, every uid
// is kept once, every unknown id is dropped, and the hero is Saves/expected/messy_v23.json — the file the Unity test
// (SaveFormatTests.MessySaveGivesTheSameHero) checks the C# loader against, so the two loaders clean it the same way.
{
  const name = 'messy_v23';
  const text = readFileSync(`${DIR}/${name}.json`, 'utf8');
  const data = readSave(text);
  check(data !== null, `${name}: did not load`);
  if (data) {
    const uids = [...Object.values(data.equipment).filter(Boolean).map((g) => g!.uid), ...data.gear.map((g) => g.uid), ...data.bank.gear.map((g) => g.uid)];
    check(new Set(uids).size === uids.length, `${name}: a uid kept twice: ${uids.join(',')}`);
    const words = JSON.stringify(data);
    check(!/no_such_/.test(words), `${name}: an unknown id was kept: ${words.match(/"no_such_[a-z]+"/g)?.join(', ')}`);
    const path = `${DIR}/expected/${name}.json`;
    const got = normalize(data);
    if (update || !existsSync(path)) {
      const after = JSON.stringify(got, null, 2) + '\n';
      if (!existsSync(path) || readFileSync(path, 'utf8') !== after) {
        writeFileSync(path, after);
        rewritten++;
        console.log(`wrote ${path}`);
      }
    } else {
      const d = diff(got, normalize(read(path)));
      check(d.length === 0, `${name}: the loaded hero differs from Saves/expected/${name}.json (loaded vs expected):\n    ${d.join('\n    ')}`);
    }
  }
}

// The lock: PlayerData (a fresh hero has every field) and the slots against fields.json.
const fresh = Object.keys(Player.createNew('Lock', 'warrior').data).sort();
const listed = Object.keys(table('playerData')).sort();
check(
  JSON.stringify(fresh) === JSON.stringify(listed),
  `PlayerData fields changed without fields.json: added ${fresh.filter((k) => !listed.includes(k)).join(', ') || '-'}, gone ${listed.filter((k) => !fresh.includes(k)).join(', ') || '-'}. ` +
    'Bump SAVE_VERSION in both loaders (then npm run export-data), give old saves the field in both, add it to fields.json and docs/SAVE_FORMAT.md, keep a save of the new version (SaveFormatTests.WriteKeptSave in Unity), then npm run saves -- --update. Never rename or remove a field.',
);
const slots = [...ALL_SLOTS].sort();
const listedSlots = Object.keys(table('equipmentSlots')).sort();
check(JSON.stringify(slots) === JSON.stringify(listedSlots), `equipment slots ${slots.join(',')} vs fields.json ${listedSlots.join(',')}`);
for (const [name, t] of Object.entries(fields)) {
  if (typeof t === 'string') continue;
  for (const [key, v] of Object.entries(t)) check(v >= 1 && v <= SAVE_VERSION, `fields.json ${name}.${key}: version ${v} is not 1..${SAVE_VERSION}`);
}

// Today's version written and read back is the same hero.
const current = readFileSync(`${DIR}/v${newest}.json`, 'utf8');
const once = readSave(current);
if (once) {
  const twice = readSave(JSON.stringify({ version: SAVE_VERSION, savedAt: 0, player: once }));
  check(!!twice && diff(normalize(once), normalize(twice)).length === 0, `v${SAVE_VERSION} written and read back differs: ${diff(normalize(once), normalize(twice)).join('; ')}`);
}

// Saves that can't be read give null, never an error.
const newer = JSON.parse(current);
newer.version = SAVE_VERSION + 1;
const bad: [string, string][] = [
  ['empty', ''],
  ['broken', '{"version": 22, "player": {"name": "Cut'],
  ['not a save', '[1, 2, 3]'],
  ['null', 'null'],
  ['no hero', '{"version": 22}'],
  ['hero not an object', '{"version": 22, "player": 5}'],
  ['newer version', JSON.stringify(newer)],
];
const warn = console.warn;
console.warn = () => {};
for (const [what, text] of bad) {
  let result: unknown = 'threw';
  try {
    result = readSave(text);
  } catch {
    // stays 'threw'
  }
  check(result === null, `${what} file: expected null, got ${result === 'threw' ? 'an error' : 'a hero'}`);
}
console.warn = warn;

if (failures.length) {
  console.log(`saves: ${failures.length} of ${checks} checks failed`);
  for (const f of failures) console.log(`  - ${f}`);
  process.exit(1);
}
console.log(`saves: ${kept.length} kept saves (v${kept[0]}-v${newest}), ${checks} checks passed${rewritten ? `, ${rewritten} expected file(s) written` : ''}`);
