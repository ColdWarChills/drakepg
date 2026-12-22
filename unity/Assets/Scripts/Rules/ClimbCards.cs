using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The row cards (2026-12-22): finds that change the block row itself, for the rest of the run. Dealt beside the mask
    // cards in a run (ClimbSetup.Run). Each has two ranks; every number is here, by rank, and its words are built from it.
    public enum RowCard { Sandwich, LongPieces, Ripen, Refill, Echo, Gold, SecondLife, BothBarrels, FullSet, Stitches, Knot, Domino, SetTable }

    public static class RowCards
    {
        public const int Count = 13, MaxRank = 2;
        public static readonly string[] Names = { "Sandwich", "Long pieces", "Ripe fruit", "Refill", "Echo", "Gold leaf",
            "Second life", "Both barrels", "Full set", "Stitches", "Safety knot", "Domino", "Set table" };
        /// <summary>The card's number at rank 1 and 2.</summary>
        static readonly float[][] Numbers = {
            new[] { 4f, 3 },        // Sandwich: every nth block drawn is the same as the second from the row's end
            new[] { 4f, 5 },        // Long pieces: the most blocks a piece joins
            new[] { 5f, 3.5f },     // Ripen: seconds in the row until a block is ripe
            new[] { 1f, 1 },        // Refill: blocks a joined piece's cast draws at once
            new[] { 3f, 2 },        // Echo: pieces of this many blocks or more fire twice
            new[] { 8f, 6 },        // Gold: every nth block drawn is gold
            new[] { 3f, 2 },        // Second life: every nth single comes back
            new[] { 2f, 3 },        // Both barrels: blocks' worth the second shot carries
            new[] { 2f, 3 },        // Full set: blocks' worth each of the three free shots carries
            new[] { 3f, 6 },        // Stitches: health a link mends
            new[] { 1f, 2 },        // Knot: casts elsewhere a chain survives
            new[] { 18f, 30 },      // Domino: damage to every monster at each link, however long the chain
            new[] { 3f, 3 }         // Set table: pieces of three each floor opens with
        };
        public static float Number(RowCard card, int rank) => Numbers[(int)card][Math.Max(1, Math.Min(MaxRank, rank)) - 1];
        /// <summary>Some do all they can at rank 1. Sandwich, Refill and Echo feed each other, so they stay there too.</summary>
        public static int RanksOf(RowCard card) => card == RowCard.SetTable || card == RowCard.Refill || card == RowCard.Sandwich || card == RowCard.Echo ? 1 : MaxRank;

        // Each ripe block adds this to its piece.
        public const float RipePower = .4f;
        public const float GoldTimes = 2;
        // The most Stitches mends on one floor, in links.
        public const int StitchLinks = 8;

        // Five cards wait to be found, each for one thing done in a run; found once, they are dealt from then on.
        public static readonly RowCard[] ToFind = { RowCard.Knot, RowCard.Gold, RowCard.Domino, RowCard.FullSet, RowCard.SetTable };

        const int KnotAt = 5, DominoAt = 8;

        public static string FeatWords(RowCard card)
        {
            switch (card)
            {
                case RowCard.Knot: return $"Reach a chain of {KnotAt}";
                case RowCard.Domino: return $"Reach a chain of {DominoAt}";
                case RowCard.Gold: return "Beat the first boss";
                case RowCard.FullSet: return "Beat the second boss";
                case RowCard.SetTable: return "Beat the third boss";
                default: return "";
            }
        }

        public static bool FeatDone(RowCard card, MaskClimb climb)
        {
            bool won = climb.State == MaskClimb.Phase.Won;
            switch (card)
            {
                case RowCard.Knot: return climb.BestChain >= KnotAt;
                case RowCard.Domino: return climb.BestChain >= DominoAt;
                case RowCard.Gold: return won && climb.Tier == 1;
                case RowCard.FullSet: return won && climb.Tier == 2;
                case RowCard.SetTable: return won && climb.Tier == 3;
                default: return true;
            }
        }

        static string Nth(float n) => n == 2 ? "second" : n == 3 ? "third" : n + "th";

        /// <summary>What the card does at that rank, in one line.</summary>
        public static string Words(RowCard card, int rank)
        {
            float n = Number(card, rank);
            switch (card)
            {
                case RowCard.Sandwich: return $"Every {Nth(n)} block copies the one two before it, so there is a gap to close.";
                case RowCard.LongPieces: return $"Pieces join up to {n} blocks.";
                case RowCard.Ripen: return $"A block held {n:0.#} s ripens. Each ripe block makes its piece hit {RipePower * 100:0}% harder.";
                case RowCard.Refill: return "Cast a joined piece and a new block drops in at once.";
                case RowCard.Echo: return n >= 3 ? "Every triple fires twice." : "Every pair and triple fires twice.";
                case RowCard.Gold: return $"Every {Nth(n)} block is gold: its piece hits x{GoldTimes:0} and pays 1 ink.";
                case RowCard.SecondLife: return $"Every {Nth(n)} single you cast comes back to the row.";
                case RowCard.BothBarrels: return n <= 2 ? "A joined piece also fires a pair of the mask that joined it." : "A joined piece also fires a triple of the mask that joined it.";
                case RowCard.FullSet: return "Chain all three masks one after another and all three fire again.";
                case RowCard.Stitches: return $"Every link mends your weakest mask by {n:0}, up to {n * StitchLinks:0} a floor.";
                case RowCard.Knot: return n <= 1 ? "One cast elsewhere does not end a chain." : "Two casts elsewhere do not end a chain.";
                case RowCard.Domino: return $"Every link strikes all monsters in sight for {n:0}.";
                default: return "Every floor opens with three pieces of three.";
            }
        }
    }

    // What a run carries from one climb into the next (ClimbSetup.Kept).
    [Serializable]
    public sealed class ClimbKept
    {
        // Climbs won in this run so far (1 going into the second).
        public int Acts;
        // By mask id: the level reached and whether its own line was taken from a card.
        public int[] Levels = new int[MaskClimb.Kinds];
        public bool[] Lines = new bool[MaskClimb.Kinds];
        // By row card: its rank, 0 for none.
        public int[] Cards = new int[RowCards.Count];
        // The whole run's seconds, longest chain, monsters felled and ink so far.
        public float Time;
        public int BestChain, Felled, Ink;
        // Where the run began: "Climb again" goes back there.
        public int StartTier = 1, StartDepth = 1;
        // The big block's gauge, and one still held in the row.
        public float Built;
        public bool Big;
    }

    /// <summary>What a door promises for clearing the floor behind it.</summary>
    public enum DoorPrize { None, Ink, Mend, Card, RowCard }

    /// <summary>One of the two ways to the next floor: its twist and its prize.</summary>
    public struct ClimbDoor
    {
        public ClimbTwist Twist;
        public DoorPrize Prize;
        // Ink paid, or health mended on every mask.
        public int Amount;
        // The harder way, with the better prize.
        public bool Hard;
    }
}
