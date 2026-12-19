"""Step 10: what decides inside a kind (the 8 kinds picked as D-K).

Usage: python inside.py [--db PATH] [--out DIR] [--samples N]
Per kind: hits (1,000+) against the other games of the kind: publisher, demo, Chinese, price,
Early Access, number of languages. From the review sample: median hours at review in hits (median
per game, then across games); share of recommending / not-recommending reviews naming each word
family (English and Simplified Chinese, substring match, families fixed below).
Writes inside_flags.csv, inside_words.csv and word_samples.txt (15 random matches per family and
language, 30 per family, for reading by hand).
"""
import argparse
import collections
import csv
import os
import random
import re

import numpy as np

from common import load, connect, utf8, write_csv, OUT_DEFAULT, DB_DEFAULT, POP_WHERE

FAMILIES = {
    "price / worth it": (r"\bprice\b|\bworth\b|\bcheap\b|expensive|\bmoney\b|refund|\$\d", r"价格|值得|不值|贵|便宜|退款|性价比|原价|打折"),
    "short / length": (r"\bshort\b|\blength\b|hours? of (?:content|gameplay)|finished (?:it )?in", r"太短|时长|流程短|很短|几个小时|一小时|通关"),
    "bugs / performance": (r"\bbugs?\b|\bbuggy\b|crash|glitch|\blag\b|laggy|\bfps\b|performance|optimi[sz]", r"bug|BUG|崩溃|闪退|卡顿|优化|掉帧|卡死"),
    "friends / co-op": (r"\bfriends?\b|co-?op\b|multiplayer|together", r"朋友|好友|联机|一起玩|开黑|室友"),
    "story / acting": (r"\bstory\b|\bplot\b|\bending|\bacting\b|\bactors?\b|actress", r"剧情|结局|演技|演员|女主|男主|编剧"),
    "fun / satisfying": (r"\bfun\b|addict|relax|satisf|\bchill\b", r"好玩|上头|解压|放松|爽|有趣|治愈"),
    "repetitive / grind": (r"\bgrind|repetit|\bboring\b|tedious|same thing", r"重复|无聊|枯燥|肝|单调"),
    "more content / updates": (r"\bupdates?\b|more content|lack of content|needs? more|early access", r"更新|内容太少|内容少|期待|新内容"),
}


def kind_sets(games, out):
    picks = list(csv.DictReader(open(os.path.join(out, "picks_D_to_K.csv"), encoding="utf-8")))
    res = []
    for p in picks:
        seg = p["segment"].split(" + ")
        res.append((p["letter"], p["segment"], [g for g in games if all(t in g.tagset for t in seg)]))
    return res


def flag_rows(letter, seg, gs):
    hit = [g for g in gs if g.d30 >= 1000]
    non = [g for g in gs if g.d30 < 1000]
    def share(xs, f):
        return (sum(f(g) for g in xs), len(xs))
    row = [letter, seg, len(hit), len(non)]
    for name, f in [("publisher", lambda g: not g.selfpub), ("demo", lambda g: g.demo),
                    ("schinese", lambda g: g.schinese), ("early_access", lambda g: g.ea),
                    ("with_others", lambda g: g.multi)]:
        a, n = share(hit, f)
        b, m = share(non, f)
        row += [a, a / max(n, 1), b, b / max(m, 1)]
    row += [float(np.median([g.price for g in hit])) if hit else 0, float(np.median([g.price for g in non])),
            float(np.median([g.nlang for g in hit])) if hit else 0, float(np.median([g.nlang for g in non]))]
    return row


