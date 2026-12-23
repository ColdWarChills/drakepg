using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The face of two masks worn as one (MaskClimb.Fuse.cs): the left half of the one whose blocks they are, the right half of
    // the one that rides along, a gold crack between. Baked once a pair out of the two painted masks, so it can stand wherever
    // a mask does: on the road, on the blocks, in the cards, on the square of the city.
    internal static class FusedFace
    {
        const int High = 512;
        static int host = -1, guest = -1;
        static readonly Dictionary<int, Sprite> baked = new Dictionary<int, Sprite>();

        /// <summary>The pair of the fight on the screen ((-1, -1): none): its mask wears the face from here on.</summary>
        public static void Show((int A, int B) pair) => (host, guest) = pair;
        /// <summary>This mask wears two halves now.</summary>
        public static bool Is(int kind) => kind >= 0 && kind == host && guest >= 0;
        /// <summary>The face worn now (null: none, or a picture is missing).</summary>
        public static Sprite Now => Of(host, guest);
        public static int Guest => guest;
        /// <summary>A mask's name in this fight, the pair's own for two in one.</summary>
        public static string NameOf(int kind) => Is(kind) ? ClimbBook.FusedName(host, guest) : ClimbBook.MaskNames[kind];

        /// <summary>The face of these two.</summary>
        public static Sprite Of(int a, int b)
        {
            if (a < 0 || b < 0 || !MaskClimbScreen.MaskPainted(a) || !MaskClimbScreen.MaskPainted(b)) return null;
            int key = a * 100 + b;
            if (baked.TryGetValue(key, out var have) && have != null) return have;
            var one = Art.Get(MaskClimbScreen.MaskArtKeys[a]);
            var two = Art.Get(MaskClimbScreen.MaskArtKeys[b]);
            var shader = Resources.Load<Shader>("Fx/FusedFace");
            if (one == null || two == null || shader == null) return null;
            // Both as high as the picture, each round its own middle.
            float Wide(Sprite s) => High * s.textureRect.width / s.textureRect.height;
            int w = Mathf.CeilToInt(Mathf.Max(Wide(one), Wide(two)));
            Vector4 At(Sprite s) => new Vector4(s.textureRect.x / s.texture.width, s.textureRect.y / s.texture.height, s.textureRect.width / s.texture.width, s.textureRect.height / s.texture.height);
            Vector4 Fit(Sprite s) => new Vector4(.5f - Wide(s) * .5f / w, 0, Wide(s) / w, 1);
            var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            m.SetTexture("_Other", two.texture);
            m.SetVector("_First", At(one));
            m.SetVector("_Second", At(two));
            m.SetVector("_FitFirst", Fit(one));
            m.SetVector("_FitSecond", Fit(two));
            m.SetVector("_Canvas", new Vector4(w, High, 0, 0));
            var was = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(w, High, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(one.texture, rt, m);
            RenderTexture.active = rt;
            var tex = new Texture2D(w, High, TextureFormat.RGBA32, true) { name = "fused face " + key, hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.ReadPixels(new Rect(0, 0, w, High), 0, 0);
            tex.Apply(true, true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(m);
            // One unit across its longer side, like every mask in the fight.
            var face = Sprite.Create(tex, new Rect(0, 0, w, High), new Vector2(.5f, .5f), Mathf.Max(w, High), 0, SpriteMeshType.FullRect);
            face.name = "fused mask " + key;
            face.hideFlags = HideFlags.DontSave;
            return baked[key] = face;
        }
    }
}
