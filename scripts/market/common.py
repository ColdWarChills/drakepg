"""Shared loader and statistics for the market study (read-only on game_intel.db).

Definitions (fixed before looking at any segment result, 2026-12-19):
  Population  : small_hits_population, is_pre2025_ea_grad = 0,
                first_release_date 2025-01-01 .. 2026-11-17 (every game has had 30 days).
  Success     : reviews_d30 >= 300 / 1,000 / 3,000. reviews_d30 is null exactly when
                reviews_today < 100 (checked: 22,406 nulls, all under 100; 3,965 filled, all 100+),
                so null = miss at every level.
  Flags       : pseudo-tags in square brackets so they pair like tags:
                [with others]  any supported_player category other than 2 (single-player)
                               OR a tag in MULTI_TAGS
                [solo]         the rest
                [self-published] publisher list empty, or developer and publisher name sets overlap
                               (names trimmed, lower-cased, ", LLC"-style suffixes re-joined)
                [publisher]    the rest
  Other flags : price band (4.99-9.99 / 10-14.99 / 15-19.99), demo (api OR store page),
                Simplified Chinese in languages_api, Early Access (is_early_access OR has_ea_tag).
"""
import json
import math
import os
import re
import sqlite3
import sys

import numpy as np

DB_DEFAULT = r"C:\Users\Epic\Desktop\DataScrapeGames\game_intel.db"
OUT_DEFAULT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "research",
                           "2026-12-19_best_odds")
OUT_DEFAULT = os.path.normpath(OUT_DEFAULT)

LEVELS = (300, 1000, 3000)
POP_WHERE = ("is_pre2025_ea_grad = 0 AND first_release_date >= '2025-01-01' "
             "AND first_release_date <= '2026-11-17'")

MULTI_CATS = {1, 9, 20, 24, 27, 36, 37, 38, 39, 47, 48, 49}
MULTI_TAGS = {"Multiplayer", "Co-op", "Online Co-Op", "Local Co-Op", "Local Multiplayer", "PvP",
              "Online PvP", "Massively Multiplayer", "Split Screen", "4 Player Local", "Co-op Campaign",
              "Team-Based", "Asynchronous Multiplayer", "Party Game", "eSports", "Competitive",
              "MMORPG", "PvE"}
# PvE alone does not mean multiplayer on Steam; it is kept out of MULTI_TAGS below.
MULTI_TAGS.discard("PvE")

# Judgement tags that players add after playing (not a kind of game). Kept out of concept tags,
# marked in rankings, and left out of the "developer-set tags" re-run of the hold-out test.
EVALUATIVE = {"Great Soundtrack", "Beautiful", "Masterpiece", "Addictive", "Classic", "Cult Classic",
              "Difficult", "Atmospheric", "Funny", "Emotional", "Replay Value", "Immersive", "Wholesome",
              "Lore-Rich", "Cinematic", "Short", "Fast-Paced", "Memes", "Tutorial", "Epic", "Relaxing",
              "Cute", "Dark Humor", "Sequel", "Psychological", "Surreal", "Underground"}

SUFFIXES = {"llc", "inc", "inc.", "ltd", "ltd.", "co.", "co", "corp", "corp.", "s.l.", "s.a.", "gmbh",
            "ltda", "ltda.", "sas", "s.r.l.", "srl", "oy", "ab", "pty ltd", "llc.", "limited",
            "co., ltd.", "co.,ltd.", "kft", "s.a.s.", "ug", "bv", "b.v.", "as", "aps", "sp. z o.o.",
            "inc", "plc"}


def wilson(k, n, z=1.96):
    if n == 0:
        return (0.0, 0.0, 1.0)
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return (p, max(0.0, c - h), min(1.0, c + h))


def name_set(s):
    if not s:
        return set()
    parts = [p.strip() for p in s.split(",")]
    out = []
    for p in parts:
        if not p:
            continue
        if out and p.lower().rstrip(".") in {x.rstrip(".") for x in SUFFIXES}:
            out[-1] = out[-1] + ", " + p
        else:
            out.append(p)
    return {re.sub(r"\s+", " ", x).strip().lower() for x in out if x.strip()}


def price_band(p):
    if p is None:
        return "?"
    if p < 10:
        return "$4.99-9.99"
    if p < 15:
        return "$10-14.99"
    return "$15-19.99"


