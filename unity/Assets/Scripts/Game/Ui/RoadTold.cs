using System;
using System.Globalization;
using Drakepg.Rules;

namespace Drakepg
{
    /// <summary>
    /// The few words there are for a hero's blocks, his weapons and the two skills of his third level, one of which he takes (2026-12-24;
    /// "cards" in the code: nobody who had not seen the game knew what a card was). One short line for what a block does, with the one
    /// number or the seconds that make two and three joined worth waiting for. The numbers are the rules' own (RoadFight.Does).
    /// </summary>
    internal static class RoadTold
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;

        /// <summary>One of the two is waited for.</summary>
        public const string Choose = "Choose a skill";

        /// <summary>What he holds, his first weapon or the other one.</summary>
        public static string Weapon(int kind, int arm) => kind == Stone ? arm == 1 ? "Thunder hammer" : "Hammer" : kind == Fire ? arm == 1 ? "Lantern" : "Torch" :
            kind == Ram ? arm == 1 ? "Chain hook" : "Axe" : kind == Frost ? arm == 1 ? "Fishing rod" : "Sword" : kind == Thorn ? arm == 1 ? "Seed bag" : "Staff" : arm == 1 ? "Crossbow" : "Bow";

        /// <summary>And its picture (scripts/climb_weapons.py).</summary>
        public static string WeaponArt(int kind, int arm) => "weapon_" + (kind == Stone ? arm == 1 ? "thunder" : "hammer" : kind == Fire ? arm == 1 ? "lantern" : "torch" :
            kind == Ram ? arm == 1 ? "hook" : "axe" : kind == Frost ? arm == 1 ? "rod" : "sword" : kind == Thorn ? arm == 1 ? "seeds" : "staff" : arm == 1 ? "crossbow" : "bow");

        static string N(double x) => ((int)Math.Round(x)).ToString();
        static string S(double x) => x.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>The name of a card of his third level, 1 or 2 (RoadPicks.cs).</summary>
        public static string Card(int kind, int pick)
        {
            bool one = pick == 1;
            switch (kind)
            {
                case Stone: return one ? "Comes back" : "Rolls on";
                case Ram: return one ? "Fury" : "Throw";
                case Frost: return one ? "Shatter" : "Ice road";
                case Fire: return one ? "Twins" : "Once more";
                case Thorn: return one ? "Brambles" : "Overflow";
                default: return one ? "Quills" : "Rain";
            }
        }

        /// <summary>And what it does.</summary>
        public static string CardDoes(int kind, int arm, int pick)
        {
            bool one = pick == 1;
            switch (kind)
            {
                case Stone: return one ? "A single that stops a big blow comes back" : "Three joined: the wall rolls down the road";
                case Ram: return one ? arm == 1 ? "Pressed quickly, each hook reaches farther" : "Pressed quickly, each block runs farther" : arm == 1 ? "Small ones crash into the big one" : "Small ones fly into the big one";
                case Frost: return one ? "Whoever falls frozen bursts" : arm == 1 ? "The slam leaves ice, they slip on it" : "The ice stays, they slip on it";
                case Fire: return one ? "A single block goes off twice" : "Joined blocks go off again, a size smaller";
                case Thorn: return arm == 1 ? one ? "Roots grow too and slow them" : "Withering flowers burst into seeds" : one ? "The roots stay and slow them" : "Spare health flies at them as spikes";
                default: return one ? "Five arrows in the same monster explode" : arm == 1 ? "Two bolts instead of one" : "Twice the arrows, all over them";
            }
        }

