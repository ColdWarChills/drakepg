using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    public sealed class BuildTrialScreen : GameScreen
    {
        static readonly string[] Classes = { "warrior", "mage", "rogue" };
        static readonly string[] Defaults = { "thornheart_blade", "heartwood_staff", "briar_fang" };
        readonly string[] picks = (string[])Defaults.Clone();
        readonly List<UiButton> play = new List<UiButton>();
        readonly BuildTrial last;

        public BuildTrialScreen(BuildTrial last = null) => this.last = last;

        public override void Enter()
        {
            BlockStage.Room(World, "hunters_camp", 0);
            Backdrop.Rect(World, 640, 360, 1280, 720, Design.Hex(0x101324, .61f), -30900);
            Fonts.Title(Ui.Text(Root, 640, 53, "The practice table", 48, Felt.Cream, false, .5f, .5f, stroke: true));
            Ui.Text(Root, 640, 100, "Switch weapons on any hero. A gold single plays like three blocks.", 21, Felt.Stitch, true, .5f, .5f);
            int focus = 0;
            for (int i = 0; i < Classes.Length; i++)
            {
                if (Classes[i] == last?.ClassId) { picks[i] = last.ItemId; focus = i; }
                Card(i);
            }
            UiKeys.MakeRow(play, focus, across: true, digits: true);
            UiKeys.Cancel(new UiButton(Root, 129, 664, "Title", () => GameRoot.I.Go(new TitleScreen()), 164, 46, 20));
            Ui.Text(Root, 640, 664, "Practice only   •   Fixed opening hand   •   No rewards or save changes", 18, Felt.Cream, true, .5f, .5f, stroke: true);
        }

        void Card(int slot)
        {
            string cls = Classes[slot];
            var c = Felt.MakePatch(Root, 42 + slot * 404, 136, 388, 473, 138 + slot, Felt.Patch.Menu(), slot - 1).Content;
            var book = new BuildTrial(cls, picks[slot]).Book;
            var dye = new[] { Design.Hex(0x963c2b), Design.Hex(0x305889), Design.Hex(0x256750) }[slot];
            Fonts.Title(Ui.Text(c, 194, 38, Db.Class(cls).Name, 34, dye, false, .5f, .5f));
            var field = Ui.Rect(c, 25, 62, 338, 126, Design.Hex(0xdac28b, .52f), 9, 1, Felt.Trim);
            var cover = BookCovers.Cover(field, 203, 9, 108, book);
            cover.style.rotate = new Rotate(7);
            Tooltip.Attach(cover, book.Name, book.Text);
            Fonts.Title(Ui.Text(field, 169, 60, "+", 34, Felt.Gold, true, .5f, .5f));
            var items = Db.Data.Blocks.Links.Keys.ToList();
            var variable = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(variable, 0, 0);
            Ui.Size(variable, 388, 402);
            c.Add(variable);
            void Choose(int direction)
            {
                string id = picks[slot] = items[(items.IndexOf(picks[slot]) + items.Count + direction) % items.Count];
                var trial = new BuildTrial(cls, id);
                variable.Clear();
                var item = Db.Item(id);
                var icon = ItemUi.DrawItemIcon(variable, 117, 124, 132, item);
                icon.pickingMode = PickingMode.Position;
                Tooltip.Attach(icon, item.Name, trial.Link.Text);
                Fonts.Title(Ui.Text(variable, 194, 215, item.Name, 23, Felt.Ink, false, .5f, .5f));
                Ui.Text(variable, 194, 259, trial.Link.Text, 16, Felt.Brown, false, .5f, .5f, 331, align: TextAnchor.MiddleCenter);
                Ui.Rect(variable, 42, 291, 304, 1, Felt.Trim);
                Ui.Text(variable, 194, 310, "OPEN WITH", 14, dye, true, .5f, .5f);
                Ui.Text(variable, 194, 340, trial.Opener, 19, Felt.Text, true, .5f, .5f, 334, align: TextAnchor.MiddleCenter);
                Ui.Text(variable, 194, 376, book.Weave == "copy" ? "Bash copies the first block." :
                    book.Weave == "sort" ? "Frost groups matching blocks." : "Knives adds the other two kinds.", 16, dye, true, .5f, .5f);
            }
            Choose(0);
            new UiButton(c, 46, 215, "<", () => Choose(-1), 40, 37, 19, color: dye);
            new UiButton(c, 342, 215, ">", () => Choose(1), 40, 37, 19, color: dye);
            play.Add(new UiButton(c, 194, 431, "Try " + Db.Class(cls).Name, () =>
                GameRoot.I.Go(new BlockBattleScreen(new BuildTrial(cls, picks[slot]))), 256, 52, 22, color: dye));
        }

        public override void Tick(float dt) { if (InputEnabled) UiKeys.Handle(); }
    }
}
