using System;
using System.Globalization;
using Drakepg.Rules;

namespace Drakepg
{
    /// <summary>
    /// Every word said of a hero (2026-12-25, after his six pictures of games that "are really clear"): what his skill is called and what it does, in at most
    /// eight words; for one, two and three joined blocks one number each, with a sign beside it; his special, his two weapons and the two talents of his
    /// third level ("cards" and "picks" in the code). The numbers are the rules' own (RoadFight.Does and its like), written down nowhere else.
    /// </summary>
    internal static class RoadTold
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = RoadFight.Hyena, Hare = RoadFight.Hare, Mosquito = RoadFight.Mosquito, Llama = RoadFight.Llama;

        /// <summary>What he holds, his first weapon or another one.</summary>
        public static string Weapon(int kind, int arm) => kind == Stone ? arm == 3 ? "Hockey stick" : arm == 2 ? "Frying pan" : arm == 1 ? "Thunder hammer" : "Hammer" : kind == Fire ? arm == 1 ? "Lantern" : "Torch" :
            kind == Ram ? arm == 1 ? "Chain hook" : "Axe" : kind == Frost ? arm == 1 ? "Fishing rod" : "Sword" : kind == Thorn ? arm == 2 ? "Chilli seeds" : arm == 1 ? "Seed bag" : "Staff" :
            kind == Hyena ? arm == 2 ? "Dartboard" : arm == 1 ? "Jack-in-the-box" : "Paste brush" : kind == Hare ? arm == 1 ? "Bell" : "Stamp" : kind == Mosquito ? arm == 1 ? "Drinking straw" : "Rapier" : kind == Llama ? arm == 1 ? "Endless scarf" : "Knitting needle" : arm == 1 ? "Crossbow" : "Bow";

        /// <summary>And its picture (scripts/climb_weapons.py).</summary>
        public static string WeaponArt(int kind, int arm) => "weapon_" + (kind == Stone ? arm == 3 ? "stick" : arm == 2 ? "pan" : arm == 1 ? "thunder" : "hammer" : kind == Fire ? arm == 1 ? "lantern" : "torch" :
            kind == Ram ? arm == 1 ? "hook" : "axe" : kind == Frost ? arm == 1 ? "rod" : "sword" : kind == Thorn ? arm == 2 ? "chilli" : arm == 1 ? "seeds" : "staff" :
            kind == Hyena ? arm == 2 ? "darts" : arm == 1 ? "box" : "brush" : kind == Hare ? arm == 1 ? "bell" : "stamp" : kind == Mosquito ? arm == 1 ? "straw" : "rapier" : kind == Llama ? arm == 1 ? "scarf" : "needle" : arm == 1 ? "crossbow" : "bow");

        static string N(double x) => ((int)Math.Round(x)).ToString();
        static string S(double x) => x.ToString("0.#", CultureInfo.InvariantCulture);

        // --- His skill ---

        /// <summary>What his blocks do with this weapon in his hand, in a word or two.</summary>
        public static string Skill(int kind, int arm)
        {
            bool one = arm == 0;
            switch (kind)
            {
                case Stone: return one ? "Wall" : arm == 3 ? "Slap shot" : arm == 2 ? "Pan toss" : "Thunder wall";
                case Fire: return one ? "Fireball" : "Trail of fire";
                case Ram: return one ? "Charge" : "Chain pull";
                case Frost: return one ? "Freeze" : "Slam";
                case Thorn: return one ? "Heal" : arm == 2 ? "Chilli plants" : "Flowers";
                case Hyena: return one ? "Silly face" : arm == 2 ? "Bullseye" : "Surprise";
                case Hare: return one ? "Big stamp" : "Runaway bell";
                case Mosquito: return one ? "Stings" : "Long drink";
                case Llama: return one ? "Wool thread" : "Team scarf";
                default: return one ? "Arrows" : "Bolt";
            }
        }

