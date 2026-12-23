// The rules page: shows docs/rules/{masks,progress,farming}.json and keeps the designer's notes in docs/rules/notes.json.
// Run by rules.bat (with --open) or the "rules" entry of .claude/launch.json. Node only, no packages, only on this PC.
//   node scripts/rules_page.mjs [--open] [--data <folder with the json files, for trials>]
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const PORT = 5177, HOST = '127.0.0.1', URL_OPEN = `http://${HOST}:${PORT}/`;
const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '..');
const pageDir = path.join(root, 'docs', 'rules');
const args = process.argv.slice(2);
const dataDir = args.includes('--data') ? path.resolve(args[args.indexOf('--data') + 1]) : pageDir;
const notesFile = path.join(dataDir, 'notes.json');
const PARTS = ['masks', 'progress', 'farming'];
const TYPES = { '.html': 'text/html; charset=utf-8', '.css': 'text/css; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.webp': 'image/webp', '.ttf': 'font/ttf' };

const readJson = file => JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));

// Other sessions rewrite the rules while the page is open: a half-written file must not empty the page, so the last good one stays.
const lastGood = {};
function readPart(name) {
  try {
    lastGood[name] = readJson(path.join(dataDir, name + '.json'));
    return { data: lastGood[name], state: 'ok' };
  } catch (e) {
    return { data: lastGood[name] ?? null, state: e.code === 'ENOENT' ? 'missing' : 'broken' };
  }
}

// Throws when the file is there but cannot be read: then nothing is written over it.
function readNotes() {
  let all;
  try { all = readJson(notesFile); }
  catch (e) { if (e.code === 'ENOENT') return { notes: {} }; throw new Error('notes.json cannot be read: ' + e.message); }
  if (!all || typeof all.notes !== 'object' || Array.isArray(all.notes)) throw new Error('notes.json has an unknown shape');
  return all;
}

const nap = new Int32Array(new SharedArrayBuffer(4));
function writeNotes(all) {
  const temp = notesFile + '.tmp';
  const fd = fs.openSync(temp, 'w');
  try { fs.writeSync(fd, JSON.stringify(all, null, 2) + '\n'); fs.fsyncSync(fd); } finally { fs.closeSync(fd); }
  // Windows refuses the rename while someone else has the file open for a moment.
  for (let i = 0; ; i++) {
    try { fs.renameSync(temp, notesFile); return; }
    catch (e) { if (i >= 20) throw e; Atomics.wait(nap, 0, 0, 25); }
  }
}

const lastTab = {};
/** Changes one note and nothing else. `base` is the time of the note the writer had before them. */
function saveNote(n) {
  const all = readNotes(), old = Object.hasOwn(all.notes, n.id) ? all.notes[n.id] : null;
  let text = n.text, choice = n.choice, added = '';
  // Written from an older state (a second window, or words kept while the server was gone): both texts stay.
  if (old && old.time !== n.base && lastTab[n.id] !== n.tab) {
    if (old.text && !text.includes(old.text)) {
      added = old.text;
      text = old.text.includes(text) ? old.text : text + '\n' + old.text;
    }
    choice ??= old.choice;
  }
  lastTab[n.id] = n.tab;
  if (!text.trim() && !choice) { delete all.notes[n.id]; if (old) writeNotes(all); return { note: null, added }; }
  const note = { part: n.part, kind: n.kind, title: n.title, choice, text, time: n.time, rule: n.rule };
  all.notes[n.id] = note;
  writeNotes(all);
  return { note, added };
}

const short = (v, max) => typeof v === 'string' && v.length <= max;
function checkNote(n) {
  return n && typeof n === 'object' && short(n.id, 120) && /^[a-z0-9][\w.:-]*$/i.test(n.id) && !(n.id in {})
    && [null, 'good', 'change', 'drop'].includes(n.choice) && short(n.text, 50000) && short(n.rule, 50000) && short(n.time, 40)
    && !Number.isNaN(Date.parse(n.time)) && (n.base === null || short(n.base, 40)) && short(n.tab, 60)
    && short(n.part, 60) && short(n.kind, 20) && short(n.title, 500);
}

