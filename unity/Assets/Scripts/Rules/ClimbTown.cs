using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// The city at the tower's foot, won back place by place (2026-12-23): what stands in it and the order its places come free.
    /// A mask's house is lit when he owns the mask and a thing's when he has its first step, so an old save opens with
    /// everything it owns lit; only the printer, the fortune teller and the bell are kept on their own (ClimbProgress.Town).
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
        public static bool IsMask(int place) => place >= 0 && place < MaskClimb.Kinds;
        /// <summary>The upgrade whose dots a place carries (-1: none).</summary>
        public static int ThingOf(int place) => place >= Clock && place < Clock + ClimbGrowth.Things ? place - Clock : -1;
        /// <summary>One of the three without dots.</summary>
        public static bool IsShop(int place) => place >= Printer && place <= Bell;
        public static string NameOf(int place) => IsMask(place) ? ClimbBook.MaskNames[place]
            : IsShop(place) ? Names[place - Printer] : place == Tower ? "The last fight" : ThingNames[ThingOf(place)];

        /// <summary>What one of the three gives, in one line.</summary>
        public static string Words(int place) => place switch
        {
            Printer => "Every run starts with a card.",
            Fortune => "Once a fight, deal the cards again.",
            Bell => "Every fight pays more ink.",
            _ => ""
        };

        // A curse on the row for more ink (`dotnet bots.dll tolls`). Nothing in the city sets one since 2026-12-23.
        static readonly float[] TollPays = { 1.3f, 1.2f, 1.1f, 1.3f };
        public static float TollPay(int curse) => curse >= 0 && curse < TollPays.Length ? TollPays[curse] : 1;
        public const int Tolls = (int)ClimbCurse.ShortRow + 1;
    }
}
