using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Setup climbs (2026-12-21, his play notes: "they come near and then wait for their turn ... they sprint, until 1 enemy
    // is near, then walk normally. Need normal flow"): monsters come as a stream.
    //  - Each walks at its own one speed from the moment it sets off until it eases to a stop (chill and thorns slow it).
    //  - A wave's monsters set off one after another, WaveGap seconds apart, the first at once; a quick one sets off late
    //    enough not to catch the one before on the way. Walkers never brake for each other: one slowed by chill is passed.
    //  - At the masks there are Places places a road (MaskClimb.Roads.cs), PlaceGap apart. A
    //    walker claims a free place and keeps it until it dies, charges or is thrown back past the waiting line; with all
    //    places taken it stands at the waiting line just behind.
    //  - Every monster standing at the masks winds up and swings on its own. No two swings land within SwingGap of each
    //    other: a new wind-up starts a little later when it would (Settle), and a swing that would still land too soon
    //    after another holds at its height until the gap has passed (a charge is never held: the swings yield to it).
    //  - "The leader" is the nearest monster (Attacker): a single lifts it, a group smashes it at its crest, the souls and
    //    Frost's stun go for it. A group smashes a charger in reach of its gate first (Charger). The aim mark and the
    //    swing cue follow the swing that lands next (Striker).
    public sealed partial class MaskClimb
    {
        public const int Places = 3;
        // 2026-12-21: 110 apart (was 44, closer than a body: three piled onto one spot), the waiting line a body behind
        // the third; the views stand each place at its own depth besides (MaskClimbViews.cs, Placed).
        public const float PlaceGap = 110, WaitBack = 110, WaitGap = 118;
        // The least time between two swings landing: about a second, so each can be read and answered. The bot's sweep (0.3, 0.6, 0.9 s) found 0.9 kept the load nearest the queue's, all-around most.
        // 2026-12-21, Defend gone: 1.2 s, so fewer swings come at once and each can still be answered (the bots' sweep;
        // 1.6 s won about the same but left monsters standing at their place twice as long before they swung).
        public static float SwingGap { get; internal set; } = 1.2f;
        /// <summary>The far end of the places at the masks: a monster standing nearer fights.</summary>
        public const float Reach = Front + (Places - 1) * PlaceGap;
        /// <summary>Where a monster with no place waits, and the line past which a thrown one gives its place up.</summary>
        public const float WaitLine = Reach + WaitBack;
        // Seconds between set-offs in a wave, by tier and floor (the difficulty knob); GapScale for tests and bot sweeps.
        static readonly float[][] Gaps = {
            new[] { 1.5f, 1.4f, 1.3f, 1.2f },
            new[] { 1.45f, 1.35f, 1.25f, 1.15f },
            new[] { 1.4f, 1.3f, 1.2f, 1.1f }
        };
        internal static float GapScale = 1, BossWaveGap = 2;
        // The next wave sets off when the waves in front are down to this many (Weight: a small one is a third of another). It
        // has the dark stretch to walk first (March), so it sets off long before the light is empty.
        // 20 since 2026-12-23 (5 until then): the light stood empty for a third of the fight, between waves that were "short and
        // quick"; now the next one steps in as the last ones of this one fall.
        internal static int NextWaveAt = 20;
        // Tuning: how many of the places are open (tests of the load against a one-place queue).
        internal static int OpenPlaces = Places;
        // A plain walker's speed in px/s on floor 1, and what each floor adds: about 8 s from the gate to the masks (2026-12-22,
        // his "coming from further away"; 285 and 15, 4 s, before the long roads).
        internal static float WalkBase = 156, WalkFloor = 6;

        // The places at the masks, by road and place.
        readonly Foe[,] seats = new Foe[MostRoads, Places];
        // When the last swing landed (Time), and the last planned arrival of a set-off monster (Time) for the stream.
        double landed = -9;
        double lastArrival = -9, lastSetOff = -9;

        /// <summary>Seconds between set-offs in a wave on this floor.</summary>
        public float WaveGap
        {
            get
            {
                if (plans == null) return 0;
                float g = Gaps[Setup.Tier - 1][Floor - 1] * GapScale;
                if (CurrentTwist == ClimbTwist.Swarm) g *= .7f;
                // The boss's wave: its escort arrives later, so the boss is mostly met alone (as it was at the queue's head).
                if (Floor == Last && lined == Waves) g *= BossWaveGap;
                if (LessonFloor) g = 2.2f;
                return g;
            }
        }

        /// <summary>The nearest monster charging (or the Thornheart backing off to charge); null when none.</summary>
        public Foe Charger
        {
            get
            {
                if (Break > 0) return null;
                if (plans == null) { var a = Attacker; return a != null && (a.Rushing || a.Pulling) ? a : null; }
                foreach (var e in Pack) if (e.Hp > 0 && (e.Rushing || e.Pulling)) return e;
                return null;
            }
        }

        /// <summary>The monster whose swing lands next (a charge counts). With none wound up, the nearest monster.</summary>
        public Foe Striker
        {
            get
            {
                if (plans == null) return Attacker;
                if (Break > 0) return null;
                Schedule();
                Foe best = null;
                float t = float.MaxValue;
                for (int i = 0; i < due.Count; i++) if (due[i].at < t) { t = due[i].at; best = due[i].foe; }
                return best ?? Attacker;
            }
        }

        /// <summary>Seconds until this monster's swing lands, the gap between swings counted (MaxValue: no swing coming).</summary>
        public float LandsIn(Foe e)
        {
            if (plans == null) return e.SwingIn;
            Schedule();
            foreach (var d in due) if (d.foe == e) return d.at;
            return float.MaxValue;
        }

        /// <summary>Standing at the masks, on its feet and free to swing (stunned counts: it only waits).</summary>
        bool Fighting(Foe e) => e.Hp > 0 && !e.Small && !e.Rushing && !e.Pulling && e.Delay <= 0 && e.X <= StopOf(e) + .01f && e.Recover <= 0 &&
            !e.Airborne && !e.Aimed && e.Height <= 0 && e.Velocity <= 0 && e.Impact == 0;

        // Where a monster fights from: its place, or anywhere at the masks when it has none (one that landed a charge there).
        static float StopOf(Foe e) => e.Place >= 0 ? Front + e.Place * PlaceGap : Reach;

        readonly List<(Foe foe, float at)> due = new List<(Foe, float)>();
        readonly List<(Foe foe, float at)> coming = new List<(Foe, float)>();
        readonly List<float> taken = new List<float>();

        // When each coming swing lands, from now: charges as they are, the rest in order, each at least SwingGap after the
        // swing before it and clear of every charge. Worked out from the state alone, the same way the steps play it.
        void Schedule()
        {
            due.Clear();
            coming.Clear();
            taken.Clear();
            foreach (var e in Pack)
            {
                if (e.Hp <= 0 || e.Aimed) continue;
                if (e.Rushing && e.Winding > 0) { due.Add((e, e.ChargeLeft)); taken.Add(e.ChargeLeft); }
                else if (e.Planned && Fighting(e)) coming.Add((e, Math.Max(0, e.Settle) + e.SwingIn));
            }
            // Pack order breaks ties, as the steps do.
            for (int i = 1; i < coming.Count; i++)
                for (int j = i; j > 0 && coming[j].at < coming[j - 1].at; j--) (coming[j], coming[j - 1]) = (coming[j - 1], coming[j]);
            float earliest = (float)(landed + SwingGap - elapsed);
            foreach (var p in coming)
            {
                float t = Clear(Math.Max(p.at, earliest));
                taken.Add(t);
                due.Add((p.foe, t));
                earliest = t + SwingGap;
            }
        }

        // The first time at or after t that is SwingGap clear of every time taken.
        float Clear(float t)
        {
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (float o in taken)
                    if (Math.Abs(t - o) < SwingGap - 1e-4f) { t = o + SwingGap; moved = true; }
            }
            return t;
        }

        /// <summary>A plain swing at its height waits while another landed less than SwingGap ago or a charge lands sooner.</summary>
        bool Held(Foe e)
        {
            if (elapsed - landed < SwingGap - 1e-6) return true;
            foreach (var o in Pack)
                if (o != e && o.Hp > 0 && o.Rushing && !o.Aimed && o.Winding > 0 && o.ChargeLeft < SwingGap) return true;
            return false;
        }

        // A charger stands on its mark until its charge lands SwingGap clear of every charge under way (two waves' chargers
        // can be in the light at once since the crowd: the next wave sets off early). It moves nowhere for the first part of
        // a charge, so the preview need not know.
        bool OnItsMark(Foe e)
        {
            foreach (var o in Pack)
                if (o != e && o.Hp > 0 && o.Rushing && !o.Aimed && o.Winding > 0 && Math.Abs(o.ChargeLeft - e.ChargeLeft) < SwingGap) return true;
            return false;
        }

        // A new wind-up's delay: the least that keeps its landing SwingGap clear of every swing already coming.
        float SettleFor(Foe e)
        {
            e.Planned = false;
            Schedule();
            taken.Clear();
            foreach (var d in due) if (d.foe != e) taken.Add(d.at);
            float own = e.SwingIn;
            float earliest = (float)(landed + SwingGap - elapsed);
            return Clear(Math.Max(own, earliest)) - own;
        }

        // Stable by X, then by Id: "behind" is farther along the lane, and equal places keep one order.
        void SortPack()
        {
            for (int i = 1; i < Pack.Count; i++)
            {
                var e = Pack[i];
                int j = i - 1;
                while (j >= 0 && (Pack[j].X > e.X || (Pack[j].X == e.X && Pack[j].Id > e.Id))) { Pack[j + 1] = Pack[j]; j--; }
                Pack[j + 1] = e;
            }
        }

        // Places are given up by the dead, by a charger and by one thrown back past the waiting line; then the walkers
        // nearest the masks take the free ones, nearest place first.
        void Seat()
        {
            for (int g = 0; g < MostRoads; g++)
                for (int p = 0; p < Places; p++)
                {
                    var o = seats[g, p];
                    if (o == null) continue;
                    if (o.Hp <= 0 || !Pack.Contains(o) || o.Rushing || o.Pulling || Group(o) != g || (o.Enter <= 0 &&
                        o.X > WaitLine + 10 && !o.Airborne && o.Height <= 0))
                    {
                        if (o.Place == p) o.Place = -1;
                        seats[g, p] = null;
                    }
                }
            foreach (var e in Pack)
            {
                if (e.Small || e.Place >= 0 || e.Hp <= 0 || e.Delay > 0 || e.Rushing || e.Pulling || e.Airborne || e.Velocity > 0) continue;
                int g = Group(e);
                for (int p = 0; p < OpenPlaces; p++)
                    if (seats[g, p] == null) { seats[g, p] = e; e.Place = p; break; }
            }
        }

        void ClearSeats()
        {
            Array.Clear(seats, 0, seats.Length);
            landed = lastArrival = lastSetOff = lastPack = -9;
            wind = 1;
            rout = 0;
        }

        readonly int[] waiting = new int[MostRoads];

        void WalkStream(float dt)
        {
            SortPack();
            Seat();
            Array.Clear(waiting, 0, waiting.Length);
            StepWind(dt);
            float hurry = Hurry(), big = HurryBig();
            bool holds = Holds(LitSmall());
            // The packs that set off sooner leave room for the next wave's, and so do the bigger ones.
            if (hurry != 1 && lastPack > elapsed) lastPack = Math.Max(elapsed, lastPack - dt * (hurry - 1));
            if (big > 1 && lastSetOff > elapsed)
            {
                double sooner = Math.Min(lastSetOff - elapsed, dt * (big - 1));
                lastSetOff -= sooner;
                lastArrival -= sooner;
            }
            for (int i = 0; i < Pack.Count; i++)
            {
                var e = Pack[i];
                e.Recover = Math.Max(0, e.Recover - dt);
                e.LiftRest = Math.Max(0, e.LiftRest - dt);
                bool stunned = e.Stun > 0;
                if (stunned) e.Stun = Math.Max(0, e.Stun - dt);
                bool chilled = e.Chill > 0;
                if (chilled) e.Chill = Math.Max(0, e.Chill - dt);
                e.Open = Math.Max(0, e.Open - dt);
                e.CoatRest = Math.Max(0, e.CoatRest - dt);
                if (e.Delay > 0)
                {
                    // Not set off yet: beyond the edge (or standing in floor 1's opening line).
                    e.Delay = Math.Max(0, e.Delay - dt * (e.Small ? hurry : big));
                    continue;
                }
                if (e.Pulling && e.Velocity == 0 && e.Height == 0 && !e.Airborne)
                {
                    // The Thornheart backs off to its mark, then charges from there like a charger.
                    if (!stunned) e.X = Math.Min(RushFrom, e.X + dt * PullSpeed * (chilled ? WalkChill : 1));
                    if (e.X >= RushFrom)
                    {
                        e.Pulling = false;
                        e.Rushing = true;
                        e.Winding = 0;
                    }
                }
                else if (e.Rushing && e.Winding <= 0 && e.X > RushFrom + .5f)
                {
                    // A charger walks to its mark at its own pace, easing to a stop, and charges from there at once.
                    if (e.Recover <= 0 && !stunned) e.X = Math.Max(RushFrom, e.X - dt * e.Speed * Pace(e) * Ease(e.X - RushFrom));
                    if (e.X <= RushFrom + .5f) e.Enter = 0;
                }
                else if (e.Rushing)
                {
                    if (!e.Aimed && !(e.Winding <= 0 && OnItsMark(e))) e.Winding = Math.Min(Windup, chilled ? e.Winding + dt*ChillRate*Windup/e.RushDuration :
                        e.Winding + dt*Windup/e.RushDuration);
                    e.X = RushX(e.Stride);
                    e.Enter = 0;
                }
                else if (e.Airborne)
                {
                    e.Height += e.Lift*dt - Gravity*dt*dt*.5f;
                    e.Lift -= Gravity*dt;
                    if (e.Height <= 0)
                    {
                        e.Height = e.Lift = 0;
                        e.Airborne = false;
                    }
                }
                else if (e.Velocity > 0 || e.Height > 0) Thrown(e, i, Behind(i), dt);
                else if (e.Small)
                {
                    // One pace all the way, then the leap at the mask.
                    if (e.Recover <= 0 && !stunned)
                    {
                        float to = e.X - dt * e.Speed * Pace(e);
                        // Room in the light first (climb 1).
                        e.X = holds && e.X > Edge ? Math.Max(to, Math.Min(e.X, HoldAt(e))) : to;
                    }
                    if (e.X <= Front) { e.X = Front; Bump(e); continue; }
                }
                else
                {
                    // One pace all the way to its place (or the waiting line), easing in over the last stretch. It never
                    // steps back: one that stands nearer than its stop fights or waits where it is.
                    int g = Group(e);
                    float stop = e.Place >= 0 ? Front + e.Place * PlaceGap : WaitLine + WaitGap * waiting[g]++;
                    if (e.Recover <= 0 && !stunned && e.X > stop)
                    {
                        e.X = Math.Max(stop, e.X - dt * e.Speed * Pace(e) * Ease(e.X - stop));
                    }
                    if (e.X <= stop + .5f) e.Enter = 0;
                }
                e.X = Math.Max(Front, e.X);
                if (e.Hp <= 0) continue;
                // Each goes for the nearest standing mask from its side, worked out again every tick (a leap keeps its mark).
                if (!e.Small || e.X > LeapFrom || e.Target < 0 || Broken(e.Target)) e.Target = Aim(e);
                if (e.Rushing)
                {
                    if (e.Winding >= Windup && !e.Aimed && e.Recover <= 0 && !e.Airborne && e.Height <= 0) Swing(e);
                    continue;
                }
                if (!Fighting(e))
                {
                    if (e.Winding <= 0) e.Planned = false;
                    continue;
                }
                if (stunned) continue;
                if (!e.Planned) { e.Settle = SettleFor(e); e.Planned = true; }
                if (e.Settle > 0) { e.Settle = Math.Max(0, e.Settle - dt); continue; }
                e.Winding = Math.Min(Windup, e.Winding + (chilled ? dt*ChillRate : dt*e.Haste));
                if (e.Winding < Windup || Held(e)) continue;
                Swing(e);
            }
        }

        // The next monster behind Pack[i] on its road (the roads never meet).
        Foe Behind(int i)
        {
            for (int j = i + 1; j < Pack.Count; j++)
                if (!TwoSided || Group(Pack[j]) == Group(Pack[i])) return Pack[j];
            return null;
        }

        /// <summary>A monster's own walking speed in a setup climb: by floor and tier, slower for the heavy ones.</summary>
        float WalkSpeed(float mass, bool runner, int jitter)
        {
            int t = Setup.Tier - 1;
            float weight = runner ? 1.12f : mass >= 2.4f ? .85f : mass >= 1.9f ? .82f : mass >= 1.6f ? .8f : mass >= 1.38f ? .86f : 1;
            float speed = (WalkBase + WalkFloor * Floor) * SpeedScale[t] * weight + jitter - 17;
            if (CurrentTwist == ClimbTwist.RearGuard) speed *= RearPace;
            if (LessonFloor) speed *= LessonPace;
            return speed;
        }

        /// <summary>When a monster just spawned at its start sets off: WaveGap after the one before (the first of a wave at
        /// once), and late enough to arrive a body's length behind the last one set off, so nobody catches up on the way.</summary>
        void PlanSetOff(Foe e, bool first)
        {
            double now = elapsed;
            if (e.Small)
            {
                // The packs march on their own beat, whoever else sets off, and scurry past whoever walks ahead.
                double go = Math.Max(now + packBeat * .5, lastPack + packBeat);
                e.Delay = (float)(go - now);
                lastPack = go;
                return;
            }
            float to = e.Rushing ? RushFrom : Front;
            float travel = Travel(e.X, to, e.Speed);
            // A wave's first goes at once (it may pass a slower one of the wave before).
            if (first) lastArrival = -9;
            double off = first ? now : lastSetOff + WaveGap;
            off = Math.Max(off, lastArrival + WaitGap / (e.Speed * Stride(Front)) - travel);
            off = Math.Max(off, now);
            e.Delay = (float)(off - now);
            lastSetOff = off;
            lastArrival = off + travel;
        }
    }
}
