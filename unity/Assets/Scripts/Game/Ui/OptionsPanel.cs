using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drakepg
{
    /// <summary>
    /// Options (from the room's Menu, the fight's menu and the title): every game key can be changed (Controls), and the
    /// screen and sound settings (Saves): fullscreen, screen shake, flashes, sound and menu-sound volume, battle speed,
    /// story text, and whether a shop's right-click sale asks first. All kept on this device, not in the save.
    /// </summary>
    public static class OptionsPanel
    {
        const float W = 1160, H = 640;
        static readonly Color Picked = Design.Hex(0x6b5a2e);
        static readonly Color Waiting = Design.Hex(0x8a3a2a);

        public static UiModal Open(Action onClose = null)
        {
            string waiting = null;
            bool? fullscreen = null;
            var modal = new UiModal(W, H, "Options", () =>
            {
                Keys.StopCatching();
                onClose?.Invoke();
            }, log: "options");
            var c = modal.Content;

            void Caption(float x, float y, string text, float size = 18) => Ui.Text(c, x, y, text, size, Palette.TextDim, true, 0, 0.5f);

            void Choices<T>(float x, float y, string title, IList<(string label, T value)> options, T current, Action<T> pick, float w)
            {
                Caption(x, y, title);
                for (int i = 0; i < options.Count; i++)
                {
                    var o = options[i];
                    var picked = EqualityComparer<T>.Default.Equals(o.value, current);
                    new UiButton(c, x + w / 2 + i * (w + 8), y + 34, o.label, () =>
                    {
                        pick(o.value);
                        Saves.SaveSettings();
                        Render();
                    }, w, 38, 17, color: picked ? Picked : (Color?)null);
                }
            }

            void KeyRow(float x, float y, Controls.Action a)
            {
                Ui.Text(c, x, y, a.Name, 19, Palette.Text, false, 0, 0.5f);
                var catching = waiting == a.Id;
                new UiButton(c, x + 200, y, catching ? "Press a key" : Controls.Label(a.Id), () =>
                {
                    waiting = a.Id;
                    Keys.Catch(key =>
                    {
                        waiting = null;
                        if (key != Key.Escape)
                        {
                            var why = Controls.WhyNot(key, a.Id);
                            if (why != null) Ui.Toast(why, Palette.TextBad);
                            else
                            {
                                // Whatever had the key here takes this one's old key.
                                var old = Controls.KeyOf(a.Id);
                                var moved = Controls.Bind(a.Id, key);
                                if (moved == null) Ui.Toast($"{Controls.Name(key)} is taken here.", Palette.TextBad);
                                else if (moved.Count > 0) Ui.Toast($"{string.Join(", ", moved)}: now {Controls.Name(old)}", Palette.TextGood);
                            }
                        }
                        if (!modal.Closed) Render();
                    });
                    Render();
                }, 110, 30, catching ? 15 : 17, color: catching ? Waiting : (Color?)null);
            }

            void Render()
            {
                c.Clear();
                // Keys, in two lists: walking around and in battle.
                Ui.Text(c, 40, 82, "Keys", 24, Palette.Text, true, 0, 0.5f);
                Caption(40, 118, "Around the world", 16);
                Caption(380, 118, "In battle", 16);
                var room = new List<Controls.Action>();
                var battle = new List<Controls.Action>();
                foreach (var a in Controls.All)
                {
                    if ((a.Where & Controls.Where.Room) != 0) room.Add(a);
                    else battle.Add(a);
                }
                // Thirteen rows around the world (the dash and the quick bar's three slots too) above Reset keys; both lists
                // keep one spacing, the last row's key clear of Reset keys.
                const float rowGap = 33;
                for (int i = 0; i < room.Count; i++) KeyRow(40, 156 + i * rowGap, room[i]);
                for (int i = 0; i < battle.Count; i++) KeyRow(380, 156 + i * rowGap, battle[i]);
                var reset = new UiButton(c, 120, 598, "Reset keys", () =>
                {
                    Keys.StopCatching();
                    waiting = null;
                    Controls.Reset();
                    Render();
                }, 160, 40, 17);
                reset.SetEnabled(!Controls.IsDefault);
                Ui.Text(c, 220, 598, "Esc, Enter and the arrows always work; Space is yes in windows.", 15, Palette.TextDim, false, 0, 0.5f);
                // A shop's right-click sale asks first until "Don't ask again" is ticked; On brings the asking back.
                Choices(380, 500, "Ask before a right-click sale", new List<(string, bool)> { ("On", true), ("Off", false) }, Saves.SellAsk, v => Saves.SellAsk = v, 80);

                // Screen and sound.
                const float x = 760;
                Ui.Text(c, x, 82, "Screen and sound", 24, Palette.Text, true, 0, 0.5f);
                // Unity switches fullscreen at the end of the frame, so the page shows the pick, not what Screen says yet.
                // Borderless fills the screen; Window is a normal window that can be resized (Player Settings).
                Choices(x, 124, "Display", new List<(string, bool)> { ("Borderless", true), ("Window", false) }, fullscreen ?? UnityEngine.Screen.fullScreen,
                    v => SetDisplay((fullscreen = v).Value), 112);
                Choices(x, 196, "Screen shake", new List<(string, int)> { ("Full", 0), ("Low", 1), ("Off", 2) }, Saves.Shake, v => Saves.Shake = v, 80);
                Choices(x, 268, "Flashes", new List<(string, int)> { ("Full", 0), ("Soft", 1), ("Off", 2) }, Saves.Flashes, v => Saves.Flashes = v, 80);
                var volumes = new List<(string, int)> { ("Off", 0), ("25%", 25), ("50%", 50), ("75%", 75), ("100%", 100) };
                // The game's sounds (hits, steps, loot, jingles).
                Choices(x, 340, "Game sounds", volumes, Saves.Muted ? 0 : Saves.Volume, v =>
                    {
                        Saves.Muted = v == 0;
                        if (v > 0) Saves.Volume = v;
                        if (v > 0) Sfx.Play("click");
                    }, 64);
                // Clicks, panels, the bag, a shop's coin (Sfx.Menu); the button's own click plays at the new level.
                Choices(x, 412, "Menu sounds", volumes, Saves.MenuVolume, v =>
                    {
                        Saves.MenuVolume = v;
                        Sfx.Menu("click");
                    }, 64);
                // Two short rows share a line, as the paper ones below.
                Choices(x, 484, "Battle speed", new List<(string, int)> { ("x1", 1), ("x2", 2) }, Saves.BattleSpeed, v => Saves.BattleSpeed = v, 80);
                Choices(x + 200, 484, "Story text", new List<(string, bool)> { ("On", true), ("Off", false) }, Saves.StoryText, v => Saves.StoryText = v, 80);
                // The pinned paper doll in fights (testing it: off draws today's hero).
                Choices(x, 556, "Paper hero", new List<(string, bool)> { ("On", true), ("Off", false) }, Saves.PaperHero, v => Saves.PaperHero = v, 80);
                // Hits as cut-paper shapes (off draws the old particles).
                Choices(x + 200, 556, "Paper hits", new List<(string, bool)> { ("On", true), ("Off", false) }, Saves.PaperHits, v => Saves.PaperHits = v, 80);
            }

            Render();
            return modal;
        }

        /// <summary>16:9 window sizes, largest first; Window picks the first that fits well inside the screen.</summary>
        static readonly (int w, int h)[] WindowSizes = { (1920, 1080), (1600, 900), (1280, 720), (960, 540) };

        /// <summary>
        /// Borderless fills the screen the game is on. Window is a 16:9 window inside that screen's free area (not under
        /// the taskbar), centered, so its title bar can be reached: only switching the mode would keep the screen's full
        /// size. Unity remembers both for the next start. The web page and the editor only switch the mode.
        /// </summary>
        public static void SetDisplay(bool borderless)
        {
            if (Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer)
            {
                UnityEngine.Screen.fullScreen = borderless;
                return;
            }
            var display = UnityEngine.Screen.mainWindowDisplayInfo;
            if (borderless)
            {
                UnityEngine.Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
                return;
            }
            var area = display.workArea;
            var (w, h) = WindowSizes[WindowSizes.Length - 1];
            foreach (var s in WindowSizes)
                if (s.w <= area.width * 0.85f && s.h <= area.height * 0.85f)
                {
                    (w, h) = s;
                    break;
                }
            UnityEngine.Screen.SetResolution(w, h, FullScreenMode.Windowed);
            UnityEngine.Screen.MoveMainWindowTo(display, new Vector2Int(area.x + (area.width - w) / 2, area.y + (area.height - h) / 2));
        }
    }
}
