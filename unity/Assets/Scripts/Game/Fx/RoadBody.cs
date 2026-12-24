using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drakepg
{
    /// <summary>
    /// A hero's body on the road (2026-12-23, his "since you already have made mask bodies, you can probably add them"): his
    /// pieces (RoadDoll) as they stand right now (RoadPose), painted every frame into one picture with one pale border round the
    /// whole figure, the way the monsters are (PaperMonster and its shader). A mask made stronger has a gold edge round that border
    /// (Edge). A mask without a body goes on floating (RoadHero).
    /// </summary>
    internal sealed class RoadBody
    {
        /// <summary>The picture: px to each side of his feet, over and under the road.</summary>
        const float Left = 142, Right = 212, Above = 292, Below = 36;
        /// <summary>How many of its own px one px of the stage has: a little finer than this screen can show him. The screen's size, not
        /// the window's: that may still grow.</summary>
        static float Fine => Mathf.Clamp(1.5f * Mathf.Min(Screen.currentResolution.width / Design.Width, Screen.currentResolution.height / Design.Height), 1.8f, 2.7f);
        readonly float fine = Fine;
        /// <summary>The border, px (as wide as the monsters'); sheet px of air taken along round a piece, so that its edge stays soft.</summary>
        const float Border = 4.5f, Air = 4;
        static readonly Color Cream = Design.Hex(0xf6ead3);

        static Dictionary<string, RoadDoll> dolls;
        static Material material, golden;
        static MaterialPropertyBlock block;
        static readonly int GrowId = Shader.PropertyToID("_Grow"), BorderId = Shader.PropertyToID("_Border"), SpreadId = Shader.PropertyToID("_Spread"), GoldId = Shader.PropertyToID("_Gold");

        public readonly RoadPose Pose;
        public readonly Sprite Picture;
        readonly RoadDoll doll;
        readonly Sprite sheet;
        readonly Texture2D live;
        readonly int w, h;
        bool still;

        // Ranger, Fire, Necro, Thorn, Storm, Frost, Stone, Shell, Ram, Fang; then with the other weapon in his hand (RoadGains.Holds).
        static readonly string[] Names = { "ranger", "fire", null, "thorn", null, "frost", "stone", null, "ram", null }, Armed = { "ranger_crossbow", "fire_lantern", null, null, null, null, "stone_thunder", null, null, null };

        /// <summary>The name of his sheet with this weapon in his hand; null: he has no body.</summary>
        public static string Name(int kind, int arm)
        {
            if (kind < 0 || kind >= Names.Length) return null;
            string other = arm == 1 ? Armed[kind] : null;
            return other != null && Art.Has("hero_" + other) ? other : Names[kind];
        }

        /// <summary>His body, or null: this mask has none (yet), or this machine cannot paint it.</summary>
        public static RoadBody Make(int kind, int arm, int seat, GameObject owner)
        {
            string name = Name(kind, arm);
            if (name == null || !Art.Has("hero_" + name) || (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0) return null;
            if (dolls == null)
            {
                var file = Resources.Load<TextAsset>("Data/heroes");
                if (file == null) return null;
                dolls = RoadDoll.Read(file.text);
            }
            if (!Ready()) return null;
            var sheet = Art.Get("hero_" + name);
            if (sheet == null || !dolls.TryGetValue(name, out var doll)) return null;
            var body = new RoadBody(doll, sheet, name, kind, seat);
            owner.AddComponent<Keeper>().Of = body;
            return body;
        }

        static bool Ready()
        {
            if (material != null) return true;
            var shader = Resources.Load<Shader>("Fx/MonsterPaper");
            if (shader == null || !shader.isSupported) return false;
            material = new Material(shader) { name = "road body", hideFlags = HideFlags.DontSave };
            material.SetColor(BorderId, Cream);
            return true;
        }

        static readonly Dictionary<string, Texture2D> cuts = new Dictionary<string, Texture2D>();
        static readonly Color Unmet = Design.Hex(0x1b1f3d), Dusky = Design.Hex(0x7f7a9c);
        /// <summary>px of air round a cut-out.</summary>
        public const float CutAir = 7;

        /// <summary>A picture of the art, `tall` px high and CutAir px round it, with the pale border of everything on the road. `turned`: it
        /// looks the other way; `dark`: only its shape, somebody he has not met yet. Null where this machine cannot make it.</summary>
        public static Texture2D Cut(string key, float tall, bool turned = false, bool dark = false)
        {
            string name = $"{key} {Mathf.RoundToInt(tall)}{(turned ? " turned" : "")}{(dark ? " dark" : "")}";
            if (cuts.TryGetValue(name, out var had) && had != null) return had;
            var art = Art.Has(key) ? Art.Get(key) : null;
            if (art == null || (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0 || !Ready()) return null;
            float fine = Fine;
            int air = Mathf.RoundToInt(CutAir * fine), high = Mathf.RoundToInt(tall * fine);
            int w = Mathf.RoundToInt(high * art.rect.width / art.rect.height) + 2 * air, h = high + 2 * air;
            var made = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            made.Apply(false, true);
            Paint(w, h, made, () =>
            {
                material.mainTexture = art.texture;
                material.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(dark ? Unmet : Color.white);
                var r = art.rect;
                float tw = art.texture.width, th = art.texture.height;
                foreach (var (x, y) in new[] { (0, 0), (1, 0), (1, 1), (0, 1) })
                {
                    GL.TexCoord2((r.x + (turned ? 1 - x : x) * r.width) / tw, (r.y + y * r.height) / th);
                    GL.Vertex3(air + x * (w - 2 * air), air + y * high, 0);
                }
                GL.End();
            }, (dark ? 1.6f : 3.4f) * fine, dark ? Dusky : Cream);
            return cuts[name] = made;
        }

        // The picture goes when the hero does.
        sealed class Keeper : MonoBehaviour
        {
            public RoadBody Of;
            void OnDestroy()
            {
                if (Of == null) return;
                Destroy(Of.Picture);
                Destroy(Of.live);
            }
        }

        RoadBody(RoadDoll doll, Sprite sheet, string name, int kind, int seat)
        {
            this.doll = doll;
            this.sheet = sheet;
            Pose = new RoadPose(doll, kind, seat);
            w = Mathf.CeilToInt((Left + Right) * fine);
            h = Mathf.CeilToInt((Above + Below) * fine);
            // Drawn finer than it is seen, with smaller copies of itself, so that its edge never crawls.
            live = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
                { name = "road " + name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            live.Apply(false, true);
            Picture = Sprite.Create(live, new Rect(0, 0, w, h), new Vector2(Left * fine / w, Below * fine / h), fine * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            Picture.name = live.name;
        }

        /// <summary>Paint him as he stands now.</summary>
        public void Paint()
        {
            // He lies: the last picture stays, until Thorn brings him back.
            if (still && Pose.Lies) return;
            still = Pose.Lies;
            draw ??= Pieces;
            Paint(w, h, live, draw, Border * fine, Cream);
        }

        /// <summary>What draws the gold edge of a mask that was made stronger: his own picture once more, right behind him, pushed out
        /// and filled with a flat gold no light changes (Resources/Fx/PaperGold.shader). Null where this machine cannot draw it.</summary>
        public SpriteRenderer Edge(Transform on)
        {
            if (golden == null)
            {
                var shader = Resources.Load<Shader>("Fx/PaperGold");
                if (shader == null || !shader.isSupported) return null;
                golden = new Material(shader) { name = "gold edge", hideFlags = HideFlags.DontSave };
            }
            var go = new GameObject("gold");
            go.transform.SetParent(on, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Picture;
            r.sharedMaterial = golden;
            // Three of them share the material: each keeps its own picture.
            Fx.BindTexture(r);
            r.enabled = false;
            return r;
        }

        /// <summary>`wide` px of it past his pale border, `much` of it there (0 to 1).</summary>
        public void Shine(SpriteRenderer edge, float wide, float much)
        {
            if (edge == null) return;
            bool on = much > .01f;
            if (edge.enabled != on) edge.enabled = on;
            if (!on) return;
            block ??= new MaterialPropertyBlock();
            edge.GetPropertyBlock(block);
            block.SetVector(GoldId, new Vector4(fine / w, fine / h, wide, much));
            edge.SetPropertyBlock(block);
        }

        System.Action draw;
        void Pieces()
        {
            material.mainTexture = sheet.texture;
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            for (int i = 0; i < RoadDoll.Parts; i++) if (doll.Of[i] != null) Piece(i);
            GL.End();
        }

        /// <summary>What `what` draws (px of the picture, from its lower left), on a card of `ink` that goes `wide` px further.</summary>
        static void Paint(int w, int h, Texture2D into, System.Action what, float wide, Color ink)
        {
            var old = RenderTexture.active;
            RenderTexture Room() => RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture figure = Room(), spread = Room();
            var done = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { sRGB = false, useMipMap = true, autoGenerateMips = false });
            try
            {
                figure.wrapMode = spread.wrapMode = TextureWrapMode.Clamp;
                Graphics.SetRenderTarget(figure);
                GL.Clear(false, true, Color.clear);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, w, 0, h);
                what();
                GL.PopMatrix();
                // The outline of all of it together, pushed out in two halves; then the figure laid on that card.
                material.SetFloat(GrowId, wide);
                material.SetColor(BorderId, ink);
                Graphics.Blit(figure, spread, material, 2);
                material.SetTexture(SpreadId, spread);
                Graphics.Blit(figure, done, material, 3);
                done.GenerateMips();
                Graphics.CopyTexture(done, into);
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(figure);
                RenderTexture.ReleaseTemporary(spread);
                RenderTexture.ReleaseTemporary(done);
            }
        }

        void Piece(int part)
        {
            var b = doll.Of[part].Box;
            float x0 = b.xMin - Air, x1 = b.xMax + Air, y0 = b.yMin - Air, y1 = b.yMax + Air;
            Corner(part, x0, y0);
            Corner(part, x1, y0);
            Corner(part, x1, y1);
            Corner(part, x0, y1);
        }

        void Corner(int part, float x, float y)
        {
            var r = sheet.rect;
            var t = sheet.texture;
            var p = Pose.Put(part, new Vector2(x, y)) - Pose.Pan;
            GL.TexCoord2((r.x + x) / t.width, (r.yMax - y) / t.height);
            GL.Vertex3((p.x + Left) * fine, (Below - p.y) * fine, 0);
        }
    }
}
