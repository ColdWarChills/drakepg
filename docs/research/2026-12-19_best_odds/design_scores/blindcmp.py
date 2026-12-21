from traits import *
from hand import HAND
import csv, json
key={int(a):b for a,b in json.load(open('blind_key.json')).items()}
B={}
for r in csv.DictReader(open('blind_scores.csv')):
    B[key[int(r['n'])]]=(int(r['t1']),int(r['t2']),int(r['t3']))
print('rows',len(B))
agree=[sum(B[a][i]==HAND[a][i] for a in B)/len(B) for i in range(3)]
print('agreement with Claude', [f'{x:.0%}' for x in agree])
for kn,f in KINDS.items():
    S,H=k(kn,f); U=unsold_sample(S)
    print(kn, ' | '.join(f'T{i+1}: {sum(B[g.appid][i] for g in H)}/{len(H)} vs {sum(B[g.appid][i] for g in U)}/25' for i in range(3)))
