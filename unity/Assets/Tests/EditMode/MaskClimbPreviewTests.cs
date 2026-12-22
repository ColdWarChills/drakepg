using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The cast preview (2026-12-21): what the row shows before a click is what the click then does. Each case asks the
    // preview, casts, plays the shot out and compares who it struck, who it chilled, lifted and stunned.
    public sealed class MaskClimbPreviewTests
    {
        static MaskClimb Climb(int seed = 4) =>
            new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = new[] { Frost, Dead, Shell },
                Twists = new[] { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None } });

        static readonly FieldInfo RowField = typeof(MaskClimb).GetField("row", BindingFlags.NonPublic | BindingFlags.Instance);

        static void Lay(MaskClimb c, params int[] kinds)
        {
            var row = (List<Tile>)RowField.GetValue(c);
            row.Clear();
            foreach (int k in kinds) row.Add(new Tile(k));
        }

        // A fight with only the monsters given: the next wave held off by one standing far past the edge.
        static MaskClimb Fight(params Foe[] foes)
        {
            var c = Climb();
            c.StartNow();
            c.Pack.Clear();
            c.Pack.AddRange(foes);
            // Two, counted with the first wave (low ids): with one left the next wave sets off (NextWaveAt).
            for (int i = -2; i < 0; i++)
                c.Pack.Add(new Foe { Id = i, Source = 1, X = Edge + 600, Hp = 5000, Full = 5000, Speed = 0, Mass = 1 });
            return c;
        }

        static Foe Monster(int id, float x, int place = -1) =>
            new Foe { Id = id, Source = 1, X = x, Hp = 900, Full = 900, Speed = 300, Mass = 1, Place = place };

        sealed class Outcome
        {
            public readonly List<int> Struck = new List<int>(), Chilled = new List<int>(), Lifted = new List<int>(), Stunned = new List<int>();
            public int Smashed = -1;
        }

        /// <summary>Plays block `index` and runs the climb until its first shot is done.</summary>
        static Outcome Cast(MaskClimb c, int index)
        {
            var o = new Outcome();
            // Chilled by this cast: its chill was set again (it runs down by the time passed otherwise).
            var chillBefore = c.Pack.ToDictionary(e => e, e => e.Chill);
            float started = c.ClimbTime;
            int before = c.Shots.Count;
            c.Events.Clear();
            Assert.IsTrue(c.Play(index), "the click plays");
            var shot = c.Shots[before];
            if (shot.Aim != null) o.Smashed = shot.Aim.Id;
            var all = c.Pack.ToList();
            // The other masks' own shots, when the cast brought them (MaskClimb.Team.cs): what they do is not this cast's.
            var helpers = new List<Shot>();
            for (int i = 0; i < 1500 && c.Shots.Contains(shot); i++)
            {
                foreach (var s in c.Shots) if (s.Answer && !helpers.Contains(s)) helpers.Add(s);
                foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                c.Advance(1f / 600, false);
                foreach (var ev in c.Events)
                {
                    if (ev.effect == Effect.Launch) o.Lifted.Add(ev.foe.Id);
                    if (ev.effect == Effect.Stun) o.Stunned.Add(ev.foe.Id);
                }
                c.Events.Clear();
            }
            Assert.IsFalse(c.Shots.Contains(shot), "the shot is done");
            o.Struck.AddRange(shot.Struck.OrderBy(id => id));
            // Only this shot's lifts (an earlier single may lift another one meanwhile).
            o.Lifted.RemoveAll(id => !shot.Struck.Contains(id));
            float passed = c.ClimbTime - started;
            foreach (var e in all)
                if (e.Chill > 0 && e.Chill > chillBefore[e] - (e.Hp > 0 ? passed : 0) + .002f &&   // a dead one's chill stands still
                    (shot.Kind == Frost || !helpers.Any(h => h.Kind == Frost && h.Struck.Contains(e.Id)))) o.Chilled.Add(e.Id);
            return o;
        }

        static (CastPreview p, Outcome o) Both(MaskClimb c, int index)
        {
            var p = new CastPreview();
            Assert.IsTrue(c.Preview(index, p), "the preview answers");
            var o = Cast(c, index);
            if (p.Smash == null)
                CollectionAssert.AreEqual(o.Struck, Ids(p, _ => true), "who the shot strikes");
            else Assert.AreEqual(o.Smashed, p.Smash.Id, "who the group smashes");
            CollectionAssert.AreEquivalent(o.Chilled, Ids(p, m => (m & CastPreview.Mark.Chill) != 0), "who is chilled");
            CollectionAssert.AreEquivalent(o.Lifted, Ids(p, m => (m & CastPreview.Mark.Lift) != 0), "who is lifted");
            CollectionAssert.AreEquivalent(o.Stunned, p.Stunned != null ? new[] { p.Stunned.Id } : new int[0], "who is stunned");
            return (p, o);
        }

        static List<int> Ids(CastPreview p, System.Func<CastPreview.Mark, bool> keep)
        {
            var ids = new List<int>();
            for (int i = 0; i < p.Count; i++) if (keep(p.Marks[i])) ids.Add(p.Hits[i].Id);
            ids.Sort();
            return ids;
        }

        [Test]
        public void FrostSingleChillsAndLiftsTheGroundedFront()
        {
            var c = Fight(Monster(0, Front, 0), Monster(1, Front + PlaceGap, 1));
            Lay(c, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(1, p.Count);
            Assert.AreEqual(0, p.Hits[0].Id);
            Assert.AreEqual(3f, p.ChillSeconds, 1e-4f);
            Assert.IsFalse(p.FliesOn);
        }

        [Test]
        public void FrostPairReachesTheOneBehindToo()
        {
            var c = Fight(Monster(0, Front, 0), Monster(1, Front + PlaceGap, 1), Monster(2, Front + 2 * PlaceGap, 2));
            Lay(c, Frost, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(2, p.Count, "a pair goes through two");
        }

        [Test]
        public void FrostPassesUnderALiftedLeader()
        {
            var lifted = Monster(0, Front, 0);
            lifted.Airborne = true;
            lifted.LaunchSpeed = lifted.Lift = 450;
            lifted.Height = 5;
            var c = Fight(lifted, Monster(1, Front + PlaceGap, 1));
            Lay(c, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(lifted, p.Passed);
            Assert.AreEqual(1, p.Count);
            Assert.AreEqual(1, p.Hits[0].Id, "the one behind is chilled");
        }

        [Test]
        public void FrostUnderALiftedLeaderWithNobodyBehindHitsNobody()
        {
            var lifted = Monster(0, Front, 0);
            lifted.Airborne = true;
            lifted.LaunchSpeed = lifted.Lift = 450;
            lifted.Height = 5;
            var c = Fight(lifted);
            Lay(c, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(0, p.Count);
            Assert.IsTrue(p.FliesOn);
        }

        [Test]
        public void FrostPassesUnderALeaderASingleIsAboutToLift()
        {
            var c = Fight(Monster(0, Front, 0), Monster(1, Front + PlaceGap, 1));
            Lay(c, Dead, Frost);
            Assert.IsTrue(c.Play(0), "a Necromancer single on its way");
            for (int i = 0; i < 6; i++) c.Advance(1f / 600, false);
            Assert.IsTrue(c.Lifting);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(0, p.Passed?.Id);
            Assert.AreEqual(1, p.Hits[0].Id);
        }

        [Test]
        public void NobodyInReachIsAnEmptyPreview()
        {
            var c = Fight();
            Lay(c, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(0, p.Count);
            Assert.IsTrue(p.FliesOn);
        }

        [Test]
        public void AFrostSingleBouncesOffArmour()
        {
            var front = Monster(0, Front, 0);
            front.Armored = true;
            var c = Fight(front, Monster(1, Front + PlaceGap, 1));
            Lay(c, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(CastPreview.Mark.Bounce | CastPreview.Mark.Lift, p.Marks[0]);
        }

        [Test]
        public void AFrostPairFromLevelThreeStunsTheLeader()
        {
            var c = Fight(Monster(0, Front, 0), Monster(1, Front + PlaceGap, 1));
            c.Levels[Frost] = 3;
            Lay(c, Frost, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(0, p.Stunned?.Id);
            Assert.AreEqual(5f, p.ChillSeconds, 1e-4f);
        }

        [Test]
        public void AShotMeetsAWalkerWhereItWillBe()
        {
            var c = Fight(Monster(0, 980), Monster(1, 1240));
            Lay(c, Frost, Frost, Dead);
            var (p, _) = Both(c, 0);
            Assert.AreEqual(2, p.Count);
            Assert.Less(p.Lane[0], 980, "it walked in while the shot flew");
        }

        [Test]
        public void ThePreviewAllocatesNothingAndIsQuick()
        {
            // A long case: past a lifted leader, a wave coming in from beyond the edge that the shot meets late, and a Frost
            // pair (reach 2) so it flies on after the first.
            var lifted = Monster(0, Front, 0);
            lifted.Airborne = true;
            lifted.LaunchSpeed = lifted.Lift = 450;
            lifted.Height = 5;
            var foes = new List<Foe> { lifted };
            for (int i = 1; i < 12; i++) foes.Add(Monster(i, Edge + 160 + 60 * i));
            var c = Fight(foes.ToArray());
            Lay(c, Frost, Frost, Dead);
            var p = new CastPreview();
            c.Preview(0, p);
            TestContext.WriteLine($"hits {p.Count}, flies on {p.FliesOn}");
            // Unity's own check (it counts the GC allocations of the call); no garbage per frame.
            Assert.That(() => { for (int i = 0; i < 50; i++) c.Preview(0, p); },
                NUnit.Framework.Is.Not.AllocatingGCMemory());
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) c.Preview(0, p);
            watch.Stop();
            TestContext.WriteLine($"{watch.Elapsed.TotalMilliseconds * 1000 / 300:0} µs a preview (a long flight, {c.Pack.Count} monsters)");
            // And it still says what the cast then does.
            Both(c, 0);
        }

        [Test]
        public void InRealFightsThePreviewMostlyHolds()
        {
            int asked = 0, wrong = 0;
            var p = new CastPreview();
            foreach (bool two in new[] { false, true })
                foreach (int seed in new[] { 1, 3, 7 })
                {
                    var c = Climb(seed);
                    c.TwoSided = two;
                    if (c.State == Phase.Waiting) c.Play(0);
                    for (int n = 0; n < 6000 && c.State != Phase.Lost && c.State != Phase.Won; n++)
                    {
                        foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                        if (c.State == Phase.Choosing) { c.Choose(c.Worn[0]); continue; }
                        if (n % 150 == 0 && c.Row.Count > 0 && c.Shots.Count == 0 && c.Allies.Count == 0)
                        {
                            int index = (n / 150) % c.Row.Count;
                            if (c.Preview(index, p))
                            {
                                int packBefore = c.Pack.Count;
                                string state = "";
                                foreach (var e in c.Pack)
                                    if (e.Visible) state += $" #{e.Id} x{e.X:0} place {e.Place} air {e.Airborne} h{e.Height:0} v{e.Velocity:0} imp {e.Impact} rush {e.Rushing} delay {e.Delay:0.00} arm {e.Armored} hp {e.Hp};";
                                var o = Cast(c, index);
                                asked++;
                                var hit = Ids(p, _ => true);
                                bool same = p.Smash != null ? o.Smashed == p.Smash.Id : o.Struck.SequenceEqual(hit);
                                same &= o.Chilled.OrderBy(i => i).SequenceEqual(Ids(p, m => (m & CastPreview.Mark.Chill) != 0));
                                if (!same)
                                {
                                    wrong++;
                                    TestContext.WriteLine($"seed {seed} two {two}: mask {p.Kind} x{p.Size} shown [{string.Join(",", hit)}] smash {p.Smash?.Id} passed {p.Passed?.Id}, " +
                                        $"chill [{string.Join(",", Ids(p, m => (m & CastPreview.Mark.Chill) != 0))}] / did [{string.Join(",", o.Struck)}] smash {o.Smashed} " +
                                        $"chill [{string.Join(",", o.Chilled)}], pack {packBefore}->{c.Pack.Count}:{state}");
                                }
                                continue;
                            }
                        }
                        c.Advance(.01f, false);
                        c.Events.Clear();
                    }
                }
            TestContext.WriteLine($"preview held in {asked - wrong} of {asked} casts");
            Assert.Greater(asked, 40);
            Assert.LessOrEqual(wrong, asked / 20, $"{wrong} of {asked} casts did otherwise than shown");
        }
    }
}
