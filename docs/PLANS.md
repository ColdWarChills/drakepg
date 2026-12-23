# Plans (not built yet)

The one list every chat works from. **Decided** = the designer agreed. **Proposed** = suggested, not approved yet. **Open** = needs an answer. Built work moves to `docs/IMPROVEMENTS_2026-10.md`.

Rewritten short on 2026-12-22, when the project was cut down to the mask climb. Everything that stood here before (the old RPG's plans, the pivot study, the mask climb's history step by step with every commit) is word for word in `docs/PLANS_OLD_2026-12-22.md`; entries closed earlier are in `docs/PLANS_ARCHIVE_2026-12.md`. Search those two, never read them whole.

What other people do (threads, repos, videos he brings), each idea with a verdict against our game, is kept in `docs/research/what_others_do.md`: a knowledge base, not plans. A line comes here only when he asks.

## Where it stands (2026-12-23)

- **The game is the mask climb.** A fight that never stops, played only through a row of mask blocks: click a block to cast it, joined blocks of one mask cast stronger. Three worn masks stand in a row; crowds come at them along one road from the side in climb 1, two in climb 2, three from all around in climb 3. A climb is 4 floors of 3 waves with a boss on floor 4 (the Thornheart, the Stormcoil, the Frostbinder). A run always begins at climb 1 and goes on, climb after climb and depth after depth, until it is lost. It pays ink; ink lights the next house on one road of 18 in the city under the tower. Unity 6 (6000.3.30f1).
- **Where:** the default branch and `codex/mask-climb` hold the same game. Unity work happens in the worktree `C:\Users\Epic\.codex\worktrees\mask-climb\dragonfab`, where the editor is open and the art and the build are; the main checkout has neither (`python scripts/unity_art.py` first).
- **He starts it:** the editor on that worktree's `unity` folder, Play (it opens on the title). **It is not in his Hub's list** (on 2026-12-23 the list had only `C:\Users\Epic\dk`, the old game with the hero and Defend, and he opened that): he adds it once (Hub, Add, Add project from disk), or a chat opens `Unity.exe -projectPath <that folder>` for him. Before saying "Unity is open on it", look at the title bar: `unity - ...` is this game, `dk - ...` the old one; or `play_climb.bat` in the worktree (the built game, with its own save).
- **Build:** `Drakepg.EditorTools.ProjectSetup.BuildMaskClimb(resultFile)` through the Unity MCP's `execute_code` (about 20 s), only when the editor is not in Play and `MaskClimb.exe` is not running; output `unity\Build\MaskClimb\MaskClimb.exe` (git-ignored). Last build: 2026-12-23, 05:43 (146.5 MB).
- **What he has played:** the three stages of 2026-12-22, that evening (climb 2 won in 91 s, climb 3 left on floor 3 with full health; `climbs-20261222-231412.jsonl`), and then his message of the next section. **Not seen by him:** everything built in the night after it (next section).
- **His progress file** `C:\Users\Epic\AppData\LocalLow\drakepg\drakepg\mask-climb-editor.json` is never written by a chat: a driven Play runs on a copy through `ClimbStore.Use(path)`, leaves the climb for the title before `ClimbStore.Use(null)`, and the file's sha256 is compared before and after. `MaskClimbDrive.FullRun(..., save: <copy>)` goes on from a copy of it, city and kept run and all. His F11 notes and play records are in the worktree's `unity/PlayLogs` (not in git, read only).
- **Not his play:** the built game's records of 2026-12-22 (`LocalLow\drakepg\drakepg\PlayLogs`, `climbs-20261222-143856` to `-145606`) are test starts that wrongly say `"driven":false`; later ones are marked. In the worktree's `unity/PlayLogs` two of the night are checks of Claude's that say it too: `climbs-20261223-014404` (lost after 6 s) and `climbs-20261223-052550` (won after 6 s, +117 ink).
- **Never commit in that worktree:** anything under `unity/ProjectSettings/`, `unity/Assets/UniversalRenderPipelineGlobalSettings.asset`, `unity/Assets/Settings/UniversalRP.asset`, `unity/Build`, `unity/PlayLogs`.
- **Another Unity project** (`C:\Users\Epic\dk`, the `unity-port` worktree, branch `codex/drakepg-design-review`, 48 changed and 44 untracked files) is not ours: never driven, refreshed or stopped. Its unsaved work and git-ignored tools are not in the backup.

