using System.Collections.Generic;
using UnityEngine;
using Drakepg.Rules;

namespace Drakepg
{
    /// <summary>
    /// The mask climb's music (2026-12-21; the tracks are rendered by scripts/climb_music.py into Resources/Music). It
    /// reads which climb screen is up every frame (GameRoot.Update, real time) and plays:
    /// - the title and the masks room: the room loop, carried from one to the other without restarting;
    /// - a climb: that climb's loop from the first floor, through the floors and the cards; the boss loop when the top
    ///   floor's boss wave comes in;
    /// - a won or lost climb: the loop fades out (1.6 s) under its stinger, played once; nothing more until he leaves the
    ///   result, then the room loop comes back (or "Climb again" starts the climb's loop from the top);
    /// - any other screen (the old game): nothing.
    /// Changes are equal-power crossfades of a second. Paused, the music sits at 35% (-9 dB) instead of stopping. The
    /// sources ignore the listener's volume (the effects' slider) and play at the Music slider's square, never at another
    /// pitch: holding right mouse slows the fight, not the music. A track is played only once its clip has loaded (they
    /// load in the background from the climb's title on), so nothing ever waits for music.
    /// </summary>
    public static class ClimbMusic
    {
        public enum Track { None, Room, Climb1, Climb2, Climb3, Boss }

        static readonly string[] Names = { null, "music_room", "music_climb_1", "music_climb_2", "music_climb_3", "music_boss" };
        const float Fade = 1f, EndFade = 1.6f, Duck = .35f, DuckSpeed = 1 / .3f;
        /// <summary>The stingers are 2 LU louder than the loops: played a little under them.</summary>
        const float StingTrim = .8f;

        static GameObject host;
        static readonly AudioClip[] clips = new AudioClip[Names.Length];
        static AudioClip win, loss;
        /// <summary>Two loop voices: the one fading in and the one fading out.</summary>
        static readonly AudioSource[] voices = new AudioSource[2];
        static readonly Track[] holds = new Track[2];
        static readonly float[] level = new float[2], target = new float[2];
        static AudioSource sting;
        static float duck = 1;
        static Track wanted;
        static object fight, endedRun, bossRun, road, roadOver;

        /// <summary>For checks: what each track's first Play cost and its clip's load state just before it.</summary>
        public static readonly List<string> FirstPlays = new List<string>();
        static readonly HashSet<AudioClip> played = new HashSet<AudioClip>();

        /// <summary>The music's gain from the slider (its square: 50% = 0.25 = -12 dB).</summary>
        public static float Gain { get { float u = ClimbSettings.Music / 100f; return u * u; } }
        /// <summary>The music can be heard (it has started and its slider is not at Off).</summary>
        public static bool Audible => host != null && ClimbSettings.Music > 0;
        public static Track Wanted => wanted;

        /// <summary>Loads the clips (in the background) and makes the voices; once, from the climb's screens.</summary>
        public static void Prepare()
        {
            if (host != null || !Application.isPlaying) return;
            using (LoadLog.Time("music load"))
            {
                for (int i = 1; i < Names.Length; i++) clips[i] = Load(Names[i]);
                win = Load("sting_win");
                loss = Load("sting_loss");
            }
            host = new GameObject("ClimbMusic") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(host);
            for (int i = 0; i < 2; i++)
            {
                voices[i] = Voice(true);
                holds[i] = Track.None;
            }
            sting = Voice(false);
        }

        static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("Music/" + name);
            LoadTrace.Note("Music/" + name, clip != null);
            if (clip == null) { Debug.LogWarning("Music: no Resources/Music/" + name); return null; }
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip;
        }

        static AudioSource Voice(bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0;
            s.volume = 0;
            s.ignoreListenerVolume = true;
            s.ignoreListenerPause = true;
            s.priority = 0;
            return s;
        }

