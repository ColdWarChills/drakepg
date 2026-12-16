using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    public partial class ResultScreen
    {
        // Use the bag's comparison, including the actual roll, stat scaling, boons and set changes.
        static (string title, string body) SpireTip(Player p, ItemDef def, GearTraits traits)
        {
            var tip = ItemUi.TipText(def, traits);
            var slot = p.SlotFor(def);
            var worn = p.Data.Equipment[slot];
            var old = worn == null ? null : Items.GearDef(worn);
            var changes = ItemUi.CompareGear(def, traits, old, worn,
                type => Math.Floor(p.StatForType(type) * Db.B.StatDamageScale));
            changes.InsertRange(0, ItemUi.BoonCompareLines(def, traits, old, worn));
            changes.AddRange(ItemUi.SetCompareLines(p.Data.Equipment, slot, new Gear { ItemId = def.Id, Rolls = traits.Rolls }));
            string heading = old == null ? "Empty slot" : "Compared with " + old.Name;
            string diff = changes.Count == 0 ? "Same as equipped." : string.Join("\n", changes.Select(c => c.Text));
            return (tip.title, tip.body + "\n\n" + heading + "\n" + diff);
        }

        void SpireResult()
        {
            var t = data.Tower;
            var hunt = t.Hunt;
            var p = Session.Player;
            var flight = Tower.FlightOf(t.Floor);
            BlockStage.Spire(World, t.Floor, 0);
            Backdrop.Rect(World, 640, 360, 1280, 720, Design.Hex(0x101324, .68f), -30900);
            bool gone = false;
            Action Once(Action go) => () => { if (!gone) { gone = true; go(); } };
            void Travel()
            {
                bool climb = hunt != null && Tower.FloorOpen(p, t.Floor + 1);
                var back = new UiButton(Root, climb ? 336 : 483, 650, "Back to map",
                    Once(() => GameRoot.I.Go(new RoomScreen(data.Back))), 276, 54);
                UiKeys.Cancel(back);
                var retry = new UiButton(Root, climb ? 640 : 797, 650, hunt == null ? "Retry" : "Hunt again",
                    Once(() => TowerPanel.StartFloor(p, t.Floor)), 276, 54);
                if (climb)
                    UiKeys.Confirm(new UiButton(Root, 944, 650, $"Floor {t.Floor + 1}",
                        Once(() => TowerPanel.StartFloor(p, t.Floor + 1)), 276, 54, color: Felt.Leaf), .25f);
                else UiKeys.Confirm(retry, .25f);
            }

            var heading = $"{flight.Name.ToUpperInvariant()}    /    FLOOR {t.Floor:00}";
            Ui.Text(Root, 640, 37, heading, 18, Felt.Stitch, true, .5f, .5f);
            if (hunt == null)
            {
                var m = BlockMain.Floor(t.Floor);
                var pic = Art.Pick(m.Look?.Art);
                if (pic != null) Ui.Image(Root, 640, 193, 234, 234, pic, .5f, .5f);
                var page = Felt.MakePatch(Root, 250, 316, 780, 242, 11).Content;
                Fonts.Title(Ui.Text(page, 390, 40, m.Name + " held the floor", 30, Felt.Ink, true, .5f, .5f));
                var detail = t.Twists.Select(Db.Twist).Select(tw => tw.Name + "   " + BlockMain.TwistText(tw));
                Ui.Text(page, 390, 121, string.Join("\n", detail), 17, Felt.Brown, false, .5f, .5f, 728, align: TextAnchor.MiddleCenter);
                Ui.Text(page, 390, 205, "No gold lost. Retry at full health.", 19, Felt.Good, true, .5f, .5f);
                Travel();
                return;
            }

            Sfx.Play("victory");
            Anim.After(.15f, () => Fx.Confetti(World, BehindSheet));
            var chest = Ui.Rect(Root, 152, 41, 216, 210, Color.clear);
            chest.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("SpireCoffer"));
            chest.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            Anim.Float(.42f, 1, .52f, v => chest.style.scale = new Scale(new Vector3(v, v, 1)), Ease.BackOut);
            var title = hunt.First ? "Floor cleared!" : "Hunt complete!";
            Fonts.Title(Ui.Text(Root, 640, 85, title, 46, Felt.Cream, true, .5f, .5f));
            var pay = new List<string>();
            if (hunt.Xp > 0) pay.Add($"+{hunt.Xp} XP");
            pay.Add($"+{hunt.Gold} gold");
            pay.Add($"+{hunt.Marks} marks");
            Ui.Text(Root, 640, 135, string.Join("     ", pay), 24, Design.Hex(0xffda88), true, .5f, .5f);
            var track = Ui.Rect(Root, 413, 163, 454, 13, Felt.NavyDark, 7, 1, Felt.Trim);
            var fill = Ui.Rect(track, 2, 2, 0, 7, Design.Hex(0x82e0ba), 4);
            var amount = Ui.Text(Root, 640, 194, "", 17, Felt.Cream, true, .5f, .5f);
            void Progress()
            {
                bool cap = p.Level == Db.B.MaxLevel;
                var level = p.Level > hunt.StartLevel ? $"Level up!   Lv {p.Level}" : $"Lv {p.Level}";
                amount.text = level + (cap ? "   ·   MAX" : $"   ·   {p.Xp} / {p.XpNeeded} XP");
                float goal = cap ? 448 : 448 * (float)(p.Xp / p.XpNeeded);
                Anim.Float(fill.style.width.value.value, goal, .34f, v => fill.style.width = v);
            }
            Progress();
            // Leave all three loot offers in place. The books stay visible after taking a reward.
            const float bookWidth = 232;
            float bookH = SpellGainRow.Height(data.SpellBooks, bookWidth);
            if (bookH > 0)
            {
                var books = Felt.MakePatch(Root, 919, 135 - bookH / 2 - 9, bookWidth + 24, bookH + 18, 12).Content;
                SpellGainRow.Draw(books, bookWidth / 2 + 12, 9, bookWidth, p, data.SpellBooks, .25f);
            }
            if (hunt.Clear != null)
            {
                var extras = hunt.Clear.Items.Select(it => Db.Item(it.ItemId).Name + " (Sigil)").ToList();
                if (hunt.Clear.Prize != null) extras.Add(Db.Item(hunt.Clear.Prize).Name);
                if (hunt.Clear.Anchors is int stones) extras.Add(TowerPanel.AnchorsText(stones));
                if (hunt.Clear.Lost.Count > 0) extras.Add("Warden holding your prize");
                if (extras.Count > 0)
                    Ui.Text(Root, 640, 226, "First clear   ·   " + string.Join("   +   ", extras), 17, Felt.Stitch, true, .5f, .5f);
            }
            var prompt = Ui.Text(Root, 640, 268, p.FreeSlots > 0 ? "Choose one reward" : "Bag full   ·   Take the marks",
                24, Felt.Cream, true, .5f, .5f);
            var help = Ui.Text(Root, 640, 641, "Hover over a piece to compare it with your gear.", 17, Felt.Stitch, false, .5f, .5f);
            var cards = new VisualElement[3];
            var buttons = new UiButton[3];
            void Choose(int slot)
            {
                if (!hunt.Take(p, slot)) return;
                help.RemoveFromHierarchy();
                Saves.Save(p);
                Sfx.Menu("coin");
                for (int i = 0; i < 3; i++)
                {
                    buttons[i].RemoveFromHierarchy();
                    if (i != slot) cards[i].style.opacity = .44f;
                }
                var item = hunt.Offer(slot);
                prompt.text = item != null ? Db.Item(item.ItemId).Name + " added to your bag" : "Training complete";
                var card = cards[slot];
                if (item == null)
                    Ui.Text(card, 167, 234, "Collected", 20, Felt.Good, true, .5f, .5f);
                else
                {
                    // Receive appends the rolled piece. Keep its uid, even if the player owns a duplicate.
                    var piece = p.Data.Gear.Last();
                    UiButton equip = null;
                    equip = new UiButton(card, 167, 232, "Equip now", () =>
                    {
                        if (gone || !p.Equip(piece.Uid)) return;
                        Sfx.Play("equip");
                        Saves.Save(p);
                        equip.RemoveFromHierarchy();
                        prompt.text = Db.Item(piece.ItemId).Name + " equipped";
                        Ui.Text(card, 167, 234, "Equipped", 20, Felt.Good, true, .5f, .5f);
                    }, 213, 44, 19, color: Felt.Leaf);
                }
                Progress();
                Travel();
            }
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var item = hunt.Offer(i);
                var def = item != null ? Db.Item(item.ItemId) : null;
                var traits = item?.Traits();
                var info = def == null ? null : ItemUi.GradeInfo(def, traits);
                var patch = Felt.Patch.Panel();
                patch.Back = info?.Frame ?? Felt.Leaf;
                var sheet = Felt.MakePatch(Root, 107 + 366 * i, 306, 334, 269, 63 + i, patch, (i - 1) * 1.4f);
                var card = cards[i] = sheet.Content;
                var grade = info == null ? "TRAINING" : ItemUi.GradeLabel(info) + (item.Sigil == null ? "" : "  ·  " + Items.SigilNames[item.Sigil]);
                Ui.Text(card, 167, 24, grade, 16, item?.Sigil != null ? Felt.Trait : Felt.Gold, true, .5f, .5f);
                if (item != null)
                {
                    var icon = ItemUi.Icon(card, 167, 78, 70, def, traits);
                    Tooltip.Attach(icon, () => SpireTip(p, def, traits));
                }
                else Felt.Icon(card, 134, 45, 66, "mark");
                var xp = hunt.StudyXp > 0 && p.Level < Db.B.MaxLevel ? $"+{hunt.StudyXp} XP   ·   " : "";
                var name = def?.Name ?? $"{xp}+{hunt.StudyMarks} marks";
                var text = def == null ? "Spend marks at the Warden. No bag space needed." :
                    def.IsWeapon ? BlockLink.For(def)?.Text ?? BlockMain.WeaponFor(def, p.Data.ClassId).Text :
                    string.Join("   ", ItemUi.ItemLines(def, traits).Take(2));
                var label = Ui.Text(card, 167, 133, name, name.Length > 23 ? 18 : 21, Felt.Ink, true, .5f, .5f);
                if (def != null) Tooltip.Attach(label, () => SpireTip(p, def, traits));
                Ui.Text(card, 167, 176, text, 15, Felt.Brown, false, .5f, .5f, 301, align: TextAnchor.MiddleCenter);
                bool full = item != null && p.FreeSlots < 1;
                var take = new UiButton(card, 167, 232, full ? "Bag full" : item == null ? "Train" : "Take", () => Choose(slot), 213, 44, 19);
                buttons[i] = UiKeys.Fixed(take, new[] { Key.Digit1, Key.Digit2, Key.Digit3 }[i], (i + 1).ToString());
                take.SetEnabled(!full);
                Anim.Float(0, 1, .36f, v =>
                {
                    sheet.Root.style.translate = new Translate(0, (1 - v) * 74);
                    sheet.Root.style.opacity = Mathf.Clamp01(v);
                }, Ease.BackOut, .08f + .07f * i);
            }
        }
    }
}
