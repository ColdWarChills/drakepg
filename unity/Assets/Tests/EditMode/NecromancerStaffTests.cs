using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class NecromancerStaffTests
    {
        Player p;
        [SetUp]
        public void Setup()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
            p = OpeningRun.NewMage();
            p.Data.Location = Db.Data.TownStart.Clone();
        }

        WeaponRole Other => WeaponRoles.Current(p) == WeaponRole.Necromancer ? WeaponRole.Original : WeaponRole.Necromancer;
        void Swap() => Assert.IsNull(WeaponRoles.Equip(p, Other, _ => true));

        [Test]
        public void RealGearSwapsBackAfterLoadingAndDoesNotDuplicate()
        {
            string original = p.Data.Equipment["weapon"].Uid;
            Swap();
            var staff = p.Data.Equipment["weapon"];
            Assert.IsTrue(staff.Locked);
            Assert.AreEqual("staff", BlockMain.Build(p).Weapon.Id);
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.IsTrue(WeaponRoles.Current(p) == WeaponRole.Necromancer);
            Assert.IsTrue(WeaponRoles.Current(OpeningRun.Wood.Start(p).Hero) == WeaponRole.Necromancer);
            Swap();
            Assert.AreEqual(original, p.Data.Equipment["weapon"].Uid);
            Assert.AreEqual("root", BlockLink.For(p.Weapon).Rule);
            int next = p.Data.NextUid;
            Swap();
            Assert.AreEqual(staff.Uid, p.Data.Equipment["weapon"].Uid);
            Assert.AreEqual(next, p.Data.NextUid);
            Assert.IsFalse(p.Data.Gear.Any(g => g.ItemId == staff.ItemId));
        }

        [Test]
        public void GiftIsOnlyInTownAndFailedWritesRollBackBothWays()
        {
            p.Data.Location.RoomId = "thornwood_path";
            Assert.IsFalse(WeaponRoles.Available(p,Other));
            Assert.IsNotNull(WeaponRoles.Equip(p, Other, _ => true));
            p.Data.Location = Db.Data.TownStart.Clone();
            for (int i = 0; i < 2; i++)
            {
                string before = JsonConvert.SerializeObject(p.Data, Json.Settings);
                Assert.IsNotNull(WeaponRoles.Equip(p, Other, _ => false));
                Assert.AreEqual(before, JsonConvert.SerializeObject(p.Data, Json.Settings));
                Swap();
            }
        }

        [Test]
        public void SpareHandKeepsTheOldWeaponWhenTheBagIsFull()
        {
            string original = p.Data.Equipment["weapon"].Uid;
            Swap();
            var staff = p.Data.Equipment["weapon"];
            Swap();
            Assert.IsTrue(p.Equip(staff.Uid,"spare"));
            int free = p.FreeSlots;
            for (int i = 0; i < free; i++) p.Data.Gear.Add(p.MakeGear("worn_staff"));
            Swap();
            Assert.AreEqual(original, p.Data.Equipment["spare"].Uid);
            Swap();
            Assert.AreSame(staff, p.Data.Equipment["spare"]);
            Assert.AreEqual(original, p.Data.Equipment["weapon"].Uid);
        }

        [Test]
        public void FullBagAndSellingDoNotCreateFreeExtraWeapons()
        {
            int free = p.FreeSlots;
            for (int i = 0; i < free; i++) p.Data.Gear.Add(p.MakeGear("worn_staff"));
            Assert.IsNotNull(WeaponRoles.Equip(p, Other, _ => true));
            p.Data.Gear.RemoveAt(0);
            Swap();
            var staff = p.Data.Equipment["weapon"];
            Swap();
            Assert.AreEqual(0, p.SellGear(staff.Uid));
            p.ToggleLock(staff.Uid);
            Assert.Greater(p.SellGear(staff.Uid), 0);
            Assert.IsFalse(WeaponRoles.Available(p,Other));
        }

        [Test]
        public void FireSweepRaisesTheActualDeadAndStaggersTheirHits()
        {
            Swap();
            var f = OpeningRun.Wood.Start(p);
            f.Advance(0, false);
            var bodies = f.Line.ToArray();
            Assert.IsTrue(f.Play(0));
            var raises = f.Events.Where(e => e.Kind == "raise").ToList();
            var cfg = f.Rules.Necromancy;
            Assert.AreEqual(cfg.Limit, raises.Count);
            foreach (var e in raises) Assert.AreSame(bodies[e.Place].Enemy.Def, e.Ally.Def);
            Assert.AreNotSame(raises[0].Ally, raises[1].Ally);
            Assert.Greater(raises[1].Ally.NextHit, raises[0].Ally.NextHit);
            var target = f.Enemy;
            double hp = target.Hp;
            var hit = f.Advance(cfg.First + .01, false).Single(e => e.Kind == "raisedHit");
            Assert.AreSame(raises[0].Ally, hit.Ally);
            Assert.Greater(hit.Damage, 0);
            Assert.AreEqual(hp - hit.Damage, target.Hp);
            Assert.AreEqual(cfg.MaxStrikes - 1, hit.Left, "the opening pair adds a strike");
            Assert.IsEmpty(OpeningRun.Wood.Start(p).Allies);
        }

        BlockFight Pair()
        {
            var f = new BlockFight(p, BlockMain.Build(p),
                new[] { Db.Monster("ash_imp"), Db.Monster("thornback_boar") }, new Mulberry32(4));
            f.Advance(0, false);
            f.Line[1].Enemy.Hp = 0;
            f.Advance(.02, false);
            return f;
        }

        [Test]
        public void BackRowKillCanDeliverTheWinningBlowWithoutAnExtraReward()
        {
            Assert.IsEmpty(Pair().Allies);
            Swap();
            var f = Pair();
            Assert.AreEqual("thornback_boar", f.Allies.Single().Def.Id);
            f.Enemy.Hp = 1;
            var events = f.Advance(f.Rules.Necromancy.First + .02, false);
            Assert.IsTrue(f.Won);
            Assert.IsEmpty(f.Allies);
            Assert.AreEqual("raised", f.Kills.Last().cause);
            Assert.AreEqual(2, f.Beaten);
            Assert.AreEqual(1, events.Count(e => e.Kind == "won"));
            Assert.IsFalse(events.Any(e => e.Kind == "raise"));
        }

        [Test]
        public void WaitForAVisibleTargetAndSpendOnlyThreeAttacks()
        {
            Swap();
            var f = OpeningRun.Wood.Start(p);
            f.Advance(0, false);
            f.Line[2].Enemy.Hp = 0;
            f.Advance(.02, false);
            f.Enemy.Hp = 5000;
            var cfg = f.Rules.Necromancy;
            f.Seen = _ => false;
            Assert.IsFalse(f.Advance(cfg.First + .03, false).Any(e => e.Kind == "raisedHit"));
            f.Seen = _ => true;
            var hits = f.Advance(cfg.Interval * cfg.Strikes, false).Count(e => e.Kind == "raisedHit");
            Assert.AreEqual(cfg.Strikes, hits);
            Assert.IsEmpty(f.Allies);
        }
    }
}
