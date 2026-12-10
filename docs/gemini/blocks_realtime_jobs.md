# Real-Time Falling Blocks — Jobs 2 to 7 Report

*Companion to `Music/blocks_spec_v2.md` and `Music/blocks_feel_test.html`, answering `docs/gemini/blocks_realtime_next.md` in order. Every number is marked `[brief]` or `[pick]`.*

---

## Job 2: Control Mapping Table (Built into `blocks_feel_test.html`)

**Playtest finding (2026-12-10):** Mouse-first (**Left-Click** exact run/Special/Defend/Potion + **Hold Right-Click or `Space`** for Focus Slow-Mo) felt clearer than one-key-per-kind (`Q/W/E`) because clicking lets you pull an exact middle blocker without mapping colors to keys. Keep **Mouse + Slow-Mo** as the primary PC scheme; keep one-key-per-kind and gamepad bindings below as an **optional, rebindable** secondary scheme for later (lowest run default `[brief]`, biggest run optional `[pick]`).

| Action | Keyboard | Xbox Pad | Steam Deck |
| :--- | :--- | :--- | :--- |
| Kind 1 (Fire / Strike / Poison) | `Q` (or `1`) | `X` | `X` |
| Kind 2 (Wind / Guard / Cut) | `W` (or `2`) | `Y` | `Y` |
| Kind 3 (Support / Shout / Trick) | `E` (or `3`) | `B` | `B` |
| Special (when lit) | `R` (or `4`) | `RB` | `R1` |
| Defend (`×0.4`, `2.2`s `[pick]`) | `Shift` (or `D`) | `A` | `A` |
| Potion (`+40` HP, free) | `F` (or `5`) | `LT` (or D-Pad Up) | `L2` (or D-Pad Up) |
| Focus Slow-Mo (hold `20%`) | `Space` (or Right-Click) | Hold `LB` | Hold `L1` |
| Pause | `P` (or `Esc`) | `Menu` (`Start`) | `Menu` |

---

## Job 3: 3-Bot Simulation Results (`200` Fights Each = `3,600` Fights)

### Thornback Boar (`46` HP `[brief]`, hit `12` `[brief]`, armor `6 / 1` `[brief]`)
Target: `hands off` `>= 90%` win & `2×–3×` as long as `good`; `good` `10–20`s; class gap `<= 10` pts.

| Class | Bot | Win% | Avg Sec | Avg HP (wins) | 1 / 2 / 3 / Sp % | Focus% | Ratio vs `good` |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| Mage | `hands off` | `100.0%` | `31.8`s | `80` | `0 / 0 / 0 / 0%` | `0%` | `2.59×` |
| Mage | `plain` | `100.0%` | `14.0`s | `111` | `69 / 30 / 1 / 0%` | `0%` | — |
| Mage | `good` | `100.0%` | `12.3`s | `117` | `68 / 21 / 8 / 3%` | `0%` | `1.00×` |
| Warrior | `hands off` | `100.0%` | `30.4`s | `91` | `0 / 0 / 0 / 0%` | `0%` | `2.81×` |
| Warrior | `plain` | `100.0%` | `13.6`s | `123` | `71 / 26 / 2 / 2%` | `0%` | — |
| Warrior | `good` | `100.0%` | `10.8`s | `126` | `62 / 20 / 12 / 5%` | `0%` | `1.00×` |
| Rogue | `hands off` | `100.0%` | `27.4`s | `88` | `0 / 0 / 0 / 0%` | `0%` | `2.58×` |
| Rogue | `plain` | `100.0%` | `12.4`s | `112` | `71 / 26 / 1 / 1%` | `0%` | — |
| Rogue | `good` | `100.0%` | `10.6`s | `116` | `65 / 22 / 9 / 4%` | `0%` | `1.00×` |

### The Thornheart (`220` HP `[brief]`, armor `4 / 12` `[brief]`, weak Fire/Wind `+25%` `[brief]`)
Target: `hands off` loses; `plain` `60–80%`; `good` `>= 95%` in `60–120`s; class gap `<= 10` pts (`4.0` pts max achieved).

