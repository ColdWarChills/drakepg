from attacks import *
def half(g): return f"{g.year}H{1 if int(g.date[5:7])<=6 else 2}"
H=['2025H1','2025H2','2026H1','2026H2']
sec('attack 5: per half-year, self-published, 1,000+ ; lift = rate / market rate same half')
mk={h:[g for g in S if half(g)==h] for h in H}
mr={h:sum(g.d30>=1000 for g in mk[h])/len(mk[h]) for h in H}
print('| kind | '+' | '.join(H)+' |')
print('| market | '+' | '.join(f'{sum(g.d30>=1000 for g in mk[h])}/{len(mk[h])} = {100*mr[h]:.2f}%' for h in H)+' |')
for k in ORDER:
    cells=[]
    for h in H:
        gs=[g for g in mk[h] if CANDS[k](g)]; kk,n,p,lo,hi=rate(gs)
        cells.append(f'{kk}/{n} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f}), x{p/mr[h]:.1f}')
    print('| '+NAMES[k]+' | '+' | '.join(cells)+' |')
# also at 2026H2 split Q3 / Q4
sec('2026 Q3 and Q4 (Oct 1 - Nov 17) separately')
for q in ['2026Q3','2026Q4']:
    m=[g for g in S if g.quarter==q]; b=sum(g.d30>=1000 for g in m)/len(m)
    print(q,'market',fmt(m))
    for k in ORDER: print('  ',NAMES[k],fmt([g for g in m if CANDS[k](g)]), f'x{rate([g for g in m if CANDS[k](g)])[2]/b:.1f}')
