using System;
using System.Collections.Generic;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Drakepg.Tests.EditMode")]

namespace Drakepg
{
    /// <summary>
    /// The sound synth (src/ui/sfx.ts): every sound is oscillator tones plus filtered noise, rendered the first time it
    /// plays into an AudioClip. The web version drifts the pitch of some sounds by up to 4% on every play; here those
    /// sounds keep a few drifted renders and pick one at random. Playback is a small pool of AudioSources so sounds
    /// overlap. Recorded files at Resources/Sfx/&lt;name&gt;, &lt;name&gt;_2, &lt;name&gt;_3 ... (scripts/make_sfx.py
    /// --install) play in place of the synth sound of that name: one of them at random per play, never the same one
    /// twice in a row, each turned down to the synth's loudness and with the same pitch drift (or their own, TakeFeel).
    /// </summary>
    public static partial class Sfx
    {
        /// <summary>The extra layer an element's hit adds on top of the normal hit sound.</summary>
        public static readonly Dictionary<string, string> ElementSfx = new Dictionary<string, string>
        {
            { "fire", "burn" },
            { "ice", "freeze" },
            { "water", "splash" },
            { "wind", "gust" },
            { "earth", "quake" },
            { "energy", "zap" },
            { "light", "holy" },
            { "dark", "void" },
        };

        /// <summary>The game's sounds off ("Sound: Off"; menu sounds have their own volume). Remembered on this device.</summary>
        public static bool Muted
        {
            get => Saves.Muted;
            set
            {
                Saves.Muted = value;
                Saves.SaveSettings();
            }
        }

        const int Rate = 44100;
        /// <summary>Master gain of every sound (VOLUME in sfx.ts).</summary>
        const double Volume = 0.45;
        /// <summary>Pitch drift range: v = 1 + (random - 0.5) * Drift.</summary>
        const double Drift = 0.08;
        /// <summary>Drifted renders kept per drifting sound (the web rolls v freely; these are the bucket centers).</summary>
        const int DriftSteps = 5;
        /// <summary>So many sounds at once: with 8 the boom of a big skill was cut off by the small ones that follow it (the project has 32 real voices).</summary>
        const int Voices = 20;
        /// <summary>Recorded takes looked up per sound: &lt;name&gt;, &lt;name&gt;_2 ... &lt;name&gt;_9.</summary>
        const int MaxTakes = 9;

        /// <summary>One recorded file and its volume factor (synth loudness / file loudness, at most 1).</summary>
        struct Take
        {
            public AudioClip File;
            public float Gain;
        }

        /// <summary>
        /// How the designer's paper-craft takes play (2026-12-07), in place of the pitch drift: a pitch spread per play
        /// (+- semitones), a random dip in volume (0 to Dip dB) and a level trim against the synth sound (dB). As played
        /// (gated RMS, both groups at 100%): hit -22.8 dB, crit -20.4; the click -36.5 to -38.0 with its dip (13.7-15.2 dB
        /// under hit, 16.1-17.6 under crit); the page turn ~-35.2 (the synth's page hiss alone would sit 12 dB under the click).
        /// </summary>
        static readonly Dictionary<string, (float Semitones, float Dip, float Trim)> TakeFeel = new Dictionary<string, (float, float, float)>
        {
            { "click", (0.35f, 1.5f, 1f) },
            { "page", (0.5f, 1f, 14f) },
            { "slash", (1f, 0, 0) },
            { "hit", (1f, 0, 0) },
            { "crit", (0.5f, 0, 0) },
        };

        sealed class Sound
        {
            public bool Drifts;
            public AudioClip[] Clips;
            /// <summary>Recorded files that play instead of the synth (empty: the synth plays).</summary>
            public Take[] Takes = Array.Empty<Take>();
            /// <summary>Index in Takes of the take played last, or -1.</summary>
            public int Last = -1;
        }

        static readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>();
        static readonly System.Random noise = new System.Random(20261017);
        static GameObject host;
        static AudioSource[] pool;
        static float[] started;
        /// <summary>The sound each of them plays or played last.</summary>
        static string[] playing;
        static int next;

        /// <summary>Finds a recorded file by its name under Resources/Sfx (crit, crit_2 ...), or null; each is looked up once. Tests swap it out.</summary>
        internal static Func<string, AudioClip> LoadFile = DefaultLoadFile;

        internal static AudioClip DefaultLoadFile(string name)
        {
            var clip = Resources.Load<AudioClip>("Sfx/" + name);
            LoadTrace.Note("Sfx/" + name, clip != null);
            return clip;
        }

        /// <summary>Forgets every looked-up sound (tests).</summary>
        internal static void ResetCache() => sounds.Clear();

        /// <summary>A group's volume, 0-1: the game's ("Sound": Muted or Volume) or the menus' ("Menu sounds": MenuVolume).</summary>
        internal static float Level(bool menu) => menu ? Mathf.Clamp(Saves.MenuVolume, 0, 100) / 100f : Saves.Muted ? 0 : Mathf.Clamp(Saves.Volume, 0, 100) / 100f;

        /// <summary>The last sound asked for, for checks: its name, group and the volume it plays at (0: its group is off).</summary>
        internal static (string Name, bool Menu, float Volume, int Frame) Last;
        /// <summary>Voices started per group since play began (checks).</summary>
        internal static int GameVoices, MenuVoices;

        /// <summary>The menu voice started this frame: a second ask for the same sound re-levels it instead of doubling it.</summary>
        static int menuFrame = -1;
        static string menuName;
        static AudioSource menuSource;
        static AudioClip menuClip;
        static float menuGain;

        /// <summary>Sounds asked for so far (Press: did the button's action play a sound of its own?).</summary>
        static int asks;
        /// <summary>Two clicks never sound within this many seconds of each other.</summary>
        const float ClickGap = 0.06f;
        static float lastClick = -1;
        /// <summary>The page turn playing now: a new one waits its turn (is skipped) instead of stacking on it.</summary>
        static AudioSource pageSource;
        static AudioClip pageClip;
        /// <summary>Voices started per sound name, and clicks / page turns skipped by the two rules above (checks).</summary>
        internal static readonly Dictionary<string, int> Started = new Dictionary<string, int>();
        internal static int ClicksSkipped, PagesSkipped;

        /// <summary>
        /// A press on a button (UiButton, FeltButton, a panel's X, a picked row): runs its action, then plays the click,
        /// unless the action asked for a sound of its own (a coin, denied, equip, the page turn of a panel it opens, a
        /// volume preview): one sound per press.
        /// </summary>
        public static void Press(Action action)
        {
            int before = asks;
            action?.Invoke();
            if (asks == before) PlayImpl("click", true);
        }

        static partial void PlayImpl(string name, bool menu)
        {
            asks++;
            if (!Application.isPlaying || string.IsNullOrEmpty(name)) return;
            var level = Level(menu);
            // A volume button's own click, then its preview in the same frame: one click, at the new level.
            if (menu && menuFrame == Time.frameCount && menuName == name && menuSource != null && menuSource.clip == menuClip)
            {
                menuSource.volume = level * menuGain;
                Last = (name, true, menuSource.volume, Time.frameCount);
                return;
            }
            Last = (name, menu, 0, Time.frameCount);
            if (level <= 0) return;
            var now = Time.unscaledTime;
            // Button clicks only (a fight's tally ticks are game-group clicks with their own rhythm). A new play session
            // restarts the clock, so a stamp from the one before (since < 0) doesn't count.
            if (name == "click" && menu && now - lastClick >= 0 && now - lastClick < ClickGap)
            {
                ClicksSkipped++;
                return;
            }
            if (name == "page" && pageSource != null && pageSource.isPlaying && pageSource.clip == pageClip)
            {
                PagesSkipped++;
                // Not this press's own sound after all: a button that opened this panel still clicks (Press).
                asks--;
                return;
            }
            var clip = ClipFor(name, out float gain, out float pitch);
            if (clip == null) return;
            var source = FreeSource();
            playing[System.Array.IndexOf(pool, source)] = name;
            source.clip = clip;
            source.volume = level * gain * (menu ? 1 : Soft);
            source.pitch = pitch * nextPitch; // pooled sources: a synth clip always resets it to 1
            source.Play();
            Last = (name, menu, source.volume, Time.frameCount);
            Started[name] = Started.TryGetValue(name, out int n) ? n + 1 : 1;
            if (name == "click" && menu) lastClick = now;
            if (name == "page")
            {
                pageSource = source;
                pageClip = clip;
            }
            if (!menu)
            {
                GameVoices++;
                return;
            }
            MenuVoices++;
            menuFrame = Time.frameCount;
            menuName = name;
            menuSource = source;
            menuClip = clip;
            menuGain = gain;
        }

