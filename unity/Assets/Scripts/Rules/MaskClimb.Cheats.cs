using System;

namespace Drakepg.Rules
{
    // The designer's cheats (Game/Ui/ClimbCheats.cs opens them, in the editor and a -dev build only): a run put at any floor
    // of any climb, no damage, the floor cleared, a big block, the masks broken. A climb a cheat touched stays Cheated for
    // good, and so does the climb after it: it pays and keeps nothing (ClimbStore).
    public sealed partial class MaskClimb
    {
        bool cheated, unhurt;
        /// <summary>A cheat started or changed this climb: it does not count.</summary>
        public bool Cheated => cheated || Setup?.Cheat == true;

        /// <summary>Nothing takes health from a mask while this is on. Off again, the climb still does not count.</summary>
        public bool NoDamage
        {
            get => unhurt;
            set { unhurt = value; if (value) cheated = true; }
        }

        /// <summary>To be felt before it is decided (2026-12-23, PLANS): in climbs 2 and 3 a charge nobody stops costs as much as
        /// it does in climb 1, about a third of a mask, not a tenth. It makes nothing easier, so the climb still counts.</summary>
        public static bool HardCharges
        {
            get => RushHit[1] > 2;
            set => RushHit = value ? new[] { 1.5f, 4.5f, 5.5f } : new[] { 1.5f, 1.5f, 1.5f };
        }

        /// <summary>The climb does not count from here on.</summary>
        public void MarkCheated() => cheated = true;

        bool CheatNow => plans != null && (State == Phase.Fighting || State == Phase.Waiting);

        /// <summary>Everything on the roads and still to come falls; the floor is won at the next step, the normal way.</summary>
        public bool CheatClearFloor()
        {
            if (!CheatNow) return false;
            cheated = true;
            State = Phase.Fighting;
            while (lined < Waves) LineUpPlanned(lined + 1);
            // The boss falls as a boss does; nothing comes of the other falls.
            foreach (var e in Pack) { e.Routed = !e.Boss; e.Hp = 0; }
            return true;
        }

        /// <summary>A big block in the row now (in place of the last block when the row is full).</summary>
        public bool CheatBigBlock()
        {
            if (!CheatNow || BigSlot >= 0) return false;
            cheated = true;
            built = 0;
            if (row.Count >= Room) row.RemoveAt(row.Count - 1);
            row.Add(BigTile());
            Events.Add((Effect.BigBlock, null, 0));
            return true;
        }

        /// <summary>All three masks break, by the nearest monster: the climb is lost at the next step.</summary>
        public bool CheatLose()
        {
            if (!CheatNow) return false;
            cheated = true;
            State = Phase.Fighting;
            var by = Pack.Count > 0 ? Pack[0] : null;
            charging = false;
            foreach (int k in worn)
            {
                if (Broken(k)) continue;
                Masks[k] = 0;
                BreakMask(k, by);
            }
            return true;
        }

        /// <summary>
        /// A run standing at the start of `floor` of climb `tier`. It begins at climb 1 with `first` (its masks and what is kept
        /// between climbs) and goes through the cards, doors and spoils of every floor before it with a random pick, so what it
        /// has found is what the deals give. `everything`: the worn masks at their top level and every row card at its top
        /// rank from the start.
        /// </summary>
        public static MaskClimb CheatStart(ClimbSetup first, int tier, int floor, bool everything, int seed)
        {
            tier = Math.Max(1, Math.Min(3, tier));
            floor = Math.Max(1, Math.Min(Last, floor));
            first.Tier = first.Depth = 1;
            first.Run = first.Cheat = true;
            first.Lessons = false;
            first.Kept = null;
            if (everything)
            {
                first.Kept = new ClimbKept();
                foreach (int k in first.Worn) first.Kept.Levels[k] = MaxLevel;
                for (int i = 0; i < RowCards.Count; i++) first.Kept.Cards[i] = RowCards.RanksOf((RowCard)i);
            }
            var pick = new Random(seed);
            var run = new MaskClimb(seed, first);
            while (run.Tier < tier || run.Floor < floor)
            {
                run.PassFloor(pick);
                if (run.State == Phase.Won) run = new MaskClimb(pick.Next(), run.After());
            }
            foreach (int k in run.worn) run.Masks[k] = run.Full(k);
            return run;
        }

        // This floor as if it had been cleared: its cards and its door, or the boss's spoils, by chance. Not in the play
        // record's floors: nobody played it.
        void PassFloor(Random pick)
        {
            Pack.Clear();
            Shots.Clear();
            if (Floor == Last)
            {
                State = Phase.Won;
                DealSpoils();
                while (SpoilsUp && TakeSpoil(AnyCard(pick))) { }
                return;
            }
            OpenCards();
            while (State == Phase.Choosing)
                if (!(doors.Count > 0 ? PickDoor(pick.Next(doors.Count)) : Pick(AnyCard(pick)))) throw new InvalidOperationException("A floor's cards could not be passed.");
        }

        int AnyCard(Random pick)
        {
            int left = 0;
            foreach (var c in offer) if (!c.Taken) left++;
            int n = left > 0 ? pick.Next(left) : 0;
            for (int i = 0; i < offer.Count; i++) if (!offer[i].Taken && n-- == 0) return i;
            return -1;
        }
    }
}
