using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The first armor lines are sets (his note 8, 2026-12-07; src/data/sets.ts `leather`, `apprentice`): 0, 1, 2 and all
    /// pieces give what the set says, the item card's count and lit lines are the rules' (ItemUi.SetCard), and two copies of
    /// a ring or a spare weapon never count twice. The TypeScript side gives the same totals (golden: the chapter 2 heroes
    /// wear the full lines).
    /// </summary>
    public class FirstSetTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static readonly string[] Leather = { "leather_cap", "leather_gloves", "leather_armor", "leather_leggings", "leather_boots" };
        static readonly string[] Apprentice = { "apprentice_hood", "apprentice_wraps", "apprentice_trousers", "apprentice_robe", "apprentice_slippers" };

        static void Wear(Player p, string id, string slot = null)
        {
            var g = p.MakeGear(id);
            p.Data.Gear.Add(g);
            Assert.IsTrue(p.Equip(g.Uid, slot), "equip " + id);
        }

        static Player Hero(string cls, string[] pieces, int count)
        {
            var p = Player.CreateNew("Check", cls);
            foreach (var id in pieces.Take(count)) Wear(p, id);
            p.RestoreFull();
            return p;
        }

        [Test]
        public void EveryPieceNamesItsSetAndTheSetListsIt()
        {
            foreach (var (set, ids) in new[] { ("leather", Leather), ("apprentice", Apprentice) })
            {
                Assert.AreEqual(5, Db.Set(set).Pieces.Count, set);
                foreach (var id in ids)
                {
                    Assert.AreEqual(set, Db.Item(id).Set, id);
                    Assert.Contains(id, Db.Set(set).Pieces, id);
                    Assert.AreEqual(set, Sets.SetOfItem(id)?.Id, id);
                }
            }
        }

        [Test]
        public void LeatherGivesHpAtTwoAndCritAtFour()
        {
            var bare = Hero("warrior", Leather, 0);
            // The pieces' own lines (defense, END) aside, the set's part is what the totals say.
            for (int n = 0; n <= 5; n++)
            {
                var p = Hero("warrior", Leather, n);
                var t = p.SetBonus;
                Assert.AreEqual(n >= 2 ? 4 : 0, t.HpPct, $"{n} pieces: Max HP %");
                Assert.AreEqual(n >= 4 ? 3 : 0, t.Crit, $"{n} pieces: crit");
                Assert.AreEqual(0, t.DamagePct, $"{n} pieces: damage");
                Assert.AreEqual(Sets.ActiveSetBonuses(p.Data.Equipment).Count, n >= 4 ? 2 : n >= 2 ? 1 : 0, $"{n} pieces: bonuses on");
            }
            // In the hero's numbers: crit +3 points with four pieces over three; Max HP 4% over one piece (Leather Armor's END counts in both).
            var three = Hero("rogue", Leather, 3);
            var four = Hero("rogue", Leather, 4);
            Assert.AreEqual(0.03, four.CritChance - three.CritChance, 1e-9);
            var one = Hero("warrior", Leather, 1);
            var two = Hero("warrior", Leather, 2);
            double Lines(Player h) => h.WornPieces.Where(x => x.def.IsArmor).Sum(x => Items.LineBonus(x.def, "hp", x.gear.Rolls));
            Assert.AreEqual(JsMath.Round((40 + two.Level * 10 + two.Stats.End * 4) * (1 + 0.04 + Lines(two))), two.MaxHp, "two pieces: +4% Max HP");
            Assert.AreEqual(JsMath.Round((40 + one.Level * 10 + one.Stats.End * 4) * (1 + Lines(one))), one.MaxHp, "one piece: no bonus");
            Assert.AreEqual(bare.MaxHp, Hero("warrior", Leather, 0).MaxHp);
        }

        [Test]
        public void ApprenticeGivesIntAtTwoAndDamageAtFour()
        {
            for (int n = 0; n <= 5; n++)
            {
                var p = Hero("mage", Apprentice, n);
                var t = p.SetBonus;
                Assert.AreEqual(n >= 2 ? 2 : 0, t.Stats.TryGetValue("int", out var i) ? i : 0, $"{n} pieces: INT");
                Assert.AreEqual(n >= 4 ? 4 : 0, t.DamagePct, $"{n} pieces: damage");
                Assert.AreEqual(n >= 4 ? 0.04 : 0, p.DamageBonus, 1e-9, $"{n} pieces: damage bonus");
            }
            // Two pieces: +2 INT, so +4 Max MP (hood and wraps carry no INT of their own).
            var one = Hero("mage", Apprentice, 1);
            var two = Hero("mage", Apprentice, 2);
            Assert.AreEqual(one.Stats.Int + 2, two.Stats.Int);
            Assert.AreEqual(one.MaxMp + 4, two.MaxMp);
        }

        [Test]
        public void TheCardCountsAndLightsWhatTheRulesDo()
        {
            for (int n = 0; n <= 5; n++)
            {
                var p = Hero("mage", Apprentice, n);
                var card = ItemUi.SetCard("apprentice_slippers", p.Data.Equipment);
                var count = Sets.SetCounts(p.Data.Equipment).Where(x => x.id == "apprentice").Select(x => x.count).FirstOrDefault();
                Assert.AreEqual(n, count);
                StringAssert.Contains($"({n}/5)", card.Title, $"{n} pieces");
                var active = Sets.ActiveSetBonuses(p.Data.Equipment);
                var bonusLines = card.Lines.Skip(1).ToList();
                Assert.AreEqual(2, bonusLines.Count);
                for (int k = 0; k < 2; k++)
                    Assert.AreEqual(active.Any(a => a.set.Id == "apprentice" && a.bonus.Pieces == Db.Set("apprentice").Bonuses[k].Pieces), bonusLines[k].On, $"{n} pieces, bonus {k}");
            }
            // A piece he does not own (the shop's card) says the same as the bag's.
            var shopper = Hero("warrior", Leather, 2);
            var shopCard = ItemUi.SetCard("leather_boots", shopper.Data.Equipment);
            StringAssert.Contains("Leather set (2/5)", shopCard.Title);
            Assert.IsTrue(shopCard.Lines[1].On);
            Assert.IsFalse(shopCard.Lines[2].On);
            // And the compare line names the bonus a piece would switch on.
            var three = Hero("warrior", Leather, 3);
            var lines = ItemUi.SetCompareLines(three.Data.Equipment, "boots", new Gear { Uid = "", ItemId = "leather_boots", Rolls = new System.Collections.Generic.Dictionary<string, double>() });
            Assert.IsTrue(lines.Any(l => l.Tone == "good" && l.Text.StartsWith("Leather (4)")), string.Join(" | ", lines.Select(l => l.Text)));
        }

        [Test]
        public void TwoRingsOrASpareWeaponNeverCountTwice()
        {
            var p = Player.CreateNew("Check", "warrior");
            Wear(p, "thornwarden_band", "ring1");
            Wear(p, "thornwarden_band", "ring2");
            Assert.AreEqual(1, Sets.SetCounts(p.Data.Equipment).Single(x => x.id == "thornwarden").count, "two copies of one ring: one piece");
            Assert.AreEqual(0, Sets.ActiveSetBonuses(p.Data.Equipment).Count);
            // A spare weapon in the spare slot: weapons are never set pieces, and the count is the same as without it.
            Wear(p, "leather_cap");
            var before = Sets.SetCounts(p.Data.Equipment).ToList();
            Wear(p, "iron_sword", "spare");
            CollectionAssert.AreEqual(before, Sets.SetCounts(p.Data.Equipment).ToList());
            // Two copies of one leather piece (bag + worn) count once: only what is worn counts.
            var g = p.MakeGear("leather_cap");
            p.Data.Gear.Add(g);
            Assert.AreEqual(1, Sets.SetCounts(p.Data.Equipment).Single(x => x.id == "leather").count);
        }
    }
}
