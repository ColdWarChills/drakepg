using System;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Bogmother's trick (Rules/RoadMother.cs, the designer's "do more of those", 2026-12-26): what breaks her ring tips her over on her back, her small
    /// ones come to push, and she rolls back over them.</summary>
    public class ClimbRoadMotherTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); } }
        static int Use(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10, seat = f.Heroes.FindIndex(h => h.Kind == kind);
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat });
            Quiet(f);
            return f.Play(id);
        }

        static RoadFight Against(int[] team, int small = 24, int giant = RoadKits.Bogmother, int level = 10)
        {
            var steps = Enumerable.Repeat(level - 1, MaskClimb.Kinds).ToArray();
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Strong = 3, Waves = new[] { new[] { (RoadKits.Tadpole, small), (giant, 1) } } }, 3, steps) { Safe = true };
            Run(f, .3);
            return f;
        }

        /// <summary>Until her ring has so much left.</summary>
        static RoadUnit Rears(RoadFight f, double left)
        {
            for (int i = 0; i < 2400 && !(f.Boss.Big && f.Boss.Wind - f.Boss.T <= left); i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(f.Boss.Big && !f.Boss.Struck, "she draws back");
            return f.Boss;
        }

        /// <summary>Step by step until she stands again: how long she was down, and how many were told as flat.</summary>
        static (double down, int flat, int most) Down(RoadFight f)
        {
            int flat = 0, most = 0;
            double from = f.Time;
            for (int i = 0; i < 300 && f.Boss.OnBack > 0 && !f.Boss.Down; i++)
            {
                f.Events.Clear();
                Quiet(f);
                f.Step(Tick);
                flat += f.Events.Count(e => e.Cue == RoadCue.Flat);
                most = Math.Max(most, f.Foes.Count(o => !o.Down && o.Heaves));
            }
            return (f.Time - from, flat, most);
        }

        static void UntilTipped(RoadFight f) { for (int i = 0; i < 60 && f.Boss.OnBack <= 0; i++) { Quiet(f); f.Step(Tick); } Assert.Greater(f.Boss.OnBack, 0, "on her back"); }

        [Test]
        public void ThreeJoinedTipHerOverAndSheRollsBackOverThoseWhoPush()
        {
            const int kind = Bow;
            var f = Against(new[] { Stone, kind, Fire });
            var m = Rears(f, 1);
            double at = m.X;
            Use(f, kind, 3);
            UntilTipped(f);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Tipped);
            var (down, flat, most) = Down(f);
            Assert.AreEqual(m.Of.Tips, down, .1);
            Assert.Greater(most, 2, "some of them push");
            Assert.LessOrEqual(most, m.Of.Helpers);
            Assert.AreEqual(most, flat, 2, "whoever pushed lies flat");
            Assert.AreEqual(at, m.X, 30, "and she stands where she stood");
            Assert.AreEqual(0, f.Smashes);
            Assert.IsTrue(f.Foes.All(o => o.Helps == 0 && !o.Heaves));
        }

        [Test]
        public void ItCostsHerNothingButTheTime()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            var m = Rears(f, 1);
            Use(f, Bow, 3);
            UntilTipped(f);
            // (The last of the arrows.)
            Run(f, .5);
            double hp = m.Hp;
            Down(f);
            Assert.AreEqual(hp, m.Hp, 1e-6);
        }

        [Test]
        public void HerNextRingComesNoLaterThanAfterAnyBrokenOne()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            var m = Rears(f, 1);
            Use(f, Bow, 3);
            UntilTipped(f);
            double at = f.Time, left = m.HeavyIn;
            Assert.GreaterOrEqual(left, m.Of.HeavyEvery * .7 - .1);
            for (int i = 0; i < 900 && !m.Big; i++) { Quiet(f); f.Step(Tick); }
            Assert.AreEqual(left, f.Time - at, .1);
        }

        [Test]
        public void WhateverBreaksHerRingTipsHer([Values(Ram, Frost, Bow)] int kind, [Values(3, 4)] int size)
        {
            // (Four: the round one.)
            var f = Against(new[] { Stone, kind, Fire });
            Rears(f, 1);
            f.Row.Clear();
            f.Row.Add(new RoadBlock { Id = 9500, Seat = f.Heroes.FindIndex(h => h.Kind == kind), Round = size == 4 });
            for (int i = 1; i < 3 && size == 3; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = f.Heroes.FindIndex(h => h.Kind == kind) });
            f.Play(9500);
            Run(f, .9);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Tipped);
        }

        [Test]
        public void TwoJoinedDoNot()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            var m = Rears(f, .4);
            Use(f, Bow, 2);
            Run(f, .35);
            Assert.AreEqual(0, f.Tipped);
            Assert.AreEqual(0, m.OnBack);
        }

        [Test]
        public void AWallOfThreeInTheLastMomentTipsHerToo()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            // (Against her very first blow any wall is in time.)
            Rears(f, .02);
            Run(f, 1);
            Assert.AreEqual(1, f.Smashes);
            var m = Rears(f, .5);
            Use(f, Stone, 3);
            Run(f, .7);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(1, f.Tipped);
            Assert.Greater(m.OnBack, 0);
        }

        [Test]
        public void AWallTooEarlyOnlyHoldsTheBlow()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            Rears(f, .02);
            Run(f, 1);
            Rears(f, 1.7);
            Use(f, Stone, 3);
            Run(f, 2);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(0, f.Tipped);
        }

        [Test]
        public void InIceSheLiesStillFirstAndNeverLongerThanTheLongest([Values(0, 1)] int fork)
        {
            var f = Against(new[] { Stone, Frost, Fire });
            f.Heroes.First(h => h.Kind == Frost).Fork = fork;
            var m = Rears(f, 1);
            Use(f, Frost, 3);
            UntilTipped(f);
            Run(f, .1);
            Assert.Greater(m.Ice, 0);
            var (down, _, _) = Down(f);
            Assert.LessOrEqual(down, 2.4);
            Assert.AreEqual(0, m.Ice, 1e-6);
        }

        [Test]
        public void WithNobodyThereSheGetsUpByHerself()
        {
            var f = Against(new[] { Stone, Bow, Fire }, 1);
            foreach (var o in f.Foes) if (o.Of.Small) o.Hp = .1;
            var m = Rears(f, 1);
            f.Foes.RemoveAll(o => o.Of.Small);
            Use(f, Bow, 3);
            UntilTipped(f);
            var (down, flat, _) = Down(f);
            Assert.AreEqual(m.Of.Tips, down, .1);
            Assert.AreEqual(0, flat);
        }

        [Test]
        public void IfSheFallsMeanwhileNobodyIsFlattened()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            var m = Rears(f, 1);
            Use(f, Bow, 3);
            UntilTipped(f);
            Run(f, .8);
            m.Hp = 1;
            f.Events.Clear();
            Use(f, Bow, 3);
            Run(f, .7);
            Assert.IsTrue(m.Down && f.Won);
            Assert.AreEqual(0, f.Events.Count(e => e.Cue == RoadCue.Flat));
        }

        [Test]
        public void TheOtherGiantKeepsItsFeet()
        {
            var f = Against(new[] { Stone, Bow, Fire }, giant: RoadKits.Thornheart);
            Rears(f, 1);
            Use(f, Bow, 3);
            Run(f, 1);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(0, f.Tipped);
        }

        [Test]
        public void ThePreviewKnowsWhoWillLieFlat()
        {
            var f = Against(new[] { Stone, Bow, Fire });
            var m = Rears(f, 1);
            int seat = f.Heroes.FindIndex(h => h.Kind == Bow);
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = seat });
            var hit = f.Aim(9500);
            Assert.IsTrue(hit.Contains(m.Id));
            Assert.Greater(f.Foes.Count(o => o.Of.Small && hit.Contains(o.Id)), 4);
        }
    }
}
