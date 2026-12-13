// Paper coordinates are in sprite heights. Right, up, towards camera.
// Tick at 240 Hz and rebuild the clipped polygons once per displayed frame.
using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using Matrix = System.Numerics.Matrix4x4;

namespace Drakepg
{
    internal sealed class PressFold
    {
        public struct Corner
        {
            public V Point;
            public float U,V;
            public Corner(System.Numerics.Vector3 p, float u, float v) { Point=p; U=u; V=v; }
            public static Corner Lerp(Corner a,Corner b,float s) => new Corner(System.Numerics.Vector3.Lerp(a.Point,b.Point,s),a.U+(b.U-a.U)*s,a.V+(b.V-a.V)*s);
        }
        // Each angle is driven by an angular spring with a dissipative stop against the stack.
        struct Fold
        {
            public V N;
            public float Offset,Angle,Rate,Polarity;
            public Matrix Bend;
            public Fold(float x,float y,float off,float sign) { N=V.Normalize(new V(x,y,0));Offset=off;Polarity=sign;Angle=Rate=0;Bend=Matrix.Identity; }
            public void Step(float dt,float rest,float stiffness,float damping,float limit)
            {
                Rate+=dt*((rest-Angle)*stiffness*stiffness-2*damping*stiffness*Rate);
                Angle+=Rate*dt;
                if(Angle>limit) { Angle=limit; Rate*=-.19f; }
                if(Angle<-.11f) { Angle=-.11f; Rate*=-.22f; }
                // Cache the hinge transform for all support samples and polygon vertices.
                Bend=Matrix.CreateFromAxisAngle(new V(N.Y,-N.X,0),Angle*Polarity);
                Bend.Translation=N*Offset-V.TransformNormal(N*Offset,Bend);
            }
        }
        public const float StepTime=1f/240;
        readonly Fold[] folds;
        readonly V[] hull;
        readonly float width;
        public float X {get; private set;}
        public float Y {get; private set;}
        public float Spin {get; private set;}
        public float LandingTime {get; private set;} = -1;
        public float FirstContact {get; private set;} = -1;
        public float FinalContact {get; private set;} = -1;
        public float Time => count*StepTime;
        public float StackHeight {get; private set;}
        int count;
        float vx,vy,rotationSpeed,roll,tilt,pressure=1;
        float lastThump=-1, recoil, recoilSpeed, contactX;
        V centre;
        Matrix rotation = Matrix.Identity;
        readonly List<Corner[]> pool=new List<Corner[]>();
        readonly List<int> sizes=new List<int>();
        int used;
        public readonly List<Corner> Triangles=new List<Corner>(400);
        const float Slap=3.111f;
        public PressFold(float aspect, V[] support=null)
        {
            width=aspect;
            hull=support ?? Box(aspect);
            folds=new[]{new Fold(-1,.34f,.204f*width,1),new Fold(1,-.15f,.239f*width,-1),
                new Fold(.22f,1,.173f,1),new Fold(-.40f,-1,.19f,-1),new Fold(.93f,.41f,.034f,1),
                new Fold(-.44f,.98f,.062f,-1),new Fold(-.76f,-.5f,.104f,1)};
            for(int i=0;i<128;i++){ pool.Add(new Corner[16]); sizes.Add(0); }
            Rebuild();
        }
        static V[] Box(float w)
        {
            var a=new V[48];
            for(int i=0;i<12;i++)
            {
                float t=i/11f-.5f;
                a[i]=new V(t*w,.5f,0);a[i+12]=new V(t*w,-.5f,0);
                a[i+24]=new V(-w*.5f,t,0);a[i+36]=new V(w*.5f,t,0);
            }
            return a;
        }
        public void Tap(float strength, float tiltAtHit)
        {
            if(FinalContact>=0) return;
            // The last live crease is the first hinge of the finish. Do not reset a moving sheet.
            if (FirstContact<0 || Time-FirstContact>.32f)
                folds[0]=new Fold(-1,tiltAtHit,.204f*width,1);
            pressure=strength;
            FirstContact=Time; vx=1.45f*strength; vy=.69f*strength; rotationSpeed=-1.24f*strength;
            folds[0].Rate=41*strength; recoilSpeed=-1.4f*strength;
        }
        public void Crush()
        {
            if(FinalContact>=0) return;
            FinalContact=Time;
            vx=2.16f; vy=2.35f; rotationSpeed=-2.51f; folds[0].Rate=12.4f;
            recoilSpeed=-2.15f;
        }
        public void Tick()
        {
            count++;
            float t=Time-FinalContact;
            if(FinalContact<0 && FirstContact<0) return;
            bool finish=FinalContact>=0;
            if(finish && t<.046f) return;
            const float dt=StepTime;
            if(!finish)
            {
                float at=Time-FirstContact;
                // The first flap bends and comes back, retaining a shallow crease.
                folds[0].Step(dt,pressure*(at<.069f?1.38f:.115f),at<.069f?32:17,.55f,1.91f);
                folds[1].Step(dt,at<.108f?.32f*pressure:0,26,.54f,.56f);
                vx+=(-93*X-15*vx)*dt;
                rotationSpeed+=(-97*Spin-11*rotationSpeed)*dt;
            }
            else
            {
                for(int i=0;i<folds.Length;i++)
                {
                    if(i==0 || folds[i-1].Angle>=(i>4?1.67f:2.84f) || folds[i].Angle>.35f)
                    {
                        float rest=i==4?2.42f:i==5?2.02f:i==6?1.21f:Slap;
                        folds[i].Step(dt,rest,i>3?23f:23f+i*1.1f,i>3?.47f:.52f,Slap);
                    }
                }
                vx*=.993f;
                rotationSpeed*=.997f;
            }
            X+=vx*dt; Spin+=rotationSpeed*dt;
            recoilSpeed+=(-310*recoil-19*recoilSpeed)*dt;
            recoil+=recoilSpeed*dt;
            float close=folds[4].Angle/Slap;
            roll=.14f*folds[0].Angle-.18f*folds[1].Angle+close*.28f+folds[5].Angle*.32f;
            tilt=recoil+.07f*folds[2].Angle+.45f*close-.62f*folds[6].Angle;
            vy-=8.85f*dt; Y+=vy*dt;
            // Collide the transformed silhouette with the floor, then let the folded packet settle.
            rotation=Matrix.CreateRotationY(roll)*Matrix.CreateRotationX(tilt)*Matrix.CreateRotationZ(Spin);
            Bounds(out float bottom,out float top);
            StackHeight=top-bottom;
            if(Y+bottom<0)
            {
                Y=-bottom;
                if(vy < -.32f && finish && Time-lastThump>.084f)
                {
                    if(LandingTime<0) LandingTime=Time;
                    lastThump=Time; vy*=-.295f; vx*=.67f;
                    rotationSpeed=Math.Max(-9f,Math.Min(9f,rotationSpeed*.56f+contactX*52f));
                    folds[6].Rate-=12.5f; folds[5].Rate-=6.5f;
                }
                else vy=Math.Max(0,vy);
                if(finish)
                {
                    float grip=Time-LandingTime>.47f?.74f:.982f;
                    rotationSpeed=grip*(rotationSpeed+contactX*dt*304);
                    vx=vx*.91f-rotationSpeed*.006f;
                }
            }
        }
        V Rotate(V p) => V.TransformNormal(p,rotation);
        static V Hinge(V p,in Fold f) => V.Transform(p,f.Bend);
        V Form(V p)
        {
            for (int i=0;i<folds.Length;i++)
            {
                ref var f=ref folds[i];
                if(Math.Abs(f.Angle)>.00001f && V.Dot(p,f.N)>f.Offset) p=Hinge(p,f);
            }
            return p;
        }
        void Bounds(out float min,out float max)
        {
            centre=V.Zero;
            for(int i=0;i<7;i++)for(int j=0;j<7;j++)
                centre+=Form(new V((i-3)*width/7,(j-3)/7f,0))/49;
            min=100;max=-100;
            foreach(V point in hull)
            {
                var rotated=Rotate(Form(point)-centre);
                if(rotated.Y<min) {min=rotated.Y; contactX=rotated.X;}
                max=Math.Max(max,rotated.Y);
            }
        }
        void Cut(Fold f)
        {
            // Clip each planar polygon on the crease, interpolate printed UVs, rotate only the moving half.
            int n=used;
            for(int k=0;k<n;k++)
            {
                var old=pool[k]; int cnt=sizes[k];
                int na=0,nb=0;
                Corner a=old[cnt-1];
                float da=V.Dot(a.Point,f.N)-f.Offset;
                for(int j=0;j<cnt;j++)
                {
                    var b=old[j]; float db=V.Dot(b.Point,f.N)-f.Offset;
                    if((da<0 && db>0)||(da>0 && db<0))
                    {
                        var c=Corner.Lerp(a,b,da/(da-db));
                        left[na++]=right[nb++]=c;
                    }
                    if(db<=0)left[na++]=b;
                    if(db>=0)right[nb++]=b;
                    a=b; da=db;
                }
                if(na>=3){Array.Copy(left,old,na);sizes[k]=na;}
                if(nb>=3)
                {
                    int z=na>=3?used++:k;
                    var dest=pool[z]; sizes[z]=nb;
                    for(int i=0;i<nb;i++)
                    {
                        var p=right[i];
                        p.Point=Hinge(p.Point,f);
                        dest[i]=p;
                    }
                }
            }
        }
        readonly Corner[] left=new Corner[16],right=new Corner[16];
        public void Rebuild()
        {
            used=1;
            var m=pool[0];
            float w=width*.5f;
            m[0]=new Corner(new V(-w,-.5f,0),0,0);
            m[1]=new Corner(new V(w,-.5f,0),1,0);
            m[2]=new Corner(new V(w,.5f,0),1,1);
            m[3]=new Corner(new V(-w,.5f,0),0,1);
            sizes[0]=4;
            foreach(var f in folds) if(Math.Abs(f.Angle)>.00001f)Cut(f);
            if(FirstContact<0 && FinalContact<0) {Y=.5f; StackHeight=1;}
            Triangles.Clear();
            for(int k=0;k<used;k++)
            {
                var p=pool[k];
                for(int j=0;j<sizes[k];j++)p[j].Point=Rotate(p[j].Point-centre)+new V(X,Y,0);
                for(int j=2;j<sizes[k];j++) {Triangles.Add(p[0]);Triangles.Add(p[j-1]);Triangles.Add(p[j]);}
            }
        }
    }
}