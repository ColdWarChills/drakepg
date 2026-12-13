using System;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The Bank (Rules/Bank.cs): moving gear and stacks between the bag and the bank, buying rows, and the save.
    /// They read BALANCE.bank and the `bank` feature from game.json, so they need a fresh `npm run export-data`.
    /// </summary>
    public class BankTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static BankTuning T => Db.B.Bank;

        /// <summary>A hero who has been to a town that opens the bank.</summary>
        static Player Hero()
        {
            var player = Player.CreateNew("Hero", "warrior");
            player.Data.Visited.Add(Db.Feature("bank").UnlockedByVisit[0]);
            return player;
        }

        static Gear Sword(Player player)
        {
            player.AddItem("iron_sword");
            return player.Data.Gear.Last();
        }

        [Test]
        public void OldSaveMigratesToEmptyBank()
        {
            var file = JObject.Parse(SaveFile.Write(Hero()));
            ((JObject)file["player"]).Remove("bank");
            file["version"] = 20;
            var back = SaveFile.Read(file.ToString());
            Assert.IsNotNull(back, "a v20 save loads");
            Assert.AreEqual(0, back.Data.Bank.Rows);
            Assert.IsEmpty(back.Data.Bank.Gear);
            Assert.IsEmpty(back.Data.Bank.Items);
            Assert.AreEqual(T.FreeRows * T.Cols, Bank.Capacity(back), "the free rows");
        }

        [Test]
        public void BankIsSavedAndItsUidsAreNeverReused()
        {
            var player = Hero();
            var sword = Sword(player);
            Assert.IsNull(Bank.DepositGear(player, sword.Uid));
            Assert.IsNull(Bank.DepositItem(player, "health_potion"));
            player.Data.Gold = Bank.NextRowPrice(player).Value;
            Assert.IsNull(Bank.BuyRow(player));
            var back = SaveFile.Read(SaveFile.Write(player));
            Assert.AreEqual(1, back.Data.Bank.Rows);
            Assert.AreEqual(sword.Uid, back.Data.Bank.Gear.Single().Uid);
            Assert.AreEqual("health_potion", back.Data.Bank.Items.Single().ItemId);
            Assert.AreEqual(2, back.Data.Bank.Items.Single().Qty);
            var made = back.MakeGear("iron_sword");
            Assert.AreNotEqual(sword.Uid, made.Uid, "a new piece never takes a banked piece's uid");
        }

        [Test]
        public void DepositThenWithdrawGivesTheSamePieceBack()
        {
            var player = Hero();
            var sword = Sword(player);
            sword.Rolls["damage"] = 77;
            sword.Reworks = 2;
            Assert.IsNull(Bank.DepositGear(player, sword.Uid));
            Assert.IsFalse(player.Data.Gear.Contains(sword), "out of the bag");
            Assert.AreSame(sword, player.Data.Bank.Gear.Single());
            Assert.AreEqual(1, Bank.Used(player));
            Assert.IsNull(Bank.WithdrawGear(player, sword.Uid));
            Assert.AreSame(sword, player.Data.Gear.Last());
            Assert.AreEqual(77, sword.Rolls["damage"]);
            Assert.AreEqual(2, sword.Reworks);
            Assert.AreEqual(0, Bank.Used(player));
            Assert.AreEqual(Bank.NotStored, Bank.WithdrawGear(player, sword.Uid), "not twice");
        }

        [Test]
        public void WornGearCannotBeDeposited()
        {
            var player = Hero();
            var worn = player.Data.Equipment["weapon"];
            Assert.IsNotNull(worn, "the class weapon is in the hand");
            Assert.AreEqual(Bank.Missing, Bank.DepositGear(player, worn.Uid));
            Assert.AreSame(worn, player.Data.Equipment["weapon"]);
            Assert.AreEqual(0, Bank.Used(player));
        }

        [Test]
        public void FullBankRefuses()
        {
            var player = Hero();
            var slots = Bank.Capacity(player);
            for (int i = 0; i < slots; i++) Assert.IsNull(Bank.DepositGear(player, Sword(player).Uid));
            Assert.AreEqual(0, Bank.FreeSlots(player));
            var extra = Sword(player);
            Assert.AreEqual(Bank.BankFull, Bank.DepositGear(player, extra.Uid));
            Assert.IsTrue(player.Data.Gear.Contains(extra), "still in the bag");
            Assert.AreEqual(Bank.BankFull, Bank.DepositItem(player, "health_potion"), "no slot for a new stack");
            Assert.AreEqual(2, player.CountItem("health_potion"));
        }

        [Test]
        public void FullBagRefusesWithdraw()
        {
            var player = Hero();
            var sword = Sword(player);
            Assert.IsNull(Bank.DepositGear(player, sword.Uid));
            Assert.IsNull(Bank.DepositItem(player, "mana_potion"));
            Assert.IsNull(Bank.DepositItem(player, "health_potion", 1));
            while (player.FreeSlots > 0) player.AddItem("iron_sword");
            Assert.AreEqual(Bank.BagFull, Bank.WithdrawGear(player, sword.Uid));
            Assert.AreEqual(Bank.BagFull, Bank.WithdrawItem(player, "mana_potion"), "no bag slot for a new stack");
            Assert.AreEqual(3, Bank.Used(player), "nothing moved");
            Assert.IsNull(Bank.WithdrawItem(player, "health_potion"), "a stack the bag already holds needs no slot");
            Assert.AreEqual(2, player.CountItem("health_potion"));
        }

        [Test]
        public void StacksMergeBothWays()
        {
            var player = Hero();
            Assert.AreEqual(2, player.CountItem("health_potion"), "a new hero's potions");
            Assert.IsNull(Bank.DepositItem(player, "health_potion"));
            Assert.AreEqual(0, player.CountItem("health_potion"));
            Assert.AreEqual(2, player.Data.Bank.Items.Single(e => e.ItemId == "health_potion").Qty);
            player.AddItem("health_potion", 3);
            Assert.IsNull(Bank.DepositItem(player, "health_potion", 1));
            Assert.AreEqual(3, player.Data.Bank.Items.Single(e => e.ItemId == "health_potion").Qty, "one stack in the bank");
            Assert.AreEqual(2, player.CountItem("health_potion"));
            Assert.AreEqual(1, Bank.Used(player));
            Assert.AreEqual(Bank.Missing, Bank.DepositItem(player, "health_potion", 9), "more than the bag holds");
            Assert.IsNull(Bank.WithdrawItem(player, "health_potion"));
            Assert.AreEqual(5, player.CountItem("health_potion"), "one stack in the bag");
            Assert.AreEqual(1, player.Data.Inventory.Count(e => e.ItemId == "health_potion"));
            Assert.AreEqual(0, Bank.Used(player));
        }

        [Test]
        public void MaterialsStayInTheirPouch()
        {
            var player = Hero();
            player.AddItem("anchor_stone");
            Assert.IsFalse(Bank.Bankable("anchor_stone"));
            Assert.AreEqual(Bank.Material, Bank.DepositItem(player, "anchor_stone"));
            Assert.AreEqual(1, player.CountItem("anchor_stone"), "still carried");
            Assert.AreEqual(0, Bank.Used(player));
        }

        [Test]
        public void BuyingARowTakesTheGoldAndAddsARow()
        {
            var player = Hero();
            Assert.AreEqual(T.FreeRows, Bank.Rows(player));
            Assert.AreEqual(T.RowPrice, Bank.NextRowPrice(player));
            player.Data.Gold = T.RowPrice + 5;
            Assert.IsNull(Bank.BuyRow(player));
            Assert.AreEqual(5, player.Data.Gold);
            Assert.AreEqual(T.FreeRows + 1, Bank.Rows(player));
            Assert.AreEqual((T.FreeRows + 1) * T.Cols, Bank.Capacity(player));
            Assert.AreEqual(Math.Floor(T.RowPrice * T.RowGrowth + 0.5), Bank.NextRowPrice(player), "the next one costs more");
        }

        [Test]
        public void ShortOfGoldOrAtTheMaxIsRefused()
        {
            var player = Hero();
            player.Data.Gold = T.RowPrice - 1;
            Assert.AreEqual(Bank.Gold, Bank.BuyRow(player));
            Assert.AreEqual(T.RowPrice - 1, player.Data.Gold);
            Assert.AreEqual(T.FreeRows, Bank.Rows(player));

            player.Data.Gold = 1e9;
            for (int i = 0; i < T.MaxRows - T.FreeRows; i++)
            {
                Assert.AreEqual(Math.Floor(T.RowPrice * Math.Pow(T.RowGrowth, i) + 0.5), Bank.NextRowPrice(player));
                Assert.IsNull(Bank.BuyRow(player));
            }
            Assert.AreEqual(T.MaxRows, Bank.Rows(player));
            Assert.IsNull(Bank.NextRowPrice(player));
            var gold = player.Data.Gold;
            Assert.AreEqual(Bank.MaxRows, Bank.BuyRow(player));
            Assert.AreEqual(gold, player.Data.Gold);
        }

        [Test]
        public void FeatureOffRefusesEverything()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var town = Db.Feature("bank").UnlockedByVisit[0];
            var sword = Sword(player);
            player.Data.Gold = 1e6;
            Assert.IsFalse(Bank.CanOpen(player, town));
            Assert.AreEqual(Bank.Closed, Bank.DepositGear(player, sword.Uid));
            Assert.AreEqual(Bank.Closed, Bank.DepositItem(player, "health_potion"));
            Assert.AreEqual(Bank.Closed, Bank.WithdrawGear(player, sword.Uid));
            Assert.AreEqual(Bank.Closed, Bank.WithdrawItem(player, "health_potion"));
            Assert.AreEqual(Bank.Closed, Bank.BuyRow(player));
            Assert.AreEqual(1e6, player.Data.Gold);
            Assert.AreEqual(0, Bank.Used(player));

            player.Data.Visited.Add(town);
            Assert.IsTrue(Bank.CanOpen(player, town), "open in a town");
            Assert.IsTrue(Bank.CanOpen(player, Db.Room(town)));
            Assert.IsFalse(Bank.CanOpen(player, Db.Data.Rooms.First(r => r.Town == null).Id), "not out in the field");
            Assert.IsFalse(Bank.CanOpen(player, "no_such_room"));
        }
    }
}
