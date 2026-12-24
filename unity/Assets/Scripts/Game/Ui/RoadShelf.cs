using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// All six heroes in one row along the top of their page (2026-12-24, his "a more general interface to see all the unlocked heroes and
    /// locked ones"): on the left the three who go, as they walk, on the right those at home. Under each his name and the one thing to
    /// know of him, his level. Who is not his yet is a shape of dark paper without a name (RoadShape), only that the tree brings him is said there; the
    /// moment he joins he turns over. A line in his own colour lies under the one the page is about.
    /// </summary>
    internal sealed class RoadShelf
    {
        const float First = 246, PlaceW = 138, Air = 6, Apart = 26, Top = 152, High = 48, Tall = 118;
        /// <summary>The line under all of it.</summary>
        public const float Foot = Top + High + 5;
        const int N = 6;
        /// <summary>Slow enough to see who goes where.</summary>
        const float LeapTime = .9f;

        /// <summary>One of the six places: what is written there, and what feels the pointer.</summary>
        sealed class Place
        {
            public float X;
            public VisualElement Mark;
            public Label Name, Says;
            /// <summary>Seconds he still says what has just become of him; what stands there after it.</summary>
            public float Rose;
            public string Line;
            public Color Ink;
            public float Lift, Lit;
            public bool Over;
        }

        sealed class Figure
        {
            public int Kind, At;
            public VisualElement Box;
            public Vector2 Feet;
            /// <summary>Where he leaps from (a place), how high, and how far he is; under 0: he stands.</summary>
            public int From;
            public float High, T = -1, Pop;
        }

        /// <summary>What stands over the three on the right.</summary>
        readonly Label others;
        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int> press;
        readonly VisualElement strips, bodies;
        readonly Place[] places = new Place[N];
        readonly Figure[] figures = new Figure[N];
        int chosen = -1;

        /// <summary>`press`: somebody is chosen. `ready`: a press counts now.</summary>
        public RoadShelf(VisualElement parent, RoadGains gains, Func<bool> ready, Action<int> press)
        {
            this.gains = gains;
            this.ready = ready;
            this.press = press;
            strips = RoadCut.Part(parent, 0, 0, 1280, Foot + 20, ctx =>
            {
                for (int side = 0; side < 2; side++) RoadCut.Sheet(ctx, RoadCut.Box(Edge(side), Top, Wide, High, 6), 4);
            });
            for (int side = 0; side < 2; side++) others = RoadCut.Lamp(parent, Edge(side) + Wide * .5f, 15, side == 0 ? "Team" : "", 17, new Color(RoadCut.Cream.r, RoadCut.Cream.g, RoadCut.Cream.b, .86f), .5f);
            for (int i = 0; i < N; i++)
            {
                int at = i;
                var p = places[i] = new Place { X = Edge(i / 3) + Air + PlaceW * (i % 3 + .5f) };
                p.Mark = RoadCut.Part(strips, p.X - PlaceW * .5f, Top, PlaceW, High, ctx => Mark(ctx, p, KindAt(at)));
                p.Name = RoadCut.Word(strips, p.X, Top + 17, "", 21, RoadCut.Ink, .5f, true);
                p.Says = RoadCut.Word(strips, p.X, Top + 36.5f, "", 15.5f, RoadCut.Ink, .5f, false, true);
            }
            bodies = RoadCut.Part(parent, 0, 0, 1280, Foot);
            for (int i = 0; i < N; i++) Stand(i, KindAt(i));
            for (int i = 0; i < N; i++)
            {
                int at = i;
                RoadCut.Feels(parent, places[i].X - PlaceW * .5f, 26, PlaceW, Foot - 26, "road-shelf-" + i, on =>
                {
                    places[at].Over = on;
                    if (on) Sfx.Once("tap", 1.2f, .05f);
                }, () => { if (ready()) press(KindAt(at)); });
            }
        }

        const float Wide = 3 * PlaceW + 2 * Air;
        static float Edge(int side) => First + side * (Wide + Apart);

        /// <summary>Who has this place: the three who go as they walk, the one in front on the right; then the others.</summary>
        int KindAt(int at) => at < 3 ? gains.Three()[2 - at].Kind : gains.Rest[at - 3];
        public int PlaceOf(int kind)
        {
            for (int i = 0; i < N; i++) if (KindAt(i) == kind) return i;
            return 0;
        }

        /// <summary>His picture at this place. `turns`: his dark shape stood there until now, and turns over.</summary>
        void Stand(int at, int kind, bool turns = false)
        {
            var f = figures[at];
            f?.Box.RemoveFromHierarchy();
            figures[at] = f = new Figure { Kind = kind, At = at, From = at };
            bool his = gains.Owns(kind);
            int arm = his ? gains.Holds[kind] : 0;
            var still = RoadBody.Portrait(kind, arm, Tall, !his);
            float w = still?.Wide ?? 96, h = still?.High ?? 96;
            f.Feet = still?.Feet ?? new Vector2(48, 96);
            f.Box = RoadCut.Part(bodies, 0, 0, w, h);
            f.Box.usageHints = UsageHints.DynamicTransform;
            f.Box.style.transformOrigin = new TransformOrigin(f.Feet.x, f.Feet.y);
            var feet = f.Feet;
            RoadCut.Part(f.Box, 0, 0, w, h, ctx => RoadCut.Oval(ctx, feet + new Vector2(-6, 2.6f), 40, 4.2f, new Color(.24f, .14f, .10f, .42f)));
            if (still == null) { new ClimbMask(f.Box, 48, 52, 82, kind).style.opacity = his ? 1 : .4f; Put(f); return; }
            // The box is moved in every frame; what turns over lies in it.
            var on = RoadCut.Part(f.Box, 0, 0, w, h);
            on.style.transformOrigin = new TransformOrigin(f.Feet.x, f.Feet.y);
            var face = Face(on, still, !his);
            if (turns && his) RoadShape.Turn(on, Face(on, RoadBody.Portrait(kind, arm, Tall, true), true), face);
            Put(f);
        }

        /// <summary>The card's thickness, then he.</summary>
        static VisualElement Face(VisualElement on, RoadBody.Still still, bool dark)
        {
            var face = RoadCut.Part(on, 0, 0, still.Wide, still.High);
            foreach (var (down, ink) in new[] { (2.4f, dark ? new Color(.05f, .05f, .12f) : new Color(.36f, .30f, .27f)), (0f, Color.white) })
            {
                var e = RoadCut.Part(face, 0, down, still.Wide, still.High);
                e.style.backgroundImage = still.Picture;
                e.style.unityBackgroundImageTintColor = ink;
            }
            return face;
        }

        /// <summary>What has to be known of him, in one line. `calls`: something waits there for a press.</summary>
        public static string Line(RoadGains gains, int kind, out bool calls)
        {
            calls = false;
            if (gains.Owns(kind))
            {
                calls = gains.Waits(kind);
                return calls ? RoadTold.Choose : $"Level {gains.StepsOf(kind) + 1}";
            }
            // The tree brings them, one at a time.
            calls = gains.Open;
            return calls ? "Free" : "From the tree";
        }

        /// <summary>Everything written there, as it is now. `kind`: whom the page is about.</summary>
        public void Say(int kind)
        {
            chosen = kind;
            // Whoever of them is his stays at home. With none of them his nobody does: the tree has one for him, or not yet.
            others.text = Array.Exists(gains.Rest, gains.Owns) ? "At home" : gains.Open ? "Choose one" : "";
            for (int i = 0; i < N; i++)
            {
                int k = KindAt(i);
                var p = places[i];
                bool his = gains.Owns(k);
                // Who is not his yet has no name: the one line stands in the middle.
                p.Name.text = his ? ClimbBook.MaskNames[k] : "";
                p.Name.style.color = RoadCut.Of(k);
                p.Says.style.top = Top + (his ? 36.5f : High * .5f);
                p.Line = Line(gains, k, out bool calls);
                p.Ink = calls ? RoadCut.Calls : his ? RoadCut.Ink : RoadCut.Faint;
                p.Rose = 0;
                Tell(p);
                p.Mark.MarkDirtyRepaint();
                // Somebody else has this place, or he is his now.
                if (figures[i].Kind != k) Stand(i, k);
            }
        }

        static void Tell(Place p)
        {
            p.Says.text = p.Line;
            p.Says.style.color = p.Ink;
        }

        /// <summary>He rests and has a level more for nothing, as strong as the weakest of the three: for a moment his line says why.</summary>
        public void Keeps(int kind, int level)
        {
            Tells(kind, $"Keeps up: level {level}", 2.8f);
            figures[PlaceOf(kind)].Pop = 1;
        }

        /// <summary>His line says this in green for so many seconds.</summary>
        public void Tells(int kind, string what, float time)
        {
            var p = places[PlaceOf(kind)];
            p.Says.text = what;
            p.Says.style.color = RoadCut.Green;
            p.Rose = time;
        }

        /// <summary>He holds another weapon, or he is his now (`turns`: he turns over).</summary>
        public void Anew(int kind, bool turns = false)
        {
            int at = PlaceOf(kind);
            Stand(at, kind, turns);
            if (!turns) figures[at].Pop = 1;
        }

        /// <summary>`goes` has taken the place of `stays` (RoadGains.Swap): they leap past each other, he high over the other one. Who goes stands where his
        /// way of walking puts him, so the others of the three may move too.</summary>
        public void Change(int goes, int stays)
        {
            var were = (Figure[])figures.Clone();
            for (int i = 0; i < N; i++)
            {
                int k = KindAt(i);
                var f = Array.Find(were, o => o.Kind == k);
                figures[i] = f;
                if (f.At == i) continue;
                f.From = f.At;
                f.At = i;
                f.T = 0;
                f.High = k == goes ? 58 : k == stays ? 26 : 12;
                f.Box.BringToFront();
            }
            figures[PlaceOf(goes)].Box.BringToFront();
        }

        static void Mark(MeshGenerationContext ctx, Place p, int kind)
        {
            if (p.Lift > .01f) RoadCut.Fill(ctx, RoadCut.Box(4, 4, PlaceW - 8, High - 8, 4), new Color(1, 1, .97f, .55f * p.Lift));
            if (p.Lit > .01f) RoadCut.Line(ctx, Faded(RoadCut.Of(kind), p.Lit), 4, new Vector2(PlaceW * .5f - 50 * p.Lit, High - 2.6f), new Vector2(PlaceW * .5f + 50 * p.Lit, High - 2.6f));
        }
        static Color Faded(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Put(Figure f)
        {
            var p = places[f.At];
            float x = p.X, up = 4 * p.Lift, size = 1 + .10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(f.Pop)) + .035f * p.Lift;
            if (f.T >= 0)
            {
                float u = MaskClimbScreen.Smooth(0, 1, f.T / LeapTime), arc = 4 * u * (1 - u);
                x = Mathf.Lerp(places[f.From].X, x, u);
                up += f.High * arc;
                // Up there he is a little smaller: his head stays in the picture.
                size *= 1 - .0036f * f.High * arc;
            }
            f.Box.style.translate = new Translate(x - f.Feet.x, Top + 2 - f.Feet.y - up);
            f.Box.style.scale = new Scale(new Vector3(size, size, 1));
        }

        public void Step(float dt)
        {
            for (int i = 0; i < N; i++)
            {
                var p = places[i];
                if (p.Rose > 0 && (p.Rose -= dt) <= 0) Tell(p);
                float lift = Mathf.MoveTowards(p.Lift, p.Over && ready() ? 1 : 0, dt * 8), lit = Mathf.MoveTowards(p.Lit, KindAt(i) == chosen ? 1 : 0, dt * 7);
                if (lift != p.Lift || lit != p.Lit) { p.Lift = lift; p.Lit = lit; p.Mark.MarkDirtyRepaint(); }
            }
            foreach (var f in figures)
            {
                if (f.T >= 0 && (f.T += dt) >= LeapTime) { f.T = -1; f.Pop = 1; Sfx.Once("paper_land", .9f, .08f); }
                f.Pop = Mathf.Max(0, f.Pop - dt * 2.6f);
                Put(f);
            }
        }
    }
}
