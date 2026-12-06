using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// The dash in a room (RoomScreen; numbers in BALANCE.dash): a short burst, then a small gap before the next. In a
    /// room with no live monster it is free; with monsters it costs a charge, and a spent charge comes back after
    /// `RechargeSeconds`, one at a time. Charges are full on entering a room and when a monster wanders into a free room.
    /// Its clock is the room's play time (Tick, not while a window is up). Session state only: nothing is saved.
    /// </summary>
    public class Dash
    {
        const double Epsilon = 1e-6;
        readonly DashTuning t;
        /// <summary>Seconds left of the burst under way (0: none).</summary>
        double burstLeft;
        /// <summary>Seconds until the next burst may start (the burst, then the gap).</summary>
        double wait;
        /// <summary>Seconds into the refill of the next charge (0 while full or free).</summary>
        double refill;

        public Dash(DashTuning tuning, bool free)
        {
            t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Enter(free);
        }

        /// <summary>No live monster in the room: bursts cost nothing.</summary>
        public bool Free { get; private set; }
        public int Charges { get; private set; }
        public int Max => t.Charges;
        public bool Bursting => burstLeft > 0;

        /// <summary>How far the burst under way is, 0 to 1 (1 when there is none).</summary>
        public double Progress => burstLeft > 0 && t.Seconds > 0 ? 1 - burstLeft / t.Seconds : 1;

        /// <summary>How far the next charge has come back, 0 to 1 (0 while full or free).</summary>
        public double Fill => Free || Charges >= Max || t.RechargeSeconds <= 0 ? 0 : Math.Min(1, refill / t.RechargeSeconds);

        /// <summary>A burst can start now.</summary>
        public bool Ready => wait <= 0 && (Free || Charges > 0);

        /// <summary>A room entered (or come back to from a fight): full charges, nothing under way.</summary>
        public void Enter(bool free)
        {
            Free = free;
            Charges = Max;
            burstLeft = wait = refill = 0;
        }

        /// <summary>The room's monsters changed: free once none is left; a monster arriving in a free room finds the charges full.</summary>
        public void SetFree(bool free)
        {
            if (free == Free) return;
            Free = free;
            Charges = Max;
            refill = 0;
        }

        /// <summary>Start a burst if one can start (spends a charge where monsters are).</summary>
        public bool TryStart()
        {
            if (!Ready) return false;
            burstLeft = t.Seconds;
            wait = t.Seconds + t.Gap;
            if (!Free) Charges--;
            return true;
        }

        /// <summary>The burst was cut short (a wall, a window): it ends now and the gap starts.</summary>
        public void Stop()
        {
            if (burstLeft <= 0) return;
            burstLeft = 0;
            wait = Math.Min(wait, t.Gap);
        }

        /// <summary>`dt` seconds of the room's play time.</summary>
        public void Tick(double dt)
        {
            if (dt <= 0) return;
            // (a remainder under a microsecond, from adding up frames, counts as done)
            burstLeft = burstLeft - dt > Epsilon ? burstLeft - dt : 0;
            wait = wait - dt > Epsilon ? wait - dt : 0;
            if (Free || Charges >= Max || t.RechargeSeconds <= 0)
            {
                refill = 0;
                if (!Free && t.RechargeSeconds <= 0) Charges = Max;
                return;
            }
            refill += dt;
            while (refill >= t.RechargeSeconds - Epsilon && Charges < Max)
            {
                refill = Math.Max(0, refill - t.RechargeSeconds);
                Charges++;
            }
            if (Charges >= Max) refill = 0;
        }
    }
}
