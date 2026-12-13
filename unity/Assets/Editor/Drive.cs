using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Play-mode helpers for a chat testing the game through the Unity MCP (execute_code), e.g.
    /// <c>Drakepg.EditorTools.Drive.NewGame("rogue", 2); Drakepg.EditorTools.Drive.Shot("C:/tmp/a.png", 0.5f);</c>
    /// They reach into screens by reflection, so nothing in the game exists only for tests.
    /// </summary>
    public static class Drive
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static GameScreen Screen => GameRoot.I != null ? GameRoot.I.Screen : null;

        /// <summary>A new hero at a chapter start (1: the prologue road, 2+: in town with fitting level and gear).</summary>
        public static string NewGame(string classId = "warrior", int chapter = 1, string name = "Tester")
        {
            PlayLog.MarkDriven();
            var p = Player.CreateNew(name, classId);
            var start = Db.Data.ChapterStarts.Find(s => s.Chapter == chapter);
            if (start != null && chapter > 1) DevTools.ApplyChapterStart(p, start);
            Features.MarkSkillsSeen(p, chapter == 1);
            var at = (chapter == 1 ? Db.Data.Start : Db.Data.TownStart).Clone();
            p.Data.Location = at.Clone();
            Session.Start(p, true);
            GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(at.RoomId, (float)at.X, (float)at.Y, chapter == 1)), 0);
            return $"{classId} Lv {p.Level} in {at.RoomId}";
        }

        /// <summary>Give the hero a fresh piece of gear and put it on (a weapon goes in the hand).</summary>
        public static string Wield(string itemId)
        {
            var p = Session.Player;
            var gear = p.MakeGear(itemId);
            p.Data.Gear.Add(gear);
            return p.Equip(gear.Uid) ? $"wielding {itemId}" : $"could not equip {itemId}";
        }

        static GameObject poseSheet;

        /// <summary>
        /// Line up the hero (`classId`'s look) holding `weaponId` in each of `poses` ("sword_wind,sword_step", "" for
        /// standing) across the current screen, to check a pose's hands. `hands` overrides a pose's right fist for the
        /// test (a fourth number 1: the left): "pose=x,y,angle;pose2=..." (1x px). Call again to redo; Close it with an empty pose list.
        /// </summary>
        public static string PoseSheet(string classId, string weaponId, string poses, string hands = "", string outfit = null)
        {
            if (poseSheet != null) Object.Destroy(poseSheet);
            if (string.IsNullOrEmpty(poses)) return "cleared";
            var look = Db.Class(classId).Look;
            if (outfit != null)
            {
                // In an armor's outfit, as Player.Look dresses the hero (same hands and poses, the outfit's art).
                look = look.Clone();
                var b = look.Bare[0];
                look.Bare = new List<BareLook> { new BareLook { Art = "char_hero_" + outfit, Hands = b.Hands, Poses = b.Poses } };
            }
            var bare = look.Bare[0];
            foreach (var part in hands.Split(';'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 || !bare.Poses.TryGetValue(kv[0], out var fists)) continue;
                var n = kv[1].Split(',');
                var c = System.Globalization.CultureInfo.InvariantCulture;
                // A fourth number picks the fist: 0 his right (the default), 1 his left.
                var list = fists.Fists();
                int i = n.Length > 3 ? int.Parse(n[3]) : 0;
                list[i].X = double.Parse(n[0], c);
                list[i].Y = double.Parse(n[1], c);
                list[i].Angle = double.Parse(n[2], c);
            }
            poseSheet = new GameObject("pose sheet");
            poseSheet.transform.SetParent(Screen.World, false);
            // A plain backdrop so the weapons read.
            var plate = new GameObject("plate").AddComponent<SpriteRenderer>();
            plate.transform.SetParent(poseSheet.transform, false);
            plate.sprite = Art.White;
            plate.color = new Color(0.9f, 0.88f, 0.83f);
            plate.sortingOrder = 29000;
            plate.transform.position = Design.World(Design.Width / 2, Design.Height / 2);
            plate.transform.localScale = new Vector3(Design.Width * 2, Design.Height * 2, 1);
            var names = poses.Split(',');
            var weapon = Db.Item(weaponId);
            for (int k = 0; k < names.Length; k++)
            {
                var x = (k + 0.5f) * Design.Width / names.Length;
                var fig = Figure.Create(poseSheet.transform, x, 560, look, 1, weapon);
                fig.Order = 30000;
                if (names[k] != "") fig.SetPose(names[k]);
            }
            return $"{names.Length} figures";
        }

        /// <summary>Go to a room (its middle, or x/y).</summary>
        public static void Room(string roomId, float x = 640, float y = -1)
        {
            PlayLog.MarkDriven();
            var r = Db.Room(roomId);
            GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(roomId, x, y >= 0 ? y : (float)((r.Walk[0] + r.Walk[1]) / 2))), 0);
        }

        /// <summary>Start a fight with a monster in a zone (back to `roomId` after).</summary>
        public static void Fight(string monsterId, string zoneId, string roomId, string elite = null, bool heroic = false)
        {
            PlayLog.MarkDriven();
            GameRoot.I.Go(new BattleScreen(new BattleSetup { MonsterId = monsterId, ZoneId = zoneId, RoomId = roomId, Elite = elite, Heroic = heroic, X = 640, Y = 600 }), 0);
        }

        /// <summary>Call a method of the current screen by name (private ones too), e.g. "ToggleInventory".</summary>
        public static object Call(string method, params object[] args) => Screen?.GetType().GetMethod(method, Any)?.Invoke(Screen, args);

        /// <summary>A field of the current screen.</summary>
        public static object Field(string name) => Screen?.GetType().GetField(name, Any)?.GetValue(Screen);

        /// <summary>Battle: press menu button `index` (0-5, like keys 1-6). False while a turn is playing.</summary>
        public static bool Press(int index)
        {
            if (!(Field("menuButtons") is IList buttons) || buttons.Count <= index) return false;
            var b = buttons[index];
            if (!(bool)b.GetType().GetField("Enabled").GetValue(b)) return false;
            ((System.Action)b.GetType().GetField("Run").GetValue(b))();
            return true;
        }

        /// <summary>
        /// Battle: press buttons at game times from now, e.g. "1@0.5 0@0.9 0@4" (Skills, its first skill, then the
        /// first button again 4 s in). Pairs with Record for clips of whole turns.
        /// </summary>
        public static void Presses(string steps) => GameRoot.I.StartCoroutine(PressLoop(steps));

        static IEnumerator PressLoop(string steps)
        {
            float now = 0;
            foreach (var step in steps.Split(' '))
            {
                var parts = step.Split('@');
                if (parts.Length != 2) continue;
                var at = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                if (at > now) yield return new WaitForSeconds(at - now);
                now = Mathf.Max(now, at);
                Press(int.Parse(parts[0]));
            }
        }

        /// <summary>Battle: keep attacking until the fight is over (then the result screen shows).</summary>
        public static void AutoFight() => GameRoot.I.StartCoroutine(AutoFightLoop());

        static IEnumerator AutoFightLoop()
        {
            for (int i = 0; i < 400 && Screen is BattleScreen; i++)
            {
                Press(0);
                yield return new WaitForSeconds(0.2f);
            }
        }

        /// <summary>
        /// Battle: fight `fights` times (attacking only) at battle speed `speed` and log how long each took in real
        /// seconds, from the first press to the result screen. For checking how fast farming feels.
        /// </summary>
        public static void TimeFights(string monsterId, string zoneId, string roomId, int fights = 3, int speed = 1) =>
            GameRoot.I.StartCoroutine(TimeFightsLoop(monsterId, zoneId, roomId, fights, speed));

        static IEnumerator TimeFightsLoop(string monsterId, string zoneId, string roomId, int fights, int speed)
        {
            Saves.BattleSpeed = speed;
            var times = new List<string>();
            for (int n = 0; n < fights; n++)
            {
                Session.Player.Data.Hp = Session.Player.MaxHp;
                Fight(monsterId, zoneId, roomId);
                while (!(Screen is BattleScreen)) yield return null;
                while (Screen is BattleScreen && !Press(0)) yield return null;
                var t0 = Time.realtimeSinceStartup;
                var turns = 1;
                var slow = false;
                while (Screen is BattleScreen)
                {
                    if (Press(0)) turns++;
                    // Fx.SlowMo's 0.3x: the finishing blow's slow motion.
                    slow |= Mathf.Abs(Anim.TimeScale - 0.3f) < 0.01f;
                    yield return null;
                }
                times.Add($"{Time.realtimeSinceStartup - t0:0.0}s/{turns}t{(slow ? " slow-mo" : "")}");
            }
            Debug.Log($"drakepg: {monsterId} at x{speed}: {string.Join(", ", times)}");
        }

        /// <summary>
        /// Battle: press button `press` and trace the hero's face against the chest (px across, the bend's head lag and
        /// hair drag) every 1/60 s of game time for `seconds`. Logs how far it travels and how often it turns back: a
        /// head that bounces turns back many times.
        /// </summary>
        public static void HeadTrace(int press = 0, float seconds = 2.5f) => GameRoot.I.StartCoroutine(HeadTraceLoop(press, seconds));

        static IEnumerator HeadTraceLoop(int press, float seconds)
        {
            var hero = Field("hero");
            var bend = (hero?.GetType().GetField("Fig").GetValue(hero) as Figure)?.Bend;
            if (bend == null) yield break;
            var h = (float)typeof(Bend).GetField("height", Any).GetValue(bend);
            Time.captureFramerate = 60;
            Press(press);
            var xs = new List<float>();
            var ys = new List<float>();
            var drags = new List<float>();
            var lags = new List<float>();
            float Spring(string name) { var sp = typeof(Bend).GetField(name, Any).GetValue(bend); return (float)sp.GetType().GetField("X").GetValue(sp); }
            float Value(string name) => (float)typeof(Bend).GetField(name, Any).GetValue(bend);
            for (int i = 0; i < seconds * 60; i++)
            {
                yield return null;
                // The two springs that can wobble: the loose parts' drag (px) and the head's lag behind the body's tilt (degrees).
                drags.Add(Spring("dragX") * Design.PixelsPerUnit);
                lags.Add(Spring("head") - (Value("shift") * 0.5f + Spring("lean")));
                var face = bend.At(new Vector2(0, h * 0.92f), out _);
                var chest = bend.At(new Vector2(0, h * 0.68f), out _);
                xs.Add((face.x - chest.x) * Design.PixelsPerUnit);
                ys.Add((face.y - chest.y) * Design.PixelsPerUnit);
            }
            Time.captureFramerate = 0;
            Debug.Log($"drakepg: head trace {xs.Count} frames: across {Wobble(xs)}; up-down {Wobble(ys)}; drag {Wobble(drags)}; head lag (deg) {Wobble(lags)}");
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.temporaryCachePath, "head_trace.txt"),
                string.Join("\n", xs.ConvertAll(x => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))));
        }

        /// <summary>A trace's range, distance travelled and how many times it turned back (moves under 0.05 px ignored).</summary>
        static string Wobble(List<float> xs)
        {
            float path = 0, min = float.MaxValue, max = float.MinValue;
            int turns = 0, dir = 0;
            for (int i = 1; i < xs.Count; i++)
            {
                var d = xs[i] - xs[i - 1];
                path += Mathf.Abs(d);
                min = Mathf.Min(min, xs[i]);
                max = Mathf.Max(max, xs[i]);
                if (Mathf.Abs(d) < 0.05f) continue;
                var s = d > 0 ? 1 : -1;
                if (dir != 0 && s != dir) turns++;
                dir = s;
            }
            return $"range {min:0.0}..{max:0.0} px, travelled {path:0} px, turned back {turns} times";
        }

        /// <summary>Close the top menu as its X does (its close action runs: the fight menu's resume puts time back).</summary>
        public static void Close() => UiModal.Top?.CloseAsX();

        /// <summary>Close every open menu as their X does; stops after 20 in case a close opens another.</summary>
        static void CloseAll()
        {
            for (int i = 0; i < 20 && UiModal.OpenCount > 0; i++) Close();
        }

        /// <summary>Save a picture of the game (world and UI) after `delay` seconds.</summary>
        public static void Shot(string path, float delay = 0) => GameRoot.I.StartCoroutine(ShotLater(path, delay));

        static IEnumerator ShotLater(string path, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            GameRoot.I.Snapshot(path);
        }

        /// <summary>
        /// Save `frames` pictures `1/fps` s of game time apart (Time.captureFramerate, so slow captures don't skip motion),
        /// `width` px wide, as dir/f000.jpg...; then press battle button `press` (-1: none) `pressAt` s in.
        /// </summary>
        public static void Record(string dir, int frames, int fps = 20, int width = 1280, int press = -1, float pressAt = 0) =>
            GameRoot.I.StartCoroutine(RecordLoop(dir, frames, fps, width, press, pressAt));

        static IEnumerator RecordLoop(string dir, int frames, int fps, int width, int press, float pressAt)
        {
            System.IO.Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            var rt = new RenderTexture(width, width * 9 / 16, 0);
            var small = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            for (int i = 0; i < frames; i++)
            {
                if (press >= 0 && i == Mathf.RoundToInt(pressAt * fps)) Press(press);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                // the 1280x720 design area only (a game view that isn't 16:9 has bars around it), not squashed
                var (scale, offset) = DesignArea(tex.width, tex.height);
                Graphics.Blit(tex, rt, scale, offset);
                RenderTexture.active = rt;
                small.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                small.Apply();
                RenderTexture.active = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f{i:000}.jpg"), small.EncodeToJPG(92));
                Object.Destroy(tex);
            }
            Time.captureFramerate = 0;
            Object.Destroy(rt);
            Object.Destroy(small);
            Debug.Log($"drakepg: recorded {frames} frames to {dir}");
        }

        /// <summary>Where the design area sits in a screen picture w x h (fitted, centered): Blit's scale and offset.</summary>
        static (Vector2 scale, Vector2 offset) DesignArea(int w, int h)
        {
            var k = Mathf.Min(w / Design.Width, h / Design.Height);
            float aw = Design.Width * k / w, ah = Design.Height * k / h;
            return (new Vector2(aw, ah), new Vector2((1 - aw) / 2, (1 - ah) / 2));
        }

        /// <summary>
        /// Visit rooms in turn (space-separated ids) and save a picture of each as dir/&lt;room&gt;.png, `wait` s after
        /// arriving (open menus are closed first). Mark the rooms visited beforehand to skip their first-visit scenes.
        /// </summary>
        public static void Tour(string rooms, string dir, float wait = 1.6f) =>
            GameRoot.I.StartCoroutine(TourLoop(rooms.Split(' '), dir, wait));

        static IEnumerator TourLoop(string[] rooms, string dir, float wait)
        {
            System.IO.Directory.CreateDirectory(dir);
            foreach (var id in rooms)
            {
                if (string.IsNullOrEmpty(id)) continue;
                CloseAll();
                Room(id);
                yield return new WaitForSeconds(wait);
                for (int i = 0; i < 20 && UiModal.OpenCount > 0; i++)
                {
                    Close();
                    yield return new WaitForSeconds(0.4f);
                }
                GameRoot.I.Snapshot(System.IO.Path.Combine(dir, id + ".png"));
                yield return new WaitForSeconds(0.4f);
            }
            Debug.Log($"drakepg: tour done, {rooms.Length} rooms in {dir}");
        }

        /// <summary>
        /// Fight each "monster:zone:room" in turn at full HP, attacking until it ends; a picture 2.5 s in goes to
        /// dir/&lt;monster&gt;.png. Logs each outcome.
        /// </summary>
        public static void Battles(string spec, string dir) => GameRoot.I.StartCoroutine(BattleLoop(spec.Split(' '), dir));

        static IEnumerator BattleLoop(string[] fights, string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            var results = new List<string>();
            foreach (var f in fights)
            {
                var parts = f.Split(':');
                if (parts.Length != 3) continue;
                CloseAll();
                Session.Player.RestoreFull();
                Fight(parts[0], parts[1], parts[2]);
                yield return new WaitForSeconds(2.5f);
                GameRoot.I.Snapshot(System.IO.Path.Combine(dir, parts[0] + ".png"));
                yield return new WaitForSeconds(0.4f);
                string outcome = null;
                for (int i = 0; i < 600 && Screen is BattleScreen; i++)
                {
                    if (Field("battle") is Battle b) outcome = b.State;
                    Press(0);
                    yield return new WaitForSeconds(0.25f);
                }
                results.Add($"{parts[0]}={outcome}");
                yield return new WaitForSeconds(1.5f);
            }
            Debug.Log("drakepg: battles " + string.Join(", ", results));
        }

        // --- Playing as a player would: walking, talking, pressing buttons by their words ---

        /// <summary>Room: walk toward x/y, as a tap on the ground does (x 0 or 1280 walks through an open side exit).</summary>
        public static string WalkTo(float x, float y)
        {
            if (!(Screen is RoomScreen)) return "not in a room";
            var t = Screen.GetType();
            t.GetField("pendingNpc", Any).SetValue(Screen, null);
            t.GetField("moveTarget", Any).SetValue(Screen, (Vector2?)new Vector2(x, y));
            return $"walking to {x:0},{y:0}";
        }

        /// <summary>Room: tap a person by id (walks up to them and talks, as a tap on them does).</summary>
        public static string TalkTo(string npcId)
        {
            if (!(Screen is RoomScreen)) return "not in a room";
            var t = Screen.GetType();
            foreach (var npc in (IList)t.GetField("npcs", Any).GetValue(Screen))
            {
                var nt = npc.GetType();
                if (((NpcDef)nt.GetField("Def").GetValue(npc)).Id != npcId) continue;
                float nx = (float)nt.GetField("X").GetValue(npc), ny = (float)nt.GetField("Y").GetValue(npc);
                if ((bool)t.GetMethod("InTalkRange", Any).Invoke(Screen, new[] { npc }))
                {
                    t.GetMethod("Interact", Any).Invoke(Screen, new object[] { npc, false });
                    return "talking";
                }
                var player = t.GetField("player", Any).GetValue(Screen);
                var px = (float)player.GetType().GetField("X").GetValue(player);
                t.GetField("pendingNpc", Any).SetValue(Screen, npc);
                t.GetField("moveTarget", Any).SetValue(Screen, (Vector2?)new Vector2(nx + (px < nx ? -90 : 90), ny + 10));
                return "walking up to " + npcId;
            }
            return "no " + npcId + " here";
        }

        /// <summary>Room: turn a cutscene line or a "New!" card (Space).</summary>
        public static string Next()
        {
            if (!(Screen is RoomScreen)) return "not in a room";
            var t = Screen.GetType();
            if (t.GetField("cutscene", Any).GetValue(Screen) is object c)
            {
                ((System.Action)c.GetType().GetField("Next").GetValue(c))();
                return "cutscene next";
            }
            if (t.GetField("newsNext", Any)?.GetValue(Screen) is System.Action n)
            {
                n();
                return "news next";
            }
            return "nothing to turn";
        }

        static IEnumerable<UiButton> UiButtons()
        {
            var root = GameRoot.I?.DesignRoot;
            if (root == null) yield break;
            foreach (var b in root.Query<UiButton>().ToList())
                if (b.panel != null && b.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None) yield return b;
        }

        static string LabelOf(UiButton b) => (typeof(UiButton).GetField("label", Any).GetValue(b) as UnityEngine.UIElements.Label)?.text;
        static bool EnabledOf(UiButton b) => (bool)typeof(UiButton).GetField("enabled", Any).GetValue(b);

        /// <summary>Press an on-screen paper button by its words (result screens, dialogue, shop, boss prompt).</summary>
        public static bool Click(string label)
        {
            foreach (var b in UiButtons())
            {
                if (LabelOf(b) != label || !EnabledOf(b)) continue;
                ((System.Action)typeof(UiButton).GetField("onClick", Any).GetValue(b))?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>What is in the way: the screen, open menus, cutscene/news, every visible button (x: disabled), the battle menu.</summary>
        public static string Blockers()
        {
            var parts = new List<string> { State() };
            if (Screen is RoomScreen)
            {
                var t = Screen.GetType();
                if (t.GetField("cutscene", Any).GetValue(Screen) != null) parts.Add("cutscene");
                if (t.GetField("newsNext", Any)?.GetValue(Screen) != null) parts.Add("news");
            }
            var labels = new List<string>();
            foreach (var b in UiButtons()) labels.Add((EnabledOf(b) ? "" : "x:") + LabelOf(b));
            if (labels.Count > 0) parts.Add("buttons [" + string.Join("|", labels) + "]");
            if (Field("menuButtons") is IList menu && menu.Count > 0)
            {
                var m = new List<string>();
                foreach (var b in menu) m.Add(((bool)b.GetType().GetField("Enabled").GetValue(b) ? "" : "x:") + b.GetType().GetField("Label").GetValue(b));
                parts.Add("menu [" + string.Join("|", m) + "]");
            }
            return string.Join("  ", parts);
        }

        /// <summary>Battle: press the menu button with these words. False if it is not there or not enabled.</summary>
        public static bool PressLabel(string label)
        {
            if (!(Field("menuButtons") is IList buttons)) return false;
            foreach (var b in buttons)
            {
                var t = b.GetType();
                if ((string)t.GetField("Label").GetValue(b) != label || !(bool)t.GetField("Enabled").GetValue(b)) continue;
                ((System.Action)t.GetField("Run").GetValue(b))();
                return true;
            }
            return false;
        }

        /// <summary>Battle: open the tooltip of the monster-sheet badge that shows `word` (e.g. "Ring"), as a hover does.</summary>
        public static string HoverBadge(string word)
        {
            var root = GameRoot.I?.DesignRoot;
            foreach (var l in root.Query<UnityEngine.UIElements.Label>().ToList())
            {
                if (l.text != word || l.parent == null) continue;
                using (var e = UnityEngine.UIElements.PointerEnterEvent.GetPooled())
                {
                    e.target = l.parent;
                    l.parent.SendEvent(e);
                }
                return "hovered " + word;
            }
            return "no badge " + word;
        }

        static void Log(string path, string line) =>
            System.IO.File.AppendAllText(path, $"[{Time.realtimeSinceStartup:0.0}] {line}\n");

        /// <summary>
        /// Battle: play it out as a player would, through the menu buttons: finish the monster when one hit surely does,
        /// Defend a wind-up the guard survives; against a shown hit that would kill heal or drink if that outlasts it,
        /// else Defend if the guarded hit leaves him standing; heal or drink under 35%; the best damage skill, else Attack.
        /// Each turn is logged to `log`; a stall (no turn for 20 s) takes a picture and stops.
        /// </summary>
        public static void PlayBattle(string log) => GameRoot.I.StartCoroutine(PlayBattleLoop(log));

        static IEnumerator PlayBattleLoop(string log)
        {
            var last = Time.realtimeSinceStartup;
            Battle seen = null;
            while (Screen is BattleScreen)
            {
                if (Field("battle") is Battle b)
                {
                    if (seen != b)
                    {
                        seen = b;
                        Log(log, $"battle vs {b.Enemy.Def.Name} L{b.Enemy.Def.Level} ({b.Enemy.Hp}/{b.Enemy.MaxHp}); hero L{b.Player.Level} {b.Player.Hp}/{b.Player.MaxHp} HP {b.Player.Mp} MP; potions {Potions(b.Player)}; menu {Blockers()}");
                    }
                    // A sub-menu left open (Skills or Items): back to the main one.
                    if (!b.IsOver && Field("menuButtons") is IList mb && mb.Count > 0 && !HasLabel(mb, "Attack")) PressLabel("Back");
                    if (!b.IsOver && Ready())
                    {
                        var act = Decide(b);
                        var hp = b.Player.Hp;
                        var ok = true;
                        foreach (var step in act.Split('>')) ok &= PressLabel(step);
                        if (!ok) { PressLabel("Back"); PressLabel("Attack"); act += " (failed, attacked)"; }
                        Log(log, $"T{b.Turn} {act}  (hero {hp}/{b.Player.MaxHp}, foe {b.Enemy.Hp}/{b.Enemy.MaxHp}, next {b.Intent?.Name} {b.IntentDamage()})");
                        last = Time.realtimeSinceStartup;
                    }
                }
                if (Time.realtimeSinceStartup - last > 20)
                {
                    Log(log, "STALL in battle: " + Blockers());
                    GameRoot.I.Snapshot(log + ".stall.png");
                    yield break;
                }
                yield return new WaitForSeconds(0.15f);
            }
            var end = seen != null ? $"{seen.State}; hero {seen.Player.Hp}/{seen.Player.MaxHp}" : "no battle";
            yield return new WaitForSeconds(0.8f);
            Log(log, $"battle over: {end} -> {Blockers()}");
        }

        static bool HasLabel(IList buttons, string label)
        {
            foreach (var b in buttons) if ((string)b.GetType().GetField("Label").GetValue(b) == label) return true;
            return false;
        }

        // The main menu is up and enabled (Attack is there and pressable): the hero's turn.
        static bool Ready()
        {
            if (!(Field("menuButtons") is IList mb)) return false;
            foreach (var b in mb)
                if ((string)b.GetType().GetField("Label").GetValue(b) == "Attack" && (bool)b.GetType().GetField("Enabled").GetValue(b)) return true;
            return false;
        }

        static string Potions(Player p)
        {
            var parts = new List<string>();
            foreach (var e in p.Data.Inventory) if (Db.Item(e.ItemId).Type == "consumable") parts.Add($"{e.ItemId} x{e.Qty}");
            return parts.Count > 0 ? string.Join(", ", parts) : "none";
        }

        /// <summary>
        /// The least one press of this move deals if it lands (lowest roll, no crit), from the battle's own damage steps:
        /// power, defense, element (0 when it is resisted to nothing or absorbed), Blunt, the hero's bonuses, a shell.
        /// </summary>
        static double LeastHit(Battle b, string type, string element, double power, int hits, bool blunt)
        {
            var bt = typeof(Battle);
            const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
            var range = (IList<double>)bt.GetMethod("RollOf", Any).Invoke(b, new object[] { "player" });
            var raw = (range[0] + System.Math.Floor(Player.StatFor(b.Player.Stats, type) * Db.B.StatDamageScale)) * power;
            var armor = (double)bt.GetMethod("DefenseOf", Any).Invoke(b, new object[] { "enemy", type });
            var damage = (double)bt.GetMethod("Mitigate", S).Invoke(null, new object[] { raw, armor });
            var mult = 1 - (element != null ? b.ResistOf("enemy", element) / 100 : 0);
            if (mult <= 0) return 0;
            if (blunt) mult *= 1 + (b.Enemy.Def.WeakTo?.Blunt ?? 0) / 100;
            damage = (double)bt.GetMethod("ScaleHit", Any).Invoke(b, new object[] { "player", "enemy", damage, mult });
            var shell = b.Enemy.Def.Shell;
            if (shell != null && b.Shell > 0) damage *= 1 - shell.Reduction;
            return System.Math.Max(1, System.Math.Round(damage)) * hits;
        }

        static string Decide(Battle b)
        {
            var p = b.Player;
            var skills = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(p.CarriedSkills, s => b.CanUseSkill(s.Id)));
            var heal = skills.Find(s => s.Kind == "heal");
            var hpPct = p.Hp / p.MaxHp;
            ItemDef BestPotion()
            {
                ItemDef best = null;
                foreach (var e in p.Data.Inventory)
                {
                    var d = Db.Item(e.ItemId);
                    if (d.Type == "consumable" && d.Restore?.Hp > 0 && b.CanUseItem(d.Id) && (best == null || d.Restore.Hp > best.Restore.Hp)) best = d;
                }
                return best;
            }
            string Potion() => BestPotion() is ItemDef pot ? "Items>" + pot.Name : null;
            // One hit that ends the fight beats any guard: plain Attack first, then the cheapest damage skill that does it.
            if (LeastHit(b, p.WeaponDamageType, p.WeaponElement, 1, 1, false) >= b.Enemy.Hp) return "Attack";
            foreach (var s in skills)
            {
                if (s.Kind != "damage") continue;
                var type = s.DamageType == null || s.DamageType == "weapon" ? p.WeaponDamageType : s.DamageType;
                var element = s.Element == null || s.Element == "weapon" ? p.WeaponElement : s.Element;
                var power = s.Power * (b.Matched(s) ? 1 + Db.B.Books.Match : 1);
                if (LeastHit(b, type, element, power, s.Hits ?? 1, s.Blunt) >= b.Enemy.Hp) return "Skills>" + s.Name;
            }
            var shown = b.IntentDamage();
            // A wind-up, or a shown hit that would kill: heal or drink if that keeps the hero above it, Defend if the
            // guarded hit leaves the hero standing, else hit back (the guard would not save him).
            if (b.Charging != null || (shown.HasValue && shown.Value >= p.Hp))
            {
                var hit = shown ?? 0;
                // A wind-up is what Defend is for: brace when the guarded hit leaves him standing.
                if (b.Charging != null && hit * Db.B.DefendDamage < p.Hp) return "Defend";
                if (heal != null && p.Hp + System.Math.Round(p.MaxHp * heal.Power + p.Stats.Int) > hit && (b.Charging == null || hpPct < 0.6)) return "Skills>" + heal.Name;
                var pot = BestPotion();
                if (pot != null && shown.HasValue && System.Math.Min(p.MaxHp, p.Hp + pot.Restore.Hp.Value) > hit) return "Items>" + pot.Name;
                if (b.Charging != null || hit * Db.B.DefendDamage < p.Hp) return "Defend";
            }
            if (hpPct < 0.35)
            {
                if (heal != null) return "Skills>" + heal.Name;
                if (Potion() is string pot) return pot;
            }
            SkillDef pick = null;
            var bestValue = 1.05;
            foreach (var s in skills)
            {
                if (s.Kind != "damage") continue;
                var element = s.Element == null || s.Element == "weapon" ? p.WeaponElement : s.Element;
                var weak = b.Enemy.Def.WeakTo;
                var value = s.Power * (s.Hits ?? 1) * (element != null ? 1 - b.ResistOf("enemy", element) / 100 : 1) * (s.Blunt ? 1 + (weak?.Blunt ?? 0) / 100 : 1);
                if (value > bestValue) { pick = s; bestValue = value; }
            }
            return pick != null ? "Skills>" + pick.Name : "Attack";
        }

        /// <summary>What's on screen: the screen, open menus, the battle state.</summary>
        public static string State()
        {
            var s = Screen;
            var parts = new List<string> { s?.GetType().Name ?? "none", $"menus={UiModal.OpenCount}" };
            if (Field("battle") is Battle b) parts.Add($"battle {b.State} you {b.Player.Hp}/{b.Player.MaxHp} foe {b.Enemy.Hp}/{b.Enemy.MaxHp}");
            if (Session.HasPlayer) parts.Add($"{Session.Player.Name} Lv {Session.Player.Level} {Session.Player.Gold} g at {Session.Player.Data.Location?.RoomId}");
            return string.Join("  ", parts);
        }
    }
}
