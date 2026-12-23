using System;

namespace Drakepg.Rules
{
    // Each climb's boss has one move of its own (2026-12-21), a question the row answers. Setup climbs only; the old fixed
    // climb's boss stays a bigger monster. Every move is announced for CueTime seconds before it happens (Effect.Cue), and
    // nothing in it is random: the same seed and the same clicks give the same fight.
    //  - Climb 1, the Thornheart: now and then it pulls back and charges along the lane. Only a triple in reach turns it
    //    (a single or a pair hits it as usual); turned, it is stunned and takes half again for a moment. An unanswered
    //    charge costs one swing.
    //  - Climb 2, the Stormcoil: at two thirds and one third of its health it calls a heavy down behind it (a mark where it
    //    lands first); while one stands, its swings wind up faster. Killing the heavy stuns it.
    //  - Climb 3, the Frostbinder: now and then it freezes a block of the row (beside a pair when there is one). A frozen
    //    block cannot be cast and nothing joins across it; a pair or a triple cast right beside it thaws it and stuns the
    //    sorcerer; else it thaws by itself.
    public sealed partial class MaskClimb
    {
        public enum BossMove { None, Charge, Call, Freeze }

        public const float CueTime = 1.5f;
        // The Thornheart: seconds as the leader before its first charge and between charges; how fast it backs off to its
        // mark; how long it stands open after a triple turns it, and what it takes then.
        public const float ChargeFirst = 4, ChargeEvery = 8, PullSpeed = 400, OpenTime = 3, OpenStun = 2.6f;
        // The Stormcoil: how much faster it winds up while a called heavy stands; how long it stands still when one falls.
        public const float HasteRate = 1.6f, CalledStun = 1.6f;
        // The Frostbinder: seconds before its first freeze and between freezes; how long a block stays frozen; the stun of
        // a thaw by a cast; at most MaxIce blocks frozen at once.
        public const float FreezeFirst = 3, FreezeEvery = 7, IceTime = 8, ThawStun = 1.2f;
        public const int MaxIce = 2;

        /// <summary>This climb's boss move (none in the old fixed climb).</summary>
        public BossMove Move => plans == null ? BossMove.None : (BossMove)Math.Max(1, Math.Min(3, Setup.Tier));
        /// <summary>Seconds left of the boss's announcement (0: none showing).</summary>
        public float Cue { get; private set; }
        /// <summary>The Stormcoil's heavy while it is being called (not in Pack yet; it lands at CallX when Cue ends).</summary>
        public Foe Calling { get; private set; }
        public float CallX { get; private set; }
        /// <summary>How often the move has started this climb (tests, drivers).</summary>
        public int MovesMade { get; private set; }
        float bossClock;

        /// <summary>The climb's boss while it stands.</summary>
        public Foe BossFoe
        {
            get
            {
                foreach (var e in Pack) if (e.Boss && e.Hp > 0) return e;
                return null;
            }
        }

        /// <summary>The group size that smashes the leader now: three for the Thornheart's charge, else two.</summary>
        public int SmashSize => Charger is Foe e && e.Rushing ? StopsAt(e) : 2;
        /// <summary>The joined blocks that throw this one's charge back, from its first sign on: what the row, the sign over it and
        /// the first hint all go by.</summary>
        public int StopsAt(Foe e) => e != null && e.Boss && Move == BossMove.Charge ? 3 : 2;
        /// <summary>The Thornheart's own charge (any other charger, boss or not, keeps the old charge rules).</summary>
        internal bool ThornCharge(Foe e) => e != null && e.Boss && e.Rushing && Move == BossMove.Charge;
        /// <summary>A called heavy stands.</summary>
        public bool HelperUp
        {
            get
            {
                foreach (var e in Pack) if (e.Called && e.Hp > 0) return true;
                return false;
            }
        }
        /// <summary>Blocks frozen in the row.</summary>
        public int Frozen
        {
            get
            {
                int n = 0;
                foreach (var t in row) if (t.Ice > 0 && !t.Kept) n++;
                return n;
            }
        }

