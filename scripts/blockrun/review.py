"""The review page's two files for job 2 of step 1 (block fight skills and loot), made from the data and the bot runs.

    python scripts/blockrun/review.py <game.json> <drops dir with drops_<class>.csv> <out dir> [measures.json] [second seed dir]
    (job 5's labels, verdicts and notes: scripts/blockrun/measures_job5.json; job 2b's: measures_job2b.json; job 2's: measures_job2.json)
    Job 5: the same runs into out/drops5 and drops5_s60 (only= kind:bash / kind:frost / kind:bandage), then
      python scripts/blockrun/review.py unity/Assets/Resources/Data/game.json scripts/blockrun/out/drops5 art/tests/loop \
        scripts/blockrun/measures_job5.json scripts/blockrun/out/drops5_s60
      The cap check: run.exe <game.json> mode=drops class=<c> tier=2 bot=plain roads=400 seed=30000|60000 csv=1 [orders=1]
    Job 2b, from the checkout root (runs in scripts/blockrun/out/drops2b and drops2b_s60):
      for c in warrior mage rogue:  run.exe <game.json> mode=drops class=$c csv=1 > out/drops2b/drops_$c.csv
                                    run.exe <game.json> mode=drops class=$c csv=1 orders=1 > out/drops2b/drops_${c}_orders.csv
      run.exe <game.json> mode=drops class=<c> csv=1 tier=1 seed=60000 only=<first tier I chest> > out/drops2b_s60/drops_<c>.csv
      python scripts/blockrun/review.py unity/Assets/Resources/Data/game.json scripts/blockrun/out/drops2b art/tests/loop \
        scripts/blockrun/measures_job2b.json scripts/blockrun/out/drops2b_s60
    (the runs: run.exe <game.json> mode=drops class=<c> csv=1 > drops_<c>.csv, plus orders=1 for the Heavy Pouch's slot
     orders into the same dir (appended); the second seed dir: the same at seed=60000, read for tier I where it has the row)

Writes <out>/job2_content.json (every kind, Special, weapon and charm as built) and <out>/job2_drops.md (one row a
class and drop: the slot kept and the play measure it moves, before and after, tier I and tier II). The numbers come
from the files; only the choice of measure per drop (MEASURE below) is written by hand.
"""
import csv
import json
import os
import sys

STATUS = {'shock': 'Shock', 'weaken': 'Weaken', 'war_cry': 'War Cry', 'burn': 'Burn', 'poison': 'Poison',
          'evasive': 'Evasive', 'expose': 'Expose', 'chill': 'Chill', 'regen': 'Regen', 'marked': 'Marked'}
CARRIES = {'poison': 'Poisoned', 'expose': 'Exposed', 'burn': 'Burning', 'chill': 'Chilled'}


def payoff_words(m):
    names = [CARRIES.get(x, STATUS.get(x, x)) for x in [m['payoff']['status']] + (m.get('also') or [])]
    first = ' or '.join(names)
    return f"+{pct(m['payoff']['bonus'])} on {'an' if first[0] in 'AEIOU' else 'a'} {first} foe"


def pct(v):
    return f"{round(v * 100)}%"


def runs(a, f=lambda v: f"{v:g}"):
    return " / ".join(f(v) for v in a)


def kind_numbers(k):
    parts = []
    if k.get('power'):
        hits = k.get('hits')
        if hits:
            parts.append("hits " + runs([f"{h} x {p:g}" for h, p in zip(hits, k['power'])], str))
        else:
            parts.append("hit x" + runs(k['power']))
    if k.get('heal'):
        parts.append("heals " + runs(k['heal'], pct))
    if k.get('guard'):
        parts.append("next blow x" + runs(k['guard']))
    if k.get('status'):
        odds = k.get('odds') or [1, 1, 1]
        turns = k['turns']
        who = 'you' if k.get('self') else 'foe'
        parts.append(f"{STATUS.get(k['status'], k['status'])} on {who} " + runs(odds, pct) + f", {runs(turns)} turns")
    if k.get('delay'):
        parts.append("cast back " + runs(k['delay']) + " s")
    if k.get('haste'):
        parts.append("next block sooner " + runs(k['haste']) + " s")
    if k.get('blunt'):
        parts.append("Blunt")
    if k.get('shield'):
        parts.append("a run of 3 shields")
    if k.get('payoff'):
        parts.append(payoff_words(k))
    return "Runs of 1 / 2 / 3: " + "; ".join(parts)


