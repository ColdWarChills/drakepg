using System;
using System.Collections.Generic;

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
        internal BattleEvent BlockStrike(string name, string element, double power, Payoff payoff, bool swing)
        {
            ((BlockDice)rng).Sure = !swing;
            return Strike("player", name, swing ? "swing" : "block", Player.WeaponDamageType,
                element ?? Player.WeaponElement, power, payoff: payoff);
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
            if (result.Kind != "miss" && a.Applies != null)
                foreach (var status in a.Applies) PushApply(log, "enemy", status, element, a.DamageType);
            return result;
        }

        internal void BlockExpire(string side, ActiveStatus status) => effects[side].Remove(status);

        // The next monster of a chain: the hero keeps his own statuses (the same objects, so their clocks still hold).
        internal void BlockCarry(Battle from) => effects["player"].AddRange(from.effects["player"]);

        internal BattleEvent BlockTick(string side, ActiveStatus status)
        {
            var (mult, effect) = ElementMultiplier(side, status.Element);
            var amount = Math.Max(1, JsMath.Round(status.Tick * Math.Abs(mult)));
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
