using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// A hero whose fights are block fights has no MP, so nothing hands him a mana potion: a room chest's and a Guild
    /// promotion's come as the health potion of the same price (Items.ManaSwap), or gold. The old fights keep theirs.
    /// </summary>
    public class NoManaTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [Test]
        public void ManaPotionsSwapForHealthPotionsOfTheSamePrice()
        {
            foreach (var mana in Db.Data.Items.Where(Items.IsManaPotion))
            {
                var id = Items.ManaSwap(mana.Id, out var gold);
                if (id == null)
                {
                    Assert.AreEqual(mana.Price, gold, mana.Id + ": no match pays its price");
                    continue;
                }
                var hp = Db.Item(id);
                Assert.Greater(hp.Restore.Hp ?? 0, 0, mana.Id + " -> " + id);
                Assert.AreEqual(mana.Price, hp.Price, mana.Id + " -> " + id);
                Assert.AreEqual(0, gold);
            }
            Assert.AreEqual("health_potion", Items.ManaSwap("mana_potion", out _));
            Assert.AreEqual("health_potion", Items.ManaSwap("health_potion", out _), "anything else stays itself");
        }

        [Test]
        public void ChestsGiveNoManaToABlockHero()
        {
            var zones = Db.Data.Zones.Where(z => z.Encounters != null && z.Encounters.Any(e => Db.Monster(e.MonsterId).Drops.Any(d => Items.IsManaPotion(Db.Item(d.ItemId))))).ToList();
            Assert.IsNotEmpty(zones, "some zone's monsters drop mana potions");
            int oldMana = 0, blockMana = 0;
            foreach (var zone in zones)
                for (uint seed = 1; seed <= 200; seed++)
                {
                    oldMana += Monsters.RollChestLoot(zone, new Mulberry32(seed)).Items.Count(g => Items.IsManaPotion(Db.Item(g.ItemId)));
                    blockMana += Monsters.RollChestLoot(zone, new Mulberry32(seed), noMana: true).Items.Count(g => Items.IsManaPotion(Db.Item(g.ItemId)));
                }
            Assert.Greater(oldMana, 0, "the old fights' chests still hold mana potions");
            Assert.AreEqual(0, blockMana, "a block hero's chests hold none");
        }

        static Player PromotedTo(string rankId, bool noMana)
        {
            var ranks = Enumerable.Range(0, Guild.MaxRank + 1).Select(Guild.RankId).ToList();
            var below = ranks.IndexOf(rankId) - 1;
            var p = Player.CreateNew("Clerk", "warrior");
            p.Data.Inventory.Clear();
            p.Data.Guild.Rank = below;
            p.Data.Guild.Points = Guild.PointsToNext(below);
            p.Data.Guild.Hunts.Clear();
            p.Data.Guild.Hunts.Add(new HuntState { Key = "elite:mossling", Count = Guild.HuntDef("elite:mossling").Count });
            var r = Guild.TurnIn(p, "elite:mossling", new Mulberry32(7), null, noMana);
            Assert.IsNotNull(r);
            CollectionAssert.Contains(r.Promotions, rankId);
            return p;
        }

        [Test]
        public void RankBPromotionGivesNoManaToABlockHero()
        {
            Assert.IsTrue(Db.Data.Promotions["B"].Items.Any(id => Items.IsManaPotion(Db.Item(id))), "rank B's promotion lists a mana potion");
            var old = PromotedTo("B", false);
            var block = PromotedTo("B", true);
            Assert.IsTrue(old.Data.Inventory.Any(e => Items.IsManaPotion(Db.Item(e.ItemId))), "the old fights keep it");
            Assert.IsFalse(block.Data.Inventory.Any(e => Items.IsManaPotion(Db.Item(e.ItemId))), "a block hero gets none");
            Assert.AreEqual(old.Data.Inventory.Sum(e => e.Qty), block.Data.Inventory.Sum(e => e.Qty), "one potion for one");
        }
    }
}
