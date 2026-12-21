import sys
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
exec(open(r'C:\Users\Epic\AppData\Local\Temp\claude\s\959257357673\scratchpad\mk\r2.py',encoding='utf-8').read().split("out = {}")[0])
ca={r[0]:r[1:] for r in con.execute('select appid,team_size_text,earlier_games_summary,has_earlier_hit,known_name_behind,known_name_reason,small_unknown_team from small_hits_club_a')}
for name,S in CANDS:
    if not name.split()[0] in ('3b','4','5','6','7'): continue
    H=sorted([g for g in S if g.d30>=1000],key=lambda g:-g.d30)
    print('\n==',name)
    for g in H[10:]:
        print('  ',g.name,g.d30,'|',ca.get(g.appid,'not in club A'))
    print('  top10 in club A:',sum(1 for g in H[:10] if g.appid in ca),'rest in club A:',sum(1 for g in H[10:] if g.appid in ca))
