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
    /// The battle hover's expected hit (Battle.ExpectedSkillHit) against real seeded hits: the mean of the landed,
    /// non-crit hits must match it (it runs the same landing math as Strike, at the average roll).
    /// </summary>
    public class ExpectedHitTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(string cls, int chapter, string weapon = null)
        {
            var p = Player.CreateNew("Expect", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (weapon != null)
            {
                var g = p.MakeGear(weapon);
                p.Data.Gear.Add(g);
                Assert.IsTrue(p.Equip(g.Uid), "equip " + weapon);
            }
            return p;
        }

        /// <summary>
        /// Over many seeds: a fresh fight (monster HP raised so nothing dies), optionally a first move, then the skill.
        /// Returns the mean real hit, the mean expected hit (read just before each use), and how many hits counted.
        /// </summary>
        static (double real, double expected, int n, Battle last) Sample(Func<Player> hero, string monsterId, string skillId, string first = null, int seeds = 1500)
        {
            double real = 0, expected = 0;
            int n = 0;
            Battle last = null;
            var skill = Db.Skill(skillId);
            for (uint seed = 1; seed <= seeds; seed++)
            {
                var p = hero();
                p.Data.Loadout = new List<string> { skillId };
                if (first != null) p.Data.Loadout.Add(first);
                var b = new Battle(p, Db.Monster(monsterId), new Mulberry32(seed));
                b.Enemy.MaxHp = b.Enemy.Hp = 1e7;
                p.Data.Hp = p.MaxHp;
                if (first != null)
                {
                    p.Data.Mp = p.MaxMp;
                    b.UseSkill(first);
                    if (b.IsOver) continue;
                }
                p.Data.Mp = p.MaxMp;
                var exp = b.ExpectedSkillHit(skill);
                Assert.IsNotNull(exp);
                foreach (var e in b.UseSkill(skillId))
                {
                    if (e.Kind != "hit" || e.Source != "player" || e.MoveId != skillId || e.Crit) continue;
                    Assert.AreEqual(exp.Absorbed, e.Absorbed, "absorbed");
                    real += e.Damage;
                    expected += exp.PerHit;
                    n++;
                }
                last = b;
            }
            return (real / Math.Max(1, n), expected / Math.Max(1, n), n, last);
        }

        static void Check((double real, double expected, int n, Battle last) r, string what)
        {
            Debug.Log($"{what}: real {r.real:0.00} expected {r.expected:0.00} over {r.n} hits");
            Assert.Greater(r.n, 300, what + ": too few hits");
            Assert.AreEqual(r.expected, r.real, 0.75, what);
        }

        [Test]
        public void StaffBoltWithEmberWandOnAFireWeakMonster()
        {
            Func<Player> hero = () => Hero("mage", 2, "ember_wand");
            var r = Sample(hero, "mossling", "ember_bolt");
            Assert.AreEqual("fire", r.last.ExpectedSkillHit(Db.Skill("ember_bolt")).Element);
            Assert.AreEqual("weak", r.last.ExpectedSkillHit(Db.Skill("ember_bolt")).Effect);
            Check(r, "Staff Bolt, Ember Wand, mossling");
        }

        [Test]
        public void MatchedFireBoltOnAResistantMonster() =>
            Check(Sample(() => Hero("mage", 2, "ember_wand"), "mire_toad", "fire_bolt"), "Fire Bolt matched, mire toad (resists Fire)");

        [Test]
        public void StaffBoltOnAnImmuneMonsterIsZero()
        {
            var r = Sample(() => Hero("mage", 2, "ember_wand"), "ash_imp", "ember_bolt");
            Check(r, "Staff Bolt, ash imp (immune to Fire)");
            Assert.AreEqual(0, r.expected);
        }

        [Test]
        public void BluntOnABluntWeakBoss() =>
            Check(Sample(() => Hero("warrior", 2), "millstone_crab", "heavy_strike"), "Heavy Strike, millstone crab (weak to Blunt)");

        [Test]
        public void AfterWarCryWithTheMonstersTurnInBetween() =>
            Check(Sample(() => Hero("warrior", 3), "thornback_boar", "skull_splitter", "war_cry"), "Skull Splitter after War Cry");

        [Test]
        public void EachHitOfAMultiHitSkill()
        {
            var r = Sample(() => Hero("rogue", 3), "drift_wolf", "thousand_cuts");
            Check(r, "Thousand Cuts, each hit");
            Assert.AreEqual(8, r.last.ExpectedSkillHit(Db.Skill("thousand_cuts")).Hits);
        }

        /// <summary>
        /// Thousand Cuts (8 hits) with a Fire dagger on Old Snowmaw, whose Frost Shell breaks after 3 Fire hits: the hits
        /// after the break land unshielded. Compared against fights where all 8 hits landed with no crit (a miss doesn't
        /// count the shell down and a crit is bigger, so those fights are left out); the mean real sum must match Total.
        /// </summary>
        [Test]
        public void MultiHitThroughABreakingShell()
        {
            const string skillId = "thousand_cuts";
            double real = 0, expected = 0;
            int n = 0;
            Battle.HitPreview exp = null;
            for (uint seed = 1; seed <= 3000; seed++)
            {
                var p = Hero("rogue", 3, "cinder_fang");
                p.Data.Loadout = new List<string> { skillId };
                var b = new Battle(p, Db.Monster("old_snowmaw"), new Mulberry32(seed));
                b.Enemy.MaxHp = b.Enemy.Hp = 1e7;
                p.Data.Mp = p.MaxMp;
                Assert.Less(b.Shell, 8);
                Assert.Greater(b.Shell, 0);
                exp = b.ExpectedSkillHit(Db.Skill(skillId));
                var hits = b.UseSkill(skillId).Where(e => e.Source == "player" && e.MoveId == skillId && (e.Kind == "hit" || e.Kind == "miss")).ToList();
                if (hits.Count != 8 || hits.Any(e => e.Kind != "hit" || e.Crit)) continue;
                real += hits.Sum(e => e.Damage);
                expected += exp.Total;
                n++;
            }
            Debug.Log($"Thousand Cuts through Frost Shell: real {real / n:0.00} expected {expected / n:0.00} over {n} fights (first hit {exp.PerHit}, differ {exp.Differ})");
            Assert.IsTrue(exp.Differ, "the hits after the break should differ");
            Assert.Greater(exp.Total, exp.PerHit * exp.Hits, "unshielded hits after the break should raise the total");
            Assert.Greater(n, 200, "too few clean fights");
            Assert.AreEqual(expected / n, real / n, 2.0);
        }

        [Test]
        public void AbsorbedIsSaid()
        {
            var b = new Battle(Hero("mage", 2, "ember_wand"), Db.Monster("ember_salamander"), new Mulberry32(1));
            Assert.IsTrue(b.ExpectedSkillHit(Db.Skill("ember_bolt")).Absorbed);
            Assert.AreEqual(0, b.ExpectedSkillHit(Db.Skill("ember_bolt")).Total);
        }

        [Test]
        public void NoPreviewForNonDamageSkills()
        {
            var b = new Battle(Hero("mage", 2), Db.Monster("mossling"), new Mulberry32(1));
            Assert.IsNull(b.ExpectedSkillHit(Db.Skill("mend")));
        }

        [Test]
        public void HealAmountIsWhatMendHeals()
        {
            var p = Hero("mage", 2);
            p.Data.Loadout = new List<string> { "mend" };
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(3));
            p.Data.Hp = 1;
            var amount = b.HealAmount(Db.Skill("mend"));
            var heal = b.UseSkill("mend").First(e => e.Kind == "heal");
            Assert.AreEqual(Math.Min(amount, p.MaxHp - 1), heal.Hp);
        }
    }
}
