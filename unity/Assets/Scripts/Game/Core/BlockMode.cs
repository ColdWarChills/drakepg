using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The block build's loop: Title, "Block fight" -> the class pick -> the page (BlockPageScreen: the build and the road)
    /// -> a road (BlockBattleScreen, one per stop) -> the chest card -> the page. Nothing is saved: a class's BlockSession
    /// lives here from its pick until he leaves to the title.
    /// </summary>
    public static class BlockMode
    {
        public static bool On = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-blocks");

        /// <summary>
        /// Fights a map starts are block fights (MapFight.Screen; those it cannot show yet stay turn-based). Off: the old
        /// fight everywhere (the cheat menu's "Old fights", bots and tools). Not saved.
        /// </summary>
        public static bool Fights = true;

        /// <summary>The road the page shows (step 1 has one).</summary>
        public const string RoadId = "thornwood";

        static readonly Dictionary<string, BlockSession> sessions = new Dictionary<string, BlockSession>();
        /// <summary>Things found on a road and not yet hovered or used, per class ("kind:bash").</summary>
        static readonly Dictionary<string, HashSet<string>> fresh = new Dictionary<string, HashSet<string>>();
        /// <summary>Roads won per class and tier ("warrior:2").</summary>
        static readonly Dictionary<string, int> wins = new Dictionary<string, int>();
        /// <summary>Pocket or Board for the Special, as last switched (a road starts with it).</summary>
        public static bool Board;
        /// <summary>The drive helper's dice for the next road (null: random).</summary>
        public static IRng NextRolls;

        /// <summary>The class's session, made at its first pick.</summary>
        public static BlockSession Session(string classId)
        {
            if (!sessions.TryGetValue(classId, out var s)) sessions[classId] = s = new BlockSession(classId);
            return s;
        }

        public static bool IsNew(string classId, BlockDrop d) => fresh.TryGetValue(classId, out var set) && set.Contains(d.ToString());
        public static void Seen(string classId, BlockDrop d) { if (fresh.TryGetValue(classId, out var set)) set.Remove(d.ToString()); }
        static void Found(string classId, BlockDrop d)
        {
            if (!fresh.TryGetValue(classId, out var set)) fresh[classId] = set = new HashSet<string>();
            set.Add(d.ToString());
        }

        public static int Wins(string classId, int tier) => wins.TryGetValue(classId + ":" + tier, out int n) ? n : 0;

        /// <summary>A road is over: count a win and mark its prize as new.</summary>
        public static void Ended(BlockRoad road)
        {
            if (road.Stage != "won") return;
            string key = road.Session.ClassId + ":" + road.Tier;
            wins[key] = Wins(road.Session.ClassId, road.Tier) + 1;
            if (road.Prize != null) Found(road.Session.ClassId, road.Prize);
        }

        /// <summary>The class pick (hero null), or that class's page.</summary>
        public static void Menu(string hero = null, bool board = false)
        {
            if (board) Board = true;
            if (hero == null) GameRoot.I.Go(new BlockMenu(), .15f);
            else Page(hero);
        }

        /// <summary>The page of a class, with `hold` picked up (a chest's Equip).</summary>
        public static void Page(string classId, BlockDrop hold = null) => GameRoot.I.Go(new BlockPageScreen(Session(classId), hold), .2f);

        /// <summary>Back to the title: everything owned is gone.</summary>
        public static void Title()
        {
            sessions.Clear();
            fresh.Clear();
            wins.Clear();
            GameRoot.I.Go(new TitleScreen());
        }

        sealed class BlockMenu : GameScreen
        {
            UiButton back;

            public override void Enter()
            {
                Backdrop.Draw(World, new[] { "bg_title" });
                Backdrop.Rect(World, 640, 360, 1280, 720, Design.Hex(0x0d231f, .5f), -30000);
                Fx.Embers(World);
                var sheet = Felt.MakePatch(Root, 191, 97, 898, 526, 61, Felt.Patch.Menu()).Content;
                Fonts.Title(Ui.Text(sheet, 449, 60, "Choose your hero", 47, Felt.Text, false, .5f, .5f));
                Ui.Text(sheet, 449, 113, "Level 5   •   Three potions a road   •   Nothing is saved", 21,
                    Felt.TextDim, false, .5f, .5f);
                int i = 0;
                foreach (var pair in Db.Data.Blocks.Classes)
                {
                    string id = pair.Key;
                    float x = 173 + 276 * i++;
                    var kit = BlockBuild.Start(id);
                    for (int j = 0; j < 3; j++)
                    {
                        var tile = BlockRow.Badge(sheet, x - 113 + 78 * j, 182, kit.Kinds[j], true);
                        tile.style.rotate = new Rotate((j - 1) * 5);
                    }
                    var b = new UiButton(sheet, x, 307, Db.Class(id).Name, () => Page(id), 236, 70, 28);
                    b.name = "class-" + id;
                    Ui.Text(sheet, x, 375, kit.Special.Name, 22, Felt.Gold, true, .5f, .5f);
                }
                back = UiKeys.Cancel(new UiButton(sheet, 449, 463, "Back", Title, 208, 54));
            }

            public override void Tick(float dt)
            {
                if (!InputEnabled) return;
                UiKeys.Handle();
            }
        }
    }
}
