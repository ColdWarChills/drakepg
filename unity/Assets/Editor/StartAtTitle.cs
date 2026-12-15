using UnityEditor;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Menu Drakepg, Start at the title: a tick that makes Play open the Title (for tools that press Play and expect it)
    /// instead of the opening fight. Off by default; kept per machine (EditorPrefs), read by GameRoot.Start.
    /// </summary>
    public static class StartAtTitle
    {
        const string Item = "Drakepg/Start at the title";

        [MenuItem(Item)]
        static void Toggle() => Set(!EditorPrefs.GetBool(GameRoot.StartAtTitleKey, false));

        [MenuItem(Item, true)]
        static bool Check()
        {
            Menu.SetChecked(Item, EditorPrefs.GetBool(GameRoot.StartAtTitleKey, false));
            return true;
        }

        /// <summary>Set the switch (true: Play opens the Title). Returns what it is now.</summary>
        public static string Set(bool on)
        {
            EditorPrefs.SetBool(GameRoot.StartAtTitleKey, on);
            Menu.SetChecked(Item, on);
            return on ? "Play opens the Title" : "Play opens the opening fight";
        }
    }
}
