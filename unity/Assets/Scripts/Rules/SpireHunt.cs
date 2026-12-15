using System;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>A floor's public drop preview. No rolls or changes to the hero.</summary>
    public sealed class SpireHunt
    {
        static HuntTuning Tune => Db.B.Tower.Hunt;
        public readonly int Floor, Xp, Gold, Marks, StudyMarks, StudyXp;
        public readonly string Featured;
        public readonly double Chance;
        public readonly bool First;
        readonly FlightDef flight;

        public SpireHunt(Player hero, int floor)
        {
            Floor = floor;
            First = floor > hero.Data.Tower.Best;
            flight = Tower.FlightOf(floor);
            int level = Tower.FloorDef(floor).Level;
            bool milestone = floor % 5 == 0;
            double boost = milestone ? Tune.MilestoneBoost : 1;
            var rare = Db.LootTable(flight.LootTable).Tiers["rare"].Where(e => Db.Item(e.ItemId).IsWeapon).ToArray();
            Featured = rare[(floor - flight.First) % rare.Length].ItemId;
            Chance = milestone ? (First ? 1 : Tune.FeaturedMilestone) : Tune.Featured;
            int repeat = Math.Max(1, (int)JsMath.Round(flight.Marks * Tune.RepeatShare * boost));
            Marks = First ? Tower.MarksFor(floor) : repeat;
            Gold = (int)JsMath.Round(level * Tune.GoldPerLevel * boost);
            Xp = (int)JsMath.Round(Player.XpToNext(level) * Tune.XpShare * boost);
            if (hero.Level >= Db.B.MaxLevel) { Gold *= 2; Xp = 0; }
            StudyXp = (int)JsMath.Round(Xp * Tune.StudyShare);
            StudyMarks = repeat;
        }

        ItemGrant Roll(IRng rng, bool weapon)
        {
            string id;
            if (weapon && rng.Next() < Chance) id = Featured;
            else
            {
                var tiers = Db.LootTable(flight.LootTable).Tiers;
                var pool = tiers[rng.Next() < Tune.Uncommon ? "uncommon" : "common"]
                    .Where(e => weapon ? Db.Item(e.ItemId).IsWeapon : Db.Item(e.ItemId).IsArmor || Db.Item(e.ItemId).IsAccessory).ToList();
                id = rng.WeightedPick(pool, e => e.Weight ?? 1).ItemId;
            }
            return Items.GrantFor(id, rng, Floor % 5 == 0 ? "boss" : "elite", true, flight.Sigil);
        }

        /// <summary>Only FightEnd pays a win. Base pay is saved before the player sees their optional pick.</summary>
        public static SpireHunt Win(Player hero, int floor, IRng rng)
        {
            if (!Tower.FloorOpen(hero, floor)) return null;
            var hunt = new SpireHunt(hero, floor);
            hunt.StartLevel = hero.Level;
            hunt.Clear = Tower.ClearFloor(hero, floor, rng);
            if (!hunt.First) hero.Data.Tower.Marks += hunt.Marks;
            hero.Data.Gold += hunt.Gold;
            hero.AddXp(hunt.Xp);
            hunt.Weapon = hunt.Roll(rng, true);
            hunt.Gear = hunt.Roll(rng, false);
            return hunt;
        }

        public FloorClear Clear { get; private set; }
        public ItemGrant Weapon { get; private set; }
        public ItemGrant Gear { get; private set; }
        public int StartLevel { get; private set; }
        public int Taken { get; private set; } = -1;
        public ItemGrant Offer(int slot) => slot == 0 ? Weapon : slot == 1 ? Gear : null;

        public bool Take(Player hero, int slot)
        {
            if (Weapon == null || Taken >= 0 || slot < 0 || slot > 2) return false;
            if (slot == 2)
            {
                hero.Data.Tower.Marks += StudyMarks;
                hero.AddXp(StudyXp);
            }
            else if (!hero.Receive(Offer(slot))) return false;
            Taken = slot;
            return true;
        }
    }
}
