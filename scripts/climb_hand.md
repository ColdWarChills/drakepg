# The hand: the built game, one step at a time

For someone who can only write files and look at pictures. Between commands the game stands completely still, however long that takes. It plays on its own test progress file inside the folder; the designer's save, window and volume settings are not touched. Made in `unity/Assets/Scripts/Game/Test/ClimbHand.cs`.

## Start

```
unity/Build/MaskClimb/MaskClimb.exe -hand C:/somewhere/hand1 -dev
```

- Start it in the background, with a full path for the folder. `-dev` is optional: F8 opens the cheats (start at any floor, no damage).
- `-handsave <file>` begins from a copy of that progress file instead of a new player's.
- The window is 1280x720 and need not be in front. The PC's own mouse and keys do nothing in it.
- It is ready when `out/000.txt` is there; `out/000.jpg` is the first screen: the road, the three standing there. A folder used before is moved aside to `before-<time>` first.

## Each step

1. Write `in/001.txt` (then `002`, `003`, ...), one command a line. Best under another name, then rename.
2. Wait for `out/001.txt`. It is written last: the seconds of game time that passed, then `ok` or what went wrong.
3. Look at `out/001.jpg` (the end, 1280x720) and `out/001_strip.jpg` (up to 12 moments, left to right, then down; only when half a second or more passed).

| Command | What it does |
|---|---|
| `move X Y` | the pointer goes there (pixels of the picture, from the top left) |
| `click X Y` | goes there and clicks the left button; 0.1 s |
| `rightdown` / `rightup` | holds / lets go of the right button (slow time) |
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
casts it, and the strip shows the cast. On the road the blocks lie along y 636, the first at x 217, each 106 further, and the keys 1 to 9 press them too. Between two fights "Go" is at 1120 470 (or Space), the three cards' slots are at 240, 538 and 833, all at y 672, the menu at 1220 35.

In the Old climb (menu, "Old climb", then "Play") they lie along y 610, the first at x 182, each 93 further. `play S` knows only that one: on the road it presses nothing.
