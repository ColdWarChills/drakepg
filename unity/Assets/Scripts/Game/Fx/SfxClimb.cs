using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    public static partial class Sfx
    {
        /// <summary>When each sound played through Once last started (unscaled seconds).</summary>
        static readonly Dictionary<string, float> onceAt = new Dictionary<string, float>();

        /// <summary>
        /// A world sound that never stacks (the mask climb's quiet events, 2026-12-21): skipped when the same name started
        /// less than `gap` seconds ago, so many of one event in a frame (a group bouncing, ticks of a count) are one sound.
        /// Sounds played through Play are untouched by it.
        /// </summary>
        public static void Once(string name, float pitch = 1, float gap = .06f)
        {
            if (!Application.isPlaying) return;
            float now = Time.unscaledTime;
            // A new play session restarts the clock: a stamp from the one before (since < 0) doesn't count.
            if (onceAt.TryGetValue(name, out float at) && now - at >= 0 && now - at < gap) return;
            onceAt[name] = now;
            Play(name, pitch);
        }
    }
}
