from traits import *
from hand import HAND
from marks import MARK
for kn,f in KINDS.items():
    S,H=k(kn,f); U=unsold_sample(S)
    off=sum(kn in HAND[g.appid][3].split() for g in U)
    cl=[g for g in H if kn not in HAND[g.appid][3].split() and g.appid not in MARK]
    n=round(len(S)*(1-off/25))
    p,lo,hi=C.wilson(len(cl),n)
    print(f'{kn}: off-kind unsold {off}/25; clean {len(cl)} / ~{n} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f})')
# base: all self-pub minus sequels? just mention
L=[g for g in P if re.search('Librarian',g.name)]
for g in L: print(g.name,g.d30,g.selfpub,'Cleaning' in g.tagset,g.tags[:12])