        /// <summary>Every frame (GameRoot.Update), on real time.</summary>
        public static void Step(float dt)
        {
            if (host == null) return;
            var screen = GameRoot.I != null ? GameRoot.I.Screen : null;
            var want = Track.None;
            bool restart = false, paused = false, ending = false;
            if (screen is MaskClimbTitle || screen is MaskClimbRoom) want = Track.Room;
            else if (screen is MaskClimbScreen s)
            {
                // A new climb (also "Climb again") starts its loop from the top.
                if (!ReferenceEquals(s, fight)) { fight = s; restart = true; }
                var run = s.Run;
                paused = s.Paused;
                if (run.State == MaskClimb.Phase.Won || run.State == MaskClimb.Phase.Lost)
                {
                    ending = true;
                    if (!ReferenceEquals(endedRun, run))
                    {
                        endedRun = run;
                        Stinger(run.State == MaskClimb.Phase.Won ? win : loss);
                    }
                }
                else
                {
                    // Once the boss is in, its loop stays for the rest of the climb (the boss's death would otherwise bring
                    // the climb's loop back for the frames before the win).
                    if (!ReferenceEquals(bossRun, run) && BossUp(run)) bossRun = run;
                    want = ReferenceEquals(bossRun, run) ? Track.Boss : Track.Climb1 + Mathf.Clamp(run.Tier, 1, 3) - 1;
                }
            }
            // Between two fights the three rest.
            else if (screen is RoadScreen rests && rests.Resting) want = Track.Room;
            else if (screen is RoadScreen r)
            {
                if (!ReferenceEquals(r, road)) { road = r; restart = true; }
                paused = r.Paused;
                if (r.Over)
                {
                    ending = true;
                    if (!ReferenceEquals(roadOver, r)) { roadOver = r; Stinger(r.Won ? win : loss); }
                }
                else want = r.BossUp ? Track.Boss : r.Stretch > 0 ? Track.Climb2 : Track.Climb1;
            }
            if (!(screen is MaskClimbScreen)) fight = null;
            if (!(screen is RoadScreen)) road = roadOver = null;
            Want(want, restart);
            duck = Mathf.MoveTowards(duck, paused ? Duck : 1, dt * DuckSpeed);
            float gain = Gain * duck;
            for (int i = 0; i < 2; i++)
            {
                var v = voices[i];
                if (holds[i] != Track.None && target[i] > 0 && !v.isPlaying)
                {
                    // Waiting for its clip to load, or paused while faded out: start it now.
                    var clip = clips[(int)holds[i]];
                    if (clip == null || clip.loadState != AudioDataLoadState.Loaded) continue;
                    if (v.clip != clip) { v.clip = clip; v.time = 0; }
                    if (v.time > 0) v.UnPause();
                    else Start(v);
                }
                float speed = 1 / (ending ? EndFade : Fade);
                level[i] = Mathf.MoveTowards(level[i], target[i], dt * speed);
                v.volume = gain * Mathf.Sin(level[i] * Mathf.PI * .5f);
                if (level[i] <= 0 && target[i] <= 0 && v.isPlaying) v.Pause();
            }
            if (sting.isPlaying) sting.volume = gain * StingTrim;
        }

        /// <summary>The top floor's boss has walked onto the stage (its wave sets off from off stage while the wave
        /// before still has one monster left: the music waits until it is in view).</summary>
        static bool BossUp(MaskClimb run)
        {
            if (run.Floor != MaskClimb.Last) return false;
            foreach (var e in run.Pack) if (e.Boss && e.Visible) return true;
            return false;
        }

        static void Want(Track track, bool restart)
        {
            wanted = track;
            if (track == Track.None)
            {
                target[0] = target[1] = 0;
                return;
            }
            int on = holds[0] == track ? 0 : holds[1] == track ? 1 : -1;
            if (on < 0)
            {
                // The quieter voice takes the new track from its start.
                on = level[0] <= level[1] ? 0 : 1;
                holds[on] = track;
                voices[on].Stop();
                voices[on].clip = null;
                level[on] = 0;
            }
            else if (restart)
            {
                // The same track again from the top ("Climb again" soon after the end): the old one keeps fading out on
                // its voice, the new one starts on the other.
                if (level[on] > .01f)
                {
                    holds[on] = Track.None;
                    target[on] = 0;
                    on = 1 - on;
                    holds[on] = track;
                }
                voices[on].Stop();
                voices[on].clip = null;
                level[on] = 0;
            }
            target[on] = 1;
            target[1 - on] = 0;
        }

        static void Start(AudioSource v)
        {
            if (played.Add(v.clip))
            {
                string state = v.clip.loadState.ToString();
                var watch = System.Diagnostics.Stopwatch.StartNew();
                v.Play();
                FirstPlays.Add($"{v.clip.name} {state} {watch.Elapsed.TotalMilliseconds:0.000} ms");
            }
            else v.Play();
        }

        static void Stinger(AudioClip clip)
        {
            target[0] = target[1] = 0;
            if (clip == null || ClimbSettings.Music <= 0) return;
            sting.Stop();
            sting.clip = clip;
            sting.volume = Gain * duck * StingTrim;
            Start(sting);
        }

        /// <summary>For checks: each voice's clip, playing, volume and time.</summary>
        public static string Describe()
        {
            string Of(AudioSource v) => v.clip == null ? "-" : $"{v.clip.name} {(v.isPlaying ? "on" : "off")} vol {v.volume:0.000} t {v.time:0.00}";
            return $"want {wanted}; A {Of(voices[0])}; B {Of(voices[1])}; sting {Of(sting)}; ignoresListener {voices[0].ignoreListenerVolume}";
        }

        public static AudioSource[] Sources => new[] { voices[0], voices[1], sting };
    }
}
