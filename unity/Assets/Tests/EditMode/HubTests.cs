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
            CollectionAssert.AreEqual(new[] { "elites", "chests", "bank" }, steps[0].Features.Select(f => f.Def.Id).ToArray());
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
            CollectionAssert.AreEqual(new[] { "shop", "guild", "bank", "coach", "tower" }, services.Select(s => s.Kind).ToArray());
            var shop = services[0];
            Assert.IsTrue(shop.Open);
            CollectionAssert.AreEquivalent(new[] { "brindlemoor", "reedwatch", "hearthold" }, shop.Rooms.Select(r => r.Id).ToArray());
            var bank = services[2];
            Assert.IsFalse(bank.Open, "the bank opens with the first town");
            Assert.AreEqual("Opens in Brindlemoor, Reedwatch or Hearthold", bank.Lock);
            Assert.IsEmpty(bank.Rooms, "no person: it opens in any town");
            var coach = services[3];
            Assert.IsFalse(coach.Open);
            Assert.AreEqual("Opens in Reedwatch or Hearthold", coach.Lock);
            var tower = services[4];
            Assert.IsFalse(tower.Open);
            Assert.AreEqual("Opens after The Thornheart", tower.Lock);
            CollectionAssert.AreEqual(new[] { "spire_foot" }, tower.Rooms.Select(r => r.Id).ToArray());
            Assert.AreEqual("shop", Hub.PersonIn(Db.Room("reedwatch"), "shop").Role.Kind);
            Assert.IsNull(Hub.PersonIn(Db.Room("thornwood_path"), "shop"), "no shop in a field room");
        }

        [Test]
        public void LastTwoBossesEachOpenASigilTier()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var steps = Hub.Steps(player);
            CollectionAssert.AreEqual(new[] { "sigils_dusk" }, steps.First(s => s.Boss?.QuestId == "the_old_one").Features.Select(f => f.Def.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "sigils_eclipse" }, steps.First(s => s.Boss?.QuestId == "the_frozen_roost").Features.Select(f => f.Def.Id).ToArray());
            Assert.IsNull(Features.SigilCap(player), "no Sigils before Stormcoil");
            foreach (var (quest, cap) in new[] { ("eye_of_the_storm", "dawn"), ("the_old_one", "dusk"), ("the_frozen_roost", "eclipse") })
            {
                player.Data.Quests[quest] = new QuestState { Status = "done", Count = 0 };
                Assert.AreEqual(cap, Features.SigilCap(player), quest);
            }
        }

        [Test]
        public void SigilCapLowersTheTierAndKeepsTheCount()
        {
            foreach (var source in new[] { "mob", "elite", "boss", "chest" })
            {
                var plain = new Mulberry32(77);
                var dawn = new Mulberry32(77);
                var dusk = new Mulberry32(77);
                int any = 0, dawnAny = 0, duskAny = 0;
                for (int i = 0; i < 10000; i++)
                {
                    var a = Items.RollSigil(plain, source);
                    var b = Items.RollSigil(dawn, source, "dawn");
                    var c = Items.RollSigil(dusk, source, "dusk");
                    if (a != null) any++;
                    if (b != null) dawnAny++;
                    if (c != null) duskAny++;
                    Assert.IsTrue(b == null || b == "dawn", source + ": capped at Dawn");
                    Assert.IsTrue(c == null || c == "dawn" || c == "dusk", source + ": capped at Dusk");
                    Assert.AreEqual(a == "eclipse" ? "dusk" : a, c, source + ": only Eclipse falls");
                }
                Assert.Greater(any, 0, source);
                Assert.AreEqual(any, dawnAny, source + ": no Sigil lost");
                Assert.AreEqual(any, duskAny, source + ": no Sigil lost");
                var e1 = new Mulberry32(5);
                var e2 = new Mulberry32(5);
                for (int i = 0; i < 2000; i++) Assert.AreEqual(Items.RollSigil(e1, source), Items.RollSigil(e2, source, "eclipse"), source + ": the Eclipse cap is today's roll");
            }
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
        public void MarksReadTheSave()
        {
            // A fresh hero: the rank a new hero has, no Spire mark, the first level skill still to come.
            var player = Player.CreateNew("Hero", "warrior");
            var services = Hub.Services(player);
            Assert.AreEqual("Rank F", services.First(s => s.Kind == "guild").Mark, "the rank as the Guild board writes it");
            Assert.IsNull(services.First(s => s.Kind == "tower").Mark, "the Spire is shut: no mark");
            Assert.IsNull(services.First(s => s.Kind == "shop").Mark);
            Assert.IsNull(services.First(s => s.Kind == "coach").Mark);
            var first = player.ClassDef.Skills.Where(s => s.Level > 1).OrderBy(s => s.Level).First();
            Assert.AreEqual($"Level {first.Level}: {Db.Skill(first.SkillId).Name} book", Hub.NextSkill(player));
            Assert.AreEqual("Level 2: Second Wind book", Hub.NextSkill(player));
            Assert.IsFalse(player.KnowsSkill(first.SkillId), "the next skill is one he does not know yet");

            // The Spire open but not climbed: still nothing; climbed: his best floor as the Spire's panel writes it.
            Quests.RecordKill(player, Db.Monster("thornheart"));
            Assert.IsNull(Hub.Services(player).First(s => s.Kind == "tower").Mark, "open, not climbed");
            player.Data.Tower.Best = 12;
            Assert.AreEqual($"Best floor: 12 / {Tower.LastFloor}", Hub.Services(player).First(s => s.Kind == "tower").Mark);
            player.Data.Guild.Rank = 2;
            Assert.AreEqual($"Rank {Guild.RankId(2)}", Hub.Services(player).First(s => s.Kind == "guild").Mark);
            Assert.AreNotEqual("Rank F", Hub.RankMark(player));

            // The top level: no level skill is left, for any class.
            foreach (var id in new[] { "warrior", "mage", "rogue" })
            {
                var top = Player.CreateNew("Hero", id);
                Assert.IsNotNull(Hub.NextSkill(top), id);
                top.Data.Level = Db.B.MaxLevel;
                // Level skills come as books (save v23): read them all, then nothing is left.
                Books.LearnLevelSkills(top);
                Assert.IsNull(Hub.NextSkill(top), id);
            }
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
