import sys, json, collections, statistics
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
exec(open(r'C:\Users\Epic\AppData\Local\Temp\claude\s\959257357673\scratchpad\mk\r2.py',encoding='utf-8').read().split("out = {}")[0])
print(sorted(set(g.quarter for g in G))[-6:])
langsfull={r[0]:r[1:] for r in con.execute('select appid,reviews_all_steam,rev_schinese from small_hits_job6_club_a_langs')}
for name,S in CANDS:
    H=[g for g in S if g.d30>=1000]
    def rate(sub):
        k=sum(g.d30>=1000 for g in sub); p,lo,hi=C.wilson(k,len(sub)) if sub else (0,0,0); return f'{k}/{len(sub)}={100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f})'
    y26=[g for g in S if g.year==2026]
    last=[g for g in S if g.quarter in ('2026Q2','2026Q3')]
    # second publisher
    sp2=[g.name for g in H if any(p not in g.devs for p in g.pubs)]
    # week1 300-799 both sides
    w=[(g,week1(g)) for g in S]
    mid=[g for g,x in w if x is not None and 300<=x<800]
    big=[g for g,x in w if x is not None and x>=800]
    print(f'\n{name}: 2026 {rate(y26)} | Q2+Q3 2026 {rate(last)} | 2025 {rate([g for g in S if g.year==2025])}')
    print(f'   hits with an outside publisher name: {len(sp2)} {sp2[:6]}')
    print(f'   week1 300-799: {sum(g.d30>=1000 for g in mid)}/{len(mid)} became hits; week1 800+: {sum(g.d30>=1000 for g in big)}/{len(big)}')
    both=[g for g in H if g.appid in langsfull and g.appid in neg]
    if both:
        full=statistics.median(langsfull[g.appid][1]/langsfull[g.appid][0] for g in both)
        ng=statistics.median(neg[g.appid]['schinese']/sum(neg[g.appid].values()) for g in both)
        print(f'   zh share on {len(both)} hits in both tables: all reviews {100*full:.1f}% vs negative sample {100*ng:.1f}%')
# overlaps
sets={n.split()[0]:set(g.appid for g in S if g.d30>=1000) for n,S in CANDS[:9]}
for a in ['3b','5','5b','6','4']:
    for b in ['3','3b','5','5b','6','4']:
        if a<b: print('overlap hits',a,b,len(sets[a]&sets[b]))
print('cleaning hits also Incremental:', sum(1 for g in G if 'Cleaning' in g.tagset and 'Incremental' in g.tagset and g.d30>=1000))
