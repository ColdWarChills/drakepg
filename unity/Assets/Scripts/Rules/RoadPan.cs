using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>Stone's pan has tossed it: so many seconds more it is in the air (0: it is not), and how many it was in all.</summary>
        public double Tossed, TossedOf;
        /// <summary>On whose head it comes down, or lies (its id; -1: on nobody's, it comes down on the road).</summary>
        public int On = -1;
        /// <summary>Its place in the pile on that head, from below (0 the lowest; -1: it lies in none).</summary>
        public int Pile = -1;
    }

    /// <summary>
    /// Stone's frying pan (2026-12-26, after the designer's "some weapons like fishing rod also is really funny ... we should have those"): his wall is a huge pan
    /// that comes down before them. It holds as long as the wall of his hammer and stops the same blows. Whoever is small and stands near it is tossed up, turns
    /// over in the air and comes down flat on the head of the biggest one there, one on the other like pancakes.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>Seconds they are in the air, and lie on that head before they slide off.</summary>
        public const double TossIn = .45, PileTime = 1;
        /// <summary>So many lie on one head at most.</summary>
        public const int PileMost = 12;
        /// <summary>So many one, two and three joined toss, from so far before the wall, px.</summary>
        internal static readonly int[] TossMany = { 3, 6, 12 };
        internal static readonly double[] TossFar = { 130, 180, 240 };
    }
}
