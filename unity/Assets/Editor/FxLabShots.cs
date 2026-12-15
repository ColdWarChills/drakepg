using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The effects workshop's shot tool (rustlab's `--capture`, for our Unity game): draws lab effects (every
    /// Resources/Fx/Lab/*.shader, found by scanning, or the names given) at chosen moments to PNG files without play mode,
    /// on black or over a picture of a real fight, into a new folder per run under art/tests/fxlab/ with a report.md (moments,
    /// settings, milliseconds per draw; a shader that does not compile gets its error line and the rest still draw).
    /// Also: the trial switch (the block fight's mage Fire throws the lab Fireball), the cost of a panel at its fight size,
    /// and a staged fight clip of that throw, today's and the lab's (play mode).
    /// </summary>
    [InitializeOnLoad]
    public static class FxLabShots
    {
        public const string LabFolder = "Assets/Resources/Fx/Lab";
        /// <summary>art/tests/fxlab of the checkout (the editor may open the project through a junction such as C:/Users/Epic/dk,
        /// whose parent is not the checkout: then the worktree's own path).</summary>
        public static readonly string Root = Directory.Exists(Path.Combine(Application.dataPath, "../../art/tests"))
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../art/tests/fxlab")).Replace('\\', '/')
            : "C:/Users/Epic/Desktop/dragonfab/.claude/worktrees/unity-port/art/tests/fxlab";
        const string TrialKey = "Drakepg.FxLab.Trial";
        const string TrialMenu = "Drakepg/Fx Lab/Trial: lab Fireball in the block fight";

        // The switch lives in SessionState, so it holds across the domain reload of entering play mode.
        static FxLabShots()
        {
            FxLab.Trial = SessionState.GetBool(TrialKey, false);
        }

        [MenuItem(TrialMenu, false, 20)]
        static void ToggleTrial() => SetTrial(!FxLab.Trial);

        [MenuItem(TrialMenu, true)]
        static bool ToggleTrialCheck()
        {
            Menu.SetChecked(TrialMenu, FxLab.Trial);
            return true;
        }

        /// <summary>Turn the trial on or off (also from execute_code); on warms the Fireball's noise and material.</summary>
        public static string SetTrial(bool on)
        {
            FxLab.Trial = on;
            SessionState.SetBool(TrialKey, on);
            Menu.SetChecked(TrialMenu, on);
            return "trial " + (on ? "on" : "off") + (on ? FxLab.Warm("Fireball") ? ", Fireball ready" : ", Fireball shader MISSING" : "");
        }

        [MenuItem("Drakepg/Fx Lab/Shots of every effect", false, 1)]
        static void ShotsMenu()
        {
            var r = Shots();
            Debug.Log("Fx Lab: " + r);
            EditorUtility.RevealInFinder(r.Split('\n')[0]);
        }

        /// <summary>The lab effects by name (file names of Resources/Fx/Lab/*.shader), sorted.</summary>
        public static List<string> Effects() =>
            Directory.GetFiles(LabFolder, "*.shader").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

        static float F(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture);
        static string S(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>
        /// Draw lab effects to PNGs, returns the run folder then a summary line per effect.
        /// `effects`: comma-separated names ("" = all). `moments`: seconds, comma-separated. `size`: the square's side on black.
        /// `backdrop`: "black", or a PNG path (the picture keeps its size); then `x`, `y` (its px, y down; -1 = middle) is where
        /// his camera's target (0, 0.30, 0) lands and `k` the px his whole card spans (0 = 40% of the picture's height), and
        /// `dim` 0-1 darkens the picture first. `view`: the half-size of the window of his picture plane drawn (0.5 = his
        /// card), `edge` the fade at the panel's border (uv), `floorY` his floor's height (m). `tag` names the run folder.
        /// </summary>
        public static string Shots(string effects = "", string moments = "0.5,1,1.5,2,2.5", int size = 768, string backdrop = "black",
            float x = -1, float y = -1, float k = 0, float dim = 0, float yaw = 0, float pitch = 12, float zoom = 1, float view = .5f,
            float edge = 0, float floorY = 0, float floorLight = 1, float bright = 1, string tag = null, string outDir = null)
        {
            var all = Effects();
            var names = string.IsNullOrWhiteSpace(effects) ? all
                : effects.Split(',').Select(n => all.FirstOrDefault(a => string.Equals(a, n.Trim(), StringComparison.OrdinalIgnoreCase)) ?? n.Trim()).ToList();
            var times = moments.Split(',').Where(t => t.Trim().Length > 0).Select(F).ToList();
            bool black = string.IsNullOrEmpty(backdrop) || backdrop == "black";
            string dir = outDir ?? Path.Combine(Root, "run-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + (tag != null ? "-" + tag : "")).Replace('\\', '/');
            Directory.CreateDirectory(dir);

            Texture2D back = null;
            int w = size, h = size;
            if (!black)
            {
                back = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.DontSave };
                if (!File.Exists(backdrop) || !back.LoadImage(File.ReadAllBytes(backdrop))) return "cannot read the backdrop " + backdrop;
                w = back.width;
                h = back.height;
                if (dim > 0)
                {
                    var px = back.GetPixels32();
                    float keep = 1 - Mathf.Clamp01(dim);
                    for (int i = 0; i < px.Length; i++)
                        px[i] = new Color32((byte)(px[i].r * keep + .5f), (byte)(px[i].g * keep + .5f), (byte)(px[i].b * keep + .5f), 255);
                    back.SetPixels32(px);
                }
                back.Apply(false);
            }
            if (k <= 0) k = black ? size / (2 * view) : h * .4f;
            if (x < 0) x = w / 2f;
            if (y < 0) y = h / 2f;

            FxLab.Noise();
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { hideFlags = HideFlags.DontSave };
            rt.Create();
            var read = new Texture2D(w, h, TextureFormat.RGB24, false, true) { hideFlags = HideFlags.DontSave };
            var cmd = new CommandBuffer { name = "FxLab shots" };
            var block = new MaterialPropertyBlock();
            var viewRect = new Vector4(-view, -view, view, view);
            // the panel in the picture's px, y up (Ortho below): its middle and size
            float pw = 2 * view * k, ph = 2 * view * k;
            var mid = new Vector3(x, h - y, 0);
            var report = new StringBuilder();
            var summary = new StringBuilder(dir + "\n");
            report.AppendLine("# Fx Lab shots " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();
            report.AppendLine($"- moments (s): {string.Join(", ", times.Select(S))}");
            report.AppendLine($"- picture: {w}x{h}, backdrop {(black ? "black" : backdrop + $" dimmed {S(dim)}")}, card {S(k)} px at ({S(x)}, {S(y)})");
            report.AppendLine($"- camera: yaw {S(yaw)}, pitch {S(pitch)}, zoom {S(zoom)}; view +-{S(view)}, edge {S(edge)}, floor at {S(floorY)} m, floor light {S(floorLight)}, brightness {S(bright)}");
            report.AppendLine($"- {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, colour space {PlayerSettings.colorSpace}");
            report.AppendLine();
            report.AppendLine("| effect | result | first draw ms | ms per draw (draw + read back) | GPU ms per draw | all its PNGs, written, ms |");
            report.AppendLine("|---|---|---|---|---|---|");
            var clock = new Stopwatch();
            foreach (var name in names)
            {
                var path = $"{LabFolder}/{name}.shader";
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                string error = shader == null ? "no file " + path : ShaderError(shader);
                if (error != null)
                {
                    report.AppendLine($"| {name} | ERROR: {error.Replace("|", "/")} | | | | |");
                    summary.AppendLine($"{name}: ERROR {error}");
                    continue;
                }
                var mat = new Material(shader) { hideFlags = HideFlags.DontSave };
                void Draw(float time, int copies = 1)
                {
                    cmd.Clear();
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    if (back != null) cmd.Blit(back, rt);
                    cmd.SetRenderTarget(rt);
                    cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, w, 0, h, -1, 1));
                    block.SetFloat(FxLabT, time);
                    block.SetVector("_Size", new Vector4(pw, ph, 0, 0));
                    block.SetVector("_View", viewRect);
                    block.SetFloat("_Yaw", yaw);
                    block.SetFloat("_Pitch", pitch);
                    block.SetFloat("_Zoom", zoom);
                    block.SetFloat("_Bright", bright);
                    block.SetFloat("_Floor", floorLight);
                    block.SetFloat("_FloorY", floorY);
                    block.SetFloat("_Edge", edge);
                    block.SetFloat("_Alpha", 1);
                    var m = Matrix4x4.TRS(mid, Quaternion.identity, new Vector3(pw, ph, 1));
                    for (int c = 0; c < copies; c++) cmd.DrawMesh(FxLab.Quad(), m, mat, 0, 0, block);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                void Read()
                {
                    var was = RenderTexture.active;
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                    RenderTexture.active = was;
                }
                // the first draw (any last compile, the pipeline's first use), then each moment timed
                clock.Restart();
                Draw(times.Count > 0 ? times[0] : 2);
                Read();
                double first = clock.Elapsed.TotalMilliseconds;
                double sum = 0;
                var whole = Stopwatch.StartNew();
                foreach (var t in times)
                {
                    clock.Restart();
                    Draw(t);
                    Read();
                    sum += clock.Elapsed.TotalMilliseconds;
                    File.WriteAllBytes(Path.Combine(dir, $"{name.ToLowerInvariant()}_t{S(t)}.png"), read.EncodeToPNG());
                }
                double total = whole.Elapsed.TotalMilliseconds;
                // the GPU's own share: 20 draws of the same moment against 1, one read back each
                clock.Restart();
                Draw(times.Count > 0 ? times[0] : 2);
                Read();
                double one = clock.Elapsed.TotalMilliseconds;
                clock.Restart();
                Draw(times.Count > 0 ? times[0] : 2, 21);
                Read();
                double gpu = (clock.Elapsed.TotalMilliseconds - one) / 20;
                double per = times.Count > 0 ? sum / times.Count : 0;
                report.AppendLine($"| {name} | {times.Count} PNG | {first:0.0} | {per:0.0} | {gpu:0.00} | {total:0} |");
                summary.AppendLine($"{name}: {times.Count} PNG, first {first:0.0} ms, {per:0.0} ms a draw with read back, GPU ~{gpu:0.00} ms, {total:0} ms for all its PNGs written");
                Object.DestroyImmediate(mat);
            }
            report.AppendLine();
            report.AppendLine("Files: `<effect>_t<seconds>.png`. ms per draw = the command buffer run plus the pixels read back (excludes PNG encoding); GPU ms = (21 draws - 1 draw) / 20 at the first moment; the last column is every moment drawn, read back, PNG-encoded and written.");
            File.WriteAllText(Path.Combine(dir, "report.md"), report.ToString());
            cmd.Release();
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(read);
            if (back != null) Object.DestroyImmediate(back);
            return summary.ToString().TrimEnd();
        }

        static readonly int FxLabT = Shader.PropertyToID("_FxT");

        /// <summary>The first compile error of a shader, null when it compiled.</summary>
        public static string ShaderError(Shader shader)
        {
            var probe = new Material(shader) { hideFlags = HideFlags.DontSave };
            ShaderUtil.CompilePass(probe, 0, true);
            Object.DestroyImmediate(probe);
            var msgs = ShaderUtil.GetShaderMessages(shader);
            var err = msgs.FirstOrDefault(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error);
            if (err.message != null) return $"{Path.GetFileName(err.file)}:{err.line} {err.message}";
            if (ShaderUtil.ShaderHasError(shader)) return "does not compile";
            return null;
        }

        // ------------------------------------------------------------------ cost at fight size

        /// <summary>
        /// GPU ms a lab panel adds at fight size: a `designW` x `designH` design-px panel drawn (blended) into a screen-sized
        /// target, the size scaled as the game scales it (height / 720), at 1920x1080 and 2560x1440. Each: `n` panels in one
        /// command buffer then a 1-pixel read back (waits for the GPU), minus the same with none; best of 5.
        /// </summary>
        public static string Cost(string name = "Fireball", float designW = 437, float designH = 300, float time = 2, int n = 40,
            float viewL = -.95f, float viewB = -.9f, float viewR = .95f, float viewT = .62f)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"{LabFolder}/{name}.shader");
            if (shader == null) return "no shader " + name;
            FxLab.Noise();
            var mat = new Material(shader) { hideFlags = HideFlags.DontSave };
            var block = new MaterialPropertyBlock();
            var one = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.DontSave };
            var cmd = new CommandBuffer { name = "FxLab cost" };
            var sb = new StringBuilder();
            foreach (var (w, h) in new[] { (1920, 1080), (2560, 1440) })
            {
                var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf) { hideFlags = HideFlags.DontSave };
                rt.Create();
                float s = h / 720f, pw = designW * s, ph = designH * s;
                double Run(int copies)
                {
                    cmd.Clear();
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, new Color(.8f, .75f, .6f, 1));
                    cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, w, 0, h, -1, 1));
                    block.SetFloat("_FxT", time);
                    block.SetVector("_Size", new Vector4(pw, ph, 0, 0));
                    block.SetVector("_View", new Vector4(viewL, viewB, viewR, viewT));
                    block.SetFloat("_Yaw", 0);
                    block.SetFloat("_Pitch", 12);
                    block.SetFloat("_Zoom", 1);
                    block.SetFloat("_Bright", 1);
                    block.SetFloat("_Floor", 1);
                    block.SetFloat("_FloorY", -.3f);
                    block.SetFloat("_Edge", .08f);
                    block.SetFloat("_Alpha", 1);
                    var m = Matrix4x4.TRS(new Vector3(w / 2f, h / 2f, 0), Quaternion.identity, new Vector3(pw, ph, 1));
                    for (int c = 0; c < copies; c++) cmd.DrawMesh(FxLab.Quad(), m, mat, 0, 0, block);
                    var clock = Stopwatch.StartNew();
                    Graphics.ExecuteCommandBuffer(cmd);
                    var was = RenderTexture.active;
                    RenderTexture.active = rt;
                    one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                    RenderTexture.active = was;
                    return clock.Elapsed.TotalMilliseconds;
                }
                Run(1);
                double best = double.MaxValue;
                for (int r = 0; r < 5; r++)
                {
                    double none = Run(0), many = Run(n);
                    best = Math.Min(best, (many - none) / n);
                }
                sb.Append($"{w}x{h}: panel {pw:0}x{ph:0} px, {best:0.000} ms; ");
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            cmd.Release();
            Object.DestroyImmediate(one);
            Object.DestroyImmediate(mat);
            return sb.ToString().TrimEnd(' ', ';');
        }

        // ------------------------------------------------------------------ the staged fight clip (play mode)

        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public static string ClipLog = "";
        /// <summary>The last trial panel seen in a clip (its size and view), for Cost.</summary>
        public static string PanelSeen = "";

        /// <summary>
        /// One staged throw of the mage's Fire, recorded: a fresh seeded tier-1 road (fire, wind, support), the monster kept
        /// standing and its blows held back, then a run of `run` Fire played `lead` s in, `frames` PNG frames at `fps` (game
        /// time steps 1/fps a frame), 1920 wide, into `dir`. `lab` turns the trial on for the take. ClipLog ends "clip done".
        /// </summary>
        public static string Clip(string dir, bool lab, int run = 2, int frames = 66, int fps = 60, uint seed = 11, float lead = .3f, string caption = null)
        {
            if (!EditorApplication.isPlaying) return "not in play mode";
            ClipLog = "starting";
            GameRoot.I.StartCoroutine(ClipLoop(dir, lab, run, frames, fps, seed, lead, caption));
            return "staging " + dir;
        }

        static IEnumerator ClipLoop(string dir, bool lab, int run, int frames, int fps, uint seed, float lead, string caption)
        {
            bool was = FxLab.Trial;
            ClipLog = BlockDrive.Begin("mage", 1, seed, "fire,wind,support");
            yield return new WaitForSeconds(2f);
            if (!(GameRoot.I.Screen is BlockBattleScreen bs)) { ClipLog += " no fight"; yield break; }
            var f = bs.Fight;
            f.Enemy.MaxHp = f.Enemy.Hp = 4000;
            f.Swing = 0;
            f.Cast = 0;
            FxLab.Trial = lab;
            BlockDrive.Caption(caption);
            yield return null;
            UnityEngine.Random.InitState((int)seed);
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir, "f*.png")) File.Delete(old);
            Time.captureFramerate = fps;
            var rt = new RenderTexture(1920, 1080, 0);
            var small = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var row = (List<int>)typeof(BlockFight).GetField("row", Any).GetValue(f);
            var act = (Action<Func<bool>>)Delegate.CreateDelegate(typeof(Action<Func<bool>>), bs, typeof(BlockBattleScreen).GetMethod("Act", Any));
            bool played = false;
            for (int i = 0; i < frames; i++)
            {
                if (!f.Over) { f.Swing = 0; if (!f.Walking) f.Cast = Math.Min(f.Cast, 1); }
                if (!played && i >= Mathf.RoundToInt(lead * fps))
                {
                    played = true;
                    row.Clear();
                    for (int r = 0; r < run; r++) row.Add(1);
                    act(() => f.Play(0));
                    ClipLog += $"; played {f.Kit.Kinds[0].Id} x{run} at frame {i}";
                }
                yield return new WaitForEndOfFrame();
                var panel = GameObject.Find("fxlab Fireball");
                if (panel != null && PanelSeen.Length == 0)
                {
                    var mr = panel.GetComponent<MeshRenderer>();
                    var pb = new MaterialPropertyBlock();
                    mr.GetPropertyBlock(pb);
                    PanelSeen = $"design {panel.transform.lossyScale.x * Design.PixelsPerUnit:0}x{panel.transform.lossyScale.y * Design.PixelsPerUnit:0}, view {pb.GetVector("_View")}, size {pb.GetVector("_Size")}, floorY {pb.GetFloat("_FloorY"):0.000}";
                }
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                float kk = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
                float aw = Design.Width * kk / tex.width, ah = Design.Height * kk / tex.height;
                Graphics.Blit(tex, rt, new Vector2(aw, ah), new Vector2((1 - aw) / 2, (1 - ah) / 2));
                RenderTexture.active = rt;
                small.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"f{i:000}.png"), small.EncodeToPNG());
                if (i == 0) ClipLog += $"; screen {tex.width}x{tex.height}";
                Object.Destroy(tex);
            }
            Time.captureFramerate = 0;
            Object.Destroy(rt);
            Object.Destroy(small);
            BlockDrive.Caption(null);
            FxLab.Trial = was;
            ClipLog += $"; foe hp {f.Enemy.Hp:0}; clip done";
        }
    }
}