| Class | Bot | Win% | Avg Sec | Avg HP (wins) | 1 / 2 / 3 / Sp % | Focus% |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| Mage | `hands off` | `0.0%` | `33.4`s | — | `0 / 0 / 0 / 0%` | `0%` |
| Mage | `plain` | `71.0%` | `92.6`s | `54` | `71 / 29 / 0 / 0%` | `0%` |
| Mage | `good` | `100.0%` | `81.0`s | `103` | `49 / 27 / 21 / 4%` | `3%` |
| Warrior | `hands off` | `0.0%` | `37.3`s | — | `0 / 0 / 0 / 0%` | `0%` |
| Warrior | `plain` | `67.5%` | `75.1`s | `47` | `72 / 28 / 0 / 0%` | `0%` |
| Warrior | `good` | `100.0%` | `64.1`s | `102` | `44 / 27 / 24 / 5%` | `3%` |
| Rogue | `hands off` | `0.0%` | `34.1`s | — | `0 / 0 / 0 / 0%` | `0%` |
| Rogue | `plain` | `71.5%` | `66.8`s | `48` | `71 / 28 / 0 / 0%` | `0%` |
| Rogue | `good` | `100.0%` | `60.1`s | `94` | `46 / 26 / 23 / 6%` | `3%` |

**What changed from v1 to hit every target:**
1. Scaled block drop (`1.4`s → `3.0`s `[pick]`), enemy cast (`2.6`s → `7.6`s / `4.9`s `[pick]`), auto-attack power (`0.75–1.0x` → `0.26–0.30x` `[pick]`), and run power (`0.8/1.9/3.5x` → `0.26/0.63/1.15x` `[pick]`) to match the `10–20`s Boar and `60–120`s Thornheart targets.
2. Changed Rogue's Dagger `1`-run passive from `50%` extra block (which pushed Rogue `plain` to `89%`) to `-0.55`s `[pick]` next drop, and made `Trick` Smoke scale `25% / 65% / 100%` `[pick]` instead of `100%` on singles.
3. Made Warrior's `Guard` shield hold until the next enemy hit (`max 7.6`s `[pick]`) instead of expiring mid-cast (lifted Warrior `plain` from `16.5%` to `67.5%`).
4. Trimmed Mage `Support` `1`/`2`-run heals (`10/24%` → `8/21%` `[pick]`) so Mage `plain` landed at `71.0%` within `4.0` pts of Warrior and Rogue.

---

## Job 4: What Everything Old Becomes

| Old System (`[brief]`) | New Meaning or Removed | Designer's Call? |
| :--- | :--- | :---: |
| **INT** (`12 + 3×lv + 2×INT` MP) | Magic/element power + `+0.05`s `[pick]` max Focus per INT (replaces max MP) | Yes |
| **3 Mana Potions** | **Removed** — replace with `1` `[pick]` **Focus Vial** (`+3.0`s Focus & resets lockout) or drop entirely to `1` potion type | Yes |
| **4 of 113 gear pieces with MP line** | Re-map MP line to **Max Focus (`+0.4–1.0`s `[pick]`)** or **Flow (`+5–10%` `[pick]`)** | Yes |
| **1 Perk: MP back on combo** | Gives **`+0.6`s `[pick]` Focus** on any `COMBO` or `3`-run | No (straight map) |
| **Defend gives `+4` MP** | Defend blocking a hit gives **`+0.6`s `[pick]` Focus** (rewards clean `Root Crush` blocks) | Yes |
| **Inns & campfires refill MP** | Refill HP + full Focus (Focus also starts full every fight, so inns/campfires are HP + save/wake points) | No |
| **Staff gives `+2` MP per Attack** | Staff auto-bolt shaves **`0.55`s `[pick]`** off the next block drop | Locked in v2 |
| **DEX** (hit chance & dodge) | Scales **auto-attack speed** (`+1%` `[pick]` per DEX) + **crit chance** + **dodge vs. enemy swings** (block plays stay `100%` hit) | Yes |
| **30 statuses' turn lengths** | `1` old turn = **`5.2`s `[pick]`** of fight time (ticks every `5.2`s `[pick]`) | No |
| **Stun / Freeze** ("loses next turn"; bosses immune) | Pauses & resets the monster's current cast bar by **`4.5`s `[pick]`** (bosses stay immune `[brief]`) | No |
| **Enrage** (`15` hero turns / `30` boss turns) | Timer: **`75`s `[pick]`** on ordinary mobs, **`150`s `[pick]`** on bosses (`+50%` enemy dmg `[pick]`) | No |
| **`3`-turn rest after an item** | **`14.0`s `[pick]`** item cooldown bar on the Potion button | No |
| **"Every Nth move" (`22` monsters) & wind-ups (`7`)** | Exact same move counter driven by cast-bar completions; the `7` wind-ups get the red cast bar + `1`-move-ahead telegraph | No |
| **72 Skills / Skill Books** (`53` dmg, `5` heal, `12` buff; `24` = `8` elements × `3` classes) | **Option A — New Block Kind to equip (pick `3` of unlocked kinds):** directly uses the `24` elemental shapes (e.g. swap Fire for Ice/Energy) and creates build variety. *Cost:* needs clean 1/2/3 scaling + Special compatibility for every kind (`~12–18` kinds instead of `72` skills).<br>**Option B — Upgrade / Swap a Kind's `3`-Run + Unlock New Specials:** keeps `3` fixed class kinds simple, books add new `3`-run effects or new 3-block Special recipes (`Ice-Fire-Ice`). *Cost:* less visual variety in the column itself, and fewer reasons to carry `8` elements at once. | **Yes (biggest call)** |
| **Spire twists (`8` types)** | **More HP / Hits harder / Start status / Resists 1 element / No potions / Heals over time:** work unchanged in seconds (`5.2`s ticks). **Absorbs hits until broken:** `N` `[pick]` block plays or `3`-runs crack the shield (auto-attacks count `0` or `0.5`). **Enrages early:** enrage timer `75`s `[pick]` instead of `150`s. | No |

