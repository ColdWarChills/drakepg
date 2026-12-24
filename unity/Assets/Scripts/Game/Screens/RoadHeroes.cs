using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The heroes (2026-12-24, his "I'd hope a more general interface to see all the unlocked heroes and locked ones. Maybe have their
    /// trees and builds if it fits"): all six in a row along the top, the three who go and those at home (RoadShelf). Whoever is pressed there
    /// stands on the fight's own road below, a crowd before him, and shows what is pointed at: a block, a card, a weapon. It is the
    /// fight's rules and the fight's picture (RoadFight.ForYard, RoadScene), so what is seen here is what it does there. Beside him his
    /// page with his tree (RoadPage), under him his blocks and weapons (RoadBlocks). Everything of a hero is done here: a level, a
    /// card, a weapon, taking him in, letting him go along (for whom, is asked on a page over this one: RoadStay). Another one stands a little farther along
    /// the road, and the view runs there. Who is not his yet is a dark shape there too, and turns over when he is taken in.
    /// </summary>
    public sealed class RoadHeroes : GameScreen
    {
        /// <summary>How far the view stands ahead of him, so that he is on the left and his page beside the crowd; how far along the road the next one
        /// stands: out of the picture of the one before.</summary>
        const float Shift = 267, Apart = 1500, Lane = .10f;
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8;

        readonly RoadGains gains = RoadStore.Gains;
        internal readonly RoadFight Fight = RoadFight.ForYard();
        RoadScene scene;
        RoadHero hero;
        RoadShelf shelf;
        RoadPage page;
        RoadBlocks blocks;
        RoadPaper paper;
        /// <summary>"Who stays home?", over this screen.</summary>
        RoadTownPanel panel;
        int about;
        /// <summary>The weapon that is not his and that he only tries (-1: none, he holds his own).</summary>
        int tries = -1;
        // `quiet`: until then no press counts; `again`: the gold takes none, the second half of a double click would pay twice; `stay`: "Back" takes none, it was
        // the page's own. `asks`: so long until it is asked who stays at home for him (under 0: it is not).
        float at = (float)RoadFight.Start, time, quiet = .3f, again, stay, greets = -1, comes = -1, asks = -1;
        int priorRate;
        bool priorLook, leaving;

        /// <summary>Whom it opens on (-1: whoever has a card to choose, else the one of the three who leads).</summary>
        public RoadHeroes(int kind = -1) => about = kind >= 0 ? kind : First();

        int First()
        {
            var three = gains.Three();
            foreach (var k in three) if (gains.Waits(k.Kind)) return k.Kind;
            foreach (int k in gains.Rest) if (gains.Waits(k)) return k;
            return three[RoadKits.Leader(three)].Kind;
        }

        /// <summary>A press means something here now.</summary>
        bool Ready => !leaving && panel == null && InputEnabled && time > quiet;
        /// <summary>The weapon in his hand: his own, or the one he only tries.</summary>
        int Arm => tries >= 0 ? tries : gains.Holds[about];
        int Steps => gains.Owns(about) ? gains.StepsOf(about) : Math.Max(gains.StepsOf(about), gains.Weakest);
        int Worn => gains.Picks[about];
        double Might => RoadKits.Of(about).Might * RoadGains.Power(Steps);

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

            Fight.Enter(about, Steps, Arm, Worn, at);
            Fight.Full();
            // Stone's block that comes back flies down to his blocks.
            scene = new RoadScene(World, Fight, at + Shift, 0) { Told = (e, h, f) => { if (e.Cue == RoadCue.Back) comes = RoadFx.HomeIn; } };
            scene.Stage.Quick = 7.5f;
            // Everything that is not a thing on it is the road: the right button leaves, the left one means nothing.
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            // While a page lies over all this it is that page's.
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 1 && panel == null) Leave(); }, TrickleDown.TrickleDown);
            var bars = RoadCut.Part(Root, 0, 0, 1280, 720);
            // Night paper over the road, down to the six: whoever is thrown up flies behind it, not between them.
            RoadCut.Part(Root, 0, 0, 1280, 246, ctx => RoadCut.Sheets(ctx, -10, 214, true));
            var layer = RoadCut.Part(Root, 0, 0, 1280, 720);
            scene.Write(bars, layer);
            scene.Numbers.Least = RoadShelf.Foot + 24;
            Bring();
            shelf = new RoadShelf(Root, gains, () => Ready, Choose);
            blocks = new RoadBlocks(Root, gains, size => Points(size, 0), Press, Weapon, () => page.Hint(true));
            page = new RoadPage(Root, gains, () => Ready, Pay, Pick, Team, Points);
            paper = new RoadPaper(Root, null, gains.Paper);
            RoadCut.Plate(Root, 1221, 36, 80, 35, "Back", 18.7f, Leave, "road-leave", out _);
            Turn(0);
            // The town calls him here once after every fight.
            RoadTown.Looked = gains.Fights;
            Looked();
            Step(0);
        }

        /// <summary>How many frames a second it may draw, as he has set it.</summary>
        void Cap()
        {
            if (priorRate == 60) Application.targetFrameRate = ClimbSettings.MovingCap(priorRate);
        }

        public override void Exit()
        {
            ClimbSettings.Changed -= Cap;
            scene.Drop();
            PaperMonster.CardBorder = 0;
            MaskClimbScreen.PaperLook = priorLook;
            Anim.TimeScale = 1;
            Application.targetFrameRate = priorRate;
        }

        // --- Who it is about ---

        /// <summary>He stands on the road, as the rules have him now.</summary>
        void Bring()
        {
            hero = scene.Bring(Fight.Stands);
            hero.Stands = RoadStage.Y(Lane);
            hero.Dark = !gains.Owns(about);
            // He is there in this very picture: a press comes after the frame's own step.
            hero.Step(0, false);
            scene.Numbers.Most = at + Shift + (RoadPage.X - 8 - 640) / scene.Stage.Zoom;
        }

        /// <summary>Everything that is written is about him now. `from`: the side he comes from.</summary>
        void Turn(int from)
        {
            page.Turn(about, Arm, from);
            blocks.Turn(about, Arm, Steps, Worn, from);
            shelf.Say(about);
            // He shows what he can do as soon as the view is there.
            greets = from == 0 ? .5f : .42f;
        }

        void Looked() => PlayLog.RoadDeed(tries > 0 ? "tried" : "looked", about, gains);

        void Choose(int kind)
        {
            if (!Ready || Asked()) return;
            if (kind == about) { blocks.Tell(3); Show(3, 0, false); return; }
            int from = shelf.PlaceOf(kind) > shelf.PlaceOf(about) ? 1 : -1;
            Sfx.Play("page");
            comes = -1;
            script = null;
            tries = -1;
            about = kind;
            at += from * Apart;
            // Somebody may still stand there from a moment ago, and he himself elsewhere.
            scene.Sweep(kind, at, Apart * .5f);
            Fight.Enter(kind, Steps, Arm, Worn, at);
            Fight.Full();
            Bring();
            Turn(from);
            Looked();
        }

        /// <summary>He has another weapon in his hand: that is another body, in the same place.</summary>
        void Dress()
        {
            Holds();
            hero.Paid();
            Said();
        }

        /// <summary>His body with what is in his hand now, and no more.</summary>
        void Holds()
        {
            script = null;
            scene.Send(hero);
            Fight.Enter(about, Steps, Arm, Worn, at);
            Bring();
        }

        void Said()
        {
            page.Say(Arm);
            blocks.Say(Arm, Steps, Worn);
            shelf.Say(about);
        }

        // --- He shows it ---

        /// <summary>One moment of what he shows, `At` seconds after its beginning: the big one draws back, health is taken from him, he does his block of
        /// this size, so many come running.</summary>
        struct Beat { public float At; public bool Ring; public int Hurt, Cast, Come; }
        Beat[] script;
        int beat;
        float clock, idle;
        bool loops;
        /// <summary>What he shows, and what the pointer is on.</summary>
        (int block, int card) shown, on;

        static Beat Ring(float at = 0) => new Beat { At = at, Ring = true };
        static Beat Hurts(int size, float at = 0) => new Beat { At = at, Hurt = size };
        static Beat Do(int size, float at = 0) => new Beat { At = at, Cast = size };
        static Beat Come(int many, float at) => new Beat { At = at, Come = many };

        /// <summary>What shows this block, or this card, best.</summary>
        static Beat[] Script(int kind, int arm, int block, int card)
        {
            bool one = card == 1;
            // The wall has to stand when the ring has closed, and that takes 1.3 s.
            if (kind == Stone) return card == 0 ? new[] { Ring(), Do(block, (float)Math.Max(.1, 1.55 - RoadFight.WallTime[block - 1])) } : one ? new[] { Ring(), Do(1, 1.05f) } : new[] { Do(3) };
            if (kind == Ram) return card == 0 ? new[] { Do(block) } : one ? new[] { Do(1), Do(1, .55f), Do(1, 1.1f), Do(1, 1.65f) } : new[] { Do(2) };
            if (kind == Frost) return card == 0 ? new[] { Do(block) } : one ? new[] { Do(2), Do(1, .8f) } : new[] { Do(2), Come(6, .5f) };
            if (kind == Fire)
            {
                // Into the lantern's flames no more run than there are.
                int size = card == 0 ? block : one ? 1 : 2;
                return arm == 1 ? new[] { Do(size), Come(size == 1 && card == 0 ? 4 : 6, .2f) } : new[] { Do(size) };
            }
            // The seed bag heals nobody: its flowers need some to shoot at as long as they stand, and with the second card they burst as they wither.
            if (kind == Thorn && arm == 1 && (card > 0 || block < RoadFight.Round)) return new[] { Do(card == 0 ? block : 2), Come(5, .6f), Come(5, (float)RoadFight.FlowerTime - (card == 2 ? .8f : 1.6f)) };
            if (kind == Thorn) return card == 0 ? new[] { Hurts(block), Do(block, .15f) } : one ? new[] { Do(2), Come(6, .5f) } : new[] { Do(2) };
            // The crossbow has its five in somebody with the second one; an arrow of the bow stops the big one's blow.
            if (one && arm == 1) return new[] { Do(3), Do(3, .5f) };
            return card == 0 && arm == 0 && block < RoadFight.Round ? new[] { Ring(), Do(block, .75f) } : new[] { Do(card == 0 ? block : 3) };
        }

        void Show(int block, int card, bool again)
        {
            script = Script(about, Arm, block, card);
            // The line under him speaks of the block he shows it with.
            if (card > 0) blocks.Tell(Array.Find(script, b => b.Cast > 0).Cast, card);
            shown = (block, card);
            loops = again;
            beat = -1;
            idle = clock = 0;
            greets = -1;
        }

        /// <summary>The pointer is on this block or this card (0, 0: on nothing): he shows it as long as it stays there.</summary>
        void Points(int block, int card)
        {
            on = (block, card);
            if (block == 0 && card == 0) { loops = false; if (beat < 0) script = null; blocks.Tell(blocks.Told); return; }
            if (!Ready || script != null && loops && shown == (block, card)) return;
            if (block > 0) blocks.Tell(block);
            Show(block, card, true);
        }

        /// <summary>A block is pressed: he does it, now.</summary>
        void Press(int size)
        {
            if (!Ready) return;
            greets = -1;
            Fight.Stands.Pick = Worn;
            // There has to be something to heal.
            if (about == Thorn && (Arm == 0 || size == RoadFight.Round) && Worn != 2) Lacks(size);
            Fight.Cast(size);
            // And shows it again in a while, if the pointer stays.
            if (script == null) return;
            beat = script.Length;
            clock = 0;
        }

        /// <summary>He lacks as much health as this block of Thorn's gives: the number over him is the one in its line.</summary>
        void Lacks(int size)
        {
            var s = Fight.Stands;
            s.Hp = Math.Max(.01, s.MaxHp - RoadFight.Heals(size, s.Might));
        }

        void StepShow(float dt)
        {
            // The pointer was there already when no press counted yet (it opens with a card right under it): he is told only once.
            if (on != (0, 0)) Points(on.block, on.card);
            if (greets >= 0 && (greets -= dt) < 0) Show(3, 0, false);
            if (script == null) return;
            if (beat < 0)
            {
                // Until enough of them stand there; the pointer may only be passing.
                idle += dt;
                if (idle < .14f || !Fight.Ready(4) && idle < 4.5f) return;
                // A ring that closes already is this script's: his wall comes up in time for it, not for the next one. And without a ring there is
                // nothing to stop: right after a blow the big one needs a breath first.
                bool ring = script[0].Ring;
                if (ring && Fight.Closing == null && !Fight.Rears() && idle < 4.5f) return;
                beat = ring ? 1 : 0;
                clock = ring && Fight.Closing != null ? (float)Fight.Closing.T : 0;
                Fight.Stands.Pick = shown.card > 0 ? shown.card : Worn;
                Fight.Stands.Hp = Fight.Stands.MaxHp;
            }
            clock += dt;
            while (beat < script.Length && clock >= script[beat].At)
            {
                var b = script[beat++];
                if (b.Ring) Fight.Rears();
                if (b.Hurt > 0) Lacks(b.Hurt);
                if (b.Cast > 0) Fight.Cast(b.Cast);
                if (b.Come > 0) Fight.Come(b.Come);
            }
            if (beat < script.Length) return;
            if (!loops) { script = null; return; }
            if (clock < script[script.Length - 1].At + 1.5f) return;
            beat = -1;
            idle = 0;
        }

        // --- What is done here ---

        void No()
        {
            Sfx.Play("denied");
            page.No();
            paper.Short();
        }

        /// <summary>The gold is pressed: the weapon he tries, himself out of the tree's blossom, or a level.</summary>
        void Pay()
        {
            if (!Ready || time < again) return;
            int kind = about, cost;
            if (tries > 0 || !gains.Owns(kind))
            {
                bool weapon = tries > 0 && gains.Owns(kind), tried = tries > 0 && !weapon;
                cost = weapon ? RoadKits.Of(kind).ArmPrice : 0;
                if (weapon ? !gains.Buy(kind) : !gains.Take(kind)) { No(); return; }
                tries = -1;
                // The other weapon he only tried: he joins with his own in his hand.
                if (tried) Holds();
                // He turns over, on the road and in the row of the six. As soon as that is seen it is asked who stays at home for him.
                if (!weapon) { hero.TurnsOver(0, "rare"); hero.Step(0, false); }
                Done(weapon ? "bought" : "took_in", cost, () => { if (weapon) Sfx.Play("rare", 1.1f); });
                shelf.Anew(kind, !weapon);
                if (!weapon) asks = .8f;
                // The next press there is for something else.
                again = time + (weapon ? .45f : asks);
            }
            else
            {
                cost = gains.Price(kind);
                int before = gains.StepsOf(kind);
                var were = (int[])gains.Steps.Clone();
                if (!gains.Give(kind)) { No(); return; }
                Fight.Level(before + 1);
                hero.Waits = true;
                Done(null, cost, () =>
                {
                    hero.Waits = false;
                    Sfx.Play("levelup");
                    if (before == 0 || before + 1 == RoadGains.PickAt) Sfx.Play("rare", .9f);
                    // His round block is what this level brought: he does it once.
                    if (before > 0 || about != kind || leaving) return;
                    blocks.Tell(RoadFight.Round);
                    Show(RoadFight.Round, 0, false);
                });
                Keep(were);
            }
        }

        /// <summary>Who rests is as strong as the weakest of the three now: he says so (`but`: he has something else to say).</summary>
        void Keep(int[] were, int but = -1)
        {
            foreach (int k in gains.Rest) if (k != but && gains.Owns(k) && gains.StepsOf(k) > were[k]) shelf.Keeps(k, gains.StepsOf(k) + 1);
        }

        /// <summary>It is his: saved, written down, and the paper flies to him.</summary>
        void Done(string deed, int cost, Action there)
        {
            RoadStore.Save();
            again = time + .3f;
            if (deed == null) PlayLog.RoadGift(about, gains); else PlayLog.RoadDeed(deed, about, gains);
            Sfx.Play("click");
            page.Shine();
            Said();
            var to = hero;
            void There() { if (to == hero && !hero.Dark) hero.Paid(); there(); }
            if (cost <= 0) { There(); return; }
            paper.Pay(cost, () => scene.Stage.Hud(hero.At.x, hero.At.y), There);
        }

        /// <summary>One of the two cards is pressed.</summary>
        void Pick(int pick)
        {
            if (!Ready) return;
            if (!gains.Pick(about, pick)) { Show(0, pick, true); return; }
            RoadStore.Save();
            PlayLog.RoadDeed("chose_" + pick, about, gains);
            Sfx.Play("equip");
            Said();
            hero.Paid();
            Show(0, pick, true);
        }

        /// <summary>One of his weapons is pressed: he takes it in his hand; one that is not his yet he only tries. The one he holds he uses, now.</summary>
        void Weapon(int arm)
        {
            if (!Ready) return;
            if (arm == Arm) { Press(blocks.Told); return; }
            if (arm == 0 || gains.Arms[about] > 0)
            {
                tries = -1;
                if (gains.Hold(about, arm)) { RoadStore.Save(); PlayLog.RoadDeed("holds", about, gains); shelf.Anew(about); }
            }
            else { tries = arm; Looked(); }
            Sfx.Play("equip");
            Dress();
            Show(blocks.Told, 0, false);
        }

        // --- Who goes along ---

        /// <summary>He is to go along.</summary>
        void Team() { if (Ready) Ask(asks >= 0); }

        /// <summary>Three fight: who stays at home for him? `anew`: he has just come out of the tree.</summary>
        void Ask(bool anew)
        {
            asks = -1;
            if (leaving || !gains.Owns(about) || gains.Goes(about)) return;
            Sfx.Play("page");
            panel = RoadStay.Page(Root, gains, about, false, anew, Stays, Shut);
            paper.Front();
        }

        /// <summary>He has just been taken in and whatever is pressed now comes before the question: it is asked at once, or it would never be, and he would stand at
        /// home without a word. True: it stands there now.</summary>
        bool Asked()
        {
            if (asks >= 0) Ask(true);
            return panel != null;
        }

        /// <summary>This one does, and he goes along. It is to be seen in the row of the six: the two leap past each other, and under each stands where he is now.</summary>
        void Stays(int kind)
        {
            if (leaving || panel == null) return;
            var were = (int[])gains.Steps.Clone();
            Off();
            if (!gains.Swap(about, kind)) return;
            RoadStore.Save();
            PlayLog.RoadDeed("took_along", about, gains);
            Sfx.Play("whoosh", 1.1f);
            shelf.Change(about, kind);
            Said();
            shelf.Tells(about, "In the team", 3);
            shelf.Tells(kind, "At home", 3);
            Keep(were, kind);
            hero.Wink();
        }

        /// <summary>"Back" on that page: nothing changes.</summary>
        void Shut()
        {
            if (leaving || panel == null) return;
            Sfx.Play("page");
            Off();
        }

        void Off()
        {
            panel.RemoveFromHierarchy();
            panel = null;
            quiet = stay = time + .3f;
        }

        // --- Every frame ---

        public override void Tick(float dt)
        {
            var keys = InputEnabled && !leaving && !NoteBox.Busy ? Keyboard.current : null;
            if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.hKey.wasPressedThisFrame))
            {
                if (panel != null) panel.Back(); else Back();
            }
            Step(Mathf.Min(dt, .05f));
        }

        internal void Step(float dt)
        {
            time += dt;
            StepShow(dt);
            if (asks >= 0 && (asks -= dt) < 0) Ask(true);
            if (comes >= 0 && (comes -= dt) < 0) blocks.Lands();
            scene.Play(dt);
            scene.Draw(dt, -1, at + Shift);
            shelf.Step(dt);
            page.Step(dt);
            blocks.Step(dt);
            paper.Step(dt);
            panel?.Step(dt);
        }

        /// <summary>"Back" or the right button. Right after a page was closed with the same press it is not meant.</summary>
        void Leave() { if (time >= stay) Back(); }

        void Back()
        {
            if (leaving || !InputEnabled || Asked()) return;
            leaving = true;
            Sfx.Play("page", .9f);
            GameRoot.I.Go(new RoadTown(), .12f);
        }
    }
}
