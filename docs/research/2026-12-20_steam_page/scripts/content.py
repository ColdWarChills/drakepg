import sys; sys.stdout.reconfigure(encoding="utf-8")
import sqlite3
c=sqlite3.connect('file:C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db?mode=ro',uri=True)
for r in c.execute("select name,base_price_usd,reviews_d30,median_playtime_hours,playtime_sample_n,neg_short_content_pct,content_claimed_summary from small_hits_job6_content_floor where way_group like 'Gambling%' or way_group like 'Action rogue%' order by reviews_d30 desc"): print(r)
