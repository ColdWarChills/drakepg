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
    /// Level skills arrive as books, one at a time (save v23; Rules/Books.cs): a new hero knows one skill, a level hands
    /// over one book, the next waits for the last to be read and Balance.Books.LevelWait won fights, old saves keep their
    /// skills, a level book is never sold, and a new skill's glow only shows when pressing it is worth it. The same cases
    /// as scripts/level_books_check.ts.
    /// </summary>
    public class LevelBookTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(string cls, int level)
        {
            var p = Player.CreateNew("Books", cls);
            while (p.Level < level) p.AddXp(Player.XpToNext(p.Level));
            return p;
        }

        static string Book(string id) => Books.BookId(id);
        static int Wait => Db.B.Books.LevelWait;
        static List<string> Known(Player p) => p.KnownSkills.Select(s => s.Id).ToList();

        static void Wins(Player p, int n)
        {
            for (int i = 0; i < n; i++) Books.FightOver(p, "victory");
        }

        [Test]
        public void ANewHeroKnowsOneSkill([Values("warrior", "mage", "rogue")] string cls)
        {
            var p = Player.CreateNew("Books", cls);
            Assert.AreEqual(1, Known(p).Count, string.Join(", ", Known(p)));
            Assert.AreEqual(Db.Class(cls).Skills.First(s => s.Level == 1).SkillId, Known(p)[0]);
            Assert.IsNull(Books.HandOverLevelBook(p), "a book at level 1");
            Assert.AreEqual(Known(p), p.Data.Loadout, "the one skill is carried");
        }

        [Test]
        public void ALevelHandsOverOneBook()
        {
            var p = Hero("warrior", 2);
            CollectionAssert.AreEqual(new[] { "heavy_strike" }, Known(p), "a level no longer teaches the skill");
            var s = Books.HandOverLevelBook(p);
            Assert.AreEqual("second_wind", s?.Id);
            Assert.AreEqual(1, p.CountItem(Book("second_wind")));
            Assert.IsNull(Books.HandOverLevelBook(p), "a second book while one is unread");
            Assert.AreEqual("ok", Books.ReadBook(p, Book("second_wind")));
            Assert.IsTrue(p.KnowsSkill("second_wind"));
            Assert.AreEqual(0, p.CountItem(Book("second_wind")), "the book is used up");
            Assert.AreEqual(Wait, p.Data.BookWait);
            Assert.IsNull(Books.HandOverLevelBook(p), "not handed out twice");
        }

        [Test]
        public void TwoSkillsOfOneLevelComeOneAfterTheOther([Values("mage", "rogue")] string cls)
        {
            var p = Hero(cls, 2);
            var two = Db.Class(cls).Skills.Where(s => s.Level == 2).Select(s => s.SkillId).ToList();
            Assert.AreEqual(2, two.Count);
            Assert.AreEqual(two[0], Books.HandOverLevelBook(p)?.Id);
            Books.ReadBook(p, Book(two[0]));
            foreach (var state in new[] { "defeat", "fled", "escaped" }) Books.FightOver(p, state);
            Assert.AreEqual(Wait, p.Data.BookWait, "only won fights count");
            Wins(p, Wait - 1);
            Assert.IsNull(Books.LevelBookDue(p), "before the wait is over");
            Wins(p, 1);
            Assert.AreEqual(two[1], Books.HandOverLevelBook(p)?.Id);
        }

        [Test]
        public void AnUnreadBookBlocksTheNext()
        {
            var p = Hero("warrior", 4);
            Books.LearnLevelSkills(p, 2);
            Assert.AreEqual("war_cry", Books.HandOverLevelBook(p)?.Id, "Lv 3 before Lv 4");
            Wins(p, 10);
            Assert.IsNull(Books.LevelBookDue(p), "an unread book in the bag");
            p.RemoveItem(Book("war_cry"));
            p.Data.Bank.Items.Add(new InventoryEntry { ItemId = Book("war_cry"), Qty = 1 });
            Assert.IsNull(Books.LevelBookDue(p), "an unread book in the bank");
            StringAssert.Contains("bank", Books.Spellbook(p).First(e => e.Skill.Id == "war_cry").Sources[0]);
            p.Data.Bank.Items.Clear();
            p.AddItem(Book("war_cry"));
            Books.ReadBook(p, Book("war_cry"));
            StringAssert.Contains("more won fight", Books.Spellbook(p).First(e => e.Skill.Id == "skull_splitter").Sources[0]);
            Wins(p, Wait);
            Assert.AreEqual("skull_splitter", Books.HandOverLevelBook(p)?.Id);
            StringAssert.Contains("in your bag", Books.Spellbook(p).First(e => e.Skill.Id == "skull_splitter").Sources[0]);
            Assert.AreEqual("Level 6", Books.Spellbook(p).First(e => e.Skill.Id == "sunder").Sources[0], "a later level skill's hint says its level");
        }

        [Test]
        public void ALevelBookIsNeverSold()
        {
            var p = Hero("warrior", 2);
            Books.HandOverLevelBook(p);
            var gold = p.Gold;
            Assert.AreEqual(0, p.SellItem(Book("second_wind")));
            Assert.AreEqual(1, p.CountItem(Book("second_wind")));
            Assert.AreEqual(gold, p.Gold);
            Assert.IsTrue(Player.IsLevelBook(Book("second_wind")));
            Assert.IsFalse(Player.IsLevelBook(Book("heavy_strike")), "the level 1 skill has no book");
            Assert.IsFalse(Player.IsLevelBook("book_fire_strike"), "a shop book is not a level book");
        }

        [Test]
        public void AnOldSaveKeepsItsSkills()
        {
            // What a v22 mage at level 3 looked like: level skills known by level, Learned only the books read.
            var p = Hero("mage", 3);
            var data = JObject.Parse(JsonConvert.SerializeObject(p.Data, Json.Settings));
            data.Remove("bookWait");
            data["learned"] = new JArray("fire_bolt");
            var loadout = new[] { "light_bolt", "ember_bolt", "mend", "frost_lance", "fire_bolt" };
            data["loadout"] = new JArray(loadout);
            data["seen"] = new JArray(loadout.Select(id => "skill:" + id));
            var back = SaveFile.Read(new JObject { ["version"] = 22, ["savedAt"] = 0, ["player"] = data }.ToString());
            Assert.IsNotNull(back);
            CollectionAssert.AreEqual(loadout, Known(back), "known skills and their order");
            CollectionAssert.AreEqual(loadout, back.Data.Loadout);
            Assert.IsNull(Books.LevelBookDue(back), "a book for a skill it knows");
            Assert.AreEqual(0, back.Data.BookWait);
        }

        [Test]
        public void AChapterStartHasReadTheLevelBooks()
        {
            var p = Player.CreateNew("Books", "rogue");
            DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == 3));
            foreach (var s in Db.Class("rogue").Skills.Where(s => s.Level <= p.Level)) Assert.IsTrue(p.KnowsSkill(s.SkillId), s.SkillId);
            Assert.AreEqual("known", Books.CanRead(p, Db.Skill("flurry")));
        }

        [Test]
        public void ALevelBookReadsOnlyFromItsLevel([Values("warrior", "mage", "rogue")] string cls)
        {
            foreach (var s in Db.Class(cls).Skills.Where(s => s.Level > 1))
            {
                Assert.AreEqual("level", Books.CanRead(Hero(cls, s.Level - 1), Db.Skill(s.SkillId)), $"{s.SkillId} below level {s.Level}");
                Assert.AreEqual("ok", Books.CanRead(Hero(cls, s.Level), Db.Skill(s.SkillId)), $"{s.SkillId} at level {s.Level}");
                Assert.AreEqual(s.Level, Books.ReadLevelOf(Db.Skill(s.SkillId)), s.SkillId);
            }
        }

        [Test]
        public void TheGlowOnlyInvitesAPressWorthMaking()
        {
            // A warrior who just read Second Wind (a heal) and War Cry (a buff), both carried and fresh.
            var p = Hero("warrior", 3);
            Books.LearnLevelSkills(p);
            p.Data.Loadout = new List<string> { "heavy_strike", "second_wind", "war_cry" };
            p.Data.FreshSkills = new List<string> { "heavy_strike", "second_wind", "war_cry" };
            p.RestoreFull();
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(5));
            Assert.IsTrue(Books.GlowsNow(b, Db.Skill("heavy_strike")), "a damage skill at once");
            Assert.IsFalse(Books.GlowsNow(b, Db.Skill("second_wind")), "a heal at full HP");
            Assert.IsTrue(Books.GlowsNow(b, Db.Skill("war_cry")), "a buff on the first turn");
            p.Data.Hp = p.MaxHp * 0.6;
            Assert.IsFalse(Books.GlowsNow(b, Db.Skill("second_wind")), "a heal above half HP");
            p.Data.Hp = p.MaxHp * 0.4;
            Assert.IsTrue(Books.GlowsNow(b, Db.Skill("second_wind")), "a heal under half HP");
            b.Defend();
            if (!b.IsOver)
                Assert.IsFalse(Books.GlowsNow(b, Db.Skill("war_cry")), "a buff after the first turn");
            p.Data.Mp = 0;
            Assert.IsFalse(Books.GlowsNow(b, Db.Skill("heavy_strike")), "no MP: no glow");
            p.Data.FreshSkills.Clear();
            p.RestoreFull();
            p.Data.Hp = p.MaxHp * 0.4;
            Assert.IsFalse(Books.GlowsNow(b, Db.Skill("second_wind")), "pressed once: no glow");
        }
    }
}
