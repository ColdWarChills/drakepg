// Hand work to Gemini through Google's Antigravity CLI (agy) on the designer's PC. Started by scripts/gemini.cmd.
//
//   scripts\gemini.cmd ask <brief.md> [model]      answer what the brief asks (old form: scripts\gemini.cmd <brief.md> [model])
//   scripts\gemini.cmd review [<git range>]        code review of `git diff <range>` (no range = uncommitted changes vs HEAD)
//                      [--focus "<text>"]          one line saying what to look at
//   scripts\gemini.cmd tips <file> [<file> ...]    at most 7 ranked improvements to the files (code or docs)
//                      [--ask "<text>"]            replaces the default question
//   scripts\gemini.cmd image <brief.md>            one picture, copied next to the outputs as <name>.gemini.<n>.<ext>
//                      [--ref <picture>]           (repeatable) an existing picture to start from
//   scripts\gemini.cmd look <brief.md> --pic <picture> [--pic ...]   answer the brief about pictures it opens (read only)
//   shared: --model <id> (gemini-* only; default neon-high for ask/image, neon-xhigh for review/tips),
//           --out <folder>, --dry (write the message to <out>\prompt.txt and call nothing)
//
// Outputs: <name>.gemini.txt (the answer), <name>.gemini.json (agy's JSON), <name>.gemini_err.txt, <name>.agy_log.txt.
// ask/image write next to the brief (name = the brief's name); review/tips write to a fresh folder under the OS temp
// folder, drakepg-gemini\<date-time>-<command>\ (name = the command), printed at the end.
//
// Standing rules:
// - Claude's own shell is sandboxed and can't see agy or its login: run this through the terminal panel (run_in_terminal).
// - The message goes on stdin with no --print flag (agy reads the prompt from stdin then). --print=<message> broke on
//   Windows' ~32,000-char command line; stdin carried 120,000 chars on 2026-11-28.
// - Gemini is told to use no tools (except image, which needs its picture tool). agy runs with --sandbox and its tool
//   permission is "request-review", so an edit would wait for an approval that never comes; a run that stalled on one
//   (Carbon in plan mode, 2026-11-26) timed out with no answer. Never add --mode auto, --mode accept-edits or
//   --dangerously-skip-permissions; if something only works with one of those, it is not built.
// - The agy log names the model that answered and holds the account email: it is never written inside the repo
//   (with --out or a brief inside the repo, it goes to the temp folder instead).
// - Nothing personal in a message: the home folder is replaced by <HOME> (with a note, or Gemini reports it as a bug),
//   and the diff comes from `git diff` only (git show / git log -p would add author names). The one exception: an
//   image --ref path goes in as it is (Gemini needs it), so it carries the Windows user folder.
// - look: the pictures' folders go in --add-dir and their absolute paths in the message (like image --ref, so they
//   carry the Windows user folder); Gemini may use tools only to view them. Send 1280x720 JPGs, numbered in the brief.
// - Only Gemini models: agy also serves Claude and GPT ones, so any id not starting with gemini- is refused.
//   Carbon stalled with no answer three times (2026-11-26); `gemini-4-carbon-high` answered a look at six pictures in
//   300 s on 2026-12-21, and the designer asked for it that day ("use carbon high"): pass it with --model.
// - Size: agy cuts a message off after about 191,000 bytes and Gemini only sees the start (500,000 sent: "truncated
//   308613 bytes"; 182,000 arrived whole, 2026-11-28). So MAX_MESSAGE is 180,000 bytes: review splits by file into
//   several runs above it, and ask/tips refuse. One file's diff over FILE_CAP is left out and named (golden.json is a
//   5 MB line).
// - Pictures: the answer's last line is the saved file's path under ~\.gemini\antigravity-cli\brain\<conversation_id>\
//   (1024x1024 JPG, white background, no transparency). --ref works headless: the picture's folder goes in --add-dir and
//   its absolute path in the message (a .webp potion recoloured as asked, same bottle, 2026-11-28, ~55 s). agy has no
//   video tool, and its gemini-api plugin is a docs server only, so there is no video command.
// - agy runs in an empty temp folder (never the repo as its workspace). Times on 2026-11-28: ask 10 s, image 35-60 s,
//   neon-xhigh review of 13 KB 56-446 s, of 173-177 KB 598-664 s, of 27 KB 283 s, tips of one 16 KB file 410 s (all
//   under the 900 s cap). A review split in two parts runs them one after the other.
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const AGY = path.join(process.env.LOCALAPPDATA ?? '', 'agy', 'bin', 'agy.exe');
const HOME = os.homedir();
const FILE_CAP = 150_000;
const MAX_MESSAGE = 180_000; // bytes; agy truncates near 191,000
const bytes = (s) => Buffer.byteLength(s, 'utf8');
const DEFAULTS = {
  ask: { model: 'gemini-4-neon-high', timeout: 300 },
  image: { model: 'gemini-4-neon-high', timeout: 300 },
  look: { model: 'gemini-4-neon-high', timeout: 600 },
  review: { model: 'gemini-4-neon-xhigh', timeout: 900 },
  tips: { model: 'gemini-4-neon-xhigh', timeout: 900 },
};
const NO_TOOLS = 'Answer from this message alone. Use no tools, and read or write no files.';
const USAGE = `Usage:
  scripts\\gemini.cmd ask <brief.md> [model]          (old form: scripts\\gemini.cmd <brief.md> [model])
  scripts\\gemini.cmd review [<git range>] [--focus "<text>"]
  scripts\\gemini.cmd tips <file> [<file> ...] [--ask "<text>"]
  scripts\\gemini.cmd image <brief.md> [--ref <picture>]...
  scripts\\gemini.cmd look <brief.md> --pic <picture> [--pic <picture>]...
  shared: --model <gemini-id>  --out <folder>  --dry`;

