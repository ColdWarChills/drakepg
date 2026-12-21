from a1 import *
KNOWN={3405340:'Megabonk: dev cites earlier games (study hand label)',4001890:'How to Fish: backed by Landfall (study label)',3949040:'RV There Yet?: ex-Coffee Stain founders (study label)',1631270:'StarRupture: Creepy Jar, Green Hell',1757300:'Jump Space: ex-Mojang/Hazelight founders (study label)',2827200:'MIMESIS: Krafton studio',5133900:"Can 'Em All: YouTuber with ~641k subscribers (study label)",2087540:'Escape from Playtime: Poppy Playtime spin-off',1597080:'Killer Bean: film franchise',4317690:'Crimson Moon: ProbablyMonsters (ex-Bungie CEO, $499M raised)',2436940:'Sephiria: Team Horay, Dungreed 2018',4244510:'Pratfall: founders of Massive Miniteam (Oddsparks)',958520:'33 Immortals: Thunder Lotus',2272540:'FBC: Firebreak: Remedy, Control licence',2879840:'Escape Simulator 2: sequel',2315050:'We Were Here Tomorrow: series',2235200:'Neon Abyss 2: sequel',2692990:"DON'T SCREAM TOGETHER: sequel",4286550:'Keep on Mining! - Worlds: sequel',1801520:'Zombieville USA 3D: series',1953230:'Whisper Mountain Outbreak: Toge Productions',3934270:'How Many Dudes?: Butterscotch Shenanigans',2747330:'Species: Unknown: Wanadev',3546610:'Wielders of the Essence: Lavapotion',4627110:'Fell & Sell: PlayWay group',3834090:'YAPYAP: BAPBAP earlier (study label)',4421010:'Bills Must Be Paid: earlier game (study label)'}
ca={a:s for a,s in con.execute('select appid,earlier_games_summary from small_hits_club_a')}
keys=['1 2D act-rogue solo','3 incremental solo','3b 3D+incremental','4 act-rogue with others','4b act-rogue+onlinecoop','5 FP+online?','5b coop+FP','6 cleaning']
def notfirst(g):
    s=ST.get(g.appid)
    caprior= g.appid in ca and not (ca[g.appid] or '').startswith('None on Steam')
    return (s and s['prior']) or caprior or g.appid in KNOWN
print('| kind | hits | hits with an earlier release, a known team, a sequel or a licence | hits left (first game, unknown team) | rate if only those count, same games | x |')
bh=[g for g in S if g.d30>=1000]
left_b=[g for g in bh if not notfirst(g) and ST.get(g.appid)]
for k in keys:
    gs=[g for g in S if CANDS[k](g)]; h=[g for g in gs if g.d30>=1000]; l=[g for g in h if not notfirst(g)]
    p,lo,hi=C.wilson(len(l),len(gs))
    print(f'| {NAMES[k]} | {len(h)} | {len(h)-len(l)} | {len(l)}: '+', '.join(g.name for g in l)+f' | {len(l)} / {len(gs)} = {100*p:.1f}% ({100*lo:.1f}-{100*hi:.1f}) | |')
chk=[g for g in bh if ST.get(g.appid)]
l=[g for g in chk if not notfirst(g)]
print('base hits checked',len(chk),'of',len(bh),'left',len(l),'-> scaled',len(l)/max(1,len(chk))*len(bh), 'rate',len(l)/max(1,len(chk))*len(bh)/len(S))
