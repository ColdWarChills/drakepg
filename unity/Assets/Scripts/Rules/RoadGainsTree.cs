using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>Something the tree gives or the shop sells, as one number: a mask by its own number, its other weapon by `Arm`, or a pile of paper.</summary>
    public static class RoadThing
    {
        public const int None = -1, Pile = -2;
        public static int Arm(int kind) => MaskClimb.Kinds + kind;
        public static bool IsArm(int thing) => thing >= MaskClimb.Kinds;
        /// <summary>Whose it is: the mask itself, or the one who holds the weapon (-1: it is paper, or nothing).</summary>
        public static int Kind(int thing) => thing < 0 ? -1 : thing % MaskClimb.Kinds;
        /// <summary>What it costs in the shop. Each has its own price, the same from the first day on.</summary>
        public static int Price(int thing)
        {
            var kit = thing < 0 ? null : RoadKits.Of(Kind(thing));
            return kit == null ? 0 : IsArm(thing) ? kit.ArmPrice : kit.Price;
        }
    }

    /// <summary>Where a thing is to be had: he has it, it hangs in the open bud, it lies in the shop, or it still grows on the tree.</summary>
    public enum RoadWhere { His, Bud, Shop, Grows }

    /// <summary>
    /// The great tree in the middle of the town (2026-12-24, his "some other meta loop ... rebuild the world tree ... just gotta have the
    /// direction"): all paper ever brought home, won or lost, makes it grow, and spending never takes a leaf away. Its buds open one
    /// after the other, each with two things in it: he takes one for nothing, the other lies in the shop from then on. Who stays at
    /// home works by the tree and brings in a little himself ("like what can masks do").
    /// </summary>
    public sealed partial class RoadGains
    {
        /// <summary>All paper ever brought home: how far the tree has grown.</summary>
        public int Home;
        /// <summary>Buds he has taken his gift from.</summary>
        public int Gifts;
        /// <summary>What he passed over and has not bought yet (RoadThing), the oldest first.</summary>
        public int[] Shop = new int[0];
        /// <summary>What those at home have brought in since he last came back, by the masks' numbers. Only to be shown.</summary>
        [NonSerialized] public int[] Caught = new int[MaskClimb.Kinds];

        /// <summary>So much paper brought home, and the next bud opens: the first behind the second fight, the third even if the first giant wins.</summary>
        static readonly int[] Ripe = { 100, 180, 310, 500, 700, 950 };
        public static int Buds => Ripe.Length;
        /// <summary>What hangs in a bud when there is nothing else left.</summary>
        public const int PileIs = 70;
        /// <summary>What comes, two and two: the first two of these that are neither his nor in the shop. A weapon only for a mask he has.</summary>
        static readonly int[] Order =
        {
            RoadThing.Arm(6), RoadThing.Arm(1), 8, 5, RoadThing.Arm(0), 3, RoadThing.Arm(8), RoadThing.Arm(5), RoadThing.Arm(3)
        };

        /// <summary>How far the tree has grown with so much brought home, 0 to 1: fast at first, whole with the last bud.</summary>
        public static double Grown(int home) => Math.Pow(Math.Max(0, Math.Min(1, home / (double)Ripe[Ripe.Length - 1])), .7);

        /// <summary>A bud is open: two things hang in it and wait for him.</summary>
        public bool Open => Gifts < Ripe.Length && Home >= Ripe[Gifts];
        /// <summary>How near the next bud is with so much brought home, 0 to 1 (1: it opens).</summary>
        public double Swells(int home)
        {
            if (Gifts >= Ripe.Length) return 0;
            int from = Gifts == 0 ? 0 : Ripe[Gifts - 1];
            return Math.Max(0, Math.Min(1, (home - from) / (double)(Ripe[Gifts] - from)));
        }
        /// <summary>So much more has to come home before it opens.</summary>
        public int Until => Gifts < Ripe.Length ? Math.Max(0, Ripe[Gifts] - Home) : 0;

        /// <summary>He has it.</summary>
        public bool Owned(int thing) => thing >= 0 && (RoadThing.IsArm(thing) ? Arms[RoadThing.Kind(thing)] > 0 : Owns(thing));
        public bool Sells(int thing) => Array.IndexOf(Shop, thing) >= 0;

        /// <summary>What hangs in the next bud, open or not: on the left (0) and on the right (1). With one thing left it is that or a pile of paper.</summary>
        public int Hangs(int side)
        {
            if (Gifts >= Ripe.Length) return RoadThing.None;
            int n = 0;
            foreach (int thing in Order)
            {
                if (Owned(thing) || Sells(thing) || !Could(thing)) continue;
                if (n++ == side) return thing;
            }
            return n == side ? RoadThing.Pile : RoadThing.None;
        }

        /// <summary>There is such a thing, and a weapon has somebody to hold it.</summary>
        bool Could(int thing)
        {
            var kit = RoadKits.Of(RoadThing.Kind(thing));
            return kit != null && (!RoadThing.IsArm(thing) || kit.Arms > 1 && Owns(kit.Kind));
        }

        public RoadWhere Where(int thing) => Owned(thing) ? RoadWhere.His : Sells(thing) ? RoadWhere.Shop : Open && (Hangs(0) == thing || Hangs(1) == thing) ? RoadWhere.Bud : RoadWhere.Grows;

        /// <summary>He takes this one out of the open bud; the other lies in the shop from now on.</summary>
        public bool Take(int thing)
        {
            if (!Open || thing == RoadThing.None) return false;
            int left = Hangs(0), right = Hangs(1);
            if (thing != left && thing != right) return false;
            int other = thing == left ? right : left;
            Gifts++;
            if (thing == RoadThing.Pile) Paper += PileIs; else Get(thing);
            if (other >= 0) Shop = new List<int>(Shop) { other }.ToArray();
            return true;
        }

        /// <summary>He buys it in the shop.</summary>
        public bool Buy(int thing)
        {
            int price = RoadThing.Price(thing);
            if (!Sells(thing) || Owned(thing) || !Could(thing) || Paper < price) return false;
            Paper -= price;
            Shop = Array.FindAll(Shop, t => t != thing);
            Get(thing);
            // No bud is left for the weapon of one who comes so late: it lies in the shop at once.
            int arm = RoadThing.Arm(RoadThing.Kind(thing));
            if (Gifts >= Ripe.Length && !Owned(arm) && !Sells(arm) && Could(arm)) Shop = new List<int>(Shop) { arm }.ToArray();
            return true;
        }

        /// <summary>It is his: a mask is as strong as the weakest of the three, so he can go along at once; a weapon he takes in his hand.</summary>
        internal void Get(int thing)
        {
            int kind = RoadThing.Kind(thing);
            if (Owned(thing) || !Could(thing)) return;
            if (RoadThing.IsArm(thing)) Arms[kind] = Holds[kind] = 1;
            else
            {
                Has[kind] = 1;
                Steps[kind] = Math.Max(Steps[kind], Weakest);
            }
            Tells(kind);
        }

        /// <summary>What he brings in while the others fight, if he stays at home: two scraps, and one for each of his levels.</summary>
        public int Earns(int kind) => Owns(kind) && !Goes(kind) ? 3 + StepsOf(kind) : 0;

        /// <summary>A fight is over, so much of it done: what fell comes home, and what those at home have caught meanwhile.</summary>
        void Bring(int paper, double done)
        {
            int all = paper;
            foreach (int kind in Rest)
            {
                int caught = (int)Math.Round(Earns(kind) * done);
                Caught[kind] += caught;
                all += caught;
            }
            Paper += all;
            Home += all;
        }

        /// <summary>A file from before the tree: what he has now and what he paid is what he brought home. What he has out of the first three buds was
        /// his gift, and what hung beside it lies in the shop.</summary>
        void MendTree()
        {
            Caught ??= new int[MaskClimb.Kinds];
            Gifts = Math.Max(0, Math.Min(Ripe.Length, Gifts));
            // The smith had it ready for nothing after the second fight, and is gone now: whoever had not fetched it has it all the same.
            if (Home <= 0 && Fights >= 2 && Arms[RoadKits.Stone.Kind] == 0) Arms[RoadKits.Stone.Kind] = 1;
            var sells = new List<int>();
            foreach (int thing in Shop ?? new int[0]) if (Array.IndexOf(Order, thing) >= 0 && !Owned(thing) && Could(thing) && !sells.Contains(thing)) sells.Add(thing);
            Shop = sells.ToArray();
            Home = Math.Max(0, Home);
            if (Home > 0) return;
            Home = Paper;
            foreach (var kit in RoadKits.All)
            {
                if (!Owns(kit.Kind)) continue;
                for (int i = 0; i < Steps[kit.Kind]; i++) Home += PriceOf(i);
                if (Array.IndexOf(RoadKits.Guests, kit) >= 0) Home += kit.Price;
                // Stone's hammer was a gift of the smith's.
                if (Arms[kit.Kind] > 0 && kit != RoadKits.Stone) Home += kit.ArmPrice;
            }
            for (int i = 0; i < 3 && Gifts == i && Home >= Ripe[i]; i++)
            {
                int left = Order[2 * i], right = Order[2 * i + 1];
                if (!Owned(left) && !Owned(right)) break;
                foreach (int thing in new[] { left, right }) if (!Owned(thing)) sells.Add(thing);
                Gifts = i + 1;
            }
            Shop = sells.ToArray();
        }
    }
}
