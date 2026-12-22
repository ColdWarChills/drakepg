using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Between runs: the city under the tower. It answers one question at a time (2026-12-23, after "City also is just
    /// confusing"): what do I press next? The city sells one thing, its next light; while he can pay for it that key burns gold,
    /// else the key to the climb does, and nothing else on the screen is gold. His three masks stand on the lit square exactly
    /// where the fight's row starts (worn[2], worn[1], worn[0] left to right); a click on one opens the masks to pick another.
    /// The city, its next light and the reward for lighting it: Fx/MaskClimbRoomTown.cs (places and streets:
    /// MaskClimbTownHouse.cs); the masks on the square and on their houses: MaskClimbRoomMasks.cs; the masks panel:
    /// MaskClimbRoomPanel.cs; the rack with the two keys: MaskClimbRoomBar.cs. Without the city's art it works on a dark ground.
    /// </summary>
    public sealed partial class MaskClimbRoom : GameScreen
    {
        const int Kinds = MaskClimb.Kinds;
        static ClimbProgress P => ClimbStore.Progress;

        // The row's three places, by worn index (0 nearest the monsters, the right one on the screen).
        readonly int[] slots = new int[3];
        // How deep a new run starts.
        int depth = 1;
        // The light the rack offers: the next one, or the one whose ink is still on its way.
        ClimbBuy next;
        bool lighting;
        // Masks he has not been shown yet, and when the first of them may be.
        readonly List<int> fresh = new List<int>();
        float freshAt;
        float clock;
        bool town, made, paperWas, capped;
        int priorRate = 60;

        static bool CanPay(ClimbBuy buy) => buy.Price > 0 && buy.Price <= P.Ink;

        public override void Enter()
        {
            // The cream look (F5) is the fight's alone.
            paperWas = MaskClimbScreen.PaperLook;
            MaskClimbScreen.PaperLook = false;
            // Climb 3 was won but the game was closed before its ending was pressed through: the ending comes first, then the
            // room opens fresh. Nothing of the room is made until then.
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
            bool goesOn = ClimbStore.RunGoesOn;
            using (LoadLog.Time("town: places")) MaskClimbScreen.PreloadPlaces(goesOn ? ClimbStore.RunTier : 1);
            // The climb's payoff pictures are drawn on a worker while the room is up, so the climb opens with them done.
            using (LoadLog.Time("town: payoff pictures")) MaskClimbScreen.PreparePictures();
            ClimbMusic.Prepare();
            Array.Copy((goesOn ? ClimbStore.RunSetup : ClimbStore.LastSetup).Worn, slots, 3);
            depth = Mathf.Clamp(ClimbStore.DepthOf(1), 1, P.RunDepth);
            next = P.NextLight(slots);
            // A mask won since the last visit: its house wakes before his eyes, then it is shown.
            for (int k = 0; k < Kinds; k++)
            {
                if (!ClimbStore.IsNew(k)) continue;
                if (SlotOf(k) >= 0) { ClimbStore.MarkSeen(k); continue; }
                held[k] = true;
                fresh.Add(k);
            }
            // The first whole run won: the bell lights, and with it deeper runs are open.
            if (ClimbStore.BellIsNew) { held[ClimbTown.Bell] = true; fresh.Add(ClimbTown.Bell); }
            freshAt = 1.3f;
            MaskClimbScreen.RowOnScreen(out rowFeet, out wornAt, out wornSide);
            // A click on bare ground puts the masks panel away.
            Click(Ui.Rect(Root, 0, 0, 1280, 720, Color.clear), () => { });
            using (LoadLog.Time("town: ground")) MakeStage();
            using (LoadLog.Time("town: houses")) MakeHouses();
            using (LoadLog.Time("town: masks")) MakeMasks();
            using (LoadLog.Time("town: rack")) MakeRack();
            Corners();
            Refresh();
            made = true;
        }

        /// <summary>A click on a thing. With the masks panel open, anything beside it, the row and the keys below only closes it.</summary>
        void Click(VisualElement e, Action action, bool withPanel = false)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerDownEvent>(p =>
            {
                if (p.button != 0) return;
                p.StopPropagation();
                // Once the room is on its way out, clicks wait for the next screen.
                if (!InputEnabled) return;
                if (panel != null && !withPanel) ClosePanel();
                else action();
            });
        }

        void Corners()
        {
            var title = Ui.Rect(Root, 20, 18, 88, 34, Color.clear);
            title.name = "room-title";
            Ui.Size(new ClimbStrip(title) { Slant = 9 }, 88, 30);
            var word = Ui.Text(title, 44, 15, "Title", 16, ClimbSkin.Quiet, true, .5f, .5f);
            title.RegisterCallback<PointerEnterEvent>(_ => word.style.color = ClimbSkin.Words);
            title.RegisterCallback<PointerLeaveEvent>(_ => word.style.color = ClimbSkin.Quiet);
            Click(title, ToTitle);
            // A test link: the editor and a build started with -dev only (ClimbDev).
            if (ClimbDev.On) ClimbCheats.Word(this, 14, 698, 0);
        }

        int SlotOf(int kind) => kind < 0 ? -1 : Array.IndexOf(slots, kind);

        // --- What he does ---

        /// <summary>Pays for the next light: the rules have it at once, the picture follows the ink to its house.</summary>
        public void LightNext()
        {
            // While the ink is on its way the rack still shows the light it paid for: a double click never buys a second one.
            if (!InputEnabled || lighting || next.Price <= 0) return;
            ClosePanel();
            var told = P.Told(next);
            int at = next.At;
            bool dark = !LitNow(at);
            if (!ClimbStore.TakeLight(next)) { Sfx.Play("denied"); Nudge(rack); return; }
            lighting = true;
            held[at] = dark;
            if (dark && next.Mask >= 0) fresh.Add(next.Mask);
            Sfx.Play("coin");
            SpendInk();
            SendInk(at, () =>
            {
                lighting = false;
                held[at] = false;
                Wake(at);
                Tell(at, told.Name, told.Line);
                freshAt = clock + 1.5f;
                Refresh(true);
            });
            Refresh();
        }

        /// <summary>The key to the climb: on with the run he left at a boss, else a new run from the first climb.</summary>
        public void Climb()
        {
            if (!InputEnabled) return;
            var setup = ClimbStore.RunSetup;
            if (setup == null)
            {
                setup = ClimbStore.NewRun(slots, depth);
                if (!P.Allowed(setup)) { Sfx.Play("denied"); Nudge(rack); return; }
                ClimbStore.Remember(setup);
            }
            Sfx.Play("swish");
            Leave(new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup)));
        }

        /// <summary>`kind` takes place `slot`; one that stands on another place already trades with it.</summary>
        public void Wear(int kind, int slot)
        {
            if (ClimbStore.RunGoesOn || slot < 0 || slot > 2 || !P.Owns(kind)) { Sfx.Play("denied"); if (panel != null) Nudge(panel); return; }
            int from = SlotOf(kind);
            ClosePanel();
            if (from == slot) { Sfx.Play("click"); return; }
            if (from >= 0) slots[from] = slots[slot];
            slots[slot] = kind;
            ClimbStore.Remember(ClimbStore.NewRun(slots, depth));
            Sfx.Play("swish", 1.1f);
            Retarget();
            if (!lighting) next = P.NextLight(slots);
            Refresh();
        }

        void PickDepth(int to)
        {
            if (to < 1 || to > P.RunDepth) { Sfx.Play("denied"); return; }
            depth = to;
            ClimbStore.Remember(ClimbStore.NewRun(slots, depth));
            Sfx.Play("click");
            Refresh();
            Tooltip.Again(stepper);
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

        /// <summary>Everything on the screen that says what is so now; `slide`: the rack moves on to the next light.</summary>
        void Refresh(bool slide = false)
        {
            if (!lighting) next = P.NextLight(slots);
            RefreshHouses();
            RefreshRow();
            RefreshRack(slide);
        }

        /// <summary>The save was changed from outside (a cheat): the room shows it as it is now.</summary>
        internal void Reread()
        {
            if (!made) return;
            for (int k = 0; k < Kinds; k++) { ClimbStore.MarkSeen(k); held[k] = false; }
            ClimbStore.MarkSeen(ClimbTown.Bell);
            held[ClimbTown.Bell] = false;
            fresh.Clear();
            MakeClimbSide();
            if (Array.Exists(slots, k => !P.Owns(k))) { Array.Copy(ClimbStore.LastSetup.Worn, slots, 3); Retarget(); }
            depth = Mathf.Clamp(depth, 1, P.RunDepth);
            ClosePanel();
            Refresh();
        }

        // --- Every frame ---

        public override void Tick(float dt)
        {
            if (!made) return;
            clock += dt;
            StepTown(dt);
            StepMasks(dt);
            StepRack(dt);
            StepFresh();
            if (!InputEnabled || ClimbCheats.Step(this)) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) { if (panel != null) ClosePanel(); else ToTitle(); }
            else if (panel == null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) Climb();
        }

        /// <summary>Something else is asked, or about to be: the panel, or a mask he has not seen. Nothing below burns until then.</summary>
        bool Asked => panel != null || fresh.Count > 0;

        /// <summary>One mask he has not seen at a time: its house wakes, then the panel shows it.</summary>
        void StepFresh()
        {
            if (fresh.Count == 0 || panel != null || lighting || clock < freshAt || !InputEnabled || ClimbCheats.Up) return;
            int k = fresh[0];
            if (held[k])
            {
                held[k] = false;
                Wake(k);
                freshAt = clock + .9f;
                if (k == ClimbTown.Bell)
                {
                    ClimbStore.MarkSeen(k);
                    fresh.RemoveAt(0);
                    Tell(k, "Deeper runs", "Harder, and more ink");
                    MakeClimbSide();
                }
                Refresh();
                return;
            }
            fresh.RemoveAt(0);
            toldLeft = Mathf.Min(toldLeft, .3f);
            ShowMask(k, true);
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
        public ClimbBuy Next => next;
        /// <summary>Everything has come in, nothing is on its way.</summary>
        public bool Settled
        {
            get
            {
                if (!made || clock < 1.6f || lighting) return false;
                foreach (var m in figs) if (m.Fly < 1 || m.Face.sprite == null) return false;
                return true;
            }
        }
        /// <summary>Seconds the city has been up.</summary>
        public float Up => clock;
        public void OpenAll() { ClimbStore.UnlockAll(); Reread(); }
        /// <summary>A new run may start at depths 1 to 4.</summary>
        public void OpenDepths() { for (int t = 1; t <= 3; t++) ClimbStore.OpenDepths(t, 4); Reread(); }
    }
}
