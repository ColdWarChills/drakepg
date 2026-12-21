import sys, pickle, os
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
import common as C
P='games.pkl'
def get():
    if os.path.exists(P):
        return pickle.load(open(P,'rb'))
    G=C.load()
    rows=[{s:getattr(g,s,None) for s in C.Game.__slots__} for g in G]
    pickle.dump(rows,open(P,'wb'))
    return rows
class O:
    def __init__(s,d): s.__dict__.update(d)
G=[O(d) for d in get()]
S=[g for g in G if g.selfpub]
def rate(gs,lv=1000):
    k=sum(1 for g in gs if g.d30>=lv); n=len(gs); p,lo,hi=C.wilson(k,n); return k,n,p,lo,hi
def fmt(gs,lv=1000):
    k,n,p,lo,hi=rate(gs,lv); return f"{k}/{n}={100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f})"
