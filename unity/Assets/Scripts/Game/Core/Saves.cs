using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Where saves and settings live (SaveSystem.ts, settings.ts): PlayerPrefs, which a web build keeps in the browser's
    /// IndexedDB. The text is the web format (Rules.SaveFile), so a save exported from the Phaser game can be imported.
    /// </summary>
    public static class Saves
    {
        const string OriginalKey = "drakepg.save";
        const string PreviousMageKey = "drakepg.mage";
        const string MageKey = "drakepg.mage.spells";
        static string Key = OriginalKey;
        public static bool HasMage => PlayerPrefs.HasKey(MageKey);
        public static bool HasPreviousMage => PlayerPrefs.HasKey(PreviousMageKey);
        public static void SelectMage(bool mage, bool previous = false) => Key = !mage ? OriginalKey : previous ? PreviousMageKey : MageKey;
        const string StoryKey = "drakepg.storyText";
        const string MuteKey = "drakepg.muted";
        const string SpeedKey = "drakepg.battleSpeed";
        const string ShakeKey = "drakepg.shake";
        const string FlashKey = "drakepg.flashes";
        const string VolumeKey = "drakepg.volume";
        const string PaperHeroKey = "drakepg.paperHero";
        const string PaperHitsKey = "drakepg.paperHits";
        const string MenuVolumeKey = "drakepg.menuVolume";
        const string SellAskKey = "drakepg.sellAsk";

        /// <summary>Show the full story dialogue for quests (off: one short line).</summary>
        public static bool StoryText;
        public static bool Muted;
        /// <summary>The hero fights as the pinned paper doll (World/DollHero.cs; on by default, the designer 2026-12-03).</summary>
        public static bool PaperHero = true;
        /// <summary>Elements land as cut-paper shapes (Fx/FxPaperHits.cs) instead of particles (on by default, the designer
        /// 2026-12-05).</summary>
        public static bool PaperHits = true;
        /// <summary>How fast battles play: 1 or 2 (the x2 button in battle).</summary>
        public static int BattleSpeed = 1;
        /// <summary>Screen shake and flashes (Options): 0 full, 1 low, 2 off.</summary>
        public static int Shake, Flashes;
        /// <summary>The game's sound volume in percent (25-100); Muted is off.</summary>
        public static int Volume = 100;
        /// <summary>Menu sounds (clicks, panels, the bag, a shop's coin: Sfx.Menu) in percent: 0 (off), 25-100.</summary>
        public static int MenuVolume = 100;
        /// <summary>A right-click sale in a shop asks first (InventoryPanel); "Don't ask again" turns it off, Options back on.
        /// Pieces that matter always ask (Rules.Shop.AlwaysAsk).</summary>
        public static bool SellAsk = true;

        public static float ShakeScale => Shake == 0 ? 1 : Shake == 1 ? 0.4f : 0;
        public static float FlashScale => Flashes == 0 ? 1 : Flashes == 1 ? 0.35f : 0;

        public static void Init()
        {
            SelectMage(false);
            StoryText = PlayerPrefs.GetInt(StoryKey, 0) == 1;
            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            PaperHero = PlayerPrefs.GetInt(PaperHeroKey, 1) == 1;
            PaperHits = PlayerPrefs.GetInt(PaperHitsKey, 1) == 1;
            SellAsk = PlayerPrefs.GetInt(SellAskKey, 1) == 1;
            BattleSpeed = PlayerPrefs.GetInt(SpeedKey, 1) == 2 ? 2 : 1;
            Shake = Mathf.Clamp(PlayerPrefs.GetInt(ShakeKey, 0), 0, 2);
            Flashes = Mathf.Clamp(PlayerPrefs.GetInt(FlashKey, 0), 0, 2);
            Volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 100) / 25 * 25, 25, 100);
            // Not set yet on this device: as loud as the game, or off where the game's sound is off.
            MenuVolume = PlayerPrefs.HasKey(MenuVolumeKey) ? Mathf.Clamp(PlayerPrefs.GetInt(MenuVolumeKey) / 25 * 25, 0, 100) : Muted ? 0 : 100;
            Controls.Load();
        }

        public static void SaveSettings()
        {
            PlayerPrefs.SetInt(StoryKey, StoryText ? 1 : 0);
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.SetInt(PaperHeroKey, PaperHero ? 1 : 0);
            PlayerPrefs.SetInt(PaperHitsKey, PaperHits ? 1 : 0);
            PlayerPrefs.SetInt(SellAskKey, SellAsk ? 1 : 0);
            PlayerPrefs.SetInt(SpeedKey, BattleSpeed);
            PlayerPrefs.SetInt(ShakeKey, Shake);
            PlayerPrefs.SetInt(FlashKey, Flashes);
            PlayerPrefs.SetInt(VolumeKey, Volume);
            PlayerPrefs.SetInt(MenuVolumeKey, MenuVolume);
            PlayerPrefs.Save();
        }

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static bool Save(Player player)
        {
            try
            {
                PlayerPrefs.SetString(Key, SaveFile.Write(player));
                PlayerPrefs.Save();
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
                return false;
            }
        }

        public static Player Load() => HasSave ? SaveFile.Read(PlayerPrefs.GetString(Key)) : null;

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        /// <summary>The save as text (to copy out), or null.</summary>
        public static string Export() => HasSave ? PlayerPrefs.GetString(Key) : null;

        /// <summary>Replace the save with pasted text (e.g. from the web version). False if it can't be read.</summary>
        public static bool Import(string text)
        {
            var p = SaveFile.Read(text);
            if (p == null) return false;
            return Save(p);
        }

        // --- Picking a save file (Import on the title) ---

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DrakepgPickerInit();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DrakepgPickSaveFile(string objectName, string methodName);
#endif

        static System.Action<string> picked;

        /// <summary>The browser starts watching the pointer, so a pick knows whether the button is still held.</summary>
        public static void PreparePicker()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            DrakepgPickerInit();
#endif
        }

        /// <summary>
        /// Ask for a save file and get its text. In the browser this is called on the press (Plugins/WebGL/SaveFile.jslib
        /// opens the picker on the release, or at once if the click is already over); the editor shows a file
        /// dialog; a desktop build reads the clipboard.
        /// </summary>
        public static void PickFile(System.Action<string> onText)
        {
            picked = onText;
#if UNITY_WEBGL && !UNITY_EDITOR
            DrakepgPickSaveFile(GameRoot.I.gameObject.name, nameof(GameRoot.OnSaveFile));
#elif UNITY_EDITOR
            var path = UnityEditor.EditorUtility.OpenFilePanel("Import a drakepg save", "", "json,txt");
            if (!string.IsNullOrEmpty(path)) Picked(System.IO.File.ReadAllText(path));
#else
            Picked(GUIUtility.systemCopyBuffer);
#endif
        }

        /// <summary>The picked file's text (GameRoot.OnSaveFile passes it on from the browser).</summary>
        public static void Picked(string text)
        {
            var done = picked;
            picked = null;
            done?.Invoke(text);
        }

        /// <summary>The browser opens its picker on a release, the editor and desktop on a click.</summary>
        public static bool PickOnPress => Application.platform == RuntimePlatform.WebGLPlayer;
    }
}
