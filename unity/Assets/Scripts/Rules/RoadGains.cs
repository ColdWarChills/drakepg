using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// What stays between two fights (2026-12-23, his "Build the loop"): the scraps of paper the monsters left, won or lost, how
    /// often each mask was made stronger with them, and how many fights of the road are won ("a clear way to progress", 2026-12-24).
    /// </summary>
    [Serializable]
    public sealed partial class RoadGains
    {
        /// <summary>Scraps not given yet; fights so far, won or lost.</summary>
        public int Paper, Fights;
        /// <summary>So many fights of the road are won, one after the other (RoadKits.Road): the next one is his way on.</summary>
        public int Won;
        /// <summary>How much of that next one he has done at best, 0 to 1 (RoadFight.Done).</summary>
        public double Best;
        /// <summary>So many of the fights behind the tenth are open (RoadKits.Beyond): none in his own progress, where the climb ends with the tenth until it is said where the mountain
        /// belongs; it is there where all fights are open to look at (RoadTry). Winning one of them is no step of the climb.</summary>
        public int Beyond;
        /// <summary>Only in a file from the day before the numbered fights: giants beaten, each at the end of five of them.</summary>
        public int Giants;
        /// <summary>How often each mask was made stronger, by its number (MaskClimb.Bow 0 ... Fang 9).</summary>
        public int[] Steps = new int[RoadKits.Kinds];
        /// <summary>Heavy blows each mask has stopped so far, by its number: what the first rings teach ends with it.</summary>
        public int[] Stops = new int[RoadKits.Kinds];
        /// <summary>The town (2026-12-24, his "recruit, upgrade, equip, inspect"), by the masks' numbers: 1 if he was taken in (the first three always
        /// are), how many of his other weapons are there, and which one he holds now (0 his first one).</summary>
        public int[] Has = new int[RoadKits.Kinds], Arms = new int[RoadKits.Kinds], Holds = new int[RoadKits.Kinds];
        /// <summary>Which of the two cards of his third level each wears, by the masks' numbers: 0 none yet, 1 or 2 (RoadPicks.cs). It costs nothing and
        /// may be changed on his page at any time.</summary>
        public int[] Picks = new int[RoadKits.Kinds];
        /// <summary>The three who go, by their masks' numbers; and the others, each at his place on the heroes' screen: who stays at home, and
        /// who is not his yet.</summary>
        public int[] Team = { 6, 1, 0 }, Rest = { 8, 5, 3, 10, 11, 12, 13 };
        /// <summary>Who is new, or has something new, and has not been in a fight with it yet, by the masks' numbers: 0 nothing, else the higher the
        /// later. The next fight begins with three joined blocks of the last one who goes, so that what is new is what he sees first.</summary>
        public int[] News = new int[RoadKits.Kinds];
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
        /// <summary>He could wear one, of these two or of the two of his seventh level, and wears none.</summary>
        public bool Waits(int kind) => PickWaits(kind) || ForkWaits(kind);

        /// <summary>He wears this card from now on. The next fight shows it first.</summary>
        public bool Pick(int kind, int pick)
        {
            if (pick < 1 || pick > 2 || !Picking(kind) || Picks[kind] == pick) return false;
            Picks[kind] = pick;
            Tells(kind);
            return true;
        }

        // --- The three ---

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

        /// <summary>One goes in another's place, and that one stays at home. False: he goes already, he is not his, or the other one does not go.</summary>
        public bool Swap(int comes, int stays)
        {
            int at = Array.IndexOf(Team, stays), from = Array.IndexOf(Rest, comes);
            if (at < 0 || from < 0 || !Owns(comes)) return false;
            Team[at] = comes;
            Rest[from] = stays;
            KeepUp();
            return true;
        }

        /// <summary>He takes this weapon in his hand: his first one, or another that is his.</summary>
        public bool Hold(int kind, int arm)
        {
            if (!HasArm(kind, arm) || Holds[kind] == arm) return false;
            Holds[kind] = arm;
            return true;
        }

        /// <summary>The next fight of the road; with all of them won, the last one again.</summary>
        public int Next => Math.Min(Won, RoadKits.Road.Length - 1 + Beyond);

        /// <summary>A fight is over: what fell stays; the next one won opens the one behind it. One he has won before he may win again.</summary>
        public void Bank(RoadFight fight, int stop)
        {
            Bring(fight.Paper, fight.Done);
            Fights++;
            Finds(fight);
            for (int i = 0; i < Stops.Length; i++) Stops[i] += fight.Stops[i];
            if (fight.Shows >= 0) News[fight.Shows] = 0;
            if (stop < Won || stop >= RoadKits.Road.Length) return;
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
            Beyond = Math.Max(0, Math.Min(Beyond, RoadKits.Beyond.Length));
            Giants = 0;
            Best = Math.Max(0, Math.Min(1, Best));
            Array.Resize(ref News, RoadKits.Kinds);
            for (int i = 0; i < News.Length; i++) News[i] = RoadKits.Of(i) != null ? Math.Max(0, News[i]) : 0;
            if (Fresh >= 0 && Fresh < News.Length && RoadKits.Of(Fresh) != null) News[Fresh] = Math.Max(1, News[Fresh]);
            Fresh = -1;
            Array.Resize(ref Steps, RoadKits.Kinds);
            Array.Resize(ref Stops, RoadKits.Kinds);
            Array.Resize(ref Has, RoadKits.Kinds);
            Array.Resize(ref Arms, RoadKits.Kinds);
            Array.Resize(ref Holds, RoadKits.Kinds);
            Array.Resize(ref Picks, RoadKits.Kinds);
            MendFinds();
            for (int i = 0; i < Steps.Length; i++)
            {
                Steps[i] = Math.Max(0, Math.Min(Levels - 1, Steps[i]));
                Stops[i] = Math.Max(0, Stops[i]);
                var kit = RoadKits.Of(i);
                Has[i] = kit != null && Has[i] > 0 ? 1 : 0;
                Arms[i] = kit != null ? Math.Max(0, Math.Min(kit.Arms - 1, Arms[i])) : 0;
                if (!HasArm(i, Holds[i])) Holds[i] = Math.Max(0, Math.Min(Arms[i], Holds[i]));
                Picks[i] = kit != null && Steps[i] >= PickAt ? Math.Max(0, Math.Min(2, Picks[i])) : 0;
            }
            // Three different ones who are his, or the first three again.
            bool whole = Team != null && Team.Length == RoadKits.First.Length;
            for (int i = 0; whole && i < Team.Length; i++) whole = Team[i] >= 0 && Team[i] < Has.Length && Owns(Team[i]) && Array.IndexOf(Team, Team[i]) == i;
            if (!whole) Team = Array.ConvertAll(RoadKits.First, k => k.Kind);
            // At home all the others: each keeps his place, and whoever is missing (the hyena, in a file from before he came) stands behind them.
            var home = new System.Collections.Generic.List<int>();
            foreach (int k in Rest ?? Array.Empty<int>()) if (RoadKits.Of(k) != null && !Goes(k) && !home.Contains(k)) home.Add(k);
            foreach (var some in new[] { RoadKits.Guests, RoadKits.First }) foreach (var k in some) if (!Goes(k.Kind) && !home.Contains(k.Kind)) home.Add(k.Kind);
            Rest = home.ToArray();
            KeepUp();
            MendClimb();
            MendTree();
        }
    }
}
