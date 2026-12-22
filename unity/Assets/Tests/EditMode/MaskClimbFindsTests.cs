using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The second hand of row cards and the curses of deeper rounds (MaskClimb.Finds.cs).
    public class MaskClimbFindsTests
    {
        static MaskClimb With(RowCard card, int rank = 1, int depth = 1, int seed = 4)
        {
            var kept = new ClimbKept { Acts = 1 };
            kept.Cards[(int)card] = rank;
            return new MaskClimb(seed, new ClimbSetup { Tier = 2, Worn = new[] { Bow, Fire, Dead }, Run = true, Kept = kept, Depth = depth });
        }

        static MaskClimb Deep(int depth, int seed = 4) =>
            new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Run = true, Depth = depth });

        static void Healthy(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = c.Full(k); }

        // Plays on, first piece or the one `pick` names, for `steps` hundredths of a second; `see` looks at every step.
        static void Go(MaskClimb c, int steps, System.Func<MaskClimb, int> pick, System.Action<MaskClimb> see = null)
        {
            for (int i = 0; i < steps && c.State != Phase.Won; i++)
            {
                Healthy(c);
                if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Choose(c.Worn[i % 3]); continue; }
                int at = i % 60 == 0 ? pick(c) : -1;
                if (at >= 0 && at < c.Row.Count) c.Play(at);
                c.Advance(.01f, false);
                see?.Invoke(c);
                c.Events.Clear();
            }
        }

        static int Dropped(MaskClimb c, RowCard card) => c.Events.Count(e => e.effect == Effect.Back && e.amount / 16 == (int)card);

        [Test]
        public void EveryCardHasItsWordsAndAWay()
        {
            Assert.AreEqual(RowCards.Count, RowCards.Names.Length);
            Assert.AreEqual(RowCards.Count, System.Enum.GetValues(typeof(RowCard)).Length);
            Assert.AreEqual(RowCards.Count, Enumerable.Range(0, RowCards.Count).Select(i => RowCards.Words((RowCard)i, 1)).Distinct().Count());
            foreach (var card in RowCards.ToFind) Assert.IsNotEmpty(RowCards.FeatWords(card));
            // Saved by number: these stay where they are.
            Assert.AreEqual(12, (int)RowCard.SetTable);
            Assert.AreEqual(20, (int)RowCard.Ladder);
        }

        [Test]
        public void TheOnlyBlockOfItsMaskHitsHarder()
        {
            var c = With(RowCard.Loner);
            int seen = 0;
            Go(c, 6000, x => x.Row.Count > 4 ? 0 : -1, x =>
            {
                for (int i = 0; i < x.Row.Count; i += x.Span(i))
                {
                    if (x.Row[i].Big) continue;
                    bool alone = x.Row.Count(t => !t.Big && t.Kind == x.Row[i].Kind) == 1;
                    if (alone) seen++;
                    Assert.AreEqual(alone ? 2 : 1, x.Boost(i, x.Span(i)), 1e-4);
                    if (x.Row[i].Ice <= 0) Assert.AreEqual(alone, x.StrongBy(i, x.Span(i)) == RowCard.Loner, "the sign tells the truth");
                }
            });
            Assert.Greater(seen, 20);
        }

        [Test]
        public void AFullRowHitsHarder()
        {
            var c = With(RowCard.Packed);
            // One cast starts the climb, then nothing is cast.
            c.Play(0);
            Go(c, 1200, x => -1);
            Assert.AreEqual(c.Room, c.Row.Count);
            Assert.AreEqual(1.6f, c.Boost(0, c.Span(0)), 1e-4);
            c.Play(0);
            Assert.AreEqual(1, c.Boost(0, c.Span(0)), 1e-4);
        }

        [Test]
        public void OneTwoThreeRewardsTheTriple()
        {
            var c = With(RowCard.Ladder);
            int done = 0;
            // The next step's size wherever it lies.
            Go(c, 30000, x =>
            {
                for (int i = 0; i < x.Row.Count; i += x.Span(i))
                    if (!x.Row[i].Big && x.Row[i].Ice <= 0 && x.Span(i) == x.LadderAt + 1)
                    {
                        Assert.AreEqual(x.LadderAt == 2 ? 2.5f : 1, x.Boost(i, x.Span(i)), 1e-4);
                        if (x.LadderAt == 2) done++;
                        return i;
                    }
                return x.Row.Count >= x.Room ? 0 : -1;
            });
            Assert.Greater(done, 3);
        }

        [Test]
        public void TheDroppingCardsDropTheirBlocks()
        {
            foreach (var card in new[] { RowCard.Twins, RowCard.Boomerang, RowCard.Grudge, RowCard.Trophies })
            {
                var c = With(card);
                int drops = 0, most = 0;
                Go(c, card == RowCard.Trophies || card == RowCard.Grudge ? 40000 : 9000, x =>
                {
                    // Grudge needs somebody to get through: a slow hand, one cast in 2.4 s.
                    if (card == RowCard.Grudge && (int)(x.ClimbTime / .6) % 4 != 0) return -1;
                    // A gap to close if there is one.
                    for (int i = 0; i < x.Row.Count; i += x.Span(i)) if (!x.Row[i].Big && x.Bridges(i, x.Span(i))) return i;
                    return x.Row.Count > 0 ? 0 : -1;
                }, x => { drops += Dropped(x, card); most = System.Math.Max(most, x.Row.Count); });
                Assert.Greater(drops, 2, card.ToString());
                Assert.LessOrEqual(most, Slots, card.ToString());
            }
        }

        [Test]
        public void AGoldBlockEarnedWithAFullRowIsNotLost()
        {
            var c = With(RowCard.Trophies);
            c.Play(0);
            int drops = 0;
            // One cast starts the climb; then casts only from a full row, so many monsters fall (burning, cursed) while there is no room.
            Go(c, 40000, x => x.Row.Count >= x.Room ? 0 : -1, x => drops += Dropped(x, RowCard.Trophies));
            Assert.Greater(c.Felled, 200);
            Assert.AreEqual(c.Felled / 50, drops, 1);
        }

        [Test]
        public void TheBigBlockLeavesGoldBehind()
        {
            // A climb that starts with a big block held.
            var kept = new ClimbKept { Acts = 1, Big = true };
            kept.Cards[(int)RowCard.Afterglow] = 1;
            var c = new MaskClimb(4, new ClimbSetup { Tier = 2, Worn = new[] { Bow, Fire, Dead }, Run = true, Kept = kept });
            int before = c.Row.Count;
            Assert.IsTrue(c.Play(c.BigSlot));
            Assert.AreEqual(System.Math.Min(Slots, before + 2), c.Row.Count);
            CollectionAssert.AreEquivalent(new[] { Bow, Fire, Dead }, c.Row.Skip(before - 1).Select(t => t.Kind).ToArray());
            Assert.IsTrue(c.Row.Skip(before - 1).All(t => t.Gold));
        }

        [Test]
        public void EachDepthFromTheThirdAddsOneRule()
        {
            for (int depth = 1; depth <= 10; depth++)
            {
                var c = Deep(depth);
                int n = System.Enum.GetValues(typeof(ClimbCurse)).Cast<ClimbCurse>().Count(c.Under);
                Assert.AreEqual(System.Math.Max(0, System.Math.Min(4, depth - 2)), n);
                Assert.AreEqual(depth >= 3 && depth <= 6, ClimbBook.CurseOf(depth) != null);
            }
            Assert.IsFalse(new MaskClimb(4, new ClimbSetup { Tier = 1, Worn = new[] { 0, 1, 2 }, Depth = 6 }).Under(ClimbCurse.Frozen), "only in a run");
        }

        [Test]
        public void FrozenBlocksThawOnEveryFloor()
        {
            var c = Deep(3);
            int iced = 0, longest = 0, now = 0;
            Go(c, 20000, x => x.Row.Count > 3 ? 0 : -1, x =>
            {
                bool any = x.Row.Any(t => t.Ice > 0);
                Assert.IsTrue(x.Row.All(t => t.Ice <= IceTime));
                if (any) iced++;
                now = x.Row.Count > 0 && x.Row[0].Ice > 0 ? now + 1 : 0;
                longest = System.Math.Max(longest, now);
            });
            Assert.Greater(iced, 200);
            Assert.Less(longest, 900, "no block stays frozen for good");
        }

        [Test]
        public void TheDeepestRulesShortenTheRowAndShutTheEasyWay()
        {
            var c = Deep(6);
            Assert.AreEqual(ShortSlots, c.Room);
            int most = 0, doors = 0;
            Go(c, 60000, x => x.Row.Count >= 5 ? 0 : -1, x =>
            {
                most = System.Math.Max(most, x.Row.Count);
                if (x.Doors.Count != 2) return;
                doors++;
                Assert.IsTrue(x.Doors.All(d => d.Hard));
                Assert.AreNotEqual(x.Doors[0].Twist, x.Doors[1].Twist);
            });
            Assert.LessOrEqual(most, ShortSlots);
            for (int seed = 1; seed < 30 && doors == 0; seed++)
            {
                c = Deep(5, seed);
                for (int i = 0; i < 40000 && c.Doors.Count == 0 && c.State != Phase.Won; i++)
                {
                    Healthy(c);
                    if (c.State == Phase.Choosing) c.Choose(c.Worn[i % 3]);
                    else { if (i % 60 == 0 && c.Row.Count > 0) c.Play(0); c.Advance(.01f, false); c.Events.Clear(); }
                }
                if (c.Doors.Count != 2) continue;
                doors++;
                Assert.IsTrue(c.Doors.All(d => d.Hard));
                Assert.AreNotEqual(c.Doors[0].Twist, c.Doors[1].Twist);
            }
            Assert.Greater(doors, 0);
        }
    }
}
