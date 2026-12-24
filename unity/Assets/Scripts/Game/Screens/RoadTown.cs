using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The town between two fights, and where the game opens (2026-12-24, his "have a better menu, maybe a city like we used to, but everything must be
    /// clear ... need a clear way to progress", and the same evening, over the first one: "I still feel like I see too much info in city. the UI and UX is
    /// still rather complicated"). Four places, each with one word: the three stand on the road, "Heroes" (their own screen, RoadHeroes); before them the
    /// sign to the next fight and who waits there (RoadTownWay); on the square the great paper tree, torn bare, which grows with all paper
    /// ever brought home and brings the new heroes (RoadTownTree, RoadTownBud); and the shop, which sells weapons (RoadTownShop). Who stays at home works
    /// round the trunk (RoadTownWork).
    /// Three rules keep it so. No price, no level and no choice stands in the street: they are a press away, on one kind of page (RoadTownPanel). What
    /// cannot be used yet is not there. And one thing at a time is gold, the next thing to do (Now), all else is plain card.
    /// </summary>
    public sealed class RoadTown : GameScreen
    {
        /// <summary>What the last fight brought, until the town has shown it; the fight that opened with it (-1: none).</summary>
        internal static int Brought, Opened = -1;
        /// <summary>The game's name has hung here since it was started.</summary>
        internal static bool Named;
        /// <summary>So many fights were over when he was last on the heroes' screen (-1: not since the game was started): whoever is strong enough for
        /// the next fight already is sent there once after every fight, if there is paper for a level.</summary>
        internal static int Looked = -1;

        /// <summary>The next thing to do: go, choose a new hero, make one stronger, see what is new in the shop.</summary>
        enum Do { Fight, Hero, Level, Shop }

        readonly RoadGains gains = RoadStore.Gains;
        RoadTownStage stage;
        RoadTownWay way;
        RoadPaper paper;
        /// <summary>The three who go, the one in front first, and on whom the pointer is.</summary>
        readonly RoadHero[] three = new RoadHero[3];
        readonly bool[] over = new bool[3];
        RoadTownStrip team;
        RoadTownTree tree;
        RoadTownBud bud;
        RoadTownShop shop;
        RoadTownWork work;
        VisualElement hud, title;
        RoadMenu menu;
        RoadTownPanel panel;
        ClimbSettingsPanel settings;
        Do lit;
        int priorRate;
        bool priorLook, leaving;
        // `quiet`: until then no press counts. It was meant for what stood there before, a block of the fight or the menu's button. `calm`: until then
        // nothing is gold, what he has brought still flies. `seen`: how much of the town's words is to be seen, none under a page or the menu.
        float going, time, quiet = .45f, calm, glow, seen = 1;

        /// <summary>A press means something here now.</summary>
        bool Ready => !leaving && menu == null && settings == null && panel == null && InputEnabled && time > quiet;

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
            bool came = brought > 0 || before != gains.Won;
            calm = came ? 1.35f : 0;
            int home = Mathf.Max(0, gains.Home - brought - also);
            stage = new RoadTownStage(World);
            tree = new RoadTownTree(World, (float)RoadGains.Grown(home));
            stage.Grown = tree.Grown;
            Ground();
            way = new RoadTownWay(Root, stage, before, gains.Won, () => Go(gains.Next));
            hud = RoadCut.Part(Root, 0, 0, 1280, 720);
            work = new RoadTownWork(World, hud, gains, tree, kind => Make(kind, 0), () => Ready, Look);
            shop = new RoadTownShop(World, hud, gains, came, Goods);
            bud = new RoadTownBud(hud, gains, stage, tree, home, came, Join);
            var kits = gains.Three();
            for (int i = kits.Length - 1; i >= 0; i--)
            {
                int seat = i, kind = kits[i].Kind;
                Stand(three[i] = Make(kind, i), i);
                float x = RoadTownStage.Stand[i];
                RoadCut.Feels(hud, x - 56, RoadTownStage.RoadY(x) - 170, 112, 176, "road-hero-" + kind, on => { over[seat] = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => Look(kind));
            }
            // Before his first fight there is nothing to give them.
            bool first = gains.Fights == 0 && gains.Paper == 0;
            if (!first) team = new RoadTownStrip(hud, (RoadTownStage.Stand[0] + RoadTownStage.Stand[2]) * .5f, 689, 220, "road-heroes", false, () => Look(Now() == Do.Level ? Rising() : -1));
            paper = new RoadPaper(Root, null, gains.Paper - brought - also) { On = !first };
            Ahead();
            // They bring it up the road, where they fought: to the count, and one scrap for every leaf that opens with it.
            paper.Bring(brought, Road, .4f);
            work.Give(caught, paper, 1.1f);
            var leaves = tree.Grow((float)RoadGains.Grown(gains.Home));
            for (int i = 0; i < leaves.Count; i++)
            {
                int leaf = leaves[i];
                paper.Send(Road, tree.Where(leaf), .5f + Mathf.Min(.13f, 1.3f / leaves.Count) * i, () => tree.Open(leaf));
            }
            if (!Named) MakeName();
            Named = true;
            RoadCut.Plate(Root, 1221, 36, 80, 35, "Menu", 18.7f, Menu, "road-menu", out _);
            lit = Now();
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
        static readonly Vector2 Road = new Vector2(300, 610);

        // --- Who stands here ---

        /// <summary>One of them as he is now.</summary>
        RoadHero Make(int kind, int seat)
        {
            var kit = RoadKits.Of(kind);
            var u = new RoadUnit { Id = seat, Seat = seat, Kind = kind, Kit = kit, Arm = gains.Holds[kind], Wide = kit.Wide, Steps = gains.StepsOf(kind) };
            double much = RoadGains.Power(u.Steps);
            u.Hp = u.MaxHp = Math.Round(kit.Hp * much);
            u.Might = kit.Might * much;
            return new RoadHero(World, u) { Plain = true };
        }

        /// <summary>He stands on the road, at this place: the one in front before the others.</summary>
        static void Stand(RoadHero hero, int seat)
        {
            hero.Of.X = RoadTownStage.Stand[seat];
            hero.Stands = RoadTownStage.RoadY(RoadTownStage.Stand[seat]) + 6;
            hero.Big = RoadTownStage.Big;
            hero.Layer = RoadHero.Top + 30 - 10 * seat;
        }

        // --- What comes next ---

        /// <summary>The one thing that is gold: somebody new first, then what makes the three stronger, then what is new in the shop, else the fight.</summary>
        Do Now()
        {
            if (gains.Open && bud.There) return Do.Hero;
            int who = Rising();
            // As long as one of them is under the level the next fight is made for and can be made stronger, that comes before it.
            if (team != null && who >= 0 && (gains.Waits(who) || gains.StepsOf(who) < gains.Next || Looked != gains.Fights)) return Do.Level;
            return shop.Offers ? Do.Shop : Do.Fight;
        }

        /// <summary>For whom he goes to the heroes' screen: who has a skill to choose, else the weakest of the three whose level can be paid (-1: nobody).</summary>
        int Rising()
        {
            int best = -1;
            foreach (var k in gains.Three())
            {
                if (gains.Waits(k.Kind)) return k.Kind;
                if (gains.CanGive(k.Kind) && (best < 0 || gains.StepsOf(k.Kind) < gains.StepsOf(best))) best = k.Kind;
            }
            return best;
        }

        /// <summary>Under everything else: a press beside what can be pressed makes the next thing to do give a hop.</summary>
        void Ground()
        {
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            ground.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !Ready) return;
                Sfx.Play("tap");
                var now = Now();
                if (now == Do.Hero) bud.Wink();
                else if (now == Do.Shop) shop.Wink();
                else if (now == Do.Fight) way.Wink();
                else team.Wink();
            });
        }

        // --- Looking at somebody ---

        /// <summary>He is pressed: the heroes' screen opens on him (-1: on whoever has something to choose, or leads).</summary>
        void Look(int kind) { if (Ready) Open(new RoadHeroes(kind)); }

        void Open(RoadHeroes on)
        {
            leaving = true;
            Sfx.Play("page");
            GameRoot.I.Go(on, .12f);
        }

        // --- The pages ---

        void Page(string title, string line, List<RoadTownPanel.Card> cards, bool small = false)
        {
            Sfx.Play("page");
            panel = new RoadTownPanel(Root, title, line, cards, small, Close);
            paper.Front();
        }

        void Close()
        {
            if (leaving || panel == null) return;
            Sfx.Play("page");
            panel.RemoveFromHierarchy();
            panel = null;
            quiet = time + .3f;
        }

        /// <summary>The tree is in blossom: everybody who is not his yet stands there, and he takes one.</summary>
        void Join()
        {
            if (!Ready) return;
            var cards = new List<RoadTownPanel.Card>();
            foreach (int kind in gains.Away)
                cards.Add(new RoadTownPanel.Card
                {
                    Id = "road-take-" + kind, Name = ClimbBook.MaskNames[kind], Ink = RoadCut.Of(kind), Does = RoadTownThing.Does(kind, 0), Button = "Take",
                    Picture = (on, x, foot, w, h) => RoadTownThing.Picture(on, x, foot, w, h, kind, 0), Press = _ => Take(kind)
                });
            Page(cards.Count > 1 ? "Choose a new hero" : "A new hero", cards.Count > 2 ? "Free. The others come with the next flowers." : cards.Count > 1 ? "Free. The other one comes with the next flower." : "Free", cards);
        }

        /// <summary>He joins: written down, and his own page opens, where he can go along.</summary>
        void Take(int kind)
        {
            if (leaving || !InputEnabled || !gains.Take(kind)) return;
            leaving = true;
            RoadStore.Save();
            PlayLog.RoadDeed("took_in", kind, gains);
            Sfx.Play("levelup");
            GameRoot.I.Go(new RoadHeroes(kind) { New = true }, .16f);
        }

        /// <summary>The shop: the other weapon of every hero he has, each in its hero's hand.</summary>
        void Goods()
        {
            if (!Ready || !shop.Open) return;
            if (gains.Eye()) RoadStore.Save();
            var cards = new List<RoadTownPanel.Card>();
            foreach (int kind in gains.Goods)
            {
                int price = RoadKits.Of(kind).ArmPrice;
                cards.Add(new RoadTownPanel.Card
                {
                    Id = "road-buy-" + kind, Name = RoadTold.Weapon(kind, 1), Ink = RoadCut.Of(kind), Whose = "For " + ClimbBook.MaskNames[kind], Does = RoadTownThing.Does(kind, 1), Button = $"{price} paper",
                    Can = () => gains.Paper >= price, Picture = (on, x, foot, w, h) => RoadTownThing.Picture(on, x, foot, w, h, kind, 1), Press = c => Buy(c, kind, price)
                });
            }
            Page("Shop", "Second weapons. Switch any time.", cards);
        }

        void Buy(RoadTownPanel.Card card, int kind, int price)
        {
            if (leaving || !InputEnabled || panel == null) return;
            if (!gains.Buy(kind)) { Sfx.Play("denied"); panel.No(card); paper.Short(); return; }
            RoadStore.Save();
            PlayLog.RoadDeed("bought", kind, gains);
            Sfx.Play("click");
            paper.Settle();
            panel.Have(card, "Bought");
            panel.Fresh();
            var at = panel.Middle(card);
            paper.Pay(price, () => at, () => Sfx.Play("rare", 1.1f));
            shop.Fresh();
            // He holds it at once: with another weapon he is another body.
            int seat = Array.FindIndex(three, h => h.Of.Kind == kind);
            if (seat < 0) { work.Anew(kind); return; }
            three[seat].Drop();
            Stand(three[seat] = Make(kind, seat), seat);
            three[seat].Step(0, false);
        }

        /// <summary>The fights he has won, to be fought again for their paper.</summary>
        void Earlier()
        {
            if (leaving || menu == null) return;
            menu.RemoveFromHierarchy();
            menu = null;
            var cards = new List<RoadTownPanel.Card>();
            for (int i = 0; i < gains.Won; i++)
            {
                int fight = i;
                RoadTownParty party = null;
                float x = 0, foot = 0;
                cards.Add(new RoadTownPanel.Card
                {
                    Id = "road-fight-" + (fight + 1), Button = $"Fight {fight + 1}", Does = $"Gives {RoadKits.Pays(fight)} paper",
                    Picture = (on, mid, floor, w, h) => { x = mid; foot = floor; party = new RoadTownParty(on, RoadKits.Road[fight].Face, w, h); },
                    Moves = (now, up) => party.Step(x, foot, 1, now, up), Press = _ => Again(fight)
                });
            }
            Page("Earlier fights", "Win one again for more paper", cards, true);
        }

        void Again(int fight)
        {
            if (leaving || !InputEnabled || panel == null) return;
            panel.RemoveFromHierarchy();
            panel = null;
            quiet = 0;
            Go(fight);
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

        /// <summary>The game's name in the empty sky beside the tree, for a moment and only when it has just been started. It stands over the menu too.</summary>
        void MakeName()
        {
            const float x = 243, y = 118, size = 64;
            title = Ui.Rect(Root, 0, 0, 1280, 200, Color.clear);
            title.pickingMode = PickingMode.Ignore;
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
                else if (panel != null) Close();
                else if (menu != null) Back();
                else Menu();
                return;
            }
            if (menu != null || settings != null || panel != null) return;
            if (keys.hKey.wasPressedThisFrame && team != null) { Look(-1); return; }
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Go(gains.Next);
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            time += dt;
            bool live = going <= 0 && menu == null && panel == null;
            // The one gold thing, and its light on what is behind it: it goes out here and comes on there.
            var now = Now();
            bool calls = time >= calm && going <= 0 && (now != Do.Hero || bud.Open);
            glow = Mathf.MoveTowards(glow, calls && lit == now ? 1 : 0, dt <= 0 ? 1 : dt * 5);
            if (glow <= 0) lit = now;
            stage.Sign = lit == Do.Hero ? bud.Light : lit == Do.Level && team != null ? team.Light : lit == Do.Shop ? shop.Light : way.Light;
            seen = Mathf.MoveTowards(seen, menu == null && panel == null ? 1 : 0, dt <= 0 ? 1 : dt * 8);
            stage.SignGlow = glow * seen * (1 + .14f * Mathf.Sin(time * 2.2f));
            bud.Seen = shop.Seen = way.Seen = seen;
            way.Calls = calls && now == Do.Fight;
            way.Step(dt);
            bud.Step(dt, calls && now == Do.Hero);
            shop.Step(dt, calls && now == Do.Shop);
            work.Step(dt, live);
            if (going > 0) Walk(dt);
            int on = live ? Array.IndexOf(over, true) : -1;
            for (int i = 0; i < 3; i++) three[i].Step(dt, i == on);
            if (team != null)
            {
                bool level = calls && now == Do.Level;
                team.Seen = seen;
                team.Over = on >= 0;
                // Pointed at, one says who he is and how strong.
                team.Say(on >= 0 ? $"{ClimbBook.MaskNames[three[on].Of.Kind]}, level {three[on].Of.Steps + 1}" : !level ? "Heroes" : gains.Waits(Rising()) ? "Choose a skill" : "Level up", level);
                team.Step(dt);
            }
            tree.Step(dt);
            stage.Grown = tree.Grown;
            stage.Step(dt);
            panel?.Step(dt);
            paper.Step(dt);
            if (title != null) title.style.opacity = 1 - MaskClimbScreen.Smooth(2.4f, 3.1f, time);
            if (going <= 0) return;
            going += dt;
            // The view sinks to the road they go along.
            float u = MaskClimbScreen.Smooth(0, 1, going / .55f), zoom = 1 + .42f * u, x = Mathf.Lerp(640, 600, u), y = Mathf.Lerp(360, 560, u);
            GameRoot.I.ViewNow(x, y, zoom);
            way.Zoom(zoom, x, y, going);
            hud.style.opacity = 1 - MaskClimbScreen.Smooth(0, .16f, going);
            if (title != null) title.style.opacity = 0;
        }

        /// <summary>They set out along the road.</summary>
        void Walk(float dt)
        {
            foreach (var h in three)
            {
                h.Of.Walking = true;
                h.Of.Walked += 330 * dt;
                h.Of.X += 330 * dt;
                h.Stands = RoadTownStage.RoadY((float)h.Of.X) + 6;
            }
        }

        // --- Leaving ---

        /// <summary>To this fight of the road.</summary>
        void Go(int fight)
        {
            if (!Ready) return;
            leaving = true;
            going = .001f;
            Sfx.Play("click");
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
            if (leaving || menu != null || panel != null || time <= quiet) return;
            Sfx.Play("page");
            var lines = new List<(string, string, bool, Action)> { ("Back", "road-back", true, Back) };
            if (gains.Won > 0) lines.Add(("Earlier fights", "road-earlier", false, Earlier));
            lines.Add(("Settings", "road-settings", false, Settings));
            lines.Add(("Quit", "road-quit", false, Quit));
            menu = new RoadMenu(Root, MaskClimbTitle.GameName, lines.ToArray());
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
                Looked = -1;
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
