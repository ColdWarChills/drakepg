using System;

namespace Drakepg.Rules
{
    // Chains (2026-12-22): the row's reward for planning. A cast that closes a gap joins the pieces on both sides, starts a
    // chain and marks the joined piece. From then on a cast keeps the chain when it closes another gap or is the marked
    // piece: each is a link, harder by ChainPower a link (up to ChainTop links' worth) and through one more monster (up to
    // ChainReach). Any other cast ends the chain; one that throws a charge back does neither. No timer: only a cast ends it,
    // so it can be held for a charge or a boss. Setup climbs only; the old fixed climb has none.
    // First built with only the marked piece as a link: chasing that lost to simply waiting for good pieces (bots, and the
    // outside designer's probe the same morning), and a chain ended after two.
    public sealed partial class MaskClimb
    {
        /// <summary>This climb's row chains (every setup climb).</summary>
        public bool HasChains => plans != null;
        internal static float ChainPower = .25f;
        public static float ChainTop = 6;
        internal const int ChainReach = 2;
        /// <summary>The links the next chained cast has (0: no chain is up).</summary>
        public int Chain { get; private set; }
        /// <summary>The longest chain cast in this climb, and the casts that were links (bots, the end screen).</summary>
        public int BestChain { get; private set; }
        public int LinksCast { get; private set; }

        /// <summary>The links a cast of the piece at `start` would have (0: it does not keep the chain).</summary>
        public int LinksOf(int start, int size) => Chain > 0 && (Marked(start, size) || Bridges(start, size)) ? Chain : 0;

        /// <summary>The piece the chain's last joining cast made.</summary>
        public bool Marked(int start, int size)
        {
            for (int i = start; i < start + size && i < row.Count; i++) if (row[i].Link) return true;
            return false;
        }

        /// <summary>How much harder a cast with that many links hits.</summary>
        public static float ChainTimes(int links) => 1 + ChainPower * Math.Min(ChainTop, links);

        // The cast piece is out of the row; `gap` is where it was, `joined` whether its two sides are one kind now, `turned`
        // whether it threw a charge back.
        void MoveChain(int gap, bool joined, int links, bool turned)
        {
            if (links == 0 && !joined && Chain > 0)
            {
                if (turned) return;
                // A safety knot (a row card): a cast elsewhere leaves the chain and its mark where they are.
                if (KnotsLeft > 0) { knots++; return; }
            }
            for (int i = 0; i < row.Count; i++)
                if (row[i].Link) { var t = row[i]; t.Link = false; row[i] = t; }
            if (links > 0)
            {
                LinksCast++;
                BestChain = Math.Max(BestChain, links);
            }
            else knots = 0;
            Chain = joined || links > 0 ? links + 1 : 0;
            if (!joined) return;
            // The two blocks that met carry the mark; the whole piece they stand in is the marked one.
            for (int i = gap - 1; i <= gap; i++) { var t = row[i]; t.Link = true; row[i] = t; }
        }
    }
}
