using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The second weapons of Ram, Frost and Thorn (RoadArms.cs, 2026-12-24): the chain hook, the fishing rod, the seed bag.</summary>
    public class ClimbRoadArmTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0, Whole = 9e5;
        static int next = 200000;

        static int[] Of(params (int kind, int value)[] some)
        {
            var r = new int[RoadKits.Kinds];
            foreach (var (kind, value) in some) r[kind] = value;
            return r;
        }

        static double Line(RoadFight f) => f.Front.X + f.Front.Wide;
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);

        /// <summary>So many seconds, the heroes held where they stand.</summary>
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

        /// <summary>He with his second weapon and two others against these; nobody strikes by himself, and they neither walk nor strike.</summary>
        static RoadFight Against(int kind, int pick, params (int kind, int many)[] who)
        {
            var three = kind == Ram ? new[] { Ram, Fire, Bow } : new[] { Stone, kind, Bow };
            var steps = Enumerable.Repeat(2, RoadKits.Kinds).ToArray();
            var f = new RoadFight(Array.ConvertAll(three, RoadKits.Of), new RoadStop { Waves = new[] { who } }, 3, steps, Of((kind, 1)), picks: Of((kind, pick)));
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .3);
            Assert.AreEqual(1, Who(f, kind).Arm);
            for (int i = 0; i < f.Foes.Count; i++) Stand(f, f.Foes[i], 3000 + 60 * i);
            f.Events.Clear();
            return f;
        }

        static RoadUnit Stand(RoadFight f, RoadUnit e, double px, double hp = Whole)
        {
            e.X = Line(f) + px;
            e.Fast = e.Might = e.Shove = e.Air = e.Ice = 0;
            e.HeavyIn = 1e9;
            e.way = 1;
            e.Hp = e.MaxHp = hp;
            return e;
        }

        static void Use(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = next++, Seat = Who(f, kind).Seat, Round = size == RoadFight.Round });
            Assert.AreEqual(size, f.Play(f.Row[0].Id));
            foreach (var h in f.Heroes) h.Cool = 1e9;
        }

        /// <summary>It draws back now.</summary>
        static void Rears(RoadFight f, RoadUnit e)
        {
            e.HeavyIn = 0;
            Run(f, .1);
            Assert.AreSame(e, f.Closing);
            f.Events.Clear();
        }

        static double Took(RoadFight f, RoadUnit e) => f.Events.Where(o => o.Cue == RoadCue.Hurt && o.Who == e.Id).Sum(o => o.Amount);

        // --- The chain hook ---

        [Test]
        public void TheHookPullsThemIntoOneHeapBeforeTheHeroes([Values(1, 2, 3)] int size)
        {
            var f = Against(Ram, 0, (RoadKits.Sprout, 8), (RoadKits.Mossling, 1));
            for (int i = 0; i < 8; i++) Stand(f, f.Foes[i], 120 + 30 * i, i < 4 ? 20 : Whole);
            Stand(f, f.Foes[8], 260);
            double x = Who(f, Ram).X;
            Use(f, Ram, size);
            foreach (var e in f.Foes) Assert.Greater(Took(f, e), 0, "each is hit in the moment of the press");
            Run(f, .6);
            Assert.IsTrue(f.Foes.TrueForAll(e => !e.Down), "nobody small falls by it: the heap is there for the others");
            foreach (var e in f.Foes) Assert.LessOrEqual(e.X - e.Wide - Line(f), e.Of.Reach + 20, "in one heap right before them");
            Assert.AreEqual(x, Who(f, Ram).X);
            Assert.AreEqual(0, Who(f, Ram).Out, "he stays in his place");
            Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Heaped));
            Assert.AreEqual(9, f.Events.Find(e => e.Cue == RoadCue.Heaped).Amount);
            Assert.IsEmpty(f.Hooks);
        }

        [Test]
        public void ABiggerHookReachesFartherAndDazesLonger()
        {
            double far = 0, daze = 0;
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(Ram, 0, (RoadKits.Bandit, 14));
                for (int i = 0; i < 14; i++) Stand(f, f.Foes[i], 80 + 80 * i);
                Use(f, Ram, size);
                double most = f.Foes.Where(e => Took(f, e) > 0).Max(e => e.X), long_ = f.Foes.Max(e => e.Daze);
                Assert.Greater(most, far);
                Assert.Greater(long_, daze);
                far = most;
                daze = long_;
            }
        }

        [Test]
        public void NobodyIsPulledAwayFromTheHeroes()
        {
            var f = Against(Ram, 0, (RoadKits.Sprout, 3));
            Stand(f, f.Foes[0], 30);
            Stand(f, f.Foes[1], 60);
            Stand(f, f.Foes[2], 300);
            var were = f.Foes.ConvertAll(e => e.X);
            Use(f, Ram, 2);
            Run(f, .8, () => { for (int i = 0; i < 3; i++) Assert.LessOrEqual(f.Foes[i].X, were[i] + 1e-6); });
        }

        [Test]
        public void WhoIsDazedDoesNothingAndThenGoesOn()
        {
            var f = Against(Ram, 0, (RoadKits.Bandit, 1));
            var e = Stand(f, f.Foes[0], 200);
            e.Fast = 1;
            e.Might = 5;
            Use(f, Ram, 1);
            f.Events.Clear();
            Run(f, RoadHook.Out + RoadHook.Back + RoadFight.Dazes(1) - .05);
            Assert.IsFalse(f.Events.Exists(o => o.Cue == RoadCue.Blow && o.Who == e.Id));
            Run(f, 2.5);
            Assert.IsTrue(f.Events.Exists(o => o.Cue == RoadCue.Blow && o.Who == e.Id));
        }

        [Test]
        public void TheHookAndTheRodStopABlowAsTheFirstWeaponsDo([Values(Ram, Frost)] int kind, [Values(1, 2, 3)] int size, [Values(false, true)] bool giant)
        {
            var f = Against(kind, 0, (giant ? Array.FindIndex(RoadKits.Foes, k => k.Boss) : RoadKits.Mossling, 1), (RoadKits.Sprout, 3));
            var big = f.Foes.Find(e => !e.Of.Small);
            foreach (var e in f.Foes) if (e != big) Stand(f, e, 100);
            Stand(f, big, big.Wide + 60);
            Rears(f, big);
            double x = big.X;
            Use(f, kind, size);
            Assert.AreEqual(!giant || size == 3, f.Events.Exists(e => e.Cue == RoadCue.Broken && e.Who == big.Id));
            if (!giant) return;
            Run(f, .5, () => Assert.IsFalse(big.Swung || big.Dragged, "a giant is neither pulled nor lifted"));
            Assert.LessOrEqual(Math.Abs(big.X - x), 40);
            Assert.Greater(Took(f, big), 0);
        }

        // --- The fishing rod ---

        [Test]
        public void OneBlockLiftsNoBigOneTwoDo()
        {
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(Frost, 0, (RoadKits.Sprout, 3), (RoadKits.Bandit, 1), (RoadKits.Mossling, 1));
                for (int i = 0; i < 3; i++) Stand(f, f.Foes[i], 100 + 20 * i);
                var middle = Stand(f, f.Foes[3], 500);
                var big = Stand(f, f.Foes[4], 800);
                Use(f, Frost, size);
                Assert.IsTrue((size == 1 ? middle : big).Swung, size + " joined");
                Assert.AreEqual(1, f.Foes.Count(e => e.Swung));
                double high = 0;
                Run(f, .6, () => high = Math.Max(high, f.Foes.Max(e => e.High)));
                Assert.Greater(high, 150, "he goes up in an arc");
                var on = size == 1 ? middle : big;
                Assert.AreEqual(120, on.X - Line(f), 70, "and down on the others");
                for (int i = 0; i < 3; i++) Assert.AreEqual(Took(f, on), Took(f, f.Foes[i]), 1e-6, "all of them feel the same, he too: one number is said of it");
                Assert.IsTrue(on.Ice > 0 && f.Foes[0].Ice > 0, "they stand in ice");
                Assert.AreEqual(0, on.High);
            }
        }

        [Test]
        public void WhoDrawsBackIsHookedFirst()
        {
            var f = Against(Frost, 0, (RoadKits.Bandit, 2), (RoadKits.Mossling, 2));
            Stand(f, f.Foes[0], 120);
            Stand(f, f.Foes[1], 160);
            Stand(f, f.Foes[2], 180);
            var far = Stand(f, f.Foes[3], 300);
            Rears(f, far);
            Use(f, Frost, 2);
            Assert.IsTrue(far.Swung);
            Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Broken && e.Who == far.Id));

            f = Against(Frost, 0, (RoadKits.Bandit, 1), (RoadKits.Mossling, 1));
            Stand(f, f.Foes[0], 120);
            var big = Stand(f, f.Foes[1], 180);
            Rears(f, big);
            Use(f, Frost, 1);
            Assert.IsFalse(big.Swung, "too heavy for one block");
            Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Jerked && e.Who == big.Id));
            Assert.IsNull(f.Foes.Find(e => e.Swung));
        }

        /// <summary>Off the ground nothing holds it there any more: it is neither pressed flat nor nailed down by Ranger's arrows (they slid along under it while it flew).</summary>
        [Test]
        public void OnTheLineItIsNeitherFlatNorNailedDown()
        {
            var f = Against(Frost, 0, (RoadKits.Bandit, 1));
            var e = Stand(f, f.Foes[0], 90);
            e.Flat = e.FlatOf = 1.2;
            e.Nailed = 2;
            Use(f, Frost, 1);
            for (int i = 0; i < 60 && !e.Swung; i++) Run(f, Tick);
            Assert.IsTrue(e.Swung);
            Assert.AreEqual((0.0, 0.0), (e.Flat, e.Nailed));
        }

        [Test]
        public void OneAloneIsSlammedWhereHeStands()
        {
            var f = Against(Frost, 0, (RoadKits.Bandit, 1));
            var e = Stand(f, f.Foes[0], 400);
            double x = e.X;
            Use(f, Frost, 1);
            Run(f, .6);
            Assert.AreEqual(x, e.X, 1);
            Assert.Greater(Took(f, e), 0);
        }

        // --- The seed bag ---

        [Test]
        public void FlowersStandBesideTheHeroesSpitAndWither([Values(1, 2, 3)] int size)
        {
            var f = Against(Thorn, 0, (RoadKits.Mossling, 1), (RoadKits.Bandit, 3));
            foreach (var h in f.Heroes) h.Hp = 50;
            for (int i = 0; i < 4; i++) Stand(f, f.Foes[i], 200 + 100 * i);
            Stand(f, f.Foes.Find(e => e.Of.HeavyEvery > 0), 700);
            Use(f, Thorn, size);
            Assert.AreEqual(size, f.Flowers.Count);
            Assert.AreEqual(size == 3 ? 1 : 0, f.Flowers.Count(w => w.Big));
            Assert.IsTrue(f.Flowers.TrueForAll(w => w.X < Line(f)));
            Assert.AreEqual(size, f.Flowers.Select(w => (w.X, w.Lane)).Distinct().Count());
            var all = f.Flowers.ToList();
            Run(f, RoadFight.FlowerTime - .1);
            Assert.AreEqual(size, f.Flowers.Count);
            foreach (var w in all) Assert.AreEqual(6, w.Spat, 1);
            Run(f, 1);
            Assert.IsEmpty(f.Flowers);
            Assert.IsEmpty(f.Shots);
            foreach (var h in f.Heroes) Assert.AreEqual(50, h.Hp, "no healing");
            var big = f.Foes.Find(e => e.Of.HeavyEvery > 0);
            Assert.AreEqual(size == 3, Took(f, big) > 0, "only the sunflower goes for the biggest");
            Assert.Greater(Took(f, f.Foes.Where(e => e != big).OrderBy(e => e.X).First()), 0, "the small ones for the nearest");
        }

        [Test]
        public void ManyFlowersNeverStandInEachOther()
        {
            var f = Against(Thorn, 0, (RoadKits.Bandit, 1));
            for (int i = 0; i < 4; i++) { Use(f, Thorn, 3); Run(f, .1); }
            Assert.AreEqual(12, f.Flowers.Count);
            foreach (var a in f.Flowers) foreach (var b in f.Flowers) if (a.Id < b.Id && a.Big == b.Big) Assert.IsTrue(Math.Abs(a.X - b.X) > 30 || Math.Abs(a.Lane - b.Lane) > .5);
        }

        // --- The skills of the third level with them ---

        [Test]
        public void FuryCountsForTheHookToo()
        {
            var f = Against(Ram, 1, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 100);
            Use(f, Ram, 1);
            Run(f, .2);
            Use(f, Ram, 1);
            CollectionAssert.AreEqual(new[] { 1, 2 }, f.Events.Where(e => e.Cue == RoadCue.Act).Select(e => e.Size));
        }

        [Test]
        public void SmallOnesCrashIntoTheBigOneInTheHeap()
        {
            double Big(int pick)
            {
                var f = Against(Ram, pick, (RoadKits.Sprout, 6), (RoadKits.Mossling, 1));
                for (int i = 0; i < 6; i++) Stand(f, f.Foes[i], 100 + 20 * i);
                Stand(f, f.Foes[6], 300);
                Use(f, Ram, 2);
                Run(f, 1);
                Assert.AreEqual(pick == 2 ? 6 : 0, f.Events.Count(e => e.Cue == RoadCue.Struck));
                return Took(f, f.Foes[6]);
            }
            Assert.Greater(Big(2), Big(0));
        }

        [Test]
        public void TheyCrashOnlyIntoAGiantWhoStandsThere([Values(false, true)] bool near)
        {
            var f = Against(Ram, 2, (RoadKits.Sprout, 6), (Array.FindIndex(RoadKits.Foes, k => k.Boss), 1));
            for (int i = 0; i < 6; i++) Stand(f, f.Foes[i], 100 + 20 * i);
            var giant = Stand(f, f.Foes[6], 0);
            giant.X += giant.Wide + (near ? giant.Of.Reach + 20 : 800);
            Use(f, Ram, 3);
            Run(f, 1);
            Assert.AreEqual(near ? 6 : 0, f.Events.Count(e => e.Cue == RoadCue.Struck));
        }

        [Test]
        public void WhoFliesAsTheHookComesIsNotDroppedInOneFrame()
        {
            var f = Against(Ram, 0, (RoadKits.Sprout, 1));
            var e = Stand(f, f.Foes[0], 300);
            e.AirOf = .6;
            e.Air = .3;
            double high = e.High;
            Assert.Greater(high, 70);
            Use(f, Ram, 3);
            bool dragged = false;
            Run(f, .6, () =>
            {
                Assert.Less(Math.Abs(e.High - high), 14, "it comes down, it does not jump");
                high = e.High;
                dragged |= e.Dragged;
            });
            Assert.IsTrue(dragged);
            Assert.AreEqual(0, e.High);
        }

        [Test]
        public void WhoHangsOnTheLineAsItIsLostComesDownFromThere([Values(.1, .2, .3)] double after)
        {
            var f = Against(Frost, 0, (RoadKits.Bandit, 2));
            Stand(f, f.Foes[0], 200);
            Stand(f, f.Foes[1], 500);
            Use(f, Frost, 1);
            Run(f, after);
            var e = f.Foes.Find(o => o.Swung);
            double high = e.High;
            Assert.Greater(high, 0);
            foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
            f.Step(Tick);
            Assert.IsTrue(f.Lost);
            Assert.IsFalse(e.Swung);
            Assert.AreEqual(high, e.High, 30, "from where he was");
        }

        [Test]
        public void WhoFallsInTheSlamBurstsAndTheSlamLeavesIce()
        {
            var f = Against(Frost, 1, (RoadKits.Sprout, 5));
            for (int i = 0; i < 5; i++) Stand(f, f.Foes[i], 200 + 15 * i, 5);
            Use(f, Frost, 2);
            Run(f, .8);
            Assert.IsTrue(f.Foes.TrueForAll(e => e.Down));
            Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Shards));

            f = Against(Frost, 2, (RoadKits.Bandit, 3));
            for (int i = 0; i < 3; i++) Stand(f, f.Foes[i], 300 + 20 * i);
            Use(f, Frost, 1);
            Assert.IsEmpty(f.Sheets, "not before he comes down");
            Run(f, .5);
            Assert.AreEqual(1, f.Sheets.Count);
            Assert.IsTrue(f.Sheets[0].X0 < f.Foes[0].X && f.Sheets[0].X1 > f.Foes[0].X);
        }

        [Test]
        public void RootsGrowWithTheFlowersAndWitheringOnesBurst()
        {
            var f = Against(Thorn, 1, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 120);
            Use(f, Thorn, 1);
            Assert.AreEqual(1, f.Beds.Count);
            Assert.AreEqual(1, f.Flowers.Count);

            f = Against(Thorn, 2, (RoadKits.Bandit, 1));
            Stand(f, f.Foes[0], 120);
            Use(f, Thorn, 2);
            Run(f, RoadFight.FlowerTime - .02);
            int before = f.Shots.Count;
            Run(f, .1);
            Assert.AreEqual(6, f.Shots.Count - before, "three seeds from each");
        }

        // --- All three ---

        [Test]
        public void TheRoundBlockIsTheSameWithBothWeapons()
        {
            foreach (int kind in new[] { Ram, Frost, Thorn })
            {
                var f = Against(kind, 0, (RoadKits.Bandit, 3));
                for (int i = 0; i < 3; i++) Stand(f, f.Foes[i], 200 + 60 * i);
                Use(f, kind, RoadFight.Round);
                Assert.IsTrue(f.Hooks.Count + f.Lines.Count + f.Flowers.Count == 0);
                Run(f, 1.3);
                foreach (var e in f.Foes) Assert.AreEqual(RoadFight.Does(kind, 4, Who(f, kind).Might), Took(f, e), 1e-6, "mask " + kind);
            }
        }

        [Test]
        public void NothingIsLeftBehindWhenItIsLostOrAnotherOneComes()
        {
            foreach (int kind in new[] { Ram, Frost, Thorn })
            {
                var f = Against(kind, 2, (RoadKits.Sprout, 5), (RoadKits.Mossling, 1));
                for (int i = 0; i < 6; i++) Stand(f, f.Foes[i], 150 + 40 * i);
                Use(f, kind, 3);
                Run(f, .15);
                foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
                f.Step(Tick);
                Assert.IsTrue(f.Lost);
                Assert.IsTrue(f.Hooks.Count + f.Lines.Count + f.Flowers.Count + f.Shots.Count == 0);
                Assert.IsFalse(f.Foes.Exists(e => e.Swung || e.Dragged || e.Daze > 0));
                f.Events.Clear();
                Run(f, 7);
                Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Hurt));
                Assert.IsFalse(f.Foes.Exists(e => e.High > 0));

                f = RoadFight.ForYard();
                f.Enter(kind, 2, 1, 0);
                f.Full();
                Run(f, .1);
                var were = f.Foes.ConvertAll(e => e.X);
                f.Cast(3);
                Run(f, .2);
                f.Enter(kind, 2, 1, 0);
                Assert.IsTrue(f.Hooks.Count + f.Lines.Count + f.Flowers.Count + f.Shots.Count == 0);
                Run(f, 6);
                Assert.IsTrue(f.Ready(6), "the page has its crowd again");
                Assert.IsFalse(f.Foes.Exists(e => !e.Down && (e.High > 0 || e.Swung || e.Dragged)));
            }
        }

        /// <summary>The attack beside his face is the number over whoever he strikes by himself, with either weapon, at every level.</summary>
        [Test]
        public void TheAttackOnHisBoardIsWhatHisOwnBlowTakes()
        {
            // (The hare's is his leap after somebody else's block: ClimbRoadHareTests.)
            foreach (var kit in RoadKits.All.Where(k => k.Every > 0))
                foreach (int arm in new[] { 0, 1 })
                    foreach (int steps in new[] { 0, 1, 9 })
                    {
                        var three = new[] { kit.Kind, Stone, Fire, Bow }.Distinct().Take(3).Select(RoadKits.Of).ToArray();
                        var f = new RoadFight(three, new RoadStop { Waves = new[] { new[] { (1, 2) } } }, 3, Of((kit.Kind, steps)), Of((kit.Kind, arm))) { Safe = true };
                        int seat = Who(f, kit.Kind).Seat;
                        double took = 0;
                        for (int i = 0; i < 900 && took <= 0; i++)
                        {
                            f.Step(Tick);
                            foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt && e.By == seat && e.Size == 0) took = e.Amount;
                            f.Events.Clear();
                        }
                        Assert.AreEqual((int)Math.Round(took), RoadTold.Attack(kit.Kind, steps), $"mask {kit.Kind}, weapon {arm}, level {steps + 1}");
                        Assert.AreEqual((int)Math.Round(Who(f, kit.Kind).MaxHp), RoadTold.Health(kit.Kind, steps));
                    }
        }

        [Test]
        public void TheirWordsAreShortAndEachItsOwn()
        {
            foreach (int kind in new[] { Ram, Frost, Thorn })
            {
                var kit = RoadKits.Of(kind);
                Assert.AreEqual(2, kit.Arms);
                Assert.AreEqual(70, kit.ArmPrice);
                Assert.AreNotEqual(RoadTold.Weapon(kind, 0), RoadTold.Weapon(kind, 1));
                Assert.AreNotEqual(RoadTold.WeaponArt(kind, 0), RoadTold.WeaponArt(kind, 1));
                foreach (double might in new[] { kit.Might, kit.Might * RoadGains.Power(10) })
                {
                    // One number under every block, each more than the one before.
                    foreach (int arm in new[] { 0, 1 }) Assert.AreEqual(3, new[] { 1, 2, 3 }.Select(size => RoadTold.Number(kind, arm, size, might)).Distinct().Count());
                    Words(RoadTold.SpecialDoes(kind, might), 8);
                }
            }
            foreach (var kit in RoadKits.All)
                for (int arm = 0; arm < 2; arm++)
                {
                    for (int pick = 0; pick <= 2; pick++) Words(RoadTold.SkillDoes(kit.Kind, arm, pick), 8);
                    for (int pick = 1; pick <= 2; pick++)
                    {
                        string does = RoadTold.CardDoes(kit.Kind, arm, pick);
                        Words(does.Replace('\n', ' '), 8);
                        Assert.AreEqual(2, does.Split('\n').Length, "two short lines on his tile");
                        foreach (string line in does.Split('\n')) Assert.LessOrEqual(line.Length, 17, line);
                    }
                    Assert.AreNotEqual(RoadTold.CardSign(kit.Kind, 1), RoadTold.CardSign(kit.Kind, 2));
                }
        }

        static void Words(string said, int most) => Assert.LessOrEqual(said.Split(' ').Length, most, said);
    }
}
