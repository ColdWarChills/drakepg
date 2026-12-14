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
            string charms = "", bool all = false, string wield = null)
        {
            BlockMode.On = true;
            var s = new BlockSession(cls);
            if (all || kinds != null)
                foreach (var list in s.Class.Chests)
                    foreach (var d in list) s.Give(d);
            // the asked-for kinds and Special owned too (a book's kind is in no chest)
            if (kinds != null) foreach (var k in kinds.Split(',')) s.Kinds.Add(k.Trim());
            if (special != null) s.Specials.Add(special);
            if (tier > 1) s.Cleared[BlockMode.RoadId] = tier - 1;
            if (kinds != null && !s.SetBuild(new BlockLoadout
                {
                    Kinds = kinds.Split(',').ToList(), Special = special ?? s.Loadout.Special, Weapon = weapon ?? s.Loadout.Weapon,
                    Charms = charms.Length == 0 ? new List<string>() : charms.Split(',').ToList(),
                }))
                return "build refused: " + s.Check(new BlockLoadout { Kinds = kinds.Split(',').ToList(), Special = special, Weapon = weapon });
            var r = s.Start(BlockMode.RoadId, tier, new Mulberry32(seed));
            if (r == null) return "road refused";
            // Another weapon item in hand, any class (editor staging only), and its kind's rule with it, as a map fight
            // takes it from the item in hand (BlockMain.WeaponFor); set before the screen is built, so it is built once.
            string held = "";
            if (!string.IsNullOrEmpty(wield))
            {
                var hero = r.Fight.Hero;
                hero.Data.Equipment["weapon"] = hero.MakeGear(wield);
                r.Fight.Kit.Weapon = BlockMain.Rule(Db.WeaponKind(Db.Item(wield))) ?? r.Fight.Kit.Weapon;
                held = $"; holds {wield} ({r.Fight.Kit.Weapon.Id})";
            }
            GameRoot.I.Go(new BlockBattleScreen(r), 0);
            return $"road {cls} tier {tier} seed {seed} build {Build(s.Loadout)}{held}";
        }

        /// <summary>The last MapRun: how the fight went, start to end.</summary>
        public static string MapLog = "";

        /// <summary>
        /// One real map fight, entered the way a room enters it (MapFight.Screen): a new hero of `cls` holding `wield`,
        /// against `monster` of `zone` in `room`, played by the bot to its end and back to the room. The log says the
        /// outcome, any stage-against-rules line warning or error met on the way, the farthest leap in and the late blows.
        /// It writes a new save: put his back after.
        /// </summary>
        public static string MapRun(string cls, string wield, string monster, string zone, string room, string dir = null)
        {
            if (running) return "already running";
            Drive.NewGame(cls);
            Drive.Wield(wield);
            GameRoot.I.StartCoroutine(MapLoop(monster, zone, room, dir));
            return "map fight starting";
        }

        static IEnumerator MapLoop(string monster, string zone, string room, string dir)
        {
            if (dir != null) System.IO.Directory.CreateDirectory(dir);
            int shot = 0;
            float nextShot = 0;
            running = true;
            MapLog = "";
            var heard = new List<string>();
            void Hear(string text, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || text.StartsWith("Line:")) heard.Add(text.Split('\n')[0]);
            }
            Application.logMessageReceived += Hear;
            yield return new WaitForSecondsRealtime(1.5f);
            LateField?.SetValue(null, 0);
            var sc = MapFight.Screen(new BattleSetup { MonsterId = monster, ZoneId = zone, RoomId = room, X = 640, Y = 600 });
            MapLog += $"{Session.Player.Data.ClassId} holding {Session.Player.Data.Equipment["weapon"]?.ItemId}; screen {sc.GetType().Name}; ";
            GameRoot.I.Go(sc, 0);
            yield return new WaitForSecondsRealtime(1f);
            var bs = Screen as BlockBattleScreen;
            if (bs == null) { MapLog += "no block fight"; Application.logMessageReceived -= Hear; running = false; yield break; }
            MapLog += $"rule weapon {bs.Fight.Kit.Weapon?.Id} ({bs.Fight.Kit.Weapon?.Reach}); line {bs.Fight.Line.Count}; ";
            var b = new BlockBot(BlockBot.Style.Good, 7);
            float guard = 0;
            int plays = 0;
            var act = (Action<Func<bool>>)Delegate.CreateDelegate(typeof(Action<Func<bool>>), bs, typeof(BlockBattleScreen).GetMethod("Act", Any));
            while (guard < 240 && Screen == bs)
            {
                guard += Time.unscaledDeltaTime;
                bool ended = (bool)typeof(BlockBattleScreen).GetField("ended", Any).GetValue(bs);
                if (ended) break;
                if (bs.InputEnabled) { act(() => { b.Act(bs.Fight); plays++; return true; }); }
                // a frame every fifth of a second of the fight, for a look (`dir`)
                if (dir != null && guard >= nextShot)
                {
                    nextShot = guard + .2f;
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"m{shot++:000}.jpg"), tex.EncodeToJPG(90));
                    UnityEngine.Object.Destroy(tex);
                }
                yield return null;
            }
            MapLog += $"ended after {bs.Fight.Time:0.0}s, {plays} plays, won {bs.Fight.Won}, beaten {bs.Fight.Beaten}; ";
            // the payout, then back to the room as the game does it
            yield return new WaitForSecondsRealtime(4f);
            var peak = typeof(BlockBattleScreen).Assembly.GetType("Drakepg.BlockEffects")?.GetField("DashPeak", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
            MapLog += $"now {Screen?.GetType().Name}; leap in {peak:0}px; late blows {LateField?.GetValue(null)}; heard {heard.Count}: {string.Join(" | ", heard)}; done";
            Application.logMessageReceived -= Hear;
            running = false;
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

        // --- The effects job's clips (job 6): one staged hit, the same seed and framing old and new ---

        public const string Fx1 = "C:/Users/Epic/Desktop/dragonfab/.claude/worktrees/unity-port/art/tests/loop/fx1";
        public static string HitLog = "";

        /// <summary>
        /// One staged hit, recorded: a fresh tier-1 road of `cls` with the build `kinds` (seeded), the intro let run, the
        /// monster's HP set to `hp` (4000: it stands; low: the run kills it), its cast and the hero's auto-swing held back
        /// for the clip, Unity's Random seeded, then `frames` frames at `fps` into Fx1/`name` with a run of `run` of the
        /// kind in `slot` played `lead` s in, the way a click does. HitLog says what was played.
        /// </summary>
        public static string HitClip(string name, string cls, string kinds, int slot, int run, uint seed = 11, int frames = 40, int fps = 30,
            double hp = 4000, float lead = .3f, string weapon = null)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(HitLoop(name, cls, kinds, slot, run, seed, frames, fps, hp, lead, weapon));
            return "staging " + name;
        }

        /// <summary>
        /// Several HitClips one after another: specs separated by '|', each "name cls kinds slot run [hp] [frames] [seed]".
        /// HitLog ends with "batch done".
        /// </summary>
        public static string HitBatch(string specs)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(BatchLoop(specs));
            return "batch";
        }

        public static string BatchLog = "";
        /// <summary>The kill style a batch goes back to (the default kept in BlockLooks).</summary>
        const int BlockLooksKill = BlockLooks.DefaultKill;
        static bool hitSlow, hitSwing;
        static FieldInfo LateField => typeof(BlockBattleScreen).Assembly.GetType("Drakepg.BlockEffects")?.GetField("LateBlows", BindingFlags.Static | BindingFlags.Public);

        static IEnumerator BatchLoop(string specs)
        {
            BatchLog = "";
            foreach (var spec in specs.Split('|'))
            {
                // "name cls kinds slot run [hp] [frames] [seed] [old=1] [slash=2] [bolt=2] [throw=2] [kill=2] [slow=1]"
                var all = spec.Trim().Split(' ');
                var p = all.Where(x => !x.Contains('=')).ToArray();
                var sw = all.Where(x => x.Contains('=')).Select(x => x.Split('=')).ToDictionary(x => x[0], x => int.Parse(x[1]));
                int Sw(string k, int def) => sw.TryGetValue(k, out var v) ? v : def;
                BlockLooks.Old = Sw("old", 0) == 1;
                BlockLooks.Slash = Sw("slash", 1);
                BlockLooks.Bolt = Sw("bolt", 1);
                BlockLooks.Throw = Sw("throw", 1);
                BlockLooks.Kill = Sw("kill", BlockLooksKill);
                hitSlow = Sw("slow", 0) == 1;
                hitSwing = Sw("swing", 0) == 1;
                double hp = p.Length > 5 ? double.Parse(p[5], System.Globalization.CultureInfo.InvariantCulture) : 4000;
                int frames = p.Length > 6 ? int.Parse(p[6]) : 40;
                uint seed = p.Length > 7 ? uint.Parse(p[7]) : 11;
                yield return HitLoop(p[0], p[1], p[2], int.Parse(p[3]), int.Parse(p[4]), seed, frames, 30, hp, .3f, null);
                BatchLog += p[0] + ": " + HitLog + " || ";
            }
            BlockLooks.Old = false;
            BlockLooks.Slash = BlockLooks.Bolt = BlockLooks.Throw = 1;
            BlockLooks.Kill = BlockLooksKill;
            hitSlow = hitSwing = false;
            BatchLog += "batch done";
        }

        static IEnumerator HitLoop(string name, string cls, string kinds, int slot, int run, uint seed, int frames, int fps, double hp, float lead, string weapon)
        {
            running = true;
            HitLog = Begin(cls, 1, seed, kinds, null, weapon);
            yield return new WaitForSeconds(2f);
            if (!(Screen is BlockBattleScreen bs)) { HitLog += " no fight"; running = false; yield break; }
            var f = bs.Fight;
            if (hp >= f.Enemy.MaxHp) f.Enemy.MaxHp = hp;
            f.Enemy.Hp = hp;
            f.Swing = 0;
            f.Cast = 0;
            yield return null;
            UnityEngine.Random.InitState((int)seed);
            if (hitSlow) Slow(true);
            Drive.Record(System.IO.Path.Combine(Fx1, name), frames, fps, 1920);
            float t = 0, total = frames / (float)fps;
            bool played = false;
            float swingAt = -1;
            bool swingLogged = false;
            while (t < total && Screen == bs)
            {
                // "swing=1": the weapon's own swing goes off just after the play, while its blows are still in flight
                if (hitSwing && played && swingAt < 0) { swingAt = t; f.Swing = f.Kit.Swing - .04; }
                if (!f.Over && !(hitSwing && played))
                {
                    f.Swing = 0;
                    if (!f.Walking) f.Cast = Math.Min(f.Cast, 1);
                }
                if (!played && t >= lead)
                {
                    played = true;
                    var row = RowOf(f);
                    row.Clear();
                    for (int i = 0; i < run; i++) row.Add(slot);
                    LateField?.SetValue(null, 0);
                    ActOn(bs, () => f.Play(0));
                    HitLog += $"; played {f.Kit.Kinds[slot - 1].Id} x{run}, foe hp {f.Enemy.Hp:0}";
                }
                if (hitSwing && swingAt >= 0 && !swingLogged && t - swingAt >= .2f) { swingLogged = true; HitLog += $"; after the swing foe hp {f.Enemy.Hp:0}, over {f.Over}"; }
                yield return null;
                t += Time.deltaTime;
            }
            if (hitSlow) Slow(false);
            yield return new WaitForSecondsRealtime(.5f);
            // the effects class is internal to the game's assembly: read through reflection
            var fxNow = Screen == bs ? typeof(BlockBattleScreen).GetField("fx", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(bs) : null;
            var heldNow = fxNow?.GetType().GetProperty("Held")?.GetValue(fxNow);
            HitLog += $"; late blows {LateField?.GetValue(null)}, held {(heldNow is double h ? h.ToString("R") : "-")}";
            HitLog += "; done";
            running = false;
        }

        public static string StageLog = "";
        /// <summary>A weapon item the next staged fights' hero holds in place of his build's (any class, any kind); null: the build's.</summary>
        public static string StageWield;
        /// <summary>A block weapon of the class (its rule, and its item in hand) for the next staged fights; null: the start one.</summary>
        public static string StageWeapon;
        static int stageTier = 1;
        static string stageChain;

        /// <summary>
        /// A staged fight for stills (the paper fixes): a fresh tier-1 road of `cls` with `kinds` (and `special`), seeded;
        /// with `last` the chain is beaten down to its last monster first. Then `frames` PNGs at `fps` of game time, as big
        /// as the Game view, into `dir`, while `plays` run: "slot x run @ seconds [: hp]" separated by ',' (slot 0: the
        /// Special, fired whole). The monster's cast and the hero's swing are held back. StageLog ends with "done".
        /// </summary>
        /// <remarks>Also in `plays`: "c@seconds" lets the monster's blow land a moment later; "s@seconds" lets the weapon's own swing go off a quarter second later (its wind-up
        /// shows first), "d@seconds" Defends. `noFx`: the blow effects left undrawn (BlockLooks.NoFx), screen shake and
        /// flashes off, all put back after. `jpg`: frames as f000.jpg (quality 93) instead of PNGs. `tier`: the road's tier
        /// (2 ends at the boss). `chain`: in place of the stop, a line of map fights, "room:monster" separated by ','; each
        /// brings the copies a map fight there brings (BlockMain.Line), so a line can run longer than the three in sight.</remarks>
        public static string Stage(string dir, string cls, string kinds, string special, string plays, int frames, int fps = 30,
            bool last = false, uint seed = 11, bool endFight = false, bool noFx = false, bool jpg = false, int tier = 1, string chain = null)
        {
            if (running) return "already running";
            stageTier = tier;
            stageChain = chain;
            GameRoot.I.StartCoroutine(StageLoop(dir, cls, kinds, special, plays, frames, fps, last, seed, endFight, noFx, jpg));
            return "staging " + dir;
        }

        /// <summary>
        /// Several stages one after another (editor checks): specs separated by ';', each
        /// "dir|class|kinds|special|plays|frames|fps|wield|weapon" (wield: an item in hand, any class, its kind's rule
        /// with it; weapon: a block weapon of the class's own for the build; empty: the build's). StageLog collects each one's log; "all done" at the end.
        /// </summary>
        public static string StageMany(string specs)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(ManyLoop(specs));
            return "staging many";
        }

        public static string ManyLog = "";

        static IEnumerator ManyLoop(string specs)
        {
            ManyLog = "";
            foreach (var spec in specs.Split(';').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                var a = spec.Split('|');
                StageWield = a.Length > 7 && a[7].Length > 0 ? a[7] : null;
                StageWeapon = a.Length > 8 && a[8].Length > 0 ? a[8] : null;
                Stage(a[0], a[1], a[2], a[3], a[4], int.Parse(a[5]), a.Length > 6 ? int.Parse(a[6]) : 30, jpg: true);
                yield return null;
                while (running) yield return null;
                ManyLog += a[0] + ": " + StageLog + "\n";
            }
            StageWield = StageWeapon = null;
            ManyLog += "all done";
        }

        static IEnumerator StageLoop(string dir, string cls, string kinds, string special, string plays, int frames, int fps, bool last, uint seed,
            bool endFight, bool noFx, bool jpg)
        {
            running = true;
            int shake0 = Saves.Shake, flash0 = Saves.Flashes;
            bool fx0 = BlockLooks.NoFx;
            if (noFx) { BlockLooks.NoFx = true; Saves.Shake = 2; Saves.Flashes = 2; }
            // game time by frames from the start, so two takes of the same plays line up frame for frame
            Time.captureFramerate = fps;
            try { 
            var inner = StageInner(dir, cls, kinds, special, plays, frames, fps, last, seed, endFight, jpg);
            while (inner.MoveNext()) yield return inner.Current;
            } finally
            {
                BlockLooks.NoFx = fx0;
                Saves.Shake = shake0;
                Saves.Flashes = flash0;
                Time.captureFramerate = 0;
                running = false;
            }
        }

        static IEnumerator StageInner(string dir, string cls, string kinds, string special, string plays, int frames, int fps, bool last, uint seed,
            bool endFight, bool jpg)
        {
            StageLog = Begin(cls, stageTier, seed, kinds, special, StageWeapon, wield: StageWield);
            yield return new WaitForSeconds(2f);
            // A line of map fights in place of the stop's monsters (editor staging only).
            if (!string.IsNullOrEmpty(stageChain) && Screen is BlockBattleScreen atStop && atStop.Road != null)
            {
                var road = atStop.Road;
                var foes = new List<MonsterDef>();
                string room = null;
                foreach (var part in stageChain.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
                {
                    var rm = part.Split(':');
                    room = rm[0];
                    foes.AddRange(BlockMain.Line(Db.Monster(rm[1]), room));
                }
                var line = new BlockFight(road.Hero, road.Build, foes, new Mulberry32(seed), road.Board, room);
                typeof(BlockRoad).GetProperty("Fight").SetValue(road, line);
                GameRoot.I.Go(new BlockBattleScreen(road), 0);
                StageLog += $"; chain {string.Join(" ", foes.Select(m => m.Name + " " + m.Hp))}";
                yield return new WaitForSeconds(3f);
            }
            // The road's end fight at once: its step set past the stops and campfire, the fight begun there (editor staging only).
            if (endFight && Screen is BlockBattleScreen first && first.Road != null)
            {
                var road = first.Road;
                typeof(BlockRoad).GetProperty("Step").SetValue(road, road.Def.Stops.Count + 1);
                typeof(BlockRoad).GetMethod("Begin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(road, null);
                GameRoot.I.Go(new BlockBattleScreen(road), 0);
                StageLog += "; end fight";
                yield return new WaitForSeconds(3f);
            }
            if (!(Screen is BlockBattleScreen bs)) { StageLog += " no fight"; running = false; yield break; }
            var f = bs.Fight;
            float guard = 0;
            // Down to the chain's last monster: each one at HP 1 takes a single block.
            while (last && f.Beaten < f.Chain.Count - 1 && guard < 60)
            {
                guard += Time.deltaTime;
                f.Swing = 0;
                if (!f.Walking) f.Cast = Math.Min(f.Cast, 1);
                if (f.Ready && !f.Walking && !f.Over)
                {
                    f.Enemy.Hp = 1;
                    var row = RowOf(f);
                    row.Clear();
                    row.Add(1);
                    ActOn(bs, () => f.Play(0));
                }
                yield return null;
            }
            while ((f.Walking || !f.Ready) && guard < 60) { guard += Time.deltaTime; f.Swing = 0; yield return null; }
            // a moment at rest, the weapon's own swing held off so no wind-up of it is left hanging into the take
            for (float rest = 0; rest < .6f; rest += Time.deltaTime) { f.Swing = 0; yield return null; }
            var steps = plays.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).Select(s =>
            {
                var hpPart = s.Split(':');
                if (s.StartsWith("s@") || s.StartsWith("d@") || s.StartsWith("c@"))
                    return (slot: s[0] == 's' ? -1 : s[0] == 'd' ? -2 : -3, run: 0, t: float.Parse(hpPart[0].Substring(2), System.Globalization.CultureInfo.InvariantCulture),
                        hp: hpPart.Length > 1 ? double.Parse(hpPart[1].Split('/')[0], System.Globalization.CultureInfo.InvariantCulture) : -1.0,
                        behind: hpPart.Length > 1 && hpPart[1].Contains('/') ? hpPart[1].Substring(hpPart[1].IndexOf('/') + 1) : (string)null);
                var at = hpPart[0].Split('@');
                var sr = at[0].Split('x');
                return (slot: int.Parse(sr[0]), run: int.Parse(sr[1]), t: float.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture),
                    hp: hpPart.Length > 1 ? double.Parse(hpPart[1].Split('/')[0], System.Globalization.CultureInfo.InvariantCulture) : -1,
                    behind: hpPart.Length > 1 && hpPart[1].Contains('/') ? hpPart[1].Substring(hpPart[1].IndexOf('/') + 1) : null);
            }).ToList();
            // the front made hard to kill, unless the first play gives its HP (then its own max stays, so the bar reads true)
            if (!(steps.Count > 0 && steps[0].hp > 0))
            {
                f.Enemy.MaxHp = Math.Max(f.Enemy.MaxHp, 4000);
                f.Enemy.Hp = 4000;
            }
            StageLog += $"; monster {f.Enemy.Def.Name} ({f.Beaten + 1} of {f.Chain.Count})";
            UnityEngine.Random.InitState((int)seed);
            LateField?.SetValue(null, 0);
            System.IO.Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            float speed0 = Anim.Speed;
            Anim.Speed = StageSpeed;
            int next = 0;
            float swingFree = -1, castFree = -1;
            for (int i = 0; i < frames && Screen == bs; i++)
            {
                float t = i / (float)fps;
                if (!f.Over) { if (t > swingFree) f.Swing = 0; if (!f.Walking && t > castFree) f.Cast = Math.Min(f.Cast, 1); }
                while (next < steps.Count && t >= steps[next].t)
                {
                    var p = steps[next++];
                    if (p.hp > 0) f.Enemy.Hp = Math.Min(f.Enemy.MaxHp, p.hp);
                    // ":front/second/third" sets the ones behind in the line too (a line of monsters)
                    if (p.behind != null)
                    {
                        var hps = p.behind.Split('/');
                        for (int k = 0; k < hps.Length && k + 1 < f.Line.Count; k++)
                            f.Line[k + 1].Enemy.Hp = Math.Min(f.Line[k + 1].Enemy.MaxHp, double.Parse(hps[k], System.Globalization.CultureInfo.InvariantCulture));
                    }
                    if (p.slot == -1)
                    {
                        // the swing a quarter second off, the clock left to run to it
                        f.Swing = Math.Max(0, f.Kit.Swing - .25);
                        swingFree = t + .45f;
                        StageLog += $"; {t:0.00}s swing due";
                        continue;
                    }
                    if (p.slot == -3)
                    {
                        // the monster's blow lands a moment later
                        f.Cast = Math.Max(f.Cast, f.CastTime - .15 * f.CastSpeed);
                        castFree = t + .5f;
                        StageLog += $"; {t:0.00}s monster's blow due";
                        continue;
                    }
                    if (p.slot == -2)
                    {
                        bool ok = false;
                        ActOn(bs, () => ok = f.Defend());
                        StageLog += $"; {t:0.00}s defend {ok}";
                        continue;
                    }
                    if (p.slot == 0)
                    {
                        for (int k = 0; k < 3; k++) f.Pocket[k] = f.Kit.Special.Pattern[k];
                        ActOn(bs, () => f.Fire());
                        StageLog += $"; {t:0.00}s fired {f.Kit.Special.Id}";
                    }
                    else
                    {
                        var row = RowOf(f);
                        row.Clear();
                        for (int k = 0; k < p.run; k++) row.Add(p.slot);
                        ActOn(bs, () => f.Play(0));
                        StageLog += $"; {t:0.00}s played {f.Kit.Kinds[p.slot - 1].Id} x{p.run}";
                    }
                    StageLog += $" (hp {f.Enemy.Hp:0}" + (f.Line.Count > 1 ? $", behind {string.Join("/", f.Line.Skip(1).Select(x => x.Enemy.Hp.ToString("0")))}" : "") + $", waiting {f.Waiting}, over {f.Over})";
                }
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (jpg) System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f{i:000}.jpg"), tex.EncodeToJPG(93));
                else System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f{i:000}.png"), tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
            }
            Time.captureFramerate = 0;
            Anim.Speed = speed0;
            var peak = typeof(BlockBattleScreen).Assembly.GetType("Drakepg.BlockEffects")?.GetField("DashPeak", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
            StageLog += $"; leap in {peak:0}px; late blows {LateField?.GetValue(null)}; done";
        }

        // --- The hero's weight (clips old beside new, effects off) ---

        /// <summary>The takes of the weight job: per class one staged fight, its plays at fixed times (same as before).</summary>
        public static readonly Dictionary<string, (string kinds, string plays, int frames)> WeightPlays = new Dictionary<string, (string, string, int)>
        {
            ["warrior"] = ("strike,guard,shout", "1x1@0.4, 1x3@1.9, 2x3@3.4, s@4.9", 768),
            ["mage"] = ("fire,wind,support", "1x1@0.4, 1x3@1.9, 3x3@3.4", 600),
            ["rogue"] = ("knives,cut,trick", "1x3@0.4, 2x1@1.9, 2x3@3.2", 564),
        };

        /// <summary>The fight clip's takes (effects on): the kinds not in the side-by-side takes, a monster's blow, a
        /// Defend, a Special and, for the warrior on the chain's last monster, the kill and the raised weapon.</summary>
        public static readonly Dictionary<string, (string kinds, string special, string plays, float seconds, bool last)> FightPlays =
            new Dictionary<string, (string, string, string, float, bool)>
        {
            ["warrior"] = ("strike,guard,shout", "breaker", "1x3@0.3, 3x2@1.5, c@2.7, 0x0@3.7, s@4.9, 1x3@6.1:14", 9f, true),
            ["mage"] = ("fire,wind,support", "firestorm", "1x3@0.3, 2x3@1.6, d@2.9, c@3.0, 0x0@4.3", 6f, false),
            ["rogue"] = ("poison,cut,trick", "ambush", "1x3@0.3, 2x3@1.6, c@2.9, 0x0@4.0, 3x2@5.6", 7f, false),
        };

        /// <summary>Record the fight takes of `classes` into `root` + class (effects on unless `noFx`). WeightLog ends with "all done".</summary>
        public static string FightTakes(string root, string classes, int fps = 60, bool noFx = false)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(FightLoop(root, classes, fps, noFx));
            return "fight takes";
        }

        static IEnumerator FightLoop(string root, string classes, int fps, bool noFx)
        {
            WeightLog = "";
            foreach (var cls in classes.Split(' '))
            {
                var (kinds, special, plays, seconds, last) = FightPlays[cls];
                StageLog = "";
                Stage(root + cls, cls, kinds, special, plays, Mathf.RoundToInt(seconds * fps), fps, last, 11, false, noFx, true);
                while (!StageLog.EndsWith("done") && !StageLog.Contains("no fight")) yield return null;
                WeightLog += cls + ": " + StageLog + " || ";
            }
            WeightLog += "all done";
            Debug.Log("drakepg weight takes: " + WeightLog);
        }

        public static string WeightLog = "";

        /// <summary>The battle speed a staged take runs at (2 = the x2 option), from its first captured frame.</summary>
        public static float StageSpeed = 1;

        /// <summary>
        /// Takes one after another, `specs` split by '|', each "dir;class;kinds;plays;frames;fps;noFx;weight;speed"
        /// (noFx and weight 0/1). WeightLog ends with "all done".
        /// </summary>
        public static string Takes(string specs)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(TakesLoop(specs));
            return "takes";
        }

        static IEnumerator TakesLoop(string specs)
        {
            WeightLog = "";
            bool was = BlockLooks.Weight;
            foreach (var spec in specs.Split('|'))
            {
                var p = spec.Split(';');
                BlockLooks.Weight = p[7] == "1";
                StageSpeed = float.Parse(p[8], System.Globalization.CultureInfo.InvariantCulture);
                StageLog = "";
                Stage(p[0], p[1], p[2], null, p[3], int.Parse(p[4]), int.Parse(p[5]), false, 11, false, p[6] == "1", true);
                while (!StageLog.EndsWith("done") && !StageLog.Contains("no fight")) yield return null;
                WeightLog += p[0] + ": " + StageLog + " || ";
            }
            BlockLooks.Weight = was;
            StageSpeed = 1;
            WeightLog += "all done";
            Debug.Log("drakepg weight takes: " + WeightLog);
        }

        /// <summary>
        /// Record the weight takes of `classes` (space separated) into `root` + class, at `fps`, effects off, with the
        /// weight on or off (off: today's hero before the job). WeightLog ends with "all done".
        /// </summary>
        public static string WeightTakes(string root, string classes, bool weight, int fps = 120, float seconds = 0)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(WeightLoop(root, classes, weight, fps, seconds));
            return "weight takes";
        }

        static IEnumerator WeightLoop(string root, string classes, bool weight, int fps, float seconds)
        {
            WeightLog = "";
            bool was = BlockLooks.Weight;
            BlockLooks.Weight = weight;
            foreach (var cls in classes.Split(' '))
            {
                var (kinds, plays, frames) = WeightPlays[cls];
                if (seconds > 0) frames = Mathf.RoundToInt(seconds * fps);
                else frames = frames * fps / 120;
                StageLog = "";
                Stage(root + cls, cls, kinds, null, plays, frames, fps, false, 11, false, true, true);
                while (!StageLog.EndsWith("done") && !StageLog.Contains("no fight")) yield return null;
                WeightLog += cls + ": " + StageLog + " || ";
            }
            BlockLooks.Weight = was;
            WeightLog += "all done";
            Debug.Log("drakepg weight takes: " + WeightLog);
        }

        public static string HitchLog = "";

        /// <summary>
        /// Smoothness: `times` runs of `run` blocks of `slot`, each as soon as the hands are free, at real time (no
        /// recording); logs the longest frame and the frames over 50 ms while they play.
        /// </summary>
        public static string Hitch(string cls, string kinds, int slot = 1, int run = 3, int times = 3)
        {
            if (running) return "already running";
            GameRoot.I.StartCoroutine(HitchLoop(cls, kinds, slot, run, times));
            return "hitch";
        }

        static IEnumerator HitchLoop(string cls, string kinds, int slot, int run, int times)
        {
            running = true;
            HitchLog = Begin(cls, 1, 11, kinds);
            yield return new WaitForSeconds(2f);
            if (!(Screen is BlockBattleScreen bs)) { HitchLog += " no fight"; running = false; yield break; }
            var f = bs.Fight;
            f.Enemy.MaxHp = f.Enemy.Hp = 4000;
            int played = 0, slow = 0, frames = 0;
            float worst = 0, t = 0;
            string where = "";
            while (played < times || t < 1.2f)
            {
                if (!f.Over) { f.Swing = 0; f.Cast = Math.Min(f.Cast, 1); }
                if (played < times && f.Ready)
                {
                    var row = RowOf(f);
                    row.Clear();
                    for (int i = 0; i < run; i++) row.Add(slot);
                    ActOn(bs, () => f.Play(0));
                    played++;
                    t = 0;
                }
                yield return null;
                frames++;
                t += Time.deltaTime;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                if (Time.unscaledDeltaTime > .05f)
                {
                    slow++;
                    where += $" [run {played} +{t:0.00}s: {Time.unscaledDeltaTime * 1000:0} ms]";
                }
            }
            HitchLog += $"; {(BlockLooks.Old ? "old" : "new")} looks: {played} runs of {run}, {frames} frames, longest {worst * 1000:0} ms, over 50 ms: {slow}{where}";
            running = false;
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
