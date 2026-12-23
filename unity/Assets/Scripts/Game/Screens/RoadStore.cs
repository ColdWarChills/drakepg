using System;
using System.IO;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// What he has won on the road (RoadGains), in a small file of its own beside the older climb's (ClimbStore, not touched
    /// here): the paper, how strong each mask is, how many giants are down. The editor and a build each have theirs.
    /// </summary>
    public static class RoadStore
    {
        static RoadGains gains;
        static string pathOverride;

        public static string FilePath => pathOverride ?? Path.Combine(Application.persistentDataPath, Application.isEditor ? "mask-road-editor.json" : "mask-road.json");

        /// <summary>Tests and the driver: read and write another file (null: the real one again).</summary>
        public static void Use(string path)
        {
            pathOverride = path;
            gains = null;
        }

        public static RoadGains Gains
        {
            get
            {
                if (gains == null) Load();
                return gains;
            }
        }

        static void Load()
        {
            gains = null;
            try
            {
                if (File.Exists(FilePath)) gains = JsonUtility.FromJson<RoadGains>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("The road: could not read its progress file, starting fresh. " + e.Message);
                try { File.Copy(FilePath, FilePath + ".unreadable", true); } catch (Exception) { }
            }
            gains ??= new RoadGains();
            gains.Paper = Mathf.Max(0, gains.Paper);
            gains.Giants = Mathf.Max(0, gains.Giants);
            Array.Resize(ref gains.Steps, MaskClimb.Kinds);
            for (int i = 0; i < gains.Steps.Length; i++) gains.Steps[i] = Mathf.Max(0, gains.Steps[i]);
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string next = FilePath + ".new";
                File.WriteAllText(next, JsonUtility.ToJson(Gains, true));
                if (File.Exists(FilePath)) File.Replace(next, FilePath, null);
                else File.Move(next, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("The road: could not save. " + e.Message);
            }
        }

        /// <summary>The test link on the title: the road as on the first day. The file as it was stays beside it (.before).</summary>
        public static void Reset()
        {
            // Only when there is something to lose: twice in a row must not put the empty one over it.
            try { if (Gains.Fights > 0 && File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".before", true); } catch (Exception) { }
            gains = new RoadGains();
            Save();
        }
    }
}
