using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The load trace (editor and development builds only, off unless switched on): every picture key asked of Art and
    /// every Resources path built at run time (icons, book covers, music, flipbooks, effect sheets, lab shaders), hit or
    /// miss, so a run shows which loaded files the game really asks for (the art keep list, scripts/unity_art_keep.txt).
    /// Switch it on in the editor with <see cref="EditorSwitch"/> (kept across the reload that starts Play), or start a
    /// development build with -loadtrace (written to persistentDataPath/loadtrace.txt on quit). In a release build the
    /// calls are compiled out.
    /// </summary>
    public static class LoadTrace
    {
        const string SessionKey = "Drakepg.LoadTrace";

        /// <summary>Recording now. Read once per domain (Play's reload reads the editor switch again).</summary>
        public static bool On = SwitchedOn();

        /// <summary>path -> found at least once.</summary>
        static readonly SortedDictionary<string, bool> asked = new SortedDictionary<string, bool>(StringComparer.Ordinal);

        static bool SwitchedOn()
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(SessionKey, false)) return true;
#endif
#if DEVELOPMENT_BUILD
            try
            {
                if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-loadtrace"))
                {
                    Application.quitting += () => Save(Path.Combine(Application.persistentDataPath, "loadtrace.txt"));
                    return true;
                }
            }
            catch { }
#endif
            return false;
        }

#if UNITY_EDITOR
        /// <summary>The editor's switch, kept for the editor session (survives entering Play); also switches it now.</summary>
        public static bool EditorSwitch
        {
            get => UnityEditor.SessionState.GetBool(SessionKey, false);
            set { UnityEditor.SessionState.SetBool(SessionKey, value); On = value; }
        }
#endif

        /// <summary>One ask: `path` under Resources (pictures as "Art/key"), found or not.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Note(string path, bool found)
        {
            if (!On || path == null) return;
            if (!asked.TryGetValue(path, out var was) || (!was && found)) asked[path] = found;
        }

        /// <summary>Forget what was recorded.</summary>
        public static void Clear() => asked.Clear();

        /// <summary>How many distinct paths were asked, and how many of them were never found.</summary>
        public static (int asked, int missed) Count => (asked.Count, asked.Count(kv => !kv.Value));

        /// <summary>Writes "hit|miss<tab>path" lines, sorted; returns the line count.</summary>
        public static int Save(string file)
        {
            var lines = asked.Select(kv => (kv.Value ? "hit" : "miss") + "\t" + kv.Key).ToList();
            try { File.WriteAllLines(file, lines); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Load trace: " + e.Message); }
            return lines.Count;
        }
    }
}
