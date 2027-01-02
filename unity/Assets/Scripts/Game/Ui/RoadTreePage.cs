using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What lies over the town and under the strip (RoadDock) when he is in one of its places: the shop, the tree, the fights. RoadTown opens it
    /// and closes it; it is one element of its own and nothing else.</summary>
    internal interface IRoadPage
    {
        void Step(float dt);
        /// <summary>Escape: true if it had something of its own to close. If not, the town comes back.</summary>
        bool Back();
        /// <summary>He goes on to another place.</summary>
        void Drop();
    }

    /// <summary>
    /// The great tree seen from near (2026-12-25): the view goes to it, and on a board beside it stands what it is for. All paper that ever came home makes
    /// it grow, and six times it brings a new hero: how far the next one is stands first and biggest, under it who has come already and what is still far.
    /// What it has grown has the tree's own sign: it is no paper he could spend. Gold is only what is there to choose, when it is in blossom. One board without boxes
    /// in it since that evening (his "still very mobiley"): thin lines part what belongs together.
    /// </summary>
    internal sealed class RoadTreePage : IRoadPage
    {
        // Whoever has come, and what is still far, stand two in a line, `Half` apart, the lines `Step1`.
        const float X = 868, Y = 62, W = 392, In = 20, Wide = W - 2 * In, Top = 144, Step1 = 56, Half = 184;
        readonly VisualElement board;
        readonly Func<bool> open;
        readonly RoadKit.Knob knob;
        float shown;

        /// <summary>`open`: it is in blossom, and he has seen it open. `choose`: the gold button.</summary>
        public RoadTreePage(VisualElement on, RoadGains gains, Func<bool> open, Action choose)
        {
            this.open = open;
            int n = RoadGains.Blossoms, came = gains.Joined, place = 0;
            bool all = gains.Away.Count == 0;
            // All but the next one, who stands over them.
            int lines = ((all ? came : n - 1) + 1) / 2;
            float rest = Top + (gains.Open ? 180 : 116), high = all ? Top + lines * Step1 + 48 : rest + 34 + lines * Step1;
            board = RoadKit.Frame(on, X, Y, W, high);
            board.usageHints = UsageHints.DynamicTransform;
            board.pickingMode = PickingMode.Position;
            board.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            RoadKit.Name(board, In, 13, "Great tree", 28, RoadKit.Text);
            RoadKit.Lines(board, In, 65, Wide, "It grows with all paper you bring home, even when you spend it", 17, RoadKit.Text);
            RoadKit.Line(board, In, Top - 20, Wide);
            if (all)
            {
                // Everybody is here: only who they are.
                foreach (var guest in RoadKits.Guests) Came(At(place++, Top - 6), guest.Kind);
                RoadKit.Mid(board, In, high - 44, Wide, "All ten heroes are here", 18, RoadKit.Green, true);
                Step(0);
                return;
            }
            int ripe = RoadGains.Blossom(came);
            const float at = 130, side = 92;
            var who = RoadCut.Part(board, In, Top - 4, side, side, ctx => RoadKit.PaintTile(ctx, side, side, RoadKit.ShutLight, RoadKit.ShutDark));
            RoadKit.Name(who, 0, 12, "?", 56, gains.Open ? RoadKit.Gold : RoadKit.Dim, side, TextAnchor.UpperCenter);
            RoadKit.Name(board, at, gains.Open ? Top + 14 : Top - 2, gains.Open ? RoadDock.NewHero(gains) : "Next hero", 24, RoadKit.Text);
            if (gains.Open) RoadKit.Say(board, at, Top + 46, "The tree is in blossom", 17, RoadKit.Text);
            else
            {
                new RoadKit.Meter(board, at, Top + 36, W - In - at, 16, gains.Home / (float)ripe);
                var row = RoadKit.Row(board, at, Top + 60, W - In - at, 26, Justify.FlexStart);
                row.Add(RoadKit.SignIn("tree", 20));
                row.Add(RoadKit.In($"{gains.Home} / {ripe}", 20, RoadKit.Text, true, 7));
            }
            if (gains.Open) knob = RoadKit.Button(board, In, Top + 104, Wide, 48, RoadKit.Push.Pay, gains.Offered.Count > 1 ? "Choose a new hero" : "See who it is", 22, "road-choose", choose);
            // Who has come already, and what is still far.
            RoadKit.Line(board, In, rest - 12, Wide);
            foreach (var guest in RoadKits.Guests) if (gains.Owns(guest.Kind)) Came(At(place++, rest + 6), guest.Kind);
            for (int i = came + 1; i < n; i++)
            {
                var to = At(place++, rest + 6);
                var shut = RoadCut.Part(board, to.x, to.y, 44, 44, ctx => RoadKit.PaintTile(ctx, 44, 44, RoadKit.ShutLight, RoadKit.ShutDark));
                // (So much paper has come home already: it opens as soon as the one before it is chosen.)
                bool ready = gains.Home >= RoadGains.Blossom(i);
                if (ready) RoadKit.Name(shut, 0, 4, "?", 28, RoadKit.Gold, 44, TextAnchor.UpperCenter);
                else RoadKit.Icon(shut, "lock", 11, 11, 22);
                RoadKit.Say(board, to.x + 56, to.y, "Another", 17, ready ? RoadKit.Text : RoadKit.Dim);
                if (ready) { RoadKit.Say(board, to.x + 56, to.y + 21, "Ready too", 17, RoadKit.Green); continue; }
                var row = RoadKit.Row(board, to.x + 56, to.y + 20, 110, 22, Justify.FlexStart);
                row.Add(RoadKit.SignIn("tree", 18));
                row.Add(RoadKit.In($"{RoadGains.Blossom(i)}", 17, RoadKit.Dim, true, 5));
            }
            Step(0);
        }

        /// <summary>The upper left of this one of them, the first line at `y`.</summary>
        static Vector2 At(int place, float y) => new Vector2(In + place % 2 * Half, y + place / 2 * Step1);

        /// <summary>One the tree has brought already.</summary>
        void Came(Vector2 to, int kind)
        {
            RoadKit.Tile(board, kind, to.x, to.y, 44, 44);
            var row = RoadKit.Row(board, to.x + 56, to.y, Half - 72, 44, Justify.FlexStart);
            row.Add(RoadKit.In(ClimbBook.MaskNames[kind], 20, RoadKit.Text, true));
            row.Add(RoadKit.SignIn("check", 18, 9));
        }

        public bool Back() => false;

        public void Drop() => board.RemoveFromHierarchy();

        public void Step(float dt)
        {
            shown = Mathf.MoveTowards(shown, 1, dt / .22f);
            float u = 1 - Mathf.Pow(1 - shown, 3);
            board.style.opacity = Mathf.Clamp01(shown * 2.2f);
            board.style.translate = new Translate(60 * (1 - u), 0);
            // What still flies to the tree opens it first.
            if (knob != null) knob.Look = open() ? RoadKit.Push.Pay : RoadKit.Push.Off;
        }
    }
}
