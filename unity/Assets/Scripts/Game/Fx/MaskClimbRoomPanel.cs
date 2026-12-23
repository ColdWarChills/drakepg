using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The city's two panels, one question each. Opened from the square, for a place of the row: which mask stands there? All
    // ten, his in colour, the others dark. Opened from a lit house: does it get its next dot? The mask or the thing big, its
    // dots, what the next one brings, and one key with its price.
    public sealed partial class MaskClimbRoom
    {
        static readonly Rect PanelAt = new Rect(800, 70, 440, 490), HouseAt = new Rect(836, 104, 372, 444);
        static readonly Color Edge = new Color(1, .90f, .74f, .16f), EdgeHot = new Color(1, .90f, .74f, .80f), EdgeOn = new Color(1, .90f, .74f, .46f);
        VisualElement panel;
        // The place of the row it is about (-1: it is about one mask).
        int panelPlace = -1;

        VisualElement MakePanel(int place, Rect at, bool still = false)
        {
            panel?.RemoveFromHierarchy();
            panelPlace = place;
            panelKey = null;
            Tooltip.Hide(null);
            var p = panel = Ui.Rect(Root, at.x, at.y, at.width, at.height, Color.clear, blocksClicks: true);
            p.name = "room-masks";
            p.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            new ClimbSheet(p, at.width, at.height, 7);
            flight.BringToFront();
            if (!still) Anim.Float(0, 1, .2f, u => { p.style.opacity = u; p.style.translate = new Translate((1 - u) * (at.x < 640 ? -26 : 26), 0); });
            return p;
        }

        public void ClosePanel()
        {
            if (panel == null) return;
            panel.RemoveFromHierarchy();
            panel = null;
            panelPlace = -1;
            Sfx.Play("page", .7f);
        }

        static ClimbMask Face(VisualElement parent, float x, float y, float side, int kind, bool his)
        {
            var face = new ClimbMask(parent, x, y, side, kind);
            if (his) return face;
            face.style.unityBackgroundImageTintColor = new Color(.20f, .18f, .28f);
            return face;
        }

        /// <summary>The first form: all ten masks, for place `slot` of the row.</summary>
        public void OpenMasks(int slot)
        {
            if (panel != null && panelPlace == slot) { ClosePanel(); return; }
            Sfx.Play("page");
            var p = MakePanel(slot, PanelAt);
            Fonts.Title(Ui.Text(p, 18, 25, fusing == Fusion.Third ? "Pick the third" : "Masks", 23, ClimbSkin.Words, false, 0, .5f));
            Ui.Rect(p, 18, 411, 404, 1, Edge);
            var name = Ui.Text(p, 18, 432, "", 19, ClimbSkin.Words, false, 0, .5f);
            Fonts.Title(name);
            var line = Ui.Text(p, 18, 446, "", 15, ClimbSkin.Words, false, 0, 0, 404);
            void About(int k) { name.text = k < 0 ? "" : Names[k]; line.text = k < 0 ? "" : ClimbBook.LevelWords[k, 0]; }
            About(slots[slot]);
            for (int i = 0; i < Kinds; i++)
            {
                int k = i, at = SlotOf(k);
                // The two in one stay together for the run: neither can be put on another stand.
                bool two = pair.B >= 0 && (k == pair.A || k == pair.B), can = P.Owns(k) && !held[k], his = can && !two && (fusing != Fusion.Third || at < 0);
                var cell = Ui.Rect(p, 14 + i % 2 * 209, 48 + i / 2 * 71, 203, 66, Color.clear);
                cell.name = "room-mask-" + k;
                var box = new ClimbBox(cell, 0, 0, 203, 66, 4) { Plain = true };
                void Paint(bool hot) => box.Set(new Color(.05f, .035f, .07f, his ? .62f : .34f), hot && his ? EdgeHot : at >= 0 ? EdgeOn : Edge, at >= 0 || hot && his ? 1.6f : 1);
                Paint(false);
                Face(cell, 34, 33, 52, k, can);
                if (can && !his) cell.style.opacity = .62f;
                Fonts.Heavy(Ui.Text(cell, 68, 23, Names[k], 16.5f, can ? ClimbSkin.Words : ClimbSkin.Quiet, true, 0, .5f));
                Ui.Text(cell, 68, 44, can ? ClimbBook.BestWords(k) : "Still dark", 13, ClimbSkin.Quiet, true, 0, .5f);
                if (at >= 0 || two) Ui.Text(cell, 195, 13, two ? "fused" : "worn", 12, ClimbSkin.Quiet, true, 1, .5f);
                cell.RegisterCallback<PointerEnterEvent>(_ => { Paint(true); About(k); });
                cell.RegisterCallback<PointerLeaveEvent>(_ => { Paint(false); About(slots[slot]); });
                Click(cell, () => { if (his && fusing == Fusion.Third) Fill(k); else if (his) Wear(k, slot); else { Sfx.Play("denied"); Nudge(cell); } }, true);
            }
        }

        /// <summary>The second panel: a lit house, on the side of the screen where the house is not. `still`: a dot was just
        /// paid for, and the panel only says what is so now.</summary>
        public void ShowHouse(int place, bool still = false)
        {
            if (!LitNow(place)) return;
            if (!still) Sfx.Play("page");
            var at = HouseAt;
            if (TownHouse.Spots[place].Court.x > 640) at.x = 1280 - at.x - at.width;
            var p = MakePanel(-1, at, still);
            p.name = "room-house-panel";
            float mid = at.width * .5f;
            bool isMask = ClimbTown.IsMask(place);
            var light = Design.Hex(isMask ? Tints[place] : TownHouse.Spots[place].Light, .20f);
            var glow = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(glow, 0, 0);
            Ui.Size(glow, at.width, 220);
            glow.generateVisualContent += ctx => ClimbRack.Glow(ctx, new Vector2(mid, 104), 160, 98, light);
            p.Add(glow);
            if (isMask) Face(p, mid, 100, 136, place, true); else TownHouse.Picture(p, mid, 100, 144, place, true);
            Fonts.Title(Ui.Text(p, mid, 194, ClimbTown.NameOf(place), 32, ClimbSkin.Words, false, .5f, .5f));
            var dots = P.Dots(place);
            const float Big = 1.7f;
            float wide = DotsWide(dots.All) * Big;
            var row = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-house-dots" };
            Ui.Place(row, mid - wide * .5f, 226);
            Ui.Size(row, wide, DotHigh * Big);
            row.generateVisualContent += ctx => DrawDots(ctx, dots, false, Big);
            p.Add(row);
            if (still) Anim.Float(0, 1, .4f, u => row.style.scale = new Scale(Vector3.one * (1 + .16f * Mathf.Sin(u * Mathf.PI))), Ease.Linear);
            // The next dot in words; with all of them lit, what it does now.
            int price = P.DotPrice(place);
            var line = Ui.Text(p, mid, 278, price > 0 ? P.DotWords(place) : isMask ? ClimbBook.LevelWords[place, dots.All - 1] : P.WinWords(place), 17, ClimbSkin.Words, false, .5f, 0, at.width - 48);
            line.style.unityTextAlign = TextAnchor.UpperCenter;
            if (price <= 0) return;
            bool can = price <= P.Ink;
            panelKey = new GateKey(p, new Rect(mid - 105, 346, 210, 76), "room-level-up", "Level up", 26, 27);
            panelKey.Price(price, 55);
            panelKey.Set(can, can);
            KeyAt = new Vector2(at.x + mid, at.y + 346 + 55);
            Click(panelKey, () => LevelUp(place), true);
        }

        // The house panel's key, when it has one, and where the ink leaves from it.
        GateKey panelKey;
        Vector2 KeyAt;
    }
}
