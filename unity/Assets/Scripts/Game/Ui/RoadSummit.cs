using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The end of a climb, over the town (2026-12-25, his "make it a full game experience"): the tenth fight is won. All his heroes side by side, what the climb
    /// was in three numbers (from the second one on all of them together), and what comes now: the same road once more, harder, with everything he has. The town's Fight banner opens it again until he goes.
    /// The same calm slate as the board after a fight (RoadEnd) since that evening (his "still very mobiley, maybe slightly too childish").
    /// </summary>
    internal sealed class RoadSummit : VisualElement
    {
        internal const float X = 40, Y = 62, W = 1200, H = 628, In = 34, Wide = 102;
        const float Still = .45f;
        /// <summary>So wide is the picture of who comes.</summary>
        const float Seen = 222;
        readonly VisualElement all, falls;
        readonly VisualElement[] everybody = new VisualElement[RoadKits.All.Length];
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

            RoadKit.Frame(all, X, Y, W, H);
            if (first) falls = RoadCut.Part(all, 0, 0, 1280, 720, ctx => RoadEnd.Scraps(ctx, time, X + 14, X + W - 14, Y + 94, 20));
            RoadKit.Name(all, X + In, Y + 17, gains.Climb > 0 ? $"Climb {gains.Climb + 1} won" : "Climb won", 60, RoadKit.Gold);
            RoadKit.Line(all, X + In, Y + 96, W - 2 * In, RoadKit.Bronze);

            // Everybody he has, side by side.
            var team = new List<int>(gains.Team);
            foreach (int k in gains.Rest) team.Add(k);
            for (int i = 0; i < team.Count && i < everybody.Length; i++)
            {
                int kind = team[i];
                bool his = gains.Owns(kind);
                everybody[i] = RoadCut.Part(all, CardX(i), Y + 116, Wide, 248);
                everybody[i].usageHints = UsageHints.DynamicTransform;
                Color light = his ? RoadKit.Ground(kind, true) : RoadKit.ShutLight, dark = his ? RoadKit.Ground(kind, false) : RoadKit.ShutDark, floor = his ? RoadKit.Floor(kind) : RoadKit.ShutFloor;
                float stands = Wide * .5f + RoadTownThing.Light(kind, gains.Holds[kind], Wide - 12, 150);
                RoadCut.Part(everybody[i], 0, 0, Wide, 190, ctx => RoadKit.Pool(ctx, Wide, 190, light, dark, new Vector2(stands, 92), 58, floor, 150));
                RoadTownThing.Picture(everybody[i], Wide * .5f, 168, Wide - 12, 150, kind, gains.Holds[kind], !his);
                RoadKit.Name(everybody[i], 0, 198, ClimbBook.MaskNames[kind], 22, his ? RoadKit.Text : RoadKit.Dim);
                RoadKit.Say(everybody[i], 0, 226, his ? $"Level {gains.StepsOf(kind) + 1}" : "Not here yet", 16, RoadKit.Dim);
            }

            // What it was, and what comes now.
            int stops = 0;
            foreach (int s in gains.Stops) stops += s;
            RoadKit.Line(all, X + In, Y + 376, W - 2 * In);
            Ui.Rect(all, X + In + 332, Y + 396, 1.4f, 104, RoadKit.Hair);
            string far = gains.Climb > 0 ? " so far" : "";
            Tells(0, "Fights" + far, gains.Fights);
            Tells(1, "Paper won" + far, gains.Home);
            Tells(2, "Heavy blows stopped" + far, stops);
            var to = RoadClimbs.Stop(0, gains.Climb + 1);
            bool own = to.Named > 0, news = gains.Climb + 1 == RoadClimbs.OwnFrom;
            Line(0, !own ? $"Climb {gains.Climb + 2}: the ten fights again, harder" : news ? $"Climb {gains.Climb + 2} begins with three new fights" : $"Climb {gains.Climb + 2}: the same ten, harder");
            Line(1, own ? "You see who comes before you choose your team" : "In every fight the big ones resist two heroes");
            Line(2, "You keep heroes, levels, weapons and paper");
            // Who waits in its first one, over the banner that goes there.
            if (own) RoadCrowd.Picture(all, to, X + W - In - Seen, Y + 390, Seen, RoadCrowd.High(Seen));

            const float foot = Y + H - 94;
            RoadKit.Button(all, X + In, foot + 8, 180, 48, RoadKit.Push.Plain, "Stay in town", 20, "road-home", () => { if (time > Still) town(); });
            go = new RoadGo(all, X + W - In - RoadGo.W, foot, "road-again", () => { if (time > Still) { Sfx.Play("click"); again(); } });
            go.Say(0, to, $"Climb {gains.Climb + 2}", RoadCrowd.Name(to) ?? "Begin");
            Step(0);
        }

        /// <summary>The left edge of the one with this number: all of them together are as wide as the lines of the board.</summary>
        internal static float CardX(int i) => X + In + (W - 2 * In - Wide) / (RoadKits.All.Length - 1) * i;

        void Tells(int row, string what, int much)
        {
            RoadKit.Say(all, X + In, Y + 396 + 38 * row, what, 17, RoadKit.Dim);
            RoadKit.Right(all, X + In, Y + 391 + 38 * row, 300, much.ToString(), 24, RoadKit.Text, true);
        }

        void Line(int row, string words) => RoadKit.Say(all, X + In + 366, Y + 395 + 38 * row, words, 18, RoadKit.Text);

        /// <summary>Escape: he stays in the town.</summary>
        public void Back() { if (time > Still) back(); }

        public void Step(float dt)
        {
            time += dt;
            float u = MaskClimbScreen.Smooth(0, 1, Mathf.Clamp01(time / .2f));
            style.opacity = u;
            all.style.translate = new Translate(0, 18 * (1 - u));
            // One after the other they hop into the picture.
            for (int i = 0; i < everybody.Length; i++)
            {
                if (everybody[i] == null) continue;
                float h = Mathf.Clamp01((time - .1f - .07f * i) / .32f);
                everybody[i].style.translate = new Translate(0, 30 * (1 - h) * (1 - h) - 16 * Mathf.Sin(h * Mathf.PI));
                everybody[i].style.opacity = Mathf.Clamp01(h * 3);
            }
            go.Step(dt);
            if (falls != null && falls.parent != null) if (time < RoadEnd.Falls) falls.MarkDirtyRepaint(); else falls.RemoveFromHierarchy();
        }
    }
}
