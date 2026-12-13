using Drakepg.Rules;
using UnityEditor;
using UnityEngine;

namespace Drakepg.EditorTools
{
    public static class BlockBots
    {
        [MenuItem("Drakepg/Block fight/Build Windows")]
        public static void Build() => ProjectSetup.BuildWindows("Build/Blocks", false);

        [MenuItem("Drakepg/Block fight/Run 7200 fights")]
        public static void Run()
        {
            Db.Load(Resources.Load<TextAsset>("Data/game").text);
            Debug.Log(BlockBot.Report());
        }

        /// <summary>The road table (the same as scripts/blockrun's run.exe with no arguments).</summary>
        [MenuItem("Drakepg/Block fight/Run the road bots")]
        public static void Roads() => Debug.Log(RoadTable());

        public static string RoadTable(int roads = 200, string cls = null, int tier = 0, string bot = null, uint seed = 30000)
        {
            Db.Load(Resources.Load<TextAsset>("Data/game").text);
            return BlockBot.RoadReport(roads, "thornwood", cls, tier, bot, null, seed);
        }
    }
}
