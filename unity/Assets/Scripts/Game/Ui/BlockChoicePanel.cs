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
        const float W = 1160, H = 704;
        const float SlotH = 140, SlotY = 84, SlotPitch = 150;
        // The shelf: covers at most ShelfH tall, at most ShelfPitch apart (closer when a row has many), the kinds' row at
        // KindsY; the Specials' row starts Gap below the tallest caption of the kinds (the gap between the line above the
        // shelf and its first covers); the page ends Bottom down. Covers shrink, never the text, when that runs out.
        const float ShelfH = 110, MinShelfH = 44, ShelfPitch = 156, KindsY = 306, Gap = 34, CaptionTop = 6, Bottom = H - 18;

        /// <summary>The distance between covers in a shelf row of `count` books.</summary>
        /// <summary>Draws so far: a measured redraw only replaces the draw that asked for it.</summary>
        static int draws;

        static float Pitch(int count) => Mathf.Min(ShelfPitch, (W - 60) / Mathf.Max(1, count));

        /// <summary>
        /// The shelf's sizes for these two rows: the covers' height and where the Specials' row starts. Each row's captions
        /// are as tall as its tallest (BookCovers.CaptionHeight at that row's width); the covers stay narrower than the pitch.
        /// </summary>
        public static (float coverH, float specialsY) ShelfLayout(Player player, System.Collections.Generic.List<BlockMove> kinds,
            System.Collections.Generic.List<BlockMove> specials)
        {
            float Captions(System.Collections.Generic.List<BlockMove> row) => row.Count == 0 ? 0 : row.Max(b =>
                BookCovers.CaptionHeight(BookCovers.Line(player, b, BlockBooks.Owns(player, b)), Pitch(row.Count) - 14));
            float kindsCap = Captions(kinds), specialsCap = Captions(specials);
            float h = (Bottom - KindsY - CaptionTop - kindsCap - Gap - CaptionTop - specialsCap) / 2;
            h = Mathf.Min(h, ShelfH, (Mathf.Min(Pitch(kinds.Count), Pitch(specials.Count)) - 8) / BookCovers.Aspect);
            h = Mathf.Max(MinShelfH, Mathf.Floor(h));
            return (h, KindsY + h + CaptionTop + kindsCap + Gap);
        }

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
            void Paths(string id) => SpellPanel.Open(player, id, () => { if (!modal.Closed) Again(null, null); });

            // --- What he carries: slots 1 to 3 and the Special ---
            float slotW = SlotH * BookCovers.Aspect;
            for (int i = 0; i < 4; i++)
            {
                bool special = i == 3;
                var book = special ? build.Special : build.Kinds[i];
                float cx = W / 2 + (i - 1.5f) * SlotPitch + (special ? 24 : 0), x = cx - slotW / 2;
                Ui.Text(c, cx, SlotY - 14, special ? "Special" : $"Slot {i + 1}   ·   Lv {SpellProgress.Level(player, book.Id)}", 15, Felt.TextDim, true, .5f, .5f);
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
                        if (!special) { Paths(book.Id); return; }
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
            // A book (carried first, then the shelf) whose paths are open and none chosen: the button says so, and opens on it.
            bool Waiting(BlockMove b) => BlockBooks.Owns(player, b) && SpellProgress.Level(player, b.Id) >= SpellProgress.Data.PathLevel
                && SpellProgress.Record(player, b.Id).Path == null;
            var ready = build.Kinds.FirstOrDefault(Waiting) ?? Db.Data.Blocks.Classes[cls].Kinds.FirstOrDefault(Waiting);
            var paths = new UiButton(c, W - 104, 161, "Spell paths", () =>
                Paths(selected != null && BlockBooks.IsKind(cls, selected) ? selected : (ready ?? build.Kinds[0]).Id), 148, 42, 16);
            paths.name = "spell paths";
            if (ready != null)
                Fonts.Bold(Ui.Text(c, W - 104, 204, SpellProgress.InTown(player) ? $"New path: {ready.Name}" : "New path: choose in town",
                    15, Felt.Gold, true, .5f, .5f));
            Ui.Rect(c, 40, KindsY - 34, W - 80, 1.5f, PanelKit.WithAlpha(Felt.Trim, .5f));

            // --- Every book of his class: owned ones as covers, the rest sealed with where they are found ---
            var shelf = Db.Data.Blocks.Classes[cls];
            var (coverH, specialsY) = ShelfLayout(player, shelf.Kinds, shelf.Specials);
            // The first draw places the rows from guessed caption heights; once the layout has measured a caption that came
            // out otherwise, the page is drawn once more from the real heights (kept, so later draws start right).
            int drawn = ++draws;
            bool again = false;
            void Remeasured()
            {
                if (again) return;
                again = true;
                c.schedule.Execute(() =>
                {
                    if (!modal.Closed && drawn == draws) Again(selected, hint);
                });
            }
            void Row(System.Collections.Generic.List<BlockMove> books, float y)
            {
                float w = coverH * BookCovers.Aspect;
                // A long shelf (the rogue's nine kinds) closes up to fit the page.
                float pitch = Pitch(books.Count);
                for (int i = 0; i < books.Count; i++)
                {
                    var book = books[i];
                    float cx = W / 2 + (i - (books.Count - 1) / 2f) * pitch, x = cx - w / 2;
                    bool owned = BlockBooks.Owns(player, book);
                    var e = owned ? BookCovers.Cover(c, x, y, coverH, book, 71 + i) : BookCovers.Sealed(c, x, y, coverH);
                    e.name = "book " + book.Id;
                    BookCovers.Caption(c, e, cx, y + coverH + CaptionTop, pitch - 14, book, player, owned, Remeasured);
                    int at = Array.FindIndex(build.Kinds.ToArray(), k => k.Id == book.Id);
                    var where = at >= 0 ? $"Slot {at + 1}" : build.Special.Id == book.Id ? "Special" : null;
                    if (where != null) Ui.Text(c, cx, y - 8, where, 13, Felt.Gold, true, .5f, .5f);
                    if (book.Id == selected) BlockUi.Frame(c, x, y, w, coverH);
                    if (!owned) continue;
                    OnClick(e, () =>
                    {
                        Sfx.Play("click");
                        Again(book.Id == selected ? null : book.Id, null);
                    });
                }
            }
            Row(shelf.Kinds, KindsY);
            Row(shelf.Specials, specialsY);
        }
    }
}
