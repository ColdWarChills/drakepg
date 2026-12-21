from attacks import *
import numpy as np
print('pct null:',sum(g.pct is None for g in S),'of',len(S))
def liked(g): return g.pct is not None and g.pct>=80 and g.rt>=20
def rated(g): return g.pct is not None and g.rt>=20
L=[g for g in S if liked(g)]; bL=sum(g.d30>=1000 for g in L)/len(L)
sec('attack 3: liked = 80%+ positive with 20+ reviews today')
print('| kind | games with 20+ reviews / all | liked / with 20+ reviews | liked share of all | 1,000+ among liked | x liked base |')
for name,gs in [('all self-published',S)]+[(NAMES[k],[g for g in S if CANDS[k](g)]) for k in ORDER]:
    r=[g for g in gs if rated(g)]; l=[g for g in gs if liked(g)]
    k,n,p,lo,hi=rate(l)
    print(f'| {name} | {len(r)} / {len(gs)} = {100*len(r)/len(gs):.0f}% | {len(l)} / {len(r)} = {100*len(l)/max(1,len(r)):.0f}% | {100*len(l)/len(gs):.1f}% | {k} / {n} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f}) | {p/bL:.1f}x |')
# also stricter: liked AND 100+ reviews today
sec('attack 3b: among games that reached 100+ reviews today and 80%+ positive')
L2=[g for g in S if g.rt>=100 and (g.pct or 0)>=80]; b2=sum(g.d30>=1000 for g in L2)/len(L2)
for name,gs in [('all self-published',S)]+[(NAMES[k],[g for g in S if CANDS[k](g)]) for k in ORDER]:
    l=[g for g in gs if g.rt>=100 and (g.pct or 0)>=80]
    print(row(name,l,b2), f'{len(l)}/{len(gs)} of kind reach 100+ & liked = {100*len(l)/len(gs):.1f}%')

sec('attack 4: rates with top 3 removed (top 3 by first-month reviews)')
print('| kind | 300+ | 300+ no top3 | 1,000+ | 1,000+ no top3 | 3,000+ | 3,000+ no top3 |')
base3={lv:sum(g.d30>=lv for g in S)/len(S) for lv in (300,1000,3000)}
for name,gs in [('all self-published',S)]+[(NAMES[k],[g for g in S if CANDS[k](g)]) for k in ORDER]:
    top=sorted(gs,key=lambda g:-g.d30)[:3]; rest=[g for g in gs if g not in top]
    cells=[]
    for lv in (300,1000,3000):
        for x in (gs,rest):
            k,n,p,lo,hi=rate(x,lv); cells.append(f'{k}/{n}={100*p:.1f}% ({p/base3[lv]:.1f}x)')
    print('| '+name+' | '+' | '.join(cells)+' |')
sec('attack 4 money: first-month reviews x 75 x price, per game (USD, gross, before Steam cut)')
print('| kind | games | mean | mean no top3 | median | 90th pct | 99th pct | share >= $75k | top3 share of money |')
def money(g): return g.d30*75*(g.price or 0)
for name,gs in [('all self-published',S)]+[(NAMES[k],[g for g in S if CANDS[k](g)]) for k in ORDER]:
    m=np.array(sorted([money(g) for g in gs],reverse=True)); rest=m[3:]
    sh=(m>=75000).mean()
    print(f'| {name} | {len(m)} | ${m.mean():,.0f} | ${rest.mean():,.0f} | ${np.median(m):,.0f} | ${np.percentile(m,90):,.0f} | ${np.percentile(m,99):,.0f} | {(m>=75000).sum()} = {100*sh:.1f}% | {100*m[:3].sum()/max(1,m.sum()):.0f}% |')
print('note d30=0 share:',sum(g.d30==0 for g in S)/len(S))
