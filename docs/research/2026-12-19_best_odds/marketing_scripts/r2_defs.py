import sys
sys.path.insert(0, r'C:\Users\Epic\Desktop\dragonfab\scripts\market')
import common as C
C.utf8()
G = [g for g in C.load() if g.selfpub]
print('selfpub', len(G), 'hits', sum(g.d30 >= 1000 for g in G))
ONLINE = {'Online Co-Op', 'Online PvP', 'Massively Multiplayer', 'Multiplayer', 'Co-op', 'PvP'}
tries = {
 '1 AR+2D+solo': lambda g: 'Action Roguelike' in g.tagset and '2D' in g.tagset and not g.multi,
 '3 Incremental solo': lambda g: 'Incremental' in g.tagset and not g.multi,
 '3 Incr|Idler|Clicker solo': lambda g: bool(g.tagset & {'Incremental', 'Idler', 'Clicker'}) and not g.multi,
 '3b 3D+Incremental': lambda g: 'Incremental' in g.tagset and '3D' in g.tagset,
 '4 AR+multi': lambda g: 'Action Roguelike' in g.tagset and g.multi,
 '5 FP+OnlineCoop': lambda g: 'First-Person' in g.tagset and 'Online Co-Op' in g.tagset,
 '5 FP+multi': lambda g: 'First-Person' in g.tagset and g.multi,
 '5b Co-op+FP': lambda g: 'Co-op' in g.tagset and 'First-Person' in g.tagset,
 '6 Cleaning': lambda g: 'Cleaning' in g.tagset,
 '7 FMV': lambda g: 'FMV' in g.tagset,
}
for k, f in tries.items():
    S = [g for g in G if f(g)]
    print(k, sum(g.d30 >= 1000 for g in S), '/', len(S))
