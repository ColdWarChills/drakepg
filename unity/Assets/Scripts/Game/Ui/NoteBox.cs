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
        static float prevScale = 1, blink, signUntil, pressedAt;
        static bool caret, paused;
        static int pressId, pressFrame;
        // The keyboard whose typing the box listens to (the current one can change while it is up).
        static Keyboard textKb;
        /// <summary>A capture that never comes back (the frame never finished) gives up after a second and a few frames.</summary>
        const float CaptureTimeout = 1;
        const int CaptureFrames = 5;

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
            paused = false;
            textKb = null;
            // With domain reload off, the last play's handler would stay on the event.
            Application.quitting -= OnQuitting;
        }

        /// <summary>From the F11 press until the frame after the box closes: no screen sees a key.</summary>
        public static bool Busy => state != State.Idle || closedFrame == Time.frameCount;

        public static bool IsOpen => state == State.Open;

        /// <summary>F11 (GameRoot.Update).</summary>
        public static void Press()
        {
            if (state != State.Idle || !PlayLog.Active || GameRoot.I == null || Keys.Catching) return;
            // Play stopped or the game quit with the box up: the clock runs again.
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            state = State.Capturing;
            pressedAt = Time.realtimeSinceStartup;
            pressFrame = Time.frameCount;
            var id = ++pressId;
            try
            {
                GameRoot.I.StartCoroutine(Capture(id));
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        static void OnQuitting()
        {
            if (state != State.Idle) Close();
        }

        static IEnumerator Capture(int id)
        {
            // The finished frame, before the box exists.
            yield return new WaitForEndOfFrame();
            // Given up on (or cancelled) meanwhile: no box.
            if (id != pressId || state != State.Capturing) yield break;
            try
            {
                byte[] png = null;
                try
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    try { png = tex.EncodeToPNG(); }
                    finally { Object.Destroy(tex); }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("drakepg: note picture failed: " + e.Message);
                }
                grab = PlayLog.Grab(png);
                Show();
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>Anything going wrong: the box goes, the keys and the clock come back.</summary>
        static void Fail(System.Exception e)
        {
            Debug.LogException(e);
            Close();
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
            textKb = Keyboard.current;
            if (textKb != null) textKb.onTextInput += OnText;
            prevScale = Time.timeScale;
            Time.timeScale = 0;
            paused = true;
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
            try
            {
                StepBox();
            }
            catch (System.Exception e)
            {
                Fail(e);
            }
        }

        static void StepBox()
        {
            if (sign != null && Time.unscaledTime >= signUntil)
            {
                var s = sign;
                sign = null;
                s.RemoveFromHierarchy();
            }
            if (state == State.Capturing && Time.frameCount - pressFrame > CaptureFrames && Time.realtimeSinceStartup - pressedAt > CaptureTimeout)
            {
                Debug.LogWarning("drakepg: note picture never came; no note.");
                Close();
                return;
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
            string dir = null;
            try
            {
                dir = PlayLog.SaveNote(grab, value);
            }
            finally
            {
                Close();
            }
            if (dir != null) ShowSign();
        }

        /// <summary>The clock and the keys come back first, whatever fails after.</summary>
        static void Close()
        {
            if (paused) Time.timeScale = prevScale;
            paused = false;
            state = State.Idle;
            closedFrame = Time.frameCount;
            var kb = textKb;
            textKb = null;
            var s = shade;
            shade = null;
            textLabel = null;
            grab = null;
            try
            {
                if (kb != null) kb.onTextInput -= OnText;
                s?.RemoveFromHierarchy();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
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
