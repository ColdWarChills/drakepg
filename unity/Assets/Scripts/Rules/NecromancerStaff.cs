using System;
using System.Linq;

namespace Drakepg.Rules
{
    // One gift per save, locked against accidental sale. Keep only the previous weapon's
    // uid with the prize so changing back after a reload never replaces its rolls or sigil.
    public static class NecromancerStaff
    {
        const string Prize = "necromancer:";
        public static string Item => Db.Data.Blocks.Necromancy.Item;
        public static bool Wielded(Player p) => p.Weapon?.Id == Item;
        static string Receipt(Player p) => p.Data.Prizes.FirstOrDefault(x => x.StartsWith(Prize, StringComparison.Ordinal));
        static Gear OtherWeapon(Player p)
        {
            bool back = Wielded(p);
            string uid = back ? Receipt(p)?.Substring(Prize.Length) : null;
            bool Match(Gear g) => g != null && (back ? g.Uid == uid && Db.Item(g.ItemId).IsWeapon : g.ItemId == Item);
            var spare = p.Data.Equipment["spare"];
            return Match(spare) ? spare : p.Data.Gear.FirstOrDefault(Match);
        }

        public static string Choice(Player p)
        {
            if (!SpellProgress.InTown(p)) return null;
            if (Wielded(p)) return OtherWeapon(p) != null ? "Switch back" : null;
            if (Receipt(p) != null && OtherWeapon(p) == null) return null;
            return "Equip " + Db.Item(Item).Name;
        }

        public static string Switch(Player p, Func<Player,bool> save)
        {
            if (Choice(p) == null) return "No weapon to swap here.";
            var data = p.Data;
            var old = data.Equipment["weapon"];
            var spare = data.Equipment["spare"];
            var next = OtherWeapon(p);
            bool swap = next != null && next == spare;
            if (next == null && old != null && p.FreeSlots == 0) return "Make a bag slot for your weapon first.";

            var bag = data.Gear.ToList();
            var prizes = data.Prizes.ToList();
            var fresh = next?.IsNew;
            var uid = data.NextUid;
            double hp = data.Hp, mp = data.Mp;
            if (!Wielded(p))
            {
                data.Prizes.Remove(Receipt(p));
                data.Prizes.Add(Prize + old?.Uid);
                if (next == null)
                {
                    next = p.MakeGear(Item);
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
