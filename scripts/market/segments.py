"""Steps 4-6: segments (tags, pairs, triples), their numbers, the two rankings, the bottom 15.

Usage: python segments.py [--db PATH] [--out DIR]
Writes segments_all.csv, ranking_all_top40.csv, ranking_selfpub_top40.csv, bottom15_tags.csv.

Ranking rule (fixed before looking): rank by the lower end of the 95% Wilson interval of the
1,000-review rate. A segment qualifies with 5+ hits at 1,000 by 5+ different developers
(for the self-published list: 5+ self-published hits by 5+ developers). Flags: 2026 rate under
half the 2025 rate ("fading"), one game holding over half the segment's first-month reviews
("one game"), an evaluative player tag inside the segment ("player tag").
"""
import argparse
import os
from itertools import combinations

import numpy as np

from common import (EVALUATIVE, LEVELS, load, features, wilson, write_csv, utf8, OUT_DEFAULT,
                    DB_DEFAULT)

QUARTERS = ["2025Q1", "2025Q2", "2025Q3", "2025Q4", "2026Q1", "2026Q2", "2026Q3", "2026Q4"]
FLAGS = {"[solo]", "[with others]", "[self-published]", "[publisher]"}
# Words that say nothing about what the player does (fixed before looking at results).
GENERIC = {"Singleplayer", "Indie", "Casual", "2D", "3D", "Action", "Adventure", "Early Access",
           "Controller", "Colorful", "Stylized", "Multiplayer", "Realistic", "Fantasy", "Sci-fi",
           "Anime", "Cartoony", "Cartoon", "Minimalist", "Pixel Graphics", "Hand-drawn", "Retro",
           "Old School", "Female Protagonist", "Third Person", "First-Person", "Top-Down", "PvE",
           "Family Friendly", "Choices Matter", "Multiple Endings", "Linear", "Nonlinear", "Story Rich",
           "Comedy", "Dark", "Medieval", "Modern", "Futuristic", "Nudity", "Sexual Content", "Violent",
           "Gore", "1990's", "1980s", "Mature", "Character Customization", "Magic", "Combat"}


class Arrays:
    def __init__(self, games):
        self.g = games
        self.n = len(games)
        self.d30 = np.array([g.d30 for g in games])
        self.year = np.array([g.year for g in games])
        self.q = np.array([QUARTERS.index(g.quarter) for g in games])
        self.self = np.array([g.selfpub for g in games])
        self.multi = np.array([g.multi for g in games])
        self.price = np.array([g.price or 0 for g in games])
        self.dev = np.array([g.dev_key for g in games], dtype=object)
        self.feats = [features(g) for g in games]
        names = sorted({f for fs in self.feats for f in fs})
        self.names = names
        self.col = {f: i for i, f in enumerate(names)}
        F = np.zeros((self.n, len(names)), dtype=bool)
        for i, fs in enumerate(self.feats):
            for f in fs:
                F[i, self.col[f]] = True
        self.F = F
        self.base = {y: (self.d30[self.year == y] >= 1000).mean() for y in (2025, 2026)}

    def mask(self, seg):
        m = np.ones(self.n, dtype=bool)
        for f in seg:
            m &= self.F[:, self.col[f]]
        return m


def stats(A, seg, sub=None):
    m = A.mask(seg)
    if sub is not None:
        m = m & sub
    idx = np.nonzero(m)[0]
    d = A.d30[idx]
    r = {"segment": " + ".join(seg), "size": len(seg), "games": len(idx)}
    for L in LEVELS:
        k = int((d >= L).sum())
        p, lo, hi = wilson(k, len(idx))
        r[f"hits{L}"] = k
        r[f"rate{L}"], r[f"lo{L}"], r[f"hi{L}"] = p, lo, hi
    hit = d >= 1000
    hidx = idx[hit]
    r["hit_devs"] = len(set(A.dev[hidx]))
    # self-published only
    s = A.self[idx]
    ds = d[s]
    r["sp_games"] = int(s.sum())
    for L in (300, 1000, 3000):
        k = int((ds >= L).sum())
        p, lo, hi = wilson(k, len(ds))
        r[f"sp_hits{L}"], r[f"sp_rate{L}"], r[f"sp_lo{L}"] = k, p, lo
    r["sp_hi1000"] = wilson(r["sp_hits1000"], len(ds))[2]
    r["sp_hit_devs"] = len(set(A.dev[idx[s & hit]]))
    # years
    for y in (2025, 2026):
        yy = A.year[idx] == y
        n = int(yy.sum())
        k = int((d[yy] >= 1000).sum())
        r[f"n{y}"], r[f"hits{y}"] = n, k
        r[f"rate{y}"] = k / n if n else 0.0
        r[f"lift{y}"] = (k / n) / A.base[y] if n else 0.0
        r[f"hits300_{y}"] = int((d[yy] >= 300).sum())
    r["fading"] = r["n2025"] > 0 and r["n2026"] > 0 and r["rate2026"] < 0.5 * r["rate2025"]
    qs = np.bincount(A.q[idx], minlength=8)
    qh = np.bincount(A.q[idx[hit]], minlength=8)
    r["per_quarter"] = " ".join(str(x) for x in qs)
    r["hits_per_quarter"] = " ".join(str(x) for x in qh)
    tot = d.sum()
    r["top_share"] = float(d.max() / tot) if tot else 0.0
    r["top_game"] = A.g[idx[d.argmax()]].name if len(idx) else ""
    r["one_game"] = r["top_share"] > 0.5
    r["hit_median_d30"] = float(np.median(d[hit])) if hit.any() else 0.0
    r["hit_median_price"] = float(np.median(A.price[hidx])) if hit.any() else 0.0
    r["hit_pub_share"] = float((~A.self[hidx]).mean()) if hit.any() else 0.0
    r["hit_multi_share"] = float(A.multi[hidx].mean()) if hit.any() else 0.0
    r["player_tag"] = any(f in EVALUATIVE for f in seg)
    r["qualifies"] = r["hits1000"] >= 5 and r["hit_devs"] >= 5
    r["sp_qualifies"] = r["sp_hits1000"] >= 5 and r["sp_hit_devs"] >= 5
    r["kind"] = any(f not in FLAGS and f not in GENERIC and f not in EVALUATIVE for f in seg)
    return r


