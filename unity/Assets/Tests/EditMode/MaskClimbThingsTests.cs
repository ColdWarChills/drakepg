using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Things on the road (2026-12-23, his "Some masks should have like setup skills, where I place something if used a certain
    // block count"): MaskClimb.Things.cs.
    public sealed class MaskClimbThingsTests
    {
        [SetUp] public void On() => NewFight.On();
        [TearDown] public void Off() => NewFight.Off();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int tier, params int[] worn)
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = tier, Worn = worn, Twists = NoTwist, Run = true });
            c.StartNow();
            return c;
        }

        static void Step(MaskClimb c, float dt = .01f)
        {
            foreach (int k in c.Worn) if (!c.Broken(k)) c.Masks[k] = 1000;
            c.Advance(dt, false);
            c.Events.Clear();
        }

        // Everybody gone but one small one, at lane x and hard to fell, and the thing standing.
        static Foe One(MaskClimb c, float x, bool small = true)
        {
            Foe one = null;
            foreach (var e in c.Pack)
                if (one == null && e.Small == small && !e.Boss && !e.Armored && c.RoadOf(e) == 0) one = e;
                else e.X = 6000 + e.Id * 40;
            Assert.IsNotNull(one, "there is one");
            one.X = x;
            one.Hp = one.Full = 100000;
            one.Delay = 0;
            c.Pack.Sort((a, b) => a.X.CompareTo(b.X));
            return one;
        }

        static Thing Left(MaskClimb c, int kind, int blocks)
        {
            c.LayRow(Enumerable.Repeat(kind, blocks).ToArray());
            Assert.IsTrue(c.Play(0));
            c.Shots.Clear();
            var t = c.Things.FirstOrDefault(o => o.Kind == kind);
            for (int i = 0; t != null && !t.Stands && i < 60; i++) Step(c);
            return t;
        }

        [Test]
        public void EachOfTheFourLeavesItsOwnAtItsNumberOfBlocks([Values(Fire, Thorn, Storm, Frost)] int kind)
        {
            int need = LeavesAt(kind);
            Assert.AreEqual(BestOf[kind], need, "at the size it is best in, so there is one number to know");
            var c = Climb(1, Bow, kind, Dead);
            if (need > 1) { c.LayRow(Enumerable.Repeat(kind, need - 1).ToArray()); Assert.IsTrue(c.Play(0)); }
            Assert.IsEmpty(c.Things, "one block short leaves nothing");
            c.LayRow(Enumerable.Repeat(kind, need).ToArray());
            var see = new CastPreview();
            Assert.IsTrue(c.Preview(0, see));
            Assert.AreEqual(kind, see.Leaves, "and it is shown before the click");
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(1, c.Things.Count);
            var t = c.Things[0];
            Assert.IsFalse(t.Stands, "it is thrown there first");
            for (int i = 0; i < 40; i++) Step(c);
            Assert.IsTrue(t.Stands);
            float left = t.Left;
            for (int i = 0; i < 100; i++) Step(c);
            Assert.Less(t.Left, left);
            c.LayRow(Enumerable.Repeat(kind, need).ToArray());
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(1, c.Things.Count, "the same again makes it new");
            Assert.AreEqual(t.Full, t.Left, .01f);
        }

        [Test]
        public void TheOthersLeaveNothing([Values(Bow, Dead, Stone, Shell, Ram, Fang)] int kind)
        {
            var c = Climb(1, Fire, kind, Thorn);
            c.LayRow(kind, kind, kind);
            Assert.IsTrue(c.Play(0));
            Assert.IsEmpty(c.Things);
        }

        [Test]
        public void WhoWalksThroughTheFireBurns()
        {
            var c = Climb(1, Bow, Fire, Dead);
            var t = Left(c, Fire, 3);
            int others = t.Caught;
            var e = One(c, t.X + ThingHalf(Fire) + 40);
            for (int i = 0; i < 20; i++) Step(c);
            Assert.AreEqual(0, e.Burn, "not yet");
            for (int i = 0; i < 90; i++) Step(c);
            Assert.Greater(e.Burn, 0);
            Assert.Less(e.Hp, 100000);
            Assert.GreaterOrEqual(e.Heat, SmallHp, "one of a pack falls to one tick");
            Assert.AreEqual(others + 1, t.Caught);
        }

        [Test]
        public void TheHedgeHoldsThemUpAndMoreOfThemTreadItDownSooner()
        {
            float Holds(int many)
            {
                var c = Climb(1, Bow, Thorn, Dead);
                var t = Left(c, Thorn, 3);
                var e = One(c, t.X + 200);
                int n = 1;
                foreach (var o in c.Pack) if (o != e && o.Small && n < many) { o.X = t.X + 200; o.Hp = o.Full = 100000; o.Delay = 0; n++; }
                float held = 0;
                for (; held < 30 && c.Things.Contains(t); held += .01f) { Step(c); if (e.X < t.X) Assert.Fail("somebody walked through it"); }
                for (int i = 0; i < 200; i++) Step(c);
                Assert.Less(e.X, t.X, "it is gone: they walk on");
                return held;
            }
            float alone = Holds(1), crowd = Holds(8);
            Assert.Greater(alone, 5);
            Assert.Less(crowd, alone * .8f);
            Assert.Greater(crowd, 3);
        }

        [Test]
        public void TheCloudStrikesAgainAndAgain()
        {
            var c = Climb(1, Bow, Storm, Dead);
            c.LayRow(Storm, Storm);
            Assert.AreEqual(0, c.Pack.Count(e => e.Hp <= 0));
            Assert.IsTrue(c.Play(0));
            Assert.IsFalse(c.Events.Any(e => e.effect == Effect.Bolt), "none at the click itself");
            c.Shots.Clear();
            var one = One(c, 1100);
            int bolts = 0;
            for (int i = 0; i < 500; i++)
            {
                one.X = 1100;
                c.Advance(.01f, false);
                bolts += c.Events.Count(e => e.effect == Effect.Bolt && e.foe == one);
                c.Events.Clear();
            }
            Assert.That(bolts, Is.InRange(3, 4), "one every second and a half");
        }

        [Test]
        public void OnTheIceTheyCreepAndStayColdAfter()
        {
            float Way(bool ice)
            {
                var c = Climb(1, Bow, Frost, Dead);
                var t = Left(c, Frost, 2);
                if (!ice) c.Things.Clear();
                var e = One(c, 1090 + ThingHalf(Frost) - 10);
                float from = e.X;
                for (int i = 0; i < 60; i++) Step(c);
                if (ice) Assert.Greater(e.Chill, 0);
                return from - e.X;
            }
            Assert.Less(Way(true), Way(false) * .6f);
        }

        // "place something": what is thrown through it takes it along, so an arrow through the fire burns, and the ones it leaps to.
        [Test]
        public void AShotThroughTheFireSetsAlightWhoeverItHits()
        {
            var c = Climb(1, Bow, Fire, Dead);
            var t = Left(c, Fire, 3);
            var e = One(c, t.X + 200);
            e.Speed = 0;
            c.LayRow(Bow);
            Assert.IsTrue(c.Play(0));
            var shot = c.Shots[0];
            for (int i = 0; i < 200 && shot.Landed == 0; i++) Step(c);
            Assert.AreEqual(1, shot.Landed);
            Assert.AreSame(t, shot.Passed);
            Assert.Greater(e.Burn, 0, "it stands behind the fire and burns all the same");
        }

        [Test]
        public void OnRoadsApartEachRoadHasItsOwn()
        {
            var c = Climb(2, Bow, Fire, Dead);
            Assert.IsTrue(c.TwoSided);
            foreach (int road in new[] { 0, 1 })
            {
                foreach (var e in c.Pack) e.X = 6000 + e.Id * 40;
                var near = c.Pack.First(e => c.RoadOf(e) == road);
                near.X = 1000; near.Hp = near.Full = 100000; near.Delay = 0;
                c.Pack.Sort((a, b) => a.X.CompareTo(b.X));
                c.LayRow(Fire, Fire, Fire);
                Assert.IsTrue(c.Play(0));
                c.Shots.Clear();
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, c.Things.Select(t => t.Road));
        }
    }
}