        /// <summary>
        /// The clip to play for a sound, with its volume factor and pitch: one of its recorded takes when there is one
        /// (at random, never the one played last when two or more are left), else a synth render (factor 1, pitch 1).
        /// Null for an unknown name.
        /// </summary>
        internal static AudioClip ClipFor(string name, out float gain, out float pitch)
        {
            gain = 1;
            pitch = 1;
            if (!sounds.TryGetValue(name, out var sound))
            {
                // Not warmed yet (Fx/SfxWarm.cs warms one clip a frame from boot): made now, on its first play.
                FirstPlayNote += " sound:" + name;
                using (LoadLog.Time("sound on first play " + name)) sound = Describe(name);
                sounds[name] = sound; // null for an unknown name, so it warns once
            }
            if (sound == null) return null;
            int take = PickTake(sound);
            if (take >= 0)
            {
                sound.Last = take;
                gain = sound.Takes[take].Gain;
                if (TakeFeel.TryGetValue(name, out var feel))
                {
                    pitch = Mathf.Pow(2, feel.Semitones * (2 * UnityEngine.Random.value - 1) / 12);
                    gain *= Mathf.Pow(10, -feel.Dip * UnityEngine.Random.value / 20);
                }
                else if (sound.Drifts) pitch = 1 + (float)(Drift * (UnityEngine.Random.value - 0.5));
                return sound.Takes[take].File;
            }
            int k = sound.Drifts ? UnityEngine.Random.Range(0, DriftSteps) : 0;
            if (sound.Clips[k] == null)
            {
                double v = sound.Drifts ? 1 + Drift * ((k + 0.5) / DriftSteps - 0.5) : 1;
                FirstPlayNote += " render:" + name + "_" + k;
                using (LoadLog.Time("sound render on first play " + name + " " + k)) sound.Clips[k] = Render(sound.Drifts ? name + "_" + k : name, name, v);
            }
            return sound.Clips[k];
        }

        /// <summary>
        /// Index in sound.Takes of the take to play, or -1 when none is left. Takes whose asset went away mid-session
        /// are skipped; with two or more left, the one played last is not picked again.
        /// </summary>
        static int PickTake(Sound sound)
        {
            int live = 0;
            bool lastLive = false;
            for (int i = 0; i < sound.Takes.Length; i++)
            {
                if (sound.Takes[i].File == null) continue;
                live++;
                if (i == sound.Last) lastLive = true;
            }
            if (live == 0) return -1;
            bool skipLast = live >= 2 && lastLive;
            int n = UnityEngine.Random.Range(0, skipLast ? live - 1 : live);
            for (int i = 0; i < sound.Takes.Length; i++)
            {
                if (sound.Takes[i].File == null || (skipLast && i == sound.Last)) continue;
                if (n-- == 0) return i;
            }
            return -1;
        }

        static Sound Describe(string name)
        {
            var plain = new Mix();
            if (!Compose(plain, name, 1))
            {
                Debug.LogWarning("Sfx: no sound named '" + name + "'");
                return null;
            }
            // A sound drifts when its recipe uses the pitch factor.
            var drifted = new Mix();
            Compose(drifted, name, 1 + Drift / 2);
            bool drifts = !plain.SameAs(drifted);
            // Takes: name, name_2, name_3 ... up to the first one that is missing.
            var takes = new List<Take>();
            float synthLevel = -1;
            for (int t = 1; t <= MaxTakes && LoadFile != null; t++)
            {
                string fileName = t == 1 ? name : name + "_" + t;
                var file = LoadFile(fileName);
                if (file == null) break;
                float fileLevel = Loudness(file);
                if (fileLevel <= 1e-6f)
                {
                    Debug.LogWarning("Sfx: could not read the samples of Resources/Sfx/" + fileName + ", playing the synth sound");
                    continue;
                }
                // Its own noise seed, so the synth sounds that do play keep today's noise.
                if (synthLevel < 0) synthLevel = Loudness(plain.Render(new System.Random(20261128)), Rate);
                float trim = TakeFeel.TryGetValue(name, out var feel) ? Mathf.Pow(10, feel.Trim / 20) : 1;
                takes.Add(new Take { File = file, Gain = Mathf.Min(1, synthLevel / fileLevel * trim) });
            }
            // Synth slots stay, so takes whose assets all go away mid-session fall back to the synth.
            return new Sound { Drifts = drifts, Takes = takes.ToArray(), Clips = new AudioClip[drifts ? DriftSteps : 1] };
        }

        /// <summary>A clip's loudness (Loudness(float[], int) of its samples), or 0 when they can't be read.</summary>
        static float Loudness(AudioClip clip)
        {
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            if (data.Length == 0 || !clip.GetData(data, 0)) return 0;
            return Loudness(data, clip.frequency * clip.channels);
        }

        /// <summary>
        /// Gated RMS: the RMS of the 10 ms frames within 40 dB of the loudest frame, so silent tails and the length of
        /// a sound don't count, only how loud it is while it sounds. `rate` = values per second (frequency * channels).
        /// </summary>
        internal static float Loudness(float[] data, int rate)
        {
            int frame = Math.Max(1, rate / 100);
            int frames = (data.Length + frame - 1) / frame;
            var power = new double[frames];
            double loudest = 0;
            for (int f = 0; f < frames; f++)
            {
                int from = f * frame, to = Math.Min(data.Length, from + frame);
                double sum = 0;
                for (int i = from; i < to; i++) sum += (double)data[i] * data[i];
                power[f] = sum / (to - from);
                loudest = Math.Max(loudest, power[f]);
            }
            if (loudest <= 0) return 0;
            double gate = loudest * 1e-4, total = 0;
            int count = 0;
            foreach (double p in power)
            {
                if (p < gate) continue;
                total += p;
                count++;
            }
            return (float)Math.Sqrt(total / count);
        }

