using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The heroes' road (RoadFight, 2026-12-23): the row, the three skills and the moment for each of them (2026-12-24).
    /// Whether it is fun, no test says.</summary>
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

        const int Bow = 0, Fire = 1, Stone = 6;
        const double Tick = 1 / 60.0;

        static int[] Made(int bow, int fire, int stone)
        {
            var s = new int[RoadKits.Kinds];
            s[Bow] = bow; s[Fire] = fire; s[Stone] = stone;
            return s;
        }

        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) f.Step(Tick); }

        /// <summary>A fight against these alone, the heroes' own blows held back: what a block does is all that happens.</summary>
        static RoadFight Against(int[] steps, params (int kind, int many)[] who)
        {
            var f = new RoadFight(stop: new RoadStop { Waves = new[] { who } }, seed: 3, steps: steps);
            foreach (var h in f.Heroes) h.Cool = 999;
            Run(f, .3);
            Assert.AreEqual(who.Sum(w => w.many), f.Foes.Count, "they have come");
            return f;
        }

        static double Line(RoadFight f) => f.Front.X + f.Front.Wide;

        /// <summary>One hero's block of this size, used now.</summary>
        static int Use(RoadFight f, int seat, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat, Round = size == RoadFight.Round });
            foreach (var h in f.Heroes) h.Cool = 999;
            return f.Play(id);
        }

        // --- A press goes off in the same moment ---

        [Test]
        public void APressGoesOffAtOnceWhateverHeIsAt()
        {
            for (int seat = 0; seat < 3; seat++)
            {
                var f = new RoadFight(seed: 4) { Safe = true };
                // In the middle of his own blow.
                for (int i = 0; i < 900 && f.Heroes[seat].Doing != RoadAct.Blow; i++) f.Step(Tick);
                Assert.AreEqual(RoadAct.Blow, f.Heroes[seat].Doing, "hero " + seat);
                f.Shots.Clear();
                f.Events.Clear();
                f.Row.Clear();
                f.Row.Add(new RoadBlock { Id = 9000, Seat = seat });
                Assert.AreEqual(1, f.Play(9000));
                Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Act && e.Who == f.Heroes[seat].Id), "in the call itself");
                if (seat == 0) Assert.Greater(f.Wall, 0); else Assert.AreEqual(1, f.Shots.Count, "hero " + seat);
            }
        }

        [Test]
        public void TwoPressesInARowBothGoOff()
        {
            var f = Against(null, (RoadKits.Sprout, 8));
            Use(f, 1, 1);
            Use(f, 1, 1);
            Use(f, 2, 1);
            Assert.AreEqual(3, f.Shots.Count);
        }

        // --- They come running ---

        [Test]
        public void TheNextWaveComesWhenHalfOfTheLastOneIsDown()
        {
            var f = new RoadFight(seed: 2) { Safe = true };
            Run(f, .3);
            Assert.AreEqual(1, f.Waves);
            Run(f, 1);
            Assert.AreEqual(1, f.Waves);
            foreach (var e in f.Foes.Take(f.Foes.Count / 2 + 1)) e.Down = true;
            f.Step(Tick);
            Assert.AreEqual(2, f.Waves);
            // And by itself, or a slow one would wait for ever.
            Run(f, 6);
            Assert.GreaterOrEqual(f.Waves, 3);
        }

        [Test]
        public void EveryFightOfTheRoadComesToItsEnd()
        {
            for (int i = 0; i < RoadKits.Road.Length; i++)
            {
                var f = new RoadFight(stop: RoadKits.Road[i], seed: 7, steps: Made(12, 12, 12)) { Safe = true };
                for (int n = 0; n < 240 * 60 && !f.Won; n++)
                {
                    f.Step(Tick);
                    if (n % 30 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
                    f.Events.Clear();
                }
                Assert.IsTrue(f.Won, "fight " + (i + 1));
                Assert.AreEqual(1, f.Done);
                Assert.Greater(f.Paper, 20);
                Assert.IsTrue(f.Foes.All(e => e.Down));
                bool giant = RoadKits.Foes[RoadKits.Road[i].Face].Boss;
                Assert.AreEqual(i % 5 == 4, giant, "a giant stands at the end of every five");
                Assert.AreEqual(giant, f.Boss != null);
            }
        }

        // --- Stone: the wall and the ring ---

        /// <summary>A big one alone, drawing back right before them.</summary>
        static (RoadFight f, RoadUnit big) Ringed(int kind, double left, int[] steps = null, bool first = false)
        {
            var f = Against(steps, (kind, 1));
            var big = f.Foes[0];
            if (!first)
            {
                // The very first blow is a lesson of its own: here it has been.
                big.X = Line(f) + big.Wide + 40;
                for (int i = 0; i < 1200 && f.Smashes == 0; i++) f.Step(Tick);
                Assert.AreEqual(1, f.Smashes);
                foreach (var h in f.Heroes) h.Hp = h.MaxHp;
                big.Hp = big.MaxHp;
            }
            for (int i = 0; i < 1800 && !(big.Big && !big.Struck && big.Wind * (1 - big.Gather) <= left); i++) f.Step(Tick);
            Assert.IsTrue(big.Big && !big.Struck, "his ring closes");
            Assert.AreSame(big, f.Closing);
            f.Events.Clear();
            foreach (var h in f.Heroes) h.Hp = h.MaxHp;
            return (f, big);
        }

        [Test]
        public void AHeavyBlowFallsOnAllThree()
        {
            var (f, big) = Ringed(RoadKits.Mossling, .3);
            Run(f, .5);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp - big.Heavy, h.Hp, .01, "hero " + h.Seat);
        }

        [Test]
        public void AWallInTheLastMomentHoldsItAndSendsHimBack()
        {
            var (f, big) = Ringed(RoadKits.Mossling, .4);
            double hp = big.Hp, x = big.X;
            Use(f, 0, 1);
            Run(f, .5);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
            Assert.AreEqual(1, f.Sent);
            Assert.AreEqual(1, f.Walled);
            Assert.Less(big.Hp, hp - 200);
            Run(f, .6);
            Assert.IsTrue(big.Down, "a mossling of the first fights does not get up again");
            Assert.Greater(big.X, x + 250);
        }

        [Test]
        public void AWallRaisedTooEarlyWaitsForTheBlowAndOnlyHoldsIt()
        {
            var (f, big) = Ringed(RoadKits.Mossling, 1.1);
            double hp = big.Hp;
            Use(f, 0, 1);
            Run(f, .8);
            Assert.AreEqual(1, f.Smashes, "it has not fallen yet");
            Assert.Greater(f.Wall, 0, "past its half second it still stands for him");
            Run(f, .5);
            Assert.AreEqual(2, f.Smashes);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
            Assert.AreEqual(0, f.Sent);
            Assert.AreEqual(hp, big.Hp, .01);
            Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Crumbled));
            Assert.AreEqual(0, f.Wall);
        }

        [Test]
        public void AgainstTheVeryFirstBlowAnyWallIsInTime()
        {
            var (f, _) = Ringed(RoadKits.Mossling, 1.2, first: true);
            Use(f, 0, 1);
            Run(f, 1.6);
            Assert.AreEqual(1, f.Smashes);
            Assert.AreEqual(1, f.Sent);
        }

        [Test]
        public void AGiantsBlowTakesThreeJoined()
        {
            for (int size = 1; size <= 3; size++)
            {
                var (f, big) = Ringed(RoadKits.Thornheart, .3);
                Use(f, 0, size);
                Run(f, .35);
                double through = big.Heavy * (1 - size / 3.0);
                Assert.AreEqual(f.Heroes[2].MaxHp - through, f.Heroes[2].Hp, .01, "joined: " + size);
                Assert.AreEqual(size == 3 ? 1 : 0, f.Walled);
                Assert.IsFalse(big.Down);
            }
        }

        [Test]
        public void TwoWallsOneAfterTheOtherAreAsThickAsTheTwoTogether()
        {
            var (f, _) = Ringed(RoadKits.Thornheart, 1);
            Use(f, 0, 1);
            Run(f, .2);
            Use(f, 0, 2);
            Assert.AreEqual(3, f.WallSize);
            Run(f, 1);
            Assert.AreEqual(1, f.Walled);
        }

        [Test]
        public void WhoeverHeFliesIntoGoesDown()
        {
            var f = Against(null, (RoadKits.Mossling, 1), (RoadKits.Sprout, 6));
            var big = f.Foes[0];
            for (int i = 0; i < 1200 && !(big.Big && big.Wind * (1 - big.Gather) <= .3); i++) f.Step(Tick);
            int up = f.Foes.Count(e => e.Of.Small && !e.Down && e.X > big.X);
            for (int i = 0; i < 6; i++) f.Foes[1 + i].X = big.X + 60 + 30 * i;
            Use(f, 0, 1);
            Run(f, 1.2);
            Assert.AreEqual(1, f.Sent);
            Assert.GreaterOrEqual(f.Foes.Count(e => e.Of.Small && e.Down), 5, "standing behind him before: " + up);
        }

        [Test]
        public void WhileTheWallStandsNoSmallOneHurtsThem()
        {
            var f = Against(null, (RoadKits.Sprout, 8));
            Run(f, 3);
            double hp = f.Heroes[0].Hp;
            Assert.Less(hp, f.Heroes[0].MaxHp, "they bite");
            Use(f, 0, 3);
            Run(f, RoadFight.WallTime[2] - .05);
            Assert.AreEqual(hp, f.Heroes[0].Hp, .01);
            Run(f, .2);
            Assert.AreEqual(0, f.Wall);
        }

        [Test]
        public void HisRoundBlockHoldsEverythingForThreeSeconds()
        {
            var (f, _) = Ringed(RoadKits.Thornheart, 1.5, Made(0, 0, 1));
            Use(f, 0, RoadFight.Round);
            Run(f, 2.4);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(1, f.Sent);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
            Run(f, 1);
            Assert.AreEqual(0, f.Wall);
        }

        [Test]
        public void OnlyOneRingClosesAtATimeAndThenThereIsABreath()
        {
            var f = Against(null, (RoadKits.Mossling, 4));
            f.Safe = true;
            double over = -9;
            RoadUnit last = null;
            int rings = 0;
            for (int i = 0; i < 40 * 60; i++)
            {
                f.Step(Tick);
                var closing = f.Foes.Where(e => e.Big && !e.Struck).ToList();
                Assert.LessOrEqual(closing.Count, 1);
                if (closing.Count == 1 && last == null) { rings++; Assert.GreaterOrEqual(f.Time - over, f.Stop.Calm - .05, "a breath between two"); }
                if (closing.Count == 0 && last != null) over = f.Time;
                last = closing.FirstOrDefault();
            }
            Assert.Greater(rings, 5);
        }

        // --- Fire: the crowd ---

        [Test]
        public void OneBallTakesTwoOnTheRunAndAWholePackOnceItStands()
        {
            int Fallen(double wait)
            {
                var f = Against(null, (RoadKits.Sprout, 12));
                f.Safe = true;
                while (f.Foes[0].X > Line(f) + 520) f.Step(Tick);
                Run(f, wait);
                Use(f, 1, 1);
                Run(f, 1.5);
                return f.Foes.Count(e => e.Down);
            }
            Assert.That(Fallen(0), Is.InRange(1, 4), "they come running, far apart");
            Assert.GreaterOrEqual(Fallen(7), 11, "they stand close, one sets the next alight");
        }

        [Test]
        public void ItsChainGoesFromOneToTheNext()
        {
            var f = Against(null, (RoadKits.Sprout, 12));
            f.Safe = true;
            Run(f, 8);
            f.Events.Clear();
            Use(f, 1, 1);
            Run(f, 1.5);
            var pops = f.Events.Where(e => e.Cue == RoadCue.Pop).Select(e => e.Size).ToList();
            Assert.GreaterOrEqual(pops.Count, 11);
            Assert.Greater(pops.Max(), 1, "the later ones know how many went before them");
            // What the skill does itself and what its dead do is told apart: the number over a big one is the one its line says.
            f = Against(null, (RoadKits.Mossling, 1), (RoadKits.Sprout, 9));
            f.Safe = true;
            Run(f, 8);
            f.Events.Clear();
            Use(f, 1, 1);
            Run(f, 1.5);
            var hits = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.Who == f.Foes[0].Id && e.By == 1 && e.Size > 0).ToList();
            Assert.AreEqual(RoadFight.Does(1, 1, f.Heroes[1].Might), hits.Where(e => !e.Burst).Sum(e => e.Amount), 1e-6);
            Assert.IsTrue(hits.Exists(e => e.Burst));
        }

        [Test]
        public void WhatIsShownIsHit()
        {
            foreach (int seat in new[] { 1, 2 })
            {
                var f = Against(null, (RoadKits.Sprout, 9), (RoadKits.Mossling, 1));
                f.Safe = true;
                Run(f, 2.4);
                f.Row.Clear();
                f.Row.Add(new RoadBlock { Id = 9000, Seat = seat });
                var shown = f.Aim(9000);
                Assert.IsNotEmpty(shown);
                f.Events.Clear();
                f.Play(9000);
                Run(f, 1.2);
                var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == seat && e.Size > 0).Select(e => e.Who).Distinct().ToList();
                CollectionAssert.IsSubsetOf(shown, hit, "hero " + seat);
            }
        }

        [Test]
        public void HisSunBurnsEverybodyInThePicture()
        {
            var f = Against(Made(0, 1, 0), (RoadKits.Bandit, 5));
            f.Safe = true;
            foreach (var e in f.Foes) e.Hp = e.MaxHp = 9000;
            f.Foes[4].X = Line(f) + RoadFight.View + 900;
            for (int i = 0; i < 4; i++) f.Foes[i].X = Line(f) + 200 + 150 * i;
            f.Events.Clear();
            Use(f, 1, RoadFight.Round);
            Run(f, .5);
            CollectionAssert.AreEquivalent(f.Foes.Take(4).Select(e => e.Id), f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 1).Select(e => e.Who));
        }

        // --- Ranger: the big one ---

        [Test]
        public void HisArrowBreaksTheRing()
        {
            var (f, big) = Ringed(RoadKits.Mossling, .8);
            Use(f, 2, 1);
            Run(f, 1.2);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Smashes, "that blow never fell");
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
            Assert.IsFalse(big.Down);
        }

        [Test]
        public void AGiantsRingBreaksOnlyUnderThreeJoined()
        {
            for (int size = 1; size <= 3; size++)
            {
                var (f, _) = Ringed(RoadKits.Thornheart, 1);
                Use(f, 2, size);
                Run(f, .9);
                Assert.AreEqual(size == 3 ? 1 : 0, f.Broken, "joined: " + size);
            }
        }

        [Test]
        public void HisArrowsGoToTheOneWhoDrawsBackElseToTheNearestBigOne()
        {
            var f = Against(null, (RoadKits.Mossling, 2), (RoadKits.Sprout, 4));
            f.Safe = true;
            for (int i = 0; i < 1200 && f.Closing == null; i++) f.Step(Tick);
            f.Closing.Hp = 100;
            f.Row.Clear();
            f.Row.Add(new RoadBlock { Id = 9000, Seat = 2 });
            CollectionAssert.AreEqual(new[] { f.Closing.Id }, f.Aim(9000), "though the other one has more");
            var other = f.Foes.First(e => !e.Of.Small && e != f.Closing);
            other.X = Line(f) + 500;
            var near = f.Closing;
            for (int i = 0; i < 1200 && f.Closing != null; i++) f.Step(Tick);
            other.X = near.X + 300;
            CollectionAssert.AreEqual(new[] { near.Id }, f.Aim(9000), "the wounded one before him, not the whole one behind it");
            near.meant = 999;
            CollectionAssert.AreEqual(new[] { other.Id }, f.Aim(9000), "what flies already fells that one");
        }

        [Test]
        public void ThreeOfHisShowEverybodyTheyWillHit()
        {
            var f = Against(null, (RoadKits.Sprout, 12));
            f.Safe = true;
            for (int i = 0; i < 12; i++) f.Foes[i].X = Line(f) + 200 + 40 * i;
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9000 + i, Seat = 2 });
            var shown = f.Aim(9000);
            Assert.AreEqual(8, shown.Count, "eight arrows, eight small ones");
            CollectionAssert.AreEqual(shown, f.Aim(9000), "looking changes nothing");
            f.Play(9000);
            Run(f, 1);
            CollectionAssert.AreEquivalent(shown, f.Foes.Where(e => e.Down).Select(e => e.Id));
        }

        [Test]
        public void ArrowsAreNotLostOnOneWhoFliesToHisEnd()
        {
            var f = Against(null, (RoadKits.Mossling, 1), (RoadKits.Sprout, 8));
            f.Safe = true;
            var big = f.Foes[0];
            for (int i = 0; i < 1200 && !(big.Big && big.Wind * (1 - big.Gather) <= .2); i++) f.Step(Tick);
            // Too far for him to fly into them.
            for (int i = 1; i < f.Foes.Count; i++) f.Foes[i].X = Line(f) + 700 + 12 * i;
            Use(f, 0, 1);
            Use(f, 2, 3);
            Run(f, .25);
            Assert.AreEqual(1, f.Sent);
            Assert.IsFalse(big.Down, "he still flies");
            Run(f, 1);
            Assert.IsTrue(big.Down);
            Assert.GreaterOrEqual(f.Foes.Count(e => e.Of.Small && e.Down), 4, "the arrows went on to the others");
        }

        [Test]
        public void ARingAlwaysTakesLongEnoughToBeAnswered()
        {
            foreach (int kind in new[] { RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker })
            {
                var f = Against(null, (kind, 1));
                f.Safe = true;
                f.Foes[0].X = Line(f) + f.Foes[0].Wide + 90;
                for (int i = 0; i < 600 && f.Closing == null; i++) f.Step(Tick);
                Assert.IsNotNull(f.Closing, "it draws back from near by too");
                double from = f.Time;
                while (f.Smashes == 0 && f.Time < from + 5) f.Step(Tick);
                Assert.GreaterOrEqual(f.Time - from, 1.15, "kind " + kind);
            }
        }

        /// <summary>So long each big one stood still at most while it was still far off, seconds; `rears`: how often each drew back.</summary>
        static double Stills(RoadFight f, double seconds, System.Collections.Generic.Dictionary<int, int> rears = null, bool plays = false)
        {
            var (at, since) = (new System.Collections.Generic.Dictionary<int, double>(), new System.Collections.Generic.Dictionary<int, double>());
            double most = 0;
            for (int i = 0; i < seconds * 60 && !f.Won && !f.Lost; i++)
            {
                f.Step(Tick);
                foreach (var e in f.Events) if (e.Cue == RoadCue.Rear && rears != null) rears[e.Who] = (rears.TryGetValue(e.Who, out int n) ? n : 0) + 1;
                f.Events.Clear();
                if (plays && i % 60 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 60 * 7 % f.Row.Count].Id);
                if (f.Front == null) break;
                double line = f.Around ? RoadFight.Start + RoadFight.Hold : Line(f);
                foreach (var e in f.Foes)
                {
                    bool still = at.TryGetValue(e.Id, out double x) && System.Math.Abs(x - e.X) < 1e-6 && !e.Down && e.Of.HeavyEvery > 0 && e.Doing == RoadAct.None && e.Ice <= 0 && e.Air <= 0 && e.X - e.Wide - line > 330;
                    if (!still) since[e.Id] = f.Time;
                    most = System.Math.Max(most, f.Time - since[e.Id]);
                    at[e.Id] = e.X;
                }
            }
            return most;
        }

        /// <summary>Two big ones stand before the three, a third one has not charged yet: until 2026-12-26 the two took every turn between them, and he stood far off until
        /// the end of the fight (the designer's "This guy stuck for some reason").</summary>
        [Test]
        public void EveryBigOneGetsItsTurnAndCreepsNearerUntilThen([Values(false, true)] bool around)
        {
            foreach (int kind in new[] { RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker })
            {
                var f = new RoadFight(stop: new RoadStop { Around = around, Waves = new[] { new[] { (kind, 3) } } }, seed: 3) { Safe = true };
                foreach (var h in f.Heroes) h.Cool = 1e9;
                Run(f, .3);
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 1e9;
                double line = around ? RoadFight.Start + RoadFight.Hold : Line(f);
                for (int i = 0; i < 2; i++) f.Foes[i].X = line + f.Foes[i].Wide + 60 + 150 * i;
                f.Foes[2].X = line + f.Foes[2].Wide + (around ? 700 : 1090);
                var rears = f.Foes.ToDictionary(e => e.Id, e => 0);
                Assert.Less(Stills(f, 60, rears), .1, "kind " + kind + ": nobody stands still far off");
                Assert.GreaterOrEqual(rears.Values.Min(), 4, "kind " + kind + ": everybody has his turn");
                Assert.LessOrEqual(rears.Values.Max() - rears.Values.Min(), 1, "kind " + kind + ": one after the other");
            }
        }

        /// <summary>The fifth big one stands farther back than any strikes from otherwise: until that day it never did.</summary>
        [Test]
        public void TheFifthInTheQueueHasItsTurnToo([Values(RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker, RoadKits.Revenant)] int kind)
        {
            var f = new RoadFight(stop: new RoadStop { Waves = new[] { new[] { (kind, 6) } } }, seed: 3) { Safe = true };
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .3);
            foreach (var e in f.Foes) e.Hp = e.MaxHp = 1e9;
            var rears = f.Foes.ToDictionary(e => e.Id, e => 0);
            Stills(f, 90, rears);
            Assert.GreaterOrEqual(rears.Values.Min(), 3, string.Join(" ", rears.Values));
            Assert.LessOrEqual(rears.Values.Max() - rears.Values.Min(), 2, "one after the other: " + string.Join(" ", rears.Values));
        }

        /// <summary>(The Lurker may: a second long it is dizzy after its lap. The coats wait in their queue: ClimbRoadOwnTests.)</summary>
        [Test]
        public void NobodyStandsStillFarOffInAnyOfTheTen([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 21, 22)] int number)
        {
            var stop = RoadClimbs.Stop(number % 10, number / 10);
            for (int seed = 1; seed <= 4; seed++) Assert.Less(Stills(new RoadFight(stop: stop, seed: seed, steps: Enumerable.Repeat(stop.Level - 1, RoadKits.Kinds).ToArray()), 120, plays: true), 1.1, "seed " + seed);
        }

        [Test]
        public void ItsRingClosesNoFasterForHavingCreptNearer()
        {
            var f = Against(null, (RoadKits.Mossling, 2));
            f.Safe = true;
            var (near, far) = (f.Foes[0], f.Foes[1]);
            near.X = Line(f) + near.Wide + near.Of.Reach;
            far.X = Line(f) + far.Wide + 1090;
            for (int i = 0; i < 60 && f.Closing == null; i++) f.Step(Tick);
            Assert.AreSame(near, f.Closing);
            double from = far.X;
            for (int i = 0; i < 600 && f.Closing != far; i++) f.Step(Tick);
            Assert.IsTrue(f.Closing == far && far.Rams, "it charges");
            Assert.Greater(from - far.X, 150, "it has come nearer meanwhile");
            Assert.AreEqual((1090 - far.Of.Reach) / far.Of.Charge, far.Wind, .03, "as long as from where it came into the picture");
        }

        /// <summary>So near after long creeping that it draws back where it is; or thrown back again and again, so that it has crept the same way twice.</summary>
        [Test]
        public void NorAnyOtherThanFromWhereItCameIn([Values(200, 700)] int now)
        {
            var f = Against(null, (RoadKits.Mossling, 2));
            f.Safe = true;
            var (near, far) = (f.Foes[0], f.Foes[1]);
            near.X = Line(f) + near.Wide + near.Of.Reach;
            far.X = Line(f) + far.Wide + 1090;
            for (int i = 0; i < 60 && f.Closing == null; i++) f.Step(Tick);
            Assert.AreSame(near, f.Closing);
            far.X = Line(f) + far.Wide + now;
            far.crept = 1000;
            for (int i = 0; i < 600 && f.Closing != far; i++) f.Step(Tick);
            Assert.AreEqual(now > 330, far.Rams);
            Assert.AreEqual((1090 - far.Of.Reach) / far.Of.Charge, far.Wind, .03);
        }

        [Test]
        public void WhoeverWaitsLongStillHasAWayToRun([Values(false, true)] bool around)
        {
            foreach (int kind in new[] { RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker })
            {
                var f = new RoadFight(stop: new RoadStop { Around = around, Waves = new[] { new[] { (kind, 3) } } }, seed: 3) { Safe = true };
                foreach (var h in f.Heroes) h.Cool = 1e9;
                Run(f, .3);
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 1e9;
                double line = around ? RoadFight.Start + RoadFight.Hold : Line(f);
                for (int i = 0; i < 2; i++) f.Foes[i].X = line + f.Foes[i].Wide + 60 + 150 * i;
                var last = f.Foes[2];
                last.X = line + last.Wide + (around ? 700 : 1090);
                for (int i = 0; i < 30 * 60 && f.Closing != last; i++) f.Step(Tick);
                Assert.IsTrue(last.Rams, "kind " + kind + ": it charges");
                Assert.Greater(last.run, last.Of.Speed * 1.5, "kind " + kind + ": and that is no walk");
            }
        }

        [Test]
        public void NobodyStandsThereWithEmptyHandsWhenARingCloses()
        {
            foreach (int only in new[] { -1, 1 })
            {
                var f = Against(null, (RoadKits.Mossling, 1));
                f.Safe = true;
                for (int i = 0; i < 1200 && f.Closing == null; i++)
                {
                    f.Row.Clear();
                    if (only >= 0) f.Row.Add(new RoadBlock { Id = 9000, Seat = only });
                    f.Step(Tick);
                }
                Run(f, .3);
                Assert.IsTrue(f.Row.Exists(b => f.Heroes[b.Seat].Kind == Stone), "a block of Stone's is there at once");
                Assert.Less(f.Closing.Gather, .5);
            }
        }

        [Test]
        public void TwoBigOnesDoNotStandInEachOther()
        {
            var f = Against(null, (RoadKits.Toad, 2));
            f.Safe = true;
            foreach (var e in f.Foes) { e.X = Line(f) + 150; e.HeavyIn = 99; }
            Run(f, 2);
            Assert.Greater(System.Math.Abs(f.Foes[0].X - f.Foes[1].X), 60);
        }

        [Test]
        public void EveryFightButTheFirstDealsItsOwnRow()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var f = new RoadFight(stop: RoadKits.Road[1], seed: seed);
                Assert.AreEqual(7, f.Row.Count);
                for (int s = 0; s < 3; s++) Assert.IsTrue(f.Row.Exists(b => b.Seat == s), "somebody of each");
                seen.Add(string.Join("", f.Row.Select(b => b.Seat)));
            }
            Assert.Greater(seen.Count, 6);
        }

        [Test]
        public void WhoFellLastStillBursts()
        {
            var f = Against(null, (RoadKits.Sprout, 1));
            f.Foes[0].X = Line(f) + 200;
            Use(f, 1, 1);
            int pops = 0;
            for (int i = 0; i < 60; i++) { f.Step(Tick); pops += f.Events.Count(e => e.Cue == RoadCue.Pop); f.Events.Clear(); }
            Assert.IsTrue(f.Won);
            Assert.AreEqual(1, pops);
        }

        [Test]
        public void HisRoundBlockComesWithHisOwnBlocks()
        {
            var f = Against(Made(1, 0, 0), (RoadKits.Mossling, 1));
            f.Safe = true;
            var bow = f.Heroes[2];
            Assert.AreEqual(3 / 4.0, f.Near(bow), .01, "the first one is nearly there");
            Assert.AreEqual(0, f.Near(f.Heroes[1]), "no step, no round block");
            Use(f, 2, 1);
            Assert.AreEqual(1, f.Near(bow), "it is on its way");
        }

        [Test]
        public void TheGreatArrowTakesTheNextOneWhenTheFirstFallsOnTheWay()
        {
            var f = Against(Made(1, 0, 0), (RoadKits.Bandit, 2));
            f.Safe = true;
            RoadUnit big = f.Foes[0], next = f.Foes[1];
            big.Hp = big.MaxHp = 500;
            next.Hp = next.MaxHp = 400;
            big.X = Line(f) + 700;
            next.X = Line(f) + 420;
            Use(f, 2, RoadFight.Round);
            Assert.AreEqual(1, f.Shots.Count, "it flies");
            big.Down = true;
            Run(f, .6);
            var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 2).ToList();
            Assert.AreEqual(1, hit.Count);
            Assert.AreEqual(next.Id, hit[0].Who);
        }

        [Test]
        public void TwoAndThreeAreTheSameSkillBigger()
        {
            foreach (int seat in new[] { 1, 2 })
            {
                double before = 0;
                for (int size = 1; size <= 3; size++)
                {
                    var f = Against(null, (RoadKits.Bandit, 6));
                    f.Safe = true;
                    foreach (var e in f.Foes) e.Hp = e.MaxHp = 5000;
                    for (int i = 0; i < 6; i++) f.Foes[i].X = Line(f) + 260 + 80 * i;
                    Use(f, seat, size);
                    Run(f, 1);
                    Assert.Greater(f.Heroes[seat].Dealt, before * 1.8, $"hero {seat}, {size} joined");
                    before = f.Heroes[seat].Dealt;
                }
            }
            for (int i = 1; i < 4; i++) Assert.Greater(RoadFight.WallTime[i], RoadFight.WallTime[i - 1]);
        }

        // --- The round blocks ---

        [Test]
        public void ARoundBlockComesOnlyToAMaskMadeStronger()
        {
            for (int stone = 0; stone < 2; stone++)
            {
                var f = new RoadFight(seed: 4, steps: Made(0, 0, stone)) { Safe = true };
                f.Play(f.Row.Find(b => b.Seat == 0).Id);
                f.Play(f.Row.Find(b => b.Seat == 2).Id);
                Run(f, 2.5);
                var round = f.Row.FindAll(b => b.Round);
                Assert.AreEqual(stone, round.Count, "his first one comes with the first block of his that is used");
                foreach (var b in round) Assert.AreEqual(0, b.Seat);
            }
        }

        [Test]
        public void EnoughOfHisOwnBlocksBringTheNextRoundOne()
        {
            // A crowd that never ends: only the blocks are counted.
            var f = new RoadFight(stop: new RoadStop { Waves = new[] { new[] { (RoadKits.Bandit, 1) } } }, seed: 4, steps: Made(0, 0, 1)) { Safe = true };
            int used = 0, came = 0;
            for (int i = 0; i < 60 * 60; i++)
            {
                f.Step(Tick);
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 9e9;
                foreach (var e in f.Events) if (e.Cue == RoadCue.Deal && e.Size == RoadFight.Round) came++;
                f.Events.Clear();
                if (i % 40 != 0) continue;
                var b = f.Row.Find(o => o.Slide <= 0);
                bool round = b != null && b.Round;
                int seat = b?.Seat ?? -1, n = b != null ? f.Play(b.Id) : 0;
                if (seat == 0 && !round) used += n;
            }
            int owed = (used + RoadKits.Stone.Calls - 1) / RoadKits.Stone.Calls;
            Assert.Greater(used, 8);
            Assert.That(came, Is.InRange(owed - 1, owed));
        }

        [Test]
        public void ARoundBlockJoinsNobodyAndPartsItsNeighbours()
        {
            var f = Quiet(1);
            f.Row.Clear();
            int id = 1000;
            foreach (bool round in new[] { false, true, true, false, false }) f.Row.Add(new RoadBlock { Id = id++, Seat = 1, Round = round });
            for (int i = 0; i < 3; i++) Assert.AreEqual(1, f.PieceAt(i).size, "place " + i);
            Assert.AreEqual(2, f.PieceAt(3).size);
            Assert.AreEqual(RoadFight.Round, f.Play(1001));
            Assert.AreEqual(RoadFight.Round, f.Play(1002));
            Assert.AreEqual(3, f.PieceAt(0).size, "with the round ones used they come together");
        }

        [Test]
        public void AloneHisRoundBlockTakesMoreOfHisOwn()
        {
            int Came(bool alone)
            {
                var f = new RoadFight(stop: new RoadStop { Waves = new[] { new[] { (RoadKits.Bandit, 1) } } }, seed: 4, steps: Made(0, 0, 1)) { Safe = true };
                if (alone) f.Heroes[1].Down = f.Heroes[2].Down = true;
                int used = 0;
                for (int i = 0; i < 120 * 60 && used < 25; i++)
                {
                    f.Step(Tick);
                    foreach (var e in f.Foes) e.Hp = e.MaxHp = 9e9;
                    if (f.Row.Count == 0) continue;
                    var b = f.Row[0];
                    b.Seat = 0;
                    // Counted by the ones, whatever lies beside it.
                    if (b.Round) f.Row.RemoveAt(0); else if (b.Slide <= 0) used += f.Play(b.Id);
                }
                Run(f, 6);
                return f.Events.Count(e => e.Cue == RoadCue.Deal && e.Size == RoadFight.Round);
            }
            int three = Came(false), one = Came(true);
            Assert.Greater(three, 4);
            Assert.That(one, Is.InRange(1, three / 2), "alone every block is his");
        }

        // --- The end ---

        [Test]
        public void AGiantsFightIsWonWhenHeFallsWhoeverElseStands()
        {
            var f = new RoadFight(stop: RoadKits.Road[4], seed: 2, steps: Made(6, 6, 6)) { Safe = true };
            for (int i = 0; i < 90 * 60 && f.Boss == null; i++) f.Step(Tick);
            Assert.AreEqual(0, f.Done, "he is the measure of it");
            Run(f, 6);
            f.Boss.Hp = 1;
            for (int i = 0; i < 20 * 60 && !f.Won; i++) f.Step(Tick);
            Assert.IsTrue(f.Won);
            Assert.IsTrue(f.Foes.All(e => e.Down));
        }

        [Test]
        public void WhenAllAreDownTheLastBlowComesToRest()
        {
            var (f, big) = Ringed(RoadKits.Mossling, .2);
            foreach (var h in f.Heroes) h.Hp = 1;
            for (int i = 0; i < 120 && !f.Lost; i++) f.Step(Tick);
            Assert.IsTrue(f.Lost);
            Run(f, 1);
            Assert.AreEqual(RoadAct.None, big.Doing);
            Assert.IsFalse(big.Big);
        }

        [Test]
        public void SomebodyDownLeavesTheRow()
        {
            var f = new RoadFight(seed: 6);
            f.Heroes[2].Hp = 1;
            for (int i = 0; i < 60 * 60 && !f.Heroes[2].Down; i++) { f.Heroes[0].Hp = f.Heroes[0].MaxHp; f.Heroes[1].Hp = f.Heroes[1].MaxHp; f.Step(Tick); }
            Assert.IsTrue(f.Heroes[2].Down, "the heavy blow reaches him too");
            Run(f, 4);
            Assert.IsFalse(f.Row.Any(b => b.Seat == 2));
        }

        // --- What stays between two fights ---

        [Test]
        public void WhatFallsStaysWonOrLostAndMakesAMaskStronger()
        {
            var g = new RoadGains();
            var f = new RoadFight(seed: 3, steps: g.Steps);
            f.Play(f.Row[0].Id);
            Run(f, 8);
            foreach (var h in f.Heroes) h.Hp = 1;
            for (int i = 0; i < 90 * 60 && !f.Lost; i++) { foreach (var h in f.Heroes) h.Hp = System.Math.Min(h.Hp, 1); f.Step(Tick); }
            Assert.IsTrue(f.Lost);
            Assert.Greater(f.Paper, 0);
            g.Bank(f, 0);
            Assert.AreEqual(f.Paper, g.Paper, "lost, and still his");
            Assert.AreEqual(0, g.Won);
            Assert.AreEqual(f.Done, g.Best, 1e-9);
            g.Paper = g.Price(Stone) + 3;
            Assert.IsTrue(g.Give(Stone));
            Assert.AreEqual(3, g.Paper);
            Assert.IsFalse(g.Give(Stone), "the next one costs more than what is left");
            Assert.Greater(g.Price(Stone), g.Price(Fire));
            var next = new RoadFight(seed: 3, steps: g.Steps);
            Assert.Greater(next.Heroes[0].Hp, f.Heroes[0].MaxHp);
            Assert.Greater(next.Heroes[0].Might, f.Heroes[0].Might);
            Assert.AreEqual(f.Heroes[1].Might, next.Heroes[1].Might);
        }

        static RoadFight Finished(int stop, bool won)
        {
            var f = new RoadFight(stop: new RoadStop { Waves = new[] { new[] { (RoadKits.Sprout, 4) } } }, seed: 2) { Safe = won };
            Run(f, .5);
            foreach (var e in f.Foes.Skip(won ? 0 : 1)) e.Down = true;
            if (!won) foreach (var h in f.Heroes) h.Down = true;
            f.Step(Tick);
            Assert.AreEqual(won, f.Won);
            Assert.AreEqual(!won, f.Lost);
            return f;
        }

        [Test]
        public void AWonFightOpensTheNextOneAndOnlyThat()
        {
            var g = new RoadGains();
            Assert.AreEqual(0, g.Next);
            g.Bank(Finished(0, false), 0);
            Assert.AreEqual(0, g.Next);
            g.Bank(Finished(0, true), 0);
            Assert.AreEqual(1, g.Won);
            Assert.AreEqual(1, g.Next);
            Assert.AreEqual(0, g.Best, "the next one is a new way");
            // An old one again brings its paper and opens nothing.
            g.Bank(Finished(0, true), 0);
            Assert.AreEqual(1, g.Won);
            for (int i = 1; i < 12; i++) g.Bank(Finished(g.Next, true), g.Next);
            Assert.AreEqual(RoadKits.Road.Length, g.Won);
            Assert.AreEqual(RoadKits.Road.Length - 1, g.Next, "with all of them won, the last one again");
            Assert.AreEqual(14, g.Fights);
        }

        [Test]
        public void AFileFromBeforeKeepsPaperAndLevelsAndItsGiants()
        {
            var g = new RoadGains { Paper = 38, Fights = 3, Giants = 1, Steps = new[] { 1, 1 } };
            g.Mend();
            Assert.AreEqual(38, g.Paper);
            Assert.AreEqual(5, g.Won, "a giant beaten: the five fights up to him are won");
            Assert.AreEqual(5, g.Next);
            Assert.AreEqual(1, g.StepsOf(Fire));
            Assert.AreEqual(0, g.StepsOf(Stone));
            g.Mend();
            Assert.AreEqual(5, g.Won);
        }
    }
}
