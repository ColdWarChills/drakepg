using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Judging differently drawn looks in a real fight: the pictures in a folder (`&lt;art key&gt;.png`, e.g.
    /// char_hero_scale_mail_sword_ready.png, wpn_iron_sword.png, mon_hedge_troll.png) are loaded from disk at run time and
    /// drawn in place of the game's own art for that key (same design size and pivot), then a new warrior in scale mail
    /// with an iron sword plays a scripted fight (PaperCheck.Sequence's, copied) in thornwood_path, recorded as
    /// outDir/f0000.jpg...; each step's first frame is logged. Nothing is imported or saved:
    /// afterwards the art, the save, the cheats and play mode are as they were.
    /// <c>LookTest.Run(lookDir, outDir)</c>; <c>LookTest.RunAll(looksRoot, outRoot, "base a b")</c> (a name with no folder,
    /// or "base": the game's own art). Works from edit mode (enters play mode and leaves it after) or in play mode (ends
    /// on the title). Wait for "drakepg look test: all done" in the log, or for Busy to be false.
    /// `seed` (default 1; 0: random as in the game) makes every look the same fight (hits, misses, the monster's moves,
    /// the paper's creases and crumple), so the frames line up; the step lines in the log give each step's first frame.
    /// `hidePrefix`: the art keys starting with it that the look folder has no file for don't exist during the run (the
    /// outfit's other drawn poses), so the old look can't flash in; "" hides nothing (the game as it is).
    /// </summary>
    [InitializeOnLoad]
    public static class LookTest
    {
        public const string DefaultSteps = "attack attack frost_lance attack spark_chain fire_bolt attack kill";
        const string SaveKey = "drakepg.save";
        /// <summary>The hero's name in the test, so a save left behind by a broken run is recognised and never backed up.</summary>
        const string HeroName = "LookTest";
        // SessionState survives the domain reload of entering play mode (and lasts until the editor closes).
        const string QueueKey = "drakepg.looktest.queue";
        const string RestoreKey = "drakepg.looktest.restore";
        const string EnteredKey = "drakepg.looktest.entered";
        const BindingFlags Statics = BindingFlags.NonPublic | BindingFlags.Static;

        static bool running;

        /// <summary>A run is queued, playing, or its save is not back yet.</summary>
        public static bool Busy => running || SessionState.GetString(QueueKey, "") != "" || SessionState.GetString(RestoreKey, "") != "";

        [Serializable]
        class Job
        {
            public string name, lookDir, outDir, steps, monster, hidePrefix;
            public int fps, width, seed;
            public bool close;
        }

        [Serializable]
        class Queue
        {
            public List<Job> jobs = new List<Job>();
            public string backupDir;
        }

        static LookTest()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        /// <summary>One look: the pictures in `lookDir` (empty or missing: the game's own art), frames into `outDir`.</summary>
        public static string Run(string lookDir, string outDir, string steps = DefaultSteps, int fps = 30, int width = 1920, bool close = false,
            string monster = "hedge_troll", string hidePrefix = "char_hero_scale_mail_", int seed = 1)
        {
            var q = new Queue { backupDir = Parent(outDir) };
            q.jobs.Add(new Job
            {
                name = string.IsNullOrEmpty(lookDir) ? "base" : Path.GetFileName(lookDir.TrimEnd('/', '\\')), lookDir = lookDir ?? "", outDir = outDir,
                steps = steps, fps = fps, width = width, close = close, monster = monster, hidePrefix = hidePrefix ?? "", seed = seed,
            });
            return Start(q);
        }

        /// <summary>Several looks in one go: each space-separated name is a folder under `looksRoot` (none, or "base": no swap), frames into outRoot/&lt;name&gt;/.</summary>
        public static string RunAll(string looksRoot, string outRoot, string looks, string steps = DefaultSteps, int fps = 30, int width = 1920,
            bool close = false, string monster = "hedge_troll", string hidePrefix = "char_hero_scale_mail_", int seed = 1)
        {
            var q = new Queue { backupDir = outRoot };
            foreach (var name in looks.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var dir = Path.Combine(looksRoot, name);
                q.jobs.Add(new Job
                {
                    name = name, lookDir = name != "base" && Directory.Exists(dir) ? dir : "", outDir = Path.Combine(outRoot, name),
                    steps = steps, fps = fps, width = width, close = close, monster = monster, hidePrefix = hidePrefix ?? "", seed = seed,
                });
            }
            return Start(q);
        }

        static string Parent(string dir)
        {
            var p = Path.GetDirectoryName(dir.TrimEnd('/', '\\'));
            return string.IsNullOrEmpty(p) ? dir : p;
        }

        static string Start(Queue q)
        {
            if (Busy) return "busy: a look test is still running";
            if (q.jobs.Count == 0) return "no looks given";
            SessionState.SetString(QueueKey, JsonUtility.ToJson(q));
            if (EditorApplication.isPlaying)
            {
                SessionState.SetBool(EnteredKey, false);
                WhenReady();
                return $"started {q.jobs.Count} look(s) in play mode";
            }
            SessionState.SetBool(EnteredKey, true);
            EditorApplication.EnterPlaymode();
            return $"entering play mode for {q.jobs.Count} look(s)";
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(QueueKey, "") != "" && !running) WhenReady();
            // Only after a look test: the designer's own play sessions are left alone.
            if (state == PlayModeStateChange.ExitingPlayMode && (running || SessionState.GetString(QueueKey, "") != "")) ResetArt();
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                if (SessionState.GetString(QueueKey, "") != "")
                {
                    Debug.LogWarning("drakepg look test: play mode stopped before the run finished");
                    SessionState.EraseString(QueueKey);
                }
                running = false;
                RestoreSave("edit mode");
                if (SessionState.GetBool(EnteredKey, false))
                {
                    SessionState.EraseBool(EnteredKey);
                    Debug.Log("drakepg look test: all done");
                }
            }
        }

        /// <summary>Start the queue once the game has booted (GameRoot and the data are there).</summary>
        static void WhenReady()
        {
            var since = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= tick; return; }
                if (GameRoot.I == null || !Db.Loaded || GameRoot.I.Screen == null)
                {
                    if (EditorApplication.timeSinceStartup - since > 60)
                    {
                        EditorApplication.update -= tick;
                        Debug.LogError("drakepg look test: the game did not boot in 60 s");
                        SessionState.EraseString(QueueKey);
                    }
                    return;
                }
                EditorApplication.update -= tick;
                running = true;
                GameRoot.I.StartCoroutine(Loop());
            };
            EditorApplication.update += tick;
        }

        // --- The run ---

        static readonly List<Texture2D> made = new List<Texture2D>();
        static readonly List<Sprite> madeSprites = new List<Sprite>();
        static string failure;

        static IEnumerator Loop()
        {
            var q = JsonUtility.FromJson<Queue>(SessionState.GetString(QueueKey, "{}"));
            var entered = SessionState.GetBool(EnteredKey, false);
            failure = null;
            string backupNote = null;
            try { backupNote = BackupSave(q.backupDir); }
            catch (Exception e) { failure = "save backup: " + e.Message; }
            if (failure != null || backupNote == null)
            {
                Debug.LogError("drakepg look test: NOT STARTED, " + (failure ?? "no backup") + "; the save is untouched");
                SessionState.EraseString(QueueKey);
                running = false;
                if (entered) EditorApplication.ExitPlaymode();
                yield break;
            }
            Debug.Log($"drakepg look test: {backupNote}; game view {Screen.width}x{Screen.height}{(Screen.width * 9 != Screen.height * 16 ? " (NOT 16:9, frames are stretched)" : "")}");
            foreach (var job in q.jobs)
            {
                failure = null;
                var keepSpeed = Saves.BattleSpeed;
                var body = Guard(Job_(job));
                while (true)
                {
                    bool more;
                    try { more = body.MoveNext(); }
                    catch (Exception e) { failure = e.GetType().Name + ": " + e.Message; Debug.LogException(e); more = false; }
                    if (!more) break;
                    yield return body.Current;
                }
                // Always: the recorder stopped, the fight left, the art put back.
                if (failure != null) AbortSequence();
                var waitFrom = Time.realtimeSinceStartup;
                while (Time.captureFramerate != 0 && Time.realtimeSinceStartup - waitFrom < 10) yield return null;
                Time.captureFramerate = 0;
                Saves.BattleSpeed = keepSpeed;
                Cheats.God = false;
                if (GameRoot.I.Screen is BattleScreen || GameRoot.I.Screen is ResultScreen)
                {
                    Drive.Room("brindlemoor");
                    yield return new WaitForSeconds(0.8f);
                }
                ResetArt();
                var frames = Directory.Exists(job.outDir) ? Directory.GetFiles(job.outDir, "f*.jpg").Length : 0;
                if (failure != null) Debug.LogError($"drakepg look test: FAILED {job.name}: {failure}");
                Debug.Log($"drakepg look test: done {(job.lookDir == "" ? "(game art)" : job.lookDir)} frames {frames}");
            }
            // The save back with no hero in play that could save over it: the title, the save, the title again (it reads the save).
            GameRoot.I.Go(new TitleScreen(), 0);
            yield return new WaitForSeconds(0.5f);
            RestoreSave("play mode");
            GameRoot.I.Go(new TitleScreen(), 0);
            yield return new WaitForSeconds(0.3f);
            ForgetMade();
            Cheats.God = false;
            SessionState.EraseString(QueueKey);
            running = false;
            if (entered) EditorApplication.ExitPlaymode();
            else Debug.Log("drakepg look test: all done");
        }

        /// <summary>Runs `inner`, turning an exception into `failure` (coroutines can't try/catch across a yield).</summary>
        static IEnumerator Guard(IEnumerator inner)
        {
            while (true)
            {
                object current;
                try
                {
                    if (!inner.MoveNext()) yield break;
                    current = inner.Current;
                }
                catch (Exception e)
                {
                    failure = e.GetType().Name + ": " + e.Message;
                    Debug.LogException(e);
                    yield break;
                }
                yield return current;
            }
        }

        static IEnumerator Job_(Job job)
        {
            Directory.CreateDirectory(job.outDir);
            foreach (var f in Directory.GetFiles(job.outDir, "f*.jpg")) File.Delete(f);
            var waitFrom = Time.realtimeSinceStartup;
            yield return new WaitUntil(() => (!(GameRoot.I.Screen is BattleScreen) && Time.captureFramerate == 0) || Time.realtimeSinceStartup - waitFrom > 20);
            if (Time.captureFramerate != 0) { failure = "something else is recording"; yield break; }
            ResetArt();
            var swapNote = Swap(job.lookDir);
            var hidden = Hide(job.hidePrefix, job.lookDir);
            Drive.NewGame("warrior", 1, HeroName);
            yield return new WaitForSeconds(0.8f);
            var w1 = Drive.Wield("scale_mail");
            var w2 = Drive.Wield("iron_sword");
            var p = Session.Player;
            if (p.Weapon?.Id != "iron_sword" || p.BodyArmor?.Id != "scale_mail")
            {
                failure = $"gear: {w1}, {w2}";
                yield break;
            }
            Debug.Log($"drakepg look test: start {job.name}: {swapNote}; hidden {hidden} keys starting {(job.hidePrefix == "" ? "(none)" : job.hidePrefix)}; "
                + $"{job.monster}, steps \"{job.steps}\", {job.fps} fps, {job.width} wide{(job.close ? ", close on the monster" : "")}, seed {(job.seed == 0 ? "random" : job.seed.ToString())}");
            var began = Time.realtimeSinceStartup;
            var fight = Fight(job);
            while (true)
            {
                bool more;
                try { more = fight.MoveNext(); }
                catch (Exception e) { failure = "fight: " + e.GetType().Name + ": " + e.Message; Debug.LogException(e); yield break; }
                if (!more) break;
                if (Time.realtimeSinceStartup - began > 600) { failure = "fight: over 10 minutes"; yield break; }
                yield return fight.Current;
            }
        }

        // --- The fight (PaperCheck.Sequence's, copied: its call to the battle's Act lost a parameter when Act grew one) ---

        static bool recording, holding;
        static int recFrame;
        static UnityEngine.UIElements.UIDocument[] hiddenDocs;

        /// <summary>
        /// The hero (given the skills for it) uses each step in turn, waiting for the menu after each: a skill id, "attack",
        /// or "kill" (the monster's HP to 1, then an attack; "kill:&lt;skill&gt;" with that skill). The monster has 20x HP so
        /// only "kill" kills it. Recorded the whole way, until 5 s after the killing blow; then to town.
        /// </summary>
        static IEnumerator Fight(Job job)
        {
            Cheats.God = true;
            Saves.BattleSpeed = 1;
            yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) && Time.captureFramerate == 0);
            // The same fight for every look: the crumple, the effects' dice, and (below) the battle's and the paper's dice.
            if (job.seed != 0)
            {
                Paper.NextSeed = job.seed;
                UnityEngine.Random.InitState(job.seed);
            }
            GameRoot.I.Go(new BattleScreen(new BattleSetup
            {
                MonsterId = job.monster, ZoneId = ZoneOf(job.monster), RoomId = "thornwood_path", X = 640, Y = 600,
                EntryHp = Session.Player.Hp, EntryMp = Session.Player.Mp,
            }), 0);
            yield return new WaitForSeconds(0.5f);
            var battle = Drive.Field("battle") as Battle;
            var shown = Drive.Field("hpShown") as Dictionary<string, double>;
            if (battle == null) { failure = "no battle"; yield break; }
            if (job.seed != 0)
            {
                typeof(Battle).GetField("rng", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(battle, new SystemRng(job.seed));
                // The monster's first move was rolled with the game's dice: again with these.
                battle.Intent = (MonsterAttack)typeof(Battle).GetMethod("PickIntent", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(battle, new object[] { false });
                Drive.Call("RefreshIntent");
                if (Drive.Field("paper") is Paper seeded) typeof(Paper).GetField("rng", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(seeded, new System.Random(job.seed));
            }
            var p = battle.Player;
            foreach (var id in new[] { "tidal_wave", "frost_lance", "spark_chain", "fire_bolt" })
            {
                if (!p.Data.Learned.Contains(id)) p.Data.Learned.Add(id);
                if (!p.Data.Loadout.Contains(id)) p.Data.Loadout.Add(id);
            }
            battle.Enemy.MaxHp *= 20;
            battle.Enemy.Hp = battle.Enemy.MaxHp;
            if (shown != null) shown["enemy"] = battle.Enemy.Hp;
            yield return new WaitForSeconds(2.5f);
            hiddenDocs = null;
            if (job.close && Drive.Field("paper") is Paper paper)
            {
                var c = Design.FromWorld(paper.GetComponent<Figure>().Body.bounds.center);
                holding = true;
                GameRoot.I.StartCoroutine(HoldView(c.x, c.y - 20, 2));
                hiddenDocs = UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None);
                foreach (var d in hiddenDocs) if (d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
                // The held view and the hidden HUD take a frame to show: the first recorded frame is already close.
                yield return null;
                yield return null;
            }
            recording = true;
            GameRoot.I.StartCoroutine(RecordWhile(job.outDir, job.fps, job.width));
            yield return new WaitForSeconds(0.6f);
            var cooldowns = typeof(Battle).GetField("cooldowns", BindingFlags.NonPublic | BindingFlags.Instance);
            var cooldownOrder = typeof(Battle).GetField("cooldownOrder", BindingFlags.NonPublic | BindingFlags.Instance);
            var killed = false;
            foreach (var step in job.steps.Split(' '))
            {
                if (string.IsNullOrEmpty(step) || !(GameRoot.I.Screen is BattleScreen)) continue;
                p.Data.Mp = 999;
                (cooldowns?.GetValue(battle) as Dictionary<string, int>)?.Clear();
                (cooldownOrder?.GetValue(battle) as List<string>)?.Clear();
                var kill = step == "kill" || step.StartsWith("kill:");
                var move = kill ? (step.Length > 5 ? step.Substring(5) : "attack") : step;
                if (kill) SetHp(battle, shown, 1);
                List<BattleEvent> events = null;
                Func<List<BattleEvent>> act = () => events = move == "attack" ? battle.Attack() : battle.UseSkill(move);
                var use = move == "attack" ? "attack" : "skill:" + move;
                Drive.Call("Act", act, use);
                Debug.Log($"drakepg look test: {job.name} {step} at frame {recFrame}");
                if (kill)
                {
                    for (int again = 0; again < 3; again++)
                    {
                        yield return new WaitForSeconds(0.3f);
                        yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady() || battle.IsOver);
                        if (battle.Enemy.Hp <= 0 || battle.IsOver || !(GameRoot.I.Screen is BattleScreen)) break;
                        Debug.LogWarning($"drakepg look test: {job.name} the killing blow missed, again at frame {recFrame}");
                        yield return new WaitForSeconds(0.5f);
                        SetHp(battle, shown, 1);
                        Drive.Call("Act", act, use);
                    }
                    killed = battle.Enemy.Hp <= 0;
                    yield return new WaitForSeconds(5f);
                    break;
                }
                yield return new WaitForSeconds(0.3f);
                yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady());
                yield return new WaitForSeconds(0.7f);
                // It missed (no hit of the hero's landed): the same move again, up to three more times.
                for (int again = 0; again < 3 && GameRoot.I.Screen is BattleScreen
                    && (events == null || !events.Exists(e => e.Kind == "hit" && e.Source == "player")); again++)
                {
                    Debug.LogWarning($"drakepg look test: {job.name} {step} missed, again at frame {recFrame}");
                    p.Data.Mp = 999;
                    (cooldowns?.GetValue(battle) as Dictionary<string, int>)?.Clear();
                    (cooldownOrder?.GetValue(battle) as List<string>)?.Clear();
                    Drive.Call("Act", act, use);
                    yield return new WaitForSeconds(0.3f);
                    yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady());
                    yield return new WaitForSeconds(0.7f);
                }
            }
            recording = false;
            holding = false;
            yield return new WaitUntil(() => Time.captureFramerate == 0);
            Debug.Log($"drakepg look test: {job.name} recorded {recFrame} frames, the monster {(killed ? "killed" : "NOT killed")}");
            if (!killed && job.steps.Contains("kill")) failure = "the monster was not killed";
            ShowDocs();
            GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, 0);
            yield return new WaitForSeconds(1f);
            if (GameRoot.I.Screen is BattleScreen) yield return new WaitForSeconds(3f);
            Drive.Room("brindlemoor");
            yield return new WaitForSeconds(0.8f);
        }

        static string ZoneOf(string monsterId)
        {
            foreach (var z in Db.Data.Zones)
                foreach (var e in z.Encounters)
                    if (e.MonsterId == monsterId) return z.Id;
            return "thornwood";
        }

        static void SetHp(Battle battle, Dictionary<string, double> shown, double hp)
        {
            if (battle.Enemy.Hp <= hp) return;
            battle.Enemy.Hp = hp;
            if (shown != null) shown["enemy"] = hp;
        }

        static bool MenuReady() => !(Drive.Field("busy") is bool b) || !b;

        static IEnumerator HoldView(float x, float y, float zoom)
        {
            while (holding)
            {
                GameRoot.I.View(x, y, zoom, 0);
                yield return null;
            }
        }

        /// <summary>Frames at `fps` a game second (Time.captureFramerate), dir/f0000.jpg..., until `recording` goes off.</summary>
        static IEnumerator RecordWhile(string dir, int fps, int width)
        {
            Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            recFrame = 0;
            var rt = new RenderTexture(width, width * 9 / 16, 0);
            var small = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var i = 0;
            while (recording && i < 9000)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                small.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                small.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"f{i:0000}.jpg"), small.EncodeToJPG(92));
                UnityEngine.Object.Destroy(tex);
                i++;
                recFrame = i;
            }
            Time.captureFramerate = 0;
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(small);
        }

        static void ShowDocs()
        {
            if (hiddenDocs != null)
                foreach (var d in hiddenDocs) if (d != null && d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
            hiddenDocs = null;
        }

        /// <summary>The fight broke off: the recorder and the held camera stopped, the HUD shown again.</summary>
        static void AbortSequence()
        {
            recording = false;
            holding = false;
            ShowDocs();
            if (GameRoot.I != null) GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, 0);
        }

        // --- The art ---

        static Dictionary<string, Sprite> Cache => (Dictionary<string, Sprite>)typeof(Art).GetField("cache", Statics).GetValue(null);

        static HashSet<string> Keys
        {
            get
            {
                Art.Has("");
                return (HashSet<string>)typeof(Art).GetField("keys", Statics).GetValue(null);
            }
        }

        /// <summary>The game's own art again: the cache emptied and the key list read afresh from Resources.</summary>
        static void ResetArt()
        {
            Cache.Clear();
            typeof(Art).GetField("keys", Statics).SetValue(null, null);
        }

        /// <summary>Each &lt;key&gt;.png in `dir` drawn for that key, at the game's sprite's design size and pivot.</summary>
        static string Swap(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return "no swap (the game's art)";
            var done = new List<string>();
            foreach (var path in Directory.GetFiles(dir, "*.png"))
            {
                var key = Path.GetFileNameWithoutExtension(path);
                var original = Art.Get(key);
                if (original == null)
                {
                    Debug.LogWarning($"drakepg look test: {key}.png has no game art of that key, skipped");
                    continue;
                }
                var tex = LoadTexture(path, original.texture, key);
                var o = original.rect;
                var aspectOld = o.width / o.height;
                var aspectNew = tex.width / (float)tex.height;
                // Sized by its height: a weapon picture may be wider (a border around it) and still draws at the same length.
                // Bodies and monsters must keep the game's shape: their fists are placed from the picture's width.
                if (Mathf.Abs(aspectOld - aspectNew) > 0.01f)
                    Debug.LogWarning($"drakepg look test: {key}.png is {tex.width}x{tex.height}, the game's is {o.width}x{o.height} texels ({aspectNew:0.000} vs {aspectOld:0.000} wide/tall): "
                        + "drawn at the game's height, so its width differs (fine for a weapon with its grip centred, not for a body)");
                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(original.pivot.x / o.width, original.pivot.y / o.height),
                    original.pixelsPerUnit * tex.height / o.height, 0, SpriteMeshType.FullRect);
                sprite.name = original.name;
                madeSprites.Add(sprite);
                var a = Art.Size(original);
                var b = Art.Size(sprite);
                if (Mathf.Abs(a.y - b.y) > 0.5f) Debug.LogError($"drakepg look test: {key} height MISMATCH, game {a} vs look {b} design px");
                Cache[key] = sprite;
                done.Add($"{key} {tex.width}x{tex.height} ({b.x:0.#}x{b.y:0.#} design px, mips {tex.mipmapCount})");
            }
            return done.Count == 0 ? "no swap (no matching pictures)" : "swapped " + string.Join(", ", done);
        }

        /// <summary>
        /// The keys starting `prefix` that `dir` has no picture for, taken out of the art list for the run; never the
        /// ready stance the hero rests in with the test's sword (the game's own when the look doesn't replace it).
        /// </summary>
        static int Hide(string prefix, string dir)
        {
            if (string.IsNullOrEmpty(prefix)) return 0;
            var keys = Keys;
            var ready = prefix + Db.ReadyPose(Db.Item("iron_sword"));
            var hide = new List<string>();
            foreach (var k in keys)
                if (k.StartsWith(prefix) && k != ready && (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir, k + ".png")))) hide.Add(k);
            foreach (var k in hide) keys.Remove(k);
            return hide.Count;
        }

        /// <summary>A png as a readable texture like the game's (filter, wrap, mips), the colour under clear pixels bled out from the edges.</summary>
        static Texture2D LoadTexture(string path, Texture like, string key)
        {
            var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!raw.LoadImage(File.ReadAllBytes(path), false)) throw new Exception("can't read " + path);
            var px = raw.GetPixels32();
            int w = raw.width, h = raw.height;
            UnityEngine.Object.Destroy(raw);
            Bleed(px, w, h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, like.mipmapCount > 1)
            {
                name = key, filterMode = like.filterMode, wrapMode = like.wrapMode, anisoLevel = like.anisoLevel,
            };
            tex.SetPixels32(px);
            tex.Apply(true, false);
            made.Add(tex);
            return tex;
        }

        /// <summary>Clear pixels take the colour of their opaque neighbours (a few px out), as the importer's alpha-is-transparency does, so filtering shows no dark fringe.</summary>
        static void Bleed(Color32[] px, int w, int h)
        {
            var known = new bool[px.Length];
            for (int i = 0; i < px.Length; i++) known[i] = px[i].a > 0;
            var next = new List<int>();
            for (int pass = 0; pass < 8; pass++)
            {
                next.Clear();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    if (known[i]) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        var j = yy * w + xx;
                        if (!known[j]) continue;
                        r += px[j].r; g += px[j].g; b += px[j].b; n++;
                    }
                    if (n == 0) continue;
                    px[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    next.Add(i);
                }
                if (next.Count == 0) break;
                foreach (var i in next) known[i] = true;
            }
        }

        /// <summary>The stand-in textures gone, and the game's caches built from them (fists, bend grids) dropped.</summary>
        static void ForgetMade()
        {
            var mine = new HashSet<Texture>(made);
            if (typeof(Figure).GetField("fists", Statics)?.GetValue(null) is IDictionary fists)
            {
                var drop = new List<object>();
                foreach (DictionaryEntry e in fists)
                    if (e.Value is Sprite s && (s == null || mine.Contains(s.texture))) drop.Add(e.Key);
                foreach (var k in drop) fists.Remove(k);
            }
            if (typeof(Bend).GetField("grids", Statics)?.GetValue(null) is Dictionary<Sprite, Sprite> grids)
            {
                var drop = new List<Sprite>();
                foreach (var kv in grids)
                    if (kv.Key == null || madeSprites.Contains(kv.Key) || (kv.Value != null && mine.Contains(kv.Value.texture))) drop.Add(kv.Key);
                foreach (var k in drop) grids.Remove(k);
            }
            foreach (var s in madeSprites) if (s != null) UnityEngine.Object.Destroy(s);
            foreach (var t in made) if (t != null) UnityEngine.Object.Destroy(t);
            madeSprites.Clear();
            made.Clear();
        }

        // --- The save ---

        /// <summary>The save as it is now, to backupDir/look_test_save_backup.txt (or a note that there is none). Null: refused.</summary>
        static string BackupSave(string backupDir)
        {
            Directory.CreateDirectory(backupDir);
            var path = Path.Combine(backupDir, "look_test_save_backup.txt");
            var pending = SessionState.GetString(RestoreKey, "");
            if (pending != "") throw new Exception("a backup from an earlier run is still waiting to be put back: " + pending);
            var now = Saves.Export();
            if (now != null && now.Contains($"\"name\":\"{HeroName}\""))
                throw new Exception($"the save now is a {HeroName} hero left by a broken run, not the designer's; put the real one back first");
            if (now == null)
            {
                SessionState.SetString(RestoreKey, "none");
                return "no save to back up (it is deleted again after)";
            }
            File.WriteAllText(path, now);
            if (File.ReadAllText(path) != now) throw new Exception("the backup file does not read back the same");
            SessionState.SetString(RestoreKey, path);
            return $"save backed up to {path} ({now.Length} chars)";
        }

        /// <summary>The backed-up save written back exactly (or deleted if there was none); a second call checks it.</summary>
        static void RestoreSave(string when)
        {
            var pending = SessionState.GetString(RestoreKey, "");
            if (pending == "") return;
            if (pending == "none")
            {
                PlayerPrefs.DeleteKey(SaveKey);
                PlayerPrefs.Save();
                Debug.Log($"drakepg look test: save deleted again ({when}), as there was none");
            }
            else
            {
                var text = File.ReadAllText(pending);
                if (PlayerPrefs.GetString(SaveKey, null) != text)
                {
                    PlayerPrefs.SetString(SaveKey, text);
                    PlayerPrefs.Save();
                }
                var same = PlayerPrefs.GetString(SaveKey, null) == text;
                Debug.Log($"drakepg look test: save restored ({when}) from {pending}: {(same ? "the same as before" : "DIFFERENT")}");
            }
            // In play mode it stays pending, so leaving play mode checks it again.
            if (!EditorApplication.isPlaying || !SessionState.GetBool(EnteredKey, false)) SessionState.EraseString(RestoreKey);
        }
    }
}
