import sqlite3, re, sys
from collections import defaultdict
db = sys.argv[1]
c = sqlite3.connect(f'file:{db}?mode=ro', uri=True)
rows = c.execute("""select appid,name,publishers,developers,has_demo_api,languages_api,is_early_access,has_ea_tag,
 base_price_usd,price_band,reviews_d30,tags,steam_release_date,has_demo_store,store_status,detail_sample_group,has_ai_disclosure
 from small_hits_population where is_pre2025_ea_grad=0 and steam_release_date<='2026-11-17'""").fetchall()
print('n eligible full window', len(rows), 'hits>=1000', sum(1 for r in rows if (r[10] or 0) >= 1000))

def norm(s):
    return set(x.strip().lower().replace(',', '').replace('.', '').replace(' ltd', '').replace(' llc', '').replace(' inc', '').strip() for x in re.split(r',\s(?=[A-Z])', s or '') if x.strip())

def selfpub(r):
    p, d = norm(r[2]), norm(r[3])
    if not p: return True
    return bool(p & d) or p == d

G = []
for r in rows:
    langs = r[5] or ''
    g = dict(hit=(r[10] or 0) >= 1000, hit3k=(r[10] or 0) >= 3000, hit100=(r[10] or 0) >= 100,
             selfpub=selfpub(r), demo=r[4] == 1, zh='Simplified Chinese' in langs, ko='Korean' in langs,
             ja='Japanese' in langs, ea=(r[6] == 1 or r[7] == 1), band=r[9], price=r[8], nlang=langs.count(',') + 1 if langs else 0,
             tags=(r[11] or ''), name=r[1], pub=r[2], dev=r[3], d30=r[10] or 0, ai=r[16])
    g['cjk3'] = g['zh'] and g['ko'] and g['ja']
    g['en_only'] = langs.strip() == 'English'
    G.append(g)

def rate(sub, key='hit'):
    n = len(sub); k = sum(1 for g in sub if g[key])
    return f"{k}/{n} = {100*k/n:.2f}%" if n else '0/0'

def split(label, f, groups=G, key='hit'):
    a = [g for g in groups if f(g)]; b = [g for g in groups if not f(g)]
    print(f"{label:28s} yes {rate(a,key):22s} no {rate(b,key)}")

print('\n== whole population, hit = 1000+ reviews in 30 days ==')
for lab, f in [('self-published', lambda g: g['selfpub']), ('demo (api, today)', lambda g: g['demo']),
               ('Simplified Chinese', lambda g: g['zh']), ('Korean', lambda g: g['ko']), ('Japanese', lambda g: g['ja']),
               ('zh+ko+ja', lambda g: g['cjk3']), ('English only', lambda g: g['en_only']), ('Early Access', lambda g: g['ea']),
               ('AI disclosure (sample only)', lambda g: g['ai'] == 1)]:
    split(lab, f)

print('\n== inside each price band ==')
for band in ['$4.99-$9.99', '$10.00-$14.99', '$15.00-$19.99']:
    B = [g for g in G if g['band'] == band]
    print('--', band, rate(B))
    for lab, f in [('self-published', lambda g: g['selfpub']), ('demo', lambda g: g['demo']), ('Simplified Chinese', lambda g: g['zh']),
                   ('zh+ko+ja', lambda g: g['cjk3']), ('English only', lambda g: g['en_only']), ('Early Access', lambda g: g['ea'])]:
        split(lab, f, B)

print('\n== exact price points ==')
pp = defaultdict(list)
for g in G: pp[g['price']].append(g)
for p in sorted(pp):
    if len(pp[p]) >= 150: print(p, rate(pp[p]), rate(pp[p], 'hit100'))

print('\n== cross: self-pub x demo x zh, price>=10 ==')
for sp in (True, False):
    for d in (True, False):
        for z in (True, False):
            S = [g for g in G if g['price'] >= 10 and g['selfpub'] == sp and g['demo'] == d and g['zh'] == z]
            print('selfpub', sp, 'demo', d, 'zh', z, rate(S))

print('\n== number of languages ==')
for lo, hi in [(0, 1), (2, 4), (5, 9), (10, 15), (16, 99)]:
    S = [g for g in G if lo <= g['nlang'] <= hi]
    print(f'{lo}-{hi} langs', rate(S))

# genre-matched: within top tags
print('\n== inside kinds (tag), self-pub / demo / zh ==')
for tag in ['Roguelike', 'Roguelite', 'Deckbuilding', 'Survival', 'Horror', 'Simulation', 'Puzzle', 'RPG', 'Strategy', 'Platformer', 'Visual Novel', 'Co-op', 'Automation', 'Idler', 'Metroidvania', 'Action Roguelike', 'Bullet Hell', 'Cozy', 'Base Building', 'Tower Defense']:
    T = [g for g in G if tag in [t.strip() for t in g['tags'].split(',')]]
    if len(T) < 200: continue
    sp = [g for g in T if g['selfpub']]; pu = [g for g in T if not g['selfpub']]
    de = [g for g in T if g['demo']]; nd = [g for g in T if not g['demo']]
    zh = [g for g in T if g['zh']]; nz = [g for g in T if not g['zh']]
    print(f"{tag:16s} all {rate(T):20s} self {rate(sp):18s} pub {rate(pu):18s} demo {rate(de):18s} nodemo {rate(nd):18s} zh {rate(zh):18s} nozh {rate(nz)}")

# self-published hits list size
sph = [g for g in G if g['hit'] and g['selfpub']]
print('\nself-published hits', len(sph), 'of', sum(g['hit'] for g in G))
import statistics
print('median d30 of hits selfpub', statistics.median(g['d30'] for g in sph), 'pub', statistics.median(g['d30'] for g in G if g['hit'] and not g['selfpub']))
