using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Level-up perks (PerkDef, BoonDef, Perks.cs): each boon kind does what it says, never for the monster, and the pick,
    /// swap, save and text rules. A perk's size is never written here: every number is read from Db.Perk(id).Boon, so
    /// tuning the sizes in src/data/perks.ts breaks nothing. A fight with a perk and the same fight without it draw the
    /// same dice (a perk adds no roll), so their hits line up one by one; a fresh battle per seed keeps that true.
    /// </summary>
    public class PerkTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        // --- Helpers ---

        /// <summary>A hero of `cls` at the start of `chapter`, carrying exactly `skills` (learned if need be) and holding `perks` (as picked), at full HP and MP.</summary>
        static Player Hero(string cls, int chapter, string[] skills, params string[] perks)
        {
            var p = Player.CreateNew("Perk", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            foreach (var id in skills) if (!p.KnowsSkill(id)) p.Data.Learned.Add(id);
            if (skills.Length > 0) p.Data.Loadout = skills.ToList();
            p.Data.Perks = perks.ToList();
            p.RestoreFull();
            return p;
        }

        static readonly string[] None = new string[0];

        /// <summary>A fight with a monster that cannot die (its HP raised) and, if asked, `status` on it from the start (put on by the monster, so no perk touches it).</summary>
        static Battle Fight(Player p, string monsterId, uint seed, string status = null)
        {
            var m = Db.Monster(monsterId).Clone();
            if (status != null) m.Tower = new TowerFight { Starts = new List<Apply> { new Apply { Status = status, Turns = 5, Self = true } } };
            var b = new Battle(p, m, new Mulberry32(seed));
            if (status != null) Assert.IsTrue(b.Statuses("enemy").Any(s => s.Def.Id == status), $"{monsterId} should carry {status}");
            b.Enemy.MaxHp = b.Enemy.Hp = 1e7;
            return b;
        }

        /// <summary>Chill only lowers the monster's own hit chance: nothing about the hero's hits on it changes.</summary>
        const string Harmless = "chill";

        static List<BattleEvent> HeroHits(IEnumerable<BattleEvent> events) =>
            events.Where(e => e.Source == "player" && (e.Kind == "hit" || e.Kind == "miss")).ToList();

        /// <summary>A hero hit that deals damage: not a miss, not immune, not absorbed.</summary>
        static bool Landed(BattleEvent e) => e.Kind == "hit" && !e.Absorbed && e.Effect != "immune";

        static BoonDef Boon(string perkId) => Db.Perk(perkId).Boon;

        static ActiveStatus EnemyStatus(Battle b, string id) => b.Statuses("enemy").FirstOrDefault(s => s.Def.Id == id);

        static string Pct(double x) => JsMath.Str(JsMath.Round(x * 100));

        // --- When the room asks (RoomScreen.PerkAskDue) ---

        /// <summary>
        /// The room opens the picker by itself once per perk level reached: a closed picker (nothing picked) isn't asked
        /// again on the next room or after a fight at the same perk level, nor at a higher level that reaches no new perk
        /// level; a new perk level asks again (the old pick still owed or not); nothing owed never asks.
        /// </summary>
        [Test]
        public void ThePickerOpensOncePerPerkLevel()
        {
            foreach (var cls in Db.Data.Classes)
            {
                var p = Player.CreateNew("Ask", cls.Id);
                var levels = cls.Perks.Select(pair => pair.Level).OrderBy(l => l).ToList();
                Assert.GreaterOrEqual(levels.Count, 2, cls.Id);
                Assert.IsFalse(RoomScreen.PerkAskDue(p, 0), $"{cls.Id}: nothing owed at level 1");
                while (p.Level < levels[0]) p.AddXp(Player.XpToNext(p.Level));
                Assert.AreEqual(levels[0], RoomScreen.PerkLevelReached(p));
                Assert.IsTrue(RoomScreen.PerkAskDue(p, 0), $"{cls.Id}: the first perk level asks");
                // Closed without a pick: the room remembers it asked at this perk level.
                var askedAt = RoomScreen.PerkLevelReached(p);
                Assert.IsFalse(RoomScreen.PerkAskDue(p, askedAt), $"{cls.Id}: not again at the same perk level");
                if (levels[1] - levels[0] > 1)
                {
                    p.AddXp(Player.XpToNext(p.Level));
                    Assert.IsFalse(RoomScreen.PerkAskDue(p, askedAt), $"{cls.Id}: a level with no new perk level doesn't ask");
                }
                while (p.Level < levels[1]) p.AddXp(Player.XpToNext(p.Level));
                Assert.IsTrue(RoomScreen.PerkAskDue(p, askedAt), $"{cls.Id}: a new perk level asks again");
                // Everything picked: nothing to ask, whatever was asked before.
                Assert.IsTrue(Perks.Pick(p, Perks.Pending(p).Options[0]));
                Assert.IsTrue(Perks.Pick(p, Perks.Pending(p).Options[0]));
                Assert.IsNull(Perks.Pending(p));
                Assert.IsFalse(RoomScreen.PerkAskDue(p, 0), $"{cls.Id}: nothing owed");
            }
        }

        // --- The data ---

        [Test]
        public void EveryClassPairNamesTwoKnownPerksAndNoPerkRepeats()
        {
            Assert.Greater(Db.Perks().Count, 0);
            foreach (var cls in Db.Data.Classes)
            {
                Assert.Greater(cls.Perks.Count, 0, cls.Id);
                var seen = new HashSet<string>();
                var levels = new HashSet<int>();
                foreach (var pair in cls.Perks)
                {
                    Assert.IsTrue(levels.Add(pair.Level), $"{cls.Id}: two pairs at level {pair.Level}");
                    Assert.AreEqual(2, pair.Options.Count, $"{cls.Id} level {pair.Level}");
                    foreach (var id in pair.Options)
                    {
                        Assert.IsTrue(Db.HasPerk(id), id);
                        Assert.IsTrue(seen.Add(id), $"{cls.Id}: {id} is in more than one pair");
                    }
                }
            }
        }

        [Test]
        public void EveryBoonKindIsCarriedByAPerkAndNamesAKnownStatus()
        {
            var kinds = new[] { "payoff", "applyChance", "statusTurns", "dot", "crit", "comboMp", "opener", "heal", "hpPct" };
            CollectionAssert.IsSubsetOf(kinds, Db.Perks().Select(p => p.Boon.Kind).Distinct().ToList());
            foreach (var perk in Db.Perks())
            {
                CollectionAssert.Contains(kinds, perk.Boon.Kind, perk.Id);
                if (perk.Boon.Kind == "payoff" || perk.Boon.Kind == "applyChance" || perk.Boon.Kind == "statusTurns") Assert.IsNotNull(Db.Status(perk.Boon.Status), perk.Id);
            }
        }

        [Test]
        public void AnUnknownPerkIdThrows()
        {
            Assert.Throws<Exception>(() => Db.Perk("no_such_perk"));
            Assert.IsFalse(Db.HasPerk("no_such_perk"));
            Assert.IsFalse(Db.HasPerk(null));
        }

        [Test]
        public void ANewHeroHasNoPerksAndNoPrizes()
        {
            var p = Player.CreateNew("Fresh", "mage");
            Assert.IsNotNull(p.Data.Perks);
            Assert.IsNotNull(p.Data.Prizes);
            Assert.AreEqual(0, p.Data.Perks.Count);
            Assert.AreEqual(0, p.Data.Prizes.Count);
            Assert.AreEqual(0, p.Opener);
            Assert.AreEqual(0, p.HealBonus);
            Assert.AreEqual(0, p.DotBonus);
            Assert.AreEqual(0, p.ComboMp);
            Assert.AreEqual(0, p.PerkPayoff("poison"));
            Assert.AreEqual(0, p.ApplyBonus("chill"));
            Assert.AreEqual(0, p.TurnsBonus("expose"));
        }

        /// <summary>The Player readers: each perk's number comes out at the readers that name it, and nowhere else.</summary>
        [Test]
        public void EachPerkIsReadByItsOwnPlayerReaderOnly()
        {
            var plain = Hero("warrior", 3, None);
            foreach (var perk in Db.Perks())
            {
                var p = Hero("warrior", 3, None, perk.Id);
                var b = perk.Boon;
                Assert.AreEqual(b.Kind == "payoff" ? b.Bonus : 0, p.PerkPayoff(b.Status ?? "poison"), 1e-12, perk.Id);
                if (b.Kind == "payoff") Assert.AreEqual(0, p.PerkPayoff(b.Status == "poison" ? "expose" : "poison"), perk.Id + ": other status");
                Assert.AreEqual(b.Kind == "applyChance" ? b.Add : 0, p.ApplyBonus(b.Status ?? "chill"), 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "statusTurns" ? b.Add : 0, p.TurnsBonus(b.Status ?? "chill"), 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "dot" ? b.Bonus : 0, p.DotBonus, 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "crit" ? b.Add : 0, p.CritBonus - plain.CritBonus, 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "comboMp" ? b.Mp : 0, p.ComboMp, 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "opener" ? b.Bonus : 0, p.Opener, 1e-12, perk.Id);
                Assert.AreEqual(b.Kind == "heal" ? b.Bonus : 0, p.HealBonus, 1e-12, perk.Id);
                if (b.Kind != "hpPct") Assert.AreEqual(plain.MaxHp, p.MaxHp, perk.Id + ": max HP");
                if (b.Kind == "statusTurns") Assert.AreEqual(0, p.TurnsBonus(b.Status == "chill" ? "expose" : "chill"), perk.Id + ": other status");
                if (b.Kind == "applyChance") Assert.AreEqual(0, p.ApplyBonus(b.Status == "chill" ? "expose" : "chill"), perk.Id + ": other status");
            }
        }

        // --- Opener (First Blood) ---

        [Test]
        public void TheOpenerRaisesTheFirstLandedHitAndNoOther()
        {
            var x = 1 + Boon("first_blood").Bonus;
            double sa = 0, sb = 0;
            int firsts = 0, later = 0;
            for (uint seed = 1; seed <= 150; seed++)
            {
                var withPerk = Fight(Hero("warrior", 2, None, "first_blood"), "mossling", seed);
                var plain = Fight(Hero("warrior", 2, None), "mossling", seed);
                var a = new List<BattleEvent>();
                var b = new List<BattleEvent>();
                for (int turn = 0; turn < 3 && !withPerk.IsOver && !plain.IsOver; turn++)
                {
                    a.AddRange(HeroHits(withPerk.Attack()));
                    b.AddRange(HeroHits(plain.Attack()));
                }
                Assert.AreEqual(b.Count, a.Count, $"seed {seed}: hit count");
                bool seen = false;
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Kind, a[i].Kind, $"seed {seed} hit {i}: same rolls");
                    Assert.IsFalse(b[i].Opener, $"seed {seed} hit {i}: no perk, no opener");
                    if (!Landed(a[i]))
                    {
                        Assert.IsFalse(a[i].Opener, $"seed {seed} hit {i}");
                        continue;
                    }
                    if (!seen)
                    {
                        seen = true;
                        Assert.IsTrue(a[i].Opener, $"seed {seed} hit {i}: the first landed hit carries it");
                        Assert.AreEqual(b[i].Damage * x, a[i].Damage, 1.5, $"seed {seed} hit {i}: {a[i].Damage} vs {b[i].Damage}");
                        sa += a[i].Damage;
                        sb += b[i].Damage;
                        firsts++;
                    }
                    else
                    {
                        Assert.IsFalse(a[i].Opener, $"seed {seed} hit {i}: only the first");
                        Assert.AreEqual(b[i].Damage, a[i].Damage, $"seed {seed} hit {i}: later hits are plain");
                        later++;
                    }
                }
            }
            Debug.Log($"First Blood: {firsts} first hits at {sa / sb:0.000}x, {later} later hits unchanged");
            Assert.Greater(firsts, 100);
            Assert.Greater(later, 100);
            Assert.AreEqual(x, sa / sb, 0.03);
        }

        [Test]
        public void TheOpenerIsOnlyOnTheFirstHitOfAMultiHitSkill()
        {
            var skill = Db.Skill("twin_cut");
            Assert.AreEqual(2, skill.Hits, "twin_cut is a two-hit skill");
            var x = 1 + Boon("first_blood").Bonus;
            int bothLanded = 0, secondOnly = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var withPerk = Fight(Hero("rogue", 2, new[] { "twin_cut" }, "first_blood"), "mossling", seed);
                var plain = Fight(Hero("rogue", 2, new[] { "twin_cut" }), "mossling", seed);
                var a = HeroHits(withPerk.UseSkill("twin_cut"));
                var b = HeroHits(plain.UseSkill("twin_cut"));
                Assert.AreEqual(b.Count, a.Count);
                bool seen = false;
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Kind, a[i].Kind, $"seed {seed} hit {i}: same rolls");
                    if (!Landed(a[i])) continue;
                    if (!seen)
                    {
                        seen = true;
                        Assert.IsTrue(a[i].Opener, $"seed {seed} hit {i}");
                        Assert.AreEqual(b[i].Damage * x, a[i].Damage, 1.5, $"seed {seed} hit {i}");
                        if (i == 1) secondOnly++;
                    }
                    else
                    {
                        Assert.IsFalse(a[i].Opener, $"seed {seed} hit {i}: only the first hit of the skill");
                        Assert.AreEqual(b[i].Damage, a[i].Damage, $"seed {seed} hit {i}: the second hit is plain");
                        bothLanded++;
                    }
                }
            }
            Assert.Greater(bothLanded, 60, "too few two-hit seeds");
            Assert.Greater(secondOnly, 0, "a miss on the first hit leaves the opener for the second");
        }

        [Test]
        public void TheOpenerStaysUnspentAfterAMiss()
        {
            int misses = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                var b = Fight(Hero("warrior", 2, None, "first_blood"), "mossling", seed);
                var first = HeroHits(b.Attack())[0];
                if (first.Kind != "miss") continue;
                misses++;
                Assert.Greater(b.OpenerNow, 0, $"seed {seed}: still there after a miss");
                Assert.AreEqual(b.Player.Opener, b.OpenerNow, 1e-12);
                // The first hit that lands afterwards gets it.
                for (int turn = 0; turn < 6; turn++)
                {
                    var landed = HeroHits(b.Attack()).Where(Landed).ToList();
                    if (landed.Count == 0) continue;
                    Assert.IsTrue(landed[0].Opener, $"seed {seed}: the first landed hit after the miss");
                    Assert.AreEqual(0, b.OpenerNow, $"seed {seed}: spent");
                    break;
                }
            }
            Assert.Greater(misses, 5, "too few opening misses");
        }

        /// <summary>Meteor (Fire) on a monster immune to Fire or absorbing it: nothing is spent; the next real hit gets the opener.</summary>
        [TestCase("ash_imp", "immune")]
        [TestCase("ember_salamander", "absorb")]
        public void TheOpenerStaysUnspentAfterAnImmuneOrAbsorbedHit(string monsterId, string effect)
        {
            int blocked = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                var hero = Hero("mage", 3, new[] { "meteor" }, "first_blood");
                hero.Data.Equipment["weapon"] = null; // bare hands: a neutral Attack
                var b = Fight(hero, monsterId, seed);
                var hits = HeroHits(b.UseSkill("meteor"));
                foreach (var e in hits.Where(e => e.Kind == "hit"))
                {
                    Assert.AreEqual(effect, e.Effect, $"{monsterId} seed {seed}");
                    Assert.IsFalse(e.Opener, $"{monsterId} seed {seed}: no opener on a {effect} hit");
                    Assert.IsFalse(Landed(e));
                    Assert.Greater(b.OpenerNow, 0, $"{monsterId} seed {seed}: unspent after a {effect} hit");
                    blocked++;
                }
                if (!hits.Any(e => e.Kind == "hit")) continue;
                for (int turn = 0; turn < 8 && !b.IsOver; turn++)
                {
                    var landed = HeroHits(b.Attack()).Where(Landed).ToList();
                    if (landed.Count == 0) continue;
                    Assert.IsTrue(landed[0].Opener, $"{monsterId} seed {seed}: the first damaging hit gets it");
                    break;
                }
            }
            Assert.Greater(blocked, 20, "too few blocked hits");
        }

        [Test]
        public void TheMonstersHitsNeverSpendTheOpener()
        {
            // The monster's hits carry no opener flag and use nothing up.
            for (uint seed = 1; seed <= 60; seed++)
            {
                var b = Fight(Hero("warrior", 2, None, "first_blood"), "mossling", seed);
                for (int turn = 0; turn < 4 && !b.IsOver; turn++)
                    foreach (var e in b.Defend().Where(e => e.Source == "enemy")) Assert.IsFalse(e.Opener, $"seed {seed}: the monster's hit");
                Assert.Greater(b.OpenerNow, 0, "defending spends nothing");
            }
        }

        // --- Status boons: turns (Armor Breaker, Lingering Frost), odds (Biting Cold), ticks (Toxic) ---

        static List<BattleEvent> StatusOn(IEnumerable<BattleEvent> events, string status) =>
            events.Where(e => e.Kind == "status" && e.Target == "enemy" && e.Status == status).ToList();

        [TestCase("armor_breaker", "warrior", "sunder")]
        [TestCase("lingering_frost", "mage", "frost_lance")]
        public void AStatusPerkAddsTurnsToItsStatusOnly(string perkId, string cls, string skillId)
        {
            var boon = Boon(perkId);
            var skill = Db.Skill(skillId);
            var apply = skill.Applies.First(a => !a.Self && a.Status == boon.Status);
            int seen = 0;
            for (uint seed = 1; seed <= 80; seed++)
            {
                var withPerk = Fight(Hero(cls, 3, new[] { skillId }, perkId), "mossling", seed);
                var plain = Fight(Hero(cls, 3, new[] { skillId }), "mossling", seed);
                var a = StatusOn(withPerk.UseSkill(skillId), boon.Status);
                var b = StatusOn(plain.UseSkill(skillId), boon.Status);
                if (b.Count == 0)
                {
                    // Frost Lance's Chill is a coin flip, and the perk adds no odds: the same rolls, the same result.
                    Assert.AreEqual(0, a.Count, $"seed {seed}: the perk must not make the status land");
                    continue;
                }
                Assert.AreEqual(1, a.Count, $"seed {seed}");
                Assert.AreEqual(apply.Turns, b[0].Turns, $"seed {seed}: the skill's own turns");
                Assert.AreEqual(b[0].Turns + (int)boon.Add, a[0].Turns, $"seed {seed}: turns in the event");
                Assert.AreEqual(EnemyStatus(plain, boon.Status).Turns + (int)boon.Add, EnemyStatus(withPerk, boon.Status).Turns, $"seed {seed}: turns on the monster");
                seen++;
            }
            Assert.Greater(seen, 20, "too few landed statuses");
        }

        [Test]
        public void ArmorBreakerLeavesOtherStatusesAlone()
        {
            int seen = 0;
            for (uint seed = 1; seed <= 80; seed++)
            {
                var withPerk = Fight(Hero("mage", 3, new[] { "frost_lance" }, "armor_breaker"), "mossling", seed);
                var plain = Fight(Hero("mage", 3, new[] { "frost_lance" }), "mossling", seed);
                var a = StatusOn(withPerk.UseSkill("frost_lance"), "chill");
                var b = StatusOn(plain.UseSkill("frost_lance"), "chill");
                Assert.AreEqual(b.Count, a.Count, $"seed {seed}");
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Turns, a[i].Turns, $"seed {seed}: Chill is not Expose");
                    seen++;
                }
            }
            Assert.Greater(seen, 20);
        }

        [Test]
        public void BitingColdMakesChillLandMoreOften()
        {
            var skill = Db.Skill("frost_lance");
            var chance = skill.Applies.First(a => a.Status == "chill" && !a.Self).Chance ?? 1;
            Assert.Less(chance, 1, "Frost Lance's Chill is a roll");
            var add = Boon("biting_cold").Add;
            int hit = 0, plainLanded = 0, perkLanded = 0;
            for (uint seed = 1; seed <= 800; seed++)
            {
                var withPerk = Fight(Hero("mage", 3, new[] { "frost_lance" }, "biting_cold"), "mossling", seed);
                var plain = Fight(Hero("mage", 3, new[] { "frost_lance" }), "mossling", seed);
                var ea = withPerk.UseSkill("frost_lance");
                var eb = plain.UseSkill("frost_lance");
                bool a = StatusOn(ea, "chill").Count > 0, b = StatusOn(eb, "chill").Count > 0;
                // The same dice: whenever it lands without the perk it lands with it.
                if (b) Assert.IsTrue(a, $"seed {seed}: landed without the perk, not with it");
                if (HeroHits(eb).Any(e => e.Kind == "hit"))
                {
                    hit++;
                    if (a) perkLanded++;
                    if (b) plainLanded++;
                }
                else Assert.IsFalse(a || b, $"seed {seed}: a missed skill puts nothing on");
                // The hit itself is not touched.
                var ha = HeroHits(ea);
                var hb = HeroHits(eb);
                for (int i = 0; i < ha.Count; i++) Assert.AreEqual(hb[i].Damage, ha[i].Damage, $"seed {seed}");
            }
            double rp = perkLanded / (double)hit, rb = plainLanded / (double)hit;
            Debug.Log($"Biting Cold: Chill landed {rb:0.000} without, {rp:0.000} with, over {hit} hits (chance {chance}, +{add})");
            Assert.Greater(hit, 400);
            Assert.Greater(perkLanded, plainLanded);
            Assert.AreEqual(chance, rb, 0.07);
            Assert.AreEqual(Math.Min(1, chance + add), rp, 0.07);
        }

        [Test]
        public void ToxicRaisesTheTickOfAPoisonTheHeroPutsOn()
        {
            var x = 1 + Boon("toxic").Bonus;
            Assert.IsNotNull(Db.Status("poison").Dot);
            int seen = 0;
            double sa = 0, sb = 0;
            for (uint seed = 1; seed <= 150; seed++)
            {
                var withPerk = Fight(Hero("rogue", 3, new[] { "gas_shot" }, "toxic"), "mossling", seed);
                var plain = Fight(Hero("rogue", 3, new[] { "gas_shot" }), "mossling", seed);
                withPerk.UseSkill("gas_shot");
                plain.UseSkill("gas_shot");
                var a = EnemyStatus(withPerk, "poison");
                var b = EnemyStatus(plain, "poison");
                Assert.AreEqual(b == null, a == null, $"seed {seed}: the same status lands");
                if (b == null) continue;
                Assert.Greater(b.Tick, 0);
                Assert.AreEqual(b.Tick * x, a.Tick, 1.5, $"seed {seed}: tick {a.Tick} vs {b.Tick}");
                Assert.GreaterOrEqual(a.Tick, b.Tick);
                sa += a.Tick;
                sb += b.Tick;
                seen++;
            }
            Debug.Log($"Toxic: poison tick {sa / seen:0.00} vs {sb / seen:0.00} over {seen} fights ({sa / sb:0.000}x)");
            Assert.Greater(seen, 100);
            // Each tick is a whole number, so the mean ratio drifts a little from x.
            Assert.AreEqual(x, sa / sb, 0.1);
        }

        [Test]
        public void ToxicLeavesAStatusWithoutATickAlone()
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                var withPerk = Fight(Hero("warrior", 3, new[] { "sunder" }, "toxic"), "mossling", seed);
                var plain = Fight(Hero("warrior", 3, new[] { "sunder" }), "mossling", seed);
                withPerk.UseSkill("sunder");
                plain.UseSkill("sunder");
                var a = EnemyStatus(withPerk, "expose");
                var b = EnemyStatus(plain, "expose");
                Assert.AreEqual(b == null, a == null);
                if (b != null) Assert.AreEqual(b.Tick, a.Tick);
            }
        }

        // --- Crit (Keen Edge) ---

        [Test]
        public void KeenEdgeRaisesTheCritChance()
        {
            var add = Boon("keen_edge").Add;
            var plainHero = Hero("warrior", 2, None);
            var perkHero = Hero("warrior", 2, None, "keen_edge");
            Assert.AreEqual(plainHero.CritBonus + add, perkHero.CritBonus, 1e-12);
            Assert.AreEqual(plainHero.CritChance + add, perkHero.CritChance, 1e-12);
            int crits = 0, extra = 0, hits = 0;
            for (uint seed = 1; seed <= 1500; seed++)
            {
                var withPerk = Fight(Hero("warrior", 2, None, "keen_edge"), "mossling", seed);
                var plain = Fight(Hero("warrior", 2, None), "mossling", seed);
                var a = HeroHits(withPerk.Attack())[0];
                var b = HeroHits(plain.Attack())[0];
                Assert.AreEqual(b.Kind, a.Kind, $"seed {seed}: the same rolls");
                if (a.Kind != "hit") continue;
                hits++;
                // The same dice: a crit without the perk is a crit with it.
                if (b.Crit) Assert.IsTrue(a.Crit, $"seed {seed}");
                if (b.Crit) crits++;
                if (a.Crit && !b.Crit) extra++;
                if (a.Crit == b.Crit) Assert.AreEqual(b.Damage, a.Damage, $"seed {seed}: same damage");
            }
            Debug.Log($"Keen Edge: {extra} extra crits over {hits} hits ({extra / (double)hits:0.000}, +{add}); {crits} without");
            Assert.Greater(extra, 0);
            Assert.AreEqual(add, extra / (double)hits, 0.025);
        }

        // --- Momentum (comboMp) ---

        [Test]
        public void MomentumGivesMpBackOncePerSkillUseWhateverTheHitCount()
        {
            var skill = Db.Skill("twin_cut");
            Assert.AreEqual(2, skill.Hits);
            var mp = Boon("momentum").Mp;
            int two = 0, one = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var withPerk = Fight(Hero("rogue", 2, new[] { "twin_cut" }, "momentum"), "mossling", seed, skill.Payoff.Status);
                var plain = Fight(Hero("rogue", 2, new[] { "twin_cut" }), "mossling", seed, skill.Payoff.Status);
                var ea = withPerk.UseSkill("twin_cut");
                var eb = plain.UseSkill("twin_cut");
                var fed = ea.Count(e => e.Kind == "hit" && e.Payoff != null);
                var boons = ea.Where(e => e.Kind == "boon").ToList();
                Assert.AreEqual(0, eb.Count(e => e.Kind == "boon"), $"seed {seed}: no perk, no boon event");
                // Nothing about the hits changes.
                Assert.AreEqual(string.Join("|", eb.Select(e => e.ToString())), string.Join("|", ea.Where(e => e.Kind != "boon").Select(e => e.ToString())), $"seed {seed}");
                if (fed == 0)
                {
                    Assert.AreEqual(0, boons.Count, $"seed {seed}: no COMBO, no MP");
                    Assert.AreEqual(plain.Player.Mp, withPerk.Player.Mp, 1e-9, $"seed {seed}");
                    continue;
                }
                Assert.AreEqual(1, boons.Count, $"seed {seed}: one boon event per use ({fed} COMBO hits)");
                Assert.AreEqual("comboMp", boons[0].Boon);
                Assert.AreEqual(Math.Min(mp, skill.MpCost), boons[0].Mp, 1e-9, $"seed {seed}: the MP (never more than was spent)");
                Assert.AreEqual(plain.Player.Mp + boons[0].Mp, withPerk.Player.Mp, 1e-9, $"seed {seed}: MP after the use");
                Assert.AreEqual($"boon comboMp {JsMath.Str(boons[0].Mp)}", boons[0].ToString());
                // After the hits, before the skill's own statuses.
                var lastHit = ea.FindLastIndex(e => e.Kind == "hit" && e.Source == "player");
                Assert.Greater(ea.IndexOf(boons[0]), lastHit, $"seed {seed}: after the last hit");
                if (fed == 2) two++;
                else one++;
            }
            Assert.Greater(two, 40, "too few two-hit COMBO seeds");
            Assert.Greater(one, 0);
        }

        [Test]
        public void MomentumNeedsASkillsOwnPayoff()
        {
            // A ring's payoff is no COMBO: Twin Cut on a status it doesn't feed on, with a Viper Ring on that status's twin, gives no MP.
            for (uint seed = 1; seed <= 60; seed++)
            {
                var hero = Hero("rogue", 2, new[] { "twin_cut" }, "momentum");
                var ring = hero.MakeGear("cinder_ring");
                hero.Data.Gear.Add(ring);
                Assert.IsTrue(hero.Equip(ring.Uid, "ring1"));
                var b = Fight(hero, "mossling", seed, "burn"); // the ring pays on Burn, Twin Cut on Poison
                var events = b.UseSkill("twin_cut");
                Assert.Greater(b.GearPayoffNow(), 0);
                Assert.IsFalse(events.Any(e => e.Kind == "hit" && e.Payoff != null), $"seed {seed}");
                Assert.IsFalse(events.Any(e => e.Kind == "boon"), $"seed {seed}: a ring's hit is no COMBO");
            }
        }

        // --- Heal (Deep Breath) ---

        [Test]
        public void DeepBreathRaisesHealSkillsByItsPercent()
        {
            var x = 1 + Boon("deep_breath").Bonus;
            var skill = Db.Skill("second_wind");
            var withPerk = Fight(Hero("warrior", 3, new[] { "second_wind" }, "deep_breath"), "mossling", 1);
            var plain = Fight(Hero("warrior", 3, new[] { "second_wind" }), "mossling", 1);
            foreach (var b in new[] { withPerk, plain }) b.Player.Data.Hp = 1;
            var p = withPerk.Player;
            var expected = JsMath.Round((p.MaxHp * skill.Power + p.Stats.Int) * x);
            var expectedPlain = JsMath.Round(plain.Player.MaxHp * skill.Power + plain.Player.Stats.Int);
            Assert.Greater(expected, expectedPlain);
            Assert.Less(expected, p.MaxHp - 1, "room to heal");
            Assert.AreEqual(expected, withPerk.HealAmount(skill));
            Assert.AreEqual(expectedPlain, plain.HealAmount(skill));
            var ea = withPerk.UseSkill("second_wind").First(e => e.Kind == "heal");
            var eb = plain.UseSkill("second_wind").First(e => e.Kind == "heal");
            Assert.AreEqual(expected, ea.Hp);
            Assert.AreEqual(expectedPlain, eb.Hp);
        }

        [Test]
        public void DeepBreathRaisesLifestealByItsPercent()
        {
            var x = 1 + Boon("deep_breath").Bonus;
            var skill = Db.Skill("bloodlust");
            Assert.Greater(skill.Lifesteal ?? 0, 0);
            int seen = 0;
            for (uint seed = 1; seed <= 80; seed++)
            {
                var withPerk = Fight(Hero("warrior", 3, new[] { "bloodlust" }, "deep_breath"), "mossling", seed);
                var plain = Fight(Hero("warrior", 3, new[] { "bloodlust" }), "mossling", seed);
                withPerk.Player.Data.Hp = 1;
                plain.Player.Data.Hp = 1;
                var ea = withPerk.UseSkill("bloodlust");
                var eb = plain.UseSkill("bloodlust");
                var healA = ea.FirstOrDefault(e => e.Kind == "heal" && e.MoveId == "bloodlust");
                var healB = eb.FirstOrDefault(e => e.Kind == "heal" && e.MoveId == "bloodlust");
                Assert.AreEqual(healB == null, healA == null, $"seed {seed}");
                if (healB == null) continue;
                var dealt = ea.Where(e => e.Kind == "hit" && e.Source == "player").Sum(e => e.Damage);
                Assert.AreEqual(eb.Where(e => e.Kind == "hit" && e.Source == "player").Sum(e => e.Damage), dealt, $"seed {seed}: the hit is the same");
                var room = withPerk.Player.MaxHp - 1; // the hero was at 1 HP
                Assert.AreEqual(Math.Min(room, JsMath.Round(dealt * skill.Lifesteal.Value)), healB.Hp, $"seed {seed}: plain lifesteal");
                Assert.AreEqual(Math.Min(room, JsMath.Round(dealt * skill.Lifesteal.Value * x)), healA.Hp, $"seed {seed}: lifesteal with the perk");
                if (JsMath.Round(dealt * skill.Lifesteal.Value * x) < room && healA.Hp > healB.Hp) seen++;
            }
            Assert.Greater(seen, 40);
        }

        [Test]
        public void DeepBreathRaisesTheHeroRegenTickButNotThePotionOrTheMonstersRegen()
        {
            var x = 1 + Boon("deep_breath").Bonus;
            var regen = Db.Status("regen").Regen.Value;
            // The hero's Regen (Bandage): every tick.
            var withPerk = Fight(Hero("rogue", 3, new[] { "bandage" }, "deep_breath"), "mossling", 5);
            withPerk.Player.Data.Hp = 1;
            var p = withPerk.Player;
            var expected = JsMath.Round(p.MaxHp * regen * x);
            Assert.Greater(expected, JsMath.Round(p.MaxHp * regen), "the perk shows in the tick");
            Assert.Less(withPerk.HealAmount(Db.Skill("bandage")) + 1 + expected, p.MaxHp, "room for the tick");
            var events = withPerk.UseSkill("bandage").Concat(withPerk.Defend()).Concat(withPerk.Defend()).ToList();
            var ticks = events.Where(e => e.Kind == "tick" && e.Target == "player" && e.Status == "regen").ToList();
            Assert.GreaterOrEqual(ticks.Count, 1);
            Assert.AreEqual(expected, ticks[0].Heal, "the hero's first Regen tick (later ones may meet full HP)");

            // A potion heals what it says.
            var pa = Fight(Hero("warrior", 3, None, "deep_breath"), "mossling", 5);
            var pb = Fight(Hero("warrior", 3, None), "mossling", 5);
            pa.Player.Data.Hp = 1;
            pb.Player.Data.Hp = 1;
            Assert.AreEqual(pb.UseItem("health_potion").First(e => e.Kind == "heal").Hp, pa.UseItem("health_potion").First(e => e.Kind == "heal").Hp, "potion");

            // The monster's Regen is its own: the same with and without the perk.
            var ticksA = new List<double>();
            var ticksB = new List<double>();
            foreach (var (fight, list) in new[] { (Fight(Hero("warrior", 3, None, "deep_breath"), "mossling", 5, "regen"), ticksA), (Fight(Hero("warrior", 3, None), "mossling", 5, "regen"), ticksB) })
            {
                fight.Enemy.MaxHp = 1000;
                fight.Enemy.Hp = 500;
                list.AddRange(fight.Defend().Concat(fight.Defend()).Where(e => e.Kind == "tick" && e.Target == "enemy" && e.Status == "regen").Select(e => e.Heal));
            }
            Assert.Greater(ticksA.Count, 0);
            CollectionAssert.AreEqual(ticksB, ticksA, "the monster's Regen is not boosted");
            Assert.AreEqual(JsMath.Round(1000 * regen), ticksA[0]);
        }

        // --- Max HP (Bulwark) ---

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void BulwarkRaisesMaxHpByItsPercentOfEverything(int chapter)
        {
            var pct = Boon("bulwark").Pct;
            var plain = Hero("warrior", chapter, None);
            var perk = Hero("warrior", chapter, None, "bulwark");
            Assert.AreEqual(JsMath.Round(plain.MaxHp * (1 + pct)), perk.MaxHp);
            Assert.Greater(perk.MaxHp, plain.MaxHp);
            Assert.AreEqual(perk.MaxHp, perk.Hp, "a perk hero starts full");
            // Nothing else about the hero moves.
            Assert.AreEqual(plain.MaxMp, perk.MaxMp);
            Assert.AreEqual(plain.Stats.End, perk.Stats.End);
        }

        // --- Never for the monster ---

        [Test]
        public void NoPerkEverHelpsTheMonsterOrHurtsTheHeroInAFightHeNeverStarted()
        {
            // The hero only Defends, so only the monster acts: every event must match the same fight without any perk.
            // (Max HP is left out: it changes how long the hero lives, not what the monster does.)
            var perks = Db.Perks().Where(p => p.Boon.Kind != "hpPct").Select(p => p.Id).ToArray();
            int monsters = 0, statusHits = 0;
            foreach (var m in Db.Data.Monsters)
            {
                var puts = m.Attacks.Any(a => a.Applies != null && a.Applies.Any(x => !x.Self));
                for (uint seed = 1; seed <= 3; seed++)
                {
                    var withPerks = new Battle(Hero("warrior", 3, None, perks), m, new Mulberry32(seed));
                    var plain = new Battle(Hero("warrior", 3, None), m, new Mulberry32(seed));
                    for (int turn = 0; turn < 8 && !withPerks.IsOver && !plain.IsOver; turn++)
                    {
                        var a = withPerks.Defend();
                        var b = plain.Defend();
                        Assert.AreEqual(string.Join("|", b.Select(e => e.ToString())), string.Join("|", a.Select(e => e.ToString())), $"{m.Id} seed {seed} turn {turn}");
                        if (puts) statusHits += a.Count(e => e.Kind == "status" && e.Target == "player");
                    }
                    Assert.AreEqual(plain.State, withPerks.State, $"{m.Id} seed {seed}");
                    Assert.AreEqual(plain.Player.Hp, withPerks.Player.Hp, 1e-9, $"{m.Id} seed {seed}: HP");
                }
                monsters++;
            }
            Assert.Greater(monsters, 20);
            Assert.Greater(statusHits, 10, "monsters put statuses on the hero in this test");
        }

        [Test]
        public void ThePerkPayoffNeverTouchesAStatusOnTheHero()
        {
            // Poison on the hero (from a tower start) with Opportunist: the monster's hits don't change.
            for (uint seed = 1; seed <= 40; seed++)
            {
                var m = Db.Monster("mossling").Clone();
                m.Tower = new TowerFight { Starts = new List<Apply> { new Apply { Status = "poison", Turns = 5 } } };
                var a = new Battle(Hero("rogue", 3, None, "opportunist", "toxic"), m, new Mulberry32(seed));
                var b = new Battle(Hero("rogue", 3, None), m, new Mulberry32(seed));
                Assert.AreEqual(0, a.BoonPayoffNow(), "the hero's own statuses never pay");
                for (int turn = 0; turn < 4 && !a.IsOver && !b.IsOver; turn++)
                    Assert.AreEqual(string.Join("|", b.Defend().Select(e => e.ToString())), string.Join("|", a.Defend().Select(e => e.ToString())), $"seed {seed} turn {turn}");
            }
        }

        // --- Perk payoff (Opportunist): adds to ring and skill payoffs ---

        [Test]
        public void APerkPayoffRaisesEveryHeroHitOnItsStatus()
        {
            var boon = Boon("opportunist");
            var x = 1 + boon.Bonus;
            double sa = 0, sb = 0;
            int n = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var withPerk = Fight(Hero("rogue", 3, None, "opportunist"), "mossling", seed, boon.Status);
                var plain = Fight(Hero("rogue", 3, None), "mossling", seed, boon.Status);
                var other = Fight(Hero("rogue", 3, None, "opportunist"), "mossling", seed, Harmless);
                Assert.AreEqual(boon.Bonus, withPerk.BoonPayoffNow(), 1e-12);
                Assert.AreEqual(0, plain.BoonPayoffNow());
                Assert.AreEqual(0, other.BoonPayoffNow(), "a different status pays nothing");
                var a = HeroHits(withPerk.Attack());
                var b = HeroHits(plain.Attack());
                var c = HeroHits(other.Attack());
                Assert.AreEqual(b.Count, a.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Kind, a[i].Kind);
                    if (a[i].Kind != "hit") continue;
                    Assert.IsNull(a[i].Payoff, "a perk's hit is no skill COMBO");
                    Assert.AreEqual(b[i].Damage * x, a[i].Damage, 1.5, $"seed {seed} hit {i}");
                    Assert.AreEqual(b[i].Damage, c[i].Damage, $"seed {seed} hit {i}: another status, no bonus");
                    sa += a[i].Damage;
                    sb += b[i].Damage;
                    n++;
                }
            }
            Assert.Greater(n, 150);
            Assert.AreEqual(x, sa / sb, 0.03);
        }

        /// <summary>Twin Cut on Poison with a Viper Ring and Opportunist: 1 + 0.5 + ring + perk in one factor, never the product.</summary>
        [Test]
        public void APerkARingAndASkillPayoffAdd()
        {
            var skill = Db.Skill("twin_cut");
            var ring = Db.Item("viper_ring").Payoff.Bonus;
            var perk = Boon("opportunist").Bonus;
            Assert.AreEqual("poison", skill.Payoff.Status);
            Assert.AreEqual("poison", Db.Item("viper_ring").Payoff.Status);
            Assert.AreEqual("poison", Boon("opportunist").Status);
            var added = 1 + skill.Payoff.Bonus + ring + perk;
            var multiplied = (1 + skill.Payoff.Bonus) * (1 + ring) * (1 + perk);
            double sa = 0, sb = 0;
            int n = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                BattleEvent[] Run(string status)
                {
                    var hero = Hero("rogue", 3, new[] { "twin_cut" }, "opportunist");
                    var viper = hero.MakeGear("viper_ring", new GearTraits { Rolls = new Dictionary<string, double> { ["power"] = 0 } });
                    hero.Data.Gear.Add(viper);
                    Assert.IsTrue(hero.Equip(viper.Uid, "ring1"));
                    var b = Fight(hero, "mossling", seed, status);
                    return HeroHits(b.UseSkill("twin_cut")).ToArray();
                }
                var both = Run("poison");
                var none = Run(Harmless);
                Assert.AreEqual(none.Length, both.Length);
                for (int i = 0; i < both.Length; i++)
                {
                    Assert.AreEqual(none[i].Kind, both[i].Kind);
                    if (both[i].Kind != "hit") continue;
                    Assert.AreEqual("poison", both[i].Payoff, "the skill's COMBO is still marked");
                    Assert.AreEqual(none[i].Damage * added, both[i].Damage, 1.5, $"seed {seed} hit {i}");
                    sa += both[i].Damage;
                    sb += none[i].Damage;
                    n++;
                }
            }
            var ratio = sa / sb;
            Debug.Log($"Twin Cut + Viper Ring + Opportunist on Poison: {ratio:0.0000}x over {n} hits (added {added}, multiplied {multiplied:0.000})");
            Assert.Greater(n, 300);
            Assert.AreEqual(added, ratio, 0.02);
            Assert.Less(Math.Abs(ratio - added), Math.Abs(ratio - multiplied), "added, not multiplied");
        }

        [Test]
        public void ThePreviewCountsThePerkPayoffAndTheOpener()
        {
            var perk = Boon("opportunist").Bonus;
            var opener = Boon("first_blood").Bonus;
            var skill = Db.Skill("twin_cut");
            Assert.AreEqual(2, skill.Hits);
            var bare = Fight(Hero("rogue", 3, new[] { "twin_cut" }), "mossling", 1, Harmless).ExpectedSkillHit(skill);
            var paid = Fight(Hero("rogue", 3, new[] { "twin_cut" }, "opportunist"), "mossling", 1, "poison").ExpectedSkillHit(skill);
            var payoff = 1 + skill.Payoff.Bonus;
            Assert.AreEqual(bare.PerHit * (payoff + perk) / 1, paid.PerHit, 1.5);
            // The opener goes to the first hit of the preview only (Differ), then it is spent.
            var first = Fight(Hero("rogue", 3, new[] { "twin_cut" }, "first_blood"), "mossling", 1, Harmless);
            var withOpener = first.ExpectedSkillHit(skill);
            Assert.AreEqual(bare.PerHit * (1 + opener), withOpener.PerHit, 1.5);
            Assert.IsTrue(withOpener.Differ, "the second hit is plain");
            Assert.AreEqual(bare.Total + bare.PerHit * opener, withOpener.Total, 2.5);
            // Spent in the fight: after the first landed hit the preview is plain.
            for (int turn = 0; turn < 6 && first.OpenerNow > 0; turn++)
            {
                var landed = HeroHits(first.Attack()).Where(Landed).ToList();
                if (landed.Count > 0) Assert.IsTrue(landed[0].Opener);
            }
            Assert.AreEqual(0, first.OpenerNow);
            Assert.AreEqual(bare.PerHit, first.ExpectedSkillHit(skill).PerHit, 1.5);
        }

        /// <summary>Opportunist on a poisoned monster immune to Fire or absorbing it: nothing added.</summary>
        [TestCase("ash_imp")]
        [TestCase("ember_salamander")]
        public void NoPerkBonusOnAnImmuneOrAbsorbedHit(string monsterId)
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                var withPerks = Fight(Hero("mage", 3, new[] { "meteor" }, "opportunist", "first_blood"), monsterId, seed, "poison");
                var plain = Fight(Hero("mage", 3, new[] { "meteor" }), monsterId, seed, "poison");
                Assert.Greater(withPerks.BoonPayoffNow(), 0);
                Assert.AreEqual(plain.ExpectedSkillHit(Db.Skill("meteor")).PerHit, withPerks.ExpectedSkillHit(Db.Skill("meteor")).PerHit, "preview unchanged");
                var a = HeroHits(withPerks.UseSkill("meteor"));
                var b = HeroHits(plain.UseSkill("meteor"));
                Assert.AreEqual(b.Count, a.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(b[i].Damage, a[i].Damage, $"{monsterId} seed {seed}: same damage (or heal)");
                    Assert.IsFalse(a[i].Opener);
                }
            }
        }

        // --- Pending / Pick / Swap ---

        /// <summary>The player part of a save as PlayerData (what a file holds before Sanitize cleans it).</summary>
        static PlayerData RawData(Player player) =>
            JsonConvert.DeserializeObject<PlayerData>(JObject.Parse(SaveFile.Write(player))["player"].ToString(), Json.Settings);

        static Player Leveled(string cls, int level)
        {
            var p = Player.CreateNew("Perk", cls);
            p.Data.Level = level;
            p.RestoreFull();
            return p;
        }

        [Test]
        public void NothingIsOwedBelowTheFirstPairsLevel()
        {
            foreach (var cls in new[] { "warrior", "mage", "rogue" })
            {
                var pairs = Db.Class(cls).Perks;
                var first = pairs.Min(pr => pr.Level);
                var p = Leveled(cls, Math.Max(1, first - 1));
                Assert.Less(p.Level, first, cls);
                Assert.IsNull(Perks.Pending(p), cls);
                Assert.AreEqual(0, Perks.PendingCount(p), cls);
                Assert.IsFalse(Perks.Pick(p, pairs[0].Options[0]), cls + ": nothing to pick yet");
                CollectionAssert.IsEmpty(p.Data.Perks);
            }
        }

        [Test]
        public void PairsAreOwedInLevelOrderAndPickedOneByOne()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var p = Leveled("warrior", pairs.Max(pr => pr.Level) + 3);
            Assert.AreEqual(pairs.Count, Perks.PendingCount(p));
            for (int i = 0; i < pairs.Count; i++)
            {
                var pending = Perks.Pending(p);
                Assert.AreSame(pairs[i], pending, $"pair {i} is the lowest unpicked");
                Assert.AreEqual(pairs.Count - i, Perks.PendingCount(p));
                Assert.IsNull(Perks.Picked(p, pairs[i]));
                Assert.IsTrue(Perks.Pick(p, pairs[i].Options[i % 2]));
                Assert.AreEqual(pairs[i].Options[i % 2], Perks.Picked(p, pairs[i]));
            }
            Assert.IsNull(Perks.Pending(p));
            Assert.AreEqual(0, Perks.PendingCount(p));
            Assert.AreEqual(pairs.Count, p.Data.Perks.Count);
        }

        [Test]
        public void AReachedPairIsOwedOnlyWhenTheLevelIsThere()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var p = Leveled("warrior", pairs[1].Level - 1);
            Assert.AreEqual(1, Perks.PendingCount(p));
            Assert.IsTrue(Perks.Pick(p, pairs[0].Options[0]));
            Assert.IsNull(Perks.Pending(p), "the second pair is not reached");
            p.Data.Level = pairs[1].Level;
            Assert.AreSame(pairs[1], Perks.Pending(p));
        }

        [Test]
        public void PickRefusesWhatIsNotAnOptionOfThePendingPair()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var p = Leveled("warrior", pairs.Max(pr => pr.Level));
            Assert.IsFalse(Perks.Pick(p, pairs[1].Options[0]), "an option of a later pair");
            Assert.IsFalse(Perks.Pick(p, pairs[2].Options[1]), "an option of a later pair");
            Assert.IsFalse(Perks.Pick(p, "no_such_perk"));
            Assert.IsFalse(Perks.Pick(p, null));
            var foreign = Db.Class("mage").Perks.SelectMany(pr => pr.Options).First(id => !pairs.Any(pr => pr.Options.Contains(id)));
            Assert.IsFalse(Perks.Pick(p, foreign), "another class's perk");
            CollectionAssert.IsEmpty(p.Data.Perks);
            Assert.IsTrue(Perks.Pick(p, pairs[0].Options[1]));
            Assert.IsFalse(Perks.Pick(p, pairs[0].Options[0]), "the other option of a pair already picked");
            Assert.IsFalse(Perks.Pick(p, pairs[0].Options[1]), "the same twice");
            CollectionAssert.AreEqual(new[] { pairs[0].Options[1] }, p.Data.Perks);
        }

        [Test]
        public void SwapReturnsTheOtherOptionInPlaceAndRefusesAnUnpickedId()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var p = Leveled("warrior", pairs.Max(pr => pr.Level));
            Perks.Pick(p, pairs[0].Options[0]);
            Perks.Pick(p, pairs[1].Options[1]);
            Assert.IsNull(Perks.Swap(p, pairs[0].Options[1]), "the other option is not picked");
            Assert.IsNull(Perks.Swap(p, pairs[2].Options[0]), "a pair not picked");
            Assert.IsNull(Perks.Swap(p, "no_such_perk"));
            Assert.IsNull(Perks.Swap(p, null));
            CollectionAssert.AreEqual(new[] { pairs[0].Options[0], pairs[1].Options[1] }, p.Data.Perks);
            Assert.AreEqual(pairs[0].Options[1], Perks.Swap(p, pairs[0].Options[0]));
            CollectionAssert.AreEqual(new[] { pairs[0].Options[1], pairs[1].Options[1] }, p.Data.Perks, "in place, same order");
            Assert.AreEqual(pairs[0].Options[0], Perks.Swap(p, pairs[0].Options[1]));
            CollectionAssert.AreEqual(new[] { pairs[0].Options[0], pairs[1].Options[1] }, p.Data.Perks);
            Assert.AreEqual(1, Perks.PendingCount(p), "only the third pair is still owed");
        }

        [Test]
        public void PickingAndSwappingNeverHealAndTheHpFollowsMaxHpDown()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var k = pairs.FindIndex(pr => pr.Options.Any(id => Boon(id).Kind == "hpPct"));
            Assert.GreaterOrEqual(k, 0, "a pair offers Bulwark");
            var bulwark = pairs[k].Options.First(id => Boon(id).Kind == "hpPct");
            var other = pairs[k].Options.First(id => id != bulwark);
            var p = Leveled("warrior", pairs.Max(pr => pr.Level));
            for (int i = 0; i < k; i++) Assert.IsTrue(Perks.Pick(p, pairs[i].Options[0]));
            var plainMax = p.MaxHp;

            // Hurt: picking Bulwark raises max HP and leaves HP where it was.
            p.Data.Hp = Math.Floor(plainMax / 2);
            var hurt = p.Hp;
            Assert.IsTrue(Perks.Pick(p, bulwark));
            Assert.Greater(p.MaxHp, plainMax);
            Assert.AreEqual(hurt, p.Hp, "not healed");

            // Full at the new max, then Bulwark goes away: HP follows the max down.
            p.Data.Hp = p.MaxHp;
            var withMax = p.MaxHp;
            Assert.AreEqual(other, Perks.Swap(p, bulwark));
            Assert.AreEqual(plainMax, p.MaxHp);
            Assert.Less(p.MaxHp, withMax);
            Assert.AreEqual(p.MaxHp, p.Hp, "clamped to the new max");

            // And back: the max rises, HP stays.
            p.Data.Hp = 7;
            Assert.AreEqual(bulwark, Perks.Swap(p, other));
            Assert.AreEqual(withMax, p.MaxHp);
            Assert.AreEqual(7, p.Hp, "swapping heals nothing");
        }

        // --- Save: Sanitize and the file ---

        /// <summary>The save's JSON with `edit` applied to its "player" object, read back through SaveFile.Read.</summary>
        static Player ReadBack(Player player, int version, Action<JObject> edit)
        {
            var file = JObject.Parse(SaveFile.Write(player));
            file["version"] = version;
            edit((JObject)file["player"]);
            return SaveFile.Read(file.ToString());
        }

        [Test]
        public void AnOldSaveGetsEmptyPerkAndPrizeLists()
        {
            var player = Hero("warrior", 3, None);
            var read = ReadBack(player, 21, p => { p.Remove("perks"); p.Remove("prizes"); });
            Assert.IsNotNull(read, "a v21 save still loads");
            Assert.IsNotNull(read.Data.Perks);
            Assert.IsNotNull(read.Data.Prizes);
            Assert.AreEqual(0, read.Data.Perks.Count);
            Assert.AreEqual(0, read.Data.Prizes.Count);
            Assert.AreEqual(player.Level, read.Level);
            Assert.AreEqual(player.MaxHp, read.MaxHp);
        }

        [Test]
        public void ASaveKeepsItsPerksAndPrizes()
        {
            var pairs = Db.Class("rogue").Perks.OrderBy(pr => pr.Level).ToList();
            var player = Hero("rogue", 3, None);
            player.Data.Level = pairs.Max(pr => pr.Level);
            Perks.Pick(player, pairs[0].Options[1]);
            Perks.Pick(player, pairs[1].Options[0]);
            player.Data.Prizes = new List<string> { "alpha", "beta" };
            player.RestoreFull();
            var read = SaveFile.Read(SaveFile.Write(player));
            CollectionAssert.AreEqual(player.Data.Perks, read.Data.Perks);
            CollectionAssert.AreEqual(new[] { "alpha", "beta" }, read.Data.Prizes);
            Assert.AreEqual(player.MaxHp, read.MaxHp);
            Assert.AreEqual(player.Hp, read.Hp);
        }

        [Test]
        public void ADirtyPerkListKeepsOneValidPerkPerReachedPair()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var foreign = Db.Class("mage").Perks.SelectMany(pr => pr.Options).First(id => !pairs.Any(pr => pr.Options.Contains(id)));
            var player = Hero("warrior", 3, None);
            player.Data.Level = pairs[1].Level; // the first two pairs are reached, the third is not
            var read = ReadBack(player, Db.Data.SaveVersion, p => p["perks"] = new JArray(
                pairs[0].Options[1], pairs[0].Options[0], "no_such_perk", null, 5, pairs[2].Options[0], foreign, pairs[1].Options[0], pairs[1].Options[1], pairs[1].Options[0]));
            CollectionAssert.AreEqual(new[] { pairs[0].Options[1], pairs[1].Options[0] }, read.Data.Perks, "the first listed of each reached pair, nothing else");
        }

        [Test]
        public void SanitizeDropsAPerkWhoseLevelIsNotReachedAndClampsHp()
        {
            var pairs = Db.Class("warrior").Perks.OrderBy(pr => pr.Level).ToList();
            var k = pairs.FindIndex(pr => pr.Options.Any(id => Boon(id).Kind == "hpPct"));
            var bulwark = pairs[k].Options.First(id => Boon(id).Kind == "hpPct");
            var player = Leveled("warrior", pairs[k].Level);
            player.Data.Perks = new List<string> { bulwark };
            player.RestoreFull();
            var full = player.Hp;
            // At its level the perk stays and HP stays full.
            var kept = SaveFile.Sanitize(RawData(player));
            CollectionAssert.AreEqual(new[] { bulwark }, kept.Perks);
            Assert.AreEqual(full, kept.Hp);
            // Below its level it is dropped, and HP comes down with the max.
            var raw = RawData(player);
            raw.Level = pairs[k].Level - 1;
            var cleaned = new Player(SaveFile.Sanitize(raw));
            CollectionAssert.IsEmpty(cleaned.Data.Perks);
            Assert.Less(cleaned.MaxHp, full);
            Assert.AreEqual(cleaned.MaxHp, cleaned.Hp);
        }

        [Test]
        public void PrizesLoseDuplicatesAndNulls()
        {
            var player = Hero("mage", 2, None);
            var read = ReadBack(player, Db.Data.SaveVersion, p => p["prizes"] = new JArray("a", "b", "a", null, "c", "b"));
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, read.Data.Prizes);
            var none = ReadBack(player, Db.Data.SaveVersion, p => p["prizes"] = JValue.CreateNull());
            CollectionAssert.IsEmpty(none.Data.Prizes);
        }

        // --- WorksWith ---

        static void Carry(Player p, params string[] skills)
        {
            p.Data.Equipment["weapon"] = null; // bare hands: no weapon special muddies the lists
            foreach (var id in skills) if (!p.KnowsSkill(id)) p.Data.Learned.Add(id);
            p.Data.Loadout = skills.ToList();
        }

        [Test]
        public void TheThreePlainKindsAlwaysWork()
        {
            var p = Hero("warrior", 3, None);
            foreach (var perk in Db.Perks().Where(x => x.Boon.Kind == "crit" || x.Boon.Kind == "opener" || x.Boon.Kind == "hpPct"))
            {
                var w = Perks.WorksWith(p, perk);
                Assert.IsTrue(w.Always, perk.Id);
                CollectionAssert.IsEmpty(w.Skills, perk.Id);
                CollectionAssert.IsEmpty(w.Items, perk.Id);
            }
            foreach (var perk in Db.Perks().Where(x => x.Boon.Kind != "crit" && x.Boon.Kind != "opener" && x.Boon.Kind != "hpPct"))
                Assert.IsFalse(Perks.WorksWith(p, perk).Always, perk.Id);
        }

        [Test]
        public void AStatusPerkWorksWithTheCarriedSkillsThatPutItOn()
        {
            var perk = Db.Perk("armor_breaker");
            Assert.AreEqual("expose", perk.Boon.Status);
            Assert.IsTrue(Db.Skill("sunder").Applies.Any(a => a.Status == "expose" && !a.Self));
            Assert.IsFalse(Db.Skill("heavy_strike").Applies?.Any(a => a.Status == "expose") ?? false);

            var p = Hero("warrior", 3, None);
            Carry(p, "heavy_strike");
            var without = Perks.WorksWith(p, perk);
            Assert.IsFalse(without.Always);
            CollectionAssert.IsEmpty(without.Skills);
            CollectionAssert.IsEmpty(without.Items);

            Carry(p, "heavy_strike", "sunder");
            CollectionAssert.AreEqual(new[] { "sunder" }, Perks.WorksWith(p, perk).Skills);

            // A skill that is known but not carried doesn't count.
            Carry(p, "heavy_strike");
            p.Data.Learned.Add("sunder");
            CollectionAssert.IsEmpty(Perks.WorksWith(p, perk).Skills);
        }

        [Test]
        public void AChanceOddsPerkOnlyCountsSkillsWhoseRollIsNotSure()
        {
            var perk = Db.Perk("biting_cold");
            Assert.AreEqual("applyChance", perk.Boon.Kind);
            Assert.Less(Db.Skill("frost_lance").Applies.First(a => a.Status == "chill").Chance ?? 1, 1);
            var p = Hero("mage", 3, None);
            Carry(p, "light_bolt", "frost_lance");
            CollectionAssert.AreEqual(new[] { "frost_lance" }, Perks.WorksWith(p, perk).Skills);
            // The same status as a turns perk: a sure application counts for turns but not for odds.
            var sure = new PerkDef { Id = "t", Name = "t", Boon = new BoonDef { Kind = "applyChance", Status = "expose", Add = 0.1 } };
            Carry(p, "sunder");
            CollectionAssert.IsEmpty(Perks.WorksWith(p, sure).Skills, "Sunder's Expose is a sure roll: odds can't help");
            var turns = new PerkDef { Id = "t2", Name = "t2", Boon = new BoonDef { Kind = "statusTurns", Status = "expose", Add = 1 } };
            CollectionAssert.AreEqual(new[] { "sunder" }, Perks.WorksWith(p, turns).Skills);
        }

        [Test]
        public void AStatusPerkWorksWithTheWeaponWhoseSpecialPutsItOn()
        {
            var weapon = Db.Data.Items.First(i => i.Type == "weapon" && i.Proc?.Applies != null && i.Proc.Applies.Any(a => !a.Self && a.Status == "chill"));
            var perk = Db.Perk("lingering_frost");
            var p = Hero("mage", 3, None);
            Carry(p, "light_bolt");
            CollectionAssert.IsEmpty(Perks.WorksWith(p, perk).Items);
            var gear = p.MakeGear(weapon.Id);
            p.Data.Gear.Add(gear);
            Assert.IsTrue(p.Equip(gear.Uid, "weapon"));
            Assert.AreEqual(weapon.Id, p.Weapon.Id);
            CollectionAssert.AreEqual(new[] { weapon.Id }, Perks.WorksWith(p, perk).Items);
            // A weapon that puts on something else doesn't count.
            Assert.IsEmpty(Perks.WorksWith(p, Db.Perk("armor_breaker")).Items);
        }

        [Test]
        public void ARingWithTheSamePayoffStatusCountsWornButNotInTheBag()
        {
            var perk = Db.Perk("opportunist");
            Assert.AreEqual("poison", perk.Boon.Status);
            var p = Hero("rogue", 3, None);
            Carry(p, "heavy_strike");
            var ring = p.MakeGear("viper_ring");
            p.Data.Gear.Add(ring);
            CollectionAssert.IsEmpty(Perks.WorksWith(p, perk).Items, "in the bag");
            Assert.IsTrue(p.Equip(ring.Uid, "ring1"));
            CollectionAssert.AreEqual(new[] { "viper_ring" }, Perks.WorksWith(p, perk).Items);
            // A ring of another status doesn't.
            var other = p.MakeGear("cinder_ring");
            p.Data.Gear.Add(other);
            Assert.IsTrue(p.Equip(other.Uid, "ring2"));
            CollectionAssert.AreEqual(new[] { "viper_ring" }, Perks.WorksWith(p, perk).Items);
            // A payoff perk also lists the carried skills that put the status on.
            Carry(p, "gas_shot");
            CollectionAssert.AreEqual(new[] { "gas_shot" }, Perks.WorksWith(p, perk).Skills);
        }

        [Test]
        public void ComboAndHealPerksWorkWithTheSkillsTheyNeed()
        {
            var p = Hero("warrior", 3, None);
            var momentum = Db.Perk("momentum");
            Carry(p, "heavy_strike", "skull_splitter");
            Assert.IsNotNull(Db.Skill("skull_splitter").Payoff);
            CollectionAssert.AreEqual(new[] { "skull_splitter" }, Perks.WorksWith(p, momentum).Skills);
            Carry(p, "heavy_strike");
            CollectionAssert.IsEmpty(Perks.WorksWith(p, momentum).Skills);

            var breath = Db.Perk("deep_breath");
            Carry(p, "heavy_strike", "second_wind", "bloodlust", "war_cry");
            CollectionAssert.AreEquivalent(new[] { "second_wind", "bloodlust" }, Perks.WorksWith(p, breath).Skills, "a heal skill and a lifesteal skill");
            var rogue = Hero("rogue", 3, None);
            Carry(rogue, "twin_cut", "bandage");
            CollectionAssert.AreEqual(new[] { "bandage" }, Perks.WorksWith(rogue, breath).Skills);
            // A skill that puts Regen on the hero counts, a heavy hit doesn't.
            Carry(rogue, "twin_cut", "water_knives");
            Assert.IsTrue(Db.Skill("water_knives").Applies.Any(a => a.Self && a.Status == "regen"));
            CollectionAssert.AreEqual(new[] { "water_knives" }, Perks.WorksWith(rogue, breath).Skills);
        }

        [Test]
        public void ADotPerkWorksWithSkillsThatPutADotOnTheEnemy()
        {
            var perk = Db.Perk("toxic");
            var p = Hero("rogue", 3, None);
            Carry(p, "twin_cut", "gas_shot");
            CollectionAssert.AreEqual(new[] { "gas_shot" }, Perks.WorksWith(p, perk).Skills);
            Carry(p, "twin_cut");
            CollectionAssert.IsEmpty(Perks.WorksWith(p, perk).Skills);
        }

        // --- Line ---

        /// <summary>Every status with a tick that a skill or a weapon special puts on an enemy (a second, independent reading of the data).</summary>
        static List<string> HeroDotNames()
        {
            var applies = Db.Data.Skills.Where(s => s.Applies != null).SelectMany(s => s.Applies)
                .Concat(Db.Data.Items.Where(i => i.Type == "weapon" && i.Proc?.Applies != null).SelectMany(i => i.Proc.Applies));
            var puts = new HashSet<string>(applies.Where(a => !a.Self).Select(a => a.Status));
            return Db.Data.Statuses.Where(s => s.Dot != null && puts.Contains(s.Id)).Select(s => s.Name).ToList();
        }

        [Test]
        public void EveryPerkLineIsBuiltFromItsNumbers()
        {
            foreach (var perk in Db.Perks())
            {
                var b = perk.Boon;
                string expected;
                switch (b.Kind)
                {
                    case "payoff": expected = $"+{Pct(b.Bonus)}% damage on a target with {Db.Status(b.Status).Name}."; break;
                    case "applyChance": expected = $"+{Pct(b.Add)}% chance to apply {Db.Status(b.Status).Name}."; break;
                    case "statusTurns": expected = $"Your {Db.Status(b.Status).Name} lasts {JsMath.Str(b.Add)} turn{(b.Add == 1 ? "" : "s")} longer."; break;
                    case "dot": expected = null; break;
                    case "crit": expected = $"+{Pct(b.Add)}% crit chance."; break;
                    case "comboMp": expected = $"A COMBO hit gives back {JsMath.Str(b.Mp)} MP."; break;
                    case "opener": expected = $"Your first hit of a fight deals +{Pct(b.Bonus)}%."; break;
                    case "heal": expected = $"Your skills and Regen heal {Pct(b.Bonus)}% more."; break;
                    case "hpPct": expected = $"+{Pct(b.Pct)}% max HP."; break;
                    default: expected = "?"; break;
                }
                var line = Perks.Line(perk);
                Debug.Log($"{perk.Id}: {line}");
                if (expected != null) Assert.AreEqual(expected, line, perk.Id);
                else
                {
                    var names = HeroDotNames();
                    var list = names.Count < 2 ? string.Join("", names) : string.Join(", ", names.Take(names.Count - 1)) + " and " + names.Last();
                    Assert.AreEqual($"Your {list} deal {Pct(b.Bonus)}% more.", line, perk.Id);
                }
            }
        }

        [Test]
        public void TheDotLineNamesOnlyTheDotsTheHeroCanPutOnAnEnemy()
        {
            var perk = Db.Data.Perks.First(x => x.Boon.Kind == "dot");
            var line = Perks.Line(perk);
            var heroDots = HeroDotNames();
            Assert.Greater(heroDots.Count, 1);
            foreach (var name in heroDots) StringAssert.Contains(name, line);
            // Statuses with a tick that only monsters use stay out of it.
            var monsterOnly = Db.Data.Statuses.Where(s => s.Dot != null && !heroDots.Contains(s.Name)).Select(s => s.Name).ToList();
            Assert.Greater(monsterOnly.Count, 0, "the data has monster-only ticks to leave out");
            foreach (var name in monsterOnly) StringAssert.DoesNotContain(name, line);
            // Data order, joined with commas and "and".
            var order = heroDots.Select(n => line.IndexOf(n, StringComparison.Ordinal)).ToList();
            CollectionAssert.AreEqual(order.OrderBy(i => i).ToList(), order);
            StringAssert.Contains(" and " + heroDots.Last(), line);
            StringAssert.StartsWith("Your " + heroDots[0], line);
            // The skill list and weapon list drive it: a status only a monster applies is not named, and Perks.DotStatuses agrees.
            CollectionAssert.AreEqual(heroDots, Perks.DotStatuses());
            foreach (var s in Db.Data.Statuses.Where(s => s.Dot != null && !heroDots.Contains(s.Name)))
            {
                Assert.IsFalse(Db.Data.Skills.Any(k => k.Applies != null && k.Applies.Any(a => a.Status == s.Id && !a.Self)), s.Id);
                Assert.IsFalse(Db.Data.Items.Any(i => i.Type == "weapon" && i.Proc?.Applies != null && i.Proc.Applies.Any(a => a.Status == s.Id && !a.Self)), s.Id);
            }
        }
    }
}
