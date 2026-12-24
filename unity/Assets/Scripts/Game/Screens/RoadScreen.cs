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
    /// the city (RoadTown). The rules are RoadFight, the place RoadStage, who walks on it RoadHero and RoadFoe, what they do RoadFx.
    /// What fell is kept won or lost (RoadStore). How he played goes into the play record (PlayLog.RoadEnd).
    /// </summary>
    public sealed class RoadScreen : GameScreen
    {
        const int Stone = 6;
        internal readonly RoadFight Fight;
        internal RoadRow Row { get; private set; }
        internal RoadStage Stage { get; private set; }
        internal readonly List<RoadHero> Heroes = new List<RoadHero>();
        internal readonly List<RoadFoe> Foes = new List<RoadFoe>();
        readonly Dictionary<int, RoadFoe> foeOf = new Dictionary<int, RoadFoe>();
        readonly HashSet<int> aimed = new HashSet<int>();
        /// <summary>Whose blow each one fell by, by its id: the mask's number (the driver's pictures).</summary>
        internal readonly Dictionary<int, int> LastBy = new Dictionary<int, int>();
        RoadFx fx;
        RoadNumbers numbers;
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
            Fight = new RoadFight(gains.Three(), RoadKits.Road[Number], seed != 0 ? seed : Environment.TickCount, gains.Steps, gains.Holds, fresh: gains.Fresh);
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
            Stage = new RoadStage(World, lead, Fight.Stop.Place);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.pickingMode = PickingMode.Ignore;
            fx = new RoadFx(World, Fight, RoadStage.Look(Fight.Stop.Place));
            // The night falls in from the top, under everything that is written there.
            dusk = Ui.Rect(Root, 0, 0, 1280, 180, Color.clear);
            dusk.pickingMode = PickingMode.Ignore;
            dusk.generateVisualContent += ctx => RoadCut.Dusk(ctx, 180);
            way = new RoadWay(Root, Fight, Number);
            paper = new RoadPaper(Root, Stage, gains.Paper);
            var layer = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            numbers = new RoadNumbers(layer);
            foreach (var h in Fight.Heroes) Heroes.Add(new RoadHero(World, h));
            // One of each kind behind the black, so that no kind is built for the first time while they fight.
            foreach (int k in kinds)
            {
                var one = new RoadFoe(World, new RoadUnit { Kind = k, Of = RoadKits.Foes[k], X = lead - 3000, Wide = RoadKits.Foes[k].Wide, Hp = 1, MaxHp = 1 }, fx);
                one.Make();
                one.Drop();
            }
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
            Stage.Drop();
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

        void Meet()
        {
            for (int i = Foes.Count; i < Fight.Foes.Count; i++)
            {
                var f = new RoadFoe(World, Fight.Foes[i], fx);
                Foes.Add(f);
                foeOf[f.Of.Id] = f;
            }
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled) return;
            var keys = NoteBox.Busy ? null : Keyboard.current;
            if (keys != null) Keys(keys);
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
            Fight.Step(dt);
            Meet();
            foreach (var e in Fight.Events) Tell(e);
            Fight.Events.Clear();
            // What the block under the pointer would do: its hero lifts, those it will hit stand out.
            int seat = Row.HoveredSeat;
            aimAge += dt;
            if (Row.Hovered != aimFor || aimAge > .08f)
            {
                aimAge = 0;
                aimFor = Row.Hovered;
                aimed.Clear();
                if (aimFor != 0) foreach (int id in Fight.Aim(aimFor)) aimed.Add(id);
            }
            foreach (var h in Heroes) h.Step(dt, h.Of.Seat == seat);
            // All down: the view stays where the last one fell. Won: it runs a little ahead, so that they do not stand under the words.
            if (Fight.Front != null) lead = (float)Fight.Front.X;
            Stage.Step(dt, lead + (Fight.Won ? 150 : 0));
            // New figures are built well before they come into sight, one a frame at most.
            bool built = false;
            foreach (var f in Foes)
            {
                if (f.Of.Down) continue;
                if (!f.Made)
                {
                    if (built && !Stage.Sees((float)f.Of.X, 120) || f.Of.X > Stage.Cam + 1500) continue;
                    f.Make();
                    built = true;
                }
                f.Lit = aimed.Contains(f.Of.Id);
                f.Step(dt, Stage.Sees((float)f.Of.X, 260));
            }
            fx.Step(dt, Heroes);
            paper.Hurry = Over;
            paper.Step(dt);
            numbers.Step(dt, Stage);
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

        void Tell(RoadEvent e)
        {
            RoadHero Hero(int id) => Heroes.Find(h => h.Of.Id == id);
            RoadFoe Foe(int id) => foeOf.TryGetValue(id, out var f) ? f : null;
            var hero = Hero(e.Who);
            var foe = Foe(e.Who);
            switch (e.Cue)
            {
                case RoadCue.Blow: if (hero != null) fx.Blow(hero, Struck((float)e.X)); else if (foe != null) fx.Claw(foe, (float)e.X); break;
                case RoadCue.Act: if (hero != null) { hero.Skill(e.Size); fx.Act(hero, e.Size, (float)e.Amount); } break;
                case RoadCue.Hurt:
                    if (hero != null)
                    {
                        hero.Hurt(e.Amount);
                        fx.Harm(hero, e.Amount);
                        // Only the heavy blow writes what it took: that is the one to stop.
                        if (e.Size > 0) numbers.Lose(hero, e.Amount);
                    }
                    else if (foe != null && foe.Made)
                    {
                        foe.Struck(e.Amount, e.Size);
                        fx.Hit(foe, e);
                        // Of the small ones only those that still stand: where a crowd dies one sees it die, not numbers.
                        if (e.By >= 0 && !(foe.Of.Of.Small && foe.Of.Down)) numbers.Add(foe, e.Amount, Fight.Heroes[e.By].Kind, e.Size);
                    }
                    break;
                case RoadCue.Land: fx.Land(e.Look, (float)e.X, e.Size); break;
                case RoadCue.Rear: if (foe != null) fx.Rear(foe); break;
                case RoadCue.Smash: fx.Smash(foe, (float)e.X, e.Amount <= 0); break;
                case RoadCue.Stopped:
                    fx.Stopped(e.Size > 0);
                    // To the wall's left: over the one he throws back stands what that did to him.
                    if (e.Size > 0) numbers.Held(fx.WallHeart + new Vector2(-96, -8), e.Amount);
                    held |= e.Size > 0 && foe != null && foe.Of.Of.Boss && Fight.WallSize >= 3;
                    break;
                case RoadCue.Crumbled: fx.Crumbled(); break;
                case RoadCue.Sent: if (foe != null) fx.Sent(foe); break;
                case RoadCue.Broken:
                    if (foe == null) break;
                    int by = Fight.Heroes[e.By].Kind;
                    fx.RingBroken(foe, by);
                    if (foe.Made) numbers.Say(foe, "Stopped!", by);
                    held |= foe.Of.Of.Boss;
                    break;
                case RoadCue.Healed: if (hero != null) { fx.Healed(hero, e.Size); numbers.Heal(hero, e.Amount); } break;
                case RoadCue.Risen: if (hero != null) { hero.Rise(); fx.Risen(hero); } break;
                case RoadCue.Frozen: if (foe != null) fx.Iced(foe); break;
                case RoadCue.Thunder: fx.Thunder(); break;
                case RoadCue.Caught: fx.Caught((float)e.X, (float)e.Amount); break;
                case RoadCue.Pop: fx.Pop((float)e.X, e.Size); break;
                case RoadCue.Fall:
                    if (foe != null) LastBy[e.Who] = e.By >= 0 ? Fight.Heroes[e.By].Kind : -1;
                    if (foe != null) paper.Drop(foe.Heart, (int)e.Amount, foe.Of.Of.Boss);
                    if (hero != null) { hero.Fall(); Sfx.Play("miss", .7f); }
                    else if (foe != null && foe.Made)
                    {
                        fx.Fell(foe, e.Size);
                        foe.Fall(e.By >= 0 ? Fight.Heroes[e.By].Kind : -1, e.Size, e.By < 0 || Fight.Heroes[e.By].Arm == 0);
                    }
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
                case RoadCue.Won: foreach (var h in Heroes) if (!h.Of.Down) h.Cheer(); break;
            }
        }

        /// <summary>The monster that stands where a blow landed; nobody when that blow felled it (the next one may stand far off).</summary>
        RoadFoe Struck(float x)
        {
            RoadFoe best = null;
            float near = 150;
            foreach (var f in Foes)
            {
                float off = Mathf.Abs((float)f.Of.X - x);
                if (f.Made && !f.Of.Down && off < near) { best = f; near = off; }
            }
            return best;
        }

        /// <summary>Who of the three can stop the giant's heavy blow: Stone holds it, else one who breaks his ring; null: nobody.</summary>
        RoadHero Holder()
        {
            foreach (int kind in new[] { Stone, 8, 5, 0 })
                if (Heroes.Find(h => h.Of.Kind == kind) is RoadHero h) return h;
            return null;
        }

        // --- Health and the way ---

        sealed class Bar
        {
            public VisualElement Box, Fill, Lost;
            public float Wide, Shown = 1, Trail = 1;
            public Bar(VisualElement parent, float wide, float high)
            {
                Wide = wide;
                Box = Ui.Rect(parent, 0, 0, wide, high, new Color(.05f, .035f, .07f, .82f), 2);
                Box.usageHints = UsageHints.DynamicTransform;
                Box.pickingMode = PickingMode.Ignore;
                Lost = Ui.Rect(Box, 1.5f, 1.5f, wide - 3, high - 3, new Color(1, .93f, .8f, .9f), 1);
                Fill = Ui.Rect(Box, 1.5f, 1.5f, wide - 3, high - 3, Color.white, 1);
                Lost.pickingMode = Fill.pickingMode = PickingMode.Ignore;
            }
            /// <summary>The full part, and behind it what it has just lost, running after.</summary>
            public void Set(float part, Color c, float dt)
            {
                part = Mathf.Clamp01(part);
                Shown = part;
                Trail = Trail < part ? part : Mathf.MoveTowards(Trail, part, dt * Mathf.Max(.35f, (Trail - part) * 3));
                Fill.style.width = (Wide - 3) * Shown;
                Lost.style.width = (Wide - 3) * Trail;
                Fill.style.backgroundColor = c;
            }
            public void At(Vector2 p) => Box.style.translate = new Translate(p.x - Wide * .5f, p.y);
            VisualElement shine;
            float shone;
            /// <summary>White over the full part, 0 to 1. (Not its colour: a box whose colour moves is drawn anew every frame.)</summary>
            public float Shine
            {
                set
                {
                    if (value == shone) return;
                    shone = value;
                    if (shine == null)
                    {
                        shine = Ui.Rect(Box, 1.5f, 1.5f, Wide - 3, Box.style.height.value.value - 3, Color.white, 1);
                        shine.pickingMode = PickingMode.Ignore;
                    }
                    shine.style.opacity = value;
                }
            }
            public bool On { set => Box.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }
        }

        // Under his health, thin and gold: how near his round block is, from the first time he was made stronger.
        readonly List<Bar> heroBars = new List<Bar>(), nears = new List<Bar>(), spare = new List<Bar>();
        readonly Dictionary<int, Bar> foeBars = new Dictionary<int, Bar>();
        readonly List<int> gone = new List<int>();
        Bar bossBar;
        Label bossName;
        float bossIn;
        /// <summary>The fight behind this one is open now.</summary>
        bool opened;

        void MakeHud()
        {
            foreach (var h in Heroes) { heroBars.Add(new Bar(hud, 92, 9)); nears.Add(new Bar(hud, 92, 6)); }
            if (RoadKits.Foes[Fight.Stop.Face].Boss && Holder() is RoadHero one) need = new RoadNeed(Root, one.Of.Kind, one.Of.Steps > 0);
            bossBar = new Bar(Root, 520, 15);
            bossBar.At(new Vector2(640, 40));
            bossName = Ui.Text(Root, 640, 26, Who[Fight.Stop.Face], 21, ClimbSkin.Words, false, .5f, .5f, stroke: true);
            Fonts.Title(bossName);
            bossBar.On = false;
            bossName.style.display = DisplayStyle.None;
            plateBox = RoadCut.Plate(Root, 1221, 36, 80, 35, "Pause", 18.7f, Pause, "road-menu", out _);
        }

        static readonly Color Well = Design.Hex(0x9ad65c), Weak = Design.Hex(0xff6a45), Foe = Design.Hex(0xe8593c);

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
                bool asks = !held && !Over && !Holder().Of.Down && Fight.Closing != null && Fight.Closing.Of.Boss && !Fight.Closing.Struck && !(Fight.Wall > 0 && Fight.WallSize >= 3);
                need.Step(dt, asks, Stage.Hud((float)(Fight.Front != null ? Fight.Front.X + Fight.Front.Wide : lead) + 40, RoadStage.Floor - 236));
            }
            gone.Clear();
            foreach (var kv in foeBars) if (foeOf[kv.Key].Of.Down) gone.Add(kv.Key);
            foreach (int id in gone) { foeBars[id].On = false; spare.Add(foeBars[id]); foeBars.Remove(id); }
            foreach (var f in Foes)
            {
                var u = f.Of;
                // The small ones go down at one stroke, no bar for those.
                if (u.Down || u.Of.Boss || u.Of.Small || !f.Made || u.Hp >= u.MaxHp) continue;
                if (!foeBars.TryGetValue(u.Id, out var b))
                {
                    if (spare.Count > 0) { b = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); }
                    else b = new Bar(hud, 64, 7);
                    b.Trail = 1;
                    b.On = true;
                    foeBars[u.Id] = b;
                }
                b.Set((float)(u.Hp / u.MaxHp), Foe, dt);
                b.At(Stage.Hud(f.Feet.x, f.Feet.y - f.Lift - f.Tall - 14));
            }
            bossIn = Mathf.MoveTowards(bossIn, BossUp && !Over ? 1 : 0, dt * 2.5f);
            bossBar.On = bossIn > 0;
            bossName.style.display = bossIn > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (bossIn > 0)
            {
                bossBar.Set((float)(Fight.Boss.Hp / Fight.Boss.MaxHp), Foe, dt);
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
                    RoadCut.Fill(ctx, RoadCut.Box(2, 2, Mathf.Max(5, (wide - 4) * part), high - 4, 1.5f), Foe);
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
            RoadCut.Button(veil, mid, 446, 190, 48, "To the city", 24, true, () => { if (Read) Home(); }, "road-home");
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
