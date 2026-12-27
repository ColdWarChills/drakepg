# The mosquito, the ninth hero: how to go on

Written on 2026-12-27, about 14:50, in the middle of the job (the usage limit stopped it). What a fresh chat needs and the code does not say.

## The words, and what is only Claude's pick

The designer, 2026-12-27, about 13:16: "so it's not the heroes that are stronger per say, ahving some stronger ofc is nice, but it's often about the combination. Also I'd like one speedy hero, with life steal on hits".

- Asked for: one speedy hero with life steal on hits; heroes that count by their combination.
- Claude's picks, not judged by the designer yet: a mosquito that fences; "whoever cannot hit back is free"; the drinking straw; the four talents; a sixth blossom at 3000.

## Where it stands

- Branch `claude/speedy-hero` (its folder: `git worktree list`, "third-climb"), on top of `60c1779d`. Not merged, not pushed. **Not to be merged as it is: the tree would offer a hero without a body.**
- Done: the rules and their tests (`6fbccce4`); room for nine heroes on the pages (`df5fee13`, compiles, not seen in Unity); figure, weapons, signs, cards (the commit "Art: the mosquito").
- Outside Unity the whole `ClimbRoad` set: 1,413 passed, 0 failed, 10 need Unity.
- Strength, only two fights for each crowd of climb 3 at level 10: Stone, Hyena, Thorn won 1, 2, 0 of 2; Stone, Hyena, Mosquito 2, 2, 2; Stone, Frost (sword), Mosquito 2, 2, 2; Ram (hook), Frost (sword), Mosquito 2, 2, 2; Ram (hook), Mosquito, Thorn 2, 0, 2.
- The eight old heroes in climbs 1 to 3: 152 of 155 fights the same to the last bit; the other three differed by the resisted pairs, which were then put back for the second climb. That comparison was not repeated. Expected now: differences only in climb 3, fights 4 to 10 (nine heroes can be resisted there, `RoadClimbs.Later`).
- **Not begun:** everything that shows him in a fight, his sounds, his words and signs on the pages, the heroes' page, the Unity run, the build.

## The hero in short

