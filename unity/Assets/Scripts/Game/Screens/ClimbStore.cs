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
    /// <summary>The first minutes' things, each taught once by a cue on the thing itself. New values only at the end.</summary>
    // Kept as numbers in the progress file: Defend (2026-12-21: gone from the climb) keeps its place, never taught.
    public enum ClimbLesson { Click, Together, Defend, Slow, BestSize, Card, Ink, FirstFloor, Chain, Big, Shield, Charge, Threes, Alone, Grows, Far, Pin }

    public static partial class ClimbStore
    {
        [Serializable]
        sealed class Kept
        {
            public ClimbProgress Progress = new ClimbProgress();
            public int Tier = 1;
            public int[] Worn = { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
            // The mask that led last, its id + 1 (0: none, as in a file from before leaders).
            public int Crown;
            // Masks the room has shown on their stands; a won mask not in it yet gets its arrival. A file from before
            // this has SeenKept false: every mask it owns counts as seen.
            public bool SeenKept;
            public System.Collections.Generic.List<int> Seen = new System.Collections.Generic.List<int>();
            // Every lit place is kept there since the pins (2026-12-23), not only the masks: in a file from before, the others
            // that are lit count as seen.
            public bool SeenPlaces;
            // The depth last picked for each climb (0 in a file from before depths: depth 1).
            public int[] Depth = { 1, 1, 1 };
            // The first minutes (2026-12-20): what he has done once, by ClimbLesson, so its cue never comes back. A file
            // from before this has learned nothing (LearnedKept false), but one with climb 1 won is past the gentle first
            // floor.
            public bool LearnedKept;
            public System.Collections.Generic.List<int> Learned = new System.Collections.Generic.List<int>();
            // The run that goes on (2026-12-22): the climb after the last boss it felled, and what it has found.
            public Going Run = new Going();
        }

        [Serializable]
        sealed class Going
        {
            public bool On;
            public int Tier = 1, Depth = 1;
            public int[] Worn;
            public int Crown;
            public ClimbKept Kept = new ClimbKept();
            // The dark place its next fight is for, its number + 1 (0: none picked, as in a file from before the pins).
            public int Place;
        }

        static bool learnedDirty;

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
            // Marks taken on another file never spill into this one.
            learnedDirty = false;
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
                // The next save writes over it: what is there is kept beside it first.
                try { File.Copy(FilePath, FilePath + ".unreadable", true); } catch (Exception) { }
            }
            data ??= new Kept();
            var p = data.Progress ??= new ClimbProgress();
            p.Owned ??= new System.Collections.Generic.List<int>();
            p.Cards ??= new System.Collections.Generic.List<int>();
            foreach (int k in new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead }) if (!p.Owns(k)) p.Owned.Add(k);
            if (p.Wins == null || p.Wins.Length != 3) p.Wins = new int[3];
            if (p.Best == null || p.Best.Length != 3) p.Best = new float[3];
            p.Open = Mathf.Clamp(p.Open, 1, 3);
            // Growth (2026-12-20): a file from before it has no ink and nothing bought.
            p.Ink = Mathf.Max(0, p.Ink);
            p.Earned = Mathf.Max(p.Earned, p.Ink);
            p.Mastery = Fit(p.Mastery, MaskClimb.Kinds, 0, ClimbGrowth.Steps);
            p.Hero = Fit(p.Hero, ClimbGrowth.Things, 0, ClimbGrowth.Steps);
            p.Deep = Fit(p.Deep, 3, 0, ClimbGrowth.MaxDepth);
            p.Leads ??= new System.Collections.Generic.List<int>();
            p.Deeds = Fit(p.Deeds, MaskClimb.Kinds, 0, 100000);
            p.LeadWins = Fit(p.LeadWins, MaskClimb.Kinds, 0, 100000);
            p.LeadDeep = Fit(p.LeadDeep, MaskClimb.Kinds, 0, ClimbGrowth.MaxDepth);
            // The town (2026-12-22): an old file has none of it lit on its own; the floors of a won climb count as cleared.
            p.Town ??= new System.Collections.Generic.List<int>();
            p.Town.RemoveAll(i => !ClimbTown.IsShop(i));
            p.Nights = Mathf.Max(0, p.Nights);
            p.Dark ??= new System.Collections.Generic.List<int>();
            p.Far = Fit(p.Far, 3, 0, MaskClimb.Last);
            for (int i = 0; i < 3; i++) if (p.Wins[i] > 0) p.Far[i] = MaskClimb.Last;
            // A climb won before depths existed was won at depth 1.
            for (int i = 0; i < 3; i++) if (p.Wins[i] > 0) p.Deep[i] = Mathf.Max(p.Deep[i], 1);
            data.Depth = Fit(data.Depth, 3, 1, ClimbGrowth.MaxDepth);
            data.Seen ??= new System.Collections.Generic.List<int>();
            data.Learned ??= new System.Collections.Generic.List<int>();
            var run = data.Run ??= new Going();
            // A run that cannot be read whole is dropped rather than guessed at.
            if (run.On && (run.Worn == null || run.Worn.Length != 3 || run.Kept == null || !Array.TrueForAll(run.Worn, p.Owns))) data.Run = run = new Going();
            if (run.On)
            {
                run.Tier = Mathf.Clamp(run.Tier, 1, 3);
                run.Depth = Mathf.Clamp(run.Depth, 1, ClimbGrowth.MaxDepth);
                run.Kept.Levels = Fit(run.Kept.Levels, MaskClimb.Kinds, 0, MaskClimb.MaxLevel);
                run.Kept.Cards = Fit(run.Kept.Cards, RowCards.Count, 0, 9);
                Array.Resize(ref run.Kept.Lines, MaskClimb.Kinds);
            }
            learnedDirty = false;
            if (!data.LearnedKept)
            {
                data.LearnedKept = true;
                if (p.Wins[0] > 0 && !data.Learned.Contains((int)ClimbLesson.FirstFloor)) data.Learned.Add((int)ClimbLesson.FirstFloor);
            }
            if (!data.SeenKept)
            {
                data.SeenKept = true;
                foreach (int k in p.Owned) if (!data.Seen.Contains(k)) data.Seen.Add(k);
            }
            SeenBefore();
        }

        static void SeenBefore()
        {
            if (data.SeenPlaces) return;
            data.SeenPlaces = true;
            for (int i = ClimbTown.Printer; i < ClimbTown.Places; i++)
            {
                data.Seen.Remove(i);
                if (data.Progress.Lit(i)) data.Seen.Add(i);
            }
        }

        /// <summary>An array of `n` values in min..max, keeping what fits of `a`.</summary>
        static int[] Fit(int[] a, int n, int min, int max)
        {
            var r = new int[n];
            for (int i = 0; i < n; i++) r[i] = Mathf.Clamp(a != null && i < a.Length ? a[i] : min, min, max);
            return r;
        }

        /// <summary>This place was freed and the city has not shown it yet.</summary>
        public static bool IsNew(int place) => Progress.Free(place) && !Data.Seen.Contains(place);

        /// <summary>A whole run was won and the room has not lit the bell for it yet (kept among the masks shown, by its place).</summary>
        public static bool BellIsNew => Progress.RunDepth > 1 && !Data.Seen.Contains(ClimbTown.Bell);

        /// <summary>The room showed it: saved only when it was new, so opening the room never makes a file.</summary>
        public static void MarkSeen(int kind)
        {
            if (!(kind == ClimbTown.Bell ? BellIsNew : IsNew(kind))) return;
            Data.Seen.Add(kind);
            Save();
        }

        // --- The first minutes: one mark per thing done, kept so its cue never comes back ---

        /// <summary>He has done this once (its cue is gone for good).</summary>
        public static bool Learned(ClimbLesson lesson) => Data.Learned.Contains((int)lesson) || Cheating && cheatLearned.Contains((int)lesson);

        /// <summary>Marked in memory only (a fight never writes the file); SaveLearned, or any other save, keeps it.</summary>
        public static void Learn(ClimbLesson lesson)
        {
            if (Learned(lesson)) return;
            if (Cheating) { cheatLearned.Add((int)lesson); return; }
            Data.Learned.Add((int)lesson);
            learnedDirty = true;
        }

        /// <summary>Writes the marks taken since the last save (a floor's end, the result, giving up, leaving the fight).</summary>
        public static void SaveLearned()
        {
            if (learnedDirty && !Cheating) Save();
        }

        /// <summary>The test link: every lesson mark cleared and saved, so the first minutes play again.</summary>
        public static void ForgetLessons()
        {
            Data.Learned.Clear();
            Save();
        }

        /// <summary>
        /// The climb as he will play it: climb 1 at depth 1 is his first climb (gentle floors 1 and 2, MaskClimb.Lesson)
        /// until he has once cleared that gentle first floor. Every other climb is left as it is.
        /// </summary>
        public static ClimbSetup Lessoned(ClimbSetup setup)
        {
            // Every climb he plays is a run (2026-12-22): it carries on into the next one.
            if (setup != null) setup.Run = true;
            if (setup != null) setup.Lessons = setup.Tier == 1 && setup.Depth <= 1 && !Learned(ClimbLesson.FirstFloor);
            return setup;
        }

        /// <summary>The climb and masks last started, if they are still allowed; else climb 1 with the three starters.</summary>
        public static ClimbSetup LastSetup
        {
            get
            {
                int t = Mathf.Clamp(Data.Tier, 1, 3);
                var setup = Progress.Setup(t, Data.Worn, Mathf.Min(DepthOf(t), Progress.MaxDepth(t)), Data.Crown - 1);
                return Progress.Allowed(setup) ? setup : Progress.Setup(1, new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead });
            }
        }

        // --- The run that goes on: kept at every boss, so leaving the game (or going to the masks) never loses it ---

        /// <summary>A run that felled a boss and has not been lost since: "Climb on" on the title and in the room.</summary>
        public static bool RunGoesOn => Data.Run != null && Data.Run.On;
        /// <summary>The climb it goes on with (1 to 3).</summary>
        public static int RunTier => RunGoesOn ? Data.Run.Tier : 0;

        /// <summary>The next climb of the run that goes on, from its start; null when there is none.</summary>
        public static ClimbSetup RunSetup
        {
            get
            {
                if (!RunGoesOn) return null;
                var run = Data.Run;
                var setup = Progress.Setup(run.Tier, run.Worn, run.Depth, run.Crown - 1);
                setup.Run = true;
                setup.Kept = run.Kept;
                return Progress.FightFor(run.Place - 1, run.Worn, setup);
            }
        }

        /// <summary>The fight for a dark place: the next of the run that goes on, or a new run's first with the masks worn.</summary>
        public static ClimbSetup FightFor(int place)
        {
            if (!RunGoesOn) return NewRun(Worn, place);
            Data.Run.Place = place + 1;
            Save();
            return RunSetup;
        }

        /// <summary>The three worn in the city: the run's while one goes on.</summary>
        public static int[] Worn
        {
            get
            {
                var w = RunGoesOn ? Data.Run.Worn : Data.Worn;
                bool fits = w != null && w.Length == 3 && Array.TrueForAll(w, Progress.Owns) && w[0] != w[1] && w[0] != w[2] && w[1] != w[2];
                return fits ? (int[])w.Clone() : new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
            }
        }

        /// <summary>Puts a mask on in the city, any time: in place `slot`, or the two trade places. A run that goes on goes on
        /// with it (ClimbKept.Trade).</summary>
        public static bool Wear(int slot, int kind)
        {
            var worn = Worn;
            if (slot < 0 || slot > 2 || !Progress.Owns(kind) || worn[slot] == kind) return false;
            if (RunGoesOn) { Data.Run.Kept.Trade(Data.Run.Worn, slot, kind); Data.Worn = (int[])Data.Run.Worn.Clone(); }
            else { new ClimbKept().Trade(worn, slot, kind); Data.Worn = worn; }
            Save();
            return true;
        }

        /// <summary>Pays for a house's next dot.</summary>
        public static bool AddDot(int place) => Saved(Progress.AddDot(place));

        /// <summary>Keeps a run at the start of its next climb (after a boss, and again once its spoils are taken).</summary>
        public static void KeepRun(ClimbSetup next)
        {
            if (next?.Kept == null || next.Cheat) return;
            Data.Run = new Going { On = true, Tier = next.Tier, Depth = next.Depth, Worn = (int[])next.Worn.Clone(), Crown = next.Lead + 1, Kept = next.Kept };
            Save();
        }

        // Lost or given up past its first boss: that run is over. A run lost before it was ever kept leaves an older one be.
        static void EndRun(MaskClimb run)
        {
            if (!RunGoesOn || run?.Setup?.Kept == null) return;
            Data.Run = new Going();
            Save();
        }

        public static void Remember(ClimbSetup setup)
        {
            Data.Tier = setup.Tier;
            Data.Worn = (int[])setup.Worn.Clone();
            Data.Crown = setup.Lead + 1;
            Data.Depth[Mathf.Clamp(setup.Tier, 1, 3) - 1] = Mathf.Max(1, setup.Depth);
            Save();
        }

        /// <summary>The depth last picked for climb `tier` (1 if none).</summary>
        public static int DepthOf(int tier) => Data.Depth[Mathf.Clamp(tier, 1, 3) - 1];

        /// <summary>A way just earned: that mask leads from here on (the ended climb's setup, the room, and the kept run when
        /// it is this one going on; after a loss the kept run is another, older one and stays as it was).</summary>
        public static void Crown(ClimbSetup ended, int kind, bool goesOn)
        {
            if (ended == null || !Progress.CanLead(kind)) return;
            ended.Lead = kind;
            Data.Crown = kind + 1;
            if (goesOn && RunGoesOn && Array.IndexOf(Data.Run.Worn, kind) >= 0) Data.Run.Crown = kind + 1;
            Save();
        }

        /// <summary>The same climb and masks again, from what is kept now (a mask bought or a step taken since counts).</summary>
        /// The run that still goes on (its climb was lost by a cheat, so it did not end) goes on from its climb's start: begun
        /// anew it would be written over by the next boss, and nobody had asked.
        public static ClimbSetup Again(ClimbSetup last) =>
            last == null ? null : RunGoesOn ? RunSetup : NewRun(last.Worn, last.Place);

        /// <summary>A new run with these masks, its first fight for this place (Thorn's house for a new player).</summary>
        public static ClimbSetup NewRun(int[] worn, int place) => Lessoned(Progress.FightFor(place, worn));

        /// <summary>No climb of this file has ended yet: its first "Play" is the fight itself, the city comes after it.</summary>
        public static bool NeverClimbed => !RunGoesOn && Progress.Earned == 0 && Progress.Farthest() == 0;

        /// <summary>The run that goes on is given up in the town: gone for good.</summary>
        public static void DropRun()
        {
            if (!RunGoesOn) return;
            Data.Run = new Going();
            Save();
        }

        // Spending ink, saved at once. False (and nothing saved) without the ink.
        public static bool BuyMask(int kind) => Saved(Progress.BuyMask(kind));
        public static bool Master(int kind) => Saved(Progress.Master(kind));
        public static bool HeroStep(int thing) => Saved(Progress.HeroStep(thing));
        public static bool LightPlace(int place) => Saved(Progress.LightPlace(place));
        /// <summary>The one thing the town sells now, bought.</summary>
        public static bool TakeLight(ClimbBuy buy) => Saved(Progress.TakeLight(buy));

        /// <summary>The printer's card and the bell's curse for the next run (-1: none), kept like the masks worn.</summary>
        public static bool PickPrint(int card) { bool done = Progress.PickPrint(card); if (done) Save(); return done; }
        public static bool PickToll(int curse) { bool done = Progress.PickToll(curse); if (done) Save(); return done; }

        static bool Saved(bool done)
        {
            // The first thing bought with ink: the room's cue is done.
            if (done) Learn(ClimbLesson.Ink);
            if (done) Save();
            return done;
        }

        /// <summary>Call once when a climb ends: pays a won climb and saves.</summary>
        public static ClimbReward Finish(MaskClimb run)
        {
            if (run.Cheated) return Uncounted(run, run.State == MaskClimb.Phase.Won ? "won" : "lost");
            var reward = Progress.Finish(run);
            // The tower fell: the run is done, and every place the night took back is shown again when it is freed.
            bool night = reward.Place == ClimbTown.Tower;
            if (night) Data.Seen.RemoveAll(Progress.Dark.Contains);
            Save();
            if (reward.Won && !night) KeepRun(run.After()); else EndRun(run);
            PlayLog.ClimbEnd(run, reward.Won ? "won" : "lost", reward.Ink);
            return reward;
        }

        /// <summary>What the climb did toward its masks' ways so far, kept at once (nothing written when nothing is new).</summary>
        public static void KeepDeeds(MaskClimb run)
        {
            if (run?.Setup == null || run.Cheated) return;
            bool fresh = false;
            foreach (int k in run.Worn) fresh |= !Progress.CanLead(k) && Progress.DeedsNow(run, k) != Progress.Deeds[k];
            Progress.KeepDeeds(run);
            if (fresh) Save();
        }

        /// <summary>
        /// What giving up now pays: the same as a loss at this point (the waves and twisted floors cleared so far; nothing
        /// for the old climb with no setup).
        /// </summary>
        public static int LossInk(MaskClimb run) => run?.Setup == null || run.Cheated ? 0
            : run.Pays(false, false);

        /// <summary>
        /// The pause screen's Give up: the climb ends as lost and pays what a loss pays, saved at once. A climb that has
        /// already ended (the moment before its result) is paid as it ended. Call once; the screen is left after it.
        /// </summary>
        public static ClimbReward GiveUp(MaskClimb run)
        {
            if (run == null) return new ClimbReward();
            if (run.State == MaskClimb.Phase.Won || run.State == MaskClimb.Phase.Lost) return Finish(run);
            if (run.Cheated) return Uncounted(run, "gave_up");
            var reward = new ClimbReward { Tier = run.Tier, Depth = run.Setup?.Depth ?? 1 };
            reward.Ink = LossInk(run);
            Progress.CountDeeds(run, reward);
            Progress.KeepMarks(run);
            PlayLog.ClimbEnd(run, "gave_up", reward.Ink);
            EndRun(run);
            if (reward.Ink <= 0) { Save(); return reward; }
            Progress.Ink += reward.Ink;
            Progress.Earned += reward.Ink;
            Save();
            return reward;
        }

        /// <summary>The ending was pressed through: never owed again, saved at once.</summary>
        public static void SawEnding()
        {
            Progress.SawEnding();
            Save();
        }

        public static void UnlockAll()
        {
            Progress.UnlockAll();
            Save();
        }

        /// <summary>The test link (editor or -dev only): climb `tier` can be started at depths up to `upTo`, by counting
        /// the depths below it as won (so their first-win ink is not paid again on this file). Saved.</summary>
        public static void OpenDepths(int tier, int upTo)
        {
            int t = Mathf.Clamp(tier, 1, 3) - 1;
            Progress.Deep[t] = Mathf.Max(Progress.Deep[t], Mathf.Clamp(upTo - 1, 0, ClimbGrowth.MaxDepth));
            Save();
        }

        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
                learnedDirty = false;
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
