using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    // One resolution per play, after its normal hits and statuses, before Track and Fell.
    // The effects never replay a block, roll another link or give extra training.
    public sealed partial class BlockFight
    {
        bool HeroHas(string id) => Battle.Statuses("player").Any(s => s.Def.Id == id);

        // Respect immunity and use the owning monster's weapon affinity, HP floor and clock.
        bool Inflict(int place, string status, string book)
        {
            var b = line[place];
            if (b.Enemy.Hp <= 0 || Carries(b, status)) return false;
            Put(b, place, status, book);
            return Carries(b, status);
        }

        bool SpreadFrom(int from, string status, string book, bool all)
        {
            bool spread = false;
            for (int i = 0; i < line.Count; i++)
            {
                if (i == from || !Inflict(i, status, book)) continue;
                spread = true;
                if (!all) break;
            }
            return spread;
        }

        void Benefit(string id)
        {
            Battle.BlockApply(Events, new Apply { Status = id, Self = true, Turns = Rules.Training.SpreadTurns }, null);
        }

        bool Cure(string id = null)
        {
            var wound = Battle.Statuses("player").FirstOrDefault(s => s.Def.Harmful && (id == null || s.Def.Id == id));
            if (wound == null) return false;
            Battle.BlockExpire("player", wound);
            clocks.RemoveAll(c => c.Owner == null && c.Status == wound);
            return true;
        }

        void Protect(double factor)
        {
            GuardFactor = Guard > 0 ? Math.Min(factor, GuardFactor) : factor;
            Guard = Rules.GuardTime;
        }

        bool TickNow(string id, string book)
        {
            var effect = Battle.Statuses("enemy").FirstOrDefault(s => s.Def.Id == id);
            if (effect == null || Enemy.Hp <= 0) return false;
            double hp = Enemy.Hp;
            var tick = Battle.BlockTick("enemy", effect, effect.Element == null ? Plain(Battle, null) : 1);
            tick.MoveId = book;
            Spared(Battle, tick, hp);
            Events.Add(tick);
            return true;
        }

        // Bring matching blocks forward without creating a block or changing any other relative order.
        bool GatherLeft(bool master)
        {
            if (row.Count < 2) return false;
            int k = row[0], before = Run(0);
            for (int i = before; i < (master ? 3 : 2) && i < row.Count; i++)
            {
                int match = row.IndexOf(k, i);
                if (match < 0) break;
                row.RemoveAt(match);
                row.Insert(i, k);
            }
            return Run(0) > before;
        }

        void Trigger(string book, string cue, int place = 0)
        {
            Events.Add(new BattleEvent { Kind = "technique", MoveId = book, Move = cue, Place = place });
        }

        void Drain(BlockMove move, double value, string other)
        {
            if (Hero.Hp < Hero.MaxHp)
            {
                Heal(JsMath.Round(Hero.MaxHp * value), move.Name);
                Trigger(move.Id, "Drain");
            }
            else if (other != null) Trigger(move.Id, other);
        }

        void Techniques(BlockMove move, int start, int first, bool overflow)
        {
            string id = move.Id;
            var spells = Battle.Spells;
            if (spells == null || !spells.Learned(id)) return;
            bool master = spells.Mastered(id);
            double value = Rules.Training.Techniques[id].Value;
            bool Landed(int place, bool critical = false)
            {
                for (int i = start; i < first; i++)
                {
                    var e = Events[i];
                    if (e.Kind == "hit" && e.Place == place && e.Damage > 0 && (!critical || e.Crit)) return true;
                }
                return false;
            }
            bool Fresh(string status)
            {
                for (int i = first; i < Events.Count; i++)
                    if (Events[i].Kind == "status" && Events[i].Status == status && Events[i].Target == "player") return true;
                return false;
            }
            bool front = Landed(0);
            switch (id)
            {
                case "support":
                    if (overflow) Protect(value);
                    bool cured = master && Cure();
                    if (overflow || cured) Trigger(id, cured ? "Cleansed" : "Guarded");
                    break;
                case "spark":
                    for (int i = 0; i < line.Count; i++)
                    {
                        if (!Landed(i) || line[i].Enemy.Hp <= 0) continue;
                        if ((Carries(line[i], "burn") || Carries(line[i], "chill")) && Inflict(i, "shock", id))
                            Trigger(id, "Shock", i);
                    }
                    if (master && front && !Walking && Enemy.Hp > 0 && Carries(Battle,"shock") && Unshaken(move.Name,id))
                    {
                        Cast -= value * CastSpeed;
                        Events.Add(new BattleEvent { Kind = "delay", Move = move.Name, MoveId = id, Bonus = value });
                    }
                    break;
                case "shadow_hex":
                    if (front && Carries(Battle,"shadow_rot"))
                    {
                        bool weakened = master && Inflict(0,"weaken",id);
                        Drain(move, value, weakened ? "Weaken" : null);
                    }
                    break;
                case "sunburst":
                    if (!front) break;
                    if (HeroHas("focus") && Inflict(0,"marked",id)) Trigger(id, "Marked");
                    if (master && Carries(Battle,"marked") && row.Count < Rules.Slots)
                    {
                        // The following equipped slot, wrapping round. Never return another Sunburst here.
                        int slot = (Array.IndexOf(Kit.Kinds, move) + 1) % Kit.Kinds.Length;
                        row.Add(slot + 1);
                        Trigger(id, "+" + Kit.Kinds[slot].Name);
                    }
                    break;
                case "strike":
                    for (int i = 0; i < line.Count; i++)
                    {
                        if (!Landed(i)) continue;
                        if (master && Carries(line[i],"weaken") && Inflict(i,"shock",id)) Trigger(id, "Shock",i);
                        if (Carries(line[i],"shock") && Inflict(i,"weaken",id)) Trigger(id, "Weaken",i);
                    }
                    break;
                case "shout":
                    if (GatherLeft(master)) Trigger(id, "Joined");
                    break;
                case "sunder":
                    if (front && Carries(Battle,"expose") && SpreadFrom(0,"expose",id,master)) Trigger(id, "Expose spread");
                    break;
                case "bash":
                    if (front && (Guard > 0 || (master && HeroHas("iron_skin"))))
                    {
                        Swing = Kit.Swing;
                        Trigger(id, "Weapon ready");
                    }
                    break;
                case "rend":
                    if (!front) break;
                    if (master && Carries(Battle,"expose")) Inflict(0,"bleed",id);
                    if (TickNow("bleed",id)) Trigger(id, "Bleed");
                    break;
                case "iron_skin":
                    if (!Fresh("iron_skin")) break;
                    bool purged = Cure("blind") | Cure("weaken");
                    if (master) Protect(value);
                    if (master || purged) Trigger(id, purged ? "Cleansed" : "Guarded");
                    break;
                case "rally":
                    if (!HeroHas("war_cry")) break;
                    Benefit("regen");
                    if (master) Rest = 0;
                    Trigger(id, master ? "Defend ready" : "Regen");
                    break;
                case "cut":
                    if (!front) break;
                    if (master && Carries(Battle,"expose")) Inflict(0,"poison",id);
                    if (TickNow("poison",id)) Trigger(id, "Poison");
                    break;
                case "bandage":
                    if (master && !Fresh("regen"))
                    {
                        Benefit("regen");
                        Trigger(id, "Regen");
                    }
                    if (Fresh("regen") && PotionRest > 0)
                    {
                        PotionRest = Math.Max(0, PotionRest - value);
                        Trigger(id, "Potion sooner");
                    }
                    break;
                case "knives":
                    for (int i = 0; i < line.Count; i++)
                        if (Landed(i, !(master && Carries(line[i], "marked"))) && Inflict(i,"bleed",id))
                            Trigger(id, "Bleed", i);
                    break;
                case "expose":
                    if (!front) break;
                    if (master && Carries(Battle,"poison")) Inflict(0,"expose",id);
                    if (Carries(Battle,"expose") && Inflict(0,"marked",id)) Trigger(id, "Marked");
                    break;
                case "hemorrhage":
                    if (front && Carries(Battle,"bleed"))
                    {
                        bool spread = master && SpreadFrom(0,"bleed",id,false);
                        Drain(move, value, spread ? "Bleed spread" : null);
                    }
                    break;
                case "assassinate":
                    if (!front || Enemy.Hp > 0) break;
                    if (row.Count > 0 && row.Count < Rules.Slots)
                    {
                        row.Insert(0,row[0]);
                        Trigger(id,"+" + Kit.Kinds[row[0]-1].Name);
                    }
                    if (master)
                        for (int i = 1; i < line.Count; i++)
                            if (line[i].Enemy.Hp > 0)
                            {
                                if (Inflict(i,"marked",id)) Trigger(id, "Marked", i);
                                break;
                            }
                    break;
                case "sand_toss":
                    for (int i = 0; i < line.Count; i++)
                    {
                        if (!Landed(i)) continue;
                        if (Carries(line[i],"poison") && Inflict(i,"blind",id)) Trigger(id, "Blind",i);
                        if (master && Carries(line[i],"blind") && Inflict(i,"expose",id)) Trigger(id, "Expose",i);
                    }
                    break;
            }
        }

        // Resolved at the attacking place before its clock is reset. A miss does not use up Guard.
        void ReactToAttack(BattleEvent attack, int place)
        {
            var spells = Battle.Spells;
            if (spells == null || Hero.IsDead) return;
            if (attack.Kind == "hit" && Guard > 0 && spells.Learned("guard"))
            {
                bool shocked = Inflict(place, "shock","guard");
                double before = Rest;
                if (spells.Mastered("guard")) Rest = Math.Max(0, Rest - Rules.Training.Techniques["guard"].Value);
                if (shocked || before > Rest) Trigger("guard","Counter",place);
            }
            if (attack.Kind == "miss" && HeroHas("evasive") && spells.Learned("trick"))
            {
                if (row.Count < Rules.Slots)
                {
                    DropBlock();
                    Trigger("trick","+1 block");
                }
                if (spells.Mastered("trick") && Inflict(place,"blind","trick")) Trigger("trick","Blind",place);
            }
        }
    }
}
