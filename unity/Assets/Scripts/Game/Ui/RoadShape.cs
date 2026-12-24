using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What is not his yet stands there as a shape cut from dark paper, without a word on it, and when it becomes his it turns over: the dark side goes
    /// thin, and what comes round is the thing itself (2026-12-24, his "early on we have locked stuff behind shiloutte and when unlocked it appears
    /// something like that"). It is the same everywhere, in the town and on the heroes' screen: a hero, a weapon, a block, a skill, the shop.
    /// </summary>
    internal static class RoadShape
    {
        /// <summary>The dark paper, and the thin rim that keeps the shape apart from the night behind it.</summary>
        public static readonly Color Dark = Design.Hex(0x1b1f3d), Rim = Design.Hex(0x6b7394);
        /// <summary>Seconds it takes to turn over; how wide its rim is, px.</summary>
        public const float Time = .35f, Edge = 2.2f;
        /// <summary>So far round it is thinnest: from there on it is the thing itself.</summary>
        const float Thin = .42f;

        /// <summary>How wide it is, `u` of the way round: down to nothing, then up to a little more than all of it, and home.</summary>
        public static float Wide(float u)
        {
            if (u <= 0 || u >= 1) return 1;
            if (u < Thin) return Mathf.Max(.02f, Mathf.Cos(Mathf.PI * .5f * u / Thin));
            const float s = 1.9f;
            u = (u - Thin) / (1 - Thin) - 1;
            return Mathf.Max(.02f, u * u * ((s + 1) * u + s) + 1);
        }

        /// <summary>It has come round.</summary>
        public static bool Up(float u) => u >= Thin;

        /// <summary>The pale light that comes out from behind it, 0 to 1: brightest when it is thinnest.</summary>
        static float Pale(float u) => u < Thin ? u / Thin * (u / Thin) : 1 - MaskClimbScreen.Smooth(Thin, 1, u);

        // --- On a page ---

        /// <summary>`on` turns over in `wait` seconds: until its middle `dark` lies on it, from then on `bright`. `on` stands still in its parent, whatever
        /// moves that one.</summary>
        public static void Turn(VisualElement on, VisualElement dark, VisualElement bright, float wait = 0, string sound = null, float pitch = 1, Action done = null)
        {
            void Shows(bool up)
            {
                dark.style.display = up ? DisplayStyle.None : DisplayStyle.Flex;
                bright.style.display = up ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Shows(false);
            on.usageHints = UsageHints.DynamicTransform;
            VisualElement light = null;
            bool heard = false;
            Anim.Float(0, 1, Time, u =>
            {
                // The page has been turned to somebody else.
                if (on.panel == null) return;
                if (!heard) { heard = true; if (sound != null) Sfx.Play(sound, pitch); }
                var at = on.layout;
                if (light == null && at.width > 1)
                {
                    float w = at.width * 1.5f + 30, h = at.height * 1.4f + 30;
                    light = RoadCut.Part(on.parent, at.center.x - w * .5f, at.center.y - h * .5f, w, h, ctx => ClimbRack.Glow(ctx, new Vector2(w * .5f, h * .5f), w * .5f, h * .5f, new Color(1, .97f, .86f, .95f)));
                    light.usageHints = UsageHints.DynamicTransform;
                    light.PlaceBehind(on);
                }
                Shows(Up(u));
                on.style.scale = new Scale(new Vector3(Wide(u), 1, 1));
                if (light != null) light.style.opacity = Pale(u);
            }, Ease.Linear, wait).OnComplete(() =>
            {
                Shows(true);
                on.style.scale = new Scale(Vector3.one);
                light?.RemoveFromHierarchy();
                done?.Invoke();
            });
        }

        /// <summary>The shape of a round block.</summary>
        public static void Round(MeshGenerationContext ctx, Vector2 mid, float r)
        {
            RoadCut.Fill(ctx, RoadCut.Circle(mid, r), Dark);
            RoadCut.Rim(ctx, RoadCut.Circle(mid, r - 1), Rim, 2);
        }

        /// <summary>A card that lies face down: of what is on it nothing is told, only whose it is (an empty box read as something missing).</summary>
        public static VisualElement Back(VisualElement parent, float w, float h, int kind)
        {
            var back = RoadCut.Part(parent, 0, 0, w, h + 6, ctx =>
            {
                var box = RoadCut.Box(0, 0, w, h, 6);
                RoadCut.Cast(ctx, box, 6);
                RoadCut.Fill(ctx, RoadCut.Moved(box, 0, 3), new Color(.05f, .05f, .12f));
                RoadCut.Fill(ctx, box, Dark);
                RoadCut.Rim(ctx, RoadCut.Box(1, 1, w - 2, h - 2, 5.4f), Rim, 2);
            });
            Face(back, w * .5f, h * .5f, h * .66f, kind);
            return back;
        }

        /// <summary>The outline of his mask on a dark shape, `tall` px high, its middle at (x, y).</summary>
        public static void Face(VisualElement on, float x, float y, float tall, int kind)
        {
            string key = MaskClimbScreen.MaskArtKeys[kind];
            var cut = RoadBody.Cut(key, tall, dark: true);
            if (cut == null) return;
            float wide = tall * Art.Get(key).rect.width / Art.Get(key).rect.height + 2 * RoadBody.CutAir, high = tall + 2 * RoadBody.CutAir;
            RoadCut.Part(on, x - wide * .5f, y - high * .5f, wide, high).style.backgroundImage = cut;
        }
    }
}
