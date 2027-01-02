using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// One hero's own page, under the page of all of them (RoadHeroesPage; 2026-12-24, the designer's "a more general interface to see all the unlocked heroes and locked
    /// ones"; built anew 2026-12-25 after six pictures of games that "are really clear"): under the strip the way back to all of them, and the three who fight
    /// (RoadRoster); on the left who he is and what the next level makes of him (RoadSheet), on the right what
    /// he can do (RoadSkillSheet); between the two he stands on the fight's own road, a crowd before him, and does what is pressed or pointed at. It is the
    /// fight's rules and the fight's picture (RoadFight.ForYard, RoadScene), so what is seen here is what it does there. Another one stands a little farther along the
    /// road, and the view runs there. Who is not his yet is a dark shape. Along the top lies the strip that leads everywhere else (RoadDock); the foot is the
    /// road's own: its stone edge and the dark earth under it (2026-12-25, evening).
    /// </summary>
    public sealed class RoadHeroes : GameScreen
    {
        /// <summary>How big he is seen (so that the big monster still stands beside the right board, not behind it), and where his feet are on the screen; how far along the road the next one stands: out of the picture of the one before.</summary>
        const float Near = 1.3f, FeetX = 412, FeetY = 540, Apart = 1500, Lane = .10f, VeilFoot = RoadRoster.Foot + 32;
        /// <summary>Where the view looks from him, so that he stands there (RoadStage goes ahead of that by its own Ahead).</summary>
        float Shift => (640 - FeetX) / Near - scene.Stage.Ahead;
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8, Hyena = 10, Hare = RoadFight.Hare, Mosquito = RoadFight.Mosquito, Llama = RoadFight.Llama;

        readonly RoadGains gains = RoadStore.Gains;
        internal readonly RoadFight Fight = RoadFight.ForYard();
        RoadScene scene;
        RoadHero hero;
        RoadRoster roster;
        RoadSheet sheet;
        RoadSkillSheet skills;
        /// <summary>The blocks of another one beside the road, without whom this one is nothing (RoadFight.PartnerOf): Ranger's wake the hare and pull at the llama's thread, Frost's hold them
        /// still for the mosquito. With the llama's scarf Fire's lie beside Ranger's, tied to it.</summary>
        RoadSkillSheet.Mate mate, fellow;
        RoadSkillSheet.Tie tie;
        readonly Dictionary<int, RoadSkillSheet.Mate> mates = new Dictionary<int, RoadSkillSheet.Mate>();
        RoadPaper paper;
        RoadDock dock;
        /// <summary>Which leaf of the board on the right he wants to see. One that waits for a choice comes before the first of them.</summary>
        RoadLeaf leaf;
        /// <summary>The way he has come: where "Back" leads.</summary>
        readonly RoadTrail trail;
        RoadMenu menu;
        RoadSettings settings;
        int about;
        /// <summary>The weapon that is not his and that he only tries (-1: none, he holds his own).</summary>
        int tries = -1;
        // `quiet`: until then no press counts; `again`: the gold takes none, the second half of a double click would pay twice; `chooses`: so long until the leaf with the talents
        // opens by itself, `trying`: until he takes the weapon the pointer is on (under 0: they do not).
        float at = (float)RoadFight.Start, time, quiet = .3f, again, greets = -1, comes = -1, chooses = -1, trying = -1;
        int priorRate;
        bool priorLook, leaving;
        /// <summary>The greeting of one who needs a partner comes again by itself (`more`: the next one will): then one hears it only from afar, somebody may be reading.</summary>
        bool softly, more;

        /// <summary>Whom it is about when it opens, and which leaf of his board lies on top. `trail`: the way that led to him.</summary>
        internal RoadHeroes(int kind, RoadLeaf leaf, RoadTrail trail) => (about, this.leaf, this.trail) = (kind, leaf, trail);

        /// <summary>A press means something here now.</summary>
        bool Ready => Bare && InputEnabled && time > quiet;
        /// <summary>No other page lies over this one, and it is not being left.</summary>
        bool Bare => !leaving && menu == null && settings == null;
        /// <summary>The weapon in his hand: his own, or the one he only tries.</summary>
        int Arm => tries >= 0 ? tries : gains.Holds[about];
        int Steps => gains.Owns(about) ? gains.StepsOf(about) : Math.Max(gains.StepsOf(about), gains.Weakest);
        int Worn => gains.Picks[about];
        int Forked => gains.Forks[about];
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
            PaperMonster.Inked(true);

            Fight.Enter(about, Steps, Arm, Worn, at, Forked);
            Fight.Full();
            // Stone's block that comes back flies to his single one on the board.
            scene = new RoadScene(World, Fight, at, 0) { Told = (e, h, f) => { if (e.Cue == RoadCue.Back) comes = RoadFx.HomeIn; } };
            scene.Stage.Quick = 7.5f;
            scene.Stage.See(Near, FeetY);
            scene.Draw(0, -1, at + Shift);
            // Everything that is not a thing on it is the road: the left button means nothing there, the right one is "Back" everywhere.
            var ground = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            ground.name = "road-ground";
            ground.pickingMode = PickingMode.Position;
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 1 && InputEnabled && !leaving && !NoteBox.Busy) Closes(); }, TrickleDown.TrickleDown);
            var bars = RoadCut.Part(Root, 0, 0, 1280, 720);
            // The road is darker behind their plates, so that the words over them can be read: most under the strip, nothing any more a little below them.
            RoadCut.Part(Root, 0, 40, 1280, VeilFoot - 40, ctx => RoadCut.Fade(ctx, 1280, VeilFoot - 40, new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .64f), new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, 0)));
            var layer = RoadCut.Part(Root, 0, 0, 1280, 720);
            scene.Write(bars, layer);
            // What their blocks are made of is made now, behind the black, as before a fight.
            scene.Ahead(RoadFight.YardFoes, at - 3000);
            scene.Numbers.Least = RoadRoster.Foot + 38;
            // The hare leaps no higher than their plates.
            scene.Top = RoadRoster.Foot;
            Bring();
            foreach (var k in RoadKits.All) for (int a = 0; a <= RoadFinds.Most(k); a++) if (RoadFight.PartnerOf(k.Kind, a) is int with && with >= 0 && !mates.ContainsKey(with)) mates[with] = new RoadSkillSheet.Mate(Root, with);
            fellow = new RoadSkillSheet.Mate(Root, Fire, RoadSkillSheet.Tie.Second, 3);
            tie = new RoadSkillSheet.Tie(Root);
            mate = Beside();
            sheet = new RoadSheet(Root, gains, Pay, Team, () => Link(RoadPlace.Tree, asks: gains.Open && gains.Offered.Contains(about)));
            skills = new RoadSkillSheet(Root, gains, size => Points(size, 0), Press, Over, Weapon, Learn, Open);
            roster = new RoadRoster(Root, gains, about, () => Ready, Choose, () => Go(RoadPlace.Heroes));
            dock = new RoadDock(Root, gains, RoadPlace.Heroes, () => Ready, Go, Onward, Menu, trail, Return) { Deeper = true };
            paper = new RoadPaper(Root, null, gains.Paper);
            RoadTown.Read(gains);
            Turn(0);
            // The town calls him here once after every fight.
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
            PaperMonster.Inked(false);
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
            // He stands at ease until he is to do something.
            hero.Rests = true;
            // He is there in this very picture: a press comes after the frame's own step.
            hero.Step(0, false);
            // The numbers stay between the two boards.
            scene.Numbers.Most = at + (RoadSkillSheet.X - 8 - FeetX) / Near;
            scene.Numbers.First = at + (RoadSheet.Right + 8 - FeetX) / Near;
        }

        /// <summary>Everything that is written is about him now. `from`: the side he comes from.</summary>
        void Turn(int from)
        {
            sheet.Turn(about, from);
            skills.Turn(about, Arm, Steps, Worn, Forked, from, leaf == RoadLeaf.Skill && gains.Waits(about) ? RoadLeaf.Talents : leaf);
            roster.Say(about);
            // He shows what he can do as soon as the view is there.
            greets = from == 0 ? .5f : .42f;
        }

        void Looked() => PlayLog.RoadDeed(tries > 0 ? "tried" : "looked", about, gains);

        /// <summary>A tab is pressed: this leaf, and with the next hero too.</summary>
        void Open(RoadLeaf to)
        {
            if (!Ready) return;
            Sfx.Play("page");
            chooses = -1;
            leaf = to;
            trail.Turn(new RoadSpot(about, leaf));
            Over(0, 0);
            skills.Open(to);
            PlayLog.RoadPage(to.ToString().ToLowerInvariant(), about);
        }

        /// <summary>`from`: the side he comes from; 0: as they stand in the row.</summary>
        void Choose(int kind, int from)
        {
            if (!Ready) return;
            if (kind == about) { Greet(); return; }
            if (from == 0) from = roster.PlaceOf(kind) > roster.PlaceOf(about) ? 1 : -1;
            Sfx.Play("page");
            comes = chooses = trying = -1;
            on = (0, 0);
            script = null;
            Clears();
            tries = -1;
            about = kind;
            // On to the next one is no step deeper: "Back" leads where it led before (unless that was the page of this very one).
            string led = trail.Words;
            trail.Turn(new RoadSpot(about, leaf));
            if (trail.Words != led) dock.Say();
            mate = Beside();
            at += from * Apart;
            // Somebody may still stand there from a moment ago, and he himself elsewhere.
            scene.Sweep(kind, at, Apart * .5f);
            Fight.Enter(kind, Steps, Arm, Worn, at, Forked);
            Fight.Full();
            Bring();
            Turn(from);
            Looked();
        }

        /// <summary>He cannot do without one of the others.</summary>
        bool Mated => RoadFight.PartnerOf(about, Arm) >= 0;
        /// <summary>Whose blocks come up beside him. (Whoever needs nobody has somebody's, and they never come.)</summary>
        RoadSkillSheet.Mate Beside() => mates[Mated ? RoadFight.PartnerOf(about, Arm) : Frost];
        void Clears()
        {
            mate.Hide();
            fellow?.Hide();
            tie?.Hide();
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
            Clears();
            scene.Send(hero);
            Fight.Enter(about, Steps, Arm, Worn, at, Forked);
            mate = Beside();
            Bring();
        }

        void Said()
        {
            sheet.Say();
            skills.Say(Arm, Steps, Worn, Forked);
            roster.Say(about);
            dock.Say();
        }

        // --- He shows it ---

        /// <summary>One moment of what he shows, `At` seconds after its beginning: the big one draws back, health is taken from him, he does his block of
        /// this size, so many come running; so many joined blocks of his partner's come up beside the road, and they go off. `Stand`: so many small ones have to stand there first.</summary>
        struct Beat { public float At; public bool Ring, Low, Stout; public int Hurt, Cast, Come, Lies, Goes, Stand; }
        Beat[] script;
        int beat;
        float clock, idle;
        bool loops;
        /// <summary>What he shows, and what the pointer is on.</summary>
        (int block, int card) shown, on;

        static Beat Ring(float at = 0, int stand = 4) => new Beat { At = at, Ring = true, Stand = stand };
        static Beat Hurts(int size, float at = 0) => new Beat { At = at, Hurt = size };
        /// <summary>He is nearly down.</summary>
        static Beat Low() => new Beat { Low = true };
        /// <summary>The small ones who stand there are tough ones.</summary>
        static Beat Tough(int stand) => new Beat { Stout = true, Stand = stand };
        static Beat Do(int size, float at = 0, int stand = 0) => new Beat { At = at, Cast = size, Stand = stand };
        static Beat Come(int many, float at) => new Beat { At = at, Come = many };
        /// <summary>His partner's blocks: first one sees them lie there, then they go off.</summary>
        static Beat Lies(int size, float at, int stand = 0) => new Beat { At = at, Lies = size, Stand = stand };
        static Beat Goes(int size, float at) => new Beat { At = at, Goes = size };

        /// <summary>What shows a talent of his seventh level, the first or the second.</summary>
        static Beat[] Second(int kind, int arm, bool one)
        {
            if (kind == Stone) return one ? new[] { Ring(), Do(2, (float)Math.Max(.1, 1.55 - RoadFight.WallTime[1])) } : new[] { Do(3), Come(4, 1.0f), Come(2, 1.5f) };
            if (kind == Ram) return one ? new[] { Low(), Do(3, .2f) } : new[] { Do(3), Come(4, .4f) };
            if (kind == Frost) return one ? new[] { Ring(), Do(1, .75f) } : new[] { Do(2), Come(6, .4f), Come(4, 1.6f) };
            if (kind == Fire) return one ? new[] { Do(1), Come(3, 1.2f) } : arm == 1 ? new[] { Do(3), Come(6, .2f) } : new[] { Do(3) };
            if (kind == Thorn) return one ? new[] { Low(), Do(2, .5f) } : new[] { Do(2), Come(6, .4f), Come(4, 2f) };
            // The big one draws back and is fooled well before its ring is gold. Its first blow takes all who stand there: the next come in time for the
            // second, beside the right board, and for the third. (With the box: the first those round it, the second those who stand before the big one, the
            // third the next ones.) And with the other card there is one big one among those who beat.
            if (kind == Hyena && one) return arm == 1 ? new[] { Ring(0, 8), Do(1, .5f), Come(5, 1.35f) } : new[] { Ring(), Come(5, .02f), Do(1, .4f), Come(5, .72f) };
            if (kind == Hyena) return new[] { Do(2), Come(6, .5f) };
            // One block of Ranger's breaks the ring while it is gold, and the hare comes down on that one's head. The two little ones leap along with three joined.
            if (kind == Hare) return one ? new[] { Ring(0, 9), Lies(1, .15f), Goes(1, .75f) } : new[] { Do(3, 0, 9) };
            // His single one while the ring is gold. After his joined ones it is Frost's blows that give health.
            if (kind == Mosquito) return one ? new[] { Ring(), Do(1, 1.0f) } : new[] { Do(2), Lies(1, .35f), Goes(1, .95f) };
            // His single one stops the big one's blow with a handful of wool. After his joined ones they feel their way for a while before anybody pulls at it.
            if (kind == Llama) return one ? new[] { Ring(), Do(1, .75f), Lies(1, 1.4f), Goes(1, 2) } : new[] { Do(2, 0, 9), Lies(1, 1.9f), Goes(1, 2.5f) };
            return one ? new[] { Ring(), Do(1, .75f) } : new[] { Do(2), Come(5, .5f) };
        }

        /// <summary>The llama ties them, and one block of Ranger's shows what that is good for: it strikes one, and all of them feel it. With his scarf Fire goes along with that block.</summary>
        static Beat[] Knits(bool scarf, int block, int card)
        {
            if (block == RoadFight.Round) return new[] { Do(block, 0, 9), Come(8, .9f), Lies(1, 1.2f), Goes(1, 1.8f), Lies(1, 2.7f), Goes(1, 3.3f) };
            // (Greeting, two joined.)
            if (card == 0) return scarf ? new[] { Do(block > 0 ? block : 2, 0, 6), Lies(1, .25f), Goes(1, 1.15f) } : new[] { Do(block > 0 ? block : 2, 0, 9), Lies(1, .55f), Goes(1, 1.15f) };
            if (card == 1) return scarf ? new[] { Do(1, 0, 6), Lies(1, .25f), Goes(1, 1.15f) } : new[] { Tough(9), Do(1), Lies(1, .55f), Goes(1, 1.15f) };
            return scarf ? new[] { Do(2, 0, 6), Lies(1, .25f), Goes(1, 1.1f), Lies(1, 1.75f), Goes(1, 2.35f) } : new[] { Tough(9), Do(2), Lies(1, .5f), Goes(1, 1.05f), Lies(1, 1.65f), Goes(1, 2.2f) };
        }

        /// <summary>Frost freezes them and his stick sends them off; Thorn sows and Fire sets the plants alight; they beat up whoever wears the board and Ranger's arrows fly there.</summary>
        static Beat[] Pairs(int kind, int size) => kind == Stone ? new[] { Lies(2, 0, 7), Goes(2, .6f), Do(size, 1.15f), Come(6, 1.5f) }
            : kind == Thorn ? new[] { Do(size, 0, 6), Come(4, .3f), Lies(1, .5f), Goes(1, 1.15f), Come(5, 1.6f), Come(5, 3.2f), Come(4, 4.8f) }
            : new[] { Do(size, 0, 8), Lies(2, .5f), Goes(2, 1.25f), Come(6, 1.5f) };

        /// <summary>What shows this block, or this card, best.</summary>
        static Beat[] Script(int kind, int arm, int block, int card)
        {
            if (card > 2) return Second(kind, arm, card == 3);
            bool one = card == 1;
            // A weapon that is made for two: what it does together with the other one's block. (Without a block, 0, he greets with two joined.)
            if (card == 0 && block < RoadFight.Round && RoadFinds.Of(kind, arm) != null) return Pairs(kind, block > 0 ? block : 2);
            // The pan needs small ones before it and a big one behind them, and new ones when those are up there.
            if (kind == Stone && arm == 2 && card == 0 && block < RoadFight.Round) return new[] { Do(block), Come(6, .6f) };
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
            if (kind == Thorn && arm > 0 && (card > 0 || block < RoadFight.Round)) return new[] { Do(card == 0 ? block : 2), Come(5, .6f), Come(5, (float)RoadFight.FlowerTime - (card == 2 ? .8f : 1.6f)) };
            if (kind == Thorn) return card == 0 ? new[] { Hurts(block), Do(block, .15f) } : one ? new[] { Do(2), Come(6, .5f) } : new[] { Do(2) };
            // Three joined take the big one, less a small one: the others who stand there beat it up. Where his face jumps on to, or his box, new ones have to stand by then, not behind the right board.
            if (kind == Hyena) return card == 0 ? new[] { Do(block) } : one ? new[] { Do(1) } : arm == 1 ? new[] { Do(2), Come(8, .58f) } : new[] { Come(8, 0), Do(2, .35f) };
            // Without a block (0): two of Ranger's wake him, that is what he is for, and so he greets. With the first card one of his own follows while his ears are still
            // up, and by then new ones stand there; with the second some have to be left, into whom those fly who fell.
            if (kind == Hare && card == 0) return block > 0 ? new[] { Do(block, 0, 9) } : new[] { Lies(2, 0, 9), Goes(2, .6f) };
            if (kind == Hare) return one ? new[] { Lies(2, 0, 9), Goes(2, .6f), Come(8, .65f), Do(1, 2.15f) } : new[] { Do(2, 0, 14) };
            // Without a block he greets: Frost's one holds them still, and he stings them all (or with his straw he drinks the big one dry). Where he has stung them Frost's hits twice as hard; and
            // while they are held every one he empties is one sting more, for whoever has come meanwhile.
            if (kind == Mosquito && card == 0) return block > 0 ? new[] { Do(block, 0, 6) } : new[] { Lies(1, 0, 6), Goes(1, .6f), Do(arm == 1 ? 3 : 1, 1.0f) };
            if (kind == Mosquito) return one ? new[] { Lies(1, 0, 6), Do(1, .45f), Goes(1, 1.0f) } : new[] { Lies(1, 0, 6), Come(8, .1f), Goes(1, .6f), Do(arm == 1 ? 3 : 2, 1.0f) };
            if (kind == Llama) return Knits(arm == 1, block, card);
            // The crossbow has its five in somebody with the second one; an arrow of the bow stops the big one's blow.
            if (one && arm == 1) return new[] { Do(3), Do(3, .5f) };
            return card == 0 && arm == 0 && block < RoadFight.Round ? new[] { Ring(), Do(block, .75f) } : new[] { Do(card == 0 ? block : 3) };
        }

        /// <summary>He has come onto the road, or his own face is pressed.</summary>
        void Greet() => Show(Mated ? 0 : 3, 0, false);

        void Show(int block, int card, bool again)
        {
            Clears();
            script = Script(about, Arm, block, card);
            shown = (block, card);
            loops = again;
            beat = -1;
            idle = clock = 0;
            greets = -1;
            softly = more = false;
        }

        /// <summary>The pointer is on this block or this card (0, 0: on nothing): he shows it as long as it stays there.</summary>
        void Points(int block, int card)
        {
            on = (block, card);
            if (block == 0 && card == 0)
            {
                // (Only what the pointer asked for ends with it. What a press has begun goes on, the press on a weapon too: its row is drawn anew under the pointer.)
                if (loops && beat < 0) script = null;
                loops = false;
                return;
            }
            if (!Ready || script != null && loops && shown == (block, card)) return;
            Show(block, card, true);
        }

        /// <summary>A block is pressed: he does it, now.</summary>
        void Press(int size)
        {
            if (!Ready) return;
            greets = -1;
            softly = more = false;
            Clears();
            Wears(0);
            // There has to be something to heal.
            if (about == Thorn && (Arm == 0 || size == RoadFight.Round) && Worn != 2) Lacks(size);
            Fight.Cast(size);
            skills.Pops(size);
            // (What the llama has tied is good for nothing by itself: another one's block follows. And so with the chilli plants and the dartboard.)
            if (about == Llama || (about == Thorn || about == Hyena) && size < RoadFight.Round && RoadFinds.Of(about, Arm) != null)
            {
                script = Script(about, Arm, size, 0);
                shown = (size, 0);
                loops = on == shown;
                beat = 1;
                idle = clock = 0;
                return;
            }
            // And shows it again in a while, if the pointer stays.
            if (script == null) return;
            beat = script.Length;
            clock = 0;
        }

        /// <summary>He wears what he has, and of this card's pair this one (0: only what he has).</summary>
        void Wears(int card)
        {
            Fight.Stands.Pick = card == 1 || card == 2 ? card : Worn;
            Fight.Stands.Fork = card > 2 ? card - 2 : Forked;
        }

        /// <summary>He lacks as much health as this block of Thorn's gives: the number over him is the one under it.</summary>
        void Lacks(int size)
        {
            var s = Fight.Stands;
            s.Hp = Math.Max(.01, s.MaxHp - RoadFight.Heals(size, s.Might));
        }

        /// <summary>They still beat each other up, or the hyena's face or box is on its way: he does not show it again before that is over.</summary>
        bool Brawls => Fight.Brawls.Count > 0 || Fight.Shots.Exists(s => s.Look == RoadLook.Face || s.Look == RoadLook.Box);

        /// <summary>So long after he has shown something the hare is woken once more: he has gone home and slept for a while by then. And the mosquito is helped once more.</summary>
        const float Sleeps = 3.9f;

        void StepShow(float dt)
        {
            // The pointer was there already when no press counted yet (it opens with a card right under it): he is told only once.
            if (on != (0, 0)) Points(on.block, on.card);
            // (Whoever needs a partner greets again and again, as long as nothing is pointed at. While another page lies over this one he waits with it.)
            if (Mated && script == null && greets < 0 && on == (0, 0) && Ready) { greets = Sleeps; more = true; }
            if (greets >= 0 && (!Mated || Bare) && (greets -= dt) < 0) { bool once = more; Greet(); softly = once; }
            if (script == null) return;
            if (beat < 0)
            {
                // Until enough of them stand there; the pointer may only be passing.
                idle += dt;
                if (idle < .14f || !Fight.Ready(Math.Max(4, script[0].Stand)) && idle < 4.5f) return;
                // A ring that closes already is this script's: his wall comes up in time for it, not for the next one. And without a ring there is
                // nothing to stop: right after a blow the big one needs a breath first.
                bool ring = script[0].Ring;
                if (ring && Fight.Closing == null && !Fight.Rears() && idle < 4.5f) return;
                beat = ring ? 1 : 0;
                clock = ring && Fight.Closing != null ? (float)Fight.Closing.T : 0;
                Wears(shown.card);
                Fight.Stands.Hp = Fight.Stands.MaxHp;
            }
            clock += dt;
            while (beat < script.Length && clock >= script[beat].At)
            {
                var b = script[beat++];
                if (b.Ring) Fight.Rears();
                if (b.Hurt > 0) Lacks(b.Hurt);
                if (b.Low) Fight.Stands.Hp = Fight.Stands.MaxHp * .3;
                if (b.Stout) Fight.Stout();
                if (b.Cast > 0) { Fight.Cast(b.Cast); skills.Pops(b.Cast); }
                if (b.Come > 0) Fight.Come(b.Come);
                bool two = about == Llama && Fight.Scarf != null;
                if (b.Lies > 0)
                {
                    mate.Lies(b.Lies);
                    if (two) { fellow.Lies(Fight.Scarf.Size); tie.Lies(Fight.Scarf.Size); }
                }
                if (b.Goes > 0)
                {
                    mate.Goes();
                    if (two) { fellow.Goes(); tie.Goes(); }
                    Fight.Partner(b.Goes);
                }
            }
            if (beat < script.Length) return;
            if (!loops) { script = null; return; }
            float since = clock - script[script.Length - 1].At;
            if (since < 1.5f || Brawls && since < 6) return;
            beat = -1;
            idle = 0;
        }

        // --- What is done here ---

        /// <summary>The gold button: one level more.</summary>
        void Pay()
        {
            if (!Ready || time < again) return;
            int kind = about, cost = gains.Price(kind), before = gains.StepsOf(kind);
            var were = (int[])gains.Steps.Clone();
            if (!gains.Give(kind))
            {
                Sfx.Play("denied");
                sheet.No();
                paper.Short();
                return;
            }
            Fight.Level(before + 1);
            hero.Waits = true;
            RoadStore.Save();
            again = time + .3f;
            PlayLog.RoadGift(kind, gains);
            sheet.Shine();
            Said();
            var to = hero;
            paper.Pay(cost, () => scene.Stage.Hud(hero.At.x, hero.At.y), () =>
            {
                if (to == hero) hero.Paid();
                hero.Waits = false;
                Sfx.Play("levelup");
                bool talent = before + 1 == RoadGains.PickAt || before + 1 == RoadGains.ForkAt;
                if (before == 0 || talent) Sfx.Play("rare", .9f);
                if (about != kind || leaving) return;
                // His special is what the second level brought: he does it once. The third and the seventh let him choose a talent.
                if (before == 0) Show(RoadFight.Round, 0, false);
                if (talent && gains.Waits(kind)) chooses = .7f;
            });
            Keep(were);
        }

        /// <summary>Who rests is as strong as the weakest of the three now: he says so.</summary>
        void Keep(int[] were)
        {
            foreach (int k in gains.Rest) if (gains.Owns(k) && gains.StepsOf(k) > were[k]) roster.Tells(k, "Level up", 3);
        }

        /// <summary>A talent is pressed, 1 to 4 (RoadTold.Card): he has it at once, shows it, and it can be changed as often as one likes.</summary>
        void Learn(int n)
        {
            if (!Ready) return;
            chooses = -1;
            int pick = n > 2 ? n - 2 : n;
            if (n > 2 ? gains.Fork(about, pick) : gains.Pick(about, pick))
            {
                RoadStore.Save();
                PlayLog.RoadDeed("chose_" + n, about, gains);
                Sfx.Play("equip");
                Said();
                hero.Paid();
            }
            Show(0, n, false);
        }

        /// <summary>A level has just brought him talents: they turn over where they are chosen.</summary>
        void Brings()
        {
            if (!Ready || skills.Leaf == RoadLeaf.Talents || !gains.Waits(about)) return;
            Sfx.Play("page");
            skills.Open(RoadLeaf.Talents, gains.PickWaits(about) ? 1 : 2);
        }

        /// <summary>The pointer is on this weapon, from 1 on, or this talent, 1 to 4. A weapon that is not his yet he tries, if the pointer stays there.</summary>
        void Over(int weapon, int card)
        {
            Points(0, card);
            trying = weapon > gains.Arms[about] + 1 && weapon == gains.Ware(about) + 1 ? .16f : -1;
            if (trying < 0 && tries >= 0) Tries(-1);
        }

        void Tries(int arm)
        {
            tries = arm;
            trying = -1;
            if (arm >= 0) { Looked(); Sfx.Play("equip"); }
            Dress();
            if (arm >= 0) Show(3, 0, true);
        }

        /// <summary>A weapon is pressed: he takes it in his hand, and for one that is not his yet the way leads to the shop.</summary>
        void Weapon(int arm)
        {
            if (!Ready) return;
            // They come one after the other: only the next one lies there.
            if (!gains.HasArm(about, arm)) { if (arm == gains.Ware(about)) Link(RoadPlace.Shop); else Sfx.Play("denied"); return; }
            if (gains.Hold(about, arm))
            {
                RoadStore.Save();
                PlayLog.RoadDeed("holds", about, gains);
                Sfx.Play("equip");
                Dress();
            }
            Show(3, 0, false);
        }

        // --- Who goes along ---

        /// <summary>Somebody goes instead of him, or stays at home for him: that is asked where all of them are seen.</summary>
        void Team()
        {
            if (!Ready || !gains.Owns(about)) return;
            Sfx.Play("page");
            Link(RoadPlace.Heroes, about);
        }

        // --- The menu, and away ---

        void Menu()
        {
            if (!Ready) return;
            Sfx.Play("page");
            menu = new RoadMenu(Root, MaskClimbTitle.GameName, ("Back", "road-back", true, Back), ("Settings", "road-settings", false, () => { if (!leaving && settings == null) settings = new RoadSettings(Root, () => settings = null); }), ("Quit", "road-quit", false, Quit));
        }

        void Back()
        {
            if (leaving) return;
            menu?.RemoveFromHierarchy();
            menu = null;
            quiet = time + .4f;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>A word on the strip, or "All heroes".</summary>
        void Go(RoadPlace place) { if (Ready) Leave(new RoadTown(place), .12f); }

        /// <summary>Something on his page leads there, and "Back" there leads to him again. `whom`: on the page of all of them it is asked at once who changes places with this one; `asks`: at the
        /// tree, whom to choose.</summary>
        void Link(RoadPlace place, int whom = -1, bool asks = false)
        {
            if (!Ready) return;
            trail.To(new RoadSpot(place));
            Leave(new RoadTown(place, false, asks, whom, trail), .12f);
        }

        /// <summary>"Back": to where he was pressed, in the street, among all of them or in the shop (RoadTrail).</summary>
        void Return()
        {
            if (!Ready) return;
            Sfx.Play("page", .9f);
            var to = trail.Back();
            Leave(to.Hero >= 0 ? new RoadHeroes(to.Hero, to.Leaf, trail) : (GameScreen)new RoadTown(to.Place, trail: trail), .12f);
        }

        /// <summary>Escape or the right button: what lies on top is shut, and with nothing over it his page is left.</summary>
        void Closes()
        {
            if (settings != null) settings.Close();
            else if (menu != null) Back();
            else Return();
        }

        /// <summary>The red banner: the next fight, and with all ten won the end of the climb.</summary>
        void Onward() => Leave(gains.Top ? new RoadTown(RoadPlace.Town, true) : (GameScreen)new RoadScreen(gains.Next), .24f);

        void Leave(GameScreen to, float fade)
        {
            if (leaving) return;
            leaving = true;
            GameRoot.I.Go(to, fade);
        }

        // --- Every frame ---

        public override void Tick(float dt)
        {
            var keys = InputEnabled && !leaving && !NoteBox.Busy ? Keyboard.current : null;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Closes();
            else if (keys != null && keys.hKey.wasPressedThisFrame) dock.Press(RoadPlace.Heroes);
            // (Alt and Enter together are the window's, not his answer.)
            else if (keys != null && Ready && !keys.altKey.isPressed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Onward();
            Step(Mathf.Min(dt, .05f));
        }

        internal void Step(float dt)
        {
            time += dt;
            StepShow(dt);
            if (chooses >= 0 && (chooses -= dt) < 0) Brings();
            if (trying >= 0 && (trying -= dt) < 0 && Ready) Tries(gains.Ware(about));
            if (comes >= 0 && (comes -= dt) < 0) skills.Lands();
            Sfx.Soft = scene.Fx.Shakes = softly ? .3f : 1;
            try
            {
                scene.Play(dt);
                scene.Draw(dt, -1, at + Shift);
            }
            finally { Sfx.Soft = 1; }
            roster.Step(dt);
            sheet.Step(dt);
            skills.Step(dt);
            foreach (var m in mates.Values) m.Step(dt);
            fellow.Step(dt);
            tie.Step(dt);
            paper.Step(dt);
            dock.Step(dt);
            menu?.Step(dt);
        }
    }
}
