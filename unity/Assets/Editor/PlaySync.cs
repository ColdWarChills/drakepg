using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The Game view shows the game at the screen's own pace while it is played (2026-12-25, his "bigger skills are lagging ... make it butter smooth").
    /// Unity's editor does not heed a game's vertical sync, its Game view has a switch of its own ("VSync (Game view only)" in the list of sizes): on at
    /// Play when the game's setting is on (Ui/ClimbSettings.cs), and as it was before when Play ends.
    /// And the Scene window beside it rests while the game is played: Unity draws it again with every picture of the game, which cost each of them 2 ms,
    /// and every ten seconds or so showing it held one picture for 25 to 65. With the pointer on it, or with Play paused, it is drawn as always.
    /// </summary>
    [InitializeOnLoad]
    static class PlaySync
    {
        const string Was = "drakepg.playsync.was";
        static readonly System.Type view = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        static readonly PropertyInfo on = view?.GetProperty("vSyncEnabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        static PlaySync()
        {
            EditorApplication.update += Rest;
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode) Wake(); };
            if (on == null) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode)
                {
                    foreach (var v in Resources.FindObjectsOfTypeAll(view)) SessionState.SetBool(Key(v), (bool)on.GetValue(v));
                    Turn(ClimbSettings.Vsync);
                }
                // Each as it was; one that was opened during Play stays as it is.
                else if (s == PlayModeStateChange.ExitingPlayMode)
                    foreach (var v in Resources.FindObjectsOfTypeAll(view))
                    {
                        bool now = (bool)on.GetValue(v), was = SessionState.GetBool(Key(v), now);
                        if (was != now) on.SetValue(v, was);
                    }
            };
            ClimbSettings.Changed += () => { if (EditorApplication.isPlaying) Turn(ClimbSettings.Vsync); };
        }

        static string Key(Object v) => Was + v.GetHashCode();

        static void Rest()
        {
            if (!EditorApplication.isPlaying || !EditorApplication.isPlayingOrWillChangePlaymode) return;
            var all = SceneView.sceneViews;
            for (int i = 0; i < all.Count; i++) Draw((SceneView)all[i], EditorApplication.isPaused || EditorWindow.mouseOverWindow == (SceneView)all[i]);
        }

        // Unity itself turns it on whenever such a window opens.
        static void Wake()
        {
            foreach (SceneView v in SceneView.sceneViews) Draw(v, true);
        }

        static void Draw(SceneView v, bool always)
        {
            if (v == null || v.autoRepaintOnSceneChange == always) return;
            v.autoRepaintOnSceneChange = always;
            if (always) v.Repaint();
        }

        /// <summary>Also for a measuring run that wants a pace of its own (RoadLagProbe).</summary>
        internal static void Turn(bool to)
        {
            if (on == null) return;
            foreach (var v in Resources.FindObjectsOfTypeAll(view)) if ((bool)on.GetValue(v) != to) on.SetValue(v, to);
        }
    }
}
