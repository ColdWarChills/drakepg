using System.IO;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>What is won on the road lies in a file of its own and is there again the next day (Game/Screens/RoadStore.cs).</summary>
    public class ClimbRoadStoreTests
    {
        string file;

        [SetUp]
        public void Own()
        {
            file = Path.Combine(Path.GetTempPath(), "road-" + System.Guid.NewGuid().ToString("N") + ".json");
            RoadStore.Use(file);
        }

        [TearDown]
        public void Back()
        {
            RoadStore.Use(null);
            foreach (string f in new[] { file, file + ".new", file + ".unreadable", file + ".before" }) if (File.Exists(f)) File.Delete(f);
        }

        [Test]
        public void Paper_masks_and_won_fights_are_there_again()
        {
            RoadStore.Gains.Paper = 57;
            RoadStore.Gains.Won = 3;
            RoadStore.Gains.Best = .55;
            Assert.IsTrue(RoadStore.Gains.Give(MaskClimb.Stone));
            RoadStore.Save();
            RoadStore.Use(file);
            Assert.AreEqual(57 - RoadGains.PriceOf(0), RoadStore.Gains.Paper);
            Assert.AreEqual(.55, RoadStore.Gains.Best, 1e-6);
            Assert.AreEqual(1, RoadStore.Gains.StepsOf(MaskClimb.Stone));
            Assert.AreEqual(3, RoadStore.Gains.Next);
        }

        [Test]
        public void The_tree_the_team_and_the_weapons_are_there_again()
        {
            const int bow = 0, fire = 1, frost = 5, stone = 6, ram = 8;
            var g = RoadStore.Gains;
            g.Paper = 500;
            g.Home = 420;
            g.Fights = 7;
            Assert.IsTrue(g.Take(ram) && g.Take(frost) && g.Swap(ram, stone) && g.Buy(fire) && g.Eye());
            for (int i = 0; i < RoadGains.PickAt; i++) Assert.IsTrue(g.Give(bow));
            Assert.IsTrue(g.Pick(bow, 2));
            RoadStore.Save();
            RoadStore.Use(file);
            var now = RoadStore.Gains;
            Assert.AreNotSame(g, now);
            Assert.AreEqual((g.Paper, 420, 7), (now.Paper, now.Home, now.Fights));
            Assert.IsTrue(now.Owns(ram) && now.Owns(frost) && !now.Owns(3));
            CollectionAssert.AreEqual(g.Team, now.Team);
            CollectionAssert.AreEqual(g.Rest, now.Rest);
            foreach (var (was, @is) in new[] { (g.Arms, now.Arms), (g.Holds, now.Holds), (g.Picks, now.Picks), (g.News, now.News), (g.Eyed, now.Eyed), (g.Steps, now.Steps) }) CollectionAssert.AreEqual(was, @is);
            Assert.AreEqual(2, now.Picks[bow]);
            Assert.AreEqual(1, now.Eyed[ram]);
        }

        [Test]
        public void A_file_from_the_full_town_opens_in_the_simple_one()
        {
            // Two fields the town no longer has, and one it did not have yet.
            File.WriteAllText(file, "{\"Paper\":328,\"Fights\":10,\"Won\":4,\"Steps\":[1,1,0,0,0,0,1,0,1,0],\"Has\":[1,1,0,0,0,0,1,0,1,0],\"Arms\":[0,0,0,0,0,0,1,0,0,0],\"Holds\":[0,0,0,0,0,0,1,0,0,0]," +
                "\"Team\":[8,1,0],\"Rest\":[6,5,3],\"Home\":538,\"Gifts\":1,\"Shop\":[21,5,3]}");
            var g = RoadStore.Gains;
            Assert.AreEqual((328, 538, 4), (g.Paper, g.Home, g.Next));
            CollectionAssert.AreEqual(new[] { 8, 1, 0 }, g.Team);
            Assert.AreEqual((1, 1, 1, 1), (g.StepsOf(0), g.StepsOf(1), g.StepsOf(6), g.StepsOf(8)));
            Assert.IsTrue(g.Open && g.Offers);
            CollectionAssert.AreEqual(new[] { 5, 3, 10, 11, 12, 13 }, g.Away);
            CollectionAssert.AreEqual(new[] { 5, 3 }, g.Offered);
            CollectionAssert.AreEqual(new[] { 6, 5, 3, 10, 11, 12, 13 }, g.Rest);
        }

        [Test]
        public void A_file_nobody_can_read_is_kept_and_the_road_begins_anew()
        {
            File.WriteAllText(file, "{ not a file");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("could not read its progress file"));
            Assert.AreEqual(0, RoadStore.Gains.Paper);
            Assert.IsTrue(File.Exists(file + ".unreadable"));
        }

        [Test]
        public void A_file_somebody_else_holds_is_not_written_over_before_it_is_kept()
        {
            RoadStore.Gains.Paper = 57;
            RoadStore.Save();
            RoadStore.Use(file);
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("could not read its progress file"));
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None)) Assert.AreEqual(0, RoadStore.Gains.Paper);
            RoadStore.Gains.Paper = 5;
            RoadStore.Save();
            RoadStore.Use(file);
            Assert.AreEqual(5, RoadStore.Gains.Paper);
            RoadStore.Use(file + ".unreadable");
            Assert.AreEqual(57, RoadStore.Gains.Paper);
        }

        [Test]
        public void The_first_day_again_keeps_the_old_file_beside_it()
        {
            RoadStore.Gains.Paper = 57;
            RoadStore.Gains.Fights = 3;
            RoadStore.Save();
            RoadStore.Reset();
            RoadStore.Reset();
            Assert.AreEqual(0, RoadStore.Gains.Paper);
            RoadStore.Use(file + ".before");
            Assert.AreEqual(57, RoadStore.Gains.Paper);
        }

        [Test]
        public void A_file_of_fewer_masks_still_opens()
        {
            File.WriteAllText(file, "{\"Paper\":12,\"Steps\":[0,2]}");
            Assert.AreEqual(2, RoadStore.Gains.StepsOf(MaskClimb.Fire));
            Assert.AreEqual(0, RoadStore.Gains.StepsOf(MaskClimb.Stone));
            Assert.AreEqual(12, RoadStore.Gains.Paper);
            Assert.AreEqual(0, RoadStore.Gains.Won, "a file from before it was kept");
        }

        [Test]
        public void A_file_from_the_day_before_opens_with_its_giants_as_won_fights()
        {
            File.WriteAllText(file, "{\"Paper\":38,\"Fights\":3,\"Giants\":1,\"Far\":1.82,\"Steps\":[1,1,0,0,0,0,0,0,0,0]}");
            Assert.AreEqual(38, RoadStore.Gains.Paper);
            Assert.AreEqual(5, RoadStore.Gains.Next);
            RoadStore.Save();
            RoadStore.Use(file);
            Assert.AreEqual(5, RoadStore.Gains.Next, "once, not again with every opening");
        }
    }
}
