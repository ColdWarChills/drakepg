from base import *
CANDS={
 '1 2D act-rogue solo': lambda g: 'Action Roguelike' in g.tagset and '2D' in g.tagset and not g.multi,
 '3 incremental solo': lambda g: 'Incremental' in g.tagset and not g.multi,
 '3b 3D+incremental': lambda g: 'Incremental' in g.tagset and '3D' in g.tagset,
 '4 act-rogue with others': lambda g: 'Action Roguelike' in g.tagset and g.multi,
 '4b act-rogue+onlinecoop': lambda g: 'Action Roguelike' in g.tagset and 'Online Co-Op' in g.tagset,
 '5 FP+online?': lambda g: 'First-Person' in g.tagset and 'Online Co-Op' in g.tagset,
 '5b coop+FP': lambda g: 'Co-op' in g.tagset and 'First-Person' in g.tagset,
 '5c online coop': lambda g: 'Online Co-Op' in g.tagset,
 '6 cleaning': lambda g: 'Cleaning' in g.tagset,
 '7 FMV': lambda g: 'FMV' in g.tagset,
}
