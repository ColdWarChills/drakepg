using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The look pass of 2026-12-19: a dark folklore stage. The painted room is baked once into a dark, cool, soft copy;
    // the fighters stand on a flat dark ledge with contact shadows; one light for every figure; raised spirits print in
    // spectral cyan and ivory with a glow behind them, so friend and foe read apart in one frame. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        static readonly Dictionary<Texture, Sprite> darkRooms = new Dictionary<Texture, Sprite>();
        static Material backdropGrade, spiritPaper;
        // One warm-white light for hero, monsters and spirits alike.
        static readonly Color StageLight = new Color(1f, .955f, .9f);
        const int LedgeOrder = -31900, ShadowOrder = -31880;
        const float LedgeTop = Ground - 44, LedgeLip = Ground + 8, LedgeBottom = Ground + 120;
        SpriteRenderer heroShadow;

        /// <summary>The climb's room: the flight's painting baked dark, a little ambience, and the ledge.</summary>
        Color DarkStage(Transform room, int floor, float raise)
        {
            var flight = Tower.FlightOf(floor);
            var picture = Backdrop.Draw(room, flight.Background, null, raise);
            if (picture != null) picture.sprite = Darken(picture.sprite);
            string[] air = flight.Id switch
            {
                "thornwood" => new[] { "embers" },
                "fen" => new[] { "mist", "embers" },
                _ => new[] { "dust", "embers" }
            };
            Fx.Ambient(room, air, -30000);
            return StageLight;
        }

        static Sprite Darken(Sprite s)
        {
            if (s == null) return null;
            var src = s.texture;
            if (darkRooms.TryGetValue(src, out var done) && done != null) return done;
            if (backdropGrade == null)
            {
                var shader = Resources.Load<Shader>("Fx/ClimbBackdrop");
                if (shader == null || !shader.isSupported) return s;
                backdropGrade = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            int w = Mathf.Min(1600, src.width), h = Mathf.RoundToInt(w * (float)src.height / src.width);
            backdropGrade.SetFloat("_Radius", 2.4f * src.width / 1280f);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, backdropGrade);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false)
            {
                name = src.name + " (climb dark)", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            // The same part of the picture at the same size on screen.
            float k = (float)w / src.width;
            var r = s.rect;
            var dark = Sprite.Create(tex, new Rect(r.x * k, r.y * k, r.width * k, r.height * k),
                new Vector2(s.pivot.x / r.width, s.pivot.y / r.height), s.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
            dark.name = s.name + " dark";
            darkRooms[src] = dark;
            return dark;
        }

        /// <summary>Stretch an effect sprite to w x h design px.</summary>
        static void Stretch(SpriteRenderer r, float w, float h)
        {
            if (r == null || r.sprite == null) return;
            var size = r.sprite.bounds.size * Design.PixelsPerUnit;
            r.transform.localScale = new Vector3(w / Mathf.Max(1, size.x), h / Mathf.Max(1, size.y), 1);
        }

        /// <summary>The theatre slab: a flat dark top the fighters stand on, a lit lip, a darker front with seams.</summary>
        void Ledge(Transform world)
        {
            float cx = Edge / 2, wide = Edge + 600;
            var top = Design.Hex(0x1b1e2a);
            Backdrop.Rect(world, cx, (LedgeTop + LedgeLip) / 2, wide, LedgeLip - LedgeTop, top, LedgeOrder);
            // Fade the back edge into the room.
            for (int i = 1; i <= 4; i++)
                Backdrop.Rect(world, cx, LedgeTop - 5 * i + 2.5f, wide, 5, Design.Hex(0x1b1e2a, .8f - .19f * i), LedgeOrder);
            Backdrop.Rect(world, cx, (LedgeLip + LedgeBottom) / 2, wide, LedgeBottom - LedgeLip, Design.Hex(0x0d0f16), LedgeOrder + 1);
            Backdrop.Rect(world, cx, LedgeLip, wide, 3, Design.Hex(0x6a6c82), LedgeOrder + 2);
            Backdrop.Rect(world, cx, LedgeLip + 3, wide, 3, Design.Hex(0x05060a), LedgeOrder + 2);
            for (float x = -140; x < Edge + 300; x += 170)
                Backdrop.Rect(world, x, (LedgeLip + LedgeBottom) / 2 + 3, 3, LedgeBottom - LedgeLip - 6, Design.Hex(0x06070b), LedgeOrder + 2);
            // A warm pool of stage light on the slab where the fight happens.
            var pool = Fx.Image(world, Fx.Tex.Soft, 720, Ground - 16, 0xffc58a, .13f, 1, true, LedgeOrder + 3);
            Stretch(pool, 1500, 70);
            var rim = Fx.Image(world, Fx.Tex.Soft, 720, LedgeLip, 0xffd9a8, .10f, 1, true, LedgeOrder + 3);
            Stretch(rim, 1700, 16);
        }

        /// <summary>A dark contact shadow on the ledge, w design px wide.</summary>
        static SpriteRenderer ContactShadow(Transform world, float x, float y, float w)
        {
            var r = Fx.Image(world, Fx.Tex.Soft, x, y, 0x000000, .78f, 1, false, ShadowOrder);
            Stretch(r, w, w * .2f);
            return r;
        }

        /// <summary>A raised spirit's print: spectral cyan and ivory with a bright inner rim, and a glow behind it.</summary>
        static void SpiritLook(Figure fig)
        {
            if (spiritPaper == null)
            {
                var shader = Resources.Load<Shader>("Fx/ClimbSpirit");
                if (shader != null && shader.isSupported) spiritPaper = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            foreach (var r in fig.Renderers)
            {
                if (r == null) continue;
                if (r.name == "shadow") { r.enabled = false; continue; }
                if (spiritPaper != null) r.sharedMaterial = spiritPaper;
            }
            fig.SetTint(spiritPaper != null ? Color.white : new Color(.7f, 1.05f, 1.15f));
            fig.SetAlpha(.96f);
        }

        /// <summary>The glow that floats behind a spirit and the shadow under it (children of the figure: they follow it).</summary>
        static (SpriteRenderer aura, SpriteRenderer core, SpriteRenderer shade) SpiritAura(Figure fig)
        {
            SpriteRenderer Make(long color, float alpha, bool add)
            {
                var go = new GameObject("spirit aura");
                go.transform.SetParent(fig.transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = Fx.Get(Fx.Tex.Soft);
                r.sharedMaterial = add ? Fx.AdditiveMaterial : Fx.AlphaMaterial;
                r.color = Design.Hex(color, alpha);
                Fx.BindTexture(r);
                return r;
            }
            return (Make(0x3fd8ff, .45f, true), Make(0xe8fbff, .3f, true), Make(0x000000, .7f, false));
        }
    }
}
