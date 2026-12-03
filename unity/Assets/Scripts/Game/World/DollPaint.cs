using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Drakepg
{
    /// <summary>
    /// Draws the paper hero's pieces at a pose into one picture (a texture the hero's figure shows like any other art,
    /// so the hit flash, tints and afterimages work on it as on today's hero): GL quads into a render texture
    /// (premultiplied), resolved to straight alpha with the clear edges bled, mipmapped, copied into <see cref="Live"/>.
    /// The same drawing as the test tool's (unity/Assets/Editor/DollTest.cs). Allocation-free per frame.
    /// </summary>
    public sealed class DollPaint : IDisposable
    {
        public readonly DollRig Rig;
        public readonly int W, H;
        public readonly Vector2 Target;
        public Texture2D Live { get; private set; }
        public Sprite Sprite { get; private set; }
        public bool Ok => pieceMat != null && Live != null;

        readonly RenderTexture pre, output;
        readonly Material pieceMat, resolveMat;
        readonly Texture[] tex;
        readonly Rect[] uv;
        /// <summary>Copies of the picture for afterimages, reused in turn.</summary>
        readonly Texture2D[] snaps = new Texture2D[4];
        readonly Sprite[] snapSprites = new Sprite[4];
        int nextSnap;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static bool CanCopy => (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.RTToTexture) != 0;

        /// <summary>`look(kit piece)`: a piece's drawing for a kit (null: missing). Throws if the shaders are missing.</summary>
        public DollPaint(DollRig rig, Func<string, string, (Texture tex, Rect uv)> look, string kit)
        {
            Rig = rig;
            var m = rig.Motion;
            W = m.w; H = m.h;
            Target = new Vector2(m.targetX, m.targetY);
            var ps = Resources.Load<Shader>("Fx/DollPiece");
            var rs = Resources.Load<Shader>("Fx/DollResolve");
            if (ps == null || rs == null || !ps.isSupported || !rs.isSupported) throw new Exception("the doll's drawing shaders are missing");
            tex = new Texture[rig.N];
            uv = new Rect[rig.N];
            for (int i = 0; i < rig.N; i++)
            {
                var (t, r) = look(kit, rig.Names[i]);
                if (t == null) throw new Exception($"no drawing of {rig.Names[i]} in kit {kit}");
                tex[i] = t; uv[i] = r;
            }
            pieceMat = new Material(ps) { hideFlags = HideFlags.DontSave, name = "doll piece" };
            resolveMat = new Material(rs) { hideFlags = HideFlags.DontSave, name = "doll resolve" };
            pre = Rt(W, H, false);
            output = Rt(W, H, true);
            Live = new Texture2D(W, H, TextureFormat.RGBA32, true, true)
            {
                name = "paper hero", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2, hideFlags = HideFlags.DontSave,
            };
            // drawn on the GPU only (no copy kept in memory), unless this GPU must read it back each frame
            if (CanCopy) Live.Apply(false, true);
            Sprite = Sprite.Create(Live, new Rect(0, 0, W, H), new Vector2(m.pivotX / W, m.pivotY / H), m.ppu, 0, SpriteMeshType.FullRect);
            Sprite.name = "paper hero";
        }

        /// <summary>Change the drawing one piece wears (a gear swap).</summary>
        public void Wear(int piece, Texture t, Rect r)
        {
            if (t == null) return;
            tex[piece] = t; uv[piece] = r;
        }

        static RenderTexture Rt(int w, int h, bool mips)
        {
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, 0) { useMipMap = mips, autoGenerateMips = false, sRGB = false };
            var rt = new RenderTexture(desc) { filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "paper hero" };
            rt.Create();
            return rt;
        }

        /// <summary>Draw the pose into Live.</summary>
        public void Draw(DollPose pose)
        {
            var prev = RenderTexture.active;
            Graphics.SetRenderTarget(pre);
            GL.Clear(true, true, new Color(0, 0, 0, 0));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, 0, H);
            pieceMat.SetFloat(AlphaId, 1);
            var s = Rig.Motion.scale;
            foreach (var i in Rig.DrawOrder) Piece(pose, i, s, 1);
            // the sword arm across his face: the head again over it, from its neck pin up (the neck stays tucked under the chest)
            if (pose.HeadOver) Piece(pose, Rig.Head, s, Rig.Pin[Rig.Head].y / Rig.Size[Rig.Head].y);
            GL.PopMatrix();
            Graphics.SetRenderTarget(output);
            GL.Clear(true, true, new Color(0, 0, 0, 0));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, 0, H);
            resolveMat.mainTexture = pre;
            resolveMat.SetPass(0);
            Quad(0, 0, W, H, Vector2.zero, 0, new Rect(0, 0, 1, 1));
            GL.PopMatrix();
            RenderTexture.active = prev;
            output.GenerateMips();
            if (CanCopy) Graphics.CopyTexture(output, Live);
            else
            {
                RenderTexture.active = output;
                Live.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                Live.Apply(true);
                RenderTexture.active = prev;
            }
        }

        /// <summary>One piece; `cut` &lt; 1: only the top part of its drawing (from that fraction of its height up).</summary>
        void Piece(DollPose pose, int i, float s, float cut)
        {
            pieceMat.mainTexture = tex[i];
            pieceMat.SetPass(0);
            var size = Rig.Size[i];
            var pin = Rig.Pin[i];
            float y0 = -(size.y - pin.y) * s, y1 = pin.y * s;
            var from = 1 - cut;
            var r = uv[i];
            var part = new Rect(r.x, r.y + r.height * from, r.width, r.height * cut);
            Quad(-pin.x * s, Mathf.Lerp(y0, y1, from), (size.x - pin.x) * s, y1, pose.P[i] + Target, pose.A[i], part);
        }

        static void Quad(float x0, float y0, float x1, float y1, Vector2 at, float deg, Rect uv)
        {
            var rad = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            GL.Begin(GL.QUADS);
            Corner(x0, y0, at, c, sn, uv.xMin, uv.yMin);
            Corner(x0, y1, at, c, sn, uv.xMin, uv.yMax);
            Corner(x1, y1, at, c, sn, uv.xMax, uv.yMax);
            Corner(x1, y0, at, c, sn, uv.xMax, uv.yMin);
            GL.End();
        }

        static void Corner(float x, float y, Vector2 at, float c, float s, float u, float v)
        {
            GL.TexCoord2(u, v);
            GL.Vertex3(at.x + x * c - y * s, at.y + x * s + y * c, 0);
        }

        /// <summary>A copy of the picture as it stands now, for an afterimage (four reused in turn).</summary>
        public Sprite Snapshot()
        {
            // a GPU that can't copy textures: the afterimage shows the live picture (it moves on with the hero)
            if ((SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) == 0) return Sprite;
            var k = nextSnap;
            nextSnap = (nextSnap + 1) % snaps.Length;
            if (snaps[k] == null)
            {
                snaps[k] = new Texture2D(W, H, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "paper hero afterimage" };
                snaps[k].Apply(false, true);
                snapSprites[k] = Sprite.Create(snaps[k], Sprite.rect, new Vector2(Sprite.pivot.x / W, Sprite.pivot.y / H), Sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                snapSprites[k].name = "paper hero";
            }
            Graphics.CopyTexture(Live, snaps[k]);
            return snapSprites[k];
        }

        /// <summary>The picture read back (straight alpha), for checks.</summary>
        public Color32[] Read()
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
            var prev = RenderTexture.active;
            RenderTexture.active = output;
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            var px = t.GetPixels32();
            UnityEngine.Object.DestroyImmediate(t);
            return px;
        }

        public void Dispose()
        {
            foreach (var r in new[] { pre, output }) if (r != null) { r.Release(); Kill(r); }
            for (int k = 0; k < snaps.Length; k++) { Kill(snapSprites[k]); Kill(snaps[k]); }
            Kill(Sprite); Kill(Live); Kill(pieceMat); Kill(resolveMat);
        }

        static void Kill(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
