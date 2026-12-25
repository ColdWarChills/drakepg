using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The shop (2026-12-25): on its cloth lie six cards, the second weapon of every hero, each always in the same place, with its price, a green "Bought", or a
    /// lock while he is not here yet. The chosen one stands on the board beside them: the thing at work, what his block does now and what it would do, and
    /// the one gold button.
    /// </summary>
    internal sealed class RoadShopPage : IRoadPage
    {
        sealed class Ware
        {
            public int Kind;
            public Vector2 Mid;
            public VisualElement Lifts, Gold, Lit, Foot;
            public bool Over;
            public float Lift, Pop;
        }

        const float CardW = 236, CardH = 220, X0 = 65, Y0 = 107, Gap = 14;
        /// <summary>So long after a purchase "To Frost", which comes where the gold button was, counts for nothing: a double click is only the first one.</summary>
        const float Still = .6f;
        static readonly Color ShutLight = Design.Hex(0x3a3450), ShutDark = Design.Hex(0x2a2438), Has = Design.Hex(0x2f7d2b);

        readonly RoadGains gains;
        readonly RoadPaper paper;
        readonly Func<bool> ready;
        readonly Action<int> bought, look;
        readonly Action tree;
        readonly VisualElement page, board;
        readonly Ware[] wares;
        VisualElement price;
        int at;
        float shown, time, sold = -9, sore;

        /// <summary>`ready`: a press counts now. `bought`: he has bought this one's weapon, it is written down and he holds it. `look`: to this hero's own page. `tree`: to the
        /// tree, which brings those who are not here yet.</summary>
        public RoadShopPage(VisualElement on, RoadGains gains, RoadPaper paper, Func<bool> ready, Action<int> bought, Action<int> look, Action tree)
        {
            (this.gains, this.paper, this.ready, this.bought, this.look, this.tree) = (gains, paper, ready, bought, look, tree);
            if (gains.Eye()) RoadStore.Save();
            page = RoadTitle.Ground(on, "bg_road_shop");
            RoadTitle.Make(page, 418, "shop", "Shop", "A second weapon for each hero");
            wares = new Ware[RoadKits.All.Length];
            for (int i = 0; i < wares.Length; i++) { Art.Preload(Deed(RoadKits.All[i].Kind)); wares[i] = Make(i); }
            at = First();
            board = RoadCut.Part(RoadTitle.Board(page), 0, 0, 392, 508);
            Choose(at);
            Step(0);
        }

        /// <summary>The thing at work.</summary>
        static string Deed(int kind) => RoadTold.WeaponArt(kind, 1).Replace("weapon_", "ui_deed_");
        static int Cost(int kind) => RoadKits.Of(kind).ArmPrice;

        /// <summary>The first he can pay; else the first that is for sale; else the last one he has bought.</summary>
        int First()
        {
            int sale = Array.FindIndex(wares, w => gains.Sells(w.Kind)), pay = Array.FindIndex(wares, w => gains.Sells(w.Kind) && gains.Paper >= Cost(w.Kind));
            return pay >= 0 ? pay : sale >= 0 ? sale : Mathf.Max(0, Array.FindLastIndex(wares, w => gains.Owns(w.Kind)));
        }

        // --- The cards ---

        Ware Make(int i)
        {
            int kind = RoadKits.All[i].Kind;
            float x = X0 + i % 3 * (CardW + Gap), y = Y0 + i / 3 * (CardH + Gap);
            bool here = gains.Owns(kind);
            var w = new Ware { Kind = kind, Mid = new Vector2(x + CardW * .5f, y + CardH * .5f) };
            w.Lifts = RoadCut.Part(page, x, y, CardW, CardH);
            w.Lifts.usageHints = UsageHints.DynamicTransform;
            w.Lit = Edge(w.Lifts, RoadKit.Text);
            w.Gold = Edge(w.Lifts, RoadKit.Gold);
            var sheet = RoadKit.Frame(w.Lifts, 0, 0, CardW, CardH, here ? RoadKit.Card : RoadKit.Panel, RoadKit.Rim.Card, plates: false);
            Color light = here ? RoadKit.Ground(kind, true) : ShutLight, dark = here ? RoadKit.Ground(kind, false) : ShutDark;
            const float pw = CardW - 28, ph = 102;
            var hold = RoadCut.Part(sheet, 14, 14, pw, ph, ctx => RoadKit.Rays(ctx, pw, ph, light, dark, new Vector2(pw * .5f, ph * .55f)));
            Weapon(hold, kind, pw, ph, !here);
            if (here)
            {
                RoadKit.Mid(sheet, 0, 117, CardW, RoadTold.Weapon(kind, 1), 23, RoadKit.Dark, true);
                var row = RoadKit.Row(sheet, 0, 145, CardW, 28);
                var face = RoadKit.Face(row, kind, 0, 0, 27);
                face.style.position = Position.Relative;
                row.Add(RoadKit.In(ClimbBook.MaskNames[kind], 18, RoadKit.Brown, true, 6));
                w.Foot = RoadCut.Part(sheet, 0, 173, CardW, 34);
                Foot(w);
            }
            else
            {
                RoadKit.Icon(sheet, "lock", CardW * .5f - 25, 14 + ph * .5f - 26, 50);
                var row = RoadKit.Row(sheet, 0, 128, CardW, 40);
                var face = RoadKit.Face(row, kind, 0, 0, 38, true);
                face.style.position = Position.Relative;
                row.Add(RoadKit.In(ClimbBook.MaskNames[kind], 23, RoadKit.Text, true, 8));
                RoadKit.Mid(sheet, 0, 172, CardW, "is not here yet", 18, RoadKit.Dim, true);
            }
            RoadCut.Feels(page, x, y, CardW, CardH, "road-ware-" + kind, o => { w.Over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () =>
            {
                if (!ready()) return;
                Sfx.Play("tap");
                Choose(i);
            });
            return w;
        }

        /// <summary>A line of light round a card.</summary>
        static VisualElement Edge(VisualElement on, Color c) => RoadCut.Part(on, 0, 0, CardW, CardH, ctx =>
        {
            RoadCut.Fill(ctx, RoadCut.Box(-9, -9, CardW + 18, CardH + 18, 13), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(-6.5f, -6.5f, CardW + 13, CardH + 13, 12), c);
        });

        /// <summary>It lies on its ground as big as it can be: a long thin one turned to the side, so it is longer than the ground is high.</summary>
        static void Weapon(VisualElement on, int kind, float w, float h, bool shut)
        {
            string key = RoadTold.WeaponArt(kind, 1);
            (float high, float turned) = key == "weapon_crossbow" ? (h - 12, 0f) : key == "weapon_rod" ? (h + 24, 36f) : key == "weapon_thunder" ? (h + 36, 58f) : key == "weapon_lantern" ? (h + 46, 60f) : (h - 10, 0f);
            var art = RoadKit.Pic(on, key, 8, (h - high) * .5f, w - 16, high, turned);
            if (shut) art.style.unityBackgroundImageTintColor = new Color(.16f, .14f, .22f);
        }

        /// <summary>At its foot: what it costs, red if he has too little; or that it is bought.</summary>
        void Foot(Ware w)
        {
            if (w.Foot == null) return;
            w.Foot.Clear();
            if (!gains.Sells(w.Kind))
            {
                var row = RoadKit.Row(w.Foot, 0, 0, CardW, 34);
                row.Add(RoadKit.SignIn("check", 24));
                row.Add(RoadKit.In("Bought", 20, Has, true, 6));
                return;
            }
            const float pw = 104;
            var plate = RoadKit.MakeSlot(w.Foot, (CardW - pw) * .5f, 0, pw, 32);
            var in_ = RoadKit.Row(plate, 0, -1, pw, 32);
            in_.Add(RoadKit.SignIn("paper", 25));
            in_.Add(RoadKit.In(Cost(w.Kind).ToString(), 22, gains.Paper >= Cost(w.Kind) ? RoadKit.Text : RoadKit.Red, true, 6));
        }

        void Choose(int i)
        {
            at = i;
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
            RoadCut.Part(board, 18, 18, 356, 218, ctx => RoadCut.Fill(ctx, RoadKit.Round(0, 0, 356, 218, 4), RoadKit.Ink));
            RoadKit.Pic(board, Deed(kind), 20, 20, 352, 214);
            RoadKit.Hard(RoadKit.Say(board, 20, 242, RoadTold.Weapon(kind, 1), 30, RoadKit.Text, true));
            var whose = RoadKit.Row(board, 220, 243, 152, 36, Justify.FlexEnd);
            var face = RoadKit.Face(whose, kind, 0, 0, 34);
            face.style.position = Position.Relative;
            whose.Add(RoadKit.In(name, 20, RoadKit.Text, true, 6));
            bool sells = gains.Sells(kind);
            Arm(kind, 0, 286, sells ? "Now: " : "", !sells && gains.Holds[kind] == 0, false);
            Arm(kind, 1, 346, sells ? "New: " : "", !sells && gains.Holds[kind] == 1, sells);
            if (sells) { Buy(kind); return; }
            var done = RoadKit.Row(board, 20, 414, 150, 52);
            done.Add(RoadKit.SignIn("check", 30));
            done.Add(RoadKit.In("Bought", 24, RoadKit.Green, true, 8));
            RoadKit.Button(board, 186, 414, 186, 50, RoadKit.Push.Plain, "To " + name, 22, "road-show", () => { if (ready() && time > sold + Still) look(kind); });
            RoadKit.Mid(board, 20, 472, 352, "Changing weapons is free", 16, RoadKit.Dim);
        }

        /// <summary>One of his two weapons and what his block does with it. `calls`: it is the new one, green in a gold frame. `used`: he holds it.</summary>
        void Arm(int kind, int arm, float y, string before, bool used, bool calls)
        {
            const float h = 56;
            if (calls) RoadCut.Part(board, 20, y, 352, h, ctx => RoadCut.Fill(ctx, RoadKit.Round(-2.5f, -2.5f, 357, h + 5, 7), RoadKit.Gold));
            var slot = RoadKit.MakeSlot(board, 20, y, 352, h, used ? RoadKit.Slot.On : RoadKit.Slot.Deep);
            RoadKit.Weapon(slot, kind, arm, 6, 6, h - 12);
            RoadKit.Say(slot, 62, 5, before + RoadTold.Weapon(kind, arm), 18, calls ? RoadKit.Green : used ? RoadKit.Text : RoadKit.Dim, true);
            RoadKit.Say(slot, 62, 28, RoadTownThing.Does(kind, arm), 18, RoadKit.Text);
            if (!used) return;
            var row = RoadKit.Row(slot, 232, 4, 110, 24, Justify.FlexEnd);
            row.Add(RoadKit.SignIn("check", 18));
            row.Add(RoadKit.In("In use", 17, RoadKit.Green, true, 5));
        }

        void Buy(int kind)
        {
            int cost = Cost(kind);
            bool can = gains.Paper >= cost;
            var b = RoadKit.Button(board, 20, 412, 352, 56, can ? RoadKit.Push.Pay : RoadKit.Push.Off, null, 0, "road-buy-" + kind, () => Pay(kind));
            price = RoadKit.Row(b.Face, 0, -1.5f, 352, 56);
            var ink = RoadKit.Words(b.Look);
            price.Add(RoadKit.In("Buy", 28, ink, true));
            price.Add(RoadKit.SignIn("paper", 34, 16));
            price.Add(RoadKit.In(cost.ToString(), 30, can ? ink : RoadKit.Red, true, 8));
            RoadKit.Mid(board, 20, 473, 352, can ? "Changing back is free" : $"You need {cost - gains.Paper} more paper", can ? 16 : 17, can ? RoadKit.Dim : RoadKit.Red);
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

        /// <summary>He is not here yet: who brings him, and how far that is.</summary>
        void Away(int kind, string name)
        {
            RoadCut.Part(board, 20, 20, 352, 214, ctx => RoadKit.Rays(ctx, 352, 214, ShutLight, ShutDark, new Vector2(176, 120), 16));
            RoadKit.Face(board, kind, 111, 32, 170, true);
            RoadKit.Icon(board, "lock", 164, 96, 64);
            RoadKit.Hard(RoadKit.Mid(board, 20, 258, 352, name + " is not here yet", 28, RoadKit.Text, true));
            var slot = RoadKit.MakeSlot(board, 20, 302, 352, 112);
            RoadKit.Icon(slot, "tree", 14, 25, 60);
            RoadKit.Say(slot, 88, 14, "The tree brings new heroes", 19, RoadKit.Text, true);
            RoadKit.Button(board, 20, 428, 352, 52, gains.Open ? RoadKit.Push.Pay : RoadKit.Push.Plain, "To the tree", 22, "road-to-tree", tree);
            if (gains.Open) { RoadKit.Say(slot, 88, 54, "One can come now", 21, RoadKit.Green, true); return; }
            // The same as on the tree's own page.
            int ripe = RoadGains.Blossom(gains.Joined);
            new RoadKit.Meter(slot, 88, 47, 248, 18, gains.Home / (float)ripe);
            var row = RoadKit.Row(slot, 88, 73, 250, 26, Justify.FlexStart);
            row.Add(RoadKit.In($"{gains.Home} / {ripe}", 18, RoadKit.Gold, true));
            row.Add(RoadKit.SignIn("paper", 19, 6));
            row.Add(RoadKit.In("brought home", 17, RoadKit.Dim, false, 7));
        }

        // --- The page ---

        public bool Back() => false;
        public void Drop() => page.RemoveFromHierarchy();

        public void Step(float dt)
        {
            time += dt;
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            foreach (var w in wares)
            {
                w.Lift = Mathf.MoveTowards(w.Lift, w.Over && ready() ? 1 : 0, dt * 9);
                w.Pop = Mathf.Max(0, w.Pop - dt * 3.4f);
                w.Lit.style.opacity = w.Lift;
                w.Lifts.style.translate = new Translate(0, -3 * w.Lift);
                w.Lifts.style.scale = new Scale(Vector3.one * (1 + .06f * Mathf.Sin(w.Pop * Mathf.PI)));
            }
            if (sore <= 0) return;
            sore = Mathf.Max(0, sore - dt * 2.6f);
            if (price != null) price.style.translate = new Translate(6 * Mathf.Sin(sore * 22) * sore, 0);
        }
    }
}
