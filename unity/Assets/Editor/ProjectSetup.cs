using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Project settings the port relies on (docs/UNITY_PORT.md): 1280x720 design space as an orthographic camera of size
    /// 3.6, sprites at 2x with 200 pixels per unit, web builds gzipped. Run from the menu or in batch mode:
    ///   Unity -batchmode -projectPath unity -executeMethod Drakepg.EditorTools.ProjectSetup.SetupAndQuit
    ///   Unity -batchmode -projectPath unity -executeMethod Drakepg.EditorTools.ProjectSetup.BuildWebGL
    /// </summary>
    public static class ProjectSetup
    {
        public const string BootScene = "Assets/Scenes/Boot.unity";
        /// <summary>Loaded by GameRoot from Resources: the UI panel (1 UI px = 1 screen px; GameRoot scales the 1280x720 design root itself).</summary>
        public const string PanelSettingsPath = "Assets/Resources/UI/PanelSettings.asset";
        const string ThemePath = "Assets/Resources/UI/Theme.tss";
        public const float CameraSize = 3.6f;      // half of 720 px at 100 px per unit
        public const float PixelsPerUnit2x = 200f; // @2x art: 2560x1440 backgrounds fill the camera exactly
        static readonly Color Night = new Color32(0x0d, 0x0b, 0x12, 0xff);

        [MenuItem("Drakepg/Setup Project")]
        public static void Setup()
        {
            PlayerSettings.companyName = "drakepg";
            PlayerSettings.productName = "drakepg";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            // Blend like the browser canvas did (and drawn shapes keep their vertex colors as written).
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            // Gzip with a fallback plays from any static host (itch.io, GitHub Pages, a local server).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            // No "Made with Unity" logo before the title (optional since Unity 6; its texture was 2.7 MB of the download).
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            CreatePanelSettings();
            CreateBootScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("drakepg: project setup done");
        }

        public static void SetupAndQuit()
        {
            Setup();
            EditorApplication.Exit(0);
        }

        /// <summary>Game art: @2x sprites, no mipmaps, high quality.</summary>
        public static void ImportSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit2x;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        /// <summary>The UI Toolkit panel and its theme (the default runtime theme: built-in controls and font).</summary>
        public static void CreatePanelSettings()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PanelSettingsPath));
            if (!File.Exists(ThemePath))
            {
                File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(ThemePath);
            }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            var create = settings == null;
            if (create) settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = 1;
            settings.clearColor = false;
            settings.sortingOrder = 0;
            if (create) AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            else EditorUtility.SetDirty(settings);
        }

        static void CreateBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cam.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Night;
            cam.transform.position = new Vector3(0, 0, -10);

            // Everything else (data, UI, screens) is made in code by GameRoot.
            new GameObject("GameRoot", typeof(Boot), typeof(GameRoot));
            EditorSceneManager.SaveScene(scene, BootScene);
        }

        [MenuItem("Drakepg/Build WebGL")]
        public static void BuildWebGL()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Build/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"drakepg: WebGL build {report.summary.result}, {report.summary.totalSize / 1048576f:F1} MB, {report.summary.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Drakepg/Build Windows")]
        public static void BuildWindows() => BuildWindows("Build/Windows", false);

        /// <summary>
        /// The Windows game (64-bit, Mono) as folder/drakepg.exe. `selfTest` adds the DRAKEPG_SELFTEST define for a test
        /// build (Game/SelfTest.cs, started by -selftest); the shipped build is made without it. `resultFile` gets the
        /// outcome line and any errors (a chat polls it while the editor is busy building).
        /// </summary>
        public static void BuildWindows(string folder, bool selfTest, string resultFile = null) => BuildWindows(folder, selfTest, resultFile, "drakepg");

        [MenuItem("Drakepg/Build Mask Climb (Windows)")]
        public static void BuildMaskClimb() => BuildMaskClimb(null);

        /// <summary>
        /// The mask climb as a Windows game: Build/MaskClimb/MaskClimb.exe (git-ignored; play_climb.bat at the checkout's
        /// root starts it). It opens on the climb's title with no start option (GameRoot.Start); -dev shows the test
        /// switches, -oldgame opens the older game, -framelog &lt;file&gt; &lt;seconds&gt; writes frame times. The product and
        /// company names stay drakepg (the save folder depends on them); only the exe is named for the climb.
        /// </summary>
        public static void BuildMaskClimb(string resultFile) => BuildWindows("Build/MaskClimb", false, resultFile, "MaskClimb");

        /// <summary>The climb as a development build in Build/MaskClimbDev (git-ignored), only for recording which
        /// pipeline states the game makes (-psotrace &lt;file&gt; with -framelog; tracing works in development builds only).
        /// Never the one to play.</summary>
        public static void BuildMaskClimbDev(string resultFile) => BuildWindows("Build/MaskClimbDev", false, resultFile, "MaskClimb", true);

        static void BuildWindows(string folder, bool selfTest, string resultFile, string exe, bool development = false)
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = folder + "/" + exe + ".exe",
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = selfTest ? new[] { "DRAKEPG_SELFTEST" } : null,
            };
            // Direct3D 11 first, Direct3D 12 behind it: with the project's automatic choice the game ran on Direct3D 12 and
            // its boot shader warm-up crashed in 4 of 12 starts (2026-12-21); on Direct3D 11, 0 of 12. Set for this build
            // only and put back after it, so the editor's own settings stay as they were.
            const BuildTarget win = BuildTarget.StandaloneWindows64;
            bool wasAuto = PlayerSettings.GetUseDefaultGraphicsAPIs(win);
            var wasApis = PlayerSettings.GetGraphicsAPIs(win);
            PlayerSettings.SetUseDefaultGraphicsAPIs(win, false);
            PlayerSettings.SetGraphicsAPIs(win, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11, UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 });
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                if (wasAuto) PlayerSettings.SetUseDefaultGraphicsAPIs(win, true);
                else PlayerSettings.SetGraphicsAPIs(win, wasApis);
                // The build wrote the build-only choice to disk; write the editor's own back, or an editor that
                // closes without saving would open on Direct3D 11 next time.
                AssetDatabase.SaveAssets();
            }
            var line = $"drakepg: Windows build {exe}.exe {report.summary.result}, {report.summary.totalSize / 1048576f:F1} MB, {report.summary.totalTime}" +
                       (selfTest ? " (self-test)" : "");
            Debug.Log(line);
            var notToShip = report.summary.result == BuildResult.Succeeded ? NotToShip(folder, report, exe) : null;
            if (notToShip != null) Debug.LogWarning(notToShip);
            if (resultFile != null)
            {
                var errors = report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content);
                File.WriteAllLines(resultFile, new[] { line }.Concat(errors));
            }
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// What this build carries that must not ship (only said, never removed; the build is not failed): the other chat's
        /// Roslyn DLLs (Assets/Plugins/Roslyn) in Managed, the test effect sheets of Resources/FxTest (CC BY, not kept), and
        /// Unity's BurstDebugInformation_DoNotShip folder beside the exe. A warning line naming them, or null when clean.
        /// </summary>
        static string NotToShip(string folder, BuildReport report, string exe)
        {
            try
            {
                var found = new System.Collections.Generic.List<string>();
                var managed = Path.Combine(folder, exe + "_Data", "Managed");
                const string roslyn = "Assets/Plugins/Roslyn";
                if (Directory.Exists(roslyn) && Directory.Exists(managed))
                {
                    var dlls = Directory.GetFiles(roslyn, "*.dll").Select(Path.GetFileName)
                        .Where(n => File.Exists(Path.Combine(managed, n))).ToList();
                    if (dlls.Count > 0) found.Add($"{dlls.Count} Roslyn DLLs in {exe}_Data/Managed ({string.Join(", ", dlls)})");
                }
                // The report lists packed assets only when they were packed this time (an incremental build that keeps
                // resources.assets lists none), so the built file is searched for each sheet's name as well.
                var sheets = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath)
                    .Where(p => p != null && p.StartsWith("Assets/Resources/FxTest/", System.StringComparison.Ordinal)).Select(Path.GetFileName).ToList();
                const string fxTest = "Assets/Resources/FxTest";
                var packed = Path.Combine(folder, exe + "_Data", "resources.assets");
                if (Directory.Exists(fxTest) && File.Exists(packed))
                {
                    var bytes = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(packed));
                    foreach (var f in Directory.GetFiles(fxTest).Where(f => !f.EndsWith(".meta")))
                        if (bytes.Contains(Path.GetFileNameWithoutExtension(f))) sheets.Add(Path.GetFileName(f));
                }
                sheets = sheets.Distinct().ToList();
                if (sheets.Count > 0) found.Add($"{sheets.Count} test sheets from Resources/FxTest ({string.Join(", ", sheets)})");
                if (Directory.Exists(folder))
                    foreach (var dir in Directory.GetDirectories(folder, "*_DoNotShip"))
                        found.Add($"the folder {Path.GetFileName(dir)} beside the exe");
                return found.Count == 0 ? null : $"drakepg: this build carries what must not ship: {string.Join("; ", found)}. Leave them out of anything given away.";
            }
            catch (System.Exception e)
            {
                return "drakepg: could not check what the build carries: " + e.Message;
            }
        }
    }
}
