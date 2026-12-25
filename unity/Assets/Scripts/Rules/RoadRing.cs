using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>Where the three are attacked from all sides (RoadStop.Around): the way it comes from, in radians, 0 from the right, a quarter turn on from
        /// below. X is then how far off it is, counted from where they stand. On the road it is 0.</summary>
        public double Turn;
    }

    public sealed partial class RoadFight
    {
        /// <summary>px from one of them to the other.</summary>
        double Between(RoadUnit a, RoadUnit b) => Math.Abs(a.X - b.X);
    }
}
