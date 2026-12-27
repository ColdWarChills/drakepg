using System.Collections;
using System.IO;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// One hero alone on the road with a crowd before him (RoadFight.ForYard, what the heroes' page shows), nothing written round it, and
    /// pictures of what he does (2026-12-24). His progress is never touched: no file is read or written, and at the end the old climb's title
    /// stands there.
    /// </summary>
    public static class RoadYardDrive
    {
        public static string Status = "Idle";
        static bool active;

        sealed class Yard : GameScreen
        {
            public RoadFight Fight;
            public RoadScene Scene;
            public RoadHero Hero;
            /// <summary>Nobody falls.</summary>
            public bool Tough;
            bool priorLook;

            public override void Enter()
            {
                priorLook = MaskClimbScreen.PaperLook;
                MaskClimbScreen.PaperLook = false;
                Root.AddToClassList(FeltPass.Keep);
                PaperMonster.Inked(true);
                Sfx.WarmUpNow();
                Scene = new RoadScene(World, Fight, (float)Fight.Stands.X + Aside, 0);
                var bars = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
                var layer = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
                Scene.Write(bars, layer);
                Hero = Scene.Bring(Fight.Stands);
                Tick(0);
            }

            /// <summary>He stands at the left of the picture: so many px the view looks past him.</summary>
            const float Aside = 267;
            public override void Tick(float dt)
            {
                if (Tough) foreach (var f in Fight.Foes) if (!f.Down) f.Hp = f.MaxHp = 1e6;
                Scene.Play(Mathf.Min(dt, .05f));
                Scene.Draw(Mathf.Min(dt, .05f), -1, (float)Fight.Stands.X + Aside);
            }

            public override void Exit()
            {
                Scene.Drop();
                PaperMonster.Inked(false);
                MaskClimbScreen.PaperLook = priorLook;
            }
        }

        /// <summary>`kind`: whose mask (10: the hyena, 11: the hare, 12: the mosquito, 13: the llama); `arm`: which weapon; `pick`: which card (0 none, 1 and 2 his third level's, 3 and 4 his seventh's); `steps`: his level less
        /// one. A line of `script` is "cast 3" (1, 2, 3 joined, 4 his round block), "partner 2" (two joined of Ranger's, who is not to be seen: they wake the hare and pull at the llama's thread; for the mosquito they are Frost's), "ring" (the big one draws
        /// back), "hurt" (he has only half his health), "low" (less than a third), "come 5" (five small ones), "tough" (from now on nobody falls), "stout" (the small ones who stand there are as tough as in the later fights), "wait 60" (frames, 60 a second), "keep name"
        /// (a picture, 1920 by 1080), or "strip name 3 20 0 180 860 400" (a sheet of 20 small pictures, one every 3 frames, of this part of the 1280 by 720 view: x, y, width, height).</summary>
        public static string Run(string folder, int kind, int arm, int pick, int steps, params string[] script)
        {
            if (active || GameRoot.I == null || RoadDrive.Status != "Idle" && !RoadDrive.Status.StartsWith("Done")) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Loop(folder, kind, arm, pick, steps, script));
            return Status;
        }

        /// <summary>Several of them, one after the other; each is "name kind arm pick steps; cast 3; wait 20; strip ..." and goes into its own folder.
        /// Left says how many are still to come.</summary>
        public static string Many(string folder, params string[] jobs)
        {
            if (active || Left > 0 || GameRoot.I == null) return "Need Play and an idle driver.";
            Left = jobs.Length;
            GameRoot.I.StartCoroutine(Each(folder, jobs));
            return "Coming: " + Left;
        }
        public static int Left { get; private set; }

        static IEnumerator Each(string folder, string[] jobs)
        {
            try
            {
                foreach (string job in jobs)
                {
                    var part = job.Split(';');
                    var head = part[0].Trim().Split(' ');
                    var script = new string[part.Length - 1];
                    for (int i = 0; i < script.Length; i++) script[i] = part[i + 1].Trim();
                    if (Run(Path.Combine(folder, head[0]), int.Parse(head[1]), int.Parse(head[2]), int.Parse(head[3]), int.Parse(head[4]), script).StartsWith("Need")) yield break;
                    while (active) yield return null;
                    Left--;
                }
            }
            finally { Left = 0; }
        }

        static IEnumerator Loop(string folder, int kind, int arm, int pick, int steps, string[] script)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate, made = 0;
            const int w = 480, h = 270, across = 5;
            var rt = new RenderTexture(1920, 1080, 0);
            var buffer = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var half = new RenderTexture(w, h, 0);
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            try
            {
                Time.captureFramerate = 60;
                Random.InitState(7);
                var fight = RoadFight.ForYard();
                fight.Enter(kind, steps, arm, pick > 2 ? 0 : pick, fork: pick > 2 ? pick - 2 : 0);
                fight.Full();
                var s = new Yard { Fight = fight };
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                for (int i = 0; i < 20; i++) yield return wait;
                foreach (string line in script)
                {
                    var word = line.Split(' ');
                    Status = "yard: " + line;
                    if (word[0] == "cast") fight.Cast(int.Parse(word[1]));
                    else if (word[0] == "partner") fight.Partner(int.Parse(word[1]));
                    else if (word[0] == "ring") { if (!fight.Rears()) Debug.LogWarning("RoadYardDrive: nobody draws back"); }
                    else if (word[0] == "hurt") fight.Stands.Hp = fight.Stands.MaxHp * .5;
                    else if (word[0] == "low") fight.Stands.Hp = fight.Stands.MaxHp * .3;
                    else if (word[0] == "come") fight.Come(int.Parse(word[1]));
                    else if (word[0] == "tough") s.Tough = true;
                    else if (word[0] == "stout") fight.Stout();
                    else if (word[0] == "wait") for (int i = int.Parse(word[1]); i > 0; i--) yield return wait;
                    else if (word[0] == "keep") { yield return wait; File.WriteAllBytes(Path.Combine(folder, word[1] + ".jpg"), RoadDrive.Grab(rt, buffer)); made++; }
                    else if (word[0] == "strip")
                    {
                        int step = int.Parse(word[2]), n = int.Parse(word[3]), down = (n + across - 1) / across;
                        var cut = word.Length < 8 ? new Rect(0, 0, Design.Width, Design.Height) : new Rect(float.Parse(word[4]), float.Parse(word[5]), float.Parse(word[6]), float.Parse(word[7]));
                        var sheet = new Texture2D(w * across, h * down, TextureFormat.RGB24, false);
                        for (int i = 0; i < n; i++)
                        {
                            for (int f = 0; f < step; f++) yield return wait;
                            RoadDrive.Shrink(half, small, cut);
                            sheet.SetPixels32(i % across * w, (down - 1 - i / across) * h, w, h, small.GetPixels32());
                        }
                        sheet.Apply();
                        File.WriteAllBytes(Path.Combine(folder, word[1] + ".jpg"), sheet.EncodeToJPG(88));
                        Object.Destroy(sheet);
                        made++;
                    }
                }
                Status = "Done yard: " + made;
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                foreach (var o in new Object[] { rt, buffer, half, small }) Object.Destroy(o);
            }
        }

        static IEnumerator Home()
        {
            var title = new MaskClimbTitle();
            GameRoot.I.Go(title, 0);
            while (GameRoot.I.Screen != title) yield return null;
            active = false;
        }
    }
}
