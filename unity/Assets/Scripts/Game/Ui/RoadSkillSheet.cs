using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What he can do, on the right of the heroes' screen (2026-12-25): his skill in one sentence and his blocks as they lie in the fight, one, two and three
    /// joined, with one number under each; his special, the round block; his two weapons; his talents, one of his third level and one of his seventh. He does on
    /// the road whatever is pressed or pointed at here (RoadHeroes). What is not his yet is a dark place with a lock that says when it comes, and it turns over
    /// the moment it is his.
    /// </summary>
    internal sealed class RoadSkillSheet
    {
        public const float X = 868;
        const float Y = 74, W = 392, H = 508, In = 20, Wide = W - 2 * In, SlotW = 112, SlotH = 118, SlotGap = 8, TileGap = 10, TileW = (Wide - TileGap) * .5f,
            PieceW = 46, PieceH = 58, SlotsY = 74, SpecialY = 206, WeaponY = 288, TalentY = 375, RowH = 43, RowGap = 4;
        /// <summary>How big his blocks lie there: three joined have to fit as well.</summary>
        static readonly float[] Big = { .92f, .92f, .76f };
        /// <summary>The middle of his single block.</summary>
        public static readonly Vector2 Single = new Vector2(X + In + SlotW * .5f, Y + SlotsY + 36);
        const int Round = RoadFight.Round;

        readonly RoadGains gains;
        readonly Action<int> points, press, weapon, talent;
        readonly Action<int, int> over;
        readonly VisualElement root;
        VisualElement body, special;
        Label skill, does;
        readonly Label[] numbers = new Label[3];
        readonly VisualElement[] signs = new VisualElement[3], lying = new VisualElement[Round];
        readonly float[] pops = new float[Round];
        readonly Arm[] arms = new Arm[2];
        readonly VisualElement[] rows = new VisualElement[2];
        /// <summary>What shakes because it cannot be had yet.</summary>
        VisualElement shaken;
        /// <summary>What stands in the two rows now: a lock (0), the button (1; 2: gold), and from 3 on the talent he has. The special: 0 locked, 1 his. Under 0:
        /// nothing yet.</summary>
        readonly int[] choice = { -1, -1 };
        int round = -1;
        int kind, arm, steps, pick, fork;
        float turn = 1, side, shake;

        bool His => gains.Owns(kind);

        /// <summary>`points`: the pointer is on a block of this size (0: on none any longer); `press`: it is pressed. `over`: it is on this weapon, 1 or 2, or on this talent, 1 to 4
        /// (0, 0: on none); `weapon`: pressed. `talent`: he wants to choose the first (1) or the second (2).</summary>
        public RoadSkillSheet(VisualElement parent, RoadGains gains, Action<int> points, Action<int> press, Action<int, int> over, Action<int> weapon, Action<int> talent)
        {
            (this.gains, this.points, this.press, this.over, this.weapon, this.talent) = (gains, points, press, over, weapon, talent);
            root = RoadCut.Part(parent, 0, 0, 1280, 720);
        }

        /// <summary>It is about him from now on. `from`: the side he comes from (0: it was not open).</summary>
        public void Turn(int kind, int arm, int steps, int pick, int fork, int from)
        {
            this.kind = kind;
            body?.RemoveFromHierarchy();
            body = RoadCut.Part(root, 0, 0, 1280, 720);
            body.usageHints = UsageHints.DynamicTransform;
            (side, turn, shake, shaken) = (from, from == 0 ? 1 : 0, 0, null);
            choice[0] = choice[1] = round = -1;
            Array.Clear(pops, 0, pops.Length);
            var board = RoadKit.Frame(body, X, Y, W, H);
            skill = RoadKit.Say(board, In, 11, "", 26, RoadKit.Text, true);
            RoadKit.Right(board, In, 19, Wide, "Skill", 16, RoadKit.Gold, true);
            does = RoadKit.Say(board, In, 44, "", 17, RoadKit.Text);
            RoadCut.Fit(does, Wide, 17);
            for (int n = 1; n <= 3; n++) Joined(board, n, In + (n - 1) * (SlotW + SlotGap));
            RoadKit.Line(board, In, SpecialY - 5, Wide);
            special = RoadCut.Part(board, In, SpecialY, Wide, 72);
            RoadKit.Line(board, In, WeaponY - 8, Wide);
            RoadKit.Say(board, In, WeaponY, "Weapon", 16, RoadKit.Gold, true);
            arms[0] = arms[1] = null;
            if (His) for (int i = 0; i < 2; i++) arms[i] = new Arm(this, board, i, In + i * (TileW + TileGap), WeaponY + 22);
            else Shut(RoadCut.Part(board, In, WeaponY + 22, Wide, 58), 58, "When he joins", "road-weapon-0");
            RoadKit.Say(board, In, TalentY, "Talents", 16, RoadKit.Gold, true);
            for (int i = 0; i < 2; i++) rows[i] = RoadCut.Part(board, In, TalentY + 21 + (RowH + RowGap) * i, Wide, RowH);
            Say(arm, steps, pick, fork);
            Step(0);
        }

        /// <summary>He has another weapon, level or talent: everything as it is now. What has just become his turns over.</summary>
        public void Say(int arm, int steps, int pick, int fork)
        {
            bool other = arm != this.arm;
            (this.arm, this.steps, this.pick, this.fork) = (arm, steps, pick, fork);
            double might = RoadKits.Of(kind).Might * RoadGains.Power(steps);
            skill.text = RoadTold.Skill(kind, arm);
            does.text = RoadTold.SkillDoes(kind, arm);
            for (int i = 0; i < 3; i++)
            {
                numbers[i].text = RoadTold.Number(kind, arm, i + 1, might, pick);
                RoadKit.Turn(signs[i], RoadTold.Sign(kind, arm));
            }
            foreach (var a in arms) a?.Say();
            int now = steps > 0 ? 1 : 0;
            if (now != round) { bool came = round == 0; round = now; Special(might, came); }
            else if (hits != null) hits.text = RoadTold.SpecialDoes(kind, might);
            for (int i = 0; i < 2; i++)
            {
                bool waits = i == 0 ? gains.PickWaits(kind) : gains.ForkWaits(kind);
                // One gold thing at a time: the first one first.
                now = !(i == 0 ? gains.Picking(kind) : gains.Forking(kind)) ? 0 : waits ? i == 0 || !gains.PickWaits(kind) ? 2 : 1 : 2 + (i == 0 ? pick : 2 + fork);
                if (now == choice[i] && !(other && now > 2)) continue;
                bool came = choice[i] == 0;
                choice[i] = now;
                Talent(i, now, came);
            }
        }

        // --- His blocks ---

        void Joined(VisualElement board, int n, float x)
        {
            var slot = RoadKit.Tap(board, x, SlotsY, SlotW, SlotH, RoadKit.Slot.Deep, "road-block-" + n, () => press(n), on => points(on ? n : 0));
            float k = Big[n - 1], w = PieceW * n * k;
            var lies = lying[n - 1] = RoadCut.Part(slot, (SlotW - w) * .5f, 36 - PieceH * k * .5f, w, PieceH * k);
            lies.usageHints = UsageHints.DynamicTransform;
            var drawn = RoadCut.Part(lies, 0, 0, PieceW * n, PieceH);
            drawn.style.transformOrigin = new TransformOrigin(0, 0);
            drawn.style.scale = new Scale(Vector3.one * k);
            Blocks(drawn, n);
            RoadKit.Mid(slot, 0, 66, SlotW, n == 1 ? "1 block" : n + " joined", 16, RoadKit.Dim);
            var row = RoadKit.Row(slot, 0, 84, SlotW, 28);
            row.Add(signs[n - 1] = RoadKit.SignIn("sword", 20));
            row.Add(numbers[n - 1] = RoadKit.In("", 22, RoadKit.Text, true, 6));
        }

        void Blocks(VisualElement on, int n)
        {
            for (int i = 0; i < n; i++)
            {
                new PaperPiece(on, i * PieceW, 0, PieceW, PieceH, kind) { Of = n, Close = true }.Set(kind, i == 0, i == n - 1, false, 1.8f);
                new ClimbMask(on, (i + .5f) * PieceW, PieceH * .5f, 33, kind) { OnBlock = true };
            }
        }

        // --- His special ---

        Label hits;

        void Special(double might, bool came)
        {
            special.Clear();
            hits = null;
            bool has = round == 1;
            float lit = 0;
            VisualElement under = null;
            under = RoadCut.Part(special, -6, -1, Wide + 12, 74, ctx => RoadCut.Fill(ctx, RoadKit.Round(0, 0, Wide + 12, 74, 6), new Color(RoadKit.Head.r, RoadKit.Head.g, RoadKit.Head.b, lit)));
            RoadCut.Feels(special, -6, -1, Wide + 12, 74, "road-block-4", on =>
            {
                if (!has) return;
                lit = on ? 1 : 0;
                under.MarkDirtyRepaint();
                if (on) Sfx.Once("tap", 1.2f, .05f);
                points(on ? Round : 0);
            }, () => { if (has) press(Round); else No(special); });
            var disc = lying[Round - 1] = RoadCut.Part(special, 0, 3, 66, 66);
            disc.usageHints = UsageHints.DynamicTransform;
            var turns = RoadCut.Part(disc, 0, 0, 66, 66);
            VisualElement dark = null;
            if (!has || came)
            {
                dark = RoadCut.Part(turns, 0, 0, 66, 66, ctx => RoadShape.Round(ctx, new Vector2(33, 33), 31));
                RoadKit.Icon(dark, "lock", 19, 18, 28);
            }
            if (!has)
            {
                RoadKit.Say(special, 78, 11, "Special", 21, RoadKit.Dim, true);
                RoadKit.Say(special, 78, 37, "At level 2", 17, RoadKit.Dim);
                return;
            }
            var bright = new RoadRound(turns, 0, 0, 66, 66, kind);
            RoadKit.Say(special, 78, 1, RoadTold.Special(kind), 21, RoadKit.Text, true);
            RoadKit.Right(special, 0, 5, Wide, "Special", 16, RoadKit.Gold, true);
            hits = RoadKit.Say(special, 78, 26, RoadTold.SpecialDoes(kind, might), 17, RoadKit.Text);
            RoadCut.Fit(hits, Wide - 78, 17);
            var small = RoadCut.Part(special, 78, 49, PieceW, PieceH);
            small.style.transformOrigin = new TransformOrigin(0, 0);
            small.style.scale = new Scale(Vector3.one * .32f);
            Blocks(small, 1);
            RoadKit.Say(special, 98, 48, $"comes after {RoadKits.Of(kind).Calls} of his blocks", 16, RoadKit.Dim);
            if (came) RoadShape.Turn(turns, dark, bright, .1f, "equip");
        }

        // --- His weapons ---

        /// <summary>One of the two: the one in his hand has a pale frame, the other one says how to get it there.</summary>
        sealed class Arm
        {
            readonly RoadSkillSheet of;
            readonly int arm;
            readonly RoadKit.Hole tile;
            readonly VisualElement sign, picture;
            readonly Label word;
            VisualElement dark;

            public Arm(RoadSkillSheet of, VisualElement on, int arm, float x, float y)
            {
                (this.of, this.arm) = (of, arm);
                tile = RoadKit.Tap(on, x, y, TileW, 58, RoadKit.Slot.Up, "road-weapon-" + arm, () => { if (Shut) of.No(tile); else of.weapon(arm); }, o => of.over(o && !Shut ? arm + 1 : 0, 0));
                tile.usageHints = UsageHints.DynamicTransform;
                picture = RoadKit.Weapon(tile, of.kind, arm, 7, 9, 40);
                if (!His) dark = RoadKit.Weapon(tile, of.kind, arm, 7, 9, 40, true);
                RoadCut.Fit(RoadKit.Say(tile, 53, 7, RoadTold.Weapon(of.kind, arm), 19, RoadKit.Text, true), TileW - 58, 19);
                sign = RoadKit.Icon(tile, "check", 53, 32, 18);
                word = RoadKit.Say(tile, 75, 31, "", 16, RoadKit.Dim);
            }

            bool His => arm == 0 || of.gains.Arms[of.kind] > 0;
            /// <summary>It is not his, and nobody sells it yet.</summary>
            bool Shut => !His && !of.gains.Shops;

            public void Say()
            {
                bool held = His && of.gains.Holds[of.kind] == arm;
                tile.Look = held ? RoadKit.Slot.On : Shut ? RoadKit.Slot.Deep : RoadKit.Slot.Up;
                if (dark != null) dark.style.display = Shut ? DisplayStyle.Flex : DisplayStyle.None;
                picture.style.display = Shut ? DisplayStyle.None : DisplayStyle.Flex;
                sign.style.display = held || !His ? DisplayStyle.Flex : DisplayStyle.None;
                RoadKit.Turn(sign, held ? "check" : "lock");
                word.text = held ? "In use" : His ? "Use" : Shut ? $"After {RoadGains.ShopFrom} fights" : "In the shop";
                word.style.left = held || !His ? 75 : 53;
                word.style.color = held ? RoadKit.Green : His ? RoadKit.Text : RoadKit.Dim;
            }
        }

        // --- His talents ---

        /// <summary>A row: his third level's, or his seventh's. It says what he has there and changes it with one press.</summary>
        void Talent(int row, int now, bool came)
        {
            var on = rows[row];
            on.Clear();
            string id = "road-talent-" + (row + 1);
            if (now == 0) { Shut(on, RowH, His ? $"At level {(row == 0 ? RoadGains.PickAt : RoadGains.ForkAt) + 1}" : "When he joins", id); return; }
            if (now < 3)
            {
                // It turns over inside the board: what of it swings out farther is not seen.
                var hold = RoadCut.Part(on, -10, -2, Wide + 20, RowH + 4);
                hold.style.overflow = Overflow.Hidden;
                var turns = RoadCut.Part(hold, 10, 2, Wide, RowH);
                var bright = RoadCut.Part(turns, 0, 0, Wide, RowH);
                RoadKit.Button(bright, 0, 0, Wide, RowH, now == 2 ? RoadKit.Push.Pay : RoadKit.Push.Plain, "Choose a talent", 21, id, () => talent(row + 1));
                if (!came) return;
                var dark = RoadCut.Part(turns, 0, 0, Wide, RowH);
                RoadKit.MakeSlot(dark, 0, 0, Wide, RowH);
                RoadShape.Turn(turns, dark, bright, .1f, "equip");
                return;
            }
            int n = now - 2;
            var t = RoadKit.Tap(on, 0, 0, Wide, RowH, RoadKit.Slot.Up, id, () => talent(row + 1), o => over(0, o ? n : 0));
            RoadKit.Icon(t, RoadTold.CardSign(kind, n), 7, 5, 33);
            RoadKit.Say(t, 49, 2, RoadTold.Card(kind, n), 17, RoadKit.Text, true);
            RoadCut.Fit(RoadKit.Say(t, 49, 21, RoadTold.CardDoes(kind, arm, n).Replace('\n', ' '), 16, RoadKit.Dim), Wide - 58, 16);
            RoadKit.Right(t, 0, 2, Wide - 11, "Change", 16, RoadKit.Gold, true);
        }

        /// <summary>A dark row with a lock that says when it comes.</summary>
        void Shut(VisualElement on, float h, string when, string id)
        {
            on.usageHints = UsageHints.DynamicTransform;
            var slot = RoadKit.MakeSlot(on, 0, 0, Wide, h);
            var row = RoadKit.Row(slot, 0, 0, Wide, h);
            row.Add(RoadKit.SignIn("lock", 24));
            row.Add(RoadKit.In(when, 18, RoadKit.Dim, true, 10));
            RoadCut.Feels(on, 0, 0, Wide, h, id, null, () => No(on));
        }

        void No(VisualElement on)
        {
            Sfx.Play("denied");
            Still();
            (shaken, shake) = (on, 1);
        }

        void Still() { if (shaken != null) shaken.style.translate = new Translate(0, 0); }

        // --- Every frame ---

        /// <summary>He does his block of this size: it jumps up there too, so that it is seen which one it is.</summary>
        public void Pops(int size) => pops[size - 1] = 1;
        /// <summary>Stone's block that came back has landed on his single one.</summary>
        public void Lands() { Pops(1); Sfx.Once("paper_land", 1, .08f); }

        public void Step(float dt)
        {
            turn = Mathf.MoveTowards(turn, 1, dt * 6);
            float u = MaskClimbScreen.Smooth(0, 1, turn);
            body.style.opacity = .25f + .75f * u;
            body.style.translate = new Translate(side * 14 * (1 - u), 0);
            for (int i = 0; i < Round; i++)
            {
                if (pops[i] <= 0) continue;
                pops[i] = Mathf.Max(0, pops[i] - dt * 4);
                if (lying[i] != null) lying[i].style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(Mathf.PI * pops[i])));
            }
            if (shake <= 0) return;
            shake = Mathf.Max(0, shake - dt * 3.2f);
            shaken.style.translate = new Translate(7 * shake * Mathf.Sin(shake * 22), 0);
        }
    }
}
