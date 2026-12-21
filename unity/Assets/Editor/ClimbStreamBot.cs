using System.Collections.Generic;
using System.Text;
using Drakepg.Rules;

namespace Drakepg.EditorTools
{
    /// <summary>Seeded headless climbs on the rules alone (no Play), for the stream's load (2026-12-21): the frame log's bot
    /// taught several attackers. Defend on the window of the swing that lands next, a pair or a triple saved for a charger at
    /// its gate, singles and groups at the nearest otherwise. Run with execute_code:
    /// <c>return Drakepg.EditorTools.ClimbStreamBot.Run(1, new[] { 5, 2, 7 }, false, false, .46f, 160);</c></summary>
    public static class ClimbStreamBot
    {
        public static string Run(int tier, int[] worn, bool twoSided, bool lessons, float castGap, int seeds, int firstSeed = 1)
        {
            int wins = 0;
            long kills = 0, smashes = 0, floors = 0, reversals = 0;
            double time = 0, windingSum = 0;
            long windingN = 0;
            int windingMax = 0;
            var health = new List<double>();
            var lostOn = new int[MaskClimb.Last + 1];
            // His note (2026-12-21): "they come near and then wait for their turn". Who stands waiting behind the places,
            // how many stop more than once before they fight, and how long a fighter stands at its place not winding.
            double waitSum = 0, holdSec = 0;
            long waitN = 0, swings = 0, arrivals = 0, stoppedOnce = 0, stoppedTwice = 0;
            int waitMax = 0;
            for (int seed = firstSeed; seed < firstSeed + seeds; seed++)
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = (int[])worn.Clone(), Lessons = lessons });
                c.TwoSided = twoSided;
                float next = 0;
                int killed = 0;
                var track = new Dictionary<MaskClimb.Foe, Track>();
                for (int steps = 0; steps < 150 * 60 * 14; steps++)
                {
                    if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost) break;
                    if (c.State == MaskClimb.Phase.Choosing) { killed += c.Kills; c.Choose(c.Worn[c.Floor % 3]); next = 0; continue; }
                    if (c.State == MaskClimb.Phase.Waiting) { c.Play(2); next = c.Time + castGap; }
                    else
                    {
                        var r = c.Charger;
                        bool charging = r != null && r.Rushing && !r.Aimed && r.Winding > 0;
                        var s = c.Striker;
                        if (charging && r.InReach && r.X < MaskClimb.Front + 85) { int g = Pick(c, true); if (g >= 0) c.Play(g); }
                        else if (s != null && !s.Rushing && c.GuardWindow && c.LandsIn(s) < .35f) c.Defend();
                        else if (c.Time >= next && c.Row.Count > 0 && c.Attacker != null && c.Attacker.Visible)
                        {
                            int p = Pick(c, !charging);
                            if (p >= 0) { c.Play(p); next = c.Time + castGap; }
                        }
                    }
                    c.Advance(1f / 150, false);
                    c.Events.Clear();
                    if (c.State == MaskClimb.Phase.Fighting)
                    {
                        int waiting = 0;
                        foreach (var e in c.Pack)
                        {
                            if (!track.TryGetValue(e, out var t)) track[e] = t = new Track { X = e.X };
                            bool moving = e.X < t.X - 1e-4f;
                            bool free = e.Hp > 0 && e.Delay <= 0 && !e.Rushing && !e.Pulling && !e.Airborne && e.Velocity <= 0 &&
                                e.Height <= 0 && e.Recover <= 0 && e.Stun <= 0 && e.Impact == 0;
                            bool atPlace = e.Place >= 0 && e.X <= MaskClimb.Front + e.Place * MaskClimb.PlaceGap + .01f;
                            if (!t.Arrived)
                            {
                                if (atPlace) { t.Arrived = true; arrivals++; if (t.Stops >= 1) stoppedOnce++; if (t.Stops >= 2) stoppedTwice++; }
                                else if (t.Moving && !moving && free) t.Stops++;
                            }
                            if (free && !moving && e.Place < 0 && e.X > MaskClimb.Reach + 1 && e.Visible) waiting++;
                            if (atPlace && free && (e.Settle > 0 || e.Winding >= MaskClimb.Windup)) holdSec += 1f / 150;
                            if (!e.Rushing && t.Wind > 1f && e.Winding < .1f) swings++;
                            t.X = e.X;
                            t.Moving = moving;
                            t.Wind = e.Winding;
                        }
                        waitSum += waiting;
                        waitN++;
                        if (waiting > waitMax) waitMax = waiting;
                    }
                    if (steps % 15 == 0)
                    {
                        int f = 0;
                        foreach (var e in c.Pack) if (e.Hp > 0 && e.Winding > 0 && !e.Rushing) f++;
                        windingSum += f;
                        windingN++;
                        if (f > windingMax) windingMax = f;
                    }
                }
                int h = 0;
                foreach (int k in c.Worn) h += c.Masks[k];
                health.Add(h);
                kills += killed + c.Kills;
                floors += c.Floor;
                smashes += c.Smashes;
                reversals += c.Reversals;
                time += c.ClimbTime;
                if (c.State == MaskClimb.Phase.Won) wins++;
                else if (c.State == MaskClimb.Phase.Lost) lostOn[c.Floor]++;
            }
            double mean = 0, sd = 0;
            foreach (var v in health) mean += v;
            mean /= health.Count;
            foreach (var v in health) sd += (v - mean) * (v - mean);
            sd = System.Math.Sqrt(sd / System.Math.Max(1, health.Count - 1));
            var sb = new StringBuilder();
            sb.Append($"tier {tier} worn {string.Join("/", worn)}{(twoSided ? " two-sided" : "")}{(lessons ? " lessons" : "")} cast {castGap}: ");
            sb.Append($"wins {wins}/{seeds}, health mean {mean:0.0} sd {sd:0.0}, lost on floors 1-4 {lostOn[1]},{lostOn[2]},{lostOn[3]},{lostOn[4]}, ");
            sb.Append($"kills {kills}, smashes {smashes}, reversals {reversals}, mean climb {time / seeds:0.0} s, winding mean {windingSum / System.Math.Max(1, windingN):0.00} max {windingMax}; ");
            sb.Append($"waiting behind mean {waitSum / System.Math.Max(1, waitN):0.00} max {waitMax}, stopped before their place {stoppedOnce}/{arrivals} (twice+ {stoppedTwice}), ");
            sb.Append($"standing still at the place {holdSec / System.Math.Max(1, swings):0.00} s a swing");
            return sb.ToString();
        }

        sealed class Track { public float X, Wind; public bool Moving, Arrived; public int Stops; }

        /// <summary>Tuning: the least time between two swings landing.</summary>
        public static void SwingGap(float gap) => typeof(MaskClimb).GetProperty("SwingGap").SetValue(null, gap);

        static int Pick(MaskClimb c, bool groupsOk)
        {
            var e = c.Attacker;
            if (e == null) return -1;
            var r = c.Charger;
            bool gate = r != null && r.InReach && !r.Aimed;
            bool crest = e.Airborne && e.AtCrest && e.Lift <= 48;
            if (e.Airborne && !crest && !gate) return -1;
            bool timed = crest || gate;
            if (!timed && (e.Impact > 0 || e.Height > 0 || (c.Row.Count < 4 && e.Winding < .62f))) return -1;
            int p = -1, best = -1;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                int n = c.Span(k);
                if (timed && n < (gate ? c.SmashSize : 2)) continue;
                if (!timed && !groupsOk && n > 1) continue;
                int value = timed ? n * 20 : n + (c.Bridges(k, n) ? 7 : 0) + (n == 1 && e.CanLift ? 6 : 0);
                if (c.Row[k].Gift != 0) value += 4;
                if (value > best) { best = value; p = k; }
            }
            return p;
        }

        /// <summary>Tuning: set the stream's gap scale and the boss wave's gap (internal statics of the rules).</summary>
        public static void Gaps(float scale, float bossWave)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            typeof(MaskClimb).GetField("GapScale", flags).SetValue(null, scale);
            typeof(MaskClimb).GetField("BossWaveGap", flags).SetValue(null, bossWave);
        }

        /// <summary>Tuning: the next wave sets off when the ones in front are down to `left`.</summary>
        public static void NextWaveAt(int left) =>
            typeof(MaskClimb).GetField("NextWaveAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, left);
    }
}
