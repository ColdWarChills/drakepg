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
        readonly float wide;
        public float Trail = 1;
        public RoadBar(VisualElement parent, float wide, float high)
        {
            this.wide = wide;
            Box = Ui.Rect(parent, 0, 0, wide, high, new Color(.05f, .035f, .07f, .82f), 2);
            Box.usageHints = UsageHints.DynamicTransform;
            Box.pickingMode = PickingMode.Ignore;
            lost = Ui.Rect(Box, 1.5f, 1.5f, wide - 3, high - 3, new Color(1, .93f, .8f, .9f), 1);
            fill = Ui.Rect(Box, 1.5f, 1.5f, wide - 3, high - 3, Color.white, 1);
            lost.pickingMode = fill.pickingMode = PickingMode.Ignore;
        }

        public void Set(float part, Color c, float dt)
        {
            part = Mathf.Clamp01(part);
            Trail = Trail < part ? part : Mathf.MoveTowards(Trail, part, dt * Mathf.Max(.35f, (Trail - part) * 3));
            fill.style.width = (wide - 3) * part;
            lost.style.width = (wide - 3) * Trail;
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
                    shine = Ui.Rect(Box, 1.5f, 1.5f, wide - 3, Box.style.height.value.value - 3, Color.white, 1);
                    shine.pickingMode = PickingMode.Ignore;
                }
                shine.style.opacity = value;
            }
        }

        public bool On { set => Box.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }
    }
}
