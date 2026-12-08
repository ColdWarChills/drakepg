using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The small fixes of 2026-12-08 (tidy 1): the quick bar's hovers say what a slot does and why it is off; the
    /// spellbook's button names the skill in hand, opens on "Yours" for another hero, and its "Not found yet" hints use the
    /// sheet's words.
    /// </summary>
    public class TidyTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(string cls = "mage", int chapter = 2)
        {
            var p = Player.CreateNew("Tidy", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            return p;
        }

        static string[] Body((string title, string body) tip) => tip.body.Split('\n');

        // --- The quick bar's hovers ---

        [Test]
        public void APotionsHoverSaysWhatItDoesThenWhyItIsOff()
        {
            var p = Hero();
            p.Data.Inventory.Clear();
            p.AddItem("health_potion", 3);
            p.AddItem("mana_potion", 2);
            var heal = Db.Item("health_potion").Description;
            p.Data.Hp = p.MaxHp;
            var tip = RoomScreen.PotionTipText(p, "1");
            Assert.AreEqual("Health Potion · Key 1", tip.title, "its name and its key, no count");
            CollectionAssert.AreEqual(new[] { heal, "Your HP is full." }, Body(tip), "what it does first, even with HP full");
            p.Data.Hp = 5;
            CollectionAssert.AreEqual(new[] { heal }, Body(RoomScreen.PotionTipText(p, "1")), "usable: just what it does");
            p.Data.Inventory.Clear();
            tip = RoomScreen.PotionTipText(p, "1");
            Assert.AreEqual("Health Potion · Key 1", tip.title);
            CollectionAssert.AreEqual(new[] { heal, "None left. Shops sell them." }, Body(tip));
            // Mana: the same shape.
            p.AddItem("mana_potion", 1);
            p.Data.Mp = p.MaxMp;
            tip = RoomScreen.ManaTipText(p, "2");
            Assert.AreEqual("Mana Potion · Key 2", tip.title);
            CollectionAssert.AreEqual(new[] { Db.Item("mana_potion").Description, "Your MP is full." }, Body(tip));
        }

        [Test]
        public void TheRecallAndDashHoversSayWhatTheyDo()
        {
            var p = Hero("warrior", 1);
            p.Data.Inventory.RemoveAll(e => e.ItemId == Travel.RecallScroll);
            p.Data.LastTown = null;
            var tip = RoomScreen.RecallTipText(p, "road_1", "3");
            Assert.AreEqual("Recall Scroll · Key 3", tip.title);
            Assert.AreEqual(2, Body(tip).Length);
            Assert.AreEqual("Back to the last town you visited, one way.", Body(tip)[0]);
            Assert.AreEqual(Travel.RecallCheck(p, "road_1").reason, Body(tip)[1], "why not: the rule's own words");
            // A town known and a scroll in the bag, away from it: just where it takes you.
            p.Data.LastTown = "brindlemoor";
            p.AddItem(Travel.RecallScroll, 1);
            var away = Db.Data.Rooms.First(r => r.Id != "brindlemoor").Id;
            CollectionAssert.AreEqual(new[] { $"Back to {Db.Room("brindlemoor").Name}, one way." }, Body(RoomScreen.RecallTipText(p, away, "3")));
            // In that town: still what it does, then why not.
            Assert.AreEqual(2, Body(RoomScreen.RecallTipText(p, "brindlemoor", "3")).Length);
            var dash = RoomScreen.DashTipText(null, "Space");
            Assert.AreEqual("Dash · Key Space", dash.title);
            Assert.AreEqual(1, Body(dash).Length);
            StringAssert.StartsWith("A quick burst", dash.body);
        }

        // --- The spellbook ---

        [Test]
        public void TheButtonNamesTheSkillInHandOnOneLine()
        {
            Assert.AreEqual("Expose Weakness", SpellbookPanel.ShortName("Expose Weakness"), "today's longest name stays whole");
            Assert.LessOrEqual(SpellbookPanel.ShortName("A Very Long Made Up Skill Name").Length, SpellbookPanel.ButtonNameMax);
            foreach (var s in Db.Data.Skills)
                Assert.AreEqual(s.Name, SpellbookPanel.ShortName(s.Name), s.Id + ": no skill of today is cut");
            Assert.AreEqual(17, SpellbookPanel.ButtonFont("Swap with Expose Weakness"), "a long label steps the font down");
            Assert.AreEqual(19, SpellbookPanel.ButtonFont("Pick up"));
            Assert.LessOrEqual(("Swap with " + SpellbookPanel.ShortName("A Very Long Made Up Skill Name")).Length, 25);
        }

        [Test]
        public void TheBookOpensOnYoursForAnotherHero()
        {
            var a = Hero();
            var b = Hero();
            Assert.AreEqual("yours", SpellbookPanel.OpeningTab(a));
            SpellbookPanel.RememberTab(a, "missing");
            Assert.AreEqual("missing", SpellbookPanel.OpeningTab(a), "the same hero: the tab he left");
            Assert.AreEqual("yours", SpellbookPanel.OpeningTab(b), "another (new or loaded) hero: Yours");
            Assert.AreEqual("yours", SpellbookPanel.OpeningTab(a), "and back: Yours again");
        }

        [Test]
        public void ALevelSkillsHintUsesTheSheetsWords()
        {
            var p = Hero("mage", 1);
            var entry = Books.Spellbook(p).First(e => e.Group == "level" && !e.Known && e.Level > p.Level);
            var lines = SpellbookPanel.HintLines(entry);
            Assert.AreEqual($"Level {entry.Level}: {entry.Skill.Name} book", lines[0]);
            Assert.AreEqual(1, lines.Count);
            // The first tab's next-book line says the same for the next one.
            var next = Books.Spellbook(p).Where(e => e.Group == "level" && !e.Known && e.Level > 1).OrderBy(e => e.Level).First();
            Assert.AreEqual(Hub.NextSkill(p), SpellbookPanel.HintLines(next)[0]);
            // Its book in the bag: said on a second line.
            p.Data.Level = entry.Level;
            p.AddItem(Books.BookId(entry.Skill.Id), 1);
            var held = Books.Spellbook(p).First(e => e.Skill.Id == entry.Skill.Id && e.Group == "level");
            CollectionAssert.AreEqual(new[] { $"Level {entry.Level}: {entry.Skill.Name} book", "· Its book is in your bag" }, SpellbookPanel.HintLines(held));
        }

        [Test]
        public void ABookWithNoSourceYetSaysItPlainly()
        {
            var lines = Books.BookSources("cataclysm");
            CollectionAssert.AreEqual(new[] { "A class quest at level 20" }, lines);
            foreach (var s in Db.Data.Skills)
                foreach (var src in Books.BookSources(s.Id))
                    StringAssert.DoesNotContain("(later)", src, s.Id);
        }
    }
}
