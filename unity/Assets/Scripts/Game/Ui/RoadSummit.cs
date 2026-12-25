using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The end of a climb, over the town (2026-12-25, his "make it a full game experience"): the tenth fight is won. All his heroes side by side, what the climb
    /// was in three numbers, and what comes now: the same road once more, harder, with everything he has. The town's red button opens it again until he goes.
    /// </summary>
    internal sealed class RoadSummit : VisualElement
    {
        const float X = 130, Y = 24, W = 1020, H = 656, In = 30, Still = .45f, Falls = 4.2f;
        static readonly Color[] Coloured = { Design.Hex(0xf5c65a), Design.Hex(0xfff2d2), Design.Hex(0x7ecb45), Design.Hex(0xe0503c), Design.Hex(0x4f9be0) };
        readonly VisualElement all, falls;
        readonly VisualElement[] six = new VisualElement[6];
        readonly RoadGo go;
        readonly Action back;
        float time;

        /// <summary>`first`: this climb's end has not been shown yet.</summary>
        public RoadSummit(VisualElement on, RoadGains gains, bool first, Action town, Action again)
        {
            back = town;
            name = "road-summit";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .55f);
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            on.Add(this);
            all = RoadCut.Part(this, 0, 0, 1280, 720);
            all.usageHints = UsageHints.DynamicTransform;

            RoadKit.Frame(all, X, Y, W, H, head: 112, headFill: Design.Hex(0x1f4a30));
            RoadCut.Part(all, X + 10, Y + 9, W - 20, 104, ctx => RoadEnd.Band(ctx, true, W - 20));
            RoadKit.Hard(RoadKit.Mid(all, X, Y + 10, W, gains.Climb > 0 ? $"Climb {gains.Climb + 1} won" : "Climb won", 70, RoadKit.Gold, true), 4);
            if (first) falls = RoadCut.Part(all, 0, 0, 1280, 720, Scraps);

            // Everybody he has, side by side.
            const float wide = 150, gap = 12;
            var team = new List<int>(gains.Team);
            foreach (int k in gains.Rest) team.Add(k);
            for (int i = 0; i < team.Count && i < 6; i++)
            {
                int kind = team[i];
                bool his = gains.Owns(kind);
                float x = X + In + (wide + gap) * i;
                six[i] = RoadCut.Part(all, x, Y + 128, wide, 232);
                six[i].usageHints = UsageHints.DynamicTransform;
                Color light = his ? RoadKit.Ground(kind, true) : Design.Hex(0x3a3450), dark = his ? RoadKit.Ground(kind, false) : Design.Hex(0x2a2438);
                RoadKit.MakeSlot(six[i], 0, 0, wide, 232, RoadKit.Slot.Up);
                RoadCut.Part(six[i], 7, 7, wide - 14, 168, ctx => RoadKit.Rays(ctx, wide - 14, 168, light, dark, new Vector2((wide - 14) * .5f, 104), 12));
                RoadTownThing.Picture(six[i], wide * .5f, 170, wide - 16, 158, kind, gains.Holds[kind], !his);
                RoadKit.Mid(six[i], 0, 178, wide, ClimbBook.MaskNames[kind], 22, RoadKit.Text, true);
                RoadKit.Mid(six[i], 0, 205, wide, his ? $"Level {gains.StepsOf(kind) + 1}" : "Not here yet", 17, RoadKit.Gold);
            }

            // What it was, and what comes now.
            int stops = 0;
            foreach (int s in gains.Stops) stops += s;
            RoadKit.MakeSlot(all, X + In, Y + 372, 312, 156, RoadKit.Slot.Up);
            Tells(X + In + 16, Y + 386, 280, "fights", "Fights", gains.Fights);
            Tells(X + In + 16, Y + 432, 280, "paper", "Paper won", gains.Home);
            Tells(X + In + 16, Y + 478, 280, "shield", "Heavy blows stopped", stops);
            float at = X + In + 324;
            RoadKit.MakeSlot(all, at, Y + 372, W - 2 * In - 324, 156, RoadKit.Slot.Up);
            Line(at + 16, Y + 386, "fights", $"Climb {gains.Climb + 2}: the ten fights again, harder");
            Line(at + 16, Y + 432, "resist", "In every fight the big ones resist two heroes");
            Line(at + 16, Y + 478, "check", "You keep heroes, levels, weapons and paper");

            var b = new RoadKit.Knob(all, X + In, Y + 542, 312, 92, RoadKit.Push.Plain, "road-home", () => { if (time > Still) town(); });
            var row = RoadKit.Row(b.Face, 0, 0, 312, 90);
            row.Add(RoadKit.SignIn("town", 50));
            row.Add(RoadKit.In("Stay in town", 25, RoadKit.Text, true, 12));
            go = new RoadGo(all, at, Y + 542, W - 2 * In - 324, 92, "road-again", () => { if (time > Still) { Sfx.Play("click"); again(); } });
            go.Say(0, $"Begin climb {gains.Climb + 2}", line: "Fight 1 of 10");
            Step(0);
        }

        void Tells(float x, float y, float w, string sign, string what, int much)
        {
            RoadKit.Icon(all, sign, x, y, 34);
            RoadKit.Say(all, x + 44, y + 7, what, 18, RoadKit.Dim);
            RoadKit.Right(all, x, y + 2, w, much.ToString(), 25, RoadKit.Text, true);
        }

        void Line(float x, float y, string sign, string words)
        {
            RoadKit.Icon(all, sign, x, y, 34);
            RoadKit.Say(all, x + 46, y + 6, words, 20, RoadKit.Text);
        }

        /// <summary>Coloured paper over all of it, once.</summary>
        void Scraps(MeshGenerationContext ctx)
        {
            for (int i = 0; i < 90; i++)
            {
                float r = Mathf.Repeat(i * .6180f, 1), q = Mathf.Repeat(i * .7548f + .3f, 1), t = time - .15f - q * 1.9f;
                float left = Mathf.Clamp01((Falls - .1f - time) / .6f);
                if (t < 0 || left <= 0) continue;
                var at = new Vector2(1280 * r + 16 * Mathf.Sin(t * 5 + i), -20 + (150 + 240 * Mathf.Repeat(i * .4142f, 1)) * t + 60 * t * t);
                float turn = t * (3 + 4 * r) * (i % 2 == 0 ? 1 : -1) + i, thin = .35f + .65f * Mathf.Abs(Mathf.Cos(t * (5 + 3 * q) + i));
                var x = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (7 * left);
                var y = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn)) * (4.6f * left * thin);
                RoadCut.Fill(ctx, new[] { at - x - y, at + x - y, at + x + y, at - x + y }, Coloured[i % Coloured.Length]);
            }
        }

        /// <summary>Escape: he stays in the town.</summary>
        public void Back() { if (time > Still) back(); }

        public void Step(float dt)
        {
            time += dt;
            float u = MaskClimbScreen.Smooth(0, 1, Mathf.Clamp01(time / .2f));
            style.opacity = u;
            all.style.translate = new Translate(0, 18 * (1 - u));
            // One after the other they hop into the picture.
            for (int i = 0; i < six.Length; i++)
            {
                if (six[i] == null) continue;
                float h = Mathf.Clamp01((time - .1f - .07f * i) / .32f);
                six[i].style.translate = new Translate(0, 30 * (1 - h) * (1 - h) - 16 * Mathf.Sin(h * Mathf.PI));
                six[i].style.opacity = Mathf.Clamp01(h * 3);
            }
            go.Step(dt);
            if (falls != null && falls.parent != null) if (time < Falls) falls.MarkDirtyRepaint(); else falls.RemoveFromHierarchy();
        }
    }
}
