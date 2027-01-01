using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The town between two fights, and where the game opens (2026-12-24, his "maybe a city like we used to, but everything must be clear"; begun again on 2026-12-25
    /// after his six pictures of other games: "they all are really clear and understandable. the current one that we have looks like it's a 5 year old
    /// kindergarden project ... it's not clear and it's confusing"). It is built the way those games do it: a town in the last sun, everybody with his name and
    /// level under him, along the top a thin strip with the five places, and at the lower right how far he is and the red banner that goes to the next fight (RoadDock).
    /// The buildings can be pressed themselves. The great tree in the middle grows with all paper ever brought home and brings the new heroes (RoadTownTree,
    /// RoadTownBud); who stays at home stands by it (RoadTownWork). All heroes, the shop, the tree and the fights are pages over it (IRoadPage), one hero's own page is a
    /// screen of its own (RoadHeroes) with the same strip.
    /// </summary>
    public sealed class RoadTown : GameScreen
    {
        /// <summary>What the last fight brought, until the town has shown it; what he has read on the heroes' page by then, so that only the tree still has to grow by it;
        /// the fight that opened with it (-1: none).</summary>
        internal static int Brought, Grows, Opened = -1;

        /// <summary>The heroes' page says how much he has by now: the town does not count it up once more.</summary>
        internal static void Read(RoadGains gains)
        {
            Grows += Brought;
            foreach (int c in gains.Caught) Grows += c;
            Brought = 0;
            Array.Clear(gains.Caught, 0, gains.Caught.Length);
        }
        /// <summary>The game's name has hung here since it was started.</summary>
        internal static bool Named;

        readonly RoadGains gains = RoadStore.Gains;
        readonly RoadPlace first;
        RoadTownStage stage;
        RoadPaper paper;
        RoadDock dock;
        /// <summary>The three who go, the one in front first, their names under them, and on whom the pointer is.</summary>
        readonly RoadHero[] three = new RoadHero[3];
        readonly RoadKit.NamePlate[] names = new RoadKit.NamePlate[3];
        readonly bool[] over = new bool[3];
        readonly VisualElement[] feel = new VisualElement[3];
        /// <summary>Those of them who are on their way to another place.</summary>
        readonly List<RoadTownFlight> flights = new List<RoadTownFlight>();
        /// <summary>He has pressed for the new hero while the blossom was still opening.</summary>
        bool asks;
        /// <summary>Who has just come out of the tree, while it is asked who goes home for him (-1: nobody).</summary>
        int taken = -1;
        /// <summary>Who has just joined the three, until when that is said over his head, and the green word there.</summary>
        int joined = -1;
        float told;
        RoadKit.Tag joins;
        const float Tells = 3.5f;
        RoadTownTree tree;
        RoadTownBud bud;
        RoadTownWork work;
        // What stands in the picture and moves with the view: names and what feels the pointer, and over them the tree's bud and its sign.
        VisualElement hud, street, pages, title;
        RoadMenu menu;
        RoadChoice choice;
        IRoadPage page;
        // Who has come into the team just before this town was made (-1: nobody).
        int fresh = -1;
        RoadSettings settings;
        int priorRate;
        bool priorLook, leaving, overTree, overShop;
        // `quiet`: until then no press counts, it was meant for what stood there before. `near`: how far the view has gone to the tree.
        float going, time, quiet = .45f, near;
        Vector3 view = new Vector3(640, 360, 1);

        /// <summary>The end of a climb over it, and in how many seconds it opens by itself (under 0: it does not).</summary>
        RoadSummit summit;
        float ends = -1;

        public RoadTown() : this(RoadPlace.Town) { }

        /// <summary>It opens in this place: from the heroes' screen he goes straight to the shop. `summit`: the end of the climb opens at once. `asks`: at the tree it is asked at once whom to
        /// choose (he comes from the page of one it offers).</summary>
        internal RoadTown(RoadPlace at, bool summit = false, bool asks = false)
        {
            (first, this.asks) = (at, asks);
            // By itself only once, when what the last fight brought has flown to the tree.
            if (gains.Climbed && summit || gains.Top && gains.Told == 0) ends = gains.Told == 0 ? 2.4f : .3f;
        }

        /// <summary>A press means something here now.</summary>
        bool Ready => !leaving && menu == null && settings == null && choice == null && summit == null && InputEnabled && time > quiet;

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

            int brought = Mathf.Clamp(Brought, 0, gains.Paper), before = Opened > 0 && Opened == gains.Won ? Opened - 1 : -1;
            // And what those at home have caught meanwhile.
            var caught = (int[])gains.Caught.Clone();
            Array.Clear(gains.Caught, 0, gains.Caught.Length);
            // (Only what will fly in here: not of one who goes along by now, and no more than he has not spent on the heroes' page yet.)
            int also = 0;
            for (int k = 0; k < caught.Length; k++) also += caught[k] = gains.Owns(k) && !gains.Goes(k) ? Mathf.Clamp(caught[k], 0, gains.Paper - brought - also) : 0;
            int home = Mathf.Max(0, gains.Home - brought - also - Grows);
            bool came = brought + Grows > 0 || before >= 0;
            Brought = Grows = 0;
            Opened = -1;
            stage = new RoadTownStage(World, gains.Shops);
            tree = new RoadTownTree(World, (float)RoadGains.Grown(home));
            Ground();
            hud = RoadCut.Part(Root, 0, 0, 1280, 720);
            hud.style.transformOrigin = new TransformOrigin(0, 0);
            hud.usageHints = UsageHints.GroupTransform;
            RoadCut.Feels(hud, 470, 118, 462, 372, "road-tree", on => { overTree = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, Tree);
            street = RoadCut.Part(hud, 0, 0, 1280, 720);
            RoadCut.Feels(street, 938, 226, 334, 316, "road-stall", on => { overShop = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (!Ready) return; stage.Nudge(); dock.Press(RoadPlace.Shop); });
            // Its shutters are down: until when stands between its sign and the lock, over the heads of those who are at home.
            if (!gains.Shops) new RoadKit.NamePlate(street, 1097, 342).Say($"Opens after {RoadGains.ShopFrom} fights");
            work = new RoadTownWork(street, gains, kind => Make(kind, 0), () => Ready, Look);
            bud = new RoadTownBud(hud, gains, tree, home, came, Tree);
            var kits = gains.Three();
            for (int i = 0; i < 3; i++) names[i] = new RoadKit.NamePlate(street, RoadTownStage.Stand[i] - 5, RoadTownStage.Floor(i) + 16);
            for (int i = kits.Length - 1; i >= 0; i--)
            {
                Stand(three[i] = Make(kits[i].Kind, i), i);
                Feels(i);
            }
            Names();
            pages = RoadCut.Part(Root, 0, 0, 1280, 720);
            dock = new RoadDock(Root, gains, RoadPlace.Town, () => Ready, To, Onward, Menu);
            // Before his first fight there is nothing to count.
            paper = new RoadPaper(Root, null, gains.Paper - brought - also) { On = gains.Fights > 0 || gains.Paper > 0 };
            Ahead();
            // They bring it: to the count, and one scrap for every leaf that opens with it.
            paper.Bring(brought, Road, .4f);
            work.Give(caught, paper, 1.1f);
            var leaves = tree.Grow((float)RoadGains.Grown(gains.Home));
            for (int i = 0; i < leaves.Count; i++)
            {
                int leaf = leaves[i];
                paper.Send(Road, tree.Where(leaf), .5f + Mathf.Min(.13f, 1.3f / leaves.Count) * i, () => tree.Open(leaf));
            }
            if (before >= 0) dock.Comes(before);
            if (first != RoadPlace.Town) { Open(first); near = first == RoadPlace.Tree ? 1 : 0; }
            else if (!Named) MakeName();
            Named = true;
            Step(0);
        }

        /// <summary>Where the paper comes from that they bring: the three themselves.</summary>
        static readonly Vector2 Road = new Vector2(258, 470);

        /// <summary>What its pages and the heroes' screen show is loaded before it is asked for.</summary>
        void Ahead()
        {
            foreach (var k in RoadKits.All)
            {
                string key = RoadKit.Key(k.Kind);
                foreach (string piece in PaperPiece.Keys(k.Kind)) Art.Preload(piece);
                Art.Preload("ui_face_" + key);
                Art.Preload("ui_shape_" + key);
                for (int arm = 0; arm < k.Arms; arm++)
                {
                    Art.Preload("hero_" + RoadBody.Name(k.Kind, arm));
                    if (k.Arms > 1) Art.Preload(RoadTold.WeaponArt(k.Kind, arm));
                }
                for (int i = 1; i < 5; i++) Art.Preload($"ui_talent_{key}_{i}");
            }
            // The heroes' page lies in the wood; and the next fight, with whoever waits there.
            RoadStage.ReadIn(0);
            var next = gains.Stop(gains.Next);
            if (next.Place > 0) RoadStage.ReadIn(next.Place, next.Around);
            foreach (int kind in next.Comes()) RoadFoe.Preload(kind);
            foreach (int k in RoadFight.YardFoes) RoadFoe.Preload(k);
            Art.Preload("bg_road_shop");
            Art.Preload("bg_road_map");
            Art.Preload("bg_road_heroes");
            // The crowds that have a picture: the map shows those he has reached, the end of a climb the first one of the next.
            for (int i = 0; i <= gains.Next; i++) RoadCrowd.Ahead(gains.Stop(i));
            RoadCrowd.Ahead(gains.Waiting);
            // Stone's third weapon and both of the hyena's and of the hare's put things of their own on the road, on the heroes' page too.
            foreach (string thing in new[] { "road_pan", "road_face", "road_box", "road_box_open", "road_box_spring", "road_box_head",
                "road_stamp_base", "road_stamp_grip", "road_stamp_print", "road_bell", "road_bell_leg", "road_plane", "road_plane_eyes" }) Art.Preload(thing);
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

        /// <summary>One of them as he is now, at ease.</summary>
        RoadHero Make(int kind, int seat)
        {
            var kit = RoadKits.Of(kind);
            var u = new RoadUnit { Id = seat, Seat = seat, Kind = kind, Kit = kit, Arm = gains.Holds[kind], Wide = kit.Wide, Steps = gains.StepsOf(kind) };
            double much = RoadGains.Power(u.Steps);
            u.Hp = u.MaxHp = Math.Round(kit.Hp * much);
            u.Might = kit.Might * much;
            return new RoadHero(World, u) { Rests = true };
        }

        /// <summary>He stands at this place: whoever stands nearer is before the others (the llama's needle reaches as far as the next one).</summary>
        static void Stand(RoadHero hero, int seat)
        {
            hero.Of.X = RoadTownStage.Stand[seat];
            hero.Stands = RoadTownStage.Floor(seat);
            hero.Big = RoadTownStage.Big;
            int before = 0;
            for (int i = 0; i < RoadTownStage.Stand.Length; i++) if (RoadTownStage.Floor(i) < RoadTownStage.Floor(seat)) before++;
            hero.Layer = RoadHero.Top + 10 + 10 * before;
        }

        /// <summary>The top of whoever stands at this place, the hare's ears too.</summary>
        float TopOf(int seat) => RoadTownStage.Floor(seat) - (RoadTownStage.High + three[seat].Ears) * RoadTownStage.Big;

        /// <summary>Whoever stands at this place feels the pointer.</summary>
        void Feels(int seat)
        {
            feel[seat]?.RemoveFromHierarchy();
            over[seat] = false;
            int kind = three[seat].Of.Kind;
            feel[seat] = RoadCut.Feels(street, RoadTownStage.Stand[seat] - 68, TopOf(seat), 136, RoadTownStage.Floor(seat) - TopOf(seat) + 16 + RoadKit.NamePlate.High, "road-hero-" + kind, on => { over[seat] = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => Look(kind));
        }

        /// <summary>Under each of the three his name and his level; over whoever has just joined them, for a moment, that he has.</summary>
        void Names()
        {
            joins?.RemoveFromHierarchy();
            joins = null;
            for (int i = 0; i < 3; i++)
            {
                int kind = three[i].Of.Kind;
                names[i].Say(ClimbBook.MaskNames[kind], $"Level {gains.StepsOf(kind) + 1}");
                if (kind == joined && time < told) joins = new RoadKit.Tag(street, RoadTownStage.Stand[i], TopOf(i) - 32) { Word = "Joins the team" };
            }
        }

        /// <summary>Under everything else: a press beside what can be pressed makes the Fight banner give a hop.</summary>
        void Ground()
        {
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            ground.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !Ready) return;
                Sfx.Play("tap");
                if (page == null) dock.Wink();
            });
        }

        // --- The places ---

        /// <summary>The strip leads there.</summary>
        void To(RoadPlace at)
        {
            Open(at);
            if (at == RoadPlace.Tree) Join();
        }

        void Open(RoadPlace at)
        {
            if (at == RoadPlace.Tree) bud.Now();
            page?.Drop();
            dock.At = at;
            page = at == RoadPlace.Shop ? new RoadShopPage(pages, gains, paper, () => Ready, Bought, Look, () => dock.Press(RoadPlace.Tree)) : at == RoadPlace.Tree ? new RoadTreePage(pages, gains, () => bud.Open, Join)
                : at == RoadPlace.Fights ? new RoadFightsPage(pages, gains, () => Ready, Go, () => dock.Press(RoadPlace.Heroes)) : at == RoadPlace.Heroes ? new RoadHeroesPage(pages, gains, () => Ready, Look, Swap, fresh) : (IRoadPage)null;
            fresh = -1;
            // What lies in the shop has been seen now.
            dock.Say();
            if (title != null && page != null) { title.RemoveFromHierarchy(); title = null; }
        }

        /// <summary>He is pressed, in the street or on a page: his own page opens.</summary>
        void Look(int kind)
        {
            if (!Ready) return;
            Sfx.Play("page");
            leaving = true;
            GameRoot.I.Go(new RoadHeroes(kind), .12f);
        }

        /// <summary>"Swap" beside one of the three on the heroes' page: who of those at home fights instead of him.</summary>
        void Swap(int goes)
        {
            if (!Ready) return;
            Sfx.Play("page");
            choice = RoadStay.Instead(Root, gains, goes, comes => Swaps(comes, goes), Shut);
        }

        /// <summary>He has said who. In the street behind the page stand three others now as well: the town is made anew, as on the way back from a hero's own page, and on this one the new one's place leaps.</summary>
        void Swaps(int comes, int goes)
        {
            if (leaving || choice == null || !gains.Swap(comes, goes)) return;
            RoadStore.Save();
            PlayLog.RoadDeed("took_along", comes, gains);
            Sfx.Play("whoosh", 1.1f);
            leaving = true;
            GameRoot.I.Go(new RoadTown(RoadPlace.Heroes) { fresh = comes }, .12f);
        }

        /// <summary>The tree, its bud or its sign is pressed: its page, or whom to choose if it is in blossom.</summary>
        void Tree()
        {
            if (!Ready) return;
            if (dock.At == RoadPlace.Tree) { if (bud.Open) Join(); else bud.Wink(); return; }
            dock.Press(RoadPlace.Tree);
        }

        /// <summary>It is in blossom: those it offers now, three at the most, stand there, each a dark shape first that turns over at once, and he takes one.</summary>
        void Join()
        {
            if (!Ready) return;
            // It is just opening: then, at once.
            asks = !bud.Open && gains.Open && page is RoadTreePage;
            if (!bud.Open) return;
            var cards = new List<RoadChoice.Card>();
            var offered = gains.Offered;
            foreach (int k in offered)
            {
                int kind = k;
                cards.Add(new RoadChoice.Card
                {
                    Id = "road-take-" + kind, Name = ClimbBook.MaskNames[kind], Small = RoadKit.Role(kind), SmallMark = RoadKit.RoleMark(kind), Does = RoadTownThing.Brings(kind), Key = "ui_deed_" + RoadKit.Key(kind), Kind = kind, Turns = true,
                    Mark = "Free", Button = offered.Count > 1 ? "Choose" : "Take " + ClimbBook.MaskNames[kind], Press = () => Take(kind)
                });
            }
            Sfx.Play("page");
            choice = new RoadChoice(Root, cards.Count > 1 ? "Choose a new hero" : "A new hero", cards.Count > 2 ? "The tree brings the others later" : cards.Count > 1 ? "The tree brings the other one later" : null, cards, Shut, 0, null, "tree");
        }

        /// <summary>"Back" on a choice: nothing changes.</summary>
        void Shut()
        {
            if (leaving || choice == null) return;
            Sfx.Play("page");
            choice.RemoveFromHierarchy();
            choice = null;
            quiet = time + .3f;
        }

        /// <summary>He joins: written down, and the next page asks who of the four goes home.</summary>
        void Take(int kind)
        {
            if (leaving || !InputEnabled || choice == null || !gains.Take(kind)) return;
            RoadStore.Save();
            PlayLog.RoadDeed("took_in", kind, gains);
            Sfx.Play("levelup");
            taken = kind;
            choice.RemoveFromHierarchy();
            choice = RoadStay.Ask(Root, gains, kind, true, Settle, () => Settle(kind));
        }

        /// <summary>He has said who goes home, one of the three or the new one himself. It is written down first; then it is to be seen in the town: the new one
        /// comes out of the blossom, a dark shape that turns over on its way, and lands where he belongs; whoever stays goes through the air to the tree; who has
        /// another place in the row now hops there. Nothing of it holds up a press.</summary>
        void Settle(int stays)
        {
            if (leaving || choice == null || taken < 0) return;
            int comes = taken;
            taken = -1;
            choice.RemoveFromHierarchy();
            choice = null;
            quiet = time + .3f;
            Sfx.Play("whoosh");
            bud.Taken();
            Open(RoadPlace.Town);
            // The ground under the blossom, and how high he is over it.
            var under = new Vector2(RoadTownBud.Heart.x, RoadTownStage.Tree.y);
            float air = under.y - RoadTownBud.Heart.y - 25;
            const float small = .25f, wait = .12f;
            if (stays == comes || !gains.Swap(comes, stays)) work.Comes(comes, under, air, small, 30, wait, true);
            else
            {
                RoadStore.Save();
                PlayLog.RoadDeed("took_along", comes, gains);
                foreach (var f in flights) f.End();
                flights.Clear();
                var were = (RoadHero[])three.Clone();
                var kits = gains.Three();
                for (int i = 0; i < kits.Length; i++)
                {
                    int kind = kits[i].Kind, was = Array.FindIndex(were, h => h.Of.Kind == kind);
                    var plate = names[i];
                    if (was < 0)
                    {
                        Stand(three[i] = Make(kind, i), i);
                        var one = three[i];
                        plate.style.opacity = 0;
                        flights.Add(new RoadTownFlight(one, under, air, small, 40, wait, 1, () => { one.Paid(); plate.style.opacity = 1; }));
                        one.TurnsOver(wait + .45f, "rare");
                        one.Step(0, false);
                    }
                    else if (was != i)
                    {
                        var from = new Vector2((float)were[was].Of.X, were[was].Stands ?? 0);
                        Stand(three[i] = were[was], i);
                        plate.style.opacity = 0;
                        flights.Add(new RoadTownFlight(three[i], from, 0, three[i].Big, 46, .10f, .55f, () => plate.style.opacity = 1));
                    }
                    Feels(i);
                }
                var home = Array.Find(were, h => h.Of.Kind == stays);
                home.Drop();
                work.Comes(stays, new Vector2((float)home.Of.X, home.Stands ?? 0), 0, RoadTownStage.Big, 190, 0, false);
                joined = comes;
                told = time + 1.1f + Tells;
            }
            Names();
            // His other weapon lies in the shop now, and the tree swells for the next one.
            dock.Say();
        }

        /// <summary>A second weapon is his: he holds it at once, and with another weapon he is another body.</summary>
        void Bought(int kind)
        {
            dock.Say();
            Names();
            int seat = Array.FindIndex(three, h => h.Of.Kind == kind);
            if (seat < 0) { work.Anew(kind); return; }
            flights.RemoveAll(f => f.Of == three[seat]);
            names[seat].style.opacity = 1;
            three[seat].Drop();
            Stand(three[seat] = Make(kind, seat), seat);
            three[seat].Step(0, false);
        }

        // --- The picture ---

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            ClimbSettings.Changed -= Cap;
            MaskClimbScreen.PaperLook = priorLook;
            Application.targetFrameRate = priorRate;
        }

        /// <summary>The game's name in the sky, for a moment and only when it has just been started.</summary>
        void MakeName()
        {
            const float x = 640, y = 82, size = 58;
            title = Ui.Rect(Root, 0, 0, 1280, 200, Color.clear);
            title.pickingMode = PickingMode.Ignore;
            title.usageHints = UsageHints.DynamicTransform;
            var l = RoadCut.Word(title, x, y, MaskClimbTitle.GameName, size, Design.Hex(0xfbf0d8), .5f, true);
            l.style.letterSpacing = 3;
            RoadKit.Hard(l, 2.4f);
        }

        public override void Tick(float dt)
        {
            if (InputEnabled && !leaving)
            {
                var keys = NoteBox.Busy ? null : Keyboard.current;
                if (keys != null) Keys(keys);
            }
            Step(Mathf.Min(dt, .05f));
        }

        void Keys(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings != null) settings.Close();
                else if (choice != null) choice.Back();
                else if (summit != null) summit.Back();
                else if (menu != null) Back();
                else if (page != null) { if (!page.Back()) dock.Press(RoadPlace.Town); }
                else Menu();
                return;
            }
            if (!Ready) return;
            if (keys.hKey.wasPressedThisFrame) { dock.Press(RoadPlace.Heroes); return; }
            // The red banner, on every page that has it. (Alt and Enter together are the window's, not his answer.)
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Onward();
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            time += dt;
            bool live = !leaving && menu == null && choice == null && settings == null && summit == null;
            if (ends >= 0 && page == null && Ready && (ends -= dt) < 0) Summit();
            summit?.Step(dt);
            near = Mathf.MoveTowards(near, page is RoadTreePage ? 1 : 0, dt / .42f);
            float u = MaskClimbScreen.Smooth(0, 1, near);
            bud.Over = live && overTree;
            bud.Sign = 1 - Mathf.Clamp01(u * 1.6f);
            bud.Step(dt);
            if (asks && !(page is RoadTreePage)) asks = false;
            else if (asks && bud.Open) Join();
            work.Off = new Vector2(760 * u, 0);
            work.Step(dt, live && page == null);
            if (going > 0) Walk(dt);
            foreach (var h in three) h.Off = new Vector2(-190, 40) * u;
            flights.RemoveAll(f => f.Step(dt));
            int on = live && page == null ? Array.IndexOf(over, true) : -1;
            for (int i = 0; i < 3; i++)
            {
                names[i].Lit = three[i].Pointed = i == on;
                three[i].Step(dt, i == on);
            }
            if (told > 0 && time >= told) { told = 0; Names(); }
            tree.Step(dt);
            stage.Step(dt, live && page == null && overShop);
            page?.Step(dt);
            choice?.Step(dt);
            menu?.Step(dt);
            dock.Step(dt);
            paper.Step(dt);
            if (title != null) title.style.opacity = 1 - MaskClimbScreen.Smooth(2.6f, 3.3f, time);
            // The view: near the tree while its page is open, along the road when they set out.
            var to = new Vector3(Mathf.Lerp(640, 838.6f, u), Mathf.Lerp(360, 352, u), 1 + .45f * u);
            if (going > 0)
            {
                going += dt;
                float g = MaskClimbScreen.Smooth(0, 1, going / .55f);
                to = new Vector3(640 + 60 * g, 360 + 40 * g, 1 + .25f * g);
                dock.Gone = paper.Gone = MaskClimbScreen.Smooth(0, .3f, going);
                hud.style.opacity = 1 - MaskClimbScreen.Smooth(0, .16f, going);
                if (title != null) title.style.opacity = 0;
            }
            street.style.opacity = 1 - Mathf.Clamp01(u * 2);
            street.style.display = u >= .5f ? DisplayStyle.None : DisplayStyle.Flex;
            if (to == view) return;
            view = to;
            GameRoot.I.ViewNow(to.x, to.y, to.z);
            hud.style.scale = new Scale(new Vector3(to.z, to.z, 1));
            hud.style.translate = new Translate(640 - to.x * to.z, 360 - to.y * to.z);
        }

        // --- The end of a climb ---

        /// <summary>The Fight banner: the next fight, and with all ten won the next climb.</summary>
        void Onward()
        {
            if (gains.Top || ends >= 0) { if (Ready) Summit(); }
            else Go(gains.Next);
        }

        void Summit()
        {
            ends = -1;
            bool fresh = gains.Told == 0;
            if (fresh) { gains.Told = 1; RoadStore.Save(); }
            if (page != null) Open(RoadPlace.Town);
            Sfx.Play(fresh ? "victory" : "page");
            dock.Banner = false;
            summit = new RoadSummit(Root, gains, fresh, Stay, Again);
        }

        /// <summary>He stays: the banner says "Climb 2" until he goes.</summary>
        void Stay()
        {
            if (leaving || summit == null) return;
            Sfx.Play("page");
            summit.RemoveFromHierarchy();
            summit = null;
            dock.Banner = true;
            quiet = time + .3f;
        }

        /// <summary>From the foot again: the map shows who resists whom in the first of them.</summary>
        void Again()
        {
            if (leaving || summit == null || !gains.Again()) return;
            // (Where all fights are open they stay it.)
            if (RoadTry.On) gains.Won = RoadKits.Road.Length;
            RoadStore.Save();
            PlayLog.RoadDeed("climbs_" + (gains.Climb + 1), gains.Three()[0].Kind, gains);
            Leave(new RoadTown(RoadPlace.Fights));
        }

        /// <summary>They set out along the road.</summary>
        void Walk(float dt)
        {
            foreach (var h in three)
            {
                h.Of.Walking = true;
                h.Of.Walked += 330 * dt;
                h.Of.X += 330 * dt;
            }
        }

        // --- Leaving ---

        /// <summary>To this fight of the road.</summary>
        void Go(int fight)
        {
            if (!Ready) return;
            leaving = true;
            Sfx.Play("click");
            if (page != null) { GameRoot.I.Go(new RoadScreen(fight), .24f); return; }
            going = .001f;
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
            // "Back" of the page before lay in the same place: its second click is not meant for this.
            if (!Ready) return;
            Sfx.Play("page");
            menu = new RoadMenu(Root, MaskClimbTitle.GameName, ("Back", "road-back", true, Back), ("Settings", "road-settings", false, Settings), ("Quit", "road-quit", false, Quit));
            if (!ClimbDev.On) return;
            menu.Small(RoadTry.On ? "Back to your own game" : "All fights open", "road-try", () => { RoadTry.Turn(); Leave(new RoadTown()); return ""; });
            menu.Small("The old climb", "road-old", () => { Leave(new MaskClimbTitle()); return ""; });
            // (With all fights open nothing of it is his, and there would be nothing to start over: he reads "All you won is gone" and has lost nothing.)
            if (RoadTry.On) return;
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
            settings = new RoadSettings(Root, () => settings = null);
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
