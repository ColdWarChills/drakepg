using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // One session only. The climb never constructs a campaign Battle, reads a save or pays campaign rewards.
    public sealed partial class MaskClimb
    {
        public const int Bow = 0, Fire = 1, Dead = 2, Thorn = 3, Storm = 4, Frost = 5, Stone = 6, Shell = 7, Ram = 8, Fang = 9,
            Kinds = 10, Slots = 9, Last = 4;
        public const float MaxFocus = 3, GuardTime = .65f, GuardRest = 3.2f, Windup = 1.45f;
        public const float HandX = 270, Front = 420, Edge = 1600;
        public const int Waves = 3;
        public const float Entrance = .55f;
        public const float RushFrom = 975, RushTravel = 1.2f, RushWindow = .44f;
        public const float Perfect = .64f;
        public static float RushX(float u) => RushFrom - (RushFrom-Front)*u*u*(2-u);
        public static float Gate => RushX(1-RushWindow/RushTravel);
        const float Gravity = 1050, CrestSpeed = 230;
        // An aimed shot's flight in seconds (2026-12-21). It was .145 s while the lifted body hung at 45% speed; now the body
        // never slows and the shot takes .145 x .45, so the body still covers the same stretch of its fall before the smash
        // (it lands in 91 ms at the soonest: the Ranger on a boss at the crest's end).
        const float AimFlight = .145f * .45f;
        const int TickRate = 600;
        const float TickDuration = 1f/TickRate;
        public enum Phase { Waiting, Fighting, Choosing, Won, Lost }
        public Phase State { get; private set; }
        // Indexed by mask id. A mask not worn stays at level 1 and 0 health: it counts as broken and is never aimed at.
        public readonly int[] Levels = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        public int Floor { get; private set; }
        // Each mask has its own health (Stone half again: FullOf). Monsters hit the masks; a broken mask sends no blocks
        // until the next floor.
        public const int MaskFull = 34, MaxHealth = 3*MaskFull, Mend = 10;
        public readonly int[] Masks = new int[Kinds];
        public int Health => Masks[worn[0]] + Masks[worn[1]] + Masks[worn[2]];
        public bool Broken(int kind) => Masks[kind] <= 0;
        // The three masks of this climb, in the order of the opening row.
        public IReadOnlyList<int> Worn => worn;
        // The masks stand in a row, worn[0] nearest the monsters. Two-sided (the all-around view): a monster from the right
        // meets worn[0] first, one from the left worn[2], so the middle mask is safe while both ends stand. Set by the screen
        // for the view shown; the same seed, flag and clicks give the same fight.
        public bool TwoSided { get; set; }
        public bool Wears(int kind) => kind == worn[0] || kind == worn[1] || kind == worn[2];
        // Null and 0 for the old fixed climb (new MaskClimb(seed)).
        public ClimbSetup Setup { get; }
        public int Tier => Setup?.Tier ?? 0;
        // The whole climb's time; Time restarts each floor.
        public float ClimbTime => (float)(before + elapsed);
        // Set by ClimbProgress.Finish, so a climb pays once.
        internal bool Counted;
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
            // The Frostbinder (MaskClimb.Boss.cs): seconds this block stays frozen, and its mark while the freeze is announced.
            public float Ice;
            public bool Marked;
            public Tile(int kind) { Kind = kind; Gift = 0; Ice = 0; Marked = false; }
        }

        public sealed class Foe
        {
            public int Id, Source, Hp, Full;
            // The mask this monster goes for (the leader's, set every tick: the nearest standing mask). LastHit is the mask
            // its last swing met.
            public int Target = -1, LastHit = -1;
            // The side it comes from in the all-around view (1 right, -1 left), set at line-up so the sides stay balanced.
            // Only a two-sided climb (TwoSided) aims by it.
            public int Side = 1;
            public bool Boss, Cursed, Counter, Airborne, Aimed, Rushing;
            // Elite: a tier's mid boss (Spire floor 15 or 25), a heavier monster that is not the climb's boss.
            public bool Elite;
            // Armoured (depth 2 and deeper): a single bounces off it, and nothing of the single sticks; any bigger hit
            // (a pair or a triple, a smash, a crash, a bolt, a burst, a block's throw) breaks the armour and lands.
            public bool Armored;
            // Boss moves (MaskClimb.Boss.cs). Pulling: the Thornheart backs off to its mark before a charge. Called: the
            // Stormcoil's heavy. Open: seconds a turned Thornheart takes half again. Haste: the wind-up's rate (the Stormcoil
            // while its heavy stands).
            public bool Pulling, Called;
            public float Open, Haste = 1;
            // Thorn: thorns stuck in it. Frost: seconds of chill left. Storm L3 and Frost L3: seconds it stands still.
            public int Thorns;
            // Necromancer in a setup climb: curses laid on it, one a cast (its soul shoots three times a curse). Fire: a tick's burn.
            public int Curses, Heat;
            public float Chill, Stun;
            // Chilled monsters wind up at this rate.
            public float WindRate => Chill > 0 ? ChillRate : 1;
            // Seconds until a grounded swing lands, counting a stun and a chill that runs out on the way.
            public float SwingIn
            {
                get
                {
                    float left = Math.Max(0, Windup - Winding), chill = Math.Max(0, Chill - Stun);
                    float slow = Math.Min(left, chill * ChillRate);
                    return Stun + slow / ChillRate + (left - slow) / Haste;
                }
            }
            // A charge's seconds to impact (the Thornheart's Defend window).
            public float ChargeLeft => (Windup - Winding) / Windup * RushDuration / (Chill > 0 ? ChillRate : 1);
            public Ally Raised;
            public int Impact, Chain;
            public float LiftRest;
            public float X, Speed, Mass, Velocity, Height, Lift, Burn, Tick, Winding, Recover;
            // Setup climbs: above 0 while it walks in, until it first stands at its stop.
            public float Enter;
            // Setup climbs (the stream, MaskClimb.Stream.cs): seconds before it sets off; seconds it stands at the masks before
            // its wind-up starts (so two swings never land together); its place at the masks (0 nearest, -1 none).
            public float Delay, Settle;
            public bool Planned;
            public int Place = -1;
            public bool Visible => X < Edge - 40;
            public float LaunchSpeed;
            public float Apex => LaunchSpeed * LaunchSpeed / (2 * Gravity);
            public float Flight => Airborne ? .5f - Lift / (2 * LaunchSpeed) : 0;
            public float CrestStart => Airborne ? .5f - CrestSpeed / (2 * LaunchSpeed) : 0;
            public bool CanLift => Visible && !Rushing && !Pulling && LiftRest <= 0 && !Airborne && Velocity == 0 && Height == 0;
            public bool AtCrest => Airborne && !Aimed && Math.Abs(Lift) <= CrestSpeed;
            // Flight ends at -LaunchSpeed. Count the remaining descent against the shield
            // duration, so a held swing can be read before the feet hit the ground.
            public float SwingProgress => Chill <= 0 && Stun <= 0
                ? Winding - (Airborne ? Math.Max(0,LaunchSpeed+Lift)/Gravity : 0)
                : Windup - SwingIn - (Airborne ? Math.Max(0,LaunchSpeed+Lift)/Gravity : 0);
            public bool LandingStrike => Airborne && !Aimed && Lift < -CrestSpeed &&
                SwingProgress > Windup-GuardTime+2*TickDuration;
            // Chargers: boar 2, beetle 5, fen toad 11, drakeling 17, drift wolf 21, crag ram 22.
            public float RushDuration => RushTravel + (Source == 5 ? 1.14f : Source == 11 ? .6f :
                Source == 21 ? .62f : Source == 22 ? 1.02f : .84f);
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
            // Ram: this shot shoves the leader back, with the streak it was cast on (0: no shove).
            public int Shove;
            public Foe Aim, Skip;
            // The final shot is still in flight after its caster leaves the active pair.
            public Ally Caster;
            public float Precision;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }
        // New values only at the end. Burst: thorns burst (amount = damage; also on the monster behind).
        // Bolt: Storm's bolt from the sky (amount = damage). Arc: a bolt jumping on, right after its Bolt.
        // Stun: the monster stands still (amount 0). Shatter: a chilled monster died (foe = the dead one; Hit events follow).
        public enum Effect { Hit, Blast, Death, Guarded, Hurt, Bump, Burn, Launch, Smash, Crash, Reverse, Break,
            Burst, Bolt, Arc, Stun, Shatter,
            // Mask events with no monster (foe null): Mend (amount = mask + 16 * health back), Ward (amount = mask).
            // Warded: a ward took the swing of foe (amount = mask). Shove: Ram shoved foe (amount = the streak).
            Mend, Ward, Warded, Shove,
            // Bounce: a single struck an armoured monster and did nothing (amount = the shot's mask, +16 for a soul's shot).
            // Crack: its armour broke (amount 0); the hit that broke it follows.
            Bounce, Crack,
            // Boss moves (MaskClimb.Boss.cs). Cue: the boss announces its move (foe = the boss, amount = (int)BossMove).
            // Summon: the Stormcoil's heavy lands (foe = the heavy). Freeze: a block of the row froze (foe = the boss, amount =
            // its index). Thaw: a frozen block thawed (foe null and amount = its index when time ran out; foe = the boss or
            // null and amount -1 when a cast beside it broke the ice).
            Cue, Summon, Freeze, Thaw }
        public readonly List<(Effect effect, Foe foe, int amount)> Events = new List<(Effect, Foe, int)>();
        public readonly List<Foe> Pack = new List<Foe>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Ally> Allies = new List<Ally>();
        public IReadOnlyList<Tile> Row => row;
        public int Next { get; private set; }
        public float DrawProgress => draw / DrawPeriod;
        public float DrawPeriod => plans == null ? .8f - .02f * (Floor-1) : (.8f - .02f * (Floor-1)) * DrawScale(CurrentTwist);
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
                // In the stream a lift stops only the nearest one's swing: it matters when that swing is the next to land.
                if (plans!=null && target!=Striker) return false;
                foreach (var s in Shots)
                {
                    if (!s.Launcher || s.Skip==target || s.X>=target.X || s.Struck.Contains(target.Id)) continue;
                    float delay=Math.Max(0,s.Wait)+(target.X-s.X)/s.Speed;
                    if (plans!=null)
                    {
                        if (LandsIn(target)>delay) return true;
                        continue;
                    }
                    // A chilled, stunned or hasted swing: compare times, without the tick-exact replay below.
                    if (target.Chill>0 || target.Stun>0 || target.Haste!=1)
                    {
                        if (target.SwingIn>delay) return true;
                        continue;
                    }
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
                // The swing that lands next (in the old climb the leader's).
                var e=Striker;
                if (State!=Phase.Fighting || e==null || e.Aimed || Rest>0) return false;
                if (e.Airborne) return e.LandingStrike;
                // The Thornheart's charge is softened by Defend: the window is its last GuardTime seconds.
                if (e.Rushing && e.Boss && Move == BossMove.Charge) return e.ChargeLeft<GuardTime-2*TickDuration;
                if (e.Pulling) return false;
                if (plans!=null) return !e.Rushing && LandsIn(e)<GuardTime-2*TickDuration && !LiftBeforeStrike;
                if (e.Chill>0 || e.Stun>0 || e.Haste!=1) return !e.Rushing && e.SwingIn<GuardTime-2*TickDuration && !LiftBeforeStrike;
                return !e.Rushing && e.Winding>Windup-GuardTime+2*TickDuration && !LiftBeforeStrike;
            }
        }

        readonly List<Tile> row = new List<Tile>();
        readonly Random random;
        // Three of each worn mask, interleaved like the old bag.
        readonly int[] bag;
        readonly int[] worn = { Bow, Fire, Dead };
        int left, spawned;
        double pending, elapsed, before;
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
        int[] roster => plans == null ? Floors[Floor - 1] : plans[Floor - 1].Source;

        public MaskClimb(int seed) : this(seed, null) { }

        public MaskClimb(int seed, ClimbSetup setup)
        {
            random = new Random(seed);
            deal = new Random(unchecked(seed * 214013 + 2531011));
            if (setup != null)
            {
                var w = setup.Worn;
                if (setup.Tier < 1 || setup.Tier > 3 || w == null || w.Length != 3 ||
                    Array.Exists(w, k => k < Bow || k >= Kinds) || w[0] == w[1] || w[0] == w[2] || w[1] == w[2])
                    throw new ArgumentException("A climb needs tier 1 to 3 and three different masks.");
                Setup = setup;
                worn = (int[])w.Clone();
                // Pools, twists and walking speeds come from their own stream, so they never move the block draw.
                extra = new Random(unchecked(seed * 1103515245 + 12345));
                Plan();
                PlanArmour(new Random(unchecked(seed * 69069 + 1)));
            }
            bag = new int[Slots];
            for (int i = 0; i < Slots; i++) bag[i] = worn[i % 3];
            StartLevels();
            foreach (int k in worn) Masks[k] = Full(k);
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
            Focus = FocusMax;
            PicksLeft = PicksFor(Floor);
            before += elapsed;
            pending = elapsed = 0;
            Guard = Rest = Break = draw = 0;
            Slowing = spent = false;
            Array.Clear(Wards, 0, Wards.Length);
            Streak = 0;
            StreakLeft = 0;
            Kills = spawned = left = 0;
            Pack.Clear();
            ClearSeats();
            Shots.Clear();
            Allies.Clear();
            Events.Clear();
            offer.Clear();
            row.Clear();
            if (Floor == 1)
            {
                foreach (int slot in new[] { 0, 0, 1, 0, 2, 2 }) row.Add(new Tile(worn[slot]));
            }
            else for (int i = 0, n = CurrentTwist == ClimbTwist.FullHand ? Slots : 6; i < n; i++) row.Add(new Tile(Draw()));
            Next = Draw();
            Wave = 1;
            LineUp(Wave);
            // A setup climb's later floors start at once: wave 1 is already walking in. So does a first climb's floor 1:
            // nothing waits for a click.
            if (plans != null && (Floor > 1 || LessonFloor)) State = Phase.Fighting;
        }

        void LineUp(int wave)
        {
            if (plans != null) { LineUpPlanned(wave); return; }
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

        /// <summary>Tests and drivers: take a worn mask's next level, offered or not (its card in the offer counts as
        /// taken). It always uses up a pick. The game takes cards with Pick.</summary>
        public bool Choose(int kind)
        {
            if (State != Phase.Choosing || kind < Bow || kind >= Kinds || !Wears(kind)) return false;
            int i = offer.FindIndex(c => c.Kind == kind && !c.Line && !c.Taken);
            if (i >= 0) return Pick(i);
            // A mask at its last level takes the pick and stays as it is.
            if (Levels[kind] < MaxLevel) Levels[kind]++;
            AfterPick();
            return true;
        }

        void Spawn(float x)
        {
            if (plans != null) { SpawnPlanned(x); return; }
            bool boss = Floor == Last && roster[spawned] == 10;
            bool heavy = Pack.Count == 0;
            int hp = boss ? 910 : (36 + Floor * 21) * (heavy ? 3 : 1);
            if (Floor == 2 && spawned == 0) hp = 360;
            Pack.Add(new Foe { Id = spawned, Source = roster[spawned], Boss = boss, X = x, Full = hp, Hp = hp,
                Speed = 126 + 24 * Floor + random.Next(35), Mass = boss ? 2.4f : heavy ? 1.38f : 1f, Side = NextSide() });
            spawned++;
        }

        int lastSide = -1;
        // The side with fewer standing gets the next monster; on a tie the other side from the last one. Never the random
        // stream, so the draws stay as they were.
        int NextSide()
        {
            int right = 0, leftSide = 0;
            foreach (var o in Pack) if (o.Hp > 0) { if (o.Side > 0) right++; else leftSide++; }
            int side = right < leftSide ? 1 : leftSide < right ? -1 : -lastSide;
            return lastSide = side;
        }

        public int Span(int start)
        {
            int n = 1;
            // A frozen block stands alone: nothing joins across it.
            if (row[start].Ice > 0) return 1;
            while (n < 3 && start + n < row.Count && row[start+n].Kind == row[start].Kind && row[start+n].Ice <= 0) n++;
            return n;
        }

        public bool Bridges(int start, int count) => start > 0 && start + count < row.Count &&
            row[start-1].Kind == row[start+count].Kind && row[start].Kind != row[start-1].Kind &&
            row[start-1].Ice <= 0 && row[start+count].Ice <= 0;

        // A setup climb takes a block at every moment of a floor: a shot fired before the next wave is in sight flies on
        // into it. The old climb wants a leader on screen.
        public bool CanPlay => (State == Phase.Waiting || State == Phase.Fighting) && (plans != null || Attacker?.Visible == true);

        public bool Play(int index)
        {
            if (!CanPlay || index < 0 || index >= row.Count) return false;
            int start = 0;
            while (start + Span(start) <= index) start += Span(start);
            // A frozen block cannot be cast.
            if (row[start].Ice > 0) return false;
            State = Phase.Fighting;
            int size = Span(start);
            int kind = row[start].Kind;
            ThawBeside(start, size);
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
            int power = GroupPower(kind, size);
            if (gifts != 0) power += 25;
            bool arrows = Has(effects, Bow);
            int pierce = GroupReach(kind, size);
            if (arrows) pierce += Levels[Bow] == 4 ? 6 : 1;
            int count = arrows && Levels[Bow] >= 3 ? 3 : arrows && Levels[Bow] >= 2 ? 2 : 1;
            // Ranger's own line: a Ranger triple fires one more arrow.
            if (kind == Bow && size == 3 && Sig(Bow)) count++;
            // Timing belongs to the click. A volley fired on the way up cannot catch the crest in transit.
            var first = Launch(kind, effects, power, pierce, size, 0);
            var lead = Attacker;
            var skip = lead != null && (lead.Airborne || Lifting) ? lead : null;
            // A single lifts the leader (the nearest; a Ram single shoves it instead); a group smashes a charger in reach of
            // its gate (any charger in the stream, first), else the leader at its crest.
            var rush = Charger;
            Foe mark = size < 2 ? null : rush != null && rush.InReach && size >= SmashSize ? rush :
                lead != null && lead.AtCrest ? lead : null;
            if (size == 1) first.Launcher = kind != Ram || plans == null;
            // The Thornheart's charge turns only for a triple: a pair flies on as a plain hit.
            else if (mark != null)
            {
                first.Aim = mark;
                first.Precision = mark.InReach ? mark.RushPrecision :
                    1 - Math.Abs(mark.Lift) / CrestSpeed;
                first.Speed = (mark.X - HandX) / AimFlight;
                first.Wait = 0;
                mark.Aimed = true;
            }
            if (first.Aim == null) first.Skip = skip;
            for (int i = 1; i < count; i++) Launch(kind, effects, power/2, pierce, size, i * .105f).Skip = skip;
            CastRule(kind, size, first);
            if (first.Aim != null) first.Shove = 0;
            // Any other cast ends a Ram streak.
            if (kind != Ram) { Streak = 0; StreakLeft = 0; }
            if (Has(effects, Storm)) CallBolts(size);
            // Frost is best in pairs in a setup climb: from L3 a pair or a triple stops the leader's swing.
            if (kind == Frost && (plans == null ? size == 3 : size >= 2) && Levels[Frost] >= 3 && lead?.Visible == true) StunFoe(lead, FrostStun);
            return true;
        }

        public static bool Has(int effects, int kind) => (effects & (1 << kind)) != 0;
        Shot Launch(int kind, int effects, int damage, int reach, int size, float wait, float from = HandX)
        {
            var shot = new Shot { X = from, From = from, Kind = kind, Effects = effects, Power = damage,
                Left = reach, Size = size, Wait = wait + .085f, Speed = ShotSpeed[kind] };
            Shots.Add(shot);
            return shot;
        }

        public bool Defend()
        {
            // A charge breaks through a raised guard. Only a group in the strip turns it. In the stream a guard raised while a
            // charge comes still stands for the swing after it (the charge passes through it).
            if (State != Phase.Fighting || Rest > 0 || Break > 0 || (plans == null && Unblockable)) return false;
            Guard = GuardTime;
            Rest = RestTime;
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
                else Focus = Math.Min(FocusMax, Focus + step*.36f);
                Step(Slowing ? step*.25f : step);
            }
        }

        void Step(float dt)
        {
            elapsed += dt;
            StepStreak(dt);
            Guard = Math.Max(0, Guard-dt);
            Rest = Math.Max(0, Rest-dt);
            if ((draw += plans != null && Refill && row.Count <= 2 ? 2*dt : dt) >= DrawPeriod)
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
                    // A single (a soul's shot too) bounces off armour: no damage, nothing sticks. It still lifts and shoves.
                    bool bounce = e.Armored && s.Size == 1;
                    if (bounce) Events.Add((Effect.Bounce, e, s.Kind + (s.Caster != null ? 16 : 0)));
                    else
                    {
                        // A pair or a triple breaks the armour first, so what it carries sticks.
                        if (e.Armored) Crack(e);
                        Apply(e, s.Effects, s.Size);
                        if (s.Kind == Fang && s.Size >= 2 && plans != null) Bite(e, s);
                        else if (s.Kind == Fang && plans != null) FangHit(e, s.Power);
                        else Hit(e, s.Power, Effect.Hit);
                    }
                    // Ram: the first monster struck is shoved back into the one behind it.
                    if (s.Shove > 0 && e.Hp > 0 && e.Velocity == 0 && e.Height == 0 && !e.Rushing)
                    {
                        Shove(e, s.Shove, s.Effects, bounce);
                        s.Shove = 0;
                    }
                    if (s.Launcher && e == Attacker && e.Hp > 0 && e.CanLift)
                    {
                        e.Airborne = true;
                        // The bow flicks low, Fire pops higher, and a soul hangs longest. Weight shortens all three.
                        e.LaunchSpeed = LaunchOf[s.Kind] / (float)Math.Sqrt(e.Mass);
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
                    Hit(e, plans == null ? 6 : Math.Max(1, e.Heat), Effect.Burn);
                }
            }
            Reap();
            StepBoss(dt);
            Walk(dt);
            Reap();
            if (Health == 0) State = Phase.Lost;
            else if (plans != null) Flow();
            else if (Pack.Count == 0)
            {
                Shots.Clear();
                Guard = 0;
                if (Kills == Total) { if (Floor == Last) State = Phase.Won; else OpenCards(); }
                else Break = 2 * DrawPeriod;
            }
        }

        void Apply(Foe e, int effects, int size = 1)
        {
            // Nothing sticks to armour; whatever breaks it cracks it before this.
            if (e.Armored) return;
            if (Has(effects, Fire))
            {
                // A setup climb's burn keeps the hottest flame on it while it burns (Fire's own line: a triple's is hotter).
                int heat = size >= 3 && Sig(Fire) ? HotHeat : Heat[Math.Max(1, Math.Min(3, size)) - 1];
                e.Heat = Math.Max(e.Burn > 0 ? e.Heat : 0, heat);
                e.Burn = 3.1f;
                if (e.Tick <= 0) e.Tick = .72f;
            }
            if (Has(effects, Dead))
            {
                e.Cursed = true;
                e.Curses = Math.Min(3, e.Curses + 1);
            }
            if (effects >> Thorn != 0) ApplyNew(e, effects, size);
        }

        void Smash(Shot s)
        {
            var e = s.Aim;
            e.Airborne = e.Aimed = false;
            // A smash is a pair or a triple: the armour breaks as it lands, not when the body comes down.
            if (e.Armored) Crack(e);
            Apply(e, s.Effects, s.Size);
            e.Winding = 0;
            e.Impact = (int)(s.Power * (2.5f + s.Precision));
            if (e.Chill > 0 && Levels[Frost] >= 2) e.Impact = (int)(e.Impact * Brittle);
            e.Chain = s.Effects;
            if (e.Rushing)
            {
                e.Rushing = false;
                Toss(e, 1040 + 100*s.Size + 655*s.Precision);
                // The Thornheart turned stands open: stunned through its fall and a moment more, taking half again. Set here,
                // not by StunFoe, which leaves a body in a crash alone.
                if (e.Boss && Move == BossMove.Charge)
                {
                    e.Open = OpenTime;
                    e.Stun = Math.Max(e.Stun, OpenStun);
                }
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
            // Every hit that is not a single's shot (those bounce before this) breaks armour, then lands in full.
            if (e.Armored && damage > 0) Crack(e);
            // A turned Thornheart stands open: it takes half again.
            if (e.Open > 0) damage = damage * 3 / 2;
            e.Hp -= damage;
            Events.Add((effect, e, damage));
        }

        void Crack(Foe e)
        {
            e.Armored = false;
            Events.Add((Effect.Crack, e, 0));
        }

        void Reap()
        {
            // Remove before spreading a blast so a chain can never hit or raise the same enemy twice.
            for (int i = 0; i < Pack.Count;)
            {
                var e = Pack[i];
                if (e.Hp > 0) { i++; continue; }
                Pack.RemoveAt(i);
                // A called heavy is not one of the floor's count.
                if (!e.Called) Kills++;
                Events.Add((Effect.Death, e, 0));
                if (e.Boss || e.Called) BossDied(e);
                if (e.Cursed && Allies.Count < (Sig(Dead) ? 3 : 2) && !Broken(Dead))
                {
                    e.Raised = new Ally { Source = e.Source, Wait = .35f, Hits = plans == null ? 3 : SoulShots[Math.Max(1, Math.Min(3, e.Curses)) - 1] };
                    Allies.Add(e.Raised);
                    if (Levels[Dead] >= 4) MendWeakest(7);
                }
                // Thorns burst into the monster behind; a chilled body shatters over the rest of the line.
                bool spread = (e.Thorns > 0 || e.Chill > 0) && DeathSpread(e, i);
                if (e.Burn <= 0 || Levels[Fire] < 2) { if (spread) i = 0; continue; }
                Events.Add((Effect.Blast, e, 0));
                foreach (var other in Pack)
                {
                    if (!other.Visible || other.Aimed || other.Impact > 0 || Math.Abs(other.X - e.X) > 235) continue;
                    if (Levels[Fire] >= 3) { other.Burn = 3.1f; other.Tick = .72f; other.Heat = Math.Max(other.Heat, Heat[1]); }
                    Hit(other, Levels[Fire] >= 4 ? 72 : 32, Effect.Hit);
                }
                i = 0;
            }
        }

        void Walk(float dt)
        {
            // A setup climb's monsters come as a stream (MaskClimb.Stream.cs); the old fixed climb keeps its queue.
            if (plans != null) { WalkStream(dt); return; }
            // Keep the pack ordered. A parry transfers momentum down the line, never rolls a hit chance.
            float limit = Front;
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
                else if (e.Rushing)
                {
                    if (!e.Aimed) e.Winding = Math.Min(Windup,chilled ? e.Winding + dt*ChillRate*Windup/e.RushDuration :
                        e.Winding + dt*Windup/e.RushDuration);
                    e.X = RushX(e.Stride);
                }
                else if (e.Airborne)
                {
                    // No hang for an aimed shot (2026-12-21: any hold reads as lag): the body flies on at full speed and the
                    // aimed shot is quick enough (AimFlight) to meet it in the air.
                    e.Height += e.Lift*dt - Gravity*dt*dt*.5f;
                    e.Lift -= Gravity*dt;
                    if (e.Height <= 0)
                    {
                        e.Height = e.Lift = 0;
                        e.Airborne = false;
                    }
                }
                else if (e.Velocity > 0 || e.Height > 0) Thrown(e, i, i+1 < Pack.Count ? Pack[i+1] : null, dt);
                else if (e.Recover <= 0 && !stunned)
                {
                    // The old fixed climb's queue: each closes up behind the one ahead at its walk.
                    e.X -= chilled || e.Thorns > 0 ? dt * e.Speed * Pace(e) : dt * e.Speed;
                }
                e.X = Math.Max(limit, e.X);
                // Leave room for actual contact. Walking spacing would push the next foe along for free.
                if (e.Hp <= 0) continue;
                // The leader goes for the nearest standing mask, worked out again every tick (a mask breaks or comes
                // back, the view turns two-sided), so the mark on it is always where the swing lands.
                if (i == 0) e.Target = Aim(e);
                limit = e.X + (e.Boss ? 152 : 118) - (e.Velocity > 0 || e.Impact > 0 || (!e.Airborne && e.Height > 0) ? 92 : 0);
                if (i != 0 || e.X > Front + .1f || e.Recover > 0 || e.Airborne || e.Height > 0 || e.Aimed) continue;
                if (stunned && !e.Rushing) continue;
                if (!e.Rushing) e.Winding += chilled ? dt*ChillRate : dt*e.Haste;
                if (e.Winding < Windup) continue;
                Swing(e);
            }
        }

        /// <summary>A body thrown back (or falling after a toss): it flies, and may strike `other`, the monster behind it.</summary>
        void Thrown(Foe e, int i, Foe other, float dt)
        {
            e.X += e.Velocity * dt;
            if (e.X >= Edge-55) { e.X = Edge-55; e.Velocity = 0; }
            e.Velocity = Math.Max(0, e.Velocity - (e.Impact > 0 ? 520 : 1450)*dt);
            e.Lift -= 1450*dt;
            e.Height = Math.Max(0, e.Height + e.Lift*dt);
            bool bumped = false;
            if (other != null && e.Velocity > 120)
            {
                float gap = other.X - e.X;
                float reach = (e.Boss ? 148 : 112) - (e.Impact > 0 ? 34 : 0);
                if (gap < reach && e.Height < 79 && other.Visible && other.Velocity < e.Velocity && other.Impact == 0)
                {
                    int damage = (int)(e.Velocity*(e.Chain != 0 ? .178f : .065f));
                    // A body thrown into armour breaks it as it strikes.
                    if (other.Armored && damage > 0) Crack(other);
                    Apply(other, e.Chain);
                    if (e.Chain != 0)
                    {
                        if (other.Chill > 0 && Levels[Frost] >= 2) damage = (int)(damage * Brittle);
                        // No hit stop: the struck body is thrown on the same tick (2026-12-21).
                        other.Impact = damage;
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
                // Smashed, thrown back by a block or crashed: its thorns burst. A dead one's wait for Reap.
                if (e.Thorns > 0 && e.Hp > 0) Burst(e, i);
            }
            if (e.Velocity <= 0) e.Chain = 0;
        }

        /// <summary>A wound-up swing (or a charge at its end) lands on the mask it goes for.</summary>
        void Swing(Foe e)
        {
            bool charged = e.Rushing;
            e.Rushing = false;
            e.Winding = 0;
            e.Planned = false;
            landed = elapsed;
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
            else if (Warded(e, e.Target)) StoneSpiked(e, e.Target);
            else
            {
                int damage = plans == null ? (e.Boss ? 36 : 10 + 3*Floor) : SwingDamage(e);
                // An unanswered charge lands with its run-up. The Thornheart's costs one swing, half under a raised guard.
                bool thorn = charged && e.Boss && Move == BossMove.Charge, softened = thorn && Guard > 0;
                if (charged) damage = thorn ? (softened ? damage/2 : damage) : damage*3/2;
                if (softened) Guard = 0;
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
                StoneSpiked(e, e.LastHit);
            }
        }
        /// <summary>The mask a monster's swing lands on, from the climb's state alone (never the random stream): Stone while
        /// it stands, else the nearest standing mask of the row from the monster's side (worn[0] first; from the left in a
        /// two-sided climb, worn[2] first).</summary>
        public int Aim(Foe e)
        {
            // Stone draws the swings while it stands.
            if (plans != null && Wears(Stone) && !Broken(Stone)) return Stone;
            bool left = TwoSided && e.Side < 0;
            for (int n = 0; n < 3; n++)
            {
                int k = worn[left ? 2 - n : n];
                if (!Broken(k)) return k;
            }
            return worn[0];
        }

        void BreakMask(int kind, Foe by)
        {
            Events.Add((Effect.Break, by, kind));
            // Its blocks crumble out of the row and its souls go with it.
            row.RemoveAll(t => t.Kind == kind);
            Wards[kind] = 0;
            if (kind == Ram) { Streak = 0; StreakLeft = 0; }
            if (kind == Dead) Allies.Clear();
            foreach (var e in Pack) if (e.Target == kind) e.Target = -1;
        }

        void MendWeakest(int amount)
        {
            int weakest = -1;
            foreach (int k in worn)
                if (!Broken(k) && (weakest < 0 || Masks[k] * Full(weakest) < Masks[weakest] * Full(k))) weakest = k;
            if (weakest >= 0) Masks[weakest] = Math.Min(Full(weakest), Masks[weakest] + amount);
        }

        static void Toss(Foe e, float impulse)
        {
            e.Velocity = impulse/e.Mass;
            e.Lift = Math.Min(390, e.Velocity*.48f);
            e.Winding = 0;
        }
    }
}
