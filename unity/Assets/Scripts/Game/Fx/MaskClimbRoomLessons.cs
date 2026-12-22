using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The room's first minutes (2026-12-20): before any climb, an arrow on the door's Climb sign; back from the first
    // climb with ink enough, a ring on the cheapest thing he can afford, whatever it is (2026-12-21; on a file that has
    // bought nothing that is a fire upgrade: an arrow on the fire, then the ring on that step's price). A mask's mastery or
    // the mask itself is ringed when its card is open. Gone for good after his first buy. Nothing else in the room is
    // explained.
    public sealed partial class MaskClimbRoom
    {
        ClimbCue roomCue;
        ClimbBox roomRing;
        // What the cue rings: the cheapest thing his ink buys now.
        ClimbBuy FirstBuy => P.Cheapest();

        void MakeRoomLesson()
        {
            roomRing = new ClimbBox(Root, 0, 0, 10, 10, 12);
            roomRing.style.display = DisplayStyle.None;
            roomCue = new ClimbCue(Root, ClimbCue.Sign.Arrow, "", inkNow.Accent, inkNow.Ink);
        }

        /// <summary>No climb played yet on this file: nothing earned and the first floor never cleared.</summary>
        static bool NeverClimbed => !HasInk && !ClimbStore.Learned(ClimbLesson.FirstFloor) && !ClimbStore.Learned(ClimbLesson.Click);

        void StepRoomLesson(float dt)
        {
            if (roomCue == null) return;
            roomCue.Paint(inkNow.Accent, inkNow.Ink);
            bool settled = brushed && clock >= TowerDue + .8f;
            string words = null;
            Vector2 at = default;
            var dir = ClimbCue.Dir.Down;
            Rect ring = default;
            // Before any climb: a bare arrow on the door's Climb sign (the sign says the rest).
            if (settled && NeverClimbed && card == null && WornCount == 3)
            {
                words = "";
                at = Town ? new Vector2(BarButton.center.x, BarButton.y - 6) : new Vector2(Sign.x, Sign.y - 33);
            }
            else if (Town && settled && (!ClimbStore.Learned(ClimbLesson.Ink) || !P.Lit(ClimbTown.Clock)) && HasInk && FirstBuy is var here && here.Price > 0)
            {
                // In the town: a ring on the price at the place itself, and an arrow over its house; with its card open, on the
                // card's button.
                int at0 = here.At;
                var button = shown == at0 ? card?.Q(here.Mastery ? "room-master" : ClimbTown.IsMask(at0) ? "room-card-buy" : "room-place-buy")
                    : card == null ? houses[at0].Tag.Q("room-tag-" + at0) : null;
                if (button != null && button.worldBound.width > 0)
                {
                    var b = Root.WorldToLocal(button.worldBound);
                    ring = new Rect(b.xMin - 5, b.yMin - 5, b.width + 10, b.height + 10);
                    if (roomRing.parent.IndexOf(roomRing) != roomRing.parent.childCount - 1) roomRing.BringToFront();
                    if (card == null)
                    {
                        words = "Spend ink";
                        at = OnScreen(TownHouse.Spots[at0].Feet) - new Vector2(0, TownHouse.High(at0) + 6);
                    }
                }
            }
            else if (settled && !ClimbStore.Learned(ClimbLesson.Ink) && HasInk && FirstBuy is var buy && buy.Price > 0 && buy.Thing < 0)
            {
                // A mask or its mastery: the ring on its price while its card is open; a mask to buy, on its stand's price
                // while no card is open.
                var button = shown == buy.Mask ? card?.Q(buy.Mastery ? "room-master" : "room-card-buy")
                    : card == null && !buy.Mastery ? standTags[buy.Mask].Q("room-tag-" + buy.Mask) : null;
                if (button != null && button.worldBound.width > 0)
                {
                    var b = Root.WorldToLocal(button.worldBound);
                    ring = new Rect(b.xMin - 5, b.yMin - 5, b.width + 10, b.height + 10);
                    if (roomRing.parent.IndexOf(roomRing) != roomRing.parent.childCount - 1) roomRing.BringToFront();
                }
            }
            else if (settled && !ClimbStore.Learned(ClimbLesson.Ink) && HasInk && FirstBuy is var step && step.Price > 0)
            {
                var button = shown == CampCard ? card?.Q("room-hero-" + step.Thing) : null;
                if (button != null && button.worldBound.width > 0)
                {
                    // In the camp's card: a pulsing ring on the step's price (an arrow there covered the row's pips).
                    var b = Root.WorldToLocal(button.worldBound);
                    ring = new Rect(b.xMin - 5, b.yMin - 5, b.width + 10, b.height + 10);
                    if (roomRing.parent.IndexOf(roomRing) != roomRing.parent.childCount - 1) roomRing.BringToFront();
                }
                else if (card == null && campShown > .9f)
                {
                    // On the camp from the open square below it, clear of the banners above.
                    words = "Spend ink";
                    dir = ClimbCue.Dir.Up;
                    at = new Vector2(CampFeet.x + 10, CampFeet.y + 12);
                }
            }
            roomCue.On = words != null;
            if (words != null)
            {
                var label = roomCue.Q<Label>();
                label.text = words;
                label.style.display = words.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                roomCue.Pointing = dir;
                roomCue.Point(at.x, at.y);
            }
            roomCue.Step(dt);
            roomRing.style.display = ring.width > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (ring.width > 0)
            {
                Ui.Place(roomRing, ring.x, ring.y);
                Ui.Size(roomRing, ring.width, ring.height);
                float pulse = .5f + .5f * Mathf.Sin(clock * 6);
                roomRing.Set(Color.clear, inkNow.Accent, 2.5f + 1.5f * pulse);
            }
        }

        /// <summary>For the driver: the room's cue words while one is up ("" for none).</summary>
        public string CueNow => roomRing != null && roomRing.style.display == DisplayStyle.Flex ? "ring" : roomCue == null || !roomCue.On ? "" : roomCue.Q<Label>().text is var w && w.Length > 0 ? w : "arrow " + roomCue.Pointing;
    }
}
