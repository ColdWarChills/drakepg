using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The time of day on the road (2027-01-01). Five fights in a row stood in the wood and five in the fen, all ten of them in the same late sun, so that the second looked like the
    // fourth. Now a day goes by in each of the two: morning, noon, late sun, dusk, and the giant comes at night. It is a matter of colours alone: the light behind the trees and the
    // ground there (PaperFar.shader), and how much of its own colours each row of trees before it keeps. The road, the heroes and the monsters stay as bright as ever, and no shader
    // knows of it, so nothing new has to be got ready before a fight.
    internal sealed partial class RoadStage
    {
        internal enum Hour { Morning, Noon, Late, Dusk, Night, Mist }

        /// <summary>`Sky`: the light far back, then the leaves before it, the farthest first. `Ground`: the ground behind the trees, the farthest first. `Trees`: what a row keeps of its
        /// colours (white: all), the farthest first, then the leaves that hang from above, then what grows at the road's edge. `Bank`: the bushes right behind the road, in the wood.
        /// `Shine`: the light on the water, in the fen.</summary>
        sealed class Tone { public long[] Sky, Ground, Trees; public long Bank = 0x263f3b, Shine = 0x86906a; }

        static readonly long[] AsPainted = { 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff };

        // By Hour. The third is the light all of it was painted for; nothing here is violet (raccoons, tadpoles and the crocodile are) and nothing as red as a ring that closes.
        static readonly Tone[] WoodTones =
        {
            new Tone { Sky = new long[] { 0xe9e2b4, 0x8fab94, 0x4f7c70, 0x2b4f52 }, Ground = new long[] { 0x5f8070, 0x37564c }, Trees = new long[] { 0xf4fff0, 0xf0ffec, 0xf0ffec, 0xeaffe6, 0xffffff }, Bank = 0x2c4a3a },
            new Tone { Sky = new long[] { 0xcdd48a, 0x7b9762, 0x456a52, 0x24453b }, Ground = new long[] { 0x55724f, 0x2f4a3a }, Trees = new long[] { 0xe6ffd2, 0xe0fbcc, 0xdcf6c8, 0xd6f0c4, 0xf2ffe6 }, Bank = 0x274a33 },
            new Tone { Sky = new long[] { 0xd0a97a, 0x6f8282, 0x3f5a6a, 0x25354c }, Ground = new long[] { 0x4e6670, 0x2d4250 }, Trees = AsPainted },
            new Tone { Sky = new long[] { 0xe8ab92, 0x8f7a82, 0x525b73, 0x2c3652 }, Ground = new long[] { 0x5f6476, 0x383f55 }, Trees = new long[] { 0xffe8ec, 0xffe2e6, 0xfadee4, 0xf4d8e0, 0xfff0ee }, Bank = 0x2c3a44 },
            new Tone { Sky = new long[] { 0xa6cbd8, 0x527a8e, 0x2c4c64, 0x15273c }, Ground = new long[] { 0x35525f, 0x1f3342 }, Trees = new long[] { 0xa8ccf0, 0x9cc0e6, 0x92b4da, 0x8aaccf, 0xb4d0ee }, Bank = 0x1a2f36 },
            new Tone { Sky = new long[] { 0xc3cfd0, 0x8799a0, 0x566d79, 0x334655 }, Ground = new long[] { 0x5d717b, 0x38495a }, Trees = new long[] { 0xe8f2ff, 0xe2eeff, 0xdfeafa, 0xd8e6f6, 0xeef4ff }, Bank = 0x2a3f44 }
        };
        static readonly Tone[] FenTones =
        {
            new Tone { Sky = new long[] { 0xd3ddc8, 0x8aa69a, 0x52797a, 0x2e4d57 }, Ground = new long[] { 0x6d8d84, 0x4c6f70 }, Trees = new long[] { 0xeefff8, 0xe6fff8, 0xe0faf2, 0xdcf4ec, 0xf4fff8 }, Shine = 0xb9ccb8 },
            new Tone { Sky = new long[] { 0xe6d27c, 0x92945a, 0x4f6b4a, 0x254238 }, Ground = new long[] { 0x6c7c4f, 0x45603f }, Trees = new long[] { 0xfcffd8, 0xf6ffd2, 0xf0facc, 0xe8f2c6, 0xffffe6 }, Shine = 0xd0c878 },
            new Tone { Sky = new long[] { 0xc4b478, 0x688268, 0x355857, 0x1c3240 }, Ground = new long[] { 0x4c6a58, 0x365a58 }, Trees = AsPainted },
            new Tone { Sky = new long[] { 0xe79f7c, 0x8f7565, 0x4a5a5e, 0x22364a }, Ground = new long[] { 0x6b6a60, 0x44565a }, Trees = new long[] { 0xffeadc, 0xffe4d8, 0xf8ded4, 0xf0d8d0, 0xfff0e6 }, Shine = 0xd6a07c },
            new Tone { Sky = new long[] { 0xa9dccb, 0x4c8581, 0x24555f, 0x102a3b }, Ground = new long[] { 0x2f5f63, 0x21484f }, Trees = new long[] { 0xa4d4e0, 0x98cad8, 0x90bfd0, 0x88b4c8, 0xb0d8e4 }, Shine = 0xa6d4c8 }
        };

        /// <summary>A place's colours at that hour; the mountain has a sky of its own (Peaks) and keeps its trees as they are.</summary>
        static Tone ToneOf(int place, Hour hour)
        {
            var all = place == 1 ? FenTones : WoodTones;
            return place > 1 ? all[(int)Hour.Late] : all[(int)hour < all.Length ? (int)hour : 0];
        }

        /// <summary>The hour of a fight, `number` from 0. The round deck was painted for the late sun and keeps it, as the heroes' page does. A crowd with a name of its own comes out of
        /// the mist; whoever is a giant comes at night.</summary>
        internal static Hour HourOf(int number, RoadStop stop) =>
            stop.Around || stop.Place > 1 ? Hour.Late : RoadKits.Foes[stop.Face].Boss ? Hour.Night : stop.Named > 0 ? Hour.Mist : (Hour)(number % 5);
    }
}
