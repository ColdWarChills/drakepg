using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Drakepg
{
    /// <summary>
    /// The built game played one step at a time by someone who can only write files and look at pictures (2026-12-22,
    /// scripts/climb_hand.md): `MaskClimb.exe -hand &lt;folder&gt;` waits for `in/001.txt`, does its lines with a mouse and a
    /// keyboard of its own, writes `out/001.jpg`, `out/001_strip.jpg` and last `out/001.txt`, and stands still until
    /// `in/002.txt` is there. On progress files of its own in the folder (-handsave &lt;file&gt; and -roadsave &lt;file&gt; begin from a copy of those).
    /// </summary>
    public sealed class ClimbHand : MonoBehaviour
    {
        const int Rate = 60, PicW = 1280, PicH = 720, SmallW = 640, SmallH = 360, Across = 4, MostSmall = 12, Tap = 6, PerNotch = 4, MostPlay = 40, MostWait = 120;
        const double GiveUpAfter = 30 * 60;

        string folder;
        Mouse mouse;
        Keyboard keyboard;
        MouseState hand;
        VisualElement arrow;
        readonly StringBuilder wrong = new StringBuilder();
        int errors;
        bool quit;

        /// <summary>GameRoot.Start in a build: starts when -hand was given (true), else nothing (false).</summary>
        public static bool FromCommandLine()
        {
            var path = ClimbDev.Has("-hand") ? ClimbDev.After("-hand") : null;
            if (string.IsNullOrEmpty(path)) return false;
            // A test start: its play record says so, or a later chat reads it as his.
            PlayLog.MarkDriven();
            var h = GameRoot.I.gameObject.AddComponent<ClimbHand>();
            h.folder = Path.GetFullPath(path);
            h.StartCoroutine(h.Run());
            return true;
        }

        string In(int n) => Path.Combine(folder, "in", n.ToString("000") + ".txt");
        string Out(int n, string rest) => Path.Combine(folder, "out", n.ToString("000") + rest);

        IEnumerator Run()
        {
            Application.logMessageReceived += OnLog;
            try { MakeFolder(); }
            catch (Exception e)
            {
                Debug.LogError("drakepg: hand: " + e.Message);
                Application.Quit(1);
                yield break;
            }
            Application.runInBackground = true;
            // Frames as fast as they come, each a sixtieth of a second of game time.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.captureDeltaTime = 1f / Rate;
            AudioListener.volume = 0;
            if (!Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-screen-"))) Screen.SetResolution(PicW, PicH, FullScreenMode.Windowed);
            StopGhosting();
            TakeInput();
            GameRoot.I.Go(new RoadTown(), 0);
            // The first screen as it is once it stands: picture 000, so the reader sees where he is before the first command.
            total = 4 * Rate;
            done = 0;
            yield return Frames(total / 2);
            // The window has its size by now: the pointer waits in its middle.
            MoveTo(new Vector2(PicW * .5f, PicH * .5f));
            yield return Frames(total / 2);
            // Already now too: a run that is stopped from outside never comes to its end.
            PutSettings();
            Write(0, false);
            for (int n = 1; !quit; n++)
            {
                string text = WaitFor(In(n));
                if (text == null) { Debug.Log("drakepg: hand: no command for 30 minutes"); break; }
                yield return Do(text);
                Write(n, true);
            }
            Application.Quit(0);
        }

        void MakeFolder()
        {
            Directory.CreateDirectory(folder);
            string ins = Path.Combine(folder, "in"), outs = Path.Combine(folder, "out"), save = Path.Combine(folder, "progress.json");
            // A folder that was played in before: what lies there is set aside, so an old command is never done again.
            if (Directory.Exists(outs) && Directory.GetFiles(outs).Length > 0)
            {
                var old = Path.Combine(folder, "before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                Directory.CreateDirectory(old);
                Directory.Move(outs, Path.Combine(old, "out"));
                if (Directory.Exists(ins)) Directory.Move(ins, Path.Combine(old, "in"));
                foreach (var f in Directory.GetFiles(folder, "progress*.json")) File.Move(f, Path.Combine(old, Path.GetFileName(f)));
            }
            Directory.CreateDirectory(ins);
            Directory.CreateDirectory(outs);
            var from = ClimbDev.Has("-handsave") ? ClimbDev.After("-handsave") : null;
            if (!string.IsNullOrEmpty(from)) File.Copy(from, save, true);
            else if (File.Exists(save)) File.Delete(save);
            ClimbStore.Use(save);
            // The road's own file too: a new player's, or a copy of the one after -roadsave.
            var road = Path.Combine(folder, "progress-road.json");
            var begun = ClimbDev.Has("-roadsave") ? ClimbDev.After("-roadsave") : null;
            if (!string.IsNullOrEmpty(begun)) File.Copy(begun, road, true);
            else if (File.Exists(road)) File.Delete(road);
            RoadStore.Use(road);
        }

        // --- Standing still ---

        /// <summary>The whole game waits here, on the main thread, until the file is there (null: not for half an hour).</summary>
        static string WaitFor(string path)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < GiveUpAfter)
            {
                if (File.Exists(path))
                {
                    // Someone may still be writing it: read once it can be opened alone and has not grown for a moment.
                    try
                    {
                        long size = new FileInfo(path).Length;
                        Thread.Sleep(30);
                        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                            if (size > 0 && f.Length == size)
                                using (var r = new StreamReader(f)) return r.ReadToEnd();
                    }
                    catch (IOException) { }
                }
                Thread.Sleep(20);
            }
            return null;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern void DisableProcessWindowsGhosting();
        // Windows would grey the standing window out as "not responding".
        static void StopGhosting() => DisableProcessWindowsGhosting();
#else
        static void StopGhosting() { }
#endif

        // --- Its own mouse and keyboard ---

        void TakeInput()
        {
            // Read whether or not the window is in front.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var d in InputSystem.devices.ToArray()) InputSystem.DisableDevice(d);
            mouse = InputSystem.AddDevice<Mouse>("Hand mouse");
            keyboard = InputSystem.AddDevice<Keyboard>("Hand keys");
            mouse.MakeCurrent();
            keyboard.MakeCurrent();
            // The PC's own mouse and keys never reach this game, plugged in again or not.
            InputSystem.onDeviceChange += (d, change) =>
            {
                if (d != mouse && d != keyboard && d.enabled && change != InputDeviceChange.Removed && change != InputDeviceChange.Disabled) InputSystem.DisableDevice(d);
            };
            // The interface's own reader of the mouse rests while the window is not in front; this one does not.
            var go = new GameObject("Hand events");
            go.SetActive(false);
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            go.SetActive(true);
            hand.position = ScreenAt(new Vector2(PicW * .5f, PicH * .5f));
            InputSystem.QueueStateEvent(mouse, hand);
            arrow = new VisualElement { name = "hand-pointer", pickingMode = PickingMode.Ignore };
            Ui.Size(arrow, 20, 28);
            arrow.style.position = Position.Absolute;
            arrow.generateVisualContent += DrawArrow;
            GameRoot.I.DesignRoot.Add(arrow);
        }

        static void DrawArrow(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.BeginPath();
            p.MoveTo(new Vector2(1, 1));
            p.LineTo(new Vector2(1, 21));
            p.LineTo(new Vector2(6, 16.5f));
            p.LineTo(new Vector2(9.5f, 24.5f));
            p.LineTo(new Vector2(13, 23));
            p.LineTo(new Vector2(9.5f, 15.5f));
            p.LineTo(new Vector2(16, 15.5f));
            p.ClosePath();
            p.fillColor = Color.white;
            p.Fill();
            p.strokeColor = new Color(.05f, .05f, .08f);
            p.lineWidth = 1.5f;
            p.lineJoin = LineJoin.Round;
            p.Stroke();
        }

        static Vector2 ScreenAt(Vector2 pic) => new Vector2(pic.x * Screen.width / PicW, Screen.height - pic.y * Screen.height / PicH);

        void MoveTo(Vector2 pic)
        {
            var to = ScreenAt(pic);
            hand.delta = to - hand.position;
            hand.position = to;
            InputSystem.QueueStateEvent(mouse, hand);
            hand.delta = Vector2.zero;
        }

        void Hold(MouseButton button, bool down)
        {
            hand = hand.WithButton(button, down);
            InputSystem.QueueStateEvent(mouse, hand);
        }

        void KeyDown(Key key) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        void KeysUp() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        void LateUpdate()
        {
            if (arrow == null) return;
            var root = GameRoot.I.DesignRoot;
            if (root?.panel == null) return;
            var at = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(hand.position.x, Screen.height - hand.position.y)));
            arrow.style.left = at.x - 1;
            arrow.style.top = at.y - 1;
            if (root.IndexOf(arrow) != root.childCount - 1) arrow.BringToFront();
        }

        // --- A command file ---

        sealed class Step { public string Verb; public Vector2 At; public Key Key; public int Frames, Notches; }

        IEnumerator Do(string text)
        {
            wrong.Clear();
            errors = 0;
            var steps = new List<Step>();
            total = 0;
            done = 0;
            int line = 0;
            foreach (var raw in text.Split('\n'))
            {
                line++;
                var words = raw.Trim().Trim('\uFEFF').Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                var s = Read(words);
                if (s == null) { Wrong($"line {line} not understood: {raw.Trim()}"); continue; }
                steps.Add(s);
                total += s.Frames;
            }
            // Music and new sounds stay quiet too.
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) a.mute = true;
            if (total == 0) total = 1;
            foreach (var s in steps)
            {
                switch (s.Verb)
                {
                    case "move": MoveTo(s.At); yield return Frames(s.Frames); break;
                    case "click": yield return Click(s.At, s.Frames); break;
                    case "rightdown": Hold(MouseButton.Right, true); yield return Frames(s.Frames); break;
                    case "rightup": Hold(MouseButton.Right, false); yield return Frames(s.Frames); break;
                    case "wheel":
                        for (int n = Mathf.Abs(s.Notches); n > 0; n--)
                        {
                            hand.scroll = new Vector2(0, s.Notches > 0 ? 120 : -120);
                            InputSystem.QueueStateEvent(mouse, hand);
                            hand.scroll = Vector2.zero;
                            yield return Frames(PerNotch);
                        }
                        break;
                    case "key":
                        KeyDown(s.Key);
                        yield return Frames(3);
                        KeysUp();
                        yield return Frames(s.Frames - 3);
                        break;
                    case "wait": yield return Frames(s.Frames); break;
                    case "play": yield return Play(s.Frames); break;
                    case "quit": quit = true; break;
                }
                if (quit) break;
            }
            // A picture always shows a frame made after the command.
            if (done == 0) yield return Frames(1);
        }

        static Step Read(string[] w)
        {
            string verb = w[0].ToLowerInvariant();
            bool Number(int i, out float v)
            {
                v = 0;
                return i < w.Length && float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
            }
            switch (verb)
            {
                case "move":
                case "click":
                    if (w.Length != 3 || !Number(1, out float x) || !Number(2, out float y) || x < 0 || y < 0 || x >= PicW || y >= PicH) return null;
                    return new Step { Verb = verb, At = new Vector2(x, y), Frames = verb == "click" ? Tap : 2 };
                case "rightdown":
                case "rightup":
                    return w.Length == 1 ? new Step { Verb = verb, Frames = 1 } : null;
                case "wheel":
                    if (w.Length != 2 || !Number(1, out float turn) || turn != Mathf.Round(turn) || turn == 0 || Mathf.Abs(turn) > 20) return null;
                    return new Step { Verb = verb, Notches = (int)turn, Frames = Mathf.Abs((int)turn) * PerNotch };
                case "quit":
                    return w.Length == 1 ? new Step { Verb = verb } : null;
                case "key":
                    if (w.Length != 2) return null;
                    string name = w[1].Length == 1 && char.IsDigit(w[1][0]) ? "Digit" + w[1] : w[1].Equals("Esc", StringComparison.OrdinalIgnoreCase) ? "Escape" : w[1];
                    if (char.IsDigit(name[0]) || !Enum.TryParse(name, true, out Key key) || key == Key.None || key == Key.IMESelected) return null;
                    return new Step { Verb = verb, Key = key, Frames = Tap };
                case "wait":
                case "play":
                    if (w.Length != 2 || !Number(1, out float s) || s <= 0 || s > (verb == "play" ? MostPlay : MostWait)) return null;
                    return new Step { Verb = verb, Frames = Mathf.Max(1, Mathf.RoundToInt(s * Rate)) };
                default:
                    return null;
            }
        }

        IEnumerator Click(Vector2 at, int frames)
        {
            // The pointer is there a frame before the press, as a hand's is.
            MoveTo(at);
            yield return Frames(1);
            Hold(MouseButton.Left, true);
            yield return Frames(2);
            Hold(MouseButton.Left, false);
            yield return Frames(frames - 3);
        }

        void Wrong(string what)
        {
            if (wrong.Length > 0) wrong.Append("; ");
            wrong.Append(what.Replace('\r', ' ').Replace('\n', ' '));
        }

        void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Exception || type == LogType.Error || type == LogType.Assert) && ++errors <= 3) Wrong("game error: " + message);
        }

        // --- The simple caster: the biggest piece about once a second, the first card, the first door ---

        IEnumerator Play(int frames)
        {
            const int Beat = Rate;
            for (int left = frames; left > 0;)
            {
                int beat = Mathf.Min(Beat, left), used = 0;
                left -= beat;
                // Clicks stand a little into their second, so a short beat at the end may have none.
                if (beat > 20)
                {
                    yield return Frames(used = 12);
                    var screen = GameRoot.I.Screen as MaskClimbScreen;
                    var run = screen?.Run;
                    if (run != null && screen.InputEnabled && (screen.Cards || run.SpoilsUp))
                    {
                        KeyDown(Key.Digit1 + (run.Doors.Count > 0 ? 0 : FirstCard(run)));
                        yield return Frames(3);
                        KeysUp();
                        used += 3;
                    }
                    else if (screen != null && screen.TakesBlocks && Biggest(run) is int slot && slot >= 0 && screen.Root.Q("climb-mask-" + slot) is VisualElement tile)
                    {
                        yield return Click(PicOf(tile), Tap);
                        used += Tap;
                    }
                }
                yield return Frames(beat - used);
            }
        }

        static int FirstCard(MaskClimb run)
        {
            for (int i = 0; i < run.Offer.Count && i < 4; i++) if (!run.Offer[i].Taken) return i;
            return 0;
        }

        static int Biggest(MaskClimb run)
        {
            int best = -1, size = 0;
            for (int i = 0; i < run.Row.Count; i += run.Span(i))
            {
                if (run.Row[i].Ice > 0) continue;
                int n = run.Row[i].Big ? 9 : run.Span(i);
                if (n > size) { size = n; best = i; }
            }
            return best;
        }

        static Vector2 PicOf(VisualElement e)
        {
            var all = e.panel.visualTree.layout;
            var at = e.worldBound.center;
            return new Vector2(at.x * PicW / all.width, at.y * PicH / all.height);
        }

        // --- Frames and pictures ---

        int total, done;
        readonly List<Texture2D> strip = new List<Texture2D>();
        Texture2D last;
        static readonly WaitForEndOfFrame end = new WaitForEndOfFrame();

        IEnumerator Frames(int n)
        {
            int count = total * 2 >= Rate ? MostSmall : 0;
            for (int i = 0; i < n; i++)
            {
                yield return end;
                done++;
                if (count > 0 && strip.Count < count && done * count >= total * (strip.Count + 1)) strip.Add(Shot(SmallW, SmallH));
                if (done >= total || quit) { if (last != null) Destroy(last); last = Shot(PicW, PicH); }
            }
        }

        static Texture2D Shot(int w, int h)
        {
            var full = ScreenCapture.CaptureScreenshotAsTexture();
            if (full.width == w && full.height == h) return full;
            var rt = RenderTexture.GetTemporary(w, h, 0);
            // Blit leaves its target active: the screen's own is put back, or the next picture of this frame fails.
            var before = RenderTexture.active;
            Graphics.Blit(full, rt);
            Destroy(full);
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        void Write(int n, bool withStrip)
        {
            string said = wrong.Length > 0 ? wrong.ToString() : "ok";
            try
            {
                if (last == null) last = Shot(PicW, PicH);
                Put(Out(n, ".jpg"), last.EncodeToJPG(92));
                if (withStrip && strip.Count > 0)
                {
                    int down = (strip.Count + Across - 1) / Across;
                    var sheet = new Texture2D(SmallW * Across, SmallH * down, TextureFormat.RGB24, false);
                    sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
                    for (int i = 0; i < strip.Count; i++) sheet.SetPixels32(i % Across * SmallW, (down - 1 - i / Across) * SmallH, SmallW, SmallH, strip[i].GetPixels32());
                    sheet.Apply();
                    Put(Out(n, "_strip.jpg"), sheet.EncodeToJPG(88));
                    Destroy(sheet);
                }
            }
            catch (Exception e) { said += "; picture not written: " + e.Message; }
            foreach (var t in strip) Destroy(t);
            strip.Clear();
            if (last != null) Destroy(last);
            last = null;
            Put(Out(n, ".txt"), Encoding.UTF8.GetBytes(string.Format(CultureInfo.InvariantCulture, "{0:0.00} s  {1}\n", done / (float)Rate, said)));
        }

        // Under another name first, so nobody reads half a file.
        static void Put(string path, byte[] bytes)
        {
            string part = path + ".part";
            File.WriteAllBytes(part, bytes);
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }

        // --- His settings, kept by Unity outside the progress file ---

        // The climb's own, and the window as Unity remembers it between starts.
        static readonly string[] settings = { "climb.volume", "climb.music", "climb.vsync", "climb.window", "climb.width", "climb.height",
            "Screenmanager Resolution Width", "Screenmanager Resolution Height", "Screenmanager Fullscreen mode", "Screenmanager Resolution Use Native",
            "Screenmanager Resolution Window Width", "Screenmanager Resolution Window Height", "Screenmanager Window Position X", "Screenmanager Window Position Y" };
        static readonly Dictionary<string, int> kept = new Dictionary<string, int>();

        /// <summary>Before the game reads them: they are put back when this ends, whatever is clicked meanwhile.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void KeepSettings()
        {
            if (Application.isEditor || !ClimbDev.Has("-hand")) return;
            foreach (var k in settings) if (PlayerPrefs.HasKey(k)) kept[k] = PlayerPrefs.GetInt(k);
            // A first start would fill the whole screen.
            PlayerPrefs.SetInt("climb.window", 1);
            Application.quitting += PutSettings;
        }

        static void PutSettings()
        {
            foreach (var k in settings) if (kept.TryGetValue(k, out int v)) PlayerPrefs.SetInt(k, v); else PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }
    }
}
