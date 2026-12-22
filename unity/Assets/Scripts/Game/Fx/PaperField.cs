using UnityEngine;
using UnityEngine.Rendering;

namespace Drakepg
{
    /// <summary>How a paper place looks from above at an angle: its sheets' colours, its light and what stands on it.</summary>
    public sealed class FieldLook
    {
        /// <summary>The road the monsters come down.</summary>
        public long Road;
        /// <summary>The cut's sheets from the lowest (nearest the light) up to the one under the road: five. Only the lowest is
        /// bright: the fight is on the road, and a cut that glows all over pulls the eye off it.</summary>
        public long[] Deep;
        /// <summary>The sheets that fall away in front, from the ground far below up: six.</summary>
        public long[] Drop;
        /// <summary>The sheets that rise behind, from the lowest up: four.</summary>
        public long[] Hill;
        public long Edge = 0xfff0cc, Sun = 0xfff0d2, Dark = 0x4a3648, Under = 0xffeeb4;
        /// <summary>What a figure's own colours are multiplied by in full light and far out.</summary>
        public Color Figure = new Color(1.1f, 1.05f, .97f), Dusk = new Color(.80f, .72f, .78f);
        public float Reach = 820, Strength = .8f;
        /// <summary>Card thickness, shadow length, shadow depth, lip strength.</summary>
        public Vector4 Look = new Vector4(8, 40, .6f, .9f);
        public PaperStand[] Stands = new PaperStand[0];
    }

    /// <summary>
    /// The floor of a fight seen from above at an angle (2026-12-22, his "maybe even an isometric view", Resources/Fx/
    /// PaperField.shader): two roads round a deep cut with the light in it, from the far gate at the top to the landing where
    /// the masks hang. Baked once a floor into three textures, drawn by one quad. All in stage px; "floor px" are the same
    /// px measured on the floor itself, which lies `Flat` as deep as it is wide on the screen.
    /// </summary>
    public static class PaperField
    {
        /// <summary>The part of the stage it covers: the frame and a margin for a kick of the camera.</summary>
        public static readonly Rect Area = new Rect(-340, -380, 2280, 1360);
        /// <summary>The middle of the landing.</summary>
        public static Vector2 Landing = new Vector2(800, 490);
        /// <summary>How brightly the landing is lit of itself, 0 to 1.</summary>
        public static float Pool = .92f;
        /// <summary>The square the roads run round (floor px), the roads' width, its corners' radius, the landing's radius.</summary>
        public static float Side = 1090, Road = 200, Corner = 262, Round = 228, Flat = .385f;
        /// <summary>How far up both roads the light reaches (floor px from the landing's middle, on their far legs): behind it
        /// they lie in the dark, and a dashed cut across each road says where it ends. 0: light everywhere.</summary>
        public static float Ends;
        /// <summary>How much of the light is left behind that line, and what a figure's own colours are multiplied by there.</summary>
        public static float Left = .16f;
        public static Color Shaded = new Color(.62f, .58f, .74f);
        /// <summary>How much lower or higher each sheet lies, in stage px: in the cut and in front, and the four behind.</summary>
        public static float Step = 21;
        public static float[] Rise = { 24, 58, 100, 150 };

        static Material material;
        static readonly RenderTexture[] sheets = new RenderTexture[3];
        static Mesh quad;
        static int bakedStyle = -1;
        static float bakedSeed, bakedEnds;
        static readonly int ZoomId = Shader.PropertyToID("_Zoom"), WhichId = Shader.PropertyToID("_Which");
        static readonly int[] SheetIds = { Shader.PropertyToID("_SheetsA"), Shader.PropertyToID("_SheetsB"), Shader.PropertyToID("_SheetsC") };

