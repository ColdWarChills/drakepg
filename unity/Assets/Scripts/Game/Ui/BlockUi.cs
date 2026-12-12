using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What the block screens share: a drop's name, kind words, line and picture (a kind on its dye, a Special on sand, a
    /// weapon by its item's art, a charm's ink icon on sand), and a status's block-fight line.
    /// </summary>
    internal static class BlockUi
    {
        public static readonly Color HeldFrame = Design.Hex(0xd9a21b);
        public static readonly Color SpecialCloth = Design.Hex(0xeed6a2), CharmCloth = Design.Hex(0xd9cfe8), WeaponCloth = Design.Hex(0xe8dcc2);

        public static BlockMove Kind(BlockClass c, string id) => c.Kinds.First(k => k.Id == id);
        public static BlockMove Special(BlockClass c, string id) => c.Specials.First(k => k.Id == id);
        public static BlockWeapon Weapon(BlockClass c, string id) => c.Weapons.First(k => k.Id == id);
        public static BlockCharm Charm(string id) => Db.Data.Blocks.Charm(id);

        public static string Name(BlockClass c, BlockDrop d) => d.Type switch
        {
            "kind" => Kind(c, d.Id).Name,
            "special" => Special(c, d.Id).Name,
            "weapon" => Weapon(c, d.Id).Name,
            _ => Charm(d.Id).Name,
        };

        public static string Line(BlockClass c, BlockDrop d) => d.Type switch
        {
            "kind" => Kind(c, d.Id).Text,
            "special" => Special(c, d.Id).Text,
            "weapon" => Weapon(c, d.Id).Text,
            _ => Charm(d.Id).Text,
        };

        /// <summary>"A new block", "A Special", "A weapon", "A charm".</summary>
        public static string What(BlockDrop d) => d.Type switch
        {
            "kind" => "A new block",
            "special" => "A Special",
            "weapon" => "A weapon",
            _ => "A charm",
        };

        /// <summary>The weapon's item (its picture), or null.</summary>
        public static ItemDef Item(BlockWeapon w) => w.Item != null ? Db.Item(w.Item) : null;

        /// <summary>A drop's picture, `size` square, top-left at (x, y).</summary>
        public static VisualElement Picture(VisualElement parent, float x, float y, float size, BlockClass c, BlockDrop d, int seed = 90)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(box, x, y);
            Ui.Size(box, size, size);
            parent.Add(box);
            if (d.Type == "weapon")
            {
                var item = Item(Weapon(c, d.Id));
                if (item != null) ItemUi.DrawItemIcon(box, size / 2, size / 2, size, item);
                else Felt.Icon(box, size * .15f, size * .15f, size * .7f, "sword");
                return box;
            }
            string icon = d.Type == "kind" ? BlockRow.IconOf(Kind(c, d.Id))
                : d.Type == "special" ? Special(c, d.Id).Icon : Charm(d.Id).Icon;
            var cloth = d.Type == "kind" ? BlockRow.Dye(Kind(c, d.Id)) : d.Type == "special" ? SpecialCloth : CharmCloth;
            Felt.MakePatch(box, 0, 0, size, size, seed, Felt.Patch.Button(cloth), blocksClicks: false);
            if (Felt.HasIcon(icon)) Felt.Icon(box, size * .14f, size * .12f, size * .72f, icon);
            return box;
        }

        /// <summary>A status's line in the block fight: its own (BlockData.Statuses) when it has one, else the status's.</summary>
        public static string StatusLine(string id)
        {
            var b = Db.Data.Blocks.Statuses;
            if (b != null && b.TryGetValue(id, out var s) && !string.IsNullOrEmpty(s.Text)) return s.Text;
            return Db.Status(id)?.Description ?? "";
        }

        public static string StatusName(StatusDef s) => s.Id == "evasive" ? "Smoke" : s.Name;

        /// <summary>The gold frame round the thing in hand, w x h at (x, y) of its parent.</summary>
        public static VisualElement Frame(VisualElement parent, float x, float y, float w, float h)
        {
            var outer = Ui.Rect(parent, x - 7, y - 7, w + 14, h + 14, Color.clear, 12, 4, Felt.Ink);
            Ui.Rect(outer, 0, 0, w + 6, h + 6, Color.clear, 9, 3, HeldFrame);
            // Behind the things on the sheet: it shows round the thing in hand, never over its number or tag.
            outer.SendToBack();
            return outer;
        }

        /// <summary>A small red "New" tag at (x, y), its right edge there.</summary>
        public static VisualElement NewTag(VisualElement parent, float right, float y)
        {
            var chip = Felt.Chip("New", Felt.Red, 13);
            Ui.Place(chip, right, y, 1, 0);
            chip.name = "new-tag";
            parent.Add(chip);
            return chip;
        }
    }
}
