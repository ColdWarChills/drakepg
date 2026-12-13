using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The block fight in the main game (BlockMain, FightPay, MapFight): a monster with no block numbers can be fought,
    /// the shared end path pays a block win as it pays a turn-based one, and the switch off leaves the old fight.
    /// Nothing here saves or writes the play record (FightPay is the rules part of FightEnd).
    /// </summary>
    public sealed class BlockMainTests
    {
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
            // The whole line falls (an everyday monster comes as a line of copies; it pays once, as the turn-based fight).
            foreach (var b in f.Line) b.Enemy.Hp = 0;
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
                BlockMode.Fights = true;
                Assert.IsInstanceOf<BlockBattleScreen>(MapFight.Screen(plain));
            }
            finally
            {
                BlockMode.Fights = true;
                Session.Start(before);
            }
        }
    }
}
