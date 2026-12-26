using System;

namespace Drakepg.Rules
{
    /// <summary>
    /// The road on the heroes' page (Game/Screens/RoadHeroes.cs): one hero alone, a crowd that comes and stands before him, and what he does
    /// there is what he does in a fight, by the same rules. Nobody is won or lost here: he does not walk, strike by himself or lose health,
    /// the small ones do not bite, a big one raises its heavy blow only when it is asked to, and whoever fell is followed by the next.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>This is the heroes' page, not a fight.</summary>
        public bool Yard { get; private set; }
        /// <summary>Who stands there.</summary>
        public RoadUnit Stands { get; private set; }

        /// <summary>So many small ones stand there, and one big one so far behind the first of them; the next come once no more than Left stand, so
        /// long after his last block; from so far off.</summary>
        const int Crowd = 9, Left = 3;
        const double Behind = 50, Next = .8, YardFrom = 760;
        /// <summary>px before him that are seen beside the page: nobody farther off is aimed at or struck. (Everybody in his place stands nearer.)</summary>
        const double YardSees = 560;
        /// <summary>And Ram runs no farther, his herd aside: he would be gone behind the right board. Everybody who has come stands nearer.</summary>
        const double YardRuns = 290;
        /// <summary>And the hyena's box comes down no farther: a good part of it would lie behind the right board.</summary>
        const double YardBox = 283;
        /// <summary>Nor does the middle of the hare's stamp, for the same reason.</summary>
        const double YardStamp = 300;
        double room, cast = -9;

        public static RoadFight ForYard(int seed = 12)
        {
            var f = new RoadFight(RoadKits.All, new RoadStop { Waves = new (int, int)[0][] }, seed) { Yard = true, Safe = true };
            f.Row.Clear();
            f.Events.Clear();
            foreach (var h in f.Heroes) h.Down = true;
            return f;
        }

        /// <summary>He comes to stand there: so strong, with this weapon and this card. `at`: his place on the road.</summary>
        public RoadUnit Enter(int kind, int steps, int arm, int pick, double at = Start, int fork = 0)
        {
            bool same = Stands != null && Stands.Kind == kind;
            foreach (var h in Heroes)
            {
                h.Down = h.Kind != kind;
                h.Doing = RoadAct.None;
                h.Out = 0;
                if (h.Down) continue;
                Stands = h;
                h.X = at;
                h.Arm = arm;
                h.Pick = pick;
                h.Fork = fork;
                h.fury = 0;
                Level(steps);
            }
            // What the one before him left lying or flying is gone.
            Shots.Clear();
            Waiting.Clear();
            pops.Clear();
            ClearPicks();
            ClearHare();
            Sheets.Clear();
            wall = Wall = 0;
            waits = null;
            rolls = alone = false;
            // So is the blow that was on its way: with the wall that would have met it gone, it would fall on him.
            if (Closing != null)
            {
                Closing.Doing = RoadAct.None;
                Closing.Big = Closing.Rams = false;
                Closing = null;
            }
            foreach (var f in Foes)
            {
                f.Ice = f.meant = 0;
                // With another bow in the same hand the arrows that stick in somebody stay: they are seen there.
                if (!same) f.Quills = 0;
            }
            // All of them stand near: he is seen from near, between two boards (2026-12-25). Stone's wall is about whoever stands right before him.
            // Into the flames of the lantern they have walked already: those lie right before him.
            // The hyena's box comes down behind the one who draws back: there has to be some road left there.
            room = kind == Stone ? 36 : kind == Fire && arm == 1 ? 50 : kind == Hyena && arm == 1 ? 0 : 60;
            return Stands;
        }

        /// <summary>Who comes there: the small ones and the big one.</summary>
        public static readonly int[] YardFoes = { RoadKits.Sprout, RoadKits.Mossling };

        /// <summary>He has this level now.</summary>
        public void Level(int steps)
        {
            var h = Stands;
            h.Steps = steps;
            h.Might = h.Kit.Might * RoadGains.Power(steps);
            h.Hp = h.MaxHp = Math.Round(h.Kit.Hp * RoadGains.Power(steps));
        }

