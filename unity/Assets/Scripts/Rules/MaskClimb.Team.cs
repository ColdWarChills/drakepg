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
    public sealed partial class MaskClimb
    {
        internal static float AnswerFirst = .2f, AnswerGap = .17f;
        internal const int AnswerMend = 4;
        readonly List<(int kind, float left)> answers = new List<(int, float)>();
        /// <summary>Answers given in this climb (the play record, the bots).</summary>
        public int Answered { get; private set; }

        /// <summary>`kind` casting `size` blocks makes the other masks answer.</summary>
        public bool CallsTeam(int kind, int size) => plans != null && !LessonFloor && GoldPiece(kind, size);
        /// <summary>The mask answers a gold piece cast now by `caster`.</summary>
        public bool Answers(int kind, int caster) => kind != caster && Wears(kind) && !Broken(kind);

        void CallTeam(int caster)
        {
            // From the caster's place on, round the row.
            int at = Array.IndexOf(worn, caster), n = 0;
            for (int i = 1; i < worn.Length; i++)
            {
                int k = worn[(at + i) % worn.Length];
                if (Answers(k, caster)) answers.Add((k, AnswerFirst + AnswerGap * n++));
            }
        }

        void StepAnswers(float dt)
        {
            for (int i = 0; i < answers.Count; i++)
            {
                var (kind, left) = answers[i];
                if ((left -= dt) > 0) { answers[i] = (kind, left); continue; }
                answers.RemoveAt(i--);
                if (!Broken(kind)) Answer(kind);
            }
        }

        void Answer(int kind)
        {
            Answered++;
            Events.Add((Effect.Answer, null, kind));
            switch (kind)
            {
                case Stone:
                {
                    int weakest = Weakest(false);
                    if (weakest < 0) return;
                    int was = Masks[weakest];
                    Masks[weakest] = Math.Min(Full(weakest), was + AnswerMend);
                    if (Masks[weakest] > was) Events.Add((Effect.Mend, null, weakest + 16 * (Masks[weakest] - was)));
                    return;
                }
                case Shell:
                {
                    // One ward, on the weakest mask that has none.
                    int bare = Weakest(true);
                    if (bare >= 0) Ward(bare, 1);
                    return;
                }
                case Storm:
                    Bolts(1);
                    return;
            }
            Shape(kind, 1, 0, 0, 1, out int effects, out int power, out int pierce, out _);
            var shot = Launch(kind, effects, power, pierce, 1, 0);
            shot.Skip = SkipFor(Attacker);
            shot.Answer = true;
            if (kind == Ram) shot.Shove = 1;
        }
    }
}
