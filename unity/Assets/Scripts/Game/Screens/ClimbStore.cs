using System;
using System.IO;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The mask climb's progress between climbs (ClimbProgress, the last climb and the masks worn), in its own small JSON
    /// file. The campaign save is PlayerPrefs, which Unity already keeps apart for the editor and a build; a file in
    /// persistentDataPath is shared by both, so the editor's file has its own name. Nothing of the campaign is touched.
    /// </summary>
    public static class ClimbStore
    {
        [Serializable]
        sealed class Kept
        {
            public ClimbProgress Progress = new ClimbProgress();
            public int Tier = 1;
            public int[] Worn = { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
            // Masks the room has shown on their stands; a won mask not in it yet gets its arrival. A file from before
            // this has SeenKept false: every mask it owns counts as seen.
            public bool SeenKept;
            public System.Collections.Generic.List<int> Seen = new System.Collections.Generic.List<int>();
        }

        static Kept data;
        static string pathOverride;

        public static string FilePath => pathOverride ?? Path.Combine(Application.persistentDataPath,
            Application.isEditor ? "mask-climb-editor.json" : "mask-climb.json");

        /// <summary>A progress file exists: Play opens the masks screen instead of going straight into climb 1.</summary>
        public static bool Exists => File.Exists(FilePath);

        /// <summary>Tests and the driver: read and write another file (null = the real one again).</summary>
        public static void Use(string path)
        {
            pathOverride = path;
            data = null;
        }

        static Kept Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static ClimbProgress Progress => Data.Progress;

        static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<Kept>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mask climb: could not read the progress file, starting fresh. " + e.Message);
            }
            data ??= new Kept();
            var p = data.Progress ??= new ClimbProgress();
            p.Owned ??= new System.Collections.Generic.List<int>();
            foreach (int k in new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead }) if (!p.Owns(k)) p.Owned.Add(k);
            if (p.Wins == null || p.Wins.Length != 3) p.Wins = new int[3];
            if (p.Best == null || p.Best.Length != 3) p.Best = new float[3];
            p.Open = Mathf.Clamp(p.Open, 1, 3);
            data.Seen ??= new System.Collections.Generic.List<int>();
            if (!data.SeenKept)
            {
                data.SeenKept = true;
                foreach (int k in p.Owned) if (!data.Seen.Contains(k)) data.Seen.Add(k);
            }
        }

        /// <summary>The room has not shown this owned mask on its stand yet (a first win since the last visit).</summary>
        public static bool IsNew(int kind) => Progress.Owns(kind) && !Data.Seen.Contains(kind);

        /// <summary>The room showed it: saved only when it was new, so opening the room never makes a file.</summary>
        public static void MarkSeen(int kind)
        {
            if (!IsNew(kind)) return;
            Data.Seen.Add(kind);
            Save();
        }

        /// <summary>The climb and masks last started, if they are still allowed; else climb 1 with the three starters.</summary>
        public static ClimbSetup LastSetup
        {
            get
            {
                var setup = new ClimbSetup { Tier = Data.Tier, Worn = Data.Worn != null ? (int[])Data.Worn.Clone() : null };
                return Progress.Allowed(setup) ? setup : new ClimbSetup();
            }
        }

        public static void Remember(ClimbSetup setup)
        {
            Data.Tier = setup.Tier;
            Data.Worn = (int[])setup.Worn.Clone();
            Save();
        }

        /// <summary>Call once when a climb ends: pays a won climb and saves.</summary>
        public static ClimbReward Finish(MaskClimb run)
        {
            var reward = Progress.Finish(run);
            if (reward.Won) Save();
            return reward;
        }

        public static void UnlockAll()
        {
            Progress.UnlockAll();
            Save();
        }

        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mask climb: could not save the progress file. " + e.Message);
            }
        }

        /// <summary>The boss at the top of climb `tier` (1 to 3), by its own name.</summary>
        public static string BossName(int tier)
        {
            int t = Mathf.Clamp(tier, 1, 3) - 1;
            return Db.Monster(Tower.FloorDef(ClimbBook.Boss[t]).MonsterId)?.Name ?? "boss";
        }

        /// <summary>Seconds as m:ss.</summary>
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
