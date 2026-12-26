using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A bar over somebody on the road: the full part, and behind it what he has just lost, running after. Flat, with straight corners (2026-12-25, evening:
    /// round ones with a light along their top belong to a phone).</summary>
    internal sealed class RoadBar
    {
        public static readonly Color Foe = Design.Hex(0xcf4a38);
        public readonly VisualElement Box;
        readonly VisualElement fill, lost;
        readonly float wide, frame;
        Color inked = Color.white;
        public float Trail = 1;
        public RoadBar(VisualElement parent, float wide, float high)
        {
            this.wide = wide;
            // Ink all round, and in it one solid colour.
            frame = high < 7 ? 1.6f : 1.8f;
            // (What it is used for is said before it is on the panel.)
            Box = Ui.Rect(null, 0, 0, wide, high, RoadKit.Ink, 1);
            Box.usageHints = UsageHints.DynamicTransform;
            Box.pickingMode = PickingMode.Ignore;
            parent.Add(Box);
            float inner = high - 2 * frame;
            lost = Ui.Rect(null, frame, frame, wide - 2 * frame, inner, new Color(.94f, .87f, .74f));
            fill = Ui.Rect(null, frame, frame, wide - 2 * frame, inner, inked);
            // Both keep their width and are drawn together towards their left end: a width that changes is laid out and drawn anew every frame.
            foreach (var e in new[] { lost, fill })
            {
                e.usageHints = UsageHints.DynamicTransform;
                e.style.transformOrigin = new TransformOrigin(0, 0);
                Box.Add(e);
            }
            lost.pickingMode = fill.pickingMode = PickingMode.Ignore;
        }

        public void Set(float part, Color c, float dt)
        {
            part = Mathf.Clamp01(part);
            Trail = Trail < part ? part : Mathf.MoveTowards(Trail, part, dt * Mathf.Max(.35f, (Trail - part) * 3));
            fill.style.scale = new Scale(new Vector3(part, 1, 1));
            lost.style.scale = new Scale(new Vector3(Trail, 1, 1));
            // Only another one: UiSmooth has laid this one into its picture, and would draw the box anew every frame.
            if (c == inked) return;
            inked = c;
            fill.style.backgroundColor = c;
        }

        public void At(Vector2 p) => Box.style.translate = new Translate(p.x - wide * .5f, p.y);

        VisualElement shine;
        float shone;
        /// <summary>White over the full part, 0 to 1. (Not its colour: a box whose colour moves is drawn anew every frame.)</summary>
        public float Shine
        {
            set
            {
                if (value == shone) return;
                shone = value;
                if (shine == null)
                {
                    shine = Ui.Rect(Box, frame, frame, wide - 2 * frame, Box.style.height.value.value - 2 * frame, Color.white);
                    shine.pickingMode = PickingMode.Ignore;
                }
                shine.style.opacity = value;
            }
        }

        /// <summary>Seen or not. (Not display None: with that it would be laid out and drawn anew each time it comes back.)</summary>
        public bool On
        {
            set
            {
                if (value == on) return;
                on = value;
                Box.style.opacity = value ? 1 : 0;
            }
        }
        bool on = true;
    }
}
