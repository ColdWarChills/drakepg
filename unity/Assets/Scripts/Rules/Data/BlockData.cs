using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed class BlockData
    {
        public string Potion;
        public int Slots, Opening;
        public double PotionRest, Drop, FastDrop, FastCast, QuickCast, Turn, Hands, Focus, Slow, Refill, Unlock,
            Refund, Flow, PocketRest, Defend, Rest, CleanRest, CleanFocus, Shield, GuardTime, Haste;
        public Dictionary<string, BlockEncounter> Fights;
        public Dictionary<string, BlockKit> Classes;
    }

    public sealed class BlockEncounter
    {
        public string Room;
        public double Cast;
        public Dictionary<string, double> Moves = new Dictionary<string, double>();
    }

    public sealed class BlockKit
    {
        public Dictionary<string, int> Points;
        public double Swing, Power, Triple;
        public int Strikes = 1;
        public bool BoltHaste, SingleHaste;
        public BlockMove[] Kinds;
        public BlockMove Special;
    }

    public sealed class BlockMove
    {
        public string Name, Element, Status;
        public int[] Pattern, Turns;
        public double[] Power, Odds, Guard, Heal;
        public bool Self, Shield;
        public Apply Extra;
        public Payoff Payoff;
    }
}
