using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// "Who stays home?" (2026-12-24, his "uh, I just pressed swap now, don't know what I did even"): three fight, so when somebody joins them one of
    /// the four stays at home. That is the one question, asked with all four faces on the one kind of page there is (RoadTownPanel), the same in the
    /// town and on the heroes' screen: he who comes is the first of them, or strangers looked for him. What comes of it is shown with their bodies:
    /// RoadTown.Settle, RoadShelf.Change.
    /// </summary>
    internal static class RoadStay
    {
        /// <summary>`comes`: who joins the three. `turned`: it follows another page. `anew`: he has just come out of the tree, else he was at home. `stays`:
        /// one of the three does; `back`: he does himself.</summary>
        public static RoadTownPanel Page(VisualElement on, RoadGains gains, int comes, bool turned, bool anew, Action<int> stays, Action back)
        {
            RoadTownPanel.Card Of(int kind) => new RoadTownPanel.Card
            {
                Id = "road-stay-" + (kind == comes ? "self" : kind.ToString()), Name = ClimbBook.MaskNames[kind], Ink = RoadCut.Of(kind), Does = $"Level {gains.StepsOf(kind) + 1}",
                Button = "Stays home", Even = true, Mark = kind != comes ? null : anew ? "New" : "At home",
                Picture = (box, x, foot, w, h) => RoadTownThing.Picture(box, x, foot, w, h, kind, gains.Holds[kind]), Press = _ => { if (kind == comes) back(); else stays(kind); }
            };
            var cards = new List<RoadTownPanel.Card> { Of(comes) };
            var three = gains.Three();
            // From left to right as they stand on the road: the one in front is the last.
            for (int i = three.Length - 1; i >= 0; i--) cards.Add(Of(three[i].Kind));
            return new RoadTownPanel(on, "Who stays home?", "The other three fight. Whoever stays home brings paper.", cards, false, back, turned: turned);
        }
    }
}
