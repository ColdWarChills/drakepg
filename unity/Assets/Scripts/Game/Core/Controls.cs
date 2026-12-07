using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drakepg
{
    /// <summary>
    /// The game's keys, each changeable in Options (Ui/OptionsPanel.cs) and remembered on this device (Saves). Screens ask
    /// for an action ("map"), never a key. Some keys always work and can't be taken: Enter (confirm), Esc (back), Space
    /// (in a window, talk or card: yes and go on), the arrows (walk), ` (cheats), F12 (a picture) and F11 (a note for the
    /// play record, Ui/NoteBox.cs). Space is also the dash's own key in a room with nothing open (the only action that may
    /// hold it; moved off, Space talks there again).
    /// </summary>
    public static class Controls
    {
        /// <summary>Where an action is used. Two actions may share a key only if they are never used in the same place.</summary>
        [Flags]
        public enum Where { Room = 1, Battle = 2 }

        public class Action
        {
            public readonly string Id, Name;
            public readonly Where Where;
            public readonly Key Default;

            public Action(string id, string name, Where where, Key key)
            {
                Id = id;
                Name = name;
                Where = where;
                Default = key;
            }
        }

        public static readonly Action[] All =
        {
            new Action("up", "Walk up", Where.Room, Key.W),
            new Action("down", "Walk down", Where.Room, Key.S),
            new Action("left", "Walk left", Where.Room, Key.A),
            new Action("right", "Walk right", Where.Room, Key.D),
            new Action("dash", "Dash", Where.Room, Key.Space),
            new Action("talk", "Talk, go on", Where.Room | Where.Battle, Key.E),
            new Action("character", "Character", Where.Room, Key.C),
            new Action("bag", "Inventory", Where.Room, Key.I),
            new Action("map", "Map", Where.Room, Key.M),
            new Action("spellbook", "Spellbook", Where.Room, Key.K),
            // The room's quick bar (Ui/QuickBar.cs): the dash above, then three item slots on the number row (the fight's
            // buttons use the same keys, never in the same place).
            new Action("potion", "Health Potion", Where.Room, Key.Digit1),
            new Action("mana", "Mana Potion", Where.Room, Key.Digit2),
            new Action("recall", "Recall Scroll", Where.Room, Key.Digit3),
            new Action("act1", "Button 1", Where.Battle, Key.Digit1),
            new Action("act2", "Button 2", Where.Battle, Key.Digit2),
            new Action("act3", "Button 3", Where.Battle, Key.Digit3),
            new Action("act4", "Button 4", Where.Battle, Key.Digit4),
            new Action("act5", "Button 5", Where.Battle, Key.Digit5),
            new Action("act6", "Button 6", Where.Battle, Key.Digit6),
            new Action("speed", "Battle speed", Where.Battle, Key.S),
        };

        static readonly Dictionary<string, Key> keys = new Dictionary<string, Key>();

        static Action Find(string id) => All.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException("No control " + id);

        public static Key KeyOf(string id) => keys.TryGetValue(id, out var k) ? k : Find(id).Default;

        /// <summary>The action's key as the Key enum's name ("Q", "LeftShift"), the way the saved text spells it (tests).</summary>
        public static string KeyId(string id) => KeyOf(id).ToString();

        public static bool Pressed(string id) => Keys.Pressed(KeyOf(id));
        public static bool Held(string id) => Keys.Held(KeyOf(id));

        /// <summary>The key's name as printed on the keyboard (the layout's letter), for the Options page and hints.</summary>
        public static string Name(Key key)
        {
            if (key == Key.Space) return "Space";
            if (key == Key.Tab) return "Tab";
            if (key == Key.LeftShift) return "Left Shift";
            if (key == Key.RightShift) return "Right Shift";
            // The number row: the digit printed on the cap, not what the layout types (Lithuanian gives Ą Č Ę...).
            if (key >= Key.Digit1 && key <= Key.Digit9) return (key - Key.Digit1 + 1).ToString();
            if (key == Key.Digit0) return "0";
            if (key >= Key.Numpad0 && key <= Key.Numpad9) return "Num " + (key - Key.Numpad0);
            if (key >= Key.F1 && key <= Key.F12) return "F" + (key - Key.F1 + 1);
            string n = null;
            try { n = Keyboard.current?[key]?.displayName; }
            catch (Exception) { }
            if (string.IsNullOrEmpty(n)) n = key.ToString();
            return n.Length == 1 ? n.ToUpperInvariant() : n;
        }

        /// <summary>The action's key, as printed ("E").</summary>
        public static string Label(string id) => Name(KeyOf(id));

        /// <summary>At most three letters, for the small key dot on a battle button.</summary>
        public static string Short(string id)
        {
            var key = KeyOf(id);
            if (key == Key.LeftShift || key == Key.RightShift) return "Shf";
            if (key == Key.Space) return "Spc";
            if (key >= Key.Numpad0 && key <= Key.Numpad9) return "N" + (key - Key.Numpad0);
            var n = Name(key);
            return n.Length <= 3 ? n : n.Substring(0, 3);
        }

        /// <summary>
        /// Keys an action can take: letters, digits (also on the numpad), F1-F10, punctuation, Tab and Shift. Not the
        /// keys that always work, nor Ctrl, Alt or the system keys (a browser takes Ctrl+W and Alt for itself).
        /// </summary>
        public static bool Allowed(Key key, string id = null)
        {
            // Space: the dash's alone (its default); every other action leaves it to windows and talk.
            if (key == Key.Space) return id == "dash";
            if (key >= Key.A && key <= Key.Z) return true;
            if (key >= Key.Digit1 && key <= Key.Digit0) return true;
            if (key >= Key.Numpad0 && key <= Key.Numpad9) return true;
            // F11 is the note key (NoteBox), F12 the picture key.
            if (key >= Key.F1 && key <= Key.F10) return true;
            switch (key)
            {
                case Key.Tab:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.Comma:
                case Key.Period:
                case Key.Slash:
                case Key.Semicolon:
                case Key.Quote:
                case Key.LeftBracket:
                case Key.RightBracket:
                case Key.Minus:
                case Key.Equals:
                case Key.Backslash:
                    return true;
            }
            return false;
        }

        /// <summary>Why a key can't be taken, in a few words, or null when it can.</summary>
        public static string WhyNot(Key key, string id = null)
        {
            if (Allowed(key, id)) return null;
            switch (key)
            {
                case Key.Space: return "Space is the dash's key, and yes in windows.";
                case Key.Enter:
                case Key.NumpadEnter: return "Enter always confirms.";
                case Key.UpArrow:
                case Key.DownArrow:
                case Key.LeftArrow:
                case Key.RightArrow: return "The arrows always walk.";
                case Key.Backquote: return "` opens the cheats.";
            }
            return Name(key) + " can't be used.";
        }

        static bool Clash(Action a, Action b) => a != b && (a.Where & b.Where) != 0;

        /// <summary>
        /// Give `id` the key. An action in the same place that had it takes this one's old key (a swap). Returns the
        /// names of the actions that moved, or null if it couldn't be done without two actions sharing a key. A moved action
        /// whose new key it can't take (the dash's Space) gets the first free key of `Spare` instead. `save` false: this
        /// session only (tests).
        /// </summary>
        public static List<string> Bind(string id, Key key, bool save = true)
        {
            var me = Find(id);
            var old = KeyOf(id);
            if (old == key) return new List<string>();
            var moved = All.Where(a => Clash(a, me) && KeyOf(a.Id) == key).ToList();
            var before = new Dictionary<string, Key>(keys);
            keys[id] = key;
            foreach (var a in moved)
            {
                keys[a.Id] = old;
                // The old key can't be theirs (the dash's Space): the first free key of the fallback list instead.
                if (Allowed(old, a.Id)) continue;
                foreach (var free in Spare)
                {
                    keys[a.Id] = free;
                    if (Free(a.Id)) break;
                }
            }
            if (!Valid())
            {
                keys.Clear();
                foreach (var kv in before) keys[kv.Key] = kv.Value;
                return null;
            }
            if (save) Save();
            return moved.Select(a => a.Name).ToList();
        }

        public static void Reset()
        {
            keys.Clear();
            Save();
        }

        public static bool IsDefault => All.All(a => KeyOf(a.Id) == a.Default);

        /// <summary>No two actions used in the same place share a key, and every key can be taken.</summary>
        static bool Valid()
        {
            foreach (var a in All)
            {
                if (!Allowed(KeyOf(a.Id), a.Id)) return false;
                foreach (var b in All)
                    if (Clash(a, b) && KeyOf(a.Id) == KeyOf(b.Id)) return false;
            }
            return true;
        }

        const string Pref = "drakepg.keys";

        /// <summary>Read the saved keys ("map=Tab;talk=F"); anything unreadable, or a set that clashes, is the defaults.</summary>
        public static void Load() => Read(PlayerPrefs.GetString(Pref, ""));

        /// <summary>Free keys a moved or newer action falls back to, in this order (the number row first, as the quick bar's slots).</summary>
        static readonly Key[] Spare =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
            Key.R, Key.F, Key.G, Key.Z, Key.X, Key.V, Key.B, Key.Q, Key.Tab,
        };

        /// <summary>
        /// Actions added after keys could be saved, oldest first, each with the free keys it falls back to. A set saved
        /// before one of them may already use its default key in the same place: the set keeps it, and the newer action
        /// takes the first free key of its list (not saved, so a later Reset or rebinding settles it).
        /// </summary>
        static readonly (string id, Key[] fallback)[] Newer =
        {
            ("dash", new[] { Key.LeftShift, Key.RightShift, Key.Tab, Key.Q, Key.R, Key.F, Key.G }),
            ("potion", Spare),
            ("mana", Spare),
            ("recall", Spare),
        };

        /// <summary>No other action used in the same place has this action's key (and the key can be taken); `ignore`: actions left out.</summary>
        static bool Free(string id, ICollection<string> ignore = null)
        {
            var me = Find(id);
            var key = KeyOf(id);
            return Allowed(key, id) && !All.Any(a => Clash(a, me) && (ignore == null || !ignore.Contains(a.Id)) && KeyOf(a.Id) == key);
        }

        /// <summary>Load's work on a saved text (tests feed it one without touching the device's settings).</summary>
        public static void Read(string text)
        {
            keys.Clear();
            foreach (var part in (text ?? "").Split(';'))
            {
                var bits = part.Split('=');
                if (bits.Length != 2) continue;
                if (All.Any(a => a.Id == bits[0]) && Enum.TryParse(bits[1], out Key k) && Enum.IsDefined(typeof(Key), k)) keys[bits[0]] = k;
            }
            // Oldest first, each settled as it was before the next one existed (newer ones not in the set are left out), so
            // a dash that fell back to Q keeps Q and the potion moves on instead.
            for (int i = 0; i < Newer.Length; i++)
            {
                var (id, fallback) = Newer[i];
                var later = Newer.Skip(i + 1).Select(n => n.id).Where(n => !keys.ContainsKey(n)).ToList();
                if (keys.ContainsKey(id) || Free(id, later)) continue;
                foreach (var free in fallback)
                {
                    keys[id] = free;
                    if (Free(id, later)) break;
                    keys.Remove(id);
                }
            }
            if (!Valid())
            {
                Debug.LogWarning("drakepg: saved keys clash or can't be used; back to the defaults.");
                keys.Clear();
            }
        }

        static void Save()
        {
            var changed = All.Where(a => KeyOf(a.Id) != a.Default).Select(a => a.Id + "=" + KeyOf(a.Id));
            PlayerPrefs.SetString(Pref, string.Join(";", changed));
            PlayerPrefs.Save();
        }
    }
}
