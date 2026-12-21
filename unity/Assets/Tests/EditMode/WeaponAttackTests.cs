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
    /// The weapon's kind on the plain Attack (Balance.WeaponAttack, Items.AttackRule; the TypeScript twin is
    /// scripts/weapon_attack_check.ts): a dagger's two strikes are each rolled, its special fires at most once per Attack, a
    /// miss on one strike still lets the other land, a staff's MP comes on a landed Attack only, the preview equals the
    /// mean of real Attacks, and a sword is unchanged.
    /// </summary>
    public class WeaponAttackTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(string cls, int chapter, string weapon = null)
        {
            var p = Player.CreateNew("Check", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (weapon != null)
            {
                var g = p.MakeGear(weapon);
                p.Data.Gear.Add(g);
                Assert.IsTrue(p.Equip(g.Uid), "equip " + weapon);
            }
            p.RestoreFull();
            return p;
        }

        static Battle Fight(Player p, string monster, uint seed)
        {
            var b = new Battle(p, Db.Monster(monster), new Mulberry32(seed));
            b.Enemy.Hp = b.Enemy.MaxHp = 1e7;
            return b;
        }

        /// <summary>The hero's own events of an Attack (the monster's reply cut off).</summary>
        static List<BattleEvent> Mine(List<BattleEvent> events)
        {
            var end = events.FindIndex(e => e.Source == "enemy");
            return (end < 0 ? events : events.Take(end).ToList()).Where(e => e.Target != "player").ToList();
        }

        static List<BattleEvent> Strikes(List<BattleEvent> events) =>
            events.Where(e => (e.Kind == "hit" || e.Kind == "miss") && e.Source == "player" && e.MoveId == "attack").ToList();

        [Test]
        public void TheRuleComesFromTheWeaponsKind()
        {
            Assert.AreEqual(2, Items.AttackRule(Db.Item("rusty_dagger")).Strikes);
            Assert.AreEqual("2 strikes", Items.AttackRule(Db.Item("coilfang")).Short);
            Assert.AreEqual("+2 MP", Items.AttackRule(Db.Item("worn_staff")).Short);
            Assert.AreEqual(2, Items.AttackRule(Db.Item("ember_wand")).Mp);
            Assert.IsNull(Items.AttackRule(Db.Item("training_sword")));
            Assert.IsNull(Items.AttackRule(Db.Item("stormcleaver")), "axe");
            Assert.IsNull(Items.AttackRule(Db.Item("thunderhead_maul")), "hammer");
            Assert.IsNull(Items.AttackRule(null), "bare hands");
        }

        [Test]
        public void ADaggerStrikesTwiceEachRolledAndAMissLetsTheOtherLand()
        {
            int both = 0, missHit = 0, hitMiss = 0, oneCrit = 0, differ = 0;
            for (uint seed = 1; seed <= 3000; seed++)
            {
                var s = Strikes(Fight(Hero("rogue", 2), "mire_toad", seed).Attack());
                Assert.AreEqual(2, s.Count, $"seed {seed}");
                if (s[0].Kind == "hit" && s[1].Kind == "hit")
                {
                    both++;
                    if (s[0].Crit != s[1].Crit) oneCrit++;
                    if (!s[0].Crit && !s[1].Crit && s[0].Damage != s[1].Damage) differ++;
                }
                else if (s[0].Kind == "miss" && s[1].Kind == "hit") missHit++;
                else if (s[0].Kind == "hit" && s[1].Kind == "miss") hitMiss++;
            }
            Assert.Greater(both, 2000);
            Assert.Greater(missHit, 20, "a miss, then the second strike lands");
            Assert.Greater(hitMiss, 20, "the first lands, the second misses");
            Assert.Greater(oneCrit, 50, "crit rolled per strike");
            Assert.Greater(differ, 500, "damage rolled per strike");
        }

        [Test]
        public void ADaggersSpecialFiresAtMostOncePerAttack()
        {
            var proc = Db.Item("cinder_fang").Proc;
            Assert.IsNotNull(proc);
            int fired = 0;
            for (uint seed = 1; seed <= 3000; seed++)
            {
                var events = Mine(Fight(Hero("rogue", 2, "cinder_fang"), "mossling", seed).Attack());
                var procs = events.Count(e => e.MoveId == "proc");
                var statuses = events.Count(e => e.Kind == "status" && e.Target == "enemy");
                Assert.LessOrEqual(procs, proc.Hits ?? 1, $"seed {seed}");
                Assert.LessOrEqual(statuses, proc.Applies?.Count ?? 0, $"seed {seed}");
                if (procs > 0) fired++;
            }
            Assert.Greater(fired, 100);
        }

        [Test]
        public void AStaffGivesMpOnALandedAttackOnly()
        {
            var mp = Db.B.WeaponAttack.RodMp;
            int given = 0, missed = 0;
            for (uint seed = 1; seed <= 1000; seed++)
            {
                var p = Hero("mage", 1);
                p.Data.Mp = 1;
                var events = Mine(Fight(p, "mossling", seed).Attack());
                var s = Strikes(events);
                Assert.AreEqual(1, s.Count, "a staff strikes once");
                var boons = events.Where(e => e.Kind == "boon").ToList();
                if (s[0].Kind == "hit")
                {
                    Assert.AreEqual(1, boons.Count, $"seed {seed}");
                    Assert.AreEqual("weaponMp", boons[0].Boon);
                    Assert.AreEqual(mp, boons[0].Mp, 1e-9);
                    Assert.AreEqual($"boon weaponMp {JsMath.Str(mp)}", boons[0].ToString());
                    Assert.AreEqual(1 + mp, p.Mp, 1e-9);
                    given++;
                }
                else
                {
                    Assert.AreEqual(0, boons.Count, $"seed {seed}: a miss gives no MP");
                    Assert.AreEqual(1, p.Mp, 1e-9);
                    missed++;
                }
            }
            Assert.Greater(given, 800);
            Assert.Greater(missed, 10);

            var full = Hero("mage", 1);
            Assert.IsFalse(Mine(Fight(full, "mossling", 3).Attack()).Any(e => e.Kind == "boon"), "full MP: no event");
            Assert.AreEqual(full.MaxMp, full.Mp, 1e-9, "never above max");

            int absorbed = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = Hero("mage", 2, "ember_wand");
                p.Data.Mp = 1;
                var events = Mine(Fight(p, "ember_salamander", seed).Attack());
                if (!Strikes(events).Any(e => e.Kind == "hit" && e.Absorbed)) continue;
                absorbed++;
                Assert.IsFalse(events.Any(e => e.Kind == "boon"), $"seed {seed}: an absorbed hit gives no MP");
            }
            Assert.Greater(absorbed, 100);

            var w = Hero("warrior", 1);
            w.Data.Mp = 1;
            Assert.IsFalse(Mine(Fight(w, "mossling", 5).Attack()).Any(e => e.Kind == "boon"), "a sword gives no MP");
        }

        [TestCase("rogue", 1, null, "mossling")]
        [TestCase("rogue", 3, null, "drift_wolf")]
        [TestCase("rogue", 3, "cinder_fang", "old_snowmaw")]
        public void ADaggersPreviewIsTheMeanOfRealAttacks(string cls, int chapter, string weapon, string monster)
        {
            Battle.HitPreview preview = null;
            double sum = 0, strikeSum = 0;
            int n = 0, strikes = 0;
            for (uint seed = 1; seed <= 4000; seed++)
            {
                var b = Fight(Hero(cls, chapter, weapon), monster, seed);
                preview ??= b.ExpectedAttackHit();
                var s = Strikes(b.Attack());
                foreach (var e in s.Where(e => e.Kind == "hit" && !e.Crit))
                {
                    strikeSum += e.Damage;
                    strikes++;
                }
                if (s.Count == 2 && s.All(e => e.Kind == "hit" && !e.Crit))
                {
                    sum += s.Sum(e => e.Damage);
                    n++;
                }
            }
            Assert.AreEqual(2, preview.Hits);
            Debug.Log($"{cls} {weapon} {monster}: preview {preview.Hits} x {preview.PerHit} = {preview.Total}, real {sum / n:0.00} ({n}), per strike {strikeSum / strikes:0.00}");
            Assert.AreEqual(preview.Total, sum / n, 1, "total against two landed strikes");
            if (!preview.Differ) Assert.AreEqual(preview.PerHit, strikeSum / strikes, 0.75, "per strike");
        }

        [Test]
        public void FirstBloodCountsADaggersOpeningAttackOnce()
        {
            (double mean, int both, int bothOpened, double preview) First(bool perk)
            {
                double sum = 0, preview = 0;
                int both = 0, opened = 0;
                for (uint seed = 1; seed <= 4000; seed++)
                {
                    var p = Hero("rogue", 3);
                    p.Data.Perks = perk ? new List<string> { "first_blood" } : new List<string>();
                    var b = Fight(p, "drift_wolf", seed);
                    if (seed == 1) preview = b.ExpectedAttackHit().Total;
                    var s = Strikes(b.Attack());
                    sum += s.Where(e => e.Kind == "hit").Sum(e => e.Damage);
                    if (s.Count == 2 && s.All(e => e.Kind == "hit"))
                    {
                        both++;
                        if (s.All(e => e.Opener)) opened++;
                    }
                }
                return (sum / 4000, both, opened, preview);
            }
            var plain = First(false);
            var withPerk = First(true);
            Assert.Greater(withPerk.both, 2000);
            Assert.AreEqual(withPerk.both, withPerk.bothOpened, "both strikes of the opening Attack carry First Blood");
            Assert.AreEqual(1.4, withPerk.mean / plain.mean, 0.03, "the whole Attack gets the perk's +40%");
            Assert.AreEqual(1.4, withPerk.preview / plain.preview, 0.06, "the preview shows it");
        }

        [Test]
        public void ASwordIsUnchangedAndADaggerWithTheRuleOffStrikesOnce()
        {
            string Logs(string cls)
            {
                var all = new List<string>();
                for (uint seed = 1; seed <= 300; seed++)
                {
                    var p = Hero(cls, 2);
                    p.Data.Mp = 0;
                    var b = new Battle(p, Db.Monster("bramble_bandit"), new Mulberry32(seed));
                    for (int t = 0; t < 30 && !b.IsOver; t++) all.AddRange(b.Attack().Select(e => e.ToString()));
                }
                return string.Join("|", all);
            }
            var w = Db.B.WeaponAttack;
            var saved = (w.Dagger.Strikes, w.RodMp);
            string sword = Logs("warrior"), dagger = Logs("rogue"), staff = Logs("mage"), swordOff, daggerOff, staffOff;
            int one;
            try
            {
                w.Dagger.Strikes = 1;
                w.RodMp = 0;
                swordOff = Logs("warrior");
                daggerOff = Logs("rogue");
                staffOff = Logs("mage");
                one = Strikes(Fight(Hero("rogue", 2), "mire_toad", 1).Attack()).Count;
            }
            finally
            {
                (w.Dagger.Strikes, w.RodMp) = saved;
            }
            Assert.AreEqual(swordOff, sword, "a sword's fights are the same with the rules on and off");
            Assert.AreNotEqual(daggerOff, dagger);
            Assert.AreNotEqual(staffOff, staff);
            Assert.AreEqual(staffOff, string.Join("|", staff.Split('|').Where(e => !e.StartsWith("boon weaponMp"))), "a staff's fights plus its MP");
            Assert.AreEqual(1, one, "strikes 1: one plain strike");
        }
    }
}