def special_numbers(s):
    parts = [f"pattern {'-'.join(str(p) for p in s['pattern'])}", f"hit x{s['power'][0]:g}"]
    if s.get('element'):
        parts.append(s['element'])
    if s.get('status'):
        parts.append(f"{STATUS[s['status']]} {s['turns'][0]} turns")
    if s.get('extra'):
        parts.append(f"{STATUS[s['extra']['status']]} {s['extra']['turns']} turns")
    if s.get('payoff'):
        parts.append(payoff_words(s))
    if s.get('delay'):
        parts.append(f"cast back {s['delay'][0]:g} s")
    if s.get('shield'):
        parts.append("shield")
    if s.get('low'):
        parts.append(f"+{pct(s['low'])} at half HP or less")
    if s.get('focus'):
        parts.append(f"{s['focus'][0]:g} s Focus back")
    return "; ".join(parts)


def weapon_numbers(w):
    parts = [f"a swing every {w['swing']:g} s", f"x{w['power']:g}" + (f" twice" if w.get('strikes', 1) > 1 else "")]
    if w.get('run'):
        parts.append(f"a run of {w['run']} +{pct(w['bonus'])}")
    if w.get('boltHaste'):
        parts.append("a landed bolt: next block 0.55 s sooner")
    if w.get('singleHaste'):
        parts.append("a single: next block 0.55 s sooner")
    if w.get('burst'):
        parts.append(f"a Special drops {w['burst']} blocks of slot 1")
    return "; ".join(parts)


def charm_numbers(c):
    if c.get('bag'):
        return "bag " + " / ".join(str(n) for n in c['bag']) + " of slots 1 / 2 / 3 (was 3 / 3 / 3)"
    if c.get('extra'):
        return f"the last {c['extra']} of a stop's opening blocks are of slot 1"
    return "after a run of 3 the next block is that kind"


def content(game):
    b = game['blocks']
    out = []

    def where(cls, typ, id_):
        c = b['classes'][cls]
        start = c['start']
        if (typ == 'kind' and id_ in start['kinds']) or (typ == 'special' and id_ == start['special']) \
                or (typ == 'weapon' and id_ == start['weapon']):
            return 'start'
        for t, chest in enumerate(c['chests']):
            if any(d['type'] == typ and d['id'] == id_ for d in chest):
                return ['tier I chest', 'tier II chest'][t]
        return None

    for cls, c in b['classes'].items():
        for k in c['kinds']:
            out.append({'id': k['id'], 'class': cls, 'type': 'kind', 'name': k['name'], 'icon': k['icon'],
                        'dye': f"#{k['dye']:06x}", 'text': k['text'], 'numbers': kind_numbers(k),
                        'where': where(cls, 'kind', k['id'])})
        for s in c['specials']:
            out.append({'id': s['id'], 'class': cls, 'type': 'special', 'name': s['name'], 'icon': s['icon'],
                        'text': s['text'], 'numbers': special_numbers(s), 'where': where(cls, 'special', s['id'])})
        for w in c['weapons']:
            out.append({'id': w['id'], 'class': cls, 'type': 'weapon', 'name': w['name'], 'icon': w['icon'],
                        'text': w['text'], 'numbers': weapon_numbers(w), 'where': where(cls, 'weapon', w['id']),
                        'item': w['item']})
    for ch in b['charms']:
        tiers = {t for c in b['classes'].values() for t, chest in enumerate(c['chests'])
                 for d in chest if d['type'] == 'charm' and d['id'] == ch['id']}
        out.append({'id': ch['id'], 'class': 'all', 'type': 'charm', 'name': ch['name'], 'icon': ch['icon'],
                    'text': ch['text'], 'numbers': charm_numbers(ch),
                    'where': ['tier I chest', 'tier II chest'][min(tiers)]})
    return out


# The play measure each drop is judged by comes from a list file (argument 4): [{class, build, measure, bot?, words?}],
# chosen by hand from the table; the numbers are read from the runs.
COLS = {'r1': 'single blocks played', 'r2': 'runs of 2 played', 'r3': 'runs of 3 played', 'spec': 'Specials fired',
        'def': 'Defends', 'casts': 'monster casts that went off', 'mon_s': 'seconds a monster', 'pots': 'potions drunk',
        'won': 'roads won (plain bot)', 'lost': 'blocks lost to a full row', 'slow_s': 'seconds of slow time',
        'r1_share': 'share of runs that are single blocks', 'r2_share': 'share of runs that are runs of 2',
        'r3_share': 'share of runs that are runs of 3', 'casts_pm': 'monster casts a minute', 'def_pm': 'Defends a minute',
        'spec_pm': 'Specials a minute', 'end_s': 'seconds of the end fight', 'r3_road': 'runs of 3 a road'}
