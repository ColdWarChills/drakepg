// The rules page. The rules come from the three json files (asked again every 1.5 s), the notes go to notes.json.
// A note belongs to the id of its mask, team, rule or question; its field is never rebuilt, only what stands beside it.
'use strict';
const $ = (s, el = document) => el.querySelector(s), $$ = (s, el = document) => [...el.querySelectorAll(s)];
const esc = v => String(v ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const list = v => Array.isArray(v) ? v : [];
/** One line of a card, or nothing at all when the file has no words for it. */
const line = (words, cls = '', tag = 'p') => String(words ?? '').trim() ? `<${tag}${cls && ` class="${cls}"`}>${esc(words)}</${tag}>` : '';
const PARTS = ['masks', 'progress', 'farming'];
const TAB = Math.random().toString(36).slice(2);
const items = new Map();   // id -> { el, plain, title, part, kind, html, shown }
let notes = {}, version = '', gone = false, notesError = null, names = {};

// ---------- what a mask, a team, a rule and a question look like ----------

const COLOURS = {
  ranger: ['#62dcff', '#0f4a63'], fire: ['#ff956b', '#932f32'], necro: ['#c3acff', '#503472'], thorn: ['#8ade5e', '#2c5a22'], storm: ['#ffd23c', '#6e5210'],
  frost: ['#eaf4ff', '#4f5f70'], stone: ['#d6c6a8', '#5a4a38'], shell: ['#5fe0bc', '#1a5a4a'], ram: ['#ff7a4a', '#7a2a14'], fang: ['#9cc0ee', '#23385a'],
};
const mix = (a, p, b) => `color-mix(in srgb, ${a} ${p}%, ${b})`;
function colours(art) {
  const [bright, dark] = COLOURS[art] ?? ['#d6c6a8', '#5a4a38'], block = art === 'stone' ? '#bba987' : bright;
  const paper = { frost: '#d3e3ee', stone: '#eadfca' }[art] ?? mix(bright, 30, '#fff4dc');
  return { '--paper': paper, '--dark': dark, '--block': block, '--edge': mix(block, 62, dark) };
}

const face = (a, cls = '') => !a ? '' : `<img src="/art/${esc(a)}.webp" class="${cls}" alt="${esc(names[a] ?? a)}" title="${esc(names[a] ?? a)}" draggable="false">`;
const squares = n => `<span class="sq" role="img" aria-label="${n} joined">${'<i></i>'.repeat(n)}</span>`;
/** One skill: two and three joined blocks are the same one, only bigger, so its line grows. */
const grows = m => { const li = [m.one, m.two, m.three].map((w, i) => String(w ?? '').trim() && `<li class="g${i + 1}">${squares(i + 1)}<p>${esc(w)}</p></li>`).join(''); return li && `<ol class="grow">${li}</ol>`; };
const PLACE = { front: 'in front', middle: 'in the middle', back: 'at the back' };
const GRADE = { plain: 'plain', better: 'better', best: 'one of the best' };
const WHEN = { first: '', next: 'not in the first version', later: 'later' };   // most are in the first one: only the others say so
/** Whose idea it is in a word or two, the whole sentence on hover. */
const source = from => { const s = String(from ?? ''), who = [[/\bhis words\b|\byour words\b/i, 'your words'], [/Crusaders Quest/i, 'Crusaders Quest'], [/\bours?\b/i, 'our idea']].filter(([r]) => r.test(s)).map(x => x[1]); return who.length ? who.join(' + ') : s; };

/** "Fire leads Stone and Ranger": who is in it and who leads, said once. */
function led(t) {
  const n = a => names[a] ?? a, rest = list(t.masks).filter(a => a !== t.leader).map(n);
  return t.leader && rest.length ? `${n(t.leader)} leads ${rest.join(' and ')}` : titleOf('team', t);
}

// A mask's "job" is not shown: it says the same as its skill.
const draw = {
  mask: m => `${face(m.art, 'face')}
    <div class="who"><h3>${esc(m.name)}</h3>${line([GRADE[m.grade] ?? m.grade, PLACE[m.place] ?? m.place].filter(Boolean).join(', '))}</div>
    <div class="does">${line(m.self) && `<div class="self"><span>by itself</span>${line(m.self)}</div>`}${grows(m)}</div>`,
  team: t => `<div class="trio">${list(t.masks).map((a, i) => face(a, a === t.leader || (!t.leader && i === 1) ? 'leads' : '')).join('')}</div>
    <h3>${esc(led(t))}</h3>
    ${line(t.why)}${line(String(t.other ?? '').replace(/^(\w+ leads:)/, 'If $1'), 'eg')}`,
  rule: r => `<div><div class="titled"><h3>${esc(r.title)}</h3>${list(r.table?.rows).length ? '' : cast(r)}</div>
      ${line(r.rule, 'line')}${line(r.example, 'eg')}</div>
    ${table(r.table)}
    <p class="src"><span title="${esc(String(r.from ?? '').replace(/\bhis words\b/gi, 'your words'))}">${esc(source(r.from))}</span>${line(WHEN[r.when] ?? r.when, '', 'span')}</p>`,
  ask: a => `<h3>${esc(a.question)}</h3>${a.pick ? `<p class="pick"><b>Our pick</b><span>${esc(a.pick)}</span></p>` : ''}`,
};

/** The masks these words name, in the order they come (the thorn giant is a monster, not Thorn). */
const named = words => Object.keys(names).map(a => [words.search(new RegExp('\\b' + names[a] + '\\b(?! giant)')), a]).filter(x => x[0] >= 0).sort((a, b) => a[0] - b[0]).map(x => x[1]);
/** The faces a rule is about stand beside it. */
function cast(r) {
  let who = named(`${r.title ?? ''} ${r.rule ?? ''}`);
  if (!who.length) who = named(String(r.example ?? ''));
  return who.length ? `<div class="cast">${who.slice(0, 3).map(a => face(a)).join('')}</div>` : '';
}
/** A cell that names masks shows their faces; the first column is the row's own name and stays plain. */
function cell(c, i) {
  const words = String(c ?? '');
  const pics = (i ? named(words) : []).map(a => face(a)).join('');
  return `<td${words.length < (i ? 13 : 21) ? ' class="short"' : ''}>${pics ? `<span>${pics}${esc(words)}</span>` : esc(words)}</td>`;
}
function table(t) {
  if (!list(t?.rows).length) return '';
  return `<table>${list(t.head).length ? `<thead><tr>${t.head.map(h => `<th>${esc(h)}</th>`).join('')}</tr></thead>` : ''}
    <tbody>${t.rows.map(r => `<tr>${list(r).map(cell).join('')}</tr>`).join('')}</tbody></table>`;
}

/** Every sheet is cut a little differently. */
let cuts = 0;
function cut(el, wide) {
  const a = wide ? .12 : .34, n = cuts++;
  el.style.setProperty('--round', ['15px 10px 17px 9px/10px 16px 9px 14px', '9px 16px 11px 15px/14px 9px 16px 10px', '13px 12px 9px 17px/9px 15px 13px 11px'][n % 3]);
  el.style.setProperty('--tilt', [-a, a * .7, a, -a * .6, a * .3][n % 5] + 'deg');
  el.style.setProperty('--tilt2', [a * 1.5, -a, -a * 1.6, a * 1.2][n % 4] + 'deg');
}

// The words alone, as they are kept beside a note: when they differ later, the page says so.
const plain = {
  mask: m => [m.name, m.place, m.grade, ...[['By itself', m.self], ['One', m.one], ['Two', m.two], ['Three', m.three]].map(([k, w]) => w && k + ': ' + w)],
  team: t => [list(t.masks).map(a => names[a] ?? a).join(', '), t.leader && (names[t.leader] ?? t.leader) + ' leads', t.why, t.other],
  rule: r => [r.title, r.rule, r.example, ...[r.table?.head, ...list(r.table?.rows)].map(x => list(x).join(' | '))],
  ask: a => [a.question, a.pick],
};
const plainOf = (kind, x) => plain[kind](x).filter(Boolean).map(s => String(s).replace(/\s+/g, ' ').trim()).join('\n');
const titleOf = (kind, x) => String((kind === 'mask' ? x.name : kind === 'team' ? list(x.masks).map(a => names[a] ?? a).join(', ') : kind === 'ask' ? x.question : x.title) ?? '');

// ---------- the note under each one ----------

const CHOICES = [['good', 'Good'], ['change', 'Change it'], ['drop', 'Drop it']];
const ANSWERS = [['good', 'Agree'], ['change', 'Other way'], ['drop', 'Drop it']];
const noteHtml = kind => `<div class="says">${(kind === 'ask' ? ANSWERS : CHOICES).map(([k, w]) => `<button type="button" data-choice="${k}" aria-pressed="false">${w}</button>`).join('')}</div>
  <textarea rows="1" spellcheck="false" placeholder="Your words" aria-label="Your words"></textarea>
  <div class="since" hidden><button type="button">Changed since your note</button></div><div class="before" hidden></div>`;

function wireNote(id, el) {
  const it = items.get(id), area = $('textarea', el);
  it.area = area; it.note = el;
  area.addEventListener('input', () => { fit(area); edit(id); });
  // The words are about the rule as it was read when the writing began, even if it changes under the hand.
  area.addEventListener('focus', () => { it.read = it.plain; });
  area.addEventListener('blur', () => { it.read = null; showNote(id); if (it.el.classList.contains('left')) version = ''; });
  for (const b of $$('[data-choice]', el)) b.addEventListener('click', () => {
    const stale = noteOf(id)?.rule !== it.plain;
    it.choice = it.choice === b.dataset.choice && !stale ? null : b.dataset.choice;
    it.read = null;
    paint(id); edit(id);
  });
  $('.since button', el)?.addEventListener('click', () => { const b = $('.before', el); b.hidden = !b.hidden; });
}

const fits = CSS.supports('field-sizing', 'content');
const fit = a => { if (fits) return; a.style.height = 'auto'; a.style.height = a.scrollHeight + 2 + 'px'; };
const keyOf = id => 'rules-note:' + id;
const pending = new Map();
const noteOf = id => pending.get(id) ?? notes[id] ?? null;

function paint(id) {
  const it = items.get(id), n = noteOf(id);
  for (const b of $$('[data-choice]', it.note)) b.setAttribute('aria-pressed', b.dataset.choice === it.choice);
  for (const [k] of CHOICES) it.el.classList.toggle(k, it.choice === k);
  it.el.classList.toggle('has-word', !!(it.choice || it.area.value.trim()));
  if (it.kind !== 'free') {
    const changed = !!n && n.rule !== it.plain, was = $('.before', it.note);
    $('.since', it.note).hidden = !changed;
    if (changed) was.textContent = n.rule; else was.hidden = true;
  }
  count();
}

/** Puts the kept note into its field, but never while it is being typed in. */
function showNote(id) {
  const it = items.get(id);
  if (!it) return;
  if (!pending.has(id) && document.activeElement !== it.area) {
    const n = notes[id];
    if (it.area.value !== (n?.text ?? '')) { it.area.value = n?.text ?? ''; fit(it.area); }
    it.choice = n?.choice ?? null;
    it.base = n?.time ?? null;
  }
  paint(id);
}

// ---------- saving: first in the browser, then on disk ----------

const timers = new Map(), flying = new Set();
function edit(id) {
  const it = items.get(id);
  const last = Date.parse(noteOf(id)?.time ?? 0) || 0;
  const n = {
    id, part: it.part, kind: it.kind, title: it.title, choice: it.choice ?? null, text: it.area.value,
    time: new Date(Math.max(Date.now(), last + 1)).toISOString(), rule: it.read ?? it.plain, base: it.base ?? null, tab: TAB,
  };
  pending.set(id, n);
  try { localStorage.setItem(keyOf(id), JSON.stringify(n)); } catch { /* full or blocked: the note is still on its way to the file */ }
  paint(id); status();
  clearTimeout(timers.get(id));
  timers.set(id, setTimeout(() => push(id), 400));
}

async function push(id) {
  const n = pending.get(id);
  if (!n || flying.has(id)) return;
  flying.add(id);
  try {
    const r = await fetch('/api/note', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(n), signal: AbortSignal.timeout(5000) });
    const got = await r.json();
    if (!r.ok) { notesError = got.error; return; }
    gone = false; notesError = null; saves++;
    const it = items.get(id), now = pending.get(id);
    if (got.note) notes[id] = got.note; else delete notes[id];
    if (it) it.base = got.note?.time ?? null;
    // Someone else's words for the same note were there: they are put behind these.
    if (got.added && it) {
      const a = it.area, at = a.selectionStart;
      a.value = a.value === n.text ? got.note.text : a.value + '\n' + got.added;
      if (document.activeElement === a) a.setSelectionRange(at, at);
      fit(a);
      if (got.note?.choice && !it.choice) it.choice = got.note.choice;
    }
    if (now.time === n.time) {
      pending.delete(id);
      if (JSON.parse(localStorage.getItem(keyOf(id)) ?? 'null')?.time === n.time) localStorage.removeItem(keyOf(id));
      if (it) showNote(id);
    } else {
      now.base = it?.base ?? null;
      if (it) now.text = it.area.value;
      localStorage.setItem(keyOf(id), JSON.stringify(now));
      timers.set(id, setTimeout(() => push(id), 200));
    }
  } catch { gone = true; }
  finally { flying.delete(id); status(); }
}

