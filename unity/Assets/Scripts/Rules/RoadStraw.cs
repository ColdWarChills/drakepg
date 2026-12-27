using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// The mosquito's second weapon (2026-12-27): a paper drinking straw as long as he is. His rapier flies from one to the next; with the straw he sits down on the biggest one's
    /// head, past all the small ones before it, and drinks it dry in few long gulps: it gets thin, he gets round. In a crowd of small ones he gets to far fewer.
    ///  - The same rule: a big one that cannot hit back comes before all others, and every gulp is worth twice as much there. By himself he takes no more from it than Ranger's arrows
    ///    do, but when somebody has just stopped its blow it is all his.
    ///  - When it is empty he goes on with the next biggest.
    /// His round block is the swarm all the same.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So many gulps with one, two and three joined, in so many seconds, that hard, times his might; what each gives, times his might.</summary>
        static readonly int[] DrinkMany = { 2, 6, 14 };
        static readonly double[] DrinkTime = { .27, .42, .66 };
        const double DrinkHits = 3.5, DrinkGives = 2;

        /// <summary>Whom so many gulps are for: the biggest one until it is empty, then the next.</summary>
        List<RoadUnit> Drains(RoadUnit h, int size, int many, double power, HashSet<int> held = null, List<RoadUnit> but = null)
        {
            var go = new List<RoadUnit>();
            var all = Seen().FindAll(f => Stingable(f) && (but == null || !but.Contains(f)));
            bool Easy(RoadUnit f) => Helpless(f) || held != null && held.Contains(f.Id);
            // A big one that cannot hit back; the giant; another big one; whoever has a coat on; the others, those who cannot hit back first; whoever is in the hyena's heap already; the nearest.
            int Rank(RoadUnit f) => Heavy(f) ? Easy(f) ? 0 : f.Of.Boss ? 1 : 2 : f.Stack > 1 ? 3 : f.brawl != null ? 8 : (f.Of.Small ? 6 : 4) + (Easy(f) ? 0 : 1);
            all.Sort((a, b) =>
            {
                int c = Rank(a).CompareTo(Rank(b));
                if (c == 0) c = (a.X - a.Wide).CompareTo(b.X - b.Wide);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            // "Still thirsty": one gulp more for each it empties.
            int most = h.Pick == 2 && size > 1 ? many * ThirstMost : many;
            foreach (var f in all)
            {
                int need = Needs(h, f, size, power, Easy(f));
                if (need == Spoken) continue;
                bool falls = need <= many - go.Count;
                for (int i = Math.Min(need, many - go.Count); i > 0; i--) go.Add(f);
                if (falls && many < most) many++;
                if (go.Count >= many) break;
            }
            // More than all of them have in them: the last gulps are for whoever has the most.
            if (all.Count > 0) while (go.Count < many) go.Add(all[0]);
            return go;
        }
    }
}