- Number 12, colour `c300ff` (light `e29bff`, shade `8a0fc0`, deepest `3f0a63`). Rapier: 5, 12, 26 stings a block. Straw (70 paper): drinks from the biggest one, also behind the crowd.
- The law: a block stings every one in sight that cannot hit back once more, for nothing. Held = ice, air, flat, dizzy, hook, line, nailed, on its back, under the bell, reeling .9 s after another hero stopped its blow, busy in a heap, fooled, struck the wrong way.
- Life: first himself, the rest fills his belly and goes in gulps to whoever has the smallest share left.
- Level 3: "Itch" (a single block's targets scratch 1.2 s, blocks of the OTHERS hit them twice as hard) or "Still thirsty". Level 7: "Slap" (a single block while the ring is gold: the big one hits itself, not giants) or "Drinks for all" (joined: 3.5 or 5 s every hit of all three gives health). Round block: a swarm.
- True partners: Frost with the sword, Ram with the hook, whoever stops a big one's blow, Thorn's Fresh sap, Fire through "Drinks for all". Little is seen with Frost's rod, Stone's pan, Thorn's seed bag, and none with the hare: never promise those.

## What the picture side gets from the rules

- `RoadCue` (at its end): Darts, Stung, Flurry, Feast, Fed, Itchy, Slapped, Treat; what each number means stands beside them. `RoadLook`: Sting, Straw, Swarm. `RoadFight.Flurries` (`Next` = whom the next sting is for), `Treat`. On a unit `Full` (belly 0 to 1), `Itches`, `Reels`, `Gather`, `Struck`, `Strike`.
- "Itch" paying off has no event: it is `RoadCue.Hurt` by another hero with Size over 0 on one with `Itches` over 0. Light that hero violet, one word ("Sore spot!").
- To check: whether `RoadCue.Blow` is sent for him at all.

## The body (`heroes.json`, 1000 px of the sheet = 200 px of the game)

- Beside the usual pieces: `wing`, `full` (the round belly, hangs where `back` does), `laugh` (the feasting head). From behind: wing (twice), back or full, far leg, leg, body, head or laugh, arm.
- Hips 70 px over his soles, shoulder 88 px over them and 12 px behind the hips, the rapier's point 187 px from the shoulder. His feelers reach about 43 px over 200 (`Ears`).
- Poses (`WAYS` in `scripts/climb_mosquito.py`; there everything is added to the lean, in `RoadPose` the arm's turn is absolute): hovering legs 13 and -7, wings 12 and -20; flying lean 35, legs 62 and 48, arm -22, wings 24 and -4; thrust lean 20, legs 52 and 30, arm -14, wings 30 and 0; sitting legs -66 and -78, back 24 to 30, wings -6 and -34; arm raised -62. Wings flutter 25 degrees either way, about 13 Hz.
- `full` grows about its pin from .33 to 1; below a belly of .05 the thin `back`.
- In the painted portrait the rapier must not point down more than about 40 degrees, he may hover at most 40 px higher.
- Traps: `RoadBody` takes "thrown and a laugh" for the hyena (restrict it to her number); `Portrait` has to draw the wings too; `RoadPose.Laughing` returns early for everybody but her.

## The flight, as worked out (new `Fx/RoadFly.cs`, sums only, like `RoadRide.cs`)

- At home he hovers 14 to 26 px over the road. At `Darts` he goes out over the front hero in a flat arc, touches exactly at `Gather` = 1, springs back with `Strike`, home in .2 to .25 s; if the next one comes before that he goes straight on, so among held ones he stays out by himself.
- The place is solved from the pose: the rapier's point about 10 px inside the target's `Heart`, arm at most 38 to 40 degrees down.
- A block with the rapier: his place chases the present sting (`1 - exp(-40 dt)`), then home in .25 to .3 s. Straw: he sits on the biggest one's head (`RoadFoe.Crest`), a small hop when `Next` changes, home with a big belly. Round block: he stays home, rapier raised, while the gnats fly.
- While he is out he is drawn over the crowd, one body with pale copies for .1 s, his shadow under him on the ground; **his health bar and words stay at his own place**, and `RoadScene.Clears` leaves him out.

## Effects and sounds (new `Fx/RoadFxMosquito.cs`, like `RoadFxHare.cs`)

- ONE violet line for the whole flight, from sting to sting in a zigzag, about 9 px wide, pale core and ink edge, a small cream star at each one stung, thinner from its start once he is home (pattern: `JumpStrip` in `Fx/MaskClimbJumps.cs`). At most 8 drops (`road_drop`) fly to him. About 14 gnats (`road_gnat_1`, `_2`) for the swarm.
- No numbers for his own stings. Health he gives: one drop from his belly, one green number a gulp; not Thorn's light and leaves. "Drinks for all" lies at the feet of all three like the fork's circle (`StepRound` in `RoadFxForks.cs`). "Feast!" lit in the giver's colour (`Gives`).
- Whoever scratches shakes, with a fat bump; a reeling big one shows the known stars, only when he is among the three; a slap is a big cream star at its face and a jerk.
- Sounds in `SfxSynth.cs`, names also in `SfxWarm.cs` ("slap" and "gulp" exist): a tick a little higher each time and an octave up on held ones, a slurp, a buzz. Nothing is made in the middle of a fight: all of it goes into the `Ahead` and `First` lists.

## Not drawn yet (the helper was stopped before it began)

- Nine drained monsters `road_dry_<sprout, tadpole, penguin, bandit, mossling, boar, toad, lurker, revenant>`: folded like an empty juice carton, crosses for eyes, about .62 as high and .6 as wide, feet in the middle of the lower edge, looking left, 2 px for a game px (small ones 3). And `road_bump`, a coral bump, flat below, about 34 x 26 game px. He can go into the game without them: they fall as they do now.

## Every place that still ends with the hare

- `Fx`: `RoadBody`, `RoadPose` (also `High`, `Low`, `Proud`), `RoadHero` (64, 80), `RoadScene` (17, 238, 330, 334, 374), `RoadFx` (`Ream`, `Light`, `Mark`, `Act`, `Hit`, `Dyed`, `First`, `Step`), `RoadFxArms` (`Paint`, `Ahead`, the stars), `RoadFxSneeze` (300), `RoadFoe` (the daze), `RoadFoeEnds` (`Fall`), `RoadNumbers` (`Words`).
- `Ui`: `RoadHue`, `RoadKit` (role, sign, ground, floor, key), `RoadTold` (every word; at most eight), `RoadSheet`, `RoadSkillSheet`, `RoadShape`, `RoadTownThing`, faces in `RoadResist`. `Screens/RoadHeroes.cs`, `RoadTown.cs`. The three old lists `MaskClimbHud.Fills`, `MaskClimbCuts.Lights`, `MaskClimbPayoff.MaskArtKeys`. `Editor/RoadDrive.cs`, `RoadYardDrive.cs`.
- The hare's commits show each of them once: `994f1919`, `44fe80e1`, `34fb64d8`, `f8a42715`.

## The heroes' page

- The helper there must become the partner of whoever is looked at (`RoadFight.PartnerOf`; for the mosquito Frost). Greeting: a crowd, Frost's block, then his. Rapier: the same with his block. "Itch": his single block, then another hero's that hits twice as hard. "Slap": a closing ring, his single block while it is gold. "Drinks for all": two joined, then a crowd.

## In this order

1. `RoadDoll`, `RoadPose`, `RoadBody`, `RoadFly`; then `RoadHue` and the lists; then the events in `RoadScene.Tell` and `RoadFxMosquito`; sounds.
2. Words, cards and the heroes' page.
3. Fresh viewers and code readers; pictures into Unity's folder (`scripts/unity_art.py`), the whole test set, the pages for nine looked at, smoothness, the Windows build.
4. The roadmap page here and on claude.ai (January says "worse and better" heroes: now "strong together"), CLAUDE.md (eight heroes, five blossoms), the log, the review page, merge, push.
