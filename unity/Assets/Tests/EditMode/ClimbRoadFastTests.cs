using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The two fast fights (RoadStop.Fast, the designer's "do some fast paced", 2026-12-25), what the ten fights pay, and the first five as they were.</summary>
    public class ClimbRoadFastTests
    {
        const double Tick = 1 / 60.0;
        static readonly int[] Fast = { 5, 8 };

        static RoadStop Like(RoadStop of, bool fast, params (int kind, int many)[][] waves) =>
            new RoadStop { Fast = fast, Strong = of.Strong, Crowd = of.Crowd, Calm = of.Calm, Waves = waves.Length > 0 ? waves : of.Waves };

        /// <summary>How many have come after so many seconds, if whoever comes near falls at once (the giant stands).</summary>
        static int Come(RoadStop stop, double seconds)
        {
            var f = new RoadFight(null, stop, 3) { Safe = true };
            for (int i = 0; i < seconds * 60; i++)
            {
                f.Step(Tick);
                foreach (var m in f.Foes) if (!m.Of.Boss && m.X < f.Front.X + 600) m.Down = true;
                f.Events.Clear();
            }
            return f.Foes.Count;
        }

        [Test]
        public void OnlyTheSixthAndTheNinthAreFastInEveryClimb()
        {
            for (int climb = 0; climb < 5; climb++)
                for (int i = 0; i < 10; i++) Assert.AreEqual(Fast.Contains(i), RoadClimbs.Stop(i, climb).Fast, "climb " + (climb + 1) + ", fight " + (i + 1));
        }

        [Test]
        public void ManyMoreComeInTheSameTime([Values(5, 8)] int fight)
        {
            const double Time = 15;
            int come = Come(RoadKits.Road[fight], Time);
            Assert.Greater(come, 1.5 * Come(RoadKits.Road[4], Time), "than in the fifth");
            Assert.Greater(come, 1.25 * Come(Like(RoadKits.Road[fight], false), Time), "than if the same fight were not fast");
        }

        [Test]
        public void TheBlocksComeTwiceAsFast()
        {
            // A hand that never lets the row get full; nobody big there, for whom a block would come sooner.
            int Dealt(bool fast)
            {
                var f = new RoadFight(null, Like(RoadKits.Road[5], fast, new[] { (RoadKits.Tadpole, 20) }), 3) { Safe = true };
                int dealt = 0;
                for (int i = 0; i < 11 * 60; i++)
                {
                    foreach (var m in f.Foes) m.Hp = m.MaxHp = 1e7;
                    f.Step(Tick);
                    dealt += f.Events.Count(e => e.Cue == RoadCue.Deal);
                    f.Events.Clear();
                    if (f.Row.Count >= 7) f.Play(f.Row[0].Id);
                }
                return dealt;
            }
            Assert.AreEqual(11 / RoadFight.FastEvery, Dealt(true), 1.01);
            Assert.AreEqual(11 / RoadFight.Every, Dealt(false), 1.01);
        }

        [Test]
        public void AFastHandAlwaysFindsABlock([Values(5, 8)] int fight)
        {
            // One press every .8 seconds, the biggest that lies there: in any other fight the row is empty soon.
            int Missed(RoadStop stop)
            {
                var f = new RoadFight(null, stop, 3, Enumerable.Repeat(stop.Level, MaskClimb.Kinds).ToArray()) { Safe = true };
                int missed = 0;
                for (int i = 1; i <= 20 * 60; i++)
                {
                    f.Step(Tick);
                    f.Events.Clear();
                    if (i % 48 != 0) continue;
                    if (f.Row.Count == 0) { missed++; continue; }
                    f.Play(f.Row[Enumerable.Range(0, f.Row.Count).OrderByDescending(n => f.PieceAt(n).size).First()].Id);
                }
                return missed;
            }
            Assert.AreEqual(0, Missed(RoadKits.Road[fight]));
            Assert.Greater(Missed(Like(RoadKits.Road[fight], false)), 0);
        }

        [Test]
        public void ARingClosesAsSlowlyAsInAnyOtherFight([Values(RoadKits.Mossling, RoadKits.Lurker, RoadKits.Revenant)] int kind)
        {
            // The first one (the two who charge do it from afar) and the one after it.
            List<double> Rings(bool fast)
            {
                var f = new RoadFight(null, Like(RoadKits.Road[8], fast, new[] { (kind, 1) }), 3) { Safe = true };
                foreach (var h in f.Heroes) h.Cool = 1e9;
                var took = new List<double>();
                double from = 0;
                for (int i = 0; i < 40 * 60 && took.Count < 2; i++)
                {
                    f.Step(Tick);
                    foreach (var e in f.Events) if (e.Cue == RoadCue.Rear) from = f.Time; else if (e.Cue == RoadCue.Smash) took.Add(f.Time - from);
                    f.Events.Clear();
                }
                Assert.AreEqual(2, took.Count);
                return took;
            }
            List<double> quick = Rings(true), slow = Rings(false);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(slow[i], quick[i], .05);
                Assert.GreaterOrEqual(quick[i], 1.15, "time enough to answer it");
            }
        }

        // --- The ten fights ---

        [Test]
        public void EveryFightPaysMoreThanTheOneBefore()
        {
            for (int i = 1; i < 10; i++) Assert.Greater(RoadKits.Pays(i), RoadKits.Pays(i - 1), "fight " + (i + 1));
        }

        [Test]
        public void TheFirstFiveAreAsTheyWere()
        {
            string[] waves =
            {
                "0x15 1x1, 0x20, 0x18 1x1, 0x25, 0x20 1x1, 0x28, 0x18 1x2, 0x25, 0x34, 0x21 1x2",
                "0x18 1x1, 0x18 1x1, 0x28, 0x18 1x2, 0x25, 0x18 1x2, 0x34, 0x20 1x2, 0x28, 0x20 1x3",
                "2x3 0x14, 0x24, 0x18 1x1, 2x5 0x14, 0x29, 2x3 0x14 1x2, 2x7 0x11, 0x34, 2x3 0x18 1x1, 2x6 0x18 1x2",
                "0x18 3x1, 0x24, 2x5 0x14, 0x18 3x1, 0x29, 0x20 1x2, 2x3 0x14 3x1, 0x34, 2x6 0x17, 0x20 3x2",
                "0x24, 2x4 0x15, 0x25 1x2, 4x1"
            };
            var numbers = new[] { (1.0, 1.0, 2.5, .143, 53), (1.25, 1, 2.2, .143, 65), (1.5, 1, 2.2, .143, 72), (1.75, 1, 2.2, .143, 84), (2, 1, 2.2, .357, 92) };
            for (int i = 0; i < 5; i++)
            {
                var s = RoadKits.Road[i];
                Assert.AreEqual(waves[i], string.Join(", ", s.Waves.Select(w => string.Join(" ", w.Select(p => p.kind + "x" + p.many)))), "fight " + (i + 1));
                Assert.AreEqual(numbers[i], (s.Strong, s.Crowd, s.Calm, s.Scraps, RoadKits.Pays(i)), "fight " + (i + 1));
                Assert.AreEqual((0, false, false, -1), (s.Place, s.Fast, s.Around, s.Hard));
            }
            CollectionAssert.AreEqual(new[] { (RoadKits.Sprout, 10) }, RoadKits.Road[4].Help);
            Assert.AreEqual(4, RoadKits.Road[4].HelpEvery);
        }
    }
}
