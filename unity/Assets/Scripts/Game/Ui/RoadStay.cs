using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// "Who stays home?" (2026-12-24, his "uh, I just pressed swap now, don't know what I did even"): three fight, so when somebody joins them one of
    /// the three stays at home. That is the one question, asked with their faces on the one kind of page there is (RoadTownPanel), the same in the
    /// town and on the heroes' screen. What comes of it is shown with their bodies: RoadTown.Settle, RoadShelf.Change.
    /// </summary>
    internal static class RoadStay
    {
        /// <summary>`comes`: who joins the three. `turned`: it follows another page. `self`: he can be left at home himself, by a button of his own that does
        /// what `back` does. `stays`: one of the three is chosen.</summary>
        public static RoadTownPanel Page(VisualElement on, RoadGains gains, int comes, bool turned, bool self, Action<int> stays, Action back)
        {
            var cards = new List<RoadTownPanel.Card>();
            var three = gains.Three();
            // From left to right as they stand on the road: the one in front is the last.
            for (int i = three.Length - 1; i >= 0; i--)
            {
                int kind = three[i].Kind;
                cards.Add(new RoadTownPanel.Card
                {
                    Id = "road-stay-" + kind, Name = ClimbBook.MaskNames[kind], Ink = RoadCut.Of(kind), Does = $"Level {gains.StepsOf(kind) + 1}", Button = "Stays home",
                    Picture = (box, x, foot, w, h) => RoadTownThing.Picture(box, x, foot, w, h, kind, gains.Holds[kind]), Press = _ => stays(kind)
                });
            }
            return new RoadTownPanel(on, "Who stays home?", "Three fight. Whoever stays home brings paper.", cards, false, back, turned: turned,
                plain: self ? $"{ClimbBook.MaskNames[comes]} stays home" : null, plainId: "road-stay-self");
        }
    }
}
