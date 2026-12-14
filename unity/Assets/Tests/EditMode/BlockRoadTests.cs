using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>The chain, the road, the session and the build (docs/LOOP_STEP1.md), on the data's own feed.</summary>
    public sealed class BlockRoadTests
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

        static BlockFight Chain(string cls, params string[] monsters) =>
            new BlockFight(BlockFight.Starter(cls), BlockBuild.Start(cls), monsters.Select(Db.Monster).ToList(), new Dice());

        static void Set(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
        }

        // Kills each monster as it comes (a test shortcut), with the hero kept alive.
        static void Win(BlockFight f)
        {
            while (!f.Over)
            {
                f.Hero.Data.Hp = f.Hero.MaxHp;
                f.Enemy.Hp = 0;
                f.Advance(1.3, false);
            }
        }

        // Test content: a fourth warrior kind, two charms and a tier I chest list.
        static void AddTestContent()
        {
            var cls = Data.Classes["warrior"];
            cls.Kinds.Add(new BlockMove { Id = "test_kind", Name = "Test Kind", Power = new[] { .2, .5, 1 } });
            cls.Specials.Add(new BlockMove { Id = "test_special", Name = "Test Special", Pattern = new[] { 1, 2, 3 }, Power = new[] { 1.0 } });
            cls.Weapons.Add(new BlockWeapon { Id = "test_weapon", Name = "Test Weapon", Swing = 3, Power = .3 });
            Data.Charms.Add(new BlockCharm { Id = "test_pouch", Name = "Test Pouch", Bag = new[] { 4, 3, 2 } });
            Data.Charms.Add(new BlockCharm { Id = "test_horn", Name = "Test Horn", Extra = 2 });
            Data.Charms.Add(new BlockCharm { Id = "test_third", Name = "Test Third" });
            cls.Chests[0] = new List<BlockDrop>
            {
                new BlockDrop { Type = "kind", Id = "test_kind" },
                new BlockDrop { Type = "charm", Id = "test_pouch" },
            };
            cls.Chests[1] = new List<BlockDrop>();
        }

        [Test] public void MenuFightsStillBuild()
        {
            CollectionAssert.AreEqual(new[] { "thornback_boar", "thornheart" }, Data.Singles.ToArray());
            foreach (string cls in Data.Classes.Keys)
            foreach (string id in Data.Singles)
            {
                var f = new BlockFight(cls, id, false, new Mulberry32(3));
                Assert.AreEqual(Data.Opening, f.Row.Count);
                Assert.AreEqual(Data.Fights[id].Room, f.Room);
                Assert.AreEqual(1, f.Chain.Count);
                Assert.AreEqual(f.Hero.ClassDef.Weapon, f.Hero.Data.Equipment["weapon"].ItemId);
                f.Advance(2, false);
                Assert.IsFalse(f.Walking);
            }
            var kinds = Data.Classes.Values.SelectMany(c => c.Kinds).ToList();
            Assert.AreEqual(24, kinds.Count);           // nine to start, fifteen to find (job 2, then batches 1 and 2 of the books)
            Assert.IsTrue(kinds.All(k => k.Icon != null && k.Dye != null && k.Text != "" && k.Id != null));
            var strike = Data.Classes["warrior"].Kind("strike");
            Assert.AreEqual("skill_heavy_strike", strike.Icon);
            Assert.AreEqual(0xf3a168, strike.Dye);
            Assert.AreEqual(0xcbb0ee, Data.Classes["rogue"].Kind("trick").Dye);
            CollectionAssert.AreEqual(new[] { "training_sword", "worn_staff", "rusty_dagger" },
                new[] { "warrior", "mage", "rogue" }.Select(c => Data.Classes[c].Weapon(Data.Classes[c].Start.Weapon).Item));
            Assert.AreNotEqual("", Data.Classes["mage"].Special("firestorm").Text);
            Assert.AreEqual(3, Data.Charms.Count);
            Assert.IsTrue(Data.Classes.Values.All(c => c.Chests.Count == 2 && c.Chests[0].Count == 3 && c.Chests[1].Count == 4));
            Assert.AreEqual(9, Data.Slots);
            Assert.AreEqual(1.5, Data.Drop);
            Assert.AreEqual(1.3, Data.FastDrop);
        }

        [Test] public void InsideAChainEverythingOfTheHeroCarries()
        {
            var f = Chain("warrior", "mossling", "mossling");
            f.Enemy.Hp = 500;
            Set(f, 1, 1, 1, 3, 3, 3, 2, 1);
            Assert.IsTrue(f.Play(0));                     // Strike x3: Shock on the monster
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "shock"));
            f.Advance(.45, false);
            Assert.IsTrue(f.Play(0));                     // Shout x3: War Cry on the hero
            var cry = f.Battle.Statuses("player").Single(s => s.Def.Id == "war_cry");
            f.Advance(.45, false);
            f.Hero.Data.Hp = 60;
            Assert.IsTrue(f.Potion());
            Assert.IsTrue(f.Defend());
            f.Advance(.45, false);
            Assert.IsTrue(f.Store(0));                    // the Guard block into the pocket
            f.PocketRest = 5;
            f.Advance(.45, false);
            Set(f, 1, 2);
            f.Guard = 3;
            f.GuardFactor = .5;
            f.Shield = 1;
            f.Cover = .8;
            var row = new List<int> { 2 };
            var pocket = f.Pocket.ToArray();
            double hp = f.Hero.Hp, focus = f.Focus, rest = f.Rest, potionRest = f.PotionRest, pocketRest = f.PocketRest,
                swing = f.Swing, left = f.Remaining(cry);
            Assert.Greater(rest, 0);
            Assert.Greater(potionRest, 0);
            Assert.Greater(swing, 0);
            f.Enemy.Hp = 1;
            Assert.IsTrue(f.Play(0));                     // a single Strike kills it
            Assert.AreEqual(1, f.Beaten);
            Assert.IsTrue(f.Walking);
            Assert.IsFalse(f.Over);
            var next = f.Events.Single(e => e.Kind == "next");
            Assert.AreEqual("Mossling", next.Move);
            Assert.AreEqual(1, next.Left);
            Assert.Less(f.Enemy.Hp, f.Enemy.MaxHp);      // Strike goes through: the next one arrives hurt
            Assert.Greater(f.Enemy.Hp, 0);
            CollectionAssert.AreEqual(row, f.Row);
            CollectionAssert.AreEqual(pocket, f.Pocket);
            Assert.AreEqual(hp, f.Hero.Hp);
            Assert.AreEqual(focus, f.Focus);
            Assert.AreEqual(rest, f.Rest);
            Assert.AreEqual(potionRest, f.PotionRest);
            Assert.AreEqual(pocketRest, f.PocketRest);
            Assert.AreEqual(swing, f.Swing);
            Assert.AreEqual(3, f.Guard);                 // Guard, Shield and Defend's cover are the hero's: they carry too
            Assert.AreEqual(.5, f.GuardFactor);
            Assert.AreEqual(1, f.Shield);
            Assert.AreEqual(.8, f.Cover);
            Assert.AreSame(cry, f.Battle.Statuses("player").Single(s => s.Def.Id == "war_cry"));
            Assert.AreEqual(left, f.Remaining(cry), 1e-9);
            // The new front one keeps only what reached it down the line (Strike goes through, so it may be Shocked).
            Assert.IsTrue(f.Battle.Statuses("enemy").All(s => s.Def.Id == "shock"));
            Assert.AreEqual(1, f.MonsterSeconds.Count);
        }

        [Test] public void WalkInLetsOnlyHarmlessKindsAndBlocksThrough()
        {
            var f = Chain("warrior", "mossling", "mossling");
            f.Enemy.Hp = 0;
            f.Advance(1 / 60.0, false);
            Assert.IsTrue(f.Walking);
            Assert.AreEqual(f.CastTime + f.WalkIn, f.UntilHit, 1e-9);
            f.Toggle();
            Set(f, 3, 1, 2);
            Assert.IsTrue(f.Armed);
            Assert.IsFalse(f.Fire());                     // a Special is an attack
            f.Toggle();
            Set(f, 1, 2, 3);
            Assert.IsFalse(f.CanPlay(0));
            Assert.IsFalse(f.Play(0));                    // Strike waits
            Assert.IsFalse(f.Play(1));                    // Guard hits too
            Assert.IsTrue(f.Play(2));                     // Shout has no attack
            double swing = f.Swing;
            int count = f.Row.Count;
            f.Drop = 1.4;
            f.Advance(.5, false);
            Assert.AreEqual(swing, f.Swing);             // the weapon waits
            Assert.AreEqual(0, f.Cast);                  // so does the monster's cast
            Assert.AreEqual(count + 1, f.Row.Count);     // blocks keep dropping
            Assert.IsFalse(f.Events.Any(e => e.Kind == "arrive"));
            f.Advance(.7, false);
            Assert.IsFalse(f.Walking);
            var arrive = f.Events.Single(e => e.Kind == "arrive");
            Assert.AreEqual("Mossling", arrive.Move);
            f.Advance(1, false);
            Assert.AreEqual(1, f.Cast, .05);             // its first cast started on arrival
            Assert.Greater(f.Swing, swing);
            Assert.IsTrue(f.Play(0));
        }

        // Poison x3 is far: the one behind is Poisoned too, ticks on its own and walks in hurt, still Poisoned.
        [Test] public void TickKillMovesOnAndTheNextKeepsItsPoison()
        {
            var f = Chain("rogue", "mossling", "mossling");
            f.Enemy.Hp = 500;
            Set(f, 1, 1, 1);
            Assert.IsTrue(f.Play(0));                     // Poison x3
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "poison"));
            Assert.IsTrue(f.Line[1].Statuses("enemy").Any(s => s.Def.Id == "poison"));
            f.Line[1].Enemy.Hp = f.Line[1].Enemy.MaxHp;
            f.Advance(5.1, false);
            f.Enemy.Hp = 1;
            f.Swing = 0;
            f.Advance(.2, false);
            Assert.AreEqual(1, f.Beaten);
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == "tick" && e.Target == "enemy" && e.Place == 0));
            Assert.AreEqual(1, f.Events.Count(e => e.Kind == "tick" && e.Target == "enemy" && e.Place == 1));
            Assert.IsTrue(f.Events.Any(e => e.Kind == "next"));
            Assert.Less(f.Enemy.Hp, f.Enemy.MaxHp);
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "poison"), "its poison came with it");
        }

        [Test] public void FirstDaggerStrikeKillLeavesTheSecondUnswung()
        {
            var f = Chain("rogue", "mossling", "mossling");
            f.Enemy.Hp = 1;
            f.Swing = f.Kit.Swing - .01;
            f.Advance(.05, false);
            Assert.AreEqual(1, f.Beaten);
            Assert.AreEqual(1, f.Events.Count(e => e.Source == "player" && e.Place == 0 && (e.Kind == "hit" || e.Kind == "miss")));
            // The dagger goes through: its first strike also reached the one behind (rolled on its own), the second never came.
            Assert.AreEqual(1, f.Events.Count(e => e.Source == "player" && e.Place == 1 && (e.Kind == "hit" || e.Kind == "miss")));
        }

        [Test] public void LastKillWinsTheChain()
        {
            var f = Chain("mage", "mossling", "mossling");
            Win(f);
            Assert.IsTrue(f.Won);
            Assert.AreEqual(2, f.Beaten);
            Assert.AreEqual(2, f.MonsterSeconds.Count);
            var one = Chain("mage", "mossling");
            one.Enemy.Hp = 0;
            one.Advance(.1, false);
            Assert.IsTrue(one.Won);
            Assert.AreEqual("won", one.Events.Last().Kind);
        }

        [Test] public void TierTwoMovesUpTheCurveAndFuryShowsAndEnds()
        {
            var tier = new BlockTier { Level = 2, Hp = 1, Twists = { "fury" } };
            var m = BlockRoad.Move(Db.Monster("mossling"), tier);
            var curve = Db.B.Tower.Curve;
            Assert.AreEqual(3, m.Level);
            Assert.AreEqual(JsMath.Round(34 * curve.Hp[2] / curve.Hp[0]), m.Hp);
            Assert.AreEqual(JsMath.Round(7 * curve.Damage[2] / curve.Damage[0]), m.Damage[1]);
            Assert.AreEqual(3, m.Defense["melee"]);
            Assert.AreEqual(1, Db.Monster("mossling").Level);     // the data is untouched
            var half = BlockRoad.Move(Db.Monster("mossling"), new BlockTier { Level = 0, Hp = .5 });
            Assert.AreEqual(17, half.Hp);
            Assert.IsNull(half.Tower);

            var f = new BlockFight(BlockFight.Starter("warrior"), BlockBuild.Start("warrior"), new[] { m, m }, new Dice());
            var cry = f.Battle.Statuses("enemy").Single(s => s.Def.Id == "war_cry");
            Assert.AreEqual(3 * Data.Turn, f.Remaining(cry), 1e-9);
            f.Enemy.Hp = 0;
            f.Advance(1 / 60.0, false);
            f.Advance(1.2, false);
            int arrive = f.Events.FindIndex(e => e.Kind == "arrive");
            Assert.GreaterOrEqual(arrive, 0);
            var shown = f.Events.Skip(arrive).First(e => e.Kind == "status");
            Assert.AreEqual("enemy", shown.Target);
            Assert.AreEqual("war_cry", shown.Status);
            var cry2 = f.Battle.Statuses("enemy").Single(s => s.Def.Id == "war_cry");
            Assert.AreEqual(3 * Data.Turn, f.Remaining(cry2), .05);
            f.Enemy.Hp = 100000;
            f.Advance(3 * Data.Turn + .1, false);
            Assert.IsFalse(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "war_cry"));
        }

        [Test] public void RoadCarriesHpAndPotionsAndStartsEachStopFresh()
        {
            var s = new BlockSession("warrior");
            Assert.IsFalse(s.TierOpen("thornwood", 2));
            Assert.IsNull(s.Start("thornwood", 2));
            var r = s.Start("thornwood", 1, new Mulberry32(5));
            Assert.IsNull(s.Start("thornwood", 1));
            Assert.AreEqual(3, r.Fight.Potions);
            Assert.AreEqual("thornwood_path", r.Fight.Room);
            CollectionAssert.AreEqual(new[] { "mossling", "thornback_boar", "mossling" }, r.Fight.Chain.Select(m => m.Id));
            Assert.IsFalse(r.Continue());                 // the fight is not over
            var first = r.Fight;
            Set(first, 3, 3, 3);
            Assert.IsTrue(first.Play(0));                 // Shout x3: War Cry on the hero
            Win(first);
            Assert.IsTrue(first.Battle.Statuses("player").Any(x => x.Def.Id == "war_cry"));
            first.Hero.Data.Hp = 70;
            first.Rest = 3;
            first.PocketRest = 4;
            first.Pocket[0] = 3;
            Assert.IsTrue(r.Continue());
            Assert.AreEqual("fight", r.Stage);
            Assert.AreEqual(1, r.Step);
            var f = r.Fight;
            Assert.AreNotSame(first, f);
            Assert.AreEqual("thornwood_deep", f.Room);
            Assert.AreEqual(70, f.Hero.Hp);
            Assert.AreEqual(Data.Opening, f.Row.Count);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, f.Pocket);
            Assert.AreEqual(0, f.Rest);
            Assert.AreEqual(0, f.PocketRest);
            Assert.AreEqual(0, f.PotionRest);
            Assert.AreEqual(Data.Focus, f.Focus);
            Assert.AreEqual(0, f.Battle.Statuses("player").Count);
            Assert.IsTrue(f.Potion());
            Win(f);
            f.Hero.Data.Hp = 50;
            Assert.IsTrue(r.Continue());
            Assert.AreEqual("camp", r.Stage);
            Assert.AreEqual(r.Hero.MaxHp, r.Hero.Hp);      // the campfire: HP back
            Assert.AreEqual(2, r.Hero.CountItem(Data.Potion)); // potions not
            Assert.IsTrue(r.Continue());
            Assert.AreEqual("fight", r.Stage);
            Assert.AreEqual("Hulking Thornback Boar", r.Fight.Enemy.Def.Name);
            Win(r.Fight);
            Assert.IsTrue(r.Continue());
            Assert.AreEqual("won", r.Stage);
            Assert.AreEqual("kind:bash", r.Prize.ToString());     // the first of the tier I list
            Assert.IsNull(s.Road);
            Assert.AreEqual(1, s.Best("thornwood"));
            Assert.IsTrue(s.TierOpen("thornwood", 2));
            Assert.AreEqual(3, r.StopHp.Count);
            var two = s.Start("thornwood", 2, new Mulberry32(5));
            Assert.IsTrue(two.Fight.Battle.Statuses("enemy").Any(x => x.Def.Id == "war_cry"));
            Assert.AreEqual("The Thornheart", BlockRoad.Foes(two.TierDef.End, two.TierDef).Single().Name);
        }

        [Test] public void LostFightEndsTheRoadWithNothing()
        {
            AddTestContent();
            var s = new BlockSession("warrior");
            var r = s.Start("thornwood", 1, new Mulberry32(9));
            Win(r.Fight);
            r.Continue();
            r.Hero.Data.Hp = 0;
            Assert.IsTrue(r.Fight.Over);
            Assert.IsTrue(r.Continue());
            Assert.AreEqual("lost", r.Stage);
            Assert.IsTrue(r.Over);
            Assert.IsFalse(r.Continue());
            Assert.IsNull(r.Prize);
            Assert.IsNull(s.Road);
            Assert.AreEqual(0, s.Best("thornwood"));
            Assert.IsFalse(s.Kinds.Contains("test_kind"));
        }

        [Test] public void ChestGivesTheListInOrderThenNothing()
        {
            AddTestContent();
            var s = new BlockSession("warrior");
            var got = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                var r = s.Start("thornwood", 1, new Mulberry32((uint)i));
                while (!r.Over)
                {
                    if (r.Stage == "fight") Win(r.Fight);
                    r.Continue();
                }
                got.Add(r.Prize?.ToString());
            }
            CollectionAssert.AreEqual(new[] { "kind:test_kind", "charm:test_pouch", null }, got);
            Assert.IsTrue(s.Kinds.Contains("test_kind"));
            Assert.IsTrue(s.Charms.Contains("test_pouch"));
            Assert.IsNull(s.ChestFor(1));
            Assert.IsNull(s.ChestFor(2));
            Assert.IsFalse(s.Give(new BlockDrop { Type = "kind", Id = "test_kind" }));
        }

        [Test] public void BuildChecks()
        {
            AddTestContent();
            var s = new BlockSession("warrior");
            var start = s.Loadout.Clone();
            Assert.IsNull(s.Check(start));
            BlockLoadout With(System.Action<BlockLoadout> change)
            {
                var l = start.Clone();
                change(l);
                return l;
            }
            Assert.AreEqual("kinds", s.Check(With(l => l.Kinds[2] = "strike")));        // twice the same
            Assert.AreEqual("kinds", s.Check(With(l => l.Kinds[2] = "test_kind")));     // not owned
            Assert.AreEqual("kinds", s.Check(With(l => l.Kinds.RemoveAt(2))));
            Assert.AreEqual("special", s.Check(With(l => l.Special = "test_special")));
            Assert.AreEqual("weapon", s.Check(With(l => l.Weapon = "test_weapon")));
            Assert.AreEqual("charms", s.Check(With(l => l.Charms.Add("test_pouch"))));
            s.Give(new BlockDrop { Type = "kind", Id = "test_kind" });
            s.Give(new BlockDrop { Type = "special", Id = "test_special" });
            s.Give(new BlockDrop { Type = "weapon", Id = "test_weapon" });
            foreach (var c in new[] { "test_pouch", "test_horn", "test_third" }) s.Give(new BlockDrop { Type = "charm", Id = c });
            var good = With(l =>
            {
                l.Kinds = new List<string> { "shout", "test_kind", "strike" };
                l.Special = "test_special";
                l.Weapon = "test_weapon";
                l.Charms = new List<string> { "test_pouch", "test_horn" };
            });
            Assert.IsNull(s.Check(good));
            Assert.AreEqual("charms", s.Check(With(l => l.Charms = new List<string> { "test_pouch", "test_pouch" })));
            Assert.AreEqual("charms", s.Check(With(l => l.Charms = new List<string> { "test_pouch", "test_horn", "test_third" })));
            Assert.IsFalse(s.SetBuild(With(l => l.Kinds[2] = "strike")));
            Assert.IsTrue(s.SetBuild(good));
            var b = s.Build;
            CollectionAssert.AreEqual(new[] { "shout", "test_kind", "strike" }, b.Kinds.Select(k => k.Id));
            Assert.AreEqual("test_weapon", b.Weapon.Id);
            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, b.Bag);
            Assert.AreEqual(2, b.Extra);
            var r = s.Start("thornwood", 1, new Mulberry32(2));
            Assert.AreEqual(Data.Opening, r.Fight.Row.Count);       // the horn's pair takes two drawn blocks' place
            CollectionAssert.AreEqual(new[] { 1, 1 }, r.Fight.Row.Skip(Data.Opening - 2));
            Assert.IsFalse(s.SetBuild(start));                       // never on a road
            Assert.AreEqual(3, r.Fight.Kit.Weapon.Swing);
        }

        [Test] public void BagCountsHoldOverManyDraws()
        {
            AddTestContent();
            var s = new BlockSession("warrior");
            s.Give(new BlockDrop { Type = "charm", Id = "test_pouch" });
            var l = s.Loadout.Clone();
            l.Charms.Add("test_pouch");
            Assert.IsTrue(s.SetBuild(l));
            var f = new BlockFight(BlockFight.Starter("warrior"), s.Build, new[] { Db.Monster("barkshell_beetle") }, new Mulberry32(11));
            var draws = f.Row.ToList();
            draws.Add(f.Next);
            while (draws.Count < 9 * 20)
            {
                f.Hero.Data.Hp = f.Hero.MaxHp;
                f.Enemy.Hp = f.Enemy.MaxHp;
                f.Cast = 0;
                f.Advance(f.DropTime, false);
                draws.Add(f.Next);
            }
            Assert.AreEqual(80, draws.Count(k => k == 1));
            Assert.AreEqual(60, draws.Count(k => k == 2));
            Assert.AreEqual(40, draws.Count(k => k == 3));
            for (int i = 0; i < 20; i++)
                CollectionAssert.AreEquivalent(new[] { 1, 1, 1, 1, 2, 2, 2, 3, 3 }, draws.Skip(i * 9).Take(9));
        }

        [Test] public void SameSeedSameRoad()
        {
            string Play(uint seed)
            {
                var s = BlockBot.Session("rogue", "thornwood", 2);
                var r = BlockBot.PlayRoad(s, "thornwood", 2, BlockBot.Style.Good, seed);
                return r.Stage + "|" + string.Join(",", r.StopHp) + "|" + string.Join(",", r.Fights.Select(f =>
                    $"{f.Real:F3}/{f.Runs[1]}/{f.Runs[2]}/{f.Runs[3]}/{f.Specials}/{f.Defends}/{f.Drunk}"));
            }
            string a = Play(4242);
            Assert.AreEqual(a, Play(4242));
            Assert.AreNotEqual(a, Play(4243));
        }

        [Test] public void SaveUnchangedThroughAWholeRoad()
        {
            string before = Saves.Export();
            var s = BlockBot.Session("warrior", "thornwood", 1);
            BlockBot.PlayRoad(s, "thornwood", 1, BlockBot.Style.Plain, 7);
            Assert.IsTrue(before == Saves.Export(), "Stored player changed");
        }
    }
}
