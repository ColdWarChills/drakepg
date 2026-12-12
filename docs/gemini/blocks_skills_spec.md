# Block Skill Roster Spec (Mapping All 72 Skills from `src/data/skills.ts`)

*Companion to `Music/blocks_spec_v2.md` and `docs/BUILD_VARIETY_SPEC.md`. Every existing skill in `src/data/skills.ts` (`37` hand-written + `24` elemental families + `8` wards + `3` generic = `72`) is mapped below so zero content or book sources are lost.*

---

## 1. Loadout & Build Rules

| Slot | Count | What Goes In | Why |
| :--- | :---: | :--- | :--- |
| **Block Kinds** | `3` | Pick `3` known Block Kinds (`Slot 1`, `Slot 2`, `Slot 3`) | Keeps the `9`-block bag (`3` of each) crisp so `×2` / `×3` runs form reliably in a `6`-slot tray. |
| **Special** | `1` | Pick `1` known Special | **Slot-pattern driven** (`1→2→1`, `1→2→3`, `2→1→2`, etc.) — swapping any Block Kind never breaks your Special! |
| **Ward / Utility Charm** | `1` | Pick `1` learned Element Ward or `Meditate` | Keeps Wards & `Meditate` useful without polluting the `9`-block bag with dead non-combat blocks. |
| **Fixed Battle Buttons** | `2` | `Defend` (`×0.4`, `2.2`s) + `Potion` (`+40` HP, `14`s rest) | Always reachable outside the tray (`Play Dead` upgrades the Flee button passively). |

**Universal Scaling Curves (`blocks_spec_v2.md` baseline):**
- **Standard Attack Kind:** `×1` `0.26x` (`0%` status) · `×2` `0.63x` (`50%` status) · `×3` `1.15x` (`100%` status)
- **Utility / DoT / Shield Attack Kind:** `×1` `0.18–0.24x` (`25%` status) · `×2` `0.44–0.58x` (`50–65%` status) · `×3` `0.82–1.05x` (`100%` status)
- **Pure Heal Kind:** `×1` `7–8%` · `×2` `15–21%` · `×3` `24–42%` max HP (lower raw heal when paired with Regen or Shield)
- **All Block Plays & Specials:** `100%` hit (never miss). Playing any `×3` or Special refills `+0.8`s Focus and gains `+15%` **Flow** damage/heal at normal speed.
- **Status Duration Rule:** `1` old turn = `5.2`s fight time (`2`t = `10.4`s, `3`t = `15.6`s, `4`t = `20.8`s).
- **Special Pattern Rule:** Patterns never place two identical slots side-by-side (`1→2→1`, `1→2→3`, `3→1→2`, `2→1→2`, `2→3→2`, `1→3→1`, `3→1→3`), so players never accidentally collapse a Special with a `×2` match. Every pattern occurs at exact natural rate `1/27` (`3.7%`).

---

## 2. Warrior (`8` Equippable Kinds + `4` Specials)

Weapon auto-attack: **Sword** `0.26x` every `2.3`s (`90%` hit); any `×3` deals `+15%` damage.

