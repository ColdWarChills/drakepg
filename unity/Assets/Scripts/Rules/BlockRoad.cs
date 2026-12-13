using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// One play session of the block game (no save: it lasts until the game is closed): the class, what the hero owns,
    /// his build, the tiers cleared per road, and the road under way.
    /// </summary>
    public sealed class BlockSession
    {
        public readonly string ClassId;
        public BlockClass Class => Db.Data.Blocks.Classes[ClassId];
        /// <summary>Owned ids, by type.</summary>
        public readonly HashSet<string> Kinds = new HashSet<string>(), Specials = new HashSet<string>(),
            Weapons = new HashSet<string>(), Charms = new HashSet<string>();
        public BlockLoadout Loadout { get; private set; }
        public BlockBuild Build => BlockBuild.Of(ClassId, Loadout);
        /// <summary>Highest tier cleared, per road id (missing = none).</summary>
        public readonly Dictionary<string, int> Cleared = new Dictionary<string, int>();
        /// <summary>The road under way (null on the page). The build can't change while it runs.</summary>
        public BlockRoad Road { get; internal set; }

        /// <summary>A fresh hero: he owns the class's starting build and wears it.</summary>
        public BlockSession(string classId)
        {
            ClassId = classId;
            var start = Class.Start;
            Kinds.UnionWith(start.Kinds);
            Specials.Add(start.Special);
            Weapons.Add(start.Weapon);
            Charms.UnionWith(start.Charms);
            Loadout = start.Clone();
        }

        HashSet<string> Set(string type) => type switch
        {
            "kind" => Kinds,
            "special" => Specials,
            "weapon" => Weapons,
            "charm" => Charms,
            _ => throw new Exception($"Unknown block drop type: {type}"),
        };

        public bool Owns(BlockDrop d) => Set(d.Type).Contains(d.Id);

        /// <summary>Give him a drop; false when he owns it already.</summary>
        public bool Give(BlockDrop d) => Set(d.Type).Add(d.Id);

        /// <summary>
        /// Null when the build may be worn, else why not: "kinds" (three different owned kinds), "special" (an owned
        /// Special), "weapon" (an owned weapon), "charms" (at most two different owned charms).
        /// </summary>
        public string Check(BlockLoadout l)
        {
            if (l?.Kinds == null || l.Kinds.Count != 3 || l.Kinds.Distinct().Count() != 3 || !l.Kinds.All(Kinds.Contains))
                return "kinds";
            if (l.Special == null || !Specials.Contains(l.Special)) return "special";
            if (l.Weapon == null || !Weapons.Contains(l.Weapon)) return "weapon";
            var c = l.Charms ?? new List<string>();
            if (c.Count > 2 || c.Distinct().Count() != c.Count || !c.All(Charms.Contains)) return "charms";
            return null;
        }

        /// <summary>Wear a build: refused on a road or when Check fails.</summary>
        public bool SetBuild(BlockLoadout l)
        {
            if (Road != null || Check(l) != null) return false;
            Loadout = l.Clone();
            return true;
        }

        public int Best(string road) => Cleared.TryGetValue(road, out int n) ? n : 0;

        /// <summary>Tier I is open; each next tier opens once the one before is cleared.</summary>
        public bool TierOpen(string road, int tier) =>
            tier >= 1 && tier <= Db.Data.Blocks.Roads[road].Tiers.Count && tier <= Best(road) + 1;

        /// <summary>Set out on a road (null when the tier is closed or a road is under way).</summary>
        public BlockRoad Start(string road, int tier, IRng rolls = null, bool board = false)
        {
            if (Road != null || !TierOpen(road, tier)) return null;
            return Road = new BlockRoad(this, road, tier, rolls ?? new SystemRng(), board);
        }

        /// <summary>The next thing in the tier's chest list for this class that he doesn't own, or null (the list is done).</summary>
        public BlockDrop ChestFor(int tier)
        {
            var lists = Class.Chests;
            if (tier < 1 || tier > lists.Count) return null;
            return lists[tier - 1].FirstOrDefault(d => !Owns(d));
        }

        internal void Finish(BlockRoad road)
        {
            Road = null;
            if (road.Stage != "won") return;
            if (road.Tier > Best(road.Id)) Cleared[road.Id] = road.Tier;
        }
    }

    /// <summary>
    /// A road under way: its stops (one chain fight each), the campfire, the tier's end fight and the chest. HP and potions
    /// carry between stops (on the Hero); the row, pocket, rests and statuses start fresh at each stop. A lost fight ends
    /// the road with nothing. Call Continue when a fight is over or to leave the campfire.
    /// </summary>
    public sealed class BlockRoad
    {
        public readonly BlockSession Session;
        public readonly string Id;
        public readonly BlockRoadDef Def;
        /// <summary>1 or 2 (Def.Tiers[Tier - 1]).</summary>
        public readonly int Tier;
        public BlockTier TierDef => Def.Tiers[Tier - 1];
        public readonly Player Hero;
        public readonly BlockBuild Build;
        public readonly bool Board;
        /// <summary>0..Stops-1 the stops, Stops the campfire, Stops+1 the end fight.</summary>
        public int Step { get; private set; }
        /// <summary>fight, camp, won or lost.</summary>
        public string Stage { get; private set; }
        public bool Over => Stage == "won" || Stage == "lost";
        /// <summary>The stop, campfire or end where he is.</summary>
        public BlockStop Place => Step < Def.Stops.Count ? Def.Stops[Step] : Step == Def.Stops.Count ? Def.Camp : TierDef.End;
        /// <summary>The fight under way, or the last one.</summary>
        public BlockFight Fight { get; private set; }
        /// <summary>Every fight of this road, in order.</summary>
        public readonly List<BlockFight> Fights = new List<BlockFight>();
        /// <summary>The hero's HP at the end of each won fight.</summary>
        public readonly List<double> StopHp = new List<double>();
        /// <summary>On a won road: what the chest gave (null: nothing new, the list is done).</summary>
        public BlockDrop Prize { get; private set; }
        readonly IRng rng;

        internal BlockRoad(BlockSession session, string id, int tier, IRng rolls, bool board)
        {
            Session = session;
            Id = id;
            Def = Db.Data.Blocks.Roads[id];
            Tier = tier;
            rng = rolls;
            Board = board;
            Build = session.Build;
            Hero = BlockFight.Starter(session.ClassId, Build);
            int potions = Hero.CountItem(Db.Data.Blocks.Potion);
            if (potions > Def.Potions) Hero.RemoveItem(Db.Data.Blocks.Potion, potions - Def.Potions);
            else if (potions < Def.Potions) Hero.AddItem(Db.Data.Blocks.Potion, Def.Potions - potions);
            Begin();
        }

        void Begin()
        {
            if (Step == Def.Stops.Count)
            {
                Stage = "camp";
                Hero.Data.Hp = Hero.MaxHp;
                return;
            }
            Stage = "fight";
            var place = Place;
            // A live switch between Pocket and Board holds on the next stops.
            Fight = new BlockFight(Hero, Build, Foes(place, TierDef), rng, Fight?.Board ?? Board, place.Room);
            Fights.Add(Fight);
        }

        /// <summary>Move on: after a fight that is over, or from the campfire. False when there is nothing to do.</summary>
        public bool Continue()
        {
            if (Over || (Stage == "fight" && !Fight.Over)) return false;
            if (Stage == "fight")
            {
                if (!Fight.Won)
                {
                    Stage = "lost";
                    Session.Finish(this);
                    return true;
                }
                StopHp.Add(Hero.Hp);
                if (Step == Def.Stops.Count + 1)
                {
                    Stage = "won";
                    Session.Finish(this);
                    Prize = Session.ChestFor(Tier);
                    if (Prize != null) Session.Give(Prize);
                    return true;
                }
            }
            Step++;
            Begin();
            return true;
        }

        /// <summary>A stop's monsters for a tier: an Elite if the stop says so, then moved up and twisted.</summary>
        public static List<MonsterDef> Foes(BlockStop stop, BlockTier tier) => stop.Monsters.Select(id =>
        {
            var def = Db.Monster(id);
            if (stop.Elite != null) def = Monsters.MakeElite(def, stop.Elite);
            return Move(def, tier);
        }).ToList();

        static double CurveAt(double[] curve, int level) => curve[Math.Max(0, Math.Min(curve.Length - 1, level - 1))];

        /// <summary>
        /// A monster for a tier: moved Level levels up the level curve the way the Spire moves a floor's monster (HP and
        /// damage by the curve, defense per level), its HP times the tier's Hp, then the tier's twists (an affix's effects,
        /// starting statuses through TowerFight.Starts, which the fight times from the monster's arrival).
        /// </summary>
        public static MonsterDef Move(MonsterDef def, BlockTier tier)
        {
            var t = Db.B.Tower;
            def = def.Clone();
            if (tier.Level != 0)
            {
                int to = Math.Max(1, def.Level + tier.Level), up = Math.Max(0, to - def.Level);
                var defense = new Dictionary<string, double>();
                foreach (var kv in def.Defense) defense[kv.Key] = JsMath.Round(kv.Value + t.DefensePerLevel * up);
                double hp = CurveAt(t.Curve.Hp, to) / CurveAt(t.Curve.Hp, def.Level);
                double damage = CurveAt(t.Curve.Damage, to) / CurveAt(t.Curve.Damage, def.Level);
                def.Hp = JsMath.Round(def.Hp * hp);
                def.Damage = new[] { JsMath.Round(def.Damage[0] * damage), JsMath.Round(def.Damage[1] * damage) };
                def.Defense = defense;
                def.Level = to;
            }
            def.Hp = JsMath.Round(def.Hp * tier.Hp);
            List<Apply> starts = null;
            foreach (var id in tier.Twists)
            {
                var tw = Db.Twist(id);
                if (tw.Affix != null) def = Monsters.ApplyAffix(def, tw.Affix);
                if (tw.Starts != null) (starts ??= new List<Apply>()).AddRange(tw.Starts);
            }
            if (tier.Twists.Count > 0)
            {
                def = def.Clone();
                def.Tower = new TowerFight { Twists = new List<string>(tier.Twists), Starts = starts };
            }
            return def;
        }
    }
}
