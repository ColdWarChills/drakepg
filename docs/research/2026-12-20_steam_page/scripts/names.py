import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3,re
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
allnames=[(r[0],r[1],r[2]) for r in c.execute("select name,first_release_date,reviews_today from small_hits_population where name is not null")]
allnames+=[(r[0],r[1],r[2]) for r in c.execute("select name,release_date,total_reviews from games where name is not null")]
for w in ['mask','masks','climb','inkmask','ink','spire','masque','brush','wash','three masks','mask climb']:
    hits=[x for x in allnames if re.search(r'\b'+w+r'\b',x[0].lower())]
    print(w,len(hits),hits[:30])
