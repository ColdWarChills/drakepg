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
    /// one touched monster), played by the block bots. Also three normal fights in a row with no potion (HP carries).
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

        /// <summary>Stat points as the playthrough bot and the chapter starts spend them (DevTools).</summary>
        static readonly Dictionary<string, string[]> Plan = new Dictionary<string, string[]>
        {
            ["warrior"] = new[] { "str", "str", "end" },
            ["mage"] = new[] { "int", "int", "end" },
            ["rogue"] = new[] { "dex", "dex", "str" },
        };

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

        /// <summary>A hero of the class at `level` (points spent by the plan), in the starting weapon or the chapter 1 set, with `potions` Health Potions.</summary>
        public static Player Hero(string cls, int level, bool shop, int potions)
        {
            var p = Player.CreateNew("Bot", cls);
            DevTools.AddLevels(p, level - 1);
            var plan = Plan[cls];
            for (int i = 0; p.Data.StatPoints > 0; i++) p.SpendStatPoint(plan[i % plan.Length]);
            if (shop)
                foreach (var id in Chapter1[cls])
                {
                    var g = p.MakeGear(id);
                    p.Data.Gear.Add(g);
                    p.Equip(g.Uid);
                }
            p.Data.Gear.Clear();
            if (p.CountItem("health_potion") > 0) p.RemoveItem("health_potion", p.CountItem("health_potion"));
            if (potions > 0) p.AddItem("health_potion", potions);
            p.RestoreFull();
            return p;
        }

        /// <summary>One map fight played by a bot to its end; the hero keeps what is left of his HP and potions.</summary>
        public static BlockFight Play(Player hero, Meet meet, string monsterId, BlockBot bot, uint seed)
        {
            var f = BlockMain.Start(hero, Db.Monster(monsterId), meet.Zone, meet.Room, new Mulberry32(seed), false, out _);
            while (!f.Over && f.Real < 900)
            {
                bot.Act(f);
                f.Advance(.1, bot.Slow(f));
            }
            if (!f.Over) throw new InvalidOperationException("Map block fight timed out: " + monsterId);
            return f;
        }

        /// <summary>
        /// The chapter 1 table: per class and monster, the plain and the good bot over `fights` fights each (two potions in
        /// the bag, full HP): Win%, seconds a fight (wins and losses), HP left after a win, potions drunk. Then three normal
        /// fights in a row by the plain bot with no potion: HP left after each (those still standing), and how many fell.
        /// </summary>
        public static string Report(int fights = 200, uint seedBase = 40000, string onlyClass = null, double drinkBelow = 0)
        {
            var text = new StringBuilder();
            var data = Db.Data.Blocks;
            text.Append(FormattableString.Invariant(
                $"Chapter 1 map fights: {fights} a row, seeds {seedBase} + i*37 (bot +17). Default cast {data.DefaultCast}s, boss {data.BossCast}s, quick {data.QuickCast}s. Play x{data.Play}. Bots drink {(drinkBelow > 0 ? $"below {drinkBelow * 100}% HP" : "at 42 / 48 HP missing")}."))
                .Append('\n');
            text.Append("Map scales (HP x, damage x): " + string.Join(", ", data.Main.Select(k => FormattableString.Invariant($"{k.Key} {k.Value.Hp}/{k.Value.Damage}"))) + "\n");
            text.Append("Two Health Potions in the bag, full HP. Gear: Road, Gate, Thornwood = the starting weapon only; Deep, Boss = the chapter 1 shop set.\n");
            text.Append("Class    Place      Monster           Kind   Lv  HP |  Plain%  Plain s  HPleft  Pots |  Good%  Good s  HPleft  Pots\n");
            foreach (string cls in data.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                foreach (var meet in Chapter())
                {
                    string id = meet.ByClass != null ? meet.ByClass[cls] : meet.Monster;
                    var m = Db.Monster(id);
                    string kind = m.Boss ? "boss" : m.Tough ? "tough" : "normal";
                    var cols = new List<string>();
                    double maxHp = 0;
                    foreach (var style in new[] { BlockBot.Style.Plain, BlockBot.Style.Good })
                    {
                        double won = 0, secs = 0, left = 0, pots = 0;
                        for (uint i = 0; i < fights; i++)
                        {
                            uint seed = seedBase + i * 37;
                            var hero = Hero(cls, meet.Level, meet.Shop, 2);
                            maxHp = hero.MaxHp;
                            var bot = new BlockBot(style, seed + 17) { DrinkBelow = drinkBelow };
                            var f = Play(hero, meet, id, bot, seed);
                            secs += f.Real;
                            pots += f.Drunk;
                            if (f.Won) { won++; left += hero.Hp; }
                        }
                        cols.Add(string.Format(CultureInfo.InvariantCulture, "{0,6:F1}  {1,7:F1}  {2,6}  {3,4:F2}", 100 * won / fights, secs / fights,
                            won > 0 ? (left / won).ToString("F0", CultureInfo.InvariantCulture) : "-", pots / fights));
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-8} {1,-10} {2,-17} {3,-6} {4,2} {5,3} | {6} | {7}\n",
                        cls, meet.Place, id, kind, meet.Level, maxHp, cols[0], cols[1]);
                }
            }
            text.Append("\nThree normal fights in a row, plain bot, no potion (HP carries). HP after fight 1 / 2 / 3 (heroes still standing), and how many fell.\n");
            text.Append("Class    Place      Lv  HP | after 1  after 2  after 3 | fell\n");
            var rows = new (string place, string room, string zone, int level, bool shop, string[] chain)[]
            {
                ("Road", "road_mill", "road", 1, false, new[] { "burrow_rat", "dew_slug", "hedge_pixie" }),
                ("Thornwood", "thornwood_path", "thornwood", 2, false, new[] { "mossling", "thornback_boar", "mossling" }),
                ("Deep", "thornwood_deep", "thornwood_deep", 3, true, new[] { "bramble_bandit", "thornback_boar", "bramble_bandit" }),
            };
            foreach (string cls in data.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                foreach (var row in rows)
                {
                    var meet = new Meet { Place = row.place, Room = row.room, Zone = row.zone, Level = row.level, Shop = row.shop };
                    var after = new[] { new List<double>(), new List<double>(), new List<double>() };
                    int fell = 0;
                    double maxHp = 0;
                    for (uint i = 0; i < fights; i++)
                    {
                        uint seed = seedBase + i * 37;
                        var hero = Hero(cls, row.level, row.shop, 0);
                        maxHp = hero.MaxHp;
                        var bot = new BlockBot(BlockBot.Style.Plain, seed + 17) { DrinkBelow = drinkBelow };
                        for (int k = 0; k < 3; k++)
                        {
                            var f = Play(hero, meet, row.chain[k], bot, seed + (uint)k * 1001);
                            if (!f.Won) { fell++; break; }
                            after[k].Add(hero.Hp);
                        }
                    }
                    string avg(List<double> v) => v.Count == 0 ? "-" : v.Average().ToString("F0", CultureInfo.InvariantCulture);
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-8} {1,-10} {2,2} {3,3} | {4,7}  {5,7}  {6,7} | {7,4:F1}%\n",
                        cls, row.place, row.level, maxHp, avg(after[0]), avg(after[1]), avg(after[2]), 100.0 * fell / fights);
                }
            }
            return text.ToString();
        }
    }
}
