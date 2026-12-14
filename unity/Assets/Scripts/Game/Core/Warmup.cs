using System.Collections.Generic;
using UnityEngine;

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
                // Shaders: loaded here, then warmed (a built game uploads each to the GPU at its first draw; the editor
                // compiles it then). Warming all loaded shaders makes that happen now.
                using (LoadLog.Time("warm-up shaders load"))
                    held.AddRange(Resources.LoadAll<Shader>("Fx"));
                using (LoadLog.Time("warm-up shaders warm"))
                    Shader.WarmupAllShaders();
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
            }
        }
    }
}
