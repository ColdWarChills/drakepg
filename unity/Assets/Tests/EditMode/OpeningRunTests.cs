using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class OpeningRunTests
    {
        [SetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [Test]
        public void OpeningIsPlayableBeforeTheClockAndRetryRebuildsIt()
        {
            var original = Db.Monster("thornback_boar").Hp;
            var f = OpeningRun.Wood.Start();
            Assert.AreEqual(2, f.Advance(0, false).Count(e => e.Kind == "sight"));
            Assert.AreEqual(0, f.Real);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.LitSlots);
            f.Advance(.5, false);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.LinksUsed);
            Assert.IsTrue(f.Line.All(b => b.Enemy.Hp < b.Enemy.MaxHp));
            var again = OpeningRun.Wood.Start();
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 1, 3, 2 }, again.Row);
            Assert.AreEqual(0, again.LinksUsed);
            Assert.AreEqual(original, Db.Monster("thornback_boar").Hp);
        }

        [Test]
        public void RearKillsNeverPullTheNextPackEarly()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            f.Line[2].Enemy.Hp = 0;
            f.Advance(.01, false);
            Assert.AreEqual(6, f.Waiting);
            Assert.AreEqual(2, f.Line.Count);
            f.Enemy.Hp = 0;
            f.Advance(.01, false);
            Assert.AreEqual(1, f.Wave);
            Assert.Less(f.WalkIn, f.Rules.WalkIn);
            f.Advance(f.WalkIn + .01, false);
            f.Enemy.Hp = 0;
            var events = f.Advance(.01, false);
            Assert.AreEqual(2, f.Wave);
            Assert.AreEqual(3, f.Line.Count);
            Assert.AreEqual(3, f.Waiting);
            Assert.AreSame(f.Battle, f.Line[0]);
            CollectionAssert.AreEqual(new[] { "next", "sight", "sight" },
                events.Where(e => e.Kind == "next" || e.Kind == "sight").Select(e => e.Kind));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void CleanBlockOnlyDrawsIntoFreeSlots(int free)
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(f.UntilHit - .3, false);
            // Keep the next timed draw outside the observation window.
            f.Drop = 0;
            var row = (System.Collections.Generic.List<int>)f.Row;
            row.RemoveRange(row.Count - free, free);
            Assert.IsTrue(f.Defend());
            int lost = f.Lost;
            var events = f.Advance(.31, false);
            Assert.AreEqual(1, f.Clean);
            int drawn = System.Math.Min(2, free);
            Assert.AreEqual(f.Rules.Slots - free + drawn, f.Row.Count);
            Assert.AreEqual(lost, f.Lost);
            Assert.AreEqual(drawn, events.Where(e => e.Kind == "counter").Sum(e => e.Left));
        }

        [Test]
        public void BothStagesCanBeClearedAndReplayDoesNotCarryDamage()
        {
            foreach (var run in new[] { OpeningRun.Wood, OpeningRun.Bridge })
            {
                var art = Resources.Load<Sprite>("Opening/" + run.Art);
                Assert.IsNotNull(art);
                Assert.AreEqual(32f / 9, art.rect.width / art.rect.height, .001f);
                var f = run.Start();
                var bot = new BlockBot(BlockBot.Style.Good, 812);
                while (!f.Over && f.Real < 120)
                {
                    f.Advance(.1, bot.Slow(f));
                    bot.Act(f);
                    Assert.LessOrEqual(f.Line.Count, OpeningRun.Pack);
                }
                Assert.IsTrue(f.Won, run.Name);
                Assert.AreEqual(f.Chain.Count, f.Beaten);
                var retry = run.Start();
                Assert.AreEqual(retry.Hero.MaxHp, retry.Hero.Hp);
            }
        }
    }
}
