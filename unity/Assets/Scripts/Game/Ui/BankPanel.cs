using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The Bank page (rules in Rules/Bank.cs): the bag's grid on the left, the bank's on the right, both drawn with the
    /// framed item icon the bag's card uses (ItemUi.Icon). A click moves a piece or a whole stack across; a refusal is a
    /// red toast, like the shop's. Under the bank: its count the way the bag writes its own, and the next row's button.
    /// </summary>
    public static class BankPanel
    {
        const float W = 1000, H = 680;
        const float Cell = 56, Gap = 6;
        const float BagX = 80, BankX = 554, GridY = 96;
        static readonly Color EmptyBorder = Design.Hex(0x4a3f5a);
        static readonly Color Hover = new Color(1, 1, 1, 0.1f);

        static string N(double v) => JsMath.Str(v);

        class Entry
        {
            public string ItemId;
            public ItemDef Def;
            public Gear Gear;
            public int Qty = 1;
        }

        public static UiModal Open(Player player, Action onChange)
        {
            var modal = new UiModal(W, H, "Bank", () => { }, log: "bank");
            var layer = new VisualElement { pickingMode = PickingMode.Ignore, name = "bank" };
            Ui.Place(layer, 0, 0);
            Ui.Size(layer, W, H);
            modal.Content.Add(layer);
            Draw(layer, player, onChange);
            // The explainer lives here, not in a "New!" card on arrival: the bank's own info button.
            new UiButton(modal.Content, 70, 28, "Info", Explain, 90, 36, 16);
            return modal;
        }

        /// <summary>The bank's explainer: its feature text (src/data/features.ts) on a small sheet.</summary>
        static void Explain()
        {
            var info = new UiModal(560, 250, "Bank", () => { }, log: "bank_info");
            Ui.Text(info.Content, 280, 90, Db.Feature("bank").Text, 20, Palette.Text, false, 0.5f, 0, wrap: 480, align: TextAnchor.UpperCenter);
            new UiButton(info.Content, 280, 196, "Got it", () => info.Close(), 160, 46, 20);
        }

        static List<Entry> Entries(List<Gear> gear, List<InventoryEntry> stacks)
        {
            var list = gear.Select(g => new Entry { ItemId = g.ItemId, Def = Db.Item(g.ItemId), Gear = g }).ToList();
            // Materials take no bag slots and cannot be banked, so they are not on this page.
            list.AddRange(stacks.Where(e => Bank.Bankable(e.ItemId)).Select(e => new Entry { ItemId = e.ItemId, Def = Db.Item(e.ItemId), Qty = e.Qty }));
            return list;
        }

        static void Draw(VisualElement c, Player player, Action onChange)
        {
            c.Clear();
            int cols = Db.B.Bank.Cols;
            float gridW = cols * Cell + (cols - 1) * Gap;

            void Changed()
            {
                // Redrawn after the click is over, so no element is removed while it handles its own event.
                c.schedule.Execute(() => Draw(c, player, onChange));
                onChange?.Invoke();
            }

            // Every entry gets a cell, even past the slots (a level book is handed over into a full bag).
            void Grid(float left, List<Entry> list, int slots, Func<Entry, string> move)
            {
                for (int i = 0; i < Math.Max(slots, list.Count); i++)
                {
                    float x = left + (i % cols) * (Cell + Gap), y = GridY + (i / cols) * (Cell + Gap);
                    if (i >= list.Count)
                    {
                        Ui.Rect(c, x, y, Cell, Cell, ItemUi.SlotBg, 8, 2, EmptyBorder);
                        continue;
                    }
                    var entry = list[i];
                    ItemUi.Icon(c, x + Cell / 2, y + Cell / 2, Cell, entry.Def, entry.Gear);
                    if (entry.Qty > 1) Ui.Text(c, x + Cell - 5, y + Cell - 3, entry.Qty.ToString(), 15, null, true, 1, 1, stroke: true);
                    var hit = Ui.Rect(c, x, y, Cell, Cell, Color.clear, 8, 0, null, true);
                    // A named piece shows all its lines (its boon is the point of it); the rest their first. The note stays
                    // on the page (by the left edge it hung off the paper).
                    if (ItemUi.IsNamed(entry.Def)) Tooltip.Attach(hit, () => ItemUi.TipText(entry.Def, entry.Gear), c);
                    else Tooltip.Attach(hit, () => (ItemUi.ItemName(entry.Def, entry.Gear), ItemUi.ItemLines(entry.Def, entry.Gear).FirstOrDefault() ?? ""), c);
                    hit.RegisterCallback<PointerEnterEvent>(_ => hit.style.backgroundColor = Hover);
                    hit.RegisterCallback<PointerLeaveEvent>(_ => hit.style.backgroundColor = Color.clear);
                    hit.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button != 0) return;
                        e.StopPropagation();
                        var refusal = move(entry);
                        if (refusal != null)
                        {
                            Ui.Toast(refusal, Palette.TextBad);
                            return;
                        }
                        Tooltip.Hide(hit);
                        Changed();
                    });
                }
            }

            // The bag: every slot it has, in rows as wide as the bank's.
            int bagSlots = Db.B.BagSlots;
            var bagEntries = Entries(player.Data.Gear, player.Data.Inventory);
            int bagRows = (Math.Max(bagSlots, bagEntries.Count) + cols - 1) / cols;
            Grid(BagX, bagEntries, bagSlots,
                e => e.Gear != null ? Bank.DepositGear(player, e.Gear.Uid) : Bank.DepositItem(player, e.ItemId));
            float bagFoot = GridY + bagRows * Cell + (bagRows - 1) * Gap + 26;
            Ui.Text(c, BagX, bagFoot, $"{N(player.Gold)} g", 18, Palette.TextGold, true, 0, 0.5f);
            var used = player.UsedSlots;
            var full = used >= bagSlots;
            Ui.Text(c, BagX + gridW, bagFoot, $"Bag {used} / {bagSlots}", 18, full ? Palette.TextBad : Palette.TextDim, full, 1, 0.5f);

            // The bank: the rows it has so far.
            int bankSlots = Bank.Capacity(player);
            Grid(BankX, Entries(player.Data.Bank.Gear, player.Data.Bank.Items), bankSlots,
                e => e.Gear != null ? Bank.WithdrawGear(player, e.Gear.Uid) : Bank.WithdrawItem(player, e.ItemId));
            var stored = Bank.Used(player);
            var bankFull = stored >= bankSlots;
            // The bank's count and next row sit under its last row, as the bag's count does.
            int bankRows = Bank.Rows(player);
            float footY = GridY + bankRows * Cell + (bankRows - 1) * Gap + 26;
            Ui.Text(c, BankX + gridW, footY, $"Bank {stored} / {bankSlots}", 18, bankFull ? Palette.TextBad : Palette.TextDim, bankFull, 1, 0.5f);

            var price = Bank.NextRowPrice(player);
            if (price != null)
            {
                new UiButton(c, BankX + 100, footY, $"Add row: {N(price.Value)} g", () =>
                {
                    PlayLog.Cause("bank");
                    var refusal = Bank.BuyRow(player);
                    if (refusal != null)
                    {
                        Ui.Toast(refusal, Palette.TextBad);
                        return;
                    }
                    Changed();
                }, 200, 40, 16).SetEnabled(player.Gold >= price.Value);
            }
        }
    }
}
