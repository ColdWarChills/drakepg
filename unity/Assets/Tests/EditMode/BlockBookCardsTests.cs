using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// A block hero's level books and the pick of three (docs/BOOKS_SPEC.md 5, 6; Rules/Books.cs, Rules/BlockBooks.cs):
    /// only the level books that give a block book come (the mage's first is Frost Lance at 3), the old fight keeps its
    /// cards; a story boss gives a pick on its first defeat only; an earned pick is owed (a key in Prizes) until a book is
    /// kept; with no book left a pick gives the monster's gold once more; the books page says where each book comes from.
    /// </summary>
    public sealed class BlockBookCardsTests
    {
        string json;

        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static Player Hero(string cls, int level)
        {
            var p = Player.CreateNew("Cards", cls);
            LevelTo(p, level);
            return p;
        }

        static void LevelTo(Player p, int level)
        {
            while (p.Level < level) p.AddXp(Player.XpToNext(p.Level));
        }

        static MonsterDef Elite() => Monsters.MakeElite(Db.Monster("thornback_boar"), Db.Data.Affixes[0].Id);

        [Test] public void TheMagesFirstLevelCardIsFrostLance()
        {
            var mage = Hero("mage", 2);
            Assert.IsNull(Books.HandOverLevelBook(mage, blocks: true), "Ember Bolt and Mend bring no card");
            Assert.AreEqual(0, mage.CountItem(Books.BookId("ember_bolt")));
            LevelTo(mage, 3);
            Assert.AreEqual("frost_lance", Books.HandOverLevelBook(mage, blocks: true)?.Id);
            Assert.AreEqual("frost", BlockBooks.LevelBlock(mage, "frost_lance")?.Id);
            Assert.AreEqual("ok", Books.ReadBook(mage, Books.BookId("frost_lance")));
            Assert.IsTrue(BlockBooks.Owns(mage, "frost"), "read: the book is his");
            Assert.IsTrue(BlockBooks.Owns(mage, "icestorm"));
            // The old fight keeps its cards: Ember Bolt first.
            Assert.AreEqual("ember_bolt", Books.HandOverLevelBook(Hero("mage", 3))?.Id);
        }

        [Test] public void EachClassGetsOnlyTheLevelBooksThatGiveABlockBook()
        {
            var expected = new Dictionary<string, string[]>
            {
                ["warrior"] = new[] { "sunder" },
                ["mage"] = new[] { "frost_lance", "spark_chain" },
                ["rogue"] = new[] { "bandage", "assassinate" },
            };
            foreach (var kv in expected)
            {
                var p = Hero(kv.Key, 10);
                var given = new List<string>();
                for (var s = Books.HandOverLevelBook(p, true); s != null; s = Books.HandOverLevelBook(p, true))
                {
                    given.Add(s.Id);
                    Assert.AreEqual("ok", Books.ReadBook(p, Books.BookId(s.Id)), s.Id);
                    for (int i = 0; i < Db.B.Books.LevelWait; i++) Books.FightOver(p, "victory");
                }
                CollectionAssert.AreEqual(kv.Value, given, kv.Key);
            }
            // A book he kept from a pick brings no level card.
            var rogue = Player.CreateNew("Cards", "rogue");
            BlockBooks.Take(rogue, "bandage");
            LevelTo(rogue, 2);
            Assert.IsNull(Books.HandOverLevelBook(rogue, true));
        }

        [Test] public void AStoryBossGivesAPickOnItsFirstDefeatOnly()
        {
            var boss = Db.Monster("thornheart");
            Assert.IsTrue(BlockBooks.PickDue(boss, "thornheart_hollow", true));
            Assert.IsFalse(BlockBooks.PickDue(boss, "thornheart_hollow", false), "a rematch");
            Assert.IsFalse(BlockBooks.PickDue(Monsters.MakeHeroic(boss), "thornheart_hollow", true), "a Heroic rematch");
            Assert.IsTrue(BlockBooks.PickDue(Elite(), "thornwood_path", false), "every Elite");
        }

        [Test] public void AnEarnedPickIsOwedUntilABookIsKept()
        {
            var rogue = Player.CreateNew("Cards", "rogue");
            var key = BlockBooks.Owe(rogue, BlockBooks.PickGold(Elite()));
            // He leaves the game on the pick: the save keeps it owed.
            var back = SaveFile.Read(SaveFile.Write(rogue));
            Assert.AreEqual(key, BlockBooks.Owed(back));
            var second = BlockBooks.Owe(back, 5);
            Assert.AreNotEqual(key, second, "two owed picks stay apart");
            Assert.AreEqual(key, BlockBooks.Owed(back), "the oldest first");
            BlockBooks.Take(back, BlockBooks.Roll(back, new Mulberry32(3))[0].Id);
            BlockBooks.Paid(back, key);
            Assert.AreEqual(second, BlockBooks.Owed(back));
            BlockBooks.Paid(back, second);
            Assert.IsNull(BlockBooks.Owed(SaveFile.Read(SaveFile.Write(back))));
        }

        [Test] public void WithNoBookLeftAPickGivesTheMonstersGoldOnceMore()
        {
            var elite = Elite();
            var mid = (elite.Gold[0] + elite.Gold[1]) / 2;
            Assert.AreEqual(JsMath.Round(mid * Db.Data.Blocks.PickGold), BlockBooks.PickGold(elite));
            Assert.Greater(BlockBooks.PickGold(Db.Monster("thornheart")), BlockBooks.PickGold(elite), "a boss gives more");
            var rogue = Player.CreateNew("Cards", "rogue");
            var key = BlockBooks.Owe(rogue, BlockBooks.PickGold(elite));
            Assert.AreEqual(BlockBooks.PickGold(elite), BlockBooks.OwedGold(key));
            var gold = rogue.Gold;
            BlockBooks.GiveGold(rogue, BlockBooks.OwedGold(key));
            Assert.AreEqual(gold + BlockBooks.PickGold(elite), rogue.Gold);
        }

        [Test] public void TheBooksPageSaysWhereABookComesFrom()
        {
            string Source(string cls, string id) => BlockBooks.Source(Player.CreateNew("Cards", cls), BlockBooks.Find(cls, id));
            StringAssert.Contains("Level 6", Source("warrior", "sunder"));
            StringAssert.Contains("Level 3", Source("mage", "frost"));
            StringAssert.Contains("Level 5", Source("mage", "spark"));
            StringAssert.Contains("Level 2", Source("rogue", "bandage"));
            StringAssert.Contains("Heroic", Source("rogue", "death_mark"));
            StringAssert.Contains("Frost", Source("mage", "icestorm"));
            StringAssert.Contains("pick of three", Source("warrior", "warbreaker"));
            // The six new books: the sure sources that exist today, Rend only from a pick.
            StringAssert.Contains("Bogmother", Source("warrior", "iron_skin"));
            StringAssert.Contains("Heroic", Source("mage", "shadow_hex"));
            StringAssert.Contains("Stormcoil", Source("mage", "tidal_wave"));
            StringAssert.Contains("Snowmaw", Source("rogue", "hemorrhage"));
            StringAssert.Contains("Level 5", Source("rogue", "assassinate"));
            StringAssert.Contains("pick of three", Source("warrior", "rend"));
            Assert.AreEqual("iron_skin", BlockBooks.GivenBy("warrior", "iron_skin")?.Id);
            Assert.AreEqual("tidal_wave", BlockBooks.GivenBy("mage", "tidal_wave")?.Id);
        }

        [Test] public void TheNextBookHintNamesOnlyABlockHerosCards()
        {
            var mage = Hero("mage", 1);
            Assert.AreEqual("Level 3: Frost book", Hub.NextSkill(mage, true));
            Assert.AreEqual("Level 2: Staff Bolt book", Hub.NextSkill(mage), "the old fight's hint as before");
            LevelTo(mage, 3);
            Assert.AreEqual("Frost book: soon", Hub.NextSkill(mage, true));
            Books.HandOverLevelBook(mage, true);
            Assert.AreEqual("Unread book: Frost Lance", Hub.NextSkill(mage, true));
            Books.ReadBook(mage, Books.BookId("frost_lance"));
            Assert.AreEqual("Level 5: Spark book", Hub.NextSkill(mage, true));
            // Every card read: no hint.
            var warrior = Hero("warrior", 10);
            Books.HandOverLevelBook(warrior, true);
            Books.ReadBook(warrior, Books.BookId("sunder"));
            Assert.IsNull(Hub.NextSkill(warrior, true));
        }

        [Test] public void APickHoldsBackWhatASureSourceGivesThisChapter()
        {
            var mage = Player.CreateNew("Cards", "mage");
            // Chapter 1: the Thornheart's Meteor and the level books up to its level (Frost at 3, Spark at 5).
            CollectionAssert.IsSubsetOf(new[] { "meteor", "frost", "spark" }, BlockBooks.HeldBack(mage).ToList());
            var offered = BlockBooks.Offered(mage).Select(b => b.Id).ToList();
            CollectionAssert.DoesNotContain(offered, "meteor");
            CollectionAssert.DoesNotContain(offered, "frost");
            CollectionAssert.Contains(offered, "tidal_wave", "the Stormcoil is chapter 2");
            for (int i = 0; i < 20; i++)
                Assert.IsTrue(BlockBooks.Roll(mage, new Mulberry32((uint)i)).All(b => offered.Contains(b.Id)));
            // The Thornheart beaten: chapter 2 holds the Stormcoil's Tidal Wave; Meteor may come in a pick now.
            mage.Data.Quests["heart_of_thorns"] = new QuestState { Status = "done" };
            CollectionAssert.Contains(BlockBooks.HeldBack(mage).ToList(), "tidal_wave");
            CollectionAssert.DoesNotContain(BlockBooks.HeldBack(mage).ToList(), "meteor");
            // Held back is still his to keep from a pick the pool rolled before (Take checks the pool only).
            Assert.IsTrue(BlockBooks.Take(mage, "tidal_wave"));
        }
    }
}
