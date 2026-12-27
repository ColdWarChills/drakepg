using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// All heroes on one page, sorted by what they are (2026-12-27, the designer's "can we have like a proper menu for heroes, where we can see if they are melee, ranged, magic or whatever
    /// fits our heroes, like support"): on the shop's cloth lie their cards in two rows, under a line for each kind, everybody as he stands on the road with what he holds; on a card his name, his level
    /// with a green arrow if he can be made stronger, "New talent" if he has one to choose, and in its corner whether he is in the team. Who is not his yet is a dark shape on a dark card, with a lock or,
    /// once the tree offers him, the tree's own sign. Pointed at, a card says in one line what his block does. Along the foot, beside the banner that leads to the fight, stand the three who go there, what kind each of
    /// them is, and "Swap" beside each: then it is asked who of those at home fights instead (RoadStay.Instead). Any press on somebody else leads to his own page (RoadHeroes). It counts nothing and advises
    /// nothing: what is missing in a team is seen.
    /// </summary>
    internal sealed class RoadHeroesPage : IRoadPage
    {
        /// <summary>Which kinds lie beside each other (RoadKit.Sorts), row by row.</summary>
        internal static readonly int[][] Rows = { new[] { 0, 1 }, new[] { 2, 3 } };
        /// <summary>The cards lie between these two, all of both rows so far apart, one exactly under the other: a kind ends where its line does. A row's words, then its cards, then the next row.</summary>
        internal const float Left = 24, Right = 1256, Gap = 14, Top = 65, HeadH = 36, CardH = 220, Step1 = 272;
        /// <summary>At least so many are thought of in a row: with fewer the cards would only grow wider.</summary>
        const int Least = 5;
        const float Pad = 9, PicH = 153, ToldH = 46, BarX = 20, BarY = 626, BarW = 950, BarH = 78, One = 264, SwapW = 74;
        /// <summary>The line under a name.</summary>
        const float Low = 193;
        static readonly Color Has = Design.Hex(0x47701f), Told = new Color(.07f, .058f, .09f, .93f);

        sealed class Card
        {
            public VisualElement Lifts, Lit, Told;
            public bool Over;
            public float Lift;
        }

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int> look, swap;
        readonly VisualElement page;
        readonly List<Card> cards = new List<Card>();
        // Who has just come into the team (-1: nobody): his place there and the word on his card leap once.
        readonly int joined;
        readonly List<VisualElement> leaps = new List<VisualElement>();
        float shown, since;

        /// <summary>`ready`: a press counts now. `look`: to this one's own page; `swap`: this one of the three is to go home, somebody else fights instead.</summary>
        public RoadHeroesPage(VisualElement on, RoadGains gains, Func<bool> ready, Action<int> look, Action<int> swap, int joined)
        {
            (this.gains, this.ready, this.look, this.swap, this.joined) = (gains, ready, look, swap, joined);
            page = RoadTitle.Ground(on, "bg_road_heroes");
            foreach (var row in Rows) foreach (int sort in row) Head(sort);
            foreach (var k in RoadKits.All) cards.Add(Make(k.Kind));
            Team();
            Step(0);
        }

        // --- Where they lie ---

        /// <summary>Those of this kind, in the order in which they are met.</summary>
        internal static List<int> Of(int sort)
        {
            var some = new List<int>();
            foreach (var k in RoadKits.All) if (RoadKit.Sort(k.Kind) == sort) some.Add(k.Kind);
            return some;
        }

        /// <summary>Who comes after this one, as they lie here row by row; after the last one the first.</summary>
        internal static int After(int kind)
        {
            var all = new List<int>();
            foreach (var row in Rows) foreach (int sort in row) all.AddRange(Of(sort));
            return all[(all.IndexOf(kind) + 1) % all.Count];
        }

        /// <summary>How wide every card is: the fullest row fills the cloth.</summary>
        internal static float CardW
        {
            get
            {
                float least = float.MaxValue;
                foreach (var row in Rows)
                {
                    int n = 0;
                    foreach (int sort in row) n += Of(sort).Count;
                    n = Mathf.Max(n, Least);
                    least = Mathf.Min(least, (Right - Left - Gap * (n - 1)) / n);
                }
                return Mathf.Floor(least);
            }
        }

        /// <summary>Where this kind begins and ends, and the top of its words. The last one of a row goes on to the cloth's edge: there is room for another one.</summary>
        internal static (float x, float to, float y) Place(int sort)
        {
            float w = CardW;
            for (int r = 0; r < Rows.Length; r++)
            {
                float x = Left;
                for (int i = 0; i < Rows[r].Length; i++)
                {
                    int n = Of(Rows[r][i]).Count;
                    float to = x + n * w + (n - 1) * Gap;
                    if (Rows[r][i] == sort) return (x, i == Rows[r].Length - 1 ? Right : to, Top + r * Step1);
                    x = to + Gap;
                }
            }
            return default;
        }

        /// <summary>The upper left of his card.</summary>
        internal static (float x, float y) CardAt(int kind)
        {
            int sort = RoadKit.Sort(kind);
            var (x, _, y) = Place(sort);
            return (x + Of(sort).IndexOf(kind) * (CardW + Gap), y + HeadH);
        }

        // --- What is seen ---

        /// <summary>What they are, and a line over all of them.</summary>
        void Head(int sort)
        {
            var (x, to, y) = Place(sort);
            var row = RoadKit.Row(page, x + 2, y + 2, to - x - 2, 28, Justify.FlexStart);
            row.Add(RoadKit.MarkIn(RoadKit.Marks[sort], 21, RoadKit.Text));
            row.Add(RoadKit.In(RoadKit.Sorts[sort], 21, RoadKit.Text, true, 8));
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.flexGrow = 1;
            line.style.height = 3;
            line.style.marginLeft = 14;
            line.style.marginTop = 3;
            line.generateVisualContent += ctx =>
            {
                float w = line.contentRect.width;
                if (w < 2) return;
                RoadKit.Flat(ctx, 0, 1.6f, w, 1.4f, RoadKit.Ink);
                RoadKit.Flat(ctx, 0, 0, w, 1.8f, RoadKit.Bronze);
            };
            row.Add(line);
        }

        Card Make(int kind)
        {
            var (x, y) = CardAt(kind);
            float w = CardW, pw = w - 2 * Pad, foot = PicH - 11;
            bool his = gains.Owns(kind), joins = !his && gains.Open && gains.Offered.Contains(kind);
            var c = new Card { Lifts = RoadCut.Part(page, x, y, w, CardH) };
            c.Lifts.usageHints = UsageHints.DynamicTransform;
            var sheet = RoadKit.Paper(c.Lifts, 0, 0, w, CardH, his ? RoadKit.Card : RoadKit.ShutDark);
            Color light = his ? RoadKit.Ground(kind, true) : RoadKit.ShutLight, dark = his ? RoadKit.Ground(kind, false) : RoadKit.Panel, floor = his ? RoadKit.Floor(kind) : RoadKit.ShutFloor;
            int arm = gains.Holds[kind];
            // The light and the floor lie in the middle of every frame, and he stands in them.
            float off = RoadTownThing.Light(kind, arm, pw - 16, PicH - 16);
            var hold = RoadCut.Part(sheet, Pad, Pad, pw, PicH, ctx => RoadKit.Pool(ctx, pw, PicH, light, dark, new Vector2(pw * .5f, PicH * .52f), 70, floor, PicH - 27));
            hold.style.overflow = Overflow.Hidden;
            RoadTownThing.Picture(hold, pw * .5f - off, foot, pw - 16, PicH - 16, kind, arm, !his);
            // What his block does, over the foot of his picture, as long as he is pointed at.
            c.Told = RoadCut.Part(sheet, Pad, Pad + PicH - ToldH, pw, ToldH, ctx => { RoadKit.Flat(ctx, 0, 0, pw, ToldH, Told); RoadKit.Flat(ctx, 0, 0, pw, 1.6f, RoadKit.Bronze); });
            var says = RoadKit.Lines(c.Told, 6, 0, pw - 12, RoadTownThing.Does(kind, his ? arm : 0), 17, RoadKit.Text, false, TextAnchor.MiddleCenter);
            says.style.height = ToldH;
            c.Told.style.opacity = 0;
            RoadKit.Name(sheet, Pad + 5, 165, ClimbBook.MaskNames[kind], 25, his ? RoadKit.Dark : joins ? RoadKit.Text : RoadKit.Dim);
            // Under his name how far he is, and in the corner beside it how he stands to the team.
            var low = RoadKit.Row(sheet, Pad + 5, Low, pw - 10, 20, Justify.FlexStart);
            low.Add(RoadKit.In(his ? $"Level {gains.StepsOf(kind) + 1}" : "Later at the tree", 17, his ? RoadKit.Brown : RoadKit.Dim));
            if (his && gains.CanGive(kind)) low.Add(RoadKit.SignIn("up", 15, 7));
            // What the strip said over "Heroes" is found again on whoever it is about: on the card's upper edge, over nobody's head.
            if (his && gains.Waits(kind)) new RoadKit.Tag(sheet, w * .5f, -13) { Word = "New talent" };
            var end = RoadKit.Row(sheet, Pad + 5, Low, pw - 10, 20, Justify.FlexEnd);
            if (gains.Goes(kind))
            {
                end.Add(RoadKit.SignIn("check", 17));
                end.Add(RoadKit.In("In the team", 17, Has, true, 6));
                if (kind == joined) Leaps(end, 100);
            }
            else if (joins)
            {
                low.Clear();
                low.Add(RoadKit.MarkIn("tree", 19, RoadKit.Green));
                low.Add(RoadKit.In("Can join at the tree", 17, RoadKit.Green, true, 6));
            }
            else if (!his) RoadKit.Mark(sheet, "lock", w - Pad - 5 - 24, 179, 24, RoadKit.Dim);
            c.Lit = RoadCut.Part(c.Lifts, 0, 0, w, CardH, ctx => RoadKit.PaintChosen(ctx, w, CardH, RoadKit.Lit));
            Feels(page, x, y, w, CardH, "road-who-" + kind, kind, o => c.Over = o);
            return c;
        }

        /// <summary>The three who go to the next fight, the one in front first, and what each of them is.</summary>
        void Team()
        {
            var bar = RoadKit.Frame(page, BarX, BarY, BarW, BarH);
            RoadKit.Name(bar, 20, 22, "Your team", 26, RoadKit.Text);
            var three = gains.Three();
            // With nobody at home there is nobody to change with.
            bool more = Array.Exists(gains.Rest, gains.Owns);
            for (int i = 0; i < three.Length; i++)
            {
                int kind = three[i].Kind;
                float x = BarW - One * (three.Length - i) + 6;
                var one = RoadCut.Part(bar, x, 9, 170, 60);
                RoadKit.Tile(one, kind, 0, 0, 60, 60);
                var name = RoadKit.Say(one, 71, 4, ClimbBook.MaskNames[kind], 21, RoadKit.Text, true);
                RoadKit.Mark(one, RoadKit.RoleMark(kind), 72, 32, 18, RoadKit.Dim);
                RoadKit.Say(one, 97, 31, RoadKit.Role(kind), 17, RoadKit.Dim);
                if (kind == joined) Leaps(one, 30);
                Feels(bar, x - 6, 3, One - 12, BarH - 6, "road-mate-" + i, kind, o => name.style.color = o ? RoadKit.Gold : RoadKit.Text);
                if (more) RoadKit.Button(bar, x + One - 20 - SwapW, 22, SwapW, 34, RoadKit.Push.Plain, "Swap", 18, "road-swap-" + i, () => { if (ready()) swap(kind); });
            }
        }

        /// <summary>It leaps once, round the point so many per cent from its left.</summary>
        void Leaps(VisualElement what, float from)
        {
            what.style.transformOrigin = new TransformOrigin(Length.Percent(from), Length.Percent(50));
            what.usageHints = UsageHints.DynamicTransform;
            leaps.Add(what);
        }

        void Feels(VisualElement on, float x, float y, float w, float h, string id, int kind, Action<bool> over) =>
            RoadCut.Feels(on, x, y, w, h, id, o => { over(o); if (o) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) look(kind); });

        // --- The page ---

        public bool Back() => false;
        public void Drop() => page.RemoveFromHierarchy();

        public void Step(float dt)
        {
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            if (leaps.Count > 0)
            {
                // (Once the page is there and one looks at it.)
                since += dt;
                float u = Mathf.Clamp01((since - .22f) / .34f);
                foreach (var l in leaps) l.style.scale = new Scale(Vector3.one * (1 + .16f * Mathf.Sin(Mathf.PI * u)));
                if (u >= 1) leaps.Clear();
            }
            foreach (var c in cards)
            {
                float to = Mathf.MoveTowards(c.Lift, c.Over && ready() ? 1 : 0, dt * 9);
                if (to == c.Lift && dt > 0) continue;
                c.Lift = to;
                c.Lit.style.opacity = to;
                c.Told.style.opacity = to;
                c.Lifts.style.translate = new Translate(0, -4 * to);
            }
        }
    }
}
