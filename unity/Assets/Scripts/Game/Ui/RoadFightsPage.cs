using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The ten fights on their map (2026-12-25): in every place the head of who waits there, under it its number and name. Won ones have a small tick, the next one a
    /// gold ring and the word, the later ones lie in the dark with a lock. The chosen one has a thin bright line round it and stands on the board beside the map:
    /// how strong the team should be for it and how strong it is, what it pays, who resists whom, who strikes all around where they come from all sides,
    /// and for one that is won a button to fight it again. That is a plain one since that evening: red is the Fight banner alone. A crowd with a name of its own (RoadCrowd)
    /// asks who should go: under its picture a button leads to the heroes.
    /// </summary>
    internal sealed class RoadFightsPage : IRoadPage
    {
        sealed class Place
        {
            public VisualElement Lifts, Ground;
            public RoadKit.NamePlate Name;
            public bool Over;
            public float Lift;
        }

        /// <summary>Where the ten discs are painted on the map (scripts/climb_cards.py): they follow its road, so there is no rule in them.</summary>
        static readonly Vector2[] At =
        {
            new Vector2(92, 492), new Vector2(174, 322), new Vector2(246, 470), new Vector2(323, 300), new Vector2(400, 484),
            new Vector2(477, 312), new Vector2(554, 492), new Vector2(631, 304), new Vector2(708, 470), new Vector2(780, 318)
        };
        static readonly Color Won = RoadKit.Green, Later = Design.Hex(0x5a5169), Bright = Design.Hex(0xfff6df), Shut = new Color(.42f, .38f, .50f);
        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int> fight;
        readonly Action team;
        readonly VisualElement page, board;
        readonly Place[] places = new Place[10];
        int at;
        float shown;

        /// <summary>`ready`: a press counts now. `fight`: he goes to this one, counted from 0. `team`: he wants to see who could go.</summary>
        public RoadFightsPage(VisualElement on, RoadGains gains, Func<bool> ready, Action<int> fight, Action team)
        {
            (this.gains, this.ready, this.fight, this.team) = (gains, ready, fight, team);
            page = RoadTitle.Ground(on, "bg_road_map");
            // (The mountain is not on this map.)
            at = Mathf.Min(gains.Next, places.Length - 1);
            for (int i = 0; i < 10; i++) places[i] = Make(i);
            board = RoadCut.Part(RoadTitle.Board(page), 0, 0, RoadTitle.BoardW, RoadTitle.BoardH);
            Choose(at);
            Step(0);
        }

        bool Giant(int i) => RoadDock.Giant(gains.Stop(i));
        bool Past(int i) => i < gains.Won;
        bool Ahead(int i) => i > gains.Won;

        // --- The map ---

        Place Make(int i)
        {
            var stop = gains.Stop(i);
            bool giant = Giant(i), next = i == gains.Won, later = Ahead(i);
            // `far`: how far what is painted reaches, a giant's ring of rust too: on the map it lies round the fifth and the tenth place, also when others wait there.
            float r = giant ? 44 : 33, far = i == 4 || i == 9 ? 51 : r + 1.5f, s = giant ? 80 : 58;
            var p = new Place();
            // Its middle is (80, 80) of what moves.
            p.Lifts = RoadCut.Part(page, At[i].x - 80, At[i].y - 80, 160, 160);
            p.Lifts.usageHints = UsageHints.DynamicTransform;
            var mid = new Vector2(80, 80);
            p.Ground = RoadCut.Part(p.Lifts, 0, 0, 160, 160, ctx =>
            {
                if (i == at)
                {
                    var line = RoadCut.Circle(mid, far + 3);
                    RoadCut.Rim(ctx, line, RoadKit.Ink, 6);
                    RoadCut.Rim(ctx, line, Bright, 2.4f);
                }
                float ring = next ? 3 : 2.5f;
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r + 1.5f), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r), next ? RoadKit.Gold : later ? Later : Won);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r - ring), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, r - ring - 1.2f), later ? RoadKit.ShutDark : RoadKit.Card);
            });
            var head = RoadKit.Pic(p.Lifts, RoadDock.FoeArt(stop), 80 - s * .5f, 80 - s * .5f, s, s);
            if (later) head.style.unityBackgroundImageTintColor = Shut;
            // The last one's name is longer than there is room for beside the map's edge.
            p.Name = new RoadKit.NamePlate(p.Lifts, i == 9 ? 66 : 80, 80 + far + (giant ? 9 : 8));
            p.Name.Say($"<color=#a9a096>{i + 1}</color> {RoadDock.Foe(stop)}");
            if (next) new RoadKit.Tag(p.Lifts, 80, 80 - far - 31.5f) { Word = "Next" };
            else
            {
                float a = r * .72f;
                RoadCut.Part(p.Lifts, 80 + a - 11, 80 - a - 11, 22, 22, ctx =>
                {
                    RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(11, 11), 11), RoadKit.Ink);
                    RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(11, 11), 9.6f), later ? RoadKit.Head : Design.Hex(0x35482a));
                });
                RoadKit.Icon(p.Lifts, later ? "lock" : "check", 80 + a - 7.5f, 80 - a - 7.5f, 15);
            }
            // (With the label over the next one, and the name under each.)
            float top = far + (next ? 32 : 4);
            RoadCut.Feels(page, At[i].x - 66, At[i].y - top, 132, top + far + 36, "road-fight-" + (i + 1), o => { p.Over = o; p.Name.Lit = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () =>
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
            Say();
        }

        // --- The board ---

        /// <summary>The place of the faces beside "Strike all around", and how big so many of them are there and how far apart: with ten heroes seven strike that way, and their faces lay on the words.</summary>
        internal const float FacesX = 146, FacesW = 226;
        internal static (float size, float gap) Faces(int many) => many > 6 ? (28, 4) : many > 5 ? (32, 5) : (36, 6);

        void Say()
        {
            board.Clear();
            int i = at;
            var stop = gains.Stop(i);
            bool later = Ahead(i), wood = stop.Place == 0;
            // Who resists whom and who strikes all around take a line each, and the picture makes room for them.
            bool ring = stop.Around && RoadStrikes.Shown(gains);
            // (Nobody whom he has not met yet: of those who are not his there is nothing to decide.)
            var dull = RoadResist.His(stop, gains);
            float up = (dull.Count > 0 ? 44 : 0) + (ring ? 44 : 0), high = 226 - up, s = high - 24;
            Color light = later ? RoadKit.ShutLight : Design.Hex(wood ? 0x3d5c44 : 0x3a5f66), dark = later ? RoadKit.ShutDark : Design.Hex(wood ? 0x2a4334 : 0x27454d),
                floor = later ? RoadKit.ShutFloor : Design.Hex(wood ? 0x1d2f28 : 0x1a3038);
            RoadCut.Part(board, 20, 20, 352, high, ctx => RoadKit.Pool(ctx, 352, high, light, dark, new Vector2(176, high * .48f), high * .47f, floor, high - 40));
            // A crowd with a name of its own has its picture there instead of a head; as long as it is far off, its head in the dark like the others.
            string crowd = RoadCrowd.Name(stop);
            if (crowd != null && !later) RoadCrowd.Picture(board, stop, 20, 20, 352, high);
            else
            {
                var head = RoadKit.Pic(board, RoadDock.FoeArt(stop), 196 - s * .5f, 30, s, s);
                if (later) { head.style.unityBackgroundImageTintColor = Shut; RoadKit.Icon(board, "lock", 334, 32, 26); }
            }
            RoadKit.Name(board, 20, 258 - up, $"Fight {i + 1}", 28, RoadKit.Text);
            // On the same line right behind its number: 82 px at the most, for the tenth has none.
            string sort = crowd == null ? RoadDock.Kind(stop) : null;
            if (sort != null) RoadKit.Say(board, 114, 268.4f - up, sort, 17, RoadKit.Text);
            var who = RoadKit.Row(board, 140, 257 - up, 232, 36, Justify.FlexEnd);
            who.Add(RoadKit.In(crowd ?? RoadDock.Foe(stop), 20, RoadKit.Text, true));
            if (Giant(i) && crowd == null) who.Add(RoadKit.In("Giant", 17, RoadKit.Dim, false, 8));
            RoadKit.Line(board, 20, 302 - up, 352);

            // The weakest of the three is the one that counts.
            int need = stop.Level, low = 99, top = 0;
            var steps = RoadTry.Steps(gains, i);
            foreach (int kind in gains.Team) { int level = steps[kind] + 1; low = Mathf.Min(low, level); top = Mathf.Max(top, level); }
            Half(20, 312 - up, "Made for", $"Level {need}", RoadKit.Text);
            Ui.Rect(board, 188, 314 - up, 1.4f, 44, RoadKit.Hair);
            Half(204, 312 - up, "Your team", low == top ? $"Level {low}" : $"Level {low}-{top}", low >= need ? RoadKit.Green : RoadKit.Red);
            RoadKit.Line(board, 20, 370 - up, 352);
            RoadKit.Say(board, 20, 383 - up, "Paper to win", 17, RoadKit.Dim);
            var pays = RoadKit.Row(board, 200, 376 - up, 172, 36, Justify.FlexEnd);
            pays.Add(RoadKit.SignIn("paper", 20));
            pays.Add(RoadKit.In($"about {RoadKits.Pays(stop)}", 20, RoadKit.Text, true, 7));
            if (dull.Count > 0)
            {
                // Red if one of the three is among them.
                bool hit = Array.Exists(gains.Team, stop.Shrugs);
                float y = ring ? 326 : 370;
                RoadKit.Line(board, 20, y, 352);
                RoadKit.Say(board, 20, y + 13, RoadResist.Words(stop), 17, hit ? RoadKit.Red : RoadKit.Dim, hit);
                RoadResist.Faces(RoadKit.Row(board, 232, y + 5, 140, 40, Justify.FlexEnd), dull, 36, 6);
            }
            if (ring)
            {
                RoadKit.Line(board, 20, 370, 352);
                RoadKit.Say(board, 20, 383, "Strike all around", 17, RoadKit.Dim);
                var round = RoadStrikes.Round(gains);
                var (size, gap) = Faces(round.Count);
                RoadResist.Faces(RoadKit.Row(board, FacesX, 375, FacesW, 40, Justify.FlexEnd), round, size, gap);
            }
            RoadKit.Line(board, 20, 420, 352);

            if (Past(i)) { RoadKit.Button(board, 20, 450, 352, 48, RoadKit.Push.Plain, "Fight again", 22, "road-again", () => { if (ready()) fight(i); }); return; }
            if (later)
            {
                var row = RoadKit.Row(board, 20, 450, 352, 48);
                row.Add(RoadKit.SignIn("lock", 22));
                row.Add(RoadKit.In($"After fight {i}", 20, RoadKit.Text, true, 9));
                return;
            }
            Others(stop);
        }

        /// <summary>Who comes along with the one the fight is named after: their heads and names, the small ones first; up to five in a harder climb.</summary>
        void Others(RoadStop stop)
        {
            // (A crowd with a picture of its own: all of them are to be seen there, and it asks who should go.)
            if (stop.Named > 0) { RoadKit.Button(board, 20, 450, 352, 48, RoadKit.Push.Plain, "Change team", 22, "road-change", () => { if (ready()) team(); }); return; }
            var kinds = new SortedSet<int>();
            foreach (var wave in stop.Waves) foreach (var (kind, _) in wave) if (kind != stop.Face) kinds.Add(kind);
            // (Three of the raccoons in one coat: nobody is to notice. From the climb on that calls them by their name nobody is told of a stranger.)
            if (stop.Coat && gains.Climb < RoadClimbs.OwnFrom) kinds.Add(RoadKits.Coat);
            if (kinds.Count == 0) return;
            RoadKit.Say(board, 20, 427, "Also there", 17, RoadKit.Dim);
            float x = 20, wide = 352f / kinds.Count;
            foreach (int kind in kinds)
            {
                // A kind's number is the number of the fight that is named after it.
                RoadKit.Pic(board, "ui_foe_" + (kind + 1), x + wide * .5f - 24, 449, 48, 48);
                RoadKit.Mid(board, x, 499, wide, RoadDock.Foes[kind], 16, RoadKit.Text);
                x += wide;
            }
        }

        void Half(float x, float y, string what, string much, Color ink)
        {
            RoadKit.Say(board, x, y, what, 17, RoadKit.Dim);
            RoadKit.Say(board, x, y + 20, much, 22, ink, true);
        }

        // --- The page ---

        public bool Back() => false;
        public void Drop() => page.RemoveFromHierarchy();

        public void Step(float dt)
        {
            if (shown < 1) { shown = Mathf.MoveTowards(shown, 1, dt / .15f); page.style.opacity = shown; }
            foreach (var p in places)
            {
                float to = p.Over && ready() ? 1 : 0;
                if (p.Lift == to) continue;
                p.Lift = Mathf.MoveTowards(p.Lift, to, dt * 9);
                p.Lifts.style.scale = new Scale(Vector3.one * (1 + .06f * p.Lift));
            }
        }
    }
}
