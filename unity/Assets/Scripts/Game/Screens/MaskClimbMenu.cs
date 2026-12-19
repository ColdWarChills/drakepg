using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    /// <summary>
    /// Before a climb: which climb (open or locked, its boss, wins and best time), which three masks to wear (owned ones big
    /// and clickable, locked ones dimmed with what wins them; hover or pick one for its four levels), and Climb. The same
    /// dark look and fonts as the climb's own overlays. A small test button opens everything.
    /// </summary>
    public sealed class MaskClimbMenu : GameScreen
    {
        static readonly Color Ink = Design.Hex(0x10232b), Cream = Design.Hex(0xffefd0), Brass = Design.Hex(0xf6c776),
            Muted = Design.Hex(0xbdd2cb), Line = Design.Hex(0xbea266), Sheet = Design.Hex(0x10212a, .95f), Lit = Design.Hex(0x243b43);
        const int Kinds = MaskClimb.Kinds;

        int tier;
        readonly List<int> worn = new List<int>();
        int shown = -1, hover = -1;
        readonly VisualElement[] climbCards = new VisualElement[3];
        readonly VisualElement[] tiles = new VisualElement[Kinds];
        readonly Label[] tileNotes = new Label[Kinds];
        readonly ClimbBox[] slots = new ClimbBox[3];
        readonly ClimbMask[] slotMasks = new ClimbMask[3];
        readonly Label[] slotNumbers = new Label[3];
        ClimbMask infoMask;
        Label infoName, infoNote;
        readonly Label[] levelNames = new Label[4], levelWords = new Label[4];
        UiButton climb;

        static ClimbProgress P => ClimbStore.Progress;

        public override void Enter()
        {
            var last = ClimbStore.LastSetup;
            tier = last.Tier;
            worn.AddRange(last.Worn);
            Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x0c1820), blocksClicks: true);
            Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x04060b, .35f));
            var title = Ui.Text(Root, 640, 50, "Choose your masks", 44, Cream, false, .5f, .5f);
            Fonts.Title(title);
            new UiButton(Root, 80, 44, "Title", () => GameRoot.I.Go(new TitleScreen()), 120, 44, 18);
            Climbs();
            MaskTiles();
            Info();
            Worn();
            var test = Ui.Text(Root, 1262, 24, "Open everything (test)", 13, Muted, false, 1, .5f);
            test.style.opacity = .55f;
            Click(test, () =>
            {
                ClimbStore.UnlockAll();
                Sfx.Play("click");
                Refresh();
            });
            Refresh();
        }

        static VisualElement Panel(VisualElement parent, float x, float y, float w, float h)
            => Ui.Rect(parent, x, y, w, h, Sheet, 10, 1.5f, Line);

        static void Click(VisualElement target, Action action)
        {
            target.pickingMode = PickingMode.Position;
            target.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) { e.StopPropagation(); action(); }
            });
        }

        // --- The three climbs ---

        void Climbs()
        {
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                var card = climbCards[i] = Panel(Root, 175 + i * 320, 92, 290, 118);
                var name = Ui.Text(card, 145, 30, $"Climb {t}", 30, Cream, false, .5f, .5f);
                Fonts.Title(name);
                Ui.Text(card, 145, 66, ClimbStore.BossName(t), 18, Brass, true, .5f, .5f).name = "boss";
                Ui.Text(card, 0, 94, "", 16, Muted, false, 0, .5f, 290, align: TextAnchor.MiddleCenter).name = "note";
                Click(card, () =>
                {
                    if (t > P.Open) return;
                    tier = t;
                    Sfx.Play("click");
                    Refresh();
                });
            }
        }

        // --- The six masks ---

        void MaskTiles()
        {
            for (int k = 0; k < Kinds; k++)
            {
                int kind = k;
                var tile = tiles[k] = Panel(Root, 140 + k * 172, 232, 150, 176);
                new ClimbMask(tile, 75, 70, 104, k);
                var name = Ui.Text(tile, 75, 136, Names[k], 20, Design.Hex(Tints[k]), true, .5f, .5f);
                name.name = "name";
                tileNotes[k] = Ui.Text(tile, 0, 160, "", 14, Muted, false, 0, .5f, 150, align: TextAnchor.MiddleCenter);
                tile.RegisterCallback<PointerEnterEvent>(_ => { hover = kind; Refresh(); });
                tile.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == kind) { hover = -1; Refresh(); } });
                Click(tile, () => Toggle(kind));
            }
        }

        void Toggle(int kind)
        {
            shown = kind;
            if (!P.Owns(kind)) { Refresh(); return; }
            if (worn.Contains(kind)) worn.Remove(kind);
            else if (worn.Count < 3) worn.Add(kind);
            else { Sfx.Play("denied"); Refresh(); return; }
            Sfx.Play("click");
            Refresh();
        }

        // --- What a mask does: its name and its four levels ---

        void Info()
        {
            var panel = Panel(Root, 60, 428, 760, 270);
            infoMask = new ClimbMask(panel, 64, 62, 92, 0);
            infoName = Ui.Text(panel, 124, 40, "", 30, Cream, false, 0, .5f);
            Fonts.Title(infoName);
            infoNote = Ui.Text(panel, 124, 76, "", 16, Brass, true, 0, .5f);
            for (int i = 0; i < 4; i++)
            {
                Ui.Text(panel, 24, 126 + i * 36, $"Lv {i + 1}", 15, Muted, true, 0, .5f);
                levelNames[i] = Ui.Text(panel, 76, 126 + i * 36, "", 17, Cream, true, 0, .5f);
                levelWords[i] = Ui.Text(panel, 232, 126 + i * 36, "", 15, Muted, false, 0, .5f, 510);
            }
        }

        // --- The three worn and the Climb button ---

        void Worn()
        {
            var panel = Panel(Root, 846, 428, 374, 182);
            Ui.Text(panel, 187, 24, "WORN", 15, Brass, true, .5f, .5f);
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var box = slots[i] = new ClimbBox(panel, 22 + i * 116, 46, 100, 100, 50);
                box.pickingMode = PickingMode.Position;
                slotMasks[i] = new ClimbMask(box, 50, 50, 78, 0);
                slotNumbers[i] = Ui.Text(box, 50, 50, $"{i + 1}", 30, Design.Hex(0x39424f), true, .5f, .5f);
                Click(box, () =>
                {
                    if (slot >= worn.Count) return;
                    shown = worn[slot];
                    worn.RemoveAt(slot);
                    Sfx.Play("click");
                    Refresh();
                });
            }
            Ui.Text(panel, 187, 164, "First worn opens the row", 13, Muted, false, .5f, .5f);
            climb = new UiButton(Root, 1033, 654, "Climb", Climb, 300, 68, 28);
        }

        void Climb()
        {
            var setup = new ClimbSetup { Tier = tier, Worn = worn.ToArray() };
            if (worn.Count != 3 || !P.Allowed(setup)) { Sfx.Play("denied"); return; }
            ClimbStore.Remember(setup);
            Sfx.Play("swish");
            GameRoot.I.Go(new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup)));
        }

        void Refresh()
        {
            if (tier > P.Open) tier = P.Open;
            worn.RemoveAll(k => !P.Owns(k));
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                var card = climbCards[i];
                bool open = t <= P.Open, on = t == tier;
                card.style.opacity = open ? 1 : .42f;
                card.style.backgroundColor = on ? Lit : Sheet;
                Ui.Border(card, on ? 3 : 1.5f, on ? Brass : Line);
                card.Q<Label>("note").text = !open ? "Beat " + ClimbStore.BossName(t - 1)
                    : P.Wins[i] == 0 ? "Not won yet"
                    : $"Won {P.Wins[i]}   ·   Best {ClimbStore.Clock(P.Best[i])}";
            }
            for (int k = 0; k < Kinds; k++)
            {
                bool owned = P.Owns(k), on = worn.Contains(k), hot = hover == k || (hover < 0 && shown == k);
                var tile = tiles[k];
                tile.style.opacity = owned ? 1 : .38f;
                tile.style.backgroundColor = hot && owned ? Lit : Sheet;
                Ui.Border(tile, on ? 3 : hot ? 2 : 1.5f, on ? Brass : hot ? Cream : Line);
                tileNotes[k].text = !owned ? "Beat " + ClimbStore.BossName(PrizeTier(k)) : on ? "Worn" : "";
                tileNotes[k].style.color = on ? Brass : Muted;
                tile.style.translate = new Translate(0, on ? -6 : 0);
            }
            for (int i = 0; i < 3; i++)
            {
                bool full = i < worn.Count;
                slotMasks[i].style.display = full ? DisplayStyle.Flex : DisplayStyle.None;
                slotNumbers[i].style.display = full ? DisplayStyle.None : DisplayStyle.Flex;
                if (full) slotMasks[i].Kind = worn[i];
                slots[i].Set(Design.Hex(full ? Darks[worn[i]] : 0x141a24), full ? Design.Hex(Tints[worn[i]]) : Design.Hex(0x39424f), full ? 3 : 2);
            }
            int info = hover >= 0 ? hover : shown >= 0 ? shown : worn.Count > 0 ? worn[0] : 0;
            infoMask.Kind = info;
            infoName.text = Names[info];
            infoName.style.color = Design.Hex(Tints[info]);
            infoNote.text = P.Owns(info) ? (worn.Contains(info) ? "Worn   ·   click to take off" : worn.Count < 3 ? "Click to wear" : "Take one off to wear this")
                : "Beat " + ClimbStore.BossName(PrizeTier(info)) + " to win it";
            for (int i = 0; i < 4; i++)
            {
                levelNames[i].text = ClimbBook.LevelNames[info, i];
                levelWords[i].text = ClimbBook.LevelWords[info, i];
            }
            climb.SetEnabled(worn.Count == 3);
        }

        /// <summary>The climb whose first win gives this mask (the starters: 0).</summary>
        static int PrizeTier(int kind) => Array.IndexOf(ClimbBook.Prize, kind) + 1;

        public override void Tick(float dt)
        {
            if (!InputEnabled) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) GameRoot.I.Go(new TitleScreen());
            else if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Climb();
        }

        // --- For the driver ---

        public int Tier => tier;
        public IReadOnlyList<int> Wearing => worn;
        public void Pick(int t, params int[] masks)
        {
            tier = Mathf.Clamp(t, 1, P.Open);
            worn.Clear();
            worn.AddRange(masks);
            Refresh();
        }
        public void Show(int kind)
        {
            shown = kind;
            Refresh();
        }
        public void OpenAll()
        {
            ClimbStore.UnlockAll();
            Refresh();
        }
        public void Start() => Climb();
    }
}