        static AudioClip Render(string clipName, string name, double v)
        {
            var mix = new Mix();
            Compose(mix, name, v);
            float[] data = mix.Render(noise);
            var clip = AudioClip.Create("sfx_" + clipName, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>An idle source (round robin), or the one that started longest ago.</summary>
        static AudioSource FreeSource()
        {
            if (host == null) MakeHost();
            int pick = -1;
            for (int i = 0; i < Voices && pick < 0; i++)
            {
                int j = (next + i) % Voices;
                if (!pool[j].isPlaying) pick = j;
            }
            if (pick < 0)
            {
                pick = 0;
                for (int j = 1; j < Voices; j++)
                    if (started[j] < started[pick]) pick = j;
                pool[pick].Stop();
            }
            next = (pick + 1) % Voices;
            started[pick] = Time.unscaledTime;
            return pool[pick];
        }

        /// <summary>Whatever of this sound still plays stops now (a breath that is knocked out of somebody).</summary>
        public static void Hush(string name)
        {
            if (host == null) return;
            for (int i = 0; i < Voices; i++) if (playing[i] == name && pool[i].isPlaying) pool[i].Stop();
        }

        static void MakeHost()
        {
            host = new GameObject("Sfx") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(host);
            pool = new AudioSource[Voices];
            started = new float[Voices];
            playing = new string[Voices];
            next = 0;
            for (int i = 0; i < Voices; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0;
                s.volume = 1;
                pool[i] = s;
            }
            // The Boot scene's camera has the listener; a camera made in code doesn't, and then nothing would be heard.
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
        }

        /// <summary>The recipes, call for call as in play() in sfx.ts (times are seconds after the sound starts).</summary>
        static bool Compose(Mix m, string name, double v)
        {
            switch (name)
            {
                case "click":
                    m.Tone(0, Wave.Square, 900 * v, 700 * v, 0.05, 0.12);
                    return true;
                case "open":
                    m.Tone(0, Wave.Triangle, 500, 900, 0.09, 0.15);
                    return true;
                case "slash":
                    m.Hiss(0, 0.16, 0.5, Pass.Bandpass, 5000 * v, 900, 2);
                    return true;
                case "paper_light":
                case "hit":
                    m.Tone(0, Wave.Sine, 160 * v, 50, 0.16, 0.7);
                    m.Hiss(0, 0.09, 0.45, Pass.Lowpass, 3000, 400);
                    return true;
                case "paper_crush":
                case "crit":
                    m.Tone(0, Wave.Sine, 200 * v, 40, 0.28, 0.9);
                    m.Tone(0, Wave.Square, 1300, 600, 0.12, 0.12);
                    m.Hiss(0, 0.18, 0.6, Pass.Lowpass, 6000, 300);
                    return true;
                case "miss":
                    m.Hiss(0, 0.2, 0.25, Pass.Bandpass, 2500 * v, 600, 3);
                    return true;
                case "charge":
                    m.Tone(0, Wave.Sawtooth, 120, 600, 0.3, 0.09);
                    m.Hiss(0, 0.3, 0.12, Pass.Bandpass, 400, 3000, 4);
                    return true;
                case "fireball":
                    m.Hiss(0, 0.4, 0.35, Pass.Lowpass, 800, 2500, 1);
                    return true;
                case "explode":
                    m.Hiss(0, 0.5, 0.8, Pass.Lowpass, 2500, 80);
                    m.Tone(0, Wave.Sine, 120, 35, 0.4, 0.8);
                    return true;
                case "blast":
                    // A burning body bursting (Fire's gift, BlockSpells.cs): a short low thump, a dry paper crackle on top.
                    m.Tone(0, Wave.Sine, 150 * v, 42, 0.2, 0.85);
                    m.Hiss(0, 0.13, 0.55, Pass.Lowpass, 3200, 260);
                    m.Hiss(0.015, 0.05, 0.22, Pass.Bandpass, 3400 * v, 2500, 2);
                    m.Hiss(0.05, 0.04, 0.14, Pass.Bandpass, 4400 * v, 3600, 2.5);
                    return true;
                case "shatter":
                    // A Chilled foe struck to a crit (Frost's gift): a hard knock and glass breaking into bright bits.
                    m.Tone(0, Wave.Sine, 260 * v, 90, 0.09, 0.55);
                    m.Hiss(0, 0.06, 0.5, Pass.Highpass, 3500, 7000);
                    m.Tone(0.012, Wave.Triangle, 3520 * v, 3300, 0.16, 0.09);
                    m.Tone(0.04, Wave.Triangle, 2794 * v, 2650, 0.14, 0.08);
                    m.Tone(0.07, Wave.Triangle, 4186 * v, 3950, 0.12, 0.06);
                    m.Hiss(0.03, 0.14, 0.16, Pass.Bandpass, 8000, 6000, 3);
                    return true;
                case "heal":
                    m.Arpeggio(0, new[] { 523.0, 659, 784, 1047 }, 0.07, Wave.Sine, 0.22, 0.3);
                    return true;
                case "coin":
                    m.Tone(0, Wave.Square, 1250 * v, 1250 * v, 0.06, 0.08);
                    m.Tone(0.055, Wave.Square, 1680 * v, 1680 * v, 0.12, 0.08);
                    return true;
                case "levelup":
                    m.Arpeggio(0, new[] { 392.0, 523, 659, 784, 1047, 1319 }, 0.08, Wave.Triangle, 0.3, 0.35);
                    return true;
                case "step":
                    m.Hiss(0, 0.05, 0.08, Pass.Lowpass, 700 * v, 200);
                    return true;
                case "alert":
                    m.Tone(0, Wave.Square, 700, 700, 0.07, 0.12);
                    m.Tone(0.08, Wave.Square, 1050, 1050, 0.1, 0.12);
                    return true;
                case "encounter":
                    m.Tone(0, Wave.Sawtooth, 880, 110, 0.45, 0.18);
                    m.Hiss(0, 0.45, 0.4, Pass.Bandpass, 4000, 200, 2);
                    return true;
                case "victory":
                    m.Arpeggio(0, new[] { 523.0, 659, 784 }, 0.11, Wave.Triangle, 0.3, 0.2);
                    m.Tone(0.36, Wave.Triangle, 1047, 1047, 0.6, 0.32);
                    return true;
                case "defeat":
                    m.Arpeggio(0, new[] { 392.0, 349, 311, 262 }, 0.18, Wave.Triangle, 0.25, 0.4);
                    return true;
                case "quest":
                    m.Arpeggio(0, new[] { 659.0, 880, 1175 }, 0.09, Wave.Sine, 0.25, 0.4);
                    return true;
                case "warning":
                    m.Tone(0, Wave.Sawtooth, 220, 180, 0.35, 0.16);
                    m.Tone(0.18, Wave.Sawtooth, 200, 150, 0.4, 0.16);
                    return true;
                case "denied":
                    m.Tone(0, Wave.Square, 220, 180, 0.12, 0.1);
                    return true;
                case "equip":
                    // Buckle click plus a short metal ring.
                    m.Tone(0, Wave.Square, 900, 500, 0.04, 0.08);
                    m.Tone(0.04, Wave.Triangle, 1400, 1350, 0.25, 0.12);
                    return true;
                case "rare":
                    // Shimmer up for a high-grade drop.
                    m.Arpeggio(0, new[] { 784.0, 988, 1175, 1568, 1976 }, 0.06, Wave.Sine, 0.22, 0.5);
                    m.Tone(0.3, Wave.Triangle, 2637, 2637, 0.6, 0.06);
                    return true;
                case "sigil":
                    // Bell chord, then a rising shimmer: a Sigil of Dawn or Dusk dropped.
                    foreach (double n in new[] { 523.0, 659, 784, 1047 }) m.Tone(0, Wave.Sine, n, n, 1.2, 0.09);
                    m.Arpeggio(0.25, new[] { 1047.0, 1319, 1568, 2093, 2637 }, 0.07, Wave.Triangle, 0.1, 0.5);
                    m.Hiss(0.2, 0.9, 0.05, Pass.Highpass, 4000, 9000);
                    return true;
                case "eclipse":
                {
                    // Deep boom, dark chord swelling up, then the shimmer.
                    m.Tone(0, Wave.Sine, 110, 40, 1.1, 0.4);
                    m.Hiss(0, 0.6, 0.18, Pass.Lowpass, 900, 80);
                    var chord = new[] { 220.0, 262, 330, 415 };
                    for (int i = 0; i < chord.Length; i++)
                        m.Tone(0.15 + i * 0.05, Wave.Sawtooth, chord[i], chord[i] * 2, 1.4, 0.05);
                    m.Arpeggio(0.7, new[] { 880.0, 1047, 1319, 1661, 2093, 2637 }, 0.08, Wave.Sine, 0.14, 0.7);
                    m.Hiss(0.7, 1.4, 0.06, Pass.Highpass, 5000, 11000);
                    return true;
                }
                case "recall":
                    // A Recall Scroll: paper whoosh, then a soft rising bell.
                    m.Hiss(0, 0.35, 0.25, Pass.Bandpass, 800, 3000, 1.5);
                    m.Arpeggio(0.15, new[] { 392.0, 523, 659, 784, 1047 }, 0.09, Wave.Sine, 0.18, 0.6);
                    m.Hiss(0.4, 0.8, 0.04, Pass.Highpass, 4000, 9000);
                    return true;
                case "omen":
                    // A quiet room's first visit: a low swell and a far-off creak.
                    m.Tone(0, Wave.Sine, 98, 92, 1.8, 0.22);
                    m.Tone(0.05, Wave.Triangle, 147, 139, 1.6, 0.06);
                    m.Tone(0.9, Wave.Sawtooth, 70, 55, 0.5, 0.05);
                    return true;
                case "page":
                    m.Hiss(0, 0.18, 0.12, Pass.Bandpass, 2500, 1200, 1.2);
                    return true;
                case "turn":
                    // Your turn: a soft felt thump and a bright pop as Attack springs up.
                    m.Tone(0, Wave.Sine, 180, 90, 0.12, 0.35);
                    m.Tone(0.03, Wave.Triangle, 620, 940, 0.12, 0.14);
                    return true;
                case "swish":
                    // Felt pieces sliding into place.
                    m.Hiss(0, 0.22, 0.1, Pass.Bandpass, 600 * v, 1800, 1.2);
                    return true;
                case "glint":
                    // Light running up a blade: a bright ping with a shimmer.
                    m.Tone(0, Wave.Triangle, 2500 * v, 2350, 0.22, 0.12);
                    m.Tone(0.03, Wave.Sine, 3750 * v, 3600, 0.18, 0.06);
                    m.Hiss(0, 0.12, 0.05, Pass.Bandpass, 7000, 9000, 3);
                    return true;
                case "splat":
                    // Something wet hitting the ground.
                    m.Hiss(0, 0.12, 0.35, Pass.Lowpass, 1600 * v, 250, 1.5);
                    m.Tone(0, Wave.Sine, 220 * v, 90, 0.08, 0.25);
                    return true;
                case "gulp":
                    // A small one goes down a Toad's throat: a wet drop, and the swallow after it.
                    m.Tone(0, Wave.Sine, 210 * v, 72 * v, 0.09, 0.3);
                    m.Tone(0.075, Wave.Sine, 84 * v, 230 * v, 0.085, 0.24);
                    m.Hiss(0, 0.05, 0.14, Pass.Lowpass, 1100 * v, 300, 1.2);
                    return true;
                case "squeak":
                    // A small one that sticks on a Boar's spikes: up in a start, and down again a little hurt.
                    m.Tone(0, Wave.Triangle, 560 * v, 1120 * v, 0.055, 0.13);
                    m.Tone(0.05, Wave.Sine, 1120 * v, 820 * v, 0.06, 0.11);
                    m.Hiss(0, 0.014, 0.12, Pass.Bandpass, 2400 * v, 1800, 1.4);
                    return true;
                case "klonk":
                    // A knock on an empty iron helmet, and round it goes on its rusty ring.
                    m.Tone(0, Wave.Triangle, 430 * v, 404 * v, 0.24, 0.24);
                    m.Tone(0, Wave.Sine, 1130 * v, 1090 * v, 0.30, 0.13);
                    m.Tone(0, Wave.Sine, 1870 * v, 1840 * v, 0.18, 0.07);
                    m.Hiss(0, 0.012, 0.3, Pass.Bandpass, 2200, 1400, 1.2);
                    for (int i = 0; i < 4; i++) m.Tone(0.05 + i * 0.05, Wave.Triangle, (880 + 130 * i) * v, (1240 + 130 * i) * v, 0.036, 0.075);
                    return true;
                case "tok":
                    // A wooden disc struck out from under a pile of them.
                    m.Tone(0, Wave.Triangle, 620 * v, 520 * v, 0.07, 0.34);
                    m.Tone(0, Wave.Sine, 1240 * v, 1100 * v, 0.05, 0.16);
                    m.Hiss(0, 0.012, 0.32, Pass.Bandpass, 1700 * v, 1200, 1.6);
                    m.Tone(0.03, Wave.Sine, 760 * v, 1500 * v, 0.12, 0.09);
                    return true;
                case "timber":
                    // Over it goes: a whistle down, all the way to the road.
                    m.Tone(0, Wave.Sine, 1620 * v, 1500 * v, 0.07, 0.12);
                    m.Tone(0.06, Wave.Sine, 1500 * v, 430 * v, 0.30, 0.15);
                    m.Tone(0.06, Wave.Triangle, 1504 * v, 432 * v, 0.30, 0.05);
                    return true;
                case "whoops":
                    // Somebody big loses her balance: up it goes in a start, and down with her.
                    m.Tone(0, Wave.Sine, 260 * v, 640 * v, 0.13, 0.17);
                    m.Tone(0.12, Wave.Sine, 640 * v, 120 * v, 0.24, 0.20);
                    m.Tone(0.12, Wave.Triangle, 644 * v, 121 * v, 0.24, 0.07);
                    return true;
                case "heave":
                    // Many small ones push as one: a strained little choir.
                    for (int i = 0; i < 3; i++)
                    {
                        m.Tone(0.012 * i, Wave.Triangle, (330 + 74 * i) * v, (430 + 88 * i) * v, 0.15, 0.085);
                        m.Tone(0.15 + 0.012 * i, Wave.Triangle, (430 + 88 * i) * v, (350 + 70 * i) * v, 0.07, 0.05);
                    }
                    m.Hiss(0, 0.14, 0.05, Pass.Bandpass, 900 * v, 1500, 1.4);
                    return true;
                case "snap":
                    // Two long jaws clap shut, and it is its own tail: a dry clack, a little yelp.
                    m.Tone(0, Wave.Triangle, 880 * v, 560 * v, 0.04, 0.30);
                    m.Hiss(0, 0.018, 0.42, Pass.Bandpass, 1900 * v, 1300, 1.3);
                    m.Tone(0.055, Wave.Triangle, 520 * v, 940 * v, 0.06, 0.13);
                    m.Tone(0.11, Wave.Sine, 940 * v, 700 * v, 0.06, 0.10);
                    return true;
                case "wheel":
                    // A crocodile rolls over planks, faster and slower again: knock after knock of its spikes, a low rumble under them.
                    m.Hiss(0.10, 1.15, 0.16, Pass.Lowpass, 260 * v, 420, 0.9);
                    double at = 0.12;
                    for (int i = 0; i < 17; i++)
                    {
                        double loud = 0.10 + 0.13 * Math.Sin(Math.PI * (i + 1) / 18);
                        m.Tone(at, Wave.Triangle, (i % 2 == 0 ? 172 : 144) * v, 96 * v, 0.045, loud);
                        m.Hiss(at, 0.014, loud * 0.8, Pass.Bandpass, 900 * v, 600, 1.2);
                        at += 0.058 + 0.034 * Math.Abs(i - 7) / 9.0;
                    }
                    return true;
                case "boing":
                    // It lets go of its tail and springs straight again.
                    m.Tone(0, Wave.Triangle, 150 * v, 430 * v, 0.055, 0.22);
                    m.Tone(0.05, Wave.Triangle, 430 * v, 230 * v, 0.07, 0.19);
                    m.Tone(0.115, Wave.Triangle, 230 * v, 345 * v, 0.07, 0.13);
                    m.Tone(0.18, Wave.Triangle, 345 * v, 250 * v, 0.09, 0.08);
                    return true;
                case "slap":
                    // The hyena's poster, wet with paste, on somebody's face: a flat smack, and the paste gives after it.
                    m.Hiss(0, 0.030, 0.46, Pass.Bandpass, 2300 * v, 1100, 0.8);
                    m.Tone(0, Wave.Sine, 250 * v, 84 * v, 0.085, 0.40);
                    m.Hiss(0.022, 0.11, 0.20, Pass.Lowpass, 1500 * v, 260, 1.4);
                    m.Tone(0.055, Wave.Sine, 150 * v, 235 * v, 0.05, 0.09);
                    return true;
                case "cackle":
                    // The hyena laughs: four yelps, each jumps up and falls, the whole of it going down.
                    double[] yelps = { 1, 0.90, 0.80, 0.66 };
                    for (int i = 0; i < yelps.Length; i++)
                    {
                        double yelp = 610 * yelps[i] * v, from = 0.125 * i + (i == 3 ? 0.02 : 0), loud = i == 3 ? 0.17 : 0.20;
                        m.Tone(from, Wave.Triangle, yelp * 0.82, yelp * 1.22, 0.032, loud);
                        m.Tone(from + 0.028, Wave.Triangle, yelp * 1.22, yelp * 0.74, i == 3 ? 0.13 : 0.066, loud);
                        m.Tone(from + 0.028, Wave.Sine, yelp * 2.30, yelp * 1.48, i == 3 ? 0.10 : 0.055, 0.047);
                        m.Hiss(from, 0.035, 0.065, Pass.Bandpass, 1300 * v, 900, 1.3);
                    }
                    return true;
                case "wakes":
                    // The hare's ears shoot up: two quick notes, the second one higher, and a flick of paper.
                    m.Hiss(0, 0.035, 0.12, Pass.Bandpass, 2300 * v, 4300, 1.5);
                    m.Tone(0, Wave.Triangle, 520 * v, 780 * v, 0.045, 0.17);
                    m.Tone(0.062, Wave.Triangle, 980 * v, 1240 * v, 0.075, 0.17);
                    m.Tone(0.062, Wave.Sine, 1960 * v, 2460 * v, 0.050, 0.04);
                    return true;
                case "springs":
                    // He is off: a soft spring and the air.
                    m.Tone(0, Wave.Triangle, 128 * v, 404 * v, 0.095, 0.24);
                    m.Tone(0.080, Wave.Triangle, 404 * v, 300 * v, 0.050, 0.10);
                    m.Hiss(0.010, 0.13, 0.17, Pass.Bandpass, 760 * v, 2700, 1.4);
                    return true;
                case "stamps":
                    // The great stamp: a heavy knock, the wet pad under it, and it comes off the paper again.
                    m.Tone(0, Wave.Sine, 158 * v, 46, 0.19, 0.88);
                    m.Tone(0, Wave.Triangle, 316 * v, 118 * v, 0.050, 0.24);
                    m.Hiss(0, 0.055, 0.50, Pass.Lowpass, 2700 * v, 420);
                    m.Hiss(0.012, 0.075, 0.22, Pass.Bandpass, 1450 * v, 560, 0.9);
                    m.Hiss(0.150, 0.055, 0.075, Pass.Bandpass, 820 * v, 2300, 1.7);
                    return true;
                case "folds":
                    // A sheet folded twice, and off it goes.
                    m.Hiss(0, 0.026, 0.20, Pass.Bandpass, 3500 * v, 2700, 2.1);
                    m.Hiss(0.036, 0.026, 0.17, Pass.Bandpass, 4500 * v, 3700, 2.4);
                    m.Hiss(0.070, 0.110, 0.06, Pass.Bandpass, 1700 * v, 3600, 1.7);
                    return true;
                case "oldbell":
                    // The hare's cracked bell: two notes that do not agree, dull, and soon gone.
                    m.Hiss(0, 0.030, 0.20, Pass.Bandpass, 1650 * v, 900, 1.2);
                    m.Tone(0, Wave.Sine, 318 * v, 311 * v, 0.44, 0.27);
                    m.Tone(0, Wave.Sine, 343 * v, 338 * v, 0.36, 0.16);
                    m.Tone(0.002, Wave.Triangle, 746 * v, 729 * v, 0.19, 0.10);
                    m.Tone(0, Wave.Square, 1210 * v, 1160 * v, 0.045, 0.035);
                    return true;
                case "stings":
                    // The mosquito's rapier goes in: a needle through paper, small and dry, for there may be thirty of them in half a second.
                    m.Hiss(0, 0.010, 0.13, Pass.Bandpass, 3900 * v, 2500, 1.4);
                    m.Tone(0, Wave.Triangle, 880 * v, 1160 * v, 0.016, 0.12);
                    m.Tone(0.012, Wave.Sine, 1160 * v, 640 * v, 0.042, 0.12);
                    return true;
                case "slurps":
                    // The last of it through a straw: air and drops, rising.
                    m.Hiss(0, 0.105, 0.24, Pass.Bandpass, 430 * v, 1500 * v, 3.2);
                    m.Tone(0, Wave.Sine, 168 * v, 330 * v, 0.080, 0.17);
                    m.Tone(0.046, Wave.Sine, 262 * v, 500 * v, 0.045, 0.11);
                    m.Tone(0.078, Wave.Sine, 210 * v, 400 * v, 0.038, 0.08);
                    return true;
                case "buzzes":
                    // His wings as he is off: two thin notes that rub on each other, up and away.
                    m.Tone(0, Wave.Square, 238 * v, 322 * v, 0.17, 0.040);
                    m.Tone(0, Wave.Triangle, 476 * v, 644 * v, 0.17, 0.090);
                    m.Tone(0, Wave.Triangle, 492 * v, 668 * v, 0.17, 0.075);
                    m.Tone(0.15, Wave.Triangle, 650 * v, 420 * v, 0.10, 0.070);
                    m.Hiss(0, 0.12, 0.08, Pass.Bandpass, 1500 * v, 3200, 1.3);
                    return true;
                case "knits":
                    // The llama's needle whips over: two clicks of wood, and wool that runs off its ball.
                    m.Tone(0, Wave.Triangle, 540 * v, 470 * v, 0.045, 0.20);
                    m.Tone(0.052, Wave.Triangle, 690 * v, 610 * v, 0.045, 0.17);
                    m.Hiss(0.02, 0.200, 0.13, Pass.Bandpass, 620 * v, 1900 * v, 1.5);
                    return true;
                case "twangs":
                    // His thread is drawn tight in one jerk: a thick string, low, and it hums on for a moment.
                    m.Hiss(0, 0.014, 0.20, Pass.Bandpass, 2300 * v, 1300, 1.2);
                    m.Tone(0, Wave.Triangle, 232 * v, 196 * v, 0.24, 0.27);
                    m.Tone(0, Wave.Triangle, 466 * v, 394 * v, 0.13, 0.12);
                    m.Tone(0, Wave.Sine, 116 * v, 98 * v, 0.17, 0.18);
                    m.Tone(0.004, Wave.Sawtooth, 699 * v, 590 * v, 0.05, 0.035);
                    return true;
                case "tears":
                    // It is torn: wool, no paper, so dull and short, and the ends flick back.
                    m.Hiss(0, 0.055, 0.17, Pass.Bandpass, 1500 * v, 700, 1.3);
                    m.Tone(0.012, Wave.Triangle, 300 * v, 560 * v, 0.045, 0.10);
                    m.Tone(0.050, Wave.Triangle, 380 * v, 700 * v, 0.040, 0.07);
                    return true;
                case "spits":
                    // He spits, without even looking.
                    m.Hiss(0, 0.026, 0.22, Pass.Bandpass, 2100 * v, 900, 1.3);
                    m.Tone(0.003, Wave.Sine, 460 * v, 210 * v, 0.048, 0.13);
                    return true;
                case "wool":
                    // All his wool off him, or on him again: one soft pop.
                    m.Tone(0, Wave.Sine, 142 * v, 330 * v, 0.070, 0.24);
                    m.Hiss(0, 0.105, 0.12, Pass.Lowpass, 1000 * v, 320, 1);
                    m.Tone(0.052, Wave.Sine, 420 * v, 380 * v, 0.040, 0.05);
                    return true;
                case "trips":
                    // One comes down on its nose.
                    m.Tone(0, Wave.Sine, 210 * v, 92 * v, 0.075, 0.20);
                    m.Hiss(0, 0.024, 0.11, Pass.Lowpass, 1100 * v, 320, 1);
                    m.Tone(0.070, Wave.Sine, 150 * v, 84 * v, 0.045, 0.08);
                    return true;
                case "whips":
                    // His scarf flies round two necks, or is drawn tight: cloth through the air, and it claps to.
                    m.Hiss(0, 0.100, 0.21, Pass.Bandpass, 640 * v, 2500 * v, 1.4);
                    m.Hiss(0.094, 0.022, 0.22, Pass.Bandpass, 1500 * v, 800, 1.1);
                    m.Tone(0.094, Wave.Sine, 190 * v, 120 * v, 0.055, 0.13);
                    return true;
                case "bonk":
                    // One hops at the one with the face: small and dull, there are many of them.
                    m.Tone(0, Wave.Sine, 188 * v, 78 * v, 0.07, 0.21);
                    m.Hiss(0, 0.022, 0.08, Pass.Lowpass, 900 * v, 240, 1);
                    return true;
                case "sproing":
                    // The spring of his box shoots up and shivers: long, and lower than the crocodile's.
                    m.Hiss(0, 0.03, 0.16, Pass.Bandpass, 1200 * v, 700, 1.1);
                    m.Tone(0, Wave.Triangle, 96 * v, 372 * v, 0.085, 0.26);
                    for (int i = 0; i < 6; i++)
                    {
                        double fades = 0.17 * Math.Pow(0.72, i), low = (210 + 6 * i) * v, high = (330 - 14 * i) * v;
                        m.Tone(0.080 + 0.058 * i, Wave.Triangle, i % 2 == 0 ? high : low, i % 2 == 0 ? low : high, 0.060, fades);
                    }
                    return true;
                case "gasp_1": case "gasp_2": case "gasp_3":
                {
                    // The mammoth has a cold and it is coming: ah, aah, aaaah, each longer and higher, and the last breaks off at the top.
                    int gasp = name[5] - '1';
                    double[] lasts = { 0.24, 0.39, 0.72 }, sings = { 158, 192, 236 }, climbs = { 1.30, 1.45, 1.80 };
                    double sung = sings[gasp] * v, top = sung * climbs[gasp], breath = lasts[gasp], much = 0.75 + 0.125 * gasp;
                    // The air drawn in, the voice (two that are not quite one: it quivers), the nose.
                    m.Hiss(0, breath, 0.035 * much, Pass.Bandpass, (800 + 250 * gasp) * v, (2000 + 800 * gasp) * v, 1.5, 0.20 * much);
                    m.Tone(0.02, Wave.Sawtooth, sung, top, breath - 0.02, 0.020 * much, 0.050 * much);
                    m.Tone(0.02, Wave.Sawtooth, sung * 1.022, top * 1.022, breath - 0.02, 0.014 * much, 0.038 * much);
                    m.Tone(0.02, Wave.Sine, sung * 5, top * 5, breath - 0.02, 0.014 * much, 0.055 * much);
                    return true;
                }
                case "sneeze":
                    // Out with it: a small "t", then the blast with a trumpet in it that jumps up and falls away, and what is wet comes down last.
                    m.Hiss(0, 0.022, 0.30, Pass.Highpass, 4200 * v, 5200);
                    m.Hiss(0.045, 0.55, 0.60, Pass.Lowpass, 5200 * v, 400);
                    m.Hiss(0.045, 0.50, 0.50, Pass.Bandpass, 2300 * v, 700, 0.7, 0.08);
                    m.Tone(0.045, Wave.Sine, 175 * v, 44, 0.36, 0.60);
                    double[] horns = { 1, 1.007, 1.06 };
                    for (int i = 0; i < horns.Length; i++)
                    {
                        // The third one is out of tune: that is the growl in it.
                        double horn = horns[i] * v, loud = i == 2 ? 0.12 : 0.15;
                        m.Tone(0.050, Wave.Sawtooth, 290 * horn, 660 * horn, 0.085, loud * 0.6, loud);
                        m.Tone(0.118, Wave.Sawtooth, 660 * horn, 610 * horn, 0.16, loud, loud * 0.9);
                        m.Tone(0.260, Wave.Sawtooth, 610 * horn, 185 * horn, 0.38, loud * 0.9, loud * 0.18);
                    }
                    m.Hiss(0.52, 0.42, 0.07, Pass.Bandpass, 3600 * v, 1700, 1, 0.012);
                    for (int i = 0; i < 5; i++)
                    {
                        double drop = 0.60 + 0.072 * i + 0.012 * (i % 2), wet = 0.24 * Math.Pow(0.78, i);
                        m.Hiss(drop, 0.055, wet, Pass.Lowpass, 1900 * v, 380, 1.5);
                        m.Tone(drop, Wave.Sine, (330 + 60 * (i % 3)) * v, 140 * v, 0.050, wet * 0.7);
                    }
                    return true;
                case "deflate":
                    // The air goes out of a balloon somebody has let go: it flutters and whizzes about, slower and slower, and ends in a little "pt".
                    m.Hiss(0, 0.71, 0.09, Pass.Bandpass, 2600 * v, 1000, 1.2, 0.03);
                    double[] whizz = { 780, 1330, 720, 1120, 380 };
                    for (int i = 0; i < 4; i++) m.Tone(0.17 * i, Wave.Triangle, whizz[i] * v, whizz[i + 1] * v, 0.19, 0.075 - 0.012 * i, 0.066 - 0.013 * i);
                    double flap = 0;
                    while (flap < 0.70)
                    {
                        double gone = flap / 0.70, blows = (430 - 190 * gone) * (1 + 0.38 * Math.Sin(2 * Math.PI * 2.1 * gone)) * v;
                        m.Tone(flap, Wave.Sawtooth, blows * 1.18, blows * 0.78, 0.030 + 0.012 * gone, 0.30 - 0.17 * gone);
                        flap += 0.020 + 0.022 * gone * gone;
                    }
                    m.Hiss(0.775, 0.018, 0.22, Pass.Bandpass, 2100 * v, 1400, 1.2);
                    m.Tone(0.775, Wave.Sine, 420 * v, 190 * v, 0.035, 0.16);
                    return true;
                case "honk":
                    // A penguin loses its feet: a short cheeky "wak" through the nose, thin, for there are many of them.
                    m.Tone(0, Wave.Sawtooth, 400 * v, 590 * v, 0.045, 0.045, 0.085);
                    m.Tone(0.022, Wave.Sawtooth, 590 * v, 390 * v, 0.110, 0.085, 0.036);
                    m.Tone(0, Wave.Triangle, 1200 * v, 1770 * v, 0.045, 0.036, 0.075);
                    m.Tone(0.022, Wave.Triangle, 1770 * v, 1170 * v, 0.100, 0.075, 0.022);
                    m.Hiss(0, 0.016, 0.06, Pass.Bandpass, 2400 * v, 1700, 1.4);
                    return true;
                case "slither":
                    // A penguin on its belly over the ice: a soft swish past, a thin edge of glass on it.
                    m.Hiss(0, 0.15, 0.025, Pass.Bandpass, 1500 * v, 3000 * v, 1.1, 0.11);
                    m.Hiss(0.125, 0.22, 0.11, Pass.Bandpass, 3000 * v, 1500 * v, 1.1, 0.012);
                    m.Hiss(0.02, 0.31, 0.06, Pass.Bandpass, 7400 * v, 5400 * v, 6, 0.02);
                    m.Tone(0.05, Wave.Sine, 3300 * v, 2850 * v, 0.24, 0.012, 0.004);
                    return true;
                case "clang":
                    // The huge pan comes down on its rim: iron on the road, short and bright, a thump below it.
                    m.Tone(0, Wave.Sine, 170 * v, 76, 0.12, 0.42);
                    m.Hiss(0, 0.03, 0.32, Pass.Bandpass, 3200 * v, 2200, 1.4);
                    m.Tone(0, Wave.Triangle, 735 * v, 718 * v, 0.24, 0.17);
                    m.Tone(0, Wave.Sine, 1187 * v, 1176 * v, 0.30, 0.11);
                    m.Tone(0, Wave.Sine, 1964 * v, 1950 * v, 0.18, 0.06);
                    return true;
                case "gong":
                    // It rings: a blow has met the pan.
                    m.Hiss(0, 0.035, 0.18, Pass.Bandpass, 1500 * v, 900, 1.2);
                    m.Tone(0, Wave.Sine, 212 * v, 206 * v, 0.85, 0.30);
                    m.Tone(0, Wave.Sine, 337 * v, 333 * v, 0.62, 0.14);
                    m.Tone(0.004, Wave.Triangle, 506 * v, 501 * v, 0.44, 0.08);
                    m.Tone(0, Wave.Sine, 768 * v, 760 * v, 0.28, 0.05);
                    return true;
                case "flip":
                    // Tossed up out of the pan: a quick swish that climbs.
                    m.Hiss(0, 0.17, 0.26, Pass.Bandpass, 900 * v, 3600, 1.6);
                    m.Tone(0.01, Wave.Triangle, 300 * v, 840 * v, 0.13, 0.13);
                    return true;
                case "sizzle":
                    // Hot fat under a pile of them: a thin hiss that dies away, a few drops that spit.
                    m.Hiss(0, 0.70, 0.07, Pass.Highpass, 5200 * v, 7000);
                    for (int i = 0; i < 5; i++) m.Hiss(0.05 + i * 0.11 + 0.03 * (i % 2), 0.02, 0.11, Pass.Bandpass, (4600 + 700 * (i % 3)) * v, 4200, 2.4);
                    return true;
                case "crinkle":
                    // Paper being struck or folded (paper monsters, World/Paper.cs): a few dry crackles.
                    m.Hiss(0, 0.05, 0.22, Pass.Bandpass, 3200 * v, 2600, 2);
                    m.Hiss(0.04, 0.04, 0.16, Pass.Bandpass, 4300 * v, 3700, 2.5);
                    m.Hiss(0.075, 0.06, 0.2, Pass.Bandpass, 2500 * v, 2100, 2);
                    m.Hiss(0.12, 0.05, 0.1, Pass.Highpass, 5000, 7000);
                    return true;
                case "rip":
                    // Paper tearing: a rough rising rasp.
                    m.Hiss(0, 0.24, 0.3, Pass.Bandpass, 1500 * v, 4200, 1.3);
                    m.Hiss(0.03, 0.2, 0.12, Pass.Highpass, 4000, 8000);
                    return true;
                case "paper_land":
                case "thud":
                    // A body hitting the ground.
                    m.Tone(0, Wave.Sine, 95 * v, 38, 0.32, 0.9);
                    m.Hiss(0, 0.2, 0.5, Pass.Lowpass, 900, 120);
                    return true;
                case "whoosh":
                    // A quick lunge through the air.
                    m.Hiss(0, 0.14, 0.22, Pass.Bandpass, 900 * v, 2600, 1.5);
                    return true;
                case "dash":
                    // A dash in a room: a soft push-off from the ground and a short airy rush past the ear.
                    m.Hiss(0, 0.05, 0.1, Pass.Lowpass, 500 * v, 160);
                    m.Hiss(0.01, 0.18, 0.16, Pass.Bandpass, 1400 * v, 650, 1.1);
                    m.Hiss(0.02, 0.1, 0.05, Pass.Highpass, 3500 * v, 2200);
                    return true;
                case "block":
                    // Blow glancing off a guard: a dull knock and a bright ring.
                    m.Tone(0, Wave.Sine, 140 * v, 70, 0.1, 0.45);
                    m.Tone(0, Wave.Triangle, 1900 * v, 1750, 0.3, 0.12);
                    m.Tone(0, Wave.Triangle, 2850 * v, 2700, 0.2, 0.06);
                    return true;
                case "debuff":
                    m.Tone(0, Wave.Triangle, 520 * v, 260, 0.25, 0.12);
                    m.Tone(0.06, Wave.Sine, 390 * v, 190, 0.25, 0.08);
                    return true;
                case "stun":
                {
                    // Dizzy bird chirps.
                    var chirps = new[] { 1568.0, 1319, 1568 };
                    for (int i = 0; i < chirps.Length; i++)
                        m.Tone(i * 0.07, Wave.Sine, chirps[i] * v, chirps[i] * v * 1.06, 0.07, 0.08);
                    return true;
                }
                case "burn":
                    m.Hiss(0, 0.35, 0.3, Pass.Bandpass, 700 * v, 2400, 0.8);
                    m.Hiss(0.05, 0.25, 0.12, Pass.Highpass, 3000, 6000);
                    return true;
                case "freeze":
                {
                    // Ice cracking: glassy tinkles.
                    var tinkles = new[] { 2637.0, 3136, 2349 };
                    for (int i = 0; i < tinkles.Length; i++)
                        m.Tone(i * 0.035, Wave.Triangle, tinkles[i] * v, tinkles[i] * v * 0.97, 0.18, 0.06);
                    m.Hiss(0, 0.08, 0.2, Pass.Highpass, 5000, 8000);
                    return true;
                }
                case "splash":
                    m.Hiss(0, 0.3, 0.3, Pass.Lowpass, 2400 * v, 500, 1.2);
                    m.Tone(0, Wave.Sine, 600 * v, 1400, 0.08, 0.1);
                    return true;
                case "gust":
                    m.Hiss(0, 0.4, 0.22, Pass.Bandpass, 500 * v, 1800, 2.5);
                    return true;
                case "quake":
                    m.Tone(0, Wave.Sine, 70 * v, 35, 0.4, 0.6);
                    m.Hiss(0, 0.35, 0.3, Pass.Lowpass, 600, 80);
                    return true;
                case "zap":
                    m.Tone(0, Wave.Sawtooth, 1800 * v, 200, 0.12, 0.1);
                    m.Hiss(0, 0.15, 0.25, Pass.Highpass, 3000, 1500);
                    m.Tone(0.06, Wave.Square, 900 * v, 120, 0.08, 0.06);
                    return true;
                case "holy":
                    foreach (double n in new[] { 1047.0, 1319, 1568 }) m.Tone(0, Wave.Sine, n * v, n * v, 0.45, 0.06);
                    m.Hiss(0, 0.3, 0.06, Pass.Highpass, 5000, 9000);
                    return true;
                case "void":
                    m.Tone(0, Wave.Sine, 220 * v, 55, 0.35, 0.35);
                    m.Tone(0, Wave.Sawtooth, 110 * v, 60, 0.3, 0.05);
                    return true;
                // --- The mask climb's quiet events (2026-12-21, Fx/SfxClimb.cs plays them, never two in one moment) ---
                case "stamp":
                    // A stamp slammed on the paper (wave, floor, twist, boss): a soft knock and a dry paper slap.
                    m.Tone(0, Wave.Sine, 170 * v, 70, 0.11, 0.42);
                    m.Hiss(0, 0.07, 0.3, Pass.Lowpass, 2400, 350);
                    m.Hiss(0.005, 0.04, 0.1, Pass.Bandpass, 3000 * v, 2200, 1.5);
                    return true;
                case "join":
                    // Two pieces of one mask joining in the row: a small rising snap and a ping.
                    m.Tone(0, Wave.Triangle, 660 * v, 990 * v, 0.07, 0.12);
                    m.Tone(0.045, Wave.Sine, 1320 * v, 1320 * v, 0.1, 0.08);
                    m.Hiss(0, 0.035, 0.08, Pass.Bandpass, 3200, 2600, 2);
                    return true;
                case "deal":
                    // Three cards dealt onto the table: three quick paper flicks.
                    for (int i = 0; i < 3; i++) m.Hiss(i * 0.07, 0.06, 0.3, Pass.Bandpass, (2200 + 300 * i) * v, 1400, 1.4);
                    return true;
                case "tick":
                    // One step of a number counting up (the ink on the result).
                    m.Tone(0, Wave.Triangle, 2100 * v, 1900, 0.035, 0.07);
                    return true;
                // --- The bosses' moves (2026-12-21), one each, played through Once ---
                case "boss_charge":
                    // The Thornheart backs off to charge: a low growl and a scrape of feet.
                    m.Tone(0, Wave.Sawtooth, 95 * v, 62, 0.5, 0.16);
                    m.Tone(0.02, Wave.Square, 70 * v, 48, 0.42, 0.06);
                    m.Hiss(0.05, 0.35, 0.12, Pass.Lowpass, 900 * v, 250);
                    return true;
                case "boss_call":
                    // The Stormcoil calls: a rising crackle and a far thunder roll.
                    m.Tone(0, Wave.Square, 180 * v, 720 * v, 0.28, 0.05);
                    m.Hiss(0, 0.22, 0.16, Pass.Bandpass, 2600 * v, 5200, 2);
                    m.Hiss(0.18, 0.55, 0.2, Pass.Lowpass, 260 * v, 90);
                    return true;
                case "boss_freeze":
                    // The Frostbinder casts at the row: a glassy shimmer that climbs.
                    m.Tone(0, Wave.Sine, 1320 * v, 1980 * v, 0.32, 0.07);
                    m.Tone(0.06, Wave.Triangle, 2640 * v, 3520 * v, 0.26, 0.05);
                    m.Hiss(0, 0.3, 0.06, Pass.Highpass, 5000 * v, 8000);
                    return true;
                case "cue":
                    // A cue sign coming up: two soft bell notes, G and D (the music's key).
                    m.Tone(0, Wave.Sine, 784 * v, 784 * v, 0.09, 0.1);
                    m.Tone(0.07, Wave.Sine, 1175 * v, 1175 * v, 0.16, 0.09);
                    return true;
                case "pluck":
                    // One hit of a leaping shot: a short dry pluck; MaskClimbJumps.cs climbs a scale with it.
                    m.Tone(0, Wave.Triangle, 392 * v, 372 * v, 0.055, 0.15);
                    m.Tone(0, Wave.Sine, 784 * v, 760 * v, 0.035, 0.06);
                    m.Hiss(0, 0.018, 0.16, Pass.Bandpass, 2600, 1800, 1.2);
                    return true;
                case "ring":
                    // The ring round a big one of the road closes: one knock of a ladder that climbs (RoadFx.StepRings).
                    m.Tone(0, Wave.Triangle, 330 * v, 316 * v, 0.11, 0.2);
                    m.Tone(0, Wave.Sine, 660 * v, 640 * v, 0.08, 0.11);
                    m.Hiss(0, 0.02, 0.1, Pass.Bandpass, 1800, 1200, 1.2);
                    return true;
                case "tap":
                    // A drawn block landing in the row: the softest paper tap.
                    m.Hiss(0, 0.04, 0.06, Pass.Lowpass, 1400 * v, 300);
                    m.Tone(0, Wave.Sine, 260 * v, 170, 0.045, 0.06);
                    return true;
                default:
                    return false;
            }
        }

        enum Wave { Sine, Square, Sawtooth, Triangle }

        enum Pass { Lowpass, Highpass, Bandpass }

        /// <summary>
        /// One sound's voices, rendered the way WebAudio plays them: tone() is an oscillator whose frequency glides
        /// exponentially from `from` to `to` over `dur`; hiss() is white noise through a biquad filter whose cutoff
        /// glides the same way. Both have an exponential gain envelope 0.0001 -> vol (8 ms / 6 ms) -> 0.0001 at `dur`.
        /// With `last` a voice does not die away: it goes from vol to `last`, louder or softer, and is let go in its last 25 ms
        /// (a breath that swells, a horn that is held).
        /// </summary>
        sealed class Mix
        {
            struct Voice
            {
                public bool Noise;
                public Wave Wave;
                public Pass Pass;
                public double T, Dur, Vol, From, To, Q, Last;
            }

            /// <summary>Where the gain envelopes start and end (an exponential ramp can't reach 0).</summary>
            const double Floor = 0.0001;
            const double ToneAttack = 0.008, HissAttack = 0.006, LetGo = 0.025;
            /// <summary>Sources stop 20 ms after their ramps end.</summary>
            const double Tail = 0.02;
            /// <summary>Noise runs out early: the web plays a 1 s buffer from a random offset of up to 0.5 s (0.25 on average).</summary>
            const double NoiseSeconds = 0.75;
            /// <summary>WebAudio scales its band-limited square and sawtooth so their ringing peaks at 1.</summary>
            const double EdgeLevel = 0.85;

            readonly List<Voice> voices = new List<Voice>();

            public void Tone(double t, Wave type, double from, double to, double dur, double vol, double last = 0) =>
                voices.Add(new Voice { Wave = type, T = t, Dur = dur, Vol = vol, From = from, To = to, Last = last });

            public void Hiss(double t, double dur, double vol, Pass filter, double from, double to, double q = 1, double last = 0) =>
                voices.Add(new Voice { Noise = true, Pass = filter, T = t, Dur = dur, Vol = vol, From = from, To = to, Q = q, Last = last });

            public void Arpeggio(double t, double[] notes, double step, Wave type, double vol, double len = 0.25)
            {
                for (int i = 0; i < notes.Length; i++) Tone(t + i * step, type, notes[i], notes[i], len, vol);
            }

            public bool SameAs(Mix other)
            {
                if (voices.Count != other.voices.Count) return false;
                for (int i = 0; i < voices.Count; i++)
                {
                    Voice a = voices[i], b = other.voices[i];
                    if (a.Noise != b.Noise || a.Wave != b.Wave || a.Pass != b.Pass || a.T != b.T || a.Dur != b.Dur ||
                        a.Vol != b.Vol || a.From != b.From || a.To != b.To || a.Q != b.Q || a.Last != b.Last)
                        return false;
                }
                return true;
            }

            public float[] Render(System.Random rng)
            {
                double end = 0;
                foreach (var v in voices) end = Math.Max(end, v.T + v.Dur + Tail);
                var mix = new double[Math.Max(1, (int)Math.Ceiling(end * Rate))];
                foreach (var v in voices)
                {
                    if (v.Noise) RenderHiss(mix, v, rng);
                    else RenderTone(mix, v);
                }
                var data = new float[mix.Length];
                for (int i = 0; i < mix.Length; i++) data[i] = Limit(mix[i] * Volume);
                return data;
            }

            static void RenderTone(double[] mix, in Voice v)
            {
                int start = (int)Math.Round(v.T * Rate);
                int count = Math.Min(mix.Length - start, (int)Math.Round((v.Dur + Tail) * Rate));
                var env = new Envelope(v, ToneAttack);
                double phase = 0;
                for (int i = 0; i < count; i++)
                {
                    double dt = env.Freq / Rate;
                    mix[start + i] += Osc(v.Wave, phase, dt) * env.Gain;
                    phase += dt;
                    if (phase >= 1) phase -= 1;
                    env.Step();
                }
            }

            static void RenderHiss(double[] mix, in Voice v, System.Random rng)
            {
                int start = (int)Math.Round(v.T * Rate);
                int count = Math.Min(mix.Length - start, (int)Math.Round((v.Dur + Tail) * Rate));
                int noiseLength = (int)Math.Round(NoiseSeconds * Rate);
                var env = new Envelope(v, HissAttack);
                // WebAudio reads Q in dB for lowpass/highpass, as is for bandpass.
                double q = v.Pass == Pass.Bandpass ? v.Q : Math.Pow(10, v.Q / 20);
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int i = 0; i < count; i++)
                {
                    double x = i < noiseLength ? rng.NextDouble() * 2 - 1 : 0;
                    // RBJ biquad coefficients (WebAudio spec), recomputed every sample as the cutoff glides.
                    double w = 2 * Math.PI * Math.Min(env.Freq, Rate * 0.5) / Rate;
                    double cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
                    double b0, b1, b2;
                    switch (v.Pass)
                    {
                        case Pass.Lowpass:
                            b0 = (1 - cos) / 2;
                            b1 = 1 - cos;
                            b2 = b0;
                            break;
                        case Pass.Highpass:
                            b0 = (1 + cos) / 2;
                            b1 = -(1 + cos);
                            b2 = b0;
                            break;
                        default:
                            b0 = alpha;
                            b1 = 0;
                            b2 = -alpha;
                            break;
                    }
                    double a0 = 1 + alpha, a1 = -2 * cos, a2 = 1 - alpha;
                    double y = (b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                    x2 = x1;
                    x1 = x;
                    y2 = y1;
                    y1 = y;
                    mix[start + i] += y * env.Gain;
                    env.Step();
                }
            }

            /// <summary>
            /// The two automations per sample. Frequency: `from` -> max(20, `to`) exponentially over `dur`, then holds.
            /// Gain: Floor -> vol over the attack, -> Floor at `dur`, then holds (all exponential); with `last` vol -> last, and
            /// from there to Floor in the last 25 ms.
            /// </summary>
            struct Envelope
            {
                public double Freq, Gain;
                readonly double to, glide, vol, up, down, off;
                readonly int attack, leave, ramp;
                int i;

                public Envelope(in Voice v, double attackSeconds)
                {
                    ramp = Math.Max(2, (int)Math.Round(v.Dur * Rate));
                    attack = Math.Max(1, Math.Min(ramp - 1, (int)Math.Round(attackSeconds * Rate)));
                    to = Math.Max(20, v.To);
                    vol = v.Vol;
                    Freq = v.From;
                    glide = Math.Pow(to / v.From, 1.0 / ramp);
                    Gain = Floor;
                    up = Math.Pow(vol / Floor, 1.0 / attack);
                    leave = v.Last > 0 ? Math.Max(attack + 1, ramp - (int)Math.Round(LetGo * Rate)) : ramp;
                    down = Math.Pow((v.Last > 0 ? v.Last : Floor) / vol, 1.0 / (leave - attack));
                    off = v.Last > 0 ? Math.Pow(Floor / v.Last, 1.0 / Math.Max(1, ramp - leave)) : 1;
                    i = 0;
                }

                public void Step()
                {
                    i++;
                    Freq = i < ramp ? Freq * glide : to;
                    if (i < attack) Gain *= up;
                    else if (i == attack) Gain = vol;
                    else if (i < ramp) Gain *= i <= leave ? down : off;
                    else Gain = Floor;
                }
            }

            /// <summary>One oscillator sample at phase p (0..1), with WebAudio's wave shapes and starting phases.</summary>
            static double Osc(Wave type, double p, double dt)
            {
                switch (type)
                {
                    case Wave.Sine:
                        return Math.Sin(2 * Math.PI * p);
                    case Wave.Square:
                    {
                        double s = p < 0.5 ? 1 : -1;
                        s += Blep(p, dt);
                        s -= Blep(Wrap(p + 0.5), dt);
                        return s * EdgeLevel;
                    }
                    case Wave.Sawtooth:
                    {
                        // Rises from 0 at phase 0, drops from +1 to -1 at phase 0.5.
                        double q = Wrap(p + 0.5);
                        return (2 * q - 1 - Blep(q, dt)) * EdgeLevel;
                    }
                    default:
                        return p < 0.25 ? 4 * p : p < 0.75 ? 2 - 4 * p : 4 * p - 4;
                }
            }

            static double Wrap(double x) => x >= 1 ? x - 1 : x;

            /// <summary>PolyBLEP: rounds a hard edge over a sample each side, so square and saw don't alias.</summary>
            static double Blep(double t, double dt)
            {
                if (t < dt)
                {
                    t /= dt;
                    return t + t - t * t - 1;
                }
                if (t > 1 - dt)
                {
                    t = (t - 1) / dt;
                    return t * t + t + t + 1;
                }
                return 0;
            }

            /// <summary>Soft limit above 0.8 so stacked voices never clip (WebAudio would hard-clip at 1).</summary>
            static float Limit(double x)
            {
                const double knee = 0.8;
                double a = Math.Abs(x);
                if (a <= knee) return (float)x;
                a = knee + (1 - knee) * Math.Tanh((a - knee) / (1 - knee));
                return (float)(x < 0 ? -a : a);
            }
        }
    }
}
