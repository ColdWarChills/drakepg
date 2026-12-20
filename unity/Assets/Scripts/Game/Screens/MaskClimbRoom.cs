using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    /// <summary>
    /// Between climbs: the foot of the tower, on the climb's paper, brushed in round the hero as he arrives. The six masks
    /// stand on their own stands about the square (a mask not won yet is a pencil drawing with who gives it); the three
    /// worn float by the hero, where the all-around fight has them. Click a stand or a worn mask for its card (its four
    /// levels, Wear or Take off); the mask flies over. The tower carries the three climbs as banners: pick one and the
    /// place takes its ink; its door starts the climb once three masks are worn. Esc: the card shut, then the title.
    /// Stage and paper: Fx/MaskClimbRoomPaper.cs; the masks: Fx/MaskClimbRoomMasks.cs.
    /// </summary>
    public sealed partial class MaskClimbRoom : GameScreen
    {
        static readonly Color Cream = Design.Hex(0xfff4dc), Graphite = new Color(.36f, .34f, .33f);
        const int Kinds = MaskClimb.Kinds;
        static ClimbProgress P => ClimbStore.Progress;

        int tier;
        readonly List<int> worn = new List<int>();
        int shown = -1, hover = -1;
        float brushAt = 999;
        Figure hero;
        SpriteRenderer heroShadow;

        // Words and hit areas on the place.
        readonly Label[] standNames = new Label[Kinds], standNotes = new Label[Kinds];
        readonly VisualElement[] standHits = new VisualElement[Kinds], wornHits = new VisualElement[3];
        readonly Banner[] banners = new Banner[3];
        readonly float[] bannerAlpha = { 1, 1, 1 };
        ClimbBox plaque;
        Label plaqueWord, plaqueNote, titleWord, testLink;
        VisualElement plaqueRoot, card;
        float plaqueNudge;

        public override void Enter()
        {
            // The climb's payoff pictures are drawn on a worker while the room is up, so the climb opens with them done.
            MaskClimbScreen.PreparePictures();
            ClimbMusic.Prepare();
            var last = ClimbStore.LastSetup;
            tier = Mathf.Clamp(last.Tier, 1, P.Open);
            worn.AddRange(last.Worn);
            MaskClimbScreen.RingOnScreen(out heroFeet, out heroHeight, out wornAt, out wornSide);
            // A click on bare ground puts the card away.
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear, blocksClicks: true);
            Click(ground, CloseCard);
            MakeSheet();
            MakeHero();
            MakeStands();
            StandWords();
            Tower();
            Corners();
            MakeGrowth();
            MakeRoomLesson();
            Refresh();
        }

        void MakeHero()
        {
            var (fig, _) = MaskClimbScreen.ClimbHero(World, OpeningRun.NewMage(), heroFeet.x, MaskClimbScreen.FigureLight);
            hero = fig;
            float top = Mathf.Max(1, hero.TopY);
            // The fight sizes him to 221 stage px and shows him at the all-around view's zoom.
            hero.SetScale(Mathf.Min(1, 221 / top) * heroHeight / 221);
            hero.SetFeet(heroFeet.x, heroFeet.y);
            heroShadow = Fx.Image(World, Fx.Tex.Soft, heroFeet.x, heroFeet.y - 2, 0x000000, .4f, 1, false, Design.Depth(heroFeet.y) - 40);
            Stretch(heroShadow, 110, 22);
        }

        void Click(VisualElement target, Action action)
        {
            target.pickingMode = PickingMode.Position;
            target.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                // Once the room is on its way out (the door or the title), clicks wait for the next screen.
                if (InputEnabled) action();
            });
        }

        static Label Words(VisualElement parent, float x, float y, string text, float size, Color color, bool bold, float ax, float ay, float wrap = 0)
        {
            var l = Ui.Text(parent, x, y, text, size, color, bold, ax, ay, wrap);
            l.style.unityTextOutlineWidth = Mathf.Clamp(size / 70f, .1f, .25f);
            l.style.unityTextOutlineColor = Cream;
            return l;
        }

        // --- The stands' words and hit areas ---

        void StandWords()
        {
            for (int k = 0; k < Kinds; k++)
            {
                int kind = k;
                var s = stands[k];
                float top = s.Top.y - s.Side * .62f;
                var hit = standHits[k] = Ui.Rect(Root, s.Feet.x - 46 * s.Scale, top, 92 * s.Scale, s.Feet.y + 6 - top, Color.clear);
                hit.name = "room-stand-" + k;
                hit.RegisterCallback<PointerEnterEvent>(_ => hover = kind);
                hit.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == kind) hover = -1; });
                Click(hit, () => OpenCard(kind));
                var name = standNames[k] = Words(Root, s.Top.x, top - 4, Names[k], 18, Design.Hex(Darks[k]), true, .5f, 1);
                Fonts.Heavy(name);
                standNotes[k] = Words(Root, s.Feet.x, s.Feet.y + 7, "", 15, Graphite, true, .5f, 0);
            }
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                float side = wornSide * 1.15f;
                var hit = wornHits[i] = Ui.Rect(Root, wornAt[i].x - side * .5f, wornAt[i].y - side * .5f, side, side, Color.clear);
                hit.name = "room-worn-" + i;
                hit.RegisterCallback<PointerEnterEvent>(_ => { if (slot < worn.Count) hover = worn[slot]; });
                hit.RegisterCallback<PointerLeaveEvent>(_ => { if (slot < worn.Count && hover == worn[slot]) hover = -1; });
                Click(hit, () => { if (slot < worn.Count) OpenCard(worn[slot]); });
            }
        }

        // --- The tower: three banners for the three climbs, and its door ---

        /// <summary>A climb's banner on its pole out from the tower: drawn cloth, its words, a slow sway.</summary>
        sealed class Banner : VisualElement
        {
            public Color Fill, Line;
            public float LineWidth = 2;
            public bool Dashed;
            public readonly Label Numeral, Boss, Note;
            public const float W = 210, H = 76;

            readonly float x;

            public Banner(VisualElement parent, float x, float y, int t)
            {
                this.x = x;
                pickingMode = PickingMode.Position;
                Ui.Place(this, x, y);
                Ui.Size(this, W, H + 12);
                style.transformOrigin = new TransformOrigin(Length.Percent(60), 0);
                parent.Add(this);
                generateVisualContent += Draw;
                Numeral = Ui.Text(this, 24, 42, t == 1 ? "I" : t == 2 ? "II" : "III", 26, Cream, false, .5f, .5f);
                Fonts.Title(Numeral);
                Boss = Ui.Text(this, 122, 32, ClimbStore.BossName(t), 18, Cream, false, .5f, .5f);
                Fonts.Title(Boss);
                Note = Ui.Text(this, 122, 58, "", 13, Cream, true, .5f, .5f);
            }

            public void Set(Color fill, Color line, float width, bool dashed)
            {
                if (fill.Equals(Fill) && line.Equals(Line) && width == LineWidth && dashed == Dashed) return;
                Fill = fill; Line = line; LineWidth = width; Dashed = dashed;
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                // The pole, out to the tower's wall on the right.
                p.strokeColor = Line.a > 0 ? new Color(Line.r, Line.g, Line.b, Mathf.Max(.5f, Line.a)) : Graphite;
                p.lineWidth = 3;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(-6, 6));
                p.LineTo(new Vector2(TowerLeft - x + 14, 6));
                p.Stroke();
                // The cloth, a swallowtail at the foot.
                void Cloth()
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(4, 8));
                    p.LineTo(new Vector2(W - 4, 8));
                    p.LineTo(new Vector2(W - 4, H + 10));
                    p.LineTo(new Vector2(W * .5f, H - 4));
                    p.LineTo(new Vector2(4, H + 10));
                    p.ClosePath();
                }
                if (Fill.a > 0) { p.fillColor = Fill; Cloth(); p.Fill(); }
                if (LineWidth > 0 && Line.a > 0)
                {
                    p.strokeColor = Line;
                    p.lineWidth = LineWidth;
                    p.lineJoin = LineJoin.Round;
                    Cloth();
                    p.Stroke();
                }
            }
        }

        // Climb 1 lowest, climb 3 highest, each a step nearer the tower: its three levels.
        static readonly float[] BannerTop = { 206, 116, 26 }, BannerX = { 790, 797, 804 };

        void Tower()
        {
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                var b = banners[i] = new Banner(Root, BannerX[i], BannerTop[i], t);
                b.name = "room-climb-" + t;
                Click(b, () => PickClimb(t));
            }
            // The door: a sign on its steps, and the door itself takes a click.
            var door = Ui.Rect(Root, Door.x, Door.y, Door.width, Door.height, Color.clear);
            door.name = "room-door";
            Click(door, Climb);
            plaqueRoot = Ui.Rect(Root, Door.center.x - 82, 297, 164, 54, Color.clear);
            plaqueRoot.name = "room-climb";
            plaque = new ClimbBox(plaqueRoot, 0, 0, 164, 54, 10);
            plaqueWord = Ui.Text(plaqueRoot, 82, 26, "Climb", 30, Cream, false, .5f, .5f);
            Fonts.Title(plaqueWord);
            plaqueNote = Words(Root, Door.center.x, 360, "", 15, Graphite, true, .5f, 0);
            Click(plaqueRoot, Climb);
            plaqueRoot.RegisterCallback<PointerEnterEvent>(_ => plaqueHover = true);
            plaqueRoot.RegisterCallback<PointerLeaveEvent>(_ => plaqueHover = false);
        }

        bool plaqueHover;

        void Corners()
        {
            var title = Ui.Rect(Root, 20, 18, 88, 34, Color.clear);
            title.name = "room-title";
            var box = new ClimbBox(title, 0, 0, 88, 34, 8);
            box.name = "box";
            titleWord = Ui.Text(title, 44, 17, "Title", 17, Graphite, true, .5f, .5f);
            Click(title, ToTitle);
            // Under the Title button: the front-left corner is Fang's stand and its note.
            // A test link: the editor and a build started with -dev only (ClimbDev).
            if (!ClimbDev.On) return;
            testLink = Ui.Text(Root, 22, 72, "Open everything (test)", 13, Graphite, false, 0, .5f);
            testLink.name = "room-open-all";
            testLink.style.opacity = .6f;
            Click(testLink, () => { Sfx.Play("click"); OpenAll(); });
            // Climb 1's depths 2 to 4 open on this progress file, so its armoured monsters can be met without winning first.
            depthLink = Ui.Text(Root, 22, 92, "Open depths 2-4 (test)", 13, Graphite, false, 0, .5f);
            depthLink.name = "room-open-depths";
            depthLink.style.opacity = .6f;
            Click(depthLink, () => { Sfx.Play("click"); OpenDepths(); });
        }

        Label depthLink;

        /// <summary>The test link: climb 1 can start at depths 1 to 4 (its depth picker shows by its banner).</summary>
        public void OpenDepths()
        {
            ClimbStore.OpenDepths(1, 4);
            Refresh();
        }

        /// <summary>The words that wear the climb's ink follow it when another climb is picked.</summary>
        void InkWords()
        {
            var ink = inkNow.Ink;
            titleWord.style.color = ink;
            (titleWord.parent.Q("box") as ClimbBox)?.Set(new Color(Cream.r, Cream.g, Cream.b, .85f), new Color(ink.r, ink.g, ink.b, .7f), 1.5f);
            if (testLink != null) testLink.style.color = ink;
            if (depthLink != null) depthLink.style.color = ink;
            for (int k = 0; k < Kinds; k++) standNotes[k].style.color = Color.Lerp(ink, Graphite, .35f);
            plaqueNote.style.color = ink;
            PaintPlaque();
            if (inkBox != null) RefreshInk();
        }

        // --- What is picked and worn ---

        void PickClimb(int t)
        {
            if (t > P.Open) { Sfx.Play("denied"); Nudge(banners[t - 1]); return; }
            if (t == tier) return;
            tier = t;
            Sfx.Play("click");
            InkTo(t);
            Refresh();
        }

        public void Toggle(int kind)
        {
            if (!P.Owns(kind)) { Sfx.Play("denied"); return; }
            if (worn.Contains(kind)) worn.Remove(kind);
            else if (worn.Count < 3) worn.Add(kind);
            else
            {
                // A fourth is refused: the worn three shake and the card's button says why.
                Sfx.Play("denied");
                foreach (int k in worn) { figs[k].Pop = 0; figs[k].PopSpeed = -2.5f; }
                if (card != null) Nudge(card);
                return;
            }
            Sfx.Play("swish", 1.1f);
            Retarget();
            Refresh();
        }

        void ToTitle()
        {
            if (!InputEnabled) return;
            Sfx.Play("click");
            InputEnabled = false;
            GameRoot.I.Go(new MaskClimbTitle());
        }

        void Climb()
        {
            if (!InputEnabled) return;
            var setup = ClimbStore.Lessoned(P.Setup(tier, worn.ToArray(), DepthPicked(tier)));
            if (worn.Count != 3 || !P.Allowed(setup)) { Sfx.Play("denied"); plaqueNudge = 1; return; }
            ClimbStore.Remember(setup);
            Sfx.Play("swish");
            InputEnabled = false;
            GameRoot.I.Go(new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup)));
        }

        static void Nudge(VisualElement e)
        {
            Anim.Float(0, 1, .3f, u => e.style.translate = new Translate(Mathf.Sin(u * Mathf.PI * 6) * 6 * (1 - u), 0), Ease.Linear);
        }

        void Refresh()
        {
            if (tier > P.Open) tier = P.Open;
            if (worn.RemoveAll(k => !P.Owns(k)) > 0) Retarget();
            for (int k = 0; k < Kinds; k++)
            {
                bool owned = P.Owns(k), on = worn.Contains(k);
                int price = P.MaskPrice(k);
                standNotes[k].text = owned ? "" : PrizeTier(k) > 0 ? "Beat " + ClimbStore.BossName(PrizeTier(k)) : price > 0 ? $"Buy · {price} ink" : "Not won yet";
                standNames[k].text = on ? Names[k] + "  ·  worn" : Names[k];
            }
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                var b = banners[i];
                bool open = t <= P.Open, on = t == tier;
                var inks = MaskClimbScreen.InksOf(t);
                if (!open)
                {
                    b.Set(Color.clear, Graphite, 1.6f, true);
                    b.Boss.text = ClimbStore.BossName(t);
                    b.Note.text = "Beat " + ClimbStore.BossName(t - 1);
                    foreach (var l in new[] { b.Numeral, b.Boss, b.Note }) l.style.color = Graphite;
                    bannerAlpha[i] = .8f;
                }
                else
                {
                    b.Set(inks.Accent, on ? inks.Ink : new Color(inks.Ink.r, inks.Ink.g, inks.Ink.b, .45f), on ? 3.5f : 1.5f, false);
                    b.Note.text = WonNote(i);
                    foreach (var l in new[] { b.Numeral, b.Boss, b.Note }) l.style.color = Cream;
                    bannerAlpha[i] = on ? 1 : .82f;
                }
                b.style.scale = new Scale(Vector3.one * (on ? 1.06f : 1));
            }
            int missing = 3 - worn.Count;
            plaqueNote.text = missing > 0 ? (missing == 1 ? "Wear 1 more mask" : $"Wear {missing} more masks") : "";
            PaintPlaque();
            RefreshInk();
            RefreshSteppers();
            if (card != null) ShowCard(shown);
        }

        void PaintPlaque()
        {
            if (plaque == null) return;
            bool ready = worn.Count == 3;
            var ink = inkNow.Ink;
            var fill = ready ? (plaqueHover ? Color.Lerp(inkNow.Accent, Color.black, .2f) : inkNow.Accent) : new Color(Cream.r, Cream.g, Cream.b, .7f);
            plaque.Set(fill, ready ? ink : Graphite, ready ? 2.5f : 1.5f);
            plaqueWord.style.color = ready ? Cream : new Color(Graphite.r, Graphite.g, Graphite.b, .6f);
        }

        /// <summary>The climb whose first win gives this mask (the starters: 0).</summary>
        static int PrizeTier(int kind) => Array.IndexOf(ClimbBook.Prize, kind) + 1;

        // --- The inspect card ---

        void CloseCard()
        {
            card?.RemoveFromHierarchy();
            card = null;
            shown = -1;
        }

        /// <summary>A click on a stand, a worn mask or the camp: its card, with a page turn when it is a new one.</summary>
        void OpenCard(int kind)
        {
            if (kind != shown) Sfx.Once("page");
            ShowCard(kind);
        }

        void ShowCard(int kind)
        {
            card?.RemoveFromHierarchy();
            card = null;
            shown = kind;
            if (kind == CampCard) { ShowCamp(); return; }
            if (kind < 0) return;
            bool owned = P.Owns(kind), on = worn.Contains(kind);
            int price = P.MaskPrice(kind);
            float mastery = MasteryHeight(kind);
            const float W = 400, Pad = 22, WordsW = 300;
            float y = 150;
            var tops = new float[4];
            for (int i = 0; i < 4; i++)
            {
                tops[i] = y;
                int lines = Mathf.CeilToInt(ClimbBook.LevelWords[kind, i].Length / 44f);
                y += 24 + lines * 18 + 10;
            }
            float h = y + mastery + (owned || price > 0 ? 62 : 8);
            Vector2 at = on ? wornAt[worn.IndexOf(kind)] : stands[kind].Top;
            // Never over the hero and his three masks: a card from the right of him goes right of that band, any
            // other left of it (over its own group, which the card's picture stands in for).
            float leftmost = Mathf.Min(wornAt[0].x, Mathf.Min(wornAt[1].x, wornAt[2].x));
            float rightmost = Mathf.Max(wornAt[0].x, Mathf.Max(wornAt[1].x, wornAt[2].x));
            float left = at.x > heroFeet.x + 1 ? rightmost + wornSide * .5f + 18 : leftmost - wornSide * .5f - 18 - W;
            left = Mathf.Clamp(left, 14, 1280 - W - 14);
            float top = Mathf.Clamp(at.y - 90, 14, 720 - h - 14);
            card = Ui.Rect(Root, left, top, W, h, Color.clear);
            card.name = "room-card";
            card.pickingMode = PickingMode.Position;
            card.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            var ink = inkNow.Ink;
            new ClimbBox(card, 5, 6, W, h, 14).Set(new Color(ink.r, ink.g, ink.b, .16f), Color.clear, 0);
            new ClimbBox(card, 0, 0, W, h, 14).Set(Cream, new Color(ink.r, ink.g, ink.b, .8f), 2);
            var face = new ClimbMask(card, 62, 60, 86, kind);
            if (!owned) face.style.opacity = .35f;
            var name = Ui.Text(card, 116, 44, Names[kind], 32, Design.Hex(Darks[kind]), false, 0, .5f);
            Fonts.Title(name);
            string state = !owned ? (PrizeTier(kind) > 0 ? "Beat " + ClimbStore.BossName(PrizeTier(kind)) + " to win it" : price > 0 ? "Buy it with ink" : "Not won in a climb yet")
                : on ? (worn.IndexOf(kind) == 0 ? "Worn  ·  first, it opens the row" : "Worn")
                : "On its stand";
            Ui.Text(card, 117, 80, state, 15, owned ? ink : Graphite, true, 0, .5f);
            // What it is for: its job and its best group size, two small badges and one plain line.
            // The job's glyph (shield, blade, spark) leads its badge, as on the fight's chips.
            var job = new ClimbBox(card, Pad, 106, 92, 22, 7);
            job.Set(Design.Hex(MaskClimbScreen.JobTint(MaskClimb.JobOf[kind]), owned ? 1 : .5f), Color.clear, 0);
            var glyph = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(glyph, 4, 2);
            Ui.Size(glyph, 18, 18);
            glyph.style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(ClimbGlyphs.JobGlyph(MaskClimb.JobOf[kind])));
            glyph.style.unityBackgroundImageTintColor = Cream;
            job.Add(glyph);
            Fonts.Heavy(Ui.Text(job, 56, 11, ClimbBook.JobName(MaskClimb.JobOf[kind]), 13, Cream, true, .5f, .5f));
            var best = new ClimbBox(card, Pad + 100, 106, 40, 22, 7);
            best.Set(Color.clear, new Color(ink.r, ink.g, ink.b, owned ? .8f : .4f), 1.5f);
            Fonts.Heavy(Ui.Text(best, 20, 11, "x" + MaskClimb.BestOf[kind], 13, ink, true, .5f, .5f));
            Ui.Text(card, Pad + 150, 117, ClimbBook.BestWords(kind), 14, Color.Lerp(ink, Graphite, .3f), false, 0, .5f, W - Pad - 164);
            for (int i = 0; i < 4; i++)
            {
                var badge = new ClimbBox(card, Pad, tops[i] + 1, 34, 20, 6);
                badge.Set(Design.Hex(Darks[kind], owned ? 1 : .45f), Color.clear, 0);
                Ui.Text(badge, 17, 10, "Lv " + (i + 1), 12, Cream, true, .5f, .5f);
                Ui.Text(card, 66, tops[i], ClimbBook.LevelNames[kind, i], 17, ink, true, 0, 0);
                Ui.Text(card, 66, tops[i] + 22, ClimbBook.LevelWords[kind, i], 14, Color.Lerp(ink, Graphite, .45f), false, 0, 0, WordsW);
            }
            if (owned) MasteryRows(card, kind, y, W);
            if (!owned && price > 0)
                PriceButton(card, W * .5f - 100, h - 54, 200, 40, price, Design.Hex(Darks[kind]), "Buy", "room-card-buy", () => ClimbStore.BuyMask(kind));
            if (owned)
            {
                bool full = !on && worn.Count >= 3;
                var button = Ui.Rect(card, W * .5f - 100, h - 54, 200, 40, Color.clear);
                button.name = "room-card-action";
                var box = new ClimbBox(button, 0, 0, 200, 40, 9);
                var dark = Design.Hex(Darks[kind]);
                box.Set(full ? new Color(Cream.r, Cream.g, Cream.b, 0) : dark, full ? Graphite : ink, full ? 1.5f : 2);
                var word = Ui.Text(button, 100, 20, on ? "Take off" : full ? "Take one off first" : "Wear", full ? 15 : 19, full ? Graphite : Cream, true, .5f, .5f);
                Click(button, () => Toggle(kind));
                button.RegisterCallback<PointerEnterEvent>(_ => { if (!full) box.Set(Color.Lerp(dark, Color.black, .25f), ink, 2); });
                button.RegisterCallback<PointerLeaveEvent>(_ => { if (!full) box.Set(dark, ink, 2); });
            }
        }

        // --- Every frame ---

        float StandDue(int k)
        {
            if (!brushed) return 999;
            float d = (stands[k].Feet - heroFeet).magnitude;
            return brushAt + .35f + d / 900f;
        }

        float HeroDue => brushed ? brushAt + .12f : 999;
        float TowerDue => brushed ? brushAt + 1.0f : 999;

        public override void Tick(float dt)
        {
            StepSheet(dt);
            if (stands[0] == null) return;
            StepMasks(dt);
            StepWords(dt);
            StepCamp(dt);
            StepRoomLesson(dt);
            if (!InputEnabled) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (card != null) CloseCard();
                else ToTitle();
            }
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Climb();
        }

        void StepWords(float dt)
        {
            for (int k = 0; k < Kinds; k++)
            {
                var s = stands[k];
                standNames[k].style.opacity = s.Hover * s.Shown;
                standNotes[k].style.opacity = s.Shown;
            }
            float tower = Mathf.Clamp01((clock - TowerDue) / .4f);
            for (int i = 0; i < 3; i++)
            {
                var b = banners[i];
                float a = Mathf.Clamp01((clock - TowerDue - .12f * (2 - i)) / .4f);
                b.style.visibility = a > 0 ? Visibility.Visible : Visibility.Hidden;
                b.style.rotate = new Rotate(new Angle(Mathf.Sin(clock * 1.1f + i * 1.9f) * 1.3f, AngleUnit.Degree));
                b.style.opacity = a * bannerAlpha[i];
                steppers[i].style.opacity = a;
            }
            float door = Mathf.Clamp01((clock - TowerDue - .3f) / .4f);
            plaqueRoot.style.opacity = door;
            plaqueNote.style.opacity = door;
            plaqueNudge = Mathf.MoveTowards(plaqueNudge, 0, dt * 3.5f);
            plaqueRoot.style.translate = new Translate(Mathf.Sin(plaqueNudge * 30) * 6 * plaqueNudge, 0);
            if (plaqueHover != lastPlaqueHover) { lastPlaqueHover = plaqueHover; PaintPlaque(); }
            if (inkT >= 1 && !inked) { inked = true; InkWords(); }
            heroShadow.color = new Color(inkNow.Ink.r, inkNow.Ink.g, inkNow.Ink.b, .4f * Mathf.Clamp01((clock - HeroDue) / .3f));
        }

        bool lastPlaqueHover, inked;

        /// <summary>Brush the place in round the hero: him, the square, each stand outward, then the tower.</summary>
        void BrushIn()
        {
            ClearSheet();
            brushAt = clock;
            var c = new Vector2(heroFeet.x, heroFeet.y - 95);
            Bloom(c, 205, .7f, 26, 0);
            Add(0, heroFeet + new Vector2(0, -20), 170, 120, 0, 0, .15f, 1);
            // The square in front of him, in long sweeps.
            Sweep(new Vector2(470, 398), new Vector2(830, 410), 90, .22f, .32f);
            Sweep(new Vector2(840, 470), new Vector2(430, 480), 120, .32f, .36f);
            Sweep(new Vector2(500, 560), new Vector2(790, 540), 100, .45f, .3f);
            Sweep(new Vector2(230, 500), new Vector2(440, 430), 90, .4f, .3f);
            Sweep(new Vector2(780, 600), new Vector2(1020, 520), 100, .5f, .3f);
            for (int k = 0; k < Kinds; k++)
            {
                var s = stands[k];
                Bloom(s.Feet + new Vector2(0, -58 * s.Scale), 108 * s.Scale, .5f, 11, StandDue(k) - brushAt - .2f);
            }
            // The tower, bottom to top, and the banners on their poles.
            float t0 = TowerDue - brushAt - .25f;
            Bloom(new Vector2(Door.center.x, 290), 140, .5f, 14, t0);
            // The camp beside him, when he has one.
            if (HasInk) Bloom(CampFeet + new Vector2(0, -30), 92, .5f, 10, CampDue - brushAt - .25f);
            for (int i = 0; i < 4; i++)
            {
                float x = TowerLeft + 34 + i * 60;
                Sweep(new Vector2(x + Rand(-8, 8), WallFoot + 10), new Vector2(x + Rand(-10, 10), -30), 86, t0 + .08f * i, .5f);
            }
            for (int i = 0; i < 3; i++)
                Sweep(new Vector2(BannerX[i] - 30, BannerTop[i] + 40), new Vector2(TowerLeft + 20, BannerTop[i] + 36), 104, t0 + .25f + .1f * (2 - i), .3f);
        }

        // --- For the driver ---

        public int Tier => tier;
        public IReadOnlyList<int> Wearing => worn;
        /// <summary>Every brush stroke and flight has finished.</summary>
        public bool Settled
        {
            get
            {
                if (!brushed || strokes.Count > 0 || clock < TowerDue + 1 || place.sprite == null || lineSprites == null) return false;
                for (int k = 0; k < Kinds; k++) if (MaskClimbScreen.MaskPicture(k) == null) return false;
                foreach (var m in figs) if (m != null && (m.Fly < 1 || m.Arriving)) return false;
                return true;
            }
        }

        /// <summary>Seconds since the brush-in started (-1 before).</summary>
        public float BrushedFor => brushed ? clock - brushAt : -1;
        /// <summary>A won mask's ink fill on its first time in the room, 0 to 1 (-1 when it is not arriving).</summary>
        public float ArrivalInk(int kind) => figs[kind] != null && figs[kind].Arriving ? figs[kind].Ink : -1;

        public void Pick(int t, params int[] masks)
        {
            tier = Mathf.Clamp(t, 1, P.Open);
            InkTo(tier);
            worn.Clear();
            worn.AddRange(masks);
            Retarget();
            Refresh();
        }

        public void Show(int kind) => ShowCard(kind);
        public void Hide() => CloseCard();

        public void OpenAll()
        {
            bool camped = HasInk;
            ClimbStore.UnlockAll();
            // The camp is new on the place: paint it in.
            if (!camped && brushed) Bloom(CampFeet + new Vector2(0, -30), 92, .5f, 10, 0);
            Refresh();
        }

        public void Start() => Climb();

        public override void Exit()
        {
            DropSheet();
        }
    }
}
