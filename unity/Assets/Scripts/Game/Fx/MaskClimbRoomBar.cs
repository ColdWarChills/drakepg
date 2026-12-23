using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The rack at the foot of the city, the same dark card as the fight's row, with two things in it. Left the next light: its
    // house, its name, what it brings, and the key that pays for it, or how much ink is still missing. Right the key to the
    // climb, with the road it leads along: three bosses. One of the two keys burns gold, never both. Also the ink he has, up
    // left, and its flight from the key to the house.
    public sealed partial class MaskClimbRoom
    {
        static readonly Rect RackAll = new Rect(194, 588, 892, 120), RackLight = new Rect(204, 598, 556, 100), RackClimb = new Rect(770, 598, 306, 100);
        static readonly Color PotBody = Design.Hex(0xf4ead6), PotLine = Design.Hex(0x1a2233), CutOut = Design.Hex(0x2a1304);

        VisualElement rack, lightBox, lightPage, stepper;
        GateKey lightKey, climbKey, dropKey;
        Seals seals;
        Label stepWord, inkWord;
        StepArrow less, more;
        VisualElement inkBox;
        InkFlight flight;
        // "End this run?" stands this much longer.
        float asking;

        void MakeRack()
        {
            rack = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-rack" };
            Ui.Place(rack, 0, 0);
            Ui.Size(rack, 1280, 720);
            rack.style.opacity = 0;
            Root.Add(rack);
            var ground = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(ground, 0, 0);
            Ui.Size(ground, 1280, 720);
            ground.generateVisualContent += ctx =>
            {
                ClimbRack.Fall(ctx, 548, 80, 724);
                ClimbRack.Sheet(ctx, RackAll, 7);
                ClimbRack.Hole(ctx, RackLight, 5);
            };
            rack.Add(ground);
            var sheet = Ui.Rect(rack, RackAll.x, RackAll.y, RackAll.width, RackAll.height, Color.clear);
            Click(sheet, () => { });
            Tooltip.KeepClear(sheet);
            lightBox = Ui.Rect(rack, RackLight.x, RackLight.y, RackLight.width, RackLight.height, Color.clear);
            lightBox.style.overflow = Overflow.Hidden;
            MakeClimbSide();
            // The ink he has.
            inkBox = Ui.Rect(Root, 120, 18, 134, 34, Color.clear);
            inkBox.name = "room-ink";
            Ui.Size(new ClimbStrip(inkBox) { Slant = 9 }, 134, 30);
            new InkPot(inkBox, 16, 4, 22).Paint(PotBody, PotLine);
            inkWord = Ui.Text(inkBox, 46, 15, InkSaid(P.Ink), 19, ClimbSkin.Words, true, 0, .5f);
            Fonts.Heavy(inkWord);
            shownInk = P.Ink;
            flight = new InkFlight(Root);
        }

        void MakeClimbSide()
        {
            climbKey?.RemoveFromHierarchy();
            dropKey?.RemoveFromHierarchy();
            stepper?.RemoveFromHierarchy();
            dropKey = null;
            stepper = null;
            asking = 0;
            bool goesOn = ClimbStore.RunGoesOn;
            var r = RackClimb;
            climbKey = new GateKey(rack, goesOn ? new Rect(r.x, r.y, r.width, 71) : r, "room-climb", goesOn ? "Climb on" : "Climb", goesOn ? 27 : 36, goesOn ? 20 : 31);
            Click(climbKey, Climb, true);
            seals = new Seals(climbKey, r.width * .5f, goesOn ? 50 : 71, goesOn ? 13.5f : 17, goesOn ? ClimbStore.RunTier : 0);
            if (goesOn)
            {
                dropKey = new GateKey(rack, new Rect(r.x, r.y + 76, r.width, 24), "room-drop", "New run", 15, 11.5f);
                dropKey.Set(true, false);
                Click(dropKey, Drop, true);
                return;
            }
            // It comes with the bell's light.
            if (P.RunDepth < 2 || held[ClimbTown.Bell]) return;
            // How deep it starts, on the rack's upper edge over the key.
            stepper = Ui.Rect(rack, r.center.x - 112, 567, 224, 25, Color.clear);
            stepper.name = "room-depth";
            Ui.Size(new ClimbStrip(stepper) { Slant = 7 }, 224, 25);
            stepWord = Ui.Text(stepper, 112, 12, "", 15, ClimbSkin.Words, true, .5f, .5f);
            Tooltip.Attach(stepper, () => depth < 2 ? ("Depth 1", "The climbs as they are.") : ($"Depth {depth}  ·  {ClimbBook.DepthName(depth)}", ClimbBook.DepthWords(depth) + "."));
            Click(stepper, () => { });
            less = new StepArrow(stepper, 6, false);
            more = new StepArrow(stepper, 188, true);
            Click(less, () => PickDepth(depth - 1), true);
            Click(more, () => PickDepth(depth + 1), true);
        }

        /// <summary>Gives up the run that goes on: the first press asks, the second one within three seconds does it.</summary>
        void Drop()
        {
            if (asking <= 0) { asking = 3; dropKey.Word = "End this run?"; Sfx.Play("click"); return; }
            ClimbStore.DropRun();
            // An open panel still speaks of the run that is over.
            if (panel != null) ClosePanel(); else Sfx.Play("page");
            MakeClimbSide();
            Refresh();
        }

        void RefreshRack(bool slide = false)
        {
            if (rack == null) return;
            // With the panel open the question is there, and nothing down here burns.
            bool can = CanPay(next), quiet = Asked;
            if (!lighting) MakeLight(slide);
            lightKey?.Set(!lighting, !quiet && !lighting);
            climbKey.Set(true, !quiet && !lighting && !can);
            seals.Bright = !quiet && !lighting && !can;
            if (stepper != null)
            {
                stepWord.text = $"Depth {depth} · ink x{ClimbGrowth.DepthPay(depth):0.##}";
                less.Set(depth > 1);
                more.Set(depth < P.RunDepth);
            }
            if (shownInk != P.Ink && !lighting) { shownInk = P.Ink; inkWord.text = InkSaid(shownInk); }
        }

        /// <summary>The left side for the light that is next now.</summary>
        void MakeLight(bool slide)
        {
            var old = lightPage;
            var p = lightPage = Ui.Rect(lightBox, 0, 0, RackLight.width, RackLight.height, Color.clear);
            lightKey = null;
            if (old != null && slide)
                Anim.Float(0, 1, .32f, u =>
                {
                    old.style.translate = new Translate(-90 * u, 0);
                    old.style.opacity = 1 - u;
                    p.style.translate = new Translate(90 * (1 - u), 0);
                    p.style.opacity = u;
                }).OnComplete(old.RemoveFromHierarchy);
            else old?.RemoveFromHierarchy();
            if (next.Price <= 0)
            {
                Fonts.Title(Ui.Text(p, RackLight.width * .5f, 50, "Every light is on", 28, ClimbSkin.Words, false, .5f, .5f));
                return;
            }
            var (name, line) = P.Told(next);
            TownHouse.Picture(p, 55, 51, 88, next.At, true);
            if (next.Mask >= 0) new ClimbMask(p, town ? 82 : 55, town ? 70 : 50, town ? 44 : 72, next.Mask);
            const float X = 116;
            var lights = P.Lights();
            var caption = Ui.Text(p, X, 18, next.Mastery ? "NEXT STEP" : "NEXT LIGHT", 13, ClimbSkin.Quiet, true, 0, .5f);
            caption.style.letterSpacing = 1.2f;
            Ui.Text(p, X + 86, 18, next.Mastery ? $"{P.Mastery[next.Mask] + 1} of {ClimbGrowth.Steps}" : $"{lights.Lit} of {lights.All}", 13.5f, ClimbSkin.Quiet, true, 0, .5f);
            // "Stone" beside a house read as a building (2026-12-23).
            Fonts.Title(Ui.Text(p, X, 41, next.Mask >= 0 && !next.Mastery ? name + " mask" : name, 25, ClimbSkin.Words, false, 0, .5f));
            Ui.Text(p, X, 57, line, 15, ClimbSkin.Words, false, 0, 0, 282);
            if (CanPay(next))
            {
                lightKey = new GateKey(p, new Rect(410, 8, 138, 84), "room-light", "Light it", 25, 32);
                lightKey.Price(next.Price, 60);
                Click(lightKey, LightNext, true);
                return;
            }
            InkRow(p, 479, 38, $"{P.Ink} / {next.Price}", out _);
            new ClimbBox(p, 414, 58, 130, 12, 3) { Plain = true }.Set(new Color(1, 1, 1, .07f), new Color(1, .90f, .74f, .30f), 1);
            float full = 126 * Mathf.Clamp01(P.Ink / (float)next.Price);
            if (full > 2) new ClimbBox(p, 416, 60, full, 8, 2) { Plain = true }.Set(new Color(.66f, .74f, .92f), Color.clear, 0);
        }

        /// <summary>The pot and an amount beside it, the two together in the middle at (x, y).</summary>
        static Label InkRow(VisualElement parent, float x, float y, string text, out InkPot pot)
        {
            var row = Ui.Rect(parent, x - 70, y - 12, 140, 24, Color.clear);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.Center;
            var room = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Size(room, 21, 22);
            row.Add(room);
            pot = new InkPot(room, 0, 0, 21);
            pot.Paint(PotBody, PotLine);
            var l = Ui.Text(row, 0, 0, text, 18.5f, ClimbSkin.Words, true);
            l.style.position = Position.Relative;
            l.style.marginLeft = 7;
            Fonts.Heavy(l);
            return l;
        }

        void StepRack(float dt)
        {
            float t = Mathf.Clamp01((clock - .3f) / .45f);
            rack.style.opacity = t;
            if (t < 1) rack.style.translate = new Translate(0, Mathf.Pow(1 - t, 3) * 46);
            inkBox.style.display = P.Earned > 0 || P.Ink > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (asking > 0 && (asking -= dt) <= 0) dropKey.Word = "New run";
            lightKey?.Step(dt);
            climbKey.Step(dt);
            dropKey?.Step(dt);
            if (panel != null) panelKey?.Step(dt);
            flight.Step(dt);
        }

        // --- The ink: the count, and its way from the key to the house ---

        int shownInk;
        // The pot never stands without its word: in white on the dark it was taken for a drink.
        static string InkSaid(int ink) => ink + " ink";

        void SpendInk()
        {
            int from = shownInk, to = shownInk = P.Ink;
            Anim.Float(0, 1, .55f, u => inkWord.text = InkSaid(Mathf.RoundToInt(Mathf.Lerp(from, to, u))), Ease.CubicOut);
            Anim.Float(0, 1, .35f, u => inkBox.style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(u * Mathf.PI) * (1 - u))), Ease.Linear);
        }

        void SendInk(int place, Action landed)
        {
            var to = town ? OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) * .45f) : new Vector2(640, 260);
            flight.BringToFront();
            flight.Send(new Vector2(RackLight.x + 479, RackLight.y + 40), to, landed);
        }

        /// <summary>Drops of ink in an arc with a tail of gold behind them.</summary>
        sealed class InkFlight : VisualElement
        {
            const float Time = .55f, Tail = .55f;
            Vector2 from, over, to;
            float u = 2;
            Action landed;

            public InkFlight(VisualElement parent)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, 0, 0);
                Ui.Size(this, 1280, 720);
                parent.Add(this);
                generateVisualContent += Draw;
            }

            public void Send(Vector2 a, Vector2 b, Action done)
            {
                from = a; to = b; landed = done;
                over = new Vector2(Mathf.Lerp(a.x, b.x, .35f), Mathf.Min(a.y, b.y) - 90);
                u = 0;
            }

            public void Step(float dt)
            {
                if (u >= 1 + Tail) return;
                float was = u;
                u += dt / Time;
                MarkDirtyRepaint();
                if (was < 1 && u >= 1) landed?.Invoke();
            }

            Vector2 At(float t)
            {
                t = Mathf.Clamp01(t);
                t = t * t * (1.6f - .6f * t);
                return Vector2.Lerp(Vector2.Lerp(from, over, t), Vector2.Lerp(over, to, t), t);
            }

            void Draw(MeshGenerationContext ctx)
            {
                if (u >= 1 + Tail) return;
                var p = ctx.painter2D;
                p.lineCap = LineCap.Round;
                const int N = 26;
                foreach (var (wide, alpha) in new[] { (30f, .10f), (19f, .22f), (10f, .55f), (4f, 1f) })
                    for (int i = 0; i < N; i++)
                    {
                        float back = i / (float)N, a = u - Tail * back, b = u - Tail * (back + 1f / N);
                        if (a <= 0 || b >= 1) continue;
                        float k = (1 - back) * (1 - back);
                        p.strokeColor = wide > 5 ? new Color(1, .62f, .14f, alpha * k) : new Color(1, .90f, .58f, alpha * k);
                        p.lineWidth = wide * (.25f + .75f * k);
                        p.BeginPath();
                        p.MoveTo(At(a));
                        p.LineTo(At(b));
                        p.Stroke();
                    }
                if (u >= 1) return;
                // The ink: one big drop and three that follow it.
                for (int i = 3; i >= 0; i--)
                {
                    float t = u - i * .055f;
                    if (t <= 0) continue;
                    var at = At(t);
                    var ahead = (At(t + .03f) - at).normalized;
                    var off = new Vector2(-ahead.y, ahead.x) * Mathf.Sin(t * 14 + i * 2) * 5 * i / 3f;
                    float r = i == 0 ? 9 : 6 - i * .8f;
                    p.fillColor = new Color(1, .86f, .52f, .9f);
                    Drop(p, at + off, ahead, r + 1.8f);
                    p.fillColor = PotLine;
                    Drop(p, at + off, ahead, r);
                }
            }

            static void Drop(Painter2D p, Vector2 at, Vector2 ahead, float r)
            {
                var side = new Vector2(-ahead.y, ahead.x);
                p.BeginPath();
                p.MoveTo(at - ahead * r * 1.8f);
                p.BezierCurveTo(at - ahead * r * .9f + side * r * .5f, at - ahead * r * .4f + side * r, at + side * r);
                p.BezierCurveTo(at + side * r + ahead * r * .56f, at + side * r * .56f + ahead * r, at + ahead * r);
                p.BezierCurveTo(at - side * r * .56f + ahead * r, at - side * r + ahead * r * .56f, at - side * r);
                p.BezierCurveTo(at - ahead * r * .4f - side * r, at - ahead * r * .9f - side * r * .5f, at - ahead * r * 1.8f);
                p.ClosePath();
                p.Fill();
            }
        }

        // --- Its parts ---

        /// <summary>A key as a window with the gate's light behind it: burning when it is the thing to press, else a line round it.</summary>
        sealed class GateKey : VisualElement
        {
            readonly Label word;
            Label price;
            InkPot pot;
            bool warm, live, down;
            readonly float layoutWidth;
            float light, drawn = -1, press;

            public bool Hot { get; private set; }
            public string Word { set => word.text = value; }

            public GateKey(VisualElement parent, Rect r, string name, string text, float size, float? wordY = null)
            {
                this.name = name;
                pickingMode = PickingMode.Position;
                Ui.Place(this, r.x, r.y);
                Ui.Size(this, r.width, r.height);
                layoutWidth = r.width;
                parent.Add(this);
                var box = new Rect(0, 0, r.width, r.height);
                generateVisualContent += ctx =>
                {
                    ClimbRack.Lantern(ctx, box, 5, light);
                    if (warm || !live) return;
                    var p = ctx.painter2D;
                    p.strokeColor = new Color(1, .90f, .74f, Hot ? .85f : .36f);
                    p.lineWidth = 1.3f;
                    ClimbRack.Outline(p, box, 5);
                    p.Stroke();
                };
                word = Ui.Text(this, r.width * .5f, wordY ?? r.height * .5f, text, size, ClimbSkin.Words, false, .5f, .5f);
                Fonts.Title(word);
                RegisterCallback<PointerDownEvent>(_ => down = live);
                RegisterCallback<PointerUpEvent>(_ => down = false);
                RegisterCallback<PointerEnterEvent>(_ => Hot = true);
                RegisterCallback<PointerLeaveEvent>(_ => Hot = down = false);
            }

            /// <summary>What it costs, under its word.</summary>
            public void Price(int ink, float y) => price = InkRow(this, layoutWidth * .5f, y, ink.ToString(), out pot);

            /// <summary>`isLive`: it can be pressed. `isWarm`: it is the one to press.</summary>
            public void Set(bool isLive, bool isWarm)
            {
                live = isLive;
                warm = isWarm;
                var ink = word.style.color = warm ? CutOut : live ? ClimbSkin.Words : ClimbSkin.Quiet;
                if (price != null)
                {
                    price.style.color = ink;
                    pot.Paint(warm ? CutOut : PotBody, warm ? new Color(1, .93f, .74f) : PotLine);
                }
                drawn = -1;
            }

            public void Step(float dt)
            {
                light = Mathf.MoveTowards(light, !live || !warm ? 0 : Hot ? 1.25f : 1, dt * 5);
                press = Mathf.MoveTowards(press, down ? 1 : 0, dt * 14);
                word.style.scale = new Scale(Vector3.one * (1 - .05f * press));
                float now = light + (Hot ? 10 : 0);
                if (Mathf.Abs(now - drawn) < .004f) return;
                drawn = now;
                MarkDirtyRepaint();
            }
        }

        /// <summary>The road the key leads along: three round seals with the bosses on a line, the beaten ones in colour, the
        /// others cut out dark. In a run that goes on, those it has beaten and a line round the one it stands before.</summary>
        sealed class Seals : VisualElement
        {
            bool bright;
            /// <summary>It lies on the burning key.</summary>
            public bool Bright { set { if (bright != value) { bright = value; MarkDirtyRepaint(); } } }

            public Seals(VisualElement parent, float x, float y, float r, int runTier)
            {
                const float Gap = 74;
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x - Gap - r - 4, y - r - 4);
                Ui.Size(this, 2 * (Gap + r + 4), 2 * r + 8);
                parent.Add(this);
                Vector2 At(int i) => new Vector2(r + 4 + Gap * i, r + 4);
                bool Beaten(int i) => runTier > 0 ? i + 1 < runTier : P.Wins[i] > 0;
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.strokeColor = bright ? new Color(.17f, .07f, .02f, .8f) : new Color(1, .90f, .74f, .34f);
                    p.lineWidth = 2;
                    p.BeginPath();
                    p.MoveTo(At(0));
                    p.LineTo(At(2));
                    p.Stroke();
                    for (int i = 0; i < 3; i++)
                    {
                        void Disc(float size, Color c)
                        {
                            p.fillColor = c;
                            p.BeginPath();
                            p.Arc(At(i), size, 0, 360);
                            p.ClosePath();
                            p.Fill();
                        }
                        Disc(r + (runTier == i + 1 ? 3 : 1.4f), runTier == i + 1 ? ClimbSkin.Words : new Color(.10f, .05f, .05f, .9f));
                        Disc(r, Beaten(i) ? Design.Hex(0x32243c) : Design.Hex(0x7d7391));
                    }
                };
                for (int i = 0; i < 3; i++)
                {
                    float side = r * 2.1f;
                    var boss = Ui.Image(this, At(i).x, At(i).y - r * .08f, side, side, "ui_town_boss_" + (i + 1), .5f, .5f);
                    if (!Beaten(i)) boss.style.unityBackgroundImageTintColor = new Color(.10f, .07f, .14f);
                }
            }
        }

        /// <summary>A small arrow of the depth stepper.</summary>
        sealed class StepArrow : VisualElement
        {
            bool on, hot;

            public StepArrow(VisualElement parent, float x, bool right)
            {
                Ui.Place(this, x, 0);
                Ui.Size(this, 30, 25);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    var c = on && hot ? Color.white : ClimbSkin.Words;
                    c.a = on ? 1 : .22f;
                    p.strokeColor = c;
                    p.lineWidth = 2.4f;
                    p.lineCap = LineCap.Round;
                    p.lineJoin = LineJoin.Round;
                    float a = right ? 12 : 18, b = right ? 18 : 12;
                    p.BeginPath();
                    p.MoveTo(new Vector2(a, 6.5f));
                    p.LineTo(new Vector2(b, 12.5f));
                    p.LineTo(new Vector2(a, 18.5f));
                    p.Stroke();
                };
                RegisterCallback<PointerEnterEvent>(_ => { hot = true; MarkDirtyRepaint(); });
                RegisterCallback<PointerLeaveEvent>(_ => { hot = false; MarkDirtyRepaint(); });
            }

            public void Set(bool can) { on = can; MarkDirtyRepaint(); }
        }
    }
}
