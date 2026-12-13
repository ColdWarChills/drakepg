using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>Saved as PlayerData.Bank (save v21). Rows: rows bought, not counting the free ones.</summary>
    public class BankState
    {
        public int Rows;
        public List<Gear> Gear = new List<Gear>();
        public List<InventoryEntry> Items = new List<InventoryEntry>();
    }

    /// <summary>
    /// The Bank, a port of src/game/Bank.ts: the hero's own storage, opened from the Menu page in any town (feature
    /// `bank`). It holds gear pieces from the bag (moved whole: uid, rolls, mods, reworks) and stacks (potions, scrolls,
    /// skill books), one slot each like the bag. Not gold, not materials (they take no bag slots), nothing worn or held.
    /// Rows are `BALANCE.bank.cols` wide (the bag grid's width): `freeRows` to start, more bought for gold up to
    /// `maxRows`. Every move returns null when it is done, or the refusal line to show the player.
    /// </summary>
    public static class Bank
    {
        // The refusals, as shown to the player. The bag and gold lines are the shop's own.
        public const string Closed = "The bank is not open yet";
        public const string BagFull = "Your bag is full";
        public const string BankFull = "Your bank is full";
        public const string Gold = "Not enough gold";
        public const string MaxRows = "No more rows to buy";
        public const string Missing = "Not in your bag";
        public const string NotStored = "Not in your bank";
        public const string Material = "Materials stay in their pouch";

        static BankTuning T => Db.B.Bank;

        /// <summary>The bank opens from the Menu page while the hero stands in a town (a room with a `town` spot), once the feature is on.</summary>
        public static bool CanOpen(Player player, string roomId) =>
            Features.On(player, "bank") && roomId != null && Db.HasRoom(roomId) && Db.Room(roomId).Town != null;

        public static bool CanOpen(Player player, RoomDef room) => room != null && CanOpen(player, room.Id);

        /// <summary>Rows bought so far (never more than there are to buy).</summary>
        public static int RowsBought(Player player) => Math.Max(0, Math.Min(T.MaxRows - T.FreeRows, player.Data.Bank.Rows));

        /// <summary>Rows the bank has: the free ones plus the bought ones.</summary>
        public static int Rows(Player player) => T.FreeRows + RowsBought(player);

        /// <summary>Slots the bank has.</summary>
        public static int Capacity(Player player) => Rows(player) * T.Cols;

        /// <summary>Slots in use: one per gear piece and one per stack, like the bag.</summary>
        public static int Used(Player player) => player.Data.Bank.Gear.Count + player.Data.Bank.Items.Count;

        public static int FreeSlots(Player player) => Math.Max(0, Capacity(player) - Used(player));

        /// <summary>Can this item be banked at all? (Materials ride in their pouch and take no bag slots.)</summary>
        public static bool Bankable(string itemId) => itemId != null && Db.HasItem(itemId) && Db.Item(itemId).Type != "material";

        /// <summary>Bag -> bank, a gear piece by uid. Worn or held gear is not in the bag, so it is refused.</summary>
        public static string DepositGear(Player player, string uid)
        {
            if (!Features.On(player, "bank")) return Closed;
            var gear = player.Data.Gear.FirstOrDefault(g => g.Uid == uid);
            if (gear == null) return Missing;
            if (FreeSlots(player) == 0) return BankFull;
            player.Data.Gear.Remove(gear);
            player.Data.Bank.Gear.Add(gear);
            return null;
        }

        /// <summary>Bag -> bank, a stack by item id (the whole stack unless `qty` says fewer). It merges into the bank's stack of that item.</summary>
        public static string DepositItem(Player player, string itemId, int? qty = null)
        {
            if (!Features.On(player, "bank")) return Closed;
            if (itemId == null || !Db.HasItem(itemId) || Db.Item(itemId).IsGear) return Missing;
            if (!Bankable(itemId)) return Material;
            var have = player.Data.Inventory.FirstOrDefault(e => e.ItemId == itemId)?.Qty ?? 0;
            var n = qty ?? have;
            if (have <= 0 || n <= 0 || n > have) return Missing;
            var bank = player.Data.Bank;
            var stack = bank.Items.FirstOrDefault(e => e.ItemId == itemId);
            if (stack == null && FreeSlots(player) == 0) return BankFull;
            player.RemoveItem(itemId, n);
            if (stack != null) stack.Qty += n;
            else bank.Items.Add(new InventoryEntry { ItemId = itemId, Qty = n });
            return null;
        }

        /// <summary>Bank -> bag, a gear piece by uid. It needs a free bag slot.</summary>
        public static string WithdrawGear(Player player, string uid)
        {
            if (!Features.On(player, "bank")) return Closed;
            var bank = player.Data.Bank;
            var gear = bank.Gear.FirstOrDefault(g => g.Uid == uid);
            if (gear == null) return NotStored;
            if (player.FreeSlots == 0) return BagFull;
            bank.Gear.Remove(gear);
            player.Data.Gear.Add(gear);
            return null;
        }

        /// <summary>Bank -> bag, a stack by item id (the whole stack unless `qty` says fewer). It merges into the bag's stack of that item; otherwise it needs a free bag slot.</summary>
        public static string WithdrawItem(Player player, string itemId, int? qty = null)
        {
            if (!Features.On(player, "bank")) return Closed;
            var bank = player.Data.Bank;
            var stack = bank.Items.FirstOrDefault(e => e.ItemId == itemId);
            var n = qty ?? stack?.Qty ?? 0;
            if (stack == null || n <= 0 || n > stack.Qty) return NotStored;
            var inBag = player.Data.Inventory.Any(e => e.ItemId == itemId);
            if (!inBag && player.FreeSlots == 0) return BagFull;
            stack.Qty -= n;
            if (stack.Qty == 0) bank.Items.Remove(stack);
            player.AddItem(itemId, n);
            return null;
        }

        /// <summary>Gold for the next row: `rowPrice` x `rowGrowth` for every row already bought. Null when every row is bought.</summary>
        public static double? NextRowPrice(Player player)
        {
            if (Rows(player) >= T.MaxRows) return null;
            return Math.Floor(T.RowPrice * Math.Pow(T.RowGrowth, RowsBought(player)) + 0.5);
        }

        /// <summary>Pay for one more row. Refused when every row is bought or the gold is short.</summary>
        public static string BuyRow(Player player)
        {
            if (!Features.On(player, "bank")) return Closed;
            var price = NextRowPrice(player);
            if (price == null) return MaxRows;
            if (player.Data.Gold < price.Value) return Gold;
            player.Data.Gold -= price.Value;
            player.Data.Bank.Rows = RowsBought(player) + 1;
            return null;
        }

        /// <summary>
        /// A saved bank cleaned up (sanitizeBank in SaveSystem.ts): rows within what can be bought, gear that still
        /// exists and is not a copy of a piece already seen (its uid is added to `seen`), stacks of bankable items
        /// merged per item. A save without a bank (v20 and older) gets an empty one.
        /// </summary>
        public static BankState Sanitize(BankState raw, HashSet<string> seen, Func<Gear, Gear> cleanGear)
        {
            var bank = new BankState();
            if (raw == null) return bank;
            bank.Rows = Math.Max(0, Math.Min(T.MaxRows - T.FreeRows, raw.Rows));
            foreach (var g in raw.Gear ?? new List<Gear>())
            {
                var clean = cleanGear(g);
                if (clean == null || seen.Contains(clean.Uid)) continue;
                seen.Add(clean.Uid);
                bank.Gear.Add(clean);
            }
            foreach (var e in raw.Items ?? new List<InventoryEntry>())
            {
                if (e == null || !Bankable(e.ItemId) || Db.Item(e.ItemId).IsGear || e.Qty <= 0) continue;
                var stack = bank.Items.FirstOrDefault(s => s.ItemId == e.ItemId);
                if (stack != null) stack.Qty += e.Qty;
                else bank.Items.Add(new InventoryEntry { ItemId = e.ItemId, Qty = e.Qty });
            }
            return bank;
        }
    }
}
