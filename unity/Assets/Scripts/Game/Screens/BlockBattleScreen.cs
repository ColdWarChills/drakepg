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
    /// One block fight: a stop of a road (a chain of monsters; the next walks in when one falls), or the old single fight.
    /// The HUD follows the monster in front from its arrival; statuses are icon chips with their seconds. When the fight
    /// is over a card in the screen's own sheet says what comes next: the next stop, the campfire, the chest, or the fall.
    /// </summary>
    public sealed class BlockBattleScreen : GameScreen
    {
        public readonly BlockFight Fight;
        /// <summary>The road this fight is a stop of (null: a single fight).</summary>
        public readonly BlockRoad Road;
        /// <summary>The fight a map started (null: the road test or a menu fight): its setup and its end (BlockMapFight.cs).</summary>
        public readonly MapFight Map;
        BlockEffects fx;
        // The campfire's stage (the road at its camp: no fight runs on this screen).
        BlockCamp camp;
        // A card's Go on was pressed: the hero is walking off (one press only).
        bool leaving;
        BlockRow row;
        FeltBar hp, enemy;
        VisualElement swing, cast, castBack, window, tint, overlay, pips;
        Label clock, move, phase, enemyName, enemyLevel, weakText;
        UiButton mode;
        readonly VisualElement[] statusRows = new VisualElement[2];
        readonly string[] last = new string[2];
        readonly List<(Label label, Func<double> left)>[] chips = { new List<(Label, Func<double>)>(), new List<(Label, Func<double>)>() };
        double oldHp = -1, oldEnemy = -1;
        // The monster in front the sheet shows (a new one takes the sheet once it has walked in), and the line its pips show.
        Battle shownFront;
        string shownPips;
        // Every monster that has stood behind the front: when it steps up it needs no "Next" sign or walk-in bar.
        readonly HashSet<Battle> seenBehind = new HashSet<Battle>();
        bool SteppedUp => seenBehind.Contains(Fight.Battle);
        MonsterDef shown;
        double shownMax;
        bool ended, paused, slowing, gaveUp;
        string ClassId => Fight.Hero.Data.ClassId;
        static readonly Color Gold = Design.Hex(0xffdb82), Ice = Design.Hex(0x9df6ff), Honey = Design.Hex(0xffdb79);
        /// <summary>The card shown at the end, by its words (the drive helper reads it).</summary>
        public string CardTitle { get; private set; }
        /// <summary>The card's buttons by their words (the drive helper clicks through these).</summary>
        public readonly Dictionary<string, Action> Clicks = new Dictionary<string, Action>();

        public BlockBattleScreen(string hero, string monster, bool board = false, IRng rolls = null)
        {
            Fight = new BlockFight(hero, monster, board, rolls);
        }

        /// <summary>The stop a road is at.</summary>
        public BlockBattleScreen(BlockRoad road)
        {
            Road = road;
            Fight = road.Fight;
        }

        /// <summary>A fight a map started, against one monster, with the hero as he stands.</summary>
        public BlockBattleScreen(MapFight map)
        {
            Map = map;
            Fight = map.Fight;
        }

        readonly BuildTrial trial;
        readonly Player campaign;
        public BlockBattleScreen(OpeningRun stage, Player player = null)
        {
            campaign = player;
            Fight = stage.Start(player);
            waitingForPlay = true;
        }

        Label wave;
        static readonly Dictionary<OpeningRun, double> bestTimes = new Dictionary<OpeningRun, double>();
        bool waitingForPlay;
        Label linkTag, linkHelp;
        double linkUntil;
        string linkMove;
        public BlockBattleScreen(BuildTrial example)
        {
            trial = example;
            Fight = example.Start();
            waitingForPlay = trial.Link.Rule != "parry";
        }

        internal BlockRow Row => row;

        public override void Enter()
        {
            var f = Fight;
            if (Road != null && Road.Stage == "camp")
            {
                EnterCamp();
                return;
            }
            // The end fight of a road (a single fight: a boss) gets the arrival banner and the slow last blow.
            bool end = Road != null ? Road.Step == Road.Def.Stops.Count + 1 : f.Enemy.Def.Boss;
            fx = new BlockEffects(World, Root, f, end);
            tint = Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x397cd4, .25f));
            // UiButton accepts every pointer button. Keep right mouse exclusively for Focus here.
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            HeroPlate(f.Hero);

            Felt.MakePatch(Root, 836, 16, 430, 122, 12, blocksClicks: false);
            enemyName = Ui.Text(Root, 856, 43, "", 29, Felt.Text, false, 0, .5f);
            Fonts.Title(enemyName);
            enemyLevel = Ui.Text(Root, 1244, 44, "", 19, Felt.Bad, true, 1, .5f);
            enemy = new FeltBar(Root, 877, 80, 368, 26, Felt.Hp, "", 22, 17);
            Felt.Token(Root, 868, 80, 37, Felt.Heart, Felt.Red, 1, Felt.Groove);
            weakText = Ui.Text(Root, 853, 113, "", 18, Felt.Text, true, 0, .5f);
            pips = new VisualElement { pickingMode = PickingMode.Position, name = "chain" };
            Root.Add(pips);
            phase = Ui.Text(Root, 1243, 113, "", 17, Felt.Bad, true, 1, .5f);
            for (int i = 0; i < 2; i++)
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore, name = i == 0 ? "hero-statuses" : "foe-statuses" };
                Ui.Place(r, i == 0 ? 18 : 836, 146);
                Ui.Size(r, 430, 30);
                r.style.flexDirection = FlexDirection.Row;
                r.style.justifyContent = i == 0 ? Justify.FlexStart : Justify.FlexEnd;
                r.style.alignItems = Align.Center;
                Root.Add(r);
                statusRows[i] = r;
            }
            new UiButton(Root, 501, 44, "Pause", Pause, 94, 41, 20);
            if (f.RunStage != null)
            {
                var strip = Ui.Rect(Root, 556, 23, 268, 42, Design.Hex(0x182922, .91f), 6);
                wave = Ui.Text(strip, 99, 21, "", 18, Gold, true, .5f, .5f);
                clock = Ui.Text(strip, 231, 21, "", 22, Felt.Cream, true, .5f, .5f);
            }
            else
            {
                Ui.Rect(Root, 557, 24, 78, 40, Design.Hex(0x182922, .76f), 5);
                clock = Ui.Text(Root, 596, 44, "0:00", 25, Felt.Cream, true, .5f, .5f, stroke: true);
                mode = new UiButton(Root, 730, 44, "", () => { if (!ended && !paused) { f.Toggle(); if (trial == null) BlockMode.Board = f.Board; } }, 176, 41, 19);
                Tooltip.Attach(mode, "Switch Special mode", "Pocket keeps the blocks you stored. Board uses three neighbours in the row.");
            }
            castBack = Ui.Rect(Root, 796, 181, 308, 33, Design.Hex(0x231e21, .94f), 6, 2, Felt.Sand);
            cast = Ui.Rect(Root, 800, 185, 0, 25, Felt.Leaf, 3);
            window = Ui.Rect(Root, 1040, 185, 0, 25, Design.Hex(0xffda73, .42f), 1, 2, Gold);
            move = Ui.Text(Root, 811, 197, "", 18, Felt.Cream, true, 0, .5f, stroke: true);
            if (Road != null)
            {
                // Where he is on the road: the stop's name, top middle.
                var place = Ui.Text(Root, 640, 96, $"{Road.Def.Name} {(Road.Tier == 1 ? "I" : "II")}   ·   {Road.Place.Name}", 18, Felt.Cream, true, .5f, .5f, stroke: true);
                place.name = "place";
            }
            if (f.Enemy.Def.Tower is TowerFight tower)
            {
                var flight = Tower.FlightOf(tower.Floor);
                var strip = Felt.MakePatch(Root, 488, 78, 304, 53, 29, Felt.Patch.Button(Felt.NavyDark), -1).Content;
                Fonts.Title(Ui.Text(strip, 152, 15, $"{flight.Name}   ·   {tower.Floor:00}", 19, Felt.Cream, false, .5f, .5f));
                var twists = tower.Twists.Select(Db.Twist).ToList();
                var line = string.Join("  ·  ", twists.Select(t => t.Name));
                var tag = Ui.Text(strip, 152, 37, line, line.Length > 31 ? 13 : 15, Felt.Sand, true, .5f, .5f);
                Tooltip.Attach(tag, "Floor twists", string.Join("\n", twists.Select(BlockMain.TwistText)));
            }
            // Stages need the same panel for the first press and Defend, even with a basic weapon.
            if (f.Link != null || f.RunStage != null || f.Necromancer || f.Kit.Ranger)
            {
                // The Spire needs the centre for the floor's twists.
                bool side = f.Enemy.Def.Tower != null || Road != null;
                int width = side ? 430 : 366;
                var tag = Ui.Rect(Root, side ? 18 : 457, side ? 177 : 77, width, 59, Design.Hex(0x192132, .92f), 7, 2, Felt.Sand);
                linkTag = Ui.Text(tag, width / 2, 13, "", 17, Honey, true, .5f, .5f);
                linkHelp = Ui.Text(tag, width / 2, 37, "", 15, Felt.Cream, false, .5f, .5f, width - 18, align: TextAnchor.MiddleCenter);
                if (f.Link != null) Tooltip.Attach(tag, f.Link.Name, f.Link.Text);
            }
            // Deal the whole line before the first click, with no free attacks against the player.
            if (f.Crowd) fx.Show(f.Advance(0, false));
            row = new BlockRow(Root, f, Act);
            ShowEnemy();
            UpdateHud(0);
            Map?.Entered(this);
        }

        // The hero's sheet, top left: name, weapon, HP bar and the swing bar.
        void HeroPlate(Player p)
        {
            Felt.MakePatch(Root, 14, 16, 420, 122, 11, blocksClicks: false);
            string hero = Fight.Kit.Ranger ? "Ranger" : Fight.Necromancer ? "Necromancer" : p.Name;
            Fonts.Title(Ui.Text(Root, 34, 43, hero + $"   <size=19>Lv {p.Level}</size>", Fight.Necromancer ? 23 : 29, Felt.Text, false, 0, .5f));
            Ui.Text(Root, 410, 44, p.Weapon?.Name ?? "", Fight.Necromancer ? 15 : 18, Felt.TextDim, true, 1, .5f);
            hp = new FeltBar(Root, 52, 80, 359, 26, Felt.Hp, "", 21, 17);
            Felt.Token(Root, 44, 80, 37, Felt.Heart, Felt.Red, 1, Felt.Groove);
            Felt.Icon(Root, 31, 100, 25, "sword");
            Ui.Rect(Root, 60, 106, 351, 12, Felt.Groove, 3);
            swing = Ui.Rect(Root, 62, 108, 347, 8, Design.Hex(0xe4ae4f), 2);
        }

        // The campfire: its stage, the hero's sheet, the rest (the HP bar fills from where the last stop left it), then
        // the camp card. Nothing of the fight runs here.
        void EnterCamp()
        {
            ended = true;
            var hero = Road.Hero;
            camp = new BlockCamp(World, Road);
            HeroPlate(hero);
            swing.style.width = 0;
            double from = Road.StopHp.Count > 0 ? Road.StopHp[Road.StopHp.Count - 1] : hero.MaxHp;
            hp.SetValue(from, hero.MaxHp);
            var place = Ui.Text(Root, 640, 96, $"{Road.Def.Name} {(Road.Tier == 1 ? "I" : "II")}   ·   {Road.Place.Name}", 18, Felt.Cream, true, .5f, .5f, stroke: true);
            place.name = "place";
            camp.Rest(u => hp.SetValue(Math.Round(from + (hero.MaxHp - from) * u), hero.MaxHp), CampCard);
        }

        // A card's Go on: the hero walks off to the right first, then the next screen (one press only).
        void Onward(Action go)
        {
            if (leaving) return;
            leaving = true;
            overlay?.RemoveFromHierarchy();
            overlay = null;
            CardTitle = null;
            if (camp != null) camp.Leave(go);
            else fx.Leave(go);
        }

        // The monster in front, from its arrival: name, level, Weak line, HP bar and the chain's pips.
        void ShowEnemy()
        {
            var f = Fight;
            shown = f.Enemy.Def;
            shownMax = f.Enemy.MaxHp;
            shownFront = f.Battle;
            var m = shown;
            enemyName.text = m.Name;
            enemyName.style.fontSize = m.Name.Length > 18 ? 24 : 29;
            enemyLevel.text = $"Lv {m.Level}" + (m.Boss ? "   Boss" : "");
            var weak = (m.Resists ?? new Dictionary<string, double>()).Where(r => r.Value < 0).Select(r => Db.Data.ElementLabels[r.Key]).ToList();
            // Weak spots besides elements go on the same line (Blunt kinds hit harder, Poison ticks bigger).
            if ((m.WeakTo?.Blunt ?? 0) > 0) weak.Add("Blunt");
            if ((m.WeakTo?.Poison ?? 0) > 0) weak.Add("Poison");
            weakText.text = weak.Count > 0 ? "Weak: " + string.Join(", ", weak) : "";
            oldEnemy = -1;
            shownPips = null;
            Pips();
        }

        // The line as it stands, one pip a monster: the beaten (dim), the one in front (filled), the ones in sight behind it
        // (a ring with a dot), the ones still waiting past the edge (an empty ring). Redrawn when any of these changes.
        void Pips()
        {
            var f = Fight;
            int n = f.Chain.Count, sight = Math.Max(0, f.Line.Count - 1), wait = f.Waiting;
            int beaten = Math.Max(0, n - f.Line.Count - wait);
            string key = $"{beaten}|{sight}|{wait}";
            if (key == shownPips) return;
            shownPips = key;
            pips.Clear();
            // The opening's stream is too long for a pip each (16-18): its count is on the top strip ("5 of 17 down").
            if (n > 1 && f.RunStage == null)
            {
                const float size = 13, step = 19;
                float x0 = 1244 - step * (n - 1) - size;
                Ui.Place(pips, x0 - 4, 104);
                Ui.Size(pips, step * (n - 1) + size + 8, 22);
                for (int i = 0; i < n; i++)
                {
                    bool done = i < beaten, now = i == beaten, seen = i > beaten && i <= beaten + sight;
                    Ui.Rect(pips, 4 + step * i, 4, size, size, done ? Felt.TextDim : now ? Felt.Bad : new Color(0, 0, 0, 0), size / 2, 2,
                        done ? Felt.TextDim : Felt.Bad);
                    if (seen) Ui.Rect(pips, 4 + step * i + 3.5f, 7.5f, size - 7, size - 7, Felt.Bad, (size - 7) / 2);
                }
                string body = sight > 0 ? $"Behind it: {string.Join(", ", f.Line.Skip(1).Select(b => b.Enemy.Def.Name))}" : "None behind it";
                body += wait > 0 ? $"\nStill to come: {wait}" : "\nNone still to come";
                Tooltip.Attach(pips, $"{sight + 1} in sight   ·   {n - beaten} left of {n}", body);
                phase.style.left = x0 - 14;
            }
            else
            {
                Ui.Size(pips, 0, 0);
                phase.style.left = 1243;
            }
        }

        void Act(Func<bool> action)
        {
            if (ended || paused || !InputEnabled || NoteBox.Busy) return;
            Fight.Events.Clear();
            if (action())
            {
                waitingForPlay = false;
                Process();
                // A second press can arrive before the next Tick, including during hit-stop.
                if (Fight.FastHand && !ended) row.Tick(0);
            }
            else Sfx.Play("denied");
        }

        void Process()
        {
            // Every event goes to the stage: what happened to the ones behind is drawn at them (BattleEvent.Place).
            var events = Fight.Events.ToList();
            fx.Show(events);
            Signs(events.Where(e => e.Place == 0).ToList());
            if (!Fight.Over || ended) return;
            // The bars show the last blow before the card comes.
            UpdateHud(0);
            ended = true;
            Anim.Speed = 1;
            tint.style.opacity = 0;
            // The last monster is down: its cast bar goes with it (it would stand through the fold and the chest).
            if (Fight.Won)
                foreach (var e in new[] { castBack, cast, window, move })
                    e.style.display = DisplayStyle.None;
            Anim.After(fx.Finish(), Results);
        }

        // Small signs for what job 2's kinds do (their full looks are the visuals job's).
        void Signs(List<BattleEvent> events)
        {
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case "command":
                        order = e.Left == 1 ? "Strike called" : e.Left == 2 ? "Allies reinforced" : "Sweep ready";
                        orderUntil = Fight.Time + 1;
                        break;
                    case "counter":
                        Ui.FloatText(314, 471, $"+{e.Left} block{(e.Left == 1 ? "" : "s")}", Honey, 26);
                        break;
                    case "link":
                        Sfx.Play("glint");
                        linkUntil = Fight.Real + 1.15;
                        linkMove = Fight.Kit.Kinds.First(k => k.Id == e.MoveId).Name;
                        UiMotion.Jolt(linkTag.parent, 4);
                        break;
                    case "weave":
                        Ui.FloatText(506, 512, e.Move, Honey, 25, jitterX: 0);
                        break;
                    // Below the cast bar its whole life: the next foe's bar appears while it still fades.
                    case "next" when !SteppedUp: Ui.FloatText(950, 260, $"Next: {e.Move}", Design.Hex(0xffe3a8), 27, ceiling: 222); break;
                    // Each sign rings where it acts: the cast bar, the Next block, the Focus meter.
                    case "delay":
                        Ui.FloatText(950, 238, $"Cast pushed back {e.Bonus:0.#}s", Design.Hex(0xc9b8ff), 23);
                        UiMotion.Ring(Root, 1100, 197, 30, Design.Hex(0xc9b8ff), 4, .45f);
                        UiMotion.Jolt(cast, 6);
                        break;
                    case "steady": Ui.FloatText(950, 238, "Unshakable: no push back", Design.Hex(0xc9b8ff), 23); break;
                    case "haste":
                        Ui.FloatText(1053, NextSignY(), "Sooner", Honey, 20, jitterX: 0);
                        UiMotion.Ring(Root, NextX, NextY, 44, Honey, 4, .4f);
                        break;
                    case "focus":
                        Ui.FloatText(78, 528, $"+{e.Bonus:0.#}s Focus", Ice, 20, jitterX: 0);
                        UiMotion.Ring(Root, 78, 548, 40, Ice, 4, .45f);
                        break;
                    case "burst":
                        Ui.FloatText(1053, NextSignY(), $"+{e.Left} {Fight.Kit.Kinds[0].Name}", Honey, 22, jitterX: 0);
                        UiMotion.Ring(Root, NextX, NextY, 44, Honey, 5, .45f);
                        UiMotion.Ring(Root, NextX, NextY, 60, Honey, 3, .5f, .1f);
                        break;
                    case "pull":
                        Ui.FloatText(1053, NextSignY(), $"+{e.Left} blocks", Honey, 22, jitterX: 0);
                        UiMotion.Ring(Root, NextX, NextY, 44, Honey, 5, .45f);
                        break;
                    case "echo":
                        Ui.FloatText(1053, NextSignY(), $"Echo: {e.Move}", Honey, 22, jitterX: 0);
                        UiMotion.Ring(Root, NextX, NextY, 44, Design.Hex(0xe6c3ff), 4, .45f);
                        UiMotion.Ring(Root, NextX, NextY, 44, Design.Hex(0xe6c3ff), 4, .45f, .18f);
                        break;
                    // The row was full: the block that came is lost, said by the Next block where it would have dropped.
                    case "full":
                        if (wave != null) break; // The Next label stays lit until there is room.
                        Ui.FloatText(1053, NextSignY(), "Full: lost", Design.Hex(0xffb08d), 21, jitterX: 0);
                        UiMotion.Ring(Root, NextX, NextY, 44, Design.Hex(0xff8a6a), 4, .4f);
                        break;
                }
            }
        }

        // The Next ring's middle (BlockRow's RingX/RingY + half its size).
        const float NextX = 1053, NextY = 634;

        // Signs over the next block stack up while the last one still floats, so two at once never print over each other.
        float signAt = -10;
        int signs;
        float NextSignY()
        {
            if (Time.unscaledTime - signAt > 1.2f) signs = 0;
            signAt = Time.unscaledTime;
            return 548 - 28 * Math.Min(signs++, 3);
        }

        // One instruction per line. The full rule stays available on hover.
        static string ShortHint(BlockFight f)
        {
            string hint = f.LinkHint;
            if (hint != f.Link.Text) return hint;
            return f.Link.Rule switch
            {
                "relay" => "Triple, then a different single",
                "root" => "Pair, then a different single on the left",
                "pinch" => "Play a single between matching blocks",
                "parry" => "Time Defend, then play a single",
                "arc" => "Play three different singles in a row",
                "shed" => "Fire a Special, then play a single",
                "mirror" => "Match both ends with 4+ blocks",
                "gale" => "Play two different pairs in a row",
                "last" => "Leave two different blocks after a pair or triple",
                _ => hint
            };
        }

        string order;
        double orderUntil;

        void UpdateHud(float dt)
        {
            var f = Fight;
            if (f.Link != null)
            {
                bool opening = trial != null && f.LinksUsed == 0 && (waitingForPlay || (f.Link.Rule == "parry" && f.Casts == 0));
                linkTag.text = f.Link.Name + (opening ? "   /   Try this first" :
                    linkUntil > f.Real ? $"   /   {linkMove} x3" : f.LitSlots != 0 ? "   /   Gold plays as x3" : "");
                linkHelp.text = opening ? trial.Opener : ShortHint(f);
            }
            for (int i = 1; i < f.Line.Count; i++) seenBehind.Add(f.Line[i]);
            // One that stood behind is shown on the sheet the moment it steps up; one from past the edge once it has walked in.
            if ((!f.Walking || SteppedUp) && (f.Battle != shownFront || f.Enemy.Def != shown) && !f.Won) ShowEnemy();
            bool newFront = f.Battle != shownFront;
            if (!f.Won) Pips();
            if (oldHp != f.Hero.Hp) hp.SetValue(oldHp = f.Hero.Hp, f.Hero.MaxHp);
            // During a walk-in the one that fell stays on the sheet at 0 until the next arrives.
            // A blow's damage shows on the bar when the stage shows it landing (BlockEffects.Held).
            // (only its own: the old front's killing blows still in flight belong to the old one)
            double held = fx != null && (fx.HeldFor == null || fx.HeldFor == f.Battle) ? fx.Held : 0;
            double foeHp = Math.Min((newFront ? 0 : f.Enemy.Hp) + held, newFront ? shownMax : f.Enemy.MaxHp);
            if (held > 0 && oldEnemy >= 0) foeHp = Math.Min(foeHp, oldEnemy);
            if (oldEnemy != foeHp) enemy.SetValue(oldEnemy = foeHp, newFront ? shownMax : f.Enemy.MaxHp);
            swing.style.width = 347 * Mathf.Clamp01((float)(f.Swing / f.Kit.Swing));
            int seconds = (int)(wave != null ? f.Real : f.Time);
            clock.text = $"{seconds / 60}:{seconds % 60:00}";
            var threat = f.NextAttacker;
            double due = f.SecondsTo(threat);
            bool harmful = threat.Intent.Power > 0;
            if (wave != null)
            {
                wave.text = $"{f.RunStage.Name}   ·   {f.Beaten} of {f.Chain.Count} down";
                if (waitingForPlay)
                {
                    linkTag.text = "Click a group to start";
                    linkHelp.text = f.RunStage == OpeningRun.Wood && !TownOpen && f.Link?.Rule == "root"
                        && f.Kit.Kinds[0].Id == "fire" && f.Kit.Kinds[1].Id == "wind"
                        ? "Try the Fire pair to turn Wind gold" : "Join matching blocks by clearing the gap";
                }
                else if (f.Cover > 0 && !f.Walking && due <= f.Cover)
                {
                    linkTag.text = "Guard up";
                    linkHelp.text = "Make room in your row for the counter";
                }
                else if (!f.Walking && harmful && due <= 2 && f.Rest <= 0)
                {
                    linkTag.text = due <= f.Rules.Defend ? "Defend now!" : "Watch the yellow zone";
                    linkHelp.text = "A timed block draws up to two tiles";
                }
                else if (f.LitSlots != 0 && !f.Walking)
                {
                    linkTag.text = "Gold plays as a triple";
                    linkHelp.text = "Click the gold block on the left";
                }
                else if (f.Link == null)
                {
                    linkTag.text = "Join matching blocks";
                    linkHelp.text = "Clear the gap to make a bigger group";
                }
            }
            else mode.SetText(f.Board ? "Special: Board" : "Special: Pocket");
            if ((f.Necromancer || f.Kit.Ranger) && (wave == null || waitingForPlay ||
                !(f.Cover > 0 && due <= f.Cover || harmful && due <= 2 && f.Rest <= 0)))
            {
                if (f.Kit.Ranger)
                {
                    linkTag.text = f.Marks > 0 ? $"Volley   +{f.Marks} arrows" : "Ranger";
                    linkHelp.text = f.Marks > 0 ? "Fire Volley to spend your marks" : "Play Mark to build up a Volley";
                }
                else
                {
                    linkTag.text = orderUntil > f.Time ? order : f.Allies.Count > 0 ? $"Raised allies   {f.Allies.Count}" : "Kills raise allies";
                    linkHelp.text = "1   Strike now      2   Add a strike      3   Sweep";
                }
            }
            phase.text = f.Battle.Shell > 0 ? $"Shell {f.Battle.Shell}   ·   Triple to crack" : f.SecondHalf ? "Faster casts" : "";
            if (f.Battle.Shell > 0) weakText.text = Db.Data.ElementLabels[f.Enemy.Def.Shell.Element] + " cracks";
            else if (weakText.text.EndsWith(" cracks")) ShowEnemy();
            // A push-back can take the cast below empty: the bar stays at empty.
            cast.style.width = f.Walking ? 0 : 300 * Mathf.Clamp01((float)(f.CastOf(threat) / f.PeriodOf(threat)));
            cast.style.backgroundColor = threat.Intent.Windup != null ? Felt.Red : harmful ? Design.Hex(0x98702b) : Felt.Good;
            float zone = 300 * (float)(f.Rules.Defend * f.SpeedOf(threat) / f.PeriodOf(threat));
            window.style.left = 1100 - zone;
            window.style.width = zone;
            window.style.display = harmful && !f.Walking && !f.Over ? DisplayStyle.Flex : DisplayStyle.None;
            bool behind = threat != f.Battle;
            move.style.fontSize = behind ? 15 : f.Healing ? 16 : 18;
            move.text = behind ? $"{threat.Enemy.Def.Name}   ·   {threat.Intent.Name}   {due:0.0}s" :
                wave != null && f.Cover > 0 && harmful && due <= f.Cover ? $"{threat.Intent.Name}    Guard up" :
                f.Healing ? $"Heal  {f.UntilHit:0.0}s   ·   Triple or Special to stop" : f.Walking ? (SteppedUp ? f.Battle.Intent.Name : $"{f.Enemy.Def.Name} walks in   {f.WalkIn:0.0}s") :
                $"{threat.Intent.Name}    {due:0.0}s" + (harmful && due <= f.Rules.Defend && (wave == null || f.Rest <= 0) ? "    Defend!" : "");
            Status(0, "player");
            Status(1, "enemy");
            row.Tick(dt);
            Lit();
            tint.style.opacity = f.Slowed && !ended ? 1 : 0;
        }

        // Tiles that would hit harder right now (BlockFight.PaysNow): a white sticker rim round the row's tile (or run) and a
        // small round mark of the status on its corner, still, gone the moment the status ends. The marks sit on the row's
        // own tiles, so a rebuilt row drops them; hovering a lit tile says why, just above the row's own hover line.
        Label litLine;
        BlockMove litHover;

        void Lit()
        {
            var f = Fight;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.Run(i);
                var tile = Root.Q<VisualElement>("run-" + i);
                if (tile != null) LitMark(tile, f.Kit.Kinds[f.Row[i] - 1], BlockRow.Pitch * n - BlockRow.Gap, BlockRow.High, 10);
                i += n;
            }
            var fire = Root.Q<VisualElement>("block-fire");
            if (fire != null && !float.IsNaN(fire.resolvedStyle.width))
                LitMark(fire, f.Kit.Special, fire.resolvedStyle.width, fire.resolvedStyle.height, 8);
            if (litLine == null)
            {
                litLine = Ui.Text(Root, 640, 486, "", 17, Honey, true, .5f, .5f, stroke: true);
                litLine.pickingMode = PickingMode.Ignore;
                litLine.style.backgroundColor = Design.Hex(0x162e29, .95f);
                litLine.style.paddingLeft = litLine.style.paddingRight = 12;
                litLine.style.paddingTop = litLine.style.paddingBottom = 4;
                Ui.Round(litLine, 4);
            }
            string why = ended || litHover == null ? null : f.PaysNowLine(litHover);
            litLine.text = why ?? "";
            litLine.style.display = why != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void LitMark(VisualElement tile, BlockMove move, float w, float h, float radius)
        {
            if (!tile.ClassListContains("lit-hook"))
            {
                tile.AddToClassList("lit-hook");
                tile.RegisterCallback<PointerEnterEvent>(_ => litHover = move);
                tile.RegisterCallback<PointerLeaveEvent>(_ => { if (litHover == move) litHover = null; });
                tile.RegisterCallback<DetachFromPanelEvent>(_ => { if (litHover == move) litHover = null; });
            }
            var pays = ended ? null : Fight.PaysNow(move);
            var mark = tile.Q<VisualElement>("lit");
            if (pays == null)
            {
                mark?.RemoveFromHierarchy();
                return;
            }
            if (mark != null && (string)mark.userData == pays.Status) return;
            mark?.RemoveFromHierarchy();
            mark = new VisualElement { name = "lit", pickingMode = PickingMode.Ignore, userData = pays.Status };
            mark.style.position = Position.Absolute;
            mark.style.left = mark.style.top = 0;
            tile.Add(mark);
            // The rim: just outside the tile, in the gap between tiles; a thin dark line outside it keeps it soft on the felt.
            Ui.Rect(mark, -6, -6, w + 12, h + 12, Color.clear, radius + 5, 1.5f, Design.Hex(0x152e2a, .55f));
            Ui.Rect(mark, -4.5f, -4.5f, w + 9, h + 9, Color.clear, radius + 3, 3.5f, Design.Hex(0xfffaf0));
            // The status's mark: a round sticker of its colour with a white rim and its icon, on the top-left corner.
            var def = Db.Status(pays.Status);
            var dye = def.Tint is long t ? Design.Hex(t) : Felt.Bad;
            var dot = Ui.Rect(mark, -11, -11, 30, 30, dye, 15, 2.5f, Design.Hex(0xfffaf0));
            string icon = "status_" + pays.Status;
            if (Felt.HasIcon(icon)) Felt.Icon(dot, 2.5f, 2.5f, 20, icon);
        }

        // Statuses as icon chips with the seconds left; rebuilt only when the set changes, the seconds updated in place.
        void Status(int index, string side)
        {
            var f = Fight;
            // No chips on a foe that is gone or not here yet, and none that have run out.
            bool gone = side == "enemy" && (f.Walking && !SteppedUp || f.Enemy.Hp <= 0);
            var list = gone ? new List<ActiveStatus>() : f.Battle.Statuses(side).Where(s => f.Remaining(s) > 0).ToList();
            string ids = string.Join(",", list.Select(s => s.Def.Id)) + (index == 0 ? $"|{f.Guard > 0}|{f.Shield > 0}" : "") + "|" + f.Beaten;
            if (ids != last[index])
            {
                if (!ended) fx.Sync(side);
                last[index] = ids;
                var r = statusRows[index];
                r.Clear();
                chips[index].Clear();
                foreach (var s in list)
                {
                    var st = s;
                    var color = st.Def.Tint is long t ? Design.Hex(t) : st.Def.Harmful ? Felt.Bad : Felt.Good;
                    Chip(index, BlockUi.StatusName(st.Def), color, "status_" + st.Def.Id, () => f.Remaining(st),
                        BlockUi.StatusName(st.Def), BlockUi.StatusLine(st.Def.Id));
                }
                if (index == 0 && f.Guard > 0)
                    Chip(0, "Guard", Design.Hex(0x86c8dd), "skill_iron_skin", () => f.Guard, "Guard", "The next hit deals less.");
                if (index == 0 && f.Shield > 0)
                    Chip(0, "Shield", Design.Hex(0x86c8dd), "shield", () => f.Shield, "Shield", "Blocks the next hit.");
            }
            foreach (var (label, left) in chips[index]) label.text = $"{Math.Max(0, Math.Ceiling(left()))}s";
        }

        void Chip(int index, string name, Color color, string icon, Func<double> left, string title, string body)
        {
            var chip = Felt.IconChip("", color, icon, 17);
            chip.style.position = Position.Relative;
            chip.style.marginLeft = chip.style.marginRight = 3;
            chip.name = "status " + name;
            Tooltip.Attach(chip, title, body);
            statusRows[index].Add(chip);
            var label = chip as Label ?? chip.Q<Label>();
            chips[index].Add((label, left));
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled || NoteBox.Busy) return;
            if (UiKeys.Handle()) return;
            if (camp != null)
            {
                camp.Step(dt);
                return;
            }
            if (!ended && Keys.Pressed(Key.Escape)) Pause();
            if (paused) return;
            if (!ended)
            {
                if (waitingForPlay)
                {
                    fx.Step(dt);
                    UpdateHud(dt);
                    return;
                }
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
            else
            {
                // The finish and the walk off still move on the stage.
                fx.Step(dt);
                // A map fight's pay-out slip: Space, Enter or E skip its wait.
                Map?.Tick();
                // The road's camp fills his HP at once in the rules; the bar shows it filling at the fire, not here.
                if ((oldHp != Fight.Hero.Hp || fx.HeldChanged()) && Road?.Stage != "camp") UpdateHud(0);
            }
        }

        VisualElement Sheet(string name, float height, float left = 360, float dim = .62f)
        {
            overlay?.RemoveFromHierarchy();
            Clicks.Clear();
            CardTitle = name;
            overlay = Ui.Rect(Root, 0, 0, 1280, 720, Design.Hex(0x0d1d1b, dim), blocksClicks: true);
            var content = Felt.MakePatch(overlay, left, 360 - height / 2, 560, height, 76, Felt.Patch.Menu()).Content;
            Fonts.Title(Ui.Text(content, 280, 47, name, 37, Felt.Text, false, .5f, .5f));
            return content;
        }

        UiButton Button(VisualElement panel, float x, float y, string text, Action run, float w = 240, bool main = true)
        {
            var b = new UiButton(panel, x, y, text, run, w, 50, 22, null, main ? Design.Hex(0x2f5d2f) : (Color?)null);
            b.name = "card-" + text;
            Clicks[text] = run;
            // A held Space (slow time) must not press the card's button the moment it opens.
            if (main) UiKeys.Confirm(b, .6f);
            return b;
        }

        void Pause()
        {
            if (ended) return;
            paused = !paused;
            Anim.Speed = paused ? 0 : 1;
            if (!paused)
            {
                overlay?.RemoveFromHierarchy();
                overlay = null;
                // The card is gone: nothing reads "Paused" any more, and its buttons are not there to press.
                CardTitle = null;
                Clicks.Clear();
                return;
            }
            var panel = Sheet("Paused", 360);
            Ui.Text(panel, 280, 107, "Click joined blocks to play them together.\nHold right mouse or Space to slow the fight.\nAt full speed, triples and Specials gain 15%.",
                20, Felt.Text, false, .5f, .5f, align: TextAnchor.MiddleCenter);
            Ui.Text(panel, 280, 189, Fight.Board ? "Line up the three icons, then click the Special." :
                "Drag up to store one block. Click a wrong one to discard it.", 18, Felt.TextDim, true, .5f, .5f);
            new UiButton(panel, 280, 246, "Resume", Pause, 330, 49);
            Clicks["Resume"] = Pause;
            if (Road != null)
            {
                void GiveUp()
                {
                    // No rule ends a road early: the hero falls, so the road ends the way a lost fight does.
                    Pause();
                    gaveUp = true;
                    Fight.Hero.Data.Hp = 0;
                    Process();
                }
                new UiButton(panel, 280, 308, "Give up the road", GiveUp, 260, 44, 19);
                Clicks["Give up the road"] = GiveUp;
            }
            else if (Fight.RunStage != null)
            {
                Button(panel, 151, 303, "Retry", () => Replay(Fight.RunStage), 212, false);
                Button(panel, 409, 303, ExitLabel, LeaveStage, 212, false);
            }
            else if (trial != null)
            {
                Button(panel, 151, 303, "Retry", () => { Anim.Speed = 1; GameRoot.I.Go(new BlockBattleScreen(trial)); }, 212, false);
                Button(panel, 409, 303, "Try another", () => { Anim.Speed = 1; GameRoot.I.Go(new BuildTrialScreen(trial)); }, 212, false);
            }
            else if (Map != null) Map.PauseCard(panel, Clicks, Pause);
            else new UiButton(panel, 280, 308, "Leave fight", () => { Anim.Speed = 1; BlockMode.Menu(); }, 244, 44, 19);
        }

        bool TownOpen => campaign != null && OpeningRun.Wood.Cleared(campaign);
        string ExitLabel => TownOpen ? "Brindlemoor" : "Title";

        void LeaveStage()
        {
            Anim.Speed = 1;
            if (TownOpen) GameRoot.I.ReturnToWorld(campaign);
            else GameRoot.I.Go(new TitleScreen());
        }

        void Replay(OpeningRun stage)
        {
            Anim.Speed = 1;
            GameRoot.I.Go(new BlockBattleScreen(stage, campaign), .12f);
        }

        void CampaignResults(OpeningRun stage)
        {
            var f = Fight;
            bool first = f.Won && !stage.Cleared(campaign);
            var reward = stage.Collect(campaign, f);
            bool saved = !first || Saves.Save(campaign);
            bool previous = bestTimes.TryGetValue(stage, out double best);
            if (f.Won && (!previous || f.Real < best)) bestTimes[stage] = f.Real;
            // The books this win trained, as rows between the level line and the hint (the card grows to hold them).
            var gains = f.Battle.Spells?.Gains ?? new System.Collections.Generic.List<SpellGain>();
            const float rowsTop = 172, rowsWidth = 470;
            float rows = SpellGainRow.Height(gains, rowsWidth);
            float hintY = rows > 0 ? rowsTop + rows + 24 : 216, buttonsY = hintY + 58;
            var card = Sheet(f.Won ? stage.Name + " cleared" : $"Fell in {stage.Name}", buttonsY + 72);
            string pick = reward.book ? "     ·     Book choice" : "";
            string result = first ? $"+{reward.xp} XP     ·     +{reward.gold} gold{pick}" :
                f.Won ? $"Practice clear    ·    Session best  {bestTimes[stage]:0.0}s" : $"{f.Beaten} of {f.Chain.Count} down    ·    No items lost";
            Ui.Text(card, 280, 102, result, 22, Felt.Text, true, .5f, .5f);
            string level = reward.levels > 0 ? $"Level up!   {campaign.Level}" : $"Level {campaign.Level}";
            Ui.Text(card, 280, 145, $"{level}     ·     {campaign.Data.Xp} / {campaign.XpNeeded} XP     ·     {f.Real:0.0}s", 20, Felt.Text, true, .5f, .5f);
            SpellGainRow.Draw(card, 280, rowsTop, rowsWidth, campaign, gains, .3f);
            // The rows already say a path waits in town: the hint then only says where.
            bool pathLine = SpellGainRow.PathText(gains) != null;
            string hint = !saved ? "Save failed. Return to town to save again." :
                first && stage == OpeningRun.Wood ? (pathLine ? "Open Spellbooks in town." : "In town, open Spellbooks and choose your paths.") :
                first ? "Choose a perk in town and meet Elder Maren." :
                $"Triples  {f.Runs[3]}     ·     Gold plays  {f.LinksUsed}     ·     Timed blocks  {f.Clean}";
            Ui.Text(card, 280, hintY, hint, 18, Felt.TextDim, false, .5f, .5f);
            Button(card, 151, buttonsY, f.Won ? "Replay" : ExitLabel, () => { if (f.Won) Replay(stage); else LeaveStage(); }, 212, false);
            Button(card, 409, buttonsY, f.Won ? ExitLabel : "Retry", () => { if (f.Won) LeaveStage(); else Replay(stage); }, 212);
        }

        void Results()
        {
            if (Fight.RunStage != null)
            {
                var f = Fight;
                var stage = f.RunStage;
                bool next = f.Won && stage == OpeningRun.Wood;
                if (campaign != null)
                {
                    CampaignResults(stage);
                    return;
                }
                var card = Sheet(f.Won ? stage.Name + " cleared" : $"Fell in {stage.Name}", 328);
                bool previous = bestTimes.TryGetValue(stage, out double best);
                if (f.Won && (!previous || f.Real < best)) bestTimes[stage] = f.Real;
                string record = previous && f.Won && f.Real < best ? $"New best    ·    Was {best:0.0}s" :
                    previous ? $"Session best    {best:0.0}s" : f.Won ? "First clear" : $"{f.Beaten} of {f.Chain.Count} down";
                Ui.Text(card, 280, 106, $"{f.Real:0.0}s     ·     {record}", 23, Design.Hex(0x754016), true, .5f, .5f);
                Ui.Text(card, 280, 155, $"Triples  {f.Runs[3]}     ·     Gold plays  {f.LinksUsed}     ·     Timed blocks  {f.Clean}", 19, Felt.Text, true, .5f, .5f);
                Ui.Text(card, 280, 198, $"{f.Hero.Hp} HP left     ·     {f.FellOnWay} down before reaching the front", 18, Felt.TextDim, false, .5f, .5f);
                Button(card, 151, 264, next ? "Retry" : stage == OpeningRun.Bridge ? "Thornwood" : "Title",
                    () => { if (next || stage == OpeningRun.Bridge) Replay(OpeningRun.Wood); else GameRoot.I.Go(new TitleScreen()); }, 212, false);
                Button(card, 409, 264, next ? "To the bridge" : "Retry", () => Replay(next ? OpeningRun.Bridge : stage), 212);
                return;
            }
            if (Map != null) { Map.Over(this); return; }
            if (trial != null)
            {
                var results = Sheet(Fight.Won ? "Practice won" : "Practice over", 314);
                Ui.Text(results, 280, 104, $"{trial.Link.Name}   x{Fight.LinksUsed}      •      Row changes   x{Fight.Weaves}", 21, Felt.Text, true, .5f, .5f);
                Ui.Text(results, 280, 163, trial.Link.Text, 19, Felt.TextDim, false, .5f, .5f, 465, align: TextAnchor.MiddleCenter);
                Button(results, 151, 245, "Retry", () => GameRoot.I.Go(new BlockBattleScreen(trial)), 212, false);
                Button(results, 409, 245, "Try another", () => GameRoot.I.Go(new BuildTrialScreen(trial)), 212);
                return;
            }
            if (Road == null) { Single(); return; }
            var was = Road.Place;
            Road.Continue();
            BlockMode.Ended(Road);
            string cls = Road.Session.ClassId;
            var hero = Road.Hero;
            switch (Road.Stage)
            {
                case "lost":
                {
                    var panel = Sheet(gaveUp ? "You turned back" : "You fell", 250);
                    Ui.Text(panel, 280, 104, $"At {was.Name}. Nothing from this road.", 20, Felt.Text, false, .5f, .5f);
                    Button(panel, 280, 180, "To the page", () => BlockMode.Page(cls));
                    break;
                }
                case "fight":
                {
                    var panel = Sheet($"{was.Name} cleared", 300);
                    Ui.Text(panel, 280, 104, $"HP {hero.Hp} / {hero.MaxHp}      Potions {Fight.Potions}", 21, Felt.Text, true, .5f, .5f);
                    Ui.Text(panel, 280, 146, $"Next: {Road.Place.Name}", 20, Felt.TextDim, false, .5f, .5f);
                    Button(panel, 280, 226, "Go on", () => Onward(() => GameRoot.I.Go(new BlockBattleScreen(Road), .3f)));
                    break;
                }
                case "camp":
                    // On to the campfire: he walks off, and the camp's own stage shows the rest and its card.
                    Onward(() => GameRoot.I.Go(new BlockBattleScreen(Road), .3f));
                    break;
                default:
                    // The chest stands where the end monster fell and opens; then its card.
                    fx.OpenChest(Road.Session.Class, Road.Prize, () => Chest(cls));
                    break;
            }
        }

        void CampCard()
        {
            // Right of the fire, so the fire and the hero by it stay in sight under a lighter dim.
            var panel = Sheet("You rest at the fire", 300, 620, .4f);
            Ui.Text(panel, 280, 104, $"{Road.Place.Name}:  HP full      Potions {Fight.Potions}", 21, Felt.Text, true, .5f, .5f);
            Ui.Text(panel, 280, 146, $"Next: {Road.TierDef.End.Name}", 20, Felt.TextDim, false, .5f, .5f);
            Button(panel, 280, 226, "Go on", () =>
            {
                if (!leaving && Road.Continue()) Onward(() => GameRoot.I.Go(new BlockBattleScreen(Road), .3f));
            });
        }

        // The chest: the thing's picture large, "Found: <name>", what it is, its line, Equip or Later.
        void Chest(string cls)
        {
            var prize = Road.Prize;
            string title = $"{Road.Def.Name} {(Road.Tier == 1 ? "I" : "II")} cleared";
            if (prize == null)
            {
                var none = Sheet(title, 280);
                Ui.Text(none, 280, 108, "The chest: nothing new here", 21, Felt.TextDim, true, .5f, .5f);
                Button(none, 280, 200, "To the page", () => BlockMode.Page(cls));
                return;
            }
            var c = Road.Session.Class;
            var panel = Sheet(title, 560);
            var frame = Ui.Rect(panel, 150, 82, 260, 236, new Color(0, 0, 0, .1f), 8, 3, Felt.Text);
            BlockUi.Picture(frame, 37, 15, 180, c, prize, 191);
            Fonts.Title(Ui.Text(panel, 280, 352, $"Found: {BlockUi.Name(c, prize)}", 30, Felt.Text, false, .5f, .5f));
            Ui.Text(panel, 280, 386, BlockUi.What(prize), 17, Felt.TextDim, true, .5f, .5f);
            Ui.Text(panel, 280, 406, BlockUi.Line(c, prize), 18, Felt.Text, false, .5f, 0, 470, align: TextAnchor.UpperCenter);
            Button(panel, 175, 500, "Equip", () => BlockMode.Page(cls, prize), 200);
            Button(panel, 385, 500, "Later", () => BlockMode.Page(cls), 200, false);
        }

        void Single()
        {
            var f = Fight;
            var panel = Sheet(f.Won ? "Victory" : "Defeat", 250);
            Ui.Text(panel, 280, 104, $"{f.Enemy.Def.Name}   {f.Real:0.0}s", 20, Felt.Text, false, .5f, .5f);
            Button(panel, 280, 180, "Back", () => BlockMode.Menu());
        }

        public override void Exit()
        {
            Anim.Speed = 1;
            Map?.Left();
        }
    }
}