        /// <summary>And in a sentence. "This many" is the number under each block. (Ranger's "Rain" is for as many different ones as it has arrows, not for the biggest.)</summary>
        public static string SkillDoes(int kind, int arm, int pick = 0)
        {
            bool one = arm == 0;
            switch (kind)
            {
                case Stone: return one ? "Holds them back, stops a heavy blow" : arm == 3 ? "His wall, and this many frozen ones slide off" : arm == 2 ? "Tosses this many onto the biggest one's head" : "Lightning from his wall strikes this many";
                case Fire: return one ? "Burns everybody where it lands" : "Leaves this many flames on the road";
                case Ram: return one ? "Runs through them, stops a heavy blow" : "Pulls them together, stops a heavy blow";
                case Frost: return one ? "Freezes them, stops a heavy blow" : "Throws one at the others, stops a blow";
                case Thorn: return one ? "Heals all three heroes" : arm == 2 ? "This many plants, and Fire sets them alight" : $"This many flowers shoot for {S(RoadFight.FlowerTime)} seconds";
                case Hyena: return one ? "This many beat up one, stops a blow" : arm == 2 ? "This many beat up one, Ranger aims there" : "Draws and throws this many, stops a blow";
                case Hare: return one ? "Flattens whoever is under it, stops a blow" : "This many carry it off, stops a blow";
                case Mosquito: return one ? "Stings this many, plus all who cannot move" : "This many gulps from the biggest one";
                case Llama: return one ? "Ties this many: the next block hits all" : "Ties the other two: press one, both go";
                default: return one ? pick == 2 ? "Hits this many, stops a heavy blow" : "Hits the biggest one, stops a heavy blow" : "One bolt goes through this many";
            }
        }

        /// <summary>Which way they go, with this weapon and this talent of his third level (RoadFight.AllAround). Where it is said: RoadStrikes.Shown. (The llama strikes nobody: he ties them, and with the
        /// scarf in his hand there is nothing to say, null.)</summary>
        public static string Strikes(int kind, int arm, int pick) => kind == Llama ? arm == 0 ? "Ties all around" : null : RoadFight.AllAround(kind, arm, pick) ? "Strikes all around" : "Strikes forward";

        /// <summary>The sign beside his blocks' numbers.</summary>
        public static string Sign(int kind, int arm)
        {
            bool one = arm == 0;
            switch (kind)
            {
                case Stone: return one ? "shield" : arm >= 2 ? "throw" : "bolt";
                case Fire: return "flame";
                case Frost: return one ? "flake" : "sword";
                case Thorn: return one ? "heal" : "flower";
                case Ram: return "sword";
                case Hyena: return "laugh";
                case Hare: return one ? "stamp" : "bell";
                case Mosquito: return one ? "sting" : "straw";
                case Llama: return one ? "hat" : "scarf";
                default: return "arrow";
            }
        }

        /// <summary>The one number of so many joined (1 to 3), when his blows are this hard and he has this talent (0: none): seconds, how many, or how much.</summary>
        public static string Number(int kind, int arm, int size, double might, int pick = 0)
        {
            int many = RoadFight.Count(kind, size, arm);
            switch (kind)
            {
                case Stone: return arm > 0 ? many.ToString() : S(RoadFight.WallTime[size - 1]) + " s";
                case Fire when arm == 1:
                    // The second time it is as big as with one block less.
                    return (pick == 2 && size > 1 ? many + RoadFight.Count(kind, size - 1, arm) : pick == 1 && size == 1 ? many + RoadFight.Twice : many).ToString();
                case Frost when arm == 0: return S(RoadFight.Ices(size)) + " s";
                case Thorn: return arm > 0 ? many.ToString() : N(RoadFight.Heals(size, might));
                // Two single ones at once with his first talent; with his second one more follows, as big as with one block less.
                case Hyena: return (pick == 1 && size == 1 ? 2 * many : pick == 2 && size > 1 ? many + RoadFight.Count(kind, size - 1, arm) : many).ToString();
                case Bow: return arm == 1 ? size == 3 ? "all" : many.ToString() : (pick == 2 ? RoadFight.Rains(size) : many).ToString();
                case Hare when arm == 1: return many.ToString();
                case Mosquito: return many.ToString();
                // With the scarf it is how big the skill of the other one is who goes along: as if so many more had been joined and pressed.
                case Llama: return arm == 0 ? many.ToString() : RoadFight.Scarfs(size, pick) is int more && more > 1 ? $"+{more} blocks" : "+1 block";
                default: return N(RoadFight.Does(kind, size, might, arm));
            }
        }

        // --- His round block ---

