using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Any class, any weapon kind, in the block fight: the weapon in the hand brings its own swing and rule whoever holds it
    /// (its hits gain from the holder's own class stat); Darts, the rogue's second weapon: thrown, far, a dart that lands may Poison.
    /// </summary>
    public sealed class BlockWeaponTests
    {
        sealed class Dice : IRng
        {
            public double Next() => .5;
        }

        string json;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static BlockData Data => Db.Data.Blocks;

        static Player Holding(string cls, string item)
        {
            var hero = Player.CreateNew("Test", cls);
            var g = hero.MakeGear(item);
            hero.Data.Gear.Add(g);
            Assert.IsTrue(hero.Equip(g.Uid), cls + " takes " + item);
            Assert.AreEqual(item, hero.Weapon.Id);
            return hero;
        }

        // A line of mosslings for a rogue swinging `weapon` (the one in front tough enough not to fall, those behind 1000 HP).
        static BlockFight Line(string weapon)
        {
            var b = BlockBuild.Of("rogue", Data.Classes["rogue"].Start);
            b.Weapon = BlockMain.Rule(weapon);
            var f = new BlockFight(BlockFight.Starter("rogue", b), b, Enumerable.Repeat(Db.Monster("mossling"), 4).ToList(), new Dice(), false);
            f.Advance(.01, false);
            foreach (var x in f.Line) x.Enemy.MaxHp = x.Enemy.Hp = 1000;
            f.Enemy.MaxHp = f.Enemy.Hp = 100000;
            f.Lock = 0;
            f.Events.Clear();
            return f;
        }

        static void SwingOnce(BlockFight f)
        {
            f.Swing = f.Kit.Swing - .01;
            f.Advance(.05, false);
        }

        [Test] public void EveryClassSwingsTheKindInHisHand()
        {
            var items = new Dictionary<string, string>
            {
                ["sword"] = "iron_sword", ["axe"] = "briar_axe", ["staff"] = "oak_staff", ["wand"] = "briar_wand",
                ["dagger"] = "hunting_knife", ["darts"] = "darts",
            };
            foreach (var cls in Data.Classes.Keys)
                foreach (var pair in items)
                {
                    var hero = Holding(cls, pair.Value);
                    Assert.AreEqual(pair.Key, BlockMain.Build(hero).Weapon.Id, cls + " with " + pair.Value);
                    Assert.IsTrue(BlockMain.HasOwnRule(hero.Weapon));
                }
            // A kind with no block weapon (the hammer) falls to the class's own.
            Assert.AreEqual("staff", BlockMain.Build(Holding("mage", "thunderhead_maul")).Weapon.Id);
            Assert.AreEqual("sword", BlockMain.Build(Holding("warrior", "thunderhead_maul")).Weapon.Id);
        }

        [Test] public void AnotherClassesWeaponHitsFromTheHoldersOwnStat()
        {
            var hero = Holding("warrior", "oak_staff");
            Assert.AreEqual(Player.HitStat(hero.Stats, hero.ClassDef), hero.StatForType("magic"));
            Assert.AreEqual(hero.Stats["str"], hero.StatForType("magic"), "a warrior's staff hits from STR");
        }

        [Test] public void AWarriorWithAStaffFightsAMapFightToItsEnd()
        {
            foreach (var (cls, item) in new[] { ("warrior", "oak_staff"), ("mage", "hunting_knife"), ("rogue", "iron_sword"), ("warrior", "darts") })
            {
                var hero = Holding(cls, item);
                var f = BlockMain.Start(hero, Db.Monster("mossling"), "thornwood", "thornwood_path", new Mulberry32(7), false, out _);
                Assert.AreEqual(BlockMain.WeaponFor(hero.Weapon, cls), f.Kit.Weapon);
                var bot = new BlockBot(BlockBot.Style.Good, 7);
                while (!f.Over && f.Real < 900)
                {
                    bot.Act(f);
                    f.Advance(.1, bot.Slow(f));
                }
                Assert.IsTrue(f.Won, cls + " with " + item);
            }
        }

        [Test] public void DartsAreTheRoguesSecondWeaponInTheTierTwoChest()
        {
            var rogue = Data.Classes["rogue"];
            var darts = rogue.Weapon("darts");
            Assert.AreEqual("far", darts.Reach);
            Assert.AreEqual(2, darts.Strikes);
            Assert.AreEqual(rogue.Weapon("dagger").Swing, darts.Swing, "the dagger's rhythm");
            Assert.AreEqual(.15, darts.Power, "heavier strikes than the dagger's: its Poison is worth less than single-block haste");
            Assert.IsFalse(darts.SingleHaste, "no reward for singles");
            Assert.AreEqual("poison", darts.Status);
            Assert.AreEqual(.25, darts.Odds);
            StringAssert.Contains("Poison", darts.Text);
            StringAssert.Contains("25%", darts.Text);
            Assert.IsTrue(rogue.Chests[1].Any(d => d.Type == "weapon" && d.Id == "darts"));
            Assert.IsFalse(rogue.Chests.SelectMany(c => c).Any(d => d.Id == "knives"), "Knives is a book only now");
            var item = Db.Item("darts");
            Assert.AreEqual("darts", Db.WeaponKind(item));
            Assert.AreEqual("wpn_darts", item.Art);
        }

        [Test] public void EachDartsItemMatchesTheDaggerBesideIt()
        {
            // The road II chest's Darts: the Rusty Dagger the rogue holds when he opens it; the shop's: the Hunting Knife beside it.
            foreach (var (darts, dagger) in new[] { ("darts", "rusty_dagger"), ("trapper_darts", "hunting_knife") })
            {
                var a = Db.Item(darts);
                var b = Db.Item(dagger);
                CollectionAssert.AreEqual(b.Damage, a.Damage, darts);
                Assert.AreEqual(b.DamageType, a.DamageType, darts);
                Assert.AreEqual(b.Tier, a.Tier, darts);
                CollectionAssert.AreEqual(b.Stats, a.Stats, darts);
                Assert.AreEqual("darts", Db.WeaponKind(a));
                Assert.AreEqual(.65, a.Grip);
            }
        }

        // A `cls` hero swinging `weapon` at a lone `monster` too tough to fall.
        static BlockFight Alone(string cls, string weapon, string monster = "mossling")
        {
            var b = BlockBuild.Of(cls, Data.Classes[cls].Start);
            b.Weapon = BlockMain.Rule(weapon);
            var f = new BlockFight(BlockFight.Starter(cls, b), b, new List<MonsterDef> { Db.Monster(monster) }, new Dice(), false);
            f.Advance(.01, false);
            f.Enemy.MaxHp = f.Enemy.Hp = 100000;
            f.Lock = 0;
            f.Cast = 0;
            f.Events.Clear();
            return f;
        }

        static void Run(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
            Assert.IsTrue(f.Play(0));
        }

        [Test] public void AMaulsRunOfThreePushesTheCastBack()
        {
            var f = Alone("warrior", "maul");
            Run(f, 1, 1, 1);
            var push = f.Events.Single(e => e.Kind == "delay" && e.MoveId == "maul");
            Assert.AreEqual(1, push.Bonus);
            Assert.AreEqual(-1 * f.CastSpeed, f.Cast, .001, "the cast a second back");
            var g = Alone("warrior", "maul");
            Run(g, 1, 1);
            Assert.IsFalse(g.Events.Any(e => e.Kind == "delay" && e.MoveId == "maul"), "a pair pushes nothing");
            var h = Alone("warrior", "axe");
            Run(h, 1, 1, 1);
            Assert.IsFalse(h.Events.Any(e => e.Kind == "delay" && e.MoveId == "axe"), "the axe pushes nothing");
            StringAssert.Contains("pushes the cast back 1 s", Data.Classes["warrior"].Weapon("maul").Text);
        }

        [Test] public void AMaulSwingIsBlunt()
        {
            double Swung(string weapon)
            {
                var f = Alone("warrior", weapon, "millstone_crab");   // weak to Blunt
                f.Kit.Weapon.Power = .4;
                SwingOnce(f);
                return f.Events.Where(e => e.Kind == "hit" && e.Source == "player").Sum(e => e.Damage);
            }
            Assert.Greater(Swung("maul"), Swung("axe") * 1.5, "the same swing, Blunt, on a monster weak to it");
        }

        [Test] public void AnOrbsRunOfThreeGivesFocusBack()
        {
            double After(string weapon, params int[] run)
            {
                var f = Alone("mage", weapon);
                f.Focus = 1;
                Run(f, run);
                return f.Focus;
            }
            Assert.AreEqual(After("staff", 1, 1, 1) + .5, After("orb", 1, 1, 1), .001, "half a second more than the staff");
            Assert.AreEqual(After("staff", 1, 1), After("orb", 1, 1), .001, "a pair gives nothing back");
            var f2 = Alone("mage", "orb");
            Run(f2, 1, 1, 1);
            Assert.AreEqual(.5, f2.Events.Single(e => e.Kind == "focus" && e.MoveId == "orb").Bonus);
            StringAssert.Contains("0.5 s of Focus back", Data.Classes["mage"].Weapon("orb").Text);
        }

        [Test] public void MaulsAndOrbsAreSoldInBrindlemoorAndFoundInTheFen()
        {
            var shop = Db.Room("brindlemoor").Npcs.SelectMany(x => x.Role?.Stock ?? new List<string>()).ToList();
            CollectionAssert.IsSubsetOf(new[] { "iron_maul", "glass_orb" }, shop, "sold beside the Iron Sword and the Oak Staff");
            foreach (var (item, kind) in new[] { ("iron_maul", "maul"), ("glass_orb", "orb"), ("bogstone_maul", "maul"), ("marshglass_orb", "orb") })
            {
                Assert.AreEqual(kind, Db.WeaponKind(Db.Item(item)), item);
                foreach (var cls in new[] { "warrior", "mage", "rogue" })
                    Assert.AreEqual(kind, BlockMain.WeaponFor(Db.Item(item), cls).Id, cls + " " + item);
            }
            var fen = Db.LootTable("fen").Tiers["common"].Select(e => e.ItemId).ToList();
            CollectionAssert.IsSubsetOf(new[] { "bogstone_maul", "marshglass_orb" }, fen);
        }

        [Test] public void ADartReachesTheOneBehindAtHalf()
        {
            var f = Line("darts");
            SwingOnce(f);
            var hits = f.Events.Where(e => e.Source == "player" && (e.Kind == "hit" || e.Kind == "miss")).ToList();
            Assert.AreEqual(2, hits.Count(e => e.Place == 0), "two darts at the one in front");
            Assert.AreEqual(2, hits.Count(e => e.Place == 1), "and each at the one behind");
            Assert.AreEqual(0, hits.Count(e => e.Place == 2));
            var front = hits.First(e => e.Place == 0 && e.Kind == "hit");
            var behind = hits.First(e => e.Place == 1 && e.Kind == "hit");
            Assert.AreEqual(front.Damage * .5, behind.Damage, 1.01, "half a dart behind");
        }

        [Test] public void ADartThatLandsMayPoisonTheOneItHit()
        {
            var g = Line("darts");                       // the dice roll .5: 25% does not land
            SwingOnce(g);
            Assert.IsFalse(g.Line[0].Statuses("enemy").Any(s => s.Def.Id == "poison"));
            var h = Line("dagger");                      // the dagger sets nothing, whatever its odds
            h.Kit.Weapon.Odds = 1;
            SwingOnce(h);
            Assert.IsFalse(h.Line[0].Statuses("enemy").Any(s => s.Def.Id == "poison"));
            var f = Line("darts");
            f.Kit.Weapon.Odds = 1;                       // sure odds land
            SwingOnce(f);
            Assert.IsTrue(f.Line[0].Statuses("enemy").Any(s => s.Def.Id == "poison"), "the one in front is Poisoned");
            Assert.IsTrue(f.Line[1].Statuses("enemy").Any(s => s.Def.Id == "poison"), "the one behind it too");
            Assert.IsFalse(f.Line[2].Statuses("enemy").Any(s => s.Def.Id == "poison"), "out of reach");
        }
    }
}
