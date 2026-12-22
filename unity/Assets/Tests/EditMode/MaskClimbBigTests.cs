using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The big block (MaskClimb.Big.cs): earned by the block, a block of the row, on everyone in sight as shown.
    public class MaskClimbBigTests
    {
        static MaskClimb Run(int seed = 3, int tier = 2, int[] worn = null, ClimbKept kept = null, bool lessons = false) =>
            new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Bow, Fire, Dead }, Run = true, Kept = kept, Lessons = lessons });

        static void Healthy(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = c.Full(k); }

        // Casts whatever is there until the big block lands (the blocks and chained blocks it took).
        static (int blocks, int chained) Earn(MaskClimb c, int most = 60000)
        {
            int blocks = 0, chained = 0;
            for (int n = 0; n < most && c.BigSlot < 0; n++)
            {
                Healthy(c);
                if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Choose(c.Worn[n % 3]); continue; }
                if (c.State == Phase.Won) break;
                if (c.Row.Count >= 5 && c.Row[0].Ice <= 0)
                {
                    int size = c.Span(0), links = c.LinksOf(0, size);
                    if (c.Play(0)) { if (links > 0) chained += size; else blocks += size; }
                }
                c.Advance(.02f, false);
                c.Events.Clear();
            }
            return (blocks, chained);
        }

        [Test]
        public void EveryBlockCastFillsItAndAChainedOneTwice()
        {
            var c = Run();
            Assert.IsTrue(c.HasBig);
            var (blocks, chained) = Earn(c);
            Assert.GreaterOrEqual(c.BigSlot, 0, "it lands in the row");
            Assert.IsTrue(c.Row[c.BigSlot].Big);
            Assert.GreaterOrEqual(blocks + 2 * chained, (int)BigAt);
            Assert.Less(blocks + 2 * chained, (int)BigAt + 10);
            Assert.AreEqual(0, c.Built, "the gauge starts again");
            int at = c.BigSlot;
            for (int i = 0; i < 5; i++) if (c.Row.Count > 0 && !c.Row[0].Big) c.Play(0);
            Assert.AreEqual(0, c.Built, "and rests while one waits");
            Assert.LessOrEqual(c.BigSlot, at);
        }

        [Test]
        public void ItJoinsNothingAndBreaksNoChain()
        {
            var c = Run();
            Earn(c);
            int at = c.BigSlot;
            Assert.AreEqual(1, c.Span(at));
            if (at > 0) Assert.IsFalse(c.Bridges(at, 1));
            for (int i = 0; i < c.Row.Count; i += c.Span(i)) Assert.IsTrue(i == at || i + c.Span(i) <= at || i > at, "no piece runs across it");
            int chain = c.Chain;
            Assert.IsTrue(c.Play(at));
            Assert.AreEqual(chain, c.Chain);
            Assert.AreEqual(-1, c.BigSlot);
            Assert.AreEqual(1, c.BigCasts);
        }

        [Test]
        public void ItStrikesEveryoneItWasShownOn()
        {
            int shown = 0, struck = 0, felled = 0, fell = 0;
            var p = new CastPreview();
            foreach (var worn in new[] { new[] { Bow, Fire, Dead }, new[] { Frost, Thorn, Ram }, new[] { Storm, Fang, Shell } })
                foreach (int seed in new[] { 2, 5, 9 })
                {
                    var c = Run(seed, 1, worn);
                    Earn(c);
                    int slot = c.BigSlot;
                    if (slot < 0) continue;
                    // Until somebody is in sight.
                    for (int i = 0; i < 2000 && !(c.State == Phase.Fighting && c.Pack.Count(e => e.Visible && e.Hp > 0) >= 2); i++) { Healthy(c); c.Advance(.01f, false); if (c.State != Phase.Fighting) break; }
                    if (c.State != Phase.Fighting || c.BigSlot < 0) continue;
                    Assert.IsTrue(c.Preview(c.BigSlot, p));
                    Assert.IsTrue(p.Big);
                    var hits = p.Hits.Take(p.Count).ToList();
                    var kills = hits.Where((e, i) => (p.Marks[i] & CastPreview.Mark.Kill) != 0).ToList();
                    Assert.Greater(hits.Count, 0);
                    c.Events.Clear();
                    Assert.IsTrue(c.Play(c.BigSlot));
                    var hit = new HashSet<Foe>();
                    for (int i = 0; i < 200; i++) { Healthy(c); c.Advance(.005f, false); foreach (var ev in c.Events) if (ev.effect == Effect.BigHit) hit.Add(ev.foe); c.Events.Clear(); }
                    foreach (var e in hit) CollectionAssert.Contains(hits, e, "nobody it was not shown on");
                    // Fang bites only the nearest; the other two strike everyone.
                    shown += hits.Count;
                    struck += hits.Count(e => hit.Contains(e) || e.Hp <= 0);
                    felled += kills.Count;
                    fell += kills.Count(e => e.Hp <= 0);
                }
            TestContext.WriteLine($"{struck} of {shown} struck, {fell} of {felled} shown to fall fell");
            Assert.Greater(shown, 10);
            Assert.AreEqual(shown, struck);
            Assert.GreaterOrEqual(fell, felled * .9f);
        }

        [Test]
        public void HeldItWaitsInTheNextFloorAndTheNextClimb()
        {
            var c = Run();
            Earn(c);
            int floor = c.Floor;
            for (int n = 0; n < 60000 && c.Floor == floor && c.State != Phase.Won; n++)
            {
                Healthy(c);
                if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Choose(c.Worn[n % 3]); continue; }
                int at = c.Row.Count > 0 && !c.Row[0].Big ? 0 : c.Row.Count > 1 ? 1 : -1;
                if (at >= 0 && c.Row.Count >= 4) c.Play(at);
                c.Advance(.02f, false);
                c.Events.Clear();
            }
            Assert.GreaterOrEqual(c.BigSlot, 0, "still held on the next floor");
            Assert.LessOrEqual(c.Row.Count, Slots);
            var next = Run(kept: new ClimbKept { Acts = 1, Big = true, Built = 7 });
            Assert.GreaterOrEqual(next.BigSlot, 0, "and in the next climb");
        }

        [Test]
        public void AFirstClimbMeetsItOnFloorThree()
        {
            var c = Run(4, 1, lessons: true);
            Assert.IsFalse(c.HasBig);
            var (blocks, _) = Earn(c);
            Assert.GreaterOrEqual(c.Floor, 3);
            Assert.IsFalse(new MaskClimb(1).HasBig, "the old climb has none");
            Assert.IsFalse(new MaskClimb(1, new ClimbSetup { Tier = 1, Worn = new[] { 0, 1, 2 } }).HasBig, "nor a climb outside a run");
        }

        [Test]
        public void StoneBringsABrokenMaskBack()
        {
            var c = Run(worn: new[] { Stone, Bow, Shell });
            Earn(c);
            c.Masks[Bow] = 0;
            Assert.IsTrue(c.Play(c.BigSlot));
            for (int i = 0; i < 200; i++) { c.Advance(.005f, false); c.Events.Clear(); }
            Assert.IsFalse(c.Broken(Bow));
            Assert.GreaterOrEqual(c.Wards[Stone] + c.Wards[Bow] + c.Wards[Shell], 1);
        }
    }
}
