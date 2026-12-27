using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The second pair of talents (seventh level), the big ones who shrug off two masks, and the climb that begins again (2026-12-25).</summary>
    public class ClimbRoadForkTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;
        static readonly int[] Six = { Stone, Ram, Frost, Fire, Thorn, Bow };

        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();
        static int[] Of(int kind, int value) { var r = new int[RoadKits.Kinds]; r[kind] = value; return r; }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static int[] Three(int kind) => kind == Ram ? new[] { Ram, Fire, Bow } : kind == Frost || kind == Thorn ? new[] { Stone, kind, Bow } : new[] { Stone, Fire, Bow };

        /// <summary>He and two others, he with this card of his seventh level; nobody strikes by himself, and the monsters live long.</summary>
        static RoadFight Against(int kind, int fork, int arm, bool tough, params (int kind, int many)[] who)
        {
            var f = new RoadFight(Array.ConvertAll(Three(kind), RoadKits.Of), new RoadStop { Waves = new[] { who } }, 3, Each(6), Of(kind, arm), forks: Of(kind, fork));
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .4);
            foreach (var m in f.Foes) { if (tough) m.Hp = m.MaxHp = 1e6; m.HeavyIn = 1e9; }
            f.Events.Clear();
            return f;
        }

        static void Run(RoadFight f, double seconds, Action each = null)
        {
            for (int i = (int)Math.Round(seconds * 60); i > 0; i--) { f.Step(Tick); each?.Invoke(); }
        }

        static void Until(RoadFight f, Func<bool> what, string why, double most = 20)
        {
            for (int i = 0; i < most * 60 && !what(); i++) f.Step(Tick);
            Assert.IsTrue(what(), why);
        }

        /// <summary>His block of this size, pressed now, whatever lies in the row.</summary>
        static void Press(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int seat = Who(f, kind).Seat;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = 900000 + i, Seat = seat });
            Assert.AreEqual(size, f.Play(900000));
        }

        static int Many(RoadFight f, RoadCue cue) => f.Events.Count(e => e.Cue == cue);

        [Test]
        public void StoneShakesTheRoadWhenHeStopsABlow([Values(0, 1)] int arm)
        {
            var f = Against(Stone, 1, arm, true, (RoadKits.Mossling, 1), (RoadKits.Bandit, 5));
            Until(f, () => f.Closing != null && f.Closing.T > f.Closing.Wind - .2, "a ring closes");
            f.Events.Clear();
            Press(f, Stone, 1);
            Until(f, () => f.Walled > 0, "held", 2);
            Assert.AreEqual(1, Many(f, RoadCue.Quake));
            Assert.IsTrue(f.Foes.Where(m => m.Kind == RoadKits.Bandit).All(m => m.Air > 0 || m.Hp < m.MaxHp));
        }

        [Test]
        public void ASecondWallComesUpBehindJoinedOnes([Values(2, 3)] int size, [Values(1, 2)] int fork)
        {
            var f = Against(Stone, fork, 0, true, (RoadKits.Bandit, 3));
            Press(f, Stone, size);
            bool fell = false;
            int again = 0;
            Run(f, 3, () => { if (f.Wall <= 0) fell = true; else if (fell && again == 0) again = f.WallSize; });
            Assert.AreEqual(fork == 2 ? size - 1 : 0, again);
            Assert.AreEqual(fork == 2 ? 1 : 0, Many(f, RoadCue.Second));
        }

        [Test]
        public void RamGetsHealthForWhomHeFells()
        {
            var f = Against(Ram, 1, 0, false, (RoadKits.Sprout, 12), (RoadKits.Mossling, 1));
            f.Foes.Find(m => m.Kind == RoadKits.Mossling).Hp = 1e6;
            var ram = Who(f, Ram);
            ram.Hp = ram.MaxHp * .3;
            f.Safe = true;
            Until(f, () => f.Foes.All(m => !m.Of.Small || m.X < f.Front.X + 500), "they are near");
            double was = ram.Hp;
            Press(f, Ram, 3);
            Run(f, 1);
            Assert.Greater(ram.Hp, was + ram.MaxHp * .03);
            Assert.LessOrEqual(ram.Hp, was + ram.MaxHp * .6);
        }

        [Test]
        public void RamRunsASecondTimeASizeSmaller([Values(0, 1)] int arm)
        {
            var f = Against(Ram, 2, arm, true, (RoadKits.Bandit, 4));
            Until(f, () => f.Foes.All(m => !m.Walking), "they stand there");
            f.Events.Clear();
            Press(f, Ram, 3);
            Run(f, 2.5);
            CollectionAssert.AreEqual(new[] { 3, 2 }, f.Events.Where(e => e.Cue == RoadCue.Act).Select(e => e.Size));
            // A single block runs once.
            f.Events.Clear();
            Press(f, Ram, 1);
            Run(f, 2);
            Assert.AreEqual(1, Many(f, RoadCue.Act));
        }

        [Test]
        public void WhoseRingFrostBreaksStandsFrozenForLong([Values(0, 1)] int arm)
        {
            var f = Against(Frost, 1, arm, true, (RoadKits.Mossling, 1));
            Until(f, () => f.Closing != null, "a ring closes");
            var big = f.Closing;
            Press(f, Frost, 2);
            Run(f, 1.2);
            Assert.Greater(big.Ice, 1.5, "with one or the other weapon");
        }

        [Test]
        public void WhoeverBitesFreezesAndHurtsNobody()
        {
            var f = Against(Frost, 2, 1, true, (RoadKits.Bandit, 6));
            Until(f, () => f.Foes.All(m => !m.Walking), "they stand there");
            foreach (var h in f.Heroes) h.Hp = h.MaxHp;
            Press(f, Frost, 3);
            f.Events.Clear();
            Run(f, 4.8);
            Assert.AreEqual(0, f.Events.Count(e => e.Cue == RoadCue.Hurt && e.By < 0));
            Assert.Greater(Many(f, RoadCue.Frozen), 0);
            Run(f, 4);
            Assert.Greater(f.Events.Count(e => e.Cue == RoadCue.Hurt && e.By < 0), 0, "then they bite again");
        }

        [Test]
        public void ABigOneBurnsOnAfterASingleBlockOnly([Values(1, 2)] int size)
        {
            var f = Against(Fire, 1, 0, true, (RoadKits.Mossling, 1));
            Until(f, () => f.Foes[0].X < f.Front.X + 500, "it is near");
            Press(f, Fire, size);
            Run(f, .4);
            double was = f.Foes[0].Hp;
            Run(f, 5);
            if (size == 1) Assert.AreEqual(7.5 * Who(f, Fire).Might * .65, was - f.Foes[0].Hp, 9); else Assert.AreEqual(was, f.Foes[0].Hp);
        }

        [Test]
        public void TheDeadOfJoinedBlocksBurstFarther()
        {
            int Falls(int fork, int size)
            {
                var f = Against(Fire, fork, 0, false, (RoadKits.Sprout, 14));
                f.Safe = true;
                for (int i = 0; i < f.Foes.Count; i++) { f.Foes[i].X = f.Front.X + 300 + 72 * i; f.Foes[i].Daze = 99; }
                Press(f, Fire, size);
                Run(f, 1.6);
                return f.Fell;
            }
            Assert.Greater(Falls(2, 2), Falls(1, 2) + 4);
            Assert.Less(Falls(2, 1), Falls(2, 2));
        }

        [Test]
        public void WhatThePreviewLightsIsWhatWildfireBurns()
        {
            var f = Against(Fire, 2, 0, false, (RoadKits.Sprout, 14));
            f.Safe = true;
            for (int i = 0; i < f.Foes.Count; i++) { f.Foes[i].X = f.Front.X + 300 + 72 * i; f.Foes[i].Daze = 99; }
            f.Row.Clear();
            for (int i = 0; i < 2; i++) f.Row.Add(new RoadBlock { Id = 800000 + i, Seat = Who(f, Fire).Seat });
            var lit = f.Aim(800000);
            f.Play(800000);
            Run(f, 1.6);
            foreach (int id in lit) Assert.IsTrue(f.Unit(id).Down, "lit and still standing");
            Assert.AreEqual(lit.Count, f.Fell, 1);
        }

        [Test]
        public void WhoeverIsNearlyDownGetsThreeTimesAsMuch([Values(0, 1)] int arm)
        {
            var f = Against(Thorn, 1, arm, true, (RoadKits.Sprout, 1));
            var stone = Who(f, Stone);
            f.Safe = true;
            stone.Hp = stone.MaxHp * .2;
            double was = stone.Hp;
            Press(f, Thorn, 1);
            Assert.AreEqual(3 * RoadFight.Heals(1, Who(f, Thorn).Might), stone.Hp - was, 1);
        }

        [Test]
        public void TheThreeStrikeTwiceAsFast([Values(0, 1)] int arm)
        {
            int Blows(int fork)
            {
                var f = Against(Thorn, fork, arm, true, (RoadKits.Bandit, 3));
                f.Safe = true;
                Until(f, () => f.Foes.All(m => !m.Walking), "they stand there");
                foreach (var h in f.Heroes) h.Cool = 0;
                Press(f, Thorn, 3);
                f.Events.Clear();
                Run(f, 4.5);
                return f.Events.Count(e => e.Cue == RoadCue.Blow && f.Heroes.Exists(h => h.Id == e.Who));
            }
            Assert.Greater(Blows(2), 1.6 * Blows(1));
        }

        [Test]
        public void WhoseRingRangerBreaksFallsOnTheOthers([Values(0, 1)] int arm)
        {
            var f = Against(Bow, 1, arm, true, (RoadKits.Mossling, 1), (RoadKits.Bandit, 2));
            Until(f, () => f.Closing != null, "a ring closes");
            foreach (var m in f.Foes) if (m != f.Closing) m.X = f.Closing.X + 60;
            f.Events.Clear();
            Press(f, Bow, 3);
            Run(f, .8);
            Assert.AreEqual(1, Many(f, RoadCue.Toppled));
        }

        [Test]
        public void JoinedArrowsNailThemDown([Values(0, 1)] int arm, [Values(1, 3)] int size)
        {
            var f = Against(Bow, 2, arm, true, (RoadKits.Bandit, 3));
            Until(f, () => f.Foes[0].X < f.Front.X + 900, "in sight");
            Press(f, Bow, size);
            Until(f, () => f.Foes.Exists(m => m.Hp < m.MaxHp), "struck", 2);
            var one = f.Foes.Find(m => m.Hp < m.MaxHp);
            double at = one.X;
            Run(f, .8);
            if (size == 3) Assert.AreEqual(at, one.X, 2); else Assert.Less(one.X, at - 20);
        }

        [Test]
        public void NobodyWithoutThemDoesAnyOfIt()
        {
            foreach (int kind in Six)
                foreach (int arm in new[] { 0, 1 })
                {
                    var f = Against(kind, 0, arm, true, (RoadKits.Mossling, 1), (RoadKits.Bandit, 4));
                    f.Safe = true;
                    foreach (var size in new[] { 1, 2, 3 }) { Press(f, kind, size); Run(f, 1.5); }
                    foreach (var cue in new[] { RoadCue.Quake, RoadCue.Second, RoadCue.Skin, RoadCue.Sap, RoadCue.Toppled, RoadCue.Nailed }) Assert.AreEqual(0, Many(f, cue), kind + " " + cue);
                }
        }

        [Test]
        public void TheBigOneShrugsOffTwoMasksAndSaysSo()
        {
            var stop = new RoadStop { Hard = RoadKits.Mossling, Dull = new[] { Fire, Bow }, Waves = new[] { new[] { (RoadKits.Mossling, 1), (RoadKits.Bandit, 1) } } };
            var f = new RoadFight(null, stop, 3, Each(6));
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .4);
            var big = f.Foes.Find(m => m.Kind == RoadKits.Mossling);
            var other = f.Foes.Find(m => m != big);
            big.Hp = big.MaxHp = other.Hp = other.MaxHp = 1e6;
            Until(f, () => big.X < f.Front.X + 800, "near");
            other.X = big.X;
            f.Events.Clear();
            Press(f, Fire, 3);
            Run(f, .3);
            var on = f.Events.First(e => e.Cue == RoadCue.Hurt && e.Who == big.Id);
            var off = f.Events.First(e => e.Cue == RoadCue.Hurt && e.Who == other.Id);
            Assert.AreEqual(off.Amount * RoadFight.Dulled, on.Amount, .01);
            Assert.IsTrue(on.Dull);
            Assert.IsFalse(off.Dull);
            // An arrow still breaks its ring.
            Until(f, () => f.Closing == big, "its ring closes");
            Press(f, Bow, 1);
            Run(f, .5);
            Assert.AreEqual(1, f.Broken);
        }

        [Test]
        public void TheFirstEightFightsAskForNobody()
        {
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(i + 1, RoadKits.Road[i].Level);
                Assert.AreEqual(i < 8 ? 0 : 2, RoadKits.Road[i].Dull.Length, "fight " + (i + 1));
            }
        }

        [Test]
        public void TheSecondClimbIsTheSameTenHarderWithGuests([Values(1, 2, 5)] int climb)
        {
            double before = 0;
            // (From the third climb on its first three fights are its own: ClimbRoadOwnTests.)
            for (int i = climb < RoadClimbs.OwnFrom ? 0 : 3; i < 10; i++)
            {
                RoadStop of = RoadKits.Road[i], stop = RoadClimbs.Stop(i, climb);
                Assert.AreSame(of, RoadClimbs.Stop(i, 0));
                Assert.AreEqual(of.Place, stop.Place);
                Assert.AreEqual(of.Face, stop.Face);
                Assert.AreEqual(of.Waves.Length, stop.Waves.Length);
                Assert.Greater(stop.Strong, before);
                Assert.Greater(stop.Strong, of.Strong);
                before = stop.Strong;
                Assert.AreEqual(2, stop.Dull.Distinct().Count());
                Assert.IsTrue(stop.Dull.All(m => RoadKits.Of(m) != null));
                Assert.IsTrue(stop.Waves.Any(w => w.Any(p => p.kind == stop.Hard)), "the hard one comes");
                Assert.AreEqual(of.Waves.Sum(w => w.Count(p => RoadKits.Foes[p.kind].Boss)), stop.Waves.Sum(w => w.Count(p => RoadKits.Foes[p.kind].Boss)));
                var f = new RoadFight(RoadKits.First, stop, 5, Each(9)) { Safe = true };
                Run(f, 5);
                Assert.Greater(f.Waves, 0);
            }
        }

        [Test]
        public void InTheThirdClimbNobodyIsTheRightOneEverywhere()
        {
            var dull = Enumerable.Range(3, 7).SelectMany(i => RoadClimbs.Stop(i, 2).Dull).ToList();
            foreach (var kit in RoadKits.All) Assert.Contains(kit.Kind, dull);
            // Before that only those who can have joined by then.
            Assert.IsFalse(Enumerable.Range(0, 10).SelectMany(i => RoadClimbs.Stop(i, 1).Dull).Any(m => RoadKits.Of(m).After > 0));
        }

        [Test]
        public void TheClimbBeginsAgainOnlyWithTheLastFightWon()
        {
            var g = new RoadGains { Won = 9, Paper = 50, Steps = Each(7) };
            g.Mend();
            Assert.IsFalse(g.Again());
            g.Won = 10;
            Assert.IsTrue(g.Top);
            Assert.IsTrue(g.Again());
            Assert.AreEqual((1, 0, 0, 50, 7), (g.Climb, g.Won, g.Next, g.Paper, g.StepsOf(Stone)));
            Assert.AreEqual(RoadGains.Levels, g.Stop(0).Level);
        }

        [Test]
        public void TheSecondPairWaitsFromTheSeventhLevel()
        {
            var g = new RoadGains { Steps = Each(5) };
            g.Mend();
            g.Pick(Stone, 1);
            Assert.IsFalse(g.Waits(Stone));
            Assert.IsFalse(g.Fork(Stone, 1));
            g.Paper = 1000;
            Assert.IsTrue(g.Give(Stone));
            Assert.IsTrue(g.Waits(Stone) && g.ForkWaits(Stone) && !g.PickWaits(Stone));
            Assert.IsTrue(g.Fork(Stone, 2));
            Assert.IsFalse(g.Waits(Stone));
            Assert.AreEqual((1, 2), (g.Picks[Stone], g.Forks[Stone]));
            // A file that says what cannot be, and one from before.
            g.Forks[Fire] = 2;
            g.Climb = -3;
            g.Mend();
            Assert.AreEqual((0, 2, 0), (g.Forks[Fire], g.Forks[Stone], g.Climb));
            g.Forks = null;
            g.Mend();
            Assert.AreEqual(RoadKits.Kinds, g.Forks.Length);
        }
    }
}
