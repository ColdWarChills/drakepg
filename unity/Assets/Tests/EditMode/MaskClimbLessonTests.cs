using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The first minutes (2026-12-20): a first climb opens gentle while its first floor is unlearned, the marks are kept,
    // and an old progress file loads with nothing learned (a climb 1 already won skips the gentle floor).
    public sealed class MaskClimbLessonTests
    {
        // Tests of one thing at a time turn the packs and the march in the dark off (Crowd.Off, MaskClimbCrowdTests.cs).
        [TearDown] public void CrowdAgain() => Crowd.On();

        static readonly int[] Starters = { Bow, Fire, Dead };

        static string TempFile() => Path.Combine(Path.GetTempPath(), "mask-climb-lessons-" + System.Guid.NewGuid().ToString("N") + ".json");

        static void With(string path, System.Action body)
        {
            try
            {
                ClimbStore.Use(path);
                body();
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void TheFirstClimbOpensGentleOnlyWhileItsFirstFloorIsUnlearned()
        {
            Crowd.Off();
            string path = TempFile();
            With(path, () =>
            {
                var setup = ClimbStore.Lessoned(ClimbStore.Progress.Setup(1, Starters));
                Assert.IsTrue(setup.Lessons);
                var c = new MaskClimb(9, setup);
                // Nothing waits for a click: one weak monster already walking.
                Assert.AreEqual(Phase.Fighting, c.State);
                Assert.AreEqual(1, c.Pack.Count);
                Assert.IsFalse(c.Pack[0].Rushing);
                Assert.Less(c.Pack[0].Full, 20);
                Assert.AreEqual(ClimbTwist.None, c.TwistOf(2));
                // Other climbs and depths are never gentle.
                Assert.IsFalse(ClimbStore.Lessoned(ClimbStore.Progress.Setup(2, Starters)).Lessons);
                Assert.IsFalse(ClimbStore.Lessoned(ClimbStore.Progress.Setup(1, Starters, 2)).Lessons);
                // The fight's cues show on climb 1 depth 1 only (also after a lost first climb), never on other climbs,
                // other depths or the old fixed climb.
                Assert.IsTrue(new MaskClimbScreen(new MaskClimb(9, ClimbStore.Progress.Setup(1, Starters))).FirstClimbCues);
                Assert.IsFalse(new MaskClimbScreen(new MaskClimb(9, ClimbStore.Progress.Setup(2, Starters))).FirstClimbCues);
                Assert.IsFalse(new MaskClimbScreen(new MaskClimb(9, ClimbStore.Progress.Setup(1, Starters, 2))).FirstClimbCues);
                Assert.IsFalse(new MaskClimbScreen(new MaskClimb(9)).FirstClimbCues);

                ClimbStore.Learn(ClimbLesson.FirstFloor);
                ClimbStore.Learn(ClimbLesson.Click);
                ClimbStore.SaveLearned();
                // Read again from the file: the marks stayed.
                ClimbStore.Use(path);
                Assert.IsTrue(ClimbStore.Learned(ClimbLesson.FirstFloor));
                Assert.IsTrue(ClimbStore.Learned(ClimbLesson.Click));
                Assert.IsFalse(ClimbStore.Learned(ClimbLesson.Defend));
                var again = ClimbStore.Lessoned(ClimbStore.Progress.Setup(1, Starters));
                Assert.IsFalse(again.Lessons);
                var today = new MaskClimb(9, again);
                Assert.AreEqual(Phase.Waiting, today.State);
                CollectionAssert.AreEqual(new[] { 1, 2, 1, 3 }, today.Pack.Select(e => e.Source).ToArray());

                // The test link clears them all, saved.
                ClimbStore.ForgetLessons();
                ClimbStore.Use(path);
                Assert.IsFalse(ClimbStore.Learned(ClimbLesson.Click));
                Assert.IsTrue(ClimbStore.Lessoned(ClimbStore.Progress.Setup(1, Starters)).Lessons);
            });
        }

        [Test]
        public void TheGentleFloorGoesOnWithNoInputAndTeachesOneWaveAtATime()
        {
            var c = new MaskClimb(3, new ClimbSetup { Lessons = true });
            // Twenty seconds without a click: the monster arrives and swings softly, the climb goes on.
            for (int i = 0; i < 2000; i++) c.Advance(.01f, false);
            Assert.AreEqual(Phase.Fighting, c.State);
            Assert.Less(c.Health, MaxHealth, "the monster reached the masks");
            Assert.Greater(c.Health, MaxHealth / 2);
            Assert.IsTrue(c.Worn.All(k => !c.Broken(k)), "no mask breaks while he stands still");
            Assert.AreEqual(1, c.Pack.Count, "the next wave waits until the one in front is all down");
            // Any one block kills the first monster; then two come.
            c.Pack[0].X = Front + 200;
            Assert.IsTrue(c.CastNow(Bow, 1));
            for (int i = 0; i < 100 && c.Wave == 1; i++) c.Advance(.01f, false);
            Assert.AreEqual(2, c.Wave);
            Assert.AreEqual(2, c.Pack.Count);
            Assert.IsTrue(c.Pack.All(e => !e.Rushing));
        }

        [Test]
        public void AnOldProgressFileLoadsWithNothingLearned()
        {
            string path = TempFile();
            File.WriteAllText(path, "{\"Progress\":{\"Open\":1,\"Owned\":[0,1,2],\"Wins\":[0,0,0],\"Best\":[0.0,0.0,0.0]}," +
                "\"Tier\":1,\"Worn\":[0,1,2],\"SeenKept\":true,\"Seen\":[0,1,2]}");
            With(path, () =>
            {
                foreach (ClimbLesson l in System.Enum.GetValues(typeof(ClimbLesson))) Assert.IsFalse(ClimbStore.Learned(l));
                Assert.IsTrue(ClimbStore.Lessoned(ClimbStore.LastSetup).Lessons);
            });
            // One that has won climb 1 keeps its cues but skips the gentle floor.
            string won = TempFile();
            File.WriteAllText(won, "{\"Progress\":{\"Open\":2,\"Owned\":[0,1,2,3],\"Wins\":[1,0,0],\"Best\":[300.0,0.0,0.0]}," +
                "\"Tier\":1,\"Worn\":[0,1,2],\"SeenKept\":true,\"Seen\":[0,1,2,3]}");
            With(won, () =>
            {
                Assert.IsFalse(ClimbStore.Learned(ClimbLesson.Click));
                Assert.IsFalse(ClimbStore.Lessoned(ClimbStore.LastSetup).Lessons);
            });
        }
    }
}
