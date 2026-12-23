using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What happened in a climb, counted as it happens (2026-12-21): read by the play record (PlayLog.Climb*) and the bots.
    // Plain counters and short lists filled on events only; nothing here changes the fight.
    public sealed partial class MaskClimb
    {
        /// <summary>The seed the climb was made with.</summary>
        public int Seed { get; }
        /// <summary>Plain swings that landed on a mask (not warded).</summary>
        public int SwingsLanded { get; private set; }
        /// <summary>Swings a ward took.</summary>
        public int SwingsWarded { get; private set; }
        /// <summary>Charges turned back by a group (Reversals counts the same).</summary>
        public int ChargesTurned => Reversals;
        /// <summary>Charges that landed on a mask.</summary>
        public int ChargesTaken { get; private set; }
        /// <summary>Casts by group size: [1] singles, [2] pairs, [3] triples.</summary>
        public readonly int[] Casts = new int[4];
        /// <summary>Clicks on one block of a mask that is best joined, by mask id: what a lost climb is told it paid for.</summary>
        public readonly int[] Lone = new int[Kinds];
        /// <summary>Two clicks in five or more were such lone blocks: that, not one monster, lost the climb.</summary>
        public bool MostlyLone
        {
            get
            {
                int lone = 0, all = Casts[1] + Casts[2] + Casts[3];
                foreach (int n in Lone) lone += n;
                return all > 0 && lone * 5 >= all * 2;
            }
        }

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

        /// <summary>The cards and doors taken in this climb, in order, in plain words (the play record).</summary>
        public readonly List<string> Taken = new List<string>();

        // The swing landing now is a charge (set by Swing for BreakMask).
        bool charging;

        void FloorCleared()
        {
            if (Floor == Last && Door.Prize == DoorPrize.Ink) FoundInk += Door.Amount;
            FloorsDone.Add(new FloorDone
        {
            Floor = Floor, Seconds = (float)elapsed,
            Health = new[] { Masks[worn[0]], Masks[worn[1]], Masks[worn[2]] }
        });
        }
    }
}
