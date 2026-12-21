from attacks import *
pools={'kind 1':[g for g in S if 'Action Roguelike' in g.tags[:10] and '2D' in g.tags[:10] and not g.multi_cat],
 'action roguelike alone, any look':[g for g in S if 'Action Roguelike' in g.tags[:10] and not g.multi_cat]}
b25=sum(g.d30>=1000 for g in S if g.year==2025)/sum(1 for g in S if g.year==2025); b26=sum(g.d30>=1000 for g in S if g.year==2026)/sum(1 for g in S if g.year==2026)
for nm,pool in pools.items():
    print('##',nm,fmt(pool))
    tags=collections.Counter(t for g in pool for t in g.tags[:10]); res=[]
    for t,c in tags.items():
        if c>=30:
            gs=[g for g in pool if t in g.tags[:10]]; k,n,p,lo,hi=rate(gs); res.append((lo,t,gs))
    for band in ['$4.99-9.99','$10-14.99','$15-19.99']:
        gs=[g for g in pool if g.band==band]; k,n,p,lo,hi=rate(gs); res.append((lo,'price '+band,gs))
    res.sort(key=lambda r:-r[0])
    win=[r for r in res if r[0]>BASE]
    print('slices',len(res),'beat base',len(win))
    for lo,t,gs in win+res[len(win):len(win)+3]:
        y5=[g for g in gs if g.year==2025]; y6=[g for g in gs if g.year==2026]
        k5=sum(g.d30>=1000 for g in y5); k6=sum(g.d30>=1000 for g in y6)
        print(f'  {t}: {fmt(gs)} | 2025 {k5}/{len(y5)} | 2026 {k6}/{len(y6)} | hits: '+', '.join(g.name for g in gs if g.d30>=1000))
