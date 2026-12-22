using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // Who leads, in the masks room (2026-12-22, rules in MaskClimb.Lead.cs). A worn mask whose way is earned has a crown
    // over it: gold on the one that leads, an outline on the others; a click gives it or takes it back. The way's name
    // stands under the row. The mask's card says what its way does, and until it is earned the deed and how far it is.
    // Nothing of it shows before the first deed has begun to count (no climb played yet: an ordinary card).
    public sealed partial class MaskClimbRoom
    {
        int lead = -1;
        readonly VisualElement[] crownHits = new VisualElement[3];
        readonly CrownMark[] crowns = new CrownMark[3], standCrowns = new CrownMark[Kinds];
        readonly float[] crownPop = new float[3];
        Label wayWord;
        // In the city its name stands on a strip under the row, and a mask that could lead asks for it in words, only while the
        // pointer is on it.
        ClimbPlate wayPlate;
        readonly ClimbPlate[] leadAsks = new ClimbPlate[3];
        readonly float[] askShown = new float[3];

        /// <summary>The mask that will lead (-1 none), for the driver.</summary>
        public int Leads => lead;

        void MakeCrowns()
        {
            float side = wornSide;
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var at = wornAt[i];
                float half = Town ? 54 : 24;
                var hit = crownHits[i] = Ui.Rect(Root, at.x - half, at.y - side * .62f - 32, half * 2, 36, Color.clear);
                hit.name = "room-crown-" + i;
                hit.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
                crowns[i] = new CrownMark(hit, half, 20, 34);
                if (Town)
                {
                    var ask = leadAsks[i] = new ClimbPlate(hit, half, 8, 22);
                    new CrownMark(ask.Room(16, 12), 8, 6, 16);
                    ask.Word("Let it lead", 14, ClimbSkin.Words, 6);
                }
                Click(hit, () => { if (slots[slot] >= 0) Crown(slots[slot]); });
                Tooltip.Attach(hit, () =>
                {
                    int k = slots[slot];
                    return k < 0 ? ("", "") : ((k == lead ? Names[k] + " leads: " : $"Let {Names[k]} lead: ") + ClimbLeads.Names[k], ClimbLeads.Words(k));
                });
            }
            if (Town)
            {
                wayPlate = new ClimbPlate(Root, rowFeet.x, rowFeet.y + 61, 24, 8);
                new CrownMark(wayPlate.Room(18, 14), 9, 7, 18);
                wayWord = wayPlate.Word("", 16, ClimbSkin.Words, 7);
                Fonts.Title(wayWord);
                return;
            }
            for (int k = 0; k < Kinds; k++)
            {
                var s = stands[k];
                standCrowns[k] = new CrownMark(Root, s.Top.x, s.Top.y - s.Side * .62f - 6, 22);
            }
            wayWord = Words(Root, rowFeet.x, rowFeet.y + 22, "", 24, Cream, false, .5f, .5f);
            Fonts.Title(wayWord);
        }

        /// <summary>A worn mask with its way earned leads, or stops leading.</summary>
        public void Crown(int kind)
        {
            if (kind < 0 || !P.CanLead(kind) || !Worn(kind)) { Sfx.Play("denied"); return; }
            lead = lead == kind ? -1 : kind;
            if (lead >= 0)
            {
                crownPop[SlotOf(kind)] = 1;
                figs[kind].PopSpeed = 4;
                Splash(figs[kind].At, kind, 6);
                Sfx.Play("rare");
            }
            else Sfx.Play("click");
            Refresh();
        }

        void RefreshCrowns()
        {
            if (crowns[0] == null) return;
            if (lead >= 0 && (!Worn(lead) || !P.CanLead(lead))) lead = -1;
            for (int i = 0; i < 3; i++)
            {
                int k = slots[i];
                bool can = k >= 0 && P.CanLead(k);
                crownHits[i].style.display = can ? DisplayStyle.Flex : DisplayStyle.None;
                if (!can) continue;
                crowns[i].Hollow(k != lead, new Color(1, .82f, .4f, .8f));
                if (!Town) continue;
                crowns[i].style.display = k == lead ? DisplayStyle.Flex : DisplayStyle.None;
                leadAsks[i].style.display = k == lead ? DisplayStyle.None : DisplayStyle.Flex;
            }
            // On the stands: gold where a run was won with it leading, an outline where the way is earned.
            for (int k = 0; k < Kinds && !Town; k++)
            {
                bool shows = P.CanLead(k) && !Worn(k);
                standCrowns[k].style.display = shows ? DisplayStyle.Flex : DisplayStyle.None;
                if (shows) standCrowns[k].Hollow(P.LeadWins[k] == 0, new Color(1, .82f, .4f, .75f));
            }
            wayWord.text = lead >= 0 ? ClimbLeads.Names[lead] : "";
            wayWord.style.color = lead >= 0 ? ClimbSkin.Of(lead) : Cream;
            if (Town) wayPlate.style.display = lead >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void StepCrowns(float dt)
        {
            if (crowns[0] == null) return;
            float seen = RowShown;
            for (int i = 0; i < 3; i++)
            {
                crownPop[i] = Mathf.MoveTowards(crownPop[i], 0, dt * 2.4f);
                bool leads = slots[i] >= 0 && slots[i] == lead;
                float beat = leads || slots[i] < 0 || hover != slots[i] ? 0 : .12f;
                if (Town)
                {
                    askShown[i] = Mathf.MoveTowards(askShown[i], leads || rowAt == i ? 1 : 0, dt * 8);
                    crownHits[i].pickingMode = askShown[i] > .3f ? PickingMode.Position : PickingMode.Ignore;
                    beat *= .3f;
                }
                crownHits[i].style.opacity = dragKind >= 0 || placing >= 0 ? 0 : seen * (Town ? askShown[i] : leads ? 1 : .55f + 3 * beat);
                crownHits[i].style.scale = new Scale(Vector3.one * (1 + beat + .8f * crownPop[i] * crownPop[i]));
                crownHits[i].style.translate = new Translate(0, slots[i] >= 0 ? 5 * Mathf.Sin(maskClock * 2.3f + figs[slots[i]].Phase) : 0);
            }
            if (Town) { wayPlate.style.opacity = seen; return; }
            for (int k = 0; k < Kinds; k++) standCrowns[k].style.opacity = stands[k].Shown * (figs[k].Fly < 1 ? 0 : 1);
            wayWord.style.opacity = seen;
        }

        const float WayRow = 96;

        /// <summary>Its way on the card: the name and what it does; under it the deed that earns it with its bar, or the
        /// button that lets it lead.</summary>
        void WayOn(VisualElement card, int kind, float x, float y, float w)
        {
            var tint = ClimbSkin.Of(kind);
            var ink = inkNow.Ink;
            bool can = P.CanLead(kind), leads = lead == kind && Worn(kind);
            var row = Ui.Rect(card, x, y, w, WayRow - 8, Color.clear);
            row.name = "room-way";
            row.pickingMode = PickingMode.Ignore;
            Ui.Rect(row, 0, 0, w, 1.5f, new Color(ink.r, ink.g, ink.b, .2f)).pickingMode = PickingMode.Ignore;
            new CrownMark(row, 11, 19, 22).Hollow(!can, new Color(tint.r, tint.g, tint.b, .8f));
            Fonts.Title(Ui.Text(row, 30, 20, ClimbLeads.Names[kind], 19, can ? tint : Color.Lerp(tint, ink, .3f), false, 0, .5f));
            Ui.Text(row, 0, 36, ClimbLeads.Words(kind), 13.5f, Color.Lerp(ink, Graphite, .25f), false, 0, 0, w);
            if (!can)
            {
                int at = ClimbLeads.DeedAt[kind], now = Mathf.Min(at, P.Deeds[kind]);
                float low = Town ? 5 : 0;
                Ui.Text(row, 0, 78 + low, ClimbLeads.DeedWords(kind), 13.5f, tint, true, 0, .5f);
                Ui.Text(row, w, 78 + low, $"{now} / {at}", 13.5f, tint, true, 1, .5f);
                new ClimbBox(row, 0, 88 + low, w, 5, 2.5f).Set(new Color(ink.r, ink.g, ink.b, .14f), Color.clear, 0);
                if (now > 0) new ClimbBox(row, 0, 88 + low, Mathf.Max(5, w * now / at), 5, 2.5f).Set(tint, Color.clear, 0);
                return;
            }
            if (P.LeadDeep[kind] > 0)
                Tooltip.Attach(row, ClimbLeads.Names[kind], P.LeadWins[kind] > 0 ? $"Runs won: {P.LeadWins[kind]}. Deepest: {P.LeadDeep[kind]}." : $"Deepest climb won: {P.LeadDeep[kind]}.");
            if (!Worn(kind)) return;
            var b = Ui.Rect(card, x + w - 104, y + 6, 104, 27, Color.clear);
            b.name = "room-lead";
            var box = new ClimbBox(b, 0, 0, 104, 27, 8);
            void Paint(bool hot) => box.Set(leads ? (hot ? Color.Lerp(ClimbSkin.Gold, Color.black, .2f) : ClimbSkin.Gold) : new Color(ink.r, ink.g, ink.b, hot ? .16f : .05f),
                leads ? ClimbSkin.Gold : new Color(ink.r, ink.g, ink.b, .6f), 1.5f);
            Paint(false);
            Ui.Text(b, 52, 13, leads ? "Leads" : "Let it lead", 14.5f, leads ? Cream : ink, true, .5f, .5f);
            Click(b, () => Crown(kind));
            b.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
            b.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
        }
    }
}
