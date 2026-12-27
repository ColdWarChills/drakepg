using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What all of the road's menus are built from. Their forms are those players know (2026-12-25, his six pictures of games that "are really clear and
    /// understandable"); their dress is a PC game's since that evening (his "now it looks really good. still very mobiley, maybe slightly too childish"):
    /// two materials, dark slate and paper, and one thin line of bronze; flat plates without a lip or a gloss; names in letters with serifs. Strong colour
    /// and a thick ink line belong to the heroes and the monsters alone, and to the one thing to press. The rules of it:
    /// red goes to a fight, gold is the one press a page is for, green is better, bought or in use; each thing is said once; no letters under 16 px;
    /// a press acts when the button goes down; and nothing is said only to who points at it.
    /// Three voices: names and titles (Name), words to press and numbers (Say with `big`), everything else plain.
    /// Places are design px (1280 x 720); a word's place is the upper left of its line. Shapes are the painter's (RoadCut.Fill), signs are pictures
    /// (scripts/climb_kit.py).
    /// </summary>
    internal static class RoadKit
    {
        /// <summary>Night round everything, slate for a board, the lighter field at its top, a hollow in it, the hair line that parts two things, the bronze line
        /// round a board and the same one lit; paper; and the words: plain, quiet, what can be spent or chosen now, better, not enough; dark ones on paper.</summary>
        public static readonly Color Ink = Design.Hex(0x120f17), Panel = Design.Hex(0x1f1b26), Head = Design.Hex(0x2a2533), Low = Design.Hex(0x17131d), Hair = Design.Hex(0x3c3549),
            Bronze = Design.Hex(0xa8794a), Lit = Design.Hex(0xd9b377), Card = Design.Hex(0xe6d7b4), CardLine = Design.Hex(0xb89f73),
            Text = Design.Hex(0xefe4cc), Dim = Design.Hex(0xa9a096), Gold = Design.Hex(0xe0b458), Green = Design.Hex(0xa5c46c), Red = Design.Hex(0xe0705e), Dark = Design.Hex(0x2c2118), Brown = Design.Hex(0x5f4630),
            Shade = new Color(.035f, .027f, .055f, .5f), Veil = Design.Hex(0x0d0a12);

        /// <summary>A slot: a hollow in the board, a plate on it that can be pressed, the chosen one.</summary>
        public enum Slot { Deep, Up, On }

        /// <summary>A button: gold is the page's one press, plain is all else, off cannot be pressed now. (Red is the banner that goes to a fight, RoadGo.)</summary>
        public enum Push { Pay, Plain, Off }

        // --- Masks ---

        /// <summary>The kinds of heroes (2026-12-27, the designer's "a proper menu for heroes, where we can see if they are melee, ranged, magic or whatever fits our heroes, like
        /// support"), as such games name them: who strikes from near, who from afar, who by magic, who is there for the others. Three who had only seen their pictures and one line
        /// each sorted them all alike. It is a word to choose by, and no rule asks for it.</summary>
        public static readonly string[] Sorts = { "Melee", "Ranged", "Magic", "Support" };
        public static int Sort(int kind) => kind == 0 ? 1 : kind == 1 || kind == 5 ? 2 : kind == 3 || kind == 10 || kind == 13 ? 3 : 0;
        public static string Role(int kind) => Sorts[Sort(kind)];
        /// <summary>And its line sign (scripts/climb_kit.py).</summary>
        public static string RoleMark(int kind) => Marks[Sort(kind)];
        public static readonly string[] Marks = { "melee", "ranged", "magic", "support" };
        /// <summary>The ground behind him: the pool of light he stands in, or the field round it.</summary>
        public static Color Ground(int kind, bool light) => Design.Hex(kind == 0 ? light ? 0x3f6fb0 : 0x233f70 : kind == 1 ? light ? 0x9c3a2a : 0x5a2026 : kind == 3 ? light ? 0x4f7a42 : 0x28493a :
            kind == 5 ? light ? 0x4f8fb8 : 0x28557a : kind == 6 ? light ? 0x6f6b80 : 0x45414f : kind == 10 ? light ? 0x8a4474 : 0x4e2648 : kind == 11 ? light ? 0x2b7f7c : 0x17474d : kind == 12 ? light ? 0x8672b4 : 0x443668 : kind == 13 ? light ? 0x5a66b4 : 0x2c3272 : light ? 0x9c7142 : 0x5d3d28);
        /// <summary>What he stands on.</summary>
        public static Color Floor(int kind) => Design.Hex(kind == 0 ? 0x16284a : kind == 1 ? 0x35151d : kind == 3 ? 0x183028 : kind == 5 ? 0x1a3550 : kind == 6 ? 0x2c2936 : kind == 10 ? 0x2f1730 : kind == 11 ? 0x0f2c33 : kind == 12 ? 0x261e40 : kind == 13 ? 0x1a1d46 : 0x38241d);
        /// <summary>The same three for who is not his yet.</summary>
        public static readonly Color ShutLight = Design.Hex(0x332d40), ShutDark = Design.Hex(0x262130), ShutFloor = Design.Hex(0x1b1722);
        /// <summary>The name his pictures go by: ui_face_, ui_shape_, ui_talent_.</summary>
        public static string Key(int kind) => kind == 0 ? "ranger" : kind == 1 ? "fire" : kind == 3 ? "thorn" : kind == 5 ? "frost" : kind == 6 ? "stone" : kind == 10 ? "hyena" : kind == 11 ? "hare" : kind == 12 ? "mosquito" : kind == 13 ? "llama" : "ram";

        // --- Shapes ---

        /// <summary>A rectangle with round corners, clockwise.</summary>
        public static Vector2[] Round(float x, float y, float w, float h, float r) => Round(x, y, w, h, r, r);

        /// <summary>`top` and `foot`: how round its upper and its lower corners are.</summary>
        public static Vector2[] Round(float x, float y, float w, float h, float top, float foot)
        {
            var pts = new List<Vector2>(28);
            void Turn(float cx, float cy, float r, float from)
            {
                if (r < .1f) { pts.Add(new Vector2(cx, cy)); return; }
                for (int i = 0; i <= 6; i++) { float a = (from + 15 * i) * Mathf.Deg2Rad; pts.Add(new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a))); }
            }
            Turn(x + w - top, y + top, top, 270);
            Turn(x + w - foot, y + h - foot, foot, 0);
            Turn(x + foot, y + h - foot, foot, 90);
            Turn(x + top, y + top, top, 180);
            return pts.ToArray();
        }

        static Vector2[] Pts(params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return pts;
        }

        public static void Fill(MeshGenerationContext ctx, Color c, params float[] xy) => RoadCut.Fill(ctx, Pts(xy), c);

        /// <summary>A plain rectangle.</summary>
        public static void Flat(MeshGenerationContext ctx, float x, float y, float w, float h, Color c) => Fill(ctx, c, x, y, x + w, y, x + w, y + h, x, y + h);

        /// <summary>What of the shape lies inside this rectangle; the shape runs clockwise and has no dents. Null: nothing.</summary>
        public static Vector2[] Within(Vector2[] shape, float x0, float y0, float x1, float y1)
        {
            var pts = new List<Vector2>(shape);
            for (int side = 0; side < 4 && pts.Count > 0; side++)
            {
                float In(Vector2 p) => side == 0 ? p.x - x0 : side == 1 ? x1 - p.x : side == 2 ? p.y - y0 : y1 - p.y;
                var to = new List<Vector2>(pts.Count + 4);
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                    float da = In(a), db = In(b);
                    if (da >= 0) to.Add(a);
                    if (da >= 0 != db >= 0) to.Add(Vector2.Lerp(a, b, da / (da - db)));
                }
                pts = to;
            }
            return pts.Count < 3 ? null : pts.ToArray();
        }

        // --- Boards ---

        /// <summary>How far a corner is cut: of a board, of a button, of a slot or a card.</summary>
        const float Cut = 8, KnobCut = 5, SlotCut = 4;

        /// <summary>A board of slate with its line of bronze. `head`: how high the lighter field at its top is; `gold`: its line is gold, something can be had there.</summary>
        public static VisualElement Frame(VisualElement on, float x, float y, float w, float h, bool gold = false, float head = 0) =>
            RoadCut.Part(on, x, y, w, h, ctx => PaintFrame(ctx, w, h, gold ? Gold : Bronze, head));

        static void PaintFrame(MeshGenerationContext ctx, float w, float h, Color line, float head)
        {
            const float night = 2, i = night + 1.5f, c = Cut - 1.4f;
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, Cut), Ink);
            RoadCut.Fill(ctx, RoadCut.Box(night, night, w - 2 * night, h - 2 * night, Cut - .8f), line);
            RoadCut.Fill(ctx, RoadCut.Box(i, i, w - 2 * i, h - 2 * i, c), Panel);
            if (head > 0)
            {
                Fill(ctx, Head, i + c, i, w - i - c, i, w - i, i + c, w - i, head, i, head, i, i + c);
                Flat(ctx, i, head, w - 2 * i, 1.4f, Hair);
            }
            // At each corner the line is doubled for a short way, as on an engraved plate.
            if (w < 150 || h < 100) return;
            var thin = Color.Lerp(Panel, line, .45f);
            const float at = 7.5f, long_ = 30, cc = Cut - 3.6f;
            for (int k = 0; k < 4; k++)
            {
                float X(float a) => k % 2 == 0 ? a : w - a;
                float Y(float a) => k < 2 ? a : h - a;
                RoadCut.Line(ctx, thin, 1.1f, new Vector2(X(at + long_), Y(at)), new Vector2(X(at + cc), Y(at)), new Vector2(X(at), Y(at + cc)), new Vector2(X(at), Y(at + long_ * .62f)));
            }
        }

        /// <summary>A card of paper: an ink line, a thin one inside it, a hard shade under it.</summary>
        public static VisualElement Paper(VisualElement on, float x, float y, float w, float h, Color? fill = null)
        {
            var ink = fill ?? Card;
            return RoadCut.Part(on, x, y, w, h, ctx => PaintPaper(ctx, w, h, ink));
        }

        public static void PaintPaper(MeshGenerationContext ctx, float w, float h, Color fill)
        {
            RoadCut.Fill(ctx, RoadCut.Box(-2, 4, w, h, SlotCut), Shade);
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, SlotCut), Ink);
            RoadCut.Fill(ctx, RoadCut.Box(2, 2, w - 4, h - 4, SlotCut - .8f), fill);
            RoadCut.Rim(ctx, RoadCut.Box(6, 6, w - 12, h - 12, SlotCut - 1), Color.Lerp(fill, CardLine, .85f), 1.1f);
        }

        /// <summary>The line round a chosen card or slot, just outside of w x h.</summary>
        public static void PaintChosen(MeshGenerationContext ctx, float w, float h, Color? c = null) => RoadCut.Rim(ctx, RoadCut.Box(-2, -2, w + 4, h + 4, SlotCut + 1.2f), c ?? Gold, 2.4f);

        /// <summary>A thin line across a board.</summary>
        public static void Line(VisualElement on, float x, float y, float w, Color? c = null) => Ui.Rect(on, x, y, w, 1.4f, c ?? Hair);

        // --- Slots ---

        /// <summary>A place in a board, seen only. Its look can change: Look.</summary>
        internal class Hole : VisualElement
        {
            readonly float w, h;
            Slot look;
            float lit;

            public Hole(VisualElement on, float x, float y, float w, float h, Slot look)
            {
                (this.w, this.h, this.look) = (w, h, look);
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, w, h);
                on.Add(this);
                generateVisualContent += Paint;
            }

            public Slot Look { get => look; set { if (look != value) { look = value; MarkDirtyRepaint(); } } }
            /// <summary>The pointer is on it: 0 to 1.</summary>
            public float Lit { set { if (lit != value) { lit = value; MarkDirtyRepaint(); } } }

            void Paint(MeshGenerationContext ctx)
            {
                bool on = look == Slot.On;
                Color edge = on ? Gold : Color.Lerp(look == Slot.Up ? Design.Hex(0x453d55) : Design.Hex(0x2c2637), RoadKit.Lit, .75f * lit),
                    fill = look == Slot.Deep ? Color.Lerp(Low, Head, .6f * lit) : Color.Lerp(on ? Design.Hex(0x2f2939) : Head, Color.white, .06f * lit);
                float line = on ? 2 : 1.3f;
                RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, SlotCut), edge);
                RoadCut.Fill(ctx, RoadCut.Box(line, line, w - 2 * line, h - 2 * line, SlotCut - .6f * line), fill);
            }
        }

        public static Hole MakeSlot(VisualElement on, float x, float y, float w, float h, Slot look = Slot.Deep) => new Hole(on, x, y, w, h, look);

        /// <summary>A slot one can press.</summary>
        public static Hole Tap(VisualElement on, float x, float y, float w, float h, Slot look, string id, Action down, Action<bool> over = null)
        {
            var e = new Hole(on, x, y, w, h, look) { name = id, pickingMode = PickingMode.Position };
            e.RegisterCallback<PointerEnterEvent>(_ => { e.Lit = 1; Sfx.Once("tap", 1.2f, .05f); over?.Invoke(true); });
            e.RegisterCallback<PointerLeaveEvent>(_ => { e.Lit = 0; over?.Invoke(false); });
            e.RegisterCallback<PointerDownEvent>(ev => { if (ev.button != 0) return; ev.StopPropagation(); down?.Invoke(); });
            return e;
        }

        // --- Buttons ---

        static readonly Dictionary<Push, Color[]> Pushes = new Dictionary<Push, Color[]>
        {
            // Its face, the thin light along its top, its edge at rest and with the pointer on it, its words.
            { Push.Pay, new[] { Design.Hex(0xd9a441), Design.Hex(0xf0cd84), Design.Hex(0xa8742a), Design.Hex(0xfff0c4), Design.Hex(0x2a1c12) } },
            { Push.Plain, new[] { Design.Hex(0x3a3446), Design.Hex(0x5a5169), Design.Hex(0x4c4459), Design.Hex(0xd9b377), Design.Hex(0xefe4cc) } },
            { Push.Off, new[] { Design.Hex(0x2a2632), Design.Hex(0x322d3c), Design.Hex(0x383242), Design.Hex(0x383242), Design.Hex(0x8f8896) } }
        };
        public static Color Words(Push of) => Pushes[of][4];

        /// <summary>A flat plate one presses: what feels the pointer stays, its face goes a px down. What stands on it goes into Face.</summary>
        internal sealed class Knob : VisualElement
        {
            readonly float w, h;
            readonly VisualElement under;
            Push look;
            float lit, down;
            bool over;
            /// <summary>Lit from outside: the pointer is on the card it belongs to.</summary>
            public bool Lights;
            /// <summary>Words and signs go in here.</summary>
            public readonly VisualElement Face;
            /// <summary>What it is pressed for; on one that is off it is asked all the same, to say why.</summary>
            public Action Act;
            /// <summary>Its one word, if it has only that: it takes the colour that goes with the look.</summary>
            public Label Word;

            public Knob(VisualElement on, float x, float y, float w, float h, Push look, string id, Action act)
            {
                (this.w, this.h, this.look, Act) = (w, h, look, act);
                name = id;
                pickingMode = PickingMode.Position;
                Ui.Place(this, x, y);
                Ui.Size(this, w, h);
                on.Add(this);
                under = RoadCut.Part(this, 0, 0, w, h, Paint);
                Face = RoadCut.Part(this, 0, 0, w, h);
                Face.usageHints = UsageHints.DynamicTransform;
                RegisterCallback<PointerEnterEvent>(_ => { over = true; if (this.look != Push.Off) Sfx.Once("tap", 1.2f, .05f); });
                RegisterCallback<PointerLeaveEvent>(_ => over = false);
                RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0) return;
                    e.StopPropagation();
                    down = 1;
                    if (this.look != Push.Off) Sfx.Play("click");
                    Act?.Invoke();
                });
                // It settles by itself, whoever holds it.
                schedule.Execute(Move).Every(0);
            }

            public Push Look { get => look; set { if (look != value) { look = value; under.MarkDirtyRepaint(); if (Word != null) Word.style.color = Words(value); } } }

            void Move(TimerState t)
            {
                float dt = Mathf.Min(t.deltaTime * .001f, .05f), to = (over || Lights) && look != Push.Off ? 1 : 0;
                if (lit == to && down <= 0) return;
                lit = Mathf.MoveTowards(lit, to, dt * 11);
                down = Mathf.Max(0, down - dt * 7);
                Face.style.translate = new Translate(0, 1.4f * Pressed);
                under.MarkDirtyRepaint();
            }

            float Pressed => Mathf.Clamp01(down * 1.6f);

            void Paint(MeshGenerationContext ctx)
            {
                var ink = Pushes[look];
                float y = 1.4f * Pressed;
                Color face = Color.Lerp(Color.Lerp(ink[0], Color.white, .09f * lit), Ink, .22f * Pressed);
                RoadCut.Fill(ctx, RoadCut.Box(0, y, w, h - y, KnobCut), Ink);
                RoadCut.Fill(ctx, RoadCut.Box(1.5f, 1.5f + y, w - 3, h - 3 - y, KnobCut - .6f), Color.Lerp(ink[2], ink[3], lit));
                RoadCut.Fill(ctx, RoadCut.Box(3, 3 + y, w - 6, h - 6 - y, KnobCut - 1.2f), face);
                if (Pressed < .5f) Flat(ctx, 7, 3, w - 14, 1.3f, ink[1]);
            }
        }

        /// <summary>A button with one word on it.</summary>
        public static Knob Button(VisualElement on, float x, float y, float w, float h, Push look, string word, float size, string id, Action act)
        {
            var b = new Knob(on, x, y, w, h, look, id, act);
            if (word != null) Row(b.Face, 0, 0, w, h).Add(b.Word = In(word, size, Words(look), true));
            return b;
        }

        /// <summary>"Level up", the sheet of paper, 40: what a page's gold button says. Changed with Say.</summary>
        internal sealed class Price
        {
            readonly Knob on;
            readonly Label word, much;
            readonly VisualElement sign;

            public Price(Knob on, float size, float w, float h)
            {
                this.on = on;
                var row = Row(on.Face, 0, 0, w, h);
                row.Add(word = In("", size, Words(on.Look), true));
                row.Add(sign = SignIn("paper", size * 1.1f, size * .6f));
                row.Add(much = In("", size, Words(on.Look), true, size * .3f));
            }

            /// <summary>`price` under 0: only the word.</summary>
            public void Say(string what, int price, Push look)
            {
                on.Look = look;
                word.text = what;
                much.text = price < 0 ? "" : price.ToString();
                sign.style.display = much.style.display = price < 0 ? DisplayStyle.None : DisplayStyle.Flex;
                sign.style.opacity = look == Push.Off ? .55f : 1;
                word.style.color = Words(look);
                // Too dear: the number is what stands in the way.
                much.style.color = look == Push.Off ? Red : Words(look);
            }
        }

        // --- Words ---

        /// <summary>One line of plain words, (x, y) the upper left of it. `big`: the strong cut, for numbers and for what is pressed. `w`: as wide as this, `to` which
        /// side of it.</summary>
        public static Label Say(VisualElement on, float x, float y, string text, float size, Color c, bool big = false, float w = 0, TextAnchor to = TextAnchor.UpperLeft) =>
            Put(on, In(text, size, c, big), x, y + .05f * size, w, to);

        /// <summary>A name or a title: the letters with serifs. Its line stands as high as one of Say's of the same size.</summary>
        public static Label Name(VisualElement on, float x, float y, string text, float size, Color c, float w = 0, TextAnchor to = TextAnchor.UpperLeft) =>
            Put(on, NameIn(text, size, c), x, y - .066f * size, w, to);

        static Label Put(VisualElement on, Label l, float x, float y, float w, TextAnchor to)
        {
            l.style.position = Position.Absolute;
            l.style.left = x;
            l.style.top = y;
            if (w > 0) { l.style.width = w; l.style.unityTextAlign = to; }
            on.Add(l);
            return l;
        }

        /// <summary>The same in the middle of `w`.</summary>
        public static Label Mid(VisualElement on, float x, float y, float w, string text, float size, Color c, bool big = false) => Say(on, x, y, text, size, c, big, w, TextAnchor.UpperCenter);

        /// <summary>The same at the right end of `w`.</summary>
        public static Label Right(VisualElement on, float x, float y, float w, string text, float size, Color c, bool big = false) => Say(on, x, y, text, size, c, big, w, TextAnchor.UpperRight);

        /// <summary>Several lines, broken where they reach `w`.</summary>
        public static Label Lines(VisualElement on, float x, float y, float w, string text, float size, Color c, bool big = false, TextAnchor to = TextAnchor.UpperLeft)
        {
            var l = Say(on, x, y, text, size, c, big, w, to);
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        /// <summary>Words that stand on the picture itself, without a board: a dark shade close behind them. (Unity's own line round a letter takes as much
        /// from the letter as it adds outside: small words are eaten up by it.)</summary>
        public static T Hard<T>(T l, float low = 1.4f) where T : Label
        {
            l.style.textShadow = new TextShadow { offset = new Vector2(0, low), blurRadius = 3, color = Ink };
            return l;
        }

        /// <summary>A word that has no place yet: for a row.</summary>
        public static Label In(string text, float size, Color c, bool big = false, float off = 0)
        {
            var l = Bare(text, size, c, off);
            if (big) Fonts.Bold(l); else Fonts.Body(l);
            return l;
        }

        /// <summary>A name for a row.</summary>
        public static Label NameIn(string text, float size, Color c, float off = 0)
        {
            var l = Bare(text, size, c, off);
            Fonts.Title(l);
            return l;
        }

        static Label Bare(string text, float size, Color c, float off)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = c;
            l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.marginLeft = off;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            // In hundredths of the letters' size: this face has narrow gaps, and before a 1 none was left ("Level1").
            l.style.wordSpacing = 6;
            return l;
        }

        /// <summary>Words and signs side by side, in the middle of the place unless said otherwise. Put them in with In and SignIn.</summary>
        public static VisualElement Row(VisualElement on, float x, float y, float w, float h, Justify how = Justify.Center)
        {
            var row = RoadCut.Part(on, x, y, w, h);
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = how;
            row.style.alignItems = Align.Center;
            return row;
        }

        /// <summary>A key of the keyboard, `w` wide and 20 high: it does the same as what it stands beside.</summary>
        public static VisualElement Cap(VisualElement on, float x, float y, string key, float w = 20)
        {
            var e = RoadCut.Part(on, x, y, w, 20, ctx =>
            {
                RoadCut.Fill(ctx, Round(0, 0, w, 20, 4), Ink);
                RoadCut.Fill(ctx, Round(1.3f, 1.3f, w - 2.6f, 17.4f, 3), Design.Hex(0x2c2637));
                RoadCut.Fill(ctx, Round(1.3f, 1.3f, w - 2.6f, 14.8f, 3), Design.Hex(0x4c4459));
            });
            Mid(e, 0, -.6f, w, key, 15, Text, true);
            return e;
        }

        // --- Signs and pictures ---

        // Its picture shows one more on every side than the 48 it is drawn on.
        const float Over = 50 / 48f;

        /// <summary>A sign (ui_ic_...), `s` px wide, (x, y) its upper left.</summary>
        public static VisualElement Icon(VisualElement on, string name, float x, float y, float s)
        {
            var e = Pic(on, "ui_ic_" + name, x - s / 48, y - s / 48, s * Over, s * Over);
            return e;
        }

        /// <summary>Another sign in the same place.</summary>
        public static void Turn(VisualElement icon, string name)
        {
            var art = Art.Get("ui_ic_" + name);
            icon.style.backgroundImage = art != null ? new StyleBackground(art) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>A sign for a row.</summary>
        public static VisualElement SignIn(string name, float s, float off = 0)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Size(e, s * Over, s * Over);
            e.style.marginLeft = off;
            e.style.flexShrink = 0;
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            Turn(e, name);
            return e;
        }

        /// <summary>A picture by its key, as big as it fits into w x h.</summary>
        public static VisualElement Pic(VisualElement on, string key, float x, float y, float w, float h, float turned = 0)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x, y);
            Ui.Size(e, w, h);
            var art = Art.Get(key);
            if (art != null)
            {
                e.style.backgroundImage = new StyleBackground(art);
                e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
                e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            }
            if (turned != 0) e.style.rotate = new Rotate(new Angle(turned));
            on.Add(e);
            return e;
        }

        /// <summary>His head. `shut`: not his yet, a dark shape.</summary>
        public static VisualElement Face(VisualElement on, int kind, float x, float y, float s, bool shut = false) => Pic(on, (shut ? "ui_shape_" : "ui_face_") + Key(kind), x, y, s, s);

        /// <summary>A sign of one tone, drawn with a line (ui_ln_...): for the strip along the top and wherever a sign only stands beside its word.</summary>
        public static VisualElement Mark(VisualElement on, string name, float x, float y, float s, Color c)
        {
            var e = Pic(on, "ui_ln_" + name, x, y, s, s);
            e.style.unityBackgroundImageTintColor = c;
            return e;
        }

        /// <summary>And for a row.</summary>
        public static VisualElement MarkIn(string name, float s, Color c, float off = 0)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Size(e, s, s);
            e.style.marginLeft = off;
            e.style.flexShrink = 0;
            var art = Art.Get("ui_ln_" + name);
            if (art != null) e.style.backgroundImage = new StyleBackground(art);
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            e.style.unityBackgroundImageTintColor = c;
            return e;
        }

        /// <summary>His head on the ground of his colour.</summary>
        public static VisualElement Tile(VisualElement on, int kind, float x, float y, float w, float h, float big = .9f, bool shut = false)
        {
            var e = RoadCut.Part(on, x, y, w, h, ctx => PaintTile(ctx, w, h, shut ? ShutLight : Ground(kind, true), shut ? ShutDark : Ground(kind, false)));
            float s = Mathf.Min(w, h) * big;
            Face(e, kind, (w - s) * .5f, (h - s) * .5f, s, shut);
            return e;
        }

        /// <summary>A field with a pool of light in it whose edge is hard.</summary>
        public static void PaintTile(MeshGenerationContext ctx, float w, float h, Color light, Color dark) => Pool(ctx, w, h, light, dark, new Vector2(w * .5f, h * .52f), Mathf.Min(w, h) * .43f);

        /// <summary>The same for a bigger picture: the pool round `mid`, `r` wide, a little flatter than round; `floor`: what he stands on, from `at` down.</summary>
        public static void Pool(MeshGenerationContext ctx, float w, float h, Color light, Color dark, Vector2 mid, float r, Color? floor = null, float at = 0)
        {
            const float i = 1.6f;
            Flat(ctx, 0, 0, w, h, Ink);
            Flat(ctx, i, i, w - 2 * i, h - 2 * i, dark);
            var pool = RoadCut.Circle(mid, r, 48);
            for (int k = 0; k < pool.Length; k++) pool[k].y = mid.y + (pool[k].y - mid.y) * .94f;
            var seen = Within(pool, i, i, w - i, h - i);
            if (seen != null) RoadCut.Fill(ctx, seen, light);
            if (floor == null) return;
            Flat(ctx, i, at, w - 2 * i, h - i - at, floor.Value);
            // Where the pool lies on it.
            var low = RoadCut.Circle(new Vector2(mid.x, at + (h - at) * .34f), r * .92f, 48);
            for (int k = 0; k < low.Length; k++) low[k].y = at + (h - at) * .34f + (low[k].y - at - (h - at) * .34f) * .2f;
            var lies = Within(low, i, at, w - i, h - i);
            if (lies != null) RoadCut.Fill(ctx, lies, Color.Lerp(floor.Value, light, .55f));
        }

        /// <summary>His weapon on the ground of his colour.</summary>
        public static VisualElement Weapon(VisualElement on, int kind, int arm, float x, float y, float s, bool shut = false)
        {
            var e = RoadCut.Part(on, x, y, s, s, ctx => PaintTile(ctx, s, s, shut ? ShutLight : Ground(kind, true), shut ? ShutDark : Ground(kind, false)));
            string key = RoadTold.WeaponArt(kind, arm);
            float turned = key == "weapon_rod" ? 14 : key == "weapon_crossbow" ? -45 : 0;
            var art = Pic(e, key, 3, 3, s - 6, s - 6, turned);
            if (shut) art.style.unityBackgroundImageTintColor = new Color(.16f, .14f, .22f);
            return e;
        }

        // --- Small things ---

        /// <summary>A bar that fills, flat: `ink` in a hollow.</summary>
        internal sealed class Meter : VisualElement
        {
            readonly float w, h;
            readonly Color ink, line;
            float part;

            public Meter(VisualElement on, float x, float y, float w, float h, float part, Color? c = null, Color? line = null)
            {
                (this.w, this.h, this.part, ink, this.line) = (w, h, part, c ?? Design.Hex(0x8fae5a), line ?? Design.Hex(0x4a4157));
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, w, h);
                on.Add(this);
                generateVisualContent += Paint;
            }

            public float Part { get => part; set { if (Mathf.Abs(part - value) > .0005f) { part = value; MarkDirtyRepaint(); } } }

            void Paint(MeshGenerationContext ctx)
            {
                const float edge = 1.4f;
                float long_ = (w - 2 * edge) * Mathf.Clamp01(part);
                Flat(ctx, 0, 0, w, h, line);
                Flat(ctx, edge, edge, w - 2 * edge, h - 2 * edge, Low);
                if (long_ >= 1) Flat(ctx, edge, edge, long_, h - 2 * edge, ink);
            }
        }

        /// <summary>His level: one thin bar in ten parts, so many of them gold.</summary>
        internal sealed class Pips : VisualElement
        {
            public const float High = 7;
            readonly float w;
            int on;

            public Pips(VisualElement parent, float x, float y, float w, int on)
            {
                (this.w, this.on) = (w, on);
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, w, High);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    const float gap = 2.5f;
                    float s = (this.w - 9 * gap) / 10;
                    for (int i = 0; i < 10; i++) Flat(ctx, i * (s + gap), 0, s, High, i < this.on ? Design.Hex(0xd9a441) : Design.Hex(0x3d3649));
                };
            }

            public int On { set { if (on != value) { on = value; MarkDirtyRepaint(); } } }
        }

        /// <summary>A small label with a green word: something can be done there now, or has just been done. Its middle is at `cx`, its top at `y`; `hangs`: it hangs
        /// from what is over it, so its upper edge has no line.</summary>
        internal sealed class Tag : VisualElement
        {
            public const float High = 25;
            readonly Label word;
            readonly bool hangs;
            float w;

            public Tag(VisualElement on, float cx, float y, bool hangs = false)
            {
                this.hangs = hangs;
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, cx - 110, y);
                Ui.Size(this, 220, High);
                on.Add(this);
                generateVisualContent += Paint;
                word = Mid(this, 0, hangs ? 2.4f : 3.4f, 220, "", 16, Green, true);
                word.RegisterCallback<GeometryChangedEvent>(_ => Fit());
                style.display = DisplayStyle.None;
            }

            string said;
            public string Word
            {
                get => said;
                set
                {
                    if (said == value) return;
                    said = value;
                    style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
                    word.text = value ?? "";
                    Fit();
                }
            }

            void Fit()
            {
                if (string.IsNullOrEmpty(said)) return;
                float now = word.MeasureTextSize(said, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x + 22;
                if (float.IsNaN(now) || Mathf.Abs(now - w) < .5f) return;
                w = now;
                MarkDirtyRepaint();
            }

            void Paint(MeshGenerationContext ctx)
            {
                if (w < 23) return;
                float x = 110 - w * .5f;
                Vector2[] Plate(float in_, float cut) => hangs
                    ? Pts(x + in_, 0, x + w - in_, 0, x + w - in_, High - in_ - cut, x + w - in_ - cut, High - in_, x + in_ + cut, High - in_, x + in_, High - in_ - cut)
                    : RoadCut.Box(x + in_, in_, w - 2 * in_, High - 2 * in_, cut);
                RoadCut.Fill(ctx, Plate(0, 5.4f), Ink);
                RoadCut.Fill(ctx, Plate(1.2f, 5), Bronze);
                RoadCut.Fill(ctx, Plate(2.5f, 4.4f), Panel);
            }
        }

        /// <summary>A name on a strip of slate, as under everybody in the town: "Frost  Level 3". Its middle is at `cx`, its top at `y`.</summary>
        internal sealed class NamePlate : VisualElement
        {
            /// <summary>In one line, or with what stands beside the name under it, where many of them stand close together.</summary>
            public const float High = 27, Tall = 42;
            readonly Label name_, more;
            readonly float high;
            float w;
            bool lit;

            public NamePlate(VisualElement on, float cx, float y, bool tall = false)
            {
                high = tall ? Tall : High;
                pickingMode = PickingMode.Ignore;
                usageHints = UsageHints.DynamicTransform;
                Ui.Place(this, cx - 130, y);
                Ui.Size(this, 260, high + 2);
                on.Add(this);
                generateVisualContent += Paint;
                var mid = new VisualElement { pickingMode = PickingMode.Ignore };
                mid.style.flexDirection = tall ? FlexDirection.Column : FlexDirection.Row;
                mid.style.alignItems = Align.Center;
                Row(this, 0, 0, 260, high).Add(mid);
                mid.Add(name_ = In("", 18, Text, true));
                mid.Add(more = In("", 16, Dim, false, tall ? 0 : 8));
                mid.RegisterCallback<GeometryChangedEvent>(e => { if (Mathf.Abs(w - e.newRect.width) > .5f) { w = e.newRect.width; MarkDirtyRepaint(); } });
            }

            /// <summary>The pointer is on whom it names: a line of gold under it.</summary>
            public bool Lit { set { if (lit != value) { lit = value; MarkDirtyRepaint(); } } }

            /// <summary>`further`: his level, or where he is.</summary>
            public void Say(string name, string further = null)
            {
                if (name_.text != name) name_.text = name;
                if (more.text != (further ?? "")) more.text = further ?? "";
                more.style.display = string.IsNullOrEmpty(further) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            void Paint(MeshGenerationContext ctx)
            {
                if (w < 4) return;
                float wide = w + 22, x = 130 - wide * .5f;
                RoadCut.Fill(ctx, RoadCut.Box(x, 0, wide, high, 4), Panel);
                if (lit) Flat(ctx, x + 4, high - 1, wide - 8, 2.4f, Gold);
            }
        }
    }
}
