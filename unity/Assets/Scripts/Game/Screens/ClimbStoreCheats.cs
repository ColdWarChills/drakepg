using System;
using System.Collections.Generic;
using System.IO;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The cheats' side of the progress file (Ui/ClimbCheats.cs). Before a cheat touches the file it is copied beside itself,
    // `<name>.before-cheats.json`, and that copy stays the one before every cheat until "My save back" puts it back: a later
    // session never writes over it (it only adds a dated copy of its own). A copy with nothing in it means there was no file.
    public static partial class ClimbStore
    {
        /// <summary>The climb on the screen (null: none). While it is a cheated one the first minutes' marks go nowhere.</summary>
        public static MaskClimb Fight;
        static bool Cheating => Fight != null && Fight.Cheated;
        static readonly HashSet<int> cheatLearned = new HashSet<int>();
        // Files whose copy was made or seen in this session.
        static readonly HashSet<string> copied = new HashSet<string>();

        static string Beside(string what) => Path.Combine(Path.GetDirectoryName(FilePath) ?? ".", Path.GetFileNameWithoutExtension(FilePath) + "." + what + ".json");
        /// <summary>The save as it was before the first cheat.</summary>
        public static string BeforeCheats => Beside("before-cheats");
        /// <summary>A cheat has touched the save, and the one before it can be put back.</summary>
        public static bool CanPutBack => File.Exists(BeforeCheats);
        /// <summary>When that copy was made.</summary>
        public static DateTime PutBackFrom => File.GetLastWriteTime(BeforeCheats);

        /// <summary>The save is copied (once) before a cheat changes it. False: it could not be, and the cheat must not run.</summary>
        static bool KeepBefore()
        {
            try
            {
                if (copied.Contains(FilePath) && File.Exists(BeforeCheats)) return true;
                var now = File.Exists(FilePath) ? File.ReadAllBytes(FilePath) : new byte[0];
                // An older copy not put back yet stays; this session's save gets a dated one beside it.
                WriteNew(File.Exists(BeforeCheats) ? Beside("before-cheats-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")) : BeforeCheats, now);
                copied.Add(FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mask climb: the save could not be copied, so the cheat did nothing. " + e.Message);
                return false;
            }
        }

        // Written whole beside its place, read back, then moved there; never over a file that exists.
        static void WriteNew(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            string part = path + ".part";
            File.WriteAllBytes(part, bytes);
            if (!Same(File.ReadAllBytes(part), bytes)) throw new IOException("the copy differs from the save");
            File.Move(part, path);
        }

        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static bool Cheat(Action change)
        {
            if (!KeepBefore()) return false;
            change();
            return true;
        }

        public static bool CheatInk(int ink) => Cheat(() => { Progress.Ink += ink; Progress.Earned += ink; Save(); });
        public static bool CheatOpenAll() => Cheat(UnlockAll);
        /// <summary>The first open place is won, as if by a fight.</summary>
        public static bool CheatFree() => Cheat(() => { if (!Progress.TowerOpen) Progress.Win(Progress.OpenPlaces()[0]); Save(); });

        /// <summary>No progress file at all, as on a first start.</summary>
        public static bool CheatNewPlayer() => Cheat(() =>
        {
            Fight?.MarkCheated();
            File.Delete(FilePath);
            Forget();
        });

        static void Forget()
        {
            data = null;
            learnedDirty = false;
            cheatLearned.Clear();
        }

        /// <summary>"My save back": the very bytes from before the first cheat. The save as it is now is kept beside it too
        /// (`.with-cheats.json`), and the copy is set aside, not deleted, once the save is read back right.</summary>
        public static bool PutBack()
        {
            if (!CanPutBack) return false;
            try
            {
                var was = File.ReadAllBytes(BeforeCheats);
                if (File.Exists(FilePath)) File.Copy(FilePath, Beside("with-cheats"), true);
                if (was.Length == 0) File.Delete(FilePath);
                else
                {
                    string part = FilePath + ".part";
                    File.WriteAllBytes(part, was);
                    if (!Same(File.ReadAllBytes(part), was)) throw new IOException("the copy differs");
                    if (File.Exists(FilePath)) File.Replace(part, FilePath, null); else File.Move(part, FilePath);
                    if (!Same(File.ReadAllBytes(FilePath), was)) throw new IOException("the save differs from its copy");
                }
                // The climb on the screen grew from the save that is gone: nothing of it goes into this one.
                Fight?.MarkCheated();
                Forget();
                copied.Remove(FilePath);
                File.Move(BeforeCheats, Beside("put-back-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mask climb: the save could not be put back; its copy is still at " + BeforeCheats + ". " + e.Message);
                return false;
            }
        }

        // A cheated climb's end: what the end panel needs, and nothing paid, counted or saved.
        static ClimbReward Uncounted(MaskClimb run, string how)
        {
            bool won = run.State == MaskClimb.Phase.Won;
            var reward = new ClimbReward { Tier = run.Tier, Depth = run.Depth, Won = won, Time = won ? run.ClimbTime : 0 };
            Progress.CountDeeds(run, reward);
            PlayLog.ClimbEnd(run, how, 0);
            return reward;
        }
    }
}
