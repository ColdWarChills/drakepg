from attacks import *
from defs import CANDS
k1=[g for g in S if CANDS['1 2D act-rogue solo'](g)]
ars=[g for g in S if 'Action Roguelike' in g.tagset and not g.multi]
rl2=[g for g in S if ('Roguelite' in g.tagset or 'Roguelike' in g.tagset or 'Action Roguelike' in g.tagset) and '2D' in g.tagset and not g.multi]
for nm,pool in [('kind 1 (2D action roguelike alone)',k1),('action roguelike alone, any look',ars),('any roguelike/roguelite tag, 2D, alone',rl2)]:
    sec(nm+': '+fmt(pool))
    res=[]
    tags=collections.Counter(t for g in pool for t in g.tagset)
    for t,c in tags.items():
        if c>=30:
            gs=[g for g in pool if t in g.tagset]; k,n,p,lo,hi=rate(gs); res.append((lo,p,k,n,'tag '+t))
    for band in ['$4.99-9.99','$10-14.99','$15-19.99']:
        gs=[g for g in pool if g.band==band]; k,n,p,lo,hi=rate(gs); res.append((lo,p,k,n,'price '+band))
    for fl,f in [('demo',lambda g:g.demo),('no demo',lambda g:not g.demo),('Early Access',lambda g:g.ea),('Simplified Chinese',lambda g:g.schinese),('3D tag',lambda g:'3D' in g.tagset),('2026',lambda g:g.year==2026)]:
        gs=[g for g in pool if f(g)]; k,n,p,lo,hi=rate(gs); res.append((lo,p,k,n,fl))
    res.sort(reverse=True)
    print('slices tested:',len(res),' slices whose lower end beats base 1.16%:',sum(1 for r in res if r[0]>BASE))
    for lo,p,k,n,lab in res[:12]: print(f'  {lab}: {k}/{n} = {100*p:.1f}% (low end {100*lo:.1f}%)')
# Best slices: show the hits of pool
print([ (g.name,g.d30,g.price) for g in ars if g.d30>=1000])
