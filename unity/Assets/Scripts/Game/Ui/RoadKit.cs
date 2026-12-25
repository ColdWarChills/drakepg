using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What all of the road's menus are built from (2026-12-25, his six pictures of games that "are really clear and understandable", over ours that
    /// looked "like it's a 5 year old kindergarden project ... it's not clear and it's confusing"): dark boards in a wooden rim with iron corners,
    /// slots let into them, parchment for a choice, signs everybody knows (a heart, a sword, a lock) beside every number, all with one ink line and
    /// the light from the upper right. The rules of it:
    /// red goes to a fight, gold is the one press a page is for, green is better, bought or in use; each thing is said once; no letters under 15 px;
    /// a press acts when the button goes down; and nothing is said only to who points at it.
    /// Places are design px (1280 x 720); a word's place is the upper left of its line. Shapes are the painter's (RoadCut.Fill), signs are pictures
    /// (scripts/climb_kit.py).
    /// </summary>
    internal static class RoadKit
    {
        public static readonly Color Ink = Design.Hex(0x1a1322), Panel = Design.Hex(0x2b2540), Head = Design.Hex(0x3a3256), Sign = Design.Hex(0x5a3826), Card = Design.Hex(0xecdcb4),
            Text = Design.Hex(0xf3e9d2), Dim = Design.Hex(0xb9aecb), Gold = Design.Hex(0xf5c65a), Green = Design.Hex(0x8fd45c), Red = Design.Hex(0xff7a66), Dark = Design.Hex(0x2a1b20), Brown = Design.Hex(0x6d4a2f),
            Shade = new Color(.051f, .035f, .078f, .45f), Veil = Design.Hex(0x0f0a18);
        static readonly Color Deep = Design.Hex(0x1c1729), DeepEdge = Design.Hex(0x120d1a), DeepLit = Design.Hex(0x5a5074), Up = Design.Hex(0x3d3557), UpLit = Design.Hex(0x5c5180), On = Design.Hex(0x3f3a68);

        /// <summary>A rim: wood round a board, paler round a card, gold round what is gold.</summary>
        public enum Rim { Wood, Card, Gold }
        // Its light, middle and dark.
        static readonly Color[][] Rims =
        {
            new[] { Design.Hex(0xc99355), Design.Hex(0xa06b3b), Design.Hex(0x6b4228) },
            new[] { Design.Hex(0xd9a860), Design.Hex(0xb27a42), Design.Hex(0x744a2b) },
            new[] { Design.Hex(0xffdf8c), Design.Hex(0xeeb03e), Design.Hex(0xb06f20) }
        };

        /// <summary>A slot: let into the board, raised out of it, the chosen one, a free place.</summary>
        public enum Slot { Deep, Up, On, Free }

        /// <summary>A button: red goes to a fight, gold is the page's one press, plain is all else, off cannot be pressed now.</summary>
        public enum Push { Go, Pay, Plain, Off }

        // --- Masks ---

        /// <summary>Six masks walk this road; what each is, in one word, and the sign beside it.</summary>
        public static string Role(int kind) => kind == 0 ? "Shooter" : kind == 1 ? "Striker" : kind == 3 ? "Healer" : kind == 5 ? "Freezer" : kind == 6 ? "Defender" : "Charger";
        public static string RoleSign(int kind) => kind == 0 ? "target" : kind == 1 ? "flame" : kind == 3 ? "leaf" : kind == 5 ? "flake" : kind == 6 ? "shield" : "breaker";
        /// <summary>The ground behind his face, light and dark.</summary>
        public static Color Ground(int kind, bool light) => Design.Hex(kind == 0 ? light ? 0x3f7fd6 : 0x2c5fae : kind == 1 ? light ? 0xe2733a : 0xbb4527 : kind == 3 ? light ? 0x5fa347 : 0x3f7d38 :
            kind == 5 ? light ? 0x7cc6e8 : 0x4f9fce : kind == 6 ? light ? 0xa3a0ad : 0x7e7a8c : light ? 0xb98a4e : 0x96683a);
        static readonly Color ShutLight = Design.Hex(0x3a3450), ShutDark = Design.Hex(0x2a2438);
        /// <summary>The name his pictures go by: ui_face_, ui_shape_, ui_talent_.</summary>
        public static string Key(int kind) => kind == 0 ? "ranger" : kind == 1 ? "fire" : kind == 3 ? "thorn" : kind == 5 ? "frost" : kind == 6 ? "stone" : "ram";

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

        static void Fill(MeshGenerationContext ctx, Color c, params float[] xy) => RoadCut.Fill(ctx, Pts(xy), c);

        // --- Boards ---

        /// <summary>A board in its rim. `head`: how high the lighter field at its top is; `plates`: iron on its corners; `rim`: how wide the rim is.</summary>
        public static VisualElement Frame(VisualElement on, float x, float y, float w, float h, Color? fill = null, Rim edge = Rim.Wood, bool plates = true, float head = 0, float rim = 6, bool shade = true, Color? headFill = null)
        {
            var e = RoadCut.Part(on, x, y, w, h);
            var ink = fill ?? Panel;
            var top = headFill ?? Head;
            e.generateVisualContent += ctx => PaintFrame(ctx, w, h, ink, Rims[(int)edge], plates, head, top, rim, shade);
            return e;
        }

        static void PaintFrame(MeshGenerationContext ctx, float w, float h, Color fill, Color[] edge, bool plates, float head, Color headFill, float wide, bool shade)
        {
            const float i = 2.5f, cut = 8;
            float r = i + wide;
            if (shade) RoadCut.Fill(ctx, RoadCut.Box(-5, 6, w, h, 9), Shade);
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, 9), Ink);
            RoadCut.Fill(ctx, RoadCut.Box(i, i, w - 2 * i, h - 2 * i, cut), edge[1]);
            Fill(ctx, Color.Lerp(edge[1], edge[0], .55f), w - i - cut, i, w - i, i + cut, w - i, h - i - cut, w - r, h - r, w - r, r);
            Fill(ctx, Color.Lerp(edge[1], edge[2], .6f), i, i + cut, i + cut, i, r, r, r, h - r, i + cut, h - i, i, h - i - cut);
            Fill(ctx, edge[0], i + cut, i, w - i - cut, i, w - r, r, r, r);
            Fill(ctx, edge[2], r, h - r, w - r, h - r, w - i - cut, h - i, i + cut, h - i);
            RoadCut.Fill(ctx, Round(r - 1, r - 1, w - 2 * r + 2, h - 2 * r + 2, 4), Ink);
            RoadCut.Fill(ctx, Round(r + 1, r + 1, w - 2 * r - 2, h - 2 * r - 2, 3), fill);
            if (head > 0)
            {
                RoadCut.Fill(ctx, Round(r + 1, r + 1, w - 2 * r - 2, head - r - 1, 3, 0), headFill);
                Fill(ctx, Ink, r + 1, head, w - r - 1, head, w - r - 1, head + 2, r + 1, head + 2);
            }
            if (!plates) return;
            for (int k = 0; k < 4; k++) Plate(ctx, k % 2 == 0 ? 0 : w, k < 2 ? 0 : h, k % 2 == 0 ? 1 : -1, k < 2 ? 1 : -1);
        }

        static readonly Color Iron = Design.Hex(0x8d879f), IronLit = Design.Hex(0xc6c1d3), IronDark = Design.Hex(0x5d5775);
        static readonly Vector2[] PlateEdge = Pts(-2, 9, 9, -2, 25, -2, 21, 11, 11, 11, 11, 21, -2, 25), PlateLit = Pts(.5f, 10, 10, .5f, 22, .5f, 21.5f, 3.5f, 11.5f, 3.5f, 3.5f, 11.5f, 3.5f, 22, .5f, 23);

        /// <summary>The iron on one corner.</summary>
        static void Plate(MeshGenerationContext ctx, float x, float y, int sx, int sy)
        {
            Vector2[] At(Vector2[] of)
            {
                var pts = new Vector2[of.Length];
                // Turned over once, its outline would run the other way round.
                for (int i = 0; i < pts.Length; i++) pts[sx * sy > 0 ? i : pts.Length - 1 - i] = new Vector2(x + of[i].x * sx, y + of[i].y * sy);
                return pts;
            }
            var edge = At(PlateEdge);
            RoadCut.Fill(ctx, edge, Iron);
            RoadCut.Fill(ctx, At(PlateLit), sy > 0 ? IronLit : IronDark);
            RoadCut.Rim(ctx, edge, Ink, 2.2f);
            RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(x + 8.5f * sx, y + 8.5f * sy), 2.2f, 16), Ink);
        }

        /// <summary>A thin line across a board.</summary>
        public static void Line(VisualElement on, float x, float y, float w, Color? c = null) => Ui.Rect(on, x, y, w, 2, c ?? Design.Hex(0x443b5e));

        /// <summary>All the picture under it a little darker, for a page that lies over a place. It holds back every press.</summary>
        public static VisualElement Dimmed(VisualElement on, float much, Action down = null)
        {
            var veil = Ui.Rect(on, 0, 0, 1280, 720, new Color(Veil.r, Veil.g, Veil.b, much));
            veil.pickingMode = PickingMode.Position;
            veil.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); if (e.button == 0) down?.Invoke(); });
            return veil;
        }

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
                if (look == Slot.On)
                {
                    RoadCut.Fill(ctx, Round(-2, -2, w + 4, h + 4, 7), DeepEdge);
                    RoadCut.Fill(ctx, Round(0, 0, w, h, 5), Text);
                    RoadCut.Fill(ctx, Round(2, 2, w - 4, h - 4, 3.5f), Color.Lerp(On, Color.white, .1f * lit));
                    return;
                }
                if (look == Slot.Free)
                {
                    RoadCut.Fill(ctx, Round(0, 0, w, h, 5), Color.Lerp(Deep, Up, .5f * lit));
                    var p = ctx.painter2D;
                    p.strokeColor = Design.Hex(0x6a5f86);
                    p.lineWidth = 2;
                    p.BeginPath();
                    void Dashes(float x0, float y0, float x1, float y1)
                    {
                        float long_ = Mathf.Abs(x1 - x0) + Mathf.Abs(y1 - y0);
                        int n = Mathf.Max(1, Mathf.RoundToInt(long_ / 10));
                        for (int i = 0; i < n; i++)
                        {
                            p.MoveTo(Vector2.Lerp(new Vector2(x0, y0), new Vector2(x1, y1), (i + .2f) / n));
                            p.LineTo(Vector2.Lerp(new Vector2(x0, y0), new Vector2(x1, y1), (i + .8f) / n));
                        }
                    }
                    Dashes(5, 1, w - 5, 1);
                    Dashes(w - 1, 5, w - 1, h - 5);
                    Dashes(w - 5, h - 1, 5, h - 1);
                    Dashes(1, h - 5, 1, 5);
                    p.Stroke();
                    return;
                }
                bool up = look == Slot.Up;
                if (!up) RoadCut.Fill(ctx, Round(0, 1, w, h, 5), DeepLit);
                RoadCut.Fill(ctx, Round(0, 0, w, h, 5), DeepEdge);
                if (up)
                {
                    RoadCut.Fill(ctx, Round(2, 2, w - 4, h - 4, 3.5f), Color.Lerp(UpLit, Color.white, .15f * lit));
                    RoadCut.Fill(ctx, Round(2, 4, w - 4, h - 6, 2, 3.5f), Color.Lerp(Up, UpLit, .7f * lit));
                }
                else RoadCut.Fill(ctx, Round(2, 2, w - 4, h - 4, 3.5f), Color.Lerp(Deep, Up, .8f * lit));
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
            // Its face, the light along its top, the dark along its foot, its words.
            { Push.Go, new[] { Design.Hex(0xcf3f2f), Design.Hex(0xf0775a), Design.Hex(0x8c2224), Design.Hex(0xfff3dc) } },
            { Push.Pay, new[] { Design.Hex(0xf0b33c), Design.Hex(0xffdc85), Design.Hex(0xc17c22), Design.Hex(0x2a1608) } },
            { Push.Plain, new[] { Design.Hex(0x51476f), Design.Hex(0x7a6e9c), Design.Hex(0x362e4e), Design.Hex(0xf3e9d2) } },
            { Push.Off, new[] { Design.Hex(0x3a3350), Design.Hex(0x4a4163), Design.Hex(0x2a2438), Design.Hex(0x9b90ae) } }
        };
        public static Color Words(Push of) => Pushes[of][3];

        /// <summary>A button: what feels the pointer stays, its face sinks under the finger. What stands on it goes into Face.</summary>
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

            public Push Look { get => look; set { if (look != value) { look = value; under.MarkDirtyRepaint(); } } }

            void Move(TimerState t)
            {
                float dt = Mathf.Min(t.deltaTime * .001f, .05f), to = (over || Lights) && look != Push.Off ? 1 : 0;
                if (lit == to && down <= 0) return;
                lit = Mathf.MoveTowards(lit, to, dt * 9);
                down = Mathf.Max(0, down - dt * 7);
                Face.style.translate = new Translate(0, Sunk);
                under.MarkDirtyRepaint();
            }

            float Sunk => 3 * Mathf.Clamp01(down * 1.6f) - 1.2f * lit * (1 - Mathf.Clamp01(down * 1.6f));

            void Paint(MeshGenerationContext ctx)
            {
                var ink = Pushes[look];
                Color Of(int i) => Color.Lerp(ink[i], Color.white, (Lights ? .26f : .13f) * lit);
                float foot = look == Push.Go ? 6 : look == Push.Pay ? 5 : 4, y = Sunk;
                RoadCut.Fill(ctx, Round(0, 0, w, h, 7), Ink);
                RoadCut.Fill(ctx, Round(2.5f, 2.5f + y, w - 5, h - 5 - y, 4.6f), ink[2]);
                RoadCut.Fill(ctx, Round(2.5f, 2.5f + y, w - 5, h - 5 - foot, 4.6f), Of(1));
                RoadCut.Fill(ctx, Round(2.5f, 5.3f + y, w - 5, h - 7.8f - foot, 3.4f, 4.6f), Of(0));
            }
        }

        /// <summary>A button with one word on it.</summary>
        public static Knob Button(VisualElement on, float x, float y, float w, float h, Push look, string word, float size, string id, Action act)
        {
            var b = new Knob(on, x, y, w, h, look, id, act);
            if (word != null) Row(b.Face, 0, -1.5f, w, h).Add(In(word, size, Words(look), true));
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
                var row = Row(on.Face, 0, -1.5f, w, h);
                row.Add(word = In("", size, Words(on.Look), true));
                row.Add(sign = SignIn("paper", size * 1.2f, size * .5f));
                row.Add(much = In("", size * 1.08f, Words(on.Look), true, size * .3f));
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

        /// <summary>One line of words, (x, y) the upper left of it. `big`: the strong face, for names and numbers. `w`: as wide as this, `to` which side of it.</summary>
        public static Label Say(VisualElement on, float x, float y, string text, float size, Color c, bool big = false, float w = 0, TextAnchor to = TextAnchor.UpperLeft)
        {
            var l = In(text, size, c, big);
            l.style.position = Position.Absolute;
            l.style.left = x;
            // Measured in the engine: its letters stand a little higher in their line than the drawn ones did.
            l.style.top = y + .05f * size;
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

        /// <summary>Words with a hard dark line under them, for those that stand on wood or on the picture.</summary>
        public static T Hard<T>(T l, float far = 2, Color? c = null) where T : Label
        {
            l.style.textShadow = new TextShadow { offset = new Vector2(0, far), blurRadius = 0, color = c ?? Ink };
            return l;
        }

        /// <summary>A word that has no place yet: for a row.</summary>
        public static Label In(string text, float size, Color c, bool big = false, float off = 0)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = c;
            l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.marginLeft = off;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            if (big) Fonts.Heavy(l); else l.style.unityFontStyleAndWeight = FontStyle.Bold;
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

        /// <summary>His head on the ground of his colour.</summary>
        public static VisualElement Tile(VisualElement on, int kind, float x, float y, float w, float h, float big = 1.08f, bool shut = false)
        {
            var e = RoadCut.Part(on, x, y, w, h, ctx => PaintTile(ctx, w, h, shut ? ShutLight : Ground(kind, true), shut ? ShutDark : Ground(kind, false)));
            float s = Mathf.Min(w, h) * big;
            Face(e, kind, (w - s) * .5f, (h - s) * .5f, s, shut);
            return e;
        }

        public static void PaintTile(MeshGenerationContext ctx, float w, float h, Color light, Color dark)
        {
            RoadCut.Fill(ctx, Round(0, 0, w, h, 5), Ink);
            RoadCut.Fill(ctx, Round(2, 2, w - 4, h - 4, 3.5f), dark);
            Fill(ctx, light, w * .38f, 2, w - 4, 2, w - 2, 4, w - 2, h * .72f);
        }

        /// <summary>The ground of a card's picture: rays of his colour that run out from behind him.</summary>
        public static void Rays(MeshGenerationContext ctx, float w, float h, Color light, Color dark, Vector2 from, int n = 14)
        {
            RoadCut.Fill(ctx, Round(0, 0, w, h, 4), Ink);
            const float i = 2.5f;
            RoadCut.Fill(ctx, Round(i, i, w - 2 * i, h - 2 * i, 2), dark);
            float x0 = i + 1, y0 = i + 1, x1 = w - i - 1, y1 = h - i - 1;
            // Where a line from there meets the edge.
            Vector2 Out(float a)
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a), u = 1e9f;
                if (c > 1e-4f) u = Mathf.Min(u, (x1 - from.x) / c); else if (c < -1e-4f) u = Mathf.Min(u, (x0 - from.x) / c);
                if (s > 1e-4f) u = Mathf.Min(u, (y1 - from.y) / s); else if (s < -1e-4f) u = Mathf.Min(u, (y0 - from.y) / s);
                return from + new Vector2(c, s) * u;
            }
            var corners = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };
            float each = Mathf.PI * 2 / n;
            for (int k = 0; k < n; k++)
            {
                float a = (k + .12f) * each, b = a + each * .5f;
                var pts = new List<Vector2> { from, Out(a) };
                foreach (var p in corners)
                {
                    float at = Mathf.Repeat(Mathf.Atan2(p.y - from.y, p.x - from.x), Mathf.PI * 2);
                    if (at > a && at < b) pts.Add(p);
                }
                pts.Add(Out(b));
                RoadCut.Fill(ctx, pts.ToArray(), light);
            }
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

        /// <summary>A bar that fills: the green one of what grows, the red one of health.</summary>
        internal sealed class Meter : VisualElement
        {
            readonly float w, h;
            readonly Color ink, lit;
            float part;

            public Meter(VisualElement on, float x, float y, float w, float h, float part, Color? c = null, Color? light = null)
            {
                (this.w, this.h, this.part) = (w, h, part);
                ink = c ?? Design.Hex(0x7ecb45);
                lit = light ?? Color.Lerp(ink, Color.white, .42f);
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, w, h);
                on.Add(this);
                generateVisualContent += Paint;
            }

            public float Part { get => part; set { if (Mathf.Abs(part - value) > .0005f) { part = value; MarkDirtyRepaint(); } } }

            void Paint(MeshGenerationContext ctx)
            {
                float edge = Mathf.Clamp(h * .17f, 2, 3), long_ = (w - 2 * edge) * Mathf.Clamp01(part);
                RoadCut.Fill(ctx, Round(0, 0, w, h, 4), Ink);
                RoadCut.Fill(ctx, Round(edge, edge, w - 2 * edge, h - 2 * edge, 2), Design.Hex(0x3a2f45));
                if (long_ < 1) return;
                RoadCut.Fill(ctx, Round(edge, edge, long_, h - 2 * edge, Mathf.Min(2, long_ * .5f)), ink);
                RoadCut.Fill(ctx, Round(edge, edge, long_, (h - 2 * edge) * .32f, Mathf.Min(1.5f, long_ * .5f)), lit);
            }
        }

        /// <summary>Ten small fields, so many of them gold: his level.</summary>
        internal sealed class Pips : VisualElement
        {
            readonly float w;
            int on;

            public Pips(VisualElement parent, float x, float y, float w, int on)
            {
                (this.w, this.on) = (w, on);
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, w, 13);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    const float gap = 4;
                    float s = (this.w - 9 * gap) / 10;
                    for (int i = 0; i < 10; i++)
                    {
                        float at = i * (s + gap);
                        RoadCut.Fill(ctx, Round(at, 0, s, 13, 2.5f), Ink);
                        RoadCut.Fill(ctx, Round(at + 2, 2, s - 4, 9, 1), i < this.on ? Design.Hex(0xf0b33c) : Design.Hex(0x453c60));
                        if (i < this.on) RoadCut.Fill(ctx, Round(at + 2, 2, s - 4, 3, 1), Design.Hex(0xffdc85));
                    }
                };
            }

            public int On { set { if (on != value) { on = value; MarkDirtyRepaint(); } } }
        }

        /// <summary>A small green plate with a word on it: something can be done there now. Its middle is at `cx`, its top at `y`.</summary>
        internal sealed class Tag : VisualElement
        {
            readonly Label word;
            float w;

            public Tag(VisualElement on, float cx, float y)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, cx - 90, y);
                Ui.Size(this, 180, 23);
                on.Add(this);
                generateVisualContent += Paint;
                word = Hard(Mid(this, 0, 2, 180, "", 15, Design.Hex(0xfffbe6), true), 1, Design.Hex(0x1f4a1c));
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
                float now = word.MeasureTextSize(said, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x + 20;
                if (float.IsNaN(now) || Mathf.Abs(now - w) < .5f) return;
                w = now;
                MarkDirtyRepaint();
            }

            void Paint(MeshGenerationContext ctx)
            {
                if (w < 21) return;
                float x = 90 - w * .5f;
                RoadCut.Fill(ctx, Round(x, 2, w, 21, 5), Shade);
                RoadCut.Fill(ctx, Round(x, 0, w, 21, 5), Ink);
                RoadCut.Fill(ctx, Round(x + 2, 2, w - 4, 17, 3.5f), Design.Hex(0x3f8f34));
                RoadCut.Fill(ctx, Round(x + 2, 2, w - 4, 6, 3), Design.Hex(0x63b84a));
            }
        }

        /// <summary>A name on a small dark plate, as under everybody in the town: "Frost  Level 3" and a green arrow if he can be made stronger. Its middle is at
        /// `cx`, its top at `y`.</summary>
        internal sealed class NamePlate : VisualElement
        {
            readonly VisualElement row, up;
            readonly Label name_, more;
            float w;

            public NamePlate(VisualElement on, float cx, float y)
            {
                pickingMode = PickingMode.Ignore;
                usageHints = UsageHints.DynamicTransform;
                Ui.Place(this, cx - 130, y);
                Ui.Size(this, 260, 29);
                on.Add(this);
                generateVisualContent += Paint;
                row = Row(this, 0, 0, 260, 25);
                var mid = new VisualElement { pickingMode = PickingMode.Ignore };
                mid.style.flexDirection = FlexDirection.Row;
                mid.style.alignItems = Align.Center;
                row.Add(mid);
                mid.Add(name_ = In("", 17, Text, true));
                mid.Add(more = In("", 17, Gold, true, 9));
                mid.Add(up = SignIn("up", 16, 8));
                mid.RegisterCallback<GeometryChangedEvent>(e => { if (Mathf.Abs(w - e.newRect.width) > .5f) { w = e.newRect.width; MarkDirtyRepaint(); } });
            }

            /// <summary>`calm`: what is further said is not a level but where he is.</summary>
            public void Say(string name, string further, bool rises, bool calm = false)
            {
                more.style.color = calm ? Dim : Gold;
                if (name_.text != name) name_.text = name;
                if (more.text != (further ?? "")) more.text = further ?? "";
                more.style.display = string.IsNullOrEmpty(further) ? DisplayStyle.None : DisplayStyle.Flex;
                up.style.display = rises ? DisplayStyle.Flex : DisplayStyle.None;
            }

            void Paint(MeshGenerationContext ctx)
            {
                if (w < 4) return;
                float wide = w + 24, x = 130 - wide * .5f;
                RoadCut.Fill(ctx, Round(x - 1, 3, wide, 26, 6), Shade);
                RoadCut.Fill(ctx, Round(x, 0, wide, 26, 6), Ink);
                RoadCut.Fill(ctx, Round(x + 2, 2, wide - 4, 22, 4.5f), Panel);
                RoadCut.Fill(ctx, Round(x + 2, 2, wide - 4, 3, 2, 0), Design.Hex(0x4b4266));
            }
        }

        /// <summary>A length of chain from y0 down to y1, for what hangs.</summary>
        public static void Chain(VisualElement on, float x, float y0, float y1) => RoadCut.Part(on, x - 4, y0, 8, y1 - y0, ctx =>
        {
            float h = y1 - y0;
            Fill(ctx, Ink, .5f, 0, 7.5f, 0, 7.5f, h, .5f, h);
            for (float y = 0; y < h; y += 9) { float to = Mathf.Min(h, y + 6); Fill(ctx, Design.Hex(0xa7a1b8), 2.5f, y, 5.5f, y, 5.5f, to, 2.5f, to); }
        });

        /// <summary>Planks side by side, from edge to edge of w x h; `at`: where one row ends and the next begins.</summary>
        public static void Planks(MeshGenerationContext ctx, float w, float h, float[] at, int seed, Func<float, float, bool> words = null)
        {
            var lot = new System.Random(seed);
            Color wood = Design.Hex(0x5a3826), lit = Design.Hex(0x6d4630), grain = Design.Hex(0x432718);
            var tones = new[] { wood, Design.Hex(0x523221), Design.Hex(0x61402c) };
            Fill(ctx, wood, 0, 0, w, 0, w, h, 0, h);
            for (int i = 0; i + 1 < at.Length; i++)
            {
                float y0 = at[i], y1 = at[i + 1], x = -lot.Next(200);
                while (x < w)
                {
                    float long_ = 230 + lot.Next(190), mid = (y0 + y1) * .5f;
                    // Behind words lies plain wood: a nail there is read as a full stop.
                    while (words != null && x + long_ < w && (words(x + long_ - 10, mid) || words(x + long_, mid) || words(x + long_ + 8, mid))) long_ += 6;
                    float l = Mathf.Max(0, x), r = Mathf.Min(w, x + long_);
                    Fill(ctx, tones[lot.Next(3)], l, y0, r, y0, r, y1, l, y1);
                    Fill(ctx, lit, l, y0, r, y0, r, y0 + 2.5f, l, y0 + 2.5f);
                    for (int k = 0; k < 3; k++)
                    {
                        float gx = x + 20 + lot.Next((int)long_ - 110), gy = y0 + 9 + lot.Next(Mathf.Max(1, (int)(y1 - y0) - 15)), gl = 24 + lot.Next(46);
                        if (gx > 0 && gx + gl < w && (words == null || !words(gx, gy) && !words(gx + gl, gy))) RoadCut.Line(ctx, grain, 2, new Vector2(gx, gy), new Vector2(gx + gl, gy));
                    }
                    float end = x + long_;
                    if (end - 2 < w && end > 2) Fill(ctx, Ink, end - 2, y0, end + .5f, y0, end + .5f, y1, end - 2, y1);
                    foreach (float nail in new[] { x + 8, end - 10 }) if (nail > 3 && nail < w - 3) RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(nail, mid), 2.2f, 14), Ink);
                    x += long_;
                }
                Fill(ctx, Ink, 0, y1 - 1.5f, w, y1 - 1.5f, w, y1 + 1, 0, y1 + 1);
            }
        }
    }
}
