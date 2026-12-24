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
        /// <summary>The town (2026-12-24, his "recruit, upgrade, equip, inspect"), by the masks' numbers: 1 if he was taken in (the first three always
        /// are), 1 if his other weapon is bought, and which one he holds now (0 his first one).</summary>
        public int[] Has = new int[MaskClimb.Kinds], Arms = new int[MaskClimb.Kinds], Holds = new int[MaskClimb.Kinds];
        /// <summary>The three who go, by their masks' numbers; and the other three, each at his place at the inn: who waits there to be taken in,
        /// and who rests.</summary>
        public int[] Team = { 6, 1, 0 }, Rest = { 8, 5, 3 };
        /// <summary>Places of the town that are open: 0 none, 1 the smith's, 2 the inn too; and which of them he has looked at, a bit for each
        /// (1 the smith's, 2 the inn). A new one calls for him until he has.</summary>
        public int Town, Met;
        /// <summary>Who is new, or has a new weapon, and has not been in a fight with it yet (-1: nobody): the next one begins with three of his
        /// blocks joined, so that what is new is what he sees first.</summary>
        public int Fresh = -1;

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
            // Who rests keeps up with the weakest of the three: he can take anybody along again.
            int least = Weakest;
            foreach (int k in Rest) if (Owns(k)) Steps[k] = Math.Max(Steps[k], least);
            return true;
        }

        // --- The town ---

        /// <summary>After so many fights, won or lost, the smith is there, and the inn; the third one waits at the inn once the first giant is
        /// down. The first weapon is a gift: the first day at the smith's never ends at a price.</summary>
        public const int SmithAfter = 2, InnAfter = 3, ThirdAfter = 5;
        static readonly int[] ArmPrices = { 0, 70, 110 }, GuestPrices = { 90, 140, 200 };

        public bool Smith => Town > 0;
        public bool Inn => Town > 1;

        /// <summary>He is back in the city: its next place opens if he has fought enough. One at a time, the one behind it when he comes back again.</summary>
        public bool Open()
        {
            if (Town > 1 || Fights < (Town == 0 ? SmithAfter : InnAfter)) return false;
            Town++;
            return true;
        }

        /// <summary>This place (1 the smith's, 2 the inn) is open and he has never looked at it.</summary>
        public bool Calls(int place) => Town >= place && (Met & place) == 0;

        /// <summary>He looks at it. True: for the first time.</summary>
        public bool Look(int place)
        {
            if (!Calls(place)) return false;
            Met |= place;
            return true;
        }

        /// <summary>The steps of the weakest of the three who go.</summary>
        public int Weakest
        {
            get
            {
                int least = int.MaxValue;
                foreach (int k in Team) least = Math.Min(least, StepsOf(k));
                return least;
            }
        }

        /// <summary>He is at the inn: he rests there, or he waits to be taken in. The third stranger comes later.</summary>
        public bool There(int kind)
        {
            if (Goes(kind)) return false;
            if (Owns(kind)) return true;
            int at = Array.FindIndex(RoadKits.Guests, k => k.Kind == kind);
            return at >= 0 && (at < 2 || Won >= ThirdAfter);
        }

        /// <summary>Whose weapon the smith has now (-1: he has made them all): one of the three who go, before the others.</summary>
        public int Offer
        {
            get
            {
                int other = -1;
                foreach (var k in RoadKits.All)
                {
                    if (k.Arms < 2 || Arms[k.Kind] > 0 || !Owns(k.Kind)) continue;
                    if (Goes(k.Kind)) return k.Kind;
                    if (other < 0) other = k.Kind;
                }
                return other;
            }
        }

        static int PriceNow(int[] prices, int[] had)
        {
            int n = 0;
            foreach (int h in had) if (h > 0) n++;
            return prices[Math.Min(n, prices.Length - 1)];
        }

        /// <summary>What the smith's next weapon costs: each one more than the one before.</summary>
        public int ArmPrice => PriceNow(ArmPrices, Arms);

        /// <summary>He is one of them.</summary>
        public bool Owns(int kind)
        {
            foreach (var k in RoadKits.First) if (k.Kind == kind) return true;
            return Has[kind] > 0 && RoadKits.Of(kind) != null;
        }

        public bool Goes(int kind) => Array.IndexOf(Team, kind) >= 0;

        /// <summary>The three who go, the one in front first.</summary>
        public RoadKit[] Three()
        {
            var r = new RoadKit[Team.Length];
            for (int i = 0; i < r.Length; i++) r[i] = RoadKits.Of(Team[i]);
            Array.Sort(r, (a, b) => a.Place.CompareTo(b.Place));
            return r;
        }

        /// <summary>What the next one he takes in costs: each one more than the one before.</summary>
        public int GuestPrice => PriceNow(GuestPrices, Has);

        /// <summary>A new one is taken in. He is as strong as the weakest of the three: he can go along at once.</summary>
        public bool TakeIn(int kind)
        {
            if (Owns(kind) || RoadKits.Of(kind) == null || Paper < GuestPrice) return false;
            Paper -= GuestPrice;
            Has[kind] = 1;
            Fresh = kind;
            Steps[kind] = Math.Max(Steps[kind], Weakest);
            return true;
        }

        /// <summary>One goes in another's place, and that one has his at the inn. False: he goes already, he is not his, or the other one does not go.</summary>
        public bool Swap(int comes, int stays)
        {
            int at = Array.IndexOf(Team, stays), from = Array.IndexOf(Rest, comes);
            if (at < 0 || from < 0 || !Owns(comes)) return false;
            Team[at] = comes;
            Rest[from] = stays;
            return true;
        }

        /// <summary>His other weapon is bought, and he takes it in his hand.</summary>
        public bool Forge(int kind)
        {
            var kit = RoadKits.Of(kind);
            int cost = ArmPrice;
            if (kit == null || kit.Arms < 2 || !Owns(kind) || Arms[kind] > 0 || Paper < cost) return false;
            Paper -= cost;
            Arms[kind] = Holds[kind] = 1;
            Fresh = kind;
            return true;
        }

        /// <summary>He takes this weapon in his hand: his first one, or the other if it is bought.</summary>
        public bool Hold(int kind, int arm)
        {
            if (arm != 0 && (arm != 1 || Arms[kind] == 0) || Holds[kind] == arm) return false;
            Holds[kind] = arm;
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
            if (fight.Shows == Fresh) Fresh = -1;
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
            Town = Math.Max(0, Math.Min(2, Town));
            Met &= Town == 0 ? 0 : Town == 1 ? 1 : 3;
            if (Fresh < 0 || Fresh >= MaskClimb.Kinds || RoadKits.Of(Fresh) == null) Fresh = -1;
            Array.Resize(ref Steps, MaskClimb.Kinds);
            Array.Resize(ref Stops, MaskClimb.Kinds);
            Array.Resize(ref Has, MaskClimb.Kinds);
            Array.Resize(ref Arms, MaskClimb.Kinds);
            Array.Resize(ref Holds, MaskClimb.Kinds);
            for (int i = 0; i < Steps.Length; i++)
            {
                Steps[i] = Math.Max(0, Steps[i]);
                Stops[i] = Math.Max(0, Stops[i]);
                var kit = RoadKits.Of(i);
                Has[i] = kit != null && Has[i] > 0 ? 1 : 0;
                Arms[i] = kit != null && kit.Arms > 1 && Arms[i] > 0 ? 1 : 0;
                Holds[i] = Arms[i] > 0 && Holds[i] > 0 ? 1 : 0;
            }
            // Three different ones who are his, or the first three again.
            bool whole = Team != null && Team.Length == RoadKits.First.Length;
            for (int i = 0; whole && i < Team.Length; i++) whole = Team[i] >= 0 && Team[i] < Has.Length && Owns(Team[i]) && Array.IndexOf(Team, Team[i]) == i;
            if (!whole) Team = Array.ConvertAll(RoadKits.First, k => k.Kind);
            // At the inn the other three.
            whole = Rest != null && Rest.Length == RoadKits.Guests.Length;
            for (int i = 0; whole && i < Rest.Length; i++) whole = RoadKits.Of(Rest[i]) != null && !Goes(Rest[i]) && Array.IndexOf(Rest, Rest[i]) == i;
            if (whole) return;
            Rest = new int[RoadKits.Guests.Length];
            int n = 0;
            foreach (var some in new[] { RoadKits.Guests, RoadKits.First }) foreach (var k in some) if (!Goes(k.Kind)) Rest[n++] = k.Kind;
        }
    }
}
