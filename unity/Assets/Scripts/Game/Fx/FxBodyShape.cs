using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The shape of a fighter's picture, for looks that follow its forms (Fx/BodyShape.shader, read by
    /// Fx/StatusOutline.shader modes 18 and up): a map with, for every point, how far it is inside the outline, the nearest
    /// outline point and the body's half thickness there. Built on the GPU in about a dozen passes, once per picture, or
    /// once a frame for a picture that changes (the paper hero, drawn anew each frame). Any monster's art works, no setup.
    /// </summary>
    public static class BodyShape
    {
        /// <summary>The map's longest side (texels); smaller pictures keep their own size.</summary>
        public const int MaxSide = 512;

        /// <summary>Whether a parts map, when given, splits the shape where pieces meet (the paper hero's arm across his
        /// chest its own shape). A testing knob; on.</summary>
        public static bool UseParts = true;

        /// <summary>How many maps are kept; the least recently used goes first.</summary>
        const int Keep = 16;

        sealed class Entry
        {
            public RenderTexture Map;
            public int BuiltFrame = -1;
            public int UsedFrame;
        }

        static readonly Dictionary<Sprite, Entry> maps = new Dictionary<Sprite, Entry>();
        static Material mat;
        static bool failed;
        static readonly List<Sprite> gone = new List<Sprite>();

        /// <summary>Whether shape maps can be built here (the shader and half-float textures); the looks that need one fall
        /// back to their flat versions if not.</summary>
        public static bool Supported
        {
            get
            {
                if (failed) return false;
                if (mat != null) return true;
                var sh = Resources.Load<Shader>("Fx/BodyShape");
                if (sh == null || !sh.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf))
                {
                    failed = true;
                    return false;
                }
                mat = new Material(sh) { name = "body shape", hideFlags = HideFlags.DontSave };
                return true;
            }
        }

        /// <summary>
        /// The shape map of `sprite` (its own texture rect), size in `size`; built now if it has none, or if `live` and
        /// it wasn't built this frame; `parts`: which piece is on top at each texel of the sprite's texture (the paper
        /// hero's), so where pieces meet counts as an outline. Null if it can't be (see Supported).
        /// </summary>
        public static Texture Of(Sprite sprite, bool live, out Vector2Int size, Texture parts = null)
        {
            size = default;
            if (sprite == null || sprite.texture == null || !Supported) return null;
            var rect = sprite.textureRect;
            float k = Mathf.Min(1, MaxSide / Mathf.Max(rect.width, rect.height));
            size = new Vector2Int(Mathf.Max(16, Mathf.RoundToInt(rect.width * k)), Mathf.Max(16, Mathf.RoundToInt(rect.height * k)));
            if (!maps.TryGetValue(sprite, out var e))
            {
                Prune();
                e = new Entry();
                maps[sprite] = e;
            }
            e.UsedFrame = Time.frameCount;
            if (e.Map != null && (e.Map.width != size.x || e.Map.height != size.y))
            {
                e.Map.Release();
                Object.Destroy(e.Map);
                e.Map = null;
            }
            if (e.Map == null)
            {
                e.Map = new RenderTexture(size.x, size.y, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                {
                    name = "body shape " + sprite.name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
                };
                e.Map.Create();
                e.BuiltFrame = -1;
            }
            if (e.BuiltFrame < 0 || (live && e.BuiltFrame != Time.frameCount))
            {
                Build(sprite, e.Map, size, UseParts ? parts : null);
                e.BuiltFrame = Time.frameCount;
            }
            return e.Map;
        }

        static void Build(Sprite sprite, RenderTexture map, Vector2Int size, Texture parts)
        {
            var tex = sprite.texture;
            var rect = sprite.textureRect;
            mat.SetTexture("_Body", tex);
            mat.SetTexture("_Parts", parts != null ? parts : Texture2D.blackTexture);
            mat.SetFloat("_UseParts", parts != null ? 1 : 0);
            mat.SetVector("_SrcRect", new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height));
            mat.SetVector("_Texel", new Vector4(1f / size.x, 1f / size.y, size.x, size.y));
            var a = Temp(size);
            var b = Temp(size);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, a, mat, 0);
                // Jumps of half the map, then halved down to one texel, and one more of one (fewer misses).
                int step = Mathf.NextPowerOfTwo(Mathf.Max(size.x, size.y)) / 2;
                while (true)
                {
                    mat.SetFloat("_Step", step);
                    Graphics.Blit(a, b, mat, 1);
                    (a, b) = (b, a);
                    if (step == 1) break;
                    step /= 2;
                }
                mat.SetFloat("_Step", 1);
                Graphics.Blit(a, b, mat, 1);
                (a, b) = (b, a);
                Graphics.Blit(a, b, mat, 2);
                Graphics.Blit(b, map, mat, 3);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
        }

        static RenderTexture Temp(Vector2Int size)
        {
            var rt = RenderTexture.GetTemporary(size.x, size.y, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            rt.filterMode = FilterMode.Point;
            rt.wrapMode = TextureWrapMode.Clamp;
            return rt;
        }

        /// <summary>Drops the maps of pictures that are gone, and the least recently used past Keep.</summary>
        static void Prune()
        {
            gone.Clear();
            foreach (var kv in maps)
                if (kv.Key == null) gone.Add(kv.Key);
            foreach (var s in gone) Drop(s);
            while (maps.Count >= Keep)
            {
                Sprite oldest = null;
                int at = int.MaxValue;
                foreach (var kv in maps)
                    if (kv.Value.UsedFrame < at)
                    {
                        at = kv.Value.UsedFrame;
                        oldest = kv.Key;
                    }
                Drop(oldest);
            }
        }

        static void Drop(Sprite s)
        {
            if (!maps.TryGetValue(s, out var e)) return;
            if (e.Map != null)
            {
                e.Map.Release();
                Object.Destroy(e.Map);
            }
            maps.Remove(s);
        }
    }
}
