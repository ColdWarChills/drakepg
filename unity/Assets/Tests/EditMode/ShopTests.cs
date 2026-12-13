using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The shop counter (Rules/Shop.cs, playtest step 6): which pieces always ask before a right-click sale, a shop piece's
    /// mark, buying back what was sold this visit (the very same piece, the gold back to the coin), and the level-book hint
    /// the room and the Skills button show (Hub.NextSkill, Hud.NextUnlock).
    /// </summary>
    public class ShopTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        /// <summary>A warrior wearing a plain iron sword and leather cap (0%), nothing else, an empty bag.</summary>
        static Player Hero()
        {
            var p = Player.CreateNew("Shop", "warrior");
            p.Data.Gear.Clear();
            foreach (var k in p.Data.Equipment.Keys.ToList()) p.Data.Equipment[k] = null;
            p.Data.Equipment["weapon"] = p.MakeGear("iron_sword");
            p.Data.Equipment["helm"] = p.MakeGear("leather_cap");
            return p;
        }

        static Gear Bag(Player p, string itemId, double roll = 0, string sigil = null)
        {
            var g = p.MakeGear(itemId);
            foreach (var k in Items.RollKeys(Db.Item(itemId), sigil)) g.Rolls[k] = roll;
            g.Sigil = sigil;
            p.Data.Gear.Add(g);
            return g;
        }

        static string Ask(Player p, Gear g) => Shop.AlwaysAsk(p, Items.GearDef(g), g);

        [Test]
        public void PiecesThatAlwaysAsk()
        {
            var p = Hero();
            // A piece with a Sigil asks, whatever it is.
            Assert.AreEqual(Shop.Sigil, Ask(p, Bag(p, "leather_cap", 0, "dawn")));
            // Better than the worn cap: asks.
            var coif = Bag(p, "scale_coif", 60);
            Assert.IsTrue(Shop.IsBetter(p, Items.GearDef(coif), coif));
            Assert.AreEqual(Shop.Better, Ask(p, coif));
            // A skill book always asks; a potion doesn't.
            Assert.AreEqual(Shop.Book, Shop.AlwaysAsk(p, Db.Item("book_fire_strike"), null));
            Assert.IsNull(Shop.AlwaysAsk(p, Db.Item("health_potion"), null));
            // For a slot with nothing worn (no ring on): asks.
            Assert.AreEqual(Shop.Empty, Ask(p, Bag(p, "copper_band", 50)));
            // A plain piece no better than the worn one: sells at once.
            var weaker = Bag(p, "training_sword", 0);
            Assert.IsFalse(Shop.IsBetter(p, Items.GearDef(weaker), weaker));
            Assert.IsNull(Ask(p, weaker));
            var same = Bag(p, "leather_cap", 0);
            Assert.IsNull(Ask(p, same), "the same cap at the same roll is not better");
        }

        [Test]
        public void SellJunkNeverTakesAPieceThatAlwaysAsks()
        {
            var p = Hero();
            var plain = Bag(p, "training_sword", 0);
            Assert.IsNull(Ask(p, plain), "a plain sword worse than the worn one sells at once");
            var ring = Bag(p, "copper_band", 0);
            Assert.AreEqual(Shop.Empty, Ask(p, ring), "no ring worn");
            // A worn hood (defense 4 in all) and a 0% leather cap (5) in the bag: better, though Standard.
            p.Data.Equipment["helm"] = p.MakeGear("apprentice_hood");
            var cap = Bag(p, "leather_cap", 0);
            Assert.AreEqual(Shop.Better, Ask(p, cap), "a cap better than the worn hood");
            var locked = Bag(p, "training_sword", 0);
            locked.Locked = true;
            var fine = Bag(p, "training_sword", 90);
            Assert.Less(Items.Grade(Items.GearDef(ring), ring.Rolls, null), 40);
            Assert.Less(Items.Grade(Items.GearDef(cap), cap.Rolls, null), 40, "the better cap is still junk by its grade");

            var junk = Shop.Junk(p, 40);
            CollectionAssert.AreEquivalent(new[] { plain }, junk, "only the plain sword: not the ring, the better cap, the locked or the fine sword");
            foreach (var g in junk) Assert.IsNull(Ask(p, g));
        }

        [Test]
        public void BetterFollowsTheMainNumber()
        {
            var p = Hero();
            // A weapon: its average hit; the same sword rolled higher beats the worn 0% one, the worn one doesn't beat itself.
            var sharp = Bag(p, "iron_sword", 80);
            Assert.IsTrue(Shop.IsBetter(p, Items.GearDef(sharp), sharp));
            Assert.Greater(Shop.Attack(p, Db.Item("iron_sword"), sharp), Shop.Attack(p, Db.Item("iron_sword"), p.Data.Equipment["weapon"]));
            // Armor: its three defenses together.
            var cap = Bag(p, "leather_cap", 90);
            Assert.IsTrue(Shop.IsBetter(p, Items.GearDef(cap), cap));
            // A ring against the worn ring: better only when no number is lower.
            p.Data.Equipment["ring1"] = p.MakeGear("copper_band");
            p.Data.Equipment["ring2"] = p.MakeGear("copper_band");
            var ring = Bag(p, "copper_band", 70);
            Assert.IsTrue(Shop.IsBetter(p, Items.GearDef(ring), ring), "the same ring at a higher Power");
            p.Data.Equipment["ring1"].Rolls["power"] = 100;
            Assert.IsFalse(Shop.IsBetter(p, Items.GearDef(ring), ring), "the worn one rolled higher");
            // Nothing worn: not "better" (that slot gets its own mark).
            p.Data.Equipment["boots"] = null;
            Assert.IsFalse(Shop.IsBetter(p, Db.Item("leather_boots"), new GearTraits()));
        }

        [Test]
        public void ShopPiecesCarryOneMark()
        {
            var p = Hero();
            Assert.AreEqual(Shop.Worn, Shop.Mark(p, Db.Item("leather_cap")), "he wears that very item");
            Bag(p, "leather_gloves");
            Assert.AreEqual(Shop.Owned, Shop.Mark(p, Db.Item("leather_gloves")), "one is in the bag (and no gloves are worn)");
            Assert.AreEqual(Shop.Empty, Shop.Mark(p, Db.Item("leather_boots")), "nothing worn in its slot");
            // A worn hood (defense 4 in all) is weaker than the shop's leather cap (5): an up arrow.
            p.Data.Equipment["helm"] = p.MakeGear("apprentice_hood");
            Assert.AreEqual(Shop.Better, Shop.Mark(p, Db.Item("leather_cap")));
            // Worn slippers and the shop's leather boots hold the same defense in all (4): no arrow.
            p.Data.Equipment["boots"] = p.MakeGear("apprentice_slippers");
            Assert.IsNull(Shop.Mark(p, Db.Item("leather_boots")));
            // A shop sword no better than the worn one: no mark. Potions carry none.
            Assert.IsNull(Shop.Mark(p, Db.Item("training_sword")));
            Assert.IsNull(Shop.Mark(p, Db.Item("health_potion")));
        }

        [Test]
        public void ABoughtBackPieceIsTheSameAndTheGoldComesBack()
        {
            var p = Hero();
            p.Data.Gold = 123;
            var g = Bag(p, "scale_coif", 73, "dusk");
            g.Mods = new System.Collections.Generic.List<Mod> { new Mod { Key = "str", Roll = 41 } };
            g.Reworks = 2;
            g.Plus = 1;
            var before = JsonConvert.SerializeObject(g);
            var gearCount = p.Data.Gear.Count;
            var sold = new SoldList();
            var gold = sold.SellGear(p, g.Uid);
            Assert.Greater(gold, 0);
            Assert.AreEqual(123 + gold, p.Gold);
            Assert.AreEqual(gearCount - 1, p.Data.Gear.Count);
            Assert.AreEqual(1, sold.Pieces.Count);
            Assert.AreEqual(gold, sold.Pieces[0].Gold);

            Assert.AreEqual("ok", sold.BuyBack(p, sold.Pieces[0]));
            Assert.AreEqual(123, p.Gold, "the gold back to the coin");
            Assert.AreEqual(gearCount, p.Data.Gear.Count);
            var back = p.Data.Gear.Single(x => x.Uid == g.Uid);
            Assert.AreSame(g, back, "the very same piece");
            Assert.AreEqual(before, JsonConvert.SerializeObject(back), "rolls, lines, Sigil, reworks and + unchanged");
            Assert.AreEqual(0, sold.Pieces.Count);
            Assert.AreEqual("gone", sold.BuyBack(p, new SoldPiece()));
        }

        [Test]
        public void BuyingBackNeedsGoldAndRoom()
        {
            var p = Hero();
            var sold = new SoldList();
            var g = Bag(p, "scale_coif", 50);
            sold.SellGear(p, g.Uid);
            var piece = sold.Pieces[0];
            // Too little gold: nothing changes.
            p.Data.Gold = piece.Gold - 1;
            Assert.AreEqual("gold", sold.BuyBack(p, piece));
            Assert.AreEqual(piece.Gold - 1, p.Gold);
            Assert.AreEqual(1, sold.Pieces.Count);
            // A full bag: nothing changes.
            p.Data.Gold = 1000;
            while (p.FreeSlots > 0) Bag(p, "training_sword");
            var count = p.Data.Gear.Count;
            Assert.AreEqual("full", sold.BuyBack(p, piece));
            Assert.AreEqual(1000, p.Gold);
            Assert.AreEqual(count, p.Data.Gear.Count);
            Assert.AreEqual(1, sold.Pieces.Count);
            Assert.IsFalse(p.Data.Gear.Contains(g));
        }

        [Test]
        public void AStackComesBackWhole()
        {
            var p = Hero();
            p.Data.Inventory.Clear();
            p.AddItem("health_potion", 5);
            p.Data.Gold = 50;
            var sold = new SoldList();
            var one = sold.SellItem(p, "health_potion");
            sold.SellItem(p, "health_potion");
            sold.SellItem(p, "health_potion", 2);
            Assert.AreEqual(1, sold.Pieces.Count, "sales of one stack in a row stay one entry");
            Assert.AreEqual(4, sold.Pieces[0].Qty);
            Assert.AreEqual(one * 4, sold.Pieces[0].Gold);
            Assert.AreEqual(1, p.CountItem("health_potion"));
            Assert.AreEqual("ok", sold.BuyBack(p, sold.Pieces[0]));
            Assert.AreEqual(5, p.CountItem("health_potion"));
            Assert.AreEqual(50, p.Gold);
            // A whole stack sold, then bought back.
            sold.SellItem(p, "health_potion", 5);
            Assert.AreEqual(0, p.CountItem("health_potion"));
            Assert.AreEqual("ok", sold.BuyBack(p, sold.Pieces[0]));
            Assert.AreEqual(5, p.CountItem("health_potion"));
            Assert.AreEqual(50, p.Gold);
            // A level book is never sold, so it never reaches the list.
            p.AddItem(Books.BookId("second_wind"));
            Assert.AreEqual(0, sold.SellItem(p, Books.BookId("second_wind")));
            Assert.AreEqual(0, sold.Pieces.Count);
        }

        [Test]
        public void LeavingEmptiesTheList()
        {
            var p = Hero();
            var sold = new SoldList();
            var g = Bag(p, "scale_coif", 50);
            sold.SellGear(p, g.Uid);
            var piece = sold.Pieces[0];
            sold.Clear();
            Assert.AreEqual(0, sold.Pieces.Count);
            Assert.AreEqual("gone", sold.BuyBack(p, piece), "after leaving, nothing comes back");
            Assert.IsFalse(p.Data.Gear.Contains(g));
        }

        [Test]
        public void TheLevelBookHintSaysWhereTheBookIs()
        {
            // The old fight's hint (a block hero's is in BlockBookCardsTests): the room's line follows BlockMode.Fights.
            var fights = BlockMode.Fights;
            BlockMode.Fights = false;
            try { OldFightHint(); }
            finally { BlockMode.Fights = fights; }
        }

        static void OldFightHint()
        {
            var p = Player.CreateNew("Hint", "warrior");
            var second = p.ClassDef.Skills.Where(s => s.Level > 1).OrderBy(s => s.Level).First();
            var name = Db.Skill(second.SkillId).Name;
            // Ahead by level.
            Assert.AreEqual($"Level {second.Level}: {name} book", Hub.NextSkill(p));
            Assert.AreEqual(Hub.NextSkill(p), Hud.NextUnlock(p));
            // Reached and handed over: unread in the bag.
            while (p.Level < second.Level) p.AddXp(Player.XpToNext(p.Level));
            Assert.AreEqual($"{name} book: soon", Hub.NextSkill(p), "due, not handed over yet");
            Assert.IsNotNull(Books.HandOverLevelBook(p));
            Assert.AreEqual($"Unread book: {name}", Hub.NextSkill(p));
            Assert.AreEqual(Hub.NextSkill(p), Hud.NextUnlock(p));
            // Read: the next one, once its level is reached, waits on won fights.
            Assert.AreEqual("ok", Books.ReadBook(p, Books.BookId(second.SkillId)));
            var third = p.ClassDef.Skills.Where(s => s.Level > 1 && !p.KnowsSkill(s.SkillId)).OrderBy(s => s.Level).First();
            var thirdName = Db.Skill(third.SkillId).Name;
            if (p.Level < third.Level) Assert.AreEqual($"Level {third.Level}: {thirdName} book", Hub.NextSkill(p));
            while (p.Level < third.Level) p.AddXp(Player.XpToNext(p.Level));
            var wait = Db.B.Books.LevelWait;
            Assert.Greater(wait, 1, "the test needs a wait of more than one win");
            Assert.AreEqual($"{thirdName} book: {wait} more wins", Hub.NextSkill(p));
            Assert.AreEqual(Hub.NextSkill(p), Hud.NextUnlock(p));
            for (int i = 0; i < wait - 1; i++) Books.FightOver(p, "victory");
            Assert.AreEqual($"{thirdName} book: 1 more win", Hub.NextSkill(p));
            Assert.IsNull(Books.HandOverLevelBook(p), "not before the last win");
            // The last win counted: the book is due and is handed over (the hint is not off by one).
            Books.FightOver(p, "victory");
            Assert.AreEqual($"{thirdName} book: soon", Hub.NextSkill(p));
            Assert.AreEqual(third.SkillId, Books.HandOverLevelBook(p)?.Id);
            Assert.AreEqual($"Unread book: {thirdName}", Hub.NextSkill(p));
        }
    }
}
