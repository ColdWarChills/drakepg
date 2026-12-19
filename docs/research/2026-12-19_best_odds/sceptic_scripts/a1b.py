from a1 import *
import numpy as np
random.seed(19)
keys=['1 2D act-rogue solo','3 incremental solo','3b 3D+incremental','4 act-rogue with others','4b act-rogue+onlinecoop','5 FP+online?','5b coop+FP','6 cleaning']
samp={}
for k in keys:
    nh=[g for g in S if CANDS[k](g) and g.d30<1000]; random.shuffle(nh); samp[k]=nh[:120]
nh=[g for g in S if g.d30<1000]; random.shuffle(nh); samp['base']=nh[:700]
def est(name, hits, sample, nonhit_total, base_ratio=None):
    hs=[ST.get(g.appid) for g in hits]; ss=[ST.get(g.appid) for g in sample]
    hs_ok=[s for s in hs if s]; ss_ok=[s for s in ss if s]
    hf=sum(1 for s in hs_ok if not s['prior']); 
    share=np.array([0 if s['prior'] else 1 for s in ss_ok])
    nf=share.mean()*nonhit_total
    r=hf/(hf+nf) if hf+nf else 0
    # bootstrap over sample (non-hit share) and hits
    rng=np.random.default_rng(1); bs=[]
    hv=np.array([0 if s['prior'] else 1 for s in hs_ok])
    for _ in range(2000):
        sh=rng.choice(share,len(share)).mean(); hfb=rng.binomial(len(hv), hv.mean()) if len(hv) else 0
        bs.append(hfb/(hfb+sh*nonhit_total) if hfb+sh*nonhit_total>0 else 0)
    lo,hi=np.percentile(bs,[2.5,97.5])
    hp=sum(1 for s in hs_ok if s['prior'])
    return dict(name=name,hits=len(hits),hits_ok=len(hs_ok),hits_first=hf,hits_prior=hp,samp=len(sample),samp_ok=len(ss_ok),first_share=share.mean(),nf=nf,r=r,lo=lo,hi=hi)
res={}
res['base']=est('all self-published',[g for g in S if g.d30>=1000],samp['base'],sum(1 for g in S if g.d30<1000))
for k in keys:
    gs=[g for g in S if CANDS[k](g)]
    res[k]=est(NAMES[k],[g for g in gs if g.d30>=1000],samp[k],sum(1 for g in gs if g.d30<1000))
b=res['base']['r']
print('| kind | hits checked | hits with an earlier release | first-release hits | non-hits sampled | share of non-hits with no earlier release | first-release rate (bootstrap range) | x first-release base | study rate, x |')
for k in ['base']+keys:
    r=res[k]; gs=S if k=='base' else [g for g in S if CANDS[k](g)]
    kk,n,p,_,_=rate(gs)
    print(f"| {r['name']} | {r['hits_ok']}/{r['hits']} | {r['hits_prior']} | {r['hits_first']} | {r['samp_ok']}/{r['samp']} | {100*r['first_share']:.0f}% | {100*r['r']:.2f}% ({100*r['lo']:.2f}-{100*r['hi']:.2f}) | {r['r']/b:.1f}x | {100*p:.1f}%, {p/BASE:.1f}x |")
# validation against Club A
ca={a:(s) for a,s in con.execute('select appid,earlier_games_summary from small_hits_club_a')}
agree=dis=0; rows=[]
for a,s in ca.items():
    if a in ST:
        hand= not (s or '').startswith('None on Steam')
        spy=ST[a]['prior']
        if hand==spy: agree+=1
        else: dis+=1; rows.append((a,s,ST[a]))
print('club A validation agree',agree,'disagree',dis)
for r in rows: print(r)
print('listed/empty among checked:',sum(s['listed'] for s in ST.values()),sum(s['empty'] for s in ST.values()),len(ST))
# prior via pop only vs spy
print('prior via population only (no steamspy prior):',sum(1 for s in ST.values() if s['prior_pop'] and not s['prior_spy']))
json.dump({str(k):v for k,v in res.items()},open('a1res.json','w'))
