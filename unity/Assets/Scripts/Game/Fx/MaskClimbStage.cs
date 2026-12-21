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
        struct Spring
        {
            public float Offset, Speed;
            public float Step(float dt,float target,float frequency,float damping)
            {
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
            public Transform Shadow;
            public float PreviousX, Hurt, Strike;
            public float LastHeight, LastVelocity;
            public int LastImpact;
            public Color Tint;
            public Spring Turn, Weight, Crouch;
            public float Hop;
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
            public bool Flashing, Burned;
            // Thorn, Storm and Frost marks (MaskClimbNew.cs), and what the status words last said.
            public Marks Mark;
            public int StatusKey = -1;
            // The status chips beside the bar (MaskClimbChips.cs).
            public Chips Chip;
            public readonly List<Material> Kept = new List<Material>();
            // Armour (depth 2 and deeper): the Shell ward's two plates round the body while it holds (MaskClimbFour.cs).
            public Transform Armour;
            public SpriteRenderer[] ArmourParts;
            public float ArmourPulse;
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
        VisualElement bars, lane, laneStroke, footMarker, tip, hotZone;
        ClimbBox sight;
        int laneState=-1;
        Transform shield;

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
            float width = Zoom*(Gate-Front);
            // The charge's lane: one brush stroke, its gold end a second stroke over it (no flat box: 2026-12-21).
            lane = Ui.Rect(bars,Zoom*Front,Ground+4,width,18,Color.clear);
            // Turned and stretched along a charge's own path in the other views, from its left end.
            lane.style.transformOrigin = new TransformOrigin(0,0);
            laneStroke = Image(lane,ClimbGlyphs.Band,-6,-5,width+12,28);
            laneStroke.style.unityBackgroundImageTintColor = Design.Hex(0x3a2412);
            float goldWidth=width*(1-Perfect)-2;
            hotZone=Image(lane,ClimbGlyphs.Band,-2,-1,goldWidth+4,20);
            hotZone.style.unityBackgroundImageTintColor = Design.Hex(0xe7a93e);
            for (int i=0;i<5;i++)
            {
                float x = width*(i+.5f)/5-8;
                foreach (int side in new[]{-1,1})
                {
                    var stroke = Ui.Rect(lane,x,5+side*2.7f,12,3,x<goldWidth ? Ink : Brass,1);
                    stroke.style.rotate = new Rotate(new Angle(side*30,AngleUnit.Degree));
                }
            }
            // Where the charger's feet are on the lane: a small brush ring round an ink dot.
            footMarker=Image(bars,ClimbGlyphs.RingBold.texture,-17,Ground-4,34);
            footMarker.style.unityBackgroundImageTintColor = Ink;
            footMarker.usageHints = UsageHints.DynamicTransform;
            tip=Image(footMarker,ClimbGlyphs.Disc,11,11,12);
            tip.style.unityBackgroundImageTintColor = Ink;
            sight = new ClimbBox(bars,0,0,150,150,75);
            foreach (int side in new[] {-1,1})
                Ui.Rect(sight,75+side*75-12,72,24,6,Brass,3);
            MakeMasks();
            shield = new GameObject("Guard").transform;
            shield.SetParent(World,false);
            // In front of the one mask the swing goes for.
            Piece(shield,"crescent_rim",0xffedc4,0,0,1.2f,1.9f,0);
            Piece(shield,"crescent",0x228d88,0,0,1.2f,1.9f,1);
            Piece(shield,"crescent_core",0x91f9fa,0,0,1.2f,1.9f,2);
            Piece(shield,"star4",0xffdda1,64,0,.75f,1.2f,3);
            shield.position = Design.World(view.MaskHome(0).x,view.MaskHome(0).y);
            shield.gameObject.SetActive(false);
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

        void Cast(int kind,int size)
        {
            // The mask of the group throws it: it hops toward the monster the shot goes for.
            FireMask(kind,size,CastTarget());
            // Bigger groups sound lower and heavier.
            var (first,group) = CastSounds(kind);
            Sfx.Play(first,1.06f-.07f*size);
            if (size>=2) Sfx.Play(group,1.1f-.08f*size);
            if (size==3)
            {
                var at = MaskAt(kind);
                Fx.Shockwave(World,at.x,at.y,Tints[kind],1.3f,.85f);
                MaskGhost(kind);
            }
        }

        void Paint(float dt)
        {
            if (artJob != null) FinishArt();
            GiveSpots();
            view.Step(dt);
            // Mask events (Stone's mend, Shell's ward) have no monster.
            bool logging = ClimbFrameLog.Running;
            foreach (var ev in Run.Events)
                if (logging) ClimbFrameLog.Saw(ev.effect);
            foreach (var ev in Run.Events)
                if (ev.effect >= Effect.Cue) ReactBoss(ev.effect,ev.foe,ev.amount);
                else if (ev.foe == null) ReactMask(ev.effect,ev.amount);
                else React(ev.effect,ev.foe,ev.amount);
            Run.Events.Clear();
            bool steered = Steered;
            foreach (var number in numbers)
                if (number.Active)
                {
                    if (steered) { number.X = HudX(number.At.x); number.Y = HudY(number.At.y); }
                    number.Step(dt);
                }
            shield.gameObject.SetActive(Run.Guard>0);
            if (Run.Guard>0)
            {
                float lift = Mathf.Clamp01((GuardTime-Run.Guard)*12);
                shield.localScale = new Vector3(.84f+.16f*lift,.35f+.65f*lift,1);
                var striker = Run.Striker;
                var (g,turn) = GuardPlace(striker,striker?.Target ?? -1);
                shield.position = Design.World(g.x,g.y);
                shield.localRotation = Quaternion.Euler(0,0,28*(lift-1)+turn);
            }
            var lead = Run.Attacker;
            Show(sight,false);
            if (!(lead?.Airborne==true && !lead.Aimed && lead.Flight<=1-lead.CrestStart)) HideBrush(sightBrush);
            // The nearest charger's lane (in a stream, others may fight at the masks meanwhile). The Thornheart backing
            // off to charge shows its lane already (the move's announcement).
            var target = Run.Charger;
            bool running = target != null && !target.Aimed;
            Show(lane,running);
            Show(footMarker,running);
            if (running)
            {
                int state=!target.InReach ? 0 : target.RushPrecision>=Perfect ? 2 : 1;
                var foot=Hud(FloorOf(target));
                footMarker.style.translate=new Translate(foot.x,foot.y-Ground);
                LayLane(target);
                if (laneState!=state)
                {
                    laneState=state;
                    // A dark stroke on paper, a brass one on the dark look; the gold end bright on either.
                    laneStroke.style.unityBackgroundImageTintColor=state==0 ? Design.Hex(PaperLook ? 0x3a2412 : 0xa8864e) : Design.Hex(0xa34b15);
                    hotZone.style.unityBackgroundImageTintColor=Design.Hex(state==0 ? 0xf2b232 : 0xffd84a);
                    tip.style.unityBackgroundImageTintColor=state==0 ? Ink : Design.Hex(state==1 ? 0xd86b14 : 0xffbc2c);
                    footMarker.style.unityBackgroundImageTintColor=state==2 ? Design.Hex(0xc07a08) : PaperLook ? Ink : Cream;
                    footMarker.style.scale=new Scale(Vector3.one*(state==2 ? 1.22f : 1));
                }
            }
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
                        bolt.Muzzle=MuzzleOf(s.Caster!=null ? Dead : s.Kind,s.Aim ?? Run.Attacker);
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
                float range = s.Aim != null ? s.Aim.X-s.From : Edge-s.From;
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
            foreach (var s in expired) { Retire(s,bolts[s]); bolts.Remove(s); }
            expired.Clear();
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
                bolt.Way=SpotOf(s.Aim ?? Run.Attacker);
            }
            Vector2 to;
            float toX, toFloor, arc;
            if (s.Aim!=null)
            {
                var feet=view.Feet(s.Aim.X,SpotOf(s.Aim));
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
                        bolt.FromFloor=bolt.FromAt.y+118;
                    }
                    if (bolt.Next!=null) bolt.Way=SpotOf(bolt.Next);
                    bolt.Next=next;
                }
                if (next!=null)
                {
                    var feet=view.Feet(next.X,SpotOf(next));
                    float body=next.Height+(actors.TryGetValue(next,out var na) ? na.Fig.TopY*.52f : 100);
                    to=feet-new Vector2(0,body);
                    toX=next.X;
                    toFloor=feet.y;
                }
                else
                {
                    // Nobody left ahead: on out the way it was going.
                    toX=bolt.FromX+500;
                    var way=view.Out(Mathf.Max(Front,bolt.FromX),bolt.Way);
                    to=bolt.FromAt+way*500*.75f;
                    toFloor=to.y+118;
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
            Foe best=null;
            foreach (var e in Run.Pack)
            {
                if (e==s.Skip || e.Hp<=0 || !e.Visible || e.Airborne || e.Aimed || e.X<=s.X || s.Struck.Contains(e.Id)) continue;
                if (best==null || e.X<best.X) best=e;
            }
            return best;
        }

        static MonsterDef Monster(int source) => Db.Monster(Tower.FloorDef(source).MonsterId);

        // The monsters drawn for the paper look (ink and watercolour, `mon_climb_<id>`, scripts/climb_art.py): climbs 1 to
        // PaintedTiers draw them in place of the game's stickers; a later climb, and any monster without one, keeps its own.
        const int PaintedTiers = 3;
        static readonly Dictionary<MonsterDef, Look> climbLooks = new Dictionary<MonsterDef, Look>();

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
            if (climbLooks.TryGetValue(def, out var look)) return look;
            look = def.Look;
            string key = "mon_climb_" + def.Id;
            if (Art.Has(key))
            {
                look = def.Look.Clone();
                look.Art ??= new List<string>();
                look.Art.Insert(0, key);
            }
            return climbLooks[def] = look;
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
            // The row's ten faces and paper pieces, drawn once unseen, so a mask's first block never loads a picture.
            WarmFaces();
            // The status chips' glyphs and the brush rings.
            WarmChips();
            // The boss's move: its marks and its sound.
            WarmBoss();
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
            var f = Figure.Create(World,e.X,Ground,LookOf(Monster(e.Source)),-1);
            if (ClimbFrameLog.Running) ClimbFrameLog.First("spawn:"+e.Source);
            f.SetLight(light);
            float height = e.Boss ? 258 : e.Elite ? 222 : Mathf.Min(187,110*e.Mass + f.DrawnHeight*.09f);
            f.SetScale(Mathf.Min(height/f.TopY,(e.Boss?285:e.Elite?240:182)/(f.DrawnWidth*Mathf.Abs(f.transform.localScale.x))));
            // A boss and a mid boss carry a gold-edged bar.
            var bar = Ui.Rect(bars,0,0,94,12,Ink,5,e.Boss || e.Elite ? 2 : 1,e.Boss || e.Elite ? Brass : Cream);
            var shadow = f.ArtRoot.Find("shadow");
            if (shadow != null)
            {
                shadow.SetParent(f.transform,false);
                // A grounded contact shadow on the dark ledge.
                var shade = shadow.GetComponent<SpriteRenderer>();
                if (shade != null) shade.color = new Color(0,0,0,.72f);
            }
            var made = new Actor { Fig=f, Meter=bar, Shadow=shadow, PreviousX=e.X,
                Life=Ui.Rect(bar,2,2,88,6,Design.Hex(0xf3795e),3),
                Status=Ui.Text(bar,46,-19,"",19,Cream,true,.5f,.5f,130,true,TextAnchor.MiddleCenter) };
            made.Chip = MakeChips(bar);
            PaperShadow(made);
            // Built with the monster, so its first frame on stage already wears it.
            if (e.Armored) MakeArmour(made);
            return made;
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
            float hop = Mathf.Abs(Mathf.Sin(stageX*.032f + e.Id))*speed*(5+(e.Enter>0 ? 1 : arrival)*10);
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
                            Fx.Dust(World,behind.x,behind.y,2,view.DustOrder(behind.y));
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
                if (e.Velocity>900) Fx.SpeedLines(World,here.x,feet-e.Height,view.Out(e.X,spot).x>=0 ? 1 : -1,0xffddb4);
            }
            if (a.LastHeight>0 && e.Height<=0)
            {
                a.Turn.Speed -= Mathf.Min(420,Mathf.Abs(e.Lift)*.7f+125);
                a.Weight.Speed -= 180;
                Fx.Dust(World,here.x,feet,3);
            }
            a.LastImpact=e.Impact;
            a.LastHeight=e.Height;
            a.LastVelocity=e.Velocity;
            float give = a.Weight.Step(dt,0,30,.68f);
            // The lunge and the blow were sized for the front place: from a place farther back they reach as far again.
            float reach = 1 + Mathf.Max(0,e.X-Front)/200;
            float x = stageX + gather*19 - (e.Rushing ? 0 : drive*84*reach) - leap*115*reach + give;
            var stand = At(x);
            f.SetFeet(stand.x,stand.y);
            f.Order = view.FigureOrder(stand.y,e.Id);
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
            float angle = roll + gather*7-leap*14 + a.Idle*2.4f*Mathf.Sin(maskClock*2.1f+e.Id*1.7f);
            // A thrown body turns around its centre. Plant the feet again for the wind-up.
            float pivot = f.TopY*.48f*Mathf.Clamp01(e.Height/35);
            float rad = angle*Mathf.Deg2Rad;
            f.ArtRoot.localPosition = new Vector3(pivot*Mathf.Sin(rad),hop+e.Height+leap*12+pivot*(1-Mathf.Cos(rad)),0)
                /(Design.PixelsPerUnit*f.transform.localScale.y);
            f.ArtRoot.localRotation = Quaternion.Euler(0,0,angle);
            if (a.Shadow!=null) a.Shadow.localScale = new Vector3(
                f.DrawnWidth*.7f/64 * Mathf.Clamp(1-e.Height/230,.26f,1),26f/64,1);
            f.Monster?.Pose(dt,travel,f.TopY,gather*(1-drive),Mathf.Max(drive,leap),a.Hurt,false);
            a.PreviousX = stageX;
            StepMarks(e,a,stand.x,stand.y);
            StepArmour(e,a,stand.x,stand.y,dt);
            Color tint = a.Hurt>.68f ? new Color(1.7f,1.5f,1.25f) : e.Stun>0 ? new Color(.78f,.92f,1.3f) :
                e.Chill>0 ? new Color(.86f,.96f,1.2f) : e.Burn>0 ? new Color(1.3f,.78f,.6f) :
                e.Cursed ? new Color(.86f,.77f,1.25f) : Color.white;
            // With several at the masks, the one whose swing lands next is in full colour; the others stand a shade back.
            if (fightersShown >= 2 && e != strikerShown && e.Place >= 0 && !e.Rushing && a.Hurt <= .68f)
                tint = new Color(tint.r*.74f,tint.g*.74f,tint.b*.78f);
            if (tint!=a.Tint && !a.Flashing) { a.Tint=tint; f.SetTint(tint); }
            if (e.Airborne && !e.Aimed && e.Flight <= 1-e.CrestStart && e == Run.Attacker)
            {
                // The crest sight: a brush ring round the body at the top of its flight, heavy and gold at the crest.
                float radius = e.Boss ? 106 : 75;
                float scale = radius/75 + Mathf.Abs(e.Flight-.5f)*.65f;
                var ring = PaperLook ? (e.AtCrest ? Design.Hex(0xc07a08) : Tone.Ink) : e.AtCrest ? Brass : Cream;
                PlaceBrush(sightBrush,new Vector2(here.x,feet-e.Apex-f.TopY*.5f),150*scale/view.Zoom,ring,e.AtCrest ? 1 : .55f,
                    e.AtCrest ? 1 : 0,f.Order+12,maskClock*30);
            }
            // The bar stands over the monster's own spot, not its lunge or its blow, so it never swings over a neighbour's;
            // StackBars lifts it clear of any other (and places the bar).
            var label=At(e.X);
            a.MeterX = HudX(label.x)-47;
            a.BarY = HudY(label.y-f.TopY-e.Height-(e.Rushing ? hop : 0))-22;
            a.MeterY = a.BarY-a.BarLift;
            a.Life.style.width = 88*e.Hp/(float)e.Full;
            bool charge = e.Rushing && !e.Aimed && Run.Break<=0;
            StatusWords(e,a,charge);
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

        /// <summary>
        /// No two bars cross (2026-12-21): from the lowest on the screen up, a bar that would overlap one already placed
        /// rises just above it; eased, so a bar never jumps.
        /// </summary>
        void StackBars(float dt)
        {
            barOrder.Clear();
            foreach (var p in actors)
            {
                if (p.Key.Hp > 0 && p.Key.Visible) barOrder.Add(p.Value);
                // Still past the edge: its bar goes with it, off the screen (never left at the corner).
                else p.Value.Meter.style.translate = new Translate(p.Value.MeterX,p.Value.MeterY = p.Value.BarY);
            }
            barOrder.Sort((u,v) => v.BarY.CompareTo(u.BarY));
            stacked.Clear();
            foreach (var a in barOrder)
            {
                float y = a.BarY;
                for (bool moved = true; moved;)
                {
                    moved = false;
                    foreach (var o in stacked)
                        if (Mathf.Abs(o.MeterX-a.MeterX) < FoeBarSpan && y > o.Slot-BarStep && y < o.Slot+BarStep)
                        { y = o.Slot-BarStep; moved = true; }
                }
                a.Slot = y;
                float lift = a.BarY-y;
                if (dt > 0) a.BarLift += (lift-a.BarLift)*Mathf.Min(1,dt*12);
                a.MeterY = a.BarY-a.BarLift;
                a.Meter.style.translate = new Translate(a.MeterX,a.MeterY);
                stacked.Add(a);
            }
        }

        void React(Effect effect,Foe e,int amount)
        {
            actors.TryGetValue(e,out var a);
            // The floor under the monster and the way out from the hero: what debris, kicks and payoffs follow.
            var under=FloorOf(e);
            hitFloor=under.y;
            hitOut=view.Out(e.X,SpotOf(e));
            float x=under.x, y=hitFloor-(a?.Fig.TopY ?? 155)*.52f-e.Height;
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
                    Fx.Shockwave(World,x,hitFloor-10,0x8ae5de,1.3f,.33f);
                    Sfx.Play("whoosh");
                    break;
                case Effect.Reverse:
                case Effect.Smash:
                {
                    bool perfect=amount==1;
                    perfectChain=perfect;
                    FlashWhite(a,perfect ? .1f : .085f);
                    Fx.Shockwave(World,x,y,perfect ? 0xffe08a : 0xffd179,perfect ? 1.9f : 1.55f,1.25f);
                    Fx.HitSparks(World,x,y,false,true);
                    Fx.Dust(World,x,hitFloor,4);
                    Shed(x,y,perfect ? 14 : 10,640,760);
                    KickAlong(perfect ? 11 : 9,perfect ? -4 : -3);
                    Sfx.Play("thud",.85f);
                    Sfx.Play(perfect ? "crit" : "hit",perfect ? 1.12f : 1);
                    collisions = 0;
                    smashCall = perfect ? "PERFECT!" : effect==Effect.Reverse ? "REVERSED" : "SMASH";
                    Stamp(smashCall,perfect ? Design.Hex(0xffd35a) : Brass,perfect ? 84 : 68,null,.55f);
                    if (shot!=null) Payoff(shot,x,y);
                    break;
                }
                case Effect.Guarded:
                    FlashWhite(a,.05f);
                    // The swing meets the guard in front of the mask it went for.
                    var guardAt=GuardPlace(e,e.LastHit).at;
                    hitFloor=view.MaskFloor(Mathf.Max(0,SlotOf(e.LastHit)));
                    Fx.Deflect(World,guardAt.x,guardAt.y,hitOut.x>=0 ? 1 : -1,0x93f6ec);
                    Shed(guardAt.x,guardAt.y,5,380,420,Ice,false);
                    KickAlong(6,-2);
                    Stamp("COUNTER",Cream,60,null,.42f);
                    Sfx.Play("block");
                    break;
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
                    Fx.Explosion(World,x,y,new long[] {0xff7538,0xffb345,0xffef99});
                    Fx.Shockwave(World,x,y,0xffb152,1.3f,.95f);
                    Shed(x,y,8,260,620,Embers);
                    KickAlong(4,1);
                    Sfx.Play("explode",1.1f);
                    break;
                case Effect.Death:
                    if (a==null) break;
                    EndFlash(a);
                    DropMarks(a);
                    DropArmour(a);
                    actors.Remove(e);
                    a.Meter.RemoveFromHierarchy();
                    // A kill lands hard, but a burn that finishes one off on its own does not stop the fight.
                    Shed(x,hitFloor-a.Fig.TopY*.45f,e.Raised!=null ? 5 : 8,300,640,e.Raised!=null ? Souls : null);
                    Fx.Dust(World,x,hitFloor,3);
                    DropEdge(a.Fig);
                    // A cursed kill gives its soul to the Necromancer mask, which shoots it.
                    if (e.Raised!=null) SoulToMask(x,hitFloor-a.Fig.TopY*.5f);
                    var fell=FeetOf(e);
                    Knockout(a,e.Id,hitOut,fell.y,view.FigureOrder(fell.y,e.Id)-100);
                    break;
                default:
                {
                    bool bump=effect==Effect.Bump || effect==Effect.Crash;
                    bool burn=effect==Effect.Burn;
                    bool first=!burn && !ally && FirstHit(shot);
                    if (a!=null)
                    {
                        a.Burned=burn;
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
                        if (bump) Fx.Stab(World,x,y,1,e.Cursed ? 0xb7a6ff : 0xffd69b);
                        else Fx.HitSparks(World,x,y,e.Cursed,first && size>=2);
                        if (e.Burn>0 && !bump) Fx.ElementBurst(World,x,y,"fire",.38f);
                        if (bump) Fx.Shockwave(World,x,y,0xffdf8d,1.15f,.78f);
                        if (first && size==3) Shed(x,y,5,380,520,BitsOf(kind));
                        Sfx.Play("hit",ally ? 1.15f : 1+.09f*(size-1));
                        if (first && size==3) Sfx.Play("crit",.95f);
                    }
                    if (shot!=null && !ally && effect==Effect.Hit) Payoff(shot,x,y);
                    Damage(HudX(x),HudY(y),amount,bump,burn,size,ally,kind);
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

        static void Knockout(Actor a,int id,Vector2 away,float floor,int order)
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
            }, Ease.Linear).OnComplete(()=> { if (f!=null) Object.Destroy(f.gameObject); });
        }
    }
}
