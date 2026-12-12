#!/usr/bin/env python3
"""Adds an entry (or a reply) to the designer's Review page: docs/review/ in the MAIN checkout.

A chat never writes the JSON by hand. Examples:

  python review_add.py --job the-loop --kind balance --state provisional --title "The road on the bots" \
      --line "One honest line." --picture C:\\shots\\old.png:Before --picture C:\\shots\\new.png:After
  python review_add.py --job x --kind skills --title "..." --line "..." --cards cards.json
  python review_add.py --job x --kind balance --title "..." --line "..." --table table.md --row-ids
  python review_add.py --reply 2026-12-12_2231_the-loop "Moved the feed to 1.2 s as you asked."

Run it by its absolute path from any worktree: the entry always lands in the main checkout, where the page reads it
(this file finds it from its own location). Standard library only. Prints the new id.
"""
import argparse
import json
import re
import shutil
import sys
from datetime import datetime
from pathlib import Path

KINDS = ['visuals', 'balance', 'skills', 'tests', 'decision']
STATES = ['planned', 'provisional', 'built', 'played']
PICTURE_EXT = r'\.(png|jpe?g|webp|gif|svg)'


def main_checkout() -> Path:
    """The main checkout: the folder above scripts/, or above .claude/worktrees/<name>/ when run from a worktree."""
    here = Path(__file__).resolve().parent.parent
    parts = here.parts
    for i in range(len(parts) - 1):
        if parts[i] == '.claude' and parts[i + 1] == 'worktrees':
            return Path(*parts[:i])
    return here


ROOT = main_checkout()
REVIEW = ROOT / 'docs' / 'review'


def fail(message: str) -> None:
    print(f'review_add: {message}', file=sys.stderr)
    sys.exit(2)


def slug(text: str, limit: int = 40) -> str:
    s = re.sub(r'[^a-z0-9]+', '-', str(text).lower()).strip('-')
    return s[:limit].strip('-') or 'x'


def write_json(path: Path, data: object) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n', encoding='utf-8', newline='\n')


def now() -> datetime:
    return datetime.now().replace(microsecond=0)


def new_entry_id(at: datetime, title: str) -> str:
    base = f'{at:%Y-%m-%d_%H%M}_{slug(title)}'
    entries = REVIEW / 'entries'
    candidate, n = base, 2
    while (entries / f'{candidate}.json').exists():
        candidate, n = f'{base}-{n}', n + 1
    return candidate


def split_path_label(arg: str) -> tuple[Path, str]:
    """`path` or `path:label`. Windows paths have a colon too: the whole text wins if it is a file, else the label
    starts at the colon that follows the file extension."""
    whole = Path(arg)
    if whole.is_file():
        return whole, ''
    m = re.match(rf'^(.*{PICTURE_EXT}|.*\.(mp4|webm|mov)):(.*)$', arg, re.IGNORECASE)
    if m:
        return Path(m.group(1)), m.group(m.lastindex).strip()
    return whole, ''


def copy_media(source: Path, entry_id: str, used: set) -> str:
    if not source.is_file():
        fail(f'file not found: {source}')
    name = source.name
    n = 2
    while name in used:
        name = f'{source.stem}-{n}{source.suffix}'
        n += 1
    used.add(name)
    target = REVIEW / 'media' / entry_id / name
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)
    return f'{entry_id}/{name}'


def parse_table(path: Path, row_ids: str | None, entry_id: str) -> dict:
    if not path.is_file():
        fail(f'table file not found: {path}')
    lines = [ln.strip() for ln in path.read_text(encoding='utf-8-sig').splitlines()]
    block: list[str] = []
    for ln in lines:
        if ln.startswith('|'):
            block.append(ln)
        elif block:
            break
    if len(block) < 3:
        fail(f'no markdown table in {path} (needs a header row, a separator row and rows)')

    def cells(ln: str) -> list[str]:
        ln = ln.strip()
        ln = ln[1:] if ln.startswith('|') else ln
        ln = ln[:-1] if ln.endswith('|') else ln
        return [c.strip() for c in ln.split('|')]

    columns = cells(block[0])
    if not all(re.fullmatch(r':?-{2,}:?', c.replace(' ', '')) for c in cells(block[1])):
        fail('the second line of the table must be the |---|---| separator')
    rows = [cells(ln) for ln in block[2:]]
    for r in rows:
        if len(r) != len(columns):
            fail(f'a table row has {len(r)} cells, the header has {len(columns)}: {r}')

    id_cols: list[int] | None = None
    hidden: set = set()
    if row_ids and row_ids != 'auto':
        id_cols = []
        for name in row_ids.split(','):
            name = name.strip()
            if name.isdigit():
                id_cols.append(int(name) - 1)
            elif name in columns:
                id_cols.append(columns.index(name))
            else:
                fail(f'--row-ids: no column "{name}" (columns: {columns})')
        hidden = set(id_cols) if len(id_cols) == 1 and columns[id_cols[0]].lower() == 'id' else set()

    def key(r: list[str], n_cols: int) -> str:
        cols = id_cols if id_cols is not None else list(range(n_cols))
        return slug('-'.join(r[c] for c in cols))

    ids = [key(r, 1) for r in rows]
    if id_cols is None and len(set(ids)) < len(ids):
        ids = [key(r, 2) for r in rows]  # the first cell repeats: first and second cell together
    if len(set(ids)) < len(ids):
        ids = [f'r{i + 1}' for i in range(len(rows))]
    keep = [i for i in range(len(columns)) if i not in hidden]
    return {
        'columns': [columns[i] for i in keep],
        'rows': [{'id': f'{entry_id}#{rid}', 'cells': [r[i] for i in keep]} for rid, r in zip(ids, rows)],
    }


