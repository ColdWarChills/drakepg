using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// One colour for each hero of the road (2026-12-26, the designer's "better feedback on what I'm doing"): his numbers, the band round him when his block is pressed, whom
    /// that block hits and how far it reaches are in it, and nothing else of a fight is. So one sees who did what while a crowd stands all over it. Purple is the crowd's own,
    /// gold the closing ring's, deep red what the heroes lose, green what they get back. Any two of them can be told apart (measured; the nearest are Frost and Stone, and for
    /// eyes that mix up red and green Fire and Thorn). The old climb keeps its own lights (MaskClimbScreen.Light).
    /// </summary>
    internal static class RoadHue
    {
        // By the mask's number: Ranger, Fire, Necro, Thorn, Storm, Frost, Stone, Shell, Ram, Fang, Hyena, Hare, Mosquito, Llama.
        static readonly Color[] Hues =
        {
            Design.Hex(0x55abff), Design.Hex(0xffb52e), Design.Hex(0xd9bfff), Design.Hex(0xa4f060), Design.Hex(0xfff08c), Design.Hex(0x7fecf5),
            Design.Hex(0xfff3dc), Design.Hex(0x9ff0d6), Design.Hex(0xff6a48), Design.Hex(0xcfe3fa), Design.Hex(0xff74d0), Design.Hex(0x14c8a2),
            Design.Hex(0xc300ff), Design.Hex(0x3a5cff)
        };

        public static Color Of(int kind) => kind >= 0 && kind < Hues.Length ? Hues[kind] : Color.white;

        /// <summary>The same as light on the ground: there the brown road made the mosquito's violet as pink as the hyena is.</summary>
        public static Color Light(int kind) => kind == Drakepg.Rules.RoadFight.Mosquito ? Violet : Of(kind);
        static readonly Color Violet = new Color(.46f, .12f, 2.1f);

        /// <summary>The same as letters: the llama's blue is so deep that his words were lost before the dark wood (2.1 to 1; now 2.7, and still as far from Ranger's as Frost's from Stone's).</summary>
        public static Color Word(int kind) => kind == Drakepg.Rules.RoadFight.Llama ? Royal : Of(kind);
        static readonly Color Royal = Design.Hex(0x5472ff);
    }
}
