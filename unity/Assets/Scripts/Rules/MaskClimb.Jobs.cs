using System;

namespace Drakepg.Rules
{
    // What each mask is for (2026-12-20): a job (Tank, Physical, Magic) and the group size it is best cast in (ones, pairs,
    // threes), made true in the numbers of a setup climb through the power and reach of each group size. And the four
    // masks after Frost: Stone and Shell keep the masks alive, Ram shoves, Fang bites. The old fixed climb
    // (new MaskClimb(seed)) keeps its own numbers.
    public sealed partial class MaskClimb
    {
        public enum Job { Tank, Physical, Magic }

        // By mask id: Ranger, Fire, Necromancer, Thorn, Storm, Frost, Stone, Shell, Ram, Fang.
        public static readonly Job[] JobOf =
            { Job.Physical, Job.Magic, Job.Magic, Job.Physical, Job.Magic, Job.Magic, Job.Tank, Job.Tank, Job.Physical, Job.Physical };
        // The group size each mask is best cast in: 1, 2 or 3.
        public static readonly int[] BestOf = { 3, 3, 1, 3, 2, 2, 1, 3, 1, 2 };

        /// <summary>The gold edge on the row: a joined piece of its mask's best size or longer. Cast, it brings the other two
        /// masks (MaskClimb.Team.cs). A mask that is best as singles has none.</summary>
        public static bool GoldPiece(int kind, int size) => BestOf[kind] > 1 && size >= BestOf[kind];

        // Stone has half again the health of the others.
        public static int StoneFull => MaskFull * 3 / 2;
        public static int FullOf(int kind) => kind == Stone ? StoneFull : MaskFull;

        // A group's power as a multiple of the mask's power per block, by best count and group size (1, 2, 3; 4 and
        // 5 with the Long pieces card, up to 7 with the Ranger leading as well).
        // Ones: a group is about one cast. Pairs: the pair is worth more than three singles; a third block adds a little.
        // Threes: the triple is worth more than four singles.
        static readonly float[][] SizePower = { new[] { 1, 1.25f, 1.5f, 1.8f, 2.1f, 2.4f, 2.7f }, new[] { 1, 3.4f, 3.65f, 5.6f, 7, 8.2f, 9.6f }, new[] { 1, 2, 4.2f, 6.4f, 8.8f, 11.4f, 14 } };
        // How many monsters a group's shot goes through.
        static readonly int[][] SizeReach = { new[] { 1, 1, 1, 2, 2, 2, 3 }, new[] { 1, 2, 2, 3, 4, 5, 6 }, new[] { 1, 2, 5, 7, 9, 11, 13 } };

        int GroupPower(int kind, int size) =>
            plans == null ? PowerOf[kind] * size + (size == 3 ? 18 : 0) : (int)Math.Round(PowerOf[kind] * SizePower[BestOf[kind] - 1][size - 1]);
        int GroupReach(int kind, int size) =>
            plans == null ? (size == 3 ? 5 : size) : kind == Fang || kind == Stone ? 1 : SizeReach[BestOf[kind] - 1][size - 1];

        // Fire: a setup climb's burn grows with the group that lit it (damage a tick); the old climb burns 6.
        static readonly int[] Heat = { 2, 5, 10 };
        // Fire's own line (third mastery step): a triple's burn.
        public const int HotHeat = 15;

        // Necromancer in a setup climb: a soul's shots by the curses on its monster (1, 2, 3): singles in a row pay most.
        public static readonly int[] SoulShots = { 3, 7, 12 };

        // Stone: what a cast mends (L2 more), the health a broken mask comes back with (L3), what a swing at Stone costs
        // the monster that swung (L4).
        public const int StoneRebuild = 12, StoneSpikes = 24;
        // With the leaping hits a row is cast twice as often as it used to be, so a cast mends less.
        internal static int MendOne = 3, MendMore = 5;
        // A fused piece is cast far more often, so what it mends and how long its wards last is this share.
        internal static float FusedCare = .35f;
        float Care(int kind) => Jumps && IsFused(kind) ? FusedCare : 1;
        public static int StoneMend => Jumping ? MendOne : 6;
        public static int StoneMendMore => Jumping ? MendMore : 10;
        // Shell: what a breaking ward does to the monsters near it (L4).
        public const int SplinterHit = 30;
        // Ram: a streak holds while the next Ram single comes within StreakTime; each step adds ShoveHit to the crash.
        public const float StreakTime = 4f;
        public const int ShoveHit = 16, StreakCap = 3, StreakCapMore = 5;

