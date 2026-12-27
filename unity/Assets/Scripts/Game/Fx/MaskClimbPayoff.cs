using System.Collections.Generic;
using System.Threading.Tasks;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The look pass of 2026-12-19, shots and payoffs. Every shot is five layers on the dark stage: a wide coloured glow,
    // its body, a white-hot core, a streak with afterimages that bend with the arc, and its light on the floor. A pair or
    // a triple ends in its mask's own moment: Fire bursts in crimson rings and embers (the triple flies as the lab
    // Fireball), the Ranger calls spears down from the sky, the Necromancer opens a sigil under the pack with mist and
    // rising souls. A triple also lifts the mask's big ghost behind the hero. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        sealed class ShotLook
        {
            public Transform Trail;
            public SpriteRenderer Floor;
            public readonly SpriteRenderer[] Echo = new SpriteRenderer[Echoes];
            public readonly Vector2[] Past = new Vector2[Echoes];
            public int Count, Head;
            public Vector2 Last, BallAt;
            public float Travel, ShedEvery, Born, BallT0;
            public long[] Bits;
            public FxLab.Panel Ball;
            public bool Placed, Stopped;
            // The paper floor's shot (MaskClimbCuts.cs): its pieces, its lamp, and the cut it leaves in the floor.
            public bool Paper;
            public int Kind, TrackKind = -1;
            public float TrackWide;
            public readonly List<ShotPart> Parts = new List<ShotPart>();
            public SpriteRenderer Dart;
            public PaperLight.Lamp Lamp;
            // The thing on the road it took along, and its place among those that hang at the light's end (MaskClimbThings.cs).
            public Thing Carried;
            public int Hang = -1;
            public CutPiece Track;
            public Vector2 TrackFrom, Leg;
        }

        const int Echoes = 4;
        const float BallK = 300;
        static readonly long[] Embers = { 0xff5a1e, 0xffb347, 0x3a1410, 0x1c0c08 };
        static readonly long[] Ice = { 0xd8f8ff, 0x62dcff, 0xffffff, 0x1d6f93 };
        static readonly long[] Souls = { 0xd6c8ff, 0x8a52ff, 0xf2ecff, 0x2a1450 };
        readonly HashSet<Shot> paid = new HashSet<Shot>();
        float lastPayoff = -9;

        // --- The shot ---

        Transform Projectile(Shot s,out ShotLook look)
        {
            if (place != null && cuts != null) return PaperShot(s,out look);
            var root = new GameObject("Mask shot").transform;
            root.SetParent(World,false);
            bool ally = s.Caster != null, fire = Has(s.Effects,Fire), dead = Has(s.Effects,Dead);
            long tint = ally ? 0xb89cff : ShotTint(s.Kind);
            look = new ShotLook
            {
                Born = Run.ClimbTime,
                Bits = ally ? Souls : BitsOf(s.Kind),
                ShedEvery = ally ? 0 : s.Size == 3 ? 60 : s.Size == 2 ? 105 : 0,
            };
            bool ball = !ally && s.Kind == Fire && s.Size == 3 && !BallInFlight();
            int o = Fx.OrderFx;
            Glow(root,Fx.Tex.Soft,-8,0,tint,ball ? .45f : .7f,ally ? 82 : 120+26*s.Size,ally ? 46 : 62+12*s.Size,o);
            Glow(root,Fx.Tex.Streak,ally ? -48 : -84,0,tint,.85f,ally ? 120 : 210+30*s.Size,ally ? 14 : 22+4*s.Size,o+1);
            Glow(root,Fx.Tex.Streak,ally ? -30 : -52,0,0xffffff,.8f,ally ? 70 : 120+16*s.Size,ally ? 5 : 7+s.Size,o+2);
            if (!ball)
            {
                if (!ally && PaintedShot(root,s.Kind)) { }
                else if (ally)
                {
                    Piece(root,"crescent",0x9a6bff,0,0,.9f,1.3f,3);
                    Piece(root,"crescent_core",0xffffff,0,0,.9f,1.3f,4);
                }
                else if (s.Kind == Bow) Piece(root,"ranger_arrow",0xffffff,0,0,1.12f,1.12f,4);
                else if (s.Kind >= Thorn) NewShotPiece(root,s.Kind);
                else if (s.Kind == Fire)
                {
                    Piece(root,"lens",0xb8201c,-14,0,1.7f,2.6f,3);
                    Piece(root,"lens",0xff7a26,-8,0,1.3f,1.8f,4);
                    Piece(root,"lens",0xffd45a,-2,0,.9f,1.05f,5);
                }
                else
                {
                    Piece(root,"crescent_rim",0xe9dcff,0,0,1.05f,1.5f,3);
                    Piece(root,"crescent",0x7d45f0,0,0,1.05f,1.5f,4);
                    Piece(root,"crescent_core",0xd8c4ff,0,0,1.05f,1.5f,5);
                }
                // A gift rides along in its own colour.
                if (fire && s.Kind != Fire) Glow(root,Fx.Tex.Soft,-26,0,0xff7a2a,.6f,70,34,o+2);
                if (dead && s.Kind != Dead && !ally) Glow(root,Fx.Tex.Soft,-26,0,0xa47cff,.6f,70,34,o+2);
                if (!ally) GiftGlows(root,s,o+2);
                Glow(root,Fx.Tex.Soft,ally ? 0 : 8,0,0xffffff,.95f,ally ? 26 : 30+6*s.Size,ally ? 20 : 24+4*s.Size,o+6);
            }
            float scale = .8f + s.Size*.18f;
            // A chained cast is a bigger shot in the chain's own pink, bigger with every link.
            if (s.Links > 0)
            {
                int links = Mathf.Min(s.Links,6);
                scale *= 1 + .13f*links;
                Glow(root,Fx.Tex.Soft,-14,0,0xff3d8c,.75f,170+22*links,90+14*links,o-1);
                Glow(root,Fx.Tex.Streak,-110,0,0xff5c9e,.9f,260+34*links,30+6*links,o-1);
            }
            root.localScale = new Vector3(scale,scale,1);
            // On a lit painting the same light would bleach the masks it passes.
            if (!PaperLook)
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>())
                    if (r.sharedMaterial == GlowMaterial) { var c = r.color; c.a *= .5f; r.color = c; }
            // The trail and the floor light stay level and unscaled: they live beside the shot, not on it.
            var trail = new GameObject("Mask shot trail").transform;
            trail.SetParent(World,false);
            look.Trail = trail;
            look.Floor = Glow(trail,Fx.Tex.Soft,0,0,tint,0,ally ? 120 : 200+40*s.Size,ally ? 16 : 24+4*s.Size,Under-300);
            for (int i = 0; i < Echoes; i++)
            {
                float k = 1-i/(float)Echoes;
                var echo = Glow(trail,Fx.Tex.Soft,0,0,tint,(PaperLook ? .42f : .24f)*k,(ally ? 40 : 54+10*s.Size)*(.5f+.5f*k),(ally ? 30 : 40+8*s.Size)*(.5f+.5f*k),o-1);
                echo.enabled = false;
                look.Echo[i] = echo;
            }
            if (ball)
            {
                look.Ball = FxLab.Spawn("Fireball",World,o+3);
                if (look.Ball != null)
                {
                    look.Ball.Bright = FxLab.TrialBright;
                    look.Ball.Floor = FxLab.TrialFloor;
                    look.Ball.Edge = .08f;
                    look.BallT0 = Random.Range(0,20f);
                    Sfx.Play("fireball");
                }
            }
            return root;
        }

        static readonly Dictionary<string,Sprite> shotArt = new Dictionary<string,Sprite>();

        /// <summary>The painted thing a mask throws (the painted places only), over the shot's white core; false = its cut-paper piece.</summary>
        static bool PaintedShot(Transform root,int kind)
        {
            var sprite = ShotArt(kind);
            if (sprite == null) return false;
            var go = new GameObject("painted");
            go.transform.SetParent(root,false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = Fx.OrderFx+7;
            return true;
        }

        /// <summary>The picture of what this mask throws; null = none, or the paper look. Loaded as the climb opens (Warm).</summary>
        static Sprite ShotArt(int kind)
        {
            string key = kind == Bow ? "ui_climb_shot_ranger" : kind == Thorn ? "ui_climb_shot_thorn" : kind == Frost ? "ui_climb_shot_frost"
                : kind == Stone ? "ui_climb_shot_stone" : kind == Shell ? "ui_climb_shot_shell" : null;
            if (PaperLook || key == null) return null;
            if (!shotArt.TryGetValue(key,out var sprite) || sprite == null)
            {
                var art = Art.Has(key) ? Art.Get(key) : null;
                if (art == null) return null;
                float wide = kind == Stone || kind == Shell ? 58 : 122;
                sprite = Sprite.Create(art.texture,art.textureRect,new Vector2(.5f,.5f),art.textureRect.width/(wide/Design.PixelsPerUnit),0,SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.DontSave;
                shotArt[key] = sprite;
            }
            return sprite;
        }

        bool BallInFlight()
        {
            foreach (var b in bolts.Values)
                if (b.Look?.Ball != null && b.Look.Ball.Alive) return true;
            return false;
        }

        /// <summary>After the shot is moved for this frame: the afterimages, the floor light, shreds and the Fireball follow.</summary>
        void Placed(Bolt b,float floor)
        {
            var look = b.Look;
            if (look == null || b.Art == null) return;
            if (look.Paper) { PaperPlaced(b,floor); return; }
            var at = Design.FromWorld(b.Art.position);
            if (!look.Placed)
            {
                look.Placed = true;
                look.Last = at;
                for (int i = 0; i < Echoes; i++) look.Past[i] = at;
            }
            float moved = Vector2.Distance(at,look.Last);
            if (moved >= 22)
            {
                look.Head = (look.Head+1)%Echoes;
                look.Past[look.Head] = look.Last;
                look.Last = at;
                look.Count = Mathf.Min(Echoes,look.Count+1);
                look.Travel += moved;
            }
            for (int i = 0; i < Echoes; i++)
            {
                var echo = look.Echo[i];
                bool on = i < look.Count;
                echo.enabled = on;
                if (on)
                {
                    var p = look.Past[(look.Head-i+Echoes)%Echoes];
                    echo.transform.position = Design.World(p.x,p.y);
                }
            }
            float high = Mathf.Clamp01((floor-at.y)/260);
            look.Floor.transform.position = Design.World(at.x,floor-5);
            var c = look.Floor.color;
            c.a = .4f*(1-.6f*high);
            look.Floor.color = c;
            if (look.ShedEvery > 0 && look.Travel >= look.ShedEvery)
            {
                look.Travel -= look.ShedEvery;
                Shed(at.x-18,at.y,1,-90,60,look.Bits,true,floor);
            }
            if (look.Ball != null) FollowBall(look,at,floor);
        }

        void FollowBall(ShotLook look,Vector2 at,float floor)
        {
            var panel = look.Ball;
            if (!panel.Alive) return;
            float time = look.BallT0+(Run.ClimbTime-look.Born);
            panel.Time = time;
            panel.Alpha = Mathf.Clamp01((Run.ClimbTime-look.Born)/.08f);
            // The ball's core sits on the shot; the rest of its card hangs round it.
            var core = FxLab.Project(BlockEffects.FireballCore(time));
            var target = new Vector2(at.x-core.x*BallK,at.y+core.y*BallK);
            float below = (floor-target.y)/BallK;
            panel.FloorY = FxLab.FloorFor(below);
            panel.View = new Vector4(-.95f,Mathf.Min(-.5f,-below-.3f),.95f,.62f);
            panel.Place(target,BallK);
            look.BallAt = target;
        }

        void Retire(Shot s,Bolt b)
        {
            paid.Remove(s);
            if (b.Art != null) Object.Destroy(b.Art.gameObject);
            var look = b.Look;
            if (look == null) return;
            if (look.Paper) { PaperRetire(look); return; }
            if (look.Trail != null) Object.Destroy(look.Trail.gameObject);
            var ball = look.Ball;
            if (ball == null || !ball.Alive) return;
            // It goes out where it struck, under the burst, in a few frames.
            float t0 = ball.Time;
            var at = look.BallAt;
            Anim.Float(0,1,.12f,v =>
            {
                if (!ball.Alive) return;
                ball.Time = t0+v*.12f;
                ball.Alpha = 1-v;
                ball.Place(at,BallK);
            },Ease.QuadOut).OnComplete(ball.Done);
        }

        /// <summary>The shot that made this hit (it is still among the bolts while its events are read), or null.</summary>
        Shot Source(Effect effect,Foe e)
        {
            if (effect != Effect.Hit && effect != Effect.Smash && effect != Effect.Reverse) return null;
            if (Run.Leaps && effect == Effect.Hit) return e.By;
            Shot best = null;
            float gap = 140;
            foreach (var s in bolts.Keys)
            {
                bool mine = effect == Effect.Hit ? s.Aim == null && s.Struck.Contains(e.Id) : s.Aim == e;
                if (!mine) continue;
                float d = Mathf.Abs(s.X-e.X);
                if (d < gap) { gap = d; best = s; }
            }
            return best;
        }

        /// <summary>True once per shot: its first hit gets the full stop, the rest of its pierce only a tick.</summary>
        bool FirstHit(Shot s)
        {
            if (s == null || !bolts.TryGetValue(s,out var b) || b.Look == null || b.Look.Stopped) return false;
            b.Look.Stopped = true;
            return true;
        }

        static SpriteRenderer Glow(Transform parent,Fx.Tex tex,float x,float y,long color,float alpha,float w,float h,int order)
        {
            var go = new GameObject("glow");
            go.transform.SetParent(parent,false);
            go.transform.localPosition = new Vector3(x,-y,0)/Design.PixelsPerUnit;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Fx.Get(tex);
            r.sharedMaterial = GlowMaterial;
            Fx.BindTexture(r);
            r.color = Design.Hex(color,alpha);
            r.sortingOrder = order;
            Size(r,w,h);
            return r;
        }

        static void Size(SpriteRenderer r,float w,float h)
        {
            var b = r.sprite.bounds.size;
            r.transform.localScale = new Vector3(w/(b.x*Design.PixelsPerUnit),h/(b.y*Design.PixelsPerUnit),1);
        }

        /// <summary>A light that swells by `grow` and fades over `seconds` of fight time (a hit stop holds it).</summary>
        void Bloom(float x,float y,Fx.Tex tex,long color,float alpha,float w,float h,float seconds,float grow,int order)
        {
            // On the paper floor light falls on the paper instead of lying over it.
            if (place != null) { PaperLight.Flash(new Vector2(x,y),Design.Hex(color),alpha*.8f,Mathf.Max(60,w*.45f),seconds,40); return; }
            var r = Glow(World,tex,0,0,color,alpha,w,h,order);
            var t = r.transform;
            t.position = Design.World(x,y);
            var start = t.localScale;
            Anim.Float(0,1,seconds,u =>
            {
                if (r == null) return;
                float k = Mathf.Lerp(1,grow,1-(1-u)*(1-u));
                t.localScale = new Vector3(start.x*k,start.y*k,1);
                r.color = Design.Hex(color,alpha*(1-u)*(1-.5f*u));
            },Ease.Linear).OnComplete(() => { if (r != null) Object.Destroy(r.gameObject); });
        }

        // --- Payoffs: what a pair or triple of each mask does on the dark stage ---

        void Payoff(Shot s,float x,float y)
        {
            if (s.Caster != null || s.Size < 2 || !paid.Add(s)) return;
            // A volley of three arrows is one payoff, not three.
            if (Mathf.Abs(Run.ClimbTime-lastPayoff) < .2f) return;
            lastPayoff = Run.ClimbTime;
            bool big = s.Size == 3;
            if (place != null) { PaperBlow(s.Kind,x,y,s.Size); return; }
            if (s.Kind == Fire) FirePayoff(x,y,big);
            else if (s.Kind == Bow) SkyVolley(x,big);
            else if (s.Kind == Dead) SigilPayoff(x,big);
            else NewPayoff(s.Kind,x,y,big);
        }

        void FirePayoff(float x,float y,bool big)
        {
            if (place != null) { PaperBlow(Fire,x,y,big ? 3 : 2); return; }
            BoomAt(x,y,new long[] { 0xc8141e,0xff5a1e,0xffb347,0xfff0b0 });
            RingAt(x,y,0xff3a2a,big ? 2.9f : 2f,.6f);
            RingAt(x,hitFloor-8,0xff9a3a,big ? 3.8f : 2.6f,.2f);
            Bloom(x,y,Fx.Tex.Soft,0xffffff,.9f,big ? 220 : 150,big ? 220 : 150,.2f,1.5f,Fx.OrderFx+8);
            Bloom(x,y,Fx.Tex.Soft,0xff4a1a,.75f,big ? 620 : 400,big ? 420 : 280,.55f,1.2f,Fx.OrderFx-3);
            Bloom(x,hitFloor-6,Fx.Tex.Soft,0xff5a1e,.6f,big ? 700 : 420,big ? 70 : 46,.9f,1.1f,Under-300);
            if (big) Fx.PaperEmbers(World,x,y);
            ElementAt(x,y,"fire",big ? 1 : .7f);
            Shed(x,y,big ? 16 : 8,420,760,Embers);
            Sfx.Play("explode",big ? .9f : 1.05f);
        }

        void SkyVolley(float x,bool big)
        {
            if (place != null) { PaperBlow(Bow,x,hitFloor-90,big ? 3 : 2); return; }
            int n = 0;
            if (big)
            {
                foreach (var e in Run.Pack)
                {
                    if (!e.Visible || e.Hp <= 0) continue;
                    var under = FloorOf(e);
                    Spear(under.x+Random.Range(-14f,14f),n*.05f,true,under.y);
                    if (++n >= 5) break;
                }
                if (SideView) Bloom(Mathf.Clamp(x+200,600,1300),40,Fx.Tex.Soft,0x62dcff,.35f,1100,300,.55f,1.1f,Under-310);
                else Bloom(x,view.Top+165,Fx.Tex.Soft,0x62dcff,.35f,1100,300,.55f,1.1f,Under-310);
            }
            for (int i = n; i < (big ? 3 : 2); i++) Spear(x+(i-.5f)*52+Random.Range(-10f,10f),.03f+i*.05f,big,hitFloor);
            Sfx.Play("gust",big ? .9f : 1.05f);
        }

        void Spear(float x,float delay,bool big,float floor)
        {
            // From above the top of the screen in every view.
            float top = SideView ? -180 : view.Top-55;
            Anim.After(delay,() =>
            {
                if (World == null) return;
                var root = new GameObject("sky spear").transform;
                root.SetParent(World,false);
                // The arrow art points right; turned a quarter it points down.
                root.localRotation = Quaternion.Euler(0,0,-90);
                float s = big ? 1.5f : 1.2f;
                root.localScale = new Vector3(s,s,1);
                Glow(root,Fx.Tex.Streak,-110,0,0x48d2ff,.9f,260,20,Fx.OrderFx+1);
                Glow(root,Fx.Tex.Streak,-70,0,0xffffff,.9f,150,6,Fx.OrderFx+2);
                Glow(root,Fx.Tex.Soft,-6,0,0x62dcff,.75f,90,46,Fx.OrderFx);
                if (!PaintedShot(root,Bow)) Piece(root,"ranger_arrow",0xffffff,0,0,1.12f,1.12f,4);
                float land = floor-26;
                root.position = Design.World(x,top);
                Anim.Float(0,1,.17f,u =>
                {
                    if (root != null) root.position = Design.World(x,Mathf.Lerp(top,land,u));
                },Ease.QuadIn).OnComplete(() =>
                {
                    if (root != null) Object.Destroy(root.gameObject);
                    if (World == null) return;
                    Bloom(x,floor-170,Fx.Tex.Soft,0x48d2ff,.75f,74,420,.32f,1.15f,Fx.OrderFx-3);
                    Bloom(x,floor-160,Fx.Tex.Soft,0xffffff,.9f,22,360,.2f,1.05f,Fx.OrderFx-2);
                    RingAt(x,floor-6,0x9ff0ff,big ? 1.5f : 1.1f,.25f);
                    SparkAt(x,floor-30,false,false,Ice);
                    DustAt(x,floor,2);
                    Shed(x,floor-20,3,0,420,Ice,false,floor);
                    GameRoot.I?.Kick(0,big ? 2.5f : 1.5f);
                });
            });
        }

        void SigilPayoff(float x,bool big)
        {
            if (place != null) { PaperBlow(Dead,x,hitFloor-90,big ? 3 : 2); return; }
            float sum = x, floor = hitFloor, cx;
            int n = 1;
            if (SideView)
            {
                foreach (var e in Run.Pack) if (e.Visible && e.Hp > 0) { sum += e.X; n++; }
                cx = Mathf.Clamp(sum/n,Front+120,1380);
                floor = Ground;
            }
            else
            {
                // Under the middle of the pack on the screen.
                foreach (var e in Run.Pack) if (e.Visible && e.Hp > 0) { var p = FloorOf(e); sum += p.x; floor += p.y; n++; }
                cx = sum/n;
                floor /= n;
            }
            float w = big ? 640 : 400;
            int under = Under-300;
            FinishArt();
            if (sigilSprite != null)
            {
                Circle(cx,floor-6,w,.3f,0xa070ff,.95f,big ? 1f : .75f,under,50);
                Circle(cx,floor-150-(big ? 40 : 0),w*.72f,1,0x9a6bff,.5f,big ? .9f : .65f,under-10,-35);
            }
            Bloom(cx,floor-130,Fx.Tex.Soft,0xffffff,.75f,big ? 230 : 160,big ? 230 : 160,.26f,1.35f,Fx.OrderFx-2);
            Bloom(cx,floor-120,Fx.Tex.Soft,0x8a52ff,.6f,w*1.3f,w*.8f,.7f,1.1f,under-20);
            for (int i = 0; i < (big ? 8 : 4); i++) Mist(cx,floor,i);
            int souls = 0;
            foreach (var e in Run.Pack)
            {
                if (!e.Visible || e.Hp <= 0) continue;
                var at = FloorOf(e);
                Wisp(at.x+Random.Range(-20f,20f),at.y-70,Random.Range(0,.15f));
                if (++souls >= (big ? 5 : 2)) break;
            }
            for (int i = 0; i < (big ? 4 : 2); i++) Wisp(cx+Random.Range(-w*.4f,w*.4f),floor-20,Random.Range(0,.3f));
            Shed(cx,floor-80,big ? 10 : 5,0,520,Souls,true,floor);
            Sfx.Play("void",big ? .85f : 1);
        }

        /// <summary>The sigil: pops open, turns, and fades. `squash` lays it flat on the floor (it turns in the floor's plane).</summary>
        void Circle(float x,float y,float w,float squash,long color,float alpha,float seconds,int order,float spin)
        {
            var plane = new GameObject("sigil").transform;
            plane.SetParent(World,false);
            plane.position = Design.World(x,y);
            plane.localScale = new Vector3(1,squash,1);
            var go = new GameObject("sigil art");
            go.transform.SetParent(plane,false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sigilSprite;
            r.sharedMaterial = GlowMaterial;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            float side = w/Design.PixelsPerUnit;
            Anim.Float(0,1,seconds,u =>
            {
                if (r == null) return;
                float t = u*seconds;
                float pop = t < .12f ? Mathf.Lerp(.55f,1.06f,t/.12f) : Mathf.Lerp(1.06f,1.1f,(t-.12f)/Mathf.Max(.01f,seconds-.12f));
                go.transform.localScale = new Vector3(side*pop,side*pop,1);
                go.transform.localRotation = Quaternion.Euler(0,0,spin*t);
                float a = t < .06f ? t/.06f : u < .55f ? 1 : 1-(u-.55f)/.45f;
                r.color = Design.Hex(color,alpha*a);
            },Ease.Linear).OnComplete(() => { if (plane != null) Object.Destroy(plane.gameObject); });
        }

        void Mist(float x,float floor,int i)
        {
            int side = i%2 == 0 ? 1 : -1;
            float reach = Random.Range(180f,320f)*side, x0 = x+Random.Range(-60f,60f);
            var r = Glow(World,Fx.Tex.Soft,0,0,0x8a6cff,0,160,46,Under-290);
            var t = r.transform;
            var start = t.localScale;
            Anim.Float(0,1,Random.Range(.8f,1.1f),u =>
            {
                if (r == null) return;
                float k = 1+.7f*u;
                t.position = Design.World(x0+reach*(1-(1-u)*(1-u)),floor-12-10*u);
                t.localScale = new Vector3(start.x*k,start.y*(1+.3f*u),1);
                r.color = Design.Hex(0x8a6cff,.34f*Mathf.Min(1,u*6)*(1-u));
            },Ease.Linear).OnComplete(() => { if (r != null) Object.Destroy(r.gameObject); });
        }

        void Wisp(float x,float y,float delay)
        {
            Anim.After(delay,() =>
            {
                if (World == null) return;
                var r = Glow(World,Fx.Tex.Soft,0,0,0xe6dcff,0,30,40,Fx.OrderFx-1);
                var core = Glow(r.transform,Fx.Tex.Soft,0,0,0xffffff,.9f,10,12,Fx.OrderFx);
                core.transform.localScale = new Vector3(.35f,.32f,1);
                var t = r.transform;
                float rise = Random.Range(170f,250f), seed = Random.Range(0,6f);
                Anim.Float(0,1,.85f,u =>
                {
                    if (r == null) return;
                    t.position = Design.World(x+Mathf.Sin(seed+u*7)*16,y-rise*(1-(1-u)*(1-u)));
                    r.color = Design.Hex(0xe6dcff,.85f*Mathf.Min(1,u*8)*(u < .6f ? 1 : (1-u)/.4f));
                    core.color = new Color(1,1,1,r.color.a);
                },Ease.Linear).OnComplete(() => { if (r != null) Object.Destroy(r.gameObject); });
            });
        }

        /// <summary>A triple lifts the mask's own big ghost behind the hero for a moment.</summary>
        void MaskGhost(int kind, float part = 1)
        {
            if (place != null) { PopUpFace(kind,part); return; }
            FinishArt();
            var face1 = FaceOf(kind);
            if (face1 == null) return;
            float side = 330*part;
            var at = MaskAt(kind);
            float x = at.x, y = at.y;
            int order = Under-400;
            var glow = Glow(World,Fx.Tex.Soft,0,0,Tints[kind],0,side*1.6f,side*1.4f,order-2);
            glow.transform.position = Design.World(x,y);
            var rim = GhostPart(face1,Fx.FillAdditiveMaterial,x,y,order-1);
            var face = GhostPart(face1,Fx.AlphaMaterial,x,y,order);
            Color tint = Design.Hex(Tints[kind]);
            Anim.Float(0,1,.6f,u =>
            {
                if (face == null) return;
                float pop = u < .14f ? Mathf.Lerp(.78f,1.08f,u/.14f) : Mathf.Lerp(1.08f,1.2f,(u-.14f)/.86f);
                float fade = u < .1f ? u/.1f : 1-Smooth(.1f,1,u);
                float k = side*pop/Design.PixelsPerUnit;
                face.transform.localScale = new Vector3(k,k,1);
                rim.transform.localScale = new Vector3(k*1.07f,k*1.07f,1);
                face.color = new Color(1,1,1,.4f*fade);
                rim.color = new Color(tint.r,tint.g,tint.b,.45f*fade);
                glow.color = new Color(tint.r,tint.g,tint.b,.32f*fade);
            },Ease.Linear).OnComplete(() =>
            {
                if (face != null) Object.Destroy(face.gameObject);
                if (rim != null) Object.Destroy(rim.gameObject);
                if (glow != null) Object.Destroy(glow.gameObject);
            });
        }

        SpriteRenderer GhostPart(Sprite sprite,Material material,float x,float y,int order)
        {
            var go = new GameObject("mask ghost");
            go.transform.SetParent(World,false);
            go.transform.position = Design.World(x,y);
            go.transform.localScale = Vector3.zero;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = material;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            r.color = Color.clear;
            return r;
        }

        internal static float Smooth(float a,float b,float x)
        {
            float t = Mathf.Clamp01((x-a)/(b-a));
            return t*t*(3-2*t);
        }

        // --- The pictures the payoffs need, drawn once off the main thread ---

        static Task<Color32[][]> artJob;
        static Sprite[] ghostSprites;
        /// <summary>A worn mask's picture, two halves for two in one (null while it is being drawn).</summary>
        static Sprite FaceOf(int kind)
        {
            var two = FusedFace.Is(kind) ? FusedFace.Now : null;
            return two != null ? two : ghostSprites?[kind];
        }
        static Sprite sigilSprite;
        static int artDone;
        const int ArtSide = 512;

        static void PrepareArt()
        {
            if (sigilSprite != null || artJob != null) return;
            artDone = 0;
            artJob = Task.Run(() =>
            {
                var all = new Color32[Kinds+1][];
                for (int k = 0; k < Kinds; k++) all[k] = RasterMask(k,ArtSide);
                all[Kinds] = RasterSigil(ArtSide);
                return all;
            });
        }

        /// <summary>Turns the finished pictures into sprites, on the main thread, as soon as they are ready.</summary>
        static void FinishArt()
        {
            if (artJob == null || !artJob.IsCompleted) return;
            var job = artJob;
            artJob = null;
            if (job.IsFaulted || job.IsCanceled)
            {
                Debug.LogWarning("Mask climb: the payoff pictures failed: "+job.Exception?.GetBaseException().Message);
                return;
            }
            // One picture a frame: all four at once made one long frame, about a second into the first fight.
            var all = job.Result;
            ghostSprites ??= new Sprite[Kinds];
            if (artDone < Kinds) ghostSprites[artDone] = PaintedMask(artDone) ?? ToSprite(all[artDone],ArtSide,"climb mask ghost "+artDone);
            else sigilSprite = ToSprite(all[Kinds],ArtSide,"climb sigil");
            if (++artDone < Kinds+1) artJob = job;
        }

        /// <summary>The masks painted in ink and watercolour (`climb_mask_<id>`, scripts/climb_art.py), by mask id.</summary>
        internal static readonly string[] MaskArtKeys =
            { "climb_mask_ranger", "climb_mask_fire", "climb_mask_necro", "climb_mask_thorn", "climb_mask_storm", "climb_mask_frost",
              "climb_mask_stone", "climb_mask_shell", "climb_mask_ram", "climb_mask_fang", "climb_mask_hyena", "climb_mask_hare", "climb_mask_mosquito", "climb_mask_llama" };

        /// <summary>Whether the mask is the painted picture (no cut-paper rim round it) rather than the drawn crest.</summary>
        internal static bool MaskPainted(int kind) => kind >= 0 && kind < MaskArtKeys.Length && Art.Has(MaskArtKeys[kind]);

        /// <summary>
        /// The painted mask as the climb's mask sprite: centre pivot, one unit across its longer side, like the drawn
        /// crest it replaces. Null when the picture is missing (the crest is drawn instead).
        /// </summary>
        static Sprite PaintedMask(int kind)
        {
            if (!MaskPainted(kind)) return null;
            var art = Art.Get(MaskArtKeys[kind]);
            if (art == null) return null;
            var rect = art.rect;
            var sprite = Sprite.Create(art.texture,rect,new Vector2(.5f,.5f),Mathf.Max(rect.width,rect.height),0,SpriteMeshType.FullRect);
            sprite.name = "climb mask " + kind;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static Sprite ToSprite(Color32[] px,int n,string name)
        {
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,true)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(true,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),n);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>The mask's cut pieces filled at twice the size, then averaged down (straight alpha, first row at the bottom).</summary>
        static Color32[] RasterMask(int kind,int n)
        {
            int s = n*2;
            var hi = new Color32[s*s];
            var cross = new List<float>(16);
            float k = s/100f;
            Shapes(kind,(ink,side,xy) =>
            {
                var c = new Color32((byte)(ink>>16&255),(byte)(ink>>8&255),(byte)(ink&255),255);
                int count = xy.Length/2;
                float top = float.MaxValue, bottom = float.MinValue;
                for (int i = 0; i < count; i++)
                {
                    float y = xy[2*i+1]*k;
                    top = Mathf.Min(top,y);
                    bottom = Mathf.Max(bottom,y);
                }
                for (int row = Mathf.Max(0,(int)top); row <= Mathf.Min(s-1,(int)bottom+1); row++)
                {
                    float yc = row+.5f;
                    cross.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        int j = (i+1)%count;
                        float y0 = xy[2*i+1]*k, y1 = xy[2*j+1]*k;
                        if (y0 <= yc == y1 <= yc) continue;
                        float x0 = (50+xy[2*i]*side)*k, x1 = (50+xy[2*j]*side)*k;
                        cross.Add(x0+(yc-y0)/(y1-y0)*(x1-x0));
                    }
                    cross.Sort();
                    for (int m = 0; m+1 < cross.Count; m += 2)
                    {
                        int a = Mathf.Max(0,Mathf.CeilToInt(cross[m]-.5f)), b = Mathf.Min(s-1,Mathf.FloorToInt(cross[m+1]-.5f));
                        for (int x = a; x <= b; x++) hi[row*s+x] = c;
                    }
                }
            });
            var px = new Color32[n*n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int r = 0, g = 0, bl = 0, al = 0;
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    var p = hi[(2*y+dy)*s+2*x+dx];
                    r += p.r*p.a; g += p.g*p.a; bl += p.b*p.a; al += p.a;
                }
                px[(n-1-y)*n+x] = al == 0 ? default : new Color32((byte)(r/al),(byte)(g/al),(byte)(bl/al),(byte)(al/4));
            }
            return px;
        }

        /// <summary>A white sigil: rings, a ring of ticks, twelve rune circles, short spokes and a six-pointed star.</summary>
        static Color32[] RasterSigil(int n)
        {
            var px = new Color32[n*n];
            float c = n*.5f, unit = 1/c, aa = 1.4f*unit;
            float Line(float d,float w) => 1-Smooth(w*.5f,w*.5f+aa,d);
            const float tau = Mathf.PI*2;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x+.5f-c)*unit, dy = (y+.5f-c)*unit, r = Mathf.Sqrt(dx*dx+dy*dy);
                if (r > 1) continue;
                float a = r < .955f ? .07f+.05f*(1-r) : 0;
                a = Mathf.Max(a,Line(Mathf.Abs(r-.955f),.022f));
                a = Mathf.Max(a,Line(Mathf.Abs(r-.905f),.009f));
                a = Mathf.Max(a,Line(Mathf.Abs(r-.64f),.014f));
                a = Mathf.Max(a,Line(Mathf.Abs(r-.30f),.018f));
                a = Mathf.Max(a,Line(Mathf.Abs(r-.25f),.006f));
                float turn = Mathf.Atan2(dy,dx)/tau;
                if (r > .905f && r < .955f)
                {
                    float t = turn*48;
                    t -= Mathf.Floor(t);
                    a = Mathf.Max(a,Line(Mathf.Abs(t-.5f)*tau*r/48,.008f));
                }
                if (r > .64f && r < .70f)
                {
                    float t = turn*24+.5f;
                    t -= Mathf.Floor(t);
                    a = Mathf.Max(a,Line(Mathf.Abs(t-.5f)*tau*r/24,.01f));
                }
                if (r < .64f)
                    for (int i = 0; i < 6; i++)
                    {
                        float th = (30+60*i)*Mathf.Deg2Rad;
                        a = Mathf.Max(a,Line(Mathf.Abs(dx*Mathf.Cos(th)+dy*Mathf.Sin(th)-.32f),.012f));
                    }
                if (r > .70f && r < .86f)
                    for (int i = 0; i < 12; i++)
                    {
                        float th = i*30*Mathf.Deg2Rad;
                        float ex = dx-.78f*Mathf.Cos(th), ey = dy-.78f*Mathf.Sin(th);
                        float d = Mathf.Sqrt(ex*ex+ey*ey);
                        a = Mathf.Max(a,Line(Mathf.Abs(d-.05f),.01f));
                        a = Mathf.Max(a,1-Smooth(.016f,.016f+aa,d));
                    }
                px[y*n+x] = new Color32(255,255,255,(byte)(Mathf.Clamp01(a)*255));
            }
            return px;
        }
    }
}
