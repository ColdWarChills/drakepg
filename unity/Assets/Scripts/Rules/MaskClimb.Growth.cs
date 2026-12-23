using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What grows between climbs, as the climb reads it from its setup: masks' mastery, the hero's steps, the depth.
    // A setup with none of them (and the old fixed climb) plays exactly as before.
    public sealed partial class MaskClimb
    {
        public const int MaxLevel = 4;
        int MasteryOf(int kind) => Setup?.Mastery != null && kind >= 0 && kind < Setup.Mastery.Length ? Setup.Mastery[kind] : 0;
        int HeroOf(int thing) => Setup?.Hero != null && thing < Setup.Hero.Length ? Math.Max(0, Math.Min(ClimbGrowth.Steps, Setup.Hero[thing])) : 0;
        /// <summary>A mask's own line, in a setup climb only: from its third mastery step, or taken from a card this climb.</summary>
        bool Sig(int kind) => plans != null && (MasteryOf(kind) >= 3 || lineTaken[kind]);
        /// <summary>The mask's own line works in this climb (mastery, or a card).</summary>
        public bool HasLine(int kind) => kind >= 0 && kind < Kinds && Sig(kind);
        readonly bool[] lineTaken = new bool[Kinds];

        // --- The cards between floors: drawn from a pool by the climb's own stream ---

        /// <summary>One upgrade card: the next level of a worn mask, or (Line) its own line for the rest of the climb.</summary>
        public struct Card
        {
            // -1 for a row card.
            public int Kind;
            public bool Line, Taken, IsRow;
            // Two masks to fuse: Kind and Other (MaskClimb.Fuse.cs).
            public bool IsFuse;
            public int Other;
            public RowCard Row;
        }
        readonly List<Card> offer = new List<Card>();
        /// <summary>The cards up while choosing, in slot order (keys 1 to 3); a taken one stays in its place.</summary>
        public IReadOnlyList<Card> Offer => offer;
        // Its own stream, so a deal never moves the block draw, the plan or the walk speeds.
        readonly Random deal;

        /// <summary>Called as the cards go up: three of the pool (each worn mask's next level, and its own line where it
        /// has none yet), no two alike, three different masks when it can, at least one level when there is one. The old climb: the three levels, as always.</summary>
        void Deal()
        {
            offer.Clear();
            if (plans == null)
            {
                foreach (int k in worn) offer.Add(new Card { Kind = k });
                return;
            }
            if (InRun && Merged) { DealOne(); return; }
            var pool = new List<Card>();
            foreach (int k in worn) if (Levels[k] < MaxLevel) pool.Add(new Card { Kind = k });
            foreach (int k in worn) if (!Sig(k)) pool.Add(new Card { Kind = k, Line = true });
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = deal.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            // Three different masks when the pool allows (2026-12-21: two of three cards were one mask's): the shuffled pool
            // walked once for one card per mask, then the rest in the same order if fewer than three masks have one.
            var used = new List<int>();
            foreach (var c in pool)
                if (offer.Count < 3 && !offer.Exists(o => o.Kind == c.Kind)) { offer.Add(c); used.Add(pool.IndexOf(c)); }
            for (int i = 0; i < pool.Count && offer.Count < 3; i++)
                if (!used.Contains(i)) { offer.Add(pool[i]); used.Add(i); }
            // At least one level card: a line card gives way to its own mask's level when that is in the pool (the masks stay
            // different), else the last card to the first level card left.
            if (offer.Count > 0 && !offer.Exists(c => !c.Line))
            {
                bool swapped = false;
                for (int i = offer.Count - 1; i >= 0 && !swapped; i--)
                {
                    int kind = offer[i].Kind;
                    int level = pool.FindIndex(c => c.Kind == kind && !c.Line);
                    if (level >= 0) { offer[i] = pool[level]; swapped = true; }
                }
                if (!swapped)
                {
                    int level = pool.FindIndex(c => !c.Line);
                    if (level >= 0) offer[offer.Count - 1] = pool[level];
                }
            }
            // Short of three (every level open and every line taken): the masks at their best, as the cards always showed.
            foreach (int k in worn)
                if (offer.Count < 3 && !offer.Exists(c => c.Kind == k && !c.Line)) offer.Add(new Card { Kind = k });
            // In a run a row card takes the place of a mask at its best, else of a line, else of the last card.
            int spare = 0;
            if (RowCardDue)
            {
                foreach (var c in offer) if (!c.Line && Levels[c.Kind] >= MaxLevel) spare++;
                spare = Math.Min(FreeCards(1).Count, Door.Prize == DoorPrize.RowCard ? 3 : Math.Max(1, spare));
                for (int i = 0; i < spare && offer.Count > 3 - spare; i++)
                {
                    int at = offer.FindIndex(c => !c.Line && Levels[c.Kind] >= MaxLevel);
                    if (at < 0) at = offer.FindIndex(c => c.Line);
                    offer.RemoveAt(at < 0 ? offer.Count - 1 : at);
                }
            }
            offer.Sort((a, b) => a.Kind == b.Kind ? a.Line.CompareTo(b.Line) : Array.IndexOf(worn, a.Kind).CompareTo(Array.IndexOf(worn, b.Kind)));
            if (spare > 0) DealRowCards(spare);
        }

        /// <summary>Take card `index` of the offer. False when not choosing, out of range or already taken.</summary>
        public bool Pick(int index)
        {
            if (State != Phase.Choosing || index < 0 || index >= offer.Count || offer[index].Taken) return false;
            Take(index);
            AfterPick();
            return true;
        }

        void Take(int index)
        {
            var card = offer[index];
            card.Taken = true;
            offer[index] = card;
            passed.Clear();
            foreach (var c in offer) if (!c.Taken) passed.Add(Code(c));
            Taken.Add(card.IsFuse ? $"fuse {ClimbBook.MaskNames[card.Kind]} and {ClimbBook.MaskNames[card.Other]}" : card.IsRow ? "row " + card.Row : (card.Line ? "line " : "level ") + ClimbBook.MaskNames[card.Kind]);
            if (card.IsFuse) Fuse(card.Kind, card.Other);
            else if (card.IsRow) TakeRowCard(card.Row);
            else if (card.Line) lineTaken[card.Kind] = true;
            else if (Levels[card.Kind] < MaxLevel) Levels[card.Kind]++;
        }

        // "Two upgrades": the cards stay up for a second pick while one left does something.
        void AfterPick()
        {
            if (--PicksLeft > 0 && offer.Exists(c => !c.Taken && (c.IsRow || c.Line || Levels[c.Kind] < MaxLevel))) return;
            // Every mask mends between floors; a broken one comes back with the same amount.
            MendAll();
            if (InRun && !Merged) { OpenDoors(); return; }
            BeginFloor();
        }

        void MendAll() { foreach (int k in worn) Masks[k] = Math.Min(Full(k), Masks[k] + MendAmount); }

        // One choice of three, not doors and cards and own lines (2026-12-23, his "seems like we are bloating our runs"): a run
        // stops after a climb's first and third floor and after its boss, nine times in all; the second floor runs straight
        // into the third. In one pot lie the next step of each worn mask and the row cards that change what a click does.
        internal static bool Merged = true;
        /// <summary>A row card runs deal now.</summary>
        public static bool Deals(RowCard card) => !Merged || RowCards.InDeck(card);
        // Not in a run's first climb (2026-12-23, his "I don't know what masks do yet and i'm introduced to these things"): there
        // the mask that did the most rises by itself (RaiseUsed), and the first choice of all comes after the boss.
        bool StopsAfter(int floor) => !InRun || !Merged || floor != 2 && !Unasked;
        /// <summary>A climb that asks nothing between its floors: a run's first.</summary>
        public bool Unasked => InRun && Merged && ActsDone < AskFrom;
        // Climbs behind him in this run before floors stop for a choice; before a row card can be in it; before two masks fuse.
        internal static int AskFrom = 1, RowCardsFrom = 2, FuseAfter = 1;
        /// <summary>Row cards are in this run by now: before that no screen names one.</summary>
        public bool CardsKnown => !InRun || !Merged || ActsDone >= RowCardsFrom;

        // Hits each mask made since it last came to a raise.
        readonly int[] used = new int[Kinds];
        /// <summary>Masks that rose a level by themselves; the screen shows each and empties this.</summary>
        public readonly List<int> Raised = new List<int>();
        // After floors 1 and 3 of a run's first climb: a level for the mask that made the most hits since the last time.
        void RaiseUsed(int floor)
        {
            if (!Unasked || floor == 2) return;
            int best = -1;
            foreach (int k in worn) if (Levels[k] < MaxLevel && !Broken(k) && (best < 0 || used[k] > used[best])) best = k;
            Array.Clear(used, 0, used.Length);
            if (best < 0) return;
            Levels[best]++;
            Raised.Add(best);
            Taken.Add("level " + ClimbBook.MaskNames[best]);
        }

        // What he passed over at one stop is not dealt at the next (2026-12-23, the second critic: one card lay in four of five
        // choices, "my runs felt alike"), unless there is nothing else.
        readonly List<int> passed = new List<int>();
        static int Code(Card c) => c.IsFuse ? -1 : c.IsRow ? 100 + (int)c.Row : c.Kind;

        void DealOne()
        {
            if (FusionLate) { DealFusions(); return; }
            var on = Onward;
            var masks = new List<Card>();
            foreach (int k in on) if (Levels[k] < MaxLevel) masks.Add(new Card { Kind = k });
            Shuffle(masks);
            var finds = RowCardDue ? FreeCards(1) : new List<RowCard>();
            Shuffle(finds);
            var oldMasks = masks.FindAll(c => passed.Contains(Code(c)));
            var oldFinds = finds.FindAll(c => passed.Contains(100 + (int)c));
            masks.RemoveAll(c => passed.Contains(Code(c)));
            finds.RemoveAll(c => passed.Contains(100 + (int)c));
            // Two of one kind and one of the other, turn about by the deal's own draw; two of each where four are shown.
            int show = Shown;
            int steps = Math.Min(masks.Count, finds.Count == 0 ? 3 : show > 3 ? 2 : deal.Next(2) + 1);
            steps = Math.Max(steps, Math.Min(masks.Count, show - finds.Count));
            for (int i = 0; i < steps; i++) offer.Add(masks[i]);
            foreach (var c in oldMasks) if (offer.Count + finds.Count + oldFinds.Count < show) offer.Add(c);
            offer.Sort((a, b) => Array.IndexOf(on, a.Kind).CompareTo(Array.IndexOf(on, b.Kind)));
            finds.AddRange(oldFinds);
            for (int i = 0; i < finds.Count && offer.Count < show; i++) offer.Add(new Card { Kind = -1, Row = finds[i], IsRow = true });
            // Fewer than three when the pot runs low, none when it is empty: never a card that does nothing (2026-12-23, the
            // third critic had three of them, "At its best", after six bosses).
        }

        // "Four cards", the hero's fourth thing: one more card to choose from at this stop (floor 1, floor 3, the boss: a step
        // each). It was a second card to take until 2026-12-23: that alone doubled how far a run went, and it is one more card
        // where he wants fewer.
        int Shown => HeroOf(ClimbGrowth.Picks) >= (State == Phase.Won ? 3 : Floor <= 1 ? 1 : 2) ? 4 : 3;

        void OpenCards()
        {
            if (!StopsAfter(Floor)) { MendAll(); RaiseUsed(Floor); BeginFloor(); return; }
            State = Phase.Choosing;
            PayDoor();
            Deal();
            // Nothing left to find: the floor runs straight into the next.
            if (InRun && Merged && offer.Count == 0) { PicksLeft = 0; MendAll(); BeginFloor(); }
        }

        public int Depth => Math.Max(1, Setup?.Depth ?? 1);

        /// <summary>This climb's full health of a mask: FullOf, and more from the hero's "Tougher masks".</summary>
        public int Full(int kind) => FullOf(kind) + ClimbGrowth.SturdyOf(HeroOf(ClimbGrowth.Sturdy));
        /// <summary>The three worn masks' full health together.</summary>
        public int FullHealth => Full(worn[0]) + Full(worn[1]) + Full(worn[2]);

        // The hero's steps.
        public float FocusMax => ClimbGrowth.FocusOf(HeroOf(ClimbGrowth.Slow));
        public int MendAmount => ClimbGrowth.MendOf(HeroOf(ClimbGrowth.Mending));

        // Upgrades still to pick on this floor's cards (two on the first floors with the hero's "Two upgrades").
        public int PicksLeft { get; private set; }
        int PicksFor(int floor) => !(Merged && InRun) && floor <= HeroOf(ClimbGrowth.Picks) ? 2 : 1;

        /// <summary>Waves cleared over the whole climb (12 for a win).</summary>
        public int WavesCleared => State == Phase.Won ? Last * Waves : (Floor - 1) * Waves + Math.Max(0, Wave - 1);

        /// <summary>Floors with a twist that were cleared.</summary>
        public int TwistsCleared
        {
            get
            {
                int n = 0, through = State == Phase.Won ? Floor : Floor - 1;
                for (int f = 1; f <= through; f++) if (TwistOf(f) != ClimbTwist.None) n++;
                return n;
            }
        }

        /// <summary>The worn masks start at level 2 from their first mastery step.</summary>
        void StartLevels()
        {
            foreach (int k in worn) if (MasteryOf(k) >= 1) Levels[k] = 2;
        }
    }
}