        // --- The marks of its bar (2026-12-23; the first critic: "Bosses die before they do anything") ---
        // A boss's bar has a mark at two thirds and at one third. No blow takes it past the next one: there its plates shut
        // for a moment, nothing hurts it (a leaping shot goes on to the crowd), and it makes its big move.
        internal static float GuardTime = 1.7f;
        internal static bool BossMarks = true;
        public const int MostMarks = 2;
        bool Marked(Foe e) => BossMarks && Jumps && e.Boss;
        /// <summary>The health a boss cannot be struck below now (0: none).</summary>
        public int MarkOf(Foe e) => Marked(e) && e.Past < MostMarks ? e.Full * (MostMarks - e.Past) / (MostMarks + 1) : 0;
        void ShutBoss(Foe e)
        {
            e.Past++;
            e.Guard = GuardTime;
            e.Due = true;
            Events.Add((Effect.Shut, e, e.Past));
        }

        void StepBoss(float dt)
        {
            if (plans == null || Floor != Last) return;
            StepIce(dt);
            var b = BossFoe;
            if (b != null && b.Guard > 0) b.Guard = Math.Max(0, b.Guard - dt);
            if (b == null)
            {
                Cue = 0;
                Calling = null;
                // A curse's ice melts on its own clock.
                if (!Under(ClimbCurse.Frozen)) ThawAll();
                return;
            }
            if (Move == BossMove.Call) b.Haste = HelperUp ? HasteRate * BossRate : BossRate;
            if (Cue > 0 && (Cue = Math.Max(0, Cue - dt)) == 0) Land(b);
            // At a mark it moves at once, on its way in too.
            if (Cue > 0 || b.Enter > 0 && !b.Due || !b.Visible) return;
            switch (Move)
            {
                case BossMove.Charge:
                    // Its clock runs while it stands at the masks (in the stream, at any of the places). At a mark it charges
                    // from wherever it is.
                    if (b.Pulling || b.Rushing || b.Delay > 0 || !b.Due && b.X > Reach + .5f) return;
                    bossClock += dt;
                    if (!b.Due && (bossClock < (MovesMade == 0 ? ChargeFirst : ChargeEvery) || b.Winding > .3f * Windup) ||
                        b.Airborne || b.Aimed || b.Velocity > 0 || b.Height > 0 || b.Impact > 0 || b.Stun > 0 || b.Recover > 0) return;
                    bossClock = 0;
                    b.Due = false;
                    MovesMade++;
                    if (b.X < RushFrom) b.Pulling = true; else b.Rushing = true;
                    b.Winding = 0;
                    Cue = CueTime;
                    Events.Add((Effect.Cue, b, (int)BossMove.Charge));
                    return;
                case BossMove.Call:
                {
                    int due = b.Hp * 3 <= b.Full ? 2 : b.Hp * 3 <= b.Full * 2 ? 1 : 0;
                    if (MovesMade >= due) return;
                    b.Due = false;
                    MovesMade++;
                    Calling = Helper(b);
                    Cue = CueTime;
                    Events.Add((Effect.Cue, b, (int)BossMove.Call));
                    return;
                }
                case BossMove.Freeze:
                {
                    bossClock += dt;
                    if (!b.Due && bossClock < (MovesMade == 0 ? FreezeFirst : FreezeEvery) || Frozen >= MaxIce) return;
                    b.Due = false;
                    int at = PickIce();
                    if (at < 0) return;
                    bossClock = 0;
                    MovesMade++;
                    var t = row[at];
                    t.Marked = true;
                    row[at] = t;
                    Cue = CueTime;
                    Events.Add((Effect.Cue, b, (int)BossMove.Freeze));
                    return;
                }
            }
        }

        /// <summary>The announced move happens.</summary>
        void Land(Foe b)
        {
            if (Move == BossMove.Call && Calling != null)
            {
                var h = Calling;
                Calling = null;
                // Behind the serpent, so the serpent keeps the front and swings; a pair or a triple reaches both.
                int i = Pack.IndexOf(b) + 1;
                h.X = Math.Max(CallX, b.X + 152);
                h.Height = 240;
                h.Lift = 0;
                Pack.Insert(i, h);
                Events.Add((Effect.Summon, h, 0));
            }
            else if (Move == BossMove.Freeze)
            {
                int at = row.FindIndex(t => t.Marked);
                if (at < 0) at = PickIce();
                for (int i = 0; i < row.Count; i++)
                    if (row[i].Marked) { var m = row[i]; m.Marked = false; row[i] = m; }
                if (at < 0) return;
                var t = row[at];
                t.Ice = IceTime;
                row[at] = t;
                Events.Add((Effect.Freeze, b, at));
            }
        }

