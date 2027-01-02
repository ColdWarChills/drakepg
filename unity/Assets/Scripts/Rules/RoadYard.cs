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
        /// <summary>Before the hare so many, and whoever falls is always followed: one leap of his takes most of those who are seen beside the right board, and
        /// from behind it others have to run up at once, into whom his planes fly and through whom his bell runs.</summary>
        const int HareCrowd = 16;
        /// <summary>The mosquito strikes by himself here as well: some fall all the time, and a block of his that Frost has frozen them for takes all the others at once.</summary>
        const int MosquitoCrowd = 12;
        /// <summary>The llama's thread is about many, and one arrow fells most of those who hang on it.</summary>
        const int LlamaCrowd = 14;
        int Fills => Stands == null ? Crowd : Stands.Kind == Hare ? HareCrowd : Stands.Kind == Mosquito ? MosquitoCrowd : Stands.Kind == Llama ? LlamaCrowd : Crowd;
        /// <summary>Whoever falls is followed at once.</summary>
        bool Always => Stands.Kind == Hare || Stands.Kind == Mosquito || Stands.Kind == Llama || Stands.Kind == Stone && Stands.Arm == 2 || PartnerOf(Stands.Kind, Stands.Arm) >= 0;
        /// <summary>px before him that are seen beside the page: nobody farther off is aimed at or struck. (Everybody in his place stands nearer.)</summary>
        const double YardSees = 560;
        /// <summary>And Ram runs no farther, his herd aside: he would be gone behind the right board. Everybody who has come stands nearer.</summary>
        const double YardRuns = 290;
        /// <summary>And the hyena's box comes down no farther: a good part of it would lie behind the right board.</summary>
        const double YardBox = 283;
        /// <summary>Nor does the middle of the hare's stamp: here the biggest one is seen whole between the boards. But onto a head he goes wherever that is. With his bell he
        /// comes down nearer still, and it tips over 60 px beyond this: between the two it needs some way to run.</summary>
        double YardStamp => Stands.Leap?.on != null ? 230 : Stands.Arm != 1 ? 120 : Bells.Exists(b => !b.Over) ? 190 : 90;
        /// <summary>Where the four of his round block come down, one after the other along what is seen of the road: the first ones on those who stand there, the last ones on whoever runs up.
        /// And the two little ones, a little nearer to us than he does: his great stamp alone is as wide as the road is seen here, and beside it they would be behind the boards.</summary>
        const double FourFrom = 30, FourApart = 66, LittleLeft = 20, LittleRight = 225, LittleNearer = 34;
        /// <summary>So far behind him Ranger's arrows come from (Partner): beyond the left edge of the picture.</summary>
        const double ArrowsFrom = 470;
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
            ClearMosquito();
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
            // The hare comes down in their middle: the nearer they stand, the more of his stamp is seen.
            double near = room;
            room = kind == Stone ? 36 : kind == Fire && arm == 1 ? 50 : kind == Hyena && arm == 1 ? 0 : kind == Hare ? 30 : 60;
            // (Who stands nearer, before the weapon he had until now, makes room.)
            foreach (var f in Foes) f.gives = same && (room > near || room == near && f.gives);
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
            Stands.press = ++presses;
            Skill(Stands, size);
            // (The hare's round block goes from place to place along what is seen of the road.)
            var leap = Stands.Leap;
            if (size != Round || leap?.all == null) return;
            for (int i = 0; i < leap.all.Length; i++) leap.all[i].x = Line + FourFrom + FourApart * i;
            leap.X1 = leap.all[0].x;
        }

        /// <summary>Whose blocks go off here beside this hero's, because without them he is nothing: Ranger's wake the hare and pull at the llama's thread, Frost's hold them still for the
        /// mosquito; and with a weapon that is made for two (RoadFinds.cs) the other one's. -1: nobody's.</summary>
        public static int PartnerOf(int kind, int arm) => RoadFinds.Of(kind, arm) is RoadFind f ? f.With : kind == Hare || kind == Llama ? Bow : kind == Mosquito ? Frost : -1;

        /// <summary>So many joined blocks of the other one's go off (PartnerOf).</summary>
        public void Partner(int size)
        {
            var h = Stands == null ? null : Heroes.Find(o => o.Kind == PartnerOf(Stands.Kind, Stands.Arm));
            if (h == null) return;
            if (Time >= cast + Next) cast = Time;
            Lends(h, size, true);
        }

        /// <summary>Who goes along with that one here, with the llama's scarf round the two of them.</summary>
        RoadUnit Second(RoadUnit h) => Heroes.Find(o => o.Kind == (h.Kind == Fire ? Bow : Fire));

        /// <summary>Somebody else's block. He is not to be seen: for this one moment he stands where the one of this page does. `pressed`: it is a press like any in a fight (Play), whom it
        /// is about and whom it wakes with it. Only what he shoots comes from farther off.</summary>
        void Lends(RoadUnit h, int size, bool pressed)
        {
            h.Down = false;
            h.X = Stands.X;
            h.Arm = h.Pick = h.Fork = h.Steps = 0;
            h.Might = h.Kit.Might * RoadGains.Power(Stands.Steps);
            int were = Shots.Count;
            if (pressed)
            {
                Row.Clear();
                for (int i = 0; i < size; i++) Row.Add(new RoadBlock { Id = ids++, Seat = h.Seat });
                Play(Row[0].Id);
            }
            else
            {
                h.press = ++presses;
                Skill(h, size);
            }
            for (int i = were; i < Shots.Count; i++)
            {
                var s = Shots[i];
                // (What a plant of Thorn's spits comes from the plant.)
                if (s.Look == RoadLook.Pepper) continue;
                double from = Stands.X - ArrowsFrom;
                s.Time += (s.X0 - from) / 3400;
                s.X0 = s.X = from;
            }
            h.Down = true;
            h.Doing = RoadAct.None;
        }

        /// <summary>The big one draws back and its ring closes. False: nobody is there to do it.</summary>
        public bool Rears()
        {
            var f = Foes.Find(o => !o.Down && o.Of.HeavyEvery > 0 && o.Air <= 0 && o.Ice <= 0 && o.Rolls <= 0 && !o.Walking && o.Doing == RoadAct.None && !Busy(o) && o.Fooled <= 0 && o.Hooded <= 0 && o.Trip <= 0);
            if (f == null || Closing != null) return false;
            // (Ranger's arrow that breaks this ring is not to fell it: the hare is to come down on its head.)
            if (Stands.Kind == Hare) f.Hp = Math.Max(f.Hp, f.MaxHp * .3);
            Rear(f, f.Of.HeavyWind);
            f.HeavyIn = 1e9;
            return true;
        }

        /// <summary>The small ones who stand there are as tough as in the later fights: one arrow of another one's does not fell them. (Where it is about how they lie on their noses, or about the
        /// second block that pulls at the llama's thread.)</summary>
        public void Stout()
        {
            foreach (var f in Foes) if (!f.Down && f.Of.Small) f.Hp = f.MaxHp = Math.Round(2 * f.Of.Hp * RoadGains.Power(Stands.Steps));
        }

        /// <summary>So many small ones come running now, for what waits on the road for them; never more than two crowds stand there.</summary>
        public void Come(int many)
        {
            cast = Time;
            int small = Foes.FindAll(f => !f.Down && f.Of.Small).Count + aloft.FindAll(o => !o.doomed).Count + Belled;
            Calls(RoadKits.Sprout, Math.Min(many, Math.Max(0, 2 * Fills - small)), false);
        }

        /// <summary>How many small ones stand before him, and whether a big one does, all in their places: he can show something. The hare has to be home and asleep again, and
        /// nothing of his about any more; and nobody pulls at the llama's thread.</summary>
        public bool Ready(int small)
        {
            if (Thread != null && (Thread.tugs.Count > 0 || Thread.Great > 0) || drags.Count > 0) return false;
            if (Stands?.Kind == Hare && (Stands.Ears > 0 || Bells.Count > 0 || Littles.Count > 0 || Shots.Count > 0) || Flurries.Count > 0) return false;
            bool big = false;
            foreach (var f in Foes)
            {
                if (f.Down || f.Air > 0 || f.Rolls > 0 || f.hook != null || f.Daze > 0 || Busy(f) || f.Fooled > 0 || f.Flat > 0 || f.Hooded > 0 || f.Trip > 0) continue;
                if (f.Of.Small) { if (!f.Walking) small--; }
                else big |= !f.Walking && f.Ice <= 0;
            }
            return big && small <= 0;
        }

        /// <summary>All of them stand there at once: the page opens. (The others before the hare come running then.)</summary>
        public void Full()
        {
            Brawls.Clear();
            ClearBells();
            ClearLlama();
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
            // The hare's two little ones, as soon as they have set out; and his bell, which would run on the spot where it may go no farther.
            bool second = false;
            foreach (var l in Littles)
            {
                if (l.Landed || l.Z1 > 0) continue;
                (l.X1, l.Z1) = (Line + (second ? LittleRight : LittleLeft), LittleNearer);
                second = true;
            }
            foreach (var b in Bells) if (!b.Over && b.Under.Count > 0 && b.X >= Line + YardStamp + 60 - 1e-6) b.Time = Math.Min(b.Time, b.T);
            // (Nor while Fire's dead still set off the next ones: with new ones all the time that would never end.)
            if (Stands == null || Time < cast + Next || pops.Count > 0) return;
            int small = aloft.FindAll(o => !o.doomed).Count + Belled;
            bool big = false;
            foreach (var f in Foes)
            {
                if (f.Down) continue;
                if (f.Of.Small) small++; else big = true;
            }
            // (The pan takes some of them away with every block: before it there are always all of them. And before the hare, the mosquito and the llama.)
            if (small <= (Always ? Fills - 1 : Left)) Calls(RoadKits.Sprout, Fills - small, false);
            if (!big) Calls(RoadKits.Mossling, 1, false);
        }

        void Calls(int kind, int many, bool there)
        {
            var k = RoadKits.Foes[kind];
            bool big = k.HeavyEvery > 0;
            // (Before the mosquito and the llama they grow with him: alone he fells one with a block or none, and all of them once somebody helps, on every level.)
            double strong = big ? 1.6 * RoadGains.Power(Stands != null ? Stands.Steps : 0) : Stands?.Kind == Mosquito || Stands?.Kind == Llama ? RoadGains.Power(Stands.Steps) : 1;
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
