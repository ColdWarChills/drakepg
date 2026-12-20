# Mirrors ClimbGrowth.cs / ClimbProgress.cs (mask-climb worktree, read 2026-12-20). Read only model.
import itertools
TIER=[1,1.5,2]
def depthpay(d): return 1+.5*(d-1)
def pay(t,d,waves,twists,won,first):
    floors=min(3,waves//3)
    s=waves*3+floors*6+twists*3+(24 if won else 0)+(30 if first else 0)
    return round(s*TIER[t-1]*depthpay(d))
masks=60+120+180+260; mastery=10*(60+140+280); hero=4*(8+45+110)
total=masks+mastery+hero
print("prices: masks",masks,"mastery",mastery,"hero",hero,"total",total)
print("win d1 first t1..3:",[pay(t,1,12,3,True,True) for t in (1,2,3)],"repeat:",[pay(t,1,12,3,True,False) for t in (1,2,3)])
print("loss mid-climb (6 waves) t1 d1:",pay(1,1,6,1,False,False))
print("tier3 first win per depth:",[pay(3,d,12,3 if d==1 else 4,True,True) for d in range(1,11)])
# Scenario: greedy player. Each climb: try the highest open tier at its next unbeaten depth.
# win_rate p: a loss pays a mid-climb loss (6 waves). 5 minutes per climb.
def run(p, cap_depth=10):
    import random; r=random.Random(1)
    ink=0; spent=0; opened=1; deep=[0,0,0]; climbs=0; t_all_masks=None; owned_boss=0
    bought=0
    while spent+ink<total and climbs<2000:
        climbs+=1
        t=opened; d=min(cap_depth,deep[t-1]+1)
        won=r.random()<p
        if won:
            first=deep[t-1]<d
            ink+=pay(t,d,12,3 if d==1 else 4,True,first)
            if first: deep[t-1]=d
            if t<3 and opened==t: opened+=1
        else:
            ink+=pay(t,d,6,1 if d==1 else 2,False,False)
        # buy masks first
        prices=[60,120,180,260]
        while bought<4 and ink>=prices[bought]: ink-=prices[bought]; spent+=prices[bought]; bought+=1
        if t_all_masks is None and bought==4 and opened==3 and deep[2]>=1: t_all_masks=climbs
    return climbs, t_all_masks
for p in (1.0,.66,.5):
    for cap in (10,3):
        c,m=run(p,cap)
        print(f"win rate {p}, deepest depth reached {cap}: climbs to buy everything {c} (~{c*5/60:.1f} h at 5 min); all 10 masks + 3 bosses beaten after {m} climbs (~{(m or 0)*5} min)")
# repeat climb 1 depth 1 only
print("climbs of climb 1 at depth 1 (87 a win) to pay for everything:", total/87, "=", total/87*5/60, "h")
# builds
from collections import Counter
job=['P','M','M','P','M','M','T','T','P','P']; best=[3,3,1,3,2,2,1,3,1,2]
combos=list(itertools.combinations(range(10),3))
print("3-of-10 builds:",len(combos))
print("with a tank:",sum(1 for c in combos if any(job[k]=='T' for k in c)))
print("one of each size:",sum(1 for c in combos if sorted(best[k] for k in c)==[1,2,3]))
print("job patterns:",Counter(''.join(sorted(job[k] for k in c)) for c in combos))
print("size patterns:",Counter(''.join(sorted(str(best[k]) for k in c)) for c in combos))
