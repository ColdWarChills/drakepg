using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class BookTechniqueTests
    {
        sealed class FixedRoll : IRng
        {
            public double Roll = .25;
            public double Next() => Roll;
        }
        FixedRoll dice;
        [SetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        // Pin only the books, levels and draws. Play, damage, clocks and arrivals use the fight.
        BlockFight Fight(int level, params string[] books)
        {
            string cls = Db.Data.Blocks.Classes.First(c => c.Value.Kinds.Any(b => b.Id == books[0])).Key;
            var p = Player.CreateNew("Test", cls);
            var build = BlockBuild.Start(cls);
            var ids = books.Concat(build.Kinds.Select(m => m.Id)).Distinct().Take(3).ToArray();
            build.Kinds = ids.Select(id => BlockBooks.Find(cls,id)).ToArray();
            foreach (string id in ids)
                BlockBooks.State(p).Progress[id] = new SpellRecord { Wins = SpellProgress.Data.Wins[level - 1] };
            var chain = Enumerable.Range(0,4).Select(_ => Db.Monster("mossling").Clone()).ToArray();
            foreach (var m in chain) m.Hp = 4000;
            dice = new FixedRoll();
            var f = new BlockFight(p,build,chain,dice,true,campaign:true);
            f.Advance(0,false);
            return f;
        }
        static void Use(BlockFight f, int slot, int n, params int[] tail)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(Enumerable.Repeat(slot,n));
            row.AddRange(tail);
            f.Events.Clear();
            f.Lock = 0;
            Assert.IsTrue(f.Play(0));
            Assert.LessOrEqual(row.Count, f.Rules.Slots);
        }
        static bool Has(BlockFight f, string id, int place = 0) =>
            f.Line[place].Statuses("enemy").Any(s => s.Def.Id == id);
        static void Apply(BlockFight f, string id, bool self = false)
        {
            var list = (List<ActiveStatus>)f.Battle.Statuses(self ? "player" : "enemy");
            list.Add(new ActiveStatus { Def = Db.Status(id), Turns = 2 });
        }
        static void Swing(BlockFight f)
        {
            f.Cast = f.CastTime;
            f.Advance(.02,false);
        }

        [Test]
        public void AllBooksPlayAtEachSizeAndEveryLevel()
        {
            var all = Db.Data.Blocks.Classes.Values.SelectMany(c => c.Kinds).Select(b => b.Id).ToArray();
            CollectionAssert.AreEquivalent(all.Except(new[] { "fire","wind","frost" }), SpellProgress.Data.Techniques.Keys);
            foreach (var t in SpellProgress.Data.Techniques.Values)
            {
                Assert.IsNotEmpty(t.Combo);
                Assert.LessOrEqual(t.Combo.Length, 65, t.Combo);
            }
            foreach (var id in all)
                for (int level = 1; level <= SpellProgress.MaxLevel; level++)
                {
                    var f = Fight(level,id);
                    Assert.AreEqual(level,f.Battle.Spells.LevelOf(id));
                    for (int n=1; n<=3; n++)
                    {
                        Use(f,1,n,2,3,2);
                        Assert.AreEqual(n,f.Events.Single(e => e.Kind == "run").Left,id);
                        Assert.AreEqual(level >= SpellProgress.Data.TechniqueLevel && SpellProgress.Data.Techniques.ContainsKey(id),
                            f.Battle.Spells.Learned(id),id);
                        if (level < SpellProgress.Data.TechniqueLevel) Assert.IsFalse(f.Events.Any(e => e.Kind == "technique"),id);
                        f.Advance(.05,false);
                    }
                }
        }

        [Test]
        public void SupportNeedsExcessAndMasteryCleanses()
        {
            var f = Fight(2,"support");
            Use(f,1,1);
            Assert.AreEqual(0,f.Guard);
            f = Fight(5,"support");
            Apply(f,"weaken",true);
            f.Hero.Data.Hp = 1;
            Use(f,1,1);
            Assert.AreEqual(0,f.Guard);
            Assert.IsFalse(f.Battle.Statuses("player").Any(s => s.Def.Id == "weaken"));
            f.Hero.RestoreFull();
            Use(f,1,1);
            Assert.Greater(f.Guard,0);
        }

        [Test]
        public void FrostFeedsSparkOncePerFoeAndOneDelayPerPlay()
        {
            var f = Fight(5,"frost","spark");
            Use(f,1,3);
            Use(f,2,3);
            Assert.IsTrue(Has(f,"shock"));
            Assert.IsTrue(Has(f,"shock",1));
            Assert.AreEqual(1,f.Events.Count(e=>e.Kind=="delay"));
            Assert.Less(f.Cast,0);
        }

        [Test]
        public void HexDrainsOnceAndKeenSunburstFeedsTheNextSlot()
        {
            var f = Fight(5,"shadow_hex","sunburst","support");
            f.Hero.Data.Hp = 1;
            Use(f,1,3);
            Assert.IsTrue(Has(f,"weaken"));
            Assert.Greater(f.Hero.Hp,1);
            Assert.AreEqual(1,f.Events.Count(e=>e.Kind=="heal"));
            Use(f,2,3);
            Assert.IsTrue(Has(f,"marked"));
            CollectionAssert.AreEqual(new[]{3},f.Row);
        }

        [Test]
        public void GuardCountersAndStrikeConvertsShockInEitherDirection()
        {
            var f = Fight(5,"guard","strike");
            f.Rest = f.Rules.Rest;
            Use(f,1,1);
            Swing(f);
            Assert.IsTrue(Has(f,"shock"));
            Assert.AreEqual(0,f.Guard);
            Assert.Less(f.Rest,f.Rules.Rest - 1);
            Use(f,2,1);
            Assert.IsTrue(Has(f,"weaken"));
            f = Fight(5,"strike");
            Apply(f,"weaken");
            Use(f,1,1);
            Assert.IsTrue(Has(f,"shock"));
        }

        [Test]
        public void ShoutGathersWithoutCreatingAndRallyUsesWarCry()
        {
            foreach (int level in new[] {3,5})
            {
                var f = Fight(level,"shout","rally");
                Use(f,1,1,2,3,2,3,2);
                CollectionAssert.AreEqual(level==3 ? new[]{2,2,3,3,2} : new[]{2,2,2,3,3},f.Row);
                f.Rest = 4;
                Use(f,2,1);
                Assert.IsTrue(f.Battle.Statuses("player").Any(s=>s.Def.Id=="regen"));
                Assert.AreEqual(level==3 ? 4 : 0,f.Rest);
            }
        }

        [Test]
        public void SunderCarriesExposeAndRendCutsAnExposedFoe()
        {
            var f = Fight(5,"sunder","rend");
            Use(f,1,3);
            Assert.IsTrue(Has(f,"expose",1) && Has(f,"expose",2));
            Use(f,2,1);
            Assert.IsTrue(Has(f,"bleed"));
            Assert.AreEqual(1,f.Events.Count(e=>e.Kind=="tick" && e.Status=="bleed" && e.Damage>0));
        }

        [Test]
        public void HardenCuresAndBashReadiesOnlyOneSwing()
        {
            var f = Fight(5,"iron_skin","bash");
            Apply(f,"blind",true);
            Apply(f,"weaken",true);
            Use(f,1,3);
            Assert.IsFalse(f.Battle.Statuses("player").Any(s=>s.Def.Harmful));
            Assert.Greater(f.Guard,0);
            f.Guard = 0;
            Use(f,2,1);
            Assert.AreEqual(f.Kit.Swing,f.Swing);
            f.Advance(.02,false);
            Assert.Less(f.Swing,.03);
        }

        [Test]
        public void PoisonSpreadsOnceAndCutTicksWithoutConsumingIt()
        {
            foreach (int level in new[]{3,5})
            {
                var f = Fight(level,"poison","cut");
                dice.Roll = .01;
                Use(f,1,1);
                Use(f,2,1);
                Assert.IsTrue(Has(f,"poison"));
                Assert.AreEqual(1,f.Events.Count(e=>e.Kind=="tick" && e.Status=="poison"));
                Assert.IsFalse(Has(f,"poison",1));
                f.Enemy.Hp = 0;
                f.Advance(.02,false);
                Assert.AreEqual(level==3 ? 1 : 2,f.Line.Count(b=>b.Statuses("enemy").Any(s=>s.Def.Id=="poison")));
            }
        }

        [Test]
        public void EvasionDrawsAndBlindsAndBandageReducesRest()
        {
            var f = Fight(5,"trick","bandage");
            Use(f,1,3);
            dice.Roll = .9999;
            Swing(f);
            Assert.IsTrue(f.Events.Any(e=>e.Kind=="miss"));
            Assert.AreEqual(1,f.Row.Count);
            Assert.IsTrue(Has(f,"blind"));
            f.PotionRest = 10;
            Use(f,2,1);
            Assert.IsTrue(f.Battle.Statuses("player").Any(s=>s.Def.Id=="regen"));
            Assert.AreEqual(6,f.PotionRest);
        }

        [Test]
        public void ExposeFeedsKnivesThenHemorrhage()
        {
            var f = Fight(5,"expose","knives","hemorrhage");
            Apply(f,"poison");
            Use(f,1,1);
            Assert.IsTrue(Has(f,"marked"));
            Use(f,2,1);
            Assert.IsTrue(Has(f,"bleed"));
            f.Hero.Data.Hp = 1;
            Use(f,3,1);
            Assert.IsTrue(Has(f,"bleed",1));
            Assert.Greater(f.Hero.Hp,1);
        }

        [Test]
        public void SingleCutPoisonsExposedTargetsOnlyAtMastery()
        {
            foreach (int level in new[] { 3, 5 })
            {
                var f = Fight(level,"cut","expose");
                Use(f,2,3);
                Use(f,1,1);
                Assert.AreEqual(level == 5,Has(f,"poison"));
                Assert.AreEqual(level == 5,f.Events.Any(e=>e.Kind=="tick" && e.Status=="poison" && e.Damage>0));
            }
        }

        [Test]
        public void AFullRowKeepsItsBlocksAndMasteredTrickStillBlinds()
        {
            var f = Fight(5,"trick");
            Use(f,1,3);
            var row = (List<int>)f.Row;
            row.AddRange(Enumerable.Repeat(2, f.Rules.Slots));
            dice.Roll = .9999;
            Swing(f);
            Assert.AreEqual(f.Rules.Slots,row.Count);
            Assert.IsTrue(row.All(i=>i==2));
            Assert.IsTrue(Has(f,"blind"));
            Assert.IsFalse(f.Events.Any(e=>e.Kind=="technique" && e.Move=="+1 block"));
        }

        [Test]
        public void SandFeedsCutAndAnAssassinationPreparesTheNextTarget()
        {
            var f = Fight(5,"sand_toss","cut","assassinate");
            Apply(f,"poison");
            Use(f,1,1);
            Assert.IsTrue(Has(f,"blind") && Has(f,"expose"));
            f.Enemy.Hp = 1;
            Use(f,3,1,2,1);
            CollectionAssert.AreEqual(new[]{2,2,1},f.Row);
            Assert.IsTrue(Has(f,"marked"));
        }
    }
}
