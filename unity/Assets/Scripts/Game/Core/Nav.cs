using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What a battle is against and where it goes back to (BattleSceneData).</summary>
    public class BattleSetup
    {
        public string ZoneId, MonsterId;
        /// <summary>Elite affix id: fight the Elite version.</summary>
        public string Elite;
        /// <summary>A mimic sized to the zone.</summary>
        public bool Mimic;
        /// <summary>Heroic rematch of a boss.</summary>
        public bool Heroic;
        public string RoomId;
        public float X, Y;
        /// <summary>A tower floor (0 = none): its monster, twists and pay come from Tower.cs.</summary>
        public int TowerFloor;
        /// <summary>Tower fights start at full HP and MP; these come back afterwards.</summary>
        public double EntryHp, EntryMp;
    }

    /// <summary>One-shot key presses (keydown-X) and held keys, ignored while typing in a text box.</summary>
    public static class Keys
    {
        public static bool Typing
        {
            get
            {
                if (NameBox.Focused != null) return true;
                var focused = GameRoot.I?.DesignRoot?.panel?.focusController?.focusedElement as VisualElement;
                return focused is TextField || focused?.GetFirstAncestorOfType<TextField>() != null;
            }
        }

        public static bool Pressed(Key key)
        {
            if (Quiet) return false;
            var kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame && (key == Key.Enter || key == Key.Escape || !Typing);
        }

        public static bool Held(Key key)
        {
            if (Quiet) return false;
            var kb = Keyboard.current;
            return kb != null && kb[key].isPressed && !Typing;
        }

        // --- Catching a key for Options (Controls) ---

        static System.Action<Key> catching;
        static int caughtFrame = -1;

        /// <summary>While a key is being caught, and on the frame it was caught, no screen sees any key; nor while the F11 note box is up.</summary>
        static bool Quiet => catching != null || caughtFrame == UnityEngine.Time.frameCount || NoteBox.Busy;

        public static bool Catching => catching != null;

        /// <summary>The next key pressed goes to `got` (Esc too: the caller treats it as cancel) and nowhere else.</summary>
        public static void Catch(System.Action<Key> got) => catching = got;

        public static void StopCatching() => catching = null;

        /// <summary>Run by GameRoot every frame before the screen's Tick, so the caught key can't also do its old job.</summary>
        public static void CatchStep()
        {
            if (catching == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            foreach (var k in kb.allKeys)
            {
                if (k == null || !k.wasPressedThisFrame) continue;
                var got = catching;
                catching = null;
                caughtFrame = UnityEngine.Time.frameCount;
                got(k.keyCode);
                return;
            }
        }
    }
}
