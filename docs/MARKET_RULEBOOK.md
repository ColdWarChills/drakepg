# B-Tier Indie PC Game Market Rulebook (`RULEBOOK.md`)

> **Database Snapshot:** `game_intel.db` updated on **2026-12-06**  
> **Total Verified Dataset:** **`2,698` completed Steam games** (`0` errors; **`2,271` released in 2026** across US, China, Korea, and Japan), **`173,311` native multilingual Steam reviews** (`84,509` EN, `55,737` ZH-CN, `27,124` KO, `4,812` JA, `1,129` ZH-TW) + **`2,486` unbiased chronological `recent_reviews`** across `50` RPGs, **`2,200` uncapped 10-language `query_summary` totals** across `200` RPGs, **`865` live Steam HTML AI-disclosure audits**, **`98` full-text developer retrospectives** (`99,830` words), **`2,774` `web_intel` threads**, **`27` YouTube transcripts** (`56,199` words), **`2,698` capsules**, **`75` Battle-HUD screenshots**, and **`369` velocity snapshots**.  
> - **Part I (Broad Past-Month Steam Market):** `103` recent releases (`57` Layer 1 Popular New Hits [`55` paid, `2` F2P] vs. `46` Layer 2 Paid Flops [`5–30` rev]).
> - **Part II (`drakepg` Niche Benchmark — Turn-Based Indie RPGs, Eastern & Western):** **`533` Turn-Based Indie RPGs** (`188` Hits with `500+` rev, `157` Mid-tier with `100–499` rev, `164` Paid Flops with `5–30` rev, plus `24` smaller recent hits) pulled across **US (`cc=us`), China (`cc=cn`), and Korea (`cc=kr`)** Top Sellers, Top Rated, and Recent Releases.
> - **Parts III–V (Full-Year 2026 Expansion):** Broad 2026 US/CN/KR/JP storefront sweeps, 500 Hidden Outliers, Almost-Hit Failure Autopsy, 2026 Hand-drawn/Deckbuilder/Loot sub-niches, Japanese & Traditional Chinese review mining, YouTube critic transcript synthesis, and an in-game Battle-HUD screenshot audit (`15` RPG Hits vs. `10` RPG Flops).

---

# Part I: Broad Past-Month Steam Baseline (`n=103`, `6,499` reviews)

| Metric | Layer 1 Paid Hits (`n=55`) | Layer 1 B-Tier (`$1–$30`, `50+` rev, `n=47`) | Layer 2 Paid Flops (`5–30` rev, `n=46`) |
| :--- | :---: | :---: | :---: |
| **Median Price (USD)** | `$12.99` (avg `$18.13`) | `$11.99` (avg `$14.42`) | `$6.99` (avg `$8.58`) |
| **Priced Under `$5.00`** | **`0/55` (`0.0%`)** | **`0/47` (`0.0%`)** | **`16/46` (`34.8%`)** |
| **Has Playable Demo** | `26/55` (`47.3%`) | `21/47` (`44.7%`) | `18/46` (`39.1%`) |
| **Simplified Chinese / Korean** | `85.5%` / `72.7%` | `87.2%` / `76.6%` | `71.7%` / `52.2%` |
| **Title-Matched CN Community** *(Bilibili/TapTap/Heybox)* | **`67.3%` (`37/55`)** | — | **`30.4%` (`14/46`)** (2.2x gap) |
| **Title-Matched KR Community** *(Inven/Ruliweb/DC/Chzzk)* | **`25.5%` (`14/55`)** | — | **`6.5%` (`3/46`)** (3.9x gap) |
| **Median Positive Rating** | `89.7%` | `92.1%` | `100.0%` (`med 14` rev) |

### Key Broad-Market Rules (Dec 2026)
- **Zero hits under `$5.00`:** `0/55` Layer 1 paid hits vs. `34.8%` (`16/46`) of paid flops (*Text Shelter* `$1.99`, *Cozy Chess* `$1.99`, *Eldritch Exterminators* `$4.99`).
- **2026 Western Anti-AI Backlash (`<2h`):** In the broad Dec 2026 release cohort, **`16.0%` (`101/630`)** of negative English reviews across `26` games explicitly attacked AI/AI slop—over **3x higher** than Simplified Chinese (`4.8%`, `27/558`) or Korean (`3.9%`, `9/228`). Examples: *Dungeonbound* (`up=622`), *Find The Needle* (`up=380` at `0.17h` even after `17h` in demo), *PC Store Together* (`up=294`), and flop *mythorune* (`0.43h`).
- **Broad Language × Playtime Cliff:** English (`<2h` `76.6%` → `2–20h` `84.0%` → `20h+` `77.0%`); Korean (`<2h` `68.4%` → `2–20h` **`85.3%`** → `20h+` `71.6%`); Simplified Chinese (`<2h` `67.2%` → `2–20h` `77.0%` → `20h+` **`58.8%`**).

---

# Part II: `drakepg` Benchmark — Eastern & Western Turn-Based Indie RPGs (`n=533` games)