function fail(msg, code = 1) {
  console.log(msg);
  process.exit(code);
}

// ---- arguments
const argv = process.argv.slice(2);
if (!argv.length) fail(USAGE);
const cmd = DEFAULTS[argv[0]] ? argv.shift() : 'ask';
const opt = { refs: [], pos: [] };
for (let i = 0; i < argv.length; i++) {
  const a = argv[i];
  const val = () => (i + 1 < argv.length && !argv[i + 1].startsWith('--') ? argv[++i] : fail(`${a} needs a value\n${USAGE}`));
  if (a === '--dry') opt.dry = true;
  else if (a === '--model') opt.model = val();
  else if (a === '--out') opt.out = path.resolve(val());
  else if (a === '--focus' && cmd === 'review') opt.focus = val();
  else if (a === '--ask' && cmd === 'tips') opt.ask = val();
  else if (a === '--ref' && cmd === 'image') opt.refs.push(path.resolve(val()));
  else if (a === '--pic' && cmd === 'look') opt.refs.push(path.resolve(val()));
  else if (a.startsWith('--')) fail(`unknown option ${a} for ${cmd}\n${USAGE}`);
  else opt.pos.push(a);
}
if (cmd === 'ask' && opt.pos.length === 2 && !opt.model) opt.model = opt.pos.pop();
if ((cmd === 'ask' || cmd === 'image' || cmd === 'look') && opt.pos.length !== 1) fail(USAGE);
if (cmd === 'look' && !opt.refs.length) fail(`look needs at least one --pic\n${USAGE}`);
const model = opt.model ?? DEFAULTS[cmd].model;
if (!model.startsWith('gemini-')) fail(`refused: "${model}" is not a Gemini model (ids start with gemini-)`);

