using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // Setup climbs: tiers, twists, the three new masks and what carries between climbs.
    public sealed class MaskClimbSetupTests
    {
        static MaskClimb Climb(int seed, int tier = 1, int[] worn = null, ClimbTwist twist = ClimbTwist.None, bool drawn = false) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Bow, Fire, Dead },
                Twists = drawn ? null : new[] { twist, twist, twist } });

        static void ClearFloor(MaskClimb c)
        {
            if (c.State == Phase.Waiting) c.Play(0);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
        }

        static MaskClimb Won(int seed, int tier)
        {
            var c = Climb(seed, tier);
            for (int f = 1; f <= Last; f++)
            {
                ClearFloor(c);
                if (f < Last) Assert.IsTrue(c.Choose(c.Worn[0]));
            }
            Assert.AreEqual(Phase.Won, c.State);
            return c;
        }

        // Pinned from the rules before setups existed (2026-12-19): the old climb's stream and opening are untouched.
        [TestCase(1, new[] { 153f, 166f, 177f, 173f }, 2, "000222022")]
        [TestCase(7, new[] { 180f, 173f, 151f, 162f }, 0, "000220201")]
        [TestCase(40, new[] { 169f, 175f, 153f, 159f }, 2, "000222120")]
        public void TheOldClimbIsUnchanged(int seed, float[] speeds, int next, string rowAfter)
        {
            var c = new MaskClimb(seed);
            CollectionAssert.AreEqual(speeds, c.Pack.Select(e => e.Speed).ToArray());
            Assert.AreEqual(next, c.Next);
            Assert.AreEqual(0, c.Tier);
            Assert.AreEqual(ClimbTwist.None, c.NextTwist);
            CollectionAssert.AreEqual(new[] { Bow, Fire, Dead }, c.Worn);
            c.Play(2);
            for (int i = 0; i < 300; i++) c.Advance(.02f, false);
            Assert.AreEqual(rowAfter, string.Concat(c.Row.Select(t => t.Kind)));
            Assert.AreEqual(76, c.Health);
        }

        [Test]
        public void EachTierDrawsItsOwnMonstersFreshAndEndsOnItsBoss()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                var a = Climb(1, tier, drawn: true);
                var b = Climb(2, tier, drawn: true);
                Assert.AreEqual(3, new[] { a.TwistOf(2), a.TwistOf(3), a.TwistOf(4) }.Distinct().Count());
                bool differ = false;
                for (int f = 1; f <= Last; f++)
                {
                    Assert.IsTrue(a.Pack.All(e => e.Source > 10 * (tier - 1) && e.Source <= 10 * tier), $"tier {tier} floor {f}");
                    differ |= !a.Pack.Select(e => e.Source).SequenceEqual(b.Pack.Select(e => e.Source));
                    if (f < Last) { ClearFloor(a); a.Choose(a.Worn[0]); ClearFloor(b); b.Choose(b.Worn[0]); }
                }
                Assert.IsTrue(differ, $"tier {tier}: two seeds drew the same monsters");
                // Floor 4: a charger leads waves 2, the boss the last.
                a.Play(0);
                while (a.Wave < Waves)
                {
                    if (a.Break <= 0) foreach (var e in a.Pack) e.Hp = 0;
                    a.Advance(.05f, false);
                    if (a.Wave == 2 && a.Pack.Count > 0 && a.Break <= 0) Assert.IsTrue(a.Pack[0].Rushing);
                }
                Assert.IsTrue(a.Attacker.Boss);
                Assert.AreEqual(ClimbBook.Boss[tier - 1], a.Attacker.Source);
            }
        }

        // His rule of 2026-12-19: no pause where a block can't be played. A masher clicks every 100 ms through whole
        // climbs (masks kept whole so it reaches every floor); every click with blocks in the row is taken.
        [TestCase(1, ClimbTwist.None)]
        [TestCase(1, ClimbTwist.Stampede)]
        [TestCase(2, ClimbTwist.Swarm)]
        [TestCase(2, ClimbTwist.RearGuard)]
        [TestCase(3, ClimbTwist.TwinLeaders)]
        [TestCase(3, ClimbTwist.SlowHands)]
        public void ASetupClimbNeverRefusesABlockMidFloor(int tier, ClimbTwist twist)
        {
            for (int seed = 1; seed <= 3; seed++)
            {
                var c = Climb(seed, tier, worn: seed == 2 ? new[] { Thorn, Storm, Frost } : null, twist: twist);
                int clicks = 0;
                for (int step = 0; step < 30000 && c.State != Phase.Won; step++)
                {
                    if (c.State == Phase.Choosing) { Assert.IsTrue(c.Choose(c.Worn[c.Floor % 3])); continue; }
                    foreach (int k in c.Worn) c.Masks[k] = MaskFull;
                    // The Frostbinder's frozen blocks are the one refusal (2026-12-21): the masher clicks the others.
                    if (c.Row.Any(t => t.Ice <= 0))
                    {
                        int pick = -1;
                        for (int k = 0; k < c.Row.Count; k += c.Span(k))
                            if (c.Row[k].Ice <= 0 && (pick < 0 || c.Span(k) > c.Span(pick))) pick = k;
                        Assert.IsTrue(c.Play(pick), $"seed {seed} floor {c.Floor} wave {c.Wave}: a click refused");
                        clicks++;
                    }
                    Assert.AreEqual(0, c.Break);
                    c.Advance(.1f, false);
                    if (c.State == Phase.Fighting) Assert.IsNotNull(c.Attacker, $"seed {seed} floor {c.Floor}: no monster mid-floor");
                }
                Assert.AreEqual(Phase.Won, c.State, $"seed {seed}");
                Assert.Greater(clicks, 100);
            }
        }

        [Test]
        public void TheNextWaveWalksInWhileTheLastOfTheFrontWaveStands()
        {
            var c = Climb(5);
            c.Play(0);
            int lastWave = 1;
            bool overlapped = false;
            for (int i = 0; i < 20000 && c.State == Phase.Fighting; i++)
            {
                foreach (int k in c.Worn) c.Masks[k] = MaskFull;
                // Kill from the front, one at a time.
                if (i % 40 == 0 && c.Pack.Count > 0) c.Pack[0].Hp = 0;
                c.Advance(.01f, false);
                if (c.Pack.Count >= 2 && c.Pack[0].Enter == 0 && c.Pack[c.Pack.Count - 1].Enter > 0) overlapped = true;
                if (c.Wave != lastWave)
                {
                    Assert.AreEqual(lastWave + 1, c.Wave);
                    // The new front is already on its way: nothing to wait for.
                    Assert.Greater(c.Pack.Count, 0);
                    // The stream (2026-12-21): its first set off at once; the next is at most one gap from setting off.
                    Assert.LessOrEqual(c.Pack.Min(e => e.Delay), c.WaveGap + .01f);
                    lastWave = c.Wave;
                }
            }
            Assert.IsTrue(overlapped);
            Assert.AreEqual(Waves, lastWave);
            Assert.AreEqual(Phase.Choosing, c.State);
        }

        [Test]
        public void LaterFloorsStartAtOnceWithTheirWaveWalkingIn()
        {
            var c = Climb(6, twist: ClimbTwist.Stampede);
            ClearFloor(c);
            Assert.IsTrue(c.Choose(c.Worn[0]));
            Assert.AreEqual(Phase.Fighting, c.State);
            Assert.IsTrue(c.Pack.All(e => e.X > Edge && e.Enter > 0));
            Assert.IsTrue(c.Pack[0].Rushing);
            float from = c.Pack[0].X;
            c.Advance(.4f, false);
            // The stream: the first sets off at once, at its own one speed.
            Assert.AreEqual(from - .4f * c.Pack[0].Speed, c.Pack[0].X, 1);
            // The charger stops on its mark, then charges.
            for (int i = 0; i < 400 && c.Pack[0].Winding == 0; i++) c.Advance(.01f, false);
            Assert.Greater(c.Pack[0].Winding, 0);
            Assert.LessOrEqual(c.Pack[0].X, RushFrom);
        }

        [Test]
        public void TheFirstClimbKeepsTheLessonWaveAndRow()
        {
            var c = Climb(9);
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 3 }, c.Pack.Select(e => e.Source).ToArray());
            Assert.IsFalse(c.Pack[0].Rushing);
            var thorns = Climb(9, worn: new[] { Thorn, Storm, Frost });
            CollectionAssert.AreEqual(new[] { Thorn, Thorn, Storm, Thorn, Frost, Frost }, thorns.Row.Select(t => t.Kind).ToArray());
        }

        [Test]
        public void MasksNotWornNeverShowUp()
        {
            var c = Climb(4, worn: new[] { Thorn, Storm, Frost }, drawn: true);
            Assert.AreEqual(MaxHealth, c.Health);
            foreach (int k in new[] { Bow, Fire, Dead }) Assert.IsTrue(c.Broken(k));
            for (int f = 1; f <= Last; f++)
            {
                c.Play(0);
                for (int i = 0; i < 400 && c.State == Phase.Fighting; i++)
                {
                    if (i % 6 == 0 && c.Row.Count > 0) c.Play(0);
                    c.Advance(.05f, false);
                    Assert.IsTrue(c.Row.All(t => c.Wears(t.Kind)) && c.Wears(c.Next));
                    Assert.IsTrue(c.Pack.All(e => e.Target < 0 || c.Wears(e.Target)));
                    foreach (int k in new[] { Thorn, Storm, Frost }) c.Masks[k] = MaskFull;
                }
                ClearFloor(c);
                if (f < Last)
                {
                    Assert.IsFalse(c.Choose(Bow));
                    Assert.IsTrue(c.Choose(Storm));
                    Assert.AreEqual(0, c.Masks[Bow]);
                }
            }
        }

        [TestCase(ClimbTwist.Stampede)]
        [TestCase(ClimbTwist.Swarm)]
        [TestCase(ClimbTwist.SlowHands)]
        [TestCase(ClimbTwist.TwinLeaders)]
        [TestCase(ClimbTwist.RearGuard)]
        [TestCase(ClimbTwist.FullHand)]
        public void EachTwistDoesWhatItSays(ClimbTwist twist)
        {
            var plain = Climb(3);
            var c = Climb(3, twist: twist);
            Assert.AreEqual(ClimbTwist.None, c.CurrentTwist);
            Assert.AreEqual(twist, c.NextTwist);
            ClearFloor(plain); plain.Choose(Bow);
            ClearFloor(c); c.Choose(Bow);
            Assert.AreEqual(twist, c.CurrentTwist);
            var p = c.Pack;
            switch (twist)
            {
                case ClimbTwist.Stampede:
                    Assert.IsTrue(p[0].Rushing);
                    Assert.IsFalse(plain.Pack[0].Rushing);
                    break;
                case ClimbTwist.Swarm:
                    Assert.AreEqual(plain.Total * 3 / 2, c.Total);
                    Assert.AreEqual(plain.Pack[1].Full * 2 / 3, p[1].Full, 1);
                    break;
                case ClimbTwist.SlowHands:
                    Assert.AreEqual(plain.DrawPeriod * 1.25f, c.DrawPeriod, 1e-4);
                    break;
                case ClimbTwist.TwinLeaders:
                    Assert.Greater(p[1].Full, plain.Pack[1].Full * 2);
                    Assert.AreEqual(p[0].Mass, p[1].Mass);
                    break;
                case ClimbTwist.RearGuard:
                    Assert.AreEqual(1, p[0].Mass);
                    Assert.Greater(p.Last().Mass, 1.5f);
                    Assert.Greater(p.Last().Full, p[0].Full * 3);
                    break;
                case ClimbTwist.FullHand:
                    Assert.AreEqual(Slots, c.Row.Count);
                    Assert.AreEqual(6, plain.Row.Count);
                    Assert.AreEqual(plain.DrawPeriod * .8f, c.DrawPeriod, 1e-4);
                    break;
            }
        }

        [Test]
        public void ThornsStickAndBurstWhenTheMonsterIsSmashed()
        {
            var c = Climb(12, worn: new[] { Thorn, Fire, Dead });
            c.Levels[Thorn] = 3;
            var leader = c.Attacker;
            leader.Hp = leader.Full = 2000;
            // The Fire single lifts the leader and joins the thorns into a triple.
            c.Play(2);
            Assert.AreEqual(3, c.Span(0));
            for (int i = 0; i < 150 && !leader.AtCrest; i++) c.Advance(.01f, false);
            Assert.IsTrue(leader.AtCrest);
            c.Play(0);
            for (int i = 0; i < 100 && c.Smashes == 0; i++) c.Advance(.002f, false);
            Assert.AreEqual(4, leader.Thorns);
            for (int i = 0; i < 150 && !c.Events.Any(ev => ev.effect == Effect.Burst); i++) c.Advance(.01f, false);
            var bursts = c.Events.Where(ev => ev.effect == Effect.Burst).ToList();
            Assert.AreSame(leader, bursts[0].foe);
            Assert.AreEqual(4 * ThornHit, bursts[0].amount);
            Assert.AreEqual(0, leader.Thorns);
            // From L3 the burst also hits the monster behind.
            Assert.AreEqual(2, bursts.Count);
            Assert.AreNotSame(leader, bursts[1].foe);
        }

        [Test]
        public void ADeadMonstersThornsHitTheOneBehindAndThornsSlowTheWalk()
        {
            var c = Climb(12, worn: new[] { Thorn, Fire, Dead });
            var still = Climb(12, worn: new[] { Thorn, Fire, Dead });
            c.Levels[Thorn] = still.Levels[Thorn] = 2;
            c.Play(3); still.Play(3);
            c.Pack[3].Thorns = 1;
            float from = c.Pack[3].X;
            c.Advance(.5f, false); still.Advance(.5f, false);
            Assert.AreEqual((from - still.Pack[3].X) * .75f, from - c.Pack[3].X, .5f);

            var dying = c.Pack[2];
            dying.Thorns = 3;
            dying.Hp = 0;
            c.Events.Clear();
            c.Advance(.01f, false);
            Assert.IsTrue(c.Events.Any(ev => ev.effect == Effect.Burst && ev.foe == dying && ev.amount == 0));
            Assert.IsTrue(c.Events.Any(ev => ev.effect == Effect.Burst && ev.foe == c.Pack.Last() && ev.amount == 3 * ThornHit));
        }

        [Test]
        public void StormCallsBoltsOnTheFarthestMonsters()
        {
            // A pair: one bolt on the farthest, arcing to the leader for the same; nothing in between at L1.
            var c = Climb(12, worn: new[] { Storm, Fire, Dead });
            c.Play(0);
            var bolt = c.Events.Single(ev => ev.effect == Effect.Bolt);
            Assert.AreSame(c.Pack.Last(), bolt.foe);
            Assert.AreEqual(BoltHit, bolt.amount);
            var arc = c.Events.Single(ev => ev.effect == Effect.Arc);
            Assert.AreSame(c.Pack[0], arc.foe);
            Assert.AreEqual(BoltHit, arc.amount);

            // Storm is best in pairs (2026-12-20): a triple calls the same one bolt. From L2 the arc strikes every monster on
            // the way for half; L3 hits half again as hard.
            var t = Climb(12, worn: new[] { Storm, Fire, Dead });
            t.Levels[Storm] = 3;
            t.Play(2);
            t.Play(0);
            int hard = BoltHit * 3 / 2;
            var bolts = t.Events.Where(ev => ev.effect == Effect.Bolt).ToList();
            CollectionAssert.AreEqual(new[] { t.Pack[3] }, bolts.Select(ev => ev.foe));
            Assert.IsTrue(bolts.All(ev => ev.amount == hard));
            var arcs = t.Events.Where(ev => ev.effect == Effect.Arc).ToList();
            // From the farthest: 2 and 1 for half, the leader in full.
            CollectionAssert.AreEqual(new[] { t.Pack[2], t.Pack[1], t.Pack[0] }, arcs.Select(ev => ev.foe));
            CollectionAssert.AreEqual(new[] { hard / 2, hard / 2, hard }, arcs.Select(ev => ev.amount));

            // A single calls none, even at L4; at L4 a pair calls two.
            var single = Climb(12, worn: new[] { Storm, Fire, Dead });
            single.Levels[Storm] = 4;
            single.Play(3);
            Assert.IsFalse(single.Events.Any(ev => ev.effect == Effect.Bolt));
            var tempest = Climb(12, worn: new[] { Storm, Fire, Dead });
            tempest.Levels[Storm] = 4;
            tempest.Play(0);
            CollectionAssert.AreEqual(new[] { tempest.Pack[3], tempest.Pack[2] },
                tempest.Events.Where(ev => ev.effect == Effect.Bolt).Select(ev => ev.foe));
        }

        [Test]
        public void ChillSlowsTheSwingAndMovesTheBlockCue()
        {
            var c = Climb(12, worn: new[] { Frost, Fire, Dead });
            var e = c.Attacker;
            e.X = Front;
            c.Play(4);
            e.Chill = 3;
            e.Winding = 0;
            c.Advance(.5f, false);
            Assert.AreEqual(.5f * ChillRate, e.Winding, .01f);
            // Unchilled the cue would show from 0.8 wind-up; chilled it waits until the swing is as near in time.
            e.Winding = .9f;
            Assert.IsFalse(c.GuardWindow);
            e.Winding = 1.12f;
            Assert.IsTrue(c.GuardWindow);
        }

        [Test]
        public void AChillThatPushesTheSwingPastARaisedBlockGivesTheBlockBack()
        {
            var c = Climb(12, worn: new[] { Frost, Fire, Dead });
            var e = c.Attacker;
            e.X = Front;
            e.Winding = .8f;
            c.Play(4);
            Assert.IsTrue(c.Defend());
            c.Play(0);
            for (int i = 0; i < 60 && e.Chill <= 0; i++) c.Advance(.005f, false);
            Assert.Greater(e.Chill, 0);
            Assert.AreEqual(0, c.Rest);
            Assert.IsTrue(c.Defend());
        }

        [Test]
        public void FrostLevelsHitHarderStopTheLeaderAndShatter()
        {
            int SmashImpact(int level)
            {
                var c = Climb(12, worn: new[] { Frost, Fire, Dead });
                c.Levels[Frost] = level;
                var leader = c.Attacker;
                c.Play(2);
                for (int i = 0; i < 150 && !leader.AtCrest; i++) c.Advance(.01f, false);
                c.Play(0);
                for (int i = 0; i < 100 && c.Smashes == 0; i++) c.Advance(.002f, false);
                return leader.Impact;
            }
            int plain = SmashImpact(1);
            Assert.AreEqual((int)(plain * Brittle), SmashImpact(2));

            var s = Climb(12, worn: new[] { Frost, Fire, Dead });
            s.Levels[Frost] = 3;
            s.Play(2);
            s.Play(0);
            Assert.AreEqual(FrostStun, s.Attacker.Stun);
            Assert.IsTrue(s.Events.Any(ev => ev.effect == Effect.Stun && ev.foe == s.Attacker));

            s.Levels[Frost] = 4;
            var dying = s.Pack[1];
            dying.Chill = 2;
            dying.Hp = 0;
            s.Events.Clear();
            s.Advance(.01f, false);
            Assert.IsTrue(s.Events.Any(ev => ev.effect == Effect.Shatter && ev.foe == dying));
            Assert.AreEqual(2, s.Events.Count(ev => ev.effect == Effect.Hit && ev.amount == ShardHit));
        }

        [Test]
        public void WinsOpenTiersAndGiveMasksInOrder()
        {
            var p = new ClimbProgress();
            Assert.IsTrue(p.Allowed(new ClimbSetup()));
            Assert.IsFalse(p.Allowed(new ClimbSetup { Tier = 2 }));
            Assert.IsFalse(p.Allowed(new ClimbSetup { Worn = new[] { Bow, Fire, Thorn } }));
            Assert.IsFalse(p.Allowed(new ClimbSetup { Worn = new[] { Bow, Bow, Fire } }));
            Assert.IsFalse(p.Finish(new MaskClimb(1)).Any);

            var lost = Climb(1);
            lost.Play(0);
            lost.Advance(80, false);
            Assert.AreEqual(Phase.Lost, lost.State);
            Assert.IsFalse(p.Finish(lost).Won);

            var first = Won(1, 1);
            var r = p.Finish(first);
            Assert.IsTrue(r.Won && r.FirstWin && r.NewBest);
            Assert.AreEqual(Thorn, r.Mask);
            Assert.AreEqual(2, r.Opened);
            Assert.IsFalse(p.Finish(first).Won);
            r = p.Finish(Won(2, 1));
            Assert.IsFalse(r.Any || r.FirstWin);
            Assert.AreEqual(2, p.Wins[0]);
            Assert.IsTrue(p.Allowed(new ClimbSetup { Tier = 2, Worn = new[] { Thorn, Fire, Dead } }));

            r = p.Finish(Won(3, 2));
            Assert.AreEqual(Storm, r.Mask);
            Assert.AreEqual(3, r.Opened);
            r = p.Finish(Won(4, 3));
            Assert.AreEqual(Frost, r.Mask);
            Assert.AreEqual(0, r.Opened);
            Assert.AreEqual(6, p.Owned.Count);

            var all = new ClimbProgress();
            all.UnlockAll();
            Assert.IsTrue(all.Allowed(new ClimbSetup { Tier = 3, Worn = new[] { Thorn, Storm, Frost } }));
        }
    }
}
