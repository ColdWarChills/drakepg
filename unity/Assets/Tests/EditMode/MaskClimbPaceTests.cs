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

        // The lost screen's answer (Fx/MaskClimbLoss.cs): how many clicks were lone blocks of a mask best joined, and what one
        // makes beside what the joined ones make. They must be the numbers he saw on the row.
        [Test]
        public void LoneClicksAreCountedAndTheirPriceIsWhatTheRowSays()
        {
            var c = Climb(5, 2, Bow, Fire, Dead);
            for (int i = 0; i < 400 && c.Asleep; i++) Step(c);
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

        // The row fills by itself while it sleeps, so a floor that only fills it would say a name and do nothing.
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