// ---- helpers
const git = (args) => {
  const r = spawnSync('git', args, { cwd: REPO, encoding: 'utf8', maxBuffer: 512 * 1024 * 1024 });
  if (r.status !== 0) fail(`git ${args.join(' ')} failed:\n${r.stderr}`);
  return r.stdout;
};
const repoRoots = () => {
  const common = path.resolve(REPO, git(['rev-parse', '--git-common-dir']).trim());
  return [REPO, path.dirname(common)].map((p) => p.toLowerCase());
};
const insideRepo = (p) => repoRoots().some((r) => `${p.toLowerCase()}${path.sep}`.startsWith(`${r}${path.sep}`));
const escapeRe = (s) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
// C:\Users\x, C:/Users/x, C:\\Users\\x and Git Bash's /c/Users/x
const homeRe = new RegExp(escapeRe(HOME).replace(/^([A-Za-z]):/, '(?:$1:|/$1)').replace(/\\\\/g, '[\\\\/]+'), 'gi');
const scrub = (text) => text.replace(homeRe, '<HOME>');
const HOME_NOTE = '<HOME> stands for a home folder path removed from this message; it is not in the real files, do not report it.';
const PLAIN_PATHS = 'Write file paths as plain repo-relative text (src/x.ts:12), not links.';
const stamp = () => {
  const d = new Date();
  const p = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}${p(d.getMonth() + 1)}${p(d.getDate())}-${p(d.getHours())}${p(d.getMinutes())}${p(d.getSeconds())}`;
};
const readBrief = (p) => (existsSync(p) ? readFileSync(p, 'utf8') : fail(`no file ${p}`));
const conventions = () => {
  const text = readFileSync(path.join(REPO, 'CLAUDE.md'), 'utf8');
  const start = text.indexOf('\n## Conventions');
  if (start < 0) return '';
  const end = text.indexOf('\n## ', start + 5);
  return text.slice(start + 1, end < 0 ? undefined : end).trim();
};

// ---- the messages: each command returns { out, name, jobs: [{ message, suffix }], addDirs, notes }
function askJob() {
  const brief = path.resolve(opt.pos[0]);
  const message = `${scrub(readBrief(brief))}\n\n---\n${NO_TOOLS} Reply with only what the brief asks for.`;
  return { out: opt.out ?? path.dirname(brief), name: path.parse(brief).name, jobs: [{ message }] };
}

function imageJob() {
  const brief = path.resolve(opt.pos[0]);
  for (const r of opt.refs) if (!existsSync(r)) fail(`no picture ${r}`);
  const refs = opt.refs.length
    ? `\n\nStart from ${opt.refs.length > 1 ? 'these existing pictures' : 'this existing picture'} and keep everything the brief does not ask to change:\n${opt.refs.join('\n')}`
    : '';
  const message = `${scrub(readBrief(brief))}${refs}\n\n---\nMake exactly one picture with your image tool. Change, move or delete no other file. When the picture is saved, reply with only the absolute path of the saved picture file.`;
  const addDirs = [...new Set(opt.refs.map((r) => path.dirname(r)))];
  return { out: opt.out ?? path.dirname(brief), name: path.parse(brief).name, jobs: [{ message }], addDirs };
}

function lookJob() {
  const brief = path.resolve(opt.pos[0]);
  for (const r of opt.refs) if (!existsSync(r)) fail(`no picture ${r}`);
  const list = opt.refs.map((r, i) => `Picture ${i + 1}: ${r}`).join('\n');
  const message = `${scrub(readBrief(brief))}\n\nThe pictures (open and look at every one before answering; name them by number):\n${list}\n\n---\nUse your tools only to view these pictures. Write, change or delete no file and run no command. Reply with only what the brief asks for.`;
  const addDirs = [...new Set(opt.refs.map((r) => path.dirname(r)))];
  return { out: opt.out ?? path.dirname(brief), name: path.parse(brief).name, jobs: [{ message }], addDirs };
}

function reviewJob() {
  const range = opt.pos[0];
  if (opt.pos.length > 1 || range?.startsWith('-')) fail(USAGE);
  // One diff (keeps rename detection), cut into files at each "diff --git" line.
  const raw = git(['diff', '--no-color', '--no-ext-diff', range ?? 'HEAD']);
  if (!raw.trim()) fail(`no changes in ${range ?? 'the working tree vs HEAD'}`);
  const parts = [];
  const left = [];
  for (const d of raw.split(/^(?=diff --git )/m).filter(Boolean)) {
    const f = d.slice(0, d.indexOf('\n')).replace(/^diff --git a\/.* b\//, '');
    if (bytes(d) > FILE_CAP) left.push(`${f} (${bytes(d)} bytes)`);
    else parts.push(scrub(d));
  }
  if (!parts.length) fail(`nothing small enough to review; left out: ${left.join(', ')}`);
  const untracked = range ? [] : git(['ls-files', '--others', '--exclude-standard', '--directory']).split('\n').filter(Boolean);
  const head = [
    `Review this change to drakepg, a turn-based RPG: game rules and data in TypeScript under src/, the Unity C# game under unity/ (it reads src/data through unity/Assets/Resources/Data/game.json).`,
    `Diff: ${range ? `git diff ${range}` : 'uncommitted changes against HEAD'}.`,
    opt.focus ? `Look especially at: ${opt.focus}` : '',
    `Report bugs that break behaviour first, then broken project conventions (listed below). For each finding give the file and line, the concrete case that goes wrong, and a one-line fix. At most 12 findings, most serious first. No style remarks, no praise, no summary. If there is nothing to report, reply exactly "No findings." ${PLAIN_PATHS}`,
    left.length ? `Left out of this diff because too big (do not guess at them): ${left.join(', ')}` : '',
    untracked.length ? `New files not in this diff (not added to git yet): ${untracked.join(', ')}` : '',
  ].filter(Boolean).join('\n');
  const tail = `\n\n---\nReminder: bugs first, then conventions; file and line, the case that goes wrong, a one-line fix; at most 12; or "No findings." ${NO_TOOLS}`;
  const fixed = `${head}\n\n# Project conventions (from CLAUDE.md)\n\n${scrub(conventions())}\n\n# The diff\n\n`;
  // Split by file when the whole message would be too big.
  const chunks = [[]];
  let size = bytes(fixed) + bytes(tail) + 300; // room for the part line and the <HOME> note
  for (const p of parts) {
    if (size + bytes(p) + 1 > MAX_MESSAGE && chunks.at(-1).length) {
      chunks.push([]);
      size = bytes(fixed) + bytes(tail) + 300; // room for the part line and the <HOME> note
    }
    chunks.at(-1).push(p);
    size += bytes(p) + 1;
  }
  const n = chunks.length;
  const jobs = chunks.map((c, i) => ({
    message: `${n > 1 ? `(Part ${i + 1} of ${n} of one diff, split by file.)\n` : ''}${fixed}${c.join('\n')}${tail}`,
    suffix: n > 1 ? `.${i + 1}` : '',
  }));
  const notes = [left.length && `left out (too big): ${left.join(', ')}`, n > 1 && `split by file into ${n} runs`].filter(Boolean);
  return { out: opt.out ?? path.join(os.tmpdir(), 'drakepg-gemini', `${stamp()}-review`), name: 'review', jobs, notes };
}

