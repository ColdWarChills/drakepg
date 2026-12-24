using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// One hero's page, on the right of the road he stands on (2026-12-24, his "maybe have their trees and builds"): his name and what he is worth
    /// now; his tree with a knot for every level (RoadTree), which says under the pointer what that level makes of him. His round block hangs at the second
    /// level and his two skills at the third: they lie face down and say nothing but "Level 3" until they come, then they turn over (RoadShape). Under it, if he rests,
    /// "Put Frost in the team", and one gold button that is always in the same spot: the next level, taking him in, or the weapon he is trying.
    /// </summary>
    internal sealed class RoadPage
    {
        public const float X = 812, Top = 212, Wide = 440, High = 492;
        const float TreeY = 74, In = 22, CardW = 182, CardH = 74, RowY = 408, GoldY = 436, GoldH = 44;
        static readonly Color GoldRim = Design.Hex(0xe2a432), Better = RoadCut.Green;

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action pay, team;
        readonly Action<int> pick;
        readonly Action<int, int> points;
        readonly VisualElement root;
        VisualElement body, goldHit, gold, goldRow, goes, twigs, fruit, hangs, plate;
        Numbers numbers;
        RoadTree tree;
        readonly Card[] cards = new Card[2];
        /// <summary>Whose page it is, the weapon in his hand, and how often he was made stronger (somebody who is not his yet: as he would come).</summary>
        int kind, arm, steps;
        /// <summary>The level the pointer is on, in the tree (-1: on none).</summary>
        int under = -1;
        bool over, can, plain, round;
        // `hop`: of the word that says when what is blank yet will come; `round`: his round block's.
        float turn = 1, side, shake, shine, hop;

        /// <summary>`pay`: the gold is pressed. `pick`: one of the two cards is, 1 or 2. `team`: he is to go along. `points`: the pointer is
        /// on this block (4: his round one) or on this card; both 0: on neither.</summary>
        public RoadPage(VisualElement parent, RoadGains gains, Func<bool> ready, Action pay, Action<int> pick, Action team, Action<int, int> points)
        {
            this.gains = gains;
            this.ready = ready;
            this.pay = pay;
            this.pick = pick;
            this.team = team;
            this.points = points;
            root = Ui.Rect(parent, X, Top, Wide, High + 6, Color.clear);
            root.name = "road-page";
            root.pickingMode = PickingMode.Position;
            RoadCut.Part(root, 0, 0, Wide, High + 6, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, Wide, High, 7), 4));
        }

        // --- Turned to somebody ---

        /// <summary>It is about him from now on. `from`: the side he comes from (-1 left, 1 right, 0: it was not open).</summary>
        public void Turn(int kind, int arm, int from)
        {
            this.kind = kind;
            this.arm = arm;
            body?.RemoveFromHierarchy();
            body = RoadCut.Part(root, 0, 0, Wide, High);
            body.usageHints = UsageHints.DynamicTransform;
            side = from;
            turn = from == 0 ? 1 : 0;
            over = false;
            under = -1;
            shake = shine = hop = 0;
            steps = StepsNow;
            RoadCut.Word(body, In, 29, ClimbBook.MaskNames[kind], 34, RoadCut.Of(kind), 0, true);
            numbers = new Numbers(body, 214);
            Twigs();
            tree = new RoadTree(body, 0, TreeY, kind, steps + 1, gains.Next);
            for (int i = 0; i < RoadGains.Levels; i++)
            {
                int level = i;
                RoadCut.Feels(body, RoadTree.Bend(RoadTree.Y[i]) - 21, TreeY + RoadTree.Y[i] - 12.5f, 42, 25, "road-level-" + (i + 1), on =>
                {
                    if (!on && under != level) return;
                    under = on ? level : -1;
                    if (on) Sfx.Once("tap", 1.2f, .05f);
                    tree.Point(under);
                    Figures();
                }, null);
            }
            fruit = RoadCut.Part(body, 0, 0, Wide, High);
            Fruit(false);
            for (int i = 0; i < 2; i++) cards[i] = new Card(this, i + 1, i == 0 ? 14 : Wide - 14 - CardW, TreeY + RoadTree.Y[RoadGains.PickAt] - CardH * .5f);
            Plate();
            Foot();
            Say(arm);
            Step(0);
        }

        /// <summary>How often he was made stronger; who is not his yet comes as strong as the weakest of the three.</summary>
        int StepsNow => gains.Owns(kind) ? gains.StepsOf(kind) : Math.Max(gains.StepsOf(kind), gains.Weakest);

        /// <summary>What the two cards and his round block hang on, behind the trunk.</summary>
        void Twigs() => twigs = RoadCut.Part(body, 0, TreeY + RoadTree.Y[RoadGains.PickAt] - 20, Wide, 110, ctx =>
        {
            bool has = steps >= RoadGains.PickAt, own = steps > 0;
            Color bark = Color.Lerp(RoadCut.Of(kind), Design.Hex(0x3b2417), .52f), c = has ? bark : RoadTree.Pale;
            float low = RoadTree.Y[1] - RoadTree.Y[RoadGains.PickAt] + 21;
            RoadCut.Line(ctx, own ? bark : RoadTree.Pale, own ? 4 : 3.4f, new Vector2(RoadTree.Mid, low - 2), new Vector2(RoadTree.Mid - 20, low), new Vector2(RoadTree.Mid - FruitX + FruitW * .5f - 3, low));
            foreach (float to in new[] { 14 + CardW - 4, Wide - 14 - CardW + 4 }) RoadCut.Line(ctx, c, has ? 5 : 4, new Vector2(RoadTree.Mid, 22), new Vector2(Mathf.Lerp(RoadTree.Mid, to, .6f), 18), new Vector2(to, 17));
        });

        /// <summary>His two skills are blank yet, and this level brings them: it is all that is said of them.</summary>
        void Plate()
        {
            bool blank = steps < RoadGains.PickAt;
            tree.Blank = blank;
            if (blank && plate?.parent == body) return;
            // It lies there until they turn over.
            var old = plate;
            plate = null;
            if (old?.parent == body) Anim.After(Grows, () => old.RemoveFromHierarchy());
            if (!blank) return;
            const float w = 74, h = 27;
            plate = RoadCut.Part(body, RoadTree.Mid - w * .5f, TreeY + RoadTree.Y[RoadGains.PickAt] - h * .5f, w, h + 4, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, w, h, 5), 2.5f, .4f));
            plate.usageHints = UsageHints.DynamicTransform;
            RoadCut.Word(plate, w * .5f, h * .5f - .5f, $"Level {RoadGains.PickAt + 1}", 17, RoadCut.Ink, .5f, false, true);
        }

        /// <summary>A blank skill is pressed, or his round block (`round`) before it is his: the word that says when it comes gives a hop. Where his level is there
        /// already and only he is missing, that is the word on the gold.</summary>
        public void Hint(bool round)
        {
            if (round ? steps > 0 : plate == null && gains.Owns(kind)) return;
            this.round = round;
            hop = 1;
            Sfx.Play("tap", .9f);
        }

        /// <summary>So long after the gold was pressed the tree has grown to what the new level brings, seconds: then it turns over.</summary>
        internal const float Grows = .32f;

        /// <summary>His round block hangs so far left of the trunk, and is so wide.</summary>
        const float FruitX = 58, FruitW = 42;

        /// <summary>His round block hangs left of the second level, the one that brings it. `came`: just now.</summary>
        void Fruit(bool came)
        {
            fruit.Clear();
            const float side = FruitW;
            float y = TreeY + RoadTree.Y[1], x = RoadTree.Mid - FruitX;
            bool has = steps > 0;
            hangs = RoadCut.Part(fruit, 0, 0, Wide, High);
            hangs.usageHints = UsageHints.DynamicTransform;
            var disc = RoadCut.Part(hangs, x - side * .5f, y - side * .5f + 1, side, side);
            VisualElement dark = null, bright = null;
            if (!has || came)
            {
                dark = RoadCut.Part(disc, 0, 0, side, side, ctx => RoadShape.Round(ctx, new Vector2(side * .5f, side * .5f), side * .5f - 1));
                RoadShape.Face(dark, side * .5f, side * .5f, side * .54f, kind);
            }
            if (has) bright = new RoadRound(disc, 0, 0, side, side, kind, true);
            var word = RoadCut.Word(hangs, x - side * .5f - 9, y + 1, has && !came ? "Round block" : "Level 2", 16, RoadCut.Ink, 1, false, true);
            if (has && came) RoadShape.Turn(disc, dark, bright, Grows, "equip", 1, () => word.text = "Round block");
            RoadCut.Feels(fruit, x - side * .5f - 100, y - side * .5f, side + 104, side + 2, "road-fruit", on => { if (steps > 0) points(on ? RoadFight.Round : 0, 0); }, () => Hint(true));
        }

        // --- What he is worth ---

        /// <summary>"Health 581" and under it "Arrow 28", and while the pointer is on the gold, or on a level of his tree, what that makes of them.</summary>
        sealed class Numbers
        {
            readonly Label[] now = new Label[2], then = new Label[2];
            readonly VisualElement[] arrows = new VisualElement[2];
            readonly Label what;
            float lit;

            public Numbers(VisualElement parent, float x)
            {
                for (int i = 0; i < 2; i++)
                {
                    float y = 24 + 21 * i;
                    var l = RoadCut.Word(parent, x, y, i == 0 ? "Health" : "", 17.5f, RoadCut.Ink, 0, false, true);
                    if (i == 1) what = l;
                    // The numbers stand under each other, whatever is counted.
                    var row = RoadCut.Row(parent, x + 84, y, Wide - x - 84, 24, Justify.FlexStart);
                    now[i] = RoadCut.Beside(row, "", 17.5f, RoadCut.Ink);
                    arrows[i] = RoadCut.Arrow(row, 17.5f, RoadCut.Quiet);
                    then[i] = RoadCut.Beside(row, "", 17.5f, Better);
                }
            }

            public void Say(string blow, int health, int hits, int healthThen, int hitsThen, bool next, string each)
            {
                what.text = blow;
                now[0].text = health.ToString();
                now[1].text = next ? hits.ToString() : hits + each;
                then[0].text = healthThen.ToString();
                then[1].text = hitsThen + each;
                for (int i = 0; i < 2; i++) arrows[i].style.display = then[i].style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
            }

            /// <summary>He has them now: they light up.</summary>
            public void Shine() => lit = 1;

            public void Step(float dt)
            {
                if (lit <= 0) return;
                lit = Mathf.Max(0, lit - dt * 1.3f);
                foreach (var l in now) l.style.color = Color.Lerp(RoadCut.Ink, Better, Mathf.Clamp01(lit * 1.6f));
            }
        }

        int HealthAt(int s) => (int)Math.Round(RoadKits.Of(kind).Hp * RoadGains.Power(s));
        int BlowAt(int s) => RoadTold.Much(kind, arm, RoadKits.Of(kind).Might * RoadGains.Power(s));

        // --- His two cards ---

        sealed class Card
        {
            readonly RoadPage page;
            readonly int pick;
            readonly VisualElement seen, turns, blank, front, paint, light;
            readonly Label name, does;
            bool over;
            // `hush`: seconds until both of them have turned over; only then is there gold round them.
            float lift, drawn = -1, hush;
            /// <summary>0 his level is not there yet: it lies face down, 1 one of the two is waited for, 2 he wears it, 3 he wears the other one.</summary>
            int state = -1;

            public Card(RoadPage page, int pick, float x, float y)
            {
                this.page = page;
                this.pick = pick;
                RoadCut.Feels(page.body, x - 3, y - 4, CardW + 6, CardH + 10, "road-card-" + pick, on =>
                {
                    over = on;
                    // A blank one says nothing.
                    if (state <= 0) return;
                    if (on) Sfx.Once("tap", 1.2f, .05f);
                    page.points(0, on ? pick : 0);
                }, () => { if (state > 0) page.pick(pick); else page.Hint(false); });
                seen = RoadCut.Part(page.body, x, y, CardW, CardH + 6);
                seen.usageHints = UsageHints.DynamicTransform;
                turns = RoadCut.Part(seen, 0, 0, CardW, CardH + 6);
                blank = RoadShape.Back(turns, CardW, CardH, page.kind);
                front = RoadCut.Part(turns, 0, 0, CardW, CardH + 6);
                light = RoadCut.Part(front, 0, 0, CardW, CardH, ctx => RoadCut.Fill(ctx, RoadCut.Box(-4, -4, CardW + 8, CardH + 11, 9), RoadCut.Gold));
                paint = RoadCut.Part(front, 0, 0, CardW, CardH + 6, Draw);
                name = RoadCut.Word(front, CardW * .5f, 18, RoadTold.Card(page.kind, pick), 21.5f, RoadCut.Ink, .5f, true);
                does = RoadCut.Word(front, CardW * .5f, 48, "", 14.8f, RoadCut.Ink, 0, false, true);
                does.style.whiteSpace = WhiteSpace.Normal;
                does.style.width = CardW - 16;
                does.style.unityTextAlign = TextAnchor.MiddleCenter;
                Ui.Place(does, 8, 49, 0, .5f);
            }

            public void Say()
            {
                int now = !page.gains.Picking(page.kind) ? 0 : page.gains.Picks[page.kind] == 0 ? 1 : page.gains.Picks[page.kind] == pick ? 2 : 3;
                does.text = Halves(RoadTold.CardDoes(page.kind, page.arm, pick));
                if (now == state) return;
                if (state == 0)
                {
                    // His level is there: one after the other they turn over.
                    const float later = .17f;
                    RoadShape.Turn(turns, blank, front, Grows + later * (pick - 1), "equip", 1 + .15f * (pick - 1));
                    hush = Grows + later + RoadShape.Time + .05f;
                }
                else if (state < 0)
                {
                    blank.style.display = now == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    front.style.display = now == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                }
                state = now;
                light.style.opacity = 0;
                does.style.color = state == 3 ? RoadCut.Faint : RoadCut.Ink;
                name.style.color = state == 3 ? RoadCut.Quiet : RoadCut.Of(page.kind);
                paint.MarkDirtyRepaint();
            }

            /// <summary>On two lines, as long as each other: no word hangs there alone.</summary>
            static string Halves(string text)
            {
                int best = -1;
                for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
                    if (best < 0 || Mathf.Abs(2 * i + 1 - text.Length) < Mathf.Abs(2 * best + 1 - text.Length)) best = i;
                return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
            }

            void Draw(MeshGenerationContext ctx)
            {
                if (state == 1 || state == 2)
                {
                    RoadCut.Sheet(ctx, RoadCut.Box(0, 0, CardW, CardH, 6), 3, Mathf.Max(state == 1 ? .75f : .55f, lift), true);
                    if (hush <= 0) RoadCut.Rim(ctx, RoadCut.Box(1.5f, 1.5f, CardW - 3, CardH - 3, 5.2f), state == 1 ? GoldRim : RoadCut.Of(page.kind), 3);
                    return;
                }
                RoadCut.Slot(ctx, 0, 0, CardW, CardH, 6);
                if (lift > .01f) RoadCut.Fill(ctx, RoadCut.Box(1, 1, CardW - 2, CardH - 2, 5.4f), new Color(1, .98f, .90f, .5f * lift));
            }

            public void Step(float dt, float beat)
            {
                lift = Mathf.MoveTowards(lift, over && state > 0 && page.ready() ? 1 : 0, dt * 8);
                if (hush > 0 && (hush -= dt) <= 0) paint.MarkDirtyRepaint();
                if (Mathf.Abs(lift - drawn) > .02f) { drawn = lift; paint.MarkDirtyRepaint(); }
                seen.style.translate = new Translate(0, -2 * lift);
                if (state == 1) light.style.opacity = hush > 0 ? 0 : .35f + .45f * beat;
            }
        }

        // --- At its foot ---

        void Foot()
        {
            goes = RoadCut.Part(body, 0, RowY - 17, Wide, 38);
            goldHit = RoadCut.Feels(body, In, GoldY, Wide - 2 * In, GoldH, "road-pay", on =>
            {
                over = on;
                if (on && !plain) Sfx.Once("tap", 1.2f, .05f);
                Figures();
                gold.MarkDirtyRepaint();
            }, () => { if (!plain) pay(); });
            gold = RoadCut.Part(body, In, GoldY, Wide - 2 * In, GoldH + 4, ctx =>
            {
                float w = Wide - 2 * In;
                if (can) { RoadCut.GoldPiece(ctx, 0, 0, w, GoldH, 6, Mathf.Max(over ? 1 : 0, shine)); return; }
                if (plain) return;
                var box = RoadCut.Box(0, 0, w, GoldH, 6);
                RoadCut.Fill(ctx, box, new Color(.30f, .20f, .10f, .10f));
                RoadCut.Rim(ctx, box, new Color(.36f, .26f, .15f, .42f), 1.2f);
            });
            gold.usageHints = UsageHints.DynamicTransform;
            goldRow = RoadCut.Row(gold, 0, GoldH * .5f - 1, Wide - 2 * In, GoldH, Justify.Center);
        }

        /// <summary>What it says and costs. `cost` under 0: nothing to press there, only words.</summary>
        void Gold(string what, int cost, bool level)
        {
            goldRow.Clear();
            plain = cost < 0;
            can = !plain && gains.Paper >= cost;
            var ink = can ? RoadCut.Brown : plain ? RoadCut.Quiet : RoadCut.Faint;
            RoadCut.Beside(goldRow, what, what.Length > 26 ? 20 : 24, ink, 0, true);
            if (level)
            {
                RoadCut.Arrow(goldRow, 21, ink);
                RoadCut.Beside(goldRow, (steps + 2).ToString(), 24, ink, 2, true);
            }
            if (!plain) RoadCut.Beside(goldRow, cost == 0 ? "Free" : $"{cost} paper", 24, ink, 34, true);
            goldHit.pickingMode = plain ? PickingMode.Ignore : PickingMode.Position;
            if (plain) over = false;
            gold.MarkDirtyRepaint();
        }

        /// <summary>He is at home: one press and he goes along. For whom, is asked then (RoadStay).</summary>
        void Goes()
        {
            goes.Clear();
            if (gains.Owns(kind) && !gains.Goes(kind)) RoadCut.Button(goes, Wide * .5f, 17, Wide - 2 * In, 32, $"Put {ClimbBook.MaskNames[kind]} in the team", 20, false, team, "road-team");
        }

        /// <summary>Everything as it is now. `arm`: the weapon in his hand, his own or one he only tries.</summary>
        public void Say(int arm)
        {
            this.arm = arm;
            int was = steps;
            steps = StepsNow;
            if (steps != was)
            {
                tree.Grow(steps + 1);
                numbers.Shine();
                if (was == 0 || steps == 0) Fruit(steps > 0);
                Plate();
                twigs.MarkDirtyRepaint();
            }
            Goes();
            foreach (var c in cards) c.Say();
            bool his = gains.Owns(kind);
            // Who is free now is that, whatever he tries in his hand.
            if (!his && gains.Open) Gold("Take", 0, false);
            else if (arm > 0 && gains.Arms[kind] == 0) Gold(his ? RoadTold.Weapon(kind, arm) : RoadTold.Needs(kind), his ? RoadKits.Of(kind).ArmPrice : -1, false);
            else if (!his) Gold($"Next hero: {gains.Until} more paper", -1, false);
            else if (gains.Waits(kind)) Gold("Choose one, you can always change", -1, false);
            else if (gains.Full(kind)) Gold($"Level {RoadGains.Levels}", -1, false);
            else Gold($"Level {steps + 1}", gains.Price(kind), true);
            Figures();
        }

        void Figures()
        {
            bool next = over && gains.Owns(kind) && !gains.Full(kind) && (arm == 0 || gains.Arms[kind] > 0);
            int to = under > steps ? under : steps + 1;
            numbers.Say(RoadTold.Blow(kind, arm), HealthAt(steps), BlowAt(steps), HealthAt(to), BlowAt(to), next || under > steps, RoadTold.Each(kind, arm));
        }

        /// <summary>There is not enough paper for it.</summary>
        public void No() => shake = 1;
        /// <summary>It is paid.</summary>
        public void Shine() => shine = 1;

        float beat;
        public void Step(float dt)
        {
            beat += dt;
            turn = Mathf.MoveTowards(turn, 1, dt * 5.5f);
            float u = MaskClimbScreen.Smooth(0, 1, turn);
            body.style.opacity = u;
            body.style.translate = new Translate(side * 22 * (1 - u), 0);
            tree.Step(dt);
            numbers.Step(dt);
            float wave = .5f + .5f * Mathf.Sin(beat * 3.4f);
            foreach (var c in cards) c.Step(dt, wave);
            hop = Mathf.Max(0, hop - dt * 3);
            float up = -8 * Mathf.Sin(Mathf.PI * hop);
            if (plate != null) plate.style.translate = new Translate(0, round ? 0 : up);
            hangs.style.translate = new Translate(0, round ? up : 0);
            shake = Mathf.Max(0, shake - dt * 3.2f);
            gold.style.translate = new Translate(9 * shake * Mathf.Sin(shake * 22), (over && can ? -2 : 0) + (plate == null && !round ? up : 0));
            if (shine > 0) { shine = Mathf.Max(0, shine - dt * 3); if (can) gold.MarkDirtyRepaint(); }
        }
    }
}