## The night of 2026-12-22: punch, danger, cards, city, cheats, three critics (built, on trial, for him to judge)

- **His words** (about 23:15, before going to sleep): "Alright, so the city is still pretty weird. I'll be heading to sleep now so I want you to work over night. Having additional cards is still a little weird for me, seems like we are bloating our runs, though it does add to the roguelike genre. If analysis says thats the most reasonable thing to do financially, will be the best hook, sure we can have it. I still am missing that umpf that's in ball x pit like gameplay. City also is just confusing. Also we should add cheats ... I will want you to reiterate, make a subsession with a critic that has not seen anything and it to evaluate gameplay and game design."
- **The count** (`docs/research/2026-12-23_picks_and_punch.md`): cards do not sell a game by themselves (as many hits with as without), but builds are what players praise most, and "too few" is complained about 4 to 5 times as often as "too many". His feeling is right about the pace: 21 choices a run was twice BALL x PIT's. So cards stay, 9 a run.
- **What it is now** (all numbers and how it was made: the log, "2026-12-23"):
  1. **Punch.** The number on a block is how many hits the click makes. The shot leaps from monster to monster up the road into the crowd and back, each leap quicker and higher in pitch; hits that find nobody fly home and fill the big block. At a click every 1.1 s, a careful one makes 18 hits on the first floor and 75 to 95 on the last two (7 to 12 before, all run long); clicking every 0.6 s it is 10 to 15 and 38 to 67.
  2. **Danger you plan for.** One bigger monster of a wave comes behind a shield only a piece of three joined blocks breaks. Over it a small card shows as many joined cells, filled as far as the row reaches; the same card over a charge, with NOW! once it can be stopped. Bosses stand 6, 10 and 15 s and shut twice for their big move (they fell in a few seconds before).
  3. **Cards.** One choice of three after floors 1 and 3 and after each boss, 9 a run instead of 21; no doors, no ranks, none dealt twice in a row. After the first boss two of the three masks are **fused**: their blocks join and every hit does both. A mask won from a boss can be put on there and then.
  4. **City.** One road of 18 lights and one thing for sale at a time; only one thing burns gold, and that is what to press.
  5. **Cheats.** F8, or the word on the title, in the city and on the pause sheet: any floor or boss, all masks, cards, ink, no damage (the editor and `-dev` only; `play_climb.bat` has it on).
- **The critics** (each a session that had seen nothing and played the built game by itself, marks of 10):

  | | punch | what to click | danger | getting stronger | choices | city | looks | another run |
  |---|---|---|---|---|---|---|---|---|
  | 1, the game before the night | 9 | 5 | 4 | 6 | 5 | 6 | 8 | 7 |
  | 2, about 01:30, before its points were fixed | 7 | 5 | 3 | 6 | 4 | 4 | 8 | 5 |
  | 3, about 03:30, after them | 7 | 6 | 3 | 5 | 4 | 7 | 7 | 5 |

  Not better the second time: the crowd ran out on every floor, a click needed no thought, losing masks emptied the row, hits flew into nothing. Its "10 euros? No. The first three floors ask nothing of me." is what the shields, the fuller row and road, the hits that come home and the mask worn at once answer. What it would sell the game with: "take out one block, its neighbours slide together, and a small click sets up a huge one."

  The third: the city and "what to click" ended a point above where they began, the other six below. The shield's sign and the cells were understood ("ignored until the first boss, then sure"), so were pink, the dashed line and the ice block; **gold and orange misled** (gold was taken for "best click", orange for "click now"). Its hook is the same as the second's. Its "10 euros? Not today: I had beaten everything in 2:53." Its sessions, like the two before, start in this folder, so the notes of the project were there to read: not a cold look at the marks.
