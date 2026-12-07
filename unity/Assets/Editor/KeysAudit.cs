using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The controller check (Steam Deck: "full controller + keyboard-only play"): for the screen shown in play mode, every
    /// thing the player can press or point at, with its words, its box and how it is reached without the mouse; and real key
    /// presses sent through the Input System (queued keyboard state events, never the OS) to prove what a key does. Through
    /// the Unity MCP, e.g. <c>KeysAudit.Backup(dir); ... KeysAudit.BeginInput(); KeysAudit.Probe("title Enter", "Enter");
    /// KeysAudit.Shoot("Title", path); ... KeysAudit.EndInput(); KeysAudit.Restore();</c>. Changes nothing in the game.
    /// </summary>
    public static class KeysAudit
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        // --- The designer's editor save and settings: backed up before a run, put back after, compared by hash ---

        /// <summary>Every PlayerPrefs key the game writes (Saves, Controls).</summary>
        public static readonly string[] Prefs =
        {
            "drakepg.save", "drakepg.storyText", "drakepg.muted", "drakepg.battleSpeed", "drakepg.shake", "drakepg.flashes",
            "drakepg.volume", "drakepg.paperHero", "drakepg.paperHits", "drakepg.menuVolume", "drakepg.keys",
        };

        const string PendingKey = "keysaudit.pending", MuteKey = "keysaudit.muteWas", InputKey = "keysaudit.inputWas";
        const string None = "\u0001none";
        /// <summary>The test heroes' names: a save holding one is a broken run's, not the designer's.</summary>
        public static readonly string[] TestNames = { "Tester", "Keys", "LookTest" };

        /// <summary>One pref as "s:text", "i:5", "f:0.5" or "none".</summary>
        static string ReadPref(string k)
        {
            if (!PlayerPrefs.HasKey(k)) return "none";
            var s = PlayerPrefs.GetString(k, None);
            if (s != None) return "s:" + s;
            var i = PlayerPrefs.GetInt(k, int.MinValue);
            if (i != int.MinValue) return "i:" + i;
            return "f:" + PlayerPrefs.GetFloat(k, 0).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        static string Hash(string v)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(v))).Replace("-", "").Substring(0, 16);
        }

        /// <summary>Each pref's hash ("drakepg.save=AB12..."), never its value.</summary>
        public static string Hashes() => string.Join("; ", Prefs.Select(k => k + "=" + Hash(ReadPref(k))));

        /// <summary>Back up every pref to a new file in `dir` (never overwrites one). Refuses while an earlier backup waits to be put back.</summary>
        /// <param name="takeTestHero">Back up a save that holds a test hero anyway (it was there before this run and goes back as it was).</param>
        public static string Backup(string dir, bool takeTestHero = false)
        {
            var pending = SessionState.GetString(PendingKey, "");
            if (pending != "") throw new Exception("a backup from an earlier run is still waiting to be put back: " + pending);
            var save = ReadPref("drakepg.save");
            foreach (var n in TestNames)
                if (!takeTestHero && save.Contains($"\"name\":\"{n}\""))
                    throw new Exception("the save now is a test hero left by a broken run, not the designer's; put the real one back first");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"prefs_backup_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            if (File.Exists(path)) throw new Exception("backup file exists: " + path);
            var lines = Prefs.Select(k => k + "\t" + Convert.ToBase64String(Encoding.UTF8.GetBytes(ReadPref(k)))).ToList();
            File.WriteAllLines(path, lines);
            if (File.ReadAllLines(path).Length != Prefs.Length) throw new Exception("the backup file does not read back");
            SessionState.SetString(PendingKey, path);
            return $"backed up to {path}: {Hashes()}";
        }

        /// <summary>Put the backed-up prefs back (only with play mode off) and say whether every hash matches.</summary>
        public static string Restore()
        {
            if (EditorApplication.isPlaying) return "not in play mode: stop it first";
            var path = SessionState.GetString(PendingKey, "");
            if (path == "") return "nothing waiting to be put back";
            var want = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(path))
            {
                var p = line.Split('\t');
                want[p[0]] = Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
            }
            foreach (var kv in want)
            {
                var v = kv.Value;
                if (ReadPref(kv.Key) == v) continue;
                PlayerPrefs.DeleteKey(kv.Key);
                if (v.StartsWith("s:")) PlayerPrefs.SetString(kv.Key, v.Substring(2));
                else if (v.StartsWith("i:")) PlayerPrefs.SetInt(kv.Key, int.Parse(v.Substring(2)));
                else if (v.StartsWith("f:")) PlayerPrefs.SetFloat(kv.Key, float.Parse(v.Substring(2), System.Globalization.CultureInfo.InvariantCulture));
            }
            PlayerPrefs.Save();
            var bad = want.Where(kv => ReadPref(kv.Key) != kv.Value).Select(kv => kv.Key).ToList();
            if (bad.Count > 0) return "DIFFERENT after restore: " + string.Join(", ", bad);
            SessionState.EraseString(PendingKey);
            return "restored, all the same: " + Hashes();
        }

        // --- Sound and input for a run: muted (he plays the build), keys reach the game while the editor is in the background ---

        public static string Mute()
        {
            if (!SessionState.GetBool(MuteKey + ".set", false))
            {
                SessionState.SetBool(MuteKey, EditorUtility.audioMasterMute);
                SessionState.SetBool(MuteKey + ".set", true);
            }
            EditorUtility.audioMasterMute = true;
            return "muted";
        }

        public static string Unmute()
        {
            if (SessionState.GetBool(MuteKey + ".set", false)) EditorUtility.audioMasterMute = SessionState.GetBool(MuteKey, false);
            SessionState.EraseBool(MuteKey + ".set");
            return "mute back to " + EditorUtility.audioMasterMute;
        }

        /// <summary>In play mode: keyboard input goes to the game view even unfocused, and stays on in the background (in memory only).</summary>
        public static string BeginInput()
        {
            var s = InputSystem.settings;
            if (SessionState.GetString(InputKey, "") == "")
                SessionState.SetString(InputKey, s.editorInputBehaviorInPlayMode + "|" + s.backgroundBehavior);
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // A second play session can start with the keyboard and mouse switched off (the editor was in the background
            // when the first one ended): switch them back on.
            var kb = Keyboard.current;
            if (kb != null && !kb.enabled) InputSystem.EnableDevice(kb);
            var mouse = Mouse.current;
            if (mouse != null && !mouse.enabled) InputSystem.EnableDevice(mouse);
            return $"input on: keyboard {(kb == null ? "none" : kb.enabled ? "enabled" : "disabled")}, mouse {(mouse == null ? "none" : mouse.enabled ? "enabled" : "disabled")}";
        }

        public static string EndInput()
        {
            var was = SessionState.GetString(InputKey, "");
            var s = InputSystem.settings;
            if (was != "")
            {
                var p = was.Split('|');
                s.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)Enum.Parse(typeof(InputSettings.EditorInputBehaviorInPlayMode), p[0]);
                s.backgroundBehavior = (InputSettings.BackgroundBehavior)Enum.Parse(typeof(InputSettings.BackgroundBehavior), p[1]);
                SessionState.EraseString(InputKey);
            }
            return $"input back to {s.editorInputBehaviorInPlayMode} / {s.backgroundBehavior}";
        }

        // --- Sending keys (queued keyboard state events on the game's keyboard) ---

        /// <summary>What the last Press/Hold/Type/Probe/Shoot did ("busy" while one runs).</summary>
        public static string Status = "idle";

        static readonly HashSet<Key> held = new HashSet<Key>();

        static void Send()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var state = new KeyboardState(held.ToArray());
            InputSystem.QueueStateEvent(kb, state);
        }

        static Key Parse(string name) => (Key)Enum.Parse(typeof(Key), name, true);

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        /// <summary>Tap keys in turn ("Enter", "Digit1 Digit1", "LeftArrow"): down for 3 frames, up for 3.</summary>
        static IEnumerator Taps(string keys)
        {
            foreach (var name in keys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var k = Parse(name);
                held.Add(k);
                Send();
                yield return Frames(3);
                held.Remove(k);
                Send();
                yield return Frames(3);
            }
        }

        public static void Press(string keys) => GameRoot.I.StartCoroutine(Run(Taps(keys), "pressed " + keys));

        /// <summary>Hold keys ("RightArrow", "W D") for `seconds` of real time, then let go.</summary>
        public static void Hold(string keys, float seconds) => GameRoot.I.StartCoroutine(Run(HoldLoop(keys, seconds), $"held {keys} {seconds}s"));

        static IEnumerator HoldLoop(string keys, float seconds)
        {
            var ks = keys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToList();
            foreach (var k in ks) held.Add(k);
            Send();
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
            foreach (var k in ks) held.Remove(k);
            Send();
            yield return Frames(3);
        }

        /// <summary>Type text as a keyboard does (text events, one character a frame).</summary>
        public static void Type(string text) => GameRoot.I.StartCoroutine(Run(TypeLoop(text), "typed " + text));

        static IEnumerator TypeLoop(string text)
        {
            var kb = Keyboard.current;
            foreach (var ch in text)
            {
                InputSystem.QueueTextEvent(kb, ch);
                yield return Frames(2);
            }
        }

        static IEnumerator Run(IEnumerator body, string done)
        {
            Status = "busy";
            yield return body;
            Status = done;
        }

        // --- Proving: the state before and after a key press ---

        static GameScreen Screen => GameRoot.I != null ? GameRoot.I.Screen : null;

        static object Field(object o, string name) => o?.GetType().GetField(name, Any)?.GetValue(o);

        static readonly Regex Tags = new Regex("<[^>]+>");

        /// <summary>The words of the visible labels under `e`, in order (rich text tags off).</summary>
        static IEnumerable<string> Words(VisualElement e)
        {
            foreach (var l in e.Query<Label>().ToList())
            {
                if (l.resolvedStyle.display == DisplayStyle.None || l.resolvedStyle.visibility != Visibility.Visible) continue;
                var w = Tags.Replace(l.text ?? "", "").Trim();
                if (w.Length > 0) yield return w;
            }
        }

        /// <summary>The titles of the open windows (UiModal), bottom first.</summary>
        static List<string> ModalTitles()
        {
            var list = (IList)typeof(UiModal).GetField("open", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var titles = new List<string>();
            foreach (UiModal m in list)
            {
                if (m.Closed || m.Root.panel == null) continue;
                // The heading is the panel's first label.
                titles.Add(m.Panel.Q<Label>()?.text ?? "?");
            }
            return titles;
        }

        /// <summary>The state a key could change, field by field.</summary>
        public static Dictionary<string, string> Sig()
        {
            var d = new Dictionary<string, string>();
            var s = Screen;
            d["screen"] = s?.GetType().Name ?? "none";
            d["windows"] = string.Join(" > ", ModalTitles());
            if (s is RoomScreen)
            {
                var p = Field(s, "player");
                if (p != null) d["hero"] = $"{(float)Field(p, "X"):0},{(float)Field(p, "Y"):0}";
                var mt = Field(s, "moveTarget");
                d["walkTarget"] = mt == null ? "none" : mt.ToString();
                d["cutscene"] = Field(s, "cutscene") != null ? "on" : "off";
                d["news"] = Field(s, "newsNext") != null ? "on" : "off";
            }
            if (Field(s, "battle") is Battle b) d["battle"] = $"{b.State} turn {b.Turn} you {b.Player.Hp}/{b.Player.MaxHp} foe {b.Enemy.Hp}/{b.Enemy.MaxHp}";
            if (s is BattleScreen) d["paused"] = Field(s, "paused")?.ToString();
            if (Session.HasPlayer)
            {
                var pl = Session.Player;
                d["room"] = pl.Data.Location?.RoomId;
                d["gold"] = pl.Gold.ToString();
                d["bag"] = $"{pl.Data.Gear.Count} gear, {pl.Data.Inventory.Sum(i => i.Qty)} items";
                d["worn"] = string.Join(",", pl.Data.Equipment.Where(kv => kv.Value != null).Select(kv => kv.Key + "=" + kv.Value.ItemId));
                d["level"] = pl.Level.ToString();
                d["hunts"] = string.Join(",", Guild.ActiveHunts(pl).Select(h => h.Hunt.Key));
                d["skills"] = string.Join(",", pl.KnownSkills.Select(s => s.Id));
            }
            var root = GameRoot.I?.DesignRoot;
            if (root != null)
            {
                var words = string.Join("|", Words(root));
                d["text"] = Hash(words);
                d["texts"] = words.Length > 160 ? words.Substring(0, 160) : words;
            }
            d["keys"] = Controls.IsDefault ? "default" : "changed";
            return d;
        }

        static string Diff(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            var parts = new List<string>();
            foreach (var k in a.Keys.Union(b.Keys))
            {
                if (k == "texts") continue;
                a.TryGetValue(k, out var x);
                b.TryGetValue(k, out var y);
                if (x == y) continue;
                parts.Add(k == "text" ? "words on screen changed" : $"{k}: {x} -> {y}");
            }
            return parts.Count == 0 ? "nothing changed" : string.Join("; ", parts);
        }

        [Serializable]
        public class Proof
        {
            public string name, screen, keys, result, before, after;
            public bool changed;
        }

        public static readonly List<Proof> Proofs = new List<Proof>();
        public static string ProofLog;

        /// <summary>Press `keys`, wait `wait` s (real time) and log what changed, as a proof named `name`.</summary>
        public static void Probe(string name, string keys, float wait = 0.8f) => GameRoot.I.StartCoroutine(ProbeLoop(name, keys, wait, null));

        /// <summary>Hold `keys` for `seconds`, then log what changed.</summary>
        public static void ProbeHold(string name, string keys, float seconds, float wait = 0.3f) =>
            GameRoot.I.StartCoroutine(ProbeLoop(name, keys, wait, seconds));

        static IEnumerator ProbeLoop(string name, string keys, float wait, float? holdFor)
        {
            Status = "busy";
            var before = Sig();
            if (holdFor.HasValue) yield return HoldLoop(keys, holdFor.Value);
            else yield return Taps(keys);
            var end = Time.realtimeSinceStartup + wait;
            while (Time.realtimeSinceStartup < end) yield return null;
            var after = Sig();
            var p = new Proof
            {
                name = name, screen = before["screen"] + (before["windows"] != "" ? " [" + before["windows"] + "]" : ""), keys = holdFor.HasValue ? $"hold {keys} {holdFor}s" : keys,
                result = Diff(before, after), before = before.TryGetValue("texts", out var t1) ? t1 : "", after = after.TryGetValue("texts", out var t2) ? t2 : "",
            };
            p.changed = p.result != "nothing changed";
            Proofs.Add(p);
            if (ProofLog != null) File.AppendAllText(ProofLog, $"{p.name}\t{p.screen}\t{p.keys}\t{p.result}\n");
            Status = $"{name}: {p.result}";
        }

        /// <summary>
        /// The fixed key sweep for "nothing works here": each key in turn (Esc last) with the state compared, stopping at the
        /// first key that changed something (the screen is then another one).
        /// </summary>
        public static void Sweep(string name, string keys = "Enter Space E Tab UpArrow DownArrow LeftArrow RightArrow Digit1 Digit2 C I M K S Escape") =>
            GameRoot.I.StartCoroutine(SweepLoop(name, keys));

        static IEnumerator SweepLoop(string name, string keys)
        {
            Status = "busy";
            var tried = new List<string>();
            foreach (var k in keys.Split(' '))
            {
                yield return ProbeLoop(name + " sweep " + k, k, 0.6f, null);
                tried.Add(k);
                if (Proofs[Proofs.Count - 1].changed)
                {
                    Status = $"{name} sweep: {string.Join(" ", tried.Take(tried.Count - 1))} did nothing; {k}: {Proofs[Proofs.Count - 1].result}";
                    yield break;
                }
            }
            Status = $"{name} sweep: none of {keys} changed anything";
        }

        // --- Scanning: every pressable thing on screen ---

        [Serializable]
        public class Entry
        {
            public string screen, words, kind, events, owner, reach, how;
            public float x, y, w, h;
            public bool enabled = true, hoverWords, covered;
        }

        [Serializable]
        public class Rule
        {
            /// <summary>Regex on the screen name, on the words, and the kind ("" = any).</summary>
            public string screen = "", words = "", kind = "";
            /// <summary>How it is reached without the mouse ("" = nothing), and how that is known ("proved: ..." or "code: ...").</summary>
            public string reach = "", how = "";
        }

        [Serializable]
        class RuleFile
        {
            public List<Rule> rules = new List<Rule>();
        }

        static List<Rule> rules = new List<Rule>();

        /// <summary>Load the reach rules (a JSON {"rules":[...]}), first match wins. Written from proofs only.</summary>
        public static string UseRules(string path)
        {
            rules = JsonUtility.FromJson<RuleFile>(File.ReadAllText(path)).rules;
            return rules.Count + " rules";
        }

        static readonly string[] PointerEvents =
        {
            "PointerDownEvent", "PointerUpEvent", "ClickEvent", "PointerMoveEvent", "PointerEnterEvent", "PointerLeaveEvent",
            "PointerOverEvent", "PointerOutEvent", "WheelEvent", "MouseDownEvent", "MouseUpEvent", "MouseEnterEvent", "MouseLeaveEvent",
        };

        static readonly FieldInfo RegistryField = typeof(CallbackEventHandler).GetField("m_CallbackRegistry", Any);

        /// <summary>The pointer handlers on `e`: (event, the class whose code registered it).</summary>
        public static List<(string ev, string owner)> Handlers(VisualElement e)
        {
            var found = new List<(string, string)>();
            var reg = RegistryField?.GetValue(e);
            if (reg == null) return found;
            foreach (var listName in new[] { "m_TrickleDownCallbacks", "m_BubbleUpCallbacks" })
            {
                var dyn = reg.GetType().GetField(listName, Any)?.GetValue(reg);
                if (dyn == null) continue;
                var list = dyn.GetType().GetMethod("GetCallbackListForReading", Any)?.Invoke(dyn, null);
                if (list == null) continue;
                var arr = list.GetType().GetField("m_Array", Any)?.GetValue(list) as Array;
                var count = (int)(list.GetType().GetField("m_Count", Any)?.GetValue(list) ?? 0);
                for (int i = 0; i < count && arr != null; i++)
                {
                    var f = arr.GetValue(i);
                    if (f == null) continue;
                    var ft = f.GetType();
                    var ev = ft.IsGenericType ? ft.GetGenericArguments()[0].Name : ft.Name;
                    if (!PointerEvents.Contains(ev)) continue;
                    Delegate cb = null;
                    for (var t = ft; t != null && cb == null; t = t.BaseType)
                        foreach (var fi in t.GetFields(Any))
                            if (typeof(Delegate).IsAssignableFrom(fi.FieldType))
                            {
                                cb = fi.GetValue(f) as Delegate;
                                if (cb != null) break;
                            }
                    var owner = cb?.Method.DeclaringType;
                    while (owner != null && owner.IsNested && owner.Name.StartsWith("<")) owner = owner.DeclaringType;
                    found.Add((ev.Replace("Event", ""), owner?.Name ?? "?"));
                    if (lastTarget == null && cb?.Target != null) lastTarget = TargetWords(cb.Target);
                }
            }
            return found;
        }

        /// <summary>Set by Handlers: the item a cell's handler is for (its captured entry's name), if any.</summary>
        static string lastTarget;

        static string TargetWords(object target)
        {
            foreach (var f in target.GetType().GetFields(Any))
            {
                var v = f.GetValue(target);
                if (v == null || v is string || v.GetType().IsPrimitive) continue;
                var def = Field(v, "Def");
                if (def is ItemDef item) return item.Name;
                if (def is SkillDef skill) return skill.Name;
            }
            return null;
        }

        static string Short(string s, int n = 60)
        {
            s = (s ?? "").Replace("\n", " / ").Trim();
            return s.Length > n ? s.Substring(0, n - 3) + "..." : s;
        }

        /// <summary>Everything pressable or pointable on screen now, filed under `screen`.</summary>
        public static List<Entry> Scan(string screen)
        {
            var list = new List<Entry>();
            var design = GameRoot.I?.DesignRoot;
            if (design?.panel == null) return list;
            var tree = design.panel.visualTree;
            var toScreen = UnityEngine.Screen.width / Mathf.Max(1, tree.layout.width);
            Walk(tree, 1, screen, toScreen, design.panel, list);
            WorldHits(screen, list);
            // A room's click areas are dead under an open window (its shade takes the click) or under a UI sheet at their middle.
            var anyWindow = UiModal.OpenCount > 0;
            foreach (var e in list)
            {
                if (e.kind != "world" && e.kind != "ground") continue;
                var mid = new Vector2((e.x + e.w / 2) / toScreen, (e.y + e.h / 2) / toScreen);
                var picked = design.panel.Pick(mid);
                e.covered = anyWindow || (picked != null && picked != tree && picked != design && picked.pickingMode == PickingMode.Position);
            }
            foreach (var e in list) ApplyRules(e);
            return list;
        }

        static void Walk(VisualElement e, float opacity, string screen, float toScreen, IPanel panel, List<Entry> list)
        {
            var rs = e.resolvedStyle;
            if (rs.display == DisplayStyle.None) return;
            opacity *= rs.opacity;
            if (opacity < 0.05f || rs.visibility != Visibility.Visible) return;
            var entry = Classify(e, screen);
            if (entry != null)
            {
                var b = e.worldBound;
                var full = b.width >= Design.Width * 0.9f && b.height >= Design.Height * 0.9f;
                if (!full && b.width > 2 && b.height > 2)
                {
                    entry.x = b.x * toScreen;
                    entry.y = b.y * toScreen;
                    entry.w = b.width * toScreen;
                    entry.h = b.height * toScreen;
                    // Under an open page: the topmost thing at its middle is not it nor inside it.
                    var picked = panel.Pick(b.center);
                    entry.covered = picked == null || !(picked == e || e.Contains(picked));
                    // An on-screen check: half of it inside the screen.
                    var tb = panel.visualTree.layout;
                    if (b.center.x >= 0 && b.center.y >= 0 && b.center.x <= tb.width && b.center.y <= tb.height) list.Add(entry);
                }
            }
            // The inside of a button is the button.
            if (e is UiButton || e is FeltButton || e is NameBox) return;
            var n = e.hierarchy.childCount;
            for (int i = 0; i < n; i++) Walk(e.hierarchy[i], opacity, screen, toScreen, panel, list);
        }

        static Entry Classify(VisualElement e, string screen)
        {
            lastTarget = null;
            var hs = Handlers(e);
            var item = lastTarget;
            string kind = null;
            if (e is NameBox) kind = "text box";
            else if (e is UiButton || e is FeltButton) kind = "button";
            else if (hs.Count == 0) return null;
            var tip = hs.Any(h => h.owner == "Tooltip");
            var other = hs.Where(h => h.owner != "Tooltip").ToList();
            if (kind == null)
            {
                if (other.Any(h => h.ev == "PointerDown" || h.ev == "PointerUp" || h.ev == "Click" || h.ev == "MouseDown" || h.ev == "MouseUp")) kind = "click";
                else if (other.Count > 0) kind = "hover";
                else kind = "hover words";
            }
            var words = string.Join(" ", Words(e));
            if (e is UiButton ub) words = (typeof(UiButton).GetField("label", Any).GetValue(ub) as Label)?.text ?? words;
            var entry = new Entry
            {
                screen = screen,
                words = Short(Tags.Replace(words, "")),
                kind = kind,
                events = string.Join(",", hs.Select(h => h.ev).Distinct()),
                owner = string.Join(",", hs.Select(h => h.owner).Distinct()),
                hoverWords = tip,
            };
            if (e is UiButton u) entry.enabled = u.Enabled;
            if (e is FeltButton fb) entry.enabled = (bool)(typeof(FeltButton).GetField("enabled", Any)?.GetValue(fb) ?? true);
            if (entry.words == "" && item != null) entry.words = item + (entry.owner.Contains("View") ? " (cell)" : "");
            else if (item != null && entry.owner.Contains("View")) entry.words = item + " (cell)";
            if (entry.words == "") entry.words = e.name != "" && e.name != null ? "(" + e.name + ")" : "(no words: " + entry.owner + ")";
            return entry;
        }

        /// <summary>A room's click areas in the world (people, exits, things, monsters) and its ground (tap to walk).</summary>
        static void WorldHits(string screen, List<Entry> list)
        {
            if (!(Screen is RoomScreen room)) return;
            var cam = GameRoot.I.Camera;
            Rect ToScreen(Rect a)
            {
                var p0 = cam.WorldToScreenPoint(Design.World(a.xMin, a.yMin));
                var p1 = cam.WorldToScreenPoint(Design.World(a.xMax, a.yMax));
                float x0 = Mathf.Min(p0.x, p1.x), x1 = Mathf.Max(p0.x, p1.x);
                float y0 = UnityEngine.Screen.height - Mathf.Max(p0.y, p1.y), y1 = UnityEngine.Screen.height - Mathf.Min(p0.y, p1.y);
                return Rect.MinMaxRect(x0, y0, x1, y1);
            }
            if (room.GetType().GetField("hits", Any)?.GetValue(room) is IList hits)
                foreach (var h in hits)
                {
                    var area = (Rect)Field(h, "Area");
                    var click = Field(h, "Click") as Delegate;
                    var r = ToScreen(area);
                    if (r.xMax < 0 || r.xMin > UnityEngine.Screen.width) continue;
                    list.Add(new Entry
                    {
                        screen = screen, kind = "world", words = WorldWords(click), x = r.x, y = r.y, w = r.width, h = r.height,
                        events = "tap", owner = "RoomScreen", hoverWords = Field(h, "Hover") != null,
                    });
                }
            var top = (float)(room.GetType().GetProperty("Top", Any)?.GetValue(room) ?? room.GetType().GetField("Top", Any)?.GetValue(room) ?? 0f);
            var bottom = (float)(room.GetType().GetProperty("Bottom", Any)?.GetValue(room) ?? room.GetType().GetField("Bottom", Any)?.GetValue(room) ?? 0f);
            var viewX = (float)(Field(room, "viewX") ?? 0f);
            if (bottom > top)
            {
                var g = ToScreen(Rect.MinMaxRect(viewX, top, viewX + Design.Width, bottom));
                list.Add(new Entry { screen = screen, kind = "ground", words = "the ground (tap to walk there)", x = 0, y = g.y, w = UnityEngine.Screen.width, h = g.height, events = "tap", owner = "RoomScreen" });
            }
        }

        /// <summary>Who or what a world click area is for, from its click action's captured values.</summary>
        static string WorldWords(Delegate click)
        {
            var target = click?.Target;
            if (target == null) return "(a place in the room)";
            foreach (var f in target.GetType().GetFields(Any))
            {
                var v = f.GetValue(target);
                if (v == null) continue;
                var tn = v.GetType().Name;
                if (v is RoomExit ex) return "exit to " + (Db.Room(ex.To)?.Name ?? ex.To);
                var def = Field(v, "Def");
                if (def is NpcDef nd) return nd.Name;
                if (def is MonsterDef md) return "monster: " + md.Name;
                if (def != null && Field(def, "Label") is string label) return label;
                if (tn.Contains("Boss")) return "boss";
                if (tn.Contains("Chest")) return "chest";
            }
            // A closure of a closure: one level down.
            foreach (var f in target.GetType().GetFields(Any))
                if (f.GetValue(target) is object inner && inner.GetType().Name.StartsWith("<"))
                    foreach (var g in inner.GetType().GetFields(Any))
                        if (g.GetValue(inner) is RoomExit ex2) return "exit to " + (Db.Room(ex2.To)?.Name ?? ex2.To);
            return "(" + click.Method.Name + ")";
        }

        static void ApplyRules(Entry e)
        {
            foreach (var r in rules)
            {
                if (r.screen != "" && !Regex.IsMatch(e.screen, r.screen)) continue;
                if (r.kind != "" && !Regex.IsMatch(e.kind, r.kind)) continue;
                if (r.words != "" && !Regex.IsMatch(e.words, r.words)) continue;
                e.reach = r.reach;
                e.how = r.how;
                return;
            }
            e.reach = "";
            e.how = "";
        }

        // --- Pictures ---

        [Serializable]
        class Shot
        {
            public string screen, path, windows;
            public List<Entry> entries = new List<Entry>();
        }

        /// <summary>After `delay` s (real time): a picture to `path` and a scan of the same frame to path + ".json".</summary>
        public static void Shoot(string screen, string path, float delay = 0) => GameRoot.I.StartCoroutine(ShootLater(screen, path, delay));

        static IEnumerator ShootLater(string screen, string path, float delay)
        {
            Status = "busy";
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var shot = new Shot { screen = screen, path = path, entries = Scan(screen), windows = string.Join(" > ", ModalTitles()) };
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            File.WriteAllText(path + ".json", JsonUtility.ToJson(shot, true));
            var shown = shot.entries.Where(e => !e.covered).ToList();
            Status = $"shot {screen}: {shown.Count} things ({shown.Count(e => e.reach != "")} with a key), {shot.entries.Count - shown.Count} covered";
        }

        /// <summary>Apply the rules again to every shot's list in `dir` (*.png.json), after more proofs came in. Play mode not needed.</summary>
        public static string Reapply(string dir)
        {
            int files = 0, keyed = 0;
            foreach (var path in Directory.GetFiles(dir, "*.png.json"))
            {
                var shot = JsonUtility.FromJson<Shot>(File.ReadAllText(path));
                foreach (var e in shot.entries)
                {
                    ApplyRules(e);
                    if (e.reach != "") keyed++;
                }
                File.WriteAllText(path, JsonUtility.ToJson(shot, true));
                files++;
            }
            return $"{files} shots, {keyed} things with a key";
        }

        /// <summary>The buttons of the window on top that answer to a key (UiKeys), with the key and its drawn tag.</summary>
        public static string Bound()
        {
            var scope = UiModal.Top?.Root ?? Screen?.Root;
            var parts = new List<string>();
            foreach (var b in UiKeys.All)
            {
                if (!UiKeys.Under(b.Button, scope)) continue;
                var words = (typeof(UiButton).GetField("label", Any).GetValue(b.Button) as Label)?.text;
                parts.Add($"{words}={string.Join("/", UiKeys.KeysOf(b))}{(b.Button.KeyTagText != null ? " [" + b.Button.KeyTagText + "]" : "")}{(b.Button.Enabled ? "" : " (off)")}");
            }
            return string.Join("; ", parts);
        }

        /// <summary>A short list of what Scan sees now (for a quick look in a chat).</summary>
        public static string List(string screen = "now")
        {
            var sb = new StringBuilder();
            foreach (var e in Scan(screen))
                sb.Append($"{(e.covered ? "(covered) " : "")}{e.kind}: {e.words} [{e.events} by {e.owner}]{(e.enabled ? "" : " disabled")} {(e.reach != "" ? "-> " + e.reach : "")} @{e.x:0},{e.y:0} {e.w:0}x{e.h:0}\n");
            return sb.ToString();
        }
    }
}
