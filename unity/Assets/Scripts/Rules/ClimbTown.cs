using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// The town at the tower's foot (2026-12-22): every place in it, what it costs to light and which lit place shows it.
    /// A mask's house is lit when he owns the mask and an upgrade's when he has its first step, so an old save opens with
    /// everything it owns lit; only the printer, the fortune teller and the bell are kept on their own (ClimbProgress.Town).
    /// Each of those three gives one option for a run, never a plain number.
    /// </summary>
    public static class ClimbTown
    {
        // Kept by number in the progress file: 0 to 9 are the masks' houses. New places go at the end, none is ever moved.
        public const int Printer = 10, Fortune = 11, Bell = 12,
            // The four upgrades' places, in the order of ClimbGrowth.Slow .. Picks.
            Clock = 13, Mender = 14, Well = 15, School = 16, Places = 17;

        /// <summary>The tower over the city: its last fight. No place of its own number, for it is never lit.</summary>
        public const int Tower = 99;

        // The city is won back in this order, whatever a place holds (2026-12-23): masks first, a thing between them. The three
        // houses of the start are not in it.
        static readonly int[] order =
        {
            MaskClimb.Thorn, MaskClimb.Storm, MaskClimb.Stone, Clock, MaskClimb.Frost, Mender, MaskClimb.Fang, MaskClimb.Shell,
            Fortune, Well, MaskClimb.Ram, Printer, School, Bell
        };
        public static IReadOnlyList<int> Order => order;
        /// <summary>How many dark places can be fought for at once.</summary>
        public const int OpenAtOnce = 3;

        static readonly string[] Names = { "Printer", "Fortune teller", "Bell" }, ThingNames = { "Clock", "Mender", "Well", "School" };
        static readonly int[] Prices = { 45, 70, 90 };
        public static bool IsMask(int place) => place >= 0 && place < MaskClimb.Kinds;
        /// <summary>The upgrade a place sells the steps of (-1: none).</summary>
        public static int ThingOf(int place) => place >= Clock && place < Clock + ClimbGrowth.Things ? place - Clock : -1;
        /// <summary>One of the three that are lit once, with ink.</summary>
        public static bool IsShop(int place) => place >= Printer && place <= Bell;
        public static int PriceOf(int place) => IsShop(place) ? Prices[place - Printer] : 0;
        public static string NameOf(int place) => IsMask(place) ? ClimbBook.MaskNames[place]
            : IsShop(place) ? Names[place - Printer] : place == Tower ? "The last fight" : ThingNames[ThingOf(place)];

        /// <summary>What lighting one of the three gives, in one line.</summary>
        public static string Words(int place) => place switch
        {
            Printer => OneRoad ? "Every run starts with a card." : "Start a run with a row card of your choice.",
            Fortune => "Once a fight, deal the cards again.",
            Bell => "Every fight pays more ink.",
            _ => ""
        };

        // The lit places that bring a dark one out of the night, any one of them; null: seen from the start.
        static readonly int[][] Near =
        {
            null, null, null, null, new[] { MaskClimb.Thorn }, new[] { MaskClimb.Storm },
            new[] { Clock }, new[] { MaskClimb.Stone, MaskClimb.Fang }, new[] { MaskClimb.Stone, MaskClimb.Fang }, new[] { Clock },
            new[] { Mender, Well }, new[] { Printer, School }, new[] { Fortune },
            null, new[] { Clock }, new[] { Clock }, new[] { Mender, Well }
        };
        public static int[] NearOf(int place) => Near[place];

        // One road of lights (2026-12-23, his "City also is just confusing"): the city sells one thing at a time, the first on
        // this road he does not have yet. Each is a place and the step it takes there (a mask or a shop has one). New masks
        // carry the road, and one is the very first light, so the second run already plays differently; the small steps fill
        // the gaps; one or two lights a run. Behind it: the worn masks' mastery.
        static readonly (int Place, int Step)[] Road =
        {
            (MaskClimb.Stone, 1), (Mender, 1), (Fortune, 1), (Clock, 1), (MaskClimb.Shell, 1), (School, 1), (Well, 1), (Printer, 1), (MaskClimb.Ram, 1),
            (Clock, 2), (Mender, 2), (Well, 2), (MaskClimb.Fang, 1), (School, 2), (Clock, 3), (Mender, 3), (Well, 3), (School, 3)
        };
        // Each light a little dearer than the one before, whatever it is (2026-12-23: with the old prices a good player had
        // eight of them after his first run and all after five). Even a first run lost early pays for the first; the whole road
        // takes about two hours. Counted with the bots' `lights`.
        internal static int[] RoadPrice = { 20, 80, 130, 170, 215, 260, 300, 345, 390, 435, 480, 525, 570, 620, 670, 720, 780, 900 };
        public static int PriceOn(int i) => RoadPrice[Math.Min(i, RoadPrice.Length - 1)];
        public static int RoadLong => Road.Length;
        public static (int Place, int Step) OnRoad(int i) => Road[i];
        /// <summary>The city sells one thing at a time, along its road.</summary>
        public static bool OneRoad => MaskClimb.Merged;

        // What a climb pays with each curse taken along, by what it costs a run (`dotnet bots.dll tolls`): frozen blocks lose
        // a tenth of the climbs, a short row a little less, a hidden block nothing to a bot, and hard doors even help.
        static readonly float[] TollPays = { 1.3f, 1.2f, 1.1f, 1.3f };
        public static float TollPay(int curse) => curse >= 0 && curse < TollPays.Length ? TollPays[curse] : 1;
        /// <summary>The plates that stand in the printer from the start, so it is of use the day it is lit.</summary>
        public static readonly RowCard[] FirstPlates = { RowCard.Sandwich, RowCard.LongPieces, RowCard.Ripen };
        /// <summary>The curses the bell offers: the first ones of ClimbCurse, each a rule of the row on its own.</summary>
        public const int Tolls = (int)ClimbCurse.ShortRow + 1;
    }

    /// <summary>A thing ink can buy: its price (0: nothing) and what it is, the rest -1.</summary>
    public struct ClimbBuy
    {
        public int Price, Thing, Mask, Place;
        // A mastery step of Mask, not the mask itself.
        public bool Mastery;
        public ClimbBuy(int price, int thing, int mask, bool mastery, int place = -1) { Price = price; Thing = thing; Mask = mask; Mastery = mastery; Place = place; }
        public static ClimbBuy None => new ClimbBuy(0, -1, -1, false);
        /// <summary>The place in the town it is bought at (-1: nothing).</summary>
        public int At => Place >= 0 ? Place : Mask >= 0 ? Mask : Thing >= 0 ? ClimbTown.Clock + Thing : -1;
    }
}
