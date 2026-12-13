using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Drives the block build's screens in play mode (through the Unity MCP's execute_code) and takes their pictures: the
    /// class pick, the page, a road. Every click goes the way the mouse does (the thing's own click, the button's Press)
    /// after checking that the thing is the one picked at its centre (nothing covers it). Fights are played by a bot through
    /// the screen's own Act, so the screen sees every event.
    /// </summary>
    public static class BlockDrive
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static GameScreen Screen => GameRoot.I?.Screen;

        /// <summary>The class pick.</summary>
        public static string Start()
        {
            BlockMode.Menu();
            return "class pick";
        }

        /// <summary>Whether `e` is what the pointer would hit at its centre (it or a child of it).</summary>
        public static bool Reachable(VisualElement e)
        {
            if (e?.panel == null) return false;
            var hit = e.panel.Pick(e.worldBound.center);
            for (var p = hit; p != null; p = p.parent) if (p == e) return true;
            return false;
        }

        static IEnumerable<UiButton> Buttons() =>
            GameRoot.I.DesignRoot.Query<UiButton>().ToList().Where(b => b.panel != null && b.resolvedStyle.display != DisplayStyle.None);

        static string LabelOf(UiButton b) => (typeof(UiButton).GetField("label", Any).GetValue(b) as Label)?.text;

        /// <summary>Press a paper button by its words, as the mouse would (refused when something covers it or it is off).</summary>
        public static string Press(string label)
        {
            var b = Buttons().FirstOrDefault(x => LabelOf(x) == label);
            if (b == null) return $"no button '{label}' ({Labels()})";
            if (!b.Enabled) return $"'{label}' is off";
            if (!Reachable(b)) return $"'{label}' is covered by {b.panel.Pick(b.worldBound.center)?.name}";
            b.Press();
            return "pressed " + label;
        }

        public static string Labels() => string.Join("|", Buttons().Select(b => (b.Enabled ? "" : "x:") + LabelOf(b)));

        /// <summary>Click a named thing on the page (slot-kind-0, own-kind-bash, slot-special, tier-2 ...).</summary>
        public static string Click(string name)
        {
            if (!(Screen is BlockPageScreen page)) return "not on the page: " + Screen?.GetType().Name;
            if (!page.Clicks.TryGetValue(name, out var run)) return $"no '{name}' ({string.Join(" ", page.Clicks.Keys)})";
            if (page.Targets.TryGetValue(name, out var e) && !Reachable(e)) return $"'{name}' is covered by {e.panel.Pick(e.worldBound.center)?.name}";
            PanelKitClick(run);
            return "clicked " + name + "  held " + page.Held + "  build " + Build(page.Draft);
        }

        static void PanelKitClick(Action run) => Sfx.Press(run);

        /// <summary>Hover a named thing on the page as the pointer does (its tooltip opens, a New tag goes).</summary>
        public static string Hover(string name)
        {
            if (!(Screen is BlockPageScreen page) || !page.Targets.TryGetValue(name, out var e)) return "no " + name;
            using (var ev = EventBase<PointerEnterEvent>.GetPooled())
            {
                ev.target = e;
                e.SendEvent(ev);
            }
            return "hovered " + name;
        }

        /// <summary>Hover the first element whose name starts with `prefix` anywhere on screen (a status chip).</summary>
        public static string HoverAny(string prefix)
        {
            var e = GameRoot.I.DesignRoot.Query<VisualElement>().ToList().FirstOrDefault(x => x.name != null && x.name.StartsWith(prefix));
            if (e == null) return "none " + prefix;
            using (var ev = EventBase<PointerEnterEvent>.GetPooled())
            {
                ev.target = e;
                e.SendEvent(ev);
            }
            return "hovered " + e.name;
        }

        public static string Build(BlockLoadout l) => l == null ? "-" :
            $"[{string.Join(",", l.Kinds)}] {l.Special} {l.Weapon} [{string.Join(",", l.Charms)}]";

        /// <summary>Put a draft on the page as it is (to prove the "why" line; the page shows it on its next draw).</summary>
        public static string Draft(string kinds, string special, string weapon, string charms = "")
        {
            if (!(Screen is BlockPageScreen page)) return "not on the page";
            var d = page.Draft;
            d.Kinds = kinds.Split(',').ToList();
            d.Special = special;
            d.Weapon = weapon;
            d.Charms = charms.Length == 0 ? new List<string>() : charms.Split(',').ToList();
            typeof(BlockPageScreen).GetMethod("Render", Any).Invoke(page, null);
            return "draft " + Build(d) + "  check " + (BlockMode.Session(ClassOf(page)).Check(d) ?? "ok");
        }

        static string ClassOf(BlockPageScreen page) => ((BlockSession)typeof(BlockPageScreen).GetField("s", Any).GetValue(page)).ClassId;

        /// <summary>Give a class everything its chests hold (said in the report as given, not found on a road) and mark it new.</summary>
        public static string GiveAll(string cls)
        {
            var s = BlockMode.Session(cls);
            int n = 0;
            foreach (var list in s.Class.Chests)
                foreach (var d in list)
                    if (s.Give(d)) n++;
            s.Cleared[BlockMode.RoadId] = Math.Max(s.Best(BlockMode.RoadId), 1);
            return $"gave {n}";
        }

        /// <summary>Dice for the next road the page starts.</summary>
        public static void Seed(uint seed) => BlockMode.NextRolls = new Mulberry32(seed);

        /// <summary>
        /// A seed whose first stop, left idle for `idle` seconds, has a full row ending in a run of exactly 3 (the picture
        /// of the nine slots). Searched headlessly on the class's start build.
        /// </summary>
        public static string FindRowSeed(string cls, double idle = 15, int tries = 4000)
        {
            for (uint seed = 1; seed < tries; seed++)
            {
                var s = new BlockSession(cls);
                var r = s.Start(BlockMode.RoadId, 1, new Mulberry32(seed));
                var f = r.Fight;
                double t = 0;
                while (t < idle && f.Row.Count < f.Rules.Slots) { f.Advance(.05, false); t += .05; }
                var row = f.Row;
                if (row.Count < f.Rules.Slots || f.Hero.IsDead) continue;
                int n = row.Count;
                bool three = row[n - 1] == row[n - 2] && row[n - 2] == row[n - 3] && row[n - 4] != row[n - 1];
                // The rest in singles and pairs (no other run of 3), at least one pair: the nine slots read one by one.
                int pairs = 0, threes = 0;
                for (int i = 0; i < n - 3;) { int k = Math.Min(f.Run(i), n - 3 - i); if (k == 2) pairs++; if (k >= 3) threes++; i += Math.Max(1, k); }
                if (three && pairs >= 1 && threes == 0) return $"{seed} at {t:0.00}s";
            }
            return "none";
        }

        static BlockBot bot;
        static bool running;

        /// <summary>
        /// Play the fights of the road on screen with a bot (Plain or Good) through the screen's Act, pressing the card
        /// buttons in between, until the page is back (or `stopAt` names a card title to stop on). `speed`: Time.timeScale.
        /// </summary>
        public static string PlayRoad(string style = "Good", string stopAt = null, float speed = 3, bool idle = false)
        {
            if (running) return "already running";
            bot = new BlockBot((BlockBot.Style)Enum.Parse(typeof(BlockBot.Style), idle ? "Idle" : style), 7);
            GameRoot.I.StartCoroutine(RoadLoop(stopAt, speed));
            return "playing";
        }

        public static string Stop()
        {
            running = false;
            Time.timeScale = 1;
            return "stopped";
        }

        public static string Log = "";

        /// <summary>The real clock of the last PlayRoad, a screen at a time: "Thornwood Path 41.2s (fight 33.0s); ...".</summary>
        public static string Times = "";
        /// <summary>Real seconds since the last PlayRoad began, at its end (the lap's real time, cards included).</summary>
        public static float Lap;

        static string Where(GameScreen sc) => sc is BlockBattleScreen bs
            ? (bs.Road == null ? "fight" : bs.Road.Stage == "camp" ? "camp " + bs.Road.Place.Name : bs.Road.Place.Name)
            : sc?.GetType().Name;

        static IEnumerator RoadLoop(string stopAt, float speed)
        {
            running = true;
            Log = "";
            Times = "";
            Time.timeScale = speed;
            float guard = 0, began = Time.realtimeSinceStartup, since = began;
            GameScreen seen = Screen;
            string seenName = Where(seen);
            while (running && guard < 900)
            {
                guard += Time.unscaledDeltaTime;
                if (Screen != seen)
                {
                    var fight = seen is BlockBattleScreen ob && ob.Road?.Stage != "camp" ? $" (fight {ob.Fight.Time:0.0}s)" : "";
                    Times += $"{seenName} {Time.realtimeSinceStartup - since:0.0}s{fight}; ";
                    seen = Screen;
                    seenName = Where(seen);
                    since = Time.realtimeSinceStartup;
                }
                if (Screen is BlockBattleScreen bs)
                {
                    bool ended = (bool)typeof(BlockBattleScreen).GetField("ended", Any).GetValue(bs);
                    if (!ended && bs.InputEnabled && !hold)
                    {
                        // The bot's play clears the feed's events of this frame: the sign watcher reads them here first.
                        if (watching && bs.Fight.Events.Count > 0) fed.AddRange(bs.Fight.Events);
                        var act = (Action<Func<bool>>)Delegate.CreateDelegate(typeof(Action<Func<bool>>), bs,
                            typeof(BlockBattleScreen).GetMethod("Act", Any));
                        act(() => { bot.Act(bs.Fight); return true; });
                    }
                    else if (ended && bs.CardTitle != null && bs.InputEnabled)
                    {
                        if (stopAt != null && bs.CardTitle.StartsWith(stopAt)) { Log += "stopped at " + bs.CardTitle; break; }
                        yield return new WaitForSecondsRealtime(.6f);
                        var key = bs.Clicks.Keys.FirstOrDefault(k => k == "Go on" || k == "Equip" || k == "To the page");
                        Log += bs.CardTitle + " -> " + key + "; ";
                        if (key != null) Press(key);
                        yield return new WaitForSecondsRealtime(.8f);
                    }
                }
                else if (Screen is BlockPageScreen) { Log += "page"; break; }
                yield return null;
            }
            if (Screen == seen && seen is BlockBattleScreen last)
                Times += $"{seenName} {Time.realtimeSinceStartup - since:0.0}s (fight {last.Fight.Time:0.0}s, on its card); ";
            Lap = Time.realtimeSinceStartup - began;
            Times += $"lap {Lap:0.0}s";
            Time.timeScale = 1;
            running = false;
        }

        public static string State()
        {
            var sc = Screen;
            if (sc is BlockBattleScreen bs)
            {
                var f = bs.Fight;
                var r = bs.Road;
                return $"fight {r?.Place.Name} stage {r?.Stage} beaten {f.Beaten}/{f.Chain.Count} walking {f.Walking} hp {f.Hero.Hp}/{f.Hero.MaxHp} " +
                       $"foe {f.Enemy.Def.Name} {f.Enemy.Hp} row [{string.Join("", f.Row)}] over {f.Over} card '{bs.CardTitle}' running {running} log {Log}";
            }
            if (sc is BlockPageScreen p) return $"page held {p.Held} tier {p.Tier} build {Build(p.Draft)} log {Log}";
            return sc?.GetType().Name + " " + Labels();
        }

        public static string Signs = "";
        static bool watching, hold;
        static readonly List<BattleEvent> fed = new List<BattleEvent>();

        /// <summary>
        /// Watch the fight on screen for each of these signs once: delay, haste, focus, burst, echo, a healing tick, and a
        /// Chill or Expose landing. On the first of each: slow the game, let the sign come up, freeze, hover the status chip
        /// when it is one, take `dir/25_sign_<kind>.png`, then run on. `Signs` lists what was caught.
        /// </summary>
        public static string WatchSigns(string dir, float seconds = 900)
        {
            if (watching) return "already watching: " + Signs;
            GameRoot.I.StartCoroutine(SignLoop(dir, seconds));
            return "watching";
        }

        static string Caught(string[] want)
        {
            if (!(Screen is BlockBattleScreen bs) || bs.Fight.Over) { fed.Clear(); return null; }
            var seen = bs.Fight.Events.Concat(fed).ToList();
            fed.Clear();
            // Two signs over the next block at once (they stack), and a hit the foe's resist ate (said, not "0").
            if (want.Contains("stack") && !Signs.Contains("stack;")
                && seen.Count(e => e.Kind == "haste" || e.Kind == "burst" || e.Kind == "echo") >= 2) return "stack";
            if (want.Contains("resisted") && !Signs.Contains("resisted;")
                && seen.Any(e => e.Kind == "hit" && e.Source == "player" && e.Damage < .5)) return "resisted";
            foreach (var e in seen)
            {
                string k = e.Kind == "tick" && e.Heal > 0 ? "healtick"
                    : e.Kind == "status" && (e.Status == "chill" || e.Status == "expose") ? e.Status : e.Kind;
                if (want.Contains(k) && !Signs.Contains(k + ";")) return k;
            }
            return null;
        }

        static IEnumerator SignLoop(string dir, float seconds)
        {
            watching = true;
            float t = 0;
            var want = new[] { "delay", "haste", "focus", "burst", "echo", "healtick", "chill", "expose", "stack", "resisted" };
            var end = new WaitForEndOfFrame();
            while (t < seconds)
            {
                // Looked at twice a frame: after Update (the feed's tick; this watcher starts before the road's bot, so the
                // bot's play has not cleared them yet) and at the frame's end (the bot's play).
                yield return null;
                t += Time.unscaledDeltaTime;
                string got = Caught(want);
                if (got == null) { yield return end; got = Caught(want); }
                if (got != null)
                {
                    {
                        Signs += got + ";";
                        hold = true;
                        float was = Time.timeScale;
                        Time.timeScale = .1f;
                        yield return new WaitForSecondsRealtime(.25f);
                        Time.timeScale = 0;
                        yield return null;
                        if (got == "chill" || got == "expose") HoverAny("status " + (got == "chill" ? "Chill" : "Expose"));
                        yield return null;
                        GameRoot.I.Snapshot(System.IO.Path.Combine(dir, $"25_sign_{got}.png"));
                        yield return new WaitForSecondsRealtime(.4f);
                        Time.timeScale = was == 0 ? 1 : was;
                        hold = false;
                    }
                }
            }
            watching = false;
        }

        // --- The visuals job's clips (job 4) ---

        public const string Visuals = "C:/Users/Epic/Desktop/dragonfab/.claude/worktrees/unity-port/art/tests/loop/visuals";
        /// <summary>The last pass's clips and pictures (job 5).</summary>
        public const string Final = "C:/Users/Epic/Desktop/dragonfab/.claude/worktrees/unity-port/art/tests/loop/final";
        /// <summary>Where Clip and ClipAt write (job 4's folder stays as it was: its clips are the "before").</summary>
        public static string Out = Final;

        /// <summary>
        /// A road for a fresh hero of `cls` (not the page's session), seeded: tier 2 counts tier 1 as cleared; `all` gives
        /// every chest's drop first (then the chest has nothing new); a build is worn when `kinds` is given.
        /// </summary>
        public static string Begin(string cls, int tier = 1, uint seed = 11, string kinds = null, string special = null, string weapon = null,
            string charms = "", bool all = false)
        {
            BlockMode.On = true;
            var s = new BlockSession(cls);
            if (all || kinds != null)
                foreach (var list in s.Class.Chests)
                    foreach (var d in list) s.Give(d);
            if (tier > 1) s.Cleared[BlockMode.RoadId] = tier - 1;
            if (kinds != null && !s.SetBuild(new BlockLoadout
                {
                    Kinds = kinds.Split(',').ToList(), Special = special ?? s.Loadout.Special, Weapon = weapon ?? s.Loadout.Weapon,
                    Charms = charms.Length == 0 ? new List<string>() : charms.Split(',').ToList(),
                }))
                return "build refused: " + s.Check(new BlockLoadout { Kinds = kinds.Split(',').ToList(), Special = special, Weapon = weapon });
            var r = s.Start(BlockMode.RoadId, tier, new Mulberry32(seed));
            if (r == null) return "road refused";
            GameRoot.I.Go(new BlockBattleScreen(r), 0);
            return $"road {cls} tier {tier} seed {seed} build {Build(s.Loadout)}";
        }

        /// <summary>Record `frames` frames at 20 fps, 1920 wide, into visuals/`name` (game time steps 1/20 s a frame).</summary>
        public static string Clip(string name, int frames, int fps = 20)
        {
            Drive.Record(System.IO.Path.Combine(Out, name), frames, fps, 1920);
            return "recording " + name;
        }

        /// <summary>Record `frames` frames into Out/`name`, and `lead` game seconds in stage a death with Kill(how, slot, hp).</summary>
        public static string ClipKill(string name, int frames, string how, int slot = 1, double hp = 12, float lead = .6f)
        {
            Clip(name, frames);
            GameRoot.I.StartCoroutine(KillLater(how, slot, hp, lead));
            return "recording " + name + ", kill in " + lead + "s";
        }

        public static string Staged = "";

        static IEnumerator KillLater(string how, int slot, double hp, float lead)
        {
            yield return new WaitForSeconds(lead);
            Staged = Kill(how, slot, hp);
        }

        /// <summary>
        /// Wait for the next walk-in on the fight on screen, then play a run of `run` of the kind in `slot` (a harmless one:
        /// Guard, Shout, Support) the way a click does. `Staged` says what the rules answered.
        /// </summary>
        public static string WalkInPlay(int slot, int run = 2)
        {
            GameRoot.I.StartCoroutine(WalkInLoop(slot, run));
            return "waiting for a walk-in";
        }

        static IEnumerator WalkInLoop(int slot, int run)
        {
            Staged = "waiting";
            float guard = 0;
            while (guard < 120)
            {
                guard += Time.unscaledDeltaTime;
                if (Screen is BlockBattleScreen bs && bs.Fight.Walking && bs.Fight.WalkIn < bs.Fight.Rules.WalkIn - .3)
                {
                    var f = bs.Fight;
                    hold = true;
                    var row = RowOf(f);
                    row.Clear();
                    for (int i = 0; i < run; i++) row.Add(slot);
                    bool can = f.CanPlay(0);
                    ActOn(bs, () => f.Play(0));
                    Staged = $"walk-in of {f.Enemy.Def.Name} ({f.WalkIn:0.00}s left): {f.Kit.Kinds[slot - 1].Id} x{run}, CanPlay {can}, events {string.Join(",", f.Events.Select(e => e.Kind))}";
                    hold = false;
                    yield break;
                }
                yield return null;
            }
            Staged = "no walk-in";
        }

        /// <summary>
        /// Record `frames` frames into visuals/`name` once the road reaches `step` (0, 1 the stops, 2 the camp, 3 the
        /// end) with `beaten` monsters of it down (-1: as soon as that step's screen is up).
        /// </summary>
        public static string ClipAt(string name, int frames, int step, int beaten = -1, int fps = 20)
        {
            GameRoot.I.StartCoroutine(ClipWait(name, frames, step, beaten, fps));
            return "waiting for step " + step;
        }

        static IEnumerator ClipWait(string name, int frames, int step, int beaten, int fps)
        {
            while (true)
            {
                if (Screen is BlockBattleScreen bs && bs.Road != null && bs.Road.Step == step && !bs.Fight.Over && (beaten < 0 || bs.Fight.Beaten >= beaten)) break;
                yield return null;
            }
            // A road played fast up to here is recorded at the game's own speed.
            Time.timeScale = 1;
            Clip(name, frames, fps);
        }

        static List<int> RowOf(BlockFight f) => (List<int>)typeof(BlockFight).GetField("row", Any).GetValue(f);

        static void ActOn(BlockBattleScreen bs, Func<bool> action) =>
            ((Action<Func<bool>>)Delegate.CreateDelegate(typeof(Action<Func<bool>>), bs, typeof(BlockBattleScreen).GetMethod("Act", Any)))(action);

        static Label caption;

        /// <summary>A name on screen while its move plays (the clips' captions; not part of the game).</summary>
        public static void Caption(string text)
        {
            caption?.RemoveFromHierarchy();
            caption = null;
            if (string.IsNullOrEmpty(text) || Screen == null) return;
            caption = Ui.Text(GameRoot.I.DesignRoot, 640, 262, text, 40, Felt.Cream, true, .5f, .5f, stroke: true);
            caption.name = "drive caption";
        }

        public static string ShowLog = "";

        /// <summary>
        /// Every kind and Special of a class played once on screen, a run of 3 each, with its name: builds separated by
        /// '|', each "kinds=a,b,c special=x weapon=y". The monster is kept standing (its HP set high) and the hero topped
        /// up. Warbreaker fires with the monster below half (its bonus). Stops when done (ShowLog says "done").
        /// </summary>
        public static string Showcase(string cls, string builds, uint seed = 5)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(ShowLoop(cls, builds, seed));
            return "showing";
        }

        static IEnumerator ShowLoop(string cls, string builds, uint seed)
        {
            running = true;
            ShowLog = "";
            foreach (var spec in builds.Split('|'))
            {
                var kv = spec.Trim().Split(' ').Select(p => p.Split('=')).ToDictionary(p => p[0], p => p[1]);
                ShowLog += Begin(cls, 1, seed, kv["kinds"], kv.TryGetValue("special", out var sp) ? sp : null,
                    kv.TryGetValue("weapon", out var w) ? w : null) + "; ";
                yield return new WaitForSeconds(.4f);
                if (!(Screen is BlockBattleScreen bs)) { ShowLog += "no fight"; break; }
                var f = bs.Fight;
                f.Enemy.MaxHp = f.Enemy.Hp = 4000;
                yield return new WaitForSeconds(1.2f);
                for (int k = 1; k <= 4; k++)
                {
                    var move = k <= 3 ? f.Kit.Kinds[k - 1] : f.Kit.Special;
                    bool low = move.Low > 0;
                    f.Enemy.Hp = low ? f.Enemy.MaxHp * .4 : f.Enemy.MaxHp;
                    f.Hero.Data.Hp = f.Hero.MaxHp;
                    Caption(move.Name + (k <= 3 ? "  (a run of 3)" : "  (Special)") + (low ? ", monster below half" : ""));
                    // wait until the hands are free and nobody walks in
                    float guard = 0;
                    while ((!f.Ready || f.Walking) && guard < 3) { guard += Time.deltaTime; yield return null; }
                    if (k <= 3)
                    {
                        var row = RowOf(f);
                        row.Clear();
                        row.AddRange(new[] { k, k, k });
                        ActOn(bs, () => f.Play(0));
                    }
                    else
                    {
                        for (int i = 0; i < 3; i++) f.Pocket[i] = f.Kit.Special.Pattern[i];
                        ActOn(bs, () => f.Fire());
                    }
                    ShowLog += move.Id + " ";
                    // Frost's Chill shows longer: its slowed breathing and wind-up.
                    yield return new WaitForSeconds(move.Id == "frost" ? 3.6f : 2.4f);
                }
                Caption(null);
            }
            ShowLog += "done";
            running = false;
        }

        /// <summary>
        /// Stage a chain death during another effect, on the fight on screen: "tick" (Poison put on, then HP 1: a tick
        /// kills), "swing" (HP 1 before the weapon's swing: a dagger's first strike kills), "multi" (HP low before a run
        /// of the multi-hit kind in `slot`: it dies on a later hit), "slow" (the same as multi while slow time is held).
        /// </summary>
        public static string Kill(string how, int slot = 1, double hp = 12)
        {
            if (!(Screen is BlockBattleScreen bs)) return "no fight";
            var f = bs.Fight;
            switch (how)
            {
                case "tick":
                    var row = RowOf(f);
                    row.Clear();
                    row.AddRange(new[] { slot, slot, slot });
                    ActOn(bs, () => f.Play(0));
                    f.Enemy.Hp = 1;
                    return "poisoned, HP 1";
                case "swing":
                    f.Enemy.Hp = 1;
                    f.Swing = f.Kit.Swing - .05;
                    return "HP 1, swing due";
                default:
                    f.Enemy.Hp = hp;
                    var r = RowOf(f);
                    r.Clear();
                    r.AddRange(new[] { slot, slot, slot });
                    ActOn(bs, () => f.Play(0));
                    return $"HP {hp}, run of {f.Kit.Kinds[slot - 1].Id}";
            }
        }

        /// <summary>Hold slow time (Space) in the game's own input, not the OS's: on or off.</summary>
        public static string Slow(bool on)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return "no keyboard";
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, on ? new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Space)
                : new UnityEngine.InputSystem.LowLevel.KeyboardState());
            return "space " + on;
        }

        /// <summary>A picture of the game now (after `delay` s), at the Game view's size.</summary>
        public static void Shot(string path, float delay = 0) => Drive.Shot(path, delay);

        /// <summary>Pause or run the fight on screen (Anim and the fight's clock), to hold a moment for a picture.</summary>
        public static string Freeze(bool on)
        {
            Time.timeScale = on ? 0 : 1;
            return "timeScale " + Time.timeScale;
        }
    }
}