        public static readonly FieldLook Wood = new FieldLook
        {
            Road = 0xc8894c,
            Deep = new long[] { 0xf8ce80, 0xd09a54, 0xac7040, 0x8f5638, 0x7c4836 },
            Drop = new long[] { 0x0e1626, 0x142034, 0x1b3040, 0x27463f, 0x466040, 0x84803f },
            Hill = new long[] { 0x6f7a3c, 0x3f6242, 0x274746, 0x1a2f40 },
            Stands = new[]
            {
                new PaperStand("stand_wood_tree2", 96, -196, 330, dark: .30f), new PaperStand("stand_wood_tree2", 1512, -200, 340, true, dark: .30f),
                new PaperStand("stand_wood_tree1", 372, -188, 300, dark: .22f), new PaperStand("stand_wood_tree1", 1236, -190, 290, true, dark: .22f),
                new PaperStand("stand_wood_tree1", -118, -58, 420, true, dark: .12f), new PaperStand("stand_wood_tree1", 1722, -62, 430, dark: .12f),
                new PaperStand("stand_wood_fern", 214, -92, 104, dark: .06f), new PaperStand("stand_wood_fern", 1398, -96, 98, true, dark: .06f),
                new PaperStand("stand_wood_caps", -52, 62, 88), new PaperStand("stand_wood_bramble", 1662, 58, 84, dark: .06f),
                new PaperStand("stand_wood_gate", 800, -84, 214),
                new PaperStand("stand_wood_fern", -214, 640, 330, near: true, dark: .5f), new PaperStand("stand_wood_bramble", 1838, 640, 270, near: true, dark: .5f)
            }
        }, Fen = new FieldLook
        {
            Road = 0x679d76,
            Deep = new long[] { 0xe6eea6, 0x9fc684, 0x64a07c, 0x43806f, 0x326c68 },
            Drop = new long[] { 0x0a1822, 0x0e2430, 0x123442, 0x184853, 0x276163, 0x44806f },
            Hill = new long[] { 0x3f7c69, 0x275f63, 0x1b4553, 0x153242 },
            Edge = 0xfbf6da, Sun = 0xfff6cf, Dark = 0x24404a, Under = 0xf4ffc0,
            Figure = new Color(1.1f, 1.08f, .98f), Dusk = new Color(.68f, .80f, .82f),
            Stands = new[]
            {
                new PaperStand("stand_fen_willow", 110, -194, 360, dark: .22f), new PaperStand("stand_fen_willow", 1498, -198, 350, true, dark: .22f),
                new PaperStand("stand_fen_reeds", 392, -184, 210, dark: .16f), new PaperStand("stand_fen_reeds", 1212, -188, 220, true, dark: .16f),
                new PaperStand("stand_fen_willow", -128, -56, 440, true, dark: .08f), new PaperStand("stand_fen_willow", 1730, -60, 430, dark: .08f),
                new PaperStand("stand_fen_caps", 226, -92, 120, dark: .06f), new PaperStand("stand_fen_caps", 1384, -96, 112, true, dark: .06f),
                new PaperStand("stand_fen_lily", -60, 66, 54), new PaperStand("stand_fen_lily", 1668, 62, 54, true),
                new PaperStand("stand_fen_gate", 800, -84, 214),
                new PaperStand("stand_fen_reeds", -206, 660, 380, near: true, dark: .5f), new PaperStand("stand_fen_reeds", 1832, 660, 360, true, near: true, dark: .5f)
            }
        }, Storm = new FieldLook
        {
            Road = 0x8079a0,
            Deep = new long[] { 0xf8d684, 0xc4865a, 0x865a62, 0x60486c, 0x554878 },
            Drop = new long[] { 0x0b0f22, 0x121831, 0x1a2244, 0x282f5a, 0x3f4175, 0x61598f },
            Hill = new long[] { 0x555f8f, 0x3a4774, 0x293459, 0x1b2344 },
            Edge = 0xf6efff, Sun = 0xfff0c8, Dark = 0x2c2c50, Under = 0xfff7a4,
            Figure = new Color(1.1f, 1.07f, 1f), Dusk = new Color(.74f, .76f, .90f),
            Stands = new[]
            {
                new PaperStand("stand_storm_pillar", 120, -194, 330, dark: .22f), new PaperStand("stand_storm_pillar", 1492, -198, 340, true, dark: .22f),
                new PaperStand("stand_storm_tree", 382, -186, 260, dark: .20f), new PaperStand("stand_storm_tree", 1224, -188, 270, true, dark: .20f),
                new PaperStand("stand_storm_snake", -116, -54, 390, dark: .08f), new PaperStand("stand_storm_snake", 1722, -58, 390, true, dark: .08f),
                new PaperStand("stand_storm_pillar", 222, -92, 150, true, dark: .06f), new PaperStand("stand_storm_pillar", 1392, -96, 130, dark: .06f),
                new PaperStand("stand_storm_gate", 800, -84, 214),
                new PaperStand("stand_storm_tree", -214, 690, 470, near: true, dark: .55f), new PaperStand("stand_storm_pillar", 1830, 700, 430, near: true, dark: .5f)
            }
        }, Frost = new FieldLook
        {
            Road = 0xa9c9e2,
            Deep = new long[] { 0xf4fbff, 0xb4d8ee, 0x7fb2dc, 0x5590c8, 0x3f78b6 },
            Drop = new long[] { 0x0a1230, 0x101c44, 0x182c5e, 0x254684, 0x3d6cae, 0x6b9ccf },
            Hill = new long[] { 0x78a6d4, 0x4c79b7, 0x305594, 0x203c6e },
            Edge = 0xffffff, Sun = 0xfff8ee, Dark = 0x35487a, Under = 0xe6fbff,
            Figure = new Color(1.06f, 1.05f, 1.02f), Dusk = new Color(.72f, .80f, .94f),
            Stands = new[]
            {
                new PaperStand("stand_frost_pine", 100, -194, 350, dark: .22f), new PaperStand("stand_frost_pine", 1508, -198, 360, true, dark: .22f),
                new PaperStand("stand_frost_pine", 372, -186, 280, true, dark: .18f), new PaperStand("stand_frost_pine", 1236, -188, 270, dark: .18f),
                new PaperStand("stand_frost_arch", -124, -52, 360, dark: .08f), new PaperStand("stand_frost_arch", 1728, -56, 360, true, dark: .08f),
                new PaperStand("stand_frost_ice", 216, -92, 126, dark: .04f), new PaperStand("stand_frost_ice", 1396, -96, 116, true, dark: .04f),
                new PaperStand("stand_frost_ice", -58, 64, 84, true), new PaperStand("stand_frost_ice", 1664, 60, 80),
                new PaperStand("stand_frost_gate", 800, -84, 214),
                new PaperStand("stand_frost_ice", -206, 660, 320, near: true, dark: .42f), new PaperStand("stand_frost_pine", 1836, 700, 460, near: true, dark: .5f)
            }
        };

