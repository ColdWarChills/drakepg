using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Drakepg.Rules
{
    /// <summary>
    /// Chapter 1 of the main game as block fights, for the outside runner (scripts/blockrun, mode=main): a hero of the
    /// class at the level he meets each monster, with the gear he would wear there, against that monster alone (the map's
    /// one touched monster), played by the block bots.
    /// </summary>
    public static class BlockMainBots
    {
        /// <summary>The chapter 1 shop set (scripts/pace.ts CHAPTERS[1]), worn from Deep Thornwood on.</summary>
        static readonly Dictionary<string, string[]> Chapter1 = new Dictionary<string, string[]>
        {
            ["warrior"] = new[] { "iron_sword", "leather_armor", "leather_cap", "leather_gloves", "leather_leggings", "leather_boots" },
            ["mage"] = new[] { "oak_staff", "apprentice_robe", "apprentice_hood", "apprentice_wraps", "apprentice_trousers", "apprentice_slippers" },
            ["rogue"] = new[] { "hunting_knife", "leather_armor", "leather_cap", "leather_gloves", "leather_leggings", "leather_boots" },
        };

        /// <summary>Put the class's chapter 1 shop set on (the gear he would wear at the Thornheart).</summary>
        public static void WearShopSet(Player p)
        {
            foreach (var id in Chapter1[p.Data.ClassId])
            {
                var g = p.MakeGear(id);
                p.Data.Gear.Add(g);
                p.Equip(g.Uid);
            }
            p.Data.Gear.Clear();
        }

        /// <summary>One row of the table: a monster, where he meets it, at which hero level, in which gear.</summary>
        public sealed class Meet
        {
            public string Place, Room, Zone, Monster;
            public int Level;
            /// <summary>Wears the chapter 1 shop set (false: the class's starting weapon and nothing else).</summary>
            public bool Shop;
            /// <summary>A gate guard: one row per class, the class's own guard.</summary>
            public Dictionary<string, string> ByClass;
        }

        /// <summary>Chapter 1 as he meets it (levels from npm run pace: the road at 1, the guard at 1, Thornwood 2, deeper 3-4, the Thornheart 4-6).</summary>
        public static List<Meet> Chapter()
        {
            var list = new List<Meet>();
            void Add(string place, string room, string zone, string monster, int level, bool shop) =>
                list.Add(new Meet { Place = place, Room = room, Zone = zone, Monster = monster, Level = level, Shop = shop });
            foreach (var m in new[] { "burrow_rat", "dew_slug", "hedge_pixie" }) Add("Road", "road_mill", "road", m, 1, false);
            list.Add(new Meet { Place = "Gate", Room = "road_gate", Zone = "road", Level = 1,
                ByClass = Db.Room("road_gate").Boss.ByClass });
            foreach (var m in new[] { "mossling", "thornback_boar" }) Add("Thornwood", "thornwood_path", "thornwood", m, 2, false);
            Add("Deep", "thornwood_deep", "thornwood_deep", "thornback_boar", 3, true);
            Add("Deep", "thornwood_deep", "thornwood_deep", "bramble_bandit", 3, true);
            Add("Deep", "thornwood_deep", "thornwood_deep", "ash_imp", 3, true);
            Add("Deep", "thornwood_deep", "thornwood_deep", "barkshell_beetle", 4, true);
            Add("Boss", "thornheart_hollow", "thornheart_hollow", "thornheart", 4, true);
            Add("Boss", "thornheart_hollow", "thornheart_hollow", "thornheart", 5, true);
            return list;
        }

        /// <summary>The runner's builds by class (mode=main with kinds= or special=); null: every hero carries his class's start.</summary>
        public static Dictionary<string, BlockLoadout> Books;

        /// <summary>
        /// The runner's weapon tries for every class (mode=main): `Wield` swings that block weapon kind's way with the hero's own
        /// weapon item (its numbers and damage type); `WieldItem` puts that weapon item in his hand instead (its kind's rule,
        /// its numbers and damage type). Null: his own.
        /// </summary>
        public static string Wield, WieldItem;

        /// <summary>A hero of the class at `level` (points placed by the class's list), in the starting weapon or the chapter 1 set, with `potions` Health Potions.</summary>
        public static Player Hero(string cls, int level, bool shop, int potions)
        {
            var p = Player.CreateNew("Bot", cls);
            DevTools.AddLevels(p, level - 1); // each level's points go by the class's list (ClassDef.StatPlan)
            if (shop)
                foreach (var id in Chapter1[cls])
                {
                    var g = p.MakeGear(id);
                    p.Data.Gear.Add(g);
                    p.Equip(g.Uid);
                }
            if (WieldItem != null)
            {
                var w = p.MakeGear(WieldItem);
                p.Data.Gear.Add(w);
                p.Equip(w.Uid, "weapon");
            }
            p.Data.Gear.Clear();
            if (p.CountItem("health_potion") > 0) p.RemoveItem("health_potion", p.CountItem("health_potion"));
            if (potions > 0) p.AddItem("health_potion", potions);
            if (Books != null && Books.TryGetValue(cls, out var books))
            {
                // The runner's build for this class (kinds= special=): its books found, then carried.
                var save = BlockBooks.State(p);
                foreach (var id in books.Kinds.Append(books.Special))
                    if (!BlockBooks.Owns(p, id)) save.Found.Add(id);
                save.Kinds = new List<string>(books.Kinds);
                save.Special = books.Special;
            }
            p.RestoreFull();
            return p;
        }

        /// <summary>One map fight played by a bot to its end; the hero keeps what is left of his HP and potions.</summary>
        public static BlockFight Play(Player hero, Meet meet, string monsterId, BlockBot bot, uint seed)
        {
            var f = BlockMain.Start(hero, Db.Monster(monsterId), meet.Zone, meet.Room, new Mulberry32(seed), false, out _);
            if (Wield != null) f.Kit.Weapon = BlockMain.Rule(Wield) ?? throw new InvalidOperationException("Unknown block weapon: " + Wield);
            while (!f.Over && f.Real < 900)
            {
                bot.Act(f);
                f.Advance(.1, bot.Slow(f));
            }
            if (!f.Over) throw new InvalidOperationException("Map block fight timed out: " + monsterId);
            End(f, monsterId);
            return f;
        }

        /// <summary>The story fight's ending, as MapFight.Over runs it: a won fight is a victory with rewards, a lost one a defeat.</summary>
        static void End(BlockFight f, string what)
        {
            if (!f.Battle.BlockEnd()) throw new InvalidOperationException($"{what}: BlockEnd left the fight open");
            string want = f.Won ? "victory" : "defeat";
            if (f.Battle.State != want) throw new InvalidOperationException($"{what}: state {f.Battle.State}, not {want}");
            if (f.Won && f.Battle.Rewards == null) throw new InvalidOperationException($"{what}: a win with no rewards");
        }

        /// <summary>One map fight from BlockMain.Start to the shared pay (FightPay.Win on a win), played by the good bot.</summary>
        static string Smoke1(Player hero, MonsterDef m, string zone, string room, uint seed)
        {
            var f = BlockMain.Start(hero, m, zone, room, new Mulberry32(seed), false, out _);
            var bot = new BlockBot(BlockBot.Style.Good, seed + 17) { DrinkBelow = .4 };
            while (!f.Over && f.Real < 900)
            {
                bot.Act(f);
                f.Advance(.1, bot.Slow(f));
            }
            if (!f.Over) throw new InvalidOperationException(m.Id + ": timed out");
            End(f, m.Id);
            if (f.Won) FightPay.Win(hero, f.Battle.Rewards, room, m);
            return f.Won ? "won" : "lost";
        }

        /// <summary>
        /// Every way into a map block fight, run to its end once (mode=smoke): each class holding each weapon item, a mimic
        /// in every zone and the plain mimic, an Elite of each affix, every monster the block fight takes, and a forced loss
        /// to a boss (defeat, grit). Throws on the first that breaks; returns the counts.
        /// </summary>
        public static string Smoke()
        {
            var text = new StringBuilder();
            int won = 0, lost = 0;
            void Count(string r) { if (r == "won") won++; else lost++; }
            uint seed = 900;
            var weapons = Db.Data.Items.Where(i => i.IsWeapon).ToList();
            foreach (string cls in Db.Data.Blocks.Classes.Keys)
                foreach (var w in weapons)
                {
                    var hero = Hero(cls, 3, false, 2);
                    var g = hero.MakeGear(w.Id);
                    hero.Data.Gear.Add(g);
                    hero.Equip(g.Uid);
                    if (hero.Weapon?.Id != w.Id) throw new InvalidOperationException($"{cls} could not hold {w.Id}");
                    Count(Smoke1(hero, Db.Monster("mossling"), "thornwood", "thornwood_path", seed++));
                }
            text.Append($"Weapons: {weapons.Count} items x {Db.Data.Blocks.Classes.Count} classes.\n");
            int zones = 0;
            foreach (var z in Db.Data.Zones.Where(z => z.Encounters != null && z.Encounters.Count > 0))
            {
                Count(Smoke1(Hero("warrior", 5, true, 2), Monsters.MakeMimic(z, new Mulberry32(seed)), z.Id, "thornwood_path", seed++));
                zones++;
            }
            Count(Smoke1(Hero("warrior", 5, true, 2), Db.Monster("mimic"), "thornwood", "thornwood_path", seed++));
            text.Append($"Mimics: {zones} zones and the plain one.\n");
            foreach (var a in Db.Data.Affixes)
                Count(Smoke1(Hero("rogue", 4, true, 2), Monsters.MakeElite(Db.Monster("thornback_boar"), a.Id), "thornwood", "thornwood_path", seed++));
            text.Append($"Elites: {Db.Data.Affixes.Count} affixes.\n");
            var taken = Db.Data.Monsters.Where(m => BlockMain.OldFightReason(m) == null).ToList();
            foreach (var m in taken)
                Count(Smoke1(Hero("mage", Math.Max(1, m.Level), true, 2), m, Db.Data.Zones[0].Id, "thornwood_path", seed++));
            text.Append($"Monsters the block fight takes: {taken.Count} of {Db.Data.Monsters.Count} ({string.Join(", ", Db.Data.Monsters.Where(m => BlockMain.OldFightReason(m) != null).Select(m => m.Id + ": " + BlockMain.OldFightReason(m)))} stay turn-based).\n");
            var loser = Hero("warrior", 5, true, 0);
            var f = BlockMain.Start(loser, Db.Monster("thornheart"), "thornheart_hollow", "thornheart_hollow", new Mulberry32(seed), false, out _);
            loser.Data.Hp = 0;
            f.Advance(.1, false);
            End(f, "forced loss");
            if (f.Battle.State != "defeat" || !loser.Data.BossGrit.TryGetValue("thornheart", out var grit) || grit != 1)
                throw new InvalidOperationException("forced loss: no defeat or no grit");
            text.Append("Forced loss to the Thornheart: defeat, grit 1.\n");
            text.Append($"All {won + lost} fights ended clean ({won} won, {lost} lost).\n");
            return text.ToString();
        }

        /// <summary>
        /// The chapter 1 table: per class and monster, the line the map fight brings (Line: how many, HP each), then the plain
        /// and the good bot over `fights` fights each (two potions in the bag, full HP): Win%, seconds a fight (wins and
        /// losses), seconds a monster in front (arrival to death), HP left after a win, potions drunk, monsters that arrived
        /// hurt and that fell on the way (a fight's average); last the XP and gold a won fight pays (the plain bot's wins).
        /// </summary>
        public static string Report(int fights = 100, uint seedBase = 40000, string onlyClass = null, double drinkBelow = 0)
        {
            var text = new StringBuilder();
            var data = Db.Data.Blocks;
            text.Append(FormattableString.Invariant(
                $"Chapter 1 map fights: {fights} a row, seeds {seedBase} + i*37 (bot +17). Default cast {data.DefaultCast}s, boss {data.BossCast}s, quick {data.QuickCast}s. Play x{data.Play}. Bots drink {(drinkBelow > 0 ? $"below {drinkBelow * 100}% HP" : "at 42 / 48 HP missing")}."))
                .Append('\n');
            text.Append("Map scales (HP x, damage x): " + string.Join(", ", data.Main.Select(k => FormattableString.Invariant($"{k.Key} {k.Value.Hp}/{k.Value.Damage}"))) + "\n");
            text.Append("Two Health Potions in the bag, full HP. Gear: Road, Gate, Thornwood = the starting weapon only; Deep, Boss = the chapter 1 shop set.\n");
            if (Wield != null || WieldItem != null) text.Append($"Every hero swings {(Wield != null ? "the " + Wield + "'s way with his own weapon item" : "a " + WieldItem)}.\n");
            text.Append("Line: the monsters a fight brings x their HP each. Mon s: seconds a monster in front. Hurt / Fell: monsters a fight that arrived hurt / fell on the way.\n");
            text.Append("Class    Place      Monster           Kind   Lv  HP  Line   |  Plain%  Plain s  Mon s  HPleft  Pots  Hurt  Fell |  Good%  Good s  Mon s  HPleft  Pots  Hurt  Fell |   XP  Gold\n");
            foreach (string cls in data.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                foreach (var meet in Chapter())
                {
                    string id = meet.ByClass != null ? meet.ByClass[cls] : meet.Monster;
                    var m = Db.Monster(id);
                    string kind = m.Boss ? "boss" : m.Tough ? "tough" : "normal";
                    var cols = new List<string>();
                    double maxHp = 0, xp = 0, gold = 0, paid = 0;
                    var lineOf = BlockMain.Line(m, meet.Room);
                    foreach (var style in new[] { BlockBot.Style.Plain, BlockBot.Style.Good })
                    {
                        double won = 0, secs = 0, left = 0, pots = 0, hurt = 0, fell = 0;
                        var mon = new List<double>();
                        for (uint i = 0; i < fights; i++)
                        {
                            uint seed = seedBase + i * 37;
                            var hero = Hero(cls, meet.Level, meet.Shop, 2);
                            maxHp = hero.MaxHp;
                            var bot = new BlockBot(style, seed + 17) { DrinkBelow = drinkBelow };
                            var f = Play(hero, meet, id, bot, seed);
                            secs += f.Real;
                            pots += f.Drunk;
                            hurt += f.ArrivedHurt;
                            fell += f.FellOnWay;
                            mon.AddRange(f.MonsterSeconds);
                            if (f.Won) { won++; left += hero.Hp; }
                            if (f.Won && style == BlockBot.Style.Plain)
                            {
                                paid++;
                                xp += f.Battle.Rewards.Xp;
                                gold += f.Battle.Rewards.Gold;
                            }
                        }
                        cols.Add(string.Format(CultureInfo.InvariantCulture, "{0,6:F1}  {1,7:F1}  {2,5:F1}  {3,6}  {4,4:F2}  {5,4:F2}  {6,4:F2}",
                            100 * won / fights, secs / fights, mon.Count > 0 ? mon.Average() : 0,
                            won > 0 ? (left / won).ToString("F0", CultureInfo.InvariantCulture) : "-", pots / fights, hurt / fights, fell / fights));
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-8} {1,-10} {2,-17} {3,-6} {4,2} {5,3}  {6,-6} | {7} | {8} | {9,4:F1}  {10,4:F1}\n",
                        cls, meet.Place, id, kind, meet.Level, maxHp, $"{lineOf.Count}x{lineOf[0].Hp}", cols[0], cols[1],
                        paid > 0 ? xp / paid : 0, paid > 0 ? gold / paid : 0);
                }
            }
            return text.ToString();
        }

        // --- The Spire (docs/TOWER_SPEC.md) as block fights ---

        /// <summary>What a hero brings to a flight when it opens: his level (TOWER_SPEC's playthrough: 5-6, 11-12, 16-17), the shop set of the chapter just done (scripts/pace.ts), its potion.</summary>
        static readonly (int level, string potion, Dictionary<string, string[]> gear)[] Flights =
        {
            (6, "health_potion", Chapter1),
            (11, "greater_health_potion", new Dictionary<string, string[]>
            {
                ["warrior"] = new[] { "steel_broadsword", "scale_mail", "scale_coif", "scale_gauntlets", "scale_leggings", "scale_boots" },
                ["mage"] = new[] { "yew_staff", "reedweave_robe", "reedweave_hood", "reedweave_wraps", "reedweave_trousers", "reedweave_slippers" },
                ["rogue"] = new[] { "fenwatch_stiletto", "scale_mail", "scale_coif", "scale_gauntlets", "scale_leggings", "scale_boots" },
            }),
            (16, "superior_health_potion", new Dictionary<string, string[]>
            {
                ["warrior"] = new[] { "hearthfire_blade", "ridgeplate", "ridgeplate_helm", "ridgeplate_gauntlets", "ridgeplate_legguards", "ridgeplate_boots" },
                ["mage"] = new[] { "kindling_rod", "fleecewool_robe", "fleecewool_hood", "fleecewool_mittens", "fleecewool_leggings", "fleecewool_boots" },
                ["rogue"] = new[] { "salamander_kris", "ridgeplate", "ridgeplate_helm", "ridgeplate_gauntlets", "ridgeplate_legguards", "ridgeplate_boots" },
            }),
        };

        /// <summary>The second weapon a hero carries into a flight (pace.ts's chapter 3 spare: no element, for a monster that drinks Fire).</summary>
        static readonly Dictionary<string, string>[] Spares =
        {
            null, null,
            new Dictionary<string, string> { ["warrior"] = "tempered_longsword", ["mage"] = "larchwood_staff", ["rogue"] = "ridgerunner_kris" },
        };

        /// <summary>Potions a Spire bot brings.</summary>
        public const int TowerPotions = 3;

        /// <summary>
        /// A hero of the class as flight `flight` (1-3) opens: its level with the level books read, the story done up to the
        /// flight's quest with each story boss's sure book read, the shop set of the chapter just done, TowerPotions of its
        /// potion. No picks of three (they are random): his books are the sure ones.
        /// </summary>
        public static Player TowerHero(string cls, int flight)
        {
            var (level, potion, gear) = Flights[flight - 1];
            var fl = Db.Data.Flights[flight - 1];
            var p = Player.CreateNew("Bot", cls);
            DevTools.AddLevels(p, level - 1);
            Drakepg.Rules.Books.LearnLevelSkills(p);
            DevTools.CompleteQuestChain(p, Db.Quest(fl.OpensAfter));
            foreach (var q in Db.Quests().Where(q => Quests.Beaten(p, q.Id)))
                if (q.Rewards?.ClassBooks != null && q.Rewards.ClassBooks.TryGetValue(cls, out var sk) && !p.KnowsSkill(sk)) p.Data.Learned.Add(sk);
            foreach (var id in gear[cls])
            {
                var g = p.MakeGear(id);
                p.Data.Gear.Add(g);
                p.Equip(g.Uid);
            }
            if (Spares[flight - 1] != null)
            {
                var sp = p.MakeGear(Spares[flight - 1][cls]);
                p.Data.Gear.Add(sp);
                p.Equip(sp.Uid, "spare");
            }
            p.Data.Gear.Clear();
            p.RemoveItem("health_potion", p.CountItem("health_potion"));
            p.AddItem(potion, TowerPotions);
            p.RestoreFull();
            return p;
        }

        /// <summary>The builds a hero owns: every three of his kinds with every Special of his.</summary>
        public static List<BlockLoadout> Owned(Player p)
        {
            var cls = p.Data.ClassId;
            var kinds = BlockBooks.All(cls).Where(b => BlockBooks.IsKind(cls, b.Id) && BlockBooks.Owns(p, b)).Select(b => b.Id).ToList();
            var specials = BlockBooks.All(cls).Where(b => !BlockBooks.IsKind(cls, b.Id) && BlockBooks.Owns(p, b)).Select(b => b.Id).ToList();
            var list = new List<BlockLoadout>();
            for (int a = 0; a < kinds.Count; a++)
                for (int b = a + 1; b < kinds.Count; b++)
                    for (int c = b + 1; c < kinds.Count; c++)
                        foreach (var sp in specials)
                        {
                            var l = Db.Data.Blocks.Classes[cls].Start.Clone();
                            l.Kinds = new List<string> { kinds[a], kinds[b], kinds[c] };
                            l.Special = sp;
                            list.Add(l);
                        }
            return list;
        }

        static void Carry(Player p, BlockLoadout l)
        {
            var save = BlockBooks.State(p);
            save.Kinds = new List<string>(l.Kinds);
            save.Special = l.Special;
        }

        /// <summary>One Spire floor played by a bot from full HP with TowerPotions of the flight's potion (the hero is reused).</summary>
        public static BlockFight PlayFloor(Player hero, int floor, BlockBot bot, uint seed)
        {
            hero.RestoreFull();
            var potion = Flights[Db.Data.Flights.FindIndex(x => x == Tower.FlightOf(floor))].potion;
            hero.RemoveItem(potion, hero.CountItem(potion));
            hero.AddItem(potion, TowerPotions);
            // He reads the floor: a monster that drinks his weapon's element (resist 100 or more) gets his spare, if it doesn't.
            bool swap = Drinks(floor, hero.Weapon) && hero.Data.Equipment.TryGetValue("spare", out var spare) && spare != null
                && !Drinks(floor, Db.Item(spare.ItemId)) && hero.SwapWeapons();
            var f = BlockMain.StartFloor(hero, floor, new Mulberry32(seed), false);
            while (!f.Over && f.Real < 900)
            {
                bot.Act(f);
                f.Advance(.1, bot.Slow(f));
            }
            if (!f.Over) throw new InvalidOperationException("Spire block fight timed out: floor " + floor);
            if (!f.Battle.BlockEnd()) throw new InvalidOperationException($"floor {floor}: BlockEnd left the fight open");
            if (swap) hero.SwapWeapons();
            if (f.Won && (f.Battle.Rewards.Xp != 0 || f.Battle.Rewards.Gold != 0 || f.Battle.Rewards.Items.Count != 0))
                throw new InvalidOperationException($"floor {floor}: a floor paid on its own");
            return f;
        }

        /// <summary>The floor's monster drinks this weapon's element (resist 100 or more absorbs).</summary>
        static bool Drinks(int floor, ItemDef weapon)
        {
            var e = weapon?.Element;
            var r = Tower.FloorMonster(floor).Resists;
            return e != null && r != null && r.TryGetValue(e, out var v) && v >= 100;
        }

        /// <summary>The builds the Spire bots carry by class and floor (the runner's picks=); a floor without one: search or the class's start.</summary>
        public static readonly Dictionary<(string cls, int floor), BlockLoadout> Picks = new Dictionary<(string, int), BlockLoadout>();

        /// <summary>The Spire table plays the good bot too (false: the plain bot only, for tuning).</summary>
        public static bool TowerGood = true;

        /// <summary>
        /// The Spire as block fights: each class as each flight opens (TowerHero), every floor `fights` times by the plain and the
        /// good bot. He reads each floor before he goes in: with `search` > 0 every build he owns first plays it `search` times
        /// (plain bot) and he carries the one that wins most there (printed as a "pick" line); else Picks, else the class's start.
        /// </summary>
        public static string TowerReport(int fights = 200, uint seedBase = 50000, string onlyClass = null, int onlyFlight = 0, int search = 0)
        {
            var text = new StringBuilder();
            var data = Db.Data.Blocks;
            text.Append(FormattableString.Invariant($"Spire floors as block fights: {fights} a floor, seeds {seedBase} + i*37 + floor*1009 (bot +17). Full HP, {TowerPotions} of the flight's potion.\n"));
            text.Append("Spire scales (HP x, damage x, rise a floor): " + string.Join(", ", data.Tower.Select(k => FormattableString.Invariant($"{k.Key} {k.Value.Hp}/{k.Value.Damage}/{k.Value.Rise}"))) + "\n");
            text.Append("Class    Fl Floor Monster               Lv  HP   Dmg     Twists                     |  Plain%  Plain s  HPleft  Pots |  Good%  Good s  HPleft  Pots | build\n");
            foreach (string cls in data.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                for (int fi = 1; fi <= Db.Data.Flights.Count; fi++)
                {
                    if (onlyFlight > 0 && fi != onlyFlight) continue;
                    var fl = Db.Data.Flights[fi - 1];
                    var hero = TowerHero(cls, fi);
                    text.Append(FormattableString.Invariant($"{cls} flight {fi} ({fl.Name}): level {hero.Level}, {hero.Weapon?.Id}{(hero.SpareWeapon != null ? " (spare " + hero.SpareWeapon.Id + ")" : "")}; owns {string.Join(",", BlockBooks.All(cls).Where(b => BlockBooks.Owns(hero, b)).Select(b => b.Id))}\n"));
                    var start = BlockBooks.Loadout(hero);
                    for (int n = fl.First; n <= fl.Last; n++)
                    {
                        var fd = Tower.FloorDef(n);
                        var why = BlockMain.FloorOldReason(n);
                        string twists = string.Join(",", fd.Twists);
                        if (why != null)
                        {
                            text.AppendFormat(CultureInfo.InvariantCulture, "{0,-8} {1,2} {2,5} {3,-21} {4,2}  old fight: {5} ({6})\n", cls, fi, n, fd.MonsterId, fd.Level, why, twists);
                            continue;
                        }
                        BlockLoadout carry = start;
                        if (Books != null && Books.TryGetValue(cls, out var given)) carry = given;
                        else if (search > 0)
                        {
                            double bestWins = -1;
                            foreach (var l in Owned(hero))
                            {
                                Carry(hero, l);
                                double w = 0;
                                for (uint i = 0; i < search; i++)
                                    if (PlayFloor(hero, n, new BlockBot(BlockBot.Style.Plain, seedBase + 900 + i * 41), seedBase + 900 + i * 41 + (uint)n).Won) w++;
                                if (w > bestWins) { bestWins = w; carry = l; }
                            }
                            text.Append($"pick {cls} {n} {string.Join(",", carry.Kinds)} {carry.Special}\n");
                        }
                        else if (Picks.TryGetValue((cls, n), out var picked)) carry = picked;
                        Carry(hero, carry);
                        var m = BlockMain.Floor(n);
                        var cols = new List<string>();
                        foreach (var style in TowerGood ? new[] { BlockBot.Style.Plain, BlockBot.Style.Good } : new[] { BlockBot.Style.Plain })
                        {
                            double won = 0, secs = 0, left = 0, pots = 0;
                            for (uint i = 0; i < fights; i++)
                            {
                                uint seed = seedBase + i * 37 + (uint)n * 1009;
                                var f = PlayFloor(hero, n, new BlockBot(style, seed + 17), seed);
                                secs += f.Real;
                                pots += f.Drunk;
                                if (f.Won) { won++; left += hero.Hp; }
                            }
                            cols.Add(string.Format(CultureInfo.InvariantCulture, "{0,6:F1}  {1,7:F1}  {2,6}  {3,4:F2}",
                                100 * won / fights, secs / fights, won > 0 ? (left / won).ToString("F0", CultureInfo.InvariantCulture) : "-", pots / fights));
                        }
                        if (cols.Count == 1) cols.Add("     -        -       -     -");
                        text.AppendFormat(CultureInfo.InvariantCulture, "{0,-8} {1,2} {2,5} {3,-21} {4,2} {5,4} {6,-7} {7,-26} | {8} | {9} | {10}\n",
                            cls, fi, n, m.Id, m.Level, m.Hp, $"{m.Damage[0]}-{m.Damage[1]}", twists, cols[0], cols[1], $"{string.Join(",", carry.Kinds)}+{carry.Special}");
                    }
                    Carry(hero, start);
                }
            }
            return text.ToString();
        }
    }
}
