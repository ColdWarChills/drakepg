#if DRAKEPG_SELFTEST || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A self-test for test builds of the desktop game only: ProjectSetup.BuildWindows(folder, selfTest: true) adds the
    /// DRAKEPG_SELFTEST define; the shipped build has no such code. Started by `drakepg.exe -selftest &lt;folder&gt; &lt;steps&gt;`
    /// (or SelfTest.Run in editor play mode), it presses the game's own buttons by their words, logs the window
    /// (Screen size, mode, display) to folder/log.txt and saves pictures there. `steps`, comma-separated:
    /// title, options, window, borderless (the Options Display row), close, hold (sit still while a script resizes the
    /// window from outside: every new size is logged and pictured), room (a new hero in town), fight (a fight begins),
    /// kill (attack until it ends), quit (back to the title and press Quit). A step that waits for an outside script writes
    /// folder/phase.txt ("window_3": the step and its number among the waits) and goes on when folder/ack_window_3.txt
    /// appears (60 s at most).
    /// </summary>
    public class SelfTest : MonoBehaviour
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        string dir;
        StreamWriter log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FromCommandLine()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-selftest");
            if (i >= 0 && i + 2 < args.Length) Run(args[i + 1], args[i + 2]);
        }

        public static void Run(string folder, string steps)
        {
            var go = new GameObject("selftest");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<SelfTest>();
            t.dir = folder;
            Directory.CreateDirectory(folder);
            t.log = new StreamWriter(Path.Combine(folder, "log.txt"), true) { AutoFlush = true };
            t.StartCoroutine(t.Steps(steps.Split(',')));
            // Never left running: a hard stop.
            if (!Application.isEditor) t.Invoke(nameof(Timeout), 300);
        }

        void Timeout()
        {
            Log("timeout: quitting");
            Application.Quit();
        }

        void Log(string line)
        {
            var s = $"{Time.realtimeSinceStartup:0.0} {line}";
            log.WriteLine(s);
            Debug.Log("selftest: " + s);
        }

        static string State()
        {
            var d = Screen.mainWindowDisplayInfo;
            return $"screen {Screen.width}x{Screen.height} mode {Screen.fullScreenMode} fullScreen {Screen.fullScreen} window at {Screen.mainWindowPosition} " +
                   $"display {d.name} {d.width}x{d.height} work {d.workArea} screen {GameRoot.I?.Screen?.GetType().Name}";
        }

        /// <summary>The player's own picture of this frame; the next step waits until it is taken.</summary>
        IEnumerator Shot(string name)
        {
            GameRoot.I.Snapshot(Path.Combine(dir, name + ".png"));
            Log($"shot {name}: {State()}");
            yield return null;
            yield return null;
        }

        /// <summary>Press an on-screen button by its words, as a click does (the top window's first, then the screen's).</summary>
        bool Click(string words)
        {
            foreach (var b in GameRoot.I.DesignRoot.Query<UiButton>().ToList())
            {
                if (b.panel == null || b.Q<Label>()?.text != words || !b.Enabled) continue;
                b.Click();
                Log("clicked " + words);
                return true;
            }
            Log("no button " + words);
            return false;
        }

        int phases;

        IEnumerator Phase(string name)
        {
            // Numbered, so a step done twice waits twice: phase.txt "window_3" goes on at ack_window_3.txt.
            name = $"{name}_{++phases}";
            var ack = Path.Combine(dir, "ack_" + name + ".txt");
            File.WriteAllText(Path.Combine(dir, "phase.txt"), name);
            Log("phase " + name + ": " + State());
            int w = Screen.width, h = Screen.height;
            for (float t = 0; t < 60 && !File.Exists(ack); t += Time.unscaledDeltaTime)
            {
                if (Screen.width != w || Screen.height != h)
                {
                    w = Screen.width;
                    h = Screen.height;
                    // Two frames for the layout to follow, then the player's own picture of it.
                    yield return null;
                    yield return null;
                    yield return Shot($"{name}_{w}x{h}");
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(dir, "phase.txt"), "");
            Log("phase " + name + " done: " + State());
        }

        IEnumerator Steps(string[] steps)
        {
            Log("start " + string.Join(",", steps) + ": " + State());
            PlayLog.MarkDriven();
            yield return new WaitForSecondsRealtime(2.5f);
            foreach (var step in steps)
            {
                Log("step " + step);
                switch (step)
                {
                    case "title":
                        yield return Shot("title");
                        break;
                    case "options":
                        Click("Options");
                        yield return new WaitForSecondsRealtime(1);
                        yield return Shot("options");
                        break;
                    case "window":
                    case "borderless":
                        Click(step == "window" ? "Window" : "Borderless");
                        yield return new WaitForSecondsRealtime(2);
                        yield return Shot("options_" + step);
                        yield return Phase(step);
                        break;
                    case "close":
                        UiModal.Top?.Close();
                        yield return new WaitForSecondsRealtime(0.6f);
                        break;
                    case "hold":
                        yield return Phase("hold");
                        break;
                    case "room":
                        NewHero();
                        // The carter greets a new hero: say goodbye as a player would.
                        yield return new WaitForSecondsRealtime(4);
                        Click("Goodbye");
                        yield return new WaitForSecondsRealtime(2);
                        yield return Shot("room");
                        break;
                    case "fight":
                        StartFight();
                        yield return new WaitForSecondsRealtime(3);
                        yield return Shot("fight");
                        break;
                    case "kill":
                        for (float t = 0; t < 90 && GameRoot.I.Screen is BattleScreen; t += 0.3f)
                        {
                            PressAttack();
                            yield return new WaitForSecondsRealtime(0.3f);
                        }
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return Shot("after_fight");
                        break;
                    case "quit":
                        while (UiModal.OpenCount > 0) UiModal.Top.Close();
                        if (!(GameRoot.I.Screen is TitleScreen)) GameRoot.I.Go(new TitleScreen(), 0);
                        yield return new WaitForSecondsRealtime(2);
                        yield return Shot("title_quit");
                        Log("quitting by the Quit button");
                        log.Flush();
                        if (!Click("Quit")) Application.Quit();
                        break;
                }
            }
            Log("done");
        }

        /// <summary>A new hero on the prologue road, as the editor's Drive.NewGame("warrior", 1) makes one.</summary>
        static void NewHero()
        {
            var p = Player.CreateNew("Tester", "warrior");
            Features.MarkSkillsSeen(p, true);
            var at = Db.Data.Start.Clone();
            p.Data.Location = at.Clone();
            Session.Start(p, true);
            GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(at.RoomId, (float)at.X, (float)at.Y, true)), 0);
        }

        /// <summary>A fight with the first monster of the prologue road's zone, back to the road after.</summary>
        void StartFight()
        {
            var road = Db.Room(Db.Data.Start.RoomId);
            var zone = road.ZoneId != null ? Db.Zone(road.ZoneId) : null;
            if (zone == null || zone.Encounters.Count == 0) zone = Db.Data.Zones.Find(z => z.Encounters.Count > 0);
            var monster = zone.Encounters[0].MonsterId;
            Log($"fight {monster} in {zone.Id}");
            GameRoot.I.Go(new BattleScreen(new BattleSetup { MonsterId = monster, ZoneId = zone.Id, RoomId = road.Id, X = 640, Y = 600 }), 0);
        }

        /// <summary>The battle menu's first button (Attack), when it can be pressed.</summary>
        static void PressAttack()
        {
            var screen = GameRoot.I.Screen;
            if (!(screen?.GetType().GetField("menuButtons", Any)?.GetValue(screen) is IList buttons) || buttons.Count == 0) return;
            var b = buttons[0];
            var t = b.GetType();
            if ((bool)t.GetField("Enabled").GetValue(b)) ((Action)t.GetField("Run").GetValue(b))();
        }
    }
}
#endif