- **The third critic's points, sorted** (its report's order; what is small was fixed the same night, see the log):
  1. *The first run is won without trying* (2:53, two thirds of it on the autopilot that clicks the biggest piece once a second; that bot won all three climbs in 161 of 240 runs then, 136 now). **Proposed, for his hands first: F8, "Hard charges" (off).** The loudest sign of the fight costs nothing to ignore: a charge nobody stops takes 12 to 16 of a mask's 44 health in climb 1, but only 3 to 6 in climbs 2 and 3. Today stopping them wins nothing (a careful bot wins 178 of 240 runs when it stops four fifths of them, 186 when it stops a third); with the switch it does (160 against 123). It makes the price the same in every climb (`MaskClimb.HardCharges`; the red part of the mask's bar shows it before it lands; the climb still counts).

     | all three climbs won, of 240 runs | today | the switch |
     |---|---|---|
     | the biggest piece, once a second, stops a third | 136 | 100 |
     | careless, every 1.3 s, stops a third | 69 | 36 |
     | careful, stops a third | 186 | 123 |
     | careful, stops four fifths | 178 | 160 |

     It is fair by the count: in climbs 2 and 3 a joined pair lies in the row at NOW! for 83 to 99% of the charges. What no bot can say is how many a person stops. On his last two climbs (23:14) one charge and three swings landed in climb 2, one charge and nothing else in climb 3. Not switched on: climbs 2 and 3 were made softer after his lost evening of 2026-12-21.
  2. *Losing masks saves you.* True, and made that night: a broken mask's blocks are skipped so the row never stands empty, and what is left joins by itself. **Open:** skipping only while three blocks or fewer lie there changed nothing in the bots (34 of 55 against 38 of 56 in climb 3).
  3. *The run has no end.* After the third boss it goes on a depth deeper with all its cards, until it is lost. **Proposed:** the third boss ends the run, a depth is a new run from the city.
  4. *The longer a run, the less I plan.* The bots agree: 6 to 7 pieces to choose from in climb 1, about 3 in climbs 2 and 3, because the fused pair joins by itself.
  5. *The fight becomes a heap* (the last boss was not found in it). **Open.**
  6. *Gold does not mean "best click".* **Fixed:** one gold piece in the row, the click that makes the most hits now (it said "its mask's best size"). It rests while a charge runs in. Bots, all three climbs won: only ever gold 165 of 240 runs, mashing the biggest 136, planning 42 of 60, so it is a fair guide and does not play the game.
  7. *Orange comes before the moment it works.* **Fixed:** the row turns orange only while a click stops the charge; the first hint says "Wait for NOW!" until then.
  8. *Cards are sums, or nothing.* The second critic said it too: "a gold number picks for me". **Fixed:** a card shows no sum any more, only what one will see; each fusion says what it adds; when nothing is left to find the floor runs on, no empty cards (seen: F8, "Everything", climb 2 from floor 1 into climb 3 without a panel); the steps taken stand in YOUR CARDS.
  9. *All out is thrown away* on a floor's last second or a shut boss. **Open.**  10. *The town never asks me anything* (one thing for sale, seven presses). **Open.**
  Small ones it wrote on the way, **open:** Frost's and Ranger's blocks are both blue; pressing "Town" after a boss gives a choice first; whether "Town" ends the run is not said anywhere; a mask lit in the city was expected in the run that goes on, it joins with the next one.
- **Sixteen still pictures shown to two models that know nothing of the game** (Gemini Carbon and Neon, about 05:00, asked mark by mark; they saw no motion, judged no difficulty, gave no marks). Both read the core loop right (click a block, joined blocks are stronger, NOW! and orange stop a charge, gold is the biggest number) and named the right key on every picture of the city; both would play on after losing. What misled them and was small is fixed (the log, "After the cold look"). **Left, look and layout, his call:**
  - The number on a block is read as strength, never as hits.
  - NEXT stands left of the row while the blocks arrive at its right end.
  - The sheet after a boss carries nine things over the fight's own row; the three faces under "Wear it instead of" have no names; "Title" stands right beside "Climb on"; its light bar is of no use in the middle of a run.
  - A new mask that is not put on is asked about again in the city.
  - "0 of 18" beside three lit houses; the small row on the title reads as a leftover of the fight.
  - Two joined blocks of a mask that is strong alone say less than two singles (12 against 9 and 9): true, and nothing says why.
- **Changed after the third critic, so judged by nobody:** gold only on the biggest number; orange only while a click stops the charge; no sums on the cards, each fusion says what it adds; a found card says what it does; the number is pink when the click makes a chain; the word "All out" over its gauge; "ink" beside the price in the city; the "Hard charges" switch; and the six faults of the fresh reading (the log), which make the game a little harder than the one the critics played.
- **What only his hands can say:** whether it hits now; whether the shields make him plan or annoy him; whether nine cards and one fusion are the right amount; whether the city says what to press.
- **Known and left:** the card pool is as it was (11 row cards in the deal, some found by feats, and 3 steps a mask), so a second evening may repeat; the hover does not show Ram's shove; which road a shot takes is seen only on hover; the small mask on a joined block (the one that will help) is not explained, and it sits on its mask's longest piece, which nothing marks since gold means the most hits. Standing still for six seconds on a later boss floor loses the climb (a crowd that reaches the masks takes 18 of 44 a blow), with "Hard charges" on or off.
  The second shot of "Both barrels" is in the block's number but not drawn on hover. A floor with nobody left but a shield bearer goes on until three blocks join or All out comes: a bot that clicked every 0.12 s never got there. A gold block, a long chain and Echo multiply: under 2% of the clicks of a strong run say 400 hits or more (his own kept run holds these cards), and such a shot flies 3 to 4 s, the longest 9.
