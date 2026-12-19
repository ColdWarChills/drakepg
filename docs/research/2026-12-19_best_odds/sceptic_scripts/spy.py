# SteamSpy developer-page fetcher: cached, throttled ~1 req/s
import os, re, json, time, sys, random, urllib.request, urllib.parse, sqlite3
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
import common as C
from defs import *
CACHE='spycache'; os.makedirs(CACHE, exist_ok=True)
con=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
RAW={a:d for a,d in con.execute('select appid,developers from small_hits_population')}
SUF={x.rstrip('.') for x in C.SUFFIXES}
def split_devs(s):
    out=[]
    for p in [p.strip() for p in (s or '').split(',')]:
        if not p: continue
        if out and p.lower().rstrip('.') in SUF: out[-1]+=', '+p
        else: out.append(p)
    return out
def fn(name): return os.path.join(CACHE, re.sub(r'[^A-Za-z0-9]+','_',name)[:80]+'_'+str(abs(hash(name))%10**8)+'.json')
def fetch(name):
    import hashlib
    f=os.path.join(CACHE, hashlib.md5(name.encode()).hexdigest()+'.json')
    if os.path.exists(f): return json.load(open(f,encoding='utf-8'))
    url='https://steamspy.com/dev/'+urllib.parse.quote_plus(name)
    for attempt in range(3):
        try:
            req=urllib.request.Request(url, headers={'User-Agent':'Mozilla/5.0 (research script)'})
            html=urllib.request.urlopen(req, timeout=30).read().decode('utf-8','replace')
            break
        except Exception as e:
            html=None; time.sleep(5)
    time.sleep(1.1)
    if html is None:
        return None
    rows=[]
    for m in re.finditer(r'<a href=/app/(\d+)>.*?</a></td>\s*<td class="treleasedate"\s+data-order="([^"]*)">.*?</td>.*?<td data-order="([\d,]*)">', html, re.S):
        rows.append((int(m.group(1)), m.group(2), int(m.group(3).replace(',','') or 0)))
    d={'name':name,'url':url,'rows':rows}
    json.dump(d, open(f,'w',encoding='utf-8'))
    return d
if __name__=='__main__':
    random.seed(19)
    keys=['1 2D act-rogue solo','3 incremental solo','3b 3D+incremental','4 act-rogue with others','4b act-rogue+onlinecoop','5 FP+online?','5b coop+FP','6 cleaning']
    order=[]
    seen=set()
    def add(gs):
        for g in gs:
            if g.appid not in seen: seen.add(g.appid); order.append(g.appid)
    add([g for g in S if g.d30>=1000 and any(CANDS[k](g) for k in keys)])
    for k in keys:
        nh=[g for g in S if CANDS[k](g) and g.d30<1000]; random.shuffle(nh); add(nh[:120])
    add([g for g in S if g.d30>=1000])
    nh=[g for g in S if g.d30<1000]; random.shuffle(nh); add(nh[:700])
    json.dump(order, open('spy_order.json','w'))
    print('games to check',len(order), flush=True)
    for i,a in enumerate(order):
        for d in split_devs(RAW[a]): fetch(d)
        if i%50==0: print(i, flush=True)
    print('done', flush=True)
