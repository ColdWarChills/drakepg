using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The masks panel, on the right so the square stays in sight. Two forms, one question each. Opened for a place of the row:
    // which mask stands there? All ten, his in colour, the others dark with how they come. Opened for one mask (a new one, or
    // one that hangs on its house): instead of which of the three? While a run goes on its three masks stay, and it only shows.
    public sealed partial class MaskClimbRoom
    {
        static readonly Rect PanelAt = new Rect(800, 70, 440, 490);
        static readonly Color Edge = new Color(1, .90f, .74f, .16f), EdgeHot = new Color(1, .90f, .74f, .80f), EdgeOn = new Color(1, .90f, .74f, .46f);
        VisualElement panel;
        // The place of the row it is about (-1: it is about one mask).
        int panelPlace = -1;

        VisualElement MakePanel(int place)
        {
            panel?.RemoveFromHierarchy();
            panelPlace = place;
            Tooltip.Hide(null);
            var p = panel = Ui.Rect(Root, PanelAt.x, PanelAt.y, PanelAt.width, PanelAt.height, Color.clear, blocksClicks: true);
            p.name = "room-masks";
            p.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            new ClimbSheet(p, PanelAt.width, PanelAt.height, 7);
            Anim.Float(0, 1, .2f, u => { p.style.opacity = u; p.style.translate = new Translate((1 - u) * 26, 0); });
            RefreshRack();
            return p;
        }

        public void ClosePanel()
        {
            if (panel == null) return;
            panel.RemoveFromHierarchy();
            panel = null;
            panelPlace = -1;
            Sfx.Play("page", .7f);
            RefreshRack();
        }

        static readonly string[] BestIn = { "", "Best as singles", "Best in pairs", "Best in threes" };
        const string Stays = "These three stay until this run ends.";

        /// <summary>How a mask, or another dark place of the city, comes to him.</summary>
        string ComesBy(int place)
        {
            if (place == ClimbTown.Bell) return "Win a whole run";
            int boss = ClimbTown.IsMask(place) ? Array.IndexOf(ClimbBook.Prize, place) : -1;
            if (boss >= 0) return "Beat " + ClimbStore.BossName(boss + 1).Replace("The ", "the ");
            return IsNext(place) ? $"The next light, {next.Price} ink" : $"{P.LightsTo(place)} lights away";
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
            var p = MakePanel(slot);
            bool stays = ClimbStore.RunGoesOn;
            Fonts.Title(Ui.Text(p, 18, 25, "Masks", 23, ClimbSkin.Words, false, 0, .5f));
            if (stays) Ui.Text(p, 422, 26, Stays, 14, ClimbSkin.Quiet, true, 1, .5f);
            Ui.Rect(p, 18, 411, 404, 1, Edge);
            var name = Ui.Text(p, 18, 432, "", 19, ClimbSkin.Words, false, 0, .5f);
            Fonts.Title(name);
            var line = Ui.Text(p, 18, 446, "", 15, ClimbSkin.Words, false, 0, 0, 404);
            void About(int k) { name.text = Names[k]; line.text = ClimbBook.LevelWords[k, 0]; }
            About(slots[slot]);
            for (int i = 0; i < Kinds; i++)
            {
                int k = i, at = SlotOf(k);
                bool his = P.Owns(k) && !held[k];
                var cell = Ui.Rect(p, 14 + i % 2 * 209, 48 + i / 2 * 71, 203, 66, Color.clear);
                cell.name = "room-mask-" + k;
                var box = new ClimbBox(cell, 0, 0, 203, 66, 4) { Plain = true };
                void Paint(bool hot) => box.Set(new Color(.05f, .035f, .07f, his ? .62f : .34f), hot && his ? EdgeHot : at >= 0 ? EdgeOn : Edge, at >= 0 || hot && his ? 1.6f : 1);
                Paint(false);
                Face(cell, 34, 33, 52, k, his);
                Fonts.Heavy(Ui.Text(cell, 68, 23, Names[k], 16.5f, his ? ClimbSkin.Words : ClimbSkin.Quiet, true, 0, .5f));
                Ui.Text(cell, 68, 44, his ? BestIn[MaskClimb.BestOf[k]] : ComesBy(k), 13, ClimbSkin.Quiet, true, 0, .5f);
                if (at >= 0) Ui.Text(cell, 195, 13, "worn", 12, ClimbSkin.Quiet, true, 1, .5f);
                cell.RegisterCallback<PointerEnterEvent>(_ => { Paint(true); About(k); });
                cell.RegisterCallback<PointerLeaveEvent>(_ => { Paint(false); About(slots[slot]); });
                Click(cell, () => { if (his) Wear(k, slot); else { Sfx.Play("denied"); Nudge(cell); } }, true);
            }
        }

        /// <summary>The second form: one mask, big, and which of the three it takes the place of.</summary>
        public void ShowMask(int kind, bool isNew)
        {
            Sfx.Play(isNew ? "levelup" : "page");
            var p = MakePanel(-1);
            if (isNew) ClimbStore.MarkSeen(kind);
            float mid = PanelAt.width * .5f;
            if (isNew) Ui.Text(p, mid, 26, "New mask", 15, ClimbSkin.Quiet, true, .5f, .5f);
            var glow = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(glow, 0, 0);
            Ui.Size(glow, PanelAt.width, 220);
            var light = Design.Hex(Tints[kind], .20f);
            glow.generateVisualContent += ctx => ClimbRack.Glow(ctx, new Vector2(mid, 112), 170, 104, light);
            p.Add(glow);
            var face = Face(p, mid, 114, 140, kind, true);
            if (isNew) Anim.Float(0, 1, .4f, u => face.style.scale = new Scale(Vector3.one * (.6f + .4f * u + .12f * Mathf.Sin(u * Mathf.PI))));
            Fonts.Title(Ui.Text(p, mid, 206, Names[kind], 32, ClimbSkin.Words, false, .5f, .5f));
            var line = Ui.Text(p, mid, 250, ClimbBook.LevelWords[kind, 0], 16, ClimbSkin.Words, false, .5f, 0, 390);
            line.style.unityTextAlign = TextAnchor.UpperCenter;
            Ui.Text(p, mid, 235, BestIn[MaskClimb.BestOf[kind]], 14, ClimbSkin.Quiet, true, .5f, .5f);
            bool stays = ClimbStore.RunGoesOn;
            Ui.Text(p, mid, 324, stays ? Stays : "Wear it instead of", 16, ClimbSkin.Words, true, .5f, .5f);
            if (stays)
            {
                panelKey = new GateKey(p, new Rect(mid - 90, 354, 180, 58), "room-good", "Good", 26);
                panelKey.Set(true, true);
                Click(panelKey, ClosePanel, true);
                return;
            }
            panelKey = null;
            // As they stand on the square, left to right.
            for (int i = 0; i < 3; i++)
            {
                int slot = 2 - i;
                var b = Ui.Rect(p, 28 + i * 131, 342, 122, 96, Color.clear);
                b.name = "room-instead-" + slot;
                var box = new ClimbBox(b, 0, 0, 122, 96, 5) { Plain = true };
                void Paint(bool hot) => box.Set(hot ? new Color(.42f, .24f, .07f, .75f) : new Color(.05f, .035f, .07f, .62f), ClimbSkin.Gold, hot ? 2.2f : 1.4f);
                Paint(false);
                Face(b, 61, 39, 58, slots[slot], true);
                Ui.Text(b, 61, 81, Names[slots[slot]], 14, ClimbSkin.Words, true, .5f, .5f);
                b.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
                b.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
                Click(b, () => Wear(kind, slot), true);
            }
            var no = Ui.Rect(p, mid - 60, 450, 120, 28, Color.clear);
            no.name = "room-not-now";
            var word = Ui.Text(no, 60, 14, "Not now", 15, ClimbSkin.Quiet, true, .5f, .5f);
            no.RegisterCallback<PointerEnterEvent>(_ => word.style.color = ClimbSkin.Words);
            no.RegisterCallback<PointerLeaveEvent>(_ => word.style.color = ClimbSkin.Quiet);
            Click(no, ClosePanel, true);
        }

        // The panel's own burning key, when it has one.
        GateKey panelKey;
    }
}
