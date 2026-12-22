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
    /// Between climbs: the foot of the tower, on the climb's paper, brushed in from the middle. The worn three stand in a
    /// row on three low drums in the middle, exactly where the fight's row starts (worn[2], worn[1], worn[0] left to right),
    /// the masks hit first marked; drag one onto another place, or the swap button between two, to change the order. The
    /// other masks stand on their own stands about the square: one not owned is a pencil drawing with its price (ink) or
    /// the pennant of the climb that gives it. Click a mask for its card (what it does, its best group size, its mastery,
    /// Buy, Wear or Take off); Wear with the row full lights the three places: click the one it takes. The fire in front
    /// of the row keeps the four upgrades of every climb. The tower carries the three climbs as banners; its door starts
    /// the climb once three masks are worn. Esc: the place pick, then the card, then the title.
    /// Stage and paper: Fx/MaskClimbRoomPaper.cs; the masks: Fx/MaskClimbRoomMasks.cs; the row: Fx/MaskClimbRoomRow.cs;
    /// the card and the stands' tags: Fx/MaskClimbRoomCard.cs; ink, fire and depths: Fx/MaskClimbRoomGrowth.cs.
    /// </summary>
    public sealed partial class MaskClimbRoom : GameScreen
    {
        static Color Cream => ClimbSkin.Sheet;
        static Color Graphite => ClimbSkin.Quiet;
        const int Kinds = MaskClimb.Kinds;
        static ClimbProgress P => ClimbStore.Progress;

        int tier;
        // The row's three places, by worn index (0 nearest the monsters from the right); -1 an empty place.
        readonly int[] slots = { -1, -1, -1 };
        int shown = -1, hover = -1;
        // A mask on its way into the full row: the three places light up until one is clicked.
        int placing = -1;
        float brushAt = 999;
        int priorRate = 60;
        bool capped;

        // Words and hit areas on the place.
        readonly Label[] standNames = new Label[Kinds];
        readonly VisualElement[] standHits = new VisualElement[Kinds];
        readonly Banner[] banners = new Banner[3];
        readonly float[] bannerAlpha = { 1, 1, 1 };
        ClimbBox plaque;
        Label plaqueWord, plaqueNote, titleWord, testLink;
        VisualElement plaqueRoot, card;
        float plaqueNudge;

        public override void Enter()
        {
            // Climb 3 was won but the game was closed before its ending was pressed through: the ending comes first, on
            // bare paper, then the room opens fresh. Nothing of the room is made until then (Tick stops at the stands).
            if (P.EndingOwed)
            {
                Ui.Rect(Root, 0, 0, 1280, 720, Cream);
                MaskClimbScreen.EndingPanel(Root, () =>
                {
                    if (!InputEnabled) return;
                    InputEnabled = false;
                    GameRoot.I.Go(new MaskClimbRoom());
                });
                return;
            }
            if (Town)
            {
                capped = true;
                priorRate = Application.targetFrameRate;
                FrameCap();
                ClimbSettings.Changed += FrameCap;
            }
            using (LoadLog.Time("town: places")) MaskClimbScreen.PreloadPlaces(Mathf.Clamp(ClimbStore.LastSetup.Tier, 1, 3));
            // The climb's payoff pictures are drawn on a worker while the room is up, so the climb opens with them done.
            using (LoadLog.Time("town: payoff pictures")) MaskClimbScreen.PreparePictures();
            ClimbMusic.Prepare();
            var last = ClimbStore.LastSetup;
            tier = Mathf.Clamp(last.Tier, 1, P.Open);
            for (int i = 0; i < 3; i++) slots[i] = last.Worn != null && i < last.Worn.Length ? last.Worn[i] : -1;
            lead = last.Lead;
            MaskClimbScreen.RingOnScreen(out rowFeet, out wornAt, out wornSide);
            // A click on bare ground puts the card (or the place pick) away.
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear, blocksClicks: true);
            Click(ground, () => { if (placing >= 0) CancelPlacing(); else CloseCard(); });
            using (LoadLog.Time("town: ground")) MakeSheet();
            using (LoadLog.Time("town: stands")) MakeStands();
            using (LoadLog.Time("town: houses"))
                if (Town) MakeHouses(); else StandWords();
            using (LoadLog.Time("town: row")) MakeRow();
            using (LoadLog.Time("town: row 2")) MakeCrowns();
            using (LoadLog.Time("town: tower")) Tower();
            using (LoadLog.Time("town: tower 2")) Corners();
            using (LoadLog.Time("town: growth")) MakeGrowth();
            using (LoadLog.Time("town: growth 2")) MakeRoomLesson();
            using (LoadLog.Time("town: refresh")) Refresh();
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

        // --- The worn row: the places ---

        int SlotOf(int kind) => kind < 0 ? -1 : Array.IndexOf(slots, kind);
        int WornCount => (slots[0] >= 0 ? 1 : 0) + (slots[1] >= 0 ? 1 : 0) + (slots[2] >= 0 ? 1 : 0);
        bool Worn(int kind) => SlotOf(kind) >= 0;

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
                var name = standNames[k] = Words(Root, s.Top.x, top - 4, Names[k], 18, ClimbSkin.Of(k), true, .5f, 1);
                Fonts.Heavy(name);
            }
            MakeTags();
        }

        // --- The tower: three banners for the three climbs, and its door ---

        /// <summary>A climb's banner on its pole out from the tower: drawn cloth, its words, a slow sway.</summary>
        sealed class Banner : VisualElement
        {
            /// <summary>The most floors ever cleared in one climb of it (0 to 4): a small lamp each.</summary>
            public int Lamps { get => lamps; set { if (lamps != value) { lamps = value; MarkDirtyRepaint(); } } }
            int lamps;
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
                Numeral = Ui.Text(this, Town ? 32 : 24, 42, Numerals[t - 1], 26, Cream, false, .5f, .5f);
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

            void LampRow(Painter2D p)
            {
                for (int i = 0; i < MaskClimb.Last; i++)
                {
                    var at = new Vector2(17 + 10 * i, 63);
                    void Disc(float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.ClosePath(); p.Fill(); }
                    if (i < lamps) { Disc(4.6f, Design.Hex(0x3a2a10, .75f)); Disc(3.2f, Design.Hex(0xffe08c)); }
                    else Disc(3, new Color(0, 0, 0, .38f));
                }
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                if (Fill.a > 0 && Linen(ctx, new Rect(-22, 0, W + 44, H + 12), Color.Lerp(Fill, Color.white, .12f)))
                {
                    LampRow(p);
                    // The climb he is on: a gold line round its cloth.
                    if (LineWidth <= 2) return;
                    p.strokeColor = Line;
                    p.lineWidth = 2.5f;
                    p.lineJoin = LineJoin.Miter;
                    p.BeginPath();
                    p.MoveTo(new Vector2(12, 13)); p.LineTo(new Vector2(W - 10, 13)); p.LineTo(new Vector2(W - 10, H + 4));
                    p.LineTo(new Vector2(W * .5f, H - 10)); p.LineTo(new Vector2(12, H + 4));
                    p.ClosePath();
                    p.Stroke();
                    return;
                }
                // A climb not open yet: the same cloth, dark.
                if (Fill.a <= 0 && Linen(ctx, new Rect(-22, 0, W + 44, H + 12), Design.Hex(0x39404f))) return;
                // The pole, out to the tower's wall on the right.
                p.strokeColor = Line.a > 0 ? new Color(Line.r, Line.g, Line.b, Mathf.Max(.5f, Line.a)) : Graphite;
                p.lineWidth = 3;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(-6, 6));
                p.LineTo(new Vector2(Town ? W + 6 : TowerLeft - x + 14, 6));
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

        static readonly string[] Numerals = { "I", "II", "III" };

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
            plaqueRoot = Ui.Rect(Root, Sign.x - 82, Sign.y - 27, 164, 54, Color.clear);
            plaqueRoot.name = "room-climb";
            plaque = new ClimbBox(plaqueRoot, 0, 0, 164, 54, 10);
            bool goesOn = ClimbStore.RunGoesOn;
            plaqueWord = Ui.Text(plaqueRoot, 82, 26, goesOn ? "New climb" : "Climb", goesOn ? 26 : 30, Cream, false, .5f, .5f);
            Fonts.Title(plaqueWord);
            plaqueNote = Words(Root, Sign.x, Sign.y + (goesOn ? 92 : 36), "", 15, Graphite, true, .5f, 0);
            if (goesOn)
            {
                // The run he left at a boss: on from there, with the masks and cards it has.
                onRoot = PaperUi.Button(Root, Sign.x, Sign.y + 53, "Climb on", ClimbOn, 164, 40, 22, inkNow.Accent, inkNow.Ink, false);
                onRoot.name = "room-climb-on";
            }
            Click(plaqueRoot, Climb);
            plaqueRoot.RegisterCallback<PointerEnterEvent>(_ => plaqueHover = true);
            plaqueRoot.RegisterCallback<PointerLeaveEvent>(_ => plaqueHover = false);
        }

        bool plaqueHover;
        VisualElement onRoot;

        /// <summary>The kept run's next climb.</summary>
        public void ClimbOn()
        {
            if (!InputEnabled) return;
            var setup = ClimbStore.RunSetup;
            if (setup == null) return;
            Sfx.Play("swish");
            InputEnabled = false;
            GameRoot.I.Go(new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup)));
        }

        void Corners()
        {
            var title = Ui.Rect(Root, 20, 18, 88, 34, Color.clear);
            title.name = "room-title";
            var box = new ClimbBox(title, 0, 0, 88, 34, 8);
            box.name = "box";
            titleWord = Ui.Text(title, 44, 17, "Title", 17, Graphite, true, .5f, .5f);
            Click(title, ToTitle);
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
            plaqueNote.style.color = ink;
            PaintPlaque();
            PaintRow();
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

        /// <summary>Wear or take off (the card's button): an owned mask goes into the first empty place; with the row
        /// full, the three places light up for him to pick the one it takes.</summary>
        public void Toggle(int kind)
        {
            if (!P.Owns(kind)) { Sfx.Play("denied"); return; }
            int at = SlotOf(kind);
            if (at >= 0) { slots[at] = -1; placing = -1; Moved(); return; }
            int free = Array.IndexOf(slots, -1);
            if (free >= 0) { PutAt(kind, free); return; }
            if (placing == kind) { CancelPlacing(); return; }
            // The row is full: the places light up; a click on one puts it there.
            placing = kind;
            Sfx.Play("click");
            figs[kind].Pop = 0;
            figs[kind].PopSpeed = 3;
            Refresh();
        }

        /// <summary>`kind` into place `slot`: a mask already there goes back to its stand; one already worn swaps.</summary>
        public void PutAt(int kind, int slot)
        {
            if (kind < 0 || slot < 0 || slot > 2 || !P.Owns(kind)) { Sfx.Play("denied"); return; }
            int from = SlotOf(kind);
            if (from == slot) { placing = -1; Refresh(); return; }
            if (from >= 0) slots[from] = slots[slot];
            slots[slot] = kind;
            placing = -1;
            Moved();
        }

        /// <summary>Two places trade masks (either may be empty).</summary>
        public void Swap(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a > 2 || b > 2) return;
            (slots[a], slots[b]) = (slots[b], slots[a]);
            Moved();
        }

        void CancelPlacing()
        {
            if (placing < 0) return;
            placing = -1;
            Refresh();
        }

        void Moved()
        {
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
            if (WornCount != 3) { Sfx.Play("denied"); plaqueNudge = 1; return; }
            var setup = ClimbStore.Lessoned(P.Setup(tier, (int[])slots.Clone(), DepthPicked(tier), lead));
            if (!P.Allowed(setup)) { Sfx.Play("denied"); plaqueNudge = 1; return; }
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
            bool lost = false;
            for (int i = 0; i < 3; i++) if (slots[i] >= 0 && !P.Owns(slots[i])) { slots[i] = -1; lost = true; }
            if (lost) Retarget();
            if (placing >= 0 && (!P.Owns(placing) || Worn(placing))) placing = -1;
            if (!Town) for (int k = 0; k < Kinds; k++) standNames[k].text = Names[k];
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
                    b.Lamps = P.Far != null && i < P.Far.Length ? P.Far[i] : 0;
                    foreach (var l in new[] { b.Numeral, b.Boss, b.Note }) l.style.color = Cream;
                    bannerAlpha[i] = on || Town ? 1 : .82f;
                }
                b.style.scale = new Scale(Vector3.one * (on && !Town ? 1.06f : 1));
            }
            int missing = 3 - WornCount;
            plaqueNote.text = missing > 0 ? (missing == 1 ? "Wear 1 more mask" : $"Wear {missing} more masks") : "";
            PaintPlaque();
            RefreshInk();
            RefreshSteppers();
            RefreshTags();
            RefreshRow();
            RefreshCrowns();
            RefreshAlong();
            if (card != null) ShowCard(shown);
        }

        void PaintPlaque()
        {
            if (plaque == null) return;
            bool ready = WornCount == 3;
            var ink = inkNow.Ink;
            var fill = ready ? (plaqueHover ? Color.Lerp(inkNow.Accent, Color.black, .2f) : inkNow.Accent) : new Color(Cream.r, Cream.g, Cream.b, .7f);
            plaque.Set(fill, ready ? ink : Graphite, ready ? 2.5f : 1.5f);
            plaqueWord.style.color = ready ? ClimbSkin.On(inkNow.Accent) : new Color(Graphite.r, Graphite.g, Graphite.b, .6f);
        }

        /// <summary>The climb whose first win gives this mask (the bought ones and the starters: 0).</summary>
        static int PrizeTier(int kind) => Array.IndexOf(ClimbBook.Prize, kind) + 1;

        // --- Every frame ---

        float StandDue(int k)
        {
            if (!brushed) return 999;
            float d = (stands[k].Feet - rowFeet).magnitude;
            return brushAt + .35f + d / 900f;
        }

        float RowDue => brushed ? brushAt + .12f : 999;
        float TowerDue => brushed ? brushAt + 1.0f : 999;

        public override void Tick(float dt)
        {
            StepSheet(dt);
            if (stands[0] == null) return;
            StepMasks(dt);
            StepWords(dt);
            StepRow(dt);
            StepCrowns(dt);
            StepCamp(dt);
            StepRoomLesson(dt);
            if (!InputEnabled) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (placing >= 0) CancelPlacing();
                else if (card != null) CloseCard();
                else ToTitle();
            }
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Climb();
        }

        void StepWords(float dt)
        {
            for (int k = 0; k < Kinds && !Town; k++)
            {
                var s = stands[k];
                standNames[k].style.opacity = s.Hover * s.Shown;
                standTags[k].style.opacity = s.Shown;
            }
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
            if (onRoot != null) onRoot.style.opacity = door;
            if (along != null) along.style.opacity = door;
            plaqueNudge = Mathf.MoveTowards(plaqueNudge, 0, dt * 3.5f);
            plaqueRoot.style.translate = new Translate(Mathf.Sin(plaqueNudge * 30) * 6 * plaqueNudge, 0);
            if (plaqueHover != lastPlaqueHover) { lastPlaqueHover = plaqueHover; PaintPlaque(); }
            if (inkT >= 1 && !inked) { inked = true; InkWords(); }
        }

        bool lastPlaqueHover, inked;

        /// <summary>Brush the place in from the row: its three drums, the square, each stand outward, then the tower.</summary>
        void BrushIn()
        {
            ClearSheet();
            brushAt = clock;
            var c = new Vector2(rowFeet.x, rowFeet.y - 70);
            Bloom(c, 190, .7f, 24, 0);
            Sweep(new Vector2(rowFeet.x - 170, rowFeet.y - 30), new Vector2(rowFeet.x + 170, rowFeet.y - 26), 120, 0, .25f);
            // The square in front of the row, in long sweeps.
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
            // The fire in front of the row, when he has one.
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
        /// <summary>The masks worn, in place order (empty places left out).</summary>
        public IReadOnlyList<int> Wearing
        {
            get
            {
                var l = new List<int>(3);
                foreach (int k in slots) if (k >= 0) l.Add(k);
                return l;
            }
        }
        /// <summary>The row's three places (-1 empty).</summary>
        public int[] Places => (int[])slots.Clone();
        /// <summary>The mask waiting for its place in the full row (-1 none).</summary>
        public int Placing => placing;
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
        /// <summary>Where a mask is drawn now (design px) and its size: the driver checks the hand-over to the fight.</summary>
        public Vector2 MaskNow(int kind) => figs[kind].At;
        public float MaskSize(int kind) => figs[kind].Size;

        public void Pick(int t, params int[] masks)
        {
            tier = Mathf.Clamp(t, 1, P.Open);
            InkTo(tier);
            for (int i = 0; i < 3; i++) slots[i] = masks != null && i < masks.Length ? masks[i] : -1;
            placing = -1;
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
            if (!Town && !camped && brushed) Bloom(CampFeet + new Vector2(0, -30), 92, .5f, 10, 0);
            Refresh();
        }

        public void Start() => Climb();

        public override void Exit()
        {
            DropSheet();
            if (capped) { ClimbSettings.Changed -= FrameCap; Application.targetFrameRate = priorRate; }
        }

        // The town moves (lamps, smoke, people), so it gets the fight's frames; a driver's own rate stays.
        void FrameCap() { if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate); }
    }
}
