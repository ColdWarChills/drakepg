from attacks import *
import numpy as np
HIST={a:h for a,h in con.execute('select appid,hist_raw_json from small_hits_population')}
def half(g): return f"{g.year}H{1 if int(g.date[5:7])<=6 else 2}"
sec('attack 8: reviews today / first-month reviews, games with 100+ reviews today, released before 2026-06-01, median (middle half) [n]')
H=['2025H1','2025H2','2026H1']
print('| kind | '+' | '.join(H)+' | late climbers: under 1,000 in month 1, 1,000+ today |')
def cell(gs):
    r=[g.rt/g.d30 for g in gs if g.d30>0 and g.rt>=100]
    if not r: return '-'
    return f'{np.median(r):.2f} ({np.percentile(r,25):.2f}-{np.percentile(r,75):.2f}) [{len(r)}]'
for name,f in [('all self-published',lambda g:True)]+[(NAMES[k],CANDS[k]) for k in ORDER]:
    cells=[cell([g for g in S if f(g) and half(g)==h and g.date<'2026-06-01']) for h in H]
    pre=[g for g in S if f(g) and g.date<'2026-06-01']
    late=sum(1 for g in pre if g.d30<1000 and g.rt>=1000); m1=sum(1 for g in pre if g.d30>=1000); today=sum(1 for g in pre if g.rt>=1000)
    print(f'| {name} | '+' | '.join(cells)+f' | {late} late; month-1 hits {m1}/{len(pre)} = {100*m1/len(pre):.1f}%, 1,000+ today {today}/{len(pre)} = {100*today/len(pre):.1f}% |')
sec('attack 9: weekly curve of hits (300+ first-month reviews), released before 2026-06: week 1 share of first 4 weeks; weeks 5-12 / weeks 1-4')
def curve(g):
    try: h=json.loads(HIST[g.appid])
    except Exception: return None
    w=[r['recommendations_up']+r['recommendations_down'] for r in h.get('rollups',[])]
    if len(w)<12: return None
    f4=sum(w[:4]); 
    if f4==0: return None
    return w[0]/f4, sum(w[4:12])/f4, (h.get('rollups') and 'ok')
groups={'played alone (no multi tag or category)':lambda g: not g.multi,'with others: online co-op (tag or category 38)':lambda g: 'Online Co-Op' in g.tagset or 38 in g.cats,'kind 5b co-op + first-person':CANDS['5b coop+FP'],'kind 3 incremental alone':CANDS['3 incremental solo'],'kind 6 cleaning':CANDS['6 cleaning'],'kind 7 FMV':CANDS['7 FMV']}
for name,f in groups.items():
    xs=[curve(g) for g in S if f(g) and g.d30>=300 and g.date<'2026-06-01']
    xs=[x for x in xs if x]
    if not xs: print(name,'-'); continue
    a=np.array([x[0] for x in xs]); b=np.array([x[1] for x in xs])
    print(f'| {name} | {len(xs)} | week 1 share {np.median(a):.2f} ({np.percentile(a,25):.2f}-{np.percentile(a,75):.2f}) | weeks 5-12 vs 1-4 {np.median(b):.2f} ({np.percentile(b,25):.2f}-{np.percentile(b,75):.2f}) |')
# check rollup type
print(collections.Counter(r[0] for r in con.execute('select hist_rollup_type from small_hits_population')))
