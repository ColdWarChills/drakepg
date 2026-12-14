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
    }
}
