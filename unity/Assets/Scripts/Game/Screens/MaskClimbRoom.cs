using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Between two fights: the city under the tower, won back place by place (2026-12-23, "win it back, place by place"). A pin
    /// stands over each dark place that is open, with what is locked in there on it and its monsters round it: a press is the
    /// fight for it. A place won lights up before his eyes and the next pin drops in. His houses carry dots, the level a mask
    /// begins every run with; ink adds one. His three masks stand on the lit square exactly where the fight's row starts
    /// (worn[2], worn[1], worn[0] left to right); a click on one opens the masks to pick another, any time.
    /// The city and a place lighting up: Fx/MaskClimbRoomTown.cs (places and streets: MaskClimbTownHouse.cs); the pins, their
    /// monsters, the eyes in the dark and the dots: MaskClimbRoomPins.cs; the masks on the square and on their houses:
    /// MaskClimbRoomMasks.cs; two of them put together after a run's second fight: MaskClimbRoomFuse.cs; the two panels: MaskClimbRoomPanel.cs; the ink: MaskClimbRoomInk.cs. Without the city's art it
    /// works on a dark ground.
    /// </summary>
    public sealed partial class MaskClimbRoom : GameScreen
    {
        const int Kinds = MaskClimb.Kinds;
        static ClimbProgress P => ClimbStore.Progress;

        // The row's three places, by worn index (0 nearest the monsters, the right one on the screen).
        readonly int[] slots = new int[3];
        // Freed places the city has not shown yet; the first of them is freed before his eyes from `freshAt` on.
        readonly List<int> fresh = new List<int>();
        float freshAt, freeing = -1;
        float clock;
        bool town, made, paperWas, capped, leaving;
        int priorRate = 60;

        public override void Enter()
        {
            FusedFace.Show((-1, -1));
            // The cream look (F5) is the fight's alone.
            paperWas = MaskClimbScreen.PaperLook;
            MaskClimbScreen.PaperLook = false;
            // The tower fell but the game was closed before the ending was pressed through: the ending comes first, then the
            // city opens fresh. Nothing of it is made until then.
            if (P.EndingOwed)
            {
                Ui.Rect(Root, 0, 0, 1280, 720, ClimbSkin.Sheet);
                MaskClimbScreen.EndingPanel(Root, () => Leave(new MaskClimbRoom()));
                return;
            }
            town = TownHouse.Ready;
            capped = true;
            priorRate = Application.targetFrameRate;
            FrameCap();
            ClimbSettings.Changed += FrameCap;
            using (LoadLog.Time("town: places")) MaskClimbScreen.PreloadPlaces(FightTier);
            // The climb's payoff pictures are drawn on a worker while the room is up, so the climb opens with them done.
            using (LoadLog.Time("town: payoff pictures")) MaskClimbScreen.PreparePictures();
            ClimbMusic.Prepare();
            Array.Copy(ClimbStore.Worn, slots, 3);
            foreach (int k in slots) ClimbStore.MarkSeen(k);
            // What he freed since the last visit is still dark when the city opens.
            foreach (int place in ClimbTown.Order)
            {
                if (!ClimbStore.IsNew(place)) continue;
                held[place] = true;
                fresh.Add(place);
            }
            freshAt = .75f;
            MaskClimbScreen.RowOnScreen(out rowFeet, out wornAt, out wornSide);
            // A click on bare ground puts a panel away.
            Click(Ui.Rect(Root, 0, 0, 1280, 720, Color.clear), () => { });
            using (LoadLog.Time("town: ground")) MakeStage();
            using (LoadLog.Time("town: houses")) MakeHouses();
            using (LoadLog.Time("town: masks")) MakeMasks();
            MakeFuse();
            using (LoadLog.Time("town: pins")) MakePins();
            MakeInk();
            Corners();
            Refresh();
            made = true;
        }

        /// <summary>The climb the next fight will be.</summary>
        static int FightTier => P.TowerOpen ? 3 : ClimbStore.RunGoesOn ? ClimbStore.RunTier : 1;

        /// <summary>A click on a thing. While a place lights up, any click only skips to its end; with a panel open, anything
        /// beside it and the row only closes it.</summary>
        void Click(VisualElement e, Action action, bool withPanel = false)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerDownEvent>(p =>
            {
                if (p.button != 0) return;
                p.StopPropagation();
                // Once the room is on its way out, clicks wait for the next screen.
                if (!InputEnabled) return;
                if (Freeing) Skip();
                else if (panel != null && !withPanel) ClosePanel();
                else action();
            });
        }

        // "Give up this run" and its word, and how much longer it asks.
        VisualElement drop;
        Label dropWord;
        float asking;
        const string DropWords = "Give up this run", DropAsks = "End it now?";

        void Corners()
        {
            Label Key(VisualElement at, float wide, string text)
            {
                Ui.Size(new ClimbStrip(at) { Slant = 9 }, wide, 30);
                var word = Ui.Text(at, wide * .5f, 15, text, 16, ClimbSkin.Quiet, true, .5f, .5f);
                at.RegisterCallback<PointerEnterEvent>(_ => word.style.color = ClimbSkin.Words);
                at.RegisterCallback<PointerLeaveEvent>(_ => word.style.color = ClimbSkin.Quiet);
                return word;
            }
            var title = Ui.Rect(Root, 20, 18, 88, 34, Color.clear);
            title.name = "room-title";
            Key(title, 88, "Title");
            Click(title, ToTitle);
            drop = Ui.Rect(Root, 116, 18, 156, 34, Color.clear);
            drop.name = "room-drop";
            dropWord = Key(drop, 156, DropWords);
            Click(drop, Drop);
            // A test link: the editor and a build started with -dev only (ClimbDev).
            if (ClimbDev.On) ClimbCheats.Word(this, 14, 698, 0);
        }

        int SlotOf(int kind) => kind < 0 ? -1 : Array.IndexOf(slots, kind);

        // --- What he does ---

        /// <summary>The fight for an open place: the view goes into it and turns into the fight.</summary>
        public void Fight(int place)
        {
            if (!InputEnabled || leaving) return;
            if (Freeing) Skip();
            if (!P.OpenPlaces().Contains(place)) return;
            if (FusionUp) { Sfx.Play("denied"); Nudge(fuseStrip); return; }
            ClosePanel();
            ClimbStore.Learn(ClimbLesson.Pin);
            var setup = ClimbStore.FightFor(place);
            ClimbStore.SaveLearned();
            leaving = true;
            InputEnabled = false;
            Tooltip.Hide(null);
            Sfx.Play("swish", .8f);
            var to = pins.Find(p => p.Place == place) is Pin pin ? pin.Court - new Vector2(0, pin.Round * .3f) : new Vector2(640, 360);
            Anim.Float(0, 1, .46f, u => LookInto(to, u), Ease.CubicIn);
            var fight = new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup));
            Anim.After(.22f, () => GameRoot.I.Go(fight, .22f));
        }

        /// <summary>The camera and everything drawn over it go in together, `u` 0 to 1.</summary>
        void LookInto(Vector2 to, float u)
        {
            float zoom = 1 + 1.7f * u;
            var at = Vector2.Lerp(new Vector2(640, 360), to, Mathf.Sqrt(u));
            // Never past the edge of the painting.
            at.x = Mathf.Clamp(at.x, 640 / zoom, 1280 - 640 / zoom);
            at.y = Mathf.Clamp(at.y, 360 / zoom, 720 - 360 / zoom);
            GameRoot.I.ViewNow(at.x, at.y, zoom);
            Root.style.transformOrigin = new TransformOrigin(0, 0);
            Root.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            Root.style.translate = new Translate(640 - at.x * zoom, 360 - at.y * zoom);
        }

        /// <summary>`kind` takes place `slot`; one that stands on another place already trades with it. In a run too: it takes
        /// over the level the other had there.</summary>
        public void Wear(int kind, int slot)
        {
            if (slot < 0 || slot > 2 || !P.Owns(kind) || held[kind]) { Sfx.Play("denied"); if (panel != null) Nudge(panel); return; }
            ClosePanel();
            if (!ClimbStore.Wear(slot, kind)) { Sfx.Play("click"); return; }
            Array.Copy(ClimbStore.Worn, slots, 3);
            Sfx.Play("swish", 1.1f);
            Retarget();
            Refresh();
        }

        /// <summary>Pays for a house's next dot: the rules have it at once, the picture follows the ink to the house.</summary>
        public void LevelUp(int place)
        {
            if (!InputEnabled || flight.Flying) return;
            if (!ClimbStore.AddDot(place)) { Sfx.Play("denied"); if (panel != null) Nudge(panel); return; }
            Sfx.Play("coin");
            SpendInk();
            var from = panelKey != null ? KeyAt : new Vector2(640, 360);
            ShowHouse(place, true);
            SendInk(from, place, () => { Grow(place); Refresh(); });
        }

        /// <summary>Gives up the run that goes on: the first press asks, the second one within three seconds does it.</summary>
        public void Drop()
        {
            if (!ClimbStore.RunGoesOn) return;
            if (asking <= 0) { asking = 3; dropWord.text = DropAsks; Sfx.Play("click"); return; }
            asking = 0;
            ClimbStore.DropRun();
            ForgetFuse();
            Array.Copy(ClimbStore.Worn, slots, 3);
            Sfx.Play("page");
            Retarget();
            // The next fight is a first one again, and so are the monsters.
            MakePins();
            Refresh();
        }

        void ToTitle()
        {
            if (!InputEnabled) return;
            Sfx.Play("click");
            Leave(new MaskClimbTitle());
        }

        void Leave(GameScreen to)
        {
            if (!InputEnabled) return;
            InputEnabled = false;
            Tooltip.Hide(null);
            GameRoot.I.Go(to);
        }

        static void Nudge(VisualElement e) =>
            Anim.Float(0, 1, .3f, u => e.style.translate = new Translate(Mathf.Sin(u * Mathf.PI * 6) * 6 * (1 - u), 0), Ease.Linear);

        /// <summary>Everything on the screen that says what is so now.</summary>
        void Refresh()
        {
            RefreshHouses();
            RefreshRow();
            RefreshDots();
            RefreshInk();
            bool goesOn = ClimbStore.RunGoesOn;
            drop.style.display = goesOn ? DisplayStyle.Flex : DisplayStyle.None;
            if (asking <= 0) dropWord.text = DropWords;
            inkBox.style.left = goesOn ? 280 : 116;
        }

        /// <summary>The save was changed from outside (a cheat): the city shows it as it is now.</summary>
        internal void Reread()
        {
            if (!made) return;
            foreach (int place in ClimbTown.Order) ClimbStore.MarkSeen(place);
            Array.Clear(held, 0, held.Length);
            fresh.Clear();
            freeing = -1;
            ForgetFuse();
            Array.Copy(ClimbStore.Worn, slots, 3);
            Retarget();
            ClosePanel();
            MakePins();
            Refresh();
        }

        // --- Every frame ---

        public override void Tick(float dt)
        {
            if (!made) return;
            clock += dt;
            StepTown(dt);
            StepMasks(dt);
            StepFuse(dt);
            StepPins(dt);
            StepInk(dt);
            if (asking > 0 && (asking -= dt) <= 0) dropWord.text = DropWords;
            StepFresh(dt);
            if (!InputEnabled || ClimbCheats.Step(this)) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            bool on = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            if (Freeing) { if (on || keys.escapeKey.wasPressedThisFrame) Skip(); }
            else if (keys.escapeKey.wasPressedThisFrame) { if (panel != null) ClosePanel(); else ToTitle(); }
        }

        // --- A place freed before his eyes: two seconds, and any press ends them ---

        const float LightAt = .3f, NextPinAt = 1.35f, FreedAt = 2;
        /// <summary>A place is lighting up now.</summary>
        public bool Freeing => freeing >= 0;

        void StepFresh(float dt)
        {
            if (fresh.Count == 0 || panel != null || !InputEnabled || ClimbCheats.Up) return;
            int place = fresh[0];
            if (freeing < 0)
            {
                if (clock < freshAt) return;
                freeing = 0;
                RunOff(place);
                Sfx.Play("swish", 1.2f);
                return;
            }
            float was = freeing;
            freeing += dt;
            if (was < LightAt && freeing >= LightAt)
            {
                held[place] = false;
                ClimbStore.MarkSeen(place);
                Wake(place);
                Tell(place, ClimbTown.NameOf(place), P.WinWords(place));
                Refresh();
            }
            if (was < NextPinAt && freeing >= NextPinAt && fresh.Count == 1) DropPins();
            if (freeing < FreedAt) return;
            freeing = -1;
            fresh.RemoveAt(0);
            freshAt = clock + .1f;
        }

        /// <summary>Everything still to light up is lit now.</summary>
        public void Skip()
        {
            if (!Freeing) return;
            foreach (int place in fresh)
            {
                held[place] = false;
                ClimbStore.MarkSeen(place);
                if (town) houses[place].Lit = 1;
            }
            fresh.Clear();
            freeing = -1;
            toldLeft = Mathf.Min(toldLeft, ClimbStore.FusionOwed ? .3f : 1.2f);
            ClearTaken();
            DropPins();
            Refresh();
        }

        public override void Exit()
        {
            MaskClimbScreen.PaperLook = paperWas;
            if (capped) { ClimbSettings.Changed -= FrameCap; Application.targetFrameRate = priorRate; }
        }

        // The town moves (lamps, smoke, people), so it gets the fight's frames; a driver's own rate stays.
        void FrameCap() { if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate); }

        // --- For the driver ---

        /// <summary>The three worn, by place (0 is the right one on the screen).</summary>
        public int[] Wearing => (int[])slots.Clone();
        /// <summary>The places a pin stands over.</summary>
        public List<int> Open => P.OpenPlaces();
        /// <summary>Everything has come in, nothing is on its way.</summary>
        public bool Settled
        {
            get
            {
                if (!made || clock < 1.6f || fresh.Count > 0 || flight.Flying) return false;
                foreach (var m in figs) if (m.Fly < 1 || m.Face.sprite == null) return false;
                return true;
            }
        }
        /// <summary>Seconds the city has been up.</summary>
        public float Up => clock;
        public void OpenAll() { ClimbStore.UnlockAll(); Reread(); }
    }
}
