using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class BuildTrialTests
    {
        string json;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static void Play(BlockFight f, int at)
        {
            Assert.IsTrue(f.Play(at), f.Link?.Name);
            f.Advance(.46, false);
        }

        [TestCase("warrior")]
        [TestCase("mage")]
        [TestCase("rogue")]
        public void EveryOpeningLightsThePromisedBook(string cls)
        {
            Assert.AreEqual(9, Db.Data.Blocks.Links.Count);
            foreach (var item in Db.Data.Blocks.Links.Keys)
            {
                var demo = new BuildTrial(cls, item);
                var f = demo.Start();
                int at = 0;
                Assert.AreEqual(item, f.Hero.Weapon.Id);
                Assert.AreEqual(demo.Book.Id, f.Kit.Kinds[2].Id);
                switch (f.Link.Rule)
                {
                    case "relay": case "root": Play(f, 0); break;
                    case "pinch": at = 1; break;
                    case "parry":
                        at = 1;
                        f.Advance(f.UntilHit - .4, false);
                        Assert.Zero(f.LitSlots);
                        Assert.IsTrue(f.Defend());
                        f.Advance(.55, false);
                        Assert.AreEqual(1, f.Clean);
                        break;
                    case "shed":
                        Assert.IsTrue(f.Fire());
                        f.Advance(.46, false);
                        break;
                    case "arc": case "gale": case "last":
                        Play(f, 0);
                        Assert.Zero(f.LitSlots, item);
                        Play(f, 0);
                        break;
                }
                Assert.AreEqual(3, f.Row[at], item);
                Assert.AreNotEqual(0, f.LitSlots & (1 << at), item);
                int singles = f.Runs[1], triples = f.Runs[3], next = f.Next;
                f.Events.Clear();
                Assert.IsTrue(f.Play(at), item);
                Assert.AreEqual(1, f.LinksUsed, item);
                Assert.AreEqual(singles + 1, f.Runs[1], item);
                Assert.AreEqual(triples, f.Runs[3], item);
                Assert.AreEqual(next, f.Next, item);
                Assert.AreEqual(3, f.Events.Single(e => e.Kind == "run").Left, item);
                Assert.AreEqual(1, f.Events.Count(e => e.Kind == "link"));
                Assert.LessOrEqual(f.Row.Count, f.Rules.Slots);
                Assert.AreEqual(0, demo.Start().LinksUsed, "A new fight carries no charge");
            }
        }

        [Test] public void RelayDoesNotConsumeThePairOrRearmItself()
        {
            var f = new BuildTrial("warrior", "thornheart_blade").Start();
            Play(f, 1);
            Assert.AreEqual(1, f.LitSlots);
            Assert.IsTrue(f.Play(0));
            CollectionAssert.AreEqual(new[] {2,2,2}, f.Row);
            Assert.AreEqual(1, f.Weaves);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "delay" && e.Bonus == 3.5));
            Assert.AreEqual(0, f.LitSlots);
        }

        [Test] public void FrostGroupsInFirstSeenOrderWithoutChangingCounts()
        {
            var f = new BuildTrial("mage", "heartwood_staff").Start();
            Play(f, 1);
            Assert.AreEqual(1, f.LitSlots);
            Assert.IsTrue(f.Play(0));
            CollectionAssert.AreEqual(new[] {2,2,1}, f.Row);
            Assert.AreEqual(1, f.Weaves);
            Assert.AreEqual(0, f.LitSlots);
        }

        [Test] public void PincerHitsFiveTimesAndDealsOnlyWhatFits()
        {
            var f = new BuildTrial("rogue", "briar_fang").Start();
            f.Advance(4.6, false);
            f.Events.Clear(); // Exclude the dagger's automatic attacks before the click.
            Assert.AreEqual(f.Rules.Slots, f.Row.Count);
            Assert.IsTrue(f.Play(1));
            Assert.AreEqual(5, f.Events.Count(e => e.Kind == "hit" || e.Kind == "miss"));
            Assert.AreEqual(f.Rules.Slots, f.Row.Count);
            Assert.AreEqual(1, f.Row.Last());
            Assert.AreEqual(1, f.Weaves);
        }

        [Test] public void LastWordNeedsAChainAndCantFeedItself()
        {
            var f = new BuildTrial("rogue", "galecutter").Start();
            Play(f, 0);
            Play(f, 0);
            Assert.AreEqual(3, f.LitSlots);
            // Boosting Knives adds two blocks. Clearing one single must not charge Last Word again.
            Play(f, 0);
            Assert.Zero(f.LitSlots);
            Assert.AreEqual(1, f.LinksUsed);
            var row = (System.Collections.Generic.List<int>)f.Row;
            row.Clear();
            row.AddRange(new[] {2,3,1});
            Assert.IsTrue(f.Play(0));
            Assert.Zero(f.LitSlots);
        }

        [Test] public void NoRelicNeededForANaturalBookTriple()
        {
            var p = new BuildTrial("warrior", "thornheart_blade").Start().Hero;
            p.Data.Equipment["weapon"] = p.MakeGear(Db.Data.Blocks.Classes["warrior"].Weapon("sword").Item);
            var f = BlockMain.StartFloor(p, 1, new Mulberry32(123), false);
            Assert.IsNull(f.Link);
            var row = (System.Collections.Generic.List<int>)f.Row;
            row.Clear();
            row.AddRange(new[] {3,3,3,1,2});
            Assert.IsTrue(f.Play(2));
            CollectionAssert.AreEqual(new[] {1,1,2}, f.Row);
            Assert.AreEqual(0, f.LinksUsed);
            Assert.AreEqual(1, f.Weaves);
        }

        [Test] public void PocketingIsNotPlayingAndAStoredLinkSurvivesAChangeOfMode()
        {
            var f = new BuildTrial("mage", "thornheart_blade").Start();
            Assert.IsTrue(f.Store(0));
            Assert.Zero(f.LitSlots);
            f = new BuildTrial("mage", "thornheart_blade").Start();
            Play(f, 0);
            f.Toggle();
            Assert.AreEqual(1, f.LitSlots);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.LinksUsed);
            Assert.Zero(f.LitSlots);
        }
    }
}
