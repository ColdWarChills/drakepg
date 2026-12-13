using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The blows still on their way to one monster, and what waits for them (its fall). Every blow is counted from the
    /// click to its landing; a landing that throws still counts down (the error is logged), and a wait never outlasts its
    /// ceiling: then the blows still out are given up (their `lost` runs) and what waits goes on, so a blow lost to an
    /// error can't leave a monster standing.
    /// </summary>
    internal sealed class Landings
    {
        sealed class Blow
        {
            public Action Impact, Lost;
            public bool Done;
        }

        readonly List<Blow> flying = new List<Blow>();
        Action waiting;
        int waitId;

        public int Count => flying.Count;

        /// <summary>One blow on its way. Returns its landing: `impact` runs once, then it counts down.</summary>
        public Action Launch(Action impact, Action lost = null)
        {
            var b = new Blow { Impact = impact, Lost = lost };
            flying.Add(b);
            return () => Land(b);
        }

        void Land(Blow b)
        {
            if (b.Done) return;
            b.Done = true;
            try { b.Impact?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            flying.Remove(b);
            if (flying.Count == 0) Release();
        }

        /// <summary>`action` once every blow has landed, or after `ceiling` s of game time at the latest.</summary>
        public void Then(Action action, float ceiling)
        {
            if (flying.Count == 0) { action(); return; }
            var before = waiting;
            waiting = before == null ? action : () => { before(); action(); };
            int id = ++waitId;
            Anim.After(ceiling, () => { if (id == waitId && waiting != null) Settle(); });
        }

        /// <summary>The ceiling: the blows still out are given up and what waits goes on.</summary>
        public void Settle()
        {
            if (flying.Count > 0) Debug.LogWarning($"drakepg: {flying.Count} blow(s) never landed; the fall went on without them");
            foreach (var b in flying.ToArray())
            {
                b.Done = true;
                try { b.Lost?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            flying.Clear();
            Release();
        }

        void Release()
        {
            var a = waiting;
            waiting = null;
            a?.Invoke();
        }
    }

    /// <summary>
    /// The block fight's stage: the room, the hero and the monster in front, and short, interruptible beats for what the
    /// rules report. The simulation owns all damage and timing; this only shows it. A chain's next monster is its own
    /// record (figure, paper, status looks), walked in on the rules' walk-in clock, so nothing of the one that fell stays
    /// on it. Move looks are picked by the move's id (BlockMoves.cs).
    /// </summary>
    internal sealed partial class BlockEffects
    {
        const float Ground = BlockStage.Ground, Target = 950;
        // The next monster shows this many seconds into the rules' walk-in (the fallen one has gone down by then).
        const float EnterAt = .35f;

        /// <summary>A monster on the stage: in front, walking in, or going down.</summary>
        sealed class Foe
        {
            public MonsterDef Def;
            public Figure Fig;
            public Paper Paper;
            /// <summary>Its folding sheet (BlockPaper), made with it when its fall will be the fold; null otherwise.</summary>
            public PaperImpactMesh Stock;
            /// <summary>The hero's blows still on their way to it: its fall waits for them.</summary>
            public readonly Landings Blows = new Landings();
            public Fx.StatusLooks Looks;
            public float Scale, Aim, X = Target, Lean, Tilt, Recoil, Knock, Lunge, Squash, Off;
            // The next one of a chain, walking in (a death seen in the same frame, before its batch, never walks the fallen one off).
            public bool Walks;
            public bool Down;
            public float Top => Ground - Fig.TopY;
            // Thrown back by a blow (BlockHits.Push): where from, how far, since when; the throw now.
            public float ShoveFrom, ShoveTo, ShoveAge = 9, ShoveNow;
            /// <summary>Its fall has begun (cut, knocked off or folded): a knife or bolt still in flight lands on nothing.</summary>
            public bool Fallen;
            /// <summary>Knives stuck in it and marks on it, following it.</summary>
            public readonly List<Stuck> Stuck = new List<Stuck>();
        }

        readonly Transform world;
        readonly VisualElement ui;
        readonly BlockFight f;
        readonly bool end;
        readonly float home, chest;
        readonly Figure hero;
        readonly DollHero doll;
        readonly RoomLayers layers;
        readonly Fx.StatusLooks heroLooks;
        readonly SpriteRenderer warning;
        readonly Color light;
        readonly bool ranged;
        Foe foe;
        int beaten, gesture, lane;
        bool charged, landed;
        float step, heroShift, windLean, clock;
        double lastCue;
        readonly List<(string, bool, long)> marks = new List<(string, bool, long)>();

        /// <summary>Game seconds from the killing batch until its last impact lands (the last monster's finish waits for it).</summary>
        float wonDelay;

        public BlockEffects(Transform world, VisualElement ui, BlockFight fight, bool end)
        {
            this.world = world;
            this.ui = ui;
            this.end = end;
            f = fight;
            var p = f.Hero;
            ranged = p.WeaponDamageType == "magic";
            home = ranged ? 330 : 690;
            (layers, light) = BlockStage.Room(world, f.Room ?? f.Encounter.Room);
            (hero, doll) = BlockStage.Hero(world, p, home, light);
            chest = Ground - hero.TopY * .53f;
            heroLooks = new Fx.StatusLooks(world);
            warning = Props.Glow(world, Target, Ground - 140, Color.clear, 7, 7, Design.Depth(Ground) - 1);
            beaten = f.Beaten;
            foe = MakeFoe(f.Enemy.Def);
            if (f.Enemy.Def.Boss)
                Props.Glow(world, Target, Ground - 145, Design.Hex(0xd0f89d, .24f), 10, 9, Design.Depth(Ground) - 2);
            Warm();
            Intro();
        }

        // The monster's figure at its place (scaled to fit: an end fight's a size larger), lit by the room, paper when the
        // shaders run (its old fold always prepared, as every fall can come back to it), with status looks of its own. How it
        // will fall is settled here, once: the folding sheet is made now (not on the first blow) for every monster but the
        // end fight's last, which keeps the old fold (BlockFinish.LastBlow).
        Foe MakeFoe(MonsterDef def)
        {
            var t = new Foe { Def = def };
            t.Fig = Figure.Create(world, Target, Ground, def.Look, -1);
            t.Fig.SetScale(Mathf.Min(1, (end ? 320 : 268) / Mathf.Max(1, t.Fig.TopY)));
            t.Scale = t.Fig.transform.localScale.y;
            t.Fig.SetLight(light);
            t.Fig.EnableBend();
            t.Aim = Ground - t.Fig.TopY * .54f;
            t.Paper = Paper.On ? Paper.Attach(t.Fig, t.Fig.TopY * 2.6f) : null;
            bool finale = end && f.Beaten >= f.Chain.Count - 1;
            if (!finale && CanFold && t.Paper != null && t.Fig.Body != null && t.Fig.Body.sprite != null)
            {
                t.Stock = PaperImpactMesh.Make(world, t.Fig);
                t.Stock.Drawn = () => PlaceStuck(t);
            }
            t.Looks = new Fx.StatusLooks(world);
            charged = false;
            windLean = 0;
            return t;
        }

        float FoeWidth(Foe t) => t.Fig.DrawnWidth * t.Scale;

        // A stop begins: the hero runs in from the left, the first monster from the right, both land with dust (the
        // story battle's intro). The fight's clock runs meanwhile: this is only the picture.
        void Intro()
        {
            Sfx.Play("swish");
            var t = foe;
            heroShift = -home - 200;
            t.Off = Design.Width + FoeWidth(t) / 2 + 60 - Target;
            BlockStage.Walk(hero, doll, heroShift, 0, .6f, Ease.CubicOut, v => heroShift = v);
            Anim.Float(t.Off, 0, .6f, v => t.Off = v, Ease.CubicOut).OnComplete(() =>
            {
                Fx.Dust(world, home, Ground, 6, Design.Depth(Ground) + 1);
                Fx.Dust(world, Target, Ground, 6, Design.Depth(Ground) + 1);
                t.Squash = 1;
                t.Fig.Bend?.Pose(0, .8f, .14f);
                landed = true;
                if (end) Arrival(t.Def);
            });
        }

        // The end fight's arrival: a warning, a shake, a red flash, a ring and the name on a band (an Elite: a smaller dose).
        void Arrival(MonsterDef def)
        {
            bool boss = def.Boss;
            Sfx.Play("warning");
            GameRoot.I.Shake(boss ? .3f : .2f, boss ? 9 : 5);
            if (boss) GameRoot.I.Flash(.3f, new Color(.6f, 0, 0, .4f));
            Fx.Shockwave(world, Target, Ground, boss ? 0xff4d4dL : 0xffb04dL, boss ? 4 : 3, .3f);
            BlockStage.Banner(ui, boss ? "BOSS" : def.Elite != null ? "ELITE" : "THE END OF THE ROAD", def.Name, !boss);
        }

        public void Sync(string side)
        {
            bool player = side == "player";
            if (!player && (foe.Down || f.Walking)) return;
            // A status a blow brings (a burn) shows when the stage shows that blow land, not at the click.
            if (!player && held > 0) { syncHeld = true; return; }
            var fig = player ? hero : foe.Fig;
            marks.Clear();
            foreach (var s in f.Battle.Statuses(side))
                marks.Add((s.Def.Id, s.Def.Harmful, s.Def.Tint ?? (s.Def.Id == "burn" ? 0xff7629 : 0x9ade83)));
            (player ? heroLooks : foe.Looks).Sync(side, marks, player ? home : Target, Ground, fig.DrawnWidth * fig.transform.localScale.y,
                fig.TopY, fig.Facing, fig);
        }

        bool Chilled => !f.Walking && f.Battle.Statuses("enemy").Any(s => s.Def.Id == "chill");

        public void Step(float dt)
        {
            dt *= Anim.Speed * Anim.TimeScale;
            layers?.Tick(640, dt);
            heroLooks.Step();
            heroLooks.Follow("player", home + heroShift, Ground, hero);
            step = Mathf.MoveTowards(step, 0, dt * 4);
            hero.SetFeet(home + heroShift + (ranged ? 7 : 43) * Mathf.Sin(step * Mathf.PI) + LungeX(dt), Ground);
            var t = foe;
            // A monster going down is moved by its death alone.
            if (t.Down || t.Fig == null) return;
            t.Looks.Step();
            t.Looks.Follow("enemy", t.X, Ground, t.Fig);
            // Chill: the monster breathes, winds up and lunges at about half its pace while it lasts.
            float pace = Chilled ? .45f : 1;
            clock += dt * pace;
            bool heavy = f.Heavy && !f.Walking && !f.Over;
            if (charged != heavy)
            {
                charged = heavy;
                if (charged) { Sfx.Play("warning"); Fx.CastCircle(world, Target, Ground, 0xff6046, 630); }
            }
            windLean = Mathf.MoveTowards(windLean, charged ? -11 : 0, dt * (charged ? 55 * pace : 80));
            if (t.Fig.Bend != null && landed) t.Fig.Bend.Lean = windLean + t.Lean + t.Tilt;
            float ft = (float)f.Time;
            warning.color = Design.Hex(0xff3e1a, charged ? .5f + .2f * Mathf.Sin(ft * 11) : 0);
            if (charged && ft > lastCue + .27)
            {
                lastCue = ft;
                Fx.Dust(world, Target + Random.Range(-92, 92), Ground, 2);
            }
            t.Recoil = Mathf.MoveTowards(t.Recoil, 0, dt * 6);
            t.Lunge = Mathf.MoveTowards(t.Lunge, 0, dt * 4 * pace);
            t.Knock = Mathf.MoveTowards(t.Knock, 0, dt * 2.6f);
            t.Squash = Mathf.MoveTowards(t.Squash, 0, dt * 5);
            t.Tilt = Mathf.MoveTowards(t.Tilt, 0, dt * 60 * pace);
            float y = Ground;
            // Only for this walk-in: once it is in place it stays (its own death never walks it back off).
            if (!f.Walking) t.Walks = false;
            if (f.Walking && t.Walks)
            {
                // The walk-in on the rules' clock (so slow time and pause hold it): off the right edge until EnterAt, then
                // in at a walk with a little hop per stride, easing onto its place as the walk-in ends.
                float rule = (float)f.Rules.WalkIn, gone = rule - (float)f.WalkIn;
                float u = Mathf.Clamp01((gone - EnterAt) / Mathf.Max(.05f, rule - EnterAt));
                float start = Design.Width + FoeWidth(t) / 2 + 40 - Target;
                // Eased in and out: it is still near the edge while the fallen one goes up in its puff.
                t.Off = Mathf.Lerp(start, 0, u * u * (3 - 2 * u));
                y -= Mathf.Abs(Mathf.Sin(gone * 9.5f)) * 9 * (1 - u) * (u > 0 ? 1 : 0);
                t.Lean = u > 0 && u < 1 ? 5 : 0;
            }
            t.ShoveAge += dt;
            t.ShoveNow = ShoveAt(t);
            float x = Target + t.Off - 45 * Mathf.Sin(t.Lunge * Mathf.PI) + 10 * t.Recoil * Mathf.Sin(t.Recoil * 15)
                      + 70 * Mathf.Sin(Mathf.Min(1, t.Knock) * Mathf.PI * .5f) * t.Knock + t.ShoveNow;
            t.X = x;
            t.Fig.SetFeet(x, y);
            float breath = 1 + .014f * Mathf.Sin(clock * 3), sq = .1f * t.Squash;
            t.Fig.transform.localScale = new Vector3(-t.Scale * (1 + sq), t.Scale * breath * (1 - sq), 1);
            FollowStuck(t, dt);
            warning.transform.position = Design.World(x, t.Aim, warning.transform.position.z);
        }

        void Gesture(bool big)
        {
            int id = ++gesture;
            float beat = big ? .115f : .07f;
            step = 1;
            doll?.Wind(ranged ? "cast" : "attack", beat);
            hero.Bend?.Pose(12, .13f, beat * 2);
            Anim.After(beat, () => { if (id == gesture) doll?.Strike(beat); });
            Anim.After(beat * 2, () => { if (id == gesture) doll?.Recover(beat * 2); });
        }

        // Two curved fans of cut stars and leaves, swept outward from the contact point.
        void Fan(float x, float y, long dye, int number)
        {
            for (int i = 0; i < number; i++)
            {
                float a = i * 2 * Mathf.PI / number;
                float r = i % 2 == 0 ? 125 : 83;
                var bit = Fx.Image(world, i % 2 == 0 ? Fx.Tex.Star : Fx.Tex.Leaf, x, y, dye, 1, .9f);
                Anim.Float(0, 1, .52f, u =>
                {
                    if (bit == null) return;
                    float angle = a + u * .88f, reach = r * u * (2 - u);
                    bit.transform.position = Design.World(x + reach * Mathf.Cos(angle), y + reach * Mathf.Sin(angle) + 45 * u * u);
                    bit.transform.localRotation = Quaternion.Euler(0, 0, 360 * u + 50 * a);
                    bit.color = Design.Hex(dye, 1 - u * u);
                }, Ease.Linear).OnComplete(() => { if (bit != null) Object.Destroy(bit.gameObject); });
            }
        }

        Vector2 Hand => new Vector2(home + heroShift + (ranged ? 62 : 70), chest - (ranged ? 48 : 20));

        /// <summary>
        /// Show what the rules reported this frame. The rules are already on the next monster when a batch holds its fall,
        /// so everything before the fall is played on the one in front (at HP 0), and the fall waits for that batch's
        /// last impact. A move's hits are spread out by its look (BlockMoves), never all in one frame.
        /// </summary>
        public void Show(List<BattleEvent> events)
        {
            int fall = events.FindIndex(e => e.Kind == "next" || e.Kind == "won");
            // A batch already shown (Give up calls Process again) holds no new fall.
            if (fall >= 0 && f.Beaten == beaten) fall = -1;
            var at = foe;
            MoveLook look = null;
            string id = null;
            bool big = false;
            double bonus = 0;
            int k = 0, runN = 1, count = 1;
            float last = 0;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                bool before = fall >= 0 && i < fall;
                if (i == fall)
                {
                    beaten = f.Beaten;
                    if (e.Kind == "next") Fall(at, last);
                    else wonDelay = last;
                    at = foe;
                    continue;
                }
                switch (e.Kind)
                {
                    case "special":
                    case "run":
                        id = e.MoveId;
                        look = LookOf(id);
                        big = e.Left == 3 || e.Kind == "special";
                        bonus = e.Bonus;
                        k = 0;
                        runN = e.Kind == "special" ? 3 : e.Left;
                        count = HitsAfter(events, i);
                        // A deep look plays the hero's own blow and puts its freeze and shake on the impact, not the click.
                        if (look?.Hero != null) look.Hero(this, at, runN);
                        else Gesture(big);
                        if (big)
                        {
                            if (look?.Owns != true)
                            {
                                Fx.HitStop(38 * Anim.Speed);
                                GameRoot.I.Shake(.14f, 5);
                            }
                            if (e.Success) Ui.FloatText(home - 104, chest - 70, "Flow +15%", Design.Hex(0xffdf83), 25, jitterX: 0);
                        }
                        if (Printed && id == "guard")
                            Sheet("Aegis", home + 65, chest, 103 + runN * 25, .48f, aspect: 1.12f);
                        look?.Start?.Invoke(this, at, e, big);
                        break;
                    case "miss":
                    case "hit":
                        if (e.Source != "player")
                        {
                            Incoming(e);
                            break;
                        }
                        if (e.MoveId == "swing")
                        {
                            // The weapon's own swing: a dagger's two strikes come one after the other.
                            if (id != "swing") { id = "swing"; look = null; k = 0; big = false; bonus = 0; }
                            if (k == 0) Gesture(false);
                        }
                        // A caster's bolt flies first (a move with its own flight draws that itself).
                        bool bolt = ranged && (look == null || !look.OwnFlight);
                        float delay = (bolt ? .15f : 0) + (look?.LeadOf?.Invoke(runN) ?? look?.Lead ?? 0) + k * (look?.Gap ?? (id == "swing" ? .13f : .08f));
                        var blow = new Blow { N = runN, K = k, Count = count, Big = big, Bonus = bonus };
                        k++;
                        // Damage not shown landing yet stays on the monster's bar until it does.
                        double hold = e.Kind == "hit" && e.Damage > 0 && !e.Absorbed && delay > 0 && look?.Owns == true ? e.Damage : 0;
                        held += hold;
                        if (look?.Owns == true)
                        {
                            last = Mathf.Max(last, delay);
                            float frac0 = before ? 0 : (float)(f.Enemy.Hp / Math.Max(1, f.Enemy.MaxHp));
                            var ev0 = e;
                            var tg = at;
                            var mv0 = look;
                            // Counted until it lands (a flyer launched by a tween starts a frame late, so its fall
                            // waits for the real contact); given up at the fall's ceiling, its held damage let go.
                            var land = tg.Blows.Launch(() => Impact(tg, ev0, mv0, blow, frac0, hold), () => Unhold(hold));
                            if (look.Fly != null)
                            {
                                float launch = Mathf.Max(0, delay - look.Flight);
                                void Go()
                                {
                                    try { mv0.Fly(this, tg, ev0, blow, land); }
                                    catch (Exception x) { Debug.LogException(x); land(); }
                                }
                                if (launch <= 0) Go(); else Anim.After(launch, Go);
                            }
                            else if (delay <= 0) land();
                            else Anim.After(delay, land);
                            break;
                        }
                        if (bolt)
                        {
                            var to = new Vector2(at.X, at.Aim);
                            var element = e.Element;
                            float launch = delay - .15f;
                            if (launch <= 0) _ = Fx.Projectile(world, Hand, to, Fx.Colors(element), 150, element);
                            else Anim.After(launch, () => _ = Fx.Projectile(world, Hand, to, Fx.Colors(element), 150, element));
                        }
                        last = Mathf.Max(last, delay);
                        float frac = before ? 0 : (float)(f.Enemy.Hp / Math.Max(1, f.Enemy.MaxHp));
                        var ev = e;
                        var target = at;
                        var mv = look;
                        var skill = id;
                        bool b = big;
                        double bon = bonus;
                        // Counted too (a Meteor's rock lands 0.55 s in): its monster falls only once it has landed.
                        var landPlain = target.Blows.Launch(() => Impact(target, ev, mv, b, bon, frac, skill));
                        if (delay <= 0) landPlain();
                        else Anim.After(delay, landPlain);
                        break;
                    case "status":
                        if (before || e.Target != "enemy" || !at.Down) Applied(e, e.Target == "enemy" ? at : null, last, id);
                        break;
                    case "arrive":
                        if (fall < 0 || i > fall) Arrived(at);
                        break;
                    case "delay":
                        Stagger(at, e);
                        break;
                    case "heal":
                        if (Printed && e.Hp > 0)
                            Sheet("Crystal", home, chest, 227, .43f, dye: 0x98ff9b, reverse: true);
                        Fx.HealSparkles(world, home, Ground);
                        Fx.HealPluses(world, home, Ground, 0x91f58a);
                        Ui.FloatText(home, chest, e.Hp > 0 ? $"+{e.Hp}" : "Full HP", Design.Hex(0xbaff97));
                        Sfx.Play("heal");
                        break;
                    case "tick":
                        bool foeTick = e.Target == "enemy";
                        float tx = foeTick ? at.X : home, ty = foeTick ? at.Aim : chest;
                        Fx.StatusPuff(world, tx, ty, Db.Status(e.Status).Tint ?? 0xff9944);
                        // A tick can be a heal (Regen): show the heal, never a "0".
                        if (e.Heal > 0 && e.Damage <= 0)
                        {
                            Ui.FloatText(tx, ty, $"+{e.Heal:0}", Design.Hex(0xbaff97), 24, Db.Status(e.Status).Name);
                            Fx.HealPluses(world, home, Ground, 0x91f58a);
                        }
                        else if (e.Damage > 0)
                        {
                            Ui.FloatText(tx, ty, e.Damage.ToString("0"), Design.Hex(0xfad680), 24, Db.Status(e.Status).Name);
                            if (foeTick) { at.Tilt = -6; Fx.WhiteFlash(at.Fig, 40, Db.Status(e.Status).Tint ?? 0xffffff); }
                        }
                        break;
                    case "defend":
                        if (Printed) Sheet("Aegis", home + 60, chest, 142, .51f, aspect: 1.12f);
                        Fx.Aura(world, home, Ground, 0x89eaff);
                        Fx.CastCircle(world, home, Ground, 0x89eaff, 500);
                        Sfx.Play("equip");
                        break;
                    case "clean":
                        if (Printed) Sheet("Crystal", home + 60, chest, 235, .31f);
                        Fx.Deflect(world, home + 45, chest, -1, 0x95edff);
                        Fan(home, chest, 0x9df6ff, 10);
                        Ui.FloatText(home, chest - 50, "Clean block!", Ice, 27);
                        Sfx.Play("block");
                        break;
                    case "buff": Fx.Aura(world, at.X, Ground, 0xb1cd75); break;
                    case "phase":
                    case "enrage":
                        Ui.FloatText(641, 202, e.Kind == "phase" ? $"{f.Enemy.Def.Name} quickens!" : $"Enraged  +{f.Battle.Enrage:P0}",
                            Design.Hex(0xffdfa0), 29);
                        Sfx.Play("omen");
                        Fx.Shockwave(world, at.X, Ground, 0xff782e, 4);
                        break;
                }
            }
        }

        static readonly Color Ice = Design.Hex(0x9df6ff);

        // The monster's blow on the hero.
        void Incoming(BattleEvent e)
        {
            var t = foe;
            t.Lunge = 1;
            float x = home + heroShift, y = chest;
            if (e.Move == "Root Crush")
            {
                Fx.Shockwave(world, x, Ground, 0xff885c, 3.8f);
                Fx.Dust(world, x, Ground, 12);
                GameRoot.I.Shake(.16f, 7);
            }
            if (ranged || e.DamageType == "magic")
                _ = Fx.Projectile(world, new Vector2(t.X - 50, t.Aim), new Vector2(x, y), Fx.Colors(e.Element), 170, e.Element);
            if (e.Kind == "miss") { Ui.FloatText(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            if (f.Cover <= 0 && f.Shield <= 0)
            {
                gesture++;
                doll?.Play("hit");
                hero.Bend?.Pose(-13, .12f, .1f);
            }
            Fx.HitSparks(world, x, y, e.DamageType == "magic", e.Crit);
            Fx.WhiteFlash(hero, 55);
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Blocked";
            Ui.FloatText(x, y - 28, said, Design.Hex(0xff947f), said.Length > 4 ? 27 : e.Crit ? 43 : 31,
                said.Length > 4 ? null : e.Crit ? "Critical" : null, 207, (lane++ % 3 - 1) * 42);
            Sfx.Play(e.Crit ? "crit" : "hit");
        }

        // One of the hero's hits landing on `t` (it may be going down already: its own figure, never the next one's).
        void Impact(Foe t, BattleEvent e, MoveLook look, bool big, double bonus, float frac, string skill)
        {
            if (t.Fig == null || t.Fallen)
            {
                LateBlows++;
                return;
            }
            float x = t.X, y = t.Aim;
            if (e.Kind == "miss") { Ui.FloatText(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            t.Recoil = 1;
            t.Paper?.Hit(x + Random.Range(-36, 36), y + Random.Range(-30, 30), big ? .85f : .28f, e.Element);
            t.Paper?.Wounded(frac);
            bool drawn = look?.Hit != null && look.Hit(this, t, e, big, bonus);
            if (!drawn)
            {
                if (e.Element != null) Fx.ElementBurst(world, x, y, e.Element, big ? 1 : .48f);
                else if (!ranged || e.MoveId == "block") Fx.Slash(world, x, y, 1, e.Move == "Poison" ? 0xaaff75 : 0xffeaae, Random.Range(-34, 34), big);
            }
            if (Printed && e.Damage > 0) OtherPaper(t, skill, big, e.Crit);
            else if (big) Fx.CritFlare(world, x, y, 0xffda73);
            Fx.HitSparks(world, x, y, e.DamageType == "magic", e.Crit);
            Fx.WhiteFlash(t.Fig, Printed ? 28 : big ? 110 : 55);
            // A hit that did nothing says why, never a bare "0": the foe's resist ate it.
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Resisted";
            Ui.FloatText(x, y - 28, said, e.Crit ? Design.Hex(0xffca49) : Felt.Cream,
                said.Length > 4 ? 27 : big || e.Crit ? 43 : 31, said.Length > 4 ? null : e.Payoff != null ? Db.Status(e.Payoff)?.Name ?? e.Payoff : e.Crit ? "Critical" : null,
                207, (lane++ % 3 - 1) * 42);
            Sfx.Play(big || e.Crit ? "crit" : !ranged ? "slash" : "hit");
        }

        // The player's hits after the run at `i`, up to the next run (a knife run's count, for its spread and its last).
        static int HitsAfter(List<BattleEvent> events, int i)
        {
            int n = 0;
            for (int j = i + 1; j < events.Count; j++)
            {
                var e = events[j];
                if (e.Kind == "run" || e.Kind == "special") break;
                if ((e.Kind == "hit" || e.Kind == "miss") && e.Source == "player" && e.MoveId != "swing") n++;
            }
            return Math.Max(1, n);
        }

        // A deep look's hit landing (BlockHits.cs): the look draws it all; the number by the run's size.
        void Impact(Foe t, BattleEvent e, MoveLook look, Blow b, float frac, double hold)
        {
            Unhold(hold);
            if (t.Fig == null || t.Fallen)
            {
                LateBlows++;
                return;
            }
            float x = t.X - FoeWidth(t) * .15f, y = t.Aim;
            if (e.Kind == "miss") { Ui.FloatText(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            t.Paper?.Wounded(frac);
            look.Land(this, t, e, b);
            bool small = !b.Last;
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Resisted";
            float size = said.Length > 4 ? 27 : small ? 27 : NumberOf[b.S] + (e.Crit ? 6 : 0);
            Ui.FloatText(t.X, y - 40 - 8 * b.S, said, e.Crit ? Design.Hex(0xffca49) : Felt.Cream, size,
                said.Length > 4 ? null : e.Payoff != null ? Db.Status(e.Payoff)?.Name ?? e.Payoff : e.Crit ? "Critical" : null,
                207, (lane++ % 3 - 1) * 42);
            if (!b.Last) return;
            if (Printed && e.Damage > 0) Sfx.Play(b.Big || e.Crit ? "paper_crush" : "paper_light");
            else Sfx.Play(b.Big || e.Crit ? "crit" : look == LookOf("fire") ? "explode" : "slash");
        }

        // Damage held back on the monster's bar is shown now (its blow landed, or was given up).
        void Unhold(double hold)
        {
            held -= hold;
            if (held < .001) held = 0;
            if (held <= 0 && syncHeld)
            {
                syncHeld = false;
                Sync("enemy");
            }
        }

        // A status landing: chevrons up or down over the one it lands on (as it lands: after the move's last hit), the
        // debuff sound for a harmful one; the move's look may add its own sign.
        void Applied(BattleEvent e, Foe t, float delay, string moveId)
        {
            var def = Db.Status(e.Status);
            if (def == null) return;
            long tint = def.Tint ?? (def.Id == "burn" ? 0xff7629 : def.Harmful ? 0xff8a6a : 0x9ade83);
            void Land()
            {
                // Nothing lands on a monster that has begun to fall (its figure is hidden or gone).
                if (t != null && (t.Fig == null || t.Fallen)) return;
                float x = t != null ? t.X : home + heroShift, top = t != null ? t.Top : Ground - hero.TopY;
                Fx.StatusMark(world, x, top - 10, tint, !def.Harmful);
                if (def.Harmful) Sfx.Play("debuff");
                if (t != null && LookOf(moveId)?.Status != null) LookOf(moveId).Status(this, t, e);
            }
            if (delay <= 0) Land();
            else Anim.After(delay + .03f, Land);
        }

        // The next monster has arrived (the rules' walk-in is over): it lands with dust and a thud.
        void Arrived(Foe t)
        {
            if (!landed) return;
            t.Off = 0;
            t.Lean = 0;
            t.Squash = 1;
            t.Fig.Bend?.Pose(0, .8f, .14f);
            Fx.Dust(world, Target - 30, Ground + 2, 5, Design.Depth(Ground) + 1);
            Fx.Dust(world, Target + 30, Ground + 2, 5, Design.Depth(Ground) + 1);
            Sfx.Play("thud");
        }

        // A cast pushed back: the monster staggers back a step and shakes it off.
        void Stagger(Foe t, BattleEvent e)
        {
            if (t.Down) return;
            t.Knock = Mathf.Max(t.Knock, 1.1f);
            t.Tilt = -18;
            t.Fig.Bend?.Pose(t.Fig.Bend.Lean, .2f, .3f);
            if (t.Fig.Bend != null)
            {
                t.Fig.Bend.Tremble = 3;
                var bend = t.Fig.Bend;
                Anim.After(.35f, () => { if (bend != null) bend.Tremble = 0; });
            }
            Fx.StatusPuff(world, t.X, t.Top + 10, 0xc9b8ff);
            Sfx.Play("stun");
        }

        // A monster of the chain falls (the next one is already the rules' monster in front): its looks go with it, a
        // fresh record waits off the right edge, and the fallen one goes down once the blow's last impact has landed.
        void Fall(Foe t, float after)
        {
            t.Down = true;
            t.Looks.Clear("enemy");
            warning.color = Color.clear;
            charged = false;
            foe = MakeFoe(f.Enemy.Def);
            foe.Walks = true;
            foe.Off = Design.Width + FoeWidth(foe) / 2 + 40 - Target;
            foe.Fig.SetFeet(Target + foe.Off, Ground);
            // The fall starts once the batch's last blow has landed (a run of five knives at about 0.35 s, a Meteor's rock at
            // 0.55 s), never before; a blow lost to an error is given up a quarter second after it was due.
            float wait = BlockLooks.Old ? Mathf.Min(after, .3f) : after + .02f;
            Anim.After(wait, () => t.Blows.Then(() => ChainDeath(t), Mathf.Max(.25f, after + .25f - wait)));
        }

        // The last fall waits at most this long past its batch's last blow (so the card can count on it).
        const float LastLate = .12f;

        // Game seconds a stop's last monster takes to go down (FullDeath, not the end fight's): what will run, as it runs.
        float DeathSeconds(Foe t)
        {
            if (!BlockLooks.Old && t.Fig != null && t.Fig.Body != null && t.Fig.Body.sprite != null)
            {
                if (t.Stock != null) return PaperImpactMesh.Seconds(quick: false);
                if (CutMat() != null) return BlockLooks.Kill == 2 ? .55f : .46f;
            }
            // The old fold and its puff; the body's slump, a pause and its puff.
            return t.Paper != null ? 1.3f : 1.05f;
        }

        /// <summary>
        /// The end of the fight. Returns the seconds to wait before the card: until the last monster is down and gone. A
        /// stop's last monster falls like the chain's (the fold, slower, with a shake); the end fight's last blow comes in
        /// slow motion with the camera in close, then the old fold.
        /// </summary>
        public float Finish()
        {
            gesture++;
            warning.color = Color.clear;
            heroLooks.Clear("player");
            foe.Looks.Clear("enemy");
            if (!f.Won)
            {
                Sfx.Play("defeat");
                GameRoot.I.Flash(.3f, new Color(160 / 255f, 0, 0));
                doll?.Play("die");
                hero.Bend?.Pose(-28, .8f);
                return 1.14f;
            }
            var t = foe;
            t.Down = true;
            float wait = wonDelay + (BlockLooks.Old ? 0 : .02f);
            // The death starts between `wait` and `wait + LastLate`, so the card waits for that and the whole death.
            if (end) Anim.After(wait, () => t.Blows.Then(() => LastBlow(t), LastLate));
            else Anim.After(wait, () => t.Blows.Then(() => { Sfx.Play("victory"); FullDeath(t, false); }, LastLate));
            // The end fight's 2.7 s holds its last blow (about 0.9 s) and the old fold with its puff (about 1.3 s).
            return wait + (end ? 2.7f : Mathf.Max(1.14f, LastLate + DeathSeconds(t) + .05f));
        }
    }
}