def build(A, rank_rows=None, min_tag=150, min_pair=100, min_triple=80, top_pairs=40, sub_rank=None):
    """Candidate segments. Triples come from the top_pairs best pairs ranked on sub_rank games."""
    counts = A.F.sum(0)
    tag_ok = [A.names[i] for i in range(len(A.names)) if counts[i] >= min_tag]
    segs = [(t,) for t in tag_ok]
    pair_ok = [i for i in range(len(A.names)) if counts[i] >= min_pair]
    Fi = A.F[:, pair_ok].astype(np.int32)
    inter = Fi.T @ Fi
    pairs = []
    for a, b in combinations(range(len(pair_ok)), 2):
        if inter[a, b] >= min_pair:
            pairs.append(tuple(sorted((A.names[pair_ok[a]], A.names[pair_ok[b]]))))
    # pick the 40 best pairs by the ranking rule (on sub_rank games if given)
    prow = [stats(A, p, sub_rank) for p in pairs]
    q = [r for r in prow if r["qualifies"]]
    q.sort(key=lambda r: -r["lo1000"])
    best = [tuple(r["segment"].split(" + ")) for r in q[:top_pairs]]
    triples = set()
    for p in best:
        m = A.mask(p)
        c = A.F[m].sum(0)
        for i in np.nonzero(c >= min_triple)[0]:
            t = A.names[i]
            if t in p:
                continue
            triples.add(tuple(sorted(p + (t,))))
    return segs, pairs, sorted(triples), best


COLS = ["segment", "size", "games", "hits300", "rate300", "lo300", "hi300", "hits1000", "rate1000",
        "lo1000", "hi1000", "hits3000", "rate3000", "lo3000", "hi3000", "hit_devs",
        "sp_games", "sp_hits300", "sp_rate300", "sp_hits1000", "sp_rate1000", "sp_lo1000", "sp_hi1000",
        "sp_hits3000", "sp_rate3000", "sp_hit_devs",
        "n2025", "hits2025", "rate2025", "lift2025", "n2026", "hits2026", "rate2026", "lift2026",
        "fading", "per_quarter", "hits_per_quarter", "top_share", "top_game", "one_game",
        "hit_median_d30", "hit_median_price", "hit_pub_share", "hit_multi_share", "player_tag", "kind",
        "qualifies", "sp_qualifies"]


def main():
    utf8()
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default=DB_DEFAULT)
    ap.add_argument("--out", default=OUT_DEFAULT)
    a = ap.parse_args()
    games = load(a.db)
    A = Arrays(games)
    segs, pairs, triples, best = build(A)
    print(f"games {A.n}; tags {len(segs)}, pairs {len(pairs)}, triples {len(triples)}")
    rows = [stats(A, s) for s in segs + pairs + [tuple(t) for t in triples]]
    write_csv(os.path.join(a.out, "segments_all.csv"), COLS, [[r[c] for c in COLS] for r in rows])
    top = sorted([r for r in rows if r["qualifies"]], key=lambda r: -r["lo1000"])[:40]
    write_csv(os.path.join(a.out, "ranking_all_top40.csv"), COLS, [[r[c] for c in COLS] for r in top])
    sp = sorted([r for r in rows if r["sp_qualifies"]], key=lambda r: -r["sp_lo1000"])[:40]
    write_csv(os.path.join(a.out, "ranking_selfpub_top40.csv"), COLS, [[r[c] for c in COLS] for r in sp])
    tags300 = [r for r in rows if r["size"] == 1 and r["games"] >= 300 and not r["segment"].startswith("[")]
    bot = sorted(tags300, key=lambda r: (r["hi1000"], r["rate300"]))[:15]
    write_csv(os.path.join(a.out, "bottom15_tags.csv"), COLS, [[r[c] for c in COLS] for r in bot])
    print("qualifying all:", sum(r["qualifies"] for r in rows), " self-pub:", sum(r["sp_qualifies"] for r in rows))
    print("base 1000-rate 2025 %.4f 2026 %.4f" % (A.base[2025], A.base[2026]))
    print("40 best pairs:", "; ".join(" + ".join(p) for p in best))


if __name__ == "__main__":
    main()
