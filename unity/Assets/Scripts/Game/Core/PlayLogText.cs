using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Drakepg
{
    /// <summary>
    /// The pure half of the play record (PlayLog): one JSON object per line, cutting the last seconds of a record, and
    /// which old files go past the cap. No Unity calls, so EditMode tests cover it.
    /// </summary>
    public static class PlayLogText
    {
        /// <summary>One record line being built: `t` and `e` first, then fields in the order they were added.</summary>
        public class Line
        {
            readonly StringBuilder sb = new StringBuilder();

            public Line(double t, string e)
            {
                sb.Append("{\"t\":").Append(Num(Math.Round(t, 2))).Append(",\"e\":").Append(Str(e));
            }

            Line Key(string k)
            {
                sb.Append(',').Append(Str(k)).Append(':');
                return this;
            }

            public Line Add(string k, string v)
            {
                Key(k).Append(v == null ? "null" : Str(v));
                return this;
            }

            public Line Add(string k, double v)
            {
                Key(k).Append(Num(v));
                return this;
            }

            public Line Add(string k, bool v)
            {
                Key(k).Append(v ? "true" : "false");
                return this;
            }

            public Line Add(string k, IDictionary<string, int> v)
            {
                Key(k).Append('{');
                var first = true;
                foreach (var kv in v.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append(Str(kv.Key)).Append(':').Append(kv.Value.ToString(CultureInfo.InvariantCulture));
                }
                sb.Append('}');
                return this;
            }

            public Line Add(string k, IEnumerable<string> v)
            {
                Key(k).Append('[').Append(string.Join(",", v.Select(Str))).Append(']');
                return this;
            }

            StringBuilder Append(string s) => sb.Append(s);
            StringBuilder Append(char c) => sb.Append(c);

            public override string ToString() => sb.ToString() + "}";
        }

        /// <summary>A number the way JSON wants it, whatever the machine's locale (never "12,5"); NaN and infinity as 0.</summary>
        public static string Num(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            if (Math.Abs(v - Math.Round(v)) < 1e-9 && Math.Abs(v) < 1e15) return ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
            return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>A JSON string: quotes, backslashes and control characters escaped; other characters kept as they are (UTF-8 file).</summary>
        public static string Str(string s)
        {
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20 || c == (char)0x2028 || c == (char)0x2029) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>The lines written in the last `seconds` before `now` (each kept with its `t`), oldest first.</summary>
        public static List<string> Tail(IReadOnlyList<(double t, string line)> lines, double now, double seconds) =>
            lines.Where(l => l.t >= now - seconds && l.t <= now).Select(l => l.line).ToList();

        /// <summary>A session's file name stem from its start time: 20261129-143005.</summary>
        public static string SessionName(DateTime start) => start.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

        static readonly Regex SessionFile = new Regex(@"^(\d{8}-\d{6})(?:-(\d+))?\.jsonl$");
        static readonly Regex NoteFolder = new Regex(@"^(\d{8}-\d{6})(?:-(\d+))?_(\d+)$");

        public static bool IsSessionFile(string name) => SessionFile.IsMatch(name);
        public static bool IsNoteFolder(string name) => NoteFolder.IsMatch(name);

        /// <summary>
        /// How new a session file or note folder is: its start time, then the same-second session's number (none = 1,
        /// then -2, -3 ... -10), then the note's number (_10 after _9). Null for names that aren't ours.
        /// </summary>
        public static (string stamp, long run, long note)? Age(string name, bool folder)
        {
            var m = (folder ? NoteFolder : SessionFile).Match(name ?? "");
            if (!m.Success) return null;
            long N(Group g, long none) => g.Success && long.TryParse(g.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : none;
            return (m.Groups[1].Value, N(m.Groups[2], 1), folder ? N(m.Groups[3], 0) : 0);
        }

        /// <summary>
        /// Which of `names` (session files or note folders, named from their start time) go when only the newest `keep`
        /// stay. Names that aren't ours are never picked.
        /// </summary>
        public static List<string> PastCap(IEnumerable<string> names, int keep, bool folders) =>
            names.Select(n => (n, age: Age(n, folders))).Where(x => x.age != null)
                .OrderByDescending(x => x.age.Value.stamp, StringComparer.Ordinal).ThenByDescending(x => x.age.Value.run).ThenByDescending(x => x.age.Value.note)
                .Skip(Math.Max(0, keep)).Select(x => x.n).ToList();

        /// <summary>A session file's lines say the editor helper drove it: a session line with driven true, or a `driven` line.</summary>
        public static bool IsDriven(IEnumerable<string> lines) =>
            lines.Any(l => l != null && (l.Contains("\"driven\":true") || l.Contains("\"e\":\"driven\"")));

        /// <summary>
        /// Session files past the caps, driven ones and played ones counted apart, so a busy evening of editor checks
        /// never pushes out a session a person played.
        /// </summary>
        public static List<string> PastCap(IEnumerable<string> names, Func<string, bool> driven, int keepDriven, int keepPlayed)
        {
            var ours = names.Where(IsSessionFile).ToList();
            return PastCap(ours.Where(driven), keepDriven, false).Concat(PastCap(ours.Where(n => !driven(n)), keepPlayed, false)).ToList();
        }

        /// <summary>The first line of a stack trace that isn't the logger itself (where an error came from), cut short.</summary>
        public static string FirstFrame(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return null;
            foreach (var raw in stack.Split('\n'))
            {
                var l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("UnityEngine.Debug") || l.StartsWith("UnityEngine.Logger") || l.StartsWith("Drakepg.PlayLog")) continue;
                return Cut(l, 200);
            }
            return null;
        }

        /// <summary>At most `max` characters, "..." marking a cut.</summary>
        public static string Cut(string s, int max) => s == null || s.Length <= max ? s : s.Substring(0, Math.Max(0, max - 3)) + "...";

        /// <summary>The note's text file: the typed line, when, where.</summary>
        public static string NoteText(string text, DateTime at, double t, string room, string hero) =>
            $"{text}\n\ntime: {at.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} (t {Num(Math.Round(t, 1))} s)\nroom: {room ?? "-"}\nhero: {hero ?? "-"}\n";
    }
}
