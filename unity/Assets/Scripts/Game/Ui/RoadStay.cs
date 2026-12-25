using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A change of the three who fight (2026-12-24, his "uh, I just pressed swap now, don't know what I did even"): only three can fight, so one of the four
    /// goes home, and each of them stands there on a card of the same form with the same words on its button (RoadChoice). The same in the town, for a new
    /// hero, and on the heroes' screen. What comes of it is shown with their bodies afterwards, and whoever is at home has "At home" on his plate.
    /// </summary>
    internal static class RoadStay
    {
        const string Three = "Only three can fight", Paper = "At home they still earn paper";

        static RoadChoice.Card Of(RoadGains gains, int kind, string button, Action press) => new RoadChoice.Card
        {
            Id = "road-stay-" + kind, Kind = kind, Arm = gains.Holds[kind], Name = ClimbBook.MaskNames[kind], Small = $"{RoadKit.Role(kind)}, level {gains.StepsOf(kind) + 1}", SmallSign = RoadKit.RoleSign(kind),
            Button = button, Press = press
        };

        /// <summary>`comes` joins the three: one of the four goes home. `anew`: he has just come out of the great tree. If it is he himself who goes home,
        /// `back` is done.</summary>
        public static RoadChoice Ask(VisualElement on, RoadGains gains, int comes, bool anew, Action<int> stays, Action back)
        {
            const string go = "Send home";
            var he = Of(gains, comes, go, back);
            he.Id = "road-stay-self";
            he.Mark = anew ? "New" : "Joins";
            var cards = new List<RoadChoice.Card> { he };
            // From left to right as they stand on the road: the one in front is the last.
            var three = gains.Three();
            for (int i = three.Length - 1; i >= 0; i--) { int kind = three[i].Kind; cards.Add(Of(gains, kind, go, () => stays(kind))); }
            return new RoadChoice(on, "Who goes home?", Paper, cards, back, 0, Three, "paper", anew);
        }

        /// <summary>`goes`, one of the three, goes home: one of those who are there fights instead.</summary>
        public static RoadChoice Instead(VisualElement on, RoadGains gains, int goes, Action<int> comes, Action back)
        {
            var cards = new List<RoadChoice.Card>();
            foreach (int k in gains.Rest) if (gains.Owns(k)) { int kind = k; cards.Add(Of(gains, kind, "Take along", () => comes(kind))); }
            return new RoadChoice(on, $"Who fights for {ClimbBook.MaskNames[goes]}?", Paper, cards, back, 0, $"{ClimbBook.MaskNames[goes]} goes home", "paper");
        }
    }
}
