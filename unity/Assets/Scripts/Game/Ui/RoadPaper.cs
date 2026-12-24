using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>The road's paper: a small torn sheet with a folded corner. What the monsters leave, and the sign beside every word that counts it.</summary>
    internal sealed class PaperScrap : VisualElement
    {
        // Its outline, the lit upper part and the fold, 44 px high, from its middle.
        static readonly float[] Sheet = { -17, -21, 7, -21, 18, -10, 18, 18, 12, 21, 6, 17, 0, 22, -6, 18, -12, 22, -17, 18 },
            Upper = { -17, -21, 7, -21, 7, -10, 18, -10, 18, -4, -17, 6 }, Fold = { 7, -21, 18, -10, 7, -10 };
        // Lower and lit part, the fold, its pale border as round everybody who counts, and its shade.
        static readonly Color[] Bright = { Design.Hex(0xf0b84a), Design.Hex(0xffd67c), Design.Hex(0xc98f2e), Design.Hex(0xfff4d6) },
            Faint = { Design.Hex(0x8d8371), Design.Hex(0xa89d88), Design.Hex(0x756b5c), Design.Hex(0xcfc6b2) };
        static readonly Color Shade = new Color(.055f, .035f, .13f, .5f);
        const float Turned = -9 * Mathf.Deg2Rad;
        bool dim;

        /// <summary>There is not enough of it.</summary>
        public bool Dim { set { if (dim != value) { dim = value; MarkDirtyRepaint(); } } }

        /// <summary>(x, y) is its middle, `side` how high it is.</summary>
        public PaperScrap(VisualElement parent, float x, float y, float side)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x - side * .5f, y - side * .5f);
            Ui.Size(this, side, side);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = contentRect.width / 44, c = Mathf.Cos(Turned), n = Mathf.Sin(Turned);
            if (s <= 0) return;
            var ink = dim ? Faint : Bright;
            Vector2[] At(float[] xy)
            {
                var pts = new Vector2[xy.Length / 2];
                for (int i = 0; i < pts.Length; i++) { float x = xy[2 * i], y = xy[2 * i + 1]; pts[i] = new Vector2(22 + x * c - y * n, 22 + x * n + y * c) * s; }
                return pts;
            }
            var sheet = At(Sheet);
            var fold = At(Fold);
            float rim = Mathf.Max(1.2f, 3 * s);
            var under = RoadCut.Moved(sheet, -2.4f * s, 3.6f * s);
            RoadCut.Fill(ctx, under, Shade);
            RoadCut.Rim(ctx, under, Shade, rim);
            RoadCut.Rim(ctx, sheet, ink[3], rim);
            RoadCut.Fill(ctx, sheet, ink[0]);
            RoadCut.Fill(ctx, At(Upper), ink[1]);
            RoadCut.Fill(ctx, fold, ink[2]);
        }
    }

    /// <summary>
    /// The paper that falls (2026-12-23, "Build the loop"): scraps jump out of a fallen monster, bounce on the road, lie there for
    /// a moment and fly to the count at the top left. All of it is his, won or lost. In the town what they brought flies to the
    /// count (Bring) and up into the tree (Send), and from the count to the mask he gives it to (Pay).
    /// </summary>
    internal sealed class RoadPaper
    {
        sealed class Scrap
        {
            public PaperScrap E;
            // On the road while it falls and lies, on the screen while it flies.
            public Vector2 At, Speed, From, To;
            public float Floor, Rest, Fly, Turn, Spin, Bend;
            public int Worth;
            /// <summary>It goes from the count to somebody (Goal, on the screen, wherever he is by then).</summary>
            public Func<Vector2> Goal;
            public bool Live, Lies, Brought;
            public Action Landed;
        }

        const float Side = 22, HomeX = 42.5f, HomeY = 36;
        public static readonly Vector2 Home = new Vector2(HomeX, HomeY);
        readonly VisualElement layer, count;
        readonly Label words;
        readonly RoadStage stage;
        readonly List<Scrap> all = new List<Scrap>();
        int shown;
        float pop, on = 1, sore;
        bool off;
        /// <summary>The fight is over: nothing lies about any longer.</summary>
        public bool Hurry;

        /// <summary>It counts what this fight brings, "+84 paper", and is there as soon as the first scrap is: in the town that flies to what he has.</summary>
        readonly bool brings;

        /// <summary>`have`: how much he has already; under 0: only what comes now is counted.</summary>
        public RoadPaper(VisualElement root, RoadStage stage, int have)
        {
            this.stage = stage;
            brings = have < 0;
            shown = Mathf.Max(0, have);
            layer = Ui.Rect(root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            count = Ui.Rect(root, 0, 0, 220, 72, Color.clear);
            count.pickingMode = PickingMode.Ignore;
            count.usageHints = UsageHints.DynamicTransform;
            count.style.transformOrigin = new TransformOrigin(HomeX, HomeY);
            new PaperScrap(count, HomeX, HomeY, 36);
            words = RoadCut.Lamp(count, HomeX + 27, HomeY, "", 30, RoadCut.Cream, 0, true);
            Say();
        }

        void Say()
        {
            words.text = (brings ? "+" : "") + $"{Mathf.Max(0, shown)} paper";
            if (brings) On = shown > 0;
        }

        /// <summary>There is not enough of it: the count turns red for a moment.</summary>
        public void Short() { sore = 1; pop = 1; }

        /// <summary>What they brought from the fight: it flies from there to the count, the first scraps after `wait` seconds; at most so many of them.</summary>
        public void Bring(int worth, Vector2 from, float wait, int most = 18)
        {
            if (worth <= 0) return;
            int n = Mathf.Min(worth, most);
            for (int i = 0; i < n; i++)
            {
                var s = Take();
                s.Live = s.Brought = true;
                s.Worth = worth / n + (i < worth % n ? 1 : 0);
                s.Rest = wait + .04f * i;
                s.From = from + new Vector2(Random.Range(-46f, 46f), Random.Range(-20f, 20f));
                s.To = Home;
                s.Bend = Random.Range(-120f, -20f);
                s.Turn = Random.Range(0, 360f);
                s.Fly = 0;
                s.E.style.display = DisplayStyle.None;
            }
        }

        /// <summary>One scrap flies from here to there in `wait` seconds, and nobody counts it: the tree takes it. `landed`: it is there.</summary>
        public void Send(Vector2 from, Vector2 to, float wait, Action landed)
        {
            var s = Take();
            s.Live = s.Brought = true;
            s.Worth = 0;
            s.Rest = wait;
            s.From = from;
            s.To = to;
            s.Bend = Random.Range(-90f, 90f);
            s.Turn = Random.Range(0, 360f);
            s.Fly = 0;
            s.Landed = landed;
            s.E.style.display = DisplayStyle.None;
        }

        /// <summary>What is still on its way to the count is there at once: he spends it already.</summary>
        public void Settle()
        {
            foreach (var s in all)
            {
                if (!s.Live || !s.Brought || s.Worth == 0) continue;
                s.Live = false;
                s.E.style.display = DisplayStyle.None;
                shown += s.Worth;
            }
            Say();
        }

        /// <summary>The last words say it themselves: the count makes room for them.</summary>
        public void Away() => off = true;

        Scrap Take()
        {
            foreach (var o in all) if (!o.Live) { o.Landed = null; o.Goal = null; o.Brought = false; return o; }
            var s = new Scrap { E = new PaperScrap(layer, 0, 0, Side) };
            s.E.usageHints = UsageHints.DynamicTransform;
            all.Add(s);
            return s;
        }

        /// <summary>`price` of it goes to a hero (`to`: where he is on the screen, asked as it flies); `landed`: all of it is there.</summary>
        public void Pay(int price, Func<Vector2> to, Action landed)
        {
            int n = Mathf.Clamp(price / 4, 1, 12), left = n;
            for (int i = 0; i < n; i++)
            {
                var s = Take();
                s.Live = true;
                s.Goal = to;
                s.Worth = price / n + (i < price % n ? 1 : 0);
                s.Rest = .018f * i;
                // Out of the count's lower edge, never over it.
                s.From = Home + new Vector2(Random.Range(-8f, 8f), 28);
                s.To = new Vector2(Random.Range(-22f, 22f), Random.Range(-46f, 40f));
                s.Bend = Random.Range(0, 46f);
                s.Turn = Random.Range(0, 360f);
                s.Fly = 0;
                s.Landed = () => { if (--left == 0) landed?.Invoke(); };
                s.E.style.display = DisplayStyle.None;
            }
        }

        /// <summary>`worth` scraps fall out of something at `from` (stage px).</summary>
        public void Drop(Vector2 from, int worth, bool giant)
        {
            if (worth <= 0) return;
            int n = Mathf.Min(worth, giant ? 16 : 6);
            for (int i = 0; i < n; i++)
            {
                var s = Take();
                s.Worth = worth / n + (i < worth % n ? 1 : 0);
                s.To = Home;
                s.At = from + new Vector2(Random.Range(-16f, 16f), Random.Range(-20f, 20f)) * (giant ? 4 : 1);
                s.Speed = new Vector2(Random.Range(-170f, 210f), -Random.Range(360f, 640f)) * (giant ? 1.25f : 1);
                s.Floor = RoadStage.Y(Random.Range(-1f, 1.5f)) - 6;
                s.Rest = .32f + .05f * i + Random.Range(0, .12f);
                s.Turn = Random.Range(0, 360f);
                s.Spin = Random.Range(-620f, 620f);
                s.Bend = Random.Range(-90f, 60f);
                s.Fly = 0;
                s.Live = true;
                s.Lies = false;
                s.E.style.display = DisplayStyle.Flex;
            }
        }

        /// <summary>Over what was opened since: how much he has stays to be read.</summary>
        public void Front()
        {
            layer.BringToFront();
            count.BringToFront();
        }

        public bool On { set => count.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>One frame of a scrap on its way to a hero; false once it is there.</summary>
        bool Paying(Scrap s, float dt, out Vector2 at)
        {
            at = s.From;
            if (s.Fly <= 0)
            {
                if ((s.Rest -= dt) > 0) return true;
                s.Fly = .001f;
                s.E.style.display = DisplayStyle.Flex;
                shown -= s.Worth;
                Say();
                Sfx.Once("coin", Random.Range(.86f, 1f), .05f);
            }
            s.Fly += dt / .46f;
            float u = Mathf.Clamp01(s.Fly), go = u * u * (2.2f - 1.2f * u);
            // Along under the line at the top, and down on him.
            Vector2 to = s.Goal() + s.To, over = new Vector2(Mathf.Lerp(s.From.x, to.x, .64f), 122 + s.Bend);
            at = Vector2.LerpUnclamped(Vector2.LerpUnclamped(s.From, over, go), Vector2.LerpUnclamped(over, to, go), go);
            s.Turn += 560 * dt;
            if (u < 1) return true;
            s.Live = false;
            s.E.style.display = DisplayStyle.None;
            s.Landed?.Invoke();
            return false;
        }

        public void Step(float dt)
        {
            // Whoever is told that it landed may send another one.
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                if (!s.Live) continue;
                Vector2 at;
                float size = 1;
                if (s.Goal != null) { if (!Paying(s, dt, out at)) continue; }
                else if (s.Brought && s.Fly <= 0)
                {
                    if ((s.Rest -= dt) > 0) continue;
                    s.Fly = .001f;
                    s.E.style.display = DisplayStyle.Flex;
                    at = s.From;
                }
                else if (s.Fly <= 0)
                {
                    if (!s.Lies)
                    {
                        s.Speed.y += 1900 * dt;
                        s.At += s.Speed * dt;
                        s.Turn += s.Spin * dt;
                        if (s.At.y >= s.Floor && s.Speed.y > 0)
                        {
                            s.At.y = s.Floor;
                            if (s.Speed.y < 190) { s.Lies = true; s.Spin = 0; }
                            else { s.Speed = new Vector2(s.Speed.x * .5f, -s.Speed.y * .36f); s.Spin *= -.5f; }
                        }
                    }
                    else s.Rest -= dt;
                    at = stage.Hud(s.At.x, s.At.y);
                    if (s.Rest <= 0 || Hurry && s.Lies) { s.Fly = .001f; s.From = at; }
                }
                else
                {
                    s.Fly += dt / .46f;
                    float u = Mathf.Clamp01(s.Fly), go = u * u * (2.2f - 1.2f * u);
                    at = Vector2.LerpUnclamped(s.From, s.To, go) + new Vector2(s.Bend, -Mathf.Abs(s.Bend) * .4f) * Mathf.Sin(u * Mathf.PI);
                    size = 1 + .35f * Mathf.Sin(u * Mathf.PI);
                    s.Turn += 520 * dt;
                    if (u >= 1)
                    {
                        s.Live = false;
                        s.E.style.display = DisplayStyle.None;
                        if (s.Worth == 0) { s.Landed?.Invoke(); continue; }
                        shown += s.Worth;
                        pop = 1;
                        Say();
                        Sfx.Once("coin", Random.Range(1.02f, 1.22f), .05f);
                        continue;
                    }
                }
                s.E.style.translate = new Translate(at.x, at.y);
                s.E.style.rotate = new Rotate(new Angle(s.Turn));
                s.E.style.scale = new Scale(Vector3.one * size);
            }
            if (off && on > 0) { on = Mathf.Max(0, on - dt * 4); count.style.opacity = on; }
            if (sore > 0) { sore = Mathf.Max(0, sore - dt * 2.2f); words.style.color = Color.Lerp(RoadCut.Cream, RoadCut.Red, Mathf.Clamp01(sore * 2)); }
            if (pop <= 0) return;
            pop = Mathf.Max(0, pop - dt * 6);
            count.style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(Mathf.PI * pop)));
        }
    }
}
