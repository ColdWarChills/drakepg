using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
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
    /// What fell is kept won or lost (RoadStore). Then a board says how it went (RoadEnd) and stays until he presses. How he played goes into the play record (PlayLog.RoadEnd).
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
        RoadSettings settings;
        readonly RoadGains gains;
        RoadEnd end;
        /// <summary>What was in the raccoon's sack, before the board that says how it went.</summary>
        RoadFound found;
        VisualElement hud;
        /// <summary>"Pause", and once the board is there "Menu".</summary>
        Label corner;
        /// <summary>The key that stops the fight too; between two fights it does something else, so it goes with the word.</summary>
        VisualElement esc;
        int priorRate;
        float over, lead;
        bool leaving, ended, kept, opened, priorLook, focused = true, held;
        // How far a blow had knocked the view when all was last put in its place.
        Vector2 seen;
        // The row as it lay when a number key was pressed last, and until when that counts.
        readonly List<int> lay = new List<int>();
        float layUntil;
        // Which block the last aim was for, and how long ago it was worked out.
        int aimFor;
        float aimAge;
        // So many presses there were by the last picture, and so many pictures nothing new is asked.
        int casts, calm;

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
            Fight = new RoadFight(gains.Three(), gains.Stop(Number), seed != 0 ? seed : Environment.TickCount, RoadTry.Steps(gains, Number), gains.Holds, fresh: gains.Newest, picks: gains.Picks, forks: gains.Forks, find: gains.Sack);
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
            PaperMonster.Inked(true);
            var kinds = new List<int>(Fight.Stop.Comes());
            // (A raccoon with a sack comes where none of his kind would.)
            if (Fight.Loot >= 0)
            {
                if (!kinds.Contains(RoadKits.Bandit)) kinds.Add(RoadKits.Bandit);
                foreach (string art in RoadFx.SackArts(Fight.Loot)) Art.Preload(art);
            }
            foreach (int k in kinds) RoadFoe.Preload(k);
            if (RoadKits.Foes[Fight.Stop.Face].Boss) Art.Preload(RoadStage.GateArt(Fight.Stop.Place));
            lead = (float)Fight.Heroes[0].X;
            scene = new RoadScene(World, Fight, lead, Fight.Stop.Place, RoadStage.HourOf(Number, Fight.Stop), Number) { Told = Tell };
            // They walk faster there, and the view keeps up with them.
            if (Fight.Stop.Fast) Stage.Quick = 4.5f;
            hud = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            hud.pickingMode = PickingMode.Ignore;
            way = new RoadWay(Root, Fight, Number);
            paper = new RoadPaper(Root, Stage, -1);
            var layer = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            layer.pickingMode = PickingMode.Ignore;
            // (Where raccoons come in coats, whole rows of them are hurt at once.)
            scene.Write(hud, layer, 32, Fight.Stop.Coat ? 24 : 12);
            paper.Ahead(48);
            foreach (var h in Fight.Heroes) scene.Bring(h);
            scene.Ahead(kinds, lead - 3000);
            Row = new RoadRow(Root, Fight);
            MakeHud();
            // (Where the banner goes after it: on, to the one he has reached, or to the first of the next climb.)
            RoadEnd.Ahead(Fight, Fight.Stop, gains.Stop(Mathf.Min(Number + 1, RoadKits.Road.Length - 1)), gains.Stop(gains.Next), RoadClimbs.Stop(0, gains.Climb + 1));
            RoadFound.Ahead(Fight.Loot);
            Step(0);
            // What is no longer needed goes now, behind the black: in the middle of a fight the last step of it held one picture up to 37 ms in Unity's window.
            System.GC.Collect();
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
            PaperMonster.Inked(false);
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
            // The first time it is won the city shows it.
            bool first = Fight.Won && Number == gains.Won;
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
            // Paused in the middle of a knock: the view still comes home, and the bars and numbers over them go with it. No time passes.
            else if (GameRoot.I.Knock != seen) Step(0);
            seen = GameRoot.I.Knock;
        }

        void Keys(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings != null) settings.Close();
                else if (menu != null) Back();
                else if (found != null) found.No();
                else if (end != null) { if (end.Ready) Home(); }
                else Pause();
                return;
            }
            if (menu != null || settings != null) return;
            // Alt and Enter together are the window's, not his answer.
            if (!keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) { if (found != null) found.Yes(); else if (end != null && end.Ready) On(); return; }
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
            // Right after a press the rules have enough to do: what lies under the pointer now is asked two pictures later.
            if (Row.Casts.Count != casts) { casts = Row.Casts.Count; calm = 2; }
            if (calm > 0) calm--;
            else if (Row.Hovered != aimFor || aimAge > .08f)
            {
                aimAge = 0;
                aimFor = Row.Hovered;
                scene.AimedBy = seat;
                scene.Aimed.Clear();
                if (aimFor != 0) foreach (int id in Fight.Aim(aimFor)) scene.Aimed.Add(id);
            }
            // All down: the view stays where the last one fell. Then it goes to who is left, beside the board.
            if (end != null) lead = Beside();
            else if (Fight.Front != null) lead = (float)Fight.Front.X;
            scene.Draw(dt, seat, lead);
            Profiler.BeginSample("road paper");
            paper.Hurry = Over;
            paper.Step(dt);
            Profiler.EndSample();
            Profiler.BeginSample("road row");
            Row.Down = Over;
            StepLesson();
            Row.Step(dt);
            Profiler.EndSample();
            Profiler.BeginSample("road bars");
            StepHud(dt);
            Profiler.EndSample();
            if (!Over) return;
            over += dt;
            // (If the sack has only just fallen open, one sees first what was in it, and to whom it goes.)
            if (over > .5f && end == null && !scene.Fx.Spilling) End();
            found?.Step(dt);
            end?.Step(dt);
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
                    paper.Drop(foe.Heart, (int)e.Amount, foe.Of.Of.Boss, Fight.Around ? foe.Feet.y : (float?)null);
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

        static readonly int[] Holders = { Stone, 8, 5, 0, 10, 11 };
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

        void MakeHud()
        {
            foreach (var h in Heroes) { heroBars.Add(new RoadBar(hud, 74, 9)); nears.Add(new RoadBar(hud, 74, 6)); }
            if (RoadKits.Foes[Fight.Stop.Face].Boss && Holder() is RoadHero one) need = new RoadNeed(Root, one.Of.Kind, one.Of.Steps > 0);
            // The same word in the same place as the menu's between two fights; here it stands on the picture itself.
            corner = RoadKit.Hard(RoadDock.Corner(Root, "Pause", "road-menu", () => { if (end != null) Menu(); else Pause(); }, true));
            esc = RoadKit.Cap(corner.parent, -22, 12, "Esc", 34);
        }

        // (Three steps: a colour that slides with every blow would be drawn anew each time.)
        static readonly Color Well = Design.Hex(0x9cc25a), Hurt = Design.Hex(0xdca53e), Weak = Design.Hex(0xdc5a40);

        void StepHud(float dt)
        {
            for (int i = 0; i < Heroes.Count; i++)
            {
                var h = Heroes[i];
                var b = heroBars[i];
                float part = (float)(h.Of.Hp / h.Of.MaxHp);
                b.Set(part, part > .5f ? Well : part > .25f ? Hurt : Weak, dt);
                b.On = !h.Of.Down;
                var top = Stage.Hud(h.Place.x, h.Place.y - h.Side * .5f - 22 - h.Ears);
                // Where they stand in a ring the bars of the two in front would lie over the face of the one behind them.
                if (Fight.Around) top.x += 16 * Math.Sign(h.Of.SpotX);
                b.At(top);
                var n = nears[i];
                n.On = !h.Of.Down && h.Of.Steps > 0;
                float near = (float)Fight.Near(h.Of);
                n.Set(near, RoadKit.Gold, 1);
                n.Shine = near >= 1 ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 12) : 0;
                n.At(top + new Vector2(0, 8));
            }
            if (need != null)
            {
                var one = held ? null : Holder();
                // He has fallen: from now on it is somebody else's three that helps.
                if (one != null && one.Of.Kind != need.Kind) { need.Drop(); need = new RoadNeed(Root, one.Of.Kind, one.Of.Steps > 0); }
                bool asks = one != null && !Over && Fight.Closing != null && Fight.Closing.Of.Boss && !Fight.Closing.Struck && !(Fight.Wall > 0 && Fight.WallSize >= 3);
                // Over the three: neither the giant nor the row is covered.
                need.Step(dt, asks, asks && RoadNeed.Lies(Fight, need.Kind), Stage.Hud(lead - (float)RoadFight.Gap, RoadStage.Floor - 250));
            }
            way.Step(dt, BossUp ? Fight.Boss : null, Over);
        }

        // --- Stopping, the end ---

        public void Pause()
        {
            // Once it is won or lost the board comes by itself.
            if (Paused || Over || ended || leaving) return;
            Paused = Row.Still = true;
            Anim.TimeScale = 0;
            Sfx.Play("page");
            menu = new RoadMenu(Root, "Paused", ("Go on", "road-resume", true, Back), ("Settings", "road-settings", false, Settings), ("End the fight", "road-leave", false, Home));
        }

        /// <summary>The menu over the board after a fight.</summary>
        void Menu()
        {
            if (leaving || menu != null) return;
            Sfx.Play("page");
            menu = new RoadMenu(Root, "Menu", ("Back", "road-back", true, Back), ("Settings", "road-settings", false, Settings));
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
            settings = new RoadSettings(Root, () => settings = null);
        }

        /// <summary>What is left of a giant in whole percent, the same everywhere; never 0 while he stands.</summary>
        internal static int Percent(double part) => Mathf.Clamp(Mathf.CeilToInt((float)(part * 100) - .01f), 1, 100);

        /// <summary>The board: how it went and what it brought. What fell is his before it is there. The save, the play record and the board each take a while:
        /// one a picture, so that the last ones still fall smoothly.</summary>
        void End()
        {
            if (!kept) { LoadLog.Mark(Fight.Won ? "a fight won" : "a fight lost"); Keep(); return; }
            if (!ended) { ended = true; PlayLog.RoadEnd(Fight, Row.Casts, Fight.Won ? "won" : "lost", Number, gains); return; }
            if (Fight.Found != null && !opened)
            {
                opened = true;
                Sfx.Play("page");
                hud.style.display = corner.parent.style.display = DisplayStyle.None;
                found = new RoadFound(Root, Fight.Found, gains, () => found = null, kind => Leave(new RoadTown(RoadPlace.Heroes, about: kind)));
                return;
            }
            if (found != null) return;
            corner.parent.style.display = DisplayStyle.Flex;
            end = new RoadEnd(Root, Fight, Number, Next, gains, Home, Team, On);
            Stage.Quick = Fight.Around ? 4 : 6;
            if (Fight.Around) Stage.Closer();
            else if (end.Shows) Stage.Farther();
            paper.Away();
            hud.style.display = DisplayStyle.None;
            scene.Signs = false;
            // The word in the corner is the menu's now, as everywhere between two fights.
            corner.text = "Menu";
            esc.style.opacity = 0;
            corner.parent.BringToFront();
        }

        /// <summary>Which fight the banner goes to: a lost one again, else the next one on the road.</summary>
        int Next => Fight.Won ? gains.Next : Number;

        /// <summary>Where the view looks while the board stands on the left: the giant, the first of those who are left, or the three who have won stand beside it.</summary>
        float Beside()
        {
            // Attacked from all sides they stand where they stood, in the middle of what the board leaves free; no farther, or the deck's picture would end.
            if (Fight.Around) return RoadStage.Heart.x - (1058 - 640) / RoadStage.Close;
            float x = lead, at = 1160;
            if (Fight.Won) x = (float)(Fight.Front ?? Fight.Heroes[0]).X;
            else if (Fight.Boss != null && !Fight.Boss.Down) (x, at) = ((float)Fight.Boss.X, 1066);
            else
            {
                RoadUnit near = null;
                foreach (var f in Fight.Foes) if (!f.Down && (near == null || f.X < near.X)) near = f;
                if (near != null) (x, at) = ((float)near.X, 905);
            }
            return x - Stage.Ahead - (at - 640) / Stage.Zoom;
        }

        /// <summary>The banner. With the last one won it leads home, where the climb ends and the next one begins.</summary>
        void On() => Leave(Fight.Won && gains.Ends(Number) ? new RoadTown(RoadPlace.Town, true) : (GameScreen)new RoadScreen(Next));

        /// <summary>To the three and everybody else: the word "Heroes" leads to the same page wherever it stands.</summary>
        void Team() => Leave(new RoadTown(RoadPlace.Heroes));

        /// <summary>Back to the town: what was won is spent there, and the next fight waits.</summary>
        internal void Home() => Leave(new RoadTown(RoadPlace.Town, gains.Told == 0 && Fight.Won && gains.Ends(Number)));

        void Leave(GameScreen to)
        {
            if (leaving) return;
            leaving = true;
            Anim.TimeScale = 1;
            GameRoot.I.Go(to);
        }
    }
}
