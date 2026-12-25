using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The light of the climb's paper places (2026-12-22): the lit middle, the lamps spells burn, the waves that run through
    /// the floor's sheets and the light that runs out under them. One set for everything (Resources/Fx/PaperLight.cginc):
    /// the floor, the figures, the masks, the standing cut-outs and what spells leave. All places are stage px on the
    /// floor. It runs on the fight's own time, so the player's slow motion slows it too.
    /// </summary>
    public static class PaperLight
    {
        const int Lamps = 6, Waves = 5, Runs = 3;

        /// <summary>One lamp: it flares up and dies, or burns as long as something holds it (a shot in flight).</summary>
        public sealed class Lamp
        {
            public Vector2 At;
            public Color Colour;
            public float Reach, Power, High, Age, Life, Rise;
            /// <summary>Held: burns until Drop; its place is set by whoever holds it.</summary>
            public bool Held;
            internal float Now;
            /// <summary>Its number: of two that burn alike the older one keeps its place.</summary>
            internal int Born;
            /// <summary>Let go: it dies down in `seconds`.</summary>
            public void Drop(float seconds = .18f)
            {
                if (!Held) return;
                Held = false;
                Age = Rise;
                Life = Rise + seconds;
            }
        }

        sealed class Wave { public Vector2 At; public float High, From, To, Wide, Age, Life; public bool Pit; }
        sealed class Run { public Vector2 At; public Color Colour; public float Power, From, To, Wide, Age, Life; }

        static int births;
        static readonly List<Lamp> lamps = new List<Lamp>();
        static readonly List<Wave> waves = new List<Wave>();
        static readonly List<Run> runs = new List<Run>();
        static readonly Vector4[] lampAt = new Vector4[Lamps], lampCol = new Vector4[Lamps], waveAt = new Vector4[Waves],
            waveOf = new Vector4[Waves], runAt = new Vector4[Runs], runCol = new Vector4[Runs];
        static readonly int MidId = Shader.PropertyToID("_PaperMid"), SunId = Shader.PropertyToID("_PaperSun"), DuskId = Shader.PropertyToID("_PaperDusk"),
            LampAtId = Shader.PropertyToID("_PaperLampAt"), LampColId = Shader.PropertyToID("_PaperLampCol"), WaveAtId = Shader.PropertyToID("_PaperWaveAt"),
            WaveOfId = Shader.PropertyToID("_PaperWaveOf"), RunAtId = Shader.PropertyToID("_PaperRunAt"), RunColId = Shader.PropertyToID("_PaperRunCol"),
            CountId = Shader.PropertyToID("_PaperCount"), OutId = Shader.PropertyToID("_PaperOut"), WaysId = Shader.PropertyToID("_PaperWays"), ShadedId = Shader.PropertyToID("_PaperShaded"), OwnId = Shader.PropertyToID("_PaperOwn");

        /// <summary>The middle of the light on the floor, how far it reaches and how flat the floor lies.</summary>
        public static Vector2 Mid { get; private set; } = new Vector2(800, 330);
        public static float Reach { get; private set; } = 520;
        public static float Squash { get; private set; } = .55f;

        /// <summary>The place's own light; everything spells left in the last place is gone. `own`: the figures show the very colours of their
        /// pictures there, and only spells light them.</summary>
        public static void Place(Vector2 mid, float reach, float squash, Color sun, float strength, Color dusk, bool own = false)
        {
            Shader.SetGlobalFloat(OwnId, own ? 1 : 0);
            Mid = mid;
            Reach = reach;
            Squash = squash;
            lamps.Clear();
            waves.Clear();
            runs.Clear();
            Shader.SetGlobalVector(MidId, new Vector4(mid.x, mid.y, reach, squash));
            Shader.SetGlobalVector(SunId, new Vector4(sun.r, sun.g, sun.b, strength));
            Shader.SetGlobalVector(DuskId, new Vector4(dusk.r, dusk.g, dusk.b, 1));
            Shader.SetGlobalVector(OutId, Vector4.zero);
            Send();
        }

        /// <summary>The light walks along with the team (the road, Fx/RoadStage.cs): only its middle moves, what burns goes on burning.</summary>
        public static void Follow(Vector2 mid)
        {
            Mid = mid;
            Shader.SetGlobalVector(MidId, new Vector4(mid.x, mid.y, Reach, Squash));
        }

        /// <summary>The light ends on the way (PaperField): `up` floor px up the roads' far legs from the landing at `at`. `ways`: how
        /// many roads; where their far legs begin on the side; how far up the one straight ahead; half their width.
        /// `figure`: what a figure's own colours are multiplied by behind that line; `left`: the light left there on the floor.</summary>
        public static void Dark(Vector2 at, float up, Color figure, float left, Vector4 ways)
        {
            Shader.SetGlobalVector(OutId, new Vector4(at.x, at.y, Squash, up));
            Shader.SetGlobalVector(WaysId, ways);
            Shader.SetGlobalVector(ShadedId, new Vector4(figure.r, figure.g, figure.b, left));
        }

        /// <summary>A flare: up in `rise`, gone after `life`.</summary>
        public static Lamp Flash(Vector2 at, Color colour, float power, float reach, float life, float high = 50, float rise = .03f)
        {
            var l = new Lamp { At = at, Colour = colour, Power = power, Reach = reach, Life = life, High = high, Rise = rise, Born = births++ };
            lamps.Add(l);
            return l;
        }

        /// <summary>A lamp that burns until it is dropped (a shot in flight, a mask about to answer).</summary>
        public static Lamp Hold(Vector2 at, Color colour, float power, float reach, float high = 50)
        {
            var l = Flash(at, colour, power, reach, 1, high, .06f);
            l.Held = true;
            return l;
        }

        /// <summary>A place is free for one more wave: nothing has to be taken away for it.</summary>
        public static bool Room => waves.Count < Waves;

        /// <summary>A ring that runs out through the sheets: `high` sheets at its start, from `from` to `to` px wide.</summary>
        public static void Ripple(Vector2 at, float high, float to, float wide, float life, float from = 0, float wait = 0) =>
            waves.Add(new Wave { At = at, High = high, From = from, To = to, Wide = wide, Life = life, Age = -wait });

        /// <summary>The floor pressed in (`high` under 0) or pushed up under a blow, springing back.</summary>
        public static void Press(Vector2 at, float high, float radius, float life, float wait = 0) =>
            waves.Add(new Wave { At = at, High = high, To = radius, Life = life, Age = -wait, Pit = true });

        /// <summary>Light that runs out from a spot under the sheets, seen at every edge it passes.</summary>
        public static void RunOut(Vector2 at, Color colour, float power, float to, float wide, float life, float from = 0, float wait = 0) =>
            runs.Add(new Run { At = at, Colour = colour, Power = power, From = from, To = to, Wide = wide, Life = life, Age = -wait });

        public static void Step(float dt)
        {
            for (int i = lamps.Count - 1; i >= 0; i--)
            {
                var l = lamps[i];
                l.Age += dt;
                if (!l.Held && l.Age >= l.Life) { lamps.RemoveAt(i); continue; }
                float up = Mathf.Clamp01(l.Age / Mathf.Max(.001f, l.Rise));
                float down = l.Held || l.Age <= l.Rise ? 1 : 1 - (l.Age - l.Rise) / Mathf.Max(.001f, l.Life - l.Rise);
                l.Now = l.Power * up * down * down;
            }
            for (int i = waves.Count - 1; i >= 0; i--) if ((waves[i].Age += dt) >= waves[i].Life) waves.RemoveAt(i);
            for (int i = runs.Count - 1; i >= 0; i--) if ((runs[i].Age += dt) >= runs[i].Life) runs.RemoveAt(i);
            Send();
        }

        /// <summary>How high it stands now, in sheets.</summary>
        static float Height(Wave w)
        {
            float u = Mathf.Clamp01(w.Age / w.Life);
            // A pit: down in a blink, back up with a little give past level.
            if (w.Pit) return w.High * (w.Age < 0 ? 0 : w.Age < .05f ? w.Age / .05f : Mathf.Cos((u - .05f / w.Life) * 7.5f) * Mathf.Pow(1 - u, 2.2f));
            return w.Age < 0 ? 0 : w.High * Mathf.Min(1, w.Age / .04f) * Mathf.Pow(1 - u, 1.4f);
        }

        /// <summary>The one nobody will miss: the lowest now. One that has only just begun counts as high as it is going to be.</summary>
        static int Weakest()
        {
            int least = 0;
            float low = float.MaxValue;
            for (int i = 0; i < waves.Count; i++)
            {
                float high = Mathf.Abs(waves[i].Age < .05f ? waves[i].High : Height(waves[i]));
                if (high < low) { low = high; least = i; }
            }
            return least;
        }

        static void Send()
        {
            // The strongest few of each; the rest wait (of the light that runs out a late chain keeps its newest).
            if (lamps.Count > Lamps) lamps.Sort((a, b) => a.Now == b.Now ? a.Born.CompareTo(b.Born) : b.Now.CompareTo(a.Now));
            while (waves.Count > Waves) waves.RemoveAt(Weakest());
            while (runs.Count > Runs) runs.RemoveAt(0);
            int n = Mathf.Min(Lamps, lamps.Count);
            for (int i = 0; i < n; i++)
            {
                var l = lamps[i];
                lampAt[i] = new Vector4(l.At.x, l.At.y, l.Reach, l.Now);
                lampCol[i] = new Vector4(l.Colour.r, l.Colour.g, l.Colour.b, l.High);
            }
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i];
                float u = Mathf.Clamp01(w.Age / w.Life);
                if (w.Pit)
                {
                    waveAt[i] = new Vector4(w.At.x, w.At.y, w.To * (.7f + .3f * Mathf.Min(1, u * 5)), 0);
                    waveOf[i] = new Vector4(Height(w), 1, 0, 0);
                }
                else
                {
                    float go = 1 - Mathf.Pow(1 - u, 2.1f);
                    waveAt[i] = new Vector4(w.At.x, w.At.y, Mathf.Lerp(w.From, w.To, go), w.Wide * (.75f + .7f * u));
                    waveOf[i] = new Vector4(Height(w), 0, 0, 0);
                }
            }
            for (int i = 0; i < runs.Count; i++)
            {
                var r = runs[i];
                float u = Mathf.Clamp01(r.Age / r.Life), go = 1 - Mathf.Pow(1 - u, 1.9f);
                runAt[i] = new Vector4(r.At.x, r.At.y, Mathf.Lerp(r.From, r.To, go), r.Wide * (.8f + .6f * u));
                runCol[i] = new Vector4(r.Colour.r, r.Colour.g, r.Colour.b, r.Age < 0 ? 0 : r.Power * Mathf.Min(1, r.Age / .05f) * Mathf.Pow(1 - u, 1.2f));
            }
            Shader.SetGlobalVectorArray(LampAtId, lampAt);
            Shader.SetGlobalVectorArray(LampColId, lampCol);
            Shader.SetGlobalVectorArray(WaveAtId, waveAt);
            Shader.SetGlobalVectorArray(WaveOfId, waveOf);
            Shader.SetGlobalVectorArray(RunAtId, runAt);
            Shader.SetGlobalVectorArray(RunColId, runCol);
            Shader.SetGlobalVector(CountId, new Vector4(n, waves.Count, runs.Count, 0));
        }
    }
}