        public static string Special(int kind) => kind == Stone ? "Great wall" : kind == Fire ? "Sun" : kind == Ram ? "Herd" : kind == Thorn ? "Great heal" : kind == Frost ? "Deep freeze" : kind == Hyena ? "Big brawl" : kind == Hare ? "Four stamps" : kind == Mosquito ? "Swarm" : kind == Llama ? "Great thread" : "Great arrow";

        public static string SpecialDoes(int kind, double might)
        {
            const int Size = RoadFight.Round;
            string hits = N(RoadFight.Does(kind, Size, might));
            switch (kind)
            {
                case Stone: return $"A wall for {S(RoadFight.WallTime[Size - 1])} s, holds a giant";
                case Fire: return $"Burns all of them for {hits}";
                case Ram: return $"A herd runs them over for {hits}";
                case Thorn: return $"Heals {N(RoadFight.Heals(Size, might))} or wakes a fallen hero";
                case Frost: return $"Freezes all of them for {S(RoadFight.Ices(Size))} s";
                case Hyena: return $"They all beat each other up for {hits}";
                case Hare: return $"Stamps all of them flat for {hits}";
                case Llama: return $"For {S(RoadFight.GreatTime)} s every block hits every monster";
                case Mosquito: return $"A swarm stings them all for {N(RoadFight.SwarmTurns * RoadFight.Does(kind, Size, might))}";
                default: return $"One huge arrow for {hits}";
            }
        }

        // --- His two talents ---

        /// <summary>The name of a talent: 1 and 2 of his third level (RoadPicks.cs), 3 and 4 of his seventh (RoadForks.cs).</summary>
        public static string Card(int kind, int pick)
        {
            if (pick > 2) return Fork(kind, pick == 3);
            bool one = pick == 1;
            switch (kind)
            {
                case Stone: return one ? "Comes back" : "Rolls on";
                case Ram: return one ? "Fury" : "Throw";
                case Frost: return one ? "Shatter" : "Ice road";
                case Fire: return one ? "Twins" : "Once more";
                case Thorn: return one ? "Brambles" : "Overflow";
                case Hyena: return one ? "Two faces" : "Passed on";
                case Hare: return one ? "Wide awake" : "Paper planes";
                case Mosquito: return one ? "Itch" : "Still thirsty";
                case Llama: return one ? "Tight knot" : "Double thread";
                default: return one ? "Quills" : "Rain";
            }
        }

        public static string CardSign(int kind, int pick)
        {
            if (pick > 2) return ForkSign(kind, pick == 3);
            bool one = pick == 1;
            switch (kind)
            {
                case Stone: return one ? "back" : "rolls";
                case Ram: return one ? "fury" : "throw";
                case Frost: return one ? "shatter" : "iceroad";
                case Fire: return one ? "twins" : "more";
                case Thorn: return one ? "brambles" : "overflow";
                case Hyena: return one ? "twofaces" : "passon";
                case Hare: return one ? "earsup" : "plane";
                case Mosquito: return one ? "itch" : "thirst";
                case Llama: return one ? "knot" : "thread2";
                default: return one ? "quills" : "rain";
            }
        }

        /// <summary>And what it does, on two short lines.</summary>
        public static string CardDoes(int kind, int arm, int pick)
        {
            if (pick > 2) return ForkDoes(kind, arm, pick == 3);
            bool one = pick == 1;
            switch (kind)
            {
                case Stone: return one ? "Stop a blow: the\nblock comes back" : "Three joined:\nthe wall rolls on";
                case Ram: return one ? "Pressed quickly,\nit goes farther" : "Small ones fly\ninto the big one";
                case Frost: return one ? "Whoever falls\nfrozen bursts" : arm == 1 ? "The slam leaves\nslippery ice" : "The ice stays,\nthey slip on it";
                case Fire: return one ? "A single block\ngoes off twice" : "Joined blocks\ngo off again";
                case Thorn: return arm > 0 ? one ? "Roots grow too\nand slow them" : "Dying flowers\nburst into seeds" : one ? "The roots stay\nand slow them" : "Spare healing\nturns to spikes";
                case Hyena: return one ? arm == 1 ? "A single block\nthrows two boxes" : "A single block\npastes two faces" : arm == 1 ? "Joined blocks:\nthe box hops on" : "Joined blocks:\nthe face jumps on";
                case Hare: return one ? "Awake, one block\nlands like three" : "Joined blocks:\nthe fallen fly on";
                case Mosquito: return one ? "A single block:\nothers hit double" : arm == 1 ? "Joined blocks:\n+1 gulp a kill" : "Joined blocks:\n+1 sting a kill";
                case Llama: return one ? arm == 1 ? "A single block\ncounts like two" : "A single block:\nthey all trip" : "Joined blocks: it\nlasts two blocks";
                default: return one ? "Five arrows in\none: it explodes" : arm == 1 ? "Two bolts\ninstead of one" : "Twice the arrows,\nall over them";
            }
        }

