using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What happened in a climb, counted as it happens (2026-12-21): read by the play record (PlayLog.Climb*) and the bots.
    // Plain counters and short lists filled on events only; nothing here changes the fight.
    public sealed partial class MaskClimb
    {
        /// <summary>The seed the climb was made with.</summary>
        public int Seed { get; }
        /// <summary>Plain swings that landed on a mask (not blocked, not warded).</summary>
        public int SwingsLanded { get; private set; }
        /// <summary>Plain swings a raised guard blocked (Parries counts the same).</summary>
        public int SwingsBlocked => Parries;
        /// <summary>Swings a ward took.</summary>
        public int SwingsWarded { get; private set; }
        /// <summary>Defend presses whose guard ran out with nothing blocked.</summary>
        public int GuardsWasted { get; private set; }
        /// <summary>Charges turned back by a group (Reversals counts the same).</summary>
        public int ChargesTurned => Reversals;
        /// <summary>Charges that landed on a mask (the Thornheart's softened by a guard counts too).</summary>
        public int ChargesTaken { get; private set; }
        /// <summary>Casts by group size: [1] singles, [2] pairs, [3] triples.</summary>
        public readonly int[] Casts = new int[4];

        public struct MaskBreak
        {
            public int Floor, Wave, Mask, Source;
            public bool Boss, Charge;
        }
        /// <summary>Each mask broken, in order.</summary>
        public readonly List<MaskBreak> Breaks = new List<MaskBreak>();

        public struct FloorDone
        {
            public int Floor;
            public float Seconds;
            // The worn masks' health in worn order.
            public int[] Health;
        }
        /// <summary>Each floor cleared, in order (the last floor's when the climb is won).</summary>
        public readonly List<FloorDone> FloorsDone = new List<FloorDone>();

        // A raised guard not yet used: it counts as wasted when it runs out.
        bool guardOpen;
        // The swing landing now is a charge (set by Swing for BreakMask).
        bool charging;

        void GuardUsed() => guardOpen = false;

        void GuardRanOut()
        {
            if (!guardOpen) return;
            guardOpen = false;
            GuardsWasted++;
        }

        void FloorCleared() => FloorsDone.Add(new FloorDone
        {
            Floor = Floor, Seconds = (float)elapsed,
            Health = new[] { Masks[worn[0]], Masks[worn[1]], Masks[worn[2]] }
        });
    }
}
