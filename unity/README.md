# Mask Climb in Unity

Unity **6000.3.30f1**, URP with the 2D Renderer. How to play, build, test and run the bots is in the [main README](../README.md).

## Open

Unity Hub, Add, this `unity` folder. The first open unpacks packages and takes a few minutes. After a fresh clone run `python scripts/unity_art.py` from the repo's root first: `Assets/Resources/Art` is not in git.

## Layout

| Folder | What |
| --- | --- |
| `Assets/Scenes/Boot.unity` | The only scene: a camera and the `GameRoot`. |
| `Assets/Scripts/Rules` | `Drakepg.Rules`: the rules in plain C#, without Unity. The climb is `MaskClimb*.cs` and `Climb*.cs`. |
| `Assets/Scripts/Game/Core` | `GameRoot`, tweens (`Anim`), pictures by key (`Art`), saves, the play record (`PlayLog`). |
| `Assets/Scripts/Game/Screens` | The screens; the climb's fight is `MaskClimbScreen`, its progress file `ClimbStore`. |
| `Assets/Scripts/Game/Fx` | Effects, sounds and music. `MaskClimbStage` draws the climb's room and fighters. |
| `Assets/Scripts/Game/Ui`, `World` | UI Toolkit panels built in code; figures and the paper renderer. |
| `Assets/Editor` | The build (`ProjectSetup`), art import rules, the editor's bots (`ClimbStreamBot`), a driven Play (`MaskClimbDrive`). |
| `Assets/Tests/EditMode` | The tests. |
| `Assets/Resources/Data/game.json` | Data tables, written by `npm run export-data` from `src/data` (committed). |
| `Assets/Resources/Art` | The pictures on `scripts/unity_art_keep.txt`, made by `scripts/unity_art.py`. |

Design space: 1280x720 px, x right and y down; 100 px = 1 world unit, camera size 3.6.

## Local only

`Build/` (built games) and `PlayLogs/` (play records and notes) are git-ignored.
