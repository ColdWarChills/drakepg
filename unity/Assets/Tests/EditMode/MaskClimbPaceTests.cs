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

        [Test]
        public void BlocksSleepWhileNobodyIsInTheLightAndNoneIsWasted([Values(1, 2, 3)] int tier)
        {
            var c = Climb(5, tier, Bow, Fire, Dead);
            Assert.IsFalse(c.Asleep, "a climb opens with the first few in the light");
            foreach (var e in c.Pack) if (e.X < Lit + 200) e.Hp = 0;
            for (int i = 0; i < 50 && !c.Asleep; i++) Step(c);
            Assert.IsTrue(c.Asleep, "they fell, the next wave is on its way");
            int had = c.Row.Count;
            Assert.IsFalse(c.Play(0));
            Assert.AreEqual(had, c.Row.Count, "the click cost nothing");
            float slept = 0;
            for (; slept < 20 && c.Asleep; slept += .02f) Step(c);
            Assert.That(slept, Is.InRange(.5f, 8f), "they walk in, and not for long");
            Assert.IsTrue(c.Play(0));
        }

        [Test]
        public void BlocksComeSlowerInTheFightThanWhileTheySleep()
        {
            var c = Climb(5, 1, Bow, Fire, Dead);
            foreach (var e in c.Pack) if (e.X < Lit + 200) e.Hp = 0;
            for (int i = 0; i < 50 && !c.Asleep; i++) Step(c);
            c.LayRow(Bow);
            float asleep = 0;
            while (c.Asleep && c.Row.Count < 2 && asleep < 9) { Step(c, .01f); asleep += .01f; }
            Assert.Less(asleep, c.DrawPeriod * .75f, "the row fills while they walk in");
            Assert.GreaterOrEqual(c.DrawPeriod, .9f, "about one block for each click");
        }

        [Test]
        public void ThornsBlocksGrowIntoAThreeByThemselves()
        {
            var c = Climb(5, 2, Bow, Fire, Thorn);
            for (int i = 0; i < 400 && c.Asleep; i++) Step(c);
            c.LayRow(Bow, Thorn, Fire);
            Assert.AreEqual(1, c.Span(1));
            float t = 0;
            for (; t < 12 && c.Span(1) < 3; t += .01f) Step(c, .01f);
            Assert.AreEqual(3, c.Span(1), "one became three");
            Assert.AreEqual(2 * SproutEvery, t, .1f);
            Assert.AreEqual(1, c.Span(0), "nobody else's grows");
            Assert.AreEqual(Fire, c.Row[4].Kind, "the one behind it only moves up");
            for (int i = 0; i < 400; i++) Step(c, .01f);
            Assert.AreEqual(3, c.Row.Skip(1).TakeWhile(b => b.Kind == Thorn).Count(), "no longer than a three");
        }

        [Test]
        public void ABrokenThornGrowsNothing()
        {
            var c = Climb(5, 2, Bow, Fire, Thorn);
            for (int i = 0; i < 400 && c.Asleep; i++) Step(c);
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
            for (int i = 0; i < 400 && c.Asleep; i++) Step(c);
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

        // Floor 3 runs straight on from floor 2 and keeps the row, so "Full hand" said "a full row" and nothing came.
        [Test]
        public void AFullHandFloorFillsTheRowOnceAndThenBlocksComeAsEver()
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Run = true,
                Twists = new[] { ClimbTwist.None, ClimbTwist.FullHand, ClimbTwist.None } });
            c.StartNow();
            for (int i = 0; i < 9000 && c.Floor < 3; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.LayRow(Bow, Fire);
                Step(c, .05f);
            }
            Assert.AreEqual(3, c.Floor);
            Assert.AreEqual(ClimbTwist.FullHand, c.CurrentTwist);
            c.LayRow(Bow, Fire);
            float t = 0;
            for (; t < 5 && c.Row.Count < Slots; t += .01f) Step(c, .01f);
            Assert.AreEqual(Slots, c.Row.Count);
            Assert.Less(t, 1.5f, "it fills up before his eyes");
            c.LayRow(Bow, Fire);
            for (t = 0; t < 1.5f; t += .01f) Step(c, .01f);
            Assert.Less(c.Row.Count, 6, "once");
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