---

## Job 5: The First 40 Minutes, Per Class

Standing rule: one new thing at a time, shown, not explained `[brief]`. (`26–31` fights, Gate Guard at Lv 2 after `3` easy rooms, Thornheart at Lv 4–5 `[brief]`.)

### Mage
| Moment | What Appears | What the Player Sees |
| :--- | :--- | :--- |
| Room 1 (Fight 1) | **Auto-attack + 1-kind column (`Fire`)** | Staff fires auto-bolts on its bar; `Fire` blocks drop and auto-link into `×2`/`×3`. |
| Room 2 (Fight 2) | **Runs of `3`** | First `×3` gold frame snaps together (`Burn` + big burst); prompt pulses `Q` / `X`. |
| Room 3 (Fight 3) | **2nd kind (`Wind`)** | `Wind` joins the bag; pulling a single `Wind` visibly drops two `Fire` blocks into a `×2`/`×3` while applying `Weaken`. |
| Gate Guard (Lv 2) | **Defend vs. wind-up** | First red cast bar (`Defend now!`); pressing `Shift`/`A` shows `Blocked` and refills Focus. |
| Town / Forest 1 (Lv 2–3) | **3rd kind (`Support`)** | Book/reward adds `Support` (`E`/`B`); full 3-kind column active (`9`-block bag). |
| Forest 2 (Lv 3) | **Focus (Slow-Mo)** | First fast/elite forest enemy triggers a brief `Hold: Slow-Mo` badge on the Focus bar. |
| Forest 3 (Lv 3–4) | **Flow (`+15%`)** | Firing a `×3` at full speed pops a gold `Flow +15%` float on the hit. |
| Before Thornheart (Lv 4) | **Special (`Firestorm`)** | First time `Fire → Wind → Fire` aligns, the gold bracket + `R`/`RB` pill lights up automatically. |

