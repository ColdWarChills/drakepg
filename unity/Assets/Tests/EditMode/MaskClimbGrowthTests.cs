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

            p.Ink = ClimbGrowth.MaskPrice[0] - 1;
            Assert.IsFalse(p.BuyMask(Shell));
            p.Ink++;
            Assert.IsTrue(p.BuyMask(Shell));
            Assert.AreEqual(0, p.Ink);
            Assert.IsTrue(p.Owns(Shell));
            Assert.AreEqual(ClimbGrowth.MaskPrice[1], p.MaskPrice(Stone), "the next mask costs more");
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
            int spent = ClimbGrowth.MaskPrice[0] + ClimbGrowth.MasteryPrice.Sum() + ClimbGrowth.HeroPrice.Sum();
            Assert.AreEqual(9999 + ClimbGrowth.MaskPrice[0] - spent, p.Ink);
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
            Assert.AreEqual(MaskFull + ClimbGrowth.Tougher, c.Full(Fire));
            Assert.AreEqual(c.Full(Fire), c.Masks[Fire]);
            Assert.AreEqual(MaskFull, c.Full(Bow));
            Assert.AreEqual(MaxFocus + 3 * ClimbGrowth.SlowStep, c.FocusMax, 1e-4);
            Assert.AreEqual(c.FocusMax, c.Focus, 1e-4);
            c.Play(0);
            Assert.IsTrue(c.Defend());
            Assert.AreEqual(GuardRest - 3 * ClimbGrowth.GuardStep, c.Rest, 1e-4);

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
            Assert.AreEqual((int)(shallow.Pack[0].Full * ClimbGrowth.DepthHealth(3)), deep.Pack[0].Full, 2);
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
                Assert.AreEqual(ClimbGrowth.MaskPrice[0], p.MaskPrice(Fang));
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
