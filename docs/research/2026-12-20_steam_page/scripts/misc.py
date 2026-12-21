import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3,json,html
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
L=[len(html.unescape(r[0])) for r in c.execute("select short_description from small_hits_population where short_description is not null")]
L.sort(); n=len(L)
print('short desc n',n,'max',L[-1],'p99',L[int(n*.99)],'p50',L[n//2],'over300',sum(x>300 for x in L),'over320',sum(x>320 for x in L))
print('top lengths',L[-10:])
pool=json.load(open('pool.json',encoding='utf-8'))
ids=[p['appid'] for p in pool]
q="select appid,has_ai_disclosure from steam_ai_disclosures where appid in (%s)"%','.join(map(str,ids))
ai=dict(c.execute(q).fetchall()); print('ai coverage',len(ai),'of',len(ids))
srt=sorted(pool,key=lambda r:-r['rev']); top=set(r['appid'] for r in srt[:23]); bot=set(r['appid'] for r in srt[-46:])
print('ai top',sum(1 for a,v in ai.items() if a in top and v),'/',sum(1 for a in ai if a in top),' bottom',sum(1 for a,v in ai.items() if a in bot and v),'/',sum(1 for a in ai if a in bot))
q="select appid,screenshot_count,trailer_count from games where appid in (%s)"%','.join(map(str,ids))
g=c.execute(q).fetchall(); print('games coverage',len(g))
import statistics as st
gt=[x for x in g if x[0] in top]; gb=[x for x in g if x[0] in bot]
print('screens top',[x[1] for x in gt],'bottom',[x[1] for x in gb]); print('trailers top',[x[2] for x in gt],'bottom',[x[2] for x in gb])
# median/quartiles of pool by age (released <=2026-06-30 vs later)
old=[r['rev'] for r in pool if r['first_release_date']<='2026-06-30']; new=[r['rev'] for r in pool if r['first_release_date']>'2026-06-30']
print('age split: to 2026-06-30 n',len(old),'median',st.median(old),' later n',len(new),'median',st.median(new) if new else None)
# self-published pool share reaching 100 / 1000
sp=[r for r in pool if r['selfpub']]; pb=[r for r in pool if not r['selfpub']]
for lab,g2 in [('self',sp),('pub',pb)]:
    print(lab,len(g2),'median',st.median([r['rev'] for r in g2]),'100+',sum(r['rev']>=100 for r in g2),'1000+',sum(r['rev']>=1000 for r in g2))
