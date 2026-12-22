using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The worn row in the masks room (2026-12-21): three low drums in the middle where the fight's row starts, worn[2],
    // worn[1], worn[0] from left to right (worn[0] nearest the monsters from the right). The mask a monster hits first
    // carries the fight's red aim ring, and a red chevron outside each end shows the side they come from (the all-around
    // view: both ends; the side view: the right end only; Stone worn: Stone draws every swing, so only Stone is ringed).
    // A worn mask can be dragged onto another place (the two trade), or the swap button between two places trades them;
    // with the row full, Wear lights the three places and a click on one puts the mask there.
    public sealed partial class MaskClimbRoom
    {
        static readonly Color AimRed = Design.Hex(0xd8432e);
        readonly SpriteRenderer[] drums = new SpriteRenderer[3], drumShades = new SpriteRenderer[3], aimRings = new SpriteRenderer[3];
        readonly VisualElement[] placeHits = new VisualElement[3], swapButtons = new VisualElement[2], comeChips = new VisualElement[2];
        readonly ClimbBox[] placeRings = new ClimbBox[3], emptyRings = new ClimbBox[3];
        readonly SwapMark[] swapMarks = new SwapMark[2];
        readonly bool[] hitFirst = new bool[3];
        readonly float[] aimShown = new float[3], ringShown = new float[3];
        bool leftCome;
        int dragSlot = -1, dragKind = -1, dropSlot = -1;
        Vector2 dragAt, downAt;

        void MakeRow()
        {
            float side = wornSide;
            int order = Design.Depth(rowFeet.y + 6);
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var at = wornAt[i];
                // A low drum under each place: the stands' stone, squat, painted in with the place.
                var feet = new Vector2(at.x, rowFeet.y + (Town ? 58 : 4));
                var shade = Fx.Image(stage, Fx.Tex.Soft, feet.x, feet.y - 2, 0x000000, .5f, 1, false, -31500 + order / 8);
                shade.sortingLayerID = PlaceLayer;
                if (Town) shade.sortingOrder = -31800;
                Stretch(shade, 84, 20);
                drumShades[i] = shade;
                var go = new GameObject("row drum " + i);
                go.transform.SetParent(stage, false);
                var d = go.AddComponent<SpriteRenderer>();
                d.sprite = Pedestal ?? Plinth();
                d.sortingLayerID = PlaceLayer;
                d.sortingOrder = Town ? TownOrder(feet.y) : -31000 + order / 8;
                go.transform.position = Design.World(feet.x, feet.y);
                go.transform.localScale = Pedestal != null ? Vector3.one * .98f : new Vector3(.9f, Mathf.Max(.2f, (feet.y - (at.y + side * .5f + 10)) / PlinthH), 1);
                drums[i] = d;
                // The fight's red brush ring round the mask hit first.
                var rg = new GameObject("row aim ring " + i);
                rg.transform.SetParent(World, false);
                var r = rg.AddComponent<SpriteRenderer>();
                r.sprite = ClimbGlyphs.RingThin;
                r.sharedMaterial = Fx.AlphaMaterial;
                Fx.BindTexture(r);
                r.sortingOrder = order + 52;
                r.color = Color.clear;
                float rs = side * 1.5f / (r.sprite.bounds.size.x * Design.PixelsPerUnit) ;
                rg.transform.localScale = new Vector3(rs, rs * .96f, 1);
                rg.transform.position = Design.World(at.x, at.y);
                aimRings[i] = r;
                // An empty place: a thin ring where a mask goes. The pick: a bold ring that pulses.
                emptyRings[i] = new ClimbBox(Root, at.x - side * .45f, at.y - side * .45f, side * .9f, side * .9f, side * .45f);
                placeRings[i] = new ClimbBox(Root, at.x - side * .68f, at.y - side * .68f, side * 1.36f, side * 1.36f, side * .68f);
                placeRings[i].style.opacity = 0;
                // The place takes clicks and drags (its mask and its drum).
                var hit = placeHits[i] = Ui.Rect(Root, at.x - side * .62f, at.y - side * .62f, side * 1.24f, rowFeet.y + 6 - (at.y - side * .62f), Color.clear);
                hit.name = "room-worn-" + i;
                hit.pickingMode = PickingMode.Position;
                hit.RegisterCallback<PointerEnterEvent>(_ => { if (slots[slot] >= 0) hover = slots[slot]; });
                hit.RegisterCallback<PointerLeaveEvent>(_ => { if (slots[slot] >= 0 && hover == slots[slot]) hover = -1; });
                hit.RegisterCallback<PointerDownEvent>(e => PlaceDown(slot, hit, e));
                hit.RegisterCallback<PointerMoveEvent>(e => PlaceMove(e.position));
                hit.RegisterCallback<PointerUpEvent>(e => PlaceUp(slot, hit, e.pointerId, e.position));
            }
            // The swap buttons between neighbours, low between the drums.
            for (int i = 0; i < 2; i++)
            {
                int a = i;
                float x = (wornAt[i].x + wornAt[i + 1].x) * .5f, y = rowFeet.y - 16;
                var b = swapButtons[i] = Ui.Rect(Root, x - 15, y - 13, 30, 26, Color.clear);
                b.name = "room-swap-" + i;
                swapMarks[i] = new SwapMark(b);
                Click(b, () => { if (slots[a] >= 0 || slots[a + 1] >= 0) Swap(a, a + 1); });
                b.RegisterCallback<PointerEnterEvent>(_ => swapMarks[a].Hot = true);
                b.RegisterCallback<PointerLeaveEvent>(_ => swapMarks[a].Hot = false);
            }
            // Where the monsters come from: a red chevron chip outside each end, pointing in.
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 0;
                var end = wornAt[right ? 0 : 2];
                var c = comeChips[i] = Ui.Rect(Root, end.x + (right ? side * .5f + 12 : -side * .5f - 12 - 28), end.y - 14, 28, 28, Color.clear);
                c.name = right ? "room-come-right" : "room-come-left";
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.style.position = Position.Absolute;
                mark.style.left = 2;
                mark.style.top = 2;
                mark.style.width = mark.style.height = 24;
                mark.style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(ClimbGlyphs.Glyph.Charge));
                mark.style.unityBackgroundImageTintColor = AimRed;
                // The chevrons point right in the glyph: the right end's turn to point left, at the row.
                if (right) mark.style.scale = new Scale(new Vector3(-1, 1, 1));
                c.Add(mark);
                Tooltip.Attach(c, "Monsters come from this side", "They hit the ringed mask first.");
            }
            PaintRow();
        }

        /// <summary>A small cream chip with two arrows, one each way: trade these two places.</summary>
        sealed class SwapMark : VisualElement
        {
            public Color Ink = Graphite;
            bool hot;
            public bool Hot { get => hot; set { if (hot != value) { hot = value; MarkDirtyRepaint(); } } }

            public SwapMark(VisualElement parent)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, 0, 0);
                Ui.Size(this, 30, 26);
                parent.Add(this);
                generateVisualContent += Draw;
            }

            public void Paint(Color ink) { if (!ink.Equals(Ink)) { Ink = ink; MarkDirtyRepaint(); } }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                p.fillColor = hot ? Color.Lerp(Cream, Ink, .18f) : Cream;
                p.strokeColor = new Color(Ink.r, Ink.g, Ink.b, hot ? 1 : .75f);
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.Arc(new Vector2(15, 13), 11.5f, 0, 360);
                p.ClosePath();
                p.Fill();
                p.Stroke();
                // Two arrows: the top one to the right, the bottom one to the left.
                p.lineWidth = 2;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.strokeColor = Ink;
                p.BeginPath();
                p.MoveTo(new Vector2(9, 10)); p.LineTo(new Vector2(21, 10));
                p.MoveTo(new Vector2(18, 7)); p.LineTo(new Vector2(21, 10)); p.LineTo(new Vector2(18, 13));
                p.MoveTo(new Vector2(21, 16.5f)); p.LineTo(new Vector2(9, 16.5f));
                p.MoveTo(new Vector2(12, 13.5f)); p.LineTo(new Vector2(9, 16.5f)); p.LineTo(new Vector2(12, 19.5f));
                p.Stroke();
            }
        }

        // --- Clicks and drags on a place ---

        Vector2 Design2(Vector2 panel) => Root.WorldToLocal(panel);

        void PlaceDown(int slot, VisualElement hit, PointerDownEvent e)
        {
            if (e.button != 0) return;
            e.StopPropagation();
            if (!InputEnabled) return;
            // Picking a place: the waiting mask goes here.
            if (placing >= 0) { PutAt(placing, slot); return; }
            if (slots[slot] < 0)
            {
                // An empty place with an owned mask's card open: it goes here.
                if (shown >= 0 && P.Owns(shown) && !Worn(shown)) PutAt(shown, slot);
                else Sfx.Play("denied");
                return;
            }
            dragSlot = slot;
            dragKind = -1;
            dropSlot = -1;
            downAt = Design2(e.position);
            hit.CapturePointer(e.pointerId);
        }

        void PlaceMove(Vector2 panel)
        {
            if (dragSlot < 0) return;
            var at = Design2(panel);
            if (dragKind < 0)
            {
                if ((at - downAt).sqrMagnitude < 64) return;
                // Past a small move: the mask is carried.
                dragKind = slots[dragSlot];
                Sfx.Play("click", 1.2f);
                Tooltip.Hide(null);
            }
            dragAt = at;
            dropSlot = NearestPlace(at);
        }

        void PlaceUp(int slot, VisualElement hit, int pointer, Vector2 panel)
        {
            if (dragSlot < 0) return;
            hit.ReleasePointer(pointer);
            int from = dragSlot, kind = dragKind;
            dragSlot = -1;
            dragKind = -1;
            if (kind < 0)
            {
                // A click, not a drag: its card.
                if (slots[from] >= 0) OpenCard(slots[from]);
                return;
            }
            int to = NearestPlace(Design2(panel));
            dropSlot = -1;
            if (to >= 0 && to != from) { Swap(from, to); return; }
            // Let go away from another place: it flies back to its own.
            Retarget(kind);
        }

        /// <summary>The place under a point (within a mask's reach of its middle), or -1.</summary>
        int NearestPlace(Vector2 at)
        {
            int best = -1;
            float near = wornSide * wornSide * 1.1f;
            for (int i = 0; i < 3; i++)
            {
                float d = (wornAt[i] - at).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        // --- State ---

        void RefreshRow()
        {
            // The fight's aim: Stone first while it stands; else the nearest worn mask from each side monsters come from.
            bool two = MaskClimbScreen.ChosenView == 1;
            leftCome = two;
            for (int i = 0; i < 3; i++) hitFirst[i] = false;
            int stone = SlotOf(Stone);
            if (stone >= 0) hitFirst[stone] = true;
            else
            {
                for (int i = 0; i < 3; i++) if (slots[i] >= 0) { hitFirst[i] = true; break; }
                if (two) for (int i = 2; i >= 0; i--) if (slots[i] >= 0) { hitFirst[i] = true; break; }
            }
            for (int i = 0; i < 3; i++) emptyRings[i].style.display = slots[i] < 0 ? DisplayStyle.Flex : DisplayStyle.None;
            comeChips[1].style.display = two ? DisplayStyle.Flex : DisplayStyle.None;
            for (int i = 0; i < 2; i++) swapButtons[i].style.display = slots[i] >= 0 || slots[i + 1] >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            PaintRow();
        }

        void PaintRow()
        {
            if (placeRings[0] == null) return;
            var ink = inkNow.Ink;
            for (int i = 0; i < 3; i++)
            {
                emptyRings[i].Set(new Color(Cream.r, Cream.g, Cream.b, .35f), new Color(ink.r, ink.g, ink.b, .45f), 1.5f);
                placeRings[i].Set(Color.clear, inkNow.Accent, 4);
            }
            foreach (var m in swapMarks) m.Paint(ink);
        }

        void StepRow(float dt)
        {
            float shown = RowShown;
            float pulse = .5f + .5f * Mathf.Sin(clock * 6);
            for (int i = 0; i < 3; i++)
            {
                bool lit = placing >= 0 || (dragKind >= 0 && dropSlot == i && i != dragSlot);
                ringShown[i] = Mathf.MoveTowards(ringShown[i], lit ? 1 : 0, dt * 6);
                placeRings[i].style.opacity = ringShown[i] * (placing >= 0 ? .55f + .45f * pulse : 1) * shown;
                emptyRings[i].style.opacity = shown;
                // The aim ring: away while a mask is carried or a place is being picked (the order is changing).
                aimShown[i] = Mathf.MoveTowards(aimShown[i], hitFirst[i] && dragKind < 0 && placing < 0 ? 1 : 0, dt * 5);
                aimRings[i].color = new Color(AimRed.r, AimRed.g, AimRed.b, (Town ? .3f : .9f) * aimShown[i] * shown);
                aimRings[i].transform.localRotation = Quaternion.Euler(0, 0, clock * 8 + i * 120);
                drumShades[i].color = new Color(0, 0, 0, .45f + .25f * (placing >= 0 ? pulse : 0));
            }
            for (int i = 0; i < 2; i++)
            {
                swapButtons[i].style.opacity = shown * (dragKind >= 0 ? .3f : 1);
                comeChips[i].style.opacity = shown;
            }
        }
    }
}
