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
    /// Named finds (ItemDef.Boons, Prizes.cs, Tower milestones): six one-of-a-kind rings and necklaces whose boon reaches the
    /// Player readers only while worn, scales with Power like a ring's payoff, and is taken once per hero from a chest
    /// or the Spire. No size is written here: every number is read from Db, so tuning src/data/equipment.ts breaks nothing.
    /// </summary>
    public class PrizeTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static readonly string[] Six = { "thornbite_charm", "leech_pearl", "ventglass_pendant", "blightthorn_ring", "stormcallers_loop", "echo_pendant" };

        // --- Helpers ---

        static Player Hero(string cls = "warrior", int chapter = 3, string[] skills = null, params string[] perks)
        {
            var p = Player.CreateNew("Prize", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (skills != null)
            {
                foreach (var id in skills) if (!p.KnowsSkill(id)) p.Data.Learned.Add(id);
                p.Data.Loadout = skills.ToList();
            }
            p.Data.Perks = perks.ToList();
            p.RestoreFull();
            return p;
        }

        /// <summary>The piece in the bag, at this Power roll.</summary>
        static Gear Bag(Player p, string id, double power = 0)
        {
            var gear = p.MakeGear(id, new GearTraits { Rolls = new Dictionary<string, double> { ["power"] = power } });
            p.Data.Gear.Add(gear);
            return gear;
        }

        static string SlotOf(string id) => Db.Item(id).Slot == "necklace" ? "necklace" : "ring1";

        /// <summary>The piece worn (ring1 or the necklace slot, or `slot`).</summary>
        static Gear Wear(Player p, string id, double power = 0, string slot = null)
        {
            var gear = Bag(p, id, power);
            Assert.IsTrue(p.Equip(gear.Uid, slot ?? SlotOf(id)), id);
            return gear;
        }

        static BoonDef BoonOf(string id) => Db.Item(id).Boons[0];

        /// <summary>The number a boon is written with.</summary>
        static double Number(BoonDef b)
        {
            switch (b.Kind)
            {
                case "payoff": case "dot": case "opener": case "heal": return b.Bonus;
                case "applyChance": case "statusTurns": case "crit": return b.Add;
                case "comboMp": return b.Mp;
                default: return b.Pct;
            }
        }

        /// <summary>The Player reader that names this boon's kind (a status boon read at a status the pieces count for).</summary>
        static double Read(Player p, BoonDef b, string status = "chill")
        {
            switch (b.Kind)
            {
                case "opener": return p.Opener;
                case "heal": return p.HealBonus;
                case "dot": return p.DotBonus;
                case "comboMp": return p.ComboMp;
                case "applyChance": return p.ApplyBonus(status);
                case "statusTurns": return p.TurnsBonus(status);
                default: throw new Exception(b.Kind);
            }
        }

        static bool IsWholeNumber(BoonDef b) => b.Kind == "statusTurns" || b.Kind == "comboMp";

        static string Pct(double x) => JsMath.Str(JsMath.Round(x * 100));

        static void FillBag(Player p)
        {
            while (p.FreeSlots > 0) p.Data.Gear.Add(p.MakeGear("leather_cap"));
        }

        /// <summary>A fight with a monster that cannot die, and `status` on it from the start if asked (put on by the monster, so no piece touches it).</summary>
        static Battle Fight(Player p, string monsterId, uint seed, string status = null)
        {
            var m = Db.Monster(monsterId).Clone();
            if (status != null) m.Tower = new TowerFight { Starts = new List<Apply> { new Apply { Status = status, Turns = 5, Self = true } } };
            var b = new Battle(p, m, new Mulberry32(seed));
            b.Enemy.MaxHp = b.Enemy.Hp = 1e7;
            return b;
        }

        static List<BattleEvent> StatusOn(IEnumerable<BattleEvent> events, string status) =>
            events.Where(e => e.Kind == "status" && e.Target == "enemy" && e.Status == status).ToList();

        // --- The data ---

        [Test]
        public void TheSixPiecesCarryOneBoonAndSitInTheirSlotAndTier()
        {
            var expected = new Dictionary<string, (string slot, int tier, string kind)>
            {
                ["thornbite_charm"] = ("necklace", 1, "opener"),
                ["leech_pearl"] = ("ring", 2, "heal"),
                ["ventglass_pendant"] = ("necklace", 3, "statusTurns"),
                ["blightthorn_ring"] = ("ring", 1, "dot"),
                ["stormcallers_loop"] = ("ring", 3, "applyChance"),
                ["echo_pendant"] = ("necklace", 3, "comboMp"),
            };
            Assert.AreEqual(Six.Length, expected.Count);
            foreach (var id in Six)
            {
                var def = Db.Item(id);
                Assert.IsTrue(def.IsAccessory, id);
                Assert.AreEqual(expected[id].slot, def.Slot, id);
                Assert.AreEqual(expected[id].tier, def.Tier, id);
                Assert.AreEqual(1, def.Boons.Count, id);
                Assert.AreEqual(expected[id].kind, def.Boons[0].Kind, id);
                Assert.Greater(Number(def.Boons[0]), 0, id);
                // A plain piece of its tier (HP or Endurance, no main stat) plus the boon: never a status ring.
                Assert.IsNull(def.Payoff, id);
                Assert.IsTrue(def.Resists == null || def.Resists.Count == 0, id + " resists");
                Assert.IsNull(def.Set, id);
            }
        }

        [Test]
        public void AnyIsOnlyForApplyChanceAndStatusTurnsAndTheTwoPiecesUseIt()
        {
            foreach (var item in Db.Data.Items.Where(i => i.Boons != null))
                foreach (var b in item.Boons.Where(b => b.Status == "any")) CollectionAssert.Contains(new[] { "applyChance", "statusTurns" }, b.Kind, item.Id);
            Assert.AreEqual("any", BoonOf("ventglass_pendant").Status);
            Assert.AreEqual("any", BoonOf("stormcallers_loop").Status);
            foreach (var perk in Db.Perks()) Assert.AreNotEqual("any", perk.Boon.Status, perk.Id);
        }

        [Test]
        public void TheSixAreInNoShopNoLootTableNoRecipeAndNoSet()
        {
            foreach (var room in Db.Data.Rooms)
                foreach (var npc in room.Npcs)
                    foreach (var id in npc.Role?.Stock ?? new List<string>()) CollectionAssert.DoesNotContain(Six, id, $"{room.Id}/{npc.Id}");
            foreach (var table in Db.Data.LootTables)
                foreach (var entries in table.Tiers.Values)
                    foreach (var e in entries) CollectionAssert.DoesNotContain(Six, e.ItemId, table.Id);
            foreach (var r in Db.Data.Recipes) CollectionAssert.DoesNotContain(Six, r.Result, r.Id);
            foreach (var s in Db.Data.Sets) foreach (var id in s.Pieces) CollectionAssert.DoesNotContain(Six, id, s.Id);
        }

        // --- Worn or not ---

        [Test]
        public void ABoonReachesItsReaderOnlyWhileThePieceIsWorn()
        {
            foreach (var id in Six)
            {
                var b = BoonOf(id);
                var p = Hero();
                var gear = Bag(p, id);
                Assert.AreEqual(0, Read(p, b), 1e-12, id + " in the bag");
                // The spare slot is for a second weapon: a piece written there anyway counts for nothing.
                p.Data.Gear.Remove(gear);
                p.Data.Equipment["spare"] = gear;
                Assert.AreEqual(0, Read(p, b), 1e-12, id + " in the spare slot");
                p.Data.Equipment["spare"] = null;
                p.Data.Gear.Add(gear);
                Assert.IsTrue(p.Equip(gear.Uid, SlotOf(id)));
                Assert.AreEqual(Number(b), Read(p, b), 1e-12, id + " worn");
                Assert.IsTrue(p.Unequip(SlotOf(id)));
                Assert.AreEqual(0, Read(p, b), 1e-12, id + " taken off");
            }
        }

        [Test]
        public void EachPieceIsReadByItsOwnReaderOnly()
        {
            var plain = Hero();
            foreach (var id in Six)
            {
                var p = Hero();
                Wear(p, id);
                var b = BoonOf(id);
                foreach (var other in Six.Where(o => o != id).Select(BoonOf))
                    if (other.Kind != b.Kind) Assert.AreEqual(0, Read(p, other), 1e-12, $"{id} must not feed the {other.Kind} reader");
                // A piece carries its tier's plain HP or Endurance, so max HP is the plain hero's or more.
                Assert.GreaterOrEqual(p.MaxHp, plain.MaxHp, id + ": max HP");
                Assert.AreEqual(plain.CritBonus, p.CritBonus, 1e-12, id + ": crit");
                Assert.AreEqual(0, p.PerkPayoff("poison"), id + ": payoff");
                Assert.AreEqual(0, p.GearPayoff("poison"), id + ": status ring payoff");
            }
        }

        [Test]
        public void APieceAndAPerkOfTheSameKindAdd()
        {
            var pairs = new[]
            {
                ("thornbite_charm", "first_blood"),
                ("echo_pendant", "momentum"),
                ("ventglass_pendant", "armor_breaker"),
                ("blightthorn_ring", "toxic"),
                ("stormcallers_loop", "biting_cold"),
                ("leech_pearl", "deep_breath"),
            };
            foreach (var (piece, perk) in pairs)
            {
                var pb = BoonOf(piece);
                var kb = Db.Perk(perk).Boon;
                Assert.AreEqual(pb.Kind, kb.Kind, $"{piece} and {perk} are the same kind");
                var status = kb.Status ?? "chill";
                var both = Hero("warrior", 3, null, perk);
                Wear(both, piece);
                var perkOnly = Hero("warrior", 3, null, perk);
                var pieceOnly = Hero("warrior", 3, null);
                Wear(pieceOnly, piece);
                Assert.AreEqual(Number(kb), Read(perkOnly, kb, status), 1e-12, perk);
                Assert.AreEqual(Number(pb), Read(pieceOnly, pb, status), 1e-12, piece);
                Assert.AreEqual(Number(pb) + Number(kb), Read(both, pb, status), 1e-12, $"{piece} + {perk}");
            }
        }

        [Test]
        public void AnyCountsForEveryStatusTheHeroPutsOnAndIsNoPayoff()
        {
            var p = Hero();
            Wear(p, "stormcallers_loop");
            Wear(p, "ventglass_pendant");
            var add = Number(BoonOf("stormcallers_loop"));
            var turns = Number(BoonOf("ventglass_pendant"));
            foreach (var status in new[] { "chill", "burn", "poison", "expose", "stun", "freeze" })
            {
                Assert.AreEqual(add, p.ApplyBonus(status), 1e-12, status);
                Assert.AreEqual(turns, p.TurnsBonus(status), 1e-12, status);
            }
            foreach (var status in new[] { "chill", "poison" })
            {
                Assert.AreEqual(0, p.PerkPayoff(status));
                Assert.AreEqual(0, p.GearPayoff(status));
            }
        }

        [Test]
        public void PowerOneHundredScalesThePercentBoonsAndLeavesTheWholeNumbersAlone()
        {
            foreach (var id in Six)
            {
                var b = BoonOf(id);
                var zero = Hero();
                Wear(zero, id, 0);
                var full = Hero();
                var gear = Wear(full, id, 100);
                var read0 = Read(zero, b);
                var read100 = Read(full, b);
                if (IsWholeNumber(b))
                {
                    Assert.AreEqual(Number(b), read0, 1e-12, id);
                    Assert.AreEqual(read0, read100, 1e-12, id + ": turns and MP don't grow");
                }
                else
                {
                    Assert.AreEqual(Items.AccessoryValue(Number(b) * 100, gear) / 100, read100, 1e-12, id);
                    Assert.Greater(read100, read0, id + ": Power 100 is more");
                }
            }
        }

        [Test]
        public void ASigilScalesAPercentBoonToo()
        {
            var p = Hero();
            var gear = Wear(p, "leech_pearl");
            gear.Sigil = "dawn";
            Assert.AreEqual(Items.AccessoryValue(Number(BoonOf("leech_pearl")) * 100, gear) / 100, p.HealBonus, 1e-12);
            Assert.Greater(p.HealBonus, Number(BoonOf("leech_pearl")));
        }

        // --- The lines ---

        static string ExpectedLine(BoonDef b)
        {
            switch (b.Kind)
            {
                case "opener": return $"Your first hit of a fight deals +{Pct(b.Bonus)}%.";
                case "heal": return $"Your skills and Regen heal {Pct(b.Bonus)}% more.";
                case "applyChance": return $"+{Pct(b.Add)}% chance to apply your statuses.";
                case "statusTurns": return $"Statuses you put on an enemy last {JsMath.Str(b.Add)} turn{(b.Add == 1 ? "" : "s")} longer.";
                case "comboMp": return $"A COMBO hit gives back {JsMath.Str(b.Mp)} MP.";
                default: return null;
            }
        }

        [Test]
        public void TheBoonLinesOfAllSixAreBuiltFromTheData()
        {
            foreach (var id in Six)
            {
                var def = Db.Item(id);
                var lines = Perks.GearBoonLines(def);
                Assert.AreEqual(1, lines.Count, id);
                var b = def.Boons[0];
                var expected = ExpectedLine(b);
                if (expected != null) Assert.AreEqual(expected, lines[0], id);
                else
                {
                    // The dot line names the ticks the hero can put on an enemy.
                    Assert.AreEqual("dot", b.Kind);
                    StringAssert.StartsWith("Your ", lines[0]);
                    StringAssert.EndsWith($" deal {Pct(b.Bonus)}% more.", lines[0]);
                    foreach (var name in Perks.DotStatuses()) StringAssert.Contains(name, lines[0]);
                }
                Debug.Log($"{def.Name}: {lines[0]}");
            }
        }

        [Test]
        public void AWornPiecesLineIsBuiltFromTheScaledBoonAndAFreshOneFromTheWrittenBoon()
        {
            foreach (var id in Six)
            {
                var def = Db.Item(id);
                var gear = new GearTraits { Rolls = new Dictionary<string, double> { ["power"] = 100 } };
                var scaled = Perks.ScaleBoon(def.Boons[0], gear);
                Assert.AreEqual(Perks.BoonLine(scaled), Perks.GearBoonLines(def, gear)[0], id);
                Debug.Log($"{def.Name} at Power 100: {Perks.GearBoonLines(def, gear)[0]}");
                Assert.AreEqual(Perks.BoonLine(def.Boons[0]), Perks.GearBoonLines(def)[0], id + " as written");
                Assert.AreEqual(Perks.BoonLine(def.Boons[0]), Perks.GearBoonLines(def, new GearTraits())[0], id + " at Power 0");
                if (IsWholeNumber(def.Boons[0])) Assert.AreEqual(Perks.BoonLine(def.Boons[0]), Perks.GearBoonLines(def, gear)[0], id + ": turns and MP stay");
                else Assert.AreNotEqual(Perks.BoonLine(def.Boons[0]), Perks.GearBoonLines(def, gear)[0], id + ": the number grows");
            }
            Assert.IsEmpty(Perks.GearBoonLines(Db.Item("copper_band")));
            Assert.IsEmpty(Perks.GearBoonLines(Db.Item("iron_sword")));
        }

        [Test]
        public void TheAnyLinesReadPluralAndSingularAndPerksKeepTheirText()
        {
            Assert.AreEqual("Statuses you put on an enemy last 1 turn longer.", Perks.BoonLine(new BoonDef { Kind = "statusTurns", Status = "any", Add = 1 }));
            Assert.AreEqual("Statuses you put on an enemy last 2 turns longer.", Perks.BoonLine(new BoonDef { Kind = "statusTurns", Status = "any", Add = 2 }));
            Assert.AreEqual("+15% chance to apply your statuses.", Perks.BoonLine(new BoonDef { Kind = "applyChance", Status = "any", Add = 0.15 }));
            foreach (var perk in Db.Perks()) Assert.AreEqual(Perks.BoonLine(perk.Boon), Perks.Line(perk), perk.Id);
        }

        // --- Never for the monster ---

        [Test]
        public void NoPieceEverHelpsTheMonsterOrHurtsTheHeroInAFightHeNeverStarted()
        {
            // The hero only Defends, so only the monster acts: every event must match the same fight without the pieces.
            var sets = new[]
            {
                new[] { "stormcallers_loop", "blightthorn_ring", "ventglass_pendant" },
                new[] { "leech_pearl", "thornbite_charm" },
                new[] { "echo_pendant" },
            };
            int monsters = 0, statusHits = 0;
            foreach (var m in Db.Data.Monsters)
            {
                var puts = m.Attacks.Any(a => a.Applies != null && a.Applies.Any(x => !x.Self));
                foreach (var set in sets)
                    for (uint seed = 1; seed <= 2; seed++)
                    {
                        // The same pieces with their boons taken out of the data: the plain numbers (HP, Endurance) stay, only the boons differ.
                        var kept = set.ToDictionary(id => id, id => Db.Item(id).Boons);
                        var plainTurns = new List<string>();
                        double plainHp;
                        try
                        {
                            foreach (var id in set) Db.Item(id).Boons = null;
                            var bare = Hero();
                            foreach (var id in set) Wear(bare, id, 100, id == "blightthorn_ring" ? "ring2" : null);
                            var plain = new Battle(bare, m, new Mulberry32(seed));
                            for (int turn = 0; turn < 8 && !plain.IsOver; turn++) plainTurns.Add(string.Join("|", plain.Defend().Select(e => e.ToString())));
                            plainHp = plain.Player.Hp;
                        }
                        finally
                        {
                            foreach (var id in set) Db.Item(id).Boons = kept[id];
                        }
                        var dressed = Hero();
                        foreach (var id in set) Wear(dressed, id, 100, id == "blightthorn_ring" ? "ring2" : null);
                        Assert.Greater(Read(dressed, BoonOf(set[0])), 0, set[0] + ": the boons are back");
                        var withPieces = new Battle(dressed, m, new Mulberry32(seed));
                        for (int turn = 0; turn < plainTurns.Count; turn++)
                        {
                            Assert.IsFalse(withPieces.IsOver, $"{m.Id} {set[0]} seed {seed} turn {turn}: still going");
                            var a = withPieces.Defend();
                            Assert.AreEqual(plainTurns[turn], string.Join("|", a.Select(e => e.ToString())), $"{m.Id} {set[0]} seed {seed} turn {turn}");
                            if (puts) statusHits += a.Count(e => e.Kind == "status" && e.Target == "player");
                        }
                        Assert.AreEqual(plainHp, withPieces.Player.Hp, 1e-9, $"{m.Id} seed {seed}: HP");
                    }
                monsters++;
            }
            Assert.Greater(monsters, 20);
            Assert.Greater(statusHits, 10, "monsters put statuses on the hero in this test");
        }

        // --- In a fight ---

        [Test]
        public void ThornbiteCharmGivesTheOpenerOnTheFirstLandedHitOnly()
        {
            var bonus = Number(BoonOf("thornbite_charm"));
            int firsts = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                var hero = Hero("warrior", 2);
                Wear(hero, "thornbite_charm");
                var b = Fight(hero, "mossling", seed);
                Assert.AreEqual(bonus, b.OpenerNow, 1e-12);
                var plain = Fight(Hero("warrior", 2), "mossling", seed);
                Assert.AreEqual(0, plain.OpenerNow);
                bool seen = false;
                for (int turn = 0; turn < 3 && !b.IsOver; turn++)
                    foreach (var e in b.Attack().Where(e => e.Source == "player" && e.Kind == "hit" && !e.Absorbed && e.Effect != "immune"))
                    {
                        Assert.AreEqual(!seen, e.Opener, $"seed {seed}: only the first landed hit");
                        if (!seen) firsts++;
                        seen = true;
                    }
            }
            Assert.Greater(firsts, 40);
        }

        [Test]
        public void EchoPendantGivesMpBackOnAComboHitAndMomentumAddsToIt()
        {
            var skill = Db.Skill("twin_cut");
            var mp = Number(BoonOf("echo_pendant"));
            var both = mp + Number(Db.Perk("momentum").Boon);
            int combos = 0;
            for (uint seed = 1; seed <= 120; seed++)
            {
                var worn = Hero("rogue", 2, new[] { "twin_cut" });
                Wear(worn, "echo_pendant");
                worn.RestoreFull();
                var plain = Fight(Hero("rogue", 2, new[] { "twin_cut" }), "mossling", seed, skill.Payoff.Status);
                var b = Fight(worn, "mossling", seed, skill.Payoff.Status);
                var ea = b.UseSkill("twin_cut");
                var eb = plain.UseSkill("twin_cut");
                var boons = ea.Where(e => e.Kind == "boon").ToList();
                Assert.AreEqual(0, eb.Count(e => e.Kind == "boon"));
                if (ea.Any(e => e.Kind == "hit" && e.Payoff != null))
                {
                    Assert.AreEqual(1, boons.Count, $"seed {seed}");
                    Assert.AreEqual(Math.Min(mp, skill.MpCost), boons[0].Mp, 1e-9, $"seed {seed}");
                    combos++;
                }
                else Assert.AreEqual(0, boons.Count, $"seed {seed}: no COMBO, no MP");
                // The hits are the same either way.
                Assert.AreEqual(string.Join("|", eb.Select(e => e.ToString())), string.Join("|", ea.Where(e => e.Kind != "boon").Select(e => e.ToString())), $"seed {seed}");
            }
            Assert.Greater(combos, 40);
            var hero = Hero("rogue", 2, new[] { "twin_cut" }, "momentum");
            Wear(hero, "echo_pendant");
            Assert.AreEqual(both, hero.ComboMp, 1e-12);
        }

        [Test]
        public void VentGlassLengthensEveryStatusTheHeroPutsOn()
        {
            var add = (int)Number(BoonOf("ventglass_pendant"));
            foreach (var (cls, skillId) in new[] { ("warrior", "sunder"), ("mage", "frost_lance"), ("rogue", "gas_shot") })
            {
                var skill = Db.Skill(skillId);
                int seen = 0;
                for (uint seed = 1; seed <= 60; seed++)
                {
                    var worn = Hero(cls, 3, new[] { skillId });
                    Wear(worn, "ventglass_pendant");
                    var a = Fight(worn, "mossling", seed);
                    var b = Fight(Hero(cls, 3, new[] { skillId }), "mossling", seed);
                    a.UseSkill(skillId);
                    b.UseSkill(skillId);
                    foreach (var apply in skill.Applies.Where(x => !x.Self))
                    {
                        var sa = a.Statuses("enemy").FirstOrDefault(s => s.Def.Id == apply.Status);
                        var sb = b.Statuses("enemy").FirstOrDefault(s => s.Def.Id == apply.Status);
                        Assert.AreEqual(sb == null, sa == null, $"{skillId} seed {seed}: the same status lands");
                        if (sb == null) continue;
                        Assert.AreEqual(sb.Turns + add, sa.Turns, $"{skillId} {apply.Status} seed {seed}");
                        seen++;
                    }
                }
                Assert.Greater(seen, 15, skillId);
            }
        }

        [Test]
        public void StormcallersLoopMakesEveryChancyStatusLandMoreOften()
        {
            var add = Number(BoonOf("stormcallers_loop"));
            foreach (var (cls, skillId) in new[] { ("mage", "frost_lance"), ("warrior", "fire_strike") })
            {
                var skill = Db.Skill(skillId);
                var apply = skill.Applies.First(x => !x.Self);
                var chance = apply.Chance ?? 1;
                Assert.Less(chance, 1, skillId);
                int hit = 0, plainLanded = 0, loopLanded = 0;
                for (uint seed = 1; seed <= 600; seed++)
                {
                    var worn = Hero(cls, 3, new[] { skillId });
                    Wear(worn, "stormcallers_loop");
                    var a = Fight(worn, "mossling", seed);
                    var b = Fight(Hero(cls, 3, new[] { skillId }), "mossling", seed);
                    var ea = a.UseSkill(skillId);
                    var eb = b.UseSkill(skillId);
                    bool la = StatusOn(ea, apply.Status).Count > 0, lb = StatusOn(eb, apply.Status).Count > 0;
                    if (lb) Assert.IsTrue(la, $"{skillId} seed {seed}: landed without the loop, not with it");
                    if (eb.Any(e => e.Kind == "hit" && e.Source == "player"))
                    {
                        hit++;
                        if (la) loopLanded++;
                        if (lb) plainLanded++;
                    }
                }
                Assert.Greater(hit, 300, skillId);
                Assert.Greater(loopLanded, plainLanded, skillId);
                Assert.AreEqual(Math.Min(1, chance + add), loopLanded / (double)hit, 0.08, skillId);
            }
        }

        // --- Prizes: chests ---

        [Test]
        public void TheThreeRoomsCarryTheirPrize()
        {
            var expected = new Dictionary<string, string>
            {
                ["bramble_hideout"] = "thornbite_charm",
                ["eel_pools"] = "leech_pearl",
                ["steamvent_caves"] = "ventglass_pendant",
            };
            foreach (var kv in expected)
            {
                var room = Db.Room(kv.Key);
                Assert.AreEqual(kv.Value, room.Chest.Prize, kv.Key);
                Assert.IsTrue(Db.Item(kv.Value).IsAccessory);
            }
            // Those three and no other room.
            CollectionAssert.AreEquivalent(expected.Keys, Db.Data.Rooms.Where(r => r.Chest?.Prize != null).Select(r => r.Id).ToList());
            // The books the first two chests hold stay.
            Assert.IsNotNull(Db.Room("bramble_hideout").Chest.Book);
            Assert.IsNotNull(Db.Room("eel_pools").Chest.Book);
        }

        [Test]
        public void ChestPrizeIsOfferedUntilItIsTakenAndEachRoomIsItsOwn()
        {
            var p = Hero();
            var room = Db.Room("bramble_hideout");
            var other = Db.Room("eel_pools");
            var plainRoom = Db.Data.Rooms.First(r => r.Chest?.Prize == null);
            Assert.AreEqual(room.Chest.Prize, Prizes.ChestPrize(p, room));
            Assert.AreEqual(other.Chest.Prize, Prizes.ChestPrize(p, other));
            Assert.IsNull(Prizes.ChestPrize(p, plainRoom), "a room without a chest prize");
            // Asking records nothing.
            Assert.AreEqual(room.Chest.Prize, Prizes.ChestPrize(p, room));
            CollectionAssert.IsEmpty(p.Data.Prizes);
            Assert.IsTrue(p.Receive(new ItemGrant { ItemId = room.Chest.Prize }));
            Prizes.TakeChestPrize(p, room);
            Assert.IsNull(Prizes.ChestPrize(p, room));
            CollectionAssert.AreEqual(new[] { "chest:bramble_hideout" }, p.Data.Prizes);
            Assert.AreEqual(other.Chest.Prize, Prizes.ChestPrize(p, other), "the other chests are untouched");
            // Taking twice records once; a room with no prize records nothing.
            Prizes.TakeChestPrize(p, room);
            Prizes.TakeChestPrize(p, plainRoom);
            Assert.AreEqual(1, p.Data.Prizes.Count);
            // The key is the hero's, not the session's: a save keeps it.
            var back = SaveFile.Read(SaveFile.Write(p));
            Assert.IsNull(Prizes.ChestPrize(back, room));
        }

        [Test]
        public void APrizeIsGrantedLikeShopGear()
        {
            var p = Hero();
            foreach (var id in Six) Assert.IsTrue(p.Receive(new ItemGrant { ItemId = id }), id);
            foreach (var gear in p.Data.Gear.Where(g => Six.Contains(g.ItemId)))
            {
                Assert.IsTrue(gear.Rolls == null || gear.Rolls.Count == 0 || gear.Rolls.Values.All(v => v == 0), gear.ItemId + " rolls");
                Assert.IsNull(gear.Sigil, gear.ItemId);
                Assert.IsTrue(gear.Mods == null || gear.Mods.Count == 0, gear.ItemId + " mods");
            }
        }

        // --- Prizes: the Spire ---

        static Player Climber(int best)
        {
            var p = Hero();
            p.Data.Tower.Best = best;
            return p;
        }

        [Test]
        public void TheMilestonesAreTheSixFloorsAndTheirPrizes()
        {
            var m = Db.Data.Milestones;
            CollectionAssert.AreEqual(new[] { 5, 10, 15, 20, 25, 30 }, m.Select(x => x.Floor).ToList());
            CollectionAssert.AreEqual(new[] { "blightthorn_ring", "stormcallers_loop", "echo_pendant" }, m.Where(x => x.ItemId != null).Select(x => x.ItemId).ToList());
            foreach (var x in m) Assert.IsTrue((x.ItemId != null) ^ (x.Anchors.HasValue && x.Anchors.Value > 0), $"floor {x.Floor}: a piece or stones");
            Assert.AreEqual(5, m.First(x => x.ItemId == "blightthorn_ring").Floor);
            Assert.IsNull(Tower.Milestone(4));
            Assert.AreEqual("blightthorn_ring", Tower.Milestone(5).ItemId);
        }

        [Test]
        public void ClearingFloor5PaysTheRingOnceAndRecordsTheKey()
        {
            var p = Climber(4);
            var rng = new Mulberry32(1);
            var clear = Tower.ClearFloor(p, 5, rng);
            Assert.AreEqual(Tower.Milestone(5).ItemId, clear.Prize);
            Assert.IsNull(clear.Anchors);
            Assert.AreEqual(1, p.CountItem(clear.Prize));
            CollectionAssert.AreEqual(new[] { "spire:5" }, p.Data.Prizes);
            CollectionAssert.IsEmpty(clear.Lost);
            // Granted like shop gear.
            var gear = p.Data.Gear.First(g => g.ItemId == clear.Prize);
            Assert.IsTrue(gear.Rolls.Count == 0 || gear.Rolls.Values.All(v => v == 0));
            Assert.IsNull(gear.Sigil);
            // A repeat clear pays nothing at all.
            var marks = p.Data.Tower.Marks;
            var gearCount = p.Data.Gear.Count;
            Assert.IsNull(Tower.ClearFloor(p, 5, rng));
            Assert.AreEqual(marks, p.Data.Tower.Marks);
            Assert.AreEqual(gearCount, p.Data.Gear.Count);
            Assert.AreEqual(1, p.CountItem(clear.Prize));
            Assert.AreEqual(1, p.Data.Prizes.Count);
        }

        [Test]
        public void AFloorWithoutAMilestonePaysNoPrize()
        {
            var p = Climber(3);
            var clear = Tower.ClearFloor(p, 4, new Mulberry32(1));
            Assert.IsNull(clear.Prize);
            Assert.IsNull(clear.Anchors);
            CollectionAssert.IsEmpty(p.Data.Prizes);
            // Left out of the JSON like the TypeScript's undefined, so the golden clears match.
            var json = JObject.Parse(JsonConvert.SerializeObject(clear, Json.Settings));
            Assert.IsNull(json["prize"]);
            Assert.IsNull(json["anchors"]);
        }

        [Test]
        public void ClearingFloor10PaysAnchorStonesOnceAndRecordsTheKey()
        {
            var p = Climber(9);
            var rng = new Mulberry32(2);
            var stones = Tower.Milestone(10).Anchors.Value;
            var before = p.CountItem(Rework.AnchorStone);
            var clear = Tower.ClearFloor(p, 10, rng);
            Assert.AreEqual(stones, clear.Anchors);
            Assert.IsNull(clear.Prize);
            Assert.AreEqual(before + stones, p.CountItem(Rework.AnchorStone));
            CollectionAssert.AreEqual(new[] { "spire:10" }, p.Data.Prizes);
            Assert.IsNull(Tower.ClearFloor(p, 10, rng));
            Assert.AreEqual(before + stones, p.CountItem(Rework.AnchorStone), "a repeat pays nothing");
            // Stones are a material: a full bag never holds them back.
            var full = Climber(9);
            FillBag(full);
            var c2 = Tower.ClearFloor(full, 10, new Mulberry32(3));
            Assert.AreEqual(stones, c2.Anchors);
            Assert.AreEqual(stones, full.CountItem(Rework.AnchorStone));
            CollectionAssert.Contains(full.Data.Prizes, "spire:10");
        }

        [Test]
        public void ClearingFloor15PaysTheSecondRing()
        {
            var p = Climber(14);
            var clear = Tower.ClearFloor(p, 15, new Mulberry32(4));
            Assert.AreEqual(Tower.Milestone(15).ItemId, clear.Prize);
            Assert.AreEqual(1, p.CountItem(clear.Prize));
            CollectionAssert.AreEqual(new[] { "spire:15" }, p.Data.Prizes);
        }

        [Test]
        public void AFullBagLeavesThePrizeOwedAndClaimOwedHandsItOverLater()
        {
            var p = Climber(4);
            FillBag(p);
            var prize = Tower.Milestone(5).ItemId;
            var clear = Tower.ClearFloor(p, 5, new Mulberry32(1));
            Assert.IsNull(clear.Prize, "nothing was handed over");
            Assert.AreEqual(1, clear.Lost.Count(g => g.ItemId == prize), "the win card can say it did not fit");
            Assert.AreEqual(0, p.CountItem(prize));
            CollectionAssert.IsEmpty(p.Data.Prizes, "the key stays out: it is still owed");
            Assert.AreEqual(5, p.Data.Tower.Best, "the floor itself still counts");
            CollectionAssert.AreEqual(new[] { 5 }, Tower.Owed(p).Select(m => m.Floor).ToList());
            // Claiming into a full bag hands nothing over and keeps it owed.
            var none = Tower.ClaimOwed(p);
            CollectionAssert.IsEmpty(none.Floors);
            CollectionAssert.AreEqual(new[] { prize }, none.Lost);
            CollectionAssert.AreEqual(new[] { 5 }, Tower.Owed(p).Select(m => m.Floor).ToList());
            // Room in the bag: handed over, key recorded, nothing owed.
            p.Data.Gear.RemoveAt(p.Data.Gear.Count - 1);
            var got = Tower.ClaimOwed(p);
            CollectionAssert.AreEqual(new[] { prize }, got.Prizes);
            CollectionAssert.AreEqual(new[] { 5 }, got.Floors);
            CollectionAssert.IsEmpty(got.Lost);
            Assert.AreEqual(1, p.CountItem(prize));
            CollectionAssert.AreEqual(new[] { "spire:5" }, p.Data.Prizes);
            CollectionAssert.IsEmpty(Tower.Owed(p));
            var again = Tower.ClaimOwed(p);
            CollectionAssert.IsEmpty(again.Floors);
            Assert.AreEqual(1, p.CountItem(prize), "claiming twice hands nothing twice");
        }

        [Test]
        public void AHeroWhoseBestIsAlready30OwesAllSixAndClaimOwedPaysThemOnce()
        {
            var p = Climber(30);
            var owed = Tower.Owed(p);
            CollectionAssert.AreEqual(new[] { 5, 10, 15, 20, 25, 30 }, owed.Select(m => m.Floor).ToList());
            var got = Tower.ClaimOwed(p);
            CollectionAssert.AreEqual(Db.Data.Milestones.Where(m => m.ItemId != null).Select(m => m.ItemId).ToList(), got.Prizes);
            Assert.AreEqual(Db.Data.Milestones.Where(m => m.Anchors.HasValue).Sum(m => m.Anchors.Value), got.Anchors);
            Assert.AreEqual(got.Anchors, p.CountItem(Rework.AnchorStone));
            foreach (var id in got.Prizes) Assert.AreEqual(1, p.CountItem(id), id);
            foreach (var m in Db.Data.Milestones) CollectionAssert.Contains(p.Data.Prizes, $"spire:{m.Floor}");
            CollectionAssert.IsEmpty(Tower.Owed(p));
            CollectionAssert.IsEmpty(Tower.ClaimOwed(p).Floors);
            // Only floors already cleared are owed.
            CollectionAssert.AreEqual(new[] { 5, 10 }, Tower.Owed(Climber(14)).Select(m => m.Floor).ToList());
            CollectionAssert.IsEmpty(Tower.Owed(Climber(4)));
            // A hero who took one before is owed the rest.
            var some = Climber(30);
            some.Data.Prizes.Add("spire:5");
            CollectionAssert.AreEqual(new[] { 10, 15, 20, 25, 30 }, Tower.Owed(some).Select(m => m.Floor).ToList());
        }

        [Test]
        public void AWholeClimbPaysEachMilestoneOnceAndLeavesNothingOwed()
        {
            var p = Hero();
            var rng = new Mulberry32(7);
            for (int f = 1; f <= Tower.LastFloor; f++) Assert.IsNotNull(Tower.ClearFloor(p, f, rng), $"floor {f}");
            Assert.AreEqual(Db.Data.Milestones.Count, p.Data.Prizes.Count);
            foreach (var m in Db.Data.Milestones.Where(m => m.ItemId != null)) Assert.AreEqual(1, p.CountItem(m.ItemId), m.ItemId);
            CollectionAssert.IsEmpty(Tower.Owed(p));
        }

        // --- Saves ---

        [Test]
        public void SanitizeKeepsTheKeysAndASavedHeroKeepsHisPieces()
        {
            var p = Hero();
            p.Data.Prizes = new List<string> { "chest:bramble_hideout", "spire:5", "chest:bramble_hideout", "spire:15" };
            Wear(p, "echo_pendant", 40);
            Bag(p, "blightthorn_ring", 10);
            var raw = JsonConvert.DeserializeObject<PlayerData>(JObject.Parse(SaveFile.Write(p))["player"].ToString(), Json.Settings);
            var clean = SaveFile.Sanitize(raw);
            CollectionAssert.AreEqual(new[] { "chest:bramble_hideout", "spire:5", "spire:15" }, clean.Prizes, "keys kept, duplicates dropped");
            var back = new Player(clean);
            Assert.AreEqual("echo_pendant", back.Data.Equipment["necklace"].ItemId);
            Assert.AreEqual(40, back.Data.Equipment["necklace"].Roll("power"));
            Assert.IsTrue(back.Data.Gear.Any(g => g.ItemId == "blightthorn_ring" && g.Roll("power") == 10));
            Assert.AreEqual(p.ComboMp, back.ComboMp, 1e-12);
            // A save through the file text keeps the keys too.
            var read = SaveFile.Read(SaveFile.Write(p));
            CollectionAssert.Contains(read.Data.Prizes, "spire:15");
        }
    }
}
