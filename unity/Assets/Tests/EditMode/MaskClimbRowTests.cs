using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The masks stand in a row (2026-12-21): the nearest standing mask takes the swing, from the monster's side; a wave walks
    // in at one pace and eases to a stop.
    public sealed class MaskClimbRowTests
    {
        // Tests of one thing at a time turn the packs and the march in the dark off (Crowd.Off, MaskClimbCrowdTests.cs).
        [TearDown] public void CrowdAgain() => Crowd.On();

        static MaskClimb Climb(int seed, params int[] worn) => ClimbOf(1, seed, worn);
        static MaskClimb ClimbOf(int tier, int seed, params int[] worn) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn.Length == 3 ? worn : new[] { Bow, Fire, Dead },
                Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        /// <summary>Until the leader winds up at the front, the masks kept whole.</summary>
        static Foe WindUp(MaskClimb c)
        {
            if (c.State == Phase.Waiting) Assert.IsTrue(c.Play(0));
            for (int i = 0; i < 3000 && !(c.Attacker != null && c.Attacker.Winding > .2f && !c.Attacker.Rushing); i++)
            {
                foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                c.Advance(.01f, false);
            }
            Assert.IsNotNull(c.Attacker);
            Assert.Greater(c.Attacker.Winding, .2f);
            return c.Attacker;
        }

        [Test]
        public void TheNearestStandingMaskTakesTheSwing()
        {
            Crowd.Off();
            var c = Climb(3);
            var e = WindUp(c);
            Assert.AreEqual(c.Worn[0], e.Target);
            c.Masks[c.Worn[0]] = 0;
            c.Advance(.01f, false);
            Assert.AreEqual(c.Worn[1], e.Target);
            c.Masks[c.Worn[1]] = 0;
            c.Advance(.01f, false);
            Assert.AreEqual(c.Worn[2], e.Target);

            // The swing lands where it was marked.
            var d = Climb(3);
            var f = WindUp(d);
            int before = d.Masks[d.Worn[0]];
            for (int i = 0; i < 300 && !d.Events.Any(ev => ev.effect == Effect.Hurt); i++) d.Advance(.01f, false);
            var hurt = d.Events.Single(ev => ev.effect == Effect.Hurt);
            Assert.AreEqual(d.Worn[0], f.LastHit);
            Assert.AreEqual(before - hurt.amount, d.Masks[d.Worn[0]]);
            Assert.AreEqual(d.Full(d.Worn[1]), d.Masks[d.Worn[1]]);
            Assert.AreEqual(d.Full(d.Worn[2]), d.Masks[d.Worn[2]]);
        }

        [Test]
        public void TwoSidedTheRightStartsAtTheFirstMaskTheLeftAtTheLastAndTheMiddleIsSafe()
        {
            var c = Climb(5);
            var e = WindUp(c);
            c.TwoSided = true;
            e.Side = 1;
            c.Advance(.002f, false);
            Assert.AreEqual(c.Worn[0], e.Target);
            e.Side = -1;
            c.Advance(.002f, false);
            Assert.AreEqual(c.Worn[2], e.Target);
            // One-sided again: the side does not matter.
            c.TwoSided = false;
            c.Advance(.002f, false);
            Assert.AreEqual(c.Worn[0], e.Target);
            // The middle only once an end it stands behind is broken.
            c.TwoSided = true;
            foreach (int side in new[] { 1, -1 }) { e.Side = side; Assert.AreNotEqual(c.Worn[1], c.Aim(e)); }
            c.Masks[c.Worn[2]] = 0;
            e.Side = -1;
            Assert.AreEqual(c.Worn[1], c.Aim(e));
            e.Side = 1;
            Assert.AreEqual(c.Worn[0], c.Aim(e));
        }

        [Test]
        public void SidesAreGivenInTurnSoBothStayBalanced()
        {
            Crowd.Off();
            for (int seed = 1; seed <= 4; seed++)
            {
                var c = Climb(seed);
                int right = c.Pack.Count(e => e.Side > 0), left = c.Pack.Count(e => e.Side < 0);
                Assert.AreEqual(c.Pack.Count, right + left);
                Assert.LessOrEqual(System.Math.Abs(right - left), 1, $"seed {seed}");
            }
        }

        [Test]
        public void StoneDrawsTheSwingsFromEitherSideWhileItStands()
        {
            var c = Climb(12, Bow, Fire, Stone);
            var e = WindUp(c);
            c.TwoSided = true;
            foreach (int side in new[] { 1, -1 })
            {
                e.Side = side;
                c.Advance(.002f, false);
                Assert.AreEqual(Stone, e.Target);
            }
            c.Masks[Stone] = 0;
            e.Side = 1;
            Assert.AreEqual(Bow, c.Aim(e));
            e.Side = -1;
            Assert.AreEqual(Fire, c.Aim(e));
        }

        static string Fight(int seed, bool twoSided)
        {
            // Climb 2: in climb 1 this fast hand is hardly ever swung at, and the flag only moves the swings.
            var c = ClimbOf(2, seed);
            c.TwoSided = twoSided;
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < 2500 && c.State != Phase.Lost && c.State != Phase.Won; i++)
            {
                if (c.State == Phase.Choosing) { c.Choose(c.Worn[c.Floor % 3]); continue; }
                if (i % 9 == 0 && c.Row.Count > 0) c.Play(i % c.Row.Count);
                c.Advance(.05f, false);
                foreach (var ev in c.Events) log.Append($"{(int)ev.effect}/{ev.foe?.Id ?? -1}/{ev.amount};");
                c.Events.Clear();
                log.Append(string.Join(",", c.Worn.Select(k => c.Masks[k]))).Append('|');
            }
            return log.ToString();
        }

        [Test]
        public void TheSameSeedGivesTheSameFight()
        {
            foreach (bool two in new[] { false, true })
                Assert.AreEqual(Fight(8, two), Fight(8, two), $"two-sided {two}");
            // The flag moves the swings, so the two fights part.
            Assert.AreNotEqual(Fight(8, false), Fight(8, true));
        }

        [Test]
        public void AWaveWalksInAtOnePaceAndEasesToAStop()
        {
            Crowd.Off();
            var c = Climb(6);
            if (c.State == Phase.Waiting) c.Play(0);
            // Floor 2: its first wave walks in from beyond the edge.
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++) { foreach (var e in c.Pack) e.Hp = 0; c.Advance(.05f, false); }
            Assert.IsTrue(c.Choose(c.Worn[0]));
            var lead = c.Pack[0];
            Assert.IsFalse(lead.Rushing);
            Assert.Greater(lead.Enter, 0);
            const float dt = .01f;
            // The stream (2026-12-21): its own one speed all the way, no walk-in pace.
            float full = lead.Speed, last = lead.X, prev = full;
            bool eased = false;
            for (int i = 0; i < 1000 && lead.Winding <= 0; i++)
            {
                foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                c.Advance(dt, false);
                float v = (last - lead.X) / dt;
                last = lead.X;
                if (lead.Winding > 0) break;
                if (lead.X - Front > 80) Assert.AreEqual(full, v, full * .01f, $"one pace while far: x {lead.X}");
                else
                {
                    // Easing in: never faster than a moment ago, never a dead halt before the front.
                    Assert.LessOrEqual(v, prev + 1);
                    if (lead.X > Front + 1) Assert.Greater(v, full * .2f);
                    eased = true;
                }
                prev = v;
            }
            Assert.IsTrue(eased);
            Assert.AreEqual(Front, lead.X, .01f);
            Assert.AreEqual(0, lead.Enter);
        }
    }
}
