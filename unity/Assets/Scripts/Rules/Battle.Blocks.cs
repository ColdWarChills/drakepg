using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    // Only the first draw in Strike is a hit check. Range and crit still use the real dice.
    internal sealed class BlockDice : IRng
    {
        readonly IRng rolls;
        public BlockDice(IRng rolls) => this.rolls = rolls;
        public bool Sure;
        public double Next()
        {
            if (!Sure) return rolls.Next();
            Sure = false;
            return 0;
        }
    }

    public partial class Battle
    {
        /// <param name="paid">The payoff is already decided (by the monster in front, for a hit on one behind it): it applies
        /// whatever this monster carries.</param>
        internal BattleEvent BlockStrike(string name, string element, double power, Payoff payoff, bool swing, bool blunt = false,
            bool paid = false)
        {
            ((BlockDice)rng).Sure = !swing;
            return Strike("player", name, swing ? "swing" : "block", Player.WeaponDamageType,
                element ?? Player.WeaponElement, power, blunt: blunt, payoff: payoff, paid: paid);
        }

        internal void BlockApply(List<BattleEvent> log, Apply status, string element) =>
            PushApply(log, "player", status, element ?? Player.WeaponElement, Player.WeaponDamageType);

        // A wind-up has already taken its time on the bar. Resolve its payload once, with no turn or MP work.
        internal BattleEvent BlockCast(List<BattleEvent> log, bool covered, double guard)
        {
            var a = Intent;
            Intent = PickIntent();
            var element = a.Element ?? Enemy.Def.Element;
            BattleEvent result;
            if (a.Power > 0)
            {
                defending = covered;
                var list = effects["player"];
                if (guard < 1) list.Add(new ActiveStatus { Def = new StatusDef { Id = "guard", DamageTaken = guard - 1 } });
                try { result = Strike("enemy", a.Name, "enemy", a.DamageType, element, a.Power); }
                finally
                {
                    if (guard < 1) list.RemoveAt(list.Count - 1);
                    defending = false;
                }
            }
            else result = new BattleEvent { Kind = "buff", Move = a.Name, Source = "enemy" };
            log.Add(result);
            if (a.Heal > 0)
                log.Add(new BattleEvent { Kind = "heal", Source = "enemy", MoveId = "enemy", Move = a.Name,
                    Hp = HealSide("enemy", JsMath.Round(Enemy.MaxHp * a.Heal.Value)) });
            if (result.Kind != "miss" && a.Applies != null)
                foreach (var status in a.Applies) PushApply(log, "enemy", status, element, a.DamageType);
            return result;
        }

        internal void BreakHeal() => Intent = PickIntent();

        internal void BlockExpire(string side, ActiveStatus status) => effects[side].Remove(status);

        // A monster of the line: the hero's statuses are one list for every monster's fight (the same objects, so their
        // clocks hold, and a War Cry counts on every monster a hit reaches).
        internal void BlockShare(Battle from) => effects["player"] = from.effects["player"];

        // A new monster's starting statuses (a twist's, on either side) wait until it arrives: taken off here, unrolled.
        internal List<(string side, ActiveStatus status)> BlockHold()
        {
            var held = new List<(string, ActiveStatus)>();
            foreach (var side in new[] { "player", "enemy" })
            {
                foreach (var s in effects[side]) held.Add((side, s));
                effects[side].Clear();
            }
            return held;
        }

        // ...and put back on arrival. A status that side already carries keeps its own object (its clock holds it).
        internal void BlockRestore(List<(string side, ActiveStatus status)> held)
        {
            foreach (var (side, s) in held)
            {
                var existing = effects[side].FirstOrDefault(x => x.Def.Id == s.Def.Id);
                if (existing == null) effects[side].Add(s);
                else existing.Tick = Math.Max(existing.Tick, s.Tick);
            }
        }

        // A Regen's heal at its clock's tick (the story's StartTurn rule: a share of max HP, the hero's heal bonus on his own).
        internal BattleEvent BlockRegen(string side, ActiveStatus status)
        {
            var heal = HealSide(side, JsMath.Round(MaxHpOf(side) * status.Def.Regen.Value * (side == "player" ? 1 + Player.HealBonus : 1)));
            return new BattleEvent { Kind = "tick", Target = side, Status = status.Def.Id, Damage = 0, Heal = heal };
        }

        internal BattleEvent BlockTick(string side, ActiveStatus status, double scale = 1)
        {
            var (mult, effect) = ElementMultiplier(side, status.Element);
            var amount = Math.Max(1, JsMath.Round(status.Tick * Math.Abs(mult) * scale));
            var hit = new BattleEvent { Kind = "tick", Target = side, Element = status.Element,
                Status = status.Def.Id, Effect = status.Weak ? "weak" : effect };
            if (mult < 0) hit.Heal = HealSide(side, amount);
            else if (mult > 0 && !(Cheats.God && side == "player"))
            {
                DamageSide(side, amount);
                hit.Damage = amount;
            }
            return hit;
        }
    }
}
