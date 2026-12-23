using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drakepg
{
    /// <summary>
    /// A hero's body on the road (2026-12-23, his "since you already have made mask bodies, you can probably add them"): his
    /// pieces (RoadDoll) as they stand right now (RoadPose), painted every frame into one picture with one pale border round the
    /// whole figure, the way the monsters are (PaperMonster and its shader). A mask without a body goes on floating (RoadHero).
    /// </summary>
    internal sealed class RoadBody
    {
        /// <summary>The picture: px to each side of his feet, over and under the road, and how much finer it is than it is seen.</summary>
        const float Left = 142, Right = 212, Above = 292, Below = 36, Fine = 2.7f;
        /// <summary>The border, px (as wide as the monsters'); sheet px of air taken along round a piece, so that its edge stays soft.</summary>
        const float Border = 4.5f, Air = 4;

        static Dictionary<string, RoadDoll> dolls;
        static Material material;
        static readonly int GrowId = Shader.PropertyToID("_Grow"), BorderId = Shader.PropertyToID("_Border"), SpreadId = Shader.PropertyToID("_Spread");

        public readonly RoadPose Pose;
        public readonly Sprite Picture;
        readonly RoadDoll doll;
        readonly Sprite sheet;
        readonly Texture2D live;
        readonly int w, h;
        bool still;

        static string Name(int kind) => kind == 6 ? "stone" : kind == 1 ? "fire" : kind == 0 ? "ranger" : null;

        /// <summary>His body, or null: this mask has none (yet), or this machine cannot paint it.</summary>
        public static RoadBody Make(int kind, int seat, GameObject owner)
        {
            string name = Name(kind);
            if (name == null || !Art.Has("hero_" + name) || (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0) return null;
            if (dolls == null)
            {
                var file = Resources.Load<TextAsset>("Data/heroes");
                if (file == null) return null;
                dolls = RoadDoll.Read(file.text);
            }
            if (material == null)
            {
                var shader = Resources.Load<Shader>("Fx/MonsterPaper");
                if (shader == null || !shader.isSupported) return null;
                material = new Material(shader) { name = "road body", hideFlags = HideFlags.DontSave };
                material.SetColor(BorderId, Design.Hex(0xf6ead3));
            }
            var sheet = Art.Get("hero_" + name);
            if (sheet == null || !dolls.TryGetValue(name, out var doll)) return null;
            var body = new RoadBody(doll, sheet, kind, seat);
            owner.AddComponent<Keeper>().Of = body;
            return body;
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

        RoadBody(RoadDoll doll, Sprite sheet, int kind, int seat)
        {
            this.doll = doll;
            this.sheet = sheet;
            Pose = new RoadPose(doll, kind, seat);
            w = Mathf.CeilToInt((Left + Right) * Fine);
            h = Mathf.CeilToInt((Above + Below) * Fine);
            // Drawn finer than it is seen, with smaller copies of itself, so that its edge never crawls.
            live = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
                { name = "road " + Name(kind), filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            live.Apply(false, true);
            Picture = Sprite.Create(live, new Rect(0, 0, w, h), new Vector2(Left * Fine / w, Below * Fine / h), Fine * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            Picture.name = live.name;
        }

        /// <summary>Paint him as he stands now.</summary>
        public void Paint()
        {
            // He lies: the last picture stays.
            if (still) return;
            still = Pose.Lies;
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
                material.mainTexture = sheet.texture;
                material.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                for (int i = 0; i < RoadDoll.Parts; i++) if (doll.Of[i] != null) Piece(i);
                GL.End();
                GL.PopMatrix();
                // The outline of all of it together, pushed out in two halves; then the figure laid on that card.
                material.SetFloat(GrowId, Border * Fine);
                Graphics.Blit(figure, spread, material, 2);
                material.SetTexture(SpreadId, spread);
                Graphics.Blit(figure, done, material, 3);
                done.GenerateMips();
                Graphics.CopyTexture(done, live);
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
            GL.Vertex3((p.x + Left) * Fine, (Below - p.y) * Fine, 0);
        }
    }
}
