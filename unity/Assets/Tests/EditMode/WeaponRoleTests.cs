using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class WeaponRoleTests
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

        void Equip(WeaponRole role) => Assert.IsNull(WeaponRoles.Equip(p, role, _ => true));

        [TestCase("mage")]
        [TestCase("rogue")]
        [TestCase("warrior")]
        public void ChangeRoleWithoutResettingTheBuild(string cls)
        {
            p = Player.CreateNew("Test", cls);
            p.Data.Location = Db.Data.TownStart.Clone();
            var original = p.Data.Equipment["weapon"].Uid;
            var books = BlockBooks.Kinds(p);
            var special = BlockBooks.Special(p);
            BlockBooks.State(p).Progress[books[0]] = new SpellRecord { Wins = 1 };
            Equip(WeaponRole.Necromancer);
            Equip(WeaponRole.Ranger);
            int next = p.Data.NextUid;
            p = SaveFile.Read(SaveFile.Write(p));
            Assert.IsTrue(BlockMain.Build(p).Ranger);
            Assert.IsTrue(Items.TwoHanded(p.Weapon));
            CollectionAssert.AreEqual(books, BlockBooks.Kinds(p));
            Assert.AreEqual(1, SpellProgress.Record(p,books[0]).Wins);
            Assert.AreEqual(special, BlockBooks.Special(p));
            Equip(WeaponRole.Necromancer);
            Equip(WeaponRole.Original);
            Assert.AreEqual(original,p.Data.Equipment["weapon"].Uid);
            Assert.AreEqual(next,p.Data.NextUid);
            Assert.AreEqual(2,p.Data.Gear.Count(g => g.Locked == true));
        }

        [Test]
        public void UnsuccessfulBowSwapRestoresTheStaffAndTheReceipt()
        {
            Equip(WeaponRole.Necromancer);
            var before = JsonConvert.SerializeObject(p.Data, Json.Settings);
            Assert.IsNotNull(WeaponRoles.Equip(p,WeaponRole.Ranger,_ => false));
            Assert.AreEqual(before,JsonConvert.SerializeObject(p.Data, Json.Settings));
        }

        BlockFight Stage(WeaponRole role)
        {
            Equip(role);
            var f = OpeningRun.Wood.Start(p);
            f.Advance(0,false);
            foreach (var b in f.Line) b.Enemy.Hp = 1000;
            return f;
        }

        static BattleEvent[] Run(BlockFight f, int slot, int n)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(Enumerable.Repeat(slot,n));
            f.Events.Clear();
            Assert.IsTrue(f.Play(0));
            return f.Events.ToArray();
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void BowActionsKeepTheBookAndSpendMarksOnce(int n)
        {
            var f = Stage(WeaponRole.Ranger);
            var target = f.Line[2];
            target.Enemy.Hp = 2000;
            var es = Run(f,1,n);
            Assert.IsTrue(es.Any(e => e.Kind == "run" && e.MoveId == "fire"));
            Assert.AreSame(target,f.MarkedTarget);
            Assert.AreEqual(n,f.Marks);
            Assert.AreEqual(2,es.Single(e => e.Kind == "shot").Place);
            Assert.AreEqual(System.Math.Min(n+1,3),Run(f,2,n).Count(e => e.Kind == "shot"));
            Assert.AreEqual(n,f.Marks);
            var volley = Run(f,3,n).Single(e => e.Kind == "shot");
            Assert.AreEqual(2,volley.Place);
            Assert.AreEqual(2*n,volley.Left);
            Assert.Greater(volley.Damage,0);
            Assert.AreEqual(0,f.Marks);
            Assert.AreEqual(1,Run(f,3,1).Single(e => e.Kind == "shot").Left);
        }

        [Test]
        public void ADeadMarkTransfersAndNeverShootsAnUnseenTarget()
        {
            // A Fire pair can already hit behind the front. Use a heal to isolate the bow.
            Assert.IsTrue(BlockBooks.Place(p,"support",1));
            var f = Stage(WeaponRole.Ranger);
            f.Line[2].Enemy.Hp = 5000;
            f.Line[1].Enemy.Hp = 2000;
            var hidden = f.Line[2];
            f.Seen = b => b != hidden;
            var mark = Run(f,1,2).Single(e => e.Kind == "shot");
            Assert.AreEqual(1,mark.Place);
            var first = f.MarkedTarget;
            Assert.AreSame(f.Line[1],first);
            first.Enemy.Hp = 0;
            f.Advance(.05,false);
            Assert.AreEqual(2,f.Marks);
            Assert.AreNotSame(first,f.MarkedTarget);
            Assert.AreNotSame(hidden,f.MarkedTarget);
            var volley = Run(f,3,1).Single(e=>e.Kind=="shot");
            Assert.AreEqual(3,volley.Left);
            Assert.AreNotSame(hidden,f.Line[volley.Place]);
            Assert.AreEqual(5000,hidden.Enemy.Hp);
        }

        [Test]
        public void OneCallsTwoExtendsThreeSweepsTheVisibleLine()
        {
            var f = Stage(WeaponRole.Necromancer);
            f.Line[2].Enemy.Hp = 0;
            f.Advance(.02,false);
            var ally = f.Allies.Single();
            var cfg = f.Rules.Necromancy;
            double normal = ally.NextHit;
            Run(f,1,1);
            Assert.Less(ally.NextHit,normal);
            Assert.AreEqual(cfg.Strikes,ally.Remaining);
            Run(f,2,2);
            Run(f,2,2);
            Assert.AreEqual(cfg.MaxStrikes,ally.Remaining);
            Run(f,3,3);
            Assert.IsTrue(ally.Sweep);
            var visible = f.Line.Take(2).ToList();
            f.Seen = b => visible.Contains(b);
            var hits = f.Advance(cfg.Ready+.04,false).Where(e=>e.Kind=="raisedHit").ToArray();
            CollectionAssert.AreEqual(new[]{0,1},hits.Select(e=>e.Place));
            Assert.IsTrue(hits.All(e=>e.Success && e.Damage>0));
            Assert.IsFalse(ally.Sweep);
            Assert.AreEqual(cfg.MaxStrikes-1,ally.Remaining);
        }
    }
}
