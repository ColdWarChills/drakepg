using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Status payoffs (SkillDef.Payoff): a damage skill hits harder while the enemy carries a named status. Each test
    /// puts the status on the monster before the first turn (a tower start, Self on the monster), and the control fight
    /// gets a harmless status the same way, so both fights draw the same rolls and their hits line up one by one.
    /// </summary>
    public class PayoffTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        /// <summary>Chill only lowers the monster's own hit chance: nothing about the hero's hits on it changes.</summary>
        const string Harmless = "chill";

        static readonly Dictionary<string, (string status, double bonus)> Expected = new Dictionary<string, (string status, double bonus)>
        {
            // Skills every hero gets by level: +50%. Skills from a book: double.
            ["skull_splitter"] = ("expose", 0.5),
            ["bloodlust"] = ("expose", 1),
            ["titans_wrath"] = ("weaken", 1),
            ["spark_chain"] = ("chill", 0.5),
            ["meteor"] = ("chill", 1),
            ["sunburst"] = ("shadow_rot", 1),
            ["twin_cut"] = ("poison", 0.5),
            ["fan_of_knives"] = ("bleed", 1),
            ["assassinate"] = ("expose", 0.5),
        };

        /// <summary>A fight with `status` on the monster from the start; its HP raised so nothing dies, full HP and MP.</summary>
        static Battle Fight(string cls, int chapter, string monsterId, string status, uint seed, string skillId)
        {
            var p = Player.CreateNew("Payoff", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (!p.KnowsSkill(skillId)) p.Data.Learned.Add(skillId);
            p.Data.Loadout = new List<string> { skillId };
            var m = Db.Monster(monsterId).Clone();
            m.Tower = new TowerFight { Starts = new List<Apply> { new Apply { Status = status, Turns = 5, Self = true } } };
            var b = new Battle(p, m, new Mulberry32(seed));
            Assert.IsTrue(b.Statuses("enemy").Any(s => s.Def.Id == status), $"{monsterId} should carry {status}");
            b.Enemy.MaxHp = b.Enemy.Hp = 1e7;
            p.Data.Hp = p.MaxHp;
            p.Data.Mp = p.MaxMp;
            return b;
        }

        static List<BattleEvent> Hits(List<BattleEvent> events, string skillId) =>
            events.Where(e => e.Source == "player" && e.MoveId == skillId && (e.Kind == "hit" || e.Kind == "miss")).ToList();

        [Test]
        public void ExactlyTheNineSkillsCarryAPayoff()
        {
            var withPayoff = Db.Data.Skills.Where(s => s.Payoff != null).ToList();
            CollectionAssert.AreEquivalent(Expected.Keys, withPayoff.Select(s => s.Id));
            foreach (var s in withPayoff)
            {
                Assert.AreEqual("damage", s.Kind, s.Id);
                Assert.AreEqual(Expected[s.Id].status, s.Payoff.Status, s.Id);
                Assert.AreEqual(Expected[s.Id].bonus, s.Payoff.Bonus, 1e-9, s.Id);
                Assert.IsNotNull(Db.Status(s.Payoff.Status), s.Id + ": status " + s.Payoff.Status);
            }
        }

        [Test]
        public void TwinCutOnAPoisonedMonsterHitsHarderByItsBonus()
        {
            var x = 1 + Db.Skill("twin_cut").Payoff.Bonus;
            double withPoison = 0, without = 0;
            int n = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                var poisoned = Fight("rogue", 2, "mossling", "poison", seed, "twin_cut");
                var plain = Fight("rogue", 2, "mossling", Harmless, seed, "twin_cut");
                Assert.IsNotNull(poisoned.SkillPayoff(Db.Skill("twin_cut")));
                Assert.IsNull(plain.SkillPayoff(Db.Skill("twin_cut")));
                var a = Hits(poisoned.UseSkill("twin_cut"), "twin_cut");
                var b = Hits(plain.UseSkill("twin_cut"), "twin_cut");
                Assert.AreEqual(b.Count, a.Count, $"seed {seed}: hit count");
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Kind, a[i].Kind, $"seed {seed} hit {i}: same rolls");
                    if (a[i].Kind != "hit") continue;
                    Assert.AreEqual(b[i].Crit, a[i].Crit, $"seed {seed} hit {i}: crit");
                    Assert.AreEqual("poison", a[i].Payoff, $"seed {seed} hit {i}");
                    Assert.IsNull(b[i].Payoff, $"seed {seed} hit {i}");
                    // Rounded once each: within about a point of the bonus.
                    Assert.AreEqual(b[i].Damage * x, a[i].Damage, 1.5, $"seed {seed} hit {i}: {a[i].Damage} vs {b[i].Damage}");
                    withPoison += a[i].Damage;
                    without += b[i].Damage;
                    n++;
                }
            }
            Debug.Log($"Twin Cut: poisoned {withPoison / n:0.00}, plain {without / n:0.00} per hit over {n} hits ({withPoison / without:0.000}x)");
            Assert.Greater(n, 300, "too few hits");
            // Each hit is rounded on its own, so over a few discrete damage values the mean ratio drifts a little.
            Assert.AreEqual(x, withPoison / without, 0.06);
        }

        [Test]
        public void ExpectedSkillHitRisesByTheBonus()
        {
            var skill = Db.Skill("twin_cut");
            var x = 1 + skill.Payoff.Bonus;
            var poisoned = Fight("rogue", 2, "mossling", "poison", 1, "twin_cut").ExpectedSkillHit(skill);
            var plain = Fight("rogue", 2, "mossling", Harmless, 1, "twin_cut").ExpectedSkillHit(skill);
            Debug.Log($"Twin Cut preview: poisoned {poisoned.PerHit} x{poisoned.Hits}, plain {plain.PerHit} x{plain.Hits}");
            Assert.Greater(poisoned.PerHit, plain.PerHit);
            // Each side rounded once (Total: two hits each): within about a point per hit.
            Assert.AreEqual(plain.PerHit * x, poisoned.PerHit, 1.25);
            Assert.AreEqual(plain.Total * x, poisoned.Total, 2.5);
            Assert.AreEqual(plain.Effect, poisoned.Effect, "the payoff doesn't change Weak/Resisted");

            // Skull Splitter: a single boosted hit on an Exposed monster; Expose's -25 resists don't touch its neutral hit.
            var ss = Db.Skill("skull_splitter");
            var xs = 1 + ss.Payoff.Bonus;
            var exposed = Fight("warrior", 2, "mossling", "expose", 1, "skull_splitter").ExpectedSkillHit(ss);
            var bare = Fight("warrior", 2, "mossling", Harmless, 1, "skull_splitter").ExpectedSkillHit(ss);
            if (exposed.Element == null) Assert.AreEqual(bare.PerHit * xs, exposed.PerHit, 1.25);
            else Assert.Greater(exposed.PerHit, bare.PerHit * xs - 1);
        }

        /// <summary>Meteor (Fire) on a chilled monster that is immune to Fire or absorbs it: no bonus, no "COMBO!".</summary>
        [TestCase("ash_imp")]
        [TestCase("ember_salamander")]
        public void NoPayoffOnAnImmuneOrAbsorbingMonster(string monsterId)
        {
            var skill = Db.Skill("meteor");
            for (uint seed = 1; seed <= 40; seed++)
            {
                var burning = Fight("mage", 3, monsterId, "chill", seed, "meteor");
                var plain = Fight("mage", 3, monsterId, "blind", seed, "meteor");
                Assert.IsNotNull(burning.SkillPayoff(skill), "the status is there (SkillPayoff doesn't look at the element)");
                var eb = burning.ExpectedSkillHit(skill);
                var ep = plain.ExpectedSkillHit(skill);
                Assert.AreEqual(ep.PerHit, eb.PerHit, "preview unchanged");
                Assert.AreEqual(ep.Absorbed, eb.Absorbed);
                var a = Hits(burning.UseSkill("meteor"), "meteor");
                var b = Hits(plain.UseSkill("meteor"), "meteor");
                Assert.AreEqual(b.Count, a.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.IsNull(a[i].Payoff, $"{monsterId} seed {seed}: no payoff");
                    Assert.AreEqual(b[i].Damage, a[i].Damage, $"{monsterId} seed {seed}: same damage (or heal)");
                }
            }
        }

        // --- Status rings (ItemDef.Payoff): every hero hit is bigger by the worn rings' percent while the status is on. ---

        static readonly Dictionary<string, (string status, double bonus)> Rings = new Dictionary<string, (string status, double bonus)>
        {
            ["cinder_ring"] = ("burn", 0.4),
            ["viper_ring"] = ("poison", 0.25),
            ["hunters_signet"] = ("expose", 0.25),
            ["shiver_ring"] = ("chill", 0.4),
        };

        /// <summary>
        /// A fight with `status` on the monster from the start and these rings: `worn` in ring1/ring2 (at `power`), `bag`
        /// in the bag, `spare` in the spare slot. A ring has no other line, so fights that differ only in where a ring is
        /// draw the same rolls.
        /// </summary>
        static Battle RingFight(string cls, int chapter, string monsterId, string status, uint seed, string skillId,
            string[] worn = null, string[] bag = null, string spare = null, double power = 0)
        {
            var b = Fight(cls, chapter, monsterId, status, seed, skillId);
            var p = b.Player;
            Gear Make(string id) => p.MakeGear(id, new GearTraits { Rolls = new Dictionary<string, double> { ["power"] = power } });
            var slots = new[] { "ring1", "ring2" };
            for (int i = 0; i < (worn?.Length ?? 0); i++)
            {
                var g = Make(worn[i]);
                p.Data.Gear.Add(g);
                Assert.IsTrue(p.Equip(g.Uid, slots[i]));
            }
            foreach (var id in bag ?? new string[0]) p.Data.Gear.Add(Make(id));
            // Straight into the spare slot (Equip moves a ring to a ring slot).
            if (spare != null) p.Data.Equipment["spare"] = Make(spare);
            p.Data.Hp = p.MaxHp;
            return b;
        }

        static List<BattleEvent> AttackHits(List<BattleEvent> events) =>
            events.Where(e => e.Source == "player" && e.MoveId == "attack" && (e.Kind == "hit" || e.Kind == "miss")).ToList();

        /// <summary>Each landed hit of `a` against the same hit of `b`: same rolls, `a` within a point of `b` x `x`. Returns (sum a, sum b, hits).</summary>
        static (double a, double b, int n) Pair(List<BattleEvent> a, List<BattleEvent> b, double x, string where)
        {
            Assert.AreEqual(b.Count, a.Count, $"{where}: hit count");
            double sa = 0, sb = 0;
            int n = 0;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(b[i].Kind, a[i].Kind, $"{where} hit {i}: same rolls");
                if (a[i].Kind != "hit") continue;
                Assert.AreEqual(b[i].Crit, a[i].Crit, $"{where} hit {i}: crit");
                Assert.AreEqual(b[i].Damage * x, a[i].Damage, 1.5, $"{where} hit {i}: {a[i].Damage} vs {b[i].Damage} x{x}");
                sa += a[i].Damage;
                sb += b[i].Damage;
                n++;
            }
            return (sa, sb, n);
        }

        [Test]
        public void TheFourStatusRings()
        {
            var withPayoff = Db.Data.Items.Where(i => i.Payoff != null).ToList();
            CollectionAssert.AreEquivalent(Rings.Keys, withPayoff.Select(i => i.Id));
            foreach (var r in withPayoff)
            {
                Assert.AreEqual("accessory", r.Type, r.Id);
                Assert.AreEqual("ring", r.Slot, r.Id);
                Assert.AreEqual(2, r.Tier, r.Id);
                Assert.IsTrue(r.Stats == null || r.Stats.Count == 0, r.Id + ": no stats");
                Assert.AreEqual(Rings[r.Id].status, r.Payoff.Status, r.Id);
                Assert.AreEqual(Rings[r.Id].bonus, r.Payoff.Bonus, 1e-9, r.Id);
                Assert.IsNotNull(Db.Status(r.Payoff.Status), r.Id);
            }
        }

        /// <summary>Each ring worn, its status on the monster: every Attack hit is bigger by its percent; the preview too.</summary>
        [TestCase("cinder_ring", "warrior")]
        [TestCase("viper_ring", "rogue")]
        [TestCase("hunters_signet", "warrior")]
        [TestCase("shiver_ring", "mage")]
        public void AWornRingRaisesEveryHitByItsPercent(string ringId, string cls)
        {
            var status = Rings[ringId].status;
            var x = 1 + Rings[ringId].bonus;
            double sa = 0, sb = 0;
            int n = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var worn = RingFight(cls, 2, "mossling", status, seed, "twin_cut", worn: new[] { ringId });
                var bag = RingFight(cls, 2, "mossling", status, seed, "twin_cut", bag: new[] { ringId });
                Assert.AreEqual(Rings[ringId].bonus, worn.Player.GearPayoff(status), 1e-9);
                Assert.AreEqual(Rings[ringId].bonus, worn.GearPayoffNow(), 1e-9);
                Assert.AreEqual(0, bag.GearPayoffNow());
                var (a, b, k) = Pair(AttackHits(worn.Attack()), AttackHits(bag.Attack()), x, $"{ringId} seed {seed}");
                foreach (var e in worn.Attack().Where(e => e.Kind == "hit")) Assert.IsNull(e.Payoff, "a ring's hit is no skill COMBO");
                sa += a;
                sb += b;
                n += k;
            }
            Debug.Log($"{ringId}: worn {sa / n:0.00}, in the bag {sb / n:0.00} per Attack hit over {n} hits ({sa / sb:0.000}x)");
            Assert.Greater(n, 120, "too few hits");
            Assert.AreEqual(x, sa / sb, 0.02);
            // The skill buttons' estimate counts it too.
            var skill = Db.Skill(cls == "mage" ? "fire_bolt" : cls == "rogue" ? "fire_knives" : "fire_strike");
            var pw = RingFight(cls, 2, "mossling", status, 1, skill.Id, worn: new[] { ringId }).ExpectedSkillHit(skill);
            var pb = RingFight(cls, 2, "mossling", status, 1, skill.Id, bag: new[] { ringId }).ExpectedSkillHit(skill);
            Assert.AreEqual(pb.PerHit * x, pw.PerHit, 1.25, $"preview {pw.PerHit} vs {pb.PerHit}");
        }

        /// <summary>In the bag or the spare slot a ring does nothing: the very same hits.</summary>
        [Test]
        public void ARingInTheBagOrTheSpareSlotDoesNothing()
        {
            for (uint seed = 1; seed <= 60; seed++)
            {
                var bare = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike");
                var bag = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", bag: new[] { "cinder_ring", "cinder_ring" });
                var spare = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", spare: "cinder_ring");
                Assert.AreEqual(0, bag.Player.GearPayoff("burn"));
                Assert.AreEqual(0, spare.Player.GearPayoff("burn"));
                Assert.AreEqual(0, spare.GearPayoffNow());
                var a = AttackHits(bare.Attack());
                foreach (var other in new[] { AttackHits(bag.Attack()), AttackHits(spare.Attack()) })
                {
                    Assert.AreEqual(a.Count, other.Count);
                    for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Damage, other[i].Damage, $"seed {seed} hit {i}");
                }
            }
        }

        /// <summary>Power 100 raises the ring's number like every ring number (Items.AccessoryValue), and the hits follow it.</summary>
        [Test]
        public void PowerRaisesTheRingsPercent()
        {
            var probe = new GearTraits { Rolls = new Dictionary<string, double> { ["power"] = 100 } };
            var basePct = Db.Item("cinder_ring").Payoff.Bonus * 100;
            var pct = Items.AccessoryValue(basePct, probe);
            Assert.Greater(pct, basePct, "Power 100 gives a bigger number");
            var x = 1 + pct / 100;
            double sa = 0, sb = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var worn = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", worn: new[] { "cinder_ring" }, power: 100);
                var bag = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", bag: new[] { "cinder_ring" }, power: 100);
                Assert.AreEqual(pct / 100, worn.Player.GearPayoff("burn"), 1e-9);
                var (a, b, _) = Pair(AttackHits(worn.Attack()), AttackHits(bag.Attack()), x, $"seed {seed}");
                sa += a;
                sb += b;
            }
            Debug.Log($"Cinder Ring at Power 100: +{pct}% ({sa / sb:0.000}x)");
            Assert.AreEqual(x, sa / sb, 0.02);
        }

        /// <summary>Two of one ring add up (+25% and +25% = +50%).</summary>
        [Test]
        public void TwoRingsAdd()
        {
            var two = 2 * Db.Item("hunters_signet").Payoff.Bonus;
            double sa = 0, sb = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var worn = RingFight("warrior", 2, "mossling", "expose", seed, "sunder", worn: new[] { "hunters_signet", "hunters_signet" });
                var bag = RingFight("warrior", 2, "mossling", "expose", seed, "sunder", bag: new[] { "hunters_signet", "hunters_signet" });
                Assert.AreEqual(two, worn.GearPayoffNow(), 1e-9);
                var (a, b, _) = Pair(AttackHits(worn.Attack()), AttackHits(bag.Attack()), 1 + two, $"seed {seed}");
                sa += a;
                sb += b;
            }
            Assert.AreEqual(1 + two, sa / sb, 0.02);
        }

        /// <summary>A skill's payoff and a ring on the same hit add: Twin Cut on Poison with a Viper Ring is 1 + 0.5 + 0.25, not 1.5 x 1.25.</summary>
        [Test]
        public void ARingAndASkillPayoffAdd()
        {
            var skill = Db.Skill("twin_cut");
            var ring = Db.Item("viper_ring").Payoff.Bonus;
            var added = 1 + skill.Payoff.Bonus + ring;
            var multiplied = (1 + skill.Payoff.Bonus) * (1 + ring);
            double sa = 0, sb = 0;
            int n = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                // Chapter 3: bigger hits, so each hit's rounding counts for less.
                var both = RingFight("rogue", 3, "mossling", "poison", seed, "twin_cut", worn: new[] { "viper_ring" });
                var plain = RingFight("rogue", 3, "mossling", Harmless, seed, "twin_cut", worn: new[] { "viper_ring" });
                Assert.AreEqual(0, plain.GearPayoffNow(), "the ring pays on Poison only");
                var a = Hits(both.UseSkill("twin_cut"), "twin_cut");
                var b = Hits(plain.UseSkill("twin_cut"), "twin_cut");
                foreach (var e in a.Where(e => e.Kind == "hit")) Assert.AreEqual("poison", e.Payoff, "the skill's COMBO is still marked");
                var (x, y, k) = Pair(a, b, added, $"seed {seed}");
                sa += x;
                sb += y;
                n += k;
            }
            var ratio = sa / sb;
            Debug.Log($"Twin Cut + Viper Ring on Poison: {ratio:0.0000}x over {n} hits (added {added}, multiplied {multiplied:0.000})");
            Assert.AreEqual(added, ratio, 0.015);
            Assert.Less(Math.Abs(ratio - added), Math.Abs(ratio - multiplied), "added, not multiplied");
            // The preview adds them the same way.
            var pw = RingFight("rogue", 3, "mossling", "poison", 1, "twin_cut", worn: new[] { "viper_ring" }).ExpectedSkillHit(skill);
            var pb = RingFight("rogue", 3, "mossling", Harmless, 1, "twin_cut", worn: new[] { "viper_ring" }).ExpectedSkillHit(skill);
            Assert.AreEqual(pb.PerHit * added, pw.PerHit, 1.25, $"preview {pw.PerHit} vs {pb.PerHit}");
        }

        /// <summary>Meteor (Fire) on a burning monster immune to Fire or absorbing it, Cinder Ring worn: no bonus either way.</summary>
        [TestCase("ash_imp")]
        [TestCase("ember_salamander")]
        public void NoRingBonusOnAnImmuneOrAbsorbedHit(string monsterId)
        {
            var skill = Db.Skill("meteor");
            for (uint seed = 1; seed <= 40; seed++)
            {
                var worn = RingFight("mage", 3, monsterId, "burn", seed, "meteor", worn: new[] { "cinder_ring", "cinder_ring" });
                var bag = RingFight("mage", 3, monsterId, "burn", seed, "meteor", bag: new[] { "cinder_ring", "cinder_ring" });
                Assert.Greater(worn.GearPayoffNow(), 0);
                Assert.AreEqual(bag.ExpectedSkillHit(skill).PerHit, worn.ExpectedSkillHit(skill).PerHit, "preview unchanged");
                var a = Hits(worn.UseSkill("meteor"), "meteor");
                var b = Hits(bag.UseSkill("meteor"), "meteor");
                Assert.AreEqual(b.Count, a.Count);
                for (int i = 0; i < a.Count; i++) Assert.AreEqual(b[i].Damage, a[i].Damage, $"{monsterId} seed {seed}: same damage (or heal)");
            }
        }

        /// <summary>The monster's hits on the hero never get the ring's bonus (the hero Defends, so only the monster hits).</summary>
        [Test]
        public void NoRingBonusOnTheMonstersHits()
        {
            int n = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                var worn = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", worn: new[] { "cinder_ring", "cinder_ring" });
                var bag = RingFight("warrior", 2, "mossling", "burn", seed, "fire_strike", bag: new[] { "cinder_ring", "cinder_ring" });
                for (int turn = 0; turn < 2; turn++)
                {
                    var a = worn.Defend().Where(e => e.Source == "enemy" && e.Kind == "hit").ToList();
                    var b = bag.Defend().Where(e => e.Source == "enemy" && e.Kind == "hit").ToList();
                    Assert.AreEqual(b.Count, a.Count);
                    for (int i = 0; i < a.Count; i++) Assert.AreEqual(b[i].Damage, a[i].Damage, $"seed {seed}: the monster's hit");
                    n += a.Count;
                }
            }
            Assert.Greater(n, 20, "too few monster hits");
        }
    }
}
