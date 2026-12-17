using System;
using System.Linq;

namespace Drakepg.Rules
{
    // The base class and learned spell ids never change. The two town gifts have
    // individual receipts. Each remembers the same original weapon across a round trip.
    public enum WeaponRole { Original, Necromancer, Ranger }

    public static class WeaponRoles
    {
        public static string Item(WeaponRole role) => role == WeaponRole.Necromancer ? Db.Data.Blocks.Necromancy.Item :
            role == WeaponRole.Ranger ? Db.Data.Blocks.Ranger.Weapon.Item : null;

        public static WeaponRole Current(Player p)
        {
            var id = p.Weapon?.Id;
            return id == Item(WeaponRole.Necromancer) ? WeaponRole.Necromancer :
                id == Item(WeaponRole.Ranger) ? WeaponRole.Ranger : WeaponRole.Original;
        }

        static string Key(WeaponRole role) => role == WeaponRole.Necromancer ? "necromancer:" : "ranger:";
        static string Receipt(Player p, WeaponRole role) =>
            p.Data.Prizes.FirstOrDefault(x => x.StartsWith(Key(role), StringComparison.Ordinal));

        static string OriginalId(Player p)
        {
            var role = Current(p);
            return role == WeaponRole.Original ? p.Data.Equipment["weapon"]?.Uid :
                Receipt(p, role)?.Substring(Key(role).Length);
        }

        static Gear OtherWeapon(Player p, WeaponRole role)
        {
            string uid = OriginalId(p);
            string item = Item(role);
            bool Match(Gear g) => g != null && (item == null ? g.Uid == uid && Db.Item(g.ItemId).IsWeapon : g.ItemId == item);
            var spare = p.Data.Equipment["spare"];
            return Match(spare) ? spare : p.Data.Gear.FirstOrDefault(Match);
        }

        public static ItemDef Preview(Player p, WeaponRole role)
        {
            if (Current(p) == role) return p.Weapon;
            var gear = OtherWeapon(p, role);
            return gear != null ? Items.GearDef(gear) : role == WeaponRole.Original ? null : Db.Item(Item(role));
        }

        public static bool Available(Player p, WeaponRole role) => SpellProgress.InTown(p) && Current(p) != role &&
            (OtherWeapon(p, role) != null || (role != WeaponRole.Original && Receipt(p,role) == null));

        public static string Equip(Player p, WeaponRole role, Func<Player,bool> save)
        {
            if (!Available(p,role)) return "This weapon is unavailable.";
            var data = p.Data;
            var old = data.Equipment["weapon"];
            var spare = data.Equipment["spare"];
            var next = OtherWeapon(p,role);
            bool swap = next != null && next == spare;
            if (next == null && old != null && p.FreeSlots == 0) return "Make a bag slot for your weapon first.";

            var bag = data.Gear.ToList();
            var prizes = data.Prizes.ToList();
            var fresh = next?.IsNew;
            var uid = data.NextUid;
            double hp = data.Hp, mp = data.Mp;
            if (role != WeaponRole.Original)
            {
                var original = OriginalId(p);
                data.Prizes.Remove(Receipt(p,role));
                data.Prizes.Add(Key(role) + original);
                if (next == null)
                {
                    next = p.MakeGear(Item(role));
                    next.Locked = true;
                    data.Gear.Add(next);
                }
            }
            if ((swap ? p.SwapWeapons() : p.Equip(next.Uid, "weapon")) && save(p)) return null;
            data.Equipment["weapon"] = old;
            data.Equipment["spare"] = spare;
            if (next != null) next.IsNew = fresh;
            data.Gear = bag;
            data.Prizes = prizes;
            data.NextUid = uid;
            data.Hp = hp;
            data.Mp = mp;
            return "Could not save your weapon. Try again.";
        }
    }
}
