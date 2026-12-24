# The hand: the built game, one step at a time

For someone who can only write files and look at pictures. Between commands the game stands completely still, however long that takes. It plays on its own test progress file inside the folder; the designer's save, window and volume settings are not touched. Made in `unity/Assets/Scripts/Game/Test/ClimbHand.cs`.

## Start

```
unity/Build/MaskClimb/MaskClimb.exe -hand C:/somewhere/hand1 -dev
```

- Start it in the background, with a full path for the folder. `-dev` is optional: F8 opens the cheats (start at any floor, no damage).
- `-handsave <file>` begins the older climb from a copy of that progress file instead of a new player's, `-roadsave <file>` the road: `{"Paper":96,"Fights":7,"Won":3,"Steps":[2,3,0,0,0,0,2,0,0,0]}` (`Won`: so many fights of the road; `Steps`: how often each mask was made stronger, Ranger first, Fire second, Thorn fourth, Frost sixth, Stone seventh, Ram ninth). In the same order `Has` (1: he is his: Thorn, Frost and Ram only, the first three always are), `Arms` (1: owns the other weapon), `Holds` (1: has it in hand) and `Picks` (1 or 2: which skill he has chosen, from two steps on); `Team` and `Rest`: three numbers each, 0 Ranger, 1 Fire, 3 Thorn, 5 Frost, 6 Stone, 8 Ram; `Home`: all paper ever brought home (the tree's size; it blossoms at 100, 310 and 700, each time for one hero more than `Has` says he has). What is left out is as for somebody new; without `Home` the file counts as one from before the tree and is filled in from what he has.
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
casts it, and the strip shows the cast. On the road the blocks lie along y 636, the first at x 217, each 106 further, and the keys 1 to 9 press them too. Between two fights one is in the town: the sign "Fight 5 of 10" (660 594) starts the next fight (or Space). Whatever is gold is the next thing to do. "Heroes" or "Level up" under the three (258 689, or the key H) and a press on any hero (the three at x 100, 250 and 422, y 580; whoever stays at home at x 262, 446, 664 or 884, y 380) open the heroes' screen. Under the tree's flower hangs "Next hero" or, when it is open, "New hero" (740 288): a page with those who are not his yet, "Take" on each card; whom he takes is asked about at once, "Who stays home?", four cards side by side, "Stays home" on each (x 235, 505, 775 and 1045, y 530), the first one is the new hero himself. "Shop" (1120 478, from the third fight on): a page with the second weapons, the price on each card. The menu is at 1220 35, with "Earlier fights" in it; out of a page with "Back" at 1221 36 (or Escape). On the heroes' screen the six stand along the top (y 110, x 321, 459, 597, 773, 911, 1049), his blocks lie at the lower left (y 605, x 63, 150, 283, 399), his weapons beside them (x 545, 707, y 625), his two skills on the page at the right (y 481, x 917 and 1147), "Put Fire in the team" for whoever stays at home (y 619; it asks "Who stays home?" too), the one gold button under them (1032 670), "Back" is at 1221 36 (or Escape).

In the Old climb (menu, "Old climb", then "Play") they lie along y 610, the first at x 182, each 93 further. `play S` knows only that one: on the road it presses nothing.
