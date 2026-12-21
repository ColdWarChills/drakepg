import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
print(list(c.execute("select way_group,count(*) from small_hits_club_a group by 1")))
for r in c.execute("select name,reviews_d30,way_group,art_style,hook_5s from small_hits_club_a where tags like '%Roguel%' order by reviews_d30 desc"): print(r)
