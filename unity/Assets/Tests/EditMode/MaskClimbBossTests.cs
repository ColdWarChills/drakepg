using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Each boss's own move (2026-12-21): the Thornheart's charge only a triple turns, the Stormcoil's called heavy, the
    // Frostbinder's frozen block.
    public sealed class MaskClimbBossTests
    {
        static MaskClimb Climb(int seed, int tier, bool lessons = false) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Lessons = lessons,
                Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        static void ClearFloor(MaskClimb c)
        {
            if (c.State == Phase.Waiting) c.Play(0);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
        }

        static void Whole(MaskClimb c)
        {
            // More than whole: no swing breaks a mask (its blocks would leave the row).
            foreach (int k in c.Worn) c.Masks[k] = 1000;
        }

        /// <summary>The climb at its boss: floors 1 to 3 cleared, floor 4's monsters killed until the boss leads at the front.</summary>
        static MaskClimb AtBoss(int seed, int tier, bool lessons = false)
        {
            var c = Climb(seed, tier, lessons);
            for (int f = 1; f < Last; f++)
            {
                ClearFloor(c);
                Assert.IsTrue(c.Choose(c.Worn[0]));
            }
            c.StartNow();
            for (int i = 0; i < 4000; i++)
            {
                var b = c.BossFoe;
                if (b != null && c.Attacker == b && b.Enter <= 0 && b.X <= Front + 1) break;
                foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
            Assert.IsNotNull(c.BossFoe, "the boss stands");
            Assert.AreEqual(c.BossFoe, c.Attacker, "the boss leads");
            Assert.AreEqual(ClimbBook.Boss[tier - 1], c.BossFoe.Source);
            return c;
        }

        static void Run(MaskClimb c, float seconds, float step = .02f)
        {
            for (float t = 0; t < seconds && c.State == Phase.Fighting; t += step)
            {
                Whole(c);
                c.Advance(step, false);
            }
        }

        // The Thornheart's swing on climb 1 at depth 1: 36, eased (MaskClimb.Ease.cs, 2026-12-21).
        static int Hit36 => (int)System.Math.Round(36 * EaseBossHit);

        [Test]
        public void TheThornheartChargesAndOnlyATripleTurnsIt()
        {
            var c = AtBoss(1, 1);
            var b = c.BossFoe;
            Assert.AreEqual(BossMove.Charge, c.Move);
            int pairHit = -1, guardedHit = -1, stage = 0;
            for (int i = 0; i < 8000 && stage < 3 && c.State == Phase.Fighting; i++)
            {
                Whole(c);
                foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                bool rushing = b.Rushing;
                if (rushing && b.InReach && !b.Aimed)
                {
                    if (stage == 0 && pairHit < 0 && c.SmashSize == 3)
                    {
                        int hp = b.Hp;
                        Assert.IsTrue(c.CastNow(Fire, 2));
                        Assert.IsFalse(b.Aimed, "a pair does not turn the charge");
                        pairHit = hp;
                    }
                    if (stage == 1 && c.GuardWindow) Assert.IsTrue(c.Defend(), "Defend is open against its charge");
                    if (stage == 2)
                    {
                        Assert.IsTrue(c.CastNow(Fire, 3));
                        Assert.IsTrue(b.Aimed, "a triple turns the charge");
                    }
                }
                c.Advance(.01f, false);
                foreach (var ev in c.Events)
                {
                    if (ev.effect == Effect.Cue) { Assert.AreEqual((int)BossMove.Charge, ev.amount); Assert.IsTrue(b.Pulling, "announced as it backs off"); }
                    if (ev.effect == Effect.Hurt && ev.foe == b && rushing)
                    {
                        if (stage == 0) { Assert.Less(b.Hp, pairHit, "the pair hit it"); Assert.AreEqual(Hit36, ev.amount, "a missed charge costs one swing"); stage = 1; }
                        else if (stage == 1) { guardedHit = ev.amount; stage = 2; }
                    }
                    if (ev.effect == Effect.Reverse && ev.foe == b) stage = 3;
                }
                c.Events.Clear();
            }
            Assert.AreEqual(3, stage, $"stage {stage}, moves {c.MovesMade}");
            Assert.AreEqual(Hit36 / 2, guardedHit, "Defend halves the charge");
            Assert.Greater(b.Open, 0, "turned, it stands open");
            Assert.Greater(b.Stun, 0);
            Assert.AreEqual(1, c.Reversals);
            Assert.GreaterOrEqual(c.MovesMade, 3);
            // Open: a hit lands for half again.
            int before = b.Hp;
            b.Impact = 0;
            b.Velocity = 0;
            typeof(MaskClimb).GetMethod("Hit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(c, new object[] { b, 20, Effect.Hit });
            Assert.AreEqual(30, before - b.Hp);
        }

        [Test]
        public void AFirstClimbsThornheartChargesToo()
        {
            var c = AtBoss(3, 1, lessons: true);
            Assert.IsTrue(c.Setup.Lessons);
            Run(c, ChargeFirst + 2.5f);
            Assert.AreEqual(1, c.MovesMade);
            Assert.IsTrue(c.BossFoe.Pulling || c.BossFoe.Rushing);
        }

        [Test]
        public void TheStormcoilCallsAHeavyBehindItAndSwingsFaster()
        {
            var c = AtBoss(2, 2);
            var b = c.BossFoe;
            int kills = c.Kills;
            Run(c, 2);
            Assert.AreEqual(0, c.MovesMade, "no call above two thirds");
            b.Hp = b.Full * 2 / 3 - 1;
            c.Advance(.02f, false);
            Assert.AreEqual(1, c.MovesMade);
            Assert.Greater(c.Cue, 0);
            Assert.IsNotNull(c.Calling);
            Assert.IsTrue(c.Events.Any(e => e.effect == Effect.Cue && e.foe == b && e.amount == (int)BossMove.Call));
            Assert.IsFalse(c.Pack.Contains(c.Calling), "announced first: the mark, then the heavy");
            Run(c, CueTime + .05f);
            var h = c.Pack.FirstOrDefault(e => e.Called);
            Assert.IsNotNull(h, "the heavy landed");
            Assert.Greater(c.Pack.IndexOf(h), c.Pack.IndexOf(b), "behind the serpent");
            Assert.Greater(h.X, b.X);
            Assert.AreEqual(HasteRate, b.Haste, "its swings come faster");
            // Faster: a wind-up from nothing lands in Windup / HasteRate.
            b.Winding = 0;
            Assert.AreEqual(Windup / HasteRate, b.SwingIn, 1e-3f);
            // The heavy falls: the serpent stands still a moment and swings as before; the heavy is not one of the count.
            h.Hp = 0;
            c.Advance(.02f, false);
            Assert.AreEqual(1, b.Haste);
            Assert.Greater(b.Stun, 0);
            Assert.AreEqual(kills, c.Kills);
            // The second call at a third.
            b.Hp = b.Full / 3;
            Run(c, .1f);
            Assert.AreEqual(2, c.MovesMade);
            // The serpent falls: its heavies go with it and the climb is won.
            Run(c, CueTime + .1f);
            b.Hp = 0;
            Run(c, .5f);
            Assert.IsFalse(c.Pack.Any(e => e.Called));
        }

        [Test]
        public void TheFrostbinderFreezesABlockBesideAPairAndThePairThawsIt()
        {
            var c = AtBoss(3, 3);
            var b = c.BossFoe;
            // A freeze already announced on the way in lands first.
            Run(c, c.Cue + .05f);
            c.LayRow(Bow, Bow, Fire, Dead, Fire);
            int i = 0;
            while (c.Cue <= 0 && i++ < 1000) { Whole(c); c.Advance(.02f, false); }
            c.Events.Clear();
            Assert.Greater(c.Cue, 0, "the freeze is announced");
            Assert.IsTrue(c.Row[2].Marked, "beside the pair");
            Run(c, CueTime + .05f);
            Assert.Greater(c.Row[2].Ice, 0);
            Assert.AreEqual(1, c.Frozen);
            Assert.IsFalse(c.Play(2), "a frozen block cannot be cast");
            // A pair right beside it thaws it, and the sorcerer stands still a moment.
            b.Stun = 0;
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(0, c.Row[0].Ice, "thawed");
            Assert.AreEqual(0, c.Frozen);
            Assert.IsTrue(c.Events.Any(e => e.effect == Effect.Thaw && e.amount == -1));
            Assert.Greater(b.Stun, 0);
        }

        [Test]
        public void AFrozenBlockStandsAloneAndASingleBesideItLeavesTheIce()
        {
            var c = AtBoss(4, 3);
            c.LayRow(Fire, Fire, Fire);
            c.FreezeNow(1);
            Assert.AreEqual(1, c.Span(0), "nothing joins across the ice");
            Assert.AreEqual(1, c.Span(1));
            Assert.IsFalse(c.Play(1));
            Assert.IsTrue(c.Play(0));
            Assert.Greater(c.Row[0].Ice, 0, "a single beside it leaves the ice");
            // It thaws by itself in time.
            c.LayRow(Bow, Fire, Dead);
            c.FreezeNow(1);
            c.Events.Clear();
            Run(c, IceTime - .2f);
            Assert.Greater(c.Row[1].Ice, 0);
            Run(c, .3f);
            Assert.IsTrue(c.Events.Any(e => e.effect == Effect.Thaw && e.foe == null && e.amount == 1), "thawed by itself");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TheSameSeedGivesTheSameBossFight(int tier)
        {
            string Play(MaskClimb c)
            {
                var b = c.BossFoe;
                var log = new System.Text.StringBuilder();
                for (int i = 0; i < 1500 && c.State == Phase.Fighting; i++)
                {
                    Whole(c);
                    if (i == 300) b.Hp = b.Full / 2;
                    if (i % 37 == 0 && c.Row.Count > 0)
                    {
                        int pick = -1;
                        for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (c.Row[k].Ice <= 0) { pick = k; break; }
                        if (pick >= 0) c.Play(pick);
                    }
                    c.Advance(.02f, false);
                    foreach (var ev in c.Events)
                        if (ev.effect >= Effect.Cue) log.Append($"{i}:{ev.effect}:{ev.amount} ");
                    c.Events.Clear();
                }
                return $"{log} | {b.Hp} {c.MovesMade} {c.Pack.Count} {string.Concat(c.Row.Select(t => t.Kind + (t.Ice > 0 ? "*" : "")))}";
            }
            string a = Play(AtBoss(9, tier)), z = Play(AtBoss(9, tier));
            Assert.AreEqual(a, z);
            StringAssert.Contains(":Cue:", a, "the move was used");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void NoBossUsesAnothersMove(int tier)
        {
            var c = AtBoss(5, tier);
            var b = c.BossFoe;
            bool pulled = false, called = false, iced = false;
            for (int i = 0; i < 2000 && c.State == Phase.Fighting; i++)
            {
                Whole(c);
                if (i == 100) b.Hp = b.Full / 2;
                if (i == 700) b.Hp = b.Full / 4;
                c.Advance(.02f, false);
                pulled |= b.Pulling || (b.Rushing && b.Boss);
                called |= c.Calling != null || c.Pack.Any(e => e.Called);
                iced |= c.Row.Any(t => t.Ice > 0 || t.Marked);
                foreach (var ev in c.Events) if (ev.effect == Effect.Cue) Assert.AreEqual(tier, ev.amount);
                c.Events.Clear();
            }
            Assert.AreEqual(tier == 1, pulled, "charge");
            Assert.AreEqual(tier == 2, called, "call");
            Assert.AreEqual(tier == 3, iced, "freeze");
            Assert.Greater(c.MovesMade, 0);
            Assert.AreEqual(BossMove.None, new MaskClimb(1).Move, "the old climb's boss has no move");
        }
    }
}