        /// <summary>The look of a place in this view.</summary>
        public static FieldLook Of(PaperPlace p) => p.Style == 1 ? Fen : p.Style == 2 ? Storm : p.Style == 3 ? Frost : Wood;

        /// <summary>True when the graphics card can draw it.</summary>
        public static bool Ready
        {
            get
            {
                if (material != null) return true;
                var shader = Resources.Load<Shader>("Fx/PaperField");
                if (shader == null || !shader.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return false;
                material = new Material(shader) { name = "paper field", hideFlags = HideFlags.DontSave };
                return true;
            }
        }

        static Vector4 Rgb(long hex) => (Vector4)Design.Hex(hex);

        /// <summary>The middle of the cut, where the light is.</summary>
        public static Vector2 Pit => Landing - new Vector2(0, Side * .7071f * Flat);

        /// <summary>Cut this place's sheets (nothing to do when they are the ones already lying there).</summary>
        public static Material Lay(PaperPlace p)
        {
            if (!Ready) return null;
            var look = Of(p);
            material.SetVector("_Rect", new Vector4(Area.x, Area.y, Area.width, Area.height));
            material.SetVector("_Field", new Vector4(Landing.x, Landing.y, Side, Flat));
            material.SetVector("_Way", new Vector4(Road, Corner, Round, Pool));
            material.SetFloat("_Style", p.Style);
            material.SetFloat("_Seed", p.Seed);
            var deep = new Vector4[7];
            var drop = new Vector4[7];
            var hill = new Vector4[11];
            var lift = new float[11];
            for (int i = 0; i < 7; i++)
            {
                deep[i] = Rgb(i == 6 ? look.Road : look.Deep[Mathf.Clamp(i - 1, 0, 4)]);
                drop[i] = Rgb(i == 6 ? look.Road : look.Drop[i]);
                lift[i] = (i - 6) * Step;
            }
            for (int i = 0; i < 11; i++) hill[i] = Rgb(i < 7 ? look.Road : look.Hill[i - 7]);
            for (int i = 0; i < 4; i++) lift[7 + i] = Rise[i];
            material.SetVectorArray("_Deep", deep);
            material.SetVectorArray("_Drop", drop);
            material.SetVectorArray("_Hill", hill);
            material.SetFloatArray("_Lift", lift);
            material.SetVector("_Edge", Rgb(look.Edge));
            material.SetVector("_Dark", Rgb(look.Dark));
            material.SetVector("_Look", look.Look);
            var under = Rgb(look.Under);
            under.w = 1;
            material.SetVector("_Under", under);
            PaperLight.Place(Pit, look.Reach, Flat, Design.Hex(look.Sun), look.Strength, look.Dusk);
            // From the way along the road to the way up its far leg.
            float up = Ends > 0 ? Ends - Side + Corner * (3 - Mathf.PI * .75f) : 0;
            PaperLight.Dark(Landing, up, Shaded, Left);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(look.Figure.r, look.Figure.g, look.Figure.b, 1));
            Bake(p.Style, p.Seed);
            return material;
        }

        /// <summary>Forget the sheets lying there (the workshop changed a measure).</summary>
        public static void Lift() => bakedStyle = -1;

