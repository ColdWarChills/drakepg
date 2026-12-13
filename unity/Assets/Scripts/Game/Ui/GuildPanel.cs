using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The Adventurers' Guild board, a port of src/ui/guild.ts.</summary>
    public static class GuildPanel
    {
        /// <summary>Badge colors, F (plain) to S (gold).</summary>
        public static readonly Dictionary<string, Color> RankColors = new Dictionary<string, Color>
        {
            ["F"] = Design.Hex(0x8d8d8d),
            ["E"] = Design.Hex(0x5fae5f),
            ["D"] = Design.Hex(0x3f8fd8),
            ["C"] = Design.Hex(0x9b59b6),
            ["B"] = Design.Hex(0xe08a2c),
            ["A"] = Design.Hex(0xd9534f),
            ["S"] = Design.Hex(0xf1c40f),
        };

        static Color RankColor(string id) => RankColors.TryGetValue(id, out var c) ? c : RankColors["F"];

        /// <summary>A rounded rank letter, centered on (x, y).</summary>
        public static VisualElement RankBadge(VisualElement parent, float x, float y, int rank, float size = 40)
        {
            var id = Guild.RankId(rank);
            const float border = 2;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(box, x, y, 0.5f, 0.5f);
            Ui.Size(box, size, size);
            Ui.Round(box, size * 0.2f);
            Ui.Border(box, border, new Color(0, 0, 0, 0.5f));
            box.style.backgroundColor = RankColor(id);
            // Children sit inside the border: the middle is (size - 2 * border) / 2.
            var mid = (size - 2 * border) / 2;
            Ui.Text(box, mid, mid + 1, id, Mathf.Round(size * 0.6f), id == "S" ? Design.Css("#2b1d00") : Color.white, true, 0.5f, 0.5f, stroke: id != "S");
            parent?.Add(box);
            return box;
        }

        /// <summary>
        /// What a hunt pays, as a row of chips so it reads at a glance (his note 17, 2026-12-06): XP, gold and rank points, each
        /// its own color, under a plain "Reward" word. Testing rates included. Drawn with its top-left at (x, y).
        /// </summary>
        static void RewardChips(VisualElement c, float x, float y, Player player, Hunt h)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, x, y);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            void Add(VisualElement e)
            {
                e.style.marginRight = 6;
                row.Add(e);
            }
            var word = Ui.Text(null, 0, 0, "Reward", 15, Palette.TextDim);
            word.style.position = Position.Relative;
            word.style.left = 0;
            word.style.top = 0;
            word.style.marginRight = 8;
            row.Add(word);
            Add(Felt.Chip($"+{PanelKit.Num(h.Xp * Cheats.Rates)} XP", Palette.Xp, 15, 1));
            Add(Felt.Chip($"+{PanelKit.Num(h.Gold * Cheats.Rates)} g", Palette.Gold, 15, 2));
            var pts = Guild.HuntPoints(player, h);
            if (player.Data.Guild.Rank < Guild.MaxRank && pts > 0)
                Add(Felt.Chip($"+{pts} rank pt{(pts > 1 ? "s" : "")}", RankColor(Guild.RankId(player.Data.Guild.Rank + 1)), 15, 3));
            c.Add(row);
        }

        class Message
        {
            public string Text;
            public Color Color;
        }

        /// <summary>
        /// A small ink "?" centered on (x, y): the words behind it on hover (his note 9: fixed sentences that say what the
        /// screen shows stay off the screen until asked for).
        /// </summary>
        public static VisualElement HelpMark(VisualElement c, float x, float y, Func<(string title, string body)> text)
        {
            // The same ink dot as the panels' X.
            const float size = 30;
            var mark = new VisualElement { name = "help" };
            Ui.Place(mark, x - size / 2, y - size / 2);
            Ui.Size(mark, size, size);
            Felt.SewnButton(mark, 0, 0, "?", 26, 16);
            Tooltip.Attach(mark, text);
            c.Add(mark);
            return mark;
        }

        /// <summary>
        /// What a hand-in paid, as its payout card shows it: the rows (several hunts), the totals, the rank points from
        /// where the bar stood, and a promotion's line on what the new rank opens. `waiting` is the story quest that waited
        /// on a rank before the hand-in (Quests.WaitingOnRank, read before: afterwards it names the next one).
        /// </summary>
        public static RewardRun PayRun(Player player, Guild.HandIn batch, HeroBefore before, QuestDef waiting)
        {
            var several = batch.Hunts.Count > 1;
            string opens = null;
            if (batch.Promotions.Count > 0)
            {
                var g = player.Data.Guild;
                var parts = new List<string> { $"Promoted to Rank {Guild.RankId(g.Rank)}" };
                parts.Add($"hunts up to Rank {Guild.RankId(Guild.MaxHuntRank(player))}");
                if (waiting != null && Quests.Status(player, waiting) != "rank") parts.Add($"{waiting.Name} is open");
                opens = string.Join("  ·  ", parts);
            }
            return new RewardRun
            {
                Title = several ? $"{batch.Hunts.Count} hunts handed in" : Guild.Title(batch.Hunts[0].Hunt),
                Xp = batch.Xp, Gold = batch.Gold,
                Rows = several
                    ? batch.Hunts.Select(h => new RewardRow { Name = Guild.Title(h.Hunt), Rank = h.Hunt.Rank, Xp = h.HuntXp, Gold = h.HuntGold, Points = h.Points }).ToList()
                    : new List<RewardRow>(),
                // At the top rank there are no points to show.
                Rank = batch.RankBefore >= Guild.MaxRank ? null : new RankGain { Rank = batch.RankBefore, PointsBefore = batch.PointsBefore, Points = batch.Points },
                Promotions = batch.Promotions, Opens = opens, LevelsGained = batch.LevelsGained, Before = before,
                NewSkills = player.SkillsLearnedSince(before.Level).Select(s => s.Name).ToList(),
            };
        }

        /// <summary>
        /// The Guild Clerk's board: your rank, the hunts you've taken (hand in or drop) and the notices you can take.
        /// `onChange` refreshes the room (HUD, tracker, save); `onTurnIn` lets the room show what a hand-in paid (one
        /// payout card for the lot, then the level page), and the redraw (board and room) to run when that's done.
        /// </summary>
        public static UiModal OpenGuild(Player player, NpcDef clerk, string here, Action onChange, Action<RewardRun, Action> onTurnIn)
        {
            var G = Db.B.Guild;
            var rng = new SystemRng();
            var modal = new UiModal(1160, 650, "Adventurers' Guild", () => { }, log: "guild").EscTag();
            Message message = null;
            string confirmDrop = null;
            var bossesPage = false;

            // The board's small map (his notes 4 and 5, 2026-12-07: "map should always be on, hovering from one to another makes
            // it blink", "overlaps my hunts"): one fixed place under "Your hunts", always there. With no hunt under the mouse it
            // shows where you are and the hunts you have taken; a hunt under the mouse (yours or a notice) shows its place on
            // the same map, all rooms as lit, drawn in the same event as the old one goes (no empty frame between rows).
            var rowsAt = new List<(Rect box, Hunt hunt)>();
            VisualElement mapBox = null;
            Hunt mapOf = null;
            var mapShown = false;
            var mapAnims = new List<Anim.Handle>();
            PanelKit.StopOnClose(modal, mapAnims);
            // Where you are and every hunt you've taken that isn't done yet, marked on the page you stand on.
            MapGoal TakenGoal()
            {
                var taken = Guild.ActiveHunts(player).Where(a => !a.Ready).Select(a => a.Hunt).ToList();
                return new MapGoal { Label = "Your hunts", IsTarget = r => taken.Any(h => WorldMap.HuntRoom(h, r)) };
            }
            void ShowMap(Hunt hunt)
            {
                if (bossesPage || (mapShown && hunt == mapOf)) return;
                var anims = new List<Anim.Handle>();
                var box = MapPanel.Preview(modal.Content, MapX, MapY, MapW, player, here, hunt != null ? MapGoal.ForHunt(hunt) : TakenGoal(), anims,
                    dim: false, findWay: hunt != null);
                box.name = "board map";
                PanelKit.StopAll(mapAnims);
                mapBox?.RemoveFromHierarchy();
                mapAnims.Clear();
                mapAnims.AddRange(anims);
                mapBox = box;
                mapOf = hunt;
                mapShown = true;
            }
            modal.Root.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (UiModal.Top != modal || bossesPage) return;
                var at = modal.Content.WorldToLocal(e.position);
                ShowMap(rowsAt.FirstOrDefault(r => r.box.Contains(at)).hunt);
            }, TrickleDown.TrickleDown);
            modal.Root.RegisterCallback<PointerLeaveEvent>(_ => ShowMap(null));

            // "Thornwood Path, 2 rooms": where the hunt is from here, with a small pin; a gather hunt adds its odds, an Elite its glow.
            void PlaceLine(VisualElement c, float x, float y, float width, Hunt hunt)
            {
                var way = WorldMap.FindWay(player, here, MapGoal.ForHunt(hunt));
                var extra = hunt.Kind == "gather" ? $"  ·  {JsMath.Round(Cheats.Boosted(G.GatherChance) * 100)}% a kill"
                    : hunt.Kind == "elite" ? "  ·  gold-glowing" : "";
                var pin = new PanelPaint(c, x, y + 1, 14, 18);
                var color = way != null && way.Found ? WayPin : PanelKit.WithAlpha(WayPin, 0.55f);
                pin.Circle(7, 6, 6, Felt.Groove).Triangle(2, 9, 12, 9, 7, 17, Felt.Groove).Circle(7, 6, 4.5f, color).Triangle(3.5f, 8.5f, 10.5f, 8.5f, 7, 15, color)
                    .Circle(7, 6, 1.8f, Felt.Groove);
                var where = WorldMap.WayShort(way);
                OneLine(Ui.Text(c, x + 19, y, char.ToUpper(where[0]) + where.Substring(1) + extra, 15, way != null && way.Found ? Palette.Text : Palette.TextDim), width - 19);
            }

            // Map: the hunt's map on top of the board (its page, the rest dimmed, the pin and the way), with a way back.
            void MapButton(VisualElement c, float x, float y, float w, float h, Hunt hunt) =>
                new UiButton(c, x, y, "Map", () => MapPanel.OpenGoal(player, here, MapGoal.ForHunt(hunt), () => { }), w, h, 16);

            void Changed()
            {
                onChange?.Invoke();
                Render();
            }

            // One hunt or all finished ones: one payout card for the lot. The board (and the room) keep showing how
            // things were at the press until the last card closes.
            void HandIn(List<string> keys)
            {
                var g = player.Data.Guild;
                var hero = HeroBefore.Of(player);
                var boardBefore = new HashSet<string>(g.Board);
                var waiting = Quests.WaitingOnRank(player);
                PlayLog.Cause("guild");
                var batch = Guild.TurnInMany(player, keys, rng, BlockMode.Fights);
                if (batch == null) return;
                Sfx.Play("quest");
                // The card tells the pay, the points and any promotion; the footer only what it doesn't.
                message = g.Board.Exists(k => !boardBefore.Contains(k)) ? new Message { Text = "New notices are up.", Color = Palette.TextGood } : null;
                confirmDrop = null;
                var run = PayRun(player, batch, hero, waiting);
                if (onTurnIn != null) onTurnIn(run, Changed);
                else Changed();
            }

            void Render()
            {
                Guild.RefreshBoard(player, rng);
                var c = modal.Content;
                PanelKit.StopAll(mapAnims);
                mapBox = null;
                mapShown = false;
                rowsAt.Clear();
                c.Clear();
                var g = player.Data.Guild;

                // Header: rank, points, what the story waits on.
                RankBadge(c, 76, 92, g.Rank, 64);
                Ui.Text(c, 122, 58, $"Rank {Guild.RankId(g.Rank)} adventurer", 24, Palette.TextGold, true);
                var toNext = Guild.PointsToNext(g.Rank);
                const float barW = 260;
                if (toNext > 0)
                {
                    Ui.Rect(c, 122, 100 - 7, barW, 14, Palette.BarBg, 5);
                    if (g.Points > 0) Ui.Rect(c, 122, 100 - 7, Mathf.Max(10, barW * g.Points / toNext), 14, RankColor(Guild.RankId(g.Rank + 1)), 5);
                    Ui.Text(c, 122 + barW + 12, 100, $"{g.Points}/{toNext} rank points to {Guild.RankId(g.Rank + 1)}", 16, Palette.Text, ay: 0.5f);
                }
                else Ui.Text(c, 122, 100, "The highest rank there is.", 16, Palette.Text, ay: 0.5f);
                // The rules (and on the Bosses page, how to read it) behind a "?" (his note 9).
                HelpMark(c, 600, 100, () => bossesPage
                    ? ("Bosses", "Tap a boss for its page. Hover an icon for what it means.")
                    : ("Guild rules", $"You can take hunts up to Rank {Guild.RankId(Guild.MaxHuntRank(player))}, {G.Reach} {(G.Reach == 1 ? "rank" : "ranks")} above yours.\n" +
                        "Rank points: 1 at your rank, +1 per rank above, none below.\nEvery town's clerk shares this board.\n" +
                        $"Hunts done: {g.Done}"));
                // Only what the story waits on stays in words.
                var waiting = Quests.WaitingOnRank(player);
                if (waiting != null) Ui.Text(c, 122, 116, $"Next story quest ({waiting.Name}) needs Rank {waiting.RequiresRank}.", 15, Palette.TextGood);
                Ui.Rect(c, 30, 150, 1100, 2, PanelKit.WithAlpha(Palette.PanelBorder, 0.6f));

                // Pages: the hunts first, then the story's bosses.
                foreach (var (label, x, isBosses) in new[] { ("Hunts", 912f, false), ("Bosses", 1055f, true) })
                {
                    var pick = isBosses;
                    new UiButton(c, x, 121, label, () =>
                    {
                        if (bossesPage == pick) return;
                        bossesPage = pick;
                        message = null;
                        confirmDrop = null;
                        Render();
                    }, 135, 38, 17, null, bossesPage == isBosses ? TabActive : Palette.Button);
                }
                if (bossesPage)
                {
                    RenderBosses(c, player, 168, 598);
                    return;
                }

                // Left: hunts you've taken.
                var mine = Guild.ActiveHunts(player);
                Ui.Text(c, 40, 164, $"Your hunts ({mine.Count}/{G.MaxActive})", 20, bold: true);
                if (mine.Count == 0) Ui.Text(c, 40, 200, "None yet. Take a notice from the board.", 16, Palette.TextDim);
                // Several finished: hand them all in at once, one payout card for the lot (one keeps its own button).
                var readyKeys = Guild.ReadyKeys(player);
                // The board's main button (E / Space / Enter) is the hand-in: all of them when several are done.
                if (readyKeys.Count > 1)
                    UiKeys.Confirm(new UiButton(c, 480, 172, $"Hand in all ({readyKeys.Count})", () => HandIn(readyKeys), 170, 32, 17, color: Design.Hex(0x2f5d2f)));
                // A row, as short as a notice's so three leave room for the map under them: name; where (or, once done,
                // where it was); what it pays; how far along under the rank (a small bar and the count); Map and Drop side by side.
                const float rowH = RowH, rowStep = RowStep;
                for (int i = 0; i < mine.Count; i++)
                {
                    var hunt = mine[i].Hunt;
                    var count = mine[i].Count;
                    var ready = mine[i].Ready;
                    var y = RowsY + i * rowStep;
                    Ui.Rect(c, 30, y, 540, rowH, Design.Hex(ready ? 0x22361f : 0x241e2e), 10, 2,
                        ready ? Design.Hex(0x7ddc7d) : PanelKit.WithAlpha(Palette.PanelBorder, 0.5f));
                    RankBadge(c, 60, y + 24, hunt.Rank, 36);
                    // Progress, under the rank: a short bar and the count.
                    const float pw = 44;
                    Ui.Rect(c, 60 - pw / 2, y + 47, pw, 6, Palette.BarBg, 3);
                    if (count > 0) Ui.Rect(c, 60 - pw / 2, y + 47, Mathf.Max(6, pw * count / hunt.Count), 6, ready ? Design.Hex(0x7ddc7d) : Palette.Xp, 3);
                    Ui.Text(c, 60, y + 60, ready ? "Done!" : $"{count}/{hunt.Count}", 13, ready ? Palette.TextGood : Palette.Text, true, 0.5f, 0.5f);
                    Ui.Text(c, 92, y + 6, Guild.Title(hunt), 18, bold: true);
                    if (ready) OneLine(Ui.Text(c, 92, y + 29, Guild.Where(player, hunt), 15, Palette.TextDim), 290);
                    else
                    {
                        PlaceLine(c, 92, y + 29, 290, hunt);
                        // The row's hover reaches half the gap to its neighbours, so the map has no gap to fall back in.
                        rowsAt.Add((new Rect(30, y - (rowStep - rowH) / 2, 540, rowStep), hunt));
                    }
                    RewardChips(c, 92, y + 44, player, hunt);
                    if (!ready) MapButton(c, 433, y + 34, 70, 40, hunt);
                    if (ready)
                    {
                        var key = hunt.Key;
                        var handIn = new UiButton(c, 495, y + rowH / 2, "Hand in", () => HandIn(new List<string> { key }), 120, 50, 19, color: Design.Hex(0x2f5d2f));
                        if (readyKeys.Count == 1) UiKeys.Confirm(handIn);
                    }
                    else
                    {
                        var sure = confirmDrop == hunt.Key;
                        new UiButton(c, 517, y + 34, sure ? "Sure?" : "Drop", () =>
                        {
                            if (!sure)
                            {
                                confirmDrop = hunt.Key;
                                message = new Message
                                {
                                    Text = hunt.Kind == "gather" ? "Drop it? Items you gathered stay in your bag." : "Drop it? Its kill count is lost.",
                                    Color = Palette.TextBad,
                                };
                                Render();
                                return;
                            }
                            Guild.DropHunt(player, hunt.Key);
                            confirmDrop = null;
                            message = new Message { Text = $"Dropped: {Guild.Title(hunt)}.", Color = Palette.TextDim };
                            Changed();
                        }, 78, 40, 17, color: sure ? Design.Hex(0x6b2a2a) : Palette.Button);
                    }
                }

                // Right: the board.
                Ui.Text(c, 600, 164, "Notice board", 20, bold: true);
                var full = !Guild.CanTakeHunt(player);
                var takes = new List<UiButton>();
                if (g.Board.Count == 0)
                    Ui.Text(c, 600, 200, "Nothing pinned up right now. Explore further, and come back.", 16, Palette.TextDim, wrap: 520);
                for (int i = 0; i < g.Board.Count; i++)
                {
                    var key = g.Board[i];
                    var hunt = Guild.HuntDef(key);
                    if (hunt == null) continue;
                    var y = RowsY + i * RowStep;
                    var above = hunt.Rank > g.Rank;
                    var rankColor = RankColor(Guild.RankId(hunt.Rank));
                    Ui.Rect(c, 590, y, 540, RowH, Design.Hex(0x241e2e), 10, 2, PanelKit.WithAlpha(rankColor, above ? 0.9f : 0.4f));
                    RankBadge(c, 620, y + 34, hunt.Rank, 36);
                    Ui.Text(c, 650, y + 6, Guild.Title(hunt), 18, hunt.Kind == "elite" ? Palette.TextGold : Palette.Text, true);
                    // Map and Take sit a little apart, so Take's number tag stays off the Map button.
                    PlaceLine(c, 650, y + 29, 274, hunt);
                    rowsAt.Add((new Rect(590, y - (RowStep - RowH) / 2, 540, RowStep), hunt));
                    MapButton(c, 966, y + 34, 76, 40, hunt);
                    RewardChips(c, 650, y + 44, player, hunt);
                    takes.Add(new UiButton(c, 1072, y + 34, "Take", () =>
                    {
                        if (!Guild.TakeHunt(player, key)) return;
                        PlayLog.HuntTaken(key, hunt.Kind, hunt.Rank);
                        message = new Message { Text = $"Taken: {Guild.Title(hunt)}.", Color = Palette.TextGood };
                        confirmDrop = null;
                        Changed();
                    }, 100, 44, 18, full ? $"{G.MaxActive}/{G.MaxActive}" : null).SetEnabled(!full));
                }
                TakeKeys(takes);

                // The footer only says what just happened (the rules are behind the "?"), under the notices: the map has the left.
                if (message != null) Ui.Text(c, 600, 598, message.Text, 16, message.Color, true, wrap: 520);
                ShowMap(null);
            }

            Render();
            return modal;
        }

        /// <summary>
        /// The notices' Take buttons in board order: each answers to its number (the fight's keys 1-6, changeable in
        /// Options) and has it drawn. A Take that is off (three hunts taken) gets no key. Hand in keeps E (UiKeys.Confirm).
        /// </summary>
        public static void TakeKeys(IList<UiButton> takes)
        {
            for (int i = 0; i < takes.Count && i < 6; i++)
                if (takes[i].Enabled) UiKeys.Action(takes[i], "act" + (i + 1));
        }

        /// <summary>A card's "where" line kept to one line, cut with "..." past `width` (the Map button shows every place).</summary>
        static void OneLine(Label l, float width)
        {
            l.style.width = width;
            l.style.overflow = Overflow.Hidden;
            l.style.textOverflow = TextOverflow.Ellipsis;
        }

        const float BossStep = 68;

        /// <summary>
        /// The Bosses list as a page of its own (the Menu page opens it anywhere): the same rows as the board's Bosses tab.
        /// It only reads the save: nothing here needs the clerk or starts a fight.
        /// </summary>
        public static UiModal OpenBosses(Player player)
        {
            const float y0 = 66;
            var rows = BossBoard.Rows(player).Count + 1;
            var footY = y0 + rows * BossStep + 6;
            var modal = new UiModal(1160, footY + 46, "Bosses", () => { }, log: "guild_bosses");
            RenderBosses(modal.Content, player, y0, footY);
            // How to read the page, behind a "?" where the help line was (on the board it's the header's "?").
            HelpMark(modal.Content, 54, footY + 10, () => ("Bosses", "Tap a boss for its page. Hover an icon for what it means."));
            return modal;
        }

        /// <summary>The Bosses list (rows from BossBoard): every story boss, then the Spire; rows from `y0` down.</summary>
        static void RenderBosses(VisualElement c, Player player, float y0, float footY)
        {
            const float step = BossStep, h = 60;
            var rows = BossBoard.Rows(player);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var m = row.Monster;
                var y = y0 + i * step;
                RowCard(c, y, h, row.Beaten);
                // A tap anywhere on the row opens the boss's page (under the marks and icons, which keep their own hovers).
                var hit = Ui.Rect(c, 30, y, 1100, h, Color.clear, 10, 0, null, true);
                hit.RegisterCallback<PointerEnterEvent>(_ => hit.style.backgroundColor = new Color(1, 1, 1, 0.05f));
                hit.RegisterCallback<PointerLeaveEvent>(_ => hit.style.backgroundColor = Color.clear);
                hit.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0) return;
                    e.StopPropagation();
                    OpenBossPage(player, row);
                });
                BeatenMark(c, 54, y + h / 2, row.Beaten, row.Beaten ? "Beaten" : "Not beaten yet",
                    row.Beaten ? "Rematch it in its room." : $"It waits in {row.Room}.");
                BossPortrait(c, 84, y + 3, h - 6, row);
                Ui.Text(c, 160, y + 6, row.Seen ? m.Name : "???", 20, row.Seen ? Palette.Text : Palette.TextDim, true);
                // A boss and where it waits (his note 11: the place alone read like a map).
                Ui.Text(c, 160, y + 34, row.Seen ? $"Waits in {row.Room}" : "Not seen yet", 15, Palette.TextDim);
                Ui.Text(c, 500, y + h / 2, $"Lv {m.Level}", 20, Palette.TextGold, true, ay: 0.5f);
                if (!row.Seen) continue;
                var icons = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(icons, 590, y + h / 2, 0, 0.5f);
                icons.style.flexDirection = FlexDirection.Row;
                icons.style.alignItems = Align.Center;
                foreach (var part in BattleScreen.AffinityParts(m)) icons.Add(part);
                c.Add(icons);
            }

            // The Spire: highest floor cleared.
            var s = BossBoard.Spire(player);
            var sy = y0 + rows.Count * step;
            RowCard(c, sy, h, s.Done);
            BeatenMark(c, 54, sy + h / 2, s.Done, s.Done ? "Every floor cleared" : "Highest floor cleared", $"{s.Best} of {s.Last}.");
            Ui.Text(c, 160, sy + 6, "The Spire", 20, Palette.Text, true);
            Ui.Text(c, 160, sy + 34, $"In {s.Room}", 15, Palette.TextDim);
            Felt.Icon(c, 98, sy + h / 2 - 15, 30, "spire");
            const float barW = 260;
            Ui.Rect(c, 600, sy + h / 2 - 7, barW, 14, Palette.BarBg, 5);
            if (s.Best > 0) Ui.Rect(c, 600, sy + h / 2 - 7, Mathf.Max(10, barW * s.Best / s.Last), 14, s.Done ? Beaten : Palette.Xp, 5);
            Ui.Text(c, 600 + barW + 12, sy + h / 2, $"Floor {s.Best} / {s.Last}", 18, Palette.Text, true, ay: 0.5f);
        }

        /// <summary>A boss's picture in a small frame: its own art once seen, else the same shape as a dark silhouette.</summary>
        static void BossPortrait(VisualElement c, float x, float y, float size, BossRow row)
        {
            var frame = Ui.Rect(c, x, y, size, size, Design.Hex(row.Seen ? 0x3a3148 : 0x15111c), 8, 2, PanelKit.WithAlpha(Palette.PanelBorder, 0.6f));
            frame.style.overflow = Overflow.Hidden;
            var key = row.Monster.Look?.Art?.FirstOrDefault();
            if (key == null || !Art.Has(key))
            {
                Ui.Text(frame, size / 2 - 2, size / 2 - 2, "?", Mathf.Round(size * 0.55f), Palette.TextDim, true, 0.5f, 0.5f);
                return;
            }
            var pic = Ui.Image(frame, 2, 2, size - 8, size - 8, key);
            if (!row.Seen) pic.style.unityBackgroundImageTintColor = new Color(0.02f, 0.02f, 0.04f, 1f);
        }

        /// <summary>The boss's page: a big picture, then (once seen) its level, where it waits, its weak spots and its way of fighting.</summary>
        static void OpenBossPage(Player player, BossRow row)
        {
            var m = row.Monster;
            var modal = new UiModal(640, 520, row.Seen ? m.Name : "A boss you have not met", () => { }, log: "boss_page");
            var c = modal.Content;
            var frame = Ui.Rect(c, 200, 70, 240, 240, Design.Hex(row.Seen ? 0x3a3148 : 0x15111c), 12, 3, PanelKit.WithAlpha(Palette.PanelBorder, 0.7f));
            frame.style.overflow = Overflow.Hidden;
            var key = m.Look?.Art?.FirstOrDefault();
            if (key != null && Art.Has(key))
            {
                var pic = Ui.Image(frame, 6, 6, 222, 222, key);
                if (!row.Seen) pic.style.unityBackgroundImageTintColor = new Color(0.02f, 0.02f, 0.04f, 1f);
            }
            if (!row.Seen)
            {
                Ui.Text(c, 320, 345, "Not seen yet", 22, Palette.TextDim, true, 0.5f, 0.5f);
                Ui.Text(c, 320, 380, $"It waits in {row.Room}. Walk in to meet it.", 17, Palette.Text, false, 0.5f, 0, wrap: 540, align: TextAnchor.UpperCenter);
            }
            else
            {
                Ui.Text(c, 320, 345, $"Lv {m.Level}  ·  Waits in {row.Room}", 19, Palette.TextGold, true, 0.5f, 0.5f);
                var icons = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(icons, 320, 385, 0.5f, 0.5f);
                icons.style.flexDirection = FlexDirection.Row;
                icons.style.alignItems = Align.Center;
                foreach (var part in BattleScreen.AffinityParts(m)) icons.Add(part);
                c.Add(icons);
                if (!string.IsNullOrEmpty(m.Trait)) Ui.Text(c, 320, 415, m.Trait, 17, Palette.Text, false, 0.5f, 0, wrap: 560, align: TextAnchor.UpperCenter);
                Ui.Text(c, 320, 470, row.Beaten ? "Beaten. Rematch it in its room." : "Not beaten yet.", 16, row.Beaten ? Palette.TextGood : Palette.TextDim, false, 0.5f, 0.5f);
            }
        }

        /// <summary>The board's rows (yours and the notices alike): the first one's top, their height and their step.</summary>
        const float RowsY = 198, RowH = 68, RowStep = 76;

        /// <summary>
        /// The board's small map, under three taken hunts in the left column, centred in it (MapPanel.Preview's box is the width
        /// + 12 wide and about 208 tall at this width).
        /// </summary>
        const float MapW = 450, MapX = 30 + (540 - (MapW + 12)) / 2, MapY = RowsY + 3 * RowStep + 4;

        static readonly Color TabActive = Design.Hex(0x6b5320);
        /// <summary>The map's pin color (MapPanel's way gold).</summary>
        static readonly Color WayPin = Design.Hex(0xffd34d);
        static readonly Color Beaten = Design.Hex(0x5fae5f);

        /// <summary>A Bosses page row's ground: the ready-hunt green when it's done.</summary>
        static void RowCard(VisualElement c, float y, float h, bool done) =>
            Ui.Rect(c, 30, y, 1100, h, Design.Hex(done ? 0x22361f : 0x241e2e), 10, 2,
                done ? Design.Hex(0x7ddc7d) : PanelKit.WithAlpha(Palette.PanelBorder, 0.5f));

        /// <summary>A round mark centered on (x, y): a green disc with a drawn tick when done, an empty ring when not; the words on hover.</summary>
        static void BeatenMark(VisualElement c, float x, float y, bool done, string title, string body)
        {
            const float size = 34;
            var mark = new VisualElement();
            Ui.Place(mark, x - size / 2, y - size / 2);
            Ui.Size(mark, size, size);
            Ui.Round(mark, size / 2);
            if (done)
            {
                mark.style.backgroundColor = Beaten;
                Ui.Border(mark, 2, new Color(0, 0, 0, 0.5f));
                mark.generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.strokeColor = Color.white;
                    p.lineWidth = 4.5f;
                    p.lineCap = LineCap.Round;
                    p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(8.5f, 16.5f));
                    p.LineTo(new Vector2(14, 22.5f));
                    p.LineTo(new Vector2(23.5f, 10));
                    p.Stroke();
                };
            }
            else Ui.Border(mark, 3, PanelKit.WithAlpha(Palette.PanelBorder, 0.8f));
            Tooltip.Attach(mark, title, body);
            c.Add(mark);
        }
    }
}
