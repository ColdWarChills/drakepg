"""Step 8: score a game concept against the 2025-2026 Steam population ($4.99-$19.99).

Usage:
  python odds.py --tags "Roguelite,Action Roguelike,2D" --solo --selfpub --price 9.99 [--demo] [--chinese]
  python odds.py --evaluate          # train on 2025, test on 2026; writes model_eval.csv
Options: --n 400 (nearest games), --show 15, --db PATH, --out DIR, --ea

(a) Nearest games: similarity = IDF-weighted Jaccard over the concept's tags plus one pseudo-tag
    "[solo]" or "[with others]" (sum of idf over shared tags / sum of idf over all tags of either;
    idf = ln(N / games with the tag)). Neighbours are taken only among self-published games
    (--selfpub) or games with a publisher (--publisher). N = 400 (sensitivity at 200 and 800 shown).
(b) Regularised (L2) logistic regression on tags (30+ games), flags (with others, self-published,
    price band, demo, Simplified Chinese, Early Access), the number of tags (a control for player
    tagging; concepts are scored at 20, what a developer can set at launch) and a 2026 dummy
    (concepts are scored as 2026 releases). Lambda by 5-fold cross-validation on log loss.
"""
import argparse
import math
import os
import sys

import numpy as np

from common import (load, wilson, auc, write_csv, utf8, OUT_DEFAULT, DB_DEFAULT, LEVELS, price_band)

BANDS = ["$4.99-9.99", "$10-14.99", "$15-19.99"]
LAMBDAS = [1.0, 3.0, 10.0, 30.0, 100.0]


# ---------------------------------------------------------------- nearest games
def idf_table(games):
    df = {}
    for g in games:
        for t in g.tagset:
            df[t] = df.get(t, 0) + 1
    n = len(games)
    idf = {t: math.log(n / c) for t, c in df.items()}
    idf["[solo]"] = math.log(n / sum(not g.multi for g in games))
    idf["[with others]"] = math.log(n / sum(g.multi for g in games))
    return idf


def knn(games, tags, multi, selfpub, n=400, idf=None):
    idf = idf or idf_table(games)
    q = set(tags) | {"[with others]" if multi else "[solo]"}
    w = lambda s: sum(idf.get(t, math.log(len(games))) for t in s)
    out = []
    for g in games:
        if g.selfpub != selfpub:
            continue
        f = g.tagset | {"[with others]" if g.multi else "[solo]"}
        inter = q & f
        if not inter:
            continue
        s = w(inter) / w(q | f)
        out.append((s, g))
    out.sort(key=lambda x: (-x[0], x[1].appid))
    return out[:n]


def knn_rates(nb):
    r = {}
    for L in LEVELS:
        k = sum(g.d30 >= L for _, g in nb)
        r[L] = (k, len(nb)) + wilson(k, len(nb))
    return r


# ---------------------------------------------------------------- logistic model
class Design:
    def __init__(self, games, min_count=30):
        cnt = {}
        for g in games:
            for t in g.tagset:
                cnt[t] = cnt.get(t, 0) + 1
        self.tags = sorted(t for t, c in cnt.items() if c >= min_count)
        self.flags = ["with_others", "self_published", "band_10_14", "band_15_19", "demo", "schinese",
                      "early_access", "n_tags_lt20", "release_2026"]
        self.cols = self.tags + self.flags
        self.ti = {t: i for i, t in enumerate(self.tags)}

    def row(self, tagset, multi, selfpub, price, demo, schinese, ea, ntags, y2026):
        x = np.zeros(len(self.cols))
        for t in tagset:
            if t in self.ti:
                x[self.ti[t]] = 1
        b = price_band(price)
        k = len(self.tags)
        x[k:] = [multi, selfpub, b == "$10-14.99", b == "$15-19.99", demo, schinese, ea, ntags < 20,
                 y2026]
        return x

    def matrix(self, games):
        return np.array([self.row(g.tagset, g.multi, g.selfpub, g.price, g.demo, g.schinese, g.ea,
                                  len(g.tags), g.year == 2026) for g in games])


def fit_logit(X, y, lam, iters=30):
    n, p = X.shape
    Xb = np.hstack([np.ones((n, 1)), X])
    w = np.zeros(p + 1)
    w[0] = math.log(max(y.mean(), 1e-4) / (1 - max(y.mean(), 1e-4)))
    R = np.eye(p + 1) * lam
    R[0, 0] = 0
    for _ in range(iters):
        z = Xb @ w
        mu = 1 / (1 + np.exp(-z))
        g = Xb.T @ (mu - y) + R @ w
        W = mu * (1 - mu)
        H = (Xb * W[:, None]).T @ Xb + R
        step = np.linalg.solve(H, g)
        w -= step
        if np.abs(step).max() < 1e-6:
            break
    return w


