using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The slower fight of 2026-12-23, his words after playing: "monsters should come from further away, blocks come in slower,
    // unless block generator mask", "I can't distinguish any reason behind blocks", "I don't know what masks do yet and i'm
    // introduced to these things".
    public sealed class MaskClimbPaceTests
    {
        [SetUp] public void On() => NewFight.On();
        [TearDown] public void Off() => NewFight.Off();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int seed, int tier, params int[] worn)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn, Twists = NoTwist, Run = true });
            c.StartNow();
            return c;
        }

        static void Step(MaskClimb c, float dt = .02f)
        {
            foreach (int k in c.Worn) if (!c.Broken(k)) c.Masks[k] = 1000;
            c.Advance(dt, false);
            c.Events.Clear();
        }

        // Nobody in the light: the first few of a floor fell and the next ones are still far out in the dark.
        static void Clear(MaskClimb c)
        {
            foreach (var e in c.Pack) if (e.X < Lit + 260) e.Hp = 0;
            for (int i = 0; i < 100 && !c.Quiet; i++) Step(c);
            Assert.IsTrue(c.Quiet, "they fell, the next ones are on their way");
        }

        // "Waiting for cards suck, I start play, I can start pressing cards/blocks" (2026-12-23).
        [Test]
        public void ABlockMayBePressedAtEveryMomentAndItsShotWaitsForTheFirstToCome([Values(1, 2, 3)] int tier)
        {
            var c = Climb(5, tier, Bow, Fire, Dead);
            Assert.IsTrue(c.CanPlay, "from the first moment on");
            Clear(c);
            Assert.IsTrue(c.CanPlay);
            c.LayRow(Fire, Fire, Bow, Dead);
            int hits = c.HitsAt(0);
            Assert.IsTrue(c.Play(0), "with nobody there too");
            var shot = c.Shots[0];
            for (int i = 0; i < 150 && shot.Hung <= 0; i++) Step(c, .01f);
            Assert.Greater(shot.Hung, 0, "it waits");
            Assert.AreEqual(HangAt, shot.X, .01f, "at the light's end");
            Assert.AreEqual(hits, shot.Left, "with every hit it had");
            int struck = -1;
            for (int i = 0; i < 900 && shot.Landed == 0; i++)
            {
                Step(c, .01f);
                if (shot.To != null && struck < 0) struck = c.Pack.IndexOf(shot.To);
            }
            Assert.AreEqual(1, shot.Landed, "the first one in gets it");
            Assert.That(shot.At.X, Is.InRange(HangAt - 60, Lit), "right at the light's end");
        }

        [Test]
        public void TheRowIsNeverEmptyForLong()
        {
            var c = Climb(5, 1, Bow, Fire, Dead);
            c.LayRow(Bow, Bow, Bow);
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(0, c.Row.Count);
            float t = 0;
            for (; c.Row.Count == 0 && t < 5; t += .01f) Step(c, .01f);
            Assert.Less(t, c.DrawPeriod * .55f, "a low row fills twice as quick");
            Assert.GreaterOrEqual(c.DrawPeriod, .9f, "about one block for each click");
        }

        [Test]
        public void ThornsBlocksGrowIntoAThreeByThemselves()
        {
            var c = Climb(5, 2, Bow, Fire, Thorn);
            for (int i = 0; i < 400 && c.Quiet; i++) Step(c);
            c.LayRow(Bow, Thorn, Fire);
            Assert.AreEqual(1, c.Span(1));
            // Nothing falls meanwhile: a full row has no room to grow in, and nobody clicks here. Nor does a mask break.
            void Whole() { foreach (int k in c.Worn) c.Masks[k] = c.Full(k); Step(c, .01f); }
            float beat = DrawBeat;
            try
            {
                DrawBeat = 100;
                float t = 0;
                for (; t < 12 && c.Span(1) < 3; t += .01f) Whole();
                Assert.AreEqual(3, c.Span(1), "one became three");
                Assert.AreEqual(2 * SproutEvery, t, .1f);
                Assert.AreEqual(1, c.Span(0), "nobody else's grows");
                Assert.AreEqual(Fire, c.Row[4].Kind, "the one behind it only moves up");
                for (int i = 0; i < 400; i++) Whole();
                Assert.AreEqual(3, c.Row.Skip(1).TakeWhile(b => b.Kind == Thorn).Count(), "no longer than a three");
            }
            finally { DrawBeat = beat; }
        }

        [Test]
        public void ABrokenThornGrowsNothing()
        {
            var c = Climb(5, 2, Bow, Fire, Thorn);
            for (int i = 0; i < 400 && c.Quiet; i++) Step(c);
            c.LayRow(Thorn, Fire);
            c.Masks[Thorn] = 0;
            for (int i = 0; i < 500; i++) Step(c, .01f);
            Assert.AreEqual(1, c.Row.Count(b => b.Kind == Thorn));
            Assert.Less(c.GrowAt, 0, "and nothing says it would");
        }

        [Test]
        public void ACastOfAnotherMaskDoesNotStopTheGrowing()
        {
            var c = Climb(5, 2, Bow, Fire, Thorn);
            for (int i = 0; i < 400 && c.Quiet; i++) Step(c);
            foreach (var e in c.Pack) e.Hp = e.Full = 100000;
            c.LayRow(Bow, Thorn, Fire);
            for (float t = 0; t < SproutEvery * .8f; t += .01f) Step(c, .01f);
            float share = c.GrowShare;
            Assert.Greater(share, .7f);
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(0, c.GrowAt, "the same piece, one place to the left");
            Step(c, .01f);
            Assert.GreaterOrEqual(c.GrowShare, share);
        }

        // The lost screen's answer (Fx/MaskClimbLoss.cs): how many clicks were lone blocks of a mask best joined, and what one
        // makes beside what the joined ones make. They must be the numbers he saw on the row.
        [Test]
        public void LoneClicksAreCountedAndTheirPriceIsWhatTheRowSays()
        {
            var c = Climb(5, 2, Bow, Fire, Dead);
            for (int i = 0; i < 400 && c.Quiet; i++) Step(c);
            foreach (var e in c.Pack) e.Hp = e.Full = 100000;
            void Click(params int[] row)
            {
                c.LayRow(row);
                Assert.IsTrue(c.Play(0));
                for (int i = 0; i < 60; i++) Step(c);
            }
            c.LayRow(Fire, Bow);
            Assert.AreEqual(c.HitsAt(0), c.HitsAlone(Fire));
            c.LayRow(Fire, Fire, Fire, Bow);
            Assert.AreEqual(c.HitsAt(0), c.HitsAtBest(Fire, c.Levels[Fire]));
            Assert.Greater(c.HitsAtBest(Fire, c.Levels[Fire]), 5 * c.HitsAlone(Fire));
            Click(Dead, Bow);
            Assert.AreEqual(0, c.Lone[Dead], "a Necromancer is best alone");
            Assert.IsFalse(c.MostlyLone);
            Click(Fire, Bow);
            Assert.AreEqual(1, c.Lone[Fire]);
            Assert.IsTrue(c.MostlyLone, "one of two");
            Click(Fire, Fire, Fire, Bow);
            Click(Bow, Bow, Bow, Fire);
            Assert.AreEqual(1, c.Lone[Fire] + c.Lone[Bow], "joined ones are not lone");
            Assert.IsFalse(c.MostlyLone, "one of four");
        }

        // The row fills by itself while they walk in, so a floor that only fills it would say a name and do nothing.
        [Test]
        public void NoFloorOfARunOnlyFillsTheRow()
        {
            int ruled = 0;
            for (int seed = 0; seed < 60; seed++)
                for (int tier = 1; tier <= 3; tier++)
                {
                    var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Run = true });
                    for (int f = 1; f <= Last; f++)
                    {
                        Assert.AreNotEqual(ClimbTwist.FullHand, c.TwistOf(f), $"seed {seed}, climb {tier}, floor {f}");
                        if (c.TwistOf(f) != ClimbTwist.None) ruled++;
                    }
                }
            Assert.Greater(ruled, 200, "the other rules are still drawn");
        }

        // The end panel said "NEXT CARD" after the very first boss, two climbs before a card can be dealt.
        [Test]
        public void NoCardIsKnownBeforeTheThirdClimb()
        {
            for (int acts = 0; acts < 5; acts++)
            {
                var kept = new ClimbKept { Acts = acts, Levels = Enumerable.Repeat(1, Kinds).ToArray() };
                var c = new MaskClimb(5, new ClimbSetup { Tier = acts % 3 + 1, Worn = new[] { Bow, Fire, Dead }, Run = true, Kept = kept });
                Assert.AreEqual(acts >= 2, c.CardsKnown, $"{acts} climbs behind him");
            }
        }

        // Climb 1 only shows: the mask he used most rises a level by itself after the first and the third floor.
        [Test]
        public void InTheFirstClimbTheMostUsedMaskRisesByItself()
        {
            var c = Climb(5, 1, Bow, Fire, Dead);
            for (int floor = 1; floor < Last; floor++)
            {
                for (int i = 0; i < 60000 && c.Floor == floor; i++)
                {
                    Assert.AreNotEqual(Phase.Choosing, c.State, "nothing to choose");
                    if (c.CanPlay && c.Shots.Count == 0) { c.LayRow(Fire, Fire, Fire); c.Play(0); }
                    Step(c, .05f);
                    if (i > 300) foreach (var e in c.Pack) { e.Armored = false; e.Hp = System.Math.Min(e.Hp, 1); }
                }
                Assert.AreEqual(floor + 1, c.Floor);
                Assert.AreEqual(floor == 1 ? 2 : floor == 2 ? 2 : 3, c.Levels[Fire], $"after floor {floor}");
            }
            CollectionAssert.AreEqual(new[] { Fire, Fire }, c.Raised);
            Assert.AreEqual(1, c.Levels[Bow]);
        }
    }
}
