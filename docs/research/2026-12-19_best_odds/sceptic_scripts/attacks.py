from defs import *
import sqlite3, json, statistics as st, collections, random
con=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
CATS={a:json.loads(c).get('supported_player_categoryids',[]) if c else [] for a,c in con.execute('select appid,categories_json from small_hits_population')}
for g in G: g.cats=set(CATS[g.appid])
ORDER=['1 2D act-rogue solo','3 incremental solo','3b 3D+incremental','4 act-rogue with others','4b act-rogue+onlinecoop','5 FP+online?','5b coop+FP','5c online coop','6 cleaning','7 FMV']
NAMES={'1 2D act-rogue solo':'1 today: 2D action roguelike, alone','3 incremental solo':'3 incremental, alone','3b 3D+incremental':'3b 3D + incremental','4 act-rogue with others':'4 action roguelike, with others','4b act-rogue+onlinecoop':'4b action roguelike + online co-op','5 FP+online?':'5 first-person + online co-op','5b coop+FP':'5b co-op + first-person','5c online coop':'5c online co-op, any','6 cleaning':'6 cleaning','7 FMV':'7 FMV films'}
BASE=sum(g.d30>=1000 for g in S)/len(S)
def row(name,gs,base=None,lv=1000):
    k,n,p,lo,hi=rate(gs,lv)
    b=base if base is not None else BASE
    return f"| {name} | {k} / {n} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f}) | {p/b:.1f}x |" if n else f"| {name} | 0 / 0 | - |"
def sec(t): print('\n### '+t)