def predict(w, X):
    return 1 / (1 + np.exp(-(w[0] + X @ w[1:])))


def logloss(y, p):
    p = np.clip(p, 1e-9, 1 - 1e-9)
    return float(-(y * np.log(p) + (1 - y) * np.log(1 - p)).mean())


def choose_lambda(X, y, seed=20261219):
    rng = np.random.default_rng(seed)
    fold = rng.integers(0, 5, len(y))
    best = None
    for lam in LAMBDAS:
        ll = 0
        for f in range(5):
            tr, te = fold != f, fold == f
            w = fit_logit(X[tr], y[tr], lam)
            ll += logloss(y[te], predict(w, X[te])) * te.sum()
        ll /= len(y)
        if best is None or ll < best[1]:
            best = (lam, ll)
    return best[0]


def evaluate(games, out):
    g25 = [g for g in games if g.year == 2025]
    g26 = [g for g in games if g.year == 2026]
    D = Design(g25)
    X25, X26 = D.matrix(g25), D.matrix(g26)
    rows = []
    print("Model: train 2025 (%d games), test 2026 (%d games)" % (len(g25), len(g26)))
    for L in LEVELS:
        y25 = np.array([g.d30 >= L for g in g25], float)
        y26 = np.array([g.d30 >= L for g in g26], float)
        lam = choose_lambda(X25, y25)
        w = fit_logit(X25, y25, lam)
        p = predict(w, X26)
        a = auc(y26, p)
        base = y25.mean()
        ll_m, ll_b = logloss(y26, p), logloss(y26, np.full(len(y26), base))
        # tags-only and flags-only and n_tags-only views
        k = len(D.tags)
        wt = fit_logit(X25[:, :k], y25, lam)
        a_t = auc(y26, predict(wt, X26[:, :k]))
        nt = X26[:, D.cols.index("n_tags_lt20")]
        a_n = auc(y26, -nt)
        wf = fit_logit(X25[:, k:], y25, lam)
        a_f = auc(y26, predict(wf, X26[:, k:]))
        # no n_tags control, no Chinese (both partly measured after launch)
        keep = [i for i, c in enumerate(D.cols) if c not in ("n_tags_lt20", "schinese")]
        wc = fit_logit(X25[:, keep], y25, lam)
        a_c = auc(y26, predict(wc, X26[:, keep]))
        lk = [D.cols.index(c) for c in ("with_others", "self_published", "band_10_14", "band_15_19", "early_access")]
        wl = fit_logit(X25[:, lk], y25, lam)
        a_l = auc(y26, predict(wl, X26[:, lk]))
        lt = list(range(k)) + lk
        wlt = fit_logit(X25[:, lt], y25, lam)
        a_lt = auc(y26, predict(wlt, X26[:, lt]))
        print(f"  level {L}: launch flags only (publisher, price, play mode, EA) {a_l:.3f} | tags + launch flags {a_lt:.3f}")
        print(f"  level {L}: lambda {lam}, AUC full {a:.3f} | tags only {a_t:.3f} | flags only {a_f:.3f} | "
              f"tag count alone {a_n:.3f} | without tag count and Chinese {a_c:.3f}; "
              f"log loss model {ll_m:.4f} vs 2025 base rate {ll_b:.4f}")
        # deciles of predicted probability
        order = np.argsort(p)
        dec = np.array_split(order, 10)
        scale = y26.mean() / p.mean()
        for i, idx in enumerate(dec):
            rows.append([L, i + 1, len(idx), float(p[idx].mean()), float(p[idx].mean() * scale),
                         int(y26[idx].sum()), float(y26[idx].mean())])
        print("    tenth: predicted / rescaled / real (hits of games)")
        print("    " + "  ".join(f"{r[3]*100:.1f}/{r[4]*100:.1f}/{r[6]*100:.1f}({r[5]}/{r[2]})" for r in rows[-10:]))
    write_csv(os.path.join(out, "model_eval.csv"),
              ["level", "tenth", "games", "predicted", "predicted_rescaled", "hits", "real"], rows)


_MODEL_CACHE = {}


def model(games, L):
    if L not in _MODEL_CACHE:
        D = Design(games)
        X = D.matrix(games)
        y = np.array([g.d30 >= L for g in games], float)
        lam = choose_lambda(X, y)
        _MODEL_CACHE[L] = (D, fit_logit(X, y, lam), lam)
    return _MODEL_CACHE[L]


def model_prob(games, L, tags, multi, selfpub, price, demo, schinese, ea):
    D, w, lam = model(games, L)
    x = D.row(set(tags), multi, selfpub, price, demo, schinese, ea, 20, True)
    p = float(predict(w, x[None, :])[0])
    unknown = [t for t in tags if t not in D.ti]
    return p, unknown


