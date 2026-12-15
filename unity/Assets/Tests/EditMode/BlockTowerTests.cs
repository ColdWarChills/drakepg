using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The Spire's floors as block fights (BlockMain.Floor / StartFloor): one monster moved up the level curve with the map's
    /// block numbers and its flight's, twists with a block fight meaning (starting statuses on, the enrage turn on the turn
    /// clock in seconds, No Potions with the Potion button off), the monster never pays ordinary loot.
    /// SpireHunt handles rewards on first and repeat victories.
    /// </summary>
    public sealed class BlockTowerTests
    {
        sealed class Dice : IRng
        {
            public double Next() => .5;
        }

        string json;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static BlockFight Floor(int n, string cls = "warrior")
        {
            var hero = BlockMainBots.TowerHero(cls, Tower.FlightOf(n).First == 1 ? 1 : Tower.FlightOf(n).First == 11 ? 2 : 3);
            return BlockMain.StartFloor(hero, n, new Dice(), false);
        }

        static ActiveStatus On(Battle b, string side, string id) => b.Statuses(side).FirstOrDefault(s => s.Def.Id == id);

        [Test] public void AFloorIsABlockFightAgainstItsOneMonster()
        {
            var raw = Tower.FloorMonster(1);
            var main = Db.Data.Blocks.Main["normal"];
            var scale = Db.Data.Blocks.Tower["thornwood"];
            var m = BlockMain.Floor(1);
            Assert.AreEqual(JsMath.Round(JsMath.Round(raw.Hp * main.Hp) * scale.Hp), m.Hp, "the map's block numbers, then the flight's");
            Assert.AreEqual(raw.Level, m.Level);
            Assert.IsNotNull(m.Tower);
            var f = Floor(1);
            Assert.AreEqual(1, f.Chain.Count, "a floor brings its one monster");
            Assert.AreEqual("spire_foot", f.Room);
            Assert.IsTrue(f.Battle.NoMana);
            Assert.IsNull(f.Battle.ZoneId, "no gather drops in the Spire");
            Assert.IsNull(BlockMain.OldFightReason(null, false, 1));
        }

        [Test] public void EveryFloorUsesTheRow()
        {
            foreach (int n in Enumerable.Range(1, Tower.LastFloor))
            {
                Assert.IsNull(BlockMain.FloorOldReason(n), "floor " + n);
                Assert.IsNotNull(Floor(n).Enemy.Def.Tower);
            }
            Assert.AreEqual("a Heroic rematch", BlockMain.OldFightReason(Monsters.MakeHeroic(Db.Monster("thornheart"))));
        }

        static void Triple(BlockFight f)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(new[] { 1, 1, 1 });
            Assert.IsTrue(f.Play(0));
        }

        [Test] public void ShellCracksWithoutTheRightElementAndRegrowsOnce()
        {
            var f = Floor(17);
            int start = f.Battle.Shell;
            Assert.Greater(start, 0);
            Triple(f);
            Assert.AreEqual(start - 1, f.Battle.Shell);
            f.Enemy.Hp = f.Enemy.MaxHp * .49;
            f.Advance(.05, false);
            Assert.AreEqual(start, f.Battle.Shell);
            f.Battle.Shell--;
            f.Advance(.05, false);
            Assert.AreEqual(start - 1, f.Battle.Shell);
        }

        [Test] public void PhaseReplacesTheOldCastOnlyOnce()
        {
            var f = Floor(20);
            var phase = f.Enemy.Def.Phase;
            f.Enemy.Hp = f.Enemy.MaxHp * (phase.At - .01);
            f.Cast = f.CastTime - .03;
            var log = f.Advance(.05, false);
            Assert.AreEqual(1, log.Count(e => e.Kind == "phase"));
            Assert.IsNull(f.Enemy.Def.Phase);
            Assert.AreEqual(phase.Element, f.Enemy.Def.Element);
            Assert.Less(f.Cast, .2);
        }

        [Test] public void AHealResolvesOnTheFoeUnlessInterrupted()
        {
            var f = Floor(4);
            var heal = f.Enemy.Def.Attacks.First(a => a.Heal > 0);
            f.Battle.Intent = heal;
            f.Enemy.Hp = f.Enemy.MaxHp / 2;
            f.Cast = f.CastTime - .01;
            Assert.IsTrue(f.Advance(.05, false).Any(e => e.Kind == "heal" && e.Source == "enemy"));
            Assert.Greater(f.Enemy.Hp, f.Enemy.MaxHp / 2);
            f.Battle.Intent = heal;
            f.Cast = f.CastTime - .01;
            Triple(f);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "interrupt"));
            Assert.AreEqual(0, f.Cast);
        }

        [Test] public void SpireFireResistanceStillAllowsFireDamage()
        {
            Assert.AreEqual("resisted", Floor(24, "mage").Battle.EffectOn("fire"));
        }

        [Test] public void EveryFloorPaysWhatThePreviewSaysAndRollsTwoRealPieces()
        {
            var p = BlockMainBots.TowerHero("mage", 3);
            var rng = new Mulberry32(45342);
            for (int i = 1; i <= Tower.LastFloor; i++)
            {
                var preview = new SpireHunt(p, i);
                int marks = p.Data.Tower.Marks;
                var h = SpireHunt.Win(p, i, rng);
                Assert.IsNotNull(h, "floor " + i);
                Assert.AreEqual(preview.Marks, p.Data.Tower.Marks - marks);
                Assert.IsTrue(Db.Item(h.Weapon.ItemId).IsWeapon);
                Assert.IsTrue(Db.Item(h.Gear.ItemId).IsArmor || Db.Item(h.Gear.ItemId).IsAccessory);
                if (i % 5 == 0) Assert.AreEqual(preview.Featured, h.Weapon.ItemId);
                var offered = h.Weapon;
                Assert.IsTrue(h.Take(p, 0));
                CollectionAssert.AreEquivalent(offered.Rolls, p.Data.Gear.Last().Rolls);
                Assert.IsFalse(h.Take(p, 2));
                p.Data.Gear.Clear(); // Make room for the next test drop. Full bags are covered below.
            }
        }

        [Test] public void RepeatPaysBaseAndOneChoiceButNeverAnotherMilestone()
        {
            var p = Floor(1).Hero;
            var dice = new Dice();
            Assert.IsNull(SpireHunt.Win(p, 2, dice));
            Assert.IsNull(SpireHunt.Win(p, 11, dice));
            p.Data.Tower.Best = 4;
            var first = SpireHunt.Win(p, 5, dice);
            Assert.IsNotNull(first.Clear.Prize);
            double xp = p.Xp, gold = p.Gold;
            int marks = p.Data.Tower.Marks;
            var again = SpireHunt.Win(p, 5, dice);
            Assert.IsNull(again.Clear);
            Assert.AreEqual(5, p.Data.Tower.Best);
            Assert.Greater(again.Marks, 0);
            Assert.Less(again.Marks, first.Marks);
            Assert.AreEqual(xp + again.Xp, p.Xp);
            Assert.AreEqual(gold + again.Gold, p.Gold);
            Assert.AreEqual(marks + again.Marks, p.Data.Tower.Marks);
            while (p.FreeSlots > 0) p.Data.Gear.Add(p.MakeGear(again.Gear.ItemId));
            Assert.IsFalse(again.Take(p, 1));
            Assert.IsTrue(again.Take(p, 2));
            Assert.IsFalse(again.Take(p, 2));
            Assert.AreEqual(marks + again.Marks + again.StudyMarks, p.Data.Tower.Marks);
            Assert.AreEqual(xp + again.Xp + again.StudyXp, p.Xp);
        }

        [Test] public void MaxLevelPaysGoldInstead()
        {
            var p = Floor(1).Hero;
            int gold = new SpireHunt(p, 1).Gold;
            p.Data.Level = Db.B.MaxLevel;
            var h = SpireHunt.Win(p, 1, new Dice());
            Assert.AreEqual(0, h.Xp);
            Assert.AreEqual(gold * 2, h.Gold);
            Assert.IsTrue(h.Take(p, 2));
            Assert.AreEqual(0, p.Xp);
        }

        [Test] public void TheMonsterNeverPaysOrdinaryMapLoot()
        {
            var f = Floor(1);
            f.Enemy.Hp = 1;
            f.Swing = f.Kit.Swing - .01;
            f.Advance(.05, false);
            Assert.IsTrue(f.Won);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual("victory", f.Battle.State);
            var r = f.Battle.Rewards;
            Assert.AreEqual(0, r.Xp);
            Assert.AreEqual(0, r.Gold);
            Assert.AreEqual(0, r.Items.Count);
            var hero = f.Hero;
            var clear = Tower.ClearFloor(hero, 1, new Dice());
            Assert.AreEqual(Tower.MarksFor(1), clear.Marks);
            Assert.AreEqual(1, hero.Data.Tower.Best);
            Assert.IsNull(Tower.ClearFloor(hero, 1, new Dice()), "first-clear pay only once");
        }

        [Test] public void NoPotionsMeansNoPotions()
        {
            var f = Floor(8);
            Assert.IsTrue(f.Battle.NoItems);
            f.Hero.Data.Hp = 10;
            int before = f.Hero.Data.Inventory.Sum(e => e.Qty);
            Assert.AreEqual(0, f.Potions, "the Potion button reads No potions");
            Assert.IsFalse(f.Potion());
            Assert.AreEqual(before, f.Hero.Data.Inventory.Sum(e => e.Qty));
            var g = Floor(1);
            g.Hero.Data.Hp = 10;
            Assert.AreEqual(BlockMainBots.TowerPotions, g.Potions);
            Assert.IsTrue(g.Potion(), "other floors drink as before");
        }

        [Test] public void StartingStatusesStartOnTimedOnTheTurnClock()
        {
            var turn = Db.Data.Blocks.Turn;
            var fury = Floor(7);
            var cry = On(fury.Battle, "enemy", "war_cry");
            Assert.IsNotNull(cry, "Fury: the monster starts with War Cry");
            Assert.AreEqual(3 * turn, fury.Remaining(cry), .001);
            var ambush = Floor(12, "mage");
            Assert.IsNotNull(On(ambush.Battle, "player", "shock"), "Ambush: the hero starts Shocked");
            var shown = ambush.Advance(.01, false);
            Assert.IsTrue(shown.Any(e => e.Kind == "status" && e.Status == "shock" && e.Target == "player"), "shown from the first moment");
        }

        [Test] public void ShortFuseEnragesAfterItsSeconds()
        {
            double Enraged(int floor, double seconds)
            {
                var f = Floor(floor);
                f.Enemy.MaxHp = f.Enemy.Hp = 1000000;
                f.Enemy.Def.Damage = new double[] { 0, 0 };
                for (double t = 0; t < seconds; t += .5) f.Advance(.5, false);
                return f.Battle.Enrage;
            }
            var fuse = Db.B.Tower.ShortFuse * Db.Data.Blocks.Turn;
            Assert.AreEqual(fuse, BlockMain.EnrageSeconds(BlockMain.Floor(2)), .001);
            Assert.AreEqual(0, Enraged(2, fuse - 1));
            Assert.Greater(Enraged(2, fuse + 1), 0, "Short Fuse: enraged once its seconds have passed");
            Assert.AreEqual(0, Enraged(1, fuse + 1), "a floor without it waits for the usual enrage");
            Assert.AreEqual($"Enrages after {System.Math.Round(fuse)} s.", BlockMain.TwistText(Db.Twist("short_fuse")));
            Assert.AreEqual($"Starts with War Cry for {System.Math.Round(3 * Db.Data.Blocks.Turn)} s.", BlockMain.TwistText(Db.Twist("fury")));
            Assert.AreEqual(Db.Twist("warded").Text, BlockMain.TwistText(Db.Twist("warded")), "the rest reads as written");
        }

        [Test] public void UnshakableMeansItsCastCantBePushedBack()
        {
            BlockFight Pushed(int floor)
            {
                var f = Floor(floor);                         // a warrior with the Maul: a run of 3 pushes the cast back 1 s
                f.Kit.Weapon = BlockMain.Rule("maul");
                f.Advance(.01, false);
                f.Lock = 0;
                f.Cast = 0;
                f.Events.Clear();
                var row = (List<int>)f.Row;
                row.Clear();
                row.AddRange(new[] { 1, 1, 1 });
                Assert.IsTrue(f.Play(0));
                return f;
            }
            var steady = Pushed(9);                           // Ash Imp: Unshakable, Short Fuse
            Assert.AreEqual(0, steady.Cast, .001, "nothing pushes its cast back");
            Assert.IsTrue(steady.Events.Any(e => e.Kind == "steady"), "and it says so");
            Assert.IsFalse(steady.Events.Any(e => e.Kind == "delay"));
            var moved = Pushed(7);                            // Ash Imp: Fury
            Assert.Less(moved.Cast, 0, "without the twist the push lands");
            Assert.AreEqual("Its cast can't be pushed back.", BlockMain.TwistText(Db.Twist("unshakable")));
            Assert.IsNull(Db.Monster("thornheart").Tower);
        }
    }
}
