using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Menu, Skills while map fights are block fights: the hero's three blocks, his Special's pattern by their names, and
    /// his one choice (Rules/BlockChoice.cs: one slot, two kinds, this session only). "Old skills" opens the spellbook, for
    /// the fights that stay turn-based.
    /// </summary>
    public static class BlockChoicePanel
    {
        const float W = 760, H = 476;
        const float TileW = 110, TileH = 106, Pitch = 210, TileY = 98;

        /// <summary>The Special's pattern by the build's own block names: "Frost → Wind → Frost".</summary>
        public static string PatternLine(BlockBuild b) => string.Join("  →  ", b.Special.Pattern.Select(n => b.Kinds[n - 1].Name));

        public static UiModal Open(Player player, Action oldSkills)
        {
            var modal = new UiModal(W, H, "Blocks", () => { }, log: "blocks");
            Draw(modal, player, oldSkills);
            return modal;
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
                Ui.Text(c, cx, TileY - 16, (i + 1).ToString(), 15, Felt.TextDim, true, .5f, .5f);
                BlockRow.Badge(c, x, TileY, build.Kinds[i], true, TileW, TileH, 61 + i);
                Ui.Text(c, cx, TileY + TileH + 12, build.Kinds[i].Text, 14, Felt.Text, false, .5f, 0, Pitch - 16, align: TextAnchor.UpperCenter);
                if (option == null || option.Slot != i + 1) continue;
                // The slot with the choice: the gold frame, and the one button that swaps it (and swaps it back).
                BlockUi.Frame(c, x, TileY, TileW, TileH);
                var other = cls.Kind(BlockChoice.Alt(player) ? option.Default : option.Alt);
                var swap = new UiButton(c, cx, 300, $"Switch to {other.Name}", () =>
                {
                    BlockChoice.Toggle(player);
                    Draw(modal, player, oldSkills);
                }, 200, 44, 19);
                swap.name = "block-switch";
                var chip = Felt.Chip("This session only", Felt.Trim, 13);
                Ui.Place(chip, cx, 328, .5f, 0);
                c.Add(chip);
            }

            Ui.Text(c, W / 2, 374, $"{build.Special.Name}:  {PatternLine(build)}", 20, Felt.Text, true, .5f, .5f).name = "block-pattern";
            if (option != null) Ui.Text(c, W / 2, 402, option.Trade, 15, Felt.TextDim, false, .5f, .5f);
            // The spellbook still sets the skills of the fights that stay turn-based.
            new UiButton(c, W / 2, 442, "Old skills", () => modal.Close(oldSkills), 170, 36, 16);
        }
    }
}
