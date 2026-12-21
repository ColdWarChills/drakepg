"""Step 7: does "kind" predict anything? Build the ranking on 2025 releases only, test on 2026.

Usage: python holdout.py [--db PATH] [--out DIR]
Two runs: (a) all tags as listed; (b) developer-set tags only = each game's first 10 tags
(Steam lists tags by vote weight) minus EVALUATIVE judgement tags.
Writes holdout_segments_<run>.csv and prints the summary used in RESULT.md.
"""
import argparse
import os

import numpy as np

from common import load, wilson, spearman, write_csv, utf8, OUT_DEFAULT, DB_DEFAULT, EVALUATIVE
import segments as S


def run(games, label, out):
    A = S.Arrays(games)
    y25 = A.year == 2025
    y26 = A.year == 2026
    segs, pairs, triples, best = S.build(A, sub_rank=y25)
    allsegs = segs + pairs + [tuple(t) for t in triples]
    rows = []
    for s in allsegs:
        m = A.mask(s)
        n25, n26 = int((m & y25).sum()), int((m & y26).sum())
        h25 = int(((A.d30 >= 1000) & m & y25).sum())
        h26 = int(((A.d30 >= 1000) & m & y26).sum())
        devs25 = len(set(A.dev[m & y25 & (A.d30 >= 1000)]))
        lo25 = wilson(h25, n25)[1]
        rows.append((" + ".join(s), n25, h25, devs25, lo25, h25 / n25 if n25 else 0, n26, h26,
                     h26 / n26 if n26 else 0, m))
    q = [r for r in rows if r[2] >= 5 and r[3] >= 5 and r[6] >= 50]
    q.sort(key=lambda r: -r[4])
    lo = np.array([r[4] for r in q])
    r26 = np.array([r[8] for r in q])
    rho = spearman(lo, r26)
    k = max(1, len(q) // 10)
    top, rest = q[:k], q[k:]
    # segment-level: pooled 2026 rate of the top tenth vs the rest
    def pooled(rs):
        n = sum(r[6] for r in rs)
        h = sum(r[7] for r in rs)
        return h, n
    ht, nt = pooled(top)
    hr, nr = pooled(rest)
    # game-level: 2026 games inside any top-tenth segment vs all other 2026 games
    inside = np.zeros(A.n, bool)
    for r in top:
        inside |= r[9]
    gi = inside & y26
    go = (~inside) & y26
    hi_, ni_ = int(((A.d30 >= 1000) & gi).sum()), int(gi.sum())
    ho_, no_ = int(((A.d30 >= 1000) & go).sum()), int(go.sum())
    # wider net: every segment with 50+ games in both years, 2025 rate vs 2026 rate
    w = [r for r in rows if r[1] >= 50 and r[6] >= 50]
    rho_w = spearman([r[5] for r in w], [r[8] for r in w])
    # same at 300 reviews (more hits, less noise)
    w300 = []
    for r in w:
        m = r[9]
        a = ((A.d30 >= 300) & m & y25).sum() / r[1]
        b = ((A.d30 >= 300) & m & y26).sum() / r[6]
        w300.append((a, b))
    rho_300 = spearman([x[0] for x in w300], [x[1] for x in w300])
    # how many of the 2025 top-10 segments are still top-10% in 2026
    top_names = [r[0] for r in q[:40]]
    rank26 = sorted(q, key=lambda r: -wilson(r[7], r[6])[1])
    pos26 = {r[0]: i for i, r in enumerate(rank26)}
    write_csv(os.path.join(out, f"holdout_segments_{label}.csv"),
              ["segment", "n2025", "hits2025", "devs2025", "lo2025", "rate2025", "n2026", "hits2026",
               "rate2026", "rank2025", "rank2026"],
              [list(r[:9]) + [i + 1, pos26[r[0]] + 1] for i, r in enumerate(q)])
    print(f"--- run {label}")
    print(f"segments qualifying in 2025 (5+ hits by 5+ devs, 50+ games in 2026): {len(q)}")
    print(f"Spearman (2025 lower bound vs 2026 rate) over them: {rho:.3f}")
    print(f"Spearman, all {len(w)} segments with 50+ games both years, rate@1000: {rho_w:.3f}; rate@300: {rho_300:.3f}")
    print(f"top tenth ({k} segments) pooled 2026: {ht}/{nt} = {ht/max(nt,1):.4f}; rest pooled: {hr}/{nr} = {hr/max(nr,1):.4f}")
    print(f"2026 games inside a top-tenth segment: {hi_}/{ni_} = {hi_/max(ni_,1):.4f}  "
          f"wilson {wilson(hi_, ni_)[1]:.4f}-{wilson(hi_, ni_)[2]:.4f}; outside: {ho_}/{no_} = {ho_/max(no_,1):.4f}")
    print("2025 top 10 -> 2026 rank among", len(q), ":", [(n[:45], pos26[n] + 1) for n in top_names[:10]])
    return dict(n=len(q), rho=rho, rho_w=rho_w, rho_300=rho_300, nw=len(w), k=k, top=(ht, nt), rest=(hr, nr),
                inside=(hi_, ni_), outside=(ho_, no_))


def main():
    utf8()
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default=DB_DEFAULT)
    ap.add_argument("--out", default=OUT_DEFAULT)
    a = ap.parse_args()
    games = load(a.db)
    run(games, "alltags", a.out)
    for g in games:  # developer-set view: first 10 tags, no judgement tags
        g.tags = [t for t in g.tags[:10] if t not in EVALUATIVE]
        g.tagset = set(g.tags)
    run(games, "devtags", a.out)
    # without the FMV cluster, to see whether one cluster carries the result
    games2 = [g for g in load(a.db) if "FMV" not in g.tagset]
    run(games2, "alltags_noFMV", a.out)
    # self-published games only, so a publisher can't make a segment look good
    run([g for g in load(a.db) if g.selfpub], "selfpub_only", a.out)


if __name__ == "__main__":
    main()