- **How far runs go** (bots, 32 runs, 10 lights lit, climbs won one after another): a block every 1.3 s, whichever: 100, 56, 16, 3, 0%; careful at 1.1 s: 100, 97, 88, 69, 66, 31, 3, 0%.
- **Tune with** (`scripts/maskclimb_bots/README.md`): `punch`, `boss`, `shield`, `row`, `out`, `honest`, `loss`, `far`, `lights`.
- **Where:** rules `Rules/MaskClimb.Jumps.cs` (the leaps), `.Shield.cs`, `.Fuse.cs`, `.Boss.cs`, `.Growth.cs` (the deal), `ClimbTown.cs` (the road of lights), `MaskClimb.Cheats.cs`; screens `Fx/MaskClimbJumps.cs`, `Ui/ClimbNeed.cs` (the card with the cells), `Fx/MaskClimbDoors.cs` (the choice), `Fx/MaskClimbRoom*.cs` (the city). Pictures of any state: `MaskClimbDrive.Stills`, `TownWalk`, `FullRun`.

## The three stages (built 2026-12-22, on trial: a "could be" of his)

- **His words:** "... Also we have multiple modes I think, early on it could be simillar to crusaders quest, later on it moves on to radial. Just a different mode/stage." He played them that evening and said nothing about them.
- One road more each climb, everything else the same: **climb 1** one road from the side as in Crusaders Quest, **climb 2** two roads round a lit pit seen from above, **climb 3** three roads from all around, no mask safe. Rules `Rules/MaskClimb.Roads.cs`, places `Fx/FieldPlan.cs`; F7 steps through them (the editor and `-dev`).
- **What only his hands can say:** whether the side road is the better start; whether three roads is the radial he meant, or the masks should stand in the middle.
- **A lost climb** shows who broke which mask and the one answer to it, the run's line with the best run on it, and one button: the town when the ink lights something, else "Climb again".

## The look: a paper light box (built 2026-12-22: "SKills look nicer")

