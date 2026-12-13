using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The pick of three (docs/BOOKS_SPEC.md 5; rules in Rules/BlockBooks.cs): after a won map block fight against an
    /// Elite or a story boss, three sealed books from his class's books he does not own. A click unfolds one (sealed,
    /// unfolding, open, then its cover, name and one line); he keeps one, the other two go back to the pool. Fewer than
    /// three left: what is left; none: a little gold. Shown over the fight before what comes after it (FightEnd).
    /// </summary>
    public static class BookPick
    {
        const float W = 840, H = 540, BookH = 264, BookY = 96, Pitch = 262;

        /// <summary>
        /// Where a fight's end is handled: a pick when one is due (a won block fight against an Elite or a story boss),
        /// then `next`; else `next` at once.
        /// </summary>
        public static void After(Player hero, MonsterDef monster, string roomId, bool blocks, Action next)
        {
            if (!blocks || !BlockBooks.PickDue(monster, roomId))
            {
                next();
                return;
            }
            var books = BlockBooks.Roll(hero, Dice.Rng);
            if (books.Count == 0)
            {
                var gold = BlockBooks.GiveGold(hero);
                Saves.Save(hero);
                Ui.Toast($"You have every book: +{PanelKit.Num(gold)} gold.", Felt.Gold);
                next();
                return;
            }
            Open(hero, books, next);
        }

        /// <summary>The three (or fewer) sealed books; keeping one saves the hero and runs `next`.</summary>
        public static UiModal Open(Player hero, List<BlockMove> books, Action next)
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
    }
}
