import sys; sys.stdout.reconfigure(encoding="utf-8")
import json,statistics as st,sqlite3
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
pool=json.load(open('pool.json',encoding='utf-8'))
tagmap=dict(c.execute("select appid,tags from small_hits_population where appid in (%s)"%','.join(str(p['appid']) for p in pool)).fetchall())
for p in pool: p['tags']=[t.strip() for t in (tagmap[p['appid']] or '').split(',')]
pool.sort(key=lambda r:-r['rev']); T=pool[:23]; B=pool[-46:]
s2=[eval(l) for l in open('shelf2.txt',encoding='utf-8')]
t2=dict(c.execute("select appid,tags from small_hits_population where appid in (%s)"%','.join(str(x[0]) for x in s2)).fetchall())
S=[dict(appid=x[0],rev=x[4],tags=[t.strip() for t in (t2[x[0]] or '').split(',')]) for x in s2]
n=len(S); T2=S[:n//4]; B2=S[n-n//2:]
cand=['Roguelite','Action Roguelike','Roguelike','Strategy','Action','Singleplayer','Real Time Tactics','Puzzle','Match 3','Tile-Matching','Deckbuilding','Roguelike Deckbuilder','Replay Value','Procedural Generation','Fantasy','Magic','Hand-drawn','Stylized','Colorful','Beautiful','Artistic','Cute','Cartoony','Cartoon','2D','Indie','Casual','Arcade','Combat','Difficult','Perma Death','Character Customization','Class-Based','Top-Down','Bullet Heaven','Bullet Hell','Hack and Slash','Tactical','Dark Fantasy','Relaxing','Mythology','Building','Base Building','Controller','PvE','Tower Defense','Auto Battler','Inventory Management','Dice','Turn-Based Combat','Turn-Based Tactics','Pixel Graphics','3D','Physics','Gambling','Score Attack','Time Manipulation','Mouse Only','Family Friendly']
def sh(g,t): return sum(t in r['tags'] for r in g)
print(f"{'tag':24s} poolTop/23 poolBot/46 | rtTop/{len(T2)} rtBot/{len(B2)}")
rows=[]
for t in cand:
    rows.append((t,sh(T,t),sh(B,t),sh(T2,t),sh(B2,t)))
for r in rows: print(f"{r[0]:24s} {r[1]:3d} {r[1]/23:5.0%} {r[2]:3d} {r[2]/46:5.0%} | {r[3]:3d} {r[3]/len(T2):5.0%} {r[4]:3d} {r[4]/len(B2):5.0%}")
# self-pub price medians
sp=[r for r in pool if r['selfpub']]
for p in sorted(set(r['price'] for r in sp)):
    g=[r['rev'] for r in sp if r['price']==p]
    print('selfpub price',p,'n',len(g),'median',st.median(g))
for lo,hi in [(4.99,7.99),(8,9.99),(10,14.99),(15,19.99)]:
    g=[r['rev'] for r in sp if lo<=r['price']<=hi]
    print(f"selfpub ${lo}-{hi}: n={len(g)} median={st.median(g) if g else None} 100+={sum(x>=100 for x in g)}")
