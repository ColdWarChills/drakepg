using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Toad's trick (Rules/RoadToad.cs, his "build the toad", 2026-12-25): it swallows the small ones beside it and swells, three joined burst it over
    /// the crowd, too late it spits them at the three, felled by less it lets them out alive.</summary>
    public class ClimbRoadToadTests
    {
        const int Bow = 0, Fire = 1, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;
        static readonly int Gulps = RoadKits.Foes[RoadKits.Toad].Gulps;

        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) f.Step(Tick); }

        static RoadFight Against(int[] team, int level, params (int kind, int many)[] who)
        {
            var steps = new int[MaskClimb.Kinds];
            for (int i = 0; i < steps.Length; i++) steps[i] = level - 1;
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Waves = new[] { who } }, 3, steps) { Safe = true };
            foreach (var h in f.Heroes) h.Cool = 999;
            Run(f, .3);
            return f;
        }

        static RoadUnit Toad(RoadFight f) => f.Foes.First(u => u.Kind == RoadKits.Toad);

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }

        /// <summary>On until it is full (or ten seconds are over).</summary>
        static RoadUnit Fill(RoadFight f)
        {
            var t = Toad(f);
            for (int i = 0; i < 600 && !t.Crammed; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Crammed, "it is full after a while");
            return t;
        }

        static int Use(RoadFight f, int seat, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat, Round = size == RoadFight.Round });
            Quiet(f);
            return f.Play(id);
        }

        [Test]
        public void ItSwallowsTheSmallOnesAndNothingReachesThemThere()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            int all = f.Foes.Count;
            var t = Fill(f);
            Assert.AreEqual(Gulps, t.Belly);
            Assert.AreEqual(all - Gulps, f.Foes.Count, "whoever is in its belly is not on the road");
            Assert.AreEqual(0, f.Fell, "nobody fell of it");
            Assert.Greater(t.X - t.Wide - (f.Front.X + f.Front.Wide), 250, "it is full before it stands before them");
        }

        [Test]
        public void ItStandsThereFullForAWhileBeforeItDrawsBack()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            double full = f.Time;
            for (int i = 0; i < 900 && !t.Big; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Big);
            Assert.GreaterOrEqual(f.Time - full, .95, "there is time for three joined");
        }

        [Test]
        public void ThreeJoinedOfEachBurstItOverTheCrowd([Values(Bow, Fire, Frost, Ram)] int kind)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            // Near enough for Ram as well.
            for (int i = 0; i < 300 && t.X - f.Front.X > 420; i++) { Quiet(f); f.Step(Tick); }
            int seat = f.Heroes.FindIndex(h => h.Kind == kind), fell = f.Fell;
            var aim = f.Row;
            Assert.IsTrue(t.Crammed && !t.Down);
            Use(f, seat, 3);
            Run(f, 1.2);
            Assert.AreEqual(1, f.Bursts, "it bursts");
            Assert.IsTrue(t.Down, "with six in it that is its end");
            Assert.GreaterOrEqual(f.Fell - fell, Gulps + 1, "whoever was in it is gone with it");
        }

        [Test]
        public void OneAndTwoDoNotBurstIt()
        {
            for (int size = 1; size <= 2; size++)
            {
                var f = Against(new[] { Stone, Fire, Bow }, 4, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
                var t = Fill(f);
                Use(f, 2, size);
                Run(f, .6);
                Assert.AreEqual(0, f.Bursts);
                Assert.IsFalse(t.Down);
            }
        }

        [Test]
        public void TooLateItSpitsThemAtTheThree()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            int spat = 0;
            for (int i = 0; i < 900 && spat == 0; i++) { Quiet(f); f.Events.Clear(); f.Step(Tick); spat = f.Events.Count(e => e.Cue == RoadCue.Spat); }
            Assert.AreEqual(Gulps, spat);
            Assert.AreEqual(0, t.Belly);
            f.Step(Tick);
            Assert.AreEqual(0, f.Foes.Count(u => u.Eaten != null));
            Assert.GreaterOrEqual(f.Foes.Count(u => !u.Down && u.Of.Small && u.X - f.Front.X < 220), Gulps, "they are right before them");
        }

        [Test]
        public void AWallThatHoldsTheBlowFellsWhatItSpits()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            for (int i = 0; i < 900 && !(t.Big && t.Wind - t.T < .3); i++) { Quiet(f); f.Step(Tick); }
            int fell = f.Fell;
            Use(f, 0, 1);
            Run(f, .5);
            Assert.GreaterOrEqual(f.Fell - fell, Gulps);
            Assert.AreEqual(0, t.Belly);
        }

        [Test]
        public void FelledByLessItLetsThemOutAlive()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            int small = f.Foes.Count(u => !u.Down && u.Of.Small);
            t.Hp = 1;
            Use(f, 2, 1);
            for (int i = 0; i < 120 && !t.Down; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Down);
            Assert.AreEqual(0, f.Bursts);
            f.Step(Tick);
            Assert.AreEqual(small + Gulps, f.Foes.Count(u => !u.Down && u.Of.Small));
        }

        [Test]
        public void ThePreviewKnowsWhomItTakesAlong()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, (RoadKits.Tadpole, 14), (RoadKits.Toad, 1));
            var t = Fill(f);
            Run(f, .5);
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = 2 });
            var ids = f.Aim(9500);
            Assert.IsTrue(ids.Contains(t.Id), "three of Ranger's go for the full one");
            int near = f.Foes.Count(u => !u.Down && u != t && System.Math.Abs(u.X - t.X) < RoadFight.Bang(Gulps));
            Assert.GreaterOrEqual(ids.Count, 1 + near);
        }

        [Test]
        public void AFightWithToadsEndsWhateverHappensToThem()
        {
            // Nobody may be left in a belly: every fight with Toads in it can be won, and all have fallen then.
            for (int seed = 1; seed <= 3; seed++)
            {
                var steps = Enumerable.Repeat(8, MaskClimb.Kinds).ToArray();
                var f = new RoadFight(null, RoadKits.Road[6], seed, steps) { Safe = true };
                for (int i = 0; i < 60 * 150 && !f.Won; i++)
                {
                    f.Step(Tick);
                    f.Events.Clear();
                    if (i % 50 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 50 * 7 % f.Row.Count].Id);
                }
                Assert.IsTrue(f.Won, "seed " + seed);
                Assert.IsTrue(f.Foes.TrueForAll(u => u.Down && u.Eaten == null && !u.Swollen));
                Assert.AreEqual(f.Many, f.Fell);
            }
        }
    }
}
