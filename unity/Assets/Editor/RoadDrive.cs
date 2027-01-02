using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Plays the heroes' road in Play by itself and keeps pictures of it (2026-12-23), through the row's own press. His progress
    /// is never touched: it runs on an empty file and goes to the old climb's title at the end, before his file is there again.
    /// </summary>
    public static class RoadDrive
    {
        public static string Status = "Idle";
        static bool active;

        /// <summary>
        /// `hand`: 0 nobody, 1 the first piece at once, 2 waits for threes, 3 spends pairs, 4 keeps whoever breaks a ring for the moment it is gold,
        /// 5 keeps Stone for a crowd right before them. `every`: seconds between presses.
        /// `at`: the seconds at which a picture is taken; `moments`: also one of every hero's one, two and three, the
        /// giant. The end is always kept: "over" right after the last blow, "end" the board. `until`: stop there. `point`: rest the pointer on this place of the row. `real`: no
        /// pictures, real time, and Status says how long the frames took. `start`: what he has won before (null: the first day); it
        /// lives in a file of its own in `folder`. `number`: which fight of the road, from 0 (-1: the next one). `home`: how they come
        /// back to the town too, picture by picture (home.jpg), and the town after it. `then`: what is pressed once it is over, in lines as in Town ("keep found", "press road-found-take").
        /// </summary>
        public static string Run(string folder, int hand = 2, float every = .8f, int seed = 7, float[] at = null, bool moments = true, float until = 200,
            int point = -1, bool real = false, bool safe = false, int width = 1920, int height = 1080, RoadGains start = null, int number = -1, bool home = false, string[] then = null)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Loop(folder, hand, every, seed, at ?? new float[0], moments, until, point, real, safe, width, height, start, number, home, then));
            return Status;
        }

        /// <summary>
        /// The movement of one thing, picture by picture: `what` are names like "h6_0" (hero of mask 6 strikes by himself),
        /// "h1_3" (mask 1's three), "f4_Blow" (monster 4 strikes), "ring1" (its ring closes), "fall0_1" (monster 0 falls by mask 1, -1
        /// nobody's), "sent", "pop", a Toad's "lick" (its tongue goes out), "full", "burst", "spat" and "spilt", a Boar's "spiked", "bowl" and "shed", a Revenant's "wrong", a Lurker's "hoop" ("hoopquills": arrows stick in it), "swung10" (Frost's rod has the raccoons' coat on its hook; any kind), the Bogmother's
        /// "mother" (she tips over), "motherice" (ice on her while she is rocked) and "motherfalls" (felled on her back), the raccoons' coat "knock" (the lowest goes), "coatice", "timber" (all of them go over) and "steps" (the last one comes out by himself),
        /// "toss" (Stone's pan has five or more up in the air; "tossgiant": three or more over a giant), the hyena's face "face1", "face2", "face3", "faceround" (from the moment the poster flies;
        /// on a giant "facegiant", attacked from all sides "faceall"), "fooled" (one that stands takes its own for the hero), "fooledrun" (one that charges), "faceself" (it wears the face itself),
        /// his box "box1", "box2", "box3", "boxsprung" (from the moment it ducks), "passedon" (the face or the box goes on to the next ones), "creeps" (a big one that waits for its turn),
        /// the hare's own "leap1" to "leap4", "wakes" (from the moment another one's joined blocks wake him), "chase2" and "chase3" (he leaps for it), "leaphead" (he comes down on a giant's head), "planes", "littles",
        /// "bell1" to "bell3" (from the moment it has come down), "belltips", "bellhead",
        /// the mosquito's blocks "sting1" to "sting3", "straw1" to "straw3" and "swarm", "feast" (somebody has held at least five of them for him), "feasts" (by himself among those who cannot hit back),
        /// "stinggiant", "strawgiant", "swarmgiant", "itch", "sore" (a block of another one finds that spot), "slap", "treat" and "pours" (out of his belly to one of the others), "downs12" (he falls;
        /// any hero by his number),
        /// the llama's thread "knits1" to "knits3", "knits4" (his round one), "knitsgiant" (from the moment he ties them), "tugs1" to "tugs3" (another one's block pulls at it), "tugarrow" (one arrow of
        /// Ranger's), "tugs4" (at the great one), "tugsgiant" (a giant hangs on it), "alone" (only one does), "noses", "blinded", "bound", and his scarf "scarf1" to "scarf3", "drags1" to "drags3" (hand 6 ties
        /// them first and then presses the smallest block there is of another one's),
        /// the Mammoth's "inhale" (its ring begins), "sneeze" (over the three; hand 0), "sneezeown" (its head is knocked round; hand 4), "sneezewall" (the wall sends it back; hand 3 with a team without
        /// Ranger), "sneezefooled" (it wears or seeks the hyena's face) and "deflate" (only the air goes out; hand 1); number 10 = the mountain;
        /// what the raccoon brings "sack" (he comes into sight), "dropped" (he falls; with `step` 8 until its hero has it), and the three things out of it (hand 7 plays them as they are meant, first the
        /// one of the two, then the other): "slap1" to "slap3" (they slide off in their ice; "slaps7" = a big one of this kind does), "kindled" (Fire sets the plants alight), "burning" (they spit fire), "board" (it sticks to one), "boardstands" (its
        /// wearer has fallen), "darted1" to "darted3" (the first arrow of a block is in it), "boardoff" (it goes unused). Each comes once as a sheet of 5 by 4 small pictures,
        /// one every `step` frames, cut to `cut` (px of the 1280 by 720 view; with an x below 0 the cut stands round the one it is about); `wide` 640 or more: 3 by 3 pictures so wide.
        /// </summary>
        public static string Strips(string folder, string[] what, int step = 2, int hand = 2, float every = .8f, int seed = 7, float until = 200, Rect? cut = null, int number = 0, RoadGains start = null, int wide = 480)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(StripLoop(folder, new List<string>(what), step, hand, every, seed, until, cut ?? new Rect(40, 130, 880, 495), number, start, wide));
            return Status;
        }

        /// <summary>
        /// The city, a few pictures a state, no fight played: "first" (never fought), "after" (a lost fight brought paper), "given" (a press
        /// on Stone leads to his page), "opened" (a won fight opened the next), "later" (the third fight won), "poor", "giant" (the first giant is next), "fen"
        /// (he is down), "all", "last", "over", "tree", "shop", "earlier" (the pages), "menu", "settings", "go" (they set off).
        /// </summary>
        public static string Rests(string folder, params string[] which)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(RestLoop(folder, which.Length > 0 ? which : new[] { "first", "after", "given", "opened", "later", "poor", "giant", "fen", "all", "last", "over", "tree", "shop", "earlier", "menu", "settings", "go" }));
            return Status;
        }

        static IEnumerator RestLoop(string folder, string[] which)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate, made = 0;
            var rt = new RenderTexture(1920, 1080, 0);
            var buffer = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            try
            {
                string file = Path.Combine(folder, "progress.json");
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Time.captureFramerate = 60;
                foreach (string name in which)
                {
                    Won(folder, name == "first" ? null : name == "after" || name == "given" ? Has(58, 1, 0, .6, 0, 0, 0) : name == "opened" ? Has(97, 4, 1, 0, 1, 1, 0) : name == "later" ? Has(96, 7, 3, .4, 2, 3, 2)
                        : name == "poor" ? Has(11, 2, 0, .8, 0, 1, 0) : name == "giant" ? Has(64, 9, 4, .45, 2, 3, 2) : name == "fen" ? Has(130, 11, 5, 0, 3, 3, 3) : name == "all" ? Has(240, 30, 10, 0, 6, 7, 6) : name == "over" ? Has(96, 7, 3, .4, 2, 3, 0) : name == "tree" || name == "shop" ? Has(96, 7, 3, .4, 2, 3, 2)
                        : name == "earlier" ? Has(130, 20, 9, .3, 5, 5, 5) : name == "last" ? Has(320, 24, 10, 0, 5, 6, 5) : Has(38, 3, 0, .4, 1, 1, 0));
                    UnityEngine.Random.InitState(7);
                    RoadTown.Brought = name == "after" ? 58 : name == "opened" ? 61 : name == "last" ? 170 : 0;
                    RoadTown.Opened = name == "opened" ? 1 : name == "fen" ? 5 : name == "last" ? 10 : -1;
                    RoadTown.Named = name != "first";
                    var s = new RoadTown();
                    GameRoot.I.Go(s, 0);
                    while (GameRoot.I.Screen != s) yield return wait;
                    int frame = 0;
                    IEnumerator Until(int f) { while (frame < f) { frame++; yield return wait; } }
                    void Keep(string to) { File.WriteAllBytes(Path.Combine(folder, to + ".jpg"), Grab(rt, buffer)); made++; Status = $"rests: {made}, {to}"; }
                    if (name == "after" || name == "opened" || name == "last") foreach (int i in new[] { 30, 60, 90, 120 }) { yield return Until(i); Keep($"{name}_{i:000}"); }
                    yield return Until(150);
                    if (name == "given") Press(s, "road-hero-6");
                    if (name == "menu" || name == "settings") Press(s, "road-menu");
                    if (name == "settings") { yield return Until(156); Press(s, "road-settings"); }
                    if (name == "go") Press(s, "road-go");
                    if (name == "earlier") Press(s, "road-earlier");
                    // The pointer on a mask; and the pages.
                    if (name == "over") Point(s, "road-hero-1");
                    if (name == "tree") Press(s, "road-tree");
                    if (name == "shop") Press(s, "road-shop");
                    int[] at = name == "given" ? new[] { 162, 176, 186, 194, 204, 240 } : name == "go" ? new[] { 156, 164, 174, 190 } : new[] { 175 };
                    for (int i = 0; i < at.Length; i++) { yield return Until(at[i]); Keep(at.Length > 1 ? $"{name}_{at[i] - 150:000}" : name); }
                    if (name == "go") for (int i = 0; i < 90 && !(GameRoot.I.Screen is RoadScreen); i++) yield return wait;
                }
                Status = $"Done rests: {made}";
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>The town and the heroes' screen as he would use them, step by step, with pictures: `start` is what is won, `brought` what the last fight brought. A line of
        /// `script` is "wait 60" (frames), "press road-hero-6", "right" (the right mouse button), "point road-block-3", "off road-block-3", "key Space" (the keyboard), "keep name" (a picture), "where" (a line in
        /// where.txt: which page is open and what stands on "Back"), or
        /// "strip name 4 20" (a sheet of 20 small pictures, one every 4 frames; "strip name 4 20 0 100 640 360" only this part). "title" as the first line: the
        /// game has just been started, its name stands there. A change of the three is made on the heroes' page: road-swap-0 to 2 (one of the three) or road-join-[kind] (one at home), then
        /// road-stay-[kind] for who answers, road-stay-self or road-leave for nobody; after road-take-[kind] in the town and road-team on a hero's own page it is asked there at once. A page takes no press for half a second.</summary>
        public static string Town(string folder, RoadGains start, int brought, params string[] script)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(TownLoop(folder, start, brought, script));
            return Status;
        }

        static IEnumerator TownLoop(string folder, RoadGains start, int brought, string[] script)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate;
            var wait = new WaitForEndOfFrame();
            try
            {
                string file = Path.Combine(folder, "progress.json");
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Time.captureFramerate = 60;
                Won(folder, start);
                UnityEngine.Random.InitState(7);
                RoadTown.Brought = brought;
                RoadTown.Opened = -1;
                RoadTown.Named = script.Length == 0 || script[0] != "title";
                var s = new RoadTown();
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                var slow = new List<string>();
                // (Gone through by hand: what goes wrong in there ends this one too, and his own files are his again.)
                var plays = Plays(folder, script, slow);
                while (plays.MoveNext()) yield return plays.Current;
                Status = $"Done town: {script.Length}, {(slow.Count == 0 ? "" : "longest frames: " + string.Join(", ", slow) + ", ")}on disk {JsonUtility.ToJson(RoadStore.Gains)}";
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
            }
        }

        /// <summary>The lines of a script, one after the other (Town says which there are), on whatever screen is open. `slow`: what took long.</summary>
        static IEnumerator Plays(string folder, string[] script, List<string> slow)
        {
            const int w = 480, h = 270, across = 5;
            var rt = new RenderTexture(1920, 1080, 0);
            var buffer = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var half = new RenderTexture(w, h, 0);
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            try
            {
                foreach (string line in script)
                {
                    var word = line.Split(' ');
                    Status = $"town: {line}";
                    float last = Time.realtimeSinceStartup, most = 0;
                    if (word[0] == "wait")
                        for (int i = int.Parse(word[1]); i > 0; i--)
                        {
                            yield return wait;
                            most = Mathf.Max(most, Time.realtimeSinceStartup - last);
                            last = Time.realtimeSinceStartup;
                        }
                    else if (word[0] == "press") { Press(GameRoot.I.Screen, word[1]); yield return wait; }
                    else if (word[0] == "right") { Press(GameRoot.I.Screen, "road-ground", 1); yield return wait; }
                    else if (word[0] == "where") File.AppendAllText(Path.Combine(folder, "where.txt"), Where() + "\n");
                    else if (word[0] == "key") { Key(word[1], true); yield return wait; Key(word[1], false); yield return wait; }
                    else if (word[0] == "point") { Point(GameRoot.I.Screen, word[1]); yield return wait; }
                    else if (word[0] == "off") { Leave(GameRoot.I.Screen, word[1]); yield return wait; }
                    else if (word[0] == "keep") { yield return wait; File.WriteAllBytes(Path.Combine(folder, word[1] + ".jpg"), Grab(rt, buffer)); }
                    else if (word[0] == "strip")
                    {
                        int step = int.Parse(word[2]), n = int.Parse(word[3]), down = (n + across - 1) / across;
                        var cut = word.Length < 8 ? new Rect(0, 0, Design.Width, Design.Height) : new Rect(float.Parse(word[4]), float.Parse(word[5]), float.Parse(word[6]), float.Parse(word[7]));
                        var sheet = new Texture2D(w * across, h * down, TextureFormat.RGB24, false);
                        for (int i = 0; i < n; i++)
                        {
                            for (int f = 0; f < step; f++) yield return wait;
                            Shrink(half, small, cut);
                            sheet.SetPixels32(i % across * w, (down - 1 - i / across) * h, w, h, small.GetPixels32());
                        }
                        sheet.Apply();
                        File.WriteAllBytes(Path.Combine(folder, word[1] + ".jpg"), sheet.EncodeToJPG(88));
                        Object.Destroy(sheet);
                    }
                    if (word[0] != "wait") most = Time.realtimeSinceStartup - last;
                    if (most > .025f && word[0] != "keep" && word[0] != "strip") slow.Add($"{line} {most * 1000:0} ms");
                }
            }
            finally
            {
                foreach (var o in new Object[] { rt, buffer, half, small }) Object.Destroy(o);
            }
        }

        /// <summary>This part of the picture, on the small one.</summary>
        internal static void Shrink(RenderTexture rt, Texture2D small, Rect cut)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
            var scale = new Vector2(cut.width * k / tex.width, cut.height * k / tex.height);
            var from = new Vector2(.5f + (cut.x - Design.Width * .5f) * k / tex.width, .5f + (Design.Height * .5f - cut.yMax) * k / tex.height);
            var old = RenderTexture.active;
            Graphics.Blit(tex, rt, scale, from);
            Object.Destroy(tex);
            RenderTexture.active = rt;
            small.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
            RenderTexture.active = old;
        }

        /// <summary>What he may have won: paper, fights fought, how many of the road are won, how far the next one came, the levels of the three.</summary>
        public static RoadGains Has(int paper, int fights, int won, double best, int bow, int fire, int stone)
        {
            var g = new RoadGains { Paper = paper, Fights = fights, Won = won, Best = best };
            g.Steps[0] = bow; g.Steps[1] = fire; g.Steps[6] = stone;
            return g;
        }

        /// <summary>The thing with this name; of two the one on top: a page over the heroes' screen has a "Back" of its own.</summary>
        static UnityEngine.UIElements.VisualElement Thing(GameScreen s, string name) => UnityEngine.UIElements.UQueryExtensions.Query(s.Root, name).Last();

        /// <summary>The pointer comes onto the thing with this name.</summary>
        static void Point(GameScreen s, string name)
        {
            var e = Thing(s, name);
            if (e == null) { Debug.LogWarning("RoadDrive: nothing is called " + name); return; }
            using (var on = UnityEngine.UIElements.PointerEnterEvent.GetPooled()) { on.target = e; e.SendEvent(on); }
        }

        static void Leave(GameScreen s, string name)
        {
            var e = Thing(s, name);
            if (e == null) return;
            using (var off = UnityEngine.UIElements.PointerLeaveEvent.GetPooled()) { off.target = e; e.SendEvent(off); }
        }

        /// <summary>The page that is open now, and what stands on its "Back" ("none": there is no such button to be seen).</summary>
        static string Where()
        {
            var s = GameRoot.I.Screen;
            object Of(string field) => s.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(s);
            string at = s is RoadHeroes ? "his page " + Drakepg.Rules.ClimbBook.MaskNames[(int)Of("about")] : s is RoadTown ? Of("page")?.GetType().Name ?? "town" : s.GetType().Name;
            var choice = Of("choice") as UnityEngine.UIElements.VisualElement;
            var back = choice != null ? UnityEngine.UIElements.UQueryExtensions.Q(choice, "road-leave") : Thing(s, "road-return");
            bool seen = back != null && back.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None;
            string words = "none";
            if (seen) words = string.Join(" ", UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Label>(back).ToList().ConvertAll(l => l.text));
            return $"{at}{(choice != null ? ", the choice" : "")}{(Of("menu") != null ? ", the menu" : "")} | {words}";
        }

        /// <summary>A press on the thing with this name, as the mouse would do it. `button`: 1 is the right one.</summary>
        static void Press(GameScreen s, string name, int button = 0)
        {
            var e = Thing(s, name);
            if (e == null) { Debug.LogWarning("RoadDrive: nothing is called " + name); return; }
            var how = new Event { type = EventType.MouseDown, button = button, mousePosition = e.worldBound.center };
            using (var down = UnityEngine.UIElements.PointerDownEvent.GetPooled(how)) { down.target = e; e.SendEvent(down); }
        }

        /// <summary>A key of the keyboard, as if somebody pressed it ("Space", "Enter", "Escape", "M").</summary>
        static void Key(string name, bool down)
        {
            var board = UnityEngine.InputSystem.Keyboard.current;
            if (board == null) { Debug.LogWarning("RoadDrive: no keyboard"); return; }
            var key = (UnityEngine.InputSystem.Key)Enum.Parse(typeof(UnityEngine.InputSystem.Key), name);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, down ? new UnityEngine.InputSystem.LowLevel.KeyboardState(key) : new UnityEngine.InputSystem.LowLevel.KeyboardState());
        }

        static IEnumerator StripLoop(string folder, List<string> what, int step, int hand, float every, int seed, float until, Rect cut, int number, RoadGains start, int wide)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate;
            int w = wide, h = wide * 9 / 16, across = wide < 640 ? 5 : 3, down = wide < 640 ? 4 : 3;
            var rt = new RenderTexture(w, h, 0);
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            string file = Path.Combine(folder, "progress.json"), now = null;
            var made = new List<string>();
            Texture2D sheet = null;
            int count = 0, tick = 0;
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Won(folder, start, number);
                Time.captureFramerate = 60;
                UnityEngine.Random.InitState(seed);
                var s = new RoadScreen(number, seed);
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                var f = s.Fight;
                float next = 1.2f;
                int sent = 0, bursts = 0, bowled = 0, woken = 0, slapped = 0, flurry = 0, thread = -1, laid = 0, scarfed = 0, dragged = 0, boards = 0;
                double shared = 0;
                RoadUnit about = null;
                Vector2? place = null;
                var from = cut.x < 0 ? new Rect(400, 210, cut.width, cut.height) : cut;
                var last = new Dictionary<int, RoadAct>();
                var fed = new Dictionary<int, int>();
                var crowd = new List<RoadUnit>();
                while (f.Time < until && what.Count + (now != null ? 1 : 0) > 0)
                {
                    yield return wait;
                    if (GameRoot.I.Screen != s || s.Over && now == null) break;
                    if (!s.Over && f.Time >= next)
                    {
                        int i = Choose(f, hand);
                        if (i >= 0) { s.Row.PressPlace(i); next = (float)f.Time + every; }
                    }
                    if (now == null)
                    {
                        foreach (var u in f.Heroes)
                        {
                            last.TryGetValue(u.Id, out var was);
                            if (u.Down) Start("downs" + u.Kind);
                            if (u.Doing != RoadAct.None && (was == RoadAct.None || was != u.Doing)) Start($"h{u.Kind}_{(u.Doing == RoadAct.Skill ? u.Size : 0)}");
                            last[u.Id] = u.Doing;
                        }
                        foreach (var u in f.Foes)
                        {
                            if (u.Creeps)
                            {
                                var stands = u.InRing ? RoadStage.At(u.Gx, u.Gz) : new Vector2((float)u.X, RoadStage.Y(u.Lane));
                                float x = s.Stage.Hud(stands.x, stands.y).x;
                                if (x > 60 && x < 1220) Start("creeps", u);
                            }
                            if (!s.Stage.Sees((float)u.X, -60)) continue;
                            last.TryGetValue(u.Id, out var was);
                            if (u.Doing != RoadAct.None && was != u.Doing) Start((u.Big ? "ring" : "f") + u.Kind + (u.Big ? "" : "_" + u.Doing));
                            if (u.Down && was != (RoadAct)99) { Start("fall" + u.Kind + "_" + (s.LastBy.TryGetValue(u.Id, out int by) ? by : -1)); }
                            last[u.Id] = u.Down ? (RoadAct)99 : u.Doing;
                            if (f.Bowled > bowled) { bowled = f.Bowled; Start("bowl"); }
                            if (f.Sent > sent) { sent = f.Sent; Start("sent"); }
                            fed.TryGetValue(u.Id, out int had);
                            if (u.Of.Spikes > 0)
                            {
                                if (had == 0 && u.Spiked > 0) Start("spiked");
                                else if (had > 0 && u.Spiked == 0) Start("shed");
                                fed[u.Id] = u.Spiked;
                            }
                            if (u.Wrong > 0) Start("wrong", u);
                            if (u.Of.Sneezes)
                            {
                                bool draws = u.Big && !u.Struck;
                                if (u.Wrong > 0) Start("sneezeown", u);
                                else if (u.Fooled > 0) Start("sneezefooled", u);
                                else if (u.Rolls > 0) Start("sneezewall", u);
                                else if (draws && u.Gather > .86) Start("sneeze", u);
                                else if (draws) Start("inhale", u);
                                else if (had > 0 && !u.Struck && !u.Down) Start("deflate", u);
                                fed[u.Id] = draws ? 1 : 0;
                            }
                            if (u.Hoop) Start("hoop", u);
                            if (u.Hoop && u.Quills > 0) Start("hoopquills", u);
                            if (u.Swung) Start("swung" + u.Kind, u);
                            if (u.Of.Tips > 0)
                            {
                                // (Weak from here on: the next that hits her is her end.)
                                if (u.OnBack > 0 && u.Lain > .9 && now == null && what.Contains("motherfalls")) { u.Hp = Math.Min(u.Hp, 1); Start("motherfalls", u); }
                                if (u.OnBack > 0 && u.Ice > 0 && u.Lain > .9) Start("motherice", u);
                                if (u.OnBack > 0) Start("mother", u);
                            }
                            if (u.Of.Coat > 0)
                            {
                                if (u.Ice > 0 && !u.Down) Start("coatice", u);
                                if (had > u.Stack && !u.Down) Start("knock", u);
                                if (u.Topples > 0) Start("timber", u);
                                else if (had == 2 && u.Down) Start("steps", u);
                                fed[u.Id] = u.Stack;
                            }
                            if (u.Of.Gulps <= 0) continue;
                            if (f.Bursts > bursts) { bursts = f.Bursts; Start("burst"); }
                            else if (had > 0 && u.Belly == 0) Start(u.Down ? "spilt" : "spat");
                            if (u.Crammed && had < u.Belly) Start("full");
                            fed[u.Id] = u.Belly;
                        }
                        if (f.Tongues.Count > 0) Start("lick");
                        // Frost right after the hare's stamp, whatever lies in the row: whoever is as flat as paper comes into the ice, or onto the line of his rod.
                        if (what.Contains("flatice") || what.Contains("flatline"))
                        {
                            var flat = f.Foes.Find(u => u.Flat > .6 && !u.Down && s.Stage.Sees((float)u.X, -60));
                            var cold = f.Heroes.Find(u => u.Kind == RoadKits.Frost.Kind && !u.Down);
                            if (flat != null && cold != null && f.Row.Count > 0)
                            {
                                f.Row[0].Seat = cold.Seat;
                                f.Row[0].Round = false;
                                s.Row.PressPlace(0);
                                Start(cold.Arm == 1 ? "flatline" : "flatice", flat);
                            }
                        }
                        foreach (var u in f.Heroes)
                        {
                            if (u.Kind != RoadFight.Hare) continue;
                            var l = u.Leap;
                            if (f.Woken > woken) { woken = f.Woken; Start("wakes"); }
                            if (l == null || l.Home || l.Landed) continue;
                            var spot = RoadStage.At(l.X1, l.Z1);
                            if (f.HeadUnder(l) != null) Start("leaphead", null, spot);
                            Start((l.By < 0 ? "leap" : "chase") + l.Size, null, spot);
                        }
                        if (f.Littles.Count > 0) Start("littles", null, RoadStage.At(f.Littles[0].X1, f.Littles[0].Z1));
                        if (f.Heroes.Find(o => o.Kind == RoadFight.Mosquito) is RoadUnit stings)
                        {
                            if (f.Slapped > slapped) { slapped = f.Slapped; Start("slap", f.Foes.Find(o => o.Reels > 0)); }
                            if (f.Shared > shared) { shared = f.Shared; Start("pours"); }
                            if (f.Foes.Exists(o => o.Itches > 0)) Start(f.Foes.Exists(o => o.Itches > 0 && o.Ice > 0) ? "sore" : "itch", f.Foes.Find(o => o.Itches > 0));
                            if (f.Flurries.Count > 0 && f.Flurries[f.Flurries.Count - 1] is RoadFlurry goes && goes.Id != flurry)
                            {
                                flurry = goes.Id;
                                if (f.Treat > 0 && goes.Size > 1 && !goes.Swarm && stings.Fork == 2) Start("treat");
                                if (goes.Next != null && goes.Next.Of.Boss) Start(goes.Swarm ? "swarmgiant" : goes.Straw ? "strawgiant" : "stinggiant", goes.Next);
                                if (goes.Many - RoadFight.Pricks(goes.Size, stings.Arm) >= 5 && !goes.Swarm) Start("feast", goes.Next);
                                Start(goes.Swarm ? "swarm" : (goes.Straw ? "straw" : "sting") + goes.Size, goes.Next);
                            }
                            if (stings.Doing == RoadAct.Blow && f.Foes.FindAll(RoadFight.Helpless).Count > 4) Start("feasts");
                        }
                        if (f.Heroes.Exists(o => o.Kind == RoadFight.Llama))
                        {
                            if (f.Thread is RoadThread t)
                            {
                                bool giant = t.On.Exists(o => o.Of.Boss);
                                if (t.Pulled >= 0 && t.Pulled < .03 && t.PulledBy >= 0)
                                {
                                    var by = f.Heroes[t.PulledBy];
                                    if (t.On.Count == 1) Start("alone", t.On[0]);
                                    if (by.Kind == 0 && by.Size == 1) Start("tugarrow");
                                    if (giant) Start("tugsgiant");
                                    Start("tugs" + (t.Great > 0 ? 4 : by.Size));
                                }
                                if (t.Id != thread || t.Hats > laid)
                                {
                                    (thread, laid) = (t.Id, t.Hats);
                                    if (giant) Start("knitsgiant");
                                    Start("knits" + (t.Great > 0 ? 4 : t.Size));
                                }
                            }
                            if (f.Foes.Exists(o => o.Nose)) Start("noses", f.Foes.Find(o => o.Nose));
                            if (f.Foes.Exists(o => o.Blind > 0)) Start("blinded");
                            if (f.Foes.Exists(o => o.Bound > 0)) Start("bound", f.Foes.Find(o => o.Bound > 0));
                            int scarf = f.Scarf?.Size ?? 0;
                            if (scarf > scarfed) Start("scarf" + scarf);
                            if (f.Dragged > dragged) Start("drags" + Math.Max(1, scarfed));
                            (scarfed, dragged) = (scarf, f.Dragged);
                        }
                        // What the raccoon has in his sack, and what the three things out of it do.
                        if (f.Foes.Find(o => o.Sack && !o.Down) is RoadUnit thief)
                        {
                            var at = s.Stage.Hud(RoadStage.At(thief.Gx, thief.Gz).x, RoadStage.At(thief.Gx, thief.Gz).y);
                            if (at.x > 90 && at.x < 1180) Start("sack", thief);
                        }
                        if (f.Found != null) Start("dropped", f.Foes.Find(o => o.Sack));
                        if (f.Foes.Find(o => o.Puck) is RoadUnit puck) Start("slap" + Math.Max(1, f.Heroes.Find(o => o.Kind == RoadKits.Stone.Kind)?.Size ?? 1), null, RoadStage.At(puck.Gx, puck.Gz));
                        if (f.Foes.Find(o => o.Puck && o.Of.HeavyEvery > 0) is RoadUnit heavy) Start("slaps" + heavy.Kind, heavy);
                        foreach (var plant in f.Flowers)
                        {
                            if (!plant.Lit) continue;
                            if (plant.Left > plant.Of - .05) Start("kindled", null, RoadStage.At(plant.X + 190, plant.Z));
                            else if (plant.Left < plant.Of - 1) Start("burning", null, RoadStage.At(plant.X + 190, plant.Z));
                        }
                        foreach (var t in f.Boards)
                        {
                            var spot = RoadStage.At(t.X, t.Z);
                            if (t.T < .05) Start("board", null, spot);
                            if (t.On == 0) Start("boardstands", null, spot);
                            if (t.Struck > 0) Start("darted" + Math.Max(1, f.Heroes.Find(o => o.Kind == 0)?.Size ?? 1), null, spot);
                            place = now != null ? place : spot;
                        }
                        if (f.Boards.Count < boards && place != null) Start("boardoff", null, place);
                        boards = f.Boards.Count;
                        foreach (var b in f.Bells)
                        {
                            var spot = RoadStage.At(b.X, b.Z);
                            if (b.On > 0) Start("bellhead", null, spot);
                            if (b.T < .1 && b.Under.Count > 0) Start("bell" + b.Size, null, spot);
                            if (b.T > b.Time - .1 && b.Under.Count > 0) Start("belltips", null, spot);
                        }
                        foreach (var u in f.Foes)
                        {
                            if (u.Fooled <= 0 || u.Down) continue;
                            Start(u.RunsBack ? "fooledrun" : u.Faced > 0 ? "faceself" : "fooled", u);
                        }
                        foreach (var shot in f.Shots)
                        {
                            if (shot.Look == RoadLook.Plane) Start("planes", null, RoadStage.At(shot.X0, shot.Z0));
                            if (shot.Look != RoadLook.Face && shot.Look != RoadLook.Box || shot.Wait > 0) continue;
                            // (One of a press on its way: whoever stands where it goes.)
                            RoadUnit whom = null;
                            double best = 1e9;
                            foreach (var u in f.Foes)
                            {
                                double way = System.Math.Abs(u.Gx - shot.X1) + System.Math.Abs(u.Gz - shot.Z1);
                                if (!u.Down && way < best) { best = way; whom = u; }
                            }
                            var to = RoadStage.At(shot.X1, shot.Z1);
                            if (shot.Y0 < 90) Start("passedon", whom, to);
                            if (shot.Look == RoadLook.Box) { Start("box" + shot.Size, null, to); continue; }
                            if (whom == null) continue;
                            if (whom.InRing) Start("faceall", null, to);
                            if (whom.Of.Boss) Start("facegiant", whom);
                            else Start(shot.Size >= RoadFight.Round ? "faceround" : "face" + shot.Size, null, to);
                        }
                        foreach (var b in f.Brawls) if (b.Box && b.Time - b.T < .2) Start("boxsprung", null, RoadStage.At(b.X, b.Z));
                        // (Whom the pan has is not on the road's list.)
                        foreach (var u in f.Foes) if (u.Of.Small && !crowd.Contains(u)) crowd.Add(u);
                        var up = crowd.FindAll(u => u.Aloft && u.On >= 0);
                        if (up.Count >= 3 && f.Unit(up[0].On) is RoadUnit head && (head.Of.Boss || up.Count >= 5)) Start(head.Of.Boss ? "tossgiant" : "toss", head);
                    }
                    void Start(string name, RoadUnit of = null, Vector2? where = null)
                    {
                        if (now != null || !what.Remove(name)) return;
                        now = name;
                        about = of;
                        place = where;
                        count = tick = 0;
                        sheet = new Texture2D(w * across, h * down, TextureFormat.RGB24, false);
                    }
                    if (now != null && tick++ % step == 0)
                    {
                        if (cut.x < 0 && (about != null || place != null))
                        {
                            var ground = place ?? (about.InRing ? RoadStage.At(about.Gx, about.Gz) : new Vector2((float)about.X, RoadStage.Y(about.Lane)));
                            var at = s.Stage.Hud(ground.x, ground.y);
                            // (Never out over the picture's edge: there it would begin again from the other side.)
                            from = new Rect(Mathf.Clamp(at.x - cut.width * .5f, 0, Design.Width - cut.width), Mathf.Max(0, Mathf.Min(at.y + 46, 640) - cut.height), cut.width, cut.height);
                        }
                        Shrink(rt, small, from);
                        sheet.SetPixels32(count % across * w, (down - 1 - count / across) * h, w, h, small.GetPixels32());
                        if (++count == across * down)
                        {
                            sheet.Apply();
                            File.WriteAllBytes(Path.Combine(folder, now + ".jpg"), sheet.EncodeToJPG(88));
                            Object.Destroy(sheet);
                            made.Add(now);
                            now = null;
                        }
                    }
                    Status = $"strips {f.Time:0.0}s: {string.Join(",", made)}; left {string.Join(",", what)}";
                }
                Status = $"Done strips: {string.Join(",", made)}; not seen {string.Join(",", what)}";
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(small);
            }
        }

        /// <summary>To the older climb's title, and only there his own files again: a road that still stands must not write into them.</summary>
        static IEnumerator Home()
        {
            var title = new MaskClimbTitle();
            GameRoot.I.Go(title, 0);
            while (GameRoot.I.Screen != title) yield return null;
            ClimbStore.Use(null);
            RoadStore.Use(null);
            RoadTown.Brought = RoadTown.Grows = 0;
            RoadTown.Opened = -1;
            active = false;
        }

        /// <summary>The road's own progress, in a file of this folder: never his.</summary>
        static void Won(string folder, RoadGains start, int number = -1)
        {
            // A fight he is in the middle of is put away in his own file first.
            if (GameRoot.I.Screen is RoadScreen his) his.Left();
            string road = Path.Combine(folder, "road.json");
            if (File.Exists(road)) File.Delete(road);
            if (start != null) File.WriteAllText(road, JsonUtility.ToJson(start));
            RoadStore.Use(road);
            // What the fight before brought home in this same Play is not this one's.
            RoadTown.Brought = RoadTown.Grows = 0;
            RoadTown.Opened = -1;
            // What those at home caught is told once and not kept in the file.
            if (start != null) Array.Copy(start.Caught, RoadStore.Gains.Caught, start.Caught.Length);
            // A fight behind the tenth.
            if (number >= RoadKits.Road.Length) RoadStore.Gains.Beyond = number - RoadKits.Road.Length + 1;
        }

        internal static byte[] Grab(RenderTexture rt, Texture2D buffer)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            // Without the black bars of a window that is not 16 to 9.
            float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
            var scale = new Vector2(Design.Width * k / tex.width, Design.Height * k / tex.height);
            var old = RenderTexture.active;
            Graphics.Blit(tex, rt, scale, (Vector2.one - scale) * .5f);
            Object.Destroy(tex);
            RenderTexture.active = rt;
            buffer.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            buffer.Apply();
            RenderTexture.active = old;
            return buffer.EncodeToJPG(90);
        }

        /// <summary>The place in the row this hand presses now, -1: it waits.</summary>
        static int Choose(RoadFight f, int hand)
        {
            if (hand == 0 || f.Row.Count == 0) return -1;
            // One that has a moment waits for it: the wall and the arrow for a closing ring, the sun for a crowd, the great arrow for a giant.
            var c = f.Closing;
            double left = c == null ? 9 : c.Wind * (1 - c.Gather);
            int crowd = 0;
            foreach (var e in f.Foes) if (!e.Down && e.X - f.Heroes[0].X < 620) crowd++;
            // The hand that turns their tricks against them: whoever breaks a ring is kept for the moment it is gold.
            if (hand == 4)
            {
                int breaks = -1, other = -1, had = 0;
                for (int i = 0; i < f.Row.Count; i++)
                {
                    int kind = f.Heroes[f.Row[i].Seat].Kind;
                    if (f.Row[i].Round) continue;
                    if (kind != 0 && kind != 5 && kind != 8 && kind != RoadFight.Hyena && kind != RoadFight.Hare && (kind != RoadFight.Mosquito || f.Heroes[f.Row[i].Seat].Fork != 1)) { if (other < 0) other = i; continue; }
                    had++;
                    if (breaks < 0 && (c == null || !c.Of.Boss || f.PieceAt(i).size == 3)) breaks = i;
                }
                if (c != null) return left < .42 ? breaks : -1;
                return other >= 0 ? other : had > 3 || f.Row.Count >= 9 ? breaks >= 0 ? breaks : 0 : -1;
            }
            // The hand that keeps Stone's blocks for a crowd right before them; with a giant there it lets the crowd come.
            if (hand == 5)
            {
                int close = 0, his = -1, other = -1;
                foreach (var e in f.Foes) if (!e.Down && e.Of.Small && e.X - f.Heroes[0].X < 250) close++;
                bool giant = f.Boss != null && f.Boss.X - f.Heroes[0].X < 700;
                for (int i = 0; i < f.Row.Count; i++)
                {
                    if (f.Row[i].Round) continue;
                    if (f.Heroes[f.Row[i].Seat].Kind != 6) { if (other < 0) other = i; }
                    else if (his < 0 || f.PieceAt(i).size > f.PieceAt(his).size) his = i;
                }
                if (his >= 0 && close >= 4) return his;
                return giant && f.Row.Count < 9 ? -1 : other;
            }
            // The hand that ties first: the llama's block as soon as there is a crowd, and then the smallest one of the others', Ranger's before all.
            if (hand == 6)
            {
                bool tied = f.Thread != null && f.Thread.On.Count > 0 || f.Scarf != null;
                int his = -1, other = -1;
                double least = 99;
                for (int i = 0; i < f.Row.Count; i++)
                {
                    int kind = f.Heroes[f.Row[i].Seat].Kind, size = f.PieceAt(i).size;
                    if (kind == RoadFight.Llama)
                    {
                        if (f.Row[i].Round) { if (!tied && crowd >= 6) return i; }
                        else if (his < 0 || size > f.PieceAt(his).size) his = i;
                        continue;
                    }
                    double costs = size + (f.Row[i].Round ? 9 : 0) + (kind == 0 ? 0 : .5);
                    if (costs < least) (least, other) = (costs, i);
                }
                if (tied) return other;
                return his >= 0 && crowd >= 6 ? his : f.Row.Count >= 8 ? other : -1;
            }
            // The hand that uses a found weapon as it was made: first the one of the two, and as soon as that has done its work the other one's biggest block.
            if (hand == 7)
            {
                RoadFind find = null;
                foreach (var h in f.Heroes) find ??= RoadFinds.Of(h.Kind, h.Arm);
                bool set = find != null && (find.Number == RoadFinds.Stick ? f.Foes.Exists(o => !o.Down && o.Ice > .3 && o.X - f.Heroes[0].X < 700)
                    : find.Number == RoadFinds.Chilli ? f.Flowers.Exists(w => !w.Lit && w.Left < w.Of - .8) : f.Boards.Exists(t => t.T > .5 && t.Struck == 0));
                int first = -1, then = -1, rest = -1;
                for (int i = 0; i < f.Row.Count; i++)
                {
                    if (f.Row[i].Round) continue;
                    int kind = f.Heroes[f.Row[i].Seat].Kind, size = f.PieceAt(i).size;
                    if (find != null && kind == find.First) { if (first < 0 || size > f.PieceAt(first).size) first = i; }
                    else if (find != null && kind == find.Then) { if (then < 0 || size > f.PieceAt(then).size) then = i; }
                    else if (rest < 0) rest = i;
                }
                if (set) return then >= 0 ? then : rest;
                return first >= 0 && then >= 0 && crowd >= 5 ? first : f.Row.Count >= 7 ? rest >= 0 ? rest : then >= 0 && first < 0 ? then : first : -1;
            }
            for (int i = 0; i < f.Row.Count; i++)
            {
                int kind = f.Heroes[f.Row[i].Seat].Kind, size = f.PieceAt(i).size;
                bool round = f.Row[i].Round;
                if (hand != 1 && !round && c != null && f.Wall <= 0 && kind == 6 && left < .42 && (!c.Of.Boss || size == 3)) return i;
                if (!round) continue;
                if (kind == 6 ? c != null && left < 1 && f.Wall <= 0 : kind == 1 || kind == RoadFight.Hyena || kind == RoadFight.Hare || kind == RoadFight.Mosquito || kind == RoadFight.Llama ? crowd >= 6 : c != null && c.Of.Boss || f.Boss == null && crowd > 0) return i;
            }
            if (hand == 1) { for (int i = 0; i < f.Row.Count; i++) if (!f.Row[i].Round) return i; return -1; }
            int best = -1, bestSize = 0;
            // The next press comes in a moment: nothing else is spent while somebody draws back.
            if (c != null && left < .8 && f.Row.Exists(b => !b.Round && f.Heroes[b.Seat].Kind == 6)) return -1;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.PieceAt(i).size;
                if (n > bestSize && !f.Row[i].Round) { bestSize = n; best = i; }
                i += n;
            }
            int want = hand == 2 ? 3 : 2;
            if (bestSize >= want) return best;
            // One between two others, taken out to bring them together; or the row is nearly full.
            for (int i = 1; i + 1 < f.Row.Count; i++)
                if (!f.Row[i - 1].Round && !f.Row[i].Round && !f.Row[i + 1].Round && f.Row[i - 1].Seat == f.Row[i + 1].Seat && f.Row[i].Seat != f.Row[i - 1].Seat && f.PieceAt(i).size == 1) return i;
            for (int i = 0; i < f.Row.Count && f.Row.Count >= 8; i++) if (!f.Row[i].Round) return i;
            return -1;
        }

        static IEnumerator Loop(string folder, int hand, float every, int seed, float[] at, bool moments, float until, int point, bool real, bool safe, int width, int height, RoadGains start, int number, bool home, string[] then)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate;
            var rt = new RenderTexture(width, height, 0);
            var buffer = new Texture2D(width, height, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            var taken = new List<string>();
            var times = new List<float>();
            var slow = new StringBuilder();
            string file = Path.Combine(folder, "progress.json");
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Won(folder, start, number);
                if (!real) Time.captureFramerate = 60;
                UnityEngine.Random.InitState(seed);
                var s = new RoadScreen(number, seed);
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                s.Fight.Safe = safe;
                s.Row.Point = point;
                float next = 1.2f;
                int shot = 0;
                var due = new List<(int frame, string name)>();
                var seen = new HashSet<string>();
                var struck = new Dictionary<int, bool>();
                int frame = 0, swept = GC.CollectionCount(0), most = 0;
                var f = s.Fight;
                var last = System.Diagnostics.Stopwatch.GetTimestamp();
                while (f.Time < until)
                {
                    yield return wait;
                    if (GameRoot.I.Screen != s) break;
                    frame++;
                    long now = System.Diagnostics.Stopwatch.GetTimestamp();
                    float ms = (now - last) * 1000f / System.Diagnostics.Stopwatch.Frequency;
                    last = now;
                    if (real && frame > 5)
                    {
                        times.Add(ms);
                        int now0 = GC.CollectionCount(0);
                        if (ms > 30) slow.Append($" {f.Time:0.0}s:{ms:0}{(now0 != swept ? " swept" : "")} ({f.Shots.Count} shots, dt {Time.unscaledDeltaTime * 1000:0})");
                        swept = now0;
                    }
                    if (!s.Over && f.Time >= next)
                    {
                        int i = Choose(f, hand);
                        if (i >= 0) { s.Row.PressPlace(i); next = (float)f.Time + every; }
                    }
                    string save = null;
                    if (shot < at.Length && f.Time >= at[shot]) { save = $"t{at[shot]:000.0}"; shot++; }
                    if (moments)
                    {
                        void Once(string name, int after) { if (seen.Add(name)) due.Add((frame + after, name)); }
                        foreach (var h in f.Heroes)
                        {
                            struck.TryGetValue(h.Id, out bool was);
                            if (h.Struck && !was)
                            {
                                if (h.Doing == RoadAct.Skill) { Once($"skill{h.Kind}_{h.Size}a", 6); Once($"skill{h.Kind}_{h.Size}b", 26); Once($"skill{h.Kind}_{h.Size}c", 46); }
                                else if (h.Doing == RoadAct.Blow && f.Time > 7) Once($"own{h.Kind}", 3);
                            }
                            struck[h.Id] = h.Struck;
                            if (h.Down) Once("fallen", 40);
                            if (h.Doing == RoadAct.Skill && h.Size == RoadFight.Round && h.Struck) Once($"round{h.Kind}_d", 62);
                        }
                        foreach (var e in f.Foes)
                        {
                            if (e.Down) continue;
                            string of = e.Of.Boss ? "giant" : "big";
                            if (e.Big && !e.Struck)
                            {
                                double left = e.Wind * (1 - e.Gather);
                                Once(of + "_ring_a", 6);
                                if (left < .75) Once(of + "_ring_b", 0);
                                if (left < .3) Once(of + "_ring_c", 0);
                            }
                            else if (e.Big) { string how = f.Wall > 0 ? "_stopped" : "_smash"; Once(of + how + "_a", 3); Once(of + how + "_b", 12); }
                            if (e.Rolls > 0) { Once(of + "_sent_a", 1); Once(of + "_sent_b", 12); Once(of + "_sent_c", 24); }
                            if (e.Of.Boss && s.Stage.Sees((float)e.X, -120)) Once("giant", 30);
                        }
                        if (f.Broken > 0) { Once("broken_a", 2); Once("broken_b", 14); }
                        int crowd = 0;
                        foreach (var e in f.Foes) if (!e.Down && s.Stage.Sees((float)e.X, 0)) crowd++;
                        if (crowd > most) { most = crowd; if (crowd >= 8 && crowd % 3 == 0) Once("crowd" + crowd, 0); }
                        if (f.Row.Exists(b => b.Round && b.Slide <= 0)) Once("round", 12);
                        if (f.Paper > 0) { Once("paper_a", 14); Once("paper_b", 46); }
                    }
                    if (s.Over && seen.Add("over")) { due.Add((frame + 14, "over")); due.Add((frame + 110, "end")); }
                    foreach (var d in due) if (d.frame == frame) save = save == null ? d.name : save + "_" + d.name;
                    if (save != null && !real) { File.WriteAllBytes(Path.Combine(folder, save + ".jpg"), Grab(rt, buffer)); taken.Add(save); }
                    Status = $"{f.Time:0.0}s frame {frame} x {f.Heroes[0].X:0} team {string.Join("/", f.Heroes.ConvertAll(h => h.Hp.ToString("0")))} pressed {s.Row.Pressed[1]}/{s.Row.Pressed[2]}/{s.Row.Pressed[3]}+{s.Row.Pressed[4]}, paper {f.Paper}, fell {f.Fell}/{f.Many}, giant {(f.Boss != null ? f.Boss.Hp / f.Boss.MaxHp : 0):0.00}, heavy {f.Smashes}, held {f.Walled}, sent {f.Sent}, broken {f.Broken}, most {most}";
                    if (s.Over && due.TrueForAll(d => d.frame <= frame) && (!real || times.Count > 100)) break;
                }
                if (then != null && !real && s.Over)
                {
                    var plays = Plays(folder, then, new List<string>());
                    while (plays.MoveNext()) yield return plays.Current;
                }
                // (What was in the raccoon's sack is asked before the fight's own board comes.)
                if (home && !real && s.Over && Thing(s, "road-found") != null)
                {
                    Press(s, "road-found-later");
                    for (int i = 0; i < 40; i++) yield return wait;
                }
                if (home && !real && s.Over)
                {
                    // The board after a fight goes only with a press.
                    Press(s, "road-home");
                    while (!(GameRoot.I.Screen is RoadTown)) yield return wait;
                    const int w = 480, h = 270, across = 5;
                    var half = new RenderTexture(w, h, 0);
                    Texture2D small = new Texture2D(w, h, TextureFormat.RGB24, false), sheet = new Texture2D(w * across, h * across, TextureFormat.RGB24, false);
                    for (int n = 0; n < across * across; n++)
                    {
                        for (int i = 0; i < 9; i++) yield return wait;
                        Shrink(half, small, new Rect(0, 0, Design.Width, Design.Height));
                        sheet.SetPixels32(n % across * w, (across - 1 - n / across) * h, w, h, small.GetPixels32());
                    }
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(folder, "home.jpg"), sheet.EncodeToJPG(88));
                    File.WriteAllBytes(Path.Combine(folder, "home_after.jpg"), Grab(rt, buffer));
                    foreach (var o in new Object[] { half, small, sheet }) Object.Destroy(o);
                    taken.Add("home");
                }
                Status = $"Done: {(f.Won ? "won" : f.Lost ? "lost" : "stopped")} at {f.Time:0.0}s, team {string.Join("/", f.Heroes.ConvertAll(h => h.Hp.ToString("0")))}, pressed {s.Row.Pressed[1]}/{s.Row.Pressed[2]}/{s.Row.Pressed[3]}+{s.Row.Pressed[4]}, paper {f.Paper}, fell {f.Fell}/{f.Many}, giant {(f.Boss != null ? f.Boss.Hp / f.Boss.MaxHp : 0):0.00}, heavy {f.Smashes}, held {f.Walled}, sent {f.Sent}, broken {f.Broken}, stood {f.Stood:0.0}, most in the picture {most}, stills {taken.Count}";
                if (real && times.Count > 0)
                {
                    times.Sort();
                    Status += $", frames {times.Count}: half under {times[times.Count / 2]:0.0} ms, 99% under {times[times.Count * 99 / 100]:0.0}, worst {times[times.Count - 1]:0.0};{slow}";
                }
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }
    }
}
