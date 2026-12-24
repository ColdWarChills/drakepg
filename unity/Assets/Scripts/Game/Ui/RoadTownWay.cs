using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// His way at the foot of the city (2026-12-24, his "need a clear way to progress"): the ten fights of the road, numbered.
    /// Those he has won are lit lanterns, and he may go there again; at the next one stands the gold sign, "Go", with the monster
    /// that waits there beside it; the ones behind it are dark. At the end of each stretch stands its giant, a dark shape until it
    /// is his turn. A fight won: its lantern lights up, the sign hops on, the next monster stands up. The stretch he is on has
    /// nearly the whole road, the other one the end of it. The sign says for which level that fight is made; as long as one of the three is under
    /// it, there and on his card in the same colour.
    /// </summary>
    internal sealed class RoadTownWay : VisualElement
    {
        const int N = 10, Thorn = 4, Bog = 9;
        static readonly string[] Names = { "Sprouts", "Mosslings", "Bandits", "Boar", "Thornheart", "Tadpoles", "Toads", "Lurkers", "Revenant", "Bogmother" };
        /// <summary>The sign's board: how wide with its point, how high, how long the point is, how high over the road its top is.</summary>
        const float SignW = 240, SignH = 98, Tip = 30, SignUp = 120;

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);
        static float Line(float x) => RoadTownStage.RoadY(x);

        /// <summary>Where everything stands while a certain fight is the next.</summary>
        sealed class Map
        {
            public readonly float[] X = new float[N], Size = new float[N];
            /// <summary>The sign's left edge, the middle of the monster beside it, how far the road is lit, where the fen begins.</summary>
            public float Sign, Foe, Lit, Seam;
            public float ThornX, BogX, BogTall;
        }

        static Map Lay(int next)
        {
            var m = new Map { ThornX = 926 };
            bool wood = next <= Thorn;
            for (int i = 0; i < N; i++) m.Size[i] = i == Thorn || i == Bog ? 1.14f : 1;
            if (wood)
            {
                float apart = next == Thorn ? 132 : 76;
                for (int i = 0; i < Thorn; i++) m.X[i] = i < next ? 58 + apart * i : 446 + 95 * i;
                m.X[Thorn] = 806;
                for (int i = Thorn + 1; i < N; i++) { m.X[i] = 1112 + 36 * (i - 5); m.Size[i] *= .66f; }
                m.Sign = next < Thorn ? 36 + 76 * next : 568;
                m.Seam = 1088;
                m.BogX = 1196;
                m.BogTall = 118;
            }
            else
            {
                float apart = next == Bog ? 128 : 76;
                for (int i = 0; i <= Thorn; i++) { m.X[i] = 24 + 32 * i; m.Size[i] *= .66f; }
                for (int i = Thorn + 1; i < Bog; i++) m.X[i] = i < next ? 222 + apart * (i - 5) : 582 + 69 * (i - 5);
                m.X[Bog] = 884;
                m.Sign = next < Bog ? 198 + 76 * (next - 5) : 632;
                m.Seam = 184;
                m.BogX = 1010;
                m.BogTall = 218;
            }
            m.Foe = next == Thorn ? m.ThornX : next == Bog ? m.BogX : m.Sign + SignW + 92;
            m.Lit = m.Foe + (next == Thorn || next == Bog ? 96 : 66);
            return m;
        }

        // --- A monster, cut out ---

        /// <summary>It stands on its feet at a place of the road; what lies under it is its shade.</summary>
        sealed class Cutout
        {
            public readonly VisualElement Box;
            public readonly float Wide, Tall;
            const float Air = RoadBody.CutAir;

            public Cutout(VisualElement parent, string key, float tall, bool turned, bool dark = false, bool shade = true)
            {
                Tall = tall;
                var tex = RoadBody.Cut(key, tall, turned, dark);
                var art = Art.Get(key);
                Wide = art != null ? tall * art.rect.width / art.rect.height : tall;
                float w = Wide + 2 * Air, h = tall + 2 * Air;
                Box = Ui.Rect(parent, 0, 0, w, h, Color.clear);
                Box.usageHints = UsageHints.DynamicTransform;
                Box.style.transformOrigin = new TransformOrigin(w * .5f, tall + Air);
                if (shade)
                {
                    float rx = Mathf.Min(Wide * .46f, 90);
                    var spot = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(spot, 0, 0);
                    Ui.Size(spot, w, h);
                    spot.generateVisualContent += ctx => ClimbRack.Glow(ctx, new Vector2(w * .5f + 4, tall + Air), rx, 11, new Color(.03f, .02f, .09f, .62f));
                    Box.Add(spot);
                }
                // The card's thickness under it, then its face.
                if (!dark) Face(tex, key, turned, w, h, 2.6f, new Color(.36f, .30f, .27f));
                Face(tex, key, turned, w, h, 0, Color.white);
            }

            void Face(Texture2D tex, string key, bool turned, float w, float h, float down, Color ink)
            {
                VisualElement e;
                if (tex != null)
                {
                    e = Ui.Rect(Box, 0, down, w, h, Color.clear);
                    e.style.backgroundImage = tex;
                }
                else
                {
                    e = Ui.Image(Box, Air, Air + down, w - 2 * Air, h - 2 * Air, key);
                    if (turned) e.style.scale = new Scale(new Vector3(-1, 1, 1));
                }
                e.pickingMode = PickingMode.Ignore;
                e.style.unityBackgroundImageTintColor = ink;
            }

            /// <summary>Its feet, how big, how far it is squeezed flat, how it leans.</summary>
            public void At(float x, float y, float size = 1, float squash = 0, float lean = 0)
            {
                Box.style.translate = new Translate(x - Wide * .5f - Air, y - Tall - Air);
                Box.style.scale = new Scale(new Vector3(size * (1 + .5f * squash), size * (1 - squash), 1));
                Box.style.rotate = new Rotate(new Angle(lean));
            }
            public float Much { set { Box.style.opacity = value; Box.style.display = value > .004f ? DisplayStyle.Flex : DisplayStyle.None; } }
        }

        static bool Turned(int face) => RoadKits.Foes[face].Tall >= 100;

        /// <summary>The ones who wait at a fight: of the small ones three, of those who come in numbers two, a big one alone.</summary>
        sealed class Party
        {
            public readonly List<(Cutout of, float x, float y, float phase)> All = new List<(Cutout, float, float, float)>();
            readonly bool small;
            /// <summary>How high the tallest of them stands.</summary>
            public float Tall { get { float t = 0; foreach (var (of, _, _, _) in All) t = Mathf.Max(t, of.Tall); return t; } }
            public Party(VisualElement parent, int face, float wide, float high)
            {
                var kind = RoadKits.Foes[face];
                var art = Art.Get(kind.Art);
                float slim = art != null ? art.rect.width / art.rect.height : 1;
                small = kind.Small;
                float tall = Mathf.Min(high, wide / slim);
                if (face == RoadKits.Mossling || face == RoadKits.Bandit || face == RoadKits.Toad || face == RoadKits.Lurker)
                {
                    All.Add((new Cutout(parent, kind.Art, tall * .72f, Turned(face)), wide * .20f, -13, 1.9f));
                    All.Add((new Cutout(parent, kind.Art, tall * .84f, Turned(face)), -wide * .13f, 3, 0));
                    return;
                }
                if (!small) { All.Add((new Cutout(parent, kind.Art, tall, Turned(face)), 0, 0, 0)); return; }
                All.Add((new Cutout(parent, kind.Art, tall * .60f, Turned(face)), -wide * .19f, -13, 1.1f));
                All.Add((new Cutout(parent, kind.Art, tall * .66f, Turned(face)), wide * .27f, -9, 2.3f));
                All.Add((new Cutout(parent, kind.Art, tall * .78f, Turned(face)), wide * .02f, 6, 0));
            }

            /// <summary>`up`: how far they have stood up, 0 to 1 and a little over; `lit`: the pointer is on them.</summary>
            public void Step(float x, float y, float up, float time, float lit)
            {
                foreach (var (of, dx, dy, phase) in All)
                {
                    float hop = small ? Mathf.Abs(Mathf.Sin(time * 3.1f + phase)) * 5 : 0, breath = small ? 0 : .012f * Mathf.Sin(time * 2.1f + phase);
                    of.At(x + dx, y + dy - hop - 5 * lit, .2f + .8f * Mathf.Clamp(up, 0, 1.2f), (1 - Mathf.Clamp01(up)) * .7f + breath, small ? 2.4f * Mathf.Sin(time * 3.1f + phase) : 0);
                    of.Much = Mathf.Clamp01(up * 4);
                }
            }
            public void Drop() { foreach (var (of, _, _, _) in All) of.Box.RemoveFromHierarchy(); }
        }

        // --- A fight's lantern ---

        sealed class Lantern
        {
            public const float W = 46, H = 84, Foot = 80;
            /// <summary>What feels the pointer, and stays; what lifts in it; its picture.</summary>
            public VisualElement Box, Moves, Seen;
            public Label Number;
            public int Of;
            /// <summary>How brightly it burns, 0 to 1; as it was drawn last; how far it has come up; how far the pointer lifts it; how far they who
            /// fought there stand on it.</summary>
            public float On, Drawn = -1, Up = 1, Rise, Stood;
            public bool Over;
        }

        static Vector2[] Round(float x, float y, float w, float h, float r)
        {
            const int n = 7;
            var pts = new Vector2[4 * n];
            for (int c = 0; c < 4; c++)
            {
                var mid = new Vector2(c == 0 || c == 3 ? x + r : x + w - r, c < 2 ? y + r : y + h - r);
                for (int i = 0; i < n; i++)
                {
                    float a = (180 + 90 * c + 90f * i / (n - 1)) * Mathf.Deg2Rad;
                    pts[c * n + i] = mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
            }
            return pts;
        }

        static readonly Color LitTop = Design.Hex(0xfff6e0), LitFoot = Design.Hex(0xf6cd8f), DarkTop = Design.Hex(0x4c4887), DarkFoot = Design.Hex(0x323060),
            LitWood = Design.Hex(0x7b5539), DarkWood = Design.Hex(0x2a274f), DarkInk = Design.Hex(0xd9d5ee);

        static void DrawLantern(MeshGenerationContext ctx, float on, float lit)
        {
            const float mid = Lantern.W * .5f, w = 42, h = 42, y1 = Lantern.Foot - 13, y0 = y1 - h;
            var wood = Color.Lerp(DarkWood, LitWood, on);
            ClimbRack.Glow(ctx, new Vector2(mid + 1, Lantern.Foot), 16, 4.4f, new Color(.03f, .02f, .09f, .6f));
            RoadCut.Fill(ctx, RoadCut.Box(mid - 2.3f, y1 - 2, 4.6f, 16, 1), wood);
            var body = Round(mid - w * .5f, y0, w, h, 15);
            if (on < 1) RoadCut.Soft(ctx, body, 0, 3, 6, new Color(.02f, .02f, .09f, .5f * (1 - on)));
            Color top = Color.Lerp(DarkTop, LitTop, on), foot = Color.Lerp(DarkFoot, LitFoot, on);
            RoadCut.Fill(ctx, body, Color.Lerp(top, Color.white, .5f * lit), Color.Lerp(foot, LitTop, .5f * lit));
            // Its folds, bent as it bulges.
            for (int i = 1; i < 6; i++)
            {
                float y = y0 + h * i / 6, bow = i < 3 ? -1.6f : i > 3 ? 1.6f : 0, half = w * .5f - (i == 1 || i == 5 ? 4.2f : 1);
                RoadCut.Line(ctx, new Color(.35f, .18f, .10f, Mathf.Lerp(.0f, .20f, on)) + new Color(0, 0, 0, .16f * (1 - on)), 1, new Vector2(mid - half, y), new Vector2(mid - half * .5f, y + bow * .75f), new Vector2(mid, y + bow),
                    new Vector2(mid + half * .5f, y + bow * .75f), new Vector2(mid + half, y));
            }
            foreach (float y in new[] { y0 - 3, y1 - 2.4f }) RoadCut.Fill(ctx, RoadCut.Box(mid - 10, y, 20, 5.4f, 1.6f), wood);
        }

        // --- All of it ---

        readonly RoadTownStage stage;
        readonly Action<int> go;
        readonly int won, before, next;
        readonly Map from, to;
        readonly Lantern[] lanterns = new Lantern[N];
        readonly Party[] seen = new Party[N];
        readonly VisualElement back, front, sign, lifts, board, again;
        readonly Label which, level, name5, name10, waits, pays;
        readonly Party party;
        readonly Cutout thornDark, thorn, bogDark, bog;
        readonly VisualElement thornEyes, bogEyes;
        float time, over, signDrawn = -1, foeUp, called, poke;
        /// <summary>One of the three is not as strong as the next fight asks.</summary>
        public bool Under;
        bool signOver, foeOver, againOver, over5, over10;
        /// <summary>The lantern the pointer is on, and the last one it was on (-1: none).</summary>
        int ahead = -1, named = -1;
        /// <summary>The won fight he has pressed (-1: none), how far its button has come up, and how long it stays without the pointer.</summary>
        int picked = -1;
        float pop, stays;
        const float Stays = 2.6f, AgainH = 46;

        /// <summary>`before`: how many fights were won when he last saw it, `won`: now. `go`: he goes to this one. `plain`: before his very first
        /// fight, when nobody has a level yet: the sign says where to, no more.</summary>
        public RoadTownWay(VisualElement parent, RoadTownStage stage, int before, int won, Action<int> go, bool plain)
        {
            this.stage = stage;
            this.go = go;
            this.won = won;
            this.before = before;
            next = Mathf.Min(won, N - 1);
            from = Lay(Mathf.Min(before, N - 1));
            to = Lay(next);
            // All ten are won: the last lantern burns beside the sign's tip.
            if (won > next) { from.X[Bog] += 26; to.X[Bog] += 26; }
            name = "road-way";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.transformOrigin = new TransformOrigin(0, 0);
            parent.Add(this);
            back = Ui.Rect(this, 0, 0, 1280, 720, Color.clear);
            front = Ui.Rect(this, 0, 0, 1280, 720, Color.clear);

            // The giants: a dark shape with two eyes, in his colours when it is his turn. The first one is gone once he is down.
            if (won <= Thorn)
            {
                (thornDark, thorn, thornEyes) = Giant(Thorn, 228, new Vector2(.555f, .186f), new Vector2(.467f, .190f), next == Thorn);
                (bogDark, bog, bogEyes) = Giant(Bog, 218, new Vector2(.345f, .307f), new Vector2(.141f, .321f), false);
            }
            else if (won <= Bog) (bogDark, bog, bogEyes) = Giant(Bog, 218, new Vector2(.345f, .307f), new Vector2(.141f, .321f), next == Bog);

            for (int i = 0; i < N; i++) lanterns[i] = Make(i);
            // The dark ones tell their names.
            if (won < Thorn) name5 = Far(Thorn, to.ThornX, 130, 220, on => over5 = on);
            if (won < Bog) name10 = Far(Bog, to.BogX, to.BogTall * .7f, to.BogTall, on => over10 = on);
            if (next != Thorn && next != Bog) party = new Party(front, RoadKits.Road[next].Face, 156, 116);

            // The sign, over everything that stands there.
            sign = Ui.Rect(front, 0, 0, SignW, SignUp, Color.clear);
            sign.name = "road-go";
            sign.usageHints = UsageHints.DynamicTransform;
            sign.pickingMode = PickingMode.Position;
            sign.style.transformOrigin = new TransformOrigin(SignW * .45f, SignUp);
            lifts = Ui.Rect(sign, 0, 0, SignW, SignUp, Color.clear);
            lifts.pickingMode = PickingMode.Ignore;
            lifts.usageHints = UsageHints.DynamicTransform;
            board = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(board, 0, 0);
            Ui.Size(board, SignW, SignUp + 12);
            board.generateVisualContent += DrawSign;
            lifts.Add(board);
            which = RoadCut.Word(lifts, (SignW - Tip) * .5f + 3, 23, Says(before == won ? next : Mathf.Min(before, N - 1), before), 20, RoadCut.Brown, .5f, false, true);
            RoadCut.Word(lifts, plain ? (SignW - Tip) * .5f + 3 : 66, 60, "Go", 63, RoadCut.Brown, .5f, true);
            level = RoadCut.Word(lifts, 157, 63, "", 19.5f, RoadCut.Brown, .5f, true);
            if (!plain) For(before == won ? next : Mathf.Min(before, N - 1));
            Press(sign, () => go(next), on => signOver = on);
            // The one who waits beside it answers.
            if (won == next)
            {
                float w = next == Thorn ? 170 : next == Bog ? 200 : 150, h = next == Thorn ? 220 : next == Bog ? 210 : 112;
                Press(Ui.Rect(front, to.Foe - w * .5f, Line(to.Foe) + 6 - h, w, h, Color.clear), Poke, on => foeOver = on);
            }
            again = RoadCut.Button(front, 0, 0, 136, AgainH, "Fight again", 20, true, () => { if (picked >= 0) go(picked); }, "road-again");
            Ui.Place(again.Q<Label>(), 68, 15, .5f, .5f);
            pays = RoadCut.Word(again[0], 68, 33, "", 16, RoadCut.Brown, .5f, false, true);
            waits = RoadCut.Lamp(front, 0, 0, "", 20, RoadCut.Cream, .5f);
            waits.style.opacity = 0;
            again.RegisterCallback<PointerEnterEvent>(_ => againOver = true);
            again.RegisterCallback<PointerLeaveEvent>(_ => againOver = false);
            again.style.display = DisplayStyle.None;
            time = before == won ? 9 : 0;
            foeUp = before == won || next == before ? 1 : 0;
            Step(0);
        }

        /// <summary>What stands on the sign over "Go", with so many fights won.</summary>
        static string Says(int fight, int won) => won > fight ? $"Fight {fight + 1} again" : Called(fight);
        static string Called(int fight) => $"Fight {fight + 1}: {Names[RoadKits.Road[fight].Face]}";
        /// <summary>And the level it is made for.</summary>
        void For(int fight) => level.text = $"For level {fight + 1}";

        /// <summary>A giant whose turn has not come: under the pointer he says who he is and which fight is his.</summary>
        Label Far(int fight, float x, float w, float h, Action<bool> on)
        {
            float foot = Line(x);
            var hit = Ui.Rect(back, x - w * .5f, foot - h, w, h, Color.clear);
            hit.name = "road-far-" + (fight + 1);
            Press(hit, () => Sfx.Once("boss_call", 1, .1f), on);
            // One who stands near wears it on his dark chest: over his head the shop has its things.
            var l = RoadCut.Lamp(front, Mathf.Min(x, 1176), h > 150 ? foot - h * .5f : foot - h - 16, Called(fight), 20, RoadCut.Cream, .5f);
            l.style.opacity = 0;
            return l;
        }

        (Cutout, Cutout, VisualElement) Giant(int fight, float tall, Vector2 eye, Vector2 other, bool his)
        {
            string key = RoadKits.Foes[RoadKits.Road[fight].Face].Art;
            var dark = new Cutout(back, key, tall, true, true);
            // His eyes, over the dark: `eye` and `other` are parts of his width and height.
            var eyes = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(eyes, RoadBody.CutAir, RoadBody.CutAir);
            Ui.Size(eyes, dark.Wide, tall);
            eyes.generateVisualContent += ctx =>
            {
                foreach (var e in new[] { eye, other })
                {
                    var at = new Vector2(e.x * dark.Wide, e.y * tall);
                    float r = tall * .017f;
                    ClimbRack.Glow(ctx, at, r * 4, r * 3, new Color(1, .74f, .36f, .5f));
                    RoadCut.Fill(ctx, new[] { at + new Vector2(-1.5f * r, .3f * r), at + new Vector2(-.6f * r, -.7f * r), at + new Vector2(1.5f * r, -1.0f * r), at + new Vector2(1.1f * r, .6f * r), at + new Vector2(-.2f * r, .9f * r) },
                        Design.Hex(0xffe0a0));
                }
            };
            dark.Box.Add(eyes);
            return (dark, his ? new Cutout(back, key, tall, true) : null, eyes);
        }

        Lantern Make(int i)
        {
            var l = new Lantern { Of = i };
            l.Box = Ui.Rect(front, 0, 0, Lantern.W, Lantern.H, Color.clear);
            l.Box.name = "road-fight-" + (i + 1);
            l.Box.usageHints = UsageHints.DynamicTransform;
            l.Box.style.transformOrigin = new TransformOrigin(Lantern.W * .5f, Lantern.Foot);
            l.Moves = Ui.Rect(l.Box, 0, 0, Lantern.W, Lantern.H, Color.clear);
            l.Moves.pickingMode = PickingMode.Ignore;
            l.Moves.usageHints = UsageHints.DynamicTransform;
            l.Moves.style.transformOrigin = new TransformOrigin(Lantern.W * .5f, Lantern.Foot);
            l.Seen = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(l.Seen, 0, 0);
            Ui.Size(l.Seen, Lantern.W, Lantern.H);
            l.Seen.generateVisualContent += ctx => DrawLantern(ctx, l.On, l.Rise);
            l.Moves.Add(l.Seen);
            l.Number = RoadCut.Word(l.Moves, Lantern.W * .5f, 45.5f, (i + 1).ToString(), i == N - 1 ? 25 : 27, DarkInk, .5f, true);
            void Told(bool on)
            {
                if (on) { ahead = named = i; waits.text = Called(i); }
                else if (ahead == i) ahead = -1;
            }
            // He may go back to those he has won: the first press asks, the gold button over it goes.
            if (i < won) Press(l.Box, () => Pick(l.Of), on => { l.Over = on; Told(on); });
            // A dark one says who waits there.
            else if (i > next) Press(l.Box, () => Sfx.Once("tap", .8f, .1f), on =>
            {
                if (i == Thorn) over5 = on;
                else if (i == Bog) over10 = on;
                else Told(on);
            });
            return l;
        }

        void Pick(int fight)
        {
            Sfx.Play("click");
            if (picked != fight) pop = 0;
            picked = fight;
            stays = Stays;
            // What falls there is his again: that is how he gets stronger.
            pays.text = $"+{RoadKits.Pays(fight)} paper";
        }

        /// <summary>The one who waits beside the sign is pressed: he answers, and the sign jumps. It alone sends them off.</summary>
        void Poke()
        {
            poke = 1;
            Sfx.Once("boss_call", next == Thorn || next == Bog ? 1 : 1.9f, .1f);
        }

        void Press(VisualElement e, Action act, Action<bool> on)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => { on(true); Sfx.Once("tap", 1.2f, .05f); });
            e.RegisterCallback<PointerLeaveEvent>(_ => on(false));
            e.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 0) return;
                ev.StopPropagation();
                act();
            });
        }

        // --- The sign ---

        static Vector2[] Board(float y) => new[]
        {
            new Vector2(4, y), new Vector2(SignW - Tip, y), new Vector2(SignW - 1, y + SignH * .5f), new Vector2(SignW - Tip, y + SignH), new Vector2(4, y + SignH), new Vector2(0, y + SignH - 4), new Vector2(0, y + 4)
        };

        void DrawSign(MeshGenerationContext ctx)
        {
            Color wood = Design.Hex(0x7d4f37), deep = Design.Hex(0x5c3826);
            foreach (float x in new[] { 36f, SignW - Tip - 24 })
            {
                ClimbRack.Glow(ctx, new Vector2(x + 3, SignUp + 1), 19, 5, new Color(.03f, .02f, .09f, .65f));
                RoadCut.Fill(ctx, RoadCut.Box(x - 4.6f, SignH - 4, 9.2f, SignUp - SignH + 5, 1.2f), wood);
                RoadCut.Fill(ctx, RoadCut.Box(x + 1.4f, SignH - 4, 3.2f, SignUp - SignH + 5, 1), deep);
            }
            var b = Board(0);
            RoadCut.Soft(ctx, b, 1.5f, 11, 10, new Color(.03f, .02f, .09f, .6f));
            RoadCut.Fill(ctx, RoadCut.Moved(b, 0, 7), Design.Hex(0xa06c20));
            RoadCut.Fill(ctx, b, Color.Lerp(Design.Hex(0xffe290), Color.white, .45f * over), Color.Lerp(Design.Hex(0xefb646), Design.Hex(0xffd97a), over));
            RoadCut.Rim(ctx, b, new Color(1, .96f, .80f, .8f), 1.6f);
        }

        // --- Every frame ---

        /// <summary>A moment of the scene in which the way goes on has just been passed.</summary>
        bool Past(float at, float dt) => time >= at && time - dt < at;

        const float Leaves = .45f, Lands = 1.05f;

        public void Step(float dt)
        {
            time += dt;
            bool moves = before != won;
            float go = moves ? Smooth(Leaves, Lands, time) : 1;
            float Mix(float a, float b) => Mathf.Lerp(a, b, go);

            // The light runs on, the houses light up behind it.
            stage.Lit = moves ? Mathf.Lerp(from.Lit, to.Lit, Smooth(.5f, 1.25f, time)) : to.Lit;
            stage.Seam = Mix(from.Seam, to.Seam);
            if (moves && Past(Leaves, dt)) { which.text = Says(next, won); For(next); }
            level.style.color = Under ? RoadCut.Under : RoadCut.Brown;
            if (moves && next == won)
            {
                if (Past(Leaves, dt)) Sfx.Once("tap", .8f, .05f);
                if (Past(Lands, dt)) Sfx.Once("tap", .62f, .05f);
            }
            if (moves && Past(.6f, dt)) Sfx.Play("glint");

            // The lanterns. The pressed one's button stays while he is there, and a little longer.
            if (picked >= 0) stays = lanterns[picked].Over || againOver ? Stays : stays - dt;
            pop = Mathf.MoveTowards(pop, picked >= 0 && stays > 0 ? 1 : 0, dt * 8);
            if (picked >= 0 && stays <= 0 && pop <= 0) picked = -1;
            for (int i = 0; i < N; i++)
            {
                var l = lanterns[i];
                // Where the sign stands there is none: it comes when the sign has left, and goes when the sign comes.
                bool here = moves && i == before && next != before ? time > .55f : i == next ? won > next || moves && next != before && time < Lands - .12f : true;
                l.Up = Mathf.MoveTowards(l.Up, here ? 1 : 0, dt <= 0 ? 1 : dt * 6);
                float burn = i < won && !(moves && i >= before && time < .6f) ? 1 : 0;
                l.On = dt <= 0 ? burn : Mathf.MoveTowards(l.On, burn, dt * 3);
                float lift = l.Over || i == picked && stays > 0 ? 1 : 0;
                if (dt > 0)
                {
                    l.Rise = Mathf.MoveTowards(l.Rise, lift, dt * 8);
                    l.Stood = Mathf.MoveTowards(l.Stood, l.Over && picked < 0 ? 1 : 0, dt * 8);
                }
                float x = Mix(from.X[i], to.X[i]), size = Mix(from.Size[i], to.Size[i]), y = Line(x) - 17;
                float up = l.Up <= 0 ? 0 : 1 + .25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(l.Up)) - (1 - l.Up);
                l.Box.style.display = l.Up > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                l.Box.style.translate = new Translate(x - Lantern.W * .5f, y - Lantern.Foot);
                l.Box.style.scale = new Scale(Vector3.one * (size * up));
                l.Moves.style.translate = new Translate(0, -4 * l.Rise);
                l.Moves.style.scale = new Scale(Vector3.one * (1 + .06f * l.Rise));
                float ink = l.On + 2 * Mathf.Round(l.Rise * 6) / 6;
                if (Mathf.Abs(ink - l.Drawn) > .01f)
                {
                    l.Drawn = ink;
                    l.Seen.MarkDirtyRepaint();
                    l.Number.style.color = Color.Lerp(DarkInk, RoadCut.Ink, l.On);
                }
                stage.Lamps[i] = new Vector4(x, y - (Lantern.Foot - 46) * size, l.On * Mathf.Clamp01(l.Up) * (1 + .5f * l.Rise + .04f * Mathf.Sin(time * 2.3f + i * 1.7f)), 52 * size);
                // On the one under the pointer stands who fought there, no higher than the cards of the three; nobody as long as the button of the
                // pressed one is there: it is in their place, and before those of the ones beside it.
                if (l.Stood > 0 && seen[i] == null)
                {
                    seen[i] = new Party(front, RoadKits.Road[i].Face, 92, i == Thorn || i == Bog ? 70 : 58);
                    foreach (var (of, _, _, _) in seen[i].All) of.Box.pickingMode = PickingMode.Ignore;
                }
                seen[i]?.Step(Mathf.Clamp(x, 52, 1228), y + 3 - 60 * size - 4 * l.Rise, l.Stood, time, 0);
            }
            again.style.display = pop > 0 && picked >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (picked >= 0)
            {
                float x = Mix(from.X[picked], to.X[picked]), size = Mix(from.Size[picked], to.Size[picked]);
                // Beside the sign, not over it.
                if (x < to.Sign) x = Mathf.Min(x, to.Sign - 70);
                again.style.translate = new Translate(Mathf.Clamp(x, 74, 1206), Line(x) - 17 - 58 * size - 12 - (AgainH - 36) * .5f);
                again.style.scale = new Scale(Vector3.one * (.7f + .3f * pop + .12f * Mathf.Sin(Mathf.PI * pop)));
                again.style.opacity = pop;
            }
            void Name(Label l, bool on) { if (l != null && dt > 0) l.style.opacity = Mathf.MoveTowards(l.resolvedStyle.opacity, on ? 1 : 0, dt * 7); }
            Name(name5, over5);
            Name(name10, over10);
            Name(waits, ahead >= 0);
            if (named >= 0)
            {
                // Over a dark one; under one he has won, for on that one they stand.
                float x = Mix(from.X[named], to.X[named]);
                Ui.Place(waits, Mathf.Clamp(x, 90, 1180), named < won ? Line(x) + 5 : Line(x) - 17 - 58 * Mix(from.Size[named], to.Size[named]) - 14, .5f, .5f);
            }

            // The sign hops on, not so high that the cards of the three cover it.
            float hop = moves && next != before ? .42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - Leaves) / (Lands - Leaves))) : 0;
            over = dt <= 0 ? 0 : Mathf.MoveTowards(over, signOver ? 1 : 0, dt * 8);
            poke = Mathf.Max(0, poke - dt * 2.4f);
            hop += .3f * Mathf.Sin(Mathf.PI * poke);
            float left = Mix(from.Sign, to.Sign), stand = Line(left + SignW * .45f) + 3;
            sign.style.translate = new Translate(left, stand - SignUp - 46 * hop);
            lifts.style.translate = new Translate(0, -3 * over);
            sign.style.rotate = new Rotate(new Angle(5 * hop));
            if (Mathf.Abs(over - signDrawn) > .01f) { signDrawn = over; board.MarkDirtyRepaint(); }
            stage.Sign = new Vector4(left + SignW * .47f, stand - SignUp + SignH * .5f - 46 * hop, SignW * .42f, SignH * .40f);
            stage.SignGlow = 1 + .14f * Mathf.Sin(time * 2.2f) + .5f * over;

            // Who waits there stands up when the sign has come.
            if (time > Lands) foeUp = Mathf.MoveTowards(foeUp, 1, dt / .32f);
            if (moves && Past(Lands + .02f, dt) && next != before) Sfx.Once("page", 1.2f, .05f);
            float rises = foeUp >= 1 ? 1 : foeUp <= 0 ? 0 : 1 + 2.2f * Mathf.Pow(foeUp - 1, 3) + 1.2f * Mathf.Pow(foeUp - 1, 2);
            float foeX = to.Foe;
            float grow = 1 + .10f * Mathf.Sin(Mathf.PI * poke), nod = (foeOver ? .6f : 0) + poke;
            party?.Step(foeX, Line(foeX) + 9, rises * grow, time, nod);
            float breath = .008f * Mathf.Sin(time * 1.5f);
            float turned = next == won || moves ? Smooth(0, 1, foeUp) : 1;
            if (thornDark != null)
            {
                float x = Mix(from.ThornX, to.ThornX);
                bool his = next == Thorn;
                thornDark.At(x, Line(x) + 4, 1, breath);
                thornDark.Much = his ? 1 - turned : 1;
                thorn?.At(x, Line(x) + 4 - 4 * nod, grow + .05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(turned)) * (moves ? 1 : 0), breath);
                if (thorn != null) thorn.Much = turned;
                Blink(thornEyes, 0);
            }
            if (bogDark != null)
            {
                float x = Mix(from.BogX, to.BogX), size = Mix(from.BogTall, to.BogTall) / 218, far = 1 - Mathf.InverseLerp(118, 218, Mix(from.BogTall, to.BogTall));
                bool his = next == Bog;
                bogDark.At(x, Line(x) + 4 - 20 * far, size, breath);
                bogDark.Much = his ? 1 - turned : 1;
                bog?.At(x, Line(x) + 4 - 4 * nod, grow, breath);
                if (bog != null) bog.Much = turned;
                Blink(bogEyes, 2.4f);
            }
            // His turn has come: one hears him.
            if (moves && called == 0 && time > Lands + .1f && next != before) { called = 1; if (next == Thorn || next == Bog) Sfx.Play("boss_call"); }
        }

        void Blink(VisualElement eyes, float later)
        {
            float t = (time + later) % 5.2f;
            eyes.style.opacity = t < .14f ? 0 : 1;
        }

        /// <summary>The view goes in to (x, y) of the picture.</summary>
        public void Zoom(float zoom, float x, float y)
        {
            style.scale = new Scale(new Vector3(zoom, zoom, 1));
            style.translate = new Translate(640 - zoom * x, 360 - zoom * y);
        }

        /// <summary>The middle of a fight's place on the road.</summary>
        public float At(int fight) => fight == next && won == next ? to.Foe : to.X[fight];
    }
}
