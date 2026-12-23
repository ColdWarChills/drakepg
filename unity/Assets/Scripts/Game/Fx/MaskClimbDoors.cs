using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // Between a run's fights (2026-12-22): a row card on the card panel, the two doors after it, the boss's spoils with the
    // way into the next climb, and the end of a run: how far it got, what it found, and one big way to begin again.
    public sealed partial class MaskClimbScreen
    {
        // What Space (and Enter) does on the panel up now; none for a panel with a real choice on it.
        Action main;
        float mainFrom;
        bool spoilsUp;

        void MainAction(Action act) { main = act; mainFrom = Time.unscaledTime + .45f; }
        void PressMain()
        {
            if (main == null || Time.unscaledTime < mainFrom) return;
            var act = main;
            main = null;
            act();
        }

        /// <summary>The two doors are up (drivers).</summary>
        public bool DoorsUp => Cards && Run.Doors.Count > 0;
        /// <summary>The boss's spoils are up (drivers).</summary>
        public bool SpoilsShown => spoilsUp;

        // --- A row card on the panel ---

        /// <summary>One row card at (x, y): its picture big, its name, what it does at the rank it would come to.</summary>
        void RowCardPanel(VisualElement parent, float x, float y, RowCard card, int key, Action take)
        {
            int rank = Run.RankOf(card) + 1;
            var box = Ui.Rect(parent, x, y, 352, 341, Color.clear);
            var paper = new ClimbBox(box, 0, 0, 352, 341, 14);
            var fill = ClimbSkin.CardSheet;
            fill.a = .985f;
            paper.Set(fill, RowCardArt.Fill, 4);
            box.RegisterCallback<PointerEnterEvent>(_ => paper.Set(Color.Lerp(fill, RowCardArt.Fill, .2f), ClimbSkin.CardLine, 4.5f));
            box.RegisterCallback<PointerLeaveEvent>(_ => paper.Set(fill, RowCardArt.Fill, 4));
            box.pickingMode = PickingMode.Position;
            box.name = "row-card-" + card;
            var ink = ClimbSkin.Words;
            var cap = new ClimbBox(box, 14, 14, 34, 32, 6);
            cap.Set(Color.clear, ink, 1.5f);
            Fonts.Heavy(Ui.Text(cap, 17, 16, key.ToString(), 17, ink, true, .5f, .5f));
            var art = new RowCardArt(box, 176, 82, 124, card);
            // Its ranks as two pips, the ones it would have filled (none while every card is taken once).
            for (int i = 0; i < RowCards.RanksOf(card) && !Run.Leaps; i++)
            {
                var pip = new ClimbBox(box, 352 - 26 - 20 * i, 22, 14, 14, 3);
                pip.style.rotate = new Rotate(45);
                pip.Set(RowCards.RanksOf(card) - i <= rank ? RowCardArt.Fill : Color.clear, ClimbSkin.CardLine, 2);
            }
            Fonts.Title(Ui.Text(box, 176, 184, RowCards.Names[(int)card], 31, ink, false, .5f, .5f));
            Ui.Text(box, 176, 236, RowCards.Words(card, rank), 20, ink, false, .5f, .5f, 294, align: TextAnchor.MiddleCenter);
            PaperUi.Button(box, 176, 299, rank > 1 ? "Make it stronger" : "Take", take, rank > 1 ? 224 : 194, 48, 22, RowCardArt.Fill, ClimbSkin.CardLine);
            box.RegisterCallback<ClickEvent>(_ => take());
            Anim.Float(0, 1, .4f, u => art.style.scale = new Scale(Vector3.one * (1 + .18f * Mathf.Sin(u * Mathf.PI))), Ease.Linear, .12f * key);
        }

        // --- The doors ---

        static readonly float[] DoorX = { 396, 884 };

        void DoorPanel()
        {
            choice.Clear();
            Title(choice, 640, 121, "Choose a way up", 46, Word(Cream));
            for (int i = 0; i < Run.Doors.Count; i++)
            {
                int index = i;
                var door = Run.Doors[i];
                var ink = Tone.Ink;
                const float W = 330, H = 456;
                var box = Ui.Rect(choice, DoorX[i] - W * .5f, 158, W, H, Color.clear);
                box.name = "climb-door-" + i;
                box.pickingMode = PickingMode.Position;
                string key = door.Hard ? "ui_climb_door_hard" : "ui_climb_door";
                bool painted = Art.Has(key);
                VisualElement picture;
                if (painted)
                {
                    picture = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(picture, 0, 0);
                    Ui.Size(picture, W, H);
                    picture.style.backgroundImage = new StyleBackground(Art.Get(key));
                    picture.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                    // The two pictures are not equally tall: both stand on the same ground.
                    picture.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
                    box.Add(picture);
                }
                else picture = new DoorShape(box, W, H, door.Hard ? Design.Hex(0xc2412f) : Tone.Accent, ink);
                void Grow(bool on)
                {
                    picture.style.scale = new Scale(Vector3.one * (on ? 1.035f : 1));
                    if (on) Sfx.Once("tick", 1.1f, .08f);
                }
                box.RegisterCallback<PointerEnterEvent>(_ => Grow(true));
                box.RegisterCallback<PointerLeaveEvent>(_ => Grow(false));
                Click(box, () => Pick(index));
                Fonts.Heavy(Ui.Text(box, W * .5f, 98, (i + 1).ToString(), 18, new Color(ink.r, ink.g, ink.b, .55f), true, .5f, .5f));
                // What waits behind it.
                var name = Ui.Text(box, W * .5f, 138, door.Twist == ClimbTwist.None ? "Quiet floor" : ClimbBook.TwistName(door.Twist), 25, ink, false, .5f, .5f);
                Fonts.Title(name);
                if (door.Twist != ClimbTwist.None)
                    Ui.Text(box, W * .5f, 184, DoorWords(door.Twist), 17.5f, ink, false, .5f, .5f, 178, align: TextAnchor.MiddleCenter);
                Ui.Rect(box, W * .5f - 60, 226, 120, 2, new Color(ink.r, ink.g, ink.b, .35f));
                // What clearing it pays.
                PrizeSign(box, W * .5f, 290, door);
                Ui.Text(box, W * .5f, 362, PrizeWords(door), 19, ink, true, .5f, .5f, 180, align: TextAnchor.MiddleCenter);
            }
            Sfx.Once("deal", .85f);
        }

        // Two short lines at most; the full sentence stays on the pause screen's hover.
        static string DoorWords(ClimbTwist t) => t == ClimbTwist.Stampede ? "A charger leads every wave." : t == ClimbTwist.Swarm ? "Many more, but weaker."
            : t == ClimbTwist.FullHand ? "The row fills up." : t == ClimbTwist.SlowHands ? "New blocks come slower."
            : t == ClimbTwist.TwinLeaders ? "Two heavies lead every wave." : t == ClimbTwist.RearGuard ? "A giant walks at the back." : "";

        string PrizeWords(ClimbDoor door) => door.Prize == DoorPrize.Ink ? $"{door.Amount} ink" : door.Prize == DoorPrize.Mend ? $"Every mask mends {door.Amount} now"
            : door.Prize == DoorPrize.Card ? "One more card" : door.Prize == DoorPrize.RowCard ? Run.Floor + 1 == Last ? "Take two from the boss" : "Three row cards, one more pick" : "";

        void PrizeSign(VisualElement box, float x, float y, ClimbDoor door)
        {
            switch (door.Prize)
            {
                case DoorPrize.Ink:
                    new InkPot(box, x - 38, y - 40, 76);
                    break;
                case DoorPrize.Mend:
                    for (int i = 0; i < 3; i++) new ClimbMask(box, x + (i - 1) * 56, y + (i == 1 ? -8 : 6), 62, Run.Worn[i]);
                    break;
                case DoorPrize.Card:
                    for (int i = 0; i < 2; i++)
                    {
                        var card = new ClimbBox(box, x - 42 + 24 * i, y - 40 + 4 * i, 58, 78, 8);
                        card.style.rotate = new Rotate(-8 + 16 * i);
                        card.Set(PaperCream, PaperPiece.Fill(Run.Worn[i]), 4);
                        new ClimbMask(card, 29, 39, 40, Run.Worn[i]);
                    }
                    break;
                case DoorPrize.RowCard:
                {
                    var card = new ClimbBox(box, x - 36, y - 44, 72, 88, 9);
                    card.Set(ClimbSkin.CardSheet, RowCardArt.Fill, 4);
                    new RowCardArt(card, 36, 44, 52, RowCard.LongPieces);
                    break;
                }
            }
        }

        /// <summary>A door drawn in shapes: an arch of paper with an ink edge, for when its picture is not there.</summary>
        sealed class DoorShape : VisualElement
        {
            readonly Color accent, ink;
            public DoorShape(VisualElement parent, float w, float h, Color accentColor, Color inkColor)
            {
                accent = accentColor; ink = inkColor;
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, 0, 0);
                Ui.Size(this, w, h);
                parent.Add(this);
                generateVisualContent += Draw;
            }

            void Arch(Painter2D p, float inset)
            {
                float w = contentRect.width, h = contentRect.height, r = w * .5f - inset;
                p.BeginPath();
                p.MoveTo(new Vector2(inset, h - 4));
                p.LineTo(new Vector2(inset, inset + r));
                p.Arc(new Vector2(w * .5f, inset + r), r, 180, 360);
                p.LineTo(new Vector2(w - inset, h - 4));
                p.ClosePath();
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                p.lineJoin = LineJoin.Round;
                Arch(p, 6);
                p.fillColor = accent;
                p.Fill();
                p.strokeColor = ink;
                p.lineWidth = 4;
                p.Stroke();
                Arch(p, 40);
                p.fillColor = PaperCream;
                p.Fill();
                p.lineWidth = 3;
                p.Stroke();
            }
        }

        // --- After the boss: the spoils, then the next climb ---

        /// <summary>From a won climb's panel: the spoils when there are any, then on.</summary>
        public void ClimbOn()
        {
            if (Run.State != Phase.Won || !Run.InRun) return;
            if (!spoilsUp && Run.DealSpoils() && Run.Offer.Count > 0) { SpoilsPanel(); return; }
            NextClimb();
        }

        // The town or the title from a won climb: what the boss left is chosen first (2026-12-23: "Town" dropped it without a
        // word, the fusion of the whole run too).
        Func<GameScreen> leaveTo;
        void LeaveTo(Func<GameScreen> to)
        {
            Anim.TimeScale = 1;
            // Paused between the boss's fall and its panel: the climb was won, so it is paid (once: a second time would end the run).
            if (paused && Run.State == Phase.Won && !Run.Counted) ClimbStore.Finish(Run);
            if (Run.State == Phase.Won && Run.InRun && !spoilsUp && Run.DealSpoils() && Run.Offer.Count > 0) { leaveTo = to; SpoilsPanel(); return; }
            GameRoot.I.Go(to());
        }

        /// <summary>The boss's new mask can be put on there and then: the three he wears, and a click on one gives its place
        /// to the new one; the same click again takes it back.</summary>
        void WearRow(int kind, float y)
        {
            var row = Ui.Rect(overlay, 0, y - 32, 1280, 64, Color.clear);
            row.name = "climb-wear";
            row.pickingMode = PickingMode.Ignore;
            var words = Ui.Text(row, 612, 32, "", 20, Word(Brass), true, 1, .5f);
            var plates = new ClimbBox[3];
            var faces = new ClimbMask[3];
            void Paint(int over)
            {
                words.text = Run.TradedAt >= 0 ? "Worn from now on" : "Wear it instead of";
                for (int i = 0; i < 3; i++)
                {
                    bool on = Run.TradedAt == i;
                    faces[i].Kind = on ? kind : Run.Worn[i];
                    plates[i].Set(new Color(.07f, .05f, .09f, .9f), on || over == i ? ClimbSkin.Edge(kind) : ClimbSkin.Quiet, on ? 3.5f : over == i ? 2.5f : 1.5f);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                int slot = i, was = Run.Worn[i];
                var spot = Ui.Rect(row, 628 + i * 68, 2, 60, 60, Color.clear);
                spot.name = "climb-wear-" + i;
                plates[i] = new ClimbBox(spot, 0, 0, 60, 60, 30);
                faces[i] = new ClimbMask(spot, 30, 31, 50, was);
                Click(spot, () =>
                {
                    if (!InputEnabled || !Run.TradeIn(kind, slot)) return;
                    Sfx.Play("swish", 1.1f);
                    // Kept with the run at once, should he leave here.
                    ClimbStore.KeepRun(Run.After());
                    Paint(slot);
                });
                spot.RegisterCallback<PointerEnterEvent>(_ => Paint(slot));
                spot.RegisterCallback<PointerLeaveEvent>(_ => Paint(-1));
                Tooltip.Attach(spot, $"{Names[was]}  ·  Lv {Run.Levels[was]}", $"{Names[kind]} takes its place and its level.");
            }
            Paint(-1);
        }

        // Where the cards of a choice lie: a row round the middle of the screen, a little smaller when there are four.
        VisualElement CardFan(VisualElement parent, float top, int n, out float x0)
        {
            float wide = n * 375 - 23, size = Mathf.Min(1, 1228 / wide);
            var fan = new VisualElement { pickingMode = PickingMode.Ignore };
            fan.style.position = Position.Absolute;
            fan.style.left = 640;
            fan.style.top = top + 341 * (1 - size) * .5f;
            fan.style.transformOrigin = new TransformOrigin(0, 0);
            fan.style.scale = new Scale(new Vector3(size, size, 1));
            parent.Add(fan);
            x0 = -wide * .5f;
            return fan;
        }

        void SpoilsPanel()
        {
            spoilsUp = true;
            main = null;
            overlay?.RemoveFromHierarchy();
            overlay = Veil(Design.Hex(0x0c1820, .94f));
            overlay.name = "climb-spoils";
            Ui.Text(overlay, 640, 76, (Run.Tier > 0 ? ClimbStore.BossName(Run.Tier) : "The boss").ToUpperInvariant() + " LEFT THESE", 20, Word(Brass), true, .5f, .5f);
            Title(overlay, 640, 127, Run.SpoilPicks > 1 ? "Take two" : OfferTitle(), 50, Word(Cream));
            if (OffersFusion) Ui.Text(overlay, 640, 170, ClimbBook.FusedJoin, 21, Word(Muted), false, .5f, .5f);
            bool any = false;
            var fan = CardFan(overlay, 196, Run.Offer.Count, out float x0);
            for (int i = 0; i < Run.Offer.Count; i++)
            {
                int index = i;
                var card = Run.Offer[i];
                if (card.Taken || !card.IsRow && !Run.Leaps) continue;
                any = true;
                if (card.IsRow) RowCardPanel(fan, x0 + i * 375, 0, card.Row, i + 1, () => Pick(index));
                else MaskCardPanel(fan, x0 + i * 375, 0, card, i + 1, () => Pick(index));
            }
            // Every row card at its best: nothing left to choose here.
            if (!any) { NextClimb(); return; }
            Ui.Text(overlay, 640, 604, Run.Leaps ? "Every mask is whole again." : "Every mask is whole again. Your cards come along.", 21, Word(Muted), false, .5f, .5f);
            AgainButton(overlay, 656);
            Sfx.Once("deal");
        }

        /// <summary>The fortune teller's button under dealt cards: deals them again, once a climb.</summary>
        void AgainButton(VisualElement parent, float y)
        {
            if (!Run.CanRedeal) return;
            var b = Button(parent, 640, y, "Deal again", DealAgain, 190, 44, 20, false);
            b.name = "climb-deal-again";
            Tooltip.Attach(b, "Fortune teller", "Other cards, once a climb.");
        }

        /// <summary>The button (or the R key): other cards in place of the ones up now.</summary>
        public void DealAgain()
        {
            if (!InputEnabled || paused || !Run.Redeal()) return;
            Sfx.Once("deal");
            if (spoilsUp) SpoilsPanel(); else UpgradeCards();
        }

        void TakeSpoil(int index)
        {
            if (!spoilsUp || !Run.TakeSpoil(index)) return;
            Sfx.Play("levelup");
            if (Run.SpoilsUp) SpoilsPanel(); else NextClimb();
        }

        bool leaving;

        void NextClimb()
        {
            if (leaving) return;
            var setup = Run.After();
            if (setup == null) return;
            leaving = true;
            Anim.TimeScale = 1;
            // The spoils go along too, should he leave before the next boss.
            ClimbStore.KeepRun(setup);
            if (leaveTo != null) { GameRoot.I.Go(leaveTo()); return; }
            GameRoot.I.Go(new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup)));
        }

        // --- The end of a run ---

        static readonly string[] BossArt = { "mon_climb_thornheart", "mon_climb_stormcoil", "mon_climb_frostbinder" };

        /// <summary>The run on one line: its three climbs, the bosses at their ends, and how far this one got.</summary>
        void RunTrack(float y)
        {
            const float X0 = 250, X1 = 1030;
            float step = (X1 - X0) / 12f;
            var ink = Word(Cream);
            var done = Word(Brass);
            var pale = new Color(ink.r, ink.g, ink.b, .28f);
            int begun = Mathf.Clamp(Run.Depth > Run.StartDepth ? 1 : Run.StartTier, 1, 3);
            bool won = Run.State == Phase.Won;
            // On a boss's floor he stops short of its disc, so the picture stays whole.
            float reached = (Run.Tier - 1) * 4 + (won ? 4 : Run.Floor - (Run.Floor == Last ? .62f : .5f));
            float start = (begun - 1) * 4;
            Ui.Rect(overlay, X0, y - 2, X1 - X0, 4, pale, 2);
            var line = Ui.Rect(overlay, X0 + step * start, y - 4, 0, 8, done, 4);
            for (int f = 1; f <= 12; f++)
            {
                float x = X0 + step * f;
                bool boss = f % 4 == 0, past = f <= reached && f > start;
                if (!boss) { new ClimbBox(overlay, x - 7, y - 7, 14, 14, 7).Set(past ? done : PaperCream, past ? ink : pale, 2); continue; }
                var disc = new ClimbBox(overlay, x - 37, y - 37, 74, 74, 37);
                disc.Set(past ? Color.Lerp(PaperCream, done, .35f) : PaperCream, past ? done : pale, 3.5f);
                var face = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(face, 9, 9);
                Ui.Size(face, 56, 56);
                var art = Art.Get(BossArt[f / 4 - 1]);
                if (art != null) face.style.backgroundImage = new StyleBackground(art);
                face.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                face.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                face.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                face.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
                face.style.opacity = past || f - reached < 4 ? 1 : .4f;
                disc.Add(face);
            }
            // The run's line grows to where it ended, a mask at its tip.
            var tip = new ClimbMask(overlay, 0, y - 1, 46, Run.Worn[0]);
            float end = X0 + step * reached;
            void Put(float u)
            {
                float x = Mathf.Lerp(X0 + step * start, end, u);
                line.style.width = Mathf.Max(0, x - (X0 + step * start));
                tip.style.left = x;
            }
            Put(0);
            Anim.Float(0, 1, .8f, Put, Ease.CubicOut, .1f);
            BestMark(X0, step, y, reached);
            // How close it was: the boss that stood, and what it had left.
            if (BossLeft > 0) Ui.Text(overlay, 640, y + 62, $"{ClimbStore.BossName(Run.Tier)} had {BossLeft}% left", 22, Word(Brass), true, .5f, .5f);
        }

        /// <summary>What the boss had left of its health, %, when the climb was lost to it (0: it never came, or fell).</summary>
        int BossLeft => Run.State == Phase.Lost && Run.Floor == Last && Run.BossFoe is Foe b && b.Hp > 0 ? Mathf.Max(1, Mathf.RoundToInt(100f * b.Hp / Mathf.Max(1, b.Full))) : 0;
        bool SoClose => BossLeft > 0 && BossLeft <= 30;

        /// <summary>The run in four small numbers.</summary>
        void RunNumbers(float y)
        {
            var all = new[] { ("FLOORS", Run.RunFloors.ToString()), ("HITS IN A ROW", Run.RunRush.ToString()), ("MONSTERS", Run.RunFelled.ToString()), ("TIME", ClimbStore.Clock(Run.RunTime)) };
            for (int i = 0; i < all.Length; i++)
            {
                float x = 640 + (i - 1.5f) * 190;
                Ui.Text(overlay, x, y, all[i].Item1, 14, Word(Muted), true, .5f, .5f);
                Fonts.Heavy(Ui.Text(overlay, x, y + 28, all[i].Item2, 30, Word(Cream), true, .5f, .5f));
            }
        }

        /// <summary>A row card found by this climb, or the next one to find and what it takes.</summary>
        void FindLine(ClimbReward reward, float y)
        {
            RowCard card;
            bool found = reward.Cards != null && reward.Cards.Count > 0;
            if (found) card = reward.Cards[0];
            else
            {
                int at = Array.FindIndex(RowCards.ToFind, c => Deals(c) && !ClimbStore.Progress.Found(c));
                if (at < 0) return;
                card = RowCards.ToFind[at];
            }
            var box = Ui.Rect(overlay, 640 - 230, y, 460, 74, Color.clear);
            box.pickingMode = PickingMode.Position;
            var ink = ClimbSkin.Words;
            new ClimbBox(box, 0, 0, 460, 74, 12).Set(PaperLook ? found ? Design.Hex(0xffe39a) : new Color(1, .95f, .8f, .75f) : found ? Design.Hex(0x3a2a12) : ClimbSkin.CardSheet, RowCardArt.Fill, found ? 4 : 2);
            var art = new RowCardArt(box, 44, 37, 56, card);
            if (!found) art.style.opacity = .55f;
            if (found)
            {
                // What it does stands right there, not only on hover (2026-12-23: a name and a cup told a stranger nothing).
                Fonts.Heavy(Ui.Text(box, 84, 18, RowCards.Names[(int)card], 20, ink, true, 0, .5f));
                Fonts.Heavy(Ui.Text(box, 444, 18, "NEW CARD", 14, ClimbSkin.CardLine, true, 1, .5f));
                Ui.Text(box, 84, 48, RowCards.Words(card, 1), 15, ink, false, 0, .5f, 362);
            }
            else
            {
                Fonts.Heavy(Ui.Text(box, 84, 24, "NEXT CARD", 14, ClimbSkin.CardLine, true, 0, .5f));
                Ui.Text(box, 84, 49, RowCards.FeatWords(card), 22, ink, true, 0, .5f);
            }
            Tooltip.Attach(box, RowCards.Names[(int)card], RowCards.Words(card, 1));
            if (!found) return;
            Anim.Float(0, 1, .5f, u => box.style.scale = new Scale(Vector3.one * (1 + .12f * Mathf.Sin(u * Mathf.PI))), Ease.Linear, .5f);
            Anim.After(.5f, () => Sfx.Play("rare"));
        }

        /// <summary>A won run's way on, with what waits there under it: the next climb and its roads, or the next depth.</summary>
        void OnwardButton(float x, float y)
        {
            var b = Button(overlay, x, y, "Climb on", ClimbOn, 320, 68, 30);
            Ui.Place(b.Q<Label>(), 160, 26, .5f, .5f);
            var ink = ClimbSkin.On(Tone.Accent);
            Ui.Text(b, 160, 52, Run.Tier < 3 ? $"Climb {Run.Tier + 1}  ·  {ClimbBook.RoadWords(ClimbBook.RoadsOf(Run.Tier + 1))}" : $"Depth {Run.Depth + 1}  ·  {ClimbBook.DepthName(Run.Depth + 1)}",
                15, new Color(ink.r, ink.g, ink.b, .82f), true, .5f, .5f);
        }

        /// <summary>A lost run whose ink pays for the city's next light: that is the way on, and what it lights stands under it.</summary>
        void LightButton(float x, float y, ClimbBuy next)
        {
            var b = Button(overlay, x, y, "Town", MasksScreen, 320, 68, 30);
            Ui.Place(b.Q<Label>(), 160, 26, .5f, .5f);
            var ink = ClimbSkin.On(Tone.Accent);
            Ui.Text(b, 160, 52, $"Light it: {ClimbStore.Progress.Told(next).Name}", 15, new Color(ink.r, ink.g, ink.b, .82f), true, .5f, .5f);
        }
    }
}
