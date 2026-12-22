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
        /// <summary>The cut-paper look of before 2026-12-22 (F5 in a fight, the editor and -dev only). Off: the painted places,
        /// dark glass and lit blocks.</summary>
        public static bool PaperLook = false;
        /// <summary>What the paper look did this frame (a clear, a new object, a big batch of stamps), for the timing log.</summary>
        public static string PaperNote = "";

        // The driver clears it every frame; anywhere else it stops at a short line instead of growing.
        static void Note(string s)
        {
            if (PaperNote.Length < 80) PaperNote += s;
        }

        /// <summary>One climb's inks: the wash ramp from the stage's darks to its lights, the ink of blots and words, and
        /// the colours a glow takes on paper. Climb 1 warm gold, climb 2 moss green-gold, climb 3 cold blue-grey.</summary>
        sealed class PaperTone
        {
            public Color Dark, Low, High, Pale, Ink, Accent, Halo, Core;
        }

        static readonly PaperTone[] Tones =
        {
            new PaperTone { Dark = new Color(.42f,.26f,.11f), Low = new Color(.80f,.60f,.29f), High = new Color(.92f,.78f,.46f),
                Pale = new Color(.97f,.90f,.69f), Ink = new Color(.27f,.15f,.06f), Accent = Design.Hex(0x7a4712),
                Halo = new Color(.66f,.43f,.14f), Core = new Color(.97f,.76f,.32f) },
            new PaperTone { Dark = new Color(.25f,.28f,.11f), Low = new Color(.58f,.61f,.29f), High = new Color(.77f,.79f,.47f),
                Pale = new Color(.93f,.92f,.71f), Ink = new Color(.16f,.19f,.07f), Accent = Design.Hex(0x4f5a18),
                Halo = new Color(.43f,.47f,.17f), Core = new Color(.74f,.78f,.30f) },
            new PaperTone { Dark = new Color(.18f,.23f,.31f), Low = new Color(.47f,.55f,.64f), High = new Color(.68f,.75f,.82f),
                Pale = new Color(.89f,.92f,.93f), Ink = new Color(.11f,.15f,.23f), Accent = Design.Hex(0x2f4866),
                Halo = new Color(.31f,.40f,.53f), Core = new Color(.52f,.67f,.85f) },
        };

        // The painted look's words and lines, one accent a climb: lantern gold, storm jade, ice (2026-12-22).
        static readonly PaperTone[] Nights =
        {
            Night(0xf0bf55), Night(0x8fdcb0), Night(0x9adcf4),
        };

        static PaperTone Night(long accent) => new PaperTone { Dark = Design.Hex(0x05070b), Low = Design.Hex(0x2a3140), High = Design.Hex(0x6d7789),
            Pale = Design.Hex(0xcfd6e2), Ink = Design.Hex(0xf4ead6), Accent = Design.Hex(accent), Halo = Design.Hex(accent), Core = Color.white };

        static PaperTone ToneOf(int tier) => (PaperLook ? Tones : Nights)[Mathf.Clamp(tier,1,3)-1];
        PaperTone Tone => ToneOf(Run.Tier);

        static Material inkGlow;
        bool warmed;
        /// <summary>The climb's glows: additive light on the dark stage, on paper a coloured core with a darker halo
        /// (light added to cream only ever reads as white).</summary>
        static Material GlowMaterial => PaperLook && inkGlow != null ? inkGlow : Fx.AdditiveMaterial;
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

        /// <summary>The line round and the words on a panel, and the panel itself, in the look that is on.</summary>
        static Color InkBrown => ClimbSkin.Words;
        static Color PaperCream => ClimbSkin.Sheet;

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
            if (inkGlow == null)
            {
                var g = Resources.Load<Shader>("Fx/ClimbInkGlow");
                if (g != null && g.isSupported) inkGlow = new Material(g) { name = "climb ink glow", hideFlags = HideFlags.DontSave };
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
            // Everything the look makes later is made now, before the first wave: the drops and flecks it reuses.
            for (int i = 0; i < DropCap; i++) drops.Add(NewDrop());
            for (int i = 0; i < FleckCap; i++) flecks.Add(NewFleck());
            // And the ink glow drawn once on screen, all but invisible, so the renderer has it ready before a cast.
            if (inkGlow != null)
            {
                var warm = new GameObject("glow warm-up");
                warm.transform.SetParent(paperRoot,false);
                warm.transform.position = Design.World(640,360);
                var wr = warm.AddComponent<SpriteRenderer>();
                wr.sprite = Fx.Get(Fx.Tex.Soft);
                wr.sharedMaterial = inkGlow;
                Fx.BindTexture(wr);
                wr.color = new Color(1,1,1,.004f);
                wr.sortingOrder = Fx.OrderFx;
                Object.Destroy(warm,.3f);
            }
        }

        const int DropCap = 16, FleckCap = 18;

        Drop NewDrop()
        {
            var go = new GameObject("ink drop");
            go.transform.SetParent(paperRoot,false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = dotSprite;
            r.sortingOrder = Fx.OrderFx-20;
            r.enabled = false;
            return new Drop { R = r };
        }

        Fleck NewFleck()
        {
            var go = new GameObject("paper fleck");
            go.transform.SetParent(paperRoot,false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = FleckOrder;
            r.enabled = false;
            return new Fleck { R = r };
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
            // The other look's place and ring.
            if (stageRoom != null)
            {
                for (int i = 0; i < grounds.Length; i++) if (grounds[i] != null) { Object.Destroy(grounds[i].gameObject); grounds[i] = null; }
                NewRoom(Run.Floor);
                ApplyView();
            }
            ApplyPaper();
            ApplyHud();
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
            MarkSmall(paperButton,PaperLook);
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
            var tone = Tone;
            paperMaterial.SetColor("_Sepia",tone.Dark);
            paperMaterial.SetColor("_Ochre",tone.Low);
            paperMaterial.SetColor("_Gold",tone.High);
            paperMaterial.SetColor("_Pale",tone.Pale);
            paperMaterial.SetColor("_Ink",tone.Ink);
            if (inkGlow != null)
            {
                inkGlow.SetColor("_Halo",tone.Halo);
                inkGlow.SetColor("_Core",tone.Core);
            }
            // The climb's glows already standing take the look's material too.
            if (World != null)
            {
                var glows = new List<SpriteRenderer>();
                World.GetComponentsInChildren(true,glows);
                var want = GlowMaterial;
                foreach (var g in glows)
                    if (g.name == "glow" && (g.sharedMaterial == Fx.AdditiveMaterial || (inkGlow != null && g.sharedMaterial == inkGlow)) && g.sharedMaterial != want)
                        g.sharedMaterial = want;
            }
            var shade = new Color(tone.Ink.r,tone.Ink.g,tone.Ink.b,.45f);
            if (heroShadow != null) heroShadow.color = on ? shade : new Color(0,0,0,.78f);
            foreach (var a in actors.Values) PaperShadow(a);
            // The corner words: the climb's ink with a cream edge on paper.
            PaperWords(wave,on ? tone.Accent : Brass);
            PaperWords(left,on ? tone.Ink : Cream);
            PaperWords(clock,on ? Color.Lerp(tone.Ink,PaperCream,.3f) : Muted);
            PaperWords(twistLine,on ? tone.Accent : Brass);
            if (climbTag != null)
            {
                climbTag.style.color = on ? Color.Lerp(tone.Ink,PaperCream,.35f) : Muted;
                climbTag.style.unityTextOutlineWidth = .2f;
                climbTag.style.unityTextOutlineColor = on ? PaperCream : Color.black;
            }
            foreach (var d in drops) if (d.R != null) { d.R.enabled = on && d.Live; d.R.color = tone.Ink; }
            // The floor's title: on paper no stripe, the words in ink on the paper itself.
            if (stampBand != null)
            {
                stampBand.style.visibility = on ? Visibility.Hidden : Visibility.Visible;
            }
            if (stampShade != null) stampShade.style.color = on ? new Color(tone.Dark.r,tone.Dark.g,tone.Dark.b,.22f) : Design.Hex(0x000000,.62f);
            if (stamp != null) PaperStampColour();
            if (stampSub != null)
            {
                stampSub.style.color = on ? tone.Ink : Cream;
                stampSub.style.unityTextOutlineColor = on ? PaperCream : Ink;
            }
            foreach (var f in flecks) if (f.R != null) f.R.enabled = on && f.Live;
        }

        /// <summary>The stamp's word colour for the look: on paper the plain gold words turn to the climb's ink with a
        /// cream rim; coloured words (boss, broken, defeated) keep their colour with an ink rim.</summary>
        void PaperStampColour()
        {
            if (stamp == null) return;
            if (!PaperLook)
            {
                stamp.style.color = stampColour;
                stamp.style.unityTextOutlineColor = Design.Hex(0x1a0d05);
                return;
            }
            bool plain = stampColour == Brass || stampColour == Cream;
            // Light colours vanish on cream: a perfect's bright gold turns deep amber, the others a shade deeper.
            var deep = stampColour == Design.Hex(0xffd35a) ? Design.Hex(0xd86a00) : Color.Lerp(stampColour,Color.black,.22f);
            stamp.style.color = plain ? Tone.Ink : deep;
            stamp.style.unityTextOutlineColor = PaperCream;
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
            // On the paper floor its own shape is its shadow (StandCard): only a thin dark line is left right under its feet.
            if (r != null) r.color = PaperLook ? new Color(Tone.Ink.r,Tone.Ink.g,Tone.Ink.b,.45f) : new Color(.10f,.04f,.10f,place != null ? .34f : .72f);
        }

        // --- A fresh sheet: the start, a switched view, a new floor ---

        /// <summary>Clear the paint and paint the stage in again round the hero (and the monsters standing).</summary>
        void RepaintPaper(bool start)
        {
            if (!paperMade || paintMask == null) return;
            var c = view.Centre;
            // The sheet covers the frame the camera can show: the fixed view's, or the zooming camera's widest.
            float z = Steered ? Wide : view.Zoom;
            float w = 1280/z*1.1f, h = 720/z*1.1f;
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
            Note("clear ");
            var before = RenderTexture.active;
            RenderTexture.active = paintMask;
            GL.Clear(false,true,Color.clear);
            if (!warmed)
            {
                // The brush and the ink glow drawn once here, at the fight's start, with nothing in them (zero
                // strength, zero alpha), so their first real use mid-fight costs no shader set-up.
                warmed = true;
                GL.PushMatrix();
                GL.LoadOrtho();
                for (int m = 0; m < 2; m++)
                {
                    var mat = m == 0 ? brushMaterial : inkGlow;
                    if (mat == null || !mat.SetPass(0)) continue;
                    GL.Begin(GL.QUADS);
                    GL.Color(new Color(0,0,0,0));
                    GL.MultiTexCoord3(1,1,.5f,0);
                    GL.MultiTexCoord2(2,8,8);
                    GL.MultiTexCoord2(0,-1,-1); GL.Vertex3(0,0,0);
                    GL.MultiTexCoord2(0,-1,1); GL.Vertex3(0,.01f,0);
                    GL.MultiTexCoord2(0,1,1); GL.Vertex3(.01f,.01f,0);
                    GL.MultiTexCoord2(0,1,-1); GL.Vertex3(.01f,0,0);
                    GL.End();
                }
                GL.PopMatrix();
            }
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
            Add(1,c,radius*1.15f,radius*1.15f,Rand(0,360),delay,time*.15f,1);
            for (int i = 0; i < count; i++)
            {
                float k = (i+1f)/count;
                float a = Rand(0,Mathf.PI*2);
                float r = radius*Mathf.Lerp(.2f,.8f,k);
                var at = c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                // Laid round the patch like a painter's sweeps, so the rim is the strokes' sides and their dry ends,
                // never a fan of points aimed outward; only an inner few run across.
                bool across = k < .3f && i%3 == 0;
                float turn = across ? Rand(-25,25) : 90+Rand(-22,22);
                float len = radius*(across ? Rand(.45f,.7f) : Rand(.7f,1.05f));
                Add(0,at,len,radius*Rand(.3f,.42f),a*Mathf.Rad2Deg+turn,delay+time*.8f*k+Rand(0,.05f),time*Rand(.18f,.3f),1);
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
            // In the widest frame the camera can show (the fixed view's own when it doesn't zoom), never the live one:
            // a monster a pull-out reveals still brings its patch of paint.
            float z = Steered ? Wide : view.Zoom;
            float x = 640+z*(p.x-view.Centre.x), y = 360+z*(p.y-view.Centre.y);
            return x > -80 && x < 1360 && y > -80 && y < 640;
        }

        // --- What paints: monsters walking, shots flying, hits ---

        /// <summary>A hit leaves paint and throws ink that lands as blots (called from React, the same frame).</summary>
        void PaperHit(Effect effect,Foe e,float x,float y)
        {
            // A bounce does nothing to the monster: no paint.
            if (!paperMade || effect == Effect.Hurt || effect == Effect.Break || effect == Effect.Bounce) return;
            bool big = effect == Effect.Smash || effect == Effect.Reverse || effect == Effect.Blast || effect == Effect.Death;
            if (effect == Effect.Burn && Rand(0,1) < .7f) return;
            var c = new Vector2(x,y);
            float r = Px(big ? 90 : 60);
            Add(1,c,r*1.4f,r*1.4f,Rand(0,360),0,0,1);
            // A couple of short sweeps across the dab, not rays: the splash stays a patch of paint.
            int n = big ? 4 : 2;
            float sweep = Rand(0,180);
            for (int i = 0; i < n; i++)
            {
                float a = Rand(0,Mathf.PI*2);
                var at = c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r*Rand(.3f,.7f);
                Add(0,at,r*Rand(1.1f,1.6f),r*Rand(.4f,.55f),sweep+Rand(-30,30),Rand(0,.06f),Rand(.06f,.12f),1);
            }
            // Ink is rare: a big hit throws two, a small one sometimes one.
            int ink = big ? 2 : Rand(0,1) < .25f ? 1 : 0;
            for (int i = 0; i < ink; i++) Throw(c,big);
        }

        void Throw(Vector2 from,bool big)
        {
            Drop d = null;
            foreach (var o in drops) if (!o.Live) { d = o; break; }
            if (d == null) return;
            d.Live = true;
            d.P = from;
            d.V = new Vector2(Rand(-280,280),Rand(-420,-120))/view.Zoom;
            d.T = 0;
            d.Land = Rand(.22f,.48f);
            d.Size = Px(Rand(3,big ? 6 : 5));
            d.R.color = Tone.Ink;
            d.R.enabled = PaperLook;
        }

        static readonly System.Diagnostics.Stopwatch paperWatch = new System.Diagnostics.Stopwatch();

        void PaperStep(float dt)
        {
            paperWatch.Restart();
            PaperWork(dt);
            double ms = paperWatch.Elapsed.TotalMilliseconds;
            if (ms > 2) Note($"paper {ms:0.0}ms ");
        }

        void PaperWork(float dt)
        {
            if (!PaperLook) return;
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
                // Long enough to overlap the last one well past its thinning dry end, so a walk leaves one band of
                // paint and no slivers of paper between its strokes.
                Add(0,(body+last)*.5f,d.magnitude+size*1.3f,size*.8f,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg+Rand(-6,6),0,.14f,1);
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
            if (ready.Count >= 12) Note($"stamps {ready.Count} ");
            ClimbFrameLog.Stamps += ready.Count;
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
            // The mark's length and width in mask texels, so the bristles keep one size whatever the stroke's.
            GL.MultiTexCoord2(2,ax.magnitude*2/maskRect.z*MaskW,ay.magnitude*2/maskRect.w*MaskH);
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
                    // Lands along the way it flew: a flick, a spatter or a small blot (the brush picks by its seed).
                    Add(2,d.P,d.Size*6f,d.Size*4.5f,Mathf.Atan2(d.V.y,d.V.x)*Mathf.Rad2Deg,0,0,1,1);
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
                    if (type < 5) { f.R.sprite = dotSprite; f.R.color = Tone.Ink; s = Px(Rand(2.5f,5f))/64f; f.Alpha = .8f; }
                    else if (type < 8) { f.R.sprite = scrapSprite; f.R.color = Design.Hex(0xf6ead0); s = Px(Rand(10,16))/48f; f.Alpha = .95f; }
                    else { f.R.sprite = featherSprite; f.R.color = Tone.Dark; s = Px(Rand(18,28))/96f; f.Alpha = .8f; }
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