def score(games, tags, multi, selfpub, price, demo=False, schinese=False, ea=False, n=400, idf=None):
    nb = knn(games, tags, multi, selfpub, n, idf)
    res = {"nb": nb, "knn": knn_rates(nb)}
    res["sens"] = {m: knn_rates(nb[:m]) if m <= n else knn_rates(knn(games, tags, multi, selfpub, m, idf))
                   for m in (200, 800)}
    res["model"] = {}
    for L in LEVELS:
        res["model"][L] = model_prob(games, L, tags, multi, selfpub, price, demo, schinese, ea)
    res["sim_range"] = (nb[0][0], nb[-1][0]) if nb else (0, 0)
    return res


def fmt_rate(r):
    k, n, p, lo, hi = r
    return f"{k}/{n} = {p*100:.1f}% ({lo*100:.1f}-{hi*100:.1f})"


def main():
    utf8()
    ap = argparse.ArgumentParser()
    ap.add_argument("--tags", default="")
    m = ap.add_mutually_exclusive_group()
    m.add_argument("--solo", action="store_true")
    m.add_argument("--multi", action="store_true")
    p = ap.add_mutually_exclusive_group()
    p.add_argument("--selfpub", action="store_true")
    p.add_argument("--publisher", action="store_true")
    ap.add_argument("--price", type=float, default=9.99)
    ap.add_argument("--demo", action="store_true")
    ap.add_argument("--chinese", action="store_true")
    ap.add_argument("--ea", action="store_true")
    ap.add_argument("--n", type=int, default=400)
    ap.add_argument("--show", type=int, default=15)
    ap.add_argument("--evaluate", action="store_true")
    ap.add_argument("--coefs", action="store_true", help="write model_coefficients.csv (all games, 3 levels)")
    ap.add_argument("--db", default=DB_DEFAULT)
    ap.add_argument("--out", default=OUT_DEFAULT)
    a = ap.parse_args()
    games = load(a.db)
    if a.evaluate:
        evaluate(games, a.out)
        return
    if a.coefs:
        rows = []
        for L in LEVELS:
            D, w, lam = model(games, L)
            for c, v in zip(D.cols, w[1:]):
                rows.append([L, lam, c, float(v), float(math.exp(v))])
            rows.append([L, lam, "(intercept)", float(w[0]), float(math.exp(w[0]))])
        write_csv(os.path.join(a.out, "model_coefficients.csv"), ["level", "lambda", "feature", "coef", "odds_x"], rows)
        r1 = sorted([r for r in rows if r[0] == 1000 and r[2] != "(intercept)"], key=lambda r: -r[3])
        print("level 1000 strongest up:", [(r[2], round(r[4], 2)) for r in r1[:20]])
        print("level 1000 strongest down:", [(r[2], round(r[4], 2)) for r in r1[-15:]])
        print("flags:", [(r[2], round(r[4], 2)) for r in r1 if r[2] in ("with_others", "self_published", "band_10_14", "band_15_19", "demo", "schinese", "early_access", "n_tags_lt20", "release_2026")])
        return
    tags = [t.strip() for t in a.tags.split(",") if t.strip()]
    if not tags:
        sys.exit("give --tags")
    r = score(games, tags, a.multi, not a.publisher, a.price, a.demo, a.chinese, a.ea, a.n)
    print(f"Concept: {', '.join(tags)} | {'with others' if a.multi else 'solo'} | "
          f"{'publisher' if a.publisher else 'self-published'} | ${a.price} | demo {a.demo} | Chinese {a.chinese}")
    print(f"(a) {a.n} nearest games (similarity {r['sim_range'][1]:.2f}-{r['sim_range'][0]:.2f}):")
    for L in LEVELS:
        print(f"    {L:>5} first-month reviews: {fmt_rate(r['knn'][L])}   "
              f"[N=200: {r['sens'][200][L][2]*100:.1f}%, N=800: {r['sens'][800][L][2]*100:.1f}%]")
    print("(b) model probability (scored as a 2026 release with 20 tags):")
    for L in LEVELS:
        pr, unk = r["model"][L]
        print(f"    {L:>5}: {pr*100:.2f}%")
    if r["model"][1000][1]:
        print("    tags the model does not know (under 30 games):", r["model"][1000][1])
    print(f"Nearest {a.show}:")
    for s, g in r["nb"][:a.show]:
        print(f"    {s:.2f}  {g.name[:40]:40} {g.date} ${g.price} d30={g.d30:>6} demo={int(g.demo)} "
              f"zh={int(g.schinese)}  {', '.join(g.tags[:8])}")


if __name__ == "__main__":
    main()
