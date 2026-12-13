using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The one block choice per hero (BlockChoice, BlockMain.Build): the defaults, the second kind earned by its book's
    /// skill, each class's switch and the way back, the weapon's rule and the Special's slot numbers kept, one hero's
    /// choice not another's, the class data untouched, and the choice kept by the save (old, new and broken ones).
    /// </summary>
    public sealed class BlockChoiceTests
    {
        string json;

        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() => Db.Load(json);
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static readonly (string cls, int slot, string def, string alt, string book)[] Cases =
        {
            ("mage", 1, "fire", "frost", "frost_lance"), ("warrior", 3, "shout", "bash", "shield_bash"), ("rogue", 3, "trick", "knives", "fan_of_knives"),
        };

        static string[] Ids(BlockBuild b) => b.Kinds.Select(k => k.Id).ToArray();

        /// <summary>The hero has read the book that gives his class's second kind.</summary>
        static Player Read(Player hero)
        {
            hero.Data.Learned.Add(BlockChoice.Book(hero).Id);
            return hero;
        }

        [Test] public void AHeroStartsOnHisClassDefaultsAndTheSecondKindIsLocked()
        {
            foreach (var c in Cases)
            {
                var hero = Player.CreateNew("Test", c.cls);
                var start = Db.Data.Blocks.Classes[c.cls].Start;
                Assert.AreEqual(c.book, BlockChoice.Book(hero).Id, c.cls);
                Assert.IsFalse(BlockChoice.Unlocked(hero), c.cls);
                Assert.IsFalse(BlockChoice.Alt(hero), c.cls);
                // Not owned: the switch does nothing.
                Assert.AreEqual(c.def, BlockChoice.Toggle(hero), c.cls);
                CollectionAssert.AreEqual(start.Kinds, Ids(BlockMain.Build(hero)), c.cls);
                // The book read: owned, and still on the default until he switches.
                Read(hero);
                Assert.IsTrue(BlockChoice.Unlocked(hero), c.cls);
                Assert.AreSame(BlockChoice.AltKind(hero), BlockChoice.GivenBy(c.cls, c.book), c.cls);
                Assert.IsNull(BlockChoice.GivenBy(c.cls, "light_bolt"), c.cls);
                CollectionAssert.AreEqual(start.Kinds, Ids(BlockMain.Build(hero)), c.cls);
            }
        }

        [Test] public void TheSwitchChangesOneSlotAndComesBack()
        {
            foreach (var c in Cases)
            {
                var hero = Read(BlockMainBots.Hero(c.cls, 3, true, 0));
                var before = BlockMain.Build(hero);
                Assert.AreEqual(c.alt, BlockChoice.Toggle(hero), c.cls);
                var after = BlockMain.Build(hero);
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(i == c.slot - 1 ? c.alt : before.Kinds[i].Id, after.Kinds[i].Id, $"{c.cls} slot {i + 1}");
                // The weapon in his hand's rule stays.
                Assert.AreSame(BlockMain.WeaponFor(hero.Weapon, c.cls), after.Weapon, c.cls);
                Assert.AreSame(before.Weapon, after.Weapon, c.cls);
                // Only the Mage's Special changes (Firestorm without Fire: its ice twin); every Special keeps its slot numbers.
                Assert.AreEqual(c.cls == "mage" ? "icestorm" : before.Special.Id, after.Special.Id, c.cls);
                CollectionAssert.AreEqual(before.Special.Pattern, after.Special.Pattern, c.cls);
                Assert.AreEqual(before.Special.Power[0], after.Special.Power[0], c.cls);
                CollectionAssert.AreEqual(before.Bag, after.Bag, c.cls);
                // The class's own data is not touched.
                Assert.AreEqual(c.def, Db.Data.Blocks.Classes[c.cls].Start.Kinds[c.slot - 1], c.cls);
                Assert.AreEqual(c.def, BlockChoice.Toggle(hero), c.cls);
                CollectionAssert.AreEqual(Ids(before), Ids(BlockMain.Build(hero)), c.cls);
                Assert.IsFalse(hero.Data.Prizes.Any(k => k.StartsWith("block:")), c.cls);
            }
        }

        [Test] public void OneHerosChoiceIsNotAnothers()
        {
            var a = Read(Player.CreateNew("A", "mage"));
            var b = Read(Player.CreateNew("B", "mage"));
            var w = Read(Player.CreateNew("W", "warrior"));
            BlockChoice.Toggle(a);
            Assert.AreEqual("frost", BlockMain.Build(a).Kinds[0].Id);
            Assert.AreEqual("fire", BlockMain.Build(b).Kinds[0].Id);
            Assert.AreEqual("shout", BlockMain.Build(w).Kinds[2].Id);
            // Nothing of it is in the old fight's loadout.
            CollectionAssert.AreEqual(b.Data.Loadout, a.Data.Loadout);
        }

        [Test] public void TheChoiceIsKeptByTheSave()
        {
            // A new save: the book read, switched, written and read back.
            var mage = Read(Player.CreateNew("Test", "mage"));
            BlockChoice.Toggle(mage);
            var back = SaveFile.Read(SaveFile.Write(mage));
            Assert.AreEqual("frost", BlockMain.Build(back).Kinds[0].Id);
            Assert.AreEqual("icestorm", BlockMain.Build(back).Special.Id);
            // An old save (no key): the default, with the kind owned when its skill is known.
            var old = SaveFile.Read(SaveFile.Write(Read(Player.CreateNew("Old", "mage"))));
            Assert.IsTrue(BlockChoice.Unlocked(old));
            Assert.AreEqual("fire", BlockMain.Build(old).Kinds[0].Id);
            // Broken saves: the key without its skill, another class's key, the key twice.
            var noSkill = Player.CreateNew("Broken", "mage");
            noSkill.Data.Prizes.Add(BlockChoice.Key("frost"));
            noSkill = SaveFile.Read(SaveFile.Write(noSkill));
            Assert.IsFalse(BlockChoice.Alt(noSkill));
            Assert.AreEqual("fire", BlockMain.Build(noSkill).Kinds[0].Id);
            var wrongClass = Read(Player.CreateNew("Broken", "mage"));
            wrongClass.Data.Prizes.Add(BlockChoice.Key("bash"));
            Assert.AreEqual("fire", BlockMain.Build(SaveFile.Read(SaveFile.Write(wrongClass))).Kinds[0].Id);
            var twice = Read(Player.CreateNew("Broken", "mage"));
            twice.Data.Prizes.Add(BlockChoice.Key("frost"));
            twice.Data.Prizes.Add(BlockChoice.Key("frost"));
            twice = SaveFile.Read(SaveFile.Write(twice));
            Assert.AreEqual("frost", BlockMain.Build(twice).Kinds[0].Id);
            Assert.AreEqual("fire", BlockChoice.Toggle(twice));
            Assert.IsFalse(twice.Data.Prizes.Contains(BlockChoice.Key("frost")));
        }

        [Test] public void ThePatternReadsByTheBlocksInTheSlots()
        {
            var mage = Read(Player.CreateNew("Test", "mage"));
            Assert.AreEqual("Fire  →  Wind  →  Fire", BlockChoicePanel.PatternLine(BlockMain.Build(mage)));
            BlockChoice.Toggle(mage);
            var b = BlockMain.Build(mage);
            Assert.AreEqual("Frost  →  Wind  →  Frost", BlockChoicePanel.PatternLine(b));
            // No Fire in the build: the combo is ice too, by name and by element.
            Assert.AreEqual("Icestorm", b.Special.Name);
            Assert.AreEqual("ice", b.Special.Element);
            Assert.AreEqual("chill", b.Special.Status);
            BlockChoice.Toggle(mage);
            Assert.AreEqual("firestorm", BlockMain.Build(mage).Special.Id);
        }

        [Test] public void ThePageSaysWhereTheSecondKindComesFrom()
        {
            var mage = Player.CreateNew("Test", "mage");
            StringAssert.Contains("Frost Lance book (Level 3)", BlockChoicePanel.Source(mage));
            mage.AddItem(Books.BookId("frost_lance"));
            StringAssert.Contains("in your bag", BlockChoicePanel.Source(mage));
            StringAssert.Contains("Thornheart", BlockChoicePanel.Source(Player.CreateNew("Test", "warrior")));
            StringAssert.Contains("Rank D", BlockChoicePanel.Source(Player.CreateNew("Test", "rogue")));
        }

        /// <summary>The first slot 1 block of a map fight against an Ash Imp, played alone: the damage it did.</summary>
        static double FirstSlotOneHit(bool frost)
        {
            var hero = Read(BlockMainBots.Hero("mage", 3, true, 0));
            BlockChoice.Set(hero, frost);
            var f = BlockMain.Start(hero, Db.Monster("ash_imp"), "thornwood_deep", "thornwood_deep", new Mulberry32(7), false, out _);
            Assert.AreEqual(frost ? "frost" : "fire", f.Kit.Kinds[0].Id);
            for (int step = 0; step < 600 && !f.Over; step++)
            {
                int at = f.Row.ToList().IndexOf(1);
                if (at >= 0 && f.CanPlay(at))
                {
                    double hp = f.Enemy.Hp;
                    Assert.IsTrue(f.Play(at));
                    return hp - f.Enemy.Hp;
                }
                f.Advance(.1, false);
            }
            Assert.Fail("No slot 1 block came");
            return 0;
        }

        [Test] public void FrostHurtsAnAshImpThatFireCannot()
        {
            double fire = FirstSlotOneHit(false), frost = FirstSlotOneHit(true);
            Assert.AreEqual(0, fire, "The Ash Imp takes no fire");
            Assert.Greater(frost, 0);
        }
    }
}
