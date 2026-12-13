using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The one block choice per hero (BlockChoice, BlockMain.Build): the defaults, each class's switch and the way back,
    /// the weapon's rule and the Special's slot numbers kept, one hero's choice not another's, the class data untouched.
    /// </summary>
    public sealed class BlockChoiceTests
    {
        string json;

        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() => Db.Load(json);
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static readonly (string cls, int slot, string def, string alt)[] Cases =
        {
            ("mage", 1, "fire", "frost"), ("warrior", 3, "shout", "bash"), ("rogue", 3, "trick", "knives"),
        };

        static string[] Ids(BlockBuild b) => b.Kinds.Select(k => k.Id).ToArray();

        [Test] public void AHeroStartsOnHisClassDefaults()
        {
            foreach (var c in Cases)
            {
                var hero = Player.CreateNew("Test", c.cls);
                var start = Db.Data.Blocks.Classes[c.cls].Start;
                Assert.IsFalse(BlockChoice.Alt(hero), c.cls);
                CollectionAssert.AreEqual(start.Kinds, Ids(BlockMain.Build(hero)), c.cls);
                Assert.AreEqual(c.def, BlockMain.Build(hero).Kinds[c.slot - 1].Id, c.cls);
            }
        }

        [Test] public void TheSwitchChangesOneSlotAndComesBack()
        {
            foreach (var c in Cases)
            {
                var hero = BlockMainBots.Hero(c.cls, 3, true, 0);
                var before = BlockMain.Build(hero);
                Assert.AreEqual(c.alt, BlockChoice.Toggle(hero), c.cls);
                var after = BlockMain.Build(hero);
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(i == c.slot - 1 ? c.alt : before.Kinds[i].Id, after.Kinds[i].Id, $"{c.cls} slot {i + 1}");
                // The weapon in his hand's rule and the Special with its slot numbers stay.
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
            }
        }

        [Test] public void OneHerosChoiceIsNotAnothers()
        {
            var a = Player.CreateNew("A", "mage");
            var b = Player.CreateNew("B", "mage");
            var w = Player.CreateNew("W", "warrior");
            BlockChoice.Toggle(a);
            Assert.AreEqual("frost", BlockMain.Build(a).Kinds[0].Id);
            Assert.AreEqual("fire", BlockMain.Build(b).Kinds[0].Id);
            Assert.AreEqual("shout", BlockMain.Build(w).Kinds[2].Id);
            // A new hero (a new game, a loaded save) is a new Player: back on the default.
            Assert.AreEqual("fire", BlockMain.Build(Player.CreateNew("A", "mage")).Kinds[0].Id);
            // Nothing of it is in the save's own loadout.
            CollectionAssert.AreEqual(b.Data.Loadout, a.Data.Loadout);
        }

        [Test] public void ThePatternReadsByTheBlocksInTheSlots()
        {
            var mage = Player.CreateNew("Test", "mage");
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

        /// <summary>The first slot 1 block of a map fight against an Ash Imp, played alone: the damage it did.</summary>
        static double FirstSlotOneHit(bool frost)
        {
            var hero = BlockMainBots.Hero("mage", 3, true, 0);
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
