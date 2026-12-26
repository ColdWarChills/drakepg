using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Mammoth's trick (Rules/RoadSneeze.cs, 2026-12-26) and the mountain in snow, the first fight behind the tenth: it breathes in while its ring closes; turned on gold, by three
    /// joined or by a wall in the last moment it sneezes its own away; part of its wave walks in its lee.</summary>
    public class ClimbRoadSneezeTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, List<RoadEvent> heard = null)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                Quiet(f);
                f.Step(Tick);
                heard?.AddRange(f.Events);
                f.Events.Clear();
            }
        }
        static int Use(RoadFight f, int seat, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat });
            Quiet(f);
            return f.Play(id);
        }

        static RoadFight Against(int[] team, int small = 20, int big = 1, bool safe = true, int level = 9)
        {
            var steps = Enumerable.Repeat(level - 1, RoadKits.Kinds).ToArray();
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Waves = new[] { new[] { (RoadKits.Penguin, small), (RoadKits.Mammoth, big) } } }, 3, steps) { Safe = safe };
            Run(f, .3);
            return f;
        }

        static RoadUnit Mammoth(RoadFight f) => f.Foes.First(u => u.Of.Sneezes);
        static double Line(RoadFight f) => f.Front.X + f.Front.Wide;

        /// <summary>Until its ring has so much left.</summary>
        static RoadUnit Rears(RoadFight f, double left)
        {
            var m = Mammoth(f);
            for (int i = 0; i < 1500 && !(m.Big && !m.Struck && m.Wind - m.T <= left); i++) { Quiet(f); f.Step(Tick); f.Events.Clear(); }
            Assert.IsTrue(m.Big && !m.Struck, "it breathes in");
            return m;
        }

        static List<RoadUnit> Behind(RoadFight f, RoadUnit m) => f.Foes.Where(u => u.Of.Small && !u.Down && u.X > m.X && u.X < m.X + m.Wide + 600).ToList();

        [Test]
        public void OnGoldItSneezesItsOwnAway()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Rears(f, .45);
            var before = f.Foes.Where(u => u.Of.Small && !u.Down && u.X < m.X - 60).ToList();
            Assert.GreaterOrEqual(before.Count, 5, "some stand before it");
            Assert.GreaterOrEqual(Behind(f, m).Count, 12, "its gang stands behind it");
            Use(f, 2, 1);
            // (The arrow has a way to go: until it is there the blow is held back.)
            for (int i = 0; i < 60 && f.Broken == 0; i++) Run(f, Tick);
            Assert.AreEqual(1, f.Broken);
            Assert.Greater(m.Wrong, 0, "its head is knocked round");
            var own = Behind(f, m);
            var heard = new List<RoadEvent>();
            Run(f, .6, heard);
            Assert.AreEqual(1, f.Blunders);
            Assert.IsTrue(own.TrueForAll(u => u.Down), "all behind it are blown away");
            Assert.GreaterOrEqual(heard.Count(e => e.Cue == RoadCue.Swept), own.Count);
            Assert.IsTrue(before.Exists(u => !u.Down), "not those before it");
            Assert.AreEqual(0, f.Smashes, "and not the three");
            Run(f, 1);
            Assert.IsTrue(!m.Down && m.Wrong == 0, "it looks ahead again");
        }

        [Test]
        public void EarlierOneArrowOnlyLetsTheAirOut()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Rears(f, 1.2);
            Use(f, 2, 1);
            Run(f, 2);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(0, f.Blunders);
            Assert.AreEqual(0, f.Smashes);
            Assert.AreEqual(0, m.Wrong);
        }

        [Test]
        public void ThreeJoinedAlwaysTurnIt([Values(Bow, Ram, Frost)] int kind)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow });
            Rears(f, 1.2);
            Use(f, f.Heroes.FindIndex(h => h.Kind == kind), 3);
            Run(f, kind == Frost ? 5 : 2.2);
            // (Ram does not reach it where it stands: nobody touches its ring, and it sneezes.)
            if (kind == Ram && f.Broken == 0) { Assert.AreEqual(1, f.Smashes); return; }
            Assert.AreEqual(1, f.Blunders);
            Assert.AreEqual(0, f.Smashes);
        }

        [Test]
        public void TooLateItSneezesTheThreeOver()
        {
            var f = Against(new[] { Stone, Fire, Bow }, small: 0, safe: false);
            var m = Rears(f, .3);
            var had = f.Heroes.Select(h => h.Hp).ToArray();
            Run(f, .6);
            Assert.AreEqual(1, f.Smashes);
            Assert.AreEqual(0, f.Blunders);
            for (int i = 0; i < 3; i++) Assert.AreEqual(had[i] - m.Heavy, f.Heroes[i].Hp, 1e-6);
        }

        [Test]
        public void AWallInTimeSendsTheSneezeBack([Values(1, 2, 3)] int size)
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Rears(f, .25);
            var own = f.Foes.Where(u => u.Of.Small && !u.Down && u.X < m.X + 600).ToList();
            Assert.IsTrue(own.Exists(u => u.X < m.X - 60) && own.Exists(u => u.X > m.X));
            Use(f, 0, size);
            var heard = new List<RoadEvent>();
            Run(f, .3, heard);
            var back = heard.Single(e => e.Cue == RoadCue.Blown);
            Assert.AreEqual((m.Id, 0), (back.Who, back.By));
            Assert.GreaterOrEqual(back.Size, 12);
            Assert.AreEqual(1, f.Blunders);
            Assert.AreEqual(1, f.Sent, "and it flies back itself");
            Assert.AreEqual(1, f.Walled);
            Assert.IsTrue(own.TrueForAll(u => u.Down), "those before it too");
        }

        [Test]
        public void AWallThatWasUpTooEarlyOnlyHoldsIt()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Rears(f, .3);
            // (Of the first heavy blow of a fight any wall is in time.)
            Run(f, .6);
            Assert.AreEqual(1, f.Smashes);
            Rears(f, 1.4);
            Use(f, 0, 1);
            var heard = new List<RoadEvent>();
            Run(f, 1.8, heard);
            Assert.AreEqual(2, f.Smashes);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(0, f.Blunders);
            Assert.IsFalse(heard.Exists(e => e.Cue == RoadCue.Blown));
            Assert.IsFalse(m.Down);
        }

        [Test]
        public void ItsGangWalksInItsLeeUntilItFalls()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Mammoth(f);
            var gang = f.Foes.Where(u => u.Herd == m).ToList();
            Assert.AreEqual(m.Of.Gang, gang.Count);
            for (int i = 0; i < 600; i++)
            {
                Quiet(f);
                f.Step(Tick);
                f.Events.Clear();
                foreach (var u in gang) Assert.Greater(u.X, m.X, "nobody walks past it");
            }
            Assert.Less(m.X - m.Wide - Line(f), 240, "it stands before the three");
            Assert.IsTrue(gang.TrueForAll(u => u.X < m.X + m.Wide + 200), "and they stand behind it");
            m.Hp = 0;
            m.Down = true;
            Run(f, 2.5);
            Assert.IsTrue(gang.TrueForAll(u => u.Herd == null));
            Assert.Less(gang.Max(u => u.X - u.Wide) - Line(f), 16 + 25 * 20, "without it they run up to the others");
            Assert.Less(gang.Min(u => u.X), m.X - 60);
        }

        [Test]
        public void NobodyInItsLeeBitesIntoTheEmptyAir()
        {
            // (Only its gang: nobody stands before them who would keep them from it.)
            var f = Against(new[] { Stone, Fire, Bow }, small: 12);
            var gang = f.Foes.Where(u => u.Herd != null).ToList();
            Assert.AreEqual(12, gang.Count);
            for (int i = 0; i < 900; i++)
            {
                Quiet(f);
                f.Step(Tick);
                f.Events.Clear();
                foreach (var u in gang) if (u.Doing == RoadAct.Blow) Assert.Less(u.X - u.Wide - Line(f), u.Of.Reach + 6 * 25 + 1, "it bites only what it reaches");
            }
        }

        [Test]
        public void WhoeverIsDraggedBeforeItGoesForHimself()
        {
            var f = Against(new[] { Stone, Fire, Bow }, small: 12);
            var m = Mammoth(f);
            Rears(f, 1.2);
            var u = f.Foes.First(o => o.Herd == m);
            u.X = m.X - m.Wide - 60;
            Run(f, .1);
            Assert.IsNull(u.Herd, "it holds him no more");
            Assert.AreEqual(11, f.Foes.Count(o => o.Herd == m), "the others stay in its lee");
            Run(f, 2);
            Assert.IsTrue(u.Down || u.X - u.Wide - Line(f) < u.Of.Reach + 6 * 25 + 1, "he runs up to the three");
        }

        [Test]
        public void TwoOfThemShareTheWaveAndTakeTurns()
        {
            var f = Against(new[] { Stone, Fire, Bow }, small: 30, big: 2);
            var two = f.Foes.Where(u => u.Of.Sneezes).ToList();
            CollectionAssert.AreEqual(new[] { 12, 12 }, two.Select(m => f.Foes.Count(u => u.Herd == m)));
            var rang = new List<int>();
            for (int i = 0; i < 1500; i++)
            {
                Quiet(f);
                f.Step(Tick);
                rang.AddRange(f.Events.Where(e => e.Cue == RoadCue.Rear).Select(e => e.Who));
                f.Events.Clear();
                Assert.IsTrue(two.Count(m => m.Big && !m.Struck) < 2, "one ring at a time");
            }
            Assert.GreaterOrEqual(rang.Count, 4);
            CollectionAssert.AreEquivalent(two.Select(m => m.Id), rang.Take(2));
            Assert.Greater(System.Math.Abs(two[0].X - two[1].X), 190, "they do not stand in each other");
        }

        [Test]
        public void ThePreviewKnowsWhomItWouldBlowAway()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var m = Rears(f, .4);
            var behind = Behind(f, m).Select(u => u.Id).ToList();
            f.Row.Clear();
            f.Row.Add(new RoadBlock { Id = 9500, Seat = 2 });
            var hit = f.Aim(9500);
            Assert.IsTrue(hit.Contains(m.Id));
            CollectionAssert.IsSubsetOf(behind, hit.ToList());
        }

        // --- The mountain ---

        [Test]
        public void TheMountainStandsBehindTheTen()
        {
            Assert.AreEqual(10, RoadKits.Road.Length, "the climb is the same ten");
            var stop = RoadKits.Beyond.Single();
            Assert.AreEqual((2, RoadKits.Mammoth, 10), (stop.Place, stop.Face, stop.Level));
            Assert.AreSame(stop, RoadKits.At(10));
            for (int i = 0; i < 10; i++) Assert.AreSame(RoadKits.Road[i], RoadKits.At(i));
            foreach (var s in RoadKits.Road) Assert.Less(s.Place, 2);
        }

        [Test]
        public void HisOwnClimbNeverGoesThere()
        {
            var g = new RoadGains { Won = 10 };
            g.Mend();
            Assert.AreEqual((9, true, 0), (g.Next, g.Top, g.Beyond));
            Assert.AreSame(RoadKits.Road[9], g.Stop(10));
            var f = new RoadFight(null, RoadKits.Road[9], 3) { Paper = 5 };
            g.Bank(f, 9);
            Assert.AreEqual(10, g.Won);
        }

        [Test]
        public void WhereAllIsOpenItIsNextAndNoStepOfTheClimb()
        {
            var g = new RoadGains { Won = 10, Beyond = 1 };
            g.Mend();
            Assert.AreEqual((10, false, 1), (g.Next, g.Top, g.Beyond));
            Assert.AreSame(RoadKits.Beyond[0], g.Stop(10));
            Assert.AreSame(RoadKits.Road[3], g.Stop(3));
            Assert.IsTrue(g.Ends(9) && !g.Ends(10) && !g.Ends(4), "the tenth is still the end of the climb");
            int fights = g.Fights;
            var f = new RoadFight(null, g.Stop(10), 3, Enumerable.Repeat(60, RoadKits.Kinds).ToArray()) { Safe = true };
            Won(f);
            g.Bank(f, 10);
            Assert.AreEqual((10, 10, fights + 1, f.Paper), (g.Won, g.Next, g.Fights, g.Paper));
            // The climb can be begun again from there, as from its end.
            Assert.IsTrue(g.Again());
            Assert.AreEqual((0, 1, 0), (g.Won, g.Climb, g.Next));
        }

        static void Won(RoadFight f)
        {
            for (int i = 0; i < 60 * 150 && !f.Won && !f.Lost; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (i % 24 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
            }
            Assert.IsTrue(f.Won, "it comes to its end");
        }

        [Test]
        public void EverybodyInItComesAndFalls([Values(1, 2, 3)] int seed)
        {
            var f = new RoadFight(null, RoadKits.Beyond[0], seed, Enumerable.Repeat(9, RoadKits.Kinds).ToArray()) { Safe = true };
            Won(f);
            Assert.AreEqual(f.Many, f.Fell);
            Assert.AreEqual(RoadKits.Pays(RoadKits.Beyond[0]), f.Paper, 1);
        }
    }
}
