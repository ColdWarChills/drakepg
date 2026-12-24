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
        static readonly Color[] Bright = { Design.Hex(0xf2bf55), Design.Hex(0xffdd8c), Design.Hex(0xfff3cd), Design.Hex(0x4a3216) },
            Faint = { Design.Hex(0x8d8371), Design.Hex(0xa89d88), Design.Hex(0xcfc6b2), Design.Hex(0x2a2230) };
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
            RoadCut.Fill(ctx, sheet, ink[0]);
            RoadCut.Fill(ctx, At(Upper), ink[1]);
            RoadCut.Rim(ctx, sheet, ink[3], Mathf.Max(1, 2.6f * s));
            RoadCut.Fill(ctx, fold, ink[2]);
            RoadCut.Rim(ctx, fold, ink[3], Mathf.Max(.8f, 1.8f * s));
        }
    }

    /// <summary>
    /// The paper that falls (2026-12-23, "Build the loop"): scraps jump out of a fallen monster, bounce on the road, lie there for
    /// a moment and fly to the count at the top left. All of it is his, won or lost. In the city what they brought flies to the
    /// count (Bring), and from it to the mask he gives it to (Pay).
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
        static readonly Vector2 Home = new Vector2(HomeX, HomeY);
        readonly VisualElement layer, count;
        readonly Label words;
        readonly RoadStage stage;
        readonly List<Scrap> all = new List<Scrap>();
        int shown;
        float pop, on = 1, sore;
        bool off;
        /// <summary>The fight is over: nothing lies about any longer.</summary>
        public bool Hurry;

        /// <summary>`have`: how much he has already.</summary>
        public RoadPaper(VisualElement root, RoadStage stage, int have)
        {
            this.stage = stage;
            shown = have;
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

        void Say() => words.text = $"{shown} paper";

        /// <summary>What the count says now: he comes back from a fight and sees it go up.</summary>
        public void Say(int now)
        {
            if (now == shown) return;
            shown = now;
            Say();
        }

        /// <summary>How much the count says now: some may still be on its way to it.</summary>
        public int Shown => shown;

        /// <summary>There is not enough of it: the count turns red for a moment.</summary>
        public void Short() { sore = 1; pop = 1; }

        /// <summary>What they brought from the fight: it flies from there to the count, the first scraps after `wait` seconds.</summary>
        public void Bring(int worth, Vector2 from, float wait)
        {
            if (worth <= 0) return;
            int n = Mathf.Min(worth, 18);
            for (int i = 0; i < n; i++)
            {
                var s = Take();
                s.Live = s.Brought = true;
                s.Worth = worth / n + (i < worth % n ? 1 : 0);
                s.Rest = wait + .04f * i;
                s.From = from + new Vector2(Random.Range(-46f, 46f), Random.Range(-20f, 20f));
                s.Bend = Random.Range(-120f, -20f);
                s.Turn = Random.Range(0, 360f);
                s.Fly = 0;
                s.E.style.display = DisplayStyle.None;
            }
        }

        /// <summary>What is still on its way to the count is there at once: he spends it already.</summary>
        public void Settle()
        {
            foreach (var s in all)
            {
                if (!s.Live || !s.Brought) continue;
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
            foreach (var s in all)
            {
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
                    at = Vector2.LerpUnclamped(s.From, Home, go) + new Vector2(s.Bend, -Mathf.Abs(s.Bend) * .4f) * Mathf.Sin(u * Mathf.PI);
                    size = 1 + .35f * Mathf.Sin(u * Mathf.PI);
                    s.Turn += 520 * dt;
                    if (u >= 1)
                    {
                        s.Live = false;
                        s.E.style.display = DisplayStyle.None;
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
