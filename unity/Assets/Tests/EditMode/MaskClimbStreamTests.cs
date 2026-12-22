using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Monsters come as a stream (2026-12-21): one speed each, set off one after another, every monster at the masks
    // fights, and no two swings land together.
    public sealed class MaskClimbStreamTests
    {
        // Tests of one thing at a time turn the packs and the march in the dark off (Crowd.Off, MaskClimbCrowdTests.cs).
        [TearDown] public void CrowdAgain() => Crowd.On();

        static MaskClimb Climb(int seed, int[] worn = null, int tier = 1) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Bow, Fire, Dead },
                Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        static void Refill(MaskClimb c)
        {
            foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
        }

        [Test]
        public void AWalkingMonsterNeverChangesSpeedWithoutChillThornsOrItsStop()
        {
            foreach (int seed in new[] { 2, 5, 8 })
            {
                var c = Climb(seed);
                if (c.State == Phase.Waiting) c.Play(0);
                var last = new Dictionary<Foe, float>();
                int checkedFar = 0, checkedPlaced = 0;
                const float dt = 1f / 600;
                for (int i = 0; i < 60 * 600 && c.State == Phase.Fighting; i++)
                {
                    Refill(c);
                    foreach (var e in c.Pack) last[e] = e.X;
                    c.Advance(dt, false);
                    foreach (var ev in c.Events) if (ev.effect == Effect.Hurt) ev.foe.Hp = 0;
                    c.Events.Clear();
                    foreach (var e in c.Pack)
                    {
                        if (!last.TryGetValue(e, out float was) || e.Rushing || e.Pulling || e.Airborne || e.Velocity > 0 ||
                            e.Height > 0 || e.Chill > 0 || e.Thorns > 0) continue;
                        float v = (was - e.X) / dt;
                        if (v <= 0) continue;
                        // Never faster than its own speed anywhere.
                        Assert.LessOrEqual(v, e.Speed * 1.001f, $"seed {seed}: {e.Id} at {e.X}");
                        // Out on the lane, far from any place or waiting spot: exactly its own speed.
                        if (e.X > WaitLine + 6 * WaitGap + 80)
                        {
                            Assert.AreEqual(e.Speed, v, e.Speed * .001f, $"seed {seed}: {e.Id} at {e.X}");
                            checkedFar++;
                        }
                        // On screen too: one with its place at the masks keeps its speed until it eases in (75 px out).
                        else if (e.Place >= 0 && was > Front + e.Place * PlaceGap + 76)
                        {
                            Assert.AreEqual(e.Speed, v, e.Speed * .001f, $"seed {seed}: {e.Id} placed {e.Place} at {e.X}");
                            checkedPlaced++;
                        }
                    }
                }
                Assert.Greater(checkedFar, 1000);
                Assert.Greater(checkedPlaced, 200);
            }
        }

        [Test]
        public void TwoMonstersAtTheMasksBothSwing()
        {
            var c = Climb(4);
            c.StartNow();
            c.Pack.Clear();
            for (int i = 0; i < 2; i++)
                c.Pack.Add(new Foe { Id = i, Source = 1, X = Front + PlaceGap * i, Hp = 5000, Full = 5000, Speed = 300, Mass = 1,
                    Haste = PlainWind[c.Setup.Tier - 1] });   // the climb's wind-up, as a spawned one has
            // Far past the edge: keeps the next wave away.
            c.Pack.Add(new Foe { Id = 9, Source = 1, X = Edge + 600, Hp = 5000, Full = 5000, Speed = 0, Mass = 1 });
            var swung = new HashSet<int>();
            bool together = false;
            for (int i = 0; i < 400 && swung.Count < 2; i++)
            {
                Refill(c);
                c.Advance(.01f, false);
                if (c.Pack.Count(e => e.Winding > 0) >= 2) together = true;
                foreach (var ev in c.Events) if (ev.effect == Effect.Hurt) swung.Add(ev.foe.Id);
                c.Events.Clear();
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, swung, "both swing, nobody waits for a turn");
            Assert.IsTrue(together, "their wind-ups run at the same time");
        }

        [Test]
        public void SwingsNeverLandTogether()
        {
            Crowd.Off();
            foreach (int roads in new[] { 1, 2, 3 })
                foreach (int seed in new[] { 1, 3, 7, 11 })
                {
                    // Frost chills and (from L3) a pair stuns; Ranger singles lift the nearest; Fire burns.
                    // Climb 2, so climb 1's eased numbers (MaskClimb.Ease.cs) can be tuned without moving this count.
                    var c = Climb(seed, new[] { Frost, Bow, Fire }, 2);
                    c.Roads = roads;
                    c.Levels[Frost] = 3;
                    if (c.State == Phase.Waiting) c.Play(0);
                    var lands = new List<double>();
                    int n = 0;
                    for (int i = 0; i < 16000 && c.State != Phase.Lost && c.State != Phase.Won; i++, n++)
                    {
                        Refill(c);
                        if (c.State == Phase.Choosing) { c.Choose(c.Worn[0]); continue; }
                        // A slow hand: a cast every two and a half seconds, so several stand at the masks.
                        if (n % 250 == 0 && c.Row.Count > 0) c.Play((n / 250) % c.Row.Count);
                        c.Advance(.01f, false);
                        foreach (var ev in c.Events)
                            if (ev.effect == Effect.Hurt || ev.effect == Effect.Warded) lands.Add(c.ClimbTime);
                        c.Events.Clear();
                    }
                    Assert.Greater(lands.Count, 12, $"seed {seed} roads {roads}: swings");
                    for (int i = 1; i < lands.Count; i++)
                        Assert.GreaterOrEqual(lands[i] - lands[i - 1], SwingGap - .02,
                            $"seed {seed} roads {roads}: swings {i - 1} and {i} at {lands[i - 1]:0.000} and {lands[i]:0.000}");
                }
        }

        [Test]
        public void APlainSwingAlwaysLandsWhenNoWardIsUp()
        {
            Crowd.Off();
            // No block in the way any more (2026-12-21): every wound-up swing takes its full hit off the mask it goes for.
            foreach (int tier in new[] { 1, 2, 3 })
            {
                var c = Climb(4, null, tier);
                if (c.State == Phase.Waiting) c.Play(0);
                int swings = 0;
                for (int i = 0; i < 6000 && c.State == Phase.Fighting && swings < 8; i++)
                {
                    Refill(c);
                    int before = c.Health;
                    c.Advance(.01f, false);
                    int hurt = 0;
                    foreach (var ev in c.Events)
                        if (ev.effect == Effect.Hurt && !ev.foe.Rushing) { hurt += ev.amount; swings++; }
                    if (hurt > 0) Assert.AreEqual(before - hurt, c.Health, $"tier {tier}: the swing's hit came off the masks");
                    c.Events.Clear();
                }
                Assert.GreaterOrEqual(swings, 8, $"tier {tier}");
                Assert.AreEqual(0, c.SwingsWarded);
                Assert.Greater(c.SwingsLanded, 0);
            }
        }

        [Test]
        public void AWoundUpSwingWithNoWardLandsOnce()
        {
            // One swing alone: a small one may bump a mask in the same moment (climb 2, seed 3).
            Crowd.Off();
            foreach (int seed in new[] { 3, 6, 9 })
            {
                var c = Climb(seed, null, 2);
                if (c.State == Phase.Waiting) c.Play(0);
                Foe e = null;
                for (int i = 0; i < 6000 && e == null && c.State == Phase.Fighting; i++)
                {
                    Refill(c);
                    c.Advance(.01f, false);
                    c.Events.Clear();
                    var s = c.Striker;
                    if (s != null && !s.Rushing && !s.Airborne && s.Winding > 0 && c.LandsIn(s) < .3f) e = s;
                }
                Assert.IsNotNull(e, $"seed {seed}: a swing about to land");
                int landed = c.SwingsLanded, health = c.Health, hit = 0;
                for (int i = 0; i < 40 && hit == 0; i++)
                {
                    c.Advance(.01f, false);
                    foreach (var ev in c.Events) if (ev.effect == Effect.Hurt && ev.foe == e) hit = ev.amount;
                    c.Events.Clear();
                }
                Assert.Greater(hit, 0, $"seed {seed}: it landed");
                Assert.AreEqual(landed + 1, c.SwingsLanded, $"seed {seed}");
                Assert.AreEqual(health - hit, c.Health, $"seed {seed}");
            }
        }

        [Test]
        public void SeveralFightAtOnceAndAFourthWaitsJustBehind()
        {
            var c = Climb(6);
            c.StartNow();
            c.Pack.Clear();
            for (int i = 0; i < 4; i++)
                c.Pack.Add(new Foe { Id = i, Source = 1, X = Front + 300 + 60 * i, Hp = 5000, Full = 5000, Speed = 300, Mass = 1 });
            c.Pack.Add(new Foe { Id = 9, Source = 1, X = Edge + 600, Hp = 5000, Full = 5000, Speed = 0, Mass = 1 });
            int most = 0;
            for (int i = 0; i < 300; i++)
            {
                Refill(c);
                c.Advance(.01f, false);
                foreach (var ev in c.Events) if (ev.effect == Effect.Hurt) ev.foe.Recover = 99;
                c.Events.Clear();
                // Fighting: at its place, winding up or standing set for its turn (swings land SwingGap apart).
                most = System.Math.Max(most, c.Pack.Count(e => e.Place >= 0 && e.X <= Front + e.Place * PlaceGap + .01f &&
                    (e.Winding > 0 || e.Settle > 0)));
            }
            Assert.AreEqual(Places, most, "three fight side by side");
            var fourth = c.Pack.First(e => e.Id == 3);
            Assert.AreEqual(-1, fourth.Place);
            Assert.AreEqual(WaitLine, fourth.X, .5f, "the fourth stands just behind");
            // A place frees: the fourth walks up and fights.
            c.Pack.First(e => e.Place == 1).Hp = 0;
            for (int i = 0; i < 600 && fourth.Winding <= 0; i++) { Refill(c); c.Advance(.01f, false); c.Events.Clear(); }
            Assert.Greater(fourth.Winding, 0);
            Assert.LessOrEqual(fourth.X, Reach + .5f);
        }

        static string Fight(int seed, bool two)
        {
            var c = Climb(seed, new[] { Frost, Dead, Shell });
            c.TwoSided = two;
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < 6000 && c.State != Phase.Lost && c.State != Phase.Won; i++)
            {
                if (c.State == Phase.Choosing) { c.Choose(c.Worn[i % 3]); continue; }
                if (i % 37 == 0 && c.Row.Count > 0) c.Play(i % c.Row.Count);
                c.Advance(.02f, false);
                foreach (var ev in c.Events) log.Append($"{(int)ev.effect}/{ev.foe?.Id ?? -1}/{ev.amount};");
                c.Events.Clear();
                foreach (var e in c.Pack) log.Append(e.X.ToString("0.00")).Append(',');
                log.Append('|');
            }
            return log.ToString();
        }

        [Test]
        public void TheSameSeedGivesTheSameStream()
        {
            foreach (bool two in new[] { false, true }) Assert.AreEqual(Fight(12, two), Fight(12, two), $"two-sided {two}");
        }
    }
}
