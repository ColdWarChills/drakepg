import sys, json, sqlite3, statistics, datetime, collections
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
import common as C
import odds
C.utf8()
ALL = C.load()
G = [g for g in ALL if g.selfpub]
con = C.connect()
hist = {a: h for a, h in con.execute('select appid, hist_raw_json from small_hits_population where hist_raw_json is not null')}
langs = {r[0]: r[1:] for r in con.execute('select appid, reviews_all_steam, rev_english, rev_schinese from small_hits_job6_club_a_langs')}
neg = collections.defaultdict(collections.Counter)
for a, l in con.execute("select appid, language from small_hits_job5_neg_reviews where cohort in ('club_a','club_b_top80')"):
    neg[a][l] += 1
j4 = {r[0]: r[1] for r in con.execute('select appid, d30_lang_split_json from small_hits_job4_raw')}

# dev game counts in the whole population (any publishing)
devcount = collections.Counter()
for g in ALL:
    for d in g.devs:
        devcount[d] += 1

def week1(g):
    h = hist.get(g.appid)
    if not h: return None
    ro = json.loads(h).get('rollups') or []
    if not ro: return None
    first = datetime.datetime.fromtimestamp(ro[0]['date'], datetime.UTC).date()
    if abs((first - datetime.date.fromisoformat(g.date)).days) > 3:
        return None
    return ro[0]['recommendations_up'] + ro[0]['recommendations_down']

idf = odds.idf_table(ALL)
concepts = {c['id']: c for c in json.load(open(r'C:\Users\Epic\Desktop\dragonfab\scripts\market\concepts.json', encoding='utf-8'))}
def nearest(cid):
    c = concepts[cid]
    return [g for _, g in odds.knn(ALL, c['tags'], c['multi'], True, 400, idf)]

CANDS = [
 ('1 today: 2D action roguelike, alone', [g for g in G if 'Action Roguelike' in g.tagset and '2D' in g.tagset and not g.multi]),
 ('2 brick breaker (400 nearest, C)', nearest('C')),
 ('3 incremental, alone', [g for g in G if 'Incremental' in g.tagset and not g.multi]),
 ('3b 3D + incremental', [g for g in G if 'Incremental' in g.tagset and '3D' in g.tagset]),
 ('4 action roguelike with others', [g for g in G if 'Action Roguelike' in g.tagset and g.multi]),
 ('5 first-person + online co-op', [g for g in G if 'First-Person' in g.tagset and 'Online Co-Op' in g.tagset]),
 ('5b co-op + first-person', [g for g in G if 'Co-op' in g.tagset and 'First-Person' in g.tagset]),
 ('6 cleaning', [g for g in G if 'Cleaning' in g.tagset]),
 ('7 FMV', [g for g in G if 'FMV' in g.tagset]),
 ('7b FMV without Simplified Chinese', [g for g in G if 'FMV' in g.tagset and not g.schinese]),
 ('ALL self-published', G),
]
out = {}
for name, S in CANDS:
    H = sorted([g for g in S if g.d30 >= 1000], key=lambda g: -g.d30)
    print(f'\n=== {name}: {len(H)}/{len(S)} = {100*len(H)/len(S):.1f}%')
    for b in ['$4.99-9.99', '$10-14.99', '$15-19.99']:
        B = [g for g in S if g.band == b]; k = sum(g.d30 >= 1000 for g in B)
        p, lo, hi = C.wilson(k, len(B))
        print(f'   {b}: {k}/{len(B)} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f})')
    w = [(g, week1(g)) for g in H]
    known = [(g, x) for g, x in w if x is not None]
    lt300 = [g.name for g, x in known if x < 300]
    mid = [g.name for g, x in known if 300 <= x < 800]
    b800 = [g.name for g, x in known if 800 <= x < 1000]
    top = [g.name for g, x in known if x >= 1000]
    share = [x / g.d30 for g, x in known if g.d30]
    print(f'   week1 known {len(known)}/{len(H)}: <300 {len(lt300)} {lt300[:5]} | 300-799 {len(mid)} | 800-999 {len(b800)} | 1000+ {len(top)} | median week1 share {statistics.median(share):.2f}' if share else '   no week1')
    # langs
    zl = [(langs[g.appid][2] / langs[g.appid][0], langs[g.appid][1] / langs[g.appid][0]) for g in H if g.appid in langs and langs[g.appid][0]]
    if zl:
        print(f'   club_a_langs covers {len(zl)}/{len(H)} hits: median zh {100*statistics.median(z for z,_ in zl):.1f}%, en {100*statistics.median(e for _,e in zl):.1f}%')
    nr = [neg[g.appid] for g in H if g.appid in neg]
    if nr:
        ru = [c['russian'] / sum(c.values()) for c in nr]; zh = [c['schinese'] / sum(c.values()) for c in nr]; en = [c['english'] / sum(c.values()) for c in nr]
        print(f'   neg-review sample covers {len(nr)}/{len(H)} hits (n reviews {sum(sum(c.values()) for c in nr)}): median ru {100*statistics.median(ru):.1f}% zh {100*statistics.median(zh):.1f}% en {100*statistics.median(en):.1f}%')
    # dev with no other population game
    solo_dev = [g for g in H if all(devcount[d] == 1 for d in g.devs)]
    print(f'   hit devs with no other 2025-26 game in population: {len(solo_dev)}/{len(H)}')
    print('   hits:', '; '.join(f'{g.name} {g.d30} ${g.price} devs={"/".join(g.devs)} n={max(devcount[d] for d in g.devs) if g.devs else 0}' for g in H[:16]))
