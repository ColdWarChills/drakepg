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
    /// inn with who may come along (RoadTownPlaces). One rule for all of it: a picture is pressed to be looked at, gold to pay. Who is
    /// pressed opens his page on the right (RoadTownPage), shows on the square what his blocks do (RoadTownShow), and the rest of
    /// the city sinks into the dusk until it is closed.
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
        RoadTownShow show;
        // Whose page is open (-1: nobody's); `tries`: it is about the smith's weapon and he holds it to try; `comes`: he comes along, and one
        // of the three has to say that he stays (-1: no).
        RoadTownPage page;
        readonly List<RoadTownPage> closing = new List<RoadTownPage>();
        int about = -1, comes = -1, forged = -1;
        bool tries, first;
        float dusk;
        Vector2 eye;
        VisualElement hud, street, leaf, title, plate;
        RoadMenu menu;
        ClimbSettingsPanel settings;
        int priorRate;
        bool priorLook, leaving;
        // `quiet`: until then no press counts. It was meant for what stood there before, a block of the fight or the menu's button.
        float going, time, quiet = .45f, goal;

        /// <summary>A press means something here now.</summary>
        bool Ready => !leaving && menu == null && settings == null && InputEnabled && time > quiet && leapt < 0;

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
            first = gains.Fights == 0 && gains.Paper == 0;
            // He has fought enough for the town's next place: it stands up before him.
            bool opened = gains.Open();
            if (opened) RoadStore.Save();
            stage = new RoadTownStage(World);
            Ground();
            way = new RoadTownWay(Root, stage, before, gains.Won, Go);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.style.transformOrigin = new TransformOrigin(0, 0);
            street = Ui.Rect(hud, 0, 0, 1280, 720, Color.clear);
            leaf = Ui.Rect(hud, 0, 0, 1280, 720, Color.clear);
            paper = new RoadPaper(Root, null, gains.Paper - brought) { On = !first };
            places = new RoadTownPlaces(World, street, gains, stage, opened ? gains.Town : 0, brought > 0 ? 1.5f : 1, kind => Make(kind, gains.Holds[kind], 0), () => Ready, AtSmith, Look);
            var kits = gains.Three();
            for (int i = kits.Length - 1; i >= 0; i--)
            {
                three[i] = Make(kits[i].Kind, gains.Holds[kits[i].Kind], i);
                Stand(three[i], i);
                cards[i] = Card(i);
            }
            show = new RoadTownShow(World, Ui.Rect(hud, 0, 0, 1280, 720, Color.clear), () => three);
            Ahead();
            // They bring it up from the road, where they fought.
            paper.Bring(brought, new Vector2(300, 640), .4f);
            if (!Named) MakeName();
            Named = true;
            plate = RoadCut.Plate(Root, 1221, 36, 80, 35, "Menu", 18.7f, Menu, "road-menu", out _);
            Step(0);
        }

        /// <summary>What a press may ask for is loaded before it comes: everybody's blocks and face, and the other weapon with the body that holds it.</summary>
        void Ahead()
        {
            foreach (var k in RoadKits.All)
            {
                if (!gains.Goes(k.Kind) && !(gains.Inn && gains.There(k.Kind))) continue;
                foreach (string key in PaperPiece.Keys(k.Kind)) Art.Preload(key);
                Art.Preload(MaskClimbScreen.MaskArtKeys[k.Kind]);
                if (gains.Arms[k.Kind] == 0 && places.Offer != k.Kind) continue;
                for (int arm = 0; arm < 2; arm++) { Art.Preload(RoadTold.WeaponArt(k.Kind, arm)); Art.Preload("hero_" + RoadBody.Name(k.Kind, arm)); }
            }
            // The first page since the game was started takes a moment, and so does the first time Unity looks for what is under the
            // pointer (.15 to .3 s in the editor): both are had here, before the picture is there.
            if (ran) return;
            ran = true;
            new RoadTownPage(leaf, Now(three[0].Of.Kind), 1, false, _ => { }, () => { }, _ => { }, () => { }).Close(true);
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

        /// <summary>Him, wherever he stands.</summary>
        RoadHero Him(int kind) => Array.Find(three, h => h.Of.Kind == kind) ?? places.At(kind);

        /// <summary>He takes this weapon in his hand: it is another body, so another one stands there in the same moment.</summary>
        void Arm(int kind, int arm)
        {
            var old = Him(kind);
            if (old == null || old.Of.Arm == arm) return;
            show.Stop();
            var now = Make(kind, arm, old.Of.Seat);
            int seat = Array.IndexOf(three, old);
            old.Drop();
            if (seat >= 0) { Stand(now, seat); three[seat] = cards[seat].Hero = now; }
            else places.Change(kind, now);
            now.Paid();
        }

        // --- Looking at somebody ---

        /// <summary>Under everything else: a press beside what can be pressed closes the page; without one, all that can be looked at gives a hop.</summary>
        void Ground()
        {
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            ground.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !Ready) return;
                if (page != null) { Close(); return; }
                Sfx.Play("tap");
                if (!first) places.Wink();
                for (int i = 0; i < 3; i++) three[2 - i].Wink(.14f + .07f * i);
            });
        }

        /// <summary>He is pressed: his page. If it is open already, he shows his block once more.</summary>
        void Look(int kind)
        {
            if (!Ready) return;
            if (page != null && about == kind && !tries && comes < 0) { page.Again(); return; }
            Shut();
            about = kind;
            if (!gains.Goes(kind) && gains.Look(2)) RoadStore.Save();
            PlayLog.RoadDeed("looked", kind, gains);
            Sfx.Play("page");
            Open(1, false);
            Shows(1);
        }

        /// <summary>The smith's stall is pressed: the weapon he has now, in the hand it is for. While he works on the next one: the page of
        /// whoever has two already.</summary>
        void AtSmith()
        {
            if (!Ready) return;
            if (gains.Look(1)) RoadStore.Save();
            int kind = places.Offer;
            if (kind < 0)
            {
                int has = forged >= 0 ? forged : Array.FindIndex(gains.Arms, a => a > 0);
                foreach (var h in three) if (forged < 0 && gains.Arms[h.Of.Kind] > 0) { has = h.Of.Kind; break; }
                if (has >= 0) Look(has); else places.Wink();
                return;
            }
            if (page != null && tries) { page.Again(); return; }
            Shut();
            about = kind;
            tries = places.Tried = true;
            Arm(kind, 1);
            PlayLog.RoadDeed("tried", kind, gains);
            Sfx.Play("equip");
            Open(1, false);
            Shows(1);
        }

        /// <summary>What his page says now.</summary>
        RoadTownPage.About Now(int kind)
        {
            var kit = RoadKits.Of(kind);
            int steps = StepsNow(kind);
            double much = RoadGains.Power(steps);
            var a = new RoadTownPage.About { Kind = kind, Arm = tries ? 1 : gains.Holds[kind], Steps = steps, Might = kit.Might * much, Hp = kit.Hp * much };
            void Price(int cost)
            {
                a.Gold = cost == 0 ? "Free" : $"{cost} paper";
                a.Can = () => gains.Paper >= cost && paper.Shown >= cost;
            }
            if (tries) { a.Smith = true; Price(gains.ArmPrice); }
            else if (comes == kind) a.Asks = "Who stays here?";
            else if (!gains.Owns(kind)) Price(gains.GuestPrice);
            else if (!gains.Goes(kind)) a.Gold = "Take along";
            else a.Weapons = gains.Arms[kind] > 0;
            return a;
        }

        /// <summary>`told`: the block it speaks of; `still`: it was open already.</summary>
        void Open(int told, bool still)
        {
            page?.Close(true);
            page = new RoadTownPage(leaf, Now(about), told, still, Shows, Press, Hold, Close);
        }

        void Shows(int size)
        {
            if (Him(about) is RoadHero h && leapt < 0) show.Play(h, size);
        }

        /// <summary>His page is closed, and everything is as it was before it: the weapon he only tried lies on its card again.</summary>
        void Close()
        {
            if (page == null) return;
            Sfx.Play("tap", .85f);
            Shut();
        }

        void Shut()
        {
            if (page == null) return;
            page.Close();
            closing.Add(page);
            page = null;
            int was = about;
            about = -1;
            Asks(-1);
            show.Stop();
            if (!tries) return;
            tries = places.Tried = false;
            Arm(was, gains.Holds[was]);
        }

        // --- Paying, taking along ---

        /// <summary>The gold on his page.</summary>
        void Press()
        {
            if (!Ready || page == null) return;
            int kind = about, told = page.Told;
            if (tries)
            {
                int cost = gains.ArmPrice;
                if (!gains.Forge(kind)) { Short(); return; }
                RoadStore.Save();
                PlayLog.RoadDeed("bought", kind, gains);
                Sfx.Play("click");
                forged = kind;
                tries = false;
                places.Sold();
                Paid(cost, kind, () => Sfx.Play("rare", 1.1f));
                Cards();
                Open(told, true);
            }
            else if (!gains.Owns(kind))
            {
                int cost = gains.GuestPrice;
                if (!gains.TakeIn(kind)) { Short(); return; }
                RoadStore.Save();
                PlayLog.RoadDeed("took_in", kind, gains);
                Sfx.Play("click");
                Paid(cost, kind, () => Sfx.Play("levelup"));
                Asks(kind);
            }
            else if (!gains.Goes(kind)) { Sfx.Play("click"); Asks(kind); }
        }

        void Short()
        {
            Sfx.Play("denied");
            page.No();
            paper.Short();
        }

        /// <summary>The paper flies to him, and he swells in his light when it is there.</summary>
        void Paid(int cost, int kind, Action then)
        {
            void There()
            {
                if (Him(kind) is RoadHero h) h.Paid();
                then();
            }
            if (cost <= 0) { There(); return; }
            paper.Settle();
            paper.Pay(cost, () => Him(kind) is RoadHero h ? h.At : new Vector2(640, 300), There);
        }

        /// <summary>He comes along (-1: nobody): one of the three says that he stays here.</summary>
        void Asks(int kind)
        {
            if (comes == kind) return;
            comes = kind;
            for (int i = 0; i < 3; i++)
            {
                int seat = i;
                cards[i].Stays = kind < 0 ? (Action)null : () => Stays(seat);
            }
            if (page != null) Open(page.Told, true);
        }

        /// <summary>He takes the other weapon in his hand.</summary>
        void Hold(int arm)
        {
            if (!Ready || page == null || !gains.Hold(about, arm)) return;
            RoadStore.Save();
            PlayLog.RoadDeed("holds", about, gains);
            Sfx.Play("equip");
            Arm(about, arm);
            Cards();
            Open(page.Told, true);
            Shows(page.Told);
        }

        void Cards() { foreach (var c in cards) c.Say(); }

        /// <summary>Somebody has a level more: who rests keeps up, and an open page says his new numbers.</summary>
        void Stronger(int kind)
        {
            foreach (var h in three) Fill(h);
            foreach (int k in gains.Rest) if (places.At(k) is RoadHero h) Fill(h);
            if (page != null) Open(page.Told, true);
        }

        // --- One comes, one stays: they leap past each other ---

        sealed class Leap { public RoadHero Who; public Vector2 From, To; public float Big, Grows, High; }
        readonly List<Leap> leaps = new List<Leap>();
        const float LeapTime = .55f;
        float leapt = -1;

        void Stays(int seat)
        {
            if (!Ready || comes < 0) return;
            int goes = comes, stays = three[seat].Of.Kind, at = places.PlaceOf(goes);
            RoadHero comer = places.At(goes), old = three[seat];
            if (at < 0 || !gains.Swap(goes, stays)) return;
            RoadStore.Save();
            PlayLog.RoadDeed("took_along", goes, gains);
            Shut();
            leaps.Clear();
            var kits = gains.Three();
            var were = (RoadHero[])three.Clone();
            for (int i = 0; i < 3; i++)
            {
                var h = three[i] = kits[i].Kind == goes ? comer : Array.Find(were, o => o.Of.Kind == kits[i].Kind);
                float x = RoadTownStage.Stand[i];
                if (h == comer) leaps.Add(new Leap { Who = h, From = places.PlaceAt(at), To = new Vector2(x, RoadTownStage.Feet), Big = RoadTownPlaces.Far, Grows = 1, High = 150 });
                else if (Mathf.Abs((float)h.Of.X - x) > 1) leaps.Add(new Leap { Who = h, From = new Vector2((float)h.Of.X, RoadTownStage.Feet), To = new Vector2(x, RoadTownStage.Feet), Big = 1, Grows = 1, High = 34 });
            }
            leaps.Add(new Leap { Who = old, From = new Vector2((float)old.Of.X, RoadTownStage.Feet), To = places.PlaceAt(at), Big = 1, Grows = RoadTownPlaces.Far, High = 96 });
            comer.Layer = RoadHero.Top + 40;
            places.Comes(at, old);
            leapt = 0;
            back = (at, old);
            Sfx.Play("whoosh", 1.1f);
        }
        (int at, RoadHero who) back;

        void Leaps(float dt)
        {
            if (leapt < 0) return;
            leapt += dt;
            float u = Mathf.Clamp01(leapt / LeapTime), go = MaskClimbScreen.Smooth(0, 1, u);
            foreach (var l in leaps)
            {
                l.Who.Of.X = Mathf.Lerp(l.From.x, l.To.x, go);
                l.Who.Stands = Mathf.Lerp(l.From.y, l.To.y, go);
                l.Who.Big = Mathf.Lerp(l.Big, l.Grows, go);
                l.Who.Hop = 4 * l.High * go * (1 - go);
            }
            if (u < 1) return;
            leapt = -1;
            places.Settle(back.at, back.who);
            for (int i = 0; i < 3; i++) Stand(three[i], i);
            foreach (var c in cards) c.Drop();
            for (int i = 2; i >= 0; i--) cards[i] = Card(i);
            foreach (var l in leaps) if (l.Who != back.who) { l.Who.Paid(); stage.Discs[l.Who.Of.Seat].Shone = 1; }
            Sfx.Play("paper_land", .9f);
            Sfx.Play("rare", 1.1f);
            GameRoot.I.Kick(0, 3);
        }

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            ClimbSettings.Changed -= Cap;
            show.Clear();
            places.Drop();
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
                else if (comes >= 0) Asks(-1);
                else if (page != null) Close();
                else Menu();
                return;
            }
            if (menu != null || settings != null) return;
            // Alt and Enter together are the window's, not his answer; with a page open it is not the road he looks at.
            if (page == null && !keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Go(gains.Next);
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            time += dt;
            way.Step(dt);
            bool live = going <= 0 && menu == null && leapt < 0;
            Leaps(dt);
            Dims(dt);
            for (int i = 0; i < 3; i++)
            {
                var h = three[i];
                // Who is asked whether he stays is in the light, and so is he whose page it is.
                stage.Discs[i].Dark = h.Dark = cards[i].Dark = comes >= 0 || h.Of.Kind == about ? 0 : dusk;
                h.Step(dt, cards[i].Step(dt, live));
            }
            places.Step(dt, dusk, about, live);
            show.Step(dt);
            stage.Step(dt);
            page?.Step(dt);
            for (int i = closing.Count - 1; i >= 0; i--) if (!closing[i].Step(dt)) closing.RemoveAt(i);
            paper.Step(dt);
            if (title != null) title.style.opacity = 1 - dusk;
            if (going <= 0) return;
            going += dt;
            // The view sinks to the road they go along.
            float u = MaskClimbScreen.Smooth(0, 1, going / .55f), zoom = 1 + .42f * u, x = Mathf.Lerp(640, Mathf.Clamp(goal, 460, 820), u), y = Mathf.Lerp(360, 560, u);
            GameRoot.I.ViewNow(x, y, zoom);
            way.Zoom(zoom, x, y);
            hud.style.opacity = 1 - MaskClimbScreen.Smooth(0, .16f, going);
            if (title != null) title.style.opacity = Mathf.Min(1 - dusk, hud.style.opacity.value);
        }

        /// <summary>A page is open: all but whom it is about sinks into the dusk, and the light goes with him.</summary>
        void Dims(float dt)
        {
            dusk = Mathf.MoveTowards(dusk, page != null ? 1 : 0, dt * 6);
            if (page != null)
            {
                var h = Him(about);
                var at = comes >= 0 || h == null ? new Vector2(RoadTownStage.Stand[1], RoadTownStage.Feet) : new Vector2((float)h.Of.X, h.Stands ?? RoadTownStage.Feet);
                eye = dusk < .2f ? at : Vector2.Lerp(eye, at, 1 - Mathf.Exp(-14 * dt));
            }
            stage.Eye = eye;
            stage.Dusk = dusk * (comes >= 0 ? .45f : .62f);
        }

        // --- Leaving ---

        /// <summary>To this fight of the road.</summary>
        void Go(int fight)
        {
            if (!Ready) return;
            Shut();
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
