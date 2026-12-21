using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Drakepg
{
    /// <summary>
    /// Work that used to happen the first time something was seen, done at boot instead (GameRoot.Awake, before the first
    /// frame, so it waits behind the black window and never during play): the effect shaders loaded and warmed, the
    /// shared effect materials made, and the pictures panels and blows load on demand (UI icons, book covers, the
    /// block hits' paper stamps, the status flipbooks) loaded once and held, so a later Resources.Load finds them in
    /// memory. Sounds are warmed separately, one clip a frame (Fx/SfxWarm.cs). Nothing here changes how anything looks.
    /// </summary>
    public static class Warmup
    {
        /// <summary>Held so Unity keeps them loaded (nothing calls Resources.UnloadUnusedAssets today; this is a guard).</summary>
        static readonly List<Object> held = new List<Object>();

        /// <summary>Folders under Resources loaded whole at boot (all small textures; about 11 MB of source pictures).</summary>
        static readonly string[] Folders = { "UiIcons", "UiIconsLight", "Books", "Fx/PaperImpact" };

        /// <summary>The status looks' flipbook sheets (FxStatusLooks.Flipbook), one texture each.</summary>
        static readonly string[] Sheets = { "FxTest/burning_status_loop_sheet_1024", "FxTest/rage_aura_loop_sheet_1024" };

        static bool done;

        public static void AtBoot()
        {
            if (done || !Application.isPlaying) return;
            done = true;
            using (LoadLog.Time("warm-up total"))
            {
                // The Editor loads extra URP materials with incompatible local keywords.
                // Keep the all-shader warm-up in the player only.
                using (LoadLog.Time("warm-up shaders load"))
                    held.AddRange(Resources.LoadAll<Shader>("Fx"));
#if !UNITY_EDITOR
                using (LoadLog.Time("warm-up shaders warm"))
                    Shader.WarmupAllShaders();
#endif
                // The shared effect materials (made on first use by Fx's getters).
                using (LoadLog.Time("warm-up fx materials"))
                {
                    held.Add(Fx.AlphaMaterial);
                    held.Add(Fx.AdditiveMaterial);
                    held.Add(Fx.FillMaterial);
                    held.Add(Fx.FillAdditiveMaterial);
                }
                foreach (var folder in Folders)
                    using (LoadLog.Time("warm-up " + folder))
                        held.AddRange(Resources.LoadAll<Texture2D>(folder));
                foreach (var sheet in Sheets)
                    using (LoadLog.Time("warm-up " + sheet))
                    {
                        var tex = Resources.Load<Texture2D>(sheet);
                        if (tex != null) held.Add(tex);
                    }
                using (LoadLog.Time("warm-up fonts"))
                    held.AddRange(Resources.LoadAll<Font>("Fonts"));
                using (LoadLog.Time("warm-up pipeline states"))
                    PipelineStates();
            }
        }

        /// <summary>What the pipeline states warmed at boot came to (for the frame log).</summary>
        public static string PsoReport = "none";

#if !UNITY_EDITOR
        static GraphicsStateCollection pso;
#endif

        /// <summary>
        /// The pipeline states the climb's fights draw with (shader, keywords, blend and target together; on D3D12 each one
        /// is built the first time it is drawn), recorded from a development build's run (ClimbFrameLog -psotrace) into
        /// StreamingAssets/Pso/climb_&lt;graphics API&gt;.graphicsstate, and all made here behind the black window. None for
        /// an API with no recording (the game draws the same either way).
        /// </summary>
        static void PipelineStates()
        {
#if !UNITY_EDITOR
            var path = System.IO.Path.Combine(Application.streamingAssetsPath, "Pso", "climb_" + SystemInfo.graphicsDeviceType + ".graphicsstate");
            if (!System.IO.File.Exists(path)) { PsoReport = "no recording for " + SystemInfo.graphicsDeviceType; return; }
            pso = new GraphicsStateCollection();
            if (!pso.LoadFromFile(path)) { PsoReport = "the recording would not load"; return; }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            pso.WarmUp().Complete();
            PsoReport = $"{pso.completedWarmupCount} of {pso.totalGraphicsStateCount} states ({pso.variantCount} variants) in {watch.Elapsed.TotalMilliseconds:0} ms";
#endif
        }
    }
}
