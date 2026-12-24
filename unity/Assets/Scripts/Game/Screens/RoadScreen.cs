using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// The driver that plays it by itself in the editor (Assets/Editor/RoadDrive.cs).
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace Drakepg
{
    /// <summary>
    /// The heroes' road (2026-12-23, his "followed crusaders quest and build from it"): the three he has chosen go right and strike by
    /// themselves, the blocks of the row are their skills, and the monsters come running wave after wave (2026-12-24, his "more
    /// monsters, monsters should be faster"). One screen is one fight of the road (RoadKits.Road); between two fights they are in
    /// the city (RoadTown). The rules are RoadFight; the road, who walks on it and what they do there shows RoadScene.
    /// What fell is kept won or lost (RoadStore). How he played goes into the play record (PlayLog.RoadEnd).
    /// </summary>
    public sealed class RoadScreen : GameScreen
    {
        const int Stone = 6;
        internal readonly RoadFight Fight;
        internal RoadRow Row { get; private set; }
        RoadScene scene;
        internal RoadStage Stage => scene.Stage;
        internal List<RoadHero> Heroes => scene.Heroes;
        internal List<RoadFoe> Foes => scene.Foes;
        /// <summary>Whose blow each one fell by, by its id: the mask's number (the driver's pictures).</summary>
        internal readonly Dictionary<int, int> LastBy = new Dictionary<int, int>();
        RoadPaper paper;
        RoadWay way;
        RoadNeed need;
        RoadMenu menu;
        ClimbSettingsPanel settings;
        readonly RoadGains gains;
        VisualElement hud, veil, dusk, plateBox;
        int priorRate;
        float over, lead;
        bool leaving, ended, kept, priorLook, focused = true, held;
        // The row as it lay when a number key was pressed last, and until when that counts.
        readonly List<int> lay = new List<int>();
        float layUntil;
        // Which block the last aim was for, and how long ago it was worked out.
        int aimFor;
        float aimAge;

        public bool Paused { get; private set; }
        /// <summary>Won or lost; the last one has come.</summary>
        public bool Over => Fight.Won || Fight.Lost;
        public bool Won => Fight.Won;
        public bool BossUp { get; private set; }
        /// <summary>Which fight of the road this is, from 0 (RoadKits.Road). At most the next one he has not won.</summary>
        public readonly int Number;

        public RoadScreen(int number = -1, int seed = 0)
        {
            gains = RoadStore.Gains;
            Number = number < 0 ? gains.Next : Mathf.Min(number, gains.Next);
            Fight = new RoadFight(gains.Three(), RoadKits.Road[Number], seed != 0 ? seed : Environment.TickCount, gains.Steps, gains.Holds, fresh: gains.Newest, picks: gains.Picks);
        }

        public override void Enter()
        {
            Saves.SelectMage(false);
            FusedFace.Show((-1, -1));
            priorRate = Application.targetFrameRate;
            ClimbSettings.Changed += Cap;
            Cap();
            // The older cream look is the old climb's alone.
            priorLook = MaskClimbScreen.PaperLook;
            MaskClimbScreen.PaperLook = false;
            ClimbMusic.Prepare();
            Sfx.WarmUpNow();
            Root.AddToClassList(FeltPass.Keep);
            PaperMonster.CardBorder = 4.5f;
            var kinds = new HashSet<int>();
            foreach (var w in Fight.Stop.Waves) foreach (var (kind, _) in w) kinds.Add(kind);
            if (Fight.Stop.Help != null) foreach (var (kind, _) in Fight.Stop.Help) kinds.Add(kind);
            foreach (int k in kinds) Art.Preload(RoadKits.Foes[k].Art);
            if (RoadKits.Foes[Fight.Stop.Face].Boss) Art.Preload(RoadStage.GateArt(Fight.Stop.Place));
            lead = (float)Fight.Heroes[0].X;
            scene = new RoadScene(World, Fight, lead, Fight.Stop.Place) { Told = Tell };
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.pickingMode = PickingMode.Ignore;
            // The night falls in from the top, under everything that is written there.
            dusk = Ui.Rect(Root, 0, 0, 1280, 180, Color.clear);
            dusk.pickingMode = PickingMode.Ignore;
            dusk.generateVisualContent += ctx => RoadCut.Dusk(ctx, 180);
            way = new RoadWay(Root, Fight, Number);
            paper = new RoadPaper(Root, Stage, gains.Paper);
            var layer = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            scene.Write(hud, layer);
            foreach (var h in Fight.Heroes) scene.Bring(h);
            scene.Ahead(kinds, lead - 3000);
            Row = new RoadRow(Root, Fight);
            MakeHud();
            Step(0);
        }

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            Left();
            ClimbSettings.Changed -= Cap;
            scene.Drop();
            PaperMonster.CardBorder = 0;
            MaskClimbScreen.PaperLook = priorLook;
            Anim.TimeScale = 1;
            Application.targetFrameRate = priorRate;
        }

        /// <summary>Stopped before its end (left, or the game shut): what fell is his, and the play record gets it all the same.</summary>
        internal void Left()
        {
            Keep();
            if (ended) return;
            ended = true;
            if (Fight.Time > 3) PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : Fight.Lost ? "lost" : "left", Number, gains);
        }

        /// <summary>What fell so far is his, once.</summary>
        void Keep()
        {
            if (kept) return;
            kept = true;
            // The first time it is won the city shows it; behind the last one nothing opens.
            bool first = Fight.Won && Number == gains.Won;
            opened = first && Number + 1 < RoadKits.Road.Length;
            gains.Bank(Fight, Number);
            RoadTown.Brought += Fight.Paper;
            if (first) RoadTown.Opened = Number + 1;
            RoadStore.Save();
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled) return;
            var keys = NoteBox.Busy ? null : Keyboard.current;
            if (keys != null) Keys(keys);
            // The wheel: nearer or farther off.
            if (Mouse.current != null && menu == null && settings == null && !NoteBox.Busy)
            {
                float notch = Mouse.current.scroll.ReadValue().y;
                if (notch != 0) Stage.Wheel(notch);
            }
            // He went to another window: the fight waits for him.
            if (Application.isFocused) focused = true;
            else if (focused && !Over && !PlayLog.Driven) { Pause(); if (Paused) focused = false; }
            menu?.Step(dt);
            if (!Paused) Step(Mathf.Min(dt, .05f));
        }

        void Keys(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings != null) settings.Close();
                else if (menu != null) Back();
                else Pause();
                return;
            }
            if (menu != null || settings != null) return;
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) { if (Read) Home(); return; }
            // Two fingers at once: the second means the block that lay there before the first one's left the row.
            for (int i = 0; i < RoadFight.Places; i++)
            {
                if (!keys[Key.Digit1 + i].wasPressedThisFrame && !keys[Key.Numpad1 + i].wasPressedThisFrame) continue;
                if (Time.unscaledTime > layUntil)
                {
                    layUntil = Time.unscaledTime + .08f;
                    lay.Clear();
                    foreach (var b in Fight.Row) lay.Add(b.Id);
                }
                if (i < lay.Count && Fight.Row.Exists(b => b.Id == lay[i])) Row.Press(lay[i]);
            }
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            scene.Play(dt);
            // What the block under the pointer would do: its hero lifts, those it will hit stand out.
            int seat = Row.HoveredSeat;
            aimAge += dt;
            if (Row.Hovered != aimFor || aimAge > .08f)
            {
                aimAge = 0;
                aimFor = Row.Hovered;
                scene.Aimed.Clear();
                if (aimFor != 0) foreach (int id in Fight.Aim(aimFor)) scene.Aimed.Add(id);
            }
            // All down: the view stays where the last one fell. Won: it runs a little ahead, so that they do not stand under the words.
            if (Fight.Front != null) lead = (float)Fight.Front.X;
            scene.Draw(dt, seat, lead + (Fight.Won ? 150 : 0));
            paper.Hurry = Over;
            paper.Step(dt);
            Row.Down = Over;
            StepLesson();
            Row.Step(dt);
            StepHud(dt);
            if (!Over) return;
            // The last words wait for him while he is in another window.
            if (!ended || Application.isFocused || PlayLog.Driven) over += dt;
            if (over > (Fight.Won ? 1.7f : 1.4f) && !ended) End();
            if (ended && over > endedAt + 5) Home();
        }

        /// <summary>Until he has stopped two of them with Stone, his blocks wear the ring that closes round the monster.</summary>
        void StepLesson()
        {
            var c = Fight.Closing;
            // A wall that stands already and holds until then needs no second one.
            bool on = c != null && !c.Down && c.Big && !c.Struck && !Over && !c.Of.Boss && Fight.Wall < c.Wind * (1 - c.Gather) && gains.Stops[Stone] + (kept ? 0 : Fight.Stops[Stone]) < 2;
            Row.Taught = on ? Fight.Heroes.FindIndex(h => h.Kind == Stone && !h.Down) : -1;
            if (!on) return;
            Row.Closes = (float)c.Gather;
            Row.Now = c.Wind * (1 - c.Gather) <= RoadFight.WallTime[0];
        }

        /// <summary>What of it is the fight's own; the road itself is drawn by RoadScene.</summary>
        void Tell(RoadEvent e, RoadHero hero, RoadFoe foe)
        {
            switch (e.Cue)
            {
                case RoadCue.Stopped: held |= e.Size > 0 && foe != null && foe.Of.Of.Boss && Fight.WallSize >= 3; break;
                case RoadCue.Broken: held |= foe != null && foe.Of.Of.Boss; break;
                case RoadCue.Fall:
                    if (foe == null) break;
                    LastBy[e.Who] = e.By >= 0 ? Fight.Heroes[e.By].Kind : -1;
                    paper.Drop(foe.Heart, (int)e.Amount, foe.Of.Of.Boss);
                    break;
                case RoadCue.Wake:
                    if (e.Amount <= 0) break;
                    // He comes out of his gate.
                    BossUp = true;
                    Stage.Gate((float)Fight.Boss.X + 150);
                    Sfx.Play("boss_call");
                    break;
                case RoadCue.Deal: if (e.Size != RoadFight.Round) Sfx.Once("tap", UnityEngine.Random.Range(.92f, 1.02f), .1f); break;
                case RoadCue.Grew: Row.Grew(e.Who, e.Size); break;
            }
        }

        static readonly int[] Holders = { Stone, 8, 5, 0 };
        /// <summary>Who of those who still stand can stop the giant's heavy blow: Stone holds it, else one who breaks his ring; null: nobody.</summary>
        RoadHero Holder()
        {
            foreach (int kind in Holders)
                foreach (var h in Heroes) if (h.Of.Kind == kind && !h.Of.Down) return h;
            return null;
        }

        // --- Health and the way ---

        // Under his health, thin and gold: how near his round block is, from the first time he was made stronger.
        readonly List<RoadBar> heroBars = new List<RoadBar>(), nears = new List<RoadBar>();
        RoadBar bossBar;
        Label bossName;
        float bossIn;
        /// <summary>The fight behind this one is open now.</summary>
        bool opened;

        void MakeHud()
        {
            foreach (var h in Heroes) { heroBars.Add(new RoadBar(hud, 74, 9)); nears.Add(new RoadBar(hud, 74, 6)); }
            if (RoadKits.Foes[Fight.Stop.Face].Boss && Holder() is RoadHero one) need = new RoadNeed(Root, one.Of.Kind, one.Of.Steps > 0);
            bossBar = new RoadBar(Root, 520, 15);
            bossBar.At(new Vector2(640, 40));
            bossName = Ui.Text(Root, 640, 26, Who[Fight.Stop.Face], 21, ClimbSkin.Words, false, .5f, .5f, stroke: true);
            Fonts.Title(bossName);
            bossBar.On = false;
            bossName.style.display = DisplayStyle.None;
            plateBox = RoadCut.Plate(Root, 1221, 36, 80, 35, "Pause", 18.7f, Pause, "road-menu", out _);
        }

        static readonly Color Well = Design.Hex(0x9ad65c), Weak = Design.Hex(0xff6a45);

        void StepHud(float dt)
        {
            for (int i = 0; i < Heroes.Count; i++)
            {
                var h = Heroes[i];
                var b = heroBars[i];
                float part = (float)(h.Of.Hp / h.Of.MaxHp);
                b.Set(part, Color.Lerp(Weak, Well, Mathf.Clamp01((part - .2f) / .3f)), dt);
                b.On = !h.Of.Down;
                var top = Stage.Hud(h.At.x, h.At.y - h.Side * .5f - 22);
                b.At(top);
                var n = nears[i];
                n.On = !h.Of.Down && h.Of.Steps > 0;
                float near = (float)Fight.Near(h.Of);
                n.Set(near, RoadCut.Gold, 1);
                n.Shine = near >= 1 ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 12) : 0;
                n.At(top + new Vector2(0, 8));
            }
            if (need != null)
            {
                var one = held ? null : Holder();
                // He has fallen: from now on it is somebody else's three that helps.
                if (one != null && one.Of.Kind != need.Kind) { need.Drop(); need = new RoadNeed(Root, one.Of.Kind, one.Of.Steps > 0); }
                bool asks = one != null && !Over && Fight.Closing != null && Fight.Closing.Of.Boss && !Fight.Closing.Struck && !(Fight.Wall > 0 && Fight.WallSize >= 3);
                need.Step(dt, asks, Stage.Hud((float)(Fight.Front != null ? Fight.Front.X + Fight.Front.Wide : lead) + 40, RoadStage.Floor - 236));
            }
            bossIn = Mathf.MoveTowards(bossIn, BossUp && !Over ? 1 : 0, dt * 2.5f);
            bossBar.On = bossIn > 0;
            bossName.style.display = bossIn > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (bossIn > 0)
            {
                bossBar.Set((float)(Fight.Boss.Hp / Fight.Boss.MaxHp), RoadBar.Foe, dt);
                bossBar.Box.style.opacity = bossName.style.opacity = bossIn;
            }
            // Not beside the giant's own bar, not under the last words.
            way.Step(dt, BossUp || ended);
        }

        // --- Stopping, the end ---

        public void Pause()
        {
            // Once it is won or lost the end comes by itself.
            if (Paused || Over || ended || leaving) return;
            Paused = Row.Still = true;
            Anim.TimeScale = 0;
            Sfx.Play("page");
            menu = new RoadMenu(Root, "Paused", ("Go on", "road-resume", true, Back), ("Settings", "road-settings", false, Settings), ("End the fight", "road-leave", false, Home));
        }

        /// <summary>The sheet goes; a stopped fight goes on.</summary>
        void Back()
        {
            if (leaving) return;
            menu?.RemoveFromHierarchy();
            menu = null;
            if (!Paused) return;
            Paused = Row.Still = false;
            Anim.TimeScale = 1;
        }

        void Settings()
        {
            if (leaving || settings != null) return;
            settings = ClimbSettingsPanel.OnCard(Root, () => settings = null);
        }

        // By their numbers in RoadKits.Foes.
        internal static readonly string[] Who = { "The sprouts", "The mosslings", "The bandits", "The boar", "Thornheart", "The tadpoles", "The toads", "The lurkers", "The revenant", "Bogmother" };

        /// <summary>What is left of a giant in whole percent, the same everywhere; never 0 while he stands.</summary>
        internal static int Percent(double part) => Mathf.Clamp(Mathf.CeilToInt((float)(part * 100) - .01f), 1, 100);

        float endedAt;
        /// <summary>The last words have stood long enough: he may still have been at his blocks when they came.</summary>
        bool Read => ended && over > endedAt + .55f;

        /// <summary>The last words: how it went and what it brought, for a moment or until a press. Then they are back in the city. The
        /// words stand where nobody does: lost, the monsters are on the right; won, the three are on the left.</summary>
        void End()
        {
            ended = true;
            endedAt = over;
            Keep();
            PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : "lost", Number, gains);
            bool won = Fight.Won;
            float mid = won ? 980 : 300;
            veil = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            veil.name = "road-end";
            veil.pickingMode = PickingMode.Position;
            veil.generateVisualContent += ctx => RoadCut.Side(ctx, !won);
            veil.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0 && Read) Home(); });
            for (int i = 5; i >= 0; i--)
            {
                var l = RoadCut.Word(veil, mid, 176 + i, won ? "Won" : "Lost", 118, i == 0 ? Design.Hex(0xfaf0da) : Design.Hex(0x8a6f56), .5f, true);
                l.style.letterSpacing = 4;
                if (i == 5) l.style.textShadow = new TextShadow { offset = new Vector2(0, 5), blurRadius = 8, color = new Color(0, 0, 0, .6f) };
            }
            string who = Who[Fight.Stop.Face];
            if (won) RoadCut.Lamp(veil, mid, 270, Fight.Boss != null ? who + " is down" : opened ? $"Fight {Number + 2} is open" : $"Fight {Number + 1}", 25, RoadCut.Cream, .5f);
            else
            {
                // How far it went, and for next time: of the giant his bar as it stood, else the ones still to fell.
                float part = Mathf.Clamp01(1 - (float)Fight.Done);
                const float wide = 300, high = 16, y = 290;
                bool giant = Fight.Boss != null;
                int left = Fight.Many - Fight.Fell;
                RoadCut.Lamp(veil, mid, 266, giant ? $"{who}: {Percent(part)}% left" : left == 1 ? "1 monster left" : $"{left} monsters left", 25, RoadCut.Cream, .5f);
                var bar = Ui.Rect(veil, mid - wide * .5f, y, wide, high, Color.clear);
                bar.pickingMode = PickingMode.Ignore;
                bar.generateVisualContent += ctx =>
                {
                    var box = RoadCut.Box(0, 0, wide, high, 3);
                    RoadCut.Fill(ctx, box, new Color(.05f, .035f, .07f, .95f));
                    RoadCut.Fill(ctx, RoadCut.Box(2, 2, Mathf.Max(5, (wide - 4) * part), high - 4, 1.5f), RoadBar.Foe);
                    RoadCut.Rim(ctx, box, new Color(.96f, .92f, .83f, .55f), 1.2f);
                };
            }
            if (Fight.Paper > 0)
            {
                // Lost or won, it is his: said once, here. The count at the top is gone meanwhile.
                const float y = 362;
                var sign = new PaperScrap(veil, 0, y, 42);
                var got = RoadCut.Lamp(veil, mid + 25, y, $"+{Fight.Paper} paper", 33, Design.Hex(0xffdc85), .5f, true);
                got.RegisterCallback<GeometryChangedEvent>(e => sign.style.left = mid + 25 - e.newRect.width * .5f - 11 - 42);
            }
            // Only a press meant for a block has to wait (Read); on the button itself none is lost.
            RoadCut.Button(veil, mid, 446, 190, 48, "To the city", 24, true, Home, "road-home");
            paper.Away();
            plateBox.pickingMode = PickingMode.Ignore;
            veil.style.opacity = 0;
            var v = veil;
            var p = plateBox;
            Anim.Float(0, 1, .3f, u => { v.style.opacity = u; p.style.opacity = 1 - u; });
        }

        /// <summary>Back to the city: what was won is given there, and the next fight waits.</summary>
        internal void Home() => Leave(new RoadTown());

        void Leave(GameScreen to)
        {
            if (leaving) return;
            leaving = true;
            Anim.TimeScale = 1;
            GameRoot.I.Go(to);
        }
    }
}
