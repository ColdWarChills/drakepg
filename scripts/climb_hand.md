# The hand: the built game, one step at a time

For someone who can only write files and look at pictures. Between commands the game stands completely still, however long that takes. It plays on its own test progress file inside the folder; the designer's save, window and volume settings are not touched. Made in `unity/Assets/Scripts/Game/Test/ClimbHand.cs`.

## Start

```
unity/Build/MaskClimb/MaskClimb.exe -hand C:/somewhere/hand1 -dev
```

- Start it in the background, with a full path for the folder. `-dev` is optional: F8 opens the cheats (start at any floor, no damage).
- `-handsave <file>` begins the older climb from a copy of that progress file instead of a new player's, `-roadsave <file>` the road: `{"Paper":96,"Fights":7,"Won":3,"Steps":[2,3,0,0,0,0,2,0,0,0]}` (`Won`: so many fights of the road; `Steps`: how often each mask was made stronger, Ranger first, Fire second, Thorn fourth, Frost sixth, Stone seventh, Ram ninth, Hyena eleventh). In the same order `Has` (1: he is his: Thorn, Frost, Ram and Hyena only, the first three always are), `Arms` (1: owns the other weapon), `Holds` (1: has it in hand) and `Picks` (1 or 2: which skill he has chosen, from two steps on); `Team` and `Rest`: three numbers each, 0 Ranger, 1 Fire, 3 Thorn, 5 Frost, 6 Stone, 8 Ram, 10 Hyena; `Home`: all paper ever brought home (the tree's size; it blossoms at 100, 310, 700 and 1200, each time for one hero more than `Has` says he has). What is left out is as for somebody new; without `Home` the file counts as one from before the tree and is filled in from what he has.
- The window is 1280x720 and need not be in front. The PC's own mouse and keys do nothing in it.
- It is ready when `out/000.txt` is there; `out/000.jpg` is the first screen: the town, the three standing before the great tree. A folder used before is moved aside to `before-<time>` first.

## Each step

1. Write `in/001.txt` (then `002`, `003`, ...), one command a line. Best under another name, then rename.
2. Wait for `out/001.txt`. It is written last: the seconds of game time that passed, then `ok` or what went wrong.
3. Look at `out/001.jpg` (the end, 1280x720) and `out/001_strip.jpg` (up to 12 moments, left to right, then down; only when half a second or more passed).

| Command | What it does |
|---|---|
| `move X Y` | the pointer goes there (pixels of the picture, from the top left) |
| `click X Y` | goes there and clicks the left button; 0.1 s |
| `rightdown` / `rightup` | holds / lets go of the right button (slow time) |
| `wheel N` | turns the wheel so many notches (1 to 20: nearer, -1 to -20: farther off) |
| `key NAME` | taps a key: `Escape`, `Space`, `Enter`, `1` to `9`, `F8`, `A` ...; 0.1 s |
| `wait S` | S seconds of game time (at most 120) |
| `play S` | plays by itself for S seconds (at most 40): the biggest piece about once a second, the first card. It stops at the end of a climb |
| `quit` | closes the game |

A line it does not understand is skipped and named in the out file. With no command for 30 minutes the game closes. Always end with `quit`.

## Example

```
move 640 610
wait 0.3
```
shows what the block under the pointer would hit. Then
```
click 640 610
wait 1.5
```
casts it, and the strip shows the cast. On the road the blocks lie along y 634, the first at x 336, each 76 further, and the keys 1 to 9 written under them press them too. After a fight a board stays until one presses: "Town" (153 540), "Heroes" (315 540) or the red banner (670 540).

Between two fights every page has the same strip along its top: Town (79 21), Heroes (187 21, or the key H), Shop (296 21, locked until three fights are fought), Recruit (405 21), Map (520 21), and at the lower right the red banner (1128 672, or Space in the town), which begins the next fight. A small green word under a place says that something can be done there. The menu is at 1232 21 on every page, "Back" on a page of cards at 1236 21 (or Escape); Escape or a right click leads from a page to the town.

- **Town:** a press on a hero (the three at x 110, 270 and 412, y 465; whoever is at home at x 752, 904 or 1056, y 470, a fourth one at 600 536) opens his page, one on the shop (1180 420) or the tree (700 330) theirs.
- **Recruit** (the tree): a gold button on the board at the right (1064 334) when a new hero can be chosen: cards with "Choose" (or "Take Thorn" when only one is left, 640 504). Whom one takes stands on the page "Heroes" at once, with the question "Who makes room?": "Replace" on each of the three (x 111, 527, 943, y 294), or "Not now" (1190 70).
- **Heroes:** on top the three of the team, the front one first, each with weapon and two talents (x 306, 722, 1138, y 187, 237, 287; a press leads to where it is changed) and "Swap" (x 111, 527, 943, y 294); below, whoever is at home, with "Put in team" (y 561, the first at x 107, each 177 further), then "Who makes room?" with "Replace" where "Swap" was and "Cancel" (1190 70). A press on somebody's picture opens his page: at the left his numbers, the gold "Level up" and "Put in team" or "Swap" (157 556), at the right three tabs, Skill (938 86), Weapons (1064 86) and Talents (1190 86). Weapons are rows (y 172, 277, 382, 487) with "Use" (1189, 23 higher).
- **Shop:** seven cards (x 142, 336, 530, 724 at y 215; 239, 433, 627 at y 515), the chosen one on the board at the right with "Buy" (1064 530), or "To the tree" for a hero who is not here yet (the same place).
- **Map:** ten heads, fight 1 at the lower left; a press chooses one, and a won one then has "Fight again" on the board at the right (1064 536).

In the Old climb (menu, "Old climb", then "Play") they lie along y 610, the first at x 182, each 93 further. `play S` knows only that one: on the road it presses nothing.
