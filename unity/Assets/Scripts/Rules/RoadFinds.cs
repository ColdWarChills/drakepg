using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// A weapon that is for sale nowhere: a raccoon carries it in his sack, and it lies on the road once he falls (2027-01-02, on trial, the designer's "if you think we should
    /// build all three now lets do it"). In its owner's hand it does what one of his weapons does already, and something more with the blocks of one other hero: what happens then no
    /// two others can do. It is never a plain percent and never found twice.
    /// </summary>
    public sealed class RoadFind
    {
        /// <summary>What the progress file calls it; whose it is and with whom (the masks' numbers); which of his weapons it is (RoadUnit.Arm).</summary>
        public int Number, Kind, With, Arm;
        /// <summary>His block comes after the other one's: Stone strikes whom Frost has frozen. Else before it.</summary>
        public bool Ends;
        /// <summary>Whose block is pressed first, and whose after it (the masks' numbers).</summary>
        public int First => Ends ? With : Kind;
        public int Then => Ends ? Kind : With;
    }

    public static class RoadFinds
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Hyena = 10;

        public const int Stick = 0, Chilli = 1, Darts = 2;

        /// <summary>All of them, by their numbers: new ones go to the end.</summary>
        public static readonly RoadFind[] All =
        {
            // Stone's hockey stick: his wall, and whoever stands in Frost's ice slides off through the others.
            new RoadFind { Number = Stick, Kind = Stone, With = Frost, Arm = 3, Ends = true },
            // Thorn's chilli seeds: the plants, and every block of Fire's sets all of them alight.
            new RoadFind { Number = Chilli, Kind = Thorn, With = Fire, Arm = 2 },
            // The hyena's dartboard: his face, and Ranger's arrows all fly to it and burst there.
            new RoadFind { Number = Darts, Kind = Hyena, With = Bow, Arm = 2 }
        };

        /// <summary>After one is found the raccoon stays away for so many fights: he comes in every third.</summary>
        public const int Rests = 2;

        /// <summary>The one that is this hero's, and the one he holds with this number; null: there is none.</summary>
        public static RoadFind For(int kind) => Array.Find(All, f => f.Kind == kind);
        public static RoadFind Of(int kind, int arm) => Array.Find(All, f => f.Kind == kind && f.Arm == arm);

        /// <summary>The highest number a weapon of his has, bought or found.</summary>
        public static int Most(RoadKit kit) => Math.Max(kit.Arms - 1, For(kit.Kind)?.Arm ?? 0);
    }

    public sealed partial class RoadGains
    {
        /// <summary>Which of them he has found, by their numbers, in the order he found them; how many fights ago the last one was. (A file from before: long ago.)</summary>
        public int[] Found = new int[0];
        public int Since = RoadFinds.Rests + 1;

        public bool HasFind(int number) => Found != null && Array.IndexOf(Found, number) >= 0;

        /// <summary>This weapon is his: the first one, one he has bought, or one he has found.</summary>
        public bool HasArm(int kind, int arm) => arm >= 0 && (arm <= Arms[kind] || RoadFinds.Of(kind, arm) is RoadFind f && HasFind(f.Number));

        /// <summary>
        /// What the raccoon carries through the next fight (its number), -1: he does not come. It stands before the fight begins and there is no luck in it: whoever leaves and begins
        /// anew meets the same. Only what both heroes are there for; first what the team that goes can use at once.
        /// </summary>
        public int Sack
        {
            get
            {
                if (Since < RoadFinds.Rests) return -1;
                int best = -1, most = -1;
                foreach (var f in RoadFinds.All)
                {
                    if (HasFind(f.Number) || !Owns(f.Kind) || !Owns(f.With)) continue;
                    int fits = (Goes(f.Kind) ? 2 : 0) + (Goes(f.With) ? 1 : 0);
                    if (fits > most) (best, most) = (f.Number, fits);
                }
                return best;
            }
        }

        /// <summary>After a fight, won or lost: what he dropped is his. (If they fell before he did, he comes again next time.)</summary>
        void Finds(RoadFight fight)
        {
            Since++;
            if (fight.Found == null || HasFind(fight.Found.Number)) return;
            int had = Found.Length;
            Array.Resize(ref Found, had + 1);
            Found[had] = fight.Found.Number;
            Since = 0;
        }

        /// <summary>Its hero takes it into his hand, and the next fight begins with what it does.</summary>
        public void Take(RoadFind find)
        {
            if (!HasFind(find.Number)) return;
            Hold(find.Kind, find.Arm);
            Tells(find.Kind);
        }

        void MendFinds()
        {
            var found = new System.Collections.Generic.List<int>();
            foreach (int n in Found ?? Array.Empty<int>()) if (n >= 0 && n < RoadFinds.All.Length && !found.Contains(n)) found.Add(n);
            Found = found.ToArray();
            Since = Math.Max(0, Since);
        }
    }

    public sealed partial class RoadUnit
    {
        /// <summary>A raccoon with a sack on his back: what is in it lies on the road once he has fallen (RoadFight.Loot).</summary>
        public bool Sack { get; internal set; }
    }

    public sealed partial class RoadFight
    {
        /// <summary>What the raccoon carries (its number in RoadFinds.All), -1: none comes. What he has dropped.</summary>
        public readonly int Loot = -1;
        public RoadFind Found { get; private set; }

        /// <summary>He takes three times the blows of the others like him and walks a little slower: he is seen coming, and seen falling.</summary>
        const double SackTough = 3, SackSlow = .8;
        /// <summary>He walks behind the last of the wave he comes with.</summary>
        const double SackBehind = 90;

        /// <summary>With which wave he comes, from 0: in the middle of the fight, never at once. -1: he does not.</summary>
        public int SackWave => Loot < 0 ? -1 : Math.Min(Stop.Waves.Length - 1, Math.Max(1, Stop.Waves.Length / 2));

        void SackComes()
        {
            var f = Fresh(RoadKits.Bandit);
            f.Sack = true;
            f.Hp = f.MaxHp = Math.Round(f.MaxHp * SackTough);
            f.Fast = SackSlow * (Around ? RingFeet : 1) * (Stop.Fast ? FastFoes : 1);
            f.Lane = .3;
            if (Around)
            {
                f.Turn = Waves % 2 == 0 ? 0 : Math.PI;
                f.X = Start + RingEdge + f.Wide + 120;
            }
            else
            {
                double last = Line + Edge;
                foreach (var o in Foes) if (!o.Down && o.X > last) last = o.X;
                f.X = last + SackBehind * Hurry;
            }
            Foes.Add(f);
        }

        /// <summary>He has fallen, by whomever: the sack lies there open.</summary>
        void Drops(RoadUnit f)
        {
            Found = RoadFinds.All[Loot];
            Events.Add(new RoadEvent(RoadCue.Dropped, f.Id, f.Gx, Found.Number, z: f.Gz));
        }

        /// <summary>The one this hero's weapon was made to be used with, if he walks along: null for every other weapon.</summary>
        internal RoadUnit Pair(RoadUnit h) => RoadFinds.Of(h.Kind, h.Arm) is RoadFind f ? Heroes.Find(o => o.Kind == f.With && !o.Down) : null;
    }
}
