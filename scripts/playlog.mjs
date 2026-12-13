#!/usr/bin/env node
// Reads one play record written by the Unity game (unity/Assets/Scripts/Game/Core/PlayLog.cs) and prints a short plain
// summary: time played and away, deaths, rooms, monsters, the turns that took longest to pick, panels, gold by source,
// gear and skill changes, errors, slow frames, the pictures the game took by itself, level ups, notes, and the longest
// stretches in one room without a fight.
// Usage: node scripts/playlog.mjs [file | latest | latest-any | list]
//   latest (default): the newest session a person played (editor-driven checks left out); latest-any: the newest of all;
//   list: every session, newest first, with who played it and how long. Plain Node, no dependencies.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const folder = path.join(root, 'unity', 'PlayLogs');

const AWAY_AFTER = 60; // PlayLog.AwayAfter: thinking past this is counted as away

// Oldest first. Newest = latest start time, then the same-second session's number (none = 1, then -2 ... -10).
function sessionFiles() {
  if (!fs.existsSync(folder)) throw new Error(`No play records yet (${folder} is missing).`);
  return fs.readdirSync(folder)
    .map((f) => [f, /^(\d{8}-\d{6})(?:-(\d+))?\.jsonl$/.exec(f)])
    .filter(([, m]) => m)
    .sort(([, a], [, b]) => (a[1] < b[1] ? -1 : a[1] > b[1] ? 1 : Number(a[2] || 1) - Number(b[2] || 1)))
    .map(([f]) => f);
}
const isDriven = (text) => text.includes('"driven":true') || text.includes('"e":"driven"');

function pickFile(arg) {
  if (arg && !['latest', 'latest-any', 'list'].includes(arg)) return path.resolve(arg);
  const files = sessionFiles();
  if (files.length === 0) throw new Error(`No play records in ${folder}.`);
  if (arg === 'latest-any') return path.join(folder, files[files.length - 1]);
  for (let i = files.length - 1; i >= 0; i--) {
    if (!isDriven(fs.readFileSync(path.join(folder, files[i]), 'utf8'))) return path.join(folder, files[i]);
  }
  console.log('No session played by a person yet (all are editor-driven checks); showing the newest check.\n');
  return path.join(folder, files[files.length - 1]);
}

if (process.argv[2] === 'list') {
  for (const f of sessionFiles().reverse()) {
    const text = fs.readFileSync(path.join(folder, f), 'utf8');
    const ls = text.split('\n').filter((r) => r.trim());
    let lastT = 0;
    try {
      lastT = JSON.parse(ls[ls.length - 1]).t;
    } catch {}
    const hero = /"hero":"([^"]*)","cls":"([^"]*)","lv":(\d+)/.exec(text);
    console.log(`${f}  ${isDriven(text) ? 'check' : 'PLAYED'}  ${Math.round(lastT / 60)} min  ${hero ? `${hero[1]} ${hero[2]} Lv ${hero[3]}` : ''}`);
  }
  process.exit(0);
}

const file = pickFile(process.argv[2]);
const lines = [];
let bad = 0;
for (const raw of fs.readFileSync(file, 'utf8').split('\n')) {
  if (!raw.trim()) continue;
  try {
    lines.push(JSON.parse(raw));
  } catch {
    bad++;
  }
}

const mmss = (s) => {
  s = Math.round(s || 0);
  const m = Math.floor(s / 60);
  return m > 0 ? `${m}m ${String(s % 60).padStart(2, '0')}s` : `${s}s`;
};
const num = (v) => (Math.round((v || 0) * 10) / 10).toString();
const sum = (o) => Object.values(o || {}).reduce((a, b) => a + b, 0);
const pct = (v) => `${Math.round(v * 100)}%`;
const table = (rows, head) => {
  const all = [head, ...rows].map((r) => r.map(String));
  const w = head.map((_, i) => Math.max(...all.map((r) => r[i].length)));
  return all.map((r) => '  ' + r.map((c, i) => (i === 0 ? c.padEnd(w[i]) : c.padStart(w[i]))).join('  ')).join('\n');
};

const out = [];
const sessions = lines.filter((l) => l.e === 'session');
const first = sessions[0] || {};
const end = lines.find((l) => l.e === 'end');
const last = lines.length ? lines[lines.length - 1].t : 0;
const total = end ? end.s : last;
const driven = first.driven || lines.some((l) => l.e === 'driven');

