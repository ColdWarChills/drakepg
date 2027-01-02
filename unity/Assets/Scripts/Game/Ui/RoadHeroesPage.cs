using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Team and heroes on one page (2027-01-02, the designer's "I wanna recruit a hero, once done, i see 4 heroes? need better way to represent team and heroes. Took me a while to find where what weapons
    /// are, talents"). Above, the three who fight, each on a board of slate, as they walk: the one in front on the right. Beside each of them stand his weapon and his two talents by name, and each of these
    /// rows leads to the leaf of his own page where it is changed (RoadHeroes). Below, on small cards of paper, those who are at home, sorted by what they are (2026-12-27, "melee, ranged, magic or whatever
    /// fits our heroes, like support"), and apart from them, dark, whoever has not been recruited yet.
    /// A change of the three is made here and nowhere else, and all of them stay in sight: "Swap" on one of the three, then one of those at home; or "Put in team" on one at home, then one of the three.
    /// What is asked stands on a bar over the row that answers it, whoever it is about has a gold line, nobody else can be pressed, and then the two cards fly past each other. Whoever has just been
    /// recruited comes to lie among those at home, and it is asked at once who makes room for him. It counts nothing and advises nothing: what is missing in a team is seen.
    /// </summary>
    internal sealed class RoadHeroesPage : IRoadPage
    {
        internal const float Left = 24, Right = 1256, TeamHead = 57, TeamY = 90, TeamH = 236, TeamGap = 16, HomeHead = 334, HomeY = 368, HomeH = 220, HomeGap = 12;
        const float HeadH = 28, BarH = 34, Most = 190, Pad = 9, FlyTime = .42f, SaidTime = 3.2f;
        static readonly Color Told = new Color(.07f, .058f, .09f, .93f);

        sealed class Card
        {
            public int Kind;
            public bool Goes, His;
            /// <summary>What feels the pointer and holds all of it; what moves; the light line, the gold line and what his block does, each seen only at times.</summary>
            public VisualElement Feels, Lifts, Lit, Gold, Told;
            /// <summary>In the place of his button while it is asked about him: where he goes.</summary>
            public VisualElement Way;
            public RoadKit.Knob Knob;
            public RoadKit.Tag Tag;
            public bool Over;
            public float Lift, Seen = 1, Said;
            /// <summary>Where he comes from, how far on his way he is (1: he lies there) and how high he flies.</summary>
            public Rect From, At;
            public float T = 1, High;
        }

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int, RoadLeaf> look;
        readonly Func<int, int, bool> swap;
        readonly Action recruit;
        readonly Action<bool> asks;
        readonly VisualElement page;
        readonly List<Card> cards = new List<Card>();
        VisualElement all, heads;
        /// <summary>Whom it is asked about (-1: nothing is asked): one of the three, and who fights instead of him, or one at home, and who makes room. `anew`: he has just been recruited.</summary>
        int asked = -1;
        bool anew;
        float shown;

        /// <summary>`ready`: a press counts now. `look`: to this one's own page, and there to this leaf. `swap`: the first one fights from now on, the second one goes home; false if that cannot be. `recruit`: to
        /// those the tree offers now. `asks`: something is asked here from now on, or no longer. `about`: it is asked at once about him, `anew`: for he has just been recruited.</summary>
        public RoadHeroesPage(VisualElement on, RoadGains gains, Func<bool> ready, Action<int, RoadLeaf> look, Func<int, int, bool> swap, Action recruit, Action<bool> asks, int about = -1, bool anew = false)
        {
            (this.gains, this.ready, this.look, this.swap, this.recruit, this.asks) = (gains, ready, look, swap, recruit, asks);
            page = RoadTitle.Ground(on, "bg_road_heroes");
            // A press beside everything takes back what was asked.
            page.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0 && asked >= 0 && ready()) Cancel(); });
            Build();
            if (about >= 0 && gains.Owns(about)) Ask(about, anew);
            if (anew) Comes(about);
            Step(0);
        }

        // --- Where they lie ---

        /// <summary>Those who are none of the three, by what they are (RoadKit.Sorts) and in the order in which they are met: who is at home (`his`), or who is not recruited yet.</summary>
        internal static List<int> Others(RoadGains gains, bool his)
        {
            var some = new List<int>();
            for (int sort = 0; sort < RoadKit.Sorts.Length; sort++)
                foreach (var k in RoadKits.All) if (RoadKit.Sort(k.Kind) == sort && !gains.Goes(k.Kind) && gains.Owns(k.Kind) == his) some.Add(k.Kind);
            return some;
        }

        /// <summary>All of them as they lie here: the three from left to right, those at home, those who are not recruited yet.</summary>
        internal static List<int> All(RoadGains gains)
        {
            var some = new List<int>();
            foreach (var k in gains.Three()) some.Insert(0, k.Kind);
            some.AddRange(Others(gains, true));
            some.AddRange(Others(gains, false));
            return some;
        }

        /// <summary>Who comes after this one; after the last one the first.</summary>
        internal static int After(RoadGains gains, int kind)
        {
            var some = All(gains);
            return some[(some.IndexOf(kind) + 1) % some.Count];
        }

        /// <summary>Where his card lies.</summary>
        internal static Rect At(RoadGains gains, int kind)
        {
            var some = All(gains);
            int i = some.IndexOf(kind), three = gains.Team.Length, n = some.Count - three;
            if (i < three)
            {
                float big = (Right - Left - TeamGap * (three - 1)) / three;
                return new Rect(Left + i * (big + TeamGap), TeamY, big, TeamH);
            }
            float w = Mathf.Min(Most, Mathf.Floor((Right - Left - HomeGap * (n - 1)) / n));
            return new Rect(Left + (i - three) * (w + HomeGap), HomeY, w, HomeH);
        }

        // --- What is seen ---

        /// <summary>Everything as it is now.</summary>
        void Build()
        {
            all?.RemoveFromHierarchy();
            all = RoadCut.Part(page, 0, 0, 1280, 720);
            cards.Clear();
            heads = null;
            Heads();
            foreach (int kind in All(gains)) cards.Add(gains.Goes(kind) ? Big(kind) : Small(kind));
        }

        Card Of(int kind) => cards.Find(c => c.Kind == kind);

        /// <summary>What the rows are called; or, while something is asked, the bar with the question over the row that answers it.</summary>
        void Heads()
        {
            heads?.RemoveFromHierarchy();
            heads = RoadCut.Part(all, 0, 0, 1280, 720);
            heads.SendToBack();
            bool room = asked >= 0 && !gains.Goes(asked), instead = asked >= 0 && !room;
            if (room) Bar(TeamHead - 3, anew ? $"{ClimbBook.MaskNames[asked]} has joined! Who makes room?" : $"Who makes room for {ClimbBook.MaskNames[asked]}?");
            else Head("Your team", Left, Right, TeamHead);
            if (instead) { Bar(HomeHead - 3, $"Who fights instead of {ClimbBook.MaskNames[asked]}?"); return; }
            List<int> home = Others(gains, true), later = Others(gains, false);
            if (home.Count > 0) Head("At home", At(gains, home[0]).x, At(gains, home[home.Count - 1]).xMax, HomeHead);
            if (later.Count > 0) Head("Not here yet", At(gains, later[0]).x, At(gains, later[later.Count - 1]).xMax, HomeHead);
        }

        /// <summary>Words, and a line from them to the end of what they stand over.</summary>
        void Head(string words, float x, float to, float y)
        {
            var row = RoadKit.Row(heads, x + 2, y, to - x - 2, HeadH, Justify.FlexStart);
            row.Add(RoadKit.NameIn(words, 23, RoadKit.Text));
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.flexGrow = 1;
            line.style.height = 3;
            line.style.marginLeft = 14;
            line.style.marginTop = 5;
            line.generateVisualContent += ctx =>
            {
                float w = line.contentRect.width;
                if (w < 2) return;
                RoadKit.Flat(ctx, 0, 1.6f, w, 1.4f, RoadKit.Ink);
                RoadKit.Flat(ctx, 0, 0, w, 1.8f, RoadKit.Bronze);
            };
            row.Add(line);
        }

        /// <summary>The question, whom it is about, and the way out of it.</summary>
        void Bar(float y, string words)
        {
            const float w = Right - Left;
            var bar = RoadKit.Frame(heads, Left, y, w, BarH, true);
            var row = RoadKit.Row(bar, 0, 0, w, BarH - 1);
            var face = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Size(face, 30, 30);
            RoadKit.Face(face, asked, 0, 0, 30);
            row.Add(face);
            row.Add(RoadKit.NameIn(words, 23, RoadKit.Text, 10));
            RoadKit.Button(bar, w - 126, 3.5f, 122, BarH - 7, RoadKit.Push.Plain, anew ? "Not now" : "Cancel", 17, anew ? "road-stay-self" : "road-leave", () => { if (ready()) Cancel(); });
        }

        /// <summary>A card's ground: it feels the pointer as a whole, and what lies on it moves in it.</summary>
        Card Ground(int kind, bool goes)
        {
            var c = new Card { Kind = kind, Goes = goes, His = gains.Owns(kind), At = At(gains, kind) };
            c.From = c.At;
            c.Feels = RoadCut.Feels(all, c.At.x, c.At.y, c.At.width, c.At.height, "road-who-" + kind, o => { c.Over = o; if (o && Counts(c)) Sfx.Once("tap", 1.2f, .05f); }, () => Press(c));
            c.Lifts = RoadCut.Part(c.Feels, 0, 0, c.At.width, c.At.height);
            c.Lifts.style.transformOrigin = new TransformOrigin(0, 0);
            c.Lifts.usageHints = UsageHints.DynamicTransform;
            return c;
        }

        /// <summary>What lies over the rest of a card at times.</summary>
        void Lines(Card c)
        {
            float w = c.At.width, h = c.At.height;
            c.Lit = RoadCut.Part(c.Lifts, 0, 0, w, h, ctx => RoadKit.PaintChosen(ctx, w, h, RoadKit.Lit));
            c.Gold = RoadCut.Part(c.Lifts, 0, 0, w, h, ctx => RoadKit.PaintChosen(ctx, w, h));
            c.Lit.style.opacity = 0;
            // (Over the small ones stands what their row is called, on the left.)
            c.Tag = new RoadKit.Tag(c.Lifts, c.Goes ? w * .5f : w - 54, -13);
        }

        /// <summary>He as he stands on the road with what he holds, in his light. Pointed at, a few words over the foot of it say what his block does.</summary>
        void Picture(Card c, VisualElement on, float x, float y, float w, float h, float round)
        {
            int kind = c.Kind, arm = gains.Holds[kind];
            bool his = c.His;
            Color light = his ? RoadKit.Ground(kind, true) : RoadKit.ShutLight, dark = his ? RoadKit.Ground(kind, false) : RoadKit.Panel, floor = his ? RoadKit.Floor(kind) : RoadKit.ShutFloor;
            // The light and the floor lie in the middle of every frame, and he stands in them.
            float wide = w - 12, high = h - 18, off = RoadTownThing.Light(kind, arm, wide, high);
            var hold = RoadCut.Part(on, x, y, w, h, ctx => RoadKit.Pool(ctx, w, h, light, dark, new Vector2(w * .5f, h * .52f), round, floor, h - 24));
            hold.style.overflow = Overflow.Hidden;
            RoadTownThing.Picture(hold, w * .5f - off, h - 10, wide, high, kind, arm, !his);
            // (As high as its words need, so that one still sees him.)
            var strip = RoadCut.Part(on, x, y, w, h);
            strip.style.justifyContent = Justify.FlexEnd;
            c.Told = new VisualElement { pickingMode = PickingMode.Ignore };
            c.Told.style.backgroundColor = Told;
            c.Told.style.borderTopWidth = 1.6f;
            c.Told.style.borderTopColor = RoadKit.Bronze;
            c.Told.style.paddingTop = 1;
            c.Told.style.paddingBottom = 3;
            strip.Add(c.Told);
            var words = RoadKit.Lines(c.Told, 0, 0, w, RoadTownThing.Does(kind, his ? arm : 0), 16, RoadKit.Text, false, TextAnchor.MiddleCenter);
            words.style.position = Position.Relative;
            words.style.width = StyleKeyword.Auto;
            words.style.marginLeft = words.style.marginRight = 4;
            c.Told.style.opacity = 0;
        }

        /// <summary>Where they come from all sides it counts which way somebody strikes: said of everybody as long as that is the next fight (RoadStrikes).</summary>
        bool Around => gains.Waiting.Around;

        void Strikes(VisualElement on, float x, float y, float w, int kind, Color ink)
        {
            string says = RoadTold.Strikes(kind, gains.Holds[kind], gains.Picks[kind]);
            if (says == null) return;
            var row = RoadKit.Row(on, x, y, w, 20);
            RoadStrikes.Sign(row, RoadFight.AllAround(kind, gains.Holds[kind], gains.Picks[kind]), 16, ink);
            row.Add(RoadKit.In(says, 16, ink, false, 5));
        }

        /// <summary>One of the three: he himself and "Swap", and beside him who he is, what he holds and what he has learned.</summary>
        Card Big(int kind)
        {
            var c = Ground(kind, true);
            float w = c.At.width, h = c.At.height;
            const float In = 12, PicW = 150, X = In + PicW + 14;
            // With nobody at home there is nobody to change with: then he has all of the board's height.
            bool swaps = Others(gains, true).Count > 0;
            float wide = w - X - In, pic = h - 2 * In - (swaps ? 50 : 0) - (Around ? 22 : 0);
            int arm = gains.Holds[kind];
            var board = RoadKit.Frame(c.Lifts, 0, 0, w, h);
            Picture(c, board, In, In, PicW, pic, 66);
            if (Around) Strikes(board, In, In + pic + 2, PicW, kind, RoadKit.Text);
            RoadKit.Name(board, X, 9, ClimbBook.MaskNames[kind], 27, RoadKit.Text);
            RoadKit.Mark(board, RoadKit.RoleMark(kind), X, 45, 17, RoadKit.Dim);
            RoadKit.Say(board, X + 23, 43, RoadKit.Role(kind), 17, RoadKit.Dim);
            var level = RoadKit.Row(board, X, 42, wide, 22, Justify.FlexEnd);
            level.Add(RoadKit.In($"Level {gains.StepsOf(kind) + 1}", 17, RoadKit.Text));
            Row(c, board, X, 74, wide, "road-arm-" + kind, "Weapon", RoadTold.Weapon(kind, arm), RoadKit.Text, t => RoadKit.Weapon(t, kind, arm, 6, 6, 34), RoadLeaf.Weapons);
            Talent(c, board, X, 124, wide, 1, gains.Picking(kind), gains.Picks[kind], RoadGains.PickAt + 1);
            Talent(c, board, X, 174, wide, 2, gains.Forking(kind), gains.Forks[kind], RoadGains.ForkAt + 1);
            if (swaps)
            {
                c.Knob = RoadKit.Button(board, In, h - In - 38, PicW, 38, RoadKit.Push.Plain, "Swap", 19, null, () => Pushed(c));
                c.Way = Way(board, In, h - In - 38, PicW, 38, false, RoadKit.Text);
            }
            Lines(c);
            Named(c);
            return c;
        }

        /// <summary>One of his talents: the one he has, one that waits to be chosen, or a lock until he has its level.</summary>
        void Talent(Card c, VisualElement on, float x, float y, float w, int row, bool open, int has, int level)
        {
            int kind = c.Kind, n = row == 1 ? has : has + 2;
            bool waits = open && has == 0;
            Row(c, on, x, y, w, $"road-learned-{kind}-{row}", $"Level {level} talent", !open ? "Locked" : waits ? "Choose one" : RoadTold.Card(kind, n), !open ? RoadKit.Dim : waits ? RoadKit.Green : RoadKit.Text, t =>
            {
                if (!open) { RoadKit.Icon(t, "lock", 13, 13, 20); return; }
                RoadCut.Part(t, 6, 6, 34, 34, ctx => RoadKit.PaintTile(ctx, 34, 34, RoadKit.ShutDark, RoadKit.ShutDark));
                if (waits) RoadKit.Icon(t, "up", 14, 14, 18);
                else RoadKit.Icon(t, RoadTold.CardSign(kind, n), 10, 10, 26);
            }, RoadLeaf.Talents);
        }

        /// <summary>One thing he has: its picture, what kind of thing it is, its name, and an arrowhead, for it leads to where it is changed.</summary>
        void Row(Card c, VisualElement on, float x, float y, float w, string id, string of, string name, Color ink, Action<VisualElement> sign, RoadLeaf to)
        {
            var t = RoadKit.Tap(on, x, y, w, 46, RoadKit.Slot.Up, id, () => { if (asked >= 0) Press(c); else if (ready()) look(c.Kind, to); });
            sign(t);
            RoadKit.Say(t, 49, 3, of, 16, RoadKit.Dim);
            RoadKit.Say(t, 49, 22, name, 18, ink, true);
            RoadCut.Part(t, w - 18, 17, 8, 12, ctx => RoadKit.Fill(ctx, RoadKit.Dim, 0, 0, 2.6f, 0, 8, 6, 2.6f, 12, 0, 12, 5.2f, 6));
        }

        /// <summary>One at home, or one who is not recruited yet: he himself, his name, what he is, and how he comes into the team.</summary>
        Card Small(int kind)
        {
            var c = Ground(kind, false);
            float w = c.At.width, h = c.At.height, pw = w - 2 * Pad, pic = Around && c.His ? 86 : 106;
            bool joins = !c.His && gains.Open && gains.Offered.Contains(kind);
            var sheet = RoadKit.Paper(c.Lifts, 0, 0, w, h, c.His ? RoadKit.Card : RoadKit.ShutDark);
            Picture(c, sheet, Pad, Pad, pw, pic, 50);
            if (Around && c.His) Strikes(sheet, Pad, Pad + pic + 1, pw, kind, RoadKit.Brown);
            RoadKit.Name(sheet, Pad + 3, 119, ClimbBook.MaskNames[kind], 23, c.His ? RoadKit.Dark : joins ? RoadKit.Text : RoadKit.Dim);
            var low = RoadKit.Row(sheet, Pad + 3, 148, pw - 3, 20, Justify.FlexStart);
            Color ink = c.His ? RoadKit.Brown : RoadKit.Dim;
            low.Add(RoadKit.MarkIn(RoadKit.RoleMark(kind), 16, ink));
            low.Add(RoadKit.In(c.His ? $"{RoadKit.Role(kind)}, level {gains.StepsOf(kind) + 1}" : RoadKit.Role(kind), 16, ink, false, 5));
            if (c.His)
            {
                c.Knob = RoadKit.Button(sheet, Pad, h - Pad - 36, pw, 36, RoadKit.Push.Plain, "Put in team", 18, null, () => Pushed(c));
                c.Way = Way(sheet, Pad, h - Pad - 36, pw, 36, true, RoadKit.Dark);
            }
            else if (joins) c.Knob = RoadKit.Button(sheet, Pad, h - Pad - 36, pw, 36, RoadKit.Push.Pay, "Recruit", 18, "road-recruit-" + kind, () => { if (asked >= 0) Press(c); else if (ready()) recruit(); });
            else
            {
                var shut = RoadKit.Row(sheet, Pad, h - Pad - 36, pw, 36);
                shut.Add(RoadKit.MarkIn("lock", 20, RoadKit.Dim));
                shut.Add(RoadKit.In("Later", 17, RoadKit.Dim, false, 6));
            }
            Lines(c);
            Named(c);
            return c;
        }

        /// <summary>An arrow and where he goes. (His button would say "Not now" a second time, where "Put in team" has just been: to take it back is said once, in the bar.)</summary>
        static VisualElement Way(VisualElement on, float x, float y, float w, float h, bool up, Color ink)
        {
            var row = RoadKit.Row(on, x, y, w, h);
            var arrow = RoadCut.Part(row, 0, 0, 14, 17, ctx => { if (up) RoadKit.Fill(ctx, ink, 7, 0, 14, 8, 9.4f, 8, 9.4f, 17, 4.6f, 17, 4.6f, 8, 0, 8); else RoadKit.Fill(ctx, ink, 7, 17, 0, 9, 4.6f, 9, 4.6f, 0, 9.4f, 0, 9.4f, 9, 14, 9); });
            arrow.style.position = Position.Relative;
            row.Add(RoadKit.In(up ? "Into the team" : "Goes home", 18, ink, true, 7));
            row.style.display = DisplayStyle.None;
            return row;
        }

        // --- A change of the three ---

        /// <summary>While something is asked: he is one of those who answer it.</summary>
        bool Answers(Card c) => asked >= 0 && c.Kind != asked && c.His && c.Goes != gains.Goes(asked);

        /// <summary>A press on his card means something now.</summary>
        bool Counts(Card c) => ready() && (asked < 0 || c.Kind == asked || Answers(c));

        /// <summary>The word on his button, what it is called for whoever presses it by name, and what hangs from his card.</summary>
        void Named(Card c)
        {
            bool about = c.Kind == asked, answers = Answers(c);
            // (A talent that waits for one of the three stands on his board. While something is asked, only that counts.)
            if (c.Said <= 0) c.Tag.Word = about && anew ? "New" : asked >= 0 ? null : c.Goes ? gains.CanGive(c.Kind) ? "Level up" : null : c.His && gains.Waits(c.Kind) ? "New talent" : null;
            c.Gold.style.display = about ? DisplayStyle.Flex : DisplayStyle.None;
            if (c.Knob == null || !c.His) return;
            c.Knob.style.display = about ? DisplayStyle.None : DisplayStyle.Flex;
            c.Way.style.display = about ? DisplayStyle.Flex : DisplayStyle.None;
            c.Knob.Word.text = !c.Goes ? "Put in team" : answers ? "Replace" : "Swap";
            c.Knob.name = answers ? "road-stay-" + c.Kind : c.Goes ? "road-swap-" + Array.FindIndex(gains.Three(), k => k.Kind == c.Kind) : "road-join-" + c.Kind;
            c.Knob.Lights = answers;
        }

        /// <summary>`kind`, one of the three or one at home: who changes places with him?</summary>
        void Ask(int kind, bool anew)
        {
            (asked, this.anew) = (kind, anew);
            Says();
        }

        void Cancel()
        {
            Sfx.Play("page", .9f);
            (asked, anew) = (-1, false);
            Says();
        }

        void Says()
        {
            asks(asked >= 0);
            Heads();
            foreach (var c in cards) Named(c);
        }

        /// <summary>The button on his card.</summary>
        void Pushed(Card c)
        {
            if (!ready()) return;
            if (asked >= 0) { Press(c); return; }
            Sfx.Play("page");
            Ask(c.Kind, false);
        }

        /// <summary>His card itself.</summary>
        void Press(Card c)
        {
            if (!ready()) return;
            if (asked < 0) { look(c.Kind, RoadLeaf.Skill); return; }
            if (!Answers(c)) { Cancel(); return; }
            int comes = c.Goes ? asked : c.Kind, goes = c.Goes ? c.Kind : asked;
            var were = new Dictionary<int, Rect>();
            foreach (var one in cards) were[one.Kind] = one.At;
            if (!swap(comes, goes)) return;
            (asked, anew) = (-1, false);
            asks(false);
            Build();
            foreach (var one in cards)
            {
                if (were[one.Kind] == one.At) continue;
                (one.From, one.T, one.High) = (were[one.Kind], 0, one.Kind == comes ? 34 : one.Kind == goes ? -22 : 0);
            }
            // Whoever comes along flies over everybody else.
            Of(goes).Feels.BringToFront();
            var he = Of(comes);
            he.Feels.BringToFront();
            he.Said = SaidTime;
            he.Tag.Word = "In the team";
            Step(0);
        }

        /// <summary>He has just been chosen from the tree's cards, in the middle of the page: from there he comes to lie among those at home.</summary>
        void Comes(int kind)
        {
            var c = Of(kind);
            if (c == null) return;
            (c.From, c.T) = (new Rect(640 - c.At.width, 170, 2 * c.At.width, 2 * c.At.height), 0);
            c.Feels.BringToFront();
        }

        // --- The page ---

        public bool Back()
        {
            if (asked < 0) return false;
            Cancel();
            return true;
        }

        public void Drop()
        {
            asks(false);
            page.RemoveFromHierarchy();
        }

        public void Step(float dt)
        {
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            foreach (var c in cards)
            {
                if (c.Said > 0 && (c.Said -= dt) <= 0) Named(c);
                float seen = Mathf.MoveTowards(c.Seen, asked < 0 || c.Kind == asked || Answers(c) ? 1 : .34f, dt * 5);
                if (seen != c.Seen) { c.Seen = seen; c.Lifts.style.opacity = seen; }
                float lift = Mathf.MoveTowards(c.Lift, c.Over && c.T >= 1 && Counts(c) ? 1 : 0, dt * 9);
                if (lift != c.Lift)
                {
                    c.Lift = lift;
                    c.Lit.style.opacity = lift;
                    c.Told.style.opacity = lift;
                    if (c.T >= 1) c.Lifts.style.translate = new Translate(0, -4 * lift);
                }
                if (c.T >= 1) continue;
                c.T = Mathf.Min(1, c.T + dt / FlyTime);
                float u = MaskClimbScreen.Smooth(0, 1, c.T), big = Mathf.Lerp(c.From.width / c.At.width, 1, u);
                c.Lifts.style.translate = new Translate((c.From.x - c.At.x) * (1 - u), (c.From.y - c.At.y) * (1 - u) - c.High * 4 * u * (1 - u));
                c.Lifts.style.scale = new Scale(new Vector3(big, big, 1));
                if (c.T >= 1 && c.High > 0) Sfx.Once("paper_land", .9f, .08f);
            }
        }
    }
}
