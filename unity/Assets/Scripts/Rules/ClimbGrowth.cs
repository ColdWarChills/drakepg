using System;

namespace Drakepg.Rules
{
    // What grows between climbs: ink, what a climb pays, what ink buys and what a depth does. Kept off MaskClimb, whose
    // statics the screens import. The numbers here are the whole economy; ClimbProgress spends and keeps, MaskClimb plays.
    public static class ClimbGrowth
    {
        // --- What a climb pays (won or lost) ---
        // Every wave cleared, every floor cleared (1 to 3), the boss, a floor with a twist cleared, the first win of a
        // climb at a depth. The sum is multiplied by the climb (1, 1.5, 2) and by the depth (35% more a depth step).
        public const int WaveInk = 3, FloorInk = 6, BossInk = 24, TwistInk = 3, FirstInk = 30;
        static readonly float[] TierPay = { 1, 1.5f, 2 };
        public static float DepthPay(int depth) => 1 + .35f * (Math.Max(1, depth) - 1);

        /// <summary>The ink of one climb: `waves` cleared (0 to 12), `twists` twisted floors cleared, the boss beaten,
        /// a first win at this depth.</summary>
        public static int Pay(int tier, int depth, int waves, int twists, bool won, bool firstWin)
        {
            int floors = Math.Min(MaskClimb.Last - 1, waves / MaskClimb.Waves);
            float sum = waves * WaveInk + floors * FloorInk + twists * TwistInk + (won ? BossInk : 0) + (firstWin ? FirstInk : 0);
            return (int)Math.Round(sum * TierPay[Math.Max(1, Math.Min(3, tier)) - 1] * DepthPay(depth));
        }

        // --- Masks bought with ink: the four not given by a boss, the next one for the next price ---
        public static readonly int[] Buyable = { MaskClimb.Stone, MaskClimb.Shell, MaskClimb.Ram, MaskClimb.Fang };
        public static readonly int[] MaskPrice = { 60, 150, 280, 440 };
        public static bool ForSale(int kind) => Array.IndexOf(Buyable, kind) >= 0;

        // --- The houses: what a mask's second, third and fourth dot cost; a thing's second and third cost the first two.
        // Everything together is 7920 ink. ---
        public static readonly int[] DotPrice = { 80, 200, 400 };
        // What the bell does to a fight's ink.
        public const float BellPay = 1.25f;

        // --- Mastery: three steps per owned mask ---
        public const int Steps = 3;
        // Behind the road of lights (ClimbTown), where a run pays 800 ink and more.
        public static readonly int[] MasteryPrice = { 150, 350, 700 };
        // Step 2 (2026-12-22, was +10 health): a pair of it opens every floor (MaskClimb.OpenPairs).
        public static string MasteryWords(int kind, int step) => step switch
        {
            0 => "Starts every climb at Lv 2.",
            1 => "Every floor opens with a pair of it.",
            _ => ClimbBook.Signature[kind]
        };

        // --- The hero's own things by his camp: three steps each ---
        // Thing 1 was "Defend sooner" until Defend left the climb (2026-12-21); its bought steps now make every mask tougher.
        public const int Slow = 0, Sturdy = 1, Mending = 2, Picks = 3, Things = 4;
        public static readonly int[] HeroPrice = { 8, 45, 110 }, PicksPrice = { 60, 140, 280 };
        /// <summary>The ink of step `step` (0 to 2) of a hero thing: "Two upgrades" costs what a mastery step costs.</summary>
        public static int HeroPriceOf(int thing, int step) => (thing == Picks ? PicksPrice : HeroPrice)[Math.Max(0, Math.Min(Steps - 1, step))];
        public static readonly string[] HeroNames = { "Slow longer", "Tougher masks", "Mend more", "Four cards" };
        public const float SlowStep = .75f;
        public const int MendStep = 5, SturdyStep = 4;

        public static float FocusOf(int steps) => MaskClimb.MaxFocus + SlowStep * steps;
        /// <summary>Health added to every worn mask at `steps` of "Tougher masks".</summary>
        public static int SturdyOf(int steps) => SturdyStep * steps;
        public static int MendOf(int steps) => MaskClimb.Mend + MendStep * steps;

        /// <summary>What a hero thing does at `steps` (0 to 3), in one line.</summary>
        public static string HeroWords(int thing, int steps) => thing switch
        {
            Slow => $"Slow time lasts {FocusOf(steps):0.##} s.",
            Sturdy => $"+{SturdyOf(steps)} health on every mask.",
            Mending => $"Masks mend {MendOf(steps)} between floors.",
            _ when MaskClimb.Merged => steps == 0 ? "Three cards to choose from." : steps == 1 ? "Four cards to choose from after floor 1." :
                steps == 2 ? "Four cards after floors 1 and 3." : "Four cards at every stop.",
            _ => steps == 0 ? "One upgrade after each floor." : steps == 1 ? "Two upgrades after floor 1." :
                steps == 2 ? "Two upgrades after floors 1 and 2." : "Two upgrades after every floor."
        };

        // --- Depth: the same climb, harder and paying more. From depth 2 each wave also brings armoured monsters
        // (MaskClimb.ArmouredPerWave): a single bounces off one, a pair or a triple breaks its armour. ---
        public const int MaxDepth = 10;
        // Depths 3 to 6 each bring a curse on the row (MaskClimb.Finds.cs) and so only a little more of the numbers.
        internal static float CurseStep = .04f;
        public static float DepthHealth(int depth)
        {
            int d = Math.Max(1, depth), cursed = Math.Max(0, Math.Min(d, 6) - 2);
            return 1 + .15f * (d - 1 - cursed) + CurseStep * cursed;
        }
        public static float DepthHit(int depth) => DepthHealth(depth);
    }
}
