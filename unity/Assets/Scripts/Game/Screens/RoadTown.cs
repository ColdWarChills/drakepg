using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The town between two fights, and where the game opens (2026-12-24, his "have a better menu, maybe a city like we used to,
    /// but everything must be clear ... need a clear way to progress"). The three stand on its square, each over his card: paper
    /// makes him stronger (RoadTownCard). At its foot lies the road with its ten fights, the next one under the gold sign "Go"
    /// (RoadTownWay). "Go": they hop, the view sinks to the road, and they are on it (RoadScreen).
    /// In its middle stands the great paper tree the monsters tore apart (his "some other meta loop ... rebuild the world tree ... just gotta have the
    /// direction"): what the last fight brought, won or lost, flies to the count and up into its crown, leaf by leaf (RoadTownTree), and the
    /// whole town lights up with it (RoadTownStage). Its buds open one after the other with two things in each: he takes one
    /// (RoadTownBud), the other lies in the shop (RoadTownShop). Who stays at home works round the trunk (RoadTownWork).
    /// One rule for all of it: a picture is pressed to be looked at, gold to have it. Whoever is pressed, a weapon too, leads to the heroes'
    /// own screen (RoadHeroes).
    /// </summary>
    public sealed class RoadTown : GameScreen
    {
        /// <summary>What the last fight brought, until the town has shown it; the fight that opened with it (-1: none).</summary>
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
        RoadTownTree tree;
        RoadTownBud bud;
        RoadTownShop shop;
        RoadTownWork work;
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
            // And what those at home have caught meanwhile.
            var caught = (int[])gains.Caught.Clone();
            Array.Clear(gains.Caught, 0, gains.Caught.Length);
            int also = 0;
            foreach (int n in caught) also += n;
            also = Mathf.Clamp(also, 0, gains.Paper - brought);
            Brought = 0;
            Opened = -1;
            // Then there are only the three, the bare tree, the road and "Go".
            first = gains.Fights == 0 && gains.Paper == 0;
            int home = Mathf.Max(0, gains.Home - brought - also);
            stage = new RoadTownStage(World);
            tree = new RoadTownTree(World, (float)RoadGains.Grown(home));
            stage.Grown = tree.Grown;
            Ground();
            way = new RoadTownWay(Root, stage, before, gains.Won, Go, first);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.style.transformOrigin = new TransformOrigin(0, 0);
            street = Ui.Rect(hud, 0, 0, 1280, 720, Color.clear);
            paper = new RoadPaper(Root, null, gains.Paper - brought - also) { On = !first };
            shop = new RoadTownShop(World, street, gains, () => Ready, Show);
            work = new RoadTownWork(World, street, gains, stage, tree, kind => Make(kind, gains.Holds[kind], 0), () => Ready, Look);
            var kits = gains.Three();
            for (int i = kits.Length - 1; i >= 0; i--)
            {
                three[i] = Make(kits[i].Kind, gains.Holds[kits[i].Kind], i);
                Stand(three[i], i);
                cards[i] = Card(i);
            }
            // Over everybody: while it is open it is what he looks at.
            bud = new RoadTownBud(Ui.Rect(hud, 0, 0, 1280, 720, Color.clear), gains, stage, tree, home, first, () => Ready, Show, Took, Flies, Landed);
            shop.Asked = bud.Wink;
            Ahead();
            // They bring it up from the road, where they fought: to the count, and one scrap for every leaf that opens with it.
            paper.Bring(brought, Road, .4f);
            work.Give(caught, paper, 1.1f);
            var leaves = tree.Grow((float)RoadGains.Grown(gains.Home));
            for (int i = 0; i < leaves.Count; i++)
            {
                int leaf = leaves[i];
                paper.Send(Road, tree.Where(leaf), .5f + Mathf.Min(.13f, 1.3f / leaves.Count) * i, () => tree.Open(leaf));
            }
            bud.Fill(home < gains.Home ? .95f : 0);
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
        static readonly Vector2 Road = new Vector2(300, 640);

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
            hero.Big = RoadTownStage.Big;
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
                for (int i = 0; i < 3; i++) three[2 - i].Wink(.07f * i);
                work.Wink(.1f);
                bud.Wink();
                shop.Wink(.3f);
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

        /// <summary>Something in a bud or in the shop is pressed (RoadThing): the mask himself, or whose weapon it is with it in his hand.</summary>
        void Show(int thing) { if (Ready) Open(new RoadHeroes(RoadThing.Kind(thing), RoadThing.IsArm(thing) ? 1 : -1)); }

        // --- A gift of the tree ---

        /// <summary>He has taken this one: it is his, and written down, before it has flown anywhere.</summary>
        void Took(int thing)
        {
            RoadStore.Save();
            int kind = RoadThing.Kind(thing);
            PlayLog.RoadDeed(thing == RoadThing.Pile ? "took_paper" : RoadThing.IsArm(thing) ? "took_weapon" : "took_mask", Mathf.Max(0, kind), gains);
            Sfx.Play("equip");
            if (thing >= 0 && !RoadThing.IsArm(thing)) work.Expect(kind);
            if (gains.Shop.Length > 0) shop.Expect(gains.Shop[gains.Shop.Length - 1]);
        }

        /// <summary>Where it flies: a weapon to whoever holds it, a mask to the place he works at, paper to the count; the other one into the shop.</summary>
        Vector2 Flies(int thing, bool taken)
        {
            if (!taken) return RoadTownShop.Door;
            if (thing == RoadThing.Pile) return RoadPaper.Home;
            int kind = RoadThing.Kind(thing);
            if (!RoadThing.IsArm(thing)) return work.Where(kind);
            foreach (var h in three) if (h.Of.Kind == kind) return h.At;
            return work.At(kind)?.At ?? RoadTownStage.Tree;
        }

        void Landed(int thing, bool taken)
        {
            if (leaving) return;
            if (!taken) { shop.Arrive(thing); return; }
            // What still flies to the count adds itself.
            if (thing == RoadThing.Pile) { paper.Say(paper.Shown + RoadGains.PileIs); Sfx.Play("paper_light"); return; }
            int kind = RoadThing.Kind(thing);
            if (!RoadThing.IsArm(thing)) { work.Arrive(kind); return; }
            int seat = Array.FindIndex(three, h => h.Of.Kind == kind);
            // The paper for his next level is still on its way to him: he changes when it is there.
            if (seat >= 0 && cards[seat].Busy) { Anim.After(.1f, () => Landed(thing, true)); return; }
            Sfx.Play("levelup");
            if (seat < 0) { work.Anew(kind); return; }
            // With another weapon he is another body.
            var had = cards[seat];
            had.Drop();
            three[seat].Drop();
            three[seat] = Make(kind, gains.Holds[kind], seat);
            Stand(three[seat], seat);
            cards[seat] = Card(seat);
            cards[seat].Follows(had);
            three[seat].Step(0, cards[seat].Step(0, false));
            three[seat].Paid();
            stage.Discs[seat].Shone = 1;
        }

        /// <summary>Somebody has a level more: who rests keeps up.</summary>
        void Stronger(int kind)
        {
            foreach (var h in three) Fill(h);
            foreach (int k in gains.Rest)
                if (work.At(k) is RoadHero h)
                {
                    int was = h.Of.Steps;
                    Fill(h);
                    if (h.Of.Steps <= was) continue;
                    h.Wink();
                    work.Rises(k, $"Level {h.Of.Steps + 1}", .15f);
                }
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

        /// <summary>The game's name in the empty sky beside the tree, only when it has just been started. The count of his paper stands over it.</summary>
        void MakeName()
        {
            const float x = 243, size = 64;
            float y = first ? 82 : 118;
            title = Ui.Rect(Root, 0, 0, 1280, 200, Color.clear);
            title.usageHints = UsageHints.DynamicTransform;
            for (int i = 4; i >= 0; i--)
            {
                var l = RoadCut.Word(title, x, y + i, MaskClimbTitle.GameName, size, i == 0 ? Design.Hex(0xfaf0da) : Design.Hex(0x8a6f56), .5f, true);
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
            way.Under = Array.Exists(three, h => gains.StepsOf(h.Of.Kind) < gains.Next);
            way.Step(dt);
            bool live = going <= 0 && menu == null;
            // First of all: whoever comes out of it is stood up below in the same frame.
            bud.Hush = work.Tells;
            bud.Step(dt, live);
            // While two things hang there to choose from, only their "Take" and the sign are gold.
            shop.Rests = bud.Waits;
            // What rises over the one in front keeps clear of the thing that hangs beside him, and what rises over the others of his.
            foreach (var c in cards) { c.Quiet = bud.Waits; c.Aside = bud.Waits ? -84 : 0; }
            for (int i = 0; i < 3; i++) three[i].Step(dt, cards[i].Step(dt, live));
            tree.Step(dt);
            work.Step(dt, live);
            shop.Step(dt, live);
            stage.Grown = tree.Grown;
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
