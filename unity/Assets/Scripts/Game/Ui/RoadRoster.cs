using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Over one hero's own page, under the strip: the way back to all of them (RoadHeroesPage) and on to the next one, then the three who fight, the one in front first, and a little apart whoever the page is about,
    /// if he is none of the three: at home, or he can join, or he is locked. (Until 2026-12-27 all of them stood here in one row; now they have a page of their own, sorted by what they are.)
    /// Each is a small plate of slate: his face on his ground, his name, his level under it; a green arrow behind the level says that he can be made stronger now or has a talent to choose, a dark
    /// shape that he is not his yet, with a lock or, once he can join, a green tick. The one the page is about has a gold line. When the three change, the two leap past each other, and a green
    /// word under each says what has become of him; who has gone home stands there as long as that is said.
    /// </summary>
    internal sealed class RoadRoster
    {
        /// <summary>The words over the plates stand under the green labels that hang from the strip (RoadDock), down to 71.</summary>
        internal const float Left = 20, Y = 96, Words = 73, W = 83, H = 94, Gap = 6, Apart = 16, In = 9, AllW = 88;
        const float LeapTime = .6f, FieldW = W - 8, FieldH = 46, FaceS = 43;
        /// <summary>The lower edge of all of it.</summary>
        public const float Foot = Y + H;
        /// <summary>The place beside the three.</summary>
        internal const int Beside = 3;
        static readonly Color Edge = Design.Hex(0x453d55), On = Design.Hex(0x2f2939);

        sealed class Card
        {
            public int Kind, At, From;
            public VisualElement Box, Rises;
            public Label Level;
            public RoadKit.Tag Tag;
            /// <summary>Seconds its green word still stands there; how far he is on his way to another place (under 0: he stands), how high he leaps; how much of him is there, and that he is going.</summary>
            public float Told, T = -1, High, Pop, Over, Seen = 1;
            public bool Goes;
        }

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly VisualElement row;
        readonly Label beside;
        readonly List<Card> cards = new List<Card>();
        readonly bool[] over = new bool[Beside + 1];
        int chosen = -1;

        /// <summary>`about`: whom the page is about. `ready`: a press counts now. `press`: somebody is chosen, and from which side he comes (1: the right one, 0: as they stand here); `all`: back to all of them.
        /// On to the next one goes as they lie on the page of all.</summary>
        public RoadRoster(VisualElement parent, RoadGains gains, int about, Func<bool> ready, Action<int, int> press, Action all)
        {
            (this.gains, this.ready) = (gains, ready);
            var heads = RoadCut.Part(parent, 0, 0, 1280, Y);
            var back = new RoadKit.Knob(parent, Left, Y, AllW, H, RoadKit.Push.Plain, "road-all", all);
            RoadKit.Mark(back.Face, "heroes", (AllW - 32) * .5f, 17, 32, RoadKit.Text);
            RoadKit.Mid(back.Face, 0, 57, AllW, "All heroes", 17, RoadKit.Text, true);
            var on1 = new RoadKit.Knob(parent, Left + AllW + Gap, Y, AllW, H, RoadKit.Push.Plain, "road-next", () => { if (ready()) press(RoadHeroesPage.After(chosen), 1); });
            // (An arrowhead: the sign with a shaft says which way somebody strikes.)
            RoadCut.Part(on1.Face, (AllW - 32) * .5f, 17, 32, 32, ctx => RoadKit.Fill(ctx, RoadKit.Text, 9, 4, 14, 4, 25, 16, 14, 28, 9, 28, 19, 16));
            RoadKit.Mid(on1.Face, 0, 57, AllW, "Next hero", 17, RoadKit.Text, true);
            RoadKit.Hard(RoadKit.Say(heads, PlateX(0) + 1, Words, "In the team", 16, RoadKit.Text));
            beside = RoadKit.Hard(RoadKit.Say(heads, PlateX(Beside) + 1, Words, "", 16, RoadKit.Text));
            row = RoadCut.Part(parent, 0, 0, 1280, 220);
            var three = gains.Three();
            for (int i = 0; i < three.Length; i++) Make(three[i].Kind, i);
            for (int i = 0; i <= Beside; i++)
            {
                int at = i;
                RoadCut.Feels(parent, PlateX(i) - Gap * .5f, Y - 4, W + Gap, H + 10, "road-shelf-" + i, on => { over[at] = on; if (on && Stands(at) != null) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready() && Stands(at) is Card c) press(c.Kind, 0); });
            }
            Say(about);
            foreach (var c in cards) c.Seen = 1;
        }

        /// <summary>The left edge of the plate with this number: the three, and one beside them.</summary>
        internal static float PlateX(int i) => Left + 2 * AllW + Gap + Apart + (W + Gap) * i + (i >= Beside ? Apart - Gap : 0);

        Card Of(int kind) => cards.Find(c => c.Kind == kind);
        /// <summary>So many plates lie beside the three.</summary>
        internal int Extra => cards.FindAll(c => c.At == Beside && !c.Goes).Count;
        /// <summary>Who stands in this place now, or null.</summary>
        Card Stands(int at) => cards.Find(c => c.At == at && !c.Goes);
        /// <summary>He is not his yet, and the tree offers him now.</summary>
        bool Joins(int kind) => gains.Open && gains.Offered.Contains(kind);

        /// <summary>His place among them: whoever is none of the three stands beside them.</summary>
        public int PlaceOf(int kind)
        {
            int at = Array.FindIndex(gains.Three(), k => k.Kind == kind);
            return at < 0 ? Beside : at;
        }

        Card Make(int kind, int at)
        {
            bool his = gains.Owns(kind);
            var c = new Card { Kind = kind, At = at, From = at, Seen = 0 };
            c.Box = RoadCut.Part(row, 0, Y, W, H, ctx => Paint(ctx, c));
            c.Box.usageHints = UsageHints.DynamicTransform;
            // The pool of light is wider than the field is high: behind a face as big as this a smaller one would not be seen.
            RoadCut.Part(c.Box, 4, 4, FieldW, FieldH, ctx => RoadKit.Pool(ctx, FieldW, FieldH, his ? RoadKit.Ground(kind, true) : RoadKit.ShutDark, his ? RoadKit.Ground(kind, false) : RoadKit.ShutDark,
                new Vector2(FieldW * .5f, FieldH * .62f), 34));
            RoadKit.Face(c.Box, kind, (W - FaceS) * .5f, 4 + (FieldH - FaceS) * .5f, FaceS, !his);
            bool joins = !his && Joins(kind);
            RoadKit.Say(c.Box, In, 52, ClimbBook.MaskNames[kind], 18, his || joins ? RoadKit.Text : RoadKit.Dim, true);
            cards.Add(c);
            // (Under his name, where the others have their level: beside a long one there is no room.)
            if (!his) { RoadKit.Icon(c.Box, joins ? "check" : "lock", In, 72, 17); return c; }
            // Name and level on two lines: "Ranger", "Level 2" and the arrow are too long for one.
            var line = RoadKit.Row(c.Box, In, 70, W - In - 4, 20, Justify.FlexStart);
            line.Add(c.Level = RoadKit.In("", 16, RoadKit.Dim));
            line.Add(c.Rises = RoadKit.SignIn("up", 13, 5));
            c.Tag = new RoadKit.Tag(c.Box, W * .5f, H - 10);
            return c;
        }

        void Paint(MeshGenerationContext ctx, Card c)
        {
            bool on = c.Kind == chosen;
            // They stand on the picture, so there is night outside their line.
            RoadCut.Fill(ctx, RoadCut.Box(on ? -1.3f : 0, on ? -1.3f : 0, on ? W + 2.6f : W, on ? H + 2.6f : H, on ? 4.6f : 4), RoadKit.Ink);
            float line = on ? 0 : 1.3f, wide = on ? 2 : 1.3f, i = line + wide;
            RoadCut.Fill(ctx, RoadCut.Box(line, line, W - 2 * line, H - 2 * line, 4 - .6f * line), on ? RoadKit.Gold : Color.Lerp(Edge, RoadKit.Lit, .75f * c.Over));
            RoadCut.Fill(ctx, RoadCut.Box(i, i, W - 2 * i, H - 2 * i, 4 - .6f * i), on ? On : Color.Lerp(RoadKit.Panel, On, c.Over));
        }

        /// <summary>Everything written there, as it is now. `kind`: whom the page is about.</summary>
        public void Say(int kind)
        {
            chosen = kind;
            // Beside the three stands whoever it is about, and nobody longer than there is something to say of him.
            // (If it is about another one who does not go, at once: there is one place.)
            bool needs = !gains.Goes(kind);
            foreach (var c in cards) if (c.At == Beside && c.Kind != kind && (needs || c.Told <= 0)) c.Goes = true;
            if (needs) (Of(kind) ?? Make(kind, Beside)).Goes = false;
            Head();
            foreach (var c in cards)
            {
                c.Box.MarkDirtyRepaint();
                if (c.Level == null) continue;
                c.Level.text = $"Level {gains.StepsOf(c.Kind) + 1}";
                c.Level.style.color = c.Kind == kind ? RoadKit.Text : RoadKit.Dim;
                c.Rises.style.display = gains.CanGive(c.Kind) || gains.Waits(c.Kind) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>The word over the one beside the three.</summary>
        void Head()
        {
            var c = Stands(Beside);
            bool joins = c != null && !gains.Owns(c.Kind) && Joins(c.Kind);
            beside.text = c == null ? "" : gains.Owns(c.Kind) ? "At home" : joins ? "Can join" : "Locked";
            beside.style.color = joins ? RoadKit.Green : RoadKit.Text;
        }

        /// <summary>A green word under him for so many seconds.</summary>
        public void Tells(int kind, string what, float time)
        {
            var c = Of(kind);
            if (c?.Tag == null) return;
            // (Whoever has just been sent home and is not whom the page is about was on his way out already.)
            if (c.Goes && Stands(c.At) == null) { c.Goes = false; Head(); }
            c.Tag.Word = what;
            c.Told = time;
            c.Pop = 1;
            c.Box.BringToFront();
        }

        /// <summary>`goes` has taken the place of `stays` (RoadGains.Swap): they leap past each other, he high over the other one. Who goes stands where his way of
        /// walking puts him, so the others of the three may move too.</summary>
        public void Change(int goes, int stays)
        {
            var comes = Of(goes) ?? Make(goes, Beside);
            comes.Goes = false;
            foreach (var c in cards)
            {
                int to = PlaceOf(c.Kind);
                if (to == c.At) continue;
                (c.From, c.At, c.T) = (c.At, to, 0);
                c.High = c.Kind == goes ? 26 : c.Kind == stays ? -20 : 8;
            }
            Of(stays).Box.BringToFront();
            comes.Box.BringToFront();
        }

        public void Step(float dt)
        {
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                var c = cards[i];
                if (c.Told > 0 && (c.Told -= dt) <= 0)
                {
                    c.Tag.Word = null;
                    if (c.At == Beside && c.Kind != chosen) { c.Goes = true; Head(); }
                }
                c.Seen = Mathf.MoveTowards(c.Seen, c.Goes ? 0 : 1, dt * 6);
                if (c.Goes && c.Seen <= 0) { c.Box.RemoveFromHierarchy(); cards.RemoveAt(i); continue; }
                c.Box.style.opacity = c.Seen;
                float lit = Mathf.MoveTowards(c.Over, over[c.At] && !c.Goes && ready() ? 1 : 0, dt * 9);
                if (lit != c.Over) { c.Over = lit; c.Box.MarkDirtyRepaint(); }
                float x = PlateX(c.At), up = 2 * c.Over;
                if (c.T >= 0)
                {
                    c.T += dt / LeapTime;
                    float u = MaskClimbScreen.Smooth(0, 1, c.T);
                    x = Mathf.Lerp(PlateX(c.From), x, u);
                    up += c.High * 4 * u * (1 - u);
                    if (c.T >= 1) { c.T = -1; c.Pop = 1; Sfx.Once("paper_land", .9f, .08f); }
                }
                c.Pop = Mathf.Max(0, c.Pop - dt * 3.2f);
                c.Box.style.translate = new Translate(x, -up);
                c.Box.style.scale = new Scale(Vector3.one * (1 + .06f * Mathf.Sin(Mathf.PI * c.Pop)));
            }
        }
    }
}
