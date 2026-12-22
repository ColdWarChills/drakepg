using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The first minutes' cue (2026-12-20): a small sign on the thing itself and at most four words, in the paper look (a
    /// cut-paper shape in the climb's accent with an ink edge and a cream sticker rim). Arrow: points down at a piece or a
    /// thing, its tip at Point's spot, the words above it, a slow bob. Mouse: a mouse with its right button filled, the words
    /// beside it, hanging from Point's spot (its top). It fades in and
    /// out by itself (On), never takes a click and never stops anything.
    /// </summary>
    internal sealed class ClimbCue : VisualElement
    {
        public enum Sign { Arrow, Mouse }
        /// <summary>Where an arrow points (its words sit at its tail, upright).</summary>
        public enum Dir { Down, Up, Right }
        // As high as the free band over the row: a longer arrow laid its words on the masks' health (2026-12-22).
        const float Stem = 52;
        public const float W = 240, H = Stem + 40;
        static Color Cream => ClimbSkin.Paper ? Design.Hex(0xfff4dc) : ClimbSkin.Sheet;

        readonly Sign sign;
        readonly Label words;
        Color accent, ink;
        float clock, shown, beat;
        Dir dir = Dir.Down;

        /// <summary>Wanted on screen; it fades to it.</summary>
        public bool On;
        /// <summary>Fully up (for the driver's log and pictures).</summary>
        public bool Up => shown > .95f;

        public ClimbCue(VisualElement parent, Sign kind, string text, Color accent, Color ink)
        {
            sign = kind;
            this.accent = accent;
            this.ink = ink;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, W, H);
            parent.Add(this);
            generateVisualContent += Draw;
            // An arrow's words above it; a mouse's to its right.
            words = kind == Sign.Arrow ? Ui.Text(this, W * .5f, 16, text, 21, ink, true, .5f, .5f)
                : Ui.Text(this, W * .5f + 28, 29, text, 21, ink, true, 0, .5f);
            Fonts.Heavy(words);
            words.style.unityTextOutlineWidth = .3f;
            words.style.unityTextOutlineColor = Cream;
            // On a paper tag, so they read on top of a monster too.
            words.style.backgroundColor = new Color(Cream.r, Cream.g, Cream.b, .94f);
            words.style.paddingLeft = words.style.paddingRight = 8;
            words.style.borderTopLeftRadius = words.style.borderTopRightRadius = words.style.borderBottomLeftRadius = words.style.borderBottomRightRadius = ClimbSkin.Paper ? 7 : 3;
            if (!ClimbSkin.Paper) Ui.Border(words, 1.2f, new Color(accent.r, accent.g, accent.b, .7f));
            style.display = DisplayStyle.None;
            style.opacity = 0;
        }

        public void Paint(Color accentColor, Color inkColor)
        {
            if (accentColor.Equals(accent) && inkColor.Equals(ink)) return;
            accent = accentColor;
            ink = inkColor;
            words.style.color = ink;
            MarkDirtyRepaint();
        }

        /// <summary>An arrow's direction: down (words above), up (words below) or right (words to its left).</summary>
        public Dir Pointing
        {
            get => dir;
            set
            {
                if (dir == value) return;
                dir = value;
                Ui.Place(words, value == Dir.Right ? W - Stem - 24 : W * .5f, value == Dir.Down ? 16 : value == Dir.Up ? H - 16 : H * .5f, value == Dir.Right ? 1 : .5f, .5f);
                MarkDirtyRepaint();
            }
        }

        // The arrow's tip in the element: down at the bottom middle, up at the top middle, right at the right middle.
        Vector2 Tip => sign != Sign.Arrow ? new Vector2(W * .5f, 0) : dir == Dir.Down ? new Vector2(W * .5f, H - 4)
            : dir == Dir.Up ? new Vector2(W * .5f, 4) : new Vector2(W - 4, H * .5f);

        /// <summary>Arrow: its tip at (x, y). Mouse: its top middle at (x, y).</summary>
        public void Point(float x, float y)
        {
            var tip = Tip;
            style.left = x - tip.x;
            style.top = y - tip.y;
        }

        public void Step(float dt)
        {
            clock += dt;
            // Coming up from nothing: two soft bell notes (at most one every half second, however many cues).
            if (On && shown <= 0) Sfx.Once("cue",1,.5f);
            shown = Mathf.MoveTowards(shown, On ? 1 : 0, dt * (On ? 7 : 5));
            style.display = shown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (shown <= 0) return;
            style.opacity = shown;
            if (sign == Sign.Arrow)
            {
                // A bob back from the tip and in again.
                float b = 7 * Mathf.Abs(Mathf.Sin(clock * 4.2f));
                style.translate = dir == Dir.Down ? new Translate(0, -b) : dir == Dir.Up ? new Translate(0, b) : new Translate(-b, 0);
            }
            else
            {
                // A key or a mouse button pressing in time: the sign dips and fills.
                float b = .5f + .5f * Mathf.Sin(clock * 9);
                style.scale = new Scale(Vector3.one * (1 + .04f * b));
                if (Mathf.Abs(b - beat) > .08f) { beat = b; MarkDirtyRepaint(); }
            }
        }

        static readonly (float, float)[] WholeArrow = { (21, -28), (8, -28), (8, -Stem), (-8, -Stem), (-8, -28), (-21, -28) },
            HalfArrow = { (21, -28), (8, -28), (8, -Stem), (0, -Stem) };

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float c = W * .5f;
            p.lineJoin = LineJoin.Round;
            if (sign == Sign.Arrow)
            {
                // The down arrow round its tip, turned to point the way asked.
                var tip = Tip;
                Vector2 At(float x, float y) => tip + (dir == Dir.Down ? new Vector2(x, y) : dir == Dir.Up ? new Vector2(x, -y) : new Vector2(y, x));
                void Path(Vector2 off, bool half = false)
                {
                    p.BeginPath();
                    p.MoveTo(At(0, 0) + off);
                    foreach (var (x, y) in half ? HalfArrow : WholeArrow) p.LineTo(At(x, y) + off);
                    p.ClosePath();
                }
                if (ClimbSkin.Paper) { Sticker(p, () => Path(default)); return; }
                // In the paper places: gold card folded down its middle, with a pale border and its shade on what it points at.
                var shade = new Vector2(3, 6);
                p.strokeColor = p.fillColor = new Color(.05f, .02f, .06f, .30f);
                p.lineWidth = 5;
                Path(shade); p.Fill();
                Path(shade); p.Stroke();
                p.strokeColor = Design.Hex(0xfff6e6);
                Path(default); p.Stroke();
                p.fillColor = accent;
                Path(default); p.Fill();
                p.fillColor = new Color(.28f, .10f, 0, .24f);
                Path(default, true); p.Fill();
                p.strokeColor = new Color(1, 1, .9f, .7f);
                p.lineWidth = 1.2f;
                p.BeginPath();
                p.MoveTo(At(0, -4));
                p.LineTo(At(0, 2 - Stem));
                p.Stroke();
                return;
            }
            // Mouse: a rounded body, the right button filled in the accent.
            void Body() => Round(p, c - 17, 4, 34, 50, 16);
            Sticker(p, Body, Cream);
            p.fillColor = Color.Lerp(accent, ink, .25f * beat);
            p.BeginPath();
            p.MoveTo(new Vector2(c + 1.5f, 6));
            p.ArcTo(new Vector2(c + 17, 6), new Vector2(c + 17, 24), 14);
            p.LineTo(new Vector2(c + 17, 25));
            p.LineTo(new Vector2(c + 1.5f, 25));
            p.ClosePath();
            p.Fill();
            p.strokeColor = ink;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(c, 4));
            p.LineTo(new Vector2(c, 25));
            p.MoveTo(new Vector2(c - 17, 25));
            p.LineTo(new Vector2(c + 17, 25));
            p.Stroke();
        }

        /// <summary>A shape as a sticker: a thick cream rim, the fill, an ink edge.</summary>
        void Sticker(Painter2D p, System.Action shape, Color? fill = null)
        {
            p.strokeColor = Cream;
            p.lineWidth = 8;
            shape();
            p.Stroke();
            p.fillColor = fill ?? accent;
            shape();
            p.Fill();
            p.strokeColor = ink;
            p.lineWidth = 2.5f;
            shape();
            p.Stroke();
        }

        static void Round(Painter2D p, float x, float y, float w, float h, float r)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x + r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + h), r);
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x, y + h), r);
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y), r);
            p.ArcTo(new Vector2(x, y), new Vector2(x + w, y), r);
            p.ClosePath();
        }
    }
}