        /// <summary>The Stormcoil's heavy: the tier's last floor's first pool monster, twice a plain one's health.</summary>
        Foe Helper(Foe b)
        {
            int t = Setup.Tier - 1;
            float scale = Tougher * HpScale[t] * ClimbGrowth.DepthHealth(Depth);
            int hp = (int)((36 + Last * 21) * 2 * scale);
            CallX = Math.Min(Edge - 160, Math.Max(b.X, Front) + 175);
            // It walks up beside the serpent and swings too (the stream: whoever stands at the masks fights).
            return new Foe { Id = Total + 100 + MovesMade, Source = Pools[t][Last - 1][0], Called = true, X = CallX, Full = hp, Hp = hp,
                Speed = WalkSpeed(1.38f, false, 17), Mass = 1.38f, Side = b.Side, Haste = WindOf() };
        }

        /// <summary>The block the Frostbinder freezes: beside a pair (a triple's end, so a pair stays beside it), else the
        /// row's middle. -1 when there is nothing to freeze.</summary>
        int PickIce()
        {
            for (int i = 0; i < row.Count; i += Span(i))
            {
                int n = Span(i);
                if (n < 2) continue;
                if (n == 3) return i + 2;
                if (i + 2 < row.Count && row[i + 2].Ice <= 0 && !row[i + 2].Big) return i + 2;
                if (i > 0 && row[i - 1].Ice <= 0 && !row[i - 1].Big) return i - 1;
            }
            int mid = row.Count / 2;
            for (int d = 0; d < row.Count; d++)
                foreach (int k in new[] { mid - d, mid + d })
                    if (k >= 0 && k < row.Count && row[k].Ice <= 0 && !row[k].Big) return k;
            return -1;
        }

        void StepIce(float dt)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (row[i].Ice <= 0 || row[i].Kept) continue;
                var t = row[i];
                t.Ice = Math.Max(0, t.Ice - dt);
                row[i] = t;
                if (t.Ice == 0) Events.Add((Effect.Thaw, null, i));
            }
        }

        void ThawAll()
        {
            for (int i = 0; i < row.Count; i++)
            {
                // A piece the Frost leader keeps thaws on its own clock.
                if (row[i].Kept || row[i].Ice <= 0 && !row[i].Marked) continue;
                var t = row[i];
                if (t.Ice > 0) Events.Add((Effect.Thaw, null, i));
                t.Ice = 0;
                t.Marked = false;
                row[i] = t;
            }
        }

        /// <summary>A pair or a triple cast right beside a frozen block thaws it, and the sorcerer stands still a moment.</summary>
        void ThawedBeside()
        {
            var b = BossFoe;
            Events.Add((Effect.Thaw, b, -1));
            StunFoe(b, ThawStun);
        }

        // The ice itself (the preview breaks it too, on a copy of the row).
        bool MeltBeside(int start, int size)
        {
            if (size < 2) return false;
            bool thawed = false;
            for (int i = start - 1; i <= start + size; i += size + 1)
            {
                if (i < 0 || i >= row.Count || row[i].Ice <= 0 || row[i].Kept) continue;
                var t = row[i];
                t.Ice = 0;
                row[i] = t;
                thawed = true;
            }
            return thawed;
        }

        /// <summary>A boss or its heavy left the pack (Reap): the serpent's heavies fall with it; a heavy that falls stuns it.</summary>
        void BossDied(Foe e)
        {
            if (e.Boss)
            {
                Cue = 0;
                Calling = null;
                foreach (var o in Pack) if (o.Called) o.Hp = 0;
                if (plans != null) rout = Math.Max(Front, e.X);
            }
            else if (e.Called && !HelperUp)
            {
                var b = BossFoe;
                if (b == null) return;
                b.Haste = BossRate;
                StunFoe(b, CalledStun);
            }
        }

        /// <summary>Tests: lay the row as these mask ids (no gifts, nothing frozen).</summary>
        internal void LayRow(params int[] kinds)
        {
            row.Clear();
            foreach (int k in kinds) row.Add(new Tile(k));
        }

        /// <summary>Tests: freeze block `at` now.</summary>
        internal void FreezeNow(int at)
        {
            var t = row[at];
            t.Ice = IceTime;
            row[at] = t;
        }
    }
}
