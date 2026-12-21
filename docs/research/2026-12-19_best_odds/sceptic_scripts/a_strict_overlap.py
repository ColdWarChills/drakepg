from attacks import *
# strict self-published: no publisher name outside the developer names
SS=[g for g in G if (not g.pubs) or g.pubs<=g.devs]
bs=sum(g.d30>=1000 for g in SS)/len(SS)
sec('strict self-pub')
print(row('all self-published (study rule)',S)); print(row('all, strict',SS,bs))
for k in ORDER:
    print(row(NAMES[k]+' study',[g for g in S if CANDS[k](g)]))
    print(row(NAMES[k]+' strict',[g for g in SS if CANDS[k](g)],bs))
loose=[g for g in S if not((not g.pubs) or g.pubs<=g.devs)]
print('loose-only games (dev+outside pub):',fmt(loose))
print('outside pubs among loose hits:',collections.Counter(p for g in loose if g.d30>=1000 for p in g.pubs-g.devs).most_common(40))
sec('overlap: each candidate without games in other candidates 3..7 (not 5c, not 4b/5b sub-variants)')
main=['3 incremental solo','3b 3D+incremental','4 act-rogue with others','5 FP+online?','5b coop+FP','6 cleaning','7 FMV']
for k in main:
    others=[o for o in main if o!=k and not (k.startswith('3') and o.startswith('3')) and not(k.startswith('5') and o.startswith('5'))]
    gs=[g for g in S if CANDS[k](g)]
    ex=[g for g in gs if not any(CANDS[o](g) for o in others)]
    print(row(NAMES[k]+' all',gs)); print(row(NAMES[k]+' exclusive (others: '+','.join(o.split()[0] for o in others)+')',ex))
# union of 3,3b,4,5,5b,6
U=[g for g in S if any(CANDS[k](g) for k in main[:-1])]
print(row('union of 3,3b,4,5,5b,6',U))
hits=[g for g in U if g.d30>=1000]
print('unique hits',len(hits),'counted hits sum', sum(sum(1 for g in S if CANDS[k](g) and g.d30>=1000) for k in main[:-1]))
