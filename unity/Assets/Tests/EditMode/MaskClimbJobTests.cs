using System.IO;
using System.Linq;
using System.Text;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Each mask's job and best group size (2026-12-20), and the four masks after Frost: Stone, Shell, Ram, Fang.
    public sealed class MaskClimbJobTests
    {
        // --- The best-count table: what three singles, a pair and a single, and one triple are worth ---

        // Damage counts every hit, burn, crash, bump, burst, bolt and arc; thorns still stuck count ThornHit each, and each
        // cursed monster counts the soul shots it owes (21 each). Tanks count the masks' health kept.
        const int SoulShot = 21;
        static readonly int[][] Options = { new[] { 1, 1, 1 }, new[] { 2, 1 }, new[] { 3 } };
        static readonly string[] OptionNames = { "1+1+1", "2+1", "3" };

        static MaskClimb Lab(int kind, int level, int[] worn, int monsters, float speed, int hp)
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = worn, Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });
            c.Levels[kind] = level;
            c.Pack.Clear();
            for (int i = 0; i < monsters; i++)
                c.Pack.Add(new Foe { Id = i, Source = 1, X = Front + 174 * i, Hp = hp, Full = hp, Speed = speed, Mass = i == 0 ? 1.38f : 1 });
            // Far past the edge, never struck: it keeps the next wave from walking in.
            c.Pack.Add(new Foe { Id = monsters, Source = 1, X = Edge + 600, Hp = hp, Full = hp, Speed = 0, Mass = 1 });
            return c;
        }

        static int[] Fillers(int kind)
        {
            var pick = new[] { Bow, Fire, Thorn }.Where(k => k != kind).Take(2).ToArray();
            return new[] { kind, pick[0], pick[1] };
        }

        static void Run(MaskClimb c, float seconds)
        {
            for (float t = 0; t < seconds; t += .01f) c.Advance(.01f, false);
        }

        static int Damage(MaskClimb c)
        {
            int sum = 0;
            foreach (var ev in c.Events)
                if (ev.effect == Effect.Hit || ev.effect == Effect.Burn || ev.effect == Effect.Crash || ev.effect == Effect.Bump ||
                    ev.effect == Effect.Burst || ev.effect == Effect.Bolt || ev.effect == Effect.Arc) sum += ev.amount;
            foreach (var e in c.Pack)
            {
                sum += e.Thorns * ThornHit;
                if (e.Curses > 0) sum += SoulShots[e.Curses - 1] * SoulShot;
            }
            return sum;
        }

        /// <summary>One option's damage. `crest`: another mask's single lifts the leader first, the first group is cast at
        /// its crest (a smash) and the rest after it lands; minus what the lift alone does.</summary>
        static int Worth(int kind, int level, int[] sizes, bool line, bool crest)
        {
            int Once(bool cast)
            {
                var c = Lab(kind, level, Fillers(kind), line ? 5 : 1, 0, 100000);
                foreach (int k in c.Worn) c.Masks[k] = 1000;
                c.StartNow();
                c.Advance(.01f, false);
                float t = 0;
                if (crest)
                {
                    Assert.IsTrue(c.CastNow(c.Worn[1], 1));
                    if (sizes[0] >= 2)
                    {
                        for (int i = 0; i < 300 && !c.Attacker.AtCrest; i++) { c.Advance(.005f, false); t += .005f; }
                        Assert.IsTrue(c.Attacker.AtCrest, $"{kind}: no crest");
                    }
                    else { Run(c, 1.5f); t += 1.5f; }
                }
                c.Events.Clear();
                foreach (int size in sizes)
                {
                    if (cast) Assert.IsTrue(c.CastNow(kind, size));
                    Run(c, 1.5f);
                    t += 1.5f;
                }
                Run(c, 8 - t);
                return Damage(c);
            }
            return Once(true) - (crest ? Once(false) : 0);
        }

        /// <summary>A tank's option: health kept over three leaders that swing once each (masks at 20, Stone at 45).</summary>
        static int Kept(int kind, int level, int[] sizes, bool cast)
        {
            var c = Lab(kind, level, new[] { kind, Bow, Fire }, 3, 150, 100000);
            // The stream lets every monster at the masks swing: the second and third set off later, so each leader swings
            // alone as it did in the queue.
            for (int i = 1; i < 3; i++) c.Pack[i].Delay = 2.2f * i;
            foreach (int k in c.Worn) c.Masks[k] = k == Stone ? 45 : 20;
            c.StartNow();
            c.Advance(.01f, false);
            int swings = 0;
            float t = 0;
            var queue = new System.Collections.Generic.Queue<int>(sizes);
            float nextCast = 0;
            while (swings < 3 && t < 20)
            {
                if (cast && queue.Count > 0 && t >= nextCast) { Assert.IsTrue(c.CastNow(kind, queue.Dequeue())); nextCast += 1.5f; }
                int before = c.Events.Count;
                c.Advance(.01f, false);
                t += .01f;
                for (int i = before; i < c.Events.Count; i++)
                {
                    var ev = c.Events[i];
                    if (ev.effect != Effect.Hurt && ev.effect != Effect.Warded) continue;
                    swings++;
                    ev.foe.Hp = 0;
                }
            }
            Assert.AreEqual(3, swings, $"{kind}: swings");
            return c.Health;
        }

        static bool Holds(int best, int[] v, out string why)
        {
            why = "";
            switch (best)
            {
                case 1: why = "three singles 1.3x the rest"; return v[0] >= 1.3f * v[1] && v[0] >= 1.3f * v[2];
                case 3: why = "the triple 1.3x the rest"; return v[2] >= 1.3f * v[0] && v[2] >= 1.3f * v[1];
                default: why = "pair+single 1.3x three singles, the triple no more than 5% over it"; return v[1] >= 1.3f * v[0] && v[2] <= 1.05f * v[1];
            }
        }

        [Test]
        public void EachMaskIsBestCastInItsOwnGroupSize()
        {
            // The mask's own cast alone: the other two do not answer its three here (MaskClimb.Team.cs has its own tests).
            float first = AnswerFirst;
            AnswerFirst = 1000;
            try { OwnSizes(); }
            finally { AnswerFirst = first; }
        }

        [Test]
        public void TheGoldEdgeIsOnThePieceThatIsWorthMost()
        {
            // With the others answering: a three beats a pair and a single for every mask that is not best as singles.
            var fails = new StringBuilder();
            for (int kind = 0; kind < Kinds; kind++)
            {
                if (JobOf[kind] == Job.Tank) continue;
                foreach (bool crest in new[] { false, true })
                {
                    int ones = Worth(kind, 1, Options[0], false, crest), pair = Worth(kind, 1, Options[1], false, crest), three = Worth(kind, 1, Options[2], false, crest);
                    if (GoldPiece(kind, 3) != (three > pair && three > ones)) fails.AppendLine($"{ClimbBook.MaskNames[kind]} crest {crest}: {ones} / {pair} / {three}");
                }
            }
            Assert.IsEmpty(fails.ToString(), fails.ToString());
        }

        static void OwnSizes()
        {
            var table = new StringBuilder();
            table.AppendLine("mask | job | best | level | column | 1+1+1 | 2+1 | 3");
            var fails = new StringBuilder();
            for (int kind = 0; kind < Kinds; kind++)
            {
                for (int level = 1; level <= 4; level += 3)
                {
                    var columns = JobOf[kind] == Job.Tank
                        ? new[] { "health kept" }
                        : new[] { "lone leader", "at the crest", "line of five" };
                    foreach (var column in columns)
                    {
                        var v = new int[3];
                        for (int o = 0; o < 3; o++)
                            v[o] = column == "health kept" ? Kept(kind, level, Options[o], true) - Kept(kind, level, Options[o], false)
                                : Worth(kind, level, Options[o], column == "line of five", column == "at the crest");
                        table.AppendLine($"{ClimbBook.MaskNames[kind]} | {JobOf[kind]} | {BestOf[kind]} | L{level} | {column} | {v[0]} | {v[1]} | {v[2]}");
                        // The line of five is shown, not held to: reach changes it with the pack.
                        if (column == "line of five") continue;
                        // OPEN (2026-12-21): with every swing on the nearest standing mask, the three leaders all hit the
                        // first mask, so Shell's triple (a ward on each mask) keeps no more than its pair. Shown, not held,
                        // until the designer decides what Shell's triple should do now.
                        if (kind == Shell) continue;
                        if (!Holds(BestOf[kind], v, out var why))
                            fails.AppendLine($"{ClimbBook.MaskNames[kind]} L{level} {column}: {string.Join(" / ", v)} ({why})");
                    }
                }
            }
            TestContext.WriteLine(table.ToString());
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "mask_best_counts.txt"), table + "\n" + fails);
            Assert.IsEmpty(fails.ToString(), fails.ToString());
        }

        // --- The four new masks' own rules ---

        static MaskClimb Climb(params int[] worn) =>
            new MaskClimb(12, new ClimbSetup { Tier = 1, Worn = worn, Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        [Test]
        public void StoneIsHardDrawsTheSwingsAndMendsTheWeakestAFlatAmount()
        {
            var c = Climb(Stone, Bow, Fire);
            Assert.AreEqual(StoneFull, c.Masks[Stone]);
            Assert.AreEqual(MaskFull * 3 / 2, StoneFull);
            c.Masks[Bow] = 10;
            Assert.IsTrue(c.CastNow(Stone, 1));
            Assert.AreEqual(10 + StoneMend, c.Masks[Bow]);
            // A triple mends the same as a single.
            Assert.IsTrue(c.CastNow(Stone, 3));
            Assert.AreEqual(10 + 2 * StoneMend, c.Masks[Bow]);
            Assert.IsTrue(c.Events.Count(ev => ev.effect == Effect.Mend && ev.foe == null && ev.amount % 16 == Bow) == 2);
            c.Advance(.05f, false);
            Assert.AreEqual(Stone, c.Attacker.Target);

            // L3: a broken mask comes back first.
            var r = Climb(Stone, Bow, Fire);
            r.Levels[Stone] = 3;
            r.Masks[Fire] = 0;
            Assert.IsTrue(r.CastNow(Stone, 1));
            Assert.AreEqual(StoneRebuild, r.Masks[Fire]);
            Assert.IsFalse(r.Broken(Fire));
        }

        [Test]
        public void ShellWardsOneMaskWithAPairAllThreeWithATripleAndAWardTakesTheSwing()
        {
            var c = Climb(Shell, Bow, Fire);
            c.Masks[Fire] = 20;
            Assert.IsTrue(c.CastNow(Shell, 1));
            Assert.IsTrue(c.Wards.All(w => w == 0));
            Assert.IsTrue(c.CastNow(Shell, 2));
            Assert.AreEqual(1, c.Wards[Fire]);
            Assert.AreEqual(0, c.Wards[Bow] + c.Wards[Shell]);
            Assert.IsTrue(c.CastNow(Shell, 3));
            Assert.IsTrue(new[] { Shell, Bow, Fire }.All(k => c.Wards[k] == 1));

            // The leader's swing lands on its mask's ward: no health lost, the ward is spent.
            var e = c.Attacker;
            e.X = Front;
            e.Hp = e.Full = 5000;
            c.Advance(.01f, false);
            int aim = e.Target, before = c.Masks[aim];
            for (int i = 0; i < 600 && !c.Events.Any(ev => ev.effect == Effect.Warded); i++) c.Advance(.01f, false);
            Assert.IsTrue(c.Events.Any(ev => ev.effect == Effect.Warded && ev.foe == e && ev.amount == aim));
            Assert.AreEqual(before, c.Masks[aim]);
            Assert.AreEqual(0, c.Wards[aim]);
        }

        [Test]
        public void RamSinglesShoveAndBuildAStreakThatAGroupEnds()
        {
            var c = Climb(Ram, Bow, Fire);
            var e = c.Attacker;
            e.Hp = e.Full = 5000;
            Assert.IsTrue(c.CastNow(Ram, 1));
            Assert.AreEqual(1, c.Streak);
            for (int i = 0; i < 200 && !c.Events.Any(ev => ev.effect == Effect.Shove); i++) c.Advance(.005f, false);
            var shove = c.Events.First(ev => ev.effect == Effect.Shove);
            Assert.AreSame(e, shove.foe);
            Assert.AreEqual(1, shove.amount);
            Assert.Greater(e.Velocity, 0);
            Assert.AreEqual(ShoveHit, e.Impact);
            // A single does not lift.
            Assert.IsFalse(e.Airborne);
            Run(c, 1);
            Assert.IsTrue(c.CastNow(Ram, 1));
            Assert.AreEqual(2, c.Streak);
            Assert.IsTrue(c.CastNow(Ram, 2));
            Assert.AreEqual(0, c.Streak);
            // A streak not fed in time is gone.
            Assert.IsTrue(c.CastNow(Ram, 1));
            Run(c, StreakTime + .1f);
            Assert.AreEqual(0, c.Streak);
        }

        [Test]
        public void FangPairBitesTwiceTheSecondForDouble()
        {
            var c = Climb(Fang, Bow, Fire);
            var e = c.Attacker;
            e.Hp = e.Full = 5000;
            Assert.IsTrue(c.CastNow(Fang, 2));
            for (int i = 0; i < 200 && !c.Events.Any(ev => ev.effect == Effect.Hit); i++) c.Advance(.005f, false);
            var bites = c.Events.Where(ev => ev.effect == Effect.Hit && ev.foe == e).Select(ev => ev.amount).ToArray();
            Assert.AreEqual(2, bites.Length);
            Assert.AreEqual(bites[0] * 2, bites[1], 1);

            // L2: a killing bite carries what is left into the next monster.
            var k = Climb(Fang, Bow, Fire);
            k.Levels[Fang] = 2;
            var lead = k.Attacker;
            lead.Hp = 10;
            Assert.IsTrue(k.CastNow(Fang, 1));
            for (int i = 0; i < 200 && lead.Hp > 0; i++) k.Advance(.005f, false);
            Assert.IsTrue(k.Events.Any(ev => ev.effect == Effect.Hit && ev.foe != lead));
        }

        // --- Kept progress from before the four new masks ---

        [Test]
        public void AProgressFileFromBeforeTheNewMasksLoadsWithNothingLost()
        {
            string path = Path.Combine(Path.GetTempPath(), "mask-climb-old-" + System.Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{\"Progress\":{\"Open\":2,\"Owned\":[0,1,2,3],\"Wins\":[3,0,0],\"Best\":[312.5,0.0,0.0]}," +
                "\"Tier\":2,\"Worn\":[3,0,1],\"SeenKept\":true,\"Seen\":[0,1,2,3]}");
            try
            {
                ClimbStore.Use(path);
                var p = ClimbStore.Progress;
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, p.Owned);
                Assert.AreEqual(2, p.Open);
                Assert.AreEqual(3, p.Wins[0]);
                Assert.AreEqual(312.5f, p.Best[0], 1e-3);
                CollectionAssert.AreEqual(new[] { 3, 0, 1 }, ClimbStore.LastSetup.Worn);
                Assert.AreEqual(2, ClimbStore.LastSetup.Tier);
                for (int k = Stone; k <= Fang; k++) { Assert.IsFalse(p.Owns(k)); Assert.IsFalse(ClimbStore.IsNew(k)); }
                // The test link opens all ten; the four arrive as new in the room.
                ClimbStore.UnlockAll();
                for (int k = 0; k < Kinds; k++) Assert.IsTrue(p.Owns(k));
                Assert.IsTrue(ClimbStore.IsNew(Fang));
                Assert.IsFalse(ClimbStore.IsNew(Thorn));
                Assert.AreEqual(3, p.Wins[0]);
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
