using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The big block (2026-12-22, ours): every block cast fills a gauge, a chained block twice; full, a block with all three
    // masks on it drops into the row. Clicked, every standing mask makes its big move one after another, on every monster on
    // the field at the click. Earned by the block, never by the size of a piece, so no mask's best size earns it faster. It is a
    // block of the row and nothing else: it takes a slot, joins nothing, breaks no chain, waits as long as he likes (into
    // the next floor too) and cannot be frozen. While one waits the gauge rests. In a run only, and in a first climb from
    // floor 3, when the pieces, the gold edge and the chain have each had their moment.
    public sealed partial class MaskClimb
    {
        internal static float BigAt = 70;
        internal const float BigFirst = .12f, BigGap = .3f;
        // Damage of each mask's big move to every monster in sight (Fang: each of its bites on the nearest), a quarter more
        // a level. Stone and Shell strike nobody.
        internal static float BigScale = 1;
        internal static readonly int[] BigHits = { 80, 56, 52, 48, 72, 54, 0, 0, 54, 100 };
        internal const int BigBites = 3, BigWards = 2;
        struct Blow { public int Kind; public float Left; public List<Foe> At; }
        readonly List<Blow> blows = new List<Blow>();

        public bool HasBig => InRun && !(Lesson && Floor < 3);
        float built;
        /// <summary>How full the gauge is (0 to 1).</summary>
        public float Built => HasBig ? Math.Min(1, built / BigAt) : 0;
        /// <summary>The slot of the big block in the row (-1: none).</summary>
        public int BigSlot { get { for (int i = 0; i < row.Count; i++) if (row[i].Big) return i; return -1; } }
        /// <summary>Big blocks cast in this climb.</summary>
        public int BigCasts { get; private set; }

        void Build(int blocks, int links) { if (!Jumps && HasBig && BigSlot < 0) built += links > 0 ? 2 * blocks : blocks; }
        // With the jumping shots every hit fills the gauge (MaskClimb.Jumps.cs, CountHit); each big block of a run takes more.
        internal static float BigHitsFirst = 200, BigHitsMore = 70;
        int bigsBefore, bigsMade;
        /// <summary>The hits the next big block takes.</summary>
        public float BigHitsNeeded => BigHitsFirst + BigHitsMore * (bigsBefore + bigsMade);

        // Into the row as soon as there is room.
        void StepBig(float dt)
        {
            if (HasBig && built >= BigAt && row.Count < Room && BigSlot < 0)
            {
                built = 0;
                bigsMade++;
                row.Add(BigTile());
                Events.Add((Effect.BigBlock, null, 0));
            }
            for (int i = 0; i < blows.Count; i++)
            {
                var b = blows[i];
                if ((b.Left -= dt) > 0) { blows[i] = b; continue; }
                blows.RemoveAt(i--);
                if (!Broken(b.Kind)) Strike(b.Kind, b.At);
            }
        }

        // It carries a worn mask's kind only so that everything indexed by kind stays in range; Big is what counts.
        Tile BigTile() => new Tile(worn[1]) { Big = true };

        // Everyone on the road, those still in the dark as well: the ring shows them all, so "everyone" is what he sees
        // (Visible, the line for every other shot, lies further in). Not those still waiting behind the gate.
        public static bool InSight(Foe e) => e.Hp > 0 && !e.Aimed && e.Delay <= 0;
        // Everyone it was shown on is struck, one in the air or flying from a smash too; only a smash already on its way
        // to one (cast after the big block) keeps it for itself.
        static bool Struck(Foe e) => e.Hp > 0 && !e.Aimed;

        bool PlayBig(int at)
        {
            var seen = Pack.FindAll(InSight);
            // With nobody on the road at all it stays in the row: it would strike nothing.
            if (Jumps && seen.Count == 0) return false;
            State = Phase.Fighting;
            row.RemoveAt(at);
            BigCasts++;
            Events.Add((Effect.Big, null, 0));
            if (Has(RowCard.Afterglow)) foreach (int k in worn) Drop(k, RowCard.Afterglow, true);
            int n = 0;
            foreach (int k in Strikers()) blows.Add(new Blow { Kind = k, Left = BigFirst + BigGap * n++, At = seen });
            return true;
        }

        // Who strikes with it: the masks that stand, and the one that rides along on one of them (MaskClimb.Fuse.cs).
        IEnumerable<int> Strikers()
        {
            foreach (int k in worn)
            {
                if (Broken(k)) continue;
                yield return k;
                if (IsFused(k)) yield return fuseB;
            }
        }

        int BigDamage(int kind) => (int)Math.Round(BigScale * BigHits[kind] * (1 + .25f * (Levels[kind] - 1)));

        void Strike(int kind, List<Foe> seen)
        {
            Events.Add((Effect.BigMove, null, kind));
            if (kind == Stone)
            {
                // Half of every mask's health back; a broken one stands up again with it.
                foreach (int k in worn)
                {
                    int was = Masks[k];
                    Masks[k] = Math.Min(Full(k), was + Full(k) / 2);
                    if (Masks[k] > was) Events.Add((Effect.Mend, null, k + 16 * (Masks[k] - was)));
                }
                return;
            }
            if (kind == Shell) { foreach (int k in worn) if (!Broken(k)) Ward(k, BigWards); return; }
            int damage = BigDamage(kind);
            if (kind == Fang)
            {
                for (int i = 0; i < BigBites; i++)
                {
                    Foe near = null;
                    foreach (var e in seen) if (Struck(e) && (near == null || e.X < near.X)) near = e;
                    if (near != null) BigHit(near, damage);
                }
                return;
            }
            foreach (var e in seen)
            {
                if (!Struck(e)) continue;
                if (e.Armored) Crack(e);
                Apply(e, 1 << kind, 3);
                if (kind == Dead) e.Curses = 3;
                if (kind == Thorn) e.Thorns = ThornCap;
                BigHit(e, damage);
                if (e.Hp <= 0) continue;
                if (kind == Frost) StunFoe(e, FrostStun);
                // Ram throws back whoever stands on the ground; a charge on its way is only hurt.
                if (kind == Ram && !e.Rushing && !e.Pulling && !e.Airborne && e.Impact <= 0 && e.Velocity == 0 && e.Height == 0 && e.Visible) Toss(e, 620);
            }
        }

        void BigHit(Foe e, int damage) => Hit(e, damage, Effect.BigHit);

        // The preview of the big block: everyone it will strike, and who falls to it at once.
        void ShowBig(CastPreview into, int slot)
        {
            into.Valid = into.Big = true;
            into.Start = slot;
            into.Size = 1;
            into.Kind = row[slot].Kind;
            int all = 0, bites = 0;
            foreach (int k in Strikers()) if (k == Fang) bites = BigBites * BigDamage(k); else all += BigDamage(k);
            foreach (var e in Pack)
            {
                if (!InSight(e) || into.Count >= CastPreview.Cap) continue;
                into.Marks[into.Count] = e.Guard <= 0 && MarkOf(e) <= 0 && Opened(e, all) >= e.Hp ? CastPreview.Mark.Kill : CastPreview.Mark.None;
                into.Lane[into.Count] = e.X;
                into.Hits[into.Count++] = e;
            }
            into.Hurts = all > 0 || bites > 0;
        }
    }
}
