using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A monster cut out of paper, in the town: it stands on its feet at a place; what lies under it is its shade.</summary>
    internal sealed class RoadTownFoe
    {
        public readonly VisualElement Box;
        public readonly float Wide, Tall;
        const float Air = RoadBody.CutAir;

        public RoadTownFoe(VisualElement parent, string key, float tall, bool turned)
        {
            Tall = tall;
            // The small ones are painted with their pale border.
            var tex = RoadBody.Cut(key, tall, turned, key.StartsWith("mini_"));
            var art = Art.Get(key);
            Wide = art != null ? tall * art.rect.width / art.rect.height : tall;
            float w = Wide + 2 * Air, h = tall + 2 * Air, rx = Mathf.Min(Wide * .46f, 90);
            Box = RoadCut.Part(parent, 0, 0, w, h);
            Box.usageHints = UsageHints.DynamicTransform;
            Box.style.transformOrigin = new TransformOrigin(w * .5f, tall + Air);
            RoadCut.Part(Box, 0, 0, w, h, ctx => RoadCut.Oval(ctx, new Vector2(w * .5f - .22f * rx, tall + Air - 1), rx, Mathf.Min(9, .16f * rx + 2), new Color(.12f, .06f, .16f, .5f)));
            // The card's thickness under it, then its face.
            Face(tex, key, turned, w, h, 2.6f, new Color(.36f, .30f, .27f));
            Face(tex, key, turned, w, h, 0, Color.white);
        }

        void Face(Texture2D tex, string key, bool turned, float w, float h, float down, Color ink)
        {
            VisualElement e;
            if (tex != null)
            {
                e = RoadCut.Part(Box, 0, down, w, h);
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

    /// <summary>The ones who wait at a fight: of the small ones three, of those who come in numbers two, a big one alone.</summary>
    internal sealed class RoadTownParty
    {
        readonly List<(RoadTownFoe of, float x, float y, float phase)> all = new List<(RoadTownFoe, float, float, float)>();
        readonly bool small;
        /// <summary>No wider than `wide` and no higher than `high`.</summary>
        public RoadTownParty(VisualElement parent, int face, float wide, float high)
        {
            var kind = RoadKits.Foes[face];
            var art = Art.Get(kind.Art);
            float slim = art != null ? art.rect.width / art.rect.height : 1, tall = Mathf.Min(high, wide / slim);
            // The small ones are drawn from in front.
            bool turned = kind.Tall >= 100;
            small = kind.Small;
            void One(float size, float x, float y, float phase) => all.Add((new RoadTownFoe(parent, kind.Art, tall * size, turned), wide * x, y, phase));
            if (face == RoadKits.Mossling || face == RoadKits.Bandit || face == RoadKits.Toad || face == RoadKits.Lurker)
            {
                One(.72f, .20f, -13, 1.9f);
                One(.84f, -.13f, 3, 0);
            }
            else if (small)
            {
                One(.60f, -.19f, -13, 1.1f);
                One(.66f, .27f, -9, 2.3f);
                One(.78f, .02f, 6, 0);
            }
            else One(1, 0, 0, 0);
        }

        /// <summary>`up`: how far they have stood up, 0 to 1 and a little over; `lit`: the pointer is on them.</summary>
        public void Step(float x, float y, float up, float time, float lit)
        {
            foreach (var (of, dx, dy, phase) in all)
            {
                float hop = small ? Mathf.Abs(Mathf.Sin(time * 3.1f + phase)) * 5 : 0, breath = small ? 0 : .012f * Mathf.Sin(time * 2.1f + phase);
                of.At(x + dx, y + dy - hop - 5 * lit, .2f + .8f * Mathf.Clamp(up, 0, 1.2f), (1 - Mathf.Clamp01(up)) * .7f + breath, small ? 2.4f * Mathf.Sin(time * 3.1f + phase) : 0);
                of.Much = Mathf.Clamp01(up * 4);
            }
        }
    }
}
