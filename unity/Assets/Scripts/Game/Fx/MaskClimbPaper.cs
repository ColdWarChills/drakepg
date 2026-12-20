using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The paper look of 2026-12-20: blank cream paper, and the stage exists only where it has been painted. A patch paints
    // in round the hero at the start, each monster brings its own as it walks in, shots and hits splash paint that stays
    // for the floor; past the paint a band of pencil, then bare paper. Drawing only, switched with F5 or the Paper button.
    //
    // How: the stage's pieces (the room, its air, the ledge and each view's ground) are moved to the "Stage" sorting layer,
    // which the 2D renderer copies to a texture (Settings/Renderer2D.asset). One quad on the Default layer, below every
    // figure and effect, draws paper, pencil or paint from that copy and a reveal mask (ClimbPaper.shader). Brush stamps go
    // into the mask with Max blend (ClimbBrush.shader). Off puts every piece back on Default and hides the quad: today's
    // picture. Its own random numbers, so the effects' rolls are untouched either way.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>The paper look, on for the session until switched off.</summary>
        public static bool PaperLook = true;
        // About one mask texel per screen pixel at 1080p in the zoomed-out views, so the brush edges don't step.
        const int MaskW = 2048, MaskH = 1152;
        const int FleckOrder = -29000;

        struct Stroke
        {
            public Vector2 At;
            public float Length, Width, Angle, Delay, Duration, Age, Progress, Strength, Seed;
            public int Kind, Channel;
        }

        sealed class Drop { public SpriteRenderer R; public Vector2 P, V; public float T, Land, Size; public bool Live; }
        sealed class Fleck { public SpriteRenderer R; public Vector2 P, V; public float Age, Life, Spin, Alpha; public bool Live; }

        static Material brushMaterial, paperMaterial;
        static Sprite dotSprite, scrapSprite, featherSprite;
        static Mesh unitQuad;
        RenderTexture paintMask;
        MeshRenderer paperQuad;
        Vector4 maskRect;
        bool paperMade, paperOpened;
        readonly List<Stroke> strokes = new List<Stroke>();
        readonly List<Stroke> ready = new List<Stroke>();
        readonly System.Random paperRandom = new System.Random(20261220);
        // Recent paint marks, for the flecks: centre and the two half axes of each (design pixels).
        readonly Vector2[] recent = new Vector2[48], recentAx = new Vector2[48], recentAy = new Vector2[48];
        int recentCount, recentNext;
        readonly Dictionary<Foe, Vector2> trail = new Dictionary<Foe, Vector2>();
        readonly Dictionary<Transform, Vector2> shotTrail = new Dictionary<Transform, Vector2>();
        readonly List<Transform> shotGone = new List<Transform>();
        readonly List<Drop> drops = new List<Drop>();
        readonly List<Fleck> flecks = new List<Fleck>();
        readonly List<Renderer> stageRenderers = new List<Renderer>();
        float fleckClock;
        VisualElement paperButton;
        Transform paperRoot;

        static readonly Color InkBrown = Design.Hex(0x2b1a0c), PaperCream = Design.Hex(0xfff4dc);

        float Rand(float a, float b) => a + (float)paperRandom.NextDouble() * (b - a);
        /// <summary>Design px for a length in screen (HUD) px in the current view.</summary>
        float Px(float hud) => hud / Mathf.Max(.05f, view.Zoom);

        // --- Making it ---

        void MakePaper()
        {
            if (paperMade) return;
            paperMade = true;
            if (brushMaterial == null)
            {
                var b = Resources.Load<Shader>("Fx/ClimbBrush");
                var p = Resources.Load<Shader>("Fx/ClimbPaper");
                if (b == null || p == null || !b.isSupported || !p.isSupported) { Debug.LogWarning("Mask climb: the paper shaders are missing."); return; }
                brushMaterial = new Material(b) { name = "climb brush", hideFlags = HideFlags.DontSave };
                paperMaterial = new Material(p) { name = "climb paper", hideFlags = HideFlags.DontSave };
            }
            MakePaperSprites();
            paintMask = new RenderTexture(MaskW, MaskH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                name = "climb paint mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
                hideFlags = HideFlags.DontSave
            };
            paintMask.Create();
            paperRoot = new GameObject("Paper").transform;
            paperRoot.SetParent(World,false);
            var go = new GameObject("paper quad");
            go.transform.SetParent(paperRoot,false);
            go.AddComponent<MeshFilter>().sharedMesh = UnitQuad();
            paperQuad = go.AddComponent<MeshRenderer>();
            paperQuad.sharedMaterial = paperMaterial;
            paperQuad.sortingLayerID = SortingLayer.NameToID("Default");
            paperQuad.sortingOrder = -32768;
            paperQuad.SetPropertyBlock(null);
        }

        static Mesh UnitQuad()
        {
            if (unitQuad != null) return unitQuad;
            unitQuad = new Mesh { name = "paper quad", hideFlags = HideFlags.DontSave };
            unitQuad.SetVertices(new List<Vector3> { new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0), new Vector3(.5f,.5f,0), new Vector3(-.5f,.5f,0) });
            unitQuad.SetTriangles(new[] { 0,2,1, 0,3,2 },0);
            unitQuad.RecalculateBounds();
            return unitQuad;
        }

        /// <summary>Small sprites made in code: an ink dot, a torn paper scrap, a feather.</summary>
        static void MakePaperSprites()
        {
            if (dotSprite != null) return;
            dotSprite = MakeSprite(64,64,(x,y) =>
            {
                float d = Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));
                return new Color(1,1,1,Mathf.Clamp01((28-d)/2.2f));
            });
            scrapSprite = MakeSprite(48,32,(x,y) =>
            {
                // A torn edge: the rim wanders, a little darker where the paper was torn.
                float nx = Mathf.PerlinNoise(x*.21f,3.1f), ny = Mathf.PerlinNoise(1.7f,y*.27f);
                float inset = Mathf.Min(Mathf.Min(x+.5f-2-4*ny,46.5f-x-4*ny),Mathf.Min(y+.5f-2-3*nx,30.5f-y-3*nx));
                float a = Mathf.Clamp01(inset/1.4f);
                float shade = Mathf.Lerp(.78f,1,Mathf.Clamp01(inset/4));
                return new Color(shade,shade*.97f,shade*.9f,a);
            });
            featherSprite = MakeSprite(96,24,(x,y) =>
            {
                float t = (x+.5f)/96f, half = 10*Mathf.Sin(Mathf.PI*Mathf.Pow(t,.7f))*(1-.6f*t);
                float d = Mathf.Abs(y+.5f-12);
                float vane = Mathf.Clamp01((half-d)/1.2f);
                float barbs = .65f+.35f*Mathf.Sin((x-d*1.6f)*1.3f);
                float shaft = Mathf.Clamp01((1.1f-d)/.8f);
                return new Color(1,1,1,Mathf.Max(vane*barbs*.8f,shaft*(t<.97f ? 1 : 0)));
            });
        }

        static Sprite MakeSprite(int w,int h,System.Func<int,int,Color> f)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,true)
            { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[w*h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y*w+x] = f(x,y);
            tex.SetPixels(px);
            tex.Apply(true,true);
            return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }

        // --- Switching ---

        /// <summary>Paper on or off at once (F5, the Paper button). Off is today's dark stage, piece for piece.</summary>
        public void SetPaper(bool on)
        {
            PaperLook = on;
            ApplyPaper();
            MarkPaperButton();
        }

        void PaperButton()
        {
            var b = Ui.Rect(Root,20+4*74,54,68,26,Design.Hex(0x080b12,.66f),7,1,Design.Hex(0x4a5260));
            b.name = "climb-paper";
            var label = Ui.Text(b,34,13,"F5 Paper",12,Cream,true,.5f,.5f);
            label.pickingMode = PickingMode.Ignore;
            Click(b,() => SetPaper(!PaperLook));
            paperButton = b;
            MarkPaperButton();
        }

        void MarkPaperButton()
        {
            if (paperButton == null) return;
            paperButton.style.backgroundColor = PaperLook ? Design.Hex(0x3a2e18,.95f) : Design.Hex(0x080b12,.66f);
            Ui.Border(paperButton,PaperLook ? 2 : 1,PaperLook ? Brass : Design.Hex(0x4a5260));
        }

        /// <summary>Every piece where the look wants it: the stage's layer, the room's air, shadows, words, the quad.</summary>
        void ApplyPaper()
        {
            if (!paperMade || paperQuad == null) return;
            bool on = PaperLook;
            int layer = SortingLayer.NameToID(on ? "Stage" : "Default");
            stageRenderers.Clear();
            if (backdrop != null) backdrop.GetComponentsInChildren(true,stageRenderers);
            var more = new List<Renderer>();
            foreach (var g in grounds) if (g != null) { g.GetComponentsInChildren(true,more); stageRenderers.AddRange(more); }
            foreach (var r in sideGround) if (r != null) stageRenderers.Add(r);
            foreach (var r in stageRenderers) if (r != null && r.sortingLayerID != layer) r.sortingLayerID = layer;
            // The room's air (embers, dust, mist) is the dark stage's; paper has its own specks.
            if (backdrop != null)
                for (int i = 0; i < backdrop.childCount; i++)
                {
                    var c = backdrop.GetChild(i);
                    if (c.name == "fx stream" && c.gameObject.activeSelf == on) c.gameObject.SetActive(!on);
                }
            paperQuad.enabled = on;
            if (heroShadow != null) heroShadow.color = on ? new Color(.24f,.14f,.05f,.5f) : new Color(0,0,0,.78f);
            foreach (var a in actors.Values) PaperShadow(a);
            // The corner words: sepia ink with a cream edge on paper.
            PaperWords(wave,on ? Design.Hex(0x7a4712) : Brass);
            PaperWords(left,on ? Design.Hex(0x2b1a0c) : Cream);
            PaperWords(clock,on ? Design.Hex(0x5a4630) : Muted);
            PaperWords(twistLine,on ? Design.Hex(0x7a4712) : Brass);
            foreach (var d in drops) if (d.R != null) d.R.enabled = on && d.Live;
            // The floor's title band: sepia on paper, its small line in ink.
            if (stampBand != null) stampBand.style.backgroundColor = on ? Design.Hex(0x3a2412,.8f) : Design.Hex(0x04060b,.6f);
            if (stampSub != null)
            {
                stampSub.style.color = on ? Design.Hex(0x2b1a0c) : Cream;
                stampSub.style.unityTextOutlineColor = on ? PaperCream : Ink;
            }
            foreach (var f in flecks) if (f.R != null) f.R.enabled = on && f.Live;
        }

        static void PaperWords(Label l,Color c)
        {
            if (l == null) return;
            l.style.color = c;
            l.style.unityTextOutlineColor = PaperLook ? PaperCream : Color.black;
        }

        void PaperShadow(Actor a)
        {
            var r = a?.Shadow != null ? a.Shadow.GetComponent<SpriteRenderer>() : null;
            if (r != null) r.color = PaperLook ? new Color(.24f,.14f,.05f,.5f) : new Color(0,0,0,.72f);
        }

        // --- A fresh sheet: the start, a switched view, a new floor ---

        /// <summary>Clear the paint and paint the stage in again round the hero (and the monsters standing).</summary>
        void RepaintPaper(bool start)
        {
            if (!paperMade || paintMask == null) return;
            var c = view.Centre;
            float w = 1280/view.Zoom*1.1f, h = 720/view.Zoom*1.1f;
            maskRect = new Vector4(c.x-w*.5f,c.y-h*.5f,w,h);
            paperQuad.transform.position = Design.World(c.x,c.y);
            paperQuad.transform.localScale = new Vector3(w*1.35f,h*1.35f,100)/Design.PixelsPerUnit;
            paperMaterial.SetTexture("_Mask",paintMask);
            paperMaterial.SetVector("_MaskRect",maskRect);
            paperMaterial.SetFloat("_Zoom",view.Zoom*1.5f);
            ClearPaper();
            HeroPatch(start ? 1 : .55f,start ? 0 : .02f);
            foreach (var p in actors)
            {
                var body = BodyOf(p.Value);
                trail[p.Key] = body;
                if (OnScreen(body)) Bloom(body,Px(p.Value.Fig.TopY*view.Zoom*.75f+38),.4f,7,Rand(0,.12f));
            }
            paperOpened = true;
            ApplyPaper();
        }

        void ClearPaper()
        {
            var before = RenderTexture.active;
            RenderTexture.active = paintMask;
            GL.Clear(false,true,Color.clear);
            RenderTexture.active = before;
            strokes.Clear();
            ready.Clear();
            recentCount = recentNext = 0;
            trail.Clear();
            shotTrail.Clear();
            foreach (var d in drops) { d.Live = false; if (d.R != null) d.R.enabled = false; }
            foreach (var f in flecks) { f.Live = false; if (f.R != null) f.R.enabled = false; }
        }

        /// <summary>The floor is cleared and the cards are up: a blank sheet, painted in again behind them.</summary>
        void FreshSheet()
        {
            if (!paperMade) return;
            ClearPaper();
            // Quick, so the patch is in even when the next card is picked at once.
            HeroPatch(.6f,.05f);
        }

        void HeroPatch(float time,float delay)
        {
            var h = view.Hero+new Vector2(0,-110);
            var c = h;
            for (int s = 0; s < 3; s++) c += view.MaskHome(s);
            c /= 4;
            float r = Vector2.Distance(c,h);
            for (int s = 0; s < 3; s++) r = Mathf.Max(r,Vector2.Distance(c,view.MaskHome(s)));
            r += Px(110);
            Bloom(c,r,time,26,delay);
            // The hero's own feet and the masks always sit on paint.
            Add(0,h,Px(150),Px(190),0,delay,time*.2f,1);
            for (int s = 0; s < 3; s++) Add(1,view.MaskHome(s),Px(130),Px(130),Rand(0,360),delay+time*.25f,time*.2f,1);
        }

        /// <summary>A patch painted with strokes sweeping out from the middle over `time` seconds.</summary>
        void Bloom(Vector2 c,float radius,float time,int count,float delay)
        {
            Add(1,c,radius*.9f,radius*.9f,Rand(0,360),delay,time*.15f,1);
            for (int i = 0; i < count; i++)
            {
                float k = (i+1f)/count;
                float a = Rand(0,Mathf.PI*2);
                float r = radius*Mathf.Lerp(.2f,.8f,k);
                var at = c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                float turn = i%2 == 0 ? 90+Rand(-30,30) : Rand(-25,25);
                Add(0,at,radius*Rand(.6f,1f),radius*Rand(.26f,.38f),a*Mathf.Rad2Deg+turn,delay+time*.8f*k+Rand(0,.05f),time*Rand(.18f,.3f),1);
            }
        }

        void Add(int kind,Vector2 at,float length,float width,float angle,float delay,float duration,float strength,int channel = 0)
        {
            strokes.Add(new Stroke { Kind = kind, At = at, Length = length, Width = width, Angle = angle, Delay = delay,
                Duration = duration, Strength = strength, Channel = channel, Seed = Rand(0,1) });
        }

        Vector2 BodyOf(Actor a) => a.Fig.Feet-new Vector2(0,a.Fig.TopY*.5f);

        bool OnScreen(Vector2 p)
        {
            float x = HudX(p.x), y = HudY(p.y);
            return x > -80 && x < 1360 && y > -80 && y < 640;
        }

        // --- What paints: monsters walking, shots flying, hits ---

        /// <summary>A hit leaves paint and throws ink that lands as blots (called from React, the same frame).</summary>
        void PaperHit(Effect effect,Foe e,float x,float y)
        {
            if (!paperMade || effect == Effect.Hurt || effect == Effect.Break || effect == Effect.Guarded) return;
            bool big = effect == Effect.Smash || effect == Effect.Reverse || effect == Effect.Blast || effect == Effect.Death;
            if (effect == Effect.Burn && Rand(0,1) < .7f) return;
            var c = new Vector2(x,y);
            float r = Px(big ? 95 : 62);
            Add(1,c,r*1.5f,r*1.5f,Rand(0,360),0,0,1);
            int n = big ? 7 : 4;
            for (int i = 0; i < n; i++)
            {
                float a = Rand(0,Mathf.PI*2);
                var at = c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r*Rand(.6f,1.1f);
                Add(0,at,r*Rand(1f,1.8f),r*Rand(.3f,.45f),a*Mathf.Rad2Deg+Rand(-15,15),Rand(0,.06f),Rand(.06f,.12f),1);
            }
            int ink = big ? 3 : Rand(0,1) < .35f ? 1 : 0;
            for (int i = 0; i < ink; i++) Throw(c,big);
        }

        void Throw(Vector2 from,bool big)
        {
            Drop d = null;
            foreach (var o in drops) if (!o.Live) { d = o; break; }
            if (d == null)
            {
                if (drops.Count >= 28) return;
                var go = new GameObject("ink drop");
                go.transform.SetParent(paperRoot,false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = dotSprite;
                r.sortingOrder = Fx.OrderFx-20;
                d = new Drop { R = r };
                drops.Add(d);
            }
            d.Live = true;
            d.P = from;
            d.V = new Vector2(Rand(-280,280),Rand(-420,-120))/view.Zoom;
            d.T = 0;
            d.Land = Rand(.22f,.48f);
            d.Size = Px(Rand(4,big ? 9 : 7));
            d.R.color = Design.Hex(0x2b1a0c,.95f);
            d.R.enabled = PaperLook;
        }

        void PaperStep(float dt)
        {
            if (!paperMade || paintMask == null) return;
            if (!paperOpened) return;
            paperMaterial.SetFloat("_Boil",Mathf.Floor(Time.unscaledTime*8));
            // Monsters carry paint with them as they come in.
            foreach (var p in actors)
            {
                var a = p.Value;
                if (a.Fig == null) continue;
                var body = BodyOf(a);
                if (!trail.TryGetValue(p.Key,out var last))
                {
                    trail[p.Key] = body;
                    if (OnScreen(body)) Bloom(body,Px(a.Fig.TopY*view.Zoom*.75f+38),.45f,8,0);
                    continue;
                }
                if (!OnScreen(body)) { trail[p.Key] = body; continue; }
                if (!OnScreen(last))
                {
                    trail[p.Key] = body;
                    Bloom(body,Px(a.Fig.TopY*view.Zoom*.75f+38),.45f,8,0);
                    continue;
                }
                var d = body-last;
                if (d.magnitude*view.Zoom < 44) continue;
                trail[p.Key] = body;
                float size = a.Fig.TopY*.95f+Px(30);
                Add(0,(body+last)*.5f,d.magnitude+size*.8f,size*.75f,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg+Rand(-12,12),0,.14f,1);
            }
            // Shots draw a thin wet line where they fly.
            shotGone.Clear();
            foreach (var t in shotTrail.Keys) if (t == null || !t.gameObject.activeInHierarchy) shotGone.Add(t);
            foreach (var t in shotGone) shotTrail.Remove(t);
            foreach (var b in bolts.Values)
            {
                if (b.Art == null) continue;
                var at = Design.FromWorld(b.Art.position);
                if (!shotTrail.TryGetValue(b.Art,out var last)) { shotTrail[b.Art] = at; continue; }
                var d = at-last;
                if (d.magnitude*view.Zoom < 36) continue;
                shotTrail[b.Art] = at;
                Add(0,(at+last)*.5f,d.magnitude+Px(16),Px(22),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,0,0,.95f);
            }
            StepDrops(dt);
            StepStrokes(dt);
            DrawStamps();
            StepFlecks(dt);
        }

        void StepStrokes(float dt)
        {
            for (int i = strokes.Count-1; i >= 0; i--)
            {
                var s = strokes[i];
                s.Age += dt;
                if (s.Age < s.Delay) { strokes[i] = s; continue; }
                s.Progress = s.Duration <= 0 ? 1 : Mathf.Clamp01((s.Age-s.Delay)/s.Duration);
                ready.Add(s);
                if (s.Progress >= 1)
                {
                    if (s.Channel == 0) Remember(s);
                    strokes.RemoveAt(i);
                }
                else strokes[i] = s;
            }
        }

        void Remember(Stroke s)
        {
            float rad = s.Angle*Mathf.Deg2Rad;
            recent[recentNext] = s.At;
            recentAx[recentNext] = new Vector2(Mathf.Cos(rad),Mathf.Sin(rad))*(s.Length*.5f);
            recentAy[recentNext] = new Vector2(-Mathf.Sin(rad),Mathf.Cos(rad))*(s.Width*.5f);
            recentNext = (recentNext+1)%recent.Length;
            recentCount = Mathf.Min(recentCount+1,recent.Length);
        }

        void DrawStamps()
        {
            if (ready.Count == 0) return;
            var before = RenderTexture.active;
            RenderTexture.active = paintMask;
            GL.PushMatrix();
            GL.LoadOrtho();
            brushMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
            foreach (var s in ready)
            {
                float rad = s.Angle*Mathf.Deg2Rad;
                var ax = new Vector2(Mathf.Cos(rad),Mathf.Sin(rad))*(s.Length*.5f);
                var ay = new Vector2(-Mathf.Sin(rad),Mathf.Cos(rad))*(s.Width*.5f);
                if (s.Channel == 0)
                {
                    // The pencil first: the same mark, wider, in B; the pencil band is what B covers and R doesn't.
                    var bx = ax*((s.Length+Px(70))/Mathf.Max(1,s.Length));
                    var by = ay*((s.Width*1.5f+Px(70))/Mathf.Max(1,s.Width));
                    GL.Color(new Color(0,0,s.Strength,0));
                    Corner(s,bx,by,-1,-1);
                    Corner(s,bx,by,1,-1);
                    Corner(s,bx,by,1,1);
                    Corner(s,bx,by,-1,1);
                }
                GL.Color(s.Channel == 0 ? new Color(s.Strength,0,0,0) : new Color(0,s.Strength,0,0));
                Corner(s,ax,ay,-1,-1);
                Corner(s,ax,ay,1,-1);
                Corner(s,ax,ay,1,1);
                Corner(s,ax,ay,-1,1);
            }
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = before;
            ready.Clear();
        }

        void Corner(Stroke s,Vector2 ax,Vector2 ay,float x,float y)
        {
            var p = s.At+ax*x+ay*y;
            GL.MultiTexCoord3(1,s.Progress,s.Seed,s.Kind);
            GL.MultiTexCoord2(0,x,y);
            GL.Vertex3((p.x-maskRect.x)/maskRect.z,1-(p.y-maskRect.y)/maskRect.w,0);
        }

        void StepDrops(float dt)
        {
            foreach (var d in drops)
            {
                if (!d.Live) continue;
                d.T += dt;
                d.V.y += Px(1500)*dt;
                d.P += d.V*dt;
                if (d.T >= d.Land)
                {
                    // It lands and stays as a blot until the floor ends.
                    d.Live = false;
                    d.R.enabled = false;
                    Add(2,d.P,d.Size*3.2f,d.Size*3.2f,Rand(0,360),0,0,1,1);
                    continue;
                }
                d.R.transform.position = Design.World(d.P.x,d.P.y);
                float stretch = 1+Mathf.Min(1.2f,d.V.magnitude*view.Zoom/900);
                float s = d.Size/64f;
                d.R.transform.localScale = new Vector3(s*stretch,s/Mathf.Sqrt(stretch),1);
                d.R.transform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-d.V.y,d.V.x)*Mathf.Rad2Deg);
            }
        }

        /// <summary>A few ink specks, paper scraps and feathers drifting near the painted edge.</summary>
        void StepFlecks(float dt)
        {
            fleckClock -= dt;
            if (fleckClock <= 0 && recentCount > 0)
            {
                fleckClock = Rand(.18f,.4f);
                Fleck f = null;
                foreach (var o in flecks) if (!o.Live) { f = o; break; }
                if (f == null && flecks.Count < 18)
                {
                    var go = new GameObject("paper fleck");
                    go.transform.SetParent(paperRoot,false);
                    f = new Fleck { R = go.AddComponent<SpriteRenderer>() };
                    f.R.sortingOrder = FleckOrder;
                    flecks.Add(f);
                }
                if (f != null)
                {
                    // On the mark's own edge (its ellipse, not a circle as wide as its length), so a fleck
                    // never floats out on bare paper away from the paint.
                    int k = paperRandom.Next(recentCount);
                    float a = Rand(0,Mathf.PI*2), edge = Rand(.75f,1.05f);
                    f.P = recent[k]+(recentAx[k]*Mathf.Cos(a)+recentAy[k]*Mathf.Sin(a))*edge;
                    f.V = new Vector2(Rand(-14,14),Rand(-24,-6))/view.Zoom;
                    f.Age = 0;
                    f.Life = Rand(2.6f,4.6f);
                    f.Spin = Rand(-60,60);
                    f.Live = true;
                    int type = paperRandom.Next(10);
                    float s;
                    if (type < 5) { f.R.sprite = dotSprite; f.R.color = Design.Hex(0x2b1a0c); s = Px(Rand(3,6.5f))/64f; f.Alpha = .85f; }
                    else if (type < 8) { f.R.sprite = scrapSprite; f.R.color = Design.Hex(0xf6ead0); s = Px(Rand(10,16))/48f; f.Alpha = .95f; }
                    else { f.R.sprite = featherSprite; f.R.color = Design.Hex(0x4a3420); s = Px(Rand(18,28))/96f; f.Alpha = .8f; }
                    f.R.transform.localScale = new Vector3(s,s,1);
                    f.R.transform.localRotation = Quaternion.Euler(0,0,Rand(0,360));
                    f.R.enabled = PaperLook;
                }
            }
            foreach (var f in flecks)
            {
                if (!f.Live) continue;
                f.Age += dt;
                if (f.Age >= f.Life) { f.Live = false; f.R.enabled = false; continue; }
                f.P += f.V*dt;
                f.P.x += Mathf.Sin(f.Age*1.7f+f.Spin)*Px(10)*dt;
                f.R.transform.position = Design.World(f.P.x,f.P.y);
                f.R.transform.localRotation *= Quaternion.Euler(0,0,f.Spin*dt);
                var c = f.R.color;
                c.a = f.Alpha*Mathf.Clamp01(f.Age/.5f)*Mathf.Clamp01((f.Life-f.Age)/.9f);
                f.R.color = c;
            }
        }

        void DropPaper()
        {
            if (paintMask != null) { paintMask.Release(); Object.Destroy(paintMask); paintMask = null; }
        }
    }
}
