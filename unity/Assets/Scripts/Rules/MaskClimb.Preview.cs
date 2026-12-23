using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// What a cast would do if it were clicked now (MaskClimb.Preview), filled into one object the screen keeps, so the
    /// query allocates nothing. Hits are in the order the shot meets them.
    /// </summary>
    public sealed class CastPreview
    {
        public const int Cap = 96;
        [Flags] public enum Mark { None = 0, Chill = 1, Bounce = 2, Lift = 4, Smash = 8, Kill = 16 }
        public bool Valid;
        /// <summary>The big block: Hits is everyone it strikes; Hurts is false when only Stone and Shell stand.</summary>
        public bool Big, Hurts;
        public int Start, Size, Kind, Effects, Reach;
        /// <summary>A single that lifts the nearest monster it strikes (a Ram single shoves instead).</summary>
        public bool Launcher;
        /// <summary>A group's aimed smash: this monster, no flight along the lane.</summary>
        public MaskClimb.Foe Smash;
        /// <summary>The road the cast goes down (0 right, 1 left, -1 both).</summary>
        public int Road;
        /// <summary>The leader the shot passes under (it is in the air, or a single already on its way lifts it).</summary>
        public MaskClimb.Foe Passed;
        /// <summary>Frost from L3: the group stops this monster's swing for StunSeconds.</summary>
        public MaskClimb.Foe Stunned;
        public float StunSeconds;
        /// <summary>The chill a Frost hit gives (seconds), 0 for a cast without Frost.</summary>
        public float ChillSeconds;
        public int Count;
        public readonly MaskClimb.Foe[] Hits = new MaskClimb.Foe[Cap];
        public readonly Mark[] Marks = new Mark[Cap];
        /// <summary>Where along the lane (rules X) the shot meets each one.</summary>
        public readonly float[] Lane = new float[Cap];
        /// <summary>The shot has reach left after its last hit and flies on out (with no hit at all: it hits nobody).</summary>
        public bool FliesOn;
        /// <summary>The monsters the cast's own bolts strike at the click (Storm, or its gift), and whether that fells them.</summary>
        public int Bolts;
        public readonly MaskClimb.Foe[] Bolt = new MaskClimb.Foe[Cap];
        public readonly bool[] BoltKills = new bool[Cap];
        /// <summary>A gold piece's helpers, in turn: the mask, the monster it strikes (null: none in sight, or it helps a
        /// mask) and the mask it mends or wards (-1: none).</summary>
        public int Helpers;
        public readonly int[] HelperKind = new int[2], HelperMask = new int[2];
        /// <summary>The masks whose things the cast leaves on the road (-1: none; the second only of two fused ones).</summary>
        public int Leaves = -1, LeavesToo = -1;
        /// <summary>Nobody is in the light: its shots wait at the light's end for the first one (MaskClimb.HangAt).</summary>
        public bool Hangs;
        /// <summary>What the cast does for his own masks: the one it mends (-1: none) and by how much, and those it shields (a
        /// bit each).</summary>
        public int Mends = -1, MendBy, Shields;
        /// <summary>The way of a helper's leaping shot in Way (-1: it has none).</summary>
        public readonly int[] HelperWay = { -1, -1 };
        public readonly MaskClimb.Foe[] Helper = new MaskClimb.Foe[2];
        /// <summary>Jumps (MaskClimb.Jumps.cs): the way of each shot, monster by monster; how often each of Hits is struck; all
        /// hits together.</summary>
        public const int MostWays = 14;
        public int Ways, Total;
        /// <summary>How many of the ways are the cast's own shots (the ones that split off and the helpers' come after them).</summary>
        public int Own;
        public readonly System.Collections.Generic.List<MaskClimb.Foe>[] Way = MakeWays();
        public readonly int[] Times = new int[Cap];
        /// <summary>The way of the shot that splits off from way i (-1: it does not split).</summary>
        public readonly int[] Fork = new int[MostWays];
        static System.Collections.Generic.List<MaskClimb.Foe>[] MakeWays()
        {
            var ways = new System.Collections.Generic.List<MaskClimb.Foe>[MostWays];
            for (int i = 0; i < MostWays; i++) ways[i] = new System.Collections.Generic.List<MaskClimb.Foe>();
            return ways;
        }

        internal void Clear()
        {
            Valid = Launcher = FliesOn = Big = Hurts = Hangs = false;
            Leaves = LeavesToo = -1;
            Smash = Passed = Stunned = null;
            Count = 0;
            StunSeconds = ChillSeconds = 0;
            Array.Clear(Hits, 0, Cap);
            Helpers = Bolts = MendBy = Shields = 0;
            Mends = -1;
            Array.Clear(Bolt, 0, Cap);
            Helper[0] = Helper[1] = null;
            HelperWay[0] = HelperWay[1] = -1;
            Ways = Own = Total = 0;
            foreach (var way in Way) way.Clear();
            for (int i = 0; i < MostWays; i++) Fork[i] = -1;
            Array.Clear(Times, 0, Cap);
        }
    }

    // The cast preview (2026-12-21, his note: "skills should be predictable and I should be able to use them to my
    // advantage"). Before a click the row asks what that group would do now. The choices made at the click (the group's
    // effects, reach and power, who is passed under, who is smashed, who is stunned) go through the same helpers Play
    // uses; the shot's flight is played forward tick by tick with the same wait, speed and strike test as Step, against
    // each monster's own walk, fall or charge. Exact as long as nothing else happens before the shot arrives (another
    // cast, a swing thrown back, a death).
    public sealed partial class MaskClimb
    {
        /// <summary>A group's effects (its mask and the gifts on its blocks), its first shot's power, its reach and how many
        /// shots it throws.</summary>
        void Shape(int kind, int size, int gifts, int links, float boost, out int effects, out int power, out int pierce, out int count)
        {
            effects = gifts | (1 << kind);
            bool arrows = Has(effects, Bow);
            if (Jumps)
            {
                // One hit's damage never changes with the piece: a stronger piece makes more hits.
                count = arrows && Levels[Bow] >= 4 ? 5 : arrows && Levels[Bow] >= 3 ? 3 : arrows && Levels[Bow] >= 2 ? 2 : 1;
                if (kind == Bow && size >= 3 && Sig(Bow)) count++;
                if (Has(effects, Fang)) count += (Levels[Fang] >= 4 ? 1 : 0) + (Sig(Fang) ? 1 : 0);
                power = (int)Math.Round(HitPower[kind]);
                pierce = HitsOf(kind, size, gifts, links, boost, count);
                return;
            }
            power = GroupPower(kind, size);
            if (gifts != 0) power += 25;
            if (links > 0 || boost != 1) power = (int)Math.Round(power * ChainTimes(links) * boost);
            pierce = GroupReach(kind, size) + Math.Min(ChainReach, links);
            if (arrows) pierce += Levels[Bow] == 4 ? 6 : 1;
            count = arrows && Levels[Bow] >= 3 ? 3 : arrows && Levels[Bow] >= 2 ? 2 : 1;
            // Ranger's own line: a Ranger triple fires one more arrow.
            if (kind == Bow && size >= 3 && Sig(Bow)) count++;
        }

        /// <summary>The leader an unaimed shot passes under: in the air, or about to be lifted by a single on its way.</summary>
        Foe SkipFor(Foe lead) => lead != null && (lead.Airborne || Lifting) ? lead : null;

        /// <summary>The monster a group smashes: a charger in reach of its gate first, else the leader at its crest.</summary>
        Foe MarkFor(int size, Foe lead)
        {
            if (size < 2) return null;
            var rush = Charger;
            return rush != null && rush.InReach && size >= SmashSize ? rush : AtCrest(lead);
        }

        // Where shots leap no single throws anybody up: a lift, its crest and its smash were a second game inside the first
        // (2026-12-23, the second critic: "SMASH ... I still don't know what to do about them").
        bool Launches(int kind) => !Jumps && (kind != Ram || plans == null);

        /// <summary>Frost from L3 (the old climb: a triple; a setup climb: a pair or a triple) stops the leader's swing.</summary>
        bool FrostStuns(int kind, int size, Foe lead) =>
            kind == Frost && (plans == null ? size == 3 : size >= 2) && Levels[Frost] >= 3 && lead?.Visible == true;

        static bool Stunnable(Foe e) => e != null && e.Hp > 0 && !e.Rushing && !e.Airborne && !e.Aimed && e.Impact <= 0;

        /// <summary>An unaimed shot can strike this monster (standing at lane x, in the air or not).</summary>
        static bool Strikable(Foe e, Foe skip, float x, bool airborne) =>
            e != skip && e.Hp > 0 && !airborne && !e.Aimed && e.Impact <= 0 && x < Lit;

        // One monster as the flight sees it: where it will be, tick by tick.
        struct Ghost
        {
            public float X, Chill, Stun, Recover, Delay, Height, Lift, Winding, Velocity, LiftRest, Stop;
            public bool Air, Rushing, Pulling, Struck;
            // Out of the flight: the shot can no longer meet it, so it is not moved any more (a setup climb only).
            public bool Done;
        }
        Ghost[] ghosts = new Ghost[64];
        // What each monster of the pack has left as the preview counts on, and whether its armour is gone by then.
        int[] standing = new int[64];
        bool[] cracked = new bool[64];
        // The same before the flight is played forward (the bolts and the shots in the air counted).
        int[] whole = new int[64];
        bool[] broke = new bool[64];
        readonly bool[] placeTaken = new bool[MostRoads * Places];
        readonly int[] waitingOn = new int[MostRoads];

        /// <summary>
        /// What playing the block at `index` would do now, written into `into` (nothing allocated). False (and into.Valid
        /// false) when a click there would not play: no climb to play, no block, a frozen block.
        /// </summary>
        public bool Preview(int index, CastPreview into)
        {
            into.Clear();
            if (!CanPlay || index < 0 || index >= row.Count) return false;
            int start = StartOf(index), size = Span(start);
            if (row[start].Ice > 0) return false;
            if (row[start].Big) { ShowBig(into, start); return true; }
            // The row as the click will leave it for the cast (Fang pulls its piece together, ice beside it breaks), then
            // back as it stands.
            asIs.Clear();
            asIs.AddRange(row);
            if (Lead == Fang) { start = Gather(index); size = reached.Count; }
            MeltBeside(start, size);
            ThawKept(start, size, false);
            PreviewNow(start, size, into);
            row.Clear();
            row.AddRange(asIs);
            return true;
        }
        readonly System.Collections.Generic.List<Tile> asIs = new System.Collections.Generic.List<Tile>();

        // The piece of `size` blocks from slot `start`, in the row as it stands.
        void PreviewNow(int start, int size, CastPreview into)
        {
            into.Clear();
            int kind = KindOf(start, size), gifts = 0;
            for (int i = start; i < start + size; i++) gifts |= row[i].Gift;
            if (IsFused(kind)) gifts |= 1 << PartnerOf(kind);
            Shape(kind, size, gifts, LinksOf(start, size), Boost(start, size), out int effects, out int power, out int pierce, out int count);
            pierce += LeadReach(LitAt(start));
            if (Leaves(kind, size)) into.Leaves = kind;
            if (IsFused(kind) && Leaves(PartnerOf(kind), size)) { if (into.Leaves < 0) into.Leaves = PartnerOf(kind); else into.LeavesToo = PartnerOf(kind); }
            size = Math.Min(3, size);
            into.Valid = true;
            into.Start = start;
            into.Size = size;
            into.Kind = kind;
            into.Effects = effects;
            into.Reach = pierce;
            into.ChillSeconds = Has(effects, Frost) ? ChillTime : 0;
            ShowCare(into, kind, size);
            if (IsFused(kind)) ShowCare(into, PartnerOf(kind), size);
            var lead = Leader;
            var skip = SkipFor(lead);
            into.Road = RoadNow(skip);
            if (FrostStuns(kind, size, lead) && Stunnable(lead)) { into.Stunned = lead; into.StunSeconds = FrostStun; }
            var mark = MarkFor(size, lead);
            if (standing.Length < Pack.Count) { standing = new int[Pack.Count * 2]; cracked = new bool[Pack.Count * 2]; }
            for (int j = 0; j < Pack.Count; j++) { standing[j] = Pack[j].Hp; cracked[j] = false; Pack[j].Slot = j; }
            if (Jumps) CountShotsUp();
            if (Has(effects, Storm)) ShowBolts(into, BoltCalls(size), mark);
            if (mark != null)
            {
                into.Smash = mark;
                into.Hits[0] = mark;
                into.Lane[0] = mark.X;
                // A smash breaks the armour as it lands, so what it carries sticks.
                into.Marks[0] = CastPreview.Mark.Smash | (into.ChillSeconds > 0 ? CastPreview.Mark.Chill : 0);
                into.Count = 1;
                PlanHelpers(into, power, count);
                return;
            }
            into.Launcher = size == 1 && Launches(kind);
            into.Passed = skip;
            if (whole.Length < standing.Length) { whole = new int[standing.Length]; broke = new bool[standing.Length]; }
            Array.Copy(standing, whole, Pack.Count);
            Array.Copy(cracked, broke, Pack.Count);
            Fly(into, kind, size, power, Jumps ? 1 : pierce, skip, lead);
            into.Hangs = Jumps && into.Count == 0;
            if (Jumps) PlanWays(into, kind, size, power, pierce, count, Echoes(size) ? 2 : 1);
            PlanHelpers(into, power, count);
        }

        // The bolts of this cast as Bolts strikes them, on the health the preview counts with.
        void ShowBolts(CastPreview into, int calls, Foe mark)
        {
            int road = into.Road, front = BoltEnd(road, false), damage = BoltDamage;
            for (int j = BoltEnd(road, true); j >= 0 && calls > 0; j--)
            {
                if (!Open(Pack[j]) || !OnRoad(road, Pack[j]) || Pack[j] == mark || standing[j] <= 0 || Pack[j].Small && !Pack[front].Small) continue;
                calls--;
                ShowBolt(into, j, damage);
                for (int k = j - 1; k >= front && k >= 0; k--)
                    if (Open(Pack[k]) && OnRoad(road, Pack[k]) && Pack[k] != mark && standing[k] > 0 && (k == front || Levels[Storm] >= 2)) ShowBolt(into, k, k == front ? damage : damage / 2);
            }
        }

        void ShowBolt(CastPreview into, int j, int damage)
        {
            // A shield takes a bolt.
            if (Pack[j].Needs > 2 && Shut(j, 0, standing)) return;
            standing[j] -= Opened(Pack[j], damage);
            cracked[j] = true;
            int at = Array.IndexOf(into.Bolt, Pack[j], 0, into.Bolts);
            if (at < 0) { if (into.Bolts >= CastPreview.Cap) return; into.Bolt[at = into.Bolts++] = Pack[j]; }
            into.BoltKills[at] = standing[j] <= 0;
        }

        // A Fang pair bites more than once (Bite): what all its bites do to the one it strikes.
        int StruckFor(int kind, int size, int power) => kind == Fang && size >= 2 && plans != null ?
            power + power / 3 * ((Levels[Fang] >= 3 ? 1 : 0) + (Sig(Fang) ? 1 : 0)) : power;

        void Fly(CastPreview into, int kind, int size, int power, int pierce, Foe skip, Foe lead)
        {
            int n = Pack.Count;
            if (ghosts.Length < n) ghosts = new Ghost[Math.Max(n, ghosts.Length * 2)];
            Array.Clear(waitingOn, 0, waitingOn.Length);
            // The places taken now; a walker with none takes the nearest free one on the next tick (Seat).
            for (int s = 0; s < MostRoads * Places; s++) placeTaken[s] = seats[s / Places, s % Places] != null || s % Places >= OpenPlaces;
            for (int j = 0; j < n; j++)
            {
                var e = Pack[j];
                ref var g = ref ghosts[j];
                g.X = e.X; g.Chill = e.Chill; g.Stun = e.Stun; g.Recover = e.Recover; g.Delay = e.Delay;
                g.Height = e.Height; g.Lift = e.Lift; g.Winding = e.Winding; g.Velocity = e.Velocity; g.LiftRest = e.LiftRest;
                g.Air = e.Airborne; g.Rushing = e.Rushing; g.Pulling = e.Pulling; g.Struck = false;
                // Never struck by this shot (dead, aimed at, flying from a smash, the one passed under), or a walker that
                // cannot come in sight before the shot is past the edge, or one on the other road.
                g.Done = standing[j] <= 0 || !OnRoad(into.Road, e) || plans != null && (e.Hp <= 0 || e.Aimed || e.Impact > 0 || e == skip ||
                    (!e.Rushing && !e.Pulling && !e.Airborne && e.Velocity <= 0 && e.Height <= 0 &&
                     e.X - e.Speed * (Jumps ? PourPace : 1) * ((Lit + 80 - HandX) / ShotSpeed[kind] + .1f) > Lit));
                // Frost's stun lands at the click, before the shot sets off.
                if (e == into.Stunned) g.Stun = Math.Max(g.Stun, into.StunSeconds);
                // Where a walker stops: its place, or its spot in the waiting line (counted in pack order, as WalkStream).
                g.Stop = plans == null || e.Small ? Front : e.Place >= 0 ? Front + e.Place * PlaceGap : WaitLine;
                if (plans == null || e.Small || e.Place >= 0 || e.Hp <= 0 || e.Delay > 0 || e.Rushing || e.Pulling || e.Airborne || e.Velocity > 0)
                    continue;
                int group = Group(e), free = -1;
                for (int p = 0; p < Places && free < 0; p++) if (!placeTaken[group * Places + p]) free = p;
                if (free >= 0) { placeTaken[group * Places + free] = true; g.Stop = Front + free * PlaceGap; }
                else if (e.Height <= 0) g.Stop = WaitLine + WaitGap * waitingOn[group]++;
            }
            float dt = TickDuration, wait = 0 + .085f, x = HandX, speed = ShotSpeed[kind];
            int left = pierce, nicks = 0;
            for (int tick = 0; tick < 2400; tick++)
            {
                if ((wait -= dt) <= 0)
                {
                    float prev = x;
                    x += speed * dt;
                    for (int j = 0; j < n && left > 0; j++)
                    {
                        var e = Pack[j];
                        ref var g = ref ghosts[j];
                        if (g.Done || g.Struck) continue;
                        // Passed by the shot, and only ever coming nearer the masks: out of the flight.
                        if (plans != null && g.X < prev - 12 && !g.Air && !g.Pulling && g.Velocity <= 0 && g.Height <= 0) { g.Done = true; continue; }
                        if (!Strikable(e, skip, g.X, g.Air) || g.X > x || g.X < prev - 12) continue;
                        g.Struck = true;
                        Record(into, e, j, ref g, size, power, lead);
                        GoesOn(e, ref left, ref nicks);
                    }
                    if (left <= 0 || x > Lit + 80) break;
                }
                // Nobody left that the shot could still meet: it flies on out.
                if (plans != null)
                {
                    bool open = false;
                    for (int j = 0; j < n && !open; j++) open = !ghosts[j].Done && !ghosts[j].Struck;
                    if (!open) break;
                }
                StepGhosts(n, dt);
            }
            into.FliesOn = left > 0;
        }

        void Record(CastPreview into, Foe e, int j, ref Ghost g, int size, int power, Foe lead)
        {
            if (into.Count >= CastPreview.Cap) return;
            var mark = CastPreview.Mark.None;
            bool bounce = Shrugs(e, size) && !cracked[j];
            if (bounce) mark |= CastPreview.Mark.Bounce;
            else
            {
                if (into.ChillSeconds > 0) mark |= CastPreview.Mark.Chill;
                standing[j] -= Opened(e, StruckFor(into.Kind, size, power));
                cracked[j] = true;
                if (standing[j] <= 0) mark |= CastPreview.Mark.Kill;
            }
            // A single lifts the nearest monster it strikes, if that one can be lifted then and lives through the hit.
            if (into.Launcher && e == lead && !e.Small && (mark & CastPreview.Mark.Kill) == 0 && g.X < Lit && !g.Rushing && !g.Pulling &&
                g.LiftRest <= 0 && !g.Air && g.Velocity <= 0 && g.Height <= 0)
                mark |= CastPreview.Mark.Lift;
            into.Hits[into.Count] = e;
            into.Marks[into.Count] = mark;
            into.Lane[into.Count] = g.X;
            into.Count++;
        }

        // Each monster's own motion for one tick, as Walk and WalkStream move it, without the stream's bookkeeping (places,
        // swings): a walker eases to its stop, a charger winds up along its run, a body in the air falls, one thrown flies.
        void StepGhosts(int n, float dt)
        {
            float limit = Front;
            float hurry = plans != null ? Hurry() : 1, big = plans != null ? HurryBig() : 1;
            bool holds = false;
            if (Steady && Eased)
            {
                int lit = 0;
                for (int j = 0; j < n; j++) if (Pack[j].Small && Pack[j].Hp > 0 && !ghosts[j].Done && ghosts[j].Delay <= 0 && ghosts[j].X < Lit) lit++;
                holds = Holds(lit);
            }
            for (int j = 0; j < n; j++)
            {
                var e = Pack[j];
                ref var g = ref ghosts[j];
                if (e.Hp <= 0 || g.Done) continue;
                g.Recover = Math.Max(0, g.Recover - dt);
                g.LiftRest = Math.Max(0, g.LiftRest - dt);
                bool stunned = g.Stun > 0;
                if (stunned) g.Stun = Math.Max(0, g.Stun - dt);
                bool chilled = g.Chill > 0;
                if (chilled) g.Chill = Math.Max(0, g.Chill - dt);
                float pace = (g.Chill > 0 ? WalkChill : 1) * (e.Thorns > 0 && Levels[Thorn] >= 2 ? .75f : 1) * Stride(g.X) * Drag(e, g.X);
                if (plans != null && g.Delay > 0) { g.Delay = Math.Max(0, g.Delay - dt * (e.Small ? hurry : big)); continue; }
                if (g.Pulling && g.Velocity == 0 && g.Height == 0 && !g.Air)
                {
                    if (!stunned) g.X = Math.Min(RushFrom, g.X + dt * PullSpeed * (chilled ? WalkChill : 1));
                    if (g.X >= RushFrom) { g.Pulling = false; g.Rushing = true; g.Winding = 0; }
                }
                else if (plans != null && g.Rushing && g.Winding <= 0 && g.X > RushFrom + .5f)
                {
                    if (g.Recover <= 0 && !stunned) g.X = Math.Max(RushFrom, g.X - dt * e.Speed * pace * Ease(g.X - RushFrom));
                }
                else if (g.Rushing)
                {
                    if (!e.Aimed) g.Winding = Math.Min(Windup, chilled ? g.Winding + dt * ChillRate * Windup / e.RushDuration :
                        g.Winding + dt * Windup / e.RushDuration);
                    g.X = RushX(Math.Max(0, 1 - (1 - g.Winding / Windup) * e.RushDuration / RushTravel));
                    // The charge lands at the masks: it stands there.
                    if (g.Winding >= Windup && !e.Aimed && g.Recover <= 0 && !g.Air && g.Height <= 0) { g.Rushing = false; g.Winding = 0; }
                }
                else if (g.Air)
                {
                    g.Height += g.Lift * dt - Gravity * dt * dt * .5f;
                    g.Lift -= Gravity * dt;
                    if (g.Height <= 0) { g.Height = g.Lift = 0; g.Air = false; }
                }
                else if (g.Velocity > 0 || g.Height > 0)
                {
                    g.X += g.Velocity * dt;
                    if (g.X >= Lit - 15) { g.X = Lit - 15; g.Velocity = 0; }
                    g.Velocity = Math.Max(0, g.Velocity - (e.Impact > 0 ? 520 : 1450) * dt);
                    g.Lift -= 1450 * dt;
                    g.Height = Math.Max(0, g.Height + g.Lift * dt);
                }
                else if (e.Small)
                {
                    // It leaps at the masks and is gone.
                    if (g.Recover <= 0 && !stunned)
                    {
                        float to = g.X - dt * e.Speed * pace;
                        g.X = holds && g.X > Edge ? Math.Max(to, Math.Min(g.X, HoldAt(e))) : to;
                    }
                    if (g.X <= Front) g.Done = true;
                }
                else if (plans != null)
                {
                    if (g.Recover <= 0 && !stunned && g.X > g.Stop) g.X = Math.Max(g.Stop, g.X - dt * e.Speed * pace * Ease(g.X - g.Stop));
                }
                else if (g.Recover <= 0 && !stunned)
                    g.X -= chilled || e.Thorns > 0 ? dt * e.Speed * pace : dt * e.Speed;
                // The old climb's queue: each keeps its distance behind the one ahead.
                g.X = Math.Max(plans != null ? Front : limit, g.X);
                if (plans == null) limit = g.X + (e.Boss ? 152 : 118) - (g.Velocity > 0 || e.Impact > 0 || (!g.Air && g.Height > 0) ? 92 : 0);
            }
        }
    }
}