out.push(`Play record ${path.basename(file)}${driven ? '  (driven by the editor helper, not a person)' : ''}`);
out.push(`Hero: ${first.hero ?? '?'}, ${first.cls ?? '?'} Lv ${first.lv ?? '?'}, ${first.gold ?? '?'} gold, in ${first.room ?? '?'}  (save v${first.save ?? '?'}${first.cheats ? ', cheats on' : ''})`);
if (sessions.length > 1) out.push(`Heroes this session: ${sessions.map((s) => `${s.hero} (${s.cls} Lv ${s.lv})`).join(', ')}`);
const aways = lines.filter((l) => l.e === 'away').map((l) => ({ from: l.from, to: l.from + l.s, room: l.room, end: l.end }));
const awayS = aways.reduce((a, w) => a + (w.to - w.from), 0);
// The note box (F11) holds the game still: from its picture (at_t) to the note saved (t), or to the box closed unsaved
// (note_cancel, since 2026-12-08). Its seconds are not play either.
const boxes = lines.filter((l) => (l.e === 'note' || l.e === 'note_cancel') && l.at_t != null && l.t > l.at_t).map((l) => ({ from: l.at_t, to: l.t }));
const boxS = boxes.reduce((a, w) => a + (w.to - w.from), 0);
// Away and note box spans merged (they can overlap), oldest first.
const off = [...aways, ...boxes].map((w) => ({ from: w.from, to: w.to })).sort((a, b) => a.from - b.from).reduce((m, w) => {
  const lastW = m[m.length - 1];
  if (lastW && w.from <= lastW.to) lastW.to = Math.max(lastW.to, w.to);
  else m.push(w);
  return m;
}, []);
const offS = off.reduce((a, w) => a + (w.to - w.from), 0);
// Seconds of [from, to] not played: away (no input for AWAY_AFTER s or more) or in the note box.
const awayIn = (from, to) => off.reduce((a, w) => a + Math.max(0, Math.min(to, w.to) - Math.max(from, w.from)), 0);
out.push(`Started ${first.at ?? '?'}, ${mmss(total)} in all, ${mmss(total - offS)} playing${aways.length ? `, away ${aways.length}x for ${mmss(awayS)}` : ''}${boxes.length ? `, note box ${boxes.length}x for ${mmss(boxS)}` : ''}${end ? '' : ' (no end line: still running, or it crashed)'}${bad ? `, ${bad} unreadable lines skipped` : ''}`);
if (first.screen) out.push(`Window ${first.screen}${first.editor ? ' in the editor' : ' (built game)'}`);

// Rooms: visits and seconds (a room's time runs until the next room line or the end), fights there.
const rooms = new Map();
const room = (id) => {
  if (!rooms.has(id)) rooms.set(id, { visits: 0, s: 0, fights: 0, wins: 0, losses: 0 });
  return rooms.get(id);
};
let here = null;
let since = 0;
let lastQuiet = 0;
const stretches = [];
const quiet = (to) => {
  if (here != null && to - lastQuiet > 0) stretches.push({ room: here, from: lastQuiet, s: to - lastQuiet - awayIn(lastQuiet, to) });
};
let inFight = false;
for (const l of lines) {
  if (l.e === 'session' && l !== sessions[0]) {
    // Another hero: the last one's room ends here (its next room line has no "from").
    if (here != null) room(here).s += l.t - since - awayIn(since, l.t);
    if (!inFight) quiet(l.t);
    here = null;
    inFight = false;
  } else if (l.e === 'room') {
    if (here != null) room(here).s += l.t - since - awayIn(since, l.t);
    if (!inFight) quiet(l.t);
    here = l.to;
    since = l.t;
    lastQuiet = l.t;
    room(here).visits++;
  } else if (l.e === 'fight_start') {
    if (!inFight) quiet(l.t);
    inFight = true;
    l.where = l.room ?? here;
    room(l.where).fights++;
  } else if (l.e === 'fight_end') {
    inFight = false;
    lastQuiet = l.t;
  }
}
const stop = end ? end.t : last;
if (here != null) {
  room(here).s += stop - since - awayIn(since, stop);
  if (!inFight) quiet(stop);
}

