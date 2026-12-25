using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who he is, on the left of the heroes' screen (2026-12-25): his face, his name and what he does in one word; his level of ten; his health and his
    /// attack, and in green what the next level makes of them; the one gold button that pays for it; and under a line whether he goes along, with the button that
    /// changes it. Of somebody who is not his yet only who he is, and where he comes from.
    /// </summary>
    internal sealed class RoadSheet
    {
        const float X = 20, Y = 162, W = 276, H = 420, In = 18, Wide = W - 2 * In, PayY = 224;

        /// <summary>Its right edge.</summary>
        public const float Right = X + W;

        readonly RoadGains gains;
        readonly Action pay, team, tree;
        readonly VisualElement root;
        VisualElement body, foot, most;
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
            var board = Head(on, kind, 224);
            int steps = gains.StepsOf(kind);
            new Figures(board, steps).Say(kind, steps, false);
        }

        static VisualElement Head(VisualElement on, int kind, float high, bool shut = false)
        {
            var board = RoadKit.Frame(on, X, Y, W, high, head: 70);
            RoadKit.Tile(board, kind, 16, 15, 48, 48, shut: shut);
            RoadKit.Say(board, 74, 8, ClimbBook.MaskNames[kind], 34, RoadKit.Text, true);
            RoadKit.Icon(board, RoadKit.RoleSign(kind), 75, 45, 20);
            RoadKit.Say(board, 100, 44, RoadKit.Role(kind), 17, RoadKit.Gold, true);
            return board;
        }

        /// <summary>His level and what he is worth.</summary>
        sealed class Figures
        {
            readonly Label level;
            readonly RoadKit.Pips pips;
            readonly Label[] now = new Label[2], then = new Label[2];
            readonly VisualElement[] ups = new VisualElement[2];

            public Figures(VisualElement on, int steps)
            {
                var row = RoadKit.Row(on, In, 80, Wide, 28, Justify.FlexStart);
                row.style.alignItems = Align.FlexEnd;
                row.Add(level = RoadKit.In("", 22, RoadKit.Text, true));
                var of = RoadKit.In($"of {RoadGains.Levels}", 16, RoadKit.Dim, false, 8);
                of.style.marginBottom = 2;
                row.Add(of);
                pips = new RoadKit.Pips(on, In, 112, Wide, steps + 1);
                for (int i = 0; i < 2; i++)
                {
                    float y = 138 + 40 * i;
                    RoadKit.Icon(on, i == 0 ? "heart" : "sword", In, y + 2, 28);
                    RoadKit.Say(on, In + 38, y + 6, i == 0 ? "Health" : "Attack", 18, RoadKit.Dim);
                    now[i] = RoadKit.Say(on, In + 104, y, "", 27, RoadKit.Text, true);
                    ups[i] = RoadKit.Icon(on, "up", In + 164, y + 7, 19);
                    then[i] = RoadKit.Say(on, In + 189, y, "", 27, RoadKit.Green, true);
                }
            }

            /// <summary>`next`: what one level more makes of him stands beside it.</summary>
            public void Say(int kind, int steps, bool next)
            {
                level.text = $"Level {steps + 1}";
                pips.On = steps + 1;
                int Of(int i, int s) => i == 0 ? RoadTold.Health(kind, s) : RoadTold.Attack(kind, s);
                for (int i = 0; i < 2; i++)
                {
                    Put(now[i], Of(i, steps), i);
                    Put(then[i], Of(i, steps + 1), i);
                    ups[i].style.display = then[i].style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }

            // Four figures have to go into the room of three.
            static void Put(Label l, int much, int i)
            {
                float size = much > 999 ? 23 : 27;
                l.text = much.ToString();
                l.style.fontSize = size;
                l.style.top = 138 + 40 * i + (27 - size) * .62f + .05f * size;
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
            var board = Head(body, kind, H);
            steps = gains.StepsOf(kind);
            figures = new Figures(board, steps);
            knob = new RoadKit.Knob(board, In, PayY, Wide, 68, RoadKit.Push.Pay, "road-pay", pay) { usageHints = UsageHints.DynamicTransform };
            price = new RoadKit.Price(knob, 25, Wide, 68);
            most = RoadKit.Row(board, In, PayY, Wide, 68);
            most.Add(RoadKit.SignIn("check", 24));
            most.Add(RoadKit.In("Highest level", 22, RoadKit.Green, true, 8));
            RoadKit.Line(board, In, 308, Wide);
            foot = RoadCut.Part(board, 0, 308, W, 104);
            Say();
            Step(0);
        }

        /// <summary>He is not his yet: where he comes from, and the way there.</summary>
        void Away()
        {
            var board = Head(body, kind, 200, true);
            bool open = gains.Open;
            var row = RoadKit.Row(board, In, 84, Wide, 34, Justify.FlexStart);
            row.Add(RoadKit.SignIn(open ? "check" : "lock", 24));
            row.Add(RoadKit.In(open ? "He can join you now" : "The great tree brings him", 17, RoadKit.Text, true, 7));
            RoadKit.Button(board, In, 130, Wide, 50, open ? RoadKit.Push.Pay : RoadKit.Push.Plain, "To the tree", 20, "road-to-tree", tree);
        }

        /// <summary>Everything as it is now.</summary>
        public void Say()
        {
            if (figures == null) return;
            int now = gains.StepsOf(kind);
            if (now > steps) lit = 1;
            steps = now;
            bool full = gains.Full(kind), can = gains.CanGive(kind);
            figures.Say(kind, steps, !full);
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
            RoadKit.Icon(foot, now == 1 ? "team" : "town", In, 13, 24);
            RoadKit.Say(foot, In + 31, 14, now == 1 ? "In the team" : "At home", 18, RoadKit.Text, true);
            // With nobody at home there is nobody to change with.
            if (now == 0 || Array.Exists(gains.Rest, gains.Owns)) RoadKit.Button(foot, In, 46, Wide, 46, RoadKit.Push.Plain, now == 1 ? "Swap out" : "Take along", 19, "road-team", team);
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