function tipsJob() {
  if (!opt.pos.length) fail(USAGE);
  const shown = (p) => (insideRepo(p) ? path.relative(REPO, p).replace(/\\/g, '/') : path.basename(p));
  const files = opt.pos.map((f) => path.resolve(f)).map((p) => `=== ${shown(p)} ===\n${scrub(readBrief(p))}`);
  const question = opt.ask ?? 'What are the most valuable improvements to these files? They are part of drakepg, a turn-based RPG (TypeScript rules and data in src/, a Unity C# game in unity/).';
  const message = `${question}\nAnswer with at most 7 improvements, ranked, most valuable first. For each: what to change, why it matters, and the smallest change that does it. No style nitpicks. ${PLAIN_PATHS}\n\n${files.join('\n\n')}\n\n---\n${NO_TOOLS}`;
  return { out: opt.out ?? path.join(os.tmpdir(), 'drakepg-gemini', `${stamp()}-tips`), name: 'tips', jobs: [{ message }] };
}

// ---- one run: send the message, save the outputs
function send({ message, out, name, addDirs = [] }) {
  const file = (ext) => path.join(out, `${name}.${ext}`);
  const logDir = insideRepo(out) ? path.join(os.tmpdir(), 'drakepg-gemini', 'logs') : out;
  mkdirSync(logDir, { recursive: true });
  const log = insideRepo(out) ? path.join(logDir, `${stamp()}-${name}.agy_log.txt`) : file('agy_log.txt');
  // An xhigh model thinks longer than the 300 s of ask: a 5 KB design brief timed out at 304 s on 2026-12-17.
  // Carbon at high took 300 s for a look at six pictures (2026-12-21), the whole of ask's cap.
  const timeout = /xhigh|carbon/.test(model) ? Math.max(DEFAULTS[cmd].timeout, 900) : DEFAULTS[cmd].timeout;
  const args = ['--model', model, '--sandbox', '--output-format', 'json', '--print-timeout', `${timeout}s`, '--log-file', log];
  for (const d of addDirs) args.push('--add-dir', d);
  rmSync(log, { force: true });
  // agy starts in an empty folder, so no repo becomes its workspace.
  const work = path.join(os.tmpdir(), 'drakepg-gemini', 'empty');
  mkdirSync(work, { recursive: true });
  const started = Date.now();
  const run = spawnSync(AGY, args, {
    cwd: work, input: message, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, timeout: (timeout + 60) * 1000,
  });
  const seconds = Math.round((Date.now() - started) / 1000);
  writeFileSync(file('gemini.json'), run.stdout ?? '');
  writeFileSync(file('gemini_err.txt'), `${run.stderr ?? ''}${run.error ? `\n${run.error}` : ''}`);
  let json = {};
  try {
    json = JSON.parse(run.stdout) ?? {};
  } catch {
    // not JSON: the error file says why
  }
  const answer = json.response ?? '';
  writeFileSync(file('gemini.txt'), answer);
  let label = '?';
  try {
    label = readFileSync(log, 'utf8').match(/label="([^"]+)"/)?.[1] ?? '?';
  } catch {
    // no log
  }
  const ok = run.status === 0 && json.status === 'SUCCESS' && answer.trim() !== '';
  const timedOut = run.status === 3 || run.error?.code === 'ETIMEDOUT';
  const why = timedOut ? 'TIMED OUT' : ok ? 'answered' : `NO ANSWER (status ${json.status ?? '?'}, see ${file('gemini_err.txt')} and ${log})`;
  const extra = [json.finished_reason && `finished ${json.finished_reason}`, json.denied_actions?.length && `denied ${JSON.stringify(json.denied_actions)}`].filter(Boolean);
  console.log(`${name}: exit ${run.status}, ${seconds}s, model ${label}, ${why}${extra.length ? `, ${extra.join(', ')}` : ''}`);
  return { ok, answer, json, started, status: run.status };
}

