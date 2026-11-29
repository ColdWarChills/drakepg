using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Drakepg.Rules;
using UnityEngine;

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
        /// <summary>Session files and note folders kept; older ones go when a session's file is opened.</summary>
        public const int KeepSessions = 50, KeepNotes = 100;
        /// <summary>A note carries this many seconds of the record before it.</summary>
        public const double TailSeconds = 60;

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

        class Fight
        {
            public string Monster;
            public double Since;
            public readonly Dictionary<string, int> Used = new Dictionary<string, int>();
        }

        static Fight fight;
        static readonly Dictionary<UiModal, (string name, double at)> panels = new Dictionary<UiModal, (string, double)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // With domain reload off, the last play's handler would stay on the event.
            Application.quitting -= End;
            failed = open = begun = ended = drivenWritten = Driven = false;
            session = file = null;
            recent.Clear();
            notes = 0;
            waiting.Clear();
            hero = null;
            quests.Clear();
            cause = null;
            roomId = null;
            fight = null;
            panels.Clear();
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
            fight = null;
            if (open) Append(SessionLine(p).ToString());
        }

        static PlayLogText.Line SessionLine(Player p) => new PlayLogText.Line(T, "session")
            .Add("at", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
            .Add("hero", p.Name).Add("cls", p.Data.ClassId).Add("lv", p.Level).Add("room", p.Data.Location?.RoomId)
            .Add("gold", p.Gold).Add("save", Db.Data.SaveVersion).Add("cheats", Cheats.Unlocked).Add("driven", Driven);

        static void Prune()
        {
            try
            {
                foreach (var n in PlayLogText.PastCap(Directory.GetFiles(Folder).Select(Path.GetFileName), KeepSessions, false))
                    File.Delete(Path.Combine(Folder, n));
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
            if (!Active || !begun || ended || !Session.HasPlayer) return;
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

        static void CheckGold()
        {
            var now = hero.Gold;
            var d = now - gold;
            if (Math.Abs(d) < 1e-9) return;
            gold = now;
            Emit(new PlayLogText.Line(T, "gold").Add("d", d).Add("total", now).Add("src", cause ?? Context()));
        }

        /// <summary>A change no code named: a fight's if one is on screen, else unknown (never a guess).</summary>
        static string Context()
        {
            var s = GameRoot.I != null ? GameRoot.I.Screen : null;
            return s is BattleScreen || s is ResultScreen ? "fight" : "unknown";
        }

        // --- Events the screens report ---

        /// <summary>RoomScreen.Enter. Coming back from a fight in the same room is the same visit.</summary>
        public static void EnterRoom(string id, string via)
        {
            if (!Active || !begun || ended) return;
            SyncHero();
            if (id == roomId) return;
            var p = Session.HasPlayer ? Session.Player : null;
            var line = new PlayLogText.Line(T, "room").Add("to", id).Add("from", roomId).Add("s", roomId != null ? Math.Round(T - roomSince, 1) : 0).Add("via", via);
            if (p != null) line.Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp));
            roomId = id;
            roomSince = T;
            Emit(line);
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
            fight = new Fight { Monster = m.Id, Since = T };
            var line = new PlayLogText.Line(T, "fight_start").Add("room", b.RoomId).Add("mon", m.Id).Add("lv", m.Level).Add("kind", Kind(m, b));
            if (m.Elite != null) line.Add("affix", m.Elite.Affix);
            if (m.Tower != null) line.Add("floor", m.Tower.Floor);
            line.Add("hero_lv", p.Level).Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp))
                .Add("max_mp", Math.Round(p.MaxMp)).Add("potions", Potions(p));
            Emit(line);
        }

        /// <summary>The hero did something that took the turn: attack, defend, flee, swap, skill:id, item:id.</summary>
        public static void Used(string what)
        {
            if (fight == null || what == null) return;
            fight.Used[what] = (fight.Used.TryGetValue(what, out var n) ? n : 0) + 1;
        }

        /// <summary>
        /// The fight is over (BattleScreen.Finish, before rewards land and HP is restored). `result` win, lose, flee,
        /// escaped (the monster ran), or left (the screen closed mid-fight).
        /// </summary>
        public static void FightEnd(string result, Player p, int turns, double xp, double goldWon, IEnumerable<string> drops)
        {
            if (!Active || fight == null) return;
            var f = fight;
            fight = null;
            Emit(new PlayLogText.Line(T, "fight_end").Add("mon", f.Monster).Add("result", result).Add("turns", turns).Add("s", Math.Round(T - f.Since, 1))
                .Add("speed", Saves.BattleSpeed).Add("hp", Math.Round(p.Hp)).Add("mp", Math.Round(p.Mp)).Add("max_hp", Math.Round(p.MaxHp))
                .Add("potions", Potions(p)).Add("used", f.Used).Add("xp", xp).Add("gold", goldWon).Add("drops", drops ?? Enumerable.Empty<string>()));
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
            Emit(new PlayLogText.Line(T, "panel").Add("name", name).Add("op", "open"));
        }

        public static void PanelClose(UiModal m)
        {
            if (!panels.TryGetValue(m, out var p)) return;
            panels.Remove(m);
            Emit(new PlayLogText.Line(T, "panel").Add("name", p.name).Add("op", "close").Add("s", Math.Round(T - p.at, 1)));
        }

        /// <summary>A tab inside an open panel (the shop's Buy, Sell, Rework).</summary>
        public static void PanelTab(string name)
        {
            if (!Active || !Session.HasPlayer) return;
            Emit(new PlayLogText.Line(T, "panel").Add("name", name).Add("op", "tab"));
        }

        /// <summary>The "New!" cards: systems just opened, skills just learned.</summary>
        public static void News(IEnumerable<string> features, IEnumerable<string> skills)
        {
            if (!Active) return;
            Emit(new PlayLogText.Line(T, "feature").Add("ids", features).Add("skills", skills));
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
                // BattleScreen.Exit only reports the fight as left, with battle.Turn; the screen is still up at quitting.
                if (fight != null && GameRoot.I != null && GameRoot.I.Screen is BattleScreen bs) bs.Exit();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            try
            {
                FightLeft(0);
                foreach (var m in panels.Keys.ToList()) PanelClose(m);
                Emit(new PlayLogText.Line(T, "end").Add("s", Math.Round(T, 1)).Add("room", roomId).Add("room_s", roomId != null ? Math.Round(T - roomSince, 1) : 0));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            ended = true;
        }
    }
}
