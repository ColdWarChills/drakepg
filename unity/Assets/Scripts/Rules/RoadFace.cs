using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A heap of them round the one who wears the hyena's face, or round his box on the road.</summary>
    public sealed class RoadBrawl
    {
        public int Id, By, Size;
        /// <summary>Who wears the face (0: they beat the box).</summary>
        public int On;
        public bool Box;
        /// <summary>Where it is on the ground (RoadUnit.Gx, Gz); seconds since it began, seconds it lasts.</summary>
        public double X, Z, T, Time;
        /// <summary>So many have run to it in all; so many of them it has thrown out again.</summary>
        public int Many, Out;
        internal RoadUnit on;
        internal readonly List<RoadUnit> ins = new List<RoadUnit>();
        internal double power;
        internal bool passes;
    }

    public sealed partial class RoadUnit
    {
        /// <summary>It wears the hyena's face: seconds left, of; the size of the block that brought it (4: the round one).</summary>
        public double Faced, FacedOf;
        public int FacedSize;
        /// <summary>The brawl it runs to or beats in (RoadBrawl.Id; 0: none), its place there (0 the first), and whether it has got there.</summary>
        public int Brawl => brawl?.Id ?? 0;
        public int BrawlAt;
        public bool Brawling;
        internal RoadBrawl brawl;
        /// <summary>A big one that takes its own for the hero: seconds it is still turned to them, of; its blow has come down on them.</summary>
        public double Fooled, FooledOf;
        public bool FoolStruck;
        /// <summary>Fooled in its run it turns and runs back through them (as long as RoadUnit.Rolls).</summary>
        public bool RunsBack;
    }

    /// <summary>
    /// The hyena (2026-12-26, the designer's "maybe some mask character could something like chaos incarnate sowing madness in the field", then "Build it now").
    /// One rule: he pastes his silly face on a monster, and the others beat that one up.
    /// </summary>
    public sealed partial class RoadFight
    {
        public const int Hyena = 10;
        public readonly List<RoadBrawl> Brawls = new List<RoadBrawl>();
    }
}
