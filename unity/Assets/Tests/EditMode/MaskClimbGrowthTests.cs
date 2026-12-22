using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // What grows between climbs: ink paid, ink spent, and what is bought reaching the next climb.
    public sealed class MaskClimbGrowthTests
    {
        // Tests of one thing at a time turn the packs and the march in the dark off (Crowd.Off, MaskClimbCrowdTests.cs).
        [TearDown] public void CrowdAgain() => Crowd.On();

        static readonly int[] Starters = { Bow, Fire, Dead };

        static ClimbSetup Plain(int depth = 1, params ClimbTwist[] twists) =>
            new ClimbSetup { Tier = 1, Worn = Starters, Depth = depth, Twists = twists.Length > 0 ? twists : null };

        static void ClearFloor(MaskClimb c)
        {
            if (c.State == Phase.Waiting) c.Play(0);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
        }

        static MaskClimb Won(int seed, ClimbSetup setup)
        {
            var c = new MaskClimb(seed, setup);
            for (int f = 1; f <= Last; f++)
            {
                ClearFloor(c);
                while (f < Last && c.State == Phase.Choosing) c.Choose(c.Worn[0]);
            }
            Assert.AreEqual(Phase.Won, c.State);
            return c;
        }

        [Test]
        public void ASetupFromNothingKeptIsTodaysClimb()
        {
            var today = new MaskClimb(3, new ClimbSetup());
            var built = new MaskClimb(3, new ClimbProgress().Setup(1, Starters));
            CollectionAssert.AreEqual(today.Pack.Select(e => (e.Hp, e.Speed, e.Source)).ToArray(), built.Pack.Select(e => (e.Hp, e.Speed, e.Source)).ToArray());
            Assert.AreEqual(today.Next, built.Next);
            Assert.AreEqual(MaxFocus, built.FocusMax);
            Assert.AreEqual(MaxHealth, built.Health);
            Assert.AreEqual(1, built.PicksLeft);
            Assert.AreEqual(ClimbTwist.None, built.TwistOf(1));
        }

        [Test]
        public void InkIsPaidOncePerClimbWonOrLost()
        {
            var p = new ClimbProgress();
            Assert.AreEqual(0, p.Finish(new MaskClimb(1)).Ink, "the old climb pays nothing");

            var lost = new MaskClimb(5, Plain(1, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None));
            ClearFloor(lost);
            Assert.IsTrue(lost.Choose(Bow));
            lost.Advance(80, false);
            Assert.AreEqual(Phase.Lost, lost.State);
            Assert.GreaterOrEqual(lost.WavesCleared, Waves);
            var r = p.Finish(lost);
            Assert.IsFalse(r.Won);
            Assert.AreEqual(ClimbGrowth.Pay(1, 1, lost.WavesCleared, 0, false, false), r.Ink);
            Assert.Greater(r.Ink, 0);
            Assert.AreEqual(r.Ink, p.Ink);
            Assert.AreEqual(0, p.Finish(lost).Ink, "paid once");
            Assert.AreEqual(r.Ink, p.Ink);

            int before = p.Ink;
            var won = Won(6, Plain());
            Assert.AreEqual(3, won.TwistsCleared);
            r = p.Finish(won);
            Assert.AreEqual(ClimbGrowth.Pay(1, 1, Last * Waves, 3, true, true), r.Ink);
            Assert.AreEqual(before + r.Ink, p.Ink);
            Assert.AreEqual(p.Ink, p.Earned);
            // A second win at the same depth pays less: no first-win ink.
            Assert.Less(p.Finish(Won(7, Plain())).Ink, r.Ink);
        }

        [Test]
        public void NothingIsBoughtWithoutTheInk()
        {
            var p = new ClimbProgress();
            Assert.IsFalse(p.BuyMask(Stone));
            Assert.IsFalse(p.Master(Bow));
            Assert.IsFalse(p.HeroStep(ClimbGrowth.Slow));
            Assert.IsFalse(p.Owns(Stone));
            Assert.IsFalse(p.Allowed(new ClimbSetup { Worn = new[] { Shell, Fire, Dead } }));

            // Every place of the town out of the dark (MaskClimbTownTests has how).
            p.Hero[ClimbGrowth.Slow] = p.Hero[ClimbGrowth.Sturdy] = 1;
            p.Owned.Add(Fang);
            p.Ink = ClimbGrowth.MaskPrice[1] - 1;
            Assert.IsFalse(p.BuyMask(Shell));
            p.Ink++;
            Assert.IsTrue(p.BuyMask(Shell));
            Assert.AreEqual(0, p.Ink);
            Assert.IsTrue(p.Owns(Shell));
            Assert.AreEqual(ClimbGrowth.MaskPrice[2], p.MaskPrice(Stone), "the next mask costs more");
            var setup = p.Setup(1, new[] { Shell, Fire, Dead });
            Assert.IsTrue(p.Allowed(setup));
            Assert.IsTrue(new MaskClimb(1, setup).Wears(Shell));

            p.Ink = 9999;
            Assert.IsFalse(p.BuyMask(Thorn), "a boss's mask is never for sale");
            Assert.IsFalse(p.BuyMask(Shell), "owned");
            Assert.IsFalse(p.Master(Thorn), "not owned");
            for (int i = 0; i < 3; i++) Assert.IsTrue(p.Master(Bow));
            Assert.IsFalse(p.Master(Bow), "three steps");
            for (int i = 0; i < 3; i++) Assert.IsTrue(p.HeroStep(ClimbGrowth.Picks));
            Assert.IsFalse(p.HeroStep(ClimbGrowth.Picks));
            // "Two upgrades" costs what mastery costs.
            Assert.AreEqual(9999 - ClimbGrowth.MasteryPrice.Sum() - ClimbGrowth.MasteryPrice.Sum(), p.Ink);
        }

        [Test]
        public void TheOldDefendStepsNowMakeEveryMaskTougher()
        {
            // A progress kept from before 2026-12-21 with "Defend sooner" bought twice: the same slot, now "Tougher masks".
            var p = new ClimbProgress();
            p.Hero[ClimbGrowth.Sturdy] = 2;
            Assert.AreEqual(1, ClimbGrowth.Sturdy);
            Assert.AreEqual(ClimbGrowth.Things, p.Hero.Length);
            Assert.AreEqual("Tougher masks", ClimbGrowth.HeroNames[ClimbGrowth.Sturdy]);
            Assert.AreEqual(ClimbGrowth.HeroPrice[2], p.HeroPrice(ClimbGrowth.Sturdy), "the next step costs what it did");
            var c = new MaskClimb(2, p.Setup(1, new[] { Stone, Fire, Dead }));
            foreach (int k in c.Worn)
            {
                Assert.AreEqual(FullOf(k) + 2 * ClimbGrowth.SturdyStep, c.Full(k));
                Assert.AreEqual(c.Full(k), c.Masks[k], "it starts whole");
            }
            Assert.AreEqual(FullOf(Stone) + FullOf(Fire) + FullOf(Dead) + 6 * ClimbGrowth.SturdyStep, c.Health);
            var none = new MaskClimb(2, new ClimbProgress().Setup(1, new[] { Stone, Fire, Dead }));
            foreach (int k in none.Worn) Assert.AreEqual(FullOf(k), none.Full(k));
        }

        [Test]
        public void MasteryAndTheHeroReachTheClimb()
        {
            var p = new ClimbProgress();
            p.Mastery[Bow] = 1;
            p.Mastery[Fire] = 2;
            p.Mastery[Dead] = 3;
            for (int i = 0; i < ClimbGrowth.Things; i++) p.Hero[i] = 3;
            var c = new MaskClimb(2, p.Setup(1, Starters));
            Assert.AreEqual(2, c.Levels[Bow]);
            Assert.AreEqual(2, c.Levels[Fire]);
            Assert.AreEqual(MaskFull + 3 * ClimbGrowth.SturdyStep, c.Full(Fire));
            Assert.AreEqual(c.Full(Fire), c.Masks[Fire]);
            Assert.AreEqual(MaskFull + 3 * ClimbGrowth.SturdyStep, c.Full(Bow));
            Assert.AreEqual(MaxFocus + 3 * ClimbGrowth.SlowStep, c.FocusMax, 1e-4);
            Assert.AreEqual(c.FocusMax, c.Focus, 1e-4);

            // Two upgrades on every floor, and masks mend more.
            ClearFloor(c);
            Assert.AreEqual(Phase.Choosing, c.State);
            c.Masks[Dead] = 1;
            Assert.IsTrue(c.Choose(Bow));
            Assert.AreEqual(Phase.Choosing, c.State, "a second pick");
            Assert.AreEqual(1, c.Masks[Dead], "no mend before the last pick");
            Assert.IsTrue(c.Choose(Bow));
            Assert.AreEqual(2, c.Floor);
            Assert.AreEqual(4, c.Levels[Bow]);
            Assert.AreEqual(1 + Mend + 3 * ClimbGrowth.MendStep, c.Masks[Dead]);

            // Levels stop at 4; a pick on a mask at 4 is still taken.
            ClearFloor(c);
            Assert.IsTrue(c.Choose(Bow));
            Assert.AreEqual(4, c.Levels[Bow]);

            // One mask's own line: Thorn's triple leaves 6 thorns, not 4.
            int Thorns(int steps)
            {
                var q = new ClimbProgress();
                q.UnlockAll();
                q.Mastery[Thorn] = steps;
                var t = new MaskClimb(4, q.Setup(1, new[] { Thorn, Fire, Dead }));
                t.StartNow();
                var lead = t.Attacker;
                Assert.IsTrue(t.CastNow(Thorn, 3));
                for (int i = 0; i < 400 && lead.Thorns == 0; i++) t.Advance(.005f, false);
                return lead.Thorns;
            }
            Assert.AreEqual(4, Thorns(2));
            Assert.AreEqual(6, Thorns(3));
        }

        [Test]
        public void DepthMakesTheClimbHarderAndPaysMore()
        {
            var shallow = new MaskClimb(8, Plain(1, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None));
            var deep = new MaskClimb(8, Plain(3, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None, ClimbTwist.SlowHands));
            Assert.AreEqual(ClimbTwist.None, shallow.TwistOf(1));
            Assert.AreEqual(ClimbTwist.SlowHands, deep.TwistOf(1));
            Assert.Greater(deep.Pack[0].Full, shallow.Pack[0].Full);
            // Depth 1 of climb 1 is eased (MaskClimb.Ease.cs); the depth step is on the uneased health.
            Assert.AreEqual((int)(shallow.Pack[0].Full / EaseHp[0] * ClimbGrowth.DepthHealth(3)), deep.Pack[0].Full, 3);
            // A drawn floor-1 twist is never a stampede.
            for (int seed = 0; seed < 40; seed++)
            {
                var d = new MaskClimb(seed, Plain(2));
                Assert.AreNotEqual(ClimbTwist.None, d.TwistOf(1));
                Assert.AreNotEqual(ClimbTwist.Stampede, d.TwistOf(1));
                Assert.AreNotEqual(ClimbTwist.FullHand, d.TwistOf(1));
            }

            // A swing at depth 3 lands harder.
            int Swing(int depth)
            {
                var c = new MaskClimb(9, Plain(depth, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None, ClimbTwist.SlowHands));
                c.StartNow();
                for (int i = 0; i < 4000; i++)
                {
                    c.Advance(.01f, false);
                    var hurt = c.Events.FirstOrDefault(ev => ev.effect == Effect.Hurt);
                    if (hurt.foe != null) return hurt.amount;
                }
                return 0;
            }
            Assert.Greater(Swing(3), Swing(1));

            // Depth opens one at a time, and a deeper win pays more.
            var p = new ClimbProgress();
            Assert.IsFalse(p.Allowed(p.Setup(1, Starters, 2)));
            var first = p.Finish(Won(1, p.Setup(1, Starters)));
            Assert.IsTrue(first.Deeper);
            Assert.AreEqual(2, p.MaxDepth(1));
            Assert.IsTrue(p.Allowed(p.Setup(1, Starters, 2)));
            Assert.IsFalse(p.Allowed(p.Setup(1, Starters, 3)));
            var second = p.Finish(Won(2, p.Setup(1, Starters, 2)));
            Assert.Greater(second.Ink, first.Ink);
            Assert.AreEqual(2, p.Deep[0]);
        }

        [Test]
        public void TheDepthNumbersAndThePriceOfTwoUpgrades()
        {
            Assert.AreEqual(1.15f, ClimbGrowth.DepthHealth(2), 1e-4);
            // Depths 3 to 6 bring a curse each and only a little more of the numbers (MaskClimb.Finds.cs).
            Assert.AreEqual(1.31f, ClimbGrowth.DepthHealth(6), 1e-4);
            Assert.AreEqual(1.91f, ClimbGrowth.DepthHealth(10), 1e-4);
            Assert.AreEqual(1.35f, ClimbGrowth.DepthPay(2), 1e-4);
            Assert.AreEqual(1.15f, ClimbGrowth.DepthHit(2), 1e-4);
            Assert.AreEqual(0, ArmouredPerWave(1));
            Assert.AreEqual(1, ArmouredPerWave(2));
            Assert.AreEqual(2, ArmouredPerWave(4));
            Assert.AreEqual(3, ArmouredPerWave(9));
            var p = new ClimbProgress { Ink = 9999 };
            Assert.AreEqual(8, p.HeroPrice(ClimbGrowth.Slow), "the other upgrades keep their prices");
            p.Hero[ClimbGrowth.Slow] = p.Hero[ClimbGrowth.Sturdy] = 1;
            Assert.AreEqual(60, p.HeroPrice(ClimbGrowth.Picks));
            p.HeroStep(ClimbGrowth.Picks);
            Assert.AreEqual(140, p.HeroPrice(ClimbGrowth.Picks));
            p.HeroStep(ClimbGrowth.Picks);
            Assert.AreEqual(280, p.HeroPrice(ClimbGrowth.Picks));
            // The room's first cue: the cheapest thing he can afford, whatever it is.
            var fresh = new ClimbProgress { Ink = 30 };
            Assert.AreEqual(new ClimbBuy(8, ClimbGrowth.Slow, -1, false), fresh.Cheapest());
            fresh.Ink = 7;
            Assert.AreEqual(0, fresh.Cheapest().Price);
            fresh.Ink = 70;
            fresh.Hero = new[] { 3, 3, 3, 0 };
            fresh.Town.Add(ClimbTown.Printer);
            Assert.AreEqual(new ClimbBuy(60, ClimbGrowth.Picks, -1, false), fresh.Cheapest(), "a tie goes to the upgrades");
        }

        [Test]
        public void ASingleBouncesOffArmourAndAPairBreaksIt()
        {
            Crowd.Off();
            var c = new MaskClimb(3, Plain(2, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None, ClimbTwist.SlowHands));
            c.StartNow();
            var lead = c.Attacker;
            Assert.IsTrue(lead.Visible);
            lead.Armored = true;
            int full = lead.Hp;
            Assert.IsTrue(c.CastNow(Fire, 1));
            for (int i = 0; i < 400 && !c.Events.Any(ev => ev.effect == Effect.Bounce && ev.foe == lead); i++) c.Advance(.005f, false);
            Assert.IsTrue(c.Events.Any(ev => ev.effect == Effect.Bounce && ev.foe == lead), "the single bounced");
            Assert.AreEqual(full, lead.Hp, "no damage");
            Assert.IsTrue(lead.Armored);
            Assert.AreEqual(0, lead.Burn, "nothing sticks");
            Assert.IsTrue(lead.Airborne, "it is still lifted");
            for (int i = 0; i < 2000 && (lead.Airborne || lead.Height > 0 || lead.Velocity > 0); i++) c.Advance(.005f, false);
            Assert.IsFalse(lead.Airborne);
            Assert.IsTrue(c.CastNow(Fire, 2));
            for (int i = 0; i < 400 && lead.Armored; i++) c.Advance(.005f, false);
            Assert.IsFalse(lead.Armored, "a pair breaks it");
            Assert.IsTrue(c.Events.Any(ev => ev.effect == Effect.Crack && ev.foe == lead));
            Assert.Less(lead.Hp, full, "and lands");
            Assert.Greater(lead.Burn, 0);
        }

        [Test]
        public void ArmourComesFromDepthTwoNeverOnABoss()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var shallow = new MaskClimb(seed, Plain(1));
                var deep2 = new MaskClimb(seed, Plain(2));
                var deep4 = new MaskClimb(seed, new ClimbSetup { Tier = 2, Worn = Starters, Depth = 4 });
                var deep7 = new MaskClimb(seed, new ClimbSetup { Tier = 2, Worn = Starters, Depth = 7 });
                for (int f = 1; f <= Last; f++)
                {
                    Assert.AreEqual(0, shallow.ArmouredOn(f), "depth 1 has none");
                    Assert.AreEqual(Waves, deep2.ArmouredOn(f), "one a wave at depth 2");
                    Assert.AreEqual(2 * Waves, deep4.ArmouredOn(f), "two a wave at depth 4");
                    Assert.AreEqual(3 * Waves, deep7.ArmouredOn(f), "three a wave at depth 7");
                    Assert.IsFalse(deep4.ArmouredBoss(f), "never the boss or the mid boss");
                }
                Assert.IsFalse(shallow.Pack.Any(e => e.Armored));
            }
            // Depth 1 is today's climb: the same monsters, the same draw, whatever the deal.
            var a = new MaskClimb(5, Plain(1));
            var b = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = Starters });
            CollectionAssert.AreEqual(a.Pack.Select(e => (e.Hp, e.Speed, e.Source, e.Armored)).ToArray(), b.Pack.Select(e => (e.Hp, e.Speed, e.Source, e.Armored)).ToArray());
        }

        [Test]
        public void TheCardsAreDealtByTheClimbsSeed()
        {
            bool lines = false;
            for (int seed = 0; seed < 30; seed++)
            {
                var a = new MaskClimb(seed, Plain(1, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None));
                var b = new MaskClimb(seed, Plain(1, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None));
                ClearFloor(a);
                ClearFloor(b);
                Assert.AreEqual(Phase.Choosing, a.State);
                CollectionAssert.AreEqual(a.Offer.Select(k => (k.Kind, k.Line)).ToArray(), b.Offer.Select(k => (k.Kind, k.Line)).ToArray(), "same seed, same cards");
                Assert.AreEqual(3, a.Offer.Count);
                Assert.AreEqual(3, a.Offer.Select(k => (k.Kind, k.Line)).Distinct().Count(), "no two alike");
                Assert.AreEqual(3, a.Offer.Select(k => k.Kind).Distinct().Count(), "three different masks");
                Assert.IsTrue(a.Offer.Any(k => !k.Line), "at least one level");
                Assert.IsTrue(a.Offer.All(k => a.Wears(k.Kind)));
                lines |= a.Offer.Any(k => k.Line);
                // A taken card cannot be taken again; the floor moves on after the one pick.
                Assert.IsTrue(a.Pick(0));
                Assert.AreEqual(2, a.Floor);
                Assert.IsFalse(a.Pick(0));
            }
            Assert.IsTrue(lines, "a mask's own line comes up");
            // A mask with its line from mastery is never offered it.
            var q = new ClimbProgress();
            foreach (int k in Starters) q.Mastery[k] = 3;
            for (int seed = 0; seed < 10; seed++)
            {
                var c = new MaskClimb(seed, q.Setup(1, Starters));
                ClearFloor(c);
                Assert.IsFalse(c.Offer.Any(k => k.Line));
            }
            // The old fixed climb: the three levels, in the order worn.
            var old = new MaskClimb(1);
            ClearFloor(old);
            Assert.AreEqual(Phase.Choosing, old.State);
            CollectionAssert.AreEqual(new[] { (Bow, false), (Fire, false), (Dead, false) }, old.Offer.Select(k => (k.Kind, k.Line)).ToArray());
        }

        [Test]
        public void ALineTakenFromACardWorksForThatClimbOnly()
        {
            var q = new ClimbProgress();
            q.UnlockAll();
            var worn = new[] { Thorn, Fire, Dead };
            var setup = q.Setup(1, worn);
            setup.Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };
            MaskClimb c = null;
            int card = -1, seed = 0;
            for (; seed < 60 && card < 0; seed++)
            {
                c = new MaskClimb(seed, setup);
                ClearFloor(c);
                card = c.Offer.ToList().FindIndex(k => k.Kind == Thorn && k.Line);
            }
            Assert.GreaterOrEqual(card, 0, "some deal offers Thorn's line");
            Assert.IsFalse(c.HasLine(Thorn));
            Assert.IsTrue(c.Pick(card));
            Assert.IsTrue(c.HasLine(Thorn));
            Assert.AreEqual(2, c.Floor);
            var lead = c.Attacker;
            for (int i = 0; i < 4000 && !lead.Visible; i++) c.Advance(.005f, false);
            Assert.IsTrue(c.CastNow(Thorn, 3));
            for (int i = 0; i < 400 && lead.Thorns == 0; i++) c.Advance(.005f, false);
            Assert.AreEqual(6, lead.Thorns, "a triple leaves 6 with the line");
            // The next climb starts without it.
            Assert.IsFalse(new MaskClimb(seed - 1, setup).HasLine(Thorn));
        }

        [Test]
        public void AProgressFileFromBeforeInkLoadsWithNoInkAndNothingBought()
        {
            string path = Path.Combine(Path.GetTempPath(), "mask-climb-noink-" + System.Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{\"Progress\":{\"Open\":3,\"Owned\":[0,1,2,3,4,5],\"Wins\":[2,1,0],\"Best\":[250.0,300.0,0.0]}," +
                "\"Tier\":3,\"Worn\":[4,3,5],\"SeenKept\":true,\"Seen\":[0,1,2,3,4,5]}");
            try
            {
                ClimbStore.Use(path);
                var p = ClimbStore.Progress;
                Assert.AreEqual(0, p.Ink);
                Assert.AreEqual(0, p.Earned);
                CollectionAssert.AreEqual(new int[Kinds], p.Mastery);
                CollectionAssert.AreEqual(new int[ClimbGrowth.Things], p.Hero);
                CollectionAssert.AreEqual(new[] { 1, 1, 0 }, p.Deep, "a climb won before depths counts as depth 1 won");
                Assert.AreEqual(2, p.Wins[0]);
                var last = ClimbStore.LastSetup;
                Assert.AreEqual(3, last.Tier);
                Assert.AreEqual(1, last.Depth);
                CollectionAssert.AreEqual(new[] { 4, 3, 5 }, last.Worn);
                Assert.AreEqual(0, p.MaskPrice(Fang), "its house is still in the dark");
                Assert.IsFalse(ClimbStore.BuyMask(Fang));
                ClimbStore.UnlockAll();
                Assert.AreEqual(ClimbProgress.TestInk, p.Ink);
                Assert.IsTrue(ClimbStore.Master(Storm));
                // Saved: a fresh read has the step.
                ClimbStore.Use(path);
                Assert.AreEqual(1, ClimbStore.Progress.Mastery[Storm]);
                Assert.AreEqual(ClimbProgress.TestInk - ClimbGrowth.MasteryPrice[0], ClimbStore.Progress.Ink);
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
