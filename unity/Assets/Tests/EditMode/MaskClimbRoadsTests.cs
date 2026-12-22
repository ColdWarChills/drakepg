using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The roads (MaskClimb.Roads.cs): each climb is fought on a stage of its own, with one road more than the last.
    public sealed class MaskClimbRoadsTests
    {
        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int seed, int tier, int[] worn = null) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Bow, Fire, Dead }, Twists = NoTwist });

        static void Healthy(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = c.Full(k); }

        [TearDown]
        public void CrowdBack() => Crowd.On();

        [Test]
        public void EachClimbHasOneRoadMore()
        {
            Assert.AreEqual(1, new MaskClimb(1).Roads);
            for (int tier = 1; tier <= 3; tier++)
            {
                var c = Climb(4, tier);
                Assert.AreEqual(tier, c.Roads);
                Assert.AreEqual(tier, ClimbBook.RoadsOf(tier));
                Assert.AreEqual(tier > 1, c.TwoSided);
            }
        }

        [Test]
        public void ANewRoadBeginsSofterTheFirstTimeThrough()
        {
            for (int tier = 2; tier <= 3; tier++)
            {
                var first = Climb(8, tier);
                var round = new MaskClimb(8, new ClimbSetup { Tier = tier, Depth = 2, Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None, ClimbTwist.SlowHands } });
                Assert.AreEqual(PlainWind[tier - 1] * EntryWind[0], first.Pack[0].Haste, 1e-4, "a longer wind-up on floor 1");
                Assert.AreEqual(PlainWind[tier - 1], round.Pack[0].Haste, 1e-4, "a deeper round is as it was");
                Assert.AreEqual(first.Pack[0].Full / EntryHp[0] * ClimbGrowth.DepthHealth(2), round.Pack[0].Full, 3);
            }
            // The boss's own floor is not touched: that is where a climb is to be lost.
            Assert.AreEqual(1f, EntryWind[Last - 1]);
            Assert.AreEqual(1f, EntryHp[Last - 1]);
        }

        [Test]
        public void FromAllAroundEveryMaskIsMetByARoadOfItsOwn()
        {
            var c = Climb(5, 3);
            var e = c.Pack[0];
            foreach (var (side, road, place) in new[] { (1, 0, 0), (-1, 1, 2), (0, 2, 1) })
            {
                e.Side = side;
                Assert.AreEqual(road, c.RoadOf(e));
                Assert.AreEqual(place, MetFirst(road));
                Assert.AreEqual(c.Worn[place], c.Aim(e));
            }
            // The far road's next ones: the right, then the left.
            e.Side = 0;
            c.Masks[c.Worn[1]] = 0;
            Assert.AreEqual(c.Worn[0], c.Aim(e));
            c.Masks[c.Worn[0]] = 0;
            Assert.AreEqual(c.Worn[2], c.Aim(e));
        }

        [Test]
        public void MonstersComeDownEveryRoadInTurn()
        {
            Crowd.Off();
            for (int tier = 1; tier <= 3; tier++)
                for (int seed = 1; seed <= 6; seed++)
                {
                    var c = Climb(seed, tier);
                    var on = new int[MostRoads];
                    foreach (var e in c.Pack) on[c.RoadOf(e)]++;
                    var open = on.Take(tier).ToArray();
                    Assert.AreEqual(c.Pack.Count, open.Sum(), $"climb {tier}, seed {seed}: on its own roads only");
                    Assert.LessOrEqual(open.Max() - open.Min(), 1, $"climb {tier}, seed {seed}: {string.Join(",", on)}");
                }
        }

        [Test]
        public void APackStaysTogetherAndEveryRoadGetsSome()
        {
            foreach (int seed in new[] { 2, 9 })
            {
                var c = Climb(seed, 3);
                c.StartNow();
                var road = new Dictionary<int, int>();
                var packs = new int[MostRoads];
                for (int i = 0; i < 6000 && c.State == Phase.Fighting; i++)
                {
                    Healthy(c);
                    foreach (var e in c.Pack)
                        if (e.Small && !road.ContainsKey(e.Id))
                        {
                            road[e.Id] = c.RoadOf(e);
                            int first = e.Id - e.File;
                            if (e.File == 0) packs[c.RoadOf(e)]++;
                            else if (road.TryGetValue(first, out int its)) Assert.AreEqual(its, c.RoadOf(e));
                        }
                    if (i % 90 == 0 && c.Row.Count > 0) c.Play(i / 90 % c.Row.Count);
                    c.Advance(.01f, false);
                    c.Events.Clear();
                }
                foreach (int n in packs) Assert.Greater(n, 1, $"seed {seed}: packs {string.Join(",", packs)}");
            }
        }

        [Test]
        public void ACastGoesDownTheNearestOnesRoadAndMeetsNobodyElsewhere()
        {
            foreach (int kind in new[] { Bow, Fire, Dead, Thorn, Storm, Frost, Ram })
                foreach (int near in new[] { 1, -1, 0 })
                {
                    var others = new[] { Bow, Fire, Thorn }.Where(k => k != kind).Take(2).ToArray();
                    var c = Climb(3, 3, new[] { kind, others[0], others[1] });
                    c.StartNow();
                    c.Pack.Clear();
                    // Two on every road, this one's a step nearer; and two far off that hold the next wave.
                    int id = 0;
                    foreach (int side in new[] { 1, -1, 0 })
                        for (int n = 0; n < 2; n++)
                            c.Pack.Add(new Foe { Id = id++, Source = 1, X = 700 + 150 * n + (side == near ? 0 : 60), Hp = 5000, Full = 5000, Speed = 0, Mass = 1, Side = side });
                    for (int i = -2; i < 0; i++) c.Pack.Add(new Foe { Id = i, Source = 1, X = Edge + 600, Hp = 5000, Full = 5000, Speed = 0, Mass = 1 });
                    // In a fight the pack always stands in order (SortPack).
                    c.Pack.Sort((l, r) => l.X.CompareTo(r.X));
                    c.Masks[others[0]] = c.Masks[others[1]] = 0;
                    Assert.IsTrue(c.CastNow(kind, 3));
                    var roads = new HashSet<int>();
                    for (int i = 0; i < 200; i++)
                    {
                        c.Masks[kind] = c.Full(kind);
                        c.Advance(.005f, false);
                        foreach (var ev in c.Events) if (ev.effect == Effect.Hit) roads.Add(c.RoadOf(ev.foe));
                        c.Events.Clear();
                    }
                    CollectionAssert.AreEqual(new[] { near > 0 ? 0 : near < 0 ? 1 : 2 }, roads, $"{ClimbBook.MaskNames[kind]}, nearest on side {near}");
                }
        }
    }
}
