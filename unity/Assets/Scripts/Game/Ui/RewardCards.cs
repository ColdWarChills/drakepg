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
    /// The level-up page: the level, what grew (before -> after), new skills, and the stat points to place right here
    /// (buttons, or keys 1-4); what's left over waits in the Character panel. One page for a fight's result and a
    /// hand-in's cards. Drawn in screen coordinates, as on the result screen's 720 x 520 sheet; the caller adds the
    /// fanfare and the Continue button.
    /// </summary>
    public static class LevelUpPage
    {
        /// <summary>Where the hero's feet stand (the level burst goes here).</summary>
        public const float HeroX = Design.Width / 2 - 235, HeroY = 428;

        /// <summary>The line under a stat that does nothing for the hero right now.</summary>
        public const string NoUse = "No use right now";

        /// <summary>
        /// What a stat does for this hero, as one short line built from Player.StatUses ("Damage, heals, max MP",
        /// "Hit, crit, dodge", "2 skills, max MP"); null when it does nothing right now. The level-up card and the
        /// Character panel both use it.
        /// </summary>
        public static string StatPurpose(Player player, string stat)
        {
            var parts = player.StatUses(stat).Select(u => u.Tag switch
            {
                "damage" => "damage",
                "skills" => u.Count == 1 ? "1 skill" : $"{u.Count} skills",
                "mp" => "max MP",
                "hp" => "max HP",
                _ => u.Tag,
            }).ToList();
            if (parts.Count == 0) return null;
            var line = string.Join(", ", parts);
            return char.ToUpperInvariant(line[0]) + line.Substring(1);
        }

        /// <summary>The gold "Recommended" tag on the class's main stat (centered on x, y), while points wait to be placed.</summary>
        public static void RecommendedMark(VisualElement root, float x, float y)
        {
            const float w = 104, h = 20;
            Ui.Rect(root, x - w / 2, y - h / 2, w, h, Palette.Gold, 6);
            Ui.Text(root, x, y, "Recommended", 15, Felt.Brown, true, 0.5f, 0.5f);
        }

        /// <summary>A layer at half strength for a stat that does nothing right now: what is drawn in it still takes clicks.</summary>
        public static VisualElement Dimmed(VisualElement root)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore, name = "dim stat" };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = 0;
            layer.style.opacity = 0.5f;
            root.Add(layer);
            return layer;
        }

        // The rows of the hero's numbers 30 apart (27 with a perk row too), the points and their words a little higher than
        // before so each stat's words can take two lines over Continue.
        const float RowStep = 30, PointsY = 420, ButtonY = 474, PurposeY = 502;

        /// <summary>The hero's numbers on the page, in order: what Attack hits for, crit, max HP, max MP.</summary>
        public static readonly (string key, string label)[] NumberRows = { ("attack", "Attack"), ("crit", "Crit"), ("hp", "Max HP"), ("mp", "Max MP") };

        /// <summary>A chance as the page writes it: 0.075 -> "7.5%".</summary>
        public static string Pct(double chance) => JsMath.Str(Math.Round(chance * 1000) / 10) + "%";

        /// <summary>The hero's numbers as the page shows them, read from the rules (Player.AttackRange, CritChance, MaxHp, MaxMp).</summary>
        public static Dictionary<string, string> Numbers(Player p)
        {
            var range = p.AttackRange;
            return new Dictionary<string, string>
            {
                ["attack"] = $"{JsMath.Str(range[0])}–{JsMath.Str(range[1])}",
                ["crit"] = Pct(p.CritChance),
                ["hp"] = JsMath.Str(p.MaxHp),
                ["mp"] = JsMath.Str(p.MaxMp),
            };
        }

        /// <summary>
        /// `read` with `delta` added to the hero's base stats for a moment, taken off again after (Player.Stats is worked out
        /// from them each time): what the rules give with one more point of DEX, or with the stats before this card.
        /// </summary>
        public static T With<T>(Player p, IDictionary<string, double> delta, Func<T> read)
        {
            foreach (var kv in delta) p.Data.BaseStats[kv.Key] += kv.Value;
            try { return read(); }
            finally { foreach (var kv in delta) p.Data.BaseStats[kv.Key] -= kv.Value; }
        }

        /// <summary>The numbers with one more point in `stat` (what placing it gives), the hero left as he was.</summary>
        public static Dictionary<string, string> NumbersWithPoint(Player p, string stat) =>
            With(p, new Dictionary<string, double> { [stat] = 1 }, () => Numbers(p));

        /// <summary>
        /// The numbers as they were before this card: max HP and MP from `before`, Attack and crit from the rules with the stats
        /// `before` had (the level's growth and the points placed here taken off; the gear is the same).
        /// </summary>
        public static Dictionary<string, string> StartNumbers(Player p, HeroBefore before)
        {
            var stats = p.Stats;
            var delta = Stat.Keys.ToDictionary(k => k, k => before.Stats[k] - stats[k]);
            var start = With(p, delta, () => Numbers(p));
            start["hp"] = JsMath.Str(before.MaxHp);
            start["mp"] = JsMath.Str(before.MaxMp);
            return start;
        }

        /// <summary>
        /// What one point in a stat gives this hero, in a few words from the rules and Db.B (his note 3, 2026-12-07: "does dex
        /// help mage with hit crit ? dodge probably"): "+1% hit, +0.5% crit, +1% dodge", "+0.6 dmg, +1 heal, +2 max MP".
        /// Damage is the rate (BALANCE.statDamageScale): Attack's whole numbers move one every point or two. Null: nothing now.
        /// </summary>
        public static string PointWords(Player p, string stat)
        {
            string Num(double v) => JsMath.Str(Math.Round(v * 100) / 100);
            double Gain(Func<double> read) => With(p, new Dictionary<string, double> { [stat] = 1 }, read) - read();
            var parts = p.StatUses(stat).Select(u => u.Tag switch
            {
                "damage" => $"+{Num(Db.B.StatDamageScale)} dmg",
                "skills" => $"+{Num(Db.B.StatDamageScale)} skill dmg",
                "heals" => $"+{Num(1 + p.HealBonus)} heal",
                "mp" => $"+{JsMath.Str(Gain(() => p.MaxMp))} max MP",
                "hp" => $"+{JsMath.Str(Gain(() => p.MaxHp))} max HP",
                "hit" => $"+{Pct(Db.B.HitPerDex)} hit",
                "crit" => $"+{Pct(Gain(() => p.CritChance))} crit",
                "dodge" => $"+{Pct(Db.B.HitPerDex)} dodge",
                _ => u.Tag,
            }).ToList();
            return parts.Count == 0 ? null : string.Join(", ", parts);
        }

        /// <summary>
        /// The words under a stat wrap only between their parts, never inside one ("+1% hit, +0.5% crit," over "+1% dodge",
        /// not "+1%" over "dodge"): the spaces inside a part don't break. Null stays null.
        /// </summary>
        public static string KeepParts(string words) => words?.Replace(" ", " ").Replace(", ", ", ");

        /// <summary>Backspace as drawn on the Undo button's key dot.</summary>
        const string UndoTag = "←";

        /// <summary>
        /// Draws the page into `root`; returns its "Level Up!" title (for the intro). `undo` (null: none to take back)
        /// takes back the last point placed on this card.
        /// </summary>
        public static Label Draw(VisualElement root, Player player, HeroBefore before, Action<string> placePoint, Action undo = null)
        {
            const float cx = Design.Width / 2;
            var title = Ui.Text(root, cx, 150, "Level Up!", 56, Palette.TextGold, false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(title);
            Ui.Text(root, cx, 204, $"Level {before.Level}  →  {player.Level}", 26, bold: true, ax: 0.5f, ay: 0.5f);
            HeroPortrait(root, player, HeroX, HeroY, 190);

            // What grew (each stat's growth shows on its own button below). No skill is named here: a level's skill book is
            // handed over back in the room, on a card of its own (Books.HandOverLevelBook, RoomScreen).
            // The rows are centred on the hero's middle (3 rows, 4 with a perk), so no empty gap sits under them since the
            // skill lines left the page.
            const float x0 = cx - 100;
            var newPerk = player.ClassDef.Perks.Any(pair => before.Level < pair.Level && pair.Level <= player.Level);
            // The hero's own numbers in one small table (his note 3): what Attack hits for, crit, max HP, max MP. A number that
            // grew on this card (the level, points placed) reads old -> new in green; so does what the stat under the mouse
            // would change. Hit and dodge depend on the monster's DEX too, so they are only in the words under DEX.
            var rows = NumberRows.Length + 1 + (newPerk ? 1 : 0);
            var step = rows > 5 ? 27f : RowStep;
            var y = HeroY - 190 / 2f - 8 - (rows - 1) * step / 2;
            var start = StartNumbers(player, before);
            var cells = new List<(string key, Label from, Label arrow, Label to)>();
            foreach (var (key, label) in NumberRows)
            {
                Ui.Text(root, x0, y, label, 22, ay: 0.5f);
                cells.Add((key, Ui.Text(root, x0 + 180, y, "", 22, Palette.TextDim, false, 1, 0.5f),
                    Ui.Text(root, x0 + 208, y, "→", 22, Palette.TextDim, false, 0.5f, 0.5f),
                    Ui.Text(root, x0 + 236, y, "", 22, Palette.TextGood, true, 0, 0.5f)));
                y += step;
            }
            void Show(Dictionary<string, string> after)
            {
                foreach (var (key, from, arrow, to) in cells)
                {
                    var moved = start[key] != after[key];
                    from.text = moved ? start[key] : after[key];
                    from.style.color = moved ? Palette.TextDim : Palette.Text;
                    arrow.style.display = moved ? DisplayStyle.Flex : DisplayStyle.None;
                    to.text = moved ? after[key] : "";
                }
            }
            Show(Numbers(player));
            Ui.Text(root, x0, y, "HP and MP restored", 20, Palette.TextGood, false, 0, 0.5f);
            y += step;
            // A level that reaches one of the class's perk levels also asks for a pick (one more row of the list).
            if (newPerk)
            {
                Ui.Text(root, x0, y, "New: pick a perk", 22, Palette.TextGold, true, 0, 0.5f);
                y += step;
            }
            // No "Coming up" line: it named the next level's skill, and skills now arrive as books, one at a time.

            // The stat points, placed right here; points placed on this card can be taken back.
            var points = player.Data.StatPoints;
            Ui.Text(root, cx, PointsY, points > 0 ? $"{points} stat point{(points > 1 ? "s" : "")} to place" : "All stat points placed", 19,
                points > 0 ? Palette.TextGold : Palette.TextDim, points > 0, 0.5f, 0.5f);
            // Undo answers to Backspace (a key no action can take), drawn left of it.
            if (undo != null) UiKeys.Fixed(new UiButton(root, cx + 185, PointsY, "Undo", undo, 84, 30, 16), UnityEngine.InputSystem.Key.Backspace, UndoTag, true);
            var stats = player.Stats;
            var good = ColorUtility.ToHtmlStringRGB(Palette.TextGood);
            for (int i = 0; i < Stat.Keys.Length; i++)
            {
                var k = Stat.Keys[i];
                var x = cx + (i - 1.5f) * 158;
                var purpose = StatPurpose(player, k);
                // The stat and, when it grew on this card (level growth and points placed), from -> to with the new value in green.
                var grew = stats[k] != before.Stats[k];
                var from = JsMath.Str(before.Stats[k]);
                var now = JsMath.Str(stats[k]);
                if (points > 0)
                {
                    if (k == player.ClassDef.MainStat) RecommendedMark(root, x, ButtonY - 32);
                    // On the button's sand paper (which keeps its own colors) the paper's green ink.
                    var value = grew ? $"{from} → <color=#{ColorUtility.ToHtmlStringRGB(Felt.Good)}>{now}</color>" : now;
                    // 1-4 (the fight's first four buttons) place a point, drawn on each button.
                    var button = new UiButton(purpose == null ? Dimmed(root) : root, x, ButtonY, $"{Player.StatLabels[k]}  {value}   +", () => placePoint(k), 146, 44, 19);
                    UiKeys.Action(button, "act" + (i + 1));
                    // Under the mouse: the table shows what one more point here would make of the numbers.
                    var stat = k;
                    button.RegisterCallback<PointerEnterEvent>(_ => Show(NumbersWithPoint(player, stat)));
                    button.RegisterCallback<PointerLeaveEvent>(_ => Show(Numbers(player)));
                }
                else
                {
                    var value = grew ? $"{from} → <color=#{good}>{now}</color>" : now;
                    Ui.Text(root, x, ButtonY, $"{Player.StatLabels[k]}  {value}", 20, purpose == null ? Palette.TextDim : Palette.Text, true, 0.5f, 0.5f);
                }
                // What a point gives this hero, in numbers (two short lines at most).
                Ui.Text(root, x, PurposeY, KeepParts(PointWords(player, k)) ?? NoUse, 15, Palette.TextDim, false, 0.5f, 0, wrap: 150, align: TextAnchor.UpperCenter);
            }
            return title;
        }

        /// <summary>The hero's art as a UI picture (feet at x, y): the outfit with the weapon is the world figure's job, so this shows the body.</summary>
        static void HeroPortrait(VisualElement root, Player player, float x, float y, float height)
        {
            var look = player.Look;
            var key = look.Bare?.Select(b => b.Art).FirstOrDefault(Art.Has) ?? Art.Pick(look.Art);
            if (key == null) return;
            var size = Art.Size(Art.Get(key));
            // the paper hero (when it is on) at the same size: the bare art's height is `height`
            if (size.y > 0 && DollHero.For(player) && InventoryPanel.DollPicture(root, x, y, height / size.y) != null) return;
            var w = size.y > 0 ? height * size.x / size.y : height;
            Ui.Image(root, x, y, w, height, key, 0.5f, 1);
        }

        /// <summary>The title's entrance: from twice its size, fading in.</summary>
        public static void TitleIntro(Label title)
        {
            title.style.scale = new Scale(Vector3.one * 2);
            title.style.opacity = 0;
            Anim.Float(0, 1, 0.38f, t =>
            {
                var s = Mathf.LerpUnclamped(2, 1, t);
                title.style.scale = new Scale(new Vector3(s, s, 1));
                title.style.opacity = Mathf.Clamp01(t);
            }, Ease.BackOut);
        }
    }

    /// <summary>
    /// What a hand-in paid, for its one payout card and then the level page (Guild hunts, one or several at once; a story
    /// quest can fill the same).
    /// </summary>
    public class RewardRun
    {
        /// <summary>The card's heading: the hunt's name, or "3 hunts handed in".</summary>
        public string Title;
        /// <summary>The hunts' own pay, added up (a promotion's gold is in `Promotions`).</summary>
        public double Xp, Gold;
        /// <summary>One row per hunt when several were handed in (empty for one: the totals are its pay).</summary>
        public List<RewardRow> Rows = new List<RewardRow>();
        /// <summary>Guild rank points from this hand-in (null: none to show, e.g. a story quest or the top rank).</summary>
        public RankGain Rank;
        /// <summary>Every rank reached, lowest first, each with its gifts: shown on the same card.</summary>
        public List<Guild.PromotionPay> Promotions = new List<Guild.PromotionPay>();
        /// <summary>What the new rank opens, one line ("Rank E: hunts up to Rank D · ..."); null without a promotion.</summary>
        public string Opens;
        public int LevelsGained;
        /// <summary>The hero before the pay landed (the level page shows before -> after).</summary>
        public HeroBefore Before;
        public List<string> NewSkills = new List<string>();
    }

    /// <summary>One hunt's line on the payout card.</summary>
    public class RewardRow
    {
        public string Name;
        public int Rank;
        public double Xp, Gold;
        public int Points;
    }

    public class RankGain
    {
        /// <summary>The rank and its points before the hand-in.</summary>
        public int Rank, PointsBefore;
        /// <summary>Points earned by the whole hand-in.</summary>
        public int Points;
    }

    /// <summary>
    /// The cards after a hand-in, over the dimmed screen: ONE payout card for the lot (each hunt's row, the totals with the
    /// coins, the rank bar filling, a promotion's badge, gifts and what the new rank opens, with confetti), then the level
    /// page once (with its burst) however many levels came (his note 17: five cards had gone by in 9 seconds). Each has
    /// one button; Space, Enter or E press it, Esc too. Hand-ins made while cards are up wait their turn. One shade stays
    /// behind every card of the run, so nothing flashes between them; effects fly on a layer over the paper and under the text.
    /// </summary>
    public static class RewardCards
    {
        class Job
        {
            public RewardRun Run;
            public Action Save, Done;
        }

        class Card
        {
            public UiModal Modal;
            public Action Press;
            public Action<string> Place;
        }

        /// <summary>Seconds a card is up before its key works (the mouse works at once).</summary>
        const float KeysWait = 0.45f;

        static readonly Queue<Job> waiting = new Queue<Job>();
        /// <summary>The finished runs' `done`, run together when the last card of the last run closes (one redraw).</summary>
        static readonly List<Action> finished = new List<Action>();
        static Card card;
        static VisualElement shade;
        static GameScreen owner;

        /// <summary>Whether a run's cards are up on this screen.</summary>
        public static bool Active => owner != null && owner == GameRoot.I.Screen && shade?.panel != null;

        /// <summary>Show a run's cards (after any run still showing). `save` after a stat point is placed; `done` when its last card closes.</summary>
        public static void Show(RewardRun run, Action save, Action done)
        {
            if (!Active)
            {
                waiting.Clear();
                finished.Clear();
                card = null;
                shade = null;
            }
            waiting.Enqueue(new Job { Run = run, Save = save, Done = done });
            if (card == null) Next();
        }

        /// <summary>The card's button, as the button and the keys press it.</summary>
        public static void Press()
        {
            if (Active) card?.Press?.Invoke();
        }

        /// <summary>
        /// Keys while a card is on top. Its button (E, Space, Enter, after a moment so a mashed key can't skip a card unseen)
        /// and the level page's 1-4 and Undo are UiKeys bindings, taken before this; here nothing else (the bag, the map)
        /// opens over a card. True while a card is on top.
        /// </summary>
        public static bool HandleKeys() => Active && card != null && UiModal.Top == card.Modal;

        static void Next()
        {
            card = null;
            if (waiting.Count == 0)
            {
                // The last card is gone: the screen under it redraws once, in this same frame, as the shade lifts.
                var done = finished.ToList();
                finished.Clear();
                foreach (var d in done) d?.Invoke();
                shade?.RemoveFromHierarchy();
                shade = null;
                owner = null;
                return;
            }
            var job = waiting.Peek();
            var screen = GameRoot.I.Screen;
            if (shade == null || shade.panel == null)
            {
                owner = screen;
                shade = Ui.Rect(screen.Root, 0, 0, Design.Width, Design.Height, new Color(0.11f, 0.08f, 0.05f, 0.62f), blocksClicks: true);
                shade.style.opacity = 0;
                Anim.Float(0, 1, 0.15f, v => shade.style.opacity = v, Ease.Linear);
            }
            var run = job.Run;
            // Each step opens a card with its button's label; the last card says "Continue", any before it "Next".
            var steps = new List<Action<Action, string>>();
            steps.Add((next, button) => PayCard(run, next, button));
            if (run.LevelsGained > 0 && run.Before != null) steps.Add((next, button) => LevelCard(run, job.Save, next, button));
            void Step(int i)
            {
                if (i >= steps.Count)
                {
                    waiting.Dequeue();
                    finished.Add(job.Done);
                    Next();
                    return;
                }
                steps[i](() => Step(i + 1), i < steps.Count - 1 || waiting.Count > 1 ? "Next" : "Continue");
            }
            Step(0);
        }

        /// <summary>A card: a modal on the shared shade, its own shade clear; Esc does what its button does.</summary>
        static Card Open(float w, float h, string title, Action next, string button, float buttonY)
        {
            var c = new Card();
            var gone = false;
            // Once, whether the button, a key or Esc (which closes the modal first) got here.
            void Go()
            {
                if (gone) return;
                gone = true;
                if (!c.Modal.Closed) c.Modal.Close();
                next();
            }
            c.Modal = new UiModal(w, h, title, Go, closeButton: false, log: "reward");
            c.Modal.Root.style.backgroundColor = Color.clear;
            c.Press = Go;
            UiKeys.Confirm(new UiButton(c.Modal.Content, w / 2, buttonY, button, Go, 280, 56), KeysWait);
            card = c;
            return c;
        }

        /// <summary>The effects layer: the whole screen, over the card's paper and under its text.</summary>
        static VisualElement FxLayer(UiModal modal)
        {
            var left = (Design.Width - modal.Width) / 2;
            var top = (Design.Height - modal.Height) / 2;
            var layer = new VisualElement { pickingMode = PickingMode.Ignore, name = "card fx" };
            Ui.Place(layer, -left, -top);
            Ui.Size(layer, Design.Width, Design.Height);
            layer.AddToClassList(FeltPass.Keep);
            modal.Panel.Insert(1, layer);
            return layer;
        }

        // --- The pay ---

        /// <summary>A line of a promotion's gifts.</summary>
        const float GiftLine = 40;

        /// <summary>A label set in a flex row (Ui.Text places absolutely).</summary>
        static Label Flow(Label l, float gap)
        {
            l.style.position = Position.Relative;
            l.style.left = l.style.top = 0;
            l.style.marginRight = gap;
            return l;
        }

        /// <summary>A promotion's gifts, stacking ones as "x2" (gear never stacks).</summary>
        static List<(ItemGrant g, int qty)> Gifts(List<Guild.PromotionPay> promotions)
        {
            var shown = new List<(ItemGrant g, int qty)>();
            foreach (var g in promotions.SelectMany(p => p.Items))
            {
                var def = Db.Item(g.ItemId);
                var same = def.IsGear ? -1 : shown.FindIndex(e => e.g.ItemId == g.ItemId);
                if (same >= 0) shown[same] = (shown[same].g, shown[same].qty + 1);
                else shown.Add((g, 1));
            }
            return shown;
        }

        /// <summary>
        /// The one payout card for a hand-in (one hunt or several): a row per hunt when there are several, the totals
        /// counting up with the coins, the rank bar filling from before to after (a promotion pops the next badge and the
        /// new rank's bar starts), then what the new rank opens and its gifts.
        /// </summary>
        static void PayCard(RewardRun run, Action next, string button)
        {
            const float w = 700, rowStep = 40;
            var rank = run.Rank;
            var promoGold = run.Promotions.Sum(p => p.Gold);
            var gifts = Gifts(run.Promotions);
            // Laid out from the top down.
            const float rowsTop = 86;
            var y = rowsTop;
            if (run.Rows.Count > 0) y += run.Rows.Count * rowStep + 16;
            var totalsY = y + 30;
            y = totalsY + 34;
            float pointsY = 0, barY = 0, opensY = 0, giftsY = 0;
            var giftLines = 0;
            if (rank != null)
            {
                pointsY = y + 22;
                barY = pointsY + 46;
                y = barY + 20;
            }
            if (run.Promotions.Count > 0)
            {
                opensY = y + 30;
                y = opensY + 12;
                if (gifts.Count > 0 || promoGold > 0)
                {
                    // Three gifts to a line (two promotions at once can bring seven).
                    giftLines = (gifts.Count + (promoGold > 0 ? 1 : 0) + 2) / 3;
                    giftsY = y + 30;
                    y = giftsY + 18 + (giftLines - 1) * GiftLine;
                }
            }
            var buttonY = y + 58;
            var h = buttonY + 54;
            var c = Open(w, h, run.Title, next, button, buttonY);
            var box = c.Modal.Content;
            var fx = FxLayer(c.Modal);
            var left = (Design.Width - w) / 2;
            var top = (Design.Height - h) / 2;

            // The hunts, one row each: its rank, its name, what it paid.
            for (int i = 0; i < run.Rows.Count; i++)
            {
                var r = run.Rows[i];
                var ry = rowsTop + i * rowStep + rowStep / 2;
                var line = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(line, 0, 0);
                Ui.Size(line, w, h);
                box.Add(line);
                GuildPanel.RankBadge(line, 62, ry, r.Rank, 28);
                var name = Ui.Text(line, 88, ry, r.Name, 19, Palette.Text, true, 0, 0.5f);
                name.style.maxWidth = 330;
                name.style.overflow = Overflow.Hidden;
                name.style.textOverflow = TextOverflow.Ellipsis;
                var chips = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(chips, w - 44, ry, 1, 0.5f);
                chips.style.flexDirection = FlexDirection.Row;
                chips.style.alignItems = Align.Center;
                void Chip(Label l, bool last = false)
                {
                    if (!last) l.style.marginRight = 6;
                    chips.Add(l);
                }
                var hasPoints = r.Points > 0 && rank != null;
                Chip(Felt.Chip($"+{JsMath.Str(r.Xp)} XP", Palette.Xp, 15, 1));
                Chip(Felt.Chip($"+{JsMath.Str(r.Gold)} g", Palette.Gold, 15, 2), !hasPoints);
                if (hasPoints)
                    Chip(Felt.Chip($"+{r.Points} rank pt{(r.Points > 1 ? "s" : "")}", GuildPanel.RankColors.TryGetValue(Guild.RankId(rank.Rank + 1), out var pc) ? pc : Palette.Xp, 15, 3), true);
                line.Add(chips);
                line.style.opacity = 0;
                Anim.Float(0, 1, 0.2f, a => line.style.opacity = a, Ease.Linear, 0.05f + i * 0.12f);
            }
            if (run.Rows.Count > 0) Ui.Rect(box, 40, rowsTop + run.Rows.Count * rowStep + 6, w - 80, 2, PanelKit.WithAlpha(Palette.PanelBorder, 0.5f));

            // The totals: XP, and the gold behind a coin; the coins pop out of the card's middle and drop into it.
            var xp = Ui.Text(box, w / 2 - 130, totalsY, "+0 XP", 34, Palette.TextGood, true, 0.5f, 0.5f);
            float coinX = w / 2 + 44, coinY = totalsY + 2;
            var coin = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(coin, coinX - 19, coinY - 19);
            Ui.Size(coin, 38, 38);
            coin.style.backgroundImage = new StyleBackground(Fx.Get(Fx.Tex.Coin));
            coin.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            box.Add(coin);
            var gold = Ui.Text(box, coinX + 28, totalsY, "+0 gold", 34, Palette.TextGold, true, 0, 0.5f);
            var countFrom = 0.25f + run.Rows.Count * 0.12f;
            CountUp(xp, run.Xp, " XP", countFrom);
            CountUp(gold, run.Gold, " gold", countFrom + 0.25f);
            if (run.Gold > 0)
                Anim.After(countFrom - 0.05f, () => Coins(fx, new Vector2(left + w / 2, top + totalsY + 44), new Vector2(left + coinX, top + coinY), (int)Math.Ceiling(run.Gold / 6),
                    () => Anim.Float(1, 1.2f, 0.06f, s => coin.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true)));

            // A promotion: what the new rank opens and its gifts, shown when the badge pops.
            var promo = new VisualElement { pickingMode = PickingMode.Ignore, name = "promotion" };
            Ui.Place(promo, 0, 0);
            Ui.Size(promo, w, h);
            box.Add(promo);
            promo.style.opacity = 0;
            if (run.Promotions.Count > 0)
            {
                Ui.Text(promo, w / 2, opensY, run.Opens ?? $"Promoted to Rank {run.Promotions[run.Promotions.Count - 1].Rank}", 19, Palette.TextGold, true, 0.5f, 0.5f);
                if (giftsY > 0)
                {
                    // Each gift is its icon and its name; they wrap three to a line, centered.
                    var row = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(row, 40, giftsY - GiftLine / 2);
                    Ui.Size(row, w - 80, giftLines * GiftLine);
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.flexWrap = Wrap.Wrap;
                    row.style.justifyContent = Justify.Center;
                    row.style.alignContent = Align.FlexStart;
                    promo.Add(row);
                    VisualElement Gift()
                    {
                        var gift = new VisualElement { pickingMode = PickingMode.Ignore };
                        gift.style.flexDirection = FlexDirection.Row;
                        gift.style.alignItems = Align.Center;
                        gift.style.height = GiftLine;
                        gift.style.marginLeft = gift.style.marginRight = 11;
                        row.Add(gift);
                        var hold = new VisualElement { pickingMode = PickingMode.Ignore };
                        Ui.Size(hold, 34, 34);
                        hold.style.marginRight = 6;
                        gift.Add(hold);
                        return gift;
                    }
                    if (promoGold > 0)
                    {
                        var g = Gift();
                        g[0].style.backgroundImage = new StyleBackground(Fx.Get(Fx.Tex.Coin));
                        Flow(Ui.Text(g, 0, 0, $"+{JsMath.Str(promoGold)} gold", 18, Palette.TextGold, true), 0);
                    }
                    foreach (var (grant, qty) in gifts)
                    {
                        var def = Db.Item(grant.ItemId);
                        var info = ItemUi.GradeInfo(def, grant.Traits());
                        var g = Gift();
                        ItemUi.DrawItemIcon(g[0], 17, 17, 34, def);
                        // Gear in its grade's color (plain gear and potions in ink, not the grey a plain grade gets).
                        var color = info.Sigil != null ? info.NameColor : info.Tier == "standard" || !def.IsGear ? Palette.Text : info.TextColor;
                        Flow(Ui.Text(g, 0, 0, $"{ItemUi.ItemName(def, grant.Traits())}{(qty > 1 ? $" x{qty}" : "")}", 18, color, true), 0);
                    }
                }
            }
            var promoShown = false;
            void ShowPromotion()
            {
                if (promoShown || run.Promotions.Count == 0 || box.panel == null) return;
                promoShown = true;
                Anim.Float(0, 1, 0.3f, a => promo.style.opacity = a, Ease.Linear);
                Sfx.Play("levelup");
                Confetti(fx);
            }

            if (rank == null)
            {
                Anim.After(1.2f, ShowPromotion);
                return;
            }
            // Rank points: your rank's badge, the bar to the next rank, the next rank's badge. Several stages when the
            // points carry over a promotion: each fills to the brim, the next badge pops, then the new rank's bar.
            const float barW = 340;
            var bx = w / 2 - barW / 2;
            if (rank.Points <= 0 || Guild.PointsToNext(rank.Rank) <= 0)
            {
                GuildPanel.RankBadge(box, bx - 46, barY, rank.Rank, 52);
                Ui.Text(box, bx, barY, rank.Points > 0 ? $"+{rank.Points} rank point{(rank.Points == 1 ? "" : "s")}" : "No rank points", 24,
                    rank.Points > 0 ? Palette.TextGood : Palette.TextDim, true, 0, 0.5f);
                return;
            }
            Ui.Text(box, w / 2, pointsY, $"+{rank.Points} rank point{(rank.Points == 1 ? "" : "s")}", 24, Palette.TextGood, true, 0.5f, 0.5f);
            var stages = new List<(int rank, int from, int to)>();
            {
                int cur = rank.Rank, from = rank.PointsBefore, toCome = rank.Points;
                while (toCome > 0 && Guild.PointsToNext(cur) > 0)
                {
                    var toNext = Guild.PointsToNext(cur);
                    var to = Math.Min(from + toCome, toNext);
                    stages.Add((cur, from, to));
                    toCome -= to - from;
                    if (to < toNext) break;
                    cur += 1;
                    from = 0;
                }
                // Promoted with nothing left over: the new rank's empty bar (or the top rank) closes the run.
                var last = stages[stages.Count - 1];
                if (last.to >= Guild.PointsToNext(last.rank)) stages.Add((cur, 0, 0));
            }
            var rankLayer = new VisualElement { pickingMode = PickingMode.Ignore, name = "rank" };
            Ui.Place(rankLayer, 0, 0);
            Ui.Size(rankLayer, w, h);
            box.Add(rankLayer);
            VisualElement nextBadge = null;
            UiBar bar = null;
            void Draw(int r, int points, bool pop)
            {
                rankLayer.Clear();
                var mine = GuildPanel.RankBadge(rankLayer, bx - 46, barY, r, 52);
                if (pop)
                {
                    mine.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                    Anim.Float(1, 1.35f, 0.14f, s => mine.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true);
                }
                var toNext = Guild.PointsToNext(r);
                if (toNext <= 0)
                {
                    bar = null;
                    nextBadge = null;
                    Ui.Text(rankLayer, bx, barY, "The highest rank there is", 22, Palette.TextGold, true, 0, 0.5f);
                    return;
                }
                nextBadge = GuildPanel.RankBadge(rankLayer, bx + barW + 46, barY, r + 1, 40);
                nextBadge.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                bar = new UiBar(rankLayer, bx, barY, barW, 26, GuildPanel.RankColors.TryGetValue(Guild.RankId(r + 1), out var rc) ? rc : Palette.Xp);
                bar.SetValue(points, toNext, false);
            }
            void Stage(int i, float delay)
            {
                Anim.After(delay, () =>
                {
                    if (box.panel == null) return;
                    var s = stages[i];
                    if (i > 0) Draw(s.rank, s.from, true);
                    if (bar == null || s.to == s.from) return;
                    var toNext = Guild.PointsToNext(s.rank);
                    bar.SetValue(s.to, toNext);
                    if (s.to < toNext) return;
                    // Filled to the brim: the next rank's badge pops, then its own bar comes up.
                    var badge = nextBadge;
                    Anim.After(0.45f, () =>
                    {
                        if (box.panel == null) return;
                        Sfx.Play("coin");
                        Anim.Float(1, 1.35f, 0.12f, sc => badge.style.scale = new Scale(new Vector3(sc, sc, 1)), Ease.Linear, yoyo: true);
                        Stars(fx, left + bx + barW + 46, top + barY, 10, 160, new[] { Design.Hex(0xffd75e), Color.white });
                    });
                    if (i + 1 < stages.Count)
                        Anim.After(0.75f, () =>
                        {
                            ShowPromotion();
                            Stage(i + 1, 0);
                        });
                });
            }
            Draw(stages[0].rank, stages[0].from, false);
            Stage(0, countFrom + 0.35f);
        }

        static void CountUp(Label text, double to, string suffix, float delay)
        {
            text.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            Anim.Float(0, (float)to, 0.5f, v => text.text = $"+{Math.Round(v)}{suffix}", Ease.CubicOut, delay).OnComplete(() =>
            {
                text.text = $"+{JsMath.Str(to)}{suffix}";
                Anim.Float(1, 1.2f, 0.09f, s => text.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true);
            });
        }

        // --- The level page ---

        static void LevelCard(RewardRun run, Action save, Action next, string button)
        {
            // The result screen's sheet: 720 x 520, so the page's screen coordinates land as they do after a fight.
            var c = Open(720, 520, "", next, button, 478);
            var modal = c.Modal;
            var page = new VisualElement { pickingMode = PickingMode.Ignore, name = "level page" };
            Ui.Place(page, -(Design.Width - 720) / 2, -(Design.Height - 520) / 2);
            Ui.Size(page, Design.Width, Design.Height);
            modal.Content.Insert(0, page);
            var fx = FxLayer(modal);
            var player = Session.Player;
            // The points placed on this card, last on top: Undo takes them back free while it is open.
            var placed = new List<string>();

            void Draw(bool intro)
            {
                page.Clear();
                var title = LevelUpPage.Draw(page, player, run.Before, Place, placed.Count > 0 ? Undo : (Action)null);
                if (!intro) return;
                LevelUpPage.TitleIntro(title);
                LevelBurst(fx, LevelUpPage.HeroX, LevelUpPage.HeroY);
                Confetti(fx);
                Sfx.Play("levelup");
            }
            void Place(string stat)
            {
                if (modal.Closed || !player.SpendStatPoint(stat)) return;
                placed.Add(stat);
                save?.Invoke();
                Sfx.Menu("equip");
                Draw(false);
            }
            void Undo()
            {
                if (modal.Closed || placed.Count == 0) return;
                var stat = placed[placed.Count - 1];
                placed.RemoveAt(placed.Count - 1);
                if (player.RefundStatPoint(stat)) save?.Invoke();
                Draw(false);
            }
            c.Place = Place;
            Draw(true);
        }

        // --- Effects (fx.ts's coin shower, confetti and level burst, as UI pieces so they show over the board) ---

        /// <summary>An effect texture at `scale` times its own size (as Fx draws it: its texels / 2), so a confetti leaf stays a thin oval.</summary>
        static VisualElement Bit(VisualElement layer, Fx.Tex tex, float scale, Color tint)
        {
            var sprite = Fx.Get(tex);
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            Ui.Size(e, sprite.rect.width / 2 * scale, sprite.rect.height / 2 * scale);
            e.style.backgroundImage = new StyleBackground(sprite);
            e.style.unityBackgroundImageTintColor = tint;
            e.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            layer.Add(e);
            return e;
        }

        /// <summary>Center an effect piece on (x, y).</summary>
        static void Put(VisualElement e, float x, float y)
        {
            e.style.left = x - e.style.width.value.value / 2;
            e.style.top = y - e.style.height.value.value / 2;
        }

        /// <summary>Coins pop out of `from`, then fly into `to`, a coin sound and a twinkle as each lands.</summary>
        static void Coins(VisualElement layer, Vector2 from, Vector2 to, int count, Action onLand = null)
        {
            if (layer.panel == null) return;
            var n = Mathf.Clamp(count, 1, 14);
            for (int i = 0; i < n; i++)
            {
                var coin = Bit(layer, Fx.Tex.Coin, 1, Color.white);
                Put(coin, from.x, from.y);
                coin.style.scale = new Scale(Vector3.zero);
                float popX = from.x + UnityEngine.Random.Range(-110f, 110f), popY = from.y + UnityEngine.Random.Range(-70f, -10f);
                Anim.Float(0, 1, 0.26f, t =>
                {
                    Put(coin, Mathf.LerpUnclamped(from.x, popX, t), Mathf.LerpUnclamped(from.y, popY, t));
                    var s = Mathf.LerpUnclamped(0, 1.3f, t);
                    coin.style.scale = new Scale(new Vector3(s, s, 1));
                }, Ease.BackOut);
                Anim.Float(0, 1, 0.48f, t =>
                {
                    Put(coin, Mathf.LerpUnclamped(popX, to.x, t), Mathf.LerpUnclamped(popY, to.y, t));
                    var s = Mathf.LerpUnclamped(1.3f, 0.7f, t);
                    coin.style.scale = new Scale(new Vector3(s, s, 1));
                }, Ease.CubicIn, 0.38f + i * 0.045f).OnComplete(() =>
                {
                    coin.RemoveFromHierarchy();
                    if (layer.panel == null) return;
                    Sfx.Play("coin");
                    onLand?.Invoke();
                    Stars(layer, to.x, to.y, 3, 100, new[] { Design.Hex(0xffd75e) }, 0.3f, 0.6f);
                });
            }
        }

        /// <summary>Stars flung out of (x, y), falling a little and shrinking away.</summary>
        static void Stars(VisualElement layer, float x, float y, int count, float speed, Color[] colors, float life = 0.9f, float scale = 1,
            float angleFrom = 0, float angleTo = 360, float gravity = 200)
        {
            if (layer.panel == null) return;
            for (int i = 0; i < count; i++)
            {
                var star = Bit(layer, Fx.Tex.Star, scale, colors[UnityEngine.Random.Range(0, colors.Length)]);
                var a = UnityEngine.Random.Range(angleFrom, angleTo) * Mathf.Deg2Rad;
                var v = UnityEngine.Random.Range(speed * 0.35f, speed);
                float vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v;
                var spin = UnityEngine.Random.Range(-360f, 360f);
                var lifeI = life * UnityEngine.Random.Range(0.75f, 1.1f);
                Put(star, x, y);
                Anim.Float(0, 1, lifeI, t =>
                {
                    var s = t * lifeI;
                    Put(star, x + vx * s, y + vy * s + gravity * s * s / 2);
                    star.style.scale = new Scale(Vector3.one * (1 - t));
                    star.style.rotate = new Rotate(spin * t);
                }, Ease.Linear).OnComplete(star.RemoveFromHierarchy);
            }
        }

        /// <summary>Confetti rain over the whole screen.</summary>
        static void Confetti(VisualElement layer)
        {
            if (layer.panel == null) return;
            long[] tints = { 0xf1c40f, 0xe74c3c, 0x3498db, 0x2ecc71, 0x9b59b6, 0xffffff };
            for (int i = 0; i < 60; i++)
            {
                var bit = Bit(layer, Fx.Tex.Leaf, UnityEngine.Random.Range(0.6f, 1.1f), Design.Hex(tints[UnityEngine.Random.Range(0, tints.Length)]));
                float x = UnityEngine.Random.Range(0f, Design.Width), vx = UnityEngine.Random.Range(-60f, 60f), vy = UnityEngine.Random.Range(120f, 320f);
                const float life = 2.6f;
                Put(bit, x, -20);
                Anim.Float(0, 1, life, t =>
                {
                    var s = t * life;
                    Put(bit, x + vx * s, -20 + vy * s);
                    bit.style.rotate = new Rotate(720 * t);
                    bit.style.opacity = t > 0.85f ? (1 - t) / 0.15f : 1;
                }, Ease.Linear).OnComplete(bit.RemoveFromHierarchy);
            }
        }

        /// <summary>A golden pillar of light on the hero, a ring and stars thrown up.</summary>
        static void LevelBurst(VisualElement layer, float x, float y)
        {
            if (layer.panel == null) return;
            var pillar = new VisualElement { pickingMode = PickingMode.Ignore };
            pillar.style.position = Position.Absolute;
            pillar.style.backgroundImage = new StyleBackground(Fx.Get(Fx.Tex.Soft));
            pillar.style.unityBackgroundImageTintColor = Design.Hex(0xffd75e);
            layer.Add(pillar);
            void Shape(float sx, float sy, float alpha)
            {
                float pw = 32 * sx, ph = 32 * sy;
                pillar.style.left = x - pw / 2;
                pillar.style.top = y - 180 - ph / 2;
                Ui.Size(pillar, pw, ph);
                pillar.style.opacity = alpha;
            }
            Shape(0.5f, 0.5f, 0);
            Anim.Float(0, 1, 0.26f, t => Shape(Mathf.LerpUnclamped(0.5f, 4, t), Mathf.LerpUnclamped(0.5f, 18, t), 0.9f * t), Ease.CubicOut)
                .OnComplete(() => Anim.Float(0, 1, 0.9f, t => Shape(Mathf.LerpUnclamped(4, 2.5f, t), 18, 0.9f * (1 - t)), Ease.Linear)
                    .OnComplete(pillar.RemoveFromHierarchy));
            var ring = Bit(layer, Fx.Tex.Ring, 1, Design.Hex(0xffc93c));
            Put(ring, x, y);
            Anim.Float(0, 1, 0.5f, t =>
            {
                ring.style.scale = new Scale(new Vector3(1 + 3 * t, (1 + 3 * t) * 0.35f, 1));
                ring.style.opacity = 1 - t;
            }, Ease.CubicOut).OnComplete(ring.RemoveFromHierarchy);
            Stars(layer, x, y - 120, 30, 420, new[] { Design.Hex(0xffe066), Design.Hex(0xffb300), Design.Hex(0xf5a623) }, 1.2f, 1.2f, 200, 340, 300);
        }
    }
}