class Game:
    __slots__ = ("appid", "name", "date", "year", "quarter", "price", "band", "rt", "d30", "tags",
                 "tagset", "devs", "pubs", "selfpub", "multi", "multi_tag", "multi_cat", "demo",
                 "schinese", "ea", "nlang", "desc", "pct", "dev_key", "hit")

    def lv(self, level):
        return self.d30 >= level


def connect(db=DB_DEFAULT):
    return sqlite3.connect(f"file:{db}?mode=ro", uri=True)


def load(db=DB_DEFAULT):
    con = connect(db)
    q = (f"SELECT appid, name, first_release_date, base_price_usd, reviews_today, reviews_d30, tags, "
         f"developers, publishers, is_early_access, has_ea_tag, has_demo_api, has_demo_store, "
         f"languages_api, categories_json, short_description, pct_positive "
         f"FROM small_hits_population WHERE {POP_WHERE}")
    games = []
    for r in con.execute(q):
        g = Game()
        (g.appid, g.name, g.date, g.price, g.rt, d30, tags, devs, pubs, ea1, ea2, dm1, dm2, langs, cj,
         g.desc, g.pct) = r
        g.d30 = d30 if d30 is not None else 0  # null only when reviews_today < 100
        g.year = int(g.date[:4])
        g.quarter = f"{g.date[:4]}Q{(int(g.date[5:7]) + 2) // 3}"
        g.band = price_band(g.price)
        g.tags = [t.strip() for t in (tags or "").split(",") if t.strip()]
        g.tagset = set(g.tags)
        g.devs = name_set(devs)
        g.pubs = name_set(pubs)
        g.selfpub = (not g.pubs) or bool(g.devs & g.pubs)
        g.dev_key = "|".join(sorted(g.devs)) or f"?{g.appid}"
        try:
            cats = set(json.loads(cj).get("supported_player_categoryids", [])) if cj else set()
        except Exception:
            cats = set()
        g.multi_cat = bool(cats & MULTI_CATS)
        g.multi_tag = bool(g.tagset & MULTI_TAGS)
        g.multi = g.multi_cat or g.multi_tag
        g.demo = bool(dm1) or bool(dm2)
        g.schinese = "Simplified Chinese" in (langs or "")
        g.nlang = len([x for x in (langs or "").split(",") if x.strip()])
        g.ea = bool(ea1) or bool(ea2)
        games.append(g)
    return games


def features(g):
    """Tags plus flag pseudo-tags, used for segments."""
    f = set(g.tagset)
    f.add("[with others]" if g.multi else "[solo]")
    f.add("[self-published]" if g.selfpub else "[publisher]")
    return f


def spearman(a, b):
    a = np.asarray(a, float)
    b = np.asarray(b, float)

    def rank(x):
        order = x.argsort(kind="mergesort")
        r = np.empty(len(x))
        r[order] = np.arange(len(x))
        # average ties
        vals, inv, counts = np.unique(x, return_inverse=True, return_counts=True)
        sums = np.zeros(len(vals))
        np.add.at(sums, inv, r)
        return (sums / counts)[inv]
    ra, rb = rank(a), rank(b)
    ra -= ra.mean()
    rb -= rb.mean()
    den = math.sqrt((ra * ra).sum() * (rb * rb).sum())
    return float((ra * rb).sum() / den) if den else float("nan")


def auc(y, s):
    y = np.asarray(y, bool)
    s = np.asarray(s, float)
    order = s.argsort(kind="mergesort")
    ranks = np.empty(len(s))
    ranks[order] = np.arange(1, len(s) + 1)
    vals, inv, counts = np.unique(s, return_inverse=True, return_counts=True)
    sums = np.zeros(len(vals))
    np.add.at(sums, inv, ranks)
    ranks = (sums / counts)[inv]
    npos = y.sum()
    nneg = len(y) - npos
    if npos == 0 or nneg == 0:
        return float("nan")
    return float((ranks[y].sum() - npos * (npos + 1) / 2) / (npos * nneg))


def write_csv(path, header, rows):
    import csv
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(header)
        for r in rows:
            w.writerow([("%.4f" % x) if isinstance(x, float) else x for x in r])


def utf8():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
