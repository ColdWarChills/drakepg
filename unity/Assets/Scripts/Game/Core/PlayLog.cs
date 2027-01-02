using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drakepg
{
    /// <summary>
    /// The play record: what happens while the game is played, one JSON line per event in PlayLogs/&lt;session&gt;.jsonl,
    /// each line appended (the file opened and closed again) as it happens, so stopping play or a crash loses nothing.
    /// Lines carry `t` (seconds since the session began, real time) and `e` (the event). The file is opened by the first
    /// event once a hero is being played. Editor: unity/PlayLogs (outside Assets); a built game: the persistent data
    /// folder; off in a web build. Nothing is sent anywhere. F11 notes: Ui/NoteBox.cs. Pure parts: PlayLogText.
    /// </summary>
    public static class PlayLog
    {
        /// <summary>
        /// Session files and note folders kept; older ones go when a session's file is opened. Driven sessions (editor
        /// checks) and played ones are counted apart, so checks never push out a person's play.
        /// </summary>
        public const int KeepDriven = 50, KeepPlayed = 1000, KeepNotes = 100;
        /// <summary>Picture folders (PlayShots) go with their session; only the newest of each kind keep theirs (checks and played apart).</summary>
        public const int KeepShotsDriven = 10, KeepShotsPlayed = 30;
        /// <summary>A picture when a pick in a fight takes this long, or after this long in one room with no fight, panel or new room; and when the hero's turn comes with HP at or under this share.</summary>
        public static double PickShotAfter = 20, StuckAfter = 120, LowHp = 0.25;
        /// <summary>Seconds the battle menu takes to slide in (a low-HP picture waits for it).</summary>
        const double MenuIn = 0.8;
        /// <summary>A note carries this many seconds of the record before it.</summary>
        public const double TailSeconds = 60;
        /// <summary>No key, click or mouse move for this long = away (an `away` line when input comes back).</summary>
        public const double AwayAfter = 60;
        /// <summary>A frame slower than this counts as slow (under 20 fps); the first second of a room or fight is left out (loading).</summary>
        public const double SlowFrame = 0.05, SettleSeconds = 1;
        /// <summary>The same error message is written this many times at most; all errors, this many.</summary>
        public const int ErrorRepeats = 3, ErrorMax = 200;

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Active => false;
#else
        public static bool Active => !failed;
#endif

        /// <summary>The session is run by the editor helper Drive (a reader can leave it out).</summary>
        public static bool Driven { get; private set; }

        static bool failed, open, begun, ended, drivenWritten;
        static string session, file;
        static double start;
        static readonly List<(double t, string line)> recent = new List<(double, string)>();
        static int notes;
        // Note lines from before a hero was loaded: written right after the session line when the file opens.
        static readonly List<PlayLogText.Line> waiting = new List<PlayLogText.Line>();

        // What the watcher compares each frame.
        static Player hero;
        static double gold;
        static int level;
        static readonly Dictionary<string, string> quests = new Dictionary<string, string>();
        static string cause;

        static string roomId;
        static double roomSince;
        /// <summary>Health potions drunk with the room's potion button in this room visit (the room line of the next room says it).</summary>
        static int roomPotions;

        /// <summary>Frames seen since a room or fight began: how many, how many slow, the worst one.</summary>
        class Frames
        {
            public double Since;
            public int Count, Slow;
            public double Worst;

            public Frames(double since) => Since = since;

            public void Add(double now, double dt, bool watch)
            {
                Count++;
                if (!watch || now - Since < SettleSeconds) return;
                if (dt > SlowFrame) Slow++;
                if (dt > Worst) Worst = dt;
            }

            public PlayLogText.Line Onto(PlayLogText.Line line, double now)
            {
                var s = now - Since;
                return line.Add("fps", s > 0 ? Math.Round(Count / s) : 0).Add("slow", Slow).Add("worst_ms", Math.Round(Worst * 1000));
            }
        }

        class Fight
        {
            public string Monster;
            public double Since;
            public int Turns;
            /// <summary>Items used in the fight (each keeps the turn, Battle.ItemRest).</summary>
            public int Items;
            public double Think, ThinkMax;
            public bool LowShot;
            public readonly Dictionary<string, int> Used = new Dictionary<string, int>();
            public Frames Frames;
        }

        static Fight fight;
        static readonly Dictionary<UiModal, (string name, double at)> panels = new Dictionary<UiModal, (string, double)>();

        // Away time, slow frames, errors.
        static double lastInput;
        static Frames roomFrames;
        static bool inError;
        static int errorTotal;
        static readonly Dictionary<string, int> errorCounts = new Dictionary<string, int>();

        // Pictures: the turn last pictured for a long pick; when the room last had something happen, and if pictured since.
        static double pickShotFor = -1, quietSince;
        static int shots;

        // A hero turn: when the menu came up, and the two sides just before the pick.
        static double readyAt = -1;
        static (double hp, double maxHp, double mp, double foeHp, double foeMax)? before;

        // What the hero wears and carries into battle, for the watcher.
        static readonly Dictionary<string, (string uid, string item)> worn = new Dictionary<string, (string, string)>();
        static readonly List<string> loadout = new List<string>();
        static int learned;

        // Level books (Books.HandOverLevelBook): the one handed over this session, when, and the fights won since; and each
        // newly read skill's fights started since its read (its presses in its first NewSkillFights fights are tagged).
        const int NewSkillFights = 5;
        static string bookGiven;
        static double bookGivenAt;
        static int winsSinceBook;
        static readonly Dictionary<string, int> newSkillFights = new Dictionary<string, int>();

        // The note box (Ui/NoteBox.cs): when it came up this time (-1: not up) and whether its note was saved. A saved
        // note's line carries its own span (at_t to t); a cancelled one gets a `note_cancel` line, so the reader can take
        // every second the box held the game still out of room, fight, panel and pick times.
        static double noteFrom = -1;
        static bool noteSaved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // With domain reload off, the last play's handler would stay on the event.
            Application.quitting -= End;
            Application.logMessageReceived -= OnLog;
            Application.focusChanged -= OnFocus;
            lastInput = 0;
            roomFrames = null;
            inError = false;
            errorTotal = 0;
            errorCounts.Clear();
            readyAt = -1;
            before = null;
            worn.Clear();
            loadout.Clear();
            learned = 0;
            pickShotFor = -1;
            quietSince = 0;
            shots = 0;
            // A check may lower these for one play; every play starts with the real ones.
            PickShotAfter = 20;
            StuckAfter = 120;
            LowHp = 0.25;
            failed = open = begun = ended = drivenWritten = Driven = false;
            session = file = null;
            recent.Clear();
            notes = 0;
            waiting.Clear();
            hero = null;
            quests.Clear();
            cause = null;
            roomId = null;
            roomPotions = 0;
            fight = null;
            panels.Clear();
            bookGiven = null;
            bookGivenAt = 0;
            winsSinceBook = 0;
            newSkillFights.Clear();
            noteFrom = -1;
            noteSaved = false;
            climb = null;
            climbBreaks = climbFloors = 0;
            climbBuffer.Clear();
        }

        /// <summary>Seconds since the session began (real time: battle speed, slow motion and the note pause don't bend it).</summary>
        public static double T => Time.realtimeSinceStartupAsDouble - start;

        public static string Folder
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PlayLogs"));
#else
                return Path.Combine(Application.persistentDataPath, "PlayLogs");
#endif
            }
        }

        public static string NotesFolder => Path.Combine(Folder, "notes");
        public static string SessionName => session;
        public static string FilePath => file;
        public static string Room => roomId;

        /// <summary>GameRoot.Awake: the session's clock and name start now; the file waits for a hero.</summary>
        public static void Begin()
        {
            if (begun) return;
            begun = true;
            start = Time.realtimeSinceStartupAsDouble;
            // The name is settled now (a session started in the same second gets -2, -3 ...), so the file and the note
            // folders made before it opens share it.
            session = PlayLogText.SessionName(DateTime.Now);
            try
            {
                var name = session;
                for (int n = 2; File.Exists(Path.Combine(Folder, name + ".jsonl")); n++) name = $"{session}-{n}";
                session = name;
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: play record name: " + e.Message);
            }
            Application.quitting -= End;
            Application.quitting += End;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
        }

        /// <summary>
        /// An error or exception anywhere in the game while it is played: an `error` line with where it came from (the
        /// same message at most ErrorRepeats times). Never throws, never logs an error itself (that would come back here).
        /// </summary>
        static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (inError || !Active || !begun || ended) return;
            inError = true;
            try
            {
                var key = message ?? "";
                errorCounts.TryGetValue(key, out var n);
                errorCounts[key] = ++n;
                errorTotal++;
                if (n > ErrorRepeats || errorTotal > ErrorMax) return;
                Emit(new PlayLogText.Line(T, "error").Add("type", type.ToString().ToLowerInvariant()).Add("msg", PlayLogText.Cut(message, 300))
                    .Add("at", PlayLogText.FirstFrame(stack)).Add("screen", ScreenName()).Add("room", roomId).Add("n", n), true);
                if (n == 1)
                {
                    var msg = PlayLogText.Cut(message, 120);
                    Shot("error", l => l.Add("msg", msg));
                }
            }
            catch
            {
                // The record must never be why something else breaks.
            }
            finally
            {
                inError = false;
            }
        }

        /// <summary>The game window lost or got back the focus (another window in front: he may be away).</summary>
        static void OnFocus(bool on)
        {
            try
            {
                if (!Active || !begun || ended || !open) return;
                Emit(new PlayLogText.Line(T, "focus").Add("on", on).Add("screen", ScreenName()).Add("room", roomId));
            }
            catch
            {
                // Never let the record break the game.
            }
        }

        static string ScreenName()
        {
            var s = GameRoot.I != null ? GameRoot.I.Screen : null;
            return s?.GetType().Name;
        }

        /// <summary>Drive marks its sessions (a static flag, so a reader can leave bot-driven play out).</summary>
        public static void MarkDriven()
        {
            Driven = true;
            if (open && !drivenWritten)
            {
                drivenWritten = true;
                Emit(new PlayLogText.Line(T, "driven"));
            }
        }

        // --- Writing ---

        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        /// <summary>Write a line. `hold`: if no hero is loaded yet, keep it for when the file opens (notes).</summary>
        static void Emit(PlayLogText.Line line, bool hold = false)
        {
            if (!Active || !begun || ended) return;
            SyncHero();
            if (!open && !Open())
            {
                if (hold && !failed) waiting.Add(line);
                return;
            }
            Append(line.ToString());
        }

        static void Append(string text)
        {
            try
            {
                File.AppendAllText(file, text + "\n", Utf8);
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogWarning("drakepg: play record off: " + e.Message);
                return;
            }
            recent.Add((T, text));
            // Room for a note's tail and a little more.
            var cut = T - TailSeconds * 2;
            if (recent.Count > 0 && recent[0].t < cut) recent.RemoveAll(r => r.t < cut);
        }

        /// <summary>The first event with a hero: the file and its `session` line, then old files past the cap go.</summary>
        static bool Open()
        {
            if (!Session.HasPlayer) return false;
            try
            {
                Directory.CreateDirectory(Folder);
                var name = session;
                for (int n = 2; File.Exists(Path.Combine(Folder, name + ".jsonl")); n++) name = $"{session}-{n}";
                session = name;
                file = Path.Combine(Folder, name + ".jsonl");
                open = true;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogWarning("drakepg: play record off: " + e.Message);
                return false;
            }
            Rebase(Session.Player);
            lastInput = T;
            Stir();
            Append(SessionLine(Session.Player).ToString());
            foreach (var l in waiting) Append(l.ToString());
            waiting.Clear();
            drivenWritten = Driven;
            Prune();
            return true;
        }

        /// <summary>
        /// Another hero is being played (a new game, a loaded save, Start over): a new `session` line, and the last
        /// hero's room and fight end here. Run first by every entry point, before it notes a room or a fight.
        /// </summary>
        static void SyncHero()
        {
            if (!Session.HasPlayer) return;
            var p = Session.Player;
            if (p == hero) return;
            Rebase(p);
            roomId = null;
            roomFrames = null;
            fight = null;
            if (open) Append(SessionLine(p).ToString());
        }

        static PlayLogText.Line SessionLine(Player p) => new PlayLogText.Line(T, "session")
            .Add("at", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
            .Add("hero", p.Name).Add("cls", p.Data.ClassId).Add("lv", p.Level).Add("room", p.Data.Location?.RoomId)
            .Add("gold", p.Gold).Add("save", Db.Data.SaveVersion).Add("cheats", Cheats.Unlocked).Add("driven", Driven)
            .Add("editor", Application.isEditor).Add("screen", $"{UnityEngine.Screen.width}x{UnityEngine.Screen.height}");

        static void Prune()
        {
            try
            {
                var mine = Path.GetFileName(file);
                bool WasDriven(string n)
                {
                    if (n == mine) return Driven;
                    // Unreadable = kept as played (the safe side).
                    try { return PlayLogText.IsDriven(File.ReadLines(Path.Combine(Folder, n))); }
                    catch { return false; }
                }
                foreach (var n in PlayLogText.PastCap(Directory.GetFiles(Folder).Select(Path.GetFileName), WasDriven, KeepDriven, KeepPlayed))
                    if (n != mine) File.Delete(Path.Combine(Folder, n));
                // Pictures go with their session, and only the newest KeepShotSessions sessions keep theirs.
                var shotsDir = Path.Combine(Folder, "shots");
                if (Directory.Exists(shotsDir))
                {
                    var stems = Directory.GetDirectories(shotsDir).Select(Path.GetFileName).ToList();
                    var gone = new HashSet<string>(stems.Where(st => !File.Exists(Path.Combine(Folder, st + ".jsonl"))));
                    var kept = stems.Where(st => !gone.Contains(st)).Select(st => st + ".jsonl");
                    foreach (var n in PlayLogText.PastCap(kept, WasDriven, KeepShotsDriven, KeepShotsPlayed)) gone.Add(n.Substring(0, n.Length - ".jsonl".Length));
                    gone.Remove(session);
                    foreach (var st in gone) Directory.Delete(Path.Combine(shotsDir, st), true);
                }
                if (Directory.Exists(NotesFolder))
                    foreach (var n in PlayLogText.PastCap(Directory.GetDirectories(NotesFolder).Select(Path.GetFileName), KeepNotes, true))
                        Directory.Delete(Path.Combine(NotesFolder, n), true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: could not clear old play records: " + e.Message);
            }
        }

        /// <summary>Lines of the last `TailSeconds`, for a note.</summary>
        public static List<string> Tail() => PlayLogText.Tail(recent, T, TailSeconds);

        // --- The watcher (GameRoot.LateUpdate): gold, level and quest steps, whatever changed them ---

        static void Rebase(Player p)
        {
            hero = p;
            gold = p.Gold;
            level = p.Level;
            quests.Clear();
            foreach (var kv in p.Data.Quests) quests[kv.Key] = kv.Value?.Status;
            cause = null;
            worn.Clear();
            if (p.Data.Equipment != null)
                foreach (var kv in p.Data.Equipment) worn[kv.Key] = (kv.Value?.Uid, kv.Value?.ItemId);
            loadout.Clear();
            if (p.Data.Loadout != null) loadout.AddRange(p.Data.Loadout);
            learned = p.Data.Learned?.Count ?? 0;
        }

        /// <summary>
        /// What the next gold change is (shop_buy, fight, coach ...), said by the code just before it pays or charges. A
        /// change already waiting is written first, so a hint never names someone else's change; it lasts one check.
        /// </summary>
        public static void Cause(string source)
        {
            if (!Active || !begun || ended || !Session.HasPlayer) return;
            // A new hero is rebased (no diff against the last one); the same one's waiting change is written first.
            SyncHero();
            CheckGold();
            cause = source;
        }

        public static void Step()
        {
            if (!Active || !begun || ended) return;
            if (open) Watch();
            if (!Session.HasPlayer) return;
            var p = Session.Player;
            if (p != hero)
            {
                // A new hero (a new game, a loaded save): no diff against the last one.
                SyncHero();
                return;
            }
            CheckGold();
            cause = null;
            if (p.Level != level)
            {
                if (p.Level > level) Emit(new PlayLogText.Line(T, "level").Add("lv", p.Level).Add("from", level));
                level = p.Level;
            }
            CheckGear(p);
            List<(string id, string status, string was)> changed = null;
            foreach (var kv in p.Data.Quests)
            {
                var status = kv.Value?.Status;
                quests.TryGetValue(kv.Key, out var was);
                if (was == status && quests.ContainsKey(kv.Key)) continue;
                (changed ??= new List<(string, string, string)>()).Add((kv.Key, status, was));
            }
            if (changed == null) return;
            foreach (var (id, status, was) in changed)
            {
                quests[id] = status;
                Emit(new PlayLogText.Line(T, "quest").Add("id", id).Add("status", status).Add("was", was));
            }
        }

        /// <summary>Each frame: input after a long quiet (an `away` line), and the frame's time for the room and the fight.</summary>
        static void Watch()
        {
            var now = T;
            NoteEdges(now);
            if (AnyInput())
            {
                if (now - lastInput >= AwayAfter)
                {
                    Emit(new PlayLogText.Line(now, "away").Add("from", Math.Round(lastInput, 1)).Add("s", Math.Round(now - lastInput, 1)).Add("room", roomId).Add("screen", ScreenName()));
                    // Back from away: the quiet stretch in the room starts again.
                    Stir();
                }
                lastInput = now;
            }
            var dt = Time.unscaledDeltaTime;
            var here = now - lastInput < AwayAfter;
            // Slow frames count only while he is there and the window has the focus, and not a picture's own frame.
            var watch = Application.isFocused && here && Time.frameCount > PlayShots.IgnoreFramesUntil;
            roomFrames?.Add(now, dt, watch);
            fight?.Frames?.Add(now, dt, watch);
            if (!here || NoteBox.Busy) return;
            // A pick that is taking long: once per turn (a refused picture is asked for again next frame).
            if (fight != null && readyAt >= 0 && pickShotFor != readyAt && now - readyAt >= PickShotAfter)
            {
                var mon = fight.Monster;
                var turn = fight.Turns + 1;
                var think = now - readyAt;
                if (Shot("long_pick", l => l.Add("mon", mon).Add("turn", turn).Add("think", Math.Round(think, 1)))) pickShotFor = readyAt;
            }
            // His turn with little HP left, once the menu has slid in; asked for each frame of the turn until one is taken.
            if (fight != null && readyAt >= 0 && now - readyAt >= MenuIn && !fight.LowShot && Session.HasPlayer)
            {
                var p = Session.Player;
                if (p.MaxHp > 0 && p.Hp > 0 && p.Hp / p.MaxHp <= LowHp)
                {
                    var mon = fight.Monster;
                    var hp = Math.Round(p.Hp);
                    var max = Math.Round(p.MaxHp);
                    if (Shot("low_hp", l => l.Add("mon", mon).Add("hp", hp).Add("max_hp", max))) fight.LowShot = true;
                }
            }
        }

        /// <summary>The note box coming up and going away; one that went without a saved note leaves a `note_cancel` line.</summary>
        static void NoteEdges(double now)
        {
            var up = NoteBox.Busy;
            if (up && noteFrom < 0)
            {
                noteFrom = now;
                noteSaved = false;
            }
            else if (!up && noteFrom >= 0)
            {
                if (!noteSaved) Emit(new PlayLogText.Line(now, "note_cancel").Add("at_t", Math.Round(noteFrom, 1)).Add("room", roomId));
                noteFrom = -1;
            }
        }

        /// <summary>Something happened in the room (entered, a fight, a panel, back from away): the quiet stretch starts again.</summary>
        static void Stir()
        {
            quietSince = T;
        }

        /// <summary>
        /// Ask PlayShots for a picture of this moment; when it is saved, a `shot` line with where it is and `fields`.
        /// False when refused (limits, spacing, the note box): nothing is written, and the caller may ask again. Never throws.
        /// </summary>
        static bool Shot(string kind, Func<PlayLogText.Line, PlayLogText.Line> fields = null)
        {
            try
            {
                if (!Active || !open || ended) return false;
                var at = T;
                var room = roomId;
                var screen = ScreenName();
                var sess = session;
                return PlayShots.Take(kind, at, (jpg, ms) =>
                {
                    if (jpg == null || ended || sess != session) return;
                    var dir = Path.Combine(Folder, "shots", sess);
                    Directory.CreateDirectory(dir);
                    shots++;
                    var name = $"{shots:00}_{kind}_{(int)at}s.jpg";
                    File.WriteAllBytes(Path.Combine(dir, name), jpg);
                    var line = new PlayLogText.Line(T, "shot").Add("kind", kind).Add("file", $"shots/{sess}/{name}").Add("at_t", Math.Round(at, 1))
                        .Add("room", room).Add("screen", screen).Add("ms", Math.Round(ms));
                    Emit(fields != null ? fields(line) : line);
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: play record picture: " + e.Message);
                return false;
            }
        }

        static bool AnyInput()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.isPressed) return true;
            var m = Mouse.current;
            return m != null && (m.leftButton.isPressed || m.rightButton.isPressed || m.delta.ReadValue().sqrMagnitude > 0.01f || m.scroll.ReadValue().sqrMagnitude > 0.01f);
        }

        /// <summary>Gear put on or taken off (`equip`), the skills carried into battle (`loadout`), skills learned from books (`learn`).</summary>
        static void CheckGear(Player p)
        {
            var eq = p.Data.Equipment;
            if (eq != null)
                foreach (var kv in eq)
                {
                    var g = kv.Value;
                    var has = worn.TryGetValue(kv.Key, out var was);
                    if (has ? was.uid == g?.Uid : g == null)
                    {
                        if (!has) worn[kv.Key] = (null, null);
                        continue;
                    }
                    worn[kv.Key] = (g?.Uid, g?.ItemId);
                    var line = new PlayLogText.Line(T, "equip").Add("slot", kv.Key).Add("item", g?.ItemId).Add("was", was.item);
                    if (g?.Rolls != null && g.Rolls.Count > 0) line.Add("roll", Math.Round(g.Rolls.Values.Average()));
                    if (g?.Reworks is int r && r > 0) line.Add("reworks", r);
                    Emit(line.Add("screen", ScreenName()));
                }
            var lo = p.Data.Loadout;
            if (lo != null && !lo.SequenceEqual(loadout))
            {
                loadout.Clear();
                loadout.AddRange(lo);
                Emit(new PlayLogText.Line(T, "loadout").Add("skills", loadout));
            }
            var ln = p.Data.Learned?.Count ?? 0;
            if (ln != learned)
            {
                if (ln > learned) Emit(new PlayLogText.Line(T, "learn").Add("skills", p.Data.Learned.Skip(learned).ToList()));
                learned = ln;
            }
        }

        static void CheckGold()
        {
            var now = hero.Gold;
            var d = now - gold;
            if (Math.Abs(d) < 1e-9) return;
            gold = now;
            Emit(new PlayLogText.Line(T, "gold").Add("d", d).Add("total", now).Add("src", cause ?? Context()));
        }

        /// <summary>A change no code named: unknown (never a guess).</summary>
        static string Context() => "unknown";

        // --- Events the screens report ---

        /// <summary>RoomScreen.Enter. Coming back from a fight in the same room is the same visit.</summary>
        public static void EnterRoom(string id, string via)
        {
            if (!Active || !begun || ended) return;
            SyncHero();
            if (id == roomId) return;
            var p = Session.HasPlayer ? Session.Player : null;
            var line = new PlayLogText.Line(T, "room").Add("to", id).Add("from", roomId).Add("s", roomId != null ? Math.Round(T - roomSince, 1) : 0).Add("via", via)
                .Add("potion_btn", roomId != null ? roomPotions : 0);
            if (p != null) line.Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp));
            // The room just left: its frames (fights in it included).
            if (roomId != null && roomFrames != null) roomFrames.Onto(line, T);
            roomPotions = 0;
            roomId = id;
            roomSince = T;
            roomFrames = new Frames(T);
            Stir();
            Emit(line);
        }

        /// <summary>RoomScreen: a health potion drunk with the room's potion button (counted on the next room line).</summary>
        public static void RoomPotion() => roomPotions++;

        /// <summary>
        /// A potion drunk outside a fight (a fight's own items are on its turn lines): `where` bag (InventoryPanel) or room
        /// (the quick bar's health or mana slot, or its key), with the HP and MP it gave.
        /// </summary>
        public static void Drink(string itemId, string where, double hp, double mp)
        {
            if (!Active || !begun || ended || itemId == null) return;
            Emit(new PlayLogText.Line(T, "drink").Add("item", itemId).Add("where", where).Add("room", roomId).Add("hp", Math.Round(hp)).Add("mp", Math.Round(mp)));
        }

        /// <summary>GuildPanel: a hunt taken from the board (its key, kind and rank).</summary>
        public static void HuntTaken(string key, string kind, int rank)
        {
            if (!Active || !begun || ended || key == null) return;
            Emit(new PlayLogText.Line(T, "hunt_take").Add("key", key).Add("kind", kind).Add("rank", rank).Add("room", roomId));
        }

        static Dictionary<string, int> Potions(Player p)
        {
            var d = new Dictionary<string, int>();
            foreach (var e in p.Data.Inventory)
            {
                var def = Db.Item(e.ItemId);
                if (def != null && def.Type == "consumable") d[e.ItemId] = (d.TryGetValue(e.ItemId, out var n) ? n : 0) + e.Qty;
            }
            return d;
        }

        static string Kind(MonsterDef m, BattleSetup b)
        {
            if (m.Tower != null) return "tower";
            if (m.IsHeroic) return "heroic";
            if (m.Boss) return "boss";
            if (m.Elite != null) return "elite";
            if (m.Lucky) return "lucky";
            if (b.Mimic) return "mimic";
            return m.Tough ? "tough" : "normal";
        }

        /// <summary>BattleScreen.Enter, once the monster is made.</summary>
        public static void FightStart(BattleSetup b, MonsterDef m, Player p)
        {
            if (!Active || !begun || ended) return;
            SyncHero();
            fight = new Fight { Monster = m.Id, Since = T, Frames = new Frames(T) };
            // One more fight for each newly read skill; past NewSkillFights its presses are no longer tagged.
            foreach (var id in newSkillFights.Keys.ToList())
            {
                if (newSkillFights[id] >= NewSkillFights) newSkillFights.Remove(id);
                else newSkillFights[id]++;
            }
            readyAt = -1;
            before = null;
            Stir();
            var line = new PlayLogText.Line(T, "fight_start").Add("room", b.RoomId).Add("mon", m.Id).Add("lv", m.Level).Add("kind", Kind(m, b));
            if (m.Elite != null) line.Add("affix", m.Elite.Affix);
            if (m.Tower != null) line.Add("floor", m.Tower.Floor);
            line.Add("hero_lv", p.Level).Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp))
                .Add("max_mp", Math.Round(p.MaxMp)).Add("potions", Potions(p));
            Emit(line);
        }

        /// <summary>
        /// The hero did something: attack, defend, flee, swap, skill:id, item:id. `free`: an item that didn't end the turn
        /// (every item, Battle.ItemRest): its line says so and it is not counted as a turn (the next pick has the same `n`).
        /// </summary>
        public static void Used(string what, bool free = false)
        {
            try
            {
                if (fight == null || what == null) return;
                fight.Used[what] = (fight.Used.TryGetValue(what, out var n) ? n : 0) + 1;
                if (what.StartsWith("item:")) fight.Items++;
                if (!free) fight.Turns++;
                // One line per hero pick: what, seconds to pick it, both sides just before.
                var line = new PlayLogText.Line(T, "turn").Add("n", free ? fight.Turns + 1 : fight.Turns).Add("use", what);
                if (free) line.Add("free", true);
                // A skill read from a level book, pressed in one of its first fights: which fight since the read (1-5).
                if (what.StartsWith("skill:") && newSkillFights.TryGetValue(what.Substring(6), out var nth) && nth > 0) line.Add("new_skill_fight", nth);
                if (readyAt >= 0)
                {
                    var think = T - readyAt;
                    line.Add("think", Math.Round(think, 1));
                    // Thinking stops counting at the away mark (he left mid-turn).
                    think = Math.Min(think, AwayAfter);
                    fight.Think += think;
                    if (think > fight.ThinkMax) fight.ThinkMax = think;
                }
                if (before.HasValue)
                {
                    var b = before.Value;
                    line.Add("hp", Math.Round(b.hp)).Add("max_hp", Math.Round(b.maxHp)).Add("mp", Math.Round(b.mp))
                        .Add("foe_hp", Math.Round(b.foeHp)).Add("foe_max", Math.Round(b.foeMax));
                }
                readyAt = -1;
                before = null;
                Emit(line);
            }
            catch
            {
                // A fight must never stop because of the record.
            }
        }

        /// <summary>BattleScreen: the hero's menu is up and waiting for a pick (the think clock starts).</summary>
        public static void Ready()
        {
            try
            {
                // His menu is up: the think clock starts (and Watch may picture a low-HP turn).
                if (fight != null) readyAt = T;
            }
            catch
            {
                readyAt = -1;
            }
        }

        /// <summary>BattleScreen.Act, before the pick is played: both sides as he saw them when he chose.</summary>
        public static void Before(Battle b)
        {
            try
            {
                before = fight != null && b != null ? (b.Player.Hp, b.Player.MaxHp, b.Player.Mp, b.Enemy.Hp, b.Enemy.MaxHp) : ((double, double, double, double, double)?)null;
            }
            catch
            {
                before = null;
            }
        }

        /// <summary>
        /// The fight is over (BattleScreen.Finish, before rewards land and HP is restored). `result` win, lose, flee,
        /// escaped (the monster ran), or left (the screen closed mid-fight).
        /// </summary>
        /// <summary>The fight's end line; a loss (`death`) adds the gold it took and the room he wakes in.</summary>
        public static void FightEnd(string result, Player p, int turns, double xp, double goldWon, IEnumerable<string> drops, Travel.Death death = null)
        {
            if (!Active || fight == null) return;
            var f = fight;
            fight = null;
            if (result == "win" && bookGiven != null) winsSinceBook++;
            Stir();
            var line = new PlayLogText.Line(T, "fight_end").Add("mon", f.Monster).Add("result", result).Add("turns", turns).Add("s", Math.Round(T - f.Since, 1))
                .Add("speed", Saves.BattleSpeed).Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp))
                .Add("potions", Potions(p)).Add("used", f.Used).Add("items", f.Items).Add("xp", xp).Add("gold", goldWon).Add("drops", drops ?? Enumerable.Empty<string>())
                .Add("think", Math.Round(f.Think, 1)).Add("think_max", Math.Round(f.ThinkMax, 1));
            if (death != null) line.Add("gold_lost", death.GoldLost).Add("woke", death.RoomId);
            if (f.Frames != null) f.Frames.Onto(line, T);
            Emit(line);
        }

        public static string Result(string battleState) => battleState switch
        {
            "victory" => "win", "defeat" => "lose", "fled" => "flee", "escaped" => "escaped", _ => battleState,
        };

        /// <summary>BattleScreen.Exit: a fight that never finished (Drive left it, or play stopped).</summary>
        public static void FightLeft(int turns)
        {
            if (fight != null && Session.HasPlayer) FightEnd("left", Session.Player, turns, 0, 0, null);
        }

        /// <summary>Every UiModal: its stable name (or its title) as it opens.</summary>
        public static void PanelOpen(UiModal m, string name)
        {
            if (!Active || !Session.HasPlayer) return;
            panels[m] = (name, T);
            Stir();
            Emit(new PlayLogText.Line(T, "panel").Add("name", name).Add("op", "open"));
        }

        public static void PanelClose(UiModal m)
        {
            if (!panels.TryGetValue(m, out var p)) return;
            panels.Remove(m);
            Stir();
            Emit(new PlayLogText.Line(T, "panel").Add("name", p.name).Add("op", "close").Add("s", Math.Round(T - p.at, 1)));
        }

        /// <summary>A tab inside an open panel (the shop's Buy, Sell, Rework).</summary>
        public static void PanelTab(string name)
        {
            if (!Active || !Session.HasPlayer) return;
            Emit(new PlayLogText.Line(T, "panel").Add("name", name).Add("op", "tab"));
        }

        /// <summary>A shop sale (InventoryPanel): the item, how many, the gold, and how (right: a right click, asked: after the sheet, card, junk).</summary>
        public static void ShopSell(string itemId, int qty, double gold, string via)
        {
            if (!Active || !Session.HasPlayer) return;
            Emit(new PlayLogText.Line(T, "shop_sell").Add("item", itemId).Add("qty", qty).Add("gold", gold).Add("via", via));
        }

        /// <summary>A piece sold this shop visit bought back for the same gold.</summary>
        public static void BuyBack(string itemId, int qty, double gold)
        {
            if (!Active || !Session.HasPlayer) return;
            Emit(new PlayLogText.Line(T, "buy_back").Add("item", itemId).Add("qty", qty).Add("gold", gold));
        }

        /// <summary>The "New!" cards: systems just opened, skills just learned.</summary>
        public static void News(IEnumerable<string> features, IEnumerable<string> skills)
        {
            if (!Active) return;
            Emit(new PlayLogText.Line(T, "feature").Add("ids", features).Add("skills", skills));
        }

        /// <summary>RoomScreen: a level book handed over (its card opens): the skill and the hero's level.</summary>
        public static void BookGiven(string skillId, int heroLevel)
        {
            if (!Active || !begun || ended) return;
            bookGiven = skillId;
            bookGivenAt = T;
            winsSinceBook = 0;
            Emit(new PlayLogText.Line(T, "book_given").Add("skill", skillId).Add("hero_lv", heroLevel));
        }

        /// <summary>
        /// A level book read: `via` card (its Read button) or bag. With the hand-over seen this session, the fights won and
        /// seconds since it; its presses in the next NewSkillFights fights are tagged on their turn lines.
        /// </summary>
        public static void BookRead(string skillId, string via)
        {
            if (!Active || !begun || ended) return;
            var line = new PlayLogText.Line(T, "book_read").Add("skill", skillId).Add("via", via);
            if (bookGiven == skillId) line.Add("wins_since_given", winsSinceBook).Add("s_since_given", Math.Round(T - bookGivenAt, 1));
            bookGiven = null;
            newSkillFights[skillId] = 0;
            Emit(line);
        }

        // --- Notes (Ui/NoteBox.cs) ---

        /// <summary>What a note holds, taken the moment F11 is pressed.</summary>
        public class NoteGrab
        {
            public byte[] Png;
            public string Save, Room, Hero;
            public double T;
            public DateTime At;
            public List<string> Tail;
        }

        public static NoteGrab Grab(byte[] png)
        {
            var p = Session.HasPlayer ? Session.Player : null;
            string save = null;
            try
            {
                // The hero as he is right now (the stored save can be minutes old), in the save-file format; never stored.
                save = p != null ? SaveFile.Write(p) : Saves.Export();
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: note save copy failed: " + e.Message);
            }
            return new NoteGrab { Png = png, Save = save, Room = roomId, Hero = p?.Name, T = T, At = DateTime.Now, Tail = Tail() };
        }

        /// <summary>Write a note's folder and its `note` line; the folder's path, or null.</summary>
        public static string SaveNote(NoteGrab g, string text)
        {
            if (!Active || !begun) return null;
            text ??= "";
            // Its line has the box's span (at_t to t): no `note_cancel` when the box goes.
            noteSaved = true;
            try
            {
                notes++;
                var name = $"{session}_{notes}";
                var dir = Path.Combine(NotesFolder, name);
                while (Directory.Exists(dir))
                {
                    notes++;
                    name = $"{session}_{notes}";
                    dir = Path.Combine(NotesFolder, name);
                }
                Directory.CreateDirectory(dir);
                if (g.Png != null) File.WriteAllBytes(Path.Combine(dir, "shot.png"), g.Png);
                if (g.Save != null) File.WriteAllText(Path.Combine(dir, "save.json"), g.Save, Utf8);
                File.WriteAllText(Path.Combine(dir, "log_tail.jsonl"), string.Concat(g.Tail.Select(l => l + "\n")), Utf8);
                File.WriteAllText(Path.Combine(dir, "note.txt"), PlayLogText.NoteText(text, g.At, g.T, g.Room, g.Hero), Utf8);
                // Before a hero is loaded (title, new hero): the line waits for the file to open.
                Emit(new PlayLogText.Line(T, "note").Add("n", notes).Add("text", text).Add("room", g.Room).Add("at_t", Math.Round(g.T, 1)).Add("dir", name), true);
                return dir;
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: note not saved: " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Play mode left or the game quit: the last changes, a fight still on (its real turn count), open panels, then
        /// `end`; nothing is written after it. Never throws (the note box's clock restore is on the same event).
        /// </summary>
        static void End()
        {
            // A climb still going at quitting is written as left (it needs no hero file).
            if (climb != null && !ended) ClimbEnd(climb, "left", 0);
            if (GameRoot.I != null && GameRoot.I.Screen is RoadScreen road) road.Left();
            if (!open || ended) return;
            try
            {
                Step();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            try
            {
                FightLeft(0);
                foreach (var m in panels.Keys.ToList()) PanelClose(m);
                // Away at the end (he left the game running): the same line as when input comes back.
                if (T - lastInput >= AwayAfter)
                    Emit(new PlayLogText.Line(T, "away").Add("from", Math.Round(lastInput, 1)).Add("s", Math.Round(T - lastInput, 1)).Add("room", roomId).Add("screen", ScreenName()).Add("end", true));
                var line = new PlayLogText.Line(T, "end").Add("s", Math.Round(T, 1)).Add("room", roomId).Add("room_s", roomId != null ? Math.Round(T - roomSince, 1) : 0).Add("potion_btn", roomPotions);
                if (roomId != null && roomFrames != null) roomFrames.Onto(line, T);
                Emit(line);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            ended = true;
            Application.logMessageReceived -= OnLog;
            Application.focusChanged -= OnFocus;
        }

        // --- The mask climb (2026-12-21): what each climb was, so the next tuning rests on his play ---
        // Its own small file beside the session files, climbs-<session>.jsonl (no hero is needed; the oldest past
        // KeepClimbFiles go). Lines are kept in memory and written only at a floor's end, at the climb's end and when the
        // climb is left: never per frame, nothing in a fight touches the disk. It stays on this PC.

        public const int KeepClimbFiles = 200;
        static MaskClimb climb;
        static int climbBreaks, climbFloors;
        static readonly List<string> climbBuffer = new List<string>();

        /// <summary>The climb screen opened on `run` (after the view is set): a `climb_start` line, kept until the floor ends.</summary>
        public static void ClimbStart(MaskClimb run)
        {
            try
            {
                if (!Active || run == null || run == climb) return;
                if (climb != null) ClimbEnd(climb, "left", 0);
                climb = run;
                climbBreaks = climbFloors = 0;
                climbBuffer.Add(ClimbStartLine(run, T, Driven));
            }
            catch
            {
                // Never let the record break the climb.
            }
        }

        /// <summary>A floor was cleared (the cards are up): its masks broken and its `climb_floor` line, written now.</summary>
        public static void ClimbFloor(MaskClimb run)
        {
            try
            {
                if (run == null || run != climb) return;
                climbBuffer.AddRange(ClimbLinesSince(run, ref climbBreaks, ref climbFloors, T));
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the climb.
            }
        }

        /// <summary>The climb ended (`won`, `lost`, `gave_up`, `left`): the rest of its lines and `climb_end`, written now.</summary>
        public static void ClimbEnd(MaskClimb run, string result, int ink)
        {
            try
            {
                if (run == null || run != climb) return;
                climbBuffer.AddRange(ClimbLinesSince(run, ref climbBreaks, ref climbFloors, T));
                climbBuffer.Add(ClimbEndLine(run, result, ink, T));
                climb = null;
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the climb.
            }
        }

        /// <summary>A mask of the road was made stronger: one `gift` line.</summary>
        public static void RoadGift(int kind, RoadGains gains)
        {
            try
            {
                if (!Active) return;
                climbBuffer.Add(new PlayLogText.Line(T, "gift").Add("mask", MaskName(kind)).Add("step", gains.StepsOf(kind)).Add("paper", gains.Paper).Add("driven", Driven).ToString());
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the game.
            }
        }

        /// <summary>What he did in the town: one `town` line. `what`: took_in, took_along, tried, bought, holds, looked.</summary>
        public static void RoadDeed(string what, int kind, RoadGains gains)
        {
            try
            {
                if (!Active) return;
                climbBuffer.Add(new PlayLogText.Line(T, "town").Add("what", what).Add("mask", MaskName(kind)).Add("arm", gains.Holds[kind]).Add("paper", gains.Paper).Add("driven", Driven).ToString());
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the game.
            }
        }

        /// <summary>He has opened a page between two fights, or a leaf of a hero's own page (`kind`): one `page` line. So it can be read afterwards where he has looked for something.</summary>
        public static void RoadPage(string page, int kind = -1)
        {
            try
            {
                if (!Active) return;
                var line = new PlayLogText.Line(T, "page").Add("what", page);
                if (kind >= 0) line.Add("mask", MaskName(kind));
                climbBuffer.Add(line.Add("driven", Driven).ToString());
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the game.
            }
        }

        /// <summary>A fight on the heroes' road is over (`won`, `lost`, `left`): one `road` line with every press in it. `number`: which
        /// fight of the road, from 0 (written from 1, as he reads it); `gains`: what he has after it.</summary>
        public static void RoadEnd(RoadFight fight, List<string> casts, string result, int number, RoadGains gains)
        {
            try
            {
                if (!Active) return;
                var left = new Dictionary<string, int>();
                foreach (var h in fight.Heroes) left[MaskName(h.Kind)] = (int)Math.Ceiling(h.Hp);
                var steps = new Dictionary<string, int>();
                foreach (var h in fight.Heroes) steps[MaskName(h.Kind)] = h.Steps;
                var arms = new List<string>();
                foreach (var h in fight.Heroes) if (h.Arm > 0) arms.Add(h.Arm > 1 ? $"{MaskName(h.Kind)} {h.Arm + 1}" : MaskName(h.Kind));
                // The two he wears, of his third and his seventh level: 0 none, 1 or 2.
                var talents = new List<string>();
                foreach (var h in fight.Heroes) talents.Add($"{MaskName(h.Kind)} {h.Pick}/{h.Fork}");
                var took = new Dictionary<string, int>();
                for (int i = 0; i < fight.Took.Length; i++) if (fight.Took[i] > 0) took[RoadKits.Foes[i].Art] = (int)Math.Round(fight.Took[i]);
                // What the board showed of the three.
                Dictionary<string, int> Of(Func<RoadUnit, double> much)
                {
                    var all = new Dictionary<string, int>();
                    foreach (var h in fight.Heroes) all[MaskName(h.Kind)] = (int)Math.Round(much(h));
                    return all;
                }
                climbBuffer.Add(new PlayLogText.Line(T, "road").Add("at", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
                    .Add("result", result).Add("s", Math.Round(fight.Time, 1)).Add("stood", Math.Round(fight.Stood, 1)).Add("left", left).Add("hurt_by", took)
                    .Add("climb", gains.Climb + 1).Add("talents", talents).Add("fight", number + 1).Add("done", Math.Round(fight.Done, 2)).Add("fell", fight.Fell).Add("many", fight.Many).Add("steps", steps).Add("other_weapon", arms).Add("brought", fight.Paper).Add("paper", gains.Paper)
                    .Add("damage", Of(h => h.Dealt)).Add("blocked", Of(h => h.Blocked)).Add("healed", Of(h => h.Healed))
                    .Add("big", fight.Smashes).Add("big_stopped", fight.Walled).Add("big_sent_back", fight.Sent).Add("rings_broken", fight.Broken)
                    .Add("sack", fight.Loot).Add("found", fight.Found != null)
                    .Add("casts", casts).Add("driven", Driven).Add("all_open", RoadTry.On).ToString());
                ClimbFlush();
            }
            catch
            {
                // Never let the record break the fight.
            }
        }

        static void ClimbFlush()
        {
            if (climbBuffer.Count == 0) return;
            var lines = string.Join("\n", climbBuffer) + "\n";
            climbBuffer.Clear();
            if (!Active) return;
            try
            {
                Directory.CreateDirectory(Folder);
                var path = Path.Combine(Folder, "climbs-" + (session ?? "unnamed") + ".jsonl");
                bool fresh = !File.Exists(path);
                File.AppendAllText(path, lines, Utf8);
                if (!fresh) return;
                // A new session's file: the oldest climb files past the cap go (names sort by time).
                var old = Directory.GetFiles(Folder, "climbs-*.jsonl").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
                for (int i = 0; i < old.Count - KeepClimbFiles; i++) File.Delete(Path.Combine(Folder, old[i]));
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: climb record: " + e.Message);
            }
        }

        // The lines themselves: pure (the rules and PlayLogText only), so an EditMode test can read a played climb's.

        static string MaskName(int kind) => kind >= 0 && kind < ClimbBook.MaskNames.Length ? ClimbBook.MaskNames[kind] : "?";

        static string MonsterName(int source)
        {
            try { return source < 0 ? null : MaskClimb.SmallName(source) ?? Tower.FloorDef(source).MonsterId; }
            catch { return "spire " + source; }
        }

        public static string ClimbStartLine(MaskClimb run, double t, bool driven = false) => new PlayLogText.Line(t, "climb_start")
            .Add("at", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
            .Add("tier", run.Tier).Add("depth", run.Depth).Add("view", run.TwoSided ? "all-around" : "one-sided").Add("roads", run.Roads)
            .Add("worn", run.Worn.Select(MaskName)).Add("seed", run.Seed).Add("lessons", run.Lesson).Add("driven", driven).Add("cheat", run.Cheated).ToString();

        /// <summary>The `climb_break` and `climb_floor` lines not written yet (`breaks` and `floors` count those written).</summary>
        public static List<string> ClimbLinesSince(MaskClimb run, ref int breaks, ref int floors, double t)
        {
            var lines = new List<string>();
            for (; breaks < run.Breaks.Count; breaks++)
            {
                var b = run.Breaks[breaks];
                lines.Add(new PlayLogText.Line(t, "climb_break").Add("floor", b.Floor).Add("wave", b.Wave).Add("mask", MaskName(b.Mask))
                    .Add("by", MonsterName(b.Source)).Add("boss", b.Boss).Add("how", b.Charge ? "charge" : MaskClimb.SmallName(b.Source) != null ? "bump" : "swing").ToString());
            }
            for (; floors < run.FloorsDone.Count; floors++)
            {
                var f = run.FloorsDone[floors];
                var health = new Dictionary<string, int>();
                for (int i = 0; i < 3; i++) health[MaskName(run.Worn[i])] = f.Health[i];
                lines.Add(new PlayLogText.Line(t, "climb_floor").Add("floor", f.Floor).Add("s", Math.Round(f.Seconds, 1)).Add("health", health).ToString());
            }
            return lines;
        }

        public static string ClimbEndLine(MaskClimb run, string result, int ink, double t) => new PlayLogText.Line(t, "climb_end")
            .Add("result", result).Add("floor", run.Floor).Add("wave", run.Wave).Add("s", Math.Round(run.ClimbTime, 1))
            .Add("swings_landed", run.SwingsLanded).Add("swings_warded", run.SwingsWarded)
            .Add("charges_turned", run.ChargesTurned).Add("charges_taken", run.ChargesTaken)
            .Add("casts", new Dictionary<string, int> { ["1"] = run.Casts[1], ["2"] = run.Casts[2], ["3"] = run.Casts[3] })
            // What the row did (2026-12-22): gaps closed, chained casts, the longest chain, masks answering a three; the
            // cards and doors taken.
            .Add("joins", run.Joined).Add("links", run.LinksCast).Add("best_chain", run.BestChain).Add("answers", run.Answered).Add("big", run.BigCasts)
            .Add("taken", run.Taken).Add("ink", ink).Add("cheat", run.Cheated).ToString();
    }
}
