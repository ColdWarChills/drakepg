using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The road's gate guard (room `road_gate`, one per class): no Anchor Stone on the prologue road, and its gear is
    /// never a piece the hero set out with, could already have from the road's pests, or surely gets again from a Guild promotion.
    /// </summary>
    public class GateGuardTests
    {
        static readonly string[] Classes = { "warrior", "mage", "rogue" };

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [TearDown]
        public void ResetCheats() => Cheats.Reset();

        static string GuardOf(string cls) => Db.Room("road_gate").Boss.ByClass[cls];

        /// <summary>Win the class's guard fight on one seed in this area and return what it dropped.</summary>
        static List<string> Win(string cls, string zoneId, uint seed)
        {
            Cheats.OneHit = true;
            Cheats.God = true;
            var b = new Battle(Player.CreateNew("Test", cls), Db.Monster(GuardOf(cls)), new Mulberry32(seed)) { ZoneId = zoneId };
            for (int turn = 0; !b.IsOver && turn < 20; turn++) b.Attack();
            Assert.AreEqual("victory", b.State, $"{cls} seed {seed}");
            return b.Rewards.Items.Select(i => i.ItemId).ToList();
        }

        [Test]
        public void NoAnchorStoneOnTheRoad()
        {
            foreach (var cls in Classes)
            {
                int road = 0, elsewhere = 0;
                for (uint seed = 1; seed <= 300; seed++)
                {
                    road += Win(cls, "road", seed).Count(id => id == Rework.AnchorStone);
                    elsewhere += Win(cls, "thornwood", seed).Count(id => id == Rework.AnchorStone);
                }
                Assert.AreEqual(0, road, $"{cls}: Anchor Stones from the guard on the road");
                // Boss odds are 0.2: the same fight anywhere else still drops one now and then.
                Assert.Greater(elsewhere, 20, $"{cls}: Anchor Stones from the same fight off the road");
            }
            Assert.IsFalse(Rework.AnchorCanDrop("road"));
            Assert.IsTrue(Rework.AnchorCanDrop("thornwood"));
            Assert.IsTrue(Rework.AnchorCanDrop(null));
        }

        [Test]
        public void GuardGearIsNeverAStarterOrRoadPiece()
        {
            var road = Db.LootTable("road").Tiers.Values.SelectMany(t => t).Select(e => e.ItemId).ToHashSet();
            foreach (var cls in Classes)
            {
                // Gear the Guild's promotions surely give this class later (E: Leather Armor for everyone).
                var promoted = Db.Data.Promotions.Values.SelectMany(p => (p.Items ?? new List<string>())
                    .Concat(p.ClassItems != null && p.ClassItems.TryGetValue(cls, out var own) ? new[] { own } : new string[0])).ToHashSet();
                var def = Db.Class(cls);
                var guard = Db.Monster(GuardOf(cls));
                Assert.IsNotNull(guard.Loot, $"{cls}: the guard has a loot table");
                var pieces = Db.LootTable(guard.Loot).Tiers.Values.SelectMany(t => t).Select(e => e.ItemId).ToList();
                Assert.IsNotEmpty(pieces, $"{cls}: the guard drops gear");
                foreach (var id in pieces)
                {
                    Assert.AreNotEqual(def.Weapon, id, $"{cls}: the starting weapon");
                    Assert.AreNotEqual(def.Armor, id, $"{cls}: the class's starting armor");
                    Assert.IsFalse(road.Contains(id), $"{cls}: {id} also drops from the road's pests");
                    Assert.IsFalse(promoted.Contains(id), $"{cls}: {id} is also a Guild promotion reward");
                }
                // Its potion drop is not gear, and every win gives a piece (boss odds: common 1).
                Assert.IsTrue(Win(cls, "road", 7).Any(id => pieces.Contains(id)), $"{cls}: a sure piece");
            }
        }
    }
}
