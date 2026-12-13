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
        /// <summary>Which piece is on top at each texel of Live (r: piece number + 1 over 255, 0 none), drawn with it, so a
        /// status look can tell the sword arm from the chest it crosses (Fx/FxBodyShape.cs).</summary>
        public RenderTexture Parts { get; private set; }
        int piecePass;
        public Sprite Sprite { get; private set; }
        public bool Ok => pieceMat != null && Live != null;

        readonly RenderTexture pre, output;
        readonly Material pieceMat, resolveMat;
        readonly Texture[] tex;
        readonly Rect[] uv;
        /// <summary>Per piece as drawn now: its drawing's size and pin (px, y down, as the rig's), an extra turn
        /// (degrees), and whether it is drawn at all. The rig's own until a weapon is held in place of the sword (Hold).</summary>
        readonly Vector2[] size, pin;
        readonly float[] turn;
        readonly bool[] hidden;
        /// <summary>The weapon in hand left undrawn for now (the Darts' fan while it is thrown from); the hand stays.</summary>
        public bool WeaponOff;
        /// <summary>Copies of the picture for afterimages, reused in turn.</summary>
        readonly Texture2D[] snaps = new Texture2D[4];
        readonly Sprite[] snapSprites = new Sprite[4];
        int nextSnap;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        /// <summary>A Sigil's glow round one piece (-1: none): its colour, strength (Fx.SigilLook's pulse, 2 to its
        /// peak) and the rings' distances out from it (texels).</summary>
        int glowPiece = -1;
        Color glowColor;
        float glowStrength;
        Vector2 glowRings;
        static bool CanCopy => (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.RTToTexture) != 0;

        /// <summary>
        /// `look(kit piece)`: a piece's drawing for a kit (null: missing). `pad`: texels added to the baked picture's left,
        /// right, bottom and top (x, y, z, w), room for weapons longer than the kit's sword (DollGear.Reach); the feet
        /// stay on the sprite's pivot. Throws if the shaders are missing.
        /// </summary>
        public DollPaint(DollRig rig, Func<string, string, (Texture tex, Rect uv)> look, string kit, Vector4 pad = default)
        {
            Rig = rig;
            var m = rig.Motion;
            int l = Mathf.Max(0, Mathf.CeilToInt(pad.x)), b = Mathf.Max(0, Mathf.CeilToInt(pad.z));
            W = m.w + l + Mathf.Max(0, Mathf.CeilToInt(pad.y));
            H = m.h + b + Mathf.Max(0, Mathf.CeilToInt(pad.w));
            Target = new Vector2(m.targetX + l, m.targetY + b);
            var ps = Resources.Load<Shader>("Fx/DollPiece");
            var rs = Resources.Load<Shader>("Fx/DollResolve");
            if (ps == null || rs == null || !ps.isSupported || !rs.isSupported) throw new Exception("the doll's drawing shaders are missing");
            tex = new Texture[rig.N];
            uv = new Rect[rig.N];
            topTex = new Texture[rig.N];
            topUv = new Rect[rig.N];
            topCut = new float[rig.N];
            size = (Vector2[])rig.Size.Clone();
            pin = (Vector2[])rig.Pin.Clone();
            turn = new float[rig.N];
            hidden = new bool[rig.N];
            for (int i = 0; i < rig.N; i++)
            {
                var (t, r) = look(kit, rig.Names[i]);
                if (t == null)
                {
                    // a worn extra the kit has no drawing of (the skirt outside a robe): nothing drawn there
                    if (rig.Extra[i]) { hidden[i] = true; continue; }
                    throw new Exception($"no drawing of {rig.Names[i]} in kit {kit}");
                }
                tex[i] = t; uv[i] = r;
            }
            pieceMat = new Material(ps) { hideFlags = HideFlags.DontSave, name = "doll piece" };
            resolveMat = new Material(rs) { hideFlags = HideFlags.DontSave, name = "doll resolve" };
            pre = Rt(W, H, false);
            output = Rt(W, H, true);
            Parts = Rt(W, H, false);
            Parts.filterMode = FilterMode.Point;
            Parts.name = "paper hero parts";
            Live = new Texture2D(W, H, TextureFormat.RGBA32, true, true)
            {
                name = "paper hero", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2, hideFlags = HideFlags.DontSave,
            };
            // drawn on the GPU only (no copy kept in memory), unless this GPU must read it back each frame
            if (CanCopy) Live.Apply(false, true);
            Sprite = Sprite.Create(Live, new Rect(0, 0, W, H), new Vector2((m.pivotX + l) / W, (m.pivotY + b) / H), m.ppu, 0, SpriteMeshType.FullRect);
            Sprite.name = "paper hero";
        }

        /// <summary>Change the drawing one piece wears (a gear swap). A worn extra with no drawing (null) is drawn as
        /// nothing until it gets one; any other piece keeps its drawing.</summary>
        public void Wear(int piece, Texture t, Rect r)
        {
            if (Rig.Extra[piece]) hidden[piece] = t == null;
            if (t == null) return;
            tex[piece] = t; uv[piece] = r;
        }

        /// <summary>
        /// Another drawing over the top `cut` of a piece's own (a share of its height from its top; the leggings' knee
        /// over a boot's shin), at the same size and pin. Null: none, the piece's own drawing whole.
        /// </summary>
        public void WearTop(int piece, Texture t, Rect r, float cut)
        {
            topTex[piece] = t;
            topUv[piece] = r;
            topCut[piece] = Mathf.Clamp01(cut);
        }

        /// <summary>The drawing over a piece's top now (null: none), for checks.</summary>
        public Texture WearingTop(int piece) => hidden[piece] ? null : topTex[piece];

        readonly Texture[] topTex;
        readonly Rect[] topUv;
        readonly float[] topCut;

        /// <summary>
        /// Something else held in place of a piece (the weapon in hand for the kit's sword): its drawing, `pinAt` its
        /// size and pin (px, y down, at the rig's scale), turned `extra` degrees from the piece's angle. A null drawing
        /// leaves the place empty (an empty hand).
        /// </summary>
        public void Hold(int piece, Texture t, Rect r, Vector2 drawn, Vector2 pinAt, float extra)
        {
            hidden[piece] = t == null;
            if (t == null) return;
            tex[piece] = t; uv[piece] = r;
            size[piece] = drawn; pin[piece] = pinAt; turn[piece] = extra;
            heldTop.Remove(piece);
        }

        /// <summary>
        /// The class page's stance tries only (CreateScreen.StanceTry): a second weapon in the far fist (the rogue's second
        /// dagger), drawn just under that fist. `drawn` / `pinAt` its size and grip pin (px, y down, at the rig's scale),
        /// `gripAt` where it sits on the far fist's drawing (px, y down), `dir` its direction (degrees, 0 forward, 90 up;
        /// the art stands upright). A null drawing: none (the default; the moves never set one).
        /// </summary>
        public void HoldOff(Texture t, Rect r, Vector2 drawn, Vector2 pinAt, Vector2 gripAt, float dir)
        {
            offTex = t; offUv = r; offSize = drawn; offPin = pinAt; offGrip = gripAt; offDir = dir;
            offHand = Array.IndexOf(Rig.Names, "hand_far");
        }

        Texture offTex;
        Rect offUv;
        Vector2 offSize, offPin, offGrip;
        float offDir;
        int offHand = -1;

        /// <summary>The far fist's second weapon (HoldOff), if one is set: drawn before that fist.</summary>
        void OffWeapon(DollPose pose, float s)
        {
            if (offTex == null || offHand < 0 || hidden[offHand]) return;
            var at = pose.P[offHand] + Target + DollPose.Rot(new Vector2(offGrip.x - pin[offHand].x, pin[offHand].y - offGrip.y) * s, pose.A[offHand] + turn[offHand]);
            pieceMat.mainTexture = offTex;
            pieceMat.SetPass(piecePass);
            Quad(-offPin.x * s, -(offSize.y - offPin.y) * s, (offSize.x - offPin.x) * s, offPin.y * s, at, offDir - 90, offUv);
        }

        /// <summary>Per piece held in place of another: where its art's top really is (a share across, down), when found;
        /// looked up the first time it is asked for (WeaponEnds).</summary>
        readonly System.Collections.Generic.Dictionary<int, Vector2?> heldTop = new System.Collections.Generic.Dictionary<int, Vector2?>();
        static readonly System.Collections.Generic.Dictionary<(Texture, Rect), Vector2?> tops = new System.Collections.Generic.Dictionary<(Texture, Rect), Vector2?>();

        /// <summary>
        /// The topmost point of a drawing (its shares across and down), read once from the GPU: a blade drawn a little
        /// slanted has its tip off the art's middle. Null if it can't be read.
        /// </summary>
        static Vector2? TopOf(Texture t, Rect r)
        {
            if (t == null) return null;
            if (tops.TryGetValue((t, r), out var known)) return known;
            Vector2? found = null;
            const int w = 64, h = 128;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var was = RenderTexture.active;
            Texture2D read = null;
            try
            {
                Graphics.Blit(t, rt, new Vector2(r.width, r.height), new Vector2(r.x, r.y));
                RenderTexture.active = rt;
                read = new Texture2D(w, h, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                read.Apply(false);
                var px = read.GetPixels32();
                // Rows run bottom-up: the first row from the top with enough ink, and the middle of its ink.
                for (int y = h - 1; y >= 0 && found == null; y--)
                {
                    float sum = 0, n = 0;
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 128) { sum += x; n++; }
                    if (n >= 1) found = new Vector2((sum / n + 0.5f) / w, (h - 1 - y + 0.5f) / h);
                }
            }
            catch (Exception)
            {
                found = null;
            }
            finally
            {
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                Kill(read);
            }
            tops[(t, r)] = found;
            return found;
        }

        /// <summary>
        /// Where the weapon in hand is in `pose`, in the picture's texels (y up): its grip and its far end (a blade's tip,
        /// a staff's head; a held weapon's art stands upright, the far end at its top). False with the hand empty.
        /// </summary>
        public bool WeaponEnds(DollPose pose, out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            var i = Rig.Weapon;
            if (pose == null || i < 0 || hidden[i]) return false;
            var s = Rig.Motion.scale;
            // The far end on its drawing (px, y down): the kit's own sword has its tip marked; held art is upright.
            var held = size[i] != Rig.Size[i] || pin[i] != Rig.Pin[i] || turn[i] != 0;
            if (held && !heldTop.ContainsKey(i)) heldTop[i] = TopOf(tex[i], uv[i]);
            var top = held ? heldTop[i] : null;
            var far = !held ? Rig.Tip[i] : top.HasValue ? Vector2.Scale(top.Value, size[i]) : new Vector2(size[i].x / 2, 0);
            float lx = (far.x - pin[i].x) * s, ly = (pin[i].y - far.y) * s;
            var rad = (pose.A[i] + turn[i]) * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            grip = pose.P[i] + Target;
            tip = grip + new Vector2(lx * c - ly * sn, lx * sn + ly * c);
            return true;
        }

        /// <summary>Where piece `name` is pinned in `pose` (texels, y up); false without such a piece.</summary>
        public bool PieceAt(DollPose pose, string name, out Vector2 at)
        {
            at = default;
            var i = Array.IndexOf(Rig.Names, name);
            if (pose == null || i < 0) return false;
            at = pose.P[i] + Target;
            return true;
        }

        /// <summary>
        /// Where a point of piece `name`'s drawing (px, y down, as the rig's) is in `pose`, in the picture's texels (y up):
        /// a spot on the body that moves with it (Burn's holes, War Cry's mouth). False without the piece, or not drawn.
        /// </summary>
        public bool PiecePoint(DollPose pose, string name, Vector2 drawing, out Vector2 at)
        {
            at = default;
            var i = Array.IndexOf(Rig.Names, name);
            if (pose == null || i < 0 || hidden[i]) return false;
            var s = Rig.Motion.scale;
            float lx = (drawing.x - pin[i].x) * s, ly = (pin[i].y - drawing.y) * s;
            var rad = (pose.A[i] + turn[i]) * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            at = pose.P[i] + Target + new Vector2(lx * c - ly * sn, lx * sn + ly * c);
            return true;
        }

        /// <summary>
        /// A Sigil's glow round a piece (the weapon in hand), as Fx.SigilGlow lays it round today's hero's weapon: copies
        /// of the piece in `color` in two rings `rings` texels out (8 each), under it, each at 0.05 x `strength` (the outer
        /// ring half). Strength 0 or piece -1: none.
        /// </summary>
        public void Glow(int piece, Color color, float strength, Vector2 rings)
        {
            glowPiece = strength > 0 ? piece : -1;
            glowColor = color;
            glowStrength = strength;
            glowRings = rings;
        }

        /// <summary>The drawing a piece wears now (null: none drawn), for checks.</summary>
        public Texture Wearing(int piece) => hidden[piece] ? null : tex[piece];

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
            pieceMat.SetColor(TintId, new Color(0, 0, 0, 0));
            var s = Rig.Motion.scale;
            foreach (var i in Rig.DrawOrder)
            {
                if (i == offHand) OffWeapon(pose, s);
                if (i == glowPiece) Halo(pose, i, s);
                Piece(pose, i, s, 1);
                TopOf(pose, i, s);
            }
            // the sword arm across his face: the head again over it, from its neck pin up (the neck stays tucked under the chest)
            if (pose.HeadOver) Piece(pose, Rig.Head, s, pin[Rig.Head].y / size[Rig.Head].y);
            GL.PopMatrix();
            // The parts map: the same pieces, each its own number, the top one kept.
            Graphics.SetRenderTarget(Parts);
            GL.Clear(true, true, new Color(0, 0, 0, 0));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, 0, H);
            piecePass = 1;
            foreach (var i in Rig.DrawOrder)
            {
                pieceMat.SetColor(TintId, new Color((i + 1) / 255f, 0, 0, 1));
                Piece(pose, i, s, 1);
                TopOf(pose, i, s);
            }
            if (pose.HeadOver)
            {
                pieceMat.SetColor(TintId, new Color((Rig.Head + 1) / 255f, 0, 0, 1));
                Piece(pose, Rig.Head, s, pin[Rig.Head].y / size[Rig.Head].y);
            }
            piecePass = 0;
            pieceMat.SetColor(TintId, new Color(0, 0, 0, 0));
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

        /// <summary>The glow's rings of tinted copies under piece `i`.</summary>
        void Halo(DollPose pose, int i, float s)
        {
            if (hidden[i] || (WeaponOff && i == Rig.Weapon)) return;
            pieceMat.SetColor(TintId, new Color(glowColor.r, glowColor.g, glowColor.b, 1));
            for (int ring = 0; ring < 2; ring++)
            {
                pieceMat.SetFloat(AlphaId, Mathf.Clamp01(0.05f * glowStrength * (ring == 0 ? 1 : 0.5f)));
                var d = ring == 0 ? glowRings.x : glowRings.y;
                for (int k = 0; k < 8; k++)
                {
                    var a = (k + ring * 0.5f) / 8f * Mathf.PI * 2;
                    Piece(pose, i, s, 1, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d);
                }
            }
            pieceMat.SetColor(TintId, new Color(0, 0, 0, 0));
            pieceMat.SetFloat(AlphaId, 1);
        }

        /// <summary>One piece; `cut` &lt; 1: only the top part of its drawing (from that fraction of its height up);
        /// `shift`: moved by that many texels.</summary>
        void Piece(DollPose pose, int i, float s, float cut, Vector2 shift = default) => Piece(pose, i, s, cut, shift, tex[i], uv[i]);

        /// <summary>The other drawing over piece `i`'s top (WearTop), if it has one.</summary>
        void TopOf(DollPose pose, int i, float s)
        {
            if (topTex[i] != null) Piece(pose, i, s, topCut[i], default, topTex[i], topUv[i]);
        }

        void Piece(DollPose pose, int i, float s, float cut, Vector2 shift, Texture drawing, Rect r)
        {
            if (hidden[i] || (WeaponOff && i == Rig.Weapon)) return;
            pieceMat.mainTexture = drawing;
            pieceMat.SetPass(piecePass);
            var sz = size[i];
            var pn = pin[i];
            float y0 = -(sz.y - pn.y) * s, y1 = pn.y * s;
            var from = 1 - cut;
            var part = new Rect(r.x, r.y + r.height * from, r.width, r.height * cut);
            Quad(-pn.x * s, Mathf.Lerp(y0, y1, from), (sz.x - pn.x) * s, y1, pose.P[i] + Target + shift, pose.A[i] + turn[i], part);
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
            foreach (var r in new[] { pre, output, Parts }) if (r != null) { r.Release(); Kill(r); }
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
