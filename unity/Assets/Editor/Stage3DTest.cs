using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The paper theatre test's recorder (docs/PLANS.md "Paper theatre test", Game/World/Stage3D.cs), driven from a chat
    /// through the Unity MCP's execute_code in play mode:
    /// <c>Stage3DTest.Hero(); Stage3DTest.FightClip(dir, true);</c> then, when it logs "done", the same with false.
    /// The same seeded fight (dice, crits, the kill) and the same walk run with the switch on and off, so their frames
    /// match one for one: old and new pictures are frames of the two clips. Frames are dir/f000.jpg..., picked frames
    /// also dir/s000.png. Game time is fixed per frame (Time.captureFramerate), so slow captures don't skip motion.
    /// </summary>
    public static class Stage3DTest
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static GameScreen Screen => GameRoot.I != null ? GameRoot.I.Screen : null;

        /// <summary>True while a clip is being recorded.</summary>
        public static bool Busy { get; private set; }
        public static string Log = "";

        /// <summary>A chapter 2 warrior in Brindlemoor, menus closed, sound off.</summary>
        public static string Hero()
        {
            UnityEditor.EditorUtility.audioMasterMute = true;
            var r = Drive.NewGame("warrior", 2, "Tester");
            for (int i = 0; i < 20 && UiModal.OpenCount > 0; i++) UiModal.Top?.CloseAsX();
            return r;
        }

        /// <summary>
        /// The Thornheart fight with the switch `on`: `frames` frames at 30 fps, 1920 wide. Three attacks: a plain hit, a
        /// crit, then the kill (his HP cut to 1 before it), each pressed `idle` s after the menu comes back.
        /// `stills`: frame numbers also saved as PNG.
        /// </summary>
        public static void FightClip(string dir, bool on, int frames = 600, string stills = "", float idle = 0.8f, uint seed = 8) =>
            GameRoot.I.StartCoroutine(FightLoop(dir, on, frames, Frames(stills), idle, seed));

        /// <summary>Brindlemoor with the switch `on`: the hero walks from x0 to x1 along row y while it records.</summary>
        public static void RoomClip(string dir, bool on, int frames = 330, float x0 = 260, float x1 = 2300, float y = 664, string stills = "") =>
            GameRoot.I.StartCoroutine(RoomLoop(dir, on, frames, x0, x1, y, Frames(stills)));

        static HashSet<int> Frames(string s)
        {
            var set = new HashSet<int>();
            foreach (var p in s.Split(' ', ',')) if (int.TryParse(p, out var n)) set.Add(n);
            return set;
        }

        static IEnumerator FightLoop(string dir, bool on, int frames, HashSet<int> stills, float idle, uint seed)
        {
            Busy = true;
            Log = "";
            Stage3D.On = on;
            Saves.BattleSpeed = 1;
            UnityEngine.Random.InitState(11);
            var p = Session.Player;
            p.Data.Hp = p.MaxHp;
            p.Data.Mp = p.MaxMp;
            Drive.Fight("thornheart", "thornheart_hollow", "thornheart_hollow");
            while (!(Screen is BattleScreen)) yield return null;
            var battle = (Battle)typeof(BattleScreen).GetField("battle", Any).GetValue(Screen);
            // The same dice for both runs: the fight's own random swapped for a seeded one, its first move picked again.
            Seed(battle, seed);
            int step = 0;
            float readyAt = -1;
            yield return Capture(dir, frames, stills, i =>
            {
                if (step >= 3 || !(Screen is BattleScreen)) return;
                var t = i / 30f;
                if (!MenuReady()) { readyAt = -1; return; }
                if (readyAt < 0) readyAt = t;
                if (t - readyAt < (step == 0 ? 1.4f : idle)) return;
                if (step == 2) battle.Enemy.Hp = 1;
                if (Drive.Press(0)) { Log += $"press {step} at frame {i}; "; step++; readyAt = -1; }
            });
            Busy = false;
            Debug.Log($"drakepg: stage3d fight clip ({(on ? "on" : "off")}) done: {Log}");
        }

        /// <summary>Give a fight seeded dice (its first move picked again with them).</summary>
        public static void Seed(Battle battle, uint seed)
        {
            typeof(Battle).GetField("rng", Any).SetValue(battle, new Mulberry32(seed));
            battle.Intent = (MonsterAttack)typeof(Battle).GetMethod("PickIntent", Any).Invoke(battle, new object[] { false });
        }

        /// <summary>
        /// Seeds (from 1) whose fight with this hero goes: a plain hit, then a crit (his answer no crit), then the
        /// kill once his HP is cut to 1. For picking FightClip's seed.
        /// </summary>
        public static string Seeds(int count = 6)
        {
            var p = Session.Player;
            var found = new List<string>();
            for (uint seed = 1; seed < 2000 && found.Count < count; seed++)
            {
                p.Data.Hp = p.MaxHp;
                var b = new Battle(p, Db.Monster("thornheart"), new SystemRng());
                Seed(b, seed);
                string Moves(List<BattleEvent> ev)
                {
                    var s = "";
                    foreach (var e in ev) if (e.Damage > 0 || e.Kind == "miss") s += $"{e.Source}:{e.Kind}{(e.Crit ? "!" : "")} ";
                    return s;
                }
                var a = Moves(b.Attack());
                if (b.IsOver) continue;
                var c = Moves(b.Attack());
                if (b.IsOver) continue;
                b.Enemy.Hp = 1;
                var k = Moves(b.Attack());
                if (a.StartsWith("player:hit ") && !a.Contains("!") && !a.Contains("miss") && c.StartsWith("player:hit! ") && !c.Contains("enemy:hit!") && !c.Contains("miss") && k.StartsWith("player:hit") && b.IsOver)
                    found.Add($"{seed}: {a}| {c}| {k}");
            }
            p.Data.Hp = p.MaxHp;
            return string.Join("\n", found);
        }

        static void CloseMenus()
        {
            for (int i = 0; i < 20 && UiModal.OpenCount > 0; i++) UiModal.Top?.CloseAsX();
        }

        static bool MenuReady()
        {
            if (!(Drive.Field("menuButtons") is IList buttons) || buttons.Count == 0) return false;
            var b = buttons[0];
            return (bool)b.GetType().GetField("Enabled").GetValue(b);
        }

        static IEnumerator RoomLoop(string dir, bool on, int frames, float x0, float x1, float y, HashSet<int> stills)
        {
            Busy = true;
            Stage3D.On = on;
            UnityEngine.Random.InitState(11);
            Drive.Room("brindlemoor", x0, y);
            while (!(Screen is RoomScreen)) yield return null;
            // Let the room settle (labels, camera, its "New!" popups closed) before walking.
            Time.captureFramerate = 30;
            for (int i = 0; i < 45; i++)
            {
                CloseMenus();
                yield return null;
            }
            yield return Capture(dir, frames, stills, i =>
            {
                CloseMenus();
                if (i == 15) Drive.WalkTo(x1, y);
            });
            Busy = false;
            Debug.Log($"drakepg: stage3d room clip ({(on ? "on" : "off")}) done");
        }

        /// <summary>Record `frames` frames of the design area at 30 fps, 1920 wide; `each` runs before every frame.</summary>
        static IEnumerator Capture(string dir, int frames, HashSet<int> stills, System.Action<int> each)
        {
            System.IO.Directory.CreateDirectory(dir);
            Time.captureFramerate = 30;
            var rt = new RenderTexture(1920, 1080, 0);
            var pic = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            for (int i = 0; i < frames; i++)
            {
                each(i);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
                float aw = Design.Width * k / tex.width, ah = Design.Height * k / tex.height;
                Graphics.Blit(tex, rt, new Vector2(aw, ah), new Vector2((1 - aw) / 2, (1 - ah) / 2));
                RenderTexture.active = rt;
                pic.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                pic.Apply();
                RenderTexture.active = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f{i:000}.jpg"), pic.EncodeToJPG(95));
                if (stills.Contains(i)) System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"s{i:000}.png"), pic.EncodeToPNG());
                Object.Destroy(tex);
            }
            Time.captureFramerate = 0;
            Object.Destroy(rt);
            Object.Destroy(pic);
        }
    }
}
