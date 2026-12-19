from attacks import *
def t5(g,t,n=5): return t in g.tags[:n]
for N in (5,10):
    L={
     '1 2D act-rogue solo': lambda g: t5(g,'Action Roguelike',N) and t5(g,'2D',N) and not g.multi_cat,
     '3 incremental solo': lambda g: t5(g,'Incremental',N) and not g.multi_cat,
     '3b 3D+incremental': lambda g: t5(g,'Incremental',N) and t5(g,'3D',N),
     '4 act-rogue with others': lambda g: t5(g,'Action Roguelike',N) and g.multi_cat,
     '4b act-rogue+onlinecoop': lambda g: t5(g,'Action Roguelike',N) and 38 in g.cats,
     '5 FP+online?': lambda g: t5(g,'First-Person',N) and 38 in g.cats,
     '5b coop+FP': lambda g: t5(g,'First-Person',N) and (9 in g.cats or 38 in g.cats or 39 in g.cats or 48 in g.cats),
     '5c online coop': lambda g: 38 in g.cats,
     '6 cleaning': lambda g: t5(g,'Cleaning',N),
     '7 FMV': lambda g: t5(g,'FMV',N),
    }
    sec(f'launch-controlled: first {N} tags, Steam categories for play mode')
    print(row('alone by category',[g for g in S if not g.multi_cat]))
    print(row('with others by category',[g for g in S if g.multi_cat]))
    for k in ORDER:
        print(row(NAMES[k],[g for g in S if L[k](g)]))
# how many hits lose their first-5 membership
sec('sanity: tag position of key tags among hits vs non-hits (median index)')
for t in ['Incremental','Cleaning','First-Person','Action Roguelike','Online Co-Op','3D','2D','FMV']:
    hi=[g.tags.index(t) for g in S if t in g.tagset and g.d30>=1000]; lo=[g.tags.index(t) for g in S if t in g.tagset and g.d30<1000]
    print(t,'hits median pos',st.median(hi) if hi else '-',len(hi),'non-hits',st.median(lo) if lo else '-',len(lo))
sec('tag count: hits vs non-hits')
print('mean tags hits',st.mean(len(g.tags) for g in S if g.d30>=1000),'non-hits',st.mean(len(g.tags) for g in S if g.d30<1000))
# multi tag but no category: share hits
mt=[g for g in S if g.multi_tag and not g.multi_cat]; mc=[g for g in S if g.multi_cat and not g.multi_tag]
print('multi by tag only',fmt(mt)); print('multi by category only',fmt(mc))
