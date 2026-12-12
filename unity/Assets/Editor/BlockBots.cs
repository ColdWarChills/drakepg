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
    }
}