// Fights by monster and kind: an Elite (boss, tough ...) fight gets its own row, so "(elite)" never covers the plain ones.
const mons = new Map();
const starts = [];
for (const l of lines) {
  if (l.e === 'fight_start') starts.push(l);
  if (l.e !== 'fight_end') continue;
  const s = starts.pop();
  const kind = s?.kind && s.kind !== 'normal' ? s.kind : null;
  const key = kind ? `${l.mon} (${kind})` : l.mon;
  const m = mons.get(key) || { fights: 0, wins: 0, losses: 0, other: 0, turns: 0, hpLost: 0, hpN: 0, potions: 0, think: 0, picks: 0 };
  m.fights++;
  if (l.think != null) {
    m.think += l.think;
    m.picks += sum(l.used);
  }
  if (l.result === 'win') m.wins++;
  else if (l.result === 'lose') m.losses++;
  else m.other++;
  m.turns += l.turns || 0;
  if (s) {
    if (s.max_hp > 0) {
      m.hpLost += Math.max(0, (s.hp - l.hp) / s.max_hp);
      m.hpN++;
    }
    const used = Object.entries(l.used || {}).filter(([k]) => k.startsWith('item:')).reduce((a, [, v]) => a + v, 0);
    m.potions += used;
    const r = room(s.where);
    if (l.result === 'win') r.wins++;
    if (l.result === 'lose') r.losses++;
  }
  mons.set(key, m);
}

out.push('');
out.push('Rooms');
out.push(rooms.size ? table([...rooms].sort((a, b) => b[1].s - a[1].s).map(([id, r]) => [id, r.visits, mmss(r.s), r.fights, r.wins, r.losses]), ['room', 'visits', 'time', 'fights', 'won', 'lost']) : '  none');

out.push('');
out.push('Monsters');
out.push(mons.size
  ? table([...mons].sort((a, b) => b[1].fights - a[1].fights).map(([id, m]) => [
      id,
      m.fights, `${m.wins}/${m.losses}${m.other ? `/${m.other}` : ''}`, num(m.turns / m.fights), m.hpN ? pct(m.hpLost / m.hpN) : '-', m.potions,
      m.picks ? `${num(m.think / m.picks)}s` : '-',
    ]), ['monster', 'fights', 'won/lost/other', 'avg turns', 'avg HP lost', 'items used', 'avg pick'])
  : '  none');
const left = lines.filter((l) => l.e === 'fight_end' && !['win', 'lose'].includes(l.result));
if (left.length) out.push(`  other endings: ${Object.entries(left.reduce((a, l) => ((a[l.result] = (a[l.result] || 0) + 1), a), {})).map(([k, v]) => `${k} ${v}`).join(', ')}`);

// Deaths: who, where, at what level.
const deaths = [];
{
  let start = null;
  for (const l of lines) {
    if (l.e === 'fight_start') start = l;
    if (l.e === 'fight_end' && l.result === 'lose') deaths.push({ t: l.t, mon: l.mon, room: start?.room, kind: start?.kind, lv: start?.lv, heroLv: start?.hero_lv, turns: l.turns });
  }
}
out.push('');
out.push(`Deaths: ${deaths.length || 'none'}`);
for (const d of deaths) out.push(`  ${mmss(d.t)}  ${d.mon} Lv ${d.lv ?? '?'}${d.kind && d.kind !== 'normal' ? ` (${d.kind})` : ''} in ${d.room ?? '?'}, hero Lv ${d.heroLv ?? '?'}, ${d.turns} turns`);

// The picks that took longest (where he stopped to think), away time left out.
const turns = [];
{
  let mon = null;
  for (const l of lines) {
    if (l.e === 'fight_start') mon = l.mon;
    // The note box's seconds inside the pick are not thinking.
    if (l.e === 'turn' && l.think != null && l.think < AWAY_AFTER) turns.push({ ...l, mon, think: Math.max(0, l.think - awayIn(l.t - l.think, l.t)) });
  }
}
out.push('');
out.push('Longest picks in a fight');
const slowPicks = turns.sort((a, b) => b.think - a.think).slice(0, 8);
out.push(slowPicks.length
  ? slowPicks.map((x) => `  ${num(x.think)}s  ${mmss(x.t)} turn ${x.n} vs ${x.mon ?? '?'}: ${x.use}  (HP ${x.hp ?? '?'}/${x.max_hp ?? '?'}, MP ${x.mp ?? '?'}, foe ${x.foe_hp ?? '?'}/${x.foe_max ?? '?'})`).join('\n')
  : '  none');

