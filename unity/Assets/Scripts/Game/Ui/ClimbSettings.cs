using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The mask climb's settings (2026-12-20): sound volume, full screen or a window of a few sizes, vertical sync. Kept
    /// on this device in their own PlayerPrefs keys (never in the climb's progress file), applied at once. The climb plays
    /// no music, so there is no music volume. The window mode and size are also remembered by Unity itself between starts
    /// (and a -screen-* start option wins over them), so only the sound and vertical sync are put back at boot.
    /// </summary>
    public static class ClimbSettings
    {
        const string VolumeKey = "climb.volume", VsyncKey = "climb.vsync", WindowKey = "climb.window", WidthKey = "climb.width", HeightKey = "climb.height";

        /// <summary>Sound volume in percent, 0-100 (every sound of the game, through the listener).</summary>
        public static int Volume { get; private set; } = 100;
        /// <summary>Vertical sync on (off by default: the fight sets its own frame cap, two frames per refresh).</summary>
        public static bool Vsync { get; private set; }
        /// <summary>Something changed (the fight re-checks its frame cap).</summary>
        public static event Action Changed;

        /// <summary>Window sizes offered (only those that fit the display are shown).</summary>
        public static readonly Vector2Int[] Sizes = { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };

        static bool loaded;

        /// <summary>Read the kept values and apply the sound and vertical sync (GameRoot at boot).</summary>
        public static void Load()
        {
            loaded = true;
            Volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 100), 0, 100);
            Vsync = PlayerPrefs.GetInt(VsyncKey, 0) == 1;
            AudioListener.volume = Volume / 100f;
            QualitySettings.vSyncCount = Vsync ? 1 : 0;
        }

        static void Ensure() { if (!loaded) Load(); }

        public static void SetVolume(int percent)
        {
            Ensure();
            percent = Mathf.Clamp(percent, 0, 100);
            if (percent == Volume) return;
            Volume = percent;
            AudioListener.volume = Volume / 100f;
            PlayerPrefs.SetInt(VolumeKey, Volume);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void SetVsync(bool on)
        {
            Ensure();
            Vsync = on;
            QualitySettings.vSyncCount = on ? 1 : 0;
            PlayerPrefs.SetInt(VsyncKey, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>The display's own size (full screen is borderless at this size).</summary>
        public static Vector2Int DisplaySize
        {
            get
            {
                var d = Display.main;
                int w = d != null && d.systemWidth > 0 ? d.systemWidth : Screen.currentResolution.width;
                int h = d != null && d.systemHeight > 0 ? d.systemHeight : Screen.currentResolution.height;
                return new Vector2Int(w, h);
            }
        }

        /// <summary>The sizes smaller than the display (a window as big as the screen is the full screen), the largest
        /// three at most; at least the smallest.</summary>
        public static List<Vector2Int> FittingSizes
        {
            get
            {
                var d = DisplaySize;
                var list = new List<Vector2Int>();
                foreach (var s in Sizes) if (s.x < d.x && s.y < d.y) list.Add(s);
                if (list.Count == 0) list.Add(Sizes[0]);
                return list.Count > 3 ? list.GetRange(list.Count - 3, 3) : list;
            }
        }

        /// <summary>The window mode shown: what was last picked here, else what the game runs in now.</summary>
        public static bool Windowed => PlayerPrefs.HasKey(WindowKey) ? PlayerPrefs.GetInt(WindowKey) == 1 : Screen.fullScreenMode == FullScreenMode.Windowed;

        /// <summary>The window size shown: what was last picked here, else the window's size now.</summary>
        public static Vector2Int WindowSize => PlayerPrefs.HasKey(WidthKey)
            ? new Vector2Int(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey))
            : new Vector2Int(Screen.width, Screen.height);

        public static void SetFullScreen()
        {
            var d = DisplaySize;
            PlayerPrefs.SetInt(WindowKey, 0);
            PlayerPrefs.Save();
            if (!Application.isEditor) Screen.SetResolution(d.x, d.y, FullScreenMode.FullScreenWindow);
            Changed?.Invoke();
        }

        public static void SetWindow(Vector2Int size)
        {
            PlayerPrefs.SetInt(WindowKey, 1);
            PlayerPrefs.SetInt(WidthKey, size.x);
            PlayerPrefs.SetInt(HeightKey, size.y);
            PlayerPrefs.Save();
            if (!Application.isEditor) Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
            Changed?.Invoke();
        }

        /// <summary>The window picked last, or the first size that fits (Window pressed with no size kept).</summary>
        public static Vector2Int WindowPick()
        {
            var fit = FittingSizes;
            var now = WindowSize;
            foreach (var s in fit) if (s == now) return s;
            // The middle size that fits: a window, not the whole screen.
            return fit[Mathf.Max(0, fit.Count - 2)];
        }
    }

    /// <summary>
    /// The settings sheet in the climb's paper look, over the title or the pause screen: Sound, Display (full screen or
    /// a window and its size), Vertical sync, and a short list of the keys the climb reads. Changes apply at once; Back
    /// (or Esc, which the screen under it passes on through Close) shuts it.
    /// </summary>
    public sealed class ClimbSettingsPanel : VisualElement
    {
        static readonly Color Cream = Design.Hex(0xfff4dc), Graphite = new Color(.36f, .34f, .33f);
        const float X = 230, Y = 96, W = 820, H = 540;

        readonly Color ink, accent;
        readonly Action closed;
        VisualElement body;
        VisualElement fillBar, knob;
        Label volumeWord;
        bool dragging;

        public static ClimbSettingsPanel Open(VisualElement parent, Color ink, Color accent, Action closed = null)
        {
            var p = new ClimbSettingsPanel(ink, accent, closed);
            parent.Add(p);
            return p;
        }

        ClimbSettingsPanel(Color ink, Color accent, Action closed)
        {
            this.ink = ink;
            this.accent = accent;
            this.closed = closed;
            name = "climb-settings";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            // A cream wash over whatever is under it, so the sheet reads on its own.
            style.backgroundColor = new Color(Cream.r, Cream.g, Cream.b, .72f);
            Build();
        }

        public void Close()
        {
            if (parent == null) return;
            RemoveFromHierarchy();
            closed?.Invoke();
        }

        void Build()
        {
            Clear();
            var sheet = Ui.Rect(this, X, Y, W, H, Color.clear);
            sheet.pickingMode = PickingMode.Position;
            new ClimbBox(sheet, 0, 0, W, H, 16).Set(new Color(Cream.r, Cream.g, Cream.b, .98f), ink, 2.5f);
            var title = Ui.Text(sheet, W * .5f, 46, "Settings", 44, ink, false, .5f, .5f);
            Fonts.Title(title);
            body = Ui.Rect(sheet, 0, 0, W, H, Color.clear);
            Fill();
            var back = PaperUi.Button(sheet, W * .5f, H - 44, "Back", Close, 200, 52, 24, accent, ink);
            back.name = "settings-back";
        }

        /// <summary>The rows, drawn again whenever a choice changes.</summary>
        void Fill()
        {
            body.Clear();
            const float L = 48, ChoiceX = 200;
            // A pencil rule between the settings and the keys.
            Ui.Rect(body, 552, 104, 1.5f, 330, new Color(ink.r, ink.g, ink.b, .25f));

            Heading(L, 118, "Sound");
            MakeSlider(ChoiceX, 118);

            Heading(L, 196, "Display");
            bool windowed = ClimbSettings.Windowed;
            Chip(ChoiceX, 196, 128, "Full screen", !windowed, () => { ClimbSettings.SetFullScreen(); Fill(); }).name = "settings-fullscreen";
            Chip(ChoiceX + 138, 196, 110, "Window", windowed, () => { ClimbSettings.SetWindow(ClimbSettings.WindowPick()); Fill(); }).name = "settings-window";
            if (windowed)
            {
                var now = ClimbSettings.WindowSize;
                float x = ChoiceX;
                foreach (var s in ClimbSettings.FittingSizes)
                {
                    var size = s;
                    Chip(x, 246, 100, $"{s.x} × {s.y}", s == now, () => { ClimbSettings.SetWindow(size); Fill(); }, 15);
                    x += 106;
                }
            }

            Heading(L, 314, "Vertical sync");
            Chip(ChoiceX, 314, 80, "On", ClimbSettings.Vsync, () => { ClimbSettings.SetVsync(true); Fill(); }).name = "settings-vsync-on";
            Chip(ChoiceX + 90, 314, 80, "Off", !ClimbSettings.Vsync, () => { ClimbSettings.SetVsync(false); Fill(); }).name = "settings-vsync-off";
            Ui.Text(body, L, 358, "On: no tearing.  Off: the quickest answer to a click.", 16, Graphite, false, 0, .5f);

            // What the climb reads (no rebinding yet).
            Heading(590, 118, "Keys");
            float y = 160;
            foreach (var (key, what) in new[]
            {
                ("Click a block", "cast it"),
                ("Space", "Defend"),
                ("Hold right mouse", "slow time"),
                ("1  2  3", "pick an upgrade card"),
                ("Esc", "pause"),
            })
            {
                var k = Ui.Text(body, 590, y, key, 18, ink, true, 0, .5f);
                Fonts.Heavy(k);
                Ui.Text(body, 590, y + 22, what, 17, Graphite, false, 0, .5f);
                y += 54;
            }
        }

        void Heading(float x, float y, string text)
        {
            var l = Ui.Text(body, x, y, text, 22, ink, false, 0, .5f);
            Fonts.Title(l);
        }

        /// <summary>A small choice: filled in the accent when picked, cream with an ink rim when not.</summary>
        VisualElement Chip(float x, float cy, float w, string text, bool on, Action pick, float size = 18)
        {
            const float h = 38;
            var b = Ui.Rect(body, x, cy - h * .5f, w, h, Color.clear);
            b.pickingMode = PickingMode.Position;
            var box = new ClimbBox(b, 0, 0, w, h, 9);
            var fill = on ? accent : new Color(Cream.r, Cream.g, Cream.b, .9f);
            box.Set(fill, on ? ink : new Color(ink.r, ink.g, ink.b, .55f), on ? 2 : 1.5f);
            var word = Ui.Text(b, w * .5f, h * .5f, text, size, on ? Cream : ink, false, .5f, .5f);
            Fonts.Title(word);
            if (!on)
            {
                b.RegisterCallback<PointerEnterEvent>(_ => box.Set(Color.Lerp(fill, accent, .2f), ink, 2));
                b.RegisterCallback<PointerLeaveEvent>(_ => box.Set(fill, new Color(ink.r, ink.g, ink.b, .55f), 1.5f));
            }
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                pick();
            });
            return b;
        }

        // --- The volume slider: a pencil track, the accent fill, a round knob; click or drag anywhere on it ---

        const float TrackW = 230;

        void MakeSlider(float x, float cy)
        {
            var hit = Ui.Rect(body, x - 10, cy - 18, TrackW + 20, 36, Color.clear);
            hit.name = "settings-volume";
            hit.pickingMode = PickingMode.Position;
            var track = Ui.Rect(hit, 10, 15, TrackW, 6, new Color(ink.r, ink.g, ink.b, .2f), 3);
            fillBar = Ui.Rect(track, 0, 0, 0, 6, accent, 3);
            knob = Ui.Rect(hit, 0, 7, 22, 22, Color.clear);
            new ClimbBox(knob, 0, 0, 22, 22, 11).Set(Cream, ink, 2);
            volumeWord = Ui.Text(body, x + TrackW + 24, cy, "", 19, ink, true, 0, .5f);
            Fonts.Heavy(volumeWord);
            ShowVolume();
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                dragging = true;
                hit.CapturePointer(e.pointerId);
                SetFrom(e.localPosition.x);
            });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (dragging) SetFrom(e.localPosition.x); });
            hit.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!dragging) return;
                dragging = false;
                hit.ReleasePointer(e.pointerId);
                // A sound at the new volume, so the change is heard.
                Sfx.Play("click");
            });
        }

        void SetFrom(float localX)
        {
            int v = Mathf.RoundToInt(Mathf.Clamp01((localX - 10) / TrackW) * 20) * 5;
            ClimbSettings.SetVolume(v);
            ShowVolume();
        }

        /// <summary>Set the volume as a drag would (the editor's driver).</summary>
        public void DragVolume(int percent)
        {
            ClimbSettings.SetVolume(percent);
            ShowVolume();
        }

        void ShowVolume()
        {
            float u = ClimbSettings.Volume / 100f;
            fillBar.style.width = TrackW * u;
            knob.style.left = TrackW * u;
            volumeWord.text = ClimbSettings.Volume == 0 ? "Off" : ClimbSettings.Volume + "%";
        }
    }
}
