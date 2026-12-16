using System.Collections.Generic;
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

        static List<int> RowOf(BlockFight f) => (List<int>)f.Row;

        static BlockFight Clear(OpeningRun stage, Player hero)
        {
            var f = stage.Start(hero);
            f.Advance(0, false);
            for (int i = 0; i <= f.Chain.Count && !f.Over; i++)
            {
                foreach (var b in f.Line) b.Enemy.Hp = 0;
                f.Advance(.02, false);
            }
            Assert.IsTrue(f.Won);
            return f;
        }

        [Test]
        public void FirstClearsSurviveReloadAndTownChoicesReachTheBridge()
        {
            var wood = OpeningRun.Wood;
            var bridge = OpeningRun.Bridge;
            var p = OpeningRun.NewMage();
            Assert.Throws<System.InvalidOperationException>(() => bridge.Start(p));
            double coins = p.Gold;
            int level = p.Level;
            Assert.AreEqual(1, level);
            var f = Clear(wood, p);
            Assert.AreEqual(p.MaxHp, f.Hero.MaxHp);
            Assert.AreEqual(0, p.Data.StatPoints);
            var reward = wood.Collect(p, f);
            Assert.AreEqual(f.Chain.Sum(m => m.Xp), reward.xp);
            Assert.AreEqual(coins + reward.gold, p.Gold);
            Assert.Greater(reward.gold, 0);
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.AreEqual(Db.Data.TownStart.RoomId, p.Data.Location.RoomId);
            Assert.AreEqual(p.Data.Location.RoomId, p.Data.LastTown);
            Assert.AreEqual("heartwood_staff", p.Weapon.Id);
            Assert.IsTrue(wood.Cleared(p));
            Assert.IsNotNull(BlockBooks.Owed(p));
            Assert.IsNull(Books.LevelBookDue(p, true));
            Assert.AreEqual(0, wood.Collect(p, Clear(wood, p)).xp);
            Assert.AreEqual(coins + reward.gold, p.Gold);
            var book = BlockBooks.Offered(p).First();
            Assert.IsTrue(BlockBooks.Take(p, book.Id));
            BlockBooks.Paid(p, BlockBooks.Owed(p));
            Assert.IsTrue(BlockBooks.Place(p, "frost", 1));
            Assert.AreEqual(3, p.Level);
            Assert.IsNull(Perks.Pending(p));
            var b = Clear(bridge, p);
            Assert.AreEqual("frost", b.Kit.Kinds[0].Id);
            Assert.IsTrue(BlockBooks.Owns(b.Hero, book));
            Assert.Greater(bridge.Collect(p, b).levels, 0);
            Assert.AreEqual(4, p.Level);
            var perk = Perks.Pending(p).Options[0];
            Assert.IsTrue(Perks.Pick(p, perk));
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.Contains(perk, bridge.Start(p).Hero.Data.Perks);
            Assert.Greater(p.Level, level);
            Assert.IsTrue(bridge.Cleared(p));
            Assert.IsNotNull(BlockBooks.Owed(p));
        }

        [Test]
        public void MagePerksRecognizeTheEquippedBooksAndImproveSupport()
        {
            var p = OpeningRun.NewMage();
            p.AddXp(OpeningRun.Wood.Roster().Concat(OpeningRun.Bridge.Roster()).Sum(s => s.Def.Xp));
            var cold = Perks.WorksWith(p, Db.Perk("biting_cold"), true);
            Assert.IsTrue(cold.Blocks.Any(m => m.Id == "frost"));
            Assert.IsTrue(Perks.Pick(p, "deep_breath"));
            Assert.IsTrue(BlockBooks.Place(p, "support", 3));
            var heal = Perks.WorksWith(p, Db.Perk("deep_breath"), true);
            Assert.IsTrue(heal.Blocks.Any(m => m.Id == "support"));
            var f = OpeningRun.Wood.Start(p);
            f.Hero.Data.Hp = 1;
            RowOf(f).Clear();
            RowOf(f).Add(3);
            Assert.IsTrue(f.Play(0));
            Assert.Greater(f.Hero.Hp - 1, JsMath.Round(f.Hero.MaxHp * f.Kit.Kinds[2].Heal[0]));
        }

        [Test]
        public void AFullShelfPaysGoldWithoutPromisingABook()
        {
            var p = OpeningRun.NewMage();
            foreach (var book in BlockBooks.Pool(p)) BlockBooks.Take(p, book.Id);
            var stage = OpeningRun.Wood;
            var f = Clear(stage, p);
            var before = p.Gold;
            var reward = stage.Collect(p, f);
            Assert.IsFalse(reward.book);
            Assert.IsNull(BlockBooks.Owed(p));
            Assert.AreEqual(before + reward.gold, p.Gold);
            Assert.Greater(reward.gold, f.Chain.Sum(m => m.Gold.Average()));
        }

        [Test]
        public void LosingDoesNotSpendTownPotionsOrPayOut()
        {
            var p = OpeningRun.NewMage();
            var f = OpeningRun.Wood.Start(p);
            double coins = p.Gold;
            int count = p.CountItem(f.PotionId);
            f.Hero.RemoveItem(f.PotionId);
            f.Hero.Data.Hp = 0;
            Assert.AreEqual(0, OpeningRun.Wood.Collect(p, f).gold);
            Assert.AreEqual(coins, p.Gold);
            Assert.AreEqual(count, p.CountItem(f.Rules.Potion));
            Assert.IsFalse(OpeningRun.Wood.Cleared(p));
            Assert.IsFalse(p.IsDead);
        }

        [Test]
        public void MapPackKeepsFastInputAndOneEncounterReward()
        {
            var hero = OpeningRun.NewMage();
            var monster = Db.Monster("thornback_boar");
            BlockFight Start() => BlockMain.Start(hero, monster, "thornwood", "thornwood_path", new Mulberry32(7), true, out _);
            Assert.IsFalse(Start().FastHand);
            OpeningRun.Wood.Collect(hero, Clear(OpeningRun.Wood, hero));
            var f = Start();
            Assert.IsNull(f.RunStage);
            Assert.IsTrue(f.Crowd);
            Assert.AreEqual(f.Chain.Count, f.Chain.Distinct().Count());
            Assert.AreEqual(f.Stream.Drop, f.DropTime);
            f.Advance(0, false);
            Assert.AreEqual(1, f.Line.Count);
            f.Advance(f.Stream.PackGap + .01, false);
            Assert.Greater(f.Line.Count, 1);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(0, f.Lock);
            for (int i = 0; i <= f.Chain.Count && !f.Over; i++)
            {
                foreach (var target in f.Line) target.Enemy.Hp = 0;
                f.Advance(.02, false);
            }
            Assert.IsTrue(f.Won);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.IsNotNull(f.Battle.Rewards);
            Assert.IsTrue(f.Battle.NoMana);
        }

        [Test]
        public void OpeningIsPlayableBeforeTheClockAndRetryRebuildsIt()
        {
            var original = Db.Monster("thornback_boar").Hp;
            var pixie = Db.Monster("hedge_pixie").Attacks[0].Power;
            var f = OpeningRun.Wood.Start();
            Assert.AreEqual(f.RunStage.Def.Start - 1, f.Advance(0, false).Count(e => e.Kind == "sight"));
            Assert.AreEqual(0, f.Real);
            CollectionAssert.AreEqual(f.RunStage.Def.Hand, f.Row);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.LitSlots);
            f.Advance(.5, false);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.LinksUsed);
            var again = OpeningRun.Wood.Start();
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 1, 3, 2 }, again.Row);
            Assert.AreEqual(0, again.LinksUsed);
            Assert.AreEqual(again.Hero.MaxHp, again.Hero.Hp);
            // Tuned copies only: the monster database keeps its own numbers.
            Assert.AreEqual(original, Db.Monster("thornback_boar").Hp);
            Assert.AreEqual(pixie, Db.Monster("hedge_pixie").Attacks[0].Power);
        }

        [Test]
        public void RetryDealsTheSameFight()
        {
            string Run(OpeningRun stage)
            {
                var f = stage.Start();
                var bot = new BlockBot(BlockBot.Style.Plain, 5);
                var log = new List<string>();
                while (!f.Over && f.Real < 200)
                {
                    f.Advance(.1, bot.Slow(f));
                    bot.Act(f);
                    log.Add($"{f.Beaten}:{f.Hero.Hp}:{f.Line.Count}:{string.Join(",", f.Row)}");
                }
                return string.Join("|", log);
            }
            foreach (var stage in new[] { OpeningRun.Wood, OpeningRun.Bridge })
                Assert.AreEqual(Run(stage), Run(stage), stage.Name);
        }

        [Test]
        public void HpStepsComeFromTheData()
        {
            foreach (var stage in new[] { OpeningRun.Wood, OpeningRun.Bridge })
            {
                var f = stage.Start();
                var want = new List<(string id, double hp, bool small)>();
                foreach (var g in stage.Def.Roster)
                    if (g.Big != null) want.Add((g.Big, g.Hp, false));
                    else for (int i = 0; i < g.Small.Count; i++) want.Add((g.Small[i], g.Hps[i], true));
                Assert.AreEqual(want.Count, f.Chain.Count, stage.Name);
                Assert.That(f.Chain.Count, Is.InRange(14, 18), stage.Name);
                for (int i = 0; i < want.Count; i++)
                {
                    Assert.AreEqual(want[i].id, f.Chain[i].Id);
                    Assert.AreEqual(want[i].hp, f.Chain[i].Hp, $"{stage.Name} {i}");
                    Assert.AreEqual(want[i].small, f.IsSmall(f.Chain[i]));
                    Assert.AreEqual(want[i].small ? stage.Stream.Small : 1, f.SizeOf(f.Chain[i]));
                    var own = Db.Monster(want[i].id).Attacks;
                    for (int k = 0; k < own.Count; k++)
                        Assert.AreEqual(own[k].Power * (want[i].small ? stage.Stream.SmallHit : stage.Def.Hit), f.Chain[i].Attacks[k].Power, 1e-9);
                }
            }
        }

        [Test]
        public void MonstersSetOutOnAClockUpToTheCap()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            int start = f.Line.Count, cap = f.Stream.Cap;
            Assert.AreEqual(f.RunStage.Def.Start, start);
            // Nobody touches anything: the line fills on the clock up to the cap, never past it, with no kill needed.
            int furthest = start - 1;
            for (int i = 0; i < 200; i++)
            {
                f.Advance(.1, false);
                if (f.Over) break;
                furthest = Mathf.Max(furthest, f.Line.Max(b => f.IndexOf(b.Enemy.Def)));
                Assert.LessOrEqual(f.Line.Count, cap);
                Assert.LessOrEqual(f.Line.Count(b => !f.IsSmall(b.Enemy.Def)), f.Stream.Bigs);
            }
            Assert.Greater(furthest, start - 1, "more set out on the clock");
            // A healthy big one no longer holds the next pack back.
            var g = OpeningRun.Wood.Start();
            g.Advance(0, false);
            while (g.IsSmall(g.Enemy.Def) && g.Real < 30)
            {
                foreach (var b in g.Line) if (g.IsSmall(b.Enemy.Def)) b.Enemy.Hp = 0;
                g.Advance(.01, false);
            }
            g.Advance(g.Stream.Every + .05, false);
            Assert.IsTrue(g.Line.Skip(1).Any(b => g.IsSmall(b.Enemy.Def)));
            Assert.Greater(g.Enemy.Hp, g.Enemy.MaxHp / 2);
        }

        [Test]
        public void PressesSpendTheLiveRowWithoutWaitingForAnAnimation()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            Assert.IsTrue(f.Play(0)); // Fire pair
            Assert.IsTrue(f.Play(0)); // gold Wind
            Assert.AreEqual(1, f.LinksUsed);
            Assert.IsTrue(f.Defend());
            for (int i = 0; i < f.Rules.Slots && f.Row.Count > 0; i++) Assert.IsTrue(f.Play(0));
            Assert.AreEqual(0, f.Real);
            Assert.AreEqual(0, f.Row.Count);
            Assert.IsFalse(f.Play(0));
            f.Advance(f.DropTime, false);
            Assert.AreEqual(1, f.Row.Count);
            Assert.IsTrue(f.Play(0));
        }

        [TestCase(0)]
        [TestCase(.25)]
        [TestCase(.9)]
        public void SpendingTheLastTileKeepsTheNextDrawOnTime(double elapsed)
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(f.DropTime * elapsed, false);
            var row = RowOf(f);
            row.Clear();
            row.Add(1);
            int next = f.Next;
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(0, f.Lock);
            Assert.AreEqual(f.DropTime * elapsed, f.Drop, 1e-6);
            f.Advance(f.DropTime * (1 - elapsed) - .01, false);
            Assert.IsEmpty(f.Row);
            f.Advance(.01, false);
            CollectionAssert.AreEqual(new[] { next }, f.Row);
        }

        [Test]
        public void EveryPixieAttacksWhileTheFirstIsStillAlive()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            var front = f.Battle;
            f.Swing = -10;
            var hits = f.Advance(f.CastTime + f.Stream.Stagger * 2 + .01, false)
                .Where(e => e.Source == "enemy" && (e.Kind == "hit" || e.Kind == "miss")).ToList();
            Assert.AreSame(front, f.Battle);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, hits.Select(e => e.Place));
            Assert.Less(f.Hero.Hp, f.Hero.MaxHp);
            Assert.IsTrue(f.Line.Take(3).All(b => f.ApproachOf(b) == 1));
        }

        [Test]
        public void DefendRepelsThePackAndDealsOneCounter()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            f.Swing = -10;
            f.Advance(f.UntilHit - .1, false);
            RowOf(f).Clear();
            Assert.IsTrue(f.Defend());
            var events = f.Advance(.11 + f.Stream.Stagger * 2, false);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, events.Where(e => e.Kind == "repel").Select(e => e.Place));
            Assert.AreEqual(f.Stream.Counter, events.Where(e => e.Kind == "counter").Sum(e => e.Left));
            Assert.AreEqual(1, f.Clean);
            Assert.IsTrue(f.Line.Take(3).All(b => f.ApproachOf(b) < 1));
        }

        [Test]
        public void FasterFollowerGivesTheWarningAndAnUnseenOneCannotHit()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            f.Swing = -10;
            f.Cast = -2;
            Assert.AreSame(f.Line[1], f.NextAttacker);
            f.Seen = b => b == f.Battle;
            var events = f.Advance(f.CastTime + 1, false);
            Assert.IsFalse(events.Any(e => e.Source == "enemy" && e.Place > 0));
            Assert.AreSame(f.Battle, f.NextAttacker);
        }

        [Test]
        public void AThroughShotHurtsOneStillOnTheWayAndItCounts()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            // Let the line fill, then a run of 3 Wind (through) reaches the last one, which has only just set out.
            while (f.Line.Count < f.Stream.Cap && f.Real < 20) f.Advance(.1, false);
            int last = f.Line.Count - 1;
            var far = f.Line[last];
            Assert.Greater(f.Stream.Reach.Through.Length, last);
            var row = RowOf(f);
            row.Clear();
            row.AddRange(new[] { 2, 2, 2 });
            f.Lock = 0;
            Assert.IsTrue(f.Play(0));
            Assert.Less(far.Enemy.Hp, far.Enemy.MaxHp, "the one at the back is hurt");
            Assert.IsTrue(f.Events.Any(e => e.Kind == "hit" && e.Place == last && e.Damage > 0));
            // Everyone in front of it falls: it reaches the front hurt (or falls on the way).
            int hurt = f.ArrivedHurt, fell = f.FellOnWay;
            while (f.Battle != far && !f.Over && far.Enemy.Hp > 0 && f.Real < 100)
            {
                foreach (var b in f.Line) if (b != far) b.Enemy.Hp = 0;
                f.Advance(.05, false);
            }
            Assert.IsTrue(f.ArrivedHurt > hurt || f.FellOnWay > fell);
        }

        [Test]
        public void OnePastTheEdgeCannotBeKilledButCanOnceOnScreen()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            // The start's line stands on screen; wait for one to set out (it is past the right edge for Stream.Unseen s).
            while (!f.Line.Any(b => !f.OnScreen(b)) && f.Real < 30) f.Advance(.02, false);
            var far = f.Line.First(b => !f.OnScreen(b));
            Assert.IsFalse(f.OnScreen(far));
            Assert.IsTrue(f.OnScreen(f.Line[0]), "the front is on screen");
            far.Enemy.Hp = 2;
            Play(f, 2, 2, 2);
            Assert.AreEqual(f.Stream.Floor, far.Enemy.Hp, "left at the floor");
            Assert.IsTrue(f.Line.Contains(far));
            Assert.IsFalse(f.Kills.Any(k => !k.seen));
            // On screen now: the same shot kills it, where it can be seen.
            f.Advance(f.Stream.Unseen, false);
            Assert.IsTrue(f.OnScreen(far));
            Play(f, 2, 2, 2);
            Assert.LessOrEqual(far.Enemy.Hp, 0);
            f.Advance(.01, false);
            Assert.IsFalse(f.Line.Contains(far));
            Assert.IsTrue(f.Kills.All(k => k.seen));
        }

        [Test]
        public void TheViewDecidesWhatIsOnScreen()
        {
            // With the fight's view saying where each is drawn (BlockFight.Seen), its word counts, not the clock.
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            var front = f.Line[0];
            bool shown = false;
            f.Seen = b => shown;
            Assert.IsFalse(f.OnScreen(front));
            front.Enemy.Hp = 2;
            Play(f, 1, 1, 1);
            Assert.AreEqual(f.Stream.Floor, front.Enemy.Hp, "not drawn yet: left at the floor");
            f.Advance(.01, false);
            Assert.IsTrue(f.Line.Contains(front));
            shown = true;
            Play(f, 1, 1, 1);
            f.Advance(.01, false);
            Assert.IsFalse(f.Line.Contains(front));
            Assert.IsTrue(f.Kills.All(k => k.seen));
        }

        static void Play(BlockFight f, params int[] blocks)
        {
            var row = RowOf(f);
            row.Clear();
            row.AddRange(blocks);
            f.Lock = 0;
            Assert.IsTrue(f.Play(0));
        }

        [Test]
        public void TheOpeningPackStandsInFrontOnScreen()
        {
            foreach (var stage in new[] { OpeningRun.Wood, OpeningRun.Bridge })
            {
                var f = stage.Start();
                f.Advance(0, false);
                Assert.AreEqual(stage.Def.Start, f.Line.Count);
                Assert.IsTrue(f.Line.All(b => f.IsSmall(b.Enemy.Def) && f.OnScreen(b)), stage.Name);
            }
        }

        [Test]
        public void NoBlockedTimeWhenTheFrontOneFalls()
        {
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            f.Advance(.5, false);
            var next = f.Line[1];
            double due = f.SecondsTo(next);
            f.Enemy.Hp = 0;
            f.Advance(.01, false);
            Assert.AreSame(next, f.Battle, "the next one takes the front at once");
            Assert.IsFalse(f.Walking);
            Assert.AreEqual(0, f.WalkIn);
            Assert.AreEqual(due - .01, f.UntilHit, 1e-6, "its attack carries on as it takes the front");
            var row = RowOf(f);
            row.Clear();
            row.Add(1);
            f.Lock = 0;
            Assert.IsTrue(f.CanPlay(0));
            double hp = next.Enemy.Hp;
            Assert.IsTrue(f.Play(0));
            Assert.Less(next.Enemy.Hp, hp);
            // The line never runs dry while there are more to come.
            foreach (var b in f.Line) b.Enemy.Hp = 0;
            f.Advance(.01, false);
            Assert.IsFalse(f.Over);
            Assert.GreaterOrEqual(f.Line.Count, 1);
            Assert.IsFalse(f.Walking);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void CleanBlockOnlyDrawsIntoFreeSlots(int free)
        {
            // A big one in front (the opening pack cut down), so the swing cannot end its cast first.
            var f = OpeningRun.Wood.Start();
            f.Advance(0, false);
            while (f.IsSmall(f.Enemy.Def) && f.Real < 30)
            {
                foreach (var b in f.Line) if (f.IsSmall(b.Enemy.Def)) b.Enemy.Hp = 0;
                f.Advance(.01, false);
            }
            f.Advance(f.UntilHit - .3, false);
            // Keep the next timed draw outside the observation window.
            f.Drop = 0;
            var row = RowOf(f);
            while (row.Count < f.Rules.Slots) row.Add(1);
            row.RemoveRange(row.Count - free, free);
            Assert.IsTrue(f.Defend());
            int lost = f.Lost;
            var events = f.Advance(.31, false);
            Assert.AreEqual(1, f.Clean);
            int drawn = System.Math.Min(f.Stream.Counter, free);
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
                while (!f.Over && f.Real < 200)
                {
                    f.Advance(.1, bot.Slow(f));
                    bot.Act(f);
                    Assert.LessOrEqual(f.Line.Count, f.Stream.Cap);
                }
                Assert.IsTrue(f.Won, run.Name);
                Assert.AreEqual(f.Chain.Count, f.Beaten);
                Assert.AreEqual(f.Chain.Count, f.Kills.Count);
                var retry = run.Start();
                Assert.AreEqual(retry.Hero.MaxHp, retry.Hero.Hp);
            }
        }

        [Test]
        public void TheCampaignLineIsUnchanged()
        {
            // A normal chain of six: the line holds the one in front and BlockData.Sight behind it, refills on a kill, and the
            // next walks in for BlockData.WalkIn with attacks held, as before the opening's stream.
            var hero = BlockFight.Starter("mage");
            var chain = new[] { "thornback_boar", "thornback_boar", "thornback_boar", "thornback_boar", "thornback_boar", "thornback_boar" }.Select(Db.Monster).ToArray();
            var f = new BlockFight(hero, BlockBuild.Start("mage"), chain, new Mulberry32(3));
            f.Advance(0, false);
            Assert.IsNull(f.Stream);
            Assert.AreEqual(1 + f.Rules.Sight, f.Line.Count);
            Assert.AreEqual(f.Rules.Drop, f.DropTime);
            f.Advance(4, false);
            Assert.AreEqual(1 + f.Rules.Sight, f.Line.Count, "no clock sets anyone out");
            f.Enemy.Hp = 0;
            f.Advance(.01, false);
            Assert.IsTrue(f.Walking);
            Assert.Greater(f.WalkIn, f.Rules.WalkIn - .05);
            Assert.AreEqual(3, f.Line.Count);
            var row = RowOf(f);
            row.Clear();
            row.Add(1);
            f.Lock = 0;
            Assert.IsFalse(f.CanPlay(0), "attacks wait for the walk-in");
            Assert.AreEqual(2, f.Waiting);
        }
    }
}
