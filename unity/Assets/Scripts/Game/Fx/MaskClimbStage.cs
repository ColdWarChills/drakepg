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
            public int LastStride;
            public bool Charging;
            // The look pass: the white flash, the block meter's spot over its head, and whether a burn hit it last.
            public float Flash, MeterX, MeterY;
            public bool Flashing, Burned;
            public readonly List<Material> Kept = new List<Material>();
        }
        const float Ground = BlockStage.Ground;
        const float Zoom = 1280 / Edge, HeroX = 190;
        static float HudX(float x) => Zoom*x;
        static float HudY(float y) => Ground + Zoom*(y-Ground);
        readonly Dictionary<Foe, Actor> actors = new Dictionary<Foe, Actor>();
        readonly Dictionary<Ally, Spirit> spirits = new Dictionary<Ally, Spirit>();
        struct Bolt
        {
            public Transform Art;
            public Vector2 Muzzle;
            public float Distance, Arch;
            public ShotLook Look;
        }
        readonly Dictionary<Shot, Bolt> bolts = new Dictionary<Shot, Bolt>();
        readonly List<Shot> expired = new List<Shot>();
        readonly List<Ally> faded = new List<Ally>();
        readonly List<DamageNumber> numbers = new List<DamageNumber>();
        Figure hero;
        DollHero doll;
        Color light;
        float attack, recoil;
        Spring lean;
        int collisions;
        bool perfectChain;
        string smashCall;
        VisualElement bars, sight, lane, footMarker, tip, hotZone;
        int laneState=-1;
        Transform shield;

        void MakeStage()
        {
            // Pull back along the ground line. Keep the painted room and the controls at their original size.
            float cx = Edge*.5f, cy = Ground - (Ground-360)/Zoom;
            GameRoot.I.View(cx,cy,Zoom,0);
            PrepareArt();
            var room = new GameObject("Climb backdrop").transform;
            room.SetParent(World,false);
            light = DarkStage(room, Run.Floor == 3 ? 11 : 1, Run.Floor == 3 ? 83 : 153);
            room.localScale = Vector3.one/Zoom;
            room.position = Design.World(cx,cy);
            Ledge(World);
            var p = OpeningRun.NewMage();
            (hero,doll) = BlockStage.Hero(World,p,HeroX,light);
            hero.SetScale(Mathf.Min(1,221/hero.TopY));
            hero.SetFeet(HeroX,Ground);
            heroShadow = ContactShadow(World,HeroX,Ground-3,150);
            bars = Ui.Rect(Root,0,0,1280,720,Color.clear);
            float width = HudX(Gate-Front);
            lane = Ui.Rect(bars,HudX(Front),Ground+4,width,18,Ink,6,2,Brass);
            float goldWidth=width*(1-Perfect)-2;
            hotZone=Ui.Rect(lane,0,0,goldWidth,14,Design.Hex(0xf4c154),4);
            for (int i=0;i<5;i++)
            {
                float x = width*(i+.5f)/5-8;
                foreach (int side in new[]{-1,1})
                {
                    var stroke = Ui.Rect(lane,x,5+side*2.7f,12,3,x<goldWidth ? Ink : Brass,1);
                    stroke.style.rotate = new Rotate(new Angle(side*30,AngleUnit.Degree));
                }
            }
            footMarker=Ui.Rect(bars,-11,Ground+2,22,22,Cream,3,3,Ink);
            footMarker.style.rotate=new Rotate(new Angle(45,AngleUnit.Degree));
            tip=Ui.Rect(footMarker,4,4,8,8,Ink,1);
            sight = Ui.Rect(bars,0,0,150,150,Color.clear,75,3,Brass);
            foreach (int side in new[] {-1,1})
                Ui.Rect(sight,72+side*75-12,69,24,6,Brass,3);
            worn = new ClimbMask(Root,HudX(HeroX),HudY(Ground-hero.TopY*.82f),76*Zoom,0);
            worn.style.opacity = 0;
            shield = new GameObject("Guard").transform;
            shield.SetParent(World,false);
            Piece(shield,"crescent_rim",0xffedc4,0,0,1.22f,1.78f,0);
            Piece(shield,"crescent",0x228d88,0,0,1.22f,1.78f,1);
            Piece(shield,"crescent_core",0x91f9fa,0,0,1.22f,1.78f,2);
            Piece(shield,"star4",0xffdda1,72,0,.8f,1.4f,3);
            shield.position = Design.World(HeroX+49,Ground-101);
            shield.gameObject.SetActive(false);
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
            attack = .39f;
            lean.Speed += 405+size*158;
            worn.Kind = kind;
            worn.style.scale = new Scale(Vector3.one*(.92f+size*.095f));
            doll?.Play(kind==Bow ? "attack" : "cast");
            // Bigger groups sound lower and heavier.
            Sfx.Play(kind==Bow ? "whoosh" : "swish",1.06f-.07f*size);
            if (size>=2) Sfx.Play(kind==Fire ? "burn" : kind==Bow ? "glint" : "debuff",1.1f-.08f*size);
            if (size==3)
            {
                Fx.Shockwave(World,HeroX+34,Ground-105,Tints[kind],1.3f,.85f);
                MaskGhost(kind);
            }
        }

        void Paint(float dt)
        {
            if (artJob != null) FinishArt();
            foreach (var ev in Run.Events) React(ev.effect,ev.foe,ev.amount);
            Run.Events.Clear();
            foreach (var number in numbers) if (number.Active) number.Step(dt);
            shield.gameObject.SetActive(Run.Guard>0);
            if (Run.Guard>0)
            {
                float lift = Mathf.Clamp01((GuardTime-Run.Guard)*12);
                shield.localScale = new Vector3(.84f+.16f*lift,.35f+.65f*lift,1);
                shield.localRotation = Quaternion.Euler(0,0,28*(lift-1));
            }
            attack = Mathf.Max(0,attack-dt);
            recoil = Mathf.Max(0,recoil-dt*4);
            float px = HeroX + lean.Step(dt,0,22,.68f) - recoil*20;
            hero.SetFeet(px,Ground);
            if (heroShadow != null) heroShadow.transform.localPosition = new Vector3(px/Design.PixelsPerUnit,-(Ground-3)/Design.PixelsPerUnit,0);
            worn.style.left = HudX(px+8);
            worn.style.opacity = Mathf.Clamp01(attack*6);
            var target = Run.Attacker;
            Show(sight,target?.Airborne==true && !target.Aimed && target.Flight<=1-target.CrestStart);
            bool running = target?.Rushing == true && !target.Aimed;
            Show(lane,running);
            Show(footMarker,running);
            if (running)
            {
                int state=!target.InReach ? 0 : target.RushPrecision>=Perfect ? 2 : 1;
                footMarker.style.translate=new Translate(HudX(target.X),0);
                if (laneState!=state)
                {
                    laneState=state;
                    lane.style.backgroundColor=state==0 ? Design.Hex(0x51331c) : Design.Hex(0xa34b15);
                    hotZone.style.backgroundColor=Design.Hex(state==0 ? 0xe7a93e : 0xffdf77);
                    tip.style.backgroundColor=state==0 ? Ink : Design.Hex(state==1 ? 0xd86b14 : 0xffbc2c);
                    footMarker.style.scale=new Scale(Vector3.one*(state==2 ? 1.22f : 1));
                }
            }
            // Spread construction over the entrance while the back ranks are still offscreen.
            bool built=false;
            float arrival=Mathf.Clamp01(Run.Break/Entrance);
            float slide=arrival>0 && Run.Pack.Count>0 ? arrival*arrival*(Edge+150-Run.Pack[0].X) : 0;
            foreach (var e in Run.Pack)
            {
                float x=e.X+slide;
                if (!actors.TryGetValue(e,out var actor))
                {
                    if (built && arrival>0 && x>Edge+160) break;
                    actors[e]=actor=SpawnActor(e);
                    built=true;
                }
                else if (dt<=0) continue;
                Pose(e,actor,dt,arrival,x);
            }
            Allies(dt);
            bool fighting = Run.State == Phase.Fighting;
            foreach (var s in Run.Shots)
            {
                if (!fighting || s.Wait>0) continue;
                if (!bolts.TryGetValue(s,out var bolt))
                {
                    bolt.Art=Projectile(s,out bolt.Look);
                    if (s.Caster!=null && spirits.TryGetValue(s.Caster,out var caster))
                    {
                        caster.Fire();
                        bolt.Muzzle=caster.Muzzle;
                        bolt.Distance=Mathf.Max(Front,Run.Attacker?.X ?? Front)-s.From;
                        bolt.Arch=(caster.Rear ? .19f : .065f)*Mathf.Min(440,bolt.Distance);
                    }
                    bolts[s]=bolt;
                }
                if (bolt.Distance>0)
                {
                    FlySpiritShot(s,bolt);
                    Placed(bolt);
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
                    rise=s.Aim.Height+targetActor.Hop+targetActor.Fig.TopY*.5f*(1-targetActor.Crouch.Offset)-118;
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
                t.position = Design.World(s.X,y);
                t.localRotation = Quaternion.Euler(0,0,Mathf.Atan(slope)*Mathf.Rad2Deg);
                Placed(bolt);
            }
            foreach (var p in bolts) if (!fighting || !Run.Shots.Contains(p.Key)) expired.Add(p.Key);
            foreach (var s in expired) { Retire(s,bolts[s]); bolts.Remove(s); }
            expired.Clear();
        }

        static void FlySpiritShot(Shot s,Bolt bolt)
        {
            // Start at the casting creature. Match the rules position by the first possible hit.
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

        static MonsterDef Monster(int source) => Db.Monster(Tower.FloorDef(source).MonsterId);

        Actor SpawnActor(Foe e)
        {
            var f = Figure.Create(World,e.X,Ground,Monster(e.Source).Look,-1);
            f.SetLight(light);
            float height = e.Boss ? 258 : Mathf.Min(187,110*e.Mass + f.DrawnHeight*.09f);
            f.SetScale(Mathf.Min(height/f.TopY,(e.Boss?285:182)/(f.DrawnWidth*Mathf.Abs(f.transform.localScale.x))));
            var bar = Ui.Rect(bars,0,0,94,12,Ink,5,1,Cream);
            var shadow = f.ArtRoot.Find("shadow");
            if (shadow != null)
            {
                shadow.SetParent(f.transform,false);
                // A grounded contact shadow on the dark ledge.
                var shade = shadow.GetComponent<SpriteRenderer>();
                if (shade != null) shade.color = new Color(0,0,0,.72f);
            }
            return new Actor { Fig=f, Meter=bar, Shadow=shadow, PreviousX=e.X,
                Life=Ui.Rect(bar,2,2,88,6,Design.Hex(0xf3795e),3),
                Status=Ui.Text(bar,46,-15,"",15,Cream,true,.5f,.5f,130,true,TextAnchor.MiddleCenter) };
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
            float hop = Mathf.Abs(Mathf.Sin(stageX*.032f + e.Id))*speed*(5+arrival*10);
            float feet = Ground - e.Id%3*9;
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
                            Fx.Dust(World,e.X+46,feet,2,Design.Depth(Ground)-50);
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
                if (e.Velocity>900 && e.HitStop<=0) Fx.SpeedLines(World,e.X,feet-e.Height,1,0xffddb4);
            }
            if (a.LastHeight>0 && e.Height<=0)
            {
                a.Turn.Speed -= Mathf.Min(420,Mathf.Abs(e.Lift)*.7f+125);
                a.Weight.Speed -= 180;
                Fx.Dust(World,e.X,feet,3);
            }
            a.LastImpact=e.Impact;
            a.LastHeight=e.Height;
            a.LastVelocity=e.Velocity;
            float give = a.Weight.Step(dt,0,30,.68f);
            float x = stageX + gather*19 - (e.Rushing ? 0 : drive*84) - leap*115 + give;
            f.SetFeet(x,feet);
            f.Order = Design.Depth(Ground)-e.Id;
            float spin = e.Airborne ? 5 + e.Lift*.039f : e.HitStop>0 ? 6 : Mathf.Min(39,e.Velocity*.038f);
            // Carry the downhill pitch into the reversal instead of resetting it on the hit.
            if (e.Rushing) spin=-10*drive-dip*36;
            float roll = a.Turn.Step(dt,spin,28,.62f);
            float angle = roll + gather*7-leap*14;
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
            Color tint = a.Hurt>.68f ? new Color(1.7f,1.5f,1.25f) : e.Burn>0 ? new Color(1.3f,.78f,.6f) :
                e.Cursed ? new Color(.86f,.77f,1.25f) : Color.white;
            if (tint!=a.Tint && !a.Flashing) { a.Tint=tint; f.SetTint(tint); }
            if (e.Airborne && !e.Aimed && e.Flight <= 1-e.CrestStart)
            {
                float radius = e.Boss ? 106 : 75;
                float scale = radius/75 + Mathf.Abs(e.Flight-.5f)*.65f;
                sight.style.scale = new Scale(new Vector3(scale,scale,1));
                Ui.Place(sight,HudX(e.X)-75,HudY(feet-e.Apex-f.TopY*.5f)-75);
                sight.style.opacity = e.AtCrest ? 1 : .45f;
                Ui.Border(sight,e.AtCrest ? 4 : 2,e.AtCrest ? Brass : Cream);
            }
            float labelX=e.Rushing ? e.X : x;
            a.MeterX = HudX(labelX)-47;
            a.MeterY = HudY(feet-f.TopY-e.Height-(e.Rushing ? hop : 0))-22;
            a.Meter.style.translate = new Translate(a.MeterX,a.MeterY);
            a.Life.style.width = 88*e.Hp/(float)e.Full;
            bool charge = e.Rushing && !e.Aimed && Run.Break<=0;
            a.Status.text = charge ? (e.InReach ? "NOW!" : "CHARGE") :
                e.AtCrest ? "SMASH" : e.Burn>0 ? (e.Cursed ? "Burn + Curse" : "Burn") : e.Cursed ? "Curse" : "";
            a.Status.style.backgroundColor = charge ? Ink : Color.clear;
            if (a.Charging!=charge)
            {
                a.Charging=charge;
                a.Status.style.width=charge ? 94 : 130;
                a.Status.style.top=charge ? -19 : -15;
            }
            a.Status.style.fontSize = charge ? 19 : 15;
            a.Status.style.color = e.AtCrest || e.InReach ? Brass : Cream;
            a.Status.style.unityTextOutlineWidth = .26f;
            a.Status.style.unityTextOutlineColor = Ink;
        }

        sealed class Spirit
        {
            public readonly Figure Fig;
            readonly Vector2 start;
            readonly Vector3 offset;
            readonly float angle, size, target;
            readonly ClimbMask mask;
            readonly SpriteRenderer aura, core, shade;
            Spring formation, kick;
            float age, arc, retiring, strike, castAge=1;
            int position, shotsLeft=-1;
            public bool Rear => position==0;
            public Vector2 Muzzle => new Vector2(Mathf.Min(Front-32,Fig.Feet.x+22),Fig.Feet.y-Fig.TopY*.65f);

            public Spirit(Figure fig,VisualElement layer=null)
            {
                Fig=fig;
                start=fig.Feet;
                size=fig.transform.localScale.y;
                offset=fig.ArtRoot.localPosition;
                angle=Mathf.DeltaAngle(0,fig.ArtRoot.localEulerAngles.z);
                target=Mathf.Min(.65f*(float)fig.Look.Scale,Mathf.Min(94/fig.DrawnHeight,90/fig.DrawnWidth));
                fig.SetLight(Color.white);
                SpiritLook(fig);
                (aura,core,shade)=SpiritAura(fig);
                // In the figure's own units, so the glow grows and shrinks with it.
                float u=Design.PixelsPerUnit, side=aura.sprite.bounds.size.x;
                aura.transform.localPosition=core.transform.localPosition=new Vector3(0,fig.DrawnHeight*.46f/u,0);
                aura.transform.localScale=Vector3.one*(Mathf.Max(fig.DrawnWidth,fig.DrawnHeight)*1.25f/u/side);
                core.transform.localScale=Vector3.one*(Mathf.Max(fig.DrawnWidth,fig.DrawnHeight)*.7f/u/side);
                shade.transform.localScale=new Vector3(fig.DrawnWidth*1.05f/u/side,fig.DrawnWidth*.2f/u/side,1);
                fig.SetFacing(1);
                if (layer==null)
                {
                    fig.transform.localScale=new Vector3(target,target,1);
                    age=1;
                }
                else mask=new ClimbMask(layer,-31,-31,62,Dead);
            }

            public void Fire()
            {
                strike=1;
                kick.Speed-=355;
            }

            public bool Leave(float dt,Ally ally)
            {
                // Give the last shot time to leave its caster before the spirit lifts away.
                retiring+=dt;
                if (retiring>=.32f) return true;
                Pose(dt,position,ally,false);
                return false;
            }

            public void Pose(float dt,int slot,Ally ally,bool fighting)
            {
                const float flight=.28f;
                position=slot;
                if (arc==0)
                {
                    // The second return goes over the first spirit and its damage number.
                    arc=112+slot*64;
                    formation.Offset=slot;
                }
                float previous=age;
                age+=dt;
                // The cast starts when a shot is spent, 85 ms before the bolt leaves.
                // Let the hop finish even if the wave ends and the rules pause the cooldown.
                castAge=ally.Hits<shotsLeft ? Ally.Interval-ally.Wait : castAge+dt;
                shotsLeft=ally.Hits;
                strike=Mathf.Max(0,strike-dt*6.6f);
                float place=formation.Step(dt,slot,24,.76f);
                float gather=fighting ? Mathf.Clamp01(1-ally.Wait*6) : 0;
                float push=kick.Step(dt,-4*gather,24,.54f);
                float phase=Mathf.Clamp01(castAge/.21f);
                float hop=4*phase*(1-phase)*(45-place*30);
                float x=293+place*93+push, y=Ground+14-place*16-hop;
                if (previous<flight+.105f)
                {
                    // Flip over in flight and spring up into the first cast at .35 s.
                    float t=Mathf.Clamp01(age/flight), arch=4*t*(1-t);
                    float stretch=1-.18f*Mathf.Sin(Mathf.Clamp01((age-flight)/.105f)*Mathf.PI);
                    float scale=Mathf.Lerp(size,target,Mathf.SmoothStep(0,1,t));
                    float face=Mathf.Clamp((t-.36f)*8,-1,1);
                    Fig.transform.localScale=new Vector3(scale*face/stretch,scale*stretch,1);
                    x=Mathf.Lerp(start.x,x,t);
                    y=Mathf.Lerp(start.y,y,t)-arc*arch;
                    Fig.ArtRoot.localPosition=offset*(1-t);
                    Fig.ArtRoot.localRotation=Quaternion.Euler(0,0,angle*(1-t)+24*arch);
                    // The Necromancer face bridges the instant the paper is edge-on.
                    if (t<.77f)
                    {
                        float pulse=Mathf.Sin(t*Mathf.PI/.77f);
                        mask.style.translate=new Translate(HudX(x),HudY(y-Fig.TopY*.52f));
                        mask.style.scale=new Scale(Vector3.one*pulse);
                        mask.style.opacity=Mathf.Min(1,1.5f*pulse);
                    }
                    else if (mask.parent!=null) mask.RemoveFromHierarchy();
                }
                if (retiring>.1f)
                {
                    float fade=(retiring-.1f)/.22f;
                    y-=55*fade*fade;
                    Fig.transform.localScale=Vector3.one*(target*(1-fade*fade));
                }
                Fig.SetFeet(x,y);
                Fig.Monster?.Pose(dt,0,Fig.TopY,gather,strike,0,true);
                int order=Fig.Body!=null ? Fig.Body.sortingOrder : Design.Depth(Ground);
                aura.sortingOrder=order-2;
                core.sortingOrder=order-1;
                shade.sortingOrder=order-3;
                // The glow breathes and flares as the spirit casts. Its shadow stays down on the ledge.
                aura.color=Design.Hex(0x3fd8ff,.32f+.08f*Mathf.Sin(age*3.4f)+.35f*strike);
                core.color=Design.Hex(0xe8fbff,.18f+.45f*strike);
                shade.transform.localPosition=new Vector3(0,-hop/(Design.PixelsPerUnit*Mathf.Max(.01f,Mathf.Abs(Fig.transform.localScale.y))),0);
            }
        }

        void Allies(float dt)
        {
            int i = 0;
            foreach (var a in Run.Allies)
            {
                if (!spirits.TryGetValue(a,out var spirit))
                    spirits[a]=spirit=new Spirit(Figure.Create(World,0,0,Monster(a.Source).Look));
                // Keep the front caster in place while the rear one fires its last bolt.
                // Their cooldowns can be closer together than the time it takes to leave.
                bool hold=Run.Allies.Count==1 && spirits.Count>1 && !spirit.Rear;
                spirit.Pose(dt,hold ? 1 : i,a,Run.Break<=0);
                i++;
            }
            foreach (var p in spirits) if (!Run.Allies.Contains(p.Key) && p.Value.Leave(dt,p.Key)) faded.Add(p.Key);
            foreach (var a in faded) { Object.Destroy(spirits[a].Fig.gameObject); spirits.Remove(a); }
            faded.Clear();
        }

        void React(Effect effect,Foe e,int amount)
        {
            actors.TryGetValue(e,out var a);
            float x=e.X, y=Ground-(a?.Fig.TopY ?? 155)*.52f-e.Height;
            if (effect==Effect.Reverse && a!=null) y+=a.Fig.TopY*.52f*a.Crouch.Offset-a.Hop;
            // The shot behind the hit decides how hard it lands: a single taps, a pair thumps, a triple stops the world.
            var shot=Source(effect,e);
            int size=shot?.Size ?? 1, kind=shot?.Kind ?? Fire;
            bool ally=shot?.Caster!=null;
            switch (effect)
            {
                case Effect.Launch:
                    if(a!=null) a.Turn.Speed+=e.LaunchSpeed*.53f;
                    Fx.Shockwave(World,x,Ground-10,0x8ae5de,1.3f,.33f);
                    Sfx.Play("whoosh");
                    break;
                case Effect.Reverse:
                case Effect.Smash:
                {
                    bool perfect=amount==1;
                    perfectChain=perfect;
                    impactSlow = .084f;
                    HitStop(perfect ? .1f : .085f);
                    FlashWhite(a,perfect ? .1f : .085f);
                    Fx.Shockwave(World,x,y,perfect ? 0xffe08a : 0xffd179,perfect ? 1.9f : 1.55f,1.25f);
                    Fx.HitSparks(World,x,y,false,true);
                    Fx.Dust(World,x,Ground,4);
                    Shed(x,y,perfect ? 14 : 10,640,760);
                    GameRoot.I.Kick(perfect ? 11 : 9,perfect ? -4 : -3);
                    Sfx.Play("thud",.85f);
                    Sfx.Play(perfect ? "crit" : "hit",perfect ? 1.12f : 1);
                    collisions = 0;
                    smashCall = perfect ? "PERFECT!" : effect==Effect.Reverse ? "REVERSED" : "SMASH";
                    Stamp(smashCall,perfect ? Design.Hex(0xffd35a) : Brass,perfect ? 84 : 68,null,.55f);
                    if (shot!=null) Payoff(shot,x,y);
                    break;
                }
                case Effect.Guarded:
                    impactSlow = .115f;
                    HitStop(.05f);
                    FlashWhite(a,.05f);
                    Fx.Deflect(World,277,Ground-96,1,0x93f6ec);
                    Shed(277,Ground-96,5,380,420,Frost,false);
                    GameRoot.I.Kick(6,-2);
                    Stamp("COUNTER",Cream,60,null,.42f);
                    Sfx.Play("block");
                    break;
                case Effect.Hurt:
                    if (a!=null) a.Strike=1;
                    recoil=1;
                    lean.Speed-=400;
                    HitStop(.035f);
                    doll?.Play(Run.Health==0?"die":"hit");
                    Fx.ClawMarks(World,178,Ground-96,-1,0xffab7b);
                    GameRoot.I.Kick(-8,2);
                    var hurt=Ui.FloatText(HudX(HeroX),HudY(Ground-170),"-"+amount,Design.Hex(0xff9a7a),46);
                    if (hurt!=null) Fonts.Heavy(hurt);
                    Sfx.Play("hit",.85f);
                    break;
                case Effect.Blast:
                    HitStop(.05f);
                    Fx.Explosion(World,x,y,new long[] {0xff7538,0xffb345,0xffef99});
                    Fx.Shockwave(World,x,y,0xffb152,1.3f,.95f);
                    Shed(x,y,8,260,620,Embers);
                    GameRoot.I.Kick(4,1);
                    Sfx.Play("explode",1.1f);
                    break;
                case Effect.Death:
                    if (a==null) break;
                    EndFlash(a);
                    actors.Remove(e);
                    a.Meter.RemoveFromHierarchy();
                    // A kill lands hard, but a burn that finishes one off on its own does not stop the fight.
                    if (!a.Burned) HitStop(.075f);
                    Shed(x,Ground-a.Fig.TopY*.45f,e.Raised!=null ? 5 : 8,300,640,e.Raised!=null ? Souls : null);
                    Fx.Dust(World,x,Ground,3);
                    if (e.Raised!=null)
                    {
                        a.Fig.ArtRoot.localScale=Vector3.one;
                        if (a.Shadow!=null) a.Shadow.gameObject.SetActive(false);
                        spirits[e.Raised]=new Spirit(a.Fig,bars);
                    }
                    else Knockout(a,e.Id);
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
                    if (stop>0) HitStop(stop);
                    if (!burn) FlashWhite(a,Mathf.Max(.034f,stop));
                    if (effect==Effect.Crash)
                    {
                        collisions++;
                        if (collisions>1) StampLine($"{collisions} HITS");
                        impactSlow = Mathf.Max(impactSlow,.029f);
                        Shed(x,y,6,420,520);
                    }
                    if (!burn)
                    {
                        // The camera is knocked along the blow, harder for bigger groups.
                        float push=ally ? 1.5f : bump ? 4 : size>=3 ? 9 : size==2 ? 5 : 2.5f;
                        GameRoot.I.Kick(push,ally ? 0 : bump ? 1 : -push/3);
                        if (bump) Fx.Stab(World,x,y,1,e.Cursed ? 0xb7a6ff : 0xffd69b);
                        else Fx.HitSparks(World,x,y,e.Cursed,first && size>=2);
                        if (e.Burn>0 && !bump) Fx.ElementBurst(World,x,y,"fire",.38f);
                        if (bump) Fx.Shockwave(World,x,y,0xffdf8d,1.15f,.78f);
                        if (first && size==3) Shed(x,y,5,380,520,kind==Fire ? Embers : kind==Bow ? Frost : Souls);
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
            y=Mathf.Max(292,y-(bump ? 32 : 16));
            DamageNumber free=null;
            foreach (var other in numbers)
            {
                if (!other.Active) free=other;
                else if (Mathf.Abs(other.X-x)<58 && Mathf.Abs(other.Y-y)<31 && other.Age<.45f)
                    y+=34;
            }
            if (free==null) numbers.Add(free=new DamageNumber(Root));
            free.X=x;
            free.Y=Mathf.Min(504,y);
            free.Age=0;
            free.Active=true;
            free.Text.text=amount.ToString();
            // One size and colour per chain: a single in cream, a pair in its mask's light colour, a triple big and
            // strong, a perfect reversal's collisions in bright gold.
            Color color;
            float font;
            if (burn) { color=Design.Hex(0xffc478); font=22; }
            else if (bump) { color=perfectChain ? Design.Hex(0xffd35a) : Brass; font=perfectChain ? 48 : 40; }
            else if (ally) { color=Design.Hex(0xbff4ff); font=28; }
            else if (size>=3) { color=Color.Lerp(Design.Hex(Tints[kind]),Color.white,.12f); font=54; }
            else if (size==2) { color=Color.Lerp(Design.Hex(Tints[kind]),Color.white,.4f); font=43; }
            else { color=Cream; font=34; }
            free.Pop=burn || ally ? 0 : bump ? (perfectChain ? 3 : 2) : size;
            free.Text.style.color=color;
            free.Text.style.fontSize=font;
            Show(free.Text,true);
        }

        static void Knockout(Actor a,int id)
        {
            var f=a.Fig;
            if (a.Shadow!=null) a.Shadow.gameObject.SetActive(false);
            float scale=f.transform.localScale.y, unit=Design.PixelsPerUnit*scale;
            float halfH=f.TopY*.48f, halfW=f.DrawnWidth*scale*.43f;
            // Preserve the last pose, including any spring offset. The art faces left and
            // the stage measures Y downwards, so both axes flip going from local to stage.
            Vector2 start=f.Feet;
            float angle=Mathf.DeltaAngle(0,f.ArtRoot.localEulerAngles.z);
            start.x+=halfH*Mathf.Sin(angle*Mathf.Deg2Rad)-unit*f.ArtRoot.localPosition.x;
            start.y-=halfH*Mathf.Cos(angle*Mathf.Deg2Rad)+unit*f.ArtRoot.localPosition.y;
            float floor=Ground-id%3*9;
            const float gravity=1850;
            float vx=84+Mathf.Min(166,a.LastVelocity*.15f);
            float vy=156+Mathf.Min(204,a.LastVelocity*.18f);
            float duration=(vy+Mathf.Sqrt(vy*vy+2*gravity*Mathf.Max(0,floor-start.y-halfH)))/gravity;
            float spin=125+vx*.85f;
            int order=Design.Depth(Ground)-100-id;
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
                float y=Mathf.Min(floor-extent,start.y+t*(.5f*gravity*t-vy));
                f.transform.position=Design.World(start.x+vx*t,y);
                f.ArtRoot.localPosition=new Vector3(sin,-cos,0)*(halfH/unit);
                f.ArtRoot.localRotation=Quaternion.Euler(0,0,turn);
                f.transform.localScale=new Vector3(-scale*shrink,scale*shrink,1);
                f.SetAlpha(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,u)));
            }, Ease.Linear).OnComplete(()=> { if (f!=null) Object.Destroy(f.gameObject); });
        }
    }
}
