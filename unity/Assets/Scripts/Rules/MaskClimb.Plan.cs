using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // A setup climb (new MaskClimb(seed, setup)): the tier's monsters drawn fresh, one twist on floors 2 to 4.
    public sealed partial class MaskClimb
    {
        sealed class FloorPlan
        {
            public int[] Source;
            public byte[] Role;
            // Start[w] is the first monster of wave w+1; Start[Waves] is the floor's count.
            public int[] Start;
            public bool[] Rush;
            // Armoured monsters (depth 2 and deeper).
            public bool[] Armor;
            // A small one's place in its pack, -1 for the others (MaskClimb.Crowd.cs); null on a floor without packs.
            public int[] File;
        }
        // Rear guard: the line is driven on from behind and walks faster.
        const float RearPace = 1.25f, RearLine = 1.2f;
        const byte Plain = 0, Heavy = 1, Chief = 2, Second = 3, Rear = 4, Runner = 5, Pupil = 6, Small = 7;

        // A first climb (Setup.Lessons). Floor 1 is three small waves, each with one thing to learn: one weak monster
        // that any click kills (click a block), two that a joined piece clears in one go (a piece is stronger), then a
        // sturdy one and one behind it, which reach the masks and swing (slowing time). All walk slower and
        // hit softly; the next wave comes when the one in front is all down. Floor 2 has no twist and no charger.
        public bool Lesson => Setup != null && Setup.Lessons && Setup.Tier == 1 && Depth == 1;
        bool LessonFloor => Lesson && Floor == 1;
        const float LessonPace = 1.15f, LessonFront = 1150;
        const int LessonHit = 4, PupilHp = 16;

        // Setup climbs never rest between waves. When the wave in front is down to its last monster, the next one's
        // monsters set off one after another from beyond the right edge (MaskClimb.Stream.cs), each at its own one speed all
        // the way to where it stops; over the last EaseIn px it eases to a stop (never slower than EaseFloor of its pace).
        // 2026-12-21: was a march at 3x, then 2.8x to a queue, then a plain walk ("they sprint, then they stop").
        // 2026-12-22: everything comes out of a far gate and walks the dark stretch first (March, MaskClimb.Crowd.cs).
        float EnterFrom => Edge + 130 + (LessonFloor ? LessonMarch : March);
        const float EaseIn = 75, EaseFloor = .22f;
        static float Ease(float gap) => Math.Max(EaseFloor, Math.Min(1, gap / EaseIn));
        // The quicker draw when the row runs low: there is always something to press (his "Waiting for cards suck", 2026-12-23).
        internal static bool Refill = true;
        internal static int LowRow = 2;
        internal static float LowDraw = 2;
        /// <summary>How much quicker blocks come while nobody is in the light. 1 since blocks may be pressed there too.</summary>
        internal static float RestDraw = 1;
        // Monsters' health in setup climbs, on top of HpScale: the walk-in gives free hits, so they come a little tougher
        // (1.3 before the crowd, which takes some of the casts).
        // 2026-12-23: .6 with the slow blocks, for about a third of the casts; 1 the same day, when blocks could be pressed on an
        // empty road and four masks left things there (with .6 a hand that takes whatever lies there won all three climbs).
        internal static float Tougher = 1;
        int lined;

        FloorPlan[] plans;
        readonly ClimbTwist[] twists = new ClimbTwist[Last + 1];
        readonly Random extra;

        // Spire floors per tier and climb floor. Chargers lead every wave after the first.
        static readonly int[][][] Pools = {
            new[] { new[] { 1, 2, 3 }, new[] { 1, 3, 4, 6 }, new[] { 3, 4, 6, 7, 8 }, new[] { 4, 6, 7, 8, 9 } },
            new[] { new[] { 11, 12, 13 }, new[] { 12, 13, 14 }, new[] { 13, 14, 16, 18 }, new[] { 14, 16, 18, 19 } },
            new[] { new[] { 21, 23, 24 }, new[] { 23, 24, 26 }, new[] { 24, 26, 27, 28 }, new[] { 26, 27, 28, 29 } }
        };
        /// <summary>The monsters that walk a floor (1 to 4) of a climb, as Tower.FloorDef numbers: the city stands them round its pins.</summary>
        public static IReadOnlyList<int> WalkersOf(int tier, int floor) => Pools[tier - 1][floor - 1];
        static readonly int[][] Chargers = { new[] { 2, 5 }, new[] { 11, 17 }, new[] { 21, 22 } };
        static readonly int[] Counts = { 12, 15, 18, 20 };
        // Higher tiers hit harder through health, speed and the size of a hit.
        static readonly float[] HpScale = { 1, 1.08f, 1.18f }, SpeedScale = { 1, 1.04f, 1.08f };
        static readonly int[] HitAdd = { 0, 1, 3 }, BossHp = { 910, 1000, 1400 }, BossHit = { 36, 42, 48 };
        // By climb, since Defend left the climb (2026-12-21: every plain swing lands unless a ward takes it or the monster
        // is stopped first). PlainWind: a plain monster's wind-up rate (below 1: a longer wind-up, so fewer swings land).
        // BossWind: the boss's own wind-up rate (the Stormcoil's haste on top). PlainHit and BossScale: how hard a plain
        // swing and the boss's swing land. Climb 1 at depth 1 is eased on top of these (MaskClimb.Ease.cs). Internal statics
        // so the bots can sweep them (ClimbStreamBot); the game never changes them.
        // THE BALANCE AFTER DEFEND, in one list: these four, MaskFull and Mend (MaskClimb.cs), SwingGap
        // (MaskClimb.Stream.cs), the climb-1 ease (MaskClimb.Ease.cs) and the hero's steps (ClimbGrowth.cs). Set with the
        // bots (skilled, learner, masher; ClimbStreamBot.Grid) on 2026-12-21.
        // 2026-12-22, climbs 2 and 3 were a wall for the learner: PlainHit there .35 and .33 to .2 and .16, the Stormcoil's
        // health 1150 to 1000. Boss health alone (620 and 720) reached the same wins but left a skilled player a 3 to 5 s
        // boss fight, half of the Frostbinder's without one freeze.
        // 2026-12-23: in climbs 2 and 3 they swing half again as often and each blow takes less: danger comes in small bites one
        // can answer, not in one late blow (as many climbs won, the health goes in more and smaller steps).
        // Later that day PlainHit .5, .16 and .13 to .28, .09 and .08: they take several good pieces now (EaseHp) and so more of
        // them reach the masks.
        internal static float[] PlainWind = { .8f, 1.2f, 1 }, BossWind = { .7f, .9f, .8f },
            PlainHit = { .28f, .09f, .08f }, BossScale = { .5f, .22f, .19f };
        // How much harder than its plain swing a monster's charge hits, climb by climb: one that nobody stops costs about a quarter
        // of a mask in every climb (2026-12-23; until then 3 to 6 of 44 in climbs 2 and 3: the loudest sign of the fight cost
        // nothing to ignore). As many climbs are won either way; it is the reason to keep two blocks joined.
        internal static float[] RushHit = { 2.7f, 7, 7 };
        /// <summary>The boss's wind-up rate in this climb.</summary>
        float BossRate => BossWind[Setup.Tier - 1];

        // The twist of a climb floor (None on floor 1 and in the old fixed climb).
        public ClimbTwist TwistOf(int floor) => plans == null || floor < 1 || floor > Last ? ClimbTwist.None : twists[floor];
        public ClimbTwist CurrentTwist => TwistOf(Floor);
        public ClimbTwist NextTwist => TwistOf(Floor + 1);
        static float DrawScale(ClimbTwist t) => t == ClimbTwist.SlowHands ? 1.25f : 1;

        void Plan()
        {
            int t = Setup.Tier - 1;
            var deck = new List<ClimbTwist> { ClimbTwist.Stampede, ClimbTwist.Swarm, ClimbTwist.SlowHands,
                ClimbTwist.TwinLeaders, ClimbTwist.RearGuard, ClimbTwist.FullHand };
            for (int f = 2; f <= Last; f++)
            {
                // Drawn even when forced, so a forced twist leaves the rosters as they were.
                int pick = extra.Next(deck.Count);
                var drawn = deck[pick];
                deck.RemoveAt(pick);
                var forced = Setup.Twists;
                twists[f] = forced != null && forced.Length > f - 2 ? forced[f - 2] : drawn;
            }
            // Depth 2 or more: floor 1 has a twist too, drawn after the others (so depth 1 draws as before). Never a
            // stampede (floor 1's first wave stands waiting, and climb 1 opens with its lesson there) and never a full hand
            // (floor 1 keeps its fixed opening row).
            if (Depth >= 2)
            {
                deck.Remove(ClimbTwist.Stampede);
                deck.Remove(ClimbTwist.FullHand);
                var drawn = deck[extra.Next(deck.Count)];
                var forced = Setup.Twists;
                twists[1] = forced != null && forced.Length > 3 ? forced[3] : drawn;
            }
            // "Hard floors" (a deep round's rule, "hard doors" while there were doors): floors 2 to 4 have the three hard ones.
            if (Merged && Setup.Run && Setup.Twists == null && Depth >= CurseDepth(ClimbCurse.HardDoors))
            {
                var hard = new List<ClimbTwist>(HardTwists);
                for (int f = 2; f <= Last; f++) { int at = extra.Next(hard.Count); twists[f] = hard[at]; hard.RemoveAt(at); }
            }
            // A first climb's floor 2 keeps one new thing (a piece at its mask's best size), so no twist there.
            if (Lesson) twists[2] = ClimbTwist.None;
            // Slow hands starves a newcomer of the one thing there is to do: never in a run's first climb.
            if (Lesson && Setup.Run)
                for (int f = 3; f <= Last; f++) if (twists[f] == ClimbTwist.SlowHands) twists[f] = deck[0];
            // The row fills up by itself while nobody is in the light (RestDraw), so a floor that only fills it said its name and did nothing
            // (seen on 2026-12-23): a quiet floor instead. Last, since the line above can deal one again.
            if (Jumping && Setup.Run && Setup.Twists == null)
                for (int f = 2; f <= Last; f++) if (twists[f] == ClimbTwist.FullHand) twists[f] = ClimbTwist.None;
            plans = new FloorPlan[Last];
            for (int f = 1; f <= Last; f++) plans[f - 1] = PlanFloor(f, twists[f], extra);
            // Drawn as usual first (so the stream for floors 2 to 4 is the same), then floor 1 is the lesson's.
            if (Lesson)
                plans[0] = new FloorPlan
                {
                    Source = new[] { 1, 3, 1, 2, 1 },
                    Role = new[] { Pupil, Plain, Plain, Heavy, Plain },
                    Start = new[] { 0, 1, 3, 5 },
                    Rush = new bool[Waves]
                };
        }

        FloorPlan PlanFloor(int f, ClimbTwist twist, Random draw)
        {
            int t = Setup.Tier - 1;
            int n = twist == ClimbTwist.Swarm ? Counts[f - 1] * 3 / 2 : Counts[f - 1];
            var p = new FloorPlan { Source = new int[n], Role = new byte[n], Start = new int[Waves + 1], Rush = new bool[Waves] };
            for (int w = 0; w <= Waves; w++) p.Start[w] = w == Waves ? n : w * (n / Waves);
            var pool = Pools[t][f - 1];
            for (int i = 0; i < n; i++) p.Source[i] = pool[draw.Next(pool.Length)];
            // The first climb opens with the lesson's wave.
            if (t == 0 && f == 1) Array.Copy(new[] { 1, 2, 1, 3 }, p.Source, 4);
            for (int w = 0; w < Waves; w++)
            {
                int s = p.Start[w], e = p.Start[w + 1];
                bool bossWave = f == Last && w == Waves - 1;
                p.Rush[w] = !bossWave && (w > 0 || twist == ClimbTwist.Stampede) && !(Lesson && f <= 2);
                int charger = Chargers[t][draw.Next(2)];
                if (p.Rush[w]) p.Source[s] = charger;
                if (bossWave) { p.Source[s] = ClimbBook.Boss[t]; p.Role[s] = Chief; }
                // Rear guard: a bigger heavy at the back. Stampede: lighter chargers lead every wave.
                if (twist == ClimbTwist.RearGuard) p.Role[e - 1] = Rear;
                else if (twist == ClimbTwist.Stampede && !bossWave) p.Role[s] = Runner;
                else if (!bossWave) p.Role[s] = Heavy;
                if (twist == ClimbTwist.TwinLeaders && s + 1 < e) p.Role[s + 1] = Heavy;
            }
            // The tier's mid boss walks behind the charger of floor 2's last wave.
            if (f == 2 && ClimbBook.MidBoss[t] != 0)
            {
                int s = p.Start[Waves - 1];
                p.Source[s + 1] = ClimbBook.MidBoss[t];
                p.Role[s + 1] = Second;
            }
            return p;
        }

        // A door was picked with another twist than the planned one: that floor is planned again, from a stream of its own.
        void Replan(int f, ClimbTwist twist)
        {
            twists[f] = twist;
            var draw = new Random(unchecked(Seed * 31337 + f * 977 + (int)twist));
            plans[f - 1] = PlanFloor(f, twist, draw);
            ArmourFloor(plans[f - 1], draw, ShieldsPerWave(f), ShieldWaves(f));
            AddPacks(plans[f - 1], f, twist);
        }

        void LineUpPlanned(int wave)
        {
            var p = plans[Floor - 1];
            lined = wave;
            BeatOf(p, wave);
            bool rush = p.Rush[wave - 1];
            // Only a first climb's very first monster stands waiting; everyone else walks in from the gate.
            bool march = !LessonFloor || wave > 1;
            float front = LessonFront;
            float gap = CurrentTwist == ClimbTwist.Swarm ? 150 : 174;
            int lead = Pack.Count;
            Foe first = null;
            for (; spawned < p.Start[wave];)
            {
                int file = p.File != null ? p.File[spawned] : -1;
                // A pack sets off together, its rows one behind the other; the next monster stands clear of its last row.
                float back = file > 0 ? file / Abreast * RowGap + file % Abreast * FileGap : 0;
                SpawnPlanned((march ? EnterFrom : front) + back);
                var e = Pack[Pack.Count - 1];
                if (march) e.Enter = 1;
                e.Rushing = rush && Pack.Count - 1 == lead;
                if (file > 0) { e.Side = first.Side; e.Speed = first.Speed; e.Delay = first.Delay; }
                else
                {
                    // One after another, the first at once.
                    PlanSetOff(e, Pack.Count - 1 == lead);
                    first = e;
                }
                if (file < 0 || spawned >= p.Start[wave] || p.File[spawned] <= 0) front += gap;
            }
            if (march && wave == 1) OpenOnTheMarch(lead);
        }

        // The rest of a setup climb's Step: the next wave sets off early, the wave count moves on when the front wave
        // is gone, and the floor ends with its last monster.
        void Flow()
        {
            var p = plans[Floor - 1];
            // A first climb's floor 1: the next wave sets off only when the one in front is all down.
            if (lined < Waves && (LessonFloor ? Ahead(p.Start[lined]) == 0 : Weight(p.Start[lined]) <= NextWaveAt || Steady && AllOut())) LineUpPlanned(lined + 1);
            while (Wave < lined && Ahead(p.Start[Wave]) == 0) Wave++;
            if (Pack.Count > 0) return;
            // A floor that runs straight on into the next keeps the shots in the air: they go on into its crowd.
            if (!Jumps || Floor == Last || StopsAfter(Floor))
            {
                foreach (var s in Shots) if (Jumps && (s.Way != null || s.Landed > 0 || s.X >= HangAt)) ComeBack(s);
                Shots.Clear();
            }
            FloorCleared();
            if (Floor == Last) State = Phase.Won;
            else OpenCards();
        }

        // Monsters left with an Id below end (the waves before it).
        int Ahead(int end)
        {
            int n = 0;
            foreach (var e in Pack) if (e.Id < end) n++;
            return n;
        }

        void SpawnPlanned(float x)
        {
            var p = plans[Floor - 1];
            int t = Setup.Tier - 1;
            byte role = p.Role[spawned];
            bool boss = role == Chief, elite = role == Second, heavy = role == Heavy, rear = role == Rear, runner = role == Runner, small = role == Small;
            float scale = HealthOf() * Tougher * HpScale[t] * ClimbGrowth.DepthHealth(Depth) * RunTough * (CurrentTwist == ClimbTwist.Swarm ? 2f / 3 : CurrentTwist == ClimbTwist.RearGuard && !rear ? RearLine : 1);
            int hp = boss ? (int)(BossHp[t] * Tougher * ClimbGrowth.DepthHealth(Depth) * RunTough * (Eased ? EaseBossHp : 1)) : (int)((36 + Floor * 21) * (heavy ? 3 : rear ? 4.5f : elite ? 5 : runner ? 1.35f : 1) * scale);
            if (small) hp = SmallHp;
            if (Floor == 2 && spawned == 0 && heavy) hp = (int)(360 * scale);
            // The lesson's first monster falls to any one block.
            if (role == Pupil) hp = PupilHp;
            float mass = boss ? 2.4f : elite ? 1.9f : rear ? 1.6f : heavy ? 1.38f : runner ? 1.1f : small ? .5f : 1f;
            // One speed for its whole walk (MaskClimb.Stream.cs); the same one draw from the plan's stream as before.
            // A pack is one more step quicker and takes no draw: every other monster keeps the speed it had.
            float speed = small ? WalkSpeed(1, false, 17) * SmallPace : WalkSpeed(mass, runner, extra.Next(35));
            Pack.Add(new Foe { Id = spawned, Source = p.Source[spawned], Boss = boss, Elite = elite, X = x, Full = hp, Hp = hp,
                Speed = speed, Mass = mass, Haste = boss ? BossRate : WindOf(),
                Armored = p.Armor != null && p.Armor[spawned], Needs = Jumps ? ShieldNeeds : 2, Side = NextSide(), Small = small, File = small ? p.File[spawned] : 0 });
            spawned++;
        }

        /// <summary>Armoured monsters a wave at `depth`: one per depth step past the first, three at most.</summary>
        public static int ArmouredPerWave(int depth) => depth < 2 ? 0 : depth < 4 ? 1 : depth < 7 ? 2 : 3;

        /// <summary>From depth 2: each wave's armoured monsters, from their own stream (the plan's draws stay as they
        /// were). Never the boss or the mid boss; the wave's leader only when the rest are too few.</summary>
        void PlanArmour(Random pick)
        {
            for (int f = 1; f <= plans.Length; f++) ArmourFloor(plans[f - 1], pick, ShieldsPerWave(f), ShieldWaves(f));
        }

        // A first climb's first shield comes alone on its floor (2026-12-23): one of each of three waves stood together at the masks
        // of whoever had not understood it yet, and he lost there (9 of 40 that only mash; 1 of 40 in any later climb 1).
        int ShieldWaves(int floor) => Lesson && floor == 2 ? 1 : Waves;

        void ArmourFloor(FloorPlan p, Random pick, int n, int waves)
        {
            if (n == 0) return;
            {
                p.Armor = new bool[p.Source.Length];
                for (int w = 0; w < waves; w++)
                {
                    int s = p.Start[w], e = p.Start[w + 1];
                    var rest = new List<int>();
                    for (int i = s + 1; i < e; i++) if (p.Role[i] != Chief && p.Role[i] != Second) rest.Add(i);
                    if (rest.Count < n && p.Role[s] != Chief && p.Role[s] != Second) rest.Add(s);
                    for (int k = 0; k < n && rest.Count > 0; k++)
                    {
                        int j = pick.Next(rest.Count);
                        p.Armor[rest[j]] = true;
                        rest.RemoveAt(j);
                    }
                }
            }
        }

        /// <summary>Tests: the armoured monsters planned on a floor.</summary>
        internal int ArmouredOn(int floor)
        {
            var a = plans?[floor - 1].Armor;
            int n = 0;
            if (a != null) foreach (bool b in a) if (b) n++;
            return n;
        }

        /// <summary>Tests: the planned boss and mid boss carry no armour.</summary>
        internal bool ArmouredBoss(int floor)
        {
            var p = plans[floor - 1];
            if (p.Armor == null) return false;
            for (int i = 0; i < p.Armor.Length; i++) if (p.Armor[i] && (p.Role[i] == Chief || p.Role[i] == Second)) return true;
            return false;
        }

        /// <summary>What this monster's coming blow takes off the mask it goes for, as things stand (0: a ward or the row's
        /// own guard takes it).</summary>
        public int BlowOf(Foe e)
        {
            if (plans == null || e.Hp <= 0 || e.Small || e.Target < 0 || WardedFrom(e) || GuardAt >= 0) return 0;
            int damage = SwingDamage(e);
            return e.Rushing && !(e.Boss && Move == BossMove.Charge) ? Charged(damage) : damage;
        }

        // (Cut off, not rounded: 1.5 is what "half again" always was.)
        int Charged(int damage) => plans == null ? damage * 3 / 2 : (int)(damage * RushHit[Setup.Tier - 1]);

        int SwingDamage(Foe e)
        {
            if (unhurt) return 0;
            int t = Setup.Tier - 1;
            float deeper = ClimbGrowth.DepthHit(Depth) * RunHard;
            if (e.Boss) return (int)Math.Round(BossHit[t] * BossScale[t] * deeper * (Eased ? EaseBossHit : 1));
            if (LessonFloor) return LessonHit;
            int damage = 10 + 3 * Floor + HitAdd[t];
            return (int)Math.Round((e.Elite ? damage * 3 / 2 : damage) * PlainHit[t] * deeper);
        }
    }
}
