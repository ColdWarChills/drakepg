import sqlite3, sys, statistics, json
c = sqlite3.connect(f'file:{sys.argv[1]}?mode=ro', uri=True)
c.row_factory = sqlite3.Row
G = [dict(r) for r in c.execute('select * from small_hits_job3_games')]
R = {r['appid']: dict(r) for r in c.execute('select * from small_hits_job3_raw')}
print('roles', {k: sum(1 for g in G if g['role'] == k) for k in set(g['role'] for g in G)})
print('match quality', {k: sum(1 for g in G if g['match_quality'] == k) for k in set(g['match_quality'] for g in G)})
h = [g for g in G if g['role'] == 'hit']; f = [g for g in G if g['role'] != 'hit']
print('hit d30 min/median', min(g['reviews_d30'] or 0 for g in h), statistics.median(g['reviews_d30'] or 0 for g in h))
print('flop d30 max/median', max(g['reviews_d30'] or 0 for g in f), statistics.median(g['reviews_d30'] or 0 for g in f))
print('price hit median', statistics.median(g['base_price_usd'] for g in h), 'flop', statistics.median(g['base_price_usd'] for g in f))

def cnt(S, k, v=1):
    n = sum(1 for g in S if g[k] is not None); y = sum(1 for g in S if g[k] == v)
    return f'{y}/{n}'
for k in ['self_published', 'small_unknown_self', 'has_demo_any', 'has_demo_live', 'has_next_fest', 'has_zh', 'has_ko', 'has_ja', 'english_only', 'launched_early_access']:
    print(f'{k:22s} hit {cnt(h,k):8s} flop {cnt(f,k)}')
print('festivals_count>=1 hit', sum(1 for g in h if (g['festivals_count'] or 0) >= 1), 'flop', sum(1 for g in f if (g['festivals_count'] or 0) >= 1))
for S, lab in [(h, 'hit'), (f, 'flop')]:
    d = [g['days_demo_before_launch'] for g in S if g['days_demo_before_launch'] is not None]
    print(lab, 'demo days n', len(d), 'median', statistics.median(d) if d else None, 'quartiles', statistics.quantiles(d, n=4) if len(d) > 3 else None,
          'buckets <30', sum(x < 30 for x in d), '30-90', sum(30 <= x < 90 for x in d), '90-180', sum(90 <= x < 180 for x in d), '180+', sum(x >= 180 for x in d))
    fl = [g['followers_at_launch'] for g in S if g['followers_at_launch']]
    print(lab, 'followers n', len(fl), fl[:10])
    w = [g['wishlist_mentions'] for g in S if g['wishlist_mentions']]
    print(lab, 'wishlist mentions n', len(w))
# matched pairs: for each hit, do its flops differ? within-pair compare next fest
pairs = {}
for g in f:
    pairs.setdefault(g['matched_hit_appid'], []).append(g)
both = hitonly = floponly = neither = 0
for g in h:
    for fl in pairs.get(g['appid'], []):
        a, b = g['has_next_fest'] == 1, fl['has_next_fest'] == 1
        if a and b: both += 1
        elif a: hitonly += 1
        elif b: floponly += 1
        else: neither += 1
print('pair next fest: both', both, 'hit only', hitonly, 'flop only', floponly, 'neither', neither)
both = hitonly = floponly = neither = 0
for g in h:
    for fl in pairs.get(g['appid'], []):
        a, b = g['has_zh'] == 1, fl['has_zh'] == 1
        if a and b: both += 1
        elif a: hitonly += 1
        elif b: floponly += 1
        else: neither += 1
print('pair zh: both', both, 'hit only', hitonly, 'flop only', floponly, 'neither', neither)
# self-pub unknown hits within job3
for g in h:
    if g['small_unknown_self'] == 1:
        print('SU hit', g['name'], g['reviews_d30'], g['has_next_fest'], g['days_demo_before_launch'], g['followers_at_launch'])
print('sample festivals_json', [R[g['appid']]['festivals_json'] for g in h[:4]])
print('sample wishlist', [ (g['name'], g['wishlist_mentions']) for g in G if g['wishlist_mentions']][:12])
