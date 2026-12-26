using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>Stone's frying pan (Rules/RoadPan.cs, his "weapons like fishing rod also is really funny", 2026-12-26): the wall of his hammer, and the nearest small
    /// ones fly up and come down flat on the head of the biggest one there, one on the other.</summary>
    public class ClimbRoadPanTests
    {
        const int Bow = 0, Fire = 1, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;
        static readonly int[] Many = { 3, 6, 12 };
        static readonly int[] Three = { Stone, Fire, Bow };

        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();
        static double Line(RoadFight f) => f.Around ? RoadFight.Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static RoadUnit First(RoadFight f, int kind) => f.Foes.First(u => u.Kind == kind);
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => u.Of.Small && !u.Down).ToList();

        /// <summary>So long, nobody strikes by himself; what was told meanwhile.</summary>
        static List<RoadEvent> Run(RoadFight f, double seconds)
        {
            var told = new List<RoadEvent>();
            for (int i = (int)Math.Round(seconds * 60); i > 0; i--)
            {
                foreach (var h in f.Heroes) h.Cool = 999;
                f.Step(Tick);
                told.AddRange(f.Events);
                f.Events.Clear();
            }
            return told;
        }

        static int Lay(RoadFight f, int kind, int size)
        {
            int seat = Who(f, kind).Seat, id = 900000 + (int)(f.Time * 60) * 10;
            f.Row.Clear();
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat, Round = size == RoadFight.Round });
            return id;
        }

        /// <summary>His block of this size, now, and what is told in that moment.</summary>
        static List<RoadEvent> Use(RoadFight f, int kind, int size)
        {
            f.Events.Clear();
            Assert.AreEqual(size, f.Play(Lay(f, kind, size)));
            var told = f.Events.ToList();
            f.Events.Clear();
            return told;
        }

        /// <summary>One wave that has come. `tough`: the small ones live through the toss.</summary>
        static RoadFight Against((int kind, int many)[] who, int[] team = null, bool tough = false, int pick = 0, int fork = 0, int arm = 2, bool coat = false, int level = 7)
        {
            var f = new RoadFight((team ?? Three).Select(RoadKits.Of).ToArray(), new RoadStop { Coat = coat, Waves = new[] { who } }, 3, Each(level - 1), Each(arm), picks: Each(pick), forks: Each(fork)) { Safe = true };
            foreach (var h in f.Heroes) if (h.Kind != Stone) h.Arm = 0;
            Run(f, .3);
            if (tough) foreach (var u in Small(f)) u.Hp = u.MaxHp = 1000;
            return f;
        }

        /// <summary>It stands so far before the line, and draws back only if it is told to.</summary>
        static void Stand(RoadFight f, RoadUnit u, double gap)
        {
            u.X = Line(f) + gap + u.Wide;
            u.HeavyIn = 1e9;
            u.lick = 1e9;
            if (u.way == 0) u.way = 1;
        }

        /// <summary>All small ones in a row from right before the line on.</summary>
        static void Queue(RoadFight f, double from = 5, double apart = 10) { int n = 0; foreach (var u in Small(f)) Stand(f, u, from + apart * n++); }

        /// <summary>So many small ones right there, and one big one behind them.</summary>
        static RoadFight Crowd(int small, out RoadUnit big, int kind = RoadKits.Mossling, bool tough = false, int pick = 0, int fork = 0, int arm = 2, int[] team = null)
        {
            var f = Against(new[] { (RoadKits.Sprout, small), (kind, 1) }, team, tough, pick, fork, arm);
            Queue(f);
            big = First(f, kind);
            Stand(f, big, 230);
            return f;
        }

        // --- The toss ---

        [Test]
        public void TheNearestSmallOnesFlyUpAndTheOthersAreShoved([Values(1, 2, 3)] int size)
        {
            var f = Crowd(16, out var big);
            var row = Small(f);
            var told = Use(f, Stone, size);
            int many = Many[size - 1];
            var up = told.Where(e => e.Cue == RoadCue.Tossed).ToList();
            CollectionAssert.AreEqual(row.Take(many).Select(u => u.Id), up.Select(e => e.Who), "the nearest first");
            CollectionAssert.AreEqual(Enumerable.Range(0, many), up.Select(e => e.Size));
            Assert.IsTrue(up.All(e => e.Amount == big.Id));
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Toss && e.Who == Who(f, Stone).Id && e.Size == size && e.Amount == many));
            Assert.IsTrue(row.Take(many).All(u => u.Aloft && u.On == big.Id && !f.Foes.Contains(u) && f.Unit(u.Id) == u));
            // Whoever is over the number and near enough is shoved as by the hammer.
            var left = row.Skip(many).Where(u => u.X - u.Wide - Line(f) <= RoadFight.TossFar[size - 1]).ToList();
            Assert.IsTrue(left.Count > 0 && left.All(u => u.Air > 0 && u.Shove > 0));
            Assert.AreEqual(size == 3, big.Shove > 0);
            Assert.AreEqual(many, RoadFight.Count(Stone, size, 2));
            Assert.AreEqual(RoadFight.WallTime[size - 1], f.Wall, 1e-9);
        }

        [Test]
        public void OnlyThoseNearTheWallAreTossed()
        {
            var f = Crowd(8, out _);
            var row = Small(f);
            for (int i = 2; i < 8; i++) Stand(f, row[i], 260 + 20 * i);
            Assert.AreEqual(2, Use(f, Stone, 3).Count(e => e.Cue == RoadCue.Tossed));
            // With nobody there it is a wall all the same.
            f = Crowd(4, out _);
            Queue(f, 500);
            var told = Use(f, Stone, 1);
            Assert.AreEqual((0, 0), (told.Count(e => e.Cue == RoadCue.Tossed), (int)told.Single(e => e.Cue == RoadCue.Toss).Amount));
            Assert.Greater(f.Wall, 0);
        }

        [Test]
        public void TheyComeDownOneOnTheOtherAndEachCostsHimSomething([Values(1, 2, 3)] int size)
        {
            var f = Crowd(12, out var big);
            big.Hp = big.MaxHp = 1e4;
            double might = Who(f, Stone).Might, hp = big.Hp;
            int many = Many[size - 1];
            var told = Use(f, Stone, size);
            Assert.IsTrue(told.Where(e => e.Cue == RoadCue.Hurt).All(e => Math.Abs(e.Amount - 3 * might) < 1e-6), "what the toss costs is said whole");
            Assert.AreEqual(3 * might, RoadFight.Does(Stone, size, might, 2), 1e-9);
            Assert.AreEqual(0, f.Fell, "nobody has fallen yet");
            double at = f.Time;
            var down = new List<(double at, RoadEvent e)>();
            for (int i = 0; i < 60; i++) foreach (var e in Run(f, Tick)) if (e.Cue == RoadCue.Splat) down.Add((f.Time - at, e));
            Assert.AreEqual(many, down.Count);
            for (int i = 0; i < many; i++)
            {
                Assert.AreEqual(RoadFight.TossIn + .035 * i, down[i].at, Tick + 1e-6);
                Assert.AreEqual((i, big.Id), (down[i].e.Size, (int)down[i].e.Amount));
            }
            Assert.AreEqual(hp - many * RoadFight.Splats(might), big.Hp, 1e-6);
            Assert.AreEqual(1.2 * might, RoadFight.Splats(might), 1e-9);
            Assert.AreEqual(0, f.Fell, "they lie there");
            Run(f, .9);
            Assert.AreEqual(many, f.Fell, "and then they are gone");
            Assert.AreEqual(0, f.aloft.Count);
        }

        [Test]
        public void NoMoreThanTwelveLieOnOneHead()
        {
            var f = Crowd(24, out var big, tough: true);
            big.Hp = big.MaxHp = 1e6;
            var told = Use(f, Stone, 3);
            told.AddRange(Run(f, .3));
            Queue(f);
            told.AddRange(Use(f, Stone, 3));
            for (int i = 0; i < 150; i++)
            {
                told.AddRange(Run(f, Tick));
                var pile = f.aloft.Where(u => u.Pile >= 0).Select(u => u.Pile).OrderBy(p => p).ToList();
                CollectionAssert.AreEqual(Enumerable.Range(0, pile.Count), pile, "one on the other, without a gap");
                Assert.LessOrEqual(pile.Count, RoadFight.PileMost);
            }
            var down = told.Where(e => e.Cue == RoadCue.Splat).ToList();
            Assert.AreEqual(24, down.Count);
            Assert.AreEqual(RoadFight.PileMost - 1, down.Max(e => e.Size));
            Assert.Greater(down.Count(e => e.Size < 0 && e.Amount == big.Id), 0, "the thirteenth finds no room");
            Assert.AreEqual(24, told.Count(e => e.Cue == RoadCue.Slides));
            Assert.AreEqual(1e6 - 24 * RoadFight.Splats(Who(f, Stone).Might), big.Hp, 1e-6, "it counts all the same");
        }

        [Test]
        public void TheLivingGetUpBehindHimAndCanBeStruckAgain()
        {
            var f = Crowd(3, out var big, tough: true);
            var three = Small(f);
            double hits = 3 * Who(f, Stone).Might;
            Use(f, Stone, 1);
            var told = Run(f, RoadFight.TossIn + .07 + RoadFight.PileTime - .15);
            Assert.IsTrue(three.All(u => u.Aloft), "they lie there for a second");
            told.AddRange(Run(f, .25));
            Assert.AreEqual(3, told.Count(e => e.Cue == RoadCue.Slides && e.Amount == big.Id));
            Assert.IsTrue(three.All(u => !u.Aloft && f.Foes.Count(o => o == u) == 1 && u.X > big.X), "behind him");
            Assert.IsTrue(three.All(u => Math.Abs(u.Hp - (1000 - hits)) < 1e-6));
            Run(f, .5);
            Queue(f);
            Use(f, Stone, 1);
            Assert.IsTrue(three.All(u => u.Aloft && Math.Abs(u.Hp - (1000 - 2 * hits)) < 1e-6), "and up again");
            Assert.AreEqual(0, f.Fell);
        }

        [Test]
        public void NothingReachesThemUpThere()
        {
            var f = Crowd(12, out var big, tough: true);
            big.Hp = big.MaxHp = 1e6;
            var all = Small(f);
            // Arrows are on their way to them already.
            Use(f, Bow, 3);
            Use(f, Stone, 3);
            var hp = all.Select(u => u.Hp).ToList();
            Assert.IsTrue(all.All(u => u.Aloft));
            Use(f, Fire, RoadFight.Round);
            Run(f, .4);
            Use(f, Fire, 3);
            Run(f, .4);
            CollectionAssert.AreEqual(hp, all.Select(u => u.Hp));
            Assert.IsTrue(all.All(u => u.meant == 0));
            CollectionAssert.AreEqual(new[] { big.Id }, f.Aim(Lay(f, Bow, 2)), "nobody aims at them");
        }

        [Test]
        public void FrozenThrownNailedAndHookedOnesFlyLikeTheOthers()
        {
            var f = Crowd(4, out _, tough: true, team: new[] { Stone, Ram, Frost });
            var u = Small(f);
            double hits = 3 * Who(f, Stone).Might;
            u[0].Ice = u[0].IceOf = 2;
            u[1].Air = u[1].AirOf = .5;
            u[1].Shove = 100;
            u[2].Nailed = 2;
            u[2].Daze = 1;
            u[3].hook = new RoadHook();
            Use(f, Stone, 2);
            Assert.IsTrue(u.All(o => o.Aloft && o.Ice + o.Air + o.Shove + o.Nailed + o.Daze == 0 && o.hook == null));
            CollectionAssert.AreEqual(new[] { 2, 1, 1, 1 }, u.Select(o => (int)Math.Round((1000 - o.Hp) / hits)), "ice counts twice");
        }

        // --- On whom ---

        [Test]
        public void TheBiggestIsTheOneWithTheMostHealthAndAGiantBeforeAll()
        {
            var f = Against(new[] { (RoadKits.Sprout, 3), (RoadKits.Bandit, 1), (RoadKits.Mossling, 1), (RoadKits.Revenant, 1) });
            Queue(f);
            Stand(f, First(f, RoadKits.Bandit), 60);
            Stand(f, First(f, RoadKits.Mossling), 90);
            var knight = First(f, RoadKits.Revenant);
            Stand(f, knight, 500);
            knight.Hp = 5;
            Assert.AreEqual(knight.Id, Use(f, Stone, 1).First(e => e.Cue == RoadCue.Tossed).Amount, "the most it can have");
            f = Against(new[] { (RoadKits.Sprout, 3), (RoadKits.Mossling, 1), (RoadKits.Thornheart, 1) });
            Queue(f);
            First(f, RoadKits.Mossling).MaxHp = 1e6;
            Stand(f, First(f, RoadKits.Mossling), 90);
            Stand(f, f.Boss, 400);
            Assert.AreEqual(f.Boss.Id, Use(f, Stone, 1).First(e => e.Cue == RoadCue.Tossed).Amount);
        }

        [Test]
        public void IfHeFallsMeanwhileTheyGoForTheNextBiggest()
        {
            var f = Against(new[] { (RoadKits.Sprout, 3), (RoadKits.Bandit, 1), (RoadKits.Mossling, 1) });
            Queue(f);
            RoadUnit next = First(f, RoadKits.Bandit), big = First(f, RoadKits.Mossling);
            Stand(f, next, 200);
            Stand(f, big, 230);
            next.Hp = next.MaxHp = 200;
            big.Hp = 1;
            Use(f, Bow, 1);
            Use(f, Stone, 1);
            Assert.IsTrue(f.aloft.All(u => u.On == big.Id));
            Run(f, .4);
            Assert.IsTrue(big.Down);
            Assert.IsTrue(f.aloft.All(u => u.On == next.Id));
            Run(f, .2);
            Assert.AreEqual(200 - 3 * RoadFight.Splats(Who(f, Stone).Might), next.Hp, 1e-6);
        }

        [Test]
        public void WithNobodyBigTheyComeDownOnTheRoad([Values(false, true)] bool tough)
        {
            var f = Against(new[] { (RoadKits.Sprout, 4) }, tough: tough);
            Queue(f);
            var u = Small(f);
            var from = u.Take(3).Select(o => o.X).ToList();
            Stand(f, u[3], 160);
            u[3].Hp = u[3].MaxHp = 1000;
            Use(f, Stone, 1);
            Assert.IsTrue(u.Take(3).All(o => o.On == -1));
            var told = Run(f, .6);
            var down = told.Where(e => e.Cue == RoadCue.Splat).ToList();
            Assert.AreEqual(3, down.Count);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual((-1, -1.0), (down[i].Size, down[i].Amount));
                Assert.That(down[i].X - from[i], Is.InRange(120 - 1e-6, 200 + 1e-6));
            }
            // Those that live may be the nearest to the next one that lands.
            if (!tough) Assert.AreEqual(1000 - 3 * RoadFight.Splats(Who(f, Stone).Might), u[3].Hp, 1e-6);
            Assert.AreEqual(tough ? 0 : 3, f.Fell);
            Assert.AreEqual(tough ? 4 : 1, Small(f).Count);
            Assert.AreEqual(0, f.aloft.Count + told.Count(e => e.Cue == RoadCue.Slides));
        }

        [Test]
        public void TheOneUnderThemGoesAndTheyComeDownAtOnce([Values(0, 1, 2)] int how)
        {
            var f = Crowd(3, out var big, tough: true, team: new[] { Stone, Frost, Bow });
            var u = Small(f);
            Who(f, Frost).Arm = 1;
            u[0].Hp = 1;
            Use(f, Stone, 1);
            Run(f, .6);
            Assert.IsTrue(u.All(o => o.Pile >= 0));
            // He falls; a wall sends him back; the rod swings him up.
            if (how == 0) { big.Hp = 1; Use(f, Bow, 1); Run(f, .25); }
            if (how == 1)
            {
                big.HeavyIn = 0;
                for (int i = 0; i < 60 && !big.Big; i++) Run(f, Tick);
                Assert.IsTrue(big.Big);
                big.T = big.Wind - .05;
                f.Row.Clear();
                Who(f, Stone).Arm = 0;
                Use(f, Stone, 1);
                Run(f, .1);
                Assert.AreEqual(1, f.Sent);
            }
            if (how == 2) { Use(f, Frost, 2); Run(f, .1); Assert.IsTrue(big.Swung); }
            Assert.AreEqual(0, f.aloft.Count);
            Assert.IsTrue(u[0].Down, "the felled one falls");
            Assert.IsTrue(u.Skip(1).All(o => !o.Down && f.Foes.Contains(o)), "the others stand on the road");
            Assert.AreEqual(how == 0 ? 2 : 1, f.Fell);
            if (how == 1) { Run(f, .6); Assert.IsTrue(u.Skip(1).All(o => !o.Down), "he does not roll over them"); }
        }

        // --- What it is besides: a wall ---

        [Test]
        public void ItStopsAndSendsBackAsTheHammerDoes([Values(1, 2, 3)] int size)
        {
            (double hp, double x, int walled, int sent, int thunder) Sent(int arm)
            {
                var f = Crowd(0, out var big, arm: arm);
                big.Hp = big.MaxHp = 1e5;
                big.HeavyIn = 0;
                for (int i = 0; i < 60 && !big.Big; i++) Run(f, Tick);
                big.T = big.Wind - .1;
                Use(f, Stone, size);
                var told = Run(f, 1);
                return (big.Hp, big.X, f.Walled, f.Sent, told.Count(e => e.Cue == RoadCue.Thunder));
            }
            var pan = Sent(2);
            Assert.AreEqual(Sent(0), pan);
            Assert.AreEqual((1, 1, 0), (pan.walled, pan.sent, pan.thunder));
        }

        [Test]
        public void ALandingNeverBreaksARing()
        {
            var f = Crowd(12, out var big);
            big.Hp = big.MaxHp = 1e5;
            Use(f, Stone, 3);
            Run(f, .3);
            Stand(f, big, 200);
            big.Air = big.Shove = big.HeavyIn = 0;
            for (int i = 0; i < 6 && !big.Big; i++) Run(f, Tick);
            Assert.AreSame(big, f.Closing);
            Run(f, .6);
            Assert.AreEqual(12, f.aloft.Count(u => u.Pile >= 0));
            Assert.IsTrue(big.Big && f.Closing == big);
            Assert.AreEqual(0, f.Broken);
        }

        [Test]
        public void HisRoundOneIsTheRockAndTheSecondWallTossesNobody()
        {
            var f = Crowd(12, out _);
            var told = Use(f, Stone, RoadFight.Round);
            Assert.IsFalse(told.Exists(e => e.Cue == RoadCue.Toss));
            Assert.IsTrue(f.Foes.Where(u => u.Of.Small).All(u => u.Air > 0));
            f = Crowd(20, out _, fork: 2, tough: true);
            Use(f, Stone, 2);
            told = Run(f, .75);
            var near = Small(f)[0];
            Stand(f, near, 60);
            near.Air = near.Shove = 0;
            told.AddRange(Run(f, .3));
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Second));
            Assert.IsFalse(told.Exists(e => e.Cue == RoadCue.Toss));
            Assert.Greater(near.Air, 0, "it shoves them");
        }

        // --- What three joined set off ---

        [Test]
        public void ThreeJoinedBurstAFullToadOneDoesNot([Values(1, 3)] int size)
        {
            var f = Against(new[] { (RoadKits.Tadpole, 14), (RoadKits.Toad, 1) });
            var t = First(f, RoadKits.Toad);
            for (int i = 0; i < 600 && !t.Crammed; i++) Run(f, Tick);
            Assert.IsTrue(t.Crammed);
            Queue(f);
            Stand(f, t, 260);
            var aim = f.Aim(Lay(f, Stone, size));
            Assert.Contains(t.Id, aim);
            Use(f, Stone, size);
            Run(f, 1);
            Assert.AreEqual(size == 3 ? 1 : 0, f.Bursts);
            Assert.AreEqual(size == 3, t.Down);
        }

        [Test]
        public void ThreeJoinedToppleTheCoatOneKnocksOutTheLowest([Values(1, 3)] int size)
        {
            var f = Against(new[] { (RoadKits.Bandit, 3), (RoadKits.Tadpole, 14) }, coat: true);
            var coat = First(f, RoadKits.Coat);
            Queue(f);
            Stand(f, coat, 200);
            coat.Hp = coat.MaxHp = 1e4;
            var far = Small(f).Last();
            Stand(f, far, 400);
            Assert.AreEqual(size == 3, f.Aim(Lay(f, Stone, size)).Contains(far.Id), "whoever it falls on is shown");
            Use(f, Stone, size);
            Run(f, 1.2);
            Assert.AreEqual(size == 3 ? 1 : 0, f.Timbers);
            Assert.AreEqual(size == 3, coat.Down);
            if (size == 1) Assert.AreEqual(2, coat.Stack);
        }

        [Test]
        public void ThreeJoinedRollABoarWithSomeOnItsSpikes()
        {
            var f = Against(new[] { (RoadKits.Sprout, 14), (RoadKits.Boar, 1) }, tough: true);
            var b = First(f, RoadKits.Boar);
            for (int i = 0; i < 900 && b.Spiked < 2; i++) Run(f, Tick);
            Assert.GreaterOrEqual(b.Spiked, 2);
            Queue(f);
            b.Hp = b.MaxHp = 1e5;
            Use(f, Stone, 3);
            Run(f, .6);
            Assert.AreEqual(1, f.Bowled);
            Assert.AreEqual(0, f.aloft.Count(u => u.Pile >= 0), "nobody lies on what rolls");
        }

        // --- The preview ---

        [Test]
        public void ThePreviewShowsWhomItTossesAndOnWhom([Values(1, 2, 3)] int size)
        {
            var f = Crowd(16, out var big);
            var row = Small(f);
            CollectionAssert.AreEqual(row.Take(Many[size - 1]).Append(big).Select(u => u.Id), f.Aim(Lay(f, Stone, size)));
            Assert.IsTrue(row.All(u => !u.Aloft && u.Hp == u.MaxHp), "nothing has happened yet");
            big.Down = true;
            var aim = f.Aim(Lay(f, Stone, size));
            CollectionAssert.IsSubsetOf(row.Take(Many[size - 1]).Select(u => u.Id), aim);
            Assert.Greater(aim.Count, Many[size - 1], "and whom they come down on out there");
        }

        // --- From all sides ---

        [Test]
        public void FromAllSidesItTossesThemAllAround()
        {
            var f = new RoadFight(Three.Select(RoadKits.Of).ToArray(), new RoadStop { Around = true, Waves = new[] { new[] { (RoadKits.Tadpole, 12), (RoadKits.Lurker, 1) } } }, 3, Each(6), new[] { 0, 0, 0, 0, 0, 0, 2, 0, 0, 0 }) { Safe = true };
            Run(f, .3);
            var u = Small(f);
            for (int i = 0; i < 12; i++) { Stand(f, u[i], 60 + i); u[i].Turn = RoadFight.Turned(i * Math.PI / 6); u[i].Hp = u[i].MaxHp = 1000; }
            var big = First(f, RoadKits.Lurker);
            Stand(f, big, 200);
            big.Turn = 2;
            big.Hp = big.MaxHp = 1e5;
            var told = Use(f, Stone, 3);
            var up = told.Where(e => e.Cue == RoadCue.Tossed).ToList();
            Assert.AreEqual(12, up.Count);
            Assert.IsTrue(up.Exists(e => e.X > RoadFight.Start + 100) && up.Exists(e => e.X < RoadFight.Start - 100) && up.Exists(e => e.Z > 100) && up.Exists(e => e.Z < -100));
            told = Run(f, 1);
            Assert.AreEqual(12, told.Count(e => e.Cue == RoadCue.Splat && e.Amount == big.Id));
            Assert.IsTrue(u.All(o => Math.Abs(o.Gx - big.Gx) < 1e-6 && Math.Abs(o.Gz - big.Gz) < 1e-6), "they lie where he stands");
            Run(f, 1);
            Assert.IsTrue(u.All(o => !o.Aloft && f.Foes.Contains(o) && Math.Abs(RoadFight.Turned(o.Turn - big.Turn)) < .6), "and get up on his side");
            // Nobody big: farther off on the side each came from.
            big.Down = true;
            for (int i = 0; i < 12; i++) { Stand(f, u[i], 60 + i); u[i].Turn = RoadFight.Turned(i * Math.PI / 6); }
            Use(f, Stone, 1);
            told = Run(f, .6).Where(e => e.Cue == RoadCue.Splat).ToList();
            Assert.AreEqual(3, told.Count);
            for (int i = 0; i < 3; i++) Assert.AreEqual(i * Math.PI / 6, Math.Atan2(told[i].Z, told[i].X - RoadFight.Start), 1e-3);
        }

        // --- To the end ---

        [Test]
        public void AWholeFightCountsThemAll([Values(0, 3, 5, 6, 7, 8)] int fight, [Values(false, true)] bool tough)
        {
            var of = RoadKits.Road[fight];
            // (Tough: the crowd lives through the toss, so many slide off and come again.)
            var stop = new RoadStop { Fast = of.Fast, Coat = of.Coat, Around = of.Around, Waves = of.Waves, Strong = of.Strong, Crowd = tough ? 7 : of.Crowd, Scraps = of.Scraps, Calm = of.Calm };
            var f = new RoadFight(Three.Select(RoadKits.Of).ToArray(), stop, 5, Each(9), new[] { 0, 0, 0, 0, 0, 0, 2, 0, 0, 0 }) { Safe = true };
            int tossed = 0, down = 0, fell = 0, slid = 0;
            var gone = new HashSet<int>();
            for (int i = 0; i < 60 * 240 && !f.Won; i++)
            {
                f.Step(Tick);
                // Stone's whenever somebody small stands before him, the others' now and then.
                int seat = Who(f, Stone).Seat, near = f.Foes.Count(u => !u.Down && u.Of.Small && u.X - u.Wide - Line(f) < 100);
                var b = f.Row.Find(o => o.Seat == seat);
                if (i % 12 == 0 && b != null && near > 2) f.Play(b.Id);
                else if (i % 90 == 0 && f.Row.Find(o => o.Seat != seat) is RoadBlock other) f.Play(other.Id);
                foreach (var e in f.Events)
                {
                    if (e.Cue == RoadCue.Tossed) { tossed++; Assert.IsFalse(gone.Contains(e.Who)); }
                    if (e.Cue == RoadCue.Splat) down++;
                    if (e.Cue == RoadCue.Slides) slid++;
                    if (e.Cue == RoadCue.Fall && f.Heroes.All(h => h.Id != e.Who)) { fell++; Assert.IsTrue(gone.Add(e.Who), "nobody falls twice"); }
                }
                f.Events.Clear();
                Assert.AreEqual(f.Foes.Count, f.Foes.Distinct().Count());
                Assert.IsFalse(f.Foes.Exists(u => u.Aloft));
            }
            Assert.IsTrue(f.Won);
            // (Only that there was enough to count: over forty fights it is 12 at the least, about 24 on the average.)
            Assert.Greater(tossed, 10);
            Assert.AreEqual(tossed, down, "whoever went up came down");
            if (tough) Assert.Greater(slid, 0);
            Assert.AreEqual((f.Many, f.Many), (f.Fell, fell));
            Assert.AreEqual(0, f.aloft.Count);
        }

        [Test]
        public void ItIsNotWonWhileOneIsUpThere()
        {
            var f = Against(new[] { (RoadKits.Sprout, 3) });
            Queue(f);
            Use(f, Stone, 1);
            Assert.IsFalse(f.Foes.Exists(u => !u.Down));
            Run(f, .3);
            Assert.IsFalse(f.Won);
            Run(f, .4);
            Assert.IsTrue(f.Won);
            Assert.AreEqual(3, f.Fell);
        }

        [Test]
        public void AGiantFelledOrTheThreeFelledEndsItForThoseInTheAirToo([Values(false, true)] bool won, [Values(.2, .7)] double after)
        {
            var f = Against(new[] { (RoadKits.Sprout, 4), (RoadKits.Thornheart, 1) }, tough: true);
            Queue(f);
            Stand(f, f.Boss, 200);
            var u = Small(f);
            u[0].Hp = 1;
            Use(f, Stone, 1);
            Run(f, after);
            Assert.AreEqual(3, f.aloft.Count);
            if (won) { f.Boss.Hp = 1; Use(f, Bow, 1); }
            else foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
            Run(f, .3);
            Assert.AreEqual((won, !won), (f.Won, f.Lost));
            Assert.AreEqual(0, f.aloft.Count);
            Assert.AreEqual(won ? 5 : 1, f.Fell);
            Assert.IsTrue(won || u.Skip(1).All(o => !o.Down && f.Foes.Contains(o)));
            Assert.IsEmpty(Run(f, 2).Where(e => e.Cue == RoadCue.Hurt || e.Cue == RoadCue.Fall || e.Cue == RoadCue.Splat));
        }

        // --- The heroes' page ---

        [Test]
        public void OnThePageThereIsAlwaysSomebodyToToss()
        {
            var f = RoadFight.ForYard();
            f.Enter(Stone, 2, 2, 0);
            f.Full();
            f.Step(Tick);
            for (int size = 1; size <= 3; size++)
            {
                f.Events.Clear();
                f.Cast(size);
                Assert.GreaterOrEqual(f.Events.Count(e => e.Cue == RoadCue.Tossed && e.Amount >= 0), new[] { 3, 6, 8 }[size - 1]);
                Run(f, 5);
                Assert.IsTrue(f.Ready(9), "the next ones stand there");
                Assert.AreEqual(0, f.aloft.Count);
            }
            // Another one comes to stand there while they fly.
            f.Cast(3);
            Run(f, .2);
            f.Enter(Fire, 2, 0, 0);
            Assert.AreEqual(0, f.aloft.Count);
            f.Enter(Stone, 2, 2, 0);
            f.Cast(1);
            f.Full();
            Assert.AreEqual((0, 10), (f.aloft.Count, f.Foes.Count));
        }

        [Test]
        public void NobodyOfTheOldOnesComesBackWhenThePageFillsUp()
        {
            var f = RoadFight.ForYard();
            f.Enter(Stone, 2, 2, 0);
            f.Full();
            f.Step(Tick);
            foreach (var o in f.Foes) o.Hp = o.MaxHp = 1e6;
            f.Cast(3);
            Run(f, .2);
            Assert.Greater(f.aloft.Count, 0);
            f.Enter(Fire, 2, 0, 0);
            f.Full();
            var fresh = f.Foes.ToArray();
            f.Step(Tick);
            CollectionAssert.AreEquivalent(fresh, f.Foes, "those who were in the air are gone with the rest");
        }

        // --- What is kept ---

        [Test]
        public void HisWeaponsAreBoughtOneAfterTheOther()
        {
            var g = new RoadGains { Paper = 140, Home = 140, Fights = 5 };
            Assert.AreEqual(1, g.Ware(Stone));
            Assert.IsFalse(g.Hold(Stone, 2));
            Assert.IsTrue(g.Eye());
            Assert.IsTrue(g.Buy(Stone));
            Assert.AreEqual((1, 1, 2), (g.Arms[Stone], g.Holds[Stone], g.Ware(Stone)));
            Assert.IsFalse(g.Hold(Stone, 2), "that one is not his yet");
            Assert.IsTrue(g.Unseen(Stone), "the next one is new again");
            Assert.IsTrue(g.Eye());
            Assert.IsFalse(g.Unseen(Stone));
            Assert.IsTrue(g.Buy(Stone));
            Assert.AreEqual((2, 2, 0, 0), (g.Arms[Stone], g.Holds[Stone], g.Ware(Stone), g.Paper));
            Assert.IsFalse(g.Sells(Stone));
            foreach (int arm in new[] { 0, 1, 2 }) Assert.IsTrue(g.Hold(Stone, arm));
            Assert.IsFalse(g.Hold(Stone, 3) || g.Hold(Stone, -1) || g.Hold(Stone, 2));
            g.Mend();
            Assert.AreEqual((2, 2, 2), (g.Arms[Stone], g.Holds[Stone], g.Eyed[Stone]), "a file read again keeps it");
            Assert.AreEqual(2, new RoadFight(g.Three(), RoadKits.Road[1], 1, g.Steps, g.Holds).Heroes.Find(h => h.Kind == Stone).Arm);
        }

        [Test]
        public void AFileFromBeforeThePanStaysAsItIs()
        {
            foreach (var (arms, holds, eyed) in new[] { (0, 0, 0), (0, 0, 1), (1, 0, 0), (1, 1, 1) })
            {
                var g = new RoadGains { Paper = 100, Home = 400, Fights = 8, Won = 5 };
                g.Arms[Stone] = arms;
                g.Holds[Stone] = holds;
                g.Eyed[Stone] = eyed;
                g.Mend();
                Assert.AreEqual((arms, holds, eyed), (g.Arms[Stone], g.Holds[Stone], g.Eyed[Stone]));
                Assert.AreEqual(arms + 1, g.Ware(Stone));
            }
            // What cannot be: more than there are, one he has not got.
            var wrong = new RoadGains { Home = 400 };
            wrong.Arms[Stone] = 7;
            wrong.Holds[Stone] = 9;
            wrong.Arms[Fire] = 2;
            wrong.Holds[Fire] = 2;
            wrong.Holds[Bow] = 2;
            wrong.Mend();
            Assert.AreEqual((2, 2, 1, 1, 0), (wrong.Arms[Stone], wrong.Holds[Stone], wrong.Arms[Fire], wrong.Holds[Fire], wrong.Holds[Bow]));
        }
    }
}
