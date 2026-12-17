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
        const float Ground = BlockStage.Ground, Target = 760;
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
            public FatalHit Fatal;
            public Fx.StatusLooks Looks;
            public float Scale, Aim, X = Target, Lean, Tilt, Recoil, Knock, Lunge, Squash, Off;
            public float Gather, Reach, Launch, FlightPhase;
            public Transform Shadow;
            public SpriteRenderer Shot, Core;
            public bool Planted = true;
            public bool Magic, Strong;
            /// <summary>Where the last dart went in (design px; its Poison puffs there).</summary>
            public Vector2? DartAt;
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
            /// <summary>Its own fight in the rules' line (its HP and statuses).</summary>
            public Battle Battle;
            /// <summary>Where it stands in the line (0 the front, 1 and 2 behind, more: past the right edge), where it is
            /// going, and where a step up to the front began.</summary>
            public float Slot, Goal, From, OffFrom;
            /// <summary>Its head height at full size (in front), for its aim at any size.</summary>
            public float Top0;
            /// <summary>Damage it took that the stage has not shown landing yet (its small bar holds it back).</summary>
            public double Held;
            /// <summary>Statuses the rules put on it that are still on their way (a blast's ember, a gust, frost along the
            /// ground: BlockSpells.cs): kept off its marks and looks until they arrive.</summary>
            public readonly List<string> Pending = new List<string>();
            /// <summary>A burning body that bursts when its death is shown (BlockSpells.cs).</summary>
            public Blast Burst;
            /// <summary>When the last ember on its way to it lands, on the stage's spell clock (DueOf: seconds from now).</summary>
            public float SpellAt;
            /// <summary>Of Held, the embers' share; moved to the front's own hold if it steps up before they land.</summary>
            public double SpellHeld;
            public bool SpellAcross;
            /// <summary>Its small HP bar while it stands behind, and its status marks under it.</summary>
            public VisualElement Bar, Fill, Marks;
            public string MarkIds;
            /// <summary>The front's status ids last drawn on it (Sync).</summary>
            public string SyncedIds;
            public float AlphaNow = 1;
            /// <summary>The opening: its place on the road (design px of the world; the screen shows it at W minus the road's scroll).</summary>
            public float W, Departure, RepelFrom, DepthY, Stride, Pace;
            public float PreviousRoad;
            public bool Repelling;
            /// <summary>The opening: it has stood in front (its bar stays off while it falls).</summary>
            public bool WasFront;
            /// <summary>The opening: a limp in its walk once it is hurt (0-1, eased).</summary>
            public float Limp;
        }

        // ------------------------------------------------------------------ the line (BlockFight.Line)
        //
        // The two behind the front stand on the same ground, each a step further right, smaller and paler, drawn behind
        // it, with a small HP bar and their status marks. The stage keeps its own copy of the line, changed by the events in
        // the order the rules made them ("sight" adds one at the back, "fell" takes one out, "next" the front), so a hit's
        // Place always names the monster the rules meant.

        const float WalkSlots = 1.6f, WalkPx = 300, BarW = 84, LineGap = 22;
        readonly List<Foe> lineUp = new List<Foe>();
        // The ones behind close up only once a fallen one has gone down (seconds of game time left).
        float holdLine;
        float walkClock;
        VisualElement barLayer;
        BattleEvent shownFirst;

        static float SlotScale(float slot) => 1 - .2f * Mathf.Clamp(slot, 0, 2);
        // Solid paper: the ones behind are told apart by their size (see-through, one goes murky on a dark backdrop).
        static float SlotAlpha(float slot) => 1;
        // How far in from the right edge the last one in sight stands whole (the rooms frame that edge with trees and rocks
        // drawn over the fight).
        const float EdgeClear = 64;

        // Where a place in the line stands: each one behind its neighbour by both half widths (as drawn at their sizes) and a
        // gap, so every outline reads whole. When the ones in sight would run into the right edge's frame (the last one not
        // whole EdgeClear in from it, or its bar cut), the gaps close up from the back first (the front pair keeps its room
        // longest), never below the one behind showing nearly half of itself. Past the last one the same step goes on.
        readonly float[] gaps = new float[9], lows = new float[9], used = new float[9];
        float SlotX(float slot)
        {
            if (slot <= 0 || lineUp.Count == 0) return Target;
            float prev = FoeWidth(lineUp[0]), full = 0, room = 0;
            int sight = Mathf.Min(lineUp.Count - 1, 2);
            for (int i = 1; i < 9; i++)
            {
                float w = i < lineUp.Count ? FoeWidth(lineUp[i]) : prev;
                float pw = prev * SlotScale(i - 1), ww = w * SlotScale(i);
                gaps[i] = (pw + ww) / 2 + LineGap;
                lows[i] = Mathf.Min(gaps[i], pw / 2 - ww * .05f);
                used[i] = gaps[i];
                if (i <= sight)
                {
                    full += gaps[i];
                    // the last one whole and clear of the edge's frame, its bar always whole
                    if (i == sight) room = Design.Width - Mathf.Max(ww / 2 + EdgeClear, BarW / 2 + 10) - Target;
                }
                prev = w;
            }
            // too long: closed up from the back, each gap down to its least before the one in front of it gives any
            float need = full - room, k = 1;
            for (int i = sight; i >= 1 && need > 0; i--)
            {
                float take = Mathf.Min(need, gaps[i] - lows[i]);
                used[i] = gaps[i] - take;
                need -= take;
                if (i == sight && gaps[i] > lows[i]) k = (used[i] - lows[i]) / (gaps[i] - lows[i]);
            }
            float x = Target;
            for (int i = 1; i < 9; i++)
            {
                float gap = i <= sight ? used[i] : lows[i] + (gaps[i] - lows[i]) * k;
                if (slot <= i) return x + gap * (slot - (i - 1));
                x += gap;
            }
            return x;
        }

        // How far past its place one stands when it is just out of sight past the right edge (it walks in from there).
        float EdgeOff(Foe t, float slot) => Mathf.Max(0, Design.Width + FoeWidth(t) * SlotScale(slot) / 2 + 30 - SlotX(slot));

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
        /// <summary>Darts in hand (whatever his class): the weapon's own swing throws them (BlockDarts.cs).</summary>
        readonly bool darts;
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
            darts = p.Weapon != null && Db.WeaponKind(p.Weapon) == "darts";
            // he stands where the weapon says: a caster's weapon or a thrown one from afar, any other at the melee spot
            farStand = ranged || f.Kit.Ranger || f.Kit.Weapon?.Reach == "far";
            home = Opening ? 220 : farStand ? 280 : MeleeSpot;
            DashPeak = 0;
            maul = p.Weapon != null && Db.WeaponKind(p.Weapon) == "maul";
            orb = p.Weapon != null && Db.WeaponKind(p.Weapon) == "orb";
            if (f.RunStage != null) light = OpeningLandscape();
            else
            {
                var scenery = world;
                if (f.FastHand)
                {
                    scenery = new GameObject("Room backdrop").transform;
                    scenery.SetParent(world, false);
                }
                (layers, light) = f.Enemy.Def.Tower is TowerFight tower
                    ? BlockStage.Spire(scenery, tower.Floor) : BlockStage.Room(scenery, f.Room ?? f.Encounter.Room);
                if (f.FastHand)
                {
                    scenery.position = FrameRoad();
                    scenery.localScale = new Vector3(1 / viewScale, 1 / viewScale, 1);
                }
            }
            (hero, doll) = BlockStage.Hero(world, p, home, light);
            // what the effects switch keeps drawn: the room and the hero, as built so far
            foreach (Transform c in world) kept.Add(c);
            chest = Ground - hero.TopY * .53f;
            heroLooks = new Fx.StatusLooks(world) { OwnWarCry = true, OwnEvasive = true, OwnRegen = true, OwnIronSkin = true };
            warning = Props.Glow(world, Target, Ground - 140, Color.clear, 7, 7, Design.Depth(Ground) - 1);
            beaten = f.Beaten;
            barLayer = new VisualElement { pickingMode = PickingMode.Ignore, name = "line-bars" };
            barLayer.style.position = Position.Absolute;
            barLayer.style.left = barLayer.style.top = 0;
            ui.Add(barLayer);
            foe = MakeFoe(f.Enemy.Def);
            foe.Battle = f.Battle;
            foe.W = Opening ? SetOutW(foe) : Target;
            foe.X = foe.W;
            if (Opening) foe.Fig.SetFeet(foe.X, Ground);
            foe.WasFront = true;
            lineUp.Add(foe);
            if (Opening) f.Seen = Shown;
            if (f.Enemy.Def.Boss)
                Props.Glow(world, Target, Ground - 145, Design.Hex(0xd0f89d, .24f), 10, 9, Design.Depth(Ground) - 2);
            Warm();
            live = this;
            if (!hooked)
            {
                hooked = true;
                UnityEngine.Rendering.RenderPipelineManager.beginContextRendering += (_, __) => live?.HideFx();
            }
            if (Opening) landed = true;
            else Intro();
        }

        // ------------------------------------------------------------------ the effects switch (BlockLooks.NoFx)

        static BlockEffects live;
        static bool hooked;
        /// <summary>The world's children that are bodies (the room, the hero and his afterimages, each monster and its fold).</summary>
        readonly HashSet<Transform> kept = new HashSet<Transform>();
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly List<Renderer> scratch = new List<Renderer>();

        // A figure's white flash, left out with the effects switch on.
        static void Flash(Figure fig, float ms, long color = 0xffffff)
        {
            if (!BlockLooks.NoFx) Fx.WhiteFlash(fig, ms, color);
        }

        // Before each frame is drawn: with the switch on, everything else in the fight's world is left undrawn.
        void HideFx()
        {
            if (world == null) { if (live == this) live = null; return; }
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
            if (!BlockLooks.NoFx) return;
            foreach (Transform c in world)
            {
                if (kept.Contains(c)) continue;
                c.GetComponentsInChildren(true, scratch);
                foreach (var r in scratch)
                {
                    r.forceRenderingOff = true;
                    hidden.Add(r);
                }
            }
        }

        // Make the sheet with the figure. It takes creases until the last blow cuts, tears or folds it.
        Foe MakeFoe(MonsterDef def)
        {
            var t = new Foe { Def = def };
            t.Fig = Figure.Create(world, Target, Ground, def.Look, -1);
            // the opening's small ones are drawn small from the start (their size never changes)
            t.Fig.SetScale(Mathf.Min(1, (end ? 320 : 268) / Mathf.Max(1, t.Fig.TopY)) * (float)f.SizeOf(def));
            t.Scale = t.Fig.transform.localScale.y;
            t.Fig.SetLight(light);
            t.Fig.EnableBend();
            if (Opening)
                t.Shadow = t.Fig.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "shadow")?.transform;
            t.Aim = Ground - t.Fig.TopY * .54f;
            t.Top0 = t.Fig.TopY;
            t.Paper = Paper.On ? Paper.Attach(t.Fig, t.Fig.TopY * 2.6f) : null;
            if (CanFold && t.Paper != null && t.Fig.Body != null && t.Fig.Body.sprite != null)
            {
                t.Stock = PaperImpactMesh.Make(world, t.Fig);
                t.Stock.Drawn = () => PlaceStuck(t);
                kept.Add(t.Stock.transform);
            }
            kept.Add(t.Fig.transform);
            t.Looks = new Fx.StatusLooks(world);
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
                // a monster's Bleed is its ribbons (BlockKinds2.cs), not a paint
                if (player || (s.Def.Id != "bleed" && !foe.Pending.Contains(s.Def.Id))) marks.Add((s.Def.Id, s.Def.Harmful, s.Def.Tint ?? (s.Def.Id == "burn" ? 0xff7629 : 0x9ade83)));
            if (!player) foe.SyncedIds = string.Join(",", marks.Select(m => m.Item1));
            (player ? heroLooks : foe.Looks).Sync(side, marks, player ? home : Target, Ground, fig.DrawnWidth * fig.transform.localScale.y,
                fig.TopY, fig.Facing, fig);
        }

        bool Chilled => !f.Walking && f.Battle.Statuses("enemy").Any(s => s.Def.Id == "chill");

        public void Step(float dt)
        {
            dt *= Anim.Speed * Anim.TimeScale;
            layers?.Tick(640, dt, local: f.FastHand);
            heroLooks.Step();
            heroLooks.Follow("player", HeroAt, Ground, hero);
            StepKinds(dt);
            if (Opening) StepOpening(dt);
            if (f.Kit.Ranger) StepMark();
            StepLine(dt);
            StepSpells(dt);
            if (BlockLooks.Weight) StepBody(dt);
            else
            {
                step = Mathf.MoveTowards(step, 0, dt * 4);
                hero.SetFeet(HeroAt + (farStand ? 7 : 43) * Mathf.Sin(step * Mathf.PI) + LungeX(dt), Ground);
            }
            var t = foe;
            // A monster going down is moved by its death alone.
            if (t.Down || t.Fig == null) { StepRaised(dt); return; }
            t.Looks.Step();
            t.Looks.Follow("enemy", t.X, Ground, t.Fig);
            // Chill: the monster breathes, winds up and lunges at about half its pace while it lasts.
            float pace = Chilled ? .45f : 1;
            clock += dt * pace;
            bool heavy = f.Heavy && !f.Walking && !f.Over;
            if (charged != heavy)
            {
                charged = heavy;
                if (charged) { Sfx.Play("warning"); Fx.CastCircle(world, t.X, Ground, 0xff6046, 630); }
            }
            windLean = Mathf.MoveTowards(windLean, charged ? -11 : 0, dt * (charged ? 55 * pace : 80));
            float ft = (float)f.Time;
            warning.color = Design.Hex(0xff3e1a, charged ? .5f + .2f * Mathf.Sin(ft * 11) : 0);
            if (charged && ft > lastCue + .27)
            {
                lastCue = ft;
                Fx.Dust(world, t.X + Random.Range(-92, 92), Ground, 2);
            }
            t.Recoil = Mathf.MoveTowards(t.Recoil, 0, dt * 6);
            t.Lunge = Mathf.MoveTowards(t.Lunge, 0, dt * (t.Strong ? 2 : 2.6f) * pace);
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
                float rule = (float)f.WalkDuration, gone = rule - (float)f.WalkIn;
                float start = EnterAt;
                float u = Mathf.Clamp01((gone - start) / Mathf.Max(.05f, rule - start));
                // Eased in and out from where it stood (behind, or past the edge): still there while the fallen one goes up in its puff.
                t.Slot = Mathf.Lerp(t.From, 0, u * u * (3 - 2 * u));
                t.Off = Mathf.Lerp(t.OffFrom, 0, u * u * (3 - 2 * u));
                if (t.Fig.Monster == null) y -= Mathf.Abs(Mathf.Sin(gone * 9.5f)) * 9 * (1 - u) * (u > 0 ? 1 : 0);
                t.Lean = u > 0 && u < 1 ? 5 : 0;
            }
            t.ShoveAge += dt;
            t.ShoveNow = ShoveAt(t);
            float x = (Opening ? t.W - cam : SlotX(t.Slot) + t.Off) + 10 * t.Recoil * Mathf.Sin(t.Recoil * 15)
                      + 70 * Mathf.Sin(Mathf.Min(1, t.Knock) * Mathf.PI * .5f) * t.Knock + t.ShoveNow;
            float squash = .1f * t.Squash;
            if (Opening) Stride(t, 0, marching, dt, ref y, ref squash);
            Approach(t, dt, ref x, ref y, ref squash);
            AnimateMonster(t, dt);
            t.X = x;
            t.Fig.SetFeet(x, y);
            // in front of the ones behind, hopping or not
            t.Fig.Order = Opening ? CrowdOrder(t, 0) : Design.Depth(Ground);
            float breath = 1 + .014f * Mathf.Sin(clock * 3), sq = squash, size = t.Scale * SlotScale(t.Slot);
            t.Fig.transform.localScale = new Vector3(-size * (1 + sq), size * breath * (1 - sq), 1);
            t.Aim = y - t.Top0 * SlotScale(t.Slot) * .54f * (1 - sq);
            if (t.Shadow != null) t.Shadow.position = Design.World(x, Ground + t.DepthY, t.Shadow.position.z);
            Fade(t);
            FollowStuck(t, dt);
            warning.transform.position = Design.World(x, t.Aim, warning.transform.position.z);
            StepRaised(dt);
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

        Vector2 Hand => new Vector2(HeroAt + (ranged ? 62 : 70), chest - (ranged ? 48 : 20));

        double lastPress = double.NegativeInfinity;
        float gatherScale = 1;

        /// <summary>Show each hit on the monster it belongs to, even after the rules promote the next one.</summary>
        public void Show(List<BattleEvent> events)
        {
            // A batch already shown (Give up calls Process again) is not shown twice.
            if (events.Count == 0 || ReferenceEquals(events[0], shownFirst)) return;
            shownFirst = events[0];
            int fall = events.FindIndex(e => e.Kind == "next" || e.Kind == "won");
            var at = foe;
            MoveLook look = null;
            string id = null;
            bool big = false;
            double bonus = 0;
            int k = 0, runN = 1, count = 1;
            bool specialCast = false;
            float last = 0;
            bool stepped = false;
            PaperSweep sweep = null;
            spellTaken.Clear();
            emberCount.Clear();
            gusts = 0;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                // drawn already by a book's gift (a blast's embers, a frost run: BlockSpells.cs)
                if (spellTaken.Contains(e)) continue;
                bool before = fall >= 0 && i < fall;
                if (e.Kind == "next" || e.Kind == "won")
                {
                    beaten = f.Beaten;
                    if (e.Kind == "next") Fall(at, last);
                    else wonDelay = last;
                    at = foe;
                    fall = events.FindIndex(i + 1, n => n.Kind == "next" || n.Kind == "won");
                    continue;
                }
                // The line's own changes, in the order the rules made them; what happened to one behind is drawn in its turn.
                if (e.Kind == "sight") { Sight(e); continue; }
                if (e.Kind == "fell") { Dropped(e, last); continue; }
                // the monster this event happened to: the front, or one behind it (the stage's line is the rules' here)
                var on = e.Place > 0 && e.Place < lineUp.Count ? lineUp[e.Place] : at;
                if (e.Place > 0 && on == at) continue;
                switch (e.Kind)
                {
                    case "raise": QueueRaise(on, e.Ally); break;
                    case "command": CommandSpirit(e); break;
                    case "shot": last = Mathf.Max(last, FireArrows(on,e,before)); break;
                    case "raisedHit": RaisedImpact(on, e, before); break;
                    case "link": LinkFan(); break;
                    case "technique": ShowTechnique(e); break;
                    case "burstFire": PlanBlast(events, i, on, at, last); break;
                    case "frostbite": PlanFrostbite(events, i, on, at, last); break;
                    case "special":
                    case "run":
                        if (f.Kit.Ranger) doll?.DrawBow();
                        sweep = null;
                        id = e.MoveId;
                        // a mastered book's flourish: its first cast of the fight only
                        if (f.Battle.Spells?.Mastered(id) == true && masteredShown.Add(id))
                        {
                            int ink = BlockBooks.Find(f.Hero.Data.ClassId, id)?.Dye ?? 0xffd77e;
                            Fan(Hand.x, Hand.y, ink, 7);
                            if (Printed) Sheet(id == "frost" ? "Crystal" : "Petals", Hand.x, Hand.y, 101, .26f, dye: ink);
                        }
                        look = LookOf(id);
                        big = e.Left == 3 || e.Kind == "special";
                        bonus = e.Bonus;
                        k = 0;
                        Array.Clear(kAt, 0, kAt.Length);
                        specialCast = e.Kind == "special";
                        runN = specialCast ? 3 : e.Left;
                        if (!specialCast) CastPaper(id, runN);
                        gatherScale = f.FastHand && f.Real - lastPress < f.Stream.Drop ? f.Stream.QuickGather : 1;
                        lastPress = f.Real;

                        for (int p = 0; p < countAt.Length; p++) countAt[p] = HitsAfter(events, i, p);
                        count = countAt[0];
                        // A deep look plays the hero's own blow and puts its freeze and shake on the impact, not the click.
                        if (StepIn(events, i, id, look, runN)) stepped = true;
                        if (look?.Hero != null) look.Hero(this, at, runN);
                        else if (BlockLooks.Weight) BodyFor(id, e.Kind == "special", runN, big, look);
                        else Gesture(big);
                        if (big)
                        {
                            if (look?.Owns != true)
                            {
                                Fx.HitStop(38 * Anim.Speed);
                                GameRoot.I.Shake(.14f, 5);
                            }
                            if (e.Success) FloatAt(home - 104, chest - 70, "Flow +15%", Design.Hex(0xffdf83), 25, jitterX: 0);
                        }
                        look?.Start?.Invoke(this, at, e, big);
                        break;
                    case "miss":
                    case "hit":
                        if (e.Source != "player")
                        {
                            Incoming(on, e);
                            break;
                        }
                        if (e.MoveId == "swing")
                        {
                            // The weapon's own swing: a dagger's two strikes come one after the other.
                            if (id != "swing")
                            {
                                sweep = null;
                                id = "swing"; specialCast = false; runN = 1; look = f.Kit.Ranger ? ArrowLook : darts ? DartLook : null; k = 0; Array.Clear(kAt, 0, kAt.Length); big = false; bonus = 0;
                                // a dart's number is small but for the last of its monster's darts
                                if (darts) { count = f.Kit.Strikes; for (int p = 0; p < countAt.Length; p++) countAt[p] = f.Kit.Strikes; }
                            }
                            if (k == 0 && e.Place == 0) { if (BlockLooks.Weight) OwnSwing(); else Gesture(false); }
                        }
                        // A caster's bolt flies first (a move with its own flight draws that itself).
                        bool bolt = ranged && (look == null || !look.OwnFlight);
                        // Each monster's hits count on their own; one behind is struck a moment after the one in front of it.
                        int pl = Mathf.Clamp(e.Place, 0, kAt.Length - 1), kp = kAt[pl]++;
                        float delay = (bolt ? .15f : 0) + (look?.LeadOf?.Invoke(runN) ?? look?.Lead ?? 0) + kp * (look?.Gap ?? (id == "swing" ? .13f : .08f))
                                      + pl * LineTravel;
                        // Shorten the staff wind-up on consecutive taps. Keep the shot's full travel.
                        if (gatherScale < 1)
                        {
                            int size = Sz(runN);
                            float gather = id == "fire" ? Gather[size] : id == "wind" ? WindWind[size] : id == "frost" ? FrostGather[size] : 0;
                            delay -= gather * (1 - gatherScale);
                        }
                        float extraFlight = f.FastHand && id == "fire" && look?.OwnFlight == true
                            ? .105f * Mathf.InverseLerp(240, 540, foe.X - HeroAt) : 0;
                        delay += extraFlight;
                        if (!end && Printed && BlockLooks.Kill == BlockLooks.DefaultKill && e.Kind == "hit" && !e.Absorbed
                            && e.Damage > 0 && on.Battle?.Enemy.Hp <= 0)
                            MarkDefeat(on, e, id, ref sweep);
                        var blow = new Blow { Kind = id, Special = specialCast, N = runN, K = kp, Count = pl == 0 ? count : countAt[pl], Big = big, Bonus = bonus, Place = pl, ExtraFlight = extraFlight };
                        if (pl == 0) k++;
                        // Damage not shown landing yet stays on the monster's bar until it does.
                        double hold = e.Kind == "hit" && e.Damage > 0 && !e.Absorbed && delay > 0 && look?.Owns == true ? e.Damage : 0;
                        var back = pl > 0 ? on : null;
                        if (back != null) back.Held += hold;
                        else { held += hold; HeldFor = on.Battle; }
                        if (look?.Owns == true)
                        {
                            last = Mathf.Max(last, delay);
                            float frac0 = FracOf(on, before);
                            var ev0 = e;
                            var tg = on;
                            var mv0 = look;
                            // Counted until it lands (a flyer launched by a tween starts a frame late, so its fall
                            // waits for the real contact); given up at the fall's ceiling, its held damage let go.
                            var land = tg.Blows.Launch(() => Impact(tg, ev0, mv0, blow, frac0, hold, back), () => Unhold(hold, back));
                            if (look.Fly != null)
                            {
                                // one behind: the blow passes on from the one in front of it, a short hop after that one is struck
                                var ahead = pl > 0 ? lineUp[pl - 1] : null;
                                float launch = Mathf.Max(0, delay - (look.FromHand ? look.Flight + pl * LineTravel : ahead != null ? LineTravel : look.Flight + extraFlight));
                                void Go()
                                {
                                    var bb = blow;
                                    if (ahead != null && ahead.Fig != null && !mv0.FromHand) bb.From = new Vector2(ahead.X - FoeWidth(ahead) * .1f, ahead.Aim);
                                    try { mv0.Fly(this, tg, ev0, bb, land); }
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
                            var to = new Vector2(on.X, on.Aim);
                            var element = e.Element;
                            float launch = delay - .15f;
                            // an Orb's ball pulses as each bolt leaves it, at the snap (not while it is still raised), the
                            // bolt's flight shortened by as much so it lands when it did
                            float late = orb ? Mathf.Max(0, OrbRelease - launch) : 0;
                            void Loose()
                            {
                                if (orb && OrbBall(out var ball)) { OrbPulse(ball, element); _ = Fx.Projectile(world, ball, to, Fx.Colors(element), 150 - 1000 * late, element); }
                                else _ = Fx.Projectile(world, Hand, to, Fx.Colors(element), 150, element);
                            }
                            if (launch + late <= 0) Loose();
                            else Anim.After(launch + late, Loose);
                        }
                        last = Mathf.Max(last, delay);
                        float frac = FracOf(on, before);
                        var ev = e;
                        var target = on;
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
                        // Wind carries the front's fresh Burn or Chill down the line (BlockSpells.cs)
                        if (e.MoveId == "spread" && e.Target == "enemy" && on != at) { Gust(e, at, on, last); break; }
                        if (before || e.Target != "enemy" || !on.Down) Applied(e, e.Target == "enemy" ? on : null, last + (e.Target == "enemy" ? e.Place * LineTravel : 0), id);
                        break;
                    case "arrive":
                        if (fall < 0 || i > fall) Arrived(at);
                        break;
                    case "delay":
                        if (look?.Owns == true && last > 0)
                        {
                            // a deep look shows the push-back when its blow lands, not on the click
                            var st = at;
                            var de = e;
                            bool bash = id == "bash" || id == "earthshaker";
                            Anim.After(last, () =>
                            {
                                Stagger(st, de);
                                if (bash) Rewind(st, de.Bonus > 2 ? 3 : 2);
                            });
                        }
                        else Stagger(at, e);
                        break;
                    case "interrupt":
                        FloatAt(at.X, at.Aim - 92, "Heal stopped!", Ice, 27);
                        Fx.Deflect(world, at.X, at.Aim, 1, 0x98ffe7);
                        Sfx.Play("block");
                        break;
                    case "shell":
                        Fx.Aura(world, at.X, Ground, 0x87ceff);
                        FloatAt(at.X, at.Aim - 96, "Shell regrown", Ice, 25);
                        break;
                    case "heal":
                        if (e.Source == "enemy")
                        {
                            Fx.HealSparkles(world, on.X, Ground);
                            Fx.HealPluses(world, on.X, Ground, 0x91f58a);
                            FloatAt(on.X, on.Aim, $"+{e.Hp}", Design.Hex(0xbaff97));
                            Sfx.Play("heal");
                            break;
                        }
                        // Support and Shout draw their own (BlockKinds.cs): only the pluses and the number here
                        bool ownHeal = id == "support" || id == "shout" || OwnHeal(id);
                        if (Printed && e.Hp > 0 && !ownHeal)
                            Sheet("Crystal", home, chest, 227, .43f, dye: 0x98ff9b, reverse: true);
                        if (!ownHeal) Fx.HealSparkles(world, home, Ground);
                        // a look that brings the heal to him later shows its number then (Tidal Wave's wash)
                        var healed = e;
                        void Healed()
                        {
                            Fx.HealPluses(world, home, Ground, 0x91f58a);
                            FloatAt(home, chest, healed.Hp > 0 ? $"+{healed.Hp}" : "Full HP", Design.Hex(0xbaff97));
                            Sfx.Play("heal");
                        }
                        float hd = HealDelay(id);
                        if (hd > 0) Anim.After(hd, Healed); else Healed();
                        break;
                    case "tick":
                        bool foeTick = e.Target == "enemy";
                        if (foeTick && e.Damage > 0) on.Fatal = null;
                        float tx = foeTick ? on.X : home, ty = foeTick ? on.Aim : chest;
                        if (foeTick && e.Status == "bleed") ShedRibbon(on);
                        Fx.StatusPuff(world, tx, ty, Db.Status(e.Status).Tint ?? 0xff9944);
                        // A tick can be a heal (Regen): show the heal, never a "0".
                        if (e.Heal > 0 && e.Damage <= 0)
                        {
                            FloatAt(tx, ty, $"+{e.Heal:0}", Design.Hex(0xbaff97), 24, Db.Status(e.Status).Name);
                            Fx.HealPluses(world, home, Ground, 0x91f58a);
                        }
                        else if (e.Damage > 0)
                        {
                            FloatAt(tx, ty, e.Damage.ToString("0"), Design.Hex(0xfad680), 24, e.MoveId == "burst" ? "Burst" : Db.Status(e.Status).Name);
                            if (foeTick) { on.Tilt = -6; Flash(on.Fig, 40, Db.Status(e.Status).Tint ?? 0xffffff); }
                        }
                        break;
                    case "defend":
                        if (BlockLooks.Weight) Brace(.3f);
                        if (Printed) Sheet("Aegis", home + 60, chest, 142, .51f, aspect: 1.12f);
                        Fx.Aura(world, home, Ground, 0x89eaff);
                        Fx.CastCircle(world, home, Ground, 0x89eaff, 500);
                        Sfx.Play("equip");
                        break;
                    case "repel":
                        Repel(on);
                        break;
                    case "clean":
                        if (Printed) Sheet("Crystal", home + 60, chest, 235, .31f);
                        Fx.Deflect(world, home + 45, chest, -1, 0x95edff);
                        Fan(home, chest, 0x9df6ff, 10);
                        FloatAt(home, chest - 50, "Clean block!", Ice, 27);
                        Sfx.Play("block");
                        break;
                    case "buff": Fx.Aura(world, on.X, Ground, 0xb1cd75); break;
                    case "phase":
                    case "enrage":
                        Ui.FloatText(641, 202, e.Kind == "phase" ? (e.Element != null ? $"{f.Enemy.Def.Name} shifts to {Db.Data.ElementLabels[e.Element]}!" : $"{f.Enemy.Def.Name} quickens!") : $"Enraged  +{f.Battle.Enrage:P0}",
                            Design.Hex(0xffdfa0), 29);
                        Sfx.Play("omen");
                        Fx.Shockwave(world, at.X, Ground, 0xff782e, 4);
                        break;
                }
            }
            if (stepped) LeapHome(last);
            CheckLine();
        }

        static readonly Color Ice = Design.Hex(0x9df6ff);

        // The monster's blow on the hero.
        void Incoming(Foe t, BattleEvent e)
        {
            t.Lunge = 1;
            t.Gather = 0;
            if (!t.Magic) Fx.Dust(world, t.X, Ground, t.Strong ? 7 : 3, Design.Depth(Ground) + 1);
            float x = HeroAt, y = chest;
            if (e.Move == "Root Crush")
            {
                Fx.Shockwave(world, x, Ground, 0xff885c, 3.8f);
                Fx.Dust(world, x, Ground, 12);
                GameRoot.I.Shake(.16f, 7);
            }
            if (!Opening && ((farStand && dash < 1) || e.DamageType == "magic"))
                _ = Fx.Projectile(world, new Vector2(t.X - 50, t.Aim), new Vector2(x, y), Fx.Colors(e.Element), 170, e.Element);
            if (e.Kind == "miss") { Sidestep(); FloatAt(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            // a shield or Guard takes the blow (even as it cracks): the plates stay quiet
            bool clang = PlatesUp && shieldL == null && f.Cover <= 0 && f.Shield <= 0;
            // a softened blow cracks Guard's shield; a blocked one shakes Support's wreath
            if (f.Cover <= 0 && f.Shield <= 0) CrackShield();
            else Blocked();
            // Breaker's Shield on his arm takes it
            if (f.Shield > 0) ArmHit();
            if (f.Cover <= 0 && f.Shield <= 0)
            {
                gesture++;
                doll?.Play("hit");
                hero.Bend?.Pose(-13, .12f, .1f);
                if (BlockLooks.Weight) Knocked(e.Crit);
            }
            else if (BlockLooks.Weight)
            {
                // braced behind the shield: only a jolt goes through
                bodySq.Set(.04f, bodySq.Now + .03f, .2f, Mathf.Max(0, bodySq.Now));
                bodyX.Set(.065f, bodyX.Now - 13, .21f, 3, .32f, 0);
                bodyLean.Set(.06f, -5, .19f, 7, .33f, 0);
            }
            Fx.HitSparks(world, x, y, e.DamageType == "magic", e.Crit);
            if (clang) PlateClang();
            Flash(hero, 55);
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Blocked";
            FloatAt(x, y - 28, said, Design.Hex(0xff947f), said.Length > 4 ? 27 : e.Crit ? 43 : 31,
                said.Length > 4 ? null : e.Crit ? "Critical" : null, 207, (lane++ % 3 - 1) * 42);
            // off a plate the clang is the sound
            if (!clang) Sfx.Play(e.Crit ? "crit" : "hit");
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
            if (e.Kind == "miss") { Sidestep(); FloatAt(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            t.Recoil = 1;
            if (maul && skill == "swing" && e.Place == 0) MaulThump(t);
            t.Paper?.Hit(x + Random.Range(-36, 36), y + Random.Range(-30, 30), big ? .85f : .28f, e.Element);
            t.Paper?.Wounded(frac);
            bool drawn = look?.Hit != null && look.Hit(this, t, e, big, bonus);
            if (!drawn)
            {
                if (e.Element != null) Fx.ElementBurst(world, x, y, e.Element, big ? 1 : .48f);
                else if (!ranged || e.MoveId == "block") Fx.Slash(world, x, y, 1, e.Move == "Poison" ? 0xaaff75 : 0xffeaae, Random.Range(-34, 34), big);
            }
            ShellHit(e, x, y);
            if (Printed && e.Damage > 0) OtherPaper(t, skill, big, e.Crit);
            else if (big && e.Place == 0) Fx.CritFlare(world, x, y, 0xffda73);
            Fx.HitSparks(world, x, y, e.DamageType == "magic", e.Crit);
            Flash(t.Fig, Printed ? 28 : big ? 110 : 55);
            PlainNumber(e, big, x, y);
        }

        void ShellHit(BattleEvent e, float x, float y)
        {
            if (e.ShellLeft is int shell)
            {
                Fx.Deflect(world, x, y, 1, 0x90dfff);
                if (shell == 0)
                {
                    Fan(x, y, 0xc3eeff, 18);
                    Fx.Shockwave(world, x, y, 0x95edff, 3);
                    FloatAt(x, y - 93, "Shell broken!", Ice, 28);
                    Sfx.Play("block");
                }
            }
        }

        void PlainNumber(BattleEvent e, bool big, float x, float y)
        {
            // A hit that did nothing says why, never a bare "0": the foe's resist ate it. Further down the line, smaller.
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Resisted";
            bool back = e.Place > 0;
            float jx = (lane++ % 3 - 1) * 42, hx = x, hy = y;
            x = PastEdge(x, ref y, ref jx, ref said);
            bool shatter = e.Shatter && e.Damage >= .5;
            FloatAt(x, y - 28, said, shatter ? ShatterInk : e.Crit ? Design.Hex(0xffca49) : Felt.Cream,
                said.Length > 4 ? 27 : back ? (e.Crit ? 30 : 25) : big || e.Crit ? 43 : 31,
                said.Length > 4 ? null : shatter ? "Shatter" : e.Payoff != null ? Db.Status(e.Payoff)?.Name ?? e.Payoff : e.Crit ? "Critical" : null,
                207, jx);
            if (shatter) ShatterBurst(hx + 10, hy + 10, back);
            if (!back) Sfx.Play(big || e.Crit ? "crit" : !ranged ? "slash" : "hit");
        }

        // A hit on one still past the right edge (the opening's stream): its number shows at the edge, pointing on.
        // Numbers at the edge close together stack upward instead of on top of each other.
        float PastEdge(float x, ref float y, ref float jitter, ref string said)
        {
            if (!Opening || HudX(x) < Design.Width - 40) return x;
            said += " \u203a";
            if (Time.time - edgeAt > .7f) edgeStack = 0;
            edgeAt = Time.time;
            y -= 34 * (edgeStack++ % 4) / viewScale;
            jitter = 0;
            return RoadX(Design.Width - 62);
        }

        float edgeAt = -9;
        int edgeStack;

        // The player's hits after the run at `i`, up to the next run (a knife run's count, for its spread and its last).
        static int HitsAfter(List<BattleEvent> events, int i, int place)
        {
            int n = 0;
            for (int j = i + 1; j < events.Count; j++)
            {
                var e = events[j];
                if (e.Kind == "run" || e.Kind == "special") break;
                if ((e.Kind == "hit" || e.Kind == "miss") && e.Source == "player" && e.MoveId != "swing" && e.Place == place) n++;
            }
            return Math.Max(1, n);
        }

        // A deep look's hit landing (BlockHits.cs): the look draws it all; the number by the run's size.
        void Impact(Foe t, BattleEvent e, MoveLook look, Blow b, float frac, double hold, Foe back)
        {
            Unhold(hold, back);
            if (t.Fig == null || t.Fallen)
            {
                LateBlows++;
                return;
            }
            float x = t.X - FoeWidth(t) * .15f, y = t.Aim;
            if (e.Kind == "miss") { Sidestep(); FloatAt(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); return; }
            t.Paper?.Wounded(frac);
            look.Land(this, t, e, b);
            ShellHit(e, x, y);
            bool small = !b.Last;
            string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : "Resisted";
            float size = said.Length > 4 ? 27 : small ? 27 : NumberOf[b.S] + (e.Crit ? 6 : 0);
            // further down the line, a smaller number
            if (b.Place > 0) size = Mathf.Round(size * (1 - .14f * b.Place));
            if (b.Place > 0 && Opening) size = Mathf.Max(20, size);
            float ny = y, jx = (lane++ % 3 - 1) * 42;
            float nx = PastEdge(t.X, ref ny, ref jx, ref said);
            bool shatter = e.Shatter && e.Damage >= .5;
            FloatAt(nx, ny - 40 - 8 * b.S, said, shatter ? ShatterInk : e.Crit ? Design.Hex(0xffca49) : Felt.Cream, size,
                said.Length > 4 ? null : shatter ? "Shatter" : e.Payoff != null ? Db.Status(e.Payoff)?.Name ?? e.Payoff : e.Crit ? "Critical" : null,
                207, jx);
            if (shatter) ShatterBurst(t.X - FoeWidth(t) * .1f, y + 6, b.Place > 0);
            if (!b.Last || b.Place > 0) return;
            if (Printed && e.Damage > 0) Sfx.Play(b.Big || e.Crit ? "paper_crush" : "paper_light");
            else Sfx.Play(b.Big || e.Crit ? "crit" : look == LookOf("fire") ? "explode" : "slash");
        }

        // Damage held back on the monster's bar is shown now (its blow landed, or was given up).
        void Unhold(double hold, Foe back = null)
        {
            if (back != null)
            {
                back.Held = Math.Max(0, back.Held - hold);
                return;
            }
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
                float x = t != null ? t.X : HeroAt, top = t != null ? t.Top : Ground - hero.TopY;
                Fx.StatusMark(world, x, top - 10, tint, !def.Harmful);
                if (def.Harmful) Sfx.Play("debuff");
                // A book can put a different status on a second body. Its wound belongs to that
                // body, even if the original blade was aimed at the front or no blade swung at all.
                if (t != null && e.MoveId != null && SpellProgress.Data.Techniques.ContainsKey(e.MoveId))
                    TechniqueStatus(t, e);
                else if (t != null && LookOf(moveId)?.Status != null) LookOf(moveId).Status(this, t, e);
                if (t != null && darts && moveId == "swing" && def.Id == "poison") DartPoison(t);
            }
            if (delay <= 0) Land();
            else Anim.After(delay + .03f, Land);
        }

        // The next monster has arrived (the rules' walk-in is over): it lands with dust and a thud.
        void Arrived(Foe t)
        {
            if (!landed || Opening) return;
            t.Off = 0;
            t.Slot = t.Goal = 0;
            t.Lean = 0;
            t.Squash = 1;
            t.Fig.Bend?.Pose(0, .8f, .14f);
            Fx.Dust(world, SlotX(0) - 30, Ground + 2, 5, Design.Depth(Ground) + 1);
            Fx.Dust(world, SlotX(0) + 30, Ground + 2, 5, Design.Depth(Ground) + 1);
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
            ClearShot(t);
            t.Down = true;
            // a body about to burst keeps its flames until it does
            if (t.Burst == null) t.Looks.Clear("enemy");
            warning.color = Color.clear;
            charged = false;
            windLean = 0;
            // The one behind steps up into its place (one from past the edge when none stood behind).
            lineUp.Remove(t);
            if (lineUp.Count == 0)
            {
                var n = MakeFoe(f.Enemy.Def);
                n.Battle = f.Battle;
                if (Opening) n.W = SetOutW(n);
                lineUp.Add(n);
                n.Off = EdgeOff(n, 0);
                n.Fig.SetFeet(Opening ? n.W - cam : SlotX(0) + n.Off, Ground);
            }
            foe = lineUp[0];
            TakeSpellHold();
            if (Opening)
            {
                // No walk-in: the next one carries on from where it stands; the fallen one is in its way until it goes down.
                dying.Add(t);
                HoldRoad(t);
                PromoteOpening();
                Unbar(foe);
                AfterImpact(t, after);
                return;
            }
            foe.Walks = true;
            foe.From = foe.Slot;
            foe.OffFrom = foe.Off;
            foe.Goal = 0;
            Unbar(foe);
            holdLine = Mathf.Max(holdLine, after + .45f);
            // The fall starts once the batch's last blow has landed (a run of five knives at about 0.35 s, a Meteor's rock at
            // 0.55 s), never before; a blow lost to an error is given up a quarter second after it was due.
            AfterImpact(t, after);
        }

        void AfterImpact(Foe t, float after)
        {
            // an ember or frost still on its way to it lands first (BlockSpells.cs); a burning body bursts when it does
            after = Mathf.Max(after, DueOf(t));
            if (t.Burst != null)
            {
                t.Blows.Then(() => BurstApart(t), after + .4f);
                return;
            }
            // Each body waits on its own flyers. The last monster in the line can be several hops away.
            if (t.Fatal != null)
            {
                t.Blows.Then(() => ChainDeath(t), after + .25f);
                return;
            }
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
                if (t.Fatal != null && CutMat() != null)
                {
                    var cfg = f.Rules.Defeat;
                    return (t.Fatal.Cut ? cfg.Cut : cfg.Tear) * (t.Fatal.Small ? cfg.SmallTime : 1);
                }
                if (t.Stock != null) return PaperImpactMesh.Seconds(quick: false);
                if (CutMat() != null) return BlockLooks.Kill == 2 ? .55f : f.Rules.Defeat.Cut;
            }
            // The old fold and its puff; the body's slump, a pause and its puff.
            return t.Paper != null ? 1.3f : 1.05f;
        }

        /// <summary>
        /// The end of the fight. Returns the seconds to wait before the card: until the last monster is down and gone. A
        /// stop's last monster falls like the chain's (the fold, slower, with a shake); the end fight's last blow comes in
        /// slow motion with the camera in close, then the same slower fold.
        /// </summary>
        public float Finish()
        {
            // a won fight's killing blow plays out (the raised weapon takes over from it); a lost one stops everything
            if (!BlockLooks.Weight || !f.Won) gesture++;
            warning.color = Color.clear;
            heroLooks.Clear("player");
            if (foe.Burst == null || !f.Won) foe.Looks.Clear("enemy");
            if (!f.Won)
            {
                Sfx.Play("defeat");
                GameRoot.I.Flash(.3f, new Color(160 / 255f, 0, 0));
                if (BlockLooks.Weight) BodyRest(.2f);
                doll?.Play("die");
                hero.Bend?.Pose(-28, .8f);
                return 1.14f;
            }
            var t = foe;
            ClearShot(t);
            t.Down = true;
            float wait = Mathf.Max(wonDelay, DueOf(t)) + (BlockLooks.Old ? 0 : .02f);
            // the weapon raised as the last one goes down
            if (BlockLooks.Weight) Anim.After(wait + .3f, Victory);
            // A burning last one bursts (BlockSpells.cs); the card waits for the end of its blast's chain too.
            if (!end && t.Burst != null)
            {
                Anim.After(wait, () => t.Blows.Then(() => { Sfx.Play("victory"); BurstApart(t); }, LastLate + .3f));
                return Mathf.Max(wait + 1.14f, SpellLeft + BurstSeconds + .3f);
            }
            // The death starts between `wait` and `wait + LastLate`, so the card waits for that and the whole death.
            if (end) Anim.After(wait, () => t.Blows.Then(() => LastBlow(t), LastLate));
            else Anim.After(wait, () => t.Blows.Then(() => { Sfx.Play("victory"); FullDeath(t, false); }, LastLate));
            // The end fight's 2.7 s holds its last blow (about 0.9 s) and its fall (the fold 1.13 s, the old fold and puff 1.3 s).
            return Mathf.Max(wait + (end ? 2.7f : Mathf.Max(1.14f, LastLate + DeathSeconds(t) + .05f)), SpellLeft > 0 ? SpellLeft + BurstSeconds + .3f : 0);
        }
        // The ones behind: they breathe, take their knocks, close up and step on; each frame their bars follow them.
        void StepLine(float dt)
        {
            walkClock += dt;
            if (holdLine > 0) holdLine -= dt;
            for (int i = 0; i < lineUp.Count; i++)
            {
                var t = lineUp[i];
                if (t == foe) continue;
                if (holdLine <= 0 && !Opening) t.Goal = i;
                StepBehind(t, i, dt);
            }
            if (Opening) BeginCrowdBars();
            foreach (var t in lineUp) Bar(t);
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                Bar(dying[i]);
                if (dying[i].Fallen || dying[i].Fig == null) { Unbar(dying[i]); dying.RemoveAt(i); }
            }
        }

        readonly List<Foe> dying = new List<Foe>();

        void StepBehind(Foe t, int i, float dt)
        {
            if (t.Down || t.Fig == null) return;
            t.Looks.Step();
            t.Looks.Follow("enemy", t.X, Ground, t.Fig);
            bool walking;
            if (Opening)
            {
                t.Slot = t.Goal = 0;
                walking = March(t, i, dt);
                t.Lunge = Mathf.MoveTowards(t.Lunge, 0, dt * (t.Strong ? 2 : 2.6f));
                // Hurt on its way: hunched, and a limp in its walk.
                float hpLeft = t.Battle == null ? 1 : (float)(Math.Min(t.Battle.Enemy.MaxHp, Math.Max(0, t.Battle.Enemy.Hp) + t.Held) / Math.Max(1, t.Battle.Enemy.MaxHp));
                t.Limp = Mathf.MoveTowards(t.Limp, hpLeft < .999f ? Mathf.Clamp01(.4f + (1 - hpLeft) * 1.2f) : 0, dt * 3);
                if (t.Fig.Bend != null) t.Fig.Bend.Hurt = t.Limp;
            }
            else
            {
                t.Slot = Mathf.MoveTowards(t.Slot, t.Goal, dt * WalkSlots);
                t.Off = Mathf.MoveTowards(t.Off, 0, dt * WalkPx);
                walking = Mathf.Abs(t.Slot - t.Goal) > .01f || t.Off > .5f;
            }
            if (!Opening) t.Lean = walking ? 5 : 0;
            t.Recoil = Mathf.MoveTowards(t.Recoil, 0, dt * 6);
            t.Knock = Mathf.MoveTowards(t.Knock, 0, dt * 2.6f);
            t.Squash = Mathf.MoveTowards(t.Squash, 0, dt * 5);
            t.Tilt = Mathf.MoveTowards(t.Tilt, 0, dt * 60);
            if (t.Fig.Bend != null && landed) t.Fig.Bend.Lean = t.Lean + t.Tilt;
            t.ShoveAge += dt;
            t.ShoveNow = ShoveAt(t);
            float x = (Opening ? t.W - cam : SlotX(t.Slot) + t.Off) + 10 * t.Recoil * Mathf.Sin(t.Recoil * 15)
                      + 70 * Mathf.Sin(Mathf.Min(1, t.Knock) * Mathf.PI * .5f) * t.Knock + t.ShoveNow;
            float y = Ground;
            if (!Opening && walking && t.Fig.Monster == null) y -= Mathf.Abs(Mathf.Sin(walkClock * 9.5f)) * 8;
            float sq = .1f * t.Squash;
            if (Opening)
            {
                Stride(t, i, walking, dt, ref y, ref sq);
                if (t.Battle.Enemy.Hp > 0) Approach(t, dt, ref x, ref y, ref sq);
            }
            AnimateMonster(t, dt);
            t.X = x;
            t.Fig.SetFeet(x, y);
            t.Fig.Order = Opening ? CrowdOrder(t, i) : Design.Depth(Ground) - 6 - 4 * i;
            float breath = 1 + .014f * Mathf.Sin(walkClock * 3 + i * 1.7f), size = t.Scale * SlotScale(t.Slot);
            t.Fig.transform.localScale = new Vector3(-size * (1 + sq), size * breath * (1 - sq), 1);
            t.Aim = Opening ? y - t.Top0 * .54f * (1 - sq) : Ground - t.Top0 * SlotScale(t.Slot) * .54f;
            if (t.Shadow != null) t.Shadow.position = Design.World(x, Ground + t.DepthY, t.Shadow.position.z);
            Fade(t);
            FollowStuck(t, dt);
        }

        // Paler the further back it stands.
        void Fade(Foe t)
        {
            float a = SlotAlpha(t.Slot);
            if (Mathf.Abs(a - t.AlphaNow) < .01f) return;
            t.AlphaNow = a;
            t.Fig.SetAlpha(a);
            t.Paper?.SetAlpha(a);
        }

        // A small HP bar over one behind (its damage held until the stage shows it landing) and its statuses as marks.
        void Bar(Foe t)
        {
            bool show = t != foe && !t.Fallen && t.Fig != null && t.Battle != null && (Opening
                ? !(t.Down && t.WasFront) && HudX(t.X) > -BarW && HudX(t.X) < Design.Width + BarW / 2
                : t.Slot > .5f && t.Slot < 2.6f);
            if (!show)
            {
                Unbar(t);
                return;
            }
            if (t.Bar == null)
            {
                t.Bar = Ui.Rect(barLayer, 0, 0, BarW + 6, 14, Design.Hex(0xfff3dc, .95f), 5);
                t.Bar.pickingMode = PickingMode.Ignore;
                var groove = Ui.Rect(t.Bar, 2, 2, BarW + 2, 10, Design.Hex(0x2a2224), 4);
                groove.pickingMode = PickingMode.Ignore;
                t.Fill = Ui.Rect(groove, 1, 1, BarW, 8, Felt.Hp, 3);
                t.Fill.pickingMode = PickingMode.Ignore;
                t.Marks = new VisualElement { pickingMode = PickingMode.Ignore };
                t.Marks.style.position = Position.Absolute;
                t.Marks.style.top = 16;
                t.Bar.Add(t.Marks);
                t.MarkIds = null;
            }
            if (Opening) PlaceCrowdBar(t);
            else Ui.Place(t.Bar, t.X - BarW / 2 - 3, Ground - t.Fig.TopY - 26);
            var en = t.Battle.Enemy;
            double hp = Math.Min(en.MaxHp, Math.Max(0, en.Hp) + t.Held);
            t.Fill.style.width = BarW * Mathf.Clamp01((float)(hp / Math.Max(1, en.MaxHp)));
            // a status still on its way to it (BlockSpells.cs) shows when it arrives
            var list = t.Down ? new List<ActiveStatus>() : t.Battle.Statuses("enemy").Where(s => f.Remaining(s) > 0 && !t.Pending.Contains(s.Def.Id)).ToList();
            string ids = string.Join(",", list.Select(s => s.Def.Id));
            if (ids == t.MarkIds) return;
            t.MarkIds = ids;
            // its status looks too (a burn's flames, poison's drips), the same as the front's
            if (!t.Down)
            {
                var looks = list.Where(x => x.Def.Id != "bleed").Select(x => (x.Def.Id, x.Def.Harmful, x.Def.Tint ?? (x.Def.Id == "burn" ? 0xff7629 : 0x9ade83))).ToList();
                t.Looks.Sync("enemy", looks, t.X, Ground, t.Fig.DrawnWidth * t.Fig.transform.localScale.y, t.Fig.TopY, t.Fig.Facing, t.Fig);
            }
            t.Marks.Clear();
            t.Marks.style.left = (BarW + 6 - list.Count * 20 + 2) / 2;
            for (int k = 0; k < list.Count; k++)
            {
                var def = list[k].Def;
                var dot = Ui.Rect(t.Marks, k * 20, 0, 18, 18, def.Tint is long c ? Design.Hex(c) : Felt.Bad, 9, 2, Design.Hex(0xfffaf0));
                dot.pickingMode = PickingMode.Ignore;
                string icon = "status_" + def.Id;
                if (Felt.HasIcon(icon)) Felt.Icon(dot, 2, 2, 14, icon);
            }
        }

        static void Unbar(Foe t)
        {
            t.Bar?.RemoveFromHierarchy();
            t.Bar = null;
        }

        // One more comes into sight: it walks in from past the right edge to its place at the back.
        void Sight(BattleEvent e)
        {
            var b = f.Line.FirstOrDefault(x => x.Enemy.Def.Id == e.MoveId && lineUp.All(s => s.Battle != x))
                    ?? f.Line.FirstOrDefault(x => lineUp.All(s => s.Battle != x));
            if (b == null)
            {
                Debug.LogWarning($"Line: no fight in the rules' line for the one in sight ({e.MoveId})");
                return;
            }
            var t = MakeFoe(b.Enemy.Def);
            t.Battle = b;
            // at the back of the stage's own line (a front still falling holds its place until "next"), so it never walks
            // on to a spot the one ahead of it still stands on; it closes up with the rest
            if (Opening)
            {
                // it sets out far past the right edge, behind the last one on the road
                t.W = SetOutW(t);
                lineUp.Add(t);
                t.X = t.W - cam;
                t.Fig.SetFeet(t.X, Ground);
                return;
            }
            t.Goal = t.Slot = Mathf.Max(1, lineUp.Count);
            lineUp.Add(t);
            t.Off = EdgeOff(t, t.Slot);
            t.X = SlotX(t.Slot) + t.Off;
            t.Fig.SetFeet(SlotX(t.Slot) + t.Off, Ground);
        }

        // One behind died ("fell"): out of the line at once (so the next Place counts right), down where it stands once
        // the blows still on their way to it have landed; the ones behind it close up after.
        void Dropped(BattleEvent e, float last)
        {
            int p = e.Place;
            if (p <= 0 || p >= lineUp.Count)
            {
                Debug.LogWarning($"Line: nothing at place {p} to fall ({e.Move})");
                return;
            }
            var t = lineUp[p];
            lineUp.RemoveAt(p);
            ClearShot(t);
            t.Down = true;
            if (t.Burst == null) t.Looks.Clear("enemy");
            dying.Add(t);
            HoldRoad(t);
            AfterImpact(t, last);
            holdLine = Mathf.Max(holdLine, (BlockLooks.Old ? Mathf.Min(last, .3f) : last + .02f) + .5f);
        }

        bool lineWarned;
        // Hits on the line: one behind is struck this long after the one in front of it (the blow passing on).
        const float LineTravel = .1f;
        static float FlightOf(Blow b, float normal) => b.From != null ? LineTravel : normal;
        readonly int[] kAt = new int[6], countAt = new int[6];

        // How much HP a monster has left as a share, for its paper's wounds (one already beaten: none).
        float FracOf(Foe t, bool before)
        {
            if (t == foe || t.Battle == null) return before ? 0 : (float)(f.Enemy.Hp / Math.Max(1, f.Enemy.MaxHp));
            return (float)(Math.Max(0, t.Battle.Enemy.Hp) / Math.Max(1, t.Battle.Enemy.MaxHp));
        }

        // After each batch the stage's line must be the rules' (a wrong Place would draw a hit on the wrong monster).
        void CheckLine()
        {
            if (f.Over || lineWarned) return;
            bool same = lineUp.Count == f.Line.Count;
            for (int i = 0; same && i < lineUp.Count; i++) same = lineUp[i].Battle == f.Line[i];
            if (same && foe == lineUp[0]) return;
            lineWarned = true;
            Debug.LogWarning($"Line: the stage holds {lineUp.Count}, the rules {f.Line.Count} ({string.Join(",", lineUp.Select(x => x.Def.Id))} / {string.Join(",", f.Line.Select(x => x.Enemy.Def.Id))})");
        }

        // ------------------------------------------------------------------ the hero's weight (BlockLooks.Weight)
        //
        // His body in a blow comes from two things only: the baked moves played in parts (DollHero.Go/Span: their own
        // wind-up, draw-back, swing, lunge and recovery, retimed) and his whole picture moved as one card (a hop, a
        // lean, a few percent of squash, afterimages). No pose of a limb is set here. Squash stays small and short: the
        // pieces are stiff paper (BattleScreen keeps the doll unsquashed for that reason), so the card tips and hops
        // rather than stretching.

        /// <summary>One whole-body value over time: keys (seconds from when it was set, value), eased between them,
        /// starting from the value it has now. Setting it again replaces the keys (nothing waits in a queue).</summary>
        sealed class Track
        {
            readonly List<Vector2> keys = new List<Vector2>();
            float age, from;
            public float Now;

            public void Set(params float[] tv)
            {
                from = Now;
                age = 0;
                keys.Clear();
                for (int i = 0; i + 1 < tv.Length; i += 2) keys.Add(new Vector2(tv[i], tv[i + 1]));
            }

            public void Step(float dt)
            {
                if (keys.Count == 0) return;
                age += dt;
                float t0 = 0, v0 = from;
                foreach (var k in keys)
                {
                    if (age < k.x)
                    {
                        float u = (age - t0) / Mathf.Max(1e-4f, k.x - t0);
                        Now = Mathf.Lerp(v0, k.y, u * u * (3 - 2 * u));
                        return;
                    }
                    t0 = k.x;
                    v0 = k.y;
                }
                Now = v0;
            }

            public void Reset()
            {
                keys.Clear();
                Now = 0;
            }
        }

        // Forward travel (design px), a hop (px up), a lean (degrees, + toward the monster), squash (+ flatter, - taller).
        readonly Track bodyX = new Track(), bodyHop = new Track(), bodyLean = new Track(), bodySq = new Track();
        Vector3 bodyPos0, bodyScale0;
        bool bodyBase;
        float bodyClock, lastBlow = -9;
        readonly Track repeatKick = new Track();
        int castingId = -1;
        float releasingUntil;

        // Multiple taps inside one staff stroke share its release. Each still launches its own shot.
        // Keep the planted pose through impact, then blend straight into the next stroke.
        int StaffGesture(float release, int size, Func<int> begin)
        {
            if (!f.FastHand || doll == null) return begin();
            if (castingId == gesture && bodyClock < releasingUntil)
            {
                At(gesture, release, () => repeatKick.Set(.04f, 5 + size * 3, .15f, 0));
                return gesture;
            }
            castingId = begin();
            releasingUntil = bodyClock + release + .045f;
            return castingId;
        }
        // A brace held while a shield is up (Defend, Support's shield, Guard's sheet): its gesture and how long at least.
        int braceId = -1;
        float braceUntil;
        // The weapon's own swing wound up before it goes off (its time is known): its gesture, when it began.
        int preId = -1;
        float preAt;

        void StepBody(float dt)
        {
            bodyClock += dt;
            bodyX.Step(dt);
            bodyHop.Step(dt);
            bodyLean.Step(dt);
            bodySq.Step(dt);
            repeatKick.Step(dt);
            hero.SetFeet(HeroAt + bodyX.Now - repeatKick.Now, Ground - dashLift);
            var b = hero.Body != null ? hero.Body.transform : null;
            if (b == null) return;
            if (!bodyBase)
            {
                bodyBase = true;
                bodyPos0 = b.localPosition;
                bodyScale0 = b.localScale;
            }
            float px = 1 / (Design.PixelsPerUnit * Mathf.Max(.001f, Mathf.Abs(hero.transform.localScale.y)));
            b.localPosition = bodyPos0 + new Vector3(0, bodyHop.Now * px, 0);
            b.localRotation = Quaternion.Euler(0, 0, -bodyLean.Now);
            float sq = Mathf.Clamp(bodySq.Now, -.12f, .12f);
            b.localScale = new Vector3(bodyScale0.x * (1 + .5f * sq), bodyScale0.y * (1 - sq), bodyScale0.z);
            if (doll == null || f.Over) return;
            // a brace lets go once its shield is down (Defend's cover, Support's shield, Guard's sheet)
            if (braceId == gesture && bodyClock >= braceUntil && f.Cover <= 0 && f.Shield <= 0 && f.Guard <= 0)
            {
                braceId = -1;
                doll.Span(doll.Length(ranged ? "cast" : "attack"), .3f, 3);
                bodySq.Set(.2f, 0);
                bodyLean.Set(.25f, 0);
            }
            // the weapon's own swing: its wind-up a tenth of a second before it goes off (he isn't busy, nobody walks in)
            double left = f.Kit.Swing - f.Swing;
            if (preId != gesture && !f.Walking && f.Ready && left > 0 && left <= PreWind && bodyClock - lastBlow > .3f && braceId != gesture)
            {
                preId = ++gesture;
                preAt = bodyClock;
                // up over the shoulder (the staff too: its swing is the attack move's)
                doll.Go("attack", 0, .05f);
                doll.Span(ranged ? .25f : .3f, PreWind, 1);
                bodyLean.Set(PreWind, ranged ? -6 : -8);
                bodySq.Set(PreWind, .046f);
                bodyX.Set(PreWind, ranged ? -5 : -11);
            }
            // ...and let go when it didn't come (a walk-in, a pause in the rules)
            if (preId == gesture && bodyClock - preAt > .45f)
            {
                preId = -1;
                doll.Span(doll.Length("attack"), .25f, 3);
                bodyLean.Set(.2f, 0);
                bodyX.Set(.2f, 0);
                bodySq.Set(.2f, 0);
            }
        }

        const float PreWind = .185f;

        /// <summary>A new body move: it takes over from whatever he was doing (a brace, a wind-up, a recovery).</summary>
        int BodyStart()
        {
            lastBlow = bodyClock;
            braceId = -1;
            return ++gesture;
        }

        void At(int id, float t, Action a)
        {
            if (t <= 0) { if (id == gesture) a(); }
            else Anim.After(t, () => { if (id == gesture) a(); });
        }

        /// <summary>Everything on his body back to rest at once (a hit, the fall, the walk off).</summary>
        void BodyRest(float seconds)
        {
            braceId = preId = -1;
            repeatKick.Set(seconds, 0);
            bodyX.Set(seconds, 0);
            bodyHop.Set(seconds * .6f, 0);
            bodyLean.Set(seconds, 0);
            bodySq.Set(seconds * .6f, 0);
        }

        // --- afterimages: copies of his picture left behind along a swing, gone in about a tenth of a second ---

        Transform ghostRoot;
        int ghostsAlive;

        void Ghost(float alpha = .34f, float life = .1f)
        {
            if (doll == null || hero.Body == null || ghostsAlive >= 3) return;
            var snap = doll.Snapshot();
            if (snap == null || snap == hero.Body.sprite) return;
            if (ghostRoot == null)
            {
                ghostRoot = new GameObject("hero afterimages").transform;
                ghostRoot.SetParent(world, false);
                kept.Add(ghostRoot);
            }
            var go = new GameObject("afterimage");
            go.transform.SetParent(ghostRoot, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = snap;
            r.sharedMaterial = hero.Body.sharedMaterial;
            Fx.BindTexture(r);
            r.sortingOrder = hero.Order - 1;
            var b = hero.Body.transform;
            go.transform.SetPositionAndRotation(b.position, b.rotation);
            go.transform.localScale = b.lossyScale;
            var light = hero.Light;
            r.color = new Color(light.r, light.g, light.b, alpha);
            ghostsAlive++;
            Anim.Float(0, 1, life, u =>
            {
                if (r != null) r.color = new Color(light.r, light.g, light.b, alpha * (1 - u) * (1 - u));
            }, Ease.Linear).OnComplete(() =>
            {
                ghostsAlive--;
                if (go != null) Object.Destroy(go);
            });
        }

        void Ghosts(int id, float at, float span, int n, float alpha = .34f)
        {
            for (int k = 0; k < n; k++) At(id, at + span * (k + .5f) / n, () => Ghost(alpha));
        }

        // --- the two blows every kind is made of ---

        /// <summary>
        /// A blow from the attack move: into its own draw-back to clip time `pull` in `wind` s (0: straight in, a few
        /// frames, for a hit that has landed already), the swing to its impact in `strike` s paced by the picture's change,
        /// the contact held `hold` s while the lunge sinks on to `sink`, then home in `back` s. The card travels
        /// `travel` px on a hop of `lift` px, tips `tilt` degrees and squashes by `squash` on the contact.
        /// `fromHere`: the wind-up is already drawn (the weapon's own swing): the swing starts from where he is.
        /// </summary>
        int Swing(float pull, float wind, float strike, float hold, float sink, float back, int ghosts, float travel, float lift, float tilt,
            float squash, bool fromHere = false)
        {
            int id = BodyStart();
            if (doll == null) return id;
            if (!fromHere)
            {
                if (wind > .03f)
                {
                    if (!f.FastHand || !doll.InPart("attack")) doll.Go("attack", 0, .05f);
                    doll.Span(pull, wind, 1);
                }
                else
                {
                    doll.Go("attack", pull, .03f);
                    wind = .03f;
                }
                // the weight goes back and down as he draws back
                bodyX.Set(wind, -Mathf.Min(wind * 115, travel * .32f));
                bodyLean.Set(wind, -tilt * .62f);
                bodySq.Set(wind, squash * .45f);
                bodyHop.Set(wind, 0);
            }
            else wind = 0;
            float impact = doll.ImpactOf("attack"), len = doll.Length("attack");
            At(id, wind, () =>
            {
                doll.Span(impact, strike, 2, true);
                // the card goes with the blade: up off the back foot, forward, tipped into it, long then flattened
                bodyX.Set(strike, travel);
                bodyHop.Set(strike * .5f, lift, strike, 0);
                bodyLean.Set(strike, tilt);
                bodySq.Set(strike * .55f, -squash * .5f, strike, squash);
            });
            Ghosts(id, wind, strike, ghosts);
            float c = wind + strike;
            At(id, c, () =>
            {
                doll.Span(sink, hold, 1);
                bodySq.Set(hold * .5f, squash * .4f, hold, 0);
                bodyLean.Set(hold, tilt * .75f);
            });
            At(id, c + hold, () =>
            {
                doll.Span(len, back, 3);
                // home on a small hop back, never sliding on planted feet
                bodyX.Set(back * .58f, -Mathf.Min(6, travel * .09f), back, 0);
                bodyHop.Set(back * .26f, 4 + lift * .35f, back * .58f, 0);
                bodyLean.Set(back * .54f, -tilt * .28f, back, 0);
                bodySq.Set(back * .28f, -.02f, back * .6f, squash * .5f, back * .93f, 0);
            });
            return id;
        }

        /// <summary>
        /// A cast from the cast move: gathered to clip time `deep` in `gather` s (0: straight in), released to its impact
        /// in `release` s paced by the picture's change, held `hold` s settling on to `sink`, home in `back` s. The card is
        /// kicked back `kick` px on a hop of `lift` px and rocked back `tilt` degrees by the release.
        /// </summary>
        int Cast(float deep, float gather, float release, float hold, float sink, float back, int ghosts, float kick, float lift, float tilt,
            float squash, bool fromHere = false, bool keep = false)
        {
            int id = BodyStart();
            if (doll == null) return id;
            if (!fromHere)
            {
                if (gather > .03f)
                {
                    if (!f.FastHand || !doll.InPart("cast")) doll.Go("cast", 0, .05f);
                    doll.Span(deep, gather, 1);
                }
                else
                {
                    doll.Go("cast", deep, .03f);
                    gather = .03f;
                }
                // gathering: down into the knees, leaning in over it
                bodyX.Set(gather, Mathf.Min(9, kick * .36f));
                bodySq.Set(gather, squash * .85f);
                bodyLean.Set(gather, tilt * .3f);
                bodyHop.Set(gather, 0);
            }
            else gather = 0;
            float impact = doll.ImpactOf("cast"), len = doll.Length("cast");
            At(id, gather, () =>
            {
                doll.Span(impact, release, 2, true);
                bodyX.Set(release + .05f, -kick);
                bodyHop.Set(release * .6f, lift, release + .07f, 0);
                bodyLean.Set(release + .03f, -tilt);
                bodySq.Set(release * .5f, -squash * .5f, release + .06f, squash * .6f);
            });
            Ghosts(id, gather, release, ghosts, .36f);
            float c = gather + release;
            At(id, c, () =>
            {
                doll.Span(sink, hold, 1, false, keep);
                bodySq.Set(hold * .5f, 0);
                bodyLean.Set(hold, -tilt * .5f);
            });
            if (keep) return id;
            At(id, c + hold, () =>
            {
                doll.Span(len, back, 3);
                bodyX.Set(back * .55f, 0);
                bodyHop.Set(back * .25f, 3 + lift * .3f, back * .55f, 0);
                bodyLean.Set(back * .6f, 0);
            });
            return id;
        }

        /// <summary>
        /// A caster's throw (Fire, Wind, his Special, the staff's own swing): down into the cast move's crouch, crossed
        /// into the attack move's over-the-shoulder frames and swung down along them to their impact, so the staff's head
        /// points at the monster when the bolt leaves at `at` s. The card is pushed back `kick` px on a hop of `lift` px
        /// while the throw is held (the attack's own lunge lands first), then home along the attack's recovery.
        /// `fromHere`: the staff is already up over the shoulder (the swing's wind-up).
        /// </summary>
        int Throw(float at, float hold, float sink, float back, int ghosts, float kick, float lift, float tilt, float squash, bool fromHere = false)
        {
            int id = BodyStart();
            if (doll == null) return id;
            // the swing lands a hair before the bolt leaves, so the bolt starts at the staff's head
            float end = Mathf.Max(.04f, at - .012f), cross = 0, crouch = 0;
            float strike = Mathf.Clamp(end * .3f, .03f, .06f);
            if (!fromHere)
            {
                cross = Mathf.Clamp(end * .25f, .02f, .05f);
                crouch = end - strike - cross;
                if (crouch < .025f)
                {
                    // no time to gather: straight up over the shoulder
                    crouch = 0;
                    cross = end - strike;
                }
                else
                {
                    doll.Go("cast", 0, .04f);
                    doll.Span(.3f, crouch, 1);
                }
                // down into the knees and back over the gathered fire
                bodySq.Set(crouch + cross * .5f, squash * .6f);
                bodyLean.Set(crouch + cross, -tilt * .4f);
                bodyHop.Set(crouch, 0);
                At(id, crouch, () =>
                {
                    doll.Go("attack", .25f, cross);
                    bodySq.Set(cross, -squash * .3f);
                    bodyHop.Set(cross, lift * .35f);
                });
            }
            else strike = Mathf.Max(strike, end);
            float c = crouch + cross;
            float impact = doll.ImpactOf("attack"), len = doll.Length("attack");
            At(id, c, () =>
            {
                doll.Span(impact, strike, 2, true);
                bodyLean.Set(strike, tilt * .6f);
                bodySq.Set(strike * .5f, -squash * .5f, strike, squash);
                bodyHop.Set(strike, 0);
            });
            Ghosts(id, c, strike, ghosts, .36f);
            c += strike;
            At(id, c, () =>
            {
                doll.Span(sink, hold, 1);
                // the throw's push back: off the front foot on a hop, rocked back
                bodyX.Set(hold * .18f, 6, hold * .7f, -kick);
                bodyHop.Set(hold * .3f, lift, hold * .6f, 0);
                bodyLean.Set(hold * .5f, -tilt * .5f);
                bodySq.Set(hold * .5f, 0);
            });
            At(id, c + hold, () =>
            {
                doll.Span(len, back, 3);
                bodyX.Set(back * .55f, 0);
                bodyHop.Set(back * .25f, 3 + lift * .3f, back * .55f, 0);
                bodyLean.Set(back * .6f, 0);
            });
            return id;
        }

        /// <summary>
        /// Held braced while his shield is up (at least `min` s): deep in the knees in the lunge's low stance (the cast's
        /// pushed-out hands for a caster), leaning into it. Any blow takes over; it lets go in StepBody.
        /// </summary>
        void Brace(float min, float sink = .05f)
        {
            int id = BodyStart();
            braceId = id;
            braceUntil = bodyClock + min;
            if (doll == null) return;
            if (ranged) { doll.Go("cast", doll.ClipTime > 0 && doll.InPart("cast") ? doll.ClipTime : .42f, .08f); doll.Span(.6f, .25f, 1, false, true); }
            else { doll.Go("attack", .6f, .1f); doll.Span(.7f, .3f, 1, false, true); }
            bodyX.Set(.1f, 0);
            bodySq.Set(.1f, sink);
            bodyLean.Set(.12f, ranged ? 2 : 5);
            bodyHop.Set(.08f, 0);
        }

        // --- what each kind's body does ---

        /// <summary>The body for a move with no deep look of its own (the plain kinds, the Specials).</summary>
        void BodyFor(string id, bool special, int n, bool big, MoveLook look)
        {
            int s = Sz(n);
            if (special)
            {
                // the biggest of all: deepest in, furthest, highest, held longest
                float lead = look?.Lead ?? 0;
                if (ranged) Throw(Mathf.Max(.06f, lead), .34f, .74f, .45f, 3, 70, 24, 13, .1f);
                else Swing(.43f, 0, .055f, .32f, .74f, .48f, 3, 68, 30, 13, .1f);
                return;
            }
            switch (id)
            {
                case "guard":
                    // a shove behind the sword, then braced while the Aegis sheet is up
                    Swing(.3f, 0, .045f, .12f, .64f, .3f, 1 + s, 10 + 6 * s, 3, 6 + 2 * s, .04f + .015f * s);
                    At(gesture, .17f, () => Brace(.32f + .1f * s, .04f + .015f * s));
                    break;
                case "shout":
                {
                    // gathers down, then rises up off the ground with the arms thrown out: chest up, a hop, a landing
                    int g = Cast(.33f, .1f, .06f, .3f + .08f * s, .62f, .32f, 0, 0, 0, 0, .05f);
                    At(g, .1f, () =>
                    {
                        bodyHop.Set(.09f, 14 + 6 * s, .22f, 0);
                        bodySq.Set(.09f, -.05f, .22f, .06f, .36f, 0);
                        bodyLean.Set(.1f, -7, .5f, -3, .8f, 0);
                    });
                    break;
                }
                case "support":
                    // pushes the shield out from a gather and stays braced behind it while it is up
                    Cast(.3f, .1f, .06f, .2f, .62f, .32f, 1, 6, 8, -3, .04f);
                    if (n == 3 || f.Shield > 0) At(gesture, .3f, () => Brace(.4f, .03f));
                    break;
                case "wind":
                    // a push of air: the air has gone already, the staff swept down after it and stepped into
                    Throw(.045f, .12f + .05f * s, .6f + .03f * s, .32f, 1 + s, -(8 + 6 * s), 4 + 2 * s, 5 + 2 * s, .03f + .01f * s);
                    break;
                case "cut":
                    Cut(s);
                    break;
                case "trick":
                {
                    // a quick cut, then a hop back out of reach, a beat there, and back in
                    int g = Swing(.3f, 0, .04f, .05f, .58f, .3f, 1, 10, 4, 6, .04f);
                    At(g, .13f, () =>
                    {
                        doll.Span(doll.Length("attack"), .32f, 3);
                        bodyX.Set(.2f, -(40 + 10 * s));
                        bodyHop.Set(.1f, 24 + 4 * s, .2f, 0);
                        bodyLean.Set(.1f, -9, .26f, -2);
                        bodySq.Set(.08f, -.04f, .2f, .06f, .32f, 0);
                    });
                    At(g, .62f, () =>
                    {
                        bodyX.Set(.22f, 0);
                        bodyHop.Set(.1f, 8, .22f, 0);
                        bodyLean.Set(.22f, 0);
                    });
                    break;
                }
                case "poison":
                    // a jab: in on a hop, the point held in a moment longer
                    Swing(.28f, 0, .04f, .16f + .05f * s, .64f, .32f, 1 + s, 22 + 8 * s, 6 + 2 * s, 9 + 2 * s, .05f + .01f * s);
                    break;
                default:
                    if (ranged) Throw(.045f, .12f + .05f * s, .6f, .32f, 1 + s, 8 + 6 * s, 4 + 2 * s, 5 + 2 * s, .03f + .01f * s);
                    else Swing(.3f, 0, .045f, .1f + .05f * s, .62f, .32f, 1 + s, 16 + 10 * s, 5 + 3 * s, 7 + 2 * s, .04f + .015f * s);
                    break;
            }
        }

        /// <summary>Cut: two quick cuts, the second taken up again from the raised sword; a bigger run travels further
        /// and lands its second cut harder.</summary>
        void Cut(int s)
        {
            int id = Swing(.3f, 0, .04f, .03f, .56f, .3f, 1, 8 + 6 * s, 3 + 2 * s, 6 + s, .03f);
            At(id, .12f, () =>
            {
                doll?.Go("attack", .43f, .04f);
                bodyLean.Set(.04f, -2);
                bodySq.Set(.04f, .02f);
            });
            At(id, .16f, () =>
            {
                doll?.Span(doll.ImpactOf("attack"), .04f, 2, true);
                bodyX.Set(.04f, 18 + 10 * s);
                bodyHop.Set(.02f, 5 + 2 * s, .04f, 0);
                bodyLean.Set(.04f, 8 + 2 * s);
                bodySq.Set(.025f, -.03f, .05f, .05f + .015f * s);
            });
            Ghosts(id, .16f, .04f, 2);
            At(id, .2f, () =>
            {
                doll?.Span(.62f + .03f * s, .12f + .05f * s, 1);
                bodySq.Set(.1f, 0);
            });
            At(id, .32f + .05f * s, () =>
            {
                doll?.Span(doll.Length("attack"), .32f, 3);
                bodyX.Set(.18f, 0);
                bodyHop.Set(.08f, 5, .18f, 0);
                bodyLean.Set(.2f, 0);
            });
        }

        /// <summary>The weapon's own swing: from its wind-up when it was drawn in time, else straight in; a dagger's
        /// second strike is taken up again from the raised blade.</summary>
        void OwnSwing()
        {
            bool wound = preId == gesture;
            preId = -1;
            if (darts) { DartsHero(wound); return; }
            if (f.Kit.Ranger) { doll?.DrawBow(); Throw(.12f,.1f,.42f,.25f,0,9,0,2,.02f,wound); return; }
            if (ranged) Throw(.04f, .12f, .6f, .3f, 1, 8, 4, 4, .03f, wound);
            else if (maul) MaulSwing(wound);
            else Swing(.3f, 0, .04f, .1f, .62f, .3f, 2, 14, 4, 7, .04f, wound);
            if (f.Kit.Strikes > 1 && !ranged) Cut2(gesture, .13f);
        }

        void Cut2(int id, float at)
        {
            At(id, at - .045f, () => { doll?.Go("attack", .43f, .035f); bodyLean.Set(.035f, -2); });
            At(id, at, () =>
            {
                doll?.Span(doll.ImpactOf("attack"), .035f, 2, true);
                bodyX.Set(.035f, 20);
                bodyLean.Set(.035f, 8);
                bodySq.Set(.02f, -.02f, .045f, .04f);
            });
            Ghosts(id, at, .035f, 1);
            At(id, at + .035f, () => doll?.Span(.62f, .1f, 1));
            At(id, at + .14f, () =>
            {
                doll?.Span(doll.Length("attack"), .3f, 3);
                bodyX.Set(.16f, 0);
                bodyHop.Set(.08f, 5, .16f, 0);
                bodyLean.Set(.2f, 0);
                bodySq.Set(.1f, 0);
            });
        }

        /// <summary>Knocked back by a monster's blow (with the hit move's own recoil): back on his heels and in again.</summary>
        void Knocked(bool crit)
        {
            braceId = preId = -1;
            float k = crit ? 1.5f : 1;
            bodyX.Set(.06f, -16 * k, .42f, 0);
            bodyHop.Set(.05f, 3 * k, .14f, 0);
            bodyLean.Set(.06f, -6 * k, .4f, 0);
            bodySq.Set(.05f, .04f * k, .25f, 0);
        }

        /// <summary>The fight won: the weapon raised overhead (the attack's own raise) on a little hop, and held.</summary>
        void Victory()
        {
            int id = BodyStart();
            if (doll == null) return;
            doll.Go("attack", 0, .1f);
            doll.Span(doll.ImpactOf("attack") > 0 ? .1f : 0, .32f, 1, false, true);
            bodyX.Set(.3f, 0);
            bodyHop.Set(.14f, 16, .3f, 0);
            bodySq.Set(.12f, -.04f, .3f, .05f, .45f, 0);
            bodyLean.Set(.2f, -4);
        }
    }
}