### Warrior Block Kinds
| Kind | Source (`BUILD_VARIETY_SPEC`) | `×1` Run | `×2` Run | `×3` Run | Maps Old Skills |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Strike** *(Starter 1)* | Level 1 (Prologue) | **Heavy Jab** · `0.26x` weapon | **Cleave** · `2×0.32x`, `50%` Shock (`10.4`s) | **Skull Splitter** · `1.15x` **Blunt**, `100%` Shock (`10.4`s) | `Heavy Strike`, `Cleave`, `Skull Splitter` |
| **Guard** *(Starter 2)* | Level 2 (Prologue) | **Brace** · `0.18x` + `×0.65` next-hit shield | **Shield Wall** · `0.44x` + `×0.48` shield | **Bulwark** · `0.82x` **Blunt** + `×0.35` shield + `100%` Weaken (`10.4`s) | Starter defensive kit |
| **Shout** *(Starter 3)* | Level 3 (Ch 1) | **Grit** · War Cry `+30%` dmg (`5.2`s) | **War Cry** · `+30%` dmg (`10.4`s) + `8%` heal | **Second Wind** · `+30%` dmg (`20.8`s) + `25%` heal | `War Cry`, `Second Wind` |
| **Sunder** | Level 6 Book | **Chip** · `0.24x` weapon | **Crack** · `0.58x`, `50%` Expose (`-25` res, `15.6`s) | **Sunder** · `1.05x`, `100%` Expose (`15.6`s) + Shock (`10.4`s) | `Sunder` |
| **Bash** | Boss: **The Thornheart** (Lv 5) | **Pommel** · `0.24x` **Blunt** | **Concuss** · `0.58x` **Blunt**, `-1.5`s enemy cast | **Shield Bash** · `1.05x` **Blunt**, `-3.5`s cast (`60%` Stun `4.5`s non-boss; `+20%` vs boss) | `Shield Bash` |
| **Iron Skin** | Boss: **The Bogmother** (Lv 8) | **Harden** · `-20%` dmg taken (`5.2`s) | **Iron Plate** · `-30%` dmg taken (`10.4`s) | **Iron Skin** · `-40%` dmg taken (`15.6`s) + `+0.8`s extra Focus | `Iron Skin` |
| **Bloodlust** | Boss: **The Stormcoil** (Lv 10) | **Sap Cut** · `0.22x`, `35%` lifesteal | **Rend** · `0.54x`, `45%` lifesteal | **Bloodlust** · `1.02x`, `55%` lifesteal + `100%` Bleed (`15.6`s) | `Bloodlust` |
| **Rally** | Guild **Rank C** (Lv 11) | **Breathe** · Heal `7%` max HP | **Steady** · Heal `15%` + Regen (`10.4`s) | **Rallying Roar** · Heal `22%` + Regen (`15.6`s) + `-25%` dmg taken (`5.2`s) | `Rallying Roar` |

