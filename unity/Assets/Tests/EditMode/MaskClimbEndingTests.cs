using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The ending: the first win of climb 3, once, and the whole run's numbers it shows.
    public sealed class MaskClimbEndingTests
    {
        static MaskClimb Climb(int seed, int tier) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead },
                Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        static MaskClimb Won(int seed, int tier)
        {
            var c = Climb(seed, tier);
            for (int f = 1; f <= Last; f++)
            {
                if (c.State == Phase.Waiting) c.Play(0);
                for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
                {
                    foreach (var e in c.Pack) e.Hp = 0;
                    c.Advance(.05f, false);
                }
                if (f < Last) Assert.IsTrue(c.Choose(c.Worn[0]));
            }
            Assert.AreEqual(Phase.Won, c.State);
            return c;
        }

        static MaskClimb Lost(int seed, int tier)
        {
            var c = Climb(seed, tier);
            c.Play(0);
            c.Advance(80, false);
            Assert.AreEqual(Phase.Lost, c.State);
            return c;
        }

        [Test]
        public void TheFirstWinOfClimbThreeIsTheEnding()
        {
            var p = new ClimbProgress { Open = 3 };
            Assert.IsFalse(p.Ended);
            var r = p.Finish(Won(1, 3));
            Assert.IsTrue(r.Won);
            Assert.IsTrue(r.Ending);
            Assert.IsFalse(p.Ended, "won, not seen yet");
        }

        [Test]
        public void TheEndingIsOwedUntilItIsSeen()
        {
            var p = new ClimbProgress { Open = 3 };
            Assert.IsFalse(p.EndingOwed);
            Assert.IsTrue(p.Finish(Won(1, 3)).Ending);
            Assert.IsTrue(p.EndingOwed);
            Assert.IsTrue(p.Finish(Won(2, 3)).Ending, "won again before it was seen: still to come");
            Assert.IsTrue(p.EndingOwed);
            p.SawEnding();
            Assert.IsFalse(p.EndingOwed);
        }

        [Test]
        public void ALaterWinOfClimbThreeIsNotTheEndingAgain()
        {
            var p = new ClimbProgress { Open = 3 };
            p.Finish(Won(1, 3));
            p.SawEnding();
            var r = p.Finish(Won(2, 3));
            Assert.IsTrue(r.Won);
            Assert.IsFalse(r.Ending);
            Assert.IsTrue(p.Ended, "it stays ended");
            Assert.IsFalse(p.EndingOwed);
        }

        [Test]
        public void AWinSavedBeforeTheEndingWasSeenLoadsOwed()
        {
            var p = new ClimbProgress { Open = 3 };
            p.Finish(Won(1, 3));
            var back = JsonUtility.FromJson<ClimbProgress>(JsonUtility.ToJson(p));
            Assert.AreEqual(1, back.Wins[2]);
            Assert.IsFalse(back.Ended);
            Assert.IsTrue(back.EndingOwed);
            back.SawEnding();
            Assert.IsFalse(JsonUtility.FromJson<ClimbProgress>(JsonUtility.ToJson(back)).EndingOwed);
        }

        [Test]
        public void WithoutAWinOfClimbThreeNoEndingIsOwed()
        {
            Assert.IsFalse(new ClimbProgress().EndingOwed);
            var p = new ClimbProgress { Open = 3 };
            p.Finish(Won(1, 1));
            p.Finish(Won(1, 2));
            p.Finish(Lost(1, 3));
            Assert.IsFalse(p.EndingOwed);
            Assert.IsFalse(new ClimbProgress { Wins = null }.EndingOwed);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void AWinOfClimbOneOrTwoIsNeverTheEnding(int tier)
        {
            var p = new ClimbProgress { Open = 3 };
            var r = p.Finish(Won(1, tier));
            Assert.IsTrue(r.Won);
            Assert.IsFalse(r.Ending);
            Assert.IsFalse(p.Ended);
        }

        [Test]
        public void ALostClimbThreeIsNeverTheEnding()
        {
            var p = new ClimbProgress { Open = 3 };
            var r = p.Finish(Lost(1, 3));
            Assert.IsFalse(r.Won);
            Assert.IsFalse(r.Ending);
            Assert.IsFalse(p.Ended);
            Assert.IsTrue(p.Finish(Won(2, 3)).Ending, "the win after it is");
        }

        [Test]
        public void ProgressFromBeforeTheEndingLoadsNotEnded()
        {
            var p = JsonUtility.FromJson<ClimbProgress>("{\"Open\":3,\"Owned\":[0,1,2,3,4],\"Wins\":[2,1,0],\"Best\":[250.0,300.0,0.0],\"Ink\":40,\"Earned\":204}");
            Assert.IsFalse(p.Ended);
            Assert.AreEqual(204, p.Earned);
            Assert.AreEqual(3, p.Open);
        }

        [Test]
        public void TheEndingIsSavedWithTheProgress()
        {
            string path = Path.Combine(Path.GetTempPath(), "mask-climb-ending-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ClimbStore.Use(path);
                Assert.IsTrue(ClimbStore.Finish(Won(1, 3)).Ending);
                ClimbStore.Use(path);
                Assert.IsTrue(ClimbStore.Progress.EndingOwed, "closed before it was seen: owed in the file");
                ClimbStore.SawEnding();
                ClimbStore.Use(path);
                Assert.IsTrue(ClimbStore.Progress.Ended, "read back from the file");
                Assert.IsFalse(ClimbStore.Progress.EndingOwed);
                Assert.IsFalse(ClimbStore.Finish(Won(2, 3)).Ending);
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void TheTotalsAreTheThreeBestTimesTheInkAndTheMasks()
        {
            var p = new ClimbProgress { Best = new[] { 100f, 110f, 125f }, Ink = 5, Earned = 640 };
            p.Owned.Add(Thorn);
            var t = p.EndingTotals();
            CollectionAssert.AreEqual(p.Best, t.Best);
            Assert.AreEqual(335f, t.Time, .001f);
            Assert.AreEqual("5:35", ClimbTotals.Clock(t.Time));
            Assert.AreEqual(640, t.Ink, "all earned, not what is left");
            Assert.AreEqual(p.Owned.Count, t.Masks);
            Assert.AreEqual(4, t.Masks);
            Assert.AreEqual(Kinds, t.AllMasks);
        }

        [Test]
        public void AClimbNeverWonCountsNothingAndShowsADash()
        {
            var t = new ClimbProgress { Best = new[] { 100f, 0f, 125f } }.EndingTotals();
            Assert.AreEqual(225f, t.Time, .001f);
            Assert.AreEqual("1:40", ClimbTotals.Clock(t.Best[0]));
            Assert.AreEqual("-", ClimbTotals.Clock(t.Best[1]));
            Assert.AreEqual("2:05", ClimbTotals.Clock(t.Best[2]));
        }
    }
}
