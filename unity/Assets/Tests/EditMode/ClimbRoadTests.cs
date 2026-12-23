using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The heroes' road (RoadFight, 2026-12-23): the row and the three skills. Whether it is fun, no test says.</summary>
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

        static double Dealt(int seat, int size)
        {
            var f = Quiet(3);
            // Up to the first wave, then this skill alone counts.
            while (f.Foes.All(e => e.X - f.Heroes[0].X > 330)) f.Step(1 / 60.0);
            for (int i = 0; i < 60 && f.Shots.Count > 0; i++) f.Step(1 / 60.0);
            foreach (var h in f.Heroes) { h.Cool = 99; h.Dealt = 0; }
            // Enough health that a blow counts whole.
            foreach (var e in f.Foes) e.Hp = e.MaxHp = 5000;
            f.Heroes[seat].Next.Enqueue(size);
            for (int i = 0; i < 110; i++) f.Step(1 / 60.0);
            return f.Heroes[seat].Dealt;
        }

        [Test]
        public void TwoAndThreeAreTheSameSkillBigger()
        {
            for (int seat = 0; seat < 3; seat++)
            {
                double one = Dealt(seat, 1), two = Dealt(seat, 2), three = Dealt(seat, 3);
                Assert.Greater(one, 0, "hero " + seat);
                Assert.Greater(two, one, "hero " + seat);
                Assert.Greater(three, two, "hero " + seat);
            }
        }

        [Test]
        public void WhatIsShownIsHit()
        {
            var f = Quiet(5);
            while (f.Foes.All(e => e.X - f.Heroes[0].X > 200)) f.Step(1 / 60.0);
            int at = f.Row.FindIndex(b => b.Seat == 0);
            Assert.GreaterOrEqual(at, 0);
            var shown = f.Aim(f.Row[at].Id);
            Assert.IsNotEmpty(shown);
            int size = f.Play(f.Row[at].Id);
            f.Events.Clear();
            for (int i = 0; i < 20; i++) f.Step(1 / 60.0);
            var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 0 && e.Size == size).Select(e => e.Who).Distinct().ToList();
            Assert.IsNotEmpty(hit);
            foreach (int id in shown) Assert.Contains(id, hit);
        }

        [Test]
        public void TheRoadIsWonWhenTheGiantFalls()
        {
            var f = Quiet(2);
            f.Boss.Hp = 1;
            f.Boss.X = 520;
            for (int i = 0; i < 20 * 60 && !f.Won; i++) f.Step(1 / 60.0);
            Assert.IsTrue(f.Won);
            Assert.IsTrue(f.Foes.All(e => e.Down));
        }

        // --- The loop round it: paper, stronger masks, round blocks, the giant's big blow ---

        const int Bow = 0, Fire = 1, Stone = 6;

        static int[] Made(int bow, int fire, int stone)
        {
            var s = new int[MaskClimb.Kinds];
            s[Bow] = bow; s[Fire] = fire; s[Stone] = stone;
            return s;
        }

        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) f.Step(1 / 60.0); }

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
            var f = new RoadFight(seed: 4, steps: Made(0, 0, 1)) { Safe = true };
            int used = 0, came = 0;
            for (int i = 0; i < 60 * 60 && !f.Won; i++)
            {
                f.Step(1 / 60.0);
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

        // The giant alone, right before them, about to rear up.
        static RoadFight Before(RoadFight f, double left = .05)
        {
            foreach (var e in f.Foes) if (e != f.Boss) { e.Down = true; e.Hp = 0; }
            f.Boss.X = f.Heroes[0].X + f.Heroes[0].Wide + f.Boss.Wide + f.Boss.Of.Reach;
            f.Boss.Cool = 9;
            f.Boss.BigIn = left;
            return f;
        }

        [Test]
        public void TheBigBlowHitsAllOfThemAndTheWallStopsIt()
        {
            foreach (bool wall in new[] { false, true })
            {
                var f = Before(new RoadFight(seed: 2, steps: Made(0, 0, 1)));
                Run(f, .5);
                Assert.IsTrue(f.Boss.Big, "he rears up");
                if (wall) f.Heroes[0].Next.Enqueue(RoadFight.Round);
                Run(f, f.Boss.Of.BigWind);
                Assert.AreEqual(1, f.Smashes);
                Assert.AreEqual(wall ? 1 : 0, f.Walled);
                foreach (var h in f.Heroes) Assert.AreEqual(wall ? h.MaxHp : h.MaxHp - f.Boss.Of.BigMight, h.Hp, .01, "hero " + h.Seat);
                Run(f, 4);
                Assert.AreEqual(0, f.Wall, "the wall does not stay");
            }
        }

        [Test]
        public void NothingButTheWallStopsTheBigBlow()
        {
            var f = Before(new RoadFight(seed: 2));
            Run(f, .5);
            f.Heroes[0].Next.Enqueue(3);
            Run(f, f.Boss.Of.BigWind);
            Assert.AreEqual(1, f.Smashes);
            Assert.Less(f.Heroes[2].Hp, f.Heroes[2].MaxHp);
        }

        [Test]
        public void TheSunBurnsHarderTheMoreThereAre()
        {
            double Burnt(int many)
            {
                var f = new RoadFight(seed: 2, steps: Made(0, 1, 0)) { Safe = true };
                for (int i = 0; i < f.Foes.Count; i++)
                {
                    var e = f.Foes[i];
                    e.Hp = e.MaxHp = 9000;
                    if (e == f.Boss) continue;
                    if (i >= many) { e.Down = true; continue; }
                    e.X = f.Heroes[0].X + 260 + 30 * i;
                }
                foreach (var h in f.Heroes) h.Cool = 99;
                f.Heroes[1].Next.Enqueue(RoadFight.Round);
                Run(f, 1.5);
                var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 1).ToList();
                Assert.AreEqual(many, hit.Count, "everybody in sight, once");
                return hit[0].Amount;
            }
            Assert.Greater(Burnt(5), 2 * Burnt(1));
        }

        [Test]
        public void TheSunBurnsWhoeverIsInThePictureAndHasCome()
        {
            var f = new RoadFight(seed: 2, steps: Made(0, 1, 0)) { Safe = true };
            foreach (var e in f.Foes) { e.Hp = e.MaxHp = 9000; if (e != f.Boss) e.Down = true; }
            double line = f.Heroes[0].X + f.Heroes[0].Wide;
            foreach (var h in f.Heroes) h.Cool = 99;
            var near = f.Foes[0];
            var far = f.Foes[1];
            var sleeps = f.Foes[f.Foes.Count - 1];
            near.Down = far.Down = sleeps.Down = false;
            near.X = line + 200;
            far.X = line + RoadFight.View - 60;
            sleeps.X = line + RoadFight.View - 40;
            near.Awake = far.Awake = true;
            // His block's light shows the same ones.
            f.Row[0].Round = true;
            f.Row[0].Seat = 1;
            CollectionAssert.AreEquivalent(new[] { near.Id, far.Id }, f.Aim(f.Row[0].Id));
            f.Heroes[1].Next.Enqueue(RoadFight.Round);
            Run(f, 1.2);
            CollectionAssert.AreEquivalent(new[] { near.Id, far.Id }, f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 1).Select(e => e.Who).ToList());
        }

        [Test]
        public void TheGreatArrowGoesIntoTheBiggest()
        {
            var f = new RoadFight(seed: 2, steps: Made(1, 0, 0)) { Safe = true };
            Before(f, 99);
            var small = f.Foes.First(e => e != f.Boss);
            small.Down = false;
            small.Hp = small.MaxHp = 40;
            small.X = f.Heroes[0].X + 150;
            foreach (var h in f.Heroes) h.Cool = 99;
            f.Heroes[2].Next.Enqueue(RoadFight.Round);
            Run(f, 1.5);
            var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 2).ToList();
            Assert.AreEqual(1, hit.Count);
            Assert.AreEqual(f.Boss.Id, hit[0].Who);
        }

        [Test]
        public void TheGreatArrowTakesTheNextOneWhenTheFirstFallsOnTheWay()
        {
            var f = new RoadFight(seed: 2, steps: Made(1, 0, 0)) { Safe = true };
            foreach (var e in f.Foes) if (e != f.Boss) e.Down = true;
            foreach (var h in f.Heroes) h.Cool = 99;
            RoadUnit big = f.Foes[0], next = f.Foes[1];
            big.Down = next.Down = false;
            big.Awake = next.Awake = true;
            big.Hp = big.MaxHp = 500;
            next.Hp = next.MaxHp = 400;
            big.X = f.Heroes[0].X + 400;
            next.X = f.Heroes[0].X + 260;
            f.Heroes[2].Next.Enqueue(RoadFight.Round);
            for (int i = 0; i < 120 && f.Shots.Count == 0; i++) f.Step(1 / 60.0);
            Assert.AreEqual(1, f.Shots.Count, "it flies");
            big.Down = true;
            Run(f, 1);
            var hit = f.Events.Where(e => e.Cue == RoadCue.Hurt && e.By == 2).ToList();
            Assert.AreEqual(1, hit.Count);
            Assert.AreEqual(next.Id, hit[0].Who);
        }

        [Test]
        public void AloneHisRoundBlockTakesMoreOfHisOwn()
        {
            int Came(bool alone)
            {
                var f = new RoadFight(seed: 4, steps: Made(0, 0, 1)) { Safe = true };
                if (alone) f.Heroes[1].Down = f.Heroes[2].Down = true;
                int used = 0;
                for (int i = 0; i < 120 * 60 && used < 25; i++)
                {
                    f.Step(1 / 60.0);
                    f.Heroes[0].Next.Clear();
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

        [Test]
        public void WhenAllAreDownTheGiantComesToRest()
        {
            var f = Before(new RoadFight(seed: 2));
            foreach (var h in f.Heroes) h.Hp = 1;
            for (int i = 0; i < 4 * 60 && !f.Lost; i++) f.Step(1 / 60.0);
            Assert.IsTrue(f.Lost);
            Assert.IsTrue(f.Boss.Big, "still in his blow");
            Run(f, 1);
            Assert.AreEqual(RoadAct.None, f.Boss.Doing);
            Assert.IsFalse(f.Boss.Big);
            Assert.AreEqual(1, f.Smashes);
        }

        [Test]
        public void WhatFallsStaysWonOrLostAndMakesAMaskStronger()
        {
            var g = new RoadGains();
            var f = new RoadFight(seed: 3, steps: g.Steps);
            f.Foes[0].Hp = 1;
            Run(f, 12);
            Assert.Greater(f.Paper, 0);
            foreach (var h in f.Heroes) h.Hp = 1;
            Before(f);
            Run(f, 4);
            Assert.IsTrue(f.Lost);
            g.Bank(f, 0);
            Assert.AreEqual(f.Paper, g.Paper, "lost, and still his");
            Assert.AreEqual(0, g.Stretch);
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

        [Test]
        public void AFightBeginsBehindTheLastGiantThatFell()
        {
            var g = new RoadGains();
            for (int i = 0; i < 4; i++)
            {
                int at = g.Stretch;
                Assert.AreEqual(System.Math.Min(i, RoadKits.Stretches.Length - 1), at);
                var f = new RoadFight(groups: RoadKits.Stretches[at], seed: 2) { Safe = true };
                f.Boss.Hp = 1;
                f.Boss.X = 520;
                Run(f, 20);
                Assert.IsTrue(f.Won);
                Assert.AreEqual(f.Foes.Sum(e => e.Of.Paper), f.Paper, "all of them leave their paper");
                g.Bank(f, at);
            }
        }

        // --- Between two fights ---

        [Test]
        public void TheOnesBehindCloseUpOnTheWay()
        {
            const double apart = RoadScreen.Apart;
            var f = new RoadFight(seed: 4, apart: apart) { Safe = true };
            for (int i = 0; i < 3; i++) Assert.AreEqual(RoadFight.Start - i * apart, f.Heroes[i].X, 1e-6);
            Run(f, 2.5);
            for (int i = 1; i < 3; i++) Assert.AreEqual(RoadFight.Gap * i, f.Heroes[0].X - f.Heroes[i].X, 13, "hero " + i);
        }

        [Test]
        public void MadeStrongerWhileTheyStandHeSetsOutWithIt()
        {
            var waits = new RoadFight(seed: 5);
            waits.Stronger(Fire, 2);
            var made = new RoadFight(seed: 5, steps: Made(0, 2, 0));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(made.Heroes[i].Steps, waits.Heroes[i].Steps);
                Assert.AreEqual(made.Heroes[i].Might, waits.Heroes[i].Might, 1e-9);
                Assert.AreEqual(made.Heroes[i].Hp, waits.Heroes[i].Hp, 1e-9);
                Assert.AreEqual(made.Heroes[i].MaxHp, waits.Heroes[i].MaxHp, 1e-9);
            }
            waits.Step(1 / 60.0);
            double hp = waits.Heroes[0].MaxHp;
            waits.Stronger(Stone, 3);
            Assert.AreEqual(hp, waits.Heroes[0].MaxHp, "once they walk it is the next fight's");
        }

        [Test]
        public void HowFarHeGotIsKeptUntilTheGiantFalls()
        {
            var g = new RoadGains();
            RoadFight Try(double bossLeft, bool awake)
            {
                var f = new RoadFight(groups: RoadKits.Stretches[g.Stretch], seed: 6, steps: g.Steps);
                f.Boss.Awake = awake;
                f.Boss.Hp = f.Boss.MaxHp * bossLeft;
                return f;
            }
            g.Bank(Try(1, false), 0);
            Assert.AreEqual(0, g.Far, 1e-9);
            var half = Try(1, false);
            half.Heroes[0].X = (RoadFight.Start + half.End) / 2;
            Assert.AreEqual(.5, half.Reached, 1e-9, "half of the way");
            g.Bank(half, 0);
            Assert.AreEqual(.5, g.Far, 1e-9);
            g.Bank(Try(.45, true), 0);
            Assert.AreEqual(1.55, g.Far, 1e-9, "45 % of him were left");
            g.Bank(Try(.8, true), 0);
            Assert.AreEqual(1.55, g.Far, 1e-9, "the best try stays");
            var won = Try(1, false);
            won.Safe = true;
            won.Boss.Hp = 1;
            won.Boss.X = 520;
            Run(won, 20);
            Assert.IsTrue(won.Won);
            g.Bank(won, 0);
            Assert.AreEqual(0, g.Far, "the next giant is a new way");
            Assert.AreEqual(1, g.Giants);
            g.Giants = 2;
            g.Bank(Try(.5, true), 1);
            Assert.AreEqual(0, g.Far, "both are down: there is nobody left to come nearer to");
        }
    }
}
