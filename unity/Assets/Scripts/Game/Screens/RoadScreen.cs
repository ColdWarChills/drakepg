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
    /// RoadStage, who walks on it RoadHero and RoadFoe, what they do RoadFx. What falls is kept won or lost (RoadStore), after the
    /// fight he gives it to a mask (RoadGift), and a giant who is down stays behind them. How he played goes into the play
    /// record (PlayLog.RoadEnd).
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
        RoadGift gift;
        readonly RoadGains gains;
        VisualElement hud, veil, again, againQuiet;
        int priorRate;
        float over, lead;
        bool leaving, ended, kept, priorLook, focused;
        Action main;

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
            Fight = new RoadFight(groups: RoadKits.Stretches[Stretch], seed: seed != 0 ? seed : Environment.TickCount, steps: gains.Steps);
        }

        public override void Enter()
        {
            priorRate = Application.targetFrameRate;
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
            // The older cream look is the old climb's alone.
            priorLook = MaskClimbScreen.PaperLook;
            MaskClimbScreen.PaperLook = false;
            ClimbMusic.Prepare();
            Sfx.WarmUpNow();
            Root.AddToClassList(FeltPass.Keep);
            PaperMonster.CardBorder = 4.5f;
            foreach (var f in Fight.Foes) Art.Preload(f.Of.Art);
            Stage = new RoadStage(World, (float)Fight.Heroes[0].X, (float)Fight.End, Stretch);
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.pickingMode = PickingMode.Ignore;
            fx = new RoadFx(World, Fight, RoadStage.Look(Stretch));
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
            Row = new RoadRow(Root, Fight, seat => { var h = Heroes[seat]; return Stage.Hud(h.At.x, h.At.y); });
            MakeHud();
            Step(0);
        }

        public override void Exit()
        {
            Left();
            Stage.Drop();
            PaperMonster.CardBorder = 0;
            MaskClimbScreen.PaperLook = priorLook;
            Anim.TimeScale = 1;
            Application.targetFrameRate = priorRate;
        }

        /// <summary>Stopped before its end sheet (left, or the game shut): what fell is his, and the play record gets it all the same.</summary>
        internal void Left()
        {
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
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame && !ended) { if (Paused) Resume(); else Pause(); }
                if (main != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) { main(); return; }
                if (!Paused)
                    for (int i = 0; i < RoadFight.Places; i++)
                        if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame) Row.PressPlace(i);
            }
            // He went to another window: it waits for him.
            if (Application.isFocused) focused = true;
            else if (focused && !Over && !PlayLog.Driven) { focused = false; Pause(); }
            if (Paused) return;
            Step(Mathf.Min(dt, .05f));
            gift?.Step(dt);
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
            Row.Step(dt);
            StepHud(dt);
            if (!Over) return;
            over += dt;
            Row.Down = true;
            if (over > (Fight.Won ? 2 : 1.5f) && !ended) End();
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
        RoadWay way;
        float bossIn, wayGone;

        void MakeHud()
        {
            foreach (var h in Heroes) heroBars.Add(new Bar(hud, 92, 9));
            way = new RoadWay(Root, Fight, Stretch);
            bossBar = new Bar(Root, 520, 15);
            bossBar.At(new Vector2(640, 40));
            bossName = Ui.Text(Root, 640, 26, Who[Fight.Boss.Kind], 21, ClimbSkin.Words, false, .5f, .5f, stroke: true);
            Fonts.Title(bossName);
            bossBar.On = false;
            bossName.style.display = DisplayStyle.None;
            PaperUi.Button(Root, 1240, 36, "II", Pause, 46, 42, 17, ClimbSkin.Gold, ClimbSkin.Words, false).name = "road-pause";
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
            // Gone with the giant's bar, and under the end sheet, whose word would stand on it.
            wayGone = Mathf.MoveTowards(wayGone, BossUp || ended ? 1 : 0, dt * 2.5f);
            way.style.opacity = 1 - wayGone;
            way.Step(lead);
        }

        // --- Stopping, the end ---

        public void Pause()
        {
            // Once it is won or lost the end sheet comes by itself.
            if (Paused || Over || ended || leaving || Fight.Time < .3) return;
            Paused = Row.Still = true;
            Anim.TimeScale = 0;
            Sfx.Play("page");
            Veil(.72f);
            Head("Paused", 236);
            Press("Go on", Resume, 330, true, "road-resume");
            Press("Again", Again, 404, false, "road-again");
            Press("Title", ToTitle, 478, false, "road-title");
            main = null;
        }

        public void Resume()
        {
            if (!Paused || leaving) return;
            Paused = Row.Still = false;
            Anim.TimeScale = 1;
            veil?.RemoveFromHierarchy();
            veil = null;
        }

        // By their numbers in RoadKits.Foes.
        static readonly string[] Who = { "The sprouts", "The mosslings", "The bandits", "The boar", "Thornheart", "The tadpoles", "The toads", "The lurkers", "The revenant", "Bogmother" };

        internal RoadGift Gift => gift;

        void End()
        {
            ended = true;
            bool further = Stretch + 1 < RoadKits.Stretches.Length;
            Keep();
            PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : "lost", Stretch, gains);
            paper.On = false;
            Veil(.76f);
            Head(Fight.Won ? "Won" : "Lost", 62);
            if (Fight.Won)
                Under(further ? $"From now on you begin behind {Who[Fight.Boss.Kind]}" : "The road ends here for now");
            else if (BossUp && Fight.Boss.Awake) Rest();
            else
            {
                int worst = 0;
                for (int i = 1; i < Fight.Took.Length; i++) if (Fight.Took[i] > Fight.Took[worst]) worst = i;
                Under($"{Who[worst]} hurt you most");
            }
            gift = new RoadGift(veil, Fight.Heroes, gains, Fight.Paper, kind =>
            {
                RoadStore.Save();
                PlayLog.RoadGift(kind, gains);
                Ready();
            });
            string on = Fight.Won && further ? "Go on" : "Again";
            // They lie where the blocks were, and he may still be at his blocks: the first half second takes no press, as on the cards.
            float open = over + .55f;
            VisualElement Button(string text, Action act, float x, float wide, bool filled, string id)
            {
                var b = PaperUi.Button(veil, x, 606, text, () => { if (over > open) act(); }, wide, 60, 26, ClimbSkin.Gold, ClimbSkin.Words, filled);
                b.name = id;
                return b;
            }
            Button("Title", ToTitle, 496, 170, false, "road-title");
            again = Button(on, Again, 740, 290, true, "road-again");
            againQuiet = Button(on, Again, 740, 290, false, "road-again-quiet");
            Ready();
            main = () => { if (over > open) Again(); };
            veil.style.opacity = 0;
            var v = veil;
            Anim.Float(0, 1, .3f, u => v.style.opacity = u);
        }

        // As long as a mask can still be made stronger the gold is on the cards.
        void Ready()
        {
            again.style.display = gift.CanGive ? DisplayStyle.None : DisplayStyle.Flex;
            againQuiet.style.display = gift.CanGive ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Under(string text) => Ui.Text(veil, 640, 116, text, 23, ClimbSkin.Quiet, false, .5f, .5f);

        /// <summary>How much of the giant was left: his bar as it stood.</summary>
        void Rest()
        {
            float part = Mathf.Clamp01((float)(Fight.Boss.Hp / Fight.Boss.MaxHp));
            var l = Ui.Text(veil, 640, 108, Who[Fight.Boss.Kind], 21, ClimbSkin.Words, false, .5f, .5f);
            Fonts.Title(l);
            Ui.Rect(veil, 440, 122, 400, 14, new Color(.05f, .035f, .07f, .9f), 2);
            Ui.Rect(veil, 441.5f, 123.5f, Mathf.Max(3, 397 * part), 11, Foe, 1);
        }

        void Veil(float dark)
        {
            veil?.RemoveFromHierarchy();
            veil = Ui.Rect(Root, 0, 0, 1280, 720, new Color(.03f, .04f, .07f, dark));
            veil.pickingMode = PickingMode.Position;
        }
        void Head(string text, float y)
        {
            var l = Ui.Text(veil, 640, y, text, 62, ClimbSkin.Words, false, .5f, .5f);
            Fonts.Title(l);
        }
        void Press(string text, Action act, float y, bool filled, string id) =>
            PaperUi.Button(veil, 640, y, text, act, 290, 58, 25, ClimbSkin.Gold, ClimbSkin.Words, filled).name = id;

        public void Again() => Leave(new RoadScreen());
        public void ToTitle() => Leave(new MaskClimbTitle());
        void Leave(GameScreen to)
        {
            if (leaving) return;
            leaving = true;
            Anim.TimeScale = 1;
            GameRoot.I.Go(to);
        }
    }

    /// <summary>How far they are: a line along the top, a notch for every group that waits, the giant at its end.</summary>
    internal sealed class RoadWay : VisualElement
    {
        const float Wide = 460;
        readonly RoadFight fight;
        readonly int behind;
        readonly float from, to;
        float at;

        /// <summary>`behind`: giants already beaten, the last of them stands at its beginning.</summary>
        public RoadWay(VisualElement parent, RoadFight fight, int behind)
        {
            this.fight = fight;
            this.behind = behind;
            from = (float)fight.Heroes[0].X;
            to = (float)fight.End - 200;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 640 - Wide * .5f - 20, 18);
            Ui.Size(this, Wide + 40, 36);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        public void Step(float lead)
        {
            float u = Mathf.Clamp01((lead - from) / (to - from));
            if (Mathf.Abs(u - at) * Wide < .35f) return;
            at = u;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            const float y = 18, x0 = 20;
            void Line(float a, float b, float w, Color c)
            {
                p.strokeColor = c;
                p.lineWidth = w;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(x0 + a * Wide, y));
                p.LineTo(new Vector2(x0 + b * Wide, y));
                p.Stroke();
            }
            void Dot(float u, float r, Color c)
            {
                p.fillColor = c;
                p.BeginPath();
                p.Arc(new Vector2(x0 + u * Wide, y), r, 0, 360);
                p.Fill();
            }
            Color dark = new Color(.05f, .035f, .07f, .8f), quiet = new Color(.96f, .90f, .78f, .5f), gold = ClimbSkin.Gold;
            Line(0, 1, 9, dark);
            Line(0, 1, 2.5f, quiet);
            if (at > 0) Line(0, at, 3.5f, gold);
            if (behind > 0) { Dot(0, 11, dark); Dot(0, 8, gold); }
            for (int i = 0; i < fight.Groups.Length; i++)
            {
                bool last = i == fight.Groups.Length - 1;
                float u = Mathf.Clamp01(((float)fight.Groups[i].At - 200 - from) / (to - from));
                Dot(u, last ? 11 : 6.5f, dark);
                Dot(u, last ? 8 : 4, u <= at + .001f ? gold : last ? Design.Hex(0xe8593c) : new Color(.96f, .90f, .78f, 1));
            }
            Dot(at, 9, dark);
            Dot(at, 6.5f, ClimbSkin.Words);
        }
    }
}
