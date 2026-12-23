using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Hits (2026-12-23, his "I still am missing that umpf that's in ball x pit like gameplay"). What a piece is worth is a
    // number of hits, and the block says it. Its shot meets the nearest monster and jumps on from one to the next, always
    // the nearest it has not struck yet; when it has been round them all it begins again, and a lone one is struck over and
    // over. So no hit is ever lost while somebody stands, and a small one costs one like any other. The jumps get quicker.
    // The whole way is chosen at the click and shown before it (CastPreview.Path); one that is gone by then is passed over.
    public sealed partial class MaskClimb
    {
        internal static bool Jumping = true;
        bool Jumps => plans != null && Jumping;
        /// <summary>Shots leap from one to the next, and a block says its hits.</summary>
        public bool Leaps => Jumps;
        // Hits by the mask's best size (one, two, three) and the piece's size (1 to 7).
        // 2026-12-23, his "I can't distinguish any reason behind blocks": with few blocks each mask's own size pays clearly. A
        // three of Ranger or Fire makes as many hits as seven or eight single ones; a Necromancer is spent alone, joined it
        // hardly gains. (It was 6, 14, 26 and 9, 12, 14.)
        internal static float[] OnesHits = { 10, 13, 15, 17, 20, 23, 26 }, PairHits = { 5, 18, 24, 32, 42, 50, 58 }, ThreeHits = { 4, 10, 30, 40, 52, 66, 80 };
        // Damage of one hit by mask id; hits a level adds, as a share.
        internal static float[] HitPower = { 15, 13, 16, 14, 15, 14, 12, 12, 16, 17 };
        internal static float LevelHits = .3f, ShotHits = .25f;
        internal static float JumpReach = 900, JumpFirst = .085f, JumpLast = .028f, JumpQuicker = .92f, JumpSpeed = 5200, JumpIdle = .5f;
        internal static int GiftHits = 2, HelperHits = 3;

        static float[] TableOf(int kind) => BestOf[kind] == 1 ? OnesHits : BestOf[kind] == 2 ? PairHits : ThreeHits;
        // Two masks in one count by the better of the two at each size.
        float HitsBy(int kind, int size) => IsFused(kind) ? Math.Max(TableOf(fuseA)[size - 1], TableOf(fuseB)[size - 1]) : TableOf(kind)[size - 1];
        /// <summary>The hits a piece makes, all its shots together.</summary>
        int HitsOf(int kind, int size, int gifts, int links, float boost, int count) =>
            Math.Max(1, (int)Math.Round((HitsBy(kind, size) * (1 + LevelHits * (Levels[kind] - 1) + ShotHits * (count - 1)) + (gifts != 0 ? GiftHits : 0)) * ChainTimes(links) * boost));

        /// <summary>A monster a jump can land on: anyone on the road in sight, in the dark too, in the air too; a boss only once it is in the light.</summary>
        static bool JumpsTo(Foe e) => e.Hp > 0 && !e.Aimed && e.Impact <= 0 && e.Delay <= 0 && e.Guard <= 0 && e.Visible;
        // Bosses the plan has brought to a mark: their plates are shut for the rest of it.
        readonly HashSet<int> shut = new HashSet<int>();

        // A bigger one takes up to so many hits in a row before the shot leaps on: the small ones around it are no shield.
        internal static int Stays = 3;
        internal static bool Crossing = true;

        /// <summary>Shots that found nobody left, with the hits they still had: they came back and filled the big block's gauge
        /// (2026-12-23, the second critic: "big shots lost at a floor's end"). The screen shows them and empties this.</summary>
        public readonly List<(Shot Shot, int Hits)> Back = new List<(Shot, int)>();
        /// <summary>Hits that came back in this climb, and those nothing came of (no gauge yet, or a big block waiting).</summary>
        public int HitsBack { get; private set; }
        public int HitsLost { get; private set; }
        void ComeBack(Shot s)
        {
            if (s.Left <= 0) return;
            if (HasBig && BigSlot < 0)
            {
                built += s.Left * BigAt / BigHitsNeeded;
                HitsBack += s.Left;
                Back.Add((s, s.Left));
            }
            else HitsLost += s.Left;
            s.Left = 0;
        }
        // The next one from lane x: the nearest on this road not struck in this round; nobody left: a new round.
        // `left`: the health the plan counts on (null: as they stand). `held`: hits `at` has had in a row. -1: nobody at all.
        int NextFrom(float x, Foe at, int road, HashSet<int> struck, int kind, int size, int[] left, int held)
        {
            if (at != null && (kind == Fang || !at.Small && held < Stays))
            {
                int same = Pack.IndexOf(at);
                if (same >= 0 && !Shut(same, size, left) && JumpsTo(at) && (left == null || left[same] > 0 && !shut.Contains(at.Id))) return same;
            }
            // Its own road first; nobody left on that one, it leaps across to another (2026-12-23: a third of the last climb's hits
            // were lost on an empty road while the next one was full).
            for (int round = 0; round < (Crossing ? 3 : 2); round++)
            {
                int best = -1;
                float near = JumpReach;
                bool cross = Crossing && round == 1;
                for (int j = 0; j < Pack.Count; j++)
                {
                    var e = Pack[j];
                    if (e == at || !JumpsTo(e) || left != null && (left[j] <= 0 || shut.Contains(e.Id)) || !cross && !OnRoad(road, e) || struck.Contains(e.Id)) continue;
                    float d = Math.Abs(e.X - x);
                    if (d < near) { near = d; best = j; }
                }
                if (best >= 0) return best;
                if (!Crossing || cross) NewRound(struck, size, left);
            }
            int again = at != null ? Pack.IndexOf(at) : -1;
            return again >= 0 && !Shut(again, size, left) && JumpsTo(at) && (left == null || left[again] > 0 && !shut.Contains(at.Id)) ? again : -1;
        }

        readonly HashSet<int> planned = new HashSet<int>();
        internal static int MostHits = 90;

        // The way of one shot from its first monster on, on the health the preview counts with (standing). `landed`: hits it
        // has made before (a shot that split off goes on from there).
        // `part`: the half that split off, or a helper's shot (`own` false: no card of the row works on it).
        void PlanWay(CastPreview into, int shot, int first, int hits, int kind, int size, int power, bool part, bool own = true)
        {
            var way = into.Way[shot];
            way.Clear();
            if (first < 0) return;
            if (!part || !own) planned.Clear();
            int at = first, landed = 0, fork = -1, rest = 0, held = 0;
            // From the ice on its hits chill (MaskClimb.Things.cs).
            bool cold = into.ChillSeconds > 0;
            float from = part ? Pack[first].X : HandX;
            for (int left = hits; way.Count < MostHits;)
            {
                var e = Pack[at];
                way.Add(e);
                cold |= own && Chilled(into.Road, from, e.X);
                from = e.X;
                Strikes(into, at, size, power, cold);
                planned.Add(e.Id);
                landed++;
                held++;
                if (!(own && standing[at] <= 0 && Feeds(kind))) left--;
                if (!part && left > 0 && Has(RowCard.Split) && landed == (int)Num(RowCard.Split)) { fork = at; rest = left; }
                if (left <= 0)
                {
                    if (own && Has(RowCard.Finish))
                        for (int j = 0; j < Pack.Count; j++)
                            if (j != at && standing[j] > 0 && JumpsTo(Pack[j]) && OnRoad(into.Road, Pack[j]) && Math.Abs(Pack[j].X - e.X) <= Num(RowCard.Finish)) Strikes(into, j, size, power, cold);
                    break;
                }
                int next = NextFrom(e.X, e, into.Road, planned, kind, size, standing, held);
                if (next != at) held = 0;
                if ((at = next) < 0) break;
            }
            if (fork < 0 || into.Ways >= CastPreview.MostWays) return;
            // The other half flies on from where they parted.
            int next2 = NextFrom(Pack[fork].X, Pack[fork], into.Road, planned, kind, size, standing, Stays);
            if (next2 < 0) return;
            int other = into.Ways++;
            into.Fork[shot] = other;
            PlanWay(into, other, next2, rest, kind, size, power, true);
        }

        // The shots still in the air have their hits to make: who falls to them is not this cast's to strike, nor shown for it.
        void CountShotsUp()
        {
            foreach (var s in Shots)
            {
                if (s.Way == null) continue;
                int left = s.Left;
                if (s.To != null) { CountUp(s.To, s); left--; }
                for (int i = s.Step; i < s.Way.Count && left > 0; i++, left--) CountUp(s.Way[i], s);
            }
        }

        void CountUp(Foe e, Shot s)
        {
            if (e.Slot >= Pack.Count || Pack[e.Slot] != e || standing[e.Slot] <= 0 || e.Guard > 0 || Shrugs(e, s.Size) && !cracked[e.Slot]) return;
            cracked[e.Slot] = true;
            standing[e.Slot] = Math.Max(MarkOf(e), standing[e.Slot] - HitOn(e, s.Power, Has(s.Effects, Frost)));
        }

        // Every shot of a cast: the first from the monster it was seen to meet, the others from the nearest still standing then.
        // `volleys` 2: the card Echo fires them all once more.
        void PlanWays(CastPreview into, int kind, int size, int power, int hits, int count, int volleys)
        {
            if (into.Count == 0) return;
            shut.Clear();
            int first = Pack.IndexOf(into.Hits[0]);
            // What Fly wrote down for the first one struck is counted again here.
            standing[first] = whole[first];
            cracked[first] = broke[first];
            var mark = into.Marks[0] & CastPreview.Mark.Lift;
            into.Marks[0] = mark | (into.ChillSeconds > 0 ? CastPreview.Mark.Chill : 0);
            // The shots' own ways come first, 0 to count - 1; the ones that split off after them.
            into.Own = into.Ways = Math.Min(count * volleys, CastPreview.MostWays);
            for (int i = 0; i < into.Own; i++)
            {
                if (i > 0)
                {
                    first = -1;
                    for (int j = 0; j < Pack.Count; j++)
                        if (standing[j] > 0 && JumpsTo(Pack[j]) && Pack[j].Visible && OnRoad(into.Road, Pack[j]) && Pack[j] != into.Passed && (first < 0 || Pack[j].X < Pack[first].X)) first = j;
                }
                PlanWay(into, i, first, ShareOf(hits, count, i % count), kind, size, power, false);
            }
        }

        // One more hit of the plan on Pack[j].
        void Strikes(CastPreview into, int j, int size, int power, bool cold)
        {
            var e = Pack[j];
            int i = Array.IndexOf(into.Hits, e, 0, into.Count);
            if (i < 0)
            {
                if (into.Count >= CastPreview.Cap) return;
                i = into.Count++;
                into.Hits[i] = e;
                into.Lane[i] = e.X;
                into.Marks[i] = cold ? CastPreview.Mark.Chill : CastPreview.Mark.None;
                into.Times[i] = 0;
            }
            into.Times[i]++;
            into.Total++;
            if (Shut(j, size, standing)) { into.Marks[i] |= CastPreview.Mark.Bounce; return; }
            if (e.Guard > 0 || shut.Contains(e.Id)) { into.Marks[i] |= CastPreview.Mark.Bounce; return; }
            standing[j] -= HitOn(e, power, cold);
            cracked[j] = true;
            int stop = MarkOf(e);
            if (stop > 0 && standing[j] <= stop) { standing[j] = stop; shut.Add(e.Id); }
            if (standing[j] <= 0) into.Marks[i] |= CastPreview.Mark.Kill;
        }

        /// <summary>Hits that went to somebody the hover did not show, for the one it did show was gone (the bots' `honest`).</summary>
        public int OffWay { get; private set; }
        internal CastPreview LastPlan;

        void SetWay(Shot s, int i)
        {
            s.Way = new List<Foe>(asked.Way[i]);
            if (asked.Fork[i] >= 0) s.Fork = new List<Foe>(asked.Way[asked.Fork[i]]);
        }

        // The shot has struck s.At: on to the next of its way, or to whoever is nearest when that one is gone.
        void JumpOn(Shot s)
        {
            s.To = null;
            while (s.Way != null && s.Step < s.Way.Count)
            {
                var e = s.Way[s.Step++];
                if (JumpsTo(e) && Pack.Contains(e)) { s.To = e; break; }
            }
            if (s.To == null)
            {
                int j = NextFrom(s.X, s.At, s.Road, s.Struck, s.Kind, s.Size, null, s.Held);
                if (j >= 0) { s.To = Pack[j]; if (s.Way != null) OffWay++; }
            }
            s.U = 0;
            s.Took = s.To == null ? 0 : Math.Max(Math.Max(JumpLast, JumpFirst * (float)Math.Pow(JumpQuicker, s.Landed)), Math.Abs(s.To.X - s.X) / JumpSpeed);
            if (s.To != null) s.Idle = 0;
        }

        void StepJump(Shot s, float dt)
        {
            if (s.To != null && !JumpsTo(s.To)) JumpOn(s);
            if (s.To == null)
            {
                JumpOn(s);
                // Nobody to jump to: it hangs a moment for the next one to come, then it comes back.
                if (s.To == null) { if ((s.Idle += dt) > JumpIdle) ComeBack(s); return; }
            }
            if ((s.U += dt / s.Took) < 1) return;
            var e = s.To;
            Through(s, s.X, e.X);
            s.X = e.X;
            Landed(s, e);
        }

        // The shot strikes this one: what the hit does, what it costs, and where it goes on to.
        void Landed(Shot s, Foe e)
        {
            Meet(s, e);
            s.Held = s.At == e ? s.Held + 1 : 1;
            s.At = e;
            s.Struck.Add(e.Id);
            s.Landed++;
            if (s.Caster == null) used[s.Kind]++;
            if (s.Landed == 1 && s.Way != null) s.Step = 1;
            bool own = InRun && !s.Answer && s.Caster == null;
            // Hungry: one it fells costs it nothing.
            if (!(own && e.Hp <= 0 && Feeds(s.Kind) && s.Landed < MostHits)) s.Left--;
            if (own && s.Left > 0 && !s.Part && Has(RowCard.Split) && s.Landed == (int)Num(RowCard.Split))
            {
                var other = new Shot { X = s.X, From = s.From, Kind = s.Kind, Effects = s.Effects, Power = s.Power, Left = s.Left, Size = s.Size,
                    Speed = s.Speed, Road = s.Road, Links = s.Links, At = e, Landed = s.Landed, Part = true, Way = s.Fork };
                foreach (int id in s.Struck) other.Struck.Add(id);
                Shots.Add(other);
                Events.Add((Effect.Split, e, s.Kind));
                JumpOn(other);
            }
            if (s.Left > 0) { JumpOn(s); return; }
            if (!own || !Has(RowCard.Finish)) return;
            Events.Add((Effect.LastWord, e, s.Kind));
            for (int j = 0; j < Pack.Count; j++)
            {
                var near = Pack[j];
                if (near == e || !JumpsTo(near) || !OnRoad(s.Road, near) || Math.Abs(near.X - e.X) > Num(RowCard.Finish)) continue;
                Meet(s, near);
            }
        }

        // One it fells costs the shot no hit: the card "Hungry", and Fang from level 3.
        bool Feeds(int kind) => Has(RowCard.Hungry) || kind == Fang && Levels[Fang] >= 3;

        /// <summary>The hits of shot `i` of `count`, together exactly what the block says.</summary>
        static int ShareOf(int hits, int count, int i) => Math.Max(1, hits / count + (i < hits % count ? 1 : 0));

        /// <summary>The hits the piece at `start` makes if it is cast now: the one number on it.</summary>
        public int HitsAt(int start)
        {
            if (!Jumps || start < 0 || start >= row.Count || row[start].Big) return 0;
            int size = Span(start), kind = row[start].Kind, gifts = 0;
            for (int i = start; i < start + size; i++) gifts |= row[i].Gift;
            int joined = gifts, more = 0;
            if (IsFused(kind)) gifts |= 1 << PartnerOf(kind);
            Shape(kind, size, gifts, LinksOf(start, size), Boost(start, size), out _, out _, out int hits, out _);
            hits += LeadReach(LitAt(start));
            // What a card fires on top is part of the click, so of its number (an echoing triple said 34 and made 64).
            if (Echoes(size)) hits *= 2;
            if (InRun && Has(RowCard.BothBarrels))
                for (int k = 0; k < Kinds; k++)
                    if (k != kind && Has(joined, k)) { Shape(k, (int)Num(RowCard.BothBarrels), 0, 0, 1, out _, out _, out int extra, out _); more += extra; }
            return hits + more + TeamHits(kind, size);
        }

        /// <summary>The piece (its first block) whose click makes the most hits now, the one gold thing in the row; -1 while that
        /// is a plain single like another beside it. Until 2026-12-23 gold said "its mask's best size": two critics took it for
        /// "the best click" and were wrong (a gold 36 beside a plain 47).</summary>
        public int BestPiece
        {
            get
            {
                int at = -1, most = 0;
                bool even = false;
                for (int i = 0; i < row.Count; i += Span(i))
                {
                    if (row[i].Big || row[i].Ice > 0 || Broken(row[i].Kind)) continue;
                    int hits = HitsAt(i);
                    if (hits == most) even = true;
                    if (hits <= most) continue;
                    most = hits;
                    at = i;
                    even = false;
                }
                return at >= 0 && (Span(at) > 1 || !even) ? at : -1;
            }
        }

        // What the helpers of a piece of its best size strike on top: they are part of the click, so of its number.
        int TeamHits(int kind, int size)
        {
            if (!CallsTeam(kind, size)) return 0;
            int hits = 0;
            foreach (int k in worn) if (Answers(k, kind) && Leapers(k)) hits += HelpHits(k);
            return hits;
        }
        /// <summary>A helper whose answer is a leaping shot (Stone mends, Shell wards, Storm throws its bolt).</summary>
        static bool Leapers(int kind) => kind != Stone && kind != Shell && kind != Storm;
        int HelpHits(int kind) => HelperHits + Levels[kind] - 1;

        /// <summary>A mask's hits at its best size, on its own, at that level (the bots; the cards said "26 to 34" until two
        /// critics let that number choose for them).</summary>
        public int HitsAtBest(int kind, int level)
        {
            int was = Levels[kind];
            Levels[kind] = level;
            Shape(kind, BestFor(kind), 0, 0, 1, out _, out _, out int hits, out _);
            Levels[kind] = was;
            return hits + TeamHits(kind, BestFor(kind));
        }

        /// <summary>A lone block's hits of that mask at its level now, as the row says them without a chain.</summary>
        public int HitsAlone(int kind)
        {
            Shape(kind, 1, 0, 0, 1, out _, out _, out int hits, out _);
            return hits + TeamHits(kind, 1);
        }

        // --- The rush: hits that come one after another ---
        internal static float RushGap = 1;
        float rushLeft;
        /// <summary>Hits in a row with no pause longer than RushGap, and the most of this climb.</summary>
        public int Rush { get; private set; }
        public int BestRush { get; private set; }
        /// <summary>Hits of all shots in this climb.</summary>
        public int HitsMade { get; private set; }
        void StepRush(float dt) { if (rushLeft > 0 && (rushLeft -= dt) <= 0) Rush = 0; }
        void CountHit()
        {
            HitsMade++;
            Rush++;
            BestRush = Math.Max(BestRush, Rush);
            rushLeft = RushGap;
            if (HasBig && BigSlot < 0) built += BigAt / BigHitsNeeded;
        }

        // One hit of a shot on a monster, with all it carries.
        void Meet(Shot s, Foe e)
        {
            e.By = s;
            CountHit();
            var what = s.Landed > 0 ? Effect.Jump : Effect.Hit;
            bool bounce = Shrugs(e, s.Size) || e.Guard > 0;
            if (bounce) Events.Add((Effect.Bounce, e, s.Kind + (s.Caster != null ? 16 : 0)));
            else
            {
                if (e.Armored) Crack(e);
                Apply(e, s.Effects, s.Size);
                int power = e.Chill > 0 && Levels[Frost] >= 2 ? (int)(s.Power * BrittleHit) : s.Power;
                if (s.Kind == Fang) FangHit(e, power, what);
                else Hit(e, power, what);
                Coat(e);
            }
            // Only one in the light: a shove holds its body at the light's edge, which pulled one out of the dark crowd forward.
            if (s.Shove > 0 && e.Hp > 0 && e.Velocity == 0 && e.Height == 0 && !e.Rushing && !e.Small && e.Visible)
            {
                Shove(e, s.Shove, s.Effects, bounce);
                s.Shove = 0;
            }
            if (s.Launcher && e.Hp > 0 && e.CanLift && e == Leader)
            {
                s.Launcher = false;
                e.Airborne = true;
                e.LaunchSpeed = LaunchOf[s.Kind] / (float)Math.Sqrt(e.Mass);
                e.Lift = e.LaunchSpeed;
                e.LiftRest = 3.8f;
                Events.Add((Effect.Launch, e, 0));
            }
        }
    }
}
