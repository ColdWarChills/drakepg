# Spec v2: Falling-Block Real-Time Combat (with Metered Slow-Mo)

*From `docs/gemini/blocks_test.md`, `docs/gemini/blocks_realtime_next.md`, and 3,600-fight 3-bot tuning (`Music/blocks_feel_test.html`). Every number is marked `[brief]` or `[pick]`.*

---

## 1. Column & Combat Loop Rules
1. **Column state:** Single vertical column, height `6` `[pick]`, starts each fight with `4` `[pick]` blocks.
2. **Bag draw:** Blocks come from a `9`-block shuffled bag (`3` of each of the hero's `3` `[brief]` equipped kinds) `[pick]`; reshuffled when empty.
3. **Live drop timer:** `1` `[pick]` block drops from the top every `3.0`s `[pick]` of fight time. If the column is at `6/6`, the incoming block is discarded `[pick]`.
4. **Runs & hits:** Touching blocks of the same kind link vertically up to a max playable run of `3` `[pick]`. Playing a run removes those blocks and blocks above fall down; newly touching matches link immediately `[brief]`. **Block plays (`1`/`2`/`3`-runs and Specials) never miss (`100%` hit `[brief]`); only weapon auto-attacks roll `90%` `[brief]`.**
5. **Controls (Mouse-first on PC, rebindable keys optional):** Primary PC controls are **Left-Click** any block/run, Special pill, Defend, or Potion, plus **Hold Right-Click or `Space`** for `20%` Focus Slow-Mo (Slow-Mo removes cursor-speed stress). Optional secondary scheme (rebindable in Options later, not required for the first Unity test): one key/pad button per kind (`Q/W/E` or `X/Y/B`) playing the lowest run (`Biggest` optional), Special (`R`/`RB`), Defend (`Shift`/`A`), Potion (`F`/`LT`), Focus hold (`Space`/`LB`), Pause (`P`/`Start`).
6. **Global cooldown (GCD):** Playing a run, Special, or Defend triggers a `0.45`s `[pick]` GCD. Potions (`+40` HP `[brief]`, `3` uses `[brief]`) have `0` `[pick]` GCD and `14.0`s `[pick]` item rest.
7. **Auto-attack:** Hero weapon swings automatically on its own timer (Section 3); manual plain Attack is removed in Real-Time `[pick]`.
8. **Monster cast bar:** Monster casts continuously (`7.6`s `[pick]` Thornheart Lash/Spore, `4.9`s `[pick]` Bark Hide, `4.9`s `[pick]` red wind-up on every `3`rd move `Root Crush` `[brief]`; `7.2`s `[pick]` Thornback Boar). `Root Crush` is telegraphed one move ahead `[brief]`.
9. **Defend & Guard:** Defend (`×0.4` `[brief]`) stays outside the column and lasts `2.2`s `[pick]`. Warrior's Guard shield lasts until the next enemy hit resolves (max `7.6`s `[pick]`).
10. **Metered Focus (Slow-Mo) & Flow:** Holding `Space` / Right-Click / `LB` slows fight time to `20%` `[pick]`. Focus pool is `3.0`s `[pick]` real time, drains `1.0`/s `[pick]` (locks at `0` until refilled to `0.35`s `[pick]`), refills `0.45`/s `[pick]` at normal speed plus `+0.8`s `[pick]` on any `3`-run or Special `[pick]`. Firing a `3`-run or Special at normal speed grants `+15%` `[pick]` **Flow** bonus damage/heal.
11. **Status ticks & former hit-chance statuses:** Burn (`0.3x` Fire `[brief]`), Poison (`0.25x`, ignores armor `[brief]`), and Spores (`5` `[pick]`) tick every `5.2`s `[pick]` (`1` status turn = `5.2`s `[pick]`, no stacks, keep longer `[brief]`). Former hit-chance effects: **Chill on hero** slows drops `-35%` (`3.0`s → `4.05`s `[pick]`); **Blind on hero** drops new blocks face-down for `1.5`s `[pick]`; **Smoke on hero** keeps `-40%` `[brief]` enemy hit chance; **Evasive monster (`-40%` `[brief]`)** gives `-40%` to weapon auto-attacks and `-30%` `[pick]` glancing damage on `1`-runs (`2`/`3`-runs & Specials still deal `100%`).

---

## 2. Block Kinds (1 / 2 / 3 Runs)
Attack run scaling: `0.26x / 0.63x / 1.15x` `[pick]` (`+47.4%` per block at `3` vs. three singles, inside `35–60%` `[brief]`). All block plays hit `100%` `[brief]`. Status chance: `0% / 50% / 100%` `[pick]` (Poison & Smoke: `25% / 65% / 100%` `[pick]`).
*Fault fixes built in:* Warrior Strike uses **Shock** (`+15%` all damage `[brief]`, **designer's call** vs. `Marked +30%` or changing Expose); Mage Wind uses **Weaken** (`-25%` enemy damage `[brief]`).

| Class | Kind | 1-Run | 2-Run | 3-Run |
| :--- | :--- | :--- | :--- | :--- |
| **Mage** (`120` HP `[pick]`, base `14` `[brief]`) | **Fire** | `0.26x` Fire `[pick]` | `0.63x` Fire, `50%` Burn (`15.6`s) `[pick]` | `1.15x` Fire, `100%` Burn (`15.6`s) `[pick]` |
| | **Wind** | `0.26x` Wind `[pick]` | `0.63x` Wind, `50%` Weaken (`10.4`s) `[pick]` | `1.15x` Wind, `100%` Weaken (`10.4`s) `[pick]` |
| | **Support** | Heal `8%` max HP `[pick]` | Heal `21%` max HP `[pick]` | Heal `42%` max HP + Defend `×0.4` (`2.2`s) `[pick]` |
| **Warrior** (`132` HP `[pick]`, base `18` `[brief]`) | **Strike** | `0.26x` weapon `[pick]` | `0.63x` weapon, `50%` Shock (`10.4`s) `[pick]` | `1.15x` weapon, `100%` Shock (`10.4`s) `[pick]` |
| | **Guard** | `0.18x` + `×0.65` shield `[pick]` | `0.44x` + `×0.48` shield `[pick]` | `0.82x` + `×0.35` shield + `100%` Weaken (`10.4`s) `[pick]` |
| | **Shout** | `+30%` `[brief]` dmg (`5.2`s) `[pick]` | `+30%` `[brief]` dmg (`10.4`s) `[pick]` | `+30%` `[brief]` dmg (`20.8`s) + Heal `25%` `[brief]` |
| **Rogue** (`124` HP `[pick]`, base `14` `[brief]`) | **Poison** | `0.18x`, `25%` Poison (`15.6`s) `[pick]` | `0.44x`, `65%` Poison (`15.6`s) `[pick]` | `0.82x`, `100%` Poison (`15.6`s) `[pick]` |
| | **Cut** | `0.26x` (`+50%` `[brief]` vs Psn) `[pick]` | `0.63x` (`+50%` `[brief]` vs Psn) `[pick]` | `1.15x` (`+50%` `[brief]` vs Psn) `[pick]` |
| | **Trick** | `0.18x`, `25%` Smoke (`5.2`s) `[pick]` | `0.44x`, `65%` Smoke (`10.4`s) `[pick]` | `0.82x`, `100%` Smoke (`15.6`s) `[pick]` |

---

## 3. Weapon Rules (Auto-Attack at 90% Hit + Column Hook)
- **Sword (Warrior):** Auto-strikes `0.26x` `[pick]` every `2.3`s `[pick]`. Any `3`-run deals `+15%` `[pick]` damage.
- **Dagger (Rogue):** Auto-strikes `2 × 0.15x` `[pick]` every `2.1`s `[pick]`. Playing a `1`-run shaves `0.55`s `[pick]` off the next block drop.
- **Staff (Mage):** Auto-bolts `0.27x` `[pick]` magic damage every `2.4`s `[pick]` and shaves `0.55`s `[pick]` off the next block drop.

---

## 4. Specials (1 per Class, 100% Hit)
Exact **top-to-bottom** 3-block sequence; gold bracket with clickable pill and hotkey `R` / `RB` (natural rate `1/27 ≈ 3.7%` `[pick]` per 3 draws).
- **Mage — `Firestorm` (`Fire → Wind → Fire`):** `1.60x` `[pick]` Fire, `100%` Burn (`15.6`s) + Weaken (`10.4`s).
- **Warrior — `Breaker` (`Shout → Strike → Guard`):** `1.48x` `[pick]` weapon + Defend `×0.4` `[brief]` (`2.2`s `[pick]`).
- **Rogue — `Ambush` (`Poison → Cut → Trick`):** `1.32x` `[pick]` weapon with `+50%` `[brief]` Cut bonus + `100%` Poison (`15.6`s `[pick]`).

---

## 5. On-Screen Words (Every String <= 14 Characters)
`Defend` (6) · `Potion` (6) · `Focus` (5) · `Slow-Mo` (7) · `Flow +15%` (9) · `Hold: Slow-Mo` (13) · `Special ready` (13) · `Fire` (4) · `Wind` (4) · `Support` (7) · `Strike` (6) · `Guard` (5) · `Shout` (5) · `Poison` (6) · `Cut` (3) · `Trick` (5) · `Firestorm` (9) · `Breaker` (7) · `Ambush` (6) · `Root Crush!` (11) · `Defend now!` (11) · `Blocked` (7) · `Combo +50%` (10) · `Shock +15%` (10) · `Weaken -25%` (11) · `Miss` (4) · `Full: lost` (10)

---

## 6. Twelve Test Cases (Given / When / Then)
1. **Bag balance:** Given empty bag for Mage, When `9` `[pick]` blocks are drawn, Then exactly `3` Fire, `3` Wind, `3` Support appear.
2. **Gravity merge:** Given column bottom-to-top `[Fire, Wind, Fire]`, When `W` (Wind) is pressed, Then middle `Wind` leaves and the two `Fire` blocks join into a `2`-run.
3. **Max run cap & lowest-run key:** Given `[Fire, Fire, Fire, Fire]` and `Lowest` key rule, When `Q` (Fire) is pressed, Then bottom `3` `[pick]` blocks fire as a `3`-run (`1.15x`) and `1` `Fire` remains.
4. **Overflow:** Given column at `6/6` `[pick]`, When `3.0`s `[pick]` drop timer fires, Then incoming block is discarded and count stays `6`.
5. **Mage 3-run Fire (100% hit):** Given Lv 5 Mage (`base 14` `[brief]`) vs. Thornheart (`magic armor 12` `[brief]`, `+25%` Fire `[brief]`) in Slow-Mo, When `3`-run Fire (`1.15x` `[pick]`) is played, Then hit never misses, deals `round(14 × 1.15 × 30/42 × 1.25) = 14` (`+47.4%`/block vs. three `0.26x` singles `9.75`), and `Burn` (`15.6`s) lands `100%`.
6. **Flow + Focus refill:** Given same Mage with Focus `1.5`s `[pick]` and Slow-Mo OFF, When `3`-run Fire is played, Then damage is `round(14 × 1.15 × 30/42 × 1.25 × 1.15) = 17` and Focus rises to `2.3`s `[pick]`.
7. **Focus lockout:** Given Focus `0.5`s `[pick]` with Slow-Mo held (`20%` `[pick]`), When `0.5`s real time passes, Then fight time advances `0.1`s, Focus hits `0.0`s, and Slow-Mo locks until Focus refills to `0.35`s `[pick]` (`0.78`s at `0.45`/s).
8. **Warrior Sword 3-run + Shock:** Given Lv 5 Warrior (`base 18` `[brief]`, Sword) vs. Thornheart (`weapon armor 4` `[brief]`) in Slow-Mo, When `3`-run Strike (`1.15x` `[pick]`, `+15%` Sword `[pick]`) is played, Then damage is `round(18 × 1.15 × 30/34 × 1.15) = 21` and `Shock` (`+15%` all damage `[brief]`, `10.4`s) lands `100%`.
9. **Rogue Poison + Cut combo:** Given Lv 5 Rogue (`base 14` `[brief]`) vs. Poisoned Thornheart (`weapon armor 4` `[brief]`) in Slow-Mo, When `2`-run Cut (`0.63x`, `+50%` `[brief]`) is played, Then hit never misses and deals `round(14 × 0.63 × 30/34 × 1.5) = 12`.
10. **Staff auto-attack (90% hit):** Given Mage with Staff (`2.4`s `[pick]`, `0.27x` `[pick]`) and `dropProgress = 0.6`s, When auto-attack rolls hit against Thornheart, Then damage is `round(14 × 0.27 × 30/42) = 3` and `dropProgress` advances to `1.15`s (`+0.55`s `[pick]`).
11. **Special (`Firestorm`):** Given Mage column top-to-bottom `[Fire, Wind, Fire]`, When `R` (`Firestorm`, `1.60x` `[pick]`) is pressed in Slow-Mo, Then all `3` blocks are removed, damage is `round(14 × 1.60 × 30/42 × 1.25) = 20`, and both `Burn` (`15.6`s) and `Weaken` (`10.4`s, `-25%` enemy dmg `[brief]`) apply `100%`.
12. **Root Crush + Defend window:** Given Thornheart casting `Root Crush` (`58` `[brief]`, `4.9`s `[pick]`) at `4.1`s, When hero presses `Defend` (`×0.4` `[brief]`, `2.2`s `[pick]`), Then hero takes `round(58 × 0.4) = 23` `[brief]` when it lands `0.8`s later.

---

## 7. Assumptions & Changes Outside the Brief
- **Intentional designer shift:** Real-Time (`3.0`s drops, live cast bars), metered `20%` Focus Slow-Mo (`3.0`s pool, `+15%` Flow bonus), and auto-attacking weapons replace Turn-Based pacing and manual plain Attack.
- **Pacing rescaling from v1:** v1 killed Thornheart in `20–30`s and Boar in `5`s; v2 slows drops (`3.0`s), enemy casts (`7.6`s / `4.9`s), and per-block power (`0.26 / 0.63 / 1.15x`) so all `3` classes hit the `10–20`s Boar and `60–120`s Thornheart bot targets (`200` fights each).
- **Numbers not in brief:** `0` DEX difference, Spores `5`/tick, `1` status turn = `5.2`s, Potion rest `14.0`s, Guard holds until next hit (`max 7.6`s), hero Lv 5 HP picks (`120 / 132 / 124`), Focus/Flow tuning constants.

---

## 8. Three Failure Modes & 20-Minute Playtest Signals
1. **Active-combat fatigue on easy mobs:** Real-time attention across `26–31` `[brief]` chapter 1 fights may tire grind-focused RPG players. *20-min signal:* players let auto-attack finish weak mobs untouched or ask for auto-resolve/relaxed mode.
2. **Controls friction (`< 2h` refund spike):** In `game_intel.db`, RTwP negative reviews have `34.1%` `< 2h` share and `11.4%` cite clunky controls (vs. `19.6%` / `3.1%` in turn-based). *20-min signal:* players mis-fire the wrong run with `Q/W/E` or miss `Root Crush` Defend timings because keys feel unclear.
3. **Slow-Mo / Specials under-used:** Either Focus drains dry on `Root Crush` or players ignore `Fire → Wind → Fire` in live flow. *20-min signal:* `< 1` Special per boss fight, Focus held `< 3%` or `> 60%`, or `> 25%` of `Root Crush` hits taken unblocked.
