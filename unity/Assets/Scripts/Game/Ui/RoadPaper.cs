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
        // Its outline, its side in the shade, the fold and what is written on it, 44 px high, from its middle.
        static readonly float[] Sheet = { -17, -20, 7, -20, 17, -10, 17, 17, 12, 13, 7, 19, 1, 14, -5, 20, -11, 15, -17, 18 },
            Side = { -17, -20, -10, -20, -10, 15.8f, -11, 15, -17, 18 }, Fold = { 7, -20, 17, -10, 7, -10 };
        static readonly float[][] Lines = { new float[] { -5, -5, 11, -5, 11, -2, -5, -2 }, new float[] { -5, 1.5f, 11, 1.5f, 11, 4.5f, -5, 4.5f } };
        // The sheet, its shade, the fold, the lines, and the ink round it.
        static readonly Color[] Bright = { Design.Hex(0xe9d18d), Design.Hex(0xc99a52), Design.Hex(0xf6ecd0), Design.Hex(0xa1763f), Design.Hex(0x120f17) },
            Faint = { Design.Hex(0xb5ab98), Design.Hex(0x8d8371), Design.Hex(0xcfc6b2), Design.Hex(0x7d725f), Design.Hex(0x120f17) };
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
            RoadCut.Rim(ctx, sheet, ink[4], Mathf.Max(3, 7.5f * s));
            RoadCut.Fill(ctx, sheet, ink[0]);
            RoadCut.Fill(ctx, At(Side), ink[1]);
            // Too small to be read as writing under this size.
            if (s > .42f) foreach (var line in Lines) RoadCut.Fill(ctx, At(line), ink[3]);
            var fold = At(Fold);
            RoadCut.Rim(ctx, fold, ink[4], Mathf.Max(1, 2.4f * s));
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

        const float Side = 22;
        /// <summary>The sign beside the number: what flies to the count flies there.</summary>
        public readonly Vector2 Home;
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

        /// <summary>`have`: how much he has already, on the strip along the top beside the menu's word (RoadDock); under 0: only what comes now is counted, at the upper
        /// left of the picture itself.</summary>
        public RoadPaper(VisualElement root, RoadStage stage, int have)
        {
            this.stage = stage;
            brings = have < 0;
            shown = Mathf.Max(0, have);
            layer = Ui.Rect(root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            Home = brings ? new Vector2(38, 26) : new Vector2(1121, 22);
            count = RoadCut.Part(root, Home.x - 18, Home.y - 18, 110, 36);
            count.usageHints = UsageHints.DynamicTransform;
            count.style.transformOrigin = new TransformOrigin(18, 18);
            float sign = brings ? 27 : 23;
            RoadKit.Icon(count, "paper", 18 - sign * .5f, 18 - sign * .5f, sign);
            words = RoadKit.Say(count, brings ? 39 : 36, brings ? 3.6f : 5.4f, "", brings ? 23 : 20, RoadKit.Text, true);
            if (brings) RoadKit.Hard(words);
            Say();
        }

        void Say()
        {
            words.text = (brings ? "+" : "") + Mathf.Max(0, shown);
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
                Hide(s);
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
            Hide(s);
        }

        /// <summary>What is still on its way to the count is there at once: he spends it already.</summary>
        public void Settle()
        {
            foreach (var s in all)
            {
                if (!s.Live || !s.Brought || s.Worth == 0) continue;
                s.Live = false;
                Hide(s);
                shown += s.Worth;
            }
            Say();
        }

        /// <summary>It goes with the strip it lies on (RoadDock.Gone), 0 to 1.</summary>
        public float Gone { set => count.style.translate = new Translate(0, -90 * value); }

        /// <summary>The board after a fight says it itself: the count and what is still on its way make room for it.</summary>
        public void Away() => off = true;

        Scrap Take()
        {
            foreach (var o in all) if (!o.Live) { o.Landed = null; o.Goal = null; o.Brought = false; return o; }
            return Make();
        }

        Scrap Make()
        {
            var s = new Scrap { E = new PaperScrap(layer, 0, 0, Side) };
            s.E.usageHints = UsageHints.DynamicTransform;
            all.Add(s);
            return s;
        }

        /// <summary>Not seen and out of the picture; Step puts it where it belongs before it is seen again. Not display None: with that it would be laid out and
        /// drawn anew each time it comes back.</summary>
        static void Hide(Scrap s)
        {
            s.E.style.opacity = 0;
            s.E.style.translate = new Translate(-2000, -2000);
        }

        /// <summary>So many scraps are there before the fight begins, called behind the black: each is drawn there once, unseen, and none of them counts.</summary>
        public void Ahead(int n) { while (all.Count < n) Hide(Make()); }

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
                Hide(s);
            }
        }

        /// <summary>`worth` scraps fall out of something at `from` (stage px), down on the road; `floor`: there, not on the road's line (attacked from all sides).</summary>
        public void Drop(Vector2 from, int worth, bool giant, float? floor = null)
        {
            if (worth <= 0) return;
            // Two of each, off to the count at once: more of them lay over the next ones who came.
            int n = Mathf.Min(worth, giant ? 12 : 2);
            for (int i = 0; i < n; i++)
            {
                var s = Take();
                s.Worth = worth / n + (i < worth % n ? 1 : 0);
                s.To = Home;
                s.At = from + new Vector2(Random.Range(-16f, 16f), Random.Range(-20f, 20f)) * (giant ? 4 : 1);
                s.Speed = new Vector2(Random.Range(-170f, 210f), -Random.Range(360f, 640f)) * (giant ? 1.25f : 1);
                s.Floor = (floor.HasValue ? floor.Value + Random.Range(-14f, 30f) : RoadStage.Y(Random.Range(-1f, 1.5f))) - 6;
                s.Rest = (giant ? .30f : .08f) + .05f * i + Random.Range(0, .10f);
                s.Turn = Random.Range(0, 360f);
                s.Spin = Random.Range(-620f, 620f);
                s.Bend = Random.Range(-90f, 60f);
                s.Fly = 0;
                s.Live = true;
                s.Lies = false;
                s.E.style.opacity = 1;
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
                s.E.style.opacity = 1;
                shown -= s.Worth;
                Say();
                Sfx.Once("coin", Random.Range(.86f, 1f), .05f);
            }
            s.Fly += dt / .46f;
            float u = Mathf.Clamp01(s.Fly), go = u * u * (2.2f - 1.2f * u);
            // First down from the count, then over to him.
            Vector2 to = s.Goal() + s.To, over = new Vector2(Mathf.Lerp(s.From.x, to.x, .36f), Mathf.Lerp(s.From.y, to.y, .5f) + 60 + s.Bend);
            at = Vector2.LerpUnclamped(Vector2.LerpUnclamped(s.From, over, go), Vector2.LerpUnclamped(over, to, go), go);
            s.Turn += 560 * dt;
            if (u < 1) return true;
            s.Live = false;
            Hide(s);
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
                    s.E.style.opacity = 1;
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
                        Hide(s);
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
            if (off && on > 0) { on = Mathf.Max(0, on - dt * 4); count.style.opacity = layer.style.opacity = on; }
            if (sore > 0) { sore = Mathf.Max(0, sore - dt * 2.2f); words.style.color = Color.Lerp(RoadKit.Text, RoadKit.Red, Mathf.Clamp01(sore * 2)); }
            if (pop <= 0) return;
            pop = Mathf.Max(0, pop - dt * 6);
            count.style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(Mathf.PI * pop)));
        }
    }
}