def main():
    utf8()
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default=DB_DEFAULT)
    ap.add_argument("--out", default=OUT_DEFAULT)
    ap.add_argument("--samples", type=int, default=30)
    a = ap.parse_args()
    games = load(a.db)
    byid = {g.appid: g for g in games}
    kinds = kind_sets(games, a.out)
    flags = [flag_rows(l, s, gs) for l, s, gs in kinds]
    allg = [g for _, _, gs in kinds for g in gs]
    uniq = list({g.appid: g for g in allg}.values())
    flags.append(flag_rows("ALL8", "union of the 8 kinds", uniq))
    flags.append(flag_rows("POP", "whole population", games))
    hdr = ["kind", "segment", "hits", "others"]
    for n in ("publisher", "demo", "schinese", "early_access", "with_others"):
        hdr += [f"hits_{n}", f"hits_{n}_share", f"others_{n}", f"others_{n}_share"]
    hdr += ["hits_median_price", "others_median_price", "hits_median_langs", "others_median_langs"]
    write_csv(os.path.join(a.out, "inside_flags.csv"), hdr, flags)
    for r in flags:
        print(f"{r[0]:4} hits {r[2]:3} vs {r[3]:5} | pub {r[5]*100:3.0f}% vs {r[7]*100:3.0f}% | demo {r[9]*100:3.0f}% vs "
              f"{r[11]*100:3.0f}% | zh {r[13]*100:3.0f}% vs {r[15]*100:3.0f}% | EA {r[17]*100:3.0f}% vs {r[19]*100:3.0f}% | "
              f"price {r[24]} vs {r[25]} | langs {r[26]} vs {r[27]}")

    # reviews
    con = connect(a.db)
    ids = {g.appid for g in uniq}
    revs = collections.defaultdict(list)
    q = ("SELECT appid, language, voted_up, playtime_at_review_hours, review_text FROM reviews "
         "WHERE language IN ('english','schinese')")
    for appid, lang, up, hrs, txt in con.execute(q):
        if appid in ids:
            revs[appid].append((lang, up, hrs, txt or ""))
    words, samples = [], collections.defaultdict(list)
    rx = {f: (re.compile(e, re.I), re.compile(z)) for f, (e, z) in FAMILIES.items()}
    print("\nreview coverage and hours (hits = 1,000+):")
    for letter, seg, gs in kinds + [("ALL8", "union", uniq)]:
        hit = [g for g in gs if g.d30 >= 1000]
        cov_h = [g for g in hit if revs.get(g.appid)]
        cov_n = [g for g in gs if g.d30 < 1000 and revs.get(g.appid)]
        hours = [np.median([r[2] for r in revs[g.appid] if r[2] is not None]) for g in cov_h]
        hours_n = [np.median([r[2] for r in revs[g.appid] if r[2] is not None]) for g in cov_n]
        print(f"  {letter}: hits with reviews {len(cov_h)}/{len(hit)}, others with reviews {len(cov_n)}; "
              f"median hours at review: hits {np.median(hours) if hours else float('nan'):.1f}, "
              f"others {np.median(hours_n) if hours_n else float('nan'):.1f}")
        for grp, gl in (("hits", cov_h), ("others", cov_n)):
            for lang in ("english", "schinese"):
                for up in (1, 0):
                    rs = [r for g in gl for r in revs[g.appid] if r[0] == lang and r[1] == up]
                    if not rs:
                        continue
                    row = [letter, grp, lang, "recommend" if up else "not recommend", len(rs),
                           len(gl), float(np.median(hours) if grp == "hits" and hours else
                                          (np.median(hours_n) if hours_n else 0))]
                    for f, (re_en, re_zh) in rx.items():
                        r_ = re_en if lang == "english" else re_zh
                        k = 0
                        for x in rs:
                            m = r_.search(x[3])
                            if m:
                                k += 1
                                if letter == "ALL8":
                                    s = max(0, m.start() - 70)
                                    samples[(f, lang)].append(('+' if up else '-') + ' ' + x[3][s:m.end() + 70].replace("\n", " "))
                        row += [k, k / len(rs)]
                    words.append(row)
    hdr = ["kind", "group", "language", "vote", "reviews", "games", "median_hours"]
    for f in FAMILIES:
        hdr += [f"{f} n", f"{f} share"]
    write_csv(os.path.join(a.out, "inside_words.csv"), hdr, words)
    rnd = random.Random(20261219)
    with open(os.path.join(a.out, "word_samples.txt"), "w", encoding="utf-8") as fh:
        for (f, lang), xs in sorted(samples.items()):
            pick = rnd.sample(xs, min(a.samples // 2, len(xs)))
            fh.write(f"\n##### {f} | {lang} | {len(xs)} matches (+ recommend, - not)\n")
            for i, s in enumerate(pick):
                fh.write(f"{i+1:2}. {s}\n")
    print("\nALL8 word families (share of reviews naming it):")
    for r in words:
        if r[0] == "ALL8":
            print(" ", r[1], r[2], r[3], r[4], "|", " ".join(f"{f.split(' ')[0]}={r[7+2*i+1]*100:.0f}%" for i, f in enumerate(FAMILIES)))


if __name__ == "__main__":
    main()
