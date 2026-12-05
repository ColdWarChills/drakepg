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
    }
}
