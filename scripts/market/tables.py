"""Builds the markdown tables of RESULT.md from the CSVs (so no number is copied by hand).

Usage: python tables.py TEMPLATE.md [--out DIR]
Replaces {{name}} markers in the template with tables and writes DIR/RESULT.md.
Markers: rank_all, rank_sp, bottom15, picks, concepts, nearest, model_eval, inside_flags,
inside_words, abc_segments, top_traps.
"""
import argparse
import csv
import os
import re

from common import OUT_DEFAULT, wilson

PCT = lambda x: f"{float(x)*100:.1f}%"


def rows(out, name):
    return list(csv.DictReader(open(os.path.join(out, name), encoding="utf-8")))


def md(header, body):
    s = "| " + " | ".join(header) + " |\n|" + "|".join("---" for _ in header) + "|\n"
    for r in body:
        s += "| " + " | ".join(str(x) for x in r) + " |\n"
    return s


def flags(r):
    f = []
    if r["fading"] == "True":
        f.append("fading")
    if r["one_game"] == "True":
        f.append("one game")
    if r["player_tag"] == "True":
        f.append("player tag")
    return ", ".join(f) or "-"


def rank_table(rs, sp=False):
    body = []
    for i, r in enumerate(rs, 1):
        a = f"{r['hits1000']}/{r['games']} = {PCT(r['rate1000'])} ({PCT(r['lo1000'])}-{PCT(r['hi1000'])})"
        b = f"{r['sp_hits1000']}/{r['sp_games']} = {PCT(r['sp_rate1000'])} ({PCT(r['sp_lo1000'])}-{PCT(r['sp_hi1000'])})"
        body.append([i, r["segment"], r["hits300"], b if sp else a, a if sp else b, r["hits3000"],
                     f"{r['hits2025']}/{r['n2025']}", f"{r['hits2026']}/{r['n2026']}", r["hit_devs"],
                     r["per_quarter"], f"{r['top_game'][:22]} {float(r['top_share'])*100:.0f}%", flags(r)])
    h = ["#", "segment", "hits 300", "self-published: hits 1,000 / games (interval)" if sp else
         "hits 1,000 / games (interval)", "all games: hits 1,000" if sp else "self-published only: hits 1,000",
         "hits 3,000", "2025 hits/games", "2026 hits/games", "devs of hits", "releases per quarter 25Q1..26Q4",
         "biggest game, its share", "flags"]
    return md(h, body)


