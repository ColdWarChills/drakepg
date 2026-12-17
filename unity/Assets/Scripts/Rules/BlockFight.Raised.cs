using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    public sealed partial class BlockFight
    {
        public sealed class Raised
        {
            public MonsterDef Def;
            public MonsterAttack Move;
            public int Slot, Remaining;
            public double Born, NextHit;
            public bool Sweep;
        }

        readonly Necromancy staff;
        readonly List<Raised> raised = new List<Raised>();
        public IReadOnlyList<Raised> Allies => raised;
        public bool Necromancer => staff != null;

        // Resolve the spell first. Its own victims get this order, with time to rise.
        // One hurries the slowest ally. Two sustain the party. Three change the next
        // attack of each ally into a sweep. A repeated order never postpones a blow.
        void Command(int size)
        {
            if (raised.Count == 0) return;
            var lead = raised[0];
            foreach (var a in raised) if (a.NextHit > lead.NextHit) lead = a;
            int order = 0;
            foreach (var a in raised)
            {
                if (size == 1 && a != lead) continue;
                if (size == 2) a.Remaining = Math.Min(staff.MaxStrikes, a.Remaining + 1);
                else
                {
                    if (size == 3) a.Sweep = true;
                    double due = Math.Max(Time + staff.Call, a.Born + staff.Ready) + order++ * staff.Stagger;
                    a.NextHit = Math.Min(a.NextHit, due);
                }
                Events.Add(new BattleEvent { Kind = "command", Ally = a, Left = size });
            }
        }

        // Killed runs while the victim still occupies its place in the line. Never raise
        // a pack wiped out by the final play. A full party finishes its attacks undisturbed.
        void Raise(Battle b)
        {
            if (raised.Count >= staff.Limit || Won || (Waiting == 0 && !line.Any(t => t.Enemy.Hp > 0))) return;
            var def = b.Enemy.Def;
            int slot = 0;
            while (raised.Any(a => a.Slot == slot)) slot++;
            var ally = new Raised
            {
                Def = def, Slot = slot, Born = Time, Remaining = staff.Strikes,
                Move = def.Attacks.FirstOrDefault(m => m.Power > 0),
                NextHit = Time + staff.First + slot * staff.Stagger
            };
            raised.Add(ally);
            Events.Add(new BattleEvent { Kind = "raise", Ally = ally, Place = line.IndexOf(b), Move = def.Name, MoveId = def.Id });
        }

        void AdvanceRaised()
        {
            if (Walking || !OnScreen(Battle))
            {
                foreach (var other in raised)
                    other.NextHit = Math.Max(other.NextHit, Time + staff.Stagger);
                return;
            }
            for (int i = 0; i < raised.Count; i++)
            {
                var a = raised[i];
                if (Time + Epsilon < a.NextHit) continue;
                cause = "raised";
                for (int j = 0; j < (a.Sweep ? line.Count : 1); j++)
                {
                    var b = line[j];
                    if (b.Enemy.Hp <= 0 || !OnScreen(b)) continue;
                    var hit = b.RaisedHit(a, staff.Power * Plain(b, null) * (a.Sweep ? staff.Sweep : 1));
                    hit.Place = j;
                    hit.Success = a.Sweep;
                    Events.Add(hit);
                    if (hit.Damage > 0) touches[b] = (touches.TryGetValue(b, out int n) ? n : 0) + 1;
                }
                a.Sweep = false;
                a.NextHit = Time + staff.Interval;
                if (--a.Remaining == 0) raised.RemoveAt(i);
                Fell();
                // A second attacker must see the result and wind up on the new front.
                foreach (var other in raised)
                    other.NextHit = Math.Max(other.NextHit, Time + staff.Stagger);
                break;
            }
        }
    }

    public partial class Battle
    {
        // The monster supplies the motion and attack. The staff supplies neutral magic.
        // Keep armor, shell, vulnerability and the damage floor without consuming the
        // hero's opener, rolling a spell proc, or counting the attack as a block play.
        internal BattleEvent RaisedHit(BlockFight.Raised a, double power)
        {
            return new BattleEvent
            {
                Kind = "raisedHit", Ally = a, Source = "ally", MoveId = a.Def.Id, Move = a.Move?.Name ?? a.Def.Name,
                Damage = WeaponHit("magic", power * (a.Move?.Power ?? 1)), DamageType = "magic", Left = a.Remaining - 1
            };
        }

        internal double WeaponHit(string type, double power)
        {
            var range = RollOf("player");
            double raw = RawHit("player", type, (range[0] + range[1]) / 2, power);
            var hit = Land("player", "enemy", type, null, raw, false);
            double before = Enemy.Hp;
            DamageSide("enemy", hit.Final);
            Recap.Dealt(null, hit.Effect);
            return before - Enemy.Hp;
        }
    }
}
