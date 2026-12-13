using System.Collections.Generic;

namespace Drakepg.Rules
{
    public partial class Battle
    {
        /// <summary>
        /// A block fight on a map is over (the monster or the hero is down): the story fight's own ending, once. State
        /// becomes victory (Rewards rolled, a boss's grit cleared) or defeat (a boss's grit grows), as CheckOver does at the
        /// end of a turn. False while both still stand.
        /// </summary>
        public bool BlockEnd() => IsOver || CheckOver(new List<BattleEvent>());

        /// <summary>He got away from a block fight (the flee roll is the caller's: FleeChance, no turn for the monster).</summary>
        public void BlockFled()
        {
            if (!IsOver) State = "fled";
        }
    }
}
