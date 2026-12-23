using System;

namespace Drakepg.Rules
{
    /// <summary>The ten ways to lead a run, one a mask (MaskClimb.Lead.cs has the rules): their names and words, the deed
    /// that earns each, and how much of it.</summary>
    public static class ClimbLeads
    {
        /// <summary>Nobody leads and no deed is counted while shots leap (2026-12-23: a third system on top of the masks and the
        /// cards, and nobody understood it). What was earned stays kept.</summary>
        public static bool Resting => MaskClimb.Jumping;
        public static readonly string[] Names = { "Long draw", "Fuse", "Harvest", "Garden", "Loose row", "Deep freeze",
            "Stand fast", "Shield wall", "Drumbeat", "Pack hunt" };

        /// <summary>What the row does under that leader, in one line.</summary>
        public static string Words(int kind, int cap = 0)
        {
            switch (kind)
            {
                case MaskClimb.Bow: return $"Pieces join up to {(cap > 0 ? cap : MaskClimb.LongCap)} blocks, and blocks fall faster. Singles are weak.";
                case MaskClimb.Fire: return "A cast also sets off every piece to its right, each one stronger than the last.";
                case MaskClimb.Dead: return "Every big monster you fell drops a block of the mask you cast last. Few fall by themselves.";
                case MaskClimb.Thorn: return "The oldest piece grows by itself, up to three. Few blocks fall.";
                case MaskClimb.Storm: return "Drag blocks to other places. Every cast gives a move, three at most.";
                case MaskClimb.Frost: return "Pairs and threes stay, frozen, and hit harder each cast. A single beside one breaks the ice.";
                case MaskClimb.Stone: return "Every blow you take drops two blocks. Few fall by themselves.";
                case MaskClimb.Shell: return "A three left in the row takes the next blow and strikes back.";
                case MaskClimb.Ram: return "Cast a different mask each time: every beat hits harder. Blocks fall faster.";
                default: return "A cast also takes the blocks of its mask that stand one block away.";
            }
        }

        /// <summary>How much of its deed earns the way, counted over all climbs the mask is worn in.</summary>
        public static readonly int[] DeedAt = { 20, 40, 60, 150, 300, 200, 300, 200, 250, 50 };
        public static string DeedWords(int kind)
        {
            int n = DeedAt[kind];
            switch (kind)
            {
                case MaskClimb.Bow: return $"Cast {n} Ranger threes";
                case MaskClimb.Fire: return $"Fell {n} burning monsters";
                case MaskClimb.Dead: return $"Take {n} souls";
                case MaskClimb.Thorn: return $"Burst the thorns of {n} monsters";
                case MaskClimb.Storm: return $"Call {n} bolts";
                case MaskClimb.Frost: return $"Chill {n} monsters";
                case MaskClimb.Stone: return $"Mend {n} health with Stone";
                case MaskClimb.Shell: return $"Stop {n} blows with wards";
                case MaskClimb.Ram: return $"Shove {n} monsters";
                default: return $"Fell {n} monsters with a bite";
            }
        }
    }
}
