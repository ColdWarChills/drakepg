#!/usr/bin/env node
// Reads one play record written by the Unity game (unity/Assets/Scripts/Game/Core/PlayLog.cs) and prints a short plain
// summary: rooms, monsters, panels, gold by source, level ups, notes, and the longest stretches in one room without a fight.
// Usage: node scripts/playlog.mjs [file | latest]   (default: latest in unity/PlayLogs). Plain Node, no dependencies.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const folder = path.join(root, 'unity', 'PlayLogs');

function pickFile(arg) {
  if (arg && arg !== 'latest') return path.resolve(arg);
  if (!fs.existsSync(folder)) throw new Error(`No play records yet (${folder} is missing).`);
  // Newest = latest start time, then the same-second session's number (none = 1, then -2 ... -10).
  const files = fs.readdirSync(folder)
    .map((f) => [f, /^(\d{8}-\d{6})(?:-(\d+))?\.jsonl$/.exec(f)])
    .filter(([, m]) => m)
    .sort(([, a], [, b]) => (a[1] < b[1] ? -1 : a[1] > b[1] ? 1 : Number(a[2] || 1) - Number(b[2] || 1)))
    .map(([f]) => f);
  if (files.length === 0) throw new Error(`No play records in ${folder}.`);
  return path.join(folder, files[files.length - 1]);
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
out.push(`Started ${first.at ?? '?'}, played ${mmss(total)}${end ? '' : ' (no end line: still running, or it crashed)'}${bad ? `, ${bad} unreadable lines skipped` : ''}`);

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
  if (here != null && to - lastQuiet > 0) stretches.push({ room: here, from: lastQuiet, s: to - lastQuiet });
};
let inFight = false;
for (const l of lines) {
  if (l.e === 'session' && l !== sessions[0]) {
    // Another hero: the last one's room ends here (its next room line has no "from").
    if (here != null) room(here).s += l.t - since;
    if (!inFight) quiet(l.t);
    here = null;
    inFight = false;
  } else if (l.e === 'room') {
    if (here != null) room(here).s += l.t - since;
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
  room(here).s += stop - since;
  if (!inFight) quiet(stop);
}

// Fights by monster.
const mons = new Map();
const starts = [];
for (const l of lines) {
  if (l.e === 'fight_start') starts.push(l);
  if (l.e !== 'fight_end') continue;
  const s = starts.pop();
  const m = mons.get(l.mon) || { fights: 0, wins: 0, losses: 0, other: 0, turns: 0, hpLost: 0, hpN: 0, potions: 0, kinds: new Set() };
  m.fights++;
  if (l.result === 'win') m.wins++;
  else if (l.result === 'lose') m.losses++;
  else m.other++;
  m.turns += l.turns || 0;
  if (s) {
    m.kinds.add(s.kind);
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
  mons.set(l.mon, m);
}

out.push('');
out.push('Rooms');
out.push(rooms.size ? table([...rooms].sort((a, b) => b[1].s - a[1].s).map(([id, r]) => [id, r.visits, mmss(r.s), r.fights, r.wins, r.losses]), ['room', 'visits', 'time', 'fights', 'won', 'lost']) : '  none');

out.push('');
out.push('Monsters');
out.push(mons.size
  ? table([...mons].sort((a, b) => b[1].fights - a[1].fights).map(([id, m]) => [
      `${id}${[...m.kinds].filter((k) => k && k !== 'normal').map((k) => ` (${k})`).join('')}`,
      m.fights, `${m.wins}/${m.losses}${m.other ? `/${m.other}` : ''}`, num(m.turns / m.fights), m.hpN ? pct(m.hpLost / m.hpN) : '-', m.potions,
    ]), ['monster', 'fights', 'won/lost/other', 'avg turns', 'avg HP lost', 'items used'])
  : '  none');
const left = lines.filter((l) => l.e === 'fight_end' && !['win', 'lose'].includes(l.result));
if (left.length) out.push(`  other endings: ${Object.entries(left.reduce((a, l) => ((a[l.result] = (a[l.result] || 0) + 1), a), {})).map(([k, v]) => `${k} ${v}`).join(', ')}`);

// Panels: opens and seconds open; tabs counted on their own.
const panels = new Map();
for (const l of lines) {
  if (l.e !== 'panel') continue;
  const p = panels.get(l.name) || { opens: 0, s: 0, tabs: 0 };
  if (l.op === 'open') p.opens++;
  if (l.op === 'close') p.s += l.s || 0;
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
