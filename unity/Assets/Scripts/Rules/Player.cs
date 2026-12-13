using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    public class QuestState
    {
        /// <summary>active or done.</summary>
        public string Status;
        public int Count;
    }

    public class InventoryEntry
    {
        public string ItemId;
        public int Qty;
    }

    /// <summary>Everything that gets saved: the same JSON shape as the TypeScript `PlayerData` (save version 15).</summary>
    public class PlayerData
    {
        public string Name;
        public int Level;
        public double Xp, Gold;
        public Stats BaseStats;
        public double Hp, Mp;
        public Dictionary<string, Gear> Equipment;
        public List<InventoryEntry> Inventory = new List<InventoryEntry>();
        public List<Gear> Gear = new List<Gear>();
        public int NextUid;
        public Location Location;
        public string ClassId;
        public int StatPoints;
        public Dictionary<string, QuestState> Quests = new Dictionary<string, QuestState>();
        public Dictionary<string, double> LootPity = new Dictionary<string, double>();
        public Dictionary<string, double> BossGrit = new Dictionary<string, double>();
        public List<string> Seen = new List<string>();
        public List<string> FreshSkills = new List<string>();
        public List<string> Loadout = new List<string>();
        public List<string> Visited = new List<string>();
        public string LastTown;
        public List<string> GuardsBeaten = new List<string>();
        public GuildState Guild = new GuildState();
        /// <summary>Skills learned from books, in the order read (Books.cs). Save v16; since v23 the level skills above level 1 too.</summary>
        public List<string> Learned = new List<string>();
        /// <summary>Elite kills without a book drop, per loot table. Save v16.</summary>
        public Dictionary<string, double> BookPity = new Dictionary<string, double>();
        /// <summary>The tower: highest floor cleared and marks (Tower.cs). Save v17.</summary>
        public TowerState Tower = new TowerState();
        /// <summary>The Bank: rows bought, stored gear and stacks (Bank.cs). Save v21.</summary>
        public BankState Bank = new BankState();
        /// <summary>The perks picked at level-ups, at most one per pair of the class (Perks.cs). Save v22.</summary>
        public List<string> Perks = new List<string>();
        /// <summary>One-time finds already taken (nothing uses them yet). Save v22.</summary>
        public List<string> Prizes = new List<string>();
        /// <summary>Won fights still needed before the next level skill's book is handed over (0 = none). Save v23.</summary>
        public int BookWait;
        /// <summary>His books for the block fight: kept from picks of three, and the three kinds and Special he carries (Rules/BlockBooks.cs, save v24).</summary>
        public BlockSave Blocks = new BlockSave();
    }

    public class Rewards
    {
        public double Xp, Gold;
        public List<ItemGrant> Items = new List<ItemGrant>();
    }

    /// <summary>The hero, a port of src/game/Player.ts.</summary>
    public class Player
    {
        public PlayerData Data;
        public Player(PlayerData data) => Data = data;

        static Balance B => Db.B;
        static readonly double[] Unarmed = { 2, 4 };

        public static double StatFor(Stats stats, string type) => type == "magic" ? stats.Int : type == "pierce" ? stats.Dex : stats.Str;

        public static readonly Dictionary<string, string> StatLabels = new Dictionary<string, string>
        {
            ["str"] = "STR", ["int"] = "INT", ["dex"] = "DEX", ["end"] = "END",
        };

        /// <summary>XP needed to go from `level` to `level + 1`.</summary>
        public static double XpToNext(int level) => Math.Floor(50 * Math.Pow(level, 1.5));

        public static Dictionary<string, Gear> EmptyEquipment()
        {
            var e = new Dictionary<string, Gear>();
            foreach (var s in Items.AllSlots) e[s] = null;
            return e;
        }

        public static Player CreateNew(string name = "Hero", string classId = "warrior")
        {
            var cls = Db.Class(classId);
            var player = new Player(new PlayerData
            {
                Name = name,
                Level = 1,
                Xp = 0,
                Gold = 30,
                BaseStats = cls.Stats.Clone(),
                Hp = 1,
                Mp = 1,
                Equipment = EmptyEquipment(),
                Inventory = new List<InventoryEntry>
                {
                    new InventoryEntry { ItemId = "health_potion", Qty = 2 },
                    new InventoryEntry { ItemId = "mana_potion", Qty = 1 },
                    new InventoryEntry { ItemId = "recall_scroll", Qty = (int)B.StartingRecallScrolls },
                },
                NextUid = 1,
                Location = Db.Data.Start.Clone(),
                ClassId = classId,
                Guild = new GuildState(),
                Perks = new List<string>(),
                Prizes = new List<string>(),
            });
            player.Data.Loadout = player.DefaultLoadout();
            player.Data.Equipment["weapon"] = player.MakeGear(cls.Weapon);
            player.RestoreFull();
            return player;
        }

        public string Name => Data.Name;
        public ClassDef ClassDef => Db.Class(Data.ClassId);
        public int Level => Data.Level;
        public double Hp => Data.Hp;
        public double Mp => Data.Mp;
        public double Gold => Data.Gold;

        /// <summary>The weapon that strikes: the main hand's, or the off hand's when the main hand is empty (Items.Hands).</summary>
        public ItemDef Weapon => Data.Equipment[HandSlot] is Gear g ? Items.GearDef(g) : null;

        /// <summary>The slot of the weapon that strikes.</summary>
        public string HandSlot => Items.Hands(Data.Equipment).main;

        /// <summary>A second one-handed weapon fighting along in the off hand (not one that waits beside a two-handed weapon).</summary>
        public ItemDef OffhandWeapon => Items.Hands(Data.Equipment).off && Data.Equipment["offhand"] is Gear g ? Items.GearDef(g) : null;

        /// <summary>The off-hand piece waits unused: the main weapon needs both hands.</summary>
        public bool OffhandIdle => Items.Hands(Data.Equipment).idle;

        /// <summary>Change hands: the main-hand weapon to the off hand and the other one back. False when one of them needs both hands.</summary>
        public bool SwapHands()
        {
            var e = Data.Equipment;
            if (e["weapon"] == null && e["offhand"] == null) return false;
            if (e["weapon"] != null && Items.TwoHanded(Items.GearDef(e["weapon"]))) return false;
            (e["weapon"], e["offhand"]) = (e["offhand"], e["weapon"]);
            ClampVitals();
            return true;
        }

        public ItemDef SpareWeapon => Data.Equipment["spare"] is Gear g ? Items.GearDef(g) : null;

        public double[] SpareAttackRange => Data.Equipment["spare"] != null ? WithSpareInHand(() => AttackRange) : null;

        T WithSpareInHand<T>(Func<T> fn)
        {
            var e = Data.Equipment;
            (e["weapon"], e["spare"]) = (e["spare"], e["weapon"]);
            try { return fn(); }
            finally { (e["weapon"], e["spare"]) = (e["spare"], e["weapon"]); }
        }

        public bool SwapWeapons()
        {
            var e = Data.Equipment;
            if (e["spare"] == null && e["weapon"] == null) return false;
            (e["weapon"], e["spare"]) = (e["spare"], e["weapon"]);
            ClampVitals();
            return true;
        }

        public string WeaponSigil => Data.Equipment[HandSlot]?.Sigil;

        public ItemDef BodyArmor => Data.Equipment["body"] is Gear g ? Items.GearDef(g) : null;

        /// <summary>How the hero is drawn: the class look, in the body armor's outfit when that art exists.</summary>
        public Look Look
        {
            get
            {
                var cls = ClassDef.Look;
                var armor = BodyArmor;
                if (armor == null) return cls;
                var classBare = cls.Bare ?? new List<BareLook>();
                var baseArt = classBare.Count > 0 && classBare[0].Art.EndsWith("_bare") ? classBare[0].Art.Substring(0, classBare[0].Art.Length - 5)
                    : classBare.Count > 0 ? classBare[0].Art : "char_" + Data.ClassId;
                var art = baseArt + "_" + armor.Id;
                Hands hands = null;
                if (armor.Hands != null) armor.Hands.TryGetValue(Data.ClassId, out hands);
                hands ??= classBare.Count > 0 ? classBare[0].Hands : new Hands();
                var look = cls.Clone();
                look.Art = new List<string> { art };
                if (cls.Art != null) look.Art.AddRange(cls.Art);
                look.Bare = new List<BareLook> { new BareLook { Art = art, Hands = hands, Poses = classBare.Count > 0 ? classBare[0].Poses : null } };
                look.Bare.AddRange(classBare);
                return look;
            }
        }

        GearTraits TraitsOf(string slot) => (GearTraits)Data.Equipment[slot] ?? new GearTraits();

        /// <summary>The gear that counts: every worn slot, without an off-hand piece that waits beside a two-handed weapon.</summary>
        IEnumerable<Gear> Worn => Items.WornSlots(Data.Equipment).Select(s => Data.Equipment[s]);

        /// <summary>Every worn piece with its item (never the spare slot or the bag).</summary>
        public IEnumerable<(ItemDef def, Gear gear)> WornPieces => Worn.Where(g => g != null).Select(g => (Items.GearDef(g), g));

        public SetBonusTotals SetBonus => Sets.SetBonusTotals(Data.Equipment);

        /// <summary>
        /// Base stats plus equipment bonuses (item stats, accessories, stat mods and set bonuses). Since 2026-12-13 a STR,
        /// DEX or INT line on gear counts as that much of the wearer's own class stat ("Power +N", GearStatKey), whoever
        /// wears it; END stays END ("Health +N"). So DEX's crit, hit and dodge and INT's max MP and heals grow only from
        /// the hero's own grown stat, plus gear lines when that stat is his class's.
        /// </summary>
        public Stats Stats
        {
            get
            {
                var total = Data.BaseStats.Clone();
                var set = SetBonus;
                foreach (var (def, gear) in WornPieces)
                {
                    if (def.Stats == null) continue;
                    foreach (var key in Stat.Keys)
                    {
                        var v = def.StatOf(key);
                        total[GearStatKey(key)] += def.IsAccessory ? Items.AccessoryValue(v, gear) : v;
                    }
                }
                foreach (var key in Stat.Keys) total[GearStatKey(key)] += Items.ModTotal(Worn, key) + (set.Stats.TryGetValue(key, out var s) ? s : 0);
                return total;
            }
        }

        /// <summary>Where a gear line of `key` goes for this hero: END to END, STR/DEX/INT to the class's own stat.</summary>
        public string GearStatKey(string key) => GearStatKey(key, ClassDef);

        public static string GearStatKey(string key, ClassDef cls) => key == Stat.End || cls?.MainStat == null ? key : cls.MainStat;

        /// <summary>Max HP one point of END gives (before the set's and perks' percents).</summary>
        public const double HpPerEnd = 4;

        /// <summary>
        /// A gear line's stats as the player reads them: Power = its STR + DEX + INT (each counts as the wearer's class
        /// stat), Health = its END times HpPerEnd.
        /// </summary>
        public static (double power, double health) GearPowerHealth(Dictionary<string, double> stats)
        {
            if (stats == null) return (0, 0);
            double Get(string k) => stats.TryGetValue(k, out var v) ? v : 0;
            return (Get(Stat.Str) + Get(Stat.Dex) + Get(Stat.Int), Get(Stat.End) * HpPerEnd);
        }

        double AccessoryTotal(string key)
        {
            double total = 0;
            foreach (var (def, gear) in WornPieces)
            {
                var v = key == "hp" ? def.Hp : def.Mp;
                if (def.IsAccessory && v.HasValue && v.Value != 0) total += Items.AccessoryValue(v.Value, gear);
            }
            return total;
        }

        public double MaxHp
        {
            get
            {
                var pct = SetBonus.HpPct / 100;
                foreach (var (def, gear) in WornPieces) if (def.IsArmor) pct += Items.LineBonus(def, "hp", gear.Rolls);
                var b = (40 + Level * 10 + Stats.End * HpPerEnd) * (1 + pct);
                var value = JsMath.Round(b) + Items.ModTotal(Worn, "hp") + AccessoryTotal("hp");
                // Perks come last: a percent of everything, skipped (not multiplied by 1) without one.
                var perk = BoonTotal("hpPct");
                return perk > 0 ? JsMath.Round(value * (1 + perk)) : value;
            }
        }

        public double MaxMp => 12 + Level * 3 + Stats.Int * 2 + Items.ModTotal(Worn, "mp") + AccessoryTotal("mp");

        public double DefenseFor(string type)
        {
            double total = 0;
            foreach (var (def, gear) in WornPieces) if (def.IsArmor) total += Items.RolledDefense(def, gear, type);
            return JsMath.Round(total * (1 + SetBonus.DefensePct / 100));
        }

        /// <summary>Elemental resistances from gear (before buffs and the cap).</summary>
        public Dictionary<string, double> Resists
        {
            get
            {
                var output = new Dictionary<string, double>();
                void Add(Dictionary<string, double> r, Func<double, double> scale = null)
                {
                    if (r == null) return;
                    foreach (var kv in r) output[kv.Key] = (output.TryGetValue(kv.Key, out var o) ? o : 0) + (scale != null ? scale(kv.Value) : kv.Value);
                }
                foreach (var (def, gear) in WornPieces)
                {
                    if (def.IsArmor) Add(def.Resists);
                    if (def.IsAccessory) Add(def.Resists, v => Items.AccessoryValue(v, gear));
                    foreach (var m in gear.Mods ?? new List<Mod>())
                        if (m.Key == "resist" && m.Element != null) output[m.Element] = (output.TryGetValue(m.Element, out var o) ? o : 0) + Items.ModValue(m);
                }
                Add(SetBonus.Resists);
                return output;
            }
        }

        /// <summary>
        /// Extra damage on a target that carries `status`, as a fraction: every worn ring or necklace with that Payoff, its
        /// whole percent at its Power roll and Sigil (Items.AccessoryValue). Two add up. The spare slot and the bag don't count.
        /// </summary>
        public double GearPayoff(string status)
        {
            double total = 0;
            foreach (var (def, gear) in WornPieces)
                if (def.IsAccessory && def.Payoff != null && def.Payoff.Status == status) total += Items.AccessoryValue(def.Payoff.Bonus * 100, gear) / 100;
            return total;
        }

        /// <summary>
        /// Every boon the hero has: the picked perks, then those of every worn ring and necklace (never the spare slot or the
        /// bag), the percent ones at the piece's Power roll and Sigil (Perks.ScaleBoon). The only place they are listed.
        /// </summary>
        IEnumerable<BoonDef> Boons
        {
            get
            {
                foreach (var id in Data.Perks) yield return Db.Perk(id).Boon;
                foreach (var (def, gear) in WornPieces)
                    if (def.IsAccessory && def.Boons != null)
                        foreach (var b in def.Boons) yield return Perks.ScaleBoon(b, gear);
            }
        }

        /// <summary>The sum of the hero's boons of one kind (those with a Status only for that status, or "any": every status).</summary>
        double BoonTotal(string kind, string status = null)
        {
            double total = 0;
            foreach (var b in Boons)
            {
                if (b.Kind != kind || (status != null && b.Status != null && b.Status != status && b.Status != "any")) continue;
                switch (b.Kind)
                {
                    case "payoff":
                    case "dot":
                    case "opener":
                    case "heal":
                        total += b.Bonus;
                        break;
                    case "applyChance":
                    case "statusTurns":
                    case "crit":
                        total += b.Add;
                        break;
                    case "comboMp":
                        total += b.Mp;
                        break;
                    case "hpPct":
                        total += b.Pct;
                        break;
                }
            }
            return total;
        }

        /// <summary>Extra damage on a target that carries `status`, from perks, as a fraction. Not part of GearPayoff (the UI names rings apart).</summary>
        public double PerkPayoff(string status) => BoonTotal("payoff", status);

        /// <summary>Added to the odds of the hero's rolls to put `status` on the enemy (0.25 = 25 points).</summary>
        public double ApplyBonus(string status) => BoonTotal("applyChance", status);

        /// <summary>Turns added to `status` when the hero puts it on the enemy.</summary>
        public double TurnsBonus(string status) => BoonTotal("statusTurns", status);

        /// <summary>Extra on the ticks of damage-over-time statuses the hero puts on the enemy, as a fraction.</summary>
        public double DotBonus => BoonTotal("dot");

        /// <summary>MP a skill gives back when its own payoff fires.</summary>
        public double ComboMp => BoonTotal("comboMp");

        /// <summary>Extra on the hero's first landed hit of a fight, as a fraction.</summary>
        public double Opener => BoonTotal("opener");

        /// <summary>Extra healing of the hero's skills and Regen, as a fraction.</summary>
        public double HealBonus => BoonTotal("heal");

        public double DamageBonus => SetBonus.DamagePct / 100;

        public string WeaponDamageType => Weapon?.DamageType ?? "melee";

        /// <summary>Null = neutral.</summary>
        public string WeaponElement => Weapon?.Element;

        /// <summary>
        /// The hands' damage: the striking weapon's, raised by `Balance.Hands.TwoHandedDamage` when it needs both hands,
        /// plus `Balance.Hands.OffhandDamage` of a second weapon in the off hand.
        /// </summary>
        public double[] WeaponDamage
        {
            get
            {
                if (!(Weapon is ItemDef w)) return Unarmed;
                var range = Items.RolledDamage(w, TraitsOf(HandSlot));
                var both = Items.TwoHanded(w) ? B.Hands.TwoHandedDamage : 1;
                var off = OffhandWeapon;
                var offRange = off != null ? Items.RolledDamage(off, TraitsOf("offhand")) : new double[] { 0, 0 };
                var share = B.Hands.OffhandDamage;
                return new[] { JsMath.Round(range[0] * both + offRange[0] * share), JsMath.Round(range[1] * both + offRange[1] * share) };
            }
        }

        /// <summary>Chance the weapon special triggers on a landed Attack (0 without one). The off hand's special is not used.</summary>
        public double ProcChance => Weapon is ItemDef w ? Items.RolledProcChance(w, TraitsOf(HandSlot)) : 0;

        public double CritBonus
        {
            get
            {
                double accessories = 0;
                foreach (var (def, gear) in WornPieces) if (def.IsAccessory && def.Crit.HasValue && def.Crit.Value != 0) accessories += Items.AccessoryValue(def.Crit.Value, gear, 1);
                return Items.RollBonus("crit", TraitsOf(HandSlot).Rolls) + (Items.ModTotal(Worn, "crit") + accessories + SetBonus.Crit) / 100 + BoonTotal("crit");
            }
        }

        public double CritChance => B.BaseCritChance + Stats.Dex * B.CritPerDex + CritBonus;

        /// <summary>
        /// The stat a hero's hit gains from: since 2026-12-13 always the class's own stat (ClassDef.MainStat), whatever
        /// weapon is in the hand ("one Power"). `type` is kept for callers; the hit's type still picks the monster's defence.
        /// </summary>
        public double StatForType(string type) => HitStat(Stats, ClassDef);

        /// <summary>The stat a hero's hits gain from: the class's own (warrior STR, mage INT, rogue DEX).</summary>
        public static double HitStat(Stats stats, ClassDef cls) => stats[cls.MainStat];

        /// <summary>
        /// The sheet's Power: the average plain weapon hit before the monster's armor (with the set's damage bonus).
        /// A block's power 1.0 is this hit (src/data/blocks.ts).
        /// </summary>
        public double Power
        {
            get
            {
                var r = AttackRange;
                return JsMath.Round((r[0] + r[1]) / 2 * (1 + DamageBonus));
            }
        }

        public double[] AttackRange
        {
            get
            {
                var bonus = Math.Floor(StatForType(WeaponDamageType) * B.StatDamageScale);
                var d = WeaponDamage;
                return new[] { d[0] + bonus, d[1] + bonus };
            }
        }

        public double Xp => Data.Xp;
        public double XpNeeded => XpToNext(Level);

        /// <summary>
        /// The class's level 1 skill, then skills learned from books in the order read. Every other level skill comes as a
        /// book once its level is reached (ClassDef.Skills, Books.HandOverLevelBook; save v23).
        /// </summary>
        public List<SkillDef> KnownSkills
        {
            get
            {
                var first = FirstSkills;
                return first.Concat(Data.Learned.Where(id => !first.Contains(id))).Select(Db.Skill).ToList();
            }
        }

        public bool KnowsSkill(string skillId) => Data.Learned.Contains(skillId) || FirstSkills.Contains(skillId);

        /// <summary>The skills every hero of the class starts with (level 1 in ClassDef.Skills).</summary>
        List<string> FirstSkills => ClassDef.Skills.Where(s => s.Level <= 1).Select(s => s.SkillId).ToList();

        /// <summary>A level skill's book (above level 1, items.ts levelBook): handed over by level, never sold.</summary>
        public static bool IsLevelBook(string itemId) =>
            itemId != null && Db.Data.Classes.Any(c => c.Skills.Any(s => s.Level > 1 && "book_" + s.SkillId == itemId));

        public List<SkillDef> CarriedSkills
        {
            get
            {
                var known = new HashSet<string>(KnownSkills.Select(s => s.Id));
                return Data.Loadout.Where(known.Contains).Select(Db.Skill).ToList();
            }
        }

        public bool IsCarried(string skillId) => Data.Loadout.Contains(skillId);

        public List<string> DefaultLoadout()
        {
            var known = KnownSkills;
            var heal = known.FirstOrDefault(s => s.Kind == "heal");
            var rest = known.Where(s => s != heal).Reverse();
            var picked = new HashSet<string>((heal != null ? new[] { heal } : new SkillDef[0]).Concat(rest).Take(B.SkillSlots).Select(s => s.Id));
            return known.Where(s => picked.Contains(s.Id)).Select(s => s.Id).ToList();
        }

        /// <summary>added, removed, full or unknown.</summary>
        public string ToggleCarry(string skillId)
        {
            if (!KnowsSkill(skillId)) return "unknown";
            var list = Data.Loadout;
            if (list.Contains(skillId))
            {
                list.Remove(skillId);
                return "removed";
            }
            if (list.Count >= B.SkillSlots) return "full";
            list.Add(skillId);
            return "added";
        }

        public bool CarryNew(string skillId)
        {
            if (IsCarried(skillId) || Data.Loadout.Count >= B.SkillSlots) return IsCarried(skillId);
            Data.Loadout.Add(skillId);
            return true;
        }

        /// <summary>
        /// Level skills whose level was reached after `fromLevel`. Since save v23 a level brings the skill's book, not the
        /// skill (Books.cs), so screens no longer announce these as learned.
        /// </summary>
        public List<SkillDef> SkillsLearnedSince(int fromLevel) =>
            ClassDef.Skills.Where(s => s.Level > fromLevel && s.Level <= Level).Select(s => Db.Skill(s.SkillId)).ToList();

        public bool SpendStatPoint(string stat)
        {
            if (Data.StatPoints <= 0) return false;
            Data.StatPoints -= 1;
            Data.BaseStats[stat] += 1;
            if (stat == "end") Data.Hp += 4;
            if (stat == "int") Data.Mp += 2;
            ClampVitals();
            return true;
        }

        /// <summary>
        /// Every unplaced point goes where the class's list says (ClassDef.StatPlan, in turn from its start); the hero never
        /// places them by hand. Called on each level gained and on load; points placed by hand earlier stay where they are.
        /// </summary>
        public void PlaceStatPoints()
        {
            var plan = ClassDef.StatPlan;
            if (plan == null || plan.Count == 0) return;
            for (int i = 0; Data.StatPoints > 0; i++) SpendStatPoint(plan[i % plan.Count]);
        }

        /// <summary>Every placed point back as a point to place, free (the bots' hand-placed test builds).</summary>
        public void UnplaceStatPoints()
        {
            foreach (var k in Stat.Keys) TakeBack(k, Math.Floor(PlacedPoints(k)));
            ClampVitals();
        }

        /// <summary>A stat with no placed points: the class's start plus its growth for every level up. Placed points sit on top.</summary>
        public double StatFloor(string stat)
        {
            var cls = ClassDef;
            return cls.Stats[stat] + (cls.Growth.TryGetValue(stat, out var g) ? g : 0) * (Level - 1);
        }

        /// <summary>Points the hero has placed in a stat (worked out from the floor, so the save needs no record of them).</summary>
        public double PlacedPoints(string stat) => Math.Max(0, Data.BaseStats[stat] - StatFloor(stat));

        public double PlacedTotal => Stat.Keys.Sum(PlacedPoints);

        /// <summary>Take `count` placed points out of a stat: the HP and MP they added go too (HP not under 1, MP not under 0).</summary>
        void TakeBack(string stat, double count)
        {
            Data.BaseStats[stat] -= count;
            Data.StatPoints += (int)count;
            if (stat == "end") Data.Hp = Math.Max(Math.Min(Data.Hp, 1), Data.Hp - 4 * count);
            if (stat == "int") Data.Mp = Math.Max(0, Data.Mp - 2 * count);
        }

        /// <summary>The exact inverse of SpendStatPoint (the level-up card's free Undo). False when no point is placed in that stat.</summary>
        public bool RefundStatPoint(string stat)
        {
            if (PlacedPoints(stat) < 1) return false;
            TakeBack(stat, 1);
            ClampVitals();
            return true;
        }

        /// <summary>Gold to take back every placed point: Balance.StatReset.GoldPerLevelSq x level x level.</summary>
        public double StatResetPrice => B.StatReset.GoldPerLevelSq * Level * Level;

        /// <summary>Every placed point back as a point to place, for StatResetPrice gold. False with nothing placed or too little gold.</summary>
        public bool ResetStatPoints()
        {
            var price = StatResetPrice;
            if (PlacedTotal <= 0 || Data.Gold < price) return false;
            Data.Gold -= price;
            foreach (var k in Stat.Keys) TakeBack(k, Math.Floor(PlacedPoints(k)));
            ClampVitals();
            return true;
        }

        /// <summary>The stat a damage type's hits add (the other side of StatFor).</summary>
        public static string DamageStat(string type) => type == "magic" ? Stat.Int : type == "pierce" ? Stat.Dex : Stat.Str;

        /// <summary>One thing a stat does for the hero (StatUses); Count = how many known skills, for "skills".</summary>
        public class StatUse
        {
            /// <summary>damage, skills, heals, mp, hit, crit, dodge or hp.</summary>
            public string Tag;
            public int Count;
        }

        /// <summary>
        /// What a stat does for this hero right now, from the rules (a port of statUses in src/game/Player.ts): STR, INT
        /// and DEX add to hits of their damage type (melee, magic, pierce) - "damage" when the weapon's type is it (Attack,
        /// weapon skills, procs, their poisons), else "skills" with how many known damage skills hit with it. INT adds to
        /// heal skills ("heals", when one is known) and max MP; DEX to hit chance, crit and dodge (every hit, both ways);
        /// END to max HP. Empty: placing a point there changes nothing.
        /// </summary>
        public List<StatUse> StatUses(string stat)
        {
            var uses = new List<StatUse>();
            if (stat != Stat.End)
            {
                // One Power (2026-12-13): every hit, weapon or skill, gains from the class's own stat.
                if (ClassDef.MainStat == stat) uses.Add(new StatUse { Tag = "damage" });
            }
            if (stat == Stat.Int)
            {
                if (KnownSkills.Any(s => s.Kind == "heal")) uses.Add(new StatUse { Tag = "heals" });
                uses.Add(new StatUse { Tag = "mp" });
            }
            if (stat == Stat.Dex)
                foreach (var tag in new[] { "hit", "crit", "dodge" }) uses.Add(new StatUse { Tag = tag });
            if (stat == Stat.End) uses.Add(new StatUse { Tag = "hp" });
            return uses;
        }

        public bool IsDead => Data.Hp <= 0;

        public void RestoreFull()
        {
            Data.Hp = MaxHp;
            Data.Mp = MaxMp;
        }

        public void ClampVitals()
        {
            Data.Hp = Math.Min(Math.Max(0, Data.Hp), MaxHp);
            Data.Mp = Math.Min(Math.Max(0, Data.Mp), MaxMp);
        }

        public void TakeDamage(double amount) => Data.Hp = Math.Max(0, Data.Hp - amount);

        public double Heal(double amount)
        {
            var before = Data.Hp;
            Data.Hp = Math.Min(MaxHp, Data.Hp + amount);
            return Data.Hp - before;
        }

        public double RestoreMp(double amount)
        {
            var before = Data.Mp;
            Data.Mp = Math.Min(MaxMp, Data.Mp + amount);
            return Data.Mp - before;
        }

        public bool SpendMp(double amount)
        {
            if (Data.Mp < amount) return false;
            Data.Mp -= amount;
            return true;
        }

        /// <summary>Returns the number of levels gained.</summary>
        public int AddXp(double amount)
        {
            int gained = 0;
            Data.Xp += amount;
            while (Level < B.MaxLevel && Data.Xp >= XpNeeded)
            {
                Data.Xp -= XpNeeded;
                Data.Level += 1;
                var growth = ClassDef.Growth;
                foreach (var key in Stat.Keys) Data.BaseStats[key] += growth.TryGetValue(key, out var g) ? g : 0;
                Data.StatPoints += B.StatPointsPerLevel;
                PlaceStatPoints();
                gained += 1;
            }
            if (Level >= B.MaxLevel) Data.Xp = 0;
            if (gained > 0) RestoreFull();
            return gained;
        }

        public (int levels, List<ItemGrant> lost) GrantRewards(Rewards rewards, bool force = false)
        {
            Data.Gold += rewards.Gold;
            var lost = rewards.Items.Where(grant => !Receive(grant, force)).ToList();
            return (AddXp(rewards.Xp), lost);
        }

        // --- Inventory ---

        /// <summary>Bag slots in use: one per gear piece and per consumable stack (materials take none).</summary>
        public int UsedSlots => Data.Gear.Count + Data.Inventory.Count(e => Db.Item(e.ItemId).Type != "material");

        public int FreeSlots => Math.Max(0, B.BagSlots - UsedSlots);

        public Gear MakeGear(string itemId, GearTraits traits = null, bool isNew = false)
        {
            var gear = new Gear { Uid = "g" + Data.NextUid++, ItemId = itemId, Rolls = new Dictionary<string, double>(traits?.Rolls ?? new Dictionary<string, double>()) };
            if (traits?.Sigil != null) gear.Sigil = traits.Sigil;
            if (traits?.Mods != null && traits.Mods.Count > 0) gear.Mods = traits.Mods.Select(m => m.Clone()).ToList();
            if (isNew) gear.IsNew = true;
            if (isNew && gear.Sigil != null) gear.Locked = true;
            return gear;
        }

        public bool Receive(ItemGrant grant, bool force = false)
        {
            var def = Db.Item(grant.ItemId);
            var stacks = def.Type == "material" || (!def.IsGear && Data.Inventory.Any(e => e.ItemId == grant.ItemId));
            if (!stacks && !force && FreeSlots == 0) return false;
            if (def.IsGear) Data.Gear.Add(MakeGear(grant.ItemId, grant.Traits(), true));
            else AddItem(grant.ItemId);
            return true;
        }

        public int CountItem(string itemId)
        {
            if (!Db.Item(itemId).IsGear) return Data.Inventory.FirstOrDefault(e => e.ItemId == itemId)?.Qty ?? 0;
            var equipped = Data.Equipment.Values.Count(g => g?.ItemId == itemId);
            return equipped + Data.Gear.Count(g => g.ItemId == itemId);
        }

        public void AddItem(string itemId, int qty = 1)
        {
            if (Db.Item(itemId).IsGear)
            {
                for (int i = 0; i < qty; i++) Data.Gear.Add(MakeGear(itemId));
                return;
            }
            var entry = Data.Inventory.FirstOrDefault(e => e.ItemId == itemId);
            if (entry != null) entry.Qty += qty;
            else Data.Inventory.Add(new InventoryEntry { ItemId = itemId, Qty = qty });
        }

        public bool RemoveItem(string itemId, int qty = 1)
        {
            var entry = Data.Inventory.FirstOrDefault(e => e.ItemId == itemId);
            if (entry == null || entry.Qty < qty) return false;
            entry.Qty -= qty;
            if (entry.Qty == 0) Data.Inventory.Remove(entry);
            return true;
        }

        /// <summary>ok, gold or full. Shop gear is always Standard (0%).</summary>
        public string Buy(string itemId)
        {
            var item = Db.Item(itemId);
            if (Data.Gold < item.Price) return "gold";
            if (!Receive(new ItemGrant { ItemId = itemId, Rolls = new Dictionary<string, double>() })) return "full";
            Data.Gold -= item.Price;
            return "ok";
        }

        public Gear FindGear(string uid) => Data.Gear.FirstOrDefault(g => g.Uid == uid) ?? Data.Equipment.Values.FirstOrDefault(g => g?.Uid == uid);

        public string EquippedSlot(string uid)
        {
            foreach (var slot in Items.AllSlots) if (Data.Equipment[slot]?.Uid == uid) return slot;
            return null;
        }

        /// <summary>
        /// Where a piece would go: its only slot, or the first empty one of its two (rings), else the first. A weapon goes to
        /// the main hand; the off hand is the player's own choice (the bag's "Off hand" button, or a drag onto that slot).
        /// </summary>
        public string SlotFor(ItemDef def)
        {
            if (def.IsWeapon) return "weapon";
            var slots = Items.SlotsFor(def);
            return slots.FirstOrDefault(s => Data.Equipment[s] == null) ?? slots[0];
        }

        public bool Equip(string uid, string slot = null)
        {
            int index = Data.Gear.FindIndex(g => g.Uid == uid);
            if (index < 0) return false;
            var gear = Data.Gear[index];
            var def = Items.GearDef(gear);
            if (slot == null || !Items.FitsSlot(def, slot)) slot = SlotFor(def);
            var previous = Data.Equipment[slot];
            gear.IsNew = null;
            Data.Equipment[slot] = gear;
            if (previous != null) Data.Gear[index] = previous;
            else Data.Gear.RemoveAt(index);
            ClampVitals();
            return true;
        }

        public bool Unequip(string slot)
        {
            var current = Data.Equipment[slot];
            if (current == null || FreeSlots == 0) return false;
            Data.Gear.Add(current);
            Data.Equipment[slot] = null;
            ClampVitals();
            return true;
        }

        public void ToggleLock(string uid)
        {
            var gear = FindGear(uid);
            if (gear == null) return;
            gear.Locked = gear.Locked == true ? (bool?)null : true;
        }

        public double SellGear(string uid)
        {
            int index = Data.Gear.FindIndex(g => g.Uid == uid);
            if (index < 0) return 0;
            var gear = Data.Gear[index];
            if (gear.Locked == true) return 0;
            var gold = Items.SellValue(Items.GearDef(gear), gear);
            Data.Gear.RemoveAt(index);
            Data.Gold += gold;
            return gold;
        }

        public double SellItem(string itemId)
        {
            // A level skill's book is kept until read (it is handed over once).
            if (IsLevelBook(itemId) || !RemoveItem(itemId)) return 0;
            var gold = Items.SellValue(Db.Item(itemId));
            Data.Gold += gold;
            return gold;
        }

        /// <summary>What a consumable restored, or null if it would do nothing.</summary>
        public (double hp, double mp)? UseConsumable(string itemId)
        {
            var item = Db.Item(itemId);
            if (item.Type != "consumable") return null;
            var restore = item.Restore;
            var useful = (restore.Hp.HasValue && restore.Hp.Value != 0 && Hp < MaxHp) || (restore.Mp.HasValue && restore.Mp.Value != 0 && Mp < MaxMp);
            if (!useful || !RemoveItem(itemId)) return null;
            var hp = restore.Hp.HasValue && restore.Hp.Value != 0 ? Heal(restore.Hp.Value) : 0;
            var mp = restore.Mp.HasValue && restore.Mp.Value != 0 ? RestoreMp(restore.Mp.Value) : 0;
            return (hp, mp);
        }
    }
}
