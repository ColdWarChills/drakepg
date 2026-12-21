using System;

namespace Drakepg.Rules
{
    // Each climb's boss has one move of its own (2026-12-21), a question the row answers. Setup climbs only; the old fixed
    // climb's boss stays a bigger monster. Every move is announced for CueTime seconds before it happens (Effect.Cue), and
    // nothing in it is random: the same seed and the same clicks give the same fight.
    //  - Climb 1, the Thornheart: now and then it pulls back and charges along the lane. Only a triple in reach turns it
    //    (a single or a pair hits it as usual); turned, it is stunned and takes half again for a moment. Defend halves the
    //    charge; an unanswered one costs one swing.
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
        public int SmashSize => Charger is Foe e && e.Boss && e.Rushing && Move == BossMove.Charge ? 3 : 2;
        /// <summary>Defend is no use now: the next blow is a charge, which breaks through a raised guard (the Thornheart's
        /// only softened).</summary>
        public bool Unblockable => Striker is Foe s && s.Rushing && !ThornCharge(s);
        /// <summary>Defend is shown switched off and a press does nothing (2026-12-21): the next blow is a charge it cannot
        /// stop, and in the stream no other monster's plain swing lands while a guard raised now would stand (the swings keep
        /// SwingGap clear of a charge; a lifted one falling onto its swing counts).</summary>
        public bool DefendOff
        {
            get
            {
                if (!Unblockable) return false;
                if (plans == null) return true;
                foreach (var e in Pack)
                    if (e.Hp > 0 && !e.Rushing && !e.Aimed && (e.LandingStrike || (Fighting(e) && LandsIn(e) < GuardTime))) return false;
                return true;
            }
        }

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
                foreach (var t in row) if (t.Ice > 0) n++;
                return n;
            }
        }

        void StepBoss(float dt)
        {
            if (plans == null || Floor != Last) return;
            StepIce(dt);
            var b = BossFoe;
            if (b == null)
            {
                Cue = 0;
                Calling = null;
                ThawAll();
                return;
            }
            if (Move == BossMove.Call) b.Haste = HelperUp ? HasteRate : 1;
            if (Cue > 0 && (Cue = Math.Max(0, Cue - dt)) == 0) Land(b);
            if (Cue > 0 || b.Enter > 0 || !b.Visible) return;
            switch (Move)
            {
                case BossMove.Charge:
                    // Its clock runs while it stands at the masks (in the stream, at any of the places).
                    if (b.Pulling || b.Rushing || b.Delay > 0 || b.X > Reach + .5f) return;
                    bossClock += dt;
                    if (bossClock < (MovesMade == 0 ? ChargeFirst : ChargeEvery) || b.Winding > .3f * Windup ||
                        b.Airborne || b.Aimed || b.Velocity > 0 || b.Height > 0 || b.Impact > 0 || b.Stun > 0 || b.Recover > 0) return;
                    bossClock = 0;
                    MovesMade++;
                    b.Pulling = true;
                    b.Winding = 0;
                    Cue = CueTime;
                    Events.Add((Effect.Cue, b, (int)BossMove.Charge));
                    return;
                case BossMove.Call:
                {
                    int due = b.Hp * 3 <= b.Full ? 2 : b.Hp * 3 <= b.Full * 2 ? 1 : 0;
                    if (MovesMade >= due) return;
                    MovesMade++;
                    Calling = Helper(b);
                    Cue = CueTime;
                    Events.Add((Effect.Cue, b, (int)BossMove.Call));
                    return;
                }
                case BossMove.Freeze:
                {
                    bossClock += dt;
                    if (bossClock < (MovesMade == 0 ? FreezeFirst : FreezeEvery) || Frozen >= MaxIce) return;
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
                Speed = WalkSpeed(1.38f, false, 17), Mass = 1.38f, Side = b.Side };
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
                if (i + 2 < row.Count && row[i + 2].Ice <= 0) return i + 2;
                if (i > 0 && row[i - 1].Ice <= 0) return i - 1;
            }
            int mid = row.Count / 2;
            for (int d = 0; d < row.Count; d++)
                foreach (int k in new[] { mid - d, mid + d })
                    if (k >= 0 && k < row.Count && row[k].Ice <= 0) return k;
            return -1;
        }

        void StepIce(float dt)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (row[i].Ice <= 0) continue;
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
                if (row[i].Ice <= 0 && !row[i].Marked) continue;
                var t = row[i];
                if (t.Ice > 0) Events.Add((Effect.Thaw, null, i));
                t.Ice = 0;
                t.Marked = false;
                row[i] = t;
            }
        }

        /// <summary>A pair or a triple cast right beside a frozen block thaws it, and the sorcerer stands still a moment.</summary>
        void ThawBeside(int start, int size)
        {
            if (size < 2) return;
            bool thawed = false;
            foreach (int i in new[] { start - 1, start + size })
            {
                if (i < 0 || i >= row.Count || row[i].Ice <= 0) continue;
                var t = row[i];
                t.Ice = 0;
                row[i] = t;
                thawed = true;
            }
            if (!thawed) return;
            var b = BossFoe;
            Events.Add((Effect.Thaw, b, -1));
            StunFoe(b, ThawStun);
        }

        /// <summary>A boss or its heavy left the pack (Reap): the serpent's heavies fall with it; a heavy that falls stuns it.</summary>
        void BossDied(Foe e)
        {
            if (e.Boss)
            {
                Cue = 0;
                Calling = null;
                foreach (var o in Pack) if (o.Called) o.Hp = 0;
            }
            else if (e.Called && !HelperUp)
            {
                var b = BossFoe;
                if (b == null) return;
                b.Haste = 1;
                KeepGuard(b);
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
