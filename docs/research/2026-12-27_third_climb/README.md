# A third climb that asks for the right three

Proposed on 2026-12-27, to the designer's "alrighty, what's next?". Nothing of it is built. State and reasons: `docs/PLANS.md`, "What next: a third climb that asks for the right three".

![raccoons in coats, boars from all sides, a giant who calls raccoons](three.jpg)

Three moments out of the real game with the three heroes of the designer's second climb (Stone, Hyena, Thorn, all level 10). Only the waves are new, strength set by eye.

| | waves tried | the old three after it |
|---|---|---|
| Raccoons in coats | 16 waves of one coat (3 raccoons), every third one with 3 loose ones; fast; `Strong` 4.6, `Crowd` 3 | won in 31 s, health 58, 100, 100 percent |
| Boars from all sides | 5 waves on the round deck, 18 to 24 Tadpoles and 1 to 3 Boars each | after 20 s 76, 31, 44 percent, 116 of 119 felled |
| A giant who calls raccoons | 16 Sprouts, then Thornheart; one coat to his help every 1.5 s | after 24 s 32, 70, 70 percent, 56 percent of the giant left |

One driven run each, a press every 1.5 s: a look, not a proof.

**How such a crowd is looked at without touching a file:** in Play put another `RoadStop` in the place of `RoadKits.Road[n]` by `execute_code`, then `RoadDrive.Run(..., number: n, start: <a copy of a progress with Climb = 0>)`. That compiler cannot pass the pairs of `Waves` and `Help`: set both fields by reflection (`typeof(RoadStop).GetField("Waves").SetValue(stop, (object)waves)`). Afterwards leave Play and call `EditorUtility.RequestScriptReload()`, so that nothing of it stays.
