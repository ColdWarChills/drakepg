from traits import *
import random, json
seen={}
for kn,f in KINDS.items():
    S,H=k(kn,f)
    for g in H+unsold_sample(S): seen[g.appid]=g
L=list(seen.values()); random.Random(7).shuffle(L)
with open('blind_games.txt','w',encoding='utf-8') as fo:
    for i,g in enumerate(L):
        fo.write(f'{i+1}\t{g.name}\t{(g.desc or "").replace(chr(10)," ")}\n')
json.dump({i+1:g.appid for i,g in enumerate(L)}, open('blind_key.json','w'))
print(len(L))