        // Shell's wards: per mask id, the swings each ward still stops.
        public readonly int[] Wards = new int[Kinds];
        // A ward fades (2026-12-23: with the leaping hits every mask always had one and nothing ever hurt, 80 of 80 climbs), so it
        // is cast when a blow is coming. Seconds a fresh one lasts, and what is left of each.
        internal static float WardTime = 2.2f;
        public readonly float[] WardLeft = new float[Kinds];
        readonly float[] wardSpan = new float[Kinds];
        /// <summary>The share of its time a mask's ward has left (1 where wards do not fade).</summary>
        public float WardFade(int kind) => !Jumps || wardSpan[kind] <= 0 ? 1 : Math.Max(0, Math.Min(1, WardLeft[kind] / wardSpan[kind]));
        /// <summary>The mask has a ward now that still stands when this monster's blow lands.</summary>
        bool WardedFrom(Foe e) => Wards[e.Target] > 0 && (!Jumps || WardLeft[e.Target] >= (e.Rushing ? e.ChargeLeft : e.SwingIn));
        void StepWards(float dt)
        {
            if (!Jumps) return;
            foreach (int k in worn)
                if (Wards[k] > 0 && (WardLeft[k] -= dt) <= 0) { Wards[k] = 0; WardLeft[k] = 0; }
        }
        // Ram's streak and its seconds left.
        public int Streak { get; private set; }
        public float StreakLeft { get; private set; }

        int StreakMax => Levels[Ram] >= 2 ? StreakCapMore : StreakCap;

        /// <summary>A cast's own rule that is not a shot (Stone's mend, Shell's wards, Ram's streak), at the moment of the cast.</summary>
        void CastRule(int kind, int size, Shot first)
        {
            if (plans == null) return;
            // Ram singles in a row build the streak; any Ram group ends it. A streak not fed in time is gone.
            if (kind == Ram)
            {
                if (size == 1)
                {
                    // Ram's own line: a new streak starts at 2.
                    Streak = StreakLeft > 0 ? Math.Min(StreakMax, Streak + 1) : Sig(Ram) ? 2 : 1;
                    StreakLeft = StreakTime;
                    first.Shove = Streak;
                }
                else
                {
                    Streak = 0;
                    StreakLeft = 0;
                    first.Shove = 1;
                }
            }
            if (kind == Stone) StoneCast();
            if (kind == Shell && size >= 2) WardCast(size);
        }

        void StoneCast()
        {
            // From L3 a broken mask comes back first; else the weakest mask is mended, whatever the group's size.
            if (Levels[Stone] >= 3)
                foreach (int k in worn)
                    if (Broken(k))
                    {
                        Masks[k] = StoneRebuild;
                        Events.Add((Effect.Mend, null, k + 16 * StoneRebuild));
                        return;
                    }
            int weakest = Weakest(false);
            if (weakest < 0) return;
            int was = Masks[weakest];
            Masks[weakest] = MendedTo(weakest);
            Deed(Stone, Masks[weakest] - was);
            Events.Add((Effect.Mend, null, weakest + 16 * (Masks[weakest] - was)));
        }

        // The health of a mask after a Stone cast on it.
        int MendedTo(int k) => Math.Min(Full(k), Masks[k] + (int)Math.Ceiling((Levels[Stone] >= 2 ? StoneMendMore : StoneMend) * Care(Stone)) + (Sig(Stone) ? 4 : 0));

        /// <summary>What a cast of this mask does for his own (CastRule), for the preview: whom Stone mends, whom Shell shields.</summary>
        void ShowCare(CastPreview into, int kind, int size)
        {
            if (plans == null) return;
            if (kind == Stone)
            {
                int at = -1;
                if (Levels[Stone] >= 3) foreach (int k in worn) if (at < 0 && Broken(k)) at = k;
                into.MendBy = at >= 0 ? StoneRebuild : (at = Weakest(false)) >= 0 ? MendedTo(at) - Masks[at] : 0;
                into.Mends = into.MendBy > 0 ? at : -1;
            }
            else if (kind == Shell && size >= 2)
            {
                int one = size == 3 ? -1 : Weakest(true);
                if (size < 3 && one < 0) one = Weakest(false);
                foreach (int k in worn) if (!Broken(k) && (size == 3 || k == one)) into.Shields |= 1 << k;
            }
        }

        /// <summary>The worn mask with the smallest share of its health (not broken); a tie goes to the leader's aim.
        /// `unwarded`: only masks with no ward on them.</summary>
        int Weakest(bool unwarded)
        {
            int best = -1;
            float bestShare = 2;
            int aim = Striker?.Target ?? -1;
            foreach (int k in worn)
            {
                if (Broken(k) || (unwarded && Wards[k] > 0)) continue;
                float share = Masks[k] / (float)Full(k);
                if (best < 0 || share < bestShare - 1e-4f || (Math.Abs(share - bestShare) <= 1e-4f && k == aim)) { best = k; bestShare = share; }
            }
            return best;
        }

        void WardCast(int size)
        {
            lent = -1;
            int charges = Levels[Shell] >= 3 ? 2 : 1;
            if (size == 3)
            {
                // Shell's own line: a triple's wards hold one more swing.
                if (Sig(Shell)) charges++;
                foreach (int k in worn) Ward(k, charges);
                return;
            }
            int k1 = Weakest(true);
            if (k1 < 0) k1 = Weakest(false);
            if (k1 >= 0) Ward(k1, charges);
        }

