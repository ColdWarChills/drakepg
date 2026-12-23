using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The row cards (2026-12-22): finds that change the block row itself, for the rest of the run. Dealt beside the mask
    // cards in a run (ClimbSetup.Run). Each has two ranks; every number is here, by rank, and its words are built from it.
    public enum RowCard { Sandwich, LongPieces, Ripen, Refill, Echo, Gold, SecondLife, BothBarrels, FullSet, Stitches, Knot, Domino, SetTable,
        Twins, Loner, Packed, Afterglow, Boomerang, Grudge, Trophies, Ladder, Split, Hungry, Finish }

    public static class RowCards
    {
        public const int Count = 24, MaxRank = 2;
        public static readonly string[] Names = { "Sandwich", "Long pieces", "Ripe fruit", "Refill", "Echo", "Gold leaf",
            "Second life", "Both barrels", "Full set", "Stitches", "Safety knot", "Domino", "Set table",
            "Twins", "Odd one out", "Packed house", "Afterglow", "Boomerang", "Grudge", "Trophies", "One, two, three", "Split", "Hungry", "Last word" };
        /// <summary>The card's number at rank 1 and 2.</summary>
        static readonly float[][] Numbers = {
            new[] { 4f, 3 },        // Sandwich: every nth block drawn is the same as the second from the row's end
            new[] { 6f, 7 },        // Long pieces: the most blocks a piece joins (five without it; 4 and 5 before the leaping shots, three without)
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
            new[] { 3f, 3 },        // Set table: pieces of three each floor opens with
            new[] { 7f, 5 },        // Twins: every nth block that falls brings a second one
            new[] { 2f, 2.75f },    // Odd one out: how much harder the only block of its mask hits
            new[] { 1.6f, 2 },      // Packed house: how much harder a cast from a full row hits
            new[] { 1f, 1 },        // Afterglow: gold blocks of each mask after the big block
            new[] { 2f, 1 },        // Boomerang: every nth piece that closes a gap leaves a block of itself
            new[] { 4f, 2.5f },     // Grudge: seconds between two blocks from struck masks
            new[] { 50f, 36 },      // Trophies: every nth monster felled drops a gold block (7 and 5 before the packs)
            new[] { 2.5f, 3.5f },   // One, two, three: how much harder the triple at its end hits
            new[] { 5f, 5 },        // Split: at this hit a shot splits in two
            new[] { 1f, 1 },        // Hungry: hits a monster felled gives back
            new[] { 150f, 150 }     // Last word: how far round the last hit its burst reaches
        };
        /// <summary>The cards a run deals (2026-12-23: only what is seen on the next click; the others stay for old runs).</summary>
        static readonly RowCard[] Deck = { RowCard.LongPieces, RowCard.Echo, RowCard.Refill, RowCard.BothBarrels, RowCard.FullSet, RowCard.Domino,
            RowCard.Twins, RowCard.Trophies, RowCard.Split, RowCard.Hungry, RowCard.Finish };
        public static bool InDeck(RowCard card) => Array.IndexOf(Deck, card) >= 0;
        public static float Number(RowCard card, int rank) => Numbers[(int)card][Math.Max(1, Math.Min(MaxRank, rank)) - 1];
        /// <summary>Some do all they can at rank 1. Sandwich, Refill and Echo feed each other, so they stay there too.</summary>
        public static int RanksOf(RowCard card) => card == RowCard.SetTable || card == RowCard.Refill || card == RowCard.Sandwich || card == RowCard.Echo || card == RowCard.Afterglow ? 1 : MaxRank;

        // Each ripe block adds this to its piece.
        public const float RipePower = .4f;
        public const float GoldTimes = 2;
        // The most Stitches mends on one floor, in links.
        public const int StitchLinks = 8;

        // These cards wait to be found, each for one thing done in a run; found once, they are dealt from then on. Only the
        // ones in the deck are given and shown as the next to find (MaskClimb.Deals).
        public static readonly RowCard[] ToFind = { RowCard.Knot, RowCard.Gold, RowCard.Domino, RowCard.FullSet, RowCard.SetTable,
            RowCard.Afterglow, RowCard.Trophies, RowCard.Grudge, RowCard.Ladder, RowCard.Split, RowCard.Hungry, RowCard.Finish };

        const int KnotAt = 5, DominoAt = 8, BigsAt = 3, FelledAt = 1000, RushAt = 300;

        public static string FeatWords(RowCard card)
        {
            switch (card)
            {
                case RowCard.Knot: return $"Reach a chain of {KnotAt}";
                case RowCard.Domino: return $"Reach a chain of {DominoAt}";
                case RowCard.Gold: return "Beat the first boss";
                case RowCard.FullSet: return "Beat the second boss";
                case RowCard.SetTable: return "Beat the third boss";
                case RowCard.Afterglow: return $"Cast {BigsAt} big blocks in one climb";
                case RowCard.Trophies: return $"Fell {FelledAt} monsters in one run";
                case RowCard.Grudge: return "Beat a boss with a broken mask";
                case RowCard.Ladder: return "Beat a boss at depth 2";
                case RowCard.Split: return "Beat the first boss";
                case RowCard.Hungry: return $"Strike {RushAt} hits in a row";
                case RowCard.Finish: return "Beat the third boss";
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
                case RowCard.Afterglow: return climb.BigCasts >= BigsAt;
                case RowCard.Trophies: return climb.RunFelled >= FelledAt;
                case RowCard.Grudge: return won && climb.AnyBroken;
                case RowCard.Ladder: return won && climb.Depth >= 2;
                case RowCard.Split: return won && climb.Tier == 1;
                case RowCard.Hungry: return climb.BestRush >= RushAt;
                case RowCard.Finish: return won && climb.Tier == 3;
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
                case RowCard.Twins: return $"Every {Nth(n)} block that falls brings a twin.";
                case RowCard.Loner: return $"A single hits x{n:0.##} while it is the only block of its mask in the row.";
                case RowCard.Packed: return $"With the row full, your cast hits x{n:0.##}.";
                case RowCard.Afterglow: return "The big block leaves a gold block of each mask behind.";
                case RowCard.Boomerang: return n <= 1 ? "Every piece that closes a gap leaves a block of itself." : $"Every {Nth(n)} piece that closes a gap leaves a block of itself.";
                case RowCard.Grudge: return $"A mask that is struck drops a block of its own, once every {n:0.#} s.";
                case RowCard.Trophies: return $"Every {Nth(n)} monster felled drops a gold block.";
                case RowCard.Split: return $"At its {Nth(n)} hit a shot splits in two.";
                case RowCard.Hungry: return "A monster felled costs the shot no hit.";
                case RowCard.Finish: return "A shot's last hit strikes everyone near.";
                case RowCard.Ladder: return $"Cast a single, then a pair, then a triple: the triple hits x{n:0.#}.";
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
        public int BestChain, BestRush, Felled, Ink;
        // Where the run began: "Climb again" goes back there.
        public int StartTier = 1, StartDepth = 1;
        // The two masks worn as one (-1: none): the one that has the place and the blocks, the one that rides along on it.
        public int FuseA = -1, FuseB = -1;
        // The cards he passed over at the last stop (MaskClimb.Growth.cs, Code): not dealt at the next.
        public int[] Passed = new int[0];
        // Big blocks the run has dropped: the next takes more hits.
        public int Bigs;
        // The big block's gauge, and one still held in the row.
        public float Built;
        public bool Big;

        public ClimbKept Copy() => (ClimbKept)MemberwiseClone();

        /// <summary>One of the two masks worn as one: it stays with the other for the rest of the run.</summary>
        public bool Tied(int kind) => kind >= 0 && (kind == FuseA || kind == FuseB);

        /// <summary>Between two fights `kind` takes place `slot` of the run's masks: it goes on with the run's level of the one
        /// it replaces. The two levels change hands, so changing back loses nothing and no level is ever there twice. One
        /// already worn only trades places. False for the fused mask's place and for the one that rides along on it.</summary>
        public bool Trade(int[] worn, int slot, int kind)
        {
            int was = worn[slot], at = Array.IndexOf(worn, kind);
            if (at < 0 && (Tied(was) || Tied(kind))) return false;
            worn[slot] = kind;
            if (at >= 0) worn[at] = was;
            else (Levels[was], Levels[kind]) = (Levels[kind], Levels[was]);
            return true;
        }

        /// <summary>Two of the run's masks are still to be put together (MaskClimb.Fuse.cs).</summary>
        public bool FusionOwed => MaskClimb.Fuses && Acts > MaskClimb.FuseAfter && FuseA < 0;

        /// <summary>Puts two of the worn masks together for the rest of the run: `host` keeps its place and its blocks, `guest`
        /// rides along on it, `fill` takes the place that comes free. The two go on at the better one's level, the new one at
        /// the other's, so it does not matter which was picked first.</summary>
        public bool Fuse(int[] worn, int host, int guest, int fill)
        {
            int free = Array.IndexOf(worn, guest);
            if (FuseA >= 0 || host == guest || free < 0 || Array.IndexOf(worn, host) < 0 || fill < 0 || fill >= MaskClimb.Kinds || Array.IndexOf(worn, fill) >= 0) return false;
            worn[free] = fill;
            Levels[fill] = Math.Max(Levels[fill], Math.Min(Levels[host], Levels[guest]));
            Levels[host] = Levels[guest] = Math.Max(Levels[host], Levels[guest]);
            FuseA = host;
            FuseB = guest;
            return true;
        }

        /// <summary>A run fused the old way, before 2026-12-23, still wears both of its pair: the city asks again, the new way.</summary>
        public void Unfuse(int[] worn)
        {
            if (FuseB >= 0 && Array.IndexOf(worn, FuseB) >= 0) FuseA = FuseB = -1;
        }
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