function send(res, code, body, type = 'application/json; charset=utf-8') {
  res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff' });
  res.end(typeof body === 'string' || Buffer.isBuffer(body) ? body : JSON.stringify(body));
}
function sendFile(res, file) {
  fs.readFile(file, (e, buf) => e ? send(res, 404, { error: 'not here' }) : send(res, 200, buf, TYPES[path.extname(file)]));
}

const server = http.createServer((req, res) => {
  // Only this PC's own page may talk to it, not another site open in the same browser.
  const here = [`${HOST}:${PORT}`, `localhost:${PORT}`];
  if (!here.includes(req.headers.host) || (req.headers.origin && !here.some(h => req.headers.origin === 'http://' + h))) return send(res, 403, { error: 'only from this PC' });
  const url = new URL(req.url, URL_OPEN), p = url.pathname;
  let m;
  if (req.method === 'POST' && p === '/api/note') {
    if (!/^application\/json/.test(req.headers['content-type'] ?? '')) return send(res, 415, { error: 'json only' });
    const chunks = []; let size = 0;
    req.on('data', c => { size += c.length; if (size > 400000) req.destroy(); else chunks.push(c); });
    req.on('end', () => {
      let n;
      try { n = JSON.parse(Buffer.concat(chunks).toString('utf8')); } catch { return send(res, 400, { error: 'not json' }); }
      if (!checkNote(n)) return send(res, 400, { error: 'not a note' });
      try { send(res, 200, saveNote(n)); }
      catch (e) { console.error(e.message); send(res, 500, { error: e.message }); }
    });
    return;
  }
  if (req.method !== 'GET') return send(res, 405, { error: 'no' });
  if (p === '/api/rules') {
    const out = { page: 'mask-climb-rules', parts: Object.fromEntries(PARTS.map(n => [n, readPart(n)])), notes: {}, notesError: null };
    try { out.notes = readNotes().notes; } catch (e) { out.notesError = e.message; }
    const v = createHash('sha1').update(JSON.stringify(out)).digest('hex');
    return send(res, 200, url.searchParams.get('v') === v ? { v, same: true } : { v, ...out });
  }
  if (p === '/') return sendFile(res, path.join(pageDir, 'index.html'));
  if (['/page.css', '/page.js', '/loop.js'].includes(p)) return sendFile(res, path.join(pageDir, p.slice(1)));
  if ((m = /^\/art\/([a-z]+)\.webp$/.exec(p))) return sendFile(res, path.join(root, 'src', 'assets', 'art', `climb_mask_${m[1]}@2x.webp`));
  if ((m = /^\/fonts\/(Alegreya[A-Za-z-]+)\.ttf$/.exec(p))) return sendFile(res, path.join(root, 'unity', 'Assets', 'Resources', 'Fonts', m[1] + '.ttf'));
  send(res, 404, { error: 'not here' });
});

const openPage = () => { if (args.includes('--open')) spawn('cmd', ['/c', 'start', '', URL_OPEN], { detached: true, stdio: 'ignore' }).unref(); };
server.on('error', async e => {
  if (e.code !== 'EADDRINUSE') throw e;
  // Already running (from the app's browser pane, say): one server is enough, just open the page.
  const ours = await fetch(URL_OPEN + 'api/rules').then(r => r.json()).then(j => j.page === 'mask-climb-rules').catch(() => false);
  console.log(ours ? 'The rules page is already running.' : `Something else uses port ${PORT}.`);
  if (ours) openPage();
  process.exitCode = ours ? 0 : 1;
});
server.listen(PORT, HOST, () => { console.log(`The rules: ${URL_OPEN}`); openPage(); });