### Warrior
| Moment | What Appears | What the Player Sees |
| :--- | :--- | :--- |
| Room 1 (Fight 1) | **Auto-attack + 1-kind column (`Strike`)** | Sword swings automatically; `Strike` blocks drop and link into `×2`/`×3`. |
| Room 2 (Fight 2) | **Runs of `3` (Sword `+15%`)** | First `×3` Strike triggers `Shock +15%` and gold flash; shows clear jump over singles. |
| Room 3 (Fight 3) | **2nd kind (`Guard`)** | `Guard` (`W`/`Y`) raises a visible shield icon that absorbs the mob's next swing. |
| Gate Guard (Lv 2) | **Defend vs. wind-up** | Red cast bar appears; either `Defend` (`Shift`/`A`) or a held `Guard` visibly cuts the heavy hit. |
| Town / Forest 1 (Lv 2–3) | **3rd kind (`Shout`)** | `Shout` (`E`/`B`) adds `+30%` damage buff (and `25%` heal on `×3`), completing the 3-kind column. |
| Forest 2 (Lv 3) | **Focus (Slow-Mo)** | Elite forest fight prompts `Hold: Slow-Mo` as the column nears `5/6`. |
| Forest 3 (Lv 3–4) | **Flow (`+15%`)** | Full-speed `×3` Strike pops `Flow +15%` + refills Focus bar visibly. |
| Before Thornheart (Lv 4) | **Special (`Breaker`)** | `Shout → Strike → Guard` lights the gold bracket + `R`/`RB` pill (hit + instant Defend). |

### Rogue
| Moment | What Appears | What the Player Sees |
| :--- | :--- | :--- |
| Room 1 (Fight 1) | **Auto-attack + 1-kind column (`Cut`)** | Daggers auto-hit twice per swing; `Cut` blocks drop and link into `×2`/`×3`. |
| Room 2 (Fight 2) | **Runs of `3`** | First `×3` Cut pops double-slash burst; Dagger `1`-run drop speedup visibly nudges the drop bar. |
| Room 3 (Fight 3) | **2nd kind (`Poison`)** | `Poison` (`Q`/`X`) turns enemy HP tint green; next `Cut` flashes `Combo +50%`. |
| Gate Guard (Lv 2) | **Defend vs. wind-up** | Red cast bar teaches `Defend` (`Shift`/`A`) timing to survive heavy hit. |
| Town / Forest 1 (Lv 2–3) | **3rd kind (`Trick`)** | `Trick` (`E`/`B`) adds `Smoke` (visible enemy `Miss` floats), completing the 3-kind column. |
| Forest 2 (Lv 3) | **Focus (Slow-Mo)** | Elite fight prompts `Hold: Slow-Mo` to line up `Poison` before `Cut`. |
| Forest 3 (Lv 3–4) | **Flow (`+15%`)** | Full-speed `×3` Cut pops `Flow +15%` alongside `Combo +50%`. |
| Before Thornheart (Lv 4) | **Special (`Ambush`)** | `Poison → Cut → Trick` lights the gold bracket + `R`/`RB` pill. |

---

## Job 6: Three Ways Against Real-Time Fatigue (No Decision Made)

1. **Auto-Resolve / Hands-Off Overlevelled Mobs:** Any ordinary monster `>= 2` `[pick]` levels below the hero either dies to auto-attack alone (`10–15`s `[pick]`, zero clicks needed) or gets a `1`-click **Quick Clear** / auto-play toggle (`plain` bot speed).
   - *Design cost:* Weakens the feel of returning to old zones and reduces practice with new block kinds on easy fights.
2. **Relaxed Mode Toggle (Options: Unlimited Focus / `50%` `[pick]` Fight Speed):** A permanent accessibility/chill toggle in Options where Focus has no drain (or combat runs slower), disabling only the `+15%` Flow bonus.
   - *Design cost:* Splits tuning feel between two paces; some players leave Relaxed on permanently and never experience the real-time pulse.
3. **Fewer, Richer Fights + Auto-Pilot Button Per Ordinary Fight:** Cut chapter trash count (`~35%` `[pick]` fewer trivial rooms) and offer an **Auto** toggle on non-boss fights that fires lowest runs while the player watches or steps in anytime.
   - *Design cost:* Changes room/pacing curves and risks making ordinary fights feel like filler unless rewards per fight are raised to match.

---

## Job 7: Market Data Re-Check (`game_intel.db`, `14` Lines)

