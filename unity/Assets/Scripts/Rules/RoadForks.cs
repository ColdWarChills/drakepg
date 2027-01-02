using System;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>A hero: which of the two cards of his seventh level he wears, 0 none (RoadGains.Forks).</summary>
        public int Fork;
        /// <summary>A big one: seconds it still burns on after a single block of Fire's.</summary>
        public double Embers;
        internal double emberAt, emberPower;
        internal int emberBy;
        /// <summary>Frozen as its ring was broken: the ice a line leaves on it lasts as long.</summary>
        internal bool deep;
        /// <summary>Seconds two or three joined arrows still hold it where it stands.</summary>
        public double Nailed;
    }

    /// <summary>
    /// The two cards of a hero's seventh level (2026-12-25, his "add the progression, the climb, make it a full game experience"): a second choice beside the
    /// one of the third (RoadPicks.cs), worn at the same time, as free to change. Again one pays for a single block or the right moment, the other for joined
    /// ones, both with either weapon:
    ///  - Stone: a heavy blow he stops shakes the road, all of them lose their feet / after two or three joined a second, smaller wall comes up.
    ///  - Ram: whom he fells gives him health / two and three joined run a second time, a size smaller.
    ///  - Frost: whose ring he breaks stands frozen for long / after two or three joined whoever bites freezes, and hurts nobody.
    ///  - Fire: a big one struck by a single block burns on / the dead of two and three joined burst much farther.
    ///  - Thorn: whoever is nearly down gets three times as much / after two or three joined all three strike twice as fast by themselves.
    ///  - Ranger: whose ring he breaks falls on the ones round him / two and three joined nail them down.
    ///  - The hyena: whoever he fools strikes its own three times / after two and three joined big ones beat along as well (both in RoadFace.cs).
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>Stone: how hard the road shakes them. Seconds until the second wall comes up behind the first.</summary>
        const double QuakeHits = 3, SecondIn = .14;
        /// <summary>Ram: the part of his health each one he fells gives him, at most so many of them at once.</summary>
        const double FedPart = .04;
        const int FedMost = 6;
        /// <summary>Frost: seconds whoever drew back stands frozen; seconds whoever bites freezes after two and three joined, and how long he does then.</summary>
        public const double DeepTime = 3.5;
        static readonly double[] SkinTime = { 0, 3.5, 5 };
        const double SkinIce = 1.4;
        /// <summary>Fire: seconds a big one burns on, how hard each half second; how far the dead of joined blocks burst.</summary>
        public const double EmberTime = 4;
        const double EmberEvery = .5, EmberHits = .65, WildWide = 80;
        /// <summary>Thorn: under this part of his health he gets so many times as much; seconds they strike twice as fast after two and three joined.</summary>
        const double NearlyDown = .35;
        public const int RescueTimes = 3;
        static readonly double[] SapTime = { 0, 3.5, 5 };
        /// <summary>Ranger: how far round him the one who falls hits the others, how hard; seconds they are nailed down.</summary>
        const double ToppleFar = 90, ToppleHits = 6, NailTime = 2;

        /// <summary>Seconds left in which whoever bites freezes; in which the three strike twice as fast.</summary>
        public double Skin { get; private set; }
        public double Sap { get; private set; }

        /// <summary>What two and three joined give with it, seconds.</summary>
        public static double Skins(int size) => SkinTime[Math.Min(size, 3) - 1];
        public static double Saps(int size) => SapTime[Math.Min(size, 3) - 1];

        // The second wall: how big, and when it comes up (under 0: not known yet, the first one still stands). Ram's fallen, until they are counted.
        int second, fed;
        double secondAt = -1, fedAt;

        void ClearForks()
        {
            second = fed = 0;
            secondAt = -1;
            Skin = Sap = 0;
            foreach (var f in Foes) { f.Embers = f.Nailed = 0; f.deep = false; }
        }

        /// <summary>A block of his goes off: what his second card makes of it.</summary>
        void Forks(RoadUnit h, int size)
        {
            if (h.Fork != 2 || size < 2 || size >= Round) return;
            if (h.Kind == Stone) { second = size - 1; secondAt = -1; }
            else if (h.Kind == Ram) again.Add((Time + (h.Arm == 1 ? .5 : RamTime[size - 1]) + .02, h.Seat, size - 1));
            else if (h.Kind == Frost)
            {
                Skin = Math.Max(Skin, SkinTime[size - 1]);
                Events.Add(new RoadEvent(RoadCue.Skin, h.Id, h.X, size, Skin, h.Seat));
            }
            else if (h.Kind == Thorn)
            {
                Sap = Math.Max(Sap, SapTime[size - 1]);
                Events.Add(new RoadEvent(RoadCue.Sap, h.Id, h.X, size, Sap, h.Seat));
            }
        }

        void StepForks(double dt)
        {
            Skin = Math.Max(0, Skin - dt);
            Sap = Math.Max(0, Sap - dt);
            if (Won || Lost) return;
            // The first wall has ended, by its time or under a blow. (One pressed while it was on its way: behind that one.)
            if (Wall > 0) secondAt = -1;
            if (second > 0 && Wall <= 0 && !rolls)
            {
                var h = Heroes[wallSeat];
                if (h.Down || h.Kind != Stone) second = 0;
                else if (secondAt < 0) secondAt = Time + SecondIn;
                else if (Time >= secondAt)
                {
                    WallSize = second;
                    wall = Wall = WallTime[second - 1];
                    waits = Closing;
                    alone = false;
                    Events.Add(new RoadEvent(RoadCue.Second, h.Id, Line, second, by: wallSeat));
                    if (h.Arm != 1)
                    {
                        var near = Within(ShoveFar[second - 1]);
                        foreach (var f in near) Throw(f, ShoveUp[second - 1], 60 + 50 * second, h.Seat);
                        Yanks(near, ShoveUp[second - 1], 60 + 50 * second, h.Seat);
                    }
                    second = 0;
                    secondAt = -1;
                }
            }
            if (fed > 0 && Time >= fedAt)
            {
                var h = Heroes.Find(o => o.Kind == Ram);
                double got = Math.Min(h.MaxHp - h.Hp, h.MaxHp * FedPart * Math.Min(fed, FedMost));
                fed = 0;
                if (!h.Down && got >= .5)
                {
                    h.Hp += got;
                    h.Healed += got;
                    Events.Add(new RoadEvent(RoadCue.Healed, h.Id, h.X, 1, got, h.Seat));
                }
            }
            for (int i = 0; i < Foes.Count; i++)
            {
                var f = Foes[i];
                if (f.Down || f.Embers <= 0) continue;
                f.Embers -= dt;
                if (Time < f.emberAt) continue;
                f.emberAt = Time + EmberEvery;
                Hurt(f, f.emberPower, f.emberBy, 0, burns: true);
            }
        }

        // --- Stone ---

        /// <summary>He stopped a heavy blow whole: the road shakes, and all of them lose their feet. The striker has had his own.</summary>
        void Quake(RoadUnit from)
        {
            var h = Heroes[wallSeat];
            if (h.Kind != Stone || h.Fork != 1 || h.Down) return;
            Events.Add(new RoadEvent(RoadCue.Quake, h.Id, Line + 40, 3, Sight, h.Seat));
            foreach (var f in Seen())
            {
                if (f == from || f.Of.Boss || f.Rolls > 0) continue;
                Hurt(f, h.Might * QuakeHits, h.Seat, 1);
                if (!f.Down) Throw(f, .6, 90);
            }
        }

        // --- Ram ---

        void Feeds(RoadUnit f, int by)
        {
            if (!f.Foe || by < 0 || Heroes[by].Kind != Ram || Heroes[by].Fork != 1) return;
            if (fed++ == 0) fedAt = Time + .12;
        }

        // --- Fire ---

        /// <summary>How far one that died in a block of Fire's this big bursts.</summary>
        double PopFar(int size) => size > 1 && size < Round && Heroes.Exists(h => h.Kind == Fire && h.Fork == 2) ? WildWide : PopWide;

        void Smoulders(RoadUnit f, int by, int size)
        {
            // (What the chilli plants spit is no block of his: RoadChilli.cs.)
            if (peppers || size != 1 || by < 0 || !f.Foe || f.Of.Small || Heroes[by].Kind != Fire || Heroes[by].Fork != 1) return;
            if (f.Embers <= 0) f.emberAt = Time + EmberEvery;
            f.Embers = EmberTime;
            f.emberBy = by;
            f.emberPower = Heroes[by].Might * EmberHits;
        }

        // --- Thorn ---

        /// <summary>What a block of his this big gives this one: three times as much to whoever is nearly down, if he wears that card.</summary>
        double Gives(RoadUnit h, RoadUnit to, int size) => Heals(size, h.Might) * (h.Fork == 1 && to.Hp < to.MaxHp * NearlyDown ? RescueTimes : 1);

        /// <summary>The seed bag heals nobody, with that card whoever is nearly down all the same.</summary>
        void Rescue(RoadUnit h, int size)
        {
            if (h.Fork != 1) return;
            foreach (var o in Heroes)
            {
                if (o.Down || o.Hp >= o.MaxHp * NearlyDown) continue;
                double got = Math.Min(o.MaxHp - o.Hp, Gives(h, o, size));
                o.Hp += got;
                h.Healed += got;
                Events.Add(new RoadEvent(RoadCue.Healed, o.Id, o.X, size, got, h.Seat));
            }
        }

        // --- Ranger ---

        /// <summary>His ring is broken, and he comes down on whoever stands round him. A giant does not fall.</summary>
        void Topple(RoadUnit f, int by)
        {
            var h = Heroes[by];
            if (h.Kind != Bow || h.Fork != 1 || f.Of.Boss) return;
            double far = f.Wide + ToppleFar;
            Events.Add(new RoadEvent(RoadCue.Toppled, f.Id, f.X, 2, far, by));
            foreach (var o in Foes.FindAll(o => o != f && !o.Down && o.Rolls <= 0 && !o.Swung && Between(o, f) - o.Wide <= far))
            {
                Hurt(o, h.Might * ToppleHits, by, 2);
                if (!o.Down && !o.Of.Boss) Throw(o, .45, 60);
            }
        }

        /// <summary>Two or three joined struck him: he can neither walk nor strike for a while. A giant tears loose at once, and whoever has something of his own
        /// to do just then (he rolls back over his crowd, or his helmet sits back to front) does it.</summary>
        void Nail(RoadUnit f, int by, int size)
        {
            var h = Heroes[by];
            if (h.Kind != Bow || h.Fork != 2 || size < 2 || size >= Round || f.Down || f.doomed || f.Of.Boss || f.Big && !f.Struck || f.Rolls > 0 || f.Wrong > 0) return;
            if (f.Nailed <= 0) Events.Add(new RoadEvent(RoadCue.Nailed, f.Id, f.X, size, by: by));
            f.Nailed = NailTime;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
        }
    }
}
