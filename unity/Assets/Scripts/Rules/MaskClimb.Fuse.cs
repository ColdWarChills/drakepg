using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Two masks worn as one (2026-12-23, his "Fusing mask is unintuitive currently": until then both kept their places and only
    // their blocks joined each other, which nobody could see). After its second fight a run puts two of its three masks
    // together, on the square of the city where they stand (Fx/MaskClimbRoomFuse.cs). The first keeps its place and its blocks,
    // the second rides along on it: every cast does what both do and makes the hits of the better one at that size, the two
    // rise together, and what a mask does by being worn (Thorn's growing blocks, Stone's health and the blows it draws) comes
    // along too. The place that comes free takes another of his masks, so the run goes on with three places and four masks.
    public sealed partial class MaskClimb
    {
        int fuseA = -1, fuseB = -1;
        /// <summary>The fused pair: the mask that has the place and the blocks, the one that rides along on it (-1: none).</summary>
        public (int A, int B) Fused => (fuseA, fuseB);
        /// <summary>This worn mask carries another one.</summary>
        public bool IsFused(int kind) => kind >= 0 && kind == fuseA;
        /// <summary>The mask that rides along on this one (-1: none).</summary>
        public int PartnerOf(int kind) => IsFused(kind) ? fuseB : -1;
        /// <summary>The worn mask that is this one or carries it (-1: neither).</summary>
        public int CarrierOf(int kind) => Wears(kind) ? kind : kind == fuseB ? fuseA : -1;
        /// <summary>The joined blocks this mask is for: of two in one the longer piece, for then both do all they can.</summary>
        public int BestFor(int kind) => IsFused(kind) ? Math.Max(BestOf[fuseA], BestOf[fuseB]) : BestOf[kind];

        /// <summary>Two masks may be put together at all (the tests and the bots switch it off).</summary>
        internal static bool Fuses = true;
        /// <summary>The boss just beaten is the one after which two masks become one: the city asks for it.</summary>
        public bool FusionDue => Fuses && InRun && State == Phase.Won && ActsDone == FuseAfter && fuseA < 0;

        // The bots and the cheats go from fight to fight without the city: they take one of the three ways to put two of three
        // masks together as a card, and any other mask takes the free place. A cheat keeps the three masks he picked for it, so
        // there the other mask is the one that rides along.
        int host = -1, guest = -1, fill = -1;

        void DealFusions()
        {
            offer.Clear();
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) offer.Add(new Card { Kind = worn[i], Other = worn[j], IsFuse = true });
        }

        void FuseAny(int a, int b)
        {
            var spare = new List<int>();
            for (int k = 0; k < Kinds; k++) if (!Wears(k)) spare.Add(k);
            int other = spare[Math.Abs(Seed) % spare.Count];
            (host, guest, fill) = Cheated ? (a, other, -1) : (a, b, other);
        }

        // What a bot or a cheat chose, into what the run keeps.
        void PutTogether(ClimbKept kept, int[] on)
        {
            if (host < 0) return;
            if (fill >= 0) { kept.Fuse(on, host, guest, fill); return; }
            (kept.FuseA, kept.FuseB) = (host, guest);
            kept.Levels[guest] = kept.Levels[host];
        }

        // A level more; what rides along rises with it.
        void Raise(int kind)
        {
            if (Levels[kind] < MaxLevel) Levels[kind]++;
            if (IsFused(kind)) Levels[fuseB] = Levels[kind];
        }
    }
}
