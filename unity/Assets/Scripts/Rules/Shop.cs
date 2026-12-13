using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>A piece sold in this shop visit: the very same gear (rolls, lines, Sigil, reworks kept), or a stack's count, and the gold paid.</summary>
    public class SoldPiece
    {
        /// <summary>The sold gear itself; null for a stack.</summary>
        public Gear Gear;
        public string ItemId;
        public int Qty = 1;
        public double Gold;
    }

    /// <summary>
    /// What the shop counter decides, a port of src/game/Shop.ts: which pieces always ask before a right-click sale, the
    /// mark a shop piece carries (worn, owned, for an empty slot, better), whether a piece beats what is worn in its slot,
    /// and the pieces sold this visit that can be bought back for the same gold (SoldList, not saved).
    /// </summary>
    public static class Shop
    {
        /// <summary>Why a sale always asks (AlwaysAsk), and a shop piece's mark (Mark).</summary>
        public const string Sigil = "sigil", Better = "better", Empty = "empty", Book = "book", Worn = "worn", Owned = "owned";

        /// <summary>
        /// Why selling this piece always asks, even after "Don't ask again", or null: a skill book, a piece with a Sigil,
        /// one for a slot with nothing worn, one better than what is worn in its slot (IsBetter).
        /// </summary>
        public static string AlwaysAsk(Player player, ItemDef def, Gear gear)
        {
            if (def == null) return null;
            if (def.Type == "book") return Book;
            if (!def.IsGear || gear == null) return null;
            if (gear.Sigil != null) return Sigil;
            if (WornFor(player, def) == null) return Empty;
            return IsBetter(player, def, gear) ? Better : null;
        }

        /// <summary>
        /// The bag pieces "Sell junk" sells: graded under `below` (Standard and Fair), not locked, no Sigil, not reinforced,
        /// and never one that always asks on a right click (AlwaysAsk: for an empty slot, or better than what is worn).
        /// </summary>
        public static List<Gear> Junk(Player player, double below) =>
            player.Data.Gear.Where(g => g.Locked != true && g.Sigil == null && (g.Plus ?? 0) == 0
                && Items.Grade(Items.GearDef(g), g.Rolls, g.Sigil) < below && AlwaysAsk(player, Items.GearDef(g), g) == null).ToList();

        /// <summary>
        /// A shop piece's one mark, or null: worn (he wears that very item), owned (one is in the bag), empty (nothing is
        /// worn in its slot) or better (IsBetter at the shop's Standard rolls). Gear only.
        /// </summary>
        public static string Mark(Player player, ItemDef def)
        {
            if (def == null || !def.IsGear) return null;
            if (player.Data.Equipment.Values.Any(g => g?.ItemId == def.Id)) return Worn;
            if (player.Data.Gear.Any(g => g.ItemId == def.Id)) return Owned;
            if (WornFor(player, def) == null) return Empty;
            return IsBetter(player, def, new GearTraits()) ? Better : null;
        }

        /// <summary>What is worn where this piece would go (Player.SlotFor), or null.</summary>
        public static Gear WornFor(Player player, ItemDef def) =>
            player.Data.Equipment.TryGetValue(player.SlotFor(def), out var g) ? g : null;

        /// <summary>
        /// Better than what is worn in its slot (false when nothing is): a weapon by its average attack with the hero's stat
        /// damage (the card's "Attack (avg)"), armor by its three defenses together, a ring or necklace when none of its
        /// numbers is lower and one is higher (two named pieces with different boons never compare).
        /// </summary>
        public static bool IsBetter(Player player, ItemDef def, GearTraits g)
        {
            var worn = WornFor(player, def);
            if (worn == null || def == null || !def.IsGear) return false;
            var wornDef = Items.GearDef(worn);
            g ??= new GearTraits();
            if (def.IsWeapon) return wornDef.IsWeapon && Round1(Attack(player, def, g)) > Round1(Attack(player, wornDef, worn));
            if (def.IsArmor) return wornDef.IsArmor && Defense(def, g) > Defense(wornDef, worn);
            if (!wornDef.IsAccessory) return false;
            var mine = (def.Boons?.Count ?? 0) > 0;
            var theirs = (wornDef.Boons?.Count ?? 0) > 0;
            if ((mine || theirs) && def.Id != wornDef.Id) return false;
            var a = AccessoryNumbers(def, g);
            var b = AccessoryNumbers(wornDef, worn);
            var higher = false;
            foreach (var k in a.Keys.Union(b.Keys))
            {
                var x = a.TryGetValue(k, out var v1) ? v1 : 0;
                var y = b.TryGetValue(k, out var v2) ? v2 : 0;
                if (x < y) return false;
                if (x > y) higher = true;
            }
            return higher;
        }

        static double Round1(double v) => JsMath.Round(v * 10) / 10;

        /// <summary>A weapon's average rolled hit plus the hero's stat damage for its type.</summary>
        public static double Attack(Player player, ItemDef def, GearTraits g)
        {
            var d = Items.RolledDamage(def, g);
            return (d[0] + d[1]) / 2 + Math.Floor(player.StatForType(def.DamageType) * Db.B.StatDamageScale);
        }

        /// <summary>An armor piece's rolled melee, pierce and magic defense together.</summary>
        public static double Defense(ItemDef def, GearTraits g) =>
            Items.RolledDefense(def, g, "melee") + Items.RolledDefense(def, g, "pierce") + Items.RolledDefense(def, g, "magic");

        /// <summary>A ring's or necklace's numbers at its Power roll, with its added lines.</summary>
        static Dictionary<string, double> AccessoryNumbers(ItemDef def, GearTraits g)
        {
            var o = new Dictionary<string, double>();
            var pieces = new[] { g };
            foreach (var k in Stat.Keys) o[k] = Items.AccessoryValue(def.StatOf(k), g) + Items.ModTotal(pieces, k);
            o["hp"] = Items.AccessoryValue(def.Hp ?? 0, g) + Items.ModTotal(pieces, "hp");
            o["mp"] = Items.AccessoryValue(def.Mp ?? 0, g) + Items.ModTotal(pieces, "mp");
            o["crit"] = Items.AccessoryValue(def.Crit ?? 0, g, 1) + Items.ModTotal(pieces, "crit");
            if (def.Resists != null)
                foreach (var kv in def.Resists) o["resist:" + kv.Key] = Items.AccessoryValue(kv.Value, g);
            if (g.Mods != null)
                foreach (var m in g.Mods)
                    if (m.Key == "resist" && m.Element != null)
                        o["resist:" + m.Element] = (o.TryGetValue("resist:" + m.Element, out var r) ? r : 0) + Items.ModValue(m);
            if (def.Payoff != null) o["payoff:" + def.Payoff.Status] = Items.AccessoryValue(def.Payoff.Bonus * 100, g);
            return o;
        }
    }

    /// <summary>
    /// The pieces sold in one shop visit, newest first, each bought back for the gold it fetched until the shop closes
    /// (the shop's window holds one; leaving empties it). Not saved.
    /// </summary>
    public class SoldList
    {
        public readonly List<SoldPiece> Pieces = new List<SoldPiece>();

        /// <summary>Sell a bag piece (Player.SellGear) and keep it for buying back. The gold earned, 0 when not sold.</summary>
        public double SellGear(Player player, string uid)
        {
            var gear = player.Data.Gear.FirstOrDefault(g => g.Uid == uid);
            var gold = player.SellGear(uid);
            if (gold > 0) Pieces.Insert(0, new SoldPiece { Gear = gear, ItemId = gear.ItemId, Qty = 1, Gold = gold });
            return gold;
        }

        /// <summary>Sell up to `qty` of a stack (Player.SellItem); one after another of the same stack stay one entry. The gold earned.</summary>
        public double SellItem(Player player, string itemId, int qty = 1)
        {
            double total = 0;
            int n = 0;
            for (int i = 0; i < qty; i++)
            {
                var gold = player.SellItem(itemId);
                if (gold <= 0) break;
                total += gold;
                n++;
            }
            if (n == 0) return 0;
            var top = Pieces.FirstOrDefault();
            if (top != null && top.Gear == null && top.ItemId == itemId)
            {
                top.Qty += n;
                top.Gold += total;
            }
            else Pieces.Insert(0, new SoldPiece { ItemId = itemId, Qty = n, Gold = total });
            return total;
        }

        /// <summary>ok (back in the bag, the gold paid back), gold (not enough), full (no bag slot) or gone (not in the list).</summary>
        public string BuyBack(Player player, SoldPiece piece)
        {
            if (piece == null || !Pieces.Contains(piece)) return "gone";
            if (player.Gold < piece.Gold) return "gold";
            var def = Db.Item(piece.ItemId);
            var room = piece.Gear != null ? player.FreeSlots > 0
                : def.Type == "material" || player.Data.Inventory.Any(e => e.ItemId == piece.ItemId) || player.FreeSlots > 0;
            if (!room) return "full";
            if (piece.Gear != null) player.Data.Gear.Add(piece.Gear);
            else player.AddItem(piece.ItemId, piece.Qty);
            player.Data.Gold -= piece.Gold;
            Pieces.Remove(piece);
            return "ok";
        }

        /// <summary>Leaving the shop: nothing can be bought back any more.</summary>
        public void Clear() => Pieces.Clear();
    }
}
