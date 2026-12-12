import { artUrl, iconUrl } from './assets';
import { clock, esc, recall, remember } from './dom';

/**
 * The Review tab: every change of the work as an entry the designer reacts to (Like, Dislike, a note), plus one box
 * for general notes. Entries and Claude's replies are files in docs/review/ (written with scripts/review_add.py), his
 * reactions go to docs/review/notes.json through the dev server (`codexReview` in vite.config.ts). The feed is read
 * from the server, never imported, so a new entry or a saved Like never reloads the page.
 */

type Num = string | number;
interface Pic { src: string; label?: string }
interface Card { id: string; name: string; line?: string; numbers?: Num[] | Record<string, Num>; icon?: string; group?: string; state?: string; tag?: string }
interface Row { id: string; cells: Num[] }
interface Entry {
  id: string;
  at: string;
  job?: string;
  kind?: string;
  title?: string;
  line?: string;
  state?: string;
  pictures?: Pic[];
  clip?: string | { src: string; label?: string };
  table?: { columns: string[]; rows: Row[] };
  cards?: Card[];
}
interface Reply { id: string; at: string; to: string; text: string }
interface Reaction { like: number; note: string; at: string }
interface Notes { general: string; seen: string; reactions: Record<string, Reaction> }
interface Feed { entries: Entry[]; replies: Reply[]; notes: Notes; problems: { file: string; error: string }[]; sig: string }

const KINDS = ['visuals', 'balance', 'skills', 'tests', 'decision'];
const STATES: Record<string, string> = {
  planned: 'Planned: not built yet',
  provisional: 'Built, but the numbers will change',
  built: 'Built',
  played: 'Played in the game',
};
const SHOWS: [string, string][] = [
  ['all', 'All'],
  ['new', 'New since your last visit'],
  ['open', 'Not reacted to yet'],
  ['liked', 'Liked'],
  ['disliked', 'Disliked'],
];

// --- The feed, shared by the tab and the badge on it --------------------------------------------------------------

let feed: Feed | null = null;
let offline = false;
const listeners = new Set<() => void>();

async function loadFeed(): Promise<void> {
  try {
    const res = await fetch('/__review/feed');
    if (!res.ok) throw new Error(String(res.status));
    feed = (await res.json()) as Feed;
    offline = false;
  } catch {
    offline = true;
  }
  for (const fn of listeners) fn();
}

/** What "new" is measured against: the newest entry he had been shown when this browser tab began. */
function getSince(): string {
  return recall<string | null>('review.since', null) ?? feed?.notes.seen ?? '';
}

const newest = (f: Feed) => f.entries.reduce((m, e) => (e.at > m ? e.at : m), '');
const newCount = (f: Feed) => f.entries.filter((e) => e.at > f.notes.seen).length;

/** Loads the feed now, again every 30 s and when the window gets focus; puts the count of new entries on the tab. */
export function watchReview(tab: HTMLElement): void {
  const badge = document.createElement('b');
  badge.className = 'tab-n';
  badge.hidden = true;
  tab.append(badge);
  const count = () => {
    const n = feed && !location.hash.startsWith('#review') ? newCount(feed) : 0;
    badge.hidden = n === 0;
    badge.textContent = String(n);
    badge.title = `${n} new since your last visit`;
  };
  listeners.add(count);
  window.addEventListener('hashchange', count);
  void loadFeed();
  window.setInterval(() => void loadFeed(), 30000);
  window.addEventListener('focus', () => void loadFeed());
}

// --- Small helpers ------------------------------------------------------------------------------------------------

const mediaUrl = (src: string) => '/__review/media/' + src.split('/').map(encodeURIComponent).join('/');
const label = (word: string) => word.charAt(0).toUpperCase() + word.slice(1);

function when(at: string): string {
  const d = new Date(at);
  if (Number.isNaN(d.getTime())) return at;
  return `${d.toLocaleDateString([], { weekday: 'short', day: 'numeric', month: 'short' })} · ${clock(d)}`;
}

/** Text with blank lines as paragraphs, everything escaped. */
function paras(text: string): string {
  return text
    .split(/\n\s*\n/)
    .map((p) => `<p>${esc(p.trim()).replace(/\n/g, '<br>')}</p>`)
    .join('');
}

