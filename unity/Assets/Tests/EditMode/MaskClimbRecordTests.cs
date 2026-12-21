using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The climb's play record (2026-12-21, PlayLog.Climb*) and Defend while it is shown switched off.
    public sealed class MaskClimbRecordTests
    {
        // A clumsy climb: the biggest group about every .6 s, never a Defend; cards as the bots take them.
        static MaskClimb Mash(int seed)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead } });
            float next = 0;
            for (int steps = 0; steps < 150 * 60 * 14; steps++)
            {
                if (c.State == Phase.Won || c.State == Phase.Lost) break;
                if (c.State == Phase.Choosing) { c.Choose(c.Worn[c.Floor % 3]); next = 0; continue; }
                if (c.State == Phase.Waiting || c.Time >= next)
                {
                    int p = -1, best = 0;
                    for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (c.Span(k) > best) { best = c.Span(k); p = k; }
                    if (p >= 0 && c.Play(p)) next = c.Time + .6f;
                }
                c.Advance(1f / 150, false);
                c.Events.Clear();
            }
            return c;
        }

        [Test]
        public void ASimulatedClimbGivesAWellFormedRecord()
        {
            var c = Mash(3);
            Assert.That(c.State == Phase.Won || c.State == Phase.Lost, "the climb ended");
            var lines = new List<string> { PlayLog.ClimbStartLine(c, 0) };
            int breaks = 0, floors = 0;
            lines.AddRange(PlayLog.ClimbLinesSince(c, ref breaks, ref floors, 1));
            lines.Add(PlayLog.ClimbEndLine(c, c.State == Phase.Won ? "won" : "lost", 12, 2));
            var parsed = lines.Select(JObject.Parse).ToList();
            Assert.That(parsed.All(o => o["t"] != null && o["e"] != null));

            var start = parsed[0];
            Assert.AreEqual("climb_start", (string)start["e"]);
            Assert.AreEqual(1, (int)start["tier"]);
            Assert.AreEqual(1, (int)start["depth"]);
            Assert.AreEqual(3, (int)start["seed"]);
            CollectionAssert.AreEqual(new[] { "Ranger", "Fire", "Necromancer" }, start["worn"].Select(w => (string)w).ToArray());

            var floorLines = parsed.Where(o => (string)o["e"] == "climb_floor").ToList();
            Assert.AreEqual(c.FloorsDone.Count, floorLines.Count);
            Assert.AreEqual(c.State == Phase.Won ? Last : c.Floor - 1, floorLines.Count);
            foreach (var f in floorLines)
            {
                Assert.Greater((double)f["s"], 0);
                Assert.AreEqual(3, ((JObject)f["health"]).Count);
            }

            var breakLines = parsed.Where(o => (string)o["e"] == "climb_break").ToList();
            Assert.AreEqual(c.Breaks.Count, breakLines.Count);
            foreach (var b in breakLines)
            {
                Assert.That((string)b["how"] == "swing" || (string)b["how"] == "charge");
                Assert.That((int)b["floor"] >= 1 && (int)b["floor"] <= Last);
                Assert.IsNotNull(b["mask"]);
            }
            // A lost climb broke all three masks on its last floor (a mask broken earlier comes back between floors).
            if (c.State == Phase.Lost) Assert.AreEqual(3, breakLines.Count(b => (int)b["floor"] == c.Floor));

            var end = parsed.Last();
            Assert.AreEqual("climb_end", (string)end["e"]);
            Assert.AreEqual(c.Floor, (int)end["floor"]);
            Assert.AreEqual(12, (int)end["ink"]);
            var casts = (JObject)end["casts"];
            Assert.AreEqual(c.Casts[1] + c.Casts[2] + c.Casts[3], (int)casts["1"] + (int)casts["2"] + (int)casts["3"]);
            Assert.Greater((int)casts["1"] + (int)casts["2"] + (int)casts["3"], 0);
            // Never defended: nothing blocked, no press wasted; swings and charges landed.
            Assert.AreEqual(0, (int)end["swings_blocked"]);
            Assert.AreEqual(0, (int)end["defend_wasted"]);
            Assert.Greater((int)end["swings_landed"] + (int)end["charges_taken"], 0);
        }

        [Test]
        public void ADefendPressWhileItIsShownOffDoesNothingAndCostsNothing()
        {
            int seen = 0;
            foreach (int seed in new[] { 1, 2, 3, 4 })
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead } });
                c.Play(0);
                for (int i = 0; i < 150 * 120 && c.State == Phase.Fighting && seen < 8; i++)
                {
                    foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                    if (c.DefendOff && c.Rest <= 0)
                    {
                        Assert.IsFalse(c.Defend(), "a press while off is refused");
                        Assert.AreEqual(0, c.Rest, "and starts no rest");
                        Assert.AreEqual(0, c.Guard, "and raises no guard");
                        seen++;
                    }
                    c.Advance(1f / 150, false);
                    // Each monster falls after its first blow, so the waves (and their chargers) come on.
                    foreach (var ev in c.Events) if (ev.effect == Effect.Hurt) ev.foe.Hp = 0;
                    c.Events.Clear();
                }
            }
            Assert.Greater(seen, 0, "a charge came and Defend was off");
        }

        [Test]
        public void AGuardThatBlocksNothingCountsAsWasted()
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead } });
            c.Play(0);
            // At once, long before any swing: the guard runs out with nothing blocked.
            Assert.IsTrue(c.Defend());
            for (int i = 0; i < 150; i++) { c.Advance(1f / 150, false); c.Events.Clear(); }
            Assert.AreEqual(1, c.GuardsWasted);
            Assert.AreEqual(0, c.SwingsBlocked);
        }
    }
}
