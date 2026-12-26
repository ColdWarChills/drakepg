namespace Drakepg
{
    /// <summary>
    /// Synthesized sounds by name (src/ui/sfx.ts). Two groups, each with its own volume in Options: `Play` for what
    /// happens in the world or a fight (hits, steps, loot, jingles: "Sound"), `Menu` for the answer to pressing or
    /// opening something on a button or panel (clicks, denied, a panel opening, a page turn, gear on and off in the bag,
    /// a shop's coin: "Menu sounds"). One name can be in both: the place that plays it picks the group.
    /// </summary>
    public static partial class Sfx
    {
        public static void Play(string name) => PlayImpl(name, false);

        /// <summary>A world sound played higher (pitch above 1) or lower: the mask climb raises its hits with the chain size.</summary>
        public static void Play(string name, float pitch)
        {
            nextPitch = pitch;
            try { PlayImpl(name, false); }
            finally { nextPitch = 1; }
        }

        /// <summary>The pitch the next sound plays at on top of its own (1 = as made).</summary>
        static float nextPitch = 1;

        /// <summary>How loud the world's sounds are that are asked for now, on top of their volume (1 = as set). Whoever turns it down puts it back at once.</summary>
        internal static float Soft = 1;

        /// <summary>A menu sound: plays at the "Menu sounds" volume, not the game's.</summary>
        public static void Menu(string name) => PlayImpl(name, true);

        static partial void PlayImpl(string name, bool menu);
    }
}
