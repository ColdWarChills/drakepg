using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The road along the top of the picture: the three heads where they stand and the giant who comes next. Solid as far as they
    /// have been, dots where they have not. While they rest it also says how near the best try came, who has already fallen and who
    /// comes after. In a fight only the way to the giant stays, in the middle of the picture: the heads go along it, and a notch
    /// for every group turns gold behind them.
    /// </summary>
    internal sealed class RoadWay : VisualElement
    {
        const float Y = 54, Giant = 640, Beyond = 915, Room = 35, High = 60;
        readonly float start, end;
        readonly double from, to;
        readonly float[] notches;
        readonly VisualElement line, notch, heads, plan, front;
        readonly float aside;
        float at, been, open, all = 1, drawn = -1;

        /// <summary>`resting`: they stand, all of it is shown.</summary>
        public RoadWay(VisualElement parent, RoadFight fight, RoadGains gains, int stretch, bool resting)
        {
            name = "road-way";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 180);
            parent.Add(this);
            open = resting ? 1 : 0;
            start = stretch > 0 ? 427 : 313;
            end = Giant - Room;
            aside = 640 - (start - 30 + Giant + 33) * .5f;
            from = RoadFight.Start;
            to = fight.End - 200;
            // The first group stands where they set out: no notch for it, it would lie under their heads.
            var far = new System.Collections.Generic.List<float>();
            for (int i = 0; i + 1 < fight.Groups.Length; i++) { float u = Along(fight.Groups[i].At - 200); if (u * (end - start) > 36) far.Add(u); }
            notches = far.ToArray();
            been = gains.Far >= 1 || gains.Giants > stretch ? 1 : Along(from + gains.Far * (fight.End - from));

            plan = Layer(this, null);
            line = Layer(this, Draw);
            notch = Layer(this, Notches);
            heads = Layer(this, null);
            heads.usageHints = UsageHints.DynamicTransform;
            // As they walk: the last one of the team stands furthest left.
            for (int i = fight.Heroes.Count - 1; i >= 0; i--) new ClimbMask(heads, 24 - 27 * i, Y - 4.5f, 27, fight.Heroes[i].Kind);
            int kind = fight.Boss.Kind;
            var next = Picture(this, RoadKits.Foes[kind].Art, Giant, High);
            // He is down already and only fought again.
            if (gains.Giants > stretch) next.style.unityBackgroundImageTintColor = Down;
            front = Layer(this, null);
            Plan(gains, stretch, kind);
            Step(0, (float)from, resting, false);
        }

        float Along(double x) => Mathf.Clamp01((float)((x - from) / (to - from)));

        static VisualElement Layer(VisualElement parent, Action<MeshGenerationContext> draw)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, 0, 0);
            Ui.Size(e, 1280, 180);
            if (draw != null) e.generateVisualContent += draw;
            parent.Add(e);
            return e;
        }

        /// <summary>A giant standing on the line, `high` px.</summary>
        static VisualElement Picture(VisualElement parent, string art, float x, float high) =>
            Ui.Image(parent, x, Y + 9, high * 1.1f, high, art, .5f, 1);

        // --- What only the resting picture says ---

        void Plan(RoadGains gains, int stretch, int kind)
        {
            RoadCut.Lamp(plan, Giant, Y + 24, RoadScreen.Who[kind], 20, RoadCut.Cream, .5f, true);
            if (gains.Giants > stretch) Tick(front, Giant);
            else if (gains.Far > 0 && gains.Far < 1) Flag();
            else if (gains.Far >= 1)
            {
                float left = Mathf.Clamp01(2 - (float)gains.Far);
                const float wide = 114, high = 10, y = Y + 38;
                Layer(plan, ctx =>
                {
                    var box = RoadCut.Box(Giant - wide * .5f, y, wide, high, 2);
                    RoadCut.Fill(ctx, box, new Color(.05f, .035f, .07f, .95f));
                    RoadCut.Fill(ctx, RoadCut.Box(Giant - wide * .5f + 1.5f, y + 1.5f, Mathf.Max(3, (wide - 3) * left), high - 3, 1), RoadCut.Red);
                    RoadCut.Rim(ctx, box, new Color(.96f, .92f, .83f, .55f), 1);
                });
                RoadCut.Lamp(plan, Giant, y + 23, $"Best try: {RoadScreen.Percent(2 - gains.Far)}% left", 17, RoadCut.Cream, .5f);
            }
            if (stretch > 0)
            {
                // The one who is down stands behind them.
                Picture(plan, RoadKits.Foes[Boss(stretch - 1)].Art, start - 84, 50).style.unityBackgroundImageTintColor = Down;
                Tick(plan, start - 84);
            }
            bool last = stretch + 1 >= RoadKits.Stretches.Length;
            Layer(plan, ctx => Dots(ctx, Giant + Room, Beyond - (last ? 78 : 38), .55f));
            if (last) { RoadCut.Lamp(plan, Beyond - 64, Y, "More to come", 17, RoadCut.Cream); return; }
            string next = RoadKits.Foes[Boss(stretch + 1)].Art;
            var cut = RoadBody.Shape(next, 132);
            if (cut == null) { Picture(plan, next, Beyond, 56).style.unityBackgroundImageTintColor = new Color(.10f, .12f, .19f, 1); return; }
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            float k = 60f / cut.height;
            Ui.Place(e, Beyond, Y + 15, .5f, 1);
            Ui.Size(e, cut.width * k, cut.height * k);
            e.style.backgroundImage = new StyleBackground(cut);
            plan.Add(e);
        }

        static int Boss(int stretch) { var g = RoadKits.Stretches[stretch]; return g[g.Length - 1].Who[0].Item1; }
        static readonly Color Down = new Color(.45f, .47f, .55f, 1);

        /// <summary>They have not come to the giant yet: a small flag stands where the best try ended.</summary>
        void Flag()
        {
            float x = Mathf.Lerp(start, end, been);
            // Hardly set out: it would stand behind their heads.
            if (x < start + 50) return;
            Layer(plan, ctx =>
            {
                Color dark = new Color(.05f, .035f, .07f, .8f);
                Vector2 foot = new Vector2(x, Y), top = new Vector2(x, Y - 26);
                RoadCut.Line(ctx, dark, 5.4f, foot, top);
                var cloth = new[] { top, new Vector2(x + 16, Y - 20.5f), new Vector2(x, Y - 14) };
                RoadCut.Rim(ctx, cloth, dark, 3.4f);
                RoadCut.Line(ctx, RoadCut.Cream, 2, foot, top);
                RoadCut.Fill(ctx, cloth, RoadCut.Gold);
            });
            // Its words stand on the side where there is room.
            bool left = been > .45f;
            RoadCut.Lamp(plan, x + (left ? -8 : 22), Y - 20, "Best try", 17, RoadCut.Cream, left ? 1 : 0);
        }

        /// <summary>He has been beaten.</summary>
        static void Tick(VisualElement on, float x) => Layer(on, ctx =>
        {
            var way = new[] { new Vector2(x - 13, Y - 19), new Vector2(x - 2, Y - 7), new Vector2(x + 18, Y - 27) };
            RoadCut.Line(ctx, new Color(.05f, .035f, .07f, .9f), 8.5f, way);
            RoadCut.Line(ctx, RoadCut.Gold, 4.7f, way);
        });

        // --- The line ---

        static void Dots(MeshGenerationContext ctx, float a, float b, float alpha)
        {
            var p = ctx.painter2D;
            p.fillColor = new Color(RoadCut.Cream.r, RoadCut.Cream.g, RoadCut.Cream.b, alpha);
            for (float x = a; x <= b; x += 8.7f)
            {
                p.BeginPath();
                p.Arc(new Vector2(x, Y), 1.5f, 0, 360);
                p.Fill();
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            Color dark = new Color(.05f, .035f, .07f, .8f);
            float X(float u) => Mathf.Lerp(start, end, u);
            float solid = Mathf.Max(been, at);
            RoadCut.Line(ctx, dark, 7.5f, new Vector2(start, Y), new Vector2(end, Y));
            if (solid < 1) Dots(ctx, X(solid) + 8, end - 2, .7f);
            if (solid > 0) RoadCut.Line(ctx, RoadCut.Cream, 2.7f, new Vector2(start, Y), new Vector2(X(solid), Y));
        }

        void Notches(MeshGenerationContext ctx)
        {
            foreach (float u in notches)
            {
                var c = new Vector2(Mathf.Lerp(start, end, u), Y);
                RoadCut.Fill(ctx, RoadCut.Circle(c, 6.2f, 24), new Color(.05f, .035f, .07f, .8f));
                RoadCut.Fill(ctx, RoadCut.Circle(c, 4.2f, 24), at > 0 && u <= at ? RoadCut.Gold : RoadCut.Cream);
            }
        }

        /// <summary>`lead`: where the one in front is on the road. `hidden`: something else stands at the top now.</summary>
        public void Step(float dt, float lead, bool resting, bool hidden)
        {
            // Nothing of it is to be seen (the game's name hangs there): when it comes it is at once what it is to be.
            open = all <= 0 ? (resting ? 1 : 0) : Mathf.MoveTowards(open, resting ? 1 : 0, dt * 2.2f);
            all = Mathf.MoveTowards(all, hidden ? 0 : 1, dt * 2.5f);
            if (dt == 0 && hidden) all = 0;
            style.opacity = all;
            float rest = MaskClimbScreen.Smooth(0, 1, open);
            plan.style.opacity = front.style.opacity = open;
            notch.style.opacity = 1 - open;
            style.translate = new Translate(aside * (1 - rest), 0);
            at = resting ? 0 : Mathf.Max(at, Along(lead));
            if (Mathf.Abs(at - drawn) * (end - start) < .3f) return;
            drawn = at;
            heads.style.translate = new Translate(start + (end - start - 34) * at, 0);
            line.MarkDirtyRepaint();
            notch.MarkDirtyRepaint();
        }
    }
}