// Picture paths in the answer that exist; else new pictures in agy's folder for that conversation.
// Never a --ref picture, never one older than the run.
function pictures(answer, json, started) {
  const refs = opt.refs.map((r) => r.toLowerCase());
  const fresh = (p) => existsSync(p) && statSync(p).mtimeMs >= started - 5000 && !refs.includes(p.toLowerCase());
  const found = [...answer.matchAll(/[A-Za-z]:[\\/][^\s"'<>|*?`]+?\.(?:png|jpe?g|webp|gif)\b/gi)].map((m) => path.resolve(m[0]));
  const real = [...new Set(found)].filter(fresh);
  if (real.length || !json.conversation_id) return real;
  const brain = path.join(HOME, '.gemini', 'antigravity-cli', 'brain', json.conversation_id);
  if (!existsSync(brain)) return [];
  return readdirSync(brain)
    .filter((f) => /\.(png|jpe?g|webp|gif)$/i.test(f))
    .map((f) => path.join(brain, f))
    .filter(fresh);
}

// ---- main
const job = { ask: askJob, image: imageJob, look: lookJob, review: reviewJob, tips: tipsJob }[cmd]();
for (const j of job.jobs) if (j.message.includes('<HOME>')) j.message += `\n${HOME_NOTE}`;
mkdirSync(job.out, { recursive: true });
if (opt.dry) {
  job.jobs.forEach(({ message }, i) => {
    const p = path.join(job.out, `prompt${i ? `.${i + 1}` : ''}.txt`);
    writeFileSync(p, message);
    console.log(`dry: ${bytes(message)} bytes -> ${p}`);
  });
  for (const n of job.notes ?? []) console.log(n);
  process.exit(0);
}
for (const j of job.jobs) if (bytes(j.message) > MAX_MESSAGE) fail(`message is ${bytes(j.message)} bytes, over ${MAX_MESSAGE} (agy cuts it off): send less`);
if (!existsSync(AGY)) fail(`agy not found at ${AGY}`);
let allOk = true;
for (const { message, suffix = '' } of job.jobs) {
  const name = `${job.name}${suffix}`;
  if (cmd === 'review' || cmd === 'tips') writeFileSync(path.join(job.out, `${name}.prompt.txt`), message);
  console.log(`${name}: sending ${bytes(message)} bytes to ${model}`);
  const r = send({ message, out: job.out, name, addDirs: job.addDirs });
  allOk &&= r.ok;
  if (cmd === 'image') {
    const pics = pictures(r.answer, r.json, r.started);
    if (!pics.length) {
      console.log('NO PICTURE');
      process.exit(1);
    }
    pics.forEach((p, i) => {
      const to = path.join(job.out, `${name}.gemini.${i + 1}${path.extname(p).toLowerCase()}`);
      copyFileSync(p, to);
      console.log(`picture: ${to}`);
    });
  }
}
for (const n of job.notes ?? []) console.log(n);
console.log(`out: ${job.out}`);
process.exit(allOk ? 0 : 1);
