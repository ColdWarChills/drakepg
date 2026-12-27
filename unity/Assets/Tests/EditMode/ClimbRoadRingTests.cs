using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The round fight (Rules/RoadRing.cs, the designer's "we stand in the center and we're attacked from all sides", 2026-12-25): nobody walks, they come
    /// from everywhere, and what a block does goes out to one side or all around.</summary>
    public class ClimbRoadRingTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;
        static readonly RoadStop Eighth = RoadKits.Road[7];

        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static int[] Three(int kind) => kind == RoadFight.Mosquito ? new[] { Stone, Frost, RoadFight.Mosquito } : kind == RoadFight.Llama ? new[] { Stone, Bow, RoadFight.Llama } : kind == Ram || kind == Frost || kind == Thorn ? new[] { Ram, Frost, Thorn } : new[] { Stone, Fire, Bow };
        static double Apart(double a, double b) => Math.Abs(RoadFight.Turned(a - b));
        static double Off(RoadUnit f) => Math.Sqrt((f.Gx - Start) * (f.Gx - Start) + f.Gz * f.Gz);

        static void Run(RoadFight f, double seconds, Action each = null)
        {
            for (int i = (int)Math.Round(seconds * 60); i > 0; i--) { f.Step(Tick); each?.Invoke(); }
        }

        /// <summary>In the middle of so many of a kind that never fall, one on each of these sides, so far off. No hero strikes by himself, none is hurt.</summary>
        static RoadFight Amid(int[] team, int arm, int pick, int kind, params (double turn, double far)[] at)
        {
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Around = true, Waves = new[] { new[] { (kind, at.Length) } } }, 3, Each(6), Each(arm), picks: Each(pick)) { Safe = true };
            foreach (var h in f.Heroes) h.Cool = 1e9;
            Run(f, .3);
            Assert.AreEqual(at.Length, f.Foes.Count, "they have come");
            for (int i = 0; i < at.Length; i++)
            {
                var m = f.Foes[i];
                m.Turn = at[i].turn;
                m.X = Start + at[i].far;
                m.Hp = m.MaxHp = 1e7;
                m.HeavyIn = 1e9;
            }
            // Whoever aims at one who walks aims before him: they walk as those do who are so near.
            f.Step(Tick);
            f.Events.Clear();
            return f;
        }

        /// <summary>One on each of four sides, two that face each other a little nearer than the others, and two more behind one of those: that is where the most stand.</summary>
        static (double, double)[] Four(double from) =>
            Enumerable.Range(0, 4).Select(i => (from + i * Math.PI / 2, i % 2 == 0 ? 260.0 : 290)).Concat(new[] { (from + .2, 320.0), (from - .2, 320.0) }).ToArray();
        static (double, double)[] Ring(int many, double far, double from = 0) => Enumerable.Range(0, many).Select(i => (from + i * 2 * Math.PI / many, far)).ToArray();

        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int seat = Who(f, kind).Seat, id = 900000 + (int)(f.Time * 60) * 10;
            for (int i = 0; i < (size == RoadFight.Round ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat, Round = size == RoadFight.Round });
            return id;
        }

        /// <summary>His block of this size, used now: whom it strikes, and on which side that one stands in that moment. (Stone's wall only throws them.)</summary>
        static Dictionary<int, double> Struck(RoadFight f, int kind, int size, double seconds)
        {
            int id = Lay(f, kind, size), seat = Who(f, kind).Seat;
            var hit = new Dictionary<int, double>();
            void See()
            {
                for (int i = 0; i < f.Events.Count; i++)
                {
                    var e = f.Events[i];
                    // Who slips on the ice that Frost's second card leaves is not struck by the block.
                    if (e.Cue != RoadCue.Hurt || e.By != seat || e.Size <= 0 || i > 0 && f.Events[i - 1].Cue == RoadCue.Slips && f.Events[i - 1].Who == e.Who) continue;
                    if (!hit.ContainsKey(e.Who)) hit[e.Who] = f.Unit(e.Who).Turn;
                }
                f.Events.Clear();
            }
            f.Events.Clear();
            Assert.AreEqual(size, f.Play(id));
            if (kind == Stone) foreach (var m in f.Foes) if (m.Air > 0) hit[m.Id] = m.Turn;
            See();
            Run(f, seconds, See);
            return hit;
        }

        /// <summary>Some of them stand on opposite sides of the three.</summary>
        static bool Opposite(ICollection<double> turns) => turns.Any(a => turns.Any(b => Apart(a, b) > 2.8));
        /// <summary>All of them stand on one side: less than half a turn from the first to the last.</summary>
        static bool OneSide(ICollection<double> turns) => turns.All(a => turns.All(b => Apart(a, b) < 2.6));

        /// <summary>Seconds until a block has done what it does. Stone's strikes in the moment of the press; later only whoever bites his wall would be hurt.</summary>
        static double Lasts(int kind, int arm) => kind == Stone ? 0 : kind == Fire && arm == 1 ? 1 : .8;

        // --- Where they are and who comes ---

        [Test]
        public void TheEighthFightIsRoundInEveryClimbAndTheSecondFromTheThirdOn()
        {
            for (int climb = 0; climb < 5; climb++)
                for (int i = 0; i < 10; i++) Assert.AreEqual(i == 7 || i == 1 && climb >= RoadClimbs.OwnFrom, RoadClimbs.Stop(i, climb).Around, "climb " + (climb + 1) + ", fight " + (i + 1));
            Assert.IsFalse(Eighth.Fast);
        }

        [Test]
        public void TheFirstWavesComeFromThreeSidesAndMore()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var f = new RoadFight(null, Eighth, seed) { Safe = true };
                var sides = new List<double>();
                int seen = 0;
                for (int i = 0; i < 12 * 60 && f.Waves < 3; i++)
                {
                    f.Step(Tick);
                    // As they come out of the fen: a side counts if it is a fifth of a turn from all the others.
                    for (; seen < f.Foes.Count; seen++)
                    {
                        var m = f.Foes[seen];
                        Assert.Greater(Off(m), RoadFight.Rim, "they come from outside the deck");
                        if (sides.TrueForAll(s => Apart(s, m.Turn) > 1.25)) sides.Add(m.Turn);
                    }
                }
                Assert.AreEqual(3, f.Waves);
                Assert.GreaterOrEqual(sides.Count, 3, "seed " + seed);
            }
        }

        [Test]
        public void NobodyWalksAndRamComesBack([Values(0, 1)] int arm, [Values(false, true)] bool others)
        {
            var team = others ? new[] { Ram, Frost, Thorn } : new[] { Stone, Fire, Bow };
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), Eighth, 4, Each(7), Each(arm)) { Safe = true };
            var spots = f.Heroes.Select(h => (h.Gx, h.Gz)).ToArray();
            Assert.AreEqual(3, spots.Distinct().Count());
            int runs = 0;
            for (int i = 0; i < 20 * 60; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (i % 50 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 50 * 7 % f.Row.Count].Id);
                foreach (var h in f.Heroes)
                {
                    Assert.AreEqual(Start, h.X);
                    Assert.IsFalse(h.Walking);
                    double away = Math.Max(Math.Abs(h.Gx - spots[h.Seat].Gx), Math.Abs(h.Gz - spots[h.Seat].Gz));
                    if (h.Kind == Ram && h.Doing == RoadAct.Skill) { if (away > 100) runs++; }
                    else Assert.AreEqual(0, away, 1e-9, "hero " + h.Kind + " after " + f.Time);
                }
            }
            // (With his hook he stays where he is, but for his round block.)
            Assert.AreEqual(others, runs > 0, "he does run");
        }

        [Test]
        public void RamCalledToAnotherSideWhileHeIsOutStaysOnTheDeck([Values(1, 3)] int first, [Values(.1, .2, .3, .45)] double later)
        {
            foreach (double side in new[] { .8, 1.6, 2.6, 3.1 })
            {
                var f = Amid(Three(Ram), 0, 0, RoadKits.Bandit, (0, 430), (side, 430));
                var ram = Who(f, Ram);
                f.Foes[1].Rolls = 1e9;
                double far = 0, leap = 0;
                f.Play(Lay(f, Ram, first));
                Run(f, later);
                // The first one is out of his way now, the other one is there.
                (f.Foes[0].Rolls, f.Foes[1].Rolls) = (1e9, 0);
                f.Play(Lay(f, Ram, 1));
                double x = ram.Gx, z = ram.Gz;
                Run(f, 1, () =>
                {
                    far = Math.Max(far, Off(ram));
                    leap = Math.Max(leap, Math.Sqrt((ram.Gx - x) * (ram.Gx - x) + (ram.Gz - z) * (ram.Gz - z)));
                    (x, z) = (ram.Gx, ram.Gz);
                });
                Assert.Less(far, RoadFight.Rim, "to " + side);
                // (From the opposite side he has twice the way in the same time.)
                Assert.Less(leap, 170, "he runs there, to " + side);
                Assert.AreEqual(0, ram.Out, 1e-6, "and is back");
            }
        }

        [Test]
        public void ABlowOfHisOwnReachesWhoeverStandsBehindHim([Values(Stone, Ram)] int kind, [Values(-1.57, 0, 1.57, 3.1)] double turn)
        {
            var f = Amid(Three(kind), 0, 0, RoadKits.Bandit, (turn, 300));
            Run(f, 2);
            var h = Who(f, kind);
            h.Cool = 0;
            f.Events.Clear();
            bool struck = false;
            Run(f, 1.5, () => { struck |= f.Events.Any(e => e.Cue == RoadCue.Hurt && e.By == h.Seat); f.Events.Clear(); });
            Assert.IsTrue(struck);
        }

        // --- Where the blocks go ---

        [Test]
        public void WhatIsLaidDownLiesOnTheDeck([Values(1, 2, 3, RoadFight.Round)] int size, [Values(1, 2)] int pick, [Values(0, 1)] int arm)
        {
            foreach (int kind in new[] { Thorn, Frost })
                foreach (double far in new[] { 200.0, 430, 700 })
                {
                    var f = Amid(Three(kind), arm, pick, RoadKits.Bandit, Ring(6, far));
                    f.Play(Lay(f, kind, size));
                    Run(f, .6, () =>
                    {
                        foreach (var p in f.Beds.Concat(f.Sheets))
                        {
                            Assert.Greater(p.X1, p.X0 + 60, "it has room");
                            Assert.LessOrEqual(p.X1, Start + RoadFight.Rim + 1e-6);
                            Assert.GreaterOrEqual(p.X0, Start + RoadFight.Hold);
                        }
                    });
                }
        }

        [Test]
        public void WithNobodyNearItGoesToTheFirstWhoComes([Values(1, 2)] int size)
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Ram, 1) })
                foreach (double side in new[] { .9, 2.2, -2.8 })
                {
                    var f = Amid(Three(kind), arm, 0, RoadKits.Bandit, (side, 960 + 100 * arm * (size - 1)));
                    if (f.Foes[0].X - f.Foes[0].Wide - Start - RoadFight.Hold > 720) f.Foes[0].X = Start + RoadFight.Hold + f.Foes[0].Wide + 700;
                    f.Play(Lay(f, kind, size));
                    Assert.Less(Apart(side, Who(f, kind).Turn), .1, "mask " + kind + ", weapon " + arm);
                }
        }

        static readonly double[] Rounds = { 0, .7, 2.5, -1.2 };

        [Test]
        public void ABlockThatGoesForwardStrikesOneSide([Values(1, 2, 3)] int size)
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Bow, 0), (Fire, 0), (Ram, 1), (Bow, 1), (Frost, 1) })
                foreach (double from in Rounds)
                {
                    var hit = Struck(Amid(Three(kind), arm, 0, RoadKits.Bandit, Ring(12, 420, from)), kind, size, Lasts(kind, arm));
                    Assert.IsNotEmpty(hit, "mask " + kind + ", weapon " + arm);
                    Assert.IsTrue(OneSide(hit.Values), "mask " + kind + ", weapon " + arm + " strikes at " + string.Join(" ", hit.Values.Select(t => t.ToString("0.0"))));
                }
        }

        [Test]
        public void ABlockThatGoesAllAroundStrikesOppositeSidesAtOnce([Values(1, 2, 3)] int size)
        {
            foreach (var (kind, arm) in new[] { (Stone, 0), (Frost, 0), (Thorn, 0), (Fire, 1) })
                foreach (double from in Rounds)
                {
                    var hit = Struck(Amid(Three(kind), arm, 0, RoadKits.Bandit, Four(from)), kind, size, Lasts(kind, arm));
                    Assert.IsTrue(Opposite(hit.Values), "mask " + kind + ", from " + from + ": " + hit.Count);
                }
        }

        [Test]
        public void ARoundBlockStrikesAllAround([Values(Stone, Fire, Thorn, Frost, Ram)] int kind, [Values(0, 1)] int arm)
        {
            var hit = Struck(Amid(Three(kind), arm, 0, RoadKits.Bandit, Ring(12, 300)), kind, RoadFight.Round, kind == Stone ? 0 : 1.3);
            Assert.IsTrue(Opposite(hit.Values), hit.Count + " struck");
            // Ram's herd goes right through the middle, the others leave nobody out.
            if (kind != Ram) Assert.AreEqual(12, hit.Count);
        }

        [Test]
        public void RangersGreatArrowFindsTheStrongestOnEverySide([Values(0, 1)] int arm)
        {
            // One arrow for one of them: all around only in this, that it does not matter where he stands.
            for (int i = 0; i < 12; i++)
            {
                var f = Amid(Three(Bow), arm, 0, RoadKits.Bandit, Ring(12, 300));
                f.Foes[i].Hp = f.Foes[i].MaxHp = 2e7;
                CollectionAssert.AreEqual(new[] { f.Foes[i].Id }, Struck(f, Bow, RoadFight.Round, .8).Keys);
            }
        }

        [Test]
        public void AllAroundSaysWhatTheBlocksReallyDo([Values(Stone, Ram, Frost, Fire, Thorn, Bow)] int kind, [Values(0, 1)] int arm, [Values(0, 1, 2)] int pick)
        {
            for (int size = 1; size <= 3; size++)
                foreach (double from in Rounds)
                {
                    var f = Amid(Three(kind), arm, pick, RoadKits.Bandit, Four(from));
                    bool seeds = kind == Thorn && arm == 1;
                    // A seed goes to the nearest who still stands: with the first one down the next one flies to another side.
                    if (seeds) foreach (var m in f.Foes) m.Hp = 1;
                    var hit = Struck(f, kind, size, seeds ? 4 : Lasts(kind, arm));
                    Assert.IsNotEmpty(hit);
                    Assert.AreEqual(RoadFight.AllAround(kind, arm, pick), Opposite(hit.Values), "joined " + size + ", from " + from + ": " + string.Join(" ", hit.Values.Select(t => t.ToString("0.0"))));
                }
        }

        [Test]
        public void WhatIsShownIsStruckInTheRingToo([Values(1, 2, 3)] int size)
        {
            foreach (var (kind, arm) in new[] { (Ram, 0), (Fire, 0), (Bow, 0), (Bow, 1), (Thorn, 0), (Frost, 0), (Stone, 0), (Stone, 1) })
                foreach (double from in Rounds)
                {
                    // More of them on one side than on the others.
                    var f = Amid(Three(kind), arm, 0, RoadKits.Bandit, Ring(8, 300, from).Concat(new[] { (from + .3, 330.0), (from + .5, 360.0) }).ToArray());
                    var shown = f.Aim(Lay(f, kind, size));
                    Assert.IsNotEmpty(shown);
                    CollectionAssert.AreEquivalent(shown, Struck(f, kind, size, Lasts(kind, arm)).Keys, "mask " + kind + ", weapon " + arm + ", from " + from);
                }
        }

        /// <summary>The line the deck shows at the press (RoadFight.Swath, drawn by RoadFxRound.Sweeps) tells the truth: whoever stands well within it is struck, and whoever is
        /// struck stands within it in that moment. (Ranger's arrows go to some of those in his arc: only the second holds there.)</summary>
        [Test]
        public void WhoeverStandsInTheLineTheDeckShowsIsStruck([Values(1, 2, 3, RoadFight.Round)] int size)
        {
            int lines = 0;
            foreach (var (kind, arm, pick) in new[] { (Stone, 0, 0), (Stone, 1, 0), (Stone, 2, 0), (Thorn, 0, 0), (Thorn, 1, 0), (Frost, 0, 0), (Frost, 1, 0), (Ram, 0, 0), (Ram, 1, 0), (Fire, 0, 0), (Bow, 0, 0), (Bow, 0, 2), (Bow, 1, 0), (RoadFight.Mosquito, 0, 0), (RoadFight.Mosquito, 1, 0) })
                foreach (double from in Rounds)
                {
                    var f = Amid(Three(kind), arm, pick, RoadKits.Bandit, Ring(9, 230, from).Concat(Ring(11, 380, from + .2)).Concat(Ring(13, 560, from + .3)).Concat(Ring(7, 690, from + .1)).ToArray());
                    var h = Who(f, kind);
                    int id = Lay(f, kind, size);
                    f.Events.Clear();
                    Assert.AreEqual(size, f.Play(id));
                    var act = f.Events.Find(e => e.Cue == RoadCue.Act && e.Who == h.Id);
                    var (how, far, wide) = f.Swath(h, size, act.Amount);
                    if (how == RoadSwath.None) continue;
                    lines++;
                    // (Ram's herd runs from left to right, whichever way he looks.)
                    double turn = how == RoadSwath.Through ? 0 : h.Turn;
                    var stood = f.Foes.ToDictionary(m => m.Id, m => (m.Turn, off: m.X - Start, m.Wide));
                    string shown = $"mask {kind}, weapon {arm}, talent {pick}, joined {size}: {how} to {far:0}, wide {wide:0.0}; one at ";
                    var hit = new HashSet<int>();
                    void Hit(RoadUnit m)
                    {
                        if (!hit.Add(m.Id)) return;
                        // (Struck when its edge is touched, and flung on a little before it is asked here.)
                        double d = RoadFight.Turned(m.Turn - turn), off = m.X - Start;
                        bool within = off - m.Wide <= far + 20 && (how == RoadSwath.All || (how == RoadSwath.Arc ? Math.Abs(d) <= wide + .1
                            : (how == RoadSwath.Through || Math.Abs(d) < Math.PI / 2) && Math.Abs(Math.Sin(d)) * off <= wide + m.Wide * .6 + 15));
                        Assert.IsTrue(within, shown + $"{off:0}, {d:0.00} is struck");
                    }
                    void See()
                    {
                        foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt && e.By == h.Seat && e.Size > 0) Hit(f.Unit(e.Who));
                        if (kind == Stone) foreach (var m in f.Foes) if (m.Air > 0) Hit(m);
                        f.Events.Clear();
                    }
                    See();
                    Run(f, kind == Stone ? 0 : size == RoadFight.Round ? 1.3 : .8, See);
                    if (how == RoadSwath.Arc) continue;
                    foreach (var one in stood)
                    {
                        var (side, off, own) = one.Value;
                        double d = RoadFight.Turned(side - turn);
                        bool within = how == RoadSwath.All || (how == RoadSwath.Through || Math.Abs(d) < Math.PI / 2) && Math.Abs(Math.Sin(d)) * off < wide - own;
                        if (within && off + own < far - 20) Assert.IsTrue(hit.Contains(one.Key), shown + $"{off:0}, {d:0.00} is not struck");
                    }
                }
            Assert.Greater(lines, 20);
        }

        [Test]
        public void HisBallNeverLandsOnTheThree([Values(1, 2, 3)] int size, [Values(0, 1, 2)] int pick)
        {
            // They stand so close all around that the middle of whom it burns would be right among the three.
            var f = Amid(Three(Fire), 0, pick, RoadKits.Tadpole, Ring(16, 190));
            f.Play(Lay(f, Fire, size));
            int balls = 0;
            Run(f, 1, () =>
            {
                foreach (var s in f.Shots.Where(s => s.Look == RoadLook.FireBall))
                {
                    balls++;
                    Assert.Greater(Math.Sqrt((s.X1 - Start) * (s.X1 - Start) + s.Z1 * s.Z1), RoadFight.Hold);
                }
            });
            Assert.Greater(balls, 0);
        }

        [Test]
        public void AHeroStrikesTheOneNearestToHimself([Values(false, true)] bool others)
        {
            // One before each of them, all as far from the middle: three different ones are struck.
            var f = Amid(others ? new[] { Ram, Frost, Thorn } : new[] { Stone, Fire, Bow }, 0, 0, RoadKits.Bandit, Ring(3, 215));
            for (int i = 0; i < 3; i++) f.Foes[i].Turn = Math.Atan2(f.Heroes[i].SpotZ, f.Heroes[i].SpotX);
            foreach (var h in f.Heroes) h.Cool = 0;
            var struck = new Dictionary<int, int>();
            Run(f, .4, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Blow && e.Who <= f.Heroes.Max(h => h.Id)) struck[e.Who] = (int)e.Amount; f.Events.Clear(); });
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(f.Foes[i].Id, struck[f.Heroes[i].Id], "hero " + i);
                Assert.Less(Apart(f.Heroes[i].Turn, f.Foes[i].Turn), .3, "he faces him");
            }
        }

        // --- The heavy blow ---

        /// <summary>A big one on this side whose ring has almost closed.</summary>
        static (RoadFight f, RoadUnit big) Ringed(double turn, double left)
        {
            var f = Amid(Three(Stone), 0, 0, RoadKits.Toad, (turn, 400));
            var big = f.Foes[0];
            f.Safe = false;
            big.HeavyIn = 0;
            for (int i = 0; i < 600 && !(big.Big && big.Wind - big.T <= left); i++) f.Step(Tick);
            Assert.IsTrue(big.Big && !big.Struck, "his ring closes");
            Assert.AreEqual(0, f.Smashes);
            return (f, big);
        }

        [Test]
        public void AHeavyBlowFromAnySideHurtsAllThreeWhoStand([Values(0, 1.6, 3.1, -1.6)] double turn)
        {
            var (f, big) = Ringed(turn, .3);
            Run(f, .5);
            Assert.AreEqual(1, f.Smashes);
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp - big.Heavy, h.Hp, .01, "hero " + h.Seat);
        }

        [Test]
        public void WhoeverHasFallenIsNotStruckAgain()
        {
            var (f, big) = Ringed(1, .3);
            f.Heroes[1].Hp = 0;
            f.Heroes[1].Down = true;
            f.Events.Clear();
            Run(f, .5);
            CollectionAssert.AreEquivalent(new[] { f.Heroes[0].Id, f.Heroes[2].Id }, f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By < 0).Select(e => e.Who));
        }

        [Test]
        public void OneOfStonesStopsItFromAnySide([Values(0, 1.6, 3.1, -1.6)] double turn)
        {
            var (f, _) = Ringed(turn, .3);
            f.Play(Lay(f, Stone, 1));
            Run(f, .5);
            Assert.AreEqual((1, 1), (f.Smashes, f.Walled));
            foreach (var h in f.Heroes) Assert.AreEqual(h.MaxHp, h.Hp, "hero " + h.Seat);
        }

        // --- The whole fight ---

        static RoadFight Played(int level, bool hands)
        {
            var f = new RoadFight(null, Eighth, 1, Each(level - 1));
            for (int i = 0; i < 90 * 60 && !f.Won && !f.Lost; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (hands && i % 60 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 60 * 7 % f.Row.Count].Id);
            }
            return f;
        }

        [Test]
        public void ItCanBeWonAtItsOwnLevel()
        {
            var f = Played(Eighth.Level, true);
            Assert.IsTrue(f.Won);
            Assert.AreEqual(f.Many, f.Fell);
        }

        [Test]
        public void ItIsLostWithIdleHands() => Assert.IsTrue(Played(Eighth.Level, false).Lost);
    }
}
