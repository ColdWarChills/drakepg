using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who he is, on the left of the heroes' screen (2026-12-25): his name and what he does in one word (no face, he stands beside it himself); his level of ten; his
    /// health and his attack, and in green what the next level makes of them; the one gold button that pays for it; and under a line whether he goes along, with
    /// the button that changes it. Of somebody who is not his yet only who he is, and where he comes from.
    /// </summary>
    internal sealed class RoadSheet
    {
        const float X = 20, Y = 206, W = 276, H = 392, In = 18, Wide = W - 2 * In, PayY = 216, PayH = 48, FootY = 282;

        /// <summary>Its right edge.</summary>
        public const float Right = X + W;

        readonly RoadGains gains;
        readonly Action pay, team, tree;
        readonly VisualElement root;
        VisualElement body, foot, most;
        Label line;
        Figures figures;
        RoadKit.Knob knob;
        RoadKit.Price price;
        int kind, steps, goes = -1;
        float turn = 1, side, shake, lit, pulse;

        /// <summary>`pay`: the gold button; `team`: the one that changes who goes; `tree`: to the great tree, on the page of somebody who is not his yet.</summary>
        public RoadSheet(VisualElement parent, RoadGains gains, Action pay, Action team, Action tree)
        {
            (this.gains, this.pay, this.team, this.tree) = (gains, pay, team, tree);
            root = RoadCut.Part(parent, 0, 0, 1280, 720);
        }

        /// <summary>Beside a choice that is about him: who he is and how strong, nothing to press.</summary>
        public static void Still(VisualElement on, RoadGains gains, int kind)
        {
            var board = Head(on, kind, gains.Holds[kind], 212, out _);
            int steps = gains.StepsOf(kind);
            new Figures(board, kind, steps).Say(kind, steps, gains.Holds[kind], false);
        }

        static VisualElement Head(VisualElement on, int kind, int arm, float high, out Label line)
        {
            var board = RoadKit.Frame(on, X, Y, W, high);
            RoadKit.Name(board, In, 14, ClimbBook.MaskNames[kind], 32, RoadKit.Text);
            RoadKit.Mark(board, RoadKit.RoleMark(kind), In, 54, 18, RoadKit.Dim);
            line = RoadKit.Say(board, In + 25, 53, RoadKit.Role(kind) + More(kind, arm), More(kind, arm) != null ? 16 : 17, RoadKit.Dim);
            return board;
        }

        /// <summary>One word would tell nobody what to do with the hare, nor what the mosquito and the llama are good for. There are 215 px for both together.</summary>
        static string More(int kind, int arm) => kind == RoadFight.Hare ? ", others' blocks wake him" : kind == RoadFight.Mosquito ? ", every sting heals the team"
            : kind == RoadFight.Llama ? arm == 1 ? ", two heroes go as one" : ", hit one and all feel it" : null;

        /// <summary>His level and what he is worth.</summary>
        sealed class Figures
        {
            readonly Label level;
            readonly RoadKit.Pips pips;
            readonly Label[] now = new Label[2], then = new Label[2];
            readonly VisualElement[] ups = new VisualElement[2];

            public Figures(VisualElement on, int kind, int steps)
            {
                // The hare has no other blow of his own: his number is what he comes down with after two joined blocks of another one's.
                bool chases = kind == RoadFight.Hare;
                var row = RoadKit.Row(on, In, 84, Wide, 28, Justify.FlexStart);
                row.Add(level = RoadKit.In("", 20, RoadKit.Text, true));
                row.Add(RoadKit.In($"of {RoadGains.Levels}", 16, RoadKit.Dim, false, 10));
                pips = new RoadKit.Pips(on, In, 115, Wide, steps + 1);
                for (int i = 0; i < 2; i++)
                {
                    // Four figures (1483) have their room at this size too.
                    float y = 134 + 34 * i;
                    RoadKit.Icon(on, i == 0 ? "heart" : chases ? "earsup" : "sword", In, y + 5, 22);
                    RoadKit.Say(on, In + 32, y + 5, i == 0 ? "Health" : "Attack", 17, RoadKit.Dim);
                    now[i] = RoadKit.Say(on, In + 98, y, "", 24, RoadKit.Text, true);
                    ups[i] = RoadKit.Icon(on, "up", In + 164, y + 8, 15);
                    then[i] = RoadKit.Say(on, In + 187, y, "", 24, RoadKit.Green, true);
                }
            }

            /// <summary>`arm`: which weapon he holds; `next`: what one level more makes of him stands beside it.</summary>
            public void Say(int kind, int steps, int arm, bool next)
            {
                level.text = $"Level {steps + 1}";
                pips.On = steps + 1;
                int Of(int i, int s) => i == 0 ? RoadTold.Health(kind, s) : RoadTold.Attack(kind, s, arm);
                for (int i = 0; i < 2; i++)
                {
                    now[i].text = Of(i, steps).ToString();
                    then[i].text = Of(i, steps + 1).ToString();
                    ups[i].style.display = then[i].style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }

            /// <summary>He has them now: green for a moment.</summary>
            public void Shine(float lit) { foreach (var l in now) l.style.color = Color.Lerp(RoadKit.Text, RoadKit.Green, Mathf.Clamp01(lit * 1.6f)); }
        }

        // --- Turned to somebody ---

        /// <summary>It is about him from now on. `from`: the side he comes from (-1 left, 1 right, 0: it was not open).</summary>
        public void Turn(int kind, int from)
        {
            this.kind = kind;
            body?.RemoveFromHierarchy();
            body = RoadCut.Part(root, 0, 0, 1280, 720);
            body.usageHints = UsageHints.DynamicTransform;
            (side, turn) = (from, from == 0 ? 1 : 0);
            shake = lit = pulse = 0;
            goes = -1;
            figures = null;
            if (!gains.Owns(kind)) { Away(); Step(0); return; }
            var board = Head(body, kind, gains.Holds[kind], H, out line);
            steps = gains.StepsOf(kind);
            figures = new Figures(board, kind, steps);
            knob = new RoadKit.Knob(board, In, PayY, Wide, PayH, RoadKit.Push.Pay, "road-pay", pay) { usageHints = UsageHints.DynamicTransform };
            price = new RoadKit.Price(knob, 22, Wide, PayH);
            most = RoadKit.Row(board, In, PayY, Wide, PayH);
            most.Add(RoadKit.SignIn("check", 20));
            most.Add(RoadKit.In("Highest level", 20, RoadKit.Green, true, 8));
            RoadKit.Line(board, In, FootY, Wide);
            foot = RoadCut.Part(board, 0, FootY, W, H - FootY);
            Say();
            Step(0);
        }

        /// <summary>He is not his yet: where he comes from, and the way there.</summary>
        void Away()
        {
            var board = Head(body, kind, 0, 196, out _);
            // (The hyena only once two others have joined.)
            bool open = gains.Open && gains.Offered.Contains(kind);
            RoadKit.Line(board, In, 84, Wide);
            RoadKit.Icon(board, open ? "check" : "lock", In, 99, 18);
            RoadKit.Say(board, In + 26, 98, open ? "He can join you now" : "The great tree brings him", 17, RoadKit.Text);
            RoadKit.Button(board, In, 134, Wide, 44, open ? RoadKit.Push.Pay : RoadKit.Push.Plain, "To the tree", 20, "road-to-tree", tree);
        }

        /// <summary>Everything as it is now.</summary>
        public void Say()
        {
            if (figures == null) return;
            int now = gains.StepsOf(kind);
            if (now > steps) lit = 1;
            steps = now;
            bool full = gains.Full(kind), can = gains.CanGive(kind);
            line.text = RoadKit.Role(kind) + More(kind, gains.Holds[kind]);
            figures.Say(kind, steps, gains.Holds[kind], !full);
            knob.style.display = full ? DisplayStyle.None : DisplayStyle.Flex;
            most.style.display = full ? DisplayStyle.Flex : DisplayStyle.None;
            // One gold thing at a time: a talent that waits comes first.
            if (!full) price.Say("Level up", gains.Price(kind), !can ? RoadKit.Push.Off : gains.Waits(kind) ? RoadKit.Push.Plain : RoadKit.Push.Pay);
            Foot();
        }

        void Foot()
        {
            int now = gains.Goes(kind) ? 1 : 0;
            if (now == goes) return;
            goes = now;
            foot.Clear();
            RoadKit.Icon(foot, now == 1 ? "team" : "town", In, 15, 18);
            RoadKit.Say(foot, In + 26, 14, now == 1 ? "In the team" : "At home", 17, RoadKit.Text);
            // With nobody at home there is nobody to change with.
            if (now == 0 || Array.Exists(gains.Rest, gains.Owns)) RoadKit.Button(foot, In, 46, Wide, 44, RoadKit.Push.Plain, now == 1 ? "Swap out" : "Take along", 20, "road-team", team);
        }

        /// <summary>There is not enough paper for it.</summary>
        public void No() => shake = 1;
        /// <summary>It is paid.</summary>
        public void Shine() => pulse = 1;

        public void Step(float dt)
        {
            turn = Mathf.MoveTowards(turn, 1, dt * 6);
            float u = MaskClimbScreen.Smooth(0, 1, turn);
            body.style.opacity = .25f + .75f * u;
            body.style.translate = new Translate(side * 14 * (1 - u), 0);
            if (figures == null) return;
            if (lit > 0) { lit = Mathf.Max(0, lit - dt * 1.1f); figures.Shine(lit); }
            shake = Mathf.Max(0, shake - dt * 3.2f);
            pulse = Mathf.Max(0, pulse - dt * 4);
            knob.style.translate = new Translate(8 * shake * Mathf.Sin(shake * 22), 0);
            knob.style.scale = new Scale(Vector3.one * (1 + .04f * Mathf.Sin(Mathf.PI * pulse)));
        }
    }
}
