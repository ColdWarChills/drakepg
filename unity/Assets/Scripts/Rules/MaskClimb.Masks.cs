using System;

namespace Drakepg.Rules
{
    // Thorn, Storm and Frost. Each one's effect also travels as a gift bit (1 << id), like Fire and Dead.
    public sealed partial class MaskClimb
    {
        // Per mask id: power per block in a group, shot speed, launch speed of its single (the height it throws).
        static readonly int[] PowerOf = { 22, 18, 20, 21, 24, 22, 12, 12, 20, 26 };
        static readonly float[] ShotSpeed = { 1790, 1390, 1390, 1560, 2150, 1480, 1300, 1450, 1500, 2000 };
        static readonly float[] LaunchOf = { 505, 585, 655, 560, 620, 600, 540, 575, 560, 610 };

        // Thorn: thorns stuck per hit (single 1, pair 2, triple 4), at most ThornCap; each does ThornHit when it bursts.
        public const int ThornCap = 6, ThornHit = 10;
        // Storm: a bolt's damage (half again from L3); its arc gives the leader the same, the monsters between half (L2).
        public const int BoltHit = 35;
        // Frost: chill seconds (L3 longer); chilled monsters wind up and walk at ChillRate and WalkChill.
        public const float ChillRate = .62f, WalkChill = .6f, Brittle = 1.4f, FrostStun = 1.1f;
        /// <summary>The leaping fight, where nobody is thrown up to be smashed (2026-12-23): Frost's second step makes every hit on
        /// a chilled one this much harder; Thorn's third lets a full coat burst on one that still stands, no sooner than this
        /// after the last time.</summary>
        public static float BrittleHit = 1.25f, CoatRest = .6f;
        public const int ShardHit = 26;
        // Frost's own line: 2 seconds longer.
        float ChillTime => (Levels[Frost] >= 3 ? 5f : 3f) + (Sig(Frost) ? 2 : 0);

        void ApplyNew(Foe e, int effects, int size)
        {
            // Thorn's own line: a triple leaves 6.
            if (Has(effects, Thorn)) e.Thorns = Math.Min(ThornCap, e.Thorns + (size == 3 ? (Sig(Thorn) ? 6 : 4) : size));
            if (Has(effects, Frost))
            {
                if (e.Chill <= 0) Deed(Frost);
                e.Chill = Math.Max(e.Chill, ChillTime);
            }
        }

        // How fast a slowed monster walks: chilled, and thorned from Thorn L2; on the ice, at the hedge (MaskClimb.Things.cs).
        float Pace(Foe e) => (e.Chill > 0 ? WalkChill : 1) * (e.Thorns > 0 && Levels[Thorn] >= 2 ? .75f : 1) * Stride(e.X) * Drag(e, e.X);

        // New damage skips what shots and blasts skip, so it never breaks a throw in flight.
        static bool Open(Foe e) => e.Hp > 0 && e.Visible && !e.Aimed && e.Impact == 0 && !e.Airborne;

        // The thorns of a live monster at Pack[i] burst on it (and from L3 on the monster behind).
        void Burst(Foe e, int i)
        {
            int damage = e.Thorns * ThornHit;
            e.Thorns = 0;
            Deed(Thorn);
            Hit(e, damage, Effect.Burst);
            if (Levels[Thorn] >= 3) BurstBehind(e, i + 1, damage);
        }

        // Thorn's third step in the leaping fight: a full coat bursts, on the one that wears it and into those behind.
        void Coat(Foe e)
        {
            if (Levels[Thorn] < 3 || e.Thorns < ThornCap || e.Hp <= 0 || e.CoatRest > 0) return;
            int i = Pack.IndexOf(e);
            if (i < 0) return;
            e.CoatRest = CoatRest;
            Burst(e, i);
        }

        // What one leaping hit does to this one: harder if it is chilled (by this very cast, too), half again while a boss lies open.
        int HitOn(Foe e, int damage, bool chills) =>
            Opened(e, (chills || e.Chill > 0) && Levels[Frost] >= 2 ? (int)(damage * BrittleHit) : damage);

