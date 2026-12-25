using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The road's one small board, for a stop in a fight and for the menu between two: a word, and one button under the other. The first is where he was.</summary>
    internal sealed class RoadMenu : VisualElement
    {
        const float W = 320, Head = 66, Each = 58;
        readonly VisualElement board;
        readonly float foot;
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
            float high = Head + Each * lines.Length + 26;
            foot = 330 + high * .5f;
            board = RoadKit.Frame(this, 640 - W * .5f, 330 - high * .5f, W, high, head: Head);
            board.usageHints = UsageHints.DynamicTransform;
            RoadKit.Hard(RoadKit.Mid(board, 0, 14, W, title, 32, RoadKit.Text, true));
            for (int i = 0; i < lines.Length; i++)
                RoadKit.Button(board, 32, Head + 15 + Each * i, W - 64, 48, lines[i].gold ? RoadKit.Push.Pay : RoadKit.Push.Plain, lines[i].text, 22, lines[i].id, lines[i].act);
            Step(0);
        }

        /// <summary>A small line under the board, for the editor and a -dev start only. `act` gives back what it says from now on.</summary>
        public void Small(string text, string id, Func<string> act)
        {
            var l = RoadKit.Hard(RoadKit.Mid(this, 640 - W * .5f, foot + 16 + 28 * small++, W, text, 17, RoadKit.Dim, true));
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
