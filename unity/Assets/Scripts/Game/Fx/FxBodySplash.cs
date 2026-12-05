using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Hits that spread over the body they land on, following its shape (Fx/StatusOutline.shader modes 28-35, HitLook,
    /// through the body's shape map, BodyShape): fire licking out along the outline, ice shards growing out of it, a wet
    /// sheen with ripples, gusts wrapping round it, cracks, bolts along every part, a warm wash with the outline lit, ink
    /// running through thin parts first. With the paper pop where the hit lands (PaperBurst). The designer's ask of
    /// 2026-12-05: "They should follow forms and shapes".
    /// </summary>
    public static partial class Fx
    {
        /// <summary>Whether element hits spread over the body they land on (a testing knob; on).</summary>
        public static bool BodySplashes = true;

        static Material splashMaterial;

        /// <summary>How long a hit spreads over the body (s), in held poses of 12 a second like the paper pop.</summary>
        const float SplashSeconds = 0.55f;

        /// <summary>`element` landing at (x, y) in `world` (design px) on `body`, `power` 0-1 as ElementBurst's.</summary>
        public static void BodySplash(Transform world, SpriteRenderer body, float x, float y, string element, float power)
        {
            if (!BodySplashes || world == null || body == null || body.sprite == null || !BodyShape.Supported) return;
            int el = System.Array.IndexOf(PaperHitElements, element);
            if (el < 0) return;
            if (splashMaterial == null)
            {
                var sh = Resources.Load<Shader>("Fx/StatusOutline");
                if (sh == null || !sh.isSupported) return;
                splashMaterial = new Material(sh) { name = "hit splash", hideFlags = HideFlags.DontSave };
            }
            var go = new GameObject("hit splash " + element);
            go.transform.SetParent(body.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = splashMaterial;
            var blk = new MaterialPropertyBlock();
            float seed = Random.Range(0f, 97f);
            // Design px are placed in the effects' root, as the paper pop is.
            var fxRoot = Root(world);
            if (fxRoot == null) fxRoot = world;
            var hit = fxRoot.TransformPoint(P(x, y));
            float strength = Mathf.Clamp01(power);
            void Set(float clock)
            {
                if (r == null) return;
                var sprite = body != null ? body.sprite : null;
                if (sprite == null || sprite.texture == null)
                {
                    r.enabled = false;
                    return;
                }
                r.enabled = body.enabled && body.gameObject.activeInHierarchy;
                r.sprite = sprite;
                r.flipX = body.flipX;
                r.flipY = body.flipY;
                r.sortingLayerID = body.sortingLayerID;
                r.sortingOrder = body.sortingOrder + 3;
                var tex = sprite.texture;
                var rect = sprite.textureRect;
                var ppu = sprite.pixelsPerUnit;
                var scale = body.transform.lossyScale;
                var root = fxRoot != null ? fxRoot.lossyScale : Vector3.one;
                float sx = Mathf.Abs(scale.x / Mathf.Max(1e-5f, Mathf.Abs(root.x))), sy = Mathf.Abs(scale.y / Mathf.Max(1e-5f, Mathf.Abs(root.y)));
                float wPx = rect.width / ppu * Design.PixelsPerUnit * sx, hPx = rect.height / ppu * Design.PixelsPerUnit * sy;
                // Where it landed, in the picture's own design px from its pivot (the feet).
                var lp = body.transform.InverseTransformPoint(hit);
                var at = new Vector2(lp.x * ppu / rect.width * wPx * (body.flipX ? -1 : 1), lp.y * ppu / rect.height * hPx);
                var live = DollHero.Shown != null && DollHero.Shown.Sprite == sprite;
                var map = BodyShape.Of(sprite, live, out var size, live ? DollHero.Shown.Parts : null);
                if (map == null)
                {
                    r.enabled = false;
                    return;
                }
                var signedX = scale.x / (Mathf.Abs(root.x) < 1e-5f ? 1 : root.x);
                body.GetPropertyBlock(blk);
                blk.SetTexture("_MainTex", tex);
                blk.SetVector("_UvRect", new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height));
                blk.SetVector("_PivotUv", new Vector4((rect.x + sprite.pivot.x) / tex.width, (rect.y + sprite.pivot.y) / tex.height, 0, 0));
                blk.SetVector("_Px", new Vector4(rect.width / tex.width / Mathf.Max(1, wPx), rect.height / tex.height / Mathf.Max(1, hPx), 0, 0));
                blk.SetFloat("_Grow", 1.3f);
                blk.SetFloat("_Mode", 28 + el);
                blk.SetFloat("_T", clock);
                blk.SetVector("_P", new Vector4(hPx, seed, 0, 0));
                blk.SetVector("_Hit", new Vector4(at.x, at.y, Mathf.Min(1, Mathf.Floor(clock * 12) / 12 / SplashSeconds), strength));
                blk.SetTexture("_Shape", map);
                blk.SetVector("_ShapeInfo", new Vector4(wPx / size.x, (signedX >= 0) != body.flipX ? 1 : -1, 1f / size.x, 1f / size.y));
                r.SetPropertyBlock(blk);
            }
            Set(0);
            float total = SplashSeconds + 1 / 12f;
            Tw(total * 1000, t => t, t => Set(t * total), () =>
            {
                if (go != null) Object.Destroy(go);
            });
        }
    }
}
