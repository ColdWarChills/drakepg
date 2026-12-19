import sqlite3, sys, statistics
from collections import Counter, defaultdict
c = sqlite3.connect(f'file:{sys.argv[1]}?mode=ro', uri=True)
c.row_factory = sqlite3.Row
A = [dict(r) for r in c.execute('select * from small_hits_club_a')]
print('club A', len(A))
for k in ['has_publisher', 'small_unknown_team', 'known_name_behind', 'has_earlier_hit', 'team_le5', 'launched_early_access', 'has_demo', 'has_ai_disclosure']:
    print(k, Counter(a[k] for a in A))
print('languages_at_launch_note sample', [a['languages_at_launch_note'] for a in A[:5]])
# unknown self-published
su = [a for a in A if a['small_unknown_team'] == 1 and a['has_publisher'] == 0]
sp = [a for a in A if a['small_unknown_team'] == 1 and a['has_publisher'] == 1]
print('small unknown self-pub', len(su), 'median d30', statistics.median(a['reviews_d30'] for a in su) if su else None)
print('small unknown w/ publisher', len(sp), 'median d30', statistics.median(a['reviews_d30'] for a in sp) if sp else None)
print('others', len(A) - len(su) - len(sp), statistics.median(a['reviews_d30'] for a in A if a not in su and a not in sp))
for a in su: print('  SU', a['name'], a['reviews_d30'], a['base_price_usd'], a['team_size_text'])
print('publishers among small-unknown w/ publisher:', Counter(a['publishers'] for a in sp).most_common(30))
# langs
L = {r['appid']: dict(r) for r in c.execute('select * from small_hits_job6_club_a_langs')}
zs = [L[a['appid']]['pct_schinese'] for a in A if a['appid'] in L and L[a['appid']]['pct_schinese'] is not None]
print('club A share of reviews in Simplified Chinese: median', statistics.median(zs), 'quartiles', statistics.quantiles(zs, n=4), 'n', len(zs))
print('share >=20%:', sum(z >= 20 for z in zs), ' >=50%:', sum(z >= 50 for z in zs))
ko = [L[a['appid']]['pct_koreana'] for a in A if a['appid'] in L and L[a['appid']]['pct_koreana'] is not None]
ja = [L[a['appid']]['pct_japanese'] for a in A if a['appid'] in L and L[a['appid']]['pct_japanese'] is not None]
en = [L[a['appid']]['pct_english'] for a in A if a['appid'] in L and L[a['appid']]['pct_english'] is not None]
print('median ko', statistics.median(ko), 'ja', statistics.median(ja), 'en', statistics.median(en))
print('has_zh in club A langs table', Counter(L[a]['has_zh'] for a in L))
print('how_checked langs', L[A[0]['appid']]['how_checked'])
# zh share among zh-supporting vs not
zz = [L[a]['pct_schinese'] for a in L if L[a]['has_zh'] == 1]
nz = [L[a]['pct_schinese'] for a in L if L[a]['has_zh'] == 0]
print('zh-supported club A median zh share', statistics.median(zz), 'n', len(zz), '; not supported', statistics.median(nz) if nz else None, len(nz))
# videos
V = [dict(r) for r in c.execute('select v.*, s.name from small_hits_job4_videos v join small_hits_job4_raw s using(appid)')]
print('videos', len(V), Counter(v['platform'] for v in V))
by = defaultdict(list)
for v in V: by[v['name']].append(v)
for n, vs in by.items():
    vs.sort(key=lambda v: -(v['views'] or 0))
    tot = sum(v['views'] or 0 for v in vs)
    print(f"\n{n}: total {tot:,}")
    for v in vs[:6]:
        print(f"   {v['platform']:8s} {v['views'] or 0:>10,} {v['channel']} | {v['title'][:70]} | {v['published_text']}")
