# Mask climb bots

Headless bots on `unity/Assets/Scripts/Rules/MaskClimb.cs` (no Unity, no Play), built with Unity's own compiler on .NET 8.

    cd scripts/maskclimb_bots
    ./build.sh ../../unity/Assets/Scripts/Rules/MaskClimb.cs bots.dll
    dotnet bots.dll 512                    # the table: mashA, mashB, plain, timing
    dotnet bots.dll 512 shield,plain       # pick bots
    DT=60 dotnet bots.dll 1 timing 12      # one seed at 60 FPS frames

- mashA: the largest group every 200 ms, ties to the left, singles when nothing else. No block, no slow time.
- mashB: the leftmost mask every 120 ms.
- plain: a pair or triple as soon as one exists, Defend when the cue shows, no timing; a single only on a full row or to open a floor.
- timing: the policy of `MaskClimbDrive` (Pick).
- shield: Defend on the cue, one click to open each floor, nothing else.

Each mask has its own health (`MaskClimb.Masks`); the table's health is their sum (102 when whole), and a second line gives wins by masks left and masks broken per climb.

Time is real time; the climb runs at the screen's floor 1 teaching rate. Same results as inside Unity on 48 checked runs (2026-12-19). `MaskClimbTests` pins eight seeds of a masher that runs in 1/60 s steps with no floor 1 slow-down, so its numbers differ from mashA on some seeds.
