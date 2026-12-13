import { createReadStream, existsSync, mkdirSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { resolve, sep } from 'node:path';
import { defineConfig, type Plugin } from 'vite';

/**
 * The codex page (codex.html, dev server only) keeps the designer's notes in docs/: GET `/__codex/<file>` reads one
 * ({ text, mtime }), PUT or POST ({ text, base }) writes it. A write whose `base` isn't the file's current time is
 * refused with 409 and the file as it is now, so a page never overwrites what a chat wrote meanwhile unknowingly.
 */
function codexNotes(): Plugin {
  const FILES: Record<string, string> = { notes: 'docs/NOTES.md', monsters: 'docs/MONSTER_NOTES.md' };
  return {
    name: 'codex-notes',
    configureServer(server) {
      server.middlewares.use('/__codex/', (req, res) => {
        const rel = FILES[(req.url ?? '').replace(/^\//, '').split('?')[0]];
        if (!rel) {
          res.statusCode = 404;
          res.end();
          return;
        }
        const path = resolve(server.config.root, rel);
        const read = () => ({ text: existsSync(path) ? readFileSync(path, 'utf8') : '', mtime: existsSync(path) ? statSync(path).mtimeMs : 0 });
        const reply = (status: number, body: unknown) => {
          res.statusCode = status;
          res.setHeader('content-type', 'application/json');
          res.end(JSON.stringify(body));
        };
        if (req.method === 'GET') return reply(200, read());
        if (req.method !== 'PUT' && req.method !== 'POST') return reply(405, {});
        let body = '';
        req.on('data', (chunk) => (body += chunk));
        req.on('end', () => {
          try {
            const { text, base } = JSON.parse(body) as { text: string; base?: number };
            const now = read();
            if (base !== undefined && base !== now.mtime) return reply(409, now);
            writeFileSync(path, text);
            reply(200, read());
          } catch {
            reply(400, {});
          }
        });
      });
    },
  };
}

/**
 * The Review page (codex.html#review, dev server only). GET `/__review/feed` reads docs/review/entries/*.json and
 * replies/*.json afresh on every request (a chat adds a file, the page shows it: no rebuild) together with the
 * designer's notes.json. GET `/__review/media/<path>` serves docs/review/media (pictures, clips; ranges for video).
 * POST/PUT `/__review/notes` changes ONE thing in notes.json: `{ id, like?, note? }`, `{ general }` or `{ seen }`.
 * The page only sends what changed, so two tabs never overwrite each other's reactions. Only this route writes it.
 */
function codexReview(): Plugin {
  const MEDIA: Record<string, string> = {
    png: 'image/png', jpg: 'image/jpeg', jpeg: 'image/jpeg', webp: 'image/webp', gif: 'image/gif', svg: 'image/svg+xml',
    mp4: 'video/mp4', webm: 'video/webm', mov: 'video/quicktime',
  };
  return {
    name: 'codex-review',
    configureServer(server) {
      const dir = resolve(server.config.root, 'docs/review');
      const notesPath = resolve(dir, 'notes.json');
      const json = (res: any, status: number, body: unknown) => {
        res.statusCode = status;
        res.setHeader('content-type', 'application/json');
        res.setHeader('cache-control', 'no-store');
        res.end(JSON.stringify(body));
      };
      const stamp = () => new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 19);

      /** Every .json in a folder; one that fails to read is listed in `problems` and skipped. */
      const readFolder = (sub: string) => {
        const items: any[] = [];
        const problems: { file: string; error: string }[] = [];
        let sig = '';
        const folder = resolve(dir, sub);
        if (existsSync(folder)) {
          for (const name of readdirSync(folder).sort()) {
            if (!name.endsWith('.json')) continue;
            const file = resolve(folder, name);
            try {
              const item = JSON.parse(readFileSync(file, 'utf8').replace(/^﻿/, ''));
              if (!item || typeof item !== 'object' || typeof item.id !== 'string' || !item.id) throw new Error('no id');
              items.push(item);
              sig += `${name}:${statSync(file).mtimeMs};`;
            } catch (e) {
              problems.push({ file: `${sub}/${name}`, error: String((e as Error).message) });
            }
          }
        }
        return { items, problems, sig };
      };

      /** His notes; `broken` when the file exists but can't be read (it is then never overwritten). */
      const readNotes = () => {
        const notes: { general: string; seen: string; reactions: Record<string, { like: number; note: string; at: string }> } = { general: '', seen: '', reactions: {} };
        if (!existsSync(notesPath)) return { notes, broken: '' };
        try {
          const v = JSON.parse(readFileSync(notesPath, 'utf8').replace(/^﻿/, ''));
          if (typeof v.general === 'string') notes.general = v.general;
          if (typeof v.seen === 'string') notes.seen = v.seen;
          if (v.reactions && typeof v.reactions === 'object') notes.reactions = v.reactions;
          return { notes, broken: '' };
        } catch (e) {
          return { notes, broken: String((e as Error).message) };
        }
      };

      server.middlewares.use('/__review/', (req, res) => {
        try {
          const url = (req.url ?? '').replace(/^\//, '').split('?')[0];
          if (url === 'feed') {
            if (req.method !== 'GET') return json(res, 405, {});
            const entries = readFolder('entries');
            const replies = readFolder('replies');
            const { notes, broken } = readNotes();
            const list = (a: any, b: any) => String(b.at ?? '').localeCompare(String(a.at ?? '')) || b.id.localeCompare(a.id);
            return json(res, 200, {
              entries: entries.items.sort(list),
              replies: replies.items.sort((a, b) => String(a.at ?? '').localeCompare(String(b.at ?? '')) || a.id.localeCompare(b.id)),
              notes,
              problems: [...entries.problems, ...replies.problems, ...(broken ? [{ file: 'notes.json', error: broken }] : [])],
              sig: entries.sig + replies.sig,
            });
          }
          if (url.startsWith('media/')) {
            if (req.method !== 'GET' && req.method !== 'HEAD') return json(res, 405, {});
            const root = resolve(dir, 'media');
            const file = resolve(root, decodeURIComponent(url.slice(6)));
            if (!file.startsWith(root + sep) || !existsSync(file) || !statSync(file).isFile()) return json(res, 404, {});
            const size = statSync(file).size;
            let start = 0;
            let end = size - 1;
            let status = 200;
            const range = /^bytes=(\d*)-(\d*)$/.exec(String(req.headers.range ?? ''));
            if (range && (range[1] || range[2])) {
              if (range[1]) {
                start = Number(range[1]);
                if (range[2]) end = Math.min(Number(range[2]), size - 1);
              } else {
                start = Math.max(0, size - Number(range[2]));
              }
              if (start > end || start >= size) {
                res.statusCode = 416;
                res.setHeader('content-range', `bytes */${size}`);
                return res.end();
              }
              status = 206;
            }
            res.statusCode = status;
            res.setHeader('content-type', MEDIA[file.split('.').pop()!.toLowerCase()] ?? 'application/octet-stream');
            res.setHeader('accept-ranges', 'bytes');
            res.setHeader('content-length', end - start + 1);
            res.setHeader('cache-control', 'max-age=300');
            if (status === 206) res.setHeader('content-range', `bytes ${start}-${end}/${size}`);
            if (req.method === 'HEAD') return res.end();
            return void createReadStream(file, { start, end }).pipe(res);
          }
          if (url === 'notes') {
            if (req.method !== 'PUT' && req.method !== 'POST') return json(res, 405, {});
            let body = '';
            req.on('data', (chunk) => (body += chunk));
            req.on('end', () => {
              try {
                const patch = JSON.parse(body);
                const { notes, broken } = readNotes();
                if (broken) return json(res, 409, { error: `docs/review/notes.json can't be read (${broken}); not overwritten` });
                if (typeof patch.general === 'string') notes.general = patch.general.slice(0, 50000);
                if (typeof patch.seen === 'string' && patch.seen > notes.seen) notes.seen = patch.seen.slice(0, 40);
                if (typeof patch.id === 'string' && patch.id && patch.id.length <= 300 && ('like' in patch || 'note' in patch)) {
                  const r = notes.reactions[patch.id] ?? { like: 0, note: '', at: '' };
                  if (patch.like === 1 || patch.like === -1 || patch.like === 0) r.like = patch.like;
                  if (typeof patch.note === 'string') r.note = patch.note.slice(0, 20000);
                  r.at = stamp();
                  if (r.like === 0 && !r.note.trim()) delete notes.reactions[patch.id];
                  else notes.reactions[patch.id] = r;
                }
                mkdirSync(dir, { recursive: true });
                writeFileSync(notesPath, JSON.stringify(notes, null, 2) + '\n');
                json(res, 200, { ok: true, at: stamp() });
              } catch {
                json(res, 400, {});
              }
            });
            return;
          }
          json(res, 404, {});
        } catch (e) {
          json(res, 500, { error: String((e as Error).message) });
        }
      });
    },
  };
}

export default defineConfig({
  // Relative paths so the build works from any subfolder (itch.io serves games from a CDN path).
  base: './',
  plugins: [codexNotes(), codexReview()],
  server: {
    // Not the game's source: other chats' worktrees under .claude/ (eight full checkouts, Unity caches included) and
    // .sim/ (script output and an audio lab, about 30,000 files). Watching them kept the dev server busy for a minute
    // or more after a start, the codex blank meanwhile (measured 2026-12-13).
    watch: { ignored: ['**/.claude/**', '**/.sim/**'] },
  },
  build: {
    outDir: 'dist',
    chunkSizeWarningLimit: 2000,
  },
});
