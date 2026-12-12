using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    public sealed class BlockBattleScreen : GameScreen
    {
        public readonly BlockFight Fight;
        BlockEffects fx;
        BlockRow row;
        FeltBar hp, enemy;
        VisualElement swing, cast, window, tint, overlay;
        Label clock, move, phase;
        UiButton mode;
        readonly Label[] statuses = new Label[2];
        readonly string[] last = new string[2];
        double oldHp = -1, oldEnemy = -1;
        bool ended, paused, slowing;
        string ClassId => Fight.Hero.Data.ClassId;
        string MonsterId => Fight.Enemy.Def.Id;
        static readonly Color Gold = Design.Hex(0xffdb82);

        public BlockBattleScreen(string hero, string monster, bool board = false, IRng rolls = null)
        {
            Fight = new BlockFight(hero, monster, board, rolls);
        }

        public override void Enter()
        {
            var f = Fight;
            fx = new BlockEffects(World, f);
            tint = Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x397cd4, .25f));
            // UiButton accepts every pointer button. Keep right mouse exclusively for Focus here.
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            Felt.MakePatch(Root, 14, 16, 420, 122, 11, blocksClicks: false);
            var p = f.Hero;
            Fonts.Title(Ui.Text(Root, 34, 43, p.Name + "   <size=19>Lv 5</size>", 29, Felt.Text, false, 0, .5f));
            Ui.Text(Root, 410, 44, p.Weapon.Name, 18, Felt.TextDim, true, 1, .5f);
            hp = new FeltBar(Root, 52, 80, 359, 26, Felt.Hp, "", 21, 17);
            Felt.Token(Root, 44, 80, 37, Felt.Heart, Felt.Red, 1, Felt.Groove);
            Felt.Icon(Root, 31, 100, 25, "sword");
            Ui.Rect(Root, 60, 106, 351, 12, Felt.Groove, 3);
            swing = Ui.Rect(Root, 62, 108, 347, 8, Design.Hex(0xe4ae4f), 2);

            var m = f.Enemy.Def;
            Felt.MakePatch(Root, 836, 16, 430, 122, 12, blocksClicks: false);
            Fonts.Title(Ui.Text(Root, 856, 43, m.Name, 29, Felt.Text, false, 0, .5f));
            Ui.Text(Root, 1244, 44, $"Lv {m.Level}" + (m.Boss ? "   Boss" : ""), 19, Felt.Bad, true, 1, .5f);
            enemy = new FeltBar(Root, 877, 80, 368, 26, Felt.Hp, "", 22, 17);
            Felt.Token(Root, 868, 80, 37, Felt.Heart, Felt.Red, 1, Felt.Groove);
            var weak = m.Resists.Where(r => r.Value < 0).Select(r => Db.Data.ElementLabels[r.Key]);
            Ui.Text(Root, 853, 113, "Weak: " + string.Join(", ", weak), 18, Felt.Text, true, 0, .5f);
            phase = Ui.Text(Root, 1243, 113, "", 17, Felt.Bad, true, 1, .5f);
            statuses[0] = Ui.Text(Root, 20, 162, "", 19, Felt.Cream, true, 0, .5f, stroke: true);
            statuses[1] = Ui.Text(Root, 1260, 162, "", 19, Felt.Cream, true, 1, .5f, stroke: true);
            foreach (var status in statuses)
            {
                status.style.backgroundColor = Design.Hex(0x172b24, .87f);
                status.style.paddingLeft = status.style.paddingRight = 11;
                status.style.paddingTop = status.style.paddingBottom = 2;
                Ui.Round(status, 4);
            }
            new UiButton(Root, 501, 44, "Pause", Pause, 94, 41, 20);
            Ui.Rect(Root, 557, 24, 78, 40, Design.Hex(0x182922, .76f), 5);
            clock = Ui.Text(Root, 596, 44, "0:00", 25, Felt.Cream, true, .5f, .5f, stroke: true);
            mode = new UiButton(Root, 730, 44, "", () => { if (!ended && !paused) f.Toggle(); }, 176, 41, 19);
            Tooltip.Attach(mode, "Switch Special mode", "Pocket keeps the blocks you stored. Board uses three neighbours in the row.");
            Ui.Rect(Root, 796, 181, 308, 33, Design.Hex(0x231e21, .94f), 6, 2, Felt.Sand);
            cast = Ui.Rect(Root, 800, 185, 0, 25, Felt.Leaf, 3);
            window = Ui.Rect(Root, 1040, 185, 0, 25, Design.Hex(0xffda73, .42f), 1, 2, Gold);
            move = Ui.Text(Root, 811, 197, "", 18, Felt.Cream, true, 0, .5f, stroke: true);
            row = new BlockRow(Root, f, Act);
            UpdateHud(0);
        }

        void Act(Func<bool> action)
        {
            if (ended || paused || !InputEnabled || NoteBox.Busy) return;
            Fight.Events.Clear();
            if (action()) Process();
            else Sfx.Play("denied");
        }

        void Process()
        {
            fx.Show(Fight.Events);
            if (!Fight.Over || ended) return;
            ended = true;
            Anim.Speed = 1;
            tint.style.opacity = 0;
            fx.Finish();
            Anim.After(1.14f, Results);
        }

        void UpdateHud(float dt)
        {
            var f = Fight;
            if (oldHp != f.Hero.Hp) hp.SetValue(oldHp = f.Hero.Hp, f.Hero.MaxHp);
            if (oldEnemy != f.Enemy.Hp) enemy.SetValue(oldEnemy = f.Enemy.Hp, f.Enemy.MaxHp);
            swing.style.width = 347 * Mathf.Clamp01((float)(f.Swing / f.Kit.Swing));
            clock.text = $"{(int)f.Time / 60}:{(int)f.Time % 60:00}";
            mode.SetText(f.Board ? "Special: Board" : "Special: Pocket");
            phase.text = f.SecondHalf ? "Faster casts" : "";
            cast.style.width = 300 * Mathf.Clamp01((float)(f.Cast / f.CastTime));
            bool harmful = f.Battle.Intent.Power > 0;
            cast.style.backgroundColor = f.Heavy ? Felt.Red : harmful ? Design.Hex(0x98702b) : Felt.Good;
            float zone = 300 * (float)(f.Rules.Defend * f.CastSpeed / f.CastTime);
            window.style.left = 1100 - zone;
            window.style.width = zone;
            window.style.display = harmful ? DisplayStyle.Flex : DisplayStyle.None;
            move.text = $"{f.Battle.Intent.Name}    {f.UntilHit:0.0}s" + (harmful && f.UntilHit <= f.Rules.Defend ? "    Defend!" : "");
            Status(0, "player");
            Status(1, "enemy");
            row.Tick(dt);
            tint.style.opacity = f.Slowed && !ended ? 1 : 0;
        }

        void Status(int index, string side)
        {
            var f = Fight;
            string names = "", line = "";
            foreach (var s in f.Battle.Statuses(side))
            {
                names += s.Def.Id;
                line += (s.Def.Id == "evasive" ? "Smoke" : s.Def.Name) + " " + Math.Ceiling(f.Remaining(s)) + "s    ";
            }
            if (names != last[index] && !ended) { fx.Sync(side); last[index] = names; }
            if (index == 0)
            {
                if (f.Guard > 0) line += $"Guard {f.Guard:0.0}s    ";
                if (f.Shield > 0) line += $"Shield {f.Shield:0.0}s";
            }
            statuses[index].text = line.TrimEnd();
            statuses[index].style.display = line.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled || NoteBox.Busy) return;
            if (!ended && Keys.Pressed(Key.Escape)) Pause();
            if (paused) return;
            if (!ended)
            {
                bool slow = Mouse.current?.rightButton.isPressed == true || Keyboard.current?.spaceKey.isPressed == true;
                Fight.Advance(dt, slow);
                Anim.Speed = Fight.Slowed ? (float)Fight.Rules.Slow : 1;
                if (Fight.Slowed != slowing)
                {
                    slowing = Fight.Slowed;
                    Sfx.Play(slowing ? "whoosh" : "glint");
                }
                fx.Step(dt);
                Process();
                UpdateHud(dt);
            }
            else if (oldHp != Fight.Hero.Hp || oldEnemy != Fight.Enemy.Hp) UpdateHud(0);
        }

        VisualElement Sheet(string name, float height)
        {
            overlay = Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x0d1d1b, .62f), blocksClicks: true);
            var content = Felt.MakePatch(overlay, 360, 360 - height / 2, 560, height, 76, Felt.Patch.Menu()).Content;
            Fonts.Title(Ui.Text(content, 280, 47, name, 39, Felt.Text, false, .5f, .5f));
            return content;
        }

        void Pause()
        {
            if (ended) return;
            paused = !paused;
            Anim.Speed = paused ? 0 : 1;
            if (!paused) { overlay.RemoveFromHierarchy(); return; }
            var panel = Sheet("Paused", 360);
            Ui.Text(panel, 280, 107, "Click joined blocks to play them together.\nHold right mouse or Space to slow the fight.\nAt full speed, triples and Specials gain 15%.",
                20, Felt.Text, false, .5f, .5f, align: TextAnchor.MiddleCenter);
            Ui.Text(panel, 280, 189, Fight.Board ? "Line up the three icons, then click the Special." :
                "Drag up to store one block. Click a wrong one to discard it.", 18, Felt.TextDim, true, .5f, .5f);
            new UiButton(panel, 280, 246, "Resume", Pause, 330, 49);
            new UiButton(panel, 280, 308, "Leave fight", () => { Anim.Speed = 1; BlockMode.Menu(ClassId, Fight.Board); }, 244, 44, 19);
        }

        void Results()
        {
            var f = Fight;
            var panel = Sheet(f.Won ? "Victory" : "Defeat", 416);
            void Stat(int i, string label, string value)
            {
                Ui.Text(panel, 36, 90 + i * 27, label, 19, Felt.TextDim, false, 0, .5f);
                Ui.Text(panel, 523, 90 + i * 27, value, 19, Felt.Text, true, 1, .5f);
            }
            Stat(0, f.Hero.Name + "   /   " + f.Enemy.Def.Name, $"{f.Real:0.0}s     {f.Hero.Hp} HP");
            Stat(1, "Singles   /   Pairs   /   Triples", $"{f.Runs[1]}   /   {f.Runs[2]}   /   {f.Runs[3]}");
            Stat(2, "Specials   /   Pocketed   /   Discarded", $"{f.Specials}   /   {f.Stored}   /   {f.Discarded}");
            Stat(3, "Full row losses   /   Potions used", $"{f.Lost}   /   {3 - f.Potions}");
            Stat(4, "Slow motion", $"{100 * f.SlowTime / Math.Max(.001, f.Real):0}%");
            Stat(5, "Clean Defends", $"{f.Clean} of {f.Defends}");
            if (f.Enemy.Def.Boss) Stat(6, "Root Crush blocked", $"{f.Blocked} of {f.Crushes}");
            new UiButton(panel, 153, 302, "Again", () => GameRoot.I.Go(new BlockBattleScreen(ClassId, MonsterId, f.Board)), 230, 46);
            new UiButton(panel, 407, 302, "Other fight", () => BlockMode.Menu(ClassId, f.Board), 230, 46);
            new UiButton(panel, 153, 365, "Other class", () => BlockMode.Menu(null, f.Board), 230, 46);
            new UiButton(panel, 407, 365, "Back", () => GameRoot.I.Go(new TitleScreen()), 230, 46);
        }

        public override void Exit() => Anim.Speed = 1;
    }
}
