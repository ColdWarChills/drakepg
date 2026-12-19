using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // One session only. The climb never constructs a campaign Battle, reads a save or pays campaign rewards.
    public sealed class MaskClimb
    {
        public const int Bow = 0, Fire = 1, Dead = 2, Slots = 9, Last = 4;
        public const float MaxFocus = 3, GuardTime = .65f, GuardRest = 3.2f, Windup = 1.45f;
        public const float HandX = 270, Front = 420, Edge = 1600;
        public const int Waves = 3;
        public const float Entrance = .55f;
        public const float RushFrom = 975, RushTravel = 1.2f, RushWindow = .44f;
        public const float Perfect = .64f;
        public static float RushX(float u) => RushFrom - (RushFrom-Front)*u*u*(2-u);
        public static float Gate => RushX(1-RushWindow/RushTravel);
        const float Gravity = 1050, CrestSpeed = 230;
        const int TickRate = 600;
        const float TickDuration = 1f/TickRate;
        public enum Phase { Waiting, Fighting, Choosing, Won, Lost }
        public Phase State { get; private set; }
        public readonly int[] Levels = { 1, 1, 1 };
        public int Floor { get; private set; }
        // Each mask has its own health. Monsters hit the masks; a broken mask sends no blocks until the next floor.
        public const int MaskFull = 34, MaxHealth = 3*MaskFull, Mend = 10;
        public readonly int[] Masks = { MaskFull, MaskFull, MaskFull };
        public int Health => Masks[Bow] + Masks[Fire] + Masks[Dead];
        public bool Broken(int kind) => Masks[kind] <= 0;
        public int Total => roster.Length;
        public int Kills { get; private set; }
        public int Joined { get; private set; }
        public int Parries { get; private set; }
        public int Smashes { get; private set; }
        public int Reversals { get; private set; }
        public int Wave { get; private set; }
        public float Break { get; private set; }
        public float Focus { get; private set; }
        public float Guard { get; private set; }
        public float Rest { get; private set; }
        public float Time => (float)elapsed;
        public bool Slowing { get; private set; }
        public struct Tile
        {
            public int Kind, Gift;
            public Tile(int kind) { Kind = kind; Gift = 0; }
        }

        public sealed class Foe
        {
            public int Id, Source, Hp, Full;
            // The mask this monster goes for, kept until that mask breaks. LastHit is the mask its last swing met.
            public int Target = -1, LastHit = -1;
            public bool Boss, Cursed, Counter, Airborne, Aimed, Rushing;
            public Ally Raised;
            public int Impact, Chain;
            public float LiftRest, HitStop;
            public float X, Speed, Mass, Velocity, Height, Lift, Burn, Tick, Winding, Recover;
            public bool Visible => X < Edge - 40;
            public float LaunchSpeed;
            public float Apex => LaunchSpeed * LaunchSpeed / (2 * Gravity);
            public float Flight => Airborne ? .5f - Lift / (2 * LaunchSpeed) : 0;
            public float CrestStart => Airborne ? .5f - CrestSpeed / (2 * LaunchSpeed) : 0;
            public bool CanLift => Visible && !Rushing && LiftRest <= 0 && !Airborne && Velocity == 0 && Height == 0;
            public bool AtCrest => Airborne && !Aimed && Math.Abs(Lift) <= CrestSpeed;
            // Flight ends at -LaunchSpeed. Count the remaining descent against the shield
            // duration, so a held swing can be read before the feet hit the ground.
            public float SwingProgress => Winding - (Airborne ? Math.Max(0,LaunchSpeed+Lift)/Gravity : 0);
            public bool LandingStrike => Airborne && !Aimed && Lift < -CrestSpeed &&
                SwingProgress > Windup-GuardTime+2*TickDuration;
            public float RushDuration => RushTravel + (Source == 5 ? 1.14f : Source == 11 ? .6f : .84f);
            public float Stride => Math.Max(0, 1-(1-Winding/Windup)*RushDuration/RushTravel);
            public bool InReach => Rushing && !Aimed && X <= Gate;
            public float RushPrecision => (Gate-X)/(Gate-Front);
        }
        public sealed class Ally
        {
            public const float Interval = 1.32f;
            public int Source, Hits;
            public float Wait;
        }
        public sealed class Shot
        {
            public int Kind, Power, Effects, Left, Size;
            public float X, From, Wait, Speed;
            public bool Launcher;
            public Foe Aim, Skip;
            // The final shot is still in flight after its caster leaves the active pair.
            public Ally Caster;
            public float Precision;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }
        public enum Effect { Hit, Blast, Death, Guarded, Hurt, Bump, Burn, Launch, Smash, Crash, Reverse, Break }
        public readonly List<(Effect effect, Foe foe, int amount)> Events = new List<(Effect, Foe, int)>();
        public readonly List<Foe> Pack = new List<Foe>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Ally> Allies = new List<Ally>();
        public IReadOnlyList<Tile> Row => row;
        public int Next { get; private set; }
        public float DrawProgress => draw / DrawPeriod;
        public float DrawPeriod => .8f - .02f * (Floor-1);
        public Foe Attacker => Break > 0 || Pack.Count == 0 ? null : Pack[0];
        public bool Lifting
        {
            get
            {
                var target = Attacker;
                if (target?.CanLift != true) return false;
                foreach (var s in Shots) if (s.Launcher && s.X < target.X) return true;
                return false;
            }
        }
        // A single can get there before the swing, pausing the wind-up in midair.
        // A shield raised on that cue would often run out before the swing resumes.
        public bool LiftBeforeStrike
        {
            get
            {
                var target=Attacker;
                if (target?.CanLift!=true || target.Winding<=0 || target.Aimed) return false;
                foreach (var s in Shots)
                {
                    if (!s.Launcher || s.Skip==target || s.X>=target.X || s.Struck.Contains(target.Id)) continue;
                    float delay=Math.Max(0,s.Wait)+(target.X-s.X)/s.Speed;
                    float step=Slowing ? TickDuration*.25f : TickDuration;
                    float margin=Windup-target.Winding-delay;
                    if (margin>2*step) return true;
                    if (margin < -2*step) continue;
                    // Nearly simultaneous. Match Step's order exactly. A shot moves on
                    // the tick its wait ends and hits before Walk checks the swing.
                    float wait=s.Wait, x=s.X, wind=target.Winding;
                    while (wind<Windup)
                    {
                        if ((wait-=step)<=0 && (x+=s.Speed*step)>=target.X) return true;
                        wind+=step;
                    }
                }
                return false;
            }
        }

        public bool GuardWindow
        {
            get
            {
                var e=Attacker;
                if (State!=Phase.Fighting || e==null || e.Aimed || Rest>0) return false;
                if (e.Airborne) return e.LandingStrike;
                return !e.Rushing && e.Winding>Windup-GuardTime+2*TickDuration && !LiftBeforeStrike;
            }
        }

        readonly List<Tile> row = new List<Tile>();
        readonly Random random;
        readonly int[] bag = { Bow, Fire, Dead, Bow, Fire, Dead, Bow, Fire, Dead };
        int left, spawned;
        double pending, elapsed;
        float draw;
        bool spent;
        // Indices into the game's existing Spire roster. The last climb ends with the first flight's boss.
        static readonly int[][] Floors = {
            // After each floor's first wave a charger leads, so an empty hand at a wave's start costs health.
            new[] {1, 2, 1, 3, 2, 1, 3, 1, 5, 2, 3, 5},
            new[] {4, 6, 3, 4, 7, 5, 7, 4, 6, 3, 5, 7, 5, 4, 7},
            new[] {13, 12, 14, 16, 11, 12, 11, 16, 14, 13, 12, 14, 11, 13, 16, 12, 14, 13},
            new[] {3, 2, 5, 7, 3, 1, 5, 2, 7, 3, 5, 7, 10, 2, 1, 3, 5, 2, 1, 7}
        };
        int[] roster => Floors[Floor - 1];

        public MaskClimb(int seed)
        {
            random = new Random(seed);
            BeginFloor();
        }

        int Draw()
        {
            if (left == 0) left = bag.Length;
            int i = random.Next(left--);
            (bag[i], bag[left]) = (bag[left], bag[i]);
            return bag[left];
        }

        void BeginFloor()
        {
            Floor++;
            State = Phase.Waiting;
            Focus = MaxFocus;
            pending = elapsed = 0;
            Guard = Rest = Break = draw = 0;
            Slowing = spent = false;
            Kills = spawned = left = 0;
            Pack.Clear();
            Shots.Clear();
            Allies.Clear();
            Events.Clear();
            row.Clear();
            if (Floor == 1)
            {
                foreach (int kind in new[] { Bow, Bow, Fire, Bow, Dead, Dead }) row.Add(new Tile(kind));
            }
            else for (int i = 0; i < 6; i++) row.Add(new Tile(Draw()));
            Next = Draw();
            Wave = 1;
            LineUp(Wave);
        }

        void LineUp(int wave)
        {
            int waveEnd = wave == Waves ? Total : wave * (Total / Waves);
            // Boar, beetle and fen toad have a running start only when they lead the wave.
            int lead = roster[spawned];
            bool rush = lead == 2 || lead == 5 || lead == 11;
            float front = rush ? RushFrom : wave > 1 ? 705 - Floor * 25 : Floor == 2 ? 456 : 590;
            while (spawned < waveEnd)
            {
                Spawn(front);
                front += 174;
            }
            Pack[0].Rushing = rush;
        }

        public bool Choose(int kind)
        {
            if (State != Phase.Choosing || kind < Bow || kind > Dead) return false;
            Levels[kind]++;
            // Every mask mends between floors; a broken one comes back with the same amount.
            for (int k = Bow; k <= Dead; k++) Masks[k] = Math.Min(MaskFull, Masks[k] + Mend);
            BeginFloor();
            return true;
        }

        void Spawn(float x)
        {
            bool boss = Floor == Last && roster[spawned] == 10;
            bool heavy = Pack.Count == 0;
            int hp = boss ? 910 : (36 + Floor * 21) * (heavy ? 3 : 1);
            if (Floor == 2 && spawned == 0) hp = 360;
            Pack.Add(new Foe { Id = spawned, Source = roster[spawned], Boss = boss, X = x, Full = hp, Hp = hp,
                Speed = 126 + 24 * Floor + random.Next(35), Mass = boss ? 2.4f : heavy ? 1.38f : 1f });
            spawned++;
        }

        public int Span(int start)
        {
            int n = 1;
            while (n < 3 && start + n < row.Count && row[start+n].Kind == row[start].Kind) n++;
            return n;
        }

        public bool Bridges(int start, int count) => start > 0 && start + count < row.Count &&
            row[start-1].Kind == row[start+count].Kind && row[start].Kind != row[start-1].Kind;

        public bool Play(int index)
        {
            if ((State != Phase.Waiting && State != Phase.Fighting) || Attacker?.Visible != true ||
                index < 0 || index >= row.Count) return false;
            State = Phase.Fighting;
            int start = 0;
            while (start + Span(start) <= index) start += Span(start);
            int size = Span(start);
            int kind = row[start].Kind;
            int gifts = 0;
            for (int i = start; i < start+size; i++) gifts |= row[i].Gift;
            if (Bridges(start, size))
            {
                // Both neighbours keep the gift even if a long line splits across two playable groups.
                foreach (int i in new[] { start-1, start+size })
                {
                    var tile = row[i];
                    tile.Gift |= 1 << kind;
                    row[i] = tile;
                }
                Joined++;
            }
            row.RemoveRange(start, size);
            int effects = gifts | (1 << kind);
            int power = (kind == Bow ? 22 : kind == Fire ? 18 : 20) * size;
            if (size == 3) power += 18;
            if (gifts != 0) power += 25;
            bool arrows = Has(effects, Bow);
            int pierce = size == 3 ? 5 : size;
            if (arrows) pierce += Levels[Bow] == 4 ? 6 : 1;
            int count = arrows && Levels[Bow] >= 3 ? 3 : arrows && Levels[Bow] >= 2 ? 2 : 1;
            // Timing belongs to the click. A volley fired on the way up cannot catch the crest in transit.
            var first = Launch(kind, effects, power, pierce, size, 0);
            var skip = Attacker.Airborne || Lifting ? Attacker : null;
            if (size == 1) first.Launcher = true;
            else if (Attacker.AtCrest || Attacker.InReach)
            {
                first.Aim = Attacker;
                first.Precision = Attacker.InReach ? Attacker.RushPrecision :
                    1 - Math.Abs(Attacker.Lift) / CrestSpeed;
                first.Speed = (Attacker.X - HandX) / .145f;
                first.Wait = 0;
                Attacker.Aimed = true;
            }
            if (first.Aim == null) first.Skip = skip;
            for (int i = 1; i < count; i++) Launch(kind, effects, power/2, pierce, size, i * .105f).Skip = skip;
            return true;
        }

        public static bool Has(int effects, int kind) => (effects & (1 << kind)) != 0;
        Shot Launch(int kind, int effects, int damage, int reach, int size, float wait, float from = HandX)
        {
            var shot = new Shot { X = from, From = from, Kind = kind, Effects = effects, Power = damage,
                Left = reach, Size = size, Wait = wait + .085f, Speed = kind == Bow ? 1790 : 1390 };
            Shots.Add(shot);
            return shot;
        }

        public bool Defend()
        {
            // A charge breaks through a raised guard. Only a group in the strip turns it.
            if (State != Phase.Fighting || Rest > 0 || Break > 0 || Attacker?.Rushing == true) return false;
            Guard = GuardTime;
            Rest = GuardRest;
            return true;
        }

        public void Advance(float dt, bool hold)
        {
            // Carry partial ticks across frames. The same click times give the same impacts on
            // different displays, with at most 1.67 ms between simulated poses.
            if (State != Phase.Fighting || dt <= 0) return;
            const float step = TickDuration;
            pending += (double)dt*TickRate;
            int ticks = (int)(pending + .0005);
            pending -= ticks;
            for (int i=0; i<ticks && State == Phase.Fighting; i++)
            {
                if (!hold || Focus >= 1) spent = false;
                Slowing = hold && !spent && Focus > 0 && Break <= 0;
                if (Slowing)
                {
                    Focus = Math.Max(0, Focus-step);
                    if (Focus == 0) spent = true;
                }
                else Focus = Math.Min(MaxFocus, Focus + step*.36f);
                Step(Slowing ? step*.25f : step);
            }
        }

        void Step(float dt)
        {
            elapsed += dt;
            Guard = Math.Max(0, Guard-dt);
            Rest = Math.Max(0, Rest-dt);
            if ((draw += dt) >= DrawPeriod)
            {
                draw -= DrawPeriod;
                // A broken mask's block is drawn and dropped, so the draw order never changes.
                if (row.Count < Slots) { if (!Broken(Next)) row.Add(new Tile(Next)); Next = Draw(); }
            }
            if (Break > 0)
            {
                Break = Math.Max(0, Break - dt);
                if (Break <= Entrance && Pack.Count == 0) LineUp(Wave+1);
                if (Break == 0) Wave++;
                return;
            }
            for (int i = Allies.Count-1; i >= 0; i--)
            {
                var a = Allies[i];
                if ((a.Wait -= dt) > 0 || Attacker == null || !Attacker.Visible) continue;
                a.Wait = Ally.Interval;
                Launch(Dead, Levels[Dead] >= 3 ? 1 << Fire : 0, 21, Levels[Dead] >= 2 ? 3 : 1, 1, 0, 275 + i*45).Caster=a;
                if (--a.Hits == 0) Allies.RemoveAt(i);
            }
            for (int i = Shots.Count-1; i >= 0; i--)
            {
                var s = Shots[i];
                if ((s.Wait -= dt) > 0) continue;
                float prev = s.X;
                s.X += s.Speed*dt;
                if (s.Aim != null)
                {
                    if (s.X < s.Aim.X) continue;
                    Smash(s);
                    Shots.RemoveAt(i);
                    continue;
                }
                foreach (var e in Pack)
                {
                    if (e == s.Skip || e.Hp <= 0 || e.Airborne || e.Aimed || e.Impact > 0 || !e.Visible ||
                        e.X > s.X || e.X < prev-12 || !s.Struck.Add(e.Id)) continue;
                    Apply(e, s.Effects);
                    Hit(e, s.Power, Effect.Hit);
                    if (s.Launcher && e == Attacker && e.Hp > 0 && e.CanLift)
                    {
                        e.Airborne = true;
                        // The bow flicks low, Fire pops higher, and a soul hangs longest. Weight shortens all three.
                        e.LaunchSpeed = (s.Kind == Bow ? 505 : s.Kind == Fire ? 585 : 655) / (float)Math.Sqrt(e.Mass);
                        e.Lift = e.LaunchSpeed;
                        e.LiftRest = 3.8f;
                        Events.Add((Effect.Launch, e, 0));
                    }
                    if (--s.Left == 0) break;
                }
                if (s.Left <= 0 || s.X > Edge+40) Shots.RemoveAt(i);
            }
            foreach (var e in Pack)
            {
                if (e.Burn <= 0 || e.Hp <= 0 || e.Aimed || e.Impact > 0) continue;
                e.Burn -= dt;
                if ((e.Tick -= dt) <= 0)
                {
                    e.Tick = .72f;
                    Hit(e, 6, Effect.Burn);
                }
            }
            Reap();
            Walk(dt);
            Reap();
            if (Health == 0) State = Phase.Lost;
            else if (Pack.Count == 0)
            {
                Shots.Clear();
                Guard = 0;
                if (Kills == Total) State = Floor == Last ? Phase.Won : Phase.Choosing;
                else Break = 2 * DrawPeriod;
            }
        }

        static void Apply(Foe e, int effects)
        {
            if (Has(effects, Fire)) { e.Burn = 3.1f; if (e.Tick <= 0) e.Tick = .72f; }
            if (Has(effects, Dead)) e.Cursed = true;
        }

        void Smash(Shot s)
        {
            var e = s.Aim;
            e.Airborne = e.Aimed = false;
            Apply(e, s.Effects);
            e.Winding = 0;
            e.Impact = (int)(s.Power * (2.5f + s.Precision));
            e.Chain = s.Effects;
            if (e.Rushing)
            {
                e.Rushing = false;
                Toss(e, 1040 + 100*s.Size + 655*s.Precision);
                Reversals++;
                Events.Add((Effect.Reverse, e, s.Precision >= Perfect ? 1 : 0));
                return;
            }
            e.Velocity = (540 + 105*s.Size + 510*s.Precision) / e.Mass;
            e.Lift = -370;
            Smashes++;
            Events.Add((Effect.Smash, e, s.Precision >= Perfect ? 1 : 0));
        }

        void Hit(Foe e, int damage, Effect effect)
        {
            if (e.Hp <= 0) return;
            e.Hp -= damage;
            Events.Add((effect, e, damage));
        }

        void Reap()
        {
            // Remove before spreading a blast so a chain can never hit or raise the same enemy twice.
            for (int i = 0; i < Pack.Count;)
            {
                var e = Pack[i];
                if (e.Hp > 0) { i++; continue; }
                Pack.RemoveAt(i);
                Kills++;
                Events.Add((Effect.Death, e, 0));
                if (e.Cursed && Allies.Count < 2 && !Broken(Dead))
                {
                    e.Raised = new Ally { Source = e.Source, Wait = .35f, Hits = 3 };
                    Allies.Add(e.Raised);
                    if (Levels[Dead] >= 4) MendWeakest(7);
                }
                if (e.Burn <= 0 || Levels[Fire] < 2) continue;
                Events.Add((Effect.Blast, e, 0));
                foreach (var other in Pack)
                {
                    if (!other.Visible || other.Aimed || other.Impact > 0 || Math.Abs(other.X - e.X) > 235) continue;
                    if (Levels[Fire] >= 3) { other.Burn = 3.1f; other.Tick = .72f; }
                    Hit(other, Levels[Fire] >= 4 ? 72 : 32, Effect.Hit);
                }
                i = 0;
            }
        }

        void Walk(float dt)
        {
            // Keep the pack ordered. A parry transfers momentum down the line, never rolls a hit chance.
            float limit = Front;
            for (int i = 0; i < Pack.Count; i++)
            {
                var e = Pack[i];
                e.Recover = Math.Max(0, e.Recover - dt);
                e.LiftRest = Math.Max(0, e.LiftRest - dt);
                if (e.Rushing)
                {
                    if (!e.Aimed) e.Winding = Math.Min(Windup,e.Winding + dt*Windup/e.RushDuration);
                    e.X = RushX(e.Stride);
                }
                else if (e.HitStop > 0) e.HitStop = Math.Max(0, e.HitStop-dt);
                else if (e.Airborne)
                {
                    // Brief hang on a successful click keeps even a heavy target in reach of the shot.
                    float flightStep = e.Aimed ? dt*.45f : dt;
                    e.Height += e.Lift*flightStep - Gravity*flightStep*flightStep*.5f;
                    e.Lift -= Gravity*flightStep;
                    if (e.Height <= 0)
                    {
                        e.Height = e.Lift = 0;
                        e.Airborne = false;
                    }
                }
                else if (e.Velocity > 0 || e.Height > 0)
                {
                    e.X += e.Velocity * dt;
                    if (e.X >= Edge-55) { e.X = Edge-55; e.Velocity = 0; }
                    e.Velocity = Math.Max(0, e.Velocity - (e.Impact > 0 ? 520 : 1450)*dt);
                    e.Lift -= 1450*dt;
                    e.Height = Math.Max(0, e.Height + e.Lift*dt);
                    bool bumped = false;
                    if (i+1 < Pack.Count && e.Velocity > 120)
                    {
                        var other = Pack[i+1];
                        float gap = other.X - e.X;
                        float reach = (e.Boss ? 148 : 112) - (e.Impact > 0 ? 34 : 0);
                        if (gap < reach && e.Height < 79 && other.Visible && other.Velocity < e.Velocity && other.Impact == 0)
                        {
                            int damage = (int)(e.Velocity*(e.Chain != 0 ? .178f : .065f));
                            Apply(other, e.Chain);
                            if (e.Chain != 0)
                            {
                                other.Impact = damage;
                                other.HitStop = .055f;
                            }
                            else Hit(other, damage, Effect.Bump);
                            Toss(other, e.Velocity*(e.Chain != 0 ? .92f : .87f));
                            other.Chain = e.Chain;
                            e.Chain = 0;
                            e.Velocity = 0;
                            bumped = true;
                        }
                    }
                    // Settle damage on contact, so even a weak target can be used as a projectile.
                    if ((e.Counter || e.Impact > 0) && (bumped || e.Height <= 0))
                    {
                        Hit(e, e.Counter ? 38 : e.Impact, e.Counter ? Effect.Hit : Effect.Crash);
                        if (e.Impact > 0) e.Velocity = 0;
                        e.Counter = false;
                        e.Impact = 0;
                    }
                    if (e.Velocity <= 0) e.Chain = 0;
                }
                else if (e.Recover <= 0) e.X -= dt * e.Speed;
                e.X = Math.Max(limit, e.X);
                // Leave room for actual contact. Walking spacing would push the next foe along for free.
                if (e.Hp <= 0) continue;
                if (i == 0 && e.Target < 0) e.Target = Aim(e);
                limit = e.X + (e.Boss ? 152 : 118) - (e.Velocity > 0 || e.Impact > 0 || (!e.Airborne && e.Height > 0) ? 92 : 0);
                if (i != 0 || e.X > Front + .1f || e.Recover > 0 || e.Airborne || e.Height > 0 || e.Aimed) continue;
                if (!e.Rushing) e.Winding += dt;
                if (e.Winding < Windup) continue;
                bool charged = e.Rushing;
                e.Rushing = false;
                e.Winding = 0;
                if (e.Target < 0) e.Target = Aim(e);
                e.LastHit = e.Target;
                if (Guard > 0 && !charged)
                {
                    Parries++;
                    Events.Add((Effect.Guarded, e, 0));
                    // A last-instant block retains more momentum. Same timing always gives the same throw.
                    Toss(e, 920 + 500 * Guard / GuardTime);
                    e.Counter = true;
                    Rest = 0;
                    Guard = 0;
                }
                else
                {
                    int damage = e.Boss ? 36 : 10 + 3*Floor;
                    // An unanswered charge lands with its run-up.
                    if (charged) damage = damage*3/2;
                    Events.Add((Effect.Hurt, e, damage));
                    e.Recover = .66f;
                    // A swing that breaks its mask carries the rest into the next one.
                    for (int left = damage; left > 0 && Health > 0;)
                    {
                        int k = e.Target;
                        int take = Math.Min(left, Masks[k]);
                        Masks[k] -= take;
                        left -= take;
                        if (Masks[k] == 0) { BreakMask(k, e); e.Target = Aim(e); }
                    }
                }
            }
        }
        // Picked from the climb's state, never the random stream: each monster has a favourite mask.
        int Aim(Foe e)
        {
            for (int n = 0; n < 3; n++)
            {
                int k = (e.Id + n) % 3;
                if (!Broken(k)) return k;
            }
            return Bow;
        }

        void BreakMask(int kind, Foe by)
        {
            Events.Add((Effect.Break, by, kind));
            // Its blocks crumble out of the row and its souls go with it.
            row.RemoveAll(t => t.Kind == kind);
            if (kind == Dead) Allies.Clear();
            foreach (var e in Pack) if (e.Target == kind) e.Target = -1;
        }

        void MendWeakest(int amount)
        {
            int weakest = -1;
            for (int k = Bow; k <= Dead; k++)
                if (!Broken(k) && (weakest < 0 || Masks[k] < Masks[weakest])) weakest = k;
            if (weakest >= 0) Masks[weakest] = Math.Min(MaskFull, Masks[weakest] + amount);
        }

        static void Toss(Foe e, float impulse)
        {
            e.Velocity = impulse/e.Mass;
            e.Lift = Math.Min(390, e.Velocity*.48f);
            e.Winding = 0;
        }
    }
}