// Panels: opens and seconds open; tabs counted on their own.
const panels = new Map();
for (const l of lines) {
  if (l.e !== 'panel') continue;
  const p = panels.get(l.name) || { opens: 0, s: 0, tabs: 0 };
  if (l.op === 'open') p.opens++;
  // Its time open, less away and note box seconds.
  if (l.op === 'close') p.s += Math.max(0, (l.s || 0) - awayIn(l.t - (l.s || 0), l.t));
  if (l.op === 'tab') p.tabs++;
  panels.set(l.name, p);
}
out.push('');
out.push('Panels');
out.push(panels.size ? table([...panels].sort((a, b) => b[1].s - a[1].s).map(([n, p]) => [n, p.tabs && !p.opens ? `${p.tabs} tab` : p.opens, p.opens ? mmss(p.s) : '-']), ['panel', 'opened', 'time open']) : '  none');

// Gold by source.
const gold = new Map();
for (const l of lines) {
  if (l.e !== 'gold') continue;
  const g = gold.get(l.src) || { in: 0, out: 0, n: 0 };
  if (l.d > 0) g.in += l.d;
  else g.out -= l.d;
  g.n++;
  gold.set(l.src, g);
}
out.push('');
out.push('Gold');
if (gold.size) {
  out.push(table([...gold].sort((a, b) => b[1].in + b[1].out - (a[1].in + a[1].out)).map(([s, g]) => [s, g.n, g.in ? `+${num(g.in)}` : '', g.out ? `-${num(g.out)}` : '']), ['source', 'times', 'in', 'out']));
  const tin = [...gold.values()].reduce((a, g) => a + g.in, 0);
  const tout = [...gold.values()].reduce((a, g) => a + g.out, 0);
  out.push(`  total +${num(tin)} -${num(tout)}`);
} else out.push('  no change');

// Potions drunk outside fights (bag or the room's quick bar; since 2026-12-08) and hunts taken from the board.
const drinks = lines.filter((l) => l.e === 'drink');
out.push('');
out.push(`Potions outside fights: ${drinks.length || 'none'}`);
if (drinks.length) {
  const by = new Map();
  for (const l of drinks) {
    const k = `${l.item} (${l.where})`;
    const d = by.get(k) || { n: 0, hp: 0, mp: 0 };
    d.n++;
    d.hp += l.hp || 0;
    d.mp += l.mp || 0;
    by.set(k, d);
  }
  out.push(table([...by].sort((a, b) => b[1].n - a[1].n).map(([k, d]) => [k, d.n, d.hp ? `+${num(d.hp)}` : '', d.mp ? `+${num(d.mp)}` : '']), ['potion (where)', 'times', 'HP', 'MP']));
}
const hunts = lines.filter((l) => l.e === 'hunt_take');
out.push(`Hunts taken: ${hunts.length ? hunts.map((l) => `${l.key} (rank ${l.rank ?? '?'}) at ${mmss(l.t)}`).join(', ') : 'none'}`);

// Gear put on or taken off, skills carried into battle, skills learned.
const gearLines = lines.filter((l) => ['equip', 'loadout', 'learn'].includes(l.e));
out.push('');
out.push(`Gear and skill changes: ${gearLines.length || 'none'}`);
for (const l of gearLines.slice(0, 40)) {
  if (l.e === 'equip') out.push(`  ${mmss(l.t)}  ${l.slot}: ${l.was ?? '-'} -> ${l.item ?? '-'}${l.roll != null ? ` (roll ${l.roll}%)` : ''}${l.reworks ? `, reworked ${l.reworks}x` : ''}`);
  if (l.e === 'loadout') out.push(`  ${mmss(l.t)}  skills carried: ${(l.skills || []).join(', ')}`);
  if (l.e === 'learn') out.push(`  ${mmss(l.t)}  learned: ${(l.skills || []).join(', ')}`);
}
if (gearLines.length > 40) out.push(`  ... ${gearLines.length - 40} more`);

// Errors: each message once, how often, first time and place.
const errs = new Map();
for (const l of lines) {
  if (l.e !== 'error') continue;
  const x = errs.get(l.msg) || { n: 0, first: l };
  x.n = Math.max(x.n, l.n || 1);
  errs.set(l.msg, x);
}
out.push('');
out.push(`Errors: ${errs.size ? `${errs.size} different` : 'none'}`);
for (const [msg, x] of errs) out.push(`  ${x.n}x${x.n >= 3 ? '+' : ''}  first ${mmss(x.first.t)} on ${x.first.screen ?? '?'} in ${x.first.room ?? '?'}: ${msg}\n        at ${x.first.at ?? '?'}`);

