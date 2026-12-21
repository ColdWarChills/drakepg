import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3,statistics as st,re
from collections import Counter
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
rows=c.execute("""select appid,name,first_release_date,base_price_usd,reviews_d30,reviews_today,tags,publishers,developers,languages_api,has_demo_api,short_description
from small_hits_population where is_pre2025_ea_grad=0 and base_price_usd between 4.99 and 19.99 and first_release_date between '2025-01-01' and '2026-11-17'""").fetchall()
odd={'Pinball','Match 3','Falling Blocks','Tile-Matching','Dice','Gambling','Typing','Rhythm','Puzzle','Deckbuilding','Roguelike Deckbuilder','Card Battler','Auto Battler','Inventory Management','Board Game','Physics'}
coop={'Online Co-Op','Co-op','Multiplayer','PvP','Local Co-Op','Massively Multiplayer','Local Multiplayer'}
bad={'Sexual Content','Nudity','Hentai','NSFW'}
S=[]
for r in rows:
    t=[x.strip() for x in (r[6] or '').split(',')]
    if ({'Action Roguelike','Bullet Heaven'} & set(t[:10])) and (odd & set(t)) and not (coop & set(t[:8])) and not (bad & set(t)):
        S.append(dict(appid=r[0],name=r[1],date=r[2],price=r[3],rev=r[4] if r[4] is not None else (r[5] or 0),tags=t,pub=r[7],dev=r[8],zh='Simplified Chinese' in (r[9] or ''),demo=bool(r[10]),sd=r[11] or ''))
S.sort(key=lambda r:-r['rev']); n=len(S)
print('shelf2 n',n,'median',st.median([r['rev'] for r in S]),'p75',sorted(r['rev'] for r in S)[int(n*.75)])
T=S[:n//4]; B=S[n-n//2:]
def selfp(r):
    p=[x.strip() for x in (r['pub'] or '').split(',') if x.strip()]; d=[x.strip() for x in (r['dev'] or '').split(',') if x.strip()]
    return (not p) or set(p)<=set(d)
print('top cut',T[-1]['rev'],'selfpub top',sum(map(selfp,T)),'/',len(T),'bottom',sum(map(selfp,B)),'/',len(B))
print('zh top',sum(r['zh'] for r in T),'/',len(T),'bottom',sum(r['zh'] for r in B),'/',len(B))
print('demo top',sum(r['demo'] for r in T),'bottom',sum(r['demo'] for r in B))
print('price med top',st.median([r['price'] for r in T]),'bottom',st.median([r['price'] for r in B]))
for r in S[:25]: print(r['rev'],r['name'],r['date'],r['price'],'self' if selfp(r) else 'pub','|',', '.join(r['tags'][:8]))
ct=Counter(t for r in T for t in r['tags']); cb=Counter(t for r in B for t in r['tags'])
print('\nTOP-quarter tag counts (any position), with bottom-half count:')
print([(t,ct[t],cb[t]) for t,_ in ct.most_common(45)])
json_out=[(r['appid'],r['name'],r['date'],r['price'],r['rev']) for r in S]
open('shelf2.txt','w',encoding='utf-8').write('\n'.join(map(str,json_out)))
# names
print('\nNAMES in population (2025-26, all prices):')
allnames=[r[0] for r in c.execute("select name from small_hits_population")]+[r[0] for r in c.execute("select name from games")]
for w in ['mask','climb','ink','inkmask','spire','masque','wash','brush']:
    hits=[x for x in allnames if re.search(r'\b'+w,x.lower())]
    print(w,len(hits),hits[:25])
