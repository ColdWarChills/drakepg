# `drakepg` Design Brief: Level-Up Perks (Pick #2), Secret Rooms (Pick #3) & The Spire Economy

> **Source:** Mined directly from `2,293` native reviews (`1,029` EN + `1,264` ZH-CN/KO/JA) across the **25 nearest `drakepg` peers** in `game_intel.db` (*Epic Battle Fantasy 4/5*, *Bug Fables*, *Swords & Souls: Neverseen*, *Sonny*, *He is Coming*, *Helen's Mysterious Castle*, *Dragon Cliff*, *Our Adventurer Guild*, *Sculplings*, *Shroom and Gloom*, *Sol Cesto*, *Vampire Crawlers*, *Dwarves: Glory, Death and Loot*, *Monster Sanctuary*, *Siralim Ultimate*, *Look Outside*, *Felvidek*, *Lucky Tower Ultimate*) + `12` full-text developer retrospectives (`15,505` words).
> **Purpose:** Concise "steal this / dodge this" rules for Claude's next two sprints (**Pick #2: 1-of-2 Level-Up Perks** and **Pick #3: Secret-Room Gear & Spire Rewards**).

---

## 1. Pick #2: 1-of-2 Level-Up Perks (`84.4%` positive across peer mentions)

### What Players Love
- **Bonkers-feeling synergies that stay easy to grasp** (*Vampire Crawlers* `up=95`, *Our Adventurer Guild* `up=38`): Players love perks that amplify an identity they already chose (e.g., status spread, crit-on-status, free weapon-swap proc, cooldown refund on Weak Spot).
- **Cheap / frictionless respec** (*Monster Sanctuary* `up=42`): Being able to reset perks with a cheap Brindlemoor item lets players experiment freely with new status-payoff gear instead of restarting or consulting a wiki.
- **No "dead stat" levels:** Filling stat-only levels with a crisp 1-of-2 perk decision gives every level-up an immediate story.

### 4 Peer Failure Traps to Dodge
1. **Hiding the player's build on the perk picker (*Vampire Crawlers*, `up=329`!):** Top complaint was *"you can't see your deck when you have to choose upgrades."*
   - **Rule for `drakepg`:** On the level-up 1-of-2 modal, display a compact strip of the hero's **carried skills & equipped status-payoff gear**, or tag matching perks directly (e.g., `Synergizes with Gas Shot / Twin Cut`).
2. **Dead / off-class random rolls (*Our Adventurer Guild* `up=14`, *He is Coming* `up=42`):** Getting warrior/dex traits on a mage or zero-synergy rolls feels rigged.
   - **Rule for `drakepg`:** Curate class-aligned pairs (or guarantee at least 1 of the 2 choices feeds a status/element the hero can actually apply) — never pure unguarded RNG.
3. **Passive bloat & rigid set lock-in (*Monster Sanctuary* `up=42`, *Dwarves* `up=17`):** Late-game *"vomit of 30+ passives"* exhausts players, and mandatory rigid equipment sets kill mix-and-match creativity.
   - **Rule for `drakepg`:** Keep total active perks compact (~6–10 crisp, distinct perks over a full playthrough), each readable in one line.
4. **Locking build perks behind grindy meta-currency (*Sol Cesto* `up=38`):** Give players real perk choices right from early level-ups — don't gate buildcraft behind currency sinks.

---

## 2. Pick #3: Secrets & Hidden Side Rooms (`82.9%` positive across peer mentions)

### What Players Love
- **Every hidden chest has a *named, build-changing item*, never filler gold** (*Helen's Mysterious Castle* `93.2%`, *Epic Battle Fantasy 5* `up=28`: *"Every piece of equipment, every skill you learn, has purpose — from starter gear to post-Secret Boss items"*).
- **Charming micro-interactions & cheeky world secrets** (*Sol Cesto* `up=60` / ZH `up=148` praising hidden interactive props on the shopkeeper's table; *Felvidek* `up=27` praising wandering into unique encounters and distinct gear).
- **In-game Compendium / Codex tracking** (*He is Coming* `up=31`, `1,375h` player): Showing locked silhouettes with zone hints turns exploration into a rewarding checklist without spoiling the puzzle.

### 3 Peer Failure Traps to Dodge
1. **"Wiki-mandatory" secrets (*Monster Sanctuary* `up=15`) vs. "Zero mystery on a 1-screen map" (*Vampire Crawlers* `up=54`):**
   - **Rule for `drakepg`:** Use your **layered paper-cutout art** for fair visual tells — a slightly curled paper corner, a faint brass-pin glint, a loose trapdoor tab in a parallax room. Observant players spot it naturally without needing a guide.
2. **Trash chests & currency clutter (*Siralim Ultimate* `up=28`):** *"Looting random chests... shoveling massive amounts of mostly useless items."*
   - **Rule for `drakepg`:** Fewer hidden rooms, **100% meaningful rewards** — each side room holds a unique status-payoff accessory, a rare skill book, an optional mini-boss, or a distinct visible paper-doll piece.
3. **Unrewarded hidden paths (*Shroom and Gloom* ZH `up=26`):** Top Chinese negative review specifically called out being hyped for a hidden path that paid off poorly. Make secret rooms feel special visually and mechanically.

---

## 3. The Spire, Rework Tab & Economy (`80.5%` positive; top source of mid/late-game drop-off)

### 5 Peer Failure Traps to Dodge
1. **"Dead Gold by Mid-Game" (*Sol Cesto* `up=123`, *Vampire Crawlers* `up=192`, *Swords & Souls: Neverseen* `6,584` rev):**
   - *"Money just loses all meaning in the mid-game because you already have all permanent upgrades... pads out runs and adds unnecessary clutter."*
   - **Rule for `drakepg`:** Stop paying plain gold on upper Spire floors. Pay **Spire milestones** in: (a) unique status-payoff gear/relics, (b) visible paper-doll cosmetic pieces/pins, (c) perk-respec tokens or targeted Rework locks (lock 1 good stat line while rerolling the other).
2. **Rework cost spiral & instant gear obsolescence (*Dragon Cliff* `8,243` rev, ZH `up=16` & EN `up=10`):**
   - Players roasted *Dragon Cliff* because upgrade/reforge costs outran fight payouts, old gear turned worthless the moment monsters leveled up, and dozens of micro-variant weapons (`+2%` differences) clogged inventory filtering.
   - **Rule for `drakepg`:** Keep gear pieces **distinct by effect** (e.g., `+15% vs Burning`, `Apply Chill on Crit`), allow upgrading a favorite effect-bearing piece to current tier so builds aren't invalidated every 2 levels, and cap Rework cost cleanly against normal fight income.
3. **Basic stat upgrades making combos pointless (*Shroom and Gloom* EN `up=83` & JA `up=1`, `20.1h`):**
   - Both EN and JP players blasted *Shroom and Gloom* because over-upgrading 1 basic attack card turned every class into the exact same spam loop and made clever mechanics irrelevant.
   - **Rule for `drakepg`:** Keep Rework stat scaling modest so **status-payoff synergies & Weak Spots** remain the biggest damage multiplier (not raw +ATK inflation).
4. **Forced manual slog through trivial Spire floors (*Sol Cesto* `up=123`, *Dwarves* `up=169`):**
   - Don't force players to click through already-trivial early floors every run. Offer **Spire floor checkpoints** (start at Floor 5 / 10 / 15 once cleared) and/or optional risk/reward modifiers.
5. **Mandatory grind walls vs. Casual accessibility (*Banner of the Maid* `up=90`, *Monster Sanctuary* Dev Roadmap `771w` & JA `up=26`):**
   - *Monster Sanctuary*'s own developer roadmap admitted they had to patch in a **Casual Mode** after launch because players hit walls in the **Abandoned Tower**, while Japanese players (`up=26`) warned against turning a cozy RPG into a single-solution optimization puzzle.
   - **Rule for `drakepg`:** Keep main story & early Spire beatable with *any* sensible synergy (plus an accessible difficulty option), while saving harsh min-max optimization for optional upper Spire floors & Secret Bosses.

---

## 4. Quick Cross-Check from CJK Peer Reviews & Dev Postmortems
- **Chinese & Japanese players (`Vampire Crawlers` ZH `up=260`/`259`, JA `up=17`):**
  - Explicitly praised letting players feel clever & powerful instead of nerfing fun builds or turning trash mobs into HP sponges.
  - Specifically asked for **clear buff/status duration tags** (`this turn only` vs `whole battle` vs `whole floor`) and **sorting/filtering** once skill/gear lists grow.
- **Developer Postmortems (*EBF4* `2,422w`, *Find Matt's Cats* `3,869w`, *He is Coming* `532w`, *EBF4 10-Yr* `1,537w`):**
  - **Save-state architecture early** (*Matt Roszak, 2026*): Lock your unified save schema *before* adding perks + secret-room flags + Spire checkpoints so state never drifts.
  - **Steam Deck / readable font sizing** (*He is Coming*, *EBF4 10-Yr*): Turn-based 1-hero RPGs are prime Steam Deck games — keep perk cards & status badges readable at `1280×800`.
  - **Item/perk banish or reroll** (*He is Coming* PvE update): Letting players reroll a perk choice once (or banish an unwanted gear line in Rework) dramatically cuts "bad RNG" reviews.
