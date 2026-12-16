using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class SpellProgressTests
    {
        Player p;

        [SetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
            p = OpeningRun.NewMage();
        }

        static void Play(BlockFight f, int slot)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(new[] { slot, slot, slot });
            Assert.IsTrue(f.Play(0));
        }

        static void Win(BlockFight f)
        {
            for (int i = 0; i <= f.Chain.Count && !f.Over; i++)
            {
                foreach (var b in f.Line) b.Enemy.Hp = 0;
                f.Advance(.02, false);
            }
            Assert.IsTrue(f.Won);
        }

        BlockFight Patrol()
        {
            if (!OpeningRun.Wood.Cleared(p)) p.Data.Prizes.Add("opening:wood");
            p.Data.Location = Db.Data.TownStart.Clone();
            var f = BlockMain.Start(p, Db.Monster("bramble_bandit"), "thornwood_deep", "thornwood_deep",
                new Mulberry32(7), true, out _);
            f.Advance(1.4, false);
            foreach (var b in f.Line) b.Enemy.MaxHp = b.Enemy.Hp = 4000;
            return f;
        }

        [Test]
        public void EveryGeneratedBookHasItsOwnPassiveAndTwoChoices()
        {
            var kinds = Db.Data.Blocks.Classes.Values.SelectMany(c => c.Kinds).Select(b => b.Id);
            CollectionAssert.AreEquivalent(kinds, SpellProgress.Data.Books.Keys);
            foreach (var lesson in SpellProgress.Data.Books.Values)
            {
                Assert.Greater(lesson.Passive.Value, 0);
                Assert.AreEqual(2, lesson.Paths.Length);
                Assert.AreNotEqual(lesson.Paths[0].Effect, lesson.Paths[1].Effect);
                foreach (var gift in lesson.Paths.Append(lesson.Passive))
                {
                    Assert.Greater(gift.Value, 0);
                    if (gift.Effect.Contains(":") && !gift.Effect.StartsWith("element:"))
                        Assert.IsNotNull(Db.Status(gift.Effect.Split(':')[1]));
                }
            }
        }

        [Test]
        public void FirstClearTrainsOnlyUsedBooksOnceAndPracticePaysNothing()
        {
            var wood = OpeningRun.Wood;
            var f = wood.Start(p);
            f.Advance(0, false);
            Play(f,1);
            Play(f,1);
            Assert.AreEqual(1, SpellProgress.Level(p,"fire"));
            Win(f);
            wood.Collect(p,f);
            Assert.AreEqual(2, SpellProgress.Level(p,"fire"));
            Assert.AreEqual(1, SpellProgress.Level(p,"wind"));
            StringAssert.Contains("Fire Lv 2", f.Battle.Spells.Result);
            var practice = wood.Start(p);
            practice.Advance(0, false);
            Play(practice,1);
            Win(practice);
            wood.Collect(p,practice);
            Assert.AreEqual(1, SpellProgress.Record(p,"fire").Wins);
        }

        [Test]
        public void TownPathSurvivesReorderAndSaveButOnlyAppliesWhileEquipped()
        {
            p.Data.Location = Db.Data.TownStart.Clone();
            Assert.IsFalse(SpellProgress.Choose(p,"fire","blast"));
            BlockBooks.State(p).Progress["fire"] = new SpellRecord { Wins = 1 };
            Assert.IsFalse(SpellProgress.Choose(p,"fire","fan"));
            Assert.IsTrue(SpellProgress.Choose(p,"fire","blast"));
            Assert.IsTrue(BlockBooks.Place(p,"fire",2));
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.AreEqual("fire",BlockBooks.Kinds(p)[1]);
            var before = new SpellProgress(p,BlockBooks.Kinds(p));
            Assert.Greater(before.Bonus("blast"),0);
            Assert.IsTrue(SpellProgress.Choose(p,"fire","vs:burn"));
            Assert.Greater(before.Bonus("blast"),0);
            Assert.Greater(new SpellProgress(p,BlockBooks.Kinds(p)).Bonus("vs:burn"),0);
            Assert.IsTrue(BlockBooks.Place(p,"support",2));
            Assert.AreEqual(0,new SpellProgress(p,BlockBooks.Kinds(p)).Bonus("vs:burn"));
            p.Data.Location.RoomId = "thornwood_path";
            Assert.IsFalse(SpellProgress.Choose(p,"fire","blast"));
        }

        [Test]
        public void OldAndMalformedRecordsLoadWithoutFreePaths()
        {
            var state = BlockBooks.State(p);
            state.Progress = null;
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.AreEqual(1, SpellProgress.Level(p,"wind"));
            state = BlockBooks.State(p);
            state.Progress["wind"] = new SpellRecord { Wins = 999, Path = "blast" };
            state.Progress["fire"] = new SpellRecord { Wins = -2, Path = "blast" };
            state.Progress["unknown"] = new SpellRecord { Wins = 1 };
            state.Progress["spark"] = new SpellRecord { Wins = 1 };
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.AreEqual(1, BlockBooks.State(p).Progress.Count);
            Assert.IsNull(SpellProgress.Record(p,"wind").Path);
            Assert.AreEqual(SpellProgress.MaxLevel, SpellProgress.Level(p,"wind"));
        }

        [Test]
        public void BurningFoeSpreadsAndExplodesOnlyOnce()
        {
            BlockBooks.State(p).Progress["wind"] = new SpellRecord { Wins = 1, Path = "fan" };
            var f = Patrol();
            Assert.AreEqual(5,f.Line.Count);
            Play(f,1);
            Assert.IsTrue(f.Events.Any(e => e.MoveId == "spread" && e.Status == "burn"));
            var imp = f.Line.Last();
            var other = f.Line.Last(b => b.Enemy.Def.Id == "bramble_bandit");
            Assert.IsTrue(imp.Statuses("enemy").Any(s => s.Def.Id == "burn"));
            Assert.IsTrue(other.Statuses("enemy").Any(s => s.Def.Id == "burn"));
            double hp = other.Enemy.Hp;
            f.Enemy.Hp = 0;
            f.Advance(.02,false);
            Assert.AreEqual(1,f.Events.Count(e => e.Kind == "burstFire"));
            Assert.Less(other.Enemy.Hp,hp);
            Assert.AreEqual(imp.Enemy.MaxHp,imp.Enemy.Hp);
            Assert.IsFalse(f.Advance(.02,false).Any(e => e.Kind == "burstFire"));
        }

        [Test]
        public void WindCanSpendChillForTime()
        {
            BlockBooks.State(p).Progress["wind"] = new SpellRecord { Wins = 1, Path = "resist:chill" };
            var f = Patrol();
            Play(f,3);
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "chill"));
            double before = f.Cast;
            Play(f,2);
            Assert.IsFalse(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "chill"));
            Assert.Less(f.Cast,before);
        }

        [Test]
        public void MixedPackPaysTheOriginalEncounterOnce()
        {
            var f = Patrol();
            Play(f,2);
            // Kill the front first. Dropping every foe simultaneously would leave the leader as the last Battle.
            f.Enemy.Hp = 0;
            f.Advance(.02,false);
            Win(f);
            Assert.AreNotEqual("bramble_bandit",f.Enemy.Def.Id);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual(Db.Monster("bramble_bandit").Xp,f.Battle.Rewards.Xp);
            Assert.AreEqual(1,SpellProgress.Record(p,"wind").Wins);
            Assert.AreEqual(0,SpellProgress.Record(p,"fire").Wins);
        }

        [Test]
        public void TurnsShareBooksAndTrainOnVictoryOnly()
        {
            Battle Turns()
            {
                var b = new Battle(p,Db.Monster("thornheart"),new Mulberry32(7));
                b.EquipTurnBooks();
                return b;
            }
            var loss = Turns();
            p.Data.Hp = 0;
            loss.BlockEnd();
            Assert.IsEmpty(BlockBooks.State(p).Progress);
            p.RestoreFull();
            for (int i = 0; i <= SpellProgress.Data.Wins.Last(); i++)
            {
                var b = Turns();
                Assert.Greater(b.Spells.Bonus("tick:burn"),0);
                b.Enemy.Hp = 0;
                b.BlockEnd();
            }
            var capped = Turns();
            foreach (string id in BlockBooks.Kinds(p))
            {
                Assert.IsTrue(capped.Spells.Mastered(id));
                Assert.AreEqual(SpellProgress.Data.Wins.Last(), SpellProgress.Record(p,id).Wins);
            }
        }
    }
}
