using System;
using System.Globalization;
using Drakepg.Rules;

namespace Drakepg
{
    /// <summary>
    /// The few words the town has for a hero's blocks and weapons (2026-12-24): one short line for what a block does, with the one
    /// number or the seconds that make two and three joined worth waiting for. The numbers are the rules' own (RoadFight.Does).
    /// </summary>
    internal static class RoadTold
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;

        /// <summary>What he holds, his first weapon or the other one.</summary>
        public static string Weapon(int kind, int arm) => kind == Stone ? arm == 1 ? "Thunder hammer" : "Hammer" : kind == Fire ? arm == 1 ? "Lantern" : "Torch" : arm == 1 ? "Crossbow" : "Bow";

        /// <summary>And its picture (scripts/climb_weapons.py).</summary>
        public static string WeaponArt(int kind, int arm) => "weapon_" + (kind == Stone ? arm == 1 ? "thunder" : "hammer" : kind == Fire ? arm == 1 ? "lantern" : "torch" : arm == 1 ? "crossbow" : "bow");

        static string N(double x) => ((int)Math.Round(x)).ToString();
        static string S(double x) => x.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>What a block of this size does (4: his round one), when his blows are this hard.</summary>
        public static string Does(int kind, int arm, int size, double might)
        {
            bool own = size >= RoadFight.Round;
            if (own) arm = 0;
            string hits = N(RoadFight.Does(kind, size, might, arm));
            int many = RoadFight.Count(kind, size, arm);
            switch (kind)
            {
                case Stone:
                    if (arm == 1) return $"A wall, and lightning into {many} for {hits}";
                    return $"A wall for {S(RoadFight.WallTime[size - 1])} seconds" + (size >= 3 ? ", holds a giant" : "");
                case Fire:
                    if (own) return $"Burns everybody for {hits}";
                    return arm == 1 ? $"{many} flames wait on the road, {hits} each" : $"Burns {(size == 1 ? "one" : size == 2 ? "a group" : "a crowd")} for {hits}";
                case Ram: return own ? $"A herd runs them all over for {hits}" : $"Storms through them for {hits}";
                case Thorn: return own ? $"Heals {N(RoadFight.Heals(size, might))}, or wakes a fallen one" : $"Heals all three for {N(RoadFight.Heals(size, might))}";
                case Frost: return $"Freezes them {(own ? "all " : "")}for {S(RoadFight.Ices(size))} seconds";
                default:
                    if (own) return $"One huge arrow for {hits}";
                    if (arm == 1) return $"A bolt through {(size == 3 ? "all" : many.ToString())}, {hits} each";
                    return size == 1 ? $"An arrow for {hits}" : $"{many} arrows, {hits} each";
            }
        }

        /// <summary>One word for what one block of his does, for the change a level makes, and how much it is.</summary>
        public static string Blow(int kind, int arm) =>
            kind == Stone ? arm == 1 ? "Lightning" : "Throws" : kind == Fire ? arm == 1 ? "Flame" : "Fire" : kind == Ram ? "Horns" : kind == Thorn ? "Heals" : kind == Frost ? "Ice" : arm == 1 ? "Bolt" : "Arrow";
        public static int Much(int kind, int arm, double might) => (int)Math.Round(kind == Thorn ? RoadFight.Heals(1, might) : RoadFight.Does(kind, 1, might, arm));

        /// <summary>What his round block is, when it comes with his first level.</summary>
        public static string Own(int kind) =>
            kind == Stone ? "Holds everything" : kind == Fire ? "Burns them all" : kind == Ram ? "A whole herd" : kind == Thorn ? "Wakes the fallen" : kind == Frost ? "Freezes them all" : "One huge arrow";
    }
}