def build(out):
    T = {}
    seg = {r["segment"]: r for r in rows(out, "segments_all.csv")}
    T["rank_all"] = rank_table(rows(out, "ranking_all_top40.csv"))
    T["rank_sp"] = rank_table(rows(out, "ranking_selfpub_top40.csv"), sp=True)
    b = rows(out, "bottom15_tags.csv")
    T["bottom15"] = md(["tag", "games", "hits 300", "hits 1,000 (interval)", "self-pub hits 1,000/games",
                        "2025", "2026", "releases per quarter"],
                       [[r["segment"], r["games"], r["hits300"],
                         f"{r['hits1000']} = {PCT(r['rate1000'])} ({PCT(r['lo1000'])}-{PCT(r['hi1000'])})",
                         f"{r['sp_hits1000']}/{r['sp_games']}", f"{r['hits2025']}/{r['n2025']}",
                         f"{r['hits2026']}/{r['n2026']}", r["per_quarter"]] for r in b])
    p = rows(out, "picks_D_to_K.csv")
    T["picks"] = md(["kind", "segment", "games", "hits 1,000 (interval)", "self-pub hits/games", "2025", "2026",
                     "releases per quarter", "flags"],
                    [[r["letter"], r["segment"], r["games"],
                      f"{r['hits1000']} = {PCT(r['rate1000'])} (from {PCT(r['lo1000'])})",
                      f"{r['sp_hits1000']}/{r['sp_games']}", f"{seg[r['segment']]['hits2025']}/{seg[r['segment']]['n2025']}",
                      f"{seg[r['segment']]['hits2026']}/{seg[r['segment']]['n2026']}", seg[r["segment"]]["per_quarter"],
                      flags(seg[r["segment"]])] for r in p])
    c = rows(out, "concept_scores.csv")
    body = []
    for r in c:
        f = lambda L: f"{r['nn_hits'+L]}/{r['nn_games']} = {PCT(r['nn_rate'+L])} ({PCT(r['nn_lo'+L])}-{PCT(r['nn_hi'+L])})"
        body.append([r["id"], r["publishing"], r["play"], f("300"), f("1000"), f("3000"),
                     f"{PCT(r['nn_rate1000_N200'])} / {PCT(r['nn_rate1000_N800'])}",
                     f"{float(r['model_p1000'])*100:.1f}%", f"{float(r['model_p3000'])*100:.2f}%",
                     f"{r['nn2026_hits1000']}/{r['nn2026_games']} = {int(r['nn2026_hits1000'])/int(r['nn2026_games'])*100:.1f}%",
                     f"{float(r['sim_min']):.2f}-{float(r['sim_max']):.2f}"])
    T["concepts"] = md(["concept", "publishing", "play", "300+ among 400 nearest", "1,000+ among 400 nearest",
                        "3,000+ among 400 nearest", "1,000+ with N=200 / N=800", "model 1,000+ (Chinese off)",
                        "model 3,000+ (Chinese off)", "1,000+ among 2026 releases only", "similarity of the 400"], body)
    n = rows(out, "concept_nearest15.csv")
    s = ""
    for cid in sorted({r["id"] for r in n}):
        for pub in ("self-published", "publisher"):
            xs = [r for r in n if r["id"] == cid and r["publishing"] == pub]
            s += f"- **{cid}, {pub}:** " + "; ".join(
                f"{r['name'][:34]} ({r['release'][:7]}, ${float(r['price']):.2f}, {r['d30']})" for r in xs) + "\n"
    T["nearest"] = s
    m = rows(out, "model_eval.csv")
    body = []
    for L in ("300", "1000", "3000"):
        xs = [r for r in m if r["level"] == L]
        body.append([L] + [f"{float(r['predicted'])*100:.1f} / {float(r['real'])*100:.1f} ({r['hits']})" for r in xs])
    T["model_eval"] = md(["level"] + [f"tenth {i}" for i in range(1, 11)], body)
    fl = rows(out, "inside_flags.csv")
    body = []
    for r in fl:
        g = lambda k: f"{float(r['hits_'+k+'_share'])*100:.0f}% vs {float(r['others_'+k+'_share'])*100:.0f}%"
        body.append([r["kind"], r["segment"], f"{r['hits']} / {r['others']}", g("publisher"), g("demo"), g("schinese"),
                     g("early_access"), g("with_others"), f"${float(r['hits_median_price']):.2f} vs ${float(r['others_median_price']):.2f}",
                     f"{float(r['hits_median_langs']):.0f} vs {float(r['others_median_langs']):.0f}"])
    T["inside_flags"] = md(["kind", "segment", "hits / others", "has a publisher", "demo", "Simplified Chinese",
                            "Early Access", "playable with others", "median price", "median languages"], body)
    w = rows(out, "inside_words.csv")
    fams = [k[:-2] for k in w[0].keys() if k.endswith(" n")]
    body = []
    for r in w:
        if r["kind"] != "ALL8":
            continue
        body.append([r["group"], r["language"], r["vote"], r["reviews"]] +
                    [f"{float(r[f+' share'])*100:.0f}% ({r[f+' n']})" for f in fams])
    T["inside_words"] = md(["games", "language", "vote", "reviews"] + fams, body)
    names = ["Action Roguelike", "Roguelite", "Puzzle", "Match 3", "Side Scroller", "2D", "Puzzle + Roguelite",
             "2D + Action Roguelike", "Action Roguelike + [solo]", "Action Roguelike + [self-published]",
             "Roguelite + [self-published]", "Souls-like", "Dark Fantasy", "Physics", "Physics + Roguelite",
             "Arcade + Roguelite", "Bullet Heaven", "Roguelike Deckbuilder", "Match 3 + Puzzle", "[solo]",
             "[with others]", "[self-published]", "[publisher]"]
    body = []
    for nm in names:
        r = seg.get(nm) or seg.get(" + ".join(sorted(nm.split(" + "))))
        if not r:
            continue
        body.append([nm, r["games"], r["hits300"],
                     f"{r['hits1000']} = {PCT(r['rate1000'])} ({PCT(r['lo1000'])}-{PCT(r['hi1000'])})", r["hits3000"],
                     f"{r['sp_hits1000']}/{r['sp_games']} = {PCT(r['sp_rate1000'])}",
                     f"{r['hits2025']}/{r['n2025']}", f"{r['hits2026']}/{r['n2026']}", r["per_quarter"],
                     f"{r['top_game'][:20]} {float(r['top_share'])*100:.0f}%"])
    T["abc_segments"] = md(["segment", "games", "hits 300", "hits 1,000 (interval)", "hits 3,000",
                            "self-published hits 1,000", "2025", "2026", "releases per quarter", "biggest game"], body)
    return T


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("template")
    ap.add_argument("--out", default=OUT_DEFAULT)
    a = ap.parse_args()
    T = build(a.out)
    s = open(a.template, encoding="utf-8").read()
    s = re.sub(r"\{\{(\w+)\}\}", lambda m: T[m.group(1)], s)
    open(os.path.join(a.out, "RESULT.md"), "w", encoding="utf-8").write(s)
    print("wrote", os.path.join(a.out, "RESULT.md"))


if __name__ == "__main__":
    main()
