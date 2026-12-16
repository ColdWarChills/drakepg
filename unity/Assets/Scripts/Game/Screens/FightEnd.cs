using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The end of a fight on a map (not a Spire floor), shared by the turn-based BattleScreen and the block fight: the
    /// play record's line, the rewards, the guard, quest and hunt counts (FightPay.Win), the death rule, the save, and
    /// what comes next (the Victory card, the pay-out slip, the defeat card or the room).
    /// </summary>
    public static class FightEnd
    {
        /// <summary>
        /// Floor victories pay once here. A level up also restores the hero as on the map.
        /// Otherwise entry vitals come back, even after a defeat or retreat.
        /// </summary>
        public static void Tower(Battle battle, BattleSetup back, MonsterDef monster, IRng rng)
        {
            var player = battle.Player;
            var won = battle.State == "victory";
            PlayLog.Cause("tower");
            var hunt = won ? SpireHunt.Win(player, back.TowerFloor, rng) : null;
            var clear = hunt?.Clear;
            PlayLog.FightEnd(PlayLog.Result(battle.State), player, battle.Turn, hunt?.Xp ?? 0, hunt?.Gold ?? 0, clear?.Items.Select(i => i.ItemId));
            Books.FightOver(player, battle.State);
            if (hunt == null || hunt.StartLevel == player.Level)
            {
                player.Data.Hp = back.EntryHp;
                player.Data.Mp = back.EntryMp;
                player.ClampVitals();
            }
            Saves.Save(player);
            var arrival = RoomArrival.Battle(back.RoomId, won ? "victory" : "fled", back.X, back.Y);
            if (battle.State == "fled")
            {
                GameRoot.I.Go(new RoomScreen(arrival));
                return;
            }
            GameRoot.I.Go(new ResultScreen(new BattleResult
            {
                SpellGains = battle.Spells?.Result,
                SpellBooks = battle.Spells?.Gains.ToList() ?? new List<SpellGain>(),
                Outcome = won ? "victory" : "defeat", MonsterName = monster.Name, Rewards = new Rewards(), Lost = clear?.Lost ?? new List<ItemGrant>(), Back = arrival,
                Tower = new TowerOutcome { Floor = back.TowerFloor, Hunt = hunt, Twists = monster.Tower.Twists },
            }));
        }

        /// <summary>
        /// The battle has ended (State victory, defeat, fled or escaped). `monster` is the one the fight was started with
        /// (an Elite's or a Heroic's copy). `blocks`: a block fight, whose first kill counts seconds (its win moves the level
        /// books on like any other: a level book can give a block, Rules/BlockBooks.cs). `payOut` shows an everyday win's slip.
        /// </summary>
        public static void Finish(Battle battle, BattleSetup back, MonsterDef monster, bool blocks, Action<BattleResult> payOut, double seconds = 0)
        {
            var player = battle.Player;
            var monsterName = monster.Name;
            var backTo = RoomArrival.Battle(back.RoomId, "victory", back.X, back.Y);
            // Before the rewards land and HP is restored.
            var won = battle.State == "victory" ? battle.Rewards : null;
            // A loss: where he wakes and the gold it takes (Travel.DeathOf), worked out before the record's line, done after it.
            var death = battle.State == "defeat" ? Travel.DeathOf(player, back.RoomId, monster.Id) : null;
            PlayLog.FightEnd(PlayLog.Result(battle.State), player, battle.Turn, won?.Xp ?? 0, won?.Gold ?? 0, won?.Items.Select(i => i.ItemId), death);
            PlayLog.Cause("fight");
            // A win brings the next level skill's book closer (Books.cs; saved with the fight's rewards below).
            Books.FightOver(player, battle.State);

            switch (battle.State)
            {
                case "victory":
                {
                    var before = HeroBefore.Of(player);
                    var levelBefore = before.Level;
                    var win = FightPay.Win(player, battle.Rewards, back.RoomId, monster);
                    var rewards = win.Rewards;
                    var firstKill = FirstKill.Of(monster, battle.Turn, win.Kills, win.GuardBeaten, back.RoomId);
                    if (firstKill != null && blocks) firstKill.Seconds = seconds;
                    var quests = win.Kills
                        .Select(q => new QuestTick { Name = q.Quest.Name, Goal = q.Quest.Goal, Count = q.Count, Target = q.Target, TurnIn = Quests.GiverName(q.Quest), Quest = q.Quest }).ToList();
                    // Guild hunts: kills counted, and gather items picked up this fight.
                    string HuntName(int rank) => $"Hunt ({Guild.RankId(rank)})";
                    foreach (var u in win.Hunts)
                        quests.Add(new QuestTick { Name = HuntName(u.Hunt.Rank), Goal = Guild.Goal(u.Hunt), Count = u.Count, Target = u.Target, TurnIn = "a Guild Clerk" });
                    foreach (var (h, count) in win.Gathered)
                        quests.Add(new QuestTick { Name = HuntName(h.Rank), Goal = Guild.Goal(h), Count = count, Target = h.Count, TurnIn = "a Guild Clerk" });
                    if (Db.B.RestoreAfterBattle) player.RestoreFull();
                    Saves.Save(player);
                    // A block fight uses none of the class's level skills: a level-up names no new one.
                    var newSkills = blocks ? new List<string>() : player.SkillsLearnedSince(levelBefore).Select(s => s.Name).ToList();
                    var result = new BattleResult
                    {
                        SpellGains = battle.Spells?.Result,
                        SpellBooks = battle.Spells?.Gains.ToList() ?? new List<SpellGain>(),
                        Outcome = "victory", MonsterName = monsterName, Rewards = rewards, Lost = win.Lost, LevelsGained = win.LevelsGained, NewSkills = newSkills,
                        Quests = quests, Back = backTo, Before = before, FirstKill = firstKill,
                    };
                    // An everyday win pays out right here; a boss, a level-up or gear gets the Victory card.
                    var big = monster.Boss || win.LevelsGained > 0 || win.Lost.Count > 0
                        || rewards.Items.Any(i => Db.Item(i.ItemId).IsGear || Db.Item(i.ItemId).Type == "book");
                    // After an Elite or a story boss in a block fight: the pick of three first (Game/Ui/BookPick.cs).
                    // A story boss gives one on its first defeat only (the kill that finished its quest: firstKill.Quest).
                    BookPick.After(player, monster, back.RoomId, blocks, firstKill?.Quest != null, () =>
                    {
                        if (big || payOut == null) GameRoot.I.Go(new ResultScreen(result));
                        else payOut(result);
                    });
                    break;
                }
                case "defeat":
                {
                    // He wakes by the nearest campfire he has found, rested, a share of his gold gone; saved before the
                    // card shows, so leaving the game on it changes nothing.
                    Travel.ApplyDeath(player, death);
                    Saves.Save(player);
                    GameRoot.I.Go(new ResultScreen(new BattleResult
                    {
                        Outcome = "defeat", MonsterName = monsterName, Wake = death.Location, Fire = death.Fire, GoldLost = death.GoldLost,
                        Grit = monster.Boss ? battle.Grit : (double?)null,
                        Recap = battle.Recap, Monster = battle.Enemy.Def,
                    }));
                    break;
                }
                case "fled":
                    Saves.Save(player);
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Battle(back.RoomId, "fled", back.X, back.Y)));
                    break;
                case "escaped":
                    Saves.Save(player);
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Battle(back.RoomId, "escaped", back.X, back.Y)));
                    break;
            }
        }
    }

    /// <summary>
    /// An everyday win pays out on the battlefield: a slip of paper at the bottom counts up the XP and gold and fills the
    /// XP bar, small loot hops over from where the monster fell, hunt and quest counters tick; then it is straight back
    /// to the room. (Level-ups, gear and bosses get the Victory card: ResultScreen.) The screen calls Tick every frame so
    /// Space, Enter or E skip the wait; a click anywhere does too.
    /// </summary>
    public sealed class PayoutSlip
    {
        Action leave;
        float leaveFrom;

        /// <summary>Space, Enter or E (talk) leave once the slip has been up a moment.</summary>
        public void Tick()
        {
            if (leave != null && Time.time >= leaveFrom
                && (Keys.Pressed(Key.Space) || Keys.Pressed(Key.Enter) || Controls.Pressed("talk"))) leave();
        }

        /// <param name="lootFrom">Where small loot hops from (design px): the fallen monster.</param>
        public static PayoutSlip Show(VisualElement root, Player player, BattleResult r, Vector2 lootFrom)
        {
            var slip = new PayoutSlip();
            // Stacking loot (potions, hunt items) as one icon each, "x2".
            var stacks = new List<(ItemDef def, int qty)>();
            foreach (var g in r.Rewards.Items)
            {
                var at = stacks.FindIndex(s => s.def.Id == g.ItemId);
                if (at >= 0) stacks[at] = (stacks[at].def, stacks[at].qty + 1);
                else stacks.Add((Db.Item(g.ItemId), 1));
            }
            const float w = 520;
            // The books this win trained (SpellGainRow), under the quest lines.
            var spells = SpellGainRow.Height(r.SpellBooks, w - 50);
            var h = 98f + (stacks.Count > 0 ? 40 : 0) + r.Quests.Count * 26 + (spells > 0 ? spells + 14 : 0);
            var left = (Design.Width - w) / 2;
            var top = Design.Height - 34 - h;
            const float cx = Design.Width / 2;

            var layer = UiMotion.Layer(root, "payout");
            // A click anywhere skips the wait.
            var hit = Ui.Rect(layer, 0, 0, Design.Width, Design.Height, new Color(0, 0, 0, 0), blocksClicks: true);
            hit.RegisterCallback<PointerDownEvent>(_ => { if (Time.time >= slip.leaveFrom) slip.leave?.Invoke(); });
            Felt.MakePatch(layer, left, top, w, h, 23, blocksClicks: false);
            UiMotion.SlideIn(layer, new Vector2(0, 90), 0.28f);

            void CountUp(Label text, double to, string suffix, float delay, string sound)
            {
                Anim.Float(0, (float)to, 0.4f, v => text.text = $"+{Math.Round(v)}{suffix}", Ease.CubicOut, delay).OnComplete(() =>
                {
                    text.text = $"+{JsMath.Str(to)}{suffix}";
                    if (to > 0 && sound != null) Sfx.Play(sound);
                    Anim.Float(1, 1.2f, 0.09f, s => text.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true);
                });
            }
            var xpText = Ui.Text(layer, cx - 110, top + 32, "+0 XP", 28, Felt.Good, true, 0.5f, 0.5f);
            var goldText = Ui.Text(layer, cx + 110, top + 32, "+0 gold", 28, Felt.Gold, true, 0.5f, 0.5f);
            CountUp(xpText, r.Rewards.Xp, " XP", 0.1f, null);
            CountUp(goldText, r.Rewards.Gold, " gold", 0.2f, "coin");

            // The XP bar fills from where it stood before this fight.
            var bar = new FeltBar(layer, left + 30, top + 68, w - 60, 22, Design.Hex(0xc9a227), "XP ", 31, 15);
            bar.SetValue(r.Before.Xp, r.Before.XpNeeded, false);
            Anim.After(0.3f, () => bar.SetValue(player.Xp, player.XpNeeded));

            // Small loot hops from where the monster fell to its place on the slip.
            var y = top + 98;
            if (stacks.Count > 0)
            {
                var step = Mathf.Min(170, (w - 60) / stacks.Count);
                for (int i = 0; i < stacks.Count; i++)
                {
                    var (def, qty) = stacks[i];
                    var x = cx + (i - (stacks.Count - 1) / 2f) * step;
                    var item = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(item, x, y + 8);
                    layer.Add(item);
                    var name = stacks.Count <= 3 ? $"{def.Name}{(qty > 1 ? $" x{qty}" : "")}" : qty > 1 ? $"x{qty}" : "";
                    ItemUi.DrawItemIcon(item, name != "" ? -step / 2 + 26 : 0, 0, 32, def);
                    if (name != "") Ui.Text(item, -step / 2 + 48, 0, name, 15, Felt.Text, false, 0, 0.5f, step - 52);
                    var from = new Vector2(lootFrom.x - x, lootFrom.y - (y + 8));
                    item.style.opacity = 0;
                    Anim.Float(0, 1, 0.34f, t =>
                    {
                        item.style.opacity = Mathf.Clamp01(t * 4);
                        item.style.translate = new Translate(from.x * (1 - t), from.y * (1 - t) - 90 * Mathf.Sin(t * Mathf.PI));
                    }, Ease.QuadOut, 0.25f + i * 0.1f).OnComplete(() => Sfx.Play("click"));
                }
                y += 40;
            }
            for (int i = 0; i < r.Quests.Count; i++)
            {
                var q = r.Quests[i];
                var done = q.Count >= q.Target;
                var line = Ui.Text(layer, cx, y + 4 + i * 26, $"{q.Name}: {q.Goal} {q.Count}/{q.Target}{(done ? $"  ✔ Return to {q.TurnIn ?? "the quest giver"}" : "")}",
                    17, done ? Felt.Good : Felt.Gold, done, 0.5f, 0.5f);
                line.style.opacity = 0;
                Anim.Float(0, 1, 0.25f, a => line.style.opacity = a, Ease.Linear, 0.45f + i * 0.12f);
                if (done) Anim.After(0.45f + i * 0.12f, () => Sfx.Play("quest"));
            }
            if (spells > 0) SpellGainRow.Draw(layer, cx, y + r.Quests.Count * 26 + 4, w - 50, player, r.SpellBooks, 0.4f);

            var gone = false;
            slip.leave = () =>
            {
                if (gone) return;
                gone = true;
                GameRoot.I.Go(new RoomScreen(r.Back));
            };
            slip.leaveFrom = Time.time + 0.3f;
            // Long enough to read at either battle speed: x2 plays the slip faster but holds it about a second.
            // Trained books hold it until the last one's win has filled in and been read (a level-up a little longer).
            var hold = 1.25f + (stacks.Count > 0 ? 0.3f : 0) + (r.Quests.Count > 0 ? 0.5f : 0)
                + (spells > 0 ? 0.6f + 0.25f * r.SpellBooks.Count + (r.SpellBooks.Any(g => g.LevelUp) ? 0.8f : 0) : 0);
            Anim.After(Anim.Speed > 1 ? (hold - 0.25f) * Anim.Speed : hold, () => slip.leave?.Invoke());
            return slip;
        }
    }
}