function status() {
  const el = $('#saved');
  const say = gone ? ['Not connected: start rules.bat again. Your words are kept here.', 'gone'] : notesError ? ['Not saved: ' + notesError + '. Your words are kept here.', 'gone']
    : pending.size ? ['Saving', 'busy'] : ['Saved', 'ok'];
  if (el.textContent !== say[0]) el.textContent = say[0];
  el.className = say[1];
}

// Words from before a reload or a crash that never reached the file.
for (let i = 0; i < localStorage.length; i++) {
  const k = localStorage.key(i);
  if (!k.startsWith('rules-note:')) continue;
  try { const n = JSON.parse(localStorage.getItem(k)); if (n?.id) pending.set(n.id, n); } catch { /* not ours */ }
}
addEventListener('pagehide', () => {
  for (const n of pending.values()) fetch('/api/note', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(n), keepalive: true }).catch(() => {});
});

// ---------- how many are without a word ----------

const counted = () => $$('.item[data-id]').filter(e => items.get(e.dataset.id) && !e.classList.contains('left'));
let lastJump = null;
function count() {
  const all = counted(), open = all.filter(e => !e.classList.contains('has-word'));
  $('#left').innerHTML = !all.length ? '' : open.length ? `<b>${open.length}</b> still without a word <i aria-hidden="true">↓</i>` : 'Every one has a word';
  $('#left').disabled = !open.length;
}
$('#left').addEventListener('click', () => {
  const all = counted(), open = e => !e.classList.contains('has-word'), bar = $('#bar').offsetHeight;
  const seen = lastJump?.isConnected && (r => r.bottom > bar && r.top < innerHeight)(lastJump.getBoundingClientRect());
  const from = seen ? all.indexOf(lastJump) + 1 : all.findIndex(e => e.getBoundingClientRect().top > bar);
  const next = all.slice(Math.max(from, 0)).find(open) ?? all.find(open);
  if (!next) return;
  lastJump = next;
  next.scrollIntoView({ behavior: 'instant', block: innerHeight - bar > next.offsetHeight ? 'center' : 'start' });
  items.get(next.dataset.id).area.focus({ preventScroll: true });
});