def load_cards(path: Path, entry_id: str) -> list:
    if not path.is_file():
        fail(f'cards file not found: {path}')
    data = json.loads(path.read_text(encoding='utf-8-sig'))
    if isinstance(data, dict):
        data = data.get('cards')
    if not isinstance(data, list) or not data:
        fail('the cards file must be a JSON list of cards (or {"cards": [...]})')
    out, seen = [], set()
    for i, c in enumerate(data):
        if not isinstance(c, dict) or not c.get('name'):
            fail(f'card {i + 1} needs a "name"')
        if c.get('state') and c['state'] not in STATES:
            fail(f'card "{c["name"]}": state must be one of {STATES}')
        base = slug(c.get('id') or c['name'])
        if c.get('id') and str(c['id']).startswith(entry_id + '#'):
            base = str(c['id'])[len(entry_id) + 1:]
        cid, n = base, 2
        while cid in seen:
            cid, n = f'{base}-{n}', n + 1
        seen.add(cid)
        card = {'id': f'{entry_id}#{cid}', **{k: v for k, v in c.items() if k != 'id'}}
        out.append(card)
    return out


def add_entry(a: argparse.Namespace) -> None:
    if not a.title:
        fail('--title is required')
    at = datetime.fromisoformat(a.at) if a.at else now()
    entry_id = new_entry_id(at, a.title)
    entry: dict = {'id': entry_id, 'at': at.isoformat(timespec='seconds')}
    if a.job:
        entry['job'] = a.job
    entry['kind'] = a.kind
    entry['title'] = a.title
    if a.line:
        entry['line'] = a.line
    if a.state:
        entry['state'] = a.state
    used: set = set()
    if a.picture:
        pics = []
        for arg in a.picture:
            src, lab = split_path_label(arg)
            pics.append({'src': copy_media(src, entry_id, used), **({'label': lab} if lab else {})})
        entry['pictures'] = pics
    if a.clip:
        src, _ = split_path_label(a.clip)
        entry['clip'] = copy_media(src, entry_id, used)
    if a.table:
        entry['table'] = parse_table(Path(a.table), a.row_ids, entry_id)
    if a.cards:
        entry['cards'] = load_cards(Path(a.cards), entry_id)
    write_json(REVIEW / 'entries' / f'{entry_id}.json', entry)
    print(entry_id)


def add_reply(to: str, text: str) -> None:
    at = now()
    target = re.sub(r'^\d{4}-\d\d-\d\d_\d{4}_', '', to.split('#')[-1] if '#' in to else to)
    base = f'{at:%Y-%m-%d_%H%M%S}_reply-{slug(target, 30)}'
    rid, n = base, 2
    while (REVIEW / 'replies' / f'{rid}.json').exists():
        rid, n = f'{base}-{n}', n + 1
    write_json(REVIEW / 'replies' / f'{rid}.json', {'id': rid, 'at': at.isoformat(timespec='seconds'), 'to': to, 'text': text})
    print(rid)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('--job', help='the job the entry belongs to, e.g. the-loop')
    p.add_argument('--kind', choices=KINDS, default='decision')
    p.add_argument('--title')
    p.add_argument('--line', help="Claude's one honest line")
    p.add_argument('--state', choices=STATES)
    p.add_argument('--picture', action='append', metavar='PATH[:LABEL]', help='a picture, copied in; repeatable (two = side by side)')
    p.add_argument('--clip', metavar='PATH', help='an mp4 or webm, copied in')
    p.add_argument('--table', metavar='FILE.md', help='a markdown table (the first one in the file)')
    p.add_argument(
        '--row-ids', nargs='?', const='auto', metavar='COLUMNS',
        help='how table rows get their ids: bare = the first cell (the first two when it repeats); '
        '"Class,Tier" = those columns; a single column named id is used as the id and not shown',
    )
    p.add_argument('--cards', metavar='FILE.json', help='a JSON list of cards: name, line, numbers, icon, group, tag, state, optional id')
    p.add_argument('--reply', nargs=2, metavar=('ID', 'TEXT'), help='a reply to an entry, card or row id (or "general")')
    p.add_argument('--at', help='time of the entry, e.g. 2026-12-12T22:31:00 (default: now)')
    a = p.parse_args()
    if not REVIEW.parent.is_dir():
        fail(f'no docs folder at {REVIEW.parent}')
    if a.reply:
        if a.title or a.picture or a.clip or a.table or a.cards:
            fail('--reply stands alone')
        add_reply(a.reply[0], a.reply[1])
    else:
        add_entry(a)


if __name__ == '__main__':
    main()
