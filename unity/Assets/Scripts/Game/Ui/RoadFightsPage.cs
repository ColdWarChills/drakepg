using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The ten fights on their map (2026-12-25): in every place the head of who waits there, under it its number and name. Won ones have a green check, the next one a
    /// gold ring and the word, the later ones lie in the dark with a lock. The chosen one stands on the board beside the map: how strong the team should
    /// be for it and how strong it is, what it pays, and for one that is won the red button.
    /// </summary>
    internal sealed class RoadFightsPage : IRoadPage
    {
        sealed class Place
        {
            public Vector2 At;
            public float R;
            public VisualElement Lifts, Ground, Mark;
            public bool Over;
            public float Lift;
        }

        static readonly Color Sheet = Design.Hex(0xf4e5bd), Won = Design.Hex(0x7ecb45), Dark = Design.Hex(0x4a3f62), Shut = new Color(.42f, .38f, .50f);
        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int> fight;
        readonly VisualElement page, board;
        readonly Place[] places = new Place[10];
        int at;
        float shown, time;

        /// <summary>`ready`: a press counts now. `fight`: he goes to this one, counted from 0.</summary>
        public RoadFightsPage(VisualElement on, RoadGains gains, Func<bool> ready, Action<int> fight)
        {
            (this.gains, this.ready, this.fight) = (gains, ready, fight);
            page = RoadTitle.Ground(on, "bg_road_map");
            string climb = gains.Climb > 0 ? $"Climb {gains.Climb + 1}: " : "";
            RoadTitle.Make(page, climb == "" ? 340 : 400, "fights", "Map", climb + (gains.Top ? (climb == "" ? "All" : "all") + " 10 fights won" : $"{gains.Won} of 10 fights won"));
            at = gains.Next;
            for (int i = 0; i < 10; i++) places[i] = Make(i);
            board = RoadCut.Part(RoadTitle.Board(page), 0, 0, 392, 508);
            Choose(at);
            Step(0);
        }

        static bool Giant(int i) => RoadKits.Foes[RoadKits.Road[i].Face].Boss;
        bool Past(int i) => i < gains.Won;
        bool Later(int i) => i > gains.Won;

        // --- The map ---

        Place Make(int i)
        {
            bool giant = Giant(i), next = i == gains.Won, later = Later(i);
            var p = new Place { At = new Vector2(92 + 77 * i, i % 2 == 0 ? 420 : 262), R = giant ? 44 : next ? 37 : 33 };
            float r = p.R, s = giant ? 80 : next ? 62 : 56;
            // Its middle is (80, 80) of what moves.
            p.Lifts = RoadCut.Part(page, p.At.x - 80, p.At.y - 80, 160, 160);
            p.Lifts.usageHints = UsageHints.DynamicTransform;
            var mid = new Vector2(80, 80);
            p.Ground = RoadCut.Part(p.Lifts, 0, 0, 160, 160, ctx =>
            {
                if (i == at) { RoadCut.Fill(ctx, RoadCut.Circle(mid, r + 9), RoadKit.Ink); RoadCut.Fill(ctx, RoadCut.Circle(mid, r + 6.5f), Color.white); }
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r + 2), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r - .5f), next ? RoadKit.Gold : later ? Dark : Won);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r - (next ? 6.5f : 4.5f)), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r - (next ? 8.5f : 6.5f)), later ? Design.Hex(0x2a2438) : Sheet);
            });
            var head = RoadKit.Pic(p.Lifts, RoadDock.FoeArt(i), 80 - s * .5f, 80 - s * .5f, s, s);
            if (later) head.style.unityBackgroundImageTintColor = Shut;
            new RoadKit.NamePlate(p.Lifts, 80, 80 + r + 5).Say($"<color=#f5c65a>{i + 1}</color>  {RoadDock.Foes[i]}", null, false);
            if (later) RoadKit.Icon(p.Lifts, "lock", 80 + r * .7f - 15, 80 - r * .7f - 17, 30);
            else if (!next)
            {
                RoadCut.Part(p.Lifts, 80 + r * .7f - 15, 80 - r * .7f - 15, 30, 30, ctx =>
                {
                    RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(15, 15), 15), RoadKit.Ink);
                    RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(15, 15), 12.5f), Design.Hex(0x35602a));
                });
                RoadKit.Icon(p.Lifts, "check", 80 + r * .7f - 10, 80 - r * .7f - 10, 20);
            }
            else new RoadKit.Tag(p.Lifts, 80, 80 - r - 24) { Word = "Next" };
            // The chosen one: a pointer comes down on it.
            p.Mark = RoadCut.Part(p.Lifts, 66, 80 - r - (next ? 48 : 34), 28, 22, ctx =>
            {
                RoadCut.Fill(ctx, new[] { new Vector2(0, 0), new Vector2(28, 0), new Vector2(14, 20) }, RoadKit.Ink);
                RoadCut.Fill(ctx, new[] { new Vector2(5, 3), new Vector2(23, 3), new Vector2(14, 15.5f) }, Color.white);
            });
            p.Mark.usageHints = UsageHints.DynamicTransform;
            RoadCut.Feels(page, p.At.x - 66, p.At.y - r - 8, 132, 2 * r + 44, "road-fight-" + (i + 1), o => { p.Over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () =>
            {
                if (!ready()) return;
                Sfx.Play("tap");
                Choose(i);
            });
            return p;
        }

        void Choose(int i)
        {
            int was = at;
            at = i;
            places[was].Ground.MarkDirtyRepaint();
            places[i].Ground.MarkDirtyRepaint();
            for (int k = 0; k < 10; k++) places[k].Mark.style.display = k == i ? DisplayStyle.Flex : DisplayStyle.None;
            Say();
        }

        // --- The board ---

        void Say()
        {
            board.Clear();
            int i = at;
            var stop = gains.Stop(i);
            bool later = Later(i), wood = stop.Place == 0;
            // Who resists whom takes a row of its own, and the picture makes room for it.
            float up = stop.Dull.Length > 0 ? 56 : 0;
            Color light = Design.Hex(later ? 0x3a3450 : wood ? 0x4c7a48 : 0x4a7f86), dark = Design.Hex(later ? 0x2a2438 : wood ? 0x3a6240 : 0x38666f);
            RoadCut.Part(board, 20, 20, 352, 186 - up, ctx => RoadKit.Rays(ctx, 352, 186 - up, light, dark, new Vector2(176, 104 - up * .5f), 16));
            var head = RoadKit.Pic(board, RoadDock.FoeArt(i), 109 + up * .5f, 26, 174 - up, 174 - up);
            if (later) { head.style.unityBackgroundImageTintColor = Shut; RoadKit.Icon(board, "lock", 312, 30, 46); }
            RoadKit.Hard(RoadKit.Say(board, 20, 214 - up, $"Fight {i + 1}", 36, RoadKit.Text, true));
            var who = RoadKit.Row(board, 160, 217 - up, 212, 40, Justify.FlexEnd);
            who.Add(RoadKit.In(RoadDock.Foes[i], 23, RoadKit.Gold, true));
            if (Giant(i)) RoadKit.Right(board, 160, 250 - up, 212, "Giant", 18, RoadKit.Red, true);

            // The weakest of the three is the one that counts.
            int need = stop.Level, low = 99, top = 0;
            foreach (int kind in gains.Team) { int level = gains.Steps[kind] + 1; low = Mathf.Min(low, level); top = Mathf.Max(top, level); }
            Half(20, 280 - up, "fights", "Made for", $"Level {need}", RoadKit.Text);
            Half(200, 280 - up, "team", "Your team", low == top ? $"Level {low}" : $"Level {low}-{top}", low >= need ? RoadKit.Green : RoadKit.Red);
            if (up > 0)
            {
                // Red if one of the three is among them.
                bool hit = Array.Exists(gains.Team, stop.Shrugs);
                var slot = RoadKit.MakeSlot(board, 20, 296, 352, 48);
                RoadKit.Icon(slot, "resist", 12, 8, 32);
                RoadKit.Say(slot, 56, 12, RoadResist.Words(stop), 18, hit ? RoadKit.Red : RoadKit.Dim, true);
                RoadResist.Faces(RoadKit.Row(slot, 220, 3, 122, 42, Justify.FlexEnd), new System.Collections.Generic.List<int>(stop.Dull), 40);
            }
            var pays = RoadKit.MakeSlot(board, 20, 352, 352, 48);
            RoadKit.Icon(pays, "paper", 12, 8, 32);
            RoadKit.Say(pays, 56, 12, "Paper to win", 18, RoadKit.Dim, true);
            RoadKit.Right(pays, 200, 9, 138, $"about {RoadKits.Pays(stop)}", 22, RoadKit.Text, true);

            if (Past(i)) { RoadKit.Button(board, 20, 418, 352, 62, RoadKit.Push.Go, "Fight again", 28, "road-again", () => { if (ready()) fight(i); }); return; }
            if (later)
            {
                var row = RoadKit.Row(board, 20, 424, 352, 48);
                row.Add(RoadKit.SignIn("lock", 30));
                row.Add(RoadKit.In($"After fight {i}", 23, RoadKit.Text, true, 9));
                return;
            }
            Others(i);
        }

        /// <summary>Who comes along with the one the fight is named after: their heads and names, the small ones first.</summary>
        void Others(int i)
        {
            var kinds = new System.Collections.Generic.SortedSet<int>();
            var stop = gains.Stop(i);
            foreach (var wave in stop.Waves) foreach (var (kind, _) in wave) if (kind != stop.Face) kinds.Add(kind);
            if (kinds.Count == 0) return;
            var slot = RoadKit.MakeSlot(board, 20, 408, 352, 82);
            RoadKit.Say(slot, 14, 30, "Also there", 18, RoadKit.Dim, true);
            float x = 344 - 80 * kinds.Count;
            foreach (int kind in kinds)
            {
                // A kind's number is the number of the fight that is named after it.
                RoadKit.Pic(slot, "ui_foe_" + (kind + 1), x + 14, 4, 52, 52);
                RoadKit.Mid(slot, x, 57, 80, RoadDock.Foes[kind], 16, RoadKit.Text);
                x += 80;
            }
        }

        void Half(float x, float y, string sign, string what, string much, Color ink)
        {
            var slot = RoadKit.MakeSlot(board, x, y, 172, 62);
            RoadKit.Icon(slot, sign, 10, 13, 36);
            RoadKit.Say(slot, 56, 7, what, 17, RoadKit.Dim, true);
            RoadKit.Say(slot, 56, 28, much, 24, ink, true);
        }

        // --- The page ---

        public bool Back() => false;
        public void Drop() => page.RemoveFromHierarchy();

        public void Step(float dt)
        {
            time += dt;
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            foreach (var p in places)
            {
                float to = p.Over && ready() ? 1 : 0;
                if (p.Lift == to) continue;
                p.Lift = Mathf.MoveTowards(p.Lift, to, dt * 9);
                p.Lifts.style.scale = new Scale(Vector3.one * (1 + .06f * p.Lift));
            }
            places[at].Mark.style.translate = new Translate(0, -3 * Mathf.Abs(Mathf.Sin(time * 3.2f)));
        }
    }
}