        bool BurstBehind(Foe e, int from, int damage)
        {
            bool any = false;
            for (int j = from; j < Pack.Count; j++)
            {
                var b = Pack[j];
                if (!Open(b) || !SameRoad(e, b)) continue;
                Hit(b, damage, Effect.Burst);
                // Right through the small ones, to the next monster.
                if (b.Small) { any = true; continue; }
                if (Levels[Thorn] >= 4) b.Thorns = Math.Min(ThornCap, b.Thorns + 2);
                return true;
            }
            return any;
        }

        // Called by Reap for a monster just removed from Pack[i]: Pack[i] is now the one behind it.
        bool DeathSpread(Foe e, int i)
        {
            bool spread = false;
            if (e.Thorns > 0)
            {
                int damage = e.Thorns * ThornHit;
                e.Thorns = 0;
                Deed(Thorn);
                // Amount 0 marks where the thorns came from; the hit on the monster behind follows.
                Events.Add((Effect.Burst, e, 0));
                spread |= BurstBehind(e, i, damage);
            }
            if (e.Chill > 0 && Levels[Frost] >= 4)
            {
                Events.Add((Effect.Shatter, e, 0));
                foreach (var other in Pack)
                {
                    if (!Open(other) || other.X <= e.X || !SameRoad(e, other)) continue;
                    Hit(other, ShardHit, Effect.Hit);
                    spread = true;
                }
            }
            return spread;
        }

        // The old climb: a pair calls one bolt on the farthest monster that can be struck, a triple two, a single one from L4.
        // A setup climb (Storm best in pairs): a pair or a triple calls one, from L4 two; a single none.
        // Each bolt then arcs down the line to the leader for its full damage; from L2 it strikes every monster between for half.
        // Far monsters arrive hurt, and the leader feels every storm: front damage is what saves the masks.
        void CallBolts(int size, int road)
        {
            Bolts(BoltCalls(size), road);
        }

        // Storm's own line: a pair calls one more bolt. None while a pair leaves a cloud: that one strikes (MaskClimb.Things.cs).
        int BoltCalls(int size) => Jumps && LeavesAt(Storm) > 0 ? 0 : plans != null ? (size >= 2 ? (Levels[Storm] >= 4 ? 2 : 1) + (Sig(Storm) ? 1 : 0) : 0)
            : size == 3 ? 2 : size == 2 ? 1 : Levels[Storm] >= 4 ? 1 : 0;

        int BoltDamage => Levels[Storm] >= 3 ? BoltHit * 3 / 2 : BoltHit;

        // One bolt on this monster, wherever it is, and its arc to the leader (a helper's: MaskClimb.Team.cs).
        void BoltAt(Foe e)
        {
            int j = Pack.IndexOf(e), front = BoltEnd(TwoSided ? Group(e) : -1, false);
            Deed(Storm);
            Hit(e, BoltDamage, Effect.Bolt);
            for (int k = j - 1; k >= front && k >= 0; k--)
                if (Open(Pack[k]) && SameRoad(e, Pack[k]) && (k == front || Levels[Storm] >= 2)) Hit(Pack[k], k == front ? BoltDamage : BoltDamage / 2, Effect.Arc);
        }

        // `road`: the one the cast goes down.
        void Bolts(int calls, int road)
        {
            int damage = BoltDamage;
            int front = BoltEnd(road, false);
            for (int j = BoltEnd(road, true); j >= 0 && calls > 0; j--)
            {
                var e = Pack[j];
                // A second bolt takes the next bigger one, and a small one only when nobody bigger is there.
                if (!Open(e) || !OnRoad(road, e) || e.Small && !Pack[front].Small) continue;
                calls--;
                Deed(Storm);
                Hit(e, damage, Effect.Bolt);
                for (int k = j - 1; k >= front && k >= 0; k--)
                    if (Open(Pack[k]) && OnRoad(road, Pack[k]) && (k == front || Levels[Storm] >= 2)) Hit(Pack[k], k == front ? damage : damage / 2, Effect.Arc);
            }
        }

        // The monster stands still: no walking, no wind-up. A charge, a throw or a lift is never stopped.
        void StunFoe(Foe e, float seconds)
        {
            if (!Stunnable(e)) return;
            e.Stun = Math.Max(e.Stun, seconds);
            Events.Add((Effect.Stun, e, 0));
        }
    }
}
