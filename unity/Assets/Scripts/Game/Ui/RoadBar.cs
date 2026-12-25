using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A bar over somebody on the road: the full part, and behind it what he has just lost, running after.</summary>
    internal sealed class RoadBar
    {
        public static readonly Color Foe = Design.Hex(0xe8593c);
        public readonly VisualElement Box;
        readonly VisualElement fill, lost;
        readonly float wide, frame;
        public float Trail = 1;
        public RoadBar(VisualElement parent, float wide, float high)
        {
            this.wide = wide;
            // Ink all round, and in it one solid colour with a lighter step along its top.
            frame = high < 7 ? 1.6f : 2;
            Box = Ui.Rect(parent, 0, 0, wide, high, RoadBody.Ink, high * .3f);
            Box.usageHints = UsageHints.DynamicTransform;
            Box.pickingMode = PickingMode.Ignore;
            float inner = high - 2 * frame;
            lost = Ui.Rect(Box, frame, frame, wide - 2 * frame, inner, new Color(1, .93f, .8f), 1);
            fill = Ui.Rect(Box, frame, frame, wide - 2 * frame, inner, Color.white, 1);
            var top = Ui.Rect(fill, 0, 0, 0, Mathf.Max(1, inner * .36f), new Color(1, 1, 1, .38f), 1);
            top.style.width = Length.Percent(100);
            lost.pickingMode = fill.pickingMode = top.pickingMode = PickingMode.Ignore;
        }

        public void Set(float part, Color c, float dt)
        {
            part = Mathf.Clamp01(part);
            Trail = Trail < part ? part : Mathf.MoveTowards(Trail, part, dt * Mathf.Max(.35f, (Trail - part) * 3));
            fill.style.width = (wide - 2 * frame) * part;
            lost.style.width = (wide - 2 * frame) * Trail;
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
                    shine = Ui.Rect(Box, frame, frame, wide - 2 * frame, Box.style.height.value.value - 2 * frame, Color.white, 1);
                    shine.pickingMode = PickingMode.Ignore;
                }
                shine.style.opacity = value;
            }
        }

        public bool On { set => Box.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }
    }
}
