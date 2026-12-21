import sqlite3, sys, re, statistics
sys.path.insert(0, '.')
c = sqlite3.connect(f'file:{sys.argv[1]}?mode=ro', uri=True)
c.row_factory = sqlite3.Row
G = [dict(r) for r in c.execute('select g.*, r.news_count, r.wishlist_mentions_json, r.first_news_date from small_hits_job3_games g join small_hits_job3_raw r using(appid)')]
h = [g for g in G if g['role'] == 'hit']; f = [g for g in G if g['role'] != 'hit']
print('flops released after 2026-11-17:', sum(1 for g in f if g['first_release_date'] > '2026-11-17'), 'of', len(f))
print('flop release range', min(g['first_release_date'] for g in f), max(g['first_release_date'] for g in f))
for S, lab in [(h, 'hit'), (f, 'flop')]:
    nc = [g['news_count'] or 0 for g in S]
    print(lab, 'news_count median', statistics.median(nc), 'zero news', sum(x == 0 for x in nc))
# next fest among games with demo_any and news_count >= 5
for lo, hi in [(0, 4), (5, 14), (15, 999)]:
    for S, lab in [(h, 'hit'), (f, 'flop')]:
        T = [g for g in S if lo <= (g['news_count'] or 0) <= hi]
        print(f'news {lo}-{hi} {lab}: next fest {sum(g["has_next_fest"]==1 for g in T)}/{len(T)}')
T = [g for g in h if g['has_demo_any'] == 1]; U = [g for g in f if g['has_demo_any'] == 1]
print('among demo games: next fest hit', sum(g['has_next_fest'] == 1 for g in T), '/', len(T), 'flop', sum(g['has_demo_any'] == 1 and g['has_next_fest'] == 1 for g in U), '/', len(U))
print('demo pulled (any but not live): hit', sum(g['has_demo_any'] == 1 and g['has_demo_live'] != 1 for g in h), 'flop', sum(g['has_demo_any'] == 1 and g['has_demo_live'] != 1 for g in f))
# wishlist mentions parse
def maxwl(s):
    if not s: return None
    nums = []
    for m in re.finditer(r'(\d{1,3}(?:[.,]\d{3})+|\d+)\s*\+?\s*(k\b)?\s*wishlist', s, re.I):
        n = int(re.sub(r'[.,]', '', m.group(1)))
        if m.group(2): n *= 1000
        if n >= 500: nums.append(n)
    return max(nums) if nums else None
for S, lab in [(h, 'hit'), (f, 'flop')]:
    w = [(g['name'], maxwl(g['wishlist_mentions']), g['reviews_d30'] or g['reviews_today']) for g in S]
    w = [x for x in w if x[1]]
    print(lab, 'with a wishlist number posted:', len(w), 'median max posted', statistics.median(x[1] for x in w) if w else None)
    print('   ', sorted(w, key=lambda x: -x[1])[:40])
# selfpub rule vs hand labels
def norm(s):
    return set(x.strip().lower().replace(',', '').replace('.', '').replace(' ltd', '').replace(' llc', '').replace(' inc', '').strip() for x in re.split(r',\s(?=[A-Z])', s or '') if x.strip())
def selfpub(p, d):
    p, d = norm(p), norm(d)
    return (not p) or bool(p & d)
A = [dict(r) for r in c.execute('select name,publishers,developers,has_publisher from small_hits_club_a')]
dis = [(a['name'], a['publishers'], a['developers'], a['has_publisher']) for a in A if selfpub(a['publishers'], a['developers']) == (a['has_publisher'] == 1)]
print('club A rule vs hand label disagree', len(dis), 'of', len(A)); [print('  ', d) for d in dis]
dis3 = [(g['name'], g['self_published']) for g in G if selfpub(*c.execute('select publishers,developers from small_hits_job3_raw where appid=?', (g['appid'],)).fetchone()) != (g['self_published'] == 1)]
print('job3 rule vs label disagree', len(dis3), 'of', len(G), dis3[:15])