// Slow frames (under 20 fps, after the first second of a room or fight), per room and the worst fights.
const slowRooms = new Map();
for (const l of lines) {
  const id = l.e === 'room' ? l.from : l.e === 'end' ? l.room : null;
  if (id == null || l.fps == null) continue;
  const r = slowRooms.get(id) || { slow: 0, worst: 0, fps: [] };
  r.slow += l.slow || 0;
  r.worst = Math.max(r.worst, l.worst_ms || 0);
  r.fps.push(l.fps);
  slowRooms.set(id, r);
}
const slowFights = lines.filter((l) => l.e === 'fight_end' && l.slow > 0).sort((a, b) => b.worst_ms - a.worst_ms).slice(0, 5);
out.push('');
out.push('Slow frames');
const roomRows = [...slowRooms].filter(([, r]) => r.slow > 0).sort((a, b) => b[1].slow - a[1].slow);
out.push(roomRows.length
  ? table(roomRows.map(([id, r]) => [id, r.slow, `${r.worst} ms`, Math.min(...r.fps)]), ['room', 'slow frames', 'worst', 'lowest avg fps'])
  : `  none in rooms${slowRooms.size ? ` (avg fps ${Math.min(...[...slowRooms.values()].flatMap((r) => r.fps))}-${Math.max(...[...slowRooms.values()].flatMap((r) => r.fps))})` : ''}`);
for (const f of slowFights) out.push(`  fight vs ${f.mon} at ${mmss(f.t)}: ${f.slow} slow, worst ${f.worst_ms} ms, avg ${f.fps} fps`);

// Pictures the game took by itself (PlayShots): open them to see the moment.
const shots = lines.filter((l) => l.e === 'shot');
out.push('');
out.push(`Pictures: ${shots.length || 'none'}`);
const why = (l) => l.kind === 'long_pick' ? `${num(l.think)}s on turn ${l.turn} vs ${l.mon}`
  : l.kind === 'low_hp' ? `HP ${l.hp}/${l.max_hp} vs ${l.mon}`
  : l.kind === 'stuck' ? `${mmss(l.quiet_s)} with nothing happening`
  : l.kind === 'error' ? l.msg : '';
for (const l of shots) out.push(`  ${mmss(l.at_t ?? l.t)}  ${l.kind} in ${l.room ?? '?'}: ${why(l)}\n        ${path.join(folder, l.file)}`);

if (aways.length) {
  out.push('');
  out.push('Away (no input for a minute or more)');
  for (const w of aways) out.push(`  ${mmss(w.from)} for ${mmss(w.to - w.from)} in ${w.room ?? '?'}${w.end ? ' (until the end)' : ''}`);
}

const levels = lines.filter((l) => l.e === 'level');
out.push('');
out.push(`Level ups: ${levels.length ? levels.map((l) => `Lv ${l.lv} at ${mmss(l.t)}`).join(', ') : 'none'}`);
const quests = lines.filter((l) => l.e === 'quest');
if (quests.length) out.push(`Quest steps: ${quests.map((l) => `${l.id} ${l.was ?? 'new'} -> ${l.status} at ${mmss(l.t)}`).join(', ')}`);
const news = lines.filter((l) => l.e === 'feature');
if (news.length) out.push(`"New!" cards: ${news.map((l) => [...(l.ids || []), ...(l.skills || []).map((s) => `skill ${s}`)].join(', ') + ` at ${mmss(l.t)}`).join('; ')}`);

const notes = lines.filter((l) => l.e === 'note');
out.push('');
out.push(`Notes: ${notes.length || 'none'}`);
for (const n of notes) out.push(`  ${mmss(n.at_t ?? n.t)} in ${n.room ?? '?'}: "${n.text}"  (notes/${n.dir})`);

out.push('');
out.push('Longest stretches in one room without a fight');
const top = stretches.filter((s) => s.s >= 0.5).sort((a, b) => b.s - a.s).slice(0, 5);
out.push(top.length ? top.map((s) => `  ${mmss(s.s)} in ${s.room}, from ${mmss(s.from)}`).join('\n') : '  none');

console.log(out.join('\n'));