// ---------- putting new content in without touching the notes ----------

/** Brings the children into this order without ever moving the one that is being typed in. */
function order(box, els) {
  const held = els.find(e => e.contains(document.activeElement));
  let before = !!held;
  if (!held) { els.forEach((e, i) => { if (box.children[i] !== e) box.insertBefore(e, box.children[i] ?? null); }); return; }
  for (const e of els) {
    if (e === held) { before = false; continue; }
    if (before) box.insertBefore(e, held); else box.append(e);
  }
}

function put(box, part, kind, all) {
  const els = [];
  for (const x of list(all)) {
    if (!x || typeof x !== 'object' || !plainOf(kind, x)) continue;   // nothing written in it yet
    const id = String(x.id ?? '').trim() || `${part}-${kind}-${els.length + 1}`;
    if (els.some(e => e.dataset.id === id)) { console.warn('the same id twice:', id); continue; }
    let it = items.get(id);
    if (!it) {
      const el = document.createElement('article');
      el.className = 'card item ' + kind; el.dataset.id = id; cut(el, kind === 'rule' || kind === 'ask');
      el.innerHTML = `<div class="sheet"></div><div class="strip">${noteHtml(kind)}</div>`;
      it = { el }; items.set(id, it);
      wireNote(id, $('.strip', el));
    }
    it.el.classList.remove('left');
    const html = draw[kind](x);
    if (it.html !== html) { it.html = html; $('.sheet', it.el).innerHTML = html; }
    if (kind === 'mask') {
      it.el.classList.toggle('best', x.grade === 'best');
      for (const [k, v] of Object.entries(colours(x.art))) it.el.style.setProperty(k, v);
    }
    if (kind === 'rule') {
      const rows = list(x.table?.rows).map(list);
      it.el.classList.toggle('wide', rows.length > 0);
      it.el.classList.toggle('many', rows[0]?.length > 4 && rows.some(r => r.slice(1).some(c => String(c).length > 20)));   // needs the whole card
      it.el.classList.toggle('long', rows.length > 7);
    }
    Object.assign(it, { part, kind, title: titleOf(kind, x), plain: plainOf(kind, x) });
    els.push(it.el);
  }
  if (els.length !== box.children.length || els.some((e, i) => box.children[i] !== e)) {
    for (const e of [...box.children]) {
      if (els.includes(e)) continue;
      if (document.activeElement === items.get(e.dataset.id)?.area) e.classList.add('left');   // gone, but being typed in: it leaves with the cursor
      else { e.remove(); items.delete(e.dataset.id); }
    }
    order(box, els);
  }
  box.hidden = !box.children.length;
  if (box.previousElementSibling?.className === 'sub') box.previousElementSibling.hidden = box.hidden;   // no heading over nothing
}

