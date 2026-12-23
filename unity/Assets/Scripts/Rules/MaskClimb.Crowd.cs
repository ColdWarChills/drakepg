using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The crowd (2026-12-22, his "maybe there should be way more enemies coming from further away"). Between the monsters
    // that stand and fight, small ones come in packs, three abreast, a whole pack on one side.
    //  - Any one block fells a small one, in every climb and at every depth, and one strike of a shot is one monster or one
    //    whole pack: a single takes a pack, a piece that goes through three takes three, a big one clears the road.
    //  - They never stop and never wait for a turn: one that reaches the masks leaps at the nearest, bumps it for a little
    //    and is gone. A ward (or Shell's guard) throws them off and is not spent on them.
    //  - They take no place at the masks and pass the ones that stand there. They cannot be lifted, and a big body thrown
    //    back goes right through them.
    //  - They count as monsters of the floor, and nothing comes of their fall: no soul, no burst, no shards, no block for a
    //    Necromancer who leads. Whatever goes for "the leader" (a single's lift, Frost's stop, a bolt, a helper) goes for
    //    the nearest bigger one. One that got through was not felled at all.
    // Setup climbs only, and not on a first climb's lesson floor.
    public sealed partial class MaskClimb
    {
        /// <summary>The small ones' own numbers for `Foe.Source`, after the Spire's thirty floors.</summary>
        public const int Sprout = 101, Toadstool = 102, Tadpole = 103, Puff = 104, Ember = 105, Snowball = 106;
        /// <summary>A pack walks this many abreast.</summary>
        public const int Abreast = 3;
        // Packs a wave and small ones a pack, by floor.
        internal static int[] PacksPerWave = { 6, 6, 6, 6 }, PackSize = { 7, 8, 8, 8 };
        /// <summary>So many times as many packs (for the bots' trials).</summary>
        internal static float PackTimes = 1;
        // More in a pack, by climb.
        internal static int[] PackMore = { 0, 2, 4 };
        // Seconds between two packs of a wave setting off: a march of its own beside the bigger ones' (WaveGap).
        internal static float PackGap = .8f;
        double lastPack = -9;
        // The march closes up while fewer small ones than this are on the roads, so whoever clears them fast meets as many.
        internal static int RoadFull = 70;
        internal static float PackHurry = 1;
        // The beat of the wave now setting off. A floor's last wave spreads its packs over as long as its bigger ones take
        // and one beat more: a floor ends on a pack, not on one last walker.
        float packBeat = 1.1f;
        void BeatOf(FloorPlan p, int wave)
        {
            packBeat = PackGap;
            if (Steady || wave < Waves || p.File == null) return;
            int packs = 0, others = 0;
            for (int i = p.Start[wave - 1]; i < p.Start[wave]; i++)
                if (p.File[i] == 0) packs++;
                else if (p.File[i] < 0) others++;
            if (packs > 0) packBeat = Math.Max(PackGap, WaveGap * others / packs);
        }
        // In climb 1 the packs wait where the light ends while so many small ones are in it: a slow hand is never buried, and
        // whoever clears the light has the next ones there at once.
        internal static int EaseCrowd = 22;
        bool Holds(int lit) => Steady && Eased && lit >= EaseCrowd;
        // Where this small one waits: they stand scattered over the first stretch of the dark.
        static float HoldAt(Foe e) => Edge + e.Id * 37 % 330;
        int LitSmall()
        {
            int n = 0;
            foreach (var e in Pack) if (e.Small && e.Hp > 0 && e.Delay <= 0 && e.Visible) n++;
            return n;
        }
        // A steady crowd (2026-12-23, the second critic's "shots into nothing"): before, each floor's packs came in one lump and
        // then one by one, and for a careful hand nobody was in the light for a third of climb 1's floors 2 and 3. Now the packs
        // pour whenever fewer small ones than this are out on the road, by climb, up to the floor's last pack.
        // Off again the same day (his "waves are short and quick"): whoever killed quickly had the whole wave poured out at once.
        internal static bool SteadyCrowd = false;
        bool Steady => SteadyCrowd && Jumps && !LessonFloor;
        internal static int[] RoadKeep = { 60, 60, 70 };
        internal static float PourHurry = 8;
        internal static int LastPacks = 2, LastBig = 4;
        /// <summary>No pack of the waves lined up so far still waits to set off.</summary>
        bool AllOut()
        {
            foreach (var e in Pack) if (e.Small && e.Hp > 0 && e.Delay > 0) return false;
            return true;
        }
        /// <summary>How fast the packs still to come run down their wait.</summary>
        float Hurry()
        {
            if (Steady)
            {
                int there = 0, packs = 0, big = 0;
                foreach (var e in Pack)
                    if (e.Hp <= 0) continue;
                    else if (e.Delay > 0) { if (!e.Small) big++; else if (e.File == 0) packs++; }
                    else if (e.Small) there++;
                // The floor's last packs come with its last bigger one: a floor ends on a crowd, not on one last walker.
                if (lined == Waves && packs <= Math.Min(big, LastPacks)) return 0;
                return there < RoadKeep[Setup.Tier - 1] ? PourHurry : Eased ? 0 : 1;
            }
            if (Jumps && Eased)
            {
                int lit = 0;
                foreach (var e in Pack) if (e.Small && e.Hp > 0 && e.Visible) lit++;
                if (lit >= EaseCrowd) return 0;
            }
            if (lined == Waves) return 1;
            int n = 0;
            foreach (var e in Pack) if (e.Small && e.Hp > 0 && e.Delay <= 0) n++;
            return n < RoadFull ? PackHurry : 1;
        }
        // The bigger ones close up too: while fewer of them than this are out, by climb, the next one's wait runs down so much
        // faster. Not the boss's escort, which leaves the boss alone for a while.
        internal static int[] BigKeep = { 2, 4, 5 };
        internal static float BigHurry = 5;
        float HurryBig()
        {
            if (!Steady || Floor == Last && lined == Waves) return 1;
            int there = 0;
            foreach (var e in Pack) if (!e.Small && e.Hp > 0 && e.Delay <= 0) there++;
            return there < BigKeep[Setup.Tier - 1] + (lined == Waves ? LastBig : 0) ? BigHurry : 1;
        }
        // A small one's health (any one hit fells it: a leaping shot is a string of falls), and what its bump costs a mask, by climb.
        internal static int SmallHp = 12;
        internal static float[] SmallHit = { 1, 1, 1 };
        // How many small ones a shot goes through for one of its strikes: a whole pack.
        internal static int SmallPerHit = 6;
        /// <summary>The most small ones one strike takes.</summary>
        public static int PackStrike => SmallPerHit;
        /// <summary>One more struck: false when the shot is spent. `nicks`: small ones since its last whole strike.</summary>
        static bool GoesOn(Foe e, ref int left, ref int nicks)
        {
            if (!e.Small || Jumping) left--;
            else if (++nicks >= SmallPerHit) { nicks = 0; left--; }
            return left > 0;
        }
        // How much quicker than a plain monster a pack scurries.
        internal static float SmallPace = 1.22f;

        // --- The march in the dark ---
        // The light of the masks reaches as far as they do: to Edge - 40. Behind it lies a dark stretch of road up to the
        // gate, and everything walks it in full sight before it can be struck. So however fast they fall there is always a
        // crowd on its way, and where the light ends is where the fight begins.
        /// <summary>How long the dark stretch is, in lane px; a first climb's lesson floor has a short one.</summary>
        public static float March { get; internal set; } = 900;
        const float LessonMarch = 200;
        // Where the first of a climb's opening wave is met; on every later floor the first is about to step into the light.
        internal static float OpenAt = 800, OpenLater = 1050;

        // They pour out of the gate and press on slowly once they are in the light (2026-12-23): so the crowd masses in the
        // middle of the stage, where it is seen and struck, and not in a string at the gate.
        // One pace all the way again since his "monsters should come from further away" (2026-12-23): at five times their pace
        // they were through the far half of the road in two seconds, so nobody was ever seen coming.
        internal static float PourPace = 1, PressPace = 1, PourFrom = 1350, PressFrom = 950;
        float Stride(float x) => !Jumps || LessonFloor ? 1 : x >= PourFrom ? PourPace : x <= PressFrom ? PressPace * wind :
            PressPace * wind + (PourPace - PressPace * wind) * (x - PressFrom) / (PourFrom - PressFrom);
        // The headwind (2026-12-23): while nobody is near the masks the crowd presses on quicker and quicker, up to so many times
        // its pace, and it eases off once somebody is there. So a quick hand has as much at the masks as a slow one, and the
        // front stands where it is seen.
        internal static float[] WindMost = { 1, 1, 1 };
        internal static float WindRise = .15f, WindFall = .6f, WindNear = 640;
        float wind = 1;
        void StepWind(float dt)
        {
            if (!Steady) { wind = 1; return; }
            bool near = false;
            foreach (var e in Pack) if (e.Hp > 0 && e.Delay <= 0 && e.X < WindNear) { near = true; break; }
            wind = near ? Math.Max(1, wind - WindFall * dt) : Math.Min(WindMost[Setup.Tier - 1], wind + WindRise * dt);
        }
        /// <summary>Seconds from lane x `from` down to `to` at that walking speed.</summary>
        float Travel(float from, float to, float speed)
        {
            if (from <= to) return 0;
            if (!Jumps || LessonFloor) return (from - to) / speed;
            float time = 0;
            for (float x = from; x > to;)
            {
                float step = Math.Min(20, x - to);
                time += step / (speed * Stride(x - step * .5f));
                x -= step;
            }
            return time;
        }

        /// <summary>A floor opens on a crowd that is already on its way: its first wave, spawned from Pack[from] on, has walked
        /// as if it had set off a while ago.</summary>
        void OpenOnTheMarch(int from)
        {
            float quick = 1;
            for (int i = from; i < Pack.Count; i++) quick = Math.Max(quick, Pack[i].Speed);
            float ago = Travel(EnterFrom, Floor == 1 ? OpenAt : OpenLater, quick);
            for (int i = from; i < Pack.Count; i++)
            {
                var e = Pack[i];
                float ran = ago - e.Delay;
                if (ran > 0) { for (float t = 0; t < ran; t += .02f) e.X -= Math.Min(.02f, ran - t) * e.Speed * Stride(e.X); e.Delay = 0; }
                else e.Delay = -ran;
            }
            lastSetOff -= ago;
            lastArrival -= ago;
            lastPack -= ago;
        }
        // Lane px between two rows of a pack, and between two abreast (so a shot meets them one by one).
        const float RowGap = 58, FileGap = 13;
        /// <summary>Where a small one leaves the road for its leap at a mask (the screen draws the leap from here to Front).</summary>
        public const float LeapFrom = Front + 130;
        static readonly string[] SmallNames = { "sprout", "toadstool", "tadpole", "puff", "ember", "snowball" };
        /// <summary>A small one's name for the play record (null: not one of them).</summary>
        public static string SmallName(int source) => source >= Sprout && source <= Snowball ? SmallNames[source - Sprout] : null;

        /// <summary>Small ones that got through to a mask in this climb, and those felled on the way.</summary>
        public int Bumps { get; private set; }
        public int SmallFelled { get; private set; }

        /// <summary>The small ones that live where this floor is fought.</summary>
        int SmallOf(int floor, int pack)
        {
            int t = Setup.Tier;
            if (t == 2) return pack % 3 == 1 ? Tadpole : Puff;
            if (t == 3) return pack % 3 == 1 ? Ember : Snowball;
            return floor == 3 ? pack % 3 == 1 ? Toadstool : Tadpole : pack % 2 == 1 ? Toadstool : Sprout;
        }

        // Puts the packs between a planned floor's monsters: the wave's leader first, then a pack after each share of the rest.
        // The draws are done by now, so every other monster is the one it was.
        void AddPacks(FloorPlan p, int floor, ClimbTwist twist)
        {
            int packs = (int)Math.Round(PacksPerWave[floor - 1] * PackTimes) + (twist == ClimbTwist.Swarm ? 1 : 0), size = PackSize[floor - 1] + PackMore[Setup.Tier - 1];
            if (packs <= 0 || size <= 0) return;
            var source = new List<int>();
            var role = new List<byte>();
            var file = new List<int>();
            var armor = new List<bool>();
            var start = new int[Waves + 1];
            for (int w = 0, nth = 0; w < Waves; w++)
            {
                start[w] = source.Count;
                int s = p.Start[w], n = p.Start[w + 1] - s, put = 0;
                for (int i = 0; i < n; i++)
                {
                    source.Add(p.Source[s + i]);
                    role.Add(p.Role[s + i]);
                    file.Add(-1);
                    armor.Add(p.Armor != null && p.Armor[s + i]);
                    while (put < packs && put * n <= i * packs)
                    {
                        int kind = SmallOf(floor, nth++);
                        put++;
                        for (int k = 0; k < size; k++) { source.Add(kind); role.Add(Small); file.Add(k); armor.Add(false); }
                    }
                }
            }
            start[Waves] = source.Count;
            p.Source = source.ToArray();
            p.Role = role.ToArray();
            p.File = file.ToArray();
            p.Start = start;
            if (p.Armor != null) p.Armor = armor.ToArray();
        }

        /// <summary>What is left of the waves before `end` (an Id), a small one counting a third of another.</summary>
        float Weight(int end)
        {
            int n = 0;
            foreach (var e in Pack) if (e.Id < end) n += e.Small ? 1 : 3;
            return n / 3f;
        }

        /// <summary>What one small one's bump costs a mask.</summary>
        int BumpDamage => unhurt ? 0 : Math.Max(1, (int)Math.Round(SmallHit[Setup.Tier - 1] * ClimbGrowth.DepthHit(Depth) * RunHard));

        // A small one is at the masks: it leaps at the one it goes for and is gone.
        void Bump(Foe e)
        {
            if (e.Target < 0 || Broken(e.Target)) e.Target = Aim(e);
            e.LastHit = e.Target;
            e.Through = true;
            e.Hp = 0;
            bool off = GuardAt >= 0 || Wards[e.Target] > 0;
            int damage = off ? 0 : BumpDamage;
            Events.Add((Effect.Bumped, e, damage));
            if (off) return;
            Bumps++;
            Struck(e.Target);
            for (int left = damage; left > 0 && Health > 0;)
            {
                int k = e.Target, take = Math.Min(left, Masks[k]);
                Masks[k] -= take;
                left -= take;
                if (Masks[k] == 0) { charging = false; BreakMask(k, e); e.Target = Aim(e); }
            }
        }

        // --- One road a cast ---
        // More than one road (2026-12-22, his "everything is still all over the place"): a cast goes down one of them, the
        // one where the nearest monster stands that it can strike, and meets only the monsters there. So do its bolts, and
        // what a death spreads stays on its own road. The big block and Domino are for everyone, as they say.

        /// <summary>They are on the same road (always, where there is only one).</summary>
        bool SameRoad(Foe a, Foe b) => !TwoSided || Group(a) == Group(b);
        bool OnRoad(int road, Foe e) => !TwoSided || road < 0 || Group(e) == road;

        // The road of a shot that sets off later (a soul's, an echo): chosen as it leaves.
        const int LateRoad = -2;
        /// <summary>This shot can meet this monster on its way (the screen draws its path by it).</summary>
        public bool Meets(Shot s, Foe e) => s.Only != null ? e == s.Only : OnRoad(s.Road, e) && Strikable(e, s.Skip, e.X, e.Airborne);

        /// <summary>The road an unaimed cast goes down now (RoadOf), -1 when nobody is there to choose it.</summary>
        public int RoadNow(Foe skip = null)
        {
            if (!TwoSided) return -1;
            Foe near = null;
            foreach (var e in Pack)
            {
                if (Strikable(e, skip, e.X, e.Airborne)) return Group(e);
                if (near == null && e.Hp > 0 && e != skip && !e.Airborne) near = e;
            }
            return near != null ? Group(near) : -1;
        }

        // --- The boss falls, and the crowd with it ---
        // A climb ends with its boss: whoever is still on the roads falls too, from where it stood up to the gate, in less
        // than a second (without it a quick kill left a trickle of stragglers to wait for). Nothing comes of those falls.
        const float RoutSpeed = 2600;
        // How far up the lanes the fall has run (0: the boss stands).
        float rout;
        void StepRout(float dt)
        {
            if (rout <= 0) return;
            rout += RoutSpeed * dt;
            foreach (var e in Pack)
                if (e.Hp > 0 && (e.Delay > 0 || e.X <= rout)) { e.Hp = 0; e.Routed = true; }
        }

        /// <summary>The nearest monster that is not a small one: a single lifts it, Frost stops it.</summary>
        public Foe Leader
        {
            get
            {
                if (Break > 0) return null;
                foreach (var e in Pack) if (!e.Small) return e;
                return null;
            }
        }

        // The nearest and the farthest a bolt can strike on this road, the bigger ones first (-1: nobody).
        int BoltEnd(int road, bool far)
        {
            int at = -1;
            for (int j = 0; j < Pack.Count; j++)
            {
                var e = Pack[j];
                if (!Open(e) || !OnRoad(road, e) || at >= 0 && (e.Small ? !far || !Pack[at].Small : !far && !Pack[at].Small)) continue;
                at = j;
            }
            return at;
        }

        /// <summary>The monster a single threw up, while it hangs in the air (null: none).</summary>
        public Foe Aloft
        {
            get
            {
                foreach (var e in Pack) if (e.Hp > 0 && e.Airborne && !e.Aimed) return e;
                return null;
            }
        }

        /// <summary>The monster in the air that a group cast now would smash (null: none hangs at its height).</summary>
        Foe AtCrest(Foe lead)
        {
            if (plans == null) return lead != null && lead.AtCrest ? lead : null;
            foreach (var e in Pack) if (e.Hp > 0 && e.AtCrest) return e;
            return null;
        }
    }
}
