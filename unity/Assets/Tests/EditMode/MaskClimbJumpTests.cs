using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The fight of the night of 2026-12-22: a block says its hits and makes exactly those, they leap from foe to foe and none
    // is lost while somebody stands, they fill the big block, a boss stops at two marks of its bar, and a run has one choice
    // of three nine times over (Rules/MaskClimb.Jumps.cs, .Fuse.cs, .Boss.cs, .Growth.cs).
    public sealed class MaskClimbJumpTests
    {
        [SetUp] public void On() => NewFight.On();
        [TearDown] public void Off() => NewFight.Off();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int seed, int tier = 1, bool run = false, int[] worn = null)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Storm, Fire, Dead }, Twists = NoTwist, Run = run });
            c.StartNow();
            return c;
        }

        static void Whole(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = 1000; }

        // Until the crowd stands in the light.
        static void Arrive(MaskClimb c, float seconds = 5)
        {
            for (float t = 0; t < seconds; t += .02f) { Whole(c); c.Advance(.02f, false); }
            c.Events.Clear();
        }

        // Until every shot has landed: the hits made.
        static int Land(MaskClimb c, List<(Effect what, Foe who, int amount)> seen = null)
        {
            int before = c.HitsMade;
            for (int i = 0; i < 600 && (i < 10 || c.Shots.Count > 0); i++)
            {
                Whole(c);
                c.Advance(.01f, false);
                if (seen != null) foreach (var e in c.Events) seen.Add(e);
                c.Events.Clear();
            }
            Assert.AreEqual(0, c.Shots.Count, "every shot is spent");
            return c.HitsMade - before;
        }

        static void ClearFloor(MaskClimb c)
        {
            c.StartNow();
            int floor = c.Floor;
            for (int i = 0; i < 6000 && c.State == Phase.Fighting && c.Floor == floor; i++)
            {
                foreach (var e in c.Pack) { e.Past = MostMarks; e.Guard = 0; e.Hp = 0; }
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
        }

        [Test]
        public void ABlockMakesTheHitsItSays([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var c = Climb(seed);
            Arrive(c);
            int says = c.HitsAt(0);
            Assert.Greater(says, 0);
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(says, Land(c), "the number on the block");
        }

        [Test]
        public void HitsLeapFromFoeToFoeUpTheRoad()
        {
            var c = Climb(3);
            Arrive(c);
            var show = new CastPreview();
            Assert.IsTrue(c.Preview(0, show));
            Assert.Greater(show.Count, 3, "more than a handful is struck");
            var shown = show.Hits.Take(show.Count).ToList();
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            Land(c, seen);
            var struck = seen.Where(e => e.what == Effect.Hit || e.what == Effect.Jump || e.what == Effect.Bounce).Select(e => e.who).Distinct().ToList();
            Assert.Greater(struck.Count, 3);
            // Whom the hover showed is whom it strikes, all but the odd one that was gone by then.
            Assert.GreaterOrEqual(struck.Count(shown.Contains), struck.Count - 1);
            Assert.Greater(struck.Max(e => e.X), struck.Min(e => e.X) + 100, "past the first one");
        }

        [Test]
        public void ALoneOneIsStruckOverAndOver()
        {
            var c = Climb(4);
            Arrive(c);
            var one = c.Pack.First(e => !e.Small);
            c.Pack.Clear();
            c.Pack.Add(one);
            one.X = 700; one.Enter = 0; one.Delay = 0; one.Hp = one.Full = 100000; one.Armored = false;
            int says = c.HitsAt(0);
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            Assert.AreEqual(says, Land(c, seen));
            Assert.AreEqual(says, seen.Count(e => (e.what == Effect.Hit || e.what == Effect.Jump) && e.who == one));
        }

        [Test]
        public void HitsFillTheBigBlock()
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, 1, 2, false, 5);
            c.StartNow();
            int need = (int)c.BigHitsNeeded, casts = 0;
            Arrive(c);
            while (c.BigSlot < 0 && casts++ < 60)
            {
                foreach (var e in c.Pack) if (e.Hp > 0) e.Hp = 100000;
                int made = c.HitsMade;
                float built = c.Built;
                if (c.Row.Count > 0) c.Play(0);
                Land(c);
                if (built < 1 && c.BigSlot < 0) Assert.AreEqual(System.Math.Min(1, built + (c.HitsMade - made) / (float)need), c.Built, .01f);
            }
            Assert.GreaterOrEqual(c.HitsMade, need);
            Assert.Greater(c.BigHitsNeeded, need, "the next one costs more");
        }

        [Test]
        public void ABossStopsAtTwoMarksOfItsBarAndMoves([Values(1, 2, 3)] int tier)
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, tier, Last, false, 9);
            c.StartNow();
            for (int i = 0; i < 4000 && (c.BossFoe == null || !c.BossFoe.Visible || c.BossFoe.Enter > 0); i++)
            {
                foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
            var b = c.BossFoe;
            Assert.IsNotNull(b);
            for (int mark = 1; mark <= MostMarks; mark++)
            {
                int stop = c.MarkOf(b), moves = c.MovesMade;
                Assert.AreEqual(b.Full * (MostMarks - (mark - 1)) / (MostMarks + 1), stop);
                b.Hp = stop + 1;
                var seen = new List<(Effect what, Foe who, int amount)>();
                for (int i = 0; i < 3000 && b.Guard <= 0; i++)
                {
                    foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                    if (c.Row.Count > 0 && c.Shots.Count == 0) c.Play(0);
                    Whole(c);
                    c.Advance(.01f, false);
                    seen.AddRange(c.Events);
                    c.Events.Clear();
                }
                Assert.Greater(b.Guard, 0, "its plates are shut");
                Assert.AreEqual(stop, b.Hp, "no blow takes it past the mark");
                Assert.IsTrue(seen.Any(e => e.what == Effect.Shut && e.who == b && e.amount == mark));
                for (int i = 0; i < 400 && b.Guard > 0; i++)
                {
                    if (c.Row.Count > 0 && c.Shots.Count == 0) c.Play(0);
                    Whole(c);
                    c.Advance(.01f, false);
                    c.Events.Clear();
                    Assert.AreEqual(stop, b.Hp, "nothing hurts it behind its plates");
                }
                Assert.Greater(c.MovesMade, moves, "it made its move");
                c.Shots.Clear();
                for (int i = 0; i < 200; i++) { Whole(c); c.Advance(.02f, false); c.Events.Clear(); }
            }
            Assert.AreEqual(0, c.MarkOf(b), "from here to its end nothing stops it");
        }

        [Test]
        public void ARunStopsForOneChoiceNineTimesAndNeverAfterTheSecondFloor()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var pick = new System.Random(seed);
                var run = Climb(seed, 1, true);
                int stops = 0;
                for (int act = 0; act < 3; act++)
                {
                    for (int floor = 1; floor <= Last; floor++)
                    {
                        Assert.AreEqual(floor, run.Floor);
                        ClearFloor(run);
                        if (floor == Last) Assert.IsTrue(run.DealSpoils());
                        if (floor == 2) { Assert.AreEqual(Phase.Fighting, run.State, "straight on into the third floor"); continue; }
                        Assert.AreEqual(3, run.Offer.Count);
                        foreach (var card in run.Offer) if (card.IsRow) Assert.IsTrue(RowCards.InDeck(card.Row), card.Row.ToString());
                        foreach (var card in run.Offer) Assert.IsFalse(card.Line, "no mask's own line in the deal");
                        Assert.AreEqual(act == 0 && floor == Last, run.Offer.All(o => o.IsFuse), "the first boss lets two masks be fused");
                        stops++;
                        int at = pick.Next(3);
                        if (floor < Last) Assert.IsTrue(run.Pick(at)); else Assert.IsTrue(run.TakeSpoil(at));
                        Assert.IsFalse(run.Doors.Count > 0, "no doors");
                    }
                    if (act < 2) { run = new MaskClimb(pick.Next(), run.After()); run.StartNow(); }
                }
                Assert.AreEqual(9, stops);
            }
        }

        [Test]
        public void TwoFusedMasksJoinInTheRowAndStayFused()
        {
            var run = Climb(11, 1, true);
            for (int floor = 1; floor <= Last; floor++)
            {
                ClearFloor(run);
                if (floor != 2 && floor < Last) Assert.IsTrue(run.Pick(0));
            }
            Assert.IsTrue(run.DealSpoils());
            int a = run.Offer[0].Kind, b = run.Offer[0].Other;
            Assert.IsTrue(run.TakeSpoil(0));
            run = new MaskClimb(3, run.After());
            run.StartNow();
            Assert.IsTrue(run.IsFused(a) && run.IsFused(b) && run.Same(a, b));
            Assert.AreEqual(b, run.PartnerOf(a));
            int third = run.Worn.First(k => k != a && k != b);
            Assert.IsFalse(run.Same(a, third));
            // Somewhere along the climb a piece holds blocks of both.
            bool mixed = false;
            for (int i = 0; i < 3000 && !mixed; i++)
            {
                for (int k = 0; k + 1 < run.Row.Count; k++) mixed |= run.Span(k) > 1 && run.Row[k].Kind != run.Row[k + 1].Kind;
                Whole(run);
                run.Advance(.02f, false);
                run.Events.Clear();
                if (run.Row.Count > 7) run.Play(0);
            }
            Assert.IsTrue(mixed, "a piece of both");
        }
    }
}
