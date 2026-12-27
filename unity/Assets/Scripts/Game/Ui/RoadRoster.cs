using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// All nine heroes in one row under the strip of their screen (2026-12-25), in up to four groups with a word over each: who is in the team (the one in front first),
    /// who is at home, who can join now (the tree is in blossom), who is locked. Each is a small plate of slate (that evening, his "still very mobiley"): his face on his ground, his name, his level under it;
    /// a green arrow behind the level says that he can be made stronger now or has a talent to choose, a dark shape that he is not his yet, with a lock or, once he
    /// can join, a green tick. The one the
    /// page is about has a gold line. When the three change, the two leap past each other, and a green word under each says what has become of him.
    /// </summary>
    internal sealed class RoadRoster
    {
        /// <summary>Nine of them and the gaps between four groups end 17 px before the board on the right (RoadSkillSheet.X); the words over them stand under the green labels
        /// that hang from the strip (RoadDock), down to 71.</summary>
        internal const float Left = 20, Y = 96, Words = 73, W = 83, H = 94, Gap = 6, Apart = 12, In = 9;
        const float LeapTime = .6f, FieldW = W - 8, FieldH = 46, FaceS = 43;
        /// <summary>The lower edge of all of it.</summary>
        public const float Foot = Y + H;
        static readonly int N = RoadKits.All.Length;
        static readonly Color Edge = Design.Hex(0x453d55), On = Design.Hex(0x2f2939);

        sealed class Card
        {
            public int Kind, At, From;
            public VisualElement Box, Rises;
            public Label Level;
            public RoadKit.Tag Tag;
            /// <summary>Seconds its green word still stands there; how far he is on his way to another place (under 0: he stands), how high he leaps.</summary>
            public float Told, T = -1, High, Pop, Over;
        }

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly VisualElement row;
        readonly List<Card> cards = new List<Card>();
        readonly float[] xs = new float[N];
        readonly bool[] over = new bool[N];
        int chosen = -1;

        /// <summary>`press`: somebody is chosen. `ready`: a press counts now.</summary>
        public RoadRoster(VisualElement parent, RoadGains gains, Func<bool> ready, Action<int> press)
        {
            (this.gains, this.ready) = (gains, ready);
            var heads = RoadCut.Part(parent, 0, 0, 1280, Y);
            row = RoadCut.Part(parent, 0, 0, 1280, 220);
            var order = Order();
            int was = -1, parted = -1;
            for (int i = 0; i < N; i++)
            {
                int k = order[i], at = i, group = gains.Goes(k) ? 0 : gains.Owns(k) ? 1 : Joins(k) ? 2 : 3;
                bool first = group != was;
                if (first) { was = group; parted++; }
                xs[i] = PlateX(i, parted);
                if (first) RoadKit.Hard(RoadKit.Say(heads, xs[i] + 1, Words, group == 0 ? "In the team" : group == 1 ? "At home" : group == 2 ? "Can join" : "Locked", 16, group == 2 ? RoadKit.Green : RoadKit.Text));
                cards.Add(Make(k, i));
                RoadCut.Feels(parent, xs[i] - Gap * .5f, Y - 4, W + Gap, H + 10, "road-shelf-" + i, on => { over[at] = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) press(Order()[at]); });
            }
        }

        /// <summary>The left edge of the plate with this number, `parted` groups before his own.</summary>
        internal static float PlateX(int i, int parted) => Left + (W + Gap) * i + Apart * parted;

        /// <summary>He is not his yet, and the tree offers him now.</summary>
        bool Joins(int kind) => gains.Open && gains.Offered.Contains(kind);

        /// <summary>Their masks from left to right: the three who go, the one in front first; who is at home; who can join; who is not his yet.</summary>
        List<int> Order()
        {
            var some = new List<int>();
            foreach (var k in gains.Three()) some.Add(k.Kind);
            foreach (int k in gains.Rest) if (gains.Owns(k)) some.Add(k);
            foreach (int k in gains.Rest) if (!gains.Owns(k) && Joins(k)) some.Add(k);
            foreach (int k in gains.Rest) if (!gains.Owns(k) && !Joins(k)) some.Add(k);
            return some;
        }

        public int PlaceOf(int kind) => Order().IndexOf(kind);
        Card Of(int kind) => cards.Find(c => c.Kind == kind);

        Card Make(int kind, int at)
        {
            bool his = gains.Owns(kind);
            var c = new Card { Kind = kind, At = at, From = at };
            c.Box = RoadCut.Part(row, 0, Y, W, H, ctx => Paint(ctx, c));
            c.Box.usageHints = UsageHints.DynamicTransform;
            // The pool of light is wider than the field is high: behind a face as big as this a smaller one would not be seen.
            RoadCut.Part(c.Box, 4, 4, FieldW, FieldH, ctx => RoadKit.Pool(ctx, FieldW, FieldH, his ? RoadKit.Ground(kind, true) : RoadKit.ShutDark, his ? RoadKit.Ground(kind, false) : RoadKit.ShutDark,
                new Vector2(FieldW * .5f, FieldH * .62f), 34));
            RoadKit.Face(c.Box, kind, (W - FaceS) * .5f, 4 + (FieldH - FaceS) * .5f, FaceS, !his);
            bool joins = !his && Joins(kind);
            RoadKit.Say(c.Box, In, 52, ClimbBook.MaskNames[kind], 18, his || joins ? RoadKit.Text : RoadKit.Dim, true);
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
            foreach (var c in cards)
            {
                c.Box.MarkDirtyRepaint();
                if (c.Level == null) continue;
                c.Level.text = $"Level {gains.StepsOf(c.Kind) + 1}";
                c.Level.style.color = c.Kind == kind ? RoadKit.Text : RoadKit.Dim;
                c.Rises.style.display = gains.CanGive(c.Kind) || gains.Waits(c.Kind) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>A green word under him for so many seconds.</summary>
        public void Tells(int kind, string what, float time)
        {
            var c = Of(kind);
            if (c?.Tag == null) return;
            c.Tag.Word = what;
            c.Told = time;
            c.Pop = 1;
            c.Box.BringToFront();
        }

        /// <summary>`goes` has taken the place of `stays` (RoadGains.Swap): they leap past each other, he high over the other one. Who goes stands where his way of
        /// walking puts him, so the others of the three may move too.</summary>
        public void Change(int goes, int stays)
        {
            var order = Order();
            foreach (var c in cards)
            {
                int to = order.IndexOf(c.Kind);
                if (to == c.At) continue;
                (c.From, c.At, c.T) = (c.At, to, 0);
                c.High = c.Kind == goes ? 26 : c.Kind == stays ? -20 : 8;
            }
            Of(stays).Box.BringToFront();
            Of(goes).Box.BringToFront();
        }

        public void Step(float dt)
        {
            foreach (var c in cards)
            {
                if (c.Told > 0 && (c.Told -= dt) <= 0) c.Tag.Word = null;
                float lit = Mathf.MoveTowards(c.Over, over[c.At] && ready() ? 1 : 0, dt * 9);
                if (lit != c.Over) { c.Over = lit; c.Box.MarkDirtyRepaint(); }
                float x = xs[c.At], up = 2 * c.Over;
                if (c.T >= 0)
                {
                    c.T += dt / LeapTime;
                    float u = MaskClimbScreen.Smooth(0, 1, c.T);
                    x = Mathf.Lerp(xs[c.From], x, u);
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
