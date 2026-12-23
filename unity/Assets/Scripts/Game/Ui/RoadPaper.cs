using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>One scrap of golden paper, folded once: what the monsters leave, and the sign that stands beside the word.</summary>
    internal sealed class PaperScrap : VisualElement
    {
        static readonly Color Lit = Design.Hex(0xffeaa8), Gold = Design.Hex(0xf6bd45), Deep = Design.Hex(0xb9741c), Edge = Design.Hex(0x2a1408);

        /// <summary>(x, y) is its middle.</summary>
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
            float s = contentRect.width;
            if (s <= 0) return;
            var p = ctx.painter2D;
            Vector2 At(float x, float y) => new Vector2(x * s, y * s);
            void Sheet(Color c, params Vector2[] pts)
            {
                p.fillColor = c;
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.ClosePath();
                p.Fill();
            }
            Vector2 a = At(.50f, .04f), b = At(.95f, .42f), c = At(.60f, .96f), d = At(.05f, .60f);
            Sheet(Gold, a, b, c, d);
            Sheet(Lit, a, b, d);
            Sheet(Deep, b, c, At(.58f, .55f));
            p.strokeColor = Edge;
            p.lineWidth = Mathf.Max(1.1f, s * .07f);
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.LineTo(d);
            p.ClosePath();
            p.Stroke();
        }
    }

    /// <summary>
    /// The paper that falls (2026-12-23, "Build the loop"): scraps jump out of a fallen monster, bounce on the road, lie there for
    /// a moment and fly to the count at the top left. All of it is his, won or lost.
    /// </summary>
    internal sealed class RoadPaper
    {
        sealed class Scrap
        {
            public PaperScrap E;
            // On the road while it falls and lies, on the screen while it flies.
            public Vector2 At, Speed, From;
            public float Floor, Rest, Fly, Turn, Spin, Bend;
            public int Worth;
            public bool Live, Lies;
        }

        const float Side = 21, HomeX = 40, HomeY = 36;
        readonly VisualElement layer, count;
        readonly PaperScrap sign;
        readonly Label words;
        readonly RoadStage stage;
        readonly List<Scrap> all = new List<Scrap>();
        int shown;
        float pop;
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
            sign = new PaperScrap(count, HomeX, HomeY, 30);
            words = Ui.Text(count, HomeX + 24, HomeY, "", 25, ClimbSkin.Words, false, 0, .5f, stroke: true);
            Fonts.Title(words);
            Say();
        }

        void Say() => words.text = $"{shown} paper";

        /// <summary>`worth` scraps fall out of something at `from` (stage px).</summary>
        public void Drop(Vector2 from, int worth, bool giant)
        {
            if (worth <= 0) return;
            int n = Mathf.Min(worth, giant ? 16 : 6);
            for (int i = 0; i < n; i++)
            {
                Scrap s = null;
                foreach (var o in all) if (!o.Live) { s = o; break; }
                if (s == null)
                {
                    all.Add(s = new Scrap { E = new PaperScrap(layer, 0, 0, Side) });
                    s.E.usageHints = UsageHints.DynamicTransform;
                }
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

        public void Step(float dt)
        {
            foreach (var s in all)
            {
                if (!s.Live) continue;
                Vector2 at;
                float size = 1;
                if (s.Fly <= 0)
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
                    at = Vector2.LerpUnclamped(s.From, new Vector2(HomeX, HomeY), go) + new Vector2(s.Bend, -Mathf.Abs(s.Bend) * .4f) * Mathf.Sin(u * Mathf.PI);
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
            if (pop <= 0) return;
            pop = Mathf.Max(0, pop - dt * 6);
            count.style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(Mathf.PI * pop)));
        }
    }
}
