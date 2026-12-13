using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>After a fight: Victory with rewards counting up and the drops revealed one by one, or Defeated (ResultScene.ts).</summary>
    public class ResultScreen : GameScreen
    {
        /// <summary>How a drop is revealed: plain, by grade (Fine and up), or by Sigil.</summary>
        static readonly string[] RevealOrder = { "plain", "fine", "superior", "masterwork", "dawn", "dusk", "eclipse" };

        readonly BattleResult data;

        public ResultScreen(BattleResult data) => this.data = data;

        /// <summary>"Mossling" -> "the Mossling", "The Thornheart" -> "the Thornheart".</summary>
        static string The(string name) => name.StartsWith("the ", StringComparison.OrdinalIgnoreCase) ? $"the {name.Substring(4)}" : $"the {name}";

        static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        public override void Enter()
        {
            const float cx = Design.Width / 2;
            var player = Session.Player;
            var won = data.Outcome == "victory";
            // A boss's first kill: a bigger sheet, its name for the title.
            var first = won && data.Tower == null ? data.FirstKill : null;

            Backdrop.Rect(World, cx, Design.Height / 2, Design.Width, Design.Height, Design.Hex(won ? 0x1d2a1a : 0x2a1418), -32000);
            // Slow light rays behind the panel.
            var rays = Shapes.Create(World, cx, 170, -31000, "rays");
            var rayColor = Design.Hex(won ? 0xffe9a0 : 0xff6b6b, won ? 0.12f : 0.06f);
            for (int i = 0; i < 12; i++)
            {
                var a = i / 12f * Mathf.PI * 2;
                rays.Tri(rayColor, 0, 0, Mathf.Cos(a - 0.08f) * 900, Mathf.Sin(a - 0.08f) * 900, Mathf.Cos(a + 0.08f) * 900, Mathf.Sin(a + 0.08f) * 900);
            }
            Anim.Float(0, -360, 40, r => { if (rays != null) rays.transform.localRotation = Quaternion.Euler(0, 0, r); }, Ease.Linear, repeat: -1);

            // The panel is a paper sheet drawn in the world so effects (confetti, sparkles) can fly over it; the text
            // sits on top.
            var go = new GameObject("panel");
            go.transform.SetParent(World, false);
            // A loss with extra lines (DefeatGrow) grows the sheet downward; the title stays put.
            var grow = !won && data.Tower == null ? DefeatGrow() : 0;
            go.transform.position = Design.World(cx, Design.Height / 2 + grow / 2, 4);
            var panel = go.AddComponent<SpriteRenderer>();
            sheet = panel;
            panel.sprite = Felt.PatchSprite(first != null ? 860 : 720, (first != null ? 600 : 520) + grow, 77, Felt.Patch.Menu());
            panel.sortingOrder = SheetOrder;
            panel.color = new Color(1, 1, 1, 0);
            Anim.Float(0, 1, 0.3f, t =>
            {
                if (panel == null) return;
                var s = Mathf.LerpUnclamped(0.9f, 1, t);
                panel.transform.localScale = new Vector3(s, s, 1);
                panel.color = new Color(1, 1, 1, Mathf.Clamp01(t));
            }, Ease.BackOut);
            Root.AddToClassList(FeltPass.Class);

            var heading = first != null ? $"{Capitalize(The(first.Monster.Name).Substring(4))} defeated!" : won ? "Victory!" : "Defeated";
            var title = Ui.Text(Root, cx, first != null ? 116 : 170, heading, first != null ? 54 : 64, won ? Palette.TextGold : Palette.TextBad, false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(title);
            title.style.opacity = 0;
            title.style.scale = new Scale(Vector3.one * 2);
            Anim.Float(0, 1, 0.38f, t =>
            {
                var s = Mathf.LerpUnclamped(2, 1, t);
                title.style.scale = new Scale(new Vector3(s, s, 1));
                title.style.opacity = Mathf.Clamp01(t);
            }, Ease.BackOut, 0.1f);

            if (data.Tower != null)
            {
                TowerResult(cx, won);
                return;
            }
            if (won) WonCard(cx);
            else
            {
                GameRoot.I.Shake(0.3f, 8);
                DefeatCard(cx);
            }
        }

        /// <summary>
        /// Victory: XP and gold counting up, the drops, quest progress, the XP bar (a level-up gets its page next).
        /// A boss's first kill gets its own card: the boss on the left under a FIRST KILL stamp, the turns it took,
        /// and what the win opened (who to see and what waits there, or the road a guard kept shut).
        /// </summary>
        void WonCard(float cx)
        {
            var player = Session.Player;
            var rewards = data.Rewards;
            var first = data.FirstKill;
            // Behind the sheet (over the rays): it rains around the card, never over its words.
            Anim.After(0.25f, () => Fx.Confetti(World, BehindSheet));
            Sfx.Play("victory");

            // The column the rows sit in: the card's middle, or right of the boss on a first kill.
            var x = first != null ? 800f : cx;
            var dropsY = first != null ? 292f : 360f;
            if (first != null)
            {
                BossPortrait(first.Monster, 405, 360, 548);
                var turns = first.Seconds > 0 ? $"{Math.Round(first.Seconds)} s" : first.Turns == 1 ? "1 turn" : $"{first.Turns} turns";
                Ui.Text(Root, x, 180, $"Beaten in {turns}.", 24, ax: 0.5f, ay: 0.5f);
            }
            else Ui.Text(Root, cx, 240, $"You defeated {The(data.MonsterName)}.", 24, ax: 0.5f, ay: 0.5f);
            var rowY = first != null ? 228f : 288f;
            var xpText = Ui.Text(Root, x - 120, rowY, "+0 XP", 30, Palette.TextGood, true, 0.5f, 0.5f);
            var goldText = Ui.Text(Root, x + 120, rowY, "+0 gold", 30, Palette.TextGold, true, 0.5f, 0.5f);
            // With no drops the rows below move up into their place.
            var low = rewards.Items.Count > 0 ? 0 : first != null ? -70 : -64;
            DropReveal(x, dropsY, rewards.Items, data.Lost, first != null ? 460 : 680);
            var y = (first != null ? 392f : 456f) + low;
            var leveled = data.LevelsGained > 0;
            if (first != null)
            {
                // Keep the XP bar and a LEVEL UP under it clear of the button: the lines may move up into the gap under the drops.
                var others = data.Quests.Count(q => first.Quest == null || q.Quest != first.Quest);
                var over = y + OpenedHeight(first) + others * 28 + 30 - (leveled ? 530 : 558);
                y -= Mathf.Clamp(over, 0, 28);
            }
            var lines = new List<VisualElement>();
            if (first != null) y = Opened(first, x, y, lines);
            foreach (var q in data.Quests)
            {
                if (first?.Quest != null && q.Quest == first.Quest) continue;
                var done = q.Count >= q.Target;
                lines.Add(Ui.Text(Root, x, y, $"{q.Name}: {q.Goal} {q.Count}/{q.Target}{(done ? $"  ✔ Return to {q.TurnIn ?? "the quest giver"}" : "")}",
                    19, done ? Palette.TextGood : Palette.TextGold, done, 0.5f, 0.5f));
                if (done) Anim.After(1.1f, () => Sfx.Play("quest"));
                y += 28;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                line.style.opacity = 0;
                Anim.Float(0, 1, 0.3f, a => line.style.opacity = a, Ease.Linear, 1.1f + i * 0.15f);
            }
            CountUp(xpText, rewards.Xp, " XP", 0.4f);
            CountUp(goldText, rewards.Gold, " gold", 0.65f);

            // The XP bar fills from where it stood before the fight; a level-up fills it to the brim, then bursts.
            var before = data.Before ?? HeroBefore.Of(player);
            var barY = y + (first != null ? 30 : 28);
            var bar = new UiBar(Root, x - 190, barY, 380, 24, Palette.Xp, "XP ");
            bar.SetValue(before.Xp, before.XpNeeded, false);
            Anim.After(0.5f, () => bar.SetValue(leveled ? before.XpNeeded : player.Xp, leveled ? before.XpNeeded : player.XpNeeded));
            if (leveled)
            {
                Anim.After(1.2f, () =>
                {
                    if (page != 1) return;
                    Fx.LevelUpBurst(World, x, barY);
                    Sfx.Play("levelup");
                    GameRoot.I.Shake(0.2f, 8);
                    bar.SetValue(player.Xp, player.XpNeeded, false);
                    var banner = Ui.Text(Root, x, barY + 36, $"LEVEL UP!  Now level {player.Level}", 30, Palette.TextGood, true, 0.5f, 0.5f, stroke: true);
                    banner.style.scale = new Scale(Vector3.zero);
                    void Scale(float s) => banner.style.scale = new Scale(new Vector3(s, s, 1));
                    Anim.Float(0, 1.2f, 0.2f, Scale, Ease.BackOut)
                        .OnComplete(() => Anim.Float(1.2f, 1, 0.15f, Scale)
                            .OnComplete(() => Anim.Float(1, 1.06f, 0.5f, Scale, Ease.Linear, repeat: -1, yoyo: true)));
                });
            }

            // A level-up gets its own page (what grew, the stat points) before the room.
            var buttonY = first != null ? 616 : Mathf.Min(576, barY + (leveled ? 92 : 62));
            if (leveled) ContinueButton("Level up!", () => LevelPage(true), buttonY);
            else ContinueButton("Continue", ToRoom(data.Back), buttonY);
        }

        /// <summary>"Now open: ..." under a story boss's quest line (what the kill opened), or null.</summary>
        static string OpensText(FirstKill first) => first.Quest != null && first.Opens.Count > 0 ? $"Now open: {string.Join(", ", first.Opens)}." : null;

        /// <summary>Lines of the "opens" text at 17 px in 460 px (~7 px a letter).</summary>
        static int OpensLines(string text) => text == null ? 0 : Mathf.CeilToInt(text.Length * 7.4f / 460);

        /// <summary>How tall `Opened` draws.</summary>
        static float OpenedHeight(FirstKill first) => first.Quest == null ? 30 : 56 + 22 * OpensLines(OpensText(first));

        /// <summary>What a first kill opened, as lines from `y` (returns the y under them): the quest done, who to see and what turning it in opens, or the open road.</summary>
        float Opened(FirstKill first, float x, float y, List<VisualElement> lines)
        {
            if (first.Quest == null)
            {
                lines.Add(Ui.Text(Root, x, y, first.Road != null ? $"✔  The road to {first.Road} is open." : "✔  The way on is open.", 21, Palette.TextGood, true, 0.5f, 0.5f));
                Anim.After(1.1f, () => Sfx.Play("quest"));
                return y + 30;
            }
            lines.Add(Ui.Text(Root, x, y, $"✔  {first.Quest.Name}", 21, Palette.TextGood, true, 0.5f, 0.5f));
            Anim.After(1.1f, () => Sfx.Play("quest"));
            var where = first.GiverRoom != null ? $" in {first.GiverRoom}" : "";
            lines.Add(Ui.Text(Root, x, y + 30, $"Reward waiting: return to {first.Giver}{where}.", 19, Palette.Text, false, 0.5f, 0.5f));
            var opens = OpensText(first);
            if (opens != null) lines.Add(Ui.Text(Root, x, y + 46, opens, 17, Palette.TextDim, false, 0.5f, 0, wrap: 460, align: TextAnchor.UpperCenter));
            return y + OpenedHeight(first);
        }

        /// <summary>The beaten boss on the card's left, centred on `midY` (feet no lower than `floorY`), a FIRST KILL stamp slamming down on its feet.</summary>
        void BossPortrait(MonsterDef monster, float x, float midY, float floorY)
        {
            var y = midY;
            var key = Art.Pick(monster.Look?.Art);
            if (key != null && Art.Has(key))
            {
                var size = Art.Size(Art.Get(key));
                float h = 360, w = size.y > 0 ? h * size.x / size.y : h;
                if (w > 330) { h *= 330 / w; w = 330; }
                y = Mathf.Min(floorY, midY + h / 2);
                var pic = Ui.Image(Root, x, y, w, h, key, 0.5f, 1);
                pic.style.opacity = 0;
                Anim.Float(0, 1, 0.35f, a => pic.style.opacity = a, Ease.Linear, 0.15f);
            }

            var stamp = new VisualElement { pickingMode = PickingMode.Ignore };
            const float dx = 30, dy = -20;
            Ui.Place(stamp, x + dx, y + dy);
            Root.Add(stamp);
            Ui.Rect(stamp, -128, -34, 256, 68, new Color(1, 1, 1, 0.55f), 6, 5, Palette.TextBad);
            var word = Ui.Text(stamp, 0, 0, "FIRST KILL", 38, Palette.TextBad, true, 0.5f, 0.5f);
            Fonts.Title(word);
            stamp.style.rotate = new Rotate(-10);
            stamp.style.opacity = 0;
            const float at = 0.95f;
            Anim.Float(0, 1, 0.16f, t =>
            {
                var s = Mathf.Lerp(2.6f, 1, t);
                stamp.style.scale = new Scale(new Vector3(s, s, 1));
                stamp.style.opacity = Mathf.Clamp01(t * 2);
            }, Ease.QuadIn, at).OnComplete(() =>
            {
                if (page != 1) return;
                Sfx.Play("thud");
                GameRoot.I.Shake(0.25f, 10);
                Fx.Burst(World, x + dx, y + dy, "fx_star", 14, 60, 220, 0.6f, 0.6f, Palette.TextBad, true);
            });
        }

        /// <summary>
        /// Defeated, and why: its biggest hit on you, the hits of yours it resisted, its weak spots (icons, the words on
        /// hover, as on the battle's monster sheet), grit, then where he wakes and the gold it cost (already done and
        /// saved: Travel.DeathOf). One button, Wake up.
        /// </summary>
        void DefeatCard(float cx)
        {
            Ui.Text(Root, cx, 236, $"{Capitalize(The(data.MonsterName))} got the better of you.", 24, ax: 0.5f, ay: 0.5f);
            const float labelX = 548, valueX = 566;
            float y = 292;
            var shown = 0;
            // The weapon's element resisted: one line in words with its icon, and what it is weak to (LossHints).
            if (WeaponHint() is WeaponHint weapon)
            {
                string L(string e) => Db.Data.ElementLabels.TryGetValue(e, out var l) ? l : e;
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                Ui.Place(row, cx, 280, 0.5f, 0.5f);
                // Its weak spots, the hover as on the "Weak to" row (which this line stands in for).
                var weak = weapon.Weak.Select(e => ("el_" + e, L(e), $"Takes {JsMath.Str(-ResistOf(data.Monster, e))}% more from {L(e)}.")).ToList();
                if (weapon.WeakBlunt) weak.Add(("spot_blunt", "Blunt", $"Takes {JsMath.Str(data.Monster.WeakTo.Blunt.Value)}% more from Blunt skills."));
                if (weapon.WeakPoison) weak.Add(("spot_poison", "Poison", $"Poison hurts it {JsMath.Str(data.Monster.WeakTo.Poison.Value)}% more."));
                // More than two weak spots don't fit one line: they stay on the wrapping "Weak to" row below.
                if (!WeakOnLine(weapon)) weak.Clear();
                var does = weapon.Effect == "absorbed" ? "heal it" : weapon.Effect == "no effect" ? "do nothing to it" : "do less to it";
                row.Add(Token("el_" + weapon.Element, $"{L(weapon.Element)} weapon", $"Your weapon's {L(weapon.Element)} hits {does}."));
                row.Add(Word($"{L(weapon.Element)} weapon: {weapon.Effect}.", 21, Palette.TextBad, true, 2, weak.Count > 0 ? 14 : 0));
                if (weak.Count > 0) row.Add(Word("Weak to", 21, Palette.Text, false, 0, 8));
                for (int i = 0; i < weak.Count; i++)
                {
                    row.Add(Token(weak[i].Item1, $"Weak to {weak[i].Item2}", weak[i].Item3));
                    row.Add(Word(weak[i].Item2 + (i < weak.Count - 1 ? "," : ""), 21, Palette.Text, true, 2, 8));
                }
                Root.Add(row);
                // It fades in first, then the rows under it, one after another.
                row.style.opacity = 0;
                Anim.Float(0, 1, 0.25f, a => row.style.opacity = a, Ease.Linear, 0.35f + shown * 0.15f);
                shown++;
                y += LineStep;
            }
            // `wrap`: parts carry their width (userData, a float) and go on more lines rather than past `wrap` px.
            void Row(string label, List<VisualElement> parts, string note = null, float wrap = 0)
            {
                var name = Ui.Text(Root, labelX, y, label, 20, Palette.TextDim, false, 1, 0.5f);
                var fade = new List<VisualElement> { name };
                var lines = new List<List<VisualElement>> { new List<VisualElement>() };
                float used = 0;
                foreach (var p in parts)
                {
                    var w = wrap > 0 && p.userData is float pw ? pw : 0;
                    if (wrap > 0 && used > 0 && used + w > wrap)
                    {
                        lines.Add(new List<VisualElement>());
                        used = 0;
                    }
                    lines[lines.Count - 1].Add(p);
                    used += w;
                }
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i > 0) y += 36;
                    var row = new VisualElement();
                    Ui.Place(row, valueX, y, 0, 0.5f);
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    foreach (var p in lines[i]) row.Add(p);
                    Root.Add(row);
                    fade.Add(row);
                }
                if (note != null)
                {
                    fade.Add(Ui.Text(Root, valueX, y + 18, note, 16, Palette.TextDim, false, 0, 0, wrap: 410));
                    y += 4 + 19 * Mathf.CeilToInt(note.Length * 6.8f / 410);   // ~6.6 px a letter at 16 px
                }
                foreach (var e in fade)
                {
                    e.style.opacity = 0;
                    var at = 0.35f + shown * 0.15f;
                    Anim.Float(0, 1, 0.25f, a => e.style.opacity = a, Ease.Linear, at);
                }
                shown++;
                y += 44;
            }
            var recap = data.Recap;
            if (recap != null && recap.BiggestHit > 0)
            {
                var parts = new List<VisualElement> { Word(JsMath.Str(recap.BiggestHit), 28, Palette.TextBad, true), Word(recap.BiggestMove ?? "", 20, Palette.Text, false, 10) };
                if (recap.BiggestCrit) parts.Add(Word("critical", 16, Palette.TextDim, false, 8));
                // Its signature move: the trait says how to meet it ("Defend on the beat!").
                var trait = data.Monster?.Trait;
                var named = recap.BiggestMove != null && trait != null && trait.IndexOf(recap.BiggestMove, StringComparison.OrdinalIgnoreCase) >= 0;
                Row("Biggest hit", parts, named ? trait : null);
            }
            if (recap != null && recap.Resisted.Count > 0)
            {
                var parts = new List<VisualElement>();
                foreach (var kv in recap.Resisted.OrderByDescending(kv => kv.Value))
                {
                    var label = Db.Data.ElementLabels[kv.Key];
                    var r = ResistOf(data.Monster, kv.Key);
                    var icon = Token("el_" + kv.Key, r > 100 ? $"Absorbs {label}" : r >= 100 ? $"Immune to {label}" : $"Resists {label}",
                        $"{kv.Value} of your {recap.Hits} hits were {label}" + (r > 100 ? ": they healed it." : r >= 100 ? ": they did nothing." : $", {JsMath.Str(r)}% weaker."));
                    parts.Add(icon);
                    parts.Add(Word($"×{kv.Value}", 18, Palette.Text, true, 2, 10));
                }
                Row("Resisted", parts);
            }
            // The weapon line above already names its weak spots.
            if (data.Monster != null && !WeakOnLine(WeaponHint()))
            {
                var spots = WeakSpots(data.Monster);
                Row("Weak to", spots.Count > 0 ? spots : new List<VisualElement> { Word("nothing", 20, Palette.TextDim, false) }, wrap: 410);
            }
            if (data.Grit is double grit && grit > 0)
            {
                var max = grit >= Db.B.Grit.Max ? " (max)" : "";
                Row("Grit", new List<VisualElement> { Word($"+{Math.Round(grit * 100)}% damage against it next time{max}", 20, Palette.TextGood, false) });
            }
            // A short card (few rows): the last lines follow the rows up and the sheet ends that much sooner, so no empty
            // band is left above them (the old rule kept them at 486 whatever the rows above).
            var lift = Mathf.Max(0, 486 - (y + 4));
            // Unspent stat points: one line, over where you go.
            if (RoomScreen.PointsHint(Session.Player) is string hint)
            {
                var pointsY = Mathf.Max(486 - lift, y + 4);
                var line = Ui.Text(Root, cx, pointsY, hint, 20, Palette.TextGold, true, 0.5f, 0.5f);
                line.style.opacity = 0;
                Anim.Float(0, 1, 0.25f, a => line.style.opacity = a, Ease.Linear, 0.35f + shown * 0.15f);
                y = pointsY + LineStep - 4;
            }
            var wake = ToRoom(RoomArrival.Spawn(data.Wake.RoomId, (float)data.Wake.X, (float)data.Wake.Y, woke: true));
            var lineY = Mathf.Max(486 - lift, y + 4);
            // A tall card (a wrapped weak row): the button steps down rather than crowd the line.
            var buttonY = Mathf.Max(Mathf.Min(570 + DefeatGrow() - lift, lineY + 56), lineY + 46);
            if (lift > 0 && sheet != null)
            {
                var grow = DefeatGrow();
                sheet.sprite = Felt.PatchSprite(720, 520 + grow - lift, 77, Felt.Patch.Menu());
                sheet.transform.position = Design.World(cx, Design.Height / 2 + (grow - lift) / 2, 4);
            }
            Ui.Text(Root, cx, lineY, WakeLine(Db.Room(data.Wake.RoomId).Name, data.Fire, data.GoldLost, Palette.TextBad), 21, Palette.TextDim, false, 0.5f, 0.5f);
            var button = WakeButton(Root, cx, buttonY, wake, 0.7f);
            button.style.opacity = 0;
            Anim.Float(0, 1, 0.3f, a => button.style.opacity = a, Ease.Linear, 0.7f);
        }

        /// <summary>The loss card's one button, Wake up: E / Space / Enter (after `delay` s), and Esc.</summary>
        public static UiButton WakeButton(VisualElement root, float x, float y, Action run, float delay = 0)
        {
            var button = UiKeys.Confirm(new UiButton(root, x, y, "Wake up", run, 280, 56), delay);
            UiKeys.Cancel(button, false);
            return button;
        }

        /// <summary>
        /// The loss card's last line: where he wakes, and the gold it took (no gold words when none), those words in
        /// `cost`'s colour when given (the card's red, as "Defeated").
        /// </summary>
        public static string WakeLine(string roomName, bool fire, double goldLost, Color? cost = null)
        {
            var where = fire ? $"You wake by the fire at {roomName}." : $"You wake in {roomName}.";
            if (goldLost <= 0) return where;
            var lost = $"Lost {JsMath.Str(goldLost)} g.";
            return $"{where} {(cost is Color c ? Ui.Colored(lost, c) : lost)}";
        }

        /// <summary>The paper sheet's sorting order; confetti falls just under it, over the rays (-31000).</summary>
        const int SheetOrder = -30000, BehindSheet = SheetOrder - 500;

        /// <summary>The paper sheet (a short loss card makes it shorter once its rows are laid out).</summary>
        SpriteRenderer sheet;

        /// <summary>The height of one extra line on the loss card.</summary>
        const float LineStep = 34;

        /// <summary>How much taller the loss card's sheet is for its extra lines (unspent stat points).</summary>
        // (A weapon line that names the weak spots takes the "Weak to" row's place, so only a line without them needs room.)
        float DefeatGrow()
        {
            var weapon = WeaponHint();
            return (RoomScreen.PointsHint(Session.Player) != null ? LineStep : 0) + (weapon != null && !WeakOnLine(weapon) ? LineStep : 0);
        }

        /// <summary>The weapon line names the weak spots when there are at most two (more go on the wrapping "Weak to" row).</summary>
        static bool WeakOnLine(WeaponHint w) => w != null && w.Weak.Count + (w.WeakBlunt ? 1 : 0) + (w.WeakPoison ? 1 : 0) <= 2;

        /// <summary>The weapon in hand's element resisted (LossHints), or null.</summary>
        WeaponHint WeaponHint() => LossHints.Weapon(data.Monster, Session.Player?.WeaponElement, Db.Data.Elements);

        static Label Word(string text, float size, Color color, bool bold, float marginLeft = 0, float marginRight = 0)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.marginLeft = marginLeft;
            l.style.marginRight = marginRight;
            l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }

        static VisualElement Token(string icon, string title, string body)
        {
            var t = Felt.Icon(null, 0, 0, 30, icon);
            t.style.position = Position.Relative;
            t.style.marginRight = 4;
            t.pickingMode = PickingMode.Position;
            Tooltip.Attach(t, title, body);
            return t;
        }

        static double ResistOf(MonsterDef m, string element)
        {
            var resists = m?.Resists;
            double R(string e) => resists != null && resists.TryGetValue(e, out var v) ? v : 0;
            return R(element) + R("all");
        }

        /// <summary>
        /// The monster's weak spots (the battle sheet's "Weak" icons), each its icon and name, the details on hover:
        /// elements, then Blunt and Poison. Each pair carries its rough width (userData) so the row can wrap between pairs.
        /// </summary>
        static List<VisualElement> WeakSpots(MonsterDef m)
        {
            var parts = new List<VisualElement>();
            void Spot(string icon, string name, string title, string body)
            {
                var pair = new VisualElement { pickingMode = PickingMode.Ignore };
                pair.style.flexDirection = FlexDirection.Row;
                pair.style.alignItems = Align.Center;
                pair.style.flexShrink = 0;
                pair.Add(Token(icon, title, body));
                pair.Add(Word(name, 19, Palette.Text, false, 2, 16));
                // Icon 30 + 4, the name (~10.5 px a letter at 19 px, on the safe side), its margins.
                pair.userData = 34f + name.Length * 10.5f + 18;
                parts.Add(pair);
            }
            foreach (var e in Db.Data.Elements.Where(e => ResistOf(m, e) <= -25))
            {
                var label = Db.Data.ElementLabels[e];
                Spot("el_" + e, label, $"Weak to {label}", $"Takes {JsMath.Str(-ResistOf(m, e))}% more from {label}.");
            }
            if (m.WeakTo?.Blunt > 0) Spot("spot_blunt", "Blunt", "Weak to Blunt", $"Takes {JsMath.Str(m.WeakTo.Blunt.Value)}% more from Blunt skills.");
            if (m.WeakTo?.Poison > 0) Spot("spot_poison", "Poison", "Weak to Poison", $"Poison hurts it {JsMath.Str(m.WeakTo.Poison.Value)}% more.");
            return parts;
        }

        /// <summary>1: the fight's rewards. 2: the level-up page.</summary>
        int page = 1;

        /// <summary>The points placed on the level-up page, last on top: Undo takes them back free while it is up.</summary>
        readonly List<string> placedHere = new List<string>();

        /// <summary>
        /// The level-up page (LevelUpPage, shared with a hand-in's cards), with its fanfare when `intro` (the first time;
        /// placing a point redraws it without), then Continue.
        /// </summary>
        void LevelPage(bool intro)
        {
            page = 2;
            Root.Clear();
            var title = LevelUpPage.Draw(Root, Session.Player, data.Before, PlacePoint, placedHere.Count > 0 ? UndoPoint : (Action)null);
            if (intro)
            {
                LevelUpPage.TitleIntro(title);
                Fx.LevelUpBurst(World, LevelUpPage.HeroX, LevelUpPage.HeroY);
                Fx.Confetti(World);
                Sfx.Play("levelup");
            }
            ContinueButton("Continue", ToRoom(data.Back), 578, intro ? 0.5f : 0);
        }

        void PlacePoint(string stat)
        {
            var player = Session.Player;
            if (!player.SpendStatPoint(stat)) return;
            placedHere.Add(stat);
            Saves.Save(player);
            Sfx.Menu("equip");
            LevelPage(false);
        }

        void UndoPoint()
        {
            if (placedHere.Count == 0) return;
            var player = Session.Player;
            var stat = placedHere[placedHere.Count - 1];
            placedHere.RemoveAt(placedHere.Count - 1);
            if (player.RefundStatPoint(stat)) Saves.Save(player);
            LevelPage(false);
        }

        /// <summary>Leave for a room (once).</summary>
        Action ToRoom(RoomArrival back)
        {
            var gone = false;
            return () =>
            {
                if (gone) return;
                gone = true;
                GameRoot.I.Go(new RoomScreen(back));
            };
        }

        class Card
        {
            public ItemDef Def;
            public ItemGrant G;
            public int Qty;
            public bool IsLost;
            public ItemUi.GradeData Info;
            public string Tier;
        }

        /// <summary>
        /// The drops as cards (icon and name in its grade or Sigil color) that pop in one by one, best last.
        /// Plain drops just pop; Superior and Masterwork glow first; Sigils get a long charge-up and their fanfare
        /// (timings in `BALANCE.dropReveal`). Loot that didn't fit the bag is greyed out.
        /// </summary>
        void DropReveal(float cx, float y, List<ItemGrant> items, List<ItemGrant> lost, float width = 680)
        {
            var r = Db.B.DropReveal;
            float Ms(string key) => (float)(r.TryGetValue(key, out var v) ? v : 0) / 1000f;
            // Gear one card each; stacking items (potions, materials) as one card "x2".
            var shown = new List<Card>();
            foreach (var g in items)
            {
                var isLost = lost.Contains(g);
                var def = Db.Item(g.ItemId);
                var same = def.IsGear ? null : shown.Find(e => e.G.ItemId == g.ItemId && e.IsLost == isLost);
                if (same != null) same.Qty++;
                else shown.Add(new Card { G = g, Qty = 1, IsLost = isLost, Def = def });
            }
            if (shown.Count == 0) return;
            foreach (var c in shown)
            {
                c.Info = ItemUi.GradeInfo(c.Def, c.G.Traits());
                c.Tier = c.IsLost ? "plain" : c.Info.Sigil ?? (c.Def.IsGear && c.Info.Tier != "standard" && c.Info.Tier != "fair" ? c.Info.Tier : "plain");
            }
            var cards = shown.OrderBy(c => Array.IndexOf(RevealOrder, c.Tier)).ToList();

            const float step = 128;
            var scale = Mathf.Min(1, width / (cards.Count * step));
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, cx, y);
            row.style.scale = new Scale(new Vector3(scale, scale, 1));
            row.style.transformOrigin = new TransformOrigin(0, 0);
            Root.Add(row);
            var at = Ms("start");
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                var x = (i - (cards.Count - 1) / 2f) * step;
                var card = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(card, x, 0);
                card.style.scale = new Scale(Vector3.zero);
                row.Add(card);
                Ui.Rect(card, -32, -42, 64, 64, new Color(0, 0, 0, 0.35f), 8, 3, c.IsLost ? Design.Hex(0x555555) : c.Info.Frame);
                var icon = ItemUi.DrawItemIcon(card, 0, -10, 52, c.Def);
                var name = $"{ItemUi.ItemName(c.Def, c.G.Traits())}{(c.Qty > 1 ? $" x{c.Qty}" : "")}";
                var labelColor = c.IsLost ? Palette.TextDim : c.Info.Sigil != null ? c.Info.NameColor : c.Info.Tier == "standard" && c.Def.IsGear ? Palette.Text : c.Info.TextColor;
                var label = Ui.Text(card, 0, 34, name, 15, labelColor, c.Tier != "plain", 0.5f, 0, 124, align: TextAnchor.UpperCenter);
                // "Fine 52%" / "Sigil of Dusk" under gear names.
                if (c.Def.IsGear)
                {
                    var sub = c.Info.Sigil != null ? Items.SigilNames[c.Info.Sigil] : ItemUi.IsNamed(c.Def) ? ItemUi.OneOfAKind : ItemUi.GradeLabel(c.Info);
                    var subLabel = Ui.Text(card, 0, 54, sub, 15, Palette.TextDim, ax: 0.5f);
                    label.RegisterCallback<GeometryChangedEvent>(_ => subLabel.style.top = 36 + label.layout.height);
                }
                if (c.IsLost) Ui.Text(card, 0, -10, "Bag full", 15, Palette.TextBad, true, 0.5f, 0.5f);
                if (c.Info.Sigil != null && !c.IsLost) ItemUi.AnimateSigilIcon(icon, c.Info.Sigil, 52);

                // Where the card sits on screen (for effects in the world).
                var screenX = cx + x * scale;
                var screenY = y - 10 * scale;
                var windup = Ms(c.Tier);
                var pop = at + windup;
                if (windup > 0) Anim.After(at, () => { if (page == 1) WindUp(screenX, screenY, c.Tier, windup); });
                Anim.After(pop, () => { if (page == 1) PopCard(card, screenX, screenY, c.Tier, c.Info.Frame, label); });
                at = pop + Ms("gap");
            }
        }

        static bool IsSigil(string tier) => tier == "dawn" || tier == "dusk" || tier == "eclipse";

        /// <summary>The build-up before a good drop: a glow (Superior, Masterwork) or a shaking charge in the Sigil's color.</summary>
        void WindUp(float x, float y, string tier, float seconds)
        {
            var sigil = IsSigil(tier);
            var color = sigil ? ItemUi.SigilColors[tier].Color : ItemUi.GradeColors[tier == "masterwork" ? "masterwork" : "superior"].Color;
            Sfx.Play("charge");
            _ = Fx.ChargeUp(World, x, y, ToHex(color), seconds * 1000);
            if (!sigil) return;
            // Heavier tiers rumble harder as they charge.
            GameRoot.I.Shake(seconds, (tier == "eclipse" ? 0.006f : tier == "dusk" ? 0.004f : 0.002f) * Design.Width);
            if (seconds > 0.7f) Anim.After(seconds / 2, () => Sfx.Play("charge"));
        }

        static long ToHex(Color c) => ((long)Mathf.RoundToInt(c.r * 255) << 16) | ((long)Mathf.RoundToInt(c.g * 255) << 8) | (long)Mathf.RoundToInt(c.b * 255);

        void PopCard(VisualElement card, float x, float y, string tier, Color color, Label label)
        {
            var big = tier != "plain" && tier != "fine";
            var peak = big ? 1.3f : 1.12f;
            void Scale(float s) => card.style.scale = new Scale(new Vector3(s, s, 1));
            Anim.Float(0, peak, big ? 0.2f : 0.14f, Scale, Ease.BackOut).OnComplete(() => Anim.Float(peak, 1, 0.14f, Scale));
            if (tier == "plain")
            {
                Sfx.Play("click");
                return;
            }
            if (tier == "fine" || tier == "superior" || tier == "masterwork")
            {
                Sfx.Play(tier == "fine" ? "coin" : "rare");
                var master = tier == "masterwork";
                Fx.Burst(World, x, y, "fx_star", master ? 36 : tier == "superior" ? 20 : 10, 60, master ? 320 : 200, master ? 1 : 0.7f, master ? 1 : 0.7f, color, true);
                if (master) GameRoot.I.Flash(0.25f, new Color(1, 230 / 255f, 140 / 255f));
                return;
            }
            SigilFanfare(label, x, y + 44, tier);
        }

        /// <summary>Burst in the Sigil's color over its name; the best tier also gets a sound, a flash and a banner.</summary>
        void SigilFanfare(Label text, float x, float y, string tier)
        {
            var eclipse = tier == "eclipse";
            Sfx.Play(eclipse ? "eclipse" : "sigil");
            var colors = ItemUi.SigilColors[tier];
            var color = ToHex(colors.Color);
            var big = tier != "dawn";
            Fx.Shockwave(World, x, y, color, big ? 2.4f : 1.6f, 0.35f);
            Fx.Burst(World, x, y, "fx_star", eclipse ? 60 : big ? 36 : 24, 80, eclipse ? 420 : 280, big ? 1.1f : 0.8f, eclipse ? 1.4f : 1, colors.Color, true);
            Anim.Float(1, 0.35f, 0.14f, a => text.style.opacity = a, Ease.Linear, repeat: 3, yoyo: true);
            GameRoot.I.Flash(eclipse ? 0.6f : 0.3f, colors.Color);
            if (eclipse) GameRoot.I.Shake(0.4f, 10);
            var banner = Ui.Text(Root, Design.Width / 2, 62, $"{Items.SigilNames[tier].ToUpperInvariant()}!", eclipse ? 46 : 36, colors.TextColor, true, 0.5f, 0.5f, stroke: true);
            banner.AddToClassList(FeltPass.Keep);
            banner.style.scale = new Scale(Vector3.zero);
            void Scale(float s) => banner.style.scale = new Scale(new Vector3(s, s, 1));
            Anim.Float(0, 1.25f, 0.22f, Scale, Ease.BackOut)
                .OnComplete(() => Anim.Float(1.25f, 1, 0.16f, Scale)
                    .OnComplete(() => Anim.Float(1, 0, 0.5f, a => banner.style.opacity = a, Ease.Linear, eclipse ? 2.2f : 1.6f)));
        }

        static void CountUp(Label text, double to, string suffix, float delay)
        {
            Anim.Float(0, (float)to, 0.5f, v => text.text = $"+{Math.Round(v)}{suffix}", Ease.CubicOut, delay).OnComplete(() =>
            {
                text.text = $"+{JsMath.Str(to)}{suffix}";
                if (to > 0) Sfx.Play("coin");
                Anim.Float(1, 1.25f, 0.09f, s => text.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true);
            });
        }

        /// <summary>A tower floor's result: marks and items on a first clear, the twists again on a loss; Next floor / Retry and Back.</summary>
        void TowerResult(float cx, bool won)
        {
            var t = data.Tower;
            var player = Session.Player;
            if (won)
            {
                // Behind the sheet, as on the Victory card: it rains around the card, never over its words.
                Anim.After(0.25f, () => Fx.Confetti(World, BehindSheet));
                Sfx.Play("victory");
                Ui.Text(Root, cx, 240, $"Floor {t.Floor} cleared!", 28, Palette.Text, true, 0.5f, 0.5f);
                // Gear on a first clear: the Sigil piece and the milestone's named piece, revealed like drops.
                var reveal = new List<ItemGrant>();
                if (t.Clear != null)
                {
                    var anchors = t.Clear.Anchors ?? 0;
                    // The marks, and the milestone's Anchor Stones beside them (like XP and gold on the Victory card).
                    var marks = Ui.Text(Root, anchors > 0 ? cx - 150 : cx, 290, "+0 marks", 30, Palette.TextGold, true, 0.5f, 0.5f);
                    CountUp(marks, t.Clear.Marks, " marks", 0.4f);
                    if (anchors > 0)
                    {
                        var stones = Ui.Text(Root, cx + 170, 290, "+0", 30, Palette.TextGood, true, 0.5f, 0.5f);
                        CountUp(stones, anchors, $" {Db.Item(Rework.AnchorStone).Name}{(anchors == 1 ? "" : "s")}", 0.6f);
                    }
                    reveal.AddRange(t.Clear.Items.Where(g => Db.Item(g.ItemId).IsGear));
                    if (t.Clear.Prize != null) reveal.Add(new ItemGrant { ItemId = t.Clear.Prize });
                    if (reveal.Count > 0) DropReveal(cx, 360, reveal, data.Lost);
                }
                else Ui.Text(Root, cx, 290, "Practice run: this floor paid out on its first clear.", 20, Palette.TextDim, false, 0.5f, 0.5f);
                var hasGear = reveal.Count > 0;
                var statsY = hasGear ? 470 : 400;
                Ui.Text(Root, cx, statsY, $"Marks: {player.Data.Tower.Marks}   ·   Best floor: {player.Data.Tower.Best} / {Tower.LastFloor}", 19, Palette.TextDim, false, 0.5f, 0.5f);
                // A named piece that did not fit the bag stays with the Warden (the Spire panel hands it over when there is room).
                var held = t.Clear?.Lost.Select(g => Db.Item(g.ItemId)).FirstOrDefault(ItemUi.IsNamed);
                if (held != null) Ui.Text(Root, cx, hasGear ? statsY + 34 : 345, $"Bag full: the Warden keeps your {held.Name}.", 19, Palette.TextBad, true, 0.5f, 0.5f);
                if (t.Next is int next) TowerButtons("Next floor", () => TowerPanel.StartFloor(player, next), 560);
                else ContinueButton("Back", ToRoom(data.Back), 560);
            }
            else
            {
                GameRoot.I.Shake(0.3f, 8);
                var lines = new List<string> { $"{Capitalize(The(data.MonsterName))} got the better of you on floor {t.Floor}.", "" };
                lines.AddRange(t.Twists.Select(Db.Twist).Select(tw => $"{tw.Name}: {tw.Text}"));
                lines.Add("");
                lines.Add("Your HP is back where it was. Change skills or gear, or go again.");
                Ui.Text(Root, cx, 340, string.Join("\n", lines), 22, ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter, wrap: 640);
                TowerButtons("Retry", () => TowerPanel.StartFloor(player, t.Floor), 540);
            }
        }

        /// <summary>Two buttons: `main` (also Space or Enter) and Back to the room.</summary>
        void TowerButtons(string label, Action main, float y)
        {
            var gone = false;
            Action Once(Action a) => () =>
            {
                if (gone) return;
                gone = true;
                a();
            };
            var a1 = UiKeys.Confirm(new UiButton(Root, Design.Width / 2 - 160, y, label, Once(main), 280, 64), 0.7f);
            var a2 = UiKeys.Cancel(new UiButton(Root, Design.Width / 2 + 160, y, "Back", Once(() => GameRoot.I.Go(new RoomScreen(data.Back))), 280, 64));
            foreach (var b in new[] { a1, a2 })
            {
                b.style.opacity = 0;
                Anim.Float(0, 1, 0.3f, a => b.style.opacity = a, Ease.Linear, 0.7f);
            }
        }

        /// <summary>The button at the bottom (also E, Space or Enter, `delay` s in).</summary>
        void ContinueButton(string label, Action run, float y, float delay = 0.7f)
        {
            var btn = UiKeys.Confirm(new UiButton(Root, Design.Width / 2, y, label, run, 280, 56), delay);
            if (delay <= 0) return;
            btn.style.opacity = 0;
            Anim.Float(0, 1, 0.3f, a => btn.style.opacity = a, Ease.Linear, delay);
        }

        /// <summary>
        /// Keys: the page's buttons are UiKeys bindings (Continue and the like on E / Space / Enter once they show, Wake up
        /// and Back on Esc; on the level page 1-4 place a point and Backspace undoes one).
        /// </summary>
        public override void Tick(float dt)
        {
            if (InputEnabled) UiKeys.Handle();
        }
    }
}
