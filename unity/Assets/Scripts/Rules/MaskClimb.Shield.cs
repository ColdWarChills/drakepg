using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Shield bearers (2026-12-23, the second critic who had seen nothing: "you need not think: the biggest piece, once a
    // second"). One bigger monster of a wave comes behind a shield: only a piece of three joined blocks or more gets through
    // (and All out). It walks on through the storm, and what a smaller piece sends at it clangs off once and leaps on. So
    // there is always something to join for, with the time it takes to walk in. Armour of the old fight is the same shield
    // that two blocks break.
    public sealed partial class MaskClimb
    {
        /// <summary>Joined blocks that break a shield.</summary>
        internal static int ShieldNeeds = 3;
        /// <summary>Shield bearers in each wave, by the run's three stages and their floors; a depth adds more (ArmouredPerWave).</summary>
        internal static int[][] Shields = { new[] { 0, 1, 1, 0 }, new[] { 1, 1, 1, 1 }, new[] { 1, 1, 2, 1 } };

        int ShieldsPerWave(int floor) => ArmouredPerWave(Depth) + (Jumps && InRun ? Shields[Tier - 1][floor - 1] : 0);

        /// <summary>A piece of that size clangs off this one's shield.</summary>
        public static bool Shrugs(Foe e, int size) => e.Armored && size < e.Needs;

        /// <summary>The nearest shield bearer in the light (null: none), and the joined blocks its shield takes.</summary>
        public Foe Bearer
        {
            get
            {
                Foe best = null;
                foreach (var e in Pack) if (e.Hp > 0 && e.Armored && e.Needs > 2 && e.Visible && (best == null || e.X < best.X)) best = e;
                return best;
            }
        }

        /// <summary>The biggest piece of the row (no big block, no broken mask's).</summary>
        public int Longest
        {
            get
            {
                int most = 0;
                for (int i = 0; i < row.Count; i += Span(i)) if (!row[i].Big && !Broken(row[i].Kind)) most = Math.Max(most, Span(i));
                return most;
            }
        }

        /// <summary>The piece whose leaving joins the two beside it into at least that many blocks (-1: none): the biggest join.</summary>
        public int JoinFor(int need)
        {
            int best = -1, most = need - 1, before = -1;
            for (int i = 0; i < row.Count; i += Span(i))
            {
                int n = Span(i), after = i + n;
                if (before >= 0 && after < row.Count && !row[i].Big && row[i].Ice <= 0 && Bridges(i, n))
                {
                    int joined = Math.Min(PieceCap, Span(before) + Span(after));
                    if (joined > most) { most = joined; best = i; }
                }
                before = i;
            }
            return best;
        }

        // The plan counts on a shield an earlier hit of it has broken (cracked); a shot in the air goes by what stands.
        bool Shut(int j, int size, int[] left) => Pack[j].Armored && size < Pack[j].Needs && (left == null || !cracked[j]);

        // A new round of a shot's way: everybody again, but for the shields it has clanged off.
        readonly List<int> clanged = new List<int>();
        void NewRound(HashSet<int> struck, int size, int[] left)
        {
            clanged.Clear();
            for (int j = 0; j < Pack.Count; j++) if (Shut(j, size, left) && struck.Contains(Pack[j].Id)) clanged.Add(Pack[j].Id);
            struck.Clear();
            foreach (int id in clanged) struck.Add(id);
        }
    }
}
