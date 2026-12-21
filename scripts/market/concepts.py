"""Step 9: pick the kinds the ranking points to (D-K), list their hits for reading, score concepts A-K.

Usage:
  python concepts.py --pick            # picks D-K by the fixed rule, prints their hits, writes picks.csv
  python concepts.py --score           # scores every concept in concepts.json (self-published and publisher)

Pick rule: walk down the all-games ranking (lower end of the 1,000-review interval, qualifying
segments only: 5+ hits by 5+ developers); keep a segment only if it names a kind (a tag that is
not a flag, a generic word or a judgement tag) and no single game holds over half its reviews;
skip it when more than half of its hits (1,000+) are already hits of the kinds picked above.
Only segments made of developer-set tags count: no flag ([solo], [with others], [self-published],
[publisher]) and no judgement tag; publishing and play mode are scored afterwards, per concept.
Two earlier versions were dropped after looking: overlapping game sets (Jaccard > 0.3) let the same
FMV films through four times; allowing flags filled the list with "X + [publisher]" segments.
"""
import argparse
import collections
import csv
import json
import os

import numpy as np

from common import load, utf8, write_csv, OUT_DEFAULT, DB_DEFAULT, EVALUATIVE, LEVELS
import segments as S
import odds

HERE = os.path.dirname(os.path.abspath(__file__))


def pick(games, out, k=8, thr=0.3):
    A = S.Arrays(games)
    rows = list(csv.DictReader(open(os.path.join(out, "segments_all.csv"), encoding="utf-8")))
    rows = [r for r in rows if r["qualifies"] == "True" and r["kind"] == "True" and r["one_game"] == "False"
            and r["player_tag"] == "False" and "[" not in r["segment"]]
    rows.sort(key=lambda r: -float(r["lo1000"]))
    chosen = []
    for r in rows:
        seg = tuple(r["segment"].split(" + "))
        m = A.mask(seg)
        h = m & (A.d30 >= 1000)
        taken = np.zeros(A.n, bool)
        for c in chosen:
            taken |= c[1] & (A.d30 >= 1000)
        if (h & taken).sum() > 0.5 * h.sum():
            continue
        chosen.append((r, m))
        if len(chosen) == k:
            break
    out_rows = []
    for i, (r, m) in enumerate(chosen):
        idx = np.nonzero(m & (A.d30 >= 1000))[0]
        hits = sorted((games[j] for j in idx), key=lambda g: -g.d30)
        tc = collections.Counter(t for g in hits for t in g.tagset)
        shared = [t for t, c in tc.most_common() if c >= 0.5 * len(hits)]
        letter = "DEFGHIJK"[i]
        print(f"\n=== {letter}: {r['segment']}  games {r['games']}, hits@1000 {r['hits1000']} "
              f"({float(r['rate1000'])*100:.1f}%, lo {float(r['lo1000'])*100:.1f}), self-pub "
              f"{r['sp_hits1000']}/{r['sp_games']}, 2025 {r['hits2025']}/{r['n2025']}, 2026 {r['hits2026']}/{r['n2026']}")
        print("   tags in half the hits:", ", ".join(shared))
        for g in hits[:12]:
            print(f"   {g.d30:6} {g.name[:38]:38} ${g.price} sp={int(g.selfpub)} multi={int(g.multi)} | "
                  f"{(g.desc or '')[:150]}")
        out_rows.append([letter, r["segment"], r["games"], r["hits1000"], r["rate1000"], r["lo1000"],
                         r["sp_games"], r["sp_hits1000"], r["sp_rate1000"], "; ".join(shared),
                         "; ".join(f"{g.name} ({g.d30})" for g in hits[:12])])
    write_csv(os.path.join(out, "picks_D_to_K.csv"),
              ["letter", "segment", "games", "hits1000", "rate1000", "lo1000", "sp_games", "sp_hits1000",
               "sp_rate1000", "tags_in_half_the_hits", "top_hits"], out_rows)


def score_all(games, out):
    concepts = json.load(open(os.path.join(HERE, "concepts.json"), encoding="utf-8"))
    idf = odds.idf_table(games)
    g26 = [g for g in games if g.year == 2026]
    rows, near = [], []
    for c in concepts:
        for sp in (True, False):
            r = odds.score(games, c["tags"], c["multi"], sp, c["price"], c.get("demo", True),
                           c.get("chinese", False), False, 400, idf)
            n26 = 400 if sp else 200
            nb26 = odds.knn(g26, c["tags"], c["multi"], sp, n26, idf)
            k26 = sum(g.d30 >= 1000 for _, g in nb26)
            kn = r["knn"]
            row = [c["id"], c["name"], "self-published" if sp else "publisher", c["price"],
                   ", ".join(c["tags"]), "with others" if c["multi"] else "solo"]
            for L in LEVELS:
                k, n, p, lo, hi = kn[L]
                row += [k, n, p, lo, hi]
            for L in LEVELS:
                row += [r["model"][L][0]]
            row += [r["sens"][200][1000][2], r["sens"][800][1000][2], r["sim_range"][1], r["sim_range"][0],
                    "; ".join(r["model"][1000][1]), k26, len(nb26)]
            rows.append(row)
            for s, g in r["nb"][:15]:
                near.append([c["id"], "self-published" if sp else "publisher", round(s, 3), g.name, g.date,
                             g.price, g.d30, int(g.selfpub), int(g.multi), int(g.demo), int(g.schinese),
                             ", ".join(g.tags[:10])])
            print(f"{c['id']} {'self' if sp else 'pub '}: 1000 {kn[1000][0]}/{kn[1000][1]} "
                  f"{kn[1000][2]*100:.1f}% ({kn[1000][3]*100:.1f}-{kn[1000][4]*100:.1f}) | 3000 "
                  f"{kn[3000][0]} {kn[3000][2]*100:.1f}% | 300 {kn[300][2]*100:.1f}% | model 1000 "
                  f"{r['model'][1000][0]*100:.1f}% 3000 {r['model'][3000][0]*100:.2f}% | sim "
                  f"{r['sim_range'][1]:.2f}-{r['sim_range'][0]:.2f} | N200 {r['sens'][200][1000][2]*100:.1f} "
                  f"N800 {r['sens'][800][1000][2]*100:.1f} | 2026 only {k26}/{len(nb26)}")
    hdr = ["id", "name", "publishing", "price", "tags", "play"]
    for L in LEVELS:
        hdr += [f"nn_hits{L}", "nn_games", f"nn_rate{L}", f"nn_lo{L}", f"nn_hi{L}"]
    hdr += [f"model_p{L}" for L in LEVELS] + ["nn_rate1000_N200", "nn_rate1000_N800", "sim_min", "sim_max",
                                                "tags_model_does_not_know", "nn2026_hits1000", "nn2026_games"]
    write_csv(os.path.join(out, "concept_scores.csv"), hdr, rows)
    write_csv(os.path.join(out, "concept_nearest15.csv"),
              ["id", "publishing", "similarity", "name", "release", "price", "d30", "selfpub", "with_others",
               "demo", "schinese", "first_10_tags"], near)


def main():
    utf8()
    ap = argparse.ArgumentParser()
    ap.add_argument("--pick", action="store_true")
    ap.add_argument("--score", action="store_true")
    ap.add_argument("--db", default=DB_DEFAULT)
    ap.add_argument("--out", default=OUT_DEFAULT)
    a = ap.parse_args()
    games = load(a.db)
    if a.pick:
        pick(games, a.out)
    if a.score:
        score_all(games, a.out)


if __name__ == "__main__":
    main()
