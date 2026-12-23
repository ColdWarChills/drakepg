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
    /// The heroes' road (2026-12-23, his "followed crusaders quest and build from it"): three masks go right and fight by
    /// themselves, the blocks of the row are their skills, a giant stands at the road's end. The rules are RoadFight, the place
    /// RoadStage, who walks on it RoadHero and RoadFoe, what they do RoadFx. It is one place (the same day, his "connect the
    /// progression and UI revamp"): the game opens on the road with the three standing on it and comes back there after every
    /// fight; what fell is kept won or lost (RoadStore), there he gives it to a mask (RoadRest), and "Go" sends them into the next
    /// fight without a cut. How he played goes into the play record (PlayLog.RoadEnd).
    /// </summary>
    public sealed class RoadScreen : GameScreen
    {
        internal readonly RoadFight Fight;
        internal RoadRow Row { get; private set; }
        internal RoadStage Stage { get; private set; }
        internal readonly List<RoadHero> Heroes = new List<RoadHero>();
        internal readonly List<RoadFoe> Foes = new List<RoadFoe>();
        readonly Dictionary<int, RoadFoe> foeOf = new Dictionary<int, RoadFoe>();
        readonly HashSet<int> aimed = new HashSet<int>();
        RoadFx fx;
        RoadNumbers numbers;
        RoadPaper paper;
        RoadWay way;
        RoadMenu menu;
        ClimbSettingsPanel settings;
        readonly RoadGains gains;
        VisualElement hud, veil, dusk, plateBox;
        Label plate;
        int priorRate;
        float over, lead, since, bars;
        bool leaving, ended, kept, priorLook, focused;
        readonly bool named;

        /// <summary>px between two of them while they rest: each stands over his own card.</summary>
        internal const double Apart = 245;
        /// <summary>The game's name has hung over them since it was started.</summary>
        internal static bool Hung;
        /// <summary>The paper the last fight brought: back on their road he sees it go into the cards, once.</summary>
        internal static int Brought;

        /// <summary>They stand between two fights, until he sends them off.</summary>
        public bool Resting { get; private set; } = true;
        /// <summary>What stands round them there; null once they are on their way.</summary>
        internal RoadRest Rest { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>Won or lost; the last one has come.</summary>
        public bool Over => Fight.Won || Fight.Lost;
        public bool Won => Fight.Won;
        public bool BossUp { get; private set; }
        /// <summary>Which stretch of the road this is (RoadKits.Stretches): it begins behind the last giant he beat.</summary>
        public readonly int Stretch;

        public RoadScreen(int seed = 0)
        {
            gains = RoadStore.Gains;
            Stretch = gains.Stretch;
            named = !Hung;
            Hung = true;
            Fight = new RoadFight(groups: RoadKits.Stretches[Stretch], seed: seed != 0 ? seed : Environment.TickCount, steps: gains.Steps, apart: Apart);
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
            foreach (var f in Fight.Foes) Art.Preload(f.Of.Art);
            // The first day there is nothing to give yet, and nothing to count.
            bool begun = gains.Fights > 0 || gains.Paper > 0;
            foreach (var h in Fight.Heroes) begun |= h.Steps > 0;
            Stage = new RoadStage(World, (float)Fight.Heroes[0].X, (float)Fight.End, Stretch, true, begun);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.pickingMode = PickingMode.Ignore;
            fx = new RoadFx(World, Fight, RoadStage.Look(Stretch));
            // The night falls in from the top, under everything that is written there.
            dusk = Ui.Rect(Root, 0, 0, 1280, 180, Color.clear);
            dusk.pickingMode = PickingMode.Ignore;
            dusk.generateVisualContent += ctx => RoadCut.Dusk(ctx, 180);
            way = new RoadWay(Root, Fight, gains, Stretch, true);
            paper = new RoadPaper(Root, Stage, gains.Paper);
            var layer = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            numbers = new RoadNumbers(layer);
            lead = (float)Fight.Heroes[0].X;
            foreach (var h in Fight.Heroes) Heroes.Add(new RoadHero(World, h));
            Meet();
            // One of each kind behind the black, so that no figure is built while they fight.
            var kinds = new HashSet<int>();
            foreach (var f in Foes) if (kinds.Add(f.Of.Kind) || f.Of.X < 1400) f.Make();
            Row = new RoadRow(Root, Fight, seat => { var h = Heroes[seat]; return Stage.Hud(h.At.x, h.At.y); }, true);
            MakeHud();
            paper.On = begun;
            Rest = new RoadRest(Root, Heroes, gains, Stage, paper, named, begun, Mathf.Min(Brought, gains.Paper), Given, Go);
            Brought = 0;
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

        /// <summary>He gave the paper to this mask: they set off with it, and it is kept.</summary>
        void Given(int kind)
        {
            Fight.Stronger(kind, gains.StepsOf(kind));
            RoadStore.Save();
            PlayLog.RoadGift(kind, gains);
        }

        /// <summary>They walk off into the fight: what stood round them folds away, the row comes up.</summary>
        public void Go()
        {
            if (!Resting || leaving || menu != null || !InputEnabled || !Rest.Ready) return;
            Resting = Stage.Resting = false;
            Rest.Fold();
            paper.On = true;
            plate.text = "Pause";
            Sfx.Play("click");
            Sfx.Play("swish", .8f);
        }

        /// <summary>Stopped before its end (left, or the game shut): what fell is his, and the play record gets it all the same.</summary>
        internal void Left()
        {
            if (Resting) return;
            Keep();
            if (ended) return;
            ended = true;
            if (Fight.Time > 3) PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : Fight.Lost ? "lost" : "left", Stretch, gains);
        }

        /// <summary>What fell so far is his, once.</summary>
        void Keep()
        {
            if (kept) return;
            kept = true;
            gains.Bank(Fight, Stretch);
            Brought = Fight.Paper;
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
            else if (focused && !Resting && !Over && !PlayLog.Driven) { Pause(); if (Paused) focused = false; }
            menu?.Step(dt);
            if (!Paused) Step(Mathf.Min(dt, .05f));
        }

        void Keys(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings != null) settings.Close();
                else if (menu != null) Back();
                else Stop();
                return;
            }
            if (menu != null || settings != null) return;
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) { if (Resting) Go(); else if (Read) Home(); return; }
            if (Resting) return;
            for (int i = 0; i < RoadFight.Places; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame) Row.PressPlace(i);
        }

        /// <summary>One frame of it, `dt` seconds on.</summary>
        internal void Step(float dt)
        {
            if (!Resting)
            {
                since += dt;
                Fight.Step(dt);
                Meet();
                foreach (var e in Fight.Events) Tell(e);
                Fight.Events.Clear();
            }
            // What the block under the pointer would do: its hero lifts, those it will hit stand out. At rest: whose card it is on.
            int seat = Resting ? Rest.HoveredSeat : Row.HoveredSeat;
            aimed.Clear();
            if (Row.Hovered != 0) foreach (int id in Fight.Aim(Row.Hovered)) aimed.Add(id);
            foreach (var h in Heroes) h.Step(dt, h.Of.Seat == seat);
            // All down: the view stays where the last one fell. Won: it runs a little ahead to the gate, so that they do not stand under the words.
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
            // The cards go first, then the row comes up in their place.
            Row.Down = Resting || Over || since < .32f;
            Row.Step(dt);
            Rest?.Step(dt);
            if (Rest != null && Rest.Gone) { Rest.RemoveFromHierarchy(); Rest = null; }
            StepHud(dt);
            if (!Over) return;
            // The last words wait for him while he is in another window.
            if (!ended || Application.isFocused || PlayLog.Driven) over += dt;
            if (over > (Fight.Won ? 2 : 1.5f) && !ended) End();
            if (ended && over > endedAt + 2.6f) Home();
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
                case RoadCue.Skill: hero?.Skill(e.Size); break;
                case RoadCue.Act: if (hero != null) fx.Act(hero, e.Size); break;
                case RoadCue.Hurt:
                    if (hero != null)
                    {
                        hero.Hurt(e.Amount);
                        fx.Harm(hero, e.Amount);
                        // Only the big blow writes what it took: that is the one to stop.
                        if (e.Size > 0) numbers.Lose(hero, e.Amount);
                    }
                    else if (foe != null && foe.Made)
                    {
                        foe.Struck(e.Amount, e.Size);
                        fx.Hit(foe, e);
                        if (e.By >= 0) numbers.Add(foe, e.Amount, Fight.Heroes[e.By].Kind, e.Size);
                    }
                    break;
                case RoadCue.Land: fx.Land(e.Look, (float)e.X, e.Size); break;
                case RoadCue.Rear: if (foe != null) fx.Rear(); break;
                case RoadCue.Smash: fx.Smash((float)e.X, e.Amount <= 0); break;
                case RoadCue.Stopped: if (e.Size == 0) fx.Stopped(); break;
                case RoadCue.Fall:
                    if (foe != null) paper.Drop(foe.Heart, (int)e.Amount, foe.Of.Of.Boss);
                    if (hero != null) { hero.Fall(); Sfx.Play("miss", .7f); }
                    else if (foe != null && foe.Made)
                    {
                        int by = e.By >= 0 ? Fight.Heroes[e.By].Kind : -1;
                        fx.Fell(foe);
                        foe.Fall(by == 1, by == 6 ? 320 : 120);
                    }
                    break;
                case RoadCue.Wake: if (e.Amount > 0) { BossUp = true; Sfx.Play("boss_call"); } break;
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
            public bool On { set => Box.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }
        }

        readonly List<Bar> heroBars = new List<Bar>(), spare = new List<Bar>();
        readonly Dictionary<int, Bar> foeBars = new Dictionary<int, Bar>();
        readonly List<int> gone = new List<int>();
        Bar bossBar;
        Label bossName;
        float bossIn;

        void MakeHud()
        {
            foreach (var h in Heroes) heroBars.Add(new Bar(hud, 92, 9));
            bossBar = new Bar(Root, 520, 15);
            bossBar.At(new Vector2(640, 40));
            bossName = Ui.Text(Root, 640, 26, Who[Fight.Boss.Kind], 21, ClimbSkin.Words, false, .5f, .5f, stroke: true);
            Fonts.Title(bossName);
            bossBar.On = false;
            bossName.style.display = DisplayStyle.None;
            plateBox = RoadCut.Plate(Root, 1221, 36, 80, 35, "Menu", 18.7f, Stop, "road-menu", out plate);
        }

        static readonly Color Well = Design.Hex(0x9ad65c), Weak = Design.Hex(0xff6a45), Foe = Design.Hex(0xe8593c);

        void StepHud(float dt)
        {
            bars = Mathf.MoveTowards(bars, Resting ? 0 : 1, dt * 2.5f);
            for (int i = 0; i < Heroes.Count; i++)
            {
                var h = Heroes[i];
                var b = heroBars[i];
                float part = (float)(h.Of.Hp / h.Of.MaxHp);
                b.Set(part, Color.Lerp(Weak, Well, Mathf.Clamp01((part - .2f) / .3f)), dt);
                b.On = !h.Of.Down && bars > 0;
                b.Box.style.opacity = bars;
                b.At(Stage.Hud(h.At.x, h.At.y - h.Side * .5f - 22));
            }
            gone.Clear();
            foreach (var kv in foeBars) if (foeOf[kv.Key].Of.Down) gone.Add(kv.Key);
            foreach (int id in gone) { foeBars[id].On = false; spare.Add(foeBars[id]); foeBars.Remove(id); }
            foreach (var f in Foes)
            {
                var u = f.Of;
                if (u.Down || u.Of.Boss || !f.Made || u.Hp >= u.MaxHp) continue;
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
            // Not under the game's name, not beside the giant's own bar, not under the last words.
            way.Step(dt, lead, Resting, Resting && named || BossUp || ended);
        }

        // --- Stopping, the end ---

        /// <summary>The plate at the top right, or Esc: the menu between two fights, a stop in one.</summary>
        void Stop()
        {
            if (Resting) Menu(); else Pause();
        }

        void Menu()
        {
            if (menu != null || leaving || !Rest.Ready) return;
            Sfx.Play("page");
            menu = new RoadMenu(Root, "Menu", ("Back", "road-back", true, Back), ("Settings", "road-settings", false, Settings),
                ("Old climb", "road-old", false, () => Leave(new MaskClimbTitle())), ("Quit", "road-quit", false, Quit));
            if (!ClimbDev.On) return;
            float asked = -1;
            menu.Small("Start over", "road-reset", () =>
            {
                // Everything won on the road goes: it takes a second press, and a double click is only the first.
                if (asked < 0) asked = Time.unscaledTime;
                if (Time.unscaledTime < asked + .8f) return "Sure? All you won is gone";
                RoadStore.Reset();
                Hung = false;
                Home();
                return "";
            });
        }

        public void Pause()
        {
            // Once it is won or lost the end comes by itself.
            if (Paused || Resting || Over || ended || leaving) return;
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

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // By their numbers in RoadKits.Foes.
        internal static readonly string[] Who = { "The sprouts", "The mosslings", "The bandits", "The boar", "Thornheart", "The tadpoles", "The toads", "The lurkers", "The revenant", "Bogmother" };

        /// <summary>What is left of a giant in whole percent, the same everywhere; never 0 while he stands.</summary>
        internal static int Percent(double part) => Mathf.Clamp(Mathf.CeilToInt((float)(part * 100) - .01f), 1, 100);

        float endedAt;
        /// <summary>The last words have stood long enough: he may still have been at his blocks when they came.</summary>
        bool Read => ended && over > endedAt + .55f;

        /// <summary>The last words: how it went and what it brought. Then they stand on their road again, or at once with a press. They
        /// stand where nobody does: lost, the giant is on the right; won, the three are on the left.</summary>
        void End()
        {
            ended = true;
            endedAt = over;
            Keep();
            PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : "lost", Stretch, gains);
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
            string giant = Who[Fight.Boss.Kind];
            if (won) RoadCut.Lamp(veil, mid, 270, giant + " is down", 25, RoadCut.Cream, .5f);
            else if (Fight.Boss.Awake)
            {
                // His bar as it stood, the same as on the line where they rest.
                float part = Mathf.Clamp01((float)(Fight.Boss.Hp / Fight.Boss.MaxHp));
                const float wide = 300, high = 16, y = 290;
                RoadCut.Lamp(veil, mid, 266, $"{giant}: {Percent(part)}% left", 25, RoadCut.Cream, .5f);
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
            else
            {
                int worst = 0;
                for (int i = 1; i < Fight.Took.Length; i++) if (Fight.Took[i] > Fight.Took[worst]) worst = i;
                RoadCut.Lamp(veil, mid, 270, $"{Who[worst]} hurt you most", 25, RoadCut.Cream, .5f);
            }
            if (Fight.Paper > 0)
            {
                // Lost or won, it is his: said once, here. The count at the top is gone meanwhile.
                const float y = 362;
                var sign = new PaperScrap(veil, 0, y, 42);
                var got = RoadCut.Lamp(veil, mid + 25, y, $"You keep {Fight.Paper} paper", 33, Design.Hex(0xffdc85), .5f, true);
                got.RegisterCallback<GeometryChangedEvent>(e => sign.style.left = mid + 25 - e.newRect.width * .5f - 11 - 42);
            }
            paper.Away();
            plateBox.pickingMode = PickingMode.Ignore;
            veil.style.opacity = 0;
            var v = veil;
            var p = plateBox;
            Anim.Float(0, 1, .3f, u => { v.style.opacity = u; p.style.opacity = 1 - u; });
        }

        /// <summary>Back to the road where they rest: the next fight waits there.</summary>
        internal void Home() => Leave(new RoadScreen());

        void Leave(GameScreen to)
        {
            if (leaving) return;
            leaving = true;
            Anim.TimeScale = 1;
            GameRoot.I.Go(to);
        }
    }
}
