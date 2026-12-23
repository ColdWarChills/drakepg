using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A small note that opens right by the thing you hover (or tap): a bold title and a line or two. One at a time,
    /// under the thing when there's room, else above it; it never covers the pointer's target and never takes clicks.
    /// <c>Tooltip.Attach(icon, "Weak to Water", "Water hits deal 50% more damage.")</c>.
    /// </summary>
    public static class Tooltip
    {
        const float Width = 330, Gap = 8, Margin = 8;
        static Color Soft(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static VisualElement box;
        static VisualElement owner;

        public static void Attach(VisualElement e, string title, string body) => Attach(e, () => (title, body));

        /// <summary>`text` is read when the tooltip opens, so it can show numbers that change during a fight.</summary>
        public static void Attach(VisualElement e, Func<(string title, string body)> text) => Attach(e, text, null);

        /// <summary>As Attach, but the note stays inside `page` left to right (the bank's page: a note by its edge cell
        /// would hang off the paper).</summary>
        public static void Attach(VisualElement e, Func<(string title, string body)> text, VisualElement page)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => Open(e, text, page));
            e.RegisterCallback<PointerDownEvent>(_ => Open(e, text, page));
            e.RegisterCallback<PointerLeaveEvent>(_ => Hide(e));
            e.RegisterCallback<DetachFromPanelEvent>(_ => Hide(e));
        }

        static Func<(string title, string body)> words;
        static VisualElement edge;

        static void Open(VisualElement anchor, Func<(string title, string body)> text, VisualElement page)
        {
            Show(anchor, text(), page);
            words = text;
            edge = page;
        }

        /// <summary>What `of` says has changed under the pointer: its open note is written again.</summary>
        public static void Again(VisualElement of)
        {
            if (box != null && of != null && owner == of && words != null) Open(of, words, edge);
        }

        static void Show(VisualElement anchor, (string title, string body) text, VisualElement page = null)
        {
            Hide(null);
            var root = GameRoot.I?.DesignRoot;
            if (root == null || anchor.panel == null || string.IsNullOrEmpty(text.title) && string.IsNullOrEmpty(text.body)) return;
            owner = anchor;
            box = new VisualElement { pickingMode = PickingMode.Ignore, name = "tooltip" };
            box.style.position = Position.Absolute;
            box.style.width = Width;
            box.style.paddingLeft = box.style.paddingRight = 12;
            box.style.paddingTop = 8;
            box.style.paddingBottom = 9;
            box.style.backgroundColor = Soft(ClimbSkin.Sheet, .97f);
            Ui.Round(box, ClimbSkin.Corner(8, 0, 0));
            Ui.Border(box, 1, Soft(ClimbSkin.Quiet, .55f));
            box.AddToClassList(FeltPass.Keep);
            if (!string.IsNullOrEmpty(text.title))
            {
                var t = Line(text.title, 17, ClimbSkin.Words);
                Fonts.Heavy(t);
                box.Add(t);
            }
            if (!string.IsNullOrEmpty(text.body)) box.Add(Line(text.body, 16, string.IsNullOrEmpty(text.title) ? ClimbSkin.Words : ClimbSkin.Quiet));
            box.style.opacity = 0;
            root.Add(box);
            // Placed once its height is known: under the anchor, or above it near the bottom edge. Placed again when a
            // kept-clear thing moves or changes size while it is open (the "Next" tag coming back with the next move).
            var shown = box;
            void Place()
            {
                if (shown != box || anchor.panel == null) return;
                var r = root.WorldToLocal(anchor.worldBound);
                var h = box.resolvedStyle.height;
                if (float.IsNaN(h)) return;
                float lo = Margin, hi = Design.Width - Width - Margin;
                if (page?.panel != null)
                {
                    var p = root.WorldToLocal(page.worldBound);
                    lo = Mathf.Max(lo, p.xMin + Margin);
                    hi = Mathf.Max(lo, Mathf.Min(hi, p.xMax - Width - Margin));
                }
                var x = Mathf.Clamp(r.center.x - Width / 2, lo, hi);
                var y = r.yMax + Gap;
                if (y + h > Design.Height - Margin) y = r.yMin - Gap - h;
                var spot = ClearOf(root, new Rect(x, Mathf.Max(Margin, y), Width, h), r);
                box.style.left = spot.x;
                box.style.top = spot.y;
                box.style.opacity = 1;
            }
            place = Place;
            box.RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        /// <summary>Places the open note again (null when none is open).</summary>
        static Action place;

        /// <summary>Things a tooltip must not cover (the monster's "Next" tag); dropped once they leave the screen.</summary>
        static readonly System.Collections.Generic.List<VisualElement> keepClear = new System.Collections.Generic.List<VisualElement>();

        /// <summary>Keep tooltips off `e` while it is shown (the battle's "Next" tag).</summary>
        public static void KeepClear(VisualElement e)
        {
            if (keepClear.Contains(e)) return;
            keepClear.Add(e);
            e.RegisterCallback<GeometryChangedEvent>(_ => { if (box != null) place?.Invoke(); });
        }

        /// <summary>Room left around a kept-clear thing (the "Next" tag's paper point sticks out 13 px).</summary>
        const float ClearGap = 16;

        /// <summary>
        /// The box at `want` unless it covers a kept-clear thing; then the first clear spot of: beside the thing (right,
        /// then left), under it, above the anchor `anchor`. None clear: `want` as it was.
        /// </summary>
        static Vector2 ClearOf(VisualElement root, Rect want, Rect anchor)
        {
            keepClear.RemoveAll(k => k.panel == null);
            var shown = new System.Collections.Generic.List<Rect>();
            foreach (var k in keepClear)
                // A tag faded out between turns still counts: it comes back where it is. Only a hidden one is skipped.
                // Where it rests (its layout), not where a lift, slide or pop has it this frame.
                if (k.resolvedStyle.display != DisplayStyle.None && k.resolvedStyle.visibility == Visibility.Visible && k.parent != null)
                    shown.Add(root.WorldToLocal(k.parent.LocalToWorld(k.layout)));
            bool Clear(Rect b) => b.xMin >= Margin && b.xMax <= Design.Width - Margin && b.yMin >= Margin && b.yMax <= Design.Height - Margin &&
                                  shown.TrueForAll(k => !Grown(k).Overlaps(b));
            if (Clear(want)) return want.position;
            var tries = new System.Collections.Generic.List<Vector2>();
            foreach (var k in shown)
            {
                var g = Grown(k);
                tries.Add(new Vector2(g.xMax, want.y));
                tries.Add(new Vector2(g.xMin - want.width, want.y));
                tries.Add(new Vector2(want.x, g.yMax));
            }
            tries.Add(new Vector2(want.x, anchor.yMin - Gap - want.height));
            foreach (var t in tries)
                if (Clear(new Rect(t, want.size))) return t;
            return want.position;
        }

        static Rect Grown(Rect r) => new Rect(r.xMin - ClearGap, r.yMin - ClearGap, r.width + ClearGap * 2, r.height + ClearGap * 2);

        static Label Line(string text, float size, Color color)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = l.style.marginRight = 0;
            l.style.paddingLeft = l.style.paddingRight = 0;
            Fonts.Body(l);
            return l;
        }

        /// <summary>Close it if `from` opened it (or whatever is open, for null).</summary>
        public static void Hide(VisualElement from)
        {
            if (box == null || (from != null && from != owner)) return;
            box.RemoveFromHierarchy();
            box = null;
            owner = null;
            place = null;
        }
    }
}
