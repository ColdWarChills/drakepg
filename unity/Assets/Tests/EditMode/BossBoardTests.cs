using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>The Guild's Bosses page (BossBoard): every story boss from the start, level order, beaten as the open roads count it.</summary>
    public class BossBoardTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [Test]
        public void NewHeroSeesEveryBossUnbeatenInLevelOrder()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var rows = BossBoard.Rows(player);
            var bossRooms = Db.Data.Rooms.Where(r => r.Boss?.QuestId != null).Select(r => r.Id).OrderBy(id => id).ToList();
            CollectionAssert.AreEqual(bossRooms, rows.Select(r => r.RoomId).OrderBy(id => id).ToList(), "one row per story boss");
            Assert.IsFalse(rows.Any(r => Db.Room(r.RoomId).Boss.QuestId == null), "no gate guard");
            Assert.IsFalse(rows.Any(r => r.RoomId == "road_gate"), "the road's gate guard is not on the list");
            Assert.IsFalse(rows.Any(r => r.Beaten), "nothing beaten");
            for (int i = 1; i < rows.Count; i++) Assert.LessOrEqual(rows[i - 1].Monster.Level, rows[i].Monster.Level, "level order");
            Assert.IsTrue(rows.All(r => r.Land != "" && r.Room != ""), "every row names its land and room");
            var spire = BossBoard.Spire(player);
            Assert.AreEqual(0, spire.Best);
            Assert.AreEqual(Tower.LastFloor, spire.Last);
            Assert.IsFalse(spire.Done);
        }

        [Test]
        public void OneBossKilledIsBeatenAndOpensItsRoad()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var bog = Db.Data.Rooms.First(r => r.Boss?.QuestId == "mother_of_the_mire");
            // The kill without taking its quest, as in battle.
            Quests.RecordKill(player, Db.Monster(bog.Boss.MonsterId));
            var rows = BossBoard.Rows(player);
            CollectionAssert.AreEqual(new[] { "mother_of_the_mire" }, rows.Where(r => r.Beaten).Select(r => r.QuestId).ToArray());
            // Same source as the doors: a guarded exit of its room is open exactly when its row says beaten.
            foreach (var exit in bog.Exits.Where(e => e.Guarded)) Assert.IsTrue(Travel.ExitOpen(player, bog, exit));
            // A Heroic rematch never counts as the first kill.
            var fresh = Player.CreateNew("Hero", "warrior");
            Quests.RecordKill(fresh, Monsters.MakeHeroic(Db.Monster(bog.Boss.MonsterId)));
            Assert.IsFalse(BossBoard.Rows(fresh).Any(r => r.Beaten));
        }
    }
}
