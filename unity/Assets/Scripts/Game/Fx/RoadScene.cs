using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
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
        const int Stone = 6;
        public readonly RoadFight Fight;
        public readonly RoadStage Stage;
        public readonly RoadFx Fx;
        public readonly List<RoadHero> Heroes = new List<RoadHero>();
        public readonly List<RoadFoe> Foes = new List<RoadFoe>();
        /// <summary>Whom the block under the pointer will hit, by their ids.</summary>
        public readonly HashSet<int> Aimed = new HashSet<int>();
        /// <summary>Everything that happens, right before it is drawn: the hero or the monster it happened to.</summary>
        public Action<RoadEvent, RoadHero, RoadFoe> Told;
        public RoadNumbers Numbers { get; private set; }
        readonly Dictionary<int, RoadFoe> foeOf = new Dictionary<int, RoadFoe>();
        readonly Transform world;

        /// <summary>`lead`: where the view begins; `place`: which one (RoadStop.Place).</summary>
        public RoadScene(Transform world, RoadFight fight, float lead, int place)
        {
            this.world = world;
            Fight = fight;
            Stage = new RoadStage(world, lead, place, fight.Yard);
            Fx = new RoadFx(world, fight, RoadStage.Look(place)) { Find = FoeOf };
        }

        /// <summary>Where the bars and the numbers are written: the bars under everything else, the numbers over it.</summary>
        public void Write(VisualElement bars, VisualElement layer)
        {
            hud = bars;
            Numbers = new RoadNumbers(layer);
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
            foreach (int k in kinds)
            {
                var one = new RoadFoe(world, new RoadUnit { Kind = k, Of = RoadKits.Foes[k], X = x, Wide = RoadKits.Foes[k].Wide, Hp = 1, MaxHp = 1 }, Fx);
                one.Make();
                one.Drop();
            }
        }

        public RoadHero HeroOf(int id) => Heroes.Find(h => h.Of.Id == id);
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
                    if (!Fight.Foes.Contains(Foes[i].Of) && (Foes[i].Of.Down || !Stage.Sees((float)Foes[i].Of.X, 200))) Gone(i);
                for (int i = Heroes.Count - 1; i >= 0; i--)
                    if (Heroes[i].Of != Fight.Stands && !Stage.Sees(Heroes[i].At.x, 200)) Send(Heroes[i]);
            }
            foreach (var u in Fight.Foes)
            {
                if (foeOf.ContainsKey(u.Id)) continue;
                var f = new RoadFoe(world, u, Fx);
                Foes.Add(f);
                foeOf[u.Id] = f;
            }
        }

        /// <summary>The rules go on by `dt` seconds, and what happened is shown.</summary>
        public void Play(float dt)
        {
            Fight.Step(dt);
            Meet();
            foreach (var e in Fight.Events) Tell(e);
            Fight.Events.Clear();
        }

        /// <summary>Everybody as he is now. `seat`: whose block the pointer is on; `lead`: what the view follows.</summary>
        public void Draw(float dt, int seat, float lead)
        {
            foreach (var h in Heroes) h.Step(dt, h.Of.Seat == seat);
            if (Fight.Boss != null) Stage.Giant((float)Fight.Boss.X, lead, !Fight.Boss.Walking && Fight.Boss.Ice <= 0);
            Stage.Step(dt, lead);
            // New figures are built well before they come into sight, one a frame at most.
            bool built = false;
            foreach (var f in Foes)
            {
                if (f.Of.Down) continue;
                if (!f.Made)
                {
                    if (built && !Stage.Sees((float)f.Of.X, 120) || f.Of.X > Stage.Cam + 2400) continue;
                    f.Make();
                    built = true;
                }
                f.Lit = Aimed.Contains(f.Of.Id);
                f.Step(dt, Stage.Sees((float)f.Of.X, 260));
            }
            Fx.Step(dt, Heroes);
            Numbers?.Step(dt, Stage);
            if (hud != null) StepBars(dt);
        }

        /// <summary>The screen is left.</summary>
        public void Drop() => Stage.Drop();

        void Tell(RoadEvent e)
        {
            var hero = HeroOf(e.Who);
            var foe = FoeOf(e.Who);
            Told?.Invoke(e, hero, foe);
            int by = e.By >= 0 ? Fight.Heroes[e.By].Kind : -1;
            switch (e.Cue)
            {
                case RoadCue.Blow: if (hero != null) Fx.Blow(hero, Near((float)e.X)); else if (foe != null) Fx.Claw(foe, (float)e.X); break;
                case RoadCue.Act: if (hero != null) { hero.Skill(e.Size); Fx.Act(hero, e.Size, (float)e.Amount); } break;
                case RoadCue.Hurt:
                    if (hero != null)
                    {
                        hero.Hurt(e.Amount);
                        Fx.Harm(hero, e.Amount);
                        // Only the heavy blow writes what it took: that is the one to stop.
                        if (e.Size > 0) Numbers.Lose(hero, e.Amount);
                    }
                    else if (foe != null && foe.Made)
                    {
                        foe.Struck(e.Amount, e.Size);
                        Fx.Hit(foe, e);
                        // Of the small ones only those that still stand: where a crowd dies one sees it die, not numbers.
                        if (e.By >= 0 && !(foe.Of.Of.Small && foe.Of.Down)) Numbers.Add(foe, e.Amount, by, e.Size, e.Burst, e.Dull);
                    }
                    break;
                case RoadCue.Land: Fx.Land(e.Look, (float)e.X, e.Size); break;
                case RoadCue.Rear: if (foe != null) Fx.Rear(foe); break;
                case RoadCue.Smash: Fx.Smash(foe, (float)e.X, e.Amount <= 0); break;
                case RoadCue.Stopped:
                    Fx.Stopped(e.Size > 0);
                    // To the wall's left: over the one he throws back stands what that did to him.
                    if (e.Size > 0) Numbers.Held(Fx.WallHeart + new Vector2(-96, -8), e.Amount);
                    break;
                case RoadCue.Crumbled: Fx.Crumbled(); break;
                case RoadCue.Sent: if (foe != null) Fx.Sent(foe); break;
                case RoadCue.Broken:
                    if (foe == null) break;
                    Fx.RingBroken(foe, by);
                    if (foe.Made) Numbers.Say(foe, "Stopped!", by);
                    break;
                case RoadCue.Healed: if (hero != null) { Fx.Healed(hero, e.Size); Numbers.Heal(hero, e.Amount); } break;
                case RoadCue.Risen: if (hero != null) { hero.Rise(); Fx.Risen(hero); } break;
                case RoadCue.Frozen: if (foe != null) Fx.Iced(foe); break;
                case RoadCue.Thunder: Fx.Thunder(); break;
                case RoadCue.Caught: Fx.Caught((float)e.X, (float)e.Amount); break;
                case RoadCue.Pop: Fx.Pop((float)e.X, e.Size); break;
                case RoadCue.Fall:
                    if (hero != null) { hero.Fall(); Sfx.Play("miss", .7f); }
                    else if (foe != null && foe.Made)
                    {
                        Fx.Fell(foe, e.Size);
                        Fx.Unstick(foe);
                        // Ram's second card: it flies into the big one, and that is its end.
                        var into = FoeOf(Fx.Into(e.Who));
                        if (into != null && into.Made) foe.FlyInto(into, Fx.Flight());
                        else foe.Fall(by, e.Size, e.By < 0 || Fight.Heroes[e.By].Arm == 0);
                    }
                    break;
                // The cards of the third level (RoadFxPicks.cs).
                case RoadCue.Back: Fx.Back(Place(e.Who)); break;
                case RoadCue.Rolls: Fx.Rolls(); break;
                case RoadCue.Struck: if (foe != null) Fx.Struck(foe); break;
                case RoadCue.Shards: Fx.Shards((float)e.X); break;
                case RoadCue.Slips: if (foe != null) { foe.Slip(); Fx.Slipped(foe); } break;
                case RoadCue.Sticks: if (foe != null) Fx.Stick(foe); break;
                case RoadCue.Quills: if (foe != null) Fx.Quills(foe); break;
                // The cards of the seventh level (RoadFxForks.cs).
                case RoadCue.Quake: Fx.Quake((float)e.X); break;
                case RoadCue.Second: Fx.Second(); break;
                case RoadCue.Skin: Fx.Skinned(Heroes); break;
                case RoadCue.Sap: Fx.Sapped(Heroes); break;
                case RoadCue.Toppled: if (foe != null && foe.Made) Fx.Toppled(foe, (float)e.Amount); break;
                case RoadCue.Nailed: if (foe != null) Fx.Nail(foe); break;
                // The second weapons of Ram and Frost (RoadFxArms.cs).
                case RoadCue.Heaped: Fx.Heaped((float)e.X, e.Size, (int)e.Amount); break;
                case RoadCue.Slammed: Fx.Slammed((float)e.X, e.Size, (float)e.Amount); break;
                case RoadCue.Won: foreach (var h in Heroes) if (!h.Of.Down) h.Cheer(); break;
            }
        }

        /// <summary>Where a block lies in the row (Ui/RoadRow.cs), stage px; on the heroes' page his single one, on the board (Ui/RoadSkillSheet.cs).</summary>
        Vector2 Place(int block)
        {
            var hud = Fight.Yard ? RoadSkillSheet.Single : new Vector2(216 + 106 * Mathf.Max(0, Fight.IndexOf(block)), 636);
            return new Vector2(Stage.Cam + (hud.x - 640) / Stage.Zoom, Stage.Middle + (hud.y - 360) / Stage.Zoom);
        }

        /// <summary>The monster that stands where a blow landed; nobody when that blow felled it (the next one may stand far off).</summary>
        RoadFoe Near(float x)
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

        // --- What is left of the big ones ---

        VisualElement hud;
        readonly Dictionary<int, RoadBar> bars = new Dictionary<int, RoadBar>();
        readonly List<RoadBar> spare = new List<RoadBar>();
        readonly List<int> gone = new List<int>();
        /// <summary>Over every big one that resists one of those who go: the sign and whose blows it resists. The giant's is on his own board (RoadWay).</summary>
        readonly Dictionary<int, VisualElement> tags = new Dictionary<int, VisualElement>();
        List<int> dull;

        void StepTags()
        {
            if (dull == null)
            {
                dull = new List<int>();
                foreach (var h in Fight.Heroes) if (Fight.Stop.Shrugs(h.Kind)) dull.Add(h.Kind);
            }
            if (dull.Count == 0) return;
            gone.Clear();
            foreach (var kv in tags) if (!foeOf.TryGetValue(kv.Key, out var f) || f.Of.Down) gone.Add(kv.Key);
            foreach (int id in gone) { tags[id].RemoveFromHierarchy(); tags.Remove(id); }
            foreach (var f in Foes)
            {
                var u = f.Of;
                if (u.Kind != Fight.Stop.Hard || u.Down || u.Of.Boss || !f.Made) continue;
                if (!tags.TryGetValue(u.Id, out var t)) tags[u.Id] = t = RoadResist.Plate(hud, 180, 0, null, dull, 24);
                var at = Stage.Hud(f.Feet.x, f.Feet.y - f.Lift - f.Tall - 14);
                bool seen = at.x > -60 && at.x < 1340;
                t.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                if (seen) t.style.translate = new Translate(at.x - 180, at.y - 40);
            }
        }

        void StepBars(float dt)
        {
            StepTags();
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
                b.Set((float)(u.Hp / u.MaxHp), RoadBar.Foe, dt);
                b.At(Stage.Hud(f.Feet.x, f.Feet.y - f.Lift - f.Tall - 14));
            }
        }
    }
}
