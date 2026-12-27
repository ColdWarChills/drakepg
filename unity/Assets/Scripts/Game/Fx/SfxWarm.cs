using UnityEngine;

namespace Drakepg
{
    public static partial class Sfx
    {
        /// <summary>Every sound in the recipes, for warming up.</summary>
        static readonly string[] AllNames =
        {
            "click", "open", "slash", "hit", "crit", "miss", "charge", "fireball", "explode", "heal", "coin", "levelup", "step", "alert", "encounter",
            "victory", "defeat", "quest", "warning", "denied", "equip", "rare", "sigil", "eclipse", "recall", "omen", "page", "whoosh", "block",
            "debuff", "stun", "burn", "freeze", "splash", "gust", "quake", "zap", "holy", "void", "turn", "swish", "glint", "splat", "thud",
            "crinkle", "rip", "paper_light", "paper_crush", "paper_land", "dash", "shatter",
            "stamp", "join", "deal", "tick", "cue", "tap", "boss_charge", "boss_call", "boss_freeze", "ring", "pluck", "gulp", "squeak", "klonk", "tok", "timber", "whoops", "heave", "clang", "gong", "flip", "sizzle", "snap", "wheel", "boing",
            "slap", "cackle", "bonk", "sproing", "gasp_1", "gasp_2", "gasp_3", "sneeze", "deflate", "honk", "slither",
            "wakes", "springs", "stamps", "folds", "oldbell", "stings", "slurps", "buzzes",
            "knits", "twangs", "tears", "spits", "wool", "trips", "whips",
        };

        static int warmName, warmClip;

        /// <summary>Sounds made or rendered on their first play since the frame log last cleared it (a frame-time check
        /// names them); kept short.</summary>
        public static string FirstPlayNote
        {
            get => firstPlayNote;
            set => firstPlayNote = value.Length > 160 ? value.Substring(0, 160) : value;
        }
        static string firstPlayNote = "";

        /// <summary>Every clip not rendered yet, now (a fight's Enter, before its first frame): a climb started straight
        /// from boot (the frame log, a quick click through) never renders a sound on its first play mid-fight. Nothing to
        /// do once the boot warm-up has finished.</summary>
        public static int WarmUpNow()
        {
            int n = 0;
            while (WarmUpStep()) n++;
            return n;
        }

        /// <summary>
        /// Renders one clip that hasn't been made yet and returns true, or false once all are ready. GameRoot calls it
        /// once a frame after boot, so a sound's first play (mid-fight) never stalls a frame.
        /// </summary>
        public static bool WarmUpStep()
        {
            if (!Application.isPlaying) return false;
            while (warmName < AllNames.Length)
            {
                var name = AllNames[warmName];
                if (!sounds.TryGetValue(name, out var sound))
                {
                    using (LoadLog.Time("sound " + name)) sound = Describe(name);
                    sounds[name] = sound;
                }
                if (sound == null || warmClip >= sound.Clips.Length)
                {
                    warmName++;
                    warmClip = 0;
                    continue;
                }
                var k = warmClip++;
                if (sound.Clips[k] != null) continue;
                double v = sound.Drifts ? 1 + Drift * ((k + 0.5) / DriftSteps - 0.5) : 1;
                using (LoadLog.Time("sound render " + name + " " + k)) sound.Clips[k] = Render(sound.Drifts ? name + "_" + k : name, name, v);
                return true;
            }
            return false;
        }
    }
}
