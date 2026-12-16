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

        // Pack() makes the hero untouchable and some tests change the loaded data: put both back for the next test class.
        [TearDown]
        public void Clean()
        {
            Cheats.Reset();
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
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

        // The spell tests check what books do to a crowd, not the patrols' tuning: they pin one wave as the tests were written.
        static void OneWave(string zone, params string[] followers) =>
            Db.Data.Blocks.Stream.Patrols[zone] = new BlockPatrol { Hp = 1, Cast = 1, Waves = new List<List<string>> { followers.ToList() } };

        static void PinPatrols()
        {
            OneWave("thornwood", "mossling", "thornback_boar", "mossling");
            OneWave("thornwood_deep", "ash_imp", "barkshell_beetle", "bramble_bandit", "ash_imp");
        }

        BlockFight Patrol()
        {
            PinPatrols();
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
        public void AWinListsEachTrainedBookWithItsWinsAndLevelBeforeAndAfter()
        {
            BlockBooks.State(p).Progress["wind"] = new SpellRecord { Wins = 19 };
            var wood = OpeningRun.Wood;
            var f = wood.Start(p);
            f.Advance(0, false);
            Assert.IsEmpty(f.Battle.Spells.Gains);
            Play(f,1);
            Play(f,2);
            Win(f);
            wood.Collect(p,f);
            var gains = f.Battle.Spells.Gains;
            Assert.AreEqual(2, gains.Count);
            var fire = gains.Single(g => g.Id == "fire");
            Assert.AreEqual("Fire", fire.Name);
            Assert.AreEqual((0, 1, 1, 2), (fire.WinsBefore, fire.WinsAfter, fire.LevelBefore, fire.LevelAfter));
            Assert.IsTrue(fire.LevelUp && fire.PathOpens && !fire.Mastered);
            var wind = gains.Single(g => g.Id == "wind");
            Assert.AreEqual((19, 20, 4, 5), (wind.WinsBefore, wind.WinsAfter, wind.LevelBefore, wind.LevelAfter));
            Assert.IsTrue(wind.LevelUp && !wind.PathOpens && wind.Mastered);
            StringAssert.Contains("Fire Lv 2", f.Battle.Spells.Result);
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
        public void ABookFirstPlayedAfterTheFirstKillStillTrains()
        {
            var f = Patrol();
            f.Enemy.Hp = 0;
            f.Advance(.02,false);
            Assert.AreEqual(1, f.Beaten);
            Play(f,1);
            Win(f);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual(1, SpellProgress.Record(p,"fire").Wins);
            Assert.AreEqual(0, SpellProgress.Record(p,"wind").Wins);
            StringAssert.Contains("Fire Lv 2", f.Battle.Spells.Result);
        }

        [Test]
        public void APatrolsLaterWavesComeBeforeItIsWonAndABookFirstPlayedThenTrains()
        {
            // The patrols as the data has them (not pinned).
            var patrol = Db.Data.Blocks.Stream.Patrols["thornwood"];
            Assert.GreaterOrEqual(patrol.AllWaves.Count, 2);
            int total = 1 + patrol.AllWaves.Sum(w => w.Count);
            p.Data.Prizes.Add("opening:wood");
            p.Data.Location = Db.Data.TownStart.Clone();
            Cheats.God = true;
            var f = BlockMain.Start(p, Db.Monster("mossling"), "thornwood", "thornwood_path", new Mulberry32(7), true, out _);
            Assert.AreEqual(total, f.Chain.Count);
            f.Advance(1.5, false);
            Assert.LessOrEqual(f.Line.Count, 1 + patrol.AllWaves[0].Count, "only the first wave walks in with the leader");
            // The leader and its first wave fall: the next wave sets out at once, nothing is won yet.
            for (int i = 0; i < 1 + patrol.AllWaves[0].Count; i++)
            {
                f.Enemy.Hp = 0;
                f.Advance(.02, false);
            }
            Assert.IsFalse(f.Over, "later waves still to come");
            Assert.Less(f.Beaten, total);
            Assert.Greater(f.Line.Count, 0);
            Play(f,1);
            Win(f);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual(Db.Monster("mossling").Xp, f.Battle.Rewards.Xp, "only the met monster pays");
            Assert.AreEqual(1, SpellProgress.Record(p,"fire").Wins);
        }

        [Test]
        public void TheQuickFeedScalesAStoryBossOnlyOnceTheWoodIsCleared()
        {
            var fast = Db.Data.Blocks.Stream.Fast;
            fast.BossHp = 3;
            fast.BossDamage = 2;
            var boss = Db.Monster("thornheart");
            double hp = boss.Hp;
            p.Data.Location = Db.Data.TownStart.Clone();
            var slow = BlockMain.Start(p, boss, "thornheart_hollow", "thornheart_hollow", new Mulberry32(7), true, out _);
            p.Data.Prizes.Add("opening:wood");
            var quick = BlockMain.Start(p, boss, "thornheart_hollow", "thornheart_hollow", new Mulberry32(7), true, out _);
            Assert.AreEqual(JsMath.Round(slow.Chain[0].Hp * 3.0), quick.Chain[0].Hp);
            Assert.AreEqual(JsMath.Round(slow.Chain[0].Damage[1] * 2.0), quick.Chain[0].Damage[1]);
            Assert.AreEqual(hp, Db.Monster("thornheart").Hp, "the monster's own data stays");
            // A plain map monster is not a boss: its patrol leader keeps the patrol's scale only.
            var plain = BlockMain.Start(p, Db.Monster("mossling"), "thornwood", "thornwood_path", new Mulberry32(7), true, out _);
            Assert.AreEqual(JsMath.Round(BlockMain.Scaled(Db.Monster("mossling"), "thornwood_path").Hp * Db.Data.Blocks.Stream.Patrols["thornwood"].Hp), plain.Chain[0].Hp);
        }

        [Test]
        public void AnEliteAfterTheOpeningLeadsThePatrolPaysOnceAndGivesItsPick()
        {
            var fast = Db.Data.Blocks.Stream.Fast;
            var patrol = Db.Data.Blocks.Stream.Patrols["thornwood_deep"];
            var elite = Monsters.MakeElite(Db.Monster("bramble_bandit"), Db.Data.Affixes[0].Id);
            p.Data.Location = Db.Data.TownStart.Clone();
            // The slow feed (opening not cleared): the Elite alone, at its map HP.
            var slow = BlockMain.Start(p, elite, "thornwood_deep", "thornwood_deep", new Mulberry32(7), true, out _);
            Assert.AreEqual(1, slow.Chain.Count);
            Assert.AreEqual(BlockMain.Scaled(elite, "thornwood_deep").Hp, slow.Chain[0].Hp);
            var mimic = Monsters.MakeMimic(Db.Zone("thornwood_deep"), new Mulberry32(3));
            var mimicSlow = BlockMain.Start(p, mimic, "thornwood_deep", "thornwood_deep", new Mulberry32(7), true, out _);
            p.Data.Prizes.Add("opening:wood");
            Cheats.God = true;
            var mimicFast = BlockMain.Start(p, mimic, "thornwood_deep", "thornwood_deep", new Mulberry32(7), true, out _);
            Assert.AreEqual(mimicSlow.Chain.Count, mimicFast.Chain.Count, "a mimic is untouched");
            Assert.AreEqual(mimicSlow.Chain[0].Hp, mimicFast.Chain[0].Hp);
            var f = BlockMain.Start(p, elite, "thornwood_deep", "thornwood_deep", new Mulberry32(7), true, out _);
            Assert.AreEqual(1 + patrol.AllWaves.Sum(w => w.Count), f.Chain.Count, "it leads the zone's patrol");
            Assert.IsNotNull(f.Chain[0].Elite);
            Assert.AreEqual(JsMath.Round(BlockMain.Scaled(elite, "thornwood_deep").Hp * fast.EliteHp), f.Chain[0].Hp);
            f.Advance(.5, false);
            Win(f);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual(elite.Xp, f.Battle.Rewards.Xp, "only the Elite pays");
            Assert.IsTrue(BlockBooks.PickDue(elite, "thornwood_deep", false));
        }

        [Test]
        public void ASpireFloorWinTrainsTheBooksPlayed()
        {
            p.Data.Prizes.Add("opening:wood");
            var f = BlockMain.StartFloor(p, 1, new Mulberry32(3), true);
            f.Advance(1.4,false);
            foreach (var b in f.Line) b.Enemy.MaxHp = b.Enemy.Hp = 4000;
            Play(f,2);
            Win(f);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual(1, SpellProgress.Record(p,"wind").Wins);
            Assert.AreEqual(0, SpellProgress.Record(p,"fire").Wins);
        }

        [Test]
        public void ALostOrFledFightTrainsNothingEvenWhenTheFrontFellWithTheHero()
        {
            // The front and the hero go down in the same moment, with the line not yet beaten: a loss, no training.
            var f = Patrol();
            Play(f,1);
            f.Enemy.Hp = 0;
            p.Data.Hp = 0;
            Assert.IsTrue(f.Over);
            Assert.IsFalse(f.Won);
            f.Battle.BlockEnd();
            Assert.AreEqual("defeat", f.Battle.State);
            Assert.IsNull(f.Battle.Rewards);
            Assert.IsEmpty(BlockBooks.State(p).Progress);
            p.RestoreFull();
            var fled = Patrol();
            Play(fled,1);
            fled.Battle.BlockFled();
            Assert.IsTrue(fled.Battle.BlockEnd());
            Assert.IsEmpty(BlockBooks.State(p).Progress);
        }

        [Test]
        public void SimultaneousBossKnockoutPaysNothingAndCountsOneLoss()
        {
            var boss = Db.Monster("thornheart");
            var f = BlockMain.Start(p, boss, "thornheart_hollow", "thornheart_hollow", new Mulberry32(7), true, out _);
            f.Advance(0, false);
            Play(f, 1);
            f.Enemy.Hp = p.Data.Hp = 0;
            Assert.IsTrue(f.Over);
            Assert.IsFalse(f.Won);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual("defeat", f.Battle.State);
            Assert.IsNull(f.Battle.Rewards);
            Assert.AreEqual(1, p.Data.BossGrit[boss.Id]);
            Assert.IsEmpty(f.Battle.Spells.Gains);
        }

        [Test]
        public void APathNeedsAnOwnedBookAndMakesItsOwnRecord()
        {
            p.Data.Location = Db.Data.TownStart.Clone();
            BlockBooks.State(p).Progress["spark"] = new SpellRecord { Wins = 3 };
            Assert.IsFalse(SpellProgress.Choose(p,"spark",SpellProgress.Data.Books["spark"].Paths[0].Effect), "not his book");
            Assert.IsFalse(SpellProgress.Choose(p,"nothing","blast"));
            Assert.IsFalse(SpellProgress.Choose(p,null,"blast"));
            // With paths open from level 1 a book with no wins yet has no record: choosing makes one.
            SpellProgress.Data.PathLevel = 1;
            Assert.IsTrue(SpellProgress.Choose(p,"fire","blast"));
            Assert.AreEqual("blast", SpellProgress.Record(p,"fire").Path);
        }

        // --- Levels that change what a book does ---

        void At(string book, int level) =>
            BlockBooks.State(p).Progress[book] = new SpellRecord { Wins = SpellProgress.Data.Wins[level - 1] };

        // A map pack well past its walk-in (nothing still floored off screen), the hero untouchable, every foe at 4000 HP.
        BlockFight Pack(string zone, string room, string monster)
        {
            PinPatrols();
            if (!OpeningRun.Wood.Cleared(p)) p.Data.Prizes.Add("opening:wood");
            p.Data.Location = Db.Data.TownStart.Clone();
            Cheats.God = true;
            var f = BlockMain.Start(p, Db.Monster(monster), zone, room, new Mulberry32(7), true, out _);
            f.Advance(3, false);
            foreach (var b in f.Line) b.Enemy.MaxHp = b.Enemy.Hp = 4000;
            foreach (var b in f.Line) Assert.IsTrue(f.OnScreen(b));
            return f;
        }

        static List<BattleEvent> KillFront(BlockFight f)
        {
            f.Enemy.Hp = 0;
            return new List<BattleEvent>(f.Advance(.02, false));
        }

        [Test]
        public void FiresExplosionGrowsWithItsLevel()
        {
            double Burst(int level)
            {
                Load();
                At("fire", level);
                var f = Pack("thornwood", "thornwood_path", "thornback_boar");
                Play(f,1);
                var events = KillFront(f);
                Assert.AreEqual(1, events.Count(e => e.Kind == "burstFire"));
                return events.First(e => e.MoveId == "burst" && e.Place == 1).Damage;
            }
            double low = Burst(1), high = Burst(5);
            var burst = SpellProgress.Data.Burst;
            Assert.AreEqual(burst[4] / burst[0], high / low, .1);
        }

        [Test]
        public void IgnitedExplosionsChainThroughTheWholePackAndEnd()
        {
            At("fire", SpellProgress.Data.Ignite);
            SpellProgress.Data.Spread = new int[5]; // Wind carries nothing here
            var f = Pack("thornwood", "thornwood_path", "thornback_boar");
            Assert.AreEqual(4, f.Line.Count);
            Play(f,1);
            // The run of 3 Burns the front and two behind; the last one only catches fire from a blast.
            Assert.IsFalse(f.Line[3].Statuses("enemy").Any(s => s.Def.Id == "burn"));
            foreach (var b in f.Line) b.Enemy.Hp = 1;
            var events = KillFront(f);
            Assert.IsTrue(f.Won, "the chain takes the whole pack");
            Assert.AreEqual(f.Chain.Count, events.Count(e => e.Kind == "burstFire"), "every body explodes once");
            Assert.IsTrue(events.Any(e => e.Kind == "status" && e.MoveId == "ignite" && e.Status == "burn"));
        }

        [Test]
        public void BelowIgniteAnExplosionSetsNoBurn()
        {
            At("fire", SpellProgress.Data.Ignite - 1);
            var f = Pack("thornwood", "thornwood_path", "thornback_boar");
            Play(f,1);
            var events = KillFront(f);
            Assert.AreEqual(1, events.Count(e => e.Kind == "burstFire"));
            Assert.IsFalse(events.Any(e => e.MoveId == "ignite"));
        }

        [Test]
        public void WindCarriesBurnToMoreFoesAsItGrows()
        {
            int Carried(int level)
            {
                Load();
                At("wind", level);
                // Fire's run reaches the front only here, so what Wind carries is all that spreads.
                Db.Data.Blocks.Stream.Reach.Far = new[] { new[] { 1.0 }, new[] { 1.0 }, new[] { 1.0 } };
                var f = Pack("thornwood_deep", "thornwood_deep", "bramble_bandit");
                Assert.AreEqual(5, f.Line.Count);
                Play(f,1);
                return f.Events.Where(e => e.MoveId == "spread" && e.Status == "burn").Select(e => e.Place).Distinct().Count();
            }
            var spread = SpellProgress.Data.Spread;
            Assert.AreEqual(spread[0], Carried(1));
            Assert.AreEqual(spread[3], Carried(4));
            Assert.AreEqual(spread[4], Carried(5));
            Assert.Greater(spread[4], spread[0]);
        }

        [Test]
        public void FrostbitePassesADyingFoesChillOnOnce()
        {
            for (int level = SpellProgress.Data.Frostbite - 1; level <= SpellProgress.Data.Frostbite; level++)
            {
                Load();
                At("frost", level);
                SpellProgress.Data.Spread = new int[5]; // Wind carries nothing here
                var f = Pack("thornwood", "thornwood_path", "thornback_boar");
                Play(f,3);
                var next = f.Line[3];
                Assert.IsFalse(next.Statuses("enemy").Any(s => s.Def.Id == "chill"));
                f.Line[2].Enemy.Hp = 0;
                var events = new List<BattleEvent>(f.Advance(.02, false));
                bool on = level >= SpellProgress.Data.Frostbite;
                Assert.AreEqual(on ? 1 : 0, events.Count(e => e.Kind == "frostbite"), $"Frost level {level}");
                Assert.AreEqual(on, events.Any(e => e.Kind == "status" && e.MoveId == "frostbite" && e.Status == "chill"));
                Assert.AreEqual(on, next.Statuses("enemy").Any(s => s.Def.Id == "chill"));
                Assert.IsFalse(f.Advance(.02, false).Any(e => e.Kind == "frostbite"), "a body passes its Chill on once");
            }
        }

        [Test]
        public void ACritOnAChilledFoeShatters()
        {
            p.Data.BaseStats.Dex = 5000;
            var f = Pack("thornwood", "thornwood_path", "thornback_boar");
            Play(f,3);
            var first = f.Events.Where(e => e.Kind == "hit" && e.Source == "player").ToList();
            Assert.IsTrue(first.Any(e => e.Crit), "the test hero always crits");
            Assert.IsFalse(first.Any(e => e.Shatter), "nothing was Chilled before the first play landed");
            Play(f,3);
            Assert.IsTrue(f.Events.Any(e => e.Kind == "hit" && e.Place == 0 && e.Crit && e.Shatter));
        }

        [Test]
        public void EveryBookHasFiveShortSteps()
        {
            foreach (var pair in Db.Data.Blocks.Classes)
                foreach (var book in pair.Value.Kinds)
                {
                    var steps = SpellProgress.Steps(pair.Key, book.Id);
                    Assert.AreEqual(5, steps.Length, book.Id);
                    for (int i = 0; i < steps.Length; i++)
                    {
                        Assert.IsFalse(string.IsNullOrWhiteSpace(steps[i]), $"{book.Id} level {i + 1}");
                        Assert.LessOrEqual(steps[i].Length, 40, $"{book.Id} level {i + 1}: {steps[i]}");
                    }
                    Assert.AreEqual("Choose a path", steps[SpellProgress.Data.PathLevel - 1], book.Id);
                }
            var fire = SpellProgress.Steps("mage", "fire");
            Assert.AreEqual("Explosions set Burn", fire[SpellProgress.Data.Ignite - 1]);
            StringAssert.Contains("66%", fire[4]);
            var wind = SpellProgress.Steps("mage", "wind");
            StringAssert.Contains("3 more foes", wind[4]);
            Assert.AreEqual(SpellProgress.Data.Books["wind"].Passive.Describe(4), wind[3], "nothing grows at Wind 4: its number");
            foreach (var book in SpellProgress.Data.Techniques)
            {
                string cls = Db.Data.Blocks.Classes.First(c => c.Value.Kinds.Any(b => b.Id == book.Key)).Key;
                var steps = SpellProgress.Steps(cls, book.Key);
                Assert.AreEqual(book.Value.Learn, steps[SpellProgress.Data.TechniqueLevel - 1]);
                Assert.AreEqual(book.Value.Master, steps.Last());
            }
            Assert.IsEmpty(SpellProgress.Steps("warrior", "fire"), "not his class's book");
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
