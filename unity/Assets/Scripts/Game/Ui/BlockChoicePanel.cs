using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The books page (K, or Menu, Skills, while map fights are block fights; rules in Rules/BlockBooks.cs): at the top
    /// the three blocks and the Special he carries, as covers in their slots, and the combo they make; below, every book
    /// of his class: the ones he owns as covers, the others as sealed books with where they are found. Click a book, then
    /// a slot, to put it there (a kind already in another slot swaps with what was there); a Special goes in the Special
    /// slot. Title and one line per book, the rest on hover. "Old skills" opens the spellbook, for the fights that stay
    /// turn-based.
    /// </summary>
    public static class BlockChoicePanel
    {
        const float W = 1000, H = 704;
        const float SlotH = 140, SlotY = 84, SlotPitch = 150;
        const float ShelfH = 110, ShelfPitch = 156, KindsY = 306, SpecialsY = 510;

        /// <summary>The Special's pattern by the build's own block names: "Frost → Wind → Frost".</summary>
        public static string PatternLine(BlockBuild b) => string.Join("  →  ", b.Special.Pattern.Select(n => b.Kinds[n - 1].Name));

        public static UiModal Open(Player player, Action oldSkills)
        {
            var modal = new UiModal(W, H, "Books", () => { }, log: "books");
            Draw(modal, player, oldSkills, null, null);
            return modal;
        }

        /// <summary>A book was read: when its skill gives this hero a block, say so and where to put it in.</summary>
        public static void SayIfBlock(Player player, SkillDef skill)
        {
            if (!BlockMode.Fights || skill == null) return;
            var kind = BlockBooks.GivenBy(player.Data.ClassId, skill.Id);
            if (kind != null) Ui.Toast($"New book: {kind.Name}. {Controls.Label("spellbook")}: set your blocks.", Palette.TextGold);
        }

        /// <summary>A click that does nothing while the screen takes no input.</summary>
        static void OnClick(VisualElement e, Action run)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerUpEvent>(ev =>
            {
                if (GameRoot.I.Screen?.InputEnabled == false) return;
                ev.StopPropagation();
                run();
            });
        }

        /// <param name="selected">The book in hand (clicked, waiting for a slot), or null.</param>
        /// <param name="hint">The line under the help text: what the last click did or why it did nothing.</param>
        static void Draw(UiModal modal, Player player, Action oldSkills, string selected, string hint)
        {
            modal.Clear();
            var c = modal.Content;
            var cls = player.Data.ClassId;
            var build = BlockMain.Build(player);
            void Again(string sel, string line) => Draw(modal, player, oldSkills, sel, line);

            // --- What he carries: slots 1 to 3 and the Special ---
            float slotW = SlotH * BookCovers.Aspect;
            for (int i = 0; i < 4; i++)
            {
                bool special = i == 3;
                var book = special ? build.Special : build.Kinds[i];
                float cx = W / 2 + (i - 1.5f) * SlotPitch + (special ? 24 : 0), x = cx - slotW / 2;
                Ui.Text(c, cx, SlotY - 14, special ? "Special" : $"Slot {i + 1}", 15, Felt.TextDim, true, .5f, .5f);
                var cover = BookCovers.Cover(c, x, SlotY, SlotH, book, 61 + i);
                cover.name = special ? "slot special" : $"slot {i + 1}";
                Tooltip.Attach(cover, book.Name, BookCovers.Hover(player, book, true));
                var name = Ui.Text(c, cx, SlotY + SlotH + 6, book.Name, 17, Felt.Text, true, .5f, 0);
                Fonts.Title(name);
                int slot = i + 1;
                OnClick(cover, () =>
                {
                    if (selected == null)
                    {
                        Again(null, "Click a book below first, then this slot.");
                        return;
                    }
                    var picked = BlockBooks.Find(cls, selected);
                    bool isKind = BlockBooks.IsKind(cls, selected);
                    if (special != !isKind)
                    {
                        Again(selected, isKind ? "A block goes in slot 1, 2 or 3." : "A Special goes in the Special slot.");
                        return;
                    }
                    bool done = special ? BlockBooks.SetSpecial(player, selected) : BlockBooks.Place(player, selected, slot);
                    if (done)
                    {
                        Saves.Save(player);
                        Sfx.Menu("page");
                    }
                    Again(null, done ? $"{picked.Name} is in {(special ? "the Special slot" : "slot " + slot)}." : null);
                });
                // The slot a click on it would fill: framed while a book of its sort is in hand.
                if (selected != null && special != BlockBooks.IsKind(cls, selected)) BlockUi.Frame(c, x, SlotY, slotW, SlotH);
            }
            var combo = Ui.Text(c, W / 2, SlotY + SlotH + 36, $"{build.Special.Name}:  {PatternLine(build)}", 15, Felt.TextDim, false, .5f, .5f);
            combo.name = "block-combo";

            // Help on the left, the old spellbook on the right.
            Ui.Text(c, 34, 92, "Click a book, then a slot.", 15, Felt.TextDim, false, 0, 0, 150);
            if (hint != null) Ui.Text(c, 34, 140, hint, 14, Felt.Text, true, 0, 0, 150);
            new UiButton(c, W - 34 - 70, 110, "Old skills", () => modal.Close(oldSkills), 140, 34, 15);
            Ui.Rect(c, 40, KindsY - 34, W - 80, 1.5f, PanelKit.WithAlpha(Felt.Trim, .5f));

            // --- Every book of his class: owned ones as covers, the rest sealed with where they are found ---
            void Row(System.Collections.Generic.List<BlockMove> books, float y)
            {
                float w = ShelfH * BookCovers.Aspect;
                // A long shelf (the rogue's eight kinds) closes up to fit the page.
                float pitch = Mathf.Min(ShelfPitch, (W - 60) / books.Count);
                for (int i = 0; i < books.Count; i++)
                {
                    var book = books[i];
                    float cx = W / 2 + (i - (books.Count - 1) / 2f) * pitch, x = cx - w / 2;
                    bool owned = BlockBooks.Owns(player, book);
                    var e = owned ? BookCovers.Cover(c, x, y, ShelfH, book, 71 + i) : BookCovers.Sealed(c, x, y, ShelfH);
                    e.name = "book " + book.Id;
                    BookCovers.Caption(c, e, cx, y + ShelfH + 6, pitch - 14, book, player, owned);
                    int at = Array.FindIndex(build.Kinds.ToArray(), k => k.Id == book.Id);
                    var where = at >= 0 ? $"Slot {at + 1}" : build.Special.Id == book.Id ? "Special" : null;
                    if (where != null) Ui.Text(c, cx, y - 8, where, 13, Felt.Gold, true, .5f, .5f);
                    if (book.Id == selected) BlockUi.Frame(c, x, y, w, ShelfH);
                    if (!owned) continue;
                    OnClick(e, () =>
                    {
                        Sfx.Play("click");
                        Again(book.Id == selected ? null : book.Id, null);
                    });
                }
            }
            var shelf = Db.Data.Blocks.Classes[cls];
            Row(shelf.Kinds, KindsY);
            Row(shelf.Specials, SpecialsY);
        }
    }
}
