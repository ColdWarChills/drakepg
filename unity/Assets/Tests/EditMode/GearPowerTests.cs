using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// One Power for gear (2026-12-13): a STR, DEX or INT line on worn gear counts as that much of the wearer's own class
    /// stat, whoever wears it ("Power +N"); END stays END ("Health +N"). The rings are read from the data: Copper Band
    /// (STR), Fox Ring (DEX) and Moonstone Ring (INT) carry the same stat size.
    /// </summary>
    public class GearPowerTests
    {
        [OneTimeSetUp]
        public void Load() => Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));

        static Player Wearing(string cls, string ringId)
        {
            var p = Player.CreateNew("Ring", cls);
            if (ringId != null) p.Data.Equipment["ring1"] = p.MakeGear(ringId);
            return p;
        }

        [Test]
        public void MageGainsTheSameFromAStrRingAsFromAnIntRing()
        {
            Assert.AreEqual(Db.Item("copper_band").StatOf(Stat.Str), Db.Item("moonstone_ring").StatOf(Stat.Int), "the two rings should carry the same stat size");
            var bare = Wearing("mage", null);
            var str = Wearing("mage", "copper_band");
            var intRing = Wearing("mage", "moonstone_ring");
            Assert.Greater(intRing.Stats.Int, bare.Stats.Int, "an INT ring adds to a mage's INT");
            Assert.AreEqual(intRing.Stats.Int, str.Stats.Int, "a STR ring adds to a mage's INT as much as an INT ring");
            Assert.AreEqual(intRing.Power, str.Power, 1e-9, "the same Power");
            Assert.AreEqual(bare.Stats.Str, str.Stats.Str, "a mage's STR is untouched by a STR ring");
        }

        [Test]
        public void DexRingOnAWarriorIsStrAndAddsNoCrit()
        {
            var bare = Wearing("warrior", null);
            var fox = Wearing("warrior", "fox_ring");
            var copper = Wearing("warrior", "copper_band");
            Assert.AreEqual(copper.Stats.Str, fox.Stats.Str, "a DEX ring gives a warrior STR");
            Assert.AreEqual(bare.Stats.Dex, fox.Stats.Dex, "and no DEX");
            Assert.AreEqual(bare.CritChance, fox.CritChance, 1e-12, "so no crit from it");
        }

        [Test]
        public void GearWordsArePowerAndHealth()
        {
            var (power, health) = Player.GearPowerHealth(new System.Collections.Generic.Dictionary<string, double> { ["str"] = 3, ["end"] = 1 });
            Assert.AreEqual(3, power);
            Assert.AreEqual(Player.HpPerEnd, health);
        }
    }
}
