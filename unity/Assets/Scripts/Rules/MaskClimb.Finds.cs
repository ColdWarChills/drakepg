using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>What a deeper round does to the row, one more a depth from the third on (MaskClimb.Finds.cs).</summary>
    public enum ClimbCurse { Frozen, Blind, HardDoors, ShortRow }

    // More to find (2026-12-22): the second hand of row cards, each a thing to look for in the row, and the curses: from
    // depth 3 every depth adds one rule to the row, and the ones before it stay. Depth 2 has the armoured monsters.
    public sealed partial class MaskClimb
    {
        // --- Curses ---
        internal static int CurseFrom = 3;
        public const int FrozenEvery = 6, ShortSlots = 7;
        internal static float FrozenFor = 4;
        /// <summary>A block frozen by the curse has shown its ice a while (the driver's picture).</summary>
        public static float IceMelting => FrozenFor - .5f;
        public static int CurseDepth(ClimbCurse curse) => CurseFrom + (int)curse;
        /// <summary>This climb has that curse.</summary>
        public bool Under(ClimbCurse curse) => InRun && (Depth >= CurseDepth(curse) || Toll == (int)curse);
        /// <summary>The blocks the row holds.</summary>
        public int Room => Under(ClimbCurse.ShortRow) ? ShortSlots : Slots;
        int fallen;

        // --- Row cards ---
        /// <summary>One of the worn masks is broken now.</summary>
        public bool AnyBroken => Array.Exists(worn, k => Broken(k));
        int joinsMade, trophies, trophyMask, twinDue, ladder;
        float grudge;
        /// <summary>How far one, two, three has come (0 to 2 of its casts).</summary>
        public int LadderAt => Has(RowCard.Ladder) ? ladder : 0;

        /// <summary>The card that makes the piece at `start` hit harder now, for its mark on the piece (null: none).</summary>
        public RowCard? StrongBy(int start, int size)
        {
            if (!InRun || row[start].Big || row[start].Ice > 0) return null;
            if (Has(RowCard.Ladder) && size >= 3 && ladder == 2) return RowCard.Ladder;
            if (Has(RowCard.Loner) && Alone(start, size)) return RowCard.Loner;
            if (Has(RowCard.Packed) && row.Count >= Room) return RowCard.Packed;
            return null;
        }

        bool Alone(int start, int size)
        {
            if (size != 1) return false;
            for (int i = 0; i < row.Count; i++) if (i != start && !row[i].Big && Same(row[i].Kind, row[start].Kind)) return false;
            return true;
        }

        // Their share of a piece's power; they multiply, so two of them on one piece is worth planning for.
        float FindsBoost(int start, int size)
        {
            float b = 1;
            if (Has(RowCard.Ladder) && size >= 3 && ladder == 2) b *= Num(RowCard.Ladder);
            if (Has(RowCard.Loner) && Alone(start, size)) b *= Num(RowCard.Loner);
            if (Has(RowCard.Packed) && row.Count >= Room) b *= Num(RowCard.Packed);
            return b;
        }

        // A block a card drops at the row's end. The event's amount: its mask, and 16 times the card.
        bool Drop(int kind, RowCard card, bool gold = false)
        {
            if (row.Count >= Room || Broken(kind)) return false;
            row.Add(new Tile(kind) { Gold = gold });
            Events.Add((Effect.Back, null, kind + 16 * (int)card));
            return true;
        }

        // A block fell into the row by the clock (Step): a twin for every nth, ice on every nth under the first curse.
        void Fell()
        {
            fallen++;
            if (Under(ClimbCurse.Frozen) && fallen % FrozenEvery == 0) { var t = row[row.Count - 1]; t.Ice = FrozenFor; row[row.Count - 1] = t; }
            // No room for the twin: the next block that falls brings it.
            else if (Has(RowCard.Twins) && ++twinDue >= (int)Num(RowCard.Twins) && Drop(row[row.Count - 1].Kind, RowCard.Twins)) twinDue = 0;
        }

        // After a cast of `size` blocks (3 for longer ones); `joined`: it closed a gap.
        void CastFinds(int kind, int size, bool joined)
        {
            if (joined && Has(RowCard.Boomerang) && ++joinsMade % (int)Num(RowCard.Boomerang) == 0) Drop(kind, RowCard.Boomerang);
            if (Has(RowCard.Ladder)) ladder = size == ladder + 1 && size < 3 ? size : size == 1 ? 1 : 0;
        }

        // A swing landed on a mask.
        void Struck(int kind)
        {
            if (!Has(RowCard.Grudge) || grudge > 0 || kind < 0) return;
            if (Drop(kind, RowCard.Grudge)) grudge = Num(RowCard.Grudge);
        }

        // A monster fell.
        void Trophy()
        {
            if (!Has(RowCard.Trophies)) return;
            trophies++;
            PayTrophy();
        }

        // The gold block earned; with a full row it waits for room (StepFinds).
        void PayTrophy()
        {
            if (!Has(RowCard.Trophies) || trophies < (int)Num(RowCard.Trophies)) return;
            for (int i = 0; i < 3; i++)
            {
                if (!Drop(worn[(trophyMask + i) % 3], RowCard.Trophies, true)) continue;
                trophies -= (int)Num(RowCard.Trophies);
                trophyMask += i + 1;
                return;
            }
        }

        void StepFinds(float dt)
        {
            grudge = Math.Max(0, grudge - dt);
            PayTrophy();
            // On the boss's floor its own step melts the ice (StepBoss).
            if (Floor != Last && Under(ClimbCurse.Frozen)) StepIce(dt);
        }
    }
}
