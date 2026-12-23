using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The climb's own title (2026-12-20), the first screen when the project starts: the masks room's painting (the tower
    /// and its town) brushed in on cream paper, the game's name large in ink, the ten masks drifting slowly round it, and
    /// Play (the masks room), Settings and Quit. In the editor (or a -dev build) a small test link clears the first minutes' marks.
    /// </summary>
    public sealed partial class MaskClimbTitle : GameScreen
    {
        /// <summary>The game's name, here only (a working title).</summary>
        public const string GameName = "Mask Climb";

        static Color Cream => ClimbSkin.Sheet;
        static Color Graphite => ClimbSkin.Quiet;
        const float NameX = 470, NameY = 196;

        MaskClimbScreen.Inks ink;
        readonly List<ClimbMask> masks = new List<ClimbMask>();
        Label name;
        ClimbRowDemo row;
        ClimbSettingsPanel settingsPanel;
        float clock;
        bool leaving;

        public override void Enter()
        {
            Saves.SelectMage(false);
            FusedFace.Show((-1, -1));
            // The music starts loading here, in the background; the room loop plays once it has.
            ClimbMusic.Prepare();
            // The small marks and the town's pictures get ready behind the title, so what opens next does not stall.
            ClimbGlyphs.Prepare();
            if (!ClimbSkin.Paper) TownHouse.Preload();
            // Where Play goes straight into a fight, that fight's pictures too.
            if (ClimbStore.NeverClimbed)
            {
                MaskClimbScreen.PreloadPlaces(1);
                MaskClimbScreen.PreparePictures();
            }
            ink = MaskClimbScreen.InksOf(1);
            MakeSheet();
            if (Painted) { MakePainted(); return; }
            // The masks first, so the name and the buttons stay on top of them.
            for (int k = 0; k < Drakepg.Rules.MaskClimb.Kinds; k++)
            {
                var m = new ClimbMask(Root, NameX, NameY, 78, k);
                m.style.opacity = 0;
                masks.Add(m);
            }
            name = Ui.Text(Root, NameX, NameY, GameName, 124, ink.Ink, false, .5f, .5f);
            Fonts.Title(name);
            name.style.unityTextOutlineColor = Cream;
            name.style.unityTextOutlineWidth = .08f;
            name.style.opacity = 0;
            row = new ClimbRowDemo(Root, 742, 596);
            row.style.opacity = 0;
            float y = 462;
            var road = PaperUi.Button(Root, NameX, y, "Play", Road, 250, 64, 30, ink.Accent, ink.Ink);
            road.name = "title-road";
            y += 76;
            var play = PaperUi.Button(Root, NameX, y, "Old climb", Play, 210, 50, 22, ink.Accent, ink.Ink, false);
            play.name = "title-play";
            y += 64;
            var settings = PaperUi.Button(Root, NameX, y, "Settings", Settings, 210, 50, 22, ink.Accent, ink.Ink, false);
            settings.name = "title-settings";
            y += 64;
            var quit = PaperUi.Button(Root, NameX, y, "Quit", Application.Quit, 210, 50, 22, ink.Accent, ink.Ink, false);
            quit.name = "title-quit";
            TestLink();
        }

        /// <summary>The test link only for the editor and a build started with -dev (ClimbDev).</summary>
        void TestLink()
        {
            if (ClimbDev.On)
            {
                // Clears the first minutes' marks, so the next climb 1 opens gentle again with every cue.
                var again = Ui.Text(Root, 1262, 24, "First minutes again (test)", 14, Graphite, false, 1, .5f);
                again.name = "title-first-minutes";
                again.style.opacity = .7f;
                again.pickingMode = PickingMode.Position;
                again.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0 || leaving) return;
                    ClimbStore.ForgetLessons();
                    Sfx.Play("click");
                    again.text = "First minutes cleared (test)";
                });
                ClimbCheats.Word(this, 1262, 50, 1);
                var road = Ui.Text(Root, 1262, 76, "The road from the first day (test)", 14, Graphite, false, 1, .5f);
                road.name = "title-road-reset";
                road.style.opacity = .7f;
                road.pickingMode = PickingMode.Position;
                float asked = -1;
                road.RegisterCallback<PointerDownEvent>(e =>
                {
                    // Everything won on the road goes: it takes a second press, and a double click is only the first.
                    if (e.button != 0 || leaving || asked >= 0 && Time.unscaledTime < asked + .8f) return;
                    Sfx.Play("click");
                    if (asked < 0) { asked = Time.unscaledTime; road.text = "Sure? Press again: all is gone"; return; }
                    asked = -1;
                    RoadStore.Reset();
                    road.text = "The road is new again (test)";
                });
            }
        }

        /// <summary>The heroes' road (2026-12-23), the game from here on.</summary>
        void Road()
        {
            if (leaving || !InputEnabled) return;
            leaving = true;
            GameRoot.I.Go(new RoadScreen());
        }

        /// <summary>The older climb, as it was.</summary>
        void Play()
        {
            if (leaving || !InputEnabled) return;
            leaving = true;
            // The first press ever is the fight, for Thorn's house: the city comes after it. From then on Play is the city.
            if (ClimbStore.NeverClimbed)
            {
                var setup = ClimbStore.NewRun(ClimbStore.Worn, Drakepg.Rules.MaskClimb.Thorn);
                ClimbStore.Remember(setup);
                GameRoot.I.Go(new MaskClimbScreen(new Drakepg.Rules.MaskClimb(System.Environment.TickCount, setup)));
                return;
            }
            GameRoot.I.Go(new MaskClimbRoom());
        }

        /// <summary>The settings sheet over the title (Back or Esc shuts it).</summary>
        public void Settings()
        {
            if (leaving || settingsPanel != null) return;
            settingsPanel = ClimbSettingsPanel.Open(Root, ink.Ink, ink.Accent, () => settingsPanel = null);
        }

        public ClimbSettingsPanel SettingsPanel => settingsPanel;

        public override void Tick(float dt)
        {
            clock += dt;
            StepSheet(dt);
            // Its blocks lie in one heap until its first step: shown from then on.
            row.style.opacity = Mathf.Clamp01((clock - .95f) / .35f);
            if (clock > .9f) row.Step(dt);
            // The name comes in as the paint does, then the masks one after another.
            float shown = Mathf.Clamp01((clock - .45f) / .6f);
            if (Painted) StepPainted(shown);
            else StepPaper(shown);
            if (!InputEnabled || ClimbCheats.Step(this)) return;
            Keys();
        }

        void StepPaper(float shown)
        {
            name.style.opacity = shown;
            // Moved by top and left: the translate is the text's centring.
            name.style.top = NameY + 8 * (1 - shown) + 3 * Mathf.Sin(clock * .7f);
            for (int k = 0; k < masks.Count; k++)
            {
                var m = masks[k];
                // A slow orbit round the name, each its own pace and lift, a gentle tilt.
                float a = k / (float)masks.Count * Mathf.PI * 2 + clock * .06f + .35f * Mathf.Sin(clock * .23f + k);
                float rx = 410 + 18 * Mathf.Sin(clock * .31f + k * 1.7f), ry = 146 + 8 * Mathf.Sin(clock * .27f + k * 2.3f);
                float x = NameX + rx * Mathf.Cos(a), y = NameY + 22 + ry * Mathf.Sin(a) + 6 * Mathf.Sin(clock * 1.1f + k);
                m.style.left = x;
                m.style.top = y;
                m.style.rotate = new Rotate(new Angle(7 * Mathf.Sin(clock * .5f + k * 1.3f)));
                // Nearer the front (lower on the ring) a little bigger.
                m.style.scale = new Scale(Vector3.one * (.9f + .16f * (Mathf.Sin(a) * .5f + .5f)));
                m.style.opacity = Mathf.Clamp01((clock - 1.0f - .08f * k) / .5f);
            }
        }

        void Keys()
        {
            var keys = Keyboard.current;
            if (settingsPanel != null)
            {
                // The sheet is up: Esc shuts it, nothing under it takes a key.
                if (keys != null && keys.escapeKey.wasPressedThisFrame) settingsPanel.Close();
                return;
            }
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) Road();
        }

        // --- The sheet: the room's painting, shown only where the brush has been (as in the room and the climb) ---

        struct Stroke
        {
            public Vector2 At;
            public float Length, Width, Angle, Delay, Duration, Age, Progress, Strength, Seed;
            public int Kind, Channel;
        }

        static Material paperMat, brushMat;
        const int MaskW = 2048, MaskH = 1152;
        RenderTexture paint;
        SpriteRenderer place;
        Vector4 maskRect;
        readonly List<Stroke> strokes = new List<Stroke>(), ready = new List<Stroke>();
        readonly System.Random random = new System.Random(20261222);
        bool brushed;

        float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

        void MakeSheet()
        {
            var stage = new GameObject("Title stage").transform;
            stage.SetParent(World, false);
            var go = new GameObject("place");
            go.transform.SetParent(stage, false);
            place = go.AddComponent<SpriteRenderer>();
            place.sortingLayerID = SortingLayer.NameToID("Stage");
            place.sortingOrder = -32000;
            place.transform.position = Design.World(640, 360, 5);
            if (Painted) { MakeGate(stage); return; }
            ClimbFootPlace.Start();
            if (paperMat == null)
            {
                var b = Resources.Load<Shader>("Fx/ClimbBrush");
                var p = Resources.Load<Shader>("Fx/ClimbPaper");
                if (b == null || p == null || !b.isSupported || !p.isSupported) { Debug.LogWarning("Title: the paper shaders are missing."); return; }
                brushMat = new Material(b) { name = "title brush", hideFlags = HideFlags.DontSave };
                paperMat = new Material(p) { name = "title paper", hideFlags = HideFlags.DontSave };
            }
            paint = new RenderTexture(MaskW, MaskH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            { name = "title paint mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave };
            paint.Create();
            var before = RenderTexture.active;
            RenderTexture.active = paint;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = before;
            var q = new GameObject("paper sheet");
            q.transform.SetParent(stage, false);
            var mesh = new Mesh { name = "title sheet", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            q.AddComponent<MeshFilter>().sharedMesh = mesh;
            var sheet = q.AddComponent<MeshRenderer>();
            sheet.sharedMaterial = paperMat;
            sheet.sortingLayerID = SortingLayer.NameToID("Default");
            sheet.sortingOrder = -32768;
            float w = 1280 * 1.1f, h = 720 * 1.1f;
            maskRect = new Vector4(640 - w * .5f, 360 - h * .5f, w, h);
            q.transform.position = Design.World(640, 360);
            q.transform.localScale = new Vector3(w * 1.2f, h * 1.2f, 1) / Design.PixelsPerUnit;
            paperMat.SetTexture("_Mask", paint);
            paperMat.SetVector("_MaskRect", maskRect);
            paperMat.SetFloat("_Zoom", 1.5f);
            paperMat.SetFloat("_Lo", .2f);
            paperMat.SetFloat("_Hi", .95f);
            paperMat.SetFloat("_EdgeGain", 7f);
            paperMat.SetColor("_Sepia", ink.Dark);
            paperMat.SetColor("_Ochre", ink.Low);
            paperMat.SetColor("_Gold", ink.High);
            paperMat.SetColor("_Pale", ink.Pale);
            paperMat.SetColor("_Ink", ink.Ink);
        }

        /// <summary>Washes behind the name, the square under the buttons, then the tower up its wall.</summary>
        void BrushIn()
        {
            Bloom(new Vector2(NameX, NameY + 20), 300, .7f, 26, 0);
            Sweep(new Vector2(110, 170), new Vector2(830, 150), 150, .1f, .4f);
            Sweep(new Vector2(160, 330), new Vector2(800, 300), 130, .2f, .4f);
            Sweep(new Vector2(260, 470), new Vector2(700, 440), 120, .35f, .35f);
            Sweep(new Vector2(300, 560), new Vector2(660, 600), 110, .45f, .3f);
            Sweep(new Vector2(640, 520), new Vector2(1040, 470), 100, .5f, .3f);
            // The square under the row.
            Sweep(new Vector2(720, 640), new Vector2(1270, 632), 150, .55f, .35f);
            // The tower: its door, then the wall bottom to top.
            const float TowerLeft = 1010, WallFoot = 345;
            Bloom(new Vector2(1126, 290), 150, .5f, 14, .45f);
            for (int i = 0; i < 4; i++)
            {
                float x = TowerLeft + 34 + i * 60;
                Sweep(new Vector2(x + Rand(-8, 8), WallFoot + 40), new Vector2(x + Rand(-10, 10), -30), 86, .6f + .08f * i, .5f);
            }
            Sweep(new Vector2(840, 300), new Vector2(1040, 260), 110, .75f, .3f);
        }

        void Bloom(Vector2 c, float radius, float time, int count, float delay)
        {
            Add(1, c, radius * 1.15f, radius * 1.15f, Rand(0, 360), delay, time * .15f);
            for (int i = 0; i < count; i++)
            {
                float k = (i + 1f) / count;
                float a = Rand(0, Mathf.PI * 2);
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * Mathf.Lerp(.2f, .8f, k);
                bool across = k < .3f && i % 3 == 0;
                float turn = across ? Rand(-25, 25) : 90 + Rand(-22, 22);
                float len = radius * (across ? Rand(.45f, .7f) : Rand(.7f, 1.05f));
                Add(0, at, len, radius * Rand(.3f, .42f), a * Mathf.Rad2Deg + turn, delay + time * .8f * k + Rand(0, .05f), time * Rand(.18f, .3f));
            }
        }

        void Sweep(Vector2 a, Vector2 b, float width, float delay, float time)
        {
            var d = b - a;
            Add(0, (a + b) * .5f, d.magnitude, width, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, delay, time);
        }

        void Add(int kind, Vector2 at, float length, float width, float angle, float delay, float duration)
        {
            strokes.Add(new Stroke { Kind = kind, At = at, Length = length, Width = width, Angle = angle, Delay = delay,
                Duration = duration, Strength = 1, Channel = 0, Seed = Rand(0, 1) });
        }

        void StepSheet(float dt)
        {
            if (Painted) { brushed = true; return; }
            if (paperMat == null || paint == null) return;
            if (place.sprite == null)
            {
                var s = ClimbFootPlace.Picture();
                if (s != null) place.sprite = s;
            }
            if (!brushed && clock > .15f && (place.sprite != null || !ClimbFootPlace.Busy)) { brushed = true; BrushIn(); }
            paperMat.SetFloat("_Boil", Mathf.Floor(Time.unscaledTime * 8));
            for (int i = strokes.Count - 1; i >= 0; i--)
            {
                var s = strokes[i];
                s.Age += dt;
                if (s.Age < s.Delay) { strokes[i] = s; continue; }
                s.Progress = s.Duration <= 0 ? 1 : Mathf.Clamp01((s.Age - s.Delay) / s.Duration);
                ready.Add(s);
                if (s.Progress >= 1) strokes.RemoveAt(i);
                else strokes[i] = s;
            }
            if (ready.Count == 0) return;
            var before = RenderTexture.active;
            RenderTexture.active = paint;
            GL.PushMatrix();
            GL.LoadOrtho();
            brushMat.SetPass(0);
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

        /// <summary>Every stroke has landed and the masks are all in (for the editor's picture).</summary>
        public bool Settled => brushed && strokes.Count == 0 && clock > 2.4f;

        public override void Exit()
        {
            if (paint != null) { paint.Release(); Object.Destroy(paint); paint = null; }
        }
    }
}
