using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// All six heroes in one row along the top of their screen (2026-12-25), in three groups with a sign and a word over each: who is in the team (the one in front
    /// first), who is at home, who is locked. Each has his face, his name and his level; a green arrow says that he can be made stronger now or has a talent to
    /// choose, a lock and a dark shape that he is not his yet. The one the page is about has a gold frame that points down to his board. When the
    /// three change, the two leap past each other, and a green word under each says what has become of him.
    /// </summary>
    internal sealed class RoadRoster
    {
        const float Left = 20, Y = 34, W = 125, H = 108, Gap = 8, Apart = 20, LeapTime = .6f;
        /// <summary>The lower edge of all of it.</summary>
        public const float Foot = Y + H + 14;
        const int N = 6;
        static readonly Color Lit = Design.Hex(0x4b4278);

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
            row = RoadCut.Part(parent, 0, 0, 1280, 200);
            var order = Order();
            int was = -1;
            float x = Left;
            for (int i = 0; i < N; i++)
            {
                int k = order[i], at = i, group = gains.Goes(k) ? 0 : gains.Owns(k) ? 1 : 2;
                if (group != was)
                {
                    if (was >= 0) x += Apart;
                    RoadKit.Icon(heads, group == 0 ? "team" : group == 1 ? "town" : "lock", x + 1, 8, 21);
                    RoadKit.Hard(RoadKit.Say(heads, x + 27, 9, group == 0 ? "In the team" : group == 1 ? "At home" : "Locked", 17, RoadKit.Text, true));
                    was = group;
                }
                xs[i] = x;
                x += W + Gap;
                cards.Add(Make(k, i));
                RoadCut.Feels(parent, xs[i] - Gap * .5f, Y - 4, W + Gap, H + 10, "road-shelf-" + i, on => { over[at] = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) press(Order()[at]); });
            }
        }

        /// <summary>Their masks from left to right: the three who go, the one in front first; who is at home; who is not his yet.</summary>
        List<int> Order()
        {
            var some = new List<int>();
            foreach (var k in gains.Three()) some.Add(k.Kind);
            foreach (int k in gains.Rest) if (gains.Owns(k)) some.Add(k);
            foreach (int k in gains.Rest) if (!gains.Owns(k)) some.Add(k);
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
            RoadKit.Tile(c.Box, kind, 5, 5, W - 10, 66, 1.08f, !his);
            RoadKit.Say(c.Box, 9, 76, ClimbBook.MaskNames[kind], 19, his ? RoadKit.Text : RoadKit.Dim, true);
            if (!his) { RoadKit.Icon(c.Box, "lock", W - 34, 9, 26); return c; }
            c.Level = RoadKit.Right(c.Box, 0, 79, W - 9, "", 15, RoadKit.Dim, true);
            c.Rises = RoadKit.Icon(c.Box, "up", W - 31, 9, 21);
            c.Tag = new RoadKit.Tag(c.Box, W * .5f, H - 8);
            return c;
        }

        void Paint(MeshGenerationContext ctx, Card c)
        {
            bool on = c.Kind == chosen;
            RoadCut.Fill(ctx, RoadKit.Round(-4, 5, W, H, 7), RoadKit.Shade);
            if (on)
            {
                RoadCut.Fill(ctx, RoadKit.Round(-4, -4, W + 8, H + 8, 10), RoadKit.Ink);
                RoadCut.Fill(ctx, new[] { new Vector2(W * .5f - 15, H + 2), new Vector2(W * .5f + 15, H + 2), new Vector2(W * .5f, H + 17.5f) }, RoadKit.Ink);
                RoadCut.Fill(ctx, RoadKit.Round(-2, -2, W + 4, H + 4, 8), RoadKit.Gold);
                RoadCut.Fill(ctx, new[] { new Vector2(W * .5f - 10.5f, H + 1), new Vector2(W * .5f + 10.5f, H + 1), new Vector2(W * .5f, H + 13) }, RoadKit.Gold);
            }
            RoadCut.Fill(ctx, RoadKit.Round(0, 0, W, H, 6), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadKit.Round(2.5f, 2.5f, W - 5, H - 5, 4), on ? Lit : Color.Lerp(RoadKit.Panel, Lit, c.Over));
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
