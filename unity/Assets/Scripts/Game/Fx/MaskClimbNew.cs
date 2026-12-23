using System.Text;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // Thorn, Storm and Frost on the stage (2026-12-19): their shots and pair/triple payoffs, and every new happening drawn
    // so nothing is hidden: thorns stuck in a monster (one paper thorn each, up to six), their burst, a bolt from the sky on
    // the far monster and the lightning running forward along the line to the leader, chill on a monster, a frozen
    // (stunned) leader, a chilled death shattering down the line. Drawing only; per-monster marks are pooled on the Actor
    // and only change when the rules' state changes.
    public sealed partial class MaskClimbScreen
    {
        static readonly long[] Leaves = { 0x5fb84a, 0x8ade5e, 0x2f7a2a, 0xc8f59a };
        static readonly long[] Sparks = { 0xffd23c, 0xfff6c8, 0xffb020, 0x5a5272 };
        // How often each effect was drawn (by Effect), for the driver's stills: the rules' events are gone by end of frame.
        public readonly int[] Seen = new int[32];

        // --- Per mask tables ---

        static long[] BitsOf(int kind) => kind switch
        {
            Bow => Ice, Fire => Embers, Dead => Souls, Thorn => Leaves, Storm => Sparks, Frost => Ice,
            Stone => Rubble, Shell => ShellBits, Ram => Rust, Fang => Steel, _ => Ice
        };

        static long ShotTint(int kind) => kind switch
        {
            Bow => 0x48d2ff, Fire => 0xff5a24, Dead => 0x9a6bff, Thorn => 0x5fd04a, Storm => 0xffd23c, Frost => 0xd8f2ff,
            Stone => 0xc9b89a, Shell => 0x4fd8b4, Ram => 0xff7a45, Fang => 0x9cc0ee, _ => 0xd8f2ff
        };

        /// <summary>The cast's whoosh, and the second sound of a pair or triple.</summary>
        static (string first, string group) CastSounds(int kind) => kind switch
        {
            Bow => ("whoosh", "glint"), Fire => ("swish", "burn"), Dead => ("swish", "debuff"),
            Thorn => ("slash", "rip"), Storm => ("whoosh", "zap"), Frost => ("swish", "freeze"),
            Stone => ("thud", "quake"), Shell => ("swish", "block"), Ram => ("dash", "thud"), Fang => ("slash", "slash"),
            _ => ("swish", "freeze")
        };

        /// <summary>The body of a Thorn, Storm or Frost shot.</summary>
        static void NewShotPiece(Transform root,int kind)
        {
            if (kind == Thorn)
            {
                // A thorn dart: a dark rim, a green thorn, a leaf at its tail.
                Piece(root,"leaf",0xffffff,-34,0,1.1f,1.1f,3);
                Piece(root,"ray_rim",0x173a14,-30,0,.95f,1.7f,4);
                Piece(root,"ray",0x7fd65a,-30,0,.95f,1.7f,5);
            }
            else if (kind == Storm)
            {
                // A short crackling bolt.
                Piece(root,"zap_rim",0xffb020,-62,0,.72f,.9f,3);
                Piece(root,"zap",0xfffbe6,-62,0,.72f,.9f,4);
            }
            else if (kind == Frost)
            {
                // An ice shard.
                Piece(root,"shard",0xffffff,0,0,1.7f,1.7f,4);
            }
            else FourShotPiece(root,kind);
        }

        /// <summary>A Thorn, Storm or Frost gift rides along a shot in its own colour.</summary>
        static void GiftGlows(Transform root,Shot s,int order)
        {
            for (int k = Thorn; k < Kinds; k++)
                if (Has(s.Effects,k) && s.Kind != k) Glow(root,Fx.Tex.Soft,-26,0,ShotTint(k),.6f,70,34,order);
        }

        void NewPayoff(int kind,float x,float y,bool big)
        {
            if (place != null) { PaperBlow(kind,x,y,big ? 3 : 2); return; }
            if (kind == Thorn) BramblePayoff(x,big);
            else if (kind == Storm) ThunderPayoff(x,y,big);
            else if (kind == Frost) FrostPayoff(x,y,big);
            else FourPayoff(kind,x,y,big);
        }

        // --- Payoffs ---

        /// <summary>Thorn: brambles shoot up out of the ledge under the monster hit and, on a triple, under the pack.</summary>
        void BramblePayoff(float x,bool big)
        {
            int n = 0;
            float floor = hitFloor;
            Bramble(x,0,big ? 1.35f : 1.1f,floor);
            if (big)
                foreach (var e in Run.Pack)
                {
                    var at = FloorOf(e);
                    if (!e.Visible || e.Hp <= 0 || (SideView ? Mathf.Abs(e.X-x) : Vector2.Distance(at,new Vector2(x,floor))) < 60) continue;
                    Bramble(at.x,.04f+n*.05f,1.1f,at.y);
                    if (++n >= 4) break;
                }
            Bloom(x,floor-8,Fx.Tex.Soft,0x5fd04a,.55f,big ? 560 : 360,big ? 60 : 40,.6f,1.1f,Under-300);
            RingAt(x,floor-8,0x8ade5e,big ? 2.6f : 1.8f,.22f);
            Shed(x,floor-60,big ? 10 : 6,0,560,Leaves,true,floor);
            Sfx.Play("rip",big ? .85f : 1);
        }

        /// <summary>A clump of thorns rising from the ledge at x, then sinking back.</summary>
        void Bramble(float x,float delay,float size,float floor)
        {
            Anim.After(delay,() =>
            {
                if (World == null) return;
                var root = new GameObject("bramble").transform;
                root.SetParent(World,false);
                root.position = Design.World(x,floor+6);
                for (int i = 0; i < 5; i++)
                {
                    float lean = (i-2)*17+Random.Range(-6f,6f), len = (i == 2 ? 1.5f : 1.05f-.12f*Mathf.Abs(i-2))*size;
                    var spike = new GameObject("thorn").transform;
                    spike.SetParent(root,false);
                    spike.localPosition = new Vector3((i-2)*14,0,0)/Design.PixelsPerUnit;
                    spike.localRotation = Quaternion.Euler(0,0,90-lean);
                    Piece(spike,"ray_rim",0x173a14,0,0,len,2.1f,0);
                    Piece(spike,"ray",i%2 == 0 ? 0x5fb84a : 0x8ade5e,0,0,len,2.1f,1);
                }
                root.localScale = new Vector3(1,0,1);
                Anim.Float(0,1,.62f,u =>
                {
                    if (root == null) return;
                    float grow = u < .16f ? Mathf.SmoothStep(0,1.08f,u/.16f) : u < .7f ? 1 : 1-Mathf.SmoothStep(0,1,(u-.7f)/.3f);
                    root.localScale = new Vector3(1,grow,1);
                },Ease.Linear).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
                DustAt(x,floor,2);
            });
        }

        /// <summary>Storm: the rules' own bolts and arcs are the show; the pair or triple adds a thunderclap in the sky.</summary>
        void ThunderPayoff(float x,float y,bool big)
        {
            if (SideView) Bloom(Mathf.Clamp(x+120,500,1300),20,Fx.Tex.Soft,0xfff1a8,big ? .55f : .38f,1300,big ? 420 : 300,.42f,1.08f,Under-310);
            else Bloom(x,view.Top+145,Fx.Tex.Soft,0xfff1a8,big ? .55f : .38f,1300,big ? 420 : 300,.42f,1.08f,Under-310);
            RingAt(x,y,0xffd23c,big ? 2.4f : 1.7f,.9f);
            ElementAt(x,y,"energy",big ? .9f : .6f);
            Shed(x,y,big ? 10 : 6,380,620,Sparks,false);
            GameRoot.I.Kick(0,big ? 3 : 2);
            Sfx.Play("quake",big ? 1 : 1.15f);
        }

        /// <summary>Frost: a crystal burst where it struck and ice spikes up out of the ledge along the pack.</summary>
        void FrostPayoff(float x,float y,bool big)
        {
            CrystalBurst(x,y,big ? 1.5f : 1.1f);
            int n = 0;
            // Along the pack: out from the hero from just in front of the one struck.
            float floor = hitFloor;
            for (float sx = -50; n < (big ? 7 : 4); sx += big ? 62 : 48, n++)
            {
                var at = new Vector2(x,floor)+hitOut*sx;
                IceSpike(at.x+Random.Range(-10f,10f),n*.035f,big ? 1.5f : 1.15f,at.y);
            }
            Bloom(x,floor-10,Fx.Tex.Soft,0xcfeeff,.5f,big ? 620 : 380,big ? 70 : 46,.8f,1.1f,Under-300);
            Shed(x,y,big ? 12 : 7,360,600,Ice,false);
            Sfx.Play("freeze",big ? .9f : 1.05f);
        }

        void CrystalBurst(float x,float y,float size)
        {
            if (place != null && cuts != null) { CrystalStar(x,y,86*size); return; }
            var root = new GameObject("crystal burst").transform;
            root.SetParent(World,false);
            root.position = Design.World(x,y);
            var rim = Piece(root,"spikes_rim",0x6f9fc8,0,0,1,1,0).GetComponent<SpriteRenderer>();
            var core = Piece(root,"spikes",0xf4fbff,0,0,1,1,1).GetComponent<SpriteRenderer>();
            float spin = Random.Range(-40f,40f);
            Anim.Float(0,1,.36f,u =>
            {
                if (root == null) return;
                float k = size*(u < .2f ? Mathf.Lerp(.3f,1.1f,u/.2f) : Mathf.Lerp(1.1f,1.25f,(u-.2f)/.8f));
                root.localScale = new Vector3(k,k,1);
                root.localRotation = Quaternion.Euler(0,0,spin*u);
                float a = u < .55f ? 1 : 1-(u-.55f)/.45f;
                rim.color = Design.Hex(0x6f9fc8,a);
                core.color = Design.Hex(0xf4fbff,a);
            },Ease.Linear).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
            Bloom(x,y,Fx.Tex.Soft,0xffffff,.85f,140*size,140*size,.2f,1.4f,Fx.OrderFx+8);
        }

        void IceSpike(float x,float delay,float size,float floor)
        {
            Anim.After(delay,() =>
            {
                if (World == null) return;
                var root = new GameObject("ice spike").transform;
                root.SetParent(World,false);
                root.position = Design.World(x,floor+4);
                Piece(root,"spike",0xffffff,0,-40*size,size*Random.Range(.9f,1.2f),size,0);
                root.localRotation = Quaternion.Euler(0,0,Random.Range(-12f,12f));
                root.localScale = new Vector3(1,0,1);
                Anim.Float(0,1,.55f,u =>
                {
                    if (root == null) return;
                    float grow = u < .14f ? Mathf.SmoothStep(0,1.05f,u/.14f) : u < .65f ? 1 : 1-Mathf.SmoothStep(0,1,(u-.65f)/.35f);
                    root.localScale = new Vector3(1,grow,1);
                },Ease.Linear).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
            });
        }

        // --- The new happenings ---

        // Where the last bolt or arc struck: each arc runs on from there toward the front.
        Vector2 lastBolt;

        /// <summary>Burst, Bolt, Arc, Stun and Shatter. Returns false for any other effect.</summary>
        bool ReactNew(Effect effect,Foe e,int amount,Actor a,float x,float y)
        {
            if (ReactFour(effect,e,amount,a,x,y)) return true;
            switch (effect)
            {
                case Effect.Burst:
                    if (amount <= 0)
                    {
                        // A dead monster's thorns fly on to the one behind; its hit follows as its own Burst.
                        if (!RoomFor(Thorn,3)) return true;
                        var behind = Behind(e);
                        var to = behind != null ? FloorOf(behind) : new Vector2(x,hitFloor)+hitOut*180;
                        for (int i = 0; i < 4; i++) FlyingThorn(x,y+Random.Range(-30f,30f),to.x,to.y-80+Random.Range(-30f,30f),i*.03f);
                        Sfx.Play("rip",1.2f);
                        return true;
                    }
                    if (Run.Leaps && (e.Small || !RoomFor(Thorn,2)))
                    {
                        // One of a crowd caught by them: struck, no burst of its own.
                        HitBody(a,e,amount);
                        if (a != null) a.Struck = Thorn;
                        Pop(x,y,Thorn,1);
                        return true;
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float ang = (i/7f)*Mathf.PI*2+Random.Range(-.2f,.2f);
                        FlyingThorn(x,y,x+Mathf.Cos(ang)*120,y+Mathf.Sin(ang)*90,0);
                    }
                    RingAt(x,y,0x8ade5e,1.5f,.8f);
                    Shed(x,y,7,260,560,Leaves);
                    HitBody(a,e,amount);
                    if (a != null) a.Struck = Thorn;
                    KickAlong(4,-1);
                    Sfx.Play("rip");
                    Damage(HudX(x),HudY(y),amount,false,false,2,false,Thorn);
                    return true;
                case Effect.Bolt:
                {
                    float head = hitFloor-(a?.Fig.TopY ?? 150)-e.Height;
                    SkyBolt(x,head+20,hitFloor);
                    lastBolt = new Vector2(x,y);
                    HitBody(a,e,amount);
                    if (a != null) a.Struck = Storm;
                    SparkAt(x,y,false,true,Sparks);
                    RingAt(x,y,0xffd23c,1.4f,.8f);
                    ElementAt(x,y,"energy",.55f);
                    GameRoot.I.Kick(0,3.5f);
                    Sfx.Play("zap");
                    Damage(HudX(x),HudY(y),amount,false,false,2,false,Storm);
                    return true;
                }
                case Effect.Arc:
                    // The lightning runs on from the last monster struck toward the front of the line; through a crowd in long
                    // strides, not from each to the one beside it.
                    if (a != null) a.Struck = Storm;
                    if (Run.Leaps && e.Small && Vector2.Distance(lastBolt,new Vector2(x,y)) < 90)
                    {
                        HitBody(a,e,amount);
                        Pop(x,y,Storm,1);
                        return true;
                    }
                    ArcBolt(lastBolt,new Vector2(x,y));
                    lastBolt = new Vector2(x,y);
                    HitBody(a,e,amount);
                    if (a != null) a.Struck = Storm;
                    SparkAt(x,y,false,false,Sparks);
                    Sfx.Play("zap",1.25f);
                    Damage(HudX(x),HudY(y),amount,false,false,2,false,Storm);
                    return true;
                case Effect.Stun:
                    // Frost's triple freezes the leader where it stands.
                    CrystalBurst(x,y,.9f);
                    Sfx.Play("freeze",1.2f);
                    return true;
                case Effect.Shatter:
                    // The dead one's chill bursts into shards that fly down the line; the hits on the ones behind follow.
                    if (!RoomFor(Frost,2)) { Pop(x,y,Frost,1); return true; }
                    CrystalBurst(x,y,1.3f);
                    int shards = 0;
                    foreach (var other in Run.Pack)
                        if (other.X > e.X && other.Visible && other.Hp > 0 && OnRoadOf(e,other) && shards++ < 10)
                        {
                            var at = FloorOf(other);
                            FlyingShard(x,y,at.x,at.y-(actors.TryGetValue(other,out var oa) ? oa.Fig.TopY*.5f : 80),
                                Mathf.Min(.25f,(other.X-e.X)/2600));
                        }
                    Shed(x,y,10,420,520,Ice,false);
                    KickAlong(5,-1);
                    Sfx.Play("shatter",1.1f);
                    return true;
            }
            return false;
        }

        /// <summary>The one a dead monster's thorns end in: the next bigger one behind it on its road, else the next small one.</summary>
        Foe Behind(Foe e)
        {
            Foe best = null;
            foreach (var o in Run.Pack)
                if (o != e && o.X > e.X && o.Hp > 0 && o.Visible && OnRoadOf(e,o) && (best == null || (o.Small != best.Small ? best.Small : o.X < best.X))) best = o;
            return best;
        }

        /// <summary>The hit on the body itself (flash, wobble), as a plain hit has.</summary>
        static void HitBody(Actor a,Foe e,int amount)
        {
            if (a == null) return;
            ClimbFrameLog.First("hit-body");
            a.Hurt = 1;
            a.Weight.Speed += Mathf.Min(440,200+amount*2)/e.Mass;
            a.Turn.Speed += 190/e.Mass;
            FlashWhite(a,.04f);
        }

        void FlyingThorn(float x0,float y0,float x1,float y1,float delay)
        {
            Anim.After(delay,() =>
            {
                if (World == null) return;
                var root = new GameObject("flying thorn").transform;
                root.SetParent(World,false);
                Piece(root,"ray_rim",0x173a14,-30,0,.5f,1.3f,6);
                Piece(root,"ray",0x8ade5e,-30,0,.5f,1.3f,7);
                root.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-(y1-y0),x1-x0)*Mathf.Rad2Deg);
                Anim.Float(0,1,.2f,u =>
                {
                    if (root == null) return;
                    root.position = Design.World(Mathf.Lerp(x0,x1,u),Mathf.Lerp(y0,y1,u)-Mathf.Sin(u*Mathf.PI)*24);
                    root.localScale = Vector3.one*(1-.4f*u);
                },Ease.QuadOut).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
            });
        }

        void FlyingShard(float x0,float y0,float x1,float y1,float time)
        {
            var root = new GameObject("flying shard").transform;
            root.SetParent(World,false);
            Piece(root,"shard",0xffffff,0,0,1.4f,1.4f,6);
            if (place == null) Glow(root,Fx.Tex.Streak,-40,0,0xcfeeff,.7f,120,14,Fx.OrderFx+5);
            root.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-(y1-y0),x1-x0)*Mathf.Rad2Deg);
            root.position = Design.World(x0,y0);
            Anim.Float(0,1,.08f+time,u =>
            {
                if (root == null) return;
                root.position = Design.World(Mathf.Lerp(x0,x1,u),Mathf.Lerp(y0,y1,u));
            },Ease.Linear).OnComplete(() =>
            {
                if (root != null) Object.Destroy(root.gameObject);
                if (World == null) return;
                SparkAt(x1,y1,false,false,Ice);
            });
        }

        /// <summary>A lightning bolt from above the stage down onto (x, y): a glow column, three jagged legs, a flicker.</summary>
        void SkyBolt(float x,float y,float floor)
        {
            float top = SideView ? -220 : view.Top-95;
            if (place != null && cuts != null) { PaperBolt(strikesFrom ?? new Vector2(x,top),new Vector2(x,y),floor,strikesFrom != null ? 14 : 17); return; }
            var root = new GameObject("sky bolt").transform;
            root.SetParent(World,false);
            root.position = Design.World(x,top);
            float length = y-top;
            const int legs = 3;
            for (int i = 0; i < legs; i++)
            {
                var leg = new GameObject("leg").transform;
                leg.SetParent(root,false);
                leg.localPosition = new Vector3((i%2 == 0 ? 1 : -1)*Random.Range(4f,14f),-i*length/legs,0)/Design.PixelsPerUnit;
                leg.localRotation = Quaternion.Euler(0,0,-90+Random.Range(-8f,8f));
                float sy = (i%2 == 0 ? 1 : -1)*1.6f;
                Piece(leg,"zap_rim",0xffc83a,0,0,length/legs/100*1.08f,sy,4);
                Piece(leg,"zap",0xffffff,0,0,length/legs/100*1.08f,sy,5);
            }
            Glow(root,Fx.Tex.Soft,0,length*.5f,0xffe27a,.55f,90,length,Fx.OrderFx+2);
            Bloom(x,y,Fx.Tex.Soft,0xffffff,.95f,170,170,.18f,1.5f,Fx.OrderFx+8);
            Bloom(x,floor-6,Fx.Tex.Soft,0xffd23c,.6f,320,40,.45f,1.1f,Under-300);
            Bloom(x,top+120,Fx.Tex.Soft,0xfff6c8,.4f,520,220,.35f,1.1f,Under-310);
            Flicker(root,.26f);
        }

        /// <summary>The lightning running on: one jagged leg from where it last struck to (b).</summary>
        void ArcBolt(Vector2 a,Vector2 b)
        {
            if (place != null && cuts != null) { PaperBolt(a,b,hitFloor,11); return; }
            var root = new GameObject("arc bolt").transform;
            root.SetParent(World,false);
            root.position = Design.World(a.x,a.y);
            var d = b-a;
            float len = Mathf.Max(20,d.magnitude);
            root.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg);
            Piece(root,"zap_rim",0xffc83a,0,0,len/100,1.3f,4);
            Piece(root,"zap",0xffffff,0,0,len/100,1.3f,5);
            Glow(root,Fx.Tex.Streak,len*.5f,0,0xffe27a,.5f,len,26,Fx.OrderFx+2);
            Flicker(root,.24f);
        }

        static void Flicker(Transform root,float seconds)
        {
            var parts = root.GetComponentsInChildren<SpriteRenderer>();
            var start = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) start[i] = parts[i].color.a;
            Anim.Float(0,1,seconds,u =>
            {
                if (root == null) return;
                float a = u < .5f ? (Mathf.Sin(u*90) > -.3f ? 1 : .35f) : 1-(u-.5f)/.5f;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i] == null) continue;
                    var c = parts[i].color;
                    c.a = start[i]*a;
                    parts[i].color = c;
                }
            },Ease.Linear).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
        }

        // --- Marks on a monster: thorns stuck in it, frost while it is chilled, ice on its head while it is frozen ---

        sealed class Marks
        {
            public readonly Transform[] Thorns = new Transform[ThornCap];
            public readonly SpriteRenderer[] Ice = new SpriteRenderer[3];
            public SpriteRenderer Frost, Rime;
            // On the paper floor: its flames while it burns, the ice it stands in while it is cold (MaskClimbCuts.cs).
            public readonly CutPiece[] Flames = new CutPiece[2];
            public CutPiece Cold;
            public int ShownThorns;
        }

        // Where each thorn sticks: across the front of the body (fraction of width out from the middle, of height up),
        // and its angle off level.
        static readonly Vector3[] ThornSpots = {
            // Spread over the front half of the body so each one can be counted.
            new Vector3(.32f,.62f,0), new Vector3(.22f,.36f,-16), new Vector3(.12f,.74f,18),
            new Vector3(.34f,.30f,-26), new Vector3(.02f,.50f,9), new Vector3(.14f,.20f,22)
        };

        /// <summary>Thorns, frost and ice follow the rules' state each frame; nothing is built after the first time.</summary>
        void StepMarks(Foe e,Actor a,float x,float feet)
        {
            var f = a.Fig;
            if (place != null && cuts != null) PaperMarks(e,a,x,feet);
            int want = Mathf.Min(e.Thorns,ThornCap);
            var m = a.Mark;
            if (m == null)
            {
                if (want == 0 && e.Stun <= 0 && e.Chill <= 0) return;
                m = a.Mark = new Marks();
            }
            if (want != m.ShownThorns)
            {
                float sy = Mathf.Abs(f.transform.localScale.y), w = f.DrawnWidth, h = f.DrawnHeight;
                for (int i = 0; i < ThornCap; i++)
                {
                    if (i >= want) { if (m.Thorns[i] != null) m.Thorns[i].gameObject.SetActive(false); continue; }
                    if (m.Thorns[i] == null)
                    {
                        var t = new GameObject("stuck thorn").transform;
                        t.SetParent(f.ArtRoot,false);
                        var spot = ThornSpots[i];
                        t.localPosition = new Vector3(spot.x*w,spot.y*h,0)/Design.PixelsPerUnit;
                        // The art points +x; turned round, its tip goes into the body and its root sticks out toward the hero.
                        t.localRotation = Quaternion.Euler(0,0,180+spot.z);
                        float k = 1/Mathf.Max(.05f,sy);
                        if (PaperLook)
                        {
                            // In ink (2026-12-21): the thorn's own dark copy a size up behind it as an ink outline, then
                            // the rim and a softer moss wash, each thorn a slightly different green.
                            Piece(t,"ray",0x24160a,-6,0,.56f*k,1.95f*k,0);
                            Piece(t,"ray_rim",0x2b3a17,-6,0,.48f*k,1.5f*k,0);
                            var wash = Piece(t,"ray",ThornWash[i%ThornWash.Length],-6,0,.48f*k,1.5f*k,0).GetComponent<SpriteRenderer>();
                            var wc = wash.color;
                            wc.a = .88f;
                            wash.color = wc;
                        }
                        else
                        {
                            Piece(t,"ray_rim",0x173a14,-6,0,.48f*k,1.5f*k,0);
                            Piece(t,"ray",i%2 == 0 ? 0x8ade5e : 0xb9ee88,-6,0,.48f*k,1.5f*k,0);
                        }
                        m.Thorns[i] = t;
                    }
                    m.Thorns[i].gameObject.SetActive(true);
                }
                m.ShownThorns = want;
            }
            for (int i = 0; i < want; i++)
            {
                var t = m.Thorns[i];
                for (int j = 0; j < t.childCount; j++) t.GetChild(j).GetComponent<SpriteRenderer>().sortingOrder = f.Order+2+j;
            }
            float top = feet-f.TopY-e.Height;
            float width = f.DrawnWidth*Mathf.Abs(f.transform.localScale.x);
            bool frozen = e.Stun > 0 && place == null;
            for (int i = 0; i < m.Ice.Length; i++)
            {
                var s = m.Ice[i];
                if (s == null)
                {
                    if (!frozen) continue;
                    var t = new GameObject("frozen ice").transform;
                    t.SetParent(World,false);
                    if (PaperLook)
                    {
                        // In ink (2026-12-21): a dark copy a size up behind as its outline, the spike a lighter, uneven wash.
                        var outline = Piece(t,"spike",0x1d2a3a,0,-1,1.22f,1.12f,0).GetComponent<SpriteRenderer>();
                        outline.name = "ice ink";
                        s = m.Ice[i] = Piece(t,"spike",IceWash[i],0,0,1,1,0).GetComponent<SpriteRenderer>();
                        var c = s.color;
                        c.a = .82f;
                        s.color = c;
                    }
                    else s = m.Ice[i] = Piece(t,"spike",0xffffff,0,0,1,1,0).GetComponent<SpriteRenderer>();
                }
                s.enabled = frozen;
                var ink = s.transform.parent.Find("ice ink");
                if (ink != null)
                {
                    var ir = ink.GetComponent<SpriteRenderer>();
                    ir.enabled = frozen;
                    ir.sortingOrder = f.Order+3;
                }
                if (!frozen) continue;
                // Three ice spikes standing on its head while it is held, a little smaller as the hold runs out.
                float k = .7f+.5f*Mathf.Clamp01(e.Stun/.5f), lean = (i-1)*24;
                var root = s.transform.parent;
                root.position = Design.World(x+(i-1)*width*.22f,top+8+Mathf.Abs(i-1)*8);
                root.localRotation = Quaternion.Euler(0,0,-lean);
                root.localScale = new Vector3(k*(i == 1 ? 1 : .8f),k*(i == 1 ? 1 : .8f),1);
                s.sortingOrder = f.Order+4;
            }
            bool chilled = place == null && e.Chill > 0 || frozen;
            if (chilled && m.Frost == null)
            {
                m.Frost = Glow(World,Fx.Tex.Soft,0,0,0xbfe8ff,.5f,64,64,Under-280);
                m.Rime = Glow(World,Fx.Tex.Soft,0,0,0xd8f2ff,.3f,64,64,Fx.OrderFx-2);
            }
            if (m.Frost != null)
            {
                m.Frost.enabled = m.Rime.enabled = chilled;
                if (chilled)
                {
                    float fade = frozen ? 1 : Mathf.Clamp01(e.Chill/.6f);
                    m.Frost.transform.position = Design.World(x,feet-4);
                    Size(m.Frost,width*1.2f,30);
                    m.Frost.color = Design.Hex(0xbfe8ff,.55f*fade);
                    m.Rime.transform.position = Design.World(x,feet-f.TopY*.5f-e.Height);
                    Size(m.Rime,width*1.15f,f.TopY*1.05f);
                    m.Rime.color = Design.Hex(0xd8f2ff,((frozen ? .42f : .2f)+.06f*Mathf.Sin(maskClock*4+e.Id))*fade);
                }
            }
        }

        // The thorns' and the ice's washes on paper, one a mark so each reads a little different.
        static readonly long[] ThornWash = { 0x8aa85a, 0x9cb86a, 0x7f9c50, 0x94b064, 0x86a356, 0xa0bb70 };
        static readonly long[] IceWash = { 0xeaf2f6, 0xffffff, 0xe0ecf2 };

        static void DropMarks(Actor a)
        {
            var m = a.Mark;
            if (m == null) return;
            foreach (var t in m.Thorns) if (t != null) t.gameObject.SetActive(false);
            foreach (var s in m.Ice) if (s != null) Object.Destroy(s.transform.parent.gameObject);
            if (m.Frost != null) Object.Destroy(m.Frost.gameObject);
            if (m.Rime != null) Object.Destroy(m.Rime.gameObject);
            foreach (var p in m.Flames) p?.Drop(.15f);
            m.Cold?.Drop(.15f);
            a.Mark = null;
        }

    }
}
