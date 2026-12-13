using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// An Elite is never above the hero (2026-12-07: a Lv 2 warrior out of Brindlemoor met a Lv 3 Elite boar). Every
    /// monster, Tough or not, may spawn as an Elite only once the hero's level reaches the monster's level +
    /// `Elite.Levels` (Monsters.EliteAllowed, a port of eliteAllowed in src/game/Elites.ts; the same cases throw in
    /// scripts/sim.ts). Wanted Elites follow the same gate: a bounty is posted only once its Elite can spawn (the hero's
    /// level never drops, so a posted one can always be finished), and a quest's "any Elite" only raises the odds.
    /// </summary>
    public class EliteGateTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(int level)
        {
            var p = Player.CreateNew("Gate", "warrior");
            p.Data.Level = level;
            p.Data.Visited.AddRange(new[] { "road_cart", "road_mill", "road_gate", "brindlemoor" }.Where(id => !p.Data.Visited.Contains(id)));
            p.Data.Guild.Board.Clear();
            p.Data.Guild.Hunts.Clear();
            return p;
        }

        [Test]
        public void AnEliteIsNeverAboveTheHero()
        {
            Assert.AreEqual(1, Db.B.Elite.Levels);
            var boar = Db.Monster("thornback_boar");
            Assert.AreEqual(2, boar.Level);
            Assert.IsFalse(boar.Tough);
            Assert.IsFalse(Monsters.EliteAllowed(boar, 2), "a Lv 2 hero meets no Elite boar (it would be Lv 3)");
            Assert.IsTrue(Monsters.EliteAllowed(boar, 3), "a Lv 3 hero can");
            Assert.IsTrue(Monsters.EliteAllowed(Db.Monster("mossling"), 2), "a Lv 1 monster's Elite is Lv 2: fine for a Lv 2 hero");
        }

        [Test]
        public void TheToughGateIsUnchanged()
        {
            var imp = Db.Monster("ash_imp");
            Assert.IsTrue(imp.Tough);
            Assert.IsFalse(Monsters.EliteAllowed(imp, imp.Level));
            Assert.IsTrue(Monsters.EliteAllowed(imp, imp.Level + 1));
        }

        [Test]
        public void TheGateHoldsForEveryMonster()
        {
            foreach (var m in Db.Data.Monsters)
            {
                Assert.IsFalse(Monsters.EliteAllowed(m, m.Level + Db.B.Elite.Levels - 1), m.Id);
                Assert.IsTrue(Monsters.EliteAllowed(m, m.Level + Db.B.Elite.Levels), m.Id);
            }
        }

        [Test]
        public void ABountyIsPostedOnlyOnceItsEliteCanSpawn()
        {
            var lv2 = Hero(2);
            Assert.IsTrue(Features.On(lv2, "elites"));
            var pool2 = Guild.HuntPool(lv2).Select(h => h.Key).ToList();
            CollectionAssert.DoesNotContain(pool2, "elite:thornback_boar");
            CollectionAssert.Contains(pool2, "elite:mossling");
            CollectionAssert.Contains(pool2, "kill:thornback_boar", "the plain hunt is still there");

            var pool3 = Guild.HuntPool(Hero(3)).Select(h => h.Key).ToList();
            CollectionAssert.Contains(pool3, "elite:thornback_boar");
        }

        [Test]
        public void AnOldNoticeForAGatedEliteComesOffTheBoard()
        {
            // A board from before the gate (an old save) holding the boar's bounty: the board drops it when the clerk's
            // page opens (GuildPanel refreshes before drawing), so it cannot be taken while its Elite cannot spawn.
            var lv2 = Hero(2);
            lv2.Data.Guild.Board.Add("elite:thornback_boar");
            Guild.RefreshBoard(lv2, new SystemRng());
            CollectionAssert.DoesNotContain(lv2.Data.Guild.Board, "elite:thornback_boar");

            var lv3 = Hero(3);
            lv3.Data.Guild.Board.Add("elite:thornback_boar");
            Guild.RefreshBoard(lv3, new SystemRng());
            CollectionAssert.Contains(lv3.Data.Guild.Board, "elite:thornback_boar", "at Lv 3 it stays");
        }

        [Test]
        public void NoQuestNamesAnEliteItsHeroCouldNotMeet()
        {
            // The story's quests ask for no Elite of a named monster; an "any Elite" quest only raises the odds
            // (Quests.WantsElite) of spawns that pass the gate. If one is ever added, it needs the gate's thought.
            Assert.IsFalse(Db.Quests().Any(q => q.Objective.Kind == "kill" && q.Objective.Elite && q.Objective.MonsterId != null));
        }
    }
}
