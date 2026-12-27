using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A change of the three who fight (2026-12-24, his "uh, I just pressed swap now, don't know what I did even"): only three can fight, so one of the four
    /// goes home, and each of them stands there on a card of the same form with the same words on its button (RoadChoice). The same in the town, for a new
    /// hero, and on the heroes' screen. Once there is a fight from all sides, each card says which way he strikes (RoadStrikes).
    /// What comes of it is shown with their bodies afterwards, and whoever is at home has "At home" on his plate.
    /// </summary>
    internal static class RoadStay
    {
        const string Three = "Only three can fight";

        /// <summary>The line under the cards: which crowd waits, if it has a name; else that nobody is at home for nothing.</summary>
        static (string words, string sign) Under(RoadGains gains)
        {
            string crowd = RoadCrowd.Name(gains.Waiting);
            return crowd != null ? ($"Next fight: {crowd}", "fights") : ("At home they still earn paper", "paper");
        }

        static RoadChoice.Card Of(RoadGains gains, int kind, string button, Action press) => new RoadChoice.Card
        {
            Id = "road-stay-" + kind, Kind = kind, Arm = gains.Holds[kind], Name = ClimbBook.MaskNames[kind], Small = $"{RoadKit.Role(kind)}, level {gains.StepsOf(kind) + 1}", SmallMark = RoadKit.RoleMark(kind),
            // No sentence of its own: only the room for one, for a sign goes before these words (Strikes).
            Does = RoadStrikes.Shown(gains) ? "" : null, Button = button, Press = press
        };

        /// <summary>Which way each of them strikes, where a talent's card has its sentence.</summary>
        static RoadChoice Strikes(RoadChoice choice, RoadGains gains, List<RoadChoice.Card> cards)
        {
            if (!RoadStrikes.Shown(gains)) return choice;
            foreach (var c in cards)
            {
                // The sentence's room, counted from the card's lower edge: 14 and the button's 44 under it, 14 more to the button, 50 high (RoadChoice.Make).
                float w = c.Lifts.style.width.value.value, h = c.Lifts.style.height.value.value;
                int arm = gains.Holds[c.Kind], pick = gains.Picks[c.Kind];
                string says = RoadTold.Strikes(c.Kind, arm, pick);
                if (says == null) continue;
                var row = RoadKit.Row(c.Lifts, 0, h - 122, w, 50);
                // (With seven at home the cards are narrower than the words were.)
                bool narrow = w < 180;
                RoadStrikes.Sign(row, RoadFight.AllAround(c.Kind, arm, pick), narrow ? 16 : 20, RoadKit.Dark);
                row.Add(RoadKit.In(says, narrow ? 16 : 19, RoadKit.Dark, false, narrow ? 5 : 7));
            }
            return choice;
        }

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
            var under = Under(gains);
            return Strikes(new RoadChoice(on, "Who goes home?", under.words, cards, back, 0, Three, under.sign, anew), gains, cards);
        }

        /// <summary>`goes`, one of the three, goes home: one of those who are there fights instead.</summary>
        public static RoadChoice Instead(VisualElement on, RoadGains gains, int goes, Action<int> comes, Action back)
        {
            var cards = new List<RoadChoice.Card>();
            foreach (int k in gains.Rest) if (gains.Owns(k)) { int kind = k; cards.Add(Of(gains, kind, "Take along", () => comes(kind))); }
            var under = Under(gains);
            return Strikes(new RoadChoice(on, $"Who fights for {ClimbBook.MaskNames[goes]}?", under.words, cards, back, 0, $"{ClimbBook.MaskNames[goes]} goes home", under.sign), gains, cards);
        }
    }
}
