from traits import *
from hand import HAND
from marks import MARK
for kn,f in KINDS.items():
    S,H=k(kn,f)
    on=[g for g in H if kn not in HAND[g.appid][3].split()]
    clean=[g for g in on if g.appid not in MARK]
    tot=sum(g.d30 for g in H); top=max(H,key=lambda g:g.d30)
    devs=len({g.dev_key for g in clean})
    y25=[g for g in S if g.year==2025]; y26=[g for g in S if g.year==2026]
    c25=sum(1 for g in clean if g.year==2025); c26=sum(1 for g in clean if g.year==2026)
    p,lo,hi=C.wilson(len(clean),len(S))
    print(f'{kn}: hits {len(H)}/{len(S)}; on-kind {len(on)}; clean {len(clean)} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f}), devs {devs}; clean 2025 {c25}/{len(y25)} 2026 {c26}/{len(y26)}; top {top.name} {100*top.d30/tot:.0f}% of hits reviews; clean median d30 {sorted(g.d30 for g in clean)[len(clean)//2] if clean else 0}')
    print('   clean:', ', '.join(f'{g.name} {g.d30}' for g in sorted(clean,key=lambda g:-g.d30)))
