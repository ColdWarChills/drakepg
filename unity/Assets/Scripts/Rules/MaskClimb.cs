using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // One session only. The climb never constructs a campaign Battle, reads a save or pays campaign rewards.
    public sealed class MaskClimb
    {
        public const int Bow = 0, Fire = 1, Dead = 2, Slots = 9, Last = 4;
        public const float MaxFocus = 3, GuardTime = .65f, GuardRest = 3.2f, Windup = 1.45f;
        public const float HandX = 247, Front = 394, Edge = 1280;
        public enum Phase { Waiting, Fighting, Choosing, Won, Lost }
        public Phase State { get; private set; }
        public readonly int[] Levels = { 1, 1, 1 };
        public int Floor { get; private set; }
        public int Health { get; private set; } = 100;
        public int Total => roster.Length;
        public int Kills { get; private set; }
        public int Joined { get; private set; }
        public int Parries { get; private set; }
        public float Focus { get; private set; }
        public float Guard { get; private set; }
        public float Rest { get; private set; }
        public float Time { get; private set; }
        public bool Slowing { get; private set; }
        public struct Tile
        {
            public int Kind, Gift;
            public Tile(int kind) { Kind = kind; Gift = 0; }
        }

        public sealed class Foe
        {
            public int Id, Source, Hp, Full;
            public bool Boss, Cursed, Counter;
            public float X, Speed, Mass, Velocity, Height, Lift, Burn, Tick, Winding, Recover;
            public bool Visible => X < Edge - 40;
        }
        public sealed class Ally
        {
            public int Source, Hits;
            public float Wait;
        }
        public sealed class Shot
        {
            public int Kind, Power, Effects, Left, Size;
            public float X, From, Wait, Speed;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }
        public enum Effect { Hit, Blast, Death, Raise, Guarded, Hurt, Bump, Burn }
        public readonly List<(Effect effect, Foe foe, int amount)> Events = new List<(Effect, Foe, int)>();
        public readonly List<Foe> Pack = new List<Foe>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Ally> Allies = new List<Ally>();
        public IReadOnlyList<Tile> Row => row;
        public int Next { get; private set; }
        public float DrawProgress => draw / DrawPeriod;
        public float DrawPeriod => .54f - .035f * Floor;
        public Foe Attacker => Pack.Count == 0 ? null : Pack[0];
        readonly List<Tile> row = new List<Tile>();
        readonly Random random;
        readonly int[] bag = { Bow, Fire, Dead, Bow, Fire, Dead, Bow, Fire, Dead };
        int left, spawned;
        float draw, spawnDelay;
        bool spent;
        // Indices into the game's existing Spire roster. The last climb ends with the first flight's boss.
        static readonly int[][] Floors = {
            new[] {1, 2, 1, 3, 1, 2, 3, 5, 1, 2, 3, 5},
            new[] {4, 6, 3, 5, 7, 4, 7, 4, 6, 3, 5, 7, 5, 4, 7},
            new[] {11, 12, 14, 16, 13, 12, 11, 16, 14, 13, 12, 14, 11, 13, 16, 12, 14, 13},
            new[] {2, 3, 5, 7, 3, 1, 5, 2, 7, 3, 5, 7, 10, 2, 1, 3, 5, 2, 1, 7}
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
            Guard = Rest = Time = spawnDelay = draw = 0;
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
            // The second floor opens on a charging guard. Its escorts are already close behind it.
            int front = Floor == 2 ? 427 : 545;
            for (int i = 0; i < 4; i++) Spawn(front + i * 174);
        }

        public bool Choose(int kind)
        {
            if (State != Phase.Choosing || kind < Bow || kind > Dead) return false;
            Levels[kind]++;
            Health = Math.Min(100, Health + 30);
            BeginFloor();
            return true;
        }

        void Spawn(float x)
        {
            bool boss = Floor == Last && roster[spawned] == 10;
            bool heavy = spawned % 4 == 3;
            int hp = boss ? 1150 : (36 + Floor * 21) * (heavy ? 2 : 1);
            if (Floor == 2 && spawned == 0) hp = 360;
            Pack.Add(new Foe { Id = spawned, Source = roster[spawned], Boss = boss, X = x, Full = hp, Hp = hp,
                Speed = 82 + 14 * Floor + random.Next(35), Mass = boss ? 2.4f : heavy ? 1.28f : 1f });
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
            if ((State != Phase.Waiting && State != Phase.Fighting) || index < 0 || index >= row.Count) return false;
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
            for (int i = 0; i < count; i++)
                Launch(kind, effects, i == 0 ? power : power/2, pierce, size, i * .105f);
            return true;
        }

        public static bool Has(int effects, int kind) => (effects & (1 << kind)) != 0;
        void Launch(int kind, int effects, int damage, int reach, int size, float wait, float from = HandX)
        {
            Shots.Add(new Shot { X = from, From = from, Kind = kind, Effects = effects, Power = damage,
                Left = reach, Size = size, Wait = wait + .085f, Speed = kind == Bow ? 1790 : 1390 });
        }

        public bool Defend()
        {
            if (State != Phase.Fighting || Rest > 0) return false;
            Guard = GuardTime;
            Rest = GuardRest;
            return true;
        }

        public void Advance(float dt, bool hold)
        {
            while (dt > 0 && State == Phase.Fighting)
            {
                float step = Math.Min(dt, 1f/90);
                if (!hold || Focus >= 1) spent = false;
                Slowing = hold && !spent && Focus > 0;
                if (Slowing)
                {
                    Focus = Math.Max(0, Focus-step);
                    if (Focus == 0) spent = true;
                }
                else Focus = Math.Min(MaxFocus, Focus + step*.36f);
                Step(Slowing ? step*.25f : step);
                dt -= step;
            }
        }

        void Step(float dt)
        {
            Time += dt;
            Guard = Math.Max(0, Guard-dt);
            Rest = Math.Max(0, Rest-dt);
            if ((draw += dt) >= DrawPeriod)
            {
                draw -= DrawPeriod;
                if (row.Count < Slots) { row.Add(new Tile(Next)); Next = Draw(); }
            }
            spawnDelay -= dt;
            if (spawned < Total && Pack.Count < 6 && (Pack.Count == 0 ||
                (spawnDelay <= 0 && Pack[Pack.Count-1].X < 1160)))
            {
                Spawn(1300);
                spawnDelay = 1.35f - Floor*.15f;
            }
            for (int i = Allies.Count-1; i >= 0; i--)
            {
                var a = Allies[i];
                if ((a.Wait -= dt) > 0 || Attacker == null || !Attacker.Visible) continue;
                a.Wait = 1.32f;
                Launch(Dead, Levels[Dead] >= 3 ? 1 << Fire : 0, 21, Levels[Dead] >= 2 ? 3 : 1, 1, 0, 275 + i*45);
                if (--a.Hits == 0) Allies.RemoveAt(i);
            }
            for (int i = Shots.Count-1; i >= 0; i--)
            {
                var s = Shots[i];
                if ((s.Wait -= dt) > 0) continue;
                float prev = s.X;
                s.X += s.Speed*dt;
                foreach (var e in Pack)
                {
                    if (e.Hp <= 0 || !e.Visible || e.X > s.X || e.X < prev-12 || !s.Struck.Add(e.Id)) continue;
                    if (Has(s.Effects, Fire)) { e.Burn = 3.1f; if (e.Tick <= 0) e.Tick = .72f; }
                    if (Has(s.Effects, Dead)) e.Cursed = true;
                    Hit(e, s.Power, Effect.Hit);
                    if (--s.Left == 0) break;
                }
                if (s.Left <= 0 || s.X > Edge+40) Shots.RemoveAt(i);
            }
            foreach (var e in Pack)
            {
                if (e.Burn <= 0 || e.Hp <= 0) continue;
                e.Burn -= dt;
                if ((e.Tick -= dt) <= 0)
                {
                    e.Tick = .72f;
                    Hit(e, 6, Effect.Burn);
                }
            }
            Reap();
            if (Kills == Total)
            {
                State = Floor == Last ? Phase.Won : Phase.Choosing;
                return;
            }
            Walk(dt);
            Reap();
            if (Health == 0) State = Phase.Lost;
            else if (Kills == Total) State = Floor == Last ? Phase.Won : Phase.Choosing;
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
                if (e.Cursed && Allies.Count < 2)
                {
                    Allies.Add(new Ally { Source = e.Source, Wait = .35f, Hits = 3 });
                    Events.Add((Effect.Raise, e, 0));
                    if (Levels[Dead] >= 4) Health = Math.Min(100, Health + 7);
                }
                if (e.Burn <= 0 || Levels[Fire] < 2) continue;
                Events.Add((Effect.Blast, e, 0));
                foreach (var other in Pack)
                {
                    if (!other.Visible || Math.Abs(other.X - e.X) > 235) continue;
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
                if (e.Velocity > 0 || e.Height > 0)
                {
                    e.X += e.Velocity * dt;
                    e.Velocity = Math.Max(0, e.Velocity - 1450*dt);
                    e.Lift -= 1450*dt;
                    e.Height = Math.Max(0, e.Height + e.Lift*dt);
                    bool bumped = false;
                    if (i+1 < Pack.Count && e.Velocity > 120)
                    {
                        var other = Pack[i+1];
                        if (other.X - e.X < 112 && other.Visible && other.Velocity < e.Velocity)
                        {
                            int damage = (int)(e.Velocity*.065f);
                            Hit(other, damage, Effect.Bump);
                            Toss(other, e.Velocity*.87f);
                            e.Velocity *= .18f;
                            bumped = true;
                        }
                    }
                    // Resolve the counter *on contact* or landing, so even a weak foe can be thrown.
                    if (e.Counter && (bumped || e.Height <= 0))
                    {
                        e.Counter = false;
                        Hit(e, 38, Effect.Hit);
                    }
                }
                else if (e.Recover <= 0) e.X -= dt * e.Speed;
                e.X = Math.Max(limit, e.X);
                limit = e.X + (e.Boss ? 152 : 118);
                if (i != 0 || e.X > Front + .1f || e.Recover > 0) continue;
                if ((e.Winding += dt) < Windup) continue;
                e.Winding = 0;
                if (Guard > 0)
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
                    Health = Math.Max(0, Health - damage);
                    Events.Add((Effect.Hurt, e, damage));
                    e.Recover = .66f;
                }
            }
        }
        static void Toss(Foe e, float impulse)
        {
            e.Velocity = impulse/e.Mass;
            e.Lift = Math.Min(390, e.Velocity*.48f);
            e.Winding = 0;
        }
    }
}
