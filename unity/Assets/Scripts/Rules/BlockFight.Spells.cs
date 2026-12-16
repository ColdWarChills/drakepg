using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    public partial class Battle
    {
        internal BattleEvent EmberHit(double power)
        {
            // Use the ordinary elemental tick for immunity, absorption and the off-screen health floor.
            var flame = new ActiveStatus { Def = Db.Status("burn"), Element = "fire",
                Tick = BaseHit("player", Player.WeaponDamageType) * power };
            var hit = BlockTick("enemy", flame);
            hit.MoveId = "burst";
            return hit;
        }
    }

    public sealed partial class BlockFight
    {
        void WindEffects(BlockMove move, int first)
        {
            var spells = Battle.Spells;
            if (spells == null || !spells.Equipped("wind")) return;
            if (move.Id == "wind" && spells.Bonus("resist:chill") > 0 && Enemy.Hp > 0)
            {
                var cold = Battle.Statuses("enemy").FirstOrDefault(s => s.Def.Id == "chill");
                if (cold != null && Unshaken(move.Name, move.Id))
                {
                    Battle.BlockExpire("enemy", cold);
                    clocks.RemoveAll(c => c.Owner == Battle && c.Status == cold);
                    double delay = Rules.Training.GaleDelay;
                    Cast -= delay * CastSpeed;
                    Events.Add(new BattleEvent { Kind = "delay", Move = move.Name, MoveId = move.Id, Bonus = delay });
                }
            }

            // Only a fresh application to the front can spread. Never feed an echo back into itself.
            int end = Events.Count;
            for (int i = first; i < end; i++)
            {
                var e = Events[i];
                if (e.Kind != "status" || e.Target != "enemy" || e.Place != 0 ||
                    (e.Status != "burn" && e.Status != "chill")) continue;
                bool all = e.Status == "burn" && spells.Bonus("fan") > 0;
                for (int place = 1; place < line.Count; place++)
                {
                    var other = line[place];
                    if (other.Enemy.Hp <= 0 || other.Statuses("enemy").Any(s => s.Def.Id == e.Status)) continue;
                    int from = Events.Count;
                    other.BlockApply(Events, new Apply { Status = e.Status, Turns = Rules.Training.SpreadTurns },
                        e.Status == "burn" ? "fire" : "ice");
                    for (int j = from; j < Events.Count; j++)
                    {
                        Events[j].Place = place;
                        Events[j].MoveId = "spread";
                    }
                    if (!all) break;
                }
            }
        }

        // Resolve before any place changes. Each dead body can light its neighbours only once.
        void BurningDeaths()
        {
            var spells = Battle.Spells;
            if (spells == null || !spells.Equipped("fire") || line.Count < 2) return;
            HashSet<Battle> spent = null;
            for (int pass = 0; pass < line.Count; pass++)
            {
                int count = spent?.Count ?? 0;
                for (int i = 0; i < line.Count; i++)
                {
                    var fallen = line[i];
                    if (fallen.Enemy.Hp > 0 || !fallen.Statuses("enemy").Any(s => s.Def.Id == "burn")) continue;
                    spent ??= new HashSet<Battle>();
                    if (!spent.Add(fallen)) continue;
                    Events.Add(new BattleEvent { Kind = "burstFire", Place = i });
                    for (int j = 0; j < line.Count; j++)
                    {
                        var other = line[j];
                        double before = other.Enemy.Hp;
                        if (before <= 0) continue;
                        var e = other.EmberHit(Rules.Training.Burst * (1 + spells.Bonus("blast")));
                        e.Place = j;
                        Spared(other, e, before);
                        Events.Add(e);
                    }
                }
                if ((spent?.Count ?? 0) == count) break;
            }
        }
    }
}
