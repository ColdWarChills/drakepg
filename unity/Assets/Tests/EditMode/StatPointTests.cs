using System;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Stat points: the level-up card's free Undo (Player.RefundStatPoint), the Character panel's paid reset
    /// (ResetStatPoints, StatResetPrice), the placed points worked out from the class floor (no save field), the
    /// Recommended stat (ClassDef.MainStat) and what each stat does for the hero (StatUses).
    /// </summary>
    public class StatPointTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static readonly string[] Classes = { "warrior", "mage", "rogue" };

        static Player Hero(string cls, int chapter = 1, int levels = 0)
        {
            var p = Player.CreateNew("Points", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (levels > 0) DevTools.AddLevels(p, levels);
            return p;
        }

        static string Snapshot(Player p) =>
            $"hp {p.Hp} mp {p.Mp} max {p.MaxHp}/{p.MaxMp} points {p.Data.StatPoints} gold {p.Gold} " +
            string.Join(" ", Stat.Keys.Select(k => $"{k} {p.Data.BaseStats[k]}"));

        [Test]
        public void RefundIsTheExactInverseOfSpend()
        {
            foreach (var cls in Classes)
                foreach (var stat in Stat.Keys)
                    foreach (var hurt in new[] { false, true })
                    {
                        var p = Hero(cls, levels: 1);
                        // A hurt hero with MP spent too: a clamp at full HP or MP would hide a wrong amount.
                        if (hurt)
                        {
                            p.Data.Hp = Math.Floor(p.MaxHp / 2);
                            p.Data.Mp = Math.Floor(p.MaxMp / 2);
                        }
                        var before = Snapshot(p);
                        Assert.IsTrue(p.SpendStatPoint(stat), $"{cls} spend {stat}");
                        Assert.AreNotEqual(before, Snapshot(p), $"{cls} {stat}: spending changed nothing");
                        Assert.IsTrue(p.RefundStatPoint(stat), $"{cls} refund {stat}");
                        Assert.AreEqual(before, Snapshot(p), $"{cls} {stat} hurt={hurt}");
                    }
        }

        [Test]
        public void RefundTakesBackTheHpAndMpItGaveDownToTheirFloors()
        {
            var p = Hero("mage", levels: 1);
            Assert.IsTrue(p.SpendStatPoint(Stat.End));
            p.Data.Hp = 3;
            Assert.IsTrue(p.RefundStatPoint(Stat.End));
            Assert.AreEqual(1, p.Hp, "HP -4 stops at 1");
            Assert.IsTrue(p.SpendStatPoint(Stat.Int));
            p.Data.Mp = 1;
            Assert.IsTrue(p.RefundStatPoint(Stat.Int));
            Assert.AreEqual(0, p.Mp, "MP -2 stops at 0");
        }

        [Test]
        public void TheFloorCannotBeUndercut()
        {
            foreach (var cls in Classes)
            {
                var p = Hero(cls, levels: 2);
                var before = Snapshot(p);
                foreach (var stat in Stat.Keys) Assert.IsFalse(p.RefundStatPoint(stat), $"{cls} {stat}: nothing placed yet");
                Assert.AreEqual(before, Snapshot(p));
                Assert.IsTrue(p.SpendStatPoint(Stat.Int));
                Assert.IsTrue(p.RefundStatPoint(Stat.Int));
                Assert.IsFalse(p.RefundStatPoint(Stat.Int), $"{cls}: one placed, one back");
                Assert.AreEqual(before, Snapshot(p));
            }
        }

        [Test]
        public void PlacedPointsAreCountedFromTheClassFloor()
        {
            foreach (var cls in Classes)
            {
                var fresh = Hero(cls);
                foreach (var stat in Stat.Keys) Assert.AreEqual(0, fresh.PlacedPoints(stat), $"{cls} fresh {stat}");

                // Level growth is not placed.
                var grown = Hero(cls, levels: 3);
                Assert.AreEqual(0, grown.PlacedTotal, $"{cls} after level ups");
                Assert.AreEqual(9, grown.Data.StatPoints);
                grown.SpendStatPoint(Stat.Dex);
                grown.SpendStatPoint(Stat.Dex);
                grown.SpendStatPoint(Stat.End);
                Assert.AreEqual(2, grown.PlacedPoints(Stat.Dex), $"{cls} dex");
                Assert.AreEqual(1, grown.PlacedPoints(Stat.End), $"{cls} end");
                Assert.AreEqual(0, grown.PlacedPoints(Stat.Str) + grown.PlacedPoints(Stat.Int), $"{cls} the rest");
                Assert.AreEqual(3, grown.PlacedTotal);

                // A chapter-3 start places every point by its plan.
                var ch3 = Hero(cls, chapter: 3);
                Assert.AreEqual(0, ch3.Data.StatPoints, $"{cls} chapter 3 has all placed");
                Assert.AreEqual(Db.B.StatPointsPerLevel * (ch3.Level - 1), ch3.PlacedTotal, $"{cls} chapter 3 placed");
                Assert.Greater(ch3.PlacedPoints(ch3.ClassDef.MainStat), 0, $"{cls} chapter 3 main stat");
            }
        }

        [Test]
        public void ResetReturnsEveryPlacedPointAndChargesThePrice()
        {
            foreach (var cls in Classes)
            {
                var p = Hero(cls, chapter: 3);
                p.Data.Hp = Math.Floor(p.MaxHp / 2);
                p.Data.Mp = Math.Floor(p.MaxMp / 2);
                var price = p.StatResetPrice;
                p.Data.Gold = price + 5;
                var placed = p.PlacedTotal;
                var hp = p.Hp - 4 * p.PlacedPoints(Stat.End);
                var mp = Math.Max(0, p.Mp - 2 * p.PlacedPoints(Stat.Int));
                Assert.IsTrue(p.ResetStatPoints(), cls);
                Assert.AreEqual(5, p.Gold, $"{cls} paid");
                Assert.AreEqual(placed, p.Data.StatPoints, $"{cls} points back");
                Assert.AreEqual(0, p.PlacedTotal, $"{cls} nothing placed");
                foreach (var stat in Stat.Keys) Assert.AreEqual(p.StatFloor(stat), p.Data.BaseStats[stat], $"{cls} {stat} at its floor");
                Assert.AreEqual(Math.Max(1, hp), p.Hp, $"{cls} hp taken back");
                Assert.AreEqual(mp, p.Mp, $"{cls} mp taken back");
                // And the points can be placed again.
                Assert.IsTrue(p.SpendStatPoint(p.ClassDef.MainStat));
            }
        }

        [Test]
        public void ResetIsRefusedWithTooLittleGoldOrNothingPlaced()
        {
            var p = Hero("rogue", chapter: 3);
            p.Data.Gold = p.StatResetPrice - 1;
            var before = Snapshot(p);
            Assert.IsFalse(p.ResetStatPoints(), "gold short");
            Assert.AreEqual(before, Snapshot(p));

            var none = Hero("rogue", levels: 4);
            none.Data.Gold = 10000;
            before = Snapshot(none);
            Assert.IsFalse(none.ResetStatPoints(), "nothing placed");
            Assert.AreEqual(before, Snapshot(none));
        }

        [Test]
        public void ResetPriceGrowsWithTheLevelSquared()
        {
            Assert.AreEqual(2, Db.B.StatReset.GoldPerLevelSq);
            var p = Hero("warrior");
            foreach (var (level, price) in new[] { (1, 2), (2, 8), (8, 128), (14, 392) })
            {
                p.Data.Level = level;
                Assert.AreEqual(price, p.StatResetPrice, $"level {level}");
            }
        }

        [Test]
        public void EachClassHasItsMainStat()
        {
            Assert.AreEqual(Stat.Str, Db.Class("warrior").MainStat);
            Assert.AreEqual(Stat.Int, Db.Class("mage").MainStat);
            Assert.AreEqual(Stat.Dex, Db.Class("rogue").MainStat);
        }

        [Test]
        public void StatUsesComeFromTheRules()
        {
            string Tags(Player p, string stat) => string.Join(",", p.StatUses(stat).Select(u => u.Tag + (u.Count > 0 ? u.Count.ToString() : "")));
            var mage = Hero("mage");
            Assert.AreEqual("", Tags(mage, Stat.Str), "STR does nothing for a fresh mage");
            Assert.AreEqual("damage,mp", Tags(mage, Stat.Int));
            Assert.AreEqual("hit,crit,dodge", Tags(mage, Stat.Dex));
            Assert.AreEqual("hp", Tags(mage, Stat.End));
            // At level 2 the mage, with its level books read, knows Mend, a heal that adds INT.
            var mage2 = Hero("mage", levels: 1);
            Books.LearnLevelSkills(mage2);
            Assert.AreEqual("damage,heals,mp", Tags(mage2, Stat.Int));

            var warrior = Hero("warrior");
            Assert.AreEqual("damage", Tags(warrior, Stat.Str));
            Assert.AreEqual("mp", Tags(warrior, Stat.Int));
            var rogue = Hero("rogue");
            Assert.AreEqual("damage,hit,crit,dodge", Tags(rogue, Stat.Dex));
            Assert.AreEqual("", Tags(rogue, Stat.Str), "the dagger and the rogue's skills hit with DEX");

            // A magic book skill on a warrior: INT feeds that one skill.
            warrior.Data.Learned.Add("meteor");
            Assert.AreEqual("skills1,mp", Tags(warrior, Stat.Int));
        }
    }
}
