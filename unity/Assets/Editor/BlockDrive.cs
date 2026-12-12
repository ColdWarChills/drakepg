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

        static IEnumerator RoadLoop(string stopAt, float speed)
        {
            running = true;
            Log = "";
            Time.timeScale = speed;
            float guard = 0;
            while (running && guard < 900)
            {
                guard += Time.unscaledDeltaTime;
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
