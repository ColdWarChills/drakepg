using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // A run (ClimbSetup.Run, 2026-12-22): climb 1, 2 and 3 one after another with everything found kept, then on again a
    // depth deeper. Each climb is still a MaskClimb of its own (its ink, prize mask and record are paid at its boss as
    // always); this file is what a run adds to it: row cards, the two doors after a floor, the spoils after a boss, and
    // the setup of the climb that follows. A climb without Run plays exactly as before.
    public sealed partial class MaskClimb
    {
        public bool InRun => plans != null && Setup.Run;
        /// <summary>Climbs won in this run before this one.</summary>
        public int ActsDone => Setup?.Kept?.Acts ?? 0;
        /// <summary>The dark place of the city this fight is for (-1: none), and whether it is the tower, a run's end.</summary>
        public int Place => Setup?.Place ?? -1;
        public bool AtTower => Place == ClimbTown.Tower;
        /// <summary>The climb and depth this run began at.</summary>
        public int StartTier => Setup?.Kept?.StartTier ?? Tier;
        public int StartDepth => Setup?.Kept?.StartDepth ?? Depth;
        /// <summary>The ink this climb paid (ClimbProgress.Finish sets it), carried into the run's sum.</summary>
        public int PaidInk { get; internal set; }
        /// <summary>The run so far, this climb with it: floors cleared, seconds, longest chain, monsters, ink.</summary>
        public int RunFloors => ActsDone * Last + (State == Phase.Won ? Last : Floor - (State == Phase.Choosing ? 0 : 1));
        public float RunTime => (Setup?.Kept?.Time ?? 0) + ClimbTime;
        public int RunChain => Math.Max(Setup?.Kept?.BestChain ?? 0, BestChain);
        /// <summary>The most hits in a row of the whole run (MaskClimb.Jumps.cs).</summary>
        public int RunRush => Math.Max(Setup?.Kept?.BestRush ?? 0, BestRush);
        public int RunFelled => (Setup?.Kept?.Felled ?? 0) + Felled;
        public int RunInk => (Setup?.Kept?.Ink ?? 0) + PaidInk;

        // --- Row cards ---
        readonly int[] cards = new int[RowCards.Count];
        /// <summary>The rank of a row card in this run (0: not taken).</summary>
        public int RankOf(RowCard card) => cards[(int)card];
        bool Has(RowCard card) => cards[(int)card] > 0;
        float Num(RowCard card) => RowCards.Number(card, cards[(int)card]);
        public int CardsTaken { get { int n = 0; foreach (int r in cards) n += r; return n; } }
        /// <summary>The most blocks one piece joins.</summary>
        public int PieceCap => !Jumps ? (Has(RowCard.LongPieces) ? (int)Num(RowCard.LongPieces) - 2 : 3) + (Lead == Bow ? LongCap - 3 : 0) :
            Math.Min(7, Has(RowCard.LongPieces) ? BaseCap - 5 + (int)Num(RowCard.LongPieces) : BaseCap);
        // While shots leap a piece joins up to five (2026-12-23; three before, as in the old climb): with three the biggest piece
        // was nearly always lying there already, and a hand that never planned did as well as one that did. Now popping the one
        // block between two and three of a kind makes a five.
        internal static int BaseCap = 5;

        int drawn, goldDrawn, singleCount, knots, stitched;
        readonly List<int> setCasts = new List<int>();
        /// <summary>The different masks cast one after another toward a full set (0 to 2).</summary>
        public IReadOnlyList<int> SetSoFar => setCasts;
        /// <summary>Casts elsewhere the chain still survives.</summary>
        public int KnotsLeft => Has(RowCard.Knot) ? Math.Max(0, (int)Num(RowCard.Knot) - knots) : 0;
        public bool NextGold { get; private set; }
        /// <summary>Ink found in this climb (gold blocks, a door's prize), paid with the climb.</summary>
        public int FoundInk { get; private set; }
        public float RipeAfter => Has(RowCard.Ripen) ? Num(RowCard.Ripen) : 0;
        public bool Ripe(int index) => Has(RowCard.Ripen) && !row[index].Big && row[index].Age >= Num(RowCard.Ripen);

        // The next block of the row, and whether it is gold. Sandwich: every nth is the kind of the second from the
        // row's end, so the last block stands between two of a kind.
        void DrawNext()
        {
            Next = Draw();
            if (!InRun) return;
            drawn++;
            if (Has(RowCard.Sandwich) && drawn % (int)Num(RowCard.Sandwich) == 0 && row.Count > 1 && !row[row.Count-2].Big && !Broken(row[row.Count-2].Kind)) Next = row[row.Count-2].Kind;
            NextGold = Has(RowCard.Gold) && ++goldDrawn % (int)Num(RowCard.Gold) == 0;
        }

        /// <summary>How much harder the piece at `start` hits for its ripe and gold blocks.</summary>
        public float Boost(int start, int size)
        {
            if (!InRun) return 1;
            float b = 1;
            int ripe = 0;
            bool gold = false;
            for (int i = start; i < start + size; i++) { if (Ripe(i)) ripe++; gold |= row[i].Gold; }
            b += RowCards.RipePower * ripe;
            if (gold) b *= RowCards.GoldTimes;
            return b * FindsBoost(start, size) * LeadTimes(start, size);
        }

        // "Every triple fires twice."
        bool Echoes(int size) => InRun && Has(RowCard.Echo) && size >= (int)Num(RowCard.Echo);

        // The row cards' share of a cast, after its own shots are away. `gifts` are the masks that joined the piece.
        void CastCards(int kind, int size, int gifts, int links, int golds, int effects, int power, int pierce, int count, Foe skip, int road)
        {
            if (!InRun) return;
            if (golds > 0) { FoundInk += golds; Events.Add((Effect.Gold, null, golds)); }
            if (Echoes(size))
            {
                for (int i = 0; i < count; i++)
                {
                    var again = Launch(kind, effects, i == 0 || Jumps ? power : power / 2, Jumps ? ShareOf(pierce, count, i) : pierce, size, .2f + i * .105f, road: road);
                    again.Skip = skip;
                    if (Jumps && count + i < LastPlan.Own && LastPlan.Way[count + i].Count > 0) { SetWay(again, count + i); again.Only = again.Way[0]; }
                }
                if (Has(effects, Storm)) CallBolts(size, road);
                Events.Add((Effect.Echo, null, kind));
            }
            // A piece a join made, whether or not the chain still runs.
            if (gifts != 0)
            {
                if (Has(RowCard.BothBarrels))
                {
                    int n = 0;
                    for (int k = 0; k < Kinds; k++)
                        if (k != kind && Has(gifts, k)) Extra(k, (int)Num(RowCard.BothBarrels), .12f + .08f * n++, 1);
                }
                if (Has(RowCard.Refill) && row.Count < Room && !Broken(Next))
                {
                    row.Add(new Tile(Next) { Gold = NextGold });
                    DrawNext();
                    Events.Add((Effect.Refill, null, row[row.Count-1].Kind));
                }
            }
            if (links > 0)
            {
                if (Has(RowCard.Stitches) && stitched < RowCards.StitchLinks)
                {
                    int weakest = Weakest(false);
                    if (weakest >= 0)
                    {
                        int was = Masks[weakest];
                        stitched++;
                        Masks[weakest] = Math.Min(Full(weakest), was + (int)Num(RowCard.Stitches));
                        if (Masks[weakest] > was) Events.Add((Effect.Mend, null, weakest + 16 * (Masks[weakest] - was)));
                    }
                }
                if (Has(RowCard.Domino))
                {
                    int hit = (int)Num(RowCard.Domino);
                    Events.Add((Effect.Domino, null, links));
                    foreach (var e in Pack) if (Open(e)) Hit(e, hit, Effect.Arc);
                }
            }
            if (Has(RowCard.FullSet))
            {
                if (links == 0 || setCasts.Contains(kind)) setCasts.Clear();
                setCasts.Add(kind);
                if (setCasts.Count >= 3)
                {
                    setCasts.Clear();
                    Events.Add((Effect.FullSet, null, 0));
                    for (int i = 0; i < 3; i++) if (!Broken(worn[i])) Extra(worn[i], (int)Num(RowCard.FullSet), .16f + .09f * i, 1);
                }
            }
            if (size == 1 && Has(RowCard.SecondLife) && ++singleCount % (int)Num(RowCard.SecondLife) == 0) Drop(kind, RowCard.SecondLife);
        }

        // A free shot of a mask, that many blocks strong; it never lifts, shoves or mends.
        void Extra(int kind, int blocks, float wait, float times)
        {
            Shape(kind, blocks, 0, 0, times, out int effects, out int power, out int pierce, out _);
            Launch(kind, effects, power, pierce, blocks, wait).Skip = SkipFor(Leader);
            if (Has(effects, Storm)) CallBolts(blocks, RoadNow(SkipFor(Leader)));
        }

        void AgeRow(float dt)
        {
            if (!Has(RowCard.Ripen)) return;
            for (int i = 0; i < row.Count; i++)
            {
                if (row[i].Ice > 0) continue;
                var t = row[i];
                t.Age += dt;
                row[i] = t;
            }
        }

        // Set table: a floor opens with three pieces of three, in the order the masks are worn.
        bool LaySetTable()
        {
            if (!Has(RowCard.SetTable) || RunOpening) return false;
            for (int i = 0; i < Room; i++) if (!Broken(worn[i / 3])) row.Add(new Tile(worn[i / 3]));
            return true;
        }

        // Nothing any more (a mastery step laid a pair until the houses, 2026-12-23). Its one call is in MaskClimb.BeginFloor:
        // both go once the two branches are one.
        void OpenPairs() { }

        // --- The deal ---
        // In a run one of the three cards is a row card (from the second deal of a first climb's lesson).
        // 2026-12-23: none before the masks are known, a run's first two climbs (RowCardsFrom, MaskClimb.Growth.cs).
        bool RowCardDue => InRun && (Merged ? ActsDone + (State == Phase.Won ? 1 : 0) >= RowCardsFrom : !(Lesson && Floor <= 1)) && FreeCards(1).Count > 0;

        List<RowCard> FreeCards(int needed)
        {
            var free = new List<RowCard>();
            for (int i = 0; i < RowCards.Count; i++)
                if (cards[i] < (Merged ? 1 : RowCards.RanksOf((RowCard)i)) && (Setup.Locked & (1 << i)) == 0 && (!Merged || RowCards.InDeck((RowCard)i))) free.Add((RowCard)i);
            return free;
        }

        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = deal.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // Puts `n` row cards into the offer in place of its last cards.
        void DealRowCards(int n)
        {
            var free = FreeCards(n);
            Shuffle(free);
            for (int i = 0; i < n && i < free.Count; i++)
            {
                var card = new Card { Kind = -1, Row = free[i], IsRow = true };
                if (offer.Count >= 3) offer[3 - n + i] = card; else offer.Add(card);
            }
        }

        void TakeRowCard(RowCard card) => cards[(int)card] = Math.Min(RowCards.RanksOf(card), cards[(int)card] + 1);

        // --- Doors ---
        readonly List<ClimbDoor> doors = new List<ClimbDoor>();
        /// <summary>The two ways to the next floor, up after a floor's cards in a run; empty otherwise.</summary>
        public IReadOnlyList<ClimbDoor> Doors => doors;
        /// <summary>The door this floor was entered by (Prize None on a climb's first floor).</summary>
        public ClimbDoor Door { get; private set; }

        // What a twist costs on climb 2, in health of 132 (the outside designer's probe): the first three cost nothing or give
        // some back, the others 3 (Slow hands), 6 (Twin leaders) and more (Rear guard).
        static readonly ClimbTwist[] EasyTwists = { ClimbTwist.Stampede, ClimbTwist.Swarm, ClimbTwist.FullHand },
            HardTwists = { ClimbTwist.SlowHands, ClimbTwist.TwinLeaders, ClimbTwist.RearGuard };

        ClimbTwist DoorTwist(ClimbTwist[] from, int next)
        {
            var left = new List<ClimbTwist>();
            foreach (var t in from)
            {
                // Slow hands starves a newcomer of clicks; a rear guard and a boss together are a wall.
                if (Lesson && t == ClimbTwist.SlowHands || next == Last && t == ClimbTwist.RearGuard) continue;
                left.Add(t);
            }
            // One he has not met in this climb, when there is one.
            var fresh = left.FindAll(t => { for (int f = 1; f <= Floor; f++) if (twists[f] == t) return false; return true; });
            if (fresh.Count > 0) left = fresh;
            return left[deal.Next(left.Count)];
        }

        // Always an easy way with a small prize on the left and a hard one with a big prize on the right, two kinds of prize.
        void OpenDoors()
        {
            doors.Clear();
            int next = Floor + 1;
            // Mending is only tempting to someone hurt.
            bool hurt = Health <= FullHealth * .85f;
            var easy = hurt && deal.Next(2) == 0 ? DoorPrize.Mend : DoorPrize.Ink;
            var big = new List<DoorPrize>();
            // The hard way to the boss: two of its spoils.
            if (FreeCards(1).Count > (next == Last ? 1 : 0)) big.Add(DoorPrize.RowCard);
            if (next < Last) big.Add(DoorPrize.Card);
            if (easy != DoorPrize.Ink) big.Add(DoorPrize.Ink);
            if (easy != DoorPrize.Mend && hurt || big.Count == 0) big.Add(DoorPrize.Mend);
            // A first climb's floor 2 keeps one new thing (a piece at its mask's best size): the easy way there has no twist.
            if (Under(ClimbCurse.HardDoors))
            {
                // No easy way any more: two hard ones, with two kinds of prize.
                var one = DoorTwist(HardTwists, next);
                var others = Array.FindAll(HardTwists, t => t != one);
                var prize = big[deal.Next(big.Count)];
                if (big.Count > 1) big.Remove(prize); else big[0] = DoorPrize.Ink;
                doors.Add(NewDoor(one, prize, true));
                doors.Add(NewDoor(DoorTwist(others, next), big[deal.Next(big.Count)], true));
                return;
            }
            doors.Add(NewDoor(Lesson && next == 2 ? ClimbTwist.None : DoorTwist(EasyTwists, next), easy, false));
            doors.Add(NewDoor(DoorTwist(HardTwists, next), big[deal.Next(big.Count)], true));
        }

        ClimbDoor NewDoor(ClimbTwist twist, DoorPrize prize, bool hard) => new ClimbDoor
        {
            Twist = twist, Prize = prize, Hard = hard,
            Amount = prize == DoorPrize.Ink ? (int)Math.Round((hard ? 14 + 4 * Floor : 5 + 2 * Floor) * (1 + .5f * (Tier - 1)) * ClimbGrowth.DepthPay(Depth)) :
                prize == DoorPrize.Mend ? hard ? HardMend : EasyMend : 0
        };
        internal const int EasyMend = 5, HardMend = 12;

        /// <summary>Go through door `index`. False when no doors are up.</summary>
        public bool PickDoor(int index)
        {
            if (State != Phase.Choosing || index < 0 || index >= doors.Count) return false;
            var door = doors[index];
            int next = Floor + 1;
            if (door.Twist != twists[next]) Replan(next, door.Twist);
            doors.Clear();
            Taken.Add($"{(door.Hard ? "hard" : "easy")} door: {door.Twist}, {door.Prize}");
            Door = door;
            // The mend is taken at the door: it is for the floor behind it.
            if (door.Prize == DoorPrize.Mend) foreach (int k in worn) Masks[k] = Math.Min(Full(k), Masks[k] + door.Amount);
            BeginFloor();
            return true;
        }

        // The floor behind a door is cleared: ink at once; a second card is counted in when the cards go up.
        void PayDoor()
        {
            if (Door.Prize == DoorPrize.Ink) FoundInk += Door.Amount;
            else if (Door.Prize == DoorPrize.Card || Door.Prize == DoorPrize.RowCard) PicksLeft++;
        }

        // --- After the boss ---
        bool spoiled;
        /// <summary>The boss's spoils are up: three row cards (or mask cards when none are left), one to take.</summary>
        public bool SpoilsUp => InRun && State == Phase.Won && spoiled && SpoilPicks > 0 && offer.Exists(c => !c.Taken);
        /// <summary>Spoils still to take: one, or two when the boss was reached by the hard way that promised it.</summary>
        public int SpoilPicks { get; private set; }

        /// <summary>Deals the spoils of a won climb in a run. Once, and none after the tower: the run is over.</summary>
        public bool DealSpoils()
        {
            if (!InRun || State != Phase.Won || spoiled || AtTower) return false;
            spoiled = true;
            SpoilPicks = Door.Prize == DoorPrize.RowCard ? 2 : 1;
            offer.Clear();
            if (FusionDue) { DealFusions(); return true; }
            Deal();
            if (!Merged) DealRowCards(3);
            return true;
        }

        public bool TakeSpoil(int index)
        {
            if (!SpoilsUp || index < 0 || index >= offer.Count || offer[index].Taken) return false;
            Take(index);
            SpoilPicks--;
            return true;
        }

        /// <summary>The setup of the climb that follows a won one: the next boss, or after the third the first again a depth
        /// deeper; everything found goes along and every mask is whole again.</summary>
        public ClimbSetup After()
        {
            if (!InRun || State != Phase.Won) return null;
            var kept = new ClimbKept { Acts = ActsDone + 1, Time = (Setup.Kept?.Time ?? 0) + ClimbTime,
                BestChain = Math.Max(Setup.Kept?.BestChain ?? 0, BestChain), BestRush = RunRush, Felled = (Setup.Kept?.Felled ?? 0) + Felled,
                Ink = (Setup.Kept?.Ink ?? 0) + PaidInk, Cards = (int[])cards.Clone(),
                StartTier = StartTier, StartDepth = StartDepth, Built = built, Big = BigSlot >= 0 };
            for (int k = 0; k < Kinds; k++) { kept.Levels[k] = Levels[k]; kept.Lines[k] = lineTaken[k]; }
            kept.FuseA = fuseA; kept.FuseB = fuseB;
            var on = (int[])worn.Clone();
            PutTogether(kept, on);
            kept.Passed = passed.ToArray();
            kept.Bigs = bigsBefore + bigsMade;
            bool lap = Tier >= 3;
            return new ClimbSetup
            {
                Tier = lap ? 1 : Tier + 1, Depth = lap ? Math.Min(ClimbGrowth.MaxDepth, Depth + 1) : Depth, Worn = on,
                Mastery = Setup.Mastery, Hero = Setup.Hero, Run = true, Kept = kept, Locked = Setup.Locked, Lead = Setup.Lead,
                Redeals = Setup.Redeals, Toll = Setup.Toll, Bell = Setup.Bell, Cheat = Cheated
            };
        }

        /// <summary>Monsters felled in this climb so far.</summary>
        public int Felled { get; private set; }

        void TakeKept()
        {
            var kept = Setup?.Kept;
            // A bot's or a test's run may begin with cards and no climbs behind it.
            if (kept == null) return;
            foreach (int k in worn)
            {
                Levels[k] = Math.Max(Levels[k], Math.Min(MaxLevel, Math.Max(1, kept.Levels[k])));
                lineTaken[k] = kept.Lines[k];
            }
            for (int i = 0; i < cards.Length && i < kept.Cards.Length; i++) cards[i] = kept.Cards[i];
            if (kept.Passed != null) passed.AddRange(kept.Passed);
            built = kept.Built;
            bigsBefore = kept.Bigs;
            if (kept.FuseA < 0 || !Wears(kept.FuseA) || Wears(kept.FuseB)) return;
            fuseA = kept.FuseA;
            fuseB = kept.FuseB;
            Levels[fuseB] = Levels[fuseA];
            lineTaken[fuseB] = kept.Lines[fuseB];
        }

        // How much tougher and harder the monsters are for what the run has found, by climbs won in it.
        // The fourth to sixth climb go through the first three stages again: from there it climbs on, so each is a little harder
        // than the last (2026-12-23, the bots' `far`; before, the fourth and fifth were a rest).
        // With climb 1 sturdier itself (EaseHp) and a click every 1.3 s (`bots.dll feel 10`): one that mashes the biggest piece wins
        // climb 1, 4 of 10 at climb 2 and 1 of 4 at climb 3; a careless hand all, 9 of 10 and 3 of 9; a careful one all, all and 9 of 10.
        internal static float[] RunHp = { 1, 2.4f, 4.2f, 5, 6, 7 }, RunHit = { 1, 1.5f, 1.9f, 2.6f, 2.9f, 3.2f };
        static float ByActs(float[] table, int acts) => acts < table.Length ? table[acts] : table[table.Length - 1] * (1 + .2f * (acts - table.Length + 1));
        float RunTough => ActsDone == 0 ? 1 : ByActs(RunHp, ActsDone);
        float RunHard => ActsDone == 0 ? 1 : ByActs(RunHit, ActsDone);
    }
}
