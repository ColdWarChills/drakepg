using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The books' pictures (Resources/Books, made by scripts/book_covers_game.py): one cover per book (its block's icon
    /// stamped on its class's cover, Specials on the purple one) and the sealed book's three states (sealed, unfolding,
    /// open), all on one canvas so they sit on the same spot. A missing picture falls back to the block's tile.
    /// </summary>
    public static class BookCovers
    {
        /// <summary>Width over height of every book picture.</summary>
        public const float Aspect = 324f / 440f;

        public static Texture2D Texture(string key)
        {
            var tex = Resources.Load<Texture2D>("Books/book_" + key);
            LoadTrace.Note("Books/book_" + key, tex != null);
            return tex;
        }

        /// <summary>A picture element of height h at (x, y), showing `key` (a book id, or sealed / unfolding / open).</summary>
        static VisualElement Picture(VisualElement parent, float x, float y, float h, string key)
        {
            var e = new VisualElement { pickingMode = PickingMode.Position, name = "book " + key };
            Ui.Place(e, x, y);
            Ui.Size(e, h * Aspect, h);
            Show(e, key);
            parent?.Add(e);
            return e;
        }

        /// <summary>Swaps the picture an element shows (false: no such picture).</summary>
        public static bool Show(VisualElement e, string key)
        {
            var tex = Texture(key);
            if (tex == null) return false;
            e.style.backgroundImage = new StyleBackground(tex);
            return true;
        }

        /// <summary>A book's cover, h tall at (x, y): its own picture, or its block's tile when the picture is missing.</summary>
        public static VisualElement Cover(VisualElement parent, float x, float y, float h, BlockMove book, int seed = 61)
        {
            if (book.Job != null) return SpellArt.Volume(parent,x,y,h,book,0);
            if (Texture(book.Id) != null) return Picture(parent, x, y, h, book.Id);
            var w = h * Aspect;
            var tile = BlockRow.Badge(parent, x, y + (h - w) / 2, book, true, w, w, seed);
            tile.pickingMode = PickingMode.Position;
            return tile;
        }

        /// <summary>The sealed book (a book not found yet, or one of a pick before it is unfolded).</summary>
        public static VisualElement Sealed(VisualElement parent, float x, float y, float h)
        {
            if (Texture("sealed") != null) return Picture(parent, x, y, h, "sealed");
            var e = Ui.Rect(parent, x, y, h * Aspect, h, Design.Hex(0x8a6a48), 8, 3, Felt.Ink, true);
            Ui.Text(e, h * Aspect / 2, h / 2, "?", h * 0.3f, Felt.Cream, true, .5f, .5f);
            return e;
        }

        /// <summary>A caption's name line, its text size and the height of one wrapped line of that text (design px).</summary>
        public const float NameLine = 22, TextSize = 13, TextLine = 17;

        /// <summary>The one line under a cover: what the book does, or where it is found while it is not his.</summary>
        public static string Line(Player hero, BlockMove book, bool owned) => owned ? book.Text : BlockBooks.Source(hero, book);

        /// <summary>Caption texts' heights as laid out, by width and text: the page places its rows from these once seen.</summary>
        static readonly Dictionary<string, float> measured = new Dictionary<string, float>();
        static string Key(string text, float width) => Mathf.Round(width) + "|" + text;

        /// <summary>
        /// How tall a caption is at this width: the name line and its text, as the layout measured it; before that, a guess
        /// (words wrapped with a letter at 0.46 of the text size).
        /// </summary>
        public static float CaptionHeight(string text, float width)
        {
            if (measured.TryGetValue(Key(text, width), out var h)) return NameLine + h;
            float perLetter = TextSize * 0.46f, used = 0;
            int lines = 1;
            foreach (var word in (text ?? "").Split(' '))
            {
                float w = word.Length * perLetter;
                if (used > 0 && used + perLetter + w > width)
                {
                    lines++;
                    used = w;
                }
                else used += (used > 0 ? perLetter : 0) + w;
            }
            return NameLine + lines * TextLine;
        }

        /// <summary>
        /// The name and the one effect line under a cover (centred on cx), the rest of its words on hover over `hover`.
        /// `remeasured` runs once the text's laid-out height differs from what CaptionHeight gave (the caller lays out again).
        /// </summary>
        public static void Caption(VisualElement parent, VisualElement hover, float cx, float y, float width, BlockMove book, Player hero, bool owned = true,
            System.Action remeasured = null)
        {
            var name = Ui.Text(parent, cx, y, book.Name, 17, owned ? Felt.Text : Felt.TextDim, true, .5f, 0);
            Fonts.Title(name);
            var line = Line(hero, book, owned);
            var used = CaptionHeight(line, width) - NameLine;
            var text = Ui.Text(parent, cx - width / 2, y + NameLine, line, TextSize, Felt.TextDim, false, 0, 0, width,
                align: TextAnchor.UpperCenter);
            text.RegisterCallback<GeometryChangedEvent>(e =>
            {
                var h = e.newRect.height;
                if (h <= 0) return;
                measured[Key(line, width)] = h;
                if (Mathf.Abs(h - used) > 1) remeasured?.Invoke();
            });
            Tooltip.Attach(hover, book.Name, Hover(hero, book, owned));
        }

        /// <summary>What a book is, in full: a kind or a Special (its pattern), what it does, and where it comes from while not his.</summary>
        public static string Hover(Player hero, BlockMove book, bool owned)
        {
            var what = book.Pattern != null ? $"Special: slots {string.Join("-", book.Pattern)}. " : "Block. ";
            if (!owned) return what + book.Text + "\n" + BlockBooks.Source(hero, book);
            return what + book.Text + (SpellProgress.Data.Books.ContainsKey(book.Id) ? "\n" + SpellPanel.Hover(hero, book.Id) : "");
        }
    }
}
