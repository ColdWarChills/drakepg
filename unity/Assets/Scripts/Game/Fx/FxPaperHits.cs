using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Paper hits: an element landing drawn as a few big cut-paper shapes in stop-motion (Fx/PaperBurst.shader: flame
    /// tongues, ice shards, water drops, wind blades, rocks, bolts, rays, an ink splat), in place of ElementBurst's
    /// particles. The Options switch "Paper hits" (Saves.PaperHits, on by default since the designer saw it, 2026-12-05).
    /// </summary>
    public static partial class Fx
    {
        /// <summary>The elements in the order Fx/PaperBurst.shader draws them.</summary>
        static readonly string[] PaperHitElements = { "fire", "ice", "water", "wind", "earth", "energy", "light", "dark" };

        static Shader paperBurstShader;
        static Material paperBurstMaterial;
        static Sprite paperBurstSprite;
        static readonly MaterialPropertyBlock burstBlock = new MaterialPropertyBlock();

        /// <summary>How long a paper hit plays (s).</summary>
        const float PaperHitSeconds = 0.55f;

        /// <summary>A paper hit of `element` at (x, y), `power` 0-1 as ElementBurst's. False if it can't be drawn (an
        /// unknown element, no shader): the particles then.</summary>
        static bool PaperBurst(Transform parent, float x, float y, string element, float power)
        {
            int mode = System.Array.IndexOf(PaperHitElements, element);
            if (mode < 0) return false;
            if (paperBurstMaterial == null)
            {
                if (paperBurstShader == null) paperBurstShader = Resources.Load<Shader>("Fx/PaperBurst");
                if (paperBurstShader == null || !paperBurstShader.isSupported) return false;
                paperBurstMaterial = new Material(paperBurstShader) { name = "paper burst", hideFlags = HideFlags.DontSave };
            }
            if (paperBurstSprite == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "fx_burst", wrapMode = TextureWrapMode.Clamp };
                var white = new Color[16];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                tex.SetPixels(white);
                tex.Apply(false, true);
                // One design px, its pivot in the middle.
                paperBurstSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4 * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                paperBurstSprite.name = "fx_burst";
            }
            var root = Root(parent);
            var c = Colors(element);
            if (root == null || c.Length < 4) return false;
            float size = 240 * (0.7f + 0.5f * Mathf.Clamp01(power));
            var r = Img(root, paperBurstSprite, x, y, 0xffffff, 1, Depth(902), false);
            r.sharedMaterial = paperBurstMaterial;
            ScaleTo(r, size, size);
            float seed = Random.value;
            void Set(float clock)
            {
                if (r == null) return;
                r.GetPropertyBlock(burstBlock);
                burstBlock.SetTexture("_MainTex", paperBurstSprite.texture);
                burstBlock.SetVector("_Size", new Vector4(size, size, 0, 0));
                burstBlock.SetFloat("_T", clock);
                burstBlock.SetFloat("_Dur", PaperHitSeconds);
                burstBlock.SetFloat("_Seed", seed);
                burstBlock.SetFloat("_Mode", mode);
                burstBlock.SetColor("_C0", Design.Hex(c[0]));
                burstBlock.SetColor("_C1", Design.Hex(c[1]));
                burstBlock.SetColor("_C2", Design.Hex(c[2]));
                burstBlock.SetColor("_C3", Design.Hex(c[3]));
                r.SetPropertyBlock(burstBlock);
            }
            Set(0);
            // A last pose's worth past the end, so the final pose is held as long as the others.
            float total = PaperHitSeconds + 1 / 12f;
            Tw(total * 1000, t => t, t => Set(t * total), () => Kill(r));
            return true;
        }
    }
}
