from a1 import *
import numpy as np
main=['3 incremental solo','3b 3D+incremental','4 act-rogue with others','5 FP+online?','5b coop+FP','6 cleaning']
sec('pairwise hit overlap')
H={k:{g.appid for g in S if CANDS[k](g) and g.d30>=1000} for k in main}
for a in main: print(a, len(H[a]), {b.split()[0]:len(H[a]&H[b]) for b in main if b!=a})
c5=H['5 FP+online?']|H['5b coop+FP']
print('cleaning in 5/5b',len(H['6 cleaning']&c5),'3b in 5/5b',len(H['3b 3D+incremental']&c5), 'cleaning in 3 or 3b', len(H['6 cleaning']&(H['3 incremental solo']|H['3b 3D+incremental'])))
sec('money: top 1% removed from every group')
def money(g): return g.d30*75*(g.price or 0)
for name,gs in [('base',S)]+[(NAMES[k],[g for g in S if CANDS[k](g)]) for k in ORDER]:
    m=np.array(sorted([money(g) for g in gs],reverse=True)); cut=max(1,int(round(len(m)*0.01)))
    print(f'{name}: n {len(m)}, top1% = {cut} games removed, mean ${m[cut:].mean():,.0f}')
sec('steamspy: non-empty page share hits vs non-hits')
hits=[g for g in S if g.d30>=1000]
import random
random.seed(19)
keys=['1 2D act-rogue solo','3 incremental solo','3b 3D+incremental','4 act-rogue with others','4b act-rogue+onlinecoop','5 FP+online?','5b coop+FP','6 cleaning']
samp={}
for k in keys:
    nh=[g for g in S if CANDS[k](g) and g.d30<1000]; random.shuffle(nh); samp[k]=nh[:120]
nh=[g for g in S if g.d30<1000]; random.shuffle(nh); samp['base']=nh[:700]
def ne(gs):
    ss=[ST[g.appid] for g in gs if g.appid in ST]; return sum(1 for s in ss if not s['empty']), len(ss)
print('hits nonempty',ne(hits),'base sample nonempty',ne(samp['base']))
# sensitivity: earlier-release share on nonempty pages only
def prior_share(gs, cond):
    ss=[ST[g.appid] for g in gs if g.appid in ST and cond(ST[g.appid])]; return sum(s['prior'] for s in ss), len(ss)
print('prior among hits nonempty',prior_share(hits,lambda s: not s['empty']),'non-hits nonempty',prior_share(samp['base'],lambda s: not s['empty']))
print('prior among hits listed',prior_share(hits,lambda s: s['listed']),'non-hits listed',prior_share(samp['base'],lambda s: s['listed']))
# sensitivity first-release rate when empty pages counted as unknown -> treat empty as excluded, scale
def est2(hitsk, sample, nhtot, cond):
    hs=[ST[g.appid] for g in hitsk if g.appid in ST and cond(ST[g.appid])]; ss=[ST[g.appid] for g in sample if g.appid in ST and cond(ST[g.appid])]
    # fraction of games passing cond, among hits and sample
    fh=len(hs)/max(1,len(hitsk)); fs=len(ss)/max(1,len(sample))
    hf=sum(1 for s in hs if not s['prior']); sf=(sum(1 for s in ss if not s['prior'])/max(1,len(ss)))*fs*nhtot
    return hf/(hf+sf) if hf+sf else 0, hf, len(hs), len(ss)
br=est2(hits,samp['base'],sum(1 for g in S if g.d30<1000),lambda s: not s['empty'])
print('base nonempty-only first-release rate',br)
for k in keys:
    gs=[g for g in S if CANDS[k](g)]; r=est2([g for g in gs if g.d30>=1000],samp[k],sum(1 for g in gs if g.d30<1000),lambda s: not s['empty'])
    print(NAMES[k], f'{100*r[0]:.2f}% x{r[0]/br[0]:.1f}', r[1:])
sec('known list not caught by uniform rule')
from a1c import KNOWN, ca
for a,t in KNOWN.items():
    s=ST.get(a); caprior= a in ca and not (ca[a] or '').startswith('None on Steam')
    if not (s and s['prior']) and not caprior: print(a,t)
