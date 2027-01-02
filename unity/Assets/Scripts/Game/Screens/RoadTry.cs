using System;
using System.IO;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// "All fights open" in the town's menu, in the editor and with -dev: a late fight can be looked at without earning the way to it (2026-12-25, for the Toad's, the fast
    /// ones and the one in which they are attacked from all sides). It is a progress of its own: all ten heroes with all their weapons, the found ones too, and their talents, seven of them at home, all ten
    /// fights won and on the map, behind them the first one on the mountain in snow (the red banner, 2026-12-26), and in every fight they are as strong as that one is made for. The designer's own progress is not touched and comes back with "Back to your own game".
    /// </summary>
    internal static class RoadTry
    {
        static string File => Path.Combine(Application.temporaryCachePath, "mask-road-try.json");

        /// <summary>That progress is the one in use. (Asked of the store itself: a driver or a test that takes another file ends it.)</summary>
        public static bool On => RoadStore.FilePath == File;

        /// <summary>To it, begun anew each time, or back to the own one. The town has to be made again after it.</summary>
        public static void Turn()
        {
            var own = RoadStore.Gains;
            bool on = !On;
            RoadStore.Use(on ? File : null);
            RoadTown.Brought = RoadTown.Grows = 0;
            RoadTown.Opened = -1;
            if (!on) return;
            RoadStore.Reset();
            var g = RoadStore.Gains;
            foreach (var kit in RoadKits.All)
            {
                int k = kit.Kind;
                g.Has[k] = 1;
                g.Arms[k] = g.Eyed[k] = Math.Max(0, kit.Arms - 1);
                g.Holds[k] = own.Holds[k];
                g.Steps[k] = RoadGains.Levels - 1;
                g.Picks[k] = Math.Max(1, own.Picks[k]);
                g.Forks[k] = Math.Max(1, own.Forks[k]);
                // What the first rings teach he knows.
                g.Stops[k] = 9;
            }
            (g.Team, g.Rest) = ((int[])own.Team.Clone(), (int[])own.Rest.Clone());
            // Every weapon of the raccoon's is found.
            g.Found = Array.ConvertAll(RoadFinds.All, f => f.Number);
            (g.Won, g.Beyond, g.Fights, g.Home) = (RoadKits.Road.Length, 1, 30, RoadGains.Blossom(RoadGains.Blossoms));
            g.Mend();
            RoadStore.Save();
        }

        /// <summary>How strong each one goes into this fight, by the masks' numbers: his steps, or here those the fight is made for.</summary>
        public static int[] Steps(RoadGains gains, int fight)
        {
            if (!On) return gains.Steps;
            var steps = new int[gains.Steps.Length];
            for (int i = 0; i < steps.Length; i++) steps[i] = Math.Min(RoadGains.Levels, gains.Stop(fight).Level) - 1;
            return steps;
        }
    }
}
