using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Shield bearers (2026-12-23, the second critic: "you need not think"): one bigger monster of a wave that only a piece of
    // three joined blocks gets through (Rules/MaskClimb.Shield.cs).
    public sealed class MaskClimbShieldTests
    {
        [SetUp] public void On() => NewFight.On();
        [TearDown] public void Off() => NewFight.Off();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static void Whole(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = 1000; }

        // The crowd stands in the light, and one bigger monster behind a shield is the nearest of them, too tough to fall.
        static (MaskClimb c, Foe one) Bearing(int[] worn = null, int seed = 4)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = worn ?? new[] { Storm, Fire, Dead }, Twists = NoTwist });
            c.StartNow();
            for (float t = 0; t < 5; t += .02f) { Whole(c); c.Advance(.02f, false); }
            c.Events.Clear();
            var one = c.Pack.First(e => !e.Small);
            c.Pack.RemoveAll(e => !e.Small && e != one);
            one.X = 520; one.Enter = 0; one.Delay = 0; one.Hp = one.Full = 100000; one.Armored = true;
            foreach (var e in c.Pack) if (e.Small) e.X = System.Math.Max(e.X, 640);
            Assert.AreEqual(ShieldNeeds, one.Needs);
            return (c, one);
        }

        static List<(Effect what, Foe who)> Land(MaskClimb c, Foe keep = null, int least = 10)
        {
            var seen = new List<(Effect, Foe)>();
            for (int i = 0; i < 600 && (i < least || c.Shots.Count > 0); i++)
            {
                Whole(c);
                if (keep != null) keep.X = 520;
                c.Advance(.01f, false);
                foreach (var e in c.Events) seen.Add((e.effect, e.foe));
                c.Events.Clear();
            }
            return seen;
        }

        [Test]
        public void APairClangsOffOnceAndLeapsOn()
        {
            var (c, one) = Bearing();
            c.LayRow(Fire, Fire, Dead, Storm);
            int says = c.HitsAt(0);
            Assert.IsTrue(c.Play(0));
            var seen = Land(c, one);
            Assert.AreEqual(1, seen.Count(e => e.what == Effect.Bounce && e.who == one), "one clang a shot");
            Assert.IsTrue(one.Armored);
            Assert.AreEqual(one.Full, one.Hp);
            Assert.GreaterOrEqual(c.HitsMade, says / 2, "the others get the rest");
            Assert.Greater(c.Felled, 0);
        }

        [Test]
        public void ThreeJoinedBreakItAndGoOnStriking()
        {
            var (c, one) = Bearing();
            c.LayRow(Fire, Fire, Fire, Storm);
            Assert.IsTrue(c.Play(0));
            var seen = Land(c, one);
            Assert.IsFalse(one.Armored);
            Assert.AreEqual(1, seen.Count(e => e.what == Effect.Crack && e.who == one));
            Assert.AreEqual(0, seen.Count(e => e.what == Effect.Bounce && e.who == one));
            Assert.Less(one.Hp, one.Full);
        }

        [Test]
        public void NothingSmallerGetsThrough([Range(0, Kinds - 1)] int kind)
        {
            // Blasts, burns, bolts, spikes, thrown bodies: whatever a mask leaves behind it, the shield holds.
            int[] worn = { kind, kind == Fire ? Dead : Fire, kind == Storm ? Dead : Storm };
            var (c, one) = Bearing(worn);
            for (int n = 0; n < 12 && c.State == Phase.Fighting; n++)
            {
                if (n % 2 == 0) c.LayRow(kind, worn[1], worn[2]); else c.LayRow(kind, kind, worn[1]);
                c.Play(0);
                Land(c, one);
            }
            Assert.IsTrue(one.Armored);
            Assert.AreEqual(one.Full, one.Hp);
            Assert.IsFalse(one.Airborne);
        }

        [Test]
        public void AllOutBreaksIt()
        {
            var (c, one) = Bearing();
            Assert.IsTrue(c.CheatBigBlock());
            Assert.IsTrue(c.Play(c.BigSlot));
            // The three masks strike one after the other.
            Land(c, one, 200);
            Assert.IsFalse(one.Armored);
            Assert.Less(one.Hp, one.Full);
        }

        [Test]
        public void TheClickIsShownAsItGoes()
        {
            var (c, one) = Bearing();
            var pv = new CastPreview();
            c.LayRow(Fire, Fire, Dead, Fire, Fire, Fire);
            Assert.IsTrue(c.Preview(0, pv));
            int at = System.Array.IndexOf(pv.Hits, one, 0, pv.Count);
            Assert.GreaterOrEqual(at, 0, "a pair is shown to meet it");
            Assert.IsTrue((pv.Marks[at] & CastPreview.Mark.Bounce) != 0, "and to clang off");
            Assert.IsTrue(c.Preview(3, pv));
            at = System.Array.IndexOf(pv.Hits, one, 0, pv.Count);
            Assert.GreaterOrEqual(at, 0);
            Assert.IsTrue((pv.Marks[at] & CastPreview.Mark.Bounce) == 0, "three go through");
        }

        [Test]
        public void ThreeAlreadyFlyingOpenItForThePairBehindThem()
        {
            // The preview counts on what shots in the air will have broken by then.
            var (c, one) = Bearing();
            c.LayRow(Fire, Fire, Fire, Dead, Dead, Storm);
            Assert.IsTrue(c.Play(0));
            c.Advance(.01f, false);
            var pv = new CastPreview();
            Assert.IsTrue(c.Preview(0, pv));
            int at = System.Array.IndexOf(pv.Hits, one, 0, pv.Count);
            if (at >= 0) Assert.IsTrue((pv.Marks[at] & CastPreview.Mark.Bounce) == 0);
        }

        [Test]
        public void TheyComeByClimbAndFloorAndNeverAsTheBoss()
        {
            for (int seed = 0; seed < 6; seed++)
                for (int tier = 1; tier <= 3; tier++)
                {
                    var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, tier, 1, false, seed);
                    for (int f = 1; f <= Last; f++)
                    {
                        Assert.AreEqual(Waves * Shields[tier - 1][f - 1], c.ArmouredOn(f), $"climb {tier}, floor {f}");
                        Assert.IsFalse(c.ArmouredBoss(f));
                    }
                }
            Assert.AreEqual(0, Shields[0][0], "the first floor of all teaches the click alone");
        }

        [Test]
        public void TheRowSaysWhichBlockToTakeOut()
        {
            var (c, _) = Bearing();
            c.LayRow(Fire, Dead, Fire, Fire, Storm, Fire, Dead);
            Assert.AreEqual(2, c.Longest);
            Assert.AreEqual(1, c.JoinFor(3), "the skull goes: three fires join");
            c.LayRow(Fire, Dead, Fire, Storm, Dead);
            Assert.AreEqual(-1, c.JoinFor(3));
            Assert.AreEqual(1, c.JoinFor(2));
        }

        // --- What a boss gives, and what was passed over ---

        // A run stood at the end of climb `tier`, won.
        static MaskClimb WonBoss(int tier, int seed = 7)
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, tier, Last, false, seed);
            c.StartNow();
            for (int i = 0; i < 40000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) if (e.Visible) { e.Armored = false; e.Hp = System.Math.Min(e.Hp, 1); }
                Whole(c);
                if (i % 40 == 0) c.Play(0);
                c.Advance(.02f, false);
                c.Events.Clear();
            }
            Assert.AreEqual(Phase.Won, c.State);
            return c;
        }

        [Test]
        public void TheBosssMaskTakesAnotherOnesPlaceAndItsLevel()
        {
            var c = WonBoss(1);
            c.Levels[Fire] = 3;
            Assert.IsFalse(c.TradeIn(Dead, 0), "one he wears already");
            Assert.IsTrue(c.TradeIn(Thorn, 1));
            CollectionAssert.AreEqual(new[] { Storm, Thorn, Dead }, c.Onward);
            CollectionAssert.AreEqual(new[] { Storm, Fire, Dead }, c.Worn, "this climb's own three stay");
            Assert.AreEqual(3, c.Levels[Thorn]);
            Assert.IsTrue(c.TradeIn(Thorn, 1), "the same again takes it back");
            CollectionAssert.AreEqual(new[] { Storm, Fire, Dead }, c.Onward);
            Assert.AreEqual(1, c.Levels[Thorn]);
            Assert.IsTrue(c.TradeIn(Thorn, 2));
            Assert.IsTrue(c.TradeIn(Thorn, 1), "straight to another place");
            CollectionAssert.AreEqual(new[] { Storm, Thorn, Dead }, c.Onward);
            // The fusion after it is of the three he goes on with.
            Assert.IsTrue(c.DealSpoils());
            Assert.IsTrue(c.Offer.All(o => o.IsFuse && o.Kind != Fire && o.Other != Fire));
            Assert.IsFalse(c.TradeIn(Thorn, 0), "too late now");
            Assert.IsTrue(c.TakeSpoil(0));
            var next = c.After();
            CollectionAssert.AreEqual(new[] { Storm, Thorn, Dead }, next.Worn);
            var on = new MaskClimb(3, next);
            Assert.AreEqual(3, on.Levels[Thorn]);
            Assert.IsTrue(on.IsFused(Storm) && on.IsFused(Thorn));
        }

        [Test]
        public void AFusedMaskPassesItsPartOn()
        {
            var c = WonBoss(2);
            Assert.IsTrue(c.Worn.Count(c.IsFused) == 2);
            int slot = System.Array.FindIndex(c.Worn.ToArray(), k => c.IsFused(k)), partner = c.PartnerOf(c.Worn[slot]);
            Assert.IsTrue(c.TradeIn(Frost, slot));
            var on = new MaskClimb(3, c.After());
            Assert.IsTrue(on.IsFused(Frost) && on.IsFused(partner));
        }

        [Test]
        public void ARunLeftBeforeItsFusionIsAskedAgainAtTheNextStop()
        {
            var c = WonBoss(1);
            var next = c.After();
            Assert.Less(next.Kept.FuseA, 0);
            var on = new MaskClimb(3, next);
            on.StartNow();
            for (int i = 0; i < 40000 && on.State == Phase.Fighting; i++)
            {
                foreach (var e in on.Pack) if (e.Visible) { e.Armored = false; e.Hp = System.Math.Min(e.Hp, 1); }
                Whole(on);
                if (i % 40 == 0) on.Play(0);
                on.Advance(.02f, false);
                on.Events.Clear();
            }
            Assert.AreEqual(Phase.Choosing, on.State);
            Assert.IsTrue(on.Offer.Count == 3 && on.Offer.All(o => o.IsFuse));
            Assert.IsTrue(on.Pick(1));
            Assert.AreEqual(2, on.Worn.Count(on.IsFused));
        }

        [Test]
        public void NoSingleThrowsAnybodyUp([Range(0, Kinds - 1)] int kind)
        {
            var (c, one) = Bearing(new[] { kind, kind == Fire ? Dead : Fire, kind == Storm ? Dead : Storm });
            one.Armored = false;
            for (int n = 0; n < 4; n++)
            {
                c.LayRow(kind, kind == Fire ? Dead : Fire);
                var pv = new CastPreview();
                Assert.IsTrue(c.Preview(0, pv));
                for (int i = 0; i < pv.Count; i++) Assert.IsTrue((pv.Marks[i] & (CastPreview.Mark.Lift | CastPreview.Mark.Smash)) == 0);
                Assert.IsTrue(c.Play(0));
                Land(c, one);
                Assert.IsFalse(one.Airborne);
            }
        }
    }
}
