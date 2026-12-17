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
        }

        readonly Necromancy staff;
        readonly List<Raised> raised = new List<Raised>();
        public IReadOnlyList<Raised> Allies => raised;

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
                var hit = Battle.RaisedHit(a, staff.Power * Plain(Battle, null));
                Events.Add(hit);
                if (hit.Damage > 0) touches[Battle] = (touches.TryGetValue(Battle, out int n) ? n : 0) + 1;
                a.NextHit = Time + staff.Interval;
                if (--a.Remaining == 0) raised.RemoveAt(i);
                if (Enemy.Hp <= 0) Fell();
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
            var range = RollOf("player");
            double raw = RawHit("player", "magic", (range[0] + range[1]) / 2, power * (a.Move?.Power ?? 1));
            var hit = Land("player", "enemy", "magic", null, raw, false);
            double before = Enemy.Hp;
            DamageSide("enemy", hit.Final);
            Recap.Dealt(null, hit.Effect);
            return new BattleEvent
            {
                Kind = "raisedHit", Ally = a, Source = "ally", MoveId = a.Def.Id, Move = a.Move?.Name ?? a.Def.Name,
                Damage = before - Enemy.Hp, DamageType = "magic", Left = a.Remaining - 1
            };
        }
    }
}
