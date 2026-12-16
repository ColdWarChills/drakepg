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

    /// <summary>
    /// The mage's books in a block fight's line, each by its own level (SpellTraining): Wind carries a fresh Burn or Chill
    /// on the front to Spread more foes (the "fan" path: Burn to all); Fire makes a burning foe that dies explode on the
    /// pack ("burstFire" at its place, "burst" ticks), from Ignite setting Burn on every foe it hits that has none
    /// (status events with MoveId "ignite"); Frost from Frostbite passes a dying Chilled foe's Chill to the next living foe behind it
    /// ("frostbite" at the dead one's place, Left the place it went to; status events with MoveId "frostbite").
    /// </summary>
    public sealed partial class BlockFight
    {
        void WindEffects(BlockMove move, int first)
        {
            var spells = Battle.Spells;
            if (spells == null || !spells.Equipped("wind")) return;
            var t = Rules.Training;
            if (move.Id == "wind" && spells.Bonus("resist:chill") > 0 && Enemy.Hp > 0)
            {
                var cold = Battle.Statuses("enemy").FirstOrDefault(s => s.Def.Id == "chill");
                if (cold != null && Unshaken(move.Name, move.Id))
                {
                    Battle.BlockExpire("enemy", cold);
                    clocks.RemoveAll(c => c.Owner == Battle && c.Status == cold);
                    double delay = t.GaleDelay;
                    Cast -= delay * CastSpeed;
                    Events.Add(new BattleEvent { Kind = "delay", Move = move.Name, MoveId = move.Id, Bonus = delay });
                }
            }

            // Only a fresh application to the front can spread. Never feed an echo back into itself.
            int reach = t.Spread[Math.Max(1, spells.LevelOf("wind")) - 1];
            int end = Events.Count;
            for (int i = first; i < end; i++)
            {
                var e = Events[i];
                if (e.Kind != "status" || e.Target != "enemy" || e.Place != 0 ||
                    (e.Status != "burn" && e.Status != "chill")) continue;
                bool all = e.Status == "burn" && spells.Bonus("fan") > 0;
                if (!all && reach <= 0) continue;
                int carried = 0;
                for (int place = 1; place < line.Count; place++)
                {
                    var other = line[place];
                    if (other.Enemy.Hp <= 0 || Carries(other, e.Status)) continue;
                    Put(other, place, e.Status, "spread");
                    if (!all && ++carried >= reach) break;
                }
            }
        }

        static bool Carries(Battle b, string status) => b.Statuses("enemy").Any(s => s.Def.Id == status);

        // A one-turn status from a book's behaviour on the monster at this place; its events say which (MoveId).
        void Put(Battle b, int place, string status, string why)
        {
            int from = Events.Count;
            string element = status == "burn" ? "fire" : status == "chill" ? "ice" : null;
            b.BlockApply(Events, new Apply { Status = status, Turns = Rules.Training.SpreadTurns }, element);
            for (int j = from; j < Events.Count; j++)
            {
                Events[j].Place = place;
                Events[j].MoveId = why;
            }
        }

        // Resolve before any place changes (Fell closes the line after). Each dead body explodes (burning, Fire carried) and
        // passes its Chill on (Chilled, Frost at Frostbite) once; a body the chain kills or marks joins the next pass, and
        // the chain ends when a pass finds no new body (each one counts once, the line is finite).
        void Deaths()
        {
            var spells = Battle.Spells;
            if (spells == null || line.Count < 2 || !line.Exists(b => b.Enemy.Hp <= 0)) return;
            var t = Rules.Training;
            int fire = spells.LevelOf("fire");
            bool frostbite = spells.LevelOf("frost") >= t.Frostbite;
            bool poison = spells.Learned("poison");
            if (fire == 0 && !frostbite && !poison) return;
            var exploded = new HashSet<Battle>();
            var bitten = new HashSet<Battle>();
            int first = Events.Count;
            // Each pass can only add newly fallen bodies to the chain.
            for (int pass = 0; pass < line.Count; pass++)
            {
                bool more = false;
                for (int i = 0; i < line.Count; i++)
                {
                    var fallen = line[i];
                    if (fallen.Enemy.Hp > 0) continue;
                    if (fire > 0 && Carries(fallen, "burn") && exploded.Add(fallen))
                    {
                        Explode(i, fire);
                        more = true;
                    }
                    if (frostbite && Carries(fallen, "chill") && bitten.Add(fallen))
                    {
                        Frostbite(i);
                        more = true;
                    }
                }
                if (!more) break;
            }
            if (poison)
                for (int i = 0; i < line.Count; i++)
                    if (line[i].Enemy.Hp <= 0 && Carries(line[i], "poison") &&
                        SpreadFrom(i, "poison", "poison", spells.Mastered("poison")))
                        Trigger("poison", "Poison spread", i);
            // New statuses get their clocks while the places still match the line.
            Track(first);
        }

        void Explode(int at, int level)
        {
            var spells = Battle.Spells;
            var t = Rules.Training;
            Events.Add(new BattleEvent { Kind = "burstFire", Place = at });
            double power = t.Burst[level - 1] * (1 + spells.Bonus("blast"));
            bool ignite = level >= t.Ignite;
            for (int j = 0; j < line.Count; j++)
            {
                var other = line[j];
                double before = other.Enemy.Hp;
                if (before <= 0) continue;
                bool burning = Carries(other, "burn");
                var e = other.EmberHit(power);
                e.Place = j;
                Spared(other, e, before);
                Events.Add(e);
                // Every foe the blast hits catches fire, the one it kills too: its own explosion is the chain.
                if (ignite && !burning) Put(other, j, "burn", "ignite");
            }
        }

        void Frostbite(int at)
        {
            int to = -1;
            // The next living foe behind it in the line (none behind: the Chill goes nowhere).
            for (int j = at + 1; j < line.Count && to < 0; j++) if (line[j].Enemy.Hp > 0) to = j;
            if (to < 0) return;
            Events.Add(new BattleEvent { Kind = "frostbite", Place = at, Left = to });
            Put(line[to], to, "chill", "frostbite");
        }
    }
}
