using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The masks room's place and its paper. The place is the Spire's foot (its two picture layers, the far hills and the
    // town with the tower) put together once into one picture with the tower moved to the right, the town fading into the
    // forest on the left and the square carried on to the bottom. It sits on the "Stage" layer with the stands' stone
    // plinths, so the paper shader shows it only where it has been painted, in the picked climb's ink, exactly as a
    // climb floor is drawn (Fx/MaskClimbPaper.cs). The room's sheet is its own: its own mask, quad and materials.
    public sealed partial class MaskClimbRoom
    {
        // --- The place, put together once a session ---

        const int PlaceW = 1920, PlaceH = 1080;
        // Where the town picture (1280 x 720 at 1x) goes: its scale and its top-left in design px.
        const float TownScale = .8f, TownX = 614, TownY = -117;
        // The far hills: full width, lifted so their forest stands behind the town's wall.
        const float FarY = -270;
        // The row of the town picture (1x) where the square starts, and the town's own left edge, faded into the forest.
        const float SquareTop = 580, FadeFrom = 0, FadeTo = 110;
        static Sprite placeSprite;
        internal static Task<Color32[]> placeJob;

        // The square's back edge and the tower's sides, in design px (TownX/TownY applied to the picture).
        const float WallFoot = 345, TowerLeft = 1010, TowerRight = 1254;

        internal static void StartPlace()
        {
            if (placeSprite != null || placeJob != null) return;
            var town = Art.Get("scene_spire_foot_town");
            var far = Art.Get("scene_spire_foot_far");
            if (town == null || far == null) return;
            var (tp, tw, th, tr) = Pixels(town);
            var (fp, fw, fh, fr) = Pixels(far);
            placeJob = Task.Run(() => Compose(tp, tw, th, tr, fp, fw, fh, fr));
        }

        /// <summary>The place's picture once it is ready (one frame after the job ends).</summary>
        internal static Sprite Place()
        {
            if (placeSprite != null) return placeSprite;
            if (placeJob == null || !placeJob.IsCompleted) return null;
            var job = placeJob;
            placeJob = null;
            if (job.IsFaulted) { Debug.LogWarning("Masks room: the place failed: " + job.Exception?.GetBaseException().Message); return null; }
            var tex = new Texture2D(PlaceW, PlaceH, TextureFormat.RGBA32, false)
            { name = "masks room place", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(job.Result);
            tex.Apply(false, true);
            placeSprite = Sprite.Create(tex, new Rect(0, 0, PlaceW, PlaceH), new Vector2(.5f, .5f), PlaceW / (Design.Width / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            placeSprite.hideFlags = HideFlags.DontSave;
            return placeSprite;
        }

        /// <summary>A picture's pixels at half its texture's size (the art is not readable): the copy, its size, its rect.</summary>
        static (Color32[] px, int w, int h, Rect rect) Pixels(Sprite s)
        {
            var src = s.texture;
            int w = src.width / 2, h = src.height / 2;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            var r = s.textureRect;
            return (px, w, h, new Rect(r.x * .5f, r.y * .5f, r.width * .5f, r.height * .5f));
        }

        static Color Sample(Color32[] px, int w, int h, Rect r, float x1, float y1)
        {
            // x1, y1: the picture's 1x design px (1280 x 720, y down).
            float fx = r.x + x1 / 1280f * r.width - .5f, fy = r.y + (1 - y1 / 720f) * r.height - .5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, w - 2), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, h - 2);
            float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
            Color a = px[y0 * w + x0], b = px[y0 * w + x0 + 1], c = px[(y0 + 1) * w + x0], d = px[(y0 + 1) * w + x0 + 1];
            return Color.Lerp(Color.Lerp(a, b, tx), Color.Lerp(c, d, tx), ty);
        }

        // Where the square's first row lands on the screen.
        const float SquareFoot = SquareTop * TownScale + TownY;

        static Color32[] Compose(Color32[] town, int tw, int th, Rect tr, Color32[] far, int fw, int fh, Rect fr)
        {
            var outPx = new Color32[PlaceW * PlaceH];
            float k = Design.Width / (float)PlaceW;
            for (int py = 0; py < PlaceH; py++)
            {
                float Y = (PlaceH - 1 - py + .5f) * k;
                for (int px = 0; px < PlaceW; px++)
                {
                    float X = (px + .5f) * k;
                    float ix = (X - TownX) / TownScale, iy = (Y - TownY) / TownScale;
                    Color c;
                    if (iy >= SquareTop)
                    {
                        // The square: its own rows drawn out in depth to the bottom of the screen, nearer stones
                        // bigger, the full width of the picture (never mirrored, so no seam shows on paper).
                        float depth = Mathf.Clamp01((Y - SquareFoot) / (Design.Height - SquareFoot));
                        float row = SquareTop + 139 * Mathf.Pow(depth, .8f);
                        float zoom = Mathf.Lerp(1, .62f, depth);
                        c = Sample(town, tw, th, tr, Mathf.Clamp(640 + (X - 640) * zoom, 0, 1279), row);
                        c.a = 1;
                    }
                    else
                    {
                        c = Sample(far, fw, fh, fr, Mathf.Clamp(X, 0, 1279), Mathf.Clamp(Y - FarY, 0, 719));
                        c.a = 1;
                        if (ix >= 0 && ix < 1280 && iy >= 0)
                        {
                            var t = Sample(town, tw, th, tr, ix, iy);
                            float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeFrom, FadeTo, ix));
                            float a = t.a * fade;
                            c = new Color(Mathf.Lerp(c.r, t.r, a), Mathf.Lerp(c.g, t.g, a), Mathf.Lerp(c.b, t.b, a), 1);
                        }
                    }
                    outPx[py * PlaceW + px] = c;
                }
            }
            return outPx;
        }

        // --- The stands' stone plinths (drawn once, a picture for the paper to wash) ---

        static Sprite plinthSprite;
        const float PlinthW = 70, PlinthH = 76;

        static Sprite Plinth()
        {
            if (plinthSprite != null) return plinthSprite;
            const int W = 140, H = 152;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true)
            { name = "room plinth", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[W * H];
            float Edge(float d) => Mathf.Clamp01(d / 1.4f + .5f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // u across -1..1, v down 0..1 (y up in the texture).
                    float u = (x + .5f) / W * 2 - 1, v = 1 - (y + .5f) / H;
                    float ax = Mathf.Abs(u) * W * .5f, vy = v * H;
                    float a = 0, shade = 0;
                    // The base slab.
                    if (vy > 124) { float d = Mathf.Min(66 - ax, Mathf.Min(vy - 124, 151 - vy)); a = Edge(d); shade = vy < 129 ? .78f : .5f + .1f * (1 - Mathf.Abs(u)); }
                    // The column, a little wider at the foot, lit from the left.
                    float half = Mathf.Lerp(26, 30, Mathf.InverseLerp(40, 124, vy));
                    if (vy > 34 && vy <= 126)
                    {
                        float d = Mathf.Min(half - ax, Mathf.Min(vy - 34, 126 - vy + 3));
                        float ca = Edge(d);
                        if (ca > a)
                        {
                            a = ca;
                            shade = Mathf.Lerp(.82f, .38f, (u + 1) * .5f);
                            // Two grooves.
                            if (Mathf.Abs(vy - 58) < 1.5f || Mathf.Abs(vy - 104) < 1.5f) shade *= .62f;
                        }
                    }
                    // The cap and its top face.
                    if (vy > 12 && vy <= 38)
                    {
                        float d = Mathf.Min(40 - ax, Mathf.Min(vy - 12, 38 - vy));
                        float ca = Edge(d);
                        if (ca > a || vy < 34) { a = Mathf.Max(a, ca); shade = vy < 24 ? .92f : vy > 34 ? .45f : .7f; }
                    }
                    px[y * W + x] = new Color(shade, shade * .98f, shade * .94f, a);
                }
            tex.SetPixels(px);
            tex.Apply(true, true);
            plinthSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 0), W / (PlinthW / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            plinthSprite.hideFlags = HideFlags.DontSave;
            return plinthSprite;
        }

        // --- The sheet: blank paper, painted in where the brush has been ---

        struct Stroke
        {
            public Vector2 At;
            public float Length, Width, Angle, Delay, Duration, Age, Progress, Strength, Seed;
            public int Kind, Channel;
        }

        sealed class Fleck { public SpriteRenderer R; public Vector2 P, V; public float Age, Life, Spin, Alpha; public bool Live; }

        static Material sheetPaper, sheetBrush;
        static Sprite dot, scrap, feather;
        const int MaskW = 2048, MaskH = 1152, FleckCap = 22;
        RenderTexture paint;
        MeshRenderer sheet;
        Transform stage;
        SpriteRenderer place;
        Vector4 maskRect;
        readonly List<Stroke> strokes = new List<Stroke>(), ready = new List<Stroke>();
        readonly System.Random paperRandom = new System.Random(20261221);
        readonly Vector2[] recent = new Vector2[48], recentAx = new Vector2[48], recentAy = new Vector2[48];
        int recentCount, recentNext;
        readonly List<Fleck> flecks = new List<Fleck>();
        float fleckClock;
        bool brushed;
        float clock;
        // The climb's inks on the sheet, eased from one climb's to the next when another is picked.
        MaskClimbScreen.Inks inkNow, inkFrom, inkTo;
        float inkT = 1;

        float Rand(float a, float b) => a + (float)paperRandom.NextDouble() * (b - a);

        void MakeSheet()
        {
            stage = new GameObject("Room stage").transform;
            stage.SetParent(World, false);
            var go = new GameObject("place");
            go.transform.SetParent(stage, false);
            place = go.AddComponent<SpriteRenderer>();
            place.sortingLayerID = SortingLayer.NameToID("Stage");
            place.sortingOrder = -32000;
            place.transform.position = Design.World(640, 360, 5);
            MaskClimbScreen.PaperBits(out dot, out scrap, out feather);
            inkNow = inkFrom = inkTo = MaskClimbScreen.InksOf(tier);
            if (Town)
            {
                MakeTown();
                MakeFlecks();
                return;
            }
            StartPlace();
            if (sheetPaper == null)
            {
                var b = Resources.Load<Shader>("Fx/ClimbBrush");
                var p = Resources.Load<Shader>("Fx/ClimbPaper");
                if (b == null || p == null || !b.isSupported || !p.isSupported) { Debug.LogWarning("Masks room: the paper shaders are missing."); return; }
                sheetBrush = new Material(b) { name = "room brush", hideFlags = HideFlags.DontSave };
                sheetPaper = new Material(p) { name = "room paper", hideFlags = HideFlags.DontSave };
            }
            paint = new RenderTexture(MaskW, MaskH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            { name = "room paint mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave };
            paint.Create();
            var q = new GameObject("paper sheet");
            q.transform.SetParent(stage, false);
            var mesh = new Mesh { name = "room sheet", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            q.AddComponent<MeshFilter>().sharedMesh = mesh;
            sheet = q.AddComponent<MeshRenderer>();
            sheet.sharedMaterial = sheetPaper;
            sheet.sortingLayerID = SortingLayer.NameToID("Default");
            sheet.sortingOrder = -32768;
            float w = 1280 * 1.1f, h = 720 * 1.1f;
            maskRect = new Vector4(640 - w * .5f, 360 - h * .5f, w, h);
            q.transform.position = Design.World(640, 360);
            q.transform.localScale = new Vector3(w * 1.2f, h * 1.2f, 1) / Design.PixelsPerUnit;
            sheetPaper.SetTexture("_Mask", paint);
            sheetPaper.SetVector("_MaskRect", maskRect);
            sheetPaper.SetFloat("_Zoom", 1.5f);
            // The place is a bright painting, not a climb's dark-baked room: its own levels on the ramp.
            sheetPaper.SetFloat("_Lo", .2f);
            sheetPaper.SetFloat("_Hi", .95f);
            sheetPaper.SetFloat("_EdgeGain", 7f);
            MakeFlecks();
            ClearSheet();
            ApplyInks();
        }

        void MakeFlecks()
        {
            for (int i = 0; i < FleckCap; i++)
            {
                var f = new GameObject("paper fleck");
                f.transform.SetParent(stage, false);
                var r = f.AddComponent<SpriteRenderer>();
                r.sortingOrder = -29000;
                r.enabled = false;
                flecks.Add(new Fleck { R = r });
            }
        }

        void ApplyInks()
        {
            if (sheetPaper == null) return;
            sheetPaper.SetColor("_Sepia", inkNow.Dark);
            sheetPaper.SetColor("_Ochre", inkNow.Low);
            sheetPaper.SetColor("_Gold", inkNow.High);
            sheetPaper.SetColor("_Pale", inkNow.Pale);
            sheetPaper.SetColor("_Ink", inkNow.Ink);
        }

        /// <summary>Another climb picked: the whole painted place eases into its ink.</summary>
        void InkTo(int t)
        {
            inkFrom = inkNow;
            inkTo = MaskClimbScreen.InksOf(t);
            inkT = 0;
        }

        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

        void StepInks(float dt)
        {
            if (inkT >= 1) return;
            inkT = Mathf.Min(1, inkT + dt / .45f);
            float e = inkT * inkT * (3 - 2 * inkT);
            inkNow = new MaskClimbScreen.Inks
            {
                Dark = Mix(inkFrom.Dark, inkTo.Dark, e), Low = Mix(inkFrom.Low, inkTo.Low, e), High = Mix(inkFrom.High, inkTo.High, e),
                Pale = Mix(inkFrom.Pale, inkTo.Pale, e), Ink = Mix(inkFrom.Ink, inkTo.Ink, e), Accent = Mix(inkFrom.Accent, inkTo.Accent, e)
            };
            ApplyInks();
            InkWords();
        }

        void ClearSheet()
        {
            if (paint == null) return;
            var before = RenderTexture.active;
            RenderTexture.active = paint;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = before;
            strokes.Clear();
            ready.Clear();
            recentCount = recentNext = 0;
            foreach (var f in flecks) { f.Live = false; f.R.enabled = false; }
        }

        /// <summary>A patch painted with strokes sweeping out from the middle over `time` seconds (the fight's Bloom).</summary>
        void Bloom(Vector2 c, float radius, float time, int count, float delay)
        {
            Add(1, c, radius * 1.15f, radius * 1.15f, Rand(0, 360), delay, time * .15f, 1);
            for (int i = 0; i < count; i++)
            {
                float k = (i + 1f) / count;
                float a = Rand(0, Mathf.PI * 2);
                float r = radius * Mathf.Lerp(.2f, .8f, k);
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                bool across = k < .3f && i % 3 == 0;
                float turn = across ? Rand(-25, 25) : 90 + Rand(-22, 22);
                float len = radius * (across ? Rand(.45f, .7f) : Rand(.7f, 1.05f));
                Add(0, at, len, radius * Rand(.3f, .42f), a * Mathf.Rad2Deg + turn, delay + time * .8f * k + Rand(0, .05f), time * Rand(.18f, .3f), 1);
            }
        }

        /// <summary>One long sweep of the brush from `a` to `b`, `width` wide.</summary>
        void Sweep(Vector2 a, Vector2 b, float width, float delay, float time)
        {
            var d = b - a;
            Add(0, (a + b) * .5f, d.magnitude, width, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, delay, time, 1);
        }

        void Add(int kind, Vector2 at, float length, float width, float angle, float delay, float duration, float strength, int channel = 0)
        {
            strokes.Add(new Stroke { Kind = kind, At = at, Length = length, Width = width, Angle = angle, Delay = delay,
                Duration = duration, Strength = strength, Channel = channel, Seed = Rand(0, 1) });
        }

        void StepSheet(float dt)
        {
            if (Town)
            {
                clock += dt;
                if (!brushed) { brushed = true; brushAt = clock - .1f; }
                StepInks(dt);
                StepTown(dt);
                StepFlecks(dt);
                return;
            }
            if (sheetPaper == null || paint == null) return;
            clock += dt;
            if (place.sprite == null)
            {
                var s = Place();
                if (s != null)
                {
                    place.sprite = s;
                    // The picture is the design area; the sprite's ppu already sizes it.
                }
            }
            // The place's picture comes from a job; without the art the room is brushed in on bare paper all the same.
            if (!brushed && clock > .22f && (place.sprite != null || placeJob == null)) { brushed = true; BrushIn(); }
            sheetPaper.SetFloat("_Boil", Mathf.Floor(Time.unscaledTime * 8));
            StepInks(dt);
            for (int i = strokes.Count - 1; i >= 0; i--)
            {
                var s = strokes[i];
                s.Age += dt;
                if (s.Age < s.Delay) { strokes[i] = s; continue; }
                s.Progress = s.Duration <= 0 ? 1 : Mathf.Clamp01((s.Age - s.Delay) / s.Duration);
                ready.Add(s);
                if (s.Progress >= 1)
                {
                    if (s.Channel == 0) Remember(s);
                    strokes.RemoveAt(i);
                }
                else strokes[i] = s;
            }
            DrawStamps();
            StepFlecks(dt);
        }

        void Remember(Stroke s)
        {
            float rad = s.Angle * Mathf.Deg2Rad;
            recent[recentNext] = s.At;
            recentAx[recentNext] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (s.Length * .5f);
            recentAy[recentNext] = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * (s.Width * .5f);
            recentNext = (recentNext + 1) % recent.Length;
            recentCount = Mathf.Min(recentCount + 1, recent.Length);
        }

        void DrawStamps()
        {
            if (ready.Count == 0) return;
            var before = RenderTexture.active;
            RenderTexture.active = paint;
            GL.PushMatrix();
            GL.LoadOrtho();
            sheetBrush.SetPass(0);
            GL.Begin(GL.QUADS);
            foreach (var s in ready)
            {
                float rad = s.Angle * Mathf.Deg2Rad;
                var ax = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (s.Length * .5f);
                var ay = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * (s.Width * .5f);
                if (s.Channel == 0)
                {
                    // The pencil first: the same mark, wider, in B.
                    var bx = ax * ((s.Length + 70) / Mathf.Max(1, s.Length));
                    var by = ay * ((s.Width * 1.5f + 70) / Mathf.Max(1, s.Width));
                    GL.Color(new Color(0, 0, s.Strength, 0));
                    Corner(s, bx, by, -1, -1); Corner(s, bx, by, 1, -1); Corner(s, bx, by, 1, 1); Corner(s, bx, by, -1, 1);
                }
                GL.Color(s.Channel == 0 ? new Color(s.Strength, 0, 0, 0) : new Color(0, s.Strength, 0, 0));
                Corner(s, ax, ay, -1, -1); Corner(s, ax, ay, 1, -1); Corner(s, ax, ay, 1, 1); Corner(s, ax, ay, -1, 1);
            }
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = before;
            ready.Clear();
        }

        void Corner(Stroke s, Vector2 ax, Vector2 ay, float x, float y)
        {
            var p = s.At + ax * x + ay * y;
            GL.MultiTexCoord3(1, s.Progress, s.Seed, s.Kind);
            GL.MultiTexCoord2(2, ax.magnitude * 2 / maskRect.z * MaskW, ay.magnitude * 2 / maskRect.w * MaskH);
            GL.MultiTexCoord2(0, x, y);
            GL.Vertex3((p.x - maskRect.x) / maskRect.z, 1 - (p.y - maskRect.y) / maskRect.w, 0);
        }

        /// <summary>Ink specks, paper scraps and feathers drifting off the painted edge.</summary>
        void StepFlecks(float dt)
        {
            fleckClock -= dt;
            if (fleckClock <= 0 && recentCount > 0)
            {
                fleckClock = Rand(.16f, .34f);
                Fleck f = null;
                foreach (var o in flecks) if (!o.Live) { f = o; break; }
                if (f != null)
                {
                    int k = paperRandom.Next(recentCount);
                    float a = Rand(0, Mathf.PI * 2), edge = Rand(.75f, 1.05f);
                    Launch(f, recent[k] + (recentAx[k] * Mathf.Cos(a) + recentAy[k] * Mathf.Sin(a)) * edge, -1);
                }
            }
            foreach (var f in flecks)
            {
                if (!f.Live) continue;
                f.Age += dt;
                if (f.Age >= f.Life) { f.Live = false; f.R.enabled = false; continue; }
                f.P += f.V * dt;
                f.P.x += Mathf.Sin(f.Age * 1.7f + f.Spin) * 10 * dt;
                f.R.transform.position = Design.World(f.P.x, f.P.y);
                f.R.transform.localRotation *= Quaternion.Euler(0, 0, f.Spin * dt);
                var c = f.R.color;
                c.a = f.Alpha * Mathf.Clamp01(f.Age / .5f) * Mathf.Clamp01((f.Life - f.Age) / .9f);
                f.R.color = c;
            }
        }

        /// <summary>A fleck off `at`: `kind` -1 any (ink, scrap or feather), else an ink speck in that mask's colour.</summary>
        void Launch(Fleck f, Vector2 at, int kind)
        {
            f.P = at;
            f.V = kind >= 0 ? new Vector2(Rand(-60, 60), Rand(-90, -30)) : new Vector2(Rand(-14, 14), Rand(-24, -6));
            f.Age = 0;
            f.Life = kind >= 0 ? Rand(1.2f, 2f) : Rand(2.6f, 4.6f);
            f.Spin = Rand(-60, 60);
            f.Live = true;
            int type = kind >= 0 ? 0 : paperRandom.Next(10);
            float s;
            if (type < 5) { f.R.sprite = dot; f.R.color = kind >= 0 ? Color.Lerp(Design.Hex(ClimbMask.Tints[kind]), Color.black, .3f) : inkNow.Ink; s = Rand(2.5f, kind >= 0 ? 7 : 5) / 64f; f.Alpha = .85f; }
            else if (type < 8) { f.R.sprite = scrap; f.R.color = Design.Hex(0xf6ead0); s = Rand(10, 16) / 48f; f.Alpha = .95f; }
            else { f.R.sprite = feather; f.R.color = inkNow.Dark; s = Rand(18, 28) / 96f; f.Alpha = .8f; }
            f.R.transform.localScale = new Vector3(s, s, 1);
            f.R.transform.localRotation = Quaternion.Euler(0, 0, Rand(0, 360));
            f.R.transform.position = Design.World(at.x, at.y);
            f.R.enabled = true;
        }

        /// <summary>A few specks in a mask's colour where it lands or arrives.</summary>
        void Splash(Vector2 at, int kind, int n)
        {
            foreach (var f in flecks)
            {
                if (n <= 0) break;
                if (f.Live) continue;
                Launch(f, at + new Vector2(Rand(-20, 20), Rand(-16, 16)), kind);
                n--;
            }
        }

        void DropSheet()
        {
            if (paint != null) { paint.Release(); Object.Destroy(paint); paint = null; }
        }
    }
}
