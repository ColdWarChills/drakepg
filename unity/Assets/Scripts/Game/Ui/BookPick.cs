using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The pick of three (docs/BOOKS_SPEC.md 5; rules in Rules/BlockBooks.cs): after a won map block fight against an
    /// Elite or a story boss's first defeat, three sealed books from his class's books he does not own. A click unfolds
    /// one (sealed, unfolding, open, then its cover, name and one line); he keeps one, the other two go back to the pool.
    /// Fewer than three left: what is left; none: the monster's gold once more. Shown over the fight before what comes
    /// after it (FightEnd). The pick is owed (saved) from the moment it is earned until a book is kept: left on, it comes
    /// back in the next room (RoomScreen, Offer). Also the block hero's level book card (LevelCard, BOOKS_SPEC 6).
    /// </summary>
    public static class BookPick
    {
        const float W = 840, H = 540, BookH = 264, BookY = 96, Pitch = 262;

        /// <summary>
        /// Where a fight's end is handled: a pick when one is due (a won block fight against an Elite, or a story boss's
        /// first defeat: `firstDefeat`), then `next`; else `next` at once. The pick is owed and saved before it shows.
        /// </summary>
        public static void After(Player hero, MonsterDef monster, string roomId, bool blocks, bool firstDefeat, Action next)
        {
            if (!blocks || !BlockBooks.PickDue(monster, roomId, firstDefeat))
            {
                next();
                return;
            }
            var key = BlockBooks.Owe(hero, BlockBooks.PickGold(monster));
            Saves.Save(hero);
            Offer(hero, key, next);
        }

        /// <summary>
        /// An owed pick (its Prizes key, BlockBooks.Owe): three sealed books, or, with none left in the pool, its gold at
        /// once; settled (the key gone) and saved when a book is kept or the gold given, then `next`.
        /// </summary>
        public static void Offer(Player hero, string key, Action next)
        {
            var books = BlockBooks.Roll(hero, Dice.Rng);
            if (books.Count == 0)
            {
                var gold = BlockBooks.GiveGold(hero, BlockBooks.OwedGold(key));
                BlockBooks.Paid(hero, key);
                Saves.Save(hero);
                Ui.Toast($"You have every book: +{PanelKit.Num(gold)} gold.", Felt.Gold);
                next();
                return;
            }
            Open(hero, books, key, next);
        }

        /// <summary>The three (or fewer) sealed books; keeping one settles the owed pick `key`, saves the hero and runs `next`.</summary>
        public static UiModal Open(Player hero, List<BlockMove> books, string key, Action next)
        {
            var modal = new UiModal(W, H, books.Count > 1 ? "Choose a book" : "A book", null, closeButton: false, log: "book pick");
            // No X and no Esc: the pick ends by keeping one.
            modal.OnEscape = () => true;
            var c = modal.Content;
            Ui.Text(c, W / 2, 64, books.Count > 1 ? "Click a book to unfold it, then keep one. The others may come again." : "Click it to unfold it.",
                16, Felt.TextDim, false, .5f, .5f);
            float w = BookH * BookCovers.Aspect;
            bool kept = false;
            for (int i = 0; i < books.Count; i++)
            {
                var book = books[i];
                float cx = W / 2 + (i - (books.Count - 1) / 2f) * Pitch, x = cx - w / 2;
                var sealedBook = BookCovers.Sealed(c, x, BookY, BookH);
                sealedBook.name = "pick " + i;
                bool open = false;
                sealedBook.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (open || kept || GameRoot.I.Screen?.InputEnabled == false) return;
                    e.StopPropagation();
                    open = true;
                    Sfx.Menu("page");
                    // Sealed, the seal breaks and the band unfolds, the plain book, then its cover.
                    BookCovers.Show(sealedBook, "unfolding");
                    Anim.After(0.16f, () => BookCovers.Show(sealedBook, "open"));
                    Anim.After(0.3f, () =>
                    {
                        if (modal.Closed) return;
                        sealedBook.RemoveFromHierarchy();
                        var cover = BookCovers.Cover(c, x, BookY, BookH, book, 61 + i);
                        BookCovers.Caption(c, cover, cx, BookY + BookH + 14, Pitch - 24, book, hero);
                        var keep = new UiButton(c, cx, H - 48, $"Keep {book.Name}", () =>
                        {
                            if (kept) return;
                            kept = true;
                            BlockBooks.Take(hero, book.Id);
                            BlockBooks.Paid(hero, key);
                            Saves.Save(hero);
                            Sfx.Play("levelup");
                            Ui.Toast($"New book: {book.Name}. {Controls.Label("spellbook")}: set your blocks.", Felt.Gold);
                            modal.Close(next);
                        }, Pitch - 40, 44, 17);
                        keep.name = "keep " + book.Id;
                    });
                });
            }
            return modal;
        }

        /// <summary>
        /// A block hero's level book card (docs/BOOKS_SPEC.md 6; RoomScreen.OfferLevelBook): the block book it gives, as
        /// the books page draws it (its cover, its name, one line), what it plays well with and a Special that comes with
        /// it; no MP, cooldown or turns. Read (`read`: learns the skill, so the book is his) or Later (`later`, also the X
        /// and Esc: the book waits in the bag). The caller closes the card with the one it runs.
        /// </summary>
        public static UiModal LevelCard(Player hero, SkillDef skill, BlockMove book, Action read, Action later)
        {
            const float w = 620, h = 520, coverH = 200;
            var modal = new UiModal(w, h, "New book", later, log: "level_book");
            var c = modal.Content;
            float cw = coverH * BookCovers.Aspect;
            var cover = BookCovers.Cover(c, (w - cw) / 2, 64, coverH, book, 71);
            var name = Ui.Text(c, w / 2, 64 + coverH + 22, book.Name, 26, Felt.Text, true, .5f, .5f);
            Fonts.Title(name);
            Tooltip.Attach(cover, book.Name, BookCovers.Hover(hero, book, true));
            float y = 64 + coverH + 44;
            Ui.Text(c, 40, y, book.Text, 17, Felt.Text, false, 0, 0, w - 80, align: TextAnchor.UpperCenter);
            y += 46;
            var cls = hero.Data.ClassId;
            var pals = BlockBooks.PlaysWellWith(cls, book);
            if (pals.Count > 0)
            {
                var list = pals.Count == 1 ? pals[0] : string.Join(", ", pals.Take(pals.Count - 1)) + " and " + pals[pals.Count - 1];
                Ui.Text(c, 40, y, $"Plays well with {list}.", 16, Felt.Gold, true, 0, 0, w - 80, align: TextAnchor.UpperCenter);
                y += 28;
            }
            var with = BlockBooks.All(cls).FirstOrDefault(b => b.With == book.Id);
            if (with != null) Ui.Text(c, 40, y, $"The {with.Name} Special comes with it.", 16, Felt.TextDim, false, 0, 0, w - 80, align: TextAnchor.UpperCenter);
            Ui.Text(c, w / 2, h - 92, $"From the {skill.Name} book.", 14, Felt.TextDim, false, .5f, .5f);
            UiKeys.Confirm(new UiButton(c, w / 2 - 110, h - 46, "Read", () => modal.Close(read), 190, 50), 0.25f);
            UiKeys.Cancel(new UiButton(c, w / 2 + 110, h - 46, "Later", () => modal.Close(later), 160, 44, 18));
            return modal;
        }
    }
}
