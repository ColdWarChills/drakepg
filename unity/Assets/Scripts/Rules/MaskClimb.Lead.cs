using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The leader (2026-12-22, his ask: "I want to feel like I've earned new playstyles"): one of the three worn masks may
    // lead the run, and each leads in its own way, which changes how the block row itself works: what falls, what joins,
    // what a click takes. No leader is today's plain row; none is needed. The ways are earned by deeds (ClimbLeads.cs),
    // chosen in the masks room before the door, or taken on the spot at a boss when one is earned there. Not on a first
    // climb's lesson floor. A broken leader still leads: a way that comes and goes in a fight cannot be planned with.
    public sealed partial class MaskClimb
    {
        /// <summary>The mask that leads this climb (-1: none, or not yet on the lesson floor).</summary>
        public int Lead => plans == null || ClimbLeads.Resting || LessonFloor || Setup.Lead < 0 || !Wears(Setup.Lead) ? -1 : Setup.Lead;

        // --- Numbers (the bots sweep them) ---
        // How much slower (above 1) or faster the clock drops blocks under each leader.
        internal static float[] LeadPace = { .88f, 1, 1.45f, 1.2f, 1, 1, 1.35f, 1, .85f, 1 };
        public const int LongCap = 5;
        internal static float LongSingle = .6f;
        // Fire's fuse: seconds from piece to piece, how much harder and through how many more each burnt block makes the next.
        public static float FuseGap = .4f, FuseStep = 1;
        internal static float FuseReach = .5f;
        internal static int HarvestDrop = 1, BlowDrop = 2;
        internal static float GrowEvery = 1.7f;
        // The mask that makes blocks (2026-12-23, his "blocks come in slower, unless block generator mask"): worn and standing, Thorn
        // grows its oldest piece short of a three by one block every so many seconds. The other masks get only what falls.
        // Later that day 3 s, was 2.2: with Thorn worn a hand that mashes the biggest piece won climb 2 in 31 of 32 runs (5 of 32
        // with the three of the start), now in 19; whoever waits for joined blocks still wins nearly all (`feel 32 pace=1.3 worn=0,3,2`).
        internal static float SproutEvery = 3;
        /// <summary>How long a piece it grows to: what falls beside it may still join on.</summary>
        internal static int SproutTo = 3;
        /// <summary>Thorn is worn and stands: its blocks grow in the row by themselves.</summary>
        public bool Sprouts => Jumps && plans != null && SproutEvery > 0 && !LessonFloor && CarrierOf(Thorn) is int k && k >= 0 && !Broken(k);
        public const int MovesMax = 3, OwedMax = 6;
        internal static float KeptPair = 1.4f, KeptThree = 1.9f;
        public static float ColdStep = .16f;
        public static int ColdTop = 5;
        public static float BeatPower = .06f, BeatHold = 2.6f;
        public const int BeatTop = 10;
        internal static float GuardBack = 2;

        // --- State the screen shows ---
        /// <summary>The mask of the last cast (-1: none yet).</summary>
        public int LastCast { get; private set; } = -1;
        /// <summary>Storm: blocks that may still be moved; a cast gives one more.</summary>
        public int MovesLeft { get; private set; }
        /// <summary>Ram: the beat, and the seconds it still holds.</summary>
        public int Beat { get; private set; }
        public float BeatLeft { get; private set; }
        public static float BeatTime => BeatHold;
        /// <summary>Fire: how many blocks the running fuse has burnt (one fewer than all): each makes the next piece hotter.</summary>
        public int FuseSteps { get; private set; }
        /// <summary>How near the next piece on the fuse is to going off (0 to 1), and the casts the fuse made since the
        /// screen last looked: where the piece began, its mask and size, and whom it went for.</summary>
        public float FuseShare => 1 - Math.Max(0, Math.Min(1, fuseLeft / FuseGap));
        public readonly List<(int Start, int Kind, int Size, Foe At)> FuseCasts = new List<(int, int, int, Foe)>();
        /// <summary>Frost: how much of a frozen piece's time is left (0 to 1), its blocks counted by KeptSize.</summary>
        public float KeptShare(int start) => row[start].Kept ? Math.Min(1, row[start].Ice / (KeptSize(start) >= 3 ? KeptThree : KeptPair)) : 0;
        /// <summary>Frost: the blocks of the piece that starts here, frozen (where each block stands alone) or not.</summary>
        public int KeptSize(int start)
        {
            int n = Span(start);
            if (row[start].Kept) while (n < PieceCap && start + n < row.Count && row[start + n].Kept && row[start + n].Kind == row[start].Kind && Math.Abs(row[start + n].Ice - row[start].Ice) < .001f) n++;
            return n;
        }
        public bool Fusing { get { for (int i = 0; i < row.Count; i++) if (row[i].Lit) return true; return false; } }
        /// <summary>Blocks earned that wait for room in the row (Necromancer, Stone).</summary>
        public int Owed => owed.Count;
        /// <summary>What was done toward each worn mask's way in this climb (ClimbLeads.DeedWords).</summary>
        public readonly int[] Deeds = new int[Kinds];
        // Kept by ClimbProgress: what of them is counted already, each mask's share as this climb began, and the ways earned in it.
        internal bool DeedsCounted;
        internal readonly int[] DeedsKept = new int[Kinds];
        internal float[] DeedsWere;
        internal readonly List<int> WaysEarned = new List<int>();
        /// <summary>The last cast: whether it closed a gap between two pieces, and which link of a chain it was (0: none).</summary>
        public bool LastJoined { get; private set; }
        public int LastLinks { get; private set; }

        readonly List<(int Kind, bool Gold)> owed = new List<(int, bool)>();
        readonly List<int> reached = new List<int>();
        readonly List<Tile> aside = new List<Tile>();
        float fuseLeft, growLeft, owedLeft;
        bool burning;
        int growing = -1;

        void Deed(int kind, int n = 1) { if (plans != null && Wears(kind)) Deeds[kind] += n; }

        void BeginLead()
        {
            owed.Clear();
            fuseLeft = growLeft = owedLeft = BeatLeft = 0;
            Beat = FuseSteps = 0;
            growing = -1;
            MovesLeft = Lead == Storm ? MovesMax : 0;
        }

        /// <summary>The leader's share of a piece's power: what its tag shows.</summary>
        public float LeadTimes(int start, int size)
        {
            switch (Lead)
            {
                case Bow: return size == 1 && !row[start].Big ? LongSingle : 1;
                case Fire: return burning || LitAt(start) ? 1 + FuseStep * (FuseSteps + 1) : 1;
                case Frost: return 1 + ColdStep * ColdAt(start, size);
                case Ram: return row[start].Kind != LastCast && Beat > 0 ? 1 + BeatPower * Beat : 1;
                default: return 1;
            }
        }

        /// <summary>How many monsters further a piece on Fire's fuse goes: hotter with every block burnt before it.</summary>
        int LeadReach(bool lit) => Lead == Fire && (burning || lit) ? (int)Math.Round(FuseReach * (FuseSteps + 1)) : 0;

        /// <summary>The first slot of the piece the block at `index` belongs to.</summary>
        public int StartOf(int index)
        {
            int start = 0;
            while (start + Span(start) <= index) start += Span(start);
            return start;
        }

        /// <summary>Fire: the piece beginning at `start` is on the fuse (one lit block is enough: it goes off whole).</summary>
        public bool LitAt(int start)
        {
            for (int i = start, end = start + Span(start); i < end; i++) if (row[i].Lit) return true;
            return false;
        }

        // --- Fang: a click also takes the blocks of its mask that stand one block away ---

        /// <summary>The slots a click at `index` would cast, left to right (Fang's reach counted), and their number.</summary>
        public int Reached(int index, List<int> into)
        {
            into.Clear();
            if (index < 0 || index >= row.Count) return 0;
            int start = StartOf(index), size = Span(start);
            for (int i = start; i < start + size; i++) into.Add(i);
            if (Lead != Fang || row[start].Ice > 0 || row[start].Big) return into.Count;
            bool Joins(int i) => i >= 0 && i < row.Count && row[i].Kind == row[start].Kind && row[i].Ice <= 0 && !row[i].Big;
            for (bool more = true; more && into.Count < PieceCap;)
            {
                more = false;
                int right = into[into.Count - 1], left = into[0];
                if (Joins(right + 1)) { into.Add(right + 1); more = true; }
                else if (Joins(right + 2)) { into.Add(right + 2); more = true; }
                if (into.Count >= PieceCap) break;
                if (Joins(left - 1)) { into.Insert(0, left - 1); more = true; }
                else if (Joins(left - 2)) { into.Insert(0, left - 2); more = true; }
            }
            return into.Count;
        }

        /// <summary>How many blocks a click at `index` would cast.</summary>
        public int SizeAt(int index) => Lead == Fang ? Reached(index, reached) : index >= 0 && index < row.Count ? PieceSize(index) : 0;
        int PieceSize(int index) => Span(StartOf(index));

        // Pulls the blocks a click takes together in the row; the ones between them move behind. Returns the first slot of the
        // piece; `reached` holds as many slots as it has blocks.
        int Gather(int index)
        {
            if (Reached(index, reached) < 2 || reached[reached.Count - 1] - reached[0] == reached.Count - 1) return reached[0];
            aside.Clear();
            int first = reached[0], last = reached[reached.Count - 1];
            foreach (int i in reached) aside.Add(row[i]);
            for (int i = first; i <= last; i++) if (!reached.Contains(i)) aside.Add(row[i]);
            for (int i = 0; i < aside.Count; i++) row[first + i] = aside[i];
            return first;
        }

        // --- Storm: a block may be put anywhere else in the row ---

        public bool CanMove(int from) => Lead == Storm && MovesLeft > 0 && CanPlay && from >= 0 && from < row.Count && row[from].Ice <= 0;

        /// <summary>Moves one block (joining its own there keeps the chain) to slot `to` (counted after it is out). A cast gives a move back.</summary>
        public bool MoveBlock(int from, int to)
        {
            if (!CanMove(from)) return false;
            to = Math.Max(0, Math.Min(row.Count - 1, to));
            if (to == from) return false;
            // Only past blocks of its own kind: the row would stand as it stood.
            bool same = true;
            for (int i = Math.Min(from, to); i <= Math.Max(from, to) && same; i++) same = row[i].Kind == row[from].Kind && row[i].Ice <= 0 && !row[i].Big;
            if (same && !row[from].Big) return false;
            var t = row[from];
            row.RemoveAt(from);
            row.Insert(to, t);
            MovesLeft--;
            // Put beside its own it joins them, and a piece joined is the chain's next link, as one that closed a gap is.
            int start = StartOf(to);
            if (HasChains && Span(start) > 1 && !t.Big)
            {
                for (int i = 0; i < row.Count; i++) { var o = row[i]; o.Link = i == to; row[i] = o; }
                Chain = Math.Max(1, Chain);
            }
            if (State == Phase.Waiting) State = Phase.Fighting;
            Events.Add((Effect.Moved, null, from + 16 * to));
            return true;
        }

        // --- Around a cast ---

        /// <summary>Frost: how many casts the piece was kept through (its oldest block counts), up to ColdTop.</summary>
        public int ColdAt(int start, int size)
        {
            int cold = 0;
            for (int i = start; i < start + size && i < row.Count; i++) cold = Math.Max(cold, row[i].Cold);
            return Math.Min(ColdTop, cold);
        }

        // Frost: a joined piece is not spent; it freezes where it lies, thaws by itself and hits harder at each cast. True when
        // it stays.
        bool Keeps(int start, int size)
        {
            if (Lead != Frost || size < 2) return false;
            int cold = Math.Min(ColdTop, ColdAt(start, size) + 1);
            for (int i = start; i < start + size; i++)
                row[i] = new Tile(row[i].Kind) { Ice = size >= 3 ? KeptThree : KeptPair, Kept = true, Cold = cold };
            return true;
        }

        // A single cast beside a frozen piece of Frost's breaks all of its ice.
        void ThawKept(int start, int size, bool tell = true)
        {
            if (Lead != Frost || size != 1) return;
            for (int step = -1; step <= 1; step += 2)
            {
                int i = start + step, kind = i >= 0 && i < row.Count ? row[i].Kind : -1;
                for (int n = 0; n < PieceCap && i >= 0 && i < row.Count && row[i].Kept && row[i].Ice > 0 && row[i].Kind == kind; i += step, n++)
                {
                    var t = row[i];
                    t.Ice = 0;
                    t.Kept = false;
                    row[i] = t;
                    if (tell) Events.Add((Effect.Thaw, null, i));
                }
            }
        }

        void LeadCast(int kind, int start, bool kept, bool wasLit, int size)
        {
            if (Lead == Ram)
            {
                Beat = kind != LastCast && LastCast >= 0 ? Math.Min(BeatTop, Beat + 1) : 0;
                BeatLeft = BeatHold;
            }
            LastCast = kind;
            if (Lead == Storm) MovesLeft = Math.Min(MovesMax, MovesLeft + 1);
            if (Lead == Fire)
            {
                // Every block burnt makes the next piece hotter: a row of joined pieces burns best.
                if (burning || wasLit) FuseSteps += size;
                else
                {
                    // The fuse runs right from the cast: every piece there goes off in turn. A big or a frozen block is passed.
                    bool runs = Fusing;
                    for (int i = start; i < row.Count; i++)
                    {
                        if (row[i].Big || row[i].Ice > 0 || row[i].Lit) continue;
                        var t = row[i];
                        t.Lit = true;
                        row[i] = t;
                    }
                    if (!runs) { FuseSteps = size - 1; fuseLeft = FuseGap; }
                    if (Fusing) Events.Add((Effect.Fuse, null, 0));
                }
            }
            if (Lead == Thorn && !kept) growing = -1;
            else if (Sprouts && growing >= start)
            {
                // The piece that grew left the row: the next one begins anew. One to its right only moved up.
                if (growing < start + size) growing = -1;
                else growing -= size;
            }
        }

        // --- Blocks a leader earns ---

        void Owe(int kind, Foe from, bool gold = false)
        {
            if (Broken(kind)) kind = Array.Find(worn, k => !Broken(k));
            if (owed.Count >= OwedMax || Broken(kind)) return;
            owed.Add((kind, gold));
            if (from != null) Events.Add((Effect.Earned, from, kind));
        }

        // Necromancer: a monster that falls drops a block of the mask cast last.
        void Harvest(Foe e) { if (Lead == Dead && LastCast >= 0) for (int i = 0; i < HarvestDrop + (e.Boss || e.Elite ? 2 : 0); i++) Owe(LastCast, e); }

        // Stone: a blow taken drops the next block, twice.
        void BlowDrops(Foe e)
        {
            if (Lead != Stone) return;
            int kind = Next;
            bool gold = NextGold;
            DrawNext();
            for (int i = 0; i < BlowDrop; i++) Owe(kind, e, gold && i == 0);
        }

        /// <summary>Shell: the slot of the three that stands guard (-1: none): it takes the next blow for the masks.</summary>
        public int GuardAt
        {
            get
            {
                if (Lead != Shell) return -1;
                for (int i = 0; i < row.Count; i += Span(i)) if (Span(i) >= 3) return i;
                return -1;
            }
        }

        // The guard loses a block, and that block strikes back. True: the blow is taken.
        bool Guarded(Foe e)
        {
            int at = GuardAt;
            if (at < 0) return false;
            int kind = row[at].Kind, last = at + Span(at) - 1;
            row.RemoveAt(last);
            Events.Add((Effect.Guard, e, last));
            e.Recover = .66f;
            Shape(kind, 1, 0, 0, 1, out int effects, out _, out _, out _);
            if (e.Armored) Crack(e);
            Apply(e, effects, 1);
            Hit(e, (int)Math.Round(AnswerPower(kind) * GuardBack), Effect.Hit);
            if (e.Hp > 0 && !e.Boss) Toss(e, 760);
            return true;
        }

        // --- Every tick ---

        void StepLead(float dt)
        {
            int lead = Lead;
            if (lead != Thorn && Sprouts) StepGarden(dt, SproutEvery, false);
            if (lead < 0) return;
            if (BeatLeft > 0 && (BeatLeft = Math.Max(0, BeatLeft - dt)) == 0) Beat = 0;
            if (owed.Count > 0 && (owedLeft -= dt) <= 0 && row.Count < Room)
            {
                var (kind, gold) = owed[0];
                owed.RemoveAt(0);
                owedLeft = .09f;
                if (!Broken(kind)) { row.Add(new Tile(kind) { Gold = gold }); Events.Add((Effect.Fell, null, row.Count - 1)); }
            }
            if (lead == Fire) StepFuse(dt);
            if (lead == Thorn) StepGarden(dt, GrowEvery, true);
            if (lead == Frost)
                for (int i = 0; i < row.Count; i++)
                {
                    if (!row[i].Kept) continue;
                    var t = row[i];
                    t.Ice = Math.Max(0, t.Ice - dt);
                    if (t.Ice == 0) { t.Kept = false; Events.Add((Effect.Thaw, null, i)); }
                    row[i] = t;
                }
        }

        void StepFuse(float dt)
        {
            int at = -1;
            for (int i = 0; i < row.Count && at < 0; i++) if (row[i].Lit) at = i;
            if (at < 0 || (fuseLeft -= dt) > 0) return;
            fuseLeft = FuseGap;
            // One the ice took after it was lit goes out.
            if (row[at].Ice > 0 || row[at].Big) { var t = row[at]; t.Lit = false; row[at] = t; return; }
            burning = true;
            Events.Add((Effect.Fuse, null, FuseSteps + 1));
            if (FuseCasts.Count > 8) FuseCasts.Clear();
            // The lit block may have joined unlit ones on its left: the piece goes off whole.
            at = StartOf(at);
            FuseCasts.Add((at, row[at].Kind, Span(at), Attacker));
            Play(at);
            burning = false;
        }

        /// <summary>Thorn: the last slot of the piece that grows next (-1: none), and how far it has come (0 to 1).</summary>
        public int GrowAt => Lead == Thorn || Sprouts ? growing : -1;
        public float GrowShare => Lead == Thorn ? Math.Min(1, growLeft / GrowEvery) : Sprouts ? Math.Min(1, growLeft / SproutEvery) : 0;

        // The oldest piece (leftmost) short of a full one grows a block at a time: any mask's under the leader, else Thorn's own.
        void StepGarden(float dt, float every, bool all)
        {
            int at = -1, cap = all ? PieceCap : Math.Min(PieceCap, SproutTo);
            for (int i = 0; i < row.Count && at < 0; i += Span(i))
                if (!row[i].Big && row[i].Ice <= 0 && Span(i) < cap && !Broken(row[i].Kind) && (all || HasThorn(i))) at = i + Span(i) - 1;
            if (at < 0 || row.Count >= Room) { growing = at; growLeft = Math.Min(growLeft, every); return; }
            if (growing < 0) growLeft = 0;
            growing = at;
            if ((growLeft += dt) < every) return;
            growLeft = 0;
            row.Insert(at + 1, new Tile(row[at].Kind));
            growing = at + 1;
            Events.Add((Effect.Grown, null, at + 1));
        }

        // Thorn's own blocks, or those of the mask that carries it.
        bool HasThorn(int start) => row[start].Kind == CarrierOf(Thorn);
    }
}
