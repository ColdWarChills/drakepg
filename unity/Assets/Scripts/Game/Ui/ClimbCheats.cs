using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The designer's cheats (2026-12-22, his "we should add cheats"): one sheet on F8 over the title, the city and the
    /// fight, in the editor and a build started with -dev only (ClimbDev). Start at any floor of any climb with chosen masks,
    /// no damage, clear the floor, a big block, lose; and the save's own: ink, everything open, a new player, his save back.
    /// A climb a cheat touched counts for nothing (MaskClimb.Cheated, ClimbStore).
    /// </summary>
    public static class ClimbCheats
    {
        /// <summary>On until switched off, for every fight started meanwhile.</summary>
        public static bool NoDamage { get; private set; }
        /// <summary>The masks a start wears, in the order of the row, and the order they were chosen in (the oldest goes first).</summary>
        static readonly List<int> worn = new List<int>(), chosen = new List<int>();
        static bool pickedMasks, everything;
        // The last start, for "Climb again" on a cheated climb's end.
        static int startTier, startFloor;
        static ClimbCheatSheet sheet;

        public static bool Up => sheet != null && sheet.panel != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            NoDamage = pickedMasks = everything = false;
            MaskClimb.HardCharges = false;
            startTier = 0;
            sheet = null;
            worn.Clear();
            chosen.Clear();
        }

        /// <summary>Every frame of the title, the city and the fight: F8. True while the sheet is up (the screen takes no keys).</summary>
        public static bool Step(GameScreen screen)
        {
            if (!ClimbDev.On) return false;
            var keys = NoteBox.Busy ? null : Keyboard.current;
            bool f8 = keys != null && keys.f8Key.wasPressedThisFrame;
            if (!Up)
            {
                if (f8) Open(screen);
                return Up;
            }
            // A cue the city shows meanwhile stays under the sheet.
            if (sheet.parent.IndexOf(sheet) != sheet.parent.childCount - 1) sheet.BringToFront();
            if (f8 || keys != null && keys.escapeKey.wasPressedThisFrame) Close(false);
            return true;
        }

        /// <summary>The small word that opens the sheet, in a corner of the title and the city.</summary>
        public static void Word(GameScreen screen, float x, float y, float ax)
        {
            if (!ClimbDev.On) return;
            var hit = Ui.Rect(screen.Root, x - 70 * ax - 6, y - 14, 76, 28, Color.clear);
            hit.name = "cheats-word";
            hit.pickingMode = PickingMode.Position;
            var word = Ui.Text(hit, ax > 0 ? 70 : 6, 14, "Cheats", 15, ClimbSkin.Quiet, true, ax, .5f);
            hit.RegisterCallback<PointerEnterEvent>(_ => word.style.color = ClimbSkin.Gold);
            hit.RegisterCallback<PointerLeaveEvent>(_ => word.style.color = ClimbSkin.Quiet);
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !screen.InputEnabled) return;
                e.StopPropagation();
                Open(screen);
            });
        }

        public static void Open(GameScreen screen)
        {
            if (!ClimbDev.On || Up || !screen.InputEnabled) return;
            if (!pickedMasks)
            {
                worn.Clear();
                worn.AddRange(screen is MaskClimbScreen f ? f.Run.Worn : ClimbStore.LastSetup.Worn);
                chosen.Clear();
                chosen.AddRange(worn);
            }
            (screen as MaskClimbScreen)?.HoldForCheats();
            Sfx.Play("page");
            sheet = new ClimbCheatSheet(screen);
        }

        /// <summary>`play`: the fight goes on even if the sheet was opened from the pause sheet.</summary>
        public static void Close(bool play)
        {
            if (!Up) return;
            var screen = sheet.Over;
            sheet.RemoveFromHierarchy();
            sheet = null;
            (screen as MaskClimbScreen)?.AfterCheats(play);
        }

        // --- Fights ---

        /// <summary>A fight opens: what is switched on goes with it.</summary>
        public static void Enter(MaskClimbScreen screen)
        {
            ClimbStore.Fight = screen.Run;
            // A climb of his own again: "Climb again" is his own too.
            if (!screen.Run.Cheated) startTier = 0;
            if (NoDamage) screen.Run.NoDamage = true;
            Mark(screen);
        }

        // What is switched on, in the corner of the fight, below the place of the boss's bar.
        static void Mark(MaskClimbScreen screen)
        {
            screen.Root.Q("cheats-on")?.RemoveFromHierarchy();
            string on = screen.Run.NoDamage ? "no damage" : MaskClimb.HardCharges ? "hard charges" : null;
            if (on == null) return;
            var tag = new ClimbStrip(screen.Root) { name = "cheats-on", Slant = 0 };
            Ui.Place(tag, 24, 74);
            Ui.Size(tag, 112, 28);
            Ui.Text(tag, 56, 14, on, 15, ClimbSkin.Gold, true, .5f, .5f);
        }

        internal static void SetHardCharges(MaskClimbScreen screen, bool on)
        {
            MaskClimb.HardCharges = on;
            if (screen == null) return;
            Mark(screen);
            sheet?.BringToFront();
        }

        internal static void SetNoDamage(MaskClimbScreen screen, bool on)
        {
            NoDamage = screen.Run.NoDamage = on;
            Mark(screen);
            sheet?.BringToFront();
        }

        internal static IReadOnlyList<int> Worn => worn;
        internal static bool Everything { get => everything; set => everything = value; }

        /// <summary>That mask goes with the next start, in the place of the one chosen longest ago.</summary>
        internal static void Wear(int kind)
        {
            if (worn.Contains(kind)) return;
            int old = chosen[0];
            chosen.RemoveAt(0);
            chosen.Add(kind);
            worn[worn.IndexOf(old)] = kind;
            pickedMasks = true;
        }

        internal static void StartAt(int tier, int floor)
        {
            startTier = tier;
            startFloor = floor;
            var setup = ClimbStore.Progress.Setup(1, worn.ToArray(), 1, ClimbStore.LastSetup.Lead);
            var run = MaskClimb.CheatStart(setup, tier, floor, everything, Environment.TickCount);
            Leave(new MaskClimbScreen(run));
        }

        /// <summary>"Climb again" after a start from the sheet: the same place again. False for a climb of his own.</summary>
        public static bool Again(MaskClimb run)
        {
            if (!run.Cheated || startTier == 0) return false;
            StartAt(startTier, startFloor);
            return true;
        }

        internal static void Leave(GameScreen to)
        {
            Anim.TimeScale = 1;
            GameRoot.I.Go(to);
        }
    }

    /// <summary>The sheet itself: dark, thin lines, everything on it at once.</summary>
    internal sealed class ClimbCheatSheet : VisualElement
    {
        const float X = 90, Y = 44, W = 1100, H = 632, L = 36, R = 736, RW = 328;
        public readonly GameScreen Over;
        readonly Color ink = MaskClimbScreen.InksOf(1).Ink, accent = ClimbSkin.Gold;
        VisualElement body;
        // What the last cheat on the save did, in words.
        string said = "";

        MaskClimbScreen Fight => Over as MaskClimbScreen;

        public ClimbCheatSheet(GameScreen over)
        {
            Over = over;
            name = "climb-cheats";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            var veil = ClimbSkin.Sheet;
            style.backgroundColor = new Color(veil.r * .5f, veil.g * .5f, veil.b * .5f, .78f);
            // Nothing under it is clicked.
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            over.Root.Add(this);
            Fill();
        }

        void Fill()
        {
            Clear();
            body = Ui.Rect(this, X, Y, W, H, Color.clear);
            var c = ClimbSkin.Sheet;
            new ClimbBox(body, 0, 0, W, H, 12).Set(new Color(c.r, c.g, c.b, .985f), new Color(ink.r, ink.g, ink.b, .5f), 1.5f);
            Fonts.Title(Ui.Text(body, L, 40, "Cheats", 36, ink, false, 0, .5f));
            Key(W - L - 150, 21, 150, 38, "Close  (F8)", () => ClimbCheats.Close(false), "cheats-close");
            Ui.Rect(body, R - 18, 84, 1, H - 150, new Color(ink.r, ink.g, ink.b, .2f));

            // Three climbs down, their floors across.
            Head(L, 96, "Start at");
            for (int t = 1; t <= 3; t++)
            {
                int tier = t;
                float y = 116 + (t - 1) * 50;
                Fonts.Title(Ui.Text(body, L, y + 21, ClimbStore.BossName(t), 20, ink, false, 0, .5f));
                for (int f = 1; f <= MaskClimb.Last; f++)
                {
                    int floor = f;
                    Key(L + 152 + (f - 1) * 129, y, 125, 42, f == MaskClimb.Last ? "Boss" : "Floor " + f, () => ClimbCheats.StartAt(tier, floor), $"cheats-start-{t}-{f}");
                }
            }

            Head(L, 290, "Masks");
            Ui.Text(body, L + 90, 291, "a click swaps out the one chosen longest ago", 16, ClimbSkin.Quiet, false, 0, .5f);
            for (int k = 0; k < MaskClimb.Kinds; k++)
            {
                int kind = k;
                Face(L + k % 5 * 134, 310 + k / 5 * 60, 128, 54, kind);
            }

            Head(L, 456, "How strong");
            Key(L, 476, 328, 42, "As by then", () => { ClimbCheats.Everything = false; Fill(); }, "cheats-as-by-then", !ClimbCheats.Everything);
            Ui.Text(body, L + 2, 534, "what a run finds on the way there, by chance", 16, ClimbSkin.Quiet, false, 0, .5f);
            Key(L + 336, 476, 328, 42, "Everything", () => { ClimbCheats.Everything = true; Fill(); }, "cheats-everything", ClimbCheats.Everything);
            Ui.Text(body, L + 338, 534, "top masks and every row card at its best", 16, ClimbSkin.Quiet, false, 0, .5f);

            const float Half = (RW - 8) / 2;
            float at = 96;
            if (Fight != null)
            {
                var run = Fight.Run;
                bool going = run.State == MaskClimb.Phase.Fighting || run.State == MaskClimb.Phase.Waiting;
                Head(R, at, "In this fight");
                Key(R, at + 20, Half, 40, ClimbCheats.NoDamage ? "No damage: on" : "No damage: off", () => { ClimbCheats.SetNoDamage(Fight, !ClimbCheats.NoDamage); Fill(); }, "cheats-no-damage-switch", ClimbCheats.NoDamage);
                Act(R, at + 66, "Clear this floor", going, () => run.CheatClearFloor(), "cheats-clear");
                Act(R, at + 112, "Big block now", going && run.BigSlot < 0, () => run.CheatBigBlock(), "cheats-big");
                Act(R, at + 158, "Kill the masks", going, () => run.CheatLose(), "cheats-lose");
                at += 228;
            }
            else
            {
                Head(R, at, "Every fight");
                at += 88;
            }
            // In a fight beside "No damage", else on its own: a price to feel, not a cheat (MaskClimb.HardCharges).
            bool hard = MaskClimb.HardCharges;
            Key(Fight != null ? R + Half + 8 : R, 116, Fight != null ? Half : RW, 40, hard ? "Hard charges: on" : "Hard charges: off",
                () => { ClimbCheats.SetHardCharges(Fight, !hard); Fill(); }, "cheats-hard-charges", hard, 17);
            Head(R, at, "Save");
            Key(R, at + 20, Half, 40, "+500 ink", () => Saved(ClimbStore.CheatInk(500), "500 ink added"), "cheats-ink");
            Key(R + Half + 8, at + 20, Half, 40, "Open everything", () => Saved(ClimbStore.CheatOpenAll(), "Every climb, mask and place is open"), "cheats-open-all");
            Key(R, at + 66, Half, 40, "Open all depths", () => Saved(ClimbStore.CheatOpenDepths(), "Every depth is open"), "cheats-open-depths");
            Key(R + Half + 8, at + 66, Half, 40, "Start as new player", () => { if (ClimbStore.CheatNewPlayer()) ClimbCheats.Leave(new MaskClimbTitle()); else Saved(false, ""); }, "cheats-new-player", false, 16);
            if (ClimbStore.CanPutBack)
            {
                Key(R, at + 112, RW, 40, "My save back", () => { if (ClimbStore.PutBack()) ClimbCheats.Leave(new MaskClimbTitle()); else Saved(false, ""); }, "cheats-put-back");
                Ui.Text(body, R + 2, at + 170, "as it was on " + ClimbStore.PutBackFrom.ToString("d MMM, HH:mm", System.Globalization.CultureInfo.InvariantCulture) + ", before the cheats", 16, ClimbSkin.Quiet, false, 0, .5f);
            }

            // What is on, in one line along the foot.
            Ui.Rect(body, L, H - 58, W - 2 * L, 1, new Color(ink.r, ink.g, ink.b, .2f));
            var on = new List<string>();
            if (said.Length > 0) on.Add(said);
            if (ClimbCheats.NoDamage) on.Add("No damage is on");
            if (hard) on.Add("Climbs 2 and 3: a charge you don't stop costs a third of a mask");
            if (Fight != null && Fight.Run.Cheated) on.Add("This climb does not count");
            else if (on.Count == 0) on.Add("A climb started or changed here pays nothing and is not kept");
            Ui.Text(body, L, H - 30, string.Join("     ·     ", on), 17, ClimbCheats.NoDamage || said.Length > 0 ? accent : ClimbSkin.Quiet, true, 0, .5f);
        }

        void Saved(bool done, string words)
        {
            said = done ? words : "The save could not be copied first, so nothing was changed";
            (Over as MaskClimbRoom)?.Reread();
            Fill();
        }

        void Head(float x, float y, string text) => Fonts.Title(Ui.Text(body, x, y, text, 22, accent, false, 0, .5f));

        // A cheat in the fight: the sheet goes, so what it does is seen.
        void Act(float x, float y, string text, bool can, Func<bool> act, string id)
        {
            var b = Key(x, y, RW, 40, text, () => { if (!can) return; act(); ClimbCheats.Close(true); }, id);
            if (can) return;
            b.style.opacity = .35f;
            b.pickingMode = PickingMode.Ignore;
        }

        VisualElement Key(float x, float y, float w, float h, string text, Action act, string id, bool on = false, float size = 18)
        {
            var b = Lit(x, y, w, h, act, id, on, out var words);
            Fonts.Title(Ui.Text(b, w * .5f, h * .5f, text, size, words, false, .5f, .5f));
            return b;
        }

        void Face(float x, float y, float w, float h, int kind)
        {
            bool on = false;
            foreach (int k in ClimbCheats.Worn) on |= k == kind;
            var b = Lit(x, y, w, h, () => { ClimbCheats.Wear(kind); Fill(); }, "cheats-mask-" + kind, on, out var words);
            var face = new ClimbMask(b, 21, h * .5f, 34, kind);
            if (!on) face.style.opacity = .6f;
            Ui.Text(b, 40, h * .5f, ClimbMask.Names[kind], 15, words, true, 0, .5f);
        }

        /// <summary>A plain box that lights under the pointer; `on`: filled, the one that is chosen.</summary>
        VisualElement Lit(float x, float y, float w, float h, Action act, string id, bool on, out Color words)
        {
            var b = Ui.Rect(body, x, y, w, h, Color.clear);
            b.name = id;
            b.pickingMode = PickingMode.Position;
            var box = new ClimbBox(b, 0, 0, w, h, 6);
            var c = ClimbSkin.Sheet;
            Color fill = on ? accent : Color.Lerp(c, ink, .05f), line = on ? Color.Lerp(accent, Color.white, .35f) : new Color(ink.r, ink.g, ink.b, .34f);
            words = on ? ClimbSkin.On(accent) : ink;
            box.Set(fill, line, 1.4f);
            b.RegisterCallback<PointerEnterEvent>(_ => box.Set(Color.Lerp(fill, on ? Color.white : accent, .24f), on ? Color.white : accent, 2));
            b.RegisterCallback<PointerLeaveEvent>(_ => box.Set(fill, line, 1.4f));
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !Over.InputEnabled) return;
                e.StopPropagation();
                Sfx.Play("click");
                act();
            });
            return b;
        }
    }
}
