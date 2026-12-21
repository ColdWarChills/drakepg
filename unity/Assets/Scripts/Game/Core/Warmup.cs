using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Drakepg
{
    /// <summary>
    /// Work that used to happen the first time something was seen, done at boot instead (GameRoot.Awake, before the first
    /// frame, so it waits behind the black window and never during play): the effect shaders loaded, the
    /// shared effect materials made, and the pictures panels and blows load on demand (UI icons, book covers, the
    /// block hits' paper stamps, the status flipbooks) loaded once and held, so a later Resources.Load finds them in
    /// memory. Sounds are warmed separately, one clip a frame (Fx/SfxWarm.cs). Nothing here changes how anything looks.
    /// </summary>
    public static class Warmup
    {
        /// <summary>Held so Unity keeps them loaded (nothing calls Resources.UnloadUnusedAssets today; this is a guard).</summary>
        static readonly List<Object> held = new List<Object>();

        /// <summary>Folders under Resources loaded whole at boot (small textures). None since 2026-12-21: the UI icons, book
        /// covers and paper-impact sheets left with the old game (the mask climb never asks for them).</summary>
        static readonly string[] Folders = { };

        /// <summary>The status looks' flipbook sheets (FxStatusLooks.Flipbook), one texture each.</summary>
        static readonly string[] Sheets = { "FxTest/burning_status_loop_sheet_1024", "FxTest/rage_aura_loop_sheet_1024" };

        static bool done;

        public static void AtBoot()
        {
            if (done || !Application.isPlaying) return;
            done = true;
            using (LoadLog.Time("warm-up total"))
            {
                using (LoadLog.Time("warm-up shaders load"))
                    held.AddRange(Resources.LoadAll<Shader>("Fx"));
                // Shader.WarmupAllShaders() stood here (player only) and is gone: it crashed the built game at boot, inside
                // the engine, in 4 of 12 starts on Direct3D 12 and 1 of 12 on Direct3D 11, the same stack both times
                // (2026-12-21); with the call skipped, 0 of 12. What a fight draws is readied by its own Warm()
                // (Fx/MaskClimbStage.cs) and, on Direct3D 12, by the recorded pipeline states below.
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
                        LoadTrace.Note(sheet, tex != null);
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