function free(id, part, words) {
  const el = $(`[data-free="${id}"]`);
  el.innerHTML = `<h3>${esc(words)}</h3><textarea rows="1" spellcheck="false" placeholder="Your words" aria-label="${esc(words)}"></textarea>`;
  cut(el, true);
  items.set(id, { el, part, kind: 'free', title: words, plain: '' });
  wireNote(id, el);
}
free('missing', 'all', 'Anything missing?');

/** Notes whose rule is no longer there: they stay to be read. */
function leftovers() {
  const box = $('#gone-list'), ids = Object.keys(notes).filter(id => !items.has(id));
  $('#gone').hidden = !ids.length;
  const html = ids.map(id => { const n = notes[id]; return `<div class="sheet"><h3>${esc(n.title)}</h3><p>${[Object.fromEntries(CHOICES)[n.choice], esc(n.text)].filter(Boolean).join('. ')}</p></div>`; }).join('');
  if (box.dataset.html !== html) { box.dataset.html = html; box.innerHTML = html; }
}

function show(all) {
  for (const p of PARTS) {
    const { data, state } = all.parts[p], sec = $('#' + p);
    $('.state', sec).textContent = state === 'ok' ? '' : state === 'missing' ? 'Not written yet.' : p + '.json cannot be read right now.';
    if (!data) continue;
    if (data.title) $('h2', sec).textContent = data.title;
    $('.line', sec).textContent = data.line ?? '';
    if (p === 'masks') {
      names = Object.fromEntries(list(data.masks).filter(m => m?.art && m.name).map(m => [m.art, m.name]));
      put($('.masks', sec), p, 'mask', data.masks);
      put($('.teams', sec), p, 'team', data.teams);
    }
    put($('.rules', sec), p, 'rule', data.rules);
    put($('.asks', sec), p, 'ask', data.ask);
    // Two in a row: a last one without a neighbour takes the whole row.
    const sub = $('.grid', sec).previousElementSibling, half = $$('.grid .item:not(.wide)', sec);
    if (sub?.className === 'sub') sub.hidden = !$('.grid .item', sec);
    half.forEach((e, i) => e.classList.toggle('solo', half.length % 2 === 1 && i === half.length - 1));
  }
  if (!restored) restore();
  for (const id of items.keys()) showNote(id);
  leftovers(); count();
}

let saves = 0;   // an answer that left before a save must not bring the older note back
async function look() {
  const before = saves;
  try {
    const all = await (await fetch('/api/rules?v=' + version, { signal: AbortSignal.timeout(5000) })).json();
    gone = false;
    if (!all.same && saves === before && !flying.size) {
      version = all.v; notesError = all.notesError; notes = all.notes;
      show(all);
    }
    for (const id of pending.keys()) if (!flying.has(id) && Date.now() - Date.parse(pending.get(id).time) > 400) push(id);
  } catch { gone = true; }
  status();
  setTimeout(look, 1500);
}

/** Words kept in the browser from an earlier visit go into their fields once. */
let restored = false;
function restore() {
  restored = true;
  for (const [id, n] of pending) {
    const it = items.get(id);
    if (!it || it.area.value) continue;
    it.area.value = n.text; it.choice = n.choice; it.base = n.base; fit(it.area); paint(id);
  }
}
addEventListener('resize', () => { for (const it of items.values()) fit(it.area); });
document.addEventListener('error', e => { if (e.target.matches?.('.item img')) e.target.style.visibility = 'hidden'; }, true);   // a face that is not painted yet
document.fonts.ready.then(() => { for (const it of items.values()) fit(it.area); });
look();
