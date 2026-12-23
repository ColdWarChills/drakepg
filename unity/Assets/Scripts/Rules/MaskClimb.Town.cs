using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What the town's three houses do in a climb (2026-12-22, ClimbTown): the printer's card is there from the first floor
    // of a run, the fortune teller deals the cards again once a climb, the bell's curse lies on the row and pays for it.
    // A first climb's lessons have none of them.
    public sealed partial class MaskClimb
    {
        /// <summary>The curse taken along from the town (-1: none, or this depth has it anyway).</summary>
        public int Toll { get; private set; } = -1;
        /// <summary>The row card this run began with (-1: none).</summary>
        public int Printed { get; private set; } = -1;
        /// <summary>Times the cards can still be dealt again in this climb.</summary>
        public int Redeals { get; private set; }

        void TakeTown()
        {
            if (!InRun || Lesson) return;
            Redeals = Math.Max(0, Setup.Redeals);
            if (Setup.Toll >= 0 && Setup.Toll < ClimbTown.Tolls && Depth < CurseDepth((ClimbCurse)Setup.Toll)) Toll = Setup.Toll;
            if (ActsDone > 0 || Setup.Print < 0 || Setup.Print >= RowCards.Count || cards[Setup.Print] > 0) return;
            Printed = Setup.Print;
            TakeRowCard((RowCard)Printed);
            Taken.Add("printed " + (RowCard)Printed);
        }

        // A run's own first row of blocks, unless a printed Set table lays its own.
        bool RunOpening => Floor == 1 && ActsDone == 0 && Printed != (int)RowCard.SetTable;

        /// <summary>The cards up now may be dealt again: none of them taken yet.</summary>
        public bool CanRedeal => Redeals > 0 && (State == Phase.Choosing && doors.Count == 0 || SpoilsUp)
            // Three masks make three pairs: there is nothing else to deal where two are fused.
            && offer.Count > 0 && !offer.Exists(c => c.Taken || c.IsFuse);

        /// <summary>Deals the cards up now again, as different from them as the pool allows.</summary>
        public bool Redeal()
        {
            if (!CanRedeal) return false;
            Redeals--;
            bool spoils = State == Phase.Won;
            var was = offer.ToArray();
            List<Card> best = null;
            int fewest = int.MaxValue;
            for (int i = 0; i < 12 && fewest > 0; i++)
            {
                Deal();
                if (spoils && !Merged) DealRowCards(3);
                int same = 0;
                foreach (var c in offer) if (Array.Exists(was, o => o.Kind == c.Kind && o.Line == c.Line && o.IsRow == c.IsRow && (!c.IsRow || o.Row == c.Row))) same++;
                if (same >= fewest) continue;
                fewest = same;
                best = new List<Card>(offer);
            }
            offer.Clear();
            offer.AddRange(best);
            return true;
        }

        /// <summary>Floors cleared in this climb so far (0 to 4).</summary>
        public int FloorsCleared => State == Phase.Won ? Last : Math.Max(0, Floor - (State == Phase.Choosing ? 0 : 1));

        /// <summary>The ink this climb pays if it ended now: its waves, floors and boss, more under the bell's curse, and what
        /// was found on the way.</summary>
        public int Pays(bool won, bool firstWin)
        {
            int ink = ClimbGrowth.Pay(Tier, Depth, WavesCleared, TwistsCleared, won, firstWin);
            return (int)Math.Round(ink * ClimbTown.TollPay(Toll) * (Setup?.Bell == true ? ClimbGrowth.BellPay : 1)) + FoundInk;
        }
    }
}
