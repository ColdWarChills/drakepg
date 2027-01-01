using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The hare (Rules/RoadHare.cs, the designer's "Build the chaser", 2026-12-26): asleep on his feet, until another one's joined blocks wake him.</summary>
    public class ClimbRoadHareTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static RoadUnit He(RoadFight f) => Who(f, Hare);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 90000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == 4 ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == 4 });
            return id;
        }
        static void Use(RoadFight f, int size, int kind = Hare) { int id = Lay(f, kind, size); Quiet(f); Assert.AreEqual(size, f.Play(id)); }
        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();

        /// <summary>These alone, all of them there but far off; each test puts them where it wants them.</summary>
        static RoadFight Against(bool around = false, int level = 9, int[] team = null, params (int kind, int many)[] who)
        {
            var f = new RoadFight((team ?? new[] { Stone, Fire, Hare }).Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who } }, 3, Each(level - 1)) { Safe = true };
            Run(f, .3);
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; u.lick = 99; }
            return f;
        }
        static double Edge(RoadFight f) => f.Around ? Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        /// <summary>It stands there, so far before the three.</summary>
        static RoadUnit Put(RoadFight f, RoadUnit u, double far, double turn = 0) { u.X = Edge(f) + far; u.Turn = turn; u.Air = u.Shove = 0; u.Cool = 99; u.Fast = 0; u.Walking = false; return u; }
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => !u.Down && u.Of.Small).ToList();
        static RoadUnit Big(RoadFight f) => f.Foes.First(u => !u.Down && u.Of.HeavyEvery > 0);
        /// <summary>A crowd of small ones from there on, `apart` px between two.</summary>
        static List<RoadUnit> Crowd(RoadFight f, double from, double apart = 20)
        {
            var s = Small(f);
            for (int i = 0; i < s.Count; i++) Put(f, s[i], from + apart * i, f.Around ? i * Math.PI * 2 / s.Count : 0);
            return s;
        }
        /// <summary>Its ring closes, and so much of it is left.</summary>
        static void Rears(RoadFight f, RoadUnit u, double left)
        {
            u.HeavyIn = 0;
            for (int i = 0; i < 1200 && !(u.Big && u.Wind - u.T <= left); i++) { Quiet(f); f.Step(Tick); foreach (var o in f.Foes) if (o != u) o.HeavyIn = 99; }
            Assert.IsTrue(u.Big && !u.Struck && f.Closing == u, "it draws back");
        }
        /// <summary>Everything that happens in so many seconds.</summary>
        static List<RoadEvent> Told(RoadFight f, double seconds, Action each = null)
        {
            var all = new List<RoadEvent>(f.Events);
            f.Events.Clear();
            Run(f, seconds, () => { all.AddRange(f.Events); f.Events.Clear(); each?.Invoke(); });
            return all;
        }
        static double Might(RoadFight f) => He(f).Might;
        /// <summary>Nothing fells them.</summary>
        static void Tough(IEnumerable<RoadUnit> some) { foreach (var u in some) u.Hp = u.MaxHp = 1e6; }

        // --- Asleep ---

        [Test]
        public void HeStrikesNobodyByHimself()
        {
            var f = new RoadFight(new[] { RoadKits.Stone, RoadKits.Fire, RoadKits.Hare }, RoadKits.Road[2], 4) { Safe = true };
            var all = new List<RoadEvent>();
            for (int i = 0; i < 60 * 12; i++) { f.Step(Tick); all.AddRange(f.Events); f.Events.Clear(); }
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Blow && e.Who == Who(f, Fire).Id), "the others do");
            Assert.IsFalse(all.Exists(e => e.Who == He(f).Id && (e.Cue == RoadCue.Blow || e.Cue == RoadCue.Act || e.Cue == RoadCue.Leaps)));
            Assert.AreEqual((0.0, 0), (He(f).Dealt, f.Woken));
        }

        [Test]
        public void TwoAndThreeJoinedOfAnyOtherWakeHim([Values(Bow, Fire, Thorn, Frost, Stone, Ram, Hyena)] int other, [Values(2, 3)] int size, [Values] bool around)
        {
            var f = Against(around, team: new[] { other, other == Stone ? Fire : Stone, Hare }, who: new[] { (RoadKits.Tadpole, 14) });
            Tough(Crowd(f, 40, 22));
            f.Events.Clear();
            Use(f, size, other);
            double at = f.Time;
            double woken = -1, off = -1, down = -1;
            int by = Who(f, other).Seat;
            Run(f, 1.6, () =>
            {
                foreach (var e in f.Events)
                {
                    if (e.Cue == RoadCue.Woken && woken < 0) { woken = f.Time - at; Assert.AreEqual((He(f).Id, by, size), (e.Who, e.By, e.Size)); }
                    if (e.Cue == RoadCue.Act && e.Who == He(f).Id) { Assert.Less(off, 0, "once"); off = f.Time - at; Assert.AreEqual((by, size), (e.By, e.Size)); }
                    if (e.Cue == RoadCue.Stamped) { Assert.Less(down, 0, "once"); down = f.Time - at; Assert.AreEqual((by, size, RoadLook.Stamp), (e.By, e.Size, e.Look)); }
                }
                f.Events.Clear();
            });
            Assert.LessOrEqual(woken, Tick + 1e-6, "in the moment of the press");
            Assert.That(off, Is.InRange(RoadFight.WakeIn - 1e-6, RoadFight.WakeMost + 2 * Tick));
            Assert.AreEqual(RoadFight.ChaseTime, down - off, 1.5 * Tick);
            Assert.AreEqual((1, 1), (f.Woken, f.Chased));
            Assert.Greater(He(f).Dealt, 0);
        }

        [Test]
        public void NothingElseWakesHim()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 14) });
            Tough(Crowd(f, 40, 22));
            Use(f, 1, Fire);
            Run(f, .6);
            Use(f, 4, Fire);
            Run(f, .9);
            Use(f, 1, Stone);
            Run(f, .6);
            Assert.AreEqual((0, 0.0), (f.Woken, He(f).Ears));
            // What comes once more by itself wakes nobody either: one press, one chase.
            Who(f, Fire).Pick = 2;
            Use(f, 3, Fire);
            Run(f, 2.5);
            Assert.AreEqual((1, 1), (f.Woken, f.Chased));
            // Nor do his own.
            Use(f, 3);
            Run(f, 1.5);
            Assert.AreEqual(1, f.Woken);
        }

        [Test]
        public void WhoHasFallenIsNotWoken()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 14) });
            Crowd(f, 40, 22);
            He(f).Down = true;
            Use(f, 3, Fire);
            Run(f, 1.5);
            Assert.AreEqual((0, 0), (f.Woken, f.Chased));
        }

        [Test]
        public void HeSleepsAgainAWhileAfterHeIsHome()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 14) });
            Tough(Crowd(f, 40, 22));
            Assert.AreEqual(0, He(f).Ears);
            Use(f, 2, Fire);
            double home = -1, asleep = -1, was = f.Time;
            bool out_ = false;
            Run(f, 4, () =>
            {
                out_ |= He(f).Leap != null;
                if (out_ && home < 0 && He(f).Leap == null) home = f.Time - was;
                if (home >= 0 && asleep < 0 && He(f).Ears <= 0) asleep = f.Time - was;
            });
            Assert.That(home, Is.InRange(.5, 1.4));
            Assert.AreEqual(RoadFight.Dozes, asleep - home, 2 * Tick);
        }

        // --- The chase ---

        [Test]
        public void HeComesDownWhereTheOtherOneStruck([Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 24) });
            var s = Small(f);
            // Eight near on this side, sixteen farther off: there the ball goes, and he after it.
            for (int i = 0; i < 24; i++) Put(f, s[i], i < 8 ? 30 + 12 * i : around ? 190 : 560 + 14 * (i - 8), i < 8 ? 0 : 2 + .05 * (i - 8));
            foreach (var u in s) u.Hp = u.MaxHp = 5000;
            var aim = f.Aim(Lay(f, Fire, 2));
            double x = aim.Average(id => f.Unit(id).Gx), z = aim.Average(id => f.Unit(id).Gz);
            Assert.IsTrue(aim.All(id => s.IndexOf(f.Unit(id)) >= 8));
            Use(f, 2, Fire);
            var e = Told(f, 1.4).Single(o => o.Cue == RoadCue.Stamped);
            Assert.Less(Math.Sqrt((e.X - x) * (e.X - x) + (e.Z - z) * (e.Z - z)), 80, "among those the ball was about");
        }

        /// <summary>One of those is left, and right behind it stands a whole crowd: there he comes down, not on the one.</summary>
        [Test]
        public void HeComesDownWhereTheMostAreAboutThere()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 16) });
            var s = Small(f);
            for (int i = 0; i < 16; i++) Put(f, s[i], i == 0 ? 120 : 420 + 8 * i);
            Tough(s);
            Use(f, 2, Stone);
            f.Events.Clear();
            var all = Told(f, 2.2);
            var hit = all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat && e.Size > 0).Select(e => e.Who).Distinct().Count();
            Assert.GreaterOrEqual(hit, 10);
        }

        /// <summary>In the air already, and somebody else pushes them back: he goes after them, and does not come down where hardly anybody is any more.</summary>
        [Test]
        public void WhenTheyArePushedBackHeGoesAfterThem([Values] bool around, [Values] bool own)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 14) });
            var s = Crowd(f, 150, around ? 0 : 6);
            if (around) foreach (var u in s) Put(f, u, 150, .04 * s.IndexOf(u));
            Tough(s);
            if (own) Use(f, 1); else { Use(f, 2, Stone); for (int i = 0; i < 90 && He(f).Leap == null; i++) f.Step(Tick); }
            Assert.IsNotNull(He(f).Leap);
            Run(f, .06);
            f.Events.Clear();
            // All but one of them.
            foreach (var u in s.Skip(1)) u.X += 260;
            var hit = Told(f, .5).Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat && e.Size > 0).Select(e => e.Who).Distinct().Count();
            Assert.GreaterOrEqual(hit, around ? 6 : 10);
        }

        [Test]
        public void WhenTheyAreAllGoneHeTakesWhoeverIsNearOrWaits()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 9) });
            var s = Small(f);
            for (int i = 0; i < 9; i++) Put(f, s[i], i < 4 ? 40 + 10 * i : 5000);
            Use(f, 3, Fire);
            Run(f, 1.2);
            Assert.IsTrue(s.Take(4).All(u => u.Down));
            Assert.AreEqual((1, 0), (f.Woken, f.Chased));
            Assert.Greater(He(f).Ears, 0, "his ears stay up");
            Assert.IsNull(He(f).Leap);
            Assert.IsTrue(He(f).Called, "and one sees whose blocks he waits for");
            // At the edge of the picture they are not worth it yet.
            foreach (var u in s.Skip(4)) Put(f, u, 1160);
            f.Step(1 / 60.0);
            Assert.AreEqual(0, f.Chased);
            // Nearer than that he does not wait for them to come.
            foreach (var u in s.Skip(4)) Put(f, u, 940);
            f.Step(1 / 60.0);
            Assert.AreEqual((1, false), (f.Chased, He(f).Called));
            Run(f, .5);
            Assert.IsTrue(s.All(u => u.Down));
        }

        [Test]
        public void AChaseIsSmallerThanHisOwnBlockAndBiggerAfterThree()
        {
            double[] hits = new double[4], wide = new double[4];
            foreach (int size in new[] { 2, 3 })
            {
                var f = Against(who: new[] { (RoadKits.Bandit, 8) });
                for (int i = 0; i < 8; i++) { Put(f, f.Foes[i], 100 + 60 * i); f.Foes[i].Hp = f.Foes[i].MaxHp = 1e5; }
                Use(f, size, Stone);
                var all = Told(f, 1.6);
                var e = all.Single(o => o.Cue == RoadCue.Stamped);
                wide[size] = e.Amount;
                hits[size] = all.First(o => o.Cue == RoadCue.Hurt && o.By == He(f).Seat).Amount;
                Assert.AreEqual(RoadFight.Chases(size, Might(f)), hits[size], 1e-6);
                Assert.Less(hits[size], RoadFight.Does(Hare, size, Might(f)));
            }
            Assert.Less(hits[2], hits[3]);
            Assert.Less(wide[2], wide[3]);
        }

        /// <summary>"Attack" on his board is what he takes from each after two joined of another one's, with either weapon, at every level.</summary>
        [Test]
        public void TheChaseOnHisBoardIsWhatItTakes([Values(0, 1)] int arm, [Values(1, 2, 10)] int level)
        {
            var f = Against(level: level, who: new[] { (RoadKits.Bandit, 8) });
            He(f).Arm = arm;
            for (int i = 0; i < 8; i++) Put(f, f.Foes[i], 100 + 60 * i);
            Tough(f.Foes);
            f.Events.Clear();
            Use(f, 2, Stone);
            var took = Told(f, 2).First(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat && e.Size > 0).Amount;
            Assert.AreEqual(RoadTold.Attack(Hare, level - 1, arm), (int)Math.Round(took));
        }

        [Test]
        public void AChaseBreaksNoRingAndFellsNobodyWhoDrawsBack([Values(2, 3)] int size, [Values(RoadKits.Mossling, RoadKits.Thornheart, RoadKits.Bogmother, RoadKits.Revenant, RoadKits.Lurker, RoadKits.Boar, RoadKits.Mammoth)] int big)
        {
            var f = Against(team: new[] { Stone, Thorn, Hare }, who: new[] { (big, 1) });
            var b = Put(f, Big(f), 40);
            b.Hp = b.MaxHp = 1e6;
            Rears(f, b, 1.1);
            // The roots break none; so whatever happens to its ring is the hare's doing. (And they have left it hardly any health.)
            Use(f, size, Thorn);
            b.Hp = 30;
            f.Events.Clear();
            bool stamped = false;
            for (int i = 0; i < 100 && !stamped; i++) { Quiet(f); f.Step(Tick); stamped = f.Events.Exists(e => e.Cue == RoadCue.Stamped); if (!stamped) f.Events.Clear(); }
            Assert.IsTrue(stamped);
            Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat), "it feels it");
            Assert.IsFalse(b.Down);
            Assert.IsTrue(b.Big && !b.Struck, "and its ring closes on");
            Assert.AreEqual(0, f.Broken);
            Assert.AreEqual(0.0, b.Flat);
        }

        [Test]
        public void WhateverCallsHimOutThereHeAnswersFromThere()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 24) });
            var s = Crowd(f, 60, 26);
            foreach (var u in s) u.Hp = u.MaxHp = 1e5;
            Use(f, 2, Fire);
            Run(f, .62);
            Assert.IsNotNull(He(f).Leap);
            Use(f, 3, Fire);
            var all = Told(f, 2.4);
            Assert.AreEqual(2, f.Chased);
            Assert.IsTrue(He(f).Leap == null && He(f).Out == 0 && f.Littles.Count == 0);
            Assert.LessOrEqual(all.Count(e => e.Cue == RoadCue.Stamped), 2);
        }

        [Test]
        public void NeverMoreThanTwoWait()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 24) });
            foreach (var u in Crowd(f, 60, 26)) u.Hp = u.MaxHp = 1e5;
            for (int i = 0; i < 5; i++) { Use(f, 3, Fire); Run(f, 2 * Tick); }
            Run(f, 5);
            Assert.AreEqual((5, 2), (f.Woken, f.Chased));
        }

        // --- His own blocks ---

        [Test]
        public void TheRowTellsTheTruth([Values(1, 2, 3, 4)] int size, [Values(0, 1)] int arm, [Values] bool around, [Values(0, 1, 2)] int fork)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 30), (RoadKits.Mossling, 2), (RoadKits.Bandit, 4) });
            He(f).Arm = arm;
            He(f).Fork = fork;
            var dice = new Random(size * 7 + arm);
            foreach (var u in f.Foes) { Put(f, u, around ? 20 + dice.Next(330) : 30 + dice.Next(640), around ? dice.NextDouble() * 6.28 : 0); u.Hp = u.MaxHp = 1e5; }
            int id = Lay(f, Hare, size);
            var shown = f.Aim(id);
            Assert.IsNotEmpty(shown);
            f.Events.Clear();
            Use(f, size);
            var all = Told(f, 2.2);
            var struck = all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).Select(e => e.Who).Distinct().ToList();
            if (arm == 0 || size == 4) CollectionAssert.AreEquivalent(shown, struck);
            else
            {
                // (The bell runs: who stands right at its edge may be missed.)
                Assert.GreaterOrEqual(struck.Intersect(shown).Count(), struck.Count * 9 / 10.0, "who is run over is shown");
                Assert.GreaterOrEqual(struck.Intersect(shown).Count(), shown.Count * 8 / 10.0, "who is shown is run over");
            }
            Assert.AreEqual(struck.Count, all.Count(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat), "each of them once");
        }

        [Test]
        public void MoreJoinedIsWiderAndHarder()
        {
            int before = 0;
            double was = 0;
            for (int size = 1; size <= 4; size++)
            {
                var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
                foreach (var u in Crowd(f, 40, 24)) u.Hp = u.MaxHp = 1e5;
                Use(f, size);
                var hurt = Told(f, 1.5).Where(e => e.Cue == RoadCue.Hurt).ToList();
                Assert.Greater(hurt.Count, before, size + " joined");
                if (size < 4) Assert.Greater(hurt[0].Amount, was);
                Assert.IsTrue(hurt.All(e => Math.Abs(e.Amount - RoadFight.Does(Hare, size, Might(f))) < 1e-6));
                (before, was) = (hurt.Count, hurt[0].Amount);
            }
            Assert.AreEqual(30, before, "the round one: all of them");
        }

        [Test]
        public void HisBlockComesDownOnTheOneWhoDrawsBackAndBreaksItsRing([Values(1, 2, 3)] int size, [Values(0, 1)] int arm, [Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 12), (RoadKits.Mossling, 1) });
            He(f).Arm = arm;
            // The most of them stand somewhere else.
            var s = Small(f);
            for (int i = 0; i < 12; i++) Put(f, s[i], around ? 120 + i : 520 + 8 * i, 2.5);
            var b = Put(f, Big(f), 60);
            b.Hp = b.MaxHp = 1e5;
            Rears(f, b, .8);
            Assert.Contains(b.Id, f.Aim(Lay(f, Hare, size)));
            Use(f, size);
            var all = Told(f, .5);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Stops[Hare]);
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Broken && e.Who == b.Id && e.By == He(f).Seat));
        }

        [Test]
        public void AGiantsRingOnlyThreeJoinedOfHisBreak()
        {
            for (int size = 1; size <= 4; size++)
            {
                var f = Against(who: new[] { (RoadKits.Thornheart, 1) });
                var b = Put(f, Big(f), 60);
                Rears(f, b, .9);
                Use(f, size);
                Run(f, 1);
                Assert.AreEqual(size >= 3 ? 1 : 0, f.Broken, size + " joined");
            }
        }

        [Test]
        public void PressedInTimeCountsNotArrivedInTime()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1) });
            var b = Put(f, Big(f), 60);
            b.Hp = b.MaxHp = 1e5;
            Rears(f, b, .05);
            Use(f, 1);
            Run(f, .6);
            Assert.AreEqual((1, 0), (f.Broken, f.Smashes));
        }

        [Test]
        public void InTheLastHalfSecondHisBlowTurnsItAgainstItsOwn()
        {
            // The knight with the helmet: golden, so it strikes its own.
            foreach (double left in new[] { .9, .45 })
            {
                var f = Against(who: new[] { (RoadKits.Tadpole, 8), (RoadKits.Revenant, 1) });
                var b = Put(f, Big(f), 80);
                b.Hp = b.MaxHp = 1e5;
                foreach (var u in Small(f)) Put(f, u, 260);
                Rears(f, b, left);
                Use(f, 1);
                var all = Told(f, .8);
                Assert.AreEqual(1, f.Broken);
                Assert.AreEqual(left < .5 ? 1 : 0, all.Count(e => e.Cue == RoadCue.Wrong), "with " + left + " s left");
            }
        }

        [Test]
        public void TheRoundOneStrikesEverybodyInSightOnce([Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 40), (RoadKits.Bandit, 3), (RoadKits.Mossling, 2) });
            int i = 0;
            foreach (var u in f.Foes) { Put(f, u, around ? 20 + i * 7 : 30 + i * 21, i * .61); u.Hp = u.MaxHp = 1e5; i++; }
            Use(f, 4);
            int landed = 0;
            double was = f.Time, last = 0;
            var all = Told(f, 1.4, () => { });
            landed = all.Count(e => e.Cue == RoadCue.Stamped);
            Assert.AreEqual(4, landed);
            foreach (var u in f.Foes) Assert.AreEqual(1, all.Count(e => e.Cue == RoadCue.Hurt && e.Who == u.Id), "each of them once");
            Assert.AreEqual(0, last);
            Assert.IsNull(He(f).Leap);
        }

        [Test]
        public void PressedAgainOutThereNothingIsLost([Values(1, 2, 3, 4)] int first, [Values(1, 3, 4)] int then)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
            foreach (var u in Crowd(f, 40, 24)) u.Hp = u.MaxHp = 1e6;
            f.Events.Clear();
            Use(f, first);
            Run(f, 5 * Tick);
            Use(f, then);
            var all = Told(f, 2);
            Assert.AreEqual((first == 4 ? 4 : 1) + (then == 4 ? 4 : 1), all.Count(e => e.Cue == RoadCue.Stamped));
            Assert.IsTrue(He(f).Leap == null && He(f).Out == 0);
        }

        /// <summary>He is on his way to where another one struck, and his own block is pressed: he turns to that in the air, comes down for it, and then goes where he was called.
        /// Each landing is one the player sees.</summary>
        [Test]
        public void PressedOnAChaseHeDoesHisOwnFirstThenTheChase([Values(1, 2, 3, 4)] int size, [Values(0, 1)] int arm, [Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 30) });
            He(f).Arm = arm;
            Tough(Crowd(f, around ? 60 : 40, around ? 4 : 24));
            Use(f, 2, Stone);
            for (int i = 0; i < 90 && He(f).Leap == null; i++) f.Step(Tick);
            Assert.AreEqual((1, 1), (f.Woken, f.Chased));
            Run(f, 6 * Tick);
            f.Events.Clear();
            double was = He(f).High;
            Use(f, size);
            f.Step(Tick);
            Assert.Less(Math.Abs(He(f).High - was), 80, "in the air he goes on from where he is");
            var all = Told(f, 3).Where(e => (e.Cue == RoadCue.Stamped || e.Cue == RoadCue.Rung) && e.Look != RoadLook.Little).ToList();
            Assert.AreEqual((size == 4 ? 4 : 1) + 1, all.Count);
            Assert.AreEqual(Who(f, Stone).Seat, all.Last().By, "the chase comes after it");
            Assert.IsTrue(all.Take(all.Count - 1).All(e => e.By < 0));
            Assert.AreEqual((1, 1), (f.Woken, f.Chased));
            Assert.IsTrue(He(f).Leap == null && He(f).Out == 0);
        }

        /// <summary>A block of his own that is still in the air when he is pressed again comes down at once, and says so: the picture carries him on from where he was seen.</summary>
        [Test]
        public void WhatIsCutShortSaysSo()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
            Tough(Crowd(f, 40, 24));
            Use(f, 1);
            Run(f, 5 * Tick);
            var first = He(f).Leap;
            Use(f, 1);
            Assert.IsTrue(first.Cut && first.Landed && He(f).Leap != first);
            var then = He(f).Leap;
            Run(f, .4);
            Assert.IsFalse(then.Cut);
        }

        [Test]
        public void OnTheWayThereAndBackHeMovesWithoutALeapInOnePicture([Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 24) });
            foreach (var u in Crowd(f, 60, 22)) u.Hp = u.MaxHp = 1e6;
            var h = He(f);
            double x = h.Gx, z = h.Gz, y = 0, most = 0, high = 0, homeX = x, homeZ = z;
            void Look()
            {
                double now = h.Leap?.High ?? 0;
                most = Math.Max(most, Math.Sqrt((h.Gx - x) * (h.Gx - x) + (h.Gz - z) * (h.Gz - z) + (now - y) * (now - y)));
                (x, z, y) = (h.Gx, h.Gz, now);
                high = Math.Max(high, now);
                Assert.AreEqual(h.Leap != null, Math.Abs(h.Out) > 1e-9 || h.Leap != null && h.Leap.T < .05, "Out says whether he is away");
            }
            Use(f, 2, Fire);
            Run(f, 1.2, Look);
            Use(f, 3);
            Run(f, .12, Look);
            Use(f, 4);
            Run(f, 2, Look);
            Assert.Greater(high, 200);
            Assert.Less(most, 420, "however far he has to go");
            Assert.AreEqual((homeX, homeZ), (h.Gx, h.Gz), "and he is back in his place");
        }

        // --- Flat ---

        /// <summary>It is told with the hit what came down, and whoever a stamp fells lies there flat (RoadScene): with the bell in his hand his round block is four stamps all the same.</summary>
        [Test]
        public void WhoeverAStampFellsIsToldSo([Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 14) });
            He(f).Arm = arm;
            foreach (var u in Crowd(f, 40, 12)) u.Hp = u.MaxHp = 1;
            f.Events.Clear();
            Use(f, size);
            var fell = Told(f, 3).Where(e => e.Cue == RoadCue.Fall && e.By == He(f).Seat).ToList();
            Assert.IsNotEmpty(fell);
            foreach (var e in fell) Assert.AreEqual(arm == 0 || size == 4, e.Look == RoadLook.Stamp);
        }

        [Test]
        public void WhoeverIsLeftLiesFlatForAWhile([Values(1, 2, 3, 4)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Bandit, 4), (RoadKits.Mossling, 1) });
            var b = Put(f, Big(f), 60);
            var some = f.Foes.Where(u => u != b).ToList();
            foreach (var u in some) { Put(f, u, 40 + 12 * some.IndexOf(u)); u.Hp = u.MaxHp = 1e5; u.Fast = 1; u.Cool = 0; }
            b.Hp = b.MaxHp = 1e5;
            Use(f, size);
            Run(f, RoadFight.LeapTime + 2 * Tick);
            Assert.IsTrue(some.All(u => u.Flat > 0), "all of them");
            Assert.AreEqual(0.0, b.Flat, "not the big one");
            var where = some.Select(u => u.X).ToList();
            f.Events.Clear();
            Run(f, .6);
            Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Blow && some.Exists(u => u.Id == e.Who)), "none of them bites");
            CollectionAssert.AreEqual(where, some.Select(u => u.X).ToList());
            Run(f, 2.6);
            Assert.IsTrue(some.All(u => u.Flat == 0));
            Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Blow && some.Exists(u => u.Id == e.Who)), "then they are at it again");
        }

        [Test]
        public void TheWallUnfoldsThem()
        {
            var f = Against(who: new[] { (RoadKits.Bandit, 4) });
            foreach (var u in f.Foes) { Put(f, u, 40); u.Hp = u.MaxHp = 1e5; }
            Use(f, 3);
            Run(f, .4);
            Assert.IsTrue(f.Foes.All(u => u.Flat > 0));
            Use(f, 1, Stone);
            Assert.IsTrue(f.Foes.All(u => u.Flat == 0 && u.Air > 0));
        }

        [Test]
        public void WhoIsFrozenBreaksUnderItAndIsNotFlat()
        {
            var f = Against(team: new[] { Stone, Frost, Hare }, who: new[] { (RoadKits.Bandit, 6) });
            foreach (var u in f.Foes) { Put(f, u, 60 + 10 * f.Foes.IndexOf(u)); u.Hp = u.MaxHp = 1e5; }
            Use(f, 2, Frost);
            var all = Told(f, 1.1);
            var his = all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).ToList();
            Assert.AreEqual(6, his.Count);
            Assert.IsTrue(his.All(e => Math.Abs(e.Amount - 2 * RoadFight.Chases(2, Might(f))) < 1e-6), "ice counts twice");
            Assert.IsTrue(f.Foes.All(u => u.Flat == 0 && u.Ice > 0));
        }

        /// <summary>Stamped first and frozen after that: they stand in their ice (they lay at the foot of a tall block of it, as flat as paper), and it holds them no shorter than they
        /// would have lain there.</summary>
        [Test]
        public void WhoLiesFlatStandsInTheIce([Values(0, 1)] int arm, [Values(1, 2, 3)] int size)
        {
            var f = Against(team: new[] { Stone, Frost, Hare }, who: new[] { (RoadKits.Bandit, 4) });
            foreach (var u in f.Foes) { Put(f, u, 90 + 6 * f.Foes.IndexOf(u)); u.Hp = u.MaxHp = 1e5; }
            Use(f, 3);
            Run(f, RoadFight.LeapTime + 2 * Tick);
            Assert.IsTrue(f.Foes.All(u => u.Flat > 0));
            Who(f, Frost).Arm = arm;
            var lay = f.Foes.ToDictionary(u => u, u => u.Flat);
            int frozen = 0;
            f.Row.Clear();
            Use(f, size, Frost);
            Run(f, 1.1, () =>
            {
                foreach (var u in f.Foes)
                {
                    if (u.Ice > 0) { frozen++; Assert.AreEqual(0.0, u.Flat); if (lay[u] >= 0) Assert.GreaterOrEqual(u.Ice, lay[u] - 2 * Tick); lay[u] = -1; }
                    else if (lay[u] >= 0) lay[u] = u.Flat;
                }
            });
            Assert.Greater(frozen, 0);
        }

        // --- He falls, or it is over ---

        [Test]
        public void HeFallsOutThereAndIsBackInHisPlace([Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 12) });
            foreach (var u in Crowd(f, 120, 10)) u.Hp = u.MaxHp = 1e5;
            Use(f, 3, Fire);
            Run(f, .9);
            var h = He(f);
            Assert.IsNotNull(h.Leap);
            double x = h.Gx, z = h.Gz;
            typeof(RoadFight).GetMethod("Fall", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f, new object[] { h, -1, 1 });
            Run(f, Tick);
            Assert.IsNull(h.Leap);
            Assert.Less(Math.Abs(h.Gx - x) + Math.Abs(h.Gz - z), 160, "he slides back from where he was");
            Run(f, 1.5);
            Assert.AreEqual((0.0, 0.0), (h.Out, h.Ears));
            Assert.AreEqual(0, f.Littles.Count + f.Bells.Count);
        }

        [Test]
        public void WhenTheLastOneFallsHeFliesHome([Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 5) });
            He(f).Arm = arm;
            Crowd(f, 60, 14);
            Use(f, size);
            Run(f, 4);
            Assert.IsTrue(f.Won, "nobody is left under the bell");
            Assert.IsTrue(He(f).Leap == null && He(f).Out == 0 && f.Bells.Count == 0);
            Assert.AreEqual(5, f.Fell);
        }

        // --- The bell ---

        [Test]
        public void SomeRunOffUnderHisBellThroughTheOthers([Values(1, 2, 3)] int size, [Values] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 30) });
            He(f).Arm = 1;
            var s = Small(f);
            for (int i = 0; i < 30; i++) { Put(f, s[i], around ? 130 : i < 12 ? 60 + 6 * i : 220 + 22 * (i - 12), around ? .02 * i + (i < 12 ? 0 : .3) : 0); s[i].Hp = s[i].MaxHp = 1e5; }
            Use(f, size);
            int most = 0;
            double ran = 0;
            var all = Told(f, 2.4, () =>
            {
                Assert.AreEqual(30, f.Foes.Count + f.Bells.Sum(b => b.Under.Count), "nobody is lost");
                foreach (var b in f.Bells) { most = Math.Max(most, b.Under.Count); ran = Math.Max(ran, b.Ran); }
            });
            Assert.AreEqual(RoadFight.Count(Hare, size, 1), most);
            Assert.Greater(ran, 300);
            Assert.AreEqual((1, 1, 0), (all.Count(e => e.Cue == RoadCue.Rung), all.Count(e => e.Cue == RoadCue.Tipsover), all.Count(e => e.Cue == RoadCue.Stamped)));
            var hurt = all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).GroupBy(e => e.Who).ToList();
            Assert.IsTrue(hurt.All(g => g.Count() == 1), "each of them once");
            Assert.Greater(hurt.Count, most + 3, "and more than those under it");
            Assert.IsTrue(f.Foes.All(u => !u.Belled) && f.Bells.Count == 0);
        }

        [Test]
        public void WithNobodySmallThereItSitsOnTheBigOnesHead([Values(RoadKits.Mossling, RoadKits.Bogmother)] int big)
        {
            var f = Against(who: new[] { (big, 1) });
            He(f).Arm = 1;
            var b = Put(f, Big(f), 60);
            b.Hp = b.MaxHp = 1e5;
            b.Cool = 0;
            b.HeavyIn = .3;
            Use(f, 3);
            Run(f, RoadFight.LeapTime + 2 * Tick);
            Assert.AreEqual(b.Id, f.Bells.Single().On);
            Assert.Greater(b.Hooded, .5);
            f.Events.Clear();
            Run(f, b.Hooded - 3 * Tick, () => Assert.AreEqual(RoadAct.None, b.Doing, "it sees nothing"));
            Assert.IsFalse(f.Events.Exists(e => e.Who == b.Id && (e.Cue == RoadCue.Blow || e.Cue == RoadCue.Rear)));
            Run(f, 3);
            Assert.AreEqual((0.0, 0), (b.Hooded, f.Bells.Count));
        }

        [Test]
        public void WhoeverDrawsBackIsRunPast()
        {
            var f = Against(team: new[] { Stone, Thorn, Hare }, who: new[] { (RoadKits.Tadpole, 12), (RoadKits.Mossling, 1) });
            He(f).Arm = 1;
            var b = Put(f, Big(f), 300);
            foreach (var u in Small(f)) { Put(f, u, 60); u.Hp = u.MaxHp = 1e5; }
            Rears(f, b, 1.2);
            Use(f, 3, Thorn);
            double hp = b.Hp;
            f.Events.Clear();
            var all = Told(f, 1);
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Rung));
            Assert.IsFalse(all.Exists(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat));
            Assert.AreEqual(hp, b.Hp);
        }

        /// <summary>A second bell on the same head knocks the first one off, and that one sees nothing for as long as the longer of the two would have sat there.</summary>
        [Test]
        public void OneBellAtATimeSitsOnAHead([Values(1, 3)] int first, [Values(1, 3)] int then)
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1) });
            He(f).Arm = 1;
            var b = Put(f, Big(f), 60);
            Tough(new[] { b });
            Use(f, first);
            Run(f, RoadFight.LeapTime + 2 * Tick);
            int one = f.Bells.Single().Id;
            Run(f, .25);
            Use(f, then);
            double rest = 0;
            Run(f, RoadFight.LeapTime + 2 * Tick, () => { if (f.Bells.Count(o => !o.Over) == 1 && f.Bells.Exists(o => !o.Over && o.Id == one)) rest = b.Hooded; });
            var on = f.Bells.Single(o => !o.Over);
            Assert.AreNotEqual(one, on.Id);
            Assert.AreEqual(b.Id, on.On);
            Assert.GreaterOrEqual(b.Hooded, rest - 4 * Tick, "not a moment shorter");
            for (int i = 0; i < 400 && f.Bells.Exists(o => !o.Over); i++) { Assert.Greater(b.Hooded, 0, "as long as it sits there it sees nothing"); Run(f, Tick); }
            Assert.LessOrEqual(b.Hooded, 1e-6);
        }

        [Test]
        public void UnderTheBellAToadCatchesNobody()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 6), (RoadKits.Toad, 1) });
            He(f).Arm = 1;
            var toad = Put(f, Big(f), 60);
            Tough(f.Foes);
            Use(f, 3);
            Run(f, RoadFight.LeapTime + 2 * Tick);
            Assert.Greater(toad.Hooded, .5);
            foreach (var u in Small(f)) Put(f, u, 120);
            toad.lick = 0;
            Run(f, toad.Hooded - 3 * Tick, () => Assert.AreEqual(0, f.Tongues.Count));
            bool licks = false;
            Run(f, 1, () => { toad.lick = Math.Min(toad.lick, 0); licks |= f.Tongues.Count > 0; });
            Assert.IsTrue(licks, "and afterwards it does");
        }

        /// <summary>Whoever falls out of a Toad under his stamp, his chase or his bell stands on the road again: it is not won before he has fallen too.</summary>
        [Test]
        public void ItIsNotWonWhileTheOnesOutOfAToadStand([Values(0, 1)] int arm, [Values] bool chase)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 3), (RoadKits.Toad, 1) });
            He(f).Arm = arm;
            var toad = Put(f, Big(f), 60);
            Tough(f.Foes);
            foreach (var u in Small(f)) Put(f, u, 120);
            for (int i = 0; i < 1200 && Small(f).Count + f.Tongues.Count > 0; i++) { toad.lick = Math.Min(toad.lick, .1); Run(f, Tick); }
            Assert.AreEqual(3, toad.Belly, "it has eaten them all");
            Use(f, 2, chase ? Stone : Hare);
            if (chase) Run(f, .2);
            Assert.IsFalse(toad.Down);
            toad.Hp = 1;
            bool fell = false;
            Run(f, 1.5, () => { fell |= toad.Down; if (f.Won) Assert.IsTrue(f.Foes.TrueForAll(u => u.Down), "won while some still stand"); });
            Assert.IsTrue(fell);
            Assert.AreEqual((3, false), (Small(f).Count + f.Bells.Sum(o => o.Under.Count), f.Won), "they are back, and the fight goes on");
        }

        [Test]
        public void ItIsNotWonWhileSomebodyRunsUnderTheBell()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 4) });
            He(f).Arm = 1;
            foreach (var u in Crowd(f, 60, 5)) u.Hp = u.MaxHp = 1e5;
            Use(f, 3);
            Run(f, .5, () => Assert.IsFalse(f.Won));
            Assert.AreEqual((4, 0), (f.Bells.Single().Under.Count, f.Foes.Count));
        }

        // --- His talents ---

        [Test]
        public void WideAwakeOneIsAsWideAsThree()
        {
            var many = new double[3];
            for (int i = 0; i < 3; i++)
            {
                var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
                foreach (var u in Crowd(f, 40, 24)) u.Hp = u.MaxHp = 1e6;
                He(f).Pick = i == 0 ? 0 : 1;
                // Asleep it is a single one like any other.
                if (i > 0) { Use(f, 2, Fire); Run(f, i == 1 ? 1.4 : 6); }
                var shown = f.Aim(Lay(f, Hare, 1));
                f.Events.Clear();
                Use(f, 1);
                var all = Told(f, .5);
                CollectionAssert.AreEquivalent(shown, all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).Select(e => e.Who).Distinct());
                var stamp = all.Single(e => e.Cue == RoadCue.Stamped);
                many[i] = stamp.Amount;
                Assert.AreEqual(i == 1 ? 3 : 1, stamp.Size, "as big as it looks");
                Assert.AreEqual(RoadFight.Does(Hare, i == 1 ? 3 : 1, Might(f)), all.First(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).Amount, 1e-6);
            }
            Assert.Greater(many[1], many[0] * 2);
            Assert.AreEqual(many[0], many[2]);
        }

        [Test]
        public void HoweverWideOneIsStillOneToAGiant()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 6), (RoadKits.Thornheart, 1) });
            He(f).Pick = 1;
            He(f).Ears = 1;
            var b = Put(f, Big(f), 40);
            Tough(f.Foes);
            Rears(f, b, .4);
            He(f).Ears = 1;
            Use(f, 1);
            Run(f, .5);
            Assert.AreEqual(0, f.Broken);
        }

        [Test]
        public void ASwollenToadBurstsUnderHisOwnThreeNotUnderAChase([Values] bool chase)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 8), (RoadKits.Toad, 1) });
            var toad = Put(f, Big(f), 60);
            Tough(new[] { toad });
            toad.lick = 0;
            foreach (var u in Small(f)) Put(f, u, 120);
            for (int i = 0; i < 900 && !toad.Swollen; i++) Run(f, Tick);
            Assert.IsTrue(toad.Swollen, "it has eaten");
            f.Events.Clear();
            Use(f, 3, chase ? Stone : Hare);
            var all = Told(f, 1.2);
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Hurt && e.Who == toad.Id && e.By == He(f).Seat));
            Assert.AreEqual(chase ? 0 : 1, all.Count(e => e.Cue == RoadCue.Burst));
        }

        [Test]
        public void ThePlanesFlyFromWhoeverFellIntoOthers([Values] bool chase)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
            He(f).Pick = 2;
            var s = Small(f);
            for (int i = 0; i < 30; i++) { Put(f, s[i], i < 10 ? 60 + 6 * i : 60 + 40 * i); if (i >= 10 || chase) s[i].Hp = s[i].MaxHp = 1e5; }
            if (chase) { Use(f, 2, Fire); Run(f, .2); foreach (var u in s.Take(10)) u.Hp = 5; }
            else Use(f, 2);
            var all = Told(f, 1.8);
            var folded = all.Where(e => e.Cue == RoadCue.Folded).ToList();
            Assert.AreEqual(6, folded.Count, "six of a landing at most");
            CollectionAssert.AreEqual(Enumerable.Range(0, 6), folded.Select(e => e.Size));
            var hit = all.Where(e => e.Cue == RoadCue.Land && e.Look == RoadLook.Plane).ToList();
            Assert.AreEqual(6, hit.Count);
            Assert.AreEqual(6, all.Where(e => e.Cue == RoadCue.Hurt && e.Size == 0 && e.By == He(f).Seat).Select(e => e.Who).Distinct().Count(), "each into another one");
        }

        /// <summary>It was on its way already when that one began to draw back: his ring is for whoever waits for the right moment.</summary>
        [Test]
        public void APlaneFellsNobodyWhoDrawsBack()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 10), (RoadKits.Mossling, 1) });
            He(f).Pick = 2;
            var b = Put(f, Big(f), 420);
            foreach (var u in Small(f)) Put(f, u, 60 + u.Id % 10 * 6);
            Use(f, 2);
            bool rears = false;
            var all = Told(f, 2, () =>
            {
                if (rears || !f.Shots.Exists(o => o.Look == RoadLook.Plane)) return;
                rears = true;
                for (int i = 0; i < 6 && f.Closing != b; i++) { b.HeavyIn = 0; f.Step(Tick); }
                Assert.AreSame(b, f.Closing);
                b.Hp = 2;
            });
            Assert.IsTrue(rears);
            Assert.Greater(all.Count(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.Size == 0 && e.By == He(f).Seat), 0, "they do reach it");
            Assert.IsFalse(all.Exists(e => e.Cue == RoadCue.Fall && e.Who == b.Id && e.By == He(f).Seat && e.Size == 0));
        }

        [Test]
        public void APlaneWhoseTargetIsGoneTurnsToTheNextOne()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
            He(f).Pick = 2;
            var s = Small(f);
            for (int i = 0; i < 30; i++) { Put(f, s[i], i < 10 ? 60 + 6 * i : 60 + 40 * i); if (i >= 10) s[i].Hp = s[i].MaxHp = 1e5; }
            Use(f, 2);
            bool gone = false;
            var tossed = new HashSet<int>();
            var all = Told(f, 1.8, () =>
            {
                if (gone || !f.Shots.Exists(o => o.Look == RoadLook.Plane)) return;
                gone = true;
                // The pan has them all up in the air but the last few.
                foreach (var u in s.Skip(10).Take(14)) { u.Tossed = u.TossedOf = 1.7; tossed.Add(u.Id); }
            });
            var hurt = all.Where(e => e.Cue == RoadCue.Hurt && e.Size == 0 && e.By == He(f).Seat).ToList();
            Assert.AreEqual(6, hurt.Count, "none of them is wasted");
            Assert.IsFalse(hurt.Exists(e => tossed.Contains(e.Who)));
        }

        [Test]
        public void WhenTheyAreGoneBeforeHeIsThereHeTurnsToOthers([Values] bool around, [Values] bool own, [Values] bool bell)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 24) });
            He(f).Arm = bell ? 1 : 0;
            He(f).Fork = 2;
            // Twelve in a heap, twelve more beside them, all of them strong.
            var s = Small(f);
            for (int i = 0; i < 24; i++) Put(f, s[i], (i < 12 ? 90 : around ? 90 : 520) + 4 * (i % 12), around ? (i < 12 ? .1 : .9) + .01 * (i % 12) : 0);
            Tough(s);
            if (own) Use(f, 3);
            else { Use(f, 2, Fire); for (int i = 0; i < 40 && f.Heroes.TrueForAll(h => h.Leap == null); i++) Run(f, Tick); }
            Assert.IsNotNull(He(f).Leap);
            Run(f, .07);
            f.Events.Clear();
            foreach (var u in s.Take(12)) { u.Tossed = u.TossedOf = 1.7; }
            double most = 0, was = He(f).Leap.X, wasZ = He(f).Leap.Z;
            var all = Told(f, .4, () =>
            {
                var l = He(f).Leap;
                if (l == null || l.Home) return;
                most = Math.Max(most, Math.Sqrt((l.X - was) * (l.X - was) + (l.Z - wasZ) * (l.Z - wasZ)));
                (was, wasZ) = (l.X, l.Z);
            });
            var hit = all.Where(e => (e.Cue == RoadCue.Stamped || e.Cue == RoadCue.Rung) && e.Look != RoadLook.Little).ToList();
            Assert.AreEqual(1, hit.Count);
            var far = s.Skip(12).Select(u => u.Id).ToList();
            Assert.IsTrue(bell ? hit[0].Amount > 0 : all.Exists(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat && far.Contains(e.Who)), "on the others");
            // In one go, never a leap of the picture; and never on the three.
            Assert.Less(most, 130);
            if (around) Assert.GreaterOrEqual(Math.Sqrt((hit[0].X - Start) * (hit[0].X - Start) + hit[0].Z * hit[0].Z), RoadFight.Hold);
        }

        [Test]
        public void HeWaitsForTheBlowThatIsAboutToFallOnTheWall([Values(0, 2)] int arm, [Values(2, 3)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 12), (RoadKits.Mossling, 1) });
            Who(f, Stone).Arm = arm;
            var b = Put(f, Big(f), 60);
            var s = Crowd(f, 160, 15);
            Tough(s);
            Tough(new[] { b });
            Rears(f, b, .4);
            f.Events.Clear();
            Use(f, size, Stone);
            var all = Told(f, 3);
            int smash = all.FindIndex(e => e.Cue == RoadCue.Smash), leaps = all.FindIndex(e => e.Cue == RoadCue.Leaps && e.Size > 0);
            Assert.IsTrue(smash >= 0 && leaps > smash, "first the blow, then he");
            Assert.IsTrue(b.Rolls <= 0 && b.Air <= 0);
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat), "and he comes down on somebody");
            // With no blow on its way he goes as he always does.
            f = Against(who: new[] { (RoadKits.Tadpole, 12) });
            Tough(Crowd(f, 160, 15));
            Use(f, size, Stone);
            all = Told(f, .5);
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Leaps && e.Size > 0));
        }

        [Test]
        public void WellDoneWakesHimWithAnyBlockAndHeLandsOnItsHead([Values(1, 3)] int size, [Values(RoadKits.Mossling, RoadKits.Revenant, RoadKits.Lurker)] int big)
        {
            var f = Against(team: new[] { Stone, Bow, Hare }, who: new[] { (RoadKits.Tadpole, 6), (big, 1) });
            He(f).Fork = 1;
            var b = Put(f, Big(f), 80);
            b.Hp = b.MaxHp = 1e5;
            foreach (var u in Small(f)) { Put(f, u, 300); u.Hp = u.MaxHp = 1e5; }
            Rears(f, b, .42);
            f.Events.Clear();
            Use(f, size, Bow);
            var all = Told(f, 4);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual((1, 1), (f.Woken, f.Chased), "one call, not two");
            var stamp = all.FindIndex(e => e.Cue == RoadCue.Stamped);
            var hurt = all.Where(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat).ToList();
            Assert.AreEqual(1, hurt.Count);
            Assert.AreEqual(12 * Might(f), hurt[0].Amount, 1e-6);
            // Too early it is no feat.
            f = Against(team: new[] { Stone, Bow, Hare }, who: new[] { (big, 1) });
            He(f).Fork = 1;
            b = Put(f, Big(f), 80);
            b.Hp = b.MaxHp = 1e5;
            Rears(f, b, .9);
            Use(f, 1, Bow);
            Run(f, 3);
            Assert.AreEqual((1, 0), (f.Broken, f.Woken));
        }

        /// <summary>Frost's ice holds that one up before it strikes its own (the longest is his round block's): he waits until it is through with it, however long that takes, and
        /// then comes down on its head.</summary>
        [Test]
        public void WellDoneHeWaitsUntilTheIceIsGone([Values(1, 2, 3, 4)] int size, [Values(RoadKits.Mossling, RoadKits.Revenant, RoadKits.Mammoth)] int big, [Values(0, 1)] int arm)
        {
            var f = Against(team: new[] { Stone, Frost, Hare }, who: new[] { (RoadKits.Tadpole, 6), (big, 1) });
            (He(f).Fork, He(f).Arm) = (1, arm);
            var b = Put(f, Big(f), 80);
            foreach (var u in Small(f)) Put(f, u, 300);
            Tough(f.Foes);
            Rears(f, b, .42);
            f.Events.Clear();
            Use(f, size, Frost);
            var all = Told(f, 7);
            Assert.AreEqual((1, 1, 1), (f.Broken, f.Woken, f.Chased));
            // (Whoever does nothing to its own is still in the ice when he comes: twice as hard.)
            Assert.GreaterOrEqual(all.First(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat).Amount, 12 * Might(f) - 1e-6);
        }

        /// <summary>He does not stand about while he waits for that head: whoever else calls him meanwhile is answered first.</summary>
        [Test]
        public void WhileHeWaitsForThatHeadHeAnswersTheOthers()
        {
            var f = Against(team: new[] { Fire, Frost, Hare }, who: new[] { (RoadKits.Tadpole, 10), (RoadKits.Revenant, 1) });
            He(f).Fork = 1;
            var b = Put(f, Big(f), 80);
            foreach (var u in Small(f)) Put(f, u, 300 + u.Id % 10 * 12);
            Tough(f.Foes);
            Rears(f, b, .42);
            f.Events.Clear();
            Use(f, 2, Frost);
            var all = Told(f, .5);
            Use(f, 2, Fire);
            double at = f.Time, other = 0, head = 0;
            all.AddRange(Told(f, 6, () =>
            {
                var l = He(f).Leap;
                if (l == null || l.Home || l.Landed) return;
                if (l.By == Who(f, Fire).Seat && other == 0) other = f.Time - at;
                if (l.By == Who(f, Frost).Seat && head == 0) head = f.Time - at;
            }));
            Assert.That(other, Is.InRange(.1, 1.2), "Fire's two are answered at once");
            Assert.Greater(head, other);
            Assert.AreEqual((2, 2), (f.Woken, f.Chased));
            Assert.AreEqual(1, all.Count(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat && Math.Abs(e.Amount - 12 * Might(f)) < 1e-6));
        }

        /// <summary>And with the bell: it sits on that head, however many small ones stand there who would run off with it.</summary>
        [Test]
        public void WellDoneTheBellSitsOnThatHead([Values(RoadKits.Mossling, RoadKits.Revenant, RoadKits.Lurker)] int big)
        {
            var f = Against(team: new[] { Stone, Bow, Hare }, who: new[] { (RoadKits.Tadpole, 6), (big, 1) });
            (He(f).Fork, He(f).Arm) = (1, 1);
            var b = Put(f, Big(f), 80);
            foreach (var u in Small(f)) Put(f, u, 60 + 8 * u.Id % 40);
            Tough(f.Foes);
            Rears(f, b, .42);
            f.Events.Clear();
            Use(f, 1, Bow);
            RoadUnit under = null;
            bool sat = false, carried = false;
            var all = Told(f, 4, () =>
            {
                if (He(f).Leap != null) under = f.HeadUnder(He(f).Leap) ?? under;
                foreach (var o in f.Bells) { sat |= o.On == b.Id; carried |= o.Under.Count > 0; }
            });
            Assert.AreEqual((1, 1, 1), (f.Broken, f.Woken, f.Chased));
            Assert.AreSame(b, under, "he is drawn coming down on its head");
            Assert.AreEqual((true, false), (sat, carried));
            Assert.AreEqual(12 * Might(f), all.Single(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat).Amount, 1e-6);
        }

        [Test]
        public void AWallInTheLastMomentIsWellDoneToo()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1) });
            He(f).Fork = 1;
            var b = Put(f, Big(f), 60);
            b.Hp = b.MaxHp = 1e5;
            Rears(f, b, .2);
            Use(f, 1, Stone);
            var all = Told(f, 4);
            Assert.AreEqual((1, 1), (f.Woken, f.Chased));
            Assert.AreEqual(12 * Might(f), all.Last(e => e.Cue == RoadCue.Hurt && e.Who == b.Id && e.By == He(f).Seat).Amount, 1e-6);
        }

        [Test]
        public void WithThreeJoinedTwoLittleOnesLeapAlong([Values] bool chase, [Values] bool around, [Values(0, 1)] int arm)
        {
            foreach (int size in new[] { 2, 3 })
            {
                var f = Against(around, who: new[] { (RoadKits.Tadpole, 30) });
                He(f).Fork = 2;
                He(f).Arm = arm;
                foreach (var u in Crowd(f, around ? 60 : 40, around ? 5 : 26)) u.Hp = u.MaxHp = 1e6;
                f.Events.Clear();
                Use(f, size, chase ? Fire : Hare);
                var all = Told(f, 1.6);
                Assert.AreEqual(size == 3 ? 2 : 0, all.Count(e => e.Cue == RoadCue.Stamped && e.Look == RoadLook.Little));
                Assert.AreEqual(0, f.Littles.Count);
                foreach (var g in all.Where(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat).GroupBy(e => e.Who)) Assert.AreEqual(1, g.Count(), "nobody twice");
                if (size == 3 && !around) Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Hurt && e.By == He(f).Seat && e.Look == RoadLook.Stamp), "theirs are stamps with the bell too");
            }
        }

        // --- The row, the tree, the training road ---

        [Test]
        public void WhenHeIsNewAnotherOnesThreeLieThereFirst()
        {
            for (int seed = 1; seed < 6; seed++)
            {
                var f = new RoadFight(new[] { RoadKits.Stone, RoadKits.Fire, RoadKits.Hare }, RoadKits.Road[3], seed, fresh: Hare);
                Assert.AreEqual(7, f.Row.Count);
                Assert.AreNotEqual(Hare, f.Heroes[f.Leader].Kind, "he never leads");
                Assert.IsTrue(f.Row.Take(3).All(b => b.Seat == f.Leader));
                Assert.AreEqual((0, 3), f.PieceAt(0));
                Assert.IsTrue(f.Row.Exists(b => f.Heroes[b.Seat].Kind == Hare), "and one of his");
            }
        }

        [Test]
        public void HalfTheRowIsNeverHis()
        {
            foreach (var a in RoadKits.All)
                foreach (var b in RoadKits.All)
                    if (a != b && a.Kind != Hare && b.Kind != Hare)
                        Assert.AreNotEqual(Hare, new[] { a, b, RoadKits.Hare }[RoadKits.Leader(new[] { a, b, RoadKits.Hare })].Kind);
        }

        [Test]
        public void OnTheTrainingRoadHeShowsAllOfIt([Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size, [Values(0, 1, 2)] int pick, [Values(0, 2)] int fork)
        {
            var f = RoadFight.ForYard();
            f.Full();
            f.Enter(Hare, 6, arm, pick, Start, fork);
            for (int i = 0; i < 120; i++) f.Step(Tick);
            double hp = f.Foes.Sum(u => Math.Max(0, u.Hp));
            f.Events.Clear();
            f.Cast(size);
            var all = new List<RoadEvent>();
            for (int i = 0; i < 150; i++)
            {
                f.Step(Tick);
                all.AddRange(f.Events);
                f.Events.Clear();
                var l = f.Stands.Leap;
                if (l != null) Assert.LessOrEqual(l.X, f.Stands.X + 44 + 300 + 1e-6, "beside the page, not behind it");
            }
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Hurt && e.By == f.Stands.Seat));
            Assert.IsNull(f.Stands.Leap);
            // Another one comes there in the middle of it: nothing of it stays.
            f.Cast(size);
            for (int i = 0; i < 22; i++) f.Step(Tick);
            f.Enter(Stone, 0, 0, 0);
            Assert.IsTrue(f.Bells.Count == 0 && f.Littles.Count == 0 && f.Shots.Count == 0 && f.Foes.All(u => u.Flat == 0 && u.Hooded == 0 && !u.Belled));
            Assert.IsNull(f.Heroes.Find(h => h.Kind == Hare).Leap);
        }

        /// <summary>He among any two others, in every fight, with whatever he may hold: it ends, and nobody is lost on the way.</summary>
        [Test]
        public void WithAnyTwoOthersEveryFightComesToAnEnd([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)] int fight)
        {
            var others = RoadKits.All.Where(k => k.Kind != Hare).ToArray();
            int n = 0, chased = 0;
            for (int i = 0; i < others.Length; i++)
                for (int j = i + 1; j < others.Length; j++)
                {
                    if (++n % 3 != fight % 3) continue;
                    int[] arms = Each(n % 2), picks = Each(n / 2 % 3), forks = Each((n + fight) % 3);
                    var f = new RoadFight(new[] { others[i], others[j], RoadKits.Hare }, RoadKits.At(fight), n, Each(Math.Min(9, fight + 1)), arms, picks: picks, forks: forks) { Safe = true };
                    var hand = new Random(n * 13 + fight);
                    double next = .5;
                    int fell = 0;
                    var h = He(f);
                    for (int s = 0; s < 60 * 150 && !f.Won; s++)
                    {
                        f.Step(Tick);
                        if (f.Time >= next && f.Row.Count > 0) { next = f.Time + .35 + hand.NextDouble() * .7; f.Play(f.Row[hand.Next(f.Row.Count)].Id); }
                        fell += f.Events.Count(e => e.Cue == RoadCue.Fall && f.Heroes.TrueForAll(o => o.Id != e.Who));
                        f.Events.Clear();
                        Assert.IsFalse(double.IsNaN(h.Gx) || double.IsNaN(h.Gz) || Math.Abs(h.Gx - h.X) > 2500);
                        foreach (var b in f.Bells) foreach (var u in b.Under) Assert.IsFalse(f.Foes.Contains(u) || u.Down);
                    }
                    Assert.IsTrue(f.Won, $"{others[i].Kind}, {others[j].Kind} in fight {fight + 1}");
                    Assert.AreEqual(f.Fell, fell, "each falls once");
                    // (Whoever only ever presses single blocks never wakes him.)
                    chased += f.Chased;
                }
            Assert.Greater(chased, 5);
        }
    }
}
