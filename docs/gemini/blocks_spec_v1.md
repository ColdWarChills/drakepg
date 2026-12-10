# Spec: Falling-Block Real-Time Combat (with Metered Slow-Mo)

*From `docs/gemini/blocks_test.md` and the designer's 2026-12-10 feel test (`blocks_feel_test.html`, 3/3 wins vs. The Thornheart across Mage, Warrior, Rogue). Every number is marked `[brief]` or `[pick]`.*

---

## 1. Column & Combat Loop Rules
1. **Column state:** Single vertical column, height `6` `[pick]`, starts each fight with `4` `[pick]` blocks.
2. **Bag draw:** Blocks come from a `9`-block shuffled bag (`3` of each of the hero's `3` `[brief]` equipped kinds) `[pick]`; reshuffled when empty.
3. **Live drop timer:** `1` `[pick]` block drops from the top every `1.4`s `[pick]` of fight time. If the column is at `6/6`, the incoming block is lost `[pick]`.
4. **Runs:** Touching blocks of the same kind link vertically up to a max playable run of `3` `[pick]`. Clicking any block plays its linked run (`1`, `2`, or `3` blocks), removes them, and blocks above fall down; newly touching matches link immediately `[brief]`.
5. **Global cooldown (GCD):** Playing a run, Special, or Defend triggers a `0.45`s `[pick]` hero GCD. Potions (`+40` HP `[brief]`, `3` uses `[brief]`) have `0` `[pick]` GCD.
6. **Auto-attack:** Hero weapon swings automatically on its own timer (Section 3); manual plain Attack is removed in Real-Time `[pick]`.
7. **Monster cast bar:** Monster casts continuously (`2.6`s `[pick]` normal moves, `2.0`s `[pick]` Bark Hide, `2.2`s `[pick]` red wind-up on every `3`rd move `Root Crush` `[brief]`). Next move after the current one is telegraphed when `Root Crush` is up next `[brief]`.
8. **Defend:** Always available outside the column `[brief]`; grants `×0.4` `[brief]` damage taken for `1.4`s `[pick]`.
9. **Metered Focus (Slow-Mo) & Flow:** Holding `Space` or Right-Click slows fight time (cast bars, drops, DoTs, auto-attacks, GCD) to `20%` `[pick]`. Focus pool is `3.0`s `[pick]` real time, drains `1.0`/s `[pick]` while held (locks at `0` until refilled to `0.35`s `[pick]`), refills at `0.45`/s `[pick]` at normal speed plus `+0.8`s `[pick]` on any `3`-run or Special `[pick]`. Playing a `3`-run or Special at normal speed (not in Slow-Mo) deals `+15%` `[pick]` **Flow** bonus damage/heal.
10. **Status ticks:** Burn (`0.3x` base Fire `[brief]`), Poison (`0.25x` base, ignores armor `[brief]`), and Spores (`8` `[pick]`) tick every `2.5`s `[pick]`. Statuses do not stack; re-applying keeps the longer remaining duration (`turns × 2.5`s `[pick]`) `[brief]`.

---

## 2. Block Kinds (1 / 2 / 3 Runs)
Base attack scaling: `0.8x / 1.9x / 3.5x` `[pick]` (`+45.8%` per block at `3` vs. three singles, inside `35–60%` `[brief]`). Status chance: `0% / 50% / 100%` `[pick]` (Poison: `35% / 70% / 100%` `[pick]`). Hit chance: `90%` `[brief]` (`100%` for self-heals/buffs `[pick]`).

| Class | Kind | 1-Run | 2-Run | 3-Run |
| :--- | :--- | :--- | :--- | :--- |
| **Mage** (`114` HP `[pick]`, base `14` `[brief]`) | **Fire** | `0.8x` Fire `[pick]` | `1.9x` Fire, `50%` Burn (`7.5`s) `[pick]` | `3.5x` Fire, `100%` Burn (`7.5`s) `[pick]` |
| | **Wind** | `0.8x` Wind `[pick]` | `1.9x` Wind, `50%` Expose (`5.0`s) `[pick]` | `3.5x` Wind, `100%` Expose (`5.0`s) `[pick]` |
| | **Support** | Heal `10%` max HP `[pick]` | Heal `24%` max HP `[pick]` | Heal `42%` max HP + Defend `×0.4` (`1.4`s) `[pick]` |
| **Warrior** (`130` HP `[pick]`, base `18` `[brief]`) | **Strike** | `0.8x` weapon `[pick]` | `1.9x` weapon, `50%` Expose (`5.0`s) `[pick]` | `3.5x` weapon, `100%` Expose (`5.0`s) `[pick]` |
| | **Guard** | `0.5x` + `×0.75` (`1.4`s) `[pick]` | `1.1x` + `×0.55` (`1.4`s) `[pick]` | `2.0x` + `×0.35` (`1.4`s) + `100%` Weaken (`5.0`s) `[pick]` |
| | **Shout** | `+30%` `[brief]` dmg (`2.5`s) `[pick]` | `+30%` `[brief]` dmg (`5.0`s) `[pick]` | `+30%` `[brief]` dmg (`10.0`s) + Heal `25%` `[brief]` |
| **Rogue** (`118` HP `[pick]`, base `14` `[brief]`) | **Poison** | `0.5x`, `35%` Poison (`7.5`s) `[pick]` | `1.1x`, `70%` Poison (`7.5`s) `[pick]` | `2.0x`, `100%` Poison (`7.5`s) `[pick]` |
| | **Cut** | `2 × 0.4x` (`+50%` `[brief]` vs Psn) `[pick]` | `2 × 0.95x` (`+50%` `[brief]` vs Psn) `[pick]` | `2 × 1.75x` (`+50%` `[brief]` vs Psn) `[pick]` |
| | **Trick** | `0.5x` + Smoke `-40%` `[brief]` (`2.5`s) `[pick]` | `1.1x` + Smoke `-40%` `[brief]` (`5.0`s) `[pick]` | `2.0x` + Smoke `-40%` `[brief]` (`7.5`s) `[pick]` |

---

## 3. Weapon Rules (Auto-Attack + Column Hook)
- **Sword (Warrior):** Auto-strikes for `1.0x` `[brief]` every `2.0`s `[pick]`. Any `3`-run deals `+15%` `[pick]` damage.
- **Dagger (Rogue):** Auto-strikes `2 × 0.45x` `[pick]` every `1.6`s `[pick]`. Playing a `1`-run has `50%` `[pick]` chance to drop `1` extra block immediately.
- **Staff (Mage):** Auto-bolts for `0.75x` `[pick]` magic damage every `2.0`s `[pick]` and advances the next block drop timer by `0.4`s `[pick]` (replaces old `+2 MP` `[brief]` rule).

---

## 4. Specials (1 per Class)
Triggered by `3` consecutive blocks in exact **top-to-bottom** order; shown as a gold bracket with a top clickable pill (underlying blocks remain individually clickable). Natural random rate per `3` draws is `1/27` (`~3.7%` `[pick]`), rising when players clear middle blockers.
- **Mage — `Firestorm` (`Fire → Wind → Fire`):** `4.2x` `[pick]` Fire, `100%` Burn (`7.5`s) + Expose (`5.0`s).
- **Warrior — `Breaker` (`Shout → Strike → Guard`):** `4.0x` `[pick]` weapon + Defend `×0.4` `[brief]` (`1.4`s `[pick]`).
- **Rogue — `Ambush` (`Poison → Cut → Trick`):** `3.6x` `[pick]` weapon with `+50%` `[brief]` Cut bonus + `100%` Poison (`7.5`s `[pick]`).

### What a Build Changes Later (Summary)
| Lever | What It Changes |
| :--- | :--- |
| **3 Equipped Kinds** | Swaps which `3` block kinds fill the `9`-block bag and unlocks matching Specials |
| **Gear / Weapons** | Auto-attack speed, power, lifesteal/heal-on-swing, or extra block-drop triggers |
| **Perks** | Max Focus pool, Focus refill rate, Flow `+15%` bonus, or starting column size |

---

## 5. On-Screen Words (Every String <= 14 Characters)
`Defend` (6) · `Potion` (6) · `Focus` (5) · `Slow-Mo` (7) · `Flow +15%` (9) · `Hold: Slow-Mo` (13) · `Special ready` (13) · `Fire` (4) · `Wind` (4) · `Support` (7) · `Strike` (6) · `Guard` (5) · `Shout` (5) · `Poison` (6) · `Cut` (3) · `Trick` (5) · `Firestorm` (9) · `Breaker` (7) · `Ambush` (6) · `Root Crush!` (11) · `Defend now!` (11) · `Blocked` (7) · `Combo +50%` (10) · `Miss` (4) · `Full: lost` (10)

---

## 6. Twelve Test Cases (Given / When / Then)
1. **Bag balance:** Given empty bag for Mage, When `9` `[pick]` blocks are drawn, Then exactly `3` Fire, `3` Wind, `3` Support appear.
2. **Gravity merge:** Given column bottom-to-top `[Fire, Wind, Fire]`, When middle `Wind` is played, Then `Wind` leaves and the two `Fire` blocks join into a `2`-run.
3. **Max run cap:** Given `[Fire, Fire, Fire, Fire]`, When bottom `Fire` is played, Then `3` `[pick]` blocks fire as a `3`-run (`3.5x`) and `1` `Fire` remains.
4. **Overflow:** Given column at `6/6` `[pick]`, When `1.4`s `[pick]` drop timer fires, Then the incoming block is discarded and count stays `6`.
5. **Mage 3-run math:** Given Lv 5 Mage (`base 14` `[brief]`) vs. Thornheart (`magic armor 12` `[brief]`, `+25%` Fire `[brief]`) in Slow-Mo, When `3`-run Fire (`3.5x` `[pick]`) hits, Then damage is `round(14 × 3.5 × 30/42 × 1.25) = 44` (`+45.8%`/block vs. three `0.8x` singles `30`) and `Burn` lands `100%` `[pick]`.
6. **Flow + Focus refill:** Given same Mage with Focus `1.5`s `[pick]` and Slow-Mo OFF, When `3`-run Fire hits, Then damage is `round(14 × 3.5 × 30/42 × 1.25 × 1.15) = 50` and Focus becomes `2.3`s `[pick]`.
7. **Focus lockout:** Given Focus `0.5`s `[pick]` with Slow-Mo held (`20%` `[pick]`), When `0.5`s real time passes, Then fight time advances `0.1`s, Focus hits `0.0`s, and Slow-Mo locks until Focus refills to `0.35`s `[pick]` (`0.78`s at `0.45`/s).
8. **Sword 3-run passive:** Given Lv 5 Warrior (`base 18` `[brief]`, Sword) vs. Thornheart (`weapon armor 4` `[brief]`) in Slow-Mo, When `3`-run Strike (`3.5x` `[pick]`, `+15%` `[pick]`) hits, Then damage is `round(18 × 3.5 × 30/34 × 1.15) = 64` and `Expose` lands `100%` `[pick]`.
9. **Rogue Poison + Cut combo:** Given Lv 5 Rogue (`base 14` `[brief]`) vs. Poisoned Thornheart (`weapon armor 4` `[brief]`) in Slow-Mo, When `2`-run Cut (`2 × 0.95x`, `+50%` `[brief]`) lands both hits, Then each hit deals `round(14 × 0.95 × 30/34 × 1.5) = 18` (`36` total).
10. **Staff auto-attack:** Given Mage with Staff (`2.0`s `[pick]`, `0.75x` `[pick]`) and `dropProgress = 0.6`s, When auto-attack hits Thornheart, Then it deals `round(14 × 0.75 × 30/42) = 8` and `dropProgress` advances to `1.0`s (`+0.4`s `[pick]`).
11. **Special trigger:** Given Mage column top-to-bottom `[Fire, Wind, Fire]`, When `Firestorm` (`4.2x` `[pick]`) hits Thornheart in Slow-Mo, Then all `3` blocks are removed, damage is `round(14 × 4.2 × 30/42 × 1.25) = 53`, and both `Burn` and `Expose` apply `100%`.
12. **Root Crush timing:** Given Thornheart casting `Root Crush` (`58` `[brief]`, `2.2`s `[pick]`) at `1.8`s, When hero presses `Defend` (`×0.4` `[brief]` for `1.4`s `[pick]`), Then hero takes `round(58 × 0.4) = 23` `[brief]` when it lands `0.4`s later.

---

## 7. Assumptions & Changes Outside the Brief
- **Intentional genre shift by designer during feel test:** Real-Time (`1.4`s block drops, live cast bars), metered `20%` Focus Slow-Mo (`3.0`s pool, `+15%` full-speed Flow bonus), and auto-attacking weapons replace Turn-Based pacing and manual plain Attack from the brief's "Settled for this test" list.
- **Numbers not specified in brief:** Hero/monster DEX difference (`0`, flat `90%` hit), Spores tick damage (`8`), status duration conversion (`turns × 2.5`s), Expose formula (`+25%` damage multiplier), cast bar durations (`2.6`s / `2.2`s / `2.0`s), GCD (`0.45`s), Defend window (`1.4`s), auto-attack speeds (`2.0`s / `1.6`s), and hero Lv 5 HP picks (`114 / 130 / 118` inside `110–135` `[brief]`).
- **Controller / keyboard bindings for Real-Time** are not in the brief (needs a clean mapping for selecting column runs, Defend, Potion, and holding Slow-Mo on gamepad/keys).

---

## 8. Three Failure Modes & 20-Minute Playtest Signals
1. **Active-combat fatigue on easy mobs:** `4–8` `[brief]` ordinary fights per zone under live timers can feel tiring compared to chill turn-based grinding. *20-min signal:* players let auto-attack kill weak mobs without clicking blocks, or report wanting a break between rooms.
2. **Focus meter either ignored or mandatory:** If `1.4`s drops feel too fast, players stall whenever Focus empties; if too slow, they never touch Focus. *20-min signal:* Focus held `< 5%` or `> 75%` of boss time, or `> 30%` of `Root Crush` hits taken unblocked.
3. **Specials stay accidental:** Under a live clock, players click `2`- and `3`-runs of one color and never intentionally sculpt `Fire → Wind → Fire`. *20-min signal:* `< 1` Special triggered per boss fight, or players say they only clicked it by luck when it lit up.
