using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// F11: a note for the designer's play record (Core/PlayLog.cs). The screen is captured first, then a one-line box opens
    /// at the bottom; the game holds still and no key reaches it while the box is up (Keys.Quiet). Enter saves the
    /// picture, the hero, the last minute of the record and the line to PlayLogs/notes; Esc saves nothing. Not shown
    /// anywhere until F11 is pressed.
    /// </summary>
    public static class NoteBox
    {
        const int MaxLength = 300;
        const float W = 720, H = 64;

        enum State { Idle, Capturing, Open }

        static State state;
        static int closedFrame = -1;
        static VisualElement shade, sign;
        static Label textLabel;
        static string value = "";
        static PlayLog.NoteGrab grab;
        static float prevScale = 1, blink, signUntil;
        static bool caret, hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            state = State.Idle;
            closedFrame = -1;
            shade = sign = null;
            textLabel = null;
            value = "";
            grab = null;
            prevScale = 1;
            hooked = false;
        }

        /// <summary>From the F11 press until the frame after the box closes: no screen sees a key.</summary>
        public static bool Busy => state != State.Idle || closedFrame == Time.frameCount;

        public static bool IsOpen => state == State.Open;

        /// <summary>F11 (GameRoot.Update).</summary>
        public static void Press()
        {
            if (state != State.Idle || !PlayLog.Active || GameRoot.I == null || Keys.Catching) return;
            if (!hooked)
            {
                // Play stopped or the game quit with the box up: the clock runs again.
                hooked = true;
                Application.quitting += () => { if (state == State.Open) Close(); };
            }
            state = State.Capturing;
            GameRoot.I.StartCoroutine(Capture());
        }

        static IEnumerator Capture()
        {
            // The finished frame, before the box exists.
            yield return new WaitForEndOfFrame();
            byte[] png = null;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { png = tex.EncodeToPNG(); }
            catch (System.Exception e) { Debug.LogWarning("drakepg: note picture failed: " + e.Message); }
            Object.Destroy(tex);
            grab = PlayLog.Grab(png);
            Show();
        }

        static void Show()
        {
            var root = GameRoot.I.DesignRoot;
            value = "";
            caret = true;
            blink = 0;
            // The hero's name box (new hero screen) stops taking keys.
            NameBox.Focused?.Unfocus();
            // The menus' dim over everything: the game holds still under it and clicks don't reach it.
            shade = new VisualElement { pickingMode = PickingMode.Position, name = "note" };
            Ui.Place(shade, 0, 0);
            Ui.Size(shade, Design.Width, Design.Height);
            shade.style.backgroundColor = new Color(0.13f, 0.1f, 0.07f, 0.45f);
            root.Add(shade);
            var x = (Design.Width - W) / 2;
            // In a room near the bottom; in a battle above the buttons along the bottom.
            var y = GameRoot.I.Screen is BattleScreen ? 460 : Design.Height - H - 30;
            var sheet = Ui.Sheet(shade, x, y, W, H, true, Felt.Patch.Panel(), 417);
            var title = Ui.Text(sheet, 22, H / 2, "Note", 22, Felt.Text, false, 0, 0.5f);
            Fonts.Title(title);
            var field = Ui.Rect(sheet, 90, 13, 430, H - 26, Felt.Cream, 4, 2, Felt.Trim);
            field.style.overflow = Overflow.Hidden;
            textLabel = Ui.Text(field, 10, (H - 26) / 2 - 2, "", 18, Felt.Text, false, 0, 0.5f);
            var hint = Ui.Text(sheet, W - 20, H / 2, "Enter saves, Esc cancels", 15, Felt.TextDim, false, 1, 0.5f);
            Fonts.Bold(hint);
            Paint();
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnText;
            prevScale = Time.timeScale;
            Time.timeScale = 0;
            state = State.Open;
        }

        static void OnText(char c)
        {
            if (state != State.Open || char.IsControl(c) || value.Length >= MaxLength) return;
            value += c;
            caret = true;
            blink = 0;
            Paint();
        }

        static void Paint()
        {
            if (textLabel == null) return;
            // One line: the end of a long note stays in view.
            var shown = value.Length > 44 ? "..." + value.Substring(value.Length - 41) : value;
            textLabel.text = Escape(shown) + (caret ? "|" : "<alpha=#00>|</alpha>");
        }

        /// <summary>Typed text shows as typed, not as rich-text tags.</summary>
        static string Escape(string s) => s.Replace("<", "<noparse><</noparse>");

        /// <summary>Every frame from GameRoot.Update, before the screen: the keys while the box is up, the sign's time.</summary>
        public static void Step()
        {
            if (sign != null && Time.unscaledTime >= signUntil)
            {
                sign.RemoveFromHierarchy();
                sign = null;
            }
            if (state != State.Open) return;
            // Above the screen fade and anything opened meanwhile.
            shade.BringToFront();
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    Close();
                    return;
                }
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    Save();
                    return;
                }
                if (kb.backspaceKey.wasPressedThisFrame && value.Length > 0)
                {
                    value = value.Substring(0, value.Length - 1);
                    caret = true;
                    blink = 0;
                }
            }
            blink += Time.unscaledDeltaTime;
            if (blink >= 0.5f)
            {
                blink = 0;
                caret = !caret;
            }
            Paint();
        }

        static void Save()
        {
            var dir = PlayLog.SaveNote(grab, value);
            Close();
            if (dir != null) ShowSign();
        }

        static void Close()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
            shade?.RemoveFromHierarchy();
            shade = null;
            textLabel = null;
            grab = null;
            Time.timeScale = prevScale;
            state = State.Idle;
            closedFrame = Time.frameCount;
        }

        /// <summary>"Note saved" for about a second (real time, so nothing else's tweens touch it).</summary>
        static void ShowSign()
        {
            sign?.RemoveFromHierarchy();
            const float w = 190, h = 46;
            var s = Ui.Sheet(GameRoot.I.DesignRoot, (Design.Width - w) / 2, Design.Height - h - 40, w, h, false, Felt.Patch.Tag(), 433);
            var label = Ui.Text(s, w / 2, h / 2, "Note saved", 20, Felt.Good, false, 0.5f, 0.5f);
            Fonts.Heavy(label);
            sign = s;
            signUntil = Time.unscaledTime + 1.1f;
        }
    }
}
