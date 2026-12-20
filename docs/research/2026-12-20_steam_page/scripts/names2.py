import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3,re
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
N=[(r[0],r[1],r[2],r[3]) for r in c.execute("select name,first_release_date,reviews_today,tags from small_hits_population where name is not null")]
N+=[(r[0],r[1],r[2],r[3]) for r in c.execute("select name,release_date,total_reviews,tags from games where name is not null")]
seen=set()
for pat in [r'\bink\w+',r'\w+mask\w*|\w*mask\w+']:
    print('PATTERN',pat)
    for n,d,rv,t in N:
        if re.search(pat,n.lower()) and n not in seen:
            seen.add(n); print(' ',n,d,rv,'| roguelike-tagged' if t and 'Rogue' in t else '')
