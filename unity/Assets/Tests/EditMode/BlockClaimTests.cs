using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>An outside reader's claims about job 1's block rules (art/tests/loop/gemini_job1_claims.txt), each pinned.</summary>
    public sealed class BlockClaimTests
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

        static MonsterDef Twisted(string id, string twist) =>
            BlockRoad.Move(Db.Monster(id), new BlockTier { Level = 0, Hp = 1, Twists = { twist } });

        static BlockFight Chain(string cls, params MonsterDef[] chain) =>
            new BlockFight(BlockFight.Starter(cls), BlockBuild.Start(cls), chain, new Dice());

        static void Set(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
        }

        // Claim 1: the first monster's arrival and its twist statuses reach the screen on the first Advance.
        [Test] public void FirstMonsterArrivesWithItsTwistAsEvents()
        {
            var m = Twisted("mossling", "fury");
            var f = Chain("warrior", m, m);
            var events = f.Advance(.1, false);
            int arrive = events.FindIndex(e => e.Kind == "arrive");
            Assert.GreaterOrEqual(arrive, 0, "no arrive event for the first monster");
            Assert.AreEqual("Mossling", events[arrive].Move);
            Assert.AreEqual(2, events[arrive].Left);
            var cry = events.Skip(arrive).FirstOrDefault(e => e.Kind == "status");
            Assert.IsNotNull(cry, "the twist's status never reached the screen");
            Assert.AreEqual("enemy", cry.Target);
            Assert.AreEqual("war_cry", cry.Status);
            Assert.IsFalse(f.Advance(.1, false).Any(e => e.Kind == "arrive"));   // once
            // A fight with no twist still says the monster is here.
            var plain = new BlockFight("warrior", "thornback_boar", false, new Dice());
            Assert.AreEqual(1, plain.Advance(.1, false).Count(e => e.Kind == "arrive"));
        }

        // Claim 2: a boss killed from above half HP sends no "phase".
        [Test] public void BossKilledFromAboveHalfSendsNoPhase()
        {
            var f = new BlockFight("warrior", "thornheart", false, new Dice());
            f.Enemy.MaxHp = 1;
            f.Enemy.Hp = 1;
            Set(f, 1, 1, 1);
            Assert.IsTrue(f.Play(0));
            Assert.IsTrue(f.Won);
            Assert.IsFalse(f.Events.Any(e => e.Kind == "phase"), "a dead boss changed phase");
            Assert.IsFalse(f.SecondHalf);
        }

        // Claim 3: with no walk-in the next monster still arrives (its event, its twist's clock, its own seconds).
        [Test] public void NoWalkInStillArrives()
        {
            Data.WalkIn = 0;
            var m = Twisted("mossling", "fury");
            var f = Chain("warrior", m, m);
            f.Advance(.1, false);
            f.Advance(3, false);
            f.Enemy.Hp = 0;
            var events = f.Advance(.05, false);
            Assert.AreEqual(1, f.Beaten);
            Assert.IsTrue(events.Any(e => e.Kind == "arrive"), "no arrive");
            var cry = f.Battle.Statuses("enemy").Single(s => s.Def.Id == "war_cry");
            Assert.Greater(f.Remaining(cry), 3 * Data.Turn - .2, "the twist's status has no clock");
            f.Enemy.Hp = 0;
            f.Advance(.5, false);
            Assert.Less(f.MonsterSeconds[1], 1, "the second monster's seconds count from the fight's start");
        }

        // Claim 4: the next monster's twist waits for its arrival, and a status the hero already carries is not doubled.
        [Test] public void NextMonsterTwistWaitsAndNeverDoubles()
        {
            var m = Twisted("mossling", "ambush_shock");
            var f = Chain("warrior", m, m);
            f.Advance(.1, false);
            var shock = f.Battle.Statuses("player").Single(s => s.Def.Id == "shock");
            f.Advance(2, false);
            f.Enemy.Hp = 0;
            f.Advance(.05, false);
            Assert.IsTrue(f.Walking);
            Assert.AreEqual(1, f.Battle.Statuses("player").Count(s => s.Def.Id == "shock"), "doubled during the walk-in");
            Assert.AreSame(shock, f.Battle.Statuses("player").Single(s => s.Def.Id == "shock"));
            f.Advance(1.3, false);
            Assert.IsFalse(f.Walking);
            Assert.AreEqual(1, f.Battle.Statuses("player").Count(s => s.Def.Id == "shock"), "doubled on arrival");
            Assert.Greater(f.Remaining(shock), 3 * Data.Turn - .2);      // its clock runs from the arrival
            f.Enemy.Hp = 100000;
            f.Hero.Data.Hp = 100000;
            for (int i = 0; i < 40; i++) { f.Hero.Data.Hp = f.Hero.MaxHp; f.Advance(.5, false); }
            Assert.IsFalse(f.Battle.Statuses("player").Any(s => s.Def.Id == "shock"), "the hero stays Shocked forever");

            var w = Twisted("mossling", "fury");
            var g = Chain("warrior", w, w);
            g.Advance(.1, false);
            g.Enemy.Hp = 0;
            g.Advance(.05, false);
            Assert.IsTrue(g.Walking);
            Assert.AreEqual(0, g.Battle.Statuses("enemy").Count, "the walking-in monster has its War Cry already");
            g.Advance(1.3, false);
            Assert.AreEqual(1, g.Battle.Statuses("enemy").Count(s => s.Def.Id == "war_cry"));
        }

        // Claim 5: a loadout with no charm list is worn like one with an empty list.
        [Test] public void NullCharmsAreNoCharms()
        {
            var s = new BlockSession("warrior");
            var l = s.Loadout.Clone();
            l.Charms = null;
            Assert.IsNull(s.Check(l));
            Assert.IsTrue(s.SetBuild(l));
            Assert.AreEqual(0, s.Build.Charms.Length);
            Assert.AreEqual(0, BlockBuild.Of("warrior", l).Charms.Length);
            Assert.AreEqual(0, l.Clone().Charms.Count);
        }

        // Claim 6: a kind with no damage that puts a status on the enemy is not harmless.
        [Test] public void EnemyStatusIsNotHarmless()
        {
            Assert.IsFalse(new BlockMove { Status = "weaken", Turns = new[] { 2, 2, 2 } }.Harmless);
            Assert.IsFalse(new BlockMove { Heal = new[] { .1, .1, .1 }, Extra = new Apply { Status = "weaken", Turns = 2 } }.Harmless);
            Assert.IsTrue(new BlockMove { Status = "war_cry", Self = true, Turns = new[] { 1, 1, 1 } }.Harmless);
            Assert.IsTrue(new BlockMove { Heal = new[] { .1, .1, .1 }, Extra = new Apply { Status = "regen", Self = true, Turns = 2 } }.Harmless);
            var cls = Data.Classes["warrior"];
            cls.Kinds.Add(new BlockMove { Id = "hex", Name = "Hex", Status = "weaken", Turns = new[] { 2, 2, 2 } });
            var b = BlockBuild.Of("warrior", new BlockLoadout { Kinds = { "strike", "guard", "hex" }, Special = "breaker", Weapon = "sword" });
            var f = new BlockFight(BlockFight.Starter("warrior"), b, new[] { Db.Monster("mossling"), Db.Monster("mossling") }, new Dice());
            f.Enemy.Hp = 0;
            f.Advance(.05, false);
            Assert.IsTrue(f.Walking);
            Set(f, 3, 3);
            Assert.IsFalse(f.CanPlay(0));
            Assert.IsFalse(f.Play(0));
        }

        // Claim 7: a live switch between Pocket and Board holds on the next stops of the road.
        [Test] public void BoardSwitchHoldsOnTheNextStop()
        {
            var s = new BlockSession("warrior");
            var r = s.Start("thornwood", 1, new Mulberry32(3));
            Assert.IsFalse(r.Fight.Board);
            r.Fight.Toggle();
            while (!r.Fight.Over)
            {
                r.Fight.Hero.Data.Hp = r.Fight.Hero.MaxHp;
                r.Fight.Enemy.Hp = 0;
                r.Fight.Advance(1.3, false);
            }
            Assert.IsTrue(r.Continue());
            Assert.IsTrue(r.Fight.Board, "the switch went back at the next stop");
        }
    }
}
