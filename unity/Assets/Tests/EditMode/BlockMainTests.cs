using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The block fight in the main game (BlockMain, FightPay, MapFight): every monster can fight, every weapon has a rule,
    /// the shared end path pays a block win as it pays a turn-based one, and the switch off leaves the old fight alone.
    /// Nothing here saves or writes the play record (FightPay is the rules part of FightEnd).
    /// </summary>
    public sealed class BlockMainTests
    {
        static readonly string[] Classes = { "warrior", "mage", "rogue" };
        string json;

        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset()
        {
            Db.Load(json);
            Cheats.Reset();
            Guild.ClearCache();
        }
        [TearDown] public void Clean()
        {
            Cheats.Reset();
            BlockMode.Fights = true;
        }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static BlockFight Start(Player hero, string monster, string zone, string room, uint seed = 7) =>
            BlockMain.Start(hero, Db.Monster(monster), zone, room, new Mulberry32(seed), false, out _);

        /// <summary>A good bot plays the fight to its end (or 900 s).</summary>
        static void PlayOut(BlockFight f, uint seed = 11)
        {
            var bot = new BlockBot(BlockBot.Style.Good, seed);
            while (!f.Over && f.Real < 900)
            {
                bot.Act(f);
                f.Advance(.1, bot.Slow(f));
            }
        }

        [Test] public void AMonsterWithoutBlockNumbersGetsTheDefaultsAndCanBeBeaten()
        {
            var b = Db.Data.Blocks;
            foreach (var (id, room, zone) in new[] { ("burrow_rat", "road_mill", "road"), ("millstone_crab", "road_gate", "road") })
            {
                Assert.IsFalse(b.Fights.ContainsKey(id), id + " has numbers of its own");
                var hero = BlockMainBots.Hero("warrior", 3, false, 2);
                var f = Start(hero, id, zone, room);
                var m = Db.Monster(id);
                Assert.AreEqual(m.Boss ? b.BossCast : b.DefaultCast, f.Encounter.Cast, id);
                PlayOut(f);
                Assert.IsTrue(f.Won, id + " was not beaten");
                Assert.IsTrue(f.Battle.BlockEnd());
                Assert.AreEqual("victory", f.Battle.State, id);
                Assert.IsNotNull(f.Battle.Rewards, id);
            }
        }

        [Test] public void EveryMonsterTheBlockFightTakesRunsWithoutAThrow()
        {
            Cheats.God = true;
            foreach (var m in Db.Data.Monsters.Where(m => BlockMain.OldFightReason(m) == null))
            {
                var hero = BlockMainBots.Hero("rogue", 10, true, 2);
                var f = BlockMain.Start(hero, m, Db.Data.Zones[0].Id, "thornwood_path", new Mulberry32(3), false, out _);
                for (int i = 0; i < 300 && !f.Over; i++) f.Advance(.1, false);
                Assert.Greater(f.Casts, 0, m.Id + " never cast");
            }
        }

        [Test] public void ChapterOneFightsAreBlockFightsAndTheRestSayWhyNot()
        {
            foreach (var id in new[] { "burrow_rat", "dew_slug", "hedge_pixie", "millstone_crab", "dusk_wraith", "hedge_troll", "mossling",
                "thornback_boar", "ash_imp", "bramble_bandit", "barkshell_beetle", "thornheart", "mimic" })
                Assert.IsNull(BlockMain.OldFightReason(Db.Monster(id)), id);
            Assert.AreEqual("it heals itself", BlockMain.OldFightReason(Db.Monster("mire_toad")));
            Assert.AreEqual("it changes form", BlockMain.OldFightReason(Db.Monster("stormcoil")));
            Assert.AreEqual("it has a shell", BlockMain.OldFightReason(Db.Monster("old_snowmaw")));
            Assert.AreEqual("it runs away", BlockMain.OldFightReason(Db.Monster(Monsters.LuckyId)));
            Assert.AreEqual("a Heroic rematch", BlockMain.OldFightReason(Db.Monster("thornheart"), heroic: true));
            Assert.AreEqual("a Spire floor", BlockMain.OldFightReason(Db.Monster("mossling"), towerFloor: 3));
            // An Elite's affix is numbers and a status on hit: the Elite fights in blocks.
            Assert.IsNull(BlockMain.OldFightReason(Monsters.MakeElite(Db.Monster("thornback_boar"), "venomous")));
        }

        [Test] public void EveryWeaponItemMapsToABlockWeapon()
        {
            var kinds = new[] { "sword", "axe", "dagger", "staff", "wand" };
            foreach (var def in Db.Data.Items.Where(i => i.IsWeapon))
                foreach (var cls in Classes)
                {
                    var w = BlockMain.WeaponFor(def, cls);
                    Assert.IsNotNull(w, def.Id);
                    if (kinds.Contains(def.Kind))
                    {
                        Assert.IsTrue(BlockMain.HasOwnRule(def), def.Id);
                        Assert.AreEqual(def.Kind, w.Id, def.Id);
                    }
                    else Assert.AreEqual(Db.Data.Blocks.Classes[cls].Start.Weapon, w.Id, $"{def.Id} ({def.Kind}) for a {cls}");
                }
            // No weapon in hand: the class's starting rule, and the swing still has a name.
            var hero = Player.CreateNew("Test", "warrior");
            hero.Data.Equipment["weapon"] = null;
            Assert.AreEqual("sword", BlockMain.Build(hero).Weapon.Id);
            var f = Start(hero, "mossling", "thornwood", "thornwood_path");
            for (int i = 0; i < 60; i++) f.Advance(.1, false);
        }

        [Test] public void TheMapScalesTouchACopyOnly()
        {
            var main = Db.Data.Blocks.Main;
            main["boss"] = new BlockScale { Hp = 2, Damage = 1.5 };
            main["normal"] = new BlockScale { Hp = 3, Damage = 1 };
            var boss = Db.Monster("thornheart");
            double hp = boss.Hp, low = boss.Damage[0];
            var f = Start(BlockMainBots.Hero("mage", 5, true, 1), "thornheart", "thornheart_hollow", "thornheart_hollow");
            Assert.AreEqual(JsMath.Round(hp * 2), f.Enemy.Def.Hp);
            Assert.AreEqual(JsMath.Round(low * 1.5), f.Enemy.Def.Damage[0]);
            Assert.AreEqual("thornheart", f.Enemy.Def.Id);
            Assert.AreEqual(hp, Db.Monster("thornheart").Hp, "the data keeps its HP");
            Assert.AreEqual(low, Db.Monster("thornheart").Damage[0], "the data keeps its damage");
            // The kinds: a gate guard is not a boss here, a Tough keeps its own scale.
            Assert.AreEqual("guard", BlockMain.Kind(Db.Monster("millstone_crab"), "road_gate"));
            Assert.AreEqual("boss", BlockMain.Kind(boss, "thornheart_hollow"));
            Assert.AreEqual("tough", BlockMain.Kind(Db.Monster("ash_imp"), "thornwood_deep"));
            Assert.AreEqual("normal", BlockMain.Kind(Db.Monster("mossling"), "thornwood_path"));
            // The road test's fights (BlockFight made by id) keep the monster's own numbers.
            var road = new BlockFight("mage", "thornheart", false, new Mulberry32(1));
            Assert.AreEqual(hp, road.Enemy.Def.Hp);
            // The turn-based fight too.
            Assert.AreEqual(hp, new Battle(Player.CreateNew("Test", "mage"), Db.Monster("thornheart"), new Mulberry32(1)).Enemy.Def.Hp);
        }

        [Test] public void TheHeroIsHimselfHpAndBagCarry()
        {
            var hero = BlockMainBots.Hero("mage", 4, true, 0);
            hero.AddItem("greater_health_potion", 1);
            hero.AddItem("health_potion", 1);
            hero.Data.Hp = 30;
            var f = Start(hero, "mossling", "thornwood", "thornwood_path");
            Assert.AreSame(hero, f.Hero);
            Assert.AreEqual(4, f.Hero.Level);
            Assert.AreEqual(30, f.Hero.Hp);
            Assert.AreEqual(2, f.Potions);
            Assert.AreEqual("health_potion", f.PotionId);
            Assert.IsTrue(f.Potion());
            Assert.AreEqual(0, hero.CountItem("health_potion"));
            Assert.AreEqual(1, f.Potions);
            Assert.AreEqual("greater_health_potion", f.PotionId);
            f.PotionRest = 0;
            Assert.IsTrue(f.Potion());
            Assert.AreEqual(0, f.Potions);
            f.PotionRest = 0;
            hero.Data.Hp = 10;
            Assert.IsFalse(f.Potion(), "no potion left");
        }

        [Test] public void TheGateGuardsLessonGivesAPotionToAHeroWithNone()
        {
            var hero = BlockMainBots.Hero("rogue", 1, false, 0);
            var f = BlockMain.Start(hero, Db.Monster("hedge_troll"), "road", "road_gate", new Mulberry32(1), false, out bool given);
            Assert.IsTrue(given);
            Assert.IsTrue(f.Battle.Tutorial);
            Assert.AreEqual(1, f.Potions);
            Assert.AreEqual(1, f.Battle.RewardScale);
        }

        /// <summary>The turn-based fight won, then FightPay (the old screen's end path).</summary>
        static (Battle battle, WinRecord win) OldWin(Player p, string monster, string zone, string room, uint seed)
        {
            Cheats.OneHit = true;
            Cheats.God = true;
            var b = new Battle(p, Db.Monster(monster), new Mulberry32(seed)) { ZoneId = zone };
            for (int turn = 0; !b.IsOver && turn < 40; turn++) b.Attack();
            Cheats.Reset();
            Assert.AreEqual("victory", b.State, monster);
            return (b, FightPay.Win(p, b.Rewards, room, b.Enemy.Def));
        }

        /// <summary>The block fight won, then the same FightPay.</summary>
        static (Battle battle, WinRecord win) BlockWin(Player p, string monster, string zone, string room, uint seed)
        {
            var f = Start(p, monster, zone, room, seed);
            f.Enemy.Hp = 0;
            f.Advance(.1, false);
            Assert.IsTrue(f.Won, monster);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual("victory", f.Battle.State, monster);
            return (f.Battle, FightPay.Win(p, f.Battle.Rewards, room, f.Battle.Enemy.Def));
        }

        static Player Hunter(string cls)
        {
            var p = Player.CreateNew("Test", cls);
            p.Data.Guild.Hunts.Add(new HuntState { Key = "kill:mossling", Count = 0 });
            return p;
        }

        [Test] public void TheSharedEndPaysABlockWinAsATurnBasedOne()
        {
            foreach (var (monster, zone, room) in new[] { ("mossling", "thornwood", "thornwood_path"), ("thornheart", "thornheart_hollow", "thornheart_hollow") })
            {
                var a = Hunter("warrior");
                var b = Hunter("warrior");
                double goldA = a.Gold, goldB = b.Gold;
                var (oldBattle, oldWin) = OldWin(a, monster, zone, room, 5);
                var (blockBattle, blockWin) = BlockWin(b, monster, zone, room, 5);
                var m = Db.Monster(monster);
                Assert.AreEqual(oldBattle.RewardScale, blockBattle.RewardScale, monster);
                Assert.AreEqual(oldWin.Rewards.Xp, blockWin.Rewards.Xp, monster);
                Assert.AreEqual(a.Xp, b.Xp, monster);
                Assert.AreEqual(a.Level, b.Level, monster);
                Assert.That(blockWin.Rewards.Gold, Is.InRange(m.Gold[0], m.Gold[1]), monster);
                Assert.AreEqual(goldA + oldWin.Rewards.Gold, a.Gold, monster);
                Assert.AreEqual(goldB + blockWin.Rewards.Gold, b.Gold, monster);
                Assert.AreEqual(oldWin.Kills.Select(k => (k.Quest.Id, k.Count, k.Target)), blockWin.Kills.Select(k => (k.Quest.Id, k.Count, k.Target)), monster);
                Assert.AreEqual(oldWin.Hunts.Select(h => (h.Hunt.Key, h.Count)), blockWin.Hunts.Select(h => (h.Hunt.Key, h.Count)), monster);
                Assert.AreEqual(a.Data.Guild.Hunts[0].Count, b.Data.Guild.Hunts[0].Count, monster);
            }
            // The quest and the hunt were counted (not just equally zero).
            var c = Hunter("rogue");
            Assert.AreEqual(1, BlockWin(c, "mossling", "thornwood", "thornwood_path", 9).win.Hunts.Count);
            Assert.AreEqual(1, BlockWin(c, "thornheart", "thornheart_hollow", "thornheart_hollow", 9).win.Kills.Count);
        }

        [Test] public void TheGateGuardIsRecordedTheSameByBothFights()
        {
            foreach (var cls in Classes)
            {
                string guard = Db.Room("road_gate").Boss.ByClass[cls];
                var a = Player.CreateNew("Test", cls);
                var b = Player.CreateNew("Test", cls);
                var oldWin = OldWin(a, guard, "road", "road_gate", 3).win;
                var blockWin = BlockWin(b, guard, "road", "road_gate", 3).win;
                Assert.IsTrue(oldWin.GuardBeaten, cls);
                Assert.IsTrue(blockWin.GuardBeaten, cls);
                CollectionAssert.AreEqual(a.Data.GuardsBeaten, b.Data.GuardsBeaten, cls);
                Assert.AreEqual(oldWin.Rewards.Xp, blockWin.Rewards.Xp, cls);
            }
        }

        [Test] public void ABlockLossToABossGrowsItsGritAndAWinClearsIt()
        {
            var hero = BlockMainBots.Hero("warrior", 5, true, 0);
            var f = Start(hero, "thornheart", "thornheart_hollow", "thornheart_hollow");
            hero.Data.Hp = 0;
            f.Advance(.1, false);
            Assert.IsTrue(f.Over);
            Assert.IsTrue(f.Battle.BlockEnd());
            Assert.AreEqual("defeat", f.Battle.State);
            Assert.AreEqual(1, hero.Data.BossGrit["thornheart"]);
            hero.RestoreFull();
            var g = Start(hero, "thornheart", "thornheart_hollow", "thornheart_hollow");
            Assert.Greater(g.Battle.Grit, 0);
            g.Enemy.Hp = 0;
            g.Advance(.1, false);
            g.Battle.BlockEnd();
            Assert.AreEqual("victory", g.Battle.State);
            Assert.IsFalse(hero.Data.BossGrit.ContainsKey("thornheart"));
        }

        [Test] public void FleeingABlockFightFollowsTheOldRule()
        {
            var hero = BlockMainBots.Hero("rogue", 2, false, 1);
            var f = Start(hero, "mossling", "thornwood", "thornwood_path");
            Assert.IsTrue(f.Battle.CanFlee);
            f.Battle.BlockFled();
            Assert.AreEqual("fled", f.Battle.State);
            var boss = Start(BlockMainBots.Hero("rogue", 5, true, 1), "thornheart", "thornheart_hollow", "thornheart_hollow");
            Assert.IsFalse(boss.Battle.CanFlee);
        }

        [Test] public void WithTheSwitchOffEveryMapFightIsTheOldOne()
        {
            bool had = Session.HasPlayer;
            var before = had ? Session.Player : null;
            try
            {
                Session.Start(BlockMainBots.Hero("warrior", 3, true, 2));
                var plain = new BattleSetup { ZoneId = "thornwood", MonsterId = "mossling", RoomId = "thornwood_path", X = 400, Y = 600 };
                BlockMode.Fights = false;
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(plain));
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(new BattleSetup { ZoneId = "thornwood", MonsterId = "mimic", Mimic = true, RoomId = "thornwood_path" }));
                BlockMode.Fights = true;
                Assert.IsInstanceOf<BlockBattleScreen>(MapFight.Screen(plain));
                // The Spire, Heroic rematches, the Lucky Impling and monsters the block fight can't show stay turn-based.
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(new BattleSetup { ZoneId = "thornwood", MonsterId = "mossling", RoomId = "thornwood_path", TowerFloor = 2 }));
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(new BattleSetup { ZoneId = "thornheart_hollow", MonsterId = "thornheart", RoomId = "thornheart_hollow", Heroic = true }));
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(new BattleSetup { ZoneId = "thornwood", MonsterId = Monsters.LuckyId, RoomId = "thornwood_path" }));
                Assert.IsInstanceOf<BattleScreen>(MapFight.Screen(new BattleSetup { ZoneId = "fen", MonsterId = "mire_toad", RoomId = "thornwood_path" }));
                var elite = (BlockBattleScreen)MapFight.Screen(new BattleSetup { ZoneId = "thornwood", MonsterId = "thornback_boar", Elite = "hulking", RoomId = "thornwood_path" });
                Assert.IsNotNull(elite.Map.Monster.Elite);
                Assert.AreSame(Session.Player, elite.Fight.Hero);
            }
            finally
            {
                BlockMode.Fights = true;
                Session.Start(before);
            }
        }
    }
}
