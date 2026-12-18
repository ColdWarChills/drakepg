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
            public Spring Turn, Weight;
        }
        const float Ground = BlockStage.Ground;
        const float Zoom = 1280 / Edge, HeroX = 190;
        static float HudX(float x) => Zoom*x;
        static float HudY(float y) => Ground + Zoom*(y-Ground);
        readonly Dictionary<Foe, Actor> actors = new Dictionary<Foe, Actor>();
        readonly Dictionary<Ally, Figure> spirits = new Dictionary<Ally, Figure>();
        readonly Dictionary<Shot, Transform> bolts = new Dictionary<Shot, Transform>();
        readonly List<Shot> expired = new List<Shot>();
        readonly List<Ally> faded = new List<Ally>();
        Figure hero;
        DollHero doll;
        Color light;
        float attack, recoil, shout;
        Spring lean;
        int collisions;
        string smashCall;
        VisualElement bars, sight, lane, footMarker;
        Transform shield;

        void MakeStage()
        {
            // Pull back along the ground line. Keep the painted room and the controls at their original size.
            float cx = Edge*.5f, cy = Ground - (Ground-360)/Zoom;
            GameRoot.I.View(cx,cy,Zoom,0);
            var room = new GameObject("Climb backdrop").transform;
            room.SetParent(World,false);
            light = BlockStage.Spire(room, Run.Floor == 3 ? 11 : 1, Run.Floor == 3 ? 83 : 153).light;
            room.localScale = Vector3.one/Zoom;
            room.position = Design.World(cx,cy);
            var p = OpeningRun.NewMage();
            (hero,doll) = BlockStage.Hero(World,p,HeroX,light);
            hero.SetScale(Mathf.Min(1,221/hero.TopY));
            hero.SetFeet(HeroX,Ground);
            bars = Ui.Rect(Root,0,0,1280,720,Color.clear);
            float width = HudX(Gate-Front);
            lane = Ui.Rect(bars,HudX(Front),Ground+4,width,18,Ink,6,2,Brass);
            for (int i=0;i<5;i++)
            {
                float x = width*(i+.5f)/5-8;
                foreach (int side in new[]{-1,1})
                {
                    var stroke = Ui.Rect(lane,x,5+side*2.7f,12,3,Brass,1);
                    stroke.style.rotate = new Rotate(new Angle(side*30,AngleUnit.Degree));
                }
            }
            footMarker = Ui.Rect(bars,0,Ground-2,9,30,Cream,3,2,Ink);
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

        Transform Projectile(Shot s)
        {
            var root = new GameObject("Mask shot").transform;
            root.SetParent(World,false);
            long tint = Has(s.Effects,Fire) ? 0xff802f : Has(s.Effects,Dead) ? 0xa184ff : Tints[s.Kind];
            Piece(root,"lens",tint,-45,0,2.2f,.85f,0);
            if (s.Kind==Bow)
                Piece(root,"ranger_arrow",0xffffff,0,0,1.12f,1.12f,2);
            else
            {
                Piece(root,"dot",tint,0,0,1.2f,1.2f,1);
                Piece(root,"star4",0xfff0c9,0,0,1.25f,1.35f,2);
            }
            if (s.Size>=2) Piece(root,"star4",tint,-61,13,.83f,.83f,2);
            if (s.Size==3) Piece(root,"star4",tint,-61,-13,.83f,.83f,2);
            float scale = .8f + s.Size*.18f;
            root.localScale = new Vector3(scale,scale,1);
            return root;
        }

        void Cast(int kind,int size)
        {
            attack = .39f;
            lean.Speed += 405+size*158;
            worn.Kind = kind;
            worn.style.scale = new Scale(Vector3.one*(.92f+size*.095f));
            doll?.Play(kind==Bow ? "attack" : "cast");
            Sfx.Play(kind==Bow ? "whoosh" : "swish");
            if (size==3) Fx.Shockwave(World,HeroX+34,Ground-105,Tints[kind],1,.85f);
        }

        void Paint(float dt)
        {
            foreach (var ev in Run.Events) React(ev.effect,ev.foe,ev.amount);
            Run.Events.Clear();
            if (announce != null)
            {
                shout -= dt;
                announce.style.opacity = Mathf.Clamp01(shout*4);
            }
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
            worn.style.left = HudX(px+8);
            worn.style.opacity = Mathf.Clamp01(attack*6);
            var target = Run.Attacker;
            Show(sight,target?.Airborne==true && !target.Aimed && target.Flight<=1-target.CrestStart);
            bool running = Run.Attacker?.Rushing == true && !Run.Attacker.Aimed;
            Show(lane,running);
            Show(footMarker,running);
            if (running)
            {
                lane.style.backgroundColor = Run.Attacker.InReach ? Design.Hex(0xc46111) : Design.Hex(0x51331c);
                footMarker.style.left = HudX(Run.Attacker.X)-4;
            }
            foreach (var e in Run.Pack) Pose(e,dt);
            Allies(dt);
            bool fighting = Run.State == Phase.Fighting;
            foreach (var s in Run.Shots)
            {
                if (!fighting || s.Wait>0) continue;
                if (!bolts.TryGetValue(s,out var t)) bolts[s]=t=Projectile(s);
                float range = s.Aim != null ? s.Aim.X-s.From : Edge-s.From;
                float u = (s.X-s.From)/range;
                float arc = s.Kind==Bow ? 25 : 48;
                float rise = s.Aim != null ? s.Aim.Height+actors[s.Aim].Fig.TopY*.5f-118 : -49;
                if (s.Aim != null) arc = 7;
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
            }
            foreach (var p in bolts) if (!fighting || !Run.Shots.Contains(p.Key)) expired.Add(p.Key);
            foreach (var s in expired) { Object.Destroy(bolts[s].gameObject); bolts.Remove(s); }
            expired.Clear();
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
            if (shadow != null) shadow.SetParent(f.transform,false);
            return new Actor { Fig=f, Meter=bar, Shadow=shadow, PreviousX=e.X,
                Life=Ui.Rect(bar,2,2,88,6,Design.Hex(0xf3795e),3),
                Status=Ui.Text(bar,46,-15,"",15,Cream,true,.5f,.5f,130,true,TextAnchor.MiddleCenter) };
        }

        void Pose(Foe e,float dt)
        {
            if (!actors.TryGetValue(e,out var a)) actors[e]=a=SpawnActor(e);
            Figure f = a.Fig;
            a.Hurt = Mathf.Max(0,a.Hurt-dt*5);
            a.Strike = Mathf.Max(0,a.Strike-dt*3);
            float progress = e.Airborne ? 0 : e.Winding / Windup;
            float gather = Mathf.SmoothStep(0,1,progress*1.3f);
            float leap = Mathf.Sin(a.Strike*Mathf.PI);
            // Slide the formation in together so the last few enemies never stack up on the right.
            float arrival = Mathf.Clamp01(Run.Break/Entrance);
            float stageX = e.X + arrival*arrival*(Edge+150-Run.Pack[0].X);
            float travel = Mathf.Max(0,a.PreviousX-stageX);
            float speed = dt>0 ? Mathf.Clamp01(travel/dt/95) : 0;
            float hop = Mathf.Abs(Mathf.Sin(stageX*.032f + e.Id))*speed*(5+arrival*10);
            float feet = Ground - e.Id%3*9;
            // Pull back, then cross the last gap in the final part of the readable wind-up.
            float drive = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1,progress));
            if (e.Rushing)
            {
                // Coil in place, then keep the feet over the moving marker until contact.
                drive = Mathf.SmoothStep(0,1,e.Stride*4);
                gather = Mathf.SmoothStep(0,1,progress*3)*(1-drive);
                if (e.Source == 11) hop += 54*Mathf.Sin(e.Stride*Mathf.PI);
            }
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
            float roll = a.Turn.Step(dt,spin,28,.62f);
            float angle = roll + gather*7-leap*14-(e.Rushing ? 10*drive : 0);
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
            if (tint!=a.Tint) { a.Tint=tint; f.SetTint(tint); }
            if (e.Airborne && !e.Aimed && e.Flight <= 1-e.CrestStart)
            {
                float radius = e.Boss ? 106 : 75;
                float scale = radius/75 + Mathf.Abs(e.Flight-.5f)*.65f;
                sight.style.scale = new Scale(new Vector3(scale,scale,1));
                Ui.Place(sight,HudX(e.X)-75,HudY(feet-e.Apex-f.TopY*.5f)-75);
                sight.style.opacity = e.AtCrest ? 1 : .45f;
                Ui.Border(sight,e.AtCrest ? 4 : 2,e.AtCrest ? Brass : Cream);
            }
            a.Meter.style.translate = new Translate(HudX(x)-47,HudY(feet-f.TopY-e.Height-(e.Rushing ? hop : 0))-22);
            a.Life.style.width = 88*e.Hp/(float)e.Full;
            bool charge = e.Rushing && !e.Aimed && Run.Break<=0;
            a.Status.text = charge ? (e.InReach ? "NOW!" : "CHARGE") :
                e.AtCrest ? "SMASH" : e.Burn>0 ? (e.Cursed ? "Burn + Curse" : "Burn") : e.Cursed ? "Curse" : "";
            a.Status.style.backgroundColor = charge ? Ink : Color.clear;
            a.Status.style.fontSize = charge ? 19 : 15;
            a.Status.style.color = e.AtCrest || e.InReach ? Brass : Cream;
            a.Status.style.unityTextOutlineWidth = .26f;
            a.Status.style.unityTextOutlineColor = Ink;
        }

        void Allies(float dt)
        {
            int i = 0;
            foreach (var a in Run.Allies)
            {
                if (!spirits.TryGetValue(a,out var fig))
                {
                    fig = Figure.Create(World,0,0,Monster(a.Source).Look);
                    fig.SetScale(Mathf.Min(.65f,94/fig.TopY));
                    fig.SetTint(new Color(.82f,.66f,1.45f));
                    fig.SetAlpha(.82f);
                    spirits[a] = fig;
                }
                float strike = Mathf.Clamp01((a.Wait-1.04f)*4);
                fig.SetFeet(279+i*65+strike*18,Ground+12-i*9);
                fig.Monster?.Pose(dt,0,fig.TopY,Mathf.Clamp01(1-a.Wait*3),strike,0,true);
                i++;
            }
            foreach (var p in spirits) if (!Run.Allies.Contains(p.Key)) faded.Add(p.Key);
            foreach (var a in faded) { Object.Destroy(spirits[a].gameObject); spirits.Remove(a); }
            faded.Clear();
        }

        void React(Effect effect,Foe e,int amount)
        {
            actors.TryGetValue(e,out var a);
            float x=e.X, y=Ground-(a?.Fig.TopY ?? 155)*.52f-e.Height;
            switch (effect)
            {
                case Effect.Launch:
                    if(a!=null) a.Turn.Speed+=e.LaunchSpeed*.53f;
                    Fx.Shockwave(World,x,Ground-10,0x8ae5de,1.3f,.33f);
                    Sfx.Play("whoosh");
                    break;
                case Effect.Reverse:
                case Effect.Smash:
                    impactSlow = .084f;
                    Fx.Shockwave(World,x,y,0xffd179,1.55f,1.25f);
                    Fx.HitSparks(World,x,y,false,true);
                    GameRoot.I.Kick(7,-3);
                    Sfx.Play("hit");
                    collisions = 0;
                    smashCall = amount==1 ? "PERFECT" : effect==Effect.Reverse ? "REVERSED" : "SMASH";
                    announce.text = smashCall;
                    announce.style.color = Brass;
                    shout = .58f;
                    break;
                case Effect.Guarded:
                    impactSlow = .115f;
                    Fx.Deflect(World,277,Ground-96,1,0x93f6ec);
                    GameRoot.I.Kick(6,-2);
                    announce.text = "COUNTER";
                    announce.style.color = Cream;
                    shout = .78f;
                    break;
                case Effect.Hurt:
                    if (a!=null) a.Strike=1;
                    recoil=1;
                    lean.Speed-=400;
                    doll?.Play(Run.Health==0?"die":"hit");
                    Fx.ClawMarks(World,178,Ground-96,-1,0xffab7b);
                    GameRoot.I.Kick(-6,1);
                    Ui.FloatText(HudX(HeroX),HudY(Ground-170),"-"+amount,Design.Hex(0xffcfac),36);
                    Sfx.Play("hit");
                    break;
                case Effect.Blast:
                    Fx.Explosion(World,x,y,new long[] {0xff7538,0xffb345,0xffef99});
                    Fx.Shockwave(World,x,y,0xffb152,1.3f,.95f);
                    GameRoot.I.Kick(3,1);
                    break;
                case Effect.Raise:
                    Fx.Lightning(World,new Vector2(x,y),new Vector2(253,Ground-55),Tints[Dead],.63f);
                    break;
                case Effect.Death:
                    if (a==null) break;
                    actors.Remove(e);
                    a.Meter.RemoveFromHierarchy();
                    var f = a.Fig;
                    if (a.Shadow!=null) a.Shadow.gameObject.SetActive(false);
                    float scale=f.transform.localScale.y;
                    Vector2 origin=f.Feet;
                    float angle=Mathf.DeltaAngle(0,f.ArtRoot.localEulerAngles.z);
                    // The last measured velocity survives the collision. Keep the existing pose on
                    // the first frame and let gravity pull the tumbling body back to the floor.
                    float vx=105+Mathf.Min(245,a.LastVelocity*.18f);
                    float vy=168+Mathf.Min(165,a.LastVelocity*.14f);
                    float duration=(vy+Mathf.Sqrt(vy*vy+2*1850*a.LastHeight))/1850;
                    float spin=125+vx*.64f;
                    Anim.Float(0,1,duration,u=>
                    {
                        if (f==null) return;
                        float t=duration*u;
                        f.SetFeet(origin.x+vx*t,origin.y+t*(925*t-vy));
                        f.ArtRoot.localRotation=Quaternion.Euler(0,0,angle+spin*t);
                        float size=scale*(1-.38f*u*u);
                        f.transform.localScale=new Vector3(-size,size,1);
                        f.SetAlpha(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1,u)));
                    }, Ease.Linear).OnComplete(()=> { if (f!=null) Object.Destroy(f.gameObject); });
                    break;
                default:
                    if (a!=null && effect!=Effect.Burn)
                    {
                        a.Hurt=1;
                        a.Weight.Speed+=Mathf.Min(440,200+amount*2)/e.Mass;
                        a.Turn.Speed+=190/e.Mass;
                    }
                    bool bump=effect==Effect.Bump || effect==Effect.Crash;
                    if (effect==Effect.Crash)
                    {
                        collisions++;
                        announce.text = collisions>1 ? $"{smashCall}   ·   {collisions} hits" : smashCall;
                        shout = .66f;
                        impactSlow = Mathf.Max(impactSlow,.029f);
                        GameRoot.I.Kick(3,1);
                    }
                    if (effect!=Effect.Burn)
                    {
                        if (bump) Fx.Stab(World,x,y,1,e.Cursed ? 0xb7a6ff : 0xffd69b);
                        else Fx.HitSparks(World,x,y,e.Cursed,false);
                        if (e.Burn>0 && !bump) Fx.ElementBurst(World,x,y,"fire",.38f);
                        if (bump) Fx.Shockwave(World,x,y,0xffdf8d,1.15f,.78f);
                        Sfx.Play("hit");
                    }
                    Ui.FloatText(HudX(x),HudY(y),amount.ToString(),bump ? Brass : e.Burn>0 ? Design.Hex(0xffc478) : Cream,
                        effect==Effect.Burn ? 17 : bump ? 31 : 26);
                    break;
            }
        }
    }
}
