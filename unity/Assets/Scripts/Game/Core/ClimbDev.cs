using System;

namespace Drakepg
{
    /// <summary>
    /// The mask climb's test things (the F1 to F6 switches, "Open everything (test)", the old game's link) are for the
    /// editor, and for a build only when it is started with -dev. A player's build never shows them.
    /// </summary>
    public static class ClimbDev
    {
        static readonly string[] args = Environment.GetCommandLineArgs();

        public static bool On =>
#if UNITY_EDITOR
            true;
#else
            Has("-dev");
#endif

        /// <summary>The switches' buttons on the fight's screen (F10); the keys work either way.</summary>
        public static bool Buttons;

        /// <summary>The start option is on the command line.</summary>
        public static bool Has(string name) => Array.IndexOf(args, name) >= 0;

        /// <summary>The word after a start option (null when it is missing).</summary>
        public static string After(string name, int skip = 0)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 + skip < args.Length ? args[i + 1 + skip] : null;
        }
    }
}