> Built specifically to benchmark `drakepg` (2D paper cut-out / pinned paper-doll single-player turn-based RPG with 8-element tactical combat, visible intent, `x2` battle speed, rolled gear/sets, skill books, Adventurers' Guild hunts, and The Spire tower).

## 1. Eastern & Western Hits vs. Paid Flops (`Turn-Based Combat + RPG + Indie`)

| Metric | All Hits (`500+` rev, `n=188`) | B-Tier Hits (`≤$25`, `500+` rev, `n=169`) | Western Hits (`US/Top`, `n=123`) | Eastern Hits (`CN/KR`, `200+` rev, `n=110`) | Paid Flops (`5–30` rev, `n=164`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Median Price (USD)** | **`$17.99`** (avg `$17.72`) | **`$14.99`** (avg `$15.72`) | `$17.99` | `$14.99` | **`$7.99`** (avg `$8.79`) |
| **Priced Under `$10.00`** | `45/188` (`23.9%`) | — | — | — | **`125/164` (`76.2%`)** |
| **Has Playable Demo** | `22.9%` (`43`) | `24.3%` (`41`) | `25.2%` | `23.6%` | **`35.4%` (`58`)** |
| **Simplified Chinese (`ZH`)** | **`68.1%`** | **`66.3%`** | `55.3%` | **`91.8%`** | **`38.4%`** (`-29.7 pts`) |
| **Korean (`KO`)** | **`36.2%`** | **`33.1%`** | `36.6%` | `36.4%` | **`11.6%`** (**3.1x lower**) |
| **Japanese (`JP`)** | `50.0%` | `47.3%` | `51.2%` | `49.1%` | `28.0%` |
| **Both `ZH-CN` + `KO`** | **`35.1%`** | **`32.0%`** | `35.8%` | `34.5%` | **`10.4%`** (**3.4x lower**) |
| **Avg Trailers / Shots** | `2.03` / `11.89` | `1.92` / `11.78` | `1.86` / `11.75` | `2.20` / `11.82` | `1.29` / `9.83` |
| **Median Reviews / Pos %** | `1,869` / `87.7%` | `1,337` / `87.9%` | `2,514` / `90.7%` | `670` / `78.1%` | `18.5` / `90.5%` |

---

## 2. Rulebook for `drakepg` (Backed by `533` Turn-Based RPGs & `19,165` Reviews)

### Rule A: Price `drakepg` at `$14.99–$19.99`, NOT `$7.99`
- **Database Evidence:**
  - Inside Turn-Based Indie RPGs, **`76.2%` (`125/164`) of all Paid Flops** are priced under `$10.00` (`51` under `$5`, `74` at `$5–$9.99`).
  - Conversely, **`$15.00–$19.99`** has the highest hit-to-flop ratio in the entire dataset: **`58` hits (avg `4,129` rev) vs. only `10` flops (`5.8:1`)**, followed by **`$20.00–$29.99`** (`31` hits, avg `12,621` rev vs. `6` flops = `5.2:1`) and **`$10.00–$14.99`** (`44` hits, avg `5,169` rev vs. `23` flops).
  - Direct `drakepg` peers prove players happily pay `$14.99–$24.99` for 2D/paper/hand-drawn Turn-Based RPGs:
    - *Epic Battle Fantasy 5* (`432350`): **`$24.99`** (`6,214` rev, `98.6%`)
    - *Bug Fables: The Everlasting Sapling* (`1082710` — paper-craft RPG!): **`$19.99`** (`6,139` rev, `97.0%`)
    - *Our Adventurer Guild* (`2026000` — guild management + turn-based combat!): **`$14.99`** (`3,782` rev, `95.1%`)
    - *Shroom and Gloom* (`3271280` — hand-drawn!): **`$14.99`** (`2,647` rev, `94.4%`)
    - *Banner of the Maid* (`994730`, CN hit): **`$16.99`** (`8,408` rev, `86.4%`)
    - *Journey of Realm: Dawn Dew* (`2678640`, CN/KR 2D RPG): **`$10.99`** (`2,597` rev, `97.5%`)
    - *Volcano Princess* (`1669980`, CN megahit): **`$10.99`** (`49,863` rev, `97.8%`)
- **Action for `drakepg`:** Target **`$14.99`** (or `$16.99–$19.99` if full multi-chapter + Spire + Heroic rematches deliver `15–25h+`). Underpricing at `$7.99` signals "budget hobby RPG" to Steam buyers.

### Rule B: Turn-Based RPGs Live or Die in the First 2 Hours — Then Retention Explodes
- **Database Evidence (Turn-Based RPG Reviews Only — `Language × Playtime`):**

| Language | `<2h` (First Impressions / Refund Zone) | `2–20h` (Mid-Game Loop) | `20h+` (Endgame / Build Depth) |
| :--- | :---: | :---: | :---: |
| **English (`n=9,595`)** | **`59.7%` pos** (`n=1,202`) | `80.6%` (`n=4,762`) | **`88.4%`** (`n=3,631`) |
| **Korean (`n=2,530`)** | **`60.5%` pos** (`n=329`) | `81.2%` (`n=1,101`) | **`85.9%`** (`n=1,100`) |
| **Simplified Chinese (`n=7,040`)** | **`63.3%` pos** (`n=1,016`) | `73.5%` (`n=3,585`) | **`75.3%`** (`n=2,439`, `-13.1 pts` vs EN) |

- **Why `<2h` is 15+ points harsher than generic Steam across ALL languages:**
  - **Top 5 Negative Complaint Rates across `4,248` Negative Turn-Based RPG Reviews:**
    1. **Grind / Balance / RNG / Math:** `37.7%` ZH-CN (`726/1,926`) | `24.9%` EN (`456/1,830`) | `22.6%` KO (`111/492`).
    2. **Combat Speed / Sluggish Tempo:** `22.1%` EN | `16.7%` ZH-CN | `15.4%` KO (e.g., *Deep Sky Derelicts* `KO 0.88h up=18`: *"tempo is seriously slow... even at level 1 every fight drags forever"*; flop *Neuralnx* `0.1h`: *"everything is needlessly slow"*).
    3. **Bugs / Crashes / Save Loss:** `19.5%` EN | `16.1%` ZH-CN | `11.2%` KO (*Jin Conception* `$14.99` flop).
    4. **UI / UX / Controls / Readability:** `18.3%` EN | `16.4%` ZH-CN | `14.6%` KO (e.g., *He is Coming* `0.37h up=122`: *"screen shakes give me huge headaches. Please add a feature to remove screen shakes"*; flop *Jin Conception* `0.77h`: *"no settings menu"*).
    5. **Missing/Bad Localization:** **`9.3%` KO** (nearly **2x** EN `5.1%` and ZH-CN `5.9%` — *Tainted Grail: Conquest* `KO 0.52h up=32`: *"please add korean patch !!!"*; on *Shroom and Gloom* `up=91` and *Banner of the Maid* `up=77`, the top-voted Korean reviews are players sharing fan-made `한글패치`!).
- **Actions for `drakepg`:**
  1. **Protect `<2h` pacing ruthlessly:** Your built-in `x2` battle speed is already a major advantage—add a **Screen Shake Off toggle** (since `view.ts` uses `shake()`), crisp keyboard + mouse controls, and fast Chapter 1 prologue fights so players taste 8-element synergy & paper-crumple kills in the **first 5 minutes**.
  2. **Do NOT ship a weak demo just to check a box:** Paid flops actually had *more* demos (`35.4%`) than hits (`22.9%`). Only publish a `drakepg` demo once Chapter 1's visual polish (paper doll + layered rooms + snappy combat) is genuinely hooky.
  3. **Chinese `20h+` Endgame Math & Fairness (`75.3%` vs `88.4%` EN):** Chinese RPG veterans hammer arbitrary carry/storage limits, enemy level-scaling that erases player power (*龙胤立志传* `23.3h up=703`), scripted story losses after winning a fight (*龙胤立志传* `24.2h up=562`), and hiding core builds in Discord/QQ easter eggs (*Dragon Cliff* `115.5h up=64`). Meanwhile, Korean veterans hate nerfing fun builds in single-player games (*Stoneshard* `419h up=34`). **`drakepg`'s visible battle intent + zero hidden specials + Spire/Heroic endgame** aligns directly with what veteran EN/ZH/KO RPG players reward!

### Rule C: Localize Into Both Simplified Chinese AND Korean — It's a 3.4x Hit Multiplier in Turn-Based RPGs
- **Database Evidence:**
  - `68.1%` of Turn-Based RPG hits support Simplified Chinese vs. `38.4%` of paid flops (`+29.7 pts`).
  - `36.2%` of hits support Korean vs. `11.6%` of flops (**3.1x**); `35.1%` support both ZH-CN + KO vs. `10.4%` of flops (**3.4x**).
  - Korean Turn-Based RPG fans actively build fan translations when devs skip Korean (*Shroom and Gloom*, *Banner of the Maid*)—meaning official Korean localization directly unlocks underserved Korean RPG buyers (`85.9%` positive at `20h+`).
  - Notice `drakepg` uses data-driven `src/data/` tables—keep all UI/skill/item strings cleanly externalized so `zh-CN` and `ko` translation tables drop in cleanly before Steam launch.

### Rule D: Paper-Craft + Pinned Doll Is Your Best Shield Against "AI Slop" & Generic 2D RPG Invisibility
- **Database & Visual Audit Evidence (`capsules/` — Turn-Based RPG Hits vs. Flops):**
  - Inside Turn-Based RPGs, generic `2D` (`9.6%` hits vs. `34.1%` flops) and `JRPG` (`19.7%` hits vs. `42.1%` flops) are heavily crowded with forgettable flops—**visual identity is the filter**.
  - **Hit Capsules Inspected:**
    - *Bug Fables* (`1082710`, `$19.99`, `6,139` rev, `97.0%`): Bold ink-outlined paper-craft characters + thick white sticker-outline logo on bright sky — **proves the paper-craft RPG look thrives on Steam at `$19.99`**.
    - *Shroom and Gloom* (`3271280`, `$14.99`, `2,647` rev, `94.4%`): Unmistakable hand-inked character silhouettes + actual gameplay cards held in foreground.
    - *Our Adventurer Guild* (`2026000`, `$14.99`, `3,782` rev, `95.1%`): Clean, expressive 2D party lineup + bold emblem title — proves you don't need AAA 3D to clear 3,700+ reviews.
    - *Epic Battle Fantasy 5* (`432350`, `$24.99`, `6,214` rev, `98.6%`): Expressive characters + bold playful logo — proves the classic Flash/DragonFable-era turn-based audience still buys enthusiastically on Steam.
  - **Flop Anti-Patterns Inspected:**
    - *Maiden Covenant: The Infernal Citadel* (`4934590`, `$11.99`, `28` rev): Glossy, over-detailed dark-gothic AI-rendered character + generic ornate logo — **the exact "detailed AI look" flagged as a risk in `drakepg`'s `docs/PLANS.md`**, and it stalled at `28` reviews even with a demo.
    - *Three Kingdoms: Yi* (`$9.30`, `ZH 1.15h up=98`) & *万象群侠传* (`$8.99`, `ZH 1.47h up=130`) & *Neuralnx* (`$3.99` flop, `0.1h`): Even Chinese players call out obvious "AI low-effort imitation" (`ai低仿`, `极其繁多的ai痕迹`) when over-detailed assets clash.
- **Action for `drakepg`:** Lean **hard** into the **pinned paper-doll hero + clean cut-out parallax world + paper-crumple combat** as the centerpiece of your Steam capsule and first 10 seconds of trailer #1 (aim for **2 trailers** and **12+ screenshots**, matching the `2.03v / 11.89s` hit benchmark vs. `1.29v / 9.83s` in flops). Never show over-detailed glossy backgrounds that trigger the AI-art reflex.

---

## Next High-Value Moves
1. **Run `web_intel` + YouTube Transcripts on Your Top 15 Direct `drakepg` Peers** (*Bug Fables*, *Epic Battle Fantasy 5*, *Our Adventurer Guild*, *Shroom and Gloom*, *Journey of Realm: Dawn Dew*, *Volcano Princess*, *Banner of the Maid*, *Darkest Dungeon*, *Stoneshard*) using your existing `C:\Users\Epic\Desktop\dragonfab\scripts\yt_transcript.py` to pull deep critic critiques of pacing, loot, and difficulty curves.
2. **Re-run or Expand Anytime:** Use [run_drakepg_campaign.bat](file:///C:/Users/Epic/Desktop/DataScrapeGames/run_drakepg_campaign.bat) to pull additional regions (`--cc jp`), adjacent tags (`Deckbuilder`, `Tactical RPG`, `Dungeon Crawler`), or fresh monthly releases into [game_intel.db](file:///C:/Users/Epic/Desktop/DataScrapeGames/game_intel.db).


---

# Part III: Full-Year 2026 Broad Market & "Proven Better New" Outliers (`n=1,567` 2026 Games, `116,852` 2026 Reviews)

> **Expanded Database Total (`2026-12-05`):** **`1,987` completed games** (`0` errors; **`1,567` strictly from 2026** across US/CN/KR Popular New, Indie Top Sellers, `500` Highest-Rated 2026 Outliers, and `372` 2026 Paid Flops) and **`131,544` native multilingual reviews** (`64,667` EN, `44,347` ZH-CN, `22,530` KO).

## 1. Full-Year 2026 Structural Benchmarks (`904` Hits `100+` rev vs. `372` Paid Flops `5–30` rev)
- **Pricing:** **`80.1%` (`298/372`)** of 2026 Paid Flops were priced under `$10.00` (`39.5%` under `$5.00`). Meanwhile, **`$15.00–$19.99` hits win `7.7 : 1`** (`138` hits, avg `4,568` rev vs. `18` flops) and **`$20.00–$29.99` hits win `10.7 : 1`** (`75` hits, avg `29,304` rev vs. `7` flops).
- **Asian Localization Gap (2026 Broad Steam):** Simplified Chinese `86.8%` vs. `65.1%` (`+21.7 pts`), Korean `66.8%` vs. `44.4%` (`+22.4 pts`), Japanese `77.8%` vs. `56.7%` (`+21.1 pts`), Both ZH+KO `65.6%` vs. `43.8%`.
- **Full-Year 2026 Playtime Survival (`116,852` reviews):**
  - **EN:** `<2h` `79.5%` (`n=14,929`) → `2–20h` `86.3%` (`n=33,088`) → `20h+` `82.9%` (`n=8,885`).
  - **KO:** `<2h` `78.2%` (`n=3,876`) → `2–20h` `85.4%` (`n=12,231`) → `20h+` `82.7%` (`n=4,375`).
  - **ZH-CN:** `<2h` **`69.3%`** (`n=7,749`, `-10.2 pts` vs EN) → `2–20h` `79.4%` (`n=24,674`) → `20h+` **`69.9%`** (`n=7,045`, `-13.0 pts` vs EN).
- **2026 Full-Corpus Issue & Praise Drivers (`94,797` Pos / `22,055` Neg):**
  - **Top 2026 Issues:** Weak Story (`19.7%`), Bugs/Optimization (`19.2%`, `#1` in ZH-CN at `22.9%`), Clunky UI/Controls (`18.8%`, `20.5%` ZH-CN), Grind (`15.7%`), Price/DLC (`15.2%`), Balance/RNG (`13.0%`, `18.2%` ZH-CN), Thin Content (`12.9%`), **AI Art/Slop Backlash (`13.1%` of ALL 2026 negative EN reviews vs. `6.5%` ZH-CN / `5.1%` KO!)**.
  - **Top 2026 Praises:** Polish/Dev Care (`24.8%`, `32.0%` EN), Great Story (`22.6%`), Art/Visual Charm (`20.1%`), Addictive Loop (`19.5%`, **`38.2%` KO / `26.8%` ZH-CN vs `8.2%` EN**), Snappy Gameplay/Combat (`18.3%`), Fresh/Unique Twist (`9.1%`, `11.4%` EN).

## 2. "Proven Better New" — Top 2026 Innovation Outliers & Mechanics `drakepg` Can Adapt
Mined by scoring all `1,567` 2026 games on the `%` of native reviews explicitly praising *"fresh / innovative / unique / genius twist"* (`创意 / 新颖 / 신선 / 참신`):

1. **Physical-Craft Material Wave (The 2026 Anti-AI Shield):**
   - *Sculplings* (`3062680`, `$10.99`, `228` rev, **`98.7%` pos**, `30.0%` innovation): Turn-based monster-battle roguelike sculpted in real clay.
   - *Phonopolis* (`1206070`, `$24.99`, `2,239` rev, `93.4%`, `33.1%` innovation): Hand-painted cardboard world.
   - *Piece by Piece* (`3249380`, `$12.99`, `275` rev, **`100.0%` pos**, `36.4%` innovation) & *Pieced Together* (`2891370`, `$9.99`, `187` rev, `97.9%`): Physical cutout/scrapbook mechanics.
   - **Takeaway for `drakepg`:** Your brass-pinned paper doll + layered cut-out parallax + paper-crumple combat sits directly inside 2026's highest-trust anti-AI aesthetic wave.
2. **"Turbo / Zero-Dead-Turn" Turn-Based Twists:**
   - *Vampire Crawlers* (`3265700`, `$9.99`, **`24,003` rev**, `96.8%`): Turbo-speed turn-based dungeon crawler.
   - *Attack of the Astrals* (`3991790`, `$11.99`, `154` rev, `97.4%`, `20.6%` innovation): Merges movement + attack into one action so no turn feels wasted. **Idea for `drakepg`:** Make weapon-swap (`spare` slot) trigger a quick-strike/passive proc instead of eating a full turn.
   - *Lethal Dungeon* (`3344320`, `$4.99`, `306` rev, `96.4%`, `21.6%` innovation): 1-turn lethal combat puzzles (top ZH review explicitly advised seeding Bilibili VTubers).
   - *Sol Cesto* (`2738490`, `$13.99`, `5,719` rev, `91.6%`, `20.2%` innovation): Visible probability "tempting fate" modifiers turning RNG into deliberate risk/reward.
3. **Rule-Breaking, Dynamic Balance & Tactile Shop Juice:**
   - *Black Jacket* (`3100370`, `$14.99`, `2,320` rev, `92.2%`) & *The Devil's Due* (`3699850`, `$14.00`, `63` rev, `96.8%`, `25.0%` innovation): Explicit "cheating / bending rules" mechanics against bosses.
   - *Flawed Tactics* (`2600970`, `$9.99`, `73` rev, `91.8%`, `29.6%` innovation): Live market pricing replaces punitive nerf patches.
   - *Probably Stolen - Cyberpunk Shopkeeper Sim* (`4348910`, `$19.99`, **`49,587` rev**, `95.2%`): Hands-on item inspection/appraisal loop — inspiration for making Tobin's Shop & Gear Rework feel tactile and punchy.
4. **Eastern-Only 2026 Breakouts Western Devs Missed:**
   - *Get It Free / 小贼修仙记* (`4960570`, `$4.99`, `152` rev, `99.3%`) & *NekoTrak* (`5249210`, `$3.99`, `524` rev, `98.7%`): China's desktop-bottom idle/companion boom powered by sharp, meme-savvy writing.
   - *皇帝游戏：天下* (`3067950`, `$8.99`, `256` rev, `96.1%`, `60` ZH vs `1` EN rev) & *A Life as the Ming Fades* (`4942770`, `$5.99`, `390` rev, `92.1%`, `60` ZH vs `1` EN rev): Proof of massive China-native appetite for turn-based strategy/card progression.
   - *POJANGMACHA* (`3785710`, `$9.99`, `251` rev, `94.0%`, `60` KO vs `15` EN rev): Warm, intimate hub-town management thriving in Korea.
5. **2026 Tag Win-Rates (`904` Hits vs. `372` Flops):**
   - **Highest hit-to-flop ratios:** `FPS` (`5.37×`), `Co-op` (`3.18×`), `Dating Sim` (`3.17×`), `Wholesome` (`2.48×`), `Action-Adventure` (`2.41×`), `Metroidvania` (`2.34×`), `Tower Defense` (`2.31×`), `Automation` (`2.24×`).
   - **Most crowded flop graveyards:** `Auto Battler` (`0.36×`), `Party-Based RPG` (`0.41×`), `Dungeon Crawler` (`0.41×`), `2D Platformer` (`0.41×`), `JRPG` (`0.44×`), `Turn-Based Tactics` (`0.53×`) — confirming that generic RPGs flop heavily unless carried by an unmistakable **visual craft hook + fresh combat twist**.


---

# Part IV: 2026 "Almost-Hit" Failure Autopsy & Japan Storefront (`n=2,419` Games, `151,539` Reviews, `2,774` Forum Threads)

> **Final Verified Database Scale (`2026-12-05`):** **`2,419` completed games** (`0` errors; **`1,992` from 2026** across US, China, Korea, and Japan), **`151,539` native reviews** (`75,669` EN · `50,392` ZH-CN · `25,478` KO), **`2,419` capsules**, and **`2,774` forum/community threads** across `173` games.

## 1. Why Games WITH Marketing Still Stumble (`130` Stumbled `<78%` vs. `509` Thriving `≥90%` in 2026 Mid-Tier `31–300` rev)
- **The Demo Self-Selection Gap (`2.0×`!):**
  - Both cohorts share the exact same median price (`$7.99`) and similar localization/marketing (`89.5%` of audited stumbled almost-hits had YouTube + CN community coverage!).
  - The massive structural difference: **`49.9%` of thriving mid-tier games (`≥90%` pos) shipped a playable demo vs. only `25.4%` of stumbled almost-hits (`<78%` pos)**. A sharp demo lets mismatched buyers bounce for free instead of buying blind and leaving angry reviews.
- **Exact Root Causes Across ALL `2,387` Negative Reviews on Stumbled 2026 Almost-Hits:**
  1. **Bugs / Crashes / Optimization:** `19.2%` (`20.8%` ZH-CN, `18.8%` EN).
  2. **Overpriced vs. Gameplay Depth:** `18.1%` (**`22.2%` EN!** — e.g., *Whispers of the Eyeless* `$19.99`, `275` rev, `77.8%`: *"get a stat boost and kill an enemy... charging 20 Euros for this is criminal"*).
  3. **Clunky UI / Controls / QOL:** `15.4%` (`16.1%` ZH-CN, `15.8%` EN).
  4. **Weak Story / Writing:** `14.2%` (`16.7%` EN).
  5. **Grind / Repetitive Floors:** `13.7%` (**`20.5%` KO!** — and on *Apocalypse: The Last RV* `$4.99`, `292` rev, `68.5%`, top ZH review rips real-time mobile wait timers and dozens of repetitive dungeon floors causing *"physical nausea"* → **keep `drakepg`'s The Spire tight, varied, and twist-driven, never bloated copy-paste floors**).
  6. **AI Art / AI Slop Backlash:** `10.1%` (`12.7%` EN — e.g., *When Chests Rain Tons of Loot* `$6.99`, `284` rev, `72.9%`, where even a paying Anthropic/OpenAI user called it *"holy AI slop"*; *Moo Who?* `$6.99`, `288` rev, `71.2%`).
  7. **Hidden Punishment Timers:** *Chaos Front* (`$19.99`, `281` rev, `63.0%`) got blasted for an undisclosed 2-year game-over timer → **validates `drakepg`'s "no hidden mechanics" design rule**.

## 2. Japan 2026 Indie Top Sellers (`broad26_jp_top`, `n=100`)
- Japanese Steam buyers strongly reward crisp, high-craft strategy/deckbuilder/incremental loops alongside Metroidvanias: *Cubic Cosmos* (`$12.99`, `1,054` rev, `91.9%`, Roguelike Deckbuilder), *Tangy TD* (`$9.99`, `1,689` rev, `89.7%`, Roguelike Tower Defense), *Dwarf Eats Mountain* (`$9.99`, `1,468` rev, `82.9%`, Incremental Strategy), *Kotama and Academy Citadel* (`$19.99`, `3,240` rev, `80.8%`), and *Folded Fables: Tidy Up The Dragon Hoard* (`$5.99`, `697` rev, Overwhelmingly Positive — another 2026 paper/craft hit!).
- Adding **Japanese (`ja`)** alongside Simplified Chinese and Korean gives you the complete East Asian Steam triad (`77.8%` of 2026 broad hits support Japanese vs. `56.7%` of flops).

---

# Part V: Battle-HUD Visual Audit, Japanese / Traditional Chinese Mining, YouTube Critics & 2026 Adjacent Niches (`n=2,698` Games, `173,311` Reviews)

> **Final Verified Scale (`2026-12-05`):** **`2,698` completed games** (`0` errors; **`2,271` from 2026**), **`173,311` native reviews across 5 languages** (`84,509` EN `82.5%` pos · `55,737` ZH-CN `74.7%` · `27,124` KO `81.5%` · `4,812` JA `77.6%` · `1,129` ZH-TW `76.8%`), **`75` in-game screenshots** (`screenshots/`), **`27` YouTube transcripts** (`56,199` words; `21` videos ≥400 words), **`2,774` forum threads**, and **`309` velocity snapshots**.
> - **Updated Full-Corpus 2026 Cohorts (`analysis_summary.json`):** `2026 Paid Hits (100+ rev, n=1,244)` median `$11.99` (`84.2%` ZH, `75.0%` JP, `63.1%` KO) vs. `2026 Paid Flops (5–30 rev, n=414)` median `$6.60` (**`80.4%` under `$10`**). Inside mid-tier (`31–300` rev), **`52.6%` of Thriving games (`n=612`, `≥90%`)** ship a playable demo vs. only **`29.9%` of Stumbled Almost-Hits (`n=157`, `<78%`)**.

## 1. Visual Battle-HUD & In-Game Screenshot Audit (`75` Screenshots: `15` RPG Hits vs. `10` RPG Paid Flops)
Direct inspection of store screenshot #1–#3 across top-performing 2D/craft RPGs versus paid RPG flops revealed four unmistakable visual rules:
- **Winning Hits (Visual Contrast + Tactile UI + Immediate Gameplay Verb):**
  - *Bug Fables* (`hit_1082710_1.jpg`, `$19.99`, `6,139` rev, `97.0%`): Ultra-clean paper-cutout characters with thick dark ink outlines popping off calm, low-frequency architectural backdrops and bright sky — zero background noise.
  - *Epic Battle Fantasy 5* (`hit_432350_1.jpg`, `$24.99`, `6,214` rev, `98.6%`): High-density, zero-guesswork Battle HUD — hovering a skill (`Swift Slash`) reveals exact damage type icon, elemental %, target pattern, power (`70`), status effect, and cooldown right over the battlefield while keeping party HP/SP (bottom-left) and enemy wave HP (bottom-right) cleanly anchored.
  - *Sculplings* (`hit_3062680_1.jpg`, `$10.99`, `228` rev, `98.7%`): Physical craft material extends directly into the **UI buttons themselves** — chunky clay-textured colored slabs (`ATTACK`, `ITEMS`, `SWAP FIGHTER`, `CAPTURE`, `RUN`) with huge readable typography.
  - *Lucky Tower Ultimate* (`hit_1700270_1.jpg`, `$14.99`, `2,972` rev, Overwhelmingly Positive): Instant comedic silhouette + spot-lit 3-door choice framing with zero HUD clutter.
- **Paid Flops (Why Players Scroll Past in 1 Second):**
  - *Jin Conception* (`flop_1520090_1.jpg`, `$14.99`): Generic flat RPGMaker grass map with black pillarbox bars and a tiny idle sprite — zero gameplay verb or identity in screenshot #1.
  - *Mythscroll* (`flop_3700080_1.jpg`): Wall of black boxes and tiny serif spreadsheet text (`Quests`, `Character Details`, `Attributes`, `Skills`, `Equipment` crammed onto one screen) — looks like a database form instead of an adventure.
  - *Seal the Rift* (`flop_2853180_1.jpg`): Generic dark-fantasy *Slay the Spire* clone layout (dark forest, armored hero left, winged red monster right, identical bottom energy orb + 5 cards) — directly triggering our unsupervised NMF **`Slay the Spire` derivative fatigue** cluster (`9.4%` of negative EN RPG reviews).
- **Direct UI/Art Rules for `drakepg`:**
  1. **Make the Battle HUD physically paper-craft too:** Style `drakepg`'s battle action buttons (`Attack`, `Skills`, `Swap`, `Potions`) as **tactile paper cut-out / stitched-card / brass-pinned tabs** (like *Sculplings*' clay buttons), never generic dark semi-transparent boxes.
  2. **Zero-guesswork skill hover cards:** Follow *EBF5*'s hover standard — show exact element badge, power/scaling, status %, AP/MP cost, and cooldown immediately on hover without opening a sub-menu.
  3. **Keep screenshot #1 uncluttered and action-forward:** Never open your Steam carousel with an inventory spreadsheet or empty overworld; lead with a bright, crisp battle silhouette + visible boss intent + paper-crumple VFX.

## 2. Japanese (`n=4,812`) & Traditional Chinese (`n=1,129`) RPG Player Signals
- **Playtime Survival Curves (Steepest `<2h` Refund Cliffs in the Entire Database):**
  - **Japanese (`japanese`, `n=4,812`, `77.6%` overall):** `<2h` **`58.3%`** (`n=384`) → `2–20h` `78.9%` (`n=1,977`) → `20h+` `79.6%` (`n=2,451`).
  - **Traditional Chinese (`tchinese`, `n=1,129`, `76.8%` overall):** `<2h` **`49.4%`** (`n=81`) → `2–20h` `75.2%` (`n=451`) → `20h+` **`81.7%`** (`n=597`).
- **What Japanese RPG Reviewers Specifically Punish (High-Vote Audit + NMF `jp_all`):**
  - **False genre marketing & reaction-timing creep:** High-upvote Japanese reviews sharply penalize turn-based games that turn into twitch parry exams (*Clair Obscur* `up=83`) or rigid single-solution puzzles masquerading as party-building RPGs (*Labyrinth of Touhou Tri* `up=126`), as well as inflated dev-history marketing when polish lags (*Brave and Desire* `up=99`, *FINAL FANTASY RESONANCE* `up=138`).
  - **Typography & CJK font/overflow bugs:** *Blackguards 2* (`up=104`) got hammered for broken Japanese font rendering, text box overflow, and enemy AI turn-lock bugs.
  - **Strong fan-translation demand:** Unsupervised NMF on `jp_all` surfaced a dedicated **`6.0%` Japanese localization cluster (`日本, 本語, 対応, 翻訳, 英語, 化`)** — proving native Japanese support (with clean CJK line-wrapping and zero overflow) unlocks a fiercely loyal RPG audience.

## 3. 2026 Adjacent Sub-Niches (`279` Newly Audited Games) & YouTube Critic Synthesis
- **2026 Adjacent Craft / Deckbuilder / Loot Benchmarks:**
  - **2026 Hand-drawn (`niche26_handdrawn`, `n=100`):** avg `$11.98`, **`demo=54.0%`**, `ZH=60.0%`, `JP=50.0%`, `KO=32.0%` (standouts: *Lucky Tower Ultimate*, *The Mermaid Mask*, *Horripilant*, *Dungeon Rampage Remastered*).
  - **2026 Roguelike Deckbuilder (`niche26_deckbuilder`, `n=99`):** avg `$12.06`, **`demo=63.6%`**, **`ZH=80.8%`**, **`JP=69.7%`**, **`KO=59.6%`** (standouts: *Dungeon Clawler*, *Gambonanza*, *Dream of Corpse Lady*, *Witch's Apocalyptic Journey*).
  - **2026 Loot + RPG (`niche26_lootrpg`, `n=80`):** avg `$11.02`, `demo=42.5%`, `ZH=71.3%`, `KO=51.3%`, `JP=48.8%` (standouts: *Dwarves: Glory, Death and Loot*, *Loot Loop*, *Meta Ghost: Breaking Show*, *Towerborne*).
  - **Takeaway for `drakepg`:** Across `drakepg`'s exact 2026 adjacent niches (`Hand-drawn` + `Loot RPG` + `Deckbuilder`), shipping a **polished playable demo (`54%–64%` adoption)** plus **full CJK triad (`ZH` + `JP` + `KO`)** has shifted from "nice bonus" to the 2026 baseline for breakout visibility.
- **YouTube Long-Form Critic Transcripts (`27` Videos, `56,199` Spoken Words):**
  - Critics repeatedly emphasize **narrative-mechanic cohesion** over raw runtime: *Creature Kitchen* (`2,584w`) highlighted that a short game only feels disappointing if it cuts off right when player investment peaks (design **The Spire** & **Guild Rank S** with a decisive climax + postgame chase), *Darkest Dungeon* (`4,170w`) praised translating a grounded human theme (stress/resolve) directly into readable combat mechanics, and *Library of Ruina* (`10,617w`) dissected how crisp visual color-coding makes complex turn-based combat readable on stream.
- **Unsupervised NMF Confirmation Across All `173,311` Reviews (`analyze.py`):**
  - Across `tbrpg_en_neg`, the top emergent failure topics with zero hand-picked keywords are: **Balance/RNG/Boss Damage (`21.3%`)**, **Story/Characters/Dialogue (`19.8%`)**, **Save/Crash/Battle Bugs (`12.6%`)**, **Early Access/DLC Scope (`11.7%`)**, **Slow Turn-Based Pacing (`9.6%`)**, **`Slay the Spire` Clone Fatigue (`9.4%`)**, **Boring/Repetitive Loop (`9.4%`)**, and **Broken Localization/Game-Breaking Bugs (`4.1%`)**.

---

# Part VI: Surgical 4-Gap Steam Audit (HTML AI Disclosures, Exact Language Totals, Unbiased Recent Reviews & Full-Text Dev Postmortems)

> Built specifically to close the 4 narrow Steam-launch unknowns flagged during the `dragonfab` audit (`surgical_audit.py` + `fetch_dev_retrospectives.py` -> tables `steam_ai_disclosures`, `language_totals`, `recent_reviews`, `dev_postmortems` in `game_intel.db`).

## 1. Official Steam HTML "AI Generated Content Disclosure" Box (`n=120` Store Pages)
Because Steam's `appdetails` JSON omits the AI disclosure box, we scraped the live HTML store pages across 4 balanced cohorts:

| Cohort | Pages Checked | Has Steam AI Disclosure Box | In-Game / Capsule AI Art |
| :--- | :---: | :---: | :---: |
| **2026 Paid Hits (`100+` rev)** | `35` | **`1` (`2.9%`)** | **`0 / 35` (`0.0%`)** |
| **25 Nearest `drakepg` RPG Peers** | `25` | **`1` (`4.0%`)** | **`0 / 25` (`0.0%`)** |
| **2026 Paid Flops (`5–30` rev)** | `35` | **`9` (`25.7%` — `8.9×` Hits)** | `8 / 35` |
| **2026 Stumbled Almost-Hits (`31–300` rev, `<78%`)** | `25` | **`8` (`32.0%` — `11.0×` Hits)** | `6 / 25` |

- **Zero (`0 / 60`) audited 2026 Paid Hits or Nearest RPG Peers used generative AI for in-game art or capsule art.** The single disclosed 2026 Hit (*DragonSword: Awakening*) explicitly stated *"Generative AI was NOT used to create any in-game content resources"*, and the single disclosed RPG Peer (*Siralim Ultimate*) explicitly stated *"AI is used exclusively to assist with language localization."*
- Even tiny AI disclosures (*"Less than 0.1% of visuals"*, *"Some store capsule art"*, *"Some minor SFX"*) concentrated heavily inside the Flop (`25.7%`) and Stumbled (`32.0%`) tiers. **Rule for `drakepg`: Zero AI art anywhere — including store capsules, promo banners, and SFX — and make your handmade paper-doll craft unmistakable.**

## 2. Exact Per-Language Review Totals on `drakepg`'s 25 Nearest Peers (`query_summary`, Uncapped)
Using Steam's `IUserReviewsService/GetAppReviews/v1/` `query_summary.total_reviews` eliminates the `40–60` sample cap and reveals the true regional revenue split:

- **When Western/indie Turn-Based RPGs localize into CJK, East Asia delivers `29%–55%` of ALL Steam reviews:**
  - *Our Adventurer Guild* (`3,783` rev — closest Guild/RPG peer): **`38.2%` CJK** (`18.7%` ZH-CN, **`10.8%` KO**, **`6.9%` JA**, `1.8%` TW)
  - *Epic Battle Fantasy 5* (`6,213` rev): **`29.0%` CJK** (`23.7%` ZH-CN, `2.3%` KO, `2.3%` TW, `0.7%` JA)
  - *Dwarves: Glory, Death and Loot* (`2,827` rev): **`41.7%` CJK** (`38.1%` ZH-CN > `30.6%` EN!)
  - *Attack of the Astrals* (`159` rev — small 2026 indie RPG): **`36.5%` CJK** (`33.3%` ZH-CN, `3.1%` TW)
  - *Monster Sanctuary* (`12,790` rev): **`33.5%` CJK** (`27.9%` ZH-CN) · *Vampire Crawlers* (`24,007` rev): **`34.3%` CJK** (`29.7%` ZH-CN)
  - *Helen's Mysterious Castle* (`974` rev — 1-hero peer): **`31.2%` CJK** (`17.7%` ZH-CN, **`9.5%` JA**, `2.5%` KO)
  - *Lethal Dungeon* (`306` rev): **`54.6%` CJK** (**`48.0%` JA!**)
- **What skipping Simplified Chinese costs:** *Bug Fables* (`6,140` rev, no ZH-CN) sits at `86.7%` EN / **`0.8%` ZH-CN** — compare against *EBF5*'s `23.7%` ZH-CN at the exact same scale (~`1,400+` Chinese reviews left on the table). *Sculplings* (`232` rev, EN-only) sits at `91.8%` EN / `0.0%` ZH-CN.
- **Exact Localization ROI Order for `drakepg`:** **1) Simplified Chinese (`ZH-CN`)** (`18%–38%` lift on Western RPG peers), **2) Japanese (`JA`) + Korean (`KO`)** (`7%–11%` lift on guild/1-hero RPGs like *Our Adventurer Guild* & *Helen's Mysterious Castle*).

## 3. Helpful-Sort Negativity Bias Check (`525` Unbiased Chronological `recent_reviews` on 15 Nearest Peers)
Comparing `filter=0` (Most Helpful) against `filter=1` (Chronological Recent) vs. true lifetime Steam score across 15 nearest peers:
- **Helpful-sort leans `-8.0 pts` more negative than reality** on average (and up to `-27.5 pts` on *He is Coming* [`57.5%` helpful vs `85.0%` true / **`97.1%` recent**], `-24.8 pts` on *Dwarves*, `-18.3 pts` on *Sol Cesto* [`73.3%` helpful vs **`94.3%` recent**], `-16.9 pts` on *Shroom and Gloom* [`77.5%` helpful vs **`97.1%` recent**]).
- **Chronological `recent` reviews (`n=525`, `90.9%` positive)** tracked within `-2.4 pts` of true lifetime score — and surfaced instant `<30 min` technical refund triggers on our nearest peers: **missing fullscreen / window-size toggle** (*EBF5* `0.2h`, *Sonny* `0.2h`, *Helen's Mysterious Castle* `0.4h`), **wrong skill tooltips**, and **paid respec** (*Sonny* `7.7h`).

## 4. Full-Text Indie RPG Developer Postmortems (`12` Articles, `15,505` Words in `dev_postmortems`)
Replacing 2-line web search snippets with full developer write-ups directly from our nearest peers:
- **Matt Roszak (*Epic Battle Fantasy 4* Postmortem 2, `2,422w` & *Find Matt's Cats* 2026 Postmortem, `3,869w`):**
  - *EBF4* sold **255,000 copies** (~115K direct Steam, ~140K bundles) and still sold 7–8 copies/day 5 years post-launch **with zero Metacritic reviews, zero major YouTubers, and `$0` paid ads** — because the free web version acted as a perpetual demo funnel and Steam's discovery tail rewarded high ratings.
  - His 2026 retrospective explicitly warned new ground-up projects against **Scope Creep** and **late Save-System architecture** (*"saving system was one of the last features I programmed — no unified state structure"*).
- ***Shroom and Gloom* (Oct 2026 EA Launch Postmortem, `1,410w`):** Kept a public playable prototype/demo live continuously before launch → **`111,722` EA players**, **`1,963` reviews (`93%` pos)**, and **`149,000` new wishlists** in Month 1.
- ***Vampire Crawlers* (Next Fest Demo Postmortem, `462w`):** Passed **`420,000+` wishlists** via Next Fest demo (*"watching players jump in and immediately try to break things remains one of the most useful parts of releasing a demo"*).
- ***Monster Sanctuary* (Post-Launch Roadmap, `771w`):** Had to add a **Casual Mode** post-launch specifically because players hit difficulty walls in the **Abandoned Tower**, plus extra **secret chests** and **hero sprite customization**.
- ***He is Coming* (`532w`) & *EBF4* 10-Yr Update (`1,537w`):** Both prioritized **Steam Deck legibility (bigger text & icons)** and *He is Coming* patched in **PvE Item Banishes** to eliminate bad-RNG frustration (jumping its recent EN score to **`97.1%`**!).

---

# Part VII: Overnight Scale-Up (`865` AI-Disclosure Audits, `200`-RPG 10-Language ROI, `98` Dev Retrospectives & Launch Playbooks)

> **Final Verified Overnight Scale (`2026-12-06`):** `2,698` games (`0` errors), `173,311` 5-language reviews + **`2,486` unbiased chronological `recent_reviews`** (`1,575` EN `88.7%` + `911` ZH-CN `82.7%` across `50` RPGs), **`2,200` uncapped 10-language `query_summary` totals** across `200` Turn-Based RPGs, **`865` live Steam HTML AI-disclosure audits**, **`98` full-text developer retrospectives (`99,830` words)**, **`369` velocity snapshots**, and **`10` capsules + `75` Battle-HUD screenshots** inspected.

## 1. Definitive 865-Page Steam HTML AI-Disclosure Proof
Scaling our HTML AI-disclosure audit from `120` → **`865` live Steam store pages** (including `502` Turn-Based Indie RPGs + `338` broad 2026 releases) locked down the single clearest commercial moat in 2026:
- **2026 Stumbled Almost-Hits (`n=96`):** **`40.6%`** (`39/96`) disclose AI (`5.0×` higher than 2026 Hits!).
- **2026 Paid Flops (`n=118`):** **`38.1%`** (`45/118`) disclose AI (`4.7×` higher than 2026 Hits!).
- **Turn-Based RPG Paid Flops (`n=169`):** **`17.8%`** (`30/169`) disclose AI (`5.1×` higher than RPG Hits!).
- **Turn-Based RPG Hits (`500+` rev, `n=172`):** Only **`3.5%`** (`6/172`) disclose AI — and those 6 averaged **`8.1×` fewer reviews (`935` vs. `7,563`)** than non-AI RPG Hits!
- **2026 Paid Hits (`100+` rev, `n=124`):** Only **`8.1%`** (`10/124`) disclose AI — and those 10 averaged **`-8.1 pts` lower rating (`78.7%` vs. `86.8%`)** and **`4.5×` fewer reviews (`8,392` vs. `37,816`)**!

## 2. True 10-Language Localization ROI (`158` Western-First Turn-Based Indie RPGs, Uncapped)
Removing sample caps across `200` Turn-Based RPGs (`158` Western-first with EN ≥ `25%`) reveals the exact global review share and localization lift:
- **#1 Simplified Chinese (`ZH-CN`):** **`15.06%`** avg (`12.09%` median) when supported vs. `2.61%` unsupported (**`5.8×` lift**; `32.19%` across all 200 RPGs). Add `ZH-TW` (`+2.40%`) cheaply.
- **#2 Russian (`RU` — surprise volume #2!):** **`10.59%`** avg (`8.14%` median) when supported vs. `3.46%` unsupported (**`3.1×` lift**) — huge Steam review-count & algorithm multiplier.
- **#3 Brazilian Portuguese (`PT-BR`):** **`4.61%`** avg (`2.79%` median, `2.3×` lift) — beats German (`3.52%`), French (`3.45%`), and Spanish (`3.39%`) on Western RPGs!
- **#4 Korean (`KO`) & Japanese (`JA`):** `3.74%` KO (**`4.7×` lift**) and `3.34%` JA (**`7.4×` lift — highest relative jump on Steam**, `0.45%` without JA → `3.34%` with JA at full USD-equivalent pricing!).

## 3. Turn-Based RPG Tag Win-Rates (`188` Hits vs. `174` Paid Flops) & Accompanying Playbooks
- **Top Winning RPG Tags for `drakepg`:** `Turn-Based` (**`2.82×`**), `Character Customization` (**`2.70×`**), `Comedy` (**`2.39×`**), `Strategy` (**`1.77×`**), `Singleplayer` (**`1.74×`**), `Funny` (**`1.68×`**), `Turn-Based Combat` (`1.23×`).
- **Worst Crowded Flop Tags (BAN from Top 5):** `Top-Down` (`0.12×`), `Grid-Based Movement` (`0.22×`), `2D` (`0.28×` — `28.7%` of flops!), `JRPG` (`0.48×` — `40.8%` of flops!), `Party-Based RPG` (`0.60×`), `Dungeon Crawler` (`0.62×`), `Casual` (`0.70×`).
- **Companion Studio Playbooks Produced Overnight:**
  - `STEAM_LAUNCH_BLUEPRINT.md` (15-tag stack, 10-language ROI, capsule + 5-screenshot storyboard, 3 store copy drafts, demo cut-line & `<30 min` anti-refund QA checklist).
  - `CREATOR_SEEDING_LIST.md` (40+ peer-verified EN / CN / KR / JP creators & outreach timeline + cold-pitch template).
  - `PERKS_AND_SPIRE_BRIEF.md` (ready for Claude's Picks #2 & #3 sprints).
