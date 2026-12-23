using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;

namespace Drakepg
{
    public sealed partial class MaskClimbScreen
    {
        // Closed-form damped spring. Offset and speed survive a second hit mid-recovery.
        internal struct Spring
        {
            public float Offset, Speed;
            public float Step(float dt,float target,float frequency,float damping)
            {
                // Only forward: a step back would blow it up for good.
                if (!(dt > 0)) return Offset;
                float delta = Offset-target;
                float decay = frequency*damping;
                float omega = frequency*Mathf.Sqrt(1-damping*damping);
                float fade = Mathf.Exp(-decay*dt);
                float a = fade*Mathf.Cos(omega*dt);
                float b = fade*Mathf.Sin(omega*dt)/omega;
                Offset = target + a*delta + b*(Speed+decay*delta);
                Speed = a*Speed - b*(decay*Speed+frequency*frequency*delta);
                return Offset;
            }
        }

        sealed class Actor
        {
            public Figure Fig;
            public VisualElement Meter, Life;
            public Label Status;
            /// <summary>The strip of dark card under NOW! and the sign (the paper places).</summary>
            public ClimbStrip StatusCard;
            /// <summary>The joined blocks that stop it (a shield bearer, a charge on its way), and whether the sign is up.</summary>
            public ClimbNeed Need;
            public bool Marked;
            public Transform Shadow;
            // Its own shape laid on the floor (MaskClimbPlace.cs).
            public SpriteRenderer Shade;
            public float PreviousX, Hurt, Strike;
            public float LastHeight, LastVelocity;
            public int LastImpact;
            public Color Tint;
            public Spring Turn, Weight, Crouch;
            public float Hop;
            // How much of it has come out of the dark (the view from above), and of its own first moment on the road.
            public float Shown = 1, In;
            // Its marks show: 0 not set yet, 1 yes, -1 no.
            public int Told;
            // Its size in this view, before what the distance takes off.
            public float Size = 1;
            // Its bar shows (once it is hurt): 0 not set yet, 1 yes, -1 no.
            public int BarOn;
            // 0 to 1: how much it rocks while it stands waiting (never a statue in the queue).
            public float Idle;
            public int LastStride;
            public bool Charging;
            // The way it faces now (0: not set yet, so a switched view turns it).
            public int Facing;
            // The look pass: the white flash, the block meter's spot over its head, and whether a burn hit it last.
            public float Flash, MeterX, MeterY;
            // The bar's own height over the monster, and how far StackBars lifts it to clear the others (eased, no jump).
            public float BarY, BarLift, Slot;
            // Whose bar gets the room (2 the next to strike, 1 at the masks or a danger, 0 the crowd), and how much of it shows.
            public int First;
            public float BarSeen = 1;
            // A charger's own mark (MaskClimbCharge.cs) and how far it has grown out of its feet.
            public ChargeMark Charge;
            public float MarkGrow;
            public bool Flashing, Burned;
            // When a leaping shot last whitened it (MaskClimbJumps.cs).
            public float HopFlash = -1;
            /// <summary>The way the last blow went on the screen (a small one flies off that way, MaskClimbFling.cs).</summary>
            public Vector2 Blow;
            // Thorn, Storm and Frost marks (MaskClimbNew.cs), and what the status words last said.
            public Marks Mark;
            public int StatusKey = -1;
            // The status chips beside the bar (MaskClimbChips.cs).
            public Chips Chip;
            public readonly List<Material> Kept = new List<Material>();
            // Armour (depth 2 and deeper): the Shell ward's two plates round the body while it holds (MaskClimbFour.cs).
            public Transform Armour;
            public SpriteRenderer[] ArmourParts;
            /// <summary>In the paper places: two pleated shields of card.</summary>
            public CutPiece[] Shields;
            public float ArmourPulse;
            // The mask whose blow it took last (Crushed: none's), so it goes that mask's way (MaskClimbFalls.cs).
            public int Struck = Crushed;
        }
        const float Ground = BlockStage.Ground;
        const float Zoom = 1280 / Edge, HeroX = 112;
        readonly Dictionary<Foe, Actor> actors = new Dictionary<Foe, Actor>();
        struct Bolt
        {
            public Transform Art;
            public Vector2 Muzzle;
            public float Distance, Arch;
            // The other views: the shot runs from monster to monster in the order the rules strike them.
            public Foe Next;
            public Vector2 FromAt;
            public float FromX, FromFloor, LastX;
            public Spot Way;
            public bool Started;
            public ShotLook Look;
        }
        readonly Dictionary<Shot, Bolt> bolts = new Dictionary<Shot, Bolt>();
        readonly List<Shot> expired = new List<Shot>();
        readonly List<DamageNumber> numbers = new List<DamageNumber>();
        // No hero in the fight (2026-12-21: "Character is still serving no purpose ... Only the masks"): the masks stand in a
        // row where he stood. True once the stage is built.
        bool staged;
        Color light;
        int collisions;
        bool perfectChain;
        string smashCall;
        VisualElement bars;
        ClimbBox sight;

        void MakeStage()
        {
            // Pull back along the ground line. Keep the painted room and the controls at their original size.
            // Built as the side view; ApplyView then moves it all to the view chosen this session.
            view = ViewFor(0);
            float cx = Edge*.5f, cy = Ground - (Ground-360)/Zoom;
            GameRoot.I.View(cx,cy,Zoom,0);
            PrepareArt();
            var room = new GameObject("Climb backdrop").transform;
            room.SetParent(World,false);
            light = DarkStage(room, Run.Tier, Run.Floor);
            room.localScale = Vector3.one/Zoom;
            room.position = Design.World(cx,cy);
            backdrop = room;
            Ledge(World);
            bars = Ui.Rect(Root,0,0,1280,720,Color.clear);
            sight = new ClimbBox(bars,0,0,150,150,75);
            foreach (int side in new[] {-1,1})
                Ui.Rect(sight,75+side*75-12,72,24,6,Brass,3);
            MakeMasks();
            MakePaper();
            staged = true;
            ApplyView();
            Paint(0);
        }

        static Transform Piece(Transform parent,string key,long tint,float x,float y,float sx,float sy,int order)
        {
            var tr = new GameObject(key).transform;
            tr.SetParent(parent,false);
            var sr = tr.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Fx.BlockArt(key);
            sr.color = Design.Hex(tint);
            sr.sortingOrder = Fx.OrderFx+order;
            tr.localPosition = new Vector3(x,y,0)/Design.PixelsPerUnit;
            tr.localScale = new Vector3(sx,sy,1);
            return tr;
        }

        // Answers seen since the last gold piece: each sounds a step higher.
        int answered;

        void Cast(int kind,int size)
        {
            // The mask of the group throws it: it hops toward the monster the shot goes for.
            FireMask(kind,size,CastTarget());
            // Bigger groups sound lower and heavier.
            var (first,group) = CastSounds(kind);
            Sfx.Play(first,1.06f-.07f*size);
            if (size>=2) Sfx.Play(group,1.1f-.08f*size);
            if (place != null && cuts != null) PaperCast(kind,size);
            else if (size==3)
            {
                var at = MaskAt(kind);
                RingAt(at.x,at.y,Tints[kind],1.3f,.85f);
                MaskGhost(kind);
            }
            if (Run.CallsTeam(kind,size))
            {
                // The others lean in at once; each strikes in its turn (Effect.Answer).
                answered = 0;
                foreach (int k in Run.Worn) if (masks[k] != null && Run.Answers(k,kind)) masks[k].Ready = 1;
            }
        }

