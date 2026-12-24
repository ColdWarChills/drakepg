# Mask Climb

A Windows game made in Unity 6 (6000.3.30f1). Three heroes, Stone, Fire and Ranger, go right along one road and strike by themselves; the blocks in the row under them are their skills, bigger with two and three joined. Paper falls from the monsters and is kept, won or lost; between two fights the three stand in a city, where it makes one of them stronger. Ten fights lie on the road, the fifth and the tenth against a giant.

The game before it, the mask climb (a climb of floors, a city between the climbs), can still be played: menu, "Old climb".

The project is still called `drakepg` inside Unity and in the save folder. Original names and art only.

## Play

- **In the editor:** Unity Hub, Add, the `unity` folder, open it, press Play. It opens in the city.
- **The built game:** double-click `play_climb.bat`. It has its own save, apart from the editor's.

After a fresh clone, make the game's pictures first (they are not in git): `python scripts/unity_art.py`. It needs Python with Pillow.

## Build

In Unity: menu Drakepg, Build Mask Climb (Windows), which runs `Drakepg.EditorTools.ProjectSetup.BuildMaskClimb`. Not while the editor is in Play or the built game is running. The game goes to `unity/Build/MaskClimb/MaskClimb.exe` (git-ignored, stays on the PC that built it).

## Tests

The EditMode tests, without opening the editor (close the project in Unity first):

```
Unity.exe -batchmode -nographics -projectPath <unity> -runTests -testPlatform EditMode -testResults <file.xml>
```

`Unity.exe` is the one of the version above; `<unity>` is the full path of the `unity` folder.

## Bots

`scripts/maskclimb_bots` plays the climb's rules without Unity running (it needs Unity installed for its compiler, and .NET 8). In Git Bash:

```
cd scripts/maskclimb_bots
./build.sh ../../unity/Assets/Scripts/Rules bots.dll
dotnet bots.dll stream
```

`stream` prints the wins of the skilled, learner and masher bots on climbs 1 to 3, 160 seeds each. More options are in its `README.md`. Run it after changing the climb's rules or numbers.

## Review page and codex

Needs Node; run `npm install` once.

- `review.bat`: every result of the work with its pictures; likes and notes are saved to `docs/review/notes.json`. Entries are added with `python scripts/review_add.py` (formats in `docs/review/README.md`).
- `codex.bat`: the same page on its Monsters tab, with the plans and notes beside it.
- `npm run typecheck` checks the page's and the data's TypeScript.
- `npm run export-data` writes `unity/Assets/Resources/Data/game.json` from `src/data` and `src/config.ts`. Run it after changing either.

## Where things are

| Folder | What |
| --- | --- |
| `unity/` | The game (`unity/README.md`) |
| `src/data`, `src/config.ts` | Data tables and numbers the game reads through `game.json` |
| `src/assets/art`, `art/` | Art sources and their prompts |
| `src/codex` | The review page and the codex |
| `scripts/` | Art, music, sound, review, bot and market tools |
| `docs/PLANS.md` | What is decided, proposed and open |
| `docs/IMPROVEMENTS_2026-10.md` | The log of what was built |
