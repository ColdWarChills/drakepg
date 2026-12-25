using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The two cards of a hero's third level (RoadPicks.cs, 2026-12-24): what each says it does, where it ends, and what may happen while it is
    /// still under way. Written from the words on the cards, not from the rules.</summary>
    public class ClimbRoadPickTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0, Whole = 9e5;
        static readonly int[] Six = { Stone, Ram, Frost, Fire, Thorn, Bow };

        static int next = 100000;

        static int[] Each(int value) => Enumerable.Repeat(value, MaskClimb.Kinds).ToArray();

        static int[] Of(params (int kind, int value)[] some)
        {
            var r = new int[MaskClimb.Kinds];
            foreach (var (kind, value) in some) r[kind] = value;
            return r;
        }

        static double Line(RoadFight f) => f.Front.X + f.Front.Wide;
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);

        /// <summary>So many seconds, the heroes held where they stand: what lies on the road stays as far from them as it was.</summary>
        static void Run(RoadFight f, double seconds, Action each = null)
        {
            var at = f.Heroes.ConvertAll(h => h.X);
            for (int i = (int)Math.Round(seconds * 60); i > 0; i--)
            {
                f.Step(Tick);
                for (int j = 0; j < at.Count; j++) f.Heroes[j].X = at[j];
                each?.Invoke();
            }
        }

        static void Until(RoadFight f, Func<bool> what, string why, double most = 40)
        {
            for (int i = 0; i < most * 60 && !what(); i++) Run(f, Tick);
            Assert.IsTrue(what(), why);
        }

        /// <summary>Three who go when it is about this one.</summary>
        static int[] Three(int kind) => kind == Ram ? new[] { Ram, Fire, Bow } : kind == Frost || kind == Thorn ? new[] { Stone, kind, Bow } : new[] { Stone, Fire, Bow };

        /// <summary>He and two others at their third level, he with this weapon and this card, against these alone. Nobody strikes by himself: what the
        /// blocks do is all that happens.</summary>
        static RoadFight Against(int kind, int pick, int arm, params (int kind, int many)[] who)
        {
            var f = new RoadFight(Array.ConvertAll(Three(kind), RoadKits.Of), new RoadStop { Waves = new[] { who } }, 3, Each(2), Of((kind, arm)), picks: Of((kind, pick)));
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .3);
            Assert.AreEqual(who.Sum(w => w.many), f.Foes.Count, "they have come");
            Assert.AreEqual(pick, Who(f, kind).Pick);
            f.Events.Clear();
            return f;
        }

        /// <summary>It stands so far before them and does nothing: it neither walks nor bites nor draws back.</summary>
        static RoadUnit Stand(RoadFight f, RoadUnit e, double px, double hp = Whole)
        {
            e.X = Line(f) + px;
            e.Fast = e.Might = e.Shove = e.Air = e.Ice = 0;
            e.HeavyIn = 1e9;
            e.way = 1;
            e.Hp = e.MaxHp = hp;
            return e;
        }

        /// <summary>It comes walking from so far, but bites nobody.</summary>
        static RoadUnit Walks(RoadFight f, RoadUnit e, double px, double hp = Whole)
        {
            Stand(f, e, px, hp);
            e.Fast = 1;
            return e;
        }

        static RoadBlock Put(RoadFight f, int kind, bool round = false)
        {
            var b = new RoadBlock { Id = next++, Seat = Who(f, kind).Seat, Round = round };
            f.Row.Add(b);
            return b;
        }

        /// <summary>His block of this size, pressed now.</summary>
        static int Use(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            var first = Put(f, kind, size == RoadFight.Round);
            for (int i = 1; i < size && size < RoadFight.Round; i++) Put(f, kind);
            int used = f.Play(first.Id);
            foreach (var h in f.Heroes) h.Cool = 1e9;
            return used;
        }

        /// <summary>A big one right before them draws back, and so many seconds are left until its blow. The first blow of a fight, for which any wall is in
        /// time, has been.</summary>
        static RoadUnit Ringed(RoadFight f, double left)
        {
            var big = f.Foes.Find(e => e.Of.HeavyEvery > 0);
            if (f.Smashes == 0)
            {
                big.Hp = big.MaxHp = Whole;
                big.X = Line(f) + big.Wide + 40;
                big.way = 1;
                Until(f, () => f.Smashes == 1, "its first blow falls");
            }
            Until(f, () => big.Big && !big.Struck && big.Wind * (1 - big.Gather) <= left, "its ring closes");
            Assert.AreSame(big, f.Closing);
            foreach (var h in f.Heroes) h.Hp = h.MaxHp;
            f.Events.Clear();
            return big;
        }

        static int Many(RoadFight f, RoadCue cue) => f.Events.Count(e => e.Cue == cue);

        /// <summary>What this one lost to a hero's blocks, blow by blow.</summary>
        static List<double> Lost(RoadFight f, RoadUnit e) => f.Events.Where(o => o.Cue == RoadCue.Hurt && o.Who == e.Id).Select(o => o.Amount).ToList();

        /// <summary>What the row deals by itself is taken out again: only what a card brings back lies there.</summary>
        static void NoDeal(RoadFight f)
        {
            foreach (var e in f.Events) if (e.Cue == RoadCue.Deal && !f.Events.Exists(o => o.Cue == RoadCue.Back && o.Who == e.Who)) f.Row.RemoveAll(b => b.Id == e.Who);
        }

        /// <summary>Whatever comes to lie in the row: at most nine, never more than three joined, only one hero's, and none that still slides.</summary>
        static void RowIsRight(RoadFight f)
        {
            Assert.LessOrEqual(f.Row.Count, RoadFight.Places);
            Assert.AreEqual(f.Row.Count, f.Row.Select(b => b.Id).Distinct().Count());
            for (int i = 0; i < f.Row.Count;)
            {
                var (start, size) = f.PieceAt(i);
                Assert.AreEqual(i, start);
                Assert.That(size, Is.InRange(1, 3));
                for (int j = i; j < i + size; j++)
                {
                    Assert.AreEqual(f.Row[i].Seat, f.Row[j].Seat);
                    if (size > 1) Assert.IsTrue(f.Row[j].Slide <= 0 && !f.Row[j].Round, "it still slides, or it is a round one");
                }
                i += size;
            }
        }

        // --- Stone: "Comes back" ---

        [Test]
        public void OneBlockThatStopsABlowInTheRightMomentLiesInTheRowAgain([Values(0, 1)] int arm)
        {
            var f = Against(Stone, 1, arm, (RoadKits.Mossling, 1));
            for (int again = 0; again < 2; again++)
            {
                Ringed(f, .3);
                f.Row.Clear();
                var used = Put(f, Stone);
                Put(f, Fire);
                Put(f, Bow);
                Assert.AreEqual(1, f.Play(used.Id));
                Assert.AreEqual(0, Many(f, RoadCue.Back), "not before the blow has fallen");
                Run(f, .35);
                Assert.AreEqual(again + 1, f.Walled);
                foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
                var back = f.Events.Where(e => e.Cue == RoadCue.Back).ToList();
                Assert.AreEqual(1, back.Count);
                var block = f.Row.Find(b => b.Id == back[0].Who);
                Assert.IsNotNull(block, "it lies there");
                Assert.AreEqual(Stone, f.Heroes[block.Seat].Kind);
                Assert.IsFalse(block.Round);
                Run(f, 1);
                Assert.AreEqual(1, Many(f, RoadCue.Back), "once");
                Assert.AreEqual(0, block.Slide);
            }
        }

        [Test]
        public void OnlyOneBlockAloneAndOnlyInTheRightMomentComesBack()
        {
            int Backs(int pick, double left, params int[] sizes)
            {
                var f = Against(Stone, pick, 0, (RoadKits.Mossling, 1));
                Ringed(f, left);
                foreach (int size in sizes) { Use(f, Stone, size); Run(f, .1); }
                Run(f, left + .3);
                Assert.AreEqual(1, f.Walled, "the blow is stopped");
                return Many(f, RoadCue.Back);
            }
            Assert.AreEqual(1, Backs(1, .3, 1));
            Assert.AreEqual(0, Backs(1, .3, 2), "a pair");
            Assert.AreEqual(0, Backs(1, .3, 3), "three");
            Assert.AreEqual(0, Backs(1, .4, 1, 1), "two one after the other");
            Assert.AreEqual(0, Backs(1, .4, 2, 1), "one more on top of a pair");
            Assert.AreEqual(0, Backs(1, .3, RoadFight.Round), "the round one");
            Assert.AreEqual(0, Backs(1, 1.1, 1), "too early: it only holds");
            Assert.AreEqual(0, Backs(2, .3, 1), "the other card");
            Assert.AreEqual(0, Backs(0, .3, 1), "no card");
        }

        [Test]
        public void ABlockThatComesBackJoinsWhereItComesToRest()
        {
            foreach (int beside in new[] { 1, 2, 3 })
            {
                var f = Against(Stone, 1, 0, (RoadKits.Mossling, 1));
                Ringed(f, .2);
                f.Row.Clear();
                var used = Put(f, Stone);
                Put(f, Fire);
                for (int i = 0; i < beside; i++) Put(f, Stone);
                f.Play(used.Id);
                Run(f, .25, () => NoDeal(f));
                Assert.AreEqual(1, Many(f, RoadCue.Back), "it comes back");
                Assert.AreEqual(beside + 2, f.Row.Count);
                while (f.Row[f.Row.Count - 1].Slide > 0)
                {
                    Assert.AreEqual(1, f.PieceAt(f.Row.Count - 1).size, "it joins nobody on its way");
                    RowIsRight(f);
                    Run(f, Tick, () => NoDeal(f));
                }
                Assert.AreEqual(beside == 1 ? 2 : beside == 2 ? 3 : 1, f.PieceAt(beside + 1).size, beside + " lay there");
                RowIsRight(f);
            }
        }

        /// <summary>The row is full; his one block goes up so many seconds before the blow, in the right moment.</summary>
        static void BackWithAFullRow(double left)
        {
            var f = Against(Stone, 1, 0, (RoadKits.Mossling, 1));
            Ringed(f, 1.2);
            f.Row.Clear();
            var used = Put(f, Stone);
            for (int i = 0; i < 4; i++) { Put(f, Fire); Put(f, Bow); }
            Ringed(f, left);
            Assert.AreEqual(RoadFight.Places, f.Row.Count);
            f.Play(used.Id);
            Run(f, left + .1);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(1, f.Sent, "in the right moment");
            RowIsRight(f);
            Assert.AreEqual(1, Many(f, RoadCue.Back), "that block lies in the row again");
        }

        [Test]
        public void WithAFullRowItComesBackToo() => BackWithAFullRow(.3);

        [Test]
        public void WithAFullRowItComesBackAlsoWhenTheNextOneIsDealtFirst() => BackWithAFullRow(.45);

        [Test]
        public void AGiantsBlowIsNotStoppedByOneBlockSoNothingComesBack()
        {
            var f = Against(Stone, 1, 0, (RoadKits.Thornheart, 1));
            Ringed(f, .3);
            Use(f, Stone, 1);
            Run(f, .4);
            Assert.AreEqual(0, f.Walled, "two thirds of it went through");
            foreach (var h in f.Heroes) Assert.Less(h.Hp, h.MaxHp);
            Assert.AreEqual(0, Many(f, RoadCue.Back));
        }

        [Test]
        public void AtTheFirstBlowOfAFightThePlaceStaysFreeButNotAtAGiants()
        {
            // For that blow any wall is in time, so the place is kept until it falls. A giant's no single block stops: the row fills up.
            foreach (int kind in new[] { RoadKits.Mossling, RoadKits.Thornheart })
            {
                var f = Against(Stone, 1, 0, (kind, 1));
                var big = f.Foes.Find(e => e.Of.HeavyEvery > 0);
                big.Hp = big.MaxHp = Whole;
                big.X = Line(f) + big.Wide + 40;
                big.way = 1;
                Until(f, () => f.Closing == big, "its ring closes");
                f.Events.Clear();
                f.Row.Clear();
                var used = Put(f, Stone);
                for (int i = 0; i < 4; i++) { Put(f, Fire); Put(f, Bow); }
                Assert.AreEqual(1, f.Play(used.Id));
                Run(f, 1.1);
                Assert.AreEqual(0, f.Smashes, "it has not fallen yet");
                bool giant = big.Of.Boss;
                Assert.AreEqual(giant ? RoadFight.Places : RoadFight.Places - 1, f.Row.Count, "monster " + kind);
                Until(f, () => f.Smashes == 1, "it falls");
                Assert.AreEqual(giant ? 0 : 1, Many(f, RoadCue.Back), "monster " + kind);
                RowIsRight(f);
            }
        }

        [Test]
        public void NothingComesBackToAFallenStone()
        {
            var f = Against(Stone, 1, 0, (RoadKits.Thornheart, 1));
            Ringed(f, .3);
            Use(f, Stone, 1);
            Who(f, Stone).Hp = 1;
            Run(f, 1.5);
            Assert.IsTrue(Who(f, Stone).Down);
            Assert.IsFalse(f.Lost);
            Assert.AreEqual(0, Many(f, RoadCue.Back));
            Assert.IsFalse(f.Row.Exists(b => b.Seat == Who(f, Stone).Seat));
        }

        // --- Stone: "Rolls on" ---

        [Test]
        public void AWallOfThreeJoinedRollsDownTheRoadWhenItEnds()
        {
            var f = Against(Stone, 2, 0, (RoadKits.Sprout, 3), (RoadKits.Mossling, 1));
            for (int i = 0; i < 3; i++) Stand(f, f.Foes[i], 330 + 60 * i, 24);
            var big = Stand(f, f.Foes[3], 480);
            double x = big.X;
            Use(f, Stone, 3);
            Run(f, RoadFight.WallTime[2] - .1);
            Assert.AreEqual(0, Many(f, RoadCue.Rolls), "it still stands");
            Assert.IsFalse(f.Foes.Any(e => e.Down));
            Assert.AreEqual(0, Lost(f, big).Count);
            Run(f, .9);
            Assert.AreEqual(1, Many(f, RoadCue.Rolls));
            Assert.IsTrue(f.Foes.Take(3).All(e => e.Down), "small ones fall");
            Assert.IsFalse(big.Down);
            Assert.AreEqual(1, Lost(f, big).Count, "once");
            Assert.Greater(big.X, x + 40, "big ones are thrown");
            Assert.AreEqual(0, f.Rolling.Count, "it does not roll for ever");
        }

        [Test]
        public void OnlyThreeJoinedRollAndOnlyOnce()
        {
            int Rolls(int pick, int arm, params int[] sizes)
            {
                var f = Against(Stone, pick, arm, (RoadKits.Mossling, 1));
                Stand(f, f.Foes[0], 400);
                foreach (int size in sizes) { Use(f, Stone, size); Run(f, .1); }
                Run(f, 4);
                return Many(f, RoadCue.Rolls);
            }
            foreach (int arm in new[] { 0, 1 })
            {
                Assert.AreEqual(1, Rolls(2, arm, 3));
                Assert.AreEqual(0, Rolls(2, arm, 1));
                Assert.AreEqual(0, Rolls(2, arm, 2));
                Assert.AreEqual(0, Rolls(2, arm, 1, 2), "as thick as three, but not three joined");
                Assert.AreEqual(0, Rolls(2, arm, RoadFight.Round));
                Assert.AreEqual(1, Rolls(2, arm, 3, 1), "one more on top of it takes nothing away");
                Assert.AreEqual(1, Rolls(2, arm, 1, 3));
                Assert.AreEqual(0, Rolls(1, arm, 3), "the other card");
                Assert.AreEqual(0, Rolls(0, arm, 3), "no card");
            }
        }

        [Test]
        public void ItRollsOverAGiantAndDoesNotThrowHim()
        {
            var f = Against(Stone, 2, 0, (RoadKits.Thornheart, 1));
            // So far off that the wall does not shove him already as it comes up.
            var giant = Stand(f, f.Foes[0], 500);
            Use(f, Stone, 3);
            Run(f, 2);
            Assert.AreEqual(1, Lost(f, giant).Count);
            Assert.AreEqual(Line(f) + 500, giant.X, .01);
        }

        [Test]
        public void AWallThatBurstsUnderALateBlowRollsToo()
        {
            var f = Against(Stone, 2, 0, (RoadKits.Mossling, 1));
            var big = Ringed(f, 1.28);
            Use(f, Stone, 3);
            Until(f, () => Many(f, RoadCue.Crumbled) == 1, "it held the blow, no more", 2);
            Run(f, .3);
            Assert.AreEqual(1, Many(f, RoadCue.Rolls));
            Assert.AreEqual(1, Lost(f, big).Count);
        }

        [Test]
        public void ABlockPressedAsTheWallBurstsDoesNotTakeTheRollAway()
        {
            var f = Against(Stone, 2, 0, (RoadKits.Mossling, 1));
            Ringed(f, 1.28);
            Use(f, Stone, 3);
            Until(f, () => Many(f, RoadCue.Crumbled) == 1, "it held the blow, no more", 2);
            // In the very next picture.
            Use(f, Stone, 1);
            Run(f, 1);
            Assert.AreEqual(1, Many(f, RoadCue.Rolls));
        }

        // --- Ram: "Fury" ---

        [Test]
        public void PressedAgainAtOnceHisBlockCountsOneMoreAndShowsIt()
        {
            var f = Against(Ram, 1, 0, (RoadKits.Bandit, 9));
            var ram = Who(f, Ram);
            foreach (int counts in new[] { 1, 2, 3, 1, 2, 3 })
            {
                for (int i = 0; i < 9; i++) Stand(f, f.Foes[i], 80 + 95 * i);
                f.Row.Clear();
                var block = Put(f, Ram);
                var shown = f.Aim(block.Id);
                f.Events.Clear();
                Assert.AreEqual(1, f.Play(block.Id));
                Assert.AreEqual(counts, f.Events.Single(e => e.Cue == RoadCue.Act).Size);
                Run(f, .75);
                var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt).ToList();
                CollectionAssert.AreEquivalent(shown, hit.Select(e => e.Who), "what is shown is hit, counted as " + counts);
                foreach (var e in hit) Assert.AreEqual(RoadFight.Does(Ram, counts, ram.Might), e.Amount, .01);
            }
        }

        [Test]
        public void LaterThanThatItBeginsAnew()
        {
            var f = Against(Ram, 1, 0, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 100);
            int Counts(int size) { f.Events.Clear(); Use(f, Ram, size); return f.Events.Single(e => e.Cue == RoadCue.Act).Size; }
            Assert.AreEqual(1, Counts(1));
            Run(f, 2.4);
            Assert.AreEqual(2, Counts(1));
            Run(f, 2.6);
            Assert.IsFalse(f.Furious(Who(f, Ram)));
            Assert.AreEqual(1, Counts(1), "too late");
            Run(f, .5);
            Assert.AreEqual(2, Counts(1));
            Run(f, .5);
            Assert.AreEqual(3, Counts(1));
            Run(f, .5);
            Assert.AreEqual(2, Counts(2), "after a three it begins anew: a pair is a pair");
            Run(f, .5);
            Assert.AreEqual(3, Counts(2), "and never more than three");
            Assert.AreEqual(RoadFight.Round, Counts(RoadFight.Round), "his round one is what it is");
        }

        [Test]
        public void PressedAgainWhileHeIsStillOutHeStrikesWhomItShows()
        {
            var f = Against(Ram, 1, 0, (RoadKits.Bandit, 9));
            List<int> shown = null;
            // One, two, three, and he begins anew, .3 s from one to the next: at the fourth he is still out there from the third.
            foreach (int counts in new[] { 1, 2, 3, 1 })
            {
                for (int i = 0; i < 9; i++) Stand(f, f.Foes[i], 80 + 95 * i);
                f.Row.Clear();
                var block = Put(f, Ram);
                shown = f.Aim(block.Id);
                f.Events.Clear();
                f.Play(block.Id);
                // Whomever the run before still owed something it strikes in this very moment: that is not this one's.
                f.Events.RemoveRange(0, f.Events.FindIndex(e => e.Cue == RoadCue.Act));
                Assert.AreEqual(counts, f.Events[0].Size);
                Run(f, .3);
            }
            Run(f, .5);
            CollectionAssert.AreEquivalent(shown, f.Events.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who));
        }

        [Test]
        public void TheThirdOneInARowBreaksAGiantsRing()
        {
            foreach (var (pick, presses, broken) in new[] { (1, 3, 1), (1, 2, 0), (0, 3, 0), (2, 3, 0) })
            {
                var f = Against(Ram, pick, 0, (RoadKits.Thornheart, 1));
                Ringed(f, 1.7);
                for (int i = 0; i < presses; i++) { Use(f, Ram, 1); Run(f, .4); }
                Assert.AreEqual(broken, f.Broken, $"card {pick}, {presses} presses");
                Run(f, 1);
                Assert.AreEqual(broken == 1 ? 1 : 2, f.Smashes);
            }
        }

        // --- Ram: "Throw" ---

        [Test]
        public void SmallOnesHeFellsFlyIntoTheNearestBigOne()
        {
            var f = Against(Ram, 2, 0, (RoadKits.Sprout, 5), (RoadKits.Mossling, 2), (RoadKits.Bandit, 1));
            for (int i = 0; i < 5; i++) Stand(f, f.Foes[i], 80 + 30 * i, 24);
            var near = Stand(f, f.Foes[5], 560);
            var far = Stand(f, f.Foes[6], 800);
            var bandit = Stand(f, f.Foes[7], 120, 10);
            Use(f, Ram, 1);
            Run(f, .2);
            Assert.IsTrue(f.Foes.Take(5).All(e => e.Down) && bandit.Down);
            CollectionAssert.AreEquivalent(f.Foes.Take(5).Select(e => e.Id), f.Events.Where(e => e.Cue == RoadCue.Thrown).Select(e => e.Who), "the small ones, not the bandit");
            Run(f, 1);
            Assert.AreEqual(5, f.Events.Count(e => e.Cue == RoadCue.Struck && e.Who == near.Id));
            Assert.AreEqual(5, Lost(f, near).Count, "each hurts it");
            Assert.AreEqual(0, Lost(f, far).Count);
        }

        [Test]
        public void WithoutABigOneOrWithoutTheCardTheySimplyFall()
        {
            foreach (var (pick, big) in new[] { (2, false), (1, true), (0, true) })
            {
                var f = big ? Against(Ram, pick, 0, (RoadKits.Sprout, 5), (RoadKits.Mossling, 1)) : Against(Ram, pick, 0, (RoadKits.Sprout, 5), (RoadKits.Bandit, 1));
                for (int i = 0; i < 5; i++) Stand(f, f.Foes[i], 80 + 30 * i, 24);
                Stand(f, f.Foes[5], 560);
                Use(f, Ram, 1);
                Run(f, 1);
                Assert.IsTrue(f.Foes.Take(5).All(e => e.Down));
                Assert.AreEqual(0, Many(f, RoadCue.Thrown) + Many(f, RoadCue.Struck) + Lost(f, f.Foes[5]).Count);
            }
        }

        [Test]
        public void TheOneTheyFlyIntoFallsOnTheWay()
        {
            var f = Against(Ram, 2, 0, (RoadKits.Sprout, 6), (RoadKits.Mossling, 1), (RoadKits.Bandit, 1));
            for (int i = 0; i < 6; i++) Stand(f, f.Foes[i], 80 + 20 * i, 24);
            var big = Stand(f, f.Foes[6], 560, 1);
            var bandit = Stand(f, f.Foes[7], 600);
            Use(f, Ram, 1);
            Run(f, 1.5);
            Assert.IsTrue(big.Down);
            Assert.AreEqual(1, Lost(f, big).Count);
            Assert.AreEqual(0, Lost(f, bandit).Count);
            Assert.AreEqual(7, f.Fell);
        }

        // --- Frost: "Shatter" ---

        [Test]
        public void WhomHisBlockFellsBurstsAndWhomTheBurstFellsDoesNot()
        {
            var f = Against(Frost, 1, 0, (RoadKits.Sprout, 3));
            var first = Stand(f, f.Foes[0], 100, 5);
            var beside = Stand(f, f.Foes[1], 190, 40);
            var behind = Stand(f, f.Foes[2], 280);
            Use(f, Frost, 1);
            Assert.IsTrue(first.Down);
            Assert.IsFalse(beside.Down);
            Run(f, .3);
            Assert.IsTrue(beside.Down, "the burst hurts who stands beside it");
            Assert.AreEqual(1, Many(f, RoadCue.Shards), "and that one does not burst");
            Assert.AreEqual(1, Lost(f, behind).Count, "only the block reached this one");
        }

        [Test]
        public void WhoFallsFrozenBurstsWhoeverFellsHim()
        {
            foreach (int kind in new[] { RoadKits.Sprout, RoadKits.Bandit, RoadKits.Mossling })
            {
                var f = Against(Frost, 1, 0, (kind, 1), (RoadKits.Sprout, 1));
                var one = Stand(f, f.Foes[0], 200);
                var beside = Stand(f, f.Foes[1], 290);
                Use(f, Frost, 1);
                Assert.Greater(one.Ice, 0);
                one.Hp = 5;
                Use(f, Bow, 1);
                Run(f, .5);
                Assert.IsTrue(one.Down, "Ranger's arrow, kind " + kind);
                Assert.AreEqual(1, Many(f, RoadCue.Shards));
                Assert.AreEqual(2, Lost(f, beside).Count);
            }
        }

        [Test]
        public void WhoFallsWithoutIceDoesNotBurst()
        {
            // By another's block, by Frost's own blow, by his block without the card.
            for (int i = 0; i < 3; i++)
            {
                var f = Against(Frost, i == 2 ? 0 : 1, 0, (RoadKits.Bandit, 1), (RoadKits.Sprout, 1));
                var one = Stand(f, f.Foes[0], 120, 5);
                Stand(f, f.Foes[1], 200);
                if (i == 0) Use(f, Bow, 1);
                else if (i == 1) Who(f, Frost).Cool = 0;
                else Use(f, Frost, 1);
                Run(f, 1);
                Assert.IsTrue(one.Down, "way " + i);
                Assert.AreEqual(0, Many(f, RoadCue.Shards), "way " + i);
            }
        }

        // --- Frost: "Ice road" ---

        [Test]
        public void IceStaysOnTheRoadForSixSeconds()
        {
            var f = Against(Frost, 2, 0, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 60);
            Use(f, Frost, 1);
            Run(f, 5.9);
            Assert.AreEqual(1, f.Sheets.Count);
            Run(f, .2);
            Assert.AreEqual(0, f.Sheets.Count);
            // Not with the other card, and one at a time for each block.
            f = Against(Frost, 1, 0, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 60);
            Use(f, Frost, 3);
            Assert.AreEqual(0, f.Sheets.Count);
        }

        [Test]
        public void WhoRunsOntoTheIceSlipsOnceAndGoesOn()
        {
            foreach (int kind in new[] { RoadKits.Sprout, RoadKits.Bandit, RoadKits.Toad })
            {
                var f = Against(Frost, 2, 0, (kind, 1));
                var one = Walks(f, f.Foes[0], 700);
                Use(f, Frost, 1);
                double air = 0;
                Run(f, 5.9, () => air = Math.Max(air, one.Air));
                Assert.AreEqual(1, Many(f, RoadCue.Slips), "kind " + kind);
                Assert.Greater(air, .3, "it falls down for a moment");
                Assert.Less(one.X - one.Wide - Line(f), 60, "and it comes on");
            }
        }

        [Test]
        public void WhoStandsThereAndWhoIsAGiantDoesNotSlip()
        {
            var f = Against(Frost, 2, 0, (RoadKits.Thornheart, 1), (RoadKits.Sprout, 1));
            var giant = Walks(f, f.Foes[0], 1000);
            Stand(f, f.Foes[1], 200);
            Use(f, Frost, 3);
            Run(f, 5.9);
            Assert.Less(giant.X - giant.Wide - Line(f), 60, "he has walked over it");
            Assert.AreEqual(0, Many(f, RoadCue.Slips));
        }

        [Test]
        public void AChargingOnesRingBreaksOnTheIce()
        {
            foreach (int kind in new[] { RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker })
            {
                var f = Against(Frost, 2, 0, (kind, 1));
                var big = f.Foes[0];
                big.Hp = big.MaxHp = Whole;
                big.X = Line(f) + 1600;
                Use(f, Frost, 1);
                big.X = Line(f) + 780 + big.Wide;
                Until(f, () => f.Closing == big && big.Rams, "it charges", 2);
                Until(f, () => Many(f, RoadCue.Slips) == 1, "it slips", 2);
                Assert.AreEqual(1, f.Broken, "kind " + kind);
                Assert.AreEqual(0, f.Smashes);
                Assert.Greater(big.Air + big.Rolls, 0, "it flies up, or it rolls back over its own if its ring was gold already");
                Assert.AreEqual(1, f.Stops[Frost]);
            }
        }

        [Test]
        public void OnEachPieceOfIceItSlipsOnce()
        {
            var f = Against(Frost, 2, 0, (RoadKits.Sprout, 1));
            var one = Stand(f, f.Foes[0], 1500);
            Use(f, Frost, 1);
            Run(f, .2);
            // They have walked on before the next one: it lies further along the road, and whoever comes gets to it first.
            foreach (var h in f.Heroes) h.X += 250;
            Use(f, Frost, 1);
            Assert.AreEqual(2, f.Sheets.Count);
            Assert.Greater(f.Sheets[1].X0, f.Sheets[0].X1, "two pieces with road between them");
            double near = f.Sheets[0].X1;
            Walks(f, one, 600);
            Run(f, 5.6);
            Assert.Less(one.X - one.Wide * .4, near, "it has come onto the nearer one too");
            Assert.AreEqual(2, Many(f, RoadCue.Slips));
        }

        // --- Fire: "Twins" ---

        [Test]
        public void OneSingleBlockThrowsTwoBalls()
        {
            List<int> Balls(int pick, int size)
            {
                var f = Against(Fire, pick, 0, (RoadKits.Bandit, 1));
                Stand(f, f.Foes[0], 300);
                Use(f, Fire, size);
                Run(f, 3);
                var balls = f.Events.Where(e => e.Cue == RoadCue.Land).ToList();
                Assert.AreEqual(balls.Count, Lost(f, f.Foes[0]).Count, "each burns him");
                return balls.ConvertAll(e => e.Size);
            }
            CollectionAssert.AreEqual(new[] { 1, 1 }, Balls(1, 1));
            CollectionAssert.AreEqual(new[] { 2 }, Balls(1, 2));
            CollectionAssert.AreEqual(new[] { 3 }, Balls(1, 3));
            CollectionAssert.AreEqual(new[] { RoadFight.Round }, Balls(1, RoadFight.Round));
            CollectionAssert.AreEqual(new[] { 1 }, Balls(0, 1), "no card");
            // "Once more": two and three joined go off again, one size smaller.
            CollectionAssert.AreEqual(new[] { 1 }, Balls(2, 1));
            CollectionAssert.AreEqual(new[] { 2, 1 }, Balls(2, 2));
            CollectionAssert.AreEqual(new[] { 3, 2 }, Balls(2, 3), "and that is the end of it");
            CollectionAssert.AreEqual(new[] { RoadFight.Round }, Balls(2, RoadFight.Round));
        }

        [Test]
        public void TheSecondOneComesWhenTheCardSays()
        {
            foreach (var (pick, size, wait) in new[] { (1, 1, .16), (2, 2, .75), (2, 3, .75) })
            {
                var f = Against(Fire, pick, 0, (RoadKits.Bandit, 1));
                Stand(f, f.Foes[0], 300);
                double from = f.Time, at = 0;
                Use(f, Fire, size);
                Run(f, 2, () => { if (at == 0 && Many(f, RoadCue.Act) == 2) at = f.Time; });
                Assert.AreEqual(wait, at - from, .03, $"card {pick}, {size} joined");
            }
        }

        [Test]
        public void WithTheLanternTheyAreFlames()
        {
            foreach (var (pick, size, first, all) in new[] { (1, 1, 4, 6), (1, 2, 9, 9), (1, 3, 20, 20), (2, 1, 4, 4), (2, 2, 9, 13), (2, 3, 20, 29), (0, 1, 4, 4) })
            {
                var f = Against(Fire, pick, 1, (RoadKits.Bandit, 1));
                Stand(f, f.Foes[0], 900);
                Use(f, Fire, size);
                Assert.AreEqual(first, f.Waiting.Count);
                Run(f, 2);
                Assert.AreEqual(all, f.Waiting.Count, $"card {pick}, {size} joined");
                Assert.AreEqual(all, f.Waiting.Select(w => Math.Round(w.X)).Distinct().Count(), "none stands in another");
                Assert.AreEqual(all.ToString(), RoadTold.Number(Fire, 1, size, 10, pick), "and the number under his block says as many");
            }
        }

        [Test]
        public void TheSecondFireIsAsBigAsWithOneBlockLess()
        {
            for (int size = 2; size <= 3; size++)
            {
                var f = Against(Fire, 2, 0, (RoadKits.Thornheart, 1));
                double might = f.Heroes.First(h => h.Kind == Fire).Might;
                Stand(f, f.Foes[0], 200);
                Use(f, Fire, size);
                Run(f, 3);
                var hits = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By >= 0 && f.Heroes[e.By].Kind == Fire && e.Size > 0).Select(e => (int)Math.Round(e.Amount)).ToList();
                Assert.AreEqual(2, hits.Count);
                Assert.AreEqual(RoadTold.Number(Fire, 0, size, might), hits[0].ToString(), "as his block says");
                Assert.AreEqual(RoadTold.Number(Fire, 0, size - 1, might), hits[1].ToString());
            }
        }

        // --- Thorn: "Brambles" ---

        [Test]
        public void TheRootsStayFourSecondsAndPrickOnceASecond()
        {
            var f = Against(Thorn, 1, 0, (RoadKits.Bandit, 1), (RoadKits.Thornheart, 1));
            var one = Stand(f, f.Foes[0], 150);
            Stand(f, f.Foes[1], 900);
            Use(f, Thorn, 2);
            Assert.AreEqual(1, Lost(f, one).Count, "the block itself");
            double last = f.Time;
            int pricks = 0;
            Run(f, 6, () =>
            {
                int now = Lost(f, one).Count - 1;
                if (now == pricks) return;
                Assert.AreEqual(1, f.Time - last, .03, "once a second");
                last = f.Time;
                pricks = now;
            });
            Assert.That(pricks, Is.InRange(3, 4));
            Assert.AreEqual(0, f.Beds.Count);
            Use(f, Thorn, 1);
            Run(f, 3.9);
            Assert.AreEqual(1, f.Beds.Count);
            Run(f, .2);
            Assert.AreEqual(0, f.Beds.Count);
        }

        [Test]
        public void WhoWalksInTheRootsIsSlowButAGiantIsNot()
        {
            double Way(int kind, int pick)
            {
                var f = Against(Thorn, pick, 0, (kind, 1), (RoadKits.Bandit, 1));
                // Somebody stands near: there the roots begin.
                Stand(f, f.Foes[1], 100);
                var one = Walks(f, f.Foes[0], 420);
                Use(f, Thorn, 3);
                double x = one.X;
                Run(f, .25);
                return x - one.X;
            }
            foreach (int kind in new[] { RoadKits.Sprout, RoadKits.Bandit, RoadKits.Toad })
            {
                Assert.Greater(Way(kind, 0), 30);
                Assert.Less(Way(kind, 1), Way(kind, 0) * .5, "kind " + kind);
                Assert.Greater(Way(kind, 1), 0, "slow, not held");
            }
            Assert.AreEqual(Way(RoadKits.Thornheart, 0), Way(RoadKits.Thornheart, 1), .01);
        }

        [Test]
        public void AChargeThroughTheRootsTakesLongerAndStillComes()
        {
            double Takes(int pick)
            {
                var f = Against(Thorn, pick, 0, (RoadKits.Boar, 1), (RoadKits.Bandit, 1));
                Stand(f, f.Foes[1], 100);
                var big = f.Foes[0];
                big.Hp = big.MaxHp = Whole;
                big.X = Line(f) + 1600;
                Use(f, Thorn, 3);
                big.X = Line(f) + 780 + big.Wide;
                double from = f.Time;
                Until(f, () => f.Smashes == 1, "its blow falls", 8);
                return f.Time - from;
            }
            Assert.Greater(Takes(1), Takes(0) + .3);
        }

        [Test]
        public void RootsUponRootsPrickOnceASecondToo()
        {
            var f = Against(Thorn, 1, 0, (RoadKits.Bandit, 1));
            var one = Stand(f, f.Foes[0], 150);
            for (int i = 0; i < 3; i++) Use(f, Thorn, 2);
            Assert.AreEqual(3, f.Beds.Count);
            f.Events.Clear();
            Run(f, 3.5);
            Assert.AreEqual(3, Lost(f, one).Count);
        }

        [Test]
        public void HisNextBlockDoesNotStopTheRootsThatLieThereAlready()
        {
            var f = Against(Thorn, 1, 0, (RoadKits.Sprout, 2));
            Stand(f, f.Foes[0], 60);
            var far = Stand(f, f.Foes[1], 390);
            Use(f, Thorn, 3);
            f.Events.Clear();
            // Three single ones, nine tenths of a second apart: none of them reaches that far.
            for (int i = 0; i < 3; i++)
            {
                Run(f, .9);
                int before = Lost(f, far).Count;
                Use(f, Thorn, 1);
                Assert.AreEqual(before, Lost(f, far).Count, "too far for a single one");
            }
            Run(f, 1);
            Assert.GreaterOrEqual(Lost(f, far).Count, 3, "once a second for almost four seconds");
        }

        // --- Thorn: "Overflow" ---

        [Test]
        public void HealthNobodyNeededFliesIntoTheBiggestOne()
        {
            var f = Against(Thorn, 2, 0, (RoadKits.Sprout, 3), (RoadKits.Bandit, 1), (RoadKits.Mossling, 1));
            for (int i = 0; i < 4; i++) Stand(f, f.Foes[i], 60 + 40 * i, 2000);
            var big = Stand(f, f.Foes[4], 700);
            double gives = RoadFight.Heals(1, Who(f, Thorn).Might);
            List<double> Spikes(params double[] missing)
            {
                for (int i = 0; i < 3; i++) f.Heroes[i].Hp = f.Heroes[i].MaxHp - missing[i];
                f.Events.Clear();
                Use(f, Thorn, 1);
                Run(f, 1);
                Assert.AreEqual(Lost(f, big).Count, f.Events.Count(e => e.Cue == RoadCue.Land && e.Look == RoadLook.Spike), "all of them into the biggest");
                for (int i = 0; i < 3; i++) Assert.AreEqual(f.Heroes[i].MaxHp - Math.Max(0, missing[i] - gives), f.Heroes[i].Hp, .01);
                return Lost(f, big);
            }
            var all = Spikes(0, 0, 0);
            Assert.AreEqual(3, all.Count, "nobody needed any");
            Assert.AreEqual(all[0], all[1], .01);
            Assert.AreEqual(2, Spikes(gives, 0, 0).Count, "one needed all of his");
            Assert.AreEqual(all[0] * 1.5, Spikes(gives, 0, gives * .5).Sum(), .01, "and one half of it");
            Assert.AreEqual(0, Spikes(gives, gives + 9, gives).Count, "all of it was needed");
        }

        [Test]
        public void TheSpikesPassASmallerBigOneForTheGiant()
        {
            var f = Against(Thorn, 2, 0, (RoadKits.Mossling, 1), (RoadKits.Thornheart, 1));
            var near = Stand(f, f.Foes[0], 300, 240);
            var giant = Stand(f, f.Foes[1], 700, 2300);
            Use(f, Thorn, 1);
            // The roots themselves have pricked the nearer one.
            f.Events.Clear();
            Run(f, 1);
            Assert.AreEqual(3, Lost(f, giant).Count, "the biggest monster is the giant");
            Assert.AreEqual(0, Lost(f, near).Count);
        }

        [Test]
        public void TheSpikesGoOnToTheNextWhenHeFallsAndIntoNobodyWhenNobodyIsThere()
        {
            var f = Against(Thorn, 2, 0, (RoadKits.Mossling, 1), (RoadKits.Sprout, 1));
            var big = Stand(f, f.Foes[0], 700);
            var small = Stand(f, f.Foes[1], 760, 2000);
            Use(f, Thorn, 1);
            big.Hp = 1;
            f.Events.Clear();
            Run(f, 1);
            Assert.IsTrue(big.Down);
            Assert.AreEqual(2, Lost(f, small).Count);
            // Everybody beyond the edge of the picture.
            Stand(f, small, 2000);
            f.Events.Clear();
            Use(f, Thorn, 3);
            Run(f, 1);
            Assert.AreEqual(0, Lost(f, small).Count);
            Assert.AreEqual(0, f.Shots.Count);
        }

        // --- Ranger: "Quills" ---

        [Test]
        public void TheFifthArrowMakesThemBurst()
        {
            var f = Against(Bow, 1, 0, (RoadKits.Mossling, 1));
            var one = Stand(f, f.Foes[0], 300);
            double arrow = RoadFight.Does(Bow, 1, Who(f, Bow).Might);
            for (int i = 1; i <= 4; i++)
            {
                Use(f, Bow, 1);
                Run(f, .5);
                Assert.AreEqual(i, one.Quills);
            }
            Run(f, 5);
            Assert.AreEqual(4, one.Quills, "they stay in it");
            Assert.AreEqual(0, Many(f, RoadCue.Quills));
            f.Events.Clear();
            Use(f, Bow, 1);
            Run(f, .5);
            Assert.AreEqual(1, Many(f, RoadCue.Quills));
            Assert.AreEqual(0, one.Quills);
            var lost = Lost(f, one);
            Assert.AreEqual(2, lost.Count);
            Assert.AreEqual(arrow, lost[0], .01);
            Assert.Greater(lost[1], arrow * 3, "a lot");
        }

        [Test]
        public void NeverMoreThanFourStayInOne()
        {
            foreach (int arm in new[] { 0, 1 })
            {
                var f = Against(Bow, 1, arm, (RoadKits.Mossling, 1), (RoadKits.Thornheart, 1));
                Stand(f, f.Foes[0], 300);
                Stand(f, f.Foes[1], 600);
                int stuck = 0;
                foreach (int size in new[] { 1, 3, 2, RoadFight.Round, 3, 3, RoadFight.Round, 2, 1, 3 })
                {
                    Use(f, Bow, size);
                    Run(f, .7, () => stuck = Math.Max(stuck, f.Foes.Max(e => e.Quills)));
                }
                Assert.That(stuck, Is.InRange(1, 4), "weapon " + arm);
                Assert.Greater(Many(f, RoadCue.Quills), 3);
            }
        }

        [Test]
        public void OnlyTheArrowsOfHisBlocksStay()
        {
            var f = Against(Bow, 1, 0, (RoadKits.Mossling, 1));
            var one = Stand(f, f.Foes[0], 300);
            for (int i = 0; i < 6; i++) { Who(f, Bow).Cool = 0; Run(f, 1); }
            Assert.GreaterOrEqual(Lost(f, one).Count, 6, "he shoots by himself");
            Assert.AreEqual(0, one.Quills);
            Use(f, Fire, 1);
            Run(f, 1);
            Assert.AreEqual(0, one.Quills, "a ball is no arrow");
        }

        // --- Ranger: "Rain" ---

        [Test]
        public void TwiceAsManyArrowsEachIntoAnotherOne()
        {
            foreach (var (size, plain) in new[] { (1, 1), (2, 3), (3, 8) })
            {
                var f = Against(Bow, 2, 0, (RoadKits.Sprout, 20));
                for (int i = 0; i < 20; i++) Stand(f, f.Foes[i], 60 + 35 * i);
                f.Row.Clear();
                for (int i = 0; i < size; i++) Put(f, Bow);
                var shown = f.Aim(f.Row[0].Id);
                f.Play(f.Row[0].Id);
                Run(f, 1.5);
                var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who).ToList();
                Assert.AreEqual(plain * 2, hit.Count, size + " joined");
                Assert.AreEqual(plain * 2, hit.Distinct().Count(), "each into another one");
                CollectionAssert.AreEquivalent(shown, hit);
            }
        }

        [Test]
        public void WithFewerOfThemTheRestStrikeThemAgain()
        {
            var f = Against(Bow, 2, 0, (RoadKits.Sprout, 3));
            for (int i = 0; i < 3; i++) Stand(f, f.Foes[i], 100 + 60 * i);
            Use(f, Bow, 2);
            Run(f, 1.5);
            Assert.AreEqual(6, f.Events.Count(e => e.Cue == RoadCue.Hurt));
            Assert.IsTrue(f.Foes.All(e => Lost(f, e).Count > 0));
        }

        [Test]
        public void OneArrowOfTheRainStillBreaksTheRing()
        {
            var f = Against(Bow, 2, 0, (RoadKits.Mossling, 1), (RoadKits.Sprout, 6));
            for (int i = 1; i < 7; i++) Stand(f, f.Foes[i], 1500);
            var big = Ringed(f, .8);
            for (int i = 1; i < 7; i++) Stand(f, f.Foes[i], 40 + 5 * i);
            f.Row.Clear();
            var block = Put(f, Bow);
            CollectionAssert.Contains(f.Aim(block.Id), big.Id);
            Assert.AreEqual(1, f.Play(block.Id));
            Run(f, .6);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, Lost(f, big).Count);
        }

        [Test]
        public void WithTheCrossbowThereIsASecondBolt()
        {
            foreach (var (pick, bolts) in new[] { (0, 1), (1, 1), (2, 2) })
                for (int size = 1; size <= 3; size++)
                {
                    var f = Against(Bow, pick, 1, (RoadKits.Bandit, 10));
                    for (int i = 0; i < 10; i++) Stand(f, f.Foes[i], 80 + 60 * i);
                    Use(f, Bow, size);
                    Run(f, 1.5);
                    double each = RoadFight.Does(Bow, size, Who(f, Bow).Might, 1);
                    Assert.AreEqual(bolts, Lost(f, f.Foes[0]).Count(a => Math.Abs(a - each) < .01), $"card {pick}, {size} joined");
                    Assert.AreEqual(bolts * Math.Min(10, RoadFight.Count(Bow, size, 1)), f.Events.Count(e => e.Cue == RoadCue.Hurt && Math.Abs(e.Amount - each) < .01));
                }
        }

        [Test]
        public void WhatTheRainShowsIsHitWhileOtherArrowsStillFly()
        {
            var f = Against(Bow, 2, 0, (RoadKits.Sprout, 6));
            for (int i = 0; i < 6; i++) Stand(f, f.Foes[i], 200 + 60 * i, 24);
            Use(f, Bow, 1);
            Run(f, .05);
            f.Row.Clear();
            var second = Put(f, Bow);
            var shown = f.Aim(second.Id);
            Assert.AreEqual(2, shown.Count);
            var standing = f.Foes.Where(e => e.meant <= 0).Select(e => e.Id).ToList();
            f.Play(second.Id);
            Run(f, 1);
            Assert.AreEqual(4, f.Foes.Count(e => e.Down), "two and two more");
            CollectionAssert.IsSubsetOf(shown, standing, "it shows the two whom the first block fells already");
        }

        // --- Who wears one ---

        [Test]
        public void BelowTheThirdLevelNobodyWearsOne()
        {
            foreach (int kind in Six)
                for (int steps = 0; steps < 4; steps++)
                {
                    var f = new RoadFight(Array.ConvertAll(Three(kind), RoadKits.Of), RoadKits.Road[1], 3, Of((kind, steps)), picks: Each(2));
                    foreach (var h in f.Heroes) Assert.AreEqual(h.Kind == kind && steps >= 2 ? 2 : 0, h.Pick, $"mask {h.Kind}, {steps} steps");
                }
            // Whoever does not go changes nothing; and a list that is missing or too short.
            foreach (var picks in new[] { Of((Ram, 1), (Frost, 1), (Thorn, 2)), null, new int[0] })
                Assert.IsTrue(new RoadFight(null, RoadKits.Road[1], 3, Each(4), picks: picks).Heroes.TrueForAll(h => h.Pick == 0));
        }

        [Test]
        public void TheNextFightBeginsWithWhatTheCardIsAbout()
        {
            foreach (int kind in Six)
                foreach (int pick in new[] { 1, 2 })
                    for (int seed = 1; seed <= 5; seed++)
                    {
                        var f = new RoadFight(Array.ConvertAll(Three(kind), RoadKits.Of), RoadKits.Road[2], seed, Each(2), fresh: kind, picks: Of((kind, pick)));
                        bool single = pick == 1 && (kind == Stone || kind == Ram || kind == Fire);
                        int seat = Who(f, kind).Seat;
                        Assert.AreEqual(7, f.Row.Count);
                        Assert.AreEqual((0, single ? 1 : 3), f.PieceAt(0), $"mask {kind}, card {pick}");
                        Assert.AreEqual(seat, f.Row[0].Seat);
                        if (single) for (int i = 0; i < 7; i += 2) { Assert.AreEqual(seat, f.Row[i].Seat); Assert.AreEqual(1, f.PieceAt(i).size); }
                        foreach (var h in f.Heroes) Assert.IsTrue(f.Row.Exists(b => b.Seat == h.Seat), "somebody of each");
                        RowIsRight(f);
                    }
        }

        // --- While it is under way ---

        /// <summary>Every card with every weapon of its hero.</summary>
        static IEnumerable<(int kind, int pick, int arm)> Cards()
        {
            foreach (int kind in Six)
                for (int arm = 0; arm < RoadKits.Of(kind).Arms; arm++)
                    foreach (int pick in new[] { 1, 2 }) yield return (kind, pick, arm);
        }

        /// <summary>He has just done his blocks in a crowd with big ones in it, one of them frozen and one that draws back, and what his card is about is in
        /// the middle of it: shots and small ones in the air, a second one due, roots and ice on the road, his wall on its way.</summary>
        static RoadFight Busy(int kind, int pick, int arm)
        {
            var f = Against(kind, pick, arm, (RoadKits.Sprout, 14), (RoadKits.Mossling, 1), (RoadKits.Boar, 1), (RoadKits.Bandit, 2));
            for (int i = 0; i < 14; i++) Walks(f, f.Foes[i], 70 + 34 * i, 60);
            for (int i = 14; i < 18; i++) Stand(f, f.Foes[i], 200 + 90 * (i - 14));
            f.Foes[17].Ice = f.Foes[17].IceOf = 3;
            // Not before the wall that is to roll: it would wait for that blow.
            if (kind != Stone || pick == 1)
            {
                f.Foes[14].HeavyIn = 0;
                Run(f, .05);
                Assert.AreSame(f.Foes[14], f.Closing);
            }
            foreach (int size in kind == Stone && pick == 1 ? new[] { 1 } : new[] { 3, 2, 1 }) Use(f, kind, size);
            Run(f, kind == Stone && pick == 2 ? 1.3 : kind == Frost && pick == 1 ? .03 : .1);
            f.Events.Clear();
            return f;
        }

        [Test]
        public void NothingStrikesOnceItIsLostOrWon()
        {
            foreach (var (kind, pick, arm) in Cards())
                for (int end = 0; end < 3; end++)
                {
                    string who = $"mask {kind}, card {pick}, weapon {arm}: ";
                    var f = Busy(kind, pick, arm);
                    int seat = Who(f, kind).Seat;
                    if (end == 1) foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
                    if (end == 2) foreach (var e in f.Foes) { e.Hp = 0; e.Down = true; }
                    if (end == 2) foreach (var e in f.aloft) e.doomed = true;
                    f.Step(Tick);
                    // (Those Stone's pan has tossed come down first: until then it is not won.)
                    if (end == 2 && kind == Stone && arm == 2) Run(f, 2);
                    Assert.AreEqual(end == 1, f.Lost, who);
                    Assert.AreEqual(end == 2, f.Won, who);
                    if (end == 0)
                    {
                        Run(f, 4);
                        // Ram's hook alone strikes once, in the moment of the press.
                        if (kind != Ram || arm == 0 || pick == 2) Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Hurt && e.By == seat), who + "left alone it goes on");
                        continue;
                    }
                    f.Events.Clear();
                    Run(f, 8);
                    // What flies may come down; and once it is won, whoever fell last still bursts. Nobody loses anything by it.
                    var wrong = f.Events.Where(e => e.Cue != RoadCue.Land && e.Cue != RoadCue.Struck && (f.Lost || e.Cue != RoadCue.Shards && e.Cue != RoadCue.Pop)).Select(e => e.Cue.ToString());
                    Assert.IsEmpty(string.Join(" ", wrong), who + (f.Won ? "won" : "lost"));
                    Assert.AreEqual(0, f.Rolling.Count + f.Beds.Count + f.Sheets.Count + f.Shots.Count + f.Waiting.Count, who);
                }
        }

        [Test]
        public void NobodyIsKnockedDownByTheStrikerSentBackOnceItIsLost()
        {
            var f = Against(Stone, 0, 0, (RoadKits.Mossling, 1), (RoadKits.Sprout, 5));
            for (int i = 1; i < 6; i++) Stand(f, f.Foes[i], 2000);
            var big = Ringed(f, .1);
            for (int i = 1; i < 6; i++) Stand(f, f.Foes[i], 260 + 40 * i, 24);
            Use(f, Stone, 1);
            Until(f, () => big.Rolls > 0, "he flies back", 1);
            foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
            f.Step(Tick);
            Assert.IsTrue(f.Lost);
            f.Events.Clear();
            Run(f, 1);
            Assert.AreEqual(0, Many(f, RoadCue.Hurt) + Many(f, RoadCue.Fall));
        }

        [Test]
        public void HeFallsInTheMiddleOfIt()
        {
            foreach (var (kind, pick, arm) in Cards())
            {
                string who = $"mask {kind}, card {pick}, weapon {arm}";
                var f = Busy(kind, pick, arm);
                var h = Who(f, kind);
                h.Hp = 0;
                h.Down = true;
                Run(f, 8, () => RowIsRight(f));
                Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Act || e.Cue == RoadCue.Back), who + ": he does no more");
                Assert.AreEqual(0, h.Out, who);
                Assert.AreEqual(0, f.Rolling.Count + f.Beds.Count + f.Sheets.Count + f.Shots.Count, who);
                foreach (var e in f.Foes) Assert.IsFalse(double.IsNaN(e.X) || double.IsNaN(e.Hp), who);
                Assert.IsFalse(f.Lost, who);
            }
        }

        [Test]
        public void ASecondOneIsNotThrownByWhoHasFallen()
        {
            foreach (var (kind, pick, arm, size) in new[] { (Fire, 1, 0, 1), (Fire, 1, 1, 1), (Fire, 2, 0, 3), (Fire, 2, 1, 2), (Bow, 2, 1, 2) })
                foreach (bool falls in new[] { false, true })
                {
                    var f = Against(kind, pick, arm, (RoadKits.Bandit, 1));
                    Stand(f, f.Foes[0], 300);
                    Use(f, kind, size);
                    Run(f, .1);
                    Who(f, kind).Down = falls;
                    Run(f, 1.5);
                    Assert.AreEqual(falls ? 1 : 2, Many(f, RoadCue.Act), $"mask {kind}, card {pick}, weapon {arm}, falls {falls}");
                }
        }

        [Test]
        public void EachCardAgainstAFrozenOneAChargingOneAndAGiant()
        {
            foreach (var (kind, pick, arm) in Cards())
                for (int what = 0; what < 4; what++)
                {
                    string who = $"mask {kind}, card {pick}, weapon {arm}, against " + new[] { "a frozen one", "a charging one", "a giant who draws back", "a big one that draws back" }[what];
                    var f = Against(kind, pick, arm, (what == 1 ? RoadKits.Boar : what == 2 ? RoadKits.Thornheart : RoadKits.Mossling, 1), (RoadKits.Sprout, 8));
                    for (int i = 1; i < 9; i++) Walks(f, f.Foes[i], 60 + 30 * i, 24);
                    var big = f.Foes[0];
                    if (what == 0) Stand(f, big, 260).Ice = big.IceOf = 5;
                    else
                    {
                        big.Hp = big.MaxHp = Whole;
                        big.X = Line(f) + (what == 1 ? 780 : 60) + big.Wide;
                        if (what > 1) { big.way = 1; big.HeavyIn = 0; }
                        Until(f, () => f.Closing == big, who + ": its ring closes", 2);
                        Assert.AreEqual(what == 1, big.Rams, who);
                    }
                    foreach (int size in new[] { 1, 3, 2, RoadFight.Round, 1, 1, 1 }) { Use(f, kind, size); Run(f, .15); }
                    Run(f, 4, () => RowIsRight(f));
                    Assert.IsFalse(big.Down, who);
                    // Stone's own wall hurts nobody but whom it sends back.
                    if (kind != Stone || what > 0) Assert.Less(big.Hp, big.MaxHp, who);
                    Assert.IsTrue(big.X > Line(f) && big.X < Line(f) + 1500, who + ": " + (big.X - Line(f)));
                    foreach (var e in f.Foes) Assert.IsFalse(double.IsNaN(e.X) || double.IsNaN(e.Hp), who);
                    Assert.IsFalse(f.Won || f.Lost, who);
                }
        }

        [Test]
        public void HoweverOftenItIsThrownItComesNearAgain()
        {
            foreach (var (kind, pick, size) in new[] { (Ram, 1, 1), (Ram, 2, 1), (Stone, 2, 3), (Frost, 2, 1), (Thorn, 1, 1) })
                foreach (int foe in new[] { RoadKits.Bandit, RoadKits.Toad, RoadKits.Revenant })
                {
                    var f = Against(kind, pick, 0, (foe, 1));
                    var one = Walks(f, f.Foes[0], 500);
                    int near = 0;
                    double far = 0;
                    // As often as his blocks come when half of them are his.
                    for (int i = 0; i < 10; i++)
                    {
                        bool comes = false;
                        Use(f, kind, size);
                        Run(f, RoadFight.Every * 2 * size, () => { comes |= one.X - one.Wide - Line(f) < one.Of.Reach + 30; far = Math.Max(far, one.X - Line(f)); });
                        if (comes) near++;
                    }
                    Assert.Greater(near, 2, $"mask {kind}, card {pick}, kind {foe}");
                    Assert.Less(far, 1000, $"mask {kind}, card {pick}, kind {foe}");
                }
        }

        /// <summary>What he presses next: single ones or three joined, whichever the cards are about, Stone's one when a ring has almost closed.</summary>
        static int Next(RoadFight f, int pick)
        {
            bool soon = f.Closing != null && f.Closing.Wind * (1 - f.Closing.Gather) < .3;
            for (int i = 0; i < f.Row.Count;)
            {
                int size = f.PieceAt(i).size;
                if (!f.Row[i].Round && size == (pick == 1 ? 1 : 3) && (soon || pick == 2 || f.Heroes[f.Row[i].Seat].Kind != Stone)) return f.Row[i].Id;
                i += size;
            }
            return f.Row.Count == RoadFight.Places ? f.Row[0].Id : 0;
        }

        [Test]
        public void AWholeFightWithEveryCard()
        {
            foreach (var (team, pick, cues) in new[]
            {
                (new[] { Stone, Fire, Bow }, 1, new[] { RoadCue.Back, RoadCue.Quills }), (new[] { Stone, Fire, Bow }, 2, new[] { RoadCue.Rolls }),
                (new[] { Ram, Frost, Thorn }, 1, new[] { RoadCue.Shards }), (new[] { Ram, Frost, Thorn }, 2, new[] { RoadCue.Struck, RoadCue.Slips })
            })
            {
                string who = string.Join(" ", team) + ", card " + pick;
                var seen = new HashSet<RoadCue>();
                // One row of blocks need not bring them all.
                foreach (int seed in new[] { 7, 11, 19 })
                {
                    if (seed > 7 && cues.All(seen.Contains)) break;
                    var f = new RoadFight(Array.ConvertAll(team, RoadKits.Of), RoadKits.Road[4], seed, Each(4), picks: Each(pick)) { Safe = true };
                    for (int n = 0; n < 240 * 60 && !f.Won; n++)
                    {
                        f.Step(Tick);
                        if (n % 15 == 0) f.Play(Next(f, pick));
                        // Three of Stone's seldom lie side by side for a hand that waits for nothing.
                        if (n == 600 && pick == 2 && team[0] == Stone) Use(f, Stone, 3);
                        foreach (var e in f.Events) seen.Add(e.Cue);
                        f.Events.Clear();
                        RowIsRight(f);
                        foreach (var e in f.Foes)
                        {
                            if (e.Down) continue;
                            Assert.Less(e.Quills, RoadFight.QuillsIn, who);
                            Assert.IsTrue(e.Hp > 0 && e.Hp <= e.MaxHp, who);
                            Assert.Less(Math.Abs(e.Shove), 900, who);
                            Assert.Less(e.X, Line(f) + 5000, who);
                            if (f.Shots.Count == 0) Assert.AreEqual(0, e.meant, 1e-6, who + ": no arrow flies, and one is still spared");
                        }
                    }
                    Assert.IsTrue(f.Won, who);
                    Run(f, 3);
                    Assert.AreEqual(0, Many(f, RoadCue.Hurt), who);
                }
                foreach (var c in cues) Assert.IsTrue(seen.Contains(c), who + ": " + c);
            }
        }

        // --- What is kept ---

        [Test]
        public void ACardIsChosenFromTheThirdLevelOnAndMayBeChanged()
        {
            var g = new RoadGains { Paper = 9999 };
            Assert.IsFalse(g.Picking(Fire) || g.Waits(Fire));
            Assert.IsFalse(g.Pick(Fire, 1), "his first level");
            g.Give(Fire);
            Assert.IsFalse(g.Picking(Fire) || g.Pick(Fire, 1), "his second");
            g.Give(Fire);
            Assert.IsTrue(g.Picking(Fire) && g.Waits(Fire));
            int paper = g.Paper;
            Assert.IsFalse(g.Pick(Fire, 0) || g.Pick(Fire, 3) || g.Pick(Fire, -1), "there are two");
            Assert.IsTrue(g.Waits(Fire));
            Assert.IsTrue(g.Pick(Fire, 2));
            Assert.IsFalse(g.Waits(Fire));
            Assert.IsFalse(g.Pick(Fire, 2), "he wears it already");
            Assert.AreEqual(Fire, g.Newest, "the next fight shows it");
            Assert.IsTrue(g.Pick(Fire, 1));
            Assert.AreEqual(1, g.Picks[Fire]);
            Assert.AreEqual(paper, g.Paper, "it costs nothing");
            // One who is not his wears none, however strong the file says he is.
            g.Steps[Ram] = 5;
            Assert.IsFalse(g.Picking(Ram) || g.Waits(Ram) || g.Pick(Ram, 1));
            g.Home = 5000;
            Assert.IsTrue(g.Take(Ram));
            Assert.IsTrue(g.Waits(Ram));
        }

        [Test]
        public void WhoComesToHisThirdLevelAtHomeWaitsForACardToo()
        {
            var g = new RoadGains { Paper = 9999, Home = 5000 };
            g.Take(Frost);
            foreach (int k in new[] { Stone, Fire, Bow, Stone, Fire, Bow }) g.Give(k);
            Assert.AreEqual(2, g.StepsOf(Frost));
            Assert.IsTrue(g.Waits(Frost));
            Assert.IsTrue(g.Pick(Frost, 1));
            Assert.AreNotEqual(Frost, g.Newest, "he does not go: his card is not what the next fight shows");
            g.Swap(Frost, Bow);
            Assert.AreEqual(Frost, g.Newest);
        }

        [Test]
        public void AFileIsMendedCardByCard()
        {
            var g = new RoadGains { Steps = Each(2), Picks = new[] { 7, -3, 2 } };
            g.Mend();
            Assert.AreEqual(MaskClimb.Kinds, g.Picks.Length);
            Assert.AreEqual(2, g.Picks[Bow], "there are only two");
            Assert.AreEqual(0, g.Picks[Fire]);
            Assert.AreEqual(0, g.Picks[2], "a mask that walks no road");
            Assert.AreEqual(0, g.Picks[Stone]);
            g = new RoadGains { Steps = Of((Stone, 1), (Fire, 2)), Picks = Each(1) };
            g.Mend();
            Assert.AreEqual(0, g.Picks[Stone], "below his third level");
            Assert.AreEqual(1, g.Picks[Fire]);
            g.Mend();
            Assert.AreEqual(1, g.Picks[Fire], "and it stays so");
            foreach (var none in new[] { null, new int[0] })
            {
                g = new RoadGains { Steps = Each(3), Picks = none };
                g.Mend();
                CollectionAssert.AreEqual(Each(0), g.Picks);
            }
        }

        [Test]
        public void ThereAreTenLevelsAndNoMore()
        {
            Assert.AreEqual(10, RoadGains.Levels);
            var g = new RoadGains { Paper = 5000 };
            int spent = 0, last = 0;
            for (int level = 1; level < 10; level++)
            {
                Assert.IsFalse(g.Full(Bow), "level " + level);
                int price = g.Price(Bow);
                Assert.AreEqual(RoadGains.PriceOf(level - 1), price);
                Assert.Greater(price, last, "each one more than the one before");
                g.Paper = price - 1;
                Assert.IsFalse(g.CanGive(Bow) || g.Give(Bow), "not enough of it");
                g.Paper = 5000 - spent;
                Assert.IsTrue(g.CanGive(Bow) && g.Give(Bow));
                spent += last = price;
                Assert.AreEqual(5000 - spent, g.Paper);
            }
            Assert.AreEqual(9, g.StepsOf(Bow));
            Assert.IsTrue(g.Full(Bow));
            Assert.IsFalse(g.CanGive(Bow) || g.Give(Bow), "the tenth is the last one");
            Assert.AreEqual(5000 - spent, g.Paper);
            Assert.AreEqual(9, g.StepsOf(Bow));
            foreach (int odd in new[] { -5, 9, 99 }) Assert.Greater(RoadGains.PriceOf(odd), 0);
        }

        [Test]
        public void AFileFromTheDaysWithoutALastLevelComesDownToTheTenth()
        {
            var g = new RoadGains { Paper = 12, Steps = Of((Stone, 14), (Fire, 9), (Bow, -2)), Picks = Of((Stone, 2)) };
            g.Mend();
            Assert.AreEqual(9, g.StepsOf(Stone));
            Assert.AreEqual(9, g.StepsOf(Fire));
            Assert.AreEqual(0, g.StepsOf(Bow));
            Assert.IsTrue(g.Full(Stone) && g.Full(Fire));
            Assert.AreEqual(2, g.Picks[Stone]);
            Assert.IsTrue(g.Waits(Fire));
            Assert.AreEqual(12, g.Paper);
        }

        [Test]
        public void TheCardsAreWrittenDownLikeTheOtherLists()
        {
            // What Unity's JsonUtility keeps: open fields that may be written.
            var picks = typeof(RoadGains).GetField("Picks");
            var holds = typeof(RoadGains).GetField("Holds");
            Assert.AreEqual(holds.FieldType, picks.FieldType);
            Assert.AreEqual(holds.Attributes, picks.Attributes);
            var g = new RoadGains { Steps = Each(2) };
            g.Pick(Stone, 2);
            g.Pick(Bow, 1);
            var read = JsonConvert.DeserializeObject<RoadGains>(JsonConvert.SerializeObject(g));
            read.Mend();
            CollectionAssert.AreEqual(g.Picks, read.Picks);
            // A file from before there were cards.
            read = JsonConvert.DeserializeObject<RoadGains>("{\"Paper\":12,\"Steps\":[0,2]}");
            read.Mend();
            CollectionAssert.AreEqual(Each(0), read.Picks);
            Assert.IsTrue(read.Waits(Fire));
            Assert.IsFalse(read.Waits(Stone));
        }

        // --- The heroes' page ---

        static RoadFight Page(int kind, int pick, int arm = 0, int steps = 2)
        {
            var f = RoadFight.ForYard();
            Assert.AreSame(Who(f, kind), f.Enter(kind, steps, arm, pick));
            f.Full();
            Run(f, .1);
            return f;
        }

        static int Standing(RoadFight f, bool small) => f.Foes.Count(e => !e.Down && e.Of.Small == small);

        [Test]
        public void OnThePageNobodyBitesAndNobodyIsWonOrLost()
        {
            foreach (int kind in Six)
            {
                var f = Page(kind, 0);
                var h = f.Stands;
                double x = h.X;
                Assert.AreEqual(9, Standing(f, true));
                Assert.AreEqual(1, Standing(f, false));
                for (int i = 0; i < 12 * 60; i++) f.Step(Tick);
                Assert.AreEqual(h.MaxHp, h.Hp);
                Assert.AreEqual(x, h.X, "he stands");
                Assert.AreEqual(0, f.Events.Count(e => e.Cue != RoadCue.Wake), "nobody does anything unasked");
                foreach (var e in f.Foes) e.Hp = 0;
                foreach (var e in f.Foes) e.Down = true;
                for (int i = 0; i < 6 * 60; i++) f.Step(Tick);
                Assert.IsFalse(f.Won || f.Lost);
                Assert.AreEqual(9, Standing(f, true), "the next ones are there");
                Assert.AreEqual(1, Standing(f, false));
                Assert.AreSame(h, f.Front);
            }
        }

        [Test]
        public void EveryHeroDoesEveryBlockThereAndStrikesSomebody()
        {
            foreach (int kind in Six)
                for (int arm = 0; arm < RoadKits.Of(kind).Arms; arm++)
                    for (int pick = 0; pick <= 2; pick++)
                    {
                        var f = Page(kind, pick, arm);
                        for (int size = 1; size <= RoadFight.Round; size++)
                        {
                            string who = $"mask {kind}, weapon {arm}, card {pick}, {size}";
                            Assert.GreaterOrEqual(Standing(f, true), 4, who);
                            Assert.AreEqual(1, Standing(f, false), who);
                            f.Events.Clear();
                            f.Cast(size);
                            // Stone's own wall throws them back and hurts nobody.
                            bool thrown = kind == Stone && f.Foes.Any(e => e.Air > 0 && e.Shove > 0);
                            Run(f, 1);
                            Assert.IsTrue(thrown || f.Events.Exists(e => e.Cue == RoadCue.Hurt && e.By == f.Stands.Seat && e.Size > 0), who + " strikes nobody");
                            Run(f, 5);
                            Assert.Less(f.Foes.Count, 40, who + ": the fallen are taken away");
                            Assert.IsFalse(f.Foes.Any(e => e.Down && f.Time > e.fell + 3.1), who);
                        }
                    }
        }

        [Test]
        public void TheBigOneDrawsBackWhenItIsAskedTo()
        {
            foreach (var (kind, pick, arm) in Cards())
            {
                string who = $"mask {kind}, card {pick}, weapon {arm}";
                var f = Page(kind, pick, arm);
                Run(f, 1);
                Assert.IsTrue(f.Rears(), who);
                Assert.IsFalse(f.Rears(), "one ring at a time");
                Run(f, 1.1);
                f.Cast(1);
                Run(f, .6);
                Assert.IsNull(f.Closing, who + ": it is over");
                Assert.AreEqual(f.Stands.MaxHp, f.Stands.Hp, "it takes nothing");
                Assert.AreEqual(kind == Stone && pick == 1 ? 1 : 0, Many(f, RoadCue.Back), who);
                Assert.AreEqual(0, f.Row.Count, "there is no row");
                Run(f, 6);
                Assert.IsTrue(f.Rears(), who + ": and again");
            }
        }

        [Test]
        public void AnotherOneFindsNothingOfTheOneBeforeOnTheRoad()
        {
            foreach (var (kind, pick, arm) in Cards())
                foreach (double after in new[] { .05, .7 })
                {
                    string who = $"mask {kind}, card {pick}, weapon {arm}, after {after}";
                    var f = Page(kind, pick, arm);
                    int seat = f.Stands.Seat;
                    foreach (int size in new[] { RoadFight.Round, 2, 1, 3 }) f.Cast(size);
                    Run(f, after);
                    int other = kind == Thorn ? Frost : Thorn;
                    f.Enter(other, 2, 0, 0);
                    Assert.AreEqual(0, f.Shots.Count + f.Waiting.Count + f.Beds.Count + f.Sheets.Count + f.Rolling.Count, who);
                    Assert.AreEqual(0, f.Wall, who);
                    Assert.AreEqual(0, Who(f, kind).Out, who);
                    f.Events.Clear();
                    Run(f, 4);
                    Assert.IsFalse(f.Events.Exists(e => e.By == seat || e.Who == Who(f, kind).Id), who);
                    Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Shards || e.Cue == RoadCue.Pop || e.Cue == RoadCue.Struck || e.Cue == RoadCue.Rolls), who);
                }
        }

        [Test]
        public void AnotherOneFindsNothingOfTheOneBeforeOnTheMonsters()
        {
            foreach (int kind in new[] { Frost, Bow })
            {
                var f = Page(kind, 1);
                f.Cast(1);
                Run(f, .5);
                Assert.IsTrue(f.Foes.Any(e => !e.Down && (e.Ice > 0 || e.Quills > 0)), "he did something to them");
                f.Enter(Thorn, 2, 0, 0);
                Assert.IsFalse(f.Foes.Any(e => !e.Down && e.Ice > 0), "nobody stands frozen any more");
                Assert.IsFalse(f.Foes.Any(e => !e.Down && e.Quills > 0), "no arrow sticks in one");
            }
        }

        [Test]
        public void WithAnotherWeaponAndBackHisArrowsSpareNobody()
        {
            var f = Page(Bow, 2);
            // Sixteen arrows for ten of them.
            f.Cast(1);
            f.Enter(Bow, 2, 1, 2);
            f.Enter(Bow, 2, 0, 2);
            var small = f.Foes.Where(e => e.Of.Small).ToList();
            f.Cast(3);
            Run(f, .7);
            Assert.AreEqual(0, small.Count(e => !e.Down));
        }

        [Test]
        public void WithAnotherWeaponTheBlowThatWasComingIsCalledOff()
        {
            foreach (int kind in new[] { Stone, Fire, Bow })
            {
                var f = Page(kind, 0);
                Assert.IsTrue(f.Rears());
                Run(f, .9);
                f.Enter(kind, 2, 1, 0);
                Assert.IsNull(f.Closing);
                f.Events.Clear();
                Run(f, 1.5);
                Assert.AreEqual(0, f.Events.Count(e => e.Cue != RoadCue.Wake), "nothing falls on him");
                Assert.AreEqual(1, Standing(f, false));
                Assert.IsTrue(f.Rears(), "and it draws back when it is asked to");
            }
        }

        [Test]
        public void OnThePageNobodyIsStruckBeforeHeCanBeSeen()
        {
            const double sees = 560;
            foreach (int kind in Six)
                for (int arm = 0; arm < RoadKits.Of(kind).Arms; arm++)
                {
                    var f = Page(kind, 0, arm);
                    // More of them than ever stand there: the last of them can still be reached.
                    f.Come(9);
                    Run(f, 4);
                    foreach (var e in f.Foes) Assert.LessOrEqual(e.X - e.Wide - Line(f), sees, $"mask {kind}, weapon {arm}");
                    // Ram runs on past the first one he meets. (And who stands beside the one a fire falls on burns too.)
                    if (kind == Ram) continue;
                    foreach (var e in f.Foes) { e.Hp = 0; e.Down = true; }
                    f.Cast(1);
                    Run(f, .85);
                    Assert.IsTrue(f.Foes.Any(e => !e.Down), "the next ones come");
                    for (int i = 0; i < 6 * 60; i++)
                    {
                        if (i % 24 == 0) f.Cast(3);
                        f.Events.Clear();
                        f.Step(Tick);
                        foreach (var o in f.Events.Where(o => o.Cue == RoadCue.Hurt && o.By == f.Stands.Seat))
                        {
                            var e = f.Foes.Find(x => x.Id == o.Who);
                            if (e != null && !e.Down) Assert.LessOrEqual(e.X - e.Wide - Line(f), sees + 100, $"mask {kind}, weapon {arm}");
                        }
                    }
                }
        }

        [Test]
        public void AnotherOneComesWhileARingClosesAndTheNextBigOneDrawsBackToo()
        {
            var f = Page(Stone, 1);
            Assert.IsTrue(f.Rears());
            Run(f, .3);
            f.Enter(Fire, 2, 0, 0);
            f.Full();
            Run(f, 5);
            Assert.IsTrue(f.Rears());
        }

        [Test]
        public void AnotherOneComesWhileARingClosesAndTheWallStillEndsAndRolls()
        {
            var f = Page(Stone, 2);
            Assert.IsTrue(f.Rears());
            Run(f, .3);
            f.Enter(Fire, 2, 0, 0);
            f.Full();
            Run(f, 1);
            f.Enter(Stone, 2, 0, 2);
            f.Full();
            f.Cast(3);
            Run(f, 5);
            Assert.AreEqual(0, f.Wall);
            Assert.AreEqual(1, Many(f, RoadCue.Rolls));
        }
    }

    /// <summary>The cards in the road's own file (Game/Screens/RoadStore.cs). These need the editor: Unity itself writes the file.</summary>
    public class ClimbRoadPickStoreTests
    {
        string file;

        [SetUp]
        public void Own()
        {
            file = Path.Combine(Path.GetTempPath(), "road-" + Guid.NewGuid().ToString("N") + ".json");
            RoadStore.Use(file);
        }

        [TearDown]
        public void Back()
        {
            RoadStore.Use(null);
            foreach (string f in new[] { file, file + ".new", file + ".unreadable", file + ".before" }) if (File.Exists(f)) File.Delete(f);
        }

        [Test]
        public void The_cards_they_wear_are_there_again()
        {
            RoadStore.Gains.Steps[MaskClimb.Stone] = 3;
            RoadStore.Gains.Steps[MaskClimb.Fire] = 2;
            Assert.IsTrue(RoadStore.Gains.Pick(MaskClimb.Stone, 2));
            Assert.IsTrue(RoadStore.Gains.Pick(MaskClimb.Fire, 1));
            RoadStore.Save();
            RoadStore.Use(file);
            Assert.AreEqual(2, RoadStore.Gains.Picks[MaskClimb.Stone]);
            Assert.AreEqual(1, RoadStore.Gains.Picks[MaskClimb.Fire]);
            Assert.IsFalse(RoadStore.Gains.Waits(MaskClimb.Stone));
        }

        [Test]
        public void A_file_from_before_the_cards_opens_and_they_wait()
        {
            File.WriteAllText(file, "{\"Paper\":12,\"Won\":3,\"Steps\":[2,1,0,0,0,0,14,0,0,0]}");
            Assert.AreEqual(12, RoadStore.Gains.Paper);
            Assert.AreEqual(MaskClimb.Kinds, RoadStore.Gains.Picks.Length);
            Assert.IsTrue(RoadStore.Gains.Waits(MaskClimb.Bow));
            Assert.IsFalse(RoadStore.Gains.Waits(MaskClimb.Fire), "his second level");
            Assert.AreEqual(9, RoadStore.Gains.StepsOf(MaskClimb.Stone), "the tenth level is the last");
            Assert.IsTrue(RoadStore.Gains.Waits(MaskClimb.Stone));
        }
    }
}
