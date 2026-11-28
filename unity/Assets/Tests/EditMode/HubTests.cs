using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>The Menu page (Hub): what the first town and each boss open, from the data, and where the town services stand.</summary>
    public class HubTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [Test]
        public void FreshHeroSeesEverythingLockedAndNamed()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var steps = Hub.Steps(player);
            Assert.AreEqual(1 + BossBoard.Rows(player).Count, steps.Count, "the first town, then one card per story boss");
            Assert.IsNull(steps[0].Boss);
            CollectionAssert.AreEqual(new[] { "elites", "chests" }, steps[0].Features.Select(f => f.Def.Id).ToArray());
            CollectionAssert.AreEqual(BossBoard.Rows(player).Select(r => r.QuestId).ToArray(), steps.Skip(1).Select(s => s.Boss.QuestId).ToArray(), "story order");
            Assert.IsFalse(steps.Any(s => s.Done), "nothing done");
            var all = steps.SelectMany(s => s.Features).ToList();
            Assert.IsFalse(all.Any(f => f.Open), "everything locked");
            Assert.IsTrue(all.All(f => !string.IsNullOrEmpty(f.Def.Name) && !string.IsNullOrEmpty(f.Def.Short) && f.Lock.StartsWith("Opens ")), "named, a hover line, a lock line");
            Assert.AreEqual("Opens in Brindlemoor, Reedwatch or Hearthold", steps[0].Features[0].Lock);
            var thorns = steps.First(s => s.Boss?.QuestId == "heart_of_thorns");
            Assert.AreEqual("shield_bash", thorns.Book.Id, "the warrior's book from Heart of Thorns");
            Assert.IsFalse(thorns.BookGiven);
            Assert.AreEqual("meteor", Hub.Steps(Player.CreateNew("Hero", "mage")).First(s => s.Boss?.QuestId == "heart_of_thorns").Book.Id, "a book per class");

            var services = Hub.Services(player);
            CollectionAssert.AreEqual(new[] { "shop", "guild", "coach", "tower" }, services.Select(s => s.Kind).ToArray());
            var shop = services[0];
            Assert.IsTrue(shop.Open);
            CollectionAssert.AreEquivalent(new[] { "brindlemoor", "reedwatch", "hearthold" }, shop.Rooms.Select(r => r.Id).ToArray());
            var coach = services[2];
            Assert.IsFalse(coach.Open);
            Assert.AreEqual("Opens in Reedwatch or Hearthold", coach.Lock);
            var tower = services[3];
            Assert.IsFalse(tower.Open);
            Assert.AreEqual("Opens after The Thornheart", tower.Lock);
            CollectionAssert.AreEqual(new[] { "spire_foot" }, tower.Rooms.Select(r => r.Id).ToArray());
            Assert.AreEqual("shop", Hub.PersonIn(Db.Room("reedwatch"), "shop").Role.Kind);
            Assert.IsNull(Hub.PersonIn(Db.Room("thornwood_path"), "shop"), "no shop in a field room");
        }

        [Test]
        public void ThornheartBeatenOpensSpareWeaponAndSpire()
        {
            var player = Player.CreateNew("Hero", "warrior");
            Quests.RecordKill(player, Db.Monster("thornheart"));
            var steps = Hub.Steps(player);
            var thorns = steps.First(s => s.Boss?.QuestId == "heart_of_thorns");
            Assert.IsTrue(thorns.Done);
            CollectionAssert.AreEqual(new[] { "weapon_swap", "tower" }, thorns.Features.Select(f => f.Def.Id).ToArray());
            Assert.IsTrue(thorns.Features.All(f => f.Open));
            Assert.IsFalse(thorns.BookGiven, "the book comes at the turn-in, not on the kill");
            var sigils = steps.SelectMany(s => s.Features).Single(f => f.Def.Id == "sigils");
            Assert.IsFalse(sigils.Open);
            Assert.AreEqual("eye_of_the_storm", steps.First(s => s.Features.Contains(sigils)).Boss.QuestId);
            Assert.AreEqual("Opens after The Stormcoil", sigils.Lock);
            Assert.IsTrue(Hub.Services(player).First(s => s.Kind == "tower").Open);
        }

        [Test]
        public void DisabledFeatureNeverListed()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var disabled = Db.Features().Where(f => f.Disabled).Select(f => f.Id).ToList();
            Assert.IsNotEmpty(disabled, "the data has switched-off features to test with");
            Cheats.AllFeatures = true;
            try
            {
                var listed = Hub.Steps(player).SelectMany(s => s.Features).Select(f => f.Def.Id).ToList();
                Assert.IsFalse(listed.Intersect(disabled).Any(), "no switched-off feature on the page");
                Assert.IsFalse(Hub.Services(player).Any(s => s.Kind == "forge"));
            }
            finally
            {
                Cheats.Reset();
            }
        }
    }
}
