using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>Title: New Game, Continue (TitleScene.ts), and Import save (a file the web version's Export save made).</summary>
    public class TitleScreen : GameScreen
    {
        /// <summary>A line to show once the title is up ("Imported Aria, Lv 7").</summary>
        readonly string note;

        public TitleScreen(string note = null) => this.note = note;

        public override void Enter()
        {
            Saves.SelectMage(false);
            var bg = Backdrop.Draw(World, new[] { "bg_title" });
            // Darken a little so the logo and buttons stay readable.
            if (bg != null) Backdrop.Rect(World, Design.Width / 2, Design.Height / 2, Design.Width, Design.Height, new Color(0, 0, 0, 0.25f), -31000);
            Fx.StarField(World, 70, Design.Height * 0.55f);
            Fx.Embers(World);
            const float cx = Design.Width / 2;

            // The name in Alegreya, cream with an ink outline like a map's lettering.
            var logo = Ui.Text(Root, cx, 170, "DRAKEPG", 104, Design.Hex(0xf6e2b0), false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(logo);
            logo.style.unityTextOutlineColor = Felt.Ink;
            logo.style.unityTextOutlineWidth = 0.14f;
            logo.style.opacity = 0;
            Anim.Float(0.6f, 1, 0.6f, v =>
            {
                logo.style.scale = new UnityEngine.UIElements.Scale(Vector3.one * v);
                logo.style.opacity = Mathf.InverseLerp(0.6f, 1, v);
            }, Ease.BackOut).OnComplete(() => Anim.Float(170, 178, 2.2f, v => logo.style.top = v, Ease.SineInOut, repeat: -1, yoyo: true));
            var tagline = Ui.Text(Root, cx, 252, BlockMode.On ? "A real-time adventure" : BlockMode.Fights ? "a real-time adventure" : "a turn-based adventure", 26, Design.Hex(0xd9c7a0), false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(tagline);
            tagline.style.unityTextOutlineColor = Felt.Ink;

            if (BlockMode.On)
            {
                var blocks = new UiButton(Root, cx, 381, "Block fight", () => BlockMode.Menu(), 314, 75, 31);
                var leave = new UiButton(Root, cx, 487, "Quit", Application.Quit, 218, 53);
                UiKeys.MakeRow(new List<UiButton> { blocks, leave }, 0);
                return;
            }

            // In the editor the block loop's road test is one small click away, in a corner (the block build gets the title
            // above from "-blocks"); New Game and Continue lead to the main game, whose fights are block fights.
            if (Application.isEditor)
                new UiButton(Root, Design.Width - 100, Design.Height - 34, "Road test", () => BlockMode.Menu(), 160, 40, 17).name = "road-test";

            var mage = new UiButton(Root, 152, 600, Saves.HasMage ? "Continue mage" : "Play Thornwood",
                GameRoot.I.PlayMage, 250, 54, 22, color: Felt.Leaf);
            var trial = new UiButton(Root, Design.Width - 128, 600, "Try builds", () => GameRoot.I.Go(new BuildTrialScreen()), 208, 54, 22, color: Felt.Leaf);
            var hasSave = Saves.HasSave;
            // Moved up a little to make room for Quit under Options, clear of the version line.
            var newGame = new UiButton(Root, cx, 370, "New Game", () =>
            {
                if (hasSave) ConfirmOverwrite();
                else StartNew();
            }, 280, 64, 26);
            var cont = new UiButton(Root, cx, 452, "Continue", ContinueGame, 280, 64, 26).SetEnabled(hasSave);
            // The browser opens a file picker only inside a click, so there it's asked for on the press (Saves.PickFile).
            Saves.PreparePicker();
            var import =new UiButton(Root, cx, 532, "Import save", () => { if (!Saves.PickOnPress) Saves.PickFile(Imported); }, 220, 44, 18);
            import.RegisterCallback<UnityEngine.UIElements.PointerDownEvent>(_ => { if (Saves.PickOnPress) Saves.PickFile(Imported); });
            var options = new UiButton(Root, cx, 586, "Options", () => OptionsPanel.Open(), 220, 44, 18);
            // The desktop game's way out (a web page is closed with its tab).
            UiButton quit = null;
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                quit = new UiButton(Root, cx, 640, "Quit", Application.Quit, 220, 44, 18);
            // The arrows (or the walk keys) move a gold frame up and down the buttons, E / Space / Enter press it; it
            // starts on Continue when there is a hero to go on with. Import save stays off the row on the web (its
            // file picker opens only inside a real click).
            var row = new List<UiButton> { newGame, cont };
            if (!Saves.PickOnPress) row.Add(import);
            row.Add(options);
            if (quit != null) row.Add(quit);
            row.Add(mage);
            if (Saves.HasPreviousMage)
                row.Add(new UiButton(Root, 152, 660, "Previous mage", () => GameRoot.I.PlayMage(true), 250, 44, 18));
            row.Add(trial);
            UiKeys.MakeRow(row, hasSave ? 1 : 0);
            Ui.Text(Root, cx, Design.Height - 30, "v0.8 · Chapter 3 · Unity", 16, Palette.TextDim, ax: 0.5f, ay: 0.5f);
            if (note != null) Ui.Toast(note, Palette.TextGood);
        }

        /// <summary>Esc closes the top window (Options, a question), as in a room.</summary>
        public override void Tick(float dt)
        {
            if (!InputEnabled || UiKeys.Handle()) return;
            if (Keys.Pressed(UnityEngine.InputSystem.Key.Escape)) UiModal.Top?.Escape();
        }

        /// <summary>A picked file: a save from the web version (Export save on its title) becomes this game's save.</summary>
        void Imported(string text)
        {
            var player = SaveFile.Read(text);
            if (player == null)
            {
                var bad = new UiModal(640, 260, "Can't import");
                Ui.Text(bad.Content, 320, 100, "That file isn't a drakepg save.", 22, ax: 0.5f, ay: 0.5f);
                UiKeys.Confirm(new UiButton(bad.Content, 320, 190, "OK", () => bad.Close(), 220));
                return;
            }
            var current = Saves.HasSave ? Saves.Load() : null;
            if (current == null)
            {
                Keep(player);
                return;
            }
            var modal = new UiModal(680, 280, "Replace your save?");
            Ui.Text(modal.Content, 340, 110, $"{current.Name} (Lv {current.Level}) is replaced by\n{player.Name} (Lv {player.Level}) from the file.", 22,
                ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter);
            new UiButton(modal.Content, 210, 210, "Import", () => Keep(player), 220);
            // It replaces the hero in the save: the keys' default is Cancel; Import is the mouse's.
            var cancel = new UiButton(modal.Content, 470, 210, "Cancel", () => modal.Close(), 220);
            UiKeys.Confirm(cancel);
            UiKeys.Cancel(cancel, false);
        }

        static void Keep(Player player)
        {
            var ok = Saves.Save(player);
            GameRoot.I.Go(new TitleScreen(ok ? $"Imported {player.Name}, Lv {player.Level}" : "Could not save the imported hero."));
        }

        void StartNew() => GameRoot.I.Go(new CreateScreen());

        void ContinueGame()
        {
            var player = Saves.Load();
            if (player == null)
            {
                StartNew();
                return;
            }
            Session.Start(player);
            GameRoot.I.ReturnToWorld(player);
        }

        void ConfirmOverwrite()
        {
            var modal = new UiModal(640, 260, "Start over?");
            // Name what is lost: the hero in the save, or the old line if it can't be read.
            var current = Saves.HasSave ? Saves.Load() : null;
            var lost = current != null
                ? $"{current.Name}, level {current.Level} {current.ClassDef?.Name ?? "hero"}, is replaced once you begin."
                : "Your current save is replaced once you begin.";
            Ui.Text(modal.Content, 320, 100, lost, 22, ax: 0.5f, ay: 0.5f, wrap: 580, align: TextAnchor.MiddleCenter);
            // The hero in the save is lost: E / Space / Enter and Esc cancel; New character has a key of its own (N).
            UiKeys.Fixed(new UiButton(modal.Content, 200, 190, "New character", StartNew, 220), UnityEngine.InputSystem.Key.N);
            var cancel = new UiButton(modal.Content, 440, 190, "Cancel", () => modal.Close(), 220);
            UiKeys.Confirm(cancel);
            UiKeys.Cancel(cancel, false);
        }
    }
}
