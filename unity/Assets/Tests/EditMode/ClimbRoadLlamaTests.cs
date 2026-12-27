using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The llama (Rules/RoadLlama.cs, RoadScarf.cs; the designer's "it's often about the combination", 2026-12-27): he ties them together, and what another one's block does to one, all of them feel.</summary>
    public class ClimbRoadLlamaTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11, Mosquito = 12, Llama = 13;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static RoadUnit He(RoadFight f) => Who(f, Llama);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 90000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == 4 ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == 4 });
            return id;
        }
        static void Use(RoadFight f, int size, int kind = Llama) { int id = Lay(f, kind, size); Quiet(f); Assert.AreEqual(size, f.Play(id)); }
        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();

        /// <summary>These alone, all of them there but far off; each test puts them where it wants them.</summary>
        static RoadFight Against(bool around = false, int level = 9, int[] team = null, int arm = 0, int pick = 0, int fork = 0, params (int kind, int many)[] who)
        {
            var f = new RoadFight((team ?? new[] { Stone, Bow, Llama }).Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who } }, 3, Each(level - 1)) { Safe = true };
            var h = He(f);
            h.Arm = arm;
            h.Pick = pick;
            h.Fork = fork;
            Run(f, .3);
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; u.lick = 99; }
            f.Events.Clear();
            return f;
        }
        static double Edge(RoadFight f) => f.Around ? Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        /// <summary>It stands there, so far before the three.</summary>
        static RoadUnit Put(RoadFight f, RoadUnit u, double far, double turn = 0) { u.X = Edge(f) + far; u.Turn = turn; u.Air = u.Shove = 0; u.Cool = 99; u.Fast = 0; u.Walking = false; return u; }
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => !u.Down && u.Of.Small).ToList();
        static RoadUnit Big(RoadFight f) => f.Foes.First(u => !u.Down && u.Of.HeavyEvery > 0);
        /// <summary>A crowd of small ones from there on, `apart` px between two.</summary>
        static List<RoadUnit> Crowd(RoadFight f, double from, double apart = 40)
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
        /// <summary>Nothing fells them.</summary>
        static void Tough(IEnumerable<RoadUnit> some) { foreach (var u in some) u.Hp = u.MaxHp = 1e6; }
        static double[] Hp(IEnumerable<RoadUnit> some) => some.Select(u => u.Hp).ToArray();
        static double Arrow(RoadFight f) => RoadFight.Does(Bow, 1, Who(f, Bow).Might);

        // --- He ties them ---

        [Test]
        public void ABlockTiesTheBigOnesFirstAndThenTheNearest([Values(1, 2, 3)] int size)
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 30), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60, 30);
            var big = Put(f, Big(f), 1100);
            Tough(f.Foes);
            var aimed = f.Aim(Lay(f, Llama, size));
            Use(f, size);
            int many = RoadFight.Ties(size);
            Assert.AreEqual(new[] { 8, 14, 20 }[size - 1], many);
            Assert.AreEqual(many, RoadFight.Count(Llama, size, 0), "the number under the block");
            CollectionAssert.AreEquivalent(new[] { big }.Concat(s.Take(many - 1)), f.Thread.On, "the big one is farthest off, and he has one all the same");
            CollectionAssert.AreEquivalent(f.Thread.On.Select(u => u.Id), aimed, "they lit up before");
            Assert.IsTrue(f.Foes.All(u => u.Tied == f.Thread == f.Thread.On.Contains(u)));
            Assert.AreEqual(many, f.Events.Count(e => e.Cue == RoadCue.Tied && e.By == He(f).Seat && e.Size == size));
            Assert.AreEqual(many, f.Hatted);
            // It costs them next to nothing, and for a moment they stumble.
            foreach (var u in f.Thread.On) { Assert.AreEqual(1e6 - He(f).Might, u.Hp, 1e-6); Assert.Greater(u.Trip, 0); Assert.IsFalse(u.Nose); }
            Assert.IsTrue(s.Skip(many).All(u => u.Hp == 1e6 && u.Trip == 0));
            Run(f, 1);
            Assert.IsTrue(f.Thread.On.Count == many && f.Thread.On.All(u => u.Trip == 0), "it waits for the next block as long as it takes");
        }

        [Test]
        public void OneArrowAndAllOfThemFeelIt([Values(false, true)] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Sprout, 20), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60, around ? 12 : 40);
            var big = Put(f, Big(f), 300);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            var on = f.Thread.On.ToList();
            var free = f.Foes.Except(on).ToList();
            double was = on[0].Hp;
            var aimed = f.Aim(Lay(f, Bow, 1));
            CollectionAssert.AreEquivalent(on.Select(u => u.Id), aimed, "all of them light up");
            f.Events.Clear();
            Use(f, 1, Bow);
            var all = Told(f, .6);
            foreach (var u in on) Assert.AreEqual(was - Arrow(f), u.Hp, 1e-6, "each as much as the one that was struck, once");
            Assert.IsTrue(free.All(u => u.Hp == 1e6));
            var tug = all.Single(e => e.Cue == RoadCue.Tugged);
            Assert.AreEqual((big.Id, on.Count - 1.0, Who(f, Bow).Seat, 1), (tug.Who, tug.Amount, tug.By, tug.Size));
            // Only then it is torn, and the hats are off.
            Assert.IsNull(f.Thread);
            Assert.IsTrue(f.Foes.All(u => u.Tied == null));
            Assert.AreEqual((1, on.Count - 1), (f.Passed, f.Jerked));
            var torn = all.Single(e => e.Cue == RoadCue.Torn);
            Assert.AreEqual((double)on.Count, torn.Amount);
            Assert.Greater(all.IndexOf(torn), all.IndexOf(tug));
            // The next one strikes one again.
            Use(f, 1, Bow);
            Run(f, .6);
            Assert.AreEqual(1, on.Count(u => u.Hp < was - Arrow(f) - 1));
        }

        /// <summary>Nobody feels a block twice because he was struck and pulled at as well.</summary>
        [Test]
        public void WhoeverWasStruckTooFeelsNoMoreThanTheOthers()
        {
            var f = Against(team: new[] { Stone, Fire, Llama }, who: new[] { (RoadKits.Sprout, 20) });
            var s = Crowd(f, 60, 90);
            // Three in one heap, the ball falls on them.
            for (int i = 4; i < 7; i++) s[i].X = s[4].X;
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            var on = f.Thread.On.ToList();
            var was = Hp(on);
            Use(f, 1, Fire);
            Run(f, .6);
            double ball = RoadFight.Does(Fire, 1, Who(f, Fire).Might);
            for (int i = 0; i < on.Count; i++) Assert.AreEqual(was[i] - ball, on[i].Hp, 1e-6);
            Assert.AreEqual(on.Count - 3, f.Jerked);
        }

        [Test]
        public void SeveralArrowsIntoOneComeToAllOfThem()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 20), (RoadKits.Mossling, 1) });
            Crowd(f, 60);
            Put(f, Big(f), 300);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            var on = f.Thread.On.ToList();
            var was = Hp(on);
            Use(f, 3, Bow);
            var all = Told(f, 1.2);
            for (int i = 0; i < on.Count; i++) Assert.AreEqual(was[i] - 8 * Arrow(f), on[i].Hp, 1e-6, "eight arrows into the big one");
            Assert.AreEqual(1, all.Count(e => e.Cue == RoadCue.Torn), "one block, however many arrows it has");
            Assert.AreEqual(1, f.Passed);
        }

        [Test]
        public void ABlockThatStrikesThemAllAlikeLeavesItWhole()
        {
            var f = Against(team: new[] { Stone, Frost, Llama }, who: new[] { (RoadKits.Sprout, 6) });
            var s = Crowd(f, 40, 20);
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            Use(f, 1, Frost);
            Run(f, .8);
            Assert.IsNotNull(f.Thread);
            Assert.AreEqual((6, 0), (f.Thread.On.Count, f.Passed));
        }

        [Test]
        public void WhatHeStrikesByHimselfDoesNotPullNorWhatWasPressedBefore()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 10), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60);
            var big = Put(f, Big(f), 300);
            Tough(f.Foes);
            // An arrow is on its way when he ties them.
            Use(f, 1, Bow);
            Use(f, 1);
            Run(f, .7);
            Assert.AreEqual((0, 0), (f.Passed, f.Jerked));
            Assert.AreEqual(8, f.Thread.On.Count);
            // And Ranger's own arrows.
            for (int i = 0; i < 120; i++) { foreach (var h in f.Heroes) if (h.Kind != Bow) h.Cool = 9; f.Step(Tick); }
            Assert.AreEqual(0, f.Passed);
            Assert.IsNotNull(f.Thread);
        }

        [Test]
        public void HatsNobodyWearsYetWaitForWhoeverComes()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 12) });
            var s = Small(f);
            for (int i = 0; i < 3; i++) Put(f, s[i], 60 + 40 * i);
            Tough(s);
            Use(f, 1);
            Assert.AreEqual((3, 5), (f.Thread.On.Count, f.Thread.Free));
            Run(f, .7);
            for (int i = 3; i < 12; i++) Put(f, s[i], 60 + 40 * i);
            Run(f, .1);
            Assert.AreEqual((8, 0), (f.Thread.On.Count, f.Thread.Free));
            // One falls: its hat is lost, nobody gets it.
            s[0].Hp = 1;
            var bow = Who(f, Bow);
            for (int i = 0; i < 90 && !s[0].Down; i++) { bow.Cool = 0; f.Step(Tick); }
            Assert.IsTrue(s[0].Down);
            f.Step(Tick);
            Assert.AreEqual((7, 0), (f.Thread.On.Count, f.Thread.Free));
        }

        [Test]
        public void OneMoreBlockAddsHatsToTheSameThread()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 30) });
            var s = Crowd(f, 60, 30);
            Tough(s);
            Use(f, 1);
            var t = f.Thread;
            Run(f, .7);
            Use(f, 1);
            Assert.AreSame(t, f.Thread);
            Assert.AreEqual((16, 16), (t.On.Count, t.Hats));
            Assert.IsTrue(t.On.All(u => u.Trip > 0), "and all of them stumble once more");
        }

        [Test]
        public void AloneOnItItFallsOnItsNose()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1) });
            var big = Put(f, Big(f), 200);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            double was = big.Hp;
            Use(f, 1, Bow);
            var all = Told(f, .4);
            Assert.AreEqual(was - 1.5 * Arrow(f), big.Hp, 1e-6, "half as much again");
            Assert.IsTrue(big.Trip > 0 && big.Nose);
            Assert.IsTrue(all.Any(e => e.Cue == RoadCue.Tripped && e.Who == big.Id && e.Size == 1));
            Assert.IsNull(f.Thread);
            Run(f, RoadFight.NoseTime + .3);
            Assert.IsTrue(big.Trip == 0 && !big.Nose);
        }

        // --- What does not run along it ---

        [Test]
        public void ItBreaksNoRingAndSetsOffNoTrick()
        {
            // Its ring closes, and Fire's ball falls on the small ones before it.
            var f = Against(team: new[] { Stone, Fire, Llama }, who: new[] { (RoadKits.Sprout, 12), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60, 0);
            var big = Put(f, Big(f), 280);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            Rears(f, big, .5);
            double was = big.Hp;
            Use(f, 1, Fire);
            Run(f, .3);
            Assert.AreEqual(was - RoadFight.Does(Fire, 1, Who(f, Fire).Might), big.Hp, 1e-6, "it feels it");
            Assert.IsTrue(big.Big && !big.Struck && big.Trip == 0, "and goes on drawing back");
            Assert.AreEqual(0, f.Broken);
        }

        [Test]
        public void ACoatOnlyLosesHealthAlongIt()
        {
            var f = new RoadFight(new[] { Stone, Bow, Llama }.Select(RoadKits.Of).ToArray(), new RoadStop { Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3), (RoadKits.Mossling, 1) } } }, 3, Each(8)) { Safe = true };
            Run(f, .3);
            var coat = f.Foes.First(u => u.Stack > 1);
            var big = Big(f);
            foreach (var u in f.Foes) { u.HeavyIn = 99; u.way = 1; }
            // (All three arrows fly at the big one.)
            Put(f, big, 100);
            Put(f, coat, 300);
            Tough(new[] { big });
            coat.Hp = coat.MaxHp = 1e6;
            Use(f, 1);
            Run(f, .7);
            Assert.IsTrue(coat.Tied != null && big.Tied != null);
            int stack = coat.Stack;
            Use(f, 2, Bow);
            Run(f, 1);
            Assert.AreEqual(stack, coat.Stack, "nobody is knocked out of it");
            Assert.AreEqual(1e6 - He(f).Might - 3 * Arrow(f), coat.Hp, 1e-6);
        }

        [Test]
        public void WhoeverFallsByFiresBlockAlongItBursts()
        {
            var f = Against(team: new[] { Stone, Fire, Llama }, who: new[] { (RoadKits.Sprout, 8) });
            var s = Crowd(f, 60, 100);
            foreach (var u in s) u.Hp = u.MaxHp = 30;
            Use(f, 1);
            Run(f, .7);
            Use(f, 1, Fire);
            var all = Told(f, .6);
            Assert.AreEqual(8, all.Count(e => e.Cue == RoadCue.Pop), "eight of them, each where it stands");
            Assert.IsTrue(s.All(u => u.Down));
        }

        [Test]
        public void IceCountsTwiceForWhoeverStandsInIt()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 7), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60);
            Put(f, Big(f), 400);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            s[2].Ice = s[2].IceOf = 3;
            double was = s[2].Hp, other = s[1].Hp;
            Use(f, 1, Bow);
            Run(f, .5);
            Assert.AreEqual(was - 2 * Arrow(f), s[2].Hp, 1e-6);
            Assert.AreEqual(other - Arrow(f), s[1].Hp, 1e-6);
            Assert.Greater(s[2].Ice, 0, "and it stays in it");
        }

        [Test]
        public void StonesWallThrowsThemAllUpAndTheThreadHolds()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 8) });
            var s = Crowd(f, 60, 100);
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            var was = Hp(s);
            CollectionAssert.AreEquivalent(s.Select(u => u.Id), f.Aim(Lay(f, Stone, 1)));
            Use(f, 1, Stone);
            Assert.IsTrue(s.All(u => u.Air > 0), "only one stood near it");
            CollectionAssert.AreEqual(was, Hp(s));
            Run(f, 1);
            Assert.AreEqual((8, 0), (f.Thread.On.Count, f.Passed));
        }

        [Test]
        public void TheSecondWallThrowsThemAllUpToo()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 8) });
            Who(f, Stone).Fork = 2;
            var s = Crowd(f, 60, 100);
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            Use(f, 2, Stone);
            Assert.AreEqual(8, s.Count(u => u.Air > 0), "the first one");
            int up = -1;
            for (int i = 0; i < 120 && up < 0; i++)
            {
                // They are back on their feet, as far away as before.
                if (i == 30) Crowd(f, 60, 100);
                f.Events.Clear();
                Run(f, Tick);
                if (f.Events.Any(e => e.Cue == RoadCue.Second)) up = s.Count(u => u.Air > 0);
            }
            Assert.AreEqual(8, up, "and the second");
        }

        [Test]
        public void WhomTheHornsReachAfterTheJerkFeelsThemToo()
        {
            // The first one he strikes draws the thread tight. Then he comes to the others himself: no blow of his is ever for nothing.
            var f = Against(team: new[] { Ram, Bow, Llama }, who: new[] { (RoadKits.Sprout, 8) });
            var s = Crowd(f, 60, 30);
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            var was = Hp(s);
            Use(f, 1, Ram);
            Run(f, 1);
            double one = RoadFight.Does(Ram, 1, Who(f, Ram).Might);
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 2, 2, 2, 2, 2 }, s.Select((u, i) => (int)Math.Round((was[i] - u.Hp) / one)).ToArray());
        }

        // --- And the others' tricks ---

        [Test]
        public void TheMosquitoEmptiesNobodyHeHasJerkedUpHimself([Values(1, 2, 3, 4)] int size, [Values(0, 1)] int arm, [Values(0, 1)] int pick)
        {
            var f = Against(team: new[] { Stone, Mosquito, Llama }, pick: pick, who: new[] { (RoadKits.Sprout, 8), (RoadKits.Mossling, 1) });
            Who(f, Mosquito).Arm = arm;
            Crowd(f, 60, 40);
            if (size == 4) Put(f, Big(f), 500);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            Assert.IsFalse(f.Thread.On.Exists(RoadFight.Helpless), "they have found their feet");
            Use(f, size, Mosquito);
            Run(f, 2);
            Assert.AreEqual(0, f.Emptied);
            // Whoever stumbles over the thread when he comes is held by the llama.
            Use(f, 1);
            Use(f, size, Mosquito);
            Run(f, 2);
            Assert.Greater(f.Emptied, 0);
        }

        [Test]
        public void AToadOnItsNoseEatsNobody()
        {
            var f = Against(team: new[] { Stone, Fire, Llama }, pick: 1, who: new[] { (RoadKits.Sprout, 8), (RoadKits.Toad, 1) });
            Crowd(f, 60, 0);
            var toad = Put(f, Big(f), 330);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            Use(f, 1, Fire);
            for (int i = 0; i < 60 && !(toad.Nose && toad.Air <= 0); i++) Run(f, Tick);
            Assert.IsTrue(toad.Nose);
            toad.lick = 0;
            Run(f, .4, () => Assert.AreEqual(0, f.Tongues.Count, "it lies there for so much longer: " + toad.Trip));
        }

        [Test]
        public void NobodyRunsToTheHeapStumblingOrOnItsNose([Values(0, 1)] int pick)
        {
            var f = Against(team: new[] { Fire, Hyena, Llama }, pick: pick, who: new[] { (RoadKits.Sprout, 12) });
            var s = Crowd(f, 100, pick == 1 ? 60 : 25);
            Tough(s);
            Use(f, 1);
            Run(f, pick == 1 ? .7 : .1);
            if (pick == 1) { Use(f, 1, Fire); Run(f, .7); }
            Assert.IsTrue(s.Exists(u => pick == 1 ? u.Nose : u.Trip > 0));
            Use(f, 3, Hyena);
            int ran = 0;
            Run(f, 1.3, () =>
            {
                ran = Math.Max(ran, s.Count(u => u.Walking || u.Brawling));
                Assert.IsFalse(s.Exists(u => u.Trip > .12 && u.Air <= 0 && (u.Walking || u.Brawling)));
            });
            Assert.Greater(ran, 0);
        }

        // --- His round block ---

        [Test]
        public void AllHisWoolHoldsEverybodyForSixSeconds([Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, who: new[] { (RoadKits.Sprout, 40), (RoadKits.Mossling, 1) });
            var s = Small(f);
            for (int i = 0; i < 25; i++) Put(f, s[i], 60 + 20 * i);
            var big = Put(f, Big(f), 700);
            Tough(f.Foes);
            Use(f, 4);
            Assert.AreEqual(26, f.Thread.On.Count);
            Run(f, .1);
            Assert.AreEqual(RoadFight.GreatTime - .1, He(f).Shorn, .03);
            // Every block of the others comes to all of them, also to whoever has only just come.
            double hits = 0;
            for (int n = 0; n < 3; n++)
            {
                Use(f, 1, Bow);
                Run(f, .5);
                hits += Arrow(f);
                Assert.IsTrue(f.Thread.On.Where(u => u != s[30]).All(u => Math.Abs(1e6 - He(f).Might - hits - u.Hp) < 1e-6), "block " + n);
                if (n == 0) Put(f, s[30], 200);
            }
            Assert.AreEqual(3, f.Passed);
            Assert.AreEqual(1e6 - He(f).Might - 2 * Arrow(f), s[30].Hp, 1e-6);
            var all = Told(f, RoadFight.GreatTime);
            Assert.IsNull(f.Thread);
            Assert.AreEqual(0, He(f).Shorn);
            Assert.IsTrue(all.Any(e => e.Cue == RoadCue.Shorn && e.Amount == 0) && all.Any(e => e.Cue == RoadCue.Torn));
            Assert.IsTrue(f.Foes.All(u => u.Tied == null));
        }

        [Test]
        public void AThreadThatWasThereOutlivesTheGreatOne()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 30) });
            var s = Crowd(f, 60, 20);
            Tough(s);
            Use(f, 1);
            Run(f, .7);
            Use(f, 4);
            Assert.AreEqual(30, f.Thread.On.Count);
            Use(f, 1, Bow);
            Run(f, RoadFight.GreatTime + .2);
            Assert.AreEqual(8, f.Thread.On.Count, "the eight he had tied before");
            Assert.AreEqual(8, f.Foes.Count(u => u.Tied != null));
            Use(f, 1, Bow);
            Run(f, .5);
            Assert.IsNull(f.Thread);
        }

        // --- The scarf ---

        [Test]
        public void WhoeverIsPressedNextTakesTheOtherOneAlong([Values(1, 2, 3)] int size)
        {
            var f = Against(team: new[] { Stone, Bow, Llama }, arm: 1, who: new[] { (RoadKits.Sprout, 20) });
            var s = Crowd(f, 60, 30);
            Tough(s);
            Use(f, size);
            Assert.IsNull(f.Thread, "it ties nobody else");
            Assert.AreEqual((size, 1), (f.Scarf.Size, f.Scarf.Holds));
            Run(f, 1);
            int used = Who(f, Stone).Used;
            Use(f, 1, Bow);
            Assert.IsNull(f.Scarf);
            var all = Told(f, .4);
            var act = all.Single(e => e.Cue == RoadCue.Act && e.Who == Who(f, Stone).Id);
            Assert.AreEqual(size, act.Size);
            Assert.AreEqual(size, f.WallSize);
            Assert.Greater(f.Wall, 0);
            Assert.AreEqual(used, Who(f, Stone).Used, "his round block comes no nearer by it");
            Assert.IsTrue(all.Any(e => e.Cue == RoadCue.Dragged && e.Who == Who(f, Stone).Id && e.By == Who(f, Bow).Seat));
            Use(f, 1, Bow);
            Run(f, .5);
            Assert.AreEqual(1, f.Dragged, "only the next one");
        }

        [Test]
        public void HisOwnBlocksDrawNobodyAlongAndTwoScarvesAreOneBigger()
        {
            var f = Against(arm: 1, who: new[] { (RoadKits.Sprout, 20) });
            Tough(Crowd(f, 60, 30));
            Use(f, 1);
            Use(f, 1);
            Run(f, .5);
            Assert.AreEqual((2, 0), (f.Scarf.Size, f.Dragged));
            Use(f, 3);
            Assert.AreEqual(3, f.Scarf.Size, "never more than three");
            // His round block is the great thread all the same.
            Use(f, 4);
            Assert.AreEqual((20, 3), (f.Thread.On.Count, f.Scarf.Size));
        }

        [Test]
        public void WithTheThirdOneDownHeGoesTwice()
        {
            var f = Against(arm: 1, who: new[] { (RoadKits.Sprout, 20) });
            var s = Crowd(f, 60, 30);
            Tough(s);
            Who(f, Stone).Down = true;
            foreach (var u in s) u.X -= 300;
            Use(f, 2);
            f.Events.Clear();
            Use(f, 1, Bow);
            var acts = Told(f, .5).FindAll(e => e.Cue == RoadCue.Act && e.Who == Who(f, Bow).Id);
            CollectionAssert.AreEqual(new[] { 1, 2 }, acts.Select(e => e.Size));
        }

        [Test]
        public void WhomTheOtherOneStrikesLightsUpAsWell()
        {
            var f = Against(team: new[] { Fire, Bow, Llama }, arm: 1, who: new[] { (RoadKits.Sprout, 20), (RoadKits.Mossling, 1) });
            var s = Crowd(f, 60, 30);
            var big = Put(f, Big(f), 900);
            Tough(f.Foes);
            CollectionAssert.AreEqual(new[] { big.Id }, f.Aim(Lay(f, Bow, 1)));
            Use(f, 1);
            var both = f.Aim(Lay(f, Bow, 1));
            Assert.Greater(both.Count, 1);
            CollectionAssert.Contains(both, big.Id);
            Use(f, 1, Bow);
            Run(f, .6);
            CollectionAssert.AreEquivalent(both, f.Foes.Where(u => u.Hp < 1e6).Select(u => u.Id));
        }

        // --- His talents ---

        [Test]
        public void TightKnotLaysThemAllOnTheirNoses()
        {
            var f = Against(pick: 1, who: new[] { (RoadKits.Sprout, 12), (RoadKits.Mossling, 1) });
            Crowd(f, 60);
            Put(f, Big(f), 400);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            var on = f.Thread.On.ToList();
            Use(f, 1, Bow);
            Run(f, .45);
            var struck = on[0];
            Assert.IsTrue(on.Where(u => u != struck).All(u => u.Nose && u.Trip > 0));
            Run(f, 1.5);
            Assert.IsTrue(on.All(u => u.Trip == 0));
            // With the scarf a single block counts as two.
            f = Against(arm: 1, pick: 1, who: new[] { (RoadKits.Sprout, 12) });
            Use(f, 1);
            Assert.AreEqual(2, f.Scarf.Size);
        }

        [Test]
        public void TheyStayOnTheirNosesHoweverManyArrowsCome([Values(1, 2, 3)] int size)
        {
            var f = Against(pick: 1, who: new[] { (RoadKits.Sprout, 12), (RoadKits.Mossling, 1) });
            Crowd(f, 60);
            Put(f, Big(f), 400);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            var on = f.Thread.On.Where(u => u.Of.Small).ToList();
            Use(f, size, Bow);
            int most = 0;
            double lie = 0;
            Run(f, 2, () => { int n = on.Count(u => u.Nose && u.Trip > 0 && u.Air <= 0); most = Math.Max(most, n); if (n > 0) lie += Tick; });
            Assert.AreEqual(7, most);
            Assert.Greater(lie, .6);
        }

        [Test]
        public void DoubleThreadHoldsForTwoBlocks([Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, pick: 2, who: new[] { (RoadKits.Sprout, 30), (RoadKits.Mossling, 1) });
            Crowd(f, 60, 30);
            Put(f, Big(f), 900);
            Tough(f.Foes);
            Use(f, 2);
            Run(f, .7);
            for (int n = 0; n < 3; n++)
            {
                if (n < 2) Assert.IsTrue(arm == 0 ? f.Thread != null : f.Scarf != null, "block " + n);
                Use(f, 1, Bow);
                Run(f, .6);
            }
            Assert.AreEqual(2, arm == 0 ? f.Passed : f.Dragged);
            Assert.IsTrue(f.Thread == null && f.Scarf == null);
            // A single block holds for one, as ever.
            f = Against(arm: arm, pick: 2, who: new[] { (RoadKits.Sprout, 30) });
            Use(f, 1);
            Assert.AreEqual(1, arm == 0 ? f.Thread.Holds : f.Scarf.Holds);
        }

        [Test]
        public void TiedHandsStrikeNobody([Values(0, 1)] int arm, [Values(1, 2)] int size)
        {
            var f = Against(arm: arm, fork: 1, who: new[] { (RoadKits.Mossling, 1), (RoadKits.Sprout, 3) });
            Crowd(f, 60);
            var big = Put(f, Big(f), 200);
            Tough(f.Foes);
            Rears(f, big, 1);
            Use(f, size);
            Assert.AreEqual(size == 1, f.Closing == null || !big.Big);
            Assert.AreEqual(size == 1 ? 1 : 0, f.Broken);
            Assert.AreEqual(size == 1, big.Bound > 0);
            Run(f, 2.5);
            Assert.AreEqual(size == 1 ? 0 : 1, f.Smashes);
            Assert.AreEqual(0, big.Bound);
        }

        [Test]
        public void AGiantsHandsAreTooBig()
        {
            var f = Against(fork: 1, who: new[] { (RoadKits.Thornheart, 1) });
            var big = Put(f, Big(f), 200);
            Rears(f, big, 1);
            Use(f, 1);
            Assert.IsTrue(big.Big && f.Broken == 0 && big.Bound == 0);
        }

        [Test]
        public void WhoeverHasTheHatOverItsEyesBitesIntoTheAir([Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, fork: 2, who: new[] { (RoadKits.Sprout, 6) });
            f.Safe = false;
            var s = Small(f);
            for (int i = 0; i < s.Count; i++) { Put(f, s[i], 30); s[i].Fast = 1; s[i].Cool = 0; }
            Tough(s);
            Use(f, 2);
            Assert.IsTrue(s.All(u => u.Blind > 0));
            var front = f.Front;
            double was = front.Hp;
            var all = Told(f, RoadFight.Blinds(2) - .2);
            Assert.IsTrue(all.Any(e => e.Cue == RoadCue.Blow && s.Any(u => u.Id == e.Who)), "they do bite");
            Assert.AreEqual(was, front.Hp);
            Run(f, 3);
            Assert.Less(front.Hp, was);
        }

        // --- What else there is to it ---

        [Test]
        public void HisThreadIsWhatTheBoardSaysOfHim()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 20), (RoadKits.Mossling, 1) });
            Crowd(f, 60);
            Put(f, Big(f), 300);
            Tough(f.Foes);
            Use(f, 1);
            Run(f, .7);
            var (his, hers) = (He(f).Dealt, Who(f, Bow).Dealt);
            Use(f, 1, Bow);
            Run(f, .6);
            Assert.AreEqual(Arrow(f), Who(f, Bow).Dealt - hers, 1e-6, "his arrow");
            Assert.AreEqual(7 * Arrow(f), He(f).Dealt - his, 1e-6, "and what the thread made of it");
        }

        /// <summary>Whom the hare flattens with a block of his own is felt by all; when another one's blocks have woken him it is felt by nobody else.</summary>
        [Test]
        public void TheHareWhoWasWokenPullsAtNothing()
        {
            var f = Against(team: new[] { Hare, Bow, Llama }, who: new[] { (RoadKits.Sprout, 12) });
            var s = Crowd(f, 60);
            Tough(s);
            Use(f, 4);
            Use(f, 1, Hare);
            Run(f, 1.4);
            Assert.AreEqual(1, f.Passed);
            Use(f, 2, Bow);
            Run(f, 1.6);
            Assert.AreEqual(1, f.Chased, "he has come");
            Assert.AreEqual(2, f.Passed, "his own and Ranger's");
        }

        [Test]
        public void HeSpitsAndNothingElse()
        {
            var f = Against(who: new[] { (RoadKits.Sprout, 6) });
            var s = Crowd(f, 60);
            Tough(s);
            bool spat = false;
            He(f).Cool = 0;
            for (int i = 0; i < 300; i++) { foreach (var h in f.Heroes) if (h.Kind != Llama) h.Cool = 9; f.Step(Tick); spat |= f.Shots.Any(o => o.Look == RoadLook.Spit); }
            Assert.IsTrue(spat);
            Assert.AreEqual(1, s.Count(u => u.Hp < 1e6));
            Assert.IsNull(f.Thread);
        }

        [Test]
        public void AfterTheFightNothingOfItIsLeft()
        {
            var f = Against(arm: 1, who: new[] { (RoadKits.Sprout, 6) });
            var s = Crowd(f, 60);
            Use(f, 1);
            Use(f, 4);
            foreach (var u in s) u.Hp = 1;
            for (int i = 0; i < 600 && !f.Won; i++) f.Step(Tick);
            Assert.IsTrue(f.Won && f.Thread == null && f.Scarf == null && He(f).Shorn == 0);
            Assert.IsTrue(f.Foes.All(u => u.Tied == null));
        }

        /// <summary>Whoever goes with him, whatever he holds: a fight goes on to its end, and the thread and those who hang on it are always of one mind.</summary>
        [Test]
        public void WithAnybodyInAnyFightTheThreadIsInOrder([Values(0, 1)] int arm, [Values(1, 2)] int card)
        {
            var others = RoadKits.All.Where(k => k.Kind != Llama).ToArray();
            for (int n = 0; n < others.Length; n++)
            {
                var team = new[] { others[n], others[(n * 4 + 1 + card) % others.Length == n ? (n + 1) % others.Length : (n * 4 + 1 + card) % others.Length], RoadKits.Llama };
                int fight = (n * 3 + arm * 5 + card) % 11;
                var f = new RoadFight(team, fight == 10 ? RoadKits.Beyond[0] : RoadClimbs.Stop(fight, n % 3), 7 + n, Each(9), Each(n % 2 == 0 ? 0 : 1), picks: Each(card), forks: Each(3 - card)) { Safe = true };
                He(f).Arm = arm;
                var dice = new Random(n);
                string who = string.Join(" ", team.Select(k => k.Kind)) + " in " + fight;
                for (int i = 0; i < 40 * 60 && !f.Won; i++)
                {
                    if (i % 24 == 0 && f.Row.Count > 0) f.Play(f.Row[dice.Next(f.Row.Count)].Id);
                    if (i % 60 == 0 && f.Row.Count > 0) f.Aim(f.Row[dice.Next(f.Row.Count)].Id);
                    f.Step(Tick);
                    f.Events.Clear();
                    var t = f.Thread;
                    int tied = f.Foes.Count(u => u.Tied != null);
                    if (t == null) { Assert.AreEqual(0, tied, who); continue; }
                    Assert.IsTrue(f.Foes.All(u => u.Tied == null || u.Tied == t && t.On.Contains(u)), who);
                    Assert.AreEqual(t.On.Count, t.On.Distinct().Count(), who);
                    if (t.Great <= 0) Assert.LessOrEqual(t.On.Count, t.Hats, who);
                    Assert.IsTrue(f.Foes.All(u => !double.IsNaN(u.X) && !double.IsNaN(u.Hp)), who);
                }
                Assert.Greater(f.Fell, 10, who);
            }
        }
    }
}
