using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What he can do, on the right of the heroes' screen (2026-12-25): his skill in one sentence and his blocks as they lie in the fight, one, two and three
    /// joined, with one number under each; his special, the round block; his weapons, two or three; his talents, one of his third level and one of his seventh. The groups are
    /// parted by a hair line and by room, and a slot lies only under what can be pressed. He does on the road whatever is pressed or pointed at here (RoadHeroes).
    /// What is not his yet is a dark place with a lock that says when it comes, and it turns over the moment it is his.
    /// </summary>
    internal sealed class RoadSkillSheet
    {
        public const float X = 868;
        const float Y = 62, W = 392, H = 540, In = 20, Wide = W - 2 * In, SlotW = 112, SlotH = 116, SlotGap = 8, BlockY = 37, TileGap = 8, TileW = (Wide - TileGap) * .5f, TileH = 56,
            PieceW = 46, PieceH = 58, SlotsY = 80, SpecialY = 223, Disc = 68, WeaponY = 314, TalentY = 406, RowH = 44, RowGap = 5;
        /// <summary>How big his blocks lie there: three joined have to fit as well.</summary>
        static readonly float[] Big = { .92f, .92f, .76f };
        /// <summary>The middle of his single block.</summary>
        public static readonly Vector2 Single = new Vector2(X + In + SlotW * .5f, Y + SlotsY + BlockY);
        const int Round = RoadFight.Round;

        readonly RoadGains gains;
        readonly Action<int> points, press, weapon, talent;
        readonly Action<int, int> over;
        readonly VisualElement root;
        VisualElement body, special, title, way;
        Label skill, does;
        readonly Label[] numbers = new Label[3];
        readonly VisualElement[] signs = new VisualElement[3], lying = new VisualElement[Round];
        readonly float[] pops = new float[Round];
        readonly Arm[] arms = new Arm[3];
        readonly VisualElement[] rows = new VisualElement[2];
        /// <summary>What shakes because it cannot be had yet.</summary>
        VisualElement shaken;
        /// <summary>What stands in the two rows now: a lock (0), the button (1; 2: gold), and from 3 on the talent he has. The special: 0 locked, 1 his. Under 0:
        /// nothing yet.</summary>
        readonly int[] choice = { -1, -1 };
        int round = -1;
        /// <summary>Which way his blocks strike: forward (0) or all around (1). Under 0: it is not said.</summary>
        int strikes = -1;
        int kind, arm, steps, pick, fork;
        float turn = 1, side, shake;

        bool His => gains.Owns(kind);

        /// <summary>`points`: the pointer is on a block of this size (0: on none any longer); `press`: it is pressed. `over`: it is on this weapon, from 1 on, or on this talent, 1 to 4
        /// (0, 0: on none); `weapon`: pressed. `talent`: he wants to choose the first (1) or the second (2).</summary>
        public RoadSkillSheet(VisualElement parent, RoadGains gains, Action<int> points, Action<int> press, Action<int, int> over, Action<int> weapon, Action<int> talent)
        {
            (this.gains, this.points, this.press, this.over, this.weapon, this.talent) = (gains, points, press, over, weapon, talent);
            root = RoadCut.Part(parent, 0, 0, 1280, 720);
        }

        /// <summary>Something is chosen over it: it is nearly gone, or its words would shine through the title there.</summary>
        public bool Under { set => root.style.opacity = value ? .3f : 1; }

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
            // In a row: which way it strikes stands right behind its name, however long that is.
            title = RoadKit.Row(board, In, 14 - .066f * 26, Wide, 34, Justify.FlexStart);
            title.style.alignItems = Align.FlexStart;
            title.Add(skill = RoadKit.NameIn("", 26, RoadKit.Text));
            way = null;
            strikes = -1;
            RoadKit.Right(board, In, 23, Wide, "Skill", 16, RoadKit.Dim);
            does = RoadKit.Say(board, In, 49, "", 17, RoadKit.Text);
            RoadCut.Fit(does, Wide, 17);
            for (int n = 1; n <= 3; n++) Joined(board, n, In + (n - 1) * (SlotW + SlotGap));
            RoadKit.Line(board, In, SpecialY - 12, Wide);
            special = RoadCut.Part(board, In, SpecialY, Wide, 72);
            RoadKit.Line(board, In, WeaponY - 10, Wide);
            RoadKit.Say(board, In, WeaponY, "Weapon", 16, RoadKit.Dim);
            Array.Clear(arms, 0, arms.Length);
            int many = RoadKits.Of(kind).Arms;
            float left = In;
            if (His) for (int i = 0; i < many; i++)
            {
                float w = many > 2 ? Three[i] : TileW;
                arms[i] = new Arm(this, board, i, left, WeaponY + 24, w, many > 2);
                left += w + TileGap;
            }
            else Shut(RoadCut.Part(board, In, WeaponY + 24, Wide, TileH), TileH, "When he joins", "road-weapon-0");
            RoadKit.Say(board, In, TalentY, "Talents", 16, RoadKit.Dim);
            for (int i = 0; i < 2; i++) rows[i] = RoadCut.Part(board, In, TalentY + 24 + (RowH + RowGap) * i, Wide, RowH);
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
            does.text = RoadTold.SkillDoes(kind, arm, pick);
            Way();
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

        /// <summary>Which way his blocks strike, once that counts for anything: it goes with the weapon and with the talent.</summary>
        void Way()
        {
            string says = RoadStrikes.Shown(gains) ? RoadTold.Strikes(kind, arm, pick) : null;
            int now = says == null ? -1 : RoadFight.AllAround(kind, arm, pick) ? 1 : 0;
            if (now == strikes) return;
            strikes = now;
            way?.RemoveFromHierarchy();
            way = null;
            if (now < 0) return;
            title.Add(way = new VisualElement { pickingMode = PickingMode.Ignore });
            way.style.flexDirection = FlexDirection.Row;
            // On the line the name stands on.
            var words = RoadKit.In(says, 17, RoadKit.Text, false, 5);
            RoadStrikes.Sign(way, now == 1, 18, RoadKit.Text, 14, 12.2f);
            words.style.marginTop = 11.1f;
            way.Add(words);
        }

        // --- His blocks ---

        void Joined(VisualElement board, int n, float x)
        {
            var slot = RoadKit.Tap(board, x, SlotsY, SlotW, SlotH, RoadKit.Slot.Deep, "road-block-" + n, () => press(n), on => points(on ? n : 0));
            float k = Big[n - 1], w = PieceW * n * k;
            var lies = lying[n - 1] = RoadCut.Part(slot, (SlotW - w) * .5f, BlockY - PieceH * k * .5f, w, PieceH * k);
            lies.usageHints = UsageHints.DynamicTransform;
            var drawn = RoadCut.Part(lies, 0, 0, PieceW * n, PieceH);
            drawn.style.transformOrigin = new TransformOrigin(0, 0);
            drawn.style.scale = new Scale(Vector3.one * k);
            Blocks(drawn, n, kind);
            RoadKit.Mid(slot, 0, 69, SlotW, n == 1 ? "1 block" : n + " joined", 16, RoadKit.Dim);
            var row = RoadKit.Row(slot, 0, 86, SlotW, 24);
            row.Add(signs[n - 1] = RoadKit.SignIn("sword", 17));
            row.Add(numbers[n - 1] = RoadKit.In("", 20, RoadKit.Text, true, 6));
        }

        static void Blocks(VisualElement on, int n, int kind)
        {
            for (int i = 0; i < n; i++)
            {
                new PaperPiece(on, i * PieceW, 0, PieceW, PieceH, kind) { Of = n, Close = true }.Set(kind, i == 0, i == n - 1, false, 1.8f);
                new ClimbMask(on, (i + .5f) * PieceW, PieceH * .5f, 33, kind) { OnBlock = true };
            }
        }

        // --- Another one's blocks, beside the road ---

        /// <summary>One block or two joined of another hero's at the foot of the page, left of whoever stands there (2026-12-26): they come up, and a moment later they go off as a
        /// press does in the fight (RoadRow). They wake the hare, who does nothing by himself. Both are made with the page and wait there unseen.</summary>
        public sealed class Mate
        {
            /// <summary>Their middle, on the dark earth under the road: right of the left board, left of the hero's feet. How big they are beside those on the board; seconds to come up and to be
            /// gone; px they rise as they go.</summary>
            const float MidX = 346, MidY = 662, Big = 1.2f, UpTime = .18f, OffTime = .20f, Rise = 14;
            readonly VisualElement[] all;
            int seen;
            float t;
            bool off, told;

            /// <summary>So many joined lie there now (0: none).</summary>
            public int Size { get; private set; }

            /// <summary>`left`: they begin there and not round MidX, up to so many joined.</summary>
            public Mate(VisualElement parent, int kind, float left = -1, int most = 2)
            {
                all = new VisualElement[most];
                for (int n = 1; n <= all.Length; n++)
                {
                    var part = all[n - 1] = RoadCut.Part(parent, (left < 0 ? MidX : left + PieceW * n * Big * .5f) - PieceW * n * .5f, MidY - PieceH * .5f, PieceW * n, PieceH);
                    part.usageHints = UsageHints.DynamicTransform;
                    Blocks(part, n, kind);
                    Away(part);
                }
            }

            /// <summary>So many joined come up.</summary>
            public void Lies(int size) => (Size, t, off) = (size, 0, false);
            /// <summary>They are pressed.</summary>
            public void Goes() => (t, off, told) = (0, true, false);
            public void Hide() => Size = 0;

            /// <summary>Not seen, and out of the picture. Not display None: with that they would be laid out and drawn anew each time.</summary>
            static void Away(VisualElement part)
            {
                part.style.opacity = 0;
                part.style.translate = new Translate(-2000, 0);
            }

            public void Step(float dt)
            {
                if (off && t >= OffTime) Size = 0;
                if (seen > 0 && seen != Size) Away(all[seen - 1]);
                seen = Size;
                if (Size == 0) return;
                t += dt;
                float u = Mathf.Clamp01(t / (off ? OffTime : UpTime)), left = 1 - u, big, lit, up = 0;
                if (off)
                {
                    // Like a block in the fight's row, only that it hardly rises: the hero's feet are right over it.
                    if (!told)
                    {
                        told = true;
                        Sfx.Once("deal", Size == 1 ? 1.12f : .95f);
                        Sfx.Play(Size == 1 ? "whoosh" : "gust", Size == 1 ? 1.15f : 1);
                    }
                    big = 1 + .16f * Mathf.Sin(Mathf.PI * Mathf.Min(1, 1.3f * u)) - .3f * Mathf.Max(0, u - .77f) / .23f;
                    lit = 1 - Mathf.Pow(u, 6);
                    up = Rise * (1 - left * left * left);
                }
                else
                {
                    // A little too big, and back.
                    big = 1 - .5f * left * left * (2.7f * left - 1.7f);
                    lit = Mathf.Min(1, 3 * u);
                }
                var part = all[Size - 1];
                part.style.opacity = lit;
                part.style.translate = new Translate(0, -up);
                part.style.scale = new Scale(Vector3.one * Big * big);
            }
        }

        /// <summary>The llama's scarf round two of these: it hangs between them, and is drawn straight as the two go off together (RoadScarf.cs).</summary>
        public sealed class Tie
        {
            /// <summary>Where the second one's blocks begin; the scarf's own place on the page; half as wide as it is.</summary>
            public const float Second = 452;
            const float X = 306, Y = 634, W = 320, H = 84, Half = 6.5f, From = 14, Gap = 70;
            readonly VisualElement part;
            readonly List<Vector2> path = new List<Vector2>(40);
            int size;
            float t, tight;
            bool off;

            public Tie(VisualElement parent)
            {
                part = RoadCut.Part(parent, X, Y, W, H, Draws);
                part.usageHints = UsageHints.DynamicTransform;
                Hide();
            }

            /// <summary>Round one block and round so many joined of the other's.</summary>
            public void Lies(int joined)
            {
                (size, t, off, tight) = (joined, 0, false, 0);
                part.style.translate = new Translate(0, 0);
                part.MarkDirtyRepaint();
            }
            public void Goes() { if (size > 0) (t, off) = (0, true); }
            public void Hide()
            {
                size = 0;
                part.style.opacity = 0;
                part.style.translate = new Translate(-2000, 0);
            }

            public void Step(float dt)
            {
                if (size == 0) return;
                t += dt;
                if (off && t > .30f) { Hide(); return; }
                part.style.opacity = off ? 1 - Mathf.Pow(t / .30f, 3) : Mathf.Clamp01((t - .06f) / .1f);
                float now = off ? Mathf.Clamp01(t / .05f) : 0;
                if (now == tight) return;
                tight = now;
                part.MarkDirtyRepaint();
            }

            void Draws(MeshGenerationContext ctx)
            {
                if (size == 0) return;
                float one = PieceW * 1.2f, y = 40, a = From + one, b = From + one + Gap, end = b + one * size - 6;
                path.Clear();
                path.Add(new Vector2(From - 2, y));
                for (int i = 0; i <= 14; i++) { float u = i / 14f; path.Add(new Vector2(Mathf.Lerp(a, b, u), y + (1 - tight) * 24 * 4 * u * (1 - u))); }
                path.Add(new Vector2(end, y));
                // Its end hangs down from the last one.
                path.Add(new Vector2(end + 5, y + 3));
                path.Add(new Vector2(end + 8, y + 32 - 10 * tight));
                var p = ctx.painter2D;
                p.lineJoin = LineJoin.Round;
                p.lineCap = LineCap.Butt;
                void Line(Color ink, float wide)
                {
                    p.strokeColor = ink;
                    p.lineWidth = wide;
                    p.BeginPath();
                    p.MoveTo(path[0]);
                    for (int i = 1; i < path.Count; i++) p.LineTo(path[i]);
                    p.Stroke();
                }
                Line(Design.Hex(0x1a1322), 2 * Half + 5);
                Line(Design.Hex(0x3a5cff), 2 * Half);
                // White stripes across, every so many px of its length.
                float s = 0, next = 9;
                p.strokeColor = Design.Hex(0xfff8ea);
                p.lineWidth = 6;
                for (int i = 1; i < path.Count; i++)
                {
                    var way = path[i] - path[i - 1];
                    float far = way.magnitude;
                    if (far < .01f) continue;
                    way /= far;
                    for (; next <= s + far; next += 17)
                    {
                        var at = path[i - 1] + way * (next - s);
                        var side = new Vector2(-way.y, way.x) * Half;
                        p.BeginPath();
                        p.MoveTo(at - side);
                        p.LineTo(at + side);
                        p.Stroke();
                    }
                    s += far;
                }
            }
        }

        // --- His special ---

        Label hits;
        /// <summary>Where the words beside the round block begin.</summary>
        const float Beside = 82;

        void Special(double might, bool came)
        {
            special.Clear();
            hits = null;
            bool has = round == 1;
            float lit = 0;
            VisualElement under = null;
            under = RoadCut.Part(special, -8, -7, Wide + 16, Disc + 14, ctx => RoadCut.Fill(ctx, RoadCut.Box(0, 0, Wide + 16, Disc + 14, 4), new Color(RoadKit.Head.r, RoadKit.Head.g, RoadKit.Head.b, lit)));
            RoadCut.Feels(special, -8, -7, Wide + 16, Disc + 14, "road-block-4", on =>
            {
                if (!has) return;
                lit = on ? 1 : 0;
                under.MarkDirtyRepaint();
                if (on) Sfx.Once("tap", 1.2f, .05f);
                points(on ? Round : 0);
            }, () => { if (has) press(Round); else No(special); });
            var disc = lying[Round - 1] = RoadCut.Part(special, 0, 0, Disc, Disc);
            disc.usageHints = UsageHints.DynamicTransform;
            var turns = RoadCut.Part(disc, 0, 0, Disc, Disc);
            VisualElement dark = null;
            if (!has || came)
            {
                dark = RoadCut.Part(turns, 0, 0, Disc, Disc, ctx =>
                {
                    var mid = new Vector2(Disc * .5f, Disc * .5f);
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, Disc * .5f - 1), Design.Hex(0x453d55));
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, Disc * .5f - 3), RoadKit.ShutDark);
                });
                RoadKit.Icon(dark, "lock", 23, 22, 22);
            }
            if (!has)
            {
                RoadKit.Say(special, Beside, 12, "Special", 17, RoadKit.Dim);
                RoadKit.Say(special, Beside, 34, "At level 2", 17, RoadKit.Dim);
                return;
            }
            var bright = new RoadRound(turns, 0, 0, Disc, Disc, kind);
            RoadKit.Name(special, Beside, 0, RoadTold.Special(kind), 24, RoadKit.Text);
            RoadKit.Right(special, 0, 7, Wide, "Special", 16, RoadKit.Dim);
            hits = RoadKit.Say(special, Beside, 29, RoadTold.SpecialDoes(kind, might), 17, RoadKit.Text);
            RoadCut.Fit(hits, Wide - Beside, 17);
            var small = RoadCut.Part(special, Beside, 50.5f, PieceW, PieceH);
            small.style.transformOrigin = new TransformOrigin(0, 0);
            small.style.scale = new Scale(Vector3.one * .31f);
            Blocks(small, 1, kind);
            RoadKit.Say(special, Beside + 19, 50, $"comes after {RoadKits.Of(kind).Calls} of his blocks", 16, RoadKit.Dim);
            if (came) RoadShape.Turn(turns, dark, bright, .1f, "equip");
        }

        // --- His weapons ---

        /// <summary>So wide are three in the same room, each as its name needs it.</summary>
        static readonly float[] Three = { 86, 134, 116 };

        /// <summary>One of them: the one in his hand has a gold line, the others say how to get them there. `three`: three stand side by side, the name over the picture.</summary>
        sealed class Arm
        {
            readonly RoadSkillSheet of;
            readonly int arm;
            readonly RoadKit.Hole tile;
            readonly VisualElement sign, picture;
            readonly Label word;
            readonly bool three;
            VisualElement dark;

            public Arm(RoadSkillSheet of, VisualElement on, int arm, float x, float y, float w, bool three)
            {
                (this.of, this.arm, this.three) = (of, arm, three);
                tile = RoadKit.Tap(on, x, y, w, TileH, RoadKit.Slot.Up, "road-weapon-" + arm, () => { if (Shut) of.No(tile); else of.weapon(arm); }, o => of.over(o && !Shut ? arm + 1 : 0, 0));
                tile.usageHints = UsageHints.DynamicTransform;
                if (three)
                {
                    picture = RoadKit.Weapon(tile, of.kind, arm, 5, 25, 28);
                    if (!His) dark = RoadKit.Weapon(tile, of.kind, arm, 5, 25, 28, true);
                    RoadKit.Mid(tile, 0, 3, w, RoadTold.Weapon(of.kind, arm), 16, RoadKit.Text, true);
                    // On the picture's corner: beside it there is only room for the word.
                    sign = RoadKit.Icon(tile, "check", 23, 41, 13);
                    word = RoadKit.Say(tile, 37, 29, "", 16, RoadKit.Dim);
                    return;
                }
                picture = RoadKit.Weapon(tile, of.kind, arm, 7, 8, 40);
                if (!His) dark = RoadKit.Weapon(tile, of.kind, arm, 7, 8, 40, true);
                // "Thunder hammer", the longest, comes to 16 px in this room.
                RoadCut.Fit(RoadKit.Say(tile, 53, 6, RoadTold.Weapon(of.kind, arm), 18, RoadKit.Text, true), TileW - 57, 18);
                sign = RoadKit.Icon(tile, "check", 53, 32, 15);
                word = RoadKit.Say(tile, 73, 30, "", 16, RoadKit.Dim);
            }

            bool His => arm <= of.gains.Arms[of.kind];
            /// <summary>It is not his, and nobody sells it yet: there is no shop, or the one before it comes first.</summary>
            bool Shut => !His && !(of.gains.Shops && of.gains.Ware(of.kind) == arm);

            public void Say()
            {
                bool held = His && of.gains.Holds[of.kind] == arm;
                tile.Look = held ? RoadKit.Slot.On : Shut ? RoadKit.Slot.Deep : RoadKit.Slot.Up;
                if (dark != null) dark.style.display = Shut ? DisplayStyle.Flex : DisplayStyle.None;
                picture.style.display = Shut ? DisplayStyle.None : DisplayStyle.Flex;
                sign.style.display = held || !His ? DisplayStyle.Flex : DisplayStyle.None;
                RoadKit.Turn(sign, held ? "check" : "lock");
                word.text = held ? "In use" : His ? "Use" : !Shut ? "In the shop" : arm > of.gains.Arms[of.kind] + 1 ? "Later" : $"After {RoadGains.ShopFrom} fights";
                if (!three) word.style.left = held || !His ? 73 : 53;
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
                RoadKit.Button(bright, 0, 0, Wide, RowH, now == 2 ? RoadKit.Push.Pay : RoadKit.Push.Plain, "Choose a talent", 20, id, () => talent(row + 1));
                if (!came) return;
                var dark = RoadCut.Part(turns, 0, 0, Wide, RowH);
                RoadKit.MakeSlot(dark, 0, 0, Wide, RowH);
                RoadShape.Turn(turns, dark, bright, .1f, "equip");
                return;
            }
            int n = now - 2;
            var t = RoadKit.Tap(on, 0, 0, Wide, RowH, RoadKit.Slot.Up, id, () => talent(row + 1), o => over(0, o ? n : 0));
            RoadKit.Icon(t, RoadTold.CardSign(kind, n), 8, 8, 28);
            RoadKit.Say(t, 46, 2, RoadTold.Card(kind, n), 17, RoadKit.Text, true);
            RoadCut.Fit(RoadKit.Say(t, 46, 21, RoadTold.CardDoes(kind, arm, n).Replace('\n', ' '), 16, RoadKit.Dim), Wide - 54, 16);
            RoadKit.Right(t, 0, 3, Wide - 10, "Change", 16, RoadKit.Text);
        }

        /// <summary>A dark row with a lock that says when it comes.</summary>
        void Shut(VisualElement on, float h, string when, string id)
        {
            on.usageHints = UsageHints.DynamicTransform;
            var slot = RoadKit.MakeSlot(on, 0, 0, Wide, h);
            // Where the sign and the name of a talent stand once there is one.
            RoadKit.Icon(slot, "lock", 12, h * .5f - 9, 18);
            RoadKit.Say(slot, 42, h * .5f - 10, when, 17, RoadKit.Dim);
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
                if (lying[i] != null) lying[i].style.scale = new Scale(Vector3.one * (1 + (i == 2 ? .05f : .14f) * Mathf.Sin(Mathf.PI * pops[i])));
            }
            if (shake <= 0) return;
            shake = Mathf.Max(0, shake - dt * 3.2f);
            shaken.style.translate = new Translate(7 * shake * Mathf.Sin(shake * 22), 0);
        }
    }
}
