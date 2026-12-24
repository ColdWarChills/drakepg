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
    /// It grows into a town (his "a town, where we recruit, upgrade, equip, inspect things"): a smith with one weapon at a time, an
    /// inn with who may come along (RoadTownPlaces). One rule for all of it: a picture is pressed to be looked at, gold to pay. Whoever
    /// is pressed, the weapon too, leads to the heroes' own screen (RoadHeroes).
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
        /// <summary>The three who go and the card under each, the one in front first.</summary>
        readonly RoadHero[] three = new RoadHero[3];
        readonly RoadTownCard[] cards = new RoadTownCard[3];
        RoadTownPlaces places;
        /// <summary>Nothing is won and there is nothing to buy yet.</summary>
        bool first;
        VisualElement hud, street, title;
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
            // Then there are only the three, the road and "Go".
            first = gains.Fights == 0 && gains.Paper == 0;
            // He has fought enough for the town's next place: it stands up before him. It is written down with the next thing he does here.
            bool opened = gains.Open();
            // Far beyond both (a file from before the town): the two at once, or the inn's people would ask for fights he has fought.
            if (opened && gains.Fights > RoadGains.InnAfter) gains.Open();
            stage = new RoadTownStage(World);
            Ground();
            way = new RoadTownWay(Root, stage, before, gains.Won, Go);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.style.transformOrigin = new TransformOrigin(0, 0);
            street = Ui.Rect(hud, 0, 0, 1280, 720, Color.clear);
            paper = new RoadPaper(Root, null, gains.Paper - brought) { On = !first };
            places = new RoadTownPlaces(World, street, gains, stage, opened ? gains.Town : 0, brought > 0 ? 1.5f : 1, kind => Make(kind, gains.Holds[kind], 0), () => Ready, AtSmith, Look);
            var kits = gains.Three();
            for (int i = kits.Length - 1; i >= 0; i--)
            {
                three[i] = Make(kits[i].Kind, gains.Holds[kits[i].Kind], i);
                Stand(three[i], i);
                cards[i] = Card(i);
            }
            Ahead();
            // They bring it up from the road, where they fought.
            paper.Bring(brought, new Vector2(300, 640), .4f);
            if (!Named) MakeName();
            Named = true;
            RoadCut.Plate(Root, 1221, 36, 80, 35, "Menu", 18.7f, Menu, "road-menu", out _);
            // Everything of a hero is done behind this one: it is cut from their own card, and seen before "Menu" is.
            if (!first) RoadCut.Button(Root, 1115, 36, 112, 38, "Heroes", 22, false, () => Look(-1), "road-heroes");
            Step(0);
        }

        /// <summary>What the heroes' screen shows is loaded before it is asked for: everybody's body, blocks and face, his weapons, and the crowd there.</summary>
        void Ahead()
        {
            foreach (var k in RoadKits.All)
            {
                foreach (string key in PaperPiece.Keys(k.Kind)) Art.Preload(key);
                Art.Preload(MaskClimbScreen.MaskArtKeys[k.Kind]);
                for (int arm = 0; arm < k.Arms; arm++)
                {
                    Art.Preload("hero_" + RoadBody.Name(k.Kind, arm));
                    if (k.Arms > 1) Art.Preload(RoadTold.WeaponArt(k.Kind, arm));
                }
            }
            foreach (int k in RoadFight.YardFoes) Art.Preload(RoadKits.Foes[k].Art);
            // The first time Unity looks for what is under the pointer takes .15 to .3 s in the editor: it is had here, before the picture is there.
            if (ran) return;
            ran = true;
            Root.RegisterCallbackOnce<GeometryChangedEvent>(_ =>
            {
                using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = new Vector2(640, 20) })) { move.target = Root; Root.SendEvent(move); }
            });
        }
        static bool ran;

        // --- Who stands here ---

        /// <summary>One of them as he is now, with this weapon in his hand.</summary>
        RoadHero Make(int kind, int arm, int seat)
        {
            var kit = RoadKits.Of(kind);
            var hero = new RoadHero(World, new RoadUnit { Id = seat, Seat = seat, Kind = kind, Kit = kit, Arm = arm, Wide = kit.Wide });
            Fill(hero);
            return hero;
        }

        /// <summary>His level, and what it gives him. Whoever waits to be taken in is as strong as the weakest of the three.</summary>
        void Fill(RoadHero hero)
        {
            var u = hero.Of;
            u.Steps = StepsNow(u.Kind);
            double much = RoadGains.Power(u.Steps);
            u.Hp = u.MaxHp = Math.Round(u.Kit.Hp * much);
            u.Might = u.Kit.Might * much;
        }

        int StepsNow(int kind) => gains.Owns(kind) ? gains.StepsOf(kind) : Math.Max(gains.StepsOf(kind), gains.Weakest);

        /// <summary>He stands on the square, at this place.</summary>
        static void Stand(RoadHero hero, int seat)
        {
            hero.Of.Id = hero.Of.Seat = seat;
            hero.Of.X = RoadTownStage.Stand[seat];
            hero.Stands = RoadTownStage.Feet;
            hero.Big = 1;
            hero.Hop = 0;
            hero.Layer = null;
        }

        RoadTownCard Card(int seat) => new RoadTownCard(street, three[seat], gains, paper, stage, first, () => Ready, Look, Stronger);

        // --- Looking at somebody ---

        /// <summary>Under everything else: a press beside what can be pressed makes everybody who can be looked at give a hop.</summary>
        void Ground()
        {
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            ground.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !Ready) return;
                Sfx.Play("tap");
                if (!first) places.Wink();
                for (int i = 0; i < 3; i++) three[2 - i].Wink(.14f + .07f * i);
            });
        }

        /// <summary>He is pressed: the heroes' screen opens on him (-1: on whoever has something to choose, or leads).</summary>
        void Look(int kind) { if (Ready) Open(new RoadHeroes(kind)); }

        void Open(RoadHeroes on)
        {
            leaving = true;
            Sfx.Play("page");
            GameRoot.I.Go(on, .12f);
        }

        /// <summary>The smith's stall is pressed: the weapon he has now, in the hand it is for. While he works on the next one: whoever has two already.</summary>
        void AtSmith()
        {
            if (!Ready) return;
            if (places.Offer >= 0) { Open(new RoadHeroes(places.Offer, 1)); return; }
            if (gains.Look(1)) RoadStore.Save();
            int has = Array.FindIndex(gains.Arms, a => a > 0);
            foreach (var h in three) if (gains.Arms[h.Of.Kind] > 0) { has = h.Of.Kind; break; }
            if (has >= 0) Open(new RoadHeroes(has)); else places.Wink();
        }

        /// <summary>Somebody has a level more: who rests keeps up, and there is less paper for the rest.</summary>
        void Stronger(int kind)
        {
            foreach (var h in three) Fill(h);
            var rose = new List<int>();
            foreach (int k in gains.Rest)
                if (places.At(k) is RoadHero h)
                {
                    if (gains.Owns(k) && gains.StepsOf(k) > h.Of.Steps) rose.Add(k);
                    Fill(h);
                }
            places.Say();
            foreach (int k in rose) places.Keeps(k);
        }

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            ClimbSettings.Changed -= Cap;
            places.Drop();
            stage.Drop();
            MaskClimbScreen.PaperLook = priorLook;
            Application.targetFrameRate = priorRate;
        }

        /// <summary>The game's name in the night sky, only when it has just been started. Between the tower and what stands in the corner: "Menu", later "Heroes" too.</summary>
        void MakeName()
        {
            float x = first ? 936 : 880, size = first ? 74 : 63;
            title = Ui.Rect(Root, 0, 0, 1280, 200, Color.clear);
            title.usageHints = UsageHints.DynamicTransform;
            for (int i = 4; i >= 0; i--)
            {
                var l = RoadCut.Word(title, x, 56 + i, MaskClimbTitle.GameName, size, i == 0 ? Design.Hex(0xfaf0da) : Design.Hex(0x8a6f56), .5f, true);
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
            if (keys.hKey.wasPressedThisFrame && !first) { Look(-1); return; }
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Go(gains.Next);
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            time += dt;
            way.Step(dt);
            bool live = going <= 0 && menu == null;
            for (int i = 0; i < 3; i++) three[i].Step(dt, cards[i].Step(dt, live));
            places.Step(dt, live);
            stage.Step(dt);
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
            foreach (var h in three) h.Cheer();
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
            // "Back" of the heroes' screen lay in the same place: its second click is not meant for this.
            if (leaving || menu != null || time <= quiet) return;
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
