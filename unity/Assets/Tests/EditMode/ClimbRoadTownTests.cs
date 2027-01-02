using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The town between the fights and what it sends out on the road (2026-12-24): the ones he takes in (Ram, Thorn, Frost), the other
    /// weapon each of them has, who goes, and what of it is kept.</summary>
    public class ClimbRoadTownTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11, Mosquito = 12, Llama = 13;
        const double Tick = 1 / 60.0;

        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) f.Step(Tick); }

        static int[] Of(params (int kind, int value)[] some)
        {
            var r = new int[RoadKits.Kinds];
            foreach (var (kind, value) in some) r[kind] = value;
            return r;
        }

        static double Line(RoadFight f) => f.Front.X + f.Front.Wide;
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);

        /// <summary>These three against these alone, the heroes' own blows held back: what a block does is all that happens.</summary>
        static RoadFight Against(int[] team, int[] arms, int[] steps, params (int kind, int many)[] who)
        {
            var f = new RoadFight(System.Array.ConvertAll(team, RoadKits.Of), new RoadStop { Waves = new[] { who } }, 3, steps, arms);
            foreach (var h in f.Heroes) h.Cool = 999;
            Run(f, .3);
            Assert.AreEqual(who.Sum(w => w.many), f.Foes.Count, "they have come");
            return f;
        }

        static int Use(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == RoadFight.Round });
            foreach (var h in f.Heroes) h.Cool = 999;
            return f.Play(id);
        }

        /// <summary>A big one alone draws back before them; so many seconds are left. The very first blow, a lesson of its own, has been.</summary>
        static RoadUnit Ringed(RoadFight f, double left)
        {
            var big = f.Foes[0];
            big.X = Line(f) + big.Wide + 40;
            for (int i = 0; i < 1200 && f.Smashes == 0; i++) f.Step(Tick);
            foreach (var h in f.Heroes) h.Hp = h.MaxHp;
            big.Hp = big.MaxHp;
            for (int i = 0; i < 1800 && !(big.Big && !big.Struck && big.Wind * (1 - big.Gather) <= left); i++) f.Step(Tick);
            Assert.AreSame(big, f.Closing, "his ring closes");
            f.Events.Clear();
            foreach (var h in f.Heroes) h.Hp = h.MaxHp;
            return big;
        }

        // --- Who goes ---

        [Test]
        public void AnyThreeWalkInTheirOrderAndOneOfThemLeads()
        {
            var all = RoadKits.All;
            for (int a = 0; a < all.Length; a++)
                for (int b = a + 1; b < all.Length; b++)
                    for (int c = b + 1; c < all.Length; c++)
                    {
                        var f = new RoadFight(new[] { all[c], all[a], all[b] }, seed: 5);
                        string who = string.Join(" ", f.Heroes.Select(h => h.Kind));
                        for (int i = 1; i < 3; i++) Assert.Less(f.Heroes[i - 1].Kit.Place, f.Heroes[i].Kit.Place, who);
                        for (int i = 0; i < 3; i++) Assert.AreEqual(i, f.Heroes[i].Seat);
                        Assert.IsTrue(f.Heroes.All(h => h.Kit.Leads <= f.Heroes[f.Leader].Kit.Leads), who);
                        // Whoever goes: somebody has an answer to a heavy blow. Only Fire and Thorn have none.
                        Assert.IsTrue(f.Heroes.Any(h => h.Kind != Fire && h.Kind != Thorn), who);
                        Assert.AreEqual(7, f.Row.Count);
                    }
            Assert.AreEqual(1, new RoadFight(seed: 5).Leader, "the first three: Fire, as before");
            Assert.AreEqual(all.Length, all.Select(k => k.Place).Distinct().Count());
            Assert.AreEqual(all.Length, all.Select(k => k.Leads).Distinct().Count());
        }

        [Test]
        public void EveryThreeCanFinishAFight()
        {
            foreach (var team in new[] { new[] { Ram, Fire, Bow }, new[] { Stone, Thorn, Bow }, new[] { Frost, Fire, Thorn }, new[] { Ram, Frost, Thorn } })
            {
                var f = new RoadFight(System.Array.ConvertAll(team, RoadKits.Of), RoadKits.Road[4], 7, Enumerable.Repeat(12, RoadKits.Kinds).ToArray(), Enumerable.Repeat(1, RoadKits.Kinds).ToArray()) { Safe = true };
                for (int n = 0; n < 240 * 60 && !f.Won; n++)
                {
                    f.Step(Tick);
                    if (n % 30 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
                    f.Events.Clear();
                }
                Assert.IsTrue(f.Won, string.Join(" ", team));
            }
        }

        [Test]
        public void WhatIsShownIsHit()
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Thorn, 0), (Frost, 0), (Ram, 1), (Thorn, 1), (Frost, 1), (Stone, 1), (Bow, 1), (Fire, 1) })
                for (int size = 1; size <= 3; size++)
                {
                    var team = kind == Ram ? new[] { Stone, Ram, Fire } : kind == Thorn || kind == Frost ? new[] { Stone, kind, Bow } : new[] { Stone, Fire, Bow };
                    var f = Against(team, Of((kind, arm)), null, (RoadKits.Bandit, 9));
                    f.Safe = true;
                    foreach (var e in f.Foes) e.Hp = e.MaxHp = 9000;
                    Run(f, 1.6);
                    f.Row.Clear();
                    for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = 9000 + i, Seat = Who(f, kind).Seat });
                    var shown = f.Aim(9000);
                    f.Events.Clear();
                    f.Play(9000);
                    Run(f, .7);
                    var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == Who(f, kind).Seat && e.Size > 0).Select(e => e.Who).Distinct().ToList();
                    CollectionAssert.IsSubsetOf(shown, hit, $"mask {kind}, {size} joined");
                    if (size == 3) Assert.IsNotEmpty(shown, "mask " + kind);
                }
        }

        [Test]
        public void NoBlockGoesIntoTheEmptyRoadWhileSomebodyComes([Values(90, 420, 760)] int far)
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Thorn, 0), (Frost, 0), (Ram, 1), (Thorn, 1), (Frost, 1), (Stone, 1), (Bow, 1) })
            {
                var f = Against(kind == Ram || kind == Thorn || kind == Frost ? new[] { kind, Fire, Bow } : new[] { Stone, Fire, Bow }, Of((kind, arm)), null, (RoadKits.Bandit, 1));
                f.Safe = true;
                f.Foes[0].Hp = f.Foes[0].MaxHp = 9000;
                f.Foes[0].Might = 0;
                f.Foes[0].X = Line(f) + far;
                Use(f, kind, 1);
                Run(f, .5);
                Assert.IsTrue(f.Events.Exists(e => e.Cue == RoadCue.Hurt && e.By == Who(f, kind).Seat && e.Size > 0), $"mask {kind}, {far} px away");
            }
        }

        [Test]
        public void TwoAndThreeAreTheSameSkillBigger()
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Thorn, 0), (Frost, 0), (Ram, 1), (Thorn, 1), (Frost, 1), (Stone, 1), (Bow, 1), (Fire, 1) })
            {
                double before = 0;
                for (int size = 1; size <= 3; size++)
                {
                    var f = Against(new[] { kind == Ram ? Ram : Stone, kind == Stone || kind == Ram || kind == Fire ? Fire : kind, Bow }.Distinct().Count() == 3
                        ? new[] { kind == Ram ? Ram : Stone, kind == Stone || kind == Ram || kind == Fire ? Fire : kind, Bow } : new[] { Stone, Fire, Bow }, Of((kind, arm)), null, (RoadKits.Bandit, 10));
                    f.Safe = true;
                    foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; e.Might = 0; }
                    for (int i = 0; i < 10; i++) f.Foes[i].X = Line(f) + 90 + 45 * i;
                    Use(f, kind, size);
                    Run(f, 5);
                    double dealt = Who(f, kind).Dealt;
                    Assert.Greater(dealt, before * 1.6, $"mask {kind}, {size} joined");
                    before = dealt;
                }
            }
        }

        // --- Ram ---

        [Test]
        public void RamStormsThroughThemAndIsBackInHisPlace()
        {
            var f = Against(new[] { Ram, Fire, Bow }, null, null, (RoadKits.Sprout, 8), (RoadKits.Bandit, 1));
            f.Safe = true;
            for (int i = 0; i < 8; i++) f.Foes[i].X = Line(f) + 80 + 60 * i;
            // Somebody stays, or they would run on.
            f.Foes[8].X = Line(f) + 90;
            f.Foes[8].Hp = f.Foes[8].MaxHp = 9000;
            var ram = Who(f, Ram);
            double x = ram.X, far = 0;
            Use(f, Ram, 2);
            for (int i = 0; i < 90; i++) { f.Step(Tick); far = System.Math.Max(far, ram.Out); }
            Assert.That(far, Is.InRange(400, 500), "he was out on the road");
            Assert.AreEqual(0, ram.Out);
            Assert.AreEqual(x, ram.X, 90, "his place among them did not change");
            Assert.GreaterOrEqual(f.Foes.Count(e => e.Down), 7);
        }

        [Test]
        public void PressedAgainOutThereRamGoesOnFromWhereHeIs()
        {
            var f = Against(new[] { Ram, Fire, Bow }, null, null, (RoadKits.Bandit, 4));
            f.Safe = true;
            var ram = Who(f, Ram);
            Use(f, Ram, 1);
            Run(f, .15);
            double was = ram.Out;
            Assert.Greater(was, 150);
            Use(f, Ram, 1);
            f.Step(Tick);
            Assert.GreaterOrEqual(ram.Out, was, "he does not jump back first");
            double far = 0;
            for (int i = 0; i < 60; i++) { f.Step(Tick); far = System.Math.Max(far, ram.Out); }
            Assert.Greater(far, 330);
        }

        [Test]
        public void PressedTwiceRamStrikesWithBothOfThem([Values(0, .1)] double apart)
        {
            var f = Against(new[] { Ram, Fire, Bow }, null, null, (RoadKits.Bandit, 9));
            f.Safe = true;
            foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; e.Might = 0; }
            for (int i = 0; i < 9; i++) f.Foes[i].X = Line(f) + 80 + 80 * i;
            var ram = Who(f, Ram);
            Use(f, Ram, 3);
            if (apart > 0) Run(f, apart);
            Use(f, Ram, 1);
            double far = 0;
            for (int i = 0; i < 60; i++) { f.Step(Tick); far = System.Math.Max(far, ram.Out); }
            Assert.Greater(far, 700, "he still goes as far as the three would have gone");
            double three = RoadFight.Does(Ram, 3, ram.Might), one = RoadFight.Does(Ram, 1, ram.Might);
            var blows = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == ram.Seat && e.Size > 0).ToList();
            Assert.AreEqual(9, blows.Count(e => System.Math.Abs(e.Amount - three) < .01), "the three strikes everybody once");
            Assert.That(blows.Count(e => System.Math.Abs(e.Amount - one) < .01), Is.InRange(2, 7), "and the one whom it reaches");
            // A giant's ring too: the block after it takes nothing away from the three that breaks it.
            f = Against(new[] { Ram, Fire, Thorn }, null, null, (RoadKits.Thornheart, 1));
            Ringed(f, 1);
            Use(f, Ram, 3);
            if (apart > 0) Run(f, apart * .3);
            Use(f, Ram, 1);
            Run(f, .7);
            Assert.AreEqual(1, f.Broken);
        }

        [Test]
        public void WhereverRamFallsHeLiesInHisPlace()
        {
            var f = Against(new[] { Ram, Fire, Bow }, null, null, (RoadKits.Bandit, 3));
            var ram = Who(f, Ram);
            Use(f, Ram, 3);
            Run(f, .3);
            Assert.Greater(ram.Out, 200);
            ram.Down = true;
            Run(f, .6);
            Assert.AreEqual(0, ram.Out);
        }

        /// <summary>Whoever presses while the ring is still open is in time: the blow waits for what is on its way to it, and for nothing else.</summary>
        [Test]
        public void WhatIsOnItsWayWhenTheRingShutsStillBreaksIt()
        {
            foreach (var (kind, arm, pick) in new[] { (Bow, 0, 0), (Bow, 0, 2), (Bow, 1, 0), (Ram, 0, 0) })
                foreach (int size in new[] { 1, 2, 3 })
                    foreach (bool giant in new[] { false, true })
                    {
                        string who = $"mask {kind}, weapon {arm}, skill {pick}, {size} joined, {(giant ? "a giant" : "a big one")}";
                        var f = Against(new[] { kind, Fire, Thorn }, Of((kind, arm)), null, (giant ? RoadKits.Thornheart : RoadKits.Mossling, 1));
                        Who(f, kind).Pick = pick;
                        Ringed(f, .03);
                        Use(f, kind, size);
                        bool enough = !giant || size == 3;
                        Run(f, .1);
                        if (!enough) Assert.AreEqual(2, f.Smashes, who + ": it falls at once");
                        Run(f, .7);
                        Assert.AreEqual(enough ? 1 : 0, f.Broken, who);
                        Assert.AreEqual(enough ? 1 : 2, f.Smashes, who);
                    }
            // A bolt that is spent before it gets to him: nothing to wait for.
            var g = Against(new[] { Stone, Fire, Bow }, Of((Bow, 1)), null, (RoadKits.Mossling, 1), (RoadKits.Bandit, 5));
            Ringed(g, .03);
            for (int i = 1; i < 6; i++) { g.Foes[i].Hp = g.Foes[i].MaxHp = 9000; g.Foes[i].X = Line(g) + 30 + 5 * i; }
            Use(g, Bow, 1);
            Run(g, .1);
            Assert.AreEqual(2, g.Smashes);
        }

        /// <summary>A blow that waits for an arrow is held before it comes down, or where it was if it came down already: nobody is seen to strike for nothing.</summary>
        [Test]
        public void ABlowThatWaitsIsHeldBeforeItComesDown([Values(.11, .03)] double left)
        {
            var f = Against(new[] { Bow, Fire, Thorn }, null, null, (RoadKits.Mossling, 1));
            var big = Ringed(f, left);
            double before = big.Gather, most = System.Math.Max(before, RoadFight.Lunge);
            Use(f, Bow, 1);
            int held = 0;
            for (int i = 0; i < 120 && f.Broken == 0; i++)
            {
                double was = big.Gather;
                f.Step(Tick);
                if (f.Broken > 0) break;
                Assert.LessOrEqual(big.Gather, most + 1e-6 + (held == 0 ? Tick / big.Wind : 0), "it comes down no further");
                Assert.GreaterOrEqual(big.Gather, was - 1e-6, "and never goes back up");
                if (System.Math.Abs(big.Gather - was) < 1e-9) held++;
            }
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Smashes, "that blow never fell");
            Assert.Greater(held, 0, "it did wait");
        }

        /// <summary>Two fingers at once, two arrows that land together: one ring is broken once.</summary>
        [Test]
        public void TwoArrowsThatLandTogetherBreakOneRingOnce()
        {
            var f = Against(new[] { Bow, Fire, Thorn }, null, null, (RoadKits.Mossling, 1));
            Ringed(f, 1);
            f.Row.Clear();
            // Something else lies between the two, they are no pair.
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9000 + i, Seat = Who(f, i == 1 ? Fire : Bow).Seat });
            Assert.AreEqual(1, f.Play(9000));
            Assert.AreEqual(1, f.Play(9002));
            Run(f, 1);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(1, f.Stops[Bow]);
        }

        [Test]
        public void RamAndFrostBreakARingLikeAnArrow()
        {
            foreach (int kind in new[] { Ram, Frost })
            {
                var f = Against(new[] { kind, Fire, Thorn }, null, null, (RoadKits.Mossling, 1));
                var big = Ringed(f, .8);
                Use(f, kind, 1);
                Run(f, 1);
                Assert.AreEqual(1, f.Broken, "mask " + kind);
                Assert.AreEqual(1, f.Smashes, "that blow never fell");
                Assert.AreEqual(1, f.Stops[kind]);
                foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01, "hero " + h.Seat);
                Assert.IsFalse(big.Down);
                for (int size = 1; size <= 3; size++)
                {
                    f = Against(new[] { kind, Fire, Thorn }, null, null, (RoadKits.Thornheart, 1));
                    Ringed(f, 1);
                    Use(f, kind, size);
                    Run(f, .7);
                    Assert.AreEqual(size == 3 ? 1 : 0, f.Broken, $"a giant's, mask {kind}, {size} joined");
                }
            }
        }

        [Test]
        public void WithoutStoneSomebodyElsesBlockComesWhenARingCloses()
        {
            foreach (int kind in new[] { Ram, Frost, Bow })
            {
                var f = Against(new[] { kind, Fire, Thorn }, null, null, (RoadKits.Mossling, 1));
                f.Safe = true;
                for (int i = 0; i < 1200 && f.Closing == null; i++)
                {
                    f.Row.Clear();
                    f.Row.Add(new RoadBlock { Id = 9000, Seat = Who(f, Fire).Seat });
                    f.Step(Tick);
                }
                Run(f, .3);
                Assert.IsTrue(f.Row.Exists(b => f.Heroes[b.Seat].Kind == kind), "mask " + kind);
            }
        }

        [Test]
        public void HisStampedeTakesTheWholeRoad()
        {
            var f = Against(new[] { Ram, Fire, Bow }, null, Of((Ram, 1)), (RoadKits.Bandit, 6));
            f.Safe = true;
            foreach (var e in f.Foes) e.Hp = e.MaxHp = 9000;
            for (int i = 0; i < 6; i++) f.Foes[i].X = Line(f) + 100 + 170 * i;
            var ram = Who(f, Ram);
            Use(f, Ram, RoadFight.Round);
            double least = 0;
            for (int i = 0; i < 120; i++) { f.Step(Tick); least = System.Math.Min(least, ram.Out); }
            Assert.AreEqual(6, f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == ram.Seat && e.Size == RoadFight.Round).Select(e => e.Who).Distinct().Count());
            Assert.Less(least, -500, "in again from behind them");
            Assert.AreEqual(0, ram.Out);
        }

        // --- Thorn ---

        [Test]
        public void ThornPricksWhoStandsNearAndHealsAllThree()
        {
            double before = 0;
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(new[] { Stone, Fire, Thorn }, null, null, (RoadKits.Bandit, 3));
                f.Safe = true;
                foreach (var h in f.Heroes) h.Hp = 1;
                foreach (var e in f.Foes) { e.Might = 0; e.X = Line(f) + 100; }
                Use(f, Thorn, size);
                double got = f.Heroes[0].Hp - 1;
                Assert.Greater(got, before);
                foreach (var h in f.Heroes) Assert.AreEqual(System.Math.Min(h.MaxHp, got + 1), h.Hp, .01, "each the same, hero " + h.Seat);
                Assert.AreEqual(RoadFight.Heals(size, Who(f, Thorn).Might), got, .01);
                Assert.AreEqual(3, f.Events.Count(e => e.Cue == RoadCue.Healed));
                Assert.IsTrue(f.Foes.All(e => e.Hp < e.MaxHp), "and it pricks");
                before = got;
            }
        }

        [Test]
        public void NobodyIsHealedOverWhole()
        {
            var f = Against(new[] { Stone, Fire, Thorn }, null, null, (RoadKits.Bandit, 3));
            f.Safe = true;
            Use(f, Thorn, 3);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01);
            Assert.AreEqual(0, f.Events.Count(e => e.Cue == RoadCue.Healed), "nothing to say about it");
        }

        [Test]
        public void ThornsRoundBlockBringsAFallenOneBack()
        {
            foreach (int who in new[] { 0, 1 })
            {
                var f = Against(new[] { Stone, Fire, Thorn }, null, Of((Thorn, 1)), (RoadKits.Bandit, 4));
                var gone = f.Heroes[who];
                gone.Hp = 1;
                f.Safe = false;
                for (int i = 0; i < 1200 && !gone.Down; i++) { foreach (var h in f.Heroes) if (h != gone) h.Hp = h.MaxHp; if (who > 0) gone.Hp = 0; if (who > 0) { gone.Down = true; break; } f.Step(Tick); }
                Assert.IsTrue(gone.Down);
                Run(f, .5);
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 9e9;
                Use(f, Thorn, RoadFight.Round);
                Assert.IsFalse(gone.Down);
                Assert.AreEqual(gone.MaxHp / 2, gone.Hp, 1);
                Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Risen));
                Assert.AreSame(f.Heroes[0], f.Front);
                Run(f, .5);
                for (int i = 1; i < 3; i++) Assert.Greater(f.Heroes[i - 1].X, f.Heroes[i].X, "in their order again");
                f.Safe = true;
                bool came = false;
                for (int i = 0; i < 30 * 60 && !came; i++)
                {
                    foreach (var e in f.Foes) e.Hp = e.MaxHp = 9e9;
                    f.Step(Tick);
                    came = f.Row.Any(b => b.Seat == who);
                    if (i % 45 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
                }
                Assert.IsTrue(came, "his blocks come again");
            }
        }

        [Test]
        public void TheOneBehindMakesRoomForWhoGetsUpAgain()
        {
            var f = Against(new[] { Stone, Fire, Thorn }, null, Of((Thorn, 1)), (RoadKits.Thornheart, 1));
            f.Safe = true;
            f.Foes[0].Hp = f.Foes[0].MaxHp = 9e9;
            f.Foes[0].Might = f.Foes[0].Heavy = 0;
            Run(f, 6);
            var fire = Who(f, Fire);
            fire.Hp = 0;
            fire.Down = true;
            Run(f, 3);
            Use(f, Thorn, RoadFight.Round);
            Assert.IsFalse(fire.Down);
            Run(f, 1);
            Assert.GreaterOrEqual(fire.X - Who(f, Thorn).X, RoadFight.Gap * .55, "they do not stand in each other");
            Assert.GreaterOrEqual(Who(f, Stone).X - fire.X, RoadFight.Gap * .55);
        }

        // --- What the board after a fight counts beside the damage ---

        [Test]
        public void WhatThornGivesBackIsCounted([Values(1, 2, 3)] int size)
        {
            var f = Against(new[] { Stone, Fire, Thorn }, null, null, (RoadKits.Bandit, 3));
            f.Safe = true;
            foreach (var e in f.Foes) e.Might = 0;
            var thorn = Who(f, Thorn);
            Use(f, Thorn, size);
            Assert.AreEqual(0, thorn.Healed, "nobody had lost any");
            foreach (var h in f.Heroes) h.Hp = 1;
            Use(f, Thorn, size);
            Assert.AreEqual(f.Heroes.Sum(h => h.Hp - 1), thorn.Healed, .01);
            Assert.AreEqual(0, f.Heroes.Where(h => h != thorn).Sum(h => h.Healed));
        }

        [Test]
        public void WhoeverThornRaisesIsCountedWithTheHealthHeGetsUpWith()
        {
            var f = Against(new[] { Stone, Fire, Thorn }, null, Of((Thorn, 1)), (RoadKits.Bandit, 1));
            f.Safe = true;
            var fire = Who(f, Fire);
            fire.Hp = 0;
            fire.Down = true;
            Use(f, Thorn, RoadFight.Round);
            Assert.IsFalse(fire.Down);
            Assert.AreEqual(fire.Hp, Who(f, Thorn).Healed, .01);
        }

        [Test]
        public void WhatAWallHoldsIsCountedForWhoeverPutItUp()
        {
            var f = Against(new[] { Stone, Fire, Bow }, null, null, (RoadKits.Mossling, 1));
            var big = Ringed(f, .3);
            RoadUnit stone = Who(f, Stone);
            double had = stone.Blocked;
            Use(f, Stone, 3);
            for (int i = 0; i < 60 && f.Walled == 0; i++) f.Step(Tick);
            Assert.AreEqual(1, f.Walled);
            Assert.AreEqual(3 * big.Heavy, stone.Blocked - had, .01, "from each of the three");
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, .01);
        }

        /// <summary>What goes through a wall of one block is not held: the two together are the whole blow.</summary>
        [Test]
        public void WhatGoesThroughIsNotCounted([Values(1, 2, 3)] int size)
        {
            var f = Against(new[] { Stone, Fire, Bow }, null, null, (RoadKits.Thornheart, 1));
            var big = Ringed(f, .3);
            foreach (var h in f.Heroes) h.Hp = h.MaxHp = 9e6;
            double had = Who(f, Stone).Blocked;
            int fell = f.Smashes;
            Use(f, Stone, size);
            for (int i = 0; i < 60 && f.Smashes == fell; i++) f.Step(Tick);
            double lost = f.Heroes.Sum(h => h.MaxHp - h.Hp), held = Who(f, Stone).Blocked - had;
            Assert.AreEqual(3 * big.Heavy, lost + held, .01);
            Assert.AreEqual(size * big.Heavy, held, .01);
        }

        [Test]
        public void ARingThatIsBrokenCountsForWhoeverBrokeIt([Values(Bow, Ram, Frost, Hyena)] int kind)
        {
            var f = Against(new[] { kind, Fire, Thorn }, null, null, (RoadKits.Mossling, 1));
            var big = Ringed(f, .8);
            Use(f, kind, 1);
            Run(f, 1);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(3 * big.Heavy, Who(f, kind).Blocked, .01, "what it would have taken from the three");
            Assert.AreEqual(0, f.Heroes.Where(h => h.Kind != kind).Sum(h => h.Blocked));
        }

        // --- Frost ---

        [Test]
        public void WhoHasJustStruckHisHeavyBlowFreezesToo()
        {
            var f = Against(new[] { Stone, Frost, Bow }, null, null, (RoadKits.Mossling, 1));
            f.Safe = true;
            var big = Ringed(f, .3);
            for (int i = 0; i < 60 && !big.Struck; i++) f.Step(Tick);
            f.Step(Tick);
            Assert.IsTrue(big.Struck && big.Big, "his blow has just fallen");
            Use(f, Frost, 2);
            Assert.Greater(big.Ice, 1);
            Assert.IsFalse(big.Big);
            Run(f, 4);
            Assert.IsTrue(big.Big || big.HeavyIn > 0 || big.Walking, "and later he goes on as before");
        }

        [Test]
        public void WhoStandsFrozenDoesNothingAndTakesTwice()
        {
            var f = Against(new[] { Stone, Frost, Bow }, null, null, (RoadKits.Bandit, 3));
            foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; e.X = Line(f) + 90; }
            Use(f, Frost, 1);
            Assert.IsTrue(f.Foes.All(e => e.Ice > 0));
            Assert.AreEqual(3, f.Events.Count(e => e.Cue == RoadCue.Frozen));
            double hp = f.Heroes[0].Hp, x = f.Foes[0].X;
            f.Events.Clear();
            Use(f, Bow, 1);
            Run(f, .7);
            Assert.AreEqual(hp, f.Heroes[0].Hp, .01, "nobody bites");
            Assert.AreEqual(x, f.Foes[0].X, .5, "nobody walks");
            var arrow = f.Events.First(e => e.Cue == RoadCue.Hurt && e.By == Who(f, Bow).Seat);
            Assert.AreEqual(RoadFight.Does(Bow, 1, Who(f, Bow).Might) * 2, arrow.Amount, .01);
            Run(f, 3);
            Assert.IsTrue(f.Foes.All(e => e.Ice <= 0));
            Assert.Less(f.Heroes[0].Hp, hp, "and then they are at it again");
        }

        [Test]
        public void AGiantShakesTheIceOffSooner()
        {
            var f = Against(new[] { Stone, Frost, Bow }, null, null, (RoadKits.Thornheart, 1), (RoadKits.Bandit, 1));
            f.Safe = true;
            foreach (var e in f.Foes) e.X = Line(f) + e.Wide + 60;
            Use(f, Frost, 3);
            Assert.Greater(f.Foes[0].Ice, .5);
            Assert.Less(f.Foes[0].Ice, f.Foes[1].Ice * .5);
        }

        // --- The other weapons ---

        [Test]
        public void TheThunderHammerStrikesTheNearestAndThrowsNobodyBack()
        {
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(new[] { Stone, Fire, Bow }, Of((Stone, 1)), null, (RoadKits.Bandit, 14));
                f.Safe = true;
                foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; e.Might = 0; }
                for (int i = 0; i < 14; i++) f.Foes[i].X = Line(f) + 80 + 30 * i;
                double x = f.Foes[0].X;
                f.Events.Clear();
                Use(f, Stone, size);
                CollectionAssert.AreEqual(f.Foes.Take(size == 1 ? 3 : size == 2 ? 6 : 12).Select(e => e.Id), f.Events.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who), size + " joined");
                Assert.Greater(f.Wall, 0, "and the wall stands");
                Run(f, .3);
                Assert.LessOrEqual(f.Foes[0].X, x + 1);
            }
        }

        [Test]
        public void HeldInTheRightMomentAHeavyBlowGoesIntoAllOfThemAsLightning()
        {
            foreach (bool late in new[] { true, false })
            {
                var f = Against(new[] { Stone, Fire, Bow }, Of((Stone, 1)), null, (RoadKits.Mossling, 1), (RoadKits.Bandit, 4));
                f.Safe = true;
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 9000;
                var big = Ringed(f, late ? .3 : 1.1);
                f.Safe = false;
                Use(f, Stone, 1);
                f.Events.Clear();
                Run(f, late ? .4 : 1.2);
                Assert.AreEqual(1, f.Walled);
                Assert.AreEqual(0, f.Sent, "nobody flies back");
                Assert.AreEqual(late ? 1 : 0, f.Events.Count(e => e.Cue == RoadCue.Thunder));
                Assert.AreEqual(late ? 5 : 0, f.Events.Count(e => e.Cue == RoadCue.Hurt && e.Size == 3 && e.By == 0));
                Assert.IsFalse(big.Down);
            }
        }

        [Test]
        public void HisRoundBlockIsTheSameWithBothWeapons()
        {
            foreach (int kind in new[] { Stone, Fire, Bow }) Assert.AreEqual(RoadFight.Does(kind, RoadFight.Round, 10), RoadFight.Does(kind, RoadFight.Round, 10, 1));
            var f = Against(new[] { Stone, Fire, Bow }, Of((Stone, 1)), Of((Stone, 1)), (RoadKits.Bandit, 3));
            f.Safe = true;
            Use(f, Stone, RoadFight.Round);
            Run(f, 2.5);
            Assert.Greater(f.Wall, 0);
        }

        [Test]
        public void EveryFlameOnTheRoadBurnsOneAndIsOut()
        {
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(new[] { Stone, Fire, Bow }, Of((Fire, 1)), null, (RoadKits.Sprout, 24));
                f.Safe = true;
                // Lit while they are still far: they run into them.
                for (int i = 0; i < 24; i++) f.Foes[i].X = Line(f) + 800 + 12 * i;
                Use(f, Fire, size);
                int flames = f.Waiting.Count;
                Assert.AreEqual(size == 1 ? 4 : size == 2 ? 9 : 20, flames);
                Assert.IsTrue(f.Waiting.All(w => w.X > Line(f) + 60));
                Run(f, .3);
                Assert.AreEqual(0, f.Foes.Count(e => e.Down));
                Run(f, 5);
                Assert.AreEqual(flames, f.Foes.Count(e => e.Down) + f.Waiting.Count, "one each");
                Assert.GreaterOrEqual(f.Foes.Count(e => e.Down), flames - 4);
                Assert.AreEqual(0, f.Events.Count(e => e.Cue == RoadCue.Pop), "nobody bursts in it");
                Run(f, 3);
                Assert.AreEqual(0, f.Waiting.Count, "they do not wait for ever");
            }
        }

        [Test]
        public void ABigOneTreadsThemOutOneByOne()
        {
            var f = Against(new[] { Stone, Fire, Bow }, Of((Fire, 1)), null, (RoadKits.Mossling, 1));
            f.Safe = true;
            f.Foes[0].Hp = f.Foes[0].MaxHp = 9000;
            f.Foes[0].X = Line(f) + 150;
            f.Foes[0].HeavyIn = 99;
            Use(f, Fire, 3);
            Run(f, 1);
            Assert.That(f.Waiting.Count, Is.InRange(14, 18), "not all at once");
            Assert.That(9000 - f.Foes[0].Hp, Is.InRange(20, 80));
        }

        [Test]
        public void NewFlamesStandWhereTheOldOnesAreBurntOut()
        {
            var f = Against(new[] { Stone, Fire, Bow }, Of((Fire, 1)), null, (RoadKits.Mossling, 1));
            f.Safe = true;
            var big = f.Foes[0];
            big.Hp = big.MaxHp = 9000;
            big.HeavyIn = 99;
            big.way = 1;
            big.X = Line(f) + big.Wide + 20;
            Use(f, Fire, 2);
            Run(f, 1.6);
            Assert.That(f.Waiting.Count, Is.InRange(2, 6), "he has trodden out the ones under him");
            double hp = big.Hp;
            Use(f, Fire, 1);
            var at = f.Waiting.Select(w => w.X).OrderBy(x => x).ToList();
            for (int i = 1; i < at.Count; i++) Assert.Greater(at[i] - at[i - 1], 8, "none stands in another");
            Run(f, 1.2);
            Assert.Less(big.Hp, hp, "and the new ones burn him again");
        }

        [Test]
        public void NothingBurnsOnOnceItIsLost()
        {
            var f = Against(new[] { Stone, Fire, Bow }, Of((Fire, 1)), null, (RoadKits.Mossling, 1), (RoadKits.Sprout, 6));
            Use(f, Fire, 3);
            Assert.Greater(f.Waiting.Count, 0);
            foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
            f.Step(Tick);
            Assert.IsTrue(f.Lost);
            Assert.AreEqual(0, f.Waiting.Count);
        }

        [Test]
        public void ABoltReachesWhoeverIsLitAtTheEdgeOfThePicture()
        {
            var f = Against(new[] { Stone, Fire, Bow }, Of((Bow, 1)), null, (RoadKits.Mossling, 1), (RoadKits.Bandit, 1));
            f.Safe = true;
            foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; e.Might = 0; }
            f.Foes[1].X = Line(f) + f.Foes[1].Wide + 20;
            Run(f, .2);
            var far = f.Foes[0];
            far.X = Line(f) + far.Wide + RoadFight.View - 12;
            far.Ice = far.IceOf = 9;
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 7000 + i, Seat = Who(f, Bow).Seat });
            CollectionAssert.Contains(f.Aim(7000), far.Id);
            f.Events.Clear();
            f.Play(7000);
            Run(f, .8);
            Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Hurt && e.Who == far.Id));
        }

        [Test]
        public void ABoltGoesThroughTheNearestAndBreaksOnlyTheRingItReaches()
        {
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(new[] { Stone, Fire, Bow }, Of((Bow, 1)), null, (RoadKits.Bandit, 10));
                f.Safe = true;
                foreach (var e in f.Foes) e.Hp = e.MaxHp = 9000;
                for (int i = 0; i < 10; i++) f.Foes[i].X = Line(f) + 80 + 55 * i;
                f.Events.Clear();
                Use(f, Bow, size);
                Run(f, .8);
                var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == Who(f, Bow).Seat).Select(e => e.Who).ToList();
                CollectionAssert.AreEquivalent(f.Foes.Take(size == 1 ? 3 : size == 2 ? 7 : 10).Select(e => e.Id), hit, size + " joined");
            }
            foreach (int before in new[] { 2, 5 })
            {
                var f = Against(new[] { Stone, Fire, Bow }, Of((Bow, 1)), null, (RoadKits.Mossling, 1), (RoadKits.Bandit, 5));
                f.Safe = true;
                Ringed(f, .8);
                var bandits = f.Foes.Skip(1).ToList();
                for (int i = 0; i < 5; i++) { bandits[i].Hp = bandits[i].MaxHp = 9000; bandits[i].X = i < before ? Line(f) + 30 + 5 * i : f.Foes[0].X + 200 + 40 * i; }
                f.Row.Clear();
                Use(f, Bow, 1);
                Run(f, .5);
                Assert.AreEqual(before == 2 ? 1 : 0, f.Broken, before + " stand before him");
            }
        }

        // --- What is kept ---

        [Test]
        public void ANewOneJoinsAsStrongAsTheWeakestAndGoesInAnothersPlace()
        {
            var g = new RoadGains { Paper = 10, Home = 5000 };
            g.Steps[Stone] = 4; g.Steps[Fire] = 2; g.Steps[Bow] = 3;
            Assert.IsFalse(g.Owns(Ram));
            Assert.IsFalse(g.Swap(Ram, Stone), "he is not his yet");
            Assert.IsTrue(g.Take(Ram));
            Assert.AreEqual(10, g.Paper, "it costs nothing");
            Assert.AreEqual(2, g.StepsOf(Ram));
            Assert.IsFalse(g.Take(Ram), "only once");
            Assert.IsFalse(g.Take(Fire), "he was here from the first day on");
            Assert.IsFalse(g.Goes(Ram), "who stays at home for him is his to say");
            Assert.IsTrue(g.Swap(Ram, Stone));
            CollectionAssert.AreEquivalent(new[] { Ram, Fire, Bow }, g.Team);
            CollectionAssert.AreEqual(new[] { Ram, Fire, Bow }, g.Three().Select(k => k.Kind));
            Assert.IsTrue(g.Owns(Stone), "he waits in the town");
            Assert.IsFalse(g.Swap(Ram, Fire), "nobody goes twice");
            Assert.IsTrue(g.Swap(Stone, Fire));
            CollectionAssert.AreEqual(new[] { Stone, Ram, Bow }, g.Three().Select(k => k.Kind));
            Assert.AreEqual(4, g.StepsOf(Stone), "nothing he was given is lost");
            CollectionAssert.AreEqual(new[] { Fire, Frost, Thorn, Hyena, Hare, Mosquito, Llama }, g.Rest, "who stays has the place at home of the one who came");
        }

        [Test]
        public void AWeaponIsBoughtOnceAndChangedForNothing()
        {
            var g = new RoadGains();
            int price = RoadKits.Fire.ArmPrice;
            Assert.Greater(price, 0);
            Assert.IsFalse(g.Hold(Fire, 1), "not his yet");
            Assert.IsFalse(g.Buy(Fire), "there is no paper for it");
            g.Paper = 9999;
            Assert.IsFalse(g.Buy(Ram), "nobody is here to hold it");
            g.Paper = price;
            Assert.IsTrue(g.Buy(Fire));
            Assert.AreEqual(0, g.Paper);
            Assert.AreEqual(1, g.Holds[Fire], "he takes it at once");
            Assert.IsTrue(g.Hold(Fire, 0));
            Assert.IsTrue(g.Hold(Fire, 1));
            Assert.IsFalse(g.Hold(Fire, 1), "he holds it already");
            g.Paper = 9999;
            Assert.IsFalse(g.Buy(Fire), "only once");
            Assert.IsFalse(g.Sells(Fire));
            Assert.AreEqual(0, g.StepsOf(Fire), "a weapon is no level");
            foreach (var k in RoadKits.All) if (k.Arms > 1) Assert.AreEqual(price, k.ArmPrice, "they all cost the same");
        }

        [Test]
        public void TheShopSellsTheWeaponsOfThoseHeHas()
        {
            var g = new RoadGains { Home = 5000 };
            CollectionAssert.AreEqual(new[] { Stone, Fire, Bow }, g.Goods, "the three, as they walk");
            Assert.IsFalse(g.Sells(Ram));
            g.Take(Ram);
            CollectionAssert.AreEqual(new[] { Stone, Fire, Bow, Ram }, g.Goods, "whoever joins, his lies there too");
            g.Swap(Ram, Fire);
            CollectionAssert.AreEqual(new[] { Stone, Ram, Bow, Fire }, g.Goods, "those who go come first");
            // What is new there calls him once, and only when he can pay for it: a look without the paper does not count.
            Assert.IsFalse(g.Offers || g.Eye());
            g.Paper = 70;
            Assert.IsTrue(g.Offers);
            Assert.IsTrue(g.Eye());
            Assert.IsFalse(g.Offers || g.Eye(), "he has seen it");
            g.Take(Frost);
            Assert.IsTrue(g.Offers, "Frost's is new");
            g.Paper = 69;
            Assert.IsFalse(g.Offers);
        }

        [Test]
        public void TheShopOpensBehindTheThirdFight()
        {
            // Until then its stall and every second weapon are dark shapes nothing is said of; what lies there is the same all the time.
            var g = new RoadGains { Paper = 70 };
            for (int fights = 0; fights < 6; fights++)
            {
                g.Fights = fights;
                Assert.AreEqual(fights >= 3, g.Shops, fights + " fights");
                Assert.IsTrue(g.Sells(Stone));
            }
        }

        [Test]
        public void AFightSaysWhatFallsThere()
        {
            // What "Earlier fights" promises is what he finds: everybody felled, nobody's helper counted.
            for (int fight = 0; fight < RoadKits.Road.Length; fight++)
            {
                int pays = RoadKits.Pays(fight);
                Assert.Greater(pays, 0);
                if (fight > 0 && fight != 5) Assert.Greater(pays, RoadKits.Pays(fight - 1), "a later one pays more");
            }
            var f = new RoadFight(RoadKits.First, RoadKits.Road[0], 3) { Safe = true };
            for (int i = 0; i < 200 * 60 && !f.Won; i++)
            {
                foreach (var e in f.Foes) if (!e.Down && e.X < Line(f) + 500) e.Hp = System.Math.Min(e.Hp, 1);
                f.Step(Tick);
            }
            Assert.IsTrue(f.Won);
            Assert.AreEqual(RoadKits.Pays(0), f.Paper);
        }

        [Test]
        public void AFileFromBeforeTheTownBeginsWithTheFirstThree()
        {
            var g = new RoadGains { Paper = 38, Fights = 3, Won = 2, Has = null, Arms = null, Holds = new int[2], Team = null };
            g.Mend();
            CollectionAssert.AreEquivalent(new[] { Stone, Fire, Bow }, g.Team);
            foreach (int k in g.Team) Assert.IsTrue(g.Owns(k));
            Assert.AreEqual(38, g.Paper);
            Assert.AreEqual(-1, g.Fresh);
            Assert.AreEqual(1, g.Arms[Stone], "the smith had it ready for him, for nothing");
            Assert.AreEqual(2, g.Ware(Stone), "so it is not sold to him: his third one lies there");
            // What cannot be: twice the same, somebody who is not his, a mask without a body, a weapon he never bought.
            foreach (var wrong in new[] { new[] { 6, 6, 0 }, new[] { 6, 1, 8 }, new[] { 6, 1, 2 }, new[] { 6, 1 }, new[] { 6, 1, 99 } })
            {
                g.Team = wrong;
                g.Mend();
                CollectionAssert.AreEquivalent(new[] { Stone, Fire, Bow }, g.Team);
            }
            g.Holds[Fire] = 1;
            g.Has[2] = 1;
            g.Mend();
            Assert.AreEqual(0, g.Holds[Fire]);
            Assert.AreEqual(0, g.Has[2]);
            g.Has[Ram] = 1;
            g.Team = new[] { 0, 1, 8 };
            g.Mend();
            CollectionAssert.AreEqual(new[] { 0, 1, 8 }, g.Team, "what can be stays as it is");
            // Everybody has one place: with the three, or at home.
            foreach (var wrong in new[] { null, new int[2], new[] { 6, 6, 5 }, new[] { 8, 5, 3 }, new[] { 6, 5, 2 } })
            {
                g.Rest = wrong;
                g.Mend();
                CollectionAssert.AreEquivalent(RoadKits.All.Select(k => k.Kind), g.Team.Concat(g.Rest));
            }
            // A file from before the hyena: the three at home keep their places, and he stands behind them.
            g.Rest = new[] { 3, 6, 5 };
            g.Mend();
            CollectionAssert.AreEqual(new[] { 3, 6, 5, Hyena, Hare, Mosquito, Llama }, g.Rest);
            g.Rest = new[] { Hyena, 3, 6, 5 };
            g.Mend();
            CollectionAssert.AreEqual(new[] { Hyena, 3, 6, 5, Hare, Mosquito, Llama }, g.Rest);
        }

        [Test]
        public void WhoHasNotFoughtTwiceYetHasNoHammer()
        {
            var g = new RoadGains { Paper = 38, Fights = 1, Won = 1, Arms = null };
            g.Mend();
            Assert.AreEqual(0, g.Arms[Stone]);
            // And a file from the town with the tree is left alone: there it is in the shop.
            g = new RoadGains { Home = 60, Fights = 5 };
            g.Mend();
            Assert.AreEqual(0, g.Arms[Stone]);
            // Nor does a new game look like an old file when two fights have brought nothing.
            g = new RoadGains { Fights = 2 };
            g.Mend();
            Assert.AreEqual((0, 0), (g.Arms[Stone], g.Home));
        }

        // --- The tree ---

        [Test]
        public void ItBlossomsSevenTimesAndEachTimeOneJoinsHim([Values(0, 1, 2)] int first)
        {
            var g = new RoadGains();
            CollectionAssert.AreEqual(new[] { Ram, Frost, Thorn, Hyena, Hare, Mosquito, Llama }, g.Away);
            CollectionAssert.AreEqual(new[] { Ram, Frost, Thorn }, g.Offered);
            Assert.IsFalse(g.Take(Ram), "it is still shut");
            foreach (int ripe in new[] { 100, 310, 700, 1200, 2000, 3000, 4000 })
            {
                g.Home = ripe - 1;
                Assert.IsFalse(g.Open);
                Assert.AreEqual(1, g.Until);
                g.Home = ripe;
                Assert.IsTrue(g.Open);
                Assert.AreEqual((0, 1.0), (g.Until, g.Swells(g.Home)));
                // The hyena only once two others have joined: there are never more than three to choose from.
                Assert.LessOrEqual(g.Offered.Count, 3);
                Assert.AreEqual(g.Joined >= 2 && !g.Owns(Hyena), g.Offered.Contains(Hyena));
                if (g.Joined < 2) Assert.IsFalse(g.Take(Hyena), "not yet");
                // And the hare once three have.
                Assert.AreEqual(g.Joined >= 3 && !g.Owns(Hare), g.Offered.Contains(Hare));
                if (g.Joined < 3) Assert.IsFalse(g.Take(Hare), "not yet");
                // And the mosquito and the llama once four have.
                foreach (int late in new[] { Mosquito, Llama })
                {
                    Assert.AreEqual(g.Joined >= 4 && !g.Owns(late), g.Offered.Contains(late));
                    if (g.Joined < 4) Assert.IsFalse(g.Take(late), "not yet");
                }
                int who = g.Offered[first % g.Offered.Count];
                Assert.IsTrue(g.Take(who));
                Assert.IsTrue(g.Owns(who));
                CollectionAssert.DoesNotContain(g.Away, who);
                Assert.IsFalse(g.Open, "one blossom, one hero");
                Assert.AreEqual((0, ripe), (g.Paper, g.Home), "and nothing is paid");
            }
            CollectionAssert.IsEmpty(g.Away);
            Assert.AreEqual((0, 0.0), (g.Until, g.Swells(5000)));
            // In the end he can have everything, whomever he took first.
            g.Paper = 11 * 70;
            foreach (int kind in g.Goods) Assert.IsTrue(g.Buy(kind));
            CollectionAssert.AreEqual(new[] { Stone }, g.Goods, "he alone has a third one");
            Assert.IsTrue(g.Buy(Stone));
            CollectionAssert.IsEmpty(g.Goods);
            Assert.AreEqual(0, g.Paper);
            foreach (var k in RoadKits.All) Assert.IsTrue(g.Owns(k.Kind) && g.Arms[k.Kind] == k.Arms - 1, "kind " + k.Kind);
        }

        /// <summary>(2027-01-02: two could join, and the game said "New hero" before and after the first of them.)</summary>
        [Test]
        public void HowManyCanJoinNowIsCounted()
        {
            var g = new RoadGains { Home = 99 };
            Assert.AreEqual(0, g.Blooms);
            g.Home = 100;
            Assert.AreEqual(1, g.Blooms);
            g.Home = 699;
            Assert.AreEqual(2, g.Blooms);
            g.Home = 700;
            Assert.AreEqual(3, g.Blooms);
            Assert.IsTrue(g.Take(g.Offered[0]));
            Assert.AreEqual(2, g.Blooms, "one of them has come");
            g.Home = 100000;
            for (int left = 6; left > 0; left--)
            {
                Assert.AreEqual(left, g.Blooms);
                Assert.AreEqual(g.Blooms > 0, g.Open);
                Assert.IsTrue(g.Take(g.Offered[0]));
            }
            Assert.AreEqual((0, false), (g.Blooms, g.Open), "all of them are here");
        }

        [Test]
        public void TheTreeGrowsWithWhatComesHomeAndNeverShrinks()
        {
            Assert.AreEqual(0, RoadGains.Grown(0));
            Assert.AreEqual(1, RoadGains.Grown(700), "whole with the third one who joins: a tree he has already is never smaller");
            Assert.AreEqual(1, RoadGains.Grown(9999));
            Assert.Greater(RoadGains.Grown(RoadKits.Pays(0)), .1, "the first fight already shows");
            var g = new RoadGains();
            var fight = new RoadFight(g.Three(), RoadKits.Road[0], 3) { Paper = 40 };
            g.Bank(fight, 0);
            Assert.AreEqual((40, 40), (g.Paper, g.Home), "a lost one counts too");
            Assert.AreEqual(.4, g.Swells(g.Home), 1e-9);
            Assert.AreEqual(60, g.Until);
            Assert.IsTrue(g.Give(Fire));
            Assert.AreEqual((10, 40), (g.Paper, g.Home), "what he spends stays on the tree");
            // The next one swells from where the last one opened.
            g.Home = 205;
            g.Take(Ram);
            Assert.AreEqual(.5, g.Swells(g.Home), 1e-9);
        }

        /// <summary>Who stays at home goes about far back (the designer, 2027-01-02: "just show squad and what is important, those other heroes, could be jast roaming n stuff somehwere far
        /// away"): never near the three or before the tree, never behind the sign "Next hero", and never all of them in sight.</summary>
        [Test]
        public void WhoStaysAtHomeGoesAboutFarBack([Values(1, 2, 4, 6, 7)] int many, [Values(1, 2, 3)] int seed)
        {
            // (The sign hangs as long as somebody can come: with seven at home all of them are here.)
            bool sign = many < 7;
            var stroll = new RoadStroll(many, sign, new System.Random(seed));
            Assert.AreEqual(many, stroll.All.Count);
            var were = stroll.All.Select(o => o.At).ToArray();
            var gone = stroll.All.Select(o => o.Gone).ToArray();
            const float dt = 1 / 30f;
            double inSight = 0;
            int most = 0, frames = 0, heaps = 0;
            for (; frames < 30 * 240; frames++)
            {
                stroll.Step(dt);
                for (int i = 0; i < many; i++)
                {
                    var (o, was) = (stroll.All[i], were[i]);
                    Assert.That(o.At.y, Is.InRange(RoadStroll.Back, RoadStroll.Front), "between the houses and the stones round the tree");
                    Assert.Greater(o.At.x, sign ? RoadTownStage.Tree.x + 44 : RoadTownStage.Stand[0] + 140, "not behind the one in front, nor behind the sign");
                    Assert.Less(o.At.x, 1240);
                    float went = o.At.x - was.x;
                    Assert.Less(System.Math.Abs(went), 2, "he walks, he is never somewhere else at once");
                    if (System.Math.Abs(went) > .01f && !o.Stands) Assert.AreEqual(went > 0 ? 1 : -1, o.Way, "he looks where he goes");
                    were[i] = o.At;
                }
                var seen = stroll.All.Where(o => o.At.x < RoadStroll.Hides).ToArray();
                inSight += seen.Length;
                most = System.Math.Max(most, seen.Length);
                Assert.LessOrEqual(seen.Length, RoadStroll.InSight, "never a crowd");
                // Two who go the same way do not go in one another. (Who has just set out falls back first.)
                foreach (var o in seen)
                    foreach (var p in seen)
                        if (o != p && !o.Stands && !p.Stands && o.Way == p.Way && (p.At.x - o.At.x) * o.Way is float gap && gap >= 0 && gap < 40) heaps++;
                var stand = seen.Where(o => o.Stands).OrderBy(o => o.At.x).ToArray();
                Assert.LessOrEqual(stand.Count(o => o.At.x < RoadTownStage.Tree.x), RoadStroll.Most);
                Assert.LessOrEqual(stand.Count(o => o.At.x > RoadTownStage.Tree.x), RoadStroll.Most);
                for (int i = 1; i < stand.Length; i++)
                {
                    Assert.Greater(stand[i].At.x - stand[i - 1].At.x, 40, "nobody stands in anybody");
                    if (stand[i].At.x - stand[i - 1].At.x < 50) Assert.AreEqual((1, -1), (stand[i - 1].Way, stand[i].Way), "two who stand together look at each other");
                }
            }
            for (int i = 0; i < many; i++) Assert.Greater(stroll.All[i].Gone - gone[i], 1200, "everybody goes about");
            TestContext.WriteLine($"{many} at home: {inSight / frames:0.0} in sight, {most} at the most, in a heap {100.0 * heaps / frames:0.0}% of the time");
            Assert.Greater(inSight / frames, System.Math.Min(many, 3) * .5, "but they are to be seen");
            Assert.Less(heaps, frames * .03);
        }

        /// <summary>They are as small as people are who walk past those doors, and nobody takes them for the three.</summary>
        [Test]
        public void WhoStaysAtHomeIsSmall()
        {
            foreach (float y in new[] { RoadStroll.Back, RoadStroll.Front })
            {
                Assert.Less(RoadStroll.Size(y), .36f * RoadTownStage.Big);
                Assert.That(RoadTownStage.High * RoadStroll.Size(y), Is.InRange(50, 66), "the doors back there are 43 px high");
            }
            Assert.Less(RoadStroll.Size(RoadStroll.Back), RoadStroll.Size(RoadStroll.Front), "the farther, the smaller");
        }

        /// <summary>Wherever all of them are shown, they lie beside each other with air between, inside their board or before the one on the right.</summary>
        [Test]
        public void EveryPageHasRoomForAllOfThem()
        {
            int all = RoadKits.All.Length, last = all - 1;
            // Over one hero's own page: the way back, the three and whoever the page is about. Its lower edge is the one the page counts on.
            Assert.GreaterOrEqual(RoadRoster.PlateX(0), RoadRoster.Left + 2 * RoadRoster.AllW + RoadRoster.Gap + 12);
            Assert.GreaterOrEqual(RoadRoster.PlateX(1) - RoadRoster.PlateX(0) - RoadRoster.W, 6);
            Assert.Greater(RoadRoster.PlateX(3) - RoadRoster.PlateX(2), RoadRoster.PlateX(1) - RoadRoster.PlateX(0) + 6);
            Assert.LessOrEqual(RoadRoster.PlateX(3) + RoadRoster.W, RoadSkillSheet.X - 12);
            Assert.AreEqual(190, RoadRoster.Foot);
            // The page of all heroes, from the first day until all of them are here: the three above, all others in one row below, over the foot of the cloth and the road of ten.
            var g = new RoadGains { Home = 9999 };
            g.Mend();
            while (true)
            {
                var order = RoadHeroesPage.All(g);
                CollectionAssert.AreEquivalent(RoadKits.All.Select(k => k.Kind), order);
                CollectionAssert.AreEqual(g.Three().Select(k => k.Kind).Reverse(), order.Take(3), "the one in front on the right, as they walk");
                for (int n = 0; n < order.Count; n++)
                {
                    var at = RoadHeroesPage.At(g, order[n]);
                    Assert.AreEqual(n < 3 ? RoadHeroesPage.TeamY : RoadHeroesPage.HomeY, at.y);
                    Assert.GreaterOrEqual(at.width, n < 3 ? 390 : 160, "room for a talent's name, or for \"Put in team\"");
                    Assert.LessOrEqual(at.xMax, RoadHeroesPage.Right + .01f);
                    Assert.LessOrEqual(at.yMax, 597, "over the foot of the cloth");
                    if (n != 0 && n != 3) Assert.GreaterOrEqual(at.x - RoadHeroesPage.At(g, order[n - 1]).xMax, 11.9f);
                    // Nobody whom he has stands behind one whom he has not.
                    if (n > 3) Assert.IsTrue(g.Owns(order[n - 1]) || !g.Owns(order[n]), ClimbBook.MaskNames[order[n]]);
                    Assert.AreEqual(order[(n + 1) % order.Count], RoadHeroesPage.After(g, order[n]));
                }
                if (!g.Open || !g.Take(g.Offered[0])) break;
            }
            Assert.AreEqual(all, RoadHeroesPage.All(g).Count(g.Owns));
            // One hero's own page: every weapon has a row of its own on the board, and there is room for one more than anybody has.
            Assert.LessOrEqual(RoadKits.All.Max(k => k.Arms), RoadSkillSheet.Rows);
            // The shop: two rows on the cloth, a price under every card.
            for (int i = 0; i < all; i++)
            {
                var (x, y) = RoadShopPage.CardAt(i);
                Assert.That(x, Is.InRange(40, RoadSkillSheet.X - 40 - RoadShopPage.CardW));
                Assert.That(y, Is.InRange(80, 693 - 12 - RoadShopPage.CardH - 5 - RoadShopPage.FootH), "above the hem");
                for (int k = 0; k < i; k++)
                {
                    var (a, b) = RoadShopPage.CardAt(k);
                    Assert.IsTrue(System.Math.Abs(x - a) >= RoadShopPage.CardW + 12 || System.Math.Abs(y - b) >= RoadShopPage.CardH + 5 + RoadShopPage.FootH + 12, k + " and " + i);
                }
            }
            // The end of the climb.
            Assert.AreEqual(RoadSummit.X + RoadSummit.In, RoadSummit.CardX(0));
            Assert.AreEqual(RoadSummit.X + RoadSummit.W - RoadSummit.In, RoadSummit.CardX(last) + RoadSummit.Wide, .01);
            Assert.GreaterOrEqual(RoadSummit.CardX(1) - RoadSummit.CardX(0) - RoadSummit.Wide, 12);
            // Cards of a choice: everybody at home, for one of the three; three new ones at the most.
            for (int n = 1; n <= RoadKits.Guests.Length; n++)
            {
                var (w, gap) = RoadChoice.Size(n, false);
                Assert.LessOrEqual(n * w + (n - 1) * gap, 1280 - 2 * 40);
                Assert.GreaterOrEqual(gap, 20);
                (w, gap) = RoadChoice.Size(n, true);
                if (n <= 3) Assert.LessOrEqual(n * w + (n - 1) * gap, 1280 - 2 * 40);
            }
            // The map: everybody who can strike all around with the right weapon and talent, in one row beside the words.
            int round = RoadKits.All.Count(k => Enumerable.Range(0, k.Arms).Any(arm => Enumerable.Range(0, 3).Any(pick => RoadFight.AllAround(k.Kind, arm, pick))));
            Assert.GreaterOrEqual(round, 7);
            for (int n = 1; n <= round; n++)
            {
                var (size, gap) = RoadFightsPage.Faces(n);
                Assert.LessOrEqual(n * size + (n - 1) * gap, RoadFightsPage.FacesW, n + " faces");
            }
        }

        /// <summary>Beside the three on a hero's own page there is one place: whoever is at home and has just caught up in level, and the next one the page is about, never lie on top of each other (2026-12-27).</summary>
        [Test]
        public void OnlyOneStandsBesideTheThree()
        {
            // (Its plates are Unity's own things: only in the editor.)
            Assert.IsNotEmpty(UnityEngine.Application.unityVersion);
            var g = new RoadGains { Home = 9999 };
            g.Mend();
            while (g.Open && g.Take(g.Offered[0])) { }
            int one = g.Rest.First(g.Owns), other = g.Rest.Last(g.Owns);
            Assert.AreNotEqual(one, other);
            var on = new UnityEngine.UIElements.VisualElement();
            var row = new RoadRoster(on, g, g.Team[0], () => true, (kind, from) => { }, () => { });
            Assert.AreEqual(0, row.Extra);
            row.Say(one);
            row.Tells(one, "Level up", 3);
            row.Step(.5f);
            Assert.AreEqual(1, row.Extra);
            row.Say(other);
            Assert.AreEqual(1, row.Extra, "the next one at once in his place");
            for (int i = 0; i < 60; i++) row.Step(.1f);
            Assert.AreEqual(1, row.Extra);
            row.Say(g.Team[1]);
            for (int i = 0; i < 60; i++) row.Step(.1f);
            Assert.AreEqual(0, row.Extra, "only the three");
        }

        /// <summary>The heroes' page says how much he has; the town does not count the same paper up once more, but its tree still grows by it.</summary>
        [Test]
        public void WhatHeHasReadOnTheHeroesPageIsNotCountedUpAgain()
        {
            var g = new RoadGains();
            g.Mend();
            g.Caught[Stone] = 3;
            var (brought, grows) = (RoadTown.Brought, RoadTown.Grows);
            try
            {
                (RoadTown.Brought, RoadTown.Grows) = (10, 0);
                RoadTown.Read(g);
                RoadTown.Read(g);
                Assert.AreEqual((0, 13, 0), (RoadTown.Brought, RoadTown.Grows, g.Caught.Sum()));
                // Another fight from there: only what that one brought is new to him.
                RoadTown.Brought += 7;
                Assert.AreEqual((7, 13), (RoadTown.Brought, RoadTown.Grows));
            }
            finally { (RoadTown.Brought, RoadTown.Grows) = (brought, grows); }
        }

        [Test]
        public void WhoStaysAtHomeBringsALittle()
        {
            var g = new RoadGains { Home = 100 };
            Assert.AreEqual(0, g.Earns(Ram), "he is not his yet");
            Assert.AreEqual(0, g.Earns(Stone), "he goes along");
            g.Take(Ram);
            Assert.AreEqual(3, g.Earns(Ram));
            g.Steps[Ram] = 4;
            Assert.AreEqual(7, g.Earns(Ram), "a stronger one more");
            g.Paper = g.Home = 0;
            var fight = new RoadFight(g.Three(), RoadKits.Road[0], 3) { Paper = 10 };
            g.Bank(fight, 0);
            Assert.AreEqual((10, 10), (g.Paper, g.Home), "nothing was done yet: he had no time");
            fight.Safe = true;
            for (int i = 0; i < 200 * 60 && !fight.Won; i++)
            {
                foreach (var e in fight.Foes) if (!e.Down && e.X < Line(fight) + 500) e.Hp = System.Math.Min(e.Hp, 1);
                fight.Step(Tick);
            }
            Assert.IsTrue(fight.Won);
            g.Bank(fight, 0);
            Assert.AreEqual(10 + fight.Paper + 7, g.Paper);
            Assert.AreEqual(g.Paper, g.Home);
            Assert.AreEqual(7, g.Caught[Ram]);
            Assert.AreEqual(0, g.Caught[Frost]);
        }

        [Test]
        public void AFileFromBeforeTheTreeHasGrownAsFarAsItsPaperWent()
        {
            // As his was on 2026-12-24, at one: Ram taken in, the hammer from the smith, everybody at the second level.
            var g = new RoadGains { Paper = 282, Fights = 9, Won = 4, Steps = Of((Stone, 1), (Fire, 1), (Bow, 1), (Ram, 1)), Has = Of((Ram, 1)), Arms = Of((Stone, 1)), Holds = Of((Stone, 1)),
                Team = new[] { Ram, Fire, Bow }, Rest = new[] { Stone, Frost, Thorn } };
            g.Mend();
            Assert.AreEqual(282 + 4 * 30 + 90, g.Home);
            Assert.AreEqual(282, g.Paper);
            Assert.IsTrue(g.Open, "the second one can join");
            CollectionAssert.AreEqual(new[] { Ram, Fire, Bow, Stone }, g.Goods);
            int home = g.Home;
            g.Take(Thorn);
            g.Mend();
            Assert.AreEqual((home, false), (g.Home, g.Open), "only once");
            g.Caught = g.Eyed = null;
            g.Mend();
            Assert.AreEqual((RoadKits.Kinds, RoadKits.Kinds), (g.Caught.Length, g.Eyed.Length));
            // Two were bought in those days and nothing else is left: the tree has blossomed for them, and the bar to the next one moves at once.
            g = new RoadGains { Fights = 7, Won = 3, Has = Of((Ram, 1), (Frost, 1)) };
            g.Mend();
            Assert.AreEqual((310, 390, 0.0), (g.Home, g.Until, g.Swells(g.Home)));
            Assert.Greater(g.Swells(g.Home + 39), .09);
            // One who has fought once and spent nothing: a small tree, still shut.
            g = new RoadGains { Paper = 53, Fights = 1, Won = 1 };
            g.Mend();
            Assert.AreEqual((53, false), (g.Home, g.Open));
            // Everything spent on one weapon, no level and no fight won: that paper counts for the tree as well.
            g = new RoadGains { Fights = 3, Arms = Of((Fire, 1)) };
            g.Mend();
            Assert.AreEqual((RoadKits.Of(Fire).ArmPrice, 1), (g.Home, g.Arms[Stone]));
        }

        [Test]
        public void AFileFromTheFullTownKeepsEverything()
        {
            // As his was the same evening, when buds still gave one of two things: the bow was one of them, Ram and the hammer older.
            var g = new RoadGains { Paper = 328, Home = 538, Fights = 10, Won = 4, Steps = Of((Stone, 1), (Fire, 1), (Bow, 1), (Ram, 1)), Has = Of((Ram, 1)), Arms = Of((Stone, 1), (Bow, 1)),
                Holds = Of((Stone, 1), (Bow, 1)), Team = new[] { Ram, Fire, Bow }, Rest = new[] { Stone, Frost, Thorn } };
            g.Mend();
            Assert.AreEqual((328, 538), (g.Paper, g.Home));
            CollectionAssert.AreEqual(new[] { Ram, Fire, Bow }, g.Team);
            Assert.AreEqual((1, 1), (g.Holds[Stone], g.Holds[Bow]));
            Assert.IsTrue(g.Open, "a new hero waits for him");
            CollectionAssert.AreEqual(new[] { Frost, Thorn, Hyena, Hare, Mosquito, Llama }, g.Away);
            CollectionAssert.AreEqual(new[] { Frost, Thorn }, g.Offered);
            CollectionAssert.AreEqual(new[] { Stone, Frost, Thorn, Hyena, Hare, Mosquito, Llama }, g.Rest);
            CollectionAssert.AreEqual(new[] { Ram, Fire, Stone }, g.Goods);
            Assert.IsTrue(g.Take(Frost));
            Assert.AreEqual((162, 1), (g.Until, g.StepsOf(Frost)));
        }

        [Test]
        public void WhatIsNewIsWhatTheNextFightBeginsWith()
        {
            var g = new RoadGains { Paper = 1000, Home = 5000, Won = 2 };
            RoadFight Next(int stop) => new RoadFight(g.Three(), RoadKits.Road[stop], 5, g.Steps, g.Holds, fresh: g.Newest);
            Assert.AreEqual(-1, Next(2).Shows);
            g.Take(Frost);
            Assert.AreEqual(-1, Next(2).Shows, "he does not go yet");
            g.Bank(Next(2), 2);
            g.Swap(Frost, Bow);
            Assert.AreEqual(Frost, g.Newest, "it was not shown yet");
            Assert.AreEqual(-1, Next(0).Shows, "the first fight has its own lesson");
            var fight = Next(2);
            Assert.AreEqual(Frost, fight.Shows);
            int seat = fight.Heroes.FindIndex(h => h.Kind == Frost);
            Assert.AreEqual((0, 3), fight.PieceAt(0));
            Assert.AreEqual(seat, fight.Row[0].Seat);
            Assert.AreEqual(7, fight.Row.Count);
            foreach (var h in fight.Heroes) Assert.IsTrue(fight.Row.Exists(b => b.Seat == h.Seat));
            g.Bank(fight, 2);
            Assert.AreEqual(-1, g.Newest, "once");
            // Two new things in one visit: the last one first, the other one in the fight behind it.
            g.Buy(Stone);
            g.Buy(Fire);
            Assert.AreEqual(Fire, Next(2).Shows);
            g.Bank(Next(2), 2);
            Assert.AreEqual(Stone, Next(2).Shows);
            g.Bank(Next(2), 2);
            Assert.AreEqual(-1, g.Newest);
            // Somebody new who stays at home does not hide it.
            g = new RoadGains { Paper = 1000, Home = 5000, Won = 2 };
            g.Buy(Stone);
            g.Take(Ram);
            Assert.AreEqual(Stone, Next(2).Shows);
            // A file that knew only one.
            g = new RoadGains { Fresh = Stone, News = null };
            g.Mend();
            Assert.AreEqual(Stone, g.Newest);
            Assert.AreEqual(-1, g.Fresh);
        }

        [Test]
        public void WithoutStoneTheBlocksThatComeForTheGiantJoin([Values(Ram, Frost, Bow)] int who)
        {
            var g = new RoadGains();
            foreach (int k in new[] { Ram, Frost, Thorn }) g.Has[k] = 1;
            var team = new[] { RoadKits.Of(who), RoadKits.Fire, RoadKits.Thorn };
            var fight = new RoadFight(team, RoadKits.Road[4], 3) { Safe = true };
            for (int i = 0; i < 9000 && (fight.Closing == null || !fight.Closing.Of.Boss); i++)
            {
                fight.Step(1 / 60.0);
                // The way to him is free.
                foreach (var f in fight.Foes) if (!f.Of.Boss) f.Hp = 0;
                fight.Foes.RemoveAll(f => !f.Of.Boss);
                fight.Events.Clear();
            }
            Assert.IsNotNull(fight.Closing, "the giant draws back");
            fight.Row.Clear();
            for (int i = 0; i < 100 && fight.Row.Count < 1; i++) fight.Step(1 / 60.0);
            Assert.AreEqual(who, fight.Heroes[fight.Row[0].Seat].Kind);
        }

        [Test]
        public void WhoRestsKeepsUpWithTheWeakestOfTheThree()
        {
            var g = new RoadGains { Paper = 9000, Home = 5000 };
            g.Take(Ram);
            foreach (int k in new[] { Stone, Fire, Bow, Stone, Fire, Bow }) Assert.IsTrue(g.Give(k));
            Assert.AreEqual(2, g.StepsOf(Ram));
            Assert.AreEqual(0, g.StepsOf(Frost), "he is not his yet");
            Assert.IsTrue(g.Give(Ram));
            Assert.AreEqual(3, g.StepsOf(Ram));
            g.Give(Stone);
            Assert.AreEqual(3, g.StepsOf(Ram), "and nobody falls back");
        }
    }
}
