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
        /// <summary>Which of the two cards of his third level each wears, by the masks' numbers: 0 none yet, 1 or 2 (RoadPicks.cs). It costs nothing and
        /// may be changed in the town at any time.</summary>
        public int[] Picks = new int[MaskClimb.Kinds];
        /// <summary>The three who go, by their masks' numbers; and the other three, each at his place at the inn: who waits there to be taken in,
        /// and who rests.</summary>
        public int[] Team = { 6, 1, 0 }, Rest = { 8, 5, 3 };
        /// <summary>Places of the town that are open: 0 none, 1 the smith's, 2 the inn too; and which of them he has looked at, a bit for each
        /// (1 the smith's, 2 the inn). A new one calls for him until he has.</summary>
        public int Town, Met;
        /// <summary>Who is new, or has something new, and has not been in a fight with it yet, by the masks' numbers: 0 nothing, else the higher the
        /// later. The next fight begins with three joined blocks of the last one who goes, so that what is new is what he sees first.</summary>
        public int[] News = new int[MaskClimb.Kinds];
        /// <summary>Only in a file from the morning of 2026-12-24: the one of them there could be (-1: nobody).</summary>
        public int Fresh = -1;

        /// <summary>The levels there are, the first one he has from the start (his "I'd make like 5-10 ... so I'd have easier way to keep it near the
        /// level I'm at, so early on I can simply brute force with stats and farming", 2026-12-24). A fight is made for heroes of its own number
        /// (RoadKits.Road): early a level or two more is enough, the last ones no level alone is.</summary>
        public const int Levels = 10;
        /// <summary>So many steps, and he has two cards to choose from: his third level.</summary>
        public const int PickAt = 2;
        /// <summary>His blows and his health are so many times what they were; from the first step on he has his round block.</summary>
        public static double Power(int steps) => 1 + .35 * steps;
        /// <summary>A fight pays one or two of them all the way.</summary>
        static readonly int[] Prices = { 30, 35, 40, 45, 50, 60, 70, 80, 90 };
        public static int PriceOf(int steps) => Prices[Math.Max(0, Math.Min(steps, Prices.Length - 1))];

        public int StepsOf(int kind) => Steps != null && kind >= 0 && kind < Steps.Length ? Steps[kind] : 0;
        public int Price(int kind) => PriceOf(StepsOf(kind));
        /// <summary>He has the last level.</summary>
        public bool Full(int kind) => StepsOf(kind) >= Levels - 1;
        public bool CanGive(int kind) => !Full(kind) && Paper >= Price(kind);

        /// <summary>The paper goes to one mask: a step stronger. False without enough of it.</summary>
        public bool Give(int kind)
        {
            if (!CanGive(kind) || kind < 0 || kind >= Steps.Length) return false;
            Paper -= Price(kind);
            Steps[kind]++;
            KeepUp();
            return true;
        }

        /// <summary>Who rests keeps up with the weakest of the three: he can take anybody along again.</summary>
        void KeepUp()
        {
            int least = Weakest;
            foreach (int k in Rest) if (Owns(k)) Steps[k] = Math.Max(Steps[k], least);
        }

        // --- The two cards ---

        /// <summary>He is his and has his third level: he may wear one of the two.</summary>
        public bool Picking(int kind) => Owns(kind) && StepsOf(kind) >= PickAt;
        /// <summary>He could wear one and wears none.</summary>
        public bool Waits(int kind) => Picking(kind) && Picks[kind] == 0;

        /// <summary>He wears this card from now on. The next fight shows it first.</summary>
        public bool Pick(int kind, int pick)
        {
            if (pick < 1 || pick > 2 || !Picking(kind) || Picks[kind] == pick) return false;
            Picks[kind] = pick;
            Tells(kind);
            return true;
        }

        // --- The town ---

        /// <summary>After so many fights, won or lost, the smith is there, and the inn; the third one waits at the inn once the first giant is
        /// down.</summary>
        public const int SmithAfter = 2, InnAfter = 3, ThirdAfter = 5;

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

        /// <summary>What his other weapon costs. Stone's is a gift: the first day at the smith's never ends at a price.</summary>
        public static int ArmPrice(int kind) => RoadKits.Of(kind)?.ArmPrice ?? 0;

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

        /// <summary>What it costs to take him in.</summary>
        public static int GuestPrice(int kind) => RoadKits.Of(kind)?.Price ?? 0;

        /// <summary>He has something new to show.</summary>
        void Tells(int kind)
        {
            int last = 0;
            foreach (int n in News) last = Math.Max(last, n);
            News[kind] = last + 1;
        }

        /// <summary>Whose is the newest of the three who go (-1: nothing is new).</summary>
        public int Newest
        {
            get
            {
                int best = -1;
                foreach (int k in Team) if (News[k] > 0 && (best < 0 || News[k] > News[best])) best = k;
                return best;
            }
        }

        /// <summary>A new one is taken in. He is as strong as the weakest of the three: he can go along at once.</summary>
        public bool TakeIn(int kind)
        {
            if (Owns(kind) || RoadKits.Of(kind) == null || Paper < GuestPrice(kind)) return false;
            Paper -= GuestPrice(kind);
            Has[kind] = 1;
            Tells(kind);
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
            KeepUp();
            return true;
        }

        /// <summary>His other weapon is bought, and he takes it in his hand.</summary>
        public bool Forge(int kind)
        {
            var kit = RoadKits.Of(kind);
            int cost = ArmPrice(kind);
            if (kit == null || kit.Arms < 2 || !Owns(kind) || Arms[kind] > 0 || Paper < cost) return false;
            Paper -= cost;
            Arms[kind] = Holds[kind] = 1;
            Tells(kind);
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
            if (fight.Shows >= 0) News[fight.Shows] = 0;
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
            Array.Resize(ref News, MaskClimb.Kinds);
            for (int i = 0; i < News.Length; i++) News[i] = RoadKits.Of(i) != null ? Math.Max(0, News[i]) : 0;
            if (Fresh >= 0 && Fresh < News.Length && RoadKits.Of(Fresh) != null) News[Fresh] = Math.Max(1, News[Fresh]);
            Fresh = -1;
            Array.Resize(ref Steps, MaskClimb.Kinds);
            Array.Resize(ref Stops, MaskClimb.Kinds);
            Array.Resize(ref Has, MaskClimb.Kinds);
            Array.Resize(ref Arms, MaskClimb.Kinds);
            Array.Resize(ref Holds, MaskClimb.Kinds);
            Array.Resize(ref Picks, MaskClimb.Kinds);
            for (int i = 0; i < Steps.Length; i++)
            {
                Steps[i] = Math.Max(0, Math.Min(Levels - 1, Steps[i]));
                Stops[i] = Math.Max(0, Stops[i]);
                var kit = RoadKits.Of(i);
                Has[i] = kit != null && Has[i] > 0 ? 1 : 0;
                Arms[i] = kit != null && kit.Arms > 1 && Arms[i] > 0 ? 1 : 0;
                Holds[i] = Arms[i] > 0 && Holds[i] > 0 ? 1 : 0;
                Picks[i] = kit != null && Steps[i] >= PickAt ? Math.Max(0, Math.Min(2, Picks[i])) : 0;
            }
            // Three different ones who are his, or the first three again.
            bool whole = Team != null && Team.Length == RoadKits.First.Length;
            for (int i = 0; whole && i < Team.Length; i++) whole = Team[i] >= 0 && Team[i] < Has.Length && Owns(Team[i]) && Array.IndexOf(Team, Team[i]) == i;
            if (!whole) Team = Array.ConvertAll(RoadKits.First, k => k.Kind);
            // At the inn the other three.
            whole = Rest != null && Rest.Length == RoadKits.Guests.Length;
            for (int i = 0; whole && i < Rest.Length; i++) whole = RoadKits.Of(Rest[i]) != null && !Goes(Rest[i]) && Array.IndexOf(Rest, Rest[i]) == i;
            if (!whole)
            {
                Rest = new int[RoadKits.Guests.Length];
                int n = 0;
                foreach (var some in new[] { RoadKits.Guests, RoadKits.First }) foreach (var k in some) if (!Goes(k.Kind)) Rest[n++] = k.Kind;
            }
            KeepUp();
        }
    }
}
