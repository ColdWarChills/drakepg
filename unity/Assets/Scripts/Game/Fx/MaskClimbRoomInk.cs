using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The ink he has, up left, and its flight from the panel's key to the house it pays for; and that key.
    public sealed partial class MaskClimbRoom
    {
        static readonly Color PotBody = Design.Hex(0xf4ead6), PotLine = Design.Hex(0x1a2233), CutOut = Design.Hex(0x2a1304);

        Label inkWord;
        VisualElement inkBox;
        InkFlight flight;

        void MakeInk()
        {
            inkBox = Ui.Rect(Root, 116, 18, 134, 34, Color.clear);
            inkBox.name = "room-ink";
            Ui.Size(new ClimbStrip(inkBox) { Slant = 9 }, 134, 30);
            new InkPot(inkBox, 16, 4, 22).Paint(PotBody, PotLine);
            inkWord = Ui.Text(inkBox, 46, 15, InkSaid(P.Ink), 19, ClimbSkin.Words, true, 0, .5f);
            Fonts.Heavy(inkWord);
            shownInk = P.Ink;
            flight = new InkFlight(Root);
        }

        void RefreshInk()
        {
            inkBox.style.display = P.Earned > 0 || P.Ink > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (shownInk == P.Ink || flight.Flying) return;
            shownInk = P.Ink;
            inkWord.text = InkSaid(shownInk);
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

        void StepInk(float dt)
        {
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

        void SendInk(Vector2 from, int place, Action landed)
        {
            var to = town ? OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) * .45f) : new Vector2(640, 260);
            flight.BringToFront();
            flight.Send(from, to, landed);
        }

        /// <summary>Drops of ink in an arc with a tail of gold behind them.</summary>
        sealed class InkFlight : VisualElement
        {
            const float Time = .55f, Tail = .55f;
            Vector2 from, over, to;
            float u = 2;
            Action landed;

            public bool Flying => u < 1;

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
    }
}
