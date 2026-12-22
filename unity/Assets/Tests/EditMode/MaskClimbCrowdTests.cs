using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    /// <summary>For tests that are about one thing at a time: no packs and no dark stretch of road, so the bigger monsters
    /// are the whole wave and walk in from just past the light, and the next wave comes when one of them is left. Turned on
    /// again in each fixture's TearDown.</summary>
    static class Crowd
    {
        static readonly int[] packs = PacksPerWave, size = PackSize;
        static readonly float march = March;
        static readonly int next = NextWaveAt;
        // Kept before the first Off(): without this the numbers may only be read at the first On(), when they are gone.
        static Crowd() { }
        public static void Off() { PacksPerWave = PackSize = new[] { 0, 0, 0, 0 }; March = 0; NextWaveAt = 1; }
        public static void On() { PacksPerWave = packs; PackSize = size; March = march; NextWaveAt = next; }
        /// <summary>The opening wave standing in the light in a line.</summary>
        public static void Line(MaskClimb c) { for (int i = 0; i < c.Pack.Count; i++) { c.Pack[i].X = 590 + 174 * i; c.Pack[i].Delay = 0; } }
    }

    // The crowd (MaskClimb.Crowd.cs): packs of small ones between the monsters that fight, the march in the dark, one road
    // a cast, and the fall with the boss.
    public sealed class MaskClimbCrowdTests
    {
        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int seed, int tier = 1, int[] worn = null) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Bow, Fire, Dead }, Twists = NoTwist });

        static void Healthy(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = c.Full(k); }

        // One pack alone on the road, in the light.
        static List<Foe> PackAlone(MaskClimb c)
        {
            c.StartNow();
            var first = c.Pack.First(e => e.Small);
            var pack = c.Pack.Where(e => e.Small && e.Id - e.File == first.Id - first.File).ToList();
            c.Pack.Clear();
            for (int i = 0; i < pack.Count; i++)
            {
                pack[i].Delay = 0;
                pack[i].X = 620 + 58 * (pack[i].File / Abreast) + 13 * (pack[i].File % Abreast);
                c.Pack.Add(pack[i]);
            }
            return pack;
        }

        [Test]
        public void AnyOneBlockFellsAWholePack()
        {
            foreach (int tier in new[] { 1, 2, 3 })
                foreach (int kind in new[] { Bow, Fire, Dead, Thorn, Storm, Frost, Stone, Shell, Ram, Fang })
                {
                    var others = new[] { Bow, Fire, Thorn }.Where(k => k != kind).Take(2).ToArray();
                    var c = Climb(5, tier, new[] { kind, others[0], others[1] });
                    var pack = PackAlone(c);
                    Assert.LessOrEqual(pack.Count, PackStrike);
                    Assert.Greater(pack.Count, 3);
                    Assert.IsTrue(pack.All(e => e.Side == pack[0].Side), "a pack comes down one road");
                    Assert.IsTrue(c.CastNow(kind, 1));
                    for (int i = 0; i < 300 && pack.Any(e => e.Hp > 0); i++) c.Advance(.005f, false);
                    Assert.AreEqual(0, pack.Count(e => e.Hp > 0), $"climb {tier}, {ClimbBook.MaskNames[kind]}: left standing");
                    Assert.IsFalse(pack.Any(e => e.Through), "none of them got through");
                }
        }

        [Test]
        public void ASmallOneNeverWaitsAndBumpsForALittle()
        {
            var c = Climb(4, 2);
            c.StartNow();
            int bumps = 0;
            var stood = new Dictionary<Foe, float>();
            for (int i = 0; i < 6000 && c.State == Phase.Fighting; i++)
            {
                Healthy(c);
                foreach (var e in c.Pack) if (e.Small && e.Hp > 0 && e.Delay <= 0) stood[e] = e.X;
                c.Advance(.01f, false);
                foreach (var e in c.Pack)
                    if (e.Small)
                    {
                        Assert.Less(e.Place, 0, "it takes no place at the masks");
                        Assert.AreEqual(0, e.Winding, "and never winds up");
                        if (e.Hp > 0 && stood.TryGetValue(e, out float x)) Assert.Less(e.X, x, "and never stands still");
                    }
                foreach (var ev in c.Events)
                    if (ev.effect == Effect.Bumped)
                    {
                        bumps++;
                        Assert.LessOrEqual(ev.amount, 2);
                        Assert.IsTrue(ev.foe.Small);
                    }
                c.Events.Clear();
            }
            Assert.Greater(bumps, 20);
            Assert.AreEqual(bumps, c.Bumps);
        }

        [Test]
        public void NobodyIsStruckBeforeItStepsIntoTheLight()
        {
            foreach (bool two in new[] { false, true })
            {
                var c = Climb(7, 2);
                c.TwoSided = two;
                c.StartNow();
                var lit = new HashSet<Foe>();
                int struck = 0;
                for (int i = 0; i < 9000 && c.State == Phase.Fighting; i++)
                {
                    Healthy(c);
                    if (i % 45 == 0 && c.Row.Count > 0) c.Play(i % c.Row.Count);
                    foreach (var e in c.Pack) if (e.Visible) lit.Add(e);
                    c.Advance(.01f, false);
                    foreach (var e in c.Pack) if (e.Visible) lit.Add(e);
                    // (One that stepped into the light and fell within this very step was in it.)
                    foreach (var ev in c.Events)
                        if (ev.effect == Effect.Hit) { struck++; Assert.IsTrue(lit.Contains(ev.foe) || ev.foe.Visible, $"at {ev.foe.X}"); }
                    c.Events.Clear();
                }
                Assert.Greater(struck, 50);
            }
        }

        [Test]
        public void ACastGoesDownOneRoad()
        {
            int casts = 0, both = 0;
            foreach (int kind in new[] { Bow, Fire, Dead, Thorn, Storm, Frost, Ram })
                foreach (int seed in new[] { 3, 8 })
                {
                    var others = new[] { Bow, Fire, Thorn }.Where(k => k != kind).Take(2).ToArray();
                    var c = Climb(seed, 1, new[] { kind, others[0], others[1] });
                    c.TwoSided = true;
                    c.StartNow();
                    for (int i = 0; i < 700; i++) { Healthy(c); c.Advance(.01f, false); }
                    c.Events.Clear();
                    var light = c.Pack.Where(e => e.Visible && e.Hp > 0).ToList();
                    if (light.Any(e => e.Side > 0) && light.Any(e => e.Side < 0)) both++;
                    // The cast's own hits only: the other two masks, which answer a triple with a throw at the nearest bigger
                    // monster wherever it is, are down.
                    c.Masks[others[0]] = c.Masks[others[1]] = 0;
                    Assert.IsTrue(c.CastNow(kind, 3));
                    var sides = new HashSet<int>();
                    for (int i = 0; i < 200; i++)
                    {
                        c.Masks[kind] = c.Full(kind);
                        c.Advance(.005f, false);
                        foreach (var ev in c.Events) if (ev.effect == Effect.Hit) sides.Add(ev.foe.Side > 0 ? 1 : -1);
                        c.Events.Clear();
                    }
                    Assert.LessOrEqual(sides.Count, 1, $"{ClimbBook.MaskNames[kind]}, seed {seed}");
                    casts += sides.Count;
                }
            Assert.Greater(casts, 7, "casts that struck somebody");
            Assert.Greater(both, 3, "with somebody on either road");
        }

        [Test]
        public void NoTwoHitsOfTheBiggerOnesLandTogether()
        {
            // Two waves' chargers can be in the light at once: the second waits on its mark (OnItsMark).
            foreach (int tier in new[] { 2, 3 })
                foreach (int seed in new[] { 1, 2, 3, 4, 5, 6 })
                {
                    var c = Climb(seed, tier, new[] { Thorn, Bow, Fire });
                    c.TwoSided = seed % 2 == 0;
                    c.StartNow();
                    double last = -9;
                    int hits = 0;
                    for (int i = 0, n = 0; i < 14000 && c.State != Phase.Won; i++, n++)
                    {
                        Healthy(c);
                        if (c.State == Phase.Choosing) { c.Choose(c.Worn[0]); continue; }
                        if (n % 150 == 0 && c.Row.Count > 0) c.Play(n / 150 % c.Row.Count);
                        c.Advance(.01f, false);
                        foreach (var ev in c.Events)
                            if (ev.effect == Effect.Hurt || ev.effect == Effect.Warded)
                            {
                                Assert.GreaterOrEqual(c.ClimbTime - last, SwingGap - .02, $"climb {tier}, seed {seed}, at {c.ClimbTime:0.00}");
                                last = c.ClimbTime;
                                hits++;
                            }
                        c.Events.Clear();
                    }
                    Assert.Greater(hits, 5);
                }
        }

        [Test]
        public void TheCrowdFallsWithTheBoss()
        {
            var c = Climb(6);
            for (int f = 1; f < Last; f++)
            {
                c.StartNow();
                for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++) { foreach (var e in c.Pack) e.Hp = 0; c.Advance(.05f, false); }
                Assert.IsTrue(c.Choose(c.Worn[0]));
            }
            // The boss comes in the last wave; the others are let through until it stands in the light.
            Foe boss = null;
            for (int i = 0; i < 40000 && (boss == null || !boss.Visible); i++)
            {
                Healthy(c);
                c.Advance(.01f, false);
                c.Events.Clear();
                boss = c.Pack.FirstOrDefault(e => e.Boss);
                if (boss == null) foreach (var e in c.Pack) if (!e.Small) e.Hp = 0;
            }
            Assert.IsNotNull(boss);
            Assert.AreEqual(Phase.Fighting, c.State);
            Assert.Greater(c.Pack.Count(e => e != boss && e.Hp > 0), 5, "with a crowd round it");
            boss.Hp = 0;
            for (float t = 0; t < 1.2f && c.State == Phase.Fighting; t += .01f) { Healthy(c); c.Advance(.01f, false); }
            Assert.AreEqual(Phase.Won, c.State);
        }

        [Test]
        public void TheBigBlockIsForWhoeverIsOnTheRoad()
        {
            var p = new CastPreview();
            int most = 0, waiting = 0;
            foreach (int tier in new[] { 1, 2, 3 })
                for (int seed = 1; seed <= 4; seed++)
                {
                    var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Run = true,
                        Kept = new ClimbKept { Acts = 1, Big = true } });
                    c.StartNow();
                    for (int i = 0; i < 3000 && c.State != Phase.Won; i++)
                    {
                        Healthy(c);
                        if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Choose(c.Worn[i % 3]); continue; }
                        if (c.State == Phase.Fighting && i % 50 == 0)
                        {
                            Assert.IsTrue(c.Preview(c.BigSlot, p));
                            var on = c.Pack.Where(InSight).ToList();
                            CollectionAssert.AreEquivalent(on, p.Hits.Take(p.Count).ToList(), "all of them are shown");
                            Assert.IsTrue(on.All(e => e.Delay <= 0));
                            waiting += c.Pack.Count(e => e.Hp > 0 && e.Delay > 0);
                            most = System.Math.Max(most, on.Count);
                        }
                        c.Advance(.02f, false);
                        c.Events.Clear();
                    }
                }
            TestContext.WriteLine($"at most {most} on the roads at once");
            Assert.Greater(waiting, 0, "some were still behind the gate");
            Assert.Less(most, CastPreview.Cap, "and there is room to show them all");
        }

        [Test]
        public void AFirstClimbsLessonFloorHasNoPacks()
        {
            var c = new MaskClimb(4, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Run = true, Lessons = true });
            Assert.IsFalse(c.Pack.Any(e => e.Small));
            Assert.IsTrue(Climb(4).Pack.Any(e => e.Small));
        }
    }
}
