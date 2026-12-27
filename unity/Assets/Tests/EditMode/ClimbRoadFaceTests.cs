using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The hyena (Rules/RoadFace.cs, the designer's "chaos incarnate sowing madness in the field", 2026-12-26): whoever wears his silly face is beaten up by the
    /// others.</summary>
    public class ClimbRoadFaceTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static RoadUnit He(RoadFight f) => Who(f, Hyena);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == 4 ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == 4 });
            return id;
        }
        static void Use(RoadFight f, int size, int kind = Hyena) { int id = Lay(f, kind, size); Quiet(f); Assert.AreEqual(size, f.Play(id)); }
        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();

        /// <summary>These alone, all of them there but far off; each test puts them where it wants them.</summary>
        static RoadFight Against(bool around = false, int level = 9, int[] team = null, params (int kind, int many)[] who)
        {
            var f = new RoadFight((team ?? new[] { Stone, Hyena, Bow }).Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who } }, 3, Each(level - 1)) { Safe = true };
            Run(f, .3);
            Assert.AreEqual(who.Sum(w => w.many), f.Foes.Count(u => u.Of.Coat <= 0) + 2 * f.Foes.Count(u => u.Of.Coat > 0));
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; u.lick = 99; }
            return f;
        }
        static double Edge(RoadFight f) => f.Around ? Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        /// <summary>It stands there, so far before the three, and stays (its feet are nailed until something calls it).</summary>
        static RoadUnit Put(RoadFight f, RoadUnit u, double far, double turn = 0) { u.X = Edge(f) + far; u.Turn = turn; u.Air = u.Shove = 0; u.Cool = 99; u.Fast = 0; u.Walking = false; return u; }
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => !u.Down && u.Of.Small).ToList();
        static RoadUnit Big(RoadFight f) => f.Foes.First(u => !u.Down && u.Of.HeavyEvery > 0);
        /// <summary>Its ring closes, and so much of it is left.</summary>
        static void Rears(RoadFight f, RoadUnit u, double left, bool rams = false)
        {
            u.HeavyIn = 0;
            if (rams) { u.way = 0; u.Fast = 1; }
            for (int i = 0; i < 1200 && !(u.Big && u.Wind - u.T <= left); i++) { Quiet(f); f.Step(Tick); foreach (var o in f.Foes) if (o != u) o.HeavyIn = 99; }
            Assert.IsTrue(u.Big && !u.Struck && f.Closing == u && u.Rams == rams, "it draws back");
        }
        /// <summary>Everything that happens until all is quiet again.</summary>
        static List<RoadEvent> Told(RoadFight f, double seconds, Action each = null)
        {
            var all = new List<RoadEvent>();
            f.Events.Clear();
            Run(f, seconds, () => { all.AddRange(f.Events); f.Events.Clear(); each?.Invoke(); });
            return all;
        }
        /// <summary>Hurt by that seat, by a block so big (0: a blow they strike by themselves).</summary>
        static void Strike(RoadFight f, RoadUnit to, double amount, int by, int size)
        {
            var hurt = typeof(RoadFight).GetMethod("Hurt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var all = hurt.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
            (all[0], all[1], all[2], all[3]) = (to, amount, by, size);
            hurt.Invoke(f, all);
        }
        static double Might(RoadFight f) => He(f).Might;

        // --- Whom he marks ---

        [Test]
        public void OneAndTwoJoinedMarkTheThickestSpot([Values(1, 2)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 12), (RoadKits.Mossling, 1) });
            var s = Small(f);
            Put(f, Big(f), 40);
            // Two right before them, ten in a crowd farther off.
            for (int i = 0; i < 12; i++) Put(f, s[i], i < 2 ? 60 + 200 * i : 700 + 20 * i);
            var shown = f.Aim(Lay(f, Hyena, size));
            Assert.AreEqual(1 + RoadFight.Count(Hyena, size, 0), shown.Count);
            Assert.IsTrue(s.Skip(2).Any(u => u.Id == shown[0]), "in the crowd");
            Assert.IsFalse(shown.Contains(Big(f).Id));
            Use(f, size);
            var told = Told(f, 1.5);
            var on = told.Single(e => e.Cue == RoadCue.Faced);
            Assert.AreEqual(shown[0], on.Who);
            Assert.AreEqual((size, size == 1 ? .48 : .8), (on.Size, on.Amount));
        }

        [Test]
        public void WithNobodySmallTheNearestBigOne()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 2) });
            var near = Put(f, f.Foes[1], 200);
            Put(f, f.Foes[0], 600);
            double hp = near.Hp;
            CollectionAssert.AreEqual(new[] { near.Id }, f.Aim(Lay(f, Hyena, 1)));
            Use(f, 1);
            Told(f, 1);
            Assert.AreEqual(hp - 2.5 * Might(f), near.Hp, 1e-6, "it takes the blow of the landing, no more");
            Assert.AreEqual((0.0, 0), (near.Faced, f.Brawls.Count));
        }

        [Test]
        public void ThreeJoinedMarkTheBiggest([Values(RoadKits.Mossling, RoadKits.Thornheart)] int big)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 24), (big, 1) });
            var b = Put(f, Big(f), 260 + RoadKits.Foes[big].Wide);
            b.Hp = b.MaxHp = 1e5;
            int n = 0;
            foreach (var u in Small(f)) Put(f, u, 100 + 25 * n++);
            var shown = f.Aim(Lay(f, Hyena, 3));
            Assert.AreEqual((b.Id, 21), (shown[0], shown.Count));
            Use(f, 3);
            var told = Told(f, 2);
            Assert.AreEqual(b.Id, told.Single(e => e.Cue == RoadCue.Faced).Who);
            Assert.AreEqual(20, told.Count(e => e.Cue == RoadCue.Tumbles));
            // Thirteen for the face, and 1.2 of everybody who beats it.
            Assert.AreEqual(1e5 - (13 + 20 * 1.2) * Might(f), b.Hp, 1e-6);
        }

        [Test]
        public void ThreeJoinedDoNotGoForABigOneNobodyIsNear()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 16), (RoadKits.Mossling, 1) });
            var b = Put(f, Big(f), 1100);
            int n = 0;
            foreach (var u in Small(f)) Put(f, u, 100 + 15 * n++);
            var shown = f.Aim(Lay(f, Hyena, 3));
            Assert.IsFalse(shown.Contains(b.Id));
            Assert.AreEqual(16, shown.Count);
            // The giant always.
            f = Against(who: new[] { (RoadKits.Tadpole, 16), (RoadKits.Thornheart, 1) });
            b = Put(f, Big(f), 1100);
            foreach (var u in Small(f)) Put(f, u, 100);
            CollectionAssert.AreEqual(new[] { b.Id }, f.Aim(Lay(f, Hyena, 3)));
        }

        [TestCase(1, 4, 120.0)]
        [TestCase(2, 9, 200.0)]
        [TestCase(3, 20, 330.0)]
        public void SoManyComeFromSoFar(int size, int many, double far)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 40) });
            var s = Small(f);
            // One in the middle, on each side one just in reach, then just out of it.
            Put(f, s[0], 500);
            Put(f, s[1], 500 + far - 2); Put(f, s[2], 500 - far + 2);
            var shown = f.Aim(Lay(f, Hyena, size));
            Assert.AreEqual(s[0].Id, shown[0], "the one in the middle");
            Assert.AreEqual(3, shown.Count);
            Put(f, s[1], 500 + far + 2); Put(f, s[2], 500 - far - 2);
            Assert.AreEqual(1, f.Aim(Lay(f, Hyena, size)).Count);
            for (int i = 5; i < 40; i++) Put(f, s[i], 500);
            Assert.AreEqual(many + 1, f.Aim(Lay(f, Hyena, size)).Count);
        }

        [Test]
        public void OnlyWhoIsFreeComes()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 9), (RoadKits.Boar, 1) });
            var s = Small(f);
            foreach (var u in s) Put(f, u, 400);
            s[1].Rolls = .5; s[2].doomed = true; s[3].Down = true; s[4].hook = new RoadHook(); s[5].helps = Big(f);
            s[6].Ice = 3; s[7].Nailed = 2; s[8].Daze = 2;
            var shown = f.Aim(Lay(f, Hyena, 2));
            Assert.AreEqual(4, shown.Count);
            foreach (int i in new[] { 1, 2, 3, 4, 5 }) Assert.IsFalse(shown.Contains(s[i].Id), "number " + i);
            // Ice, arrows and a dizzy head do not keep them.
            foreach (int i in new[] { 6, 7, 8 }) Assert.IsTrue(shown.Contains(s[i].Id), "number " + i);
            f.Row.Clear();
        }

        // --- The brawl ---

        [Test]
        public void TheyFlyOutOneAfterTheOtherAndTheOneWithTheFaceFallsLast([Values(1, 2, 3)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30) });
            int n = 0;
            foreach (var u in Small(f)) { Put(f, u, 300 + 10 * n++); u.Hp = u.MaxHp = 5; }
            Use(f, size);
            var on = new List<(double at, RoadEvent e)>();
            Assert.AreEqual(1, f.Shots.Count(s => s.Look == RoadLook.Face), "it flies at once");
            f.Events.Clear();
            Run(f, 2, () => { on.AddRange(f.Events.Select(e => (f.Time, e))); f.Events.Clear(); });
            var (at, faced) = on.Single(o => o.e.Cue == RoadCue.Faced);
            double time = new[] { .48, .8, 1.15 }[size - 1];
            var falls = on.Where(o => o.e.Cue == RoadCue.Fall).ToList();
            int many = new[] { 4, 9, 20 }[size - 1];
            Assert.AreEqual(many + 1, falls.Count);
            Assert.AreEqual(faced.Who, falls.Last().e.Who, "last");
            Assert.AreEqual(at + time, falls.Last().at, .03);
            var outs = on.Where(o => o.e.Cue == RoadCue.Tumbles).Select(o => o.at).ToList();
            Assert.AreEqual(many, outs.Count);
            Assert.AreEqual(at + .16, outs[0], .04, "the first one");
            Assert.AreEqual(at + time - .05, outs.Last(), .03, "the last one right before the end");
            for (int i = 1; i < many; i++) Assert.AreEqual((time - .21) / (many - 1), outs[i] - outs[i - 1], .035, "at even steps");
            CollectionAssert.AreEqual(Enumerable.Range(0, many), on.Where(o => o.e.Cue == RoadCue.Tumbles).Select(o => o.e.Size));
            CollectionAssert.AreEqual(Enumerable.Range(0, many), on.Where(o => o.e.Cue == RoadCue.Piles).Select(o => o.e.Size));
            // The press itself hurts the one with the face; the others' harm is not the press itself.
            var hurts = on.Where(o => o.e.Cue == RoadCue.Hurt).ToList();
            Assert.AreEqual((faced.Who, false), (hurts[0].e.Who, hurts[0].e.Burst));
            Assert.IsTrue(hurts.Skip(1).All(o => o.e.Burst));
            foreach (var h in hurts) Assert.AreEqual(RoadFight.Does(Hyena, size, Might(f)), h.e.Amount, 1e-6);
            Assert.AreEqual(many, on.Single(o => o.e.Cue == RoadCue.Brawled).e.Amount);
            Assert.IsEmpty(f.Brawls);
        }

        [Test]
        public void WhoeverStillStandsIsThrownAwayFromTheThree([Values(false, true)] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Bandit, 5) });
            foreach (var u in f.Foes) { Put(f, u, 250); u.Hp = u.MaxHp = 1e5; }
            Use(f, 1);
            var were = new Dictionary<int, double>();
            Run(f, 1.4, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Tumbles) were[e.Who] = f.Unit(e.Who).X; f.Events.Clear(); });
            Assert.AreEqual(4, were.Count);
            foreach (var (id, x) in were) Assert.Greater(f.Unit(id).X, x + 60);
            Assert.IsTrue(f.Foes.All(u => !u.Down && u.Brawl == 0 && u.Faced == 0 && !u.Brawling));
        }

        [Test]
        public void NobodyInABrawlBites()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 5) });
            f.Safe = false;
            foreach (var u in f.Foes) { Put(f, u, 60); u.Hp = u.MaxHp = 1e5; }
            Use(f, 1);
            double hp = f.Heroes.Sum(h => h.Hp);
            Run(f, .2);
            Assert.AreEqual(4, f.Foes.Count(u => u.Brawl != 0));
            Run(f, .3, () => { foreach (var u in f.Foes) if (u.Brawl != 0 || u.Faced > 0) { u.Cool = Math.Min(u.Cool, .01); Assert.AreEqual(RoadAct.None, u.Doing); } });
            Assert.AreEqual(hp, f.Heroes.Sum(h => h.Hp));
        }

        [Test]
        public void FelledBeforeByAnotherBlockTheHeapGoesOn()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 10) });
            foreach (var u in f.Foes) { Put(f, u, 400); u.Hp = 5; }
            Use(f, 2);
            Run(f, .3);
            var w = f.Foes.Single(u => u.Faced > 0);
            Assert.IsTrue(w.doomed && !w.Down);
            // Not by a blow they strike by themselves.
            f.Heroes[0].Cool = 0;
            w.X = Edge(f) + 40;
            Strike(f, w, 50, 0, 0);
            Assert.IsFalse(w.Down);
            Strike(f, w, 50, 2, 1);
            Assert.IsTrue(w.Down);
            var told = Told(f, 1);
            Assert.Greater(told.Count(e => e.Cue == RoadCue.Tumbles), 4);
            Assert.AreEqual(10, f.Fell);
        }

        [Test]
        public void WhoeverIsThrownCaughtOrFrozenMeanwhileDropsOut([Values(Stone, Ram, Frost)] int kind)
        {
            var f = Against(team: new[] { kind == Frost ? Stone : kind, Hyena, kind == Frost ? Frost : Fire }, who: new[] { (RoadKits.Tadpole, 10) });
            foreach (var u in f.Foes) { Put(f, u, 90); u.Hp = u.MaxHp = 1e5; }
            if (kind == Ram) Who(f, Ram).Arm = 1;
            Use(f, 2);
            Run(f, .25);
            Assert.AreEqual(9, f.Foes.Count(u => u.Brawl != 0));
            Use(f, 2, kind);
            Run(f, .05);
            Assert.AreEqual(0, f.Foes.Count(u => u.Brawl != 0));
            Assert.IsEmpty(Told(f, 1).Where(e => e.Cue == RoadCue.Tumbles));
        }

        [Test]
        public void IceDoesNotKeepThemFromHim()
        {
            var f = Against(team: new[] { Stone, Hyena, Frost }, who: new[] { (RoadKits.Tadpole, 10) });
            foreach (var u in f.Foes) { Put(f, u, 90); u.Hp = u.MaxHp = 1e5; }
            Use(f, 2, Frost);
            Assert.AreEqual(10, f.Foes.Count(u => u.Ice > 0));
            Use(f, 2);
            Run(f, .3);
            Assert.AreEqual((9, 9), (f.Foes.Count(u => u.Brawl != 0), f.Foes.Count(u => u.Ice <= 0)));
        }

        [Test]
        public void OneWearsOneFaceAndIsInOneBrawl()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 9) });
            foreach (var u in f.Foes) { Put(f, u, 400); u.Hp = u.MaxHp = 1e5; }
            var told = new List<RoadEvent>();
            for (int i = 0; i < 6; i++)
            {
                Use(f, 1);
                told.AddRange(Told(f, .1, () =>
                {
                    foreach (var u in f.Foes) Assert.IsFalse(u.Faced > 0 && u.Brawl != 0);
                    foreach (var b in f.Brawls) Assert.IsTrue(b.ins.All(o => o.brawl == b));
                    Assert.AreEqual(f.Foes.Count(u => u.Brawl != 0), f.Brawls.Sum(b => b.ins.Count));
                }));
            }
            // Those who are in a heap already are not called to the next one as long as others are free.
            var faced = told.Where(e => e.Cue == RoadCue.Faced).Select(e => e.Who).ToList();
            Assert.AreNotEqual(faced[0], faced[1]);
            Told(f, 2);
            Assert.IsEmpty(f.Brawls);
            Assert.IsTrue(f.Foes.All(u => u.Faced == 0 && u.Brawl == 0));
        }

        [Test]
        public void AToadLeavesThemAloneMeanwhile()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 5), (RoadKits.Toad, 1) });
            foreach (var u in f.Foes) { Put(f, u, 300); u.Hp = u.MaxHp = 1e5; }
            Big(f).lick = .2;
            Use(f, 1);
            // (The first one is thrown out .16 s after the face has landed: from then on it can have that one.)
            Run(f, .28, () => Assert.IsEmpty(f.Tongues));
            Run(f, .8);
            Assert.IsNotEmpty(f.Tongues.Select(t => t.Id).Concat(Big(f).fed?.Select(o => o.Id) ?? new int[0]));
        }

        // --- A ring closes ---

        [Test]
        public void EarlyTheStandingStrikerIsFooledAndStrikesItsOwn([Values(1, 2)] int size, [Values(RoadKits.Mossling, RoadKits.Revenant)] int big)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 12), (RoadKits.Bandit, 1), (big, 2) });
            var b = Put(f, Big(f), 100);
            var other = Put(f, f.Foes.Last(u => u.Of.HeavyEvery > 0), 420);
            var bandit = Put(f, f.Foes.First(u => u.Kind == RoadKits.Bandit), 380);
            bandit.Hp = bandit.MaxHp = 1000;
            int n = 0;
            foreach (var u in Small(f)) { Put(f, u, n < 6 ? 60 + 4 * n : 300 + 4 * n); u.Hp = u.MaxHp = 1e4; n++; }
            Rears(f, b, 1.05);
            double was = b.Hp, whole = other.Hp;
            int id = Lay(f, Hyena, size);
            var shown = f.Aim(id);
            var on = f.Unit(shown[0]);
            Assert.IsTrue(on.Of.Small && on.X > b.X, "one of its own right behind it");
            Assert.IsTrue(shown.Contains(b.Id) && shown.Contains(bandit.Id) && shown.Contains(other.Id));
            Assert.IsTrue(Small(f).Where(u => Math.Abs(u.X - on.X) < 180).All(u => shown.Contains(u.Id)));
            Quiet(f); f.Play(id);
            var told = Told(f, 1.6);
            Assert.AreEqual((1, 0, 0), (f.Broken, f.Smashes, f.Blunders));
            var fooled = told.Single(e => e.Cue == RoadCue.Fooled);
            Assert.AreEqual((b.Id, 0, (double)on.Id), (fooled.Who, fooled.Size, fooled.Amount));
            var slap = told.Single(e => e.Cue == RoadCue.Slaps);
            Assert.AreEqual((b.Id, 180.0), (slap.Who, slap.Amount));
            Assert.AreEqual(was, b.Hp, 1e-9, "it takes nothing itself");
            Assert.AreEqual(slap.Size, told.Count(e => e.Cue == RoadCue.Swept));
            Assert.IsTrue(on.Down);
            Assert.AreEqual(500, bandit.Hp, 200, "middle ones lose half");
            Assert.AreEqual(whole * .88, other.Hp, 1e-6, "big ones an eighth");
            Assert.IsTrue(b.Fooled == 0 && b.FoolStruck && !b.Down);
            // Whoever was struck had lit up.
            foreach (var e in told) if (e.Cue == RoadCue.Hurt && e.Who < 9000) Assert.IsTrue(shown.Contains(e.Who));
        }

        [Test]
        public void TheBlowComesDownAThirdOfASecondLater()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 5), (RoadKits.Mossling, 1) });
            var b = Put(f, Big(f), 100);
            foreach (var u in Small(f)) Put(f, u, 260);
            Rears(f, b, 1);
            Use(f, 1);
            double from = 0, blow = 0;
            Run(f, 1, () => { foreach (var e in f.Events) { if (e.Cue == RoadCue.Fooled) from = f.Time; if (e.Cue == RoadCue.Slaps) blow = f.Time; } f.Events.Clear(); });
            Assert.AreEqual(.34, blow - from, .02);
        }

        /// <summary>A hook or a rod has carried it off before its blow came down: it strikes whoever is near it then, not at the heap far away.</summary>
        [Test]
        public void CarriedOffItDoesNotStrikeAtTheOldHeap([Values(false, true)] bool somebody)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 8), (RoadKits.Mossling, 1) });
            var b = Put(f, Big(f), 200);
            var small = Small(f);
            for (int i = 0; i < small.Count; i++) Put(f, small[i], somebody && i > 5 ? 1000 : 240 + 12 * i);
            Rears(f, b, 1);
            Use(f, 1);
            var told = Told(f, 1.6, () => { if (b.Fooled > 0 && !b.FoolStruck && b.X < Edge(f) + 700) b.X = Edge(f) + 900; });
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Fooled));
            foreach (var e in told.Where(e => e.Cue == RoadCue.Slaps)) Assert.Greater(e.X, Edge(f) + 600);
            Assert.AreEqual(somebody ? 1 : 0, told.Count(e => e.Cue == RoadCue.Slaps));
            Assert.IsTrue(b.Fooled == 0 && !b.Down);
        }

        [Test]
        public void TheChargingOneRunsBackThroughItsOwn([Values(RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker)] int big, [Values(false, true)] bool around, [Values(0, 1)] int arm)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 14), (big, 1) });
            He(f).Arm = arm;
            var b = Put(f, Big(f), around ? 500 : 900);
            foreach (var u in Small(f)) { u.X = 1e5; u.Fast = 0; }
            Rears(f, b, .9, rams: true);
            int n = 0;
            foreach (var u in Small(f)) { Put(f, u, 0); u.X = b.X + 150 + 12 * n++; }
            double at = b.X, hp = b.Hp;
            int id = Lay(f, Hyena, 1);
            var shown = f.Aim(id);
            Quiet(f); f.Play(id);
            bool ran = false, hoop = false;
            double to = 0;
            var told = Told(f, 1.2, () => { if (b.RunsBack) to = Math.Max(to, b.X); ran |= b.RunsBack; hoop |= b.Hoop; Assert.AreEqual(b.RunsBack, b.RunsBack && b.Rolls > 0); });
            Assert.IsTrue(ran && !hoop && !b.RunsBack);
            Assert.AreEqual((1, 0, 0, 0), (f.Broken, f.Hoops, f.Bowled, f.Smashes));
            Assert.AreEqual(1, told.Single(e => e.Cue == RoadCue.Fooled).Size);
            Assert.Greater(to, at + 150);
            Assert.AreEqual(hp, b.Hp);
            var struck = told.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who).Distinct().ToList();
            int dark = struck.Count(x => !shown.Contains(x)), none = shown.Count(x => x != b.Id && !struck.Contains(x));
            // (They walk on and make room for each other meanwhile: the last one may just get away.)
            Assert.IsTrue(dark == 0 && none <= 1, $"{shown.Count} shown, {f.Fell} fell, it ran from {at:0} to {to:0}: {dark} struck in the dark, {none} shown and not struck");
        }

        [Test]
        public void OnGoldOrByThreeJoinedItsOwnTrickGoesOff([Values(RoadKits.Boar, RoadKits.Lurker, RoadKits.Toad, RoadKits.Revenant)] int big, [Values(1, 3)] int size, [Values(0, 1)] int arm)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 14), (big, 1) });
            He(f).Arm = arm;
            var b = Put(f, Big(f), 120);
            b.Hp = b.MaxHp = 1e5;
            var s = Small(f);
            int n = 0;
            foreach (var u in s) Put(f, u, 330 + 10 * n++);
            if (big == RoadKits.Toad)
            {
                Put(f, b, 700);
                b.lick = 0;
                for (int i = 0; i < 600 && !b.Crammed; i++) { Quiet(f); f.Step(Tick); }
                Assert.IsTrue(b.Crammed);
                Put(f, b, 120);
                n = 0;
                foreach (var u in Small(f)) Put(f, u, 330 + 10 * n++);
            }
            Rears(f, b, size == 1 ? .5 : 1);
            var shown = f.Aim(Lay(f, Hyena, size));
            Use(f, size);
            var told = Told(f, 1.2);
            Assert.AreEqual((1, 0, 0), (f.Broken, f.Smashes, f.Fools));
            Assert.AreEqual(1, f.Bowled + f.Hoops + f.Bursts + f.Blunders);
            Assert.IsEmpty(told.Where(e => e.Cue == RoadCue.Fooled || e.Cue == RoadCue.Slaps));
            foreach (var e in told) if (e.Cue == RoadCue.Hurt && e.Who != b.Id && !told.Any(o => o.Cue == RoadCue.Spiked && o.Amount == e.Who)) Assert.IsTrue(shown.Contains(e.Who), "struck without a word");
        }

        [Test]
        public void AGiantsRingNeedsThreeJoinedOrTheRoundBlock([Values(1, 2, 3, 4)] int size, [Values(RoadKits.Thornheart, RoadKits.Bogmother)] int giant)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 30), (giant, 1) });
            var b = Put(f, Big(f), 240);
            b.Hp = b.MaxHp = 1e5;
            int n = 0;
            foreach (var u in Small(f)) Put(f, u, 240 + 12 * n++);
            Rears(f, b, 1.2);
            var shown = f.Aim(Lay(f, Hyena, size));
            Assert.AreEqual(size >= 3, shown.Contains(b.Id));
            Use(f, size);
            Told(f, 2);
            Assert.AreEqual(size >= 3 ? (1, 0) : (0, 1), (f.Broken, f.Smashes));
            Assert.AreEqual(size >= 3 && giant == RoadKits.Bogmother ? 1 : 0, f.Tipped);
            Assert.AreEqual(size >= 3 && giant == RoadKits.Thornheart ? 1 : 0, f.Fools);
        }

        [TestCase(1, 2.5)]
        [TestCase(2, 6.0)]
        [TestCase(3, 13.0)]
        public void WithNobodyNearItSlapsItself(int size, double hits)
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1), (RoadKits.Tadpole, 1) });
            var b = Put(f, Big(f), 60);
            b.Hp = b.MaxHp = 1e5;
            Rears(f, b, 1);
            CollectionAssert.AreEqual(new[] { b.Id }, f.Aim(Lay(f, Hyena, size)));
            Use(f, size);
            var told = Told(f, 1.5, () => { if (b.Fooled > 0) Assert.Greater(b.Faced, 0, "the face is on as long"); });
            Assert.AreEqual(1e5 - 2 * hits * Might(f), b.Hp, 1e-6, "the face, and its own hand");
            var slap = told.Single(e => e.Cue == RoadCue.Slaps);
            Assert.AreEqual((b.Id, 0.0), (slap.Who, slap.Amount));
            Assert.AreEqual((double)b.Id, told.Single(e => e.Cue == RoadCue.Fooled).Amount);
            Assert.AreEqual((1, 0, 0.0), (f.Broken, f.Smashes, b.Fooled));
        }

        [Test]
        public void PressedInTheLastMomentIsInTime([Values(0, 1)] int arm)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 6), (RoadKits.Mossling, 1) });
            He(f).Arm = arm;
            var b = Put(f, Big(f), 200);
            foreach (var u in Small(f)) Put(f, u, 380);
            Rears(f, b, .034);
            Use(f, 1);
            Told(f, 1.2);
            Assert.AreEqual((1, 0, 1), (f.Broken, f.Smashes, f.Fools));
            Assert.AreEqual(1, f.Stops[Hyena]);
        }

        // --- The round block ---

        [Test]
        public void TheRoundBlockIsForEverybodyInSight([Values(false, true)] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Tadpole, 40), (RoadKits.Bandit, 4), (RoadKits.Mossling, 2) });
            int n = 0;
            foreach (var u in f.Foes) { u.Hp = u.MaxHp = u.Of.HeavyEvery > 0 ? 1e5 : 5; Put(f, u, 60 + (around ? 480.0 : 1200) * (n * 7 % 46) / 46, around ? n * 2.4 : 0); n++; }
            var shown = f.Aim(Lay(f, Hyena, 4));
            Assert.AreEqual(46, shown.Count);
            Use(f, 4);
            var heads = f.Shots.Where(s => s.Look == RoadLook.Face).ToList();
            Assert.That(heads.Count, Is.InRange(3, 5));
            Assert.IsTrue(heads.Take(2).All(s => s.aim.Of.HeavyEvery > 0), "the big ones wear one");
            var told = Told(f, 2.2);
            Assert.AreEqual(44, f.Fell);
            Assert.AreEqual(46 - heads.Count, told.Count(e => e.Cue == RoadCue.Tumbles));
            foreach (var b in f.Foes.Where(u => u.Of.HeavyEvery > 0)) Assert.LessOrEqual(b.Hp, 1e5 - 12 * Might(f) + 1e-6);
            Assert.AreEqual(heads.Count, told.Count(e => e.Cue == RoadCue.Faced && e.Size == 4 && e.Amount == 1.4));
        }

        /// <summary>A small face is on its way to the giant already (it breaks no ring of his), or one that draws back now was called to a heap: the round block stops his blow all the same.</summary>
        [Test]
        public void TheRoundBlockStopsTheBlowOfOneWhoIsSpokenFor([Values(false, true)] bool giant)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 6), (giant ? RoadKits.Thornheart : RoadKits.Mossling, 1) });
            if (!giant) He(f).Fork = 2;
            var b = Put(f, Big(f), giant ? 260 : 300);
            b.Hp = b.MaxHp = 1e5;
            foreach (var u in Small(f)) { if (!giant) Put(f, u, 300); u.Hp = u.MaxHp = 1e5; }
            if (giant) Rears(f, b, .3);
            Use(f, giant ? 1 : 2);
            if (!giant) { Rears(f, b, 9); foreach (var s in f.Shots) Assert.IsTrue(s.sure.Contains(b)); }
            else { Assert.AreSame(b, f.Shots.Single().aim); foreach (var u in Small(f)) Put(f, u, 900); }
            Assert.IsTrue(f.Shots.Count > 0 && f.Closing == b);
            CollectionAssert.Contains(f.Aim(Lay(f, Hyena, 4)), b.Id);
            Use(f, 4);
            Told(f, 1.5);
            Assert.AreEqual((1, 0), (f.Broken, f.Smashes));
        }

        [Test]
        public void HerHelpersHangOnTheGiant()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 11), (RoadKits.Bogmother, 1) });
            var b = Put(f, Big(f), 260);
            b.Hp = b.MaxHp = 1e5;
            foreach (var u in Small(f)) Put(f, u, 300);
            Use(f, 4);
            Run(f, .4);
            Assert.AreEqual((1, b.Id), (f.Brawls.Count, f.Brawls[0].On));
            Assert.AreEqual(11, f.Brawls[0].Many);
            Assert.AreEqual(4, b.FacedSize);
            Told(f, 1.5);
            Assert.AreEqual(1e5 - (12 + 11 * 1.2) * Might(f), b.Hp, 1e-6);
        }

        [Test]
        public void AGiantItWouldFellFallsWhenTheBrawlIsOver()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 9), (RoadKits.Thornheart, 1) });
            var b = Put(f, Big(f), 260);
            b.Hp = 1;
            foreach (var u in Small(f)) Put(f, u, 300);
            Use(f, 3);
            Run(f, .6);
            Assert.IsTrue(!b.Down && b.Faced > 0 && !f.Won);
            Run(f, .9);
            Assert.IsTrue(b.Down && f.Won);
            Assert.IsEmpty(f.Brawls);
        }

        // --- The box ---

        [TestCase(1, 6, 220.0, .9, 3.0)]
        [TestCase(2, 12, 340.0, 1.4, 6.5)]
        [TestCase(3, 24, 520.0, 2.0, 14.0)]
        public void TheBoxDrawsThemAndThrowsThemAll(int size, int many, double far, double time, double hits)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 40) });
            He(f).Arm = 1;
            Assert.AreEqual(many, RoadFight.Count(Hyena, size, 1));
            var s = Small(f);
            foreach (var u in s) u.Hp = u.MaxHp = 1e4;
            Put(f, s[0], 600); Put(f, s[1], 600 + far - 2); Put(f, s[2], 600 - far + 2); Put(f, s[3], 600 + far + 2);
            Assert.AreEqual(3, f.Aim(Lay(f, Hyena, size)).Count);
            for (int i = 4; i < 40; i++) Put(f, s[i], 600);
            var shown = f.Aim(Lay(f, Hyena, size));
            Assert.AreEqual(many, shown.Count);
            Use(f, size);
            Assert.AreEqual((RoadLook.Box, .25), (f.Shots.Single().Look, f.Shots.Single().Time));
            double box = 0, up = 0;
            var struck = new List<int>();
            Run(f, .25 + time + .1, () =>
            {
                foreach (var e in f.Events)
                {
                    if (e.Cue == RoadCue.Boxed) { box = f.Time; Assert.AreEqual((time, size), (e.Amount, e.Size)); }
                    if (e.Cue == RoadCue.Sprung) { up = f.Time; Assert.AreEqual(many, e.Size); }
                    if (e.Cue == RoadCue.Hurt) { struck.Add(e.Who); Assert.AreEqual(hits * Might(f), e.Amount, 1e-6); }
                }
                f.Events.Clear();
            });
            Assert.AreEqual(time, up - box, .02);
            CollectionAssert.AreEquivalent(shown, struck);
            Assert.AreEqual(many, f.Foes.Count(u => u.High > 40), "all in the air");
        }

        [Test]
        public void TheBoxLandsBehindTheStrikerWhoTurnsAndStrikesThere()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 8), (RoadKits.Mossling, 1) });
            He(f).Arm = 1;
            var b = Put(f, Big(f), 120);
            foreach (var u in Small(f)) Put(f, u, 330);
            Rears(f, b, 1);
            var shown = f.Aim(Lay(f, Hyena, 1));
            Assert.AreEqual(9, shown.Count);
            Use(f, 1);
            var told = Told(f, 1.5);
            var box = told.Single(e => e.Cue == RoadCue.Boxed);
            Assert.Greater(box.X, b.X + b.Wide);
            var slap = told.Single(e => e.Cue == RoadCue.Slaps);
            Assert.AreEqual((box.X, 0.0), (slap.X, told.Single(e => e.Cue == RoadCue.Fooled).Amount));
            Assert.AreEqual(8, f.Fell);
        }

        [Test]
        public void ABigOneBesideTheBoxFeelsIt()
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 4), (RoadKits.Thornheart, 1) });
            He(f).Arm = 1;
            var b = Put(f, Big(f), 240);
            b.Hp = b.MaxHp = 1e5;
            foreach (var u in Small(f)) Put(f, u, 1200);
            // With nobody else there it lands at his feet.
            foreach (var u in Small(f)) u.X = 1e5;
            CollectionAssert.AreEqual(new[] { b.Id }, f.Aim(Lay(f, Hyena, 2)));
            Use(f, 2);
            Told(f, 2);
            Assert.AreEqual(1e5 - 6.5 * Might(f), b.Hp, 1e-6);
        }

        /// <summary>Until 2026-12-27 it did nothing at all where only coats stood: nobody lit up, nobody was hurt.</summary>
        [Test]
        public void ACoatBesideTheBoxFeelsItLikeAnyBlock([Values(1, 2, 3)] int size)
        {
            var f = new RoadFight(new[] { Stone, Hyena, Bow }.Select(RoadKits.Of).ToArray(), new RoadStop { Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3) } } }, 3, Each(8)) { Safe = true };
            Run(f, .3);
            He(f).Arm = 1;
            var coat = f.Foes.Single(u => u.Of.Coat > 0);
            Put(f, coat, 240);
            coat.Hp = coat.MaxHp = 1e5;
            CollectionAssert.AreEqual(new[] { coat.Id }, f.Aim(Lay(f, Hyena, size)).Where(id => id == coat.Id));
            Use(f, size);
            var told = Told(f, 3.6);
            Assert.AreEqual(1, told.Single(e => e.Cue == RoadCue.Sprung).Size);
            Assert.AreEqual(size >= 3, told.Any(e => e.Cue == RoadCue.Topples && e.Who == coat.Id), "three joined topple it");
            Assert.AreEqual(size, f.Fell, "one of them for each block");
        }

        // --- The talents ---

        [Test]
        public void TwoFaces([Values(0, 1)] int arm)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 24) });
            He(f).Arm = arm;
            He(f).Pick = 1;
            int n = 0;
            foreach (var u in Small(f)) Put(f, u, n < 12 ? 200 + 5 * n : 800 + 5 * n, 0 * n++);
            var shown = f.Aim(Lay(f, Hyena, 1));
            Assert.AreEqual(2 * (arm == 1 ? 6 : 5), shown.Count);
            Use(f, 1);
            var told = Told(f, 1.6);
            Assert.AreEqual(2, told.Count(e => e.Cue == (arm == 1 ? RoadCue.Boxed : RoadCue.Faced)));
            CollectionAssert.AreEquivalent(shown, told.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who).Distinct());
            // Not with joined ones.
            Use(f, 2);
            Assert.AreEqual(1, f.Shots.Count);
            // One alone gets one.
            f = Against(who: new[] { (RoadKits.Tadpole, 1) });
            He(f).Pick = 1;
            Put(f, f.Foes[0], 300);
            Use(f, 1);
            Assert.AreEqual(1, f.Shots.Count);
        }

        [Test]
        public void PassedOn([Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 60) });
            He(f).Arm = arm;
            He(f).Pick = 2;
            int n = 0;
            foreach (var u in Small(f)) { Put(f, u, 200 + 14 * n++); u.Hp = u.MaxHp = 1e5; }
            Use(f, size);
            var cue = arm == 1 && size < 4 ? RoadCue.Boxed : RoadCue.Faced;
            double from = double.NaN;
            var sizes = new List<int>();
            Run(f, 5, () =>
            {
                foreach (var e in f.Events) { if (e.Cue == cue) sizes.Add(e.Size); if (e.Cue == RoadCue.Brawled && double.IsNaN(from)) { from = e.X; foreach (var s in f.Shots) Assert.AreEqual(e.X, s.X0); } }
                f.Events.Clear();
            });
            if (size == 4) CollectionAssert.AreEqual(Enumerable.Repeat(4, sizes.Count), sizes);
            else CollectionAssert.AreEqual(size == 1 ? new[] { 1 } : new[] { size, size - 1 }, sizes);
            Assert.IsEmpty(f.Brawls);
        }

        [Test]
        public void Turncoat([Values(0, 1)] int arm, [Values(false, true)] bool gold)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 6), (RoadKits.Mossling, 6), (RoadKits.Revenant, 1) });
            He(f).Arm = arm;
            He(f).Fork = 1;
            var b = Put(f, f.Foes.Single(u => u.Kind == RoadKits.Revenant), 120);
            foreach (var u in f.Foes) if (u != b) { Put(f, u, 330); u.Hp = u.MaxHp = 1e6; }
            Rears(f, b, gold ? .5 : 1);
            Use(f, 1);
            Told(f, .1);
            var told = Told(f, 5);
            Assert.AreEqual((1, gold ? 1 : 0), (f.Broken, f.Blunders));
            Assert.AreEqual(3, told.Count(e => e.Cue == RoadCue.Slaps));
            Assert.IsTrue(b.Fooled == 0 && b.foolLeft == 0);
        }

        [Test]
        public void TurncoatAfterTheRunBack()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 8), (RoadKits.Tadpole, 1) });
            He(f).Fork = 1;
            var b = Put(f, Big(f), 900);
            Rears(f, b, .8, rams: true);
            foreach (var u in f.Foes) if (u != b) { Put(f, u, 0); u.X = b.X + 200; u.Hp = u.MaxHp = 1e6; }
            Use(f, 1);
            // The run is the first of the three.
            Assert.AreEqual(2, Told(f, 3).Count(e => e.Cue == RoadCue.Slaps));
        }

        [Test]
        public void BigOnesToo([Values(0, 1)] int arm, [Values(1, 2, 3)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Tadpole, 3), (RoadKits.Mossling, 3), (RoadKits.Thornheart, 1) });
            He(f).Arm = arm;
            He(f).Fork = 2;
            foreach (var u in f.Foes) { u.Hp = u.MaxHp = 1e5; if (!u.Of.Boss) Put(f, u, 500); }
            var shown = f.Aim(Lay(f, Hyena, size));
            Use(f, size);
            Run(f, .45);
            int bigs = f.Foes.Count(u => u.Brawl != 0 && u.Of.HeavyEvery > 0);
            // (Three joined mark a big one: that one is in the middle.)
            Assert.AreEqual(size == 1 ? 0 : arm == 1 || size == 2 ? 3 : 2, bigs);
            var struck = Told(f, 2.5).Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who).Distinct().ToList();
            foreach (int id in struck) Assert.IsTrue(shown.Contains(id));
        }

        // --- Attacked from all sides ---

        [Test]
        public void FromAllSidesOnlyThoseOnItsSideCome([Values(0, 1)] int arm)
        {
            Assert.IsFalse(RoadFight.AllAround(Hyena, 0, 0) || RoadFight.AllAround(Hyena, 1, 2));
            var f = Against(true, who: new[] { (RoadKits.Tadpole, 24) });
            He(f).Arm = arm;
            int n = 0;
            foreach (var u in Small(f)) { Put(f, u, 60 + 5 * (n % 5), n < 14 ? 2 + .05 * n : 2 + Math.PI - .5 + .1 * (n - 14)); u.Hp = u.MaxHp = 1e5; n++; }
            var shown = f.Aim(Lay(f, Hyena, 3)).Select(f.Unit).ToList();
            Assert.AreEqual(14, shown.Count);
            Assert.IsTrue(shown.All(u => Math.Abs(RoadFight.Turned(u.Turn - 2.3)) < 1.4));
            Use(f, 3);
            var struck = new HashSet<int>();
            Run(f, .55, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt) struck.Add(e.Who); f.Events.Clear(); foreach (var u in f.Foes) Assert.GreaterOrEqual(u.X, Start + RoadFight.Hold, "never through the three"); });
            var b = f.Brawls.Single();
            foreach (var u in f.Foes.Where(u => u.Brawl != 0)) Assert.Less(Math.Sqrt(Math.Pow(u.Gx - b.X, 2) + Math.Pow(u.Gz - b.Z, 2)), 170, "they stand round it on the ground");
            struck.UnionWith(Told(f, 2).Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who));
            Assert.AreEqual(14, struck.Count);
        }

        // --- What lights up is what it strikes ---

        /// <summary>A real crowd on its way, blocks of every size, both weapons and all talents, with and without a ring: whoever lights up is struck by it, and whoever is
        /// struck had lit up. (Passed on goes somewhere nobody can know yet, and Turncoat's later blows find whoever is there: left out. Where a big one's blow comes down
        /// the others walk on meanwhile: one or two of them may get away or come along.)</summary>
        [Test]
        public void WhatLightsUpIsStruck([Values(false, true)] bool around, [Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size, [Values(RoadKits.Mossling, RoadKits.Boar, RoadKits.Lurker, RoadKits.Revenant)] int big)
        {
            var said = "";
            int rings = 0;
            for (int seed = 0; seed < 14; seed++)
            {
                var f = new RoadFight(new[] { Stone, Hyena, Bow }.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Strong = 3, Crowd = 1, Waves = new[] { new[] { (RoadKits.Tadpole, 24), (RoadKits.Bandit, 3), (big, 2) } } }, seed, Each(6)) { Safe = true };
                He(f).Arm = arm;
                He(f).Pick = seed % 2;
                He(f).Fork = seed % 3 == 0 ? 2 : 0;
                Run(f, 1.5 + .37 * seed);
                if (seed % 2 == 0) for (int i = 0; i < 900 && !(f.Closing != null && f.Closing.Wind - f.Closing.T <= 1.1 - .07 * seed); i++) { Quiet(f); f.Step(Tick); }
                foreach (var u in f.Foes) u.Hp = u.MaxHp = 1e5;
                bool ring = f.Closing != null;
                int id = Lay(f, Hyena, size);
                var shown = f.Aim(id);
                CollectionAssert.AreEqual(shown, f.Aim(id), "looking changes nothing");
                Quiet(f); f.Play(id);
                HashSet<int> struck = new HashSet<int>(), swept = new HashSet<int>(), gone = new HashSet<int>();
                // (The Lurker's wheel rolls so long that others walk into it whom nobody could know of, with Ranger and Ram too.)
                int wheel = 0;
                foreach (var e in Told(f, 3))
                {
                    if (e.Cue == RoadCue.Hoop) wheel = e.Who;
                    // (Whom a Boar running through them takes along on its back is out of it.)
                    if (e.Cue == RoadCue.Spiked) gone.Add((int)e.Amount);
                    if (e.Cue == RoadCue.Swept && e.Amount == wheel && !shown.Contains(e.Who)) swept.Add(e.Who);
                    if (e.Cue == RoadCue.Hurt && e.By == He(f).Seat && !swept.Contains(e.Who)) struck.Add(e.Who);
                }
                bool loose = f.Fools > 0 || f.Hoops + f.Blunders + f.Bowled > 0;
                if (ring) rings++;
                // The striker itself is only broken off.
                int dark = struck.Count(x => !shown.Contains(x)), none = shown.Count(x => !struck.Contains(x) && !gone.Contains(x) && f.Unit(x)?.Of.HeavyEvery <= 0);
                // (Those the Boar gathers and drops again strike others where they land: with Ranger and Ram as well.)
                if (f.Bowled > 0) dark = 0;
                if (dark > (loose ? 3 : 0) || none > (loose ? 3 : 0)) said += $" [seed {seed} ring {ring} fools {f.Fools} hoops {f.Hoops} bowled {f.Bowled} blunders {f.Blunders}: {shown.Count} shown, {dark} struck in the dark, {none} shown and not struck]";
            }
            Assert.Greater(rings, 3);
            Assert.IsEmpty(said);
        }

        // --- Whole fights ---

        /// <summary>Blocks at random, everything there is: nothing hangs, is lost or counted twice.</summary>
        [Test]
        public void NothingHangs([Values(0, 1, 2, 3, 4, 5)] int part)
        {
            int brawls = 0, fools = 0;
            for (int seed = part * 1000; seed < part * 1000 + 24; seed++)
            {
                var r = new Random(seed);
                var kinds = new[] { Stone, Fire, Bow, Ram, Frost, Thorn }.OrderBy(_ => r.Next()).Take(2).Append(Hyena).ToArray();
                int[] All(Func<int> of) => Enumerable.Range(0, RoadKits.Kinds).Select(_ => of()).ToArray();
                bool ring = r.Next(3) == 0;
                var others = new[] { RoadKits.Toad, RoadKits.Boar, RoadKits.Revenant, RoadKits.Lurker, RoadKits.Bandit, RoadKits.Mossling };
                var waves = Enumerable.Range(0, 5).Select(_ => new[] { (RoadKits.Tadpole, 16), (RoadKits.Bandit, 3), (others[r.Next(6)], 1 + r.Next(3)) }).ToList();
                if (!ring && r.Next(2) == 0) waves.Add(new[] { (r.Next(2) == 0 ? RoadKits.Bogmother : RoadKits.Thornheart, 1) });
                var stop = new RoadStop { Around = ring, Strong = 3, Crowd = 2, Coat = !ring, Fast = r.Next(4) == 0, Waves = waves.ToArray(), Help = new[] { (RoadKits.Tadpole, 8) } };
                var f = new RoadFight(kinds.Select(RoadKits.Of).ToArray(), stop, seed, All(() => 8), All(() => r.Next(3)), picks: All(() => r.Next(3)), forks: All(() => r.Next(3))) { Safe = r.Next(3) > 0 };
                var fell = new HashSet<int>();
                var since = new Dictionary<int, double>();
                double next = 0;
                for (int i = 0; i < 60 * 240 && !f.Won && !f.Lost; i++)
                {
                    if (f.Time >= next)
                    {
                        next = f.Time + .15 + r.NextDouble() * .8;
                        var hs = f.Heroes.Where(h => !h.Down).ToList();
                        var h = r.Next(2) == 0 && !He(f).Down ? He(f) : hs[r.Next(hs.Count)];
                        int id = Lay(f, h.Kind, r.Next(7) == 0 ? 4 : 1 + r.Next(3));
                        f.Aim(id);
                        f.Play(id);
                    }
                    f.Step(Tick);
                    foreach (var e in f.Events)
                    {
                        if (e.Cue == RoadCue.Fall && f.Heroes.All(h => h.Id != e.Who)) Assert.IsTrue(fell.Add(e.Who), $"{seed}: {e.Who} fell twice");
                        if (e.Cue == RoadCue.Brawled) brawls++;
                        if (e.Cue == RoadCue.Fooled) fools++;
                        Assert.IsTrue(double.IsFinite(e.X) && double.IsFinite(e.Amount) && double.IsFinite(e.Z), $"{seed}: {e.Cue}");
                    }
                    f.Events.Clear();
                    foreach (var b in f.Brawls) Assert.IsTrue(b.T < b.Time + .02 && b.Out + b.lost + b.ins.Count == b.Many, $"{seed}: a heap that does not end or does not add up");
                    foreach (var u in f.Foes)
                    {
                        Assert.IsTrue(double.IsFinite(u.X) && double.IsFinite(u.Turn) && double.IsFinite(u.Hp) && double.IsFinite(u.Walked), $"{seed}: numbers");
                        if (u.Down) continue;
                        if (u.Brawl != 0) Assert.IsTrue(f.Brawls.Any(b => b.Id == u.Brawl) && u.Doing == RoadAct.None && u.Faced <= 0, $"{seed}: in a heap that is no more");
                        if (u.worn != null) Assert.IsTrue(f.Brawls.Contains(u.worn), $"{seed}: a face that stays");
                        else Assert.AreEqual(0, u.Faced);
                        Assert.IsFalse(u.RunsBack && u.Rolls <= 0);
                        // (In Frost's ice it waits for its end, as before him.)
                        if (u.doomed && u.Ice > 0) since.Remove(u.Id);
                        else if (u.doomed) { if (!since.TryGetValue(u.Id, out double at)) since[u.Id] = f.Time; else Assert.Less(f.Time - at, 4, $"{seed}: hangs doomed, kind {u.Kind}"); }
                    }
                }
                Assert.AreEqual(fell.Count, f.Fell, $"{seed}: counted");
                if (f.Won && f.Boss == null) Assert.AreEqual(f.Many, f.Fell, $"{seed}: the bar");
                Assert.IsTrue(f.Won || f.Lost, $"{seed}: never ends; {f.Foes.Count(u => !u.Down)} stand: " + string.Join(", ", f.Foes.Where(u => !u.Down).Select(u => $"{u.Kind} x{u.X:0} hp{u.Hp:0.0} {u.Doing}")));
                Assert.IsEmpty(f.Brawls);
            }
            Assert.Greater(brawls, 100);
            Assert.Greater(fools, 10);
        }

        /// <summary>Without him nothing of it is there.</summary>
        [Test]
        public void AFightWithoutHimKnowsNothingOfIt()
        {
            foreach (int stop in new[] { 0, 5, 7 })
            {
                var f = new RoadFight(null, RoadKits.Road[stop], 4, Each(stop)) { Safe = true };
                double next = 1;
                for (int i = 0; i < 60 * 40 && !f.Won; i++)
                {
                    if (f.Time >= next && f.Row.Count > 0) { next = f.Time + .7; f.Play(f.Row[0].Id); }
                    f.Step(Tick);
                    foreach (var e in f.Events) Assert.Less((int)e.Cue, (int)RoadCue.Faced);
                    f.Events.Clear();
                    Assert.IsEmpty(f.Brawls);
                }
                Assert.AreEqual(0, f.Fools);
            }
        }

        // --- On the road like the others ---

        [Test]
        public void HeIsOneOfThem()
        {
            Assert.AreEqual((RoadFight.Hyena, "Paste"), (RoadKits.Hyena.Kind, RoadLook.Paste.ToString()));
            var f = Against(team: new[] { Stone, Hyena, Bow }, who: new[] { (RoadKits.Tadpole, 1) });
            Assert.AreEqual(He(f).Seat, f.Leader, "he leads whenever he goes along");
            Put(f, f.Foes[0], 200);
            f.Foes[0].Hp = 1e5;
            f.Events.Clear();
            for (int i = 0; i < 90 && !f.Events.Exists(e => e.Cue == RoadCue.Hurt); i++) { f.Heroes[0].Cool = f.Heroes[2].Cool = 999; if (i == 0) He(f).Cool = 0; f.Step(Tick); if (f.Shots.Count > 0) Assert.AreEqual(RoadLook.Paste, f.Shots[0].Look); }
            Assert.AreEqual(Might(f), f.Events.Single(e => e.Cue == RoadCue.Hurt).Amount, 1e-6);
            double might = 10;
            CollectionAssert.AreEqual(new[] { 25.0, 60, 130, 120 }, Enumerable.Range(1, 4).Select(n => RoadFight.Does(Hyena, n, might)));
            CollectionAssert.AreEqual(new[] { 30.0, 65, 140, 120 }, Enumerable.Range(1, 4).Select(n => RoadFight.Does(Hyena, n, might, 1)));
            CollectionAssert.AreEqual(new[] { 4, 9, 20 }, Enumerable.Range(1, 3).Select(n => RoadFight.Count(Hyena, n, 0)));
        }

        [Test]
        public void ARingBringsHisBlock()
        {
            var f = new RoadFight(new[] { RoadKits.Thorn, RoadKits.Fire, RoadKits.Hyena }, new RoadStop { Waves = new[] { new[] { (RoadKits.Mossling, 1) } } }, 3) { Safe = true };
            for (int i = 0; i < 900 && f.Closing == null; i++) { Quiet(f); f.Step(Tick); f.Row.RemoveAll(b => b.Seat == He(f).Seat); }
            Run(f, .3);
            Assert.IsTrue(f.Row.Any(b => b.Seat == He(f).Seat), "he is the only one who can stop it");
        }

        [Test]
        public void OnTheTrainingRoadHeShowsAllOfIt([Values(0, 1)] int arm, [Values(1, 2, 3, 4)] int size, [Values(0, 1, 2)] int pick, [Values(0, 1, 2)] int fork)
        {
            var f = RoadFight.ForYard();
            f.Enter(Hyena, 6, arm, pick, fork: fork);
            f.Full();
            f.Events.Clear();
            f.Cast(size);
            var told = new List<RoadEvent>();
            for (int i = 0; i < 300; i++) { f.Step(Tick); told.AddRange(f.Events); f.Events.Clear(); }
            Assert.IsTrue(told.Any(e => e.Cue == (arm == 1 && size < 4 ? RoadCue.Boxed : RoadCue.Faced)));
            for (int i = 0; i < 1200 && !f.Ready(4); i++) f.Step(Tick);
            Assert.IsTrue(f.Ready(4), "and the next ones stand there");
            f.Events.Clear();
            Assert.IsTrue(f.Rears());
            for (int i = 0; i < 12; i++) f.Step(Tick);
            f.Cast(size);
            for (int i = 0; i < 60; i++) f.Step(Tick);
            Assert.AreEqual(1, f.Broken);
            Assert.IsTrue(f.Events.Any(e => e.Cue == RoadCue.Fooled));
            // Another one comes there in the middle of it: nothing of it stays.
            f.Cast(size);
            for (int i = 0; i < 25; i++) f.Step(Tick);
            f.Enter(Stone, 0, 0, 0);
            Assert.IsTrue(f.Brawls.Count == 0 && f.Shots.Count == 0 && f.Foes.All(u => u.Down || u.Faced == 0 && u.Brawl == 0 && u.Fooled == 0 && !u.doomed));
        }

        // --- What is kept ---

        [Test]
        public void AFileFromBeforeHimKeepsEverything()
        {
            // As the designer's was the evening before: lists of ten, three at home in an order of their own.
            var g = JsonConvert.DeserializeObject<RoadGains>("{\"Paper\":41,\"Fights\":23,\"Won\":7,\"Steps\":[4,5,0,3,0,3,4,0,3,0],\"Stops\":[9,0,0,0,0,2,31,0,0,0],\"Has\":[0,0,0,1,0,1,0,0,1,0]," +
                "\"Arms\":[1,1,0,0,0,1,2,0,0,0],\"Holds\":[1,0,0,0,0,1,2,0,0,0],\"Picks\":[1,2,0,0,0,1,2,0,0,0],\"Team\":[6,1,5],\"Rest\":[3,8,0],\"News\":[0,0,0,0,0,0,0,0,0,0],\"Home\":1130," +
                "\"Eyed\":[1,1,0,0,0,1,2,0,0,0],\"Forks\":[0,0,0,0,0,0,0,0,0,0]}", new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            g.Mend();
            CollectionAssert.AreEqual(new[] { 6, 1, 5 }, g.Team);
            CollectionAssert.AreEqual(new[] { 3, 8, 0, Hyena, 11, 12, 13 }, g.Rest);
            foreach (var list in new[] { g.Steps, g.Stops, g.Has, g.Arms, g.Holds, g.Picks, g.Forks, g.News, g.Eyed, g.Caught }) Assert.AreEqual((RoadKits.Kinds, 0), (list.Length, list[Hyena]));
            CollectionAssert.AreEqual(new[] { 4, 5, 0, 3, 0, 3, 4, 0, 3, 0, 0, 0, 0, 0 }, g.Steps);
            Assert.AreEqual((41, 1130, 3, 70), (g.Paper, g.Home, g.Joined, g.Until));
            Assert.IsFalse(g.Owns(Hyena) || g.Open || g.Sells(Hyena));
            CollectionAssert.AreEqual(new[] { Hyena, 11 }, g.Offered);
            Assert.AreEqual(.86, g.Swells(g.Home), 1e-9);
            // He comes like the others: for nothing, as strong as the weakest of the three, his box lies in the shop.
            g.Home = 1200;
            Assert.IsTrue(g.Take(Hyena));
            Assert.AreEqual((3, 41), (g.StepsOf(Hyena), g.Paper));
            Assert.AreEqual(6, g.Earns(Hyena), "and he brings something while he stays at home");
            Assert.IsTrue(g.Sells(Hyena) && g.Goods.Contains(Hyena) && g.Ware(Hyena) == 1);
            g.Paper = 70;
            Assert.IsTrue(g.Buy(Hyena) && g.Holds[Hyena] == 1 && g.Paper == 0);
            Assert.IsTrue(g.Swap(Hyena, 6));
            CollectionAssert.AreEqual(new[] { 3, 8, 0, 6, 11, 12, 13 }, g.Rest);
            var read = JsonConvert.DeserializeObject<RoadGains>(JsonConvert.SerializeObject(g), new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            read.Mend();
            CollectionAssert.AreEqual(g.Rest, read.Rest);
            CollectionAssert.AreEqual(g.Team, read.Team);
            CollectionAssert.AreEqual(g.Has, read.Has);
        }

        [Test]
        public void NobodyShrugsHimOffBeforeTheThirdClimb()
        {
            for (int climb = 0; climb < 2; climb++) for (int i = 0; i < RoadKits.Road.Length; i++) Assert.IsFalse(RoadClimbs.Stop(i, climb).Shrugs(Hyena));
        }
    }
}
