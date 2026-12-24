using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The top of the picture in a fight: which one it is, and how much of it is done, a line that fills with every monster that
    /// falls. In a giant's fight he stands dark at its end until he comes; then his own bar takes its place (RoadScreen).
    /// </summary>
    internal sealed class RoadWay : VisualElement
    {
        const float Y = 38, Wide = 300, High = 12, From = 640 - Wide * .5f;
        readonly RoadFight fight;
        readonly VisualElement line;
        readonly float[] marks;
        readonly bool giant;
        float at, drawn = -1, all;

        public RoadWay(VisualElement parent, RoadFight fight, int number)
        {
            this.fight = fight;
            name = "road-way";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 100);
            parent.Add(this);
            giant = RoadKits.Foes[fight.Stop.Face].Boss;
            // Where each wave ends, a big one counted for ten small ones; a giant's fight fills up to him.
            var waves = fight.Stop.Waves;
            int n = waves.Length - (giant ? 1 : 0), sum = 0;
            marks = new float[Mathf.Max(0, n - 1)];
            for (int i = 0; i < n; i++)
            {
                foreach (var (kind, many) in waves[i]) sum += many * RoadKits.Foes[kind].Share;
                if (i < n - 1) marks[i] = sum;
            }
            for (int i = 0; i < marks.Length; i++) marks[i] /= sum;
            whole = sum;
            RoadCut.Lamp(this, From - 16, Y, $"Fight {number + 1}", 24, RoadCut.Cream, 1, true);
            line = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(line, 0, 0);
            Ui.Size(line, 1280, 100);
            line.generateVisualContent += Draw;
            Add(line);
            if (giant)
            {
                var kind = RoadKits.Foes[fight.Stop.Face];
                var e = Ui.Image(this, From + Wide + 30, Y + 22, 62, 56, kind.Art, .5f, 1);
                e.style.unityBackgroundImageTintColor = new Color(.32f, .34f, .46f, 1);
            }
            all = 1;
            line.MarkDirtyRepaint();
        }

        readonly int whole;

        void Draw(MeshGenerationContext ctx)
        {
            var box = RoadCut.Box(From, Y - High * .5f, Wide, High, High * .5f);
            RoadCut.Fill(ctx, box, new Color(.05f, .035f, .07f, .86f));
            float w = (Wide - 4) * at;
            if (w > 2) RoadCut.Fill(ctx, RoadCut.Box(From + 2, Y - High * .5f + 2, Mathf.Max(High - 4, w), High - 4, (High - 4) * .5f), RoadCut.Gold);
            RoadCut.Rim(ctx, box, new Color(.96f, .92f, .83f, .5f), 1.1f);
            foreach (float u in marks)
            {
                float x = From + 2 + (Wide - 4) * u;
                RoadCut.Line(ctx, u <= at ? new Color(.36f, .22f, .08f, .8f) : new Color(.96f, .92f, .83f, .55f), 1.6f, new Vector2(x, Y - 3.4f), new Vector2(x, Y + 3.4f));
            }
        }

        /// <summary>`hidden`: something else stands at the top now.</summary>
        public void Step(float dt, bool hidden)
        {
            all = Mathf.MoveTowards(all, hidden ? 0 : 1, dt * 3);
            style.opacity = all;
            float to = Mathf.Clamp01(fight.Felled / (float)whole);
            at = Mathf.MoveTowards(at, to, dt * Mathf.Max(.25f, (to - at) * 6));
            if (Mathf.Abs(at - drawn) * Wide < .3f) return;
            drawn = at;
            line.MarkDirtyRepaint();
        }
    }
}
