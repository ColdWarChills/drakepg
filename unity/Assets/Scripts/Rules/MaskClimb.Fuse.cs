using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Two masks made one (2026-12-23). The first boss of a run leaves no cards: it lets him fuse two of his three masks. From
    // then on their blocks join each other in the row, and a piece of them strikes with what both do. So the row grows from
    // short pieces into long ones, and the third mask is the one that sits between them.
    public sealed partial class MaskClimb
    {
        // How many more hits a fused piece makes.
        internal static float FuseHits = 1.35f;
        int fuseA = -1, fuseB = -1;
        /// <summary>The two fused masks (-1: none yet).</summary>
        public (int A, int B) Fused => (fuseA, fuseB);
        public bool IsFused(int kind) => kind >= 0 && (kind == fuseA || kind == fuseB);
        /// <summary>The mask this one is fused with (-1: none).</summary>
        public int PartnerOf(int kind) => kind < 0 ? -1 : kind == fuseA ? fuseB : kind == fuseB ? fuseA : -1;
        /// <summary>Their blocks join each other.</summary>
        public bool Same(int a, int b) => a == b || IsFused(a) && IsFused(b);
        /// <summary>The mask a piece is cast as: the one with more blocks in it, the first block's when they are even.</summary>
        public int KindOf(int start, int size)
        {
            int first = row[start].Kind;
            if (!IsFused(first)) return first;
            int own = 0, n = 0;
            for (int i = start; i < start + size && i < row.Count; i++) { n++; if (row[i].Kind == first) own++; }
            return own * 2 >= n ? first : PartnerOf(first);
        }

        void Fuse(int a, int b) { fuseA = a; fuseB = b; }

        // The three ways to fuse two of three masks.
        void DealFusions()
        {
            offer.Clear();
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) offer.Add(new Card { Kind = worn[i], Other = worn[j], IsFuse = true });
        }
        internal static bool Fusing2 = true;
        /// <summary>The boss just beaten is the one that lets two masks be fused.</summary>
        bool FusionDue => Fusing2 && InRun && ActsDone == 0 && fuseA < 0;
    }
}
