using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What carries from one climb to the next. Plain public fields, so JsonUtility can save it; no file work here.
    [Serializable]
    public sealed class ClimbProgress
    {
        // The highest tier that can be climbed (1 to 3).
        public int Open = 1;
        // Mask ids owned: Bow, Fire and Dead from the start, the others won with their houses.
        public List<int> Owned = new List<int> { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
        // Per tier (index tier-1): climbs won, and the fastest win in climb seconds (0 = none yet).
        public int[] Wins = new int[3];
        public float[] Best = new float[3];
        // Ink to spend, and all ever earned (the room shows the pot once there is any).
        public int Ink, Earned;
        // Per mask id, the levels its house adds (0 to 3): the dots after the first.
        public int[] Mastery = new int[MaskClimb.Kinds];
        // The hero's things, steps taken (0 to 3), by ClimbGrowth.Slow .. Picks.
        public int[] Hero = new int[ClimbGrowth.Things];
        // Per tier, the deepest depth won (0 = never won).
        public int[] Deep = new int[3];
        // The leaders (ClimbLeads): per mask id, how much of its deed is done over all climbs; the masks whose way is earned;
        // runs' third bosses beaten with it leading; the deepest depth won so.
        public int[] Deeds = new int[MaskClimb.Kinds];
        public List<int> Leads = new List<int>();
        public int[] LeadWins = new int[MaskClimb.Kinds], LeadDeep = new int[MaskClimb.Kinds];
        // The city (ClimbTown): the places won that are not a mask's or a thing's, and per climb the most floors cleared.
        public List<int> Town = new List<int>();
        // What the printer and the bell could be set to before the city was won back: nothing reads it, his file keeps it.
        public int Plates, Print, Toll;
        public int[] Far = new int[3];
        // The tower's falls. Each brings the night back, a depth deeper (NightDepth), and it takes every place it held (Dark)
        // until he frees it again; what he won there stays his.
        public int Nights;
        public List<int> Dark = new List<int>();
        // The ending was seen: set when its panel is pressed through (SawEnding), for good (false in a file from before it).
        public bool Ended;

        /// <summary>The tower has fallen and the ending was never pressed through: it is still to be shown.</summary>
        public bool EndingOwed => Nights > 0 && !Ended;
        public void SawEnding() { Ended = true; }

        public bool Owns(int kind) => Owned.Contains(kind);

        // A climb may start with an open tier, a depth no deeper than one past its deepest win, and three different masks he owns.
        public bool Allowed(ClimbSetup setup)
        {
            if (setup == null || setup.Tier < 1 || setup.Tier > Open || setup.Worn == null || setup.Worn.Length != 3) return false;
            if (setup.Depth < 1 || setup.Depth > MaxDepth(setup.Tier)) return false;
            var w = setup.Worn;
            if (setup.Lead >= 0 && (!CanLead(setup.Lead) || Array.IndexOf(w, setup.Lead) < 0)) return false;
            return w[0] != w[1] && w[0] != w[2] && w[1] != w[2] && Owns(w[0]) && Owns(w[1]) && Owns(w[2]);
        }

        // --- Leaders ---
        /// <summary>The mask's way is earned: it may lead a run.</summary>
        public bool CanLead(int kind) => Leads != null && Leads.Contains(kind);
        /// <summary>How far its deed is (0 to 1).</summary>
        public float DeedShare(int kind) => CanLead(kind) ? 1 : Deeds == null || kind >= Deeds.Length ? 0 : Math.Min(1, Deeds[kind] / (float)ClimbLeads.DeedAt[kind]);

        /// <summary>A mask's deeds with what this climb did since they were last counted.</summary>
        public int DeedsNow(MaskClimb climb, int kind) => climb.Cheated ? Deeds[kind] : Deeds[kind] + climb.Deeds[kind] - climb.DeedsKept[kind];

        /// <summary>Counts what a climb did toward its masks' ways since the last time: at the moment a way is earned, after
        /// each floor and when the climb is left, so nothing done is ever lost.</summary>
        public void KeepDeeds(MaskClimb climb)
        {
            if (climb == null || climb.Setup == null || climb.DeedsCounted || ClimbLeads.Resting) return;
            if (climb.DeedsWere == null)
            {
                climb.DeedsWere = new float[3];
                for (int i = 0; i < 3; i++) climb.DeedsWere[i] = DeedShare(climb.Worn[i]);
            }
            foreach (int k in climb.Worn)
            {
                int now = DeedsNow(climb, k);
                climb.DeedsKept[k] = climb.Deeds[k];
                if (CanLead(k)) continue;
                Deeds[k] = Math.Min(ClimbLeads.DeedAt[k], now);
                if (Deeds[k] < ClimbLeads.DeedAt[k]) continue;
                Leads.Add(k);
                climb.WaysEarned.Add(k);
            }
        }

        /// <summary>The end of a climb (won, lost or given up), once: what its deeds came to, for the end panel.</summary>
        public void CountDeeds(MaskClimb climb, ClimbReward reward)
        {
            if (climb == null || climb.Setup == null || climb.DeedsCounted || ClimbLeads.Resting) return;
            KeepDeeds(climb);
            climb.DeedsCounted = true;
            reward.DeedsWere = climb.DeedsWere;
            if (climb.WaysEarned.Count > 0) reward.Leads = new List<int>(climb.WaysEarned);
        }

        /// <summary>The deepest depth that climb can be started at now.</summary>
        public int MaxDepth(int tier) => tier < 1 || tier > 3 ? 1 : Math.Min(ClimbGrowth.MaxDepth, DeepOf(tier) + 1);
        int DeepOf(int tier) => Deep != null && Deep.Length >= tier ? Deep[tier - 1] : 0;

        /// <summary>The only place a climb's setup is built from what is kept: the masks' mastery and the hero's steps.</summary>
        public ClimbSetup Setup(int tier, int[] worn, int depth = 1, int lead = -1) => new ClimbSetup
        {
            Tier = tier, Worn = worn != null ? (int[])worn.Clone() : null, Depth = Math.Max(1, depth),
            Mastery = Mastery != null ? (int[])Mastery.Clone() : null, Hero = Hero != null ? (int[])Hero.Clone() : null,
            Locked = LockedCards, Lead = CanLead(lead) && worn != null && Array.IndexOf(worn, lead) >= 0 ? lead : -1,
            Print = PrintNow, Redeals = Lit(ClimbTown.Fortune) ? 1 : 0, Bell = Lit(ClimbTown.Bell)
        };

        // --- The town ---

        /// <summary>The place is lit: its mask is owned, its upgrade has a step, or it was won.</summary>
        public bool Lit(int place) => ClimbTown.IsMask(place) ? Owns(place)
            : ClimbTown.ThingOf(place) is int t && t >= 0 ? Hero != null && t < Hero.Length && Hero[t] > 0 : Town != null && Town.Contains(place);

        // --- The city won back (2026-12-23) ---

        /// <summary>The night has taken this place back since he won it.</summary>
        bool Taken(int place) => Dark != null && Dark.Contains(place);
        /// <summary>The place stands in its light: won, and not taken back.</summary>
        public bool Free(int place) => place != ClimbTown.Tower && Lit(place) && !Taken(place);

        /// <summary>The places that can be fought for now: the first three still dark, the tower alone when none is.</summary>
        public List<int> OpenPlaces()
        {
            var open = new List<int>();
            foreach (int p in ClimbTown.Order) if (open.Count < ClimbTown.OpenAtOnce && !Free(p)) open.Add(p);
            if (open.Count == 0) open.Add(ClimbTown.Tower);
            return open;
        }
        public bool TowerOpen => OpenPlaces()[0] == ClimbTown.Tower;

        /// <summary>How deep this night's runs begin.</summary>
        public int NightDepth => Math.Min(ClimbGrowth.MaxDepth, Math.Max(0, Nights) + 1);

        /// <summary>The fight for a place: the next of the run that waits (its setup, `waiting`), or a new run's first. A place
        /// that is not open gives way to the first that is. The tower is the third stage, never easier than a run's third fight,
        /// and a depth deeper than the night for a run that gets there: one that begins there has no levels and no cards yet.</summary>
        public ClimbSetup FightFor(int place, int[] worn, ClimbSetup waiting = null)
        {
            var open = OpenPlaces();
            var s = waiting ?? Setup(1, worn, NightDepth);
            s.Run = true;
            s.Place = open.Contains(place) ? place : open[0];
            if (s.Place != ClimbTown.Tower) return s;
            s.Tier = 3;
            s.Depth = Math.Min(ClimbGrowth.MaxDepth, Math.Max(s.Depth, NightDepth + (waiting != null ? 1 : 0)));
            // A run may begin at the tower: it is no first fight then.
            s.Kept = s.Kept?.Copy() ?? new ClimbKept { StartTier = 3, StartDepth = s.Depth };
            s.Kept.Acts = Math.Max(TowerActs, s.Kept.Acts);
            return s;
        }
        const int TowerActs = 2;

        /// <summary>A fight for this place was won: its light comes on and what was locked in it is his. False: nothing to win.</summary>
        public bool Win(int place)
        {
            if (place == ClimbTown.Tower)
            {
                if (!TowerOpen) return false;
                Nights++;
                Dark = new List<int>(ClimbTown.Order);
                return true;
            }
            if (place < 0 || place >= ClimbTown.Places || Free(place)) return false;
            Dark?.Remove(place);
            if (Lit(place)) return true;
            if (ClimbTown.IsMask(place)) Owned.Add(place);
            else if (ClimbTown.ThingOf(place) is int t && t >= 0) Hero[t] = Math.Max(1, Hero[t]);
            else (Town ??= new List<int>()).Add(place);
            return true;
        }

        /// <summary>What he wins there, in one line.</summary>
        public string WinWords(int place) => place == ClimbTown.Tower ? "" : ClimbTown.IsMask(place) ? ClimbBook.LevelWords[place, 0]
            : ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbGrowth.HeroWords(t, Math.Max(1, Hero[t])) : ClimbTown.Words(place);

        // --- The houses: a mask begins every run at its house's dots, a thing works as well as its dots say ---

        /// <summary>The dots of a place: how many are lit, of how many (0 of 0: it has none).</summary>
        public (int Lit, int All) Dots(int place) => ClimbTown.IsMask(place) ? (Owns(place) ? 1 + Mastery[place] : 0, MaskClimb.MaxLevel)
            : ClimbTown.ThingOf(place) is int t && t >= 0 ? (Hero[t], ClimbGrowth.Steps) : (0, 0);

        /// <summary>The ink its next dot costs (0: dark, or it has them all).</summary>
        public int DotPrice(int place)
        {
            var (lit, all) = Dots(place);
            return lit <= 0 || lit >= all || !Free(place) ? 0 : ClimbGrowth.DotPrice[lit - 1];
        }
        /// <summary>What its next dot does, in one line ("": it has them all).</summary>
        public string DotWords(int place)
        {
            var (lit, all) = Dots(place);
            return lit >= all ? "" : ClimbTown.IsMask(place) ? ClimbBook.LevelWords[place, lit] : ClimbGrowth.HeroWords(ClimbTown.ThingOf(place), lit + 1);
        }

        /// <summary>Pays for a place's next dot, for good.</summary>
        public bool AddDot(int place)
        {
            if (!Spend(DotPrice(place))) return false;
            if (ClimbTown.IsMask(place)) Mastery[place]++; else Hero[ClimbTown.ThingOf(place)]++;
            return true;
        }

        public int LitCount { get { int n = 0; for (int i = 0; i < ClimbTown.Places; i++) if (Lit(i)) n++; return n; } }

        /// <summary>The printer's card for the next run (-1: none): another one each time, of the cards he can find.</summary>
        public int PrintNow => Lit(ClimbTown.Printer) ? PrintTurn() : -1;

        int PrintTurn()
        {
            var can = new List<int>();
            for (int i = 0; i < RowCards.Count; i++) if (RowCards.InDeck((RowCard)i) && Found((RowCard)i)) can.Add(i);
            // Every climb pays some ink, so this moves on with each one; between two climbs it stays.
            return can.Count == 0 ? -1 : can[(int)((uint)Earned * 2654435761u >> 8) % can.Count];
        }

        /// <summary>What a climb leaves in the town however it ended: how far it got.</summary>
        public void KeepMarks(MaskClimb climb)
        {
            if (climb?.Setup == null) return;
            int t = climb.Tier - 1;
            if (t < 0 || t > 2) return;
            if (Far == null || Far.Length != 3) Far = new int[3];
            Far[t] = Math.Max(Far[t], climb.FloorsCleared);
        }

        /// <summary>The farthest a run has come: floors cleared of its twelve.</summary>
        public int Farthest()
        {
            for (int t = 2; t >= 0; t--) if (Far != null && t < Far.Length && Far[t] > 0) return t * 4 + Far[t];
            return 0;
        }

        // Masks worn in a climb that ended, one bit a mask: kept in his file.
        public int Tried;

        // Row cards found for good (RowCards.ToFind); the others are dealt from the start.
        public List<int> Cards = new List<int>();
        public bool Found(RowCard card) => Array.IndexOf(RowCards.ToFind, card) < 0 || Cards != null && Cards.Contains((int)card);
        public int LockedCards { get { int bits = 0; foreach (var c in RowCards.ToFind) if (!Found(c)) bits |= 1 << (int)c; return bits; } }

        bool Spend(int price)
        {
            if (price <= 0 || Ink < price) return false;
            Ink -= price;
            return true;
        }

        // Call once when a climb ends. Pays ink once for a setup climb, won or lost; a win also counts, and may give a mask
        // or open a climb.
        public ClimbReward Finish(MaskClimb climb)
        {
            var reward = new ClimbReward { Tier = climb?.Tier ?? 0, Depth = climb?.Setup?.Depth ?? 1 };
            if (climb == null || climb.Setup == null || climb.Counted) return reward;
            bool won = climb.State == MaskClimb.Phase.Won;
            if (!won && climb.State != MaskClimb.Phase.Lost) return reward;
            climb.Counted = true;
            foreach (int k in climb.Worn) Tried |= 1 << k;
            int t = climb.Tier - 1, depth = Math.Max(1, climb.Setup.Depth);
            bool firstAtDepth = won && Deep[t] < depth;
            KeepMarks(climb);
            reward.Ink = climb.Pays(won, firstAtDepth);
            climb.PaidInk = reward.Ink;
            Ink += reward.Ink;
            Earned += reward.Ink;
            if (climb.InRun)
                foreach (var c in RowCards.ToFind)
                    if (MaskClimb.Deals(c) && !Found(c) && RowCards.FeatDone(c, climb))
                    {
                        (Cards ??= new List<int>()).Add((int)c);
                        (reward.Cards ??= new List<RowCard>()).Add(c);
                    }
            CountDeeds(climb, reward);
            if (!won) return reward;
            reward.Won = true;
            if (climb.Lead >= 0)
            {
                if (climb.Tier == 3) LeadWins[climb.Lead]++;
                LeadDeep[climb.Lead] = Math.Max(LeadDeep[climb.Lead], depth);
            }
            reward.Time = climb.ClimbTime;
            reward.FirstWin = Wins[t] == 0;
            if (firstAtDepth)
            {
                Deep[t] = depth;
                reward.Deeper = depth < ClimbGrowth.MaxDepth;
            }
            Wins[t]++;
            if (Best[t] <= 0 || climb.ClimbTime < Best[t])
            {
                Best[t] = climb.ClimbTime;
                reward.NewBest = true;
            }
            // A fight of a run frees the place it was for; only a climb on its own gives its boss's mask.
            int prize = ClimbBook.Prize[t];
            if (climb.InRun)
            {
                bool had = Lit(climb.Place);
                if (Win(climb.Place)) { reward.Place = climb.Place; reward.Again = had; }
            }
            else if (!Owns(prize))
            {
                Owned.Add(prize);
                reward.Mask = prize;
            }
            if (climb.Tier < 3 && Open <= climb.Tier)
            {
                Open = climb.Tier + 1;
                reward.Opened = Open;
            }
            // Only owed here: Ended waits until the ending is pressed through, so closing the game before that never loses it.
            reward.Ending = reward.Place == ClimbTown.Tower && !Ended;
            return reward;
        }

        /// <summary>The whole run in numbers, for the ending: each climb's fastest win and their sum, the ink, the masks.</summary>
        public ClimbTotals EndingTotals()
        {
            var t = new ClimbTotals { Best = new float[3], Ink = Earned, Masks = Owned.Count, AllMasks = MaskClimb.Kinds };
            for (int i = 0; i < 3; i++)
            {
                t.Best[i] = Best != null && i < Best.Length ? Math.Max(0, Best[i]) : 0;
                t.Time += t.Best[i];
            }
            return t;
        }

        // Testing: every tier open, every place won, and a pile of ink to try the dots.
        public const int TestInk = 2000;
        public void UnlockAll()
        {
            Open = 3;
            foreach (int place in ClimbTown.Order) Win(place);
            for (int k = 0; k < MaskClimb.Kinds; k++) if (!CanLead(k)) { Leads.Add(k); Deeds[k] = ClimbLeads.DeedAt[k]; }
            Ink += TestInk;
            Earned += TestInk;
        }
    }

    /// <summary>The ending's numbers (ClimbProgress.EndingTotals).</summary>
    public struct ClimbTotals
    {
        // Per climb, the fastest win in seconds (0 = never won), and their sum.
        public float[] Best;
        public float Time;
        // All ink ever earned; masks owned, of how many.
        public int Ink, Masks, AllMasks;

        /// <summary>Seconds as m:ss, or a dash when there is no win.</summary>
        public static string Clock(float seconds)
        {
            if (seconds <= 0) return "-";
            int s = (int)Math.Round(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }

    // What a finished climb newly won. Mask -1 and Opened 0 mean nothing new; Ink is what it paid.
    [Serializable]
    public sealed class ClimbReward
    {
        public int Tier, Depth = 1;
        public bool Won, FirstWin, NewBest;
        // A new deepest win: the next depth of this climb is open.
        public bool Deeper;
        // The tower fell and the ending is not seen yet: it is shown after this climb's own panel.
        public bool Ending;
        public float Time;
        public int Mask = -1, Opened, Ink;
        // The place of the city this fight freed (ClimbTown.Tower: the tower fell); -1: none.
        public int Place = -1;
        // He had won that place in an earlier night already.
        public bool Again;
        // Row cards found by this climb (null: none), dealt from the next run on.
        public List<RowCard> Cards;
        // Masks whose way to lead this climb earned (null: none), and each worn mask's deed share before it.
        public List<int> Leads;
        public float[] DeedsWere;
        public bool Any => Mask >= 0 || Opened > 0;
    }
}
