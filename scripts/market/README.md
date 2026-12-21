# Market odds scripts

Counts which kinds of paid Steam games ($4.99-$19.99, released 2025-01-01 to 2026-11-17) reach 300 / 1,000 / 3,000 reviews in their first 30 days. They read `C:\Users\Epic\Desktop\DataScrapeGames\game_intel.db` (read only, change it with `--db`) and write to `docs/research/2026-12-19_best_odds/` (change it with `--out`). They need plain Python 3 with numpy and nothing else. Set `PYTHONIOENCODING=utf-8` on Windows. The results and definitions are in that folder's `RESULT.md`.

Run order (each step reads what the one before wrote):

```
python segments.py        # tags, pairs, triples; both rankings; bottom 15      (~15 s)
python holdout.py         # rank on 2025, test on 2026                         (~1 min)
python odds.py --evaluate # model trained on 2025, tested on 2026              (~1.5 min)
python odds.py --coefs    # model weights on all games
python concepts.py --pick # kinds D-K by the fixed rule, prints their hits
python concepts.py --score# scores every concept in concepts.json              (~2.5 min)
python inside.py          # hits vs others inside the picked kinds; review words
python tables.py RESULT_template.md  # rebuilds RESULT.md from the template and the CSVs
```

## Scoring a concept: `odds.py`

```
python odds.py --tags "Action Roguelike,Roguelite,Puzzle,Match 3,2D,Fantasy" --solo --selfpub --price 9.99 [--demo] [--chinese] [--ea] [--n 400]
```

- `--solo` or `--multi`, `--selfpub` or `--publisher`, `--price`, `--demo`, `--chinese` describe the concept.
- **(a) Nearest games:** the 400 games most like the concept, taken only among self-published games (or only among games with a publisher). Likeness counts shared tags weighted by how rare each tag is (IDF-weighted Jaccard), plus a solo / with-others marker. The output gives hit rates with 95% intervals, the rate at N = 200 and N = 800 as a check, and the 15 nearest games.
- **(b) Model probability:** an L2 logistic regression on tags (30+ games), the flags, the number of tags and a 2026 marker, with the concept scored as a 2026 release with 20 tags. On 2026 games after training on 2025 it reached AUC 0.85 at 1,000, but it is too sure of its top tenth. Prefer (a).
- Copy tags exactly as Steam spells them. Tags with fewer than 30 games are listed as unknown to the model.
