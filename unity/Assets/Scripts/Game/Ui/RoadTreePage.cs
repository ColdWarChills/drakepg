using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What lies over the town and above the bar (RoadDock) when he is in one of its places: the shop, the tree, the fights. RoadTown opens it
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
    /// it grow, and three times it brings a new hero: how far the next one is stands first and biggest, under it who has come already and what is still far.
    /// What it has grown has the tree's own sign: it is no paper he could spend. Gold is only "Choose a new hero", when it is in blossom.
    /// </summary>
    internal sealed class RoadTreePage : IRoadPage
    {
        const float X = 868, Y = 100, W = 392, In = 20, NextY = 134, NextH = 132, Small = 66;
        readonly VisualElement board;
        readonly Func<bool> open;
        readonly RoadKit.Knob knob;
        float shown;

        /// <summary>`open`: it is in blossom, and he has seen it open. `choose`: the gold button.</summary>
        public RoadTreePage(VisualElement on, RoadGains gains, Func<bool> open, Action choose)
        {
            this.open = open;
            int n = RoadGains.Blossoms, came = gains.Joined;
            bool all = gains.Away.Count == 0;
            float rest = all ? NextY : NextY + NextH + (gains.Open ? 80 : 14), high = all ? NextY + 3 * (Small + 8) + 50 : rest + Small + 22;
            board = RoadKit.Frame(on, X, Y, W, high, head: 66);
            board.usageHints = UsageHints.DynamicTransform;
            board.pickingMode = PickingMode.Position;
            board.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            RoadKit.Icon(board, "tree", 20, 11, 48);
            RoadKit.Hard(RoadKit.Say(board, 80, 13, "Great tree", 32, RoadKit.Text, true));
            RoadKit.Lines(board, In + 2, 78, W - 2 * In - 4, "It grows with all paper you bring home, even when you spend it.", 18, RoadKit.Text);
            if (all)
            {
                // Everybody is here: only who they are.
                int k = 0;
                foreach (var guest in RoadKits.Guests) Came(In, NextY + k++ * (Small + 8), W - 2 * In, guest.Kind);
                RoadKit.Mid(board, In, high - 42, W - 2 * In, "All six heroes are here", 20, RoadKit.Green, true);
                Step(0);
                return;
            }
            int ripe = RoadGains.Blossom(came);
            var next = RoadKit.MakeSlot(board, In, NextY, W - 2 * In, NextH, RoadKit.Slot.Up);
            RoadCut.Part(next, 14, 14, 104, 104, ctx => RoadKit.PaintTile(ctx, 104, 104, Design.Hex(0x4a4068), Design.Hex(0x2a2438)));
            RoadKit.Hard(RoadKit.Mid(next, 14, 28, 104, "?", 72, RoadKit.Gold, true));
            const float at = 134;
            RoadKit.Say(next, at, gains.Open ? 34 : 13, gains.Open ? "New hero" : "Next hero", 27, gains.Open ? RoadKit.Gold : RoadKit.Text, true);
            if (gains.Open) RoadKit.Say(next, at, 70, "The tree is in blossom", 18, RoadKit.Text);
            else
            {
                new RoadKit.Meter(next, at, 53, W - 2 * In - at - 16, 24, gains.Home / (float)ripe);
                var row = RoadKit.Row(next, at, 86, 200, 28, Justify.FlexStart);
                row.Add(RoadKit.SignIn("tree", 26));
                row.Add(RoadKit.In($"{gains.Home} / {ripe}", 21, RoadKit.Gold, true, 7));
            }
            if (gains.Open) knob = RoadKit.Button(board, In, NextY + NextH + 11, W - 2 * In, 58, RoadKit.Push.Pay, gains.Away.Count > 1 ? "Choose a new hero" : "See who it is", 25, "road-choose", choose);
            // Who has come already, and what is still far.
            float wide = (W - 2 * In - 8) * .5f;
            int place = 0;
            foreach (var guest in RoadKits.Guests) if (gains.Owns(guest.Kind)) Came(In + place++ * (wide + 8), rest, wide, guest.Kind);
            for (int i = came + 1; i < n; i++)
            {
                var slot = RoadKit.MakeSlot(board, In + place++ * (wide + 8), rest, wide, Small, RoadKit.Slot.Deep);
                RoadKit.Icon(slot, "lock", 12, 15, 34);
                RoadKit.Say(slot, 56, 8, "Another", 18, RoadKit.Dim, true);
                var row = RoadKit.Row(slot, 56, 34, 100, 22, Justify.FlexStart);
                row.Add(RoadKit.SignIn("tree", 21));
                row.Add(RoadKit.In($"{RoadGains.Blossom(i)}", 18, RoadKit.Dim, true, 5));
            }
            Step(0);
        }

        /// <summary>One the tree has brought already.</summary>
        void Came(float x, float y, float w, int kind)
        {
            var slot = RoadKit.MakeSlot(board, x, y, w, Small, RoadKit.Slot.Up);
            RoadKit.Tile(slot, kind, 9, 9, 48, 48);
            RoadKit.Say(slot, 68, 20, ClimbBook.MaskNames[kind], 21, RoadKit.Text, true);
            RoadKit.Icon(slot, "check", w - 36, Small * .5f - 12, 24);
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
