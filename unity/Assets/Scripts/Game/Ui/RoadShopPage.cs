using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The shop (2026-12-25): on its cloth lie nine cards of paper, five and four under them, the next weapon of every hero (RoadGains.Ware), each always in the same place; under each on the cloth its price
    /// or a green "Bought". Who is not here yet has a dark card with a lock. The chosen one lies a little higher, with a line of gold round it, and stands on the board beside
    /// them: the thing at work, what his block does now and what it would do, and the one gold button. In slate and paper since that evening (his "still
    /// very mobiley"): no rays, no plates in plates.
    /// </summary>
    internal sealed class RoadShopPage : IRoadPage
    {
        sealed class Ware
        {
            public int Kind;
            public Vector2 Mid;
            /// <summary>Which of his weapons the card shows: the next one he can have, else the last one he has.</summary>
            public int Arm;
            public VisualElement Lifts, Sheet, Gold, Lit, Foot;
            public bool Over;
            /// <summary>How far the pointer has lit it, how far it has risen, and its hop when it is bought.</summary>
            public float Lift, Rise, Pop;
        }

        /// <summary>The cloth is painted for them (scripts/climb_cards.py): five in the upper row, four in the lower one; and 40 px under every card for its price.</summary>
        internal const float CardW = 148, CardH = 246, FootH = 30;
        const float X0 = 40, Y0 = 92, StepX = 160, StepY = 300;
        const int InRow = 5;
        /// <summary>So long after a purchase "To Frost", which comes where the gold button was, counts for nothing: a double click is only the first one.</summary>
        const float Still = .6f;
        /// <summary>And so long its card says "Bought", before his next one lies there.</summary>
        const float Next = 1.3f;

        readonly RoadGains gains;
        readonly RoadPaper paper;
        readonly Func<bool> ready;
        readonly Action<int> bought, look;
        readonly Action tree;
        readonly VisualElement page, board;
        readonly Ware[] wares;
        VisualElement price;
        /// <summary>Which card is chosen, and which weapon the board tells of: the bought one, until a card is pressed again.</summary>
        int at, arm;
        float shown, time, sold = -9, sore;

        /// <summary>`ready`: a press counts now. `bought`: he has bought this one's weapon, it is written down and he holds it. `look`: to this hero's own page. `tree`: to the
        /// tree, which brings those who are not here yet.</summary>
        public RoadShopPage(VisualElement on, RoadGains gains, RoadPaper paper, Func<bool> ready, Action<int> bought, Action<int> look, Action tree)
        {
            (this.gains, this.paper, this.ready, this.bought, this.look, this.tree) = (gains, paper, ready, bought, look, tree);
            if (gains.Eye()) RoadStore.Save();
            page = RoadTitle.Ground(on, "bg_road_shop");
            wares = new Ware[RoadKits.All.Length];
            for (int i = 0; i < wares.Length; i++) { for (int a = 1; a < RoadKits.All[i].Arms; a++) Art.Preload(Deed(RoadKits.All[i].Kind, a)); wares[i] = Make(i); }
            at = First();
            board = RoadCut.Part(RoadTitle.Board(page), 0, 0, RoadTitle.BoardW, RoadTitle.BoardH);
            wares[at].Rise = 1;
            Choose(at);
            Step(0);
        }

        /// <summary>The thing at work.</summary>
        static string Deed(int kind, int arm) => RoadTold.WeaponArt(kind, arm).Replace("weapon_", "ui_deed_");
        /// <summary>What lies there of his now.</summary>
        int Lies(int kind) => gains.Sells(kind) ? gains.Ware(kind) : Mathf.Max(1, gains.Arms[kind]);
        static int Cost(int kind) => RoadKits.Of(kind).ArmPrice;

        /// <summary>The first he can pay; else the first that is for sale; else the last one he has bought.</summary>
        int First()
        {
            int sale = Array.FindIndex(wares, w => gains.Sells(w.Kind)), pay = Array.FindIndex(wares, w => gains.Sells(w.Kind) && gains.Paper >= Cost(w.Kind));
            return pay >= 0 ? pay : sale >= 0 ? sale : Mathf.Max(0, Array.FindLastIndex(wares, w => gains.Owns(w.Kind)));
        }

        // --- The cards ---

        /// <summary>The upper left of the card with this number. A row that is not full lies in the middle under the one above it.</summary>
        internal static (float x, float y) CardAt(int i)
        {
            int row = i / InRow, lie = Mathf.Min(InRow, RoadKits.All.Length - row * InRow);
            return (X0 + ((InRow - lie) * .5f + i % InRow) * StepX, Y0 + row * StepY);
        }

        Ware Make(int i)
        {
            int kind = RoadKits.All[i].Kind;
            var (x, y) = CardAt(i);
            bool here = gains.Owns(kind);
            var w = new Ware { Kind = kind, Mid = new Vector2(x + CardW * .5f, y + CardH * .5f) };
            w.Lifts = RoadCut.Part(page, x, y, CardW, CardH);
            w.Lifts.usageHints = UsageHints.DynamicTransform;
            w.Sheet = RoadCut.Part(w.Lifts, 0, 0, CardW, CardH);
            w.Lit = RoadCut.Part(w.Lifts, 0, 0, CardW, CardH, ctx => RoadKit.PaintChosen(ctx, CardW, CardH, RoadKit.Text));
            w.Gold = RoadCut.Part(w.Lifts, 0, 0, CardW, CardH, ctx => RoadKit.PaintChosen(ctx, CardW, CardH));
            // It stays where it is when its card rises: it lies on the cloth.
            if (here) w.Foot = RoadCut.Part(page, x, y + CardH + 5, CardW, FootH);
            Lay(w);
            RoadCut.Feels(page, x, y, CardW, here ? CardH + 5 + FootH : CardH, "road-ware-" + kind, o => { w.Over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () =>
            {
                if (!ready()) return;
                Sfx.Play("tap");
                Choose(i);
            });
            return w;
        }

        /// <summary>What is on his card now: his weapon and its name, or a lock and his own.</summary>
        void Lay(Ware w)
        {
            int kind = w.Kind;
            bool here = gains.Owns(kind);
            w.Arm = Lies(kind);
            w.Sheet.Clear();
            var sheet = here ? RoadKit.Paper(w.Sheet, 0, 0, CardW, CardH) : RoadCut.Part(w.Sheet, 0, 0, CardW, CardH, Night);
            Color light = here ? RoadKit.Ground(kind, true) : RoadKit.ShutLight, dark = here ? RoadKit.Ground(kind, false) : RoadKit.ShutDark;
            const float pw = CardW - 24, ph = 146;
            var hold = RoadCut.Part(sheet, 12, 12, pw, ph, ctx => RoadKit.Pool(ctx, pw, ph, light, dark, new Vector2(pw * .5f, ph * .54f), 58));
            Weapon(hold, kind, w.Arm, pw, ph, !here);
            if (here)
            {
                // "Thunder hammer" is 128 px long at this size, and the line inside the card leaves 134.
                RoadKit.Name(sheet, 0, 170, RoadTold.Weapon(kind, w.Arm), 17, RoadKit.Dark, CardW, TextAnchor.UpperCenter);
                var row = RoadKit.Row(sheet, 0, 199, CardW, 30);
                var face = RoadKit.Face(row, kind, 0, 0, 26);
                face.style.position = Position.Relative;
                row.Add(RoadKit.In(ClimbBook.MaskNames[kind], 17, RoadKit.Brown, false, 7));
                Foot(w);
            }
            else
            {
                RoadKit.Icon(sheet, "lock", CardW * .5f - 21, 12 + ph * .5f - 22, 42);
                var row = RoadKit.Row(sheet, 0, 164, CardW, 34);
                var face = RoadKit.Face(row, kind, 0, 0, 28, true);
                face.style.position = Position.Relative;
                row.Add(RoadKit.NameIn(ClimbBook.MaskNames[kind], 22, RoadKit.Text, 8));
                RoadKit.Mid(sheet, 0, 202, CardW, "is not here yet", 17, RoadKit.Dim);
            }
        }

        /// <summary>The card of who is not here yet: a paper card's shape, cut from slate.</summary>
        static void Night(MeshGenerationContext ctx)
        {
            RoadCut.Fill(ctx, RoadCut.Box(-2, 4, CardW, CardH, 4), RoadKit.Shade);
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, CardW, CardH, 4), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(2, 2, CardW - 4, CardH - 4, 3.2f), RoadKit.Panel);
            RoadCut.Rim(ctx, RoadCut.Box(6, 6, CardW - 12, CardH - 12, 3), RoadKit.Hair, 1.1f);
        }

        /// <summary>It lies on its ground as big as it can be: a long thin one turned to the side, so it is longer than the ground is high.</summary>
        static void Weapon(VisualElement on, int kind, int arm, float w, float h, bool shut)
        {
            string key = RoadTold.WeaponArt(kind, arm);
            (float high, float turned) = key == "weapon_crossbow" ? (h - 12, 0f) : key == "weapon_rod" ? (h + 14, 30f) : key == "weapon_thunder" ? (h + 22, 46f) : key == "weapon_lantern" ? (h + 6, 42f) : key == "weapon_pan" ? (h - 6, 20f) : (h - 18, 0f);
            var art = RoadKit.Pic(on, key, 8, (h - high) * .5f, w - 16, high, turned);
            if (shut) art.style.unityBackgroundImageTintColor = new Color(.16f, .14f, .22f);
        }

        /// <summary>Under it: what it costs, red if he has too little; or that it is bought.</summary>
        void Foot(Ware w)
        {
            if (w.Foot == null) return;
            w.Foot.Clear();
            var row = RoadKit.Row(w.Foot, 0, 0, CardW, FootH);
            if (w.Arm <= gains.Arms[w.Kind])
            {
                row.Add(RoadKit.SignIn("check", 20));
                row.Add(RoadKit.In("Bought", 20, RoadKit.Green, true, 6));
                return;
            }
            row.Add(RoadKit.SignIn("paper", 20));
            row.Add(RoadKit.In(Cost(w.Kind).ToString(), 22, gains.Paper >= Cost(w.Kind) ? RoadKit.Text : RoadKit.Red, true, 7));
        }

        void Choose(int i)
        {
            at = i;
            arm = wares[i].Arm;
            for (int k = 0; k < wares.Length; k++) wares[k].Gold.style.display = k == i ? DisplayStyle.Flex : DisplayStyle.None;
            Say();
        }

        // --- The board ---

        void Say()
        {
            board.Clear();
            price = null;
            int kind = wares[at].Kind;
            string name = ClimbBook.MaskNames[kind];
            if (!gains.Owns(kind)) { Away(kind, name); return; }
            RoadCut.Part(board, 20, 20, 352, 214, ctx => RoadKit.Flat(ctx, 0, 0, 352, 214, RoadKit.Ink));
            if (Art.Has(Deed(kind, arm))) RoadKit.Pic(board, Deed(kind, arm), 21.6f, 21, 348.8f, 212);
            else Weapon(RoadCut.Part(board, 21, 21, 350, 212, ctx => RoadKit.Pool(ctx, 350, 212, RoadKit.Ground(kind, true), RoadKit.Ground(kind, false), new Vector2(175, 112), 110)), kind, arm, 350, 212, false);
            RoadKit.Name(board, 20, 248, RoadTold.Weapon(kind, arm), 28, RoadKit.Text);
            var whose = RoadKit.Row(board, 232, 247, 140, 36, Justify.FlexEnd);
            var face = RoadKit.Face(whose, kind, 0, 0, 30);
            face.style.position = Position.Relative;
            whose.Add(RoadKit.In(name, 20, RoadKit.Text, true, 7));
            RoadKit.Line(board, 20, 292, 352);
            if (arm > gains.Arms[kind])
            {
                Arm(kind, gains.Holds[kind], 306, "Now: ", false, false);
                Arm(kind, arm, 372, "New: ", false, true);
                Buy(kind);
                return;
            }
            // All that are his: three stand a little closer.
            int his = gains.Arms[kind];
            for (int i = 0; i <= his; i++) Arm(kind, i, his > 1 ? 298 + 47 * i : 306 + 66 * i, "", gains.Holds[kind] == i, false, his > 1 ? 43 : 52);
            var done = RoadKit.Row(board, 20, 444, 150, 48, Justify.FlexStart);
            done.Add(RoadKit.SignIn("check", 24));
            done.Add(RoadKit.In("Bought", 22, RoadKit.Green, true, 8));
            RoadKit.Button(board, 186, 444, 186, 48, RoadKit.Push.Plain, "To " + name, 22, "road-show", () => { if (ready() && time > sold + Still) look(kind); });
            // (One that was found in a fight is not sold here: it is only named while he holds it.)
            bool found = gains.Holds[kind] > his;
            RoadKit.Mid(board, 20, 501, 352, found ? "In use: " + RoadTold.Weapon(kind, gains.Holds[kind]) : "Changing weapons is free", found ? 17 : 16, found ? RoadKit.Green : RoadKit.Dim);
        }

        /// <summary>One of his weapons and what his block does with it, two quiet lines beside its picture. `calls`: it is the new one, its name green. `used`: he
        /// holds it. `s`: how big its picture is.</summary>
        void Arm(int kind, int arm, float y, string before, bool used, bool calls, float s = 52)
        {
            RoadKit.Weapon(board, kind, arm, 20 + (52 - s) * .5f, y, s);
            float up = s < 52 ? 5 : 0;
            RoadKit.Say(board, 86, y + 3 - up, before + RoadTold.Weapon(kind, arm), 20, calls ? RoadKit.Green : used ? RoadKit.Text : RoadKit.Dim, true);
            RoadKit.Say(board, 86, y + 28 - 1.2f * up, RoadTownThing.Does(kind, arm), 17, RoadKit.Text);
            if (!used) return;
            var row = RoadKit.Row(board, 262, y + 2 - up, 110, 26, Justify.FlexEnd);
            row.Add(RoadKit.SignIn("check", 18));
            row.Add(RoadKit.In("In use", 17, RoadKit.Green, false, 6));
        }

        void Buy(int kind)
        {
            int cost = Cost(kind);
            bool can = gains.Paper >= cost;
            var b = RoadKit.Button(board, 20, 444, 352, 48, can ? RoadKit.Push.Pay : RoadKit.Push.Off, null, 0, "road-buy-" + kind, () => Pay(kind));
            price = RoadKit.Row(b.Face, 0, 0, 352, 48);
            var ink = RoadKit.Words(b.Look);
            price.Add(RoadKit.In("Buy", 24, ink, true));
            var sign = RoadKit.SignIn("paper", 26, 14);
            sign.style.opacity = can ? 1 : .55f;
            price.Add(sign);
            price.Add(RoadKit.In(cost.ToString(), 24, can ? ink : RoadKit.Red, true, 7));
            RoadKit.Mid(board, 20, 501, 352, can ? "Changing back is free" : $"You need {cost - gains.Paper} more paper", can ? 16 : 17, can ? RoadKit.Dim : RoadKit.Red);
        }

        void Pay(int kind)
        {
            if (!ready()) return;
            if (!gains.Buy(kind)) { Sfx.Play("denied"); paper.Short(); sore = 1; return; }
            RoadStore.Save();
            PlayLog.RoadDeed("bought", kind, gains);
            sold = time;
            var w = wares[at];
            paper.Settle();
            paper.Pay(Cost(kind), () => w.Mid, () => { Sfx.Play("rare", 1.1f); w.Pop = 1; });
            // With less paper another one may be too dear now.
            foreach (var o in wares) Foot(o);
            Say();
            bought(kind);
        }

        /// <summary>His next one lies there now, on the card alone: what the board says and its button stay as they are until a card is pressed, or a press meant for
        /// the one he has bought would buy this one too.</summary>
        void Follows()
        {
            foreach (var w in wares)
            {
                if (!gains.Owns(w.Kind) || w.Arm == Lies(w.Kind)) continue;
                Lay(w);
                w.Pop = 1;
                Sfx.Play("paper_land");
                if (gains.Eye()) RoadStore.Save();
            }
        }

        /// <summary>He is not here yet: who brings him, and how far that is.</summary>
        void Away(int kind, string name)
        {
            RoadCut.Part(board, 20, 20, 352, 214, ctx => RoadKit.Pool(ctx, 352, 214, RoadKit.ShutLight, RoadKit.ShutDark, new Vector2(176, 112), 92, RoadKit.ShutFloor, 168));
            RoadKit.Face(board, kind, 116, 40, 160, true);
            RoadKit.Icon(board, "lock", 172, 106, 48);
            RoadKit.Name(board, 20, 250, name + " is not here yet", 28, RoadKit.Text, 352, TextAnchor.UpperCenter);
            RoadKit.Line(board, 20, 298, 352);
            RoadKit.Icon(board, "tree", 22, 316, 24);
            RoadKit.Say(board, 56, 317, "The tree brings new heroes", 18, RoadKit.Text);
            // (The hyena only once two others have joined, the hare once three have.)
            bool open = gains.Open && gains.Offered.Contains(kind);
            RoadKit.Button(board, 20, 444, 352, 48, open ? RoadKit.Push.Pay : RoadKit.Push.Plain, "Recruit", 22, "road-to-tree", tree);
            if (open) { RoadKit.Say(board, 56, 348, "One can come now", 20, RoadKit.Green, true); return; }
            // The same as on the tree's own page; for those two the first blossom that can bring them.
            int ripe = RoadGains.Blossom(Mathf.Max(gains.Joined, RoadKits.Of(kind).After));
            new RoadKit.Meter(board, 56, 350, 316, 14, gains.Home / (float)ripe);
            var row = RoadKit.Row(board, 56, 374, 316, 24, Justify.FlexStart);
            row.Add(RoadKit.SignIn("tree", 20));
            row.Add(RoadKit.In($"{gains.Home} / {ripe}", 20, RoadKit.Text, true, 7));
            row.Add(RoadKit.In("brought home", 17, RoadKit.Dim, false, 7));
        }

        // --- The page ---

        public bool Back() => false;
        public void Drop() => page.RemoveFromHierarchy();

        public void Step(float dt)
        {
            time += dt;
            if (sold >= 0 && time > sold + Next) { sold = -9; Follows(); }
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            for (int i = 0; i < wares.Length; i++)
            {
                var w = wares[i];
                w.Rise = Mathf.MoveTowards(w.Rise, i == at ? 1 : 0, dt * 9);
                w.Lift = Mathf.MoveTowards(w.Lift, w.Over && ready() ? 1 : 0, dt * 9);
                w.Pop = Mathf.Max(0, w.Pop - dt * 3.4f);
                w.Lit.style.opacity = i == at ? 0 : .8f * w.Lift;
                w.Lifts.style.translate = new Translate(0, -4 * Mathf.Max(w.Rise, .5f * w.Lift));
                w.Lifts.style.scale = new Scale(Vector3.one * (1 + .04f * Mathf.Sin(w.Pop * Mathf.PI)));
            }
            if (sore <= 0) return;
            sore = Mathf.Max(0, sore - dt * 2.6f);
            if (price != null) price.style.translate = new Translate(6 * Mathf.Sin(sore * 22) * sore, 0);
        }
    }
}
