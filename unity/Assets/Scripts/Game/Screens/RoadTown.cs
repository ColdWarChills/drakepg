using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The city between two fights, and where the game opens (2026-12-24, his "have a better menu, maybe a city like we used to,
    /// but everything must be clear ... need a clear way to progress"). The three stand on its square, each over his card: paper
    /// makes him stronger (RoadTownCard). At its foot lies the road with its ten fights, the next one under the gold sign "Go"
    /// (RoadTownWay). What the last fight brought flies to the count; a fight won lights up houses of the city and the next place
    /// of the road (RoadTownStage). "Go": they hop, the view sinks to the road, and they are on it (RoadScreen).
    /// </summary>
    public sealed class RoadTown : GameScreen
    {
        /// <summary>What the last fight brought, until the city has shown it; the fight that opened with it (-1: none).</summary>
        internal static int Brought, Opened = -1;
        /// <summary>The game's name has hung here since it was started.</summary>
        internal static bool Named;

        readonly RoadGains gains = RoadStore.Gains;
        RoadTownStage stage;
        RoadTownWay way;
        RoadPaper paper;
        readonly List<RoadTownCard> cards = new List<RoadTownCard>();
        VisualElement hud, title, plate;
        RoadMenu menu;
        ClimbSettingsPanel settings;
        int priorRate;
        bool priorLook, leaving;
        // `quiet`: until then no press counts. It was meant for what stood there before, a block of the fight or the menu's button.
        float going, time, quiet = .45f, goal;

        /// <summary>A press means something here now.</summary>
        bool Ready => !leaving && menu == null && settings == null && InputEnabled && time > quiet;

        public override void Enter()
        {
            Saves.SelectMage(false);
            FusedFace.Show((-1, -1));
            priorRate = Application.targetFrameRate;
            ClimbSettings.Changed += Cap;
            Cap();
            // The older cream look is the old climb's alone.
            priorLook = MaskClimbScreen.PaperLook;
            MaskClimbScreen.PaperLook = false;
            ClimbMusic.Prepare();
            Sfx.WarmUpNow();
            Root.AddToClassList(FeltPass.Keep);

            int brought = Mathf.Clamp(Brought, 0, gains.Paper), before = Opened > 0 && Opened == gains.Won ? Opened - 1 : gains.Won;
            Brought = 0;
            Opened = -1;
            // Nothing won and nothing to buy yet: only the three, the road and "Go".
            bool first = gains.Fights == 0 && gains.Paper == 0;
            stage = new RoadTownStage(World);
            way = new RoadTownWay(Root, stage, before, gains.Won, Go);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.style.transformOrigin = new TransformOrigin(0, 0);
            paper = new RoadPaper(Root, null, gains.Paper - brought) { On = !first };
            for (int i = RoadKits.First.Length - 1; i >= 0; i--)
            {
                var kit = RoadKits.First[i];
                int steps = gains.StepsOf(kit.Kind);
                double hp = Math.Round(kit.Hp * RoadGains.Power(steps));
                var hero = new RoadHero(World, new RoadUnit { Id = i, Seat = i, Kind = kit.Kind, Kit = kit, X = RoadTownStage.Stand[i], Wide = kit.Wide, Hp = hp, MaxHp = hp, Steps = steps }) { Stands = RoadTownStage.Feet };
                cards.Add(new RoadTownCard(hud, hero, gains, paper, stage, first, () => Ready));
            }
            // They bring it up from the road, where they fought.
            paper.Bring(brought, new Vector2(300, 640), .4f);
            if (!Named) MakeName();
            Named = true;
            plate = RoadCut.Plate(Root, 1221, 36, 80, 35, "Menu", 18.7f, Menu, "road-menu", out _);
            Step(0);
        }

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            ClimbSettings.Changed -= Cap;
            stage.Drop();
            MaskClimbScreen.PaperLook = priorLook;
            Application.targetFrameRate = priorRate;
        }

        /// <summary>The game's name in the night sky, only when it has just been started.</summary>
        void MakeName()
        {
            title = Ui.Rect(Root, 0, 0, 1280, 200, Color.clear);
            title.usageHints = UsageHints.DynamicTransform;
            for (int i = 4; i >= 0; i--)
            {
                var l = RoadCut.Word(title, 936, 56 + i, MaskClimbTitle.GameName, 74, i == 0 ? Design.Hex(0xfaf0da) : Design.Hex(0x8a6f56), .5f, true);
                l.style.letterSpacing = 2.4f;
                if (i == 4) l.style.textShadow = new TextShadow { offset = new Vector2(0, 4), blurRadius = 7, color = new Color(.02f, .02f, .08f, .75f) };
            }
        }

        public override void Tick(float dt)
        {
            if (InputEnabled && !leaving)
            {
                var keys = NoteBox.Busy ? null : Keyboard.current;
                if (keys != null) Keys(keys);
            }
            menu?.Step(dt);
            Step(Mathf.Min(dt, .05f));
        }

        void Keys(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings != null) settings.Close();
                else if (menu != null) Back();
                else Menu();
                return;
            }
            if (menu != null || settings != null) return;
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Go(gains.Next);
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            time += dt;
            way.Step(dt);
            stage.Step(dt);
            bool live = going <= 0 && menu == null;
            foreach (var c in cards) c.Step(dt, live);
            paper.Step(dt);
            if (going <= 0) return;
            going += dt;
            // The view sinks to the road they go along.
            float u = MaskClimbScreen.Smooth(0, 1, going / .55f), zoom = 1 + .42f * u, x = Mathf.Lerp(640, Mathf.Clamp(goal, 460, 820), u), y = Mathf.Lerp(360, 560, u);
            GameRoot.I.ViewNow(x, y, zoom);
            way.Zoom(zoom, x, y);
            hud.style.opacity = 1 - MaskClimbScreen.Smooth(0, .16f, going);
            if (title != null) title.style.opacity = hud.style.opacity.value;
        }

        // --- Leaving ---

        /// <summary>To this fight of the road.</summary>
        void Go(int fight)
        {
            if (!Ready) return;
            leaving = true;
            going = .001f;
            goal = way.At(fight);
            Sfx.Play("click");
            foreach (var c in cards) c.Hero.Cheer();
            Anim.After(.26f, () => GameRoot.I.Go(new RoadScreen(fight), .24f));
        }

        void Leave(GameScreen to)
        {
            if (leaving) return;
            leaving = true;
            GameRoot.I.Go(to);
        }

        // --- The menu ---

        void Menu()
        {
            if (leaving || menu != null) return;
            Sfx.Play("page");
            menu = new RoadMenu(Root, "Menu", ("Back", "road-back", true, Back), ("Settings", "road-settings", false, Settings), ("Quit", "road-quit", false, Quit));
            if (!ClimbDev.On) return;
            menu.Small("The old climb", "road-old", () => { Leave(new MaskClimbTitle()); return ""; });
            float asked = -1;
            menu.Small("Start over", "road-reset", () =>
            {
                // Everything won on the road goes: it takes a second press, and a double click is only the first.
                if (asked < 0) asked = Time.unscaledTime;
                if (Time.unscaledTime < asked + .8f) return "Sure? All you won is gone";
                RoadStore.Reset();
                Named = false;
                Leave(new RoadTown());
                return "";
            });
        }

        void Back()
        {
            if (leaving) return;
            menu?.RemoveFromHierarchy();
            menu = null;
            quiet = time + .4f;
        }

        void Settings()
        {
            if (leaving || settings != null) return;
            settings = ClimbSettingsPanel.OnCard(Root, () => settings = null);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
