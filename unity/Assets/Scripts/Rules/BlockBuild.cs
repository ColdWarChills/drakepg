using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// A build made real for a fight: the three kinds in slots 1 to 3, the Special, the weapon's rule, the charms, the bag
    /// and the extra opening blocks. Made from a loadout (ids) with Of, or the class's starting build with Start.
    /// </summary>
    public sealed class BlockBuild
    {
        public string ClassId;
        /// <summary>Kinds[slot - 1].</summary>
        public BlockMove[] Kinds;
        public BlockMove Special;
        public BlockWeapon Weapon;
        public bool Ranger => Weapon?.Id == "bow";
        public BowShot Shot(int slot) => Ranger ? Db.Data.Blocks.Ranger.Shots[slot-1] : null;
        public string BlockName(int slot) => Shot(slot)?.Name ?? Kinds[slot-1].Name;
        public BlockCharm[] Charms = new BlockCharm[0];
        /// <summary>Blocks of slot 1, 2 and 3 in the bag.</summary>
        public int[] Bag;
        /// <summary>Blocks of slot 1 a fight opens with, in place of that many of BlockData.Opening's drawn ones.</summary>
        public int Extra;

        public double Swing => Weapon.Swing;
        public double Power => Weapon.Power;
        public int Strikes => Weapon.Strikes;
        /// <summary>The class's number on its own hits (BlockClass.Hits).</summary>
        public double Hits = 1;
        /// <summary>A charm's rule switch is on.</summary>
        public bool Has(string rule) => Charms.Any(c => c.Rule == rule);

        public static BlockBuild Start(string classId) => Of(classId, Db.Data.Blocks.Classes[classId].Start);

        public static BlockBuild Of(string classId, BlockLoadout ids)
        {
            var data = Db.Data.Blocks;
            var cls = data.Classes[classId];
            var b = new BlockBuild
            {
                ClassId = classId,
                Kinds = ids.Kinds.Select(cls.Kind).ToArray(),
                Special = cls.Special(ids.Special),
                Weapon = cls.Weapon(ids.Weapon),
                Charms = (ids.Charms ?? Enumerable.Empty<string>()).Select(data.Charm).ToArray(),
                Bag = (int[])data.Bag.Clone(),
                Hits = cls.Hits,
            };
            if (b.Kinds.Length != 3) throw new Exception("A block build needs three kinds");
            foreach (var c in b.Charms)
            {
                if (c.Bag != null) b.Bag = (int[])c.Bag.Clone();
                b.Extra += c.Extra;
            }
            return b;
        }
    }
}
