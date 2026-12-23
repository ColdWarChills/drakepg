# Mask climb bots

Headless bots on the climb's rules (`unity/Assets/Scripts/Rules/MaskClimb*.cs` and `Climb*.cs`; no Unity, no Play), built with Unity's own compiler on .NET 8. The editor's bots (`unity/Assets/Editor/ClimbStreamBot.cs`) are compiled in: `stream` runs them, and those are the balance numbers in the log.

    cd scripts/maskclimb_bots
    ./build.sh ../../unity/Assets/Scripts/Rules bots.dll
    dotnet bots.dll stream                 # the editor's bots: skilled, learner, masher on climbs 1-3, 160 seeds each
    dotnet bots.dll 512                    # the table: mashA, mashB, plain, timing (the old fixed climb)
    dotnet bots.dll 512 mashA,plain        # pick bots
    DT=60 dotnet bots.dll 1 timing 12      # one seed at 60 FPS frames
    dotnet bots.dll 1024 tier=2            # a setup climb: tier 1-3, starters, twists drawn per climb
    dotnet bots.dll 1024 tier=1 worn=3,4,5 # wear Thorn, Storm, Frost (mask ids: Bow 0 Fire 1 Dead 2 Thorn 3 Storm 4 Frost 5)
    dotnet bots.dll 1024 tier=1 twist=Swarm  # one twist forced on floors 2-4 (None for no twist)
    dotnet bots.dll dump 1024 plain,timing > a.txt   # one line per seed, to diff two builds of the rules
    dotnet bots.dll 1024 click100 tier=1   # refused clicks with blocks in the row, by cause (rest, no leader, off screen)
    dotnet bots.dll 1024 tier=1 hp=1.3 refill=1   # setup climbs' health on top, quicker draw at 2 blocks or fewer

Whole runs, with the crowd (a cast a second, a person's pace):

    dotnet bots.dll runs 30 3 pace=1.0 hand=Any     # 30 runs of 3 climbs with one hand: Any (careless), Masher, Lights, Holder, Planner (careful), Gold (only ever the gold piece); says on which floor each climb is lost
    dotnet bots.dll leads 16 0 10                   # each leader (from, up to but not with) against the same masks without one
    dotnet bots.dll cards 16 0 21                   # each row card against none, the same kind of range
    dotnet bots.dll road 2 4 pace=1.0               # climb 2, seed 4, second by second: wave:small+bigger in the light|behind it/still to set off
    dotnet bots.dll runs 30 3 PackGap:1.4           # any number of the rules by its name; a list with commas (PacksPerWave:6,6,7,7)

The fight and the town of 2026-12-23 (hits, bosses, the city won back):

    dotnet bots.dll punch 40 pace=1.1               # what one click does, floor by floor: hits, monsters felled, hits a second, shots in the air
    dotnet bots.dll boss 24                         # how long each boss stands in the light and what it costs
    dotnet bots.dll feel 12 pace=1.3 hand=Masher,Any,Holder wear=3  # (wear=3: Thorn put on after the first boss; worn=0,3,2: those three from the start) has a click a reason: pieces in the row, what the best and a middling one fell, waits between waves, where small and big ones fall (0 = the masks), climbs won; wear=3 puts Thorn on after the first boss, lesson=1 is a first climb of all, master=1..3 gives the masks that many lasting steps, start=2..4 has all three begin at that level
    dotnet bots.dll loss 60 pace=1.3 hand=Any worn=4,2,0  # climbs 1 to 3 won, how low the health went, how the lost ones went down, how many clicks were lone blocks of masks best joined
    dotnet bots.dll loss 60 pace=1.1 hand=Holder turns=.8 RushHit:1.5,1.5,1.5  # the same by a hand that stops that share of the charges: how many land, is a pair in the row at NOW!; here at the old price of a charge
    dotnet bots.dll far 40 8 lit=6 dots=1 pace=1.3  # how far a run goes, so how many places it frees, with the first six won and one more dot on each mask worn
    dotnet bots.dll town 8 16 who=steady            # the city run after run: places free, dots bought, ink, fights won, minutes; learner, steady, good
    dotnet bots.dll honest 24                       # how true the hover is: who it said falls and did not
    dotnet bots.dll shield 40 pace=1.1              # shield bearers: how many, is a piece of three in the row as they come, how long the shield stays up
    dotnet bots.dll row 40 pace=1.1                 # how full the row is, floor by floor, and how often a mask is lost
    dotnet bots.dll out 90                          # what is left in the light and in the air as a floor ends
    dotnet bots.dll nan 60                          # no place or wind-up ever stops being a number

They run on every core and take half a minute to a minute: start one hand a call, not all at once. `runs` takes no `worn=` (it always plays the masks of the start); `loss`, `feel` and `far` do.

**Is waiting the best way to play?** `Holder` against `Picky` says it wins 26 more in 100 (22 to 30 on three sets of masks). The strongest hands found so far, one that may wait and one that never does, say 16 to 18 (12 to 25 on single sets, depths 2 and 3, a click every 1.3 s). They are not in here: `docs/research/2026-12-23_road_idea/lab.patch` puts them, and a `lab` command that plays any three masks at any depth, into a copy of the project (how: the README beside it).

- mashA: the largest group every 200 ms, ties to the left, singles when nothing else. No slow time.
- mashB: the leftmost mask every 120 ms.
- plain: a pair or triple as soon as one exists, no timing; a single only on a full row or to open a floor.
- timing: the policy of `MaskClimbDrive` (Pick); a floor that opens on a charger (Stampede) is opened with the smallest group.
- click100: the largest group every 100 ms on any floor being fought; counts clicks refused with blocks in the row.

In setup climbs the mashers click on through a wave's walk-in (no leader on screen yet); the others wait for one. Every bot also prints how much of the fight its row stood empty.

Between floors every bot strengthens `Worn[Floor % 3]`; `pick=<mask id>` strengthens that one mask every time (to level 4).

Each mask has its own health (`MaskClimb.Masks`); the table's health is their sum (132 when whole), and a second line gives wins by masks left and masks broken per climb.

Time is real time; the climb runs at the screen's floor 1 teaching rate. Same results as inside Unity on 48 checked runs (2026-12-19). `MaskClimbTests` pins eight seeds of a masher that runs in 1/60 s steps with no floor 1 slow-down, so its numbers differ from mashA on some seeds.
