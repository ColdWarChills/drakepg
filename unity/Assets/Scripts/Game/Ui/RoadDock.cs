using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The five places between two fights.</summary>
    internal enum RoadPlace { Town, Heroes, Shop, Tree, Fights }

    /// <summary>
    /// The wooden bar along the foot of every page between two fights (2026-12-25, after his six pictures: "they all are really clear and
    /// understandable"): the five places with their names, always in the same order, the one he is in lit; a green word over one where
    /// something can be done now; how far he is on the road of ten fights; and the big red button that goes on. Up on the right the paper
    /// he has (RoadPaper) and the menu. It is the same on every page, so it has to be learned once.
    /// </summary>
    internal sealed class RoadDock
    {
        /// <summary>Its upper edge: a page ends here.</summary>
        public const float Top = 610;
        const float Left = 20, Each = 124, RoadX = 662, Step1 = 27.5f, RoadY = 664;
        static readonly string[] Names = { "Town", "Heroes", "Shop", "Tree", "Map" }, Ids = { "road-home", "road-heroes", "road-shop", "road-tree", "road-earlier" }, Signs = { "town", null, "shop", "tree", "fights" };
        /// <summary>Who waits in each of the ten fights.</summary>
        public static readonly string[] Foes = { "Sprouts", "Mosslings", "Bandits", "Boar", "Thornheart", "Tadpoles", "Toads", "Lurkers", "Revenant", "Bogmother" };
        /// <summary>His head, for a fight counted from 0.</summary>
        public static string FoeArt(int fight) => "ui_foe_" + (RoadKits.Road[Mathf.Clamp(fight, 0, RoadKits.Road.Length - 1)].Face + 1);
        static bool Giant(int fight) => RoadKits.Foes[RoadKits.Road[fight].Face].Boss;

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<RoadPlace> go;
        readonly VisualElement bar, lit, road, lockShop, here;
        readonly VisualElement[] lifts = new VisualElement[5], heads = new VisualElement[3];
        readonly Label[] words = new Label[5];
        readonly RoadKit.Tag[] tags = new RoadKit.Tag[5];
        readonly float[] over = new float[5];
        readonly bool[] on = new bool[5];
        readonly RoadGo fight;
        readonly Label which;
        readonly VisualElement[] faces = new VisualElement[10];
        RoadPlace at;
        float shake;
        // The road of ten shows this one as the next; after a won fight it is the one before for a moment (Comes).
        int shown;
        float moves, pop;

        /// <summary>`ready`: a press counts now. `go`: to another place (never to the one he is in). `fight`: on to the next one.</summary>
        public RoadDock(VisualElement root, RoadGains gains, RoadPlace at, Func<bool> ready, Action<RoadPlace> go, Action fight, Action menu)
        {
            (this.gains, this.at, this.ready, this.go) = (gains, at, ready, go);
            bar = RoadCut.Part(root, 0, 0, 1280, 720);
            bar.name = "road-dock";
            bar.usageHints = UsageHints.DynamicTransform;
            RoadCut.Part(bar, 0, Top, 1280, 720 - Top, ctx =>
            {
                RoadKit.Planks(ctx, 1280, 720 - Top, new[] { 9f, 44, 78, 112 }, 3, Words);
                Flat(ctx, 0, 0, 1280, 3, RoadKit.Ink);
                Flat(ctx, 0, 3, 1280, 6, Design.Hex(0xc99355));
                Flat(ctx, 0, 9, 1280, 2.5f, RoadKit.Ink);
            });
            // What lies on the wood between two places holds back a press meant for them.
            var wood = Ui.Rect(bar, 0, Top, 1280, 720 - Top, Color.clear);
            wood.pickingMode = PickingMode.Position;
            wood.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());

            lit = RoadCut.Part(bar, 0, Top + 11, Each, 720 - Top - 11, ctx =>
            {
                float h = 720 - Top - 11;
                Flat(ctx, 0, 0, Each, h, RoadKit.Ink);
                Flat(ctx, 3, 0, Each - 6, h, RoadKit.Panel);
                Flat(ctx, 3, 0, Each - 6, 5, RoadKit.Gold);
            });
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                float x = Left + Each * i, cx = x + Each * .5f;
                lifts[i] = RoadCut.Part(bar, x, Top, Each, 110);
                lifts[i].usageHints = UsageHints.DynamicTransform;
                if (Signs[i] != null) RoadKit.Icon(lifts[i], Signs[i], cx - 29 - x, 17, 58);
                words[i] = RoadKit.Hard(RoadKit.Mid(bar, x, Top + 79, Each, Names[i], 20, RoadKit.Text, true));
                tags[i] = new RoadKit.Tag(bar, cx, Top - 5);
                RoadCut.Feels(bar, x, Top - 4, Each, 114, Ids[i], o => { on[k] = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () => Press((RoadPlace)k));
            }
            lockShop = RoadKit.Icon(lifts[(int)RoadPlace.Shop], "lock", Each * .5f + 6, 45, 32);

            road = RoadCut.Part(bar, 0, 0, 1280, 720, Road);
            for (int i = 0; i < 10; i++)
            {
                bool giant = Giant(i);
                float s = giant ? 27 : 23;
                faces[i] = RoadKit.Pic(bar, FoeArt(i), RoadX + Step1 * i - s * .5f, RoadY - s * .5f, s, s);
            }
            // Where he is: red in gold, as the button that goes there. Who waits there looks out of that one.
            here = RoadCut.Part(bar, 0, RoadY - 18, 36, 36, ctx =>
            {
                var mid = new Vector2(18, 18);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, 15, 40), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, 12.5f, 40), RoadKit.Gold);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, 7.5f, 40), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, 5.5f, 40), Design.Hex(0xe2503c));
            });
            here.usageHints = UsageHints.DynamicTransform;
            which = RoadKit.Hard(RoadKit.Mid(bar, RoadX - 20, Top + 77, 282, "", 17, RoadKit.Text, true));
            this.fight = new RoadGo(bar, 958, Top - 14, 304, 114, "road-go", () => { if (ready()) fight(); });

            var box = RoadKit.Frame(root, 1156, 14, 104, 46, plates: false, rim: 4);
            RoadKit.Icon(box, "gear", 10, 9, 27);
            var word = RoadKit.Say(box, 43, 11, "Menu", 19, RoadKit.Text, true);
            RoadCut.Feels(box, 0, 0, 104, 46, "road-menu", o => { word.style.color = o ? Color.white : RoadKit.Text; if (o) Sfx.Once("tap", 1.2f, .05f); }, menu);
            shown = Next;
            Say();
        }

        /// <summary>The next one on the road, from 0; 10: all are won, there is none.</summary>
        int Next => gains.Top ? 10 : gains.Next;

        /// <summary>He has just won: the road still shows fight `before` as the next one, and then goes on to the new one.</summary>
        public void Comes(int before)
        {
            shown = Mathf.Clamp(before, 0, 9);
            moves = .9f;
            Say();
        }

        /// <summary>Something is written here: the names of the places, how far he is.</summary>
        static bool Words(float x, float y) => y > 74 && (x > Left && x < Left + 5 * Each && Mathf.Abs((x - Left) % Each - Each * .5f) < 48 || x > RoadX + 60 && x < RoadX + 184);

        static void Flat(MeshGenerationContext ctx, float x, float y, float w, float h, Color c) => RoadCut.Fill(ctx, new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) }, c);

        /// <summary>Which place he is in: another page of the same screen has been opened.</summary>
        public RoadPlace At { get => at; set { at = value; Say(); } }

        /// <summary>To this place, as if it were pressed on the bar.</summary>
        public void Press(RoadPlace to)
        {
            if (!ready()) return;
            if (to == RoadPlace.Shop && !gains.Shops) { Sfx.Play("denied"); shake = 1; told = 2.6f; Say(); return; }
            if (to == at) return;
            Sfx.Play("page");
            go(to);
        }
        float told;

        /// <summary>What has changed is written anew: what he has, who goes, how far he is.</summary>
        public void Say()
        {
            lit.style.left = Left + Each * (int)at;
            for (int i = 0; i < 5; i++) words[i].style.color = i == (int)at ? RoadKit.Gold : !gains.Shops && i == (int)RoadPlace.Shop ? RoadKit.Dim : RoadKit.Text;
            // The three who go, the one in front first and biggest.
            var three = gains.Three();
            var on = lifts[(int)RoadPlace.Heroes];
            for (int i = 2; i >= 0; i--)
            {
                heads[i]?.RemoveFromHierarchy();
                heads[i] = i >= three.Length ? null : i == 0 ? RoadKit.Face(on, three[0].Kind, 33, 18, 58) : RoadKit.Face(on, three[i].Kind, i == 1 ? 66 : 13, i == 1 ? 21 : 22, 48);
            }
            bool rises = false, waits = false;
            foreach (var k in three) { rises |= gains.CanGive(k.Kind); waits |= gains.Waits(k.Kind); }
            tags[(int)RoadPlace.Heroes].Word = waits ? "New talent" : rises ? "Level up" : null;
            int some = gains.Shops ? gains.Goods.FindAll(k => gains.Eyed[k] == 0 && gains.Paper >= RoadKits.Of(k).ArmPrice).Count : 0;
            tags[(int)RoadPlace.Shop].Word = told > 0 ? "After 3 fights" : some > 1 ? $"{some} weapons" : some == 1 ? "New weapon" : null;
            tags[(int)RoadPlace.Tree].Word = gains.Open ? "New hero" : null;
            lockShop.style.display = gains.Shops ? DisplayStyle.None : DisplayStyle.Flex;
            if (moves <= 0) shown = Next;
            int next = shown;
            for (int i = 0; i < 10; i++)
            {
                // The two giants can be seen from afar.
                faces[i].style.display = Giant(i) && i != next ? DisplayStyle.Flex : DisplayStyle.None;
                faces[i].style.unityBackgroundImageTintColor = i > next ? new Color(.80f, .76f, .88f) : Color.white;
            }
            here.style.left = RoadX + Step1 * next - 18;
            here.style.display = next > 9 ? DisplayStyle.None : DisplayStyle.Flex;
            road.MarkDirtyRepaint();
            string climb = gains.Climb > 0 ? $"Climb {gains.Climb + 1}: " : "";
            which.text = next > 9 ? (climb == "" ? "All" : climb + "all") + " 10 won" : $"{climb}{(climb == "" ? "F" : "f")}ight {next + 1} of 10";
            if (gains.Top) fight.Say(0, $"Climb {gains.Climb + 2}", line: "Harder");
            else fight.Say(gains.Next, shrugged: RoadResist.Of(gains.Stop(gains.Next), gains.Team));
        }

        void Road(MeshGenerationContext ctx)
        {
            int next = shown, last = Mathf.Min(next, 9);
            Color won = Design.Hex(0x7ecb45), later = Design.Hex(0x8a6a4a);
            float X(int i) => RoadX + Step1 * i;
            RoadCut.Line(ctx, RoadKit.Ink, 9, new Vector2(X(0), RoadY), new Vector2(X(9), RoadY));
            if (last < 9) RoadCut.Line(ctx, later, 4, new Vector2(X(last), RoadY), new Vector2(X(9), RoadY));
            if (last > 0) RoadCut.Line(ctx, won, 4, new Vector2(X(0), RoadY), new Vector2(X(last), RoadY));
            for (int i = 0; i < 10; i++)
            {
                var c = new Vector2(X(i), RoadY);
                if (i == next) continue;
                bool big = Giant(i);
                float r = big ? 16.5f : 8;
                RoadCut.Fill(ctx, RoadCut.Circle(c, r, 40), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(c, r - 2.5f, 40), i < next || moves <= 0 && gains.Won > i ? big ? Design.Hex(0x4f8a35) : won : big ? Design.Hex(0x6d5c99) : later);
            }
        }

        /// <summary>The red button gives a hop: a press beside everything.</summary>
        public void Wink() => fight.Wink();

        /// <summary>Where the button's middle is, for what flies there.</summary>
        public static Vector2 Button => new Vector2(1110, Top + 43);

        /// <summary>He goes: the bar sinks away. `gone`: 0 to 1.</summary>
        public float Gone { set => bar.style.translate = new Translate(0, 140 * value); }

        public bool Seen { set => bar.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>Over what was opened since.</summary>
        public void Front() => bar.BringToFront();

        public void Step(float dt)
        {
            if (told > 0 && (told -= dt) <= 0) Say();
            if (moves > 0 && (moves -= dt) <= 0) { Say(); pop = 1; Sfx.Play("paper_land", 1.2f); }
            if (pop > 0)
            {
                pop = Mathf.Max(0, pop - dt * 2.4f);
                here.style.scale = new Scale(Vector3.one * (1 + .7f * Mathf.Sin(pop * Mathf.PI) * pop));
            }
            shake = Mathf.Max(0, shake - dt * 2.6f);
            for (int i = 0; i < 5; i++)
            {
                over[i] = Mathf.MoveTowards(over[i], on[i] && i != (int)at ? 1 : 0, dt * 9);
                float side = i == (int)RoadPlace.Shop && shake > 0 ? 5 * Mathf.Sin(shake * 22) * shake : 0;
                lifts[i].style.translate = new Translate(side, -4 * over[i]);
                if (i != (int)at && (i != (int)RoadPlace.Shop || gains.Shops)) words[i].style.color = Color.Lerp(RoadKit.Text, Color.white, over[i]);
            }
            fight.Step(dt);
        }
    }

    /// <summary>The big red button that goes to a fight: who waits there, and his head leaning out of it. Its number stands beside it, on the road of ten. The
    /// same one on every page, after a fight too.</summary>
    internal sealed class RoadGo : VisualElement
    {
        readonly VisualElement seen, board, head;
        readonly Label title, who;
        readonly float w, h;
        float over, down, wink;
        bool on;

        public RoadGo(VisualElement parent, float x, float y, float w, float h, string id, Action act)
        {
            (this.w, this.h) = (w, h);
            name = id;
            pickingMode = PickingMode.Position;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            seen = RoadCut.Part(this, 0, 0, w, h);
            seen.usageHints = UsageHints.DynamicTransform;
            board = RoadCut.Part(seen, 0, 0, w, h, Paint);
            head = RoadKit.Pic(seen, null, 10, h * .5f - 60, 118, 118);
            title = RoadKit.Hard(RoadKit.Say(seen, 134, h * .5f - 35, "", 42, Design.Hex(0xfff3dc), true), 3, Design.Hex(0x5e1420));
            who = RoadKit.Say(seen, 136, h * .5f + 11, "", 19, Design.Hex(0xffd9a0), true);
            RegisterCallback<PointerEnterEvent>(_ => { on = true; Sfx.Once("tap", 1.2f, .05f); });
            RegisterCallback<PointerLeaveEvent>(_ => on = false);
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; e.StopPropagation(); down = 1; act?.Invoke(); });
        }

        VisualElement plate;

        /// <summary>`fight`: counted from 0. `words`: instead of "Fight", as "Fight again"; `line`: instead of who waits there. `shrugged`: those of the three whom
        /// the big one there resists.</summary>
        public void Say(int fight, string words = null, string line = null, System.Collections.Generic.List<int> shrugged = null)
        {
            plate?.RemoveFromHierarchy();
            plate = shrugged == null || shrugged.Count == 0 ? null : RoadResist.Plate(seen, w * .5f + 20, -17, "resists", shrugged);
            title.text = words ?? "Fight";
            title.style.fontSize = words == null ? 44 : 31;
            title.style.top = h * .5f - (words == null ? 37 : 29);
            who.text = line ?? RoadDock.Foes[fight];
            var art = Art.Get(RoadDock.FoeArt(fight));
            head.style.backgroundImage = art != null ? new StyleBackground(art) : new StyleBackground(StyleKeyword.None);
            head.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            head.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            head.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            head.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
        }

        public void Wink() => wink = 1;

        public void Step(float dt)
        {
            float was = over + down;
            over = Mathf.MoveTowards(over, on ? 1 : 0, dt * 9);
            down = Mathf.Max(0, down - dt * 6);
            wink = Mathf.Max(0, wink - dt * 2.6f);
            float hop = Mathf.Abs(Mathf.Sin(wink * Mathf.PI * 2)) * wink;
            seen.style.translate = new Translate(0, 4 * down - 2 * over * (1 - down) - 9 * hop);
            head.style.scale = new Scale(Vector3.one * (1 + .06f * over));
            if (!Mathf.Approximately(was, over + down)) board.MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext ctx)
        {
            Color Of(int hex) => Color.Lerp(Design.Hex(hex), Color.white, .12f * over);
            void Flat(Color c, params float[] xy)
            {
                var pts = new Vector2[xy.Length / 2];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
                RoadCut.Fill(ctx, pts, c);
            }
            RoadCut.Fill(ctx, RoadCut.Box(-4, 6, w, h, 14), RoadKit.Shade);
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, 14), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(3, 3, w - 6, h - 6, 13), Of(0xeeb03e));
            Flat(Of(0xffe59c), 16, 3, w - 16, 3, w - 9, 9, 9, 9);
            Flat(Design.Hex(0xa8671d), 9, h - 9, w - 9, h - 9, w - 16, h - 3, 16, h - 3);
            RoadCut.Fill(ctx, RoadCut.Box(8, 8, w - 16, h - 16, 10), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(10.5f, 10.5f, w - 21, h - 21, 9), Of(0xcf3f2f));
            Flat(Of(0xde5540), w * .55f, 10.5f, w - 19.5f, 10.5f, w - 10.5f, 19.5f, w - 10.5f, h * .62f);
            Flat(Of(0xee7257), 19.5f, 10.5f, w - 19.5f, 10.5f, w - 12, 18, 12, 18);
            Flat(Design.Hex(0x8c2224), 12, h - 19.5f, w - 12, h - 19.5f, w - 19.5f, h - 10.5f, 19.5f, h - 10.5f);
        }
    }
}