### Warrior Specials (Equip 1)
| Special | Pattern | Source | Effect (`100%` Hit) | Maps Old Skill |
| :--- | :---: | :--- | :--- | :--- |
| **Breaker** *(Starter)* | `3 → 1 → 2` | Level 4 (Ch 1) | `1.48x` weapon + instant **Defend** (`×0.4`, `2.2`s) | Starter Special |
| **Warbreaker** | `1 → 3 → 1` | First **Heroic Win** (Lv 6) | `1.65x` weapon (`+35%` vs enemies under `50%` HP) | Fills Warrior Heroic slot |
| **Earthshaker** *(epic pose)* | `1 → 2 → 1` | Boss: **Old Snowmaw** (Lv 12) | `1.55x` **Earth Blunt** + `100%` **Weaken** (`10.4`s) + `-2.5`s cast | `Earthshaker` |
| **Titan's Wrath** *(epic pose)* | `2 → 1 → 2` | Class Quest (Lv 20) | `2.10x` weapon (ignores `50%` weapon armor) + `100%` **Shock** | `Titan's Wrath` |

---

## 3. Mage (`7` Equippable Kinds + `5` Specials)

Weapon auto-attack: **Staff Bolt** `0.27x` magic in staff's element every `2.4`s (`90%` hit) and shaves `0.55`s off the next block drop *(maps `Staff Bolt`)*.

### Mage Block Kinds
| Kind | Source (`BUILD_VARIETY_SPEC`) | `×1` Run | `×2` Run | `×3` Run | Maps Old Skills |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Fire** *(Starter 1)* | Level 1 (Prologue) | **Ember** · `0.26x` Fire | **Fireball** · `0.63x` Fire, `50%` Burn (`15.6`s) | **Pyre** · `1.15x` Fire, `100%` Burn (`15.6`s) | `Fire Bolt` + starter Fire |
| **Wind** *(Starter 2)* | Level 2 (Prologue) | **Gust** · `0.26x` Wind | **Squall** · `0.63x` Wind, `50%` Weaken (`10.4`s) | **Gale** · `1.15x` Wind, `100%` Weaken (`10.4`s) | `Wind Bolt`, `Gale` |
| **Support** *(Starter 3)* | Level 2 (Ch 1) | **Mend** · Heal `8%` max HP | **Renewal** · Heal `21%` max HP | **Stone Aegis** · Heal `42%` + Defend (`2.2`s) + `+25` Earth res (`10.4`s) | `Mend`, `Stone Skin` |
| **Frost** | Level 3 Book | **Ice Shard** · `0.26x` Ice | **Frost Lance** · `0.63x` Ice, `50%` Chill (`-20%` cast speed, `10.4`s) | **Deep Freeze** · `1.10x` Ice, `100%` Chill + `35%` **Freeze** (`4.5`s pause, `40%` cap + Thawed) | `Frost Lance`, `Ice Bolt` |
| **Spark** | Level 5 Book | **Arc** · `2×0.13x` Energy | **Spark Chain** · `3×0.21x` Energy, `50%` Shock (`10.4`s) | **Arc Surge** · `4×0.29x` Energy, `100%` Shock (`10.4`s) + breaks `2` shell hits | `Spark Chain`, `Energy Bolt` |
| **Shadow** | First **Heroic Win** (Lv 6) | **Hex** · `0.22x` Dark | **Blight** · `0.54x` Dark, `60%` Shadow Rot (`15.6`s) | **Shadow Hex** · `0.95x` Dark, `100%` **Shadow Rot** (`20.8`s, Dark DoT & `-15` all res) | `Shadow Hex` |
| **Sunburst** | Boss: **The Bogmother** (Lv 8) | **Light Bolt** · `0.24x` Light | **Solar Ray** · `0.56x` Light, `30%` lifesteal, `50%` Crit Focus | **Sunburst** · `1.02x` Light, `45%` lifesteal + `100%` **Crit Focus** (`+25%` crit, `10.4`s) | `Light Bolt`, `Sunburst` |

### Mage Specials (Equip 1)
| Special | Pattern | Source | Effect (`100%` Hit) | Maps Old Skill |
| :--- | :---: | :--- | :--- | :--- |
| **Firestorm** *(Starter)* | `1 → 2 → 1` | Level 4 (Ch 1) | `1.60x` Fire + `100%` **Burn** (`15.6`s) + **Weaken** (`10.4`s) | Starter Special |
| **Meteor** | `1 → 2 → 3` | Boss: **The Thornheart** (Lv 5) | `1.85x` Fire (`heavy` fx) + `100%` **Burn** (`15.6`s) + `+1.0`s Focus | `Meteor` |
| **Tidal Wave** | `2 → 3 → 2` | Boss: **The Stormcoil** (Lv 10) | `1.75x` Water + Heal `20%` max HP + **Regen** (`15.6`s) | `Tidal Wave` |
| **Thunderstorm** | `2 → 1 → 2` | Guild **Rank C** (Lv 11) | `4 × 0.46x` (`1.84x`) Energy + `100%` **Shock** + breaks `4` shell hits | `Thunderstorm` |
| **Tempest** | `1 → 3 → 1` | Boss: **Old Snowmaw** (Lv 12) | `1.70x` Wind + `100%` **Weaken** (`15.6`s) + `-2.5`s enemy cast | Old Snowmaw Mage `Gale` upgrade |
| **Cataclysm** | `3 → 1 → 3` | Class Quest (Lv 20) | `2.15x` **Staff Element** (`+25%` if elemental staff) + `100%` element status | `Cataclysm` |

---

## 4. Rogue (`8` Equippable Kinds + `4` Specials)

Weapon auto-attack: **Dagger** `2 × 0.15x` every `2.1`s (`90%` hit); playing any `×1` run shaves `0.55`s off the next block drop.

### Rogue Block Kinds
| Kind | Source (`BUILD_VARIETY_SPEC`) | `×1` Run | `×2` Run | `×3` Run | Maps Old Skills |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Poison** *(Starter 1)* | Level 1 (Prologue) | **Gas Shot** · `0.18x`, `25%` Poison (`15.6`s) | **Venom Vial** · `0.44x`, `65%` Poison (`15.6`s) | **Envenom** · `0.82x`, `100%` Poison (`20.8`s, ignores armor) | `Gas Shot`, `Envenom` |
| **Cut** *(Starter 2)* | Level 2 (Prologue) | **Quick Slash** · `0.26x` (`+50%` vs Poisoned) | **Twin Cut** · `2×0.32x` (`+50%` vs Poisoned) | **Assassinate** · `1.15x` (`+50%` vs Poisoned, `+25%` crit) | `Twin Cut`, `Assassinate` |
| **Trick** *(Starter 3)* | Level 3 (Ch 1) | **Feint** · `0.18x`, `25%` Smoke (`5.2`s) | **Misdirect** · `0.44x`, `65%` Smoke (`10.4`s) | **Smoke Bomb** · `0.82x`, `100%` Smoke (`15.6`s) + `+0.5`s Focus | `Smoke Bomb` |
| **Bandage** | Level 2 Book | **Patch** · Heal `7%` max HP | **Wrap** · Heal `15%` + Regen (`10.4`s) | **Field Mend** · Heal `24%` + Regen (`15.6`s) + cleanse `1` DoT | `Bandage` |
| **Expose** | Boss: **The Thornheart** (Lv 5) | **Probe** · `0.22x` weapon | **Find Gap** · `0.52x`, `60%` Expose (`-25` all res, `15.6`s) | **Expose Weakness** · `0.98x`, `100%` Expose (`15.6`s) + `+20%` crit on next run | `Expose Weakness` |
| **Knives** | Guild **Rank D** (Lv 7) | **Throw** · `2×0.13x` | **Flurry** · `3×0.21x` (`0.63x`) | **Fan of Knives** · `5×0.23x` (`1.15x`, breaks `3` shell hits, `-0.8`s next drop) | `Flurry`, `Fan of Knives` |
| **Venomburst** | Boss: **The Bogmother** (Lv 8) | **Acid Tip** · `0.20x` (`+35%` vs Poisoned) | **Fester** · `0.50x`, extends active Poison `+5.2`s | **Toxic Rupture** · `0.92x` + triggers `2` immediate Poison ticks without removing Poison | Upgrades Rogue Bogmother `Envenom` reward |
| **Bleed** | Boss: **Old Snowmaw** (Lv 12) | **Nick** · `0.22x`, `25%` Bleed (`15.6`s) | **Gash** · `0.52x`, `65%` Bleed (`15.6`s) | **Hemorrhage** · `0.96x`, `100%` Bleed (`20.8`s) + `+35%` vs Marked/Poisoned | `Hemorrhage` |

### Rogue Specials (Equip 1)
| Special | Pattern | Source | Effect (`100%` Hit) | Maps Old Skill |
| :--- | :---: | :--- | :--- | :--- |
| **Ambush** *(Starter)* | `1 → 2 → 3` | Level 4 (Ch 1) | `1.32x` weapon (`+50%` vs Poisoned) + `100%` **Poison** (`15.6`s) | Starter Special |
| **Death Mark** | `1 → 3 → 1` | First **Heroic Win** (Lv 6) | `1.50x` weapon + `100%` **Marked** (`+30%` all damage taken, `20.8`s) | `Death Mark` |
| **Shadowstep** | `1 → 2 → 1` | Boss: **The Stormcoil** (Lv 10) | `1.65x` **Dark**, `+50%` crit chance + `100%` **Smoke** (`10.4`s) | `Shadowstep` |
| **Thousand Cuts** | `2 → 3 → 2` | Class Quest (Lv 20) | `8 × 0.25x` (`2.00x`) strikes, independent crits + `-1.5`s next drop | `Thousand Cuts` |

---

## 5. Elemental Family Books (`24` Skills → Shop-Bought Elemental Block Kinds)

Preserves `BUILD_VARIETY_SPEC.md` towns, prices (`20g × readLevel`), and Elite pity drops (`30%`, sure by `4`th Elite):
- **Shapes (`3` base vector icons tinted across `8` elements):**
  - Warrior: **`<Element> Strike`** (`0.26 / 0.63 / 1.15x` weapon melee in element)
  - Mage: **`<Element> Bolt`** (`0.26 / 0.63 / 1.15x` magic in element — Mage already knows `Fire` & `Wind`!)
  - Rogue: **`<Element> Knives`** (`2×0.13 / 3×0.21 / 4×0.29x` pierce in element)
- **Weapon Match Bonus:** **`+20%` damage** when your equipped weapon shares that element (lights up an element badge on the block!).
- **Status Scaling (`0% / 50% / 100%` on `×1 / ×2 / ×3`):**
  - **Fire** *(Brindlemoor Lv 3, `60g`)*: **Burn** (`15.6`s)
  - **Earth** *(Brindlemoor Lv 3, `60g`)*: **Stone Skin** on self (`-30%` dmg taken, `5.2`s)
  - **Wind** *(Brindlemoor Lv 3, `60g`)*: **Weaken** (`-25%` enemy dmg, `10.4`s)
  - **Water** *(Reedwatch Lv 7, `140g`)*: **Regen** on self (`8%`/tick, `10.4`s)
  - **Energy** *(Reedwatch Lv 7, `140g`)*: **Shock** (`+15%` dmg taken, `10.4`s)
  - **Ice** *(Hearthold Lv 11, `220g`)*: **Freeze** (`4.5`s cast pause, `40%` max + `Thawed`; bosses get `Chill` `-20%` cast speed)
  - **Light** *(Ch 4+ Lv 16)*: **Crit Focus** on self (`+25%` crit, `10.4`s)
  - **Dark** *(Ch 4+ Lv 16)*: **Shadow Rot** (`15.6`s, Dark DoT & `-15` all res)

---

## 6. Wards & Generic Books (`11` Skills → Zero Tray Bloat)

| Old Book(s) | Source | New Block-System Form |
| :--- | :--- | :--- |
| **`Fire`..`Dark Ward`** (`8` books) | Town shops (`60g / 140g / 220g`) | **Ward Charm (Equip 1):** Infuses your `Defend` button — pressing `Defend` also grants **`+40` resist** to that element for `15.6`s (`3` turns). Fits telegraphed boss wind-ups without wasting a block slot! |
| **`Field Dressing`** | Brindlemoor shop (Lv 2) | **Generic Block Kind:** Any class can slot it (`×1` `6%`, `×2` `16%`, `×3` `30%` heal). |
| **`Play Dead`** | Bramble Hideout chest (Lv 3) | **Passive Flee Upgrade:** Upgrades the out-of-column Flee action to `100%` sure flee (non-bosses). |
| **`Meditate`** | Eel Pools chest (Lv 7) | **Focus Charm (Equip 1):** Passive **`+25%` Focus regen speed** (`0.45/s → 0.56/s`) + reduces Focus lockout threshold (`0.35s → 0.20s`). Replaces obsolete MP restore. |

---

## 7. Complete Accounting Check (`72 / 72`)
- Warrior hand-written (`12`): all `12` mapped (`Heavy Strike, Cleave, Skull Splitter, Second Wind, War Cry, Sunder, Shield Bash, Iron Skin, Bloodlust, Rallying Roar, Earthshaker, Titan's Wrath`).
- Mage hand-written (`12`): all `12` mapped (`Staff Bolt, Mend, Stone Skin, Frost Lance, Spark Chain, Meteor, Shadow Hex, Sunburst, Tidal Wave, Gale, Thunderstorm, Cataclysm`).
- Rogue hand-written (`13`): all `13` mapped (`Gas Shot, Envenom, Twin Cut, Assassinate, Smoke Bomb, Bandage, Flurry, Fan of Knives, Expose Weakness, Death Mark, Shadowstep, Hemorrhage, Thousand Cuts`).
- Elemental Families (`24`), Elemental Wards (`8`), Generic (`3`): all `35` mapped.
- **Total: `72 / 72` skills accounted for.**