        /// <summary>What a block of this size does (4: his round one), when his blows are this hard and he wears this card (0: none).</summary>
        public static string Does(int kind, int arm, int size, double might, int pick = 0)
        {
            bool own = size >= RoadFight.Round;
            if (own) arm = 0;
            string hits = N(RoadFight.Does(kind, size, might, arm));
            // His round one is not in the row by chance: it comes when so many of his blocks are used.
            if (own) return $"After {RoadKits.Of(kind).Calls} blocks: " + Whole(kind, hits, might);
            int many = RoadFight.Count(kind, size, arm);
            // Small things that come in numbers: one of the big ones feels half of each.
            string big = $", {N(RoadFight.Does(kind, size, might, arm) * .5)} to a big one";
            switch (kind)
            {
                case Stone:
                    if (arm == 1) return $"A wall, and lightning into {many} for {hits}";
                    return $"A wall for {S(RoadFight.WallTime[size - 1])} seconds, " + (size >= 3 ? "holds a giant" : "throws a striker back");
                case Fire:
                    // The second time it is as big as with one block less.
                    bool once = pick == 2 && size > 1;
                    if (arm == 1) return $"{(once ? many + RoadFight.Count(kind, size - 1, arm) : pick == 1 && size == 1 ? many + RoadFight.Twice : many)} flames on the road, {hits} each{big}";
                    if (pick == 1 && size == 1) return $"Two balls, {hits} each";
                    return $"Burns {(size == 1 ? "one" : size == 2 ? "a group" : "a crowd")} for {hits}{(once ? $", then for {N(RoadFight.Does(kind, size - 1, might, arm))} more" : "")}";
                case Ram when arm == 1: return $"Heaps them up, {hits} to a big one, stops a blow";
                case Ram: return $"Storms through them for {hits}, stops a blow";
                case Thorn when arm == 1:
                    return $"{(size == 1 ? "A flower shoots" : size == 2 ? "Two flowers shoot" : "Three flowers shoot")} {S(RoadFight.FlowerTime)} seconds, " + (size == 3 ? "one is huge, no healing" : $"{hits} a seed{big}");
                case Thorn: return $"Heals all three for {N(RoadFight.Heals(size, might))}";
                case Frost when arm == 1: return $"Slams {(size == 1 ? "one on the others" : size == 2 ? "a big one on them" : "a big one on all")} for {hits}, stops a blow";
                case Frost: return $"Freezes them for {S(RoadFight.Ices(size))} seconds, stops a blow";
                default:
                    if (arm == 1) return $"{(pick == 2 ? "Two bolts" : "A bolt")} through {(size == 3 ? "all" : many.ToString())}, {hits} each";
                    if (pick == 2) return $"{RoadFight.Rains(size)} arrows into the crowd, {hits} each";
                    return size == 1 ? $"An arrow for {hits}, stops a blow" : $"{many} arrows, {hits} each, the first stops a blow";
            }
        }

        /// <summary>What his round block does.</summary>
        static string Whole(int kind, string hits, double might)
        {
            const int Size = RoadFight.Round;
            switch (kind)
            {
                case Stone: return $"a wall for {S(RoadFight.WallTime[Size - 1])} seconds, holds a giant";
                case Fire: return $"burns everybody for {hits}";
                case Ram: return $"a herd runs them over for {hits}";
                case Thorn: return $"heals {N(RoadFight.Heals(Size, might))} or wakes a fallen one";
                case Frost: return $"freezes them all for {S(RoadFight.Ices(Size))} seconds";
                default: return $"one huge arrow for {hits}";
            }
        }

        /// <summary>One word for what one block of his does, for the change a level makes, and how much it is.</summary>
        public static string Blow(int kind, int arm) =>
            kind == Stone ? arm == 1 ? "Lightning" : "Counter" : kind == Fire ? arm == 1 ? "Flame" : "Fire" : kind == Ram ? arm == 1 ? "Hook" : "Horns" : kind == Thorn ? arm == 1 ? "Seed" : "Heal" : kind == Frost ? arm == 1 ? "Slam" : "Hit" : arm == 1 ? "Bolt" : "Arrow";
        public static int Much(int kind, int arm, double might) => (int)Math.Round(kind == Thorn && arm == 0 ? RoadFight.Heals(1, might) : RoadFight.Does(kind, 1, might, arm));

        /// <summary>It goes into several at once, each feels that much: not to be read beside the one big blow of his first weapon.</summary>
        public static string Each(int kind, int arm) => arm == 1 && (kind == Stone || kind == Fire || kind == Bow) ? " each" : "";

        /// <summary>Not to be had yet: which of the tree's buds holds it. The weapon of somebody who is not his hangs in none: first he takes him in.</summary>
        public static string Grows(RoadGains gains, int thing) =>
            RoadThing.IsArm(thing) && !gains.Owns(RoadThing.Kind(thing)) ? "Needs " + ClimbBook.MaskNames[RoadThing.Kind(thing)]
            : gains.Hangs(0) == thing || gains.Hangs(1) == thing ? "In the next bud" : "In a later bud";

        /// <summary>What his round block is, when it comes with his first level.</summary>
        public static string Own(int kind) =>
            kind == Stone ? $"{S(RoadFight.WallTime[RoadFight.Round - 1])} second wall" : kind == Fire ? "Burns them all" : kind == Ram ? "A whole herd" : kind == Thorn ? "Wakes the fallen" : kind == Frost ? "Freezes them all" : "One huge arrow";
    }
}
