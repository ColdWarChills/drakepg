using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Plays the opening in play mode with a bot through the screen's own Act (so the stage sees every event) and records it
    /// (through the Unity MCP's execute_code): JPG frames of the 1280x720 design area at 1920x1080, one per 1/fps s of game
    /// time (Time.captureFramerate), and a log line a frame with every monster's place and size on screen (log.csv), to find
    /// jumps, pops and size changes by numbers as well as by eye. Log says how it went and ends "done".
    /// </summary>
    public static class OpeningDrive
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public static string Log = "";
        static bool running;

        /// <summary>
        /// Start `stage` (wood or bridge) and play it: `style` Good, Plain or Idle (Idle plays one block, then nothing: a loss),
        /// `frames` frames at `fps` (0 frames: no pictures, the log only, until the fight ends), into `dir`.
        /// </summary>
        public static string Run(string dir, string stage = "wood", string style = "Good", int frames = 0, int fps = 30, uint seed = 3,
            int maxSeconds = 150)
        {
            if (!EditorApplication.isPlaying) return "not in play mode";
            if (running) return "already running";
            Log = "starting";
            GameRoot.I.StartCoroutine(Loop(dir, stage == "bridge" ? OpeningRun.Bridge : OpeningRun.Wood,
                (BlockBot.Style)Enum.Parse(typeof(BlockBot.Style), style), frames, fps, seed, maxSeconds));
            return "playing " + stage;
        }

        static IEnumerator Loop(string dir, OpeningRun stage, BlockBot.Style style, int frames, int fps, uint seed, int maxSeconds)
        {
            running = true;
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir, "f*.jpg")) File.Delete(old);
            var heard = new List<string>();
            void Hear(string text, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || text.StartsWith("Line:")) heard.Add(text.Split('\n')[0]);
            }
            Application.logMessageReceived += Hear;
            try
            {
            Anim.Speed = 1;
            // just after Play, GameRoot opens the fight itself a frame later: let it, then start ours
            for (int i = 0; i < 20; i++) yield return null;
            GameRoot.I.Go(new BlockBattleScreen(stage), 0);
            yield return null;
            yield return null;
            var bs = GameRoot.I.Screen as BlockBattleScreen;
            if (bs == null) { Log += "; no fight"; Application.logMessageReceived -= Hear; running = false; yield break; }
            var f = bs.Fight;
            var fx = typeof(BlockBattleScreen).GetField("fx", Any).GetValue(bs);
            var fxType = fx.GetType();
            var lineUpF = fxType.GetField("lineUp", Any);
            var dyingF = fxType.GetField("dying", Any);
            var foeType = fxType.GetNestedType("Foe", Any);
            var xF = foeType.GetField("X", Any);
            var wF = foeType.GetField("W", Any);
            var defF = foeType.GetField("Def", Any);
            var figF = foeType.GetField("Fig", Any);
            var downF = foeType.GetField("Down", Any);
            var camP = fxType.GetProperty("RoadScroll", Any);
            float right = (float)fxType.GetProperty("ViewRight", Any).GetValue(fx);
            var widthM = fxType.GetMethod("FoeWidth", Any);
            var downs = new HashSet<object>();
            int pastEdge = 0;
            var deathLog = new StringBuilder();
            var act = (Action<Func<bool>>)Delegate.CreateDelegate(typeof(Action<Func<bool>>), bs, typeof(BlockBattleScreen).GetMethod("Act", Any));
            var bot = new BlockBot(style == BlockBot.Style.Idle ? BlockBot.Style.Plain : style, seed);
            bool once = false;
            var csv = new StringBuilder("frame,real,cam,beaten,ids...\n");
            var ids = new Dictionary<object, int>();
            RenderTexture rt = null;
            Texture2D read = null;
            if (frames > 0)
            {
                Time.captureFramerate = fps;
                rt = new RenderTexture(1920, 1080, 0);
                read = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            }
            int shot = 0, frame = 0;
            string size = "";
            // the first move after a second of frames (the fight's clock waits for the first play; a player looks first, and
            // the clip shows the opening pack standing)
            double nextAct = 0;
            var jitter = new Mulberry32(seed * 31 + 7);
            int cap = (frames > 0 ? frames : maxSeconds * 120) + 600;
            while (GameRoot.I.Screen == bs && (frames <= 0 || shot < frames) && f.Real < maxSeconds)
            {
                // a coroutine yields every frame, so this cannot freeze the editor; still, never run on without end
                if (frame > cap) { Log += $"; frame cap {cap} hit"; break; }
                bool ended = (bool)typeof(BlockBattleScreen).GetField("ended", Any).GetValue(bs);
                if (bs.InputEnabled && !ended && f.Real >= nextAct && frame >= fps * 6 / 5)
                {
                    if (style != BlockBot.Style.Idle || !once)
                    {
                        act(() =>
                        {
                            int before = f.Runs.Sum() + f.Specials + f.Defends + f.Stored;
                            bot.Act(f);
                            if (!once && f.Runs.Sum() + f.Specials + f.Defends + f.Stored == before) f.Play(0);
                            once = true;
                            return true;
                        });
                    }
                    nextAct = f.Real + .1 + .15 * jitter.Next();
                }
                yield return new WaitForEndOfFrame();
                // the stage as it was drawn this frame
                csv.Append(frame++).Append(',').Append(f.Real.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                    .Append(((float)camP.GetValue(fx)).ToString("0.0", CultureInfo.InvariantCulture)).Append(',').Append(f.Beaten);
                void Row(object t, string tag)
                {
                    if (!ids.TryGetValue(t, out int id)) ids[t] = id = ids.Count;
                    var fig = (Figure)figF.GetValue(t);
                    if (fig == null) return;
                    csv.Append(',').Append(tag).Append(id).Append(':').Append(((MonsterDef)defF.GetValue(t)).Id).Append(':')
                        .Append(((float)xF.GetValue(t)).ToString("0.0", CultureInfo.InvariantCulture)).Append(':')
                        .Append(Mathf.Abs(fig.transform.localScale.y).ToString("0.0000", CultureInfo.InvariantCulture)).Append(':')
                        .Append(((bool)downF.GetValue(t)) ? "d" : "a").Append(':')
                        .Append(((float)wF.GetValue(t) - (float)camP.GetValue(fx)).ToString("0.0", CultureInfo.InvariantCulture)).Append(':')
                        .Append(string.Join("/", new[] { "Recoil", "Knock", "ShoveNow", "Lunge", "Gather", "Scale" }
                            .Select(n => ((float)foeType.GetField(n, Any).GetValue(t)).ToString("0.00", CultureInfo.InvariantCulture))));
                    // its HP (rules) and drawn width
                    var bt = (Battle)foeType.GetField("Battle", Any).GetValue(t);
                    float width = (float)widthM.Invoke(fx, new[] { t });
                    csv.Append(':').Append(bt == null ? "-" : bt.Enemy.Hp.ToString("0", CultureInfo.InvariantCulture))
                        .Append(':').Append(width.ToString("0", CultureInfo.InvariantCulture));
                    // a death: where it was drawn when it went down (past the edge = nobody saw it)
                    if ((bool)downF.GetValue(t) && downs.Add(t))
                    {
                        float x = (float)xF.GetValue(t);
                        if (x - width * .5f >= right) pastEdge++;
                        deathLog.Append($"{frame}:{((MonsterDef)defF.GetValue(t)).Id}:{x:0}:{width:0}; ");
                    }
                }
                foreach (var t in (IList)lineUpF.GetValue(fx)) Row(t, "L");
                foreach (var t in (IList)dyingF.GetValue(fx)) Row(t, "D");
                // bodies on the ground: where their figure stands on screen, and the road under it (must move together)
                foreach (var b in (IList)fxType.GetField("bodies", Any).GetValue(fx))
                {
                    var fig = (Figure)b.GetType().GetField("Item1").GetValue(b);
                    if (fig != null) csv.Append(",B").Append(fig.GetInstanceID()).Append(':')
                        .Append(Design.FromWorld(fig.transform.position).x.ToString("0.0", CultureInfo.InvariantCulture));
                }
                csv.Append('\n');
                if (frames > 0 && !ended)
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    if (size.Length == 0) size = $"{tex.width}x{tex.height}";
                    float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
                    float aw = Design.Width * k / tex.width, ah = Design.Height * k / tex.height;
                    Graphics.Blit(tex, rt, new Vector2(aw, ah), new Vector2((1 - aw) / 2, (1 - ah) / 2));
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"f{shot++:0000}.jpg"), read.EncodeToJPG(93));
                    Object.Destroy(tex);
                }
                else if (ended && frames > 0)
                {
                    // the end card too, a second of it
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
                    float aw = Design.Width * k / tex.width, ah = Design.Height * k / tex.height;
                    Graphics.Blit(tex, rt, new Vector2(aw, ah), new Vector2((1 - aw) / 2, (1 - ah) / 2));
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"f{shot++:0000}.jpg"), read.EncodeToJPG(93));
                    Object.Destroy(tex);
                    if (bs.CardTitle != null && shot > 0 && ++endFrames > fps * 2) break;
                }
                else if (ended && bs.CardTitle != null && ++endFrames > 60) break;
                yield return null;
            }
            Time.captureFramerate = 0;
            if (rt != null) Object.Destroy(rt);
            if (read != null) Object.Destroy(read);
            File.WriteAllText(Path.Combine(dir, "log.csv"), csv.ToString());
            Application.logMessageReceived -= Hear;
            File.WriteAllText(Path.Combine(dir, "deaths.txt"), deathLog.ToString());
            Log += $"; deaths past the edge {pastEdge} of {downs.Count}; screen {size}; {shot} frames; real {f.Real:0.0}s; won {f.Won}; beaten {f.Beaten}/{f.Chain.Count}; hp {f.Hero.Hp}; "
                + $"hurt {f.ArrivedHurt}; on way {f.FellOnWay}; card {bs.CardTitle}; heard {heard.Count}: {string.Join(" | ", heard.Take(6))}; done";
            endFrames = 0;
            running = false;
            File.WriteAllText(Path.Combine(dir, "status.txt"), Log);
            }
            finally
            {
                // also when something above throws: never leave the clock fixed or the drive marked running
                Time.captureFramerate = 0;
                Application.logMessageReceived -= Hear;
                running = false;
            }
        }

        static int endFrames;
    }
}
