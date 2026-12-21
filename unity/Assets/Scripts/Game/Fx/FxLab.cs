// The noise block follows octopus7/rustlab sfxlab src/render.rs (MIT, Resources/Fx/Lab/LICENSE-rustlab.txt).
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The effects workshop (rustlab's way): one shader per effect in Resources/Fx/Lab, drawn on a flat panel. Each shader
    /// computes its effect along his camera's rays (FxLabKit.hlsl) and returns light plus coverage, laid over the fight.
    /// Here: his shared noise block, the effect's material by name, and a panel placed in the fight's design px whose clock
    /// is set from outside (driven by Anim, so battle speed and freezes reach it). `Trial` puts the lab Fireball in place
    /// of the mage's fire bolt in the block fight (FxLabBolt.cs); off, the game plays as before.
    /// </summary>
    public static class FxLab
    {
        /// <summary>The block fight's mage Fire throws the lab Fireball (editor menu Drakepg/Fx Lab; off by default).</summary>
        public static bool Trial;
        /// <summary>The trial's size (design px per unit of his picture plane: his whole card is this tall, for a run of
        /// 1), its floor light and its brightness over our fight.</summary>
        public static float TrialK = 230, TrialFloor = 1, TrialBright = 1;

        public const string Folder = "Fx/Lab/";
        static readonly int NoiseId = Shader.PropertyToID("_FxNoise");
        static Texture3D noise;

        /// <summary>
        /// His noise block: 64x64x64 one-channel bytes from a xorshift32 with the fixed seed 0x12ce45d7 (render.rs), x
        /// fastest then y then z, bilinear, repeating. Made once and set as the global texture _FxNoise.
        /// </summary>
        public static Texture3D Noise()
        {
            if (noise == null)
            {
                var bytes = NoiseBytes();
                noise = new Texture3D(64, 64, 64, TextureFormat.R8, false)
                {
                    name = "FxLab noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 0,
                    hideFlags = HideFlags.DontSave,
                };
                noise.SetPixelData(bytes, 0);
                noise.Apply(false, true);
            }
            Shader.SetGlobalTexture(NoiseId, noise);
            return noise;
        }

        /// <summary>His noise bytes, in his order.</summary>
        public static byte[] NoiseBytes()
        {
            var bytes = new byte[64 * 64 * 64];
            uint state = 0x12ce45d7u;
            for (int i = 0; i < bytes.Length; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                bytes[i] = (byte)(state >> 24);
            }
            return bytes;
        }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        /// <summary>A lab effect's shader by its file name (Resources/Fx/Lab/&lt;name&gt;.shader), null if there is none.</summary>
        public static Shader ShaderOf(string name)
        {
            var shader = Resources.Load<Shader>(Folder + name);
            LoadTrace.Note(Folder + name, shader != null);
            return shader;
        }

        /// <summary>The shared material of a lab effect (per-panel values go in a property block), null if missing.</summary>
        public static Material MaterialOf(string name)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            var sh = ShaderOf(name);
            if (sh == null || !sh.isSupported) return null;
            m = new Material(sh) { name = "FxLab " + name, hideFlags = HideFlags.DontSave };
            materials[name] = m;
            return m;
        }

        static Mesh quad;

        /// <summary>A 1x1 quad round its middle, uv 0-1 with v up.</summary>
        public static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "FxLab quad", hideFlags = HideFlags.DontSave };
            quad.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) });
            quad.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            quad.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>Noise, material and quad made ahead (the switch's tick calls it; a throw would make them anyway).</summary>
        public static bool Warm(string name)
        {
            Noise();
            Quad();
            return MaterialOf(name) != null;
        }

        // ------------------------------------------------------------------ his camera, on the CPU

        /// <summary>
        /// Where his camera (yaw, pitch in degrees, zoom) puts a world point, in his picture-plane units p (the short side
        /// of his card spans -0.5 .. 0.5; y up), as screen.wgsl does it. NaN behind the camera.
        /// </summary>
        public static Vector2 Project(Vector3 point, float yaw = 0, float pitch = 12, float zoom = 1)
        {
            Basis(yaw, pitch, zoom, out var origin, out var back, out var right, out var up);
            var v = point - origin;
            float z = -Vector3.Dot(v, back);
            if (z <= 1e-6f) return new Vector2(float.NaN, float.NaN);
            return new Vector2(1.75f * Vector3.Dot(v, right) / z, 1.75f * Vector3.Dot(v, up) / z);
        }

        static void Basis(float yaw, float pitch, float zoom, out Vector3 origin, out Vector3 back, out Vector3 right, out Vector3 up)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            var horizontal = new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y));
            back = horizontal * Mathf.Cos(p) + new Vector3(0, Mathf.Sin(p), 0);
            right = new Vector3(horizontal.z, 0, -horizontal.x);
            up = Vector3.Cross(back, right);
            origin = new Vector3(0, .3f, 0) + 1.75f / Mathf.Max(zoom, 1e-3f) * back;
        }

        /// <summary>
        /// The floor height (metres) whose point straight below the camera's target (x = z = 0) lands `below` p-units under
        /// the target (yaw 0): how far to lower his floor so its light lies on a ground line that far down.
        /// </summary>
        public static float FloorFor(float below, float pitch = 12, float zoom = 1)
        {
            float p = -below, d = 1.75f / Mathf.Max(zoom, 1e-3f), c = Mathf.Cos(pitch * Mathf.Deg2Rad), s = Mathf.Sin(pitch * Mathf.Deg2Rad);
            return .3f + p * d / (1.75f * c + p * s);
        }

        // ------------------------------------------------------------------ a panel in the fight

        /// <summary>
        /// A lab effect drawn on a quad in the fight's world (design px, y down). Set its fields, then Place it; the time
        /// is the effect's own clock in seconds.
        /// </summary>
        public sealed class Panel
        {
            public readonly GameObject Go;
            readonly MeshRenderer renderer;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            public float Time = 1, Yaw = 0, Pitch = 12, Zoom = 1, Bright = 1, Floor = 1, FloorY = 0, Edge = .1f, Alpha = 1;
            /// <summary>The window of his picture plane shown: left, bottom, right, top (his card: -.5 .. .5).</summary>
            public Vector4 View = new Vector4(-.5f, -.5f, .5f, .5f);

            internal Panel(string name, Transform parent, Material mat, int order)
            {
                Go = new GameObject("fxlab " + name);
                Go.transform.SetParent(parent, false);
                Go.AddComponent<MeshFilter>().sharedMesh = Quad();
                renderer = Go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                renderer.sortingOrder = order;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Go.transform.localScale = Vector3.zero;
            }

            public bool Alive => Go != null;

            /// <summary>
            /// Show it with his camera's target (p = 0, 0) at `target` (design px) and `k` design px per p-unit (his whole
            /// card is k px tall), turned `deg` degrees (clockwise, as Place in the block fight).
            /// </summary>
            public void Place(Vector2 target, float k, float deg = 0)
            {
                if (Go == null) return;
                float w = (View.z - View.x) * k, h = (View.w - View.y) * k;
                var mid = new Vector2((View.x + View.z) * .5f * k, -(View.y + View.w) * .5f * k);
                var rot = Quaternion.Euler(0, 0, -deg);
                var at = target + (Vector2)(Quaternion.Euler(0, 0, deg) * mid);
                var tr = Go.transform;
                tr.position = Design.World(at.x, at.y, tr.position.z);
                tr.localRotation = rot;
                tr.localScale = new Vector3(w / Design.PixelsPerUnit, h / Design.PixelsPerUnit, 1);
                float ppd = ScreenPxPerDesignPx();
                block.SetFloat(FxT, Time);
                block.SetVector(Size, new Vector4(w * ppd, h * ppd, 0, 0));
                block.SetVector(ViewId, View);
                block.SetFloat(YawId, Yaw);
                block.SetFloat(PitchId, Pitch);
                block.SetFloat(ZoomId, Zoom);
                block.SetFloat(BrightId, Bright);
                block.SetFloat(FloorId, Floor);
                block.SetFloat(FloorYId, FloorY);
                block.SetFloat(EdgeId, Edge);
                block.SetFloat(AlphaId, Alpha);
                renderer.SetPropertyBlock(block);
            }

            public void Done()
            {
                if (Go != null) Object.Destroy(Go);
            }
        }

        internal static readonly int FxT = Shader.PropertyToID("_FxT"), Size = Shader.PropertyToID("_Size"), ViewId = Shader.PropertyToID("_View"),
            YawId = Shader.PropertyToID("_Yaw"), PitchId = Shader.PropertyToID("_Pitch"), ZoomId = Shader.PropertyToID("_Zoom"),
            BrightId = Shader.PropertyToID("_Bright"), FloorId = Shader.PropertyToID("_Floor"), FloorYId = Shader.PropertyToID("_FloorY"),
            EdgeId = Shader.PropertyToID("_Edge"), AlphaId = Shader.PropertyToID("_Alpha");

        /// <summary>Screen pixels per design pixel through the game's camera (its zoom and the window's size).</summary>
        public static float ScreenPxPerDesignPx()
        {
            var cam = GameRoot.I != null && GameRoot.I.Camera != null ? GameRoot.I.Camera : Camera.main;
            if (cam == null || !cam.orthographic || cam.orthographicSize <= 0) return 1;
            return cam.pixelHeight / (2 * cam.orthographicSize * Design.PixelsPerUnit);
        }

        /// <summary>A panel of the lab effect `name` under `parent`, at sorting order `order`; null when its shader is missing.</summary>
        public static Panel Spawn(string name, Transform parent, int order)
        {
            var mat = MaterialOf(name);
            if (mat == null) return null;
            Noise();
            return new Panel(name, parent, mat, order);
        }

        /// <summary>
        /// A lab effect played for `seconds` of fight time (Anim): `step(panel, u)` places it each frame (u 0-1), its clock
        /// runs from `t0`; then it is removed. Null when its shader is missing.
        /// </summary>
        public static Panel Play(string name, Transform parent, int order, float seconds, Action<Panel, float> step, float t0 = 1)
        {
            var panel = Spawn(name, parent, order);
            if (panel == null) return null;
            panel.Time = t0;
            step(panel, 0);
            Anim.Float(0, 1, seconds, u =>
            {
                if (!panel.Alive) return;
                panel.Time = t0 + u * seconds;
                step(panel, u);
            }, Ease.Linear).OnComplete(panel.Done);
            return panel;
        }
    }
}
