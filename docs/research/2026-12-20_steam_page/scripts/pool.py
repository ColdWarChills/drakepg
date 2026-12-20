import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3,statistics as st,re,json
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
q="""select b.appid,b.name,b.timing,b.structure,b.mechanic,p.base_price_usd,p.first_release_date,b.release_date,p.reviews_d30,p.reviews_today,
p.publishers,p.developers,p.tags,p.short_description,p.has_demo_api,p.languages_api,p.language_count_api,p.is_early_access,p.has_ea_tag,b.window_status,p.reviews_d30_method,p.pct_positive
from blocks_campaign b join small_hits_population p on p.appid=b.appid
where b.included=1 and p.first_release_date between '2025-01-01' and '2026-11-17' and p.is_pre2025_ea_grad=0"""
R=[dict(zip([d[0] for d in c.execute(q).description],r)) for r in c.execute(q)]
print('pool n',len(R))
nul=[r for r in R if r['reviews_d30'] is None]
print('d30 null n',len(nul),'max reviews_today among null',max(r['reviews_today'] or 0 for r in nul), 'methods',set(r['reviews_d30_method'] for r in nul))
for r in R: r['rev']=r['reviews_d30'] if r['reviews_d30'] is not None else (r['reviews_today'] or 0)
R.sort(key=lambda r:-r['rev'])
n=len(R); q1=n//4; half=n//2
top=R[:q1]; bot=R[n-half:]
revs=[r['rev'] for r in R]
print('median rev',st.median(revs),'p75',sorted(revs)[int(n*0.75)],'top-quarter cut',top[-1]['rev'],'bottom-half max',bot[0]['rev'])
print('real time', [(r['name'],r['rev']) for r in R if r['timing']=='real_time'])
print('date disagreements',[(r['name'],r['first_release_date'],r['release_date']) for r in R if r['release_date'] and r['first_release_date'][:4] not in r['release_date']])
OBJ=['dice','die','slot','reel','block','backpack','bag','ball','claw','tile','gem','card','chess','pinball','plinko','board','grid','piece','module','rune','spin','roll','match','inventory','wheel','machine','billiard','pool','sudoku','sigil','orb','dominoes','items','arrange']
GEN=['roguelike','roguelite','rogue-like','rogue-lite','deckbuilder','deck-builder','deckbuilding','auto-battler','autobattler','auto battler','rpg']
def feats(r):
    sd=(r['short_description'] or '').replace('&amp;','&')
    s1=re.split(r'(?<=[.!?])\s',sd.strip(),1)[0].lower()
    pubs=[x.strip() for x in (r['publishers'] or '').split(',') if x.strip()]
    devs=[x.strip() for x in (r['developers'] or '').split(',') if x.strip()]
    tags=[t.strip() for t in (r['tags'] or '').split(',')]
    return dict(
      selfpub = (not pubs) or set(pubs)<=set(devs),
      demo = bool(r['has_demo_api']),
      zh = 'Simplified Chinese' in (r['languages_api'] or ''),
      langs = r['language_count_api'] or 0,
      price = r['base_price_usd'],
      sd_chars = len(sd), sd_words=len(sd.split()),
      s1_object = any(re.search(r'\b'+w+r's?\b',s1) for w in OBJ),
      s1_genre = any(g in s1 for g in GEN),
      you = bool(re.search(r'\byou(r)?\b',sd.lower())),
      starts_name = sd.lower().startswith(r['name'].lower()[:8]),
      ea = bool(r['is_early_access'] or r['has_ea_tag']),
      top5=tags[:5], tags=tags)
for r in R: r.update(feats(r))
def share(g,k): x=sum(1 for r in g if r[k]); return f"{x}/{len(g)}"
def med(g,k): return st.median([r[k] for r in g])
for label,T,B in [('ALL',top,bot)]:
    pass
def compare(T,B,lab):
    print('\n==',lab,'top',len(T),'bottom',len(B))
    for k in ['selfpub','demo','zh','s1_object','s1_genre','you','starts_name','ea']:
        print(f"{k:12s} top {share(T,k):8s} bottom {share(B,k)}")
    for k in ['langs','price','sd_chars','sd_words']:
        print(f"{k:12s} top med {med(T,k)} bottom med {med(B,k)}")
    from collections import Counter
    ct=Counter(t for r in T for t in r['top5']); cb=Counter(t for r in B for t in r['top5'])
    print('top5 tags top:',[(t,ct[t],cb[t]) for t,_ in ct.most_common(14)])
    print('top5 tags bottom:',[(t,cb[t],ct[t]) for t,_ in cb.most_common(14)])
    ca=Counter(t for r in T for t in r['tags']); cba=Counter(t for r in B for t in r['tags'])
    diff=sorted(set(ca)|set(cba),key=lambda t:-(ca[t]/len(T)-cba[t]/len(B)))
    print('any-tag gap (top share - bottom share), best:',[(t,ca[t],cba[t]) for t in diff[:15]])
    print('worst:',[(t,ca[t],cba[t]) for t in diff[-15:]])
compare(top,bot,'all pool')
S=[r for r in R if r['selfpub']]; m=len(S)
print('\nselfpub n',m,'median',st.median([r['rev'] for r in S]))
compare(S[:m//4],S[m-m//2:],'self-published only')
# price bands
print()
for lo,hi in [(4.99,7.99),(8,9.99),(10,14.99),(15,19.99)]:
    g=[r['rev'] for r in R if lo<=r['price']<=hi]
    print(f"${lo}-{hi}: n={len(g)} median={st.median(g) if g else None} 100+={sum(x>=100 for x in g)} 1000+={sum(x>=1000 for x in g)}")
for p in sorted(set(r['price'] for r in R)):
    g=[r['rev'] for r in R if r['price']==p]
    if len(g)>=5: print('price',p,'n',len(g),'median',st.median(g))
json.dump([{k:v for k,v in r.items() if k not in('tags',)} for r in R],open('pool.json','w',encoding='utf-8'),ensure_ascii=False,indent=0,default=str)
print('\nTOP quarter list:')
for r in top: print(r['rev'],r['name'],r['first_release_date'],r['price'],'self' if r['selfpub'] else 'pub','|',r['short_description'][:110])
print('\nBOTTOM sample:')
for r in bot[:8]: print(r['rev'],r['name'],r['price'],'|',(r['short_description'] or '')[:110])
