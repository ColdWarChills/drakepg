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

        /// <summary>A menu sound: plays at the "Menu sounds" volume, not the game's.</summary>
        public static void Menu(string name) => PlayImpl(name, true);

        static partial void PlayImpl(string name, bool menu);
    }
}
