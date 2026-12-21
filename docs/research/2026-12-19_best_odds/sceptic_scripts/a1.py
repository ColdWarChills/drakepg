from attacks import *
import hashlib, os, random
from spy import split_devs, RAW
def cached(name):
    f=os.path.join('spycache', hashlib.md5(name.encode()).hexdigest()+'.json')
    return json.load(open(f,encoding='utf-8')) if os.path.exists(f) else None
# population index by dev name for earlier in-population games
bydev=collections.defaultdict(list)
for g in G:
    for d in g.devs: bydev[d].append(g)
def status(g):
    pages=[cached(d) for d in split_devs(RAW[g.appid])]
    if not pages or any(p is None for p in pages): return None
    rows=[r for p in pages for r in p['rows']]
    listed=any(r[0]==g.appid for r in rows)
    prior=[r for r in rows if r[0]!=g.appid and r[1] and r[1]<g.date]
    popprior=[h for d in g.devs for h in bydev[d] if h.appid!=g.appid and h.date<g.date]
    return dict(listed=listed, empty=not rows, prior_spy=bool(prior), prior_pop=bool(popprior),
                prior=bool(prior) or bool(popprior), big=any(r[2]>=200000 for r in prior), maxown=max([r[2] for r in prior],default=0))
order=json.load(open('spy_order.json'))
ST={a:status(g) for g in G if g.appid in set(order) for a in [g.appid]}
ST={a:s for a,s in ST.items() if s}
print('checked games',len(ST),'of',len(order))
print('listed',sum(s['listed'] for s in ST.values()),'empty page',sum(s['empty'] for s in ST.values()))
