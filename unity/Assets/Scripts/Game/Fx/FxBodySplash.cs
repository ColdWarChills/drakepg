using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Hits that spread over the body they land on, following its shape (through the body's shape map, BodyShape). Two
    /// kinds: BodyHit, an element landing as game effects are made (Fx/BodyHit.shader: a flash, shapes that grow out of the
    /// body and break or burn away, a colour ramp, light added; fire and ice so far, in its place of the paper pop), and
    /// BodySplash, the paper version for the rest (Fx/StatusOutline.shader modes 28-35, HitLook, with the paper pop,
    /// PaperBurst). The designer's asks of 2026-12-05: "They should follow forms and shapes", then "Do better, more
    /// impressive".
    /// </summary>
    public static partial class Fx
    {
        /// <summary>Whether element hits spread over the body they land on (a testing knob; on).</summary>
        public static bool BodySplashes = true;

        /// <summary>Whether fire and ice land as BodyHit (a testing knob; on).</summary>
        public static bool BodyHits = true;

        /// <summary>BodyHit's colour ramp for a testing go: 0 flat bands like layers of paper, 1 smooth; below 0 each
        /// element's own (BodyHitRamps).</summary>
        public static float BodyHitSmooth = -1;

        /// <summary>BodyHit's style, a testing knob: 0 the game look; paper takes (designer, 2026-12-05: "more paper like,
        /// stylized"): 1 cut paper, 2 folded paper, 3 torn paper, 4 cut paper in stop-motion; bolder ones ("lean harder into
        /// paper"): 5 pop-up book, 6 folded and cut, 7 a paper puppet on a stick; cut to the body's own shape ("more custom
        /// to the character shapes"): 8 the outline grown out in layers behind it, 9 a paper copy of the outline peeling
        /// off, 10 layers following its forms inward, 11 both 8 and 10 (Fx/BodyHit.shader).</summary>
        public static int BodyHitStyle = 0;

        static Material splashMaterial, hitMaterial;

        /// <summary>How long a paper splash spreads over the body (s), in held poses of 12 a second like the paper pop.</summary>
        const float SplashSeconds = 0.55f;

        /// <summary>The elements BodyHit draws, in Fx/BodyHit.shader's mode order, and how long each plays (s).</summary>
        static readonly string[] BodyHitElements = { "fire", "ice" };
        static readonly float[] BodyHitSeconds = { 1.15f, 1.55f };
        /// <summary>Each one's ramp: fire smooth, ice in bands (its facets crisp).</summary>
        static readonly float[] BodyHitRamps = { 1, 0 };

        /// <summary>`element` landing at (x, y) in `world` (design px) on `body` as a game effect, `power` 0-1 as
        /// ElementBurst's; false if it has no such look (then ElementBurst and BodySplash draw it).</summary>
        public static bool BodyHit(Transform world, SpriteRenderer body, float x, float y, string element, float power)
        {
            if (!BodyHits) return false;
            int el = System.Array.IndexOf(BodyHitElements, element);
            if (el < 0 || !Load(ref hitMaterial, "Fx/BodyHit", "body hit")) return false;
            return Spread(world, body, x, y, element, power, hitMaterial, el, BodyHitSeconds[el], false, 1.7f, BodyHitSmooth >= 0 ? BodyHitSmooth : BodyHitRamps[el], BodyHitStyle);
        }

        /// <summary>`element` landing at (x, y) in `world` (design px) on `body`, `power` 0-1 as ElementBurst's: the paper
        /// splash.</summary>
        public static void BodySplash(Transform world, SpriteRenderer body, float x, float y, string element, float power)
        {
            if (!BodySplashes) return;
            int el = System.Array.IndexOf(PaperHitElements, element);
            if (el < 0 || !Load(ref splashMaterial, "Fx/StatusOutline", "hit splash")) return;
            Spread(world, body, x, y, element, power, splashMaterial, 28 + el, SplashSeconds, true, 1.5f, 0, 0);
        }

        static bool Load(ref Material m, string shader, string name)
        {
            if (m != null) return true;
            var sh = Resources.Load<Shader>(shader);
            if (sh == null || !sh.isSupported) return false;
            m = new Material(sh) { name = name, hideFlags = HideFlags.DontSave };
            return true;
        }

        /// <summary>A copy of `body` drawn with `mat` in `mode` for `seconds`, following it, told where the hit landed.
        /// `held`: time in held poses of 12 a second (the paper looks), else smooth. Its quad is `grow` times the picture,
        /// grown about the middle, and the shaders fade out toward that quad's border, so no effect ends in a straight cut.</summary>
        static bool Spread(Transform world, SpriteRenderer body, float x, float y, string element, float power, Material mat, int mode,
            float seconds, bool held, float grow, float smooth, int style)
        {
            if (world == null || body == null || body.sprite == null || !BodyShape.Supported) return false;
            var go = new GameObject("hit splash " + element);
            go.transform.SetParent(body.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = mat;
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
                var root = fxRoot.lossyScale;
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
                blk.SetFloat("_Grow", grow);
                // Grown about the picture's middle, not its feet, so there is as much room below and to the sides as above.
                blk.SetVector("_GrowAt", new Vector4((rect.width * 0.5f - sprite.pivot.x) / ppu, (rect.height * 0.5f - sprite.pivot.y) / ppu,
                    rect.center.x / tex.width, rect.center.y / tex.height));
                blk.SetFloat("_Mode", mode);
                blk.SetFloat("_T", clock);
                blk.SetFloat("_Smooth", smooth);
                blk.SetFloat("_Style", style);
                blk.SetVector("_P", new Vector4(hPx, seed, 0, 0));
                float on = held ? Mathf.Floor(clock * 12) / 12 / seconds : clock / seconds;
                blk.SetVector("_Hit", new Vector4(at.x, at.y, Mathf.Min(1, on), strength));
                blk.SetTexture("_Shape", map);
                blk.SetVector("_ShapeInfo", new Vector4(wPx / size.x, (signedX >= 0) != body.flipX ? 1 : -1, 1f / size.x, 1f / size.y));
                r.SetPropertyBlock(blk);
            }
            Set(0);
            float total = seconds + (held ? 1 / 12f : 0);
            Tw(total * 1000, t => t, t => Set(t * total), () =>
            {
                if (go != null) Object.Destroy(go);
            });
            return true;
        }
    }
}