        static void Bake(int style, float seed)
        {
            bool ready = bakedStyle == style && bakedSeed == seed && bakedEnds == Ends;
            for (int i = 0; i < 3; i++)
            {
                if (sheets[i] == null)
                {
                    sheets[i] = new RenderTexture((int)Area.width, (int)Area.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                    { name = "paper sheets " + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                    ready = false;
                }
                if (!sheets[i].IsCreated()) { sheets[i].Create(); ready = false; }
            }
            if (!ready)
            {
                var before = RenderTexture.active;
                for (int i = 0; i < 3; i++)
                {
                    material.SetFloat(WhichId, i);
                    Graphics.Blit(null, sheets[i], material, 0);
                }
                RenderTexture.active = before;
                bakedStyle = style;
                bakedSeed = seed;
                bakedEnds = Ends;
            }
            for (int i = 0; i < 3; i++) material.SetTexture(SheetIds[i], sheets[i]);
        }

        /// <summary>The screen's px for one stage px now: the edges are as soft as one pixel at any size.</summary>
        public static void Zoom(float pxPerStage)
        {
            if (material == null) return;
            material.SetFloat(ZoomId, pxPerStage);
            // The card lost them (a driver restart): cut them again.
            if (bakedStyle >= 0 && sheets[0] != null && !sheets[0].IsCreated()) { int s = bakedStyle; bakedStyle = -1; Bake(s, bakedSeed); }
        }

        /// <summary>The quad the floor is drawn on, in world units.</summary>
        public static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "paper field", hideFlags = HideFlags.DontSave };
            quad.vertices = new[] { Design.World(Area.xMin, Area.yMin), Design.World(Area.xMax, Area.yMin), Design.World(Area.xMax, Area.yMax), Design.World(Area.xMin, Area.yMax) };
            quad.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }

        // --- The roads ---

        /// <summary>One road's length from the landing's middle to the gate, in floor px.</summary>
        public static float Long => 2 * Side - (4 - Mathf.PI) * Corner;

        /// <summary>A spot on a road, in stage px: `s` floor px from the landing along its middle line, `across` floor px out from it
        /// (under 0: toward the cut); `side` 1 the right road, -1 the left. Past the gate the way goes straight on up.</summary>
        public static Vector2 At(float s, float across, int side)
        {
            float r = Corner, leg = Side - 2 * r, half = r * Mathf.PI / 4, quarter = half * 2;
            Vector2 p, n;
            if (s < 0) { p = Turn(new Vector2(r, r), r, -135, out n); p += n * -s; n = new Vector2(.7071f, -.7071f); }
            else if (s < half) p = Turn(new Vector2(r, r), r, -135 + s / r * Mathf.Rad2Deg, out n);
            else if (s < half + leg) { p = new Vector2(r + s - half, 0); n = new Vector2(0, -1); }
            else if (s < half + leg + quarter) p = Turn(new Vector2(Side - r, r), r, -90 + (s - half - leg) / r * Mathf.Rad2Deg, out n);
            else if (s < half + leg + quarter + leg) { p = new Vector2(Side, r + s - half - leg - quarter); n = new Vector2(1, 0); }
            else
            {
                float on = s - (half + leg + quarter + leg), to = Mathf.Min(on, half);
                p = Turn(new Vector2(Side - r, Side - r), r, to / r * Mathf.Rad2Deg, out n);
                if (on > half) { p += n * (on - half); n = new Vector2(.7071f, -.7071f); }
            }
            p += n * across;
            // From the square's own ways to the floor (x right, y toward the eye), then to the stage.
            float x = (p.x - p.y) * .7071f, y = -(p.x + p.y) * .7071f;
            return Landing + new Vector2(side < 0 ? -x : x, y * Flat);
        }

        static Vector2 Turn(Vector2 c, float r, float degrees, out Vector2 n)
        {
            float a = degrees * Mathf.Deg2Rad;
            n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return c + n * r;
        }

        /// <summary>A picture of the floor alone, for the workshop (no game running): `view` is centre x, y and zoom.</summary>
        public static void Shot(PaperPlace p, string path, int w, int h, Vector3 view)
        {
            var m = Lay(p);
            if (m == null) return;
            PaperLight.Step(0);
            m.SetFloat(ZoomId, w / (1280 / view.z));
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            rt.Create();
            var c = Design.World(view.x, view.y);
            float hw = 640 / view.z / 100, hh = 360 / view.z / 100;
            var cmd = new CommandBuffer();
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(true, true, Color.black);
            cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(-c.x, -c.y, -10)), Matrix4x4.Ortho(-hw, hw, -hh, hh, .1f, 100));
            cmd.DrawMesh(Quad(), Matrix4x4.identity, m, 0, 1);
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false, true);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = before;
            rt.Release();
            Object.DestroyImmediate(rt);
            System.IO.File.WriteAllBytes(path, tex.EncodeToJPG(92));
            Object.DestroyImmediate(tex);
        }
    }
}
