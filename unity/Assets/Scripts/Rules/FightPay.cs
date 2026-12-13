using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>What a won fight did: the rewards that landed and what they counted.</summary>
    public sealed class WinRecord
    {
        public Rewards Rewards;
        public int LevelsGained;
        public List<ItemGrant> Lost = new List<ItemGrant>();
        /// <summary>A gate guard beaten just now (its gate opens).</summary>
        public bool GuardBeaten;
        public List<Quests.Update> Kills = new List<Quests.Update>();
        public List<Guild.HuntUpdate> Hunts = new List<Guild.HuntUpdate>();
        /// <summary>Gather hunts this fight's loot fed, with his count now (capped at the hunt's count).</summary>
        public List<(Hunt hunt, int count)> Gathered = new List<(Hunt, int)>();
    }

    /// <summary>The rules part of a fight's end, shared by the turn-based and the block fight (the screens' part: FightEnd).</summary>
    public static class FightPay
    {
        /// <summary>
        /// A won fight, in the story fight's order: the rewards land (GrantRewards), a gate guard is recorded, story quests
        /// and Guild hunts count the kill, gather hunts the loot. HP is not restored and nothing is saved here.
        /// </summary>
        public static WinRecord Win(Player player, Rewards rewards, string roomId, MonsterDef monster)
        {
            var r = new WinRecord { Rewards = rewards ?? new Rewards() };
            var (levels, lost) = player.GrantRewards(r.Rewards);
            r.LevelsGained = levels;
            r.Lost = lost;
            int guards = player.Data.GuardsBeaten.Count;
            Travel.RecordGuard(player, roomId, monster.Id);
            r.GuardBeaten = player.Data.GuardsBeaten.Count > guards;
            r.Kills = Quests.RecordKill(player, monster);
            r.Hunts = Guild.RecordHuntKill(player, monster);
            foreach (var s in player.Data.Guild.Hunts)
            {
                var h = Guild.HuntDef(s.Key);
                if (h?.Kind != "gather" || !r.Rewards.Items.Any(i => i.ItemId == h.ItemId)) continue;
                r.Gathered.Add((h, Math.Min(h.Count, player.CountItem(h.ItemId))));
            }
            return r;
        }
    }
}
