using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The road's settings, on the same slate as every other menu (2026-12-25): how loud it is, full screen or a window and how big, vertical sync, and the keys
    /// there are. On the left what it is, on the right what one sets. A change counts at once, so nothing is left to press for: "Back" is a plain button, and
    /// gold is only what is in use. It shuts the page, or Esc, which the screen under it passes on (Close). The old climb has a page of its own
    /// (ClimbSettingsPanel); both turn the same switches (ClimbSettings).
    /// </summary>
    internal sealed class RoadSettings : VisualElement
    {
        const float W = 640, H = 500, First = 90, Each = 52, Names = 32, Things = 204, Wide = W - Things - Names;
        readonly Action closed;
        /// <summary>The second press of a double click that opened the page is no choice.</summary>
        readonly float born = Time.unscaledTime;
        VisualElement rows;

        public RoadSettings(VisualElement parent, Action closed)
        {
            this.closed = closed;
            name = "road-settings-sheet";
            ClimbSettings.Meet();
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .66f);
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            parent.Add(this);
            var board = RoadKit.Frame(this, 640 - W * .5f, 372 - H * .5f, W, H);
            RoadKit.Name(board, 0, 21, "Settings", 32, RoadKit.Text, W, TextAnchor.UpperCenter);
            RoadKit.Line(board, Names, 70, W - 2 * Names);
            Loud(board, 0, "Effects", "settings-volume", () => ClimbSettings.Volume, ClimbSettings.SetVolume, true);
            Loud(board, 1, "Music", "settings-music", () => ClimbSettings.Music, ClimbSettings.SetMusic, false);
            rows = RoadCut.Part(board, 0, 0, W, H);
            Fill();
            // What the keyboard does.
            float y = First + 5 * Each + 8;
            RoadKit.Line(board, Names, y, W - 2 * Names);
            var keys = RoadKit.Row(board, Names, y + 15, W - 2 * Names, 28, Justify.SpaceBetween);
            foreach (var (key, what) in new[] { ("1 to 9", "Use a block"), ("Space", "Next fight"), ("Esc", "Back or menu") })
            {
                var one = RoadKit.Row(keys, 0, 0, 10, 28);
                one.style.position = Position.Relative;
                one.style.width = StyleKeyword.Auto;
                one.Add(Cap(key));
                one.Add(RoadKit.In(what, 17, RoadKit.Dim, false, 9));
            }
            RoadKit.Button(board, W * .5f - 100, H - 70, 200, 46, RoadKit.Push.Plain, "Back", 20, "settings-back", () => { if (Fresh) Close(); });
        }

        bool Fresh => Time.unscaledTime > born + .3f;

        public void Close()
        {
            if (parent == null) return;
            RemoveFromHierarchy();
            closed?.Invoke();
        }

        /// <summary>A key of the keyboard with what stands on it: a small plate of slate with a thin line.</summary>
        static VisualElement Cap(string key)
        {
            var word = RoadKit.In(key, 16, RoadKit.Text, true);
            var cap = new VisualElement { pickingMode = PickingMode.Ignore };
            cap.style.paddingLeft = cap.style.paddingRight = 11;
            cap.style.height = 28;
            cap.style.justifyContent = Justify.Center;
            cap.generateVisualContent += ctx =>
            {
                float w = cap.layout.width, h = cap.layout.height;
                RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, 3), Design.Hex(0x5a5169));
                RoadCut.Fill(ctx, RoadCut.Box(1.3f, 1.3f, w - 2.6f, h - 2.6f, 2.4f), RoadKit.Head);
            };
            cap.Add(word);
            return cap;
        }

        static float Y(int row) => First + Each * row;

        static void Name(VisualElement on, int row, string what) => RoadKit.Say(on, Names, Y(row) + 13, what, 18, RoadKit.Text);

        /// <summary>What is one of a few: written anew whenever one of them is chosen.</summary>
        void Fill()
        {
            rows.Clear();
            bool window = ClimbSettings.Windowed;
            Name(rows, 2, "Picture");
            Pick(2, 0, 2, "Full screen", !window, "settings-fullscreen", ClimbSettings.SetFullScreen);
            Pick(2, 1, 2, "Window", window, "settings-window", () => ClimbSettings.SetWindow(ClimbSettings.WindowPick()));
            Name(rows, 3, "Size");
            if (window)
            {
                var fit = ClimbSettings.FittingSizes;
                var now = ClimbSettings.WindowSize;
                for (int i = 0; i < fit.Count; i++)
                {
                    var size = fit[i];
                    Pick(3, i, fit.Count, $"{size.x} × {size.y}", size == now, "settings-size-" + i, () => ClimbSettings.SetWindow(size));
                }
            }
            else RoadKit.Say(rows, Things, Y(3) + 13.5f, "As big as your screen", 17, RoadKit.Dim);
            Name(rows, 4, "Vertical sync");
            Pick(4, 0, 2, "On: no tearing", ClimbSettings.Vsync, "settings-vsync-on", () => ClimbSettings.SetVsync(true));
            Pick(4, 1, 2, "Off: quicker", !ClimbSettings.Vsync, "settings-vsync-off", () => ClimbSettings.SetVsync(false));
        }

        /// <summary>One of `of` things side by side; the one in use has the gold line and the check.</summary>
        void Pick(int row, int which, int of, string word, bool on, string id, Action act)
        {
            const float gap = 10, h = 40;
            float w = (Wide - gap * (of - 1)) / of;
            VisualElement slot = on ? RoadKit.MakeSlot(rows, Things + (w + gap) * which, Y(row) + 3, w, h, RoadKit.Slot.On)
                : RoadKit.Tap(rows, Things + (w + gap) * which, Y(row) + 3, w, h, RoadKit.Slot.Up, id, () => { if (!Fresh) return; Sfx.Play("click"); act(); Fill(); });
            var line = RoadKit.Row(slot, 0, 0, w, h);
            if (on) line.Add(RoadKit.SignIn("check", 17));
            line.Add(RoadKit.In(word, of > 2 ? 16 : 18, on ? RoadKit.Text : RoadKit.Dim, true, on ? 7 : 0));
        }

        /// <summary>A thin bar with a small upright plate on it that one pulls: a press or a pull anywhere on it. `click`: it is heard at its
        /// new loudness when it is let go (the music is heard by itself).</summary>
        static void Loud(VisualElement on, int row, string what, string id, Func<int> get, Action<int> set, bool click)
        {
            const float w = Wide - 70, side = 14;
            Name(on, row, what);
            var hit = Ui.Rect(on, Things - side, Y(row), w + 2 * side, 46, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            var bar = new RoadKit.Meter(hit, side, 19, w, 8, 0, RoadKit.Gold);
            var knob = RoadCut.Part(hit, 0, 11, 12, 24, ctx =>
            {
                RoadCut.Fill(ctx, RoadCut.Box(0, 0, 12, 24, 2.5f), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Box(1.5f, 1.5f, 9, 21, 1.8f), RoadKit.Lit);
                RoadCut.Fill(ctx, RoadCut.Box(3, 3, 6, 18, 1.2f), Design.Hex(0x3a3446));
            });
            var word = RoadKit.Right(on, W - Names - 70, Y(row) + 12, 70, "", 18, RoadKit.Text, true);
            bool pulled = false;
            void Show()
            {
                float u = get() / 100f;
                bar.Part = u;
                knob.style.left = side + w * u - 6;
                word.text = get() == 0 ? "Off" : get() + "%";
            }
            void To(float x) { set(Mathf.RoundToInt(Mathf.Clamp01((x - side) / w) * 20) * 5); Show(); }
            Show();
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                pulled = true;
                hit.CapturePointer(e.pointerId);
                To(e.localPosition.x);
            });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (pulled) To(e.localPosition.x); });
            hit.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!pulled) return;
                pulled = false;
                hit.ReleasePointer(e.pointerId);
                if (click) Sfx.Play("click");
            });
        }
    }
}
