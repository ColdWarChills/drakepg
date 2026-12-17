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
        sealed class Actor
        {
            public Figure Fig;
            public VisualElement Meter, Life;
            public Label Status;
            public Transform Shadow;
            public float PreviousX, Hurt, Strike;
        }
        const float Ground = BlockStage.Ground;
        readonly Dictionary<Foe, Actor> actors = new Dictionary<Foe, Actor>();
        readonly Dictionary<Ally, Figure> spirits = new Dictionary<Ally, Figure>();
        readonly Dictionary<Shot, Transform> bolts = new Dictionary<Shot, Transform>();
        readonly List<Shot> expired = new List<Shot>();
        readonly List<Ally> faded = new List<Ally>();
        Figure hero;
        DollHero doll;
        Color light;
        float attack, recoil, shout;
        VisualElement bars;
        Transform shield;

        void MakeStage()
        {
            light = BlockStage.Spire(World, Run.Floor == 3 ? 11 : 1, Run.Floor == 3 ? 83 : 153).light;
            var p = OpeningRun.NewMage();
            (hero,doll) = BlockStage.Hero(World,p,167,light);
            hero.SetScale(Mathf.Min(1,221/hero.TopY));
            hero.SetFeet(167,Ground);
            bars = Ui.Rect(Root,0,0,1280,720,Color.clear);
            worn = new ClimbMask(Root,167,Ground-hero.TopY*.82f,76,0);
            worn.style.opacity = 0;
            shield = new GameObject("Guard").transform;
            shield.SetParent(World,false);
            Piece(shield,"crescent_rim",0xffedc4,0,0,1.22f,1.78f,0);
            Piece(shield,"crescent",0x228d88,0,0,1.22f,1.78f,1);
            Piece(shield,"crescent_core",0x91f9fa,0,0,1.22f,1.78f,2);
            Piece(shield,"star4",0xffdda1,72,0,.8f,1.4f,3);
            shield.position = Design.World(216,Ground-101);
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
            worn.Kind = kind;
            worn.style.scale = new Scale(Vector3.one*(.92f+size*.095f));
            doll?.Play(kind==Bow ? "attack" : "cast");
            Sfx.Play(kind==Bow ? "whoosh" : "swish");
            if (size==3) Fx.Shockwave(World,201,Ground-105,Tints[kind],1,.85f);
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
            float px = 167 + 26*Mathf.Sin(attack/.39f*Mathf.PI) - recoil*32;
            hero.SetFeet(px,Ground);
            worn.style.left = px+8;
            worn.style.opacity = Mathf.Clamp01(attack*6);
            foreach (var e in Run.Pack) Pose(e,dt);
            Allies(dt);
            bool fighting = Run.State == Phase.Fighting;
            foreach (var s in Run.Shots)
            {
                if (!fighting || s.Wait>0) continue;
                if (!bolts.TryGetValue(s,out var t)) bolts[s]=t=Projectile(s);
                float u = (s.X-s.From)/1000f;
                float arc = s.Kind==Bow ? 25 : 48;
                float y = Mathf.Lerp(Ground-118,Ground-69,u)-Mathf.Sin(u*Mathf.PI)*arc;
                t.position = Design.World(s.X,y);
                t.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(arc*Mathf.PI*Mathf.Cos(u*Mathf.PI)-49,1000)*Mathf.Rad2Deg);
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
                Status=Ui.Text(bar,46,-15,"",15,Cream,true,.5f,.5f,stroke:true) };
        }

        void Pose(Foe e,float dt)
        {
            if (!actors.TryGetValue(e,out var a)) actors[e]=a=SpawnActor(e);
            Figure f = a.Fig;
            a.Hurt = Mathf.Max(0,a.Hurt-dt*5);
            a.Strike = Mathf.Max(0,a.Strike-dt*3);
            float progress = e.Winding / Windup;
            float gather = Mathf.SmoothStep(0,1,progress*1.3f);
            float leap = Mathf.Sin(a.Strike*Mathf.PI);
            float travel = Mathf.Max(0,a.PreviousX-e.X);
            float speed = dt>0 ? Mathf.Clamp01(travel/dt/95) : 0;
            float hop = Mathf.Abs(Mathf.Sin(e.X*.032f + e.Id))*speed*5;
            float feet = Ground - e.Id%3*9;
            // Pull back, then cross the last gap in the final part of the readable wind-up.
            float drive = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1,progress));
            float x = e.X + gather*19 - drive*84 - leap*115 + a.Hurt*13;
            f.SetFeet(x,feet);
            f.Order = Design.Depth(Ground)-e.Id;
            f.ArtRoot.localPosition = new Vector3(0,(hop+e.Height+leap*12)/(100*f.transform.localScale.y),0);
            f.ArtRoot.localRotation = Quaternion.Euler(0,0,Mathf.Min(40,e.Velocity*.04f)+a.Hurt*8+gather*7-leap*14);
            if (a.Shadow!=null) a.Shadow.localScale = new Vector3(
                f.DrawnWidth*.7f/64 * Mathf.Clamp01(1-e.Height/145),26f/64,1);
            f.Monster?.Pose(dt,travel,f.TopY,gather*(1-drive),Mathf.Max(drive,leap),a.Hurt,false);
            a.PreviousX = e.X;
            f.SetTint(a.Hurt>.68f ? new Color(1.7f,1.5f,1.25f) : e.Burn>0 ? new Color(1.3f,.78f,.6f) :
                e.Cursed ? new Color(.86f,.77f,1.25f) : Color.white);
            Ui.Place(a.Meter,x-47,feet-f.TopY-e.Height-22);
            a.Life.style.width = 88*e.Hp/(float)e.Full;
            a.Status.text = e.Burn>0 ? (e.Cursed ? "Burn + Curse" : "Burn") : e.Cursed ? "Curse" : "";
            a.Status.style.unityTextOutlineWidth = 2;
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
                fig.SetFeet(256+i*65+strike*18,Ground+12-i*9);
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
                case Effect.Guarded:
                    impactSlow = .22f;
                    Fx.Deflect(World,277,Ground-96,1,0x93f6ec);
                    GameRoot.I.Kick(6,-2);
                    announce.text = "COUNTER";
                    shout = .78f;
                    break;
                case Effect.Hurt:
                    if (a!=null) a.Strike=1;
                    recoil=1;
                    doll?.Play(Run.Health==0?"die":"hit");
                    Fx.ClawMarks(World,178,Ground-96,-1,0xffab7b);
                    GameRoot.I.Kick(-6,1);
                    Ui.FloatText(165,Ground-170,"-"+amount,Design.Hex(0xffcfac),36);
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
                    Fx.DeathPoof(World,x,y,0xffdc9e);
                    if (a==null) break;
                    actors.Remove(e);
                    a.Meter.RemoveFromHierarchy();
                    var f = a.Fig;
                    if (a.Shadow!=null) a.Shadow.gameObject.SetActive(false);
                    float scale=f.transform.localScale.y;
                    Vector2 origin=f.Feet;
                    float dir=e.Id%2==0?1:-1;
                    Anim.Float(0,1,.46f,u=>
                    {
                        if (f==null) return;
                        f.SetFeet(origin.x+95*u,origin.y-260*u*(1-u));
                        f.ArtRoot.localRotation=Quaternion.Euler(0,0,dir*140*u);
                        f.transform.localScale=new Vector3(-scale*(1-u),scale*(1-u*u),1);
                        f.SetAlpha(1-u*u);
                    }, Ease.Linear).OnComplete(()=> { if (f!=null) Object.Destroy(f.gameObject); });
                    break;
                default:
                    if (a!=null && effect!=Effect.Burn) a.Hurt=1;
                    bool bump=effect==Effect.Bump;
                    if (effect!=Effect.Burn)
                    {
                        Fx.HitSparks(World,x,y,e.Cursed,bump);
                        if (e.Burn>0) Fx.ElementBurst(World,x,y,"fire",.38f);
                        if (bump) Fx.Shockwave(World,x,y,0xffdf8d);
                        Sfx.Play("hit");
                    }
                    Ui.FloatText(x,y,amount.ToString(),bump ? Brass : e.Burn>0 ? Design.Hex(0xffc478) : Cream,
                        effect==Effect.Burn ? 17 : 26,bump ? "Collision":null);
                    break;
            }
        }
    }
}