function iconSrc(name?: string): string {
  if (!name) return '';
  return iconUrl(name) ?? artUrl(name) ?? (/[./]/.test(name) ? mediaUrl(name) : '');
}

function stateTag(state: string | undefined): string {
  return state ? `<span class="rv-tag s-${esc(state)}" title="${esc(STATES[state] ?? state)}">${esc(label(state))}</span>` : '';
}

// --- The tab -------------------------------------------------------------------------------------------------------

export function mountReview(root: HTMLElement): void {
  let show = recall('review.show', 'all');
  let kind = recall('review.kind', 'all');
  let notes: Notes = { general: '', seen: '', reactions: {} };
  let sig = '\u0000';
  let replyMap = new Map<string, Reply[]>();
  let index = new Map<string, HTMLElement[]>();
  let problemKey = '';
  let inflight = 0;

  root.innerHTML = `
    <aside class="rv-side paper">
      <h3>Show</h3>
      <div class="rv-filters" data-filter="show"></div>
      <h3>Kind</h3>
      <div class="rv-filters" data-filter="kind"></div>
      <button class="btn rv-seen">Mark all as seen</button>
    </aside>
    <div class="rv-main">
      <section class="rv-general paper" data-rid="general" data-part="note">
        <div class="rv-general-head"><h2>Notes and preferences</h2><span class="rx-saved"></span></div>
        <textarea class="rx-text" data-rid="general" spellcheck="true" placeholder="What you like, what you don't, how you want things shown, anything for the next chat to know…"></textarea>
        <div class="rx-thread"></div>
        <p class="hint">Saved as you write, to <code>docs/review/notes.json</code>. Every Claude chat reads it when it starts.</p>
      </section>
      <div class="rv-fresh" hidden>Something new came in. <button class="btn" data-act="fresh">Show it</button></div>
      <div class="rv-feed"></div>
      <p class="rv-problems hint"></p>
    </div>`;

  const showBox = root.querySelector<HTMLElement>('[data-filter="show"]')!;
  const kindBox = root.querySelector<HTMLElement>('[data-filter="kind"]')!;
  const general = root.querySelector<HTMLElement>('.rv-general')!;
  const generalText = general.querySelector<HTMLTextAreaElement>('textarea')!;
  const generalThread = general.querySelector<HTMLElement>('.rx-thread')!;
  const fresh = root.querySelector<HTMLElement>('.rv-fresh')!;
  const feedBox = root.querySelector<HTMLElement>('.rv-feed')!;
  const problems = root.querySelector<HTMLElement>('.rv-problems')!;

  // --- What an entry is, for the filters

  const partIds = (e: Entry): string[] => [e.id, ...(e.cards ?? []).map((c) => c.id), ...(e.table?.rows ?? []).map((r) => r.id)];
  const reaction = (id: string): Reaction | undefined => notes.reactions[id];
  const flags = (e: Entry) => {
    const rs = partIds(e).map(reaction).filter((r): r is Reaction => !!r);
    return {
      isNew: e.at > getSince(),
      reacted: rs.some((r) => r.like !== 0 || r.note.trim() !== ''),
      liked: rs.some((r) => r.like === 1),
      disliked: rs.some((r) => r.like === -1),
    };
  };
  const matchesShow = (e: Entry, s: string): boolean => {
    const f = flags(e);
    return s === 'all' || (s === 'new' && f.isNew) || (s === 'open' && !f.reacted) || (s === 'liked' && f.liked) || (s === 'disliked' && f.disliked);
  };
  const matchesKind = (e: Entry, k: string): boolean => k === 'all' || (e.kind ?? 'other') === k;

  // --- Drawing

  function buttons(rid: string, compact: boolean): string {
    return `<div class="rx" data-rid="${esc(rid)}" data-part="buttons">
      <button class="chip rx-like" data-act="like">Like</button>
      <button class="chip rx-dislike" data-act="dislike">Dislike</button>
      ${compact ? '<button class="chip rx-notebtn" data-act="note">Note</button>' : ''}
      <span class="rx-saved"></span>
    </div>`;
  }

  function noteBox(rid: string, compact: boolean): string {
    return `<div class="rx-note" data-rid="${esc(rid)}" data-part="note" data-compact="${compact ? 1 : 0}" hidden>
      <textarea class="note rx-text" data-rid="${esc(rid)}" rows="2" spellcheck="true" placeholder="Your note…"></textarea>
      <div class="rx-thread"></div>
    </div>`;
  }

  function pictures(pics: Pic[]): string {
    const figs = pics.map((p) => {
      const name = p.label ?? '';
      return `<figure>${name ? `<figcaption>${esc(name)}</figcaption>` : ''}<img class="pic" src="${mediaUrl(p.src)}" alt="${esc(name)}" data-name="${esc(p.src.split('/').pop() ?? p.src)}" data-full="${mediaUrl(p.src)}" data-cap="${esc(name)}" loading="lazy"></figure>`;
    });
    return `<div class="rv-pics ${pics.length > 1 ? 'n2' : 'n1'}">${figs.join('')}</div>`;
  }

  function clip(c: NonNullable<Entry['clip']>): string {
    const src = typeof c === 'string' ? c : c.src;
    const name = typeof c === 'string' ? '' : c.label ?? '';
    return `<figure class="rv-clipbox">${name ? `<figcaption>${esc(name)}</figcaption>` : ''}<video class="rv-clip" controls preload="metadata" src="${mediaUrl(src)}" data-name="${esc(src.split('/').pop() ?? src)}"></video></figure>`;
  }

  function table(t: NonNullable<Entry['table']>): string {
    const cols = t.columns.length + 1;
    const head = t.columns.map((c) => `<th>${esc(c)}</th>`).join('') + '<th></th>';
    const body = t.rows
      .map(
        (r) => `<tr class="rv-row">${r.cells.map((c) => `<td>${esc(String(c))}</td>`).join('')}<td class="rx-cell">${buttons(r.id, true)}</td></tr>
      <tr class="rv-rownote"><td colspan="${cols}">${noteBox(r.id, true)}</td></tr>`,
      )
      .join('');
    return `<div class="rv-table-wrap"><table class="rv-table"><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></div>`;
  }

  function numbers(n: Card['numbers']): string {
    if (!n) return '';
    const pills = Array.isArray(n)
      ? n.map((v) => `<span class="rv-num">${esc(String(v))}</span>`)
      : Object.entries(n).map(([k, v]) => `<span class="rv-num"><small>${esc(k)}</small> ${esc(String(v))}</span>`);
    return `<div class="rv-nums">${pills.join('')}</div>`;
  }

  function cards(list: Card[], entryState?: string): string {
    const groups = new Map<string, Card[]>();
    for (const c of list) groups.set(c.group ?? '', [...(groups.get(c.group ?? '') ?? []), c]);
    return [...groups]
      .map(([name, cs]) => {
        const items = cs
          .map((c) => {
            const src = iconSrc(c.icon);
            const icon = src ? `<img class="rv-icon" src="${src}" alt="" data-soft>` : '';
            return `<div class="rv-card">
              <div class="rv-card-top">${icon}<div class="rv-card-text">
                <div class="rv-card-name"><b>${esc(c.name)}</b>${c.tag ? `<span class="rv-kind">${esc(c.tag)}</span>` : ''}${c.state && c.state !== entryState ? stateTag(c.state) : ''}</div>
                ${c.line ? `<p>${esc(c.line)}</p>` : ''}
              </div></div>
              ${numbers(c.numbers)}
              ${buttons(c.id, true)}
              ${noteBox(c.id, true)}
            </div>`;
          })
          .join('');
        return `${name ? `<h3 class="rv-group">${esc(name)}</h3>` : ''}<div class="rv-cards">${items}</div>`;
      })
      .join('');
  }

  function entry(e: Entry): string {
    const isNew = e.at > getSince();
    const k = e.kind ?? 'other';
    return `<article class="rv-entry paper" data-id="${esc(e.id)}">
      <div class="rv-head">
        <span class="rv-when">${esc(when(e.at))}</span>
        ${e.job ? `<span class="rv-job">${esc(e.job)}</span>` : ''}
        <span class="rv-tag k-${esc(k)}">${esc(label(k))}</span>
        ${stateTag(e.state)}
        ${isNew ? '<span class="rv-tag rv-new">New</span>' : ''}
      </div>
      <h2>${esc(e.title ?? e.id)}</h2>
      ${e.line ? `<div class="rv-line"><b>Claude</b>${paras(e.line)}</div>` : ''}
      ${e.pictures?.length ? pictures(e.pictures) : ''}
      ${e.clip ? clip(e.clip) : ''}
      ${e.table ? table(e.table) : ''}
      ${e.cards?.length ? cards(e.cards, e.state) : ''}
      <div class="rv-react">${buttons(e.id, false)}${noteBox(e.id, false)}</div>
    </article>`;
  }

  /** Updates the filter buttons where they stand: a rebuild between mousedown and mouseup would lose the click. */
  function syncFilters(box: HTMLElement, attr: 'show' | 'kind', items: { key: string; name: string; n: number }[], current: string): void {
    const same = [...box.querySelectorAll<HTMLElement>('.rv-f')].map((b) => b.dataset[attr]).join('|') === items.map((i) => i.key).join('|');
    if (!same) {
      box.innerHTML = items.map((i) => `<button class="rv-f" data-${attr}="${esc(i.key)}">${esc(i.name)}<span class="n"></span></button>`).join('');
    }
    box.querySelectorAll<HTMLElement>('.rv-f').forEach((b, i) => {
      b.classList.toggle('on', items[i].key === current);
      b.querySelector('.n')!.textContent = String(items[i].n);
    });
  }

  function drawSide(): void {
    if (!feed) return;
    const entries = feed.entries;
    const kinds = [...KINDS, ...new Set(entries.map((e) => e.kind ?? 'other').filter((k) => !KINDS.includes(k)))].filter((k) => entries.some((e) => (e.kind ?? 'other') === k));
    syncFilters(showBox, 'show', SHOWS.map(([key, name]) => ({ key, name, n: entries.filter((e) => matchesKind(e, kind) && matchesShow(e, key)).length })), show);
    syncFilters(
      kindBox,
      'kind',
      [{ key: 'all', name: 'All kinds', n: entries.filter((e) => matchesShow(e, show)).length }, ...kinds.map((k) => ({ key: k, name: label(k), n: entries.filter((e) => matchesShow(e, show) && matchesKind(e, k)).length }))],
      kind,
    );
  }

  function drawFeed(): void {
    if (!feed) return;
    const shown = feed.entries.filter((e) => matchesShow(e, show) && matchesKind(e, kind));
    feedBox.innerHTML = shown.length
      ? shown.map(entry).join('')
      : `<p class="rv-empty paper">${feed.entries.length ? 'Nothing in this view.' : 'No entries yet. Claude chats add them with <code>scripts/review_add.py</code>.'}</p>`;
    index = new Map();
    for (const el of root.querySelectorAll<HTMLElement>('[data-rid]')) {
      const id = el.dataset.rid!;
      index.set(id, [...(index.get(id) ?? []), el]);
    }
    for (const id of index.keys()) paint(id);
    const known = new Set(feed.entries.flatMap(partIds));
    const orphans = feed.replies.filter((r) => r.to !== 'general' && !known.has(r.to));
    generalThread.innerHTML = [...(replyMap.get('general') ?? []), ...orphans].map((r) => replyHtml(r, r.to !== 'general')).join('');
    problems.innerHTML = [
      ...feed.problems.map((p) => `Could not read <code>${esc(p.file)}</code>: ${esc(p.error)}`),
      ...(offline ? ['Not reaching the dev server: is it running?'] : []),
    ].join('<br>');
  }

  function replyHtml(r: Reply, about: boolean): string {
    return `<div class="rx-reply"><b>Claude</b><small>${esc(when(r.at))}${about ? ` · about ${esc(r.to)}` : ''}</small>${paras(r.text)}</div>`;
  }

  /** Brings every element of one reaction id in line with the notes (and the replies under it). */
  function paint(rid: string): void {
    const r = reaction(rid);
    const replies = replyMap.get(rid) ?? [];
    for (const el of index.get(rid) ?? []) {
      if (el.dataset.part === 'buttons') {
        el.querySelector('.rx-like')?.classList.toggle('on', r?.like === 1);
        el.querySelector('.rx-dislike')?.classList.toggle('on', r?.like === -1);
        const nb = el.querySelector('.rx-notebtn');
        if (nb) {
          const has = !!r?.note.trim();
          nb.classList.toggle('has', has || replies.length > 0);
        }
      } else if (el.dataset.part === 'note' && rid !== 'general') {
        const text = el.querySelector<HTMLTextAreaElement>('textarea')!;
        if (document.activeElement !== text && text.value !== (r?.note ?? '')) text.value = r?.note ?? '';
        el.querySelector('.rx-thread')!.innerHTML = replies.map((x) => replyHtml(x, false)).join('');
        if (el.dataset.compact === '0' || r?.note.trim() || replies.length) el.hidden = false;
      }
    }
  }

  function paintGeneral(): void {
    if (document.activeElement !== generalText && generalText.value !== notes.general) generalText.value = notes.general;
  }

  // --- Saving: one small patch a change, in order

  let chain: Promise<void> = Promise.resolve();
  const dirty = new Map<string, string>();
  const timers = new Map<string, number>();

  function mark(rid: string, text: string, bad = false): void {
    const targets =
      rid === 'general'
        ? [general.querySelector<HTMLElement>('.rx-saved')]
        : (index.get(rid) ?? []).filter((el) => el.dataset.part === 'buttons').map((el) => el.querySelector<HTMLElement>('.rx-saved'));
    for (const saved of targets) {
      if (!saved) continue;
      saved.innerHTML = text;
      saved.classList.toggle('bad', bad);
    }
  }

  function send(patch: Record<string, unknown>, rid?: string): void {
    if (rid) mark(rid, 'Saving…');
    inflight++;
    chain = chain.then(async () => {
      try {
        const res = await fetch('/__review/notes', { method: 'POST', body: JSON.stringify(patch) });
        if (!res.ok) throw new Error(String(res.status));
        if (rid) mark(rid, `Saved<i> ${clock(new Date())}</i>`);
      } catch {
        if (rid) mark(rid, 'Not saved: is the server running?', true);
      }
      inflight--;
    });
  }

  function flush(rid: string): void {
    window.clearTimeout(timers.get(rid));
    const text = dirty.get(rid);
    if (text === undefined) return;
    dirty.delete(rid);
    send(rid === 'general' ? { general: text } : { id: rid, note: text }, rid);
  }

  function setLocal(rid: string, change: { like?: number; note?: string }): void {
    const r: Reaction = notes.reactions[rid] ?? { like: 0, note: '', at: '' };
    if (change.like !== undefined) r.like = change.like;
    if (change.note !== undefined) r.note = change.note;
    if (r.like === 0 && !r.note.trim()) delete notes.reactions[rid];
    else notes.reactions[rid] = r;
  }

  function markSeen(): void {
    if (!feed || root.hidden) return;
    const latest = newest(feed);
    if (latest > notes.seen) {
      notes.seen = latest;
      send({ seen: latest });
    }
  }

  // --- Taking in a (new) feed

  const busy = () =>
    (document.activeElement instanceof HTMLTextAreaElement && root.contains(document.activeElement)) ||
    !!document.querySelector('.rv-box') ||
    [...root.querySelectorAll('video')].some((v) => !v.paused);

  function take(force = false): void {
    if (!feed) return;
    // "New" is measured against what he had seen when this browser tab began: fixed once, with the first feed.
    if (recall<string | null>('review.since', null) === null) remember('review.since', feed.notes.seen);
    const first = sig === '\u0000';
    const edits = dirty.size > 0 || inflight > 0;
    const pkey = JSON.stringify(feed.problems) + offline;
    if (!first && !force && feed.sig === sig && pkey === problemKey) {
      // Nothing new in the files; his notes may have changed in another tab.
      if (!edits && !busy()) adoptNotes();
      markSeen();
      return;
    }
    if (!first && !force && feed.sig !== sig && busy()) {
      fresh.hidden = false;
      return;
    }
    fresh.hidden = true;
    sig = feed.sig;
    problemKey = pkey;
    if (!edits) notes = structuredClone(feed.notes);
    replyMap = new Map();
    for (const r of feed.replies) replyMap.set(r.to, [...(replyMap.get(r.to) ?? []), r]);
    paintGeneral();
    drawSide();
    drawFeed();
    markSeen();
  }

  function adoptNotes(): void {
    if (!feed || JSON.stringify(feed.notes) === JSON.stringify(notes)) return;
    notes = structuredClone(feed.notes);
    for (const id of index.keys()) paint(id);
    paintGeneral();
    drawSide();
  }

  // --- Events

  root.addEventListener('click', (ev) => {
    const target = ev.target as HTMLElement;
    const filter = target.closest<HTMLElement>('.rv-f');
    if (filter) {
      if (filter.dataset.show) show = filter.dataset.show;
      if (filter.dataset.kind) kind = filter.dataset.kind;
      remember('review.show', show);
      remember('review.kind', kind);
      drawSide();
      drawFeed();
      return;
    }
    if (target.closest('.rv-seen')) {
      if (feed) {
        remember('review.since', newest(feed));
        markSeen();
        drawSide();
        drawFeed();
      }
      return;
    }
    if (target.closest('[data-act="fresh"]')) return take(true);
    const pic = target.closest<HTMLImageElement>('img.pic');
    if (pic) return lightbox(pic.dataset.full ?? pic.src, pic.dataset.cap ?? '');
    const act = target.closest<HTMLElement>('[data-act]');
    const rid = act?.closest<HTMLElement>('[data-rid]')?.dataset.rid;
    if (!act || !rid) return;
    if (act.dataset.act === 'like' || act.dataset.act === 'dislike') {
      const want = act.dataset.act === 'like' ? 1 : -1;
      const next = reaction(rid)?.like === want ? 0 : want;
      setLocal(rid, { like: next });
      paint(rid);
      drawSide();
      send({ id: rid, like: next }, rid);
    } else if (act.dataset.act === 'note') {
      const box = (index.get(rid) ?? []).find((el) => el.dataset.part === 'note');
      if (!box) return;
      box.hidden = !box.hidden;
      if (!box.hidden) box.querySelector('textarea')?.focus();
    }
  });

  root.addEventListener('input', (ev) => {
    const area = ev.target as HTMLElement;
    if (!(area instanceof HTMLTextAreaElement) || !area.dataset.rid) return;
    const rid = area.dataset.rid;
    if (rid === 'general') notes.general = area.value;
    else setLocal(rid, { note: area.value });
    dirty.set(rid, area.value);
    mark(rid, 'Saving…');
    window.clearTimeout(timers.get(rid));
    timers.set(rid, window.setTimeout(() => flush(rid), 1200));
    if (rid !== 'general') {
      const nb = (index.get(rid) ?? []).find((el) => el.dataset.part === 'buttons')?.querySelector('.rx-notebtn');
      nb?.classList.toggle('has', area.value.trim() !== '');
    }
  });
  // Leaving the box saves at once; the sidebar counts follow what was written.
  root.addEventListener('focusout', (ev) => {
    const area = ev.target as HTMLElement;
    if (area instanceof HTMLTextAreaElement && area.dataset.rid) {
      flush(area.dataset.rid);
      drawSide();
    }
  });
  const flushAll = () => {
    for (const [rid, text] of dirty) {
      navigator.sendBeacon('/__review/notes', JSON.stringify(rid === 'general' ? { general: text } : { id: rid, note: text }));
    }
    dirty.clear();
  };
  window.addEventListener('pagehide', flushAll);
  import.meta.hot?.on('vite:beforeFullReload', flushAll);

  // A picture or clip that isn't there gets a plain placeholder with its name.
  root.addEventListener(
    'error',
    (ev) => {
      const el = ev.target as HTMLElement;
      if (el.dataset.soft !== undefined) {
        el.remove();
      } else if (el.dataset.name) {
        const gone = document.createElement('div');
        gone.className = 'rv-missing';
        gone.textContent = `Missing: ${el.dataset.name}`;
        el.replaceWith(gone);
      }
    },
    true,
  );

  function lightbox(src: string, caption: string): void {
    const box = document.createElement('div');
    box.className = 'rv-box';
    box.innerHTML = `<img class="fit" src="${src}" alt="${esc(caption)}">`;
    const close = () => {
      box.remove();
      document.removeEventListener('keydown', onKey);
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') close();
    };
    box.addEventListener('click', (e) => {
      const img = e.target as HTMLElement;
      if (img.tagName === 'IMG') img.classList.toggle('fit');
      else close();
    });
    document.addEventListener('keydown', onKey);
    document.body.append(box);
  }

  listeners.add(() => take());
  window.addEventListener('hashchange', () => markSeen());
  take();
  void loadFeed();
}