        /// <summary>The talents of his seventh level (RoadForks.cs), numbered on: 3 and 4.</summary>
        static string Fork(int kind, bool one)
        {
            switch (kind)
            {
                case Stone: return one ? "Quake" : "Second wall";
                case Ram: return one ? "Hunger" : "Back again";
                case Frost: return one ? "Deep frost" : "Cold skin";
                case Fire: return one ? "Embers" : "Wildfire";
                case Thorn: return one ? "Rescue" : "Fresh sap";
                case Hyena: return one ? "Turncoat" : "Big ones too";
                case Hare: return one ? "Well done" : "Little ones";
                case Mosquito: return one ? "Slap" : "Drinks for all";
                case Llama: return one ? "Tied hands" : "Over the eyes";
                default: return one ? "Topple" : "Nailed";
            }
        }

        static string ForkSign(int kind, bool one)
        {
            switch (kind)
            {
                case Stone: return one ? "quake" : "secondwall";
                case Ram: return one ? "hunger" : "twice";
                case Frost: return one ? "deepfrost" : "coldskin";
                case Fire: return one ? "embers" : "wildfire";
                case Thorn: return one ? "rescue" : "sap";
                case Hyena: return one ? "turncoat" : "bigtoo";
                case Hare: return one ? "onhead" : "little";
                case Mosquito: return one ? "slap" : "drinks";
                case Llama: return one ? "hands" : "blind";
                default: return one ? "topple" : "nailed";
            }
        }

        static string ForkDoes(int kind, int arm, bool one)
        {
            switch (kind)
            {
                case Stone: return one ? "Stop a heavy blow:\nthey all fall over" : "Joined blocks bring\nup a second wall";
                case Ram: return one ? "Whoever he fells\ngives him health" : arm == 1 ? "Joined blocks\npull them twice" : "Joined blocks\nrun twice";
                case Frost: return one ? "Stop a heavy blow:\nit stays frozen long" : "After joined blocks\nwhoever bites freezes";
                case Fire: return one ? "A single block sets\nthe big ones on fire" : "Joined blocks: the\ndead burst far wider";
                case Thorn: return one ? arm > 0 ? "Also heals\none nearly down" : "Triple healing for\none nearly down" : "After joined blocks\nall strike faster";
                case Hyena: return one ? "A stopped one hits\nits own 3 times" : "Joined blocks: big\nones join in too";
                case Hare: return one ? "Stop a blow at gold:\nhe lands on its head" : "Any three joined: two\nlittle ones leap along";
                case Mosquito: return one ? "One block at gold: it\nslaps itself, no giants" : "After joined blocks\nall hits give health";
                case Llama: return one ? "A single block stops\na blow, not giants" : "After joined blocks\nthey bite the air";
                default: return one ? "A stopped one falls on\nothers, not giants" : "Joined blocks nail\nthem, not giants";
            }
        }

        // --- What he is worth ---

        /// <summary>His health, and his attack: what one blow of his own takes, the number over whoever he strikes by himself. What a block of his does stands under the
        /// block: as "attack" Stone's answer to a heavy blow (260) made the one in front look eight times as strong as Fire (32). (The hare has no blow of his own: his
        /// is what his leap takes after somebody else's two joined, with the stamp or with the bell.)</summary>
        public static int Health(int kind, int steps) => (int)Math.Round(RoadKits.Of(kind).Hp * RoadGains.Power(steps));
        public static int Attack(int kind, int steps, int arm = 0) =>
            (int)Math.Round((kind != Hare ? 1 : arm == 1 ? RoadFight.Does(Hare, 1, 1, 1) : RoadFight.Chases(2, 1)) * RoadKits.Of(kind).Might * RoadGains.Power(steps));
    }
}
