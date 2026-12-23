using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The heroes' road (RoadFight, 2026-12-23): the row and the three skills. Whether it is fun, no test says.</summary>
    public class ClimbRoadTests
    {
        static RoadFight Quiet(int seed) => new RoadFight(seed: seed) { Safe = true };

        [Test]
        public void NeverMoreThanThreeJoin()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var f = Quiet(seed);
                for (int i = 0; i < 12 * 60; i++) f.Step(1 / 60.0);
                Assert.AreEqual(RoadFight.Places, f.Row.Count, "the row is full after a while");
                for (int i = 0; i < f.Row.Count; i++)
                {
                    var (start, size) = f.PieceAt(i);
                    Assert.LessOrEqual(size, 3);
                    for (int j = start; j < start + size; j++) Assert.AreEqual(f.Row[i].Seat, f.Row[j].Seat, "only one hero's blocks join");
                }
            }
        }

        [Test]
        public void ABlockJoinsOnlyWhereItHasComeToRest()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var f = Quiet(seed);
                for (int i = 0; i < 10 * 60; i++)
                {
                    f.Step(1 / 60.0);
                    var last = f.Row[f.Row.Count - 1];
                    if (last.Slide > 0) Assert.AreEqual(1, f.PieceAt(f.Row.Count - 1).size);
                }
            }
        }

        [Test]
        public void TheFirstRowShowsHowThreeAreMade()
        {
            var f = Quiet(1);
            Assert.AreEqual(7, f.Row.Count);
            Assert.AreEqual(3, f.Play(f.Row[0].Id), "three lie ready");
            Assert.AreEqual(4, f.Row.Count);
            Assert.AreEqual(2, f.PieceAt(1).size);
            while (f.Row.Count < 5 || f.Row[4].Slide > 0) f.Step(1 / 60.0);
            Assert.AreEqual(1, f.Play(f.Row[3].Id), "the one between them");
            Assert.AreEqual(3, f.PieceAt(1).size);
            Assert.AreEqual(3, f.Play(f.Row[2].Id));
        }

        static double Dealt(int seat, int size)
        {
            var f = Quiet(3);
            // Up to the first wave, then this skill alone counts.
            while (f.Foes.All(e => e.X - f.Heroes[0].X > 330)) f.Step(1 / 60.0);
            for (int i = 0; i < 60 && f.Shots.Count > 0; i++) f.Step(1 / 60.0);
            foreach (var h in f.Heroes) { h.Cool = 99; h.Dealt = 0; }
            // Enough health that a blow counts whole.
            foreach (var e in f.Foes) e.Hp = e.MaxHp = 5000;
            f.Heroes[seat].Next.Enqueue(size);
            for (int i = 0; i < 110; i++) f.Step(1 / 60.0);
            return f.Heroes[seat].Dealt;
        }

        [Test]
        public void TwoAndThreeAreTheSameSkillBigger()
        {
            for (int seat = 0; seat < 3; seat++)
            {
                double one = Dealt(seat, 1), two = Dealt(seat, 2), three = Dealt(seat, 3);
                Assert.Greater(one, 0, "hero " + seat);
                Assert.Greater(two, one, "hero " + seat);
                Assert.Greater(three, two, "hero " + seat);
            }
        }

        [Test]
        public void WhatIsShownIsHit()
        {
            var f = Quiet(5);
            while (f.Foes.All(e => e.X - f.Heroes[0].X > 200)) f.Step(1 / 60.0);
            int at = f.Row.FindIndex(b => b.Seat == 0);
            Assert.GreaterOrEqual(at, 0);
            var shown = f.Aim(f.Row[at].Id);
            Assert.IsNotEmpty(shown);
            int size = f.Play(f.Row[at].Id);
            f.Events.Clear();
            for (int i = 0; i < 20; i++) f.Step(1 / 60.0);
            var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 0 && e.Size == size).Select(e => e.Who).Distinct().ToList();
            Assert.IsNotEmpty(hit);
            foreach (int id in shown) Assert.Contains(id, hit);
        }

        [Test]
        public void TheRoadIsWonWhenTheGiantFalls()
        {
            var f = Quiet(2);
            f.Boss.Hp = 1;
            f.Boss.X = 520;
            for (int i = 0; i < 20 * 60 && !f.Won; i++) f.Step(1 / 60.0);
            Assert.IsTrue(f.Won);
            Assert.IsTrue(f.Foes.All(e => e.Down));
        }
    }
}
