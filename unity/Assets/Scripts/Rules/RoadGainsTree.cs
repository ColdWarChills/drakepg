using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// The great tree in the middle of the town (2026-12-24, his "some other meta loop ... rebuild the world tree ... just gotta have the
    /// direction"): all paper ever brought home, won or lost, makes it grow, and spending never takes a leaf away. It blossoms seven times, and
    /// each time one of the heroes who are not his yet joins him, for nothing, the one he picks; the others come later. The shop sells only weapons,
    /// one after the other for every hero he has, each at a price that never changes ("Choose one chain hook or paper? why is that?", the same evening:
    /// one place, one kind of thing). Who stays at home works by the tree and brings in a little himself ("like what can masks do").
    /// </summary>
    public sealed partial class RoadGains
    {
        /// <summary>All paper ever brought home: how far the tree has grown.</summary>
        public int Home;
        /// <summary>By the masks' numbers, how many of this one's other weapons he has seen in the shop with the paper for it. What is new there calls him once.</summary>
        public int[] Eyed = new int[RoadKits.Kinds];
        /// <summary>What those at home have brought in since he last came back, by the masks' numbers. Only to be shown.</summary>
        [NonSerialized] public int[] Caught = new int[RoadKits.Kinds];

        /// <summary>So much paper brought home, and it blossoms: the first time behind the second fight, the fourth time about the tenth, the fifth time early in the second climb, the sixth early in the third, the last a few fights later.
        /// (With the third one it is as big as it gets: a tree he has already is never smaller for the hero who came later.)</summary>
        static readonly int[] Ripe = { 100, 310, 700, 1200, 2000, 3000, 4000 };
        const int Whole = 700;

        /// <summary>So many times it blossoms, and with how much paper brought home (from 0; the last one stays as it is).</summary>
        public static int Blossoms => Ripe.Length;
        public static int Blossom(int which) => Ripe[Math.Max(0, Math.Min(which, Ripe.Length - 1))];

        /// <summary>How far the tree has grown with so much brought home, 0 to 1: fast at first, whole with the third blossom.</summary>
        public static double Grown(int home) => Math.Pow(Math.Max(0, Math.Min(1, home / (double)Whole)), .7);

        // --- New heroes ---

        /// <summary>Those who are not his yet, in the order they are shown.</summary>
        public List<int> Away
        {
            get
            {
                var some = new List<int>();
                foreach (var k in RoadKits.Guests) if (!Owns(k.Kind)) some.Add(k.Kind);
                return some;
            }
        }

        /// <summary>Those of them the tree offers with its next blossom, never more than three: the hyena only once two others have joined, the hare once three have,
        /// the mosquito and the llama once four have (RoadKit.After).</summary>
        public List<int> Offered => Away.FindAll(k => RoadKits.Of(k).After <= Joined);

        /// <summary>So many have joined him.</summary>
        public int Joined
        {
            get
            {
                int n = 0;
                foreach (var k in RoadKits.Guests) if (Owns(k.Kind)) n++;
                return n;
            }
        }

        /// <summary>It is in blossom: one of them joins him now, whom he likes.</summary>
        public bool Open => Joined < Ripe.Length && Home >= Ripe[Joined];

        /// <summary>So many can join him now, one after the other: it has blossomed so often since the last one came.</summary>
        public int Blooms
        {
            get
            {
                int n = Joined, had = n;
                while (n < Ripe.Length && Home >= Ripe[n]) n++;
                return n - had;
            }
        }

        /// <summary>How near the next blossom is with so much brought home, 0 to 1 (1: it opens; 0 when all of them are here).</summary>
        public double Swells(int home)
        {
            int n = Joined;
            if (n >= Ripe.Length) return 0;
            int from = n == 0 ? 0 : Ripe[n - 1];
            return Math.Max(0, Math.Min(1, (home - from) / (double)(Ripe[n] - from)));
        }

        /// <summary>So much more has to come home before it opens.</summary>
        public int Until => Joined < Ripe.Length ? Math.Max(0, Ripe[Joined] - Home) : 0;

        /// <summary>He joins, for nothing: as strong as the weakest of the three, so he can go along at once.</summary>
        public bool Take(int kind)
        {
            if (!Open || !Offered.Contains(kind)) return false;
            Has[kind] = 1;
            Steps[kind] = Math.Max(Steps[kind], Weakest);
            Tells(kind);
            return true;
        }

        // --- The shop ---

        /// <summary>It opens behind this fight. Until then nothing is said of the other weapons.</summary>
        public const int ShopFrom = 3;
        public bool Shops => Fights >= ShopFrom;

        /// <summary>Another weapon of his lies in the shop: he is here, and has not got them all. They come one after the other (Ware).</summary>
        public bool Sells(int kind) => Owns(kind) && Arms[kind] < RoadKits.Of(kind).Arms - 1;

        /// <summary>Which one lies there for him (1 his second, 2 his third), or 0: none does.</summary>
        public int Ware(int kind) => Sells(kind) ? Arms[kind] + 1 : 0;

        /// <summary>He has not looked at it yet since he could pay (Eyed: how many of this one's weapons he has looked at).</summary>
        public bool Unseen(int kind) => Sells(kind) && Eyed[kind] <= Arms[kind] && Paper >= RoadKits.Of(kind).ArmPrice;

        /// <summary>Whose weapons lie there, the three who go first, as they walk.</summary>
        public List<int> Goods
        {
            get
            {
                var some = new List<int>();
                foreach (var k in Three()) if (Sells(k.Kind)) some.Add(k.Kind);
                foreach (int k in Rest) if (Sells(k)) some.Add(k);
                return some;
            }
        }

        /// <summary>He buys this one's next weapon, who takes it in his hand at once.</summary>
        public bool Buy(int kind)
        {
            if (!Sells(kind) || Paper < RoadKits.Of(kind).ArmPrice) return false;
            Paper -= RoadKits.Of(kind).ArmPrice;
            Holds[kind] = ++Arms[kind];
            Tells(kind);
            return true;
        }

        /// <summary>Something lies there that he could pay and has not seen since he can.</summary>
        public bool Offers
        {
            get
            {
                foreach (int k in Goods) if (Unseen(k)) return true;
                return false;
            }
        }

        /// <summary>He has looked at what lies there now and he could pay. False: he had already.</summary>
        public bool Eye()
        {
            bool some = false;
            foreach (int k in Goods)
            {
                if (!Unseen(k)) continue;
                Eyed[k] = Ware(k);
                some = true;
            }
            return some;
        }

        // --- At home ---

        /// <summary>What he brings in while the others fight, if he stays at home: two scraps, and one for each of his levels.</summary>
        public int Earns(int kind) => Owns(kind) && !Goes(kind) ? 3 + StepsOf(kind) : 0;

        /// <summary>A fight is over, so much of it done: what fell comes home, and what those at home have brought in meanwhile.</summary>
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

        /// <summary>A file from before the tree: what he has now and what he paid in those days is what he brought home. What an older shop still
        /// had for him is not in the file any more: weapons lie there by themselves, heroes come from the tree.</summary>
        void MendTree()
        {
            Caught ??= new int[RoadKits.Kinds];
            Array.Resize(ref Eyed, RoadKits.Kinds);
            Home = Math.Max(0, Home);
            bool older = Home == 0 && (Paper > 0 || Won > 0 || Joined > 0 || Array.Exists(Steps, s => s > 0) || Array.Exists(Arms, a => a > 0));
            if (!older) { MendBar(); return; }
            // The smith had it ready for nothing after the second fight, and is gone now: whoever had not fetched it has it all the same.
            if (Fights >= 2) Arms[RoadKits.Stone.Kind] = 1;
            Home = Paper;
            foreach (var kit in RoadKits.All)
            {
                if (!Owns(kit.Kind)) continue;
                for (int i = 0; i < Steps[kit.Kind]; i++) Home += PriceOf(i);
                // To take one in cost paper then.
                if (Array.IndexOf(RoadKits.Guests, kit) >= 0) Home += kit == RoadKits.Ram ? 90 : 140;
                // Stone's hammer was a gift of the smith's.
                if (Arms[kit.Kind] > 0 && kit != RoadKits.Stone) Home += kit.ArmPrice;
            }
            MendBar();
        }

        /// <summary>For paper more could join him in those days than the tree has blossomed for: it has grown at least that far, or the bar to the next one
        /// would stand still for a while.</summary>
        void MendBar()
        {
            if (Joined > 0) Home = Math.Max(Home, Ripe[Math.Min(Joined, Ripe.Length) - 1]);
        }
    }
}
