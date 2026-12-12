# Blocks Real-Time Combat — Master Handoff for Claude (2026-12-12)

*Builds on `docs/gemini/blocks_spec_v2.md` and `docs/gemini/blocks_realtime_jobs.md` already in the repo. Captures everything designed, mocked, and playtested on `2026-12-11`–`2026-12-12` in `Music/` (untracked, on the designer's PC).*

---

## 1. Files to Inspect on Disk (`Music/`)

| File / Folder | What It Contains |
| :--- | :--- |
| `Music/blocks_skills_spec.md` | **Complete `72 / 72` skill migration spec** mapping every skill in `src/data/skills.ts` into equippable Block Kinds, slot-pattern Specials, 24 Elemental Family books, 8 Ward Charms, Field Dressing, Meditate, and Play Dead. |
| `Music/BlocksDesignHub/index.html` | **8-page visual design hub** (How It Works, Warrior, Mage, Rogue, Elements & Charms, 3 HUD Visual Styles, Live Animated Fight). |
| `Music/BlocksDesignHub/play-tray.html` | **Live 60fps animated Thornheart fight** featuring the **Fusing Combo Track**, live **Crafted Backpocket vs. Board Match** Special toggle, `1.2`s / `6.0`s-CD Defend, Boss Phase 2, and `20%` Focus Slow-Mo. |
| `Music/BlocksDesignHub/assets/hud/fusing_bar.jpg` | **Picked HUD visual concept:** Horizontal **Fusing Combo Track** (zero card frames, `×2`/`×3` blocks physically fuse into one wide super-button, `NEXT` chute on right, `DEFEND`/`POTION` on left, `FOCUS` bar on top). *(Alternate concepts beside it: `rune_keycaps.jpg`, `arcade_chips.jpg`.)* |
| `Music/blocks_spec_v2.md` | Baseline tuned numbers, 12 Given/When/Then test cases, and failure modes (copy already in `docs/gemini/blocks_spec_v2.md`). |
| `Music/blocks_realtime_jobs.md` | Controls table, 3,600-fight 3-bot sim table, old-system migration table, first 40 min per class, 3 anti-fatigue options, 14-line `game_intel.db` market re-check (copy already in `docs/gemini/blocks_realtime_jobs.md`). |

*(Art disclosure note: the 36 skill icons and 4 mockups inside `Music/BlocksDesignHub/` are generated **concept prototypes only** for design clarity. Shipped Unity UI and sprites must stay `0%` generative AI — the Fusing Combo Track builds cleanly in Unity UI Toolkit using 9-slice panels + crisp flat 2-color vector sprites.)*

---

## 2. Deltas Since `docs/gemini/blocks_spec_v2.md` (What Changed in Playtesting)

1. **Horizontal Fusing Combo Track replaces vertical column:**
   - `6` horizontal slots along the bottom (left-to-right), with a **`NEXT` preview chute** on the right feeding blocks in every `3.0`s (`2.6`s in Boss Phase 2).
   - Touching `×2` or `×3` matching blocks **physically merge into one wide glowing super-button** with diamond pips (`◆◆` / `◆◆◆`), a corner `×2` / `×3` badge, and a snappy merge pulse (~120ms).
   - No card frames, no deckbuilder paint. Cleanest peripheral readability in real time.

2. **Full `72 / 72` Skill System Defined (`Music/blocks_skills_spec.md`):**
   - **Answers Open Decision #1 (Option A wins):** Players equip **`3` Block Kinds + `1` Special + `1` Ward/Focus Charm** before battle.
   - **Specials read Slot Patterns (`1→2→1`, `1→2→3`, `2→1→2`, etc.), NOT hardcoded skill names** — swapping any skill book (`Frost`, `Bloodlust`, `Fire Strike`, etc.) into Slot 1/2/3 never breaks your Special.
   - **Zero dead blocks in the tray:** The `8` Elemental Wards become **Ward Charms** (1 slot outside the tray; pressing `Defend` also grants `+40` resist to that element for `15.6`s). `Meditate` becomes a **Focus Charm** (`+25%` passive Focus regen). `Play Dead` passively upgrades the Flee button to `100%` sure flee vs. non-bosses. `Field Dressing` is a generic equippable Block Kind.
   - All `BUILD_VARIETY_SPEC.md` sources (town shops sell elements, story bosses teach class kinds/specials, Guild promotions & Heroic bosses teach extras) stay intact.

3. **Defend Spam Fix (`1.2`s active parry / `6.0`s cooldown):**
   - Playtesting caught that `v2`'s `2.2`s Defend with `0.45`s GCD and no cooldown allowed near-permanent `×0.4` mitigation while auto-attacks kept firing.
   - **New rule:** Base `Defend` is a **`1.2`s active parry window** with a **`6.0`s cooldown** (always back in time for `Root Crush!`, never spammable).
   - **Clean Parry Reward:** Blocking a hit inside the `1.2`s window refunds **`-2.0`s Defend cooldown + `+0.6`s Focus**.
   - **Upgrade hooks:** Gear, perks, and Ward Charms can extend the parry window (`+0.3`s), trim CD (`-1.0`s), or add `+40` element resist; Warrior's `Guard` block (`max 5.0`s until next hit) stays the dedicated steady-shield play.

4. **Boss Phase 2 Pacing (`<= 50%` HP):**
   - At `<= 50%` HP, The Thornheart enters **Phase 2**: cast speed increases **`+20%`** and block drops speed up (`3.0`s → **`2.6`s**), creating a clear opening rhythm and tense second-half climax.

5. **Special Trigger Mechanic — Live A/B Option for Unity Test (Designer Testing Both):**
   - **Mode A — Committed 3-Slot Special Backpocket (Designer's new idea):**
     - Special shows `3` recipe sockets (e.g. `[Slot 1] → [Slot 2] → [Slot 1]`).
     - Left-drag any block from the tray into a socket to commit it (gap closes immediately, triggering merges).
     - **No take-backs:** committed blocks cannot be played normally.
     - **Mistake cost:** dropping a wrong block marks that socket red (`✕ BURN`); clicking it destroys the block for `0` dmg / `0` heal (`0.45`s GCD).
     - Arms when all `3` match; **`12.0`s cooldown** after firing (prevents Special spam while giving `3–4` deliberate Specials per boss fight).
   - **Mode B — Board Match (Jackpot):**
     - Natural `3`-block alignment in the main tray, `0` cooldown. Higher jackpot excitement, higher RNG-blame risk.
   - *Both are live in `Music/BlocksDesignHub/play-tray.html` so the designer can pick one (or confirm both behind a tiny test toggle).*

---

## 3. Quick Summary of the 7 Open Decisions from `docs/PLANS.md` (With Picks)

| # | Open Decision (`docs/PLANS.md`) | Recommended Pick |
| :-: | :--- | :--- |
| 1 | **What a skill book is now** | **Option A (`Music/blocks_skills_spec.md`):** Equip `3` Block Kinds + `1` Slot-Pattern Special + `1` Ward/Focus Charm. All `72/72` skills mapped. |
| 2 | **INT (lost half its job)** | Magic/element power + **`+0.05`s max Focus per INT**. |
| 3 | **3 Mana Potions** | **Drop to `1` Health Potion type** (simplest HUD), or replace with `1` Focus Vial (`+3`s Focus) later if bosses feel Focus-starved. |
| 4 | **4 gear pieces with MP line** | Re-map to **Max Focus (`+0.4–1.0`s)** or **Flow (`+5–10%`)**. |
| 5 | **Defend's `+4` MP** | Clean parry inside the `1.2`s Defend window refunds **`-2.0`s CD + `+0.6`s Focus**. |
| 6 | **DEX (hit & dodge)** | Auto-attack speed (`+1%`/DEX) + crit chance + dodge vs. enemy swings (blocks stay `100%` hit). |
| 7 | **Warrior Strike status** | **Shock (`+15%` all damage taken)** — keeps Strike universally useful with plain physical weapons. |
| + | **Anti-fatigue option** | Defer to after the Unity vertical slice; pick **Auto-Resolve / hands-off weak mobs (`>= 2` levels below)** as default candidate. |

---

## 4. Notes on Claude's Reviewer Flags (`docs/PLANS.md` line 20)

1. **`1.15x` run-of-3 feeling small (`14` dmg to Thornheart vs. `44` in v1):** Valid feel flag. The `0.26 / 0.63 / 1.15x` curve hit the `60–120`s Thornheart target against `220` HP at `3.0`s drops. If `14` feels too chippy in Unity, either slow drops slightly (`3.5`s) and raise run multipliers (`0.32 / 0.78 / 1.45x`), or keep `3.0`s drops and scale boss HP + run damage together in the test so every `×3` pops chunkier numbers.
2. **Good bot only held Focus `3%` on boss (`0%` on Boar):** Bots don't have human reaction latency — and with the new **`1.2`s Defend parry window** + **Dragging blocks into the Special Backpocket** + **Phase 2 speedup**, human players will use Focus Slow-Mo far more naturally than the headless bot did.
3. **Scope of the first Unity test (unchanged, safe):**
   - Behind a switch that is OFF (`BlocksTest.On`, like `Stage3D.On`), new files only (`Rules` + `BattleBlocksScreen`), `Battle.cs` & `BattleScreen.cs` untouched, no save change.
   - Start with the **9 starter kinds + 3 starter Specials** in a small test table (Thornheart room + 1 forest room), **Mouse-first** (Left-Click runs / drag to Special Pocket, Hold Right-Click or `Space` for `20%` Slow-Mo), horizontal **Fusing Combo Track** UI Toolkit layout, 12 EditMode tests, and bot win-rate/duration table.
   - Full `72`-skill book migration (`Music/blocks_skills_spec.md`) waits until the designer plays the Unity vertical slice and approves the core combat feel!