        void Ward(int kind, int charges)
        {
            if (Broken(kind)) return;
            // One cast while the last still stands begins its time again.
            float lasts = WardTime * Care(Shell);
            if (Jumps && Wards[kind] > 0) WardLeft[kind] = wardSpan[kind] = Math.Max(WardLeft[kind], lasts);
            if (Wards[kind] >= charges) return;
            Wards[kind] = charges;
            WardLeft[kind] = wardSpan[kind] = lasts;
            Events.Add((Effect.Ward, null, kind));
        }

        /// <summary>A swing (or a charge) on a warded mask: the ward takes all of it. False when there is no ward.</summary>
        bool Warded(Foe e, int kind)
        {
            if (plans == null || kind < 0 || Wards[kind] <= 0) return false;
            Wards[kind]--;
            Events.Add((Effect.Warded, e, kind));
            Deed(Shell);
            e.Recover = .66f;
            // L2: the warded swing is thrown back.
            if (Levels[Shell] >= 2)
            {
                Toss(e, 980);
                e.Counter = true;
            }
            // L4: the ward that breaks hits the monsters near the leader.
            if (Wards[kind] == 0 && Levels[Shell] >= 4)
                foreach (var other in Pack)
                    if (Open(other) && Math.Abs(other.X - e.X) <= 235 && SameRoad(e, other)) Hit(other, SplinterHit, Effect.Hit);
            return true;
        }

        /// <summary>Ram: the leader is shoved back into the monster behind it. Its crash grows with the streak. `bounced`:
        /// the single met armour, so it is thrown as always but its own crash does nothing to it.</summary>
        void Shove(Foe e, int streak, int effects, bool bounced = false)
        {
            float push = Levels[Ram] >= 3 ? 1.5f : 1;
            Toss(e, 620 * push);
            e.Lift = Math.Min(e.Lift, 160);
            e.Impact = bounced ? 0 : (int)(ShoveHit * streak * push);
            e.Chain = effects;
            Events.Add((Effect.Shove, e, streak));
            Deed(Ram);
            // L4: the monster behind takes the crash too.
            if (Levels[Ram] >= 4 && e.Impact > 0)
            {
                int i = Pack.IndexOf(e);
                for (int j = i + 1; j < Pack.Count; j++)
                    if (Open(Pack[j]) && SameRoad(e, Pack[j])) { Hit(Pack[j], e.Impact, Effect.Crash); break; }
            }
        }

        /// <summary>Fang: a pair bites twice, the second bite for double (L3 triple); L4 also bites the monster behind.</summary>
        void Bite(Foe e, Shot s)
        {
            // The pair's power is one bite and a double one; L3 adds a third bite's worth to the second.
            int first = s.Power / 3, second = s.Power - first + (Levels[Fang] >= 3 ? first : 0);
            var behind = Levels[Fang] >= 4 ? NextOpen(e) : null;
            FangHit(e, first);
            FangHit(e, second);
            // Fang's own line: a pair bites a third time.
            if (Sig(Fang)) FangHit(e, first);
            if (behind != null && behind.Hp > 0) { FangHit(behind, first); FangHit(behind, second); }
        }

        /// <summary>A Fang hit; from L2 a killing bite carries what is left into the next monster.</summary>
        void FangHit(Foe e, int damage, Effect effect = Effect.Hit)
        {
            if (e.Hp <= 0)
            {
                e = NextOpen(e);
                if (e == null) return;
            }
            int over = damage - e.Hp;
            Hit(e, damage, effect);
            if (e.Hp <= 0) Deed(Fang);
            if (over <= 0 || Levels[Fang] < 2) return;
            var next = NextOpen(e);
            if (next != null) Hit(next, over, effect);
        }

        Foe NextOpen(Foe e)
        {
            int i = Pack.IndexOf(e);
            for (int j = i + 1; j < Pack.Count; j++) if (Open(Pack[j]) && SameRoad(e, Pack[j])) return Pack[j];
            return null;
        }

        /// <summary>A swing landed on Stone: from L4 its spikes hurt the monster that swung.</summary>
        void StoneSpiked(Foe e, int kind)
        {
            if (plans == null || kind != Stone || Levels[Stone] < 4 || e.Hp <= 0) return;
            e.By = null;
            Hit(e, StoneSpikes, Effect.Hit);
        }

        /// <summary>Tests: play one group of `size` blocks of `kind` now, alone in the row (no gifts). A broken mask has no blocks.</summary>
        internal bool CastNow(int kind, int size)
        {
            if (Broken(kind) || !Wears(kind)) return false;
            row.Clear();
            for (int i = 0; i < size; i++) row.Add(new Tile(kind));
            return Play(0);
        }

        /// <summary>Tests: the floor starts without a cast.</summary>
        internal void StartNow()
        {
            if (State == Phase.Waiting) State = Phase.Fighting;
        }

        void StepStreak(float dt)
        {
            if (StreakLeft <= 0) return;
            StreakLeft = Math.Max(0, StreakLeft - dt);
            if (StreakLeft == 0) Streak = 0;
        }
    }
}
