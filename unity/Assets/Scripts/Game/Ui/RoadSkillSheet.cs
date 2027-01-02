using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The leaves of the board on a hero's own page (RoadSkillSheet).</summary>
    internal enum RoadLeaf { Skill, Weapons, Talents }

    /// <summary>
    /// What he can do, on the right of his own page (2026-12-25), since 2027-01-02 on three leaves with a tab each (the designer's "took me a while to find where what weapons are, talents, I remember there
    /// was a skill tree, but I was unable to find it now"). "Skill": his skill in one sentence, his blocks as they lie in the fight, one, two and three joined, with one number beside each, and his special,
    /// the round block. "Weapons": everything he can hold, one under the other, with what it makes of his blocks. "Talents": the tree of his levels from above to below, his skill, his special, the two
    /// of his third level and the two of his seventh; one press and he has it. A tab says in green that something waits there to be chosen.
    /// He does on the road whatever is pressed or pointed at here (RoadHeroes). What is not his yet is dark with a lock and says when it comes, and it turns over the moment it is his.
    /// </summary>
    internal sealed class RoadSkillSheet
    {
        public const float X = 868;
        const float Y = 62, W = 392, H = 540, In = 20, Wide = W - 2 * In, TabX = 10, TabW = 120, TabGap = 6, TabH = 44,
            BlockY = 84, BlockH = 86, BlockGap = 8, BlocksW = 150, SpecialY = 388, Disc = 68, ArmY = 18, ArmH = 96, ArmGap = 9,
            NodeY = 16, NodeH = 42, NodeGap = 12, CardW = (Wide - 8) * .5f, CardH = 146, CardGap = 34;
        /// <summary>So many weapons have room under each other.</summary>
        internal const int Rows = 4;
        const int Round = RoadFight.Round;
        static readonly string[] Leaves = { "Skill", "Weapons", "Talents" }, Signs = { "skill", "weapon", "talents" };

        /// <summary>Where his single block lies now, and where Stone's comes back to: the middle of it, or on another leaf the tab that leads to it.</summary>
        public static Vector2 Single { get; private set; } = new Vector2(X + In + BlocksW * .5f, Y + TabH + BlockY + BlockH * .5f);

        readonly RoadGains gains;
        readonly Action<int> points, press, weapon, talent;
        readonly Action<int, int> over;
        readonly Action<RoadLeaf> open;
        readonly VisualElement root;
        readonly RoadKit.Tag[] tags = new RoadKit.Tag[3];
        VisualElement body, tabs, page, special, title, way, lines;
        Label skill, does;
        readonly Label[] numbers = new Label[3];
        readonly VisualElement[] signs = new VisualElement[3], lying = new VisualElement[Round];
        readonly float[] pops = new float[Round];
        readonly List<Arm> arms = new List<Arm>();
        /// <summary>The two talents of a level, and what stands over them.</summary>
        readonly VisualElement[] cards = new VisualElement[2];
        VisualElement second;
        /// <summary>What shakes because it cannot be had yet.</summary>
        VisualElement shaken;
        /// <summary>What is seen of his special and of his two levels of talents: 0 a lock, 1 they are his to choose, 2 and 3 which one he has. Under 0: nothing yet.</summary>
        readonly int[] choice = { -1, -1 };
        int round = -1;
        /// <summary>Which way his blocks strike: forward (0) or all around (1). Under 0: it is not said.</summary>
        int strikes = -1;
        int kind, arm, steps, pick, fork;
        float turn = 1, side, shake, fresh = 1;

        /// <summary>Which leaf is open.</summary>
        public RoadLeaf Leaf { get; private set; }

        bool His => gains.Owns(kind);

        /// <summary>`points`: the pointer is on a block of this size (0: on none any longer); `press`: it is pressed. `over`: it is on this weapon, from 1 on, or on this talent, 1 to 4
        /// (0, 0: on none); `weapon` and `talent`: pressed. `open`: another leaf is wanted.</summary>
        public RoadSkillSheet(VisualElement parent, RoadGains gains, Action<int> points, Action<int> press, Action<int, int> over, Action<int> weapon, Action<int> talent, Action<RoadLeaf> open)
        {
            (this.gains, this.points, this.press, this.over, this.weapon, this.talent, this.open) = (gains, points, press, over, weapon, talent, open);
            root = RoadCut.Part(parent, 0, 0, 1280, 720);
        }

        /// <summary>It is about him from now on, and this leaf is open. `from`: the side he comes from (0: it was not open).</summary>
        public void Turn(int kind, int arm, int steps, int pick, int fork, int from, RoadLeaf leaf)
        {
            this.kind = kind;
            body?.RemoveFromHierarchy();
            body = RoadCut.Part(root, 0, 0, 1280, 720);
            body.usageHints = UsageHints.DynamicTransform;
            (side, turn, shake, shaken) = (from, from == 0 ? 1 : 0, 0, null);
            RoadKit.Frame(body, X, Y + TabH, W, H - TabH);
            tabs = RoadCut.Part(body, X, Y, W, TabH + 6);
            page = RoadCut.Part(body, X, Y + TabH, W, H - TabH);
            (this.arm, this.steps, this.pick, this.fork) = (arm, steps, pick, fork);
            choice[0] = choice[1] = round = -1;
            Open(leaf);
            fresh = 1;
            Step(0);
        }

        /// <summary>This leaf lies on top now. `came`: the talents of this level (1: the third, 2: the seventh) have just become his, and turn over.</summary>
        public void Open(RoadLeaf leaf, int came = 0)
        {
            (Leaf, fresh) = (leaf, 0);
            Tabs();
            page.Clear();
            Array.Clear(pops, 0, pops.Length);
            Array.Clear(lying, 0, lying.Length);
            arms.Clear();
            choice[0] = choice[1] = round = strikes = -1;
            (title, way, special, lines, hits, second, shaken) = (null, null, null, null, null, null, null);
            Single = leaf == RoadLeaf.Skill ? new Vector2(X + In + BlocksW * .5f, Y + TabH + BlockY + BlockH * .5f) : new Vector2(X + TabX + TabW * .5f, Y + TabH * .5f);
            if (leaf == RoadLeaf.Skill) Skills();
            else if (leaf == RoadLeaf.Weapons) for (int i = 0; i <= RoadFinds.Most(RoadKits.Of(kind)); i++) arms.Add(new Arm(this, page, i, ArmY + i * (ArmH + ArmGap)));
            else Talents();
            if (came > 0) choice[came - 1] = 0;
            Say(arm, steps, pick, fork);
        }

        /// <summary>He has another weapon, level or talent: everything as it is now. What has just become his turns over.</summary>
        public void Say(int arm, int steps, int pick, int fork)
        {
            bool other = arm != this.arm;
            (this.arm, this.steps, this.pick, this.fork) = (arm, steps, pick, fork);
            tags[(int)RoadLeaf.Talents].Word = gains.Waits(kind) ? "Choose" : null;
            double might = RoadKits.Of(kind).Might * RoadGains.Power(steps);
            foreach (var a in arms) a.Say();
            int now = steps > 0 ? 1 : 0;
            bool came = round == 0 && now == 1;
            if (Leaf == RoadLeaf.Skill)
            {
                skill.text = RoadTold.Skill(kind, arm);
                does.text = RoadTold.SkillDoes(kind, arm, pick);
                Way();
                for (int i = 0; i < 3; i++)
                {
                    numbers[i].text = RoadTold.Number(kind, arm, i + 1, might, pick);
                    RoadKit.Turn(signs[i], RoadTold.Sign(kind, arm));
                }
                if (now != round) Special(might, now == 1, came);
                else if (hits != null) hits.text = RoadTold.SpecialDoes(kind, might);
            }
            if (Leaf == RoadLeaf.Talents)
            {
                if (now != round) Second(now == 1);
                for (int i = 0; i < 2; i++)
                {
                    int has = !(i == 0 ? gains.Picking(kind) : gains.Forking(kind)) ? 0 : 1 + (i == 0 ? pick : fork);
                    if (has == choice[i] && !other) continue;
                    bool turns = choice[i] == 0 && has > 0;
                    choice[i] = has;
                    Pair(i, has, turns);
                }
                lines.MarkDirtyRepaint();
            }
            round = now;
        }

        // --- The tabs ---

        void Tabs()
        {
            tabs.Clear();
            for (int i = 0; i < Leaves.Length; i++)
            {
                int n = i;
                bool on = n == (int)Leaf;
                float x = TabX + i * (TabW + TabGap), lit = 0;
                VisualElement plate = null;
                plate = RoadCut.Part(tabs, x, 0, TabW, TabH + 5, ctx => PaintTab(ctx, on, lit));
                Color ink = on ? RoadKit.Text : RoadKit.Dim;
                var row = RoadKit.Row(plate, 0, on ? 2 : 4, TabW, TabH - 2);
                row.Add(RoadKit.MarkIn(Signs[i], 20, ink));
                row.Add(RoadKit.In(Leaves[i], 18, ink, true, 7));
                RoadCut.Feels(tabs, x - TabGap * .5f, 0, TabW + TabGap, TabH, "road-leaf-" + Leaves[i].ToLowerInvariant(), o =>
                {
                    lit = o && !on ? 1 : 0;
                    plate.MarkDirtyRepaint();
                    if (lit > 0) Sfx.Once("tap", 1.2f, .05f);
                }, () => { if (!on) open((RoadLeaf)n); });
                tags[i] = new RoadKit.Tag(tabs, x + TabW * .5f, -14);
            }
        }

        /// <summary>A tab: the open one goes over into the board under it, the others lie behind.</summary>
        static void PaintTab(MeshGenerationContext ctx, bool on, float lit)
        {
            void Plate(float i, float top, float foot, float c, Color ink) => RoadKit.Fill(ctx, ink, i + c, top, TabW - i - c, top, TabW - i, top + c, TabW - i, foot, i, foot, i, top + c);
            float up = on ? 0 : 4;
            Plate(0, up, on ? TabH + 2 : TabH, 6, RoadKit.Ink);
            Plate(on ? 2 : 1.6f, up + (on ? 2 : 1.6f), on ? TabH + 3.5f : TabH, 5.2f, on ? RoadKit.Bronze : Color.Lerp(RoadKit.Hair, RoadKit.Lit, .75f * lit));
            Plate(on ? 3.5f : 3, up + (on ? 3.5f : 3), on ? TabH + 5 : TabH, 4.6f, on ? RoadKit.Panel : Color.Lerp(RoadKit.Low, RoadKit.Head, lit));
        }

        // --- His skill ---

        void Skills()
        {
            // In a row: which way it strikes stands right behind its name, however long that is.
            title = RoadKit.Row(page, In, 16 - .066f * 26, Wide, 34, Justify.FlexStart);
            title.style.alignItems = Align.FlexStart;
            title.Add(skill = RoadKit.NameIn("", 26, RoadKit.Text));
            does = RoadKit.Say(page, In, 51, "", 17, RoadKit.Text);
            RoadCut.Fit(does, Wide, 17);
            for (int n = 1; n <= 3; n++) Joined(n, BlockY + (n - 1) * (BlockH + BlockGap));
            RoadKit.Line(page, In, SpecialY - 16, Wide);
            special = RoadCut.Part(page, In, SpecialY, Wide, 72);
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

        /// <summary>So many of his blocks joined, as they lie in the fight, and what they do.</summary>
        void Joined(int n, float y)
        {
            const float k = .92f;
            var slot = RoadKit.Tap(page, In, y, Wide, BlockH, RoadKit.Slot.Deep, "road-block-" + n, () => press(n), on => points(on ? n : 0));
            float w = PieceW * n * k;
            var lies = lying[n - 1] = RoadCut.Part(slot, (BlocksW - w) * .5f, (BlockH - PieceH * k) * .5f, w, PieceH * k);
            lies.usageHints = UsageHints.DynamicTransform;
            var drawn = RoadCut.Part(lies, 0, 0, PieceW * n, PieceH);
            drawn.style.transformOrigin = new TransformOrigin(0, 0);
            drawn.style.scale = new Scale(Vector3.one * k);
            Blocks(drawn, n, kind);
            RoadKit.Say(slot, BlocksW + 8, BlockH * .5f - 11, n == 1 ? "1 block" : n + " joined", 18, RoadKit.Dim);
            var row = RoadKit.Row(slot, 0, 0, Wide - 16, BlockH, Justify.FlexEnd);
            row.Add(signs[n - 1] = RoadKit.SignIn("sword", 21));
            row.Add(numbers[n - 1] = RoadKit.In("", 25, RoadKit.Text, true, 8));
        }

        internal const float PieceW = 46, PieceH = 58;
        /// <summary>One block of this hero's, so many times as big as it lies in the fight.</summary>
        internal static void One(VisualElement on, float x, float y, float k, int kind)
        {
            var one = RoadCut.Part(on, x, y, PieceW, PieceH);
            one.style.transformOrigin = new TransformOrigin(0, 0);
            one.style.scale = new Scale(Vector3.one * k);
            Blocks(one, 1, kind);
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
            /// <summary>There they lie, on the screen.</summary>
            public static readonly Vector2 Lay = new Vector2(MidX, MidY);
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

        void Special(double might, bool has, bool came)
        {
            special.Clear();
            hits = null;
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
                dark = RoadCut.Part(turns, 0, 0, Disc, Disc, ctx => Dark(ctx, Disc));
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
            One(special, Beside, 50.5f, .31f, kind);
            RoadKit.Say(special, Beside + 19, 50, $"comes after {RoadKits.Of(kind).Calls} of his blocks", 16, RoadKit.Dim);
            if (came) RoadShape.Turn(turns, dark, bright, .1f, "equip");
        }

        /// <summary>A round block that is not his yet.</summary>
        static void Dark(MeshGenerationContext ctx, float s)
        {
            var mid = new Vector2(s * .5f, s * .5f);
            RoadCut.Fill(ctx, RoadCut.Circle(mid, s * .5f - 1), Design.Hex(0x453d55));
            RoadCut.Fill(ctx, RoadCut.Circle(mid, s * .5f - 3), RoadKit.ShutDark);
        }

        // --- His weapons ---

        /// <summary>One of them, on a row of its own: what it is, what it makes of his blocks, and that he holds it or how to get it into his hand.</summary>
        sealed class Arm
        {
            const float At = 98, GoW = 84, ShopW = 112, GoH = 34, NameY = 13, DoesY = 49;
            readonly RoadSkillSheet of;
            readonly int arm;
            readonly RoadKit.Hole tile;
            readonly VisualElement picture, dark, state;
            readonly Label name, does;
            int said = -1;

            public Arm(RoadSkillSheet of, VisualElement on, int arm, float y)
            {
                (this.of, this.arm) = (of, arm);
                tile = RoadKit.Tap(on, In, y, Wide, ArmH, RoadKit.Slot.Up, "road-weapon-" + arm, Press, o => of.over(o && !Shut ? arm + 1 : 0, 0));
                tile.usageHints = UsageHints.DynamicTransform;
                picture = RoadKit.Weapon(tile, of.kind, arm, 10, 10, ArmH - 20);
                dark = RoadKit.Weapon(tile, of.kind, arm, 10, 10, ArmH - 20, true);
                name = RoadKit.Say(tile, At, NameY, RoadTold.Weapon(of.kind, arm), 20, RoadKit.Text, true);
                does = RoadKit.Lines(tile, At, DoesY, Wide - At - 10, RoadTownThing.Does(of.kind, arm), 16, RoadKit.Dim);
                state = RoadCut.Part(tile, 0, 0, Wide, ArmH);
            }

            bool His => of.His && of.gains.HasArm(of.kind, arm);
            /// <summary>It is not his, and nobody sells it yet: there is no shop, or the one before it comes first.</summary>
            bool Shut => !His && !(of.His && of.gains.Shops && of.gains.Ware(of.kind) == arm);

            void Press() { if (Shut) of.No(tile); else of.weapon(arm); }

            public void Say()
            {
                bool held = His && of.gains.Holds[of.kind] == arm;
                tile.Look = held ? RoadKit.Slot.On : Shut ? RoadKit.Slot.Deep : RoadKit.Slot.Up;
                // (One that nobody sells is found in a fight: RoadFinds.cs.)
                int now = held ? 0 : His ? 1 : !Shut ? 2 : !of.His ? 3 : RoadFinds.Of(of.kind, arm) != null ? 6 : arm > of.gains.Arms[of.kind] + 1 ? 4 : 5;
                if (now == said) return;
                said = now;
                dark.style.display = Shut ? DisplayStyle.Flex : DisplayStyle.None;
                picture.style.display = Shut ? DisplayStyle.None : DisplayStyle.Flex;
                name.style.color = Shut ? RoadKit.Dim : RoadKit.Text;
                state.Clear();
                // (Of one that is not his it is said under the rest when it comes: beside a long name there is no room for that.)
                name.style.top = NameY - (Shut ? 4 : 0);
                does.style.top = DoesY - (Shut ? 13 : 0);
                float right = Wide - 9, room = 0;
                if (Shut)
                {
                    var row = RoadKit.Row(state, At, ArmH - 31, Wide - At - 10, 20, Justify.FlexStart);
                    row.Add(RoadKit.MarkIn("lock", 17, RoadKit.Dim));
                    row.Add(RoadKit.In(now == 3 ? "When he joins" : now == 6 ? "Found in fights" : now == 4 ? "Later" : $"After {RoadGains.ShopFrom} fights", 16, RoadKit.Text, false, 6));
                }
                else if (now > 0)
                {
                    float w = now == 1 ? GoW : ShopW;
                    RoadKit.Button(state, right - w, 8, w, GoH, RoadKit.Push.Plain, now == 1 ? "Use" : "To the shop", 18, null, Press);
                    room = w;
                }
                else
                {
                    var row = RoadKit.Row(state, 0, 8, right - 3, GoH, Justify.FlexEnd);
                    row.Add(RoadKit.SignIn("check", 17));
                    row.Add(RoadKit.In("In use", 17, RoadKit.Green, true, 6));
                    room = 72;
                }
                RoadCut.Fit(name, Wide - At - 16 - room, 20);
            }
        }

        // --- His talents ---

        /// <summary>Where the two cards of his third level (0) or of his seventh (1) lie.</summary>
        static float PairY(int row) => NodeY + 2 * NodeH + NodeGap + CardGap + row * (CardH + CardGap);

        /// <summary>The tree of his levels: what he begins with, and what each of them brings. The lines go from one to the next, lit as far as he has come and where he has chosen.</summary>
        void Talents()
        {
            lines = RoadCut.Part(page, 0, 0, W, H - TabH, PaintLines);
            var first = Node(NodeY, "road-node-1", 1, () => RoadTold.Skill(kind, arm), true, () => press(1), on => points(on ? 1 : 0));
            One(first, 14, 4, .58f, kind);
            second = RoadCut.Part(page, 0, 0, W, 2 * NodeH + NodeY + NodeGap);
            for (int i = 0; i < 2; i++)
            {
                cards[i] = RoadCut.Part(page, 0, PairY(i) - CardGap, W, CardH + CardGap);
            }
        }

        /// <summary>What his first two levels have brought: always his, nothing to choose.</summary>
        RoadKit.Hole Node(float y, string id, int level, Func<string> name, bool his, Action down, Action<bool> over, VisualElement on = null)
        {
            var node = RoadKit.Tap(on ?? page, In, y, Wide, NodeH, his ? RoadKit.Slot.Up : RoadKit.Slot.Deep, id, down, over);
            RoadKit.Say(node, 52, 10, name(), 19, his ? RoadKit.Text : RoadKit.Dim, true);
            RoadKit.Right(node, 0, 12, Wide - 14, "Level " + level, 16, RoadKit.Dim);
            return node;
        }

        /// <summary>His special: the round block.</summary>
        void Second(bool has)
        {
            second.Clear();
            var node = Node(NodeY + NodeH + NodeGap, "road-node-2", 2, () => RoadTold.Special(kind), has, () => { if (has) press(Round); else No(second); }, on => { if (has) points(on ? Round : 0); }, second);
            if (has) new RoadRound(node, 11, 4, NodeH - 8, NodeH - 8, kind);
            else { RoadCut.Part(node, 11, 4, NodeH - 8, NodeH - 8, ctx => Dark(ctx, NodeH - 8)); RoadKit.Icon(node, "lock", 20, 13, 16); }
        }

        /// <summary>The two talents of one of his levels side by side. `has`: 0 not his yet, 1 his to choose, 2 and 3 which one he has. `came`: they have just become his.</summary>
        void Pair(int row, int has, bool came)
        {
            var on = cards[row];
            on.Clear();
            int level = (row == 0 ? RoadGains.PickAt : RoadGains.ForkAt) + 1;
            // Its level stands on the line between them.
            string says = has == 1 ? $"Level {level}: choose one" : "Level " + level;
            float wide = has == 1 ? 172 : 84;
            RoadCut.Part(on, (W - wide) * .5f, 6, wide, 22, ctx => RoadKit.Flat(ctx, 0, 0, wide, 22, RoadKit.Panel));
            RoadKit.Mid(on, 0, 6, W, says, 17, has == 1 ? RoadKit.Green : has == 0 ? RoadKit.Dim : RoadKit.Text, has == 1);
            for (int i = 0; i < 2; i++)
            {
                var hold = RoadCut.Part(on, In + i * (CardW + 8), CardGap, CardW, CardH);
                hold.usageHints = UsageHints.DynamicTransform;
                int n = 2 * row + i + 1;
                var bright = Card(hold, n, has == 0 ? 0 : has == i + 2 ? 2 : has == 1 ? 1 : 3);
                if (came) RoadShape.Turn(hold, Card(hold, n, 0), bright, .1f + .12f * i, i == 0 ? "equip" : null);
            }
        }

        /// <summary>One talent, 1 to 4. `state`: 0 locked, 1 to be chosen, 2 he has it, 3 he has the other one.</summary>
        VisualElement Card(VisualElement on, int n, int state)
        {
            bool open = state > 0;
            RoadKit.Hole t = null;
            void Press() { if (open) talent(n); else No(t); }
            t = RoadKit.Tap(on, 0, 0, CardW, CardH, state == 2 ? RoadKit.Slot.On : open ? RoadKit.Slot.Up : RoadKit.Slot.Deep, "road-card-" + n, Press, o => { if (open) over(0, o ? n : 0); });
            if (open) RoadKit.Icon(t, RoadTold.CardSign(kind, n), 11, 10, 34); else RoadKit.Icon(t, "lock", 16, 15, 22);
            RoadCut.Fit(RoadKit.Say(t, 52, 16, RoadTold.Card(kind, n), 18, open ? RoadKit.Text : RoadKit.Dim, true), CardW - 60, 18);
            RoadKit.Lines(t, 12, 51, CardW - 20, RoadTold.CardDoes(kind, arm, n).Replace('\n', ' '), 16, RoadKit.Dim);
            const float High = 32;
            if (state == 1 || state == 3) RoadKit.Button(t, 9, CardH - High - 9, CardW - 18, High, state == 1 ? RoadKit.Push.Pay : RoadKit.Push.Plain, state == 1 ? "Choose" : "Use this one", 18, null, Press);
            if (state != 2) return t;
            var row = RoadKit.Row(t, 9, CardH - High - 9, CardW - 18, High);
            row.Add(RoadKit.SignIn("check", 18));
            row.Add(RoadKit.In("In use", 18, RoadKit.Green, true, 7));
            return t;
        }

        void PaintLines(MeshGenerationContext ctx)
        {
            Color dim = Design.Hex(0x453d55), lit = RoadKit.Bronze;
            float mid = W * .5f, left = In + CardW * .5f, right = W - left;
            void Way(bool on, params Vector2[] way) => RoadCut.Line(ctx, on ? lit : dim, on ? 3 : 2.2f, way);
            float one = NodeY + NodeH, two = one + NodeGap + NodeH;
            Way(steps > 0, new Vector2(mid, one), new Vector2(mid, one + NodeGap));
            for (int lay = 0; lay < 2; lay++)
            {
                // First those he has not taken, then the way he went over them.
                bool on = lay == 1;
                for (int row = 0; row < 2; row++)
                {
                    float foot = PairY(row), bar = foot - CardGap + 17, top = row == 0 ? two : foot - CardGap;
                    int from = row == 0 ? 0 : choice[0] - 1, to = choice[row] - 1;
                    for (int i = 1; i <= 2; i++)
                    {
                        float x = i == 1 ? left : right, start = row == 0 ? mid : from == 2 ? right : left;
                        if (!on) { if (row == 1) Way(false, new Vector2(x, top), new Vector2(x, foot)); Way(false, new Vector2(row == 0 ? mid : x, row == 0 ? top : bar), new Vector2(row == 0 ? mid : x, bar), new Vector2(mid, bar), new Vector2(x, bar), new Vector2(x, foot)); }
                        else if (i == to && (row == 0 || from > 0)) Way(true, new Vector2(start, top), new Vector2(start, bar), new Vector2(x, bar), new Vector2(x, foot));
                    }
                }
            }
        }

        // --- What cannot be had yet ---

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
            if (fresh < 1) { fresh = Mathf.MoveTowards(fresh, 1, dt * 8); page.style.opacity = .2f + .8f * fresh; }
            for (int i = 0; i < Round; i++)
            {
                if (pops[i] <= 0) continue;
                pops[i] = Mathf.Max(0, pops[i] - dt * 4);
                if (lying[i] != null) lying[i].style.scale = new Scale(Vector3.one * (1 + (i == 2 ? .05f : .14f) * Mathf.Sin(Mathf.PI * pops[i])));
            }
            if (shake <= 0) return;
            shake = Mathf.Max(0, shake - dt * 3.2f);
            if (shaken != null) shaken.style.translate = new Translate(7 * shake * Mathf.Sin(shake * 22), 0);
        }
    }
}
