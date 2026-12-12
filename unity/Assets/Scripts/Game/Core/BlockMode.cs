using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    public static class BlockMode
    {
        public static bool On = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-blocks");
        public static void Menu(string hero = null, bool board = false) =>
            GameRoot.I.Go(new BlockMenu(hero, board), .15f);

        sealed class BlockMenu : GameScreen
        {
            readonly string hero;
            readonly bool board;
            public BlockMenu(string hero, bool board) { this.hero = hero; this.board = board; }

            public override void Enter()
            {
                Backdrop.Draw(World, new[] { "bg_title" });
                Backdrop.Rect(World, 640, 360, 1280, 720, Design.Hex(0x0d231f, .5f), -30000);
                Fx.Embers(World);
                var sheet = Felt.MakePatch(Root, 191, 97, 898, 526, 61, Felt.Patch.Menu()).Content;
                Fonts.Title(Ui.Text(sheet, 449, 60, hero == null ? "Choose your hero" : Db.Class(hero).Name,
                    47, Felt.Text, false, .5f, .5f));
                Ui.Text(sheet, 449, 113, "Level 5   •   Three potions   •   Your story save stays untouched", 21,
                    Felt.TextDim, false, .5f, .5f);
                if (hero == null)
                {
                    int i = 0;
                    foreach (var pair in Db.Data.Blocks.Classes)
                    {
                        string id = pair.Key;
                        float x = 173 + 276 * i++;
                        var kit = BlockBuild.Start(id);
                        for (int j = 0; j < 3; j++)
                        {
                            var tile = BlockRow.Badge(sheet, x - 113 + 78 * j, 182, kit.Kinds[j].Name, true);
                            tile.style.rotate = new Rotate((j - 1) * 5);
                        }
                        new UiButton(sheet, x, 307, Db.Class(id).Name, () => Menu(id, board), 236, 70, 28);
                        Ui.Text(sheet, x, 375, kit.Special.Name, 22, Felt.Gold, true, .5f, .5f);
                    }
                }
                else
                {
                    int i = 0;
                    foreach (string id in Db.Data.Blocks.Singles)
                    {
                        var m = Db.Monster(id);
                        float x = 254 + i++ * 390;
                        new UiButton(sheet, x, 225, m.Boss ? m.Name : "Forest fight",
                            () => GameRoot.I.Go(new BlockBattleScreen(hero, id, board)), 335, 96, 29,
                            m.Boss ? "Boss   /   Defend against Root Crush" : m.Name);
                    }
                    Ui.Text(sheet, 449, 337, board ? "Match the three blocks in order to fire your Special." :
                        "Click a group to play it. Drag a block up to pocket it.", 23, Felt.Text, true, .5f, .5f);
                    Ui.Text(sheet, 449, 379, "Hold right mouse or Space to slow time. Defend just before the hit.", 21, Felt.TextDim, false, .5f, .5f);
                }
                new UiButton(sheet, 449, 463, "Back", Back, 208, 54);
            }

            void Back()
            {
                if (hero == null) GameRoot.I.Go(new TitleScreen());
                else Menu(null, board);
            }

            public override void Tick(float dt)
            {
                if (InputEnabled && Keys.Pressed(UnityEngine.InputSystem.Key.Escape)) Back();
            }
        }
    }
}
