using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// UI building blocks drawn in code with UI Toolkit, positioned in design pixels (src/ui/text.ts, Button.ts, Bar.ts,
    /// Modal.ts, Hud.ts). They wear the paper kit (Ui/Felt.cs): panels and menus are cream sheets on a green one,
    /// buttons sand paper two sheets thick, bars paper strips in a groove; the colors screens give them are themed for
    /// paper (FeltPass).
    /// </summary>
    public static class Ui
    {
        /// <summary>A positioned box: (x, y) is where its anchor point goes (0,0 top-left, 0.5,0.5 center).</summary>
        public static T Place<T>(T e, float x, float y, float ax = 0, float ay = 0) where T : VisualElement
        {
            e.style.position = Position.Absolute;
            e.style.left = x;
            e.style.top = y;
            if (ax != 0 || ay != 0) e.style.translate = new Translate(Length.Percent(-ax * 100), Length.Percent(-ay * 100));
            return e;
        }

        public static void Size(VisualElement e, float w, float h)
        {
            e.style.width = w;
            e.style.height = h;
        }

        public static void Round(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }

        public static void Border(VisualElement e, float width, Color color)
        {
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = width;
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = color;
        }

        /// <summary>Text (addText). `wrap` > 0 wraps at that width. Rich text tags (&lt;color&gt;, &lt;b&gt;) work.</summary>
        public static Label Text(VisualElement parent, float x, float y, string text, float size = 20, Color? color = null, bool bold = false,
            float ax = 0, float ay = 0, float wrap = 0, bool stroke = false, TextAnchor align = TextAnchor.UpperLeft)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color ?? Palette.Text;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.unityTextAlign = align;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            if (wrap > 0)
            {
                l.style.whiteSpace = WhiteSpace.Normal;
                l.style.width = wrap;
            }
            else l.style.whiteSpace = WhiteSpace.NoWrap;
            if (stroke)
            {
                l.style.unityTextOutlineWidth = Mathf.Clamp(size / 60f, 0.12f, 0.3f);
                l.style.unityTextOutlineColor = Color.black;
            }
            Place(l, x, y, ax, ay);
            parent?.Add(l);
            return l;
        }

        /// <summary>A filled, optionally rounded and bordered rectangle (top-left at x, y).</summary>
        public static VisualElement Rect(VisualElement parent, float x, float y, float w, float h, Color color, float radius = 0, float border = 0,
            Color? borderColor = null, bool blocksClicks = false)
        {
            var e = new VisualElement { pickingMode = blocksClicks ? PickingMode.Position : PickingMode.Ignore };
            Place(e, x, y);
            Size(e, w, h);
            e.style.backgroundColor = color;
            if (radius > 0) Round(e, radius);
            if (border > 0) Border(e, border, borderColor ?? Palette.PanelBorder);
            parent?.Add(e);
            return e;
        }

        /// <summary>The standard panel: a cream sheet on a green one (`alpha` is from the old dark panels, unused).</summary>
        public static VisualElement Panel(VisualElement parent, float x, float y, float w, float h, float alpha = 0.92f, bool blocksClicks = true) =>
            Sheet(parent, x, y, w, h, blocksClicks);

        /// <summary>
        /// A paper sheet at (x, y) top-left, w x h, cut with scissors (`patch`: the panel look by default). Content goes
        /// straight in it; the Palette colors of what's inside are themed for paper (FeltPass).
        /// </summary>
        public static VisualElement Sheet(VisualElement parent, float x, float y, float w, float h, bool blocksClicks = true, Felt.Patch patch = null,
            int seed = 0)
        {
            patch ??= Felt.Patch.Panel();
            var e = new VisualElement { pickingMode = blocksClicks ? PickingMode.Position : PickingMode.Ignore, name = "sheet" };
            Place(e, x, y);
            Size(e, w, h);
            e.AddToClassList(FeltPass.Class);
            e.Add(new Felt.PatchView(patch, seed != 0 ? seed : Seed(w, h)).Fill());
            parent?.Add(e);
            return e;
        }

        /// <summary>A seed from a size or a text, so the same panel or button always tears the same way.</summary>
        public static int Seed(float w, float h) => 100 + (int)(w * 7 + h * 13) % 900;

        public static int Seed(string text)
        {
            var n = 17;
            foreach (var ch in text ?? "") n = (n * 31 + ch) % 100003;
            return 300 + n % 600;
        }

        /// <summary>An image from the art (a sprite key), fit inside w x h.</summary>
        public static VisualElement Image(VisualElement parent, float x, float y, float w, float h, string key, float ax = 0, float ay = 0)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Place(e, x, y, ax, ay);
            Size(e, w, h);
            var s = Art.Get(key);
            if (s != null)
            {
                e.style.backgroundImage = new StyleBackground(s);
                e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            }
            parent?.Add(e);
            return e;
        }

        /// <summary>Short message near the top of the screen; several stack downward (toast()).</summary>
        public static void Toast(string text, Color? color = null)
        {
            var screen = GameRoot.I.Screen;
            if (screen?.Root == null) return;
            int slot = toasts.TryGetValue(screen, out var n) ? n : 0;
            toasts[screen] = slot + 1;
            var y = 110 + slot * 38;
            var label = Text(screen.Root, Design.Width / 2, y, text, 24, color, true, 0.5f, 0.5f, stroke: true);
            label.style.opacity = 0;
            Anim.Float(0, 1, 0.2f, v =>
            {
                label.style.opacity = v;
                label.style.top = y - 10 * v;
            });
            Anim.Float(0, 1, 0.3f, v =>
            {
                label.style.opacity = 1 - v;
                label.style.top = y - 10 - 10 * v;
            }, Ease.Linear, 1.8f).OnComplete(() =>
            {
                label.RemoveFromHierarchy();
                toasts[screen] = Math.Max(0, (toasts.TryGetValue(screen, out var m) ? m : 1) - 1);
            });
        }

        static readonly Dictionary<GameScreen, int> toasts = new Dictionary<GameScreen, int>();

        /// <summary>A floating label's half height (its inked text with the outline) per px of font size.</summary>
        const float FloatHalf = 0.32f;

        /// <summary>How far a floating number drifts up as it fades, and its tag line.</summary>
        const float FloatRise = 80, TagRise = 60;
        /// <summary>The biggest a number gets as it pops in.</summary>
        const float FloatPop = 1.3f;
        /// <summary>Under a ceiling the drift may be cut short, but never below this share of it (the numbers still rise).</summary>
        const float MinRise = 0.4f;
        /// <summary>
        /// The tag line's hard dark outline, so "WEAK! COMBO!" reads on fire, snow and dark rooms: dark copies of the words
        /// around the gold ones, `TagOutline` px out per 25 px of type. (The text's own outline sits on the letters' edge
        /// and thins the gold; copies only grow outward.)
        /// </summary>
        const float TagOutline = 1f;
        const int TagCopies = 8;
        static readonly Color TagInk = Design.Hex(0x1a1410);

        /// <summary>
        /// Damage numbers, "+40 HP": pops in, drifts up and fades (floatText()). `ceiling`: the highest y any of its text's
        /// top edge (the number's and its tag's) may reach at any moment of its life, pop and drift included (no ceiling: free).
        /// </summary>
        public static Label FloatText(float x, float y, string text, Color color, float size = 32, string tag = null,
            float ceiling = float.NegativeInfinity, float? jitterX = null)
        {
            var screen = GameRoot.I.Screen;
            if (screen?.Root == null) return null;
            var tagSize = Mathf.Round(size * 0.5f);
            var tagAbove = size * 0.9f;
            y = FloatStartY(y, size, tag, ceiling, out var rise);
            // A caller that places its numbers itself (the fight's, kept apart) gives the sideways wobble; else it is random.
            var jitter = jitterX ?? UnityEngine.Random.Range(-24f, 24f);
            var label = Text(screen.Root, x + jitter, y, text, size, color, true, 0.5f, 0.5f, stroke: true);
            label.style.scale = new Scale(Vector3.one * 0.3f);
            Anim.Float(0.3f, FloatPop, 0.11f, v => label.style.scale = new Scale(Vector3.one * v), Ease.BackOut);
            Anim.Float(FloatPop, 1f, 0.12f, v => label.style.scale = new Scale(Vector3.one * v), Ease.Linear, 0.11f);
            Anim.Float(0, 1, 0.8f, v =>
            {
                label.style.top = y - FloatRise * rise * v;
                label.style.left = x + jitter + jitter * 0.6f * v;
                label.style.opacity = 1 - v;
            }, Ease.CubicIn, 0.48f).OnComplete(label.RemoveFromHierarchy);
            if (tag == null) return label;
            var t = OutlinedTag(screen.Root, x + jitter, y - tagAbove, tag, tagSize, out var copies, out var face);
            Anim.Float(0, 1, 0.7f, v =>
            {
                t.style.top = y - tagAbove - TagRise * rise * v;
                // The copies overlap, so each fades faster: together they fade like one outline, not a darkening smudge.
                var copy = 1 - Mathf.Pow(v, 1f / TagCopies);
                foreach (var c in copies) c.style.opacity = copy;
                face.style.opacity = 1 - v;
            }, Ease.Linear, 0.5f).OnComplete(t.RemoveFromHierarchy);
            return label;
        }

        /// <summary>A floating number's tag line: its half height over its centre (its letters, the tilt across its length and its outline).</summary>
        public static float TagHalf(string tag, float size)
        {
            var tagSize = Mathf.Round(size * 0.5f);
            return tag == null ? 0 : FloatHalf * tagSize + 0.5f * tag.Length * 0.55f * tagSize * Mathf.Sin(8 * Mathf.Deg2Rad) + 0.06f * tagSize;
        }

        /// <summary>The y a floating number really starts at under `ceiling` (FloatText's rule; the same y again gives itself back).</summary>
        public static float FloatStartY(float y, float size, string tag, float ceiling, out float rise)
        {
            var tagAbove = size * 0.9f;
            var tagHalf = TagHalf(tag, size);
            rise = 1f;
            if (!float.IsNegativeInfinity(ceiling))
            {
                // The lowest centre that starts the number (at its biggest, popping in) and its tag under the ceiling.
                var minY = ceiling + FloatHalf * size * FloatPop;
                if (tag != null) minY = Mathf.Max(minY, ceiling + tagHalf + tagAbove);
                // Too high: mirrored below the line, so later hits of a combo spread downward instead of piling on it.
                if (y < minY) y = minY + (minY - y);
                // The drift up stops at the ceiling: cut short (number and tag alike) where it would reach it, and started
                // lower when even the shortest drift would.
                float Room(float top) => tag == null ? top : Mathf.Min(top, (y - tagAbove - tagHalf - ceiling) / TagRise);
                y = Mathf.Max(y, ceiling + FloatHalf * size + MinRise * FloatRise);
                if (tag != null) y = Mathf.Max(y, ceiling + tagAbove + tagHalf + MinRise * TagRise);
                rise = Mathf.Clamp(Room((y - FloatHalf * size - ceiling) / FloatRise), MinRise, 1);
            }
            return y;
        }

        /// <summary>A gold tag line ("WEAK! COMBO!") tilted up, its centre at (x, y), with a hard dark outline around it.</summary>
        static VisualElement OutlinedTag(VisualElement parent, float x, float y, string tag, float size, out List<Label> copies, out Label face)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            Place(box, x, y);
            box.style.rotate = new Rotate(-8);
            parent.Add(box);
            var d = TagOutline * size / 25f;
            copies = new List<Label>();
            for (int k = 0; k < TagCopies; k++)
            {
                var a = k * Mathf.PI * 2 / TagCopies;
                var c = Text(box, d * Mathf.Cos(a), d * Mathf.Sin(a), tag, size, TagInk, true, 0.5f, 0.5f);
                // A little fuller, so the ring has no gaps between the copies.
                c.style.unityTextOutlineWidth = 0.6f;
                c.style.unityTextOutlineColor = TagInk;
                copies.Add(c);
            }
            face = Text(box, 0, 0, tag, size, Palette.TextGold, true, 0.5f, 0.5f);
            return box;
        }

        public static string Css(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        /// <summary>Wrap text in a color tag.</summary>
        public static string Colored(string text, Color c) => $"<color={Css(c)}>{text}</color>";
    }

    /// <summary>
    /// A button (Button.ts): sand paper two sheets thick, an Alegreya label and an optional second line; a color of its
    /// own (a selected tab) dyes the paper toward it. Lifts on hover, presses down. (x, y) is its center.
    /// </summary>
    public class UiButton : VisualElement
    {
        readonly Label label;
        readonly Label sub;
        readonly Felt.PatchView sheet;
        readonly float width, height;
        readonly int seed;
        readonly Action onClick;
        Color baseColor;
        bool enabled = true, hover, down;

        public UiButton(VisualElement parent, float x, float y, string text, Action onClick, float width = 200, float height = 56, float fontSize = 22,
            string sublabel = null, Color? color = null)
        {
            this.onClick = onClick;
            this.width = width;
            this.height = height;
            seed = Ui.Seed(text);
            baseColor = color ?? Palette.Button;
            Ui.Place(this, x - width / 2, y - height / 2);
            Ui.Size(this, width, height);
            AddToClassList(FeltPass.Keep);
            style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            style.justifyContent = Justify.Center;
            style.alignItems = Align.Center;
            sheet = new Felt.PatchView(Felt.Patch.Button(), seed).Fill();
            Add(sheet);
            still = new StillHit(this, width, height);
            label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = fontSize;
            label.style.color = Felt.Brown;
            Fonts.Title(label);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.marginTop = label.style.marginBottom = 0;
            label.style.paddingTop = label.style.paddingBottom = 0;
            Add(label);
            if (sublabel != null)
            {
                sub = new Label(sublabel) { pickingMode = PickingMode.Ignore };
                sub.style.fontSize = 15;
                sub.style.color = Felt.BrownDim;
                Fonts.Bold(sub);
                sub.style.unityTextAlign = TextAnchor.MiddleCenter;
                sub.style.marginTop = sub.style.marginBottom = 0;
                sub.style.paddingTop = sub.style.paddingBottom = 0;
                Add(sub);
            }
            RegisterCallback<PointerEnterEvent>(_ => { hover = true; Paint(); });
            RegisterCallback<PointerLeaveEvent>(_ => { hover = down = false; Paint(); });
            RegisterCallback<PointerDownEvent>(_ =>
            {
                if (!enabled) return;
                down = true;
                Paint();
            });
            RegisterCallback<PointerUpEvent>(e =>
            {
                var was = down;
                down = false;
                Paint();
                if (!enabled || !was || GameRoot.I.Screen?.InputEnabled == false) return;
                e.StopPropagation();
                Sfx.Press(this.onClick);
            });
            Paint();
            parent?.Add(this);
        }

        /// <summary>The plain button color means sand paper; any other color (a selected tab) dyes the paper toward it.</summary>
        Color Cloth()
        {
            var b = Palette.Button;
            if (Mathf.Abs(baseColor.r - b.r) < 0.01f && Mathf.Abs(baseColor.g - b.g) < 0.01f && Mathf.Abs(baseColor.b - b.b) < 0.01f) return Felt.Sand;
            return Color.Lerp(Felt.Sand, baseColor, 0.45f);
        }

        void Paint()
        {
            var cloth = Cloth();
            sheet.Look = Felt.Patch.Button(cloth);
            // A dark dye (a selected tab) takes cream text.
            var dark = Felt.IsDark(cloth);
            label.style.color = dark ? Felt.Cream : Felt.Brown;
            if (sub != null) sub.style.color = dark ? Felt.Cream : Felt.BrownDim;
            var lift = !enabled ? 0 : down ? 1 : hover ? -2 : 0;
            var scale = down && enabled ? 0.97f : 1;
            style.translate = new Translate(0, lift);
            style.scale = new Scale(Vector3.one * scale);
            style.opacity = enabled ? 1 : 0.5f;
            still.Follow(new Vector2(0, lift), scale, 0);
            // Only the still area feels the mouse (Tooltip.Attach switches the owner's picking on: off again here).
            pickingMode = PickingMode.Ignore;
        }

        readonly StillHit still;

        public new UiButton SetEnabled(bool on)
        {
            enabled = on;
            Paint();
            return this;
        }

        public bool Enabled => enabled;

        public UiButton SetText(string text, string sublabel = null)
        {
            label.text = text;
            if (sub != null && sublabel != null) sub.text = sublabel;
            return this;
        }

        public UiButton SetColor(Color c)
        {
            baseColor = c;
            Paint();
            return this;
        }

        public void Click()
        {
            if (enabled) onClick?.Invoke();
        }

        /// <summary>
        /// A key pressed it (UiKeys): the same path as a mouse press, so it sounds and acts the same (Sfx.Press, nothing
        /// while the screen takes no input or the button is off), with the press look for a moment.
        /// </summary>
        public void Press()
        {
            if (!enabled || GameRoot.I?.Screen?.InputEnabled == false) return;
            down = true;
            Paint();
            schedule.Execute(() =>
            {
                down = false;
                Paint();
            }).StartingIn(110);
            Sfx.Press(onClick);
        }

        VisualElement keyTag, ring;
        static readonly Color PickedRim = Design.Hex(0xc9a227);

        /// <summary>How far a key tag sticks out above its button's top edge.</summary>
        public const float TagRise = 9;

        /// <summary>
        /// The key that presses it, drawn as the fight buttons draw theirs: an ink dot with the letter at the top-left corner
        /// (`beside`: left of the button, for small ones like "+" and Undo). Null takes it away.
        /// </summary>
        public UiButton KeyTag(string text, bool beside = false)
        {
            keyTag?.RemoveFromHierarchy();
            keyTag = null;
            if (string.IsNullOrEmpty(text)) return this;
            if (beside)
            {
                const float size = 22;
                keyTag = Felt.SewnButton(this, -size - 8, (height - size) / 2, text, size, 15);
            }
            else keyTag = Felt.SewnButton(this, -7, -TagRise, text, 26, 15);
            return this;
        }

        public string KeyTagText => keyTag?.Q<Label>()?.text;

        /// <summary>The picked one of a row the arrows move (UiKeys.Row): a gold frame around it.</summary>
        public bool Picked
        {
            get => ring != null && ring.style.display != DisplayStyle.None;
            set
            {
                if (ring == null)
                {
                    if (!value) return;
                    ring = new VisualElement { pickingMode = PickingMode.Ignore, name = "picked" };
                    Ui.Place(ring, -7, -7);
                    Ui.Size(ring, width + 14, height + 14);
                    Ui.Round(ring, 12);
                    Ui.Border(ring, 3.5f, PickedRim);
                    Insert(0, ring);
                }
                ring.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                hover = value;
                Paint();
            }
        }
    }

    /// <summary>
    /// The part of a button that feels the mouse, kept where the button rests (his note 9, 2026-12-07: "close button is
    /// jumping up and down and twitches"). A button that lifts or shrinks under the mouse took its own edge out from under a
    /// mouse resting near that edge, dropped back, and lifted again, every frame or two. This invisible child undoes the
    /// button's move (lift, press, shrink and turn), so the area that feels the mouse stays the resting one whatever the
    /// button shows; the button still gets the mouse's events (they come up from its child). The button itself is not
    /// picked (`PickingMode.Ignore`, set again on every repaint): picked at its lifted place it kept a hover alive in the
    /// lip above its resting top edge, and a press there moved it down from under the mouse and lost the click.
    /// </summary>
    public class StillHit : VisualElement
    {
        public StillHit(VisualElement owner, float width, float height)
        {
            name = "still hit";
            pickingMode = PickingMode.Position;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.width = width;
            style.height = height;
            style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            owner.Insert(0, this);
        }

        /// <summary>
        /// What undoes its owner's move about the same middle: `translate` and `scale` on an owner that rests turned by
        /// `rotate` degrees (UI Toolkit applies translate, then the turn, then the scale). The turn is part of the resting
        /// place and stays; the move is undone by 1 / scale and the translate turned back and shrunk: -R⁻¹·t / s.
        /// </summary>
        public static (Vector2 translate, float scale) Undo(Vector2 translate, float scale, float rotate)
        {
            var s = Mathf.Abs(scale) < 1e-4f ? 1e-4f : scale;
            var back = Quaternion.Euler(0, 0, -rotate) * new Vector3(translate.x, translate.y, 0);
            return (-new Vector2(back.x, back.y) / s, 1 / s);
        }

        /// <summary>Keep to the resting place after the owner (resting turned by `rotate`) moved by `translate` and `scale`.</summary>
        public void Follow(Vector2 translate, float scale, float rotate)
        {
            var (t, s) = Undo(translate, scale, rotate);
            style.translate = new Translate(t.x, t.y);
            style.scale = new Scale(new Vector3(s, s, 1));
        }
    }

    /// <summary>
    /// HP / MP / XP bar (Bar.ts): a paper strip in a dark brown groove, the "cur / max" label in cream, and a pale
    /// trail of the strip when it drops. (x, y) = left edge, middle. Its own colors stay (FeltPass leaves it alone).
    /// </summary>
    public class UiBar : VisualElement
    {
        readonly VisualElement fill, chip;
        readonly Label label;
        readonly float inner;
        readonly string prefix;
        float shown = -1, chipShown = -1;
        Anim.Handle fillTween, chipTween;

        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        public UiBar(VisualElement parent, float x, float y, float width, float height, Color color, string prefix = "")
        {
            this.prefix = prefix;
            var cloth = Same(color, Palette.Hp) ? Felt.Hp : Same(color, Palette.Mp) ? Felt.Mp : Same(color, Palette.Xp) ? Design.Hex(0xc9a227) : color;
            Ui.Place(this, x, y - height / 2);
            Ui.Size(this, width, height);
            pickingMode = PickingMode.Ignore;
            AddToClassList(FeltPass.Keep);
            var seed = Ui.Seed(prefix) + (int)width;
            Ui.Rect(this, 0, 0, width, height, Felt.Groove, 3);
            inner = width - 6;
            chip = Strip(Color.Lerp(cloth, Felt.Groove, 0.55f), height);
            fill = Strip(cloth, height);
            label = Ui.Text(this, width / 2, height / 2, "", Mathf.Max(15, height - 8), Felt.Cream, false, 0.5f, 0.5f);
            Fonts.Heavy(label);
            label.style.unityTextOutlineWidth = 0.2f;
            label.style.unityTextOutlineColor = Design.Hex(0x1a1410);
            parent?.Add(this);
        }

        /// <summary>A paper strip in its own clip: it slides in from the left, so its right end always shows.</summary>
        VisualElement Strip(Color color, float height)
        {
            var clip = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(clip, 3, 3);
            Ui.Size(clip, inner, height - 6);
            clip.style.overflow = Overflow.Hidden;
            Ui.Round(clip, 2);
            Add(clip);
            return Ui.Rect(clip, -inner, 0, inner, height - 6, color, 2);
        }

        void ShowFill(float w) => fill.style.left = w - inner;

        void ShowChip(float w)
        {
            chipShown = w;
            chip.style.left = w - inner;
        }

        public UiBar SetValue(double current, double max, bool animate = true)
        {
            var ratio = max > 0 ? Mathf.Clamp01((float)(current / max)) : 0;
            var target = inner * ratio;
            var from = shown < 0 ? target : shown;
            fillTween?.Stop();
            chipTween?.Stop();
            if (!animate || shown < 0)
            {
                ShowFill(target);
                ShowChip(target);
            }
            else if (target < from)
            {
                fillTween = Anim.Float(from, target, 0.12f, ShowFill);
                chipTween = Anim.Float(chipShown < 0 ? from : chipShown, target, 0.45f, ShowChip, Ease.CubicIn, 0.35f);
            }
            else
            {
                ShowChip(target);
                fillTween = Anim.Float(from, target, 0.4f, ShowFill);
            }
            shown = target;
            label.text = $"{prefix}{Math.Max(0, Math.Round(current))} / {max}";
            return this;
        }
    }

    /// <summary>
    /// Dimmed overlay + a centered cream sheet on a green one, with a title; content goes in `Content`, positioned from the
    /// panel's top-left (Modal.ts). The shade swallows clicks. Modals stack; Esc closes the top one. The X is an ink dot.
    /// </summary>
    public class UiModal
    {
        public readonly VisualElement Root, Panel, Content;
        public readonly float Width, Height;
        public bool Closed { get; private set; }
        readonly Action onClose;

        static readonly List<UiModal> open = new List<UiModal>();
        public static int OpenCount { get { open.RemoveAll(m => m.Closed || m.Root.panel == null); return open.Count; } }
        public static UiModal Top { get { open.RemoveAll(m => m.Closed || m.Root.panel == null); return open.Count > 0 ? open[open.Count - 1] : null; } }

        /// <param name="log">The panel's name in the play record (PlayLog) when the title changes (an NPC's name); else the title.</param>
        public UiModal(float width, float height, string title, Action onClose = null, bool closeButton = true, string log = null)
        {
            Width = width;
            Height = height;
            this.onClose = onClose;
            var parent = GameRoot.I.Screen.Root;
            Root = new VisualElement { pickingMode = PickingMode.Position };
            Ui.Place(Root, 0, 0);
            Ui.Size(Root, Design.Width, Design.Height);
            Root.style.backgroundColor = new Color(0.13f, 0.1f, 0.07f, 0.45f);
            parent.Add(Root);
            var left = (Design.Width - width) / 2;
            top = (Design.Height - height) / 2;
            Panel = Ui.Sheet(Root, left, top, width, height, true, Felt.Patch.Menu());
            var heading = Ui.Text(Panel, width / 2, 32, title, 30, Felt.Text, false, 0.5f, 0.5f);
            Fonts.Title(heading);
            Content = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(Content, 0, 0);
            Ui.Size(Content, width, height);
            Panel.Add(Content);
            hasX = closeButton && onClose != null;
            if (hasX) CloseSeal(Panel, width - 50, 12, () => Close(onClose));
            Sfx.Menu("page");
            Root.style.opacity = 0;
            Anim.Float(0, 1, 0.15f, v => Root.style.opacity = v, Ease.Linear);
            Anim.Float(24, 0, 0.2f, v => Panel.style.top = top + v, Ease.BackOut);
            open.Add(this);
            PlayLog.PanelOpen(this, log ?? title);
            // Closed, or gone with its screen: either way it is off the panel.
            Root.RegisterCallback<DetachFromPanelEvent>(e =>
            {
                if ((object)e.target == Root) PlayLog.PanelClose(this);
            });
        }

        /// <summary>The close button: an ink dot with an X, a little bigger on hover.</summary>
        static void CloseSeal(VisualElement parent, float x, float y, Action run)
        {
            var hit = new VisualElement { pickingMode = PickingMode.Position, name = "close" };
            Ui.Place(hit, x, y);
            Ui.Size(hit, 38, 38);
            hit.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            Felt.SewnButton(hit, 4, 4, "X", 30, 16);
            hit.RegisterCallback<PointerEnterEvent>(_ => hit.style.scale = new Scale(Vector3.one * 1.1f));
            hit.RegisterCallback<PointerLeaveEvent>(_ => hit.style.scale = new Scale(Vector3.one));
            hit.RegisterCallback<PointerUpEvent>(e =>
            {
                if (GameRoot.I.Screen?.InputEnabled == false) return;
                e.StopPropagation();
                Sfx.Press(run);
            });
            parent.Add(hit);
        }

        public void Clear() => Content.Clear();

        readonly bool hasX;
        VisualElement escTag;

        /// <summary>"Esc" drawn just left of the X, on its middle line (the window closes on Esc). Once; nothing without an X.</summary>
        public UiModal EscTag()
        {
            if (!hasX || escTag != null) return this;
            // The X's dot spans Width - 46 .. Width - 16, middle 31; the pill (38 wide, 26 tall) ends 8 px left of it.
            escTag = Felt.SewnButton(Panel, Width - 86, 18, "Esc", 26, 15);
            return this;
        }

        /// <summary>Tests and pictures: the drawn "Esc" beside the X, or null.</summary>
        public string EscTagText => escTag?.Q<Label>()?.text;

        float top;

        /// <summary>The clear space every card keeps between its lowest line of text and the key tags on the buttons under it.</summary>
        public const float TextGap = 14;

        /// <summary>
        /// How far the buttons must move down (0: none) so the text ending at `textBottom` stays `TextGap` clear of a key
        /// tag on a button whose top is at `buttonTop` (the tag sticks out `UiButton.TagRise` above it).
        /// </summary>
        public static float PushFor(float textBottom, float buttonTop) =>
            Mathf.Max(0, Mathf.Ceil(textBottom + TextGap - (buttonTop - UiButton.TagRise)));

        /// <summary>How much taller the card has grown than it was made (Grow).</summary>
        public float Grown { get; private set; }

        /// <summary>The card grows `by` taller and stays centered (text that runs long pushes its buttons down by as much).</summary>
        public void Grow(float by)
        {
            if (by <= 0 || Closed) return;
            Grown += by;
            Ui.Size(Panel, Width, Height + Grown);
            Ui.Size(Content, Width, Height + Grown);
            top = (Design.Height - Height - Grown) / 2;
            Panel.style.top = top;
        }

        public void Close(Action after = null)
        {
            if (Closed) return;
            Closed = true;
            Root.RemoveFromHierarchy();
            open.Remove(this);
            after?.Invoke();
        }

        /// <summary>Esc's own job in this window, before closing it; true when it did something else (a talk's pages jump to the last).</summary>
        public Func<bool> OnEscape;

        /// <summary>Close as its X does: with its close action (the fight menu's resume, a card's Later), skipping Esc's own job.</summary>
        public void CloseAsX() => Close(onClose);

        /// <summary>Esc: close with the close action (if it has an X button), else just close.</summary>
        public void Escape()
        {
            if (OnEscape != null && OnEscape()) return;
            Close(onClose);
        }
    }

    /// <summary>Top-left status block on a paper sheet: name, level, HP, MP, XP, gold (Hud.ts).</summary>
    public class Hud
    {
        readonly Label nameText, goldText, nextText;
        readonly UiBar hp, mp, xp;
        public readonly VisualElement Root;

        /// <summary>
        /// What the hero is levelling toward: the next level skill's book as the Skills button says it (Hub.NextSkill: "Unread
        /// book: Second Wind", "War Cry book: 2 more wins", "Level 3: War Cry book"), or else the next level that lets another
        /// book be read ("Level 11: can read the Frost Nova book"). Null when no level ahead holds anything.
        /// </summary>
        public static string NextUnlock(Rules.Player player)
        {
            // A block hero: only a level book that brings him a card (none left: no line); skill books to read are the old fight's.
            var levelBook = Rules.Hub.NextSkill(player, BlockMode.Fights);
            if (levelBook != null || BlockMode.Fights) return levelBook;
            var pool = Rules.Books.Spellbook(player).Where(e => !e.Known && e.Level > player.Level && e.Group != "level").ToList();
            if (pool.Count == 0) return null;
            var level = pool.Min(e => e.Level);
            var names = pool.Where(e => e.Level == level).Select(e => e.Skill.Name).ToList();
            return names.Count == 1 ? $"Level {level}: can read the {names[0]} book" : $"Level {level}: can read {names.Count} more skill books";
        }

        /// <param name="player">Given: the sheet grows a line for what the next levels bring (`NextUnlock`).</param>
        public Hud(VisualElement parent, float x, float y, Rules.Player player = null)
        {
            var next = player != null ? NextUnlock(player) : null;
            // Block fights have no MP: the MP bar goes and the XP bar moves up into its place.
            var noMp = BlockMode.Fights;
            var lift = noMp ? 32 : 0;
            Root = Ui.Panel(parent, x, y, 340, (next != null ? 170 : 150) - lift, 0.85f, false);
            if (next != null) nextText = Ui.Text(Root, 170, 149 - lift, next, 15, Felt.TextDim, false, 0.5f, 0.5f);
            nameText = Ui.Text(Root, 18, 10, "", 23, Felt.Text);
            Fonts.Title(nameText);
            goldText = Ui.Text(Root, 322, 13, "", 20, Felt.Gold, false, 1, 0);
            Fonts.Heavy(goldText);
            hp = new UiBar(Root, 16, 58, 308, 24, Palette.Hp, "HP ");
            mp = new UiBar(Root, 16, 90, 308, 24, Palette.Mp, "MP ");
            if (noMp) mp.style.display = DisplayStyle.None;
            xp = new UiBar(Root, 16, 124 - lift, 308, 18, Palette.Xp, "XP ");
        }

        public void Refresh(Rules.Player player, bool animate = true)
        {
            nameText.text = $"{player.Name}  ·  Lv {player.Level}";
            goldText.text = $"{player.Gold} g";
            hp.SetValue(player.Hp, player.MaxHp, animate);
            mp.SetValue(player.Mp, player.MaxMp, animate);
            xp.SetValue(player.Xp, player.XpNeeded, animate);
            if (nextText != null) nextText.text = NextUnlock(player) ?? "";
        }
    }
}
