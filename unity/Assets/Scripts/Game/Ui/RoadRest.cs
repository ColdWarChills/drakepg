using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands round the three between two fights (2026-12-23, his "connect the progression and UI revamp"): at each one's feet a
    /// card with what is his, its slot fills with the paper a fight brought, and once it is full a press gives it to him; the
    /// signpost sends them off into the next fight; when the game has just begun its name hangs over them. Gold always means: press
    /// this next. As long as a card can be paid the sign stands back in plain wood, then it grows and turns gold. All of it folds
    /// away when they go.
    /// </summary>
    internal sealed class RoadRest : VisualElement
    {
        const float W = 280, H = 168, Top0 = 535, Words = 114.7f, End = 264, HoleX = 57.3f, HoleY = 63.3f, HoleR = 43.3f, SlotX = 12, SlotY = 120, SlotW = 256, SlotH = 38;
        /// <summary>The middle of a card, under its hero (by his place in the team).</summary>
        static readonly float[] Middles = { 834, 537, 240 };
        /// <summary>What each mask's round block does, by its number.</summary>
        static readonly string[][] Does =
        {
            new[] { "One huge arrow into", "the biggest monster" }, new[] { "A sun that burns", "all monsters in sight" }, null, null, null, null,
            new[] { "A wall: nobody", "is hurt for 3 seconds" }, null, null, null
        };
        static readonly Color Won = Design.Hex(0xa9f08c), NewInk = Design.Hex(0xa06a10);
        static readonly Vector2[] Shape = Peaked();

        sealed class Card
        {
            public RoadHero Hero;
            public RoadKit Kit;
            public VisualElement Hit, Seen, Slot, Light;
            public RoadRound Disc;
            public PaperScrap Sign;
            public Label Level, New, Make, Cost;
            public Label[] Does, Rows;
            public VisualElement[] Ways;
            /// <summary>The paper is on its way: until it lands the card says what it said, and takes no second press.</summary>
            public bool Over, Owed, Rang;
            /// <summary>`Yours`: seconds left in which it says that the new block is his. `Turn`: 1 as it turns to its numbers, to 0.</summary>
            public float Lit, Shake, Drop = 1, Glad, Yours, Turn;
            public int Seat => Hero.Of.Seat;
        }

        /// <summary>Words over a hero who has just become stronger.</summary>
        sealed class Gain { public VisualElement Box; public RoadHero Of; public float Age; }

        readonly RoadGains gains;
        readonly RoadStage stage;
        readonly RoadPaper paper;
        readonly Action<int> given;
        readonly List<Card> cards = new List<Card>();
        readonly List<Gain> glad = new List<Gain>();
        VisualElement sign, signSeen, title;
        Label go;
        /// <summary>What the last fight brought is still flowing into the slots: how much, and how far that is (0 to 1).</summary>
        readonly int brought;
        float flow = 1;
        float time, shown, signLit, signTo, big = -1;
        bool folding, gold;

        /// <summary>One of them can still be made stronger with what he has.</summary>
        public bool CanGive { get; private set; }
        /// <summary>Whose card the pointer is on (his number in the team), -1: nobody's.</summary>
        public int HoveredSeat { get { foreach (var c in cards) if (c.Over && !folding) return c.Seat; return -1; } }
        /// <summary>The first moment takes no press: he may still be clicking from the fight.</summary>
        public bool Ready => time > .45f && !folding;
        /// <summary>All of it is folded away.</summary>
        public bool Gone => folding && shown <= 0 && glad.Count == 0;

        /// <summary>`named`: the game's name hangs over them. `carded`: there is something to give or to see on the cards. `brought`: so much
        /// of the paper came with the last fight. `given`: called with a mask's number once it is stronger. `go`: they set off.</summary>
        public RoadRest(VisualElement parent, IEnumerable<RoadHero> team, RoadGains gains, RoadStage stage, RoadPaper paper, bool named, bool carded, int brought, Action<int> given, Action go)
        {
            this.brought = brought;
            if (brought > 0) { flow = 0; paper.Say(gains.Paper - brought); }
            this.gains = gains;
            this.stage = stage;
            this.paper = paper;
            this.given = given;
            name = "road-rest";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            parent.Add(this);
            if (named) MakeName();
            if (carded) foreach (var h in team) cards.Add(Make(h));
            MakeSign(go);
            Refresh();
            Step(0);
        }

        // --- The cards ---

        /// <summary>A card with its corners cut and a small peak that points at its hero.</summary>
        static Vector2[] Peaked()
        {
            var pts = new List<Vector2> { new Vector2(0, 9.3f) };
            void Bow(Vector2 a, Vector2 b, Vector2 c)
            {
                for (int i = 0; i < 12; i++) { float u = i / 12f; pts.Add(Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(b, c, u), u)); }
            }
            Bow(new Vector2(6.7f, 2.7f), new Vector2(86.7f, 6.7f), new Vector2(W * .5f, -7.3f));
            Bow(new Vector2(W * .5f, -7.3f), new Vector2(193.3f, 6.7f), new Vector2(W - 6.7f, 2.7f));
            pts.AddRange(new[] { new Vector2(W - 6.7f, 2.7f), new Vector2(W, 9.3f), new Vector2(W, H - 6.7f), new Vector2(W - 6.7f, H), new Vector2(6.7f, H), new Vector2(0, H - 6.7f) });
            return pts.ToArray();
        }

        static VisualElement Layer(VisualElement parent, float w, float h, Action<MeshGenerationContext> draw)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, 0, 0);
            Ui.Size(e, w, h);
            e.generateVisualContent += draw;
            parent.Add(e);
            return e;
        }

        Card Make(RoadHero hero)
        {
            var c = new Card { Hero = hero, Kit = hero.Of.Kit };
            int kind = c.Kit.Kind;
            // What feels the pointer stays where the card rests; what is seen moves in it.
            c.Hit = Ui.Rect(this, Middles[hero.Of.Seat] - W * .5f, Top0, W, H, Color.clear);
            c.Hit.name = "road-gift-" + kind;
            c.Hit.pickingMode = PickingMode.Position;
            c.Seen = Layer(c.Hit, W, H, ctx =>
            {
                RoadCut.Sheet(ctx, Shape);
                RoadCut.Hole(ctx, new Vector2(HoleX, HoleY), HoleR, MaskClimbScreen.Light(kind));
            });
            c.Seen.usageHints = UsageHints.DynamicTransform;
            Layer(c.Seen, W, H, ctx => RoadCut.HoleShade(ctx, new Vector2(HoleX, HoleY), HoleR));
            c.Light = Layer(c.Seen, W, H, ctx => ClimbRack.Glow(ctx, new Vector2(HoleX, HoleY), 92, 92, Color.Lerp(MaskClimbScreen.Light(kind), Color.white, .35f)));
            c.Light.style.opacity = 0;
            c.Disc = new RoadRound(c.Seen, HoleX - 43.5f, HoleY - 43.5f, 87, 87, kind, true);
            c.Disc.usageHints = UsageHints.DynamicTransform;
            RoadCut.Word(c.Seen, Words, 29, ClimbBook.MaskNames[kind], 27.3f, RoadCut.Of(kind), 0, true);
            c.Level = RoadCut.Word(c.Seen, End, 32.4f, "", 18, RoadCut.Ink, 1, false, true);
            c.New = RoadCut.Word(c.Seen, Words, 57.5f, "", 16.7f, NewInk, 0, false, true);
            c.Does = new[] { RoadCut.Word(c.Seen, Words, 77, Does[kind]?[0] ?? "", 17.3f, RoadCut.Ink), RoadCut.Word(c.Seen, Words, 96.5f, Does[kind]?[1] ?? "", 17.3f, RoadCut.Ink) };
            c.Rows = new Label[6];
            c.Ways = new VisualElement[2];
            for (int i = 0; i < 2; i++)
            {
                float y = 65.5f + 24 * i;
                c.Rows[3 * i] = RoadCut.Word(c.Seen, Words, y, i == 0 ? "Damage" : "Health", 17.3f, RoadCut.Quiet);
                c.Rows[3 * i + 1] = RoadCut.Word(c.Seen, 212, y, "", 17.6f, RoadCut.Ink, 1, false, true);
                c.Rows[3 * i + 2] = RoadCut.Word(c.Seen, End, y, "", 17.6f, RoadCut.Green, 1, false, true);
                c.Ways[i] = Layer(c.Seen, W, H, ctx => RoadCut.Fill(ctx, new[] { new Vector2(216.5f, y - 4), new Vector2(223.5f, y + .5f), new Vector2(216.5f, y + 5) }, RoadCut.Green));
            }
            c.Slot = Layer(c.Seen, W, H, ctx =>
            {
                if (c.Owed || Can(kind)) RoadCut.GoldPiece(ctx, SlotX, SlotY, SlotW, SlotH, 4.7f, c.Owed ? 1 : c.Lit);
                else RoadCut.Slot(ctx, SlotX, SlotY, SlotW, SlotH, 4.7f, Have / (float)gains.Price(kind));
            });
            c.Make = RoadCut.Word(c.Seen, SlotX + 13.3f, 0, "", 20, RoadCut.Brown, 0, true);
            c.Cost = RoadCut.Word(c.Seen, SlotX + SlotW - 13.3f, 0, "", 20, RoadCut.Brown, 1, true);
            c.Sign = new PaperScrap(c.Seen, 0, 0, 23);
            // The sign stands before its words, however wide they are.
            c.Cost.RegisterCallback<GeometryChangedEvent>(e => c.Sign.style.left = SlotX + SlotW - 13.3f - e.newRect.width - 4 - 23);
            c.Hit.RegisterCallback<PointerEnterEvent>(_ => { c.Over = true; Refresh(); if (!folding && Can(kind)) Sfx.Once("tap", 1.2f, .05f); });
            c.Hit.RegisterCallback<PointerLeaveEvent>(_ => { c.Over = false; Refresh(); });
            c.Hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Give(kind);
            });
            return c;
        }

        static string Whole(double v) => Math.Round(v).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The paper as the slots show it: while that of the last fight flows in, not all of it yet.</summary>
        int Have => gains.Paper - Mathf.RoundToInt(brought * (1 - Smooth(0, 1, flow)));
        /// <summary>His slot is full.</summary>
        bool Can(int kind) => Have >= gains.Price(kind);

        /// <summary>The words and the slots as they are now, and the colour of the sign.</summary>
        void Refresh()
        {
            CanGive = false;
            bool owed = false;
            foreach (var c in cards)
            {
                int kind = c.Kit.Kind, s = gains.StepsOf(kind);
                CanGive |= gains.CanGive(kind);
                owed |= c.Owed;
                if (c.Owed) { c.Slot.MarkDirtyRepaint(); continue; }
                bool can = Can(kind), ahead = can || c.Over, fresh = (s == 0 || c.Yours > 0) && Does[kind] != null;
                // Nobody asks for a level before there is one.
                c.Level.text = s > 0 ? $"Level {s + 1}" : "";
                c.New.text = s == 0 ? "New block" : "Yours now";
                c.New.style.color = s == 0 ? NewInk : RoadCut.Green;
                c.New.style.display = c.Does[0].style.display = c.Does[1].style.display = fresh ? DisplayStyle.Flex : DisplayStyle.None;
                for (int i = 0; i < 2; i++)
                {
                    double of = i == 0 ? c.Kit.Might : c.Kit.Hp;
                    string now = Whole(of * RoadGains.Power(s)), next = Whole(of * RoadGains.Power(s + 1));
                    c.Rows[3 * i + 1].text = now;
                    // What the next level brings: when he can have it, and when he points at the card.
                    c.Rows[3 * i + 2].text = ahead ? next : now;
                    c.Rows[3 * i + 2].style.color = ahead ? RoadCut.Green : RoadCut.Ink;
                    c.Rows[3 * i].style.display = c.Rows[3 * i + 2].style.display = fresh ? DisplayStyle.None : DisplayStyle.Flex;
                    c.Rows[3 * i + 1].style.display = c.Ways[i].style.display = fresh || !ahead ? DisplayStyle.None : DisplayStyle.Flex;
                }
                // Full, it is a gold piece to press; before that a measure of how much there is.
                c.Make.text = can ? $"Make level {s + 2}" : $"Level {s + 2}";
                c.Cost.text = can ? $"{gains.Price(kind)} paper" : $"{Have} / {gains.Price(kind)} paper";
                c.Make.style.fontSize = c.Cost.style.fontSize = can ? 20 : 18;
                c.Make.style.color = c.Cost.style.color = can ? RoadCut.Brown : RoadCut.Faint;
                float y = SlotY + (can ? 17.2f : 19.4f);
                c.Make.style.top = c.Cost.style.top = y;
                c.Sign.style.top = y - 11.5f;
                c.Disc.style.display = s > 0 && c.Drop > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                c.Slot.MarkDirtyRepaint();
            }
            // The sign's turn comes when nothing is left to give, and what was given has arrived.
            bool next_ = !CanGive && !owed;
            if (gold == next_ && time > 0) return;
            gold = next_;
            go.style.color = gold ? RoadCut.Brown : RoadCut.Cream;
            signSeen.MarkDirtyRepaint();
        }

        /// <summary>What the last fight brought runs into the slots and onto the count, once the cards have come up.</summary>
        void Flow(float dt)
        {
            if (flow >= 1 || time < .62f) return;
            bool all = true, was = true;
            foreach (var c in cards) was &= Can(c.Kit.Kind);
            flow = Mathf.Min(1, flow + dt / .75f);
            foreach (var c in cards)
            {
                bool can = Can(c.Kit.Kind);
                all &= can;
                if (!can || c.Rang) continue;
                c.Rang = true;
                c.Glad = Mathf.Max(c.Glad, .5f);
            }
            if (all && !was) Sfx.Play("glint", .9f);
            else Sfx.Once("coin", .9f + .25f * flow, .07f);
            paper.Say(Have);
            Refresh();
        }

        /// <summary>He does not wait for it: all of it is there.</summary>
        void Settle()
        {
            if (flow >= 1) return;
            flow = 1;
            paper.Say(gains.Paper);
            Refresh();
        }

        /// <summary>The mask on this card gets the paper.</summary>
        public bool Give(int kind)
        {
            var c = cards.Find(o => o.Kit.Kind == kind);
            if (c == null || c.Owed || !Ready) return false;
            Settle();
            int before = gains.StepsOf(kind), price = gains.Price(kind);
            if (!gains.Give(kind))
            {
                Sfx.Play("denied");
                c.Shake = .35f;
                return false;
            }
            bool first = before == 0;
            if (first) c.Drop = 0;
            c.Owed = c.Hero.Waits = true;
            Sfx.Play("click");
            given?.Invoke(kind);
            string More(double of, string what) => $"+{Math.Round(of * RoadGains.Power(before + 1)) - Math.Round(of * RoadGains.Power(before))} {what}";
            string hits = More(c.Kit.Might, "damage"), health = More(c.Kit.Hp, "health");
            paper.Pay(price, () => stage.Hud(c.Hero.At.x, c.Hero.At.y), () =>
            {
                c.Owed = c.Hero.Waits = false;
                c.Hero.Paid();
                Sfx.Play("levelup");
                if (first) { c.Drop = .001f; c.Yours = 3.2f; Sfx.Play("rare", .9f); }
                c.Glad = 1;
                if (parent == null) return;
                Say(c.Hero, hits, health);
                Refresh();
            });
            Refresh();
            return true;
        }

        void Say(RoadHero hero, params string[] lines)
        {
            // Two gifts in a row: the older words make room.
            foreach (var g in glad) if (g.Of == hero) g.Age = Mathf.Max(g.Age, 1.45f);
            var box = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            Ui.Place(box, 0, 0);
            for (int i = 0; i < lines.Length; i++)
            {
                var l = RoadCut.Lamp(box, 0, 25 * (i - lines.Length + .5f), lines[i], 24.5f, Won, .5f, true);
                l.style.unityTextOutlineWidth = .5f;
                l.style.unityTextOutlineColor = new Color(.04f, .10f, .05f, 1);
            }
            Add(box);
            glad.Add(new Gain { Box = box, Of = hero });
        }

        // --- The signpost ---

        static readonly Vector2[] Arrow = { new Vector2(0, 9.3f), new Vector2(9.3f, 0), new Vector2(157.3f, 0), new Vector2(226.7f, 53.3f), new Vector2(157.3f, 106.7f), new Vector2(9.3f, 106.7f), new Vector2(0, 97.3f), new Vector2(14.7f, 53.3f) },
            Post = { new Vector2(81.3f, 97), new Vector2(109.3f, 97), new Vector2(112, 330), new Vector2(78.7f, 330) },
            PostLit = { new Vector2(81.3f, 97), new Vector2(96, 97), new Vector2(96, 330), new Vector2(78.7f, 330) };

        void MakeSign(Action go)
        {
            sign = Ui.Rect(this, 1008, 417, 227, 320, Color.clear);
            sign.pickingMode = PickingMode.Ignore;
            var hit = Ui.Rect(sign, -6, -6, 239, 119, Color.clear);
            hit.name = "road-go";
            hit.pickingMode = PickingMode.Position;
            signSeen = Layer(sign, 227, 320, DrawSign);
            signSeen.usageHints = UsageHints.DynamicTransform;
            signSeen.style.transformOrigin = new TransformOrigin(95, 300);
            this.go = RoadCut.Word(signSeen, 106.7f, 51, "Go", 77.3f, RoadCut.Brown, .5f, true);
            hit.RegisterCallback<PointerEnterEvent>(_ => { signTo = 1; if (!folding) Sfx.Once("tap", 1.05f, .05f); });
            hit.RegisterCallback<PointerLeaveEvent>(_ => signTo = 0);
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                go();
            });
        }

        void DrawSign(MeshGenerationContext ctx)
        {
            Color rim = Design.Hex(0xfff2d9), wood = Design.Hex(0x6d3f2c), woodLit = Design.Hex(0x84523a), side = Design.Hex(0x8f7750);
            RoadCut.Soft(ctx, Post, 4, 6, 9, new Color(0, 0, 0, .5f));
            RoadCut.Rim(ctx, Post, rim, 8);
            RoadCut.Fill(ctx, Post, wood);
            RoadCut.Fill(ctx, PostLit, woodLit);
            // The arrow's own shade on its post.
            ClimbSkin.Quad(ctx, new Rect(77.5f, 106, 36, 20), new Color(0, 0, 0, .5f), new Color(0, 0, 0, .5f), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0));
            var under = RoadCut.Moved(Arrow, -1.5f, 5);
            RoadCut.Soft(ctx, Arrow, 2, 10, 16, new Color(0, 0, 0, .55f));
            if (gold) RoadCut.Soft(ctx, Arrow, 0, 1, 24, new Color(1, .69f, .16f, .75f));
            RoadCut.Rim(ctx, under, side, 9.3f);
            RoadCut.Fill(ctx, under, side);
            RoadCut.Rim(ctx, Arrow, rim, 9.3f);
            if (gold) RoadCut.Fill(ctx, Arrow, Design.Hex(0xffdc85), Design.Hex(0xe6ab3f));
            else RoadCut.Fill(ctx, Arrow, Design.Hex(0x8f5a3f), Design.Hex(0x6d3f2c));
        }

        // --- The name ---

        /// <summary>The game's name in letters of thick card, on threads.</summary>
        void MakeName()
        {
            const float X = 640, Y = 96, Size = 137;
            title = Layer(this, 1280, 200, ctx =>
            {
                ClimbRack.Glow(ctx, new Vector2(X, Y + 4), 640, 170, new Color(1, .86f, .63f, .12f));
                foreach (var (x, y) in new[] { (301f, 60f), (472f, 86f), (655f, 60f), (793f, 48f), (961f, 48f) })
                    RoadCut.Line(ctx, new Color(.96f, .92f, .83f, .6f), 1.3f, new Vector2(x, -220), new Vector2(x, y));
            });
            title.usageHints = UsageHints.DynamicTransform;
            Color side = Design.Hex(0x8a6f56), rim = Design.Hex(0xf6ead3);
            for (int i = 6; i >= 0; i--)
            {
                var l = RoadCut.Word(title, X, Y + i, MaskClimbTitle.GameName, Size, i == 0 ? Design.Hex(0xfaf0da) : side, .5f, true);
                l.style.letterSpacing = 5.3f;
                l.style.unityTextOutlineWidth = .6f;
                l.style.unityTextOutlineColor = i == 0 ? rim : side;
                if (i == 6) l.style.textShadow = new TextShadow { offset = new Vector2(0, 5), blurRadius = 8, color = new Color(0, 0, 0, .6f) };
            }
        }

        // --- Every frame ---

        /// <summary>They go: all of it folds away.</summary>
        public void Fold()
        {
            folding = true;
            // The count goes with them into the fight.
            Settle();
            foreach (var c in cards) c.Hit.pickingMode = PickingMode.Ignore;
        }

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        public void Step(float dt)
        {
            time += dt;
            shown = Mathf.MoveTowards(shown, folding ? 0 : 1, dt / (folding ? .5f : .6f));
            Flow(dt);
            // One after another, up from below; the sign last.
            float Up(int i) => Smooth(0, 1, (shown - .13f * i) / .6f);
            foreach (var c in cards)
            {
                bool can = Can(c.Kit.Kind);
                if (c.Yours > 0 && (c.Yours -= dt) <= 0) { c.Turn = 1; Refresh(); }
                if (c.Turn > 0)
                {
                    // It has been read: the words make room for the numbers.
                    c.Turn = Mathf.Max(0, c.Turn - dt / .3f);
                    foreach (var r in c.Rows) r.style.opacity = 1 - c.Turn;
                    foreach (var r in c.Ways) r.style.opacity = 1 - c.Turn;
                }
                float lit = Mathf.MoveTowards(c.Lit, c.Over && can && !folding ? 1 : 0, dt * 9);
                if (lit != c.Lit) { c.Lit = lit; c.Slot.MarkDirtyRepaint(); }
                c.Shake = Mathf.Max(0, c.Shake - dt);
                c.Glad = Mathf.Max(0, c.Glad - dt * 1.5f);
                float shake = c.Shake > 0 ? Mathf.Sin(time * 60) * 13 * c.Shake : 0, swell = Mathf.Sin(c.Glad * Mathf.PI);
                c.Seen.style.translate = new Translate(shake, 210 * (1 - Up(2 - c.Seat)) - 3 * lit);
                c.Seen.style.scale = new Scale(Vector3.one * (1 + .025f * swell));
                c.Level.style.color = Color.Lerp(RoadCut.Ink, RoadCut.Green, Mathf.Clamp01(c.Glad * 2));
                c.Light.style.opacity = c.Drop < 1 || c.Glad > 0 ? Mathf.Clamp01(c.Glad * 1.6f) * .9f : 0;
                if (c.Drop > 0 && c.Drop < 1)
                {
                    // It falls out of the picture into its hole, and settles.
                    c.Drop = Mathf.Min(1, c.Drop + dt / .42f);
                    float d = c.Drop, fall = Mathf.Clamp01(d / .55f), after = Mathf.Clamp01((d - .55f) / .45f);
                    c.Disc.style.scale = new Scale(Vector3.one * (1 + .55f * (1 - fall * fall) + .09f * Mathf.Sin(after * Mathf.PI)));
                    c.Disc.style.opacity = Mathf.Clamp01(d / .25f);
                }
            }
            float s = Up(3), to = gold ? 1 : 0;
            signLit = Mathf.MoveTowards(signLit, signTo * (folding ? 0 : 1), dt * 9);
            // It grows with a small swing as its turn comes.
            big = big < 0 ? to : Mathf.MoveTowards(big, to, dt / .45f);
            float grown = Smooth(0, 1, big), swing_ = big > 0 && big < 1 ? Mathf.Sin(big * Mathf.PI) : 0;
            signSeen.style.scale = new Scale(Vector3.one * (Mathf.Lerp(.78f, 1, grown) + .05f * swing_));
            signSeen.style.translate = new Translate(0, 330 * (1 - s) - 3 * signLit);
            signSeen.style.rotate = new Rotate(new Angle(7 * (1 - s) - 1.6f * Smooth(0, 1, signLit) - 3 * swing_));
            if (title != null)
            {
                // Let down on its threads; it swings out.
                float hang = Mathf.Max(0, time - .15f), swing = Mathf.Exp(-hang * 2.6f) * Mathf.Cos(hang * 7);
                title.style.translate = new Translate(0, folding ? -215 * (1 - Up(0)) : -26 * swing);
            }
            for (int i = glad.Count - 1; i >= 0; i--)
            {
                var g = glad[i];
                g.Age += dt;
                if (g.Age > 1.8f) { g.Box.RemoveFromHierarchy(); glad.RemoveAt(i); continue; }
                float rise = 1 - Mathf.Exp(-g.Age * 5);
                var at = stage.Hud(g.Of.At.x, g.Of.At.y - g.Of.Side * .5f);
                g.Box.style.translate = new Translate(at.x, at.y - 2 - 10 * rise);
                g.Box.style.opacity = Mathf.Clamp01(g.Age / .1f) * Mathf.Clamp01((1.8f - g.Age) / .35f);
                g.Box.style.scale = new Scale(Vector3.one * (1 + .25f * Mathf.Exp(-g.Age * 9)));
            }
        }
    }
}
