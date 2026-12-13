using System;
using System.Linq;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The Paper Torch Games studio splash (Core/PaperTorchSplash.cs, the designer's kit file, unchanged) before the Title,
    /// once per launch: GameRoot.Start asks here; "Save and quit to title" goes straight to a new TitleScreen and never does.
    /// Never in batch mode or a `-selftest` run; in the editor's Play Mode only with `InEditor` on (workers drive the
    /// editor all day and must not wait on it). Its sound is the game's: Sound off = silent, else the Sound volume.
    /// </summary>
    public static class BootSplash
    {
        /// <summary>The clip under Resources (Sfx/: not a synth sound's name, so Sfx never picks it as a take).</summary>
        public const string Clip = "Sfx/paper_torch_splash_sfx";

#if UNITY_EDITOR
        const string EditorKey = "drakepg.splashInEditor";
        /// <summary>
        /// The switch for the editor's Play Mode (off by default; a built game always plays it). Kept for the editor
        /// session (SessionState), so it holds across the script reload of entering Play Mode. Turn it off after a check:
        /// `Drakepg.BootSplash.InEditor = false`.
        /// </summary>
        public static bool InEditor
        {
            get => UnityEditor.SessionState.GetBool(EditorKey, false);
            set => UnityEditor.SessionState.SetBool(EditorKey, value);
        }
#else
        public static bool InEditor { get => false; set { } }
#endif

        /// <summary>Played (or skipped by a rule) already in this launch.</summary>
        internal static bool Asked;

        /// <summary>Plays the splash and calls `done` when it ends (tests swap it out).</summary>
        internal static Action<Action, AudioClip, float> Player = PlayKit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewLaunch()
        {
            Asked = false;
            // With the domain reload off, the last Play Mode's splash (destroyed by now) would still be named here.
            Playing = null;
        }

        /// <summary>Whether a launch plays the splash: never a second time, in batch mode, a `-selftest` run or a test run (`-runTests`).</summary>
        internal static bool ShouldPlay(bool isEditor, bool editorSwitch, bool batchMode, string[] args, bool askedBefore)
        {
            if (askedBefore || batchMode) return false;
            if (args != null && args.Any(a => string.Equals(a, "-selftest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(a, "-runTests", StringComparison.OrdinalIgnoreCase))) return false;
            return !isEditor || editorSwitch;
        }

        /// <summary>The splash's volume, 0-1: the game's Sound setting (0 when it is off), as the synth sounds get it.</summary>
        internal static float Volume => Sfx.Level(false);

        /// <summary>
        /// Called once by GameRoot.Start: true when the splash plays (then `showTitle` runs when it ends or is skipped);
        /// false when it doesn't, and the caller shows the Title itself at once.
        /// </summary>
        internal static bool Begin(Action showTitle) =>
            Begin(showTitle, Application.isEditor, InEditor, Application.isBatchMode, Environment.GetCommandLineArgs());

        internal static bool Begin(Action showTitle, bool isEditor, bool editorSwitch, bool batchMode, string[] args)
        {
            var play = ShouldPlay(isEditor, editorSwitch, batchMode, args, Asked);
            Asked = true;
            if (!play) return false;
            // The clip only when it will be heard (Sound off: none is loaded).
            var volume = Volume;
            var clip = volume > 0.001f ? Resources.Load<AudioClip>(Clip) : null;
            try
            {
                Player(showTitle, clip, volume);
                return true;
            }
            catch (Exception e)
            {
                // A splash that can't start (a host turned off, the kit failing) never keeps the Title away: the caller shows it.
                Debug.LogWarning("drakepg: studio splash skipped: " + e.Message);
                return false;
            }
        }

        /// <summary>The splash playing now, if any (checks and pictures).</summary>
        public static PaperTorchGames.PaperTorchSplash Playing;

        /// <summary>
        /// The splash counts its time from its first frame's length, so it starts once the frames are steady (the boot's
        /// loading frames are long: one of them would skip it past its end, or past the match strike its sound hits).
        /// Black until then.
        /// </summary>
        static void PlayKit(Action done, AudioClip clip, float volume)
        {
            // A host that can't run the wait (gone or turned off) would leave the launch on black: Begin catches this and
            // the Title comes at once.
            if (GameRoot.I == null || !GameRoot.I.isActiveAndEnabled) throw new InvalidOperationException("no active host for the splash");
            GameRoot.I.StartCoroutine(PlayWhenSteady(done, clip, volume));
        }

        static System.Collections.IEnumerator PlayWhenSteady(Action done, AudioClip clip, float volume)
        {
            int waited = 0;
            var since = Time.realtimeSinceStartup;
            // The clip is decoded now, not on its first Play (that frame took about half a second in the editor, and
            // the sound came in that much behind the picture).
            if (clip != null && volume > 0.001f) clip.LoadAudioData();
            // Two frames at least; then until one is short and the clip is ready (at most two seconds).
            do
            {
                yield return null;
                waited++;
            } while (KeepWaiting(waited, Time.unscaledDeltaTime, Loading(clip), Time.realtimeSinceStartup - since, WaitCap));
            float started = 0;
            PaperTorchGames.PaperTorchSplash splash;
            try
            {
                splash = PaperTorchGames.PaperTorchSplash.PlayOverlay(() =>
                {
                    Playing = null;
                    Debug.Log($"drakepg: studio splash done after {Time.realtimeSinceStartup - started:0.00} s");
                    // The sound is no longer needed: its decoded samples go.
                    if (clip != null) clip.UnloadAudioData();
                    done?.Invoke();
                }, true, clip, volume);
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: studio splash failed: " + e.Message);
                done?.Invoke();
                yield break;
            }
            // Its first frame on screen is drawn still (its clock off): that frame is long (the canvas, its mesh and font
            // made the first time), and the clock and the sound start on the steady frame after it.
            splash.enabled = false;
            int drawn = 0;
            since = Time.realtimeSinceStartup;
            do
            {
                yield return null;
                drawn++;
            } while (KeepWaiting(drawn, Time.unscaledDeltaTime, false, Time.realtimeSinceStartup - since, DrawCap));
            started = Time.realtimeSinceStartup;
            Debug.Log($"drakepg: studio splash after {waited + drawn} frames, volume {volume:0.00}");
            Playing = splash;
            splash.enabled = true;
        }

        /// <summary>
        /// Whether the black wait goes on another frame: two frames at least, then while the last frame was long or the
        /// clip still loads, but never past `cap` seconds of real time (a very slow machine still gets its Title).
        /// </summary>
        internal static bool KeepWaiting(int frames, float lastFrame, bool loading, float elapsed, float cap) =>
            frames < 2 || (lastFrame > SteadyFrame || loading) && elapsed < cap;

        /// <summary>The longest wait for steady frames before the splash (s), and for its first frame drawn.</summary>
        internal const float WaitCap = 2f, DrawCap = 1f;

        static bool Loading(AudioClip clip) => clip != null && clip.loadState == AudioDataLoadState.Loading;

        /// <summary>A frame this short (s) counts as steady.</summary>
        const float SteadyFrame = 0.05f;
    }
}
