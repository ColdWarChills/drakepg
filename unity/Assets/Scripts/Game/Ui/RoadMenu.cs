using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The road's one small board, for a stop in a fight and for the menu between two: a word, a thin line, and one button under the other. The first is
    /// where he was.</summary>
    internal sealed class RoadMenu : VisualElement
    {
        const float W = 320, Side = 28, First = 88, Each = 58;
        readonly VisualElement board;
        /// <summary>The lower edge of the last button.</summary>
        readonly float foot;
        VisualElement plate;
        float shown;
        int small;

        public RoadMenu(VisualElement parent, string title, params (string text, string id, bool gold, Action act)[] lines)
        {
            name = "road-menu-sheet";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .66f);
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            parent.Add(this);
            foot = First + Each * lines.Length - 10;
            board = RoadCut.Part(this, 0, 0, W, 0);
            board.usageHints = UsageHints.DynamicTransform;
            Fit();
            RoadKit.Name(board, 0, 21, title, 32, RoadKit.Text, W, TextAnchor.UpperCenter);
            RoadKit.Line(board, Side, 70, W - 2 * Side);
            for (int i = 0; i < lines.Length; i++)
                RoadKit.Button(board, Side, First + Each * i, W - 2 * Side, 48, lines[i].gold ? RoadKit.Push.Pay : RoadKit.Push.Plain, lines[i].text, 20, lines[i].id, lines[i].act);
            Step(0);
        }

        /// <summary>The board is as high as what stands on it, its middle always in the same place.</summary>
        void Fit()
        {
            float high = foot + (small == 0 ? 24 : 44 + 28 * small);
            Ui.Place(board, 640 - W * .5f, Mathf.Round(372 - high * .5f));
            Ui.Size(board, W, high);
            plate?.RemoveFromHierarchy();
            plate = RoadKit.Frame(board, 0, 0, W, high);
            plate.SendToBack();
        }

        /// <summary>A plain small line at the foot of the board, under a thin one, for the editor and a -dev start only. `act` gives back what it says from now on.</summary>
        public void Small(string text, string id, Func<string> act)
        {
            if (small == 0) RoadKit.Line(board, Side, foot + 18, W - 2 * Side);
            var l = RoadKit.Mid(board, Side, foot + 30 + 28 * small++, W - 2 * Side, text, 17, RoadKit.Dim);
            Fit();
            l.name = id;
            l.pickingMode = PickingMode.Position;
            l.RegisterCallback<PointerEnterEvent>(_ => l.style.color = RoadKit.Text);
            l.RegisterCallback<PointerLeaveEvent>(_ => l.style.color = RoadKit.Dim);
            l.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                l.text = act();
            });
        }

        public void Step(float dt)
        {
            shown = Mathf.MoveTowards(shown, 1, dt / .16f);
            float u = MaskClimbScreen.Smooth(0, 1, shown);
            style.opacity = .2f + .8f * u;
            board.style.translate = new Translate(0, 16 * (1 - u));
        }
    }
}
