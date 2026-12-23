using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// What stays between two fights (2026-12-23, his "Build the loop"): the scraps of paper the monsters left, won or lost, how
    /// often each mask was made stronger with them, and how many giants are down.
    /// </summary>
    [Serializable]
    public sealed class RoadGains
    {
        /// <summary>Scraps not given yet; giants beaten; fights so far.</summary>
        public int Paper, Giants, Fights;
        /// <summary>How often each mask was made stronger, by its number (MaskClimb.Bow 0 ... Fang 9).</summary>
        public int[] Steps = new int[MaskClimb.Kinds];

        /// <summary>His blows and his health are so many times what they were; from the first step on he has his round block.</summary>
        public static double Power(int steps) => 1 + .35 * steps;
        static readonly int[] Prices = { 40, 60, 85, 115, 150, 190 };
        public static int PriceOf(int steps) => steps < Prices.Length ? Prices[steps] : Prices[Prices.Length - 1] + 45 * (steps - Prices.Length + 1);

        public int StepsOf(int kind) => Steps != null && kind >= 0 && kind < Steps.Length ? Steps[kind] : 0;
        public int Price(int kind) => PriceOf(StepsOf(kind));
        public bool CanGive(int kind) => Paper >= Price(kind);

        /// <summary>The paper goes to one mask: a step stronger. False without enough of it.</summary>
        public bool Give(int kind)
        {
            if (!CanGive(kind) || kind < 0 || kind >= Steps.Length) return false;
            Paper -= Price(kind);
            Steps[kind]++;
            return true;
        }

        /// <summary>The stretch his next fight is on: behind the last giant that fell, as far as the road goes.</summary>
        public int Stretch => Math.Min(Giants, RoadKits.Stretches.Length - 1);

        /// <summary>A fight is over: what fell stays, and a giant who fell stays down.</summary>
        public void Bank(RoadFight fight, int stretch)
        {
            Paper += fight.Paper;
            Fights++;
            if (fight.Won) Giants = Math.Max(Giants, stretch + 1);
        }
    }
}
