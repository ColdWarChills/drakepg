import sqlite3, sys, json, datetime, statistics
c = sqlite3.connect(f'file:{sys.argv[1]}?mode=ro', uri=True)
rows = c.execute("""select name,steam_release_date,hist_raw_json,reviews_d30,reviews_today,publishers,developers,base_price_usd
 from small_hits_population where is_pre2025_ea_grad=0 and steam_release_date<='2026-11-17'""").fetchall()
pts = []; nohist = 0; mism = 0
for name, rel, hj, d30, today, pub, dev, price in rows:
    if not hj:
        nohist += 1
        pts.append((min(today or 0, 99), d30 or 0, 'lt100'))  # never reached 100 reviews: week1 < 100
        continue
    h = json.loads(hj)
    ro = h.get('rollups') or []
    if not ro: continue
    first = datetime.datetime.utcfromtimestamp(ro[0]['date']).date()
    reld = datetime.date.fromisoformat(rel)
    if abs((first - reld).days) > 3:
        mism += 1; continue
    w1 = ro[0]['recommendations_up'] + ro[0]['recommendations_down']
    w2 = w1 + (ro[1]['recommendations_up'] + ro[1]['recommendations_down'] if len(ro) > 1 else 0)
    pts.append((w1, d30 or 0, 'hist', w2))
print('games', len(pts), 'no hist (<100 reviews ever)', nohist, 'skipped date mismatch', mism)
edges = [0, 50, 100, 150, 200, 250, 300, 400, 500, 600, 800, 1000, 1500, 10**9]
print('week-1 reviews bucket : games, reached 1000 in 30 days, rate')
for lo, hi in zip(edges, edges[1:]):
    S = [p for p in pts if lo <= p[0] < hi]
    k = sum(1 for p in S if p[1] >= 1000)
    k3 = sum(1 for p in S if p[1] >= 3000)
    print(f'{lo:5d}-{hi-1 if hi < 10**9 else "max":>5}: {len(S):6d} {k:4d} {100*k/max(1,len(S)):6.1f}%   3000+: {k3}')
hits = [p for p in pts if p[1] >= 1000]
print('hits', len(hits), 'week1 median', statistics.median(p[0] for p in hits), 'deciles', statistics.quantiles([p[0] for p in hits], n=10))
ratio = [p[0] / p[1] for p in hits if p[1] > 0]
print('hits week1/d30 median', round(statistics.median(ratio), 3), 'quartiles', [round(x, 3) for x in statistics.quantiles(ratio, n=4)])
late = [p for p in hits if p[0] < 250]
print('hits with week1 <250 (late climbers):', len(late))
# week 2 cumulative
print('cum. first two weeks bucket:')
for lo, hi in [(0, 300), (300, 500), (500, 700), (700, 1000), (1000, 10**9)]:
    S = [p for p in pts if p[2] == 'hist' and lo <= p[3] < hi]
    k = sum(1 for p in S if p[1] >= 1000)
    print(lo, hi, len(S), k, f'{100*k/max(1,len(S)):.1f}%')
