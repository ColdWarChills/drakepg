using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadStop
    {
        /// <summary>This kind of monster takes next to nothing from the blows of these masks (-1: nobody does). A wall still stops it and an arrow still
        /// breaks its ring: only what a hit takes is less (RoadFight.Dulled).</summary>
        public int Hard = -1;
        public int[] Dull = Array.Empty<int>();
        /// <summary>The level it is made for.</summary>
        public int Level = 1;

        /// <summary>This mask is one of those its big one shrugs off.</summary>
        public bool Shrugs(int mask) => Array.IndexOf(Dull, mask) >= 0;
    }

    /// <summary>
    /// The climb goes on (2026-12-25, his "add the progression, the climb, make it a full game experience"): with the tenth fight won the ten can be climbed again,
    /// harder, with everything he has. The waves are the same ten with guests from the other half of the road among them, all made for the last level there is, and
    /// in every fight the big one shrugs off two of the six masks: who goes is chosen fight by fight.
    /// </summary>
    public static partial class RoadClimbs
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;

        /// <summary>Who shrugs off whom in the second climb, fight by fight; in each one after it the pairs have moved on by three.</summary>
        static readonly int[][] Pairs =
        {
            new[] { Fire, Ram }, new[] { Stone, Bow }, new[] { Fire, Frost }, new[] { Bow, Ram }, new[] { Stone, Thorn },
            new[] { Bow, Frost }, new[] { Fire, Stone }, new[] { Bow, Thorn }, new[] { Ram, Frost }, new[] { Fire, Bow }
        };
        /// <summary>One of these comes along with every second pack of small ones.</summary>
        static readonly int[] Guests =
        {
            RoadKits.Boar, RoadKits.Toad, RoadKits.Toad, RoadKits.Lurker, RoadKits.Revenant,
            RoadKits.Boar, RoadKits.Boar, RoadKits.Mossling, RoadKits.Boar, RoadKits.Revenant
        };

        /// <summary>A fight of the road, from 0, in this climb: 0 the first one (RoadKits.Road itself), 1 the second.</summary>
        public static RoadStop Stop(int fight, int climb)
        {
            fight = Math.Max(0, Math.Min(fight, RoadKits.Road.Length - 1));
            var of = RoadKits.Road[fight];
            if (climb <= 0) return of;
            double more = 1 + .25 * (climb - 1);
            var waves = new List<(int, int)[]>();
            for (int i = 0, small = 0; i < of.Waves.Length; i++)
            {
                var wave = of.Waves[i];
                if (Array.TrueForAll(wave, w => RoadKits.Foes[w.kind].HeavyEvery <= 0) && small++ % 2 == 0)
                {
                    var with = new (int, int)[wave.Length + 1];
                    wave.CopyTo(with, 0);
                    with[wave.Length] = (Guests[fight], 1);
                    wave = with;
                }
                waves.Add(wave);
            }
            return new RoadStop
            {
                Place = of.Place, Face = of.Face, Calm = Math.Min(of.Calm, 2), Scraps = Math.Max(of.Scraps, .25), Help = of.Help, HelpEvery = of.HelpEvery, Level = RoadGains.Levels, Waves = waves.ToArray(), Fast = of.Fast, Coat = of.Coat, Around = of.Around,
                // It begins about where the ninth one was, and goes on past the last level.
                Strong = (3.7 + .25 * fight) * more, Crowd = (2.4 + .1 * fight) * more,
                Hard = RoadKits.Foes[of.Face].HeavyEvery > 0 ? of.Face : RoadKits.Mossling, Dull = Pairs[(fight + 3 * (climb - 1)) % Pairs.Length]
            };
        }
    }

    public sealed partial class RoadFight
    {
        /// <summary>So much of a blow is left on one who shrugs it off.</summary>
        public const double Dulled = .25;

        /// <summary>This one shrugs off the blows of this hero.</summary>
        public bool Shrugs(RoadUnit f, int by) => by >= 0 && f.Foe && f.Kind == Stop.Hard && Stop.Shrugs(Heroes[by].Kind);

        /// <summary>The part of a blow of his that it feels.</summary>
        double Part(RoadUnit f, int by) => Shrugs(f, by) ? Dulled : 1;
    }

    public sealed partial class RoadGains
    {
        /// <summary>How often he has climbed the whole road: 0 the first time, each one after it is harder (RoadClimbs).</summary>
        public int Climb;
        /// <summary>1: the end of this climb has been shown to him.</summary>
        public int Told;
        /// <summary>Which of the two cards of his seventh level each wears, by the masks' numbers: 0 none yet, 1 or 2 (RoadForks.cs).</summary>
        public int[] Forks = new int[RoadKits.Kinds];

        /// <summary>So many steps, and he has two more cards to choose from: his seventh level.</summary>
        public const int ForkAt = 6;

        /// <summary>He is his and has his seventh level.</summary>
        public bool Forking(int kind) => Owns(kind) && StepsOf(kind) >= ForkAt;
        /// <summary>He could wear one of these two and wears none.</summary>
        public bool ForkWaits(int kind) => Forking(kind) && Forks[kind] == 0;
        /// <summary>He could wear one of the first two and wears none.</summary>
        public bool PickWaits(int kind) => Picking(kind) && Picks[kind] == 0;

        /// <summary>He wears this one of the second two from now on.</summary>
        public bool Fork(int kind, int fork)
        {
            if (fork < 1 || fork > 2 || !Forking(kind) || Forks[kind] == fork) return false;
            Forks[kind] = fork;
            Tells(kind);
            return true;
        }

        /// <summary>A fight of the climb he is in, from 0.</summary>
        public RoadStop Stop(int fight) => Beyond > 0 && fight >= RoadKits.Road.Length ? RoadKits.At(fight) : RoadClimbs.Stop(fight, Climb);

        /// <summary>All ten are won.</summary>
        public bool Climbed => Won >= RoadKits.Road.Length;
        /// <summary>All ten are won, and there is nothing behind them: the next way is up again.</summary>
        public bool Top => Climbed && Beyond == 0;
        /// <summary>This fight, just won, was the climb's end.</summary>
        public bool Ends(int fight) => Top || Climbed && fight == RoadKits.Road.Length - 1;

        /// <summary>From the foot again, harder; all he has stays his. False: the last one is not won yet.</summary>
        public bool Again()
        {
            if (!Climbed) return false;
            Climb++;
            Won = Told = 0;
            Best = 0;
            return true;
        }

        void MendClimb()
        {
            Climb = Math.Max(0, Math.Min(99, Climb));
            Told = Told > 0 ? 1 : 0;
            Array.Resize(ref Forks, RoadKits.Kinds);
            for (int i = 0; i < Forks.Length; i++) Forks[i] = RoadKits.Of(i) != null && Steps[i] >= ForkAt ? Math.Max(0, Math.Min(2, Forks[i])) : 0;
        }
    }
}