# Derived from a row: shares of all runs played, and counts per minute of fighting (a shorter fight lowers every count).
SHARES = {'r1_share': 'r1', 'r2_share': 'r2', 'r3_share': 'r3'}
PER_MINUTE = {'casts_pm': 'casts', 'def_pm': 'def', 'spec_pm': 'spec'}


def value(row, col):
    if col in SHARES:
        total = sum(float(row[k]) for k in ('r1', 'r2', 'r3'))
        return f"{100 * float(row[SHARES[col]]) / total:.0f}%"
    if col in PER_MINUTE:
        return f"{60 * float(row[PER_MINUTE[col]]) / float(row['fight_s']):.1f}"
    if col == 'r3_road':
        return f"{float(row['r3']):.2f}"
    v = row[col]
    return f"{float(v):.1f}" if col.endswith('_s') else v


def load_rows(folder):
    rows = {}
    if not folder or not os.path.isdir(folder):
        return rows
    for name in os.listdir(folder):
        if not (name.startswith('drops_') and name.endswith('.csv')):
            continue
        with open(os.path.join(folder, name), encoding='utf-8') as f:
            for r in csv.DictReader(f):
                rows[(r['class'], r['build'], int(r['tier']), r['bot'])] = r
    return rows


def main():
    game_path, runs_dir, out_dir = sys.argv[1:4]
    game = json.load(open(game_path, encoding='utf-8'))
    items = content(game)
    with open(os.path.join(out_dir, 'job2_content.json'), 'w', encoding='utf-8') as f:
        json.dump(items, f, indent=2, ensure_ascii=False)
        f.write('\n')
    print(f"wrote {len(items)} entries")
    if len(sys.argv) > 4:
        measures = json.load(open(sys.argv[4], encoding='utf-8'))
        rows = load_rows(runs_dir)
        second = load_rows(sys.argv[5] if len(sys.argv) > 5 else None)
        lines = ["| Verdict | Class | Drop | What it is | Slot kept | What it changes | Tier I: before -> after | Tier II: before -> after | Note |",
                 "| :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- | :-- |"]
        verdicts = ('changes play', 'little', 'only strength', 'the bots cannot tell')
        kinds = {(cls, k['id']): k['name'] for cls, c in game['blocks']['classes'].items() for k in c['kinds']}
        for m in measures:
            cls, label, col, bot = m['class'], m['build'], m['measure'], m.get('bot', 'Good')
            base = m.get('base', 'start')
            verdict = m['verdict']
            assert verdict in verdicts, verdict
            typ, rest = label.split(':', 1)
            id_ = rest.split('@')[0].split('/')[0]
            start_kinds = game['blocks']['classes'][cls]['start']['kinds']
            if '@' in rest:
                old = start_kinds[int(rest.split('@')[1]) - 1]
                slot = f"{rest.split('@')[1]}, instead of {kinds[(cls, old)]}"
            elif '/' in rest:
                # a slot order: the start's kinds re-slotted (312: slot 1 holds the start's third kind)
                order = rest.split('/')[1]
                slot = "order " + ", ".join(kinds[(cls, start_kinds[int(ch) - 1])] for ch in order)
            else:
                slot = '-'
            name = next(i['name'] for i in items if i['id'] == id_ and i['type'] == typ)
            what = next(i['text'] for i in items if i['id'] == id_ and i['type'] == typ)
            cells = []
            for tier in (1, 2):
                a = value(rows[(cls, base, tier, bot)], col)
                b2 = value(rows[(cls, label, tier, bot)], col)
                cell = f"{a} -> {b2}"
                k2 = (cls, label, tier, bot)
                if k2 in second and (cls, base, tier, bot) in second:
                    cell += f" (seed 60000: {value(second[(cls, base, tier, bot)], col)} -> {value(second[k2], col)})"
                cells.append(cell)
            words = m.get('words') or COLS[col]
            if bot != 'Good' and col != 'won':
                words += ', for a player who plays blocks as they come'
            lines.append(f"| {verdict} | {cls.capitalize()} | {name} | {what} | {slot} | {words} | {cells[0]} | {cells[1]} | {m.get('note', '')} |")
        count = {v: sum(1 for m in measures if m['verdict'] == v) for v in verdicts}
        print("verdicts: " + ", ".join(f"{v} {n}" for v, n in count.items()))
        with open(os.path.join(out_dir, 'job2_drops.md'), 'w', encoding='utf-8') as f:
            f.write("\n".join(lines) + "\n")
        print(f"wrote {len(measures)} rows")


if __name__ == '__main__':
    main()
