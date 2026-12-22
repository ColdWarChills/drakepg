using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>A thing standing at the rim of a paper place: a picture (`stand_*`), its foot in stage px, how tall.</summary>
    public struct PaperStand
    {
        public string Key;
        public float X, Y, High;
        public bool Flip;
        /// <summary>0: dark at the back; 1: in front of everything, near the eye.</summary>
        public bool Near;
        /// <summary>How far it sinks into the dark, 0 to 1.</summary>
        public float Dark;

        public PaperStand(string key, float x, float y, float high, bool flip = false, bool near = false, float dark = 0)
        {
            Key = key; X = x; Y = y; High = high; Flip = flip; Near = near; Dark = dark;
        }
    }

    /// <summary>One paper place: how its sheets are cut, their colours from the lit one outward, and its light.</summary>
    public sealed class PaperPlace
    {
        public string Name;
        /// <summary>The cut: 0 wood, 1 fen, 2 storm, 3 frost, 4 yard.</summary>
        public int Style;
        public float Seed = 1;
        /// <summary>Ten sheets, the lit one first.</summary>
        public long[] Sheets;
        public long Edge = 0xfff0cc, Sun = 0xfff0d2, Dark = 0x4a3648, Under = 0xfff3c4;
        /// <summary>What a figure's own colours are multiplied by in full light and far out.</summary>
        public Color Figure = new Color(1.1f, 1.04f, .95f), Dusk = new Color(.72f, .62f, .66f);
        public float Reach = 520, Strength = .92f;
        /// <summary>Card thickness, shadow length, shadow depth, lip strength.</summary>
        public Vector4 Look = new Vector4(7, 46, .62f, .9f);
        public string Air = "leaves";
        public PaperStand[] Stands = new PaperStand[0];
    }

    /// <summary>
    /// The floor of a fight as a stack of cut sheets (Resources/Fx/PaperPlace.shader): the relief is baked once a floor into
    /// one texture kept for the session, and one quad draws it. In stage px, big enough for the camera's widest frame.
    /// </summary>
    public static class PaperFloor
    {
        /// <summary>The part of the stage it covers: the widest frame and a margin for a kick of the camera.</summary>
        public static readonly Rect Area = new Rect(-573, -490, 2746, 1580);
        public static readonly Vector2 Middle = new Vector2(800, 330);
        public const float Squash = .55f, Level = 8;

        static Material material;
        static RenderTexture relief;
        static Mesh quad;
        static PaperPlace baked;
        static readonly int ReliefId = Shader.PropertyToID("_Relief"), ZoomId = Shader.PropertyToID("_Zoom");

        /// <summary>The five places. Colours run from the lit sheet out to the rim.</summary>
        public static readonly PaperPlace Wood = new PaperPlace
        {
            Name = "wood", Style = 0, Seed = 24,
            Sheets = new long[] { 0xfae6b2, 0xf0c878, 0xe2a44c, 0xc97f3a, 0xb05c33, 0x8f3f34, 0x6c2d3a, 0x4c2340, 0x331a36, 0x221226 },
            Sun = 0xffefc8, Air = "leaves",
            Stands = new[]
            {
                new PaperStand("stand_wood_tree2", 372, -96, 400, dark: .42f), new PaperStand("stand_wood_tree2", 1262, -102, 420, true, dark: .42f),
                new PaperStand("stand_wood_tree1", 96, -34, 620, dark: .16f), new PaperStand("stand_wood_tree1", 1512, -40, 600, true, dark: .16f),
                new PaperStand("stand_wood_tree2", -196, 34, 700, true, dark: .22f), new PaperStand("stand_wood_tree2", 1806, 30, 700, dark: .22f),
                new PaperStand("stand_wood_fern", 250, -8, 150, dark: .12f), new PaperStand("stand_wood_fern", 1392, -12, 140, true, dark: .12f),
                new PaperStand("stand_wood_caps", 486, -58, 92), new PaperStand("stand_wood_bramble", 1160, -64, 80, dark: .1f),
                new PaperStand("stand_wood_fern", -190, 810, 380, near: true, dark: .5f), new PaperStand("stand_wood_bramble", 1850, 800, 300, near: true, dark: .5f)
            }
        }, Fen = new PaperPlace
        {
            Name = "fen", Style = 1, Seed = 10,
            Sheets = new long[] { 0xf4ecc0, 0xc9e0b0, 0x8fc9a4, 0x58a996, 0x33878a, 0x226a78, 0x1b5065, 0x193b53, 0x162a42, 0x111c31 },
            Edge = 0xfbf6da, Sun = 0xfff3cf, Dark = 0x2f4654, Under = 0xffe6a0,
            Figure = new Color(1.08f, 1.05f, .96f), Dusk = new Color(.60f, .70f, .76f), Air = "flies",
            Stands = new[]
            {
                new PaperStand("stand_fen_reeds", 384, -98, 250, dark: .34f), new PaperStand("stand_fen_reeds", 1240, -104, 270, true, dark: .34f),
                new PaperStand("stand_fen_willow", 84, -30, 640, dark: .10f), new PaperStand("stand_fen_willow", 1530, -36, 610, true, dark: .10f),
                new PaperStand("stand_fen_caps", -186, 40, 420, true, dark: .18f), new PaperStand("stand_fen_caps", 1800, 34, 440, dark: .18f),
                new PaperStand("stand_fen_lily", 300, 2, 66, dark: .06f), new PaperStand("stand_fen_lily", 1372, -4, 62, true, dark: .06f),
                new PaperStand("stand_fen_lily", 512, -66, 48, true, dark: .1f), new PaperStand("stand_fen_caps", 1128, -72, 120, dark: .16f),
                new PaperStand("stand_fen_reeds", -200, 830, 480, near: true, dark: .5f), new PaperStand("stand_fen_reeds", 1862, 820, 440, true, near: true, dark: .5f)
            }
        }, Storm = new PaperPlace
        {
            Name = "storm", Style = 2, Seed = 23,
            Sheets = new long[] { 0xe6f3cf, 0xb4dcb4, 0x7bbd9f, 0x4b988c, 0x2f7577, 0x255a69, 0x23445c, 0x21324e, 0x1b2440, 0x14182f },
            Edge = 0xf2fbe0, Sun = 0xf0ffd9, Dark = 0x33455a, Under = 0xf6ff9a,
            Figure = new Color(1.04f, 1.08f, .97f), Dusk = new Color(.60f, .68f, .78f), Air = "rain",
            Stands = new[]
            {
                new PaperStand("stand_storm_tree", 366, -96, 350, dark: .40f), new PaperStand("stand_storm_tree", 1270, -102, 380, dark: .40f),
                new PaperStand("stand_storm_pillar", 112, -34, 560, dark: .10f), new PaperStand("stand_storm_pillar", 1506, -40, 590, true, dark: .10f),
                new PaperStand("stand_storm_snake", -180, 38, 500, dark: .14f), new PaperStand("stand_storm_snake", 1796, 34, 500, true, dark: .14f),
                new PaperStand("stand_storm_pillar", 262, -14, 190, true, dark: .16f), new PaperStand("stand_storm_pillar", 1384, -18, 160, dark: .16f),
                new PaperStand("stand_storm_tree", -210, 860, 640, near: true, dark: .55f), new PaperStand("stand_storm_pillar", 1850, 900, 560, near: true, dark: .5f)
            }
        }, Frost = new PaperPlace
        {
            Name = "frost", Style = 3, Seed = 23,
            Sheets = new long[] { 0xf8fbfb, 0xd6ecf6, 0xa4d5ef, 0x6fb6e3, 0x4590cf, 0x336fb3, 0x2b5294, 0x263c75, 0x1f2b57, 0x161d3d },
            Edge = 0xffffff, Sun = 0xfff6ea, Dark = 0x3b4870, Under = 0xc8f4ff,
            Figure = new Color(1.06f, 1.04f, 1f), Dusk = new Color(.62f, .68f, .84f), Air = "snow",
            Stands = new[]
            {
                new PaperStand("stand_frost_pine", 372, -96, 390, dark: .40f), new PaperStand("stand_frost_pine", 1262, -102, 410, true, dark: .40f),
                new PaperStand("stand_frost_pine", 92, -34, 620, true, dark: .14f), new PaperStand("stand_frost_pine", 1520, -40, 600, dark: .14f),
                new PaperStand("stand_frost_arch", -190, 36, 470, dark: .18f), new PaperStand("stand_frost_arch", 1812, 32, 470, true, dark: .18f),
                new PaperStand("stand_frost_ice", 256, -8, 180, dark: .06f), new PaperStand("stand_frost_ice", 1388, -12, 160, true, dark: .06f),
                new PaperStand("stand_frost_ice", 490, -60, 92, true, dark: .1f), new PaperStand("stand_frost_ice", 1156, -66, 84, dark: .1f),
                new PaperStand("stand_frost_ice", -196, 830, 400, near: true, dark: .42f), new PaperStand("stand_frost_pine", 1860, 910, 660, near: true, dark: .5f)
            }
        };

        /// <summary>True when the graphics card can draw it.</summary>
        public static bool Ready
        {
            get
            {
                if (material != null) return true;
                var shader = Resources.Load<Shader>("Fx/PaperPlace");
                if (shader == null || !shader.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGFloat)) return false;
                material = new Material(shader) { name = "paper place", hideFlags = HideFlags.DontSave };
                return true;
            }
        }

        static Vector4 Rgb(long hex) => (Vector4)Design.Hex(hex);

        /// <summary>Cut this place's sheets (nothing to do when they are the ones already lying there).</summary>
        public static Material Lay(PaperPlace p)
        {
            if (!Ready) return null;
            material.SetVector("_Rect", new Vector4(Area.x, Area.y, Area.width, Area.height));
            material.SetVector("_Mid", new Vector4(Middle.x, Middle.y, Squash, Level));
            material.SetFloat("_Style", p.Style);
            material.SetFloat("_Seed", p.Seed);
            var sheets = new Vector4[10];
            for (int i = 0; i < 10; i++) sheets[i] = Rgb(p.Sheets[Mathf.Min(i, p.Sheets.Length - 1)]);
            material.SetVectorArray("_Sheets", sheets);
            material.SetVector("_Edge", Rgb(p.Edge));
            material.SetVector("_Dark", Rgb(p.Dark));
            material.SetVector("_Look", p.Look);
            var under = Rgb(p.Under);
            under.w = 1;
            material.SetVector("_Under", under);
            PaperLight.Place(Middle, p.Reach, Squash, Design.Hex(p.Sun), p.Strength, p.Dusk);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(p.Figure.r, p.Figure.g, p.Figure.b, 1));
            if (relief == null)
            {
                relief = new RenderTexture((int)Area.width, (int)Area.height, 0, RenderTextureFormat.RGFloat, RenderTextureReadWrite.Linear)
                { name = "paper relief", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                baked = null;
            }
            if (baked != p || !relief.IsCreated())
            {
                relief.Create();
                var before = RenderTexture.active;
                Graphics.Blit(null, relief, material, 0);
                RenderTexture.active = before;
                baked = p;
            }
            material.SetTexture(ReliefId, relief);
            return material;
        }

        /// <summary>The screen's px for one design px now: the edges are as soft as one pixel at any zoom.</summary>
        public static void Zoom(float pxPerDesign)
        {
            if (material == null) return;
            material.SetFloat(ZoomId, pxPerDesign);
            // The card lost it (a driver restart): cut it again.
            if (relief != null && !relief.IsCreated() && baked != null) { var p = baked; baked = null; Lay(p); }
        }

        /// <summary>The quad the floor is drawn on, in world units.</summary>
        public static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "paper floor", hideFlags = HideFlags.DontSave };
            quad.vertices = new[] { Design.World(Area.xMin, Area.yMin), Design.World(Area.xMax, Area.yMin), Design.World(Area.xMax, Area.yMax), Design.World(Area.xMin, Area.yMax) };
            quad.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>A picture of the floor alone, for the workshop (no game running): `view` is centre x, y and zoom.</summary>
        public static void Shot(PaperPlace p, string path, int w, int h, Vector3 view)
        {
            var m = Lay(p);
            if (m == null) return;
            PaperLight.Step(0);
            m.SetFloat(ZoomId, w / (1280 / view.z));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            GL.PushMatrix();
            var c = Design.World(view.x, view.y);
            float hw = 640 / view.z / 100, hh = 360 / view.z / 100;
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(c.x - hw, c.x + hw, c.y - hh, c.y + hh, -10, 10));
            GL.modelview = Matrix4x4.identity;
            GL.Clear(true, true, Color.black);
            m.SetPass(1);
            Graphics.DrawMeshNow(Quad(), Matrix4x4.identity);
            GL.PopMatrix();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false, true);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