- **His words:** "need better art direction and vfx. check how it looks and improve it, we want some unique and amazing paper like game visuals", then "SKills look nicer, but everything is still all over the place. Maybe there should be way more enemies coming from further away. Maybe even an isometric view might do us well here."
- **The direction (Claude's):** cut sheets stacked in tiers and lit from inside, darker toward the edges; paper cut-outs with a pale border, card thickness and real shadows; crowds out of the dark. **Each mask does one thing to the paper:** Ranger cuts, Fire burns, Necromancer punches lace, Thorn grows out of slits, Storm folds lightning, Frost snips a snowflake, Stone stacks slabs, Shell opens a fan, Ram creases, Fang claws. One, two and three blocks differ in kind. No grain, nothing that holds or slows the fight. The cream paper look of 2026-12-20 stays behind F5. No third look.
- **How:** `PaperLight.cs` (the light), `PaperStack.cs` and `.shader` (every cut shape), `PaperField.cs` (the places), `MaskClimbCuts.cs` (what each mask does), `MaskClimbFalls.cs` (how monsters fall). Art: `scripts/climb_papercut.py`, blocks `scripts/climb_paperblocks.py`, city `scripts/climb_town.py`.
- **Still open:** the title is the last painted screen; the icons on the row cards are flat (`Ui/RowCardArt.cs`).
- **Small job left:** the fight's own opening stands still for 275 ms behind the black. Put a `LoadLog.Time` round each step of `MaskClimbScreen.Enter`, as `MaskClimbRoom.Enter` has, and start the build with `-loadlog -framelog <file> 4 -framelogtown 5`: it names the slow step.

## Set aside in the code

- **Leaders** (`Rules/MaskClimb.Lead.cs`, `Rules/ClimbLeads.cs`: one mask leads and the row plays by its rule, ten ways, each earned by a deed) rest since the night: the first critic called one of them "the game plays itself", and fusion does the job inside a run. Code and saved fields stay. His words behind them: "I want to feel like I've earned new playstyles."
- **Doors, ranks, a leader's own card lines, thirteen dull row cards:** out of the deal, still in the code (the enum is saved, never reorder it).
- **Later, only if he likes the city (proposed):** a pocket for one block, seeing three blocks ahead, one climb a day, a second city district for the depths.

## Next, in this order (one job at a time)

1. **His play** of the build above, then his record in `unity/PlayLogs`.
2. **The title in the same paper look** (proposed): it is the last painted screen, and the first thing seen.
3. **New things to find** (proposed; both critics and the review of 2026-12-21 say it): second bosses for the three climbs, more row cards, more monster behaviours. On 2026-12-22 a careful bot had met everything after 41 minutes, under Steam's 2 hours (`dotnet bots.dll find`, which still counts things that left the deal since: teach it first).
4. **The demo** (climb 1 cut out of the run) and **the Steam page** with the art there is. Coming Soon in January or February 2027.

The clean-up's part C is done (`0e26d5ee`); still stale: `.claude/launch.json`, Vite's audit advisory, a few docs named in `docs/design_pack` and `what_others_do.md`.

## The clean-up (decided 2026-12-21)

- **His words:** "we built a lot that is not needed that should be backed up elsewhere and removed from project, leave only what is needed", and the same evening: "web game is not needed ... just abandon it, at least for now ... no need to 2x the work before we settle on the game". No chat builds anything for the web.
- **The backup, made and checked before anything was removed:** `C:\Users\Epic\Desktop\dragonfab_archive_2026-12-21` (about 6.5 GB, on the same disk as the project; `README.txt` lists what went where and how to get it back): a bundle of every branch with full history (use `..._before_removal.bundle`), copies of what git does not hold (review media, art tries, play notes, `Music/`), the old worktrees' loose files, and `inventory.md` (what the climb needs, file group by file group). No tag was pushed: five local branches were never published.
- **Done, all on `codex/mask-climb`** (details in the log, "Clean-up, part A" and "part B"): the old RPG and the prototypes out of the Unity code (C# from 354 files to 239, tests 462 of 465 pass), only the climb's pictures kept (737 to 67, the list is `scripts/unity_art_keep.txt`; the build 264 to 116 MB), seven old worktrees removed (their branches stay).
- **Left on purpose:** nine worktrees the Claude app made for its own chats (8.8 GB; they go through the app's own clean-up so those chats still open), Codex's `pivot-options-gpt` worktree, and `unity-port` (see above).
- **Still in the code because the climb uses it:** the Block effects family and its rules (the climb's payoff effects live inside `BlockEffects`), the `Paper*` renderer, `Fx`, `Sfx`, `Battle` and `Player` (through the play record and `MaskClimbStage.ClimbHero`), the doll hero. Splitting the climb's payoff out of `BlockEffects` would free thousands of lines and is real work: **proposed**, not started.

## Decided 2026-12-22 (his words: "no masks ar mandatory, see what makes most financial sense"; "go ahead dont ask questions")

The orchestrating chat decided these after three read-only sessions (design, market, schedule); each claim was checked against the code or the counted data before it went in.

- **The row is the game; no mask is mandatory.** No mask gates the row or a win: the starting three (Bow, Fire, Dead) plus the first-win prizes (Thorn, Storm, Frost, `ClimbSetup.Prize`) finish all three climbs without buying anything. A mask is a rule with a job and a best block size; its picture is the skin. Why: the counted tactics group shows masks as a look tag give no lift (1.7% against 1.5% reach 1,000 first-month reviews, n=2,310), and masks are the biggest build cost.
- **One run from title to ending.** Title, masks room, climb 1, climb 2, climb 3, the third boss as the ending, then an ending screen with the ink total. A lost climb goes back to the room with its ink kept. No new story text. Why: nothing ends today; no ending after climb 3 exists.
- **Price $12.99, not $9.99.** Self-published tactics games at $10 to $14.99 reach 150 first-month reviews 6.8% of the time, against 4.2% at $5 to $9.99 (n=498 and 1,511, counted). A correlation: recheck at the Coming Soon page.
- **Wishlists:** the 30,000 aim holds for 150 reviews, not for 1,000 (12 of 15 and 6 of 15 games). PAGE's "23k to 34k sales" rests on a copies-per-review figure the table does not support; it comes off the page.
- **Run length:** aim about 10 minutes for a person (three climbs take the bot about 5; the sessions guessed 6 to 12). A full-run bot check sets the gap; the hands decide later.
- **The design read's points still open:** ink rerolls, capped. Built 2026-12-22: depths that change the row, row cards, door choices, row cards found by feats. Standing: no book, act 1 is the demo; all around (his "really fun") is climb 3's stage now.
- **Correction:** the design read's "2 of 160 on climb 2" was before Defend left. After it (log, 2026-12-21) the middle bot wins 11 of 160 on climbs 2 and 3.

## Decided, in force

- **2026-12-20, the blocks stay, single-player first.** "we're not dropping such unique thing with blocks. also we can't host multiplayer, we don't have a spot for that. We doing something like slotbound, ball x pit etc. at first at least, single player game". The block row is not put through the market count again.
- **2026-12-20, what the game is and how we work.** "it's not match 3, since we will have some masks that are better as a single block spam, some better as 2block spam. Some are for tanking, some for physical damage, some for magical etc. it's in a way a puzzle, but more like ball x pit, where we look for the best build. No publisher will be involved. I will publish it and we will market it with your help ... stop arguing and suggesting anything so I would just accept ... A lot of these games win on visuals, I want that". So: masks differ by best block count and by job; no publisher; the look is where it has to win, and new ways to show the fight are tried by building them; Claude offers no lists of picks for him to accept.
- **2026-12-20, his pick after playing:** the all-around view with the paper look on ("seems like the best for now ... a real fun concept"); the fight opened in it, F1 to F4 stay. On 12-21: "is really fun, but it's difficult". Since 2026-12-22 all around is climb 3's stage, a step at a time ("Three stages").
- **2026-12-19, "No freezing like that ever."** A hit, a kill or a big effect never holds the fight still, and nothing slows by itself; the only time change is the one the player causes (holding the right mouse button).
- **2026-12-19, direction by numbers, every role asked** (project manager, marketing, designer) before a yes; making cost, 2D or 3D and sunk work are not arguments.
- **2026-12-21, from his play:** only the masks, no hero figure; the masks stand in a row and the nearest one is hit, marked ahead of time; monsters come as a stream, each at its own steady speed, nobody waits for a turn ("Need normal flow. Monsters can have different speeds, but it should be consistant"); a cast shows what it will hit before the click ("skills should be predictable and I should be able to use them to my advantage"); "this should be flawless" about slow-downs.
- **2026-12-21, Defend is removed** ("I agree, defend can be removed"). The fight is the block row alone.
- **2026-12-18, charms are dropped** ("okay, drop charms").
- **Standing:** the start is easy (a clumsy player wins climb 1 most of the time; climbs 2 and 3 keep their teeth); checks stay short (compile, one short run, up to three pictures); playable work is handed over as "press Play"; he skips text, so things are shown, not explained; the UI was clean flat cut paper until 2026-12-22 (now painted and dark, for him to judge, above).

## Proposed, his call (nothing built)

- **The design read of loop, progression and economy (2026-12-21, Gemini Carbon at high and Claude; brief and answer outside the repo).** Agreed by both, sums checked against `Rules/ClimbGrowth.cs`: everything ink buys costs 6,389 ink and is bought in about 2 to 3 hours; every different thing (3 bosses, 10 masks, 6 twists, armoured monsters) is seen in 1 to 1.5 hours, under Steam's 2-hour refund mark; a run is about 2 minutes with 3 picks that are all "a mask goes up a level"; depths 3 to 10 add only numbers; nothing is found inside a run; each mask's signature effect is the last and dearest mastery step; the wall right after the first win. Gemini's five: (1) the level cards replaced by about 35 cross-mask and block-row perks, signatures moved into each mask's base kit, a lead mask that gets more of the blocks; (2) the three climbs as acts of one 10 to 12 minute run of 12 floors, with a choice of doors after each floor; (3) one lane only, the all-around view cut; (4) ink buys masks, options and rerolls instead of health, the depths become switchable curses; (5) a book of about 40 feats with achievements, and act 1 as the demo; and no walkable town. Claude's read: (1), (2) and (4) hold, (2) is the cheapest because the content exists (start nearer 6 to 8 minutes and let his hands judge the length); (3) holds for climb 1 only ("Three stages"), he played the all-around view and called it really fun; the town is his own wish. Not checked: its claim about how Crusaders Quest hands a leader more blocks.
- **A story skin (his "maybe", 2026-12-20):** masks guarding a raccoon family from evil machines.
- **Another stage for the same row (his "we could even", 2026-12-19):** a brick breaker, a tower defence with the masks as turrets.
- **The Steam page** (`docs/research/2026-12-20_steam_page/PAGE.md`; the text, tags, picture and trailer plan are written): the name (Inkmask has no match on Steam; Mask Climb is free but buried), $12.99 (decided 2026-12-22, see above), Simplified Chinese and about nine languages at launch, the Coming Soon page in January or February 2027, Next Fest 14 to 21 June 2027 (registration closes 25 April, demo and page in review by 10 May), release July to September 2027, about 30,000 wishlists as the aim. Open before the page goes up: the capsule, five screenshots, the trailer, Steam's AI content rule, trademarks.
- **The critic review** (`docs/research/2026-12-21_critic/`): as it stands the game sits in the bottom half of its group, because after three to six wins nothing new happens. The run answers part of it (row cards, doors, endless rounds, depths that change the row, 2026-12-22); more monsters, bosses, twists and behaviours have no step yet.

## Open, not started

- **Left from the run:** Pause, Title, "Climb on" begins the climb again, so a bad climb can be retried for free; a run is about 4 to 5 minutes for three climbs on the bots, against the 10 aimed for a person; in the pictures the diver's near arm may open a gap as it winds up, climb 2's toad reads close to a recolour. **Never reorder `RowCard`** in `Rules/ClimbCards.cs`: its order is in the progress file (new cards go at the end).
- **Balance and feel.** Climb 1 stays easy on purpose (every bot wins it 98 to 100 times in 100); climb 2 is where a slow new player loses (a block every 2 s: 15 of 59), and that run pays for the first light. Careful play is hardly hit until climb 3: watch whether that bores him. Read his next play records (`climbs-<session>.jsonl`) before tuning further.
- **Signs still misread** (two outside looks at stills, 2026-12-21): the grey ring round a lifted monster (read as a blast radius and as a wind-up); the red ring on the mask hit next (read as alarm or low health). The other masks' cast previews show only who gets hit. (Answered 2026-12-22: the charge's colour against gold, the pills, the line under the row, the blue bar, the twist's bare name.)
- **The look:** streakier brush ends, lights on the figures, a ripple on big hits, a thick-paint filter (`docs/research/2026-12-20_look_techniques.md`); the title's lettering plain. Left for his eyes: the Thorn mask's human face beside the animal masks.
- **Frames:** about 32 ms as the cards open, 25 to 33 ms at a fight's very first frames and as a climb is won (the 7 to 22 ms of every new wave were the search for its places, `GiveSpots`, gone since 2026-12-23), a 19 to 20 ms frame on a fight's first hit, the title's first frame of about 440 ms.
- **Music and sounds:** heard by nobody yet; his ears decide (the tunes, the 50% start, the tap of each new block).
- **The design pack** (`docs/design_pack/game/`) still describes the old game: rewrite it for the mask climb before an outside reviewer gets it.
- **Later, his "not tonight" list:** more monster behaviours (a caster a pair interrupts, a status a single clears); more masks and cards; languages; hand-finishing the capsule, masks and bosses, and the AI note; a grace for clicks when the row slides; vertical sync as a first-start default; timing a real climb and a first hour; other players playing it.
- **Refused:** an automatic slow-down when a heavy hit comes (his rule: nothing slows by itself); pitching publishers (his decision).

## Still true from before (search `docs/PLANS_OLD_2026-12-22.md` for the words in quotes)

- **The market:** "Steam launch (research, 2026-10-26)" and "the plans checked against the designer's scraped data"; the two studies behind the pivot are `docs/research/2026-12-18_small_hits.html` and `docs/research/2026-12-19_best_odds/DECISION.md`.
- **His taste:** "The look list" (2026-12-08, flat cartoon stickers with a thick white rim), "easy to get in, difficult to master" (2026-11-28), "text can be skipped for now" (2026-11-28), "How to ask the designer" (2026-11-10).
- **Tools on his PC:** the picture setup, "ComfyUI 0.40 portable + Qwen-Image 2.1"; recorded sound takes, "Sounds (2026-11-28)"; "Effects made the way rustlab makes them" (2026-12-15).