        void Paint(float dt)
        {
            if (artJob != null) FinishArt();
            GiveSpots();
            view.Step(dt);
            StepThings(dt);
            // Mask events (Stone's mend, Shell's ward) have no monster.
            bool logging = ClimbFrameLog.Running;
            foreach (var ev in Run.Events)
                if (logging) ClimbFrameLog.Saw(ev.effect);
            foreach (var ev in Run.Events)
                if (ev.effect >= Effect.Leave) ReactThing(ev.effect,ev.foe,ev.amount);
                else if (ev.effect >= Effect.Split) ReactJump(ev.effect,ev.foe,ev.amount);
                else if (ev.effect >= Effect.Link) ReactRow(ev.effect,ev.amount,ev.foe);
                else if (ev.effect >= Effect.Cue) ReactBoss(ev.effect,ev.foe,ev.amount);
                else if (ev.foe == null) ReactMask(ev.effect,ev.amount);
                else
                {
                    hitSmall = ev.foe.Small;
                    React(ev.effect,ev.foe,ev.amount);
                    hitSmall = false;
                }
            Run.Events.Clear();
            bool steered = Steered;
            foreach (var number in numbers)
                if (number.Active)
                {
                    if (steered) { number.X = HudX(number.At.x); number.Y = HudY(number.At.y); }
                    number.Step(dt);
                }
            var lead = Run.Aloft;
            Show(sight,false);
            if (!(lead?.Airborne==true && !lead.Aimed && lead.Flight<=1-lead.CrestStart)) { HideBrush(sightBrush); DropSight(ref crestSight); }
            // Spread construction over the entrance while the back ranks are still offscreen.
            bool built=false;
            float arrival=Mathf.Clamp01(Run.Break/Entrance);
            float slide=arrival>0 && Run.Pack.Count>0 ? arrival*arrival*(Edge+150-Run.Pack[0].X) : 0;
            strikerShown=Run.Striker;
            fightersShown=0;
            foreach (var e in Run.Pack)
                if (e.Hp>0 && e.Place>=0 && !e.Rushing && e.X<=Front+e.Place*PlaceGap+1) fightersShown++;
            foreach (var e in Run.Pack)
            {
                float x=e.X+slide;
                if (!actors.TryGetValue(e,out var actor))
                {
                    // One new figure a frame while it is still past the right edge, so a wave is never built in one frame.
                    if (built && x>Edge+40) continue;
                    actors[e]=actor=SpawnActor(e);
                    built=true;
                }
                else if (dt<=0) continue;
                Pose(e,actor,dt,arrival,x);
            }
            StackBars(dt);
            StepMasks(dt);
            BossStep(dt);
            bool fighting = Run.State == Phase.Fighting;
            foreach (var s in Run.Shots)
            {
                if (!fighting || s.Wait>0) continue;
                if (!bolts.TryGetValue(s,out var bolt))
                {
                    bolt.Art=Projectile(s,out bolt.Look);
                    if (!SideView)
                    {
                        if (s.Caster!=null) FireMask(Dead,0);
                        bolt.Muzzle=MuzzleOf(s.Caster!=null ? Dead : s.Kind,s.Aim ?? s.Only ?? Run.Attacker);
                    }
                    else if (s.Caster!=null)
                    {
                        // A soul shot: the Necromancer mask throws it in a low arc.
                        FireMask(Dead,0);
                        bolt.Muzzle=MuzzleOf(Dead);
                        bolt.Distance=Mathf.Max(Front,Run.Attacker?.X ?? Front)-s.From;
                        bolt.Arch=.065f*Mathf.Min(440,bolt.Distance);
                    }
                    else bolt.Muzzle=MuzzleOf(s.Kind);
                    bolts[s]=bolt;
                }
                // It flew through a fire, a hedge, a cloud, the ice: it carries that along from there (MaskClimbThings.cs).
                if (s.Passed!=null && bolt.Look!=null && bolt.Look.Paper && bolt.Look.Carried!=s.Passed) Carry(s,bolt.Look);
                // From its first hit on it leaps from one to the next, in every view (MaskClimbJumps.cs).
                if (s.Jumping)
                {
                    Placed(bolt,FlyJump(s,bolt));
                    continue;
                }
                if (!SideView)
                {
                    float floor=FlyThreaded(s,ref bolt);
                    bolts[s]=bolt;
                    Placed(bolt,floor);
                    continue;
                }
                if (bolt.Distance>0)
                {
                    FlySoulShot(s,bolt);
                    Placed(bolt,Ground);
                    continue;
                }
                var t=bolt.Art;
                float range = s.Aim != null ? s.Aim.X-s.From : Lit+40-s.From;
                float u = (s.X-s.From)/range;
                float arc = s.Kind==Bow ? 25 : 48;
                float rise = -49;
                if (s.Aim != null)
                {
                    var targetActor=actors[s.Aim];
                    rise=s.Aim.Height+targetActor.Hop+targetActor.Fig.TopY*.5f*(1-targetActor.Crouch.Offset)-118-SpotOf(s.Aim).Offset;
                    arc=7;
                }
                float y = Ground-118-rise*u-Mathf.Sin(u*Mathf.PI)*arc;
                float slope = (arc*Mathf.PI*Mathf.Cos(u*Mathf.PI)+rise)/range;
                if (s.Skip != null)
                {
                    // Skim the floor under the lifted target, then level out into the back row.
                    float down = Mathf.Max(80,s.Skip.X-s.From);
                    float low = Mathf.Min(1,(s.X-s.From)/down);
                    float up = Mathf.Clamp01((s.X-s.Skip.X)/235);
                    y = Ground-118 + 91*low - 52*up;
                    slope = low<1 ? -91/down : up<1 ? 52/235f : 0;
                }
                // Leave the shot's own mask, then ease onto the rules' line well before the first possible hit
                // (an aimed shot has only its short flight, so it blends over most of it).
                float blend = s.Aim != null ? Mathf.Min(140,(s.Aim.X-s.From)*.8f) : 140;
                float along = Mathf.Clamp01((s.X-s.From)/blend);
                float w = 1-along*along*(3-2*along), dw = along<1 ? -6*along*(1-along)/blend : 0;
                float offX = bolt.Muzzle.x-s.From, offY = bolt.Muzzle.y-(Ground-118);
                float dyDesign = -slope+offY*dw, dxDesign = 1+offX*dw;
                t.position = Design.World(s.X+offX*w,y+offY*w);
                t.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-dyDesign,dxDesign)*Mathf.Rad2Deg);
                Placed(bolt,Ground);
            }
            foreach (var p in bolts) if (!fighting || !Run.Shots.Contains(p.Key)) expired.Add(p.Key);
            foreach (var s in expired) { RetireHop(s); Retire(s,bolts[s]); bolts.Remove(s); }
            expired.Clear();
            if (hanging>0)
            {
                bool any=false;
                foreach (var p in bolts) if (p.Value.Look!=null && p.Value.Look.Hang>=0 && !p.Key.Jumping) { any=true; break; }
                if (!any) hanging=0;
            }
            StepHops(dt);
        }

        static void FlySoulShot(Shot s,Bolt bolt)
        {
            // Start at the Necromancer mask. Match the rules position by the first possible hit.
            float delta=s.X-s.From;
            float dx=bolt.Muzzle.x-s.From;
            float span=Front-s.From;
            float x=s.X+dx*Mathf.Max(0,1-delta/span);
            float speed=delta<span ? 1-dx/span : 1;
            // Shallow and high arcs ease into level flight when a shot pierces its first target.
            const float line=Ground-74;
            float u=Mathf.Clamp01(delta/bolt.Distance), v=1-u;
            float arch=bolt.Arch*6.75f; // u * (1-u)^2 peaks at 4/27.
            float lift=line-bolt.Muzzle.y+arch*u;
            float y=line-lift*v*v;
            float slope=v*(arch*v-2*lift)/(bolt.Distance*speed);
            bolt.Art.localScale=Vector3.one*Mathf.Lerp(.29f,.74f,delta/94);
            bolt.Art.position=Design.World(x,y);
            bolt.Art.localRotation=Quaternion.Euler(0,0,Mathf.Atan(slope)*Mathf.Rad2Deg);
        }

        /// <summary>
        /// The other views: a shot leaves its mask and runs to the next monster the rules will strike, then on from there
        /// to the next, so a pierce visibly passes through every monster it hits whatever their angle. Returns the floor
        /// under it (for its light on the floor).
        /// </summary>
        float FlyThreaded(Shot s,ref Bolt bolt)
        {
            var t=bolt.Art;
            if (!bolt.Started)
            {
                bolt.Started=true;
                bolt.FromAt=bolt.Muzzle;
                bolt.FromX=bolt.LastX=s.From;
                bolt.FromFloor=view.MaskFloor(Mathf.Max(0,SlotOf(s.Caster!=null ? Dead : s.Kind)));
                bolt.Way=SpotOf(s.Aim ?? s.Only ?? Run.Attacker);
            }
            Vector2 to;
            float toX, toFloor, arc;
            if (s.Aim!=null)
            {
                var feet=FeetOf(s.Aim);
                float body=s.Aim.Height+(actors.TryGetValue(s.Aim,out var aa) ? aa.Hop+aa.Fig.TopY*.5f*(1-aa.Crouch.Offset) : 90);
                to=feet-new Vector2(0,body);
                toX=s.Aim.X;
                toFloor=feet.y;
                arc=7;
            }
            else
            {
                var next=NextAhead(s);
                if (next!=bolt.Next)
                {
                    // Passed one (or a nearer one walked in): go on from where the shot is now.
                    if (bolt.Next!=null || bolt.LastX>s.From)
                    {
                        bolt.FromAt=Design.FromWorld(t.position);
                        bolt.FromX=bolt.LastX;
                        bolt.FromFloor=bolt.FromAt.y+view.High;
                    }
                    if (bolt.Next!=null) bolt.Way=SpotOf(bolt.Next);
                    bolt.Next=next;
                }
                if (next!=null)
                {
                    var feet=FeetOf(next);
                    float body=LiftOf(next)+(actors.TryGetValue(next,out var na) ? na.Fig.TopY*.52f : 100);
                    to=feet-new Vector2(0,body);
                    toX=next.X;
                    toFloor=feet.y;
                }
                else if (Run.Leaps && s.Only==null)
                {
                    // Nobody in the light: to its end, where it waits for the first one.
                    to=HangSpot(s,bolt.Look,out toFloor);
                    toX=HangAt;
                }
                else
                {
                    // Nobody left ahead: on out the way it was going.
                    toX=bolt.FromX+500;
                    var way=view.Out(Mathf.Max(Front,bolt.FromX),bolt.Way);
                    to=bolt.FromAt+way*500*.75f;
                    toFloor=to.y+view.High;
                }
                arc=(s.Kind==Bow ? 16 : 28)*Mathf.Clamp01(Vector2.Distance(bolt.FromAt,to)/400);
            }
            bolt.LastX=s.X;
            float u=Mathf.Clamp01((s.X-bolt.FromX)/Mathf.Max(1,toX-bolt.FromX));
            var d=to-bolt.FromAt;
            var p=bolt.FromAt+d*u-new Vector2(0,Mathf.Sin(u*Mathf.PI)*arc);
            var dir=d-new Vector2(0,Mathf.PI*Mathf.Cos(u*Mathf.PI)*arc);
            t.position=Design.World(p.x,p.y);
            if (dir.sqrMagnitude>1e-4f) t.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-dir.y,dir.x)*Mathf.Rad2Deg);
            if (s.Caster!=null) t.localScale=Vector3.one*Mathf.Lerp(.29f,.74f,(s.X-s.From)/94);
            return Mathf.Lerp(bolt.FromFloor,toFloor,u);
        }

        /// <summary>The nearest monster ahead of an unaimed shot that the rules would strike.</summary>
        Foe NextAhead(Shot s)
        {
            // A helper's shot flies straight to its own.
            if (s.Only!=null) return s.Only.Hp>0 && !s.Struck.Contains(s.Only.Id) ? s.Only : null;
            Foe best=null;
            foreach (var e in Run.Pack)
            {
                if (e.X<=s.X || !Run.Meets(s,e) || s.Struck.Contains(e.Id)) continue;
                if (best==null || e.X<best.X) best=e;
            }
            return best;
        }

        static MonsterDef Monster(int source) => Db.Monster(Tower.FloorDef(source).MonsterId);

        // The monsters drawn for the paper look (ink and watercolour, `mon_climb_<id>`, scripts/climb_art.py): climbs 1 to
        // PaintedTiers draw them in place of the game's stickers; a later climb, and any monster without one, keeps its own.
        const int PaintedTiers = 3;
        static readonly Dictionary<(MonsterDef, int), Look> climbLooks = new Dictionary<(MonsterDef, int), Look>();

        /// <summary>
        /// The climb's hero (the fight and the masks room): today's figure in the pictures painted for the paper look
        /// (`char_hero_ink_<outfit>` with its ready stance, `wpn_ink_<weapon>`, scripts/climb_art.py: edits on the same
        /// canvas, so the hands, feet and grip are where they were) when they are in the game; else BlockStage.Hero (the
        /// paper doll where it is baked, else today's figure). The painted pictures win over the doll here.
        /// </summary>
        internal static (Figure fig, DollHero doll) ClimbHero(Transform world, Player p, float x, Color light)
        {
            var look = p.Look;
            var bare = look?.Bare != null && look.Bare.Count > 0 ? look.Bare[0] : null;
            var weapon = p.Weapon;
            const string hero = "char_hero_";
            if (bare?.Art != null && bare.Art.StartsWith(hero) && weapon?.Art != null && weapon.Art.StartsWith("wpn_"))
            {
                string art = "char_hero_ink_" + bare.Art.Substring(hero.Length), held = "wpn_ink_" + weapon.Art.Substring(4);
                string ready = Db.ReadyPose(weapon);
                if (Art.Has(art) && Art.Has(held) && (ready == null || Art.Has(art + "_" + ready)))
                {
                    var ink = look.Clone();
                    ink.Art = new List<string> { art };
                    ink.Bare = new List<BareLook> { new BareLook { Art = art, Hands = bare.Hands, Poses = bare.Poses } };
                    // A copy of the weapon with the painted picture (ItemDef has no Clone of its own).
                    var copy = (ItemDef)typeof(object).GetMethod("MemberwiseClone",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(weapon, null);
                    copy.Art = held;
                    var fig = Figure.Create(world, x, BlockStage.Ground, ink, 1, copy);
                    fig.EnableBend();
                    fig.SetLight(light);
                    return (fig, null);
                }
            }
            return BlockStage.Hero(world, p, x, light);
        }

        Look LookOf(MonsterDef def)
        {
            if (Run.Tier < 1 || Run.Tier > PaintedTiers || def == null) return def?.Look;
            if (climbLooks.TryGetValue((def, Run.Tier), out var look)) return look;
            look = def.Look;
            string key = "mon_climb_" + def.Id;
            // A climb's own picture of a monster that also walks another (climb 2's toad and wisp).
            if (Art.Has(key + "_" + Run.Tier)) key += "_" + Run.Tier;
            if (Art.Has(key))
            {
                look = def.Look.Clone();
                look.Art ??= new List<string>();
                look.Art.Insert(0, key);
            }
            return climbLooks[(def, Run.Tier)] = look;
        }

        /// <summary>The lag fixes of 2026-12-20 (warm-up at the start, pooled hit pieces). Off only for a timing probe's
        /// "before" run.</summary>
        public static bool WarmUp = true;

        /// <summary>
        /// What a climb would otherwise make the first time it is seen mid-fight, made once while the screen opens: every
        /// monster this climb can send (its picture loaded, its paper rig cut and painted, drawn once with its edge at an
        /// alpha nobody sees, so its shaders are ready), and the masks' payoff pictures finished.
        /// </summary>
        /// <summary>How long the last Warm took, in ms (for the timing probe).</summary>
        public static double WarmMs;

        void Warm()
        {
            if (!WarmUp) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            WarmBody();
            WarmMs = watch.Elapsed.TotalMilliseconds;
        }

        void WarmBody()
        {
            int t = Run.Tier;
            // Every room this climb stands in, darkened now: the darkening reads the picture back from the graphics card,
            // which cost a frame of about 17 ms when the cards came up before the fen (2026-12-21).
            for (int floor = 1; floor <= Last; floor++)
            {
                // A paper place has no room picture.
                if (PlaceOf(t,floor) != null) continue;
                var key = Art.Pick(Tower.FlightOf(SpireOf(t,floor)).Background);
                if (key != null) Darken(Art.Get(key));
            }
            int lo = t > 0 ? (t-1)*10+1 : 1, hi = t > 0 ? t*10 : 16;
            var seen = new HashSet<MonsterDef>();
            var made = new List<Figure>();
            for (int s = lo; s <= hi && s <= Tower.LastFloor; s++)
            {
                var def = Monster(s);
                if (def == null || !seen.Add(def)) continue;
                var f = Figure.Create(World,view.Centre.x,view.Centre.y,LookOf(def),-1);
                f.SetLight(light);
                f.SetAlpha(.004f);
                // SetAlpha leaves the shadow: hide it, or ten shadows stack at the centre.
                foreach (var r in f.Renderers) if (r != null && r.name == "shadow") r.enabled = false;
                TraceEdge(f);
                made.Add(f);
            }
            Anim.After(.3f,() =>
            {
                ClimbFrameLog.First("warm-cleanup");
                foreach (var f in made)
                {
                    if (f == null) continue;
                    DropEdge(f);
                    Object.Destroy(f.gameObject);
                }
            });
            // The payoff pictures (each mask's ghost, the sigil) are drawn on a worker from the Masks room on; turn them all
            // into textures now instead of one a frame in the first second of the fight.
            PrepareArt();
            if (artJob != null && artJob.Wait(5000))
                for (int i = 0; i <= Kinds && artJob != null; i++) FinishArt();
            // The cut-paper pieces of the shots and payoffs: from the baked pack, never painted mid-fight (a first Thorn
            // triple painted its pieces for 3 s).
            WarmPieces(SlotOf(Bow) >= 0);
            WarmCuts();
            // The painted shots of the masks worn, and the places this climb still comes to.
            foreach (int k in Run.Worn) ShotArt(k);
            if (!PaperLook) PreloadPlaces(Run.Tier);
            // The row's ten faces and paper pieces, drawn once unseen, so a mask's first block never loads a picture.
            WarmFaces();
            // The status chips' glyphs and the brush rings.
            WarmChips();
            // The boss's move: its marks and its sound.
            WarmBoss();
            WarmSmall(made);
            // Every synth sound still unrendered from boot (one a frame there), so a fight entered within a few seconds of
            // boot never renders one on its first play mid-fight. Kept as a safeguard: it was not the cause of the 52 ms
            // frame early in the build's frame log (that frame stayed with all 201 clips made here, 2026-12-21).
            WarmSounds = Sfx.WarmUpNow();
        }

        /// <summary>For the frame log: how many sound clips the last Warm rendered (0 when boot had warmed them all).</summary>
        public static int WarmSounds;

        static readonly string[] ClimbPieces = { "crescent", "crescent_core", "crescent_rim", "leaf", "lens", "ray", "ray_rim",
            "scrap0", "scrap1", "scrap2", "shard", "spike", "spikes", "spikes_rim", "star4", "zap", "zap_rim" };

        static void WarmPieces(bool arrow)
        {
            Fx.LoadBlockPieces();
            foreach (var key in ClimbPieces) Fx.BlockArt(key);
            // The one piece not in the baked pack, painted here only when the Ranger is worn.
            if (arrow) Fx.BlockArt("ranger_arrow");
        }

        /// <summary>Start drawing the climb's payoff pictures and load its pieces before the climb opens (the Masks room
        /// calls it).</summary>
        public static void PreparePictures()
        {
            PrepareArt();
            if (WarmUp) Fx.LoadBlockPieces();
        }

        Actor SpawnActor(Foe e)
        {
            if (e.Small) return SpawnSmall(e);
            var f = Figure.Create(World,e.X,Ground,LookOf(Monster(e.Source)),-1);
            if (ClimbFrameLog.Running) ClimbFrameLog.First("spawn:"+e.Source);
            f.SetLight(light);
            // A boss and a mid boss carry a gold-edged bar.
            var bar = Ui.Rect(bars,0,0,94,PaperLook ? 12 : 10,PaperLook ? Ink : Design.Hex(0x0a0d13),PaperLook ? 5 : 2,e.Boss || e.Elite ? 2 : 1,e.Boss || e.Elite ? Brass : PaperLook ? Cream : Design.Hex(0x05070b,.9f));
            var shadow = f.ArtRoot.Find("shadow");
            if (shadow != null)
            {
                shadow.SetParent(f.transform,false);
                // A grounded contact shadow on the dark ledge.
                var shade = shadow.GetComponent<SpriteRenderer>();
                if (shade != null) shade.color = new Color(0,0,0,.72f);
            }
            var made = new Actor { Fig=f, Meter=bar, Shadow=shadow, PreviousX=e.X,
                Life=Ui.Rect(bar,2,2,88,PaperLook ? 6 : 4,Design.Hex(PaperLook ? 0xf3795e : 0xe8593c),PaperLook ? 3 : 1),
                Status=Ui.Text(bar,46,-19,"",19,Cream,true,.5f,.5f,130,true,TextAnchor.MiddleCenter) };
            made.StatusCard = new ClimbStrip(bar) { Slant = 5 };
            Ui.Place(made.StatusCard,4,-32);
            Ui.Size(made.StatusCard,86,26);
            made.StatusCard.SendToBack();
            Show(made.StatusCard,false);
            made.Chip = MakeChips(bar);
            SizeActor(e,made);
            PaperShadow(made);
            // Built with the monster, so its first frame on stage already wears it.
            if (e.Armored) MakeArmour(made);
            return made;
        }

        /// <summary>How big a monster is drawn in this view.</summary>
        void SizeActor(Foe e,Actor a)
        {
            var f = a.Fig;
            if (f == null) return;
            float height = e.Small ? SmallTall(e.Source) : e.Boss ? 258 : e.Elite ? 222 : Mathf.Min(187,110*e.Mass + f.DrawnHeight*.09f);
            float own = (float)f.Look.Scale;
            a.Size = view.Body(e)*Mathf.Min(height/(f.DrawnHeight*own),(e.Small ? height*1.3f : e.Boss?285:e.Elite?240:182)/(f.DrawnWidth*own));
            f.SetScale(a.Size*view.Near(FeetOf(e).y));
        }

        void Pose(Foe e,Actor a,float dt,float arrival,float stageX)
        {
            Figure f = a.Fig;
            a.Hurt = Mathf.Max(0,a.Hurt-dt*5);
            a.Strike = Mathf.Max(0,a.Strike-dt*3);
            float progress = e.Winding / Windup;
            if (e.Airborne)
            {
                // Ease back into the held swing as the body drops past the smash window.
                float landing=Mathf.InverseLerp(1-e.CrestStart,1,e.Flight);
                progress*=e.Aimed ? 0 : Mathf.SmoothStep(0,1,landing);
            }
            float gather = Mathf.SmoothStep(0,1,progress*1.3f);
            float leap = Mathf.Sin(a.Strike*Mathf.PI);
            float travel = Mathf.Max(0,a.PreviousX-stageX);
            float speed = dt>0 ? Mathf.Clamp01(travel/dt/95) : 0;
            // Walking in at a march (or sliding in after a rest) the steps bob higher.
            float hop = e.Small ? SmallHop(e,stageX,speed) : Mathf.Abs(Mathf.Sin(stageX*.032f + e.Id))*speed*(5+(e.Enter>0 ? 1 : arrival)*10);
            // Every point of the monster is a lane distance on its own path; heights go straight up the screen.
            var spot = SpotOf(e);
            Vector2 At(float lane) => view.Feet(lane,spot);
            var here = At(e.X);
            float feet = here.y;
            // Pull back, then cross the last gap in the final part of the readable wind-up.
            float drive = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1,progress));
            float dip=0;
            if (e.Rushing || a.Crouch.Offset!=0 || a.Crouch.Speed!=0)
            {
                float load=0;
                if (e.Rushing && Run.Break<=0)
                {
                    float stride=e.Stride;
                    drive=Mathf.SmoothStep(0,1,stride*4);
                    float wind=Mathf.Clamp01(progress*e.RushDuration/(e.RushDuration-RushTravel));
                    gather=Mathf.SmoothStep(0,1,wind)*(1-drive);
                    // Lower the head as the legs take the weight, then spring clear.
                    load=.16f*gather + drive*(e.Aimed ? .14f : .03f);
                    if (e.Aimed) hop=Mathf.MoveTowards(a.Hop,0,dt*550);
                    else if (e.Source==11) hop+=54*Mathf.Sin(stride*Mathf.PI);
                    else if (stride>0)
                    {
                        float phase=(RushFrom-e.X)/128f;
                        int step=1+Mathf.FloorToInt(phase);
                        if (step!=a.LastStride)
                        {
                            a.LastStride=step;
                            a.Crouch.Speed+=2.1f;
                            var behind=At(e.X+46);
                            DustAt(behind.x,behind.y,2,view.DustOrder(behind.y));
                        }
                        hop=drive*8*Mathf.Abs(Mathf.Sin(Mathf.PI*phase));
                    }
                }
                dip=a.Crouch.Step(dt,load,34,.56f);
                if (!e.Rushing && Mathf.Abs(dip)<.001f && Mathf.Abs(a.Crouch.Speed)<.03f)
                { dip=0; a.Crouch=default; }
                f.ArtRoot.localScale=new Vector3(1+dip*.66f,1-dip,1);
            }
            a.Hop=e.Rushing ? hop : 0;
            if (e.Impact>0 && a.LastImpact<=0)
            {
                a.Turn.Speed += Mathf.Clamp(e.Velocity*.58f,175,680);
                a.Weight.Speed += Mathf.Min(270,e.Velocity*.24f);
                if (e.Velocity>900) RushAt(here.x,feet-e.Height,view.Out(e.X,spot).x>=0 ? 1 : -1,0xffddb4);
            }
            if (a.LastHeight>0 && e.Height<=0)
            {
                a.Turn.Speed -= Mathf.Min(420,Mathf.Abs(e.Lift)*.7f+125);
                a.Weight.Speed -= 180;
                DustAt(here.x,feet,3);
            }
            a.LastImpact=e.Impact;
            a.LastHeight=e.Height;
            a.LastVelocity=e.Velocity;
            float give = a.Weight.Step(dt,0,30,.68f);
            // The lunge and the blow were sized for the front place: from a place farther back they reach as far again.
            float reach = 1 + Mathf.Max(0,e.X-Front)/200;
            float x = stageX + gather*19 - (e.Rushing ? 0 : drive*84*reach) - leap*115*reach + give;
            var stand = At(x);
            float leapt = 0;
            if (Leaping(e)) { stand = LeapAt(e,out leapt); here = stand; feet = stand.y; hop = 0; }
            f.SetScale(a.Size*view.Near(stand.y));
            f.SetFeet(stand.x,stand.y);
            f.Order = view.FigureOrder(stand.y,e.Id);
            // Over the mask it lands on.
            if (leapt > 0) f.Order = Mathf.Max(f.Order,view.MaskOrder(0)+8);
            // From above it comes out of the dark of the gate.
            // One that is on the road as the floor opens comes up softly, never all at once.
            a.In = Mathf.Min(1,a.In+dt*3);
            float shown = view.Shown(x,spot)*a.In;
            if (shown != a.Shown) { a.Shown = shown; f.SetAlpha(shown); }
            StandCard(a,stand,shown);
            int face = view.Facing(x,spot);
            if (a.Facing!=face) { a.Facing=face; f.SetFacing(face); }
            TraceEdge(f);
            float spin = e.Airborne ? 5 + e.Lift*.039f : Mathf.Min(39,e.Velocity*.038f);
            // Carry the downhill pitch into the reversal instead of resetting it on the hit.
            if (e.Rushing) spin=-10*drive-dip*36;
            float roll = a.Turn.Step(dt,spin,28,.62f);
            // Standing in the queue (not walking, winding, flying or thrown), it rocks a little on its feet.
            bool waiting = !e.Airborne && e.Height <= 0 && !e.Rushing && e.Velocity <= 0 && !e.Pulling && gather < .02f && leap <= 0;
            a.Idle = Mathf.MoveTowards(a.Idle,waiting ? 1-speed : 0,dt*2.5f);
            float angle = roll + gather*7-leap*14 + a.Idle*2.4f*Mathf.Sin(maskClock*2.1f+e.Id*1.7f) + (e.Small ? SmallLean(e,stageX,speed) : 0);
            // A thrown body turns around its centre. Plant the feet again for the wind-up.
            float pivot = f.TopY*.48f*Mathf.Clamp01(e.Height/35);
            float rad = angle*Mathf.Deg2Rad;
            f.ArtRoot.localPosition = new Vector3(pivot*Mathf.Sin(rad),hop+e.Height+leapt+leap*12+pivot*(1-Mathf.Cos(rad)),0)
                /(Design.PixelsPerUnit*f.transform.localScale.y);
            f.ArtRoot.localRotation = Quaternion.Euler(0,0,angle);
            if (a.Shadow!=null) a.Shadow.localScale = new Vector3(
                f.DrawnWidth*.7f/64 * Mathf.Clamp(1-e.Height/230,.26f,1),26f/64,1);
            f.Monster?.Pose(dt,travel,f.TopY,gather*(1-drive),Mathf.Max(drive,leap),a.Hurt,false);
            a.PreviousX = stageX;
            if (!e.Small)
            {
                StepMarks(e,a,stand.x,stand.y);
                StepArmour(e,a,stand.x,stand.y,dt);
                StepCharge(e,a,dt);
            }
            Color tint = a.Hurt>.68f ? new Color(1.7f,1.5f,1.25f) : e.Stun>0 ? new Color(.78f,.92f,1.3f) :
                e.Chill>0 ? new Color(.86f,.96f,1.2f) : e.Burn>0 ? new Color(1.3f,.78f,.6f) :
                e.Cursed ? new Color(.86f,.77f,1.25f) : Color.white;
            // With several at the masks, the one whose swing lands next is in full colour; the others stand a shade back.
            if (fightersShown >= 2 && e != strikerShown && e.Place >= 0 && !e.Rushing && a.Hurt <= .68f)
                tint = new Color(tint.r*.74f,tint.g*.74f,tint.b*.78f);
            if (tint!=a.Tint && !a.Flashing) { a.Tint=tint; f.SetTint(tint); }
            if (e.Airborne && !e.Aimed && e.Flight <= 1-e.CrestStart && e == Run.Aloft)
            {
                // The crest sight: a brush ring round the body at the top of its flight, heavy and gold at the crest.
                float radius = e.Boss ? 106 : 75;
                float scale = radius/75 + Mathf.Abs(e.Flight-.5f)*.65f;
                var ring = PaperLook ? (e.AtCrest ? Design.Hex(0xc07a08) : Tone.Ink) : e.AtCrest ? Brass : Cream;
                var over = new Vector2(here.x,feet-e.Apex-f.TopY*.5f);
                // In the paper places a sight of card: four long teeth, pale while it rises, gold and heavy at the crest.
                if (place != null && cuts != null)
                    SightAt(ref crestSight,over,75*scale/view.Zoom,e.AtCrest ? 0xffc21a : 0x8b93a8,4,e.AtCrest ? 34 : 24,e.AtCrest ? 5 : 3,f.Order+12,45+maskClock*30);
                else PlaceBrush(sightBrush,over,150*scale/view.Zoom,ring,e.AtCrest ? 1 : .55f,e.AtCrest ? 1 : 0,f.Order+12,maskClock*30);
            }
            // The bar stands over the monster's own spot, not its lunge or its blow, so it never swings over a neighbour's;
            // StackBars lifts it clear of any other (and places the bar).
            var label=At(e.X);
            a.MeterX = HudX(label.x)-47;
            a.BarY = HudY(label.y-f.TopY-e.Height-(e.Rushing ? hop : 0))-22;
            a.MeterY = a.BarY-a.BarLift;
            // Any block fells a small one: nothing to read over it. Nor over one still in the dark: nothing reaches it there.
            if (e.Small) return;
            int told = e.Visible ? 1 : -1;
            if (a.Told != told) { a.Told = told; Show(a.Meter,told > 0); }
            // A bar tells how much is left: none while nothing is gone (2026-12-22: a crowd of full bars hid the crowd).
            int bar = e.Boss ? -1 : e.Hp < e.Full ? 1 : -1;
            if (a.BarOn != bar)
            {
                a.BarOn = bar;
                a.Life.style.visibility = bar > 0 ? Visibility.Visible : Visibility.Hidden;
                a.Meter.style.backgroundColor = bar < 0 ? Color.clear : PaperLook ? Ink : Design.Hex(0x0a0d13);
                Ui.Border(a.Meter,bar < 0 ? 0 : e.Elite ? 2 : 1,bar < 0 ? Color.clear : e.Elite ? Brass : PaperLook ? Cream : Design.Hex(0x05070b,.9f));
            }
            a.Life.style.width = 88*e.Hp/(float)e.Full;
            // The boss's health is the wide bar at the top (StepBossBar); over its head only its marks and its wind-up.
            // NOW! ends the frame the charge is turned (its group's shot on the way: Aimed) or it dies, with its mark and the row.
            bool charge = e.Rushing && !e.Aimed && Run.Break<=0 && e.Hp>0;
            StatusWords(e,a,charge);
            StepNeed(e,a);
            // Only the timing calls are words (NOW!, SMASH): on paper ink with a cream edge, on the dark stage gold.
            bool ink = PaperLook;
            a.Status.style.color = ink ? Design.Hex(0x9a4f0c) : Brass;
            a.Status.style.unityTextOutlineWidth = ink ? .32f : .26f;
            a.Status.style.unityTextOutlineColor = ink ? PaperCream : Ink;
        }

        // The one whose swing lands next and how many stand fighting at their places, for this frame's Pose.
        Foe strikerShown;
        int fightersShown;
        readonly List<Actor> stacked = new List<Actor>();
        readonly List<Actor> barOrder = new List<Actor>();
        // A bar and the swing meter under it, with a little air.
        const float BarStep = 28, FoeBarSpan = 98;
        static float Tall(Actor a) => a.Marked || a.Status.text.Length > 0 ? 30 : 0;

        /// <summary>
        /// No two bars cross (2026-12-21): a bar that would overlap one already placed rises just above it; eased, so a bar
        /// never jumps. Those at the masks are placed first, then the crowd from the lowest on the screen up; there a bar that
        /// finds no room by its own monster stays away (2026-12-22): a ladder of bars up the road said nothing about anyone.
        /// </summary>
        void StackBars(float dt)
        {
            barOrder.Clear();
            foreach (var p in actors)
            {
                var e = p.Key;
                var a = p.Value;
                if (e.Small) continue;
                a.First = e == strikerShown || a.Marked ? 2 : e.Boss || e.Elite || e.Rushing || e.Airborne || e.Place >= 0 ? 1 : 0;
                // Room is only for what there is to read.
                if (e.Hp > 0 && e.Visible && (a.BarOn > 0 || a.First > 0 || a.Chip.Shown > 0)) { barOrder.Add(a); continue; }
                // Still past the edge: its bar goes with it, off the screen (never left at the corner).
                a.Meter.style.translate = new Translate(a.MeterX,a.MeterY = a.BarY);
                a.BarLift = 0;
            }
            barOrder.Sort((u,v) => u.First != v.First ? v.First-u.First : v.BarY.CompareTo(u.BarY));
            stacked.Clear();
            foreach (var a in barOrder)
            {
                float y = a.BarY;
                for (bool moved = true; moved;)
                {
                    moved = false;
                    // (A sign or a word stands on top of its bar and keeps its own room.)
                    foreach (var o in stacked)
                        if (Mathf.Abs(o.MeterX-a.MeterX) < FoeBarSpan && y > o.Slot-Tall(o)-BarStep && y < o.Slot+BarStep+Tall(a))
                        { y = o.Slot-Tall(o)-BarStep; moved = true; }
                }
                // (2026-12-23: four stood in one place under a ladder of four bars. Only the next to strike and a marked one always
                // have theirs; the others at the masks give way from the third on.)
                bool room = a.First > 1 || a.BarY-y < BarStep*(a.First > 0 ? 2.2f : 1.2f);
                if (room) { a.Slot = y; stacked.Add(a); }
                float seen = Mathf.MoveTowards(a.BarSeen,room ? 1 : 0,dt*7);
                if (seen != a.BarSeen) a.Meter.style.opacity = a.BarSeen = seen;
                float lift = room ? a.BarY-y : 0;
                if (dt > 0) a.BarLift += (lift-a.BarLift)*Mathf.Min(1,dt*12);
                a.MeterY = a.BarY-a.BarLift;
                a.Meter.style.translate = new Translate(a.MeterX,a.MeterY);
            }
        }

        void React(Effect effect,Foe e,int amount)
        {
            actors.TryGetValue(e,out var a);
            // The floor under the monster and the way out from the hero: what debris, kicks and payoffs follow.
            var under=FloorOf(e);
            hitFloor=under.y;
            hitOut=view.Out(e.X,SpotOf(e));
            hitFoe=e;
            float x=under.x, y=hitFloor-(a?.Fig.TopY ?? 155)*.52f-LiftOf(e);
            if (effect==Effect.Reverse && a!=null) y+=a.Fig.TopY*.52f*a.Crouch.Offset-a.Hop;
            PaperHit(effect,e,x,y);
            // The shot behind the hit decides how hard it lands: a single taps, a pair thumps, a triple flashes longest and
            // kicks hardest. Nothing holds the fight (no hit stop: time never stops on a hit).
            if ((int)effect < Seen.Length) Seen[(int)effect]++;
            if (ReactNew(effect,e,amount,a,x,y)) return;
            var shot=Source(effect,e);
            int size=shot?.Size ?? 1, kind=shot?.Kind ?? Fire;
            bool ally=shot?.Caster!=null;
            switch (effect)
            {
                case Effect.Launch:
                    if(a!=null) a.Turn.Speed+=e.LaunchSpeed*.53f;
                    RingAt(x,hitFloor-10,0x8ae5de,1.3f,.33f);
                    Sfx.Play("whoosh");
                    break;
                case Effect.Reverse:
                case Effect.Smash:
                {
                    bool perfect=amount==1;
                    perfectChain=perfect;
                    FlashWhite(a,perfect ? .1f : .085f);
                    if (a!=null) a.Struck=Crushed;
                    RingAt(x,y,perfect ? 0xffe08a : 0xffd179,perfect ? 1.9f : 1.55f,1.25f);
                    SparkAt(x,y,false,true);
                    DustAt(x,hitFloor,4);
                    Shed(x,y,perfect ? 14 : 10,640,760);
                    KickAlong(perfect ? 11 : 9,perfect ? -4 : -3);
                    Sfx.Play("thud",.85f);
                    Sfx.Play(perfect ? "crit" : "hit",perfect ? 1.12f : 1);
                    collisions = 0;
                    // Where shots leap it has one word (2026-12-23, the second critic could not read three): how far it is thrown says the rest.
                    smashCall = perfect && !Run.Leaps ? "PERFECT!" : effect==Effect.Reverse ? "REVERSED" : "SMASH";
                    if (effect==Effect.Reverse) Learn(ClimbLesson.Charge);
                    Stamp(smashCall,perfect ? Design.Hex(0xffd35a) : Brass,perfect ? 84 : 68,null,.55f);
                    if (shot!=null) Payoff(shot,x,y);
                    break;
                }
                case Effect.Hurt:
                    // The mask the swing went for takes it.
                    if (a!=null) a.Strike=1;
                    HurtMask(e.LastHit,amount,e);
                    KickAlong(-8,2);
                    Sfx.Play("hit",.85f);
                    break;
                case Effect.Break:
                    BreakFx(amount);
                    break;
                case Effect.Blast:
                    if (!RoomFor(Fire,2)) { Pop(x,y,Fire,2); break; }
                    BoomAt(x,y,new long[] {0xff7538,0xffb345,0xffef99});
                    RingAt(x,y,0xffb152,1.3f,.95f);
                    Shed(x,y,8,260,620,Embers);
                    KickAlong(4,1);
                    Sfx.Play("explode",1.1f);
                    break;
                case Effect.Death:
                    if (a==null) break;
                    EndFlash(a);
                    DropMarks(a);
                    DropCharge(a);
                    DropArmour(a);
                    actors.Remove(e);
                    a.Meter.RemoveFromHierarchy();
                    // A kill lands hard, but a burn that finishes one off on its own does not stop the fight.
                    Shed(x,hitFloor-a.Fig.TopY*.45f,e.Small ? 2 : e.Raised!=null ? 5 : 8,300,640,e.Raised!=null ? Souls : null);
                    if (!e.Small) DustAt(x,hitFloor,3);
                    DropEdge(a.Fig);
                    // A cursed kill gives its soul to the Necromancer mask, which shoots it.
                    if (e.Raised!=null) SoulToMask(x,hitFloor-a.Fig.TopY*.5f);
                    var fell=FeetOf(e);
                    if (place!=null && cuts!=null && e.Small) Fling(a,e.Id,a.Blow==Vector2.zero ? hitOut : a.Blow,fell.y,a.Struck);
                    else if (place!=null && cuts!=null) PaperEnd(a,hitOut,fell.y,view.FigureOrder(fell.y,e.Id)-100,a.Struck);
                    else Knockout(a,e.Id,hitOut,fell.y,view.FigureOrder(fell.y,e.Id)-100);
                    break;
                default:
                {
                    bool bump=effect==Effect.Bump || effect==Effect.Crash;
                    bool burn=effect==Effect.Burn;
                    bool first=!burn && !ally && FirstHit(shot);
                    if (a!=null)
                    {
                        a.Burned=burn;
                        a.Struck=burn ? Fire : bump ? Crushed : ally ? Dead : kind;
                        if (!burn)
                        {
                            a.Hurt=1;
                            a.Weight.Speed+=Mathf.Min(440,200+amount*2)/e.Mass;
                            a.Turn.Speed+=190/e.Mass;
                        }
                    }
                    float stop = burn || ally ? 0 : effect==Effect.Crash ? .04f : bump ? .02f : shot==null ? .02f :
                        !first ? .012f : size>=3 ? .085f : size==2 ? .042f : .012f;
                    if (!burn) FlashWhite(a,Mathf.Max(.034f,stop));
                    if (effect==Effect.Crash)
                    {
                        collisions++;
                        if (collisions>1) StampLine($"{collisions} HITS");
                        Shed(x,y,6,420,520);
                    }
                    if (!burn)
                    {
                        // The camera is knocked along the blow, harder for bigger groups.
                        float push=ally ? 1.5f : bump ? 4 : size>=3 ? 9 : size==2 ? 5 : 2.5f;
                        KickAlong(push,ally ? 0 : bump ? 1 : -push/3);
                        if (bump) StabAt(x,y,1,e.Cursed ? 0xb7a6ff : 0xffd69b);
                        else if (place==null || cuts==null) SparkAt(x,y,e.Cursed,first && size>=2);
                        // On the paper floor the first one struck gets the mask's own mark (a pair's and a triple's is the
                        // payoff), the ones it passes through a small one.
                        else if (first && size<=1) PaperBlow(kind,x,y,1);
                        else if (!first) Raise(PaperShape.Star,x,y,ally ? 40 : 58,Ream(ally ? Dead : kind),.24f,Fx.OrderFx+2,turn:Random.Range(0,45f),thick:2.2f);
                        if (e.Burn>0 && !bump) ElementAt(x,y,"fire",.38f);
                        if (bump) RingAt(x,y,0xffdf8d,1.15f,.78f);
                        if (first && size==3) Shed(x,y,5,380,520,BitsOf(kind));
                        if (e.Small) Sfx.Once("hit",1.25f); else Sfx.Play("hit",ally ? 1.15f : 1+.09f*(size-1));
                        if (first && size==3) Sfx.Play("crit",.95f);
                    }
                    if (shot!=null && !ally && effect==Effect.Hit) Payoff(shot,x,y);
                    // The count says a leaping shot's hits; a number over each would be a cloud of them.
                    if (!Run.Leaps || bump || burn || shot==null) Damage(HudX(x),HudY(y),amount,bump,burn,size,ally,kind);
                    break;
                }
            }
        }

        // Move damage away from the contact, leaving the flash and the next target clear.
        // Keep the labels on this screen and move by translation without laying out the UI again.
        sealed class DamageNumber
        {
            public readonly Label Text;
            public float X, Y, Age, Pop;
            // Its spot on the stage, so a zooming camera keeps it on what was hit.
            public Vector2 At;
            public bool Active;

            public DamageNumber(VisualElement parent)
            {
                Text=Ui.Text(null,-80,-36,"",26,Cream,true,align:TextAnchor.MiddleCenter);
                Text.usageHints=UsageHints.DynamicTransform;
                Text.pickingMode=PickingMode.Ignore;
                Ui.Size(Text,160,72);
                Fonts.Heavy(Text);
                Text.style.unityTextOutlineWidth=.85f;
                Text.style.unityTextOutlineColor=Ink;
                parent.Add(Text);
            }

            public void Step(float dt)
            {
                Age+=dt;
                if (Age>=.78f) { Active=false; Show(Text,false); return; }
                // Bigger chains pop bigger.
                float peak=1.1f+.12f*Pop;
                float pop=Age<.07f ? Mathf.Lerp(.5f,peak,Age/.07f) : Mathf.Lerp(peak,1,(Age-.07f)/.10f);
                Text.style.scale=new Scale(Vector3.one*pop);
                Text.style.translate=new Translate(X-24*Age,Y-Age*(152-121*Age));
                Text.style.opacity=Mathf.Clamp01((.78f-Age)*4);
            }
        }

        void Damage(float x,float y,int amount,bool bump,bool burn,int size,bool ally,int kind)
        {
            // Any block fells a small one: its fall says it. Where shots leap a fight has one number, its hits (2026-12-23).
            if (hitSmall || Run.Leaps) return;
            x-=bump ? 53 : 34;
            y=Mathf.Max(view.NumberTop,y-(bump ? 32 : 16));
            DamageNumber free=null;
            foreach (var other in numbers)
            {
                if (!other.Active) free=other;
                else if (Mathf.Abs(other.X-x)<58 && Mathf.Abs(other.Y-y)<31 && other.Age<.45f)
                    y+=34;
            }
            if (free==null) { numbers.Add(free=new DamageNumber(Root)); if (ClimbFrameLog.Running) ClimbFrameLog.First("number#"+numbers.Count); }
            free.X=x;
            free.Y=Mathf.Min(504,y);
            free.At=new Vector2(view.Centre.x+(free.X-640)/view.Live,view.Centre.y+(free.Y-360)/view.Live);
            free.Age=0;
            free.Active=true;
            free.Text.text=amount.ToString();
            // One size and colour per chain: a single in cream, a pair in its mask's light colour, a triple big and
            // strong, a perfect reversal's collisions in bright gold.
            Color color;
            float font;
            if (burn) { color=Design.Hex(0xffc478); font=22; }
            else if (bump) { color=perfectChain ? Design.Hex(0xffd35a) : Brass; font=perfectChain ? 48 : 40; }
            else if (ally) { color=Design.Hex(0xd6c8ff); font=28; }
            else if (size>=3) { color=Color.Lerp(Design.Hex(Tints[kind]),Color.white,.12f); font=54; }
            else if (size==2) { color=Color.Lerp(Design.Hex(Tints[kind]),Color.white,.4f); font=43; }
            else { color=Cream; font=34; }
            free.Pop=burn || ally ? 0 : bump ? (perfectChain ? 3 : 2) : size;
            // On paper: the plain numbers (a single, a collision) in the climb's ink with a cream rim, readable on paint
            // and bare paper alike; the coloured ones (a chain's mask colour, a perfect reversal, burn, allies) keep
            // their colour inside an ink rim. Set every time: the labels are pooled.
            // On paper the plain numbers are the climb's ink with a cream rim; the coloured ones a deeper shade of
            // their colour inside an ink rim (light colours vanish on gold paint, a cream rim vanishes on cream).
            Color rim=Ink;
            if (PaperLook)
            {
                rim=Tone.Ink;
                if (burn) color=Design.Hex(0xd2501a);
                else if (bump) { color=perfectChain ? Design.Hex(0xe86c00) : Tone.Ink; if (!perfectChain) rim=PaperCream; }
                else if (ally) color=Design.Hex(0x7a5ce0);
                else if (size>=2) color=Color.Lerp(Design.Hex(Tints[kind]),Color.black,size>=3 ? .1f : .18f);
                else { color=Tone.Ink; rim=PaperCream; }
            }
            free.Text.style.unityTextOutlineColor=rim;
            free.Text.style.color=color;
            free.Text.style.fontSize=font;
            Show(free.Text,true);
        }

        void Knockout(Actor a,int id,Vector2 away,float floor,int order)
        {
            var f=a.Fig;
            if (a.Shadow!=null) a.Shadow.gameObject.SetActive(false);
            float scale=f.transform.localScale.y, unit=Design.PixelsPerUnit*scale;
            float halfH=f.TopY*.48f, halfW=f.DrawnWidth*scale*.43f;
            // Preserve the last pose, including any spring offset. The art faces left and
            // the stage measures Y downwards, so both axes flip going from local to stage.
            // `away`: the way out from the hero on the screen (side: to the right); `floor`: where its feet stood.
            int facing=f.Facing<0 ? -1 : 1;
            Vector2 start=f.Feet;
            float angle=Mathf.DeltaAngle(0,f.ArtRoot.localEulerAngles.z);
            start.x+=-facing*halfH*Mathf.Sin(angle*Mathf.Deg2Rad)+facing*unit*f.ArtRoot.localPosition.x;
            start.y-=halfH*Mathf.Cos(angle*Mathf.Deg2Rad)+unit*f.ArtRoot.localPosition.y;
            const float gravity=1850;
            float vx=84+Mathf.Min(166,a.LastVelocity*.15f);
            float vy=156+Mathf.Min(204,a.LastVelocity*.18f);
            float duration=(vy+Mathf.Sqrt(vy*vy+2*gravity*Mathf.Max(0,floor-start.y-halfH)))/gravity;
            float spin=(125+vx*.85f)*-facing;
            f.Order=order;
            Anim.Float(0,1,duration,u=>
            {
                if (f==null) return;
                float t=duration*u, turn=angle+spin*t;
                float sin=Mathf.Sin(turn*Mathf.Deg2Rad), cos=Mathf.Cos(turn*Mathf.Deg2Rad);
                float shrink=1-.31f*u*u;
                // Project the rotating body's ellipse onto the floor. A broad creature
                // landing sideways needs more clearance than a slim one.
                float extent=Mathf.Sqrt(halfH*halfH*cos*cos+halfW*halfW*sin*sin)*shrink;
                float drift=away.y*vx*t;
                float y=Mathf.Min(floor+drift-extent,start.y+drift+t*(.5f*gravity*t-vy));
                f.transform.position=Design.World(start.x+away.x*vx*t,y);
                f.ArtRoot.localPosition=new Vector3(sin,-cos,0)*(halfH/unit);
                f.ArtRoot.localRotation=Quaternion.Euler(0,0,turn);
                f.transform.localScale=new Vector3(facing*scale*shrink,scale*shrink,1);
                f.SetAlpha(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,u)));
                StandCard(a,new Vector2(start.x+away.x*vx*t,floor+drift));
            }, Ease.Linear).OnComplete(()=>
            {
                if (f!=null) Object.Destroy(f.gameObject);
                if (a.Shade!=null) Object.Destroy(a.Shade.gameObject);
            });
        }
    }
}
