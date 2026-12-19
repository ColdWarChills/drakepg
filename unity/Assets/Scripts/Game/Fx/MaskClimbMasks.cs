using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The three masks float in front of the hero and each throws its own shots (drawing only: the rules still launch every
    // shot from the hand line, so a shot leaves its mask and eases onto the rules' path before its first possible hit).
    // A cursed kill's soul flies to the Necromancer mask, which shoots it (the rules' raised allies, no figure on screen).
    public sealed partial class MaskClimbScreen
    {
        sealed class FrontMask
        {
            public int Kind;
            public Transform Root;
            public SpriteRenderer Glow, Rim, Face, Flash;
            public Spring Kick, Pop, Tilt;
            public float Strike, Shown, Phase;
            public Vector2 Home, At;
        }

        const float MaskSide = 80, GuardX = 334;
        readonly FrontMask[] masks = new FrontMask[3];
        readonly SpriteRenderer[] soulPips = new SpriteRenderer[6];
        float maskClock;

        void MakeMasks()
        {
            // Top to bottom: Ranger, Fire, Necromancer; the middle one a little forward, in the shots' own line.
            var homes = new[] { new Vector2(246,Ground-228), new Vector2(266,Ground-140), new Vector2(246,Ground-52) };
            int order = Design.Depth(Ground)+60;
            for (int k = 0; k < 3; k++)
            {
                var root = new GameObject("Front mask "+k).transform;
                root.SetParent(World,false);
                root.position = Design.World(homes[k].x,homes[k].y);
                var m = new FrontMask { Kind = k, Root = root, Home = homes[k], At = homes[k], Phase = k*2.1f };
                m.Glow = Glow(root,Fx.Tex.Soft,0,0,Tints[k],0,MaskSide*2.1f,MaskSide*1.9f,order);
                m.Rim = MaskPart(root,Fx.FillMaterial,order+1);
                m.Face = MaskPart(root,Fx.AlphaMaterial,order+2);
                m.Flash = MaskPart(root,Fx.FillAdditiveMaterial,order+3);
                masks[k] = m;
            }
            for (int i = 0; i < soulPips.Length; i++)
            {
                var pip = Glow(masks[Dead].Root,Fx.Tex.Soft,0,0,0xe2d6ff,0,22,22,order+4);
                pip.enabled = false;
                soulPips[i] = pip;
            }
            StepMasks(0);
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
        Vector2 MaskAt(int kind) => masks[kind] != null ? masks[kind].At : new Vector2(HandX,Ground-118);

        /// <summary>Where a mask's shot starts: just in front of it.</summary>
        Vector2 MuzzleOf(int kind) => MaskAt(kind)+new Vector2(MaskSide*.42f,0);

        void FireMask(int kind,int size)
        {
            var m = masks[kind];
            if (m == null) return;
            m.Strike = 1;
            m.Kick.Speed += 520+size*170;
            m.Pop.Speed += 3.2f+size*1.6f;
            m.Tilt.Speed -= 160+size*60;
        }

        /// <summary>The monster's swing reaches the hero through the masks: they scatter back and wobble.</summary>
        void JoltMasks()
        {
            foreach (var m in masks)
            {
                if (m == null) continue;
                m.Kick.Speed -= 380;
                m.Tilt.Speed += Random.Range(-1f,1f)*420;
            }
        }

        void StepMasks(float dt)
        {
            maskClock += dt;
            var sprites = ghostSprites;
            for (int k = 0; k < 3; k++)
            {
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
                float push = m.Kick.Step(dt,0,20,.5f);
                float pop = m.Pop.Step(dt,0,26,.45f);
                float tilt = m.Tilt.Step(dt,0,18,.42f);
                float bob = Mathf.Sin(maskClock*2.3f+m.Phase)*5;
                m.At = m.Home+new Vector2(push*.05f,bob);
                m.Root.position = Design.World(m.At.x,m.At.y);
                m.Root.localRotation = Quaternion.Euler(0,0,Mathf.Sin(maskClock*1.7f+m.Phase)*3+tilt*.02f);
                float side = MaskSide*(1+pop*.03f)*(.85f+.15f*m.Shown);
                float k0 = side/Design.PixelsPerUnit;
                m.Face.transform.localScale = new Vector3(k0,k0,1);
                // A cream sticker edge round the mask, and its own colour glowing behind.
                m.Rim.transform.localScale = new Vector3(k0*1.13f,k0*1.13f,1);
                m.Flash.transform.localScale = new Vector3(k0,k0,1);
                m.Face.color = new Color(1,1,1,m.Shown);
                m.Rim.color = Design.Hex(0xfff3dc,m.Shown);
                m.Flash.color = new Color(1,1,1,.85f*m.Strike*m.Shown);
                Color tint = Design.Hex(Tints[k]);
                m.Glow.color = new Color(tint.r,tint.g,tint.b,(.22f+.06f*Mathf.Sin(maskClock*3+m.Phase)+.55f*m.Strike)*m.Shown);
            }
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
            const float width = 3.2f;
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
            edgeBlock.SetColor("_FillColor",Design.Hex(0xd9cdb4));
            edgeBlock.SetColor("_RimColor",Design.Hex(0xfff3dc));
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
