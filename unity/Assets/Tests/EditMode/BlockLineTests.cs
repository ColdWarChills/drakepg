using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The line of monsters: the one in front fights, the next two stand in sight, the rest wait past the edge; a move's
    /// reach (near, through, far) says who its hits land on; those behind keep their damage and statuses, tick on their own,
    /// arrive hurt or fall on the way.
    /// </summary>
    public sealed class BlockLineTests
    {
        sealed class Dice : IRng
        {
            public double Next() => .5;
        }

        string json;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static BlockData Data => Db.Data.Blocks;

        // A line of `count` mosslings for the class's start build (the one in front tough enough not to fall, those in sight
        // behind it with 1000 HP so no test hit drops them by chance).
        static BlockFight Line(string cls, int count = 4, BlockLoadout build = null, bool board = false)
        {
            var b = BlockBuild.Of(cls, build ?? Data.Classes[cls].Start);
            var f = new BlockFight(BlockFight.Starter(cls, b), b, Enumerable.Repeat(Db.Monster("mossling"), count).ToList(), new Dice(), board);
            f.Advance(.01, false);
            foreach (var x in f.Line) x.Enemy.MaxHp = x.Enemy.Hp = 1000;
            f.Enemy.MaxHp = f.Enemy.Hp = 100000;
            f.Lock = 0;
            f.Events.Clear();
            return f;
        }

        static void Set(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
        }

        static void Put(Battle b, string status) =>
            ((List<ActiveStatus>)b.Statuses("enemy")).Add(new ActiveStatus { Def = Db.Status(status), Turns = 3 });

        static List<BattleEvent> Hits(BlockFight f, int place) =>
            f.Events.Where(e => e.Kind == "hit" && e.Source == "player" && e.Place == place).ToList();

        [Test] public void TwoStandInSightTheRestWait()
        {
            var f = Line("warrior", 5);
            Assert.AreEqual(2, Data.Sight);
            Assert.AreEqual(3, f.Line.Count);
            Assert.AreEqual(2, f.Waiting);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, f.InSight.Select(x => x.Place));
            Assert.AreSame(f.Battle, f.Line[0]);
            Assert.AreSame(f.Line[1].Enemy.Def, f.After);
            Assert.IsTrue(f.InSight.All(x => x.Hp == x.MaxHp && x.Def.Id == "mossling"));
            // The hero's statuses are one list for the whole line.
            Assert.AreSame(f.Line[0].Statuses("player"), f.Line[2].Statuses("player"));
        }

        [Test] public void NearHitsOnlyTheOneInFront()
        {
            var f = Line("warrior");
            Set(f, 2, 2, 2);                                  // Guard x3: near, Weaken
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, Hits(f, 0).Count);
            Assert.IsFalse(f.Events.Any(e => e.Place > 0));
            Assert.AreEqual(f.Line[1].Enemy.MaxHp, f.Line[1].Enemy.Hp);
            Assert.IsFalse(f.Line[1].Statuses("enemy").Any());
            Assert.AreEqual(1, f.Reached(f.Kit.Kinds[1], 3, false));
        }

        [Test] public void ThroughHitsEveryOneInSightLessOnEachBehind()
        {
            CollectionAssert.AreEqual(new[] { 1, .6, .35 }, Data.Reach.Through);
            var f = Line("mage");
            Set(f, 2);                                        // Wind x1: through
            Assert.IsTrue(f.Play(0));
            double front = Hits(f, 0).Single().Damage, second = Hits(f, 1).Single().Damage, third = Hits(f, 2).Single().Damage;
            Assert.Greater(front, second);
            Assert.Greater(second, third);
            Assert.Greater(third, 0);
            Assert.AreEqual(second, f.Line[1].Enemy.MaxHp - f.Line[1].Enemy.Hp);
            CollectionAssert.AreEqual(new[] { 1, .6, .35 }, f.Targets("through", 1, false).Select(t => t.share));
            Assert.AreEqual(3, f.Reached(f.Kit.Kinds[1], 1, false));
        }

        [Test] public void FarReachesBehindWithABiggerRunOrASpecial()
        {
            var f = Line("mage");
            Set(f, 1);                                        // Fire x1: far, the one in front only
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, Hits(f, 0).Count);
            Assert.AreEqual(0, Hits(f, 1).Count + Hits(f, 2).Count);
            CollectionAssert.AreEqual(new[] { 1.0 }, f.Targets("far", 1, false).Select(t => t.share));
            CollectionAssert.AreEqual(new[] { 1, .5 }, f.Targets("far", 2, false).Select(t => t.share));
            CollectionAssert.AreEqual(new[] { 1, .5, .5 }, f.Targets("far", 3, false).Select(t => t.share));
            CollectionAssert.AreEqual(new[] { 1.0, 1, 1 }, f.Targets("far", 1, true).Select(t => t.share));
            f.Lock = 0;
            f.Events.Clear();
            Set(f, 1, 1, 1);                                  // Fire x3: the second and third at half, and Burn on all three
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, Hits(f, 1).Count);
            Assert.AreEqual(1, Hits(f, 2).Count);
            Assert.AreEqual(Hits(f, 1)[0].Damage, Hits(f, 2)[0].Damage);
            foreach (var b in f.Line) Assert.IsTrue(b.Statuses("enemy").Any(s => s.Def.Id == "burn"), "Burn on every one it hit");
            Assert.AreEqual(3, f.Events.Count(e => e.Kind == "status" && e.Status == "burn"));
        }

        [Test] public void AWeaponSwingReachesByItsWeapon()
        {
            var f = Line("warrior");                          // the sword goes through
            f.Swing = f.Kit.Swing - .01;
            f.Advance(.05, false);
            Assert.AreEqual(1, f.Events.Count(e => e.Source == "player" && e.Place == 0 && (e.Kind == "hit" || e.Kind == "miss")));
            Assert.AreEqual(1, f.Events.Count(e => e.Source == "player" && e.Place == 1 && (e.Kind == "hit" || e.Kind == "miss")));
            Assert.AreEqual(1, f.Events.Count(e => e.Source == "player" && e.Place == 2 && (e.Kind == "hit" || e.Kind == "miss")));
            var g = Line("mage");                             // the staff's bolt is near
            g.Swing = g.Kit.Swing - .01;
            g.Advance(.05, false);
            Assert.IsFalse(g.Events.Any(e => e.Source == "player" && e.Place > 0));
        }

        [Test] public void ThePayoffReadsTheOneInFront()
        {
            var f = Line("mage");                             // Wind pays on Chill and goes through
            Put(f.Line[0], "chill");
            Set(f, 2);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual("chill", Hits(f, 0).Single().Payoff);
            Assert.AreEqual("chill", Hits(f, 1).Single().Payoff, "the one behind is not Chilled, the one in front is");
            var g = Line("mage");
            Put(g.Line[1], "chill");
            Set(g, 2);
            Assert.IsTrue(g.Play(0));
            Assert.IsNull(Hits(g, 1).Single().Payoff, "the one in front is not Chilled");
            Assert.IsNull(g.PaysNow(g.Kit.Kinds[1]), "the row's mark reads the one in front");
            Assert.IsNotNull(f.PaysNow(f.Kit.Kinds[1]));
        }

        [Test] public void OneBehindArrivesHurtWithItsStatuses()
        {
            var f = Line("mage", 2);
            Set(f, 1, 1, 1);                                  // Fire x3: the second takes half and Burns
            Assert.IsTrue(f.Play(0));
            var second = f.Line[1];
            double hp = second.Enemy.Hp;
            Assert.Less(hp, second.Enemy.MaxHp);
            f.Enemy.Hp = 0;
            f.Advance(.05, false);
            Assert.AreEqual(1, f.Beaten);
            Assert.AreSame(second, f.Battle, "the line stepped up: the same monster, not a fresh one");
            Assert.IsTrue(f.Walking);
            f.Advance(Data.WalkIn, false);
            Assert.IsFalse(f.Walking);
            Assert.AreEqual(1, f.ArrivedHurt);
            Assert.Less(f.Enemy.Hp, f.Enemy.MaxHp);
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "burn"));
            Assert.Greater(f.Remaining(f.Battle.Statuses("enemy").First(s => s.Def.Id == "burn")), 0);
        }

        [Test] public void OneBehindFallsOnTheWayAndTheLineClosesUp()
        {
            var f = Line("mage", 4);
            var third = f.Line[2];
            f.Line[1].Enemy.Hp = 1;
            Set(f, 2);                                        // Wind x1 goes through
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(1, f.Beaten);
            Assert.AreEqual(1, f.FellOnWay);
            Assert.AreEqual(0, f.MonsterSeconds.Count, "it never stood in front");
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == "fell" && e.Place == 1));
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == "sight" && e.Place == 2));
            Assert.AreEqual(3, f.Line.Count);
            Assert.AreSame(third, f.Line[1], "the line closed up");
            Assert.AreEqual(0, f.Waiting);
            Assert.IsFalse(f.Walking, "the one in front still fights");
            Assert.IsFalse(f.Won);
        }

        [Test] public void ATickKillsOneBehind()
        {
            var f = Line("rogue", 3);
            Set(f, 1, 1, 1);                                  // Poison x3 is far: all three Poisoned
            Assert.IsTrue(f.Play(0));
            Assert.IsTrue(f.Line[2].Statuses("enemy").Any(s => s.Def.Id == "poison"));
            f.Line[2].Enemy.Hp = 1;
            f.Swing = -100;                                   // no dagger in the way
            f.Advance(Data.Turn + .05, false);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "tick" && e.Place == 2));
            Assert.IsTrue(f.Events.Any(e => e.Kind == "fell" && e.Place == 2));
            Assert.AreEqual(1, f.FellOnWay);
            Assert.AreEqual(2, f.Line.Count);
        }

        [Test] public void TheLineStepsUpAndOneMoreComesIntoSight()
        {
            var f = Line("warrior", 4);
            var second = f.Line[1];
            f.Enemy.Hp = 0;
            f.Advance(.05, false);
            Assert.AreSame(second, f.Battle);
            Assert.AreEqual(3, f.Line.Count);
            Assert.AreEqual(0, f.Waiting);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "sight" && e.Place == 2));
            Assert.IsTrue(f.Events.Any(e => e.Kind == "next" && e.Place == 0));
            Assert.AreEqual(f.Enemy.MaxHp, f.Enemy.Hp, "Strike and the sword never reached it: it comes in whole");
            Assert.AreEqual(0, f.ArrivedHurt);
            // The rest of the line, one by one: won after the fourth, nothing left in sight or waiting.
            for (int i = 0; i < 10 && !f.Won; i++)
            {
                f.Hero.Data.Hp = f.Hero.MaxHp;
                foreach (var b in f.Line) b.Enemy.Hp = 0;
                f.Advance(1.3, false);
            }
            Assert.IsTrue(f.Won);
            Assert.AreEqual(4, f.Beaten);
        }

        [Test] public void AMapFightBringsALineOfSmallerCopies()
        {
            var main = Data.Main["normal"];
            Assert.Greater(main.Each, 0);
            var moss = Db.Monster("mossling");
            var line = BlockMain.Line(moss, "thornwood_path");
            double whole = BlockMain.Scaled(moss, "thornwood_path").Hp;
            Assert.AreEqual(System.Math.Max(1, System.Math.Min(main.Most, JsMath.RoundInt(whole / main.Each))), line.Count);
            Assert.Greater(line.Count, 1);
            Assert.IsTrue(line.All(m => m.Id == "mossling" && m.Hp == JsMath.Round(whole / line.Count)));
            Assert.AreEqual(1, BlockMain.Line(Db.Monster("thornheart"), "thornheart_hollow").Count, "a boss comes alone");
            Assert.AreEqual(1, BlockMain.Line(Monsters.MakeElite(Db.Monster("thornback_boar"), Db.Data.Affixes[0].Id), "thornwood_path").Count,
                "an Elite comes alone");
            var hero = Player.CreateNew("Test", "rogue");
            var f = BlockMain.Start(hero, moss, "thornwood", "thornwood_path", new Dice(), false, out _);
            Assert.AreEqual(line.Count, f.Chain.Count);
            Assert.IsTrue(f.Line.All(b => b.ZoneId == "thornwood"), "every monster's fight has the map fight's settings");
        }

        [Test] public void EveryHitNamesItsReachInItsLine()
        {
            foreach (var c in Data.Classes.Values)
            {
                foreach (var m in c.Kinds.Concat(c.Specials).Where(m => m.Power != null))
                {
                    Assert.Contains(m.Reach, new[] { "near", "through", "far" }, m.Id);
                    StringAssert.Contains(m.Reach, m.Text.ToLowerInvariant(), m.Id);
                }
                foreach (var w in c.Weapons)
                {
                    Assert.Contains(w.Reach, new[] { "near", "through", "far" }, w.Id);
                    StringAssert.Contains(w.Reach, w.Text.ToLowerInvariant(), w.Id);
                }
                // Each class starts with a kind that reaches behind the front, or a weapon that does.
                var start = c.Start;
                bool reaches = start.Kinds.Select(c.Kind).Any(k => k.Reach == "through" || k.Reach == "far") || c.Weapon(start.Weapon).Reach == "through";
                Assert.IsTrue(reaches, "a start that reaches behind the front");
            }
        }

        [Test] public void BothBotsPlayTheGroupThatLandsOnMore()
        {
            var f = Line("mage", 3, board: true);
            Set(f, 1, 2, 2);                                  // Fire x1 lands on one, Wind x2 on three
            new BlockBot(BlockBot.Style.Plain, 3).Act(f);
            Assert.AreEqual(1, f.Runs[2], "the plain bot played the Wind pair, not the first block");
            var g = Line("mage", 3, board: true);
            g.Enemy.Hp = 10;
            Set(g, 1, 1, 3, 2, 2);                            // two pairs; the front nearly dead: the wider pair goes now
            new BlockBot(BlockBot.Style.Good, 3).Act(g);
            Assert.AreEqual(1, g.Runs[2]);
            Assert.IsTrue(g.Events.Any(e => e.Move == "Wind"));
        }
    }
}