        /// <summary>He does his block of this size, now.</summary>
        public void Cast(int size)
        {
            if (Stands == null) return;
            // Pressed again and again, the next ones still come: they count from the first press of a series.
            if (Time >= cast + Next) cast = Time;
            Skill(Stands, size);
        }

        /// <summary>The big one draws back and its ring closes. False: nobody is there to do it.</summary>
        public bool Rears()
        {
            var f = Foes.Find(o => !o.Down && o.Of.HeavyEvery > 0 && o.Air <= 0 && o.Ice <= 0 && o.Rolls <= 0 && !o.Walking && o.Doing == RoadAct.None && !Busy(o) && o.Fooled <= 0 && o.Hooded <= 0);
            if (f == null || Closing != null) return false;
            Rear(f, f.Of.HeavyWind);
            f.HeavyIn = 1e9;
            return true;
        }

        /// <summary>So many small ones come running now, for what waits on the road for them; never more than two crowds stand there.</summary>
        public void Come(int many)
        {
            cast = Time;
            int small = Foes.FindAll(f => !f.Down && f.Of.Small).Count + aloft.FindAll(o => !o.doomed).Count + Belled;
            Calls(RoadKits.Sprout, Math.Min(many, Math.Max(0, 2 * Crowd - small)), false);
        }

        /// <summary>How many small ones stand before him, and whether a big one does, all in their places: he can show something.</summary>
        public bool Ready(int small)
        {
            bool big = false;
            foreach (var f in Foes)
            {
                if (f.Down || f.Air > 0 || f.Rolls > 0 || f.hook != null || f.Daze > 0 || Busy(f) || f.Fooled > 0 || f.Flat > 0 || f.Hooded > 0) continue;
                if (f.Of.Small) { if (!f.Walking) small--; }
                else big |= !f.Walking && f.Ice <= 0;
            }
            return big && small <= 0;
        }

        /// <summary>All of them stand there at once: the page opens.</summary>
        public void Full()
        {
            Brawls.Clear();
            ClearBells();
            Foes.Clear();
            aloft.Clear();
            outs.Clear();
            Closing = null;
            Calls(RoadKits.Sprout, Crowd, true);
            Calls(RoadKits.Mossling, 1, true);
        }

        /// <summary>px they keep before the one in front (in a fight none).</summary>
        double Keeps(bool big) => Yard ? room + (big ? Behind : 0) : 0;

        void StepYard(double dt)
        {
            Foes.RemoveAll(f => f.Down && Time > f.fell + 3);
            // (Nor while Fire's dead still set off the next ones: with new ones all the time that would never end.)
            if (Stands == null || Time < cast + Next || pops.Count > 0) return;
            int small = aloft.FindAll(o => !o.doomed).Count + Belled;
            bool big = false;
            foreach (var f in Foes)
            {
                if (f.Down) continue;
                if (f.Of.Small) small++; else big = true;
            }
            // (The pan takes some of them away with every block: before it there are always all of them.)
            if (small <= (Stands.Kind == Stone && Stands.Arm == 2 ? Crowd - 1 : Left)) Calls(RoadKits.Sprout, Crowd - small, false);
            if (!big) Calls(RoadKits.Mossling, 1, false);
        }

        void Calls(int kind, int many, bool there)
        {
            var k = RoadKits.Foes[kind];
            bool big = k.HeavyEvery > 0;
            double strong = big ? 1.6 * RoadGains.Power(Stands != null ? Stands.Steps : 0) : 1;
            for (int i = 0; i < many; i++)
            {
                double hp = Math.Round(k.Hp * strong), x = there ? Line + Keeps(big) + k.Reach + k.Wide + i * Rank : Line + YardFrom + (big ? 120 : i / 2 * 62 + random.NextDouble() * 20);
                Foes.Add(new RoadUnit
                {
                    Id = ids++, Kind = kind, Of = k, X = x, Wide = k.Wide, Hp = hp, MaxHp = hp, Lane = big ? -.25 : Lanes[i % Lanes.Length], Heavy = k.Heavy * strong,
                    // It neither charges nor raises its blow by itself.
                    HeavyIn = 1e9, way = 1, Fast = big ? 1.6 : 1.25 + .04 * random.NextDouble()
                });
            }
        }
    }
}
