using System.Collections.Generic;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The loss card's weapon line (LossHints): when it shows and what it says.</summary>
    public class LossHintsTests
    {
        static readonly List<string> Elements = new List<string> { "fire", "ice", "earth", "energy" };
        static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
        {
            ["fire"] = "Fire", ["ice"] = "Ice", ["earth"] = "Earth", ["energy"] = "Energy",
        };

        static MonsterDef Monster(Dictionary<string, double> resists, WeakTo weak = null) => new MonsterDef { Resists = resists, WeakTo = weak };

        static string Line(MonsterDef m, string weapon) => LossHints.Text(LossHints.Weapon(m, weapon, Elements), Labels);

        [Test]
        public void NothingWhenTheWeaponIsNotResisted()
        {
            var bog = Monster(new Dictionary<string, double> { ["earth"] = 50, ["energy"] = -50 });
            Assert.IsNull(LossHints.Weapon(bog, null, Elements), "a neutral weapon");
            Assert.IsNull(LossHints.Weapon(bog, "fire", Elements), "an element it doesn't resist");
            Assert.IsNull(LossHints.Weapon(Monster(new Dictionary<string, double> { ["earth"] = 24 }), "earth", Elements), "under the battle's 25");
            Assert.IsNull(LossHints.Weapon(null, "earth", Elements), "no monster");
        }

        [Test]
        public void ResistedNamesWhatItIsWeakTo()
        {
            var bog = Monster(new Dictionary<string, double> { ["earth"] = 50, ["energy"] = -50, ["ice"] = -10 });
            Assert.AreEqual("Earth weapon: resisted. Weak to Energy", Line(bog, "earth"));
            Assert.AreEqual("Earth weapon: resisted.", Line(Monster(new Dictionary<string, double> { ["earth"] = 25 }), "earth"));
            var blunt = Monster(new Dictionary<string, double> { ["fire"] = 30, ["ice"] = -25 }, new WeakTo { Blunt = 50, Poison = 25 });
            Assert.AreEqual("Fire weapon: resisted. Weak to Ice, Blunt, Poison", Line(blunt, "fire"));
        }

        [Test]
        public void ImmuneAndAbsorbed()
        {
            Assert.AreEqual("Earth weapon: no effect.", Line(Monster(new Dictionary<string, double> { ["earth"] = 100 }), "earth"));
            Assert.AreEqual("Earth weapon: absorbed. Weak to Energy",
                Line(Monster(new Dictionary<string, double> { ["earth"] = 150, ["energy"] = -25 }), "earth"));
            // An "all" resist counts toward every element, as in battle.
            Assert.AreEqual("Fire weapon: resisted.", Line(Monster(new Dictionary<string, double> { ["fire"] = 10, ["all"] = 20 }), "fire"));
        }
    }
}
