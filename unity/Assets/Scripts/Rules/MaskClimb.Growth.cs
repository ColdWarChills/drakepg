using System;

namespace Drakepg.Rules
{
    // What grows between climbs, as the climb reads it from its setup: masks' mastery, the hero's steps, the depth.
    // A setup with none of them (and the old fixed climb) plays exactly as before.
    public sealed partial class MaskClimb
    {
        public const int MaxLevel = 4;
        int MasteryOf(int kind) => Setup?.Mastery != null && kind >= 0 && kind < Setup.Mastery.Length ? Setup.Mastery[kind] : 0;
        int HeroOf(int thing) => Setup?.Hero != null && thing < Setup.Hero.Length ? Math.Max(0, Math.Min(ClimbGrowth.Steps, Setup.Hero[thing])) : 0;
        /// <summary>A mask's third mastery step: its own line, in a setup climb only.</summary>
        bool Sig(int kind) => plans != null && MasteryOf(kind) >= 3;

        public int Depth => Math.Max(1, Setup?.Depth ?? 1);

        /// <summary>This climb's full health of a mask: FullOf, and more from its second mastery step.</summary>
        public int Full(int kind) => FullOf(kind) + (MasteryOf(kind) >= 2 ? ClimbGrowth.ExtraHealth(kind) : 0);
        /// <summary>The three worn masks' full health together.</summary>
        public int FullHealth => Full(worn[0]) + Full(worn[1]) + Full(worn[2]);

        // The hero's steps.
        public float FocusMax => ClimbGrowth.FocusOf(HeroOf(ClimbGrowth.Slow));
        public float RestTime => ClimbGrowth.RestOf(HeroOf(ClimbGrowth.Guard));
        public int MendAmount => ClimbGrowth.MendOf(HeroOf(ClimbGrowth.Mending));

        // Upgrades still to pick on this floor's cards (two on the first floors with the hero's "Two upgrades").
        public int PicksLeft { get; private set; }
        int PicksFor(int floor) => floor <= HeroOf(ClimbGrowth.Picks) ? 2 : 1;

        /// <summary>Waves cleared over the whole climb (12 for a win).</summary>
        public int WavesCleared => State == Phase.Won ? Last * Waves : (Floor - 1) * Waves + Math.Max(0, Wave - 1);

        /// <summary>Floors with a twist that were cleared.</summary>
        public int TwistsCleared
        {
            get
            {
                int n = 0, through = State == Phase.Won ? Floor : Floor - 1;
                for (int f = 1; f <= through; f++) if (TwistOf(f) != ClimbTwist.None) n++;
                return n;
            }
        }

        /// <summary>The worn masks start at level 2 from their first mastery step.</summary>
        void StartLevels()
        {
            foreach (int k in worn) if (MasteryOf(k) >= 1) Levels[k] = 2;
        }
    }
}
