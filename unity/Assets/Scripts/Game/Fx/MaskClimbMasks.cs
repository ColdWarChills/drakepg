using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The three masks float in front of the hero and each throws its own shots (drawing only: the rules still launch every
    // shot from the hand line, so a shot leaves its mask and eases onto the rules' path before its first possible hit).
    // A cursed kill's soul flies to the Necromancer mask, which shoots it (the rules' raised allies, no figure on screen).
    // Each mask has its own health bar; the monster's aim is a closing ring on the mask it goes for; a broken mask goes grey.
    public sealed partial class MaskClimbScreen
    {
        sealed class FrontMask
        {
            public int Kind;
            public Transform Root;
            public SpriteRenderer Glow, Rim, Face, Flash;
            public Spring Kick, Pop, Tilt;
            public float Strike, Shown, Phase, Hurt, Crack, Trailing = 1;
            public int Health = -1;
            public Vector2 Home, At;
            public VisualElement Bar, Life, Trail;
            public readonly List<SpriteRenderer> Cracks = new List<SpriteRenderer>();
        }

        const float MaskSide = 112, GuardX = 306, GuardY = Ground-214, BarWidth = 82;
        /// <summary>How much bigger than a painted mask its cream edge is drawn (the cut-paper crest's is 1.13).</summary>
        internal const float RimPainted = 1.04f;
        static readonly Color AimRed = Design.Hex(0xff6b5a);
        // Indexed by mask id; null for the three not worn this climb.
        readonly FrontMask[] masks = new FrontMask[Kinds];
        ClimbBox aimRing;
        readonly SpriteRenderer[] soulPips = new SpriteRenderer[12];
        float maskClock;

        void MakeMasks()
        {
            // Top to bottom in the order worn (Ranger, Fire, Necromancer for the starters), the middle one a little forward.
            // The hero stands behind them.
            // The view says where (side: these three, ApplyView moves them for the others).
            for (int slot = 0; slot < 3; slot++)
            {
                var homes = new[] { view.MaskHome(0), view.MaskHome(1), view.MaskHome(2) };
                int order = view.MaskOrder(slot);
                int k = Run.Worn[slot];
                var root = new GameObject("Front mask "+k).transform;
                root.SetParent(World,false);
                root.position = Design.World(homes[slot].x,homes[slot].y);
                var m = new FrontMask { Kind = k, Root = root, Home = homes[slot], At = homes[slot], Phase = slot*2.1f };
                m.Glow = Glow(root,Fx.Tex.Soft,0,0,Tints[k],0,MaskSide*2.1f,MaskSide*1.9f,order);
                m.Rim = MaskPart(root,Fx.FillMaterial,order+1);
                m.Face = MaskPart(root,Fx.AlphaMaterial,order+2);
                m.Flash = MaskPart(root,Fx.FillAdditiveMaterial,order+5);
                // Its health under it, drawn like the monsters' bars, with a pale trail where a hit just landed.
                m.Bar = Ui.Rect(bars,0,0,BarWidth,12,Design.Hex(0x10232b),5,1,Design.Hex(0xffefd0));
                m.Bar.usageHints = UsageHints.DynamicTransform;
                m.Trail = Ui.Rect(m.Bar,2,2,BarWidth-6,6,Design.Hex(0xfff3dc),3);
                // Green: the masks' own health, never confused with the monsters' red bars.
                m.Life = Ui.Rect(m.Bar,2,2,BarWidth-6,6,Design.Hex(0x86e07c),3);
                // A torn line down the face, shown only while the mask is broken: a pale tear with a dark crack inside.
                var zig = new[] { new Vector2(-4,-50), new Vector2(7,-17), new Vector2(-9,11), new Vector2(5,46) };
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < zig.Length-1; i++)
                        m.Cracks.Add(CrackLine(root,zig[i],zig[i+1],pass == 0 ? 10 : 4,pass == 0 ? 0xfff3dc : 0x1b1420,order+3+pass));
                masks[k] = m;
            }
            MakeFour();
            aimRing = new ClimbBox(bars,0,0,100,100,50);
            aimRing.usageHints = UsageHints.DynamicTransform;
            aimRing.style.display = DisplayStyle.None;
            for (int i = 0; i < soulPips.Length && masks[Dead] != null; i++)
            {
                var pip = Glow(masks[Dead].Root,Fx.Tex.Soft,0,0,0xe2d6ff,0,22,22,view.MaskOrder(0)+4);
                pip.enabled = false;
                soulPips[i] = pip;
            }
            StepMasks(0);
        }

        static SpriteRenderer CrackLine(Transform parent,Vector2 a,Vector2 b,float width,long color,int order)
        {
            var go = new GameObject("mask crack");
            go.transform.SetParent(parent,false);
            var mid = (a+b)*.5f;
            go.transform.localPosition = new Vector3(mid.x,-mid.y,0)/Design.PixelsPerUnit;
            go.transform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-(b.y-a.y),b.x-a.x)*Mathf.Rad2Deg);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Fx.Get(Fx.Tex.Streak);
            r.sharedMaterial = Fx.AlphaMaterial;
            Fx.BindTexture(r);
            r.color = Design.Hex(color,0);
            r.sortingOrder = order;
            Size(r,(b-a).magnitude+width,width);
            return r;
        }

        static SpriteRenderer MaskPart(Transform parent,Material material,int order)
        {
            var go = new GameObject("mask part");
            go.transform.SetParent(parent,false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            r.color = Color.clear;
            return r;
        }

        /// <summary>Where a mask is drawn this frame, in design px.</summary>
        Vector2 MaskAt(int kind) => kind >= 0 && kind < Kinds && masks[kind] != null ? masks[kind].At :
            SideView ? new Vector2(HandX,Ground-118) : view.Hero+new Vector2(0,-118);

        /// <summary>Where a mask's shot starts: just in front of it (the other views: on its side toward the monster).</summary>
        Vector2 MuzzleOf(int kind,Foe toward = null)
        {
            if (SideView) return MaskAt(kind)+new Vector2(MaskSide*.42f,0);
            var at = MaskAt(kind);
            var target = toward != null ? FloorOf(toward)+new Vector2(0,-118) : at+view.Out(Front,default)*100;
            var d = target-at;
            return at+(d.sqrMagnitude > 1 ? d.normalized : Vector2.right)*MaskSide*.42f;
        }

        void FireMask(int kind,int size)
        {
            var m = kind >= 0 && kind < Kinds ? masks[kind] : null;
            if (m == null) return;
            m.Strike = 1;
            m.Kick.Speed += 520+size*170;
            m.Pop.Speed += 3.2f+size*1.6f;
            m.Tilt.Speed -= 160+size*60;
        }

        /// <summary>A swing lands on one mask: it is knocked back and flashes red, the others wobble.</summary>
        void HurtMask(int kind,int amount)
        {
            foreach (var other in masks)
            {
                if (other == null || other.Kind == kind) continue;
                other.Kick.Speed -= 220;
                other.Tilt.Speed += Random.Range(-1f,1f)*260;
            }
            var m = kind >= 0 && kind < Kinds ? masks[kind] : null;
            if (m == null) return;
            m.Hurt = 1;
            m.Kick.Speed -= 1100;
            m.Pop.Speed -= 2.5f;
            m.Tilt.Speed += (Random.value < .5f ? -1 : 1)*720;
            Fx.ClawMarks(World,m.At.x+10,m.At.y,-1,0xffab7b);
        }

        /// <summary>A number on each mask whose health moved: a swing that breaks one shows what carried into the next.</summary>
        void MaskNumbers(FrontMask m,int health)
        {
            int was = m.Health;
            m.Health = health;
            if (was < 0 || was == health || Run.State == Phase.Waiting || Run.State == Phase.Choosing) return;
            bool lost = health < was;
            if (lost) m.Hurt = Mathf.Max(m.Hurt,.8f);
            // On paper the same red and green, deepened so they read on cream, with a cream rim.
            long tint = PaperLook ? (lost ? 0xb8321e : 0x2f7d2a) : (lost ? 0xff9a7a : 0x9cf08e);
            var text = Ui.FloatText(HudX(m.Home.x+MaskSide*.62f),HudY(m.Home.y-MaskSide*.3f),
                (lost ? "-" : "+")+Mathf.Abs(health-was),Design.Hex(tint),lost ? 40 : 34);
            if (text != null)
            {
                Fonts.Heavy(text);
                if (PaperLook) text.style.unityTextOutlineColor = PaperCream;
            }
        }

        /// <summary>A mask's health ran out: it cracks grey, its blocks crumble out of the row, until the next floor.</summary>
        void BreakFx(int kind)
        {
            var m = masks[kind];
            if (m == null) return;
            m.Kick.Speed -= 700;
            m.Tilt.Speed -= 900;
            hitFloor = view.MaskFloor(Mathf.Max(0,SlotOf(kind)));
            Fx.Shockwave(World,m.At.x,m.At.y,0xff6b5a,1.2f,.6f);
            Shed(m.At.x,m.At.y,12,360,620);
            GameRoot.I.Kick(-11,3);
            Sfx.Play("shatter",.9f);
            // The last mask ends the climb, and its own stamp says so.
            string name = Names[kind].ToUpperInvariant();
            if (Run.Health > 0)
                Stamp("MASK BROKEN",AimRed,62,Run.Floor == Last ? "NO MORE "+name+" BLOCKS THIS CLIMB" : name+" RESTS UNTIL THE NEXT FLOOR",.6f);
            CrumbleRow(kind);
        }

        void StepMasks(float dt)
        {
            maskClock += dt;
            var sprites = ghostSprites;
            for (int slot = 0; slot < 3; slot++)
            {
                int k = Run.Worn[slot];
                var m = masks[k];
                if (m == null) continue;
                bool ready = sprites != null && sprites[k] != null;
                if (ready && m.Face.sprite != sprites[k])
                {
                    m.Rim.sprite = m.Face.sprite = m.Flash.sprite = sprites[k];
                    Fx.BindTexture(m.Rim);
                    Fx.BindTexture(m.Face);
                    Fx.BindTexture(m.Flash);
                }
                m.Shown = ready ? Mathf.Min(1,m.Shown+dt*5) : 0;
                m.Strike = Mathf.Max(0,m.Strike-dt*5.5f);
                m.Hurt = Mathf.Max(0,m.Hurt-dt*3.5f);
                bool broken = Run.Broken(k);
                m.Crack = Mathf.MoveTowards(m.Crack,broken ? 1 : 0,dt*(broken ? 5 : 1.6f));
                float push = m.Kick.Step(dt,0,20,.5f);
                float pop = m.Pop.Step(dt,0,26,.45f);
                float tilt = m.Tilt.Step(dt,0,18,.42f);
                float bob = Mathf.Sin(maskClock*2.3f+m.Phase)*5*(1-m.Crack);
                // The mask a monster goes for shivers as the swing comes.
                float dread = aimed == k ? Mathf.Clamp01((aimU-.55f)/.45f) : 0;
                float shiver = Mathf.Sin(maskClock*71+m.Phase)*7*dread;
                m.At = m.Home+new Vector2(push*.05f+shiver,bob+m.Crack*22);
                m.Root.position = Design.World(m.At.x,m.At.y);
                m.Root.localRotation = Quaternion.Euler(0,0,Mathf.Sin(maskClock*1.7f+m.Phase)*3*(1-m.Crack)+tilt*.02f-m.Crack*17);
                float side = MaskSide*(1+pop*.03f)*(.85f+.15f*m.Shown);
                float k0 = side/Design.PixelsPerUnit;
                m.Face.transform.localScale = new Vector3(k0,k0,1);
                // A cream sticker edge round the mask, and its own colour glowing behind. A painted mask sits on the paper
                // as a drawing: only a hairline of cream, so it does not sink into the wash.
                float rim = MaskPainted(k) ? RimPainted : 1.13f;
                m.Rim.transform.localScale = new Vector3(k0*rim,k0*rim,1);
                m.Flash.transform.localScale = new Vector3(k0,k0,1);
                // Broken: a dull grey sticker, no glow.
                var face = Color.Lerp(Color.white,new Color(.4f,.38f,.44f),m.Crack);
                m.Face.color = new Color(face.r,face.g,face.b,m.Shown*(1-.2f*m.Crack));
                m.Rim.color = Color.Lerp(Design.Hex(0xfff3dc),Design.Hex(0x5f5850),m.Crack)*new Color(1,1,1,m.Shown);
                // On paper a flash is a press of colour, not light: added white turns a pale mask on cream into a
                // blank, so the strike tints it with a deeper shade of its own colour and a hurt with a deep red.
                var flashMat = PaperLook ? Fx.FillMaterial : Fx.FillAdditiveMaterial;
                if (m.Flash.sharedMaterial != flashMat) { m.Flash.sharedMaterial = flashMat; Fx.BindTexture(m.Flash); }
                var flash = m.Hurt > m.Strike ? (PaperLook ? Design.Hex(0xb8321e) : new Color(1,.32f,.26f))
                    : PaperLook ? Color.Lerp(Design.Hex(Tints[k]),Color.black,.25f) : Color.white;
                m.Flash.color = new Color(flash.r,flash.g,flash.b,(PaperLook ? .38f : .85f)*Mathf.Max(m.Strike,m.Hurt)*m.Shown);
                Color tint = Design.Hex(Tints[k]);
                m.Glow.color = new Color(tint.r,tint.g,tint.b,(.22f+.06f*Mathf.Sin(maskClock*3+m.Phase)+.55f*m.Strike)*m.Shown*(1-m.Crack));
                foreach (var crack in m.Cracks)
                {
                    var c = crack.color;
                    crack.color = new Color(c.r,c.g,c.b,m.Crack*m.Shown);
                }
                MaskNumbers(m,Run.Masks[k]);
                // Health: the bar sits still under the mask's home; the pale trail catches up after a hit.
                float life = Mathf.Clamp01(Run.Masks[k]/(float)Run.Full(k));
                m.Trailing = life > m.Trailing ? life : Mathf.Max(life,m.Trailing-dt*.8f);
                m.Bar.style.translate = new Translate(HudX(m.Home.x)-BarWidth*.5f,HudY(m.Home.y+MaskSide*.5f+4));
                m.Life.style.width = (BarWidth-6)*life;
                m.Trail.style.width = (BarWidth-6)*m.Trailing;
                m.Bar.style.opacity = m.Shown*(1-.45f*m.Crack);
            }
            StepFour(dt);
            AimRing();
            // The Necromancer's souls circle its mask, one pip a shot left.
            int souls = 0;
            foreach (var a in Run.Allies) souls += a.Hits;
            souls = Mathf.Min(souls,soulPips.Length);
            for (int i = 0; i < soulPips.Length; i++)
            {
                var pip = soulPips[i];
                if (pip == null) continue;
                pip.enabled = i < souls;
                if (!pip.enabled) continue;
                float a = maskClock*2.4f+i*Mathf.PI*2/Mathf.Max(1,souls);
                pip.transform.localPosition = new Vector3(Mathf.Cos(a)*MaskSide*.62f,Mathf.Sin(a)*MaskSide*.34f,0)/Design.PixelsPerUnit;
                pip.color = Design.Hex(0xe2d6ff,.75f+.25f*Mathf.Sin(maskClock*6+i));
            }
        }

        // The leader's target, and how far its swing or charge has come (0 to 1). -1: no one is aiming.
        int aimed = -1;
        float aimU;

        void AimRing()
        {
            var e = Run.Attacker;
            bool on = e != null && Run.State == Phase.Fighting && !e.Aimed && e.Target >= 0 && !Run.Broken(e.Target) &&
                (e.Rushing || e.SwingProgress > 0);
            aimed = on ? e.Target : -1;
            aimRing.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) { aimU = 0; return; }
            aimU = Mathf.Clamp01(e.Rushing ? e.Stride : e.SwingProgress/Windup);
            // A ring closes on the mask the monster goes for; it tightens and brightens as the hit comes.
            var m = masks[aimed];
            float d = view.Live*MaskSide*Mathf.Lerp(2.1f,1.18f,aimU*aimU);
            float late = Mathf.Clamp01((aimU-.75f)/.25f);
            float beat = .5f+.5f*Mathf.Sin(maskClock*26);
            aimRing.style.width = aimRing.style.height = d;
            aimRing.Set(Color.clear,new Color(AimRed.r,AimRed.g,AimRed.b,.35f+.65f*aimU),2+3*aimU+2*late*beat);
            aimRing.Radius = d*.5f;
            aimRing.style.translate = new Translate(HudX(m.At.x)-d*.5f,HudY(m.At.y)-d*.5f);
        }

        /// <summary>A cursed foe's soul leaves its body and flies to the Necromancer mask.</summary>
        void SoulToMask(float x,float y)
        {
            var from = new Vector2(x,y);
            var wisp = new GameObject("Soul to mask").transform;
            wisp.SetParent(World,false);
            Glow(wisp,Fx.Tex.Soft,0,0,0xb89cff,.9f,50,50,Fx.OrderFx+5);
            Glow(wisp,Fx.Tex.Streak,-26,0,0x8a52ff,.6f,70,12,Fx.OrderFx+4);
            Glow(wisp,Fx.Tex.Soft,0,0,0xffffff,.95f,18,18,Fx.OrderFx+6);
            wisp.position = Design.World(x,y);
            Sfx.Play("debuff",1.3f);
            Vector2 last = from;
            Anim.Float(0,1,.48f,u =>
            {
                if (wisp == null) return;
                var to = MaskAt(Dead);
                float e = u*u*(3-2*u);
                var at = Vector2.Lerp(from,to,e)+new Vector2(0,-Mathf.Sin(u*Mathf.PI)*110);
                wisp.position = Design.World(at.x,at.y);
                var d = at-last;
                if (d.sqrMagnitude > .01f) wisp.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg);
                last = at;
                float s = 1-.35f*u;
                wisp.localScale = new Vector3(s,s,1);
            },Ease.Linear).OnComplete(() =>
            {
                if (wisp != null) Object.Destroy(wisp.gameObject);
                var m = masks[Dead];
                if (m == null) return;
                m.Strike = Mathf.Max(m.Strike,.7f);
                m.Pop.Speed += 3;
                Fx.Shockwave(World,m.At.x,m.At.y,0xb89cff,.7f,.55f);
            });
        }

        // --- A light paper edge round every monster, so dark ones still read on the dark stage ---

        static Material edgeMaterial;
        static readonly MaterialPropertyBlock edgeBlock = new MaterialPropertyBlock();
        readonly Dictionary<Figure, SpriteRenderer> edges = new Dictionary<Figure, SpriteRenderer>();

        void TraceEdge(Figure fig)
        {
            var body = fig != null ? fig.Body : null;
            var sprite = body != null ? body.sprite : null;
            if (!edges.TryGetValue(fig,out var r))
            {
                if (edgeMaterial == null)
                {
                    var shader = Resources.Load<Shader>("Fx/StatusOutline");
                    if (shader == null || !shader.isSupported) return;
                    edgeMaterial = new Material(shader) { name = "climb monster edge", hideFlags = HideFlags.DontSave };
                }
                if (body == null) return;
                var go = new GameObject("climb edge");
                go.transform.SetParent(body.transform,false);
                r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = edgeMaterial;
                edges[fig] = r;
            }
            if (r == null) return;
            if (sprite == null || sprite.texture == null || body == null)
            {
                r.enabled = false;
                return;
            }
            if (r.transform.parent != body.transform) r.transform.SetParent(body.transform,false);
            r.sprite = sprite;
            r.flipX = body.flipX;
            r.flipY = body.flipY;
            r.sortingOrder = body.sortingOrder-6;
            r.color = new Color(1,1,1,body.color.a);
            r.enabled = body.enabled && body.gameObject.activeInHierarchy;
            if (!r.enabled) return;
            var tex = sprite.texture;
            var rect = sprite.textureRect;
            var scale = body.transform.lossyScale;
            var root = World != null ? World.lossyScale : Vector3.one;
            float sx = Mathf.Abs(scale.x/Mathf.Max(1e-5f,Mathf.Abs(root.x))), sy = Mathf.Abs(scale.y/Mathf.Max(1e-5f,Mathf.Abs(root.y)));
            float ppu = sprite.pixelsPerUnit;
            float wPx = rect.width/ppu*Design.PixelsPerUnit*sx, hPx = rect.height/ppu*Design.PixelsPerUnit*sy;
            // On paper the pale edge gets a thin ink line outside it, so a monster still reads on cream.
            // A monster painted for the paper look carries its own ink line: a hairline of cream is all it needs.
            var art = fig.Look?.Art;
            bool painted = art != null && art.Count > 0 && art[0] != null && art[0].StartsWith("mon_climb_");
            float width = painted ? 2.2f : PaperLook ? 4.6f : 3.2f;
            float grow = 1+Mathf.Max((width+2)/Mathf.Max(8,wPx*.5f),(width+2)/Mathf.Max(8,hPx));
            // The body's own block first: it carries the bend, so the edge bends with the body.
            body.GetPropertyBlock(edgeBlock);
            edgeBlock.SetVector("_UvRect",new Vector4(rect.xMin/tex.width,rect.yMin/tex.height,rect.xMax/tex.width,rect.yMax/tex.height));
            edgeBlock.SetVector("_PivotUv",new Vector4((rect.x+sprite.pivot.x)/tex.width,(rect.y+sprite.pivot.y)/tex.height,0,0));
            edgeBlock.SetVector("_Px",new Vector4(rect.width/tex.width/Mathf.Max(1,wPx),rect.height/tex.height/Mathf.Max(1,hPx),0,0));
            edgeBlock.SetFloat("_Grow",grow);
            edgeBlock.SetFloat("_Mode",0);
            edgeBlock.SetFloat("_Width",width);
            edgeBlock.SetFloat("_Reach",0);
            edgeBlock.SetFloat("_Beat",0);
            edgeBlock.SetColor("_FillColor",PaperLook ? Design.Hex(0xfff3dc) : Design.Hex(0xd9cdb4));
            edgeBlock.SetColor("_RimColor",PaperLook ? Design.Hex(0x3a2412) : Design.Hex(0xfff3dc));
            edgeBlock.SetTexture("_MainTex",tex);
            edgeBlock.SetFloat("_T",0);
            r.SetPropertyBlock(edgeBlock);
        }

        void DropEdge(Figure fig)
        {
            if (fig == null || !edges.TryGetValue(fig,out var r)) return;
            edges.Remove(fig);
            if (r != null) Object.Destroy(r.gameObject);
        }
    }
}
