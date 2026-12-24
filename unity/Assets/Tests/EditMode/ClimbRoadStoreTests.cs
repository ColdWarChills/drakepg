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
