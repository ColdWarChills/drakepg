using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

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
                using (LoadLog.Time("warm-up code"))
                    Code();
                // What the heroes throw, with every weapon: the first throw of a chain or a flower would stop the fight for it.
                using (LoadLog.Time("warm-up road pictures"))
                {
                    RoadFx.Paint();
                    foreach (var kit in Rules.RoadKits.All)
                        for (int arm = 0; arm <= Mathf.Max(1, Rules.RoadFinds.Most(kit)); arm++) RoadFx.Paint(kit.Kind, arm);
                }
            }
        }

        /// <summary>What a fight of the road runs besides the classes named Road...</summary>
        static readonly string[] Others = { "PaperStack", "CutPiece", "PaperLight", "PaperMonster", "Figure", "Anim", "PaperPiece", "PaperScrap", "UiSmooth" };

        /// <summary>How many methods were made ready, how many would not, and how long it took (for the frame log).</summary>
        public static string CodeReport = "none";

        /// <summary>
        /// The road's own code made ready to run (2026-12-25, his "bigger skills are lagging ... make it butter smooth"). The engine turns a method into
        /// machine code the first time it is called, and a hero's first big skill calls some hundred new ones in one picture: 6 ms of it, every time the
        /// game was started. Here all of them are asked for at once, about half a second behind the black. On the main thread only: a class's own start may run by it.
        /// </summary>
        static void Code()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int made = 0, not = 0;
            var seen = new HashSet<Type>();
            void Make(Type type)
            {
                if (type.ContainsGenericParameters || !seen.Add(type)) return;
                bool ours = !type.IsGenericType;
                if (ours) foreach (var f in type.GetFields(all)) MakeList(f.FieldType);
                foreach (var m in type.GetMembers(all))
                {
                    if (!(m is MethodBase b) || b.IsAbstract || b.ContainsGenericParameters) continue;
                    try
                    {
                        b.MethodHandle.GetFunctionPointer();
                        made++;
                        var body = ours ? b.GetMethodBody() : null;
                        if (body != null) foreach (var v in body.LocalVariables) MakeList(v.LocalType);
                    }
                    catch (Exception) { not++; }
                }
            }
            // A list or a dictionary of pairs is new code for every kind of pair, and so is the walk through it.
            void MakeList(Type type)
            {
                if (type.IsGenericType && Array.Exists(type.GetGenericArguments(), a => a.IsValueType)) Make(type);
            }
            foreach (var assembly in new[] { typeof(Rules.RoadFight).Assembly, typeof(Warmup).Assembly })
                foreach (var type in assembly.GetTypes())
                {
                    var top = type;
                    while (top.DeclaringType != null) top = top.DeclaringType;
                    if (top.Name.StartsWith("Road") || Array.IndexOf(Others, top.Name) >= 0) Make(type);
                }
            CodeReport = $"{made} methods, {not} not, {watch.Elapsed.TotalMilliseconds:0} ms";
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
