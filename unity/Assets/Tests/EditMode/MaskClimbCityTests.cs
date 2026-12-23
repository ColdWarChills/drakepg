using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The city won back place by place (2026-12-23, ClimbTown.Order, ClimbProgress.Win): which dark places are open, what a won
    // fight for one gives, the houses' dots, masks changed between two fights, the tower, and his own save.
    public sealed class MaskClimbCityTests
    {
        [SetUp] public void New() => NewFight.On();
        [TearDown] public void Old() => NewFight.Off();

        static readonly int[] Three = { Bow, Fire, Dead };
        static MaskClimb Win(MaskClimb c) => MaskClimbEndingTests.WinIt(c);

        static MaskClimb Lose(MaskClimb c)
        {
            for (int i = 0; i < 4000 && c.State != Phase.Lost; i++)
            {
                c.StartNow();
                if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Pick(0); }
                c.Advance(1, false);
            }
            Assert.AreEqual(Phase.Lost, c.State);
            return c;
        }

        // The shape of his file of 2026-12-23: six masks, the mender, 190 ink, a run waiting before its third fight.
        static ClimbProgress His() => new ClimbProgress
        {
            Open = 3, Owned = new List<int> { 0, 1, 2, 3, 6, 4 }, Wins = new[] { 1, 1, 0 }, Ink = 190, Earned = 290, Hero = new[] { 0, 1, 0, 0 },
            Deep = new[] { 1, 1, 0 }, Plates = 2097160, Far = new[] { 4, 4, 0 }, Tried = 7, Cards = new List<int> { 21, 22, 8, 19 }
        };

        static ClimbKept HisRun() => new ClimbKept { Acts = 2, Levels = new[] { 1, 3, 1, 1, 1, 1, 1, 1, 1, 1 }, Ink = 290, FuseA = 0, FuseB = 1, Passed = new[] { 2, 107 }, Bigs = 5 };

        [Test]
        public void TheFirstThreeDarkPlacesAreOpen()
        {
            var p = new ClimbProgress();
            CollectionAssert.AreEqual(new[] { Thorn, Storm, Stone }, p.OpenPlaces());
            Assert.IsTrue(p.Win(Storm));
            CollectionAssert.AreEqual(new[] { Thorn, Stone, ClimbTown.Clock }, p.OpenPlaces());
            Assert.IsFalse(p.Win(Storm), "once");
            Assert.AreEqual(14, ClimbTown.Order.Count);
            Assert.AreEqual(14, ClimbTown.Order.Distinct().Count());
            Assert.IsFalse(ClimbTown.Order.Any(new ClimbProgress().Lit), "none of the first three houses");
            foreach (int i in ClimbTown.Order) p.Win(i);
            Assert.AreEqual(ClimbTown.Places, p.LitCount);
            CollectionAssert.AreEqual(new[] { ClimbTown.Tower }, p.OpenPlaces());
            Assert.IsTrue(p.TowerOpen);
            foreach (int i in ClimbTown.Order) Assert.IsNotEmpty(new ClimbProgress().WinWords(i), "place " + i);
        }

        [Test]
        public void HisSaveOpensClockFrostAndFang()
        {
            var p = His();
            CollectionAssert.AreEqual(new[] { ClimbTown.Clock, Frost, Fang }, p.OpenPlaces());
            Assert.AreEqual((7, 190, 1), (p.LitCount, p.Ink, p.NightDepth), "seven lit, nothing lost");
            Assert.AreEqual((1, 4), p.Dots(Thorn));
            Assert.AreEqual((1, 3), p.Dots(ClimbTown.Mender));
            // The run that waits: its third fight, with the first open place when none was kept.
            var waiting = p.Setup(3, Three);
            waiting.Kept = HisRun();
            var s = p.FightFor(-1, Three, waiting);
            Assert.AreEqual((ClimbTown.Clock, 3, 1), (s.Place, s.Tier, s.Depth));
            var c = new MaskClimb(4, s);
            Assert.AreEqual((2, 3, 1), (c.ActsDone, c.Levels[Fire], c.Levels[Bow]));
            Assert.AreEqual((-1, -1), c.Fused, "fused the old way, both still worn: no pair of today's");
            Assert.IsFalse(waiting.Kept.FusionOwed);
            waiting.Kept.Unfuse(waiting.Worn);
            Assert.IsTrue(waiting.Kept.FusionOwed, "so the city asks again");
            var r = p.Finish(Win(c));
            Assert.AreEqual((ClimbTown.Clock, -1, false), (r.Place, r.Mask, r.Ending), "a run's third boss is no ending and gives no mask");
            Assert.AreEqual(1, p.Hero[ClimbGrowth.Slow]);
            Assert.IsFalse(p.Owns(Frost));
            Assert.AreEqual(3, c.After().Kept.Acts);
            Assert.AreEqual(-1, c.After().Place, "the next place is picked in the city");
        }

        [Test]
        public void AWonFightFreesItsPlaceAndALostOneNothing()
        {
            var p = new ClimbProgress();
            var r = p.Finish(Win(new MaskClimb(1, p.FightFor(Thorn, Three))));
            Assert.AreEqual((Thorn, -1), (r.Place, r.Mask));
            Assert.IsTrue(p.Owns(Thorn) && p.Free(Thorn));
            r = p.Finish(Lose(new MaskClimb(2, p.FightFor(Stone, Three))));
            Assert.AreEqual(-1, r.Place);
            Assert.IsFalse(p.Lit(Stone));
            // A place that is not open gives way to the first that is.
            Assert.AreEqual(Storm, p.FightFor(ClimbTown.Bell, Three).Place);
            Assert.AreEqual(Storm, p.FightFor(Thorn, Three).Place);
            // A cheated win frees nothing (ClimbStore never finishes it), and an old climb alone still gives its boss's mask.
            Assert.IsTrue(p.Win(ClimbTown.Printer));
            Assert.IsTrue(p.PrintNow >= 0 && p.Win(ClimbTown.Fortune) && p.Setup(1, Three).Redeals == 1);
        }

        [Test]
        public void TheBellMakesFightsPayMore()
        {
            int Paid(bool bell)
            {
                var p = new ClimbProgress();
                if (bell) p.Win(ClimbTown.Bell);
                return Win(new MaskClimb(3, p.FightFor(Thorn, Three))).Pays(true, false);
            }
            Assert.Greater(Paid(true), Paid(false));
        }

        [Test]
        public void ADotCostsInkAndIsTheLevelTheMaskBeginsAt()
        {
            var p = new ClimbProgress { Ink = 2000 };
            Assert.AreEqual(0, p.DotPrice(Thorn), "dark");
            Assert.IsFalse(p.AddDot(Thorn));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(ClimbGrowth.DotPrice[i], p.DotPrice(Fire));
                Assert.AreEqual(ClimbBook.LevelWords[Fire, i + 1], p.DotWords(Fire));
                Assert.IsTrue(p.AddDot(Fire));
                Assert.AreEqual(2 + i, new MaskClimb(1, p.FightFor(Thorn, Three)).Levels[Fire]);
            }
            Assert.AreEqual((0, "", 2000 - ClimbGrowth.DotPrice.Sum()), (p.DotPrice(Fire), p.DotWords(Fire), p.Ink));
            Assert.IsFalse(p.AddDot(Fire));
            p.Win(ClimbTown.Clock);
            Assert.AreEqual((1, 3), p.Dots(ClimbTown.Clock));
            Assert.IsTrue(p.AddDot(ClimbTown.Clock) && p.AddDot(ClimbTown.Clock) && !p.AddDot(ClimbTown.Clock));
            Assert.AreEqual(3, p.Hero[ClimbGrowth.Slow]);
            p.Win(ClimbTown.Bell);
            Assert.AreEqual((0, 0), p.Dots(ClimbTown.Bell));
            Assert.AreEqual(0, p.DotPrice(ClimbTown.Bell));
        }

        // A run past its first fight, Fire at level 3.
        static ClimbKept Begun() => new ClimbKept { Acts = 1, Levels = new[] { 1, 3, 1, 1, 1, 1, 1, 1, 1, 1 } };

        [Test]
        public void AMaskChangedBetweenTwoFightsTakesTheRunsLevel()
        {
            var kept = Begun();
            var worn = (int[])Three.Clone();
            Assert.IsTrue(kept.Trade(worn, 1, Thorn));
            CollectionAssert.AreEqual(new[] { Bow, Thorn, Dead }, worn);
            Assert.AreEqual((3, 1), (kept.Levels[Thorn], kept.Levels[Fire]));
            // Another in the same place, and back: nothing lost, nothing gained.
            Assert.IsTrue(kept.Trade(worn, 1, Storm));
            Assert.AreEqual((1, 3), (kept.Levels[Thorn], kept.Levels[Storm]));
            Assert.IsTrue(kept.Trade(worn, 1, Fire));
            CollectionAssert.AreEqual(Three, worn);
            CollectionAssert.AreEqual(Begun().Levels, kept.Levels);
            // Two worn ones trade places only.
            Assert.IsTrue(kept.Trade(worn, 0, Dead));
            CollectionAssert.AreEqual(new[] { Dead, Fire, Bow }, worn);
            CollectionAssert.AreEqual(Begun().Levels, kept.Levels);
            // A house further than the run is what counts.
            var p = His();
            p.Mastery[Stone] = 3;
            Assert.IsTrue(kept.Trade(worn, 0, Stone));
            var s = p.Setup(3, worn);
            s.Kept = kept;
            Assert.AreEqual(4, new MaskClimb(1, p.FightFor(Frost, worn, s)).Levels[Stone]);
        }

        [Test]
        public void TwoMasksPutTogetherLeaveAPlaceForAThird([Values(true, false)] bool fireFirst)
        {
            var kept = Begun();
            kept.Acts = 2;
            var worn = (int[])Three.Clone();
            int host = fireFirst ? Fire : Bow, guest = fireFirst ? Bow : Fire;
            Assert.IsTrue(kept.FusionOwed);
            Assert.IsFalse(kept.Fuse(worn, host, host, Thorn), "not with itself");
            Assert.IsFalse(kept.Fuse(worn, host, guest, Dead), "the third is one not worn");
            Assert.IsFalse(kept.Fuse(worn, host, Storm, Thorn), "two he wears");
            CollectionAssert.AreEqual(Three, worn);
            Assert.IsTrue(kept.Fuse(worn, host, guest, Thorn));
            Assert.IsFalse(kept.FusionOwed || kept.Fuse(worn, Dead, Thorn, Storm), "once a run");
            CollectionAssert.AreEqual(fireFirst ? new[] { Thorn, Fire, Dead } : new[] { Bow, Thorn, Dead }, worn);
            Assert.AreEqual((host, guest), (kept.FuseA, kept.FuseB));
            // The better level for the two and the other one for the new mask, whichever was pressed first.
            Assert.AreEqual((3, 3, 1), (kept.Levels[Fire], kept.Levels[Bow], kept.Levels[Thorn]));
            // The two stay together: neither can be changed, the others can.
            Assert.IsTrue(kept.Tied(host) && kept.Tied(guest) && !kept.Tied(Thorn));
            Assert.IsFalse(kept.Trade(worn, System.Array.IndexOf(worn, host), Storm));
            Assert.IsFalse(kept.Trade(worn, System.Array.IndexOf(worn, Dead), guest));
            Assert.IsTrue(kept.Trade(worn, System.Array.IndexOf(worn, Dead), Storm));
            Assert.IsTrue(kept.Trade(worn, System.Array.IndexOf(worn, host), Storm), "places on the square may be changed");
            Assert.AreEqual((host, guest), (kept.FuseA, kept.FuseB));
        }

        [Test]
        public void TheTowerFallsAndNightTakesThePlacesButNotTheDots()
        {
            var p = new ClimbProgress { Ink = 500 };
            foreach (int i in ClimbTown.Order) Assert.IsTrue(p.Win(i));
            Assert.IsTrue(p.AddDot(Thorn));
            var gets = p.Setup(2, Three);
            gets.Kept = Begun();
            gets = p.FightFor(ClimbTown.Tower, Three, gets);
            Assert.AreEqual((ClimbTown.Tower, 3, 2, 2), (gets.Place, gets.Tier, gets.Depth, gets.Kept.Acts), "a run that gets there: a depth deeper");
            Assert.AreEqual(3, gets.Kept.Levels[Fire], "with all it has");
            var s = p.FightFor(ClimbTown.Tower, Three);
            Assert.AreEqual((ClimbTown.Tower, 3, 1, 2), (s.Place, s.Tier, s.Depth, s.Kept.Acts), "one that begins there has no levels yet");
            var c = Win(new MaskClimb(1, s));
            var r = p.Finish(c);
            Assert.AreEqual((ClimbTown.Tower, true), (r.Place, r.Ending));
            Assert.IsFalse(c.DealSpoils(), "the run is over");
            Assert.AreEqual((1, 2), (p.Nights, p.NightDepth));
            Assert.IsTrue(p.Owns(Thorn) && !p.Free(Thorn) && p.Free(Fire));
            CollectionAssert.AreEqual(new[] { Thorn, Storm, Stone }, p.OpenPlaces());
            Assert.AreEqual((2, 4), p.Dots(Thorn));
            Assert.AreEqual(2, p.FightFor(Thorn, Three).Depth, "deeper than the night before");
            p.SawEnding();
            Assert.AreEqual(Thorn, p.Finish(Win(new MaskClimb(2, p.FightFor(Thorn, Three)))).Place);
            Assert.IsTrue(p.Free(Thorn));
            Assert.AreEqual((2, 1), (p.Dots(Thorn).Lit, p.Owned.Count(k => k == Thorn)), "won back, not won twice");
            foreach (int i in ClimbTown.Order) p.Win(i);
            Assert.IsFalse(p.Finish(Win(new MaskClimb(3, p.FightFor(ClimbTown.Tower, Three)))).Ending, "the ending once");
            Assert.AreEqual(3, p.NightDepth);
        }

        [Test]
        public void HisFileLoadsWithNothingLostAndRemembersThePlace()
        {
            string path = Path.Combine(Path.GetTempPath(), "mask-climb-city-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(path, "{\"Progress\":{\"Open\":3,\"Owned\":[0,1,2,3,6,4],\"Wins\":[1,1,0],\"Ink\":190,\"Earned\":290,\"Hero\":[0,1,0,0],\"Deep\":[1,1,0],"
                    + "\"Town\":[],\"Far\":[4,4,0]},\"Tier\":1,\"Worn\":[0,1,2],\"SeenKept\":true,\"Seen\":[0,1,2,3,6],\"Run\":{\"On\":true,\"Tier\":3,\"Depth\":1,\"Worn\":[0,1,2],"
                    + "\"Kept\":{\"Acts\":2,\"Levels\":[1,3,1,1,1,1,1,1,1,1],\"FuseA\":0,\"FuseB\":1}}}");
                ClimbStore.Use(path);
                Assert.AreEqual((190, 6), (ClimbStore.Progress.Ink, ClimbStore.Progress.Owned.Count));
                Assert.IsTrue(ClimbStore.IsNew(Storm), "the one mask the city has not shown");
                Assert.IsFalse(ClimbStore.IsNew(ClimbTown.Mender));
                Assert.AreEqual((3, ClimbTown.Clock), (ClimbStore.RunSetup.Tier, ClimbStore.RunSetup.Place));
                Assert.AreEqual(Fang, ClimbStore.FightFor(Fang).Place);
                // Ranger and Fire were fused the old way, both still worn: the city asks for it once more, the new way.
                Assert.IsTrue(ClimbStore.FusionOwed);
                Assert.AreEqual((-1, -1), ClimbStore.Fused);
                CollectionAssert.AreEqual(Three, ClimbStore.Worn);
                Assert.IsFalse(ClimbStore.Fuse(Fire, Dead, Frost), "a mask he does not have");
                Assert.IsTrue(ClimbStore.Fuse(Fire, Dead, Thorn));
                Assert.IsFalse(ClimbStore.Wear(1, Storm), "the fused one stays");
                Assert.IsTrue(ClimbStore.Wear(0, Storm));
                ClimbStore.Use(path);
                Assert.AreEqual(Fang, ClimbStore.RunSetup.Place, "kept in the file");
                CollectionAssert.AreEqual(new[] { Storm, Fire, Thorn }, ClimbStore.Worn);
                Assert.AreEqual((Fire, Dead), ClimbStore.Fused);
                Assert.IsFalse(ClimbStore.FusionOwed);
                Assert.AreEqual((3, 3, 1), (ClimbStore.RunSetup.Kept.Levels[Fire], ClimbStore.RunSetup.Kept.Levels[Dead], ClimbStore.RunSetup.Kept.Levels[Thorn]));
                // The run given up: the masks are his own three again, none lost.
                ClimbStore.DropRun();
                Assert.AreEqual((-1, -1), ClimbStore.Fused);
                Assert.AreEqual((190, 6), (ClimbStore.Progress.Ink, ClimbStore.Progress.Owned.Count));
            }
            finally
            {
                ClimbStore.Use(null);
                File.Delete(path);
            }
        }
    }
}
