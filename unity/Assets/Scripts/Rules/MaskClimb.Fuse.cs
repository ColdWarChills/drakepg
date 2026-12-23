using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Two masks made one (2026-12-23). The second boss of a run leaves no cards: it lets him fuse two of his three masks. From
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
            var on = Onward;
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) offer.Add(new Card { Kind = on[i], Other = on[j], IsFuse = true });
        }
        internal static bool Fusing2 = true;
        /// <summary>The boss just beaten is the one that lets two masks be fused.</summary>
        bool FusionDue => Fusing2 && InRun && ActsDone == FuseAfter && fuseA < 0;
        /// <summary>He closed the game before he chose: the next stop of the run asks again.</summary>
        bool FusionLate => Fusing2 && InRun && ActsDone > FuseAfter && fuseA < 0;

        // The mask a boss gives can be put on at once, in another's place (2026-12-23, the second critic: "my prize sat unused
        // all run"). It takes over all that one had: its level and its part in a fused pair. The three of this climb stay as
        // they are, for the stage behind the panel still shows them.
        int tradeSlot = -1, tradeKind = -1, tradeLevel;
        /// <summary>The place the new mask takes (-1: none).</summary>
        public int TradedAt => tradeSlot;
        /// <summary>The three the run goes on with.</summary>
        public int[] Onward
        {
            get
            {
                var on = (int[])worn.Clone();
                if (tradeSlot >= 0) on[tradeSlot] = tradeKind;
                return on;
            }
        }
        int Passes(int kind) => tradeSlot >= 0 && kind == worn[tradeSlot] ? tradeKind : kind;

        /// <summary>`kind` goes on in place `slot`; the same once more takes it back. Only between a won boss and its spoils.</summary>
        public bool TradeIn(int kind, int slot)
        {
            if (!InRun || State != Phase.Won || spoiled || slot < 0 || slot > 2 || kind < 0 || kind >= Kinds || Wears(kind)) return false;
            if (tradeSlot >= 0) Levels[tradeKind] = tradeLevel;
            Taken.RemoveAll(t => t.StartsWith("wear "));
            if (tradeSlot == slot && tradeKind == kind) { tradeSlot = -1; return true; }
            tradeSlot = slot;
            tradeKind = kind;
            tradeLevel = Levels[kind];
            Levels[kind] = Math.Max(tradeLevel, Levels[worn[slot]]);
            Taken.Add($"wear {ClimbBook.MaskNames[kind]} for {ClimbBook.MaskNames[worn[slot]]}");
            return true;
        }
    }
}