1. **Database scope (`n=2,729` games with `>= 5` reviews):** Exact 1-hero real-time falling-block RPG has `n=0` direct clones; nearest shelf is paid non-turn-based **Auto Battler / RTwP / Real-Time Tactical Deckbuilder-RPGs** (`n=131` paid; `n=55` hits `>= 100` rev & `>= 75%`, `n=31` flops `5–30` rev).
2. **Nearest peers:** *Super Fantasy Kingdom* (`$19.99`, `6,225` rev, `86.5%`, `18` langs), *He is Coming* (`$19.99`, `4,319`, `85.0%`, `17` langs), *Slotbound* (`$9.99`, `3,448`, `83.0%`, `13` langs), *Dwarves: Glory, Death and Loot* (`$14.99`, `2,825`, `82.3%`, `16` langs), *Hell Maiden* (`$9.99`, `2,514`, `92.3%`, `8` langs), *Dungeonbound* (`$11.99`, `1,731`, `77.8%`, `14` langs), *Spin Hero* (`$7.99`, `1,116`, `71.8%`, `9` langs), *Guardians of Dao* (`$19.99`, `77`, `79.2%`, `3` langs — Deckbuilder + Real Time Tactics + RPG).
3. **Price ceiling drops vs. Turn-Based:** Turn-Based RPG hits (`n=165`) have a **`$14.99` median** (`42.4%` at `$15+`), whereas RT/RTwP/Auto shelf hits (`n=55`) have a **`$9.99` median** (`58.2%` `<$10`, `23.6%` `$10–14.99`, only `18.2%` `$15+`).
4. **Sweet spot:** On the RT shelf (`n=131`), `$10–14.99` had **`13` hits vs. `0` flops** (`<$10` had `32` hits vs. `29` flops); **`$9.99–$14.99`** is safer than `$15–19.99`.
5. **Two-hour refund curve is sharper:** `< 2h` share of negative reviews rises from **`19.6%`** in Turn-Based RPGs (`659/3,368`) to **`24.8%`** on the RT shelf (`507/2,043`) and **`34.1%`** on RTwP-only (`72/211`).
6. **Negative reviews — controls (`n=2,043` RT shelf / `n=211` RTwP):** Clunky controls/input is **`4.41%`** (`90/2,043`) on the RT shelf and **`11.37%`** (`24/211`) on RTwP (vs. `3.09%` in Turn-Based) — #1 real-time refund hazard.
7. **Negative reviews — fatigue, pad, speed (`n=2,043`):** Repetitive/tiring/tedious **`3.33%`** (`68/2,043`), controller/Steam Deck **`2.10%`** (`43/2,043`), time pressure/too fast **`1.08%`** (`22/2,043`).
8. **Negative reviews — "no pause":** Only `2/2,043` (`0.10%`) on RT shelf and `1/211` (`0.47%`) on RTwP — **sample too small** to quantify.
9. **Positive reviews — flow & depth (`n=6,886` RT shelf):** Addictive/flow/fast-paced/snappy **`5.74%`** (`395/6,886`, vs. `3.44%` in Turn-Based); "easy to learn / hard to master" **`2.40%`** (`165/6,886`).
10. **Positive reviews — slow-mo & active pause (`n=6,886`):** Explicit mentions are tiny (`2/6,886` slow-mo, `7/6,886` active pause) — **sample too small** to treat as a standalone marketing hook; it is a feel/accessibility solve.
11. **Language split (`language_totals`, `n=7` RT apps):** Sample is **too small to generalize** (`ZH-CN` `14.17%`, `KO` `2.55%`, `JA` `1.96%`, `RU` `2.66%` across `7` apps vs. `n=113` in Turn-Based); keep East Asian localization as a general RPG assumption, not RT-specific proof.
12. **Packet claims that no longer hold:** Top-5 `"Turn-Based"` / `"Turn-Based Combat"` tags must be dropped (mis-tagging spikes `< 2h` refunds), and the `$15–19.99` price advantage over `$9.99–$14.99` does not hold on this shelf.
13. **Packet claims that STILL hold:** `0%` generative AI craft moat (`n=865` store audits), readable UI/controls at 1280×800, and visible-gear paper-doll customization remain untouched.
14. **Replacement tags (`n=55` hits vs. `n=31` flops on RT shelf):** Replace `"Turn-Based"` / `"Turn-Based Combat"` with **`Real-Time with Pause`** + **`Strategy`** (`1.06×`, `61.8%` of hits) + **`RPG`** + **`Character Customization`** + **`Loot`** / **`Hand-drawn`** (highest lift tags on this shelf are `Deckbuilding` `1.83×` & `Roguelike/lite` `1.80×/1.48×` — use only if accurate; avoid `Casual` `0.56×`, `Idler` `0.51×`, `Incremental` `0.56×`).
