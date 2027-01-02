using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The five places between two fights.</summary>
    internal enum RoadPlace { Town, Heroes, Shop, Tree, Fights }

    /// <summary>
    /// What stays on every page between two fights, so that it has to be learned once. Along the top a thin strip (2026-12-25, evening, his "still very
    /// mobiley": the wooden bar of big signs along the foot was the tab bar of a phone): the five places in words, always in the same order, the one he is in
    /// lit; under one where something can be done now hangs a small label that says what; on the right the paper he has (RoadPaper) and the menu. At the lower
    /// right the banner that goes on to the next fight (RoadGo), over it how far he is on the road of ten, and beside it, everywhere but in the town, the way back (RoadBack, since 2027-01-02).
    /// "Recruit" is there only as long as somebody can still be recruited.
    /// </summary>
    internal sealed class RoadDock
    {
        /// <summary>The strip's lower edge: a page begins under it.</summary>
        public const float Foot = 49;
        // The last of the ten, a giant's, ends where the banner under it does.
        const float High = 46, RoadX = 1005, Step1 = 27, RoadY = 622;
        static readonly float[] X = { 12, 113, 231, 331, 457 }, Wide = { 101, 118, 100, 126, 95 };
        static readonly string[] Names = { "Town", "Heroes", "Shop", "Recruit", "Map" }, Ids = { "road-home", "road-heroes", "road-shop", "road-tree", "road-earlier" }, Signs = { "town", "heroes", "shop", "recruit", "fights" };
        /// <summary>What the monsters are called, by their kind (RoadKits.Foes).</summary>
        public static readonly string[] Foes = { "Sprouts", "Mosslings", "Raccoons", "Boar", "Thornheart", "Tadpoles", "Toads", "Lurkers", "Revenant", "Bogmother", "Stranger", "Penguins", "Mammoth" };
        /// <summary>Who waits in a fight, and his head. (Always asked of the fight itself, RoadGains.Stop: the same number is another fight in another climb.)</summary>
        public static string Foe(RoadStop stop) => RoadCrowd.Short(stop) ?? Foes[stop.Face];
        public static string FoeArt(RoadStop stop) => "ui_foe_" + (stop.Face + 1);
        public static bool Giant(RoadStop stop) => RoadKits.Foes[stop.Face].Boss;
        /// <summary>What kind of fight it is, where it is not one like the others: the one place that says it.</summary>
        public static string Kind(RoadStop stop) => stop.Around ? "From all sides" : stop.Fast ? "Fast" : null;

        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<RoadPlace> go;
        readonly VisualElement all, strip, foot, road, here;
        readonly VisualElement[] tabs = new VisualElement[5], marks = new VisualElement[5], feels = new VisualElement[5];
        readonly Label[] words = new Label[5];
        readonly RoadKit.Tag[] tags = new RoadKit.Tag[5];
        readonly float[] over = new float[5];
        readonly bool[] on = new bool[5];
        readonly RoadGo fight;
        readonly RoadTrail trail;
        readonly RoadBack back;
        readonly Label climb;
        RoadPlace at;
        float shake;
        // The road of ten shows this one as the next; after a won fight it is the one before for a moment (Comes).
        int shown;
        float moves, pop;

        /// <summary>`ready`: a press counts now. `go`: to another place (never to the one he is in). `fight`: on to the next one. `trail`: the way he has come, `back`: one page back on it.</summary>
        public RoadDock(VisualElement root, RoadGains gains, RoadPlace at, Func<bool> ready, Action<RoadPlace> go, Action fight, Action menu, RoadTrail trail, Action back)
        {
            (this.gains, this.at, this.ready, this.go, this.trail) = (gains, at, ready, go, trail);
            all = RoadCut.Part(root, 0, 0, 1280, 720);
            all.name = "road-dock";
            strip = Strip(all);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                tags[i] = new RoadKit.Tag(strip, X[i] + Wide[i] * .5f, High, true);
                tabs[i] = RoadCut.Part(strip, X[i], 0, Wide[i], Foot, ctx => Tab(ctx, k));
                tabs[i].usageHints = UsageHints.DynamicTransform;
                marks[i] = RoadKit.Mark(tabs[i], Signs[i], 17, 11.6f, 20, RoadKit.Dim);
                words[i] = RoadKit.Say(tabs[i], 45, 9.5f, Names[i], 20, RoadKit.Dim, true);
                feels[i] = RoadCut.Feels(strip, X[i], 0, Wide[i], Foot, Ids[i], o => { on[k] = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () => Press((RoadPlace)k));
            }
            climb = RoadKit.Right(strip, 900, 12, 190, "", 17, RoadKit.Dim);
            Corner(strip, "Menu", "road-menu", menu);

            foot = RoadCut.Part(all, 0, 0, 1280, 720);
            foot.usageHints = UsageHints.DynamicTransform;
            road = RoadCut.Part(foot, 0, 0, 1280, 720, Road);
            // Where he is: red in gold, as the banner that goes there.
            here = RoadCut.Part(foot, 0, RoadY - 14, 28, 28, ctx =>
            {
                RoadCut.Fill(ctx, Diamond(14, 14, 11.6f), RoadKit.Ink);
                RoadCut.Fill(ctx, Diamond(14, 14, 9.4f), RoadKit.Gold);
                RoadCut.Fill(ctx, Diamond(14, 14, 6.6f), RoadKit.Ink);
                RoadCut.Fill(ctx, Diamond(14, 14, 5.8f), Design.Hex(0xc8402f));
            });
            here.usageHints = UsageHints.DynamicTransform;
            this.fight = new RoadGo(foot, RoadGo.X, RoadGo.Y, "road-go", () => { if (ready()) fight(); });
            this.back = new RoadBack(foot, "road-return", back);
            shown = Next;
            Say();
        }

        /// <summary>The strip itself, empty. What lies on it between two words holds back a press meant for them.</summary>
        public static VisualElement Strip(VisualElement root)
        {
            var e = RoadCut.Part(root, 0, 0, 1280, Foot, ctx =>
            {
                RoadKit.Flat(ctx, 0, 0, 1280, High - 2, RoadKit.Panel);
                RoadKit.Flat(ctx, 0, High - 2, 1280, 2, RoadKit.Bronze);
                RoadKit.Flat(ctx, 0, High, 1280, 1.4f, RoadKit.Ink);
            });
            e.pickingMode = PickingMode.Position;
            e.usageHints = UsageHints.DynamicTransform;
            e.RegisterCallback<PointerDownEvent>(ev => ev.StopPropagation());
            return e;
        }

        /// <summary>The one word at the upper right of every page: "Menu", and "Pause" in a fight. `bare`: it stands on the picture itself, brighter.</summary>
        public static Label Corner(VisualElement on, string word, string id, Action act, bool bare = false)
        {
            Color rest = bare ? RoadKit.Text : RoadKit.Dim, lit = bare ? RoadKit.Gold : RoadKit.Text;
            var hold = RoadCut.Part(on, 1184, 0, 96, High);
            var l = RoadKit.Say(hold, 0, 9.5f, word, 20, rest, true, 72, TextAnchor.UpperRight);
            RoadCut.Feels(hold, 0, 0, 96, High, id, o => { l.style.color = o ? lit : rest; if (o) Sfx.Once("tap", 1.2f, .05f); }, act);
            return l;
        }

        void Tab(MeshGenerationContext ctx, int i)
        {
            // Only where he is has a ground of its own: under the pointer a word is brighter (Ink), or two places would look open.
            if (i != (int)at) return;
            RoadKit.Flat(ctx, 0, 0, Wide[i], High - 2, Design.Hex(0x332d40));
            RoadKit.Flat(ctx, 0, High - 3.4f, Wide[i], 3.4f, RoadKit.Gold);
        }

        static Vector2[] Diamond(float x, float y, float r) => new[] { new Vector2(x, y - r), new Vector2(x + r, y), new Vector2(x, y + r), new Vector2(x - r, y) };

        /// <summary>The next one on the road, from 0; 10: all are won, there is none.</summary>
        int Next => gains.Top ? 10 : gains.Next;

        /// <summary>He has just won: the road still shows fight `before` as the next one, and then goes on to the new one.</summary>
        public void Comes(int before)
        {
            shown = Mathf.Clamp(before, 0, 9);
            moves = .9f;
            Say();
        }

        /// <summary>The page lies one deeper than its place, as a hero's own page under all of them: the word that is lit leads back up there.</summary>
        public bool Deeper;

        /// <summary>Which place he is in: another page of the same screen has been opened.</summary>
        public RoadPlace At { get => at; set { at = value; Say(); } }

        /// <summary>To this place, as if its word were pressed.</summary>
        public void Press(RoadPlace to)
        {
            if (!ready()) return;
            if (to == RoadPlace.Shop && !gains.Shops) { Sfx.Play("denied"); shake = 1; told = 2.6f; Say(); return; }
            if (to == at && !Deeper || to == RoadPlace.Tree && !Recruits(gains)) return;
            Sfx.Play("page");
            go(to);
        }
        float told;

        // (A fresh viewer, 2027-01-02: "New hero" was still there after one had been taken, and nothing said how many there are.)
        static readonly string[] Joining = { null, "New hero", "2 new heroes", "3 new heroes", "4 new heroes", "5 new heroes", "6 new heroes", "7 new heroes" };
        /// <summary>The tree is in blossom: so many can join now.</summary>
        public static string NewHero(RoadGains gains) => Joining[Mathf.Min(gains.Blooms, Joining.Length - 1)];

        /// <summary>Somebody can still be recruited. Once all ten are here the tree is only a tree: no page of it, no word for it (2027-01-02, the designer had come to its empty page by a slip of the mouse).</summary>
        public static bool Recruits(RoadGains gains) => gains.Away.Count > 0;

        /// <summary>What has changed is written anew: what he has, who goes, how far he is, where it goes back to.</summary>
        public void Say()
        {
            back.Say(trail.Words);
            // "Map" moves up where "Recruit" was.
            bool recruits = Recruits(gains);
            const int tree = (int)RoadPlace.Tree, map = (int)RoadPlace.Fights;
            tabs[tree].style.display = feels[tree].style.display = recruits ? DisplayStyle.Flex : DisplayStyle.None;
            tabs[map].style.left = feels[map].style.left = X[recruits ? map : tree];
            for (int i = 0; i < 5; i++) { Ink(i); tabs[i].MarkDirtyRepaint(); }
            Sprite sign = Art.Get("ui_ln_" + (gains.Shops ? "shop" : "lock"));
            marks[(int)RoadPlace.Shop].style.backgroundImage = sign != null ? new StyleBackground(sign) : new StyleBackground(StyleKeyword.None);
            bool rises = false, waits = false;
            foreach (var k in gains.Three()) { rises |= gains.CanGive(k.Kind); waits |= gains.Waits(k.Kind); }
            // What a place has to offer is said on its tab as long as he is somewhere else: on the page itself the page says it.
            tags[(int)RoadPlace.Heroes].Word = at == RoadPlace.Heroes ? null : waits ? "New talent" : rises ? "Level up" : null;
            int some = gains.Shops ? gains.Goods.FindAll(gains.Unseen).Count : 0;
            tags[(int)RoadPlace.Shop].Word = told > 0 ? "After 3 fights" : at == RoadPlace.Shop ? null : some > 1 ? $"{some} weapons" : some == 1 ? "New weapon" : null;
            tags[(int)RoadPlace.Tree].Word = gains.Open && at != RoadPlace.Tree ? NewHero(gains) : null;
            // The label is pressed as its word is.
            for (int i = 0; i < 5; i++) feels[i].style.height = tags[i].Word != null ? High + RoadKit.Tag.High : Foot;
            if (moves <= 0) shown = Next;
            here.style.left = RoadX + Step1 * shown - 14;
            here.style.display = shown > 9 ? DisplayStyle.None : DisplayStyle.Flex;
            road.MarkDirtyRepaint();
            climb.text = RoadTry.On ? "All fights open" : gains.Climb > 0 ? $"Climb {gains.Climb + 1}" : "";
            var next = gains.Waiting;
            if (gains.Top) fight.Say(0, next, $"Climb {gains.Climb + 2}", RoadCrowd.Name(next) ?? "Harder");
            else fight.Say(gains.Next, next, shrugged: RoadResist.Of(next, gains.Team));
        }

        void Ink(int i)
        {
            bool open = i == (int)at, shut = i == (int)RoadPlace.Shop && !gains.Shops;
            float dark = shut ? .62f : 1;
            Color word = open ? RoadKit.Text : Color.Lerp(RoadKit.Dim, RoadKit.Text, shut ? 0 : over[i]), sign = open ? RoadKit.Gold : word;
            words[i].style.color = Color.Lerp(RoadKit.Panel, word, dark);
            marks[i].style.unityBackgroundImageTintColor = Color.Lerp(RoadKit.Panel, sign, dark);
        }

        void Road(MeshGenerationContext ctx)
        {
            int next = shown, last = Mathf.Min(next, 9);
            Color won = Design.Hex(0xa5c46c), later = Design.Hex(0x7a6f80);
            float X(int i) => RoadX + Step1 * i;
            RoadKit.Flat(ctx, X(0), RoadY - 3, X(9) - X(0), 6, RoadKit.Ink);
            if (last < 9) RoadKit.Flat(ctx, X(last), RoadY - 1.2f, X(9) - X(last), 2.4f, later);
            if (last > 0) RoadKit.Flat(ctx, X(0), RoadY - 1.2f, X(last) - X(0), 2.4f, won);
            for (int i = 0; i < 10; i++)
            {
                if (i == next) continue;
                // The giants can be seen from afar.
                float r = Giant(gains.Stop(i)) ? 9.5f : 5.4f;
                RoadCut.Fill(ctx, Diamond(X(i), RoadY, r + 2.6f), RoadKit.Ink);
                RoadCut.Fill(ctx, Diamond(X(i), RoadY, r), i < next || moves <= 0 && gains.Won > i ? won : later);
            }
        }

        /// <summary>The banner gives a hop: a press beside everything.</summary>
        public void Wink() => fight.Wink();

        /// <summary>He goes: the strip leaves upward, the banner downward. `gone`: 0 to 1.</summary>
        public float Gone { set { strip.style.translate = new Translate(0, -90 * value); foot.style.translate = new Translate(0, 140 * value); } }

        /// <summary>The banner, the way back, the road of ten and the labels under the strip are there: the end of a climb has a banner of its own in the same corner.</summary>
        public bool Banner
        {
            set
            {
                foot.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                foreach (var t in tags) t.style.visibility = value ? Visibility.Visible : Visibility.Hidden;
            }
        }

        /// <summary>Something is asked on the page: no label hangs into the question, and nothing else calls.</summary>
        public bool Hush { set { foreach (var t in tags) t.style.visibility = value ? Visibility.Hidden : Visibility.Visible; } }

        public void Step(float dt)
        {
            if (told > 0 && (told -= dt) <= 0) Say();
            if (moves > 0 && (moves -= dt) <= 0) { Say(); pop = 1; Sfx.Play("paper_land", 1.2f); }
            if (pop > 0)
            {
                pop = Mathf.Max(0, pop - dt * 2.4f);
                here.style.scale = new Scale(Vector3.one * (1 + .7f * Mathf.Sin(pop * Mathf.PI) * pop));
            }
            if (shake > 0)
            {
                shake = Mathf.Max(0, shake - dt * 2.6f);
                tabs[(int)RoadPlace.Shop].style.translate = new Translate(5 * Mathf.Sin(shake * 22) * shake, 0);
            }
            for (int i = 0; i < 5; i++)
            {
                float to = on[i] && i != (int)at ? 1 : 0;
                if (over[i] == to) continue;
                over[i] = Mathf.MoveTowards(over[i], to, dt * 11);
                Ink(i);
            }
            fight.Step(dt);
        }
    }

    /// <summary>The banner that goes to a fight, flat and dark red, the only red thing there is: its number, what kind of fight it is or who waits there, and his head.
    /// The same one in the same place on every page; on the boards after a fight and after a climb it lies at their lower right.</summary>
    internal sealed class RoadGo : VisualElement
    {
        public const float X = 996, Y = 640, W = 264, H = 64;
        const float Field = 72;
        readonly VisualElement seen, board, head;
        readonly Label title, who;
        readonly VisualElement dull;
        float over, down, wink;
        bool on;

        public RoadGo(VisualElement parent, float x, float y, string id, Action act)
        {
            name = id;
            pickingMode = PickingMode.Position;
            Ui.Place(this, x, y);
            Ui.Size(this, W, H);
            parent.Add(this);
            seen = RoadCut.Part(this, 0, 0, W, H);
            seen.usageHints = UsageHints.DynamicTransform;
            board = RoadCut.Part(seen, 0, 0, W, H, Paint);
            head = RoadKit.Pic(seen, null, 13, 7, 50, 50);
            title = RoadKit.Name(seen, Field + 14, 3.6f, "", 29, Design.Hex(0xf6e6cf));
            who = RoadKit.Say(seen, Field + 15, 37, "", 17, Design.Hex(0xf0c9a0));
            dull = RoadCut.Part(seen, W - 78, 0, 72, H);
            RegisterCallback<PointerEnterEvent>(_ => { on = true; Sfx.Once("tap", 1.2f, .05f); });
            RegisterCallback<PointerLeaveEvent>(_ => on = false);
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; e.StopPropagation(); down = 1; act?.Invoke(); });
        }

        /// <summary>`fight`: counted from 0, and `stop` that fight itself. `words`: instead of "Fight 5", as "Climb 2"; `line`: instead of what the crowd there is called, what kind
        /// of fight it is, or who waits there if it is one like the others (his head says that too). `shrugged`: those of the three whom
        /// the big one there resists; they stand at its right end.</summary>
        public void Say(int fight, RoadStop stop, string words = null, string line = null, List<int> shrugged = null)
        {
            title.text = words ?? $"Fight {fight + 1}";
            who.text = line ?? RoadCrowd.Name(stop) ?? RoadDock.Kind(stop) ?? RoadDock.Foe(stop);
            dull.Clear();
            if (shrugged != null && shrugged.Count > 0)
            {
                RoadKit.Mid(dull, 0, 7, 72, "Resists", 16, Design.Hex(0xf0c9a0));
                RoadResist.Faces(RoadKit.Row(dull, 0, 28, 72, 30), shrugged, 30, 0);
            }
            var art = Art.Get(RoadDock.FoeArt(stop));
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
            over = Mathf.MoveTowards(over, on ? 1 : 0, dt * 11);
            down = Mathf.Max(0, down - dt * 6);
            if (wink > 0 || was != over + down)
            {
                wink = Mathf.Max(0, wink - dt * 2.6f);
                seen.style.translate = new Translate(0, 1.5f * Mathf.Clamp01(down * 2) - 7 * Mathf.Abs(Mathf.Sin(wink * Mathf.PI * 2)) * wink);
            }
            if (was != over + down) board.MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext ctx)
        {
            float press = Mathf.Clamp01(down * 2);
            Color red = Color.Lerp(Color.Lerp(Design.Hex(0x8a2a22), Design.Hex(0xa5352a), over), Design.Hex(0x70201c), press);
            const float line = 1.6f, rim = 2, i = line + rim, j = i + 1.2f;
            RoadCut.Fill(ctx, RoadCut.Box(0, 0, W, H, 6), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(line, line, W - 2 * line, H - 2 * line, 5.2f), Color.Lerp(RoadKit.Lit, RoadKit.Gold, over));
            RoadCut.Fill(ctx, RoadCut.Box(i, i, W - 2 * i, H - 2 * i, 4.2f), RoadKit.Ink);
            RoadCut.Fill(ctx, RoadCut.Box(j, j, W - 2 * j, H - 2 * j, 3.6f), red);
            RoadKit.Flat(ctx, j + 4, j, W - 2 * j - 8, 1.4f, Color.Lerp(Design.Hex(0xb5493a), Design.Hex(0xd0614d), over));
            // Where his head stands.
            RoadKit.Fill(ctx, Color.Lerp(Design.Hex(0x5e1a18), Design.Hex(0x6e201c), over), j + 3.6f, j, Field, j, Field, H - j, j + 3.6f, H - j, j, H - j - 3.6f, j, j + 3.6f);
        }
    }
}
