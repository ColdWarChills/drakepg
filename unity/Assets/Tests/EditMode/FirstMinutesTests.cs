using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The first-minutes fixes from his first playtest (2026-12-06): quiet features, the stock-up pointer, the danger mark,
    /// the boss silhouettes and the tutorial fight's potion.
    /// </summary>
    public class FirstMinutesTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [Test]
        public void QuietFeaturesAreOnButNeverAnnounced()
        {
            var player = Player.CreateNew("Hero", "warrior");
            Travel.VisitRoom(player, "brindlemoor");
            foreach (var id in new[] { "elites", "chests", "bank" })
            {
                Assert.IsTrue(Db.Feature(id).Quiet, id + " is quiet");
                Assert.IsTrue(Features.On(player, id), id + " is on at Brindlemoor");
            }
            var ids = Features.Unseen(player).Features.Select(f => f.Id).ToList();
            CollectionAssert.DoesNotContain(ids, "elites");
            CollectionAssert.DoesNotContain(ids, "chests");
            CollectionAssert.DoesNotContain(ids, "bank");
        }

        [Test]
        public void StockUpPointsAtTobinAndCountsItselfDone()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var need = Quests.Prep(player);
            Assert.IsNotNull(need, "the first quest asks for potions");
            Assert.AreEqual("tobin", need.NpcId);
            Assert.AreEqual("Brindlemoor", need.Room);
            Assert.Less(need.Have, need.Need);
            player.AddItem(need.ItemId, need.Need);
            Assert.IsNull(Quests.Prep(player), "carrying enough completes it by itself");
        }

        [Test]
        public void StockUpStopsOnceTheBossIsDown()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var room = Db.Data.Rooms.First(r => r.Boss?.QuestId == "heart_of_thorns");
            Quests.RecordKill(player, Db.Monster(room.Boss.MonsterId));
            Assert.IsNull(Quests.Prep(player));
        }

        [Test]
        public void ExitsToAreasFarAboveTheHeroAreDangerous()
        {
            var player = Player.CreateNew("Hero", "warrior");
            Assert.Greater(Travel.DangerLevel(player, "frostfang_pass"), 0, "the snow pass is far above a level-1 hero");
            Assert.AreEqual(0, Travel.DangerLevel(player, "brindlemoor"), "a town is never dangerous");
            Assert.AreEqual(0, Travel.DangerLevel(player, "thornwood_path"), "the first forest is fine for a new hero");
            player.Data.Level = 30;
            Assert.AreEqual(0, Travel.DangerLevel(player, "frostfang_pass"), "no mark once the hero outgrows it");
        }

        [Test]
        public void BossesAreUnseenUntilMetOrBeaten()
        {
            var player = Player.CreateNew("Hero", "warrior");
            Assert.IsFalse(BossBoard.Rows(player).Any(r => r.Seen), "a new hero has met none");
            var first = BossBoard.Rows(player).First();
            Travel.VisitRoom(player, first.RoomId);
            Assert.IsTrue(BossBoard.Rows(player).First(r => r.RoomId == first.RoomId).Seen, "walking into its room meets it");
            var bog = Db.Data.Rooms.First(r => r.Boss?.QuestId == "mother_of_the_mire");
            Quests.RecordKill(player, Db.Monster(bog.Boss.MonsterId));
            Assert.IsTrue(BossBoard.Rows(player).First(r => r.QuestId == "mother_of_the_mire").Seen, "beating it counts as seen");
        }

        [Test]
        public void TutorialPotionRefillsHpAndMp()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var room = Db.Data.Rooms.First(r => Travel.IsGuard(r));
            var guard = Db.Monster(Travel.RoomBoss(player, room));
            player.AddItem("health_potion", 1);
            player.Data.Hp = 5;
            player.Data.Mp = 0;
            var plain = new Battle(player, guard, new SystemRng());
            Assert.IsFalse(plain.Tutorial);
            var tutorial = new Battle(player, guard, new SystemRng()) { Tutorial = true };
            var events = tutorial.UseItem("health_potion");
            var heal = events.First(e => e.Kind == "heal");
            Assert.AreEqual(player.MaxHp - 5, heal.Hp, 0.001, "the potion gave back all the missing HP");
            Assert.AreEqual(player.MaxMp, heal.Mp, 0.001, "and all the MP");
            // Without the tutorial flag a potion is only a potion.
            var small = Player.CreateNew("Hero", "warrior");
            small.AddItem("health_potion", 1);
            small.Data.Hp = 5;
            var normal = new Battle(small, guard, new SystemRng()).UseItem("health_potion").First(e => e.Kind == "heal");
            Assert.Less(normal.Hp, small.MaxHp - 5, "a plain potion does not refill");
        }
    }
}
