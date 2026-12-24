using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// What stays between two fights (2026-12-23, his "Build the loop"): the scraps of paper the monsters left, won or lost, how
    /// often each mask was made stronger with them, and how many fights of the road are won ("a clear way to progress", 2026-12-24).
    /// </summary>
    [Serializable]
    public sealed class RoadGains
    {
        /// <summary>Scraps not given yet; fights so far, won or lost.</summary>
        public int Paper, Fights;
        /// <summary>So many fights of the road are won, one after the other (RoadKits.Road): the next one is his way on.</summary>
        public int Won;
        /// <summary>How much of that next one he has done at best, 0 to 1 (RoadFight.Done).</summary>
        public double Best;
        /// <summary>Only in a file from the day before the numbered fights: giants beaten, each at the end of five of them.</summary>
        public int Giants;
        /// <summary>How often each mask was made stronger, by its number (MaskClimb.Bow 0 ... Fang 9).</summary>
        public int[] Steps = new int[MaskClimb.Kinds];
        /// <summary>Heavy blows each mask has stopped so far, by its number: what the first rings teach ends with it.</summary>
        public int[] Stops = new int[MaskClimb.Kinds];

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

        /// <summary>The next fight of the road; with all of them won, the last one again.</summary>
        public int Next => Math.Min(Won, RoadKits.Road.Length - 1);

        /// <summary>A fight is over: what fell stays; the next one won opens the one behind it. One he has won before he may win again.</summary>
        public void Bank(RoadFight fight, int stop)
        {
            Paper += fight.Paper;
            Fights++;
            for (int i = 0; i < Stops.Length; i++) Stops[i] += fight.Stops[i];
            if (stop < Won) return;
            Best = fight.Won ? 0 : Math.Max(Best, fight.Done);
            if (fight.Won) Won = stop + 1;
        }

        /// <summary>A file from before is made whole: what is missing in it, what cannot be.</summary>
        public void Mend()
        {
            Paper = Math.Max(0, Paper);
            Fights = Math.Max(0, Fights);
            Won = Math.Max(Math.Max(0, Won), 5 * Math.Max(0, Giants));
            Won = Math.Min(Won, RoadKits.Road.Length);
            Giants = 0;
            Best = Math.Max(0, Math.Min(1, Best));
            Array.Resize(ref Steps, MaskClimb.Kinds);
            Array.Resize(ref Stops, MaskClimb.Kinds);
            for (int i = 0; i < Steps.Length; i++) { Steps[i] = Math.Max(0, Steps[i]); Stops[i] = Math.Max(0, Stops[i]); }
        }
    }
}
