using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // What carries from one climb to the next. Plain public fields, so JsonUtility can save it; no file work here.
    [Serializable]
    public sealed class ClimbProgress
    {
        // The highest tier that can be climbed (1 to 3).
        public int Open = 1;
        // Mask ids owned: Bow, Fire and Dead from the start; Thorn, Storm and Frost from the first win of tiers 1, 2 and 3.
        public List<int> Owned = new List<int> { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
        // Per tier (index tier-1): climbs won, and the fastest win in climb seconds (0 = none yet).
        public int[] Wins = new int[3];
        public float[] Best = new float[3];

        public bool Owns(int kind) => Owned.Contains(kind);

        // A climb may start with an open tier and three different masks he owns.
        public bool Allowed(ClimbSetup setup)
        {
            if (setup == null || setup.Tier < 1 || setup.Tier > Open || setup.Worn == null || setup.Worn.Length != 3) return false;
            var w = setup.Worn;
            return w[0] != w[1] && w[0] != w[2] && w[1] != w[2] && Owns(w[0]) && Owns(w[1]) && Owns(w[2]);
        }

        // Call once when a climb ends. Pays only a won setup climb, and only the first time it is passed in.
        public ClimbReward Finish(MaskClimb climb)
        {
            var reward = new ClimbReward { Tier = climb?.Tier ?? 0 };
            if (climb == null || climb.Setup == null || climb.Counted || climb.State != MaskClimb.Phase.Won) return reward;
            climb.Counted = true;
            int t = climb.Tier - 1;
            reward.Won = true;
            reward.Time = climb.ClimbTime;
            reward.FirstWin = Wins[t] == 0;
            Wins[t]++;
            if (Best[t] <= 0 || climb.ClimbTime < Best[t])
            {
                Best[t] = climb.ClimbTime;
                reward.NewBest = true;
            }
            int prize = ClimbBook.Prize[t];
            if (!Owns(prize))
            {
                Owned.Add(prize);
                reward.Mask = prize;
            }
            if (climb.Tier < 3 && Open <= climb.Tier)
            {
                Open = climb.Tier + 1;
                reward.Opened = Open;
            }
            return reward;
        }

        // Testing: every tier open, every mask owned.
        public void UnlockAll()
        {
            Open = 3;
            for (int k = 0; k < MaskClimb.Kinds; k++) if (!Owns(k)) Owned.Add(k);
        }
    }

    // What a finished climb newly won. Mask -1 and Opened 0 mean nothing new.
    [Serializable]
    public sealed class ClimbReward
    {
        public int Tier;
        public bool Won, FirstWin, NewBest;
        public float Time;
        public int Mask = -1, Opened;
        public bool Any => Mask >= 0 || Opened > 0;
    }
}
