import sys
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
exec(open(r'C:\Users\Epic\AppData\Local\Temp\claude\s\959257357673\scratchpad\mk\r2.py',encoding='utf-8').read().split("out = {}")[0])
for g in ALL:
    if any(d in ('bunnyhop','golden horn studios','paperpixel games') for d in g.devs): print(g.name,g.date,g.d30,g.devs)
def rate(sub):
    k=sum(g.d30>=1000 for g in sub); p,lo,hi=C.wilson(k,len(sub)); return f'{k}/{len(sub)}={100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f})'
for nm,f in [('6 cleaning',lambda g:'Cleaning' in g.tagset),('3b',lambda g:'Incremental' in g.tagset and '3D' in g.tagset)]:
    S=[g for g in G if f(g)]
    print(nm,'Q4 2026 (Oct1-Nov17)',rate([g for g in S if g.quarter=='2026Q4']))
for nm,f in [('clean+incr',lambda g:'Cleaning' in g.tagset and 'Incremental' in g.tagset),
             ('clean+incr+3D',lambda g:'Cleaning' in g.tagset and 'Incremental' in g.tagset and '3D' in g.tagset),
             ('clean+incr+multi',lambda g:'Cleaning' in g.tagset and 'Incremental' in g.tagset and g.multi),
             ('clean+FP',lambda g:'Cleaning' in g.tagset and 'First-Person' in g.tagset)]:
    S=[g for g in G if f(g)]; S26=[g for g in S if g.year==2026]
    print(nm,'all',rate(S),'2026',rate(S26),[g.name for g in S if g.d30>=1000])
