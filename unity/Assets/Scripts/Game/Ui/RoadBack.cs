using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>One page between two fights: one of the five places, or a hero's own page with this leaf of it open.</summary>
    internal readonly struct RoadSpot
    {
        public readonly RoadPlace Place;
        /// <summary>Whose page it is; -1: the place itself.</summary>
        public readonly int Hero;
        public readonly RoadLeaf Leaf;

        public RoadSpot(RoadPlace place) => (Place, Hero, Leaf) = (place, -1, RoadLeaf.Skill);
        public RoadSpot(int hero, RoadLeaf leaf) => (Place, Hero, Leaf) = (RoadPlace.Heroes, hero, leaf);

        /// <summary>The same page, whichever leaf of it is open.</summary>
        public bool Is(RoadSpot other) => Place == other.Place && Hero == other.Hero;

        static readonly string[] Places = { "town", "heroes", "shop", "tree", "map" };
        /// <summary>What stands on the button that leads here.</summary>
        public string Words => "to " + (Hero >= 0 ? ClimbBook.MaskNames[Hero] : Places[(int)Place]);
    }

    /// <summary>
    /// The way he has come from the town, page by page (2027-01-02, the designer on the tree's page: "I missclicked on the tree, now don't know how to get back. I mean I do, but I had to think about it").
    /// One press leads into a page, and one press leads back to where that one was made: from a hero who was pressed in the street to the street, from one on the page of all heroes to that page, from the shop
    /// to the hero who sent him there. A word on the strip begins anew: from there it goes to the town. It is handed on from page to page and kept nowhere.
    /// </summary>
    internal sealed class RoadTrail
    {
        // From the town on, without the page he is on. No page is on it twice, so nobody is ever led in a circle.
        readonly List<RoadSpot> way = new List<RoadSpot>();

        public RoadSpot Now { get; private set; }
        /// <summary>He is in the town itself: there is nothing to go back to.</summary>
        public bool Home => way.Count == 0;
        /// <summary>Where "Back" leads.</summary>
        public RoadSpot Last => way[way.Count - 1];
        /// <summary>And how that is said on it; null in the town.</summary>
        public string Words => Home ? null : Last.Words;

        public RoadTrail(RoadPlace at) => Anew(at);

        /// <summary>A word on the strip: whatever lay before it is forgotten.</summary>
        public void Anew(RoadPlace at)
        {
            way.Clear();
            Now = new RoadSpot(RoadPlace.Town);
            To(new RoadSpot(at));
        }

        /// <summary>Something on the page leads there. If he has come by there already, he is back at it.</summary>
        public void To(RoadSpot to)
        {
            if (!to.Is(Now) && !Cut(to)) way.Add(Now);
            Now = to;
        }

        /// <summary>The page he is on becomes another one, and one press still leads back from it: on to the next hero, another leaf, and from the tree to the heroes once somebody has been chosen.</summary>
        public void Turn(RoadSpot to)
        {
            Cut(to);
            Now = to;
        }

        public RoadSpot Back()
        {
            if (Home) return Now;
            Now = Last;
            way.RemoveAt(way.Count - 1);
            return Now;
        }

        bool Cut(RoadSpot to)
        {
            int at = way.FindIndex(to.Is);
            if (at < 0) return false;
            way.RemoveRange(at, way.Count - at);
            return true;
        }
    }

    /// <summary>
    /// The way back: one button, the same one in the same place on every page between two fights and where a new hero is chosen: left of the red banner, as "Back" stands beside "Next" in any dialog of a PC, and
    /// close under what he reads there. It says where it leads, so that nobody has to think about it. Escape and the right mouse button do the same. The town itself has none.
    /// </summary>
    internal sealed class RoadBack
    {
        /// <summary>As high as the banner beside it, its left edge under that of the boards on the right (RoadTitle.Board). In the shop and on the map no other corner is free.</summary>
        public const float X = 868, Y = RoadGo.Y, W = RoadGo.X - 12 - X, H = RoadGo.H;
        readonly RoadKit.Knob knob;
        readonly Label where;

        public RoadBack(VisualElement on, string id, Action act)
        {
            knob = new RoadKit.Knob(on, X, Y, W, H, RoadKit.Push.Plain, id, act);
            var row = RoadKit.Row(knob.Face, 0, 8, W - 4, 27);
            var arrow = RoadCut.Part(row, 0, 0, 10, 16, ctx => RoadKit.Fill(ctx, RoadKit.Text, 6.4f, 0, 10, 0, 3.9f, 8, 10, 16, 6.4f, 16, 0, 8));
            arrow.style.position = Position.Relative;
            row.Add(RoadKit.In("Back", 22, RoadKit.Text, true, 8));
            where = RoadKit.Mid(knob.Face, 0, 35, W, "", 17, RoadKit.Card);
        }

        /// <summary>Where it leads; null: nowhere, and it is not there.</summary>
        public void Say(string words)
        {
            knob.style.display = words == null ? DisplayStyle.None : DisplayStyle.Flex;
            where.text = words ?? "";
        }
    }
}
