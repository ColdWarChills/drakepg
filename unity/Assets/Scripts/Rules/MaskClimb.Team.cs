using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // The team answers a gold piece (2026-12-22): cast a piece of its mask's best size (a pair for some, a three for others)
    // and the other two masks act too, one after the other, each with its own small move. So which three are worn together
    // matters: pair masks call the team often, threes hit hardest, masks best as singles never call and answer well. The
    // proven half of the block row we had left out (in Crusaders Quest the heroes' passives go off on another hero's
    // three). Setup climbs only, and not on a first climb's lesson floor. An answer is not a cast: it is no link, ends no
    // chain, lifts nothing and calls no answers of its own.
    // Whom each helper goes for is chosen at the click and shown before it (CastPreview.Helper): one monster, the nearest
    // this cast leaves standing (Storm the farthest; a small one only when there is no bigger), or the mask it mends or wards. Its shot strikes that one and no
    // other; only when that one is gone by then does it take the nearest instead.
    public sealed partial class MaskClimb
    {
        internal static float AnswerFirst = .2f, AnswerGap = .17f;
        // Stone's help mends less with the leaping hits (a row is cast twice as often), and Shell's help holds one ward that
        // moves (2026-12-23: a new ward and a new mend with every cast, and the three together could not be hurt at any depth).
        internal static int HelpMend = 2;
        public static int AnswerMend => Jumping ? HelpMend : 4;
        internal static bool OneLentWard = true;
        int lent = -1;
        struct Reply { public int Kind, Mask; public float Left; public Foe At; public List<Foe> Way; }
        readonly List<Reply> answers = new List<Reply>();
        // What the click just played would do, asked right before it (Play): the helpers' targets come from it.
        readonly CastPreview asked = new CastPreview();
        /// <summary>Answers given in this climb (the play record, the bots).</summary>
        public int Answered { get; private set; }

        /// <summary>`kind` casting `size` blocks makes the other masks answer.</summary>
        public bool CallsTeam(int kind, int size) => plans != null && !LessonFloor && (GoldPiece(kind, size) || IsFused(kind) && GoldPiece(fuseB, size));
        /// <summary>The mask answers a gold piece cast now by `caster`.</summary>
        public bool Answers(int kind, int caster) => kind != caster && kind != PartnerOf(caster) && Wears(kind) && !Broken(kind);

        // A helper's hit: one block's worth, a quarter more for each level of its mask.
        int AnswerPower(int kind) => kind == Storm ? BoltDamage : (int)Math.Round(GroupPower(kind, 1) * (1 + .25f * (Levels[kind] - 1)));

        /// <summary>The helpers of a gold piece and whom each goes for, from the caster's place on round the row.</summary>
        void PlanHelpers(CastPreview into, int power, int count)
        {
            if (!CallsTeam(into.Kind, into.Size)) return;
            // What the cast's other shots (half each) and a biting Fang's rest do, on top of the first shot's hits.
            for (int i = 0; i < into.Count && into.Smash == null && !Jumps; i++)
            {
                int j = Pack.IndexOf(into.Hits[i]);
                if ((into.Marks[i] & CastPreview.Mark.Bounce) != 0) continue;
                standing[j] -= (count - 1) * Opened(Pack[j], power / 2);
                int next = into.Kind == Fang && Levels[Fang] >= 2 ? Pack.IndexOf(NextOpen(Pack[j])) : -1;
                if (next < 0) continue;
                standing[next] += Math.Min(0, standing[j]);
                if (Levels[Fang] >= 4) standing[next] -= power;
            }
            int at = Array.IndexOf(worn, into.Kind);
            for (int i = 1; i < worn.Length; i++)
            {
                int k = worn[(at + i) % worn.Length], h = into.Helpers;
                if (!Answers(k, into.Kind)) continue;
                into.HelperKind[h] = k;
                into.HelperWay[h] = -1;
                into.HelperMask[h] = k == Stone ? Weakest(false) : k == Shell ? Weakest(true) : -1;
                into.Helpers++;
                int goes = k == Stone || k == Shell ? -1 : HelperTarget(k, into.Smash);
                if (goes < 0) continue;
                into.Helper[h] = Pack[goes];
                if (Jumps && Leapers(k))
                {
                    if (into.Ways >= CastPreview.MostWays) continue;
                    PlanWay(into, into.HelperWay[h] = into.Ways++, goes, HelpHits(k), k, 1, (int)HitPower[k], true, false);
                    continue;
                }
                standing[goes] -= Opened(Pack[goes], AnswerPower(k));
                if (k == Storm && Pack[goes].Needs <= 2) cracked[goes] = true;
            }
        }

        // The nearest monster (Storm: the farthest) this cast and the helpers before leave standing; an armoured one a
        // helper's single would bounce off only when there is no other.
        int HelperTarget(int kind, Foe smash)
        {
            int best = -1, bestRank = 0;
            for (int j = 0; j < Pack.Count; j++)
            {
                var e = Pack[j];
                // Its burn's next tick comes before the helper does.
                if (!Reachable(e) || e == smash || e.X >= Lit || standing[j] <= (e.Burn > 0 && e.Tick < .6f ? e.Heat : 0)) continue;
                int rank = (e.Small ? 0 : 2) + (!e.Armored || cracked[j] || kind == Storm && e.Needs <= 2 ? 1 : 0);
                if (best >= 0 && (rank < bestRank || rank == bestRank && (kind == Storm ? e.X <= Pack[best].X : e.X >= Pack[best].X))) continue;
                best = j;
                bestRank = rank;
            }
            return best;
        }

        // A monster a helper's shot can strike: in the air too, but not one a smash is on or one flying from it.
        static bool Reachable(Foe e) => e.Hp > 0 && !e.Aimed && e.Impact <= 0;
        static int Opened(Foe e, int damage) => e.Open > 0 ? damage * 3 / 2 : damage;

        void CallTeam()
        {
            for (int h = 0; h < asked.Helpers; h++)
                answers.Add(new Reply { Kind = asked.HelperKind[h], Mask = asked.HelperMask[h], At = asked.Helper[h], Left = AnswerFirst + AnswerGap * h,
                    Way = asked.HelperWay[h] >= 0 ? new List<Foe>(asked.Way[asked.HelperWay[h]]) : null });
        }

        void StepAnswers(float dt)
        {
            for (int i = 0; i < answers.Count; i++)
            {
                var r = answers[i];
                if ((r.Left -= dt) > 0) { answers[i] = r; continue; }
                answers.RemoveAt(i--);
                if (!Broken(r.Kind)) Answer(r);
            }
        }

        // The nearest one still there, when a helper's own is gone.
        Foe NearestReachable()
        {
            Foe best = null;
            foreach (var e in Pack) if (Reachable(e) && e.Visible && (best == null || best.Small && !e.Small)) best = e;
            return best;
        }

        void Answer(Reply r)
        {
            int kind = r.Kind;
            var at = kind == Stone || kind == Shell ? null : r.At != null && Reachable(r.At) && Pack.Contains(r.At) ? r.At : NearestReachable();
            Answered++;
            Events.Add((Effect.Answer, at, kind));
            if (kind == Stone)
            {
                int hurt = r.Mask >= 0 && !Broken(r.Mask) ? r.Mask : Weakest(false);
                if (hurt < 0) return;
                int was = Masks[hurt];
                Masks[hurt] = Math.Min(Full(hurt), was + AnswerMend + Levels[Stone] - 1);
                if (Masks[hurt] > was) Events.Add((Effect.Mend, null, hurt + 16 * (Masks[hurt] - was)));
                return;
            }
            if (kind == Shell)
            {
                // One ward, on the weakest mask that has none.
                int bare = r.Mask >= 0 && !Broken(r.Mask) ? r.Mask : Weakest(true);
                if (bare < 0) return;
                if (Jumps && OneLentWard)
                {
                    if (lent >= 0 && lent != bare && Wards[lent] == 1) { Wards[lent] = 0; WardLeft[lent] = 0; }
                    lent = Wards[bare] > 0 && lent != bare ? -1 : bare;
                }
                Ward(bare, 1);
                return;
            }
            if (kind == Storm)
            {
                if (at != null) BoltAt(at);
                return;
            }
            Shape(kind, 1, 0, 0, 1, out int effects, out _, out _, out _);
            var shot = Launch(kind, effects, Jumps ? (int)HitPower[kind] : AnswerPower(kind), Jumps ? HelpHits(kind) : 1, 1, 0);
            shot.Way = r.Way;
            shot.Only = at;
            shot.Skip = SkipFor(Leader);
            shot.Answer = true;
            if (kind == Ram) shot.Shove = 1;
        }
    }
}
