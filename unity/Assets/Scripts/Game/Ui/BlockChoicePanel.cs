using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Menu, Skills while map fights are block fights: the hero's three blocks (what each does on hover), his one choice
    /// (Rules/BlockChoice.cs: one slot, two kinds, this session only) and the combo they make, as tiles in the fight's
    /// order. "Old skills" opens the spellbook, for the fights that stay turn-based.
    /// </summary>
    public static class BlockChoicePanel
    {
        const float W = 620, H = 432;
        const float TileW = 104, TileH = 100, Pitch = 132, TileY = 76;
        const float ComboY = 288, ComboW = 78, ComboH = 74, ComboStep = 112, ComboX = 56;

        /// <summary>The Special's pattern by the build's own block names: "Frost → Wind → Frost".</summary>
        public static string PatternLine(BlockBuild b) => string.Join("  →  ", b.Special.Pattern.Select(n => b.Kinds[n - 1].Name));

        public static UiModal Open(Player player, Action oldSkills)
        {
            var modal = new UiModal(W, H, "Blocks", () => { }, log: "blocks");
            Draw(modal, player, oldSkills);
            return modal;
        }

        /// <summary>A block's tile that says what it does on hover.</summary>
        static VisualElement Tile(VisualElement c, float x, float y, float w, float h, BlockMove move, int seed)
        {
            var tile = BlockRow.Badge(c, x, y, move, true, w, h, seed);
            tile.pickingMode = PickingMode.Position;
            Tooltip.Attach(tile, move.Name, move.Text);
            return tile;
        }

        static void Draw(UiModal modal, Player player, Action oldSkills)
        {
            modal.Clear();
            var c = modal.Content;
            var build = BlockMain.Build(player);
            var cls = Db.Data.Blocks.Classes[player.Data.ClassId];
            var option = BlockChoice.For(player.Data.ClassId);

            for (int i = 0; i < 3; i++)
            {
                float cx = W / 2 + (i - 1) * Pitch, x = cx - TileW / 2;
                Tile(c, x, TileY, TileW, TileH, build.Kinds[i], 61 + i);
                if (option == null || option.Slot != i + 1) continue;
                // The slot with the choice: the gold frame, and the one button that swaps it (and swaps it back).
                BlockUi.Frame(c, x, TileY, TileW, TileH);
                var other = cls.Kind(BlockChoice.Alt(player) ? option.Default : option.Alt);
                var swap = new UiButton(c, cx, TileY + TileH + 34, $"Switch to {other.Name}", () =>
                {
                    BlockChoice.Toggle(player);
                    Draw(modal, player, oldSkills);
                }, 190, 40, 18);
                swap.name = "block-switch";
            }
            if (option != null) Ui.Text(c, W / 2, 246, option.Trade, 15, Felt.TextDim, false, .5f, .5f);

            // The combo: the three blocks in the order the fight asks for, then the Special they fire.
            Ui.Rect(c, 40, 266, W - 80, 1.5f, PanelKit.WithAlpha(Felt.Trim, .5f));
            for (int p = 0; p < 3; p++)
            {
                Tile(c, ComboX + ComboStep * p, ComboY, ComboW, ComboH, build.Kinds[build.Special.Pattern[p] - 1], 71 + p);
                if (p < 2) Ui.Text(c, ComboX + ComboStep * p + ComboW + (ComboStep - ComboW) / 2, ComboY + ComboH / 2, "→", 24, Felt.TextDim, true, .5f, .5f);
            }
            float nameX = ComboX + ComboStep * 2 + ComboW + 22;
            var name = Ui.Text(c, nameX, ComboY + 16, build.Special.Name, 23, Felt.Text, false, 0, .5f);
            Fonts.Title(name);
            name.name = "block-combo";
            Ui.Text(c, nameX, ComboY + 32, build.Special.Text, 14, Felt.TextDim, false, 0, 0, W - nameX - 30);

            var chip = Felt.Chip("This session only", Felt.Trim, 13);
            Ui.Place(chip, 40, 402, 0, .5f);
            c.Add(chip);
            // The spellbook still sets the skills of the fights that stay turn-based.
            new UiButton(c, W - 40 - 70, 402, "Old skills", () => modal.Close(oldSkills), 140, 32, 15);
        }
    }
}
