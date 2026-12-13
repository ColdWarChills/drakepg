using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class BlockFightTests
    {
        sealed class Dice : IRng
        {
            public readonly Queue<double> Script = new Queue<double>();
            public double Next() => Script.Count > 0 ? Script.Dequeue() : .5;
        }

        string json;
        Dice dice;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        // These tests were written for the first feed (6 slots, a block every 3 s, 4 to start) and an unscaled play.
        [SetUp] public void Reset()
        {
            Db.Load(json);
            Cheats.Reset();
            dice = new Dice();
            var b = Db.Data.Blocks;
            b.Slots = 6;
            b.Opening = 4;
            b.Drop = 3;
            b.FastDrop = 2.6;
            b.Play = 1;
        }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        BlockFight Fight(string cls = "mage", bool board = false)
        {
            var f = new BlockFight(cls, "thornheart", board, dice);
            var p = f.Hero;
            p.Data.Equipment["body"] = p.MakeGear("travel_garb");
            p.Data.BaseStats.Int = p.Data.BaseStats.Dex = 15;
            p.Data.BaseStats.Str = 20;
            double power = cls == "warrior" ? 6 : 5;
            p.Weapon.Damage = new[] { power, power };
            p.Weapon.TwoHanded = false;
            return f;
        }

        static void Set(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
        }

        [Test] public void BagAndOverflow()
        {
            var f = Fight("warrior");
            var draws = f.Row.ToList();
            for (int i = 0; i < 5; i++) { draws.Add(f.Next); f.Advance(3, false); }
            foreach (int kind in new[] { 1, 2, 3 }) Assert.AreEqual(3, draws.Count(k => k == kind));
            Assert.AreEqual(6, f.Row.Count);
            Assert.AreEqual(3, f.Lost);
        }

        [Test] public void CloseJoinAndClamp()
        {
            var f = Fight();
            Set(f, 1, 1, 2, 1, 1);
            Assert.IsTrue(f.Play(2));
            Assert.AreEqual(3, f.Run(0));
            Assert.IsFalse(f.Play(1));
            f.Advance(.45, false);
            Assert.IsTrue(f.Play(1));
            CollectionAssert.AreEqual(new[] { 1 }, f.Row);
        }

        // The class numbers on its own hits (BlockClass.Hits: mage 1.07, warrior 0.8) are in these.
        [TestCase("mage", true, 15)]
        [TestCase("mage", false, 18)]
        [TestCase("warrior", true, 17)]
        public void Triple(string cls, bool slow, int expected)
        {
            var f = Fight(cls);
            f.Advance(.05, slow);
            Set(f, 1, 1, 1);
            f.Play(0);
            Assert.AreEqual(expected, f.Events.Single(e => e.Kind == "hit").Damage);
            Assert.AreEqual(3, f.Focus);
        }

        [Test] public void CutPaysOff()
        {
            var f = Fight("rogue");
            Set(f, 1, 1, 1, 2, 2);
            f.Play(0);
            f.Advance(.5, false);
            f.Play(0);
            Assert.AreEqual(15, f.Events.Single(e => e.Kind == "hit").Damage); // rogue's hits x1.26
        }

        [Test] public void CutPaysNowWhilePoisonLasts()
        {
            var f = Fight("rogue");
            var cut = f.Kit.Kinds[1];
            Set(f, 1, 1, 1, 2);
            Assert.IsNull(f.PaysNow(cut));
            Assert.IsNull(f.PaysNow(f.Kit.Kinds[0]), "Poison has no payoff");
            f.Play(0);
            f.Advance(.5, false);
            Assert.AreEqual("poison", f.PaysNow(cut).Status);
            Assert.AreEqual("Hits 50% harder: the foe is Poisoned", f.PaysNowLine(cut));
            f.Advance(30, false);
            if (f.Battle.Statuses("enemy").All(s => s.Def.Id != "poison")) Assert.IsNull(f.PaysNow(cut));
        }

        [Test] public void MageLoopPayoffs()
        {
            var m = Db.Data.Blocks.Classes["mage"];
            Assert.AreEqual("chill", m.Kind("wind").Payoff.Status);
            Assert.AreEqual("weaken", m.Kind("fire").Payoff.Status);
            Assert.AreEqual("burn", m.Kind("frost").Payoff.Status);
            Assert.AreEqual(m.Kind("wind").Payoff.Bonus, m.Kind("fire").Payoff.Bonus);
            Assert.AreEqual(m.Kind("wind").Payoff.Bonus, m.Kind("frost").Payoff.Bonus);
            // Wind's run of 3 always Weakens: Fire pays now, Wind does not.
            var f = Fight();
            Set(f, 2, 2, 2, 1);
            f.Play(0);
            f.Advance(.5, false);
            Assert.AreEqual("weaken", f.PaysNow(f.Kit.Kinds[0])?.Status);
            Assert.IsNull(f.PaysNow(f.Kit.Kinds[1]));
        }

        [Test] public void WarriorLoopPayoffs()
        {
            var w = Db.Data.Blocks.Classes["warrior"];
            Assert.AreEqual("through", w.Kind("strike").Reach);
            Assert.AreEqual("weaken", w.Kind("strike").Payoff.Status);
            Assert.AreEqual("shock", w.Kind("guard").Payoff.Status);
            // Strike's run of 3 always Shocks: Guard pays now, Strike does not; Guard's run of 3 Weakens: then Strike pays too.
            var f = Fight("warrior");
            Set(f, 1, 1, 1, 2, 2, 2);
            f.Play(0);
            f.Advance(.5, false);
            Assert.AreEqual("shock", f.PaysNow(f.Kit.Kinds[1])?.Status);
            Assert.IsNull(f.PaysNow(f.Kit.Kinds[0]));
            Assert.AreEqual("Hits 50% harder: the foe is Shocked", f.PaysNowLine(f.Kit.Kinds[1]));
            f.Play(0);
            f.Advance(.5, false);
            Assert.AreEqual("weaken", f.PaysNow(f.Kit.Kinds[0])?.Status);
        }

        [Test] public void StaffAndFirestormThroughPair()
        {
            var f = Fight(board: true);
            f.Advance(2.4, false);
            Assert.AreEqual(2, f.Events.Single(e => e.Kind == "hit").Damage); // the staff's bolt 0.22
            Assert.AreEqual(2.95, f.Drop, .001);
            f.Advance(.05, true);
            Set(f, 1, 1, 2, 1, 2);
            Assert.AreEqual(1, f.Match);
            Assert.IsTrue(f.Fire());
            Assert.AreEqual(21, f.Events.Single(e => e.Kind == "hit").Damage); // mage hits x1.07
            CollectionAssert.AreEqual(new[] { 1, 2 }, f.Row);
            Assert.AreEqual(0, f.PocketRest);
        }

        [Test] public void FocusAndHandsUseRealSeconds()
        {
            var f = Fight();
            f.Play(0);
            f.Advance(.45, true);
            Assert.IsTrue(f.Ready);
            Assert.AreEqual(.09, f.Time, .001);
            f.Advance(2.55, true);
            Assert.IsTrue(f.Exhausted);
            f.Advance(.75, true);
            Assert.IsFalse(f.Slowed);
            f.Advance(.1, true);
            Assert.IsTrue(f.Slowed);
        }

        [Test] public void PocketWrongDiscardAndRest()
        {
            var f = Fight();
            Set(f, 3, 1, 1, 2);
            Assert.IsTrue(f.Store(0));
            Assert.IsTrue(f.Wrong(0));
            f.Advance(.45, false);
            Assert.IsTrue(f.Discard(0));
            for (int i = 0; i < 3; i++)
            {
                f.Advance(.45, false);
                Assert.IsTrue(f.Store(0));
                Assert.IsFalse(f.Discard(0));
            }
            f.Advance(.45, false);
            Assert.IsTrue(f.Armed);
            Assert.IsTrue(f.Fire());
            Assert.AreEqual(12, f.PocketRest);
            f.Advance(11.9, false);
            Assert.IsFalse(f.Store(0));
            f.Advance(.1, false);
            Assert.IsTrue(f.Store(0));
        }

        [Test] public void CleanCrushAndPotionOutsideLock()
        {
            var f = Fight();
            f.Advance(15.2, false);
            Assert.AreEqual("Root Crush", f.Battle.Intent.Name);
            f.Advance(4.5, false);
            f.Defend();
            Assert.IsTrue(f.Potion());
            Assert.IsFalse(f.Potion());
            f.Focus = 1;
            dice.Script.Enqueue(.5); // next intent
            dice.Script.Enqueue(.5); // landed
            dice.Script.Enqueue(0);   // lowest damage
            f.Advance(.4, false);
            Assert.AreEqual(23, f.Events.Single(e => e.Source == "enemy" && e.Kind == "hit").Damage);
            Assert.AreEqual(1, f.Clean);
            Assert.AreEqual(3.6, f.Rest, .001);
            Assert.AreEqual(1.78, f.Focus, .001);
        }

        [Test] public void MissTimedPressAndHalfSpeedChange()
        {
            var f = Fight();
            f.Advance(15.2, false);
            f.Defend();
            f.Advance(4.89, false);
            Assert.IsFalse(f.Defend());
            f.Enemy.Hp = f.Enemy.MaxHp / 2;
            f.Advance(.1, false);
            Assert.AreEqual(2.6, f.DropTime);
            Assert.AreEqual(1.2, f.CastSpeed);
            Assert.AreEqual(0, f.Clean);
        }

        [Test] public void MonsterAndTickMatchTurnCombat()
        {
            var f = Fight();
            var old = new Battle(BlockFight.Starter("mage"), Db.Monster("thornheart"), new Dice());
            old.Player.Data.Equipment["body"] = old.Player.MakeGear("travel_garb");
            old.Player.Data.BaseStats.Dex = 15;
            var expected = old.Attack().Single(e => e.Source == "enemy" && e.Kind == "hit");
            f.Advance(7.6, false);
            Assert.AreEqual(expected.Damage, f.Events.Single(e => e.Source == "enemy" && e.Kind == "hit").Damage);
            Set(f, 1, 1, 1);
            f.Play(0);
            var s = f.Battle.Statuses("enemy").Single();
            Assert.AreEqual(15.6, f.Remaining(s), .001);
            var oldTick = new Battle(BlockFight.Starter("mage"), Db.Monster("thornheart"), new Dice());
            var statuses = (List<ActiveStatus>)oldTick.Statuses("enemy");
            statuses.Add(new ActiveStatus { Def = s.Def, Tick = s.Tick, Element = s.Element, Turns = 3 });
            f.Advance(5.2, false);
            Assert.AreEqual(oldTick.Attack().Single(e => e.Kind == "tick").Damage, f.Events.Single(e => e.Kind == "tick").Damage);
            f.Advance(10.4, false);
            Assert.AreEqual(0, f.Battle.Statuses("enemy").Count);
        }

        [Test] public void GuardMultipliesCoverButTwoCoversDoNotStack()
        {
            var f = Fight("warrior");
            f.Advance(6.7, false);
            Set(f, 2, 2, 2);
            f.Play(0);
            f.Advance(.5, false);
            f.Defend();
            f.Shield = 2;
            f.Advance(.4, false);
            var hit = f.Events.Single(e => e.Kind == "hit" && e.Source == "enemy");
            // Average Bramble Lash, Weaken from Guard, armor, one cover, and the next-hit reduction.
            Assert.AreEqual(JsMath.Round(27 * .75 * 30 / 33 * .4 * .35), hit.Damage);
            Assert.AreEqual(0, f.Guard);
            Assert.AreEqual(1, f.Clean);
            Assert.AreEqual(0, f.Crushes);
        }

        [Test] public void CleanDodgeKeepsGuard()
        {
            var f = Fight("warrior");
            f.Advance(7.1, false);
            f.Guard = 2;
            f.GuardFactor = .65;
            f.Defend();
            dice.Script.Enqueue(.5);
            dice.Script.Enqueue(.999);
            f.Advance(.5, false);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "miss"));
            Assert.AreEqual(1.5, f.Guard, .001);
            Assert.AreEqual(1, f.Clean);
        }

        [Test] public void ChecksExactOpeningAndUnassistedLoss()
        {
            var f = new BlockFight("mage", "thornheart", rolls: new Mulberry32(73));
            Assert.AreEqual(4, f.Row.Count);
            Assert.AreEqual(3, f.Potions);
            Assert.AreEqual(130, f.Hero.MaxHp);
            Assert.AreEqual("novice_robe", f.Hero.BodyArmor.Id);
            f.Advance(300, false);
            Assert.IsTrue(f.Over && !f.Won);
            Assert.IsFalse(f.Potion());
            Assert.IsFalse(f.Play(0));
        }

        [Test] public void SaveUnchangedThroughWholeFight()
        {
            string before = Saves.Export();
            var f = new BlockFight("warrior", "thornback_boar", rolls: new Mulberry32(42));
            f.Advance(100, false);
            Assert.IsTrue(f.Won);
            Assert.IsTrue(before == Saves.Export(), "Stored player changed");
        }

        // Batch 1 of the books (docs/BOOKS_SPEC.md 2): Rend's run of 3 Bleeds, and the Bleed ticks on its clock like Poison.
        [Test] public void RendBleedTicksInABlockFight()
        {
            var ids = Db.Data.Blocks.Classes["warrior"].Start.Clone();
            ids.Kinds = new List<string> { "rend", "guard", "shout" };
            var build = BlockBuild.Of("warrior", ids);
            var f = new BlockFight(BlockFight.Starter("warrior", build), build, new[] { Db.Monster("thornheart") }, dice);
            Set(f, 1, 1, 1);
            Assert.IsTrue(f.Play(0));
            var bleed = f.Battle.Statuses("enemy").Single(s => s.Def.Id == "bleed");
            Assert.Greater(bleed.Tick, 0);
            Assert.AreEqual(15.6, f.Remaining(bleed), .001);
            f.Advance(5.2, false);
            var tick = f.Events.Single(e => e.Kind == "tick" && e.Status == "bleed");
            Assert.Greater(tick.Damage, 0);
            Assert.AreEqual("enemy", tick.Target);
        }

        // A hero of the class carrying these books (the start's for any left null) against `count` Thornhearts in a line.
        BlockFight Built(string cls, string special, string[] kinds, int count = 1)
        {
            var ids = Db.Data.Blocks.Classes[cls].Start.Clone();
            if (kinds != null) ids.Kinds = kinds.ToList();
            if (special != null) ids.Special = special;
            var build = BlockBuild.Of(cls, ids);
            return new BlockFight(BlockFight.Starter(cls, build), build, Enumerable.Repeat(Db.Monster("thornheart"), count).ToList(), dice);
        }

        // Batch 2 (docs/BOOKS_SPEC.md 2): Rallying Roar's run of 3 heals and drops 2 of the first kind at once.
        [Test] public void RallyingRoarDropsBlocksOfTheFirstKind()
        {
            var f = Built("warrior", null, new[] { "strike", "guard", "rally" });
            f.Hero.Data.Hp = f.Hero.MaxHp / 2;
            Set(f, 2, 3, 3, 3);
            Assert.IsTrue(f.Play(1));
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, f.Row.ToList());
            Assert.AreEqual(2, f.Events.Single(e => e.Kind == "burst").Left);
            Assert.Greater(f.Hero.Hp, f.Hero.MaxHp / 2);
            // A run of 1 drops none.
            Set(f, 3);
            f.Advance(1, false);
            int count = f.Row.Count;
            Assert.IsTrue(f.Play(count - 1));
            Assert.AreEqual(count - 1, f.Row.Count);
        }

        // Shadowstep: the Special makes him Evasive and the next two blocks of the bag drop at once.
        [Test] public void ShadowstepDropsTheNextTwoBlocksAtOnce()
        {
            var f = Built("rogue", "shadowstep", null);
            Set(f);
            int next = f.Next;
            for (int i = 0; i < 3; i++) f.Pocket[i] = f.Kit.Special.Pattern[i];
            Assert.IsTrue(f.Fire());
            Assert.AreEqual(2, f.Row.Count);
            Assert.AreEqual(next, f.Row[0]);
            Assert.AreEqual(2, f.Events.Single(e => e.Kind == "pull").Left);
            Assert.IsTrue(f.Battle.Statuses("player").Any(s => s.Def.Id == "evasive"));
        }

        // Sunburst: a run of 3 makes the next block a Sunburst (its own echo, no charm); a run of 2 does not.
        [Test] public void SunburstsRunOfThreeBringsAnother()
        {
            var f = Built("mage", null, new[] { "sunburst", "wind", "support" });
            Assert.IsFalse(f.Kit.Has("echo"));
            Set(f, 1, 1, 2);
            f.Play(0);
            Assert.IsFalse(f.Events.Any(e => e.Kind == "echo"));
            f.Advance(1, false);
            Set(f, 1, 1, 1);
            f.Play(0);
            Assert.AreEqual(1, f.Next);
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == "echo"));
        }

        // Sand Toss goes through: a run of 3 Blinds every monster in sight.
        [Test] public void SandTossBlindsDownTheLine()
        {
            var f = Built("rogue", null, new[] { "poison", "cut", "sand_toss" }, 3);
            Assert.AreEqual(3, f.InSight.Count);
            Set(f, 3, 3, 3);
            Assert.IsTrue(f.Play(0));
            Assert.IsTrue(f.InSight.All(m => m.Statuses.Any(s => s.Def.Id == "blind")));
        }

        // Blind (-30% hit) on the monster reaches its cast's hit roll in the block fight, the way Chill's -15% does.
        [Test] public void BlindMakesTheMonsterMissMore()
        {
            double Misses(bool blind)
            {
                var f = new BlockFight("warrior", "thornheart", false, new Mulberry32(7));
                if (blind) ((List<ActiveStatus>)f.Battle.Statuses("enemy")).Add(new ActiveStatus { Def = Db.Status("blind"), Turns = 99 });
                int miss = 0, all = 0;
                for (int i = 0; i < 20000 && all < 200; i++)
                {
                    f.Advance(.1, false);
                    f.Hero.Data.Hp = f.Hero.MaxHp;
                    f.Enemy.Hp = f.Enemy.MaxHp;
                    foreach (var e in f.Events.Where(e => e.Source == "enemy" && (e.Kind == "hit" || e.Kind == "miss")))
                    {
                        all++;
                        if (e.Kind == "miss") miss++;
                    }
                }
                Assert.Greater(all, 50);
                return (double)miss / all;
            }
            Assert.Greater(Misses(true), Misses(false) + .15);
        }
    }
}
