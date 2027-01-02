using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The road as one sees it (2026-12-24): the place, who stands on it, what they do there and what is written over them. The fight
    /// (Screens/RoadScreen.cs) and the heroes' page (Screens/RoadHeroes.cs) both show their RoadFight with it, so a block looks the
    /// same in both. It empties RoadFight.Events; what is only the fight's (the paper, the row, the giant's bar) hears of it by Told.
    /// </summary>
    internal sealed class RoadScene
    {
        const int Thorn = 3, Frost = 5, Stone = 6, Hyena = 10, Hare = RoadFight.Hare, Mosquito = RoadFight.Mosquito, Llama = RoadFight.Llama;
        public readonly RoadFight Fight;
        public readonly RoadStage Stage;
        public readonly RoadFx Fx;
        public readonly List<RoadHero> Heroes = new List<RoadHero>();
        public readonly List<RoadFoe> Foes = new List<RoadFoe>();
        /// <summary>Whom the block under the pointer will hit, by their ids.</summary>
        public readonly HashSet<int> Aimed = new HashSet<int>();
        /// <summary>Whose block that is, his seat.</summary>
        public int AimedBy = -1;
        /// <summary>Everything that happens, right before it is drawn: the hero or the monster it happened to.</summary>
        public Action<RoadEvent, RoadHero, RoadFoe> Told;
        public RoadNumbers Numbers { get; private set; }
        /// <summary>So much of the screen is covered at its top, in screen px (the plates of all heroes on their page): nobody leaps up behind it.</summary>
        public float Top;
        readonly Dictionary<int, RoadFoe> foeOf = new Dictionary<int, RoadFoe>();
        readonly Transform world;

        /// <summary>`lead`: where the view begins; `place`: which one (RoadStop.Place); `hour`: what time of day it is there (RoadStage.HourOf); `stretch`: which piece of the
        /// road, the fight's number.</summary>
        public RoadScene(Transform world, RoadFight fight, float lead, int place, RoadStage.Hour hour = RoadStage.Hour.Late, int stretch = 0)
        {
            this.world = world;
            Fight = fight;
            Stage = new RoadStage(world, lead, place, fight.Yard, fight.Around, hour, stretch);
            Fx = new RoadFx(world, fight, RoadStage.Look(place)) { Find = FoeOf, Sky = () => Stage.Middle - 360 / Stage.Zoom, Gets = (h, much) => Numbers?.Heal(h, much) };
        }

        /// <summary>Where the bars and the numbers are written: the bars under everything else, the numbers over it. So many of both, and of the signs, are made at
        /// once behind the black: a skill that hits a whole crowd would make them all in one picture.</summary>
        public void Write(VisualElement bars, VisualElement layer, int numbers = 12, int ready = 4)
        {
            hud = bars;
            Numbers = new RoadNumbers(layer);
            if (Fight.Around) Numbers.Middle = RoadStage.Heart.x;
            Numbers.Ahead(numbers);
            for (int i = 0; i < ready; i++)
            {
                var b = new RoadBar(hud, 64, 7) { On = false };
                b.Set(1, RoadBar.Foe, 0);
                spare.Add(b);
            }
            foreach (var h in Fight.Heroes) if (Fight.Stop.Shrugs(h.Kind)) dull.Add(h.Kind);
            Fx.First(new Vector2(Fight.Heroes.Count > 0 ? (float)Fight.Heroes[0].X : 0, RoadStage.Floor - 60));
            if (dull.Count == 0) return;
            // The signs have a layer of their own under the numbers: a sign says what holds for the whole fight, a number what happens now.
            above = RoadCut.Part(layer.parent, 0, 0, 1280, 720);
            above.PlaceBehind(layer);
            for (int i = 0; i < 4; i++) Rest(Tag());
        }

        /// <summary>He stands on the road from now on.</summary>
        public RoadHero Bring(RoadUnit of)
        {
            var h = new RoadHero(world, of);
            Heroes.Add(h);
            return h;
        }

        public void Send(RoadHero h)
        {
            Heroes.Remove(h);
            h.Drop();
        }

        /// <summary>One of each kind behind the black, so that no kind is built for the first time while they fight.</summary>
        public void Ahead(IEnumerable<int> kinds, float x)
        {
            Fx.Ahead();
            RoadFoe.Ahead(world, Fight.Stop);
            foreach (int k in kinds)
            {
                var one = new RoadFoe(world, new RoadUnit { Kind = k, Of = RoadKits.Foes[k], X = x, Wide = RoadKits.Foes[k].Wide, Hp = 1, MaxHp = 1 }, Fx);
                one.Make();
                one.Drop();
            }
        }

        public RoadHero HeroOf(int id)
        {
            foreach (var h in Heroes) if (h.Of.Id == id) return h;
            return null;
        }
        public RoadFoe FoeOf(int id) => foeOf.TryGetValue(id, out var f) ? f : null;

        void Gone(int i)
        {
            foeOf.Remove(Foes[i].Of.Id);
            Foes[i].Drop();
            Foes.RemoveAt(i);
        }

        /// <summary>The heroes' page turns to somebody who stands farther along the road: this hero's own figure goes from where it still is, and so
        /// does whoever is left within `room` px of `x`.</summary>
        public void Sweep(int kind, float x, float room)
        {
            for (int i = Heroes.Count - 1; i >= 0; i--) if (Heroes[i].Of.Kind == kind || Mathf.Abs(Heroes[i].At.x - x) < room) Send(Heroes[i]);
            for (int i = Foes.Count - 1; i >= 0; i--) if (Mathf.Abs((float)Foes[i].Of.X - x) < room) Gone(i);
        }

        void Meet()
        {
            // On the heroes' page those who fell a while ago are taken off the list, and the crowd and the hero the view has left behind.
            if (Fight.Yard)
            {
                for (int i = Foes.Count - 1; i >= 0; i--)
                    // (Whoever the pan has tossed is on no list meanwhile, and goes by himself.)
                    if (!Fight.Foes.Contains(Foes[i].Of) && !Foes[i].Of.Aloft && !Foes[i].Tossed && (Foes[i].Of.Down || !Stage.Sees((float)Foes[i].Of.X, 200))) Gone(i);
                for (int i = Heroes.Count - 1; i >= 0; i--)
                    if (Heroes[i].Of != Fight.Stands && !Stage.Sees(Heroes[i].At.x, 200)) Send(Heroes[i]);
            }
            foreach (var u in Fight.Foes)
            {
                if (foeOf.ContainsKey(u.Id)) continue;
                var f = new RoadFoe(world, u, Fx);
                Foes.Add(f);
                foeOf[u.Id] = f;
                // Whoever comes in somebody's coat is not on the road's list yet, and is made ready with it.
                if (u.Wears != null) foreach (var o in u.Wears) Foes.Add(foeOf[o.Id] = new RoadFoe(world, o, Fx) { In = u.Id });
            }
        }

        /// <summary>The rules go on by `dt` seconds, and what happened is shown.</summary>
        public void Play(float dt)
        {
            Profiler.BeginSample("road rules");
            Fight.Step(dt);
            Profiler.EndSample();
            Profiler.BeginSample("road events");
            Meet();
            foreach (var e in Fight.Events) Tell(e);
            Fight.Events.Clear();
            Profiler.EndSample();
        }

        /// <summary>Everybody as he is now. `seat`: whose block the pointer is on; `lead`: what the view follows.</summary>
        public void Draw(float dt, int seat, float lead)
        {
            Profiler.BeginSample("road heroes");
            int aims = -1;
            foreach (var h in Heroes)
            {
                h.Fine = 1 / Stage.Zoom;
                if (h.Ride != null) Finds(h);
                if (h.Fly != null) Seeks(h);
                h.Step(dt, h.Of.Seat == seat);
                if (h.Of.Seat == AimedBy) aims = h.Of.Kind;
            }
            Profiler.EndSample();
            Profiler.BeginSample("road stage");
            if (Fight.Boss != null) Stage.Giant((float)Fight.Boss.X, lead, !Fight.Boss.Walking && Fight.Boss.Ice <= 0);
            Stage.Step(dt, lead);
            Profiler.EndSample();
            Profiler.BeginSample("road foes");
            // New figures are built well before they come into sight, one a frame at most.
            bool built = false;
            foreach (var f in Foes)
            {
                if (f.Of.Down) continue;
                if (!f.Made)
                {
                    if (built && !Seen(f, 120) || f.Of.X > Stage.Cam + 2400) continue;
                    f.Make();
                    built = true;
                }
                f.Lit = Aimed.Contains(f.Of.Id);
                if (f.Lit) f.LitBy = aims;
                if (f.Of.Helps != 0 && !f.Helping) f.Goes(FoeOf(f.Of.Helps));
                f.Step(dt, Seen(f, 260));
            }
            Profiler.EndSample();
            Profiler.BeginSample("road effects");
            StepPains(dt);
            Fx.Step(dt, Heroes);
            Profiler.EndSample();
            Profiler.BeginSample("road numbers");
            if (Numbers != null)
            {
                Clears();
                Numbers.Step(dt, Stage);
            }
            if (hud != null) StepBars(dt);
            Profiler.EndSample();
        }

        /// <summary>So high over a head his health takes room, px.</summary>
        const float Bars = 52;
        /// <summary>Where the heads of the three are and the bars over them: no sign hangs there.</summary>
        Rect heads;
        /// <summary>Where the hare comes down, his stamp and all: what hangs over a big one there is gone before he is, until he is off again.</summary>
        Rect lands;
        /// <summary>The numbers are as big as what they say is against a blow of theirs, and keep clear of the heads of those who stand together.</summary>
        void Clears()
        {
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue, foot = float.MinValue, chin = float.MinValue;
            foreach (var h in Heroes)
            {
                // (Ram out on the road is not where they stand.)
                if (h.Of.Down || Math.Abs(h.Of.Out) > 30) continue;
                // (The mosquito's place stays his while he is out.)
                left = Mathf.Min(left, h.Place.x - 46);
                right = Mathf.Max(right, h.Place.x + 46);
                // (With his health over him: a number right above a head was taken for that hero's.)
                top = Mathf.Min(top, h.Place.y - h.Side * .5f - h.Ears - Bars);
                foot = Mathf.Max(foot, h.Floor - 8);
                chin = Mathf.Max(chin, h.Place.y + h.Side * .1f);
            }
            Numbers.Faces = right > left ? Rect.MinMaxRect(left, top, right, foot) : default;
            // Whoever leaps down among them has his own place there as well, from the moment he is over it. If he goes on at once, also until he is up: what he has just done there
            // comes up in that moment, and it stood right across his face.
            Numbers.Out = default;
            if (Rider is RoadHero rider && rider.Of.Leap is RoadLeap leap && !leap.Home && (leap.Landed || leap.T > .6 * leap.Time || Leaves(leap)))
            {
                // (With the paw he holds on with.)
                float soles = rider.Floor - (Leaves(leap) ? rider.Ride.Soles : rider.Ride.Rests), paw = 28 * rider.Way;
                Numbers.Out = Rect.MinMaxRect(rider.At.x - 54 + Mathf.Min(0, paw), soles - rider.Side - rider.Ears, rider.At.x + 54 + Mathf.Max(0, paw), soles);
                Numbers.Rides = rider.Ride.Half;
                Numbers.Leaper = rider.Of.Kind;
            }
            // The mosquito on somebody's head: what he takes there stands beside him.
            else if (Flier is RoadHero flier && flier.Fly.Sits)
            {
                Numbers.Out = Rect.MinMaxRect(flier.At.x - 58, flier.At.y - flier.Side * .5f - flier.Ears, flier.At.x + 58, flier.At.y + flier.Side * .5f);
                Numbers.Rides = Mathf.Max(58, flier.Fly.Goal?.Wide ?? 0);
                Numbers.Leaper = Mosquito;
            }
            // Among them with a block: nothing is written on him, and what he does goes along with the point of his rapier.
            Numbers.Along = 0;
            if (Flier is RoadHero dances && dances.Fly.Out && !dances.Fly.Sits && dances.Fly.Block)
            {
                Numbers.Out = Rect.MinMaxRect(dances.At.x - 46, dances.At.y - dances.Side * .5f - dances.Ears, dances.At.x + 46, dances.At.y + dances.Side * .5f);
                Numbers.Leaper = -1;
                if (!dances.Fly.Straw) Numbers.Along = Mosquito;
            }
            lands = Numbers.Out.width > 0 ? Rect.MinMaxRect(Numbers.Out.xMin - 8, Numbers.Out.yMin, Numbers.Out.xMax + 8, Numbers.Out.yMax + 150) : default;
            if (Rider is RoadHero leaves && leaves.Of.Leap is RoadLeap off && off.Home && off.T < .45 * off.Time)
                lands = Rect.MinMaxRect(leaves.At.x - 90, leaves.At.y - leaves.Side * .5f - leaves.Ears, leaves.At.x + 90, leaves.At.y + leaves.Side * .5f + 150);
            Numbers.Heads = top + Bars;
            Numbers.Giant = Fight.Boss is RoadUnit b && !b.Down && FoeOf(b.Id) is RoadFoe g && g.Made ? (g.Heart.x - (float)b.Wide, g.Heart.x + (float)b.Wide) : default;
            heads = right > left ? Rect.MinMaxRect(left, top + Bars - 22, right, chin) : default;
            // (On the heroes' page all of them are in it, and one stands there.)
            double blow = 0;
            int many = 0;
            foreach (var u in Fight.Heroes) if (!Fight.Yard || !u.Down) { blow += u.Might; many++; }
            if (many > 0) Numbers.Blow = blow / many;
        }

        /// <summary>His joined blocks make all three stronger: they light up in his colour, and a word says what it is.</summary>
        void Gives(int kind, string what)
        {
            foreach (var h in Heroes) if (!h.Of.Down) h.Given(kind);
            Numbers?.Give(what, kind);
        }

        /// <summary>What a hero put on the road a while ago goes off now: one sees round him that it was his.</summary>
        void Answers(int kind)
        {
            foreach (var h in Heroes) if (h.Of.Kind == kind && !h.Of.Down) h.Answers();
        }

        // What a heavy blow took from a hero, while it is still on its way to him.
        struct Pain { public RoadHero Of; public double Amount; public float Left; }
        readonly List<Pain> pains = new List<Pain>();

        void StepPains(float dt, RoadHero only = null)
        {
            for (int i = pains.Count - 1; i >= 0; i--)
            {
                var p = pains[i];
                if (only != null && p.Of != only) continue;
                p.Left -= dt;
                if (p.Left > 0) { pains[i] = p; continue; }
                pains.RemoveAt(i);
                Hurts(p.Of, p.Amount, true);
            }
        }

        /// <summary>Who has sneezed in this very moment (what a blow took is told before the blow itself).</summary>
        RoadFoe Sneezer()
        {
            foreach (var e in Fight.Events)
                if (e.Cue == RoadCue.Smash && FoeOf(e.Who) is RoadFoe f && f.Of.Of.Sneezes && f.Made) return f;
            return null;
        }

        void Hurts(RoadHero hero, double amount, bool heavy)
        {
            hero.Hurt(amount);
            Fx.Harm(hero, amount);
            // Only the heavy blow writes what it took: that is the one to stop.
            if (heavy) Numbers.Lose(hero, amount);
        }

        /// <summary>It is in the picture, or at most `room` px beside it. On the road that is only how far along it is.</summary>
        bool Seen(RoadFoe f, float room)
        {
            var at = RoadStage.At(f.Of.Gx, f.Of.Gz);
            return Stage.Sees(at.x, room) && (!Fight.Around || at.y > Stage.Middle - 360 / Stage.Zoom - room && at.y - f.Tall < Stage.Middle + 360 / Stage.Zoom + room && RoadStage.BehindRidge(f.Of.Gz) < 1);
        }

        /// <summary>The screen is left.</summary>
        public void Drop()
        {
            Fx.Left();
            Stage.Drop();
        }

        void Tell(RoadEvent e)
        {
            var hero = HeroOf(e.Who);
            var foe = FoeOf(e.Who);
            Told?.Invoke(e, hero, foe);
            int by = e.By >= 0 ? Fight.Heroes[e.By].Kind : -1;
            switch (e.Cue)
            {
                case RoadCue.Blow: if (hero != null) Fx.Blow(hero, Fight.Around ? Stands(FoeOf((int)e.Amount)) : Near((float)e.X)); else if (foe != null) Fx.Claw(foe, (float)e.X); break;
                case RoadCue.Act:
                    if (hero == null) break;
                    // (What comes once more by itself takes the light from nobody.)
                    bool again = e.By >= 0;
                    // (Neither does whoever is only dragged along by the llama's scarf: both of them are at it.)
                    bool along = !again && dragged == e.Who;
                    dragged = 0;
                    if (!again && !along) foreach (var h in Heroes) if (h != hero) h.Yields();
                    sore = strung = paired = false;
                    hero.Skill(e.Size, again);
                    Numbers?.Pressed(hero.Of.Kind, again || along);
                    Fx.Act(hero, e.Size, (float)e.Amount);
                    break;
                case RoadCue.Hurt:
                    if (hero != null)
                    {
                        // A sneeze takes a moment to get to him: what it took is seen when the snow is there.
                        var cold = e.Size > 0 ? Sneezer() : null;
                        if (cold != null) pains.Add(new Pain { Of = hero, Amount = e.Amount, Left = Fx.SnowComes(cold, hero.Of) });
                        else Hurts(hero, e.Amount, e.Size > 0);
                    }
                    else if (foe != null && foe.Made)
                    {
                        foe.Struck(e.Amount, e.Size, by);
                        if (by == Hare && e.Look == RoadLook.Stamp) foe.Stamped();
                        // (What runs along the llama's thread is the same press, and the same number.)
                        bool passed = Fx.Strung(foe, e);
                        Fx.Hit(foe, e);
                        if (e.Size > 0 && by >= 0 && by != Mosquito && foe.Of.Itches > 0) Sore(foe, e.By);
                        // A block's number counts everybody it hit. What they strike by themselves is written on those that still stand: whoever falls is seen to fall.
                        // (On the training road only his own numbers: the arrows that wake the hare there are not what the page is about. But where it itches Frost's hits twice as hard, and that is.
                        // So is everything another one does for the llama.)
                        if (e.By >= 0 && (Fight.Stands == null || Fight.Stands.Seat == e.By || Fight.Stands.Kind == Llama || foe.Of.Itches > 0) && (e.Size > 0 || by != Mosquito && !(foe.Of.Of.Small && (foe.Of.Down || foe.Of.Aloft && foe.Of.Hp < 1)))) Numbers.Add(foe, e.Amount, by, e.Size, e.Burst && !passed && !(by == Hare && e.Look == RoadLook.Stamp), e.Dull);
                    }
                    break;
                case RoadCue.Land: Fx.Land(e.Look, e.X, e.Z, e.Size); break;
                case RoadCue.Rear: if (foe != null) Fx.Rear(foe); break;
                case RoadCue.Smash: Fx.Smash(foe, (float)e.X, e.Amount <= 0); break;
                case RoadCue.Stopped:
                    Fx.Stopped(foe, e.Size > 0);
                    // To the wall's left: over the one he throws back stands what that did to him.
                    if (e.Size > 0) Numbers.Held(Fx.WallHeart, e.Amount);
                    break;
                case RoadCue.Crumbled: Fx.Crumbled(); break;
                case RoadCue.Sent: if (foe != null) Fx.Sent(foe); break;
                case RoadCue.Broken:
                    if (foe == null) break;
                    Fx.RingBroken(foe, by);
                    // (Who is turned round by it strikes all the same, only not at the three.)
                    if (foe.Made) Numbers.Say(foe, foe.Of.Wrong > 0 ? "Wrong way!" : "Stopped!", by);
                    break;
                case RoadCue.Healed: if (hero != null) { Fx.Healed(hero, e.Size); Numbers.Heal(hero, e.Amount); } break;
                case RoadCue.Risen: if (hero != null) { hero.Rise(); Fx.Risen(hero); } break;
                case RoadCue.Frozen: if (foe != null) Fx.Iced(foe); break;
                case RoadCue.Thunder: Fx.Thunder(); Answers(Stone); break;
                case RoadCue.Caught: Fx.Caught((float)e.X, (float)e.Z, (float)e.Amount); break;
                case RoadCue.Pop: Fx.Pop(e.X, e.Z, e.Size); break;
                case RoadCue.Fall:
                    if (hero != null) { StepPains(9, hero); hero.Fall(); Sfx.Play("miss", .7f); }
                    else if (foe != null && foe.Made)
                    {
                        // One that was in a belly when that burst.
                        if (foe.Tossed) { foe.Scraps(1); break; }
                        if (foe.Stuck) { foe.FlyOff(e.Size >= 3); Fx.Fell(foe, 0); break; }
                        if (foe.Inside) { foe.BlowOut(new Vector2((float)e.X, RoadStage.Floor - 90)); Fx.Fell(foe, 0); break; }
                        // Out of the heap: it is in pieces where it comes down (RoadFoeFace.cs).
                        if (foe.Thrown) { Fx.Unstick(foe); foe.TumblesOff(0, by); break; }
                        Fx.Fell(foe, e.Size, by);
                        Fx.Unstick(foe);
                        // Ram's second card: it flies into the big one, and that is its end.
                        var into = FoeOf(Fx.Into(e.Who));
                        if (into != null && into.Made) foe.FlyInto(into, Fx.Flight());
                        // (A ball of fire from a chilli plant bursts nobody: whoever it fells burns up.)
                        else foe.Fall(by, e.Size, e.By < 0 || e.Look != RoadLook.Pepper && (by == Hare ? e.Look == RoadLook.Stamp : Fight.Heroes[e.By].Arm == 0));
                    }
                    break;
                // Stone's frying pan (RoadFxPan.cs, RoadFoePan.cs).
                case RoadCue.Toss: Fx.Toss(e.Size, (int)e.Amount); break;
                case RoadCue.Tossed: foe?.Toss(FoeOf((int)e.Amount)); break;
                case RoadCue.Splat: if (foe != null && foe.Made) { foe.Lands(FoeOf((int)e.Amount), e.Size); Fx.Splat(foe, e.Size); Answers(Stone); } break;
                case RoadCue.Slides: foe?.Off(); break;
                // The hyena's silly face and his box (RoadFxFace.cs, RoadFoeFace.cs).
                case RoadCue.Faced:
                    if (foe != null && foe.Made) Fx.Pasted(foe, e.Size);
                    Laughs(e.By, e.Size, (float)e.Amount);
                    break;
                case RoadCue.Piles: if (foe != null && e.Size < FirstToSee) Fx.Sees(foe, 1); break;
                case RoadCue.Tumbles: if (foe != null && foe.Made) foe.Tumbles(e.Size, Fx.Springs((int)e.Amount)); break;
                case RoadCue.Brawled: break;
                case RoadCue.Fooled: if (foe != null && foe.Made) { foe.Fools(FoeOf((int)e.Amount), e.Size > 0); Fx.Sees(foe, foe.Of.Of.Boss ? 2.2f : 1.6f); } break;
                case RoadCue.Slaps: if (foe != null && foe.Made) Fx.Slaps(foe, e.X, e.Z, (float)e.Amount, e.Size); break;
                case RoadCue.Boxed:
                    Fx.Boxed(e.Who, e.X, e.Z, (float)e.Amount, e.Size);
                    Laughs(e.By, e.Size, (float)e.Amount);
                    break;
                case RoadCue.Sprung: Fx.Sprung(e.Who, e.X, e.Z, e.Size); Answers(Hyena); break;
                // The cards of the third level (RoadFxPicks.cs).
                case RoadCue.Back: Comes(e.Who); break;
                case RoadCue.Rolls: Fx.Rolls(); break;
                case RoadCue.Struck: if (foe != null) Fx.Struck(foe); break;
                case RoadCue.Shards: Fx.Shards(e.X, e.Z); break;
                case RoadCue.Slips: if (foe != null) { foe.Slip(); Fx.Slipped(foe); } break;
                case RoadCue.Sticks: if (foe != null) Fx.Stick(foe); break;
                case RoadCue.Quills: if (foe != null) Fx.Quills(foe); break;
                // The cards of the seventh level (RoadFxForks.cs).
                case RoadCue.Quake: Fx.Quake((float)e.X); break;
                case RoadCue.Second: Fx.Second(); break;
                // (What one hero's joined blocks give all three, the talents of level 7, is said once in a word, and lies at their feet as long as it lasts.)
                case RoadCue.Skin: Fx.Skinned(Heroes); Gives(Frost, "Cold skin!"); break;
                case RoadCue.Sap: Fx.Sapped(Heroes); Gives(Thorn, "Faster!"); break;
                case RoadCue.Toppled: if (foe != null && foe.Made) Fx.Toppled(foe, (float)e.Amount); break;
                case RoadCue.Nailed: if (foe != null) Fx.Nail(foe); break;
                // The Toad's trick (RoadFxToad.cs).
                case RoadCue.Licked: if (FoeOf((int)e.Amount) is RoadFoe prey && prey.Made) Fx.Licked(prey); break;
                case RoadCue.Gulped: if (foe != null) { foe.Gulps(); Fx.Gulped(foe, e.Size); } break;
                case RoadCue.Burst: if (foe != null && foe.Made) { if (foe.Of.Down) foe.Bursts(); Fx.Burst(foe, e.Size, (float)e.Amount); } break;
                case RoadCue.Spat: case RoadCue.Spilt:
                    if (foe == null || !(FoeOf((int)e.Amount) is RoadFoe toad)) break;
                    if (foe.Stuck) { foe.ComeOut(foe.Heart); break; }
                    if (e.Size == 0 && toad.Made) Fx.Out(toad, e.Cue == RoadCue.Spat);
                    foe.ComeOut(toad.Mouth);
                    break;
                // The Boar's trick (RoadFxBoar.cs).
                case RoadCue.Spiked: if (foe != null && FoeOf((int)e.Amount) is RoadFoe more && more.Made) { foe.Takes(more); Fx.Spiked(more, e.Size); } break;
                case RoadCue.Strewn: if (foe != null && foe.Made) Fx.Strewn(foe, e.Size, (float)e.Amount); break;
                case RoadCue.Swept:
                    if (foe == null || !foe.Made) break;
                    var sweeps = FoeOf((int)e.Amount);
                    foe.Sweep(sweeps);
                    if (foe.Skittled) Fx.Skittle(foe, sweeps);
                    break;
                // The Lurker as a wheel (RoadFxHoop.cs).
                case RoadCue.Hoop: if (foe != null && foe.Made) Fx.Hoop(foe, e.Size > 0); break;
                case RoadCue.Dizzy: if (foe != null && foe.Made) Fx.Dizzy(foe, e.Size); break;
                // The Revenant's (RoadFxHelmet.cs).
                case RoadCue.Wrong: if (foe != null && foe.Made) Fx.Wrong(foe); break;
                case RoadCue.Blunder: if (foe != null && foe.Made) Fx.Blunder(foe, (float)e.Amount); break;
                // The Mammoth's sneeze comes back from the wall (RoadFxSneeze.cs).
                case RoadCue.Blown: if (foe != null && foe.Made) Fx.Blown(foe, (float)e.Amount); break;
                // The raccoons in one coat (RoadFxCoat.cs).
                case RoadCue.Knocked:
                    if (foe == null || !foe.Made) break;
                    FoeOf((int)e.Amount)?.KnockedOut();
                    Fx.Knocked(foe, e.Size);
                    foe.Lower(e.Size);
                    break;
                case RoadCue.Undressed: if (foe != null && foe.Made) { FoeOf((int)e.Amount)?.StepsOut(); Fx.Undressed(foe); foe.Sinks(); } break;
                case RoadCue.Topples: if (foe != null && foe.Made) Fx.Topples(foe); break;
                case RoadCue.Timber:
                    if (foe == null || !foe.Made) break;
                    foreach (var f in Foes) if (f.Inside && f.In == e.Who) f.WentOver();
                    Fx.Timber(foe, (float)e.Amount);
                    foe.Lies((float)e.Amount);
                    break;
                case RoadCue.Flat: foe?.Presses(); break;
                // The Bogmother on her back (RoadFxMother.cs).
                case RoadCue.Tipped:
                    if (foe == null || !foe.Made) break;
                    Fx.Tipped(foe);
                    break;
                case RoadCue.Upright: if (foe != null && foe.Made) Fx.Upright(foe, e.Size); break;
                // The second weapons of Ram and Frost (RoadFxArms.cs).
                case RoadCue.Heaped: Fx.Heaped(e.X, e.Z, e.Size, (int)e.Amount); break;
                case RoadCue.Slammed: Fx.Slammed(e.X, e.Z, e.Size, (float)e.Amount); break;
                // The hare, who goes off when another one's joined blocks do (RoadFxHare.cs, RoadFxBell.cs).
                case RoadCue.Woken:
                    if (hero == null) break;
                    // (One of the blocks that were pressed wakes him, from where it lay. If nothing was pressed just now, "Well done", from whoever has called him.)
                    Fx.Knocks(hero, by, e.Size, Fight.Yard ? OnStage(RoadSkillSheet.Mate.Lay) : RoadRow.Sent is Vector2 lay ? OnStage(lay) : HeroOf(Fight.Heroes[e.By].Id)?.At ?? hero.At, () =>
                    {
                        hero.Wakes(by);
                        Sfx.Play("wakes");
                        // (It was "My turn!": two of three who saw it took that for "press me now".)
                        if (turns++ < FirstTurns) Numbers?.Hey(hero, "Me too!");
                    });
                    break;
                case RoadCue.Leaps: if (hero != null) Fx.Leaps(hero, e); break;
                case RoadCue.Stamped: if (hero != null) Fx.Stamped(hero, e); break;
                case RoadCue.Folded: if (foe != null && foe.Made) { foe.Fold(); Fx.Folded(foe, (int)e.Amount, e.Size); } break;
                case RoadCue.Rung: if (Rider is RoadHero ringer) Fx.Rung(ringer, e); break;
                case RoadCue.Tipsover:
                    foreach (var f in Foes) if (f.Made && f.Freed) f.Spills();
                    Fx.Tipsover(e);
                    break;
                // The mosquito, whom whoever cannot hit back costs nothing (RoadFly.cs, RoadFxMosquito.cs, RoadFoeDry.cs).
                case RoadCue.Darts: darts = (int)e.Amount; break;
                case RoadCue.Flurry: if (hero != null) Fx.Flurries(hero, e); break;
                case RoadCue.Stung:
                    if (foe == null || !foe.Made || !(Flier is RoadHero stings)) break;
                    // (The one he set out for may be down by now: he is at whom he has stung.)
                    if (e.Size == 0) darts = e.Who;
                    else (stung, stungBy) = (e.Who, e.Block);
                    Fx.Pricked(stings, foe, e);
                    break;
                case RoadCue.Feast:
                    if (hero == null) break;
                    // (Whoever held them for him: in that one's colour.)
                    if (by >= 0) hero.Given(by);
                    if (feasts++ < FirstTurns) Numbers?.Hey(hero, "Feast!", by);
                    break;
                case RoadCue.Fed: if (hero != null) Fx.Feeds(Flier, hero, e.Size, e.Amount); break;
                case RoadCue.Itchy: if (foe != null && foe.Made) Fx.Itches(foe); break;
                case RoadCue.Slapped: if (foe != null && foe.Made) Fx.Slapped(foe); break;
                case RoadCue.Treat: Gives(Mosquito, "Drinks for all!"); break;
                // The llama's thread, whoever hangs on it, and his scarf (RoadFxLlama.cs, RoadFoeHat.cs; how they fall over it is seen on their bodies: RoadFoe.StepTrip).
                case RoadCue.Tied: if (foe != null && foe.Made) Fx.Tied(foe); break;
                case RoadCue.Tugged:
                    Fx.Tugged(foe, by, e.Size, (int)e.Amount, e.By);
                    if (strung || foe == null) break;
                    // (Whoever pulls at it keeps the line of his own colour, or one looks twice for who it was: the hats, the thread and the word say whose help it is.)
                    strung = true;
                    if (e.Amount < 1) { if (tangles++ < FirstTurns && foe.Made) Numbers?.Say(foe, "Tangled!", Llama); }
                    else if (e.Amount > 2 && e.Size > 0 && strings++ < FirstTurns && foe.Made) Numbers?.Say(foe, "All of them!", Llama);
                    break;
                case RoadCue.Torn: Fx.Torn(e.By >= 0); break;
                case RoadCue.Untied: if (foe != null && foe.Made) Fx.Untied(foe); break;
                case RoadCue.Bound: if (foe != null && foe.Made) Fx.Bound(foe); break;
                case RoadCue.Blinded: if (foe != null && foe.Made) Fx.Blinded(foe); break;
                case RoadCue.Shorn: Fx.Shorn(hero, e.Amount > 0); break;
                case RoadCue.Scarfed:
                    if (hero == null) break;
                    Fx.Scarfed();
                    foreach (var h in Heroes) if (RoadFx.Wears(h)) h.Given(Llama);
                    if (ties++ < FirstTurns) Numbers?.Give("Tied together!", Llama);
                    break;
                case RoadCue.Dragged:
                    if (hero == null) break;
                    dragged = e.Who;
                    Fx.Dragged(by);
                    hero.Given(Llama);
                    // (With the third one down he goes twice himself.)
                    if (drags++ < FirstTurns) Numbers?.Give(e.Who == Fight.Heroes[e.By].Id ? "Twice!" : "Both go!", Llama);
                    break;
                // The raccoon's sack, and what the three weapons in it do (RoadFxFinds.cs, RoadFxBoard.cs).
                case RoadCue.Dropped:
                    var find = RoadFinds.All[e.Size];
                    var over = Fx.Dropped(e, find);
                    Numbers?.Found(over, RoadTold.Weapon(find.Kind, find.Arm) + "!", find.Kind, RoadFx.NameStays);
                    break;
                case RoadCue.Pucked:
                    if (foe == null || !foe.Made || !(HeroOf(Fight.Heroes[e.By].Id) is RoadHero sweeps_)) break;
                    Fx.Shoots(sweeps_, foe, e);
                    Pairs(sweeps_, Frost, "Slap shot!", ref shots);
                    break;
                case RoadCue.Lit:
                    if (!(HeroOf(Fight.Heroes[e.By].Id) is RoadHero lights)) break;
                    Fx.Kindled(lights, e);
                    Pairs(Kind(Thorn), by, "On fire!", ref fires);
                    break;
                case RoadCue.Pinned:
                    if (!(HeroOf(Fight.Heroes[e.By].Id) is RoadHero aims)) break;
                    Fx.Pinned(e, aims);
                    // (His whole volley goes to one board: said once for it, also if somebody else's block was pressed meanwhile.)
                    if (e.Size <= 0 || pinned == e.Who) break;
                    pinned = e.Who;
                    paired = false;
                    Pairs(aims, Hyena, "Bullseye!", ref eyes);
                    break;
                case RoadCue.Unpinned: Fx.Unpinned(e); break;
                case RoadCue.Won: foreach (var h in Heroes) if (!h.Of.Down) h.Cheer(); break;
            }
        }

        /// <summary>So often in a fight he says that he comes along: by then one knows him.</summary>
        const int FirstTurns = 3;
        int turns;

        // The weapons made for two (Rules/RoadFinds.cs): it was said for this press already, which board his arrows have struck last, how often each has done it.
        bool paired;
        int pinned, shots, fires, eyes;

        /// <summary>This one's block does more by what another one has done: that is seen round him in the other one's colour, once a press, and the first times a word says it.</summary>
        void Pairs(RoadHero who, int with, string word, ref int said)
        {
            if (paired || who == null) return;
            paired = true;
            who.Given(with);
            if (said++ < FirstTurns) Numbers?.Hey(who, word, with);
        }

        /// <summary>Who of those who still stand this is, by the mask's number; null: he is not here.</summary>
        RoadHero Kind(int kind)
        {
            foreach (var h in Heroes) if (h.Of.Kind == kind && !h.Of.Down) return h;
            return null;
        }

        // The llama: this press has pulled at his thread already; so often one of them, or all of them, felt it; whom his scarf drags along right now, how often it was thrown and how often it did.
        bool strung;
        int strings, tangles, dragged, ties, drags;

        RoadHero Rider
        {
            get
            {
                foreach (var h in Heroes) if (h.Ride != null) return h;
                return null;
            }
        }

        // --- The mosquito ---

        RoadHero Flier
        {
            get
            {
                foreach (var h in Heroes) if (h.Fly != null) return h;
                return null;
            }
        }
        // Whom he has set out for by himself; whom a block of his has stung last, and which one that was; so many feasts he has had; this block has found a sore spot already, and so many
        // times one was found.
        int darts, stung, stungBy, feasts, sores;
        bool sore;

        /// <summary>Whom he flies at right now, where that is, and with what.</summary>
        void Seeks(RoadHero h)
        {
            var fly = h.Fly;
            RoadFlurry now = null;
            fly.Swarm = false;
            foreach (var f in Fight.Flurries) if (f.By == h.Of.Seat) { if (f.Swarm) fly.Swarm = true; else now = f; }
            fly.Straw = now != null && now.Straw;
            bool blow = h.Of.Doing == RoadAct.Blow;
            // (After the last one of a block he keeps to the one he has stung last; if that is empty and nobody else is there he goes home.)
            var next = now?.Next;
            int id = next != null ? next.Id : now != null ? stungBy == now.Id ? stung : fly.GoalId : blow ? darts : 0;
            fly.Block = now != null && (next != null || FoeOf(id) is RoadFoe last && !last.Of.Down);
            if (id != 0 && FoeOf(id) is RoadFoe foe && foe.Made && foe.Fig != null)
            {
                fly.GoalId = id;
                fly.Goal = new RoadFly.Mark { Heart = foe.Heart, Crest = foe.Crest, Feet = foe.Feet.y, Wide = (float)foe.Of.Wide };
                (fly.Left, fly.Right) = (float.MaxValue, float.MinValue);
                foreach (var o in Heroes)
                {
                    // (Ram out on the road is not where they stand.)
                    if (o == h || o.Of.Down || Math.Abs(o.Of.Out) > 30 || Mathf.Abs(o.Floor - foe.Feet.y) > 70) continue;
                    fly.Left = Mathf.Min(fly.Left, o.Place.x);
                    fly.Right = Mathf.Max(fly.Right, o.Place.x);
                }
            }
            // (Whoever is gone while he is on his way there: to where that was.)
            else if (now == null && !blow) fly.Goal = null;
        }

        /// <summary>"Itch": this block of one of the others has found the spot, and hits twice as hard there: he lights up in the mosquito's colour, and the first times a word says why.</summary>
        void Sore(RoadFoe foe, int seat)
        {
            if (sore) return;
            sore = true;
            HeroOf(Fight.Heroes[seat].Id)?.Given(Mosquito);
            if (sores++ < FirstTurns) Numbers?.Say(foe, "Sore spot!", Mosquito);
        }

        // On whose head he comes down: asked from the moment he begins to fall until he is there (small ones may still get under the bell). Then he keeps to that head, wherever it goes.
        RoadLeap leaps;
        RoadFoe under;
        // He has begun it from where he had just come down, not from his place.
        bool onward;
        bool Leaves(RoadLeap l) => onward && l == leaps && l.T < .3 * l.Time;
        void Finds(RoadHero h)
        {
            var l = h.Of.Leap;
            // (His ears stay in the picture, wherever he leaps; on the heroes' page at least his eyes: his face ends 153 px over his soles.)
            h.Ride.Room = h.Floor - (Stage.Middle - (360 - Top) / Stage.Zoom) - h.Side - h.Ears - 12;
            h.Ride.Eyes = Top > 0 ? h.Ride.Room + h.Side + h.Ears + 12 - 153 : 10000;
            if (l != leaps) { onward = leaps != null && leaps.Landed; leaps = l; under = null; }
            if (l != null && !l.Home && !l.Landed && l.T >= .45 * l.Time) under = Fight.HeadUnder(l) is RoadUnit on ? FoeOf(on.Id) : null;
            if (under != null && (!under.Made || under.Of.Down)) under = null;
            if (under == null) { h.Ride.Head = null; return; }
            var off = under.Crest - RoadStage.At(l.X1, l.Z1);
            h.Ride.Head = new Vector2(off.x, -off.y);
        }

        /// <summary>Over so many of those who run to a heap stands an "!".</summary>
        const int FirstToSee = 3;

        /// <summary>From three joined on he bends over with laughter as long as they are at it.</summary>
        void Laughs(int seat, int size, float seconds)
        {
            if (size < 3 || seat < 0 || seat >= Fight.Heroes.Count) return;
            HeroOf(Fight.Heroes[seat].Id)?.Laugh(seconds);
        }

        /// <summary>That block flies back to its place in the row, wherever that is by then: the view goes on meanwhile. Pressed while it still flies it has none any more, and it goes on to the last one.</summary>
        void Comes(int block)
        {
            var to = Place(block);
            // On the heroes' page only as long as the same one stands there: the view runs on to the next, his block stays behind with him.
            var who = Fight.Stands;
            double stood = Fight.Yard ? who.X : 0;
            Fx.Back(() => (Fight.Yard ? Fight.Stands == who && who.X == stood : Fight.IndexOf(block) >= 0) ? to = Place(block) : to);
        }

        /// <summary>Where a block lies in the row (Ui/RoadRow.cs), stage px; on the heroes' page his single one, on the board (Ui/RoadSkillSheet.cs).</summary>
        Vector2 Place(int block)
        {
            return OnStage(Fight.Yard ? RoadSkillSheet.Single : RoadRow.Middle(Mathf.Max(0, Fight.IndexOf(block))));
        }

        /// <summary>A place on the screen (design px) as the stage counts.</summary>
        Vector2 OnStage(Vector2 hud) => new Vector2(Stage.Cam + (hud.x - 640) / Stage.Zoom, Stage.Middle + (hud.y - 360) / Stage.Zoom);

        static RoadFoe Stands(RoadFoe f) => f != null && f.Made && !f.Of.Down ? f : null;

        /// <summary>The monster that stands where a blow landed; nobody when that blow felled it (the next one may stand far off).</summary>
        RoadFoe Near(float x)
        {
            RoadFoe best = null;
            float near = 150;
            foreach (var f in Foes)
            {
                float off = Mathf.Abs((float)f.Of.X - x);
                if (f.Made && !f.Of.Down && !f.Inside && !f.Tossed && off < near) { best = f; near = off; }
            }
            return best;
        }

        // --- What is left of the big ones ---

        /// <summary>The bars, and what no number may cover (null: none of the three is resisted).</summary>
        VisualElement hud, above;
        /// <summary>The signs over the big ones; they go with the bars once a fight is over.</summary>
        public bool Signs { set { if (above != null) above.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; } }
        readonly Dictionary<int, RoadBar> bars = new Dictionary<int, RoadBar>();
        readonly List<RoadBar> spare = new List<RoadBar>();
        readonly List<int> gone = new List<int>();
        /// <summary>Over the big ones that resist one of those who go: whose blows they resist. Of two who stand close together only one has it, or it would read
        /// "resists resists". The giant's is on his own board (RoadWay).</summary>
        readonly Dictionary<int, VisualElement> tags = new Dictionary<int, VisualElement>();
        /// <summary>How far each has stepped aside from the heads of the three (px of the road) and how much of it is seen. It never hangs before their faces; where it would
        /// have to step farther than Aside it goes. Both take their time: a monster that draws back and strikes comes near and leaves again, and the sign blinked.</summary>
        readonly Dictionary<int, Vector2> asides = new Dictionary<int, Vector2>();
        const float Aside = 96;
        readonly Stack<VisualElement> spareTags = new Stack<VisualElement>();
        readonly List<int> dull = new List<int>();
        readonly List<float> told = new List<float>();
        VisualElement Tag() => RoadResist.Plate(above, 180, 0, "Resists", dull, 24, false);
        // Not display None: with that it would be laid out and drawn anew each time it comes back.
        static void Hide(VisualElement tag) { tag.style.opacity = 0; tag.style.translate = new Translate(-2000, 0); }
        void Rest(VisualElement tag) { Hide(tag); spareTags.Push(tag); }

        bool Beside(float x)
        {
            // (As wide as the sign is, with a face or two.)
            foreach (float t in told) if (Mathf.Abs(t - x) < 74 + 27 * dull.Count) return true;
            return false;
        }

        void StepTags(float dt)
        {
            if (dull.Count == 0) return;
            float half = (47 + 13.5f * (dull.Count - 1)) / Stage.Zoom;
            Numbers?.Plates.Clear();
            gone.Clear();
            foreach (var kv in tags) if (!foeOf.TryGetValue(kv.Key, out var f) || f.Of.Down) gone.Add(kv.Key);
            foreach (int id in gone) { Rest(tags[id]); tags.Remove(id); asides.Remove(id); }
            told.Clear();
            foreach (var f in Foes)
            {
                var u = f.Of;
                if (u.Kind != Fight.Stop.Hard || u.Down || u.Of.Boss || !f.Made) continue;
                f.Sign = 52;
                if (!tags.TryGetValue(u.Id, out var t)) tags[u.Id] = t = spareTags.Count > 0 ? spareTags.Pop() : Tag();
                var plate = new Rect(f.Crown.x - half, f.Crown.y - 74, 2 * half, 60);
                bool known = asides.TryGetValue(u.Id, out var aside);
                float way = 0, seen = 1, fast = 6;
                // Behind the far bank nobody sees it yet, and a sign over nothing says nothing.
                if (Fight.Around && RoadStage.BehindRidge(u.Gz) > .5f) (seen, fast) = (0, 16);
                else if (lands.width > 0 && lands.Overlaps(plate)) (way, seen, fast) = (aside.x, 0, 16);
                else if (heads.width > 0 && heads.Overlaps(plate))
                {
                    way = Fight.Around && plate.center.x < heads.center.x ? heads.xMin - plate.xMax : heads.xMax - plate.xMin;
                    if (Mathf.Abs(way) > Aside) { way = aside.x; seen = 0; }
                }
                aside = known ? new Vector2(Mathf.MoveTowards(aside.x, way, 700 * dt), Mathf.MoveTowards(aside.y, seen, fast * dt)) : new Vector2(way, seen);
                asides[u.Id] = aside;
                var at = Stage.Hud(f.Crown.x + aside.x, f.Crown.y - 14);
                // (Not over its head while something happens to its helmet.)
                if (at.x <= -60 || at.x >= 1340 || u.Wrong > 0 || aside.y <= 0) { Hide(t); f.Sign = 0; continue; }
                // Another one's is there: this one goes, and comes back only when that has been away for a third of a second. (With every heavy blow of the one in front it flashed up.)
                if (Beside(at.x)) { asides[u.Id] = new Vector2(aside.x, -2); Hide(t); f.Sign = 0; continue; }
                told.Add(at.x);
                plate.x += aside.x;
                Numbers?.Plates.Add(plate);
                t.style.opacity = aside.y;
                t.style.translate = new Translate(at.x - 180, at.y - 40);
            }
        }

        void StepBars(float dt)
        {
            StepTags(dt);
            gone.Clear();
            foreach (var kv in bars) if (!foeOf.TryGetValue(kv.Key, out var f) || f.Of.Down) gone.Add(kv.Key);
            foreach (int id in gone) { bars[id].On = false; spare.Add(bars[id]); bars.Remove(id); }
            foreach (var f in Foes)
            {
                var u = f.Of;
                // The small ones go down at one stroke, no bar for those; the giant's is the screen's own.
                if (u.Down || u.Of.Boss || u.Of.Small || !f.Made || u.Hp >= u.MaxHp) continue;
                if (!bars.TryGetValue(u.Id, out var b))
                {
                    if (spare.Count > 0) { b = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); }
                    else b = new RoadBar(hud, 64, 7);
                    b.Trail = 1;
                    b.On = true;
                    bars[u.Id] = b;
                }
                // (Under him it waits, and what he took is seen to go as he leaps off.)
                bool under = lands.width > 0 && lands.Overlaps(new Rect(f.Crown.x - 32 / Stage.Zoom, f.Crown.y - 14, 64 / Stage.Zoom, 11));
                b.On = !under;
                b.Set((float)(u.Hp / u.MaxHp), RoadBar.Foe, under ? 0 : dt);
                b.At(Stage.Hud(f.Crown.x, f.Crown.y - 14));
            }
        }
    }
}
